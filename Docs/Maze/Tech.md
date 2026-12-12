# 迷宫逃脱 · 技术实现

> 场景：`Assets/Scenes/Scene_02.unity`　引擎：Unity 6000.3（URP、3D 物理、Tilemap、Input System）　平台：PC，基准分辨率 1920 × 1080

---

## 1. 空间约定（新增立体物体必须遵守）

| 约定 | 内容 |
|---|---|
| 地面 | 世界 Y = 0，平面位置用 X、Z。北是 +Z，东是 +X，1 格 = 1 单位。格子 (x, y) 的世界原点是 (x, 0, y) |
| 高度与物理 | +Y 朝上。角色、触发区与火盆实心碰撞体的中心在 Y = 0.5，墙碰撞体覆盖 Y = 0～4。角色刚体锁 Y 位置与全部旋转，平面距离只比较 X、Z。鬼的视线和路径扫掠高度取角色碰撞体中心，代码里不写高度常数 |
| 高度换算 | 正交相机俯角 73.301°，cot 73.301° ≈ 0.3。**世界高度 = 画面上想要的高度 ÷ 0.3**。例如墙在画面上高 1.2 格，世界高 4；人物按画面高度换算，例如高度方向缩放 3.33 |
| 立着的 2D 物体 | Spine、Quad 保持单位旋转，正面朝南（−Z），高度沿 +Y。用不受光材质并关闭投影。URP Unlit 道具接收探索记忆 Decal，需要区分视线内和记忆中的道具挂 SightTint |

为什么要"拉高"：点光源的地面亮度约正比于"光源高度 ÷ 距离³"。光源离地 1 时，脚下和 6 格外差约 200 倍；把所有高度同比例放大约 3.3 倍（光源离地 3.3、仍是墙高的 0.83），差距降到约 5 倍。同比例拉伸不改变任何遮挡关系，相机俯角以约 0.3 的比例显示这些高度。

---

## 2. 脚本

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
| `ExplorationMap` | Effects | 记录去过的地方，用 Decal 涂黑未探索区域，并提供 `IsInSight` 视线判定（§6.4） |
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

---

## 3. 渲染设置

| 项 | 做法 |
|---|---|
| 渲染器 | `Assets/Settings/Maze_Renderer.asset`：`PC_Renderer` 的复制，渲染路径 **Forward**，开启 Decal 渲染功能（DBuffer，只影响 Albedo）。在 `PC_RPAsset` / `Mobile_RPAsset` 的 Renderer List 里排第 2 个（索引 1），只有 Scene_02 的相机使用。迁移前斜切投影会让 Forward+ 剔错点光源，迁移后已是标准投影，可以改用 Forward+（见 §7） |
| 每物体光源上限 | `PC_RPAsset` 和 `Mobile_RPAsset` 的 Forward 附加光源上限均为 8。地面是一整块面片，照到地面的点光源都计入同一渲染器的预算。现在最多 7 盏（眼睛光、出口灯、5 盏火把灯） |
| 阴影图集 | `PC_RPAsset` 开启附加光源阴影和软阴影，图集 4096 × 4096，按 1024² 计有 16 份。眼睛光用 High（1024），占 6 份；每盏火把用 Medium（512），占 1.5 份。眼睛光与 6 盏火把同时投影占 15 份 |
| 后期 | 场景的全局 `PostProcessVolume` 使用 `Assets/Settings/Maze_VolumeProfile.asset`。Tonemapping 为 Neutral，静态 Vignette 强度 0.2、黑色、平滑度 0.4。Color Adjustments 覆盖曝光（0）、饱和度（0）与滤镜（白），主相机开启后期处理 |
| 环境光 | Scene_02 的 Lighting → Environment：Flat，偏冷的暗蓝 (0.2, 0.23, 0.32)（按场景保存，不影响其他场景） |

---

## 4. 资源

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

---

## 5. 场景层级与 prefab

| 节点 | 内容 |
|---|---|
| CameraRig | 初始位置 (4.5, 0, 4.5)，单位旋转。`CameraFollow` 跟随 Player 的 XZ 坐标，平滑 0.15 秒。场景的 `AudioListener` 位于此处 |
| CameraRig/Main Camera | 倾斜正交 Size 5.747，本地位置 (0, 19.157, −5.747)，绕 X 轴转 73.301°。Renderer 索引 1（Maze_Renderer），开启后期处理。挂 `CameraShake`，由 `MazeDread` 调用 |
| Floor | 地面面片，位置 (18.5, 0, 12.5)，绕 X 轴转 +90°，缩放 (37, 25, 1) |
| Maze | Grid 使用 XZY，Walls 实例化墙块。`GridPathfinder` 从 Walls 读取格子 |
| Player | `Prefabs/Maze/MazePlayer.prefab` 的实例，出生点 (2, 0, 2.5) |
| Exit | `Prefabs/Maze/MazeExit.prefab` 的实例，位置 (33.5, 0, 23.25)，出口房北墙前 |
| Torches | 下面是 `Torch1`～`Torch5` 五个实例，位置见 `Level.md` §2，世界坐标为 (x, 0, y)。各自的 `SightTint.map` 指向 ExplorationFog 的 `ExplorationMap` |
| GhostSpawns | Spawn1 (35, 0, 2.5)、Spawn2 (2, 0, 22.5)、Spawn3 (35, 0, 10.5)、Spawn4 (26, 0, 22.5) |
| Ghost | 默认未激活的 `MazeGhost` 实例，编辑位置 (35, 0, 2.5)，引用玩家移动组件、`MazeGame`、`GridPathfinder` 和 `ExplorationMap` |
| MazeGame | 引用 Player、Exit、5 个火把、Ghost 和 4 个出生点 |
| MazeDread | 挂 `MazeDread` 和两个 2D AudioSource（心跳与出场 / 被抓提示音），引用 Ghost、Player、EyeLight、PostProcessVolume、Main Camera 及其震屏组件 |
| Ambience | 2D AudioSource，`Ambience.wav` 自动循环播放，音量 1 |
| EventSystem | EventSystem + InputSystemUIInputModule，让 UI 按钮能被点击 |
| PostProcessVolume | 全局 Volume（Maze_VolumeProfile） |
| ExplorationFog | `ExplorationMap` + Decal Projector（§6.4），编辑位置 (24, 10, 16)，绕 X 轴转 +90° |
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

---

## 6. 关键机制实现

### 6.1 俯视移动与冲刺（TopDownMovement）

- `FixedUpdate` 里设置 `Rigidbody.linearVelocity = (输入.x, 0, 输入.y) × 速度 × SpeedScale`，输入长度截到 1，所以斜向不会更快。
- 冲刺条件：按着冲刺键、正在移动、`CharacterStamina.TryDrain` 返回 true（力竭时返回 false）。三个条件都满足才乘以倍率。
- 朝向：只有横向输入不为 0 时才更新 `FacingX`；纯上下移动保持上一次的左右朝向（Pirate 只有侧面动画）。

### 6.2 倾斜正交相机与遮挡

- 相机使用标准正交投影，绕 X 轴俯视 73.301°。cot 73.301° ≈ 0.3，决定竖直高度与地面纵深的画面换算。Size = 6 × sin 73.301° ≈ 5.747，补偿俯角造成的地面纵向缩短。
- 深度缓冲按真实 3D 位置决定前后遮挡。角色在墙的北侧会被墙挡住，在南侧时站在墙前面。

### 6.3 视野（眼睛光源 + 实时阴影）

- 地面和墙用眼睛光与实时阴影呈现视野，阴影由引擎从光源位置往 6 个方向渲染。火盆用 §6.4 的视线判定更新颜色。
- 光源低于墙顶，所以墙顶照不到；墙背对光源的面（法线朝外）不受光；被墙挡住的地面在阴影里。
- 墙块 Body 投影子、Front 面片不投（避免重复）；地面接收阴影。
- 探索过的地方保留冷色环境光轮廓，已点燃的火把还能照亮周围。探索记忆仍按眼睛光源的视线记录（§6.4）。
- 色调映射（Neutral）把近处超亮的部分柔和压下来，所以光强可以调高，让远处够亮。

### 6.4 探索记忆（ExplorationMap + Decal）

- **记录**：一张覆盖地图的贴图（范围取自 Walls Tilemap，每格 2 × 2 像素，双线性放大），alpha 1 = 没去过。视点（EyeLight 的位置）到地面像素之间没被 Wall 层挡住、且在 EyeLight 的 Range 内，这个像素就算去过；同时揭开一格内的墙像素，走廊两侧的墙顶留在记忆里。只检测还没去过的像素；视点移动超过 0.25 格才重新检测。
- **显示**：URP Decal Projector 沿 −Y 投影，按世界 XZ 取样，把未探索区域的地面、墙和 URP Unlit 火盆涂黑。投影框运行时按地图世界范围摆好，沿 Y 覆盖 −0.5～20.5。主角的 Spine 着色器不接收贴花。
- **复用**：`Reveal` 与 `SightTint` 通过 `ExplorationMap.IsInSight` 共用 `LineOfSight.Check`；鬼看玩家也用 `LineOfSight.Check`。火把和鬼用各自根节点的世界位置查玩家视线，已点燃的火盆持续使用原色。

### 6.5 流程（MazeGame）

- 开局 `PlayerInputController` 关闭（角色不能动）；按开始键后打开并开始计时（只在进行中累计 `Time.deltaTime`）。
- 暂停时令 `Time.timeScale = 0`、`AudioListener.pause = true` 并关闭输入，继续时恢复。重开键在 `Paused`、`Won`、`Lost` 响应。重开时恢复时间和声音后按 build index 重载 Scene_02，销毁 `MazeGame` 时也恢复时间和声音。
- 进入已开启的出口时比较并保存最快用时，再调用 `EndRound(State.Won)`。被鬼抓到时以 `EndRound(State.Caught)` 开始 0.5 秒倒计时，到时切入 `Lost`。`MazeDread` 从只读属性 `CaughtDuration` 获取曝光过渡时长。
- `EndRound` 关闭玩家输入和鬼的决策 / 移动组件，后续帧停止计时，感知只在 `Playing` 更新。玩家输入在关闭时清零，刚体速度在下一物理步归零。
- `MazeFlowPanels` 到 `Lost` 才显示失败面板。`Caught` 期间隐藏目标栏、操作条、交互徽章和提示条。`Ready` 时用不受时间缩放影响的正弦波控制开始提示的透明度。

### 6.6 火把与出口

- `MazeTorchLighter` 记录进入和离开的火把 Trigger。按住交互键时，按 `Time.deltaTime / LightDuration` 累加进度，同时通过 `MoveLocked` 将移动和冲刺输入清零。松开键、离开范围或暂停时清零。
- 进度满后调用 `MazeTorch.Ignite()`，开启火焰和暖光，并只发出一次 `Lit`。
- `MazeGame` 根据 `Lit` 更新火把计数并发出 `TorchesChanged`。全部点燃时调用 `MazeExit.Open()`。测试场景未配置火把时，出口开局即开。
- `MazeExit` 根据门的状态发出 `Reached` 或 `LockedReached`。`MazeGame` 只在进行中转发 `ExitLocked`。
- 镜头更新后，`MazeTorchHUD` 将交互目标的 `PromptAnchor` 用主相机换算到 Overlay 画布坐标，并用读条进度设置 `RingFill.fillAmount`。
- `MazeGuide` 监听 `MazeGhostBrain.Spawned`、`MazeGame.TorchesChanged` 和 `MazeGame.ExitLocked`，更新目标、触发开局操作条淡出或替换提示。离开 `Playing` 时清除提示和淡出状态。

### 6.7 鬼怪 AI

- 首个火把点燃时，`MazeGame` 激活鬼并调用 `MazeGhostBrain.Spawn`，随后广播 `TorchLit`。`Spawn` 用 BFS 从玩家位置计算格距，选最远的可达出生点。
- `MazeGhostSenses` 读取玩家位置、实际冲刺状态和 `TorchLit` 事件，提供视线、追踪计时和最近声音位置。看玩家时，连线两端取双方碰撞体中心的高度，水平位置取各自的 Transform。听觉用 XZ 距离。`MazeGhostBrain` 按 `Gameplay.md` §2.6 切换状态和目的地。追击及追踪的 `SpeedScale` 为 1，游荡及搜索为 0.5，再乘火把进度倍率。鬼只提交移动方向和速度倍率。
- `GridPathfinder` 直接读取 Tilemap，四方向 A* 生成格心路径。格心在 Y = 0。SphereCast 在鬼碰撞体中心的高度拉直，用胶囊 X、Z 半轴中较大的一个减去 0.1 格作为半径，减少起点贴墙导致的误判。BFS 提供出生点、游荡和搜索的路径距离。
- 追击和追踪每 0.3 秒重算，距路点小于 0.15 格算到达；尝试移动时若连续 1 秒位移不足 0.1 格，则重算路线。选中鬼可在 Scene 视图查看路径和当前状态的颜色。

### 6.8 声音与压力

- `MazeGhostBrain.Spawned` 在鬼就位后触发长鸣。`StateChanged` 只在状态值改变时触发，`MazeGhostView` 据此混合抽泣音量和音调。抽泣是线性衰减的 3D 音源，环境底噪、心跳、出场长鸣和被抓闷响是 2D 音源。
- `MazeDread` 单独控制相机正交尺寸、眼睛光亮度和 Color Adjustments。基础尺寸和亮度在 `Awake` 读取，Color Adjustments 通过 `volume.profile` 的实例修改。
- 按 `heartbeat.time` 和成品双拍起点 0.042、0.318 秒计算至最近一拍的时间（含循环边界）。镜头脉冲乘以心跳音量，并按 `exp(−t / pulseDecay)` 恢复。音调改变时，镜头跟随同一播放位置。
- `MazeDread` 在 `Playing` 更新威胁度，`Paused` 保持，`Won` 恢复基础色彩、光亮度与尺寸。进入 `Caught` 时停止心跳、恢复亮度和尺寸、闪红并开始降低曝光，`Lost` 保持末帧。
- `MazeGhostView` 单独更新 Body 的本地变换。基础位上移 0.6，按 2.2 秒周期浮动 ±0.5，按 1.3 倍周期绕 Z 摇摆 ±3°。追击或追踪时隔 2～4 秒水平抖动 ±0.15、持续 0.08 秒，首帧隐藏 Body。动作使用游戏时间，随机源独立于 AI。
- `GhostSway` 片元采样按高度作水平波动（幅度 0.02 UV、波数 3、速度 1.5），下缘 15% 渐隐。立牌沿底部摆动时，位置固定的影子按浮动缩小到 0.85 倍。Body 和 Shadow 共用 `SightTint` 的 `_BaseColor`。

### 6.9 操作与目标说明

- 开始说明卡和暂停面板展示点燃 5 个火把、点齐后开出口、火光和奔跑声会引来她三条目标，以及移动、冲刺、按住交互键点火、暂停的键位。说明卡另有“按任意键开始”和最快纪录。
- `MazeGuide.Awake` 从 `PlayerInputController` 的 `MoveAction`、`SprintAction`、`InteractAction` 和 `MazeGame` 的 `PauseAction`、`RestartAction` 读取键名，一次性替换 `keyTexts` 中的 `{move}`、`{sprint}`、`{interact}`、`{pause}`、`{restart}`。开始和暂停面板的键位、开局操作条、火把徽章及各流程按钮共用这一套绑定。
- `InputActionDisplay.Keyboard` 跳过手柄等非键盘绑定，使用 `GetBindingDisplayString` 获取显示名。复合绑定中各部分都是单字符时连写，四向单键按上、左、下、右得到 WASD，其余多字符组合以 `/` 分隔。
- 布局、字体、颜色和文案在 `MazeHUD.prefab` 中设置。界面沿用 Unity 内置字体，正式中文字体方案见 `Art.md` §4.3。

---

## 7. 注意事项与技术待办

- **新增投阴影的光源**：按 §3 计入图集预算，空间不足时降低阴影档位。
- **地面光源上限**：当前 Forward 路径每个渲染器最多 8 盏附加点光源（§3）。
- **Forward+**：标准正交投影下可改用 Forward+，解除 Forward 的每物体 8 盏光上限。
- **NavMesh**：鬼变多时评估用已安装的 `com.unity.ai.navigation` 提供更平滑的路线和互相避让。
- **Scene 视图**：看光照效果时打开 Scene 工具栏的光照开关，最终镜头构图在 Game 视图核对。
- **主角被墙遮挡**：延后做。主角站在东西向走廊最南一行时，南墙在画面上会盖住约 1.2 格，几乎只露出耳朵。计划用 URP Renderer Feature「Render Objects」给主角所在的层（新建 `Player` 层）在被遮挡处画半透明剪影（深度测试 Greater），不写代码；鬼怪不加剪影（被墙挡住看不到鬼是恐怖感来源）。
- **镜头边界**：延后做（只影响走到地图边缘时能看到外面，不影响玩法）。`com.unity.cinemachine` 3.1.5 已装好但还没使用；到时用 Cinemachine Camera + Position Composer + Cinemachine Confiner 3D，边界盒按地图范围摆，并删掉 `CameraFollow`。
- **性能待办（先用 Profiler 实测再决定）**：
  - 墙：每格 2 个渲染器、共 570 个，眼睛光源的阴影每帧要把它们画 6 遍。可用运行时合并网格或静态批处理。
  - 探索记忆：移动时最多约 2000 条射线，可按格预判或分帧。
  - 探索记忆用的 Decal 需要多一遍深度法线预渲染；若正式美术要给地面 / 墙做自定义材质，可改为在材质里直接读记忆贴图。
- **直接改 YAML 换组件类型时**（如 2D 碰撞体换成 3D），新组件要用新的 fileID，不能沿用旧组件的。场景里的 prefab 实例按 fileID 对应组件，同一个 ID 换了类型会报 "Prefab mismatch"。
