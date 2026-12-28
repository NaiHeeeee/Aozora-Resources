# 晴窗 Aozora 资源库 · 第 1 版

[下载第 1 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-01.zip) · [下载第 2 卷](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/Aozora-Library-1-02.zip) · [SHA-256 校验表](https://github.com/NaiHeeeee/Aozora-Resources/releases/download/resources-1/SHA256SUMS.txt)

`resources-1` 是独立的全库基线。所有条目和分包都属于第 1 版，安装时不需要其他标签或历史附件。资源发布编号为 **1**，签名清单格式为 **2**，原生库格式为 **1**。客户端另行安装。

## 安装与更新

- **首次使用**　核对两卷 ZIP 后，按编号解压到同一个新目录。在晴窗中点击「打开资源库」，选择 `AozoraLibrary`。两卷缺一不可。无需再下载分包。
- **已有完整库**　两卷 ZIP 的内容和摘要保持不变。未修改的完整库可直接使用。
- **按需安装**　支持全库清单的客户端可分别选择大厅、剧情、曲目和公共图集。离线导入时将 `resources.json` 和所需分包放在同一目录。先备份，再确认安装。
- **使用过更高编号的本地测试库**　请另选目录安装，保留原库和自定义内容。客户端会拒绝降级。

仓库保持私有。下载需要仓库访问权限，客户端暂时无法匿名在线更新。[完整使用说明](https://github.com/NaiHeeeee/Aozora-Resources/blob/main/README.md) · [仓库内校验表](https://github.com/NaiHeeeee/Aozora-Resources/blob/main/releases/resources-1.sha256)

## 内容与校验

| 内容 | 数量 |
| --- | ---: |
| 记忆大厅 | 289 |
| 剧情场景 | 17 |
| 曲目 | 406 |
| 公共图集 | 3 组，含头像 15 份、封面 15 份、学校图集 2 份 |
| 可选择的条目 | 715 |
| 资源 ID | 9,727 |
| 去重资源对象 | 9,678 |

发布附件共 **794 个**，包括 2 卷首装 ZIP、789 个 `.ldpack`、签名版本文件 `latest.json`、签名资源清单 `resources.json` 和 `SHA256SUMS.txt`。校验表记录其余 793 个文件。GitHub 自动生成的源码压缩包对应标签创建时的提交，未计入附件。验证全库清单请使用 [main 分支的制包工具](https://github.com/NaiHeeeee/Aozora-Resources/tree/main/tools)。

首装 ZIP 内原生库的索引 SHA-256 为 `0d4a0cb145b8da60247335a329eeb0614891a43960f21f25507d84ae8685b176`。分批导入会生成本机修订。图集清单的字段顺序可能变化，索引摘要也会随之变化。请用 `LibraryTool verify` 检查本机库。

## 许可与免责声明

晴窗是非官方工具，与游戏官方无隶属关系。第三方素材归各自权利人。本仓库未取得游戏素材的单独再分发授权。签名、校验表和代码许可均不授予素材再分发权。请仅在获准范围内使用，勿公开分享未经授权的素材或整合包。

资源仓工具采用 [GPL-3.0-or-later](https://github.com/NaiHeeeee/Aozora-Resources/blob/main/LICENSE)。晴窗主程序及其自有工具采用 [MPL-2.0](https://www.mozilla.org/en-US/MPL/2.0/)，拟用源码地址为 [NaiHeeeee/Aozora](https://github.com/NaiHeeeee/Aozora)。新版本地整合包保留对应的 `Aozora\Aozora-source.zip`、根目录 `LICENSE` 和 `THIRD-PARTY-LICENSES.txt`。分发程序时请向接收者说明对应受覆盖源码及修改的获取方式。

Unity 等组件保留各自条款。spine-unity 和 Spine Runtimes 适用[专有许可](https://esotericsoftware.com/spine-runtimes-license)。集成或二次开发含 Spine 的版本须自备有效的 Spine Editor 许可证。详见[许可与免责声明](https://github.com/NaiHeeeee/Aozora-Resources/blob/main/README.md#许可与免责声明)。
