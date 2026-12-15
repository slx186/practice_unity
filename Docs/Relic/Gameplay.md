# 文物修复 · 玩法与技术

> 场景：`Assets/Scenes/Scene_03.unity`　引擎：Unity 6000.3（URP、3D 物理、Input System）　平台：PC（鼠标 + 键盘），基准分辨率 1920 × 1080
> 状态：**R1–R1.8 完成**。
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
| R1.7b | 污垢与刷子：一笔刷干净、写实刷子、完成扫光 | 完成 |
| R1.7c | 界面（主菜单、修复中、修复完成）与完成展示 | 完成 |
| R1.8 | 拼接操作：按键与清洁关一致，瓶子保持直立、只能水平转；选关悬停反馈与结算暗影调整 | 完成 |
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
| 捧起并旋转 | 左键点垫子上的器物可捧起。按住右键拖动或按 WASD / 方向键可捧起并旋转。第二关只响应水平拖动和 A / D、左右方向键 | 各关 `Inspector` → `RelicInspector` 的 Lift Click / Rotate Hold / Look / Key Rotate / Horizontal Only |
| 完成后旋转 | 左键或右键拖动；仍可用键盘与滚轮。自动回正后继续自转 | 两关的 `RelicInspector` |
| 转到面前 | 修复中光标指向器物，按 F 或单击中键。第二关只转瓶身的水平朝向，镜头保持当前机位 | `RelicInspector` 的 Focus / Point |
| 回正并回到本阶段的机位 | 空格 | `RelicInspector` 的 Reset |
| 朝光标推近 / 逐步拉回初始机位 | 滚轮向上 / 向下 | `RelicInspector` 的 Zoom / Point |
| 使用工具 | 左键，可与右键同时按 | 清洁关 `RelicCleanLevel` 的 Scrub，拼接关 `RelicAssemblyLevel` 的 Grab |
| 重来本关 | R，或右上角按钮 | Scene_03 → `RelicGame` 的 Restart |
| 返回选关 | Esc，或右上角按钮 | `RelicGame` 的 Back |

鼠标在界面按钮上时，工具不生效。

### 2.2 流程

主菜单（`Menu`）展示待修的青铜簋、青瓷瓶，点击器物或关卡名即可进入修复（`Playing`）。完成（`Completed`）时隐藏修复界面，器物在 0.8 秒内移到 `HoldPoint` 并转正，镜头同步右移。器物留在画面左侧缓慢自转，右侧用 0.3 秒淡入结算，从完成后 1.2 秒开始。结算显示关卡名、器物类别、两小段约 150 字的文物小知识和用时，提供「下一关 / 重来 / 选关」，最后一关显示后两项。R 和 Esc 在整个展示阶段可用。重来、下一关和选关重新加载场景并直接切换机位。

### 2.3 关卡一：青铜簋 · 除尘（清洁）

| 规则 | 数值 / 说明 |
|---|---|
| 开局 | 青铜大部分表面干净。泥垢集中在一侧的纹饰凹槽、下腹到圈足的几块埋土和碗内底；浮尘落在口沿、肩部、扉棱顶等朝上面；朝下的面无脏迹 |
| 刷 | 捧起后显示写实 2D 刷子，毛尖在光标上，命中器物时显示淡淡的贴面范围环。用左键捧起后松开再按住左键刷，拖动时相邻落点连笔，背对镜头的面刷不到 |
| 刷子 | 半径 3 cm，内侧 95% 满力。满力每秒刷除泥垢 6、浮尘 12 个厚度单位。约 0.3 m/s 一笔擦净，约 0.6 m/s 快扫时厚泥会有少量残留 |
| 反馈 | 土块和灰团顺着刷动方向散开。刷子随落点靠近变大，刷动时绕毛尖轻摆，按住左键时软影收近。三种表面沿用同一层轻柔摩挲声，刷得越快声音越响，停住或松手后淡出至静音 |
| 进度 | 左上角显示「清理进度 xx%（目标 90%）」。只统计达到可见下限的泥垢和浮尘，按去掉的量除以初始总量。两层每单位厚度分别计 1 和 0.25 |
| 完成 | 去除至少 90% 后开始展示。残余脏迹在 0.4 秒内淡出，接着用 0.8 秒把暖色柔光从器底扫向口沿，扫光结束后淡入结算 |

### 2.4 关卡二：青瓷瓶 · 拼接

| 规则 | 数值 / 说明 |
|---|---|
| 开局 | 瓶子碎成 8 块：底座留在垫子上，其余 7 块摊在两侧的托盘上，保持在瓶身上的朝向 |
| 拿起 | 光标指着碎片时碎片微亮，按住左键拿起，同时把瓶子捧到 `HoldPoint` 并保持在那里。碎片跟随光标，朝向与它在瓶身上的正确朝向一致 |
| 拿着碎片转瓶 | 按住右键水平拖动，光标锁定并隐藏，碎片中心停在屏幕原位。松开右键时光标回到锁定前的位置。若先松开左键，则按锁定前的光标位置判定吸附 |
| 拼上 | 光标离缺口中心不超过屏幕高度的 10%时，碎片变绿并用约 0.1 秒滑进缺口，缺口在背面或侧面同样有效。松手装上，移出范围则滑回光标 |
| 拼上反馈 | 一声轻轻的瓷片相碰，碎片闪一下暖光后淡出。最后一片拼上时整件器物一起闪 |
| 没拼上 | 松手时碎片 0.25 秒飞回托盘原位 |
| 顺序 | 当前不限制拼装顺序 |
| 进度 / 完成 | 「已拼合 n/7 片」，全部装上即开始展示，可自由翻转 |

玩家要做的是认出碎片属于哪个缺口。转瓶用来看清缺口，不是拼上的前提。碎片手动旋转放到 R3。

---

## 3. 设计原则

- **修旧如旧，最小干预**（R2 起生效）：真实修复不追求"全新"，去掉有害的，保留历史痕迹。这是本玩法和普通清洁游戏的根本区别。
- **手感优先**：刷擦、拿起、吸附要有即时反馈（贴面范围环、高亮、变绿）。
- **所见即所得**：器物大小、碎片的正确位置、托盘位置、镜头机位都由场景和模型决定，代码不存尺寸。
- **一关一件器物，一件器物一种主工序**：先把单个机制做扎实，再组合。
- **先发现，再处理**：脏迹、裂缝、缺口应该一眼看得出在哪，玩家的乐趣来自"看到问题 → 处理掉 → 立刻看到变化"，而不是给整件器物刷漆。
- **符合真实规律**：脏迹按出土器物的规律分布（凹槽积泥、下腹埋土、碗内积土、朝上的面落灰），玩家越看越觉得"对"。

---

## 4. 技术结构

### 4.1 脚本（`Assets/Scripts/Relic/`）

| 脚本 | 职责 |
|---|---|
| `RelicGame` | 流程与计时；随状态激活 `MenuStage` 或所选关卡；通过重新加载场景实现重来、下一关、选关 |
| `RelicLevel` | 关卡名、说明、文物小知识、进度、`LevelCamera`、`ShowcaseCamera` 和检视组件；`Begin`、`Complete` 用 `Prioritize()` 切换当前虚拟相机 |
| `RelicInspector` | 捧起、自由或水平旋转与惯性、聚焦、回正、推拉和完成展示；控制检视虚拟相机与拼接光标锁定 |
| `RelicInspectorSettings` | 两关共用的检视手感配置资产，保存转速、惯性、过渡时长和滚轮推拉参数 |
| `RelicCleanLevel` | 清洁关：光标射线、笔迹、刷屑发射和完成判定。把同帧屏幕坐标、命中位置与按压状态交给刷子，按实际落点速度调节刷声 |
| `RelicBrush` | 写实 2D 刷子与系统光标切换，按命中深度换算显示大小，绕毛尖摆动并过渡软影偏移 |
| `RelicDirtMask` | 擦除、扩边、按材质下限回读统计及落点采样，驱动剩余脏迹淡出和完成扫光 |
| `RelicAssemblyLevel` | 拼接关：碎片摆上托盘、悬停、拿起并捧起瓶身、屏幕跟随与固定、吸附判定和过渡、装上或放回 |
| `RelicShard` | 单块碎片：记住在器物上的正确位置和中心，提供摆放、飞回、装上、高亮和闪光 |
| `UI/RelicHUD` | 显示主菜单、修复说明与 `RelicLevel.Progress`、延迟淡入的结算；按钮转给 `RelicGame` |
| `UI/RelicMenuHover` | 关卡按钮悬停时抬起并提亮对应器物，放大名字、提亮细线，面板隐藏时复位 |

Shader（`Assets/Art/Relic/Shaders/`）：

| Shader | 用途 |
|---|---|
| `Relic/RelicLit` | 器物和场景物件的 URP 前向 PBR；读 glTF 约定的 ORM 贴图。只有青铜簋材质开启 `_RELIC_DIRT`，叠加污垢与范围环；`_EmissionColor` 做高亮 |
| `Hidden/Relic/DirtPaint` | 只给 `RelicDirtMask` 用：Init / Paint / Dilate 三个 pass |

### 4.2 场景层级（Scene_03）

```
Main Camera            Camera + AudioListener + CinemachineBrain（默认 Cut，Late Update）
  CameraFill             与镜头同向的无阴影方向光（强度 0.15）
DeskLamp               画面外暖白聚光台灯，投射软阴影
Rim Light              冷色方向轮廓光
PostProcessVolume      全局 Volume，使用 Relic_VolumeProfile
Workbench              工作台根节点（世界 z = 1.2）
  Top                   木纹台面，5 × 5 m，顶面 y = 0
  RestorationMat        0.9 × 0.45 m 网格修复垫，中心世界坐标 (0, 0.001, -0.1)
MenuStage              仅主菜单激活
  MenuCamera              CinemachineCamera
  MenuBronzeGui / BronzeCushion
  MenuCeladonVase / VaseCushion
Level1_BronzeGui_Clean   RelicCleanLevel
  Inspector              RelicInspector，位置 (0, 0, -0.175)
    Cushion              环形软垫，外径 22 cm、高 4 cm
    Pivot                放置时旋转中心高 0.138 m
      RelicBronzeGui     prefab 实例，向下 0.10 m 落在垫子上
    HoldPoint            捧起点，本地 (0, 0.22, -0.2)，即世界 (0, 0.22, -0.375)：捧起时器物稍微移近镜头
  LevelCamera            CinemachineCamera，(0, 0.54, -1.08)，俯角 22°，FOV 32°（用户在编辑器中手调的取景）
  ShowcaseCamera         完成展示机位
  BrushDebris            世界空间刷屑根节点
    MudDebris             土块 Billboard，落到台面后缩小消失
    DustDebris            薄灰 Billboard，跟随刷动方向飘开、淡出
  ScrubAudio             2D 循环刷擦声，初始静音
Level2_CeladonVase_Assembly   RelicAssemblyLevel（默认不激活）
  Inspector              RelicInspector，位置 (0, 0, 0.1)
    Cushion              环形软垫，等比缩放到 0.75，外径 16.5 cm、高 3 cm
    Pivot                放置时旋转中心高 0.208 m
      RelicCeladonVase   prefab 实例，向下 0.18 m 落在垫子上
    HoldPoint            捧起点，世界位置 (0, 0.25, 0.1)
  LevelCamera            CinemachineCamera，(0, 0.66, -0.58)，俯角约 31.1°，看向 HoldPoint，FOV 40°
  ShowcaseCamera         完成展示机位
  Tray                   两块毡垫 MatLeft / MatRight + 7 个放碎片的点 Slot1–7
  PlaceAudio             2D 瓷片轻碰声，拼上时播放
RelicGame              RelicGame（levels 按选关顺序）
EventSystem            InputSystemUIInputModule
RelicBrush             独立 Overlay Canvas，排序 -1，由清洁关引用
RelicHUD               prefab 实例
```

运行时 `RelicGame.Awake` 先隐藏两关。主菜单使用 `MenuCamera`，选关后只激活当前关。`CinemachineBrain` 根据 `RelicCameraBlends` 混合 `LevelCamera → ShowcaseCamera`，其余切换用 Cut。关二首次激活时，`RelicInspector.Awake` 和碎片的 `RelicShard.Awake` 先于 `Begin` 执行。主菜单青铜簋直接引用 FBX 和带固定脏迹的 `RelicBronzeGuiMenu.mat`。青瓷瓶沿用 prefab，腹部 `Shard02` 放在右侧，带兽耳和衔环的碎片留在瓶上。

### 4.3 Prefab（`Assets/Prefabs/Relic/`）

| Prefab | 结构 |
|---|---|
| `RelicBronzeGui` | 根节点挂 `RelicDirtMask`；子节点 `Model` 是 `RelicBronzeGui.fbx`（导入时生成 MeshCollider） |
| `RelicBrush` | Screen Space Overlay Canvas，排序 −1，CanvasScaler 与 `RelicHUD` 相同。`Icon` 是毛尖支点，`Shadow` 在 `Image` 后方，两个 Image 均关闭射线检测 |
| `RelicCeladonVase` | 根节点下 `Shard00`–`Shard07`，各挂 `RelicShard`（`Shard00` 勾 isBase），子节点 `Model` 是对应碎片 FBX。所有碎片都在原点，拼好的样子就是正确位置 |
| `RelicHUD` | Screen Space Overlay Canvas，基准 1920 × 1080。`MenuPanel` 的透明点击区覆盖器物与关卡名，`PlayPanel` 左上显示三行说明和进度，`CompletePanel` 右侧显示结算、文物小知识与印章，「重来」「选关」在「下一关」下方并排（`SecondaryRow`），淡入完成后才接收点击 |

### 4.4 模型与材质

见 `Art.md` §2、§3。FBX 的材质通过导入设置的 Remapped Materials 指到 `Assets/Art/Relic/Materials/` 下的材质，不使用 FBX 内嵌材质。

---

## 5. 关键机制实现

### 5.1 检视（RelicInspector）

| 操作 | 实现 |
|---|---|
| 捧起 | 记住 `Pivot` 的放置位置和朝向。垫子上的器物可用左键点起，射线需命中 `Pivot` 下的碰撞体，且光标位于 UI 之外。点击只平移器物，朝向与镜头保持原样。拖动、按键、聚焦或拿起碎片均可触发同一个 0.25 秒动画，平滑移到 `HoldPoint`。首次手动翻转的角度在托起后半段逐渐应用。清洁关等捧起完成且左键松开后，才接收下一次左键作为刷擦输入 |
| 旋转 | `k = DegreesPerScreenHeight / Screen.height`。自由旋转按 `AngleAxis(-dx × k, camera.up) × AngleAxis(dy × k, camera.right) × pivot.rotation` 累乘。启用 `horizontalOnly` 的关卡在修复中只取横向输入，绕世界 Y 轴累乘。键盘转速为每秒 120° |
| 惯性 | 用最近 3 帧的拖动角度和用时估算角速度，松手后按 `exp(-dt / InertiaTime)` 衰减，低于 1°/秒清零。水平模式只记录横向拖动。正在刷或拿着碎片时立即清零，此时仍可拖动和按键旋转 |
| 转到面前 | 光标射线命中 `Pivot` 下的碰撞体才生效。清洁关镜头推至 `HoldPoint - camera.forward × FocusDistance`，用 `FromToRotation` 把命中世界法线旋向镜头。拼接关把命中法线和朝向镜头的方向投影到水平面，用其夹角绕世界 Y 轴转，机位保持原样。旋转用 Slerp，可与捧起同时进行 |
| 修复中回正 | 空格恢复放置朝向和修复机位，器物保持当前捧起状态 |
| 展示 | 完成时把 `Pivot` 平滑移到 `HoldPoint` 并转正，Brain 同步混合到展示机位。随后绕世界 Y 轴加速自转。两关均可用左键、右键或键盘自由旋转，左键需重新按下且避开按钮。滚轮仍可推拉，F 和中键停用 |
| 展示回正 | 操作结束且惯性停下后等 3 秒，保留水平朝向，平滑去除倾斜并将相机退回展示机位。空格立刻开始同一过渡，完成后重新起转 |
| 推拉 | 向上滚沿镜头到光标命中点的射线平移，没命中器物则朝旋转中心推进。命中点的屏幕位置保持在光标下。向下滚向初始机位退，剩余小于 1 mm 时吸回机位；镜头朝向和 FOV 固定 |

检视在关卡判定工具状态之后执行。`RelicInspector`（执行顺序 `-50`）在 `LateUpdate` 移动当前的 `LevelCamera` 或 `ShowcaseCamera`，随后 `CinemachineBrain`（`100`）将机位与 Lens 应用到 `Main Camera`。器物移动后同步碰撞体，下一帧清洁、拼接和聚焦使用 `Main Camera.ScreenPointToRay`，射线长度取该相机的 `farClipPlane`。以后可在圈足内或底面布置脏迹、用碗内铭文作为清理发现奖励（R2 再定）。

### 5.2 脏迹遮罩（RelicDirtMask + DirtPaint）

| 步骤 | 做法 |
|---|---|
| 遮罩 | 与模型 UV 对应的 1024² 线性 RenderTexture。R 是剩余泥垢，G 是剩余浮尘，B 标记模型表面 |
| 初始化 | Init pass 用第一套 UV 展开网格，从 `RelicBronzeGui_Dirt.png` 采样 R/G，表面像素 B 写 1。首次回读计算开局总量 |
| 擦除 | Paint pass 在 UV 空间绘制，用落点连成的世界空间胶囊算距离衰减，乘上法线朝向衰减，按各层速度用 RevSub 扣掉 R/G |
| 扩边 | Dilate pass 用 B 判断覆盖。对邻近的表面像素取 R/G 平均，向 UV 岛外扩 2 像素到显示 RT |
| 显示 | 泥土色、法线、高度与浮尘疏密用物体空间三面投影。泥垢阈值随高度图从 0.32 到 0.25，窄过渡直接从土块到青铜。浮尘低于 0.10 隐藏，0.10–0.25 淡入。泥土贴图法线强度减半，保留干土色与纹理 |
| 范围环 | `RelicDirtMask.SetBrushRing` 用现有 MaterialPropertyBlock 写入射线落点、实际刷半径和显隐。Shader 按世界距离绘制约 2 px 暖白线。仅捧起且命中时显示，悬停不透明度 0.3、按住 0.5 |
| 统计 | 有变化时每 0.1 秒发起异步回读，复制到常驻 `Color32[]`。只对 B 标记的表面按材质 `_MudVisibleMin` / `_DustVisibleMin` 过滤，再求和（R × 1 + G × 0.25）。`RemovedRatio` = 1 − 剩余量 ÷ 同规则的开局总量，开局总量为零时直接为 100% |
| 完成效果 | `RelicDirtMask` 以现有 MaterialPropertyBlock 驱动 0.4 秒透明度淡出和 0.8 秒暖色扫光。光带沿器物本地高度向上移动，结束后强度归零 |
| 落点采样 | 簋的 FBX 开启 Read/Write；用 `RaycastHit.textureCoord` 向 `SampleDirt` 查询最近一次回读的像素，估算刷屑。回读结果第 0 行对应 UV 的 v = 0 |

世界空间距离用于刷除，保证跨 UV 接缝不断笔、刷子大小与贴图密度无关。UV 落点用于估算刷屑。

清洁关从同一帧的光标位置做 UI 和器物射线检测。2D 图标在掠过器物外时也跟随光标，悬停 UI、完成或切关时恢复系统光标。

刷擦声在 `ScrubAudio` 上循环。起笔时将音量置零并随机选取样本起点。刷速取相邻落点距离除以帧时长，以 0.05 秒时间常数做指数平滑。平滑后刷速从 0.02 到 0.3 m/s 映射到 0 至 0.3 的音量上限，松手或离开器物时将刷速清零。音量用 `MoveTowards` 逼近目标，从静音到满量用时 0.06 秒，从满量到静音用时 0.15 秒。

### 5.3 碎片拼接（RelicAssemblyLevel + RelicShard）

- 正确位置：`RelicShard.Awake` 记下自己在器物根下的 localPosition / localRotation，以及渲染包围盒中心在器物根空间里的位置。
- 开局：非底座碎片挂到关卡根下（托盘碎片保持原位），朝向设为正确朝向，中心对准托盘点后抬高到底部贴住托盘。
- 拿着：在 `CinemachineBrain` 更新后，用碎片显示位置的屏幕射线与经过缺口中心、垂直于镜头方向的平面求交。碎片中心放到交点，朝向等于器物当前朝向乘以正确朝向。
- 右键：分别保存光标位置和碎片中心的屏幕位置。锁定期间用前者判定吸附，用后者显示碎片；松开右键时恢复光标，碎片从当前屏幕位置继续过渡。完成、切关或组件停用时释放光标锁定。
- 判定与反馈：缺口中心离光标 ≤ 10% 屏高即可，不判断缺口朝向。拿起时碎片用 0.1 秒滑到光标、0.15 秒转到正确朝向。碎片显示位置在光标和缺口之间用约 0.1 秒平滑过渡，判定始终使用光标坐标。
- 装上：挂回器物根，恢复记下的 local 位置和朝向。

---

## 6. 配置指南

关卡专属参数在 Scene_03 对应组件的 Inspector 里。共用的检视手感在 `Assets/Configs/RelicInspectorSettings.asset` 里。

| 想调什么 | 在哪里 | 字段 | 当前值 |
|---|---|---|---|
| 旋转中心 / 捧起点 | 各关 `Inspector` → `RelicInspector` | Pivot / Hold Point | 放置中心高 0.138 m / 0.208 m，捧起点高 0.22 m / 0.25 m（关一 / 关二） |
| 镜头机位 / 固定视野 / 裁剪面 | 各关 `LevelCamera` | Transform / Lens | FOV 关一 32°、关二 40°，Near 0.02 m、Far 20 m。初始机位下器物宽约占画面 1/3，垫子完整入画。两关均可用滚轮推近，关一也可用 F 推近 |
| 鼠标 / 按键转速 / 惯性 | `RelicInspectorSettings` 资产 | Degrees Per Screen Height / Key Rotate Speed / Inertia Time | 180°/屏高 / 120°/秒 / 0.15 秒 |
| 捧起 / 展示过渡 | 同上 | Lift Duration / Showcase Duration | 0.25 / 0.8 秒 |
| 展示自转 | 同上 | Showcase Spin Speed / Ramp / Idle Delay | 12°/秒 / 1 秒 / 3 秒 |
| 展示机位 | 各关 `ShowcaseCamera` | Transform / Lens | 关一 (0.13, 0.54, -1.08)，关二 (0.17, 0.66, -0.58)，朝向、FOV、裁剪面沿用各自 `LevelCamera` |
| 展示镜头混合 | `RelicCameraBlends.asset` | LevelCamera → ShowcaseCamera | Ease In Out，0.8 秒，其余切换 Cut |
| 主菜单机位 | `MenuStage/MenuCamera` | Transform / Lens | (0, 0.696, -1.132)，俯角 25°、FOV 32°，裁剪面 0.02–20 m；主相机背景与雾色均为 `#211B16` |
| 选关悬停 | Scene_03 → `RelicHUD` 的两个关卡按钮 → `RelicMenuHover` | Duration / Lift Height / Brightness / Glow / Label Scale / Lifted | 0.2 秒；器物抬起 0.02 m，本色乘 1.25 并加暖光 (0.14, 0.115, 0.07)，名字放大到 1.1 倍，细线不透明度到 1。另一件器物不变。平放在垫子上的碎片只变亮，不抬起 |
| 文物小知识 | 各关根节点 → `RelicLevel` | Relic Type / Relic Story | 类别一行，正文两小段约 150 字，按 568 px 宽、24 号字排 7 行。器物是同款式模型，年代写"风格"，内容只讲这一类器物的通用知识。改文案后看一下行首有没有标点 |
| 结算淡入 | `RelicHUD` | Complete Delay / Complete Fade | 1.2 / 0.3 秒，淡入完成后开始接收点击 |
| 结算暗影 | `RelicHUD` → `CompletePanel/RightShade` | RectTransform / Image | 51.3% 处由透明开始，62% 处不透明度约 0.65，约 66.9% 后保持 0.85 |
| 转到面前 / 回正时长 | 同上 | Focus Duration / Reset Duration | 0.35 / 0.3 秒 |
| 水平旋转 | 各关 `Inspector` → `RelicInspector` | Horizontal Only | 仅关二修复中启用 |
| 转到面前的距离 | 关一 `Inspector` → `RelicInspector` | Focus Distance | 0.32 m |
| 滚轮推拉 | `RelicInspectorSettings` 资产 | Zoom In Fraction / Min Zoom Distance / Zoom Out Fraction | 0.2 / 0.1 m / 0.25 |
| 台灯 | `DeskLamp` → Transform / Light | Position / Rotation / Color / Intensity / Spot Angle / Range | 位置 (0.55, 0.95, -0.75)，对准 (0, 0.15, -0.1)，高度角 43.2°；暖白 (1, 0.93, 0.82)，强度 2.5，外 / 内角 70° / 35°，范围 3 m |
| 台灯阴影 | `DeskLamp` → Light | Shadow Type / Resolution / Strength / Bias / Normal Bias | Soft Shadows / High / 0.85 / 0.02 / 0.15 |
| 轮廓光与镜头补光 | `Rim Light`、`Main Camera/CameraFill` → Transform / Light | Position / Rotation / Intensity | 轮廓光在 (0, 1, 0)，Euler (25°, 150°, 0°)，强度 0.3；镜头补光在相机本地原点、与相机同向，强度 0.15 |
| 后处理与抗锯齿 | `PostProcessVolume` → `Relic_VolumeProfile`、`Main Camera` | Tonemapping / Vignette / Color Adjustments / Anti-aliasing | Neutral；黑色暗角，强度 0.25、平滑度 0.5；曝光 0、对比度 5、饱和度 0；SMAA High |
| 远处台面压暗 | Scene_03 → Lighting → Other Settings | Fog Mode / Color / Start / End | Linear，暖深棕 `#211B16`，1.5 m / 4.5 m |
| 木台面 | `RelicWorkbench.mat` | Base Map / Tiling / Roughness / Metallic | 木纹沿 X，每 0.8 m 平铺一次，粗糙度 0.85，金属度 0 |
| 修复垫 | `RelicPropMat.mat` | Base Map / Roughness / Metallic | 整张网格贴图，粗糙度 0.8，金属度 0 |
| 软垫、托盘毛毡 | `RelicCushion.mat`、`RelicFelt.mat` | Base Color / Roughness / Metallic | 本白棉布 `#8F846F`、粗糙度 0.95；暖灰毛毡 `#4B4741`、粗糙度 1；金属度均为 0 |
| 刷子大小 / 满力范围 | `Level1_BronzeGui_Clean` → `RelicCleanLevel` | Brush Radius / Brush Core | 0.03 m / 0.95 |
| 刷除速度 | 同上 | Mud Rate / Dust Rate | 6 / 12 厚度单位每秒 |
| 完成目标 / 连笔距离 | 同上 | Complete Ratio / Max Stroke Gap | 0.9 / 0.04 m |
| 刷屑 | 清洁关 → `RelicCleanLevel` / `BrushDebris` | Mud Debris Per Unit / Dust Debris Per Unit | 12 / 4。土块 4–9 mm，沿笔迹方向约 0.3 m/s 后落到台面。灰团 15 → 40 mm，0.4–0.6 秒淡出，最高不透明度 0.30 |
| 刷擦声 | 同上 | Scrub Audio / Scrub Volume / Full Speed / Min Move Speed | `ScrubAudio` / 0.3 / 0.3 m/s / 0.02 m/s |
| 刷声平滑 / 淡入 / 淡出 | 同上 | Speed Smoothing / Scrub Attack / Scrub Release | 0.05 / 0.06 / 0.15 秒 |
| 初始脏迹 / 精度 | `RelicBronzeGui` prefab → `RelicDirtMask` | Initial Dirt / Resolution | `RelicBronzeGui_Dirt.png` / 1024 |
| 进度权重 / 统计间隔 / 淡出时长 | 同上 | Mud Weight / Dust Weight / Readback Interval / Fade Duration | 1 / 0.25 / 0.1 秒 / 0.4 秒 |
| 污垢颜色与投影 | `RelicBronzeGui.mat` | Mud Tint / Dust Color / Mud Tiling / Dust Tiling / Mud Visible Min / Dust Visible Min | `#FFF7EB` / `#C9C4B8` / 10 / 12.5 次每米 / 0.25 / 0.10。泥土取样亮度乘 1.25，法线强度 0.5 |
| 刷子表现 | `RelicBrush` prefab | World Height / Min Height / Max Height / Max Swing / Swing Time / Full Swing Speed | 0.057 m，120–200 px（按 1080 屏高），摆幅 10°、0.15 秒回正、满幅速度 600 参考像素每秒。光标离开器物时保持最后一次大小 |
| 刷子软影 | `RelicBrush` prefab | Hover Shadow Offset / Pressed Shadow Offset / Press Time / Shadow Alpha | (−14, −12) / (−4, −4) px（按 1080 屏高），0.05 秒过渡，黑色不透明度 0.30 |
| 范围环 | `RelicDirtMask.SetBrushRing` | 悬停 / 按住不透明度 | 0.30 / 0.50 |
| 完成扫光 | 青铜簋 prefab → `RelicDirtMask` | Shine Duration | 0.8 秒，脏迹淡出后开始 |
| 吸附距离 / 滑动时长 | `Level2_CeladonVase_Assembly` → `RelicAssemblyLevel` | Snap Screen Ratio / `SnapDuration` | 0.10 屏高 / 0.1 秒 |
| 拼上闪光 | 同上 | Place Color / Place Flash Duration | 暖光 (0.5, 0.4, 0.2)，0.4 秒淡出 |
| 拼上音效 | `Level2_CeladonVase_Assembly/PlaceAudio` | Volume | 0.5，音高每次随机 ±6% |
| 飞回时长 | 同上 | Return Duration | 0.25 秒 |
| 高亮颜色 | 同上 | Hover Color / Snap Color | 暖黄 / 绿 |
| 托盘位置 | `Tray/Slot1–7` | Transform | 在场景里摆，按顺序分给碎片 |
| 底座是哪块 | `RelicCeladonVase` prefab → `Shard00` → `RelicShard` | Is Base | 勾选 |

### 编辑时预览机位

- 选中本关的 `LevelCamera`，Scene 视图会显示视野框，Game 视图在编辑模式下可预览取景。
- 编辑模式可在 Hierarchy 激活要预览的关卡，或单独激活 `MenuStage`。用 `CinemachineCamera` Inspector 的 **Solo** 预览 `LevelCamera`、`ShowcaseCamera` 或 `MenuCamera`。预览展示构图时，可在播放模式完成关卡，让器物移到 `HoldPoint`。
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
| 2026-12-15 | R1.7b 只改污垢和刷子的外观，不同脏迹仍用同一把刷子；刷子由 2D 光标改为 3D 模型 | 先把清洁的观感做好，工具分工留到 R2。光照完成后 2D 图标会和场景脱节，3D 刷子受同一盏灯照射，接触感更可信 |
| 2026-12-15 | 土块和浮尘拆成两套粒子系统，颜色、尺寸和寿命改由场景配置 | 各自做出下落、停住或飘散的反馈，清洁代码只按两层去除量发射 |
| 2026-12-15 | 清洁改为"一笔刷干净"：刷子加大、刷除加快、泥垢不再分段变薄，进度只统计看得见的脏；刷子由 3D 模型改回 2D 图标 | 体验反馈：分段剥落太琐碎，没有清理的快感；3D 刷柄在弧面上必然插进器壁，模型越写实越暴露问题。写实与爽快冲突时选爽快 |
| 2026-12-15 | 刷除速度和刷子半径小幅回调；刷子由卡通图标改为写实图片，加影子、随镜头远近变大小 | 体验反馈：上一版略快；卡通描边和固定大小让刷子像界面图标，与写实场景脱节。仍用 2D 图片，避免 3D 刷柄穿进器壁 |
| 2026-12-15 | 刷半径回调至 0.03 m、泥垢 / 浮尘速率回调至 6 / 12，刷子改用随命中距离缩放的写实 2D Sprite 与软影 | 正常速度仍一笔清理，快速扫过厚泥留少量残余；统一刷具与修复台的视觉风格，同时遮挡关系由屏幕叠层处理 |
| 2026-12-15 | 界面选 B 极简，不做宣纸面板；保留红色印章 | 宣纸又亮又黄，和器物颜色接近，抢眼，也像常见的古风游戏界面 |
| 2026-12-15 | 完成后器物不放回垫子，改为在左侧慢速自转展示，结算在右侧；让位靠镜头平移，器物不挪 | 让玩家欣赏修好的器物，获得成就感；挪动器物会离开台灯照亮的位置，停在空中则随便翻转都不会穿进桌面 |
| 2026-12-15 | 接入三屏 HUD；扫光结束后淡入右侧结算；主菜单仅拆下腹部大片 | 结算与修复环节清楚分隔，保留展示时的器物细节；主菜单可以一眼看到待修复的缺口 |
| 2026-12-15 | 两关沿用同一套按键，第二关修复中只允许水平转 | 拼接时瓶身需要保持直立 |
| 2026-12-15 | 去掉"缺口必须朝向镜头"的拼接条件，只看光标离缺口的距离 | 体验反馈：除瓶口外每块只有约 40% 的角度能拼，没满足时又没有提示，感觉是随机拼不上。碎片只认自己的缺口，去掉条件不会拼错 |
| 2026-12-15 | 选关悬停改为选中的器物抬起并变亮，另一件不变 | 体验反馈：压暗另一件时，变化最明显的反而是没选的那件 |
| 2026-12-15 | 结算页加文物小知识，和结算同屏显示，不做弹窗 | 让玩家修完后了解这件器物。展示时器物在左侧慢转，正好边看边读 |

---

## 8. 注意事项与待办

| 类型 | 内容 |
|---|---|
| 已知 | 碎片 04、07 各带两小块不相连的碎屑（兽耳和衔环被切开），跟随所属碎片一起移动 |
| 渲染 | `PC_RPAsset` 由附加光阴影渲染台灯投影。环境反射直接使用场景的 Custom HDRI，无需烘焙 |
| 已知 | 青铜簋扉棱的窄侧面在慢转时会出现断续的细亮点，来自模型几何和法线，留到精修器物时处理 |
| 下一步 | 设计 R2 清洁分层与工具 |

---

## 9. 已定方案（待实现）

每项实现时由任务单（`Tasks/`）给出具体改动，完成后把本节对应内容移到 §2、§4、§5，并从本节删除。

### 9.3 R1.7 场景美术基础版

目标：看得清、有修复室的氛围、不复杂。具体资产、出图提示词和目录见 `Art.md` §3–§6。

| 项 | 做法 |
|---|---|
| 背景 | 暂缓：当前镜头俯视看不到工作台后方，远处台面由暖色线性雾压暗；镜头能看到墙时再加修复室后景图 |
