# 晴窗 Aozora 资源库

第 1 版收录 **289 个记忆大厅、17 个剧情场景、406 条曲目和 3 组公共图集**。资源包与 Windows 客户端分开提供。播放场景和音乐请使用内置 Spine 的晴窗播放版。

[第 1 版发布页](https://github.com/NaiHeeeee/Aozora-Resources/releases/tag/resources-1) · [资源清单](releases/resources-1.md) · [SHA-256 校验表](releases/resources-1.sha256) · [制包与验证](MAINTAINING.md)

## 首次安装

**[下载第 1 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-01.zip) · [下载第 2 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-02.zip)**

1. 使用有权访问本私有仓库的 GitHub 账号下载两卷 ZIP，按[校验表](releases/resources-1.sha256)核对摘要。
2. 将两卷依次解压到同一个新目录。保留已有库和自定义内容。
3. 在晴窗点击「打开资源库」，选择含 `library.json` 的 `AozoraLibrary` 目录。

两卷合起来就是完整库。首装无需下载 789 个分包，也无需下载 GitHub 自动生成的仓库源码压缩包。

## 选择打开方式

| 已有内容 | 操作 |
| --- | --- |
| 第 1 版完整库 | 直接打开。内容未改动时复查为 0 字节，无需重新解压。 |
| 仅安装过部分场景 | 保留原库，按需补齐缺少的大厅、剧情、曲目或公共图集。 |
| 离线分包 | 将 `resources.json` 和所需的 `.ldpack` 放在同一目录。先备份目标库，再点击「导入离线包」并选择清单。 |
| 本地单卷 | 将 `Aozora-Library-1.zip` 解压到新目录，打开其中的 `AozoraLibrary`。 |
| 本地整合包 | 完整解压后运行 `Aozora\启动晴窗.cmd`。直接运行 `Aozora.exe` 可能打开上次使用的库。 |

原生库根目录应有 `library.json`、`catalogs`、`objects` 和 `receipts`。若已使用编号更高的测试修订，客户端会阻止降级。请保留测试库，另选新目录安装第 1 版，勿修改原修订号。

## 手动获取更新

全库更新默认关闭。当前仓库为私有，客户端无法匿名下载，请使用上面的两卷 ZIP 或离线导入。无需向客户端提供 GitHub 令牌。正式版忽略旧快捷方式中的 `--resource-feed` 参数。

渠道可匿名访问后，开启联网并点击「检查更新」。选取内容，核对自动勾选的依赖、跳过的本地冲突、下载量和磁盘空间，再确认安装。中断后可重新检查并续传。安装成功前仍使用原修订。

## 核对文件

在存放两卷 ZIP 的目录运行以下 PowerShell 命令。逐项对照可信的[第 1 版校验表](releases/resources-1.sha256)，不一致时停止解压。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\Aozora-Library-1-01.zip', '.\Aozora-Library-1-02.zip' |
    Format-List Path, Hash
```

单卷和本地整合包使用各自的校验值，不能套用上述两卷的摘要。整合包旁的 `.zip.sha256` 对应整个 ZIP。包内 `Aozora\SHA256SUMS.txt` 只记录原始 Windows 包和对应源码包的摘要。

## 许可与免责声明

晴窗是非官方工具，与《蔚蓝档案》（Blue Archive）官方无隶属关系。游戏名称、商标、角色、模型、画面、音乐和语音等内容的权利归各自权利人。**本仓库未取得游戏素材的单独再分发授权。** 代码许可、文件摘要和清单签名均不授予素材使用或分发权。请勿把未经许可的素材或含这些素材的整合包上传或转发。

- **资源仓工具**采用 [GPL-3.0-or-later](LICENSE)。担保与责任限制见第 15 至 17 节，适用法律规定不得排除的责任仍然有效。
- **晴窗主程序及其自有工具**采用 [MPL-2.0](https://www.mozilla.org/en-US/MPL/2.0/)。整合包中 `Aozora\LICENSE` 为主程序许可，`Aozora\Aozora-source.zip` 为对应源码。分发可执行文件时，应向接收者提供对应版本的受覆盖源码及修改，并说明获取方式。[晴窗主仓库](https://github.com/NaiHeeeee/Aozora)为拟用源码地址。
- **第三方组件**保留各自条款，见整合包内 `THIRD-PARTY-LICENSES.txt` 和 `Aozora\Resources\Notices`。播放版已内置 Spine，许可原文见 `Aozora\Resources\Notices\Spine-LICENSE.txt`。基础版不含此模块。spine-unity 和其他 Spine Runtimes 适用[专有许可](https://esotericsoftware.com/spine-runtimes-license)，集成或二次开发含 Spine 的版本须自备有效的 Spine Editor 许可证。

第三方构建可能改变程序行为或隐私设置。请核对文件来源，摘要相符只表明文件与校验表一致。反馈问题前请移除用户名、个人路径、安装标识和凭据。以上说明不改变各许可证授予的权利。
