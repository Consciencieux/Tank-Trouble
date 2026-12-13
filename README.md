# 坦克动荡（Tank Trouble）

两到四辆坦克在同一座迷宫里交手。炮弹撞墙会反弹，绕过拐角也可能打中自己。每回合最后留下的坦克得 1 分，默认先拿到 5 分就赢得比赛。

可以在一台电脑上和朋友一起玩，也可以独自挑战电脑，或让几位电脑车手同场比赛。游戏全程离线运行。

## 启动游戏

拿到发行包后，先完整解压，再打开对应的启动文件。请保留同一目录下的其他文件。发行包自带 .NET 运行时。

| 系统 | 发行包 | 启动文件 |
| --- | --- | --- |
| Windows x64 | `TankTrouble-Windows-x64.zip` | `TankGame.exe` |
| macOS（Apple Silicon 或 Intel） | `TankTrouble-macOS.zip` | `Tank Trouble.app` |
| Linux x64 | `TankTrouble-Linux-x64.tar.gz` | `./TankGame.x86_64` |

点击「开始游戏」，再点「开始对局」，就能和普通难度的电脑比赛。用 W、S 前进和后退，A、D 转向，空格发射，Esc 暂停。

多人同玩、手柄操作、地图设置、道具和模型导入见[玩家指南](docs/PLAY.md)。

## 源码与训练

从源码运行游戏，请看[构建指南](https://github.com/Consciencieux/Tank-Trouble/blob/main/docs/BUILD.md)。参与开发前，请阅读[贡献指南](https://github.com/Consciencieux/Tank-Trouble/blob/main/CONTRIBUTING.md)。

想训练自己的电脑车手，请使用 [shooting-policies](https://github.com/Consciencieux/shooting-policies)。训练完成后，在开局页给 AI 玩家导入 `driver.onnx`。

项目采用 [MIT 许可证](LICENSE)。引擎和运行时的许可信息见[第三方声明](THIRD_PARTY_NOTICES.md)。
