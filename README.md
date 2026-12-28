# 晴窗 Aozora 资源库

为 Windows x64 版晴窗提供完整原生资源库与签名更新。首个正式版本为 [resources-1](releases/resources-1.md)，包含 **289 个记忆大厅、17 个剧情场景和 406 首登记曲目**。

[发布页](https://github.com/NaiHeeeee/Aozora-Resources/releases) · [第 1 版校验表](releases/resources-1.sha256) · [制包与维护](MAINTAINING.md)

## 第一次使用

**第 1 版完整资源库**　[下载第 1 份](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-01.zip) · [下载第 2 份](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-02.zip) · [SHA-256 校验表](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/SHA256SUMS.txt)

请下载两份 ZIP，按编号解压到同一新目录，再用晴窗打开合并后的 `AozoraLibrary`。GitHub 发布页包含资源库和更新包，客户端另行安装。

如果你拿到的是 `Aozora-Windows-x64-Full-1.zip`，把整个 `Aozora` 文件夹解压到新的本地目录，双击 **启动晴窗.cmd**。它会打开随包资源库，无需再次下载。

已有晴窗客户端时，选用以下一种方式安装资源。

| 拿到的文件 | 如何打开 |
| --- | --- |
| `Aozora-Library-1.zip` | 解压一次，在晴窗中选择「打开资源库」，选中 `AozoraLibrary` |
| `Aozora-Library-1-01.zip` 和 `Aozora-Library-1-02.zip` | 下载两份，按编号解压到**同一目录**。两份 ZIP 可分别解压，合并后再选择 `AozoraLibrary` |

确认所选目录内同时存在 `library.json`、`catalogs`、`objects` 和 `receipts`。请保留原来的库，避免直接覆盖。完整包已包含公共头像、封面和曲库。仅从空库导入场景分包会缺少这些公共资源。

如果曾经使用测试库，请把第 1 版解压到新目录，重新选择完整库。测试库的修订号独立于正式发布，较高的旧编号会触发降级保护。

仓库源码 ZIP 只含维护工具、说明和校验表。资源文件随 Release 提供。

## 已有资源库

在晴窗程序目录打开 PowerShell，使用下列命令指定正式更新源。也可以把 `--resource-feed` 和后面的地址一并加到快捷方式目标的程序路径之后。

```powershell
.\Aozora.exe --resource-feed "https://github.com/NaiHeeeee/Aozora-Resources/releases/latest/download/resources.json"
```

在设置里允许联网后，打开「场景库 → 检查更新」，选择需要的场景再安装。客户端校验签名和内容摘要，已存在的相同文件会被复用。检查更新不会自动安装。

离线使用时，将 `resources.json` 和所需的 `.ldpack` 放在同一个文件夹，再选择「离线导入」。后续版本可能引用早先 Release 的分包，缺少文件时请按完整文件名补齐，不要改名。完整首装包用户无需逐个下载分包。

## 核对下载

在 PowerShell 中运行 `Get-FileHash .\Aozora-Library-1-01.zip -Algorithm SHA256`，将结果与[校验表](releases/resources-1.sha256)对应行比对。第二份也需独立核对。

## 许可

本仓库自有的源代码和维护脚本采用 [GNU 通用公共许可证第 3 版](LICENSE) 或自由软件基金会发布的任意更高版本（`GPL-3.0-or-later`）。软件按许可证条款提供，不附带担保。

第三方美术、模型、语音、音乐、商标及其他素材的权利归各自权利人所有。上述代码许可不授予对这些素材或独立客户端的再许可权。使用或分发时请遵守相应授权。
