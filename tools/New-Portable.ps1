#requires -Version 7.2
# SPDX-License-Identifier: GPL-3.0-or-later
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string] $PlayerZip,
    [Parameter(Mandatory)][string] $LibraryZip,
    [Parameter(Mandatory)][string] $Destination
)
$ErrorActionPreference = 'Stop'
$start = @'
@echo off
setlocal DisableDelayedExpansion
start "" /D "%~dp0" "%~dp0Aozora.exe" --source "%~dp0AozoraLibrary"
'@
$help = @'
晴窗 Aozora · Windows x64 完整版

请先解压整个 Aozora 文件夹。双击「启动晴窗.cmd」打开随包资源库。
如已保存其他库，直接运行 Aozora.exe 会优先使用上次保存的位置。
也可以在客户端选择「打开资源库」，指定与启动程序同级的 AozoraLibrary。

首次运行请完成引导，默认静音。按 M 切换静音，按 Tab 隐藏或显示界面。
请将完整包解压到新目录，保留已有的资源库和个人设置。
使用说明见 Resources\Docs\Aozora.md。授权声明见 Resources\Notices。
'@
function Add-TextEntry([string]$Name, [string]$Text, [Text.Encoding]$Encoding) {
    $entry = $archive.CreateEntry("Aozora/$Name")
    $entry.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
    $writer = [IO.StreamWriter]::new($entry.Open(), $Encoding)
    try { $writer.WriteLine(($Text -replace '\r?\n', "`r`n")) } finally { $writer.Dispose() }
}
$target = [IO.Path]::GetFullPath($Destination)
if (Test-Path -LiteralPath "$target.sha256") { throw 'Checksum already exists' }
$inputPlayer = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $PlayerZip).Path)
$inputLibrary = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $LibraryZip).Path)
try {
    if (!$inputPlayer.GetEntry('Aozora.exe') -or !$inputPlayer.GetEntry('Resources/Runtime/Aozora.exe') -or
        !$inputLibrary.GetEntry('AozoraLibrary/library.json')) { throw 'Invalid player or library archive' }
    $archive = [IO.Compression.ZipFile]::Open($target, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($zip in $inputPlayer,$inputLibrary) {
            foreach ($file in $zip.Entries) {
                $name = $file.FullName
                $allowed = if ($zip -eq $inputPlayer) { '^(Aozora\.exe$|Resources/)' } else { '^AozoraLibrary/' }
                if ($name -notmatch $allowed -or $name -match '(^|/)\.\.?(/|$)|[:\\]' -or !$seen.Add($name)) {
                    throw "Unexpected archive member $name"
                }
                if ($name -eq 'Resources/Library.txt') { continue }
                $level = if ($name.StartsWith('AozoraLibrary/objects/')) { 'NoCompression' } else { 'Optimal' }
                $entry = $archive.CreateEntry("Aozora/$name", [IO.Compression.CompressionLevel]$level)
                $entry.LastWriteTime = $file.LastWriteTime
                $inputStream = $file.Open()
                $outputStream = $entry.Open()
                try { $inputStream.CopyTo($outputStream) } finally { $outputStream.Dispose(); $inputStream.Dispose() }
            }
        }
        Add-TextEntry 'Resources/Library.txt' 'AozoraLibrary' ([Text.Encoding]::ASCII)
        Add-TextEntry '启动晴窗.cmd' $start ([Text.Encoding]::ASCII)
        Add-TextEntry '开始使用.txt' $help ([Text.UTF8Encoding]::new($true))
    } finally { $archive.Dispose() }
} finally { $inputPlayer.Dispose(); $inputLibrary.Dispose() }
$sha = (Get-FileHash -LiteralPath $target).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$target.sha256", "$sha  $([IO.Path]::GetFileName($target))" + [char]10)
Get-Item -LiteralPath $target | Select-Object FullName, Length
