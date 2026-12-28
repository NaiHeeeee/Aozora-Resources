// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.Json.Nodes;
using static Feed;

internal static class ReleaseFiles
{
    static IEnumerable<string> NewPacks(JsonObject body) =>
        body["packs"]!.AsObject().Where(p => (long)p.Value!["version"]! == (long)body["version"]!)
            .Select(p => Digest(p.Key) + ".ldpack");

    internal static void Stage(string channel, string root, string? library, string? history = null)
    {
        var catalog = Path.Combine(channel, "resources.json");
        var body = Read(catalog);
        long version = (long)body["version"]!;
        Require(history == null || (int)body["format"]! == 2, "Explicit history requires a full catalog");
        var folder = Path.Combine(root, $"resources-{version}");
        Require(!Directory.Exists(folder), "Release directory already exists");
        Directory.CreateDirectory(folder);
        File.Copy(catalog, Path.Combine(folder, "resources.json"));
        if ((int)body["format"]! == 2) File.Copy(Path.Combine(channel, "latest.json"), Path.Combine(folder, "latest.json"));
        foreach (var file in NewPacks(body))
            File.Copy(Path.Combine(channel, file), Path.Combine(folder, file));
        if (library != null) LibraryArchive.Write(library, folder);
        Verify(folder, true, history);
    }

    internal static void Verify(string folder, bool seal, string? history = null)
    {
        var catalog = Path.Combine(folder, "resources.json");
        var body = Read(catalog);
        long version = (long)body["version"]!;
        Require(new DirectoryInfo(folder).Name == $"resources-{version}", "Release tag mismatch");
        CheckPacks(folder, body, history);
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["resources.json"] = FileHash(catalog)
        };
        if ((int)body["format"]! == 2) hashes.Add("latest.json", FileHash(Path.Combine(folder, "latest.json")));
        foreach (var name in NewPacks(body)) hashes.Add(name, name[..64]);
        int parts = Directory.GetFiles(folder, "*.zip").Length;
        for (int n = 1; n <= parts; n++)
        {
            string name = $"Aozora-Library-{version}-{n:D2}.zip";
            string path = Path.Combine(folder, name);
            Require(new FileInfo(path).Length is > 0 and < AssetLimit, "Invalid archive size");
            hashes.Add(name, FileHash(path));
        }
        var expected = hashes.Keys.ToHashSet(StringComparer.Ordinal);
        if (!seal) expected.Add("SHA256SUMS.txt");
        foreach (var path in Directory.EnumerateFileSystemEntries(folder))
        {
            Require((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) == 0 &&
                expected.Remove(Path.GetFileName(path)), "Unexpected release entry: " + path);
        }
        Require(expected.Count == 0 && hashes.Count + 1 <= 1000, "Incomplete release or too many attachments");
        string text = string.Concat(hashes.Select(pair => $"{pair.Value}  {pair.Key}\n"));
        string sums = Path.Combine(folder, "SHA256SUMS.txt");
        if (seal)
        {
            using var writer = new StreamWriter(new FileStream(sums, FileMode.CreateNew));
            writer.Write(text);
        }
        else Require(File.ReadAllText(sums) == text, "Checksum list mismatch");
        Console.WriteLine($"resources-{version}: {hashes.Count + 1} release files, including {parts} ZIPs.");
    }
}
