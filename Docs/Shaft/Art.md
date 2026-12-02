# 是男人就下100层 · 美术方案

> 本文档记录美术方向、尺寸规格、生图提示词、后期处理流程与定稿结果。素材定稿后更新第 1、11 节，并把第 6 节的提示词改成最终实际使用的版本。
> 玩法与技术见 [Gameplay.md](Gameplay.md)。

---

## 1. 现状

**选定方向**：A. 地下矿井（概念图 `ArtSource/Shaft/Concept/artconcept_1.png`）。正式素材尚未生成，游戏内仍是占位资源：

| 文件 | 尺寸 | 每单位像素 | 用在哪里 |
|---|---|---|---|
| `Assets/Art/Shaft/Square.png` | 32 × 32 白方块 | 32 | 平台 Visual（平铺 + 着色） |
| `Assets/Art/Shaft/Placeholder_Wall.png` | 64 × 64 砖纹 | 64 | 左右墙 Visual（平铺 + 着色，循环滚动） |
| `Assets/Art/Shaft/Placeholder_ShaftBg.png` | 64 × 64 浅色小石块 | 32 | 竖井背景 ShaftBackground（平铺 + 着色，循环滚动） |
| `Assets/Art/Shaft/Spike.png` | 32 × 32 三角 | 64 | 天花板尖刺、尖刺平台的 Spikes（平铺） |
| `Assets/Art/Shaft/Arrow.png` | 32 × 32 箭头 | 64 | 传送带平台的 Arrows |
| `Assets/Art/Shaft/Heart.png` | 128 × 128 白色心形 | 100 | HUD 心形底图和填充图（着色） |
| `Assets/Audio/Shaft/*.wav` | 合成占位音 | — | 开始、受伤、回血、弹簧、碎裂、死亡、新纪录 |

平台颜色靠变体着色区分：普通灰、传送带黄、弹簧绿、易碎棕色半透明。UI 文字用 Unity 自带字体，面板是纯色半透明底。角色保留现有 Spine 角色 Pirate，不换。

---

## 2. 风格基准

所有素材以角色画风（`Assets/Art/Characters/Heroes/Pirate/Pirate.png`）和选定概念图（artconcept_1）为准：

- 卡通 Q 版；深棕色粗描边，线条带轻微手绘抖动感
- 平涂 + 一层阴影（cel shading），不用渐变
- 色彩饱和；矿井主题：紫灰岩石、橙棕木支架、灯笼暖橙光、蓝 / 紫 / 绿发光水晶
- 严格侧视角，不用等距斜 45°，不用透视

**可读性**：平台和危险物对比度高于墙与背景；不同平台类型靠轮廓就能区分，不只靠颜色。

---

## 3. 方案历程

| 时间 | 内容 |
|---|---|
| 早期 | 评估 mac 工程的现有资源：平台类素材是等距斜 45° 视角，背景不适合竖井，**决定不用** |
| M1–M4 | 全部使用程序占位图 |
| 2026-12-02 | GPT 出三个方向的概念图，**选定 A：地下矿井**；确定尺寸规格、画面分层与循环滚动方案 |

| 方向 | 主题 | 状态 |
|---|---|---|
| **A. 地下矿井** | 岩壁 + 木支架、灯笼暖光、发光水晶 | **选定**（artconcept_1） |
| B. 魔法塔 | 砖墙、书架、药水、漂浮蜡烛 | 未采用（artconcept_2 留作参考） |
| C. 玩具工厂 | 糖果色铆钉金属墙、管道齿轮、积木平台 | 未采用（artconcept_3 留作参考） |

---

## 4. 尺寸规格

### 4.1 基准

| 项 | 规格 |
|---|---|
| 目标平台 | PC，基准分辨率 1920 × 1080（默认窗口已设为 1920 × 1080） |
| 摄像机 | 正交，Size 5.4 → 画面高 10.8 单位；16:9 下宽 19.2 单位 |
| 换算 | 1080p 下 **1 单位 = 100 像素** |
| 出图精度 | **2 倍：1 单位 = 200 像素**，导入时每单位像素数设为 200（4K 下也清晰） |
| 其他宽高比 | 高度固定、宽度随屏幕变化（16:10 宽 17.3，21:9 宽约 25）；竖井 8 单位始终完整可见 |

### 4.2 定尺寸的原则

1. **以角色为尺子**：角色高约 1.4 单位（140 像素，约占屏幕高 13%），碰撞框 0.6 × 1.1。
2. **操作决定物理尺寸**（碰撞框：落脚宽度、间距、活动范围），**观感只决定贴图**：贴图可比碰撞框厚、带装饰，但**站立面对齐碰撞框顶边**。
3. **硬约束**：最小平台间距 ≥ 角色碰撞框高 + 平台碰撞框厚 + 0.3 余量（现为 1.6 ≥ 1.1 + 0.3 + 0.2）。调大角色或加厚平台碰撞框时，难度表的最小间距要跟着调。
4. **调角色大小**：改 Player 下 **Spine 子节点**的缩放（当前 0.55），不要改 Player 根节点；改完在编辑器里对着角色调碰撞框。其他素材按单位定尺寸，不受影响。

### 4.3 画面分层

| 层（从后到前） | 范围 | 内容 | 滚动 |
|---|---|---|---|
| 竖井背景 | 两墙之间（宽 8） | 竖井深处的远景 | 平台速度 × 0.35（视差） |
| 平台、角色 | 竖井内 | — | 平台上升；角色不动 |
| 墙（左右各一） | 从竖井内侧边缘（x = ±4）一直到屏幕外 | 岩壁、木支架、灯笼，**连同墙外的岩洞与水晶画成一体** | 与平台同速（× 1） |
| 天花板尖刺 | 顶部 | 尖刺 | 固定 |
| HUD | 屏幕空间 | 心、层数、面板 | 固定 |

滚动方式见 [Gameplay.md](Gameplay.md) 的"墙与背景循环滚动"：纵向无缝贴图循环移动，不生成、不回收。**贴图节点高度 ≥ 画面高度 + 2 块贴图高度**。右墙使用左墙图水平翻转。

### 4.4 素材规格

| 素材 | 单位尺寸（宽 × 高） | 最终像素（× 200） | 透明 | 平铺 / 九宫格 | 接入位置 |
|---|---|---|---|---|---|
| 左墙（含墙外） | 8 × 5.4 | 1600 × 1080 | 否 | **纵向无缝**；右侧边缘是竖井内壁 | LeftWall/Visual（右墙翻转复用） |
| 竖井背景 | 8 × 5.4 | 1600 × 1080 | 否 | **纵向无缝** | Arena/ShaftBackground |
| 普通平台 | 2.4 × 0.5 | 480 × 100 | 是 | 九宫格：两端收口，中段横向可重复 | Platform 基础 prefab 的 Visual |
| 尖刺条 | 1.2 × 0.4 | 240 × 80 | 是 | **横向无缝** | 尖刺平台的 Spikes；天花板尖刺（上下翻转） |
| 传送带平台 | 2.4 × 0.5 | 480 × 100 | 是 | 九宫格 | ConveyorLeft / Right 的 Visual（左向用翻转） |
| 弹簧平台 | 2.4 × 0.9 | 480 × 180 | 是 | 固定宽度 | Platform_Spring 的 Visual；顶板是落脚面 |
| 易碎平台 | 2.4 × 0.5 | 480 × 100 | 是 | 九宫格 | Platform_Fragile 的 Visual |
| 心形（满） | UI 72 像素 | 144 × 144 | 是 | — | HUD 的 Fill |
| 心形（空） | UI 72 像素 | 144 × 144 | 是 | — | HUD 的 Heart 底图（半心继续用填充实现） |
| UI 面板 | UI | 256 × 256 | 是 | 九宫格 | 暂停 / 结算面板底 |
| UI 按钮 | UI | 256 × 96 | 是 | 九宫格 | 各按钮底 |

平台站立面 = 贴图顶边（不含描边外扩）；碰撞框仍为 2.4 × 0.3，贴在贴图顶部。

---

## 5. 概念图提示词（已完成，存档）

**通用描述**

```
Game concept art mockup, a single 16:9 gameplay screenshot of a 2D side-view vertical descending platformer. Use the attached chibi cat character as the player and match its art style exactly: cartoon, thick dark-brown outlines, flat cel shading with one shadow tone, saturated colors, slightly wobbly hand-drawn lines.
Layout: a vertical shaft in the center third of the screen, bounded by tall solid walls on the left and right; a row of sharp spikes along the ceiling at the top of the shaft; about six floating horizontal platforms at different heights inside the shaft. Platform types, each visually distinct: a normal ledge, a ledge with upward spikes, a conveyor belt with arrows, a bouncy spring platform, a cracked crumbling platform. The cat character stands on one platform near the middle.
HUD: three hearts in the top-left corner, a floor counter label at the top center.
Clean readable silhouettes, background lower in contrast than the platforms, no perspective, no isometric view.
```

**方向 A：地下矿井（选定）**

```
Theme: an old underground mine shaft. Rock walls with wooden support beams, hanging lanterns giving warm orange light, glowing crystals in the dark background, platforms made of stone ledges and wooden planks. Mood: cozy adventure.
```

方向 B：`Theme: the inside of a whimsical wizard tower, descending floor by floor. Brick walls with bookshelves and potion jars, floating candles, purple and teal magical glow in the background, platforms made of carved stone and floating books. Mood: playful magic.`

方向 C：`Theme: a colorful toy factory shaft. Riveted metal walls in candy colors, pipes and gears in the background, platforms made of painted metal and toy blocks, conveyor belts and springs feel mechanical. Mood: bright and bouncy.`

---

## 6. 素材提示词（方向 A：地下矿井）

**参考图**：每张都附 `ArtSource/Shaft/Concept/artconcept_1.png`（主参考）；角色相关的也可附 `Assets/Art/Characters/Heroes/Pirate/Pirate.png`。

**物件类通用前缀**（平台、尖刺、心形、UI）

```
2D side-view game asset for a cartoon mine-shaft platformer. Match the attached concept art exactly: thick dark-brown outlines, flat cel shading with a single shadow tone, saturated colors, slightly wobbly hand-drawn lines, no gradients, no text. Orthographic side view, NOT isometric, NOT perspective. One single object, centered, filling most of the canvas width, with empty margin around it, on a transparent background.
```

工具出不了透明背景时，把 `on a transparent background` 换成 `on a solid pure magenta (#FF00FF) background`，后期抠图。

**平铺类通用前缀**（墙、背景）

```
2D side-view game environment texture for a cartoon mine-shaft platformer. Match the attached concept art exactly: thick dark-brown outlines, flat cel shading with a single shadow tone, slightly wobbly hand-drawn lines, no gradients, no text, no characters, no platforms. Fully opaque, no transparency. The image must tile seamlessly from top to bottom: the top edge and bottom edge continue into each other with no visible seam.
```

| 素材 | 画幅 | 提示词（接在对应前缀后） |
|---|---|---|
| 左墙 `wall_left` | 1536 × 1024 | `The left wall of the mine shaft and everything beyond it, as one piece. The RIGHT edge of the image is the shaft's inner rock face: a vertical column of purple-gray cobblestones with a tall wooden support beam, iron brackets and diagonal wooden braces. To the left of it, dark purple cave rock with a few glowing blue and green crystals and one hanging lantern with warm orange light. Medium-low contrast. Nothing may cross the top or bottom edge except things that continue seamlessly (rock, beam).` |
| 竖井背景 `shaft_bg` | 1536 × 1024 | `The far back wall deep inside the mine shaft, seen straight on: dark purple-blue rough rock, a few faint distant crystals and subtle cracks. Very low contrast and darker than the walls, so platforms in front stand out. No beams, no lanterns, no bright spots near the edges.` |
| 普通平台 `platform_normal` | 1536 × 1024 | `A floating mine ledge platform, very wide and short (about 5 times wider than tall): a flat wooden plank top resting on a row of purple-gray stone blocks. Rounded distinct left and right ends; the middle section uniform so it can be repeated horizontally. The top surface is perfectly flat.` |
| 尖刺条 `spikes_strip` | 1536 × 1024 | `A horizontal strip of sharp pale metal spikes pointing straight up, evenly spaced, about 3 times wider than tall, no base plate. The strip must tile seamlessly left to right.` |
| 传送带平台 `platform_conveyor` | 1536 × 1024 | `A mine conveyor belt platform, very wide and short (about 5 times wider than tall): wooden plank top, dark belt with yellow chevron arrows pointing RIGHT, metal roller wheels at both ends. Middle section uniform for horizontal repeat. Flat top surface.` |
| 弹簧平台 `platform_spring` | 1536 × 1024 | `A bouncy spring platform, about 2.7 times wider than tall: an orange-yellow padded plank on top, a big silver coil spring under it, and a small metal base plate at the bottom. Flat top surface.` |
| 易碎平台 `platform_fragile` | 1536 × 1024 | `A fragile crumbling mine ledge, very wide and short (about 5 times wider than tall): purple-gray stone blocks with deep cracks, a few chunks already breaking off and small pebbles falling underneath. Same overall shape as a normal stone ledge, flat top.` |
| 心形满 `heart_full` | 1024 × 1024 | `A cute red heart icon with a small white highlight.` |
| 心形空 `heart_empty` | 1024 × 1024 | `The exact same heart icon shape, but empty: dark gray-purple fill, same outline, no highlight.` |
| UI 面板 `ui_panel` | 1024 × 1024 | `A square UI panel frame for a mine-themed game: dark wooden planks frame with small iron corner brackets, plain flat dark center area. Suitable for 9-slice scaling: decorations only on the corners and edges.` |
| UI 按钮 `ui_button` | 1536 × 1024 | `A wide rounded game UI button, warm orange with a wooden rim, plain flat center area for text, about 2.7 times wider than tall. Suitable for 9-slice scaling.` |

**要点**

- 先生成 `platform_normal` 和 `wall_left` 试风格，确认后再批量生成。
- 不要求像素精确：比例、居中、留白大致对即可，后期统一处理到规格。
- 每个素材可以多生成几张备选，文件名加 `_v2`、`_v3`。

---

## 7. 后期处理流程（AI 图 → 游戏资源）

GPT 只能输出几种固定画幅（1024 × 1024、1536 × 1024、1024 × 1536），比例和位置也不精确，所以由 Claude 统一后期处理：

| 步骤 | 谁 | 做什么 |
|---|---|---|
| 1. 出图 | 用户 / 生图 agent | 按第 6 节生成，存到 `ArtSource/Shaft/Raw/`（见第 10 节） |
| 2. 检查 | Claude | 逐张打开看：风格、视角、内容是否正确。内容不对只能重新生成，后期修不了 |
| 3. 抠图 | Claude | 物件类去背景（透明直接用；品红底抠成透明） |
| 4. 裁边 | Claude | 自动裁到物体实际边界 |
| 5. 缩放到规格 | Claude | 按第 4.4 节的最终像素缩放；比例偏差用裁切或拉伸中段修正，不整体变形 |
| 6. 无缝处理 | Claude + 生图 agent | 墙、背景检查上下接缝，尖刺条检查左右接缝。有缝时按下方"接缝修补流程"处理，不靠反复重新生成 |
| 7. 导入设置 | Claude | 每单位像素 200、九宫格边界、过滤与压缩；最终文件放 `Assets/Art/Shaft/` |
| 8. 接入 | Claude | 替换进 prefab 和场景（平台 Visual、墙 Visual、背景、尖刺、HUD） |
| 9. 对齐 | 用户 | 在编辑器里看实际效果，微调碰撞框与贴图位置 |
| 10. 记录 | Claude | 更新本文档第 1、11 节 |

**接缝修补流程（错位 + 局部重绘）**

GPT 生图无法保证上下（或左右）无缝，用平铺贴图的常用做法修补：

1. **错位**（Claude）：把图沿平铺方向错开半张，原来的两条边缘在图中间相接。新图的边缘都来自原图中间的连续内容，天然无缝；接缝只剩中间一条。
2. **遮罩**（Claude）：生成同尺寸遮罩，接缝两侧各约 100 像素的带状区域为透明（= 需要重绘），其余不透明（= 保持不变）。附一张标出该区域的说明。
3. **局部重绘**（生图 agent）：只重画透明带，让内容自然衔接，带外像素保持不变。
4. **检查**（Claude）：确认衔接自然、带外未被改动，再进入缩放和导入。

中间文件放 `ArtSource/Shaft/Work/`，修好的图放回 `ArtSource/Shaft/Raw/<素材名>_fixed.png`。

**存放约定**：AI 原图和概念图放在 Assets 外的 `ArtSource/Shaft/`（Unity 不导入，不会被误用）；Assets 里只放处理好的最终资源。

| 目录 | 内容 |
|---|---|
| `ArtSource/Shaft/Concept/` | 概念图 |
| `ArtSource/Shaft/Raw/` | 生图 agent 的原始输出、修好接缝的 `_fixed` 图 |
| `ArtSource/Shaft/Work/` | 后期中间文件（错位图、遮罩） |

---

## 8. 生图工具建议

| 用途 | 推荐 | 原因 |
|---|---|---|
| 概念图 | GPT 生图 | 对构图、氛围理解好 |
| 基础素材 | 优先 GPT（附概念图参考） | 总共十来张，能保持风格就最省事 |
| 大量变体 / GPT 风格不稳 | 本地 SD | 可控性高，但需要先配置好 |

**本地 SD 需要解决的问题**

| 问题 | 原因 | 解决办法 |
|---|---|---|
| 风格不统一 | 每张单独生成，描边、配色容易跑偏 | 固定同一模型和 LoRA；IP-Adapter 或图生图以概念图为参考 |
| 没有透明背景 | SD 默认不输出透明通道 | LayerDiffuse 直接出透明图，或纯色背景 + rembg 抠图 |
| 平铺有接缝 | 墙、背景、尖刺条需要无缝 | 开 tiling / seamless 选项 |
| 形状不规整 | 平台需要两端收口、中间均匀 | ControlNet（线稿或轮廓）约束外形 |

**原则**：基础素材选定一种工具后就全部用它生成，不要混用。

---

## 9. 以后可选的增强

- **墙面装饰独立化**：第一版灯笼、水晶画进墙图里。若觉得重复明显，再把它们做成独立物件，像平台一样生成、上升、回收，位置随机。
- **传送带动画**：皮带或箭头流动的帧动画 / UV 滚动。
- **右墙单独绘制**：若左右镜像显得单调。

---

## 10. 给生图 agent 的任务说明

把对应代码块直接发给生图 agent（如 Codex）。agent 能读取本项目文件时会自己按本文档执行；不能读文件时（如网页版 ChatGPT），就把第 6 节的前缀和提示词逐条复制给它，并上传参考图。

### 10.1 生成素材

试风格的两张（platform_normal、wall_left）已确认通过。其余素材：

```
请为本项目继续生成美术素材。任务说明全部在 Docs/Shaft/Art.md：
- 风格要求看第 2 节；
- 每个素材的画幅和提示词看第 6 节（物件类用"物件类通用前缀"，墙和背景用"平铺类通用前缀"）；
- 每张图都附参考图 ArtSource/Shaft/Concept/artconcept_1.png，风格与已确认的 ArtSource/Shaft/Raw/platform_normal.png、wall_left.png 保持一致。

要求：
1. 生成第 6 节表格中除 platform_normal、wall_left 以外的全部素材。
2. 每个素材单独一张图，保存为 ArtSource/Shaft/Raw/<素材名>.png，备选图加 _v2、_v3。
3. 需要平铺的素材（shaft_bg、spikes_strip）尽量做到无缝，但不用为此反复重画，接缝由后期统一修补。
4. 不要做任何后期处理（裁切、缩放、抠图都不需要），不要修改 Assets 目录和其他任何文件。
5. 完成后列出生成了哪些文件。
```

### 10.2 接缝修补（当前待办）

| 素材 | 输入 | 遮罩（透明 = 重绘） | 重绘范围 | 输出 |
|---|---|---|---|---|
| wall_left | `ArtSource/Shaft/Work/wall_left_offset.png` | `ArtSource/Shaft/Work/wall_left_offset_mask.png` | y = 412–612 的整条横带 | `ArtSource/Shaft/Raw/wall_left_fixed.png` |

```
请修补一张平铺贴图的接缝，说明见 Docs/Shaft/Art.md 第 7 节"接缝修补流程"和第 10.2 节表格。

对表格中的每个素材：
1. 编辑"输入"图片，只重绘遮罩中透明的区域（一条水平横带）。横带中间有一条接缝：上下两部分的岩石、石块柱、木支架和铁箍没有对齐。
2. 重绘后让岩石、石块柱、木支架（含铁箍、斜撑）自然连续地穿过横带，风格与图片其余部分完全一致；不要在横带里加灯笼、水晶等新的显眼物件。
3. 横带以外的像素保持不变，图片尺寸保持不变。
4. 保存为表格中的"输出"文件名，不要修改其他任何文件。
5. 完成后告诉我生成了哪些文件。
```

---

## 11. 定稿记录

| 项目 | 结果 |
|---|---|
| 选定方向 | A. 地下矿井 |
| 概念图 | `ArtSource/Shaft/Concept/artconcept_1.png`（B、C 的 artconcept_2、3 留作参考） |
| 尺寸规格 | 第 4 节 |
| 最终素材清单 | 待定 |
| 最终提示词 | 待定（以第 6 节为准，定稿时更新为实际使用的版本） |

**修改日志**

| 日期 | 内容 |
|---|---|
| 2026-12-02 | 建立文档：占位资源、风格基准、三个概念方向与提示词、素材规格、生图工具建议 |
| 2026-12-02 | 三张概念图出图，选定方向 A：地下矿井 |
| 2026-12-02 | 确定尺寸规格（1080p、1 单位 = 100 像素、2 倍出图）、画面分层（墙与墙外一体、竖井背景独立）与循环滚动；重写矿井主题素材提示词；增加后期处理流程与生图 agent 任务说明；概念图移到 `ArtSource/Shaft/Concept/`；墙与背景换上可看出滚动的占位纹理 |
| 2026-12-02 | 试风格两张（platform_normal、wall_left）确认通过；wall_left 上下有接缝，确定"错位 + 局部重绘"修补流程，生成 wall_left 错位图与遮罩；任务说明拆为"生成素材"和"接缝修补"两段 |
