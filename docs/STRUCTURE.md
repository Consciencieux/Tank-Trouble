# 仓库结构

本文说明目录用途和常见改动的位置。比赛如何跑起来见[架构](ARCHITECTURE.md)。

```text
Tank-Trouble/
├── scenes/                 主场景和坦克、炮弹、道具的场景
├── src/                    C# 游戏与界面
├── resources/              比赛参数资源
├── assets/                 图标、音效和界面文案
├── training/               供训练器启动的无窗口比赛场景
├── tests/                  无头规则检查和贴墙接触检查
├── tools/                  桌面发行包打包脚本
├── docs/                   功能、架构、结构和构建说明
├── project.godot           Godot 项目配置
├── .gitattributes          文本文件统一按 LF 检出
├── export_presets.cfg      Windows、Linux 和 macOS 导出预设
├── TankGame.csproj         .NET 工程
├── global.json             要求的 .NET SDK 版本
├── README.md               给玩家的说明
├── CONTRIBUTING.md         构建、检查和提交更改
├── AGENTS.md               修改项目时的约定
└── THIRD_PARTY_NOTICES.md  引擎与运行时的第三方声明
```

## 常见改动

| 修改内容 | 主要位置 |
| --- | --- |
| 封面、对局侧栏、暂停和结算 | `src/App.cs` |
| 开局：玩家、地图和对局 | `src/LobbyUi.cs` |
| 设置、键位和窗口 | `src/SettingsUi.cs` |
| 界面颜色、按钮和字体 | `src/Skin.cs` |
| 封面右侧海报 | `src/Poster.cs` |
| 回合循环、发射和道具生成 | `src/MatchController.cs` |
| 坦克移动、绘制和激光预览 | `src/Tank.cs` |
| 炮弹反弹 | `src/Projectile.cs` |
| 道具图标 | `src/PowerUp.cs` |
| 迷宫墙和出生点 | `src/Maze.cs` |
| 墙的绘制和碰撞形状 | `src/Arena.cs` |
| 回合积分和胜负 | `src/RoundState.cs` |
| 键盘、手柄和电脑玩家 | `src/Controllers.cs` |
| 本机设置读写 | `src/Preferences.cs` |
| 速度、地图尺寸、道具持续时间 | `src/MatchRules.cs`、`resources/MatchRules.tres` |
| 中英文界面文字 | `assets/strings.csv` |
| 规则回归 | `tests/RuleChecks.cs` |
| 贴墙接触 | `tests/WallContact.cs` |

`assets/strings.en.translation` 和 `assets/strings.zh.translation` 由 Godot 从 `assets/strings.csv` 导入。改完文案后按[构建与贡献](../CONTRIBUTING.md)重新导入，不要手改这两个二进制文件。

`.godot/`、`dist/` 和本机导出缓存不提交。

神经网络观测与 ONNX 推理在 `src/policy/`，模型导入界面在 `src/ImportDriver.cs`。
