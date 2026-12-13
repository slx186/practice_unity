# 文物修复 · 玩法与技术

> 场景：`Assets/Scenes/Scene_03.unity`　引擎：Unity 6000.3（URP、3D 物理、Input System）　平台：PC（鼠标 + 键盘），基准分辨率 1920 × 1080
> 状态：**R1–R1.7a 完成**（基础机制、清洁重做、自由检视、刷擦音效、Cinemachine 镜头、左键捧起、光照与环境），下一步 R1.7b 污垢与刷子。
> 分工：Claude 负责设计和任务单，Codex 照任务单制作素材和实现（见 `AGENTS.md`）。

## 文档地图

| 文档 | 内容 |
|---|---|
| `Gameplay.md`（本文） | 概述、里程碑、玩法规则、技术结构、机制实现、配置指南、设计决策、待办 |
| `Art.md` | 视觉方向、目录规划、模型来源与处理、资产清单、出图提示词、定稿记录 |
| `Tasks/` | 当前要执行的任务单 |

内容多了再按 Maze 的方式拆出 `Level.md`、`Tuning.md`、`Tech.md`、`Decisions.md`。

---

## 1. 概述

**一句话**：坐在修复台前，把出土的中国文物清理干净、拼合完整。

**参考**：维修物语（ReStory）的工作台节奏（拆、清、换、装）、地渊珠宝匠的"下手有风险"、PowerWash Simulator 的擦除反馈、Assemble with Care 的拼合手感，以及文物修复的真实工序（清洗 → 去锈 → 拼对粘接 → 补配 → 全色 → 做旧）。只借鉴玩法结构，题材和美术是自己的。

**核心循环（当前范围）**：选关 → 捧起并检视器物 → 用工具修复 → 达到目标即完成 → 下一关。

**里程碑**

| 阶段 | 内容 | 状态 |
|---|---|---|
| R0 | 子项目结构：场景、目录、文档、模型接入 | 完成 |
| R1 | 基础机制：器物检视；清洁关（青铜簋，刷掉污垢）；拼接关（青瓷瓶，碎片对位） | 完成 |
| R1.5 | 清洁玩法重做：局部、不均匀的脏迹（浮尘 + 泥垢），按脏迹量算进度，刷擦反馈（碎屑、声音） | 完成 |
| R1.6 | 检视操作：捧起器物自由旋转（屏幕空间轨迹球）、转到面前、回正、朝光标推拉、跟随镜头的补光 | 完成 |
| R1.6a | 刷擦音效：单层轻柔摩挲声，跟随刷速 | 完成 |
| R1.6b | 镜头改用 Cinemachine（每关一台虚拟相机，编辑时可见）；检视参数共用配置资产；工程整理 | 完成 |
| R1.6c | 左键点击器物即可捧起 | 完成 |
| R1.7a | 光照与环境：台灯阴影、环境光与反射、后处理、木台面、修复垫、环形软垫 | 完成 |
| R1.7b | 污垢与刷子的质感、碎屑 | 已定方案（§9.3、`Art.md`） |
| R1.7c | 界面：宣纸面板、中文字体 | 已定方案（§9.3、`Art.md`） |
| R2 | 清洁分层与工具：浮土 / 有害锈 / 包浆三层，不同工具去不同层，去掉不该去的扣"原真度" | 待设计 |
| R3 | 拼接加深：手动旋转碎片、粘接剂、拼接顺序约束 | 待设计 |
| R4 | 补配与全色：缺块用石膏补，调色补色 | 待设计 |
| R5 | 柜台循环：委托人送件、委托单、交件评价、一天多件 | 待设计 |
| R6 | 美术和音效：工作室场景、工具模型、刷擦 / 碰瓷声 | 待设计 |

---

## 2. 玩法规则

### 2.1 通用操作

| 操作 | 默认按键 | 在哪里改 |
|---|---|---|
| 捧起并自由旋转 | 左键点垫子上的器物可捧起。按住右键拖动或按 WASD / 方向键可捧起并旋转 | 各关 `Inspector` → `RelicInspector` 的 Lift Click / Rotate Hold / Look / Key Rotate |
| 转到面前 | 光标指向器物，按 F 或单击中键 | `RelicInspector` 的 Focus / Point |
| 回正并回到初始机位 | 空格 | `RelicInspector` 的 Reset |
| 朝光标推近 / 逐步拉回初始机位 | 滚轮向上 / 向下 | `RelicInspector` 的 Zoom / Point |
| 使用工具 | 左键，可与右键同时按 | 清洁关 `RelicCleanLevel` 的 Scrub，拼接关 `RelicAssemblyLevel` 的 Grab |
| 重来本关 | R，或右上角按钮 | Scene_03 → `RelicGame` 的 Restart |
| 返回选关 | Esc，或右上角按钮 | `RelicGame` 的 Back |

鼠标在界面按钮上时，工具不生效。

### 2.2 流程

选关（`Menu`）→ 修复中（`Playing`）→ 修复完成（`Completed`）。完成后器物转正、放回垫子，镜头回到初始机位，仍可再次捧起检视，完成面板提供"下一关 / 重来 / 选关"。重来、下一关、选关都会重新加载场景。

### 2.3 关卡一：青铜簋 · 除尘（清洁）

| 规则 | 数值 / 说明 |
|---|---|
| 开局 | 青铜大部分表面干净。泥垢集中在一侧的纹饰凹槽、下腹到圈足的几块埋土和碗内底；浮尘落在口沿、肩部、扉棱顶等朝上面；朝下的面无脏迹 |
| 刷 | 器物捧起后，光标经过器物时显示半透明范围球。用左键捧起后松开再按住左键刷，拖动时相邻落点连笔，背对镜头的面刷不到 |
| 刷子 | 半径 2.5 cm，内侧 80% 满力，外侧平滑衰减；满力每秒刷除泥垢 1.5、浮尘 6 个厚度单位 |
| 反馈 | 浮尘很快擦掉，泥垢逐渐变浅并露出青铜。刷屑颜色和数量随脏迹变化。泥垢、浮尘和干净表面共用一层轻柔摩挲声，刷得越快声音越响，停住或松手后淡出至静音 |
| 进度 | 左上角显示「清理进度 xx%（目标 90%）」。进度按去掉的脏迹量除以初始总量统计，泥垢和浮尘每单位厚度分别计 1 和 0.25 |
| 完成 | 去除至少 90% 的脏迹后弹出完成面板，剩余脏迹在 1 秒内淡出 |

### 2.4 关卡二：青瓷瓶 · 拼接

| 规则 | 数值 / 说明 |
|---|---|
| 开局 | 瓶子碎成 8 块：底座留在垫子上，其余 7 块摊在两侧的托盘上，保持在瓶身上的朝向 |
| 拿起 | 光标指着碎片时碎片微亮，按住左键拿起；拿着时碎片跟随光标，朝向始终与它在瓶身上的正确朝向一致 |
| 拼上 | 光标离缺口中心不超过屏幕高度的 6%，且缺口朝向镜头（朝外方向与视线夹角小于约 78°）时碎片变绿，松手即装上 |
| 没拼上 | 松手时碎片 0.25 秒飞回托盘原位 |
| 顺序 | 当前不限制拼装顺序 |
| 进度 / 完成 | "已拼合 n/7 片"，全部装上即完成 |

玩家要做的是认出碎片属于哪个缺口，并把背面的缺口转到面前。碎片手动旋转放到 R3。

---

## 3. 设计原则

- **修旧如旧，最小干预**（R2 起生效）：真实修复不追求"全新"，去掉有害的，保留历史痕迹。这是本玩法和普通清洁游戏的根本区别。
- **手感优先**：刷擦、拿起、吸附要有即时反馈（范围球、高亮、变绿）。
- **所见即所得**：器物大小、碎片的正确位置、托盘位置、镜头机位都由场景和模型决定，代码不存尺寸。
- **一关一件器物，一件器物一种主工序**：先把单个机制做扎实，再组合。
- **先发现，再处理**：脏迹、裂缝、缺口应该一眼看得出在哪，玩家的乐趣来自"看到问题 → 处理掉 → 立刻看到变化"，而不是给整件器物刷漆。
- **符合真实规律**：脏迹按出土器物的规律分布（凹槽积泥、下腹埋土、碗内积土、朝上的面落灰），玩家越看越觉得"对"。

---

## 4. 技术结构

### 4.1 脚本（`Assets/Scripts/Relic/`）

| 脚本 | 职责 |
|---|---|
| `RelicGame` | 流程：选关 / 修复中 / 完成；激活所选关卡；重来、下一关、选关（重新加载场景，用静态字段记住要进的关）；本关用时 |
| `RelicLevel` | 关卡基类，持有关卡名、说明、本关的 `CinemachineCamera` 和检视组件。`Begin` 将本关虚拟相机与用于射线检测的 `Main Camera` 交给检视组件，`Complete` 请求转正放回 |
| `RelicInspector` | 捧起、镜头空间自由旋转与惯性、转到面前、回正和放回。推拉与观察过渡移动本关虚拟相机 |
| `RelicInspectorSettings` | 两关共用的检视手感配置资产，保存转速、惯性、过渡时长和滚轮推拉参数 |
| `RelicCleanLevel` | 清洁关：光标射线 → 刷子落点 → 调用 `RelicDirtMask.Paint`。显示范围球，按回读的落点厚度估算刷屑，按落点速度调节刷声，按去除比例完成 |
| `RelicDirtMask` | 器物上的污垢遮罩：从初始贴图初始化双层 UV 遮罩；擦除、扩边、GPU 回读统计与落点采样、完成后淡出 |
| `RelicAssemblyLevel` | 拼接关：碎片摆上托盘、悬停 / 拿起 / 跟随 / 判定吸附 / 放回 |
| `RelicShard` | 单块碎片：记住在器物上的正确位置和中心，提供摆放、飞回、装上、高亮 |
| `UI/RelicHUD` | 选关面板、修复中的说明与进度、完成面板；按钮转给 `RelicGame` |

Shader（`Assets/Art/Relic/Shaders/`）：

| Shader | 用途 |
|---|---|
| `Relic/RelicLit` | 器物和场景物件的 URP 前向 PBR；读 glTF 约定的 ORM 贴图；叠加污垢；`_EmissionColor` 做高亮 |
| `Hidden/Relic/DirtPaint` | 只给 `RelicDirtMask` 用：Init / Paint / Dilate 三个 pass |
| `Relic/BrushCursor` | 刷子范围球，半透明无光照 |

### 4.2 场景层级（Scene_03）

```
Main Camera            Camera + AudioListener + CinemachineBrain（Cut，Late Update）
  CameraFill             与镜头同向的无阴影方向光（强度 0.15）
DeskLamp               画面外暖白聚光台灯，投射软阴影
Rim Light              冷色方向轮廓光
PostProcessVolume      全局 Volume，使用 Relic_VolumeProfile
Workbench              工作台根节点（世界 z = 1.2）
  Top                   木纹台面，5 × 5 m，顶面 y = 0
  RestorationMat        0.9 × 0.45 m 网格修复垫，中心世界坐标 (0, 0.001, -0.1)
Level1_BronzeGui_Clean   RelicCleanLevel
  Inspector              RelicInspector，位置 (0, 0, -0.175)
    Cushion              环形软垫，外径 22 cm、高 4 cm
    Pivot                放置时旋转中心高 0.138 m
      RelicBronzeGui     prefab 实例，向下 0.10 m 落在垫子上
    HoldPoint            捧起点，本地 (0, 0.22, -0.2)，即世界 (0, 0.22, -0.375)：捧起时器物稍微移近镜头
  LevelCamera            CinemachineCamera，(0, 0.54, -1.08)，俯角 22°，FOV 32°（用户在编辑器中手调的取景）
  BrushCursor            刷子范围球（默认隐藏）
  BrushDebris            代码发射的世界空间刷屑
  ScrubAudio             2D 循环刷擦声，初始静音
Level2_CeladonVase_Assembly   RelicAssemblyLevel（默认不激活）
  Inspector              RelicInspector，位置 (0, 0, 0.1)
    Cushion              环形软垫，等比缩放到 0.75，外径 16.5 cm、高 3 cm
    Pivot                放置时旋转中心高 0.208 m
      RelicCeladonVase   prefab 实例，向下 0.18 m 落在垫子上
    HoldPoint            捧起点，世界位置 (0, 0.25, 0.1)
  LevelCamera            CinemachineCamera，(0, 0.66, -0.58)，俯角约 31.1°，看向 HoldPoint，FOV 40°
  Tray                   两块毡垫 MatLeft / MatRight + 7 个放碎片的点 Slot1–7
RelicGame              RelicGame（levels 按选关顺序）
EventSystem            InputSystemUIInputModule
RelicHUD               prefab 实例
```

运行时 `RelicGame.Awake` 隐藏两关。选关界面没有生效的虚拟相机，`Main Camera` 使用场景机位。选关后只激活当前关，由 `CinemachineBrain` 使用该关的 `LevelCamera`。关二默认不激活，首次激活时 `RelicInspector.Awake` 和本关碎片的 `RelicShard.Awake` 先于 `Begin` 执行。

### 4.3 Prefab（`Assets/Prefabs/Relic/`）

| Prefab | 结构 |
|---|---|
| `RelicBronzeGui` | 根节点挂 `RelicDirtMask`；子节点 `Model` 是 `RelicBronzeGui.fbx`（导入时生成 MeshCollider） |
| `RelicCeladonVase` | 根节点下 `Shard00`–`Shard07`，各挂 `RelicShard`（`Shard00` 勾 isBase），子节点 `Model` 是对应碎片 FBX。所有碎片都在原点，拼好的样子就是正确位置 |
| `RelicHUD` | Screen Space Overlay Canvas：`PlayPanel`（左上信息框 + 右上两个按钮）、`MenuPanel`、`CompletePanel` |

### 4.4 模型与材质

见 `Art.md` §2、§3。FBX 的材质通过导入设置的 Remapped Materials 指到 `Assets/Art/Relic/Materials/` 下的材质，不使用 FBX 内嵌材质。

---

## 5. 关键机制实现

### 5.1 检视（RelicInspector）

| 操作 | 实现 |
|---|---|
| 捧起 | 记住 `Pivot` 的放置位置和朝向。垫子上的器物可用左键点起，射线需命中 `Pivot` 下的碰撞体，且光标位于 UI 之外。点击只平移器物，朝向与镜头保持原样。拖动、按键或聚焦也能捧起，均用 0.25 秒平滑移到 `HoldPoint`。首次手动翻转的角度在托起后半段逐渐应用。清洁关等捧起完成且左键松开后，才接收下一次左键作为刷擦输入 |
| 旋转 | `k = DegreesPerScreenHeight / Screen.height`，按 `AngleAxis(-dx × k, camera.up) × AngleAxis(dy × k, camera.right) × pivot.rotation` 累乘。键盘以每秒 120° 换算屏幕两轴增量，可以连续翻转到任意朝向 |
| 惯性 | 用最近 3 帧的拖动角度和用时估算角速度，松手后按 `exp(-dt / InertiaTime)` 衰减，低于 1°/秒清零。正在刷或拿着碎片时立即清零；此时仍可拖动和按键旋转 |
| 转到面前 | 光标射线命中 `Pivot` 下的碰撞体才生效。目标镜头为 `HoldPoint - camera.forward × FocusDistance`，用 `FromToRotation` 把命中世界法线旋向镜头。旋转用 Slerp，位置用 SmoothStep，可与捧起同时进行 |
| 回正、放回 | 空格恢复放置朝向和初始机位，器物保持捧起。完成时在 0.5 秒内先转正再落回垫子，镜头同时回初始机位。过渡时暂停手动检视输入 |
| 推拉 | 向上滚沿镜头到光标命中点的射线平移，没命中器物则朝旋转中心推进。命中点的屏幕位置保持在光标下。向下滚向初始机位退，剩余小于 1 mm 时吸回机位；镜头朝向和 FOV 固定 |

检视在关卡判定工具状态之后执行。`RelicInspector`（执行顺序 `-50`）在 `LateUpdate` 移动本关 `LevelCamera`，随后 `CinemachineBrain`（`100`）将机位与 Lens 应用到 `Main Camera`。器物移动后同步碰撞体，下一帧清洁、拼接和聚焦使用 `Main Camera.ScreenPointToRay`，射线长度取该相机的 `farClipPlane`。以后可在圈足内或底面布置脏迹、用碗内铭文作为清理发现奖励（R2 再定）。

### 5.2 脏迹遮罩（RelicDirtMask + DirtPaint）

| 步骤 | 做法 |
|---|---|
| 遮罩 | 与模型 UV 对应的 1024² 线性 RenderTexture。R 是剩余泥垢，G 是剩余浮尘，B 标记模型表面 |
| 初始化 | Init pass 用第一套 UV 展开网格，从 `RelicBronzeGui_Dirt.png` 采样 R/G，表面像素 B 写 1。首次回读计算开局总量 |
| 擦除 | Paint pass 在 UV 空间绘制，用落点连成的世界空间胶囊算距离衰减，乘上法线朝向衰减，按各层速度用 RevSub 扣掉 R/G |
| 扩边 | Dilate pass 用 B 判断覆盖。对邻近的表面像素取 R/G 平均，向 UV 岛外扩 2 像素到显示 RT |
| 显示 | `RelicLit` 用物体空间多尺度噪声做泥垢碎边和色斑；泥垢较厚处偏深，浮尘覆盖随泥量减弱。两层都会降低金属感、提高粗糙度、压平法线 |
| 统计 | 有变化时每 0.1 秒发起异步回读，复制到常驻 `Color32[]`。只对 B 标记的表面求和（R × 1 + G × 0.25），`RemovedRatio` = 1 − 剩余量 ÷ 开局总量。开局总量为零时进度直接为 100% |
| 落点采样 | 簋的 FBX 开启 Read/Write；用 `RaycastHit.textureCoord` 向 `SampleDirt` 查询最近一次回读的像素，估算刷屑。回读结果第 0 行对应 UV 的 v = 0 |

世界空间距离用于刷除，保证跨 UV 接缝不断笔、刷子大小与贴图密度无关。UV 落点用于估算刷屑。

刷擦声在 `ScrubAudio` 上循环。起笔时将音量置零并随机选取样本起点。刷速取相邻落点距离除以帧时长，以 0.05 秒时间常数做指数平滑。平滑后刷速从 0.02 到 0.3 m/s 映射到 0 至 0.3 的音量上限，松手或离开器物时将刷速清零。音量用 `MoveTowards` 逼近目标，从静音到满量用时 0.06 秒，从满量到静音用时 0.15 秒。

### 5.3 碎片拼接（RelicAssemblyLevel + RelicShard）

- 正确位置：`RelicShard.Awake` 记下自己在器物根下的 localPosition / localRotation，以及渲染包围盒中心在器物根空间里的位置。
- 开局：非底座碎片挂到关卡根下（托盘碎片保持原位），朝向设为正确朝向，中心对准托盘点后抬高到底部贴住托盘。
- 拿着：过缺口中心、垂直于视线的平面与光标射线求交，碎片中心放到交点，朝向 = 器物当前朝向 × 正确朝向。光标对准缺口时碎片正好嵌在缺口里。
- 判定：缺口中心的屏幕坐标离光标 ≤ 6% 屏高，且缺口朝外方向（碎片中心的水平方向）与指向镜头的方向点积 ≥ 0.2；碎片在中轴上（如瓶口整块）时不判朝向。
- 装上：挂回器物根，恢复记下的 local 位置和朝向。

---

## 6. 配置指南

关卡专属参数在 Scene_03 对应组件的 Inspector 里。共用的检视手感在 `Assets/Configs/RelicInspectorSettings.asset` 里。

| 想调什么 | 在哪里 | 字段 | 当前值 |
|---|---|---|---|
| 旋转中心 / 捧起点 | 各关 `Inspector` → `RelicInspector` | Pivot / Hold Point | 放置中心高 0.138 m / 0.208 m，捧起点高 0.22 m / 0.25 m（关一 / 关二） |
| 镜头机位 / 固定视野 / 裁剪面 | 各关 `LevelCamera` | Transform / Lens | FOV 关一 32°、关二 40°，Near 0.02 m、Far 20 m。初始机位下器物宽约占画面 1/3，垫子完整入画，不压左上说明面板。近看靠滚轮和 F |
| 鼠标 / 按键转速 / 惯性 | `RelicInspectorSettings` 资产 | Degrees Per Screen Height / Key Rotate Speed / Inertia Time | 180°/屏高 / 120°/秒 / 0.15 秒 |
| 捧起 / 放回 | 同上 | Lift Duration / Settle Duration | 0.25 / 0.5 秒 |
| 转到面前 / 回正时长 | 同上 | Focus Duration / Reset Duration | 0.35 / 0.3 秒 |
| 转到面前的距离 | 各关 `Inspector` → `RelicInspector` | Focus Distance | 关一 0.32 m、关二 0.5 m |
| 滚轮推拉 | `RelicInspectorSettings` 资产 | Zoom In Fraction / Min Zoom Distance / Zoom Out Fraction | 0.2 / 0.1 m / 0.25 |
| 台灯 | `DeskLamp` → Transform / Light | Position / Rotation / Color / Intensity / Spot Angle / Range | 位置 (0.55, 0.95, -0.75)，对准 (0, 0.15, -0.1)，高度角 43.2°；暖白 (1, 0.93, 0.82)，强度 2.5，外 / 内角 70° / 35°，范围 3 m |
| 台灯阴影 | `DeskLamp` → Light | Shadow Type / Resolution / Strength / Bias / Normal Bias | Soft Shadows / High / 0.85 / 0.02 / 0.15 |
| 轮廓光与镜头补光 | `Rim Light`、`Main Camera/CameraFill` → Transform / Light | Position / Rotation / Intensity | 轮廓光在 (0, 1, 0)，Euler (25°, 150°, 0°)，强度 0.3；镜头补光在相机本地原点、与相机同向，强度 0.15 |
| 后处理与抗锯齿 | `PostProcessVolume` → `Relic_VolumeProfile`、`Main Camera` | Tonemapping / Vignette / Color Adjustments / Anti-aliasing | Neutral；黑色暗角，强度 0.25、平滑度 0.5；曝光 0、对比度 5、饱和度 0；SMAA High |
| 远处台面压暗 | Scene_03 → Lighting → Other Settings | Fog Mode / Color / Start / End | Linear，暖深棕 `#211B16`，1.5 m / 4.5 m |
| 木台面 | `RelicWorkbench.mat` | Base Map / Tiling / Roughness / Metallic | 木纹沿 X，每 0.8 m 平铺一次，粗糙度 0.85，金属度 0 |
| 修复垫 | `RelicPropMat.mat` | Base Map / Roughness / Metallic | 整张网格贴图，粗糙度 0.8，金属度 0 |
| 软垫、托盘毛毡 | `RelicCushion.mat`、`RelicFelt.mat` | Base Color / Roughness / Metallic | 本白棉布 `#8F846F`、粗糙度 0.95；暖灰毛毡 `#4B4741`、粗糙度 1；金属度均为 0 |
| 刷子大小 / 满力范围 | `Level1_BronzeGui_Clean` → `RelicCleanLevel` | Brush Radius / Brush Core | 0.025 m / 0.8 |
| 刷除速度 | 同上 | Mud Rate / Dust Rate | 1.5 / 6 厚度单位每秒 |
| 完成目标 / 连笔距离 | 同上 | Complete Ratio / Max Stroke Gap | 0.9 / 0.04 m |
| 刷屑 | 同上 | Debris / Mud Debris Per Unit / Dust Debris Per Unit / Mud Debris Color / Dust Debris Color | `BrushDebris` / 400 / 150 / `#7A5A36` / `#B0A898` |
| 刷擦声 | 同上 | Scrub Audio / Scrub Volume / Full Speed / Min Move Speed | `ScrubAudio` / 0.3 / 0.3 m/s / 0.02 m/s |
| 刷声平滑 / 淡入 / 淡出 | 同上 | Speed Smoothing / Scrub Attack / Scrub Release | 0.05 / 0.06 / 0.15 秒 |
| 初始脏迹 / 精度 | `RelicBronzeGui` prefab → `RelicDirtMask` | Initial Dirt / Resolution | `RelicBronzeGui_Dirt.png` / 1024 |
| 进度权重 / 统计间隔 / 淡出时长 | 同上 | Mud Weight / Dust Weight / Readback Interval / Fade Duration | 1 / 0.25 / 0.1 秒 / 1 秒 |
| 污垢颜色、粗糙度、碎边 | `RelicBronzeGui.mat` | Mud Color Light / Dark、Dust Color、Dust Opacity、Mud / Dust Roughness、Dirt Edge Breakup、Dirt Noise Scale | `#9A7444` / `#5C4128`、`#A49C8E`、0.75、0.95 / 0.85、0.5、60 |
| 吸附距离 | `Level2_CeladonVase_Assembly` → `RelicAssemblyLevel` | Snap Screen Ratio | 0.06 屏高 |
| 缺口朝向要求 | 同上 | Min Facing | 0.2 |
| 飞回时长 | 同上 | Return Duration | 0.25 秒 |
| 高亮颜色 | 同上 | Hover Color / Snap Color | 暖黄 / 绿 |
| 托盘位置 | `Tray/Slot1–7` | Transform | 在场景里摆，按顺序分给碎片 |
| 底座是哪块 | `RelicCeladonVase` prefab → `Shard00` → `RelicShard` | Is Base | 勾选 |

### 编辑时预览机位

- 选中本关的 `LevelCamera`，Scene 视图会显示视野框，Game 视图在编辑模式下可预览取景。
- 关二需要在 Hierarchy 手动激活。两关相机都激活时，用 `CinemachineCamera` Inspector 的 **Solo** 把 Game 视图切到目标相机。
- 拖动 `LevelCamera` 的 Transform 或修改 Lens 的 FOV，Game 视图会实时更新。也可先摆好 Scene 视图，再选 `GameObject → Align With View`。

---

## 7. 设计决策记录

| 日期 | 决策 | 原因 |
|---|---|---|
| 2026-12-12 | 新建第三个玩法"文物修复"，第一人称工作台 + 转台检视，先做清洁和拼接两个基础机制，各一关 | 练习修复类玩法；用已有的青铜簋、青瓷瓶模型 |
| 2026-12-12 | 污垢在 UV 空间按世界距离擦，而不是用 `RaycastHit.textureCoord` 画圆 | 跨 UV 接缝不断笔，不要求网格可读 |
| 2026-12-12 | 完成度用 GPU 回读按像素统计（代码统计，不是引擎组件） | 只能这样知道"擦干净了多少"；可修的表面仍完全由模型 UV 决定，代码不存尺寸 |
| 2026-12-12 | 朝下的面不计入清洁 | 转台上翻不到底面，计入会永远无法完成 |
| 2026-12-12 | 拼接时碎片自动保持正确朝向，只要求找对缺口并转到面前 | 先验证基础手感；手动旋转对位放到 R3 |
| 2026-12-12 | 碎片切分在 Blender 里离线完成，每块单独导出 FBX | 运行时切分复杂且不可控；单根节点 FBX 的根 fileID 固定，prefab 能直接引用 |
| 2026-12-12 | 清洁关重做：均匀满层污垢 → 局部、不均匀的浮尘和泥垢；进度从"干净面积占全部表面"改为"脏迹总量去掉了多少"（R1.5） | 体验反馈：整件器物都是脏的，玩家不知道该刷哪；完成度按全部表面算，刷一片只涨不到 1%，感觉没效果 |
| 2026-12-12 | 脏迹分布由一张贴图决定（在 Blender 里按凹陷、高度、朝向和噪声生成，可手工修改），代码不写位置 | 所见即所得，美术能直接改；也方便以后给不同器物做不同的脏法 |
| 2026-12-12 | 世界空间双层刷除保留，局部反馈改用网格 UV 和最近一次回读；泥垢与浮尘分别以 1 / 0.25 计入进度 | 让跨 UV 岛刷擦连续，反馈跟着落点，避免容易刷掉的浮尘主导进度 |
| 2026-12-13 | 检视改为"捧起器物，屏幕空间轨迹球自由旋转，无角度限制"，加转到面前、回正、朝光标推拉和跟随镜头的补光（R1.6）。取代此前"转台 + 镜头升降 10°–75°"的方案 | 体验反馈：限制俯仰看不到底部，不合理。检视类玩法的核心是想看哪面就看哪面；角度限制原本是为了"放在转台上"的现实比喻，牺牲了可用性。自由旋转的副作用（迷失方向、底面背光、转动靠试）用回正、转到面前和补光解决 |
| 2026-12-13 | 关一机位拉远到 0.85 m、俯角 32°，桌面加大；镜头补光从聚光灯改为方向光，主光 1.4→1.1；刷擦音量 0.8→0.35 | 体验反馈：器物太大压住 UI、垫子只露一角、画面发白。贴镜头的聚光灯随距离平方变亮，推近时过曝，方向光亮度与距离无关 |
| 2026-12-13 | 关一取景改为用户手调：镜头 (0, 0.54, -1.08)、俯角 22°；器物与垫子前移到 z = -0.175，捧起点再前移 0.2 m；工作台加大到 5 × 5 m | 用户在 Game 视图里对着画面调出的构图，比计算的机位更自然 |
| 2026-12-13 | 左键点击垫子上的器物即可捧起，清洁关在下一次左键按下时开始刷 | 进关后玩家的第一直觉是左键点击器物 |
| 2026-12-13 | 工具使用时清零检视惯性，完成后先转正再落回垫子 | 刷擦和拼接时保持目标稳定，避免倒置器物落下时靠近台面 |
| 2026-12-13 | 三层刷擦方案在试听后改为单层摩挲声，音量随刷速变化 | 用户需要轻微、不打扰的反馈，三层合成的音色仍像噪声 |
| 2026-12-13 | 每关用一台 `CinemachineCamera` 保存机位和 Lens | 编辑模式可直接预览取景，机位与 FOV 集中在同一个对象 |
| 2026-12-13 | 两关检视共用 `RelicInspectorSettings` 资产 | 消除参数重复，调一次即可同步两关的检视手感 |
| 2026-12-13 | 用暖白聚光台灯取代方向主光，配合三色环境光、摄影棚 HDRI 与后处理 | URP 的附加光能投软阴影，台灯的光圈把视线集中在器物上 |
| 2026-12-13 | 提高木台面粗糙度，用暖色线性雾压暗远处台面 | 台面斜角反射摄影棚 HDRI 会发灰。压暗远处可把视线集中在台灯光圈内 |

---

## 8. 注意事项与待办

| 类型 | 内容 |
|---|---|
| 已知 | 碎片 04、07 各带两小块不相连的碎屑（兽耳和衔环被切开），跟随所属碎片一起移动 |
| 渲染 | `PC_RPAsset` 由附加光阴影渲染台灯投影。环境反射直接使用场景的 Custom HDRI，无需烘焙 |
| 下一步 | R1.7b 污垢与刷子，之后 R1.7c 界面 |

---

## 9. 已定方案（待实现）

每项实现时由任务单（`Tasks/`）给出具体改动，完成后把本节对应内容移到 §2、§4、§5，并从本节删除。

### 9.3 R1.7 场景美术基础版

目标：看得清、有修复室的氛围、不复杂。具体资产、出图提示词和目录见 `Art.md` §3–§6。

| 项 | 做法 |
|---|---|
| 背景 | 暂缓：当前镜头俯视看不到工作台后方，远处台面由暖色线性雾压暗；镜头能看到墙时再加修复室后景图 |
| 界面 | 宣纸质感面板、开源中文字体 |
| 泥垢质感 | 有厚度和颗粒：泥土 PBR 贴图（颜色、法线、高度）按物体空间三面投影，厚处有干裂纹、边缘略深；刷到半薄时留下渗进凹处的淡土色，而不是直接消失 |
| 浮尘质感 | 细密颗粒感的薄灰 |
| 刷子 | 去掉半透明球，改成贴在器物表面、随表面朝向的圆环，表示刷子大小；光标处显示软毛刷图标，刷动时轻微摆动 |
| 碎屑 | 泥垢掉的是小土块（带贴图的颗粒），浮尘是一小团烟尘 |
