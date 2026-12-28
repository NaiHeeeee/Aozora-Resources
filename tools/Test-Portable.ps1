#requires -Version 7.2
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PlayerZip,
    [Parameter(Mandatory)][string] $Work
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
if (Test-Path -LiteralPath $Work) { throw 'Choose a new test directory' }
$root = (New-Item -ItemType Directory -Path $Work).FullName
$original = (Resolve-Path -LiteralPath $PlayerZip).ProviderPath
$folder = Split-Path -LiteralPath $original
$player = Join-Path $root 'Aozora-Windows-x64.zip'
$source = Join-Path $root 'Aozora-source.zip'
$table = Join-Path $root 'SHA256SUMS.txt'
$tool = "$PSScriptRoot\bin\Release\net9.0\ReleaseTool.dll"
Copy-Item -LiteralPath $original -Destination $player
Copy-Item -LiteralPath "$folder\Aozora-source.zip", "$folder\SHA256SUMS.txt" -Destination $root

function Get-TextDigest([string]$Text) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($Text))).ToLowerInvariant()
}
function Get-EntryDigest($Zip, [string]$Path) {
    $stream = $Zip.GetEntry($Path).Open()
    try { [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) } finally { $stream.Dispose() }
}
function New-Volume([string]$Name, [System.Collections.IDictionary]$Data) {
    $path = Join-Path $root "$Name.zip"
    $zip = [IO.Compression.ZipFile]::Open($path, 'Create')
    try {
        foreach ($item in $Data.GetEnumerator()) {
            $out = $zip.CreateEntry("AozoraLibrary/$($item.Key)").Open()
            try { $out.Write([Text.Encoding]::UTF8.GetBytes($item.Value)) } finally { $out.Dispose() }
        }
    } finally { $zip.Dispose() }
    $path
}
function Assert-Rejected([string]$Name, [string[]]$Volumes, [string]$Message) {
    $target = Join-Path $root "$Name.zip"
    $errorText = dotnet $tool portable $player $target @Volumes 2>&1 | Out-String
    if (!$LASTEXITCODE -or $errorText -notmatch $Message -or (Test-Path -LiteralPath $target) -or
        (Test-Path -LiteralPath "$target.sha256") -or (Get-ChildItem -LiteralPath $root -Filter '*.partial*')) {
        throw "Expected rejection without output for $Name. $errorText"
    }
    "PASS reject $Name"
}
function Set-TestChecksums {
    $lines = foreach ($file in $player, $source) {
        (Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($file)
    }
    [IO.File]::WriteAllLines($table, [string[]]$lines)
}

# Minimal catalog and one opaque test object. No game files or signing keys required.
$digest = Get-TextDigest 'data'
$path = "objects/images/$($digest.Substring(0, 2))/$digest.png"
$objects = [ordered]@{ $path = 'data' }
$docs = [ordered]@{
    'assets.json' = '{"test":{"kind":"image","bytes":4,"sha256":"' + $digest + '"}}'
    'music.json' = '{"tracks":[]}'
    'artwork.json' = '{"covers":[],"portraits":[],"schools":[]}'
    'scenes/home/1/scene.json' = '{}'
}
$hashes = [ordered]@{}
foreach ($row in $docs.GetEnumerator()) { $hashes[$row.Key] = Get-TextDigest $row.Value }
$index = @{ files = $hashes; scenes = @(@{ kind = 'home'; id = '1' }) } | ConvertTo-Json -Depth 5 -Compress
$hash = Get-TextDigest $index
$revision = "update-1-$($hash.Substring(0, 32))"
$pointer = @{ format = 1; revision = $revision; indexSha256 = $hash } | ConvertTo-Json -Compress
$meta = [ordered]@{ "catalogs/$revision/index.json" = $index }
foreach ($row in $docs.GetEnumerator()) { $meta["catalogs/$revision/$($row.Key)"] = $row.Value }
$meta["receipts/$revision.json"] = $pointer
$meta['library.json'] = $pointer
$first = New-Volume 'first' $objects
$last = New-Volume 'last' $meta
$single = New-Volume 'one' ($objects + $meta)
$combined = Join-Path $root '整合包 (two).zip'
$one = Join-Path $root 'single output.zip'
& "$PSScriptRoot\New-Portable.ps1" -PlayerZip $player -LibraryZip $first,$last -Destination $combined | Out-Null
& "$PSScriptRoot\New-Portable.ps1" -PlayerZip $player -LibraryZip $single -Destination $one | Out-Null
$actual = (Get-FileHash -LiteralPath $combined).Hash
if ($actual -cne (Get-FileHash -LiteralPath $one).Hash -or
    [IO.File]::ReadAllText("$combined.sha256") -cne ($actual.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($combined) + [char]10)) {
    throw 'Output or SHA-256 mismatch'
}
$base = [IO.Compression.ZipFile]::OpenRead($player)
$zip = [IO.Compression.ZipFile]::OpenRead($combined)
try {
    foreach ($entry in $base.Entries) {
        if ((Get-EntryDigest $base $entry.FullName) -cne (Get-EntryDigest $zip "Aozora/$($entry.FullName)")) {
            throw "Changed player member $($entry.FullName)"
        }
    }
    foreach ($name in 'LICENSE', 'THIRD-PARTY-LICENSES.txt') {
        if ((Get-EntryDigest $base $name) -cne (Get-EntryDigest $zip $name)) { throw "Missing root $name" }
    }
    foreach ($file in $source, $table) {
        if ((Get-EntryDigest $zip "Aozora/$([IO.Path]::GetFileName($file))") -cne (Get-FileHash -LiteralPath $file).Hash) {
            throw 'Changed client companion'
        }
    }
    $reader = [IO.StreamReader]::new($zip.GetEntry('Aozora/启动晴窗.cmd').Open())
    try { $cmd = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $spine = $null -ne $base.GetEntry('Resources/Runtime/Aozora_Data/Managed/Aozora.SpineUnity.dll')
    $reader = [IO.StreamReader]::new($zip.GetEntry('Aozora/开始使用.txt').Open())
    try { $helpText = $reader.ReadToEnd() } finally { $reader.Dispose() }
    if ($helpText.Contains('Spine 播放版') -ne $spine -or $helpText.Contains('不能播放互动壁纸') -eq $spine) {
        throw 'Wrong client edition in portable instructions'
    }
    if (!$cmd.Contains('"%~dp0Aozora.exe" --source "%~dp0AozoraLibrary"') -or
        $zip.GetEntry('Aozora/Resources/Library.txt').Length -ne 0 -or
        !$zip.GetEntry('Aozora/开始使用.txt') -or !$zip.GetEntry('Aozora/AozoraLibrary/library.json')) {
        throw 'Invalid launch layout'
    }
} finally { $zip.Dispose(); $base.Dispose() }
'PASS single and split archives, client, notices, source, SHA-256 and launcher'
Assert-Rejected 'missing-pointer' $first 'library.json'
Assert-Rejected 'missing-object' $last 'Missing or truncated object'
Assert-Rejected 'duplicate' @($first, $single) 'duplicate ZIP member'
Assert-Rejected 'unsafe' @($single, (New-Volume 'escape' @{ '../outside' = 'x' })) 'Unexpected or duplicate'
Assert-Rejected 'unlisted' @($single, (New-Volume 'extra' @{ 'other' = 'x' })) 'extra library files'
Assert-Rejected 'bad-bytes' @((New-Volume 'damaged' @{ $path = 'fake' }), $last) 'Invalid library hash'
$meta["receipts/$revision.json"] = '{}'
Assert-Rejected 'bad-receipt' @($first, (New-Volume 'receipt' $meta)) 'Receipt mismatch'
foreach ($suffix in '', '.sha256') {
    $target = Join-Path $root "occupied$suffix.zip"
    [IO.File]::WriteAllText("$target$suffix", 'keep')
    $errorText = dotnet $tool portable $player $target $single 2>&1 | Out-String
    if (!$LASTEXITCODE -or $errorText -notmatch 'already exists' -or [IO.File]::ReadAllText("$target$suffix") -cne 'keep' -or
        (Test-Path -LiteralPath $(if ($suffix) { $target } else { "$target.sha256" }))) { throw 'Overwrite guard failed' }
}
'PASS existing ZIP and checksum remain untouched'

# Mutate only copies in the fresh test directory, including checksums for the structural cases.
$z = [IO.Compression.ZipFile]::Open($source, 'Update')
try { $z.GetEntry('Docs/Release.md').Delete() } finally { $z.Dispose() }
Assert-Rejected 'bad-checksum' $single 'Checksum mismatch'
Set-TestChecksums
Assert-Rejected 'wrong-source' $single 'Docs/Release.md'
Copy-Item -LiteralPath "$folder\Aozora-source.zip" -Destination $source
foreach ($name in 'Resources/Notices/WindowsMono/NOTICE.txt','THIRD-PARTY-LICENSES.txt','LICENSE') {
    Copy-Item -LiteralPath $original -Destination $player
    $z = [IO.Compression.ZipFile]::Open($player, 'Update')
    try { $z.GetEntry($name).Delete() } finally { $z.Dispose() }
    Set-TestChecksums
    Assert-Rejected ("missing-" + [IO.Path]::GetFileName($name)) $single ([regex]::Escape($name))
}
if ($spine) {
    Copy-Item -LiteralPath $original -Destination $player
    foreach ($entry in 'Modules/SpineUnity/Spine-LICENSE.txt', 'Modules/SpineUnity/Runtime/Performance.cs') {
        Copy-Item -LiteralPath "$folder\Aozora-source.zip" -Destination $source
        $z = [IO.Compression.ZipFile]::Open($source, 'Update')
        try { $z.GetEntry($entry).Delete() } finally { $z.Dispose() }
        Set-TestChecksums
        Assert-Rejected ("missing-" + [IO.Path]::GetFileName($entry)) $single 'Spine-LICENSE.txt|adapter inventory'
    }
    Copy-Item -LiteralPath "$folder\Aozora-source.zip" -Destination $source
    $z = [IO.Compression.ZipFile]::Open($player, 'Update')
    try {
        $managed = 'Resources/Runtime/Aozora_Data/Managed/'
        $z.GetEntry($managed + 'spine-unity.dll').Delete()
        $replacement = $z.CreateEntry($managed + 'spine-unity.dll').Open()
        $other = $z.GetEntry($managed + 'spine-csharp.dll').Open()
        try { $other.CopyTo($replacement) } finally { $other.Dispose(); $replacement.Dispose() }
    } finally { $z.Dispose() }
    Set-TestChecksums
    Assert-Rejected 'swapped-runtime' $single 'Wrong playback assembly'
    foreach ($entry in 'Resources/Notices/Spine-LICENSE.txt', 'Resources/Runtime/Aozora_Data/Managed/spine-unity.dll', 'Resources/Runtime/Aozora_Data/RuntimeInitializeOnLoads.json') {
        Copy-Item -LiteralPath $original -Destination $player
        $z = [IO.Compression.ZipFile]::Open($player, 'Update')
        try { $z.GetEntry($entry).Delete() } finally { $z.Dispose() }
        Set-TestChecksums
        Assert-Rejected ("missing-player-" + [IO.Path]::GetFileName($entry)) $single 'Spine-LICENSE.txt|Missing playback assembly|RuntimeInitializeOnLoads.json'
    }
}
[IO.File]::Move($source, "$source.saved")
Assert-Rejected 'missing-source' $single 'Aozora-source.zip'
