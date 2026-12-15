# 文物修复 · 美术与音效

> 状态：**原型阶段**。器物用现成模型，修复台已接入暖白台灯、木纹台面、网格修复垫和环形软垫，清洁关使用随刷速变化的轻柔摩挲声。基础版美术在 R1.7 做（`Gameplay.md` §9.3）。
> 分工：美术方向、规格和提示词由 Claude 定；出图用 GPT（提示词见 §6），建模、处理和接入由 Codex 照任务单做。

## 1. 现状

| 内容 | 状态 | 资源 |
|---|---|---|
| 青铜簋 | 已接入，用于清洁关 | `Assets/Art/Relic/Models/Relics/RelicBronzeGui.fbx` + 3 张基础贴图 |
| 青瓷瓶（8 块碎片） | 已接入，用于拼接关 | `Assets/Art/Relic/Models/Relics/RelicCeladonVase_Shard00–07.fbx` + 3 张基础贴图 |
| 碎片断面 | 纯色素胎色 | `RelicShardEdge.mat` |
| 工作台 | 横向木纹台面，近处铺网格修复垫，远处渐入暖暗色 | `RelicWorkbench.mat`、`RelicPropMat.mat` |
| 软垫 | 带几何缝线的本白棉布环形软垫，拼接关缩放为 0.75 倍 | `RelicPropCushion.fbx`、`RelicCushion.mat` |
| 托盘毡垫 | 拼接关两片暖灰毛毡托盘 | `RelicFelt.mat` |
| 脏迹 | 青铜簋上是明亮暖黄土和有疏密的白灰。刷过后直接露出青铜，完成时器底到口沿扫过一道暖光 | `RelicBronzeGui_Dirt.png`、`RelicMud_*.png`、`RelicDust_Grain.png` |
| 软毛刷与刷屑 | 写实 2D 刷子的毛尖跟随光标，大小随落点深度变化，按下时软影收近；土块和灰团顺着笔迹方向飞出 | `RelicUIBrush.png`、`RelicUIBrushShadow.png`、`RelicDebris_*.png` |
| 照明 | 暖白台灯软阴影、冷色轮廓光、镜头补光、三色环境光和摄影棚 HDRI 反射，启用 Neutral 色调映射与轻暗角 | `Scene_03`、`Relic_VolumeProfile.asset`、`RelicEnvStudio.hdr` |
| 界面 | B 极简。主菜单展示两件待修器物，修复中显示三行说明和进度，完成后左侧展示器物、右侧显示结算、文物小知识与朱红印章 | `RelicHUD.prefab`、`MenuStage` |
| 音效 | 清洁关单层循环摩挲声，音量随刷速变化；拼接关拼上时的瓷片轻碰声 | `Assets/Audio/Relic/RelicScrub.wav`、`RelicPlace.wav` |

## 2. 视觉方向

**一句话**：安静、明亮的文保修复室，视线集中在工作台上，器物是画面里最清楚、最有质感的东西。

| 原则 | 说明 |
|---|---|
| 主体最亮最清楚 | 器物处在台灯光的中心；背景低饱和、虚化、偏暗，不抢视线 |
| 冷暖对比 | 台灯暖白（约 4000 K）照主体；窗外日光偏冷，只在背景和器物边缘出现 |
| 写实但柔和 | 材质写实（木纹、毛毡、青铜、青釉），光线柔和，不追求照片级细节 |
| 能看清"问题" | 脏迹、裂缝、缺口和器物本色要有明显反差，玩法可读性优先于氛围 |
| 资产从简 | 能用 2D 就用 2D（背景、台面纹理、界面、图标），只有会转动、要从多角度看的东西才建 3D |

**色板（基础版）**

| 部分 | 颜色 |
|---|---|
| 木台面 | 浅胡桃色 `#8A6A4A` |
| 修复垫 | 灰绿色 `#5F7466`，刻度线浅米色 |
| 软垫棉布 | 本白 `#8F846F` |
| 托盘毛毡 | 暖灰 `#4B4741` |
| 背景墙 | 暖米白 `#CFC6B5`（虚化压暗后约 `#6E665A`） |
| 界面 | 无底图，暖白文字 `#E8DDC6` 加淡暗影，印章红 `#A63A2B` 是唯一亮色 |
| 泥垢 | 暖黄土，受光处约 `#A88A5C` |
| 浮尘 | 浅暖灰 `#C9C4B8` |

## 3. 目录规划

| 目录 | 放什么 | 命名 |
|---|---|---|
| `ArtSource/Relic/Concept/` | 概念图、氛围图（GPT 原图） | `concept_<内容>_01.png` |
| `ArtSource/Relic/Raw/` | 2D 素材的 GPT 原图（未处理） | `<资产名>_01.png` |
| `ArtSource/Relic/Preview/` | Blender 预览渲染（脏迹分布、模型检查） | `<资产名>_<视角>.png` |
| `Assets/Art/Relic/Models/Relics/` | 器物 FBX | `Relic<器物>.fbx`、`Relic<器物>_ShardNN.fbx` |
| `Assets/Art/Relic/Models/Props/` | 场景道具 FBX（软垫等） | `RelicProp<名称>.fbx` |
| `Assets/Art/Relic/Textures/Relics/` | 器物贴图 | `Relic<器物>_<Albedo / ORM / Normal / Dirt>.png` |
| `Assets/Art/Relic/Textures/Props/` | 道具与场景贴图 | `RelicProp<名称>_<类型>.png` |
| `Assets/Art/Relic/Textures/Environment/` | HDRI、背景图 | `RelicEnv<名称>.<hdr / png>` |
| `Assets/Art/Relic/Materials/` | 材质 | 软垫用 `RelicCushion.mat`，器物材质与资产同名 |
| `Assets/Art/Relic/Shaders/` | Shader | `Relic<用途>.shader` |
| `Assets/Art/Relic/UI/` | 界面贴图、工具图标 | `RelicUI<名称>.png` |
| `Assets/Art/Relic/Fonts/` | 字体及许可证文本 | 原文件名 |
| `Assets/Audio/Relic/` | 音效 | `Relic<名称>.wav` |

## 4. 模型来源与处理

源文件在仓库外：`D:\02 Work\Business\Museum_3D\`（`02_青铜簋`、`03_青瓷瓶` 的 `model/*_final.blend`，约 9 万面、4K 贴图，封闭网格）。玉琮（`01_玉琮`）暂未使用。

处理在 Blender 5.0 后台完成，脚本用完已删除，参数记在这里：

| 步骤 | 青铜簋 | 青瓷瓶 |
|---|---|---|
| 缩放到真实尺寸 | 口径 0.28 m（高 0.20 m） | 高 0.36 m（腹径 0.18 m） |
| 原点 | 底面中心 | 底面中心 |
| 切碎 | — | 8 个种子点的 Voronoi 凸胞与瓶身做布尔相交（Exact）：底座 1 块 (0, 0, 0)；腹部 3 块，半径 0.10 m、高 0.13 m、方位 30° / 150° / 270°；肩部 3 块，半径 0.09 m、高 0.21 m、方位 90° / 210° / 330°；瓶颈连口 1 块 (0, 0, 0.34)。断面用材质 `RelicShardEdge` |
| 导出 | FBX，前 -Z 上 Y，Apply Transform，单位米 | 每块单独一个 FBX，都留在原点（拼好的位置） |
| 贴图 | 4K 缩到 2048：`_Albedo`（sRGB）、`_ORM`（线性，G = 粗糙度，B = 金属度）、`_Normal`（法线贴图） | 同左 |

Unity 导入设置：Scale Factor 1、Use File Scale、生成碰撞体（MeshCollider）、Remapped Materials 指向 `Assets/Art/Relic/Materials/` 下的同名材质。

器物和场景表面使用 `Relic/RelicLit`（见 `Gameplay.md` §4.1）。刷屑 Billboard 使用 URP Particles/Unlit。

## 5. 资产清单

### 5.1 R1.5 清洁玩法重做

| 资产 | 形式 | 制作 | 规格 |
|---|---|---|---|
| 青铜簋脏迹贴图 `RelicBronzeGui_Dirt.png` | 贴图 | Blender 5.0 后台读取 FBX 第一套 UV 和模型表面，按三角形重心坐标写入贴图 | 2048²，8 bit RGB，线性，R = 泥垢厚度，G = 浮尘厚度，B = 0。UV 岛外扩 16 px。Unity 使用双线性、Clamp、关闭 Mip Maps 和 sRGB，PC 使用 BC7 |
| 刷擦声 `RelicScrub.wav` | 音效 | NumPy / SciPy，固定种子 160611。对白噪声积分得到布朗噪声，串联二阶 Butterworth 高通 150 Hz 与低通 1.2 kHz，再用 0.5–2 Hz 平滑随机振幅调制，深度 ±15% | 生成 3.3 秒，最后 0.3 秒等功率交叉淡入开头，保留 3 秒循环。单声道 44.1 kHz / 16 bit PCM，RMS −24.00 dBFS，峰值 −12.32 dBFS |
| 瓷片轻碰声 `RelicPlace.wav` | 音效 | NumPy，固定种子 7。1480 / 2350 / 3870 / 5600 Hz 四个衰减正弦（衰减 38–10 毫秒）加极短噪声和 310 Hz 低频，21 毫秒后叠加一次 0.38 倍的二次轻碰 | 0.3 秒，单声道 44.1 kHz / 16 bit PCM，峰值 −6 dBFS |

**青铜簋脏迹生成参数**

高度占比 `h` 从底面 0 到口沿 1，`nz` 为表面法线朝上的分量。以 Blender −Y 侧为埋土侧。物体空间三维噪声的尺度和种子为 10 cm / 71、5 cm / 113、2.8 cm / 31、浮尘 10.5 cm / 211。

| 区域 | 参数 |
|---|---|
| 纹饰凹槽 | 本体 AO 半径 1 cm，每顶点取 48 条余弦半球射线，沿法线偏移 0.17 mm，遮挡按距离衰减。凹陷程度平滑阈值 0.010–0.073。用 10 cm 噪声叠加 −Y 方向偏置（最大 ±0.19）选簇，阈值 0.528–0.655，`nz = 0.29–0.40` 渐隐 |
| 下腹到圈足 | 两块偏 −Y，一块较小的偏 +Y。中心方位角 −132°、−32°、107°，从 Blender +X 朝 +Y 计，弧长半宽由下向上分别从 6.8 缩至 4.9 cm、5.5 缩至 4.4 cm、4.1 缩至 2.4 cm。上缘基准高 11.7 / 10.7 / 7.4 cm，侧缘过渡 1.5 cm、上缘 1.8 cm，均受 10 cm 和 5 cm 噪声扰动。前两块局部延伸至低处纹饰，按 AO 0.015–0.14 在凸起处减薄 |
| 碗内底 | 向上可从碗口看到，`h < 0.40`、`nz > 0.30`。主片中心 (−0.6, −1.0) cm，基准半径 7.7 cm，以 5 cm 噪声径向扰动 ±1.5 cm，边缘渐变 1.2 cm。主片内部厚度 0.5–1.0，厚区偏向 (−3.5, −2.8) cm，叠加 5 cm 和 2.8 cm 噪声。主片沿用通过分布验收的底图，旧泥点区域在极坐标下插值过渡。种子 642 从 3–6 个中抽取 3 个泥点，中心依次为 (2.1, 8.6)、(−8.7, 3.6)、(9.2, 1.4) cm，直径 1.0、1.8、1.5 cm，厚度 0.48、0.69、0.89。轮廓各自旋转并调整长宽比，用尺度为半径 75% 的空间噪声（种子 603–605）扰动 |
| 浮尘与底面 | 浮尘从 `nz = 0.40–0.423` 渐入。口沿层在 `h = 0.915–0.950`、半径 10.2–11.2 cm 渐入，弧段中心 −20° / 143°，半宽 85° / 17°；边缘距离叠加尺度 3.6 cm（种子 481）和 1.6 cm（种子 512）的平滑空间噪声，跨 1.6 cm 渐变。厚度也由这两组噪声调制。其余表面保留底图浮尘，泥垢处不叠浮尘。两层在 `nz < -0.30` 时均为零 |

脏迹分布的四个参考视角和通道图存于 `ArtSource/Relic/Preview/`，分布预览的文件名均带 `_v3`。

在 1,178,242 个模型 UV 表面像素上统计，泥垢 > 0.2 占 **18.46%**，浮尘 > 0.2 占 **10.68%**，两层均 < 0.05 占 **68.39%**。外壁有 3 块埋土，碗内底有 1 片积土和 3 个不同形状的散落泥点。外壁凹槽泥垢保留约 39% 覆盖。以 `h > 0.955`、`nz > 0.55`、半径 > 10.6 cm 的口沿顶面计，浮尘覆盖 **58.76%**。

### 5.2 R1.7 基础美术

| 资产 | 形式 | 制作 | 规格 |
|---|---|---|---|
| 风格概念图 | 2D 参考 | GPT（§6.1） | 16:9，只用来定调，不进游戏 |
| 修复室后景 `RelicEnvBackdrop.png` | 2D | GPT（§6.2） | **暂缓**：当前镜头俯视，画面里看不到工作台后方，等镜头能看到墙时再做。规格：2560 × 1440，放在工作台后方约 1.5 m 的面片上，略虚化 |
| 木台面纹理 `RelicPropWood_Albedo.png` | 2D | **已接入**，GPT（§6.3） | 1024²，四方连续，补齐第六道板缝，平均色 `#8A6A4A` |
| 修复垫 `RelicPropMat_Albedo.png` | 2D | **已接入**，GPT（§6.4） | 2048 × 1024，底色 `#5F7466`，40 列网格；铺在台面上 0.9 × 0.45 m 的面片 |
| 环形软垫 `RelicPropCushion.fbx` | 3D | **已接入**，Blender 5.0 | 外径 22 cm、内径 10 cm、高 4 cm，底面中心原点，2816 三角面；拼接关 0.75 倍 |
| 泥土 PBR 贴图 `RelicMud_Albedo / _Normal / _Height.png` | 贴图 | **已接入**，Poly Haven Brown Mud Dry，Rob Tuytel（CC0） | 1K；OpenGL 法线，灰度高度拉满对比；三面投影每 10 cm 重复一次。 [来源](https://polyhaven.com/a/brown_mud_dry) |
| 浮尘颗粒 `RelicDust_Grain.png` | 贴图 | **已接入**，程序叠加低频疏密、细颗粒 | 512²、线性灰度、四方连续；每 8 cm 重复一次 |
| 写实刷子 `RelicUIBrush.png` / `RelicUIBrushShadow.png` | 2D Sprite | **已接入**，ImageGen 照片风格三选一（§6.5） | 512² 透明底，暖光来自右上方，毛亮处约 `#CFC3A8`。软影由同尺寸 alpha 轮廓模糊约 3% 得到 |
| 碎屑颗粒 `RelicDebris_Mud.png` / `RelicDebris_Dust.png` | 贴图 | **已接入**，土块在 Blender 用 Brown Mud Dry 渲染，烟团由程序生成 | 土块 256²、2 × 2 图集，粒径 4–9 mm；烟团 128²，粒径 15 → 40 mm，最高不透明度 0.30；均为透明底 |
| 反射用 HDRI `RelicEnvStudio.hdr` | 环境 | **已接入**，Poly Haven Studio Small 08（CC0） | 1K 经纬图，Unity 导入为 Cubemap |
| 渐变暗影、线条与进度条、印章 `RelicUIShade / Bar / Seal.png` | 2D | **已接入**，程序生成 | 1024 × 16 / 16 × 16 / 256²；Sprite，Clamp，关 Mip Map |
| 中文字体 | 字体 | **已接入**，霞鹜文楷 Lite v1.530 Medium（OFL 许可） | `Fonts/` 含原版字体与 `OFL.txt`；所有界面 `Text` 共用 Dynamic 字体 |

R1.7 分三张任务单：R1.7a 光照与环境（台灯、环境光与反射、后处理、木台面、修复垫、软垫），R1.7b 污垢与刷子，R1.7c 界面。台灯不建模：只放一盏画面外的聚光灯。不再使用转台（检视改为捧起自由旋转，见 `Gameplay.md` §9.2），器物开局放在环形软垫上，完成后在捧起高度自转展示。主菜单加全屏暗影 0.35 和底部 20% 高的渐变暗影（峰值 0.6）。修复中左侧暗影宽 700 px、峰值 0.35。结算暗影从画面 50% 起，62% 处约 0.6，右缘 0.85。清洁关使用带软影的写实 2D 刷子，其他工具随 R2 扩充。

## 6. 出图提示词（GPT）

通用要求：每张图单独一个对话；先检查比例、透视、有没有文字和水印，合格后再处理。原图存 `ArtSource/Relic/Concept/` 或 `Raw/`。

### 6.1 风格概念图

```text
Wide 16:9 concept art for a calm, realistic restoration game. First-person view of a conservator seated at a workbench in a modern Chinese museum conservation lab. Center of frame: an ancient Chinese bronze gui vessel with green-brown patina rests on a ring-shaped padded cloth cushion, partly covered in patches of yellow-brown excavation soil. On the light walnut wooden tabletop: a gray-green self-healing restoration mat with faint measuring grid, a neat tray of fine tools (soft brushes, bamboo picks, scalpels, cotton swabs). A warm white articulated desk lamp just outside the frame lights the vessel from upper right, soft shadows. Background softly out of focus: wooden specimen cabinets, labeled storage boxes, a tall window with cool diffused daylight. Quiet, focused, clean, slightly warm mood. Muted desaturated background, the vessel is the brightest and sharpest element. Realistic but soft painterly rendering, no people, no hands, no text, no watermark.
```

### 6.2 修复室后景

```text
Wide 16:9 background plate, 2560x1440, for a game. The back wall of a quiet Chinese museum conservation lab, seen from a seated eye level, slightly out of focus as if behind a workbench. Wooden specimen cabinets with small drawers, open shelves with labeled cardboard archive boxes and wrapped objects, a tall window on the right with cool soft daylight and a sheer curtain, warm beige plaster walls. No table or objects in the foreground, the lower 20% of the image is a plain dark wall base. Calm, uncluttered, low saturation, soft lighting, realistic. No people, no text, no readable labels, no watermark.
```

### 6.3 木台面纹理

```text
Seamless tileable texture, square 1:1, top-down orthographic view of a light walnut wooden workbench surface made of long planks. Fine straight grain running horizontally from left to right, very subtle wear and a few faint tool marks, matte oiled finish. Evenly distributed detail with no knots, no large stains and no distinctive features, so repetition is not noticeable when tiled. Even flat lighting, no shadows, no highlights, no vignette, no perspective, no objects, no text. Color around #8A6A4A. Must tile seamlessly on all four edges.
```

### 6.4 修复垫

```text
Top-down orthographic texture, 2:1 aspect, filling the whole image edge to edge, of a gray-green self-healing cutting mat used in conservation labs. Thin light beige grid lines in a regular square grid (about 40 cells across), every fifth line slightly thicker, small tick marks along the top and left edges. Very subtle scratches and one or two faint stains. Matte surface, even flat lighting, no shadows, no vignette, no perspective, no objects on it. No numbers, no letters, no text, no logo, no watermark. Main color around #5F7466.
```

### 6.5 刷子

```text
Photorealistic cutout of a single small conservation brush on a fully transparent background, square 1:1. A compact round soft goat-hair brush used by museum restorers: natural off-white bristles with fine visible strands, gently tapered and slightly splayed at the tip, a little dusty from use; a narrow aged brass ferrule with a dull patina; a short slim handle of plain worn walnut wood with a matte finish. Realistic proportions: bristles about one third of the total length, handle slightly thicker than a pencil. Laid out diagonally, bristle tip at the top-left corner, handle end at the bottom-right corner, filling about 90% of the image, seen from slightly above. Lit by one warm desk lamp from the upper right, soft shading on the lower left side. Muted, desaturated, natural colors, medium-low brightness, no pure white. No outline, no cartoon or illustration style, no icon style, no cast shadow, no glow, no text, no hand, nothing else in the image. Use a slim subtly flared compact tuft with the brass band clearly separated from a warm dark walnut handle.
```

## 7. 定稿记录

| 日期 | 素材 | 定稿 |
|---|---|---|
| 2026-12-12 | 青铜簋脏迹 | `RelicBronzeGui_Dirt.png`，分布及生成规格见 §5.1，定稿预览为 `_v3` |
| 2026-12-13 | 环境反射 | `RelicEnvStudio.hdr`，Studio Small 08，Sergej Majboroda，1K HDR（CC0）。[Poly Haven](https://polyhaven.com/a/studio_small_08) |
| 2026-12-13 | 木台面 | 原图 `RelicPropWood_01.png`，错位叠加横向边缘并融合，补齐循环板缝后校色。粗糙度倍数 0.85，远处用暖色线性雾压暗 |
| 2026-12-13 | 修复垫 | 原图 `RelicPropMat_01.png`，保留 2:1 构图和网格，校色后重采样 |
| 2026-12-13 | 环形软垫 | `RelicPropCushion.fbx`，缝线凹痕与局部鼓起由网格造型，配本白棉布 `#8F846F` |
| 2026-12-13 | 托盘毛毡 | `RelicFelt.mat`，暖灰 `#4B4741`，粗糙度倍数 1 |
| 2026-12-15 | 污垢 | Brown Mud Dry 的 1K 颜色、OpenGL 法线、8 bit 线性高度；`RelicDust_Grain.png` 为程序生成的线性灰度贴图 |
| 2026-12-15 | 写实刷子 | 原图 `ArtSource/Relic/Raw/RelicUIBrush_02.png`，用 ImageGen 按 §6.5 生成。三个候选贴进同一张游戏截图、刷身高 140 px 比较后采用 B。成品与软影 512²，同一毛尖 Pivot (0.13411, 0.89681)。对比见 `R1.7b_brush_options.png` |
| 2026-12-15 | 刷屑 | `RelicDebris_Mud.png` 为四块干土图集，`RelicDebris_Dust.png` 为柔边灰团 |

| 2026-12-15 | 界面字体 | `LXGWWenKaiLite-Medium.ttf`，霞鹜文楷 Lite v1.530 Medium，SIL OFL 1.1，许可证见 `Assets/Art/Relic/Fonts/OFL.txt` |
| 2026-12-15 | 完成印章 | `RelicUISeal.png` 256² 透明底，朱红 `#A63A2B`，帧内 130 × 130，顺时针 6°，用字体排「修复 / 完成」 |

## 修改日志

| 日期 | 内容 |
|---|---|
| 2026-12-12 | 新建：接入青铜簋和青瓷瓶（切成 8 块），场景白模 |
| 2026-12-12 | 加视觉方向、色板、目录规划、R1.5 / R1.7 资产清单和出图提示词 |
| 2026-12-13 | R1.7 改为基础美术：转台换成环形软垫，加泥土 PBR 贴图、浮尘颗粒、刷子圆环、碎屑颗粒 |
| 2026-12-12 | 器物模型和贴图归入 `Relics/` 子目录。生成青铜簋脏迹贴图与预览，等待分布验收 |
| 2026-12-12 | 青铜簋脏迹 v2 改为偏一侧成簇，重做埋土块、碗内积土及口沿浮尘，等待分布验收 |
| 2026-12-12 | 定稿青铜簋脏迹，调整碗内泥点轮廓和口沿浮尘渐变；接入双层脏迹、刷屑和循环占位音 |
| 2026-12-13 | 合成三层刷擦循环素材，导出 12 秒试听样带 |
| 2026-12-13 | 根据试听改用单层布朗噪声摩挲声，覆盖 `RelicScrub.wav`，接入刷速音量，清理三层素材与样带 |
| 2026-12-13 | R1.7 拆成 a / b / c 三步；后景图暂缓（镜头俯视看不到墙）；木台面、修复垫提示词改为不出文字和数字、避免明显重复特征 |
| 2026-12-13 | 接入聚光台灯、三色环境光、摄影棚反射与后处理，换用环形软垫并接入木纹台面和网格修复垫 |
| 2026-12-13 | 提高台面粗糙度并用暖色线性雾压暗远处台面，软垫改为本白棉布，托盘改为暖灰毛毡 |
| 2026-12-15 | R1.7b / R1.7c 定规格：泥土贴图选 `brown_mud_dry`，刷子由 2D 光标改为 3D 模型，补充界面素材和字体版本 |
| 2026-12-15 | 接入三面投影泥土与浮尘、受光软毛刷和贴面范围环，分别接入土块与灰团粒子 |
| 2026-12-15 | 清洁关换用短胖手绘刷子图标，调亮泥土并利落刷除，放大扫出的土块与灰团，完成时加入暖色扫光 |
| 2026-12-15 | 换用写实羊毛刷；接入随距离变化的大小和按压软影，降低范围环亮度 |
| 2026-12-15 | 界面风格选定 B 极简（`R1.7c_mock_B_play.png`），取消宣纸面板和按钮底图，改用暖白文字、渐变暗影和红色印章 |
| 2026-12-15 | 接入 B 版主菜单、修复和完成结算，用渐变暗影压住关卡名和结算后方的网格；主相机背景与雾色统一 |
| 2026-12-15 | R1.8 接入选关暖光、另一件器物压暗和名字细线反馈；`RelicUIShade.png` 改为 smoothstep，左侧宽 1000 px、底部高 300 px，结算从画面 51.3% 平滑起暗、62% 处约 0.65，移除「重来」「选关」按钮的细线 |
| 2026-12-15 | 选关悬停改为选中的器物抬起、变亮，去掉另一件的压暗，名字恢复暖白；加入瓷片轻碰声和拼上闪光 |
| 2026-12-15 | 结算页加入器物类别（24 号，不透明度 0.7）和文物小知识（24 号，不透明度 0.9，行距 1.25，宽 568 px，两小段约 7 行），「重来」「选关」改为并排 |
