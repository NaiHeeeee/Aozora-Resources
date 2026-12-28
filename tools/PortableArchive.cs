// SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using static Feed;
using Files = System.Collections.Generic.Dictionary<string, System.IO.Compression.ZipArchiveEntry>;

internal static class PortableArchive
{
    const string Player = "Aozora-Windows-x64.zip";
    const string Source = "Aozora-source.zip";
    const string Sums = "SHA256SUMS.txt";
    const string Library = "AozoraLibrary/";
    const string ThirdParty = "THIRD-PARTY-LICENSES.txt";
    // Reviewed client notices. Recheck the upstream terms before updating either digest.
    const string MplHash = "fab3dd6bdab226f1c08630b1dd917e11fcb4ec5e1e020e2c16f83a0a13863e85";
    const string TermsHash = "1ea07cf6c5893e19332ef90bd35a5c1265752694b1103b5fc546444497e86e5a";
    const string SpineTermsHash = "24f517153a2b090abc002972d4ec13f6aec3ac002c88d764b9067f2da1457a7e";
    const string Module = "Modules/SpineUnity/";
    const string SpineTerms = "Resources/Notices/Spine-LICENSE.txt";
    const string Data = "Resources/Runtime/Aozora_Data/";
    const string Launcher = """
        @echo off
        setlocal DisableDelayedExpansion
        start "" /D "%~dp0" "%~dp0Aozora.exe" --source "%~dp0AozoraLibrary"
        """;
    static string Help(bool spine) => $"""
        晴窗 Aozora · Windows x64 {(spine ? "Spine 播放版" : "基础版")}与本地资源库

        将整个 ZIP 解压到新目录，双击 Aozora\启动晴窗.cmd 打开随包库。
        也可在 Aozora.exe 中选择「打开资源库」，指定同级 AozoraLibrary。
        直接运行程序可能打开上次保存的库。导入前请备份，勿覆盖个人库。
        {(spine ? "已集成 Spine 播放模块。选择场景并调整音量后，可点击「设为壁纸」。" : "基础版仅管理资源，不能播放互动壁纸。")}
        可直接使用随包库。联网后在「资源管理」中点击「检查更新」，确认后才下载。
        使用说明、版本说明和隐私说明见 Resources\Docs。

        晴窗是非官方工具，与游戏权利人无隶属关系。游戏素材归各自权利人。
        此本地整合包包含外部提供的资源。代码许可不授予素材再分发权。
        主程序自有代码适用 MPL-2.0，条款见 LICENSE，对应源码见 Aozora-source.zip。
        源码仓库 https://github.com/NaiHeeeee/Aozora
        Unity 等组件保留各自条款，见 THIRD-PARTY-LICENSES.txt 和 Resources\Notices。
        spine-unity 适用专有许可，集成或二次开发含 Spine 的版本须自备有效的 Spine Editor 许可证。
        独立制包工具采用 GPL-3.0-or-later，未编入客户端。
        SHA256SUMS.txt 记录原始程序包和源码包的摘要。整合包请核对外部同名 .sha256。
        """;

    internal static void Write(string player, string destination, string[] libraries)
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(player))!;
        Require(Path.GetFileName(player) == Player, "Expected " + Player);
        Require(Path.GetExtension(destination).Equals(".zip", StringComparison.OrdinalIgnoreCase) &&
            Path.GetFileName(destination).IndexOfAny(['\r', '\n']) < 0, "Expected ZIP destination");
        string sidecar = destination + ".sha256";
        Require(!Path.Exists(destination) && !Path.Exists(sidecar), "Output or checksum already exists");
        string tablePath = Path.Combine(folder, Sums);
        Require(new FileInfo(tablePath).Length is > 0 and <= 512, "Expected two checksums");
        byte[] sums = File.ReadAllBytes(tablePath);
        var hashes = Encoding.UTF8.GetString(sums).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.TrimEnd('\r').Split("  ", StringSplitOptions.None))
            .ToDictionary(row => row.Length == 2 ? row[1] : throw new InvalidDataException("Invalid checksum line"),
                row => Digest(row[0]));
        Require(hashes.Count == 2 && hashes.ContainsKey(Player) && hashes.ContainsKey(Source), "Expected paired checksums");
        using var playerFile = File.OpenRead(player);
        using var sourceFile = File.OpenRead(Path.Combine(folder, Source));
        foreach (var (file, name) in new[] { (playerFile, Player), (sourceFile, Source) })
        {
            Require(Hex(SHA256.HashData(file)) == hashes[name], "Checksum mismatch: " + name);
            file.Position = 0;
        }
        using var client = new ZipArchive(playerFile, ZipArchiveMode.Read);
        using var source = new ZipArchive(sourceFile, ZipArchiveMode.Read, leaveOpen: true);
        var app = Members([client]);
        bool spine = CheckClient(app, Members([source], allowDirectories: true));

        var volumes = new List<ZipArchive>();
        string temp = destination + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            foreach (string path in libraries) volumes.Add(ZipFile.OpenRead(path));
            var library = Members(volumes);
            var expected = CheckLibrary(library);
            using (var output = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                foreach (string name in new[] { "LICENSE", ThirdParty })
                    Copy(app[name], output, name);
                foreach (var (name, entry) in app) Copy(entry, output, "Aozora/" + name);
                sourceFile.Position = 0;
                using (var nested = Add(output, "Aozora/" + Source, true)) sourceFile.CopyTo(nested);
                using (var table = Add(output, "Aozora/" + Sums)) table.Write(sums);
                Text(output, "启动晴窗.cmd", Launcher);
                Text(output, "开始使用.txt", Help(spine));
                foreach (var (name, entry) in library)
                    Copy(entry, output, "Aozora/" + name, expected[name]);
            }
            string checksum = $"{FileHash(temp)}  {Path.GetFileName(destination)}\n";
            using (var writer = new StreamWriter(new FileStream(temp + ".sha256", FileMode.CreateNew)))
                writer.Write(checksum);
            File.Move(temp, destination);
            try { File.Move(temp + ".sha256", sidecar); }
            catch { File.Move(destination, temp); throw; }
            Console.WriteLine($"Packaged {app.Count} client files and {library.Count} library files with {Source}.");
        }
        finally
        {
            foreach (var volume in volumes) volume.Dispose();
            File.Delete(temp);
            File.Delete(temp + ".sha256");
        }
    }

    static Files Members(IEnumerable<ZipArchive> inputs, bool allowDirectories = false)
    {
        var files = new Files(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var zip in inputs)
        {
            Require(zip.Entries.Count > 0, "Empty ZIP");
            foreach (var entry in zip.Entries)
            {
                string name = entry.FullName;
                bool dir = name.EndsWith('/');
                string path = dir ? name[..^1] : name;
                int unixType = (entry.ExternalAttributes >> 16) & 0xf000;
                Require((!dir || (allowDirectories && entry.Length == 0)) &&
                    entry.Length <= LibraryArchive.PayloadLimit && (entry.ExternalAttributes & 0x400) == 0 &&
                    (dir || (entry.ExternalAttributes & 0x10) == 0) &&
                    (unixType == 0 || unixType == (dir ? 0x4000 : 0x8000)) &&
                    !Regex.IsMatch(path, @"[\\:<>\x00-\x1f""|?*]|(?:^|/)(?:con|prn|aux|nul|com[1-9]|lpt[1-9])(?:\.|/|$)", RegexOptions.IgnoreCase) &&
                    path.Split('/').All(p => p.Length > 0 && !p.EndsWith('.') && !p.EndsWith(' ')) && seen.Add(path),
                    "Unexpected or duplicate ZIP member: " + name);
                if (!dir) files.Add(name, entry);
            }
        }
        return files;
    }

    static byte[] ReadEntry(Files files, string name)
    {
        Require(files.ContainsKey(name), "Missing file: " + name);
        var entry = files[name];
        Require(entry.Length is > 0 and <= 32 * 1024 * 1024, "Invalid metadata length: " + name);
        byte[] buffer = new byte[entry.Length];
        using var input = entry.Open();
        input.ReadExactly(buffer);
        Require(input.ReadByte() == -1, "Incorrect ZIP length: " + name);
        return buffer;
    }

    static bool CheckClient(Files app, Files source)
    {
        bool spine = app.ContainsKey(Data + "Managed/Aozora.SpineUnity.dll");
        var approved = new HashSet<string>(StringComparer.Ordinal);
        if (spine)
        {
            foreach (string assembly in new[] { "Aozora.SpineUnity", "BlueArchive", "spine-csharp", "spine-unity", "spine-timeline" })
            {
                string path = Data + "Managed/" + assembly + ".dll";
                Require(app.TryGetValue(path, out var file) && file.Length > 0, "Missing playback assembly: " + assembly);
                using var image = new PEReader(new MemoryStream(ReadEntry(app, path)));
                var metadata = image.GetMetadataReader();
                Require(metadata.GetString(metadata.GetAssemblyDefinition().Name) == assembly, "Wrong playback assembly: " + assembly);
                approved.Add(path);
            }
            approved.Add(SpineTerms);
            Require(Hex(SHA256.HashData(ReadEntry(app, SpineTerms))) == SpineTermsHash &&
                ReadEntry(app, SpineTerms).SequenceEqual(ReadEntry(source, Module + "Spine-LICENSE.txt")), "Spine license mismatch");
            // Review the adapter layout independently of edits to covered source files.
            var names = source.Keys.Where(n => n.StartsWith(Module, StringComparison.Ordinal)).Order(StringComparer.Ordinal);
            Require(Hex(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', names)))) ==
                "fbcb53d3d682b9f6dd20cf29d97516a36f19a2761163043b3bdf250bf866a3ec", "Unexpected Spine adapter inventory");
            Require(JsonNode.Parse(ReadEntry(source, Module + "package.json"))!["name"]?.GetValue<string>() ==
                "com.aozora.spine-unity", "Unexpected Spine adapter package");
            Require(Hex(SHA256.HashData(ReadEntry(source, Module + "versions.json"))) ==
                "d8aa9342007f83698c64b2014f2097a5b62672c447e7a3d565ac1b30e634409f", "Unexpected Spine dependency list");
        }
        var startup = JsonNode.Parse(ReadEntry(app, Data + "RuntimeInitializeOnLoads.json"))!["root"]!.AsArray();
        var registered = startup.Where(r => (string?)r?["assemblyName"] == "Aozora.SpineUnity").ToArray();
        Require(registered.Length == (spine ? 1 : 0) && (!spine ||
            ((string?)registered[0]!["nameSpace"] == "LumaDeck" && (string?)registered[0]!["className"] == "Performance" &&
             (string?)registered[0]!["methodName"] == "Register" && (int?)registered[0]!["loadTypes"] == 1)), "Unexpected Spine registration");
        foreach (string name in app.Keys)
        {
            Require(name is "Aozora.exe" or "LICENSE" or ThirdParty or "Resources/Library.txt" ||
                name is "Resources/Docs/Release.md" or "Resources/Docs/Aozora.md" or "Resources/Docs/PRIVACY.md" ||
                name.StartsWith("Resources/Notices/", StringComparison.Ordinal) ||
                name.StartsWith("Resources/Runtime/", StringComparison.Ordinal), "Unexpected client file: " + name);
            if (Regex.IsMatch(name, @"(?:^|/)(?:Spine-LICENSE\.txt|(?:spine[^/]*|BlueArchive|Aozora\.Spine[^/]*)\.dll)$", RegexOptions.IgnoreCase))
                Require(approved.Contains(name), "Unexpected playback file: " + name);
        }
        foreach (string name in source.Keys)
            Require(name.Split('/')[0] is "Assets" or "Docs" or "Notices" or "Packages" or "ProjectSettings" or
                "Tests" or "Tools" or ".gitattributes" or ".gitignore" or "Build.ps1" or "Check.ps1" or "Pack.ps1" or "Release.ps1" or
                "LICENSE" or "README.md" or ThirdParty or "THIRD-PARTY.md" ||
                (spine && name.StartsWith(Module, StringComparison.Ordinal)), "Unexpected source file: " + name);
        foreach (string name in app.Keys.Concat(source.Keys))
            Require(!Regex.IsMatch(name, @"(?:^|/)(?:Assets/Spine|\.git|\.local|spine-runtimes[^/]*)(?:/|$)|\.(?:pem|pfx|key|ldpack|bundle|ogg|zip)$", RegexOptions.IgnoreCase) &&
                (!Regex.IsMatch(name, @"(?:^|/)Modules(?:/|$)", RegexOptions.IgnoreCase) || (spine && name.StartsWith(Module, StringComparison.Ordinal))) &&
                (!source.ContainsKey(name) || !Regex.IsMatch(name, @"\.(?:exe|dll)$", RegexOptions.IgnoreCase)), "Unexpected package file: " + name);
        foreach (string name in new[] { "Aozora.exe", "Resources/Runtime/Aozora.exe", "Resources/Runtime/UnityPlayer.dll",
            "Resources/Runtime/Aozora_Data/Managed/Assembly-CSharp.dll", "Resources/Runtime/Aozora_Data/Managed/LumaDeck.Core.dll",
            "Resources/Runtime/Aozora_Data/Managed/Aozora.Playback.dll", "Resources/Notices/WindowsMono/NOTICE.txt",
            "Resources/Notices/WindowsMono/Player-Windows-Mono-6000.3.31f1.pdf",
            "Resources/Notices/WindowsMono/dos437.txt", "Resources/Notices/WindowsMono/Unity-Companion-License-v1.4.txt" })
            Require(app.TryGetValue(name, out var file) && file.Length > 0, "Missing client file: " + name);
        foreach (string name in new[] { "Build.ps1", "Pack.ps1", "README.md", "Assets/Player/Viewer.cs", "Tools/AozoraLauncher/Launcher.cpp" })
            Require(source.TryGetValue(name, out var file) && file.Length > 0, "Missing source file: " + name);
        Require(app["Resources/Library.txt"].Length == 0 &&
            Encoding.UTF8.GetString(ReadEntry(app, "Resources/Runtime/Aozora_Data/app.info")) == "Aozora Desktop\n晴窗 Aozora",
            "Expected unconfigured Aozora client");
        Require(Hex(SHA256.HashData(ReadEntry(app, "LICENSE"))) == MplHash &&
            Hex(SHA256.HashData(ReadEntry(app, ThirdParty))) == TermsHash,
            "Unrecognized client licenses");
        var noticesInSource = source.Keys.Where(n => n.StartsWith("Notices/", StringComparison.Ordinal)).ToHashSet();
        Require(noticesInSource.SetEquals(app.Keys.Where(n => n.StartsWith("Resources/Notices/", StringComparison.Ordinal)
            && n != "Resources/Notices/THIRD-PARTY.md" && n != SpineTerms).Select(n => n["Resources/".Length..])), "Notice inventory mismatch");
        foreach (string name in new[] { "LICENSE", ThirdParty, "Docs/Release.md", "Docs/Aozora.md", "Docs/PRIVACY.md" }
            .Concat(noticesInSource))
        {
            var deployed = name is "LICENSE" or ThirdParty ? name : "Resources/" + name;
            Require(ReadEntry(source, name).SequenceEqual(ReadEntry(app, deployed)), "Client/source mismatch: " + name);
        }
        string notices = Encoding.UTF8.GetString(ReadEntry(source, "THIRD-PARTY.md"))
            .Replace("](Notices/", "](").Replace("](THIRD-PARTY-LICENSES.txt)", "](../../THIRD-PARTY-LICENSES.txt)");
        if (spine) notices += "\n本版包含可选的 Spine Unity 播放模块。参见 [Spine Runtimes License Agreement](Spine-LICENSE.txt)。\n";
        Require(notices == Encoding.UTF8.GetString(ReadEntry(app, "Resources/Notices/THIRD-PARTY.md")), "Notice mismatch");
        return spine;
    }

    static Dictionary<string, string> CheckLibrary(Files files)
    {
        var expected = new Dictionary<string, string>();
        byte[] pointer = ReadEntry(files, Library + "library.json");
        var root = JsonNode.Parse(pointer)!.AsObject();
        string revision = (string)root["revision"]!;
        string indexHash = Digest((string)root["indexSha256"]!);
        Require(root.Count == 3 && (int)root["format"]! == 1 && revision.Length <= 96 && Regex.IsMatch(revision, @"\Aupdate-[1-9][0-9]*-" + indexHash[..32] + @"\z"),
            "Invalid native revision");
        string receipt = Library + $"receipts/{revision}.json";
        Require(pointer.SequenceEqual(ReadEntry(files, receipt)), "Receipt mismatch");
        expected[receipt] = expected[Library + "library.json"] = Hex(SHA256.HashData(pointer));
        string catalog = Library + $"catalogs/{revision}/";
        expected[catalog + "index.json"] = indexHash;
        JsonObject Metadata(string name)
        {
            byte[] data = ReadEntry(files, catalog + name);
            Require(Hex(SHA256.HashData(data)) == expected[catalog + name], "Invalid catalog hash: " + name);
            return JsonNode.Parse(data)!.AsObject();
        }
        var index = Metadata("index.json");
        var documents = index["files"]!.AsObject();
        var scenes = new HashSet<string>();
        foreach (var item in index["scenes"]!.AsArray())
        {
            string key = $"scenes/{(string)item!["kind"]!}/{(string)item["id"]!}/";
            Require(scenes.Add(key) && documents.ContainsKey(key + "scene.json"), "Missing or duplicate scene: " + key);
        }
        Require(scenes.Count > 0 && documents.ContainsKey("music.json") && documents.ContainsKey("artwork.json") &&
            documents.ContainsKey("assets.json"), "Incomplete library index");
        foreach (var (name, hash) in documents)
        {
            LibraryArchive.CheckCatalogPath(name);
            if (name.StartsWith("scenes/", StringComparison.Ordinal))
                Require(scenes.Contains(string.Join('/', name.Split('/').Take(3)) + "/"), "Unlisted scene: " + name);
            expected.Add(catalog + name, Digest((string)hash!));
        }
        foreach (var (_, asset) in Metadata("assets.json"))
        {
            string digest = Digest((string)asset!["sha256"]!);
            string path = Library + LibraryArchive.ObjectPath(asset, digest);
            Require(files.TryGetValue(path, out var file) && file.Length > 0 && file.Length == (long)asset["bytes"]!,
                "Missing or truncated object: " + path);
            expected[path] = digest;
        }
        Require(expected.Count == files.Count && expected.Keys.All(files.ContainsKey), "Missing or extra library files");
        return expected;
    }

    static Stream Add(ZipArchive output, string name, bool store = false)
    {
        var entry = output.CreateEntry(name, store ? CompressionLevel.NoCompression : CompressionLevel.Optimal);
        entry.LastWriteTime = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
        return entry.Open();
    }

    static void Text(ZipArchive output, string name, string text)
    {
        using var stream = Add(output, "Aozora/" + name);
        stream.Write(Encoding.UTF8.GetBytes(text.ReplaceLineEndings("\r\n") + "\r\n"));
    }

    static void Copy(ZipArchiveEntry entry, ZipArchive output, string name, string? expected = null)
    {
        using var source = entry.Open();
        using var target = Add(output, name, entry.FullName.StartsWith(Library + "objects/", StringComparison.Ordinal));
        using var hash = expected == null ? null : IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> buffer = stackalloc byte[16 * 1024];
        long remaining = entry.Length;
        while (remaining > 0)
        {
            int count = (int)Math.Min(remaining, buffer.Length);
            var chunk = buffer[..count];
            source.ReadExactly(chunk);
            hash?.AppendData(chunk);
            target.Write(chunk);
            remaining -= count;
        }
        Require(source.ReadByte() == -1, "Incorrect ZIP length: " + entry.FullName);
        if (hash != null) Require(Hex(hash.GetHashAndReset()) == expected, "Invalid library hash: " + entry.FullName);
    }
}
