# 是男人就下100层 · 玩法与技术

> 场景：`Assets/Scenes/Scene_01.unity`　引擎：Unity 6000.3（2D 物理、Input System、UGUI）　平台：PC，基准分辨率 1920 × 1080
> 本文档随代码同步维护：玩法或代码有改动时，在同一轮更新对应章节。

---

## 1. 概述

**一句话**：角色站在不断上升的平台上，左右移动选择落脚点，躲开顶部尖刺和危险平台，活得越久下得越深。

**核心循环**：看清下方平台 → 左右移动落到合适的平台 → 平台托着角色上升 → 在被顶到尖刺前换到更低的平台 → 层数增加、难度提升。

**里程碑**

| 阶段 | 内容 | 状态 |
|---|---|---|
| M1 | 核心玩法：移动、平台上升与生成、死亡 | 完成 |
| M2 | 平台类型（普通 / 尖刺 / 传送带 / 弹簧 / 易碎）、心形血量与回血 | 完成 |
| M3 | 层数计数、难度阶段表 | 完成 |
| M4 | 流程：开始 / 暂停 / 结算、最高纪录 | 完成 |
| M5 | 手感（震屏、易碎抖动）、占位音效、数值调优、换皮 | 进行中（美术已换皮，音效仍为占位，数值待调优） |

---

## 2. 玩法规则

### 2.1 操作

| 操作 | 默认按键 | 在哪里改 |
|---|---|---|
| 左右移动 | A / D、← / →（Move 是通用的 2D 输入，本玩法只用横向；W / S、冲刺键按了无效） | `ShaftPlayer` prefab → `PlayerInputController` 的 Move |
| 开始游戏 | 任意键 | ShaftGame 上的 Start |
| 暂停 / 继续 | Esc | ShaftGame 上的 Pause |
| 重开 | R | ShaftGame 上的 Restart |

暂停面板、结算面板上的按钮也可以用鼠标点。没有跳跃，只能左右移动。

### 2.2 平台类型

所有平台尺寸 2.4 × 0.3（由碰撞框决定），单向：可以从下往上穿过，从上方落下会站住。

| 平台 | Prefab | 效果 | 关键数值 | 计入回血 |
|---|---|---|---|---|
| 普通 | Platform_Normal | 无 | — | 是 |
| 尖刺 | Platform_Spike | 顶部有尖刺，碰到扣半颗心 | 伤害 1 | 否 |
| 左 / 右传送带 | Platform_ConveyorLeft / Right | 站在上面被持续带着横移 | 速度 −2 / +2 | 是 |
| 弹簧 | Platform_Spring | 落上去把角色弹起 | 弹起速度 10（约 1.7 单位高） | 是 |
| 易碎 | Platform_Fragile | 落上去抖动 0.4 秒后碎掉 | 延迟 0.4，抖动幅度 0.05 | 是 |

### 2.3 血量与回血

- 血量单位是"半颗心"：最大 6 = 3 颗心。受伤扣 1（半颗心）。
- 受伤后无敌 1 秒，期间角色闪烁、不再扣血。
- **回血**：每踩 3 块**不同的**安全平台回半颗心。同一块平台反复落地（如在弹簧上连弹）只计一次；**受伤后计数清零**。
- 安全平台 = 挂了 `PlatformHeal` 的平台（尖刺平台没挂）。

### 2.4 尖刺与击落

- **天花板尖刺**：碰到扣半颗心，并把角色**击落**：角色穿过**刚站过的那一块平台**往下掉，下面的平台照常接住。站着被顶上去、在弹簧上弹上去，两种情况都一样处理。
- **天花板是实体**：角色不会被平台挤出屏幕。
- **平台尖刺**：只扣血，不击落。
- **底部掉出区**：掉出屏幕底部直接死亡。

### 2.5 层数

- 平台每**升过顶部回收线 3 块**，算下了一层。不是生成数，也不是踩过的数。
- 因为平台匀速上升，层数本质上反映存活时间，和原版"活得越久层数越高"一致。
- 层数从 1 开始；角色死亡后不再计层。

### 2.6 难度阶段

层数到达某阶段的起始层，平台上升速度、间距、各平台出现权重切换为该阶段的数值。难度主要来自**速度**和**异常平台占比**。

| 起始层 | 速度 | 间距 | 普通 : 尖刺 : 左传送 : 右传送 : 弹簧 : 易碎 |
|---|---|---|---|
| 1 | 1.5 | 1.6–2.2 | 8 : 1 : 1 : 1 : 1 : 0 |
| 10 | 1.8 | 1.7–2.4 | 7 : 2 : 1 : 1 : 1 : 1 |
| 20 | 2.1 | 1.8–2.5 | 6 : 2 : 1 : 1 : 1 : 2 |
| 35 | 2.5 | 1.9–2.6 | 5 : 3 : 1 : 1 : 1 : 2 |
| 50 | 2.9 | 2.0–2.7 | 4 : 3 : 2 : 2 : 1 : 3 |
| 70 | 3.3 | 2.1–2.8 | 3 : 4 : 2 : 2 : 1 : 3 |
| 90 | 3.6 | 2.2–2.9 | 3 : 4 : 2 : 2 : 2 : 4 |

**速度上限的依据**：两墙内侧宽 8，角色速度 5，横穿需 1.6 秒；可视高度约 10，速度 3.6 时平台从底到顶约 2.8 秒，扣除反应时间仍够横穿一次。再快就超出人类可靠反应。熟练玩家到 100 层约 5 分钟。数值待试玩调优。

### 2.7 流程

```
等待开始 ──任意键──▶ 进行中 ──Esc──▶ 暂停
                       ▲  │            │
                       │  └───◀──Esc───┘
                       │
                 角色死亡 ──▶ 结束 ──R / 按钮──▶ 重载场景
```

- **等待开始**：平台不动、角色不能操作，显示"按任意键开始"和最高纪录（无纪录时不显示）。
- **暂停**：时间冻结（`Time.timeScale = 0`），显示暂停面板。进行中和暂停时按 R 也能直接重开。
- **结束**：显示本局层数、最高纪录；打破纪录时显示"新纪录！"。
- **最高纪录**：存在本机 PlayerPrefs（键 `Shaft.BestFloor`），关掉游戏再开仍在。

---

## 3. 设计原则

1. **所见即所得**：场景和 prefab 里摆的样子就是规则。墙、天花板、尖刺、掉出区、平台的大小与位置都由物体本身的 Transform 和碰撞框决定；生成范围由两面墙和两条标记线（SpawnLine / RecycleLine）决定。代码不存这些尺寸。
2. **优先用引擎能力**：重力用 Rigidbody2D，单向平台用 PlatformEffector2D，伤害判定用 Trigger 回调，平台层整体上升用运动学刚体，碰撞屏蔽用 `Physics2D.IgnoreCollision`。
3. **配置资产只放纯数值**：ShaftConfig 只有"每几块算一层"和难度阶段表，都是场景里摆不出来的节奏参数。
4. **职责单一**：规则层（伤害、移动、流程）不碰表现；表现层（动画、UI、音效、震屏）只订阅事件读取状态。

---

## 4. 技术结构

### 4.1 脚本目录

```
Assets/Scripts/
├ Characters/   通用角色（不依赖任何玩法）
│   ICharacterMotor     移动组件的统一接口（输入下达意图、表现层读状态）
│   PlatformerMovement  横版平台跳跃移动：水平移动、最大下落速度、弹起、被击落穿过平台；记录最近站过的平台
│   CharacterHealth     血量点数、无敌、事件 Changed / Damaged / Healed / Died（本玩法把 2 点显示为一颗心）
│   SpineCharacterView  Spine 动画：跑动、朝向、死亡、受伤闪烁（读 ICharacterMotor）
├ Input/
│   PlayerInputController  各玩法通用：读取 Move（2D）/ Sprint 交给同节点的 ICharacterMotor
├ Effects/
│   CameraShake         挂在摄像机上，目标角色受伤时震屏
├ UI/           通用 UI
│   HeartBar            心形血条（读 CharacterHealth）
└ Shaft/        本玩法专属
    ShaftGame           流程状态机、层数、难度切换、最高纪录
    ShaftConfig         配置资产：每几块算一层、难度阶段表
    ShaftLandingHeal    角色身上的回血计数
    ShaftAudio          角色与流程音效
    RisingPlatforms     平台层上升、生成、对象池回收；对外提供当前上升速度
    ScrollingLoop       墙与背景的循环滚动（跟随平台速度 × 倍率）
    DecorField          墙外装饰（水晶）的随机生成、上升、回收
    DamageZone          伤害区（扣血 / 秒杀 / 击落）。迷宫做伤血机关时会提成通用组件，击落拆出去
    Platforms/
      PlatformEffect    落地效果基类（从上方落地时触发）
      PlatformHeal      安全平台标记，计入回血
      PlatformBounce    弹簧
      PlatformCrumble   易碎（抖动后碎掉）
      PlatformConveyor  传送带
    UI/
      ShaftFloorLabel   层数文字
      ShaftFlowPanels   开始提示 / 暂停面板 / 结算面板
    Editor/
      ShaftConfigInspector  ShaftConfig 的自定义 Inspector（仅编辑器）
```

**命名规则**：通用脚本不带玩法前缀；玩法专属脚本放在 `Scripts/Shaft/`，其中名字看起来像通用组件的，类名以 `Shaft` 开头（如 `ShaftLandingHeal`）。
```

### 4.2 事件与调用关系

```mermaid
flowchart LR
  DZ[DamageZone] -- Damage / Kill --> CH[CharacterHealth]
  DZ -- DropThroughPlatform --> CM[PlatformerMovement]
  PE[Platform* 效果] -- Launch / AddCarry --> CM
  PH[PlatformHeal] -- CountLanding --> LH[ShaftLandingHeal] -- Heal --> CH
  CH -- Damaged --> LH
  CH -- Changed --> HB[HeartBar]
  CH -- Damaged --> CS[CameraShake]
  CH -- Died --> SG[ShaftGame]
  CH -- 事件 --> SA[ShaftAudio]
  CH -- Died --> SV[SpineCharacterView]
  RP[RisingPlatforms] -- PlatformPassed --> SG
  SG -- Stage / Rising --> RP
  RP -- CurrentSpeed --> SL[ScrollingLoop 墙 / 背景]
  RP -- CurrentSpeed --> DF[DecorField 墙外装饰]
  SG -- FloorChanged --> FL[ShaftFloorLabel]
  SG -- StateChanged --> GP[ShaftFlowPanels]
  SG -- StateChanged --> SA
  GP -- 按钮 Resume / Restart --> SG
```

### 4.3 场景层级（Scene_01）

| 物体 | 组成 | 作用 |
|---|---|---|
| Main Camera | 正交摄像机（Size 5.4，背景色为墙外岩洞的暗紫）+ CameraShake | 固定不动（只有震屏偏移）；宽屏超出墙图范围的边缘显示背景色，与岩洞融为一体 |
| Arena/LeftWall、RightWall | 实体碰撞框（x = ±14，20 × 12），固定不动 | 两侧墙，内侧边缘 x = ±4 |
| Arena/LeftWall/Visual、RightWall/Visual | 平铺贴图 + ScrollingLoop（倍率 1） | 墙面贴图，与平台同速循环滚动；左右用不同的图（Wall / Wall_Right），右墙水平翻转 |
| Arena/ShaftBackground | 平铺贴图（8 宽，排序 −20）+ ScrollingLoop（倍率 0.35） | 竖井背景，慢速滚动产生纵深感 |
| Arena/LeftDecor、RightDecor | DecorField + 子物体 Template（隐藏的外观样板，排序 11）、RangeLeft / RangeRight（横向范围标记：左 −9.2 ~ −7.4，右 7.6 ~ 9.2，避开木支架） | 墙外可见区域里随机出现的水晶装饰，与墙同速上升 |
| Arena/Dust | 半透明浮尘平铺贴图（26 × 22，透明度 0.18，排序 20）+ ScrollingLoop（倍率 1.4） | 前景浮尘，比墙快，显得离镜头更近，增加层次 |
| Arena/CeilingSpikes | 尖刺贴图（平铺 8.8 宽，排序 9，两端藏在墙后）+ Trigger 碰撞框 8 × 0.5 + DamageZone（击落） | 天花板尖刺伤害区 |
| Arena/CeilingSpikes/Ceiling | 实体碰撞框 8 × 2（向上延伸到屏幕外） | 天花板墙，防止被挤出屏幕 |
| Arena/BottomKillZone | Trigger 碰撞框 + DamageZone（秒杀） | 掉出底部即死 |
| Arena/SpawnLine、RecycleLine | 空物体（y = −7.5 / 7） | 生成线、回收线 |
| Platforms | 运动学 Rigidbody2D + RisingPlatforms | 平台层，所有平台挂在其下 |
| Platforms/StartPlatform | 基础 Platform 实例 | 开局站立的平台 |
| ShaftGame | ShaftGame | 流程 |
| Player | `Prefabs/Shaft/ShaftPlayer.prefab` 的实例，场景里只覆盖了名字和位置 | 玩家角色，结构见下表 |
| HUD | `Prefabs/Shaft/ShaftHUD.prefab` 的实例 | 血条、层数、流程面板 |
| EventSystem | EventSystem + InputSystemUIInputModule | 让 UI 按钮能被点击 |
| Audio | AudioSource + ShaftAudio | 角色与流程音效 |

**ShaftPlayer prefab**（`Assets/Prefabs/Shaft/ShaftPlayer.prefab`）：本玩法的玩家，外观是嵌套进来的通用英雄 prefab。

| 节点 | 内容 |
|---|---|
| ShaftPlayer（根） | Rigidbody2D（Gravity Scale 3，锁旋转）、BoxCollider2D（0.6 × 1.1，NoFriction）、PlatformerMovement（速度 5）、PlayerInputController、CharacterHealth、ShaftLandingHeal |
| Pirate | 嵌套的 `Prefabs/Characters/Heroes/Pirate.prefab`（只有外观）；Render 的 Sorting Group 覆盖为 15：渲染在墙（10）、墙外装饰和天花板尖刺（11）之上，浮尘（20）之下，贴墙时不会被墙挡住 |
| Glow | 暖色光晕贴图（排序 −2），突出主角，跟随移动 |

换英雄：把 Pirate 子物体换成别的英雄 prefab，再把 Render 的 Sorting Group 设为 15。

### 4.4 平台 prefab 结构

```
Platform（基础）
├ 根节点：BoxCollider2D（Used By Effector）+ PlatformEffector2D（单向）
└ Visual：SpriteRenderer（贴图，Simple 模式；顶边对齐碰撞框顶边）
```

- 6 种平台都是基础 Platform 的**变体**，只覆盖贴图和 Visual 的高度位置、追加效果组件或子物体。改基础 prefab 的碰撞、单向设置、贴图，全部变体同时生效。
- 贴图放在 Visual 子节点：易碎平台抖动只抖 Visual，不动碰撞；换皮时贴图和碰撞框也能分别调。
- 变体通过覆盖值换成各自的贴图并调整 Visual 的高度位置；左传送带把贴图水平翻转。传送带的箭头画在贴图里。
- 尖刺平台的 Spikes 是变体追加的子物体（整排尖刺贴图，不平铺 + Trigger 伤害区）。
- 弹簧、易碎变体带 AudioSource，由平台自己播放音效。

### 4.5 ShaftHUD prefab

`Assets/Prefabs/Shaft/ShaftHUD.prefab`：Screen Space Overlay 画布，参考分辨率 1920 × 1080。

```
HUD（Canvas + CanvasScaler + GraphicRaycaster + ShaftFlowPanels）
├ Vignette（全屏四角压暗，在其他 HUD 元素下面）
├ Hearts（HorizontalLayoutGroup + HeartBar）
│  └ Heart（底图）/ Fill（填充图，Filled）   ← 样板心，运行时按最大血量复制
├ Floor（Text + ShaftFloorLabel）
├ StartPanel  / Hint、Best
├ PausePanel  / Frame（木框）、Title、ResumeButton、RestartButton
└ OverPanel   / Frame（木框）、Title、Floor、Best、NewRecord、RestartButton
```

HUD 是独立 prefab，但它需要引用场景里的角色和 ShaftGame。prefab 不能引用场景物体，所以这些引用（HeartBar.health、ShaftFloorLabel.game、ShaftFlowPanels.game）作为**场景里 HUD 实例的覆盖值**保存。

### 4.6 渲染顺序（Sorting Order，从后到前）

| 顺序 | 内容 |
|---|---|
| −20 | 竖井背景 |
| −2 | 主角光晕（在平台后面） |
| −1 | 平台 |
| 0 | 尖刺平台上的尖刺等平台子物体 |
| 9 | 天花板尖刺（两端藏在墙后） |
| 10 | 左右墙 |
| 11 | 墙外装饰 |
| 15 | 主角（场景实例覆盖），贴墙时不被墙挡住 |
| 20 | 浮尘 |
| HUD | 屏幕空间 UI，始终在最上层（底层是暗角） |

新增显示内容时按这张表决定排序，避免互相遮挡。

排序层级（Order in Layer）相同、画面又重叠时，按 Y 决定前后：Y 越小越靠前。这是项目的 Graphics 设置（Transparency Sort Mode = Custom Axis (0, 1, 0)），为迷宫玩法设的，本玩法里只影响互相重叠的墙外装饰（同为 11）。

### 4.7 ShaftConfig

`Assets/Configs/ShaftConfig.asset`

| 字段 | 含义 |
|---|---|
| Platforms Per Floor | 平台每升过几块算一层（3） |
| Stages | 难度阶段，每项：起始层、上升速度、间距最小 / 最大值、平台权重列表（不在列表里的平台该阶段不出现）。生效与排列顺序无关 |

自定义 Inspector：阶段逐个直接排列（不用 Unity 的列表控件，避免 Unity 6.3 列表的高度上限导致内部滚动），标题显示"第 X 层起"，每阶段下有"删除此阶段"，末尾"添加阶段"会复制最后一个阶段。

---

## 5. 关键机制实现

### 5.1 平台上升、生成与回收（RisingPlatforms）

- Platforms 节点是**运动学刚体**，在 FixedUpdate 里用 `MovePosition` 匀速上升。站在平台上的角色由物理接触托着走，不需要代码搬运。
- **生成**：最下面一块平台高过 SpawnLine，就在它下方按当前阶段的间距补一块，种类按权重随机，横向位置在两墙内侧之间随机（用平台碰撞框的宽度保证整块在墙内）。
- **回收**：平台升过 RecycleLine，生成出来的进对象池（按 prefab 分池）以备复用；场景里预先摆的平台（起始平台）直接销毁。每回收一块发出 `PlatformPassed`。
- 世界坐标里摄像机、墙、角色都不动，只有平台层上升。

### 5.2 单向平台

平台碰撞框勾选 Used By Effector，配合 PlatformEffector2D（One Way，Surface Arc 180）：从下往上穿过时接触失效，从上方落下时正常接住。

### 5.3 落地判定

"角色站在某碰撞框顶面上" = 角色碰撞框底边 ≥ 对方顶边 − 0.05。这个判定只有一份：`PlatformerMovement.IsOnTopOf`，平台效果基类 `PlatformEffect` 也调用它。

### 5.4 击落（PlatformerMovement.DropThroughPlatform）

1. 角色从上方落到任何碰撞框上时，记下它（最近站过的平台）。
2. 碰到勾选了 Drop Through 的 DamageZone（天花板尖刺）：只对这一块平台调用 `Physics2D.IgnoreCollision`。
3. 每个物理帧检查：角色整个掉到这块平台下沿以下，或平台已碎掉 / 被回收，就恢复碰撞。
4. 恢复后角色已在平台下方，单向平台不会从下面挡住它。

开销只有一次碰撞回调和击落期间每帧一次高度比较，可以忽略。

### 5.5 层数与难度切换（ShaftGame）

`PlatformPassed` 累计，每满 Platforms Per Floor 块：层数 +1 → `config.StageAt(层数)` 取当前阶段（起始层不超过当前层的阶段中起始层最大的）→ 交给 RisingPlatforms → 发出 `FloorChanged`。RisingPlatforms 不直接读配置，只执行收到的阶段参数；ShaftConfig 只被 ShaftGame 引用。

### 5.6 流程（ShaftGame）

状态 Ready / Playing / Paused / Over，每次切换发出 `StateChanged`。Ready 时平台 `Rising = false`、关闭玩家输入；暂停用 `Time.timeScale = 0`，重开前恢复为 1。死亡时停止平台层、关闭输入、冻结角色刚体，比较并保存最高纪录。

### 5.7 墙与背景循环滚动（ScrollingLoop）

- 墙和背景不像平台那样生成和回收，而是用**纵向无缝平铺贴图循环移动**：贴图以"平台层当前速度 × 倍率"向上移动，每移动一块贴图的高度就退回一块，画面前后完全一致，看起来无限向上。
- 速度来自 `RisingPlatforms.CurrentSpeed`：开局前、死亡时为 0，暂停时游戏时间停止，所以墙和背景与平台始终同步，难度提速时也自动跟随。
- 墙的碰撞框留在 LeftWall / RightWall 根节点不动，只有 Visual 子节点滚动，不影响角色贴墙的手感。
- 墙倍率 1（与平台在同一平面，必须同速，否则看起来平台在墙上滑动）；竖井背景倍率 0.35（远景慢，产生视差）。
- **贴图节点高度 ≥ 画面高度（10.8）+ 2 块贴图高度**，否则滚动时边缘会露出来。

### 5.8 墙外装饰（DecorField）

- 墙图在 16:9 下只能看到靠竖井一侧的 70%，而且底图按固定周期循环，看得见的内容少且重复。装饰物件独立出来后，种类、位置、间距、是否翻转都随机，不再有固定周期。
- 横向范围由 RangeLeft / RangeRight 两个标记点决定（放在墙外岩洞的可见区域里）；竖向沿用平台的 SpawnLine（下方补新）和 RecycleLine（上方回收）；开局时从回收线往下铺满。
- 移动速度 = 平台层当前速度 × 倍率（墙外与墙同一平面，倍率 1），开局前、暂停、死亡时一起停住。
- 外观以隐藏的 Template 子物体为准（排序、颜色、材质），生成时复制它；用对象池复用，无碰撞。

### 5.9 表现

- **震屏**（CameraShake）：受伤时摄像机在 0.2 秒内随机偏移，幅度线性衰减；用游戏时间，暂停时停住；UI 不受影响。
- **受伤闪烁**（SpineCharacterView）：无敌期间骨骼透明度在 0.3 和 1 之间闪烁。
- **易碎抖动**（PlatformCrumble）：碎前只左右抖 Visual 节点。
- **音效**：平台音效（弹簧、碎裂）由平台自己的 AudioSource 播放；开始、受伤、回血、死亡、新纪录由 ShaftAudio 监听事件播放。没有落地音效（太频繁）。

---

## 6. 设计决策记录

| 决策 | 原因 |
|---|---|
| 平台上升，而不是整个世界下移卷屏 | 摄像机、墙、角色都静止，规则直观；上升用运动学刚体，角色由物理自然托住 |
| 尺寸、范围全部由场景物体决定 | 所见即所得，策划在编辑器里调；避免代码和场景各存一份数值 |
| 平台用基础 prefab + 变体 | 共性（碰撞、单向、贴图）改一处全部生效；变体之间的差异以覆盖值显示，一目了然 |
| 回血计数放在角色上（ShaftLandingHeal），平台只做标记 | 回血节奏是角色的规则；哪些平台算安全平台由平台自己声明 |
| CharacterHealth 与 ShaftLandingHeal 分开 | 血量是通用组件，可用于任何角色；按落地回血是本玩法专属规则 |
| 击落：只穿刚站过的那一块平台，掉到它下方即恢复 | 最初用"0.5 秒内不和平台层碰撞"的时间窗口，结果会多穿一块，或弹簧离得远时穿不过去，合适时长还会随速度、弹力变化。改为针对具体平台后与时间无关，行为确定 |
| 删除 Platform 物理层和 Exclude Layers | 新的击落机制直接认"刚站过的碰撞框"，不需要按层区分 |
| 天花板拆成尖刺区（Trigger）+ 子节点实体墙 | 一个物体只做一件事；实体墙做厚防止运动学平台把角色从天花板挤穿 |
| HUD 做成 prefab，场景里放实例 | 可复用、可单独编辑；对场景物体的引用作为实例覆盖值保存 |
| 难度阶段用自定义 Inspector 逐个排列 | Unity 6.3 的列表控件有高度上限，展开后会在列表内部滚动 |
| 开局等按键，而不是固定延迟 | 玩家准备好再开始；顺带删掉了"开局延迟"配置 |
| 音效按"谁发出声音谁播放"分配 | 平台音效跟着平台 prefab 走；角色与流程音效集中在 ShaftAudio |
| 墙与背景用循环滚动，而不是像平台一样生成和回收 | 它们是重复的纹理，循环一张无缝贴图即可，物体少、无接缝；速度直接跟随平台层 |
| 墙和墙外的岩洞画成一体，竖井背景单独一层 | 墙外是墙的一部分，与墙同速；竖井深处是远景，慢速滚动形成纵深 |
| 墙的贴图挪到 Visual 子节点 | 碰撞框固定不动，只滚动贴图，与平台的 Visual 结构一致 |
| 浮尘层复用 ScrollingLoop（倍率 > 1） | 不用粒子系统也能做出前景层次，零新增代码 |
| 主角的渲染顺序高于墙 | 角色碰撞框（0.6 宽）比美术窄，贴墙时美术会伸进墙的范围；角色在墙前面绘制才不会被遮挡。在 ShaftPlayer 里覆盖嵌套英雄的排序，不改通用英雄 prefab |
| 玩家做成玩法专属的 ShaftPlayer prefab，英雄只作为嵌套的外观 | 原先物理、移动、输入挂在通用的 Pirate prefab 上，场景里再追加血量、回血、光晕；迷宫玩法加入后，同一个 Pirate 要在另一个场景里删组件再加组件，非常乱。现在英雄 prefab 只有外观（和其他 4 个英雄一致），物理、移动、血量、光晕都属于玩法，放进 ShaftPlayer；场景实例只覆盖名字和位置 |
| 输入组件改为各玩法通用 | 输入只是"按键 → 移动意图"，和玩法无关；改为读 2D 方向和冲刺，交给 `ICharacterMotor`。本玩法的 `PlatformerMovement` 只用横向分量、忽略冲刺 |
| 脚本改名：`CharacterMovement` → `PlatformerMovement`，`LandingHeal` → `ShaftLandingHeal`，`FloorLabel` / `GameFlowPanels` → `ShaftFloorLabel` / `ShaftFlowPanels` 并移到 `Scripts/Shaft/UI/`，`HUD.prefab` → `Prefabs/Shaft/ShaftHUD.prefab` | 加入迷宫玩法后，通用组件和玩法专属组件要一眼分清：移动组件按移动方式命名（与 `TopDownMovement` 对称）；名字像通用组件的专属脚本加 `Shaft` 前缀（不用下划线，Inspector 显示为"Shaft Landing Heal"）。改名保留了 GUID，场景和 prefab 引用不变 |
| 墙外装饰独立成随机物件（DecorField），不画进墙图 | 墙图看得见的部分有限且固定循环，独立装饰才能彻底打破重复；外观用场景里的样板物体定义，范围用标记点定义，符合所见即所得 |
| 项目 Graphics 的排序轴改为按 Y | 迷宫玩法需要 Scene 视图也按 Y 排序。本玩法的前后关系由排序层级决定，只有同为 11 的墙外装饰互相重叠时会改为下面的画在前面，看起来更自然 |
| 暗角放在 HUD 里而不是场景里 | 屏幕空间 UI 自动适配任意宽高比；在 HUD 最底层，不压住血条和文字 |

---

## 7. 配置指南（给策划）

| 想做的事 | 在哪里改 |
|---|---|
| 调难度、加减阶段 | `Configs/ShaftConfig.asset`：Stages 里改各阶段数值；"添加阶段"复制最后一档后改起始层 |
| 调每几块算一层 | ShaftConfig → Platforms Per Floor |
| 调角色移动速度、最大下落速度 | `ShaftPlayer` prefab → PlatformerMovement |
| 调血量、无敌时间 | `ShaftPlayer` prefab → CharacterHealth |
| 调回血节奏 | `ShaftPlayer` prefab → ShaftLandingHeal（每踩几块回一次、每次回多少） |
| 调某种平台的效果 | 对应变体 prefab 上的效果组件（传送带速度、弹力、碎裂延迟、抖动幅度） |
| 新增一种平台 | 在 `Prefabs/Shaft` 里基于 Platform 新建变体 → 追加效果组件（要计入回血就加 PlatformHeal）→ 在 ShaftConfig 各阶段里加上它和权重 |
| 新增一种平台尺寸 | 新建变体后同时改碰撞框和 Visual 贴图的尺寸；生成时会按碰撞框宽度放进两墙之间 |
| 调场地大小、尖刺、生成 / 回收位置 | 直接在场景里移动或缩放 Arena 下的物体 |
| 改按键 | ShaftGame（开始 / 暂停 / 重开）、`ShaftPlayer` prefab → PlayerInputController（移动） |
| 换音效 | 平台音效：弹簧 / 易碎变体上的 AudioSource；其他：场景 Audio 物体上的 ShaftAudio |
| 调震屏 | Main Camera → CameraShake（幅度、时长） |
| 调墙外装饰 | Arena/LeftDecor、RightDecor：DecorField 上的贴图列表、间距范围、是否随机翻转；拖动 RangeLeft / RangeRight 改出现范围；改 Template 的 SpriteRenderer 调颜色和排序 |
| 调墙 / 背景滚动快慢 | 对应 Visual / ShaftBackground 上 ScrollingLoop 的 Speed Multiplier |
| 换墙 / 背景贴图 | 换对应 SpriteRenderer 的贴图，并保证节点高度 ≥ 10.8 + 2 块贴图高度 |
| 改界面样式和文字 | 打开 `Prefabs/Shaft/ShaftHUD.prefab` 编辑；文字格式在 ShaftFloorLabel、ShaftFlowPanels 上 |

---

## 8. 注意事项与待办

- **新脚本的场景引用可能被清掉**：给场景里的 prefab 实例新增一个"新脚本字段"的覆盖值时，如果场景在脚本编译完成前就被加载，Unity 会把这个覆盖值当作无效并在保存时删掉。加了新脚本后，先等编译完成，再检查引用并保存场景。
- **循环滚动的贴图高度**：换了更高的墙 / 背景贴图后，要同步加大 SpriteRenderer 的 Size 高度（≥ 10.8 + 2 块贴图高度）。
- **Unity 6.3 列表高度上限**：Inspector 里内容较高的数组会在列表内部滚动。需要完整展开时，参考 ShaftConfigInspector 的写法。
- **文字字体**：UI 文字用 Unity 自带字体，中文靠系统字体兜底显示。打包到没有中文字体的系统上可能显示成方块，正式发布前换成带中文的 TextMeshPro 字体。
- **超宽屏**：墙图覆盖到 x = ±12，21:9 下画面边缘会露出一点摄像机背景色（已设为岩洞暗紫，看起来是岩洞的一部分）。
- **待办**（按建议优先级）

  | 优先级 | 项 | 说明 |
  |---|---|---|
  | 高 | 操作提示 | 开始界面只写了"按任意键开始"，没有告诉玩家用 A / D 或 ← / → 移动 |
  | 高 | 退出游戏 | PC 版暂停 / 结算面板没有"退出游戏"按钮，只能强关窗口 |
  | 高 | 打包测试 | 还没有打过 PC 包，需要验证全屏 / 窗口、分辨率适配、中文显示、存档（最高纪录） |
  | 高 | 难度数值调优 | 7 档的切换点、速度、权重、每几块算一层、回血节奏，需要多次试玩后调整 |
  | 中 | 音乐与正式音效 | 目前没有背景音乐，音效是合成占位音；可加音量设置 / 静音 |
  | 中 | 中文字体 | 换成带中文的 TextMeshPro 字体（见上方"文字字体"） |
  | 中 | 死亡与受伤表现 | 死亡后结算面板立即弹出，可以停顿约 1 秒让死亡动画播完再弹；受伤只有闪烁和震屏，可加短暂顿帧 |
  | 中 | 难度阶段提示 | 进入新难度阶段时给玩家提示（如闪"加速！"），待讨论效果 |
  | 低 | 平台动画 | 传送带流动、弹簧压缩回弹、易碎碎片下落（方案见 Art.md 第 9 节，素材可从现有图拆分） |
  | 低 | 平台外观变体 | 同类平台做 2–3 个变体随机使用，进一步减少重复感（需要出图） |
  | 低 | 灯笼随机装饰 | 灯笼仍画在墙图里按固定周期出现，可改为随机装饰（需挂在支架旁） |
  | 低 | 角色碰撞框 | 0.6 × 1.1 是估算值，可对着角色美术再微调 |
