// SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Feed;

internal static class LibraryArchive
{
    internal const long PayloadLimit = 1792L * 1024 * 1024;
    const string Prefix = "AozoraLibrary/";
    static readonly DateTimeOffset FixedTime = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    // Archive only content reachable from the selected native revision.
    // The entry file is in the last ZIP so an incomplete extraction is not an active library.
    internal static void Write(string library, string folder, string? single = null)
    {
        var feed = Read(Path.Combine(folder, "resources.json"));
        long version = (long)feed["version"]!;
        var root = JsonNode.Parse(File.ReadAllBytes(Path.Combine(library, "library.json")))!;
        var sourceId = (string)root["revision"]!;
        Require(Regex.IsMatch(sourceId, @"\A[a-z0-9][a-z0-9_-]{0,95}\z"), "Invalid native revision");
        var path = Path.Combine(library, "catalogs", sourceId);
        var sha = Digest((string)root["indexSha256"]!);
        var revision = $"update-{version}-{sha[..32]}";
        var entry = JsonSerializer.SerializeToUtf8Bytes(new { format = 1, revision, indexSha256 = sha });
        var index = CheckedJson(Path.Combine(path, "index.json"), sha);
        var files = index["files"]!.AsObject();
        var assets = CheckedJson(Path.Combine(path, "assets.json"), (string)files["assets.json"]!);
        if ((int)feed["format"]! == 2)
            FullInventory.Compare(feed, assets, CheckedJson(Path.Combine(path, "music.json"), (string)files["music.json"]!),
                CheckedJson(Path.Combine(path, "artwork.json"), (string)files["artwork.json"]!));
        var names = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (_, asset) in assets)
        {
            var hash = Digest((string)asset!["sha256"]!);
            names[ObjectPath(asset, hash)] = hash;
        }
        var docs = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["index.json"] = sha };
        foreach (var (name, digest) in files)
        {
            CheckCatalogPath(name);
            docs.Add(name, Digest((string)digest!));
        }
        var scenes = feed["scenes"]!.AsArray();
        Require(scenes.Count == index["scenes"]!.AsArray().Count, "Scene inventory changed");
        foreach (var scene in scenes)
            foreach (var (name, digest) in scene!["files"]!.AsObject())
                Require(docs["scenes/" + ((string)scene["key"]!).ToLowerInvariant() + "/" + name] == (string)digest!,
                    "Library does not match signed release");

        int part = 0;
        long size = 0;
        var buffer = new byte[128 * 1024];
        ZipArchive? archive = null;
        var volumes = new List<string>();
        Stream Add(string relative, long length, CompressionLevel level)
        {
            Require(length is > 0 and <= PayloadLimit, "File too large: " + relative);
            if (archive == null || (single == null && size + length > PayloadLimit))
            {
                archive?.Dispose();
                part++;
                var zip = single ?? Path.Combine(folder, $"Aozora-Library-{version}-{part:D2}.zip");
                archive = new ZipArchive(new FileStream(zip, FileMode.CreateNew, FileAccess.Write), ZipArchiveMode.Create);
                volumes.Add(zip);
                size = 0;
            }
            size += length;
            var member = archive.CreateEntry(Prefix + relative, level);
            member.LastWriteTime = FixedTime;
            return member.Open();
        }
        void Copy(string source, string relative, string hash, CompressionLevel level)
        {
            using var input = File.OpenRead(source);
            using var output = Add(relative, input.Length, level);
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int length;
            while ((length = input.Read(buffer)) != 0)
            {
                output.Write(buffer, 0, length);
                digest.AppendData(buffer, 0, length);
            }
            Require(Hex(digest.GetHashAndReset()) == hash, "Source data changed: " + relative);
        }
        try
        {
            foreach (var (name, digest) in names)
                Copy(Path.Combine(library, name), name, digest, CompressionLevel.NoCompression);
            foreach (var (name, digest) in docs)
                Copy(Path.Combine(path, name), $"catalogs/{revision}/{name}", digest, CompressionLevel.Optimal);
            using (var receipt = Add($"receipts/{revision}.json", entry.Length, CompressionLevel.Optimal)) receipt.Write(entry);
            using (var pointer = Add("library.json", entry.Length, CompressionLevel.Optimal)) pointer.Write(entry);
        }
        finally { archive?.Dispose(); }
        if (single == null) Require(volumes.All(p => new FileInfo(p).Length < AssetLimit), "ZIP exceeds release limit");
        Console.WriteLine($"Created {part} ZIPs, {names.Count} objects, {docs.Count} catalog files, revision {revision}.");
    }

    internal static string ObjectPath(JsonNode asset, string hash)
    {
        return (string)asset["kind"]! switch
        {
            "bundle" => $"objects/bundles/{hash[..2]}/{hash}.bundle",
            "audio" => $"objects/audio/{hash[..2]}/{hash}.ogg",
            "image" => $"objects/images/{hash[..2]}/{hash}.png",
            _ => throw new InvalidDataException("Unknown object kind")
        };
    }

    internal static void CheckCatalogPath(string name)
    {
        Require(Regex.IsMatch(name, @"\A(assets|artwork|music|scenes/(home|scenario)/[1-9][0-9]*/(scene|dialogue|voices/(jp|gl|cn)|subtitles/(ja|ko|en|th|zh-Hant|zh-Hans)))\.json\z"),
            "Unexpected catalog file: " + name);
    }

    static JsonObject CheckedJson(string path, string expected)
    {
        var data = File.ReadAllBytes(path);
        Require(Hex(SHA256.HashData(data)) == expected, "Invalid source hash: " + path);
        return JsonNode.Parse(data)!.AsObject();
    }
}
