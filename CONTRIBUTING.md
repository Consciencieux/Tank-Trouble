# 参与开发

游戏怎么玩见 [README](README.md)。目录和模块见 [仓库结构](docs/STRUCTURE.md) 与 [架构](docs/ARCHITECTURE.md)。

## 环境

需要 Godot 4.7.2 的 .NET 版、同版本导出模板，以及 `global.json` 里声明的 .NET SDK 11.0.100。渲染使用 Compatibility。

从源码运行、打包和两条无头检查的命令写在 [构建指南](docs/BUILD.md)。下面只重复最常用的三条，完整参数以那份指南为准。

```sh
dotnet build TankGame.csproj
godot --headless --editor --import
godot --headless res://tests/RuleChecks.tscn
```

改了 `assets/strings.csv` 之后要执行导入，让 `assets/strings.en.translation` 和 `assets/strings.zh.translation` 一起更新。

## 提交

从最新的 `main` 建立分支。提交说明写这次改动解决的问题。`.godot/` 和 `dist/` 不要加入提交。

玩家可见的行为有变化时，在同一个改动里更新 [功能目录](docs/FEATURES.md) 和 README 的对应段落。
