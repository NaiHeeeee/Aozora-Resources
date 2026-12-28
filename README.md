# 晴窗 Aozora 资源库

**[下载资源第 1 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-01.zip)　[下载第 2 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-02.zip)**　[核对 SHA-256](releases/resources-1.sha256)

第 1 版包括 289 个记忆大厅、17 个剧情场景、406 条曲目和 3 组公共图集。共 715 个可选条目。主程序和资源库独立发布，使用 [晴窗 Aozora 1.0.0 Windows x64 播放版](https://github.com/NaiHeeeee/Aozora/releases/tag/v1.0.0)即可打开。

[官网](https://aozora.naihee.com/) · [使用手册](https://github.com/NaiHeeeee/Aozora/blob/main/Docs/Aozora.md) · [资源发布页](https://github.com/NaiHeeeee/Aozora-Resources/releases/tag/resources-1) · [第 1 版清单](releases/resources-1.md) · [制包与验证](MAINTAINING.md)

![晴窗 Aozora 实机画面 · 梓（泳装）记忆大厅](https://raw.githubusercontent.com/NaiHeeeee/Aozora/gh-pages/media/azusa.png)

## 首次安装

需要一次取得播放器与资源库时，可在[官网下载中心](https://aozora.naihee.com/zh-CN/download/#full)选择全量包，核对同名 `.sha256` 后解压，运行 `Aozora\启动晴窗.cmd`。以下步骤适用于分开下载程序和资源的用户。

1. 完整解压 [Windows 播放版](https://github.com/NaiHeeeee/Aozora/releases/download/v1.0.0/Aozora-Windows-x64.zip)并运行 `Aozora.exe`。播放器已内置 Spine，场景和音乐单独获取。
2. 需要完整库时，下载上面的**两卷 ZIP**。这两卷可分别解压，先核对文件名和摘要，再解压到同一个新目录，合并同名的 `AozoraLibrary`。请保留旧库和自定义文件。
3. 在晴窗点击「打开资源库」，选择包含 `library.json` 的 `AozoraLibrary`。打开「资源管理 → 校验全库」可检查场景清单和 9,678 个去重文件。

只想安装部分场景时，直接使用「在线获取资源」。资源仓公开可读，默认更新源无需 GitHub 登录或令牌。首次使用时按提示开启联网，选择想看的场景，核对自动补选的依赖、冲突、下载量和空间，再点击「下载并安装」。

## 已有资源时

| 手里的文件 | 在晴窗中的操作 |
| --- | --- |
| 完整的 `AozoraLibrary` | 选择「打开资源库」。未变更的第 1 版完整库检查结果为 715 项已安装、待下载 0 B。 |
| 部分场景或曲目 | 进入「资源管理 → 检查更新」，选择缺少的记忆大厅、剧情、曲目或公共图集。 |
| `resources.json` 与 `.ldpack` | 将签名清单和所需分包放在同一目录。备份目标库后，点击「导入离线包」并选择清单。 |
| 两卷首装 ZIP | 两卷都解压后再打开库。无需将 ZIP 交给「离线导入」，也无需另下 789 个分包。 |

检查更新会验证签名并比对本地资源，只有确认安装后才下载分包。校验显示当前阶段的读取速度和预计剩余时间，可以取消。中断后可重新检查并继续下载。GitHub 自动生成的 Source code 压缩包只有仓库内容，不含资源库。

## 核对文件

在下载目录打开 PowerShell，运行以下命令，逐项对照[第 1 版校验表](releases/resources-1.sha256)。结果不一致时先停止解压，核实版本和下载是否完整。

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\Aozora-Library-1-01.zip', '.\Aozora-Library-1-02.zip' |
    Format-List Path, Hash
```

客户端使用 [resources.json](https://github.com/NaiHeeeee/Aozora-Resources/releases/latest/download/resources.json) 检查资源，程序更新使用[主仓 Release](https://github.com/NaiHeeeee/Aozora/releases)。两者的版本与校验表分别维护。

## 许可与免责声明

晴窗是非官方工具，与《蔚蓝档案》（Blue Archive）官方无隶属关系。游戏名称、商标、角色、模型、画面、音乐和语音等内容的权利归各自权利人。**本仓库未取得游戏素材的单独再分发授权。** 代码许可、文件摘要和清单签名均不授予素材使用或分发权。请勿把未经许可的素材或含这些素材的整合包上传或转发。

- **资源仓工具**采用 [GPL-3.0-or-later](LICENSE)。担保与责任限制见第 15 至 17 节，适用法律规定不得排除的责任仍然有效。
- **晴窗主程序及其自有工具**采用 [MPL-2.0](https://www.mozilla.org/en-US/MPL/2.0/)。同版播放器与 `Aozora-source.zip` 位于[晴窗 1.0.0 发布页](https://github.com/NaiHeeeee/Aozora/releases/tag/v1.0.0)。分发可执行文件时，应向接收者提供对应版本的受覆盖源码及修改，并说明获取方式。[晴窗主仓库](https://github.com/NaiHeeeee/Aozora)保存基础工程。
- **第三方组件**保留各自条款，见程序包内 `THIRD-PARTY-LICENSES.txt` 和 `Resources\Notices`。播放版已内置 Spine，许可原文见 `Resources\Notices\Spine-LICENSE.txt`。基础版不含此模块。spine-unity 和其他 Spine Runtimes 适用[专有许可](https://esotericsoftware.com/spine-runtimes-license)，集成或二次开发含 Spine 的版本须自备有效的 Spine Editor 许可证。

第三方构建可能改变程序行为或隐私设置。请核对文件来源，摘要相符只表明文件与校验表一致。反馈问题前请移除用户名、个人路径、安装标识和凭据。以上说明不改变各许可证授予的权利。
