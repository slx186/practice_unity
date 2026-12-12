# 迷宫逃脱 · 调参指南

> 场景：`Assets/Scenes/Scene_02.unity`　引擎：Unity 6000.3（URP、3D 物理、Tilemap、Input System）　平台：PC，基准分辨率 1920 × 1080

所有可以在 Unity 里调的数值：在哪个 prefab 或场景物体、哪个组件、哪个字段、当前值多少。规则本身见 `Gameplay.md` §2。

**怎么改**：prefab 在 Project 窗口的 `Assets/Prefabs/Maze/` 下，双击打开后选中对应节点，在 Inspector 里找到组件和字段。场景对象在 Scene_02 的 Hierarchy 里选中。

- 改**prefab**而不是场景里的实例：场景里 Player、Ghost、Torch1～5 都是 prefab 实例，在实例上改会变成"覆盖"，其他实例不会跟着变。
- Play 模式下改的数值，退出时会被还原。可以先在 Play 模式里试出合适的值，记下后退出再填。

## 1. 玩家（`Assets/Prefabs/Maze/MazePlayer.prefab`）

| 想调什么 | 节点 → 组件 | 字段 | 当前值 | 说明 |
|---|---|---|---|---|
| 行走速度 | 根 → `TopDownMovement` | Move Speed | 6 | 单位/秒 |
| 冲刺倍率 | 根 → `TopDownMovement` | Sprint Multiplier | 1.7 | 冲刺速度 = 6 × 1.7 = 10.2 |
| 体力上限 | 根 → `CharacterStamina` | Max Stamina | 100 | — |
| 冲刺消耗 | 根 → `CharacterStamina` | Drain Per Second | 30 | 满体力约冲 3.3 秒 |
| 体力恢复 | 根 → `CharacterStamina` | Regen Per Second / Regen Delay | 20 / 0.8 秒 | 停止冲刺 0.8 秒后开始恢复 |
| 力竭门槛 | 根 → `CharacterStamina` | Recover Ratio | 0.3 | 耗尽后恢复到 30% 才能再冲 |
| 按键 | 根 → `PlayerInputController` | Move / Sprint / Interact | WASD、方向键 / Left Shift / E | 展开 action 改 binding |
| 碰撞大小 | 根 → `CapsuleCollider` | Radius / Height | 0.15 / 1.1 | 影响能否通过窄口 |
| 视野范围 | EyeLight → `Light` | Range | 14 | 同时决定照明范围、探索记忆范围，以及玩家能看见鬼和火盆的距离 |
| 视野亮度 | EyeLight → `Light` | Intensity | 40 | 压力表现会在运行时临时降低它 |

## 2. 火把（`Assets/Prefabs/Maze/MazeTorch.prefab`）

| 想调什么 | 节点 → 组件 | 字段 | 当前值 |
|---|---|---|---|
| 点燃需要按住多久 | 根 → `MazeTorch` | Light Duration | 1 秒 |
| 交互范围 | 根 → 勾选了 Is Trigger 的 `SphereCollider` | Radius | 1.2 |
| 点燃后的照明 | Lit/Light → `Light` | Range / Intensity | 7 / 25 |
| 火光跳动 | Lit/Light → `LightFlicker` | Intensity Amount / Scale Amount / Speed | 0.15 / 0.06 / 6 |

## 3. 女鬼（`Assets/Prefabs/Maze/MazeGhost.prefab`）

| 想调什么 | 节点 → 组件 | 字段 | 当前值 | 说明 |
|---|---|---|---|---|
| 追击速度 | 根 → `TopDownMovement` | Move Speed | 5 | 追击、追踪的基础速度。Sprint Multiplier 保持 1（鬼不冲刺） |
| 游荡、搜索速度 | 根 → `MazeGhostBrain` | Roam Speed Scale | 0.5 | 追击速度的比例，即 2.5 |
| 越点越快 | 根 → `MazeGhostBrain` | Speed Bonus Per Torch | 0.05 | 每点一把速度 +5%，点齐为 ×1.25；设 0 关闭 |
| 游荡时离玩家多远 | 根 → `MazeGhostBrain` | Roam Min / Max Distance | 12 / 30 格 | 目的地按路径距离选；越小遭遇越频繁 |
| 甩掉后的喘息 | 根 → `MazeGhostBrain` | Relax Duration | 15 秒 | 喘息期内游荡不往玩家附近靠 |
| 搜索范围、时长 | 根 → `MazeGhostBrain` | Search Radius / Search Duration | 6 格 / 10 秒 | — |
| 视距 | 根 → `MazeGhostSenses` | Sight Range | 10 | 360°，被墙挡住看不见 |
| 追踪时长 | 根 → `MazeGhostSenses` | Track Time | 3 秒 | 丢失视线后仍知道玩家真实位置的时间，越长越难甩 |
| 听到冲刺 | 根 → `MazeGhostSenses` | Sprint Hearing Range | 5 | 穿墙 |
| 听到点火 | 根 → `MazeGhostSenses` | Torch Hearing Range | 12 | 穿墙 |
| 抓人距离 | CatchZone → `SphereCollider` | Radius | 0.45 | — |
| 抽泣音量、音调 | 根 → `MazeGhostView` | Roam / Pursuit Volume、Roam / Pursuit Pitch、Blend Time | 0.5 / 1、1 / 1.2、0.5 秒 | — |
| 多远能听到抽泣 | Voice → `AudioSource` → 3D Sound Settings | Min / Max Distance | 2 / 12 | 线性衰减 |
| 飘浮、摇摆 | 根 → `MazeGhostView` | Hover Height / Bob Height / Bob Period / Sway Angle | 0.6 / 0.5 / 2.2 秒 / 3° | 竖直方向在画面上约按 0.3 显示 |
| 追击抽搐 | 根 → `MazeGhostView` | Twitch Interval / Twitch Offset | 2～4 秒 / 0.15 | — |
| 头发、裙摆波动 | `Assets/Art/Maze/Materials/M_Ghost` | Wave Amplitude / Frequency / Speed、Hem Fade | 0.02 / 3 / 1.5、0.15 | 改材质，所有女鬼生效 |
| 出生点 | Scene_02 → GhostSpawns 下的 Spawn1～4 | Transform 位置 | 见 `Tech.md` §5 | 首个火把点燃时，选离玩家路径最远的一个 |

## 4. 压力表现（Scene_02 → `MazeDread` 物体）

| 想调什么 | 字段 | 当前值 |
|---|---|---|
| 多近开始紧张 | Dread Range | 10 格 |
| 游荡时的最大威胁度 / 追击时的最低威胁度 | Roam Max / Pursuit Min | 0.5 / 0.6 |
| 紧张来得多快、退得多慢 | Rise Time / Fall Time | 0.5 / 2.5 秒 |
| 心跳何时出现、快慢范围 | Heartbeat Threshold / Heartbeat Pitch | 0.15 / 0.8～1.5 |
| 褪色程度、冷色 | Desaturation / Cold Tint | −70 / (0.8, 0.88, 1) |
| 镜头脉冲 | Pulse Zoom / Pulse Decay | 0.03 / 0.12 秒 |
| 光偶尔一暗 | Flicker Threshold / Flicker Depth | 0.7 / 0.6 |
| 被抓闪红 | Caught Tint / Flash Exposure / Caught Exposure | (1, 0.3, 0.3) / 1.2 / −1 |
| 心跳拍点 | Beat Offsets | 0.042, 0.318（换心跳音效时要重新测） |
| 心跳、出场与被抓提示音的音量 | MazeDread 物体上两个 `AudioSource` 的 Volume | 心跳由脚本控制；提示音 1 |

## 5. 流程、镜头、界面、声音

| 想调什么 | 位置 | 字段 | 当前值 |
|---|---|---|---|
| 被抓演出时长 | Scene_02 → MazeGame → `MazeGame` | Caught Duration | 0.5 秒 |
| 开始、暂停、重开按键 | Scene_02 → MazeGame → `MazeGame` | Start / Pause / Restart | 任意键 / Esc / R |
| 被抓震屏 | Scene_02 → CameraRig/Main Camera → `CameraShake` | Amplitude / Duration | 0.5 / 0.5 秒 |
| 镜头跟随平滑 | Scene_02 → CameraRig → `CameraFollow` | Smooth Time | 0.15 秒 |
| 目标文字和开启颜色 | `MazeHUD.prefab` → 根 → `MazeGuide` | Objective Format / Exit Open Text / Exit Open Color | “点燃火把 {0}/{1}” / “出口已打开——逃出去！” / (0.45, 0.85, 1) |
| 提示文案与时长 | `MazeHUD.prefab` → 根 → `MazeGuide` | Ghost Appeared Text / All Lit Text / Exit Locked Format / Hint Duration | “火光惊醒了什么东西……” / “所有火把已点燃，出口已打开” / “点燃全部火把才能离开 ({0}/{1})” / 2.5 秒 |
| 开局操作条淡出 | `MazeHUD.prefab` → 根 → `MazeGuide` | Controls Fade Time | 1 秒 |
| 开始提示呼吸周期 | `MazeHUD.prefab` → 根 → `MazeFlowPanels` | Start Hint Period | 1.6 秒，透明度 0.45～1 |
| 结算文字格式 | `MazeHUD.prefab` → 根 → `MazeFlowPanels` | Time / Best / Lose Time Format | "用时 {0}" / "最快纪录 {0}" / "坚持了 {0}" |
| 环境底噪音量 | Scene_02 → Ambience → `AudioSource` | Volume | 1 |
| 环境光、色调、基础暗角 | Window → Rendering → Lighting → Environment；`Assets/Settings/Maze_VolumeProfile` | — | 见 `Tech.md` §3 |

## 6. 只能改代码的常量

这些数值一般不需要调，写在脚本里：

| 脚本 | 常量 | 值 | 作用 |
|---|---|---|---|
| `MazeGhostBrain` | `RepathInterval` | 0.3 秒 | 追击时重算路线的间隔 |
| `MazeGhostBrain` | `ArrivalDistance` | 0.15 格 | 离路点多近算到达 |
| `MazeGhostBrain` | `StuckDistance` / `StuckTime` | 0.1 格 / 1 秒 | 卡住判定，卡住后重算路线 |
| `MazeGhostBrain` | `StraightenSkin` | 0.1 格 | 路径拉直时扫掠半径比碰撞框小这么多 |
| `MazeGhostView` | `TwitchDuration` | 0.08 秒 | 一次抽搐的时长 |
| `ExplorationMap` | `PixelsPerCell` / `RecomputeDistance` | 2 / 0.25 格 | 探索记忆的精度和重算频率 |
