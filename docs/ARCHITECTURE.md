# 比赛流程与数据结构

[主场景](../scenes/Main.tscn)加载 `App`，由它管理页面和当前比赛。每次开始比赛都会新建一个 `MatchController`。同一场比赛里的多个回合共用这个控制器，所以换地图时能保留积分。

## 比赛配置

[开局页](../src/LobbyUi.cs)从 `user://settings.cfg` 读取上次选择。每项先查 `match` 组，缺失时依次查旧的 `local` 和 `solo` 组，最后才用默认值。窗口、声音和键位也保存在这份文件里。

点击「开始对局」时，`Launch` 把选择写入 `match`，再为每个位置构造一个 `Seat`，记录颜色、控制方式、设备编号、难度和可选的模型路径。`MatchConfig` 把这些位置与地图、种子、时长、目标分数和道具开关一起交给 [App.Start](../src/App.cs)。

`App` 先结束上一场比赛，再加载比赛场景，传入规则、按键绑定和声音回调。模型准备好后，比赛场景加入场景树，侧栏开始接收 `Changed` 事件。

## 地图生成

[MatchController](../src/MatchController.cs)用比赛种子初始化随机数序列。每回合从序列取一个新种子，交给 [Maze](../src/Maze.cs) 生成迷宫。出生点、初始朝向和道具等选择使用回合内的随机数生成器，因而本回合消耗多少随机数都不会改变下一张地图的种子。

`Maze` 先打通所有格子，再按比例拆掉内墙。电脑根据格子间的邻接关系寻路。[Arena](../src/Arena.cs) 用剩下的同一组墙边创建碰撞体并绘制迷宫。镜头按地图大小缩放，为左侧计分栏留出空间。

## 控制器输入

三类控制器都返回 `PlayerCommand`，其中包含油门、转向和本次是否发射。

| 控制器 | 命令来源 |
| --- | --- |
| `HumanController` | 每帧读取键盘、摇杆或方向键。`App` 把键盘和手柄的发射事件交给 `Bindings`，`TakeFire` 取走一次按下记录 |
| `BotController` | 按难度定期更新寻路、避弹和发射决策。卡住超过 0.9 秒时，尝试倒车 0.4 秒 |
| `PolicyDriver` | 每 4 个物理帧读取一次局面并选取分数最高的动作。其余帧沿用油门和转向，发射只在决策帧触发 |

[Tank](../src/Tank.cs) 根据命令移动和转向。`MatchController.Fire` 检查冷却和在场炮弹数，再沿每个发射方向寻找车身外的空位。它同时检查炮口到该点的通道和落点，至少生成一发炮弹才记作成功发射。

[Projectile](../src/Projectile.cs) 根据碰撞法线计算反弹方向。激光预览由 `Tank` 在绘制时沿墙面反射射线，不会创建 `Projectile`，也不参与命中判定。

## 回合结算

`MatchController` 收集这一帧出局的坦克，更新剩余时间，再一次性调用 [RoundState.Resolve](../src/RoundState.cs)。这样即使最后两辆坦克同时出局，也不会因为先处理了其中一辆而给另一辆加分。

`RoundState.Begin` 重建存活名单并进入 `Countdown`。倒计时结束后进入 `Playing`。分出胜负或超时后进入 `Resolving`，控制器清除场上的炮弹、道具和持有效果。结算计时结束时，达到目标分数就进入 `Finished`，否则开始下一回合。具体判分见[功能目录](FEATURES.md#回合与计分)。

`App` 在 `CanvasLayer` 上重建各页控件。比赛中，`UpdateHud` 收到 `Changed` 后刷新时间、比分和状态，读到 `Finished` 时切换到结算页。

## ONNX 模型加载

[导入窗口](../src/ImportDriver.cs)读取本地文件，由 [PolicyModel](../src/policy/PolicyModel.cs) 检查文件大小、张量和元数据，并用全零输入试运行。文件不能为空，最大为 16 MiB。

| 接口 | 要求 |
| --- | --- |
| 输入 `board` | `float32[1,699]`，由 [BoardObservation](../src/policy/BoardObservation.cs) 生成 |
| 输出 `actions` | `float32[1,18]`，每个动作的分数都必须是有限值 |
| 元数据 `contract` | `tank-trouble.board699.actions18` |

通过检查后，游戏按文件内容的 SHA-256 摘要命名副本，保存在 `user://models/`。同一场比赛里，选择相同路径的位置共用一个模型实例，各自读取自己的局面。加载或推理失败时，游戏回到开局页显示错误。比赛退出时释放模型。
