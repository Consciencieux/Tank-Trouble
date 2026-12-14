# 从源码运行和打包

## 启动游戏

安装 Godot 4.7.2 的 .NET 版和 .NET SDK 11.0.100。普通版 Godot 无法加载本项目的 C# 脚本。游戏以 `net11.0` 为目标框架，使用 Compatibility 渲染器，每秒更新 60 个物理帧。

在仓库根目录执行以下命令。`godot` 代表 .NET 版编辑器的可执行文件。如果它不在系统搜索路径里，请换成完整路径。先用 `dotnet --version` 核对 [global.json](../global.json) 指定的 SDK。

```sh
dotnet --version
dotnet build TankGame.csproj
godot --headless --editor --import
godot --path .
```

前两步确认工具链并编译 C#，第三步导入资源。最后一步也可以在编辑器里完成，打开 `project.godot` 后按 F5。

## 启动白屏排查

如果窗口只有接近白色的背景，先看启动终端里的第一条错误。项目的清屏色是 `#f5f5f5`，仅凭背景颜色无法判断哪里出了问题。

1. 如果看到 `Cannot instantiate C# script`，并且报错指向 `res://src/App.cs`，先检查 `.godot/mono/temp/bin/Debug/TankGame.dll`。新克隆的仓库和清理过 `.godot/` 的目录都需要重新编译并导入资源。
2. 如果程序集已经生成，确认使用的是 .NET 版编辑器。编译失败时，先处理 `dotnet build` 报出的错误。
3. 如果调用栈已经进入 `App._Ready()`，从异常指向的源码行查起。涉及资源加载时，核对路径和导入日志。

## 规则与碰撞检查

```sh
godot --headless res://tests/RuleChecks.tscn
godot --headless res://tests/WallContact.tscn
```

[RuleChecks](../tests/RuleChecks.cs) 检查三档地图的连通性、外墙、固定种子和出生点，也检查同时出局、超时、跨回合计分和新比赛清零。

[WallContact](../tests/WallContact.cs) 让坦克以 45 度角顶住竖墙，继续前进 70 个物理帧。沿墙位移应为零，随后还要能倒车脱离并原地转向。

这两项检查不操作菜单。改动页面后，还要在 Godot 中打开对应页面，按[贡献指南](../CONTRIBUTING.md)验证操作。

## 打包三个桌面版本

在 Godot 的导出模板管理器里安装 `4.7.2.stable.mono` 模板。首次导出时，.NET 需要还原各架构的运行时包。在 macOS 上运行[打包脚本](../tools/package.sh)即可生成 [README](../README.md) 列出的三个压缩包，输出目录为 `dist/`。

```sh
GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot ./tools/package.sh
```

只导出一个平台时，先创建 `dist/` 和对应的输出子目录，在 `dist/` 里放一个空的 `.gdignore` 文件，防止编辑器扫描导出产物。按目标平台选一条命令。

```sh
godot --headless --export-release "Windows x64" dist/windows/TankGame.exe
godot --headless --export-release "Linux x64" dist/linux/TankGame.x86_64
godot --headless --export-release "macOS Universal" dist/TankTrouble-macOS.zip
```

Windows 和 Linux 要保留整个导出目录，包括可执行文件、PCK、程序集和原生运行时。macOS 包含 arm64 和 x86_64 两种架构，可以用 `ditto -x -k dist/TankTrouble-macOS.zip dist/` 解压。公开分发时可用自己的 Developer ID 证书签名并公证。

单独导出后如需分发，请按打包脚本补齐 README、[玩家指南](PLAY.md)、项目许可证和[第三方声明](../THIRD_PARTY_NOTICES.md)列出的文件。

## 发布

在 [更新日志](../CHANGELOG.md) 的 `Unreleased` 下面增加一节。标题写成 `## 0.1.0 - 2026-12-14` 这种形式，版本号不带 `v`。这一节只写该版本玩家能看到的变化，然后提交到 `main`。

标签名是 `v` 加上该节的版本号，并且要指向已经包含这一节和发布工作流的提交。

```sh
git tag v0.1.0
git push origin v0.1.0
```

[发布工作流](../.github/workflows/release.yml)在 macOS 运行环境中安装 .NET SDK 11 和 Godot 4.7.2 .NET 导出模板，再执行打包脚本。三个压缩包上传到同名的 GitHub Release，说明文字取自更新日志的对应一节。日志里没有这一节，或压缩包缺少启动文件时，工作流失败，不会创建 Release。

## 以往的试玩记录

早期版本曾在 Apple Silicon Mac 上通过窗口验证键盘输入、发射、暂停、回合结算、设置保存、护盾、散射、炮口受阻和反弹自伤。当时的菜单和结算入口后来改过，当前操作见[玩家指南](PLAY.md)。

当时的 macOS 包在 Apple Silicon 原生环境和 Rosetta 下都能启动。Linux x64 包只在 Debian 容器里做过无窗口启动检查，Windows x64 包只核对过归档内容。这些记录没有覆盖当前发行包的桌面操作和手柄实测。
