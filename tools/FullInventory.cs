// SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Feed;

internal static class FullInventory
{
    static readonly string[] Groups = ["portraits", "covers", "schools"];

    internal static void Validate(JsonObject body, HashSet<string> wanted)
    {
        var assets = body["assets"]!.AsObject();
        var parts = body["parts"]!.AsObject();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var tracks = new HashSet<string>(StringComparer.Ordinal);
        var groups = new HashSet<string>(StringComparer.Ordinal);
        var bundles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        long version = (long)body["version"]!;
        foreach (var (id, asset) in assets)
        {
            Require(Regex.IsMatch(id, @"\A[a-z0-9][a-z0-9_.-]{0,159}\z"), "Bad object id");
            string sha = Digest((string)asset!["sha256"]!);
            LibraryArchive.ObjectPath(asset, sha);
            Require((long)asset["bytes"]! == (long)parts[sha]!["bytes"]!, "Object length mismatch");
            if (asset["unityId"] is JsonNode cab)
            {
                string name = cab.GetValue<string>();
                Require(!bundles.TryGetValue(name, out var other) || other == sha, "Bundle identifier collision");
                bundles[name] = sha;
            }
            wanted.Add(sha);
        }
        foreach (string table in new[] { "music", "artwork", "scenes" })
        {
            foreach (var entry in body[table]!.AsArray())
            {
                string key = (string)entry!["key"]!;
                long revision = (long)entry["version"]!;
                Require(revision > 0 && revision <= version, "Bad version for " + key);
                var list = entry["assetIds"]!.AsArray().Select(n => (string)n!).ToArray();
                Require(list.Distinct().Count() == list.Length && list.All(assets.ContainsKey), "Invalid asset list " + key);
                used.UnionWith(list);
                if (table == "music")
                {
                    var track = entry["track"]!;
                    string id = (string)track["id"]!;
                    Require(key == "Music/" + id && Regex.IsMatch(id, @"\A[1-9][0-9]*\z") && tracks.Add(id) &&
                        list.Length == 1 && (string)track["asset"]! == list[0] && (string)assets[list[0]]!["kind"]! == "audio",
                        "Invalid or duplicate track " + key);
                }
                else if (table == "artwork")
                    Require(groups.Add(key) && list.All(id => (string)assets[id]!["kind"]! == "bundle"), "Bad atlas " + key);
                else if (entry["musicId"] is JsonNode music) Require(tracks.Contains(music.GetValue<string>()), "Missing track " + key);
            }
        }
        Require(groups.SetEquals(Groups.Select(g => "Artwork/" + g)) && used.Count == assets.Count,
            "Missing atlas group or unused assets");
        Console.WriteLine($"Verified {tracks.Count} tracks, {groups.Count} artwork groups, {used.Count} asset IDs.");
    }

    internal static void Compare(JsonObject feed, JsonObject assets, JsonObject music, JsonObject artwork)
    {
        Validate(feed, new HashSet<string>());
        Require(JsonNode.DeepEquals(feed["assets"], assets), "Object inventory changed");
        var tracks = music["tracks"]!.AsArray().ToDictionary(t => (string)t!["id"]!);
        Require(tracks.Count == feed["music"]!.AsArray().Count, "Music library changed");
        foreach (var entry in feed["music"]!.AsArray())
        {
            var track = entry!["track"]!;
            Require(JsonNode.DeepEquals(track, tracks[(string)track["id"]!]), "Music metadata changed");
        }
        foreach (var group in feed["artwork"]!.AsArray())
            Require(JsonNode.DeepEquals(group!["assetIds"], artwork[((string)group["key"]!)[8..]]), "Artwork order changed");
    }
}
