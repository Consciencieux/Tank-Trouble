# 仓库结构

用 Godot 打开 [project.godot](../project.godot)，从 [Main.tscn](../scenes/Main.tscn) 启动游戏。页面控件由 C# 创建。想改开局页的布局，可以直接看 [LobbyUi.cs](../src/LobbyUi.cs)。

## 按功能找文件

下表中的源码都在 [src](../src/) 下。`App.cs`、`LobbyUi.cs`、`SettingsUi.cs` 和 `ImportDriver.cs` 共同定义 `App` 类。

| 要改的内容 | 文件 |
| --- | --- |
| 主菜单、侧栏、暂停和结算 | `App.cs`。封面插图由 `Poster.cs` 绘制 |
| 玩家位置、地图选项、开局校验 | `LobbyUi.cs` |
| 改键、声音和画面设置 | `SettingsUi.cs`。本机配置由 `Preferences.cs` 读写 |
| 按钮样式、颜色和字体 | `Skin.cs` |
| 键盘、手柄、规则电脑和比赛配置 | `Controllers.cs` |
| 模型选择与本地副本 | `ImportDriver.cs` |
| AI 观测、模型检查和动作选择 | `policy/BoardObservation.cs`、`policy/PolicyModel.cs` |
| 回合循环、发射、道具生成和镜头 | `MatchController.cs` |
| 存活名单、积分和回合阶段 | `RoundState.cs` |
| 迷宫、出生点和寻路 | `Maze.cs`。`Arena.cs` 负责绘制和碰撞 |
| 坦克移动、道具效果和激光预览 | `Tank.cs` |
| 炮弹飞行与反弹、道具图标 | `Projectile.cs`、`PowerUp.cs` |

## 场景和资源

- [scenes](../scenes/) 存放主场景、比赛场景和坦克、炮弹、道具的场景文件。
- [MatchRules.tres](../resources/MatchRules.tres) 保存比赛参数。[MatchRules.cs](../src/MatchRules.cs) 定义字段和默认值。
- [assets](../assets/) 存放图标、音效和[中英文文案](../assets/strings.csv)。音频总线在 [default_bus_layout.tres](../default_bus_layout.tres)。

## 开发工具

[TankGame.csproj](../TankGame.csproj) 声明 C# 项目依赖，[global.json](../global.json) 指定 SDK。[导出预设](../export_presets.cfg)定义目标平台，[打包脚本](../tools/package.sh)把发行包写入 `dist/`。[发布工作流](../.github/workflows/release.yml)在推送版本标签后执行这个脚本，并把三个压缩包传到 GitHub Release。步骤见[构建指南](BUILD.md)。

[tests](../tests/) 里的 `RuleChecks` 检查迷宫和计分，`WallContact` 检查贴墙移动。运行方法见[构建指南](BUILD.md)。

[training/Rollouts.tscn](../training/Rollouts.tscn) 和 [Rollouts.cs](../training/Rollouts.cs) 供训练器采集对局数据。训练命令和模型导出见 [shooting-policies](https://github.com/Consciencieux/shooting-policies)。
