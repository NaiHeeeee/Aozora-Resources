# 晴窗 Aozora 资源维护与校验

[使用与许可](README.md) · [第 1 版清单](releases/resources-1.md) · [第 1 版校验表](releases/resources-1.sha256)

资源仓只保存文档、独立的 GPL-3.0-or-later 工具和校验表。请将原生库、客户端、个人配置、签名材料和所有生成物放在 Git 工作树外。现有游戏素材没有单独再分发授权。下列步骤只生成或验证本地文件。[资源仓](https://github.com/NaiHeeeee/Aozora-Resources)公开提供 `resources-1`。客户端 [v1.0.0](https://github.com/NaiHeeeee/Aozora/releases/tag/v1.0.0) 与资源批次分开维护，更新程序或修订文档无需重签资源。

## 制作 Windows x64 本地整合包

以晴窗 1.0.0 Windows x64 播放版和第 1 版完整资源为例。工具检查版本标记、配套源码、适配器和运行时许可。使用 .NET 9 SDK 和 PowerShell 7.2 以上版本，在资源仓根目录运行。示例使用 PowerShell 7.4 的原生命令失败即停设置。已有完整 ZIP 时，此步骤无需签名密钥、Unity 编辑器或 Spine。

1. 将同一构建的 `Aozora-Windows-x64.zip`、`Aozora-source.zip` 和原始 `SHA256SUMS.txt` 放入同一目录。请先从可信渠道独立核对校验表。可在从同版配套源码解压并已审查的客户端工程中运行 `Tests\Test-Archives.ps1 -SourceArchive <源码包> -PlayerArchive <程序包> -WithSpine` 复核播放版。检查基础版时省略 `-WithSpine`。不要从待验证的 ZIP 内执行脚本。
2. 准备由本仓库工具生成的单卷原生库，或同一修订的全部 ZIP。两卷示例使用[第 1 版校验表](releases/resources-1.sha256)核对。若有整套发布附件，先按下文执行 `verify`。
3. 将示例路径换成本机路径，使用新文件名。请给输出及解压验证留足空间。

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$base = 'D:\AozoraMaintenance'
$player = "$base\Release-1.0.0\Aozora-Windows-x64.zip"
$release = "$base\GitHub\resources-1"
$volumes = @("$release\Aozora-Library-1-01.zip", "$release\Aozora-Library-1-02.zip")
foreach ($file in $volumes) {
    $digest = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
    if ((Get-Content -LiteralPath '.\releases\resources-1.sha256') -cnotcontains "$digest  $([IO.Path]::GetFileName($file))") {
        throw "资源卷校验未通过 $file"
    }
}
$dest = "$base\Aozora-Windows-x64-1.0.0-Library-1.zip"
.\tools\New-Portable.ps1 -PlayerZip $player -LibraryZip $volumes -Destination $dest
Get-FileHash -LiteralPath $dest -Algorithm SHA256 | Format-List Path, Hash
Get-Content -LiteralPath "$dest.sha256"
```

使用单卷时，将 `-LibraryZip $volumes` 换为 `-LibraryZip "$base\Aozora-Library-1.zip"`，单独核对该文件的摘要。无需先合并或解压两卷。脚本会构建独立的 `ReleaseTool`，也可在构建后运行 `dotnet .\tools\bin\Release\net9.0\ReleaseTool.dll portable $player $dest @volumes`。

### 输入检查与输出

- 校验程序和源码的两行 SHA-256 清单，核对客户端结构、两份许可文件、手册、隐私说明、版本说明和第三方通知。播放版另需匹配的适配器文件清单、依赖版本、程序集、启动注册和 Spine 许可。校验表与两个输入包同时被替换时，单靠这些检查不能确认来源或证明二进制由该源码构建。
- 当前许可摘要和 Windows Mono 通知对应已核验的 0.2.0 客户端及 Unity 6000.3.31f1。遇到新版条款或引擎变更时，先复核来源和通知原文，再更新 `tools/PortableArchive.cs` 中的匹配条件并重跑回归。
- 核对库入口、修订收据、索引、目录表、对象大小与 SHA-256。缺卷、重复、越界路径、额外文件及旧包结构会中止制包。完整性校验不代替签名验证、客户端语义检查或素材授权。
- 工具先写临时文件，成功后生成 ZIP 与同名 `.zip.sha256`。任一目标已存在都会停止。整合包根目录及 `Aozora\` 下均保留客户端的 `LICENSE` 和 `THIRD-PARTY-LICENSES.txt`。包内 `Aozora\Aozora-source.zip` 与 `Aozora\SHA256SUMS.txt` 原样来自客户端构建。第三方通知位于 `Aozora\Resources\Notices`。
- 启动脚本用 `--source` 指定 `Aozora\AozoraLibrary`，不改写 `Resources\Library.txt`。在新目录试解压，检查程序文件与原始 ZIP 一致，核对场景计数并执行全库校验。播放版还需抽查大厅、剧情和音乐，基础版只检查管理与导入。
- 单独备份资源仓工具源码及根目录的 GPL `LICENSE`。不要用它替换整合包内的 MPL-2.0 许可，也不要把制包代码并入晴窗。客户端许可、Spine 二次开发要求和源码地址见[许可与免责声明](README.md#许可与免责声明)。

### 制包回归

以下命令使用同一对真实客户端归档和合成的小型库，覆盖单卷、两卷、入口、许可、错配、篡改及覆盖保护。测试只在全新的目录中修改输入副本，保留结果供检查。

```powershell
.\tools\Test-Portable.ps1 -PlayerZip $player -Work "$base\test-portable-01"
```

## 核对已有离线附件

使用 [main 分支](https://github.com/NaiHeeeee/Aozora-Resources/tree/main/tools) 的工具。`resources-1` 标签保留创建时的提交，标签自带的旧工具无法验证全库清单。

```powershell
$base = 'D:\AozoraMaintenance'
dotnet build .\tools\ReleaseTool.csproj -c Release
$tool = '.\tools\bin\Release\net9.0\ReleaseTool.dll'
dotnet $tool verify "$base\GitHub\resources-1"
```

`verify` 校验清单签名、分包及内部片段的 SHA-256、分区边界、历史引用、附件名称、大小和校验表。它核对 ZIP 文件摘要，内部库结构由 `portable` 及晴窗的 `LibraryTool verify` 另行检查。增量清单可能引用历史目录中的分包。请保留对应的 `resources-<版本>` 目录。实际导入时，将所需分包与 `resources.json` 放在同一目录。

## 从完整库制作第 1 版

`resources-1` 使用格式 2 的全库清单，版本号为 1。制作独立基线时从已验证的完整原生库出发，使用全新工作目录，不传入旧目录或历史清单。先在本机完成演练，保留现有发布和回退副本。

**本节和「后续增量」供维护签名清单的制包者使用。** `$updater` 指向支持 `pack-full` 的全库制包工具。晴窗 1.0.0 附带的 `ResourceUpdater` 支持读取格式 2 的清单，但没有 `pack-full` 命令。仅使用公开仓库时，可运行上面的校验、整合包制作及下方的客户端复查。不可用 `pack` 或 `pack-scenes` 替代全库签名步骤。签名使用 Windows CNG 中已有的密钥。资源仓的 GPL-3.0-or-later 工具独立验证公钥和数据文件。不要导出密钥或把凭据写入客户端、Git 或脚本。

```powershell
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$base = 'D:\AozoraMaintenance'
$updater = "$base\Tools\ResourceUpdater\ResourceUpdater.dll"
$verify = "$base\Tools\LibraryTool\LibraryTool.dll"
$library = "$base\AozoraLibrary"
$work = "$base\work-1"
$trial = "$base\LocalCandidates"
$candidate = "$trial\resources-1"
dotnet build .\tools\ReleaseTool.csproj -c Release
$tool = '.\tools\bin\Release\net9.0\ReleaseTool.dll'
dotnet $verify verify $library
dotnet $updater pack-full $library $work 1
dotnet $updater check $library $work
dotnet $tool stage $work $trial $library
dotnet $tool verify $candidate
.\tools\Test-FullRelease.ps1 -Candidate $candidate -Work "$base\checks-1"
```

- `pack-full` 生成签名清单和分包。核对 `release-1.json` 中的版本、变更和分包数，确认历史复用为 0。这份本地报告不放入 Release。
- `stage` 最后一个参数指定原生库，生成首装分卷。输出目录须尚不存在。它会校验曲目元数据、图集顺序、对象表、附件及分包片段，再写入 `SHA256SUMS.txt`。
- 本版共 789 个分包、2 卷首装 ZIP、2 个签名 JSON 和 1 份校验表。校验表应与[仓库校验表](releases/resources-1.sha256)逐字节一致。表内不包含自身。空库装完应有 715 项，复查为 0 字节。
- 需要单卷时，另运行 `dotnet $tool single $library $work "$base\Aozora-Library-1.zip"`。单卷和含素材的客户端整合包仅留本机。

## 后续增量

只在内容变更时递增资源版本。沿用已验证的签名者和上次正式发布目录。以下示例沿用上节的工具变量，假定历史目录已包含上一版和它依赖的全部分包。将 `$previousVersion` 设为上次实际发布的编号。

```powershell
$history = "$base\GitHub"
$previousVersion = 1
$version = $previousVersion + 1
$previous = "$history\resources-$previousVersion"
$work = "$base\work-$version"
$candidate = "$trial\resources-$version"
dotnet $verify verify $library
dotnet $tool verify $previous $history
dotnet $updater pack-full $library $work $version $previous $history
dotnet $updater check $library $work
# 核对本地变更报告，确认存在需要发布的更新后再继续。
dotnet $tool stage-full $work $trial $history
dotnet $tool verify $candidate $history
.\tools\Test-FullRelease.ps1 -Candidate $candidate -History $history -Work "$base\checks-$version"
```

`stage-full` 仅收录新增分包、`resources.json`、`latest.json` 和 `SHA256SUMS.txt`。复用的分包留在原标签下。每个附件须小于 2 GiB，每次至多 1000 个附件，参阅 [GitHub Releases 限制](https://docs.github.com/en/repositories/releasing-projects-on-github/about-releases)。

## 在 1.0.0 客户端复查

在已审阅的[主仓代码](https://github.com/NaiHeeeee/Aozora)根目录运行。将示例路径换成真实的原生库和本地发布附件目录。两个命令均不会安装资源。

```powershell
$library = 'D:\AozoraMaintenance\AozoraLibrary'
$channel = 'D:\AozoraMaintenance\GitHub\resources-1'
dotnet run --project Tools/LibraryTool -- verify $library
dotnet run --project Tools/ResourceUpdater -- check $library $channel
```

核对未修改的第 1 版全库，应显示 `current=715 selected=0 bytes=0`。可将 `$channel` 换成 [resources.json 的固定地址](https://github.com/NaiHeeeee/Aozora-Resources/releases/latest/download/resources.json)检查公开渠道。运行 `dotnet run --project Tools/ResourceUpdater.Tests` 可用合成数据检查签名、依赖选择、中断恢复和本地冲突。图形界面可用「资源管理 → 校验全库」复核实际文件。

## 发布渠道

客户端 1.0.0 直接读取 Latest 下的 `resources.json`，再按签名清单指定的原始标签选择分包。`latest.json` 仍是发行附件，供相应制包与验证工具使用。公开下载无需向客户端提供仓库凭据。

使用递增的 `resources-<版本>` 标签。核验全部新增附件和仍引用的历史附件后，再将新一版指定为 Latest。请勿覆盖同名分包或删除仍被引用的历史附件。用匿名请求复核清单与附件的可访问性，检查续传、取消和恢复。先核实素材、元数据和配套内容的分发范围，保留回退副本。

## 复核范围

检查 Git 变更仅包含文档、工具源码和预期校验表。保留已发布标签和后续清单仍引用的分包。已安装较新修订的客户端会拒绝降级，需要修正时制作更高版本。任何外部分发前请先逐项核实素材授权、代码许可、发布渠道和接收范围。不要把本地制包成功或清单签名当作发布批准。
