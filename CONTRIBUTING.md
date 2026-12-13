# 参与开发

从最新的 `main` 创建短期分支。先读[开发约定](AGENTS.md)，再按[构建指南](docs/BUILD.md)编译游戏、导入资源并启动主场景。[功能目录](docs/FEATURES.md)登记已实现的功能、限制和源码位置。[玩家指南](docs/PLAY.md)说明具体操作。[架构](docs/ARCHITECTURE.md)介绍比赛流程，[仓库结构](docs/STRUCTURE.md)按功能列出源码位置。

## 验证改动

运行构建指南里的两项无头检查。修改界面时，还要在 Godot 里走一遍受影响的操作。比如改了开局页，就从主菜单进入开局，换一次设备或车手，开始比赛，再回到开局确认选项是否保留。

修改[界面文案](assets/strings.csv)后，重新执行资源导入，在中文和英文界面分别检查按钮宽度、提示语和玩家编号。将 CSV 和 Godot 生成的 `assets/strings.en.translation`、`assets/strings.zh.translation` 一起提交。

## 提交前

用 `git status --short` 核对文件，再用 `git diff --check` 检查空白字符。按[开发约定](AGENTS.md)更新对应文档，移除临时检查代码，排除构建产物和签名材料。

提交说明写清解决了什么问题。向 `main` 发起 PR 时，附上复现步骤、改动后的表现和实际运行过的检查。若有平台或设备未验证，也请注明。
