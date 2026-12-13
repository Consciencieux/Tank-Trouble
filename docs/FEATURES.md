# 功能目录

这里登记当前版本已实现的功能、适用范围和主要代码位置。操作步骤见[玩家指南](PLAY.md)，比赛数据的流转见[架构](ARCHITECTURE.md)。

## 开局配置

| 功能 | 当前行为与限制 | 主要实现 |
| --- | --- | --- |
| 主菜单 | 提供开始游戏、设置和退出游戏。单人、多人和电脑对战共用开局页 | [App.cs](../src/App.cs) |
| 玩家位置 | 2 到 4 个位置，可分配四组键位、已连接的手柄或电脑。键位组和手柄不可重复分配。允许全电脑参赛。初始配置为键盘 1 对普通电脑 | [LobbyUi.cs](../src/LobbyUi.cs) |
| 地图大小 | 小图 7 × 5、中图 9 × 7、大图 11 × 9。默认中图，每格边长 96 像素 | [MatchRules.cs](../src/MatchRules.cs) |
| 额外通道 | 迷宫连通后再拆除剩余内墙的 0% 到 40%，默认 20%。外墙始终封闭 | [Maze.cs](../src/Maze.cs) |
| 地图种子 | 接受 32 位有符号整数，留空则随机生成。大小、额外通道比例和种子相同时，各回合地图顺序相同 | [LobbyUi.cs](../src/LobbyUi.cs)、[MatchController.cs](../src/MatchController.cs) |
| 比赛参数 | 获胜分数为 1 到 20 分，默认 5 分。回合时长为 30 到 180 秒，默认 90 秒。道具默认关闭 | [LobbyUi.cs](../src/LobbyUi.cs)、[MatchRules.tres](../resources/MatchRules.tres) |

## 回合与计分

| 功能 | 当前行为与限制 | 主要实现 |
| --- | --- | --- |
| 回合切换 | 每回合倒数 3 秒后开始，回合结果显示 2 秒。下一回合更换迷宫，保留比分 | [MatchController.cs](../src/MatchController.cs) |
| 发射 | 每次按下触发一次，每辆坦克最多同时有 5 发炮弹在场。成功发射后冷却 0.28 秒。炮口受阻且没有生成炮弹时不进入冷却 | [MatchController.cs](../src/MatchController.cs) |
| 反弹与命中 | 炮弹每秒飞行 330 像素，最多存在 7 秒，撞墙反弹。没有护盾时一次命中即出局，包括击中发射者 | [Projectile.cs](../src/Projectile.cs)、[Tank.cs](../src/Tank.cs) |
| 回合得分 | 先处理同一帧的全部命中。唯一存活者得 1 分，恰好超时也计分。无人存活或超时后仍有多辆存活则平局 | [RoundState.cs](../src/RoundState.cs) |
| 比赛结算 | 达到目标分数后显示排名，可回开局或主菜单。开局选项保留，新比赛积分清零 | [App.cs](../src/App.cs)、[RoundState.cs](../src/RoundState.cs) |

## 道具

| 功能 | 当前行为与限制 | 主要实现 |
| --- | --- | --- |
| 生成与拾取 | 每回合倒计时结束约 0.4 秒后首次尝试生成，此后每隔 12 秒尝试一次。只选没有存活坦克和道具的格子。地上最多 2 件，单件保留 10 秒。每车只保留最新效果 | [MatchController.cs](../src/MatchController.cs)、[Tank.cs](../src/Tank.cs) |
| 护盾 | 最多持续 8 秒，抵消一次命中后消失 | [Tank.cs](../src/Tank.cs) |
| 加速 | 持续 5 秒，前进和倒车的目标速度提高到原来的 1.8 倍，车尾显示两道白线 | [Tank.cs](../src/Tank.cs) |
| 散射 | 下一次向正前方及左右各约 29 度的方向发射，受墙和剩余名额限制，最多 3 发。至少射出 1 发才消耗 | [MatchController.cs](../src/MatchController.cs) |
| 激光 | 随炮口方向预览反弹路径，不额外生成炮弹。效果不限时，成功发射后消失 | [Tank.cs](../src/Tank.cs)、[MatchController.cs](../src/MatchController.cs) |

## 电脑车手

| 功能 | 当前行为与限制 | 主要实现 |
| --- | --- | --- |
| 规则车手 | 简单、普通、困难分别约每隔 0.25 秒、0.15 秒和 0.1 秒决策一次。预判未来 0.8 秒内的来弹，最多推算两次反弹，优先躲避最早可能命中的一发 | [Controllers.cs](../src/Controllers.cs)、[Projectile.cs](../src/Projectile.cs) |
| 模型导入 | 每个 AI 位置都要指定模型，允许共用。缺少模型时提示玩家编号并禁用开始按钮。模型通过[接口检查](ARCHITECTURE.md#onnx-模型加载)和试运行后保存本地副本 | [ImportDriver.cs](../src/ImportDriver.cs)、[LobbyUi.cs](../src/LobbyUi.cs) |
| AI 决策 | 每秒决策 15 次，观测包含地面道具和坦克持有效果。与其他车手共用移动、发射和拾取规则 | [BoardObservation.cs](../src/policy/BoardObservation.cs)、[PolicyModel.cs](../src/policy/PolicyModel.cs) |

## 操作与设置

| 功能 | 当前行为与限制 | 主要实现 |
| --- | --- | --- |
| 键盘 | 四组[默认键位](PLAY.md#默认键位)，按物理位置绑定。跨组检查重复按键，Esc 取消改键 | [Controllers.cs](../src/Controllers.cs)、[SettingsUi.cs](../src/SettingsUi.cs) |
| 手柄 | 左摇杆或方向键驾驶，A 发射。参赛手柄断开后自动暂停，接回后可继续，也可返回开局更换设备 | [Controllers.cs](../src/Controllers.cs)、[App.cs](../src/App.cs) |
| 暂停 | Esc、手柄 Start 或 B 可暂停和继续。点击侧栏暂停按钮或窗口失焦也会暂停。暂停页可进入设置、开局或主菜单 | [App.cs](../src/App.cs) |
| 对局侧栏 | 显示回合、时间、比分、控制方式、淘汰状态和当前道具。电脑难度用括号标注 | [App.cs](../src/App.cs) |
| 显示和声音 | 支持简体中文和英语、全屏、三档窗口尺寸和音量调节。关闭动态效果会同时关闭震动和淘汰粒子效果 | [SettingsUi.cs](../src/SettingsUi.cs)、[MatchController.cs](../src/MatchController.cs) |
| 本机设置 | 开局选项、模型选择、键位、窗口和声音设置保存在 `user://settings.cfg`。旧配置按项回退读取 | [Preferences.cs](../src/Preferences.cs)、[LobbyUi.cs](../src/LobbyUi.cs) |
