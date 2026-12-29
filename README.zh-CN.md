# TBH Companion

[English](README.md) | [简体中文](README.zh-CN.md)

[![GitHub Downloads](https://img.shields.io/github/downloads/6fafafafafafa/tbh-presence/total)](https://github.com/6fafafafafafa/tbh-presence/releases)

**TaskBarHero** 的托盘伴侣工具：在 Discord 上显示你的游戏进度，并自动完成游戏里的挂机日常。

> 本项目基于原作者 [preschian](https://github.com/preschian) 的 [preschian/tbh-presence](https://github.com/preschian/tbh-presence)。
> 本仓库在其基础上增加了简体中文 / English 界面、**自动存仓**功能，以及简化后的**腐蚀**功能。

![状态与设置窗口](docs/settings-window.png)

## 功能

- **Discord 状态** — 你的个人资料会实时显示当前关卡、难度和队伍。它只读取游戏内存，从不写入。
- **自动循环**（需要安装 Mod）— 每隔几分钟运行一次：
  **灵魂石 → 宝箱 → 供奉 → 炼金术 → 腐蚀 → 合成 → 符文 → 自动存仓**。
  - **鼠标操作时暂停** — 可选。当你在游戏里移动或点击鼠标时暂停循环，停止操作一段时间后（默认 30 秒）重新开始新一轮。
  - **灵魂石** — 以你允许的最高层级（普通/噩梦/地狱/折磨）重新进入已通关的章节 Boss 或污染章节 Boss 关卡，然后自动走回原关卡。
  - **宝箱** — 自动开启关卡宝箱（普通 / Boss / 章节 Boss，包含瘟疫之地）。
  - **供奉** — 在 Cube 中消耗供奉币。
  - **炼金术** — 将低于设定等级和品质上限的垃圾装备分解为金币。锁定、预留和已装备的物品绝不会被触碰。
  - **腐蚀** — 选中 Cube 的腐蚀配方，点击它自带的自动放入按钮（由游戏内筛选器挑选物品）并触发，每轮有批次上限。
  - **自动存仓** — 打开仓库面板，依次在材料仓库、1..N 号仓库页签上点击「仓库 < 背包」（Stash All）。N 可在 1–5 之间设置，按你拥有的仓库页数选择。
  - **合成** — 对装备 / 材料 / 饰品进行 Cube 合成，可设置品质上限和目标配方等级。
  - **符文** — 自动升级符文。
- **界面语言** — 在「状态与设置」中可一键切换简体中文 / English。
- **定时重启** — 可选。游戏连续运行 N 天后自动关闭并重新启动，缓解长时间挂机的内存占用。两个版本均支持。
- **自更新** — 当游戏更新导致 Mod 落后时会提示你，并在存在匹配版本时自动更新。

## 下载哪个版本？

[Releases 页面](../../releases) 提供两个版本：

| 下载文件 | 功能说明 |
|----------|----------|
| **`TbhCompanion-Presence.exe`** | Discord 状态显示 + 定时重启。不装 Mod，不向游戏加载任何东西。更安全的选择。 |
| **`TbhCompanion.exe`** | 在上述功能基础上**额外包含**游戏内自动化 Mod。 |

需要 Windows 10/11 以及 [Discord 桌面客户端](https://discord.com/download)（网页版不支持状态显示），并在 Discord 中开启 **设置 → 活动隐私 →「将当前活动显示为状态消息」**。无需安装，单个 exe 即可运行。

## 快速开始

1. 下载任意一个版本并双击运行，系统托盘中会出现一个头盔图标。
2. 打开 Discord 并运行 TaskBarHero — 你的个人资料会在几秒内更新。
3. 双击托盘图标打开**状态与设置**；右键 → **退出** 可停止程序。

游戏更新后的首次运行需要约一分钟读取游戏数据，之后启动即为瞬时。

> 由于程序未进行代码签名，Windows SmartScreen 可能提示「Windows 已保护你的电脑」—— 点击 **更多信息 → 仍要运行**。杀毒软件也可能误报，因为它会读取游戏内存来获取你的进度。

## 安装 Mod（一次性）

自动化功能通过免费的 Mod 加载器 **BepInEx** 在游戏内运行：

1. 关闭 TaskBarHero，打开「状态与设置」，点击**安装 Mod**并确认。安装前会自动备份你的存档。
2. 启动游戏，等待约一分钟让 BepInEx 完成初始化。

安装完成后按钮会变为**移除 Mod**，程序会自动保持 Mod 为最新版本。移除 Mod 会删除游戏目录中的 BepInEx；你的存档和 Discord 状态显示不受影响。

之后循环会自动运行并按需打开所需面板 — 你可以放手不管游戏。所有配置都在「状态与设置」中完成；点击**保存**后，运行中的游戏约 10 秒内即可应用新设置。

自更新需要程序所在目录的写入权限，因此请把 `TbhCompanion.exe` 放在「下载」等普通目录，而不要放在 `Program Files` 下。

## 随 Windows 启动

打开「状态与设置」并开启**随 Windows 启动**。Windows 会在登录时启动当前这份程序。如果你之前曾在「启动」文件夹里放过快捷方式，请将其删除，以免程序启动两次。

## 遇到问题？

提交一个 [GitHub Issue](../../issues) —— 请说明你当时在做什么；如果涉及 Mod，请附上 BepInEx 日志。

---

源码构建、内存读取原理、Mod 设计以及命令行参数见 [CONTRIBUTING.md](CONTRIBUTING.md)。

## 免责声明

自动化产出物品违反了 TaskBarHero 的服务条款（条款禁止在物品产出过程中使用「宏或自动程序」），原则上可能导致物品被回收或账号被封禁 — 尤其是可在 MarketPlace 交易的物品。如果你不愿承担该风险，请使用 `TbhCompanion-Presence.exe`。

状态显示功能只*读取*游戏内存，不属于游戏修改。自动化 Mod 只是按下游戏自身的界面按钮，不修改其他任何内容；它是可选启用的，且仅在安装了 BepInEx 时生效。使用风险自负。

## 致谢

- 原项目：[preschian/tbh-presence](https://github.com/preschian/tbh-presence)，作者 [preschian](https://github.com/preschian) — 伴侣程序、BepInEx 插件及文档均源自该项目。
- 本仓库的改动：简体中文 / English 界面、自动存仓功能、简化后的腐蚀功能（使用 Cube 自带的自动放入），以及对应的 README 更新。
