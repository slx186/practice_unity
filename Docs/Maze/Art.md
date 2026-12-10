# 迷宫逃脱 · 美术方案

> 场景：`Assets/Scenes/Scene_02.unity`
> 状态：场景为白模，火把和女鬼已接入手绘风格贴图，待 Unity 画面验收。场景采用 3D 空间和 2D 美术，墙是贴图方块，主角是竖立的 Spine。

---

## 1. 现状

| 项 | 状态 |
|---|---|
| 主角 | 沿用 Shaft 的 Spine 角色 Pirate（`Assets/Art/Characters/Heroes/Pirate`），只有侧面动画 |
| 迷宫 | 白模：墙是 3D 方块（`Prefabs/Maze/Wall.prefab`），墙顶纯色材质 `M_WallTop`，南面贴砖墙图 `Textures/T_WallFront.png`（128 × 154）；地面是一整块面片，平铺 `Textures/T_Floor.png`（128 × 128）。调色盘预览图 `Tiles/Wall_Preview.png` |
| 火把 | 火盆用手绘风格的 `T_TorchBrazier.png` 立牌，由视线和探索记忆决定显示颜色。点燃后火盆保持原色，并显示随暖光轻微跳动的 `T_TorchFlame.png` |
| 鬼怪 | 长发女鬼立牌 `T_Ghost.png`。灰白交领长袍、近黑湿长发、发缝单眼。立牌离地飘浮，`M_Ghost` 使用 `GhostSway` 让发尾和裙摆波动、下缘渐隐。地面影子用 `T_SoftShadow.png`，与女鬼一起由 `SightTint` 淡入淡出 |
| 音效 | `Assets/Audio/Maze/` 为 Pixabay 素材经剪辑与响度匹配后的五段音效 |
| 出口 | 白模：锁定时为暗红色门（`M_ExitDoorLocked`）和红光，开启时为冷青色门（`M_ExitDoor`）和冷青色引导光 |
| 界面 | MazeHUD 沿用 Shaft 的面板和按钮贴图。火把头顶的徽章使用程序绘制的圆底和圆环，锁门提示加自适应底板。文字用 Unity 内置 Arial，中文靠系统字体补字 |
| 概念图 | 未做，等基础玩法跑通后再生成 |

### 音效素材

原始文件保存在 `ArtSource/Maze/Audio/Raw/`。五段素材均使用 Pixabay Content License，输出为 44.1 kHz、16 bit WAV。

| 输出 | 原始素材 | 作者 | 处理 |
|---|---|---|---|
| `Ambience.wav` | `Ambience_catacombs.mp3` | TommasoMotteran | 立体声，首尾交叉淡化 2 秒，−30.0 LUFS |
| `GhostBreath.wav` | `GhostLoop_sobbing.mp3` | DRAGON-STUDIO | 3D 单声道，裁掉首尾静音，交叉淡化 1 秒，−24.0 LUFS |
| `Heartbeat.wav` | `Heartbeat.mp3` | DRAGON-STUDIO | 单声道，截取 0.430～1.400 秒，首尾各 5 ms 淡化，−20.5 LUFS |
| `GhostSpawn.wav` | `Spawn_wail.mp3` | DRAGON-STUDIO | 单声道，前 5 秒，4 kHz 低通，尾部淡出 1.5 秒，−28.0 LUFS |
| `CaughtHit.wav` | `Caught_lowimpact.mp3` | CoffeeBagAudioLab | 单声道，前 3 秒，尾部淡出 1 秒，−20.0 LUFS |

---

## 2. 风格基准

| 项 | 方向 |
|---|---|
| 视角 | 3/4 俯视（借鉴星露谷物语的视角）：正交相机俯角 73.301°，接近从正上方看，墙和物体能看到顶面和南面，有立体感和纵深感 |
| 画风 | **不做像素风**，手绘 / 插画质感的 2D，具体风格在概念图阶段定 |
| 氛围 | 黑暗、压抑的恐怖迷宫，靠光源（玩家自身的光、出口、已点燃的火把）制造明暗对比 |
| 光影 | 由灯光实时计算（3D 方案：角色眼睛高度的点光源 + 阴影），美术素材本身不画死明暗方向，只画固有色和体积感 |

---

## 3. 尺寸规格

| 项 | 规格 |
|---|---|
| 网格 | 地面在 XZ，+Y 朝上，北为 +Z。1 格 = 1 Unity 单位，地面贴图 128 px / 格 |
| 地面 | 128 × 128，可无缝平铺；贴图类型 Default、Wrap = Repeat |
| 墙正面 | 一张贴在墙块南面的贴图，宽 1 格。画面上显示约 1.2 格高（世界高 4，正交相机俯角使竖直高度按约 0.3 显示），白模用 128 × 154；可纵向平铺或一张整图 |
| 墙顶 | 一张贴在墙块顶面的贴图，1 × 1 格，可平铺；连成一片时不能有明显接缝 |
| 人物 / 立着的物体 | 画成正面朝向镜头的 2D 图（或 Spine），pivot 在脚底；进场景时保持单位旋转，正面朝南（−Z），沿 +Y 按高度换算缩放（见 Gameplay.md §4.1） |
| 火盆 | 288 × 352 px，立牌宽 0.9、世界高 3.67，底边贴地。URP Unlit，Alpha Clipping 阈值 0.5；`SightTint` 控制原色与记忆色，未探索时由 Decal 涂黑 |
| 火焰 | 192 × 256 px，立牌宽 0.6、世界高 2.67，底边对准盆口。URP Unlit，Alpha 混合 |
| 女鬼 | `T_Ghost.png` 为 244 × 424 px，左右各补 8 px 透明边供波动使用。立牌宽 1.13、世界高 6.6，基础上移 0.6 后浮动 ±0.5。躯干中线居中，立绘朝右，由代码镜像。`GhostSway` 双面、不受光、Alpha 混合，下缘 15% 渐隐 |
| 女鬼影子 | `T_SoftShadow.png` 为 64 × 64 px，黑色，中心透明度约 0.5，径向渐隐至边缘 0。平躺 Quad 位于 Y = 0.02，基础宽 0.9、长 0.45，随女鬼升高缩小到 0.85 倍 |
| 火把徽章 | `T_UICircle.png` 和 `T_UIRing.png` 均为 128 × 128 px。1080p 参考尺寸为圆底 64 × 64、圆环 80 × 80 |
| 光影 | 素材不画死明暗方向和投影，只画固有色和体积感；明暗、阴影由灯光实时计算 |

---

## 4. 素材清单

| 类别 | 内容 |
|---|---|
| 地面 | 石砖地面 2～4 种变体，可无缝平铺 |
| 墙 | 墙正面、墙顶（3D 方块的两个面）；正面可做 2～3 种变体（破损、苔藓）打破重复 |
| 火把 | `Assets/Art/Maze/Textures/T_TorchBrazier.png`、`Assets/Art/Maze/Textures/T_TorchFlame.png` |
| 火把徽章 | `Assets/Art/Maze/UI/T_UICircle.png`、`Assets/Art/Maze/UI/T_UIRing.png` |
| 出口 | 门或出口标志，需要暗红锁定和冷青开启两种状态 |
| 装饰 | 碎石、骨头、蛛网、墙上的污迹（打破重复感） |
| 鬼怪 | `Assets/Art/Maze/Textures/T_Ghost.png`、`T_SoftShadow.png`；材质 `M_Ghost`、`M_GhostShadow`；着色器 `Assets/Art/Maze/Shaders/GhostSway.shader` |
| 音效 | `Assets/Audio/Maze/` 下的 `Ambience.wav`、`GhostBreath.wav`、`Heartbeat.wav`、`GhostSpawn.wav`、`CaughtHit.wav` |
| 后续 | 伤害机关（玩法确定后补充） |

### 4.1 素材提示词

用内置 ImageGen 生成，均附 `Assets/Art/Characters/Heroes/Pirate/Pirate.png` 作风格参考。以下为实际选用图的提示词。

**火盆**（`ArtSource/Maze/Raw/torch_brazier_01.png`）

```text
Create one square 1024×1024 transparent PNG, game sprite, standalone subject centered with generous empty margins. Input image is the project's Pirate sprite atlas, for style only: look at the cartoon equipment and armor silhouettes with thick dark-brown hand-drawn outlines, simple flat color fills and one cel-shadow tone. Output just one coherent asset, never a sprite sheet. Transparent canvas, no text, no gradients. An UNLIT standing iron fire brazier on a short square cold gray stone pedestal. Wide shallow weathered dark iron bowl with a riveted rim, dark coals and a little gray ash. Front-on, slightly from above so only a thin sliver of the top rim and a narrow ellipse of the opening is visible. The entire object is approximately 9:11 width to height. Muted cool gray stone and rusty charcoal iron. A strong thick dark-brown perimeter and lightly wobbly ink edges, two flat tones per material, no specular highlights. Neutral lighting, no ground, no cast shadow, no fire, no glow, no smoke.
```

**火焰**（`ArtSource/Maze/Raw/torch_flame_01.png`）

```text
Create one square 1024×1024 transparent PNG, game sprite, standalone subject centered with generous empty margins. Input image is the project's Pirate sprite atlas, for style only: look at the cartoon equipment and armor silhouettes with thick dark-brown hand-drawn outlines, simple flat color fills and one cel-shadow tone. Output just one coherent asset, never a sprite sheet. Transparent canvas, no text, no gradients. One cartoon flame, front-facing, proportion 3:4, centered teardrop body with a flat-rounded lower edge and two or three attached pointed tongues. Use three flat nested cells: pale yellow core, orange middle and red-orange outer flame, around them a crisp very dark warm red-brown ink outline of substantial thickness. Clean, simple silhouettes, absolutely no glow, no gradients, no smoke, no sparks, no embers, no fuel, no ground.
```

**长发女鬼 · 寿衣式长袍**（`ArtSource/Maze/Raw/ghost_09_raw.png`，处理后为 `ghost_09.png`）

```text
Create one square 1024×1024 transparent PNG, game sprite, standalone subject centered with generous empty margins. Input image is the project's Pirate sprite atlas, for style only: look at the cartoon silhouettes with thick dark-brown hand-drawn outlines, simple flat color fills and one cel-shadow tone. Output just one coherent character, never a sprite sheet. Transparent canvas, no text, no gradients. An original female ghost in the folklore tradition of the vengeful long-haired spirit, side three-quarter view facing right, seen slightly from above. Very long straight wet black hair hangs from the top of her head to below her waist in heavy clumps, covering almost her entire face and chest; through one gap in the hair a single wide-open staring eye is visible (white eye with a tiny black pupil). Her head droops forward at an unnatural angle and her thin body leans slightly forward. She wears a loose white burial robe with a crossed collar and long wide sleeves, pale gray-white with a faint cold blue tint and a few old faded stains, the hem torn and ragged. Arms hang almost straight down close to her sides, the front hand raised slightly forward with long thin pale gray fingers. Bare pale feet with toes pointing down, floating just above the ground. The character silhouette is 1.7 times taller than it is wide (tightly measured, not counting transparent margins). The dress is visibly A-line: a substantial wide triangular shape from the narrow upper chest to the broad torn ankle hem. Its broad hem occupies 60% of the crown-to-toes height. Arms are still kept close to the body. The pale dress is the brightest shape, the black hair is one big dark vertical mass. Bold readable silhouette with large simple shapes that stay recognizable when shrunk to 120 pixels tall. Thick dark-brown outline, lightly wobbly ink edges, flat fills, one cel-shadow tone. Creepy and uncanny, no blood, no gore. Must not copy any specific film character, costume or prop. Neutral lighting, no ground, no cast shadow, no glow, no smoke.
Draw the skirt with a broad shallow bell-like drape at the lower leg, without a hoop or an ornate trim. The seam where the garment crosses diagonally over the chest remains recognizable with the hair down. Wide sleeves fall down close to the dress. On the bowed head, the eye is like a small white sliver with a dot. Visual silhouette target: stylized wide ankle hem of about 510 px by 850 px crown-to-toes, centered within a true transparent 1024 square. Paint the main hair shape jet black as a solid curtain and add one very dark slate cel-shadow. Clearly size the single white eye at 4–5 px wide when the character is scaled to 120 px tall, set in a gap between dark locks with no other visible facial features. Muted ragged pale gray-white dress with minimal fading, no tan or bloody marks. The silhouette and white dress are the focus. Hair follows gravity; neither arm reaches away from the body. No halo, no ground plane.
```

### 4.2 后期处理

原图存 `ArtSource/Maze/Raw/`（不进 Assets）。逐张检查与 Pirate 的画风、对应素材的视角，以及地面和投影是否清除。无透明背景时，火盆与女鬼可用纯品红底（#FF00FF），火焰用纯绿底（#00FF00），抠图后去色边。裁到物体边界，等比缩放并补透明像素，四周至少保留 4 px，底部留 4 px。透明像素的 RGB 统一为描边色。火盆、火焰与女鬼按 Default、Clamp、Mip Maps、双线性和 Alpha Is Transparency 导入；徽章按 Sprite Single 导入，关闭压缩和 Mip Maps。

女鬼侧身朝右，头向前垂。左右补透明像素使躯干中线落在贴图水平中心，镜像时身体保持在原位置。在 120 px 高预览中核对灰白长袍、黑发和单眼仍可辨认。

### 4.3 待做素材与优先级

现在只有火把和女鬼是正式美术，墙、地面、出口、界面还是白模，和女鬼的画风差距会越来越明显。按以下顺序替换，每项仍用内置 ImageGen 生成、附 Pirate 作风格参考，流程同 §4.2。

| 优先级 | 素材 | 现状 | 方案 | 规格 |
|---|---|---|---|---|
| 1 | **环境概念图** | 无 | 先出一张俯视角的关键画面：古墓 / 地下墓穴的石砖迷宫，冷暗的蓝灰基调，火把暖光，远处出口的冷青光，女鬼在走廊尽头。用它定下墙、地面、装饰的色板和细节密度，后面的素材都照它画 | 1920 × 1080，放 `ArtSource/Maze/Concept/` |
| 2 | **墙正面** | 128 × 154 的占位砖墙 | 手绘石砖墙，2～3 个变体（完好、破损、水渍或苔藓），底边略暗，和地面衔接 | 每张 256 × 308（宽 1 格、画面高约 1.2 格的 2 倍精度），可横向无缝拼接 |
| 3 | **墙顶** | 纯色 | 暗色石块顶面，和地面明显区分，否则俯视时墙和路分不清 | 128 × 128，四方连续 |
| 4 | **地面** | 占位石板 | 石板地面，2～4 个变体。要用变体，需先把地面改回用 Tile 刷（Gameplay.md §7 待定事项） | 128 × 128，四方连续 |
| 5 | **出口门** | 纯色门片 | 石门或铁栅门：锁定（暗红符文、锁链）和开启（门洞、冷青光）各一张 | 768 × 308（立牌宽 3、世界高 4，2 倍精度），底边贴地 |
| 6 | **装饰** | 无 | 打破重复、充当区域地标：地面污迹和裂缝（平铺贴花）、墙角蛛网、骨堆、破棺、石像（立牌）。不要血腥 | 立牌按 Gameplay.md §4.1 换算高度；贴花 128 × 128 |
| 7 | **界面** | 沿用 Shaft 的面板 | 迷宫主题的暗石面板和按钮；按键键帽图标、火把小图标（用于目标栏）；**换成带中文的字体资源**（例如可免费商用的思源黑体，SIL OFL 许可） | 面板九宫格；图标 64 × 64 |
| 8 | 女鬼第二轮 | — | 追击时发缝里那只眼睛亮红光：复用 `T_UICircle` 叠一个红色小面片，不需要新画 | — |
| 9 | 主角（待定） | Shaft 的卡通猫海盗 Pirate，拿着剑 | 和恐怖氛围有出入。可以在概念图阶段一起评估：换成提灯的人物更合理，眼睛光也能解释成灯笼。需要新的 Spine 或立牌动画，成本最高，最后决定 | — |
| 10 | 音效补充（可选） | 5 段 | 只补两个功能性反馈：点燃火把（起火声）、出口打开（石门摩擦）。不做脚步声 | 来源同现有音效（Pixabay） |

---

## 5. 定稿记录

| 日期 | 素材 | 定稿 |
|---|---|---|
| 2026-12-09 | 长发女鬼 | `ArtSource/Maze/Raw/ghost_09.png`（变体 A，交领寿衣式长袍）。原图为同目录 `ghost_09_raw.png`。由 1254 × 1254 等比裁切、保留透明边后转为 `T_Ghost.png` |

---

## 修改日志

| 日期 | 内容 |
|---|---|
| 2026-12-03 | 建立文档：确定视角与画风方向，主角沿用 Pirate |
| 2026-12-03 | M1 白模：加入地面和墙的占位贴图与 Tile，确定墙 1 × 1.5 格的规格 |
| 2026-12-04 | 墙改为 Rule Tile 自动选正面 / 墙顶，地面合并为一枚 Floor，新建调色盘 Maze_Palette |
| 2026-12-04 | 墙加高：1 × 1.5 格 → 1 × 2 格（正面 1 → 1.5 格），比人物高一截 |
| 2026-12-05 | 3D 原型：墙改为 3D 方块，墙正面 / 墙顶分开贴图，地面平铺；光影由 3D 灯光计算 |
| 2026-12-05 | M3：出口白模（青色门 + 引导光），MazeHUD 暂用 Shaft 的面板贴图 |
| 2026-12-05 | 迁移完成：删除 2D 版的墙图（1 × 2 长图）、Rule Tile 与占位贴图；尺寸规格改为 3D 方案（墙正面、墙顶分开） |
| 2026-12-07 | M4：加入深灰火盆、橙色火焰和投影暖光，出口白模增加暗红锁定状态 |
| 2026-12-07 | M4 打磨：接入火盆和火焰贴图、轻微火光跳动、环形交互徽章及锁门提示底板 |
| 2026-12-08 | M5a 加入视线内淡入淡出的半透明鬼怪白模 |
| 2026-12-09 | M5.5 迁移到 Y 朝上，更新相机俯角与竖立面片的摆放约定 |
| 2026-12-09 | M5a.2 定稿并接入交领长袍女鬼（当时用合成占位音效，M5a.3 已换成 Pixabay 素材） |
| 2026-12-09 | M5a.3 女鬼加入飘浮、裙摆波动、追击抽搐与影子；换成五段 Pixabay 音效 |
| 2026-12-10 | 新增 §4.3 待做素材与优先级；现状注明界面字体问题 |
