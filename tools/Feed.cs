// SPDX-License-Identifier: GPL-3.0-or-later
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

internal static class Feed
{
    // The client pins this public RSA modulus. The signing key stays in Windows CNG.
    const string PublicModulus = "7dUp21Y6R2qh7O5LIi9gnT2d8beEjj1tDPiJpf8sF/TDPuPnWCJbqAHeBrNe0qgMtfn0huIqoxN2T0ARNdWTO6i9VeAxMHYCURoPkOApQFnWFhm/AO0+PYAQvW5BurGFv7rU2Ax82fdzYkI4fA39Dlr85C7bvkANouHqrFuYn0hWWokhZYmbk+KGpC2QohssNfpjsQg5/juMA7xqboLutvJ/iHaJjMv0/PvTrr5NAb15r/eHAcz9C4G5HqXntUZPKzMiGvcQQQzzovQEps2OBmMp8n3sVdmdmdVqo3AdDeHNEOsbGkvNmn39WhQn6myaOfj/PwbbycmeZ5jh9SywDJ7IQ5XTADM1/5OoQFd2ec9whKLBPWrF+1YYWQX6OozxXxJTMu3mJOO/nyRdZ8s08Na3DWd9EnxrrQuSff+CV0K7lD0pznoViSaTgDKOXnGtxNIMCj8oUBfY2GBNwiqhLgEC1eaainxQizR+ObXcrdmRH3D4iIHa8QHpYMrGfoi5";
    const int MaxIndex = 32 * 1024 * 1024;
    internal const long AssetLimit = 2L * 1024 * 1024 * 1024;

    internal static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    internal static string Hex(byte[] value) => Convert.ToHexStringLower(value);

    internal static string FileHash(string path)
    {
        using var input = File.OpenRead(path);
        return Hex(SHA256.HashData(input));
    }

    internal static string Digest(string value)
    {
        Require(Regex.IsMatch(value, @"\A[0-9a-f]{64}\z"), "Invalid SHA-256");
        return value;
    }

    static JsonObject Signed(string path)
    {
        Require(new FileInfo(path).Length is > 0 and <= MaxIndex, "Invalid catalog size");
        var envelope = JsonNode.Parse(File.ReadAllBytes(path))!;
        byte[] bytes = Convert.FromBase64String((string)envelope["content"]!);
        byte[] signature = Convert.FromBase64String((string)envelope["signature"]!);
        using var verifier = RSA.Create();
        verifier.ImportParameters(new RSAParameters
        {
            Modulus = Convert.FromBase64String(PublicModulus), Exponent = [1, 0, 1]
        });
        Require(verifier.VerifyData(bytes, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1),
            "Invalid Aozora catalog signature");
        var body = JsonNode.Parse(bytes)!.AsObject();
        int format = (int)body["format"]!;
        Require(format is 1 or 2 && (int)body["minimumInstaller"]! == format &&
            (long)body["version"]! > 0 && !(bool)body["testOnly"]!, "Expected a signed production resource file");
        return body;
    }

    internal static JsonObject Read(string path)
    {
        var body = Signed(path);
        if ((int)body["format"]! == 2)
        {
            string latest = Path.Combine(Path.GetDirectoryName(path)!, "latest.json");
            Require(new FileInfo(latest).Length <= 65536, "Version descriptor too large");
            var pointer = Signed(latest);
            Require((int)pointer["format"]! == 2 && (long)pointer["version"]! == (long)body["version"]! &&
                (long)pointer["catalogBytes"]! == new FileInfo(path).Length &&
                (string)pointer["catalogSha256"]! == FileHash(path), "Version descriptor does not match the catalog");
        }
        return body;
    }

    internal static void CheckPacks(string folder, JsonObject body, string? history = null)
    {
        var packs = body["packs"]!.AsObject();
        var parts = body["parts"]!.AsObject();
        var groups = parts.ToLookup(p => (string)p.Value!["pack"]!);
        var scenes = body["scenes"]!.AsArray();
        var keys = new HashSet<string>();
        var wanted = new HashSet<string>();
        long version = (long)body["version"]!;
        bool full = (int)body["format"]! == 2;
        if (full) FullInventory.Validate(body, wanted);
        foreach (var row in scenes)
        {
            string key = (string)row!["key"]!;
            Require(Regex.IsMatch(key, @"\A(Home|Scenario)/[1-9][0-9]*\z") && keys.Add(key), "Invalid or duplicate scene");
            Require((long)row["version"]! >= 1 && (long)row["version"]! <= version, "Invalid scene version");
            Require(row["files"]!["scene.json"] != null, "Scene missing: " + key);
            foreach (var file in row["files"]!.AsObject())
            {
                LibraryArchive.CheckCatalogPath($"scenes/{key.ToLowerInvariant()}/{file.Key}");
                wanted.Add(Digest((string)file.Value!));
            }
            if (full) continue;
            foreach (var entry in row["assets"]!.AsObject())
            {
                string hash = (string)entry.Value!["sha256"]!;
                Require((long)entry.Value["bytes"]! == (long)parts[hash]!["bytes"]!, "Object length mismatch");
                wanted.Add(hash);
            }
        }
        Require((full || keys.Count > 0) && wanted.SetEquals(parts.Select(p => p.Key)), "Inconsistent resource references");
        Require(groups.Select(g => g.Key).ToHashSet().SetEquals(packs.Select(p => p.Key)), "Inconsistent pack references");
        var buffer = new byte[128 * 1024];
        foreach (var (hash, pack) in packs)
        {
            long number = (long)pack!["version"]!;
            Require(number > 0 && number <= version, "Invalid pack release");
            var name = Digest(hash) + ".ldpack";
            var file = number == version ? Path.Combine(folder, name)
                : Path.GetFullPath(Path.Combine(history ?? Path.Combine(folder, ".."), "resources-" + number, name));
            using var input = File.OpenRead(file);
            Require(input.Length is > 0 and < AssetLimit && input.Length == (long)pack["bytes"]!, "Invalid size: " + name);
            Require(FileHash(file) == hash, "Invalid pack hash: " + name);
            long end = 0;
            foreach (var (digest, part) in groups[hash].OrderBy(p => (long)p.Value!["offset"]!))
            {
                long start = (long)part!["offset"]!, size = (long)part["bytes"]!;
                Require(size > 0 && start >= end && start <= input.Length - size, "Invalid range: " + digest);
                if (number == version) Require(start == end, "Unreferenced data in new pack");
                input.Position = start;
                using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                end = start + size;
                while (input.Position < end)
                {
                    int n = (int)Math.Min(buffer.Length, end - input.Position);
                    input.ReadExactly(buffer, 0, n);
                    sha.AppendData(buffer, 0, n);
                }
                Require(Hex(sha.GetHashAndReset()) == digest, "Invalid object: " + digest);
            }
            if (number == version) Require(end == input.Length, "Trailing data in new pack");
        }
        Console.WriteLine($"Verified {keys.Count} scenes, {parts.Count} parts, {packs.Count} packs.");
    }
}
