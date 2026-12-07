# 功能目录

本文记录现在可以玩到的内容、限制和对应代码。数据怎么流动见[架构](ARCHITECTURE.md)，如何运行见[构建与贡献](../CONTRIBUTING.md)。

## 比赛

| 功能 | 当前行为与限制 | 主要代码 |
| --- | --- | --- |
| 开局 | 封面的「开始游戏」进入同一页开局。一场比赛 2 到 4 辆坦克。每个位置可选键盘 1 到 4、当前已连接的手柄，或电脑。至少要有一个真人，同一套键盘或同一个手柄不能占两个位置。默认键盘 1 对一台电脑 | [App.cs](../src/App.cs)、[LobbyUi.cs](../src/LobbyUi.cs) |
| 地图 | 小图 7×5、中图 9×7、大图 11×9，格子边长 96。额外通道是再拆掉的内墙比例，范围 0 到 40，默认 20。外圈封闭。种子留空则开局时随机；填写整数则整场比赛的地图序列可重复 | [Maze.cs](../src/Maze.cs)、[MatchRules.tres](../resources/MatchRules.tres) |
| 胜负 | 一发命中淘汰，包括打中自己。回合里只剩一辆坦克时，该车得 1 分。同时淘汰，或时间到了仍有多辆存活，本回合平局。默认先到 5 分，可在 1 到 20 分之间选择。回合时长默认 90 秒，可在 30 到 180 秒之间选择 | [RoundState.cs](../src/RoundState.cs)、[Projectile.cs](../src/Projectile.cs) |
| 射击 | 每辆坦克同时最多 5 发炮弹。冷却 0.28 秒。炮弹存活 7 秒，速度 330。炮口到弹出位置的通道被墙挡住时，这一发取消，不进入冷却 | [MatchController.cs](../src/MatchController.cs)、[Tank.cs](../src/Tank.cs) |
| 结算 | 比赛结束后可回到开局或主菜单。开局仍保留刚才的座位、地图和对局选项。没有单独的「再玩一局」 | [App.cs](../src/App.cs) |

## 道具

道具默认关闭。打开后，对局开始约 0.4 秒刷出第一件，之后每 12 秒再尝试刷一件。场上同时最多 2 件，每件在地上停留 10 秒。每辆坦克同时只保留一种效果，后拾取的替换先拾取的。

| 道具 | 当前行为与限制 | 主要代码 |
| --- | --- | --- |
| 护盾 | 持续 8 秒，抵消一次命中。侧栏该玩家下面显示「护盾」 | [Tank.cs](../src/Tank.cs) |
| 加速 | 持续 5 秒，前进和后退的目标速度变为 1.8 倍。车尾有两道白线。侧栏显示「加速」 | [Tank.cs](../src/Tank.cs)、[MatchRules.tres](../resources/MatchRules.tres) |
| 散射 | 下一次成功发射最多三发，中间一发沿炮管，左右各偏约 29 度。贴墙时会沿该方向把炮口往前找一段空位。一发都放不出去时不消耗。侧栏显示「散射」 | [MatchController.cs](../src/MatchController.cs) |
| 激光 | 拾取后画出下一发炮弹的反弹路径，转炮时更新。不限时，直到这一发成功射出后消失。炮口被挡住、炮弹没有生成时继续保留。侧栏显示「激光」 | [Tank.cs](../src/Tank.cs) |

## 操作和设置

| 功能 | 当前行为与限制 | 主要代码 |
| --- | --- | --- |
| 键盘 | 四组键位，按物理键绑定。默认第一组是 W、S、A、D、空格，第二组是方向键和 Enter。第三组、第四组也有默认键，可在设置里改。发射键被占用时不能重复绑定 | [Controllers.cs](../src/Controllers.cs)、[SettingsUi.cs](../src/SettingsUi.cs) |
| 手柄 | 左摇杆或方向键驾驶，A 发射，Start 暂停。断开正在使用的手柄时，对局暂停 | [Controllers.cs](../src/Controllers.cs)、[App.cs](../src/App.cs) |
| 暂停 | Esc、Start，或窗口失去焦点都会暂停。暂停菜单可以继续、打开设置、回到开局或主菜单 | [App.cs](../src/App.cs) |
| 画面和声音 | 窗口或全屏，三种窗口尺寸，音量，以及是否关闭屏幕震动。界面语言为英文或简体中文 | [App.cs](../src/App.cs)、[assets/strings.csv](../assets/strings.csv) |
| 本机记录 | 开局选项写在配置组 `match`。如果这台机器上还留着更早的 `local` 或 `solo` 组，缺少的项会从那里读一次，之后只写回 `match`。键位、音量和窗口也在同一个 `user://settings.cfg` | [Preferences.cs](../src/Preferences.cs)、[LobbyUi.cs](../src/LobbyUi.cs) |

## 电脑

电脑有简单、普通、困难三档，区别是思考间隔，分别约为 0.25 秒、0.15 秒和 0.1 秒。它不会预读玩家的激光线，也不会主动去捡道具。实现见 [Controllers.cs](../src/Controllers.cs)。
