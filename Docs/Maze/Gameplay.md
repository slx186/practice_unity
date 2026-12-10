# 迷宫逃脱 · 玩法与技术

> 场景：`Assets/Scenes/Scene_02.unity`　引擎：Unity 6000.3（URP、3D 物理、Tilemap、Input System）　平台：PC，基准分辨率 1920 × 1080
> 状态：**M5c 完成**（操作与目标说明）。下一步候选见 §9 规划（迷宫关卡改版），M5b 伤害机关与生命值暂缓。

---

## 1. 概述

**一句话**：玩家在黑暗迷宫中避开鬼怪，点燃 5 个火把打开出口并逃出。

**参考**：[10 Blaze Escape](https://rawg.io/games/10-blaze-escape)（3D 第一人称）。只参考它的**流程模式**（在迷宫中探索 → 完成目标 → 逃出，期间有威胁追赶），不照搬具体玩法和美术。

**核心循环（当前范围）**：探索迷宫 → 找到火把并点燃 → 躲避鬼怪 → 点齐后前往出口 → 逃出。被抓后可重开。

**后续扩展（待定）**：更多鬼怪类型、伤害机关与生命值、躲藏。

**里程碑**

| 阶段 | 内容 | 状态 |
|---|---|---|
| M0 | 文档、场景骨架 | 完成 |
| M1 | 迷宫（白模）、玩家俯视移动、冲刺与体力、相机跟随、遮挡 | 完成 |
| M2 | 视野：暗环境 + 眼睛光源 + 墙体阴影 + 探索记忆 | 完成（2D 版问题是结构性的，改用 3D 方案，见 §6） |
| M2.5 | 迁移到"3D 场景 + 2D 美术"，清理 2D 视野方案 | 完成 |
| M3 | 出口与流程（开始 / 暂停 / 胜利 / 重开）；重新设计迷宫（3 格通道、房间） | 完成；镜头边界延后（不影响玩法） |
| M4 | 重建迷宫（格子式）+ 逃出条件：点燃 5 个火把后出口打开 | 完成 |
| M5a | 鬼怪追逐与被抓失败 | 完成 |
| M5.5 | 迁移到 Y 朝上 + 3D 物理（行为不变） | 完成 |
| M5a.2 | 鬼的声音与压力演出（第一轮） | 完成，后续由 M5a.3 修正 |
| M5a.3 | 鬼的压力表现修正 | 完成 |
| M5b | 伤害机关与生命值 | 待做 |
| M5c | 操作与目标说明 | 完成 |
| M6 | 正式音效、场景美术、性能优化（§8） | 待设计 |

---

## 2. 玩法规则

### 2.1 操作

| 操作 | 默认按键 | 在哪里改 |
|---|---|---|
| 移动（8 方向，斜向不加速） | WASD、方向键、手柄左摇杆 | `MazePlayer` prefab → `PlayerInputController` 的 Move |
| 冲刺（按住） | Left Shift、手柄左扳机 | `MazePlayer` prefab → `PlayerInputController` 的 Sprint |
| 点燃火把 | 按住 E、手柄 South 键 | `MazePlayer` prefab → `PlayerInputController` 的 Interact |
| 开始 | 任意键 | Scene_02 → MazeGame 的 Start |
| 暂停 / 继续 | Esc | MazeGame 的 Pause |
| 重开 | R（暂停、逃出成功或被抓失败时生效） | MazeGame 的 Restart |

界面上的键名从输入配置读取，改键位后，下次进入关卡时说明自动更新。暂停、胜利和失败面板上的按钮均可用鼠标点击。

### 2.2 冲刺与体力

| 规则 | 默认值 |
|---|---|
| 冲刺速度 = 行走速度 × 倍率 | 行走 6 单位/秒，倍率 1.7，冲刺 10.2 单位/秒 |
| 按住冲刺且在移动时消耗体力；站着不动按冲刺不消耗 | 每秒 30（满体力约冲 3.3 秒） |
| 停止消耗后延迟一段时间才开始恢复 | 延迟 0.8 秒，每秒恢复 20 |
| 体力耗尽进入"力竭"，恢复到一定比例前不能冲刺 | 恢复到 30% 才能再冲 |
| HUD 左下角显示体力条，力竭时变红 | — |

### 2.3 视野：看得见 ≠ 看得清

| 区域 | 表现 | 给玩家的信息 |
|---|---|---|
| 视线内 | 暖色光，清晰，有细节 | 这里现在安全还是危险 |
| 去过、现在看不见 | 冷色暗蓝；已点燃的火把照亮附近地面和墙 | 路往哪走，但不知道那里现在有什么 |
| 没去过 | 全黑 | 不会提前看到别的路线，迷宫要靠自己摸索 |
| 火把 | 没去过时由探索记忆涂黑；视线内显示原色；去过且离开视线后转为偏冷的暗色；点燃后保持原色，火焰和暖光持续显示。颜色在 0.25 秒内渐变 | 已探索的火把可作地标，点亮后更醒目 |
| 鬼怪 | 已实现。仅在视线内显示，`SightTint` 的记忆色透明度为 0，淡入淡出 0.2 秒 | 鬼怪会移动，离开视线后消失 |

- 探索记忆和道具统一用 `ExplorationMap.IsInSight` 判定视线。目标须在眼睛光范围内，且眼睛与目标之间没有墙。
- 主角本身不受灯光影响，在暗处也始终清晰。
- 去过的地方若也全黑，玩家会失去空间感，挫败感大于恐怖感；冷暖对比本身就直观地标出"哪里看得见"。

### 2.4 流程与胜负

等待开始（`Ready`）→ 进行中（`Playing`，可进入 `Paused`）→ 逃出成功（`Won`），或被抓（`Caught`）→ 0.5 秒演出 → 失败（`Lost`）。被抓时立即停止双方移动和计时。演出期间按键无效，失败面板出现后可按 R 或点击按钮重开。


| 结果 | 条件 | 状态 |
|---|---|---|
| 胜利（逃出成功） | 点燃全部 5 个火把后进入出口触发区。显示用时和最快纪录（存本机，键 `Maze.BestTime`），打破纪录时显示"新纪录" | 已实现 |
| 失败 · 被抓 | 鬼的抓人触发器碰到玩家时播放演出，结束后显示失败面板和坚持用时 | 已实现 |
| 失败 · 血量耗尽 | 碰到伤害机关会掉血，血量为 0 时死亡 | M5b |

### 2.5 火把

| 规则 | 数值 / 说明 |
|---|---|
| 目标 | 迷宫里有 5 个火把，全部点燃后出口才打开 |
| 点燃 | 站进火把的交互范围，**按住** E（手柄 South 键）读条 1 秒；读条中松开 = 取消，进度清零 |
| 读条时 | 角色不能移动（移动输入被忽略），此时仍可能被鬼抓住 |
| 点燃后 | 永久亮着：一盏暖色、投阴影的点光源，照亮周围，成为地标；不能再交互 |
| 出口没开 | 暗红门保持关闭，本局首次进入触发区时显示带底板的“点燃全部火把才能离开 (2/5)”，2.5 秒后消失 |
| 出口打开 | 门变回现在的青色，带引导光，走进去胜利 |
| HUD | 进行中和暂停时，左上角显示“点燃火把 2/5”，点齐后换成冷青色的“出口已打开——逃出去！”。右下角操作条仅在进行中显示，首把点燃后用 1 秒淡出，本局不再出现。鬼出现和火把点齐时，中上方各提示一次；每次走到未开的出口都提示当前进度。提示显示 2.5 秒，新提示直接替换旧提示。走近未点燃的火把时，火盆头顶显示交互键徽章与“点燃”，按住时外圈从顶部顺时针填充，松键清零，点燃后隐藏 |
| 暂停 | 读条被打断（暂停时输入组件关闭，按键读不到），恢复后要重新按住 |

| 类型 | 退路 | 数量 | 体验 |
|---|---|---|---|
| 大厅 | 3 个出口；地方开阔，鬼一进眼睛光的范围就能看到，来得及放弃读条选路跑 | 2 | 相对安全，地标感最强 |
| 环路上的转角 / 走廊 | 两个方向，可以绕环路甩开 | 2 | 中等风险 |
| 短死胡同尽头 | 只有一条，但只深 1 个节点，出口外就是四岔路口 | 1 | 高风险；离出生点近，开局还在教学阶段 |

| 编号 | 世界坐标 (x, y) | 位置 |
|---|---|---|
| 1 | (10.5, 6.5) | 向西的短死胡同尽头（深 1 节点） |
| 2 | (4.5, 19.4) | 大厅 A 的西北角（西北区） |
| 3 | (20.5, 11.4) | 大厅 B 的北墙边（地图中部） |
| 4 | (19.5, 23.4) | 北部环路转角的外角（这一格北边、西边是墙） |
| 5 | (32, 3.4) | 东南环路走廊的北墙边 |

摆放规则

| 规则 | 原因 |
|---|---|
| 贴北墙放（东西向走廊里放在最北那一行或中间那一行），不贴南墙 | 南墙在画面上会往上挡住约 1.2 格，贴南墙的东西会被墙顶盖住 |
| 转角放在外角，大厅放在角落或墙边，不挡出入口 | 火把有碰撞（半径 0.3），不能卡住通道 |
| 死胡同里的火把最多 1 个，只深 1 个节点，出口外是路口 | 读条时不能动，深死胡同被鬼堵住必死 |
| 相邻两个火把之间要隔墙 | 一个地标一个区域，不在同一处扎堆 |

### 2.6 鬼怪

| 规则 | 内容 |
|---|---|
| 出场 | **第一个火把点燃时**，鬼在离玩家路径距离最远的可达出生点出现。若四个点都不可达，使用第一个。开局到第一个火把之前是安全的教学阶段 |
| 数量 | 1 只 |
| 抓到 | 鬼的 CatchZone 碰到玩家 → 0.5 秒被抓演出 → 失败面板，可重开 |
| 安全区 | 没有。点燃的火把只是地标，鬼照样进去抓人 |
| 玩家看鬼 | 只在玩家视线内显示（同火盆，用 `ExplorationMap.IsInSight`），0.2 秒淡入淡出；离开视线就消失，不留记忆 |
| 速度 | 追击和追踪的基础速度为 5，由 `TopDownMovement.moveSpeed` 设置；游荡和搜索乘 `roamSpeedScale`（0.5），基础速度为 2.5。点齐 5 个火把后追击速度为 6.25，略快于玩家步速 6，低于冲刺速度 10.2 |
| 进度加压 | 速度倍率为 1 + 0.05 × 已点燃数，点齐时为 1.25；每把增幅设为 0 可关闭 |

#### 感知

| 感知 | 规则 | 数值（prefab 里可调） |
|---|---|---|
| 视觉 | 和玩家同一套规则：在距离内，且两点连线没有被 Wall 层挡住；360° 无朝向 | 距离 10 |
| 追踪 | 看见玩家时追踪计时设满；看不见时倒计时。计时 > 0 期间，鬼知道玩家的真实位置 | 3 秒 |
| 听觉 · 冲刺 | 玩家冲刺时，一定距离内（直线，声音穿墙）的鬼能听到：追踪中则把追踪计时重新设满；没在追踪则产生一个"声音位置" = 玩家当前位置 | 5 |
| 听觉 · 点火 | 火把点燃时，一定距离内的鬼听到，声音位置 = 火把位置 | 12 |

**甩掉的条件**是连续 3 秒既没被看见，也没在 5 格内冲刺。拐弯断开视线后先走出听觉范围，再冲刺。

#### 状态机

| 状态 | 做什么 | 速度 |
|---|---|---|
| 游荡 Roam | 到达目的地后再选。平时从离玩家路径距离 12～30 格的可走格中随机选；喘息期内从距离至少 12 格的可走格中随机选。没有符合条件的格子时全图随机 | 游荡 |
| 追击 Chase | 朝玩家当前位置走，路径每 0.3 秒重算 | 追击 |
| 追踪 Track | 看不见了，但还在追踪计时内：朝玩家**真实位置**走，路径每 0.3 秒重算 | 追击 |
| 搜索 Search | 先走到搜索中心，再反复在距中心路径距离 6 格以内随机选格。搜索共持续 10 秒，包含前往中心的时间 | 游荡 |

| 当前状态 | 条件 | 切换到 |
|---|---|---|
| 任意 | 看见玩家 | 追击 |
| 追击 | 看不见玩家 | 追踪 |
| 追踪 | 追踪计时归零 | 搜索，中心为鬼此刻的位置 |
| 游荡 / 搜索 | 听到声音 | 搜索（中心 = 声音位置，重新开始计时） |
| 搜索 | 满 10 秒 | 游荡并开始 15 秒喘息期 |

喘息期从搜索结束时开始。鬼出场时正常游荡；喘息期内看见玩家会立即追击并结束喘息期。

#### 存在感与压力

先听到抽泣，再从心跳和画面变化感到鬼逼近，进入视线后才看见它。声音穿墙，压力按水平直线距离计算。

| 表现 | 规则与默认值 |
|---|---|
| 环境底噪 | 场景载入即循环播放 2D 古墓环境声 |
| 出场 | 首把火把点燃、鬼就位后播放一声远处的长鸣 |
| 抽泣 | 3D 循环，线性衰减，距离 2～12 格。游荡与搜索的音量 / 音调为 0.5 / 1，追击与追踪为 1 / 1.2，过渡 0.5 秒。被发现时靠抽泣加速、心跳和画面提示 |
| 威胁度 | 鬼未激活时目标为 0。接近度 = 1 − Clamp01(水平距离 ÷ 10)。游荡或搜索时目标 = 0.5 × 接近度，追击或追踪时从 0.6 到 1 按接近度插值。威胁度从 0 升至 1 用 0.5 秒，从 1 降至 0 用 2.5 秒 |
| 心跳 | 威胁度达到 0.15 后，音量从 0 到 1、音调从 0.8 到 1.5。单周期 0.97 秒，原速约每分钟 62 拍 |
| 褪色变冷 | 饱和度随威胁度从 0 降到 −70，颜色滤镜从白过渡到冷色 (0.8, 0.88, 1)。基础暗角固定为 0.2 |
| 心跳脉冲 | 跟随两下心跳的播放位置，正交尺寸瞬时最多缩小 3%，再按 0.12 秒的指数衰减恢复 |
| 光偶尔一暗 | 威胁度高于 0.7 时，只有 Perlin 噪声高于 0.6 才降低眼睛光亮度，最大降幅 60%，光照范围固定 |
| 被抓 | 低沉闷响，幅度 0.5、持续 0.5 秒的震屏。心跳停止，相机尺寸和眼睛光恢复基础值。画面立即闪红，曝光从 +1.2 在 0.5 秒内降到 −1，失败面板在最终画面上显示 |
| 暂停 / 胜利 | 暂停时声音和画面压力保持暂停。胜利后抽泣在 1 秒内淡出，随威胁度回落恢复色彩、镜头尺寸和眼睛光 |

---

## 3. 设计原则

| 原则 | 落到本项目 |
|---|---|
| 3D 空间、2D 美术 | 遮挡、光照、视线这些空间关系交给 3D 引擎按真实位置计算；画面仍是 2D 手绘贴图和 Spine 角色，镜头是星露谷式 3/4 俯视 |
| 所见即所得 | 迷宫布局由场景里的 Walls Tilemap 决定（刷 `Wall` Tile 生成 3D 墙块，同时提供碰撞）；玩家碰撞大小由 MazePlayer 上的 CapsuleCollider 决定。代码不另存地图数据，将来 AI 寻路也直接读 Tilemap |
| 优先用引擎能力 | 墙块自带 BoxCollider；遮挡用深度缓冲；视野用 3D 点光源 + 实时阴影；探索记忆用 URP Decal；高光压缩用色调映射；胜利判定（M3）用 Trigger 回调 |
| 地图是预置的 | 迷宫搭好后存进场景，每次开局都一样，不在运行时生成 |
| 复用通用模块 | 主角外观沿用 Pirate prefab，嵌套在本玩法的 MazePlayer prefab 里；通用逻辑放在 `Scripts/Characters`、`Input`、`Effects`、`UI`，迷宫专属逻辑以后放在 `Scripts/Maze` |

---

## 4. 技术结构

### 4.1 空间约定（新增立体物体必须遵守）

| 约定 | 内容 |
|---|---|
| 地面 | 世界 Y = 0，平面位置用 X、Z。北是 +Z，东是 +X，1 格 = 1 单位。格子 (x, y) 的世界原点是 (x, 0, y) |
| 高度与物理 | +Y 朝上。角色、触发区与火盆实心碰撞体的中心在 Y = 0.5，墙碰撞体覆盖 Y = 0～4。角色刚体锁 Y 位置与全部旋转，平面距离只比较 X、Z。鬼的视线和路径扫掠高度取角色碰撞体中心，代码里不写高度常数 |
| 高度换算 | 正交相机俯角 73.301°，cot 73.301° ≈ 0.3。**世界高度 = 画面上想要的高度 ÷ 0.3**。例如墙在画面上高 1.2 格，世界高 4；人物按画面高度换算，例如高度方向缩放 3.33 |
| 立着的 2D 物体 | Spine、Quad 保持单位旋转，正面朝南（−Z），高度沿 +Y。用不受光材质并关闭投影。URP Unlit 道具接收探索记忆 Decal，需要区分视线内和记忆中的道具挂 SightTint |

为什么要"拉高"：点光源的地面亮度约正比于"光源高度 ÷ 距离³"。光源离地 1 时，脚下和 6 格外差约 200 倍；把所有高度同比例放大约 3.3 倍（光源离地 3.3、仍是墙高的 0.83），差距降到约 5 倍。同比例拉伸不改变任何遮挡关系，相机俯角以约 0.3 的比例显示这些高度。

### 4.2 脚本

| 脚本 | 目录 | 职责 |
|---|---|---|
| `ICharacterMotor` | Characters | 移动组件的统一接口：输入通过它下达移动意图（`SetMoveInput`、`SetSprint`），表现层通过它读状态（`IsMoving`、`FacingX`）。`PlatformerMovement`（Shaft）和 `TopDownMovement` 都实现它 |
| `TopDownMovement` | Characters | Rigidbody 在 XZ 平面驱动八向移动；最终速度乘 `SpeedScale`，玩家为 1；有 `CharacterStamina` 时冲刺消耗体力 |
| `LineOfSight` | AI | 检查两点的 3D 距离，用 Physics.Linecast 检查 Wall 层遮挡 |
| `Planar` | AI | 计算 XZ 平面的位移与距离 |
| `GridPathfinder` | AI | 从墙 Tilemap 查询可走格，提供四向 A*、SphereCast 路径拉直和 BFS 格距。拉直高度取起点的 Y |
| `CharacterStamina` | Characters | 体力：消耗、延迟恢复、力竭门槛 |
| `SpineCharacterView` | Characters | Spine 表现层，读 `ICharacterMotor` 驱动 run 动画和左右朝向（两个玩法共用） |
| `PlayerInputController` | Input | 各玩法通用：读取 Move、Sprint 和 Interact。移动和冲刺交给 `ICharacterMotor`；`MoveLocked` 时向移动组件发送零输入并关闭冲刺 |
| `InputActionDisplay` | Input | 读取 action 的第一个键盘绑定显示名，支持复合绑定 |
| `CameraFollow` | Effects | 挂在 CameraRig 上平滑跟随目标的水平位置（只动 XZ）。震屏只动子节点 Main Camera |
| `CameraShake` | Effects | 通用震屏，可绑定受伤事件，也可由脚本调用 `Shake()`。偏移在相机自身的画面平面内 |
| `ExplorationMap` | Effects | 记录去过的地方，用 Decal 涂黑未探索区域，并提供 `IsInSight` 视线判定（§5.4） |
| `SightTint` | Effects | 按本物体的位置判定视线，以 `MaterialPropertyBlock` 在原色和记忆色间渐变；支持锁定原色 |
| `LightFlicker` | Effects | 用 Perlin 噪声轻微改变灯光强度与可选物体的本地 Y 缩放，每个实例使用不同起点 |
| `StaminaBar` | UI | 按体力比例横向缩放填充条，力竭换色 |
| `MazeGame` | Maze | 广播点火事件；首把点燃时激活鬼，点齐后开门；管理胜负、计时、纪录和重开 |
| `MazeGhostSenses` | Maze | 提供玩家视线、追踪计时、真实位置和最近听到的声音 |
| `MazeGhostBrain` | Maze | 鬼的状态机、路线跟随，以及出场、状态变化和抓人事件 |
| `MazeGhostView` | Maze | 混合抽泣的音量和音调，控制 Body 的镜像、飘浮、摇摆、抽搐和影子缩放 |
| `MazeDread` | Maze | 计算威胁度，控制心跳、相机正交尺寸、眼睛光和 Color Adjustments，触发出场长鸣和被抓反馈 |
| `MazeExit` | Maze | 切换锁定和开启两组门与灯；进入 Trigger 时发出 `LockedReached` 或 `Reached` |
| `MazeTorch` | Maze | 提供徽章锚点 `PromptAnchor`；点燃时将火盆设为持续原色，开启火焰与灯光并发出 `Lit` |
| `MazeTorchLighter` | Maze | 跟踪交互范围内的火把，按住交互键时锁移动并累计进度 |
| `MazeTorchHUD` | Maze/UI | 将火把锚点投影到 HUD，显示按键徽章和环形进度 |
| `MazeGuide` | Maze/UI | 管理目标栏、开局操作条和关键提示条，填入界面键名 |
| `MazeFlowPanels` | Maze/UI | 显示开始、暂停、胜利和失败面板，控制开始提示呼吸闪烁，更新用时与纪录并转发按钮操作 |

通用脚本放在各自的通用目录。`Maze*` 是本玩法专属，放在 `Scripts/Maze/`。

**血量**：M5b 加伤血机关时，直接给 MazePlayer 挂通用的 `CharacterHealth`（和 Shaft 共用），不另做一套。

### 4.3 渲染设置

| 项 | 做法 |
|---|---|
| 渲染器 | `Assets/Settings/Maze_Renderer.asset`：`PC_Renderer` 的复制，渲染路径 **Forward**，开启 Decal 渲染功能（DBuffer，只影响 Albedo）。在 `PC_RPAsset` / `Mobile_RPAsset` 的 Renderer List 里排第 2 个（索引 1），只有 Scene_02 的相机使用。迁移前斜切投影会让 Forward+ 剔错点光源，迁移后已是标准投影，可以改用 Forward+（见 §8 待办） |
| 每物体光源上限 | `PC_RPAsset` 和 `Mobile_RPAsset` 的 Forward 附加光源上限均为 8。地面是一整块面片，照到地面的点光源都计入同一渲染器的预算。现在最多 7 盏（眼睛光、出口灯、5 盏火把灯） |
| 阴影图集 | `PC_RPAsset` 开启附加光源阴影和软阴影，图集 4096 × 4096，按 1024² 计有 16 份。眼睛光用 High（1024），占 6 份；每盏火把用 Medium（512），占 1.5 份。眼睛光与 6 盏火把同时投影占 15 份 |
| 后期 | 场景的全局 `PostProcessVolume` 使用 `Assets/Settings/Maze_VolumeProfile.asset`。Tonemapping 为 Neutral，静态 Vignette 强度 0.2、黑色、平滑度 0.4。Color Adjustments 覆盖曝光（0）、饱和度（0）与滤镜（白），主相机开启后期处理 |
| 环境光 | Scene_02 的 Lighting → Environment：Flat，偏冷的暗蓝 (0.2, 0.23, 0.32)（按场景保存，不影响其他场景） |

### 4.4 迷宫：Tilemap 与资源

```
Maze (Grid, Cell Size 1×1，Cell Swizzle XZY，原点在左下角)
└── Walls  Tilemap（无 TilemapRenderer），物理层 Wall
           每格刷 Wall Tile → 生成一个 Wall prefab，Body 自带 BoxCollider
Floor      一块铺满迷宫范围的面片（37 × 25），URP Lit，接收阴影
```

| 资源 | 路径 | 说明 |
|---|---|---|
| `Wall` Tile | `Assets/Art/Maze/Tiles/Wall.asset` | 普通 Tile：Instanced Game Object = `Wall` prefab，碰撞由实例提供；Sprite = `Wall_Preview`，只用于调色盘里的预览 |
| `Wall` prefab | `Assets/Prefabs/Maze/Wall.prefab` | 全部节点在 Wall 层。Body 为位置 (0, 2, 0)、缩放 (1, 4, 1) 的 Cube，带 1 × 1 × 1 的本地 BoxCollider，投影子。Front 为位置 (0, 2, −0.501)、缩放 (1, 4, 1) 的南面面片，两者均为单位旋转。Front 使用`M_WallFront`，不投影子 |
| 调色盘 | `Assets/Art/Maze/Palettes/Maze_Palette.prefab` | 只有一枚 Wall 图章；Active Tilemap 选 Walls 刷 / 擦 |
| 材质 | `Assets/Art/Maze/Materials/` | 场景：`M_Floor`、`M_WallFront`、`M_WallTop`（URP Lit），`M_Floor` 的 `_BaseMap` 和 `_MainTex` 平铺为 (37, 25)，每格一张贴图；`M_ExplorationFog`（URP Decal 着色器）。道具与角色：`M_TorchBrazier`、`M_TorchFlame`、`M_ExitDoor`、`M_ExitDoorLocked`、`M_Ghost`（`GhostSway` 着色器）、`M_GhostShadow` |
| 贴图 | `Assets/Art/Maze/Textures/` | `T_Floor`、`T_WallFront`（可平铺），`T_TorchBrazier`、`T_TorchFlame`、`T_Ghost`、`T_SoftShadow` |
| 着色器 | `Assets/Art/Maze/Shaders/GhostSway.shader` | 女鬼专用：不受光、双面、按高度水平波动、下缘渐隐 |
| 界面贴图 | `Assets/Art/Maze/UI/` | `T_UICircle`、`T_UIRing`（火把徽章） |
| 音效 | `Assets/Audio/Maze/` | 5 段，来源与处理见 `Art.md` §1 |
| 物理材质 | `Assets/Physics/NoFriction3D.physicMaterial` | 玩家和鬼的胶囊用，摩擦为 0，贴墙移动不卡 |

**通道规格**（关卡设计必须遵守）

| 规则 | 原因 |
|---|---|
| 东西走向的通道至少 **3 格宽**（南北方向的宽度） | 南边的墙在画面上会往上挡住约 1.2 格（墙高），2 格宽的东西向通道只剩不到 1 格看得见，人走进去也几乎被挡住，看起来像堵死了 |
| 南北走向的通道可以 **2 格宽**（窄道，制造压迫感） | 南北向通道两侧的墙不会往通道里挡 |
| 通道和房间、通道和通道的**接口宽度 ≥ 通道宽度** | 接口只有 1 格时，画面上看得到开口，但胶囊碰撞框很难对准，玩家会觉得"有空当却过不去" |

**格子式结构规则**（关卡设计必须遵守）

| 规则 | 数值 |
|---|---|
| 节点网格 | 12 列 × 6 行。节点 (i, j) 占地面 x = 1+3i ~ 2+3i、y = 1+4j ~ 3+4j（2 宽 × 3 高） |
| 东西向通道 | 3 格高（节点之间的连接占 x = 3+3i 这一列的 3 格） |
| 南北向通道 | 2 格宽（节点之间的连接占 y = 4+4j 这一行的 2 格） |
| 墙 | 相邻两条通道之间的墙厚 1 格；墙只铺在地面外围一圈 |
| 大厅 | 2 × 2 个节点合并（5 × 7 格），至少 3 个出口、都在环路上。A：x 4~8、y 13~19；B：x 19~23、y 5~11 |
| 出口房 | 同样 2 × 2 节点（x 31~35、y 17~23），只有西边一个入口 |
| 死胡同 | 最深 2 个节点，不分叉；总数 6~8 个 |
| 环路 | 每个绕一圈不少于 8 个节点（留给 M5 被追时绕圈） |

当前迷宫为 37 × 25 格，共 285 格墙。玩家从左下角走廊的西端出发，沿途有两个大厅，出口在右上角房间的北墙前。

```
     0000000000111111111122222222223333333
     0123456789012345678901234567890123456
y=24 ################################EEE##
y=23 #........#........#4.......#..#.....#
y=22 #........#........#........#..#.....#
y=21 #........#........#........#..#.....#
y=20 #..####..#..#..####..####..#..#.....#
y=19 #..#2....#..#........#.....#........#
y=18 #..#.....#..#........#.....#........#
y=17 #..#.....#..#........#.....#........#
y=16 #..#.....#..#######..####..#..#######
y=15 #..#.....#..............#.....#.....#
y=14 #..#.....#..............#.....#.....#
y=13 #..#.....#..............#.....#.....#
y=12 #..#..#..####..#######..####..#..####
y=11 #.....#..#.....#....3......#........#
y=10 #.....#..#.....#...........#........#
y=9  #.....#..#.....#...........#........#
y=8  #..####..####..#..#.....#..####..#..#
y=7  #..#.....#........#.....#........#..#
y=6  #..#.....#1.......#.....#........#..#
y=5  #..#.....#........#.....#........#..#
y=4  #..####..####..#..#######..#######..#
y=3  #..............#................5...#
y=2  #SS............#....................#
y=1  #..............#....................#
y=0  #####################################
```
`S` 出生区域，`E` 出口门所在的北墙，`1`～`5` 火把，`.` 地面，`#` 墙。

### 4.5 场景层级（Scene_02）

| 节点 | 内容 |
|---|---|
| CameraRig | 初始位置 (4.5, 0, 4.5)，单位旋转。`CameraFollow` 跟随 Player 的 XZ 坐标，平滑 0.15 秒。场景的 `AudioListener` 位于此处 |
| CameraRig/Main Camera | 倾斜正交 Size 5.747，本地位置 (0, 19.157, −5.747)，绕 X 轴转 73.301°。Renderer 索引 1（Maze_Renderer），开启后期处理。挂 `CameraShake`，由 `MazeDread` 调用 |
| Floor | 地面面片，位置 (18.5, 0, 12.5)，绕 X 轴转 +90°，缩放 (37, 25, 1) |
| Maze | Grid 使用 XZY，Walls 实例化墙块。`GridPathfinder` 从 Walls 读取格子 |
| Player | `Prefabs/Maze/MazePlayer.prefab` 的实例，出生点 (2, 0, 2.5) |
| Exit | `Prefabs/Maze/MazeExit.prefab` 的实例，位置 (33.5, 0, 23.25)，出口房北墙前 |
| Torches | 下面是 `Torch1`～`Torch5` 五个实例，格子平面位置见 §2.5，世界坐标为 (x, 0, y)。各自的 `SightTint.map` 指向 ExplorationFog 的 `ExplorationMap` |
| GhostSpawns | Spawn1 (35, 0, 2.5)、Spawn2 (2, 0, 22.5)、Spawn3 (35, 0, 10.5)、Spawn4 (26, 0, 22.5) |
| Ghost | 默认未激活的 `MazeGhost` 实例，编辑位置 (35, 0, 2.5)，引用玩家移动组件、`MazeGame`、`GridPathfinder` 和 `ExplorationMap` |
| MazeGame | 引用 Player、Exit、5 个火把、Ghost 和 4 个出生点 |
| MazeDread | 挂 `MazeDread` 和两个 2D AudioSource（心跳与出场 / 被抓提示音），引用 Ghost、Player、EyeLight、PostProcessVolume、Main Camera 及其震屏组件 |
| Ambience | 2D AudioSource，`Ambience.wav` 自动循环播放，音量 1 |
| EventSystem | EventSystem + InputSystemUIInputModule，让 UI 按钮能被点击 |
| PostProcessVolume | 全局 Volume（Maze_VolumeProfile） |
| ExplorationFog | `ExplorationMap` + Decal Projector（§5.4），编辑位置 (24, 10, 16)，绕 X 轴转 +90° |
| HUD | `Prefabs/Maze/MazeHUD.prefab` 的实例；场景绑定 `MazeFlowPanels.game`、`StaminaBar.stamina` 和 `MazeTorchHUD` 的 `game`、`lighter`、`cam`（Main Camera） |

**MazeHUD prefab**（`Assets/Prefabs/Maze/MazeHUD.prefab`）：从 ShaftHUD 复制改出，白模阶段沿用它的面板和按钮贴图。

```
MazeHUD（Canvas + CanvasScaler + GraphicRaycaster + MazeFlowPanels + MazeTorchHUD + MazeGuide）
├ Vignette      全屏四角压暗
├ StaminaBar    左下角体力条（底条 + Fill）
├ Objective     左上角当前目标（进行中与暂停时显示），40 号字，带淡阴影（Shadow），经过亮处时也看得清
├ TorchPrompt   跟随火把头顶，含 Badge、RingTrack、RingFill、Key、Label
├ ControlsBar   右下角开局操作条（CanvasGroup + Text）
├ HintBar       中上方关键提示，带自适应文字宽度的底板
├ StartPanel
│ ├ Dim        全屏黑色遮罩，透明度 0.6
│ └ Card       960 × 680，复用暂停面板底板
│   └ Title、Goals、Divider、Controls、Hint、Best（没有纪录时隐藏）。Goals 用 ContentSizeFitter 按文字宽度收紧，整块居中、块内左对齐
├ PausePanel    760 × 800 的 Frame
│ └ Title、ResumeButton、RestartButton、Divider、Goals（同上，整块居中）、Controls
├ WinPanel      逃出成功、用时、最快纪录、新纪录标记、再来一局
└ LosePanel     被抓住了、坚持用时、再来一局
```

**MazeExit prefab**（`Assets/Prefabs/Maze/MazeExit.prefab`）

| 节点 | 内容 |
|---|---|
| MazeExit（根） | BoxCollider（Trigger，3 × 1 × 1.5，中心 (0, 0.5, 0)）+ `MazeExit`，可从房内进入触发区 |
| Locked（开局显示） | Door 用暗红 `M_ExitDoorLocked`；Glow 为红色点光源，范围 3、强度 4，无阴影 |
| Open（点齐火把后显示） | Door 用冷青 `M_ExitDoor`；Glow 为冷青点光源，范围 5、强度 12，无阴影 |
| 两组 Door / Glow | 门用单位旋转，位置 (0, 2, 0.74)，缩放 (3, 4, 1)，贴在北墙前。点光源位置 (0, 1.5, 0) |

**MazePlayer prefab**（`Assets/Prefabs/Maze/MazePlayer.prefab`）

| 节点 | 内容 |
|---|---|
| MazePlayer（根） | Rigidbody（无重力，锁 Y 位置及全部旋转，Interpolate，Continuous），CapsuleCollider（X 轴，长 1.1，半径 0.15，中心 (0, 0.5, 0.11)，`NoFriction3D`）、TopDownMovement、CharacterStamina、PlayerInputController、MazeTorchLighter |
| Pirate | 嵌套的 `Prefabs/Characters/Heroes/Pirate.prefab`（只有外观）。单位旋转，沿 Y 缩放 3.33，抬高至 (0, 0.24, 0)（抵消 Spine 节点为 2D 对齐加的 -0.062 偏移，拉伸后约 0.21，否则脚会沉到地面下）；Spine 关闭投影，避免挡住自己的光 |
| EyeLight | 3D 点光源（眼睛）：位置 (0, 3.3, 0.11)，离地 3.3，低于墙顶；范围 14，强度 40，暖色，软阴影 High 档（1024） |

和 ShaftPlayer 对比：输入共用。MazePlayer 用 3D 物理，ShaftPlayer 用 2D 物理。移动组件按移动方式区分（`TopDownMovement` / `PlatformerMovement`）；ShaftPlayer 多了 `CharacterHealth` 和本玩法专属的 `ShaftLandingHeal`，MazePlayer 多了 `CharacterStamina`、`MazeTorchLighter` 和眼睛光源。

**MazeTorch prefab**（`Assets/Prefabs/Maze/MazeTorch.prefab`）

| 节点 | 内容 |
|---|---|
| MazeTorch（根） | Default 层，`MazeTorch`、`SightTint`，两个 SphereCollider，交互 Trigger 半径 1.2，实心半径 0.3，中心均为 (0, 0.5, 0)。记忆色为 (0.32, 0.36, 0.48, 1)，渐变时间为 0.25 秒 |
| Brazier | 竖立 Quad，位置 (0, 1.835, 0)，单位旋转，缩放 (0.9, 3.67, 1)，底边贴地。`M_TorchBrazier` 用 URP Unlit 和 Alpha Clipping（阈值 0.5），由根节点的 `SightTint` 单独设置颜色 |
| PromptAnchor | 位置 (0, 5.763, 0) 的空物体，作为徽章的世界坐标 |
| Lit / Flame | 默认关闭。竖立 Quad，位置 (0, 3.961, −0.02)，单位旋转，缩放 (0.6, 2.67, 1)，底部对齐盆口。`M_TorchFlame` 使用透明 Unlit 材质 |
| Lit / Light | 暖色点光源 (0, 3, −0.4)，范围 7、强度 25，软阴影 Medium 档（512）。`LightFlicker` 同时微调灯光强度和 Flame 本地 Y 缩放 |

**MazeGhost prefab**（`Assets/Prefabs/Maze/MazeGhost.prefab`）

| 节点 | 内容 |
|---|---|
| MazeGhost（根） | Ghost 层。Rigidbody 同玩家，使用 `NoFriction3D` 的 X 轴 CapsuleCollider 长 1.1、半径 0.15，中心 (0, 0.5, 0)，按鬼自己的立绘居中。`TopDownMovement`（行走 5，冲刺倍率 1）、`MazeGhostSenses`、`MazeGhostBrain`、`MazeGhostView`、`SightTint` |
| Body | 竖立 Quad，基础位置 (0, 3.3, 0)，缩放 (1.13, 6.6, 1)。`M_Ghost` 使用透明双面的 `GhostSway` 着色器和 `T_Ghost.png`。视线内色为 (0.86, 0.9, 1, 0.92)，记忆色为 (1, 1, 1, 0)，渐变 0.2 秒。默认朝右，按 `FacingX` 镜像 |
| Shadow | 平躺 Quad，绕 X 转 90°，位置 (0, 0.02, 0)，基础缩放 (0.9, 0.45, 1)。材质 `M_GhostShadow` 使用 `T_SoftShadow.png`，与 Body 一起由 `SightTint` 淡入淡出 |
| Voice | 位于根节点原点，一个线性衰减的 3D AudioSource 循环播放 `GhostBreath.wav`，Doppler 为 0 |
| CatchZone | Default 层，半径 0.45、中心 (0, 0.5, 0) 的 SphereCollider Trigger，触发事件交给根节点的 `MazeGhostBrain` |

**物理层**：Wall 为第 6 层，Ghost 为第 7 层。3D 碰撞矩阵中 Ghost 仅与 Wall 碰撞，Default 层的 CatchZone 负责抓人。

### 4.6 调参指南（数值放在哪）

**怎么改**：prefab 在 Project 窗口的 `Assets/Prefabs/Maze/` 下，双击打开后选中对应节点，在 Inspector 里找到组件和字段。场景对象在 Scene_02 的 Hierarchy 里选中。

- 改**prefab**而不是场景里的实例：场景里 Player、Ghost、Torch1～5 都是 prefab 实例，在实例上改会变成"覆盖"，其他实例不会跟着变。
- Play 模式下改的数值，退出时会被还原。可以先在 Play 模式里试出合适的值，记下后退出再填。

#### 玩家（`Assets/Prefabs/Maze/MazePlayer.prefab`）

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

#### 火把（`Assets/Prefabs/Maze/MazeTorch.prefab`）

| 想调什么 | 节点 → 组件 | 字段 | 当前值 |
|---|---|---|---|
| 点燃需要按住多久 | 根 → `MazeTorch` | Light Duration | 1 秒 |
| 交互范围 | 根 → 勾选了 Is Trigger 的 `SphereCollider` | Radius | 1.2 |
| 点燃后的照明 | Lit/Light → `Light` | Range / Intensity | 7 / 25 |
| 火光跳动 | Lit/Light → `LightFlicker` | Intensity Amount / Scale Amount / Speed | 0.15 / 0.06 / 6 |

#### 女鬼（`Assets/Prefabs/Maze/MazeGhost.prefab`）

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
| 出生点 | Scene_02 → GhostSpawns 下的 Spawn1～4 | Transform 位置 | 见 §4.5 | 首个火把点燃时，选离玩家路径最远的一个 |

#### 压力表现（Scene_02 → `MazeDread` 物体）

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

#### 流程、镜头、界面、声音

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
| 环境光、色调、基础暗角 | Window → Rendering → Lighting → Environment；`Assets/Settings/Maze_VolumeProfile` | — | 见 §4.3 |

#### 只能改代码的常量

这些数值一般不需要调，写在脚本里：

| 脚本 | 常量 | 值 | 作用 |
|---|---|---|---|
| `MazeGhostBrain` | `RepathInterval` | 0.3 秒 | 追击时重算路线的间隔 |
| `MazeGhostBrain` | `ArrivalDistance` | 0.15 格 | 离路点多近算到达 |
| `MazeGhostBrain` | `StuckDistance` / `StuckTime` | 0.1 格 / 1 秒 | 卡住判定，卡住后重算路线 |
| `MazeGhostBrain` | `StraightenSkin` | 0.1 格 | 路径拉直时扫掠半径比碰撞框小这么多 |
| `MazeGhostView` | `TwitchDuration` | 0.08 秒 | 一次抽搐的时长 |
| `ExplorationMap` | `PixelsPerCell` / `RecomputeDistance` | 2 / 0.25 格 | 探索记忆的精度和重算频率 |

---

## 5. 关键机制实现

### 5.1 俯视移动与冲刺（TopDownMovement）

- `FixedUpdate` 里设置 `Rigidbody.linearVelocity = (输入.x, 0, 输入.y) × 速度 × SpeedScale`，输入长度截到 1，所以斜向不会更快。
- 冲刺条件：按着冲刺键、正在移动、`CharacterStamina.TryDrain` 返回 true（力竭时返回 false）。三个条件都满足才乘以倍率。
- 朝向：只有横向输入不为 0 时才更新 `FacingX`；纯上下移动保持上一次的左右朝向（Pirate 只有侧面动画）。

### 5.2 倾斜正交相机与遮挡

- 相机使用标准正交投影，绕 X 轴俯视 73.301°。cot 73.301° ≈ 0.3，决定竖直高度与地面纵深的画面换算。Size = 6 × sin 73.301° ≈ 5.747，补偿俯角造成的地面纵向缩短。
- 深度缓冲按真实 3D 位置决定前后遮挡。角色在墙的北侧会被墙挡住，在南侧时站在墙前面。

### 5.3 视野（眼睛光源 + 实时阴影）

- 地面和墙用眼睛光与实时阴影呈现视野，阴影由引擎从光源位置往 6 个方向渲染。火盆用 §5.4 的视线判定更新颜色。
- 光源低于墙顶，所以墙顶照不到；墙背对光源的面（法线朝外）不受光；被墙挡住的地面在阴影里。
- 墙块 Body 投影子、Front 面片不投（避免重复）；地面接收阴影。
- 探索过的地方保留冷色环境光轮廓，已点燃的火把还能照亮周围。探索记忆仍按眼睛光源的视线记录（§5.4）。
- 色调映射（Neutral）把近处超亮的部分柔和压下来，所以光强可以调高，让远处够亮。

### 5.4 探索记忆（ExplorationMap + Decal）

- **记录**：一张覆盖地图的贴图（范围取自 Walls Tilemap，每格 2 × 2 像素，双线性放大），alpha 1 = 没去过。视点（EyeLight 的位置）到地面像素之间没被 Wall 层挡住、且在 EyeLight 的 Range 内，这个像素就算去过；同时揭开一格内的墙像素，走廊两侧的墙顶留在记忆里。只检测还没去过的像素；视点移动超过 0.25 格才重新检测。
- **显示**：URP Decal Projector 沿 −Y 投影，按世界 XZ 取样，把未探索区域的地面、墙和 URP Unlit 火盆涂黑。投影框运行时按地图世界范围摆好，沿 Y 覆盖 −0.5～20.5。主角的 Spine 着色器不接收贴花。
- **复用**：`Reveal` 与 `SightTint` 通过 `ExplorationMap.IsInSight` 共用 `LineOfSight.Check`；鬼看玩家也用 `LineOfSight.Check`。火把和鬼用各自根节点的世界位置查玩家视线，已点燃的火盆持续使用原色。

### 5.5 流程（MazeGame）

- 开局 `PlayerInputController` 关闭（角色不能动）；按开始键后打开并开始计时（只在进行中累计 `Time.deltaTime`）。
- 暂停时令 `Time.timeScale = 0`、`AudioListener.pause = true` 并关闭输入，继续时恢复。重开键在 `Paused`、`Won`、`Lost` 响应。重开时恢复时间和声音后按 build index 重载 Scene_02，销毁 `MazeGame` 时也恢复时间和声音。
- 进入已开启的出口时比较并保存最快用时，再调用 `EndRound(State.Won)`。被鬼抓到时以 `EndRound(State.Caught)` 开始 0.5 秒倒计时，到时切入 `Lost`。`MazeDread` 从只读属性 `CaughtDuration` 获取曝光过渡时长。
- `EndRound` 关闭玩家输入和鬼的决策 / 移动组件，后续帧停止计时，感知只在 `Playing` 更新。玩家输入在关闭时清零，刚体速度在下一物理步归零。
- `MazeFlowPanels` 到 `Lost` 才显示失败面板。`Caught` 期间隐藏目标栏、操作条、交互徽章和提示条。`Ready` 时用不受时间缩放影响的正弦波控制开始提示的透明度。

### 5.6 火把与出口

- `MazeTorchLighter` 记录进入和离开的火把 Trigger。按住交互键时，按 `Time.deltaTime / LightDuration` 累加进度，同时通过 `MoveLocked` 将移动和冲刺输入清零。松开键、离开范围或暂停时清零。
- 进度满后调用 `MazeTorch.Ignite()`，开启火焰和暖光，并只发出一次 `Lit`。
- `MazeGame` 根据 `Lit` 更新火把计数并发出 `TorchesChanged`。全部点燃时调用 `MazeExit.Open()`。测试场景未配置火把时，出口开局即开。
- `MazeExit` 根据门的状态发出 `Reached` 或 `LockedReached`。`MazeGame` 只在进行中转发 `ExitLocked`。
- 镜头更新后，`MazeTorchHUD` 将交互目标的 `PromptAnchor` 用主相机换算到 Overlay 画布坐标，并用读条进度设置 `RingFill.fillAmount`。
- `MazeGuide` 监听 `MazeGhostBrain.Spawned`、`MazeGame.TorchesChanged` 和 `MazeGame.ExitLocked`，更新目标、触发开局操作条淡出或替换提示。离开 `Playing` 时清除提示和淡出状态。

### 5.7 鬼怪 AI

- 首个火把点燃时，`MazeGame` 激活鬼并调用 `MazeGhostBrain.Spawn`，随后广播 `TorchLit`。`Spawn` 用 BFS 从玩家位置计算格距，选最远的可达出生点。
- `MazeGhostSenses` 读取玩家位置、实际冲刺状态和 `TorchLit` 事件，提供视线、追踪计时和最近声音位置。看玩家时，连线两端取双方碰撞体中心的高度，水平位置取各自的 Transform。听觉用 XZ 距离。`MazeGhostBrain` 按 §2.6 切换状态和目的地。追击及追踪的 `SpeedScale` 为 1，游荡及搜索为 0.5，再乘火把进度倍率。鬼只提交移动方向和速度倍率。
- `GridPathfinder` 直接读取 Tilemap，四方向 A* 生成格心路径。格心在 Y = 0。SphereCast 在鬼碰撞体中心的高度拉直，用胶囊 X、Z 半轴中较大的一个减去 0.1 格作为半径，减少起点贴墙导致的误判。BFS 提供出生点、游荡和搜索的路径距离。
- 追击和追踪每 0.3 秒重算，距路点小于 0.15 格算到达；尝试移动时若连续 1 秒位移不足 0.1 格，则重算路线。选中鬼可在 Scene 视图查看路径和当前状态的颜色。

### 5.8 声音与压力

- `MazeGhostBrain.Spawned` 在鬼就位后触发长鸣。`StateChanged` 只在状态值改变时触发，`MazeGhostView` 据此混合抽泣音量和音调。抽泣是线性衰减的 3D 音源，环境底噪、心跳、出场长鸣和被抓闷响是 2D 音源。
- `MazeDread` 单独控制相机正交尺寸、眼睛光亮度和 Color Adjustments。基础尺寸和亮度在 `Awake` 读取，Color Adjustments 通过 `volume.profile` 的实例修改。
- 按 `heartbeat.time` 和成品双拍起点 0.042、0.318 秒计算至最近一拍的时间（含循环边界）。镜头脉冲乘以心跳音量，并按 `exp(−t / pulseDecay)` 恢复。音调改变时，镜头跟随同一播放位置。
- `MazeDread` 在 `Playing` 更新威胁度，`Paused` 保持，`Won` 恢复基础色彩、光亮度与尺寸。进入 `Caught` 时停止心跳、恢复亮度和尺寸、闪红并开始降低曝光，`Lost` 保持末帧。
- `MazeGhostView` 单独更新 Body 的本地变换。基础位上移 0.6，按 2.2 秒周期浮动 ±0.5，按 1.3 倍周期绕 Z 摇摆 ±3°。追击或追踪时隔 2～4 秒水平抖动 ±0.15、持续 0.08 秒，首帧隐藏 Body。动作使用游戏时间，随机源独立于 AI。
- `GhostSway` 片元采样按高度作水平波动（幅度 0.02 UV、波数 3、速度 1.5），下缘 15% 渐隐。立牌沿底部摆动时，位置固定的影子按浮动缩小到 0.85 倍。Body 和 Shadow 共用 `SightTint` 的 `_BaseColor`。

### 5.9 操作与目标说明

- 开始说明卡和暂停面板展示点燃 5 个火把、点齐后开出口、火光和奔跑声会引来她三条目标，以及移动、冲刺、按住交互键点火、暂停的键位。说明卡另有“按任意键开始”和最快纪录。
- `MazeGuide.Awake` 从 `PlayerInputController` 的 `MoveAction`、`SprintAction`、`InteractAction` 和 `MazeGame` 的 `PauseAction`、`RestartAction` 读取键名，一次性替换 `keyTexts` 中的 `{move}`、`{sprint}`、`{interact}`、`{pause}`、`{restart}`。开始和暂停面板的键位、开局操作条、火把徽章及各流程按钮共用这一套绑定。
- `InputActionDisplay.Keyboard` 跳过手柄等非键盘绑定，使用 `GetBindingDisplayString` 获取显示名。复合绑定中各部分都是单字符时连写，四向单键按上、左、下、右得到 WASD，其余多字符组合以 `/` 分隔。
- 布局、字体、颜色和文案在 `MazeHUD.prefab` 中设置。界面沿用 Unity 内置字体，正式中文字体方案见 `Art.md` §4.3。

---

## 6. 设计决策记录

| 决策 | 原因 |
|---|---|
| 开局讲清楚，游戏中只在关键时刻提示 | 常驻说明会挡住画面，也会削弱恐怖感 |
| 键位文字从输入配置读取 | 按键只存一份，改键位时说明自动更新 |
| 目标和提示从 `MazeTorchHUD` 拆到 `MazeGuide` | 徽章跟随场景里的火把，目标和提示属于全局界面 |
| 迷宫预置，不随机生成 | 解谜和追逐需要精心设计的路线；也符合"所见即所得" |
| 鬼在首个火把点燃时出现 | 开局留出安全的教学阶段 |
| 鬼的声音穿墙，威胁度按水平直线距离计算 | 玩家能在看见它之前感觉到它在附近，提前获得反应时间 |
| 压力反馈作用在画面亮处 | 迷宫边缘本身多为黑色，继续加深暗角很难察觉 |
| 被抓改为 0.5 秒闷响、震屏与闪红 | 火把光会盖过熄灯，较长的静止画面像卡顿 |
| 女鬼增加飘浮、波动和地面影子 | 固定立牌直接平移缺乏体积和空间位置感 |
| 声音收敛为五段真实素材 | 用环境底噪、抽泣与心跳建立持续紧张，结合克制的出场和被抓提示 |
| AudioListener 放在 CameraRig | 听点从相机的高处移到随玩家移动的地面位置，空间音效的距离和左右方向更符合实际位置 |
| 女鬼可见高度约为主角站立高度的 1.1 倍 | 以 Pirate 的 Spine 包围盒核对，略高的轮廓能保留近似人形的压迫感 |
| 追踪计时内鬼知道玩家真实位置 | 拐角只会暂时切断视线，玩家仍需拉开距离 |
| 游荡目的地偏向玩家 | 全图随机在 72 节点迷宫里遭遇太少；按路径格距选点保持追逐节奏 |
| 鬼用四态状态机，拆分感知、决策、移动和寻路 | 四种行为可直接调试；需要更复杂的决策时可替换 Brain |
| 火把只作地标 | 点火后仍要保持警惕，追逃贯穿全局 |
| 鬼的基础追击速度 5，略低于玩家步速 6 | 试玩时同速追击过难，体力耗尽后难以摆脱 |
| 追踪结束后在鬼的当前位置搜索 | 用玩家当时的真实位置会在追踪结束时额外透露玩家位置 |
| 搜索后有 15 秒喘息期 | 平时偏向玩家的游荡容易造成刚甩掉就再次遭遇 |
| 逃出条件选火把 | 点燃后复用实时光照和阴影，让火把成为地标，也为后续的安全区设计打基础 |
| 读条时锁移动 | 玩家点火时必须原地停留，为 M5 的鬼怪追逐留下风险点 |
| 火把用 2D 立牌与生图素材 | 竖立面片沿用角色和墙面的美术方式，固定镜头只看到正面，便于统一画风 |
| 交互提示跟随火把头顶，使用环形进度 | 提示出现在玩家的视线焦点，圆环围绕按键展示按住进度 |
| 火把灯阴影用 Medium 档 | 512 分辨率让多盏火把和 High 档的眼睛光能同时放进 4096 图集 |
| 火盆用不受光材质，按视线在原色和记忆色之间渐变 | 朝南的面片受光时，亮度容易受玩家站位影响。视线外使用偏冷的暗色，让火盆和路一起留在记忆中；未探索处由贴花涂黑。 |
| 迷宫改为格子式（12 × 6 节点，通道统一 3 高 / 2 宽，1 格墙） | 旧版大房间、宽路口缺少压迫感，空房间多；格子式路口和转角相似，更容易迷路 |
| 缩小迷宫、死胡同最深 2 个节点、加两个大厅 | 第一版对 5 个火把来说太复杂，死路多而深，找火把时大部分时间在走回头路。点火把要原地读条，加入鬼怪后，玩家容易被堵在深死胡同里。 |
| 主角沿用 Shaft 的 Spine 角色 | 复用现有资源；俯视下只用侧面动画 |
| 生命值、鬼、机关、躲藏延后 | 先把迷宫、视野、逃出的基础流程跑通，再决定逃出条件走火把路线还是机关解谜路线 |
| 视角借鉴星露谷（3/4 俯视），但不做像素风 | 需要纵深感，美术风格另定 |
| 新建 `TopDownMovement`，不改 `PlatformerMovement` | 后者是平台跳跃逻辑（重力、单向平台、击落），和俯视移动没有共同点；两者共用 `ICharacterMotor` 接口，`SpineCharacterView` 只写一份 |
| 血量不拆分，以后直接复用通用的 `CharacterHealth`；Shaft 的平台移动改名为 `PlatformerMovement` | 两个玩法的差异体现在"挂了哪些组件"上，组件本身不分玩法；移动组件按移动方式命名，和 `TopDownMovement` 对称 |
| 输入组件各玩法通用（`PlayerInputController`），删掉了 `TopDownInputController` | 输入只是"按键 → 移动意图"，和玩法无关；两个玩法各写一份是重复实现 |
| 英雄 prefab 只有外观，每个玩法有自己的玩家 prefab（MazePlayer / ShaftPlayer）嵌套英雄 | 物理、碰撞框、移动属于玩法，不属于角色长相；换英雄只换嵌套子物体 |
| 玩家碰撞框改为横向胶囊，宽度约等于人物美术宽度（0.72） | 方框在墙角和格子接缝处容易卡住；胶囊两端是圆的，能顺着墙角滑过去 |
| 相机拆成 CameraRig（跟随）+ Main Camera（子节点） | 跟随和以后的震屏各改各的位置，不冲突 |
| 冲刺力竭后不要求松开按键 | 力竭期间本来就冲不了，恢复到门槛后继续按着即可冲刺，规则更简单 |
| 新增物理层 `Wall`，Walls 和墙块都使用该层 | 视线 Linecast 和寻路 SphereCast 命中墙块自带的 BoxCollider，使用同一份墙体几何 |
| （历史）2D 视野方案：Y 排序 + 墙图高出格子 + 2D 灯光阴影 + 逐格视线 + 迷雾 | M1–M2 期间先用 2D 做：Renderer2D 按 Y 排序、Rule Tile 墙、Shadow Caster 2D、逐格判断墙是否可见、地图记忆迷雾。反复调整后，遮挡、光照、视线、记忆各用一套近似，精度和节奏不一致，画面块感重、颜色杂乱，问题是结构性的 |
| 改为"3D 场景 + 2D 美术"（原型 Scene_02_3D 验证通过后迁移，M2.5） | 3D 里遮挡和视野都由引擎按真实空间计算，2D 版的排序补丁、墙图多出一截、逐格视线都不再需要；美术仍是 2D 贴图和 Spine |
| （历史，M2.5）保留原 XY 地面与 2D 物理 | 移动、输入、Tilemap 碰撞、MazePlayer 全部沿用；3D 只负责画面和光照 |
| （历史，M2.5）相机使用斜切投影 | 旋转相机会把地面压扁、墙变矮；斜切投影保持地面原比例，立着的面按比例朝上显示，就是星露谷式的画法 |
| 原型渲染器用 Forward 而不是 Forward+ | Forward+ 的光源分块剔除假定标准投影，斜切投影下点光源被剔除，画面全黑 |
| 高度统一拉伸约 3.3 倍，镜头按约 0.3 显示高度 | 点光源衰减太陡（近处过曝、远处太黑）；拉高光源能让光照均匀，同比例拉伸不改变遮挡，相机再压回原画面高度 |
| 色调映射用 Neutral（试过 ACES） | ACES 对比更强、暗部更沉，画面显得太黑；Neutral 保留配色和暗部 |
| 视线外不全黑：去过的地方显示冷色轮廓，没去过的全黑（Decal 探索记忆） | 全黑让玩家失去空间感；只靠环境光又会提前看到没去过的路线。探索记忆按像素投影，边缘柔和 |
| （历史，M3）相机 Size 6（画面高 12 格） | 原来 5.4 时内容显得大；但主因是迷宫太密，继续拉远会让人物和鬼怪看不清，只微调，主要靠 M3 重新设计关卡 |
| 删除 2D 视野方案：`LineOfSightFog`、`Maze_Renderer2D`、Rule Tile 墙、占位贴图、地面 Tilemap；去掉 `com.unity.2d.tilemap.extras` 包 | 已被 3D 灯光 + 探索记忆取代，只保留一套 |
| 流程照 Shaft 的写法另写一份（`MazeGame` / `MazeFlowPanels`），不抽公共基类 | 两边结构相似，但结束条件（死亡 / 逃出）、成绩（层数 / 用时，越高越好 / 越低越好）和界面内容都不同，抽象出来反而要处处分支 |
| 出口引导光不投影子 | 投影子的点光源每帧要多画 6 张阴影贴图；出口光只照近处，没去过的地方被探索记忆涂黑，不投影子也不会隔墙暴露位置 |
| 定通道规格：东西向 ≥ 3 格，南北窄道 2 格，接口宽度 ≥ 通道宽度（第一版迷宫里有 1 格宽的接口和 2 格宽的东西向窄道，看得到开口却过不去或几乎看不见，已全部改正） | 斜视相机下墙会往上挡住约 1.2 格，东西向通道必须更宽；接口过窄时胶囊碰撞框很难对准 |
| 进行中按 R 不重开，只在暂停和逃出成功时生效 | 游戏中容易误触，一按就丢掉整局进度 |
| 墙只铺在通道和房间外围一圈 | 实心墙内部永远看不到也走不进；只铺一圈，墙块从约 900 降到 366，渲染和阴影开销都小一半以上 |
| （历史）把斜切投影的设置移至每次渲染前 | 原来在 LateUpdate 设置，接入 Cinemachine 后执行顺序不确定，可能被它覆盖；改为渲染前设置，谁改相机位置都不受影响 |
| 全局排序轴（Graphics → Transparency Sort Axis）恢复默认 | 3D 遮挡靠深度，不再依赖按 Y 排序；恢复后 Shaft 回到原始设置 |
| M5.5 迁移到 Y 朝上与 3D 物理 | Unity 编辑器与引擎工具按 Y 朝上设计。挡光、挡视线和挡移动共用墙块。玩家与鬼锁定 Y 轴，玩法仍在平面上 |
| 走到未开的出口时每次都提示进度，不限一次 | 提示只在进入出口区域时触发，不会刷屏；每次都告诉玩家还差几个火把，否则第二次走到时像门没反应 |
| 射线高度从碰撞体读取，水平距离统一用 `Planar`，两种结局共用 `EndRound` | 同一个设定只存一份，改碰撞体时射线自动跟着变 |

---

## 7. 待定事项

| 事项 | 选项 | 什么时候定 |
|---|---|---|
| 躲藏机制 | — | M5a 验收后看追逐手感再定 |
| 地面能否刷花纹变化 | 现在是一整块面片；正式美术时决定是否改回用 Tile 刷地面 | M6 |
| 人物在暗处是否要有明暗 | 现在 Spine 不受光、始终清晰；需要的话引入 Spine 的 URP 受光材质 | M6 |

---

## 8. 注意事项与待办

- **新增投阴影的光源**：按 §4.3 计入图集预算，空间不足时降低阴影档位。
- **地面光源上限**：当前 Forward 路径每个渲染器最多 8 盏附加点光源（§4.3）。
- **Forward+**：标准正交投影下可改用 Forward+，解除 Forward 的每物体 8 盏光上限。
- **NavMesh**：鬼变多时评估用已安装的 `com.unity.ai.navigation` 提供更平滑的路线和互相避让。
- **鬼的后续表现**：发缝中单眼红光、被抓推镜。

- **改迷宫**：Tile Palette 选 `Maze_Palette`，Active Tilemap 选 **Walls**，刷 / 擦 Wall。墙块在编辑模式下也会生成；地面面片和探索记忆的范围要覆盖整张地图（地面面片按地图大小摆，探索记忆自动取 Walls 的范围）。
- **改火把数量**：同步修改开始面板和暂停面板目标文字里的数字。
- **Scene 视图**：看光照效果时打开 Scene 工具栏的光照开关，最终镜头构图在 Game 视图核对。
- **主角被墙遮挡**：延后做。主角站在东西向走廊最南一行时，南墙在画面上会盖住约 1.2 格，几乎只露出耳朵。计划用 URP Renderer Feature「Render Objects」给主角所在的层（新建 `Player` 层）在被遮挡处画半透明剪影（深度测试 Greater），不写代码；鬼怪不加剪影（被墙挡住看不到鬼是恐怖感来源）。
- **镜头边界**：延后做（只影响走到地图边缘时能看到外面，不影响玩法）。`com.unity.cinemachine` 3.1.5 已装好但还没使用；到时用 Cinemachine Camera + Position Composer + Cinemachine Confiner 3D，边界盒按地图范围摆，并删掉 `CameraFollow`。
- **改地图大小时**：Floor 面片的位置和大小要跟着改成新的地图范围，`M_Floor` 的 `_BaseMap` 和 `_MainTex` 平铺次数也要同步；探索记忆自动取 Walls 的范围。
- **性能待办（先用 Profiler 实测再决定）**：
  - 墙：每格 2 个渲染器、共 570 个，眼睛光源的阴影每帧要把它们画 6 遍。可用运行时合并网格或静态批处理。
  - 探索记忆：移动时最多约 2000 条射线，可按格预判或分帧。
  - 探索记忆用的 Decal 需要多一遍深度法线预渲染；若正式美术要给地面 / 墙做自定义材质，可改为在材质里直接读记忆贴图。
- **直接改 YAML 换组件类型时**（如 2D 碰撞体换成 3D），新组件要用新的 fileID，不能沿用旧组件的。场景里的 prefab 实例按 fileID 对应组件，同一个 ID 换了类型会报 "Prefab mismatch"。
- **Scene_02 的迷宫布局最早是脚本一次性生成的**，生成脚本没有保留；以后就以场景里的 Tilemap 为准。

---

## 9. 规划（未实现）

本章是已经确定方向、还没实现的方案。实现时由 Claude 写成任务单；实现后，内容移到对应章节，并从这里删除。

### 9.2 迷宫关卡设计

#### 好玩的迷宫靠什么

| 原则 | 做法 | 检查标准 |
|---|---|---|
| **整体可辨，局部迷惑** | 地图分 3～4 个区域，每个区域有一个独特地标（大厅、形状特别的房间、装饰、火把）；区域内部的通道和路口刻意做得相似 | 在任何位置走 2～3 个路口内，能看到一个认得出的东西 |
| **岔路要有意义** | 以 T 型路口为主（二选一），十字路口少用（三选一太难记，也让方向变得无所谓）；两个路口之间隔 2～4 个通道节点 | 路口占通道节点的 25%～35%；十字路口 ≤ 3 个 |
| **死胡同分轻重** | ① 一眼见底的直死胡同：站在路口用眼睛光（14 格）就能看到尽头，玩家不必走进去，可以多放；② 拐弯的死胡同：看不到底，走进去才知道，必须有回报（火把、装饰线索），否则只是浪费时间 | 深度 ≤ 2 个节点；拐弯的死胡同 ≤ 2 个且都有回报；主路的拐角正前方不放死胡同入口（避免顺着走就走进去） |
| **环路留给追逐** | 每个区域至少一个环路，让玩家能绕圈甩鬼；环路上每隔几格就拐弯，能切断视线 | 环路一圈 8～14 个节点；环路上的直线段 ≤ 8 格 |
| **直线不能太长** | 鬼的视距是 10，直线通道太长时，玩家跑得再快也甩不掉视线 | 任何直线通道 ≤ 10～12 格，超过就加错位或柱子 |
| **节奏：由近到远，最后一段逃亡** | 第 1 个火把离出生点近（鬼还没出现，是教学阶段）；其余火把分散在不同区域，彼此路径距离相近；最后点燃的那个大概率离出口较远，形成"带着加速的鬼跑向出口"的高潮 | 出生点到第 1 个火把 ≤ 15 格；任意两个火把之间的路径距离差不超过 1.5 倍 |
| **用光引路** | 点燃的火把和出口的冷青光是远处可见的信标，帮玩家定位 | 出口光在出口附近的路口能被看到 |
| **重复感是工具** | 相似的 T 路口、镜像的局部结构制造迷失感；但关键分岔附近要有可辨识的细节，避免玩家觉得"全靠运气" | — |

#### 当前迷宫的情况

用节点结构分析了现在的迷宫（§4.4 的地图）：

| 指标 | 现状 | 评价 |
|---|---|---|
| 节点 | 72 个：43 个通道节点、19 个 T 路口、3 个十字路口、7 个死胡同 | 路口占比约 31%，合适 |
| 死胡同 | 7 个，最深 2 节点 | 数量合适；但只有 1 个尽头放了火把（火把 1），其余 6 个没有回报 |
| 最长直线 | 横向 20 格（y = 1～3 的底部走廊东段），纵向 23 格（x = 8 一列，穿过大厅 A） | 超过鬼的视距 10，在这些地方很难甩掉鬼 |
| 地标 | 2 个大厅、5 个火把、出口房 | 偏少，中部和东部的通道看起来都一样，容易"不知道自己在哪" |

#### 下一版的改进方向

1. **截断长直线**：底部走廊和 x = 8 一列用错位或柱子切开，最长直线压到 10 格左右。
2. **增加 2～3 个特别的房间**作为区域地标：例如带 4 根柱子的柱厅（也是绕柱甩鬼的好地方）、十字形小室、一段短而窄的通道。形状不同，不靠美术就能认出来。
3. **给死胡同加回报**：没有回报、又看不到底的死胡同，改成一眼见底的直死胡同，或者打通成环路。
4. **装饰作为地标**：等正式美术的装饰（骨堆、破棺、石像）到位后，每个区域放一个特别的，见 `Art.md` §4.3。
5. **过程**：先在 ASCII 草图上改，按上面的检查标准逐条核对，再刷进 Tilemap；试玩时记录被抓的位置，被抓集中的地方说明那里太难甩掉。
