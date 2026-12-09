# 任务单：M5a.2 鬼的声音与压力演出（第一轮）

> 设计：Claude　执行：Codex　日期：2026-12-09
> 先读 `AGENTS.md` 和 `Docs/Maze/Gameplay.md`（§2.4、§2.6、§4、§5.5、§5.7）。只做本单列出的内容；**鬼的行为（感知、状态机、速度）一律不改**。不清楚或与现有代码冲突时停下来问。

## 0. 目标与范围

现在鬼在被看见之前没有任何存在感：出场无声，靠近无声，被抓后直接弹出面板。本轮按"**先听见 → 再感觉到 → 最后看见**"补上最影响体验的几项，体验一轮后再补次要的。

| 本轮做 | 作用 |
|---|---|
| 鬼的 3D 呼吸声（循环）+ 被发现时的尖啸 | 听得出鬼在哪个方向、有没有盯上自己 |
| 鬼出场的低鸣 | 第一个火把点燃后，玩家知道"它醒了" |
| 威胁度 → 心跳声 + 屏幕暗角 | 鬼越近、越在追，压力越大；甩掉后慢慢平复 |
| 被抓演出（新增 `Caught` 状态，1.5 秒） | 尖叫、震屏、眼睛光熄灭，黑暗中只剩鬼，然后才出失败面板 |
| 暂停时声音一起暂停 | — |
| 鬼的正式美术，按美术调整碰撞框 | 被抓演出时黑暗里剩下的那张脸要真的吓人 |

| 本轮不做（第二轮） | 
|---|
| 追击时的红眼、鬼身体漂浮、高威胁时眼睛光闪烁、被抓时镜头推近、正式音效 |

**分两步，第 1 步做完停下：**

| 步 | 内容 | 停下做什么 |
|---|---|---|
| 1 | §1.9 生成鬼的候选图（3～4 张），按 Art.md §4.2 处理后放在 `ArtSource/Maze/Raw/`，**先不接入** | 把候选图路径发给用户，用户选定一张 |
| 2 | 接入选定的图（§1.9 后半），并完成 §1.1～§1.8 的全部声音与演出 | 用户按 §4 验收 |

## 1. 改动

### 1.1 `MazeGhostBrain`：加两个事件

- `public event Action<State> StateChanged;`：`CurrentState` **真正变化**时发出，参数是新状态。所有赋值改走一个私有的 `SetState(State)`，只在值不同时发事件。注意 `EnterSearch` 在已经处于搜索时也会被调用（听到新的声音），这种情况不发。
- `public event Action Spawned;`：在 `Spawn` 末尾发出。

### 1.2 `MazeGame`：新增 `Caught` 状态与声音暂停

- 枚举改为 `{ Ready, Playing, Paused, Won, Lost, Caught }`，`Caught` **加在最后**。
- 新字段 `[Tooltip("被抓演出时长（秒），结束后进入失败")] [SerializeField, Min(0f)] private float caughtDuration = 1.5f;`。
- `OnGhostCaught` 改为 `EndRound(State.Caught)`，同时把剩余演出时长设为 `caughtDuration`。`Update` 新增 `case State.Caught`：倒计时，到 0 时 `SetState(State.Lost)`。`Caught` 期间不响应任何按键，也不计时（计时只在 `Playing` 累计，现有逻辑不变）。
- `Pause` 设置 `AudioListener.pause = true`；`Resume`、`Restart`、`OnDestroy` 设置为 `false`。
- 逐个核对读取 `MazeGame.State` 的脚本（`MazeFlowPanels`、`MazeTorchHUD`、`MazeGhostBrain`、`MazeGhostSenses`、`MazeTorchLighter` 等），确认 `Caught` 期间不显示失败面板、不显示计数和徽章、鬼和感知都不运行。需要改判断条件时停下来说明。

### 1.3 `CameraShake`：改成通用的

- `target`（`CharacterHealth`）改为可选：为空时不订阅。Tooltip 改为"受伤时自动震屏的角色，可留空，由其他脚本调用 `Shake()`"。
- 新增 `public void Shake()`，使用 Inspector 里配置的幅度和时长（现有私有的 `Shake` 改成这个公开方法）。
- 偏移方向改为相机自己的画面平面：`origin + transform.localRotation * (Vector3)Random.insideUnitCircle * strength`。Shaft 的相机是单位旋转，结果不变。迷宫相机俯角 73°，原来的写法会让竖直方向的晃动几乎看不见。
- Shaft 的场景和行为不变。

### 1.4 声音接收点

把 `AudioListener` 从 Main Camera 移到 **CameraRig**。CameraRig 在 Y = 0，跟随玩家，没有旋转，所以 3D 声音的距离按玩家位置计算，左右声道正确。Main Camera 在 19 格高的地方，放在那里的话所有声音都差不多远。

### 1.5 `MazeGhostView`（新建，`Scripts/Maze/`，挂在 MazeGhost 根节点）

负责鬼自己发出的声音。本轮只做声音，第二轮再加红眼和漂浮。

- MazeGhost 下新建子节点 **Voice**，挂两个 AudioSource，均为 3D（Spatial Blend 1）、Linear 衰减、Doppler 0、Play On Awake 关：

  | AudioSource | 剪辑 | 设置 |
  |---|---|---|
  | Breath | `GhostBreath` | Loop 开，Min 2，Max 12 |
  | Cry | 无（代码播放） | Min 2，Max 20（尖啸能从更远处听到） |

- 字段：

  | 字段 | 默认值 | 说明 |
  |---|---|---|
  | `game` | 场景引用 | 和 `MazeGhostBrain.game` 一样，在场景实例上覆盖 |
  | `breath`、`cry` | prefab 内引用 | 上面两个 AudioSource |
  | `shriek` | `GhostShriek` | 被发现时的尖啸 |
  | `roamVolume` / `pursuitVolume` | 0.5 / 1 | 呼吸声音量：游荡和搜索 / 追击和追踪 |
  | `roamPitch` / `pursuitPitch` | 1 / 1.2 | 呼吸声音调，追的时候更急 |
  | `blendTime` | 0.5 秒 | 音量和音调过渡时间 |
  | `shriekCooldown` | 8 秒 | 两次尖啸的最短间隔 |

- 行为：
  - `OnEnable` 开始播放呼吸声；`StateChanged` 时切换音量和音调的目标值。
  - 从 Roam 或 Search 进入 Chase，并且过了冷却时间时，`cry.PlayOneShot(shriek)`。Track → Chase 不叫，那只是拐角处重新看见。
  - `game.Current` 为 `Won` 时，呼吸声在 1 秒内淡出；`Caught` 和 `Lost` 时继续呼吸（被抓后黑暗里还能听到它）。
- `[RequireComponent(typeof(MazeGhostBrain))]`，在 `Awake` 里取 Brain。

### 1.6 `MazeDread`（新建，`Scripts/Maze/`，场景里新建同名物体）

负责玩家这一侧的恐怖表现。**主角眼睛光的亮度和暗角只由这个组件改**，避免多个脚本抢着改。

**引用**：`game`、`ghost`（`MazeGhostBrain`）、`player`（MazePlayer 的 Transform）、`volume`（场景的 PostProcessVolume）、`eye`（主角的 EyeLight）、`shake`（Main Camera 上的 `CameraShake`）、`heartbeat`、`stinger`（本物体上的两个 2D AudioSource：Spatial Blend 0，Play On Awake 关；heartbeat 打开 Loop，剪辑为 `Heartbeat`）。

**威胁度**（0～1）每帧计算：

| 情况 | 目标值 |
|---|---|
| 鬼没有激活（`ghost.gameObject.activeInHierarchy` 为 false） | 0 |
| 游荡或搜索 | `roamMax × 接近度`，`roamMax` = 0.5 |
| 追击或追踪 | `Lerp(pursuitMin, 1, 接近度)`，`pursuitMin` = 0.6 |

- 接近度 = `1 − Clamp01(水平直线距离 / dreadRange)`，`dreadRange` = 10。距离用 `Planar`，穿墙也算，表示"感觉到它在附近"。
- 实际值向目标值靠近：上升用 `riseTime`（0.5 秒），下降用 `fallTime`（2.5 秒）。
- 只在 `Playing` 时更新。`Paused` 保持不变；`Won` 时目标为 0；`Caught` 和 `Lost` 时交给被抓演出处理。

**随威胁度变化的表现**：

| 表现 | 规则 | 字段与默认值 |
|---|---|---|
| 心跳声 | 威胁度低于 `heartbeatThreshold` 时音量为 0；从阈值到 1，音量 0 → 1，音调 `heartbeatPitch.x` → `.y`（音调同时决定节奏快慢） | `heartbeatThreshold` 0.15，`heartbeatPitch` (0.8, 1.5) |
| 暗角强度 | 基础强度（运行开始时从 profile 读取）+ 威胁度 × `vignetteBoost` | `vignetteBoost` 0.25 |
| 暗角颜色 | 追击和追踪时，0.5 秒内从基础颜色（从 profile 读取）过渡到 `pursuitTint`；不追时过渡回去 | `pursuitTint` (0.35, 0, 0) |

**鬼出场**：`ghost.Spawned` 时执行 `stinger.PlayOneShot(spawnCue)`。

**被抓演出**（`game.StateChanged` 进入 `Caught` 时触发一次）：
1. 播放 `stinger.PlayOneShot(caughtScream)`，调用 `shake.Shake()`，心跳立即停止。
2. 眼睛光亮度在 `blackoutTime`（0.3 秒）内降到 0。原亮度在 `Awake` 时记下。
3. 暗角在同样时间内变到 `caughtVignette` 强度（0.6）和 `caughtTint` 颜色（0.5, 0, 0）。
4. `Lost` 状态保持这个画面，失败面板盖在上面。重开会重新加载场景，不需要还原。

**Volume**：一定要用 `volume.profile`（运行时实例），**不要用 `sharedProfile`**，否则运行时改的数值会写回资产文件。

### 1.7 场景和资源

| 项 | 内容 |
|---|---|
| `Maze_VolumeProfile.asset` | 新增 URP **Vignette** override：Intensity 0.2、Color 黑、Smoothness 0.4，三项都勾选覆盖。基础画面会多一点暗角，这是预期效果 |
| Main Camera | 加 `CameraShake`：target 留空，幅度 0.3，时长 0.5 |
| CameraRig | 加 `AudioListener`（从 Main Camera 移过来） |
| 场景物体 `MazeDread` | 挂 `MazeDread` 和两个 AudioSource，按 §1.6 填好引用 |
| MazeGhost 场景实例 | 覆盖 `MazeGhostView.game` |
| `MazeGame` | `caughtDuration` 1.5 |

新增组件的 fileID 用新号码，不要沿用已有组件的（见 `Gameplay.md` §8）。

### 1.8 占位音效

用仓库外的临时脚本合成，用完删除。单声道，44.1 kHz，16 bit，峰值 −3 dB，放在 `Assets/Audio/Maze/`：

| 文件 | 时长 | 做法 |
|---|---|---|
| `GhostBreath.wav` | 约 4 秒，**首尾无缝循环** | 低通噪声（约 400 Hz），一吸一呼两段缓慢的音量起伏，叠一点很低的嗡鸣 |
| `GhostShriek.wav` | 约 0.8 秒 | 音调快速上滑的刺耳带噪声的尖叫，起音快，尾部短衰减 |
| `GhostSpawn.wav` | 约 3 秒 | 约 55 Hz 的低沉长鸣，加轻微拍频颤动，缓慢淡出，像远处传来 |
| `Heartbeat.wav` | **正好 1.0 秒**，无缝循环 | 一次"扑通-扑通"（两下低频闷响，间隔约 0.25 秒），其余为静音。音调为 1 时是每分钟 60 下 |
| `CaughtScream.wav` | 约 1.2 秒 | 刺耳噪声爆发，叠音调下滑的尖叫，最后突然切断 |

### 1.9 鬼的美术

**形象**：瘦高、披着破旧白布的身影，没有脚，布的下摆碎成布条向下飘散、末端渐隐。布上有两个黑洞般的眼睛和一张竖长的黑色嘴洞，双臂（破布袖子）垂到膝下，露出细长的手指，身体略微前倾。冷灰白色调，画风与 Pirate 一致：粗深棕描边、平涂、一层赛璐璐阴影。卡通但让人不安，不要血腥。

**规格**（按火盆的换算：宽 320 px/格，高 96 px/世界单位）：

| 项 | 值 |
|---|---|
| 成品贴图 | 352 × 424 px，透明底，底部留 4 px |
| 立牌 | Body 缩放 (1.1, 4.4, 1)，位置 (0, 2.2, 0)，单位旋转，底边贴地 |
| 显示高度 | 约 1.3 格，应明显高于主角。用主角 Spine 的包围盒核对，鬼的显示高度在主角的 1.2～1.5 倍之间；超出这个范围停下来问 |

**第 1 步：生成候选图**。用内置 ImageGen，附 `Assets/Art/Characters/Heroes/Pirate/Pirate.png` 作为风格参考，生成 3～4 张，提示词以下面这段为基础：

```text
Create one square 1024×1024 transparent PNG, game sprite, standalone subject centered with generous empty margins. Input image is the project's Pirate sprite atlas, for style only: look at the cartoon silhouettes with thick dark-brown hand-drawn outlines, simple flat color fills and one cel-shadow tone. Output just one coherent character, never a sprite sheet. Transparent canvas, no text, no gradients. A tall, thin, unsettling ghost draped in a tattered pale gray-white sheet. No legs or feet: the hem of the sheet breaks into ragged hanging strips that taper off at the bottom. Two empty pitch-black hollow eyes and one tall narrow black hollow mouth on the sheet. Long sleeve-like arms of torn cloth hang down to knee height, ending in thin elongated pale fingers. Body leaning slightly forward, facing the viewer, front-on and slightly from above. The whole figure is approximately 5:6 width to height including the arms. Cool desaturated gray-white cloth with a faint blue tint, one flat shadow tone. Strong thick dark-brown perimeter, lightly wobbly ink edges. Creepy but cartoon, no blood, no gore. Neutral lighting, no ground, no cast shadow, no glow, no smoke.
```

按 `Art.md` §4.2 检查和处理：画风、视角、5:6 比例、没有地面和投影；工具出不了透明底时用纯品红底抠图。原图和处理后的候选图都放在 `ArtSource/Maze/Raw/`，命名 `ghost_01.png`…，**然后停下**，把路径发给用户。

**第 2 步：接入用户选定的图**：

| 项 | 内容 |
|---|---|
| 贴图 | `Assets/Art/Maze/Textures/T_Ghost.png`，导入设置同火盆（Default、Clamp、Mip Maps、双线性、Alpha Is Transparency） |
| 材质 | 新建 `M_Ghost`：URP Unlit、Transparent、Alpha 混合，Base Map 为 `T_Ghost`。Body 改用它，关闭投影和接收阴影 |
| 旧材质 | 确认没有其他引用后删除 `M_GhostPlaceholder`（连同 .meta） |
| SightTint | 视线内颜色 (1, 1, 1, 0.92)，记忆色 (1, 1, 1, 0)，渐变时间保持 0.2 |
| 身体碰撞框 | 胶囊的长度和半径**不变**（影响能否通过走廊，属于玩法数值），中心从 (0, 0.5, 0.11) 改为 (0, 0.5, 0)。0.11 是主角立绘的脚底偏移，鬼没有脚，按自己的图居中 |
| CatchZone | 半径 0.45 不变（抓人距离是玩法数值） |

## 2. 文档

| 文件 | 章节 | 改什么 |
|---|---|---|
| `Gameplay.md` | 里程碑表 | 加一行 M5a.2：鬼的声音与压力演出（第一轮） |
| | §2.4 | 流程加入"被抓 → 1.5 秒演出 → 失败面板"，演出期间不能重开 |
| | §2.6 | 新增"#### 存在感与压力"小节：本单 §0 的设计思路，以及声音、威胁度、被抓演出的规则和数值 |
| | §4.2 | 新增 `MazeGhostView`、`MazeDread`；`CameraShake` 改为"通用震屏，可绑定受伤事件，也可由脚本调用 `Shake()`" |
| | §4.5 | 场景层级：`MazeDread` 物体、CameraRig 上的 AudioListener、Main Camera 上的 CameraShake、MazeGhost 的 Voice 节点 |
| | §4.6 | 数值放在哪：鬼的声音 → MazeGhostView；威胁度、心跳、暗角、被抓演出 → MazeDread；演出时长 → MazeGame；震屏 → Main Camera 的 CameraShake |
| | §5.5 | 状态里加入 `Caught`；暂停时 `AudioListener.pause` |
| | §5 | 新增一节"声音与压力"：实现要点，包括只能用 `volume.profile` |
| | §6 | 加决策记录：①"声音穿墙、威胁度按直线距离" → 恐怖感来自"感觉到它在附近"，也提前给玩家反应时间；②"被抓后先演出 1.5 秒" → 给失败一个有分量的瞬间，`Caught` 状态防止演出中误按重开；③"AudioListener 放在 CameraRig" → 原因见 §1.4 |
| | §8 | 待办加"鬼第二轮：红眼、漂浮、眼睛光闪烁、被抓推镜、正式音效" |
| | §4.5 MazeGhost prefab 表 | Body 改为 `M_Ghost` 及新的缩放和位置；碰撞框中心改为 (0, 0.5, 0)，并注明"按鬼自己的图居中，不再沿用主角的" |
| `Art.md` | 现状 | 鬼怪行改为正式立牌 `T_Ghost.png`；加一行"音效：`Assets/Audio/Maze/*.wav` 为合成占位音（鬼的呼吸、尖啸、出场、心跳、被抓）" |
| | §3 尺寸规格 | 加鬼的规格（352 × 424 px，立牌 1.1 × 4.4，底边贴地） |
| | §4 素材清单、§4.1 提示词 | 鬼改为实际文件；把**最终选用那张图**实际用的提示词写进 §4.1 |
| | §5 定稿记录、修改日志 | 记录鬼的定稿和日期 |

`Docs/Shaft/` 不需要改：Shaft 的震屏行为不变。

## 3. 自检

- [ ] 编译无错误；本次新写的脚本没有警告
- [ ] 场景里只有一个 AudioListener，在 CameraRig 上
- [ ] 运行后 `Maze_VolumeProfile.asset` 文件内容没有变化（证明改的是实例）
- [ ] Shaft（Scene_01）受伤时仍会震屏
- [ ] 新增的 fileID 不和已有组件重复
- [ ] 两段循环音首尾无爆音

## 4. 验收（用户在 Unity 里）

| 项 | 预期 |
|---|---|
| 鬼的样子 | 视线内淡入，比主角高一截，底边贴地；离开视线就消失 |
| 鬼出场 | 点燃第一个火把后听到一声远处的低鸣 |
| 方向感 | 鬼在附近游荡时，隔着墙能听到呼吸声，能分辨左右，越近越响 |
| 被发现 | 鬼看到你时，从它的方向传来尖啸，心跳快速变响变快，暗角收紧并泛红 |
| 甩掉 | 甩掉后心跳和暗角在几秒内慢慢平复 |
| 被抓 | 尖叫、震屏，光熄灭后只剩鬼，约 1.5 秒后出现失败面板；演出中按 R 无效 |
| 暂停 | 所有声音停止，继续后恢复 |
| 逃出成功 | 鬼的呼吸声淡出，心跳和暗角消退 |

体验后告诉我哪里太强或太弱，数值都在 §4.6 列出的组件上，可以直接调。

## 完成记录

（执行者填写：日期、与任务单不一致的地方）
