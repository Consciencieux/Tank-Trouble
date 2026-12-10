# 从源码运行

使用 Godot 4.7.2 **.NET 版**、同版本 .NET 导出模板和 .NET SDK 11.0.100。游戏使用 C#，目标框架为 `net11.0`。三个桌面发行包均自带 .NET 11 运行时。渲染使用 Compatibility，物理更新频率为 60 Hz。

以下命令在仓库根目录运行。`godot` 指 .NET 版编辑器可执行文件，在 macOS 上通常位于 `/Applications/Godot_mono.app/Contents/MacOS/Godot`。`dotnet --version` 应能从当前目录找到 `global.json` 声明的 SDK。

```sh
dotnet build TankGame.csproj
godot --headless --editor --import
godot --path .
```

也可以用 Godot .NET 编辑器打开 `project.godot`，按 F5 启动游戏。

## 启动后只有一片白

窗口标题是 `Tank Trouble (DEBUG)`、但没有封面，说明进程和渲染都正常，只是主场景里没有节点在画东西。清屏色是 `#f5f5f5`，所以看到的是近白背景。

按顺序查这两件事：

1. `.godot/mono/temp/bin/Debug/TankGame.dll` 在不在。C# 脚本不在运行时编译，缺这个程序集时 `scenes/Main.tscn` 的 `App.cs` 会加载失败，`App._Ready()` 不会执行。
2. 控制台有没有 `Cannot instantiate C# script … Script: 'res://src/App.cs'`。出现这句就是上一条没满足。

编译产物放在 `.godot/` 里，删掉 `.godot/`（手动清理、`git clean -xdf`、新克隆只跑 `godot --path .`）会连程序集一起删掉，症状相同。重新执行本文开头的 `dotnet build` 与 `--import` 即可。

如果日志里没有这句，而是 `_Ready()` 抛出的 C# 堆栈，那是某个资源加载成 null，按堆栈指向的位置查。

## 导出发行包

先在编辑器的导出模板管理器安装 **4.7.2.stable.mono** 模板。首次自包含发布时，.NET 会还原目标架构的运行时包。在 macOS 上运行以下命令即可在 `dist/` 生成三个带运行时、游戏资源与许可证的压缩包。

```sh
GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot ./tools/package.sh
```

在已配置相同工具链的桌面开发机上，也可使用相应预设单独导出。先创建输出目录并在 `dist/` 创建空文件 `.gdignore`，以免编辑器扫描构建产物。

```sh
godot --headless --export-release "Windows x64" dist/windows/TankGame.exe
godot --headless --export-release "Linux x64" dist/linux/TankGame.x86_64
godot --headless --export-release "macOS Universal" dist/TankTrouble-macOS.zip
```

macOS 导出预设同时包含 arm64 和 x86_64。可用 `ditto -x -k dist/TankTrouble-macOS.zip dist/` 解压。公开分发时可使用自己的 Developer ID 证书签名并公证。Windows 和 Linux 应保留整个导出目录，包括可执行文件、PCK、程序集和原生运行时。

## 规则检查

```sh
godot --headless res://tests/RuleChecks.tscn
```

检查覆盖三档地图、不同环路比例下的墙体和出生点，以及同时淘汰、超时、跨回合积分和新对局清零。迷宫、寻路图、墙体绘制和碰撞共用同一份拓扑，规则参数在 `resources/MatchRules.tres` 中调整。

## 试玩记录

下面这段是更早一次窗口试玩的记录。当时封面还分成单人和本地对战，结算还有复赛。当前入口和结算按钮以 [功能目录](FEATURES.md) 为准。

在 Apple Silicon Mac 上通过真实游戏窗口跑通了当时的大厅、开局、独立键盘输入、发射、暂停和回合结算。重启后可恢复语言、音量和改键设置。额外验证了护盾抵消命中、散射配额、炮口被墙堵住时取消发射，以及弹丸反弹后淘汰发射者。

斜向顶墙的物理场景可用 `godot --headless res://tests/WallContact.tscn` 重跑。坦克以 45° 接触竖墙后，持续前进 70 个物理帧，沿墙位移为零。场景接着检查倒车脱离和原地转向。电脑玩家在三档地图上均能移动并完成回合。

macOS Universal 包已在 Apple Silicon 原生环境和 Rosetta 的 x86_64 环境启动。Linux x64 包在 Debian 容器中验证了无窗口启动，图形桌面与手柄硬件待实机试玩。Windows x64 已检查归档中的可执行文件、PCK、程序集及 .NET 11 运行时，待 Windows 实机试玩。
