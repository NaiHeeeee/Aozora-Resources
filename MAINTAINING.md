# 维护正式资源仓库

客户端从 `NaiHeeeee/Aozora-Resources` 的最新正式 Release 获取 `resources.json`。分包使用 `releases/download/resources-<版本>/<SHA256>.ldpack`。Git 只记录文档、构建工具和公开校验表，原生库、签名目录、私钥与附件都保留在工作树外。

## 准备工作

使用 PowerShell 7 和 .NET 9 SDK，从晴窗工程构建 `Tools/ResourceUpdater` 和 `Tools/LibraryTool`。在发布机上使用既有 Windows CNG 签名密钥。不要将私钥导出到仓库，也不要为日常更新更换客户端信任的公钥。

在本仓库根目录运行。下例中的目录均为示例，请准备含现有正式历史附件的 `GitHub` 目录，以及下一版本的完整原生库。当前最新清单引用的每个分包都需要从对应版本目录取到。

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$base = 'D:\AozoraMaintenance'
$updater = "$base\Tools\ResourceUpdater\ResourceUpdater.dll"
$verify = "$base\Tools\LibraryTool\LibraryTool.dll"
$library = "$base\AozoraLibrary"
$history = "$base\GitHub"
$previous = 1
$version = 2
$work = "$base\work-$version"
if (Test-Path -LiteralPath $work) { throw '请换用新工作目录' }
New-Item -ItemType Directory -Path $work | Out-Null
dotnet build .\tools\ReleaseTool.csproj -c Release
$tool = '.\tools\bin\Release\net9.0\ReleaseTool.dll'
dotnet $verify verify $library
dotnet $tool verify "$history\resources-$previous"
Copy-Item -LiteralPath "$history\resources-$previous\resources.json" -Destination $work
$envelope = Get-Content -LiteralPath "$work\resources.json" -Raw | ConvertFrom-Json
$json = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($envelope.content))
$catalog = $json | ConvertFrom-Json -AsHashtable
foreach ($file in $catalog.packs.GetEnumerator()) {
    $origin = "$history\resources-$($file.Value.version)\$($file.Key).ldpack"
    Copy-Item -LiteralPath $origin -Destination $work
}
dotnet $updater pack $library $work $version
dotnet $updater check $library $work
```

核对 `release-<版本>.json` 中的变更列表。若没有场景变更，停止发布。确认本机完整库与清单一致，使用独立旧库执行 `install` 并校验新修订。检查更新后的首次播放、头像、公共图集、曲目与字幕。

## 生成附件

```powershell
dotnet $tool stage $work $history $library
$release = "$history\resources-$version"
dotnet $tool verify $release
Copy-Item -LiteralPath "$release\SHA256SUMS.txt" -Destination ".\releases\resources-$version.sha256"
```

`stage` 只接收全新的目标目录。它生成两类附件。完整原生库按容量拆成可分别解压的 ZIP。更新清单会复用已有分包，只把新增分包放入当版发布目录。省略最后一个库参数可只制作增量附件。只有客户端场景协议涵盖的内容才会随增量安装，公共图集和未被场景引用的曲目发生变化时，需要同步更新完整首装包。保留旧版首装包及所有仍被引用的历史附件。

`verify` 验证签名、分包和内部文件的 SHA-256、分区边界、历史文件、附件数量、大小与完整清单。按 [GitHub Releases 限制](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases#storage-and-bandwidth-quotas)，单个附件须小于 2 GiB，一版最多 1,000 个附件。

要另做单文件完整包，可在本机运行以下命令。请先核对晴窗客户端官方 ZIP 的 SHA-256。两种完整单文件包仅供本地交付，超过限制时不能直接作为 GitHub 附件。

```powershell
$zip = "$base\Aozora-Library-$version.zip"
dotnet $tool single $library $work $zip
.\tools\New-Portable.ps1 -PlayerZip "$base\Aozora-Windows-x64.zip" -LibraryZip $zip `
    -Destination "$base\Aozora-Windows-x64-Full-$version.zip"
```

## 第 1 版基线

首次制作时，从已验证的完整原生库和空工作目录开始。用以下命令代替上面的历史清单复用步骤，后续版本从第 1 版开始递增。正式版和测试库之间不共用发布历史。

```powershell
dotnet $updater pack $library $work 1
dotnet $tool stage $work $history $library
dotnet $tool verify "$history\resources-1"
```

## 发布前核对

1. 先确认账号、仓库可见范围与可分发的内容。提交当版发布说明和校验表，核对 Git 清单中没有素材、客户端、日志或密钥。
2. 目标为 `NaiHeeeee/Aozora-Resources`，标签必须是 `resources-<版本>`。先创建草稿，再按批次上传已经验证的目录下的文件。核对校验表、大小与文件总数。不要覆盖或删除既有附件。
3. 审核通过后再将草稿发布为最新正式版。用最终 HTTPS 地址检查新库、旧库、断点重试与签名拒绝。不要让未经验证的目录或测试发布占据 latest。
4. 已安装新修订的客户端会拒绝降级。需要修正已发布内容时，发布版本号更高的修复版。
