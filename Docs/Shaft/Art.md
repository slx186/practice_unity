# 是男人就下100层 · 美术方案

> 本文档记录美术方向、尺寸规格、生图提示词、后期处理流程与定稿结果。素材定稿后更新第 1、11 节，并把第 6 节的提示词改成最终实际使用的版本。
> 玩法与技术见 [Gameplay.md](Gameplay.md)。

---

## 1. 现状

**选定方向**：A. 地下矿井（概念图 `ArtSource/Shaft/Concept/artconcept_1.png`）。正式素材已接入游戏：

| 文件（`Assets/Art/Shaft/`） | 像素 | 每单位像素 | 单位尺寸 | 九宫格边界（左 下 右 上） | 用在哪里 |
|---|---|---|---|---|---|
| `Wall.png` | 1600 × 2400 | 200 | 8 × 12 | — | LeftWall/Visual；平铺，节点 8 × 36，循环滚动。来源 `wall_left_v2_fixed.png`（已修接缝）；已做层级处理：墙外岩洞压暗 38%、降饱和 40%，内壁石块压暗 15%，木支架降饱和改暖棕，灯笼不压暗 |
| `Wall_Right.png` | 1600 × 2400 | 200 | 8 × 12 | — | RightWall/Visual（水平翻转）；平铺，节点 8 × 36，循环滚动。来源 `wall_left_v2_b_fixed.png`（已修接缝），与左墙相同的层级处理，让左右两侧内容不同 |
| `ShaftBg.png` | 1600 × 2400 | 200 | 8 × 12 | — | Arena/ShaftBackground；平铺，节点 8 × 36，循环滚动。来源 `shaft_bg_v2.png`（接缝不明显，无需修）；已压暗 22%、降饱和 25%、轻微模糊 |
| `Platform_Normal.png` | 480 × 100 | 200 | 2.4 × 0.5 | 40 0 40 0 | Platform 基础 prefab 的 Visual（也是尖刺平台的底座） |
| `Platform_Conveyor.png` | 480 × 114 | 200 | 2.4 × 0.57 | 80 0 80 0 | 左 / 右传送带的 Visual（左向用水平翻转） |
| `Platform_Spring.png` | 480 × 220 | 200 | 2.4 × 1.1 | — | 弹簧平台的 Visual（弹簧圈已纵向压缩到 0.65） |
| `Platform_Fragile.png` | 480 × 131 | 200 | 2.4 × 0.655 | — | 易碎平台的 Visual（含下方掉落的碎石） |
| `Spikes.png` | 240 × 82 | 200 | 1.2 × 0.41 | — | 天花板尖刺（平铺 8.8 宽，上下翻转，排序 9，两端藏在墙后）。平铺单元从谷底切到谷底（3 个完整尖刺），前后段底边线相连 |
| `Spikes_Platform.png` | 480 × 97 | 200 | 2.4 × 0.485 | — | 尖刺平台的 Spikes（Simple，不平铺）：原图完整的一排 5 个尖刺，两端是原画收口 |
| `Heart_Empty.png` / `Heart_Full.png` | 144 × 144 | 100 | UI | — | HUD 心形底图 / 填充图（两张同一裁切框，叠放对齐） |
| `UI_Panel.png` | 256 × 256 | 100 | UI | 40 40 40 40 | 暂停 / 结算面板的 Frame（Sliced） |
| `UI_Button.png` | 256 × 65 | 100 | UI | 34 20 34 20 | 各按钮底（Sliced），按钮文字为深棕色 |
| `Vignette.png` | 256 × 256 | 100 | UI | — | HUD/Vignette：全屏拉伸的四角压暗（黑色，透明度由贴图决定） |
| `Dust.png` | 512 × 512 | 100 | 5.12 × 5.12 | — | Arena/Dust：浮尘层，平铺 26 × 22，透明度 0.18，倍率 1.4 循环滚动（比墙快 → 显得离镜头更近） |
| `Decor_Crystal_1~6.png` | 176–425 宽 | 200 | 约 0.9–2.1 | — | 墙外装饰水晶（DecorField 随机使用）：从 4 张墙图原图中抠出的 6 簇水晶，椭圆羽化边贴花；周围岩洞按墙外标准压暗，水晶本体少压暗以保留颜色 |
| `PlayerGlow.png` | 256 × 256 | 85 | 3 × 3 | — | Player/Glow：主角身后的暖色光晕（透明度 0.4，排序 −2），跟随主角 |
| `Assets/Audio/Shaft/*.wav` | 合成占位音 | — | — | — | 开始、受伤、回血、弹簧、碎裂、死亡、新纪录（音效尚未换正式版） |

- 平台贴图用 Simple 绘制模式，按原始尺寸显示；**贴图顶边对齐碰撞框顶边**（碰撞框 2.4 × 0.3，顶边 y = +0.15），Visual 的 y 位置 = 0.15 − 贴图高 / 2。以后要做更宽的平台时，改用 Sliced 模式，九宫格边界已经设好。
- 所有贴图使用双线性过滤；透明像素的颜色已统一成描边色，避免边缘渗出杂色。
- 平台、尖刺：从原图重新处理，略收饱和度（×0.9）、整体提亮（×1.1），站立面加一条亮边；面板、按钮、心形保持调色收敛。原图都在 `ArtSource/Shaft/Raw/`。
- 墙和背景已换成"打破规整"的第二版竖幅长图（一个循环 12 单位，超过一屏）；左右墙用两张不同的图，上下接缝都已修好。
- 角色保留现有 Spine 角色 Pirate，不换。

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
| 左墙（含墙外） | 8 × 12 | 1600 × 2400 | 否 | **纵向无缝**；右侧边缘是竖井内壁；一个循环超过一屏 | LeftWall/Visual（右墙翻转复用），节点高 ≥ 36 |
| 竖井背景 | 8 × 12 | 1600 × 2400 | 否 | **纵向无缝**；一个循环超过一屏 | Arena/ShaftBackground，节点高 ≥ 36 |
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
2D side-view game environment texture for a cartoon mine-shaft platformer. Match the attached concept art's style: dark-brown outlines, flat cel shading with a single shadow tone, slightly wobbly hand-drawn lines, no gradients, no text, no characters, no platforms. Hand-painted feel: every rock a different size and shape, irregular and asymmetric placement, nothing evenly spaced or mirrored, small signs of wear (chips, cracks, scratches). Light comes from the upper left; shadows fall to the lower right. Muted, slightly desaturated colors, not neon. Fully opaque, no transparency. The image must tile seamlessly from top to bottom: the top edge and bottom edge continue into each other with no visible seam.
```

| 素材 | 画幅 | 提示词（接在对应前缀后） |
|---|---|---|
| 左墙 `wall_left_v2` | **1024 × 1536（竖幅）** | `A tall vertical strip: the left wall of the mine shaft and everything beyond it, as one piece. The RIGHT edge is the shaft's inner rock face: a column of purple-gray stones of clearly different sizes, some large, some small, irregularly stacked; a tall wooden support beam with iron brackets at uneven heights and only two diagonal braces at different angles; one spot where the beam is patched with a plank. To the left: dark purple cave rock with large and small irregular rock masses, crystals in two or three clusters of different sizes and colors placed at random heights (not in a line), exactly one hanging lantern with warm orange light. Medium-low contrast. Nothing may cross the top or bottom edge except things that continue seamlessly (rock, beam).` |
| 竖井背景 `shaft_bg_v2` | **1024 × 1536（竖幅）** | `A tall vertical strip: the far back wall deep inside the mine shaft, seen straight on: dark purple-blue rough rock with large soft rock masses of very different sizes, a long irregular crack running diagonally, an old wooden ladder fragment or a few broken planks in one place only, two or three faint distant crystals at random positions. No outlines on background shapes, soft edges, very low contrast and darker than the walls, so platforms in front stand out. No lanterns, no bright spots near the edges.` |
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
| 6.5 调色（按视觉层级） | Claude | 见第 8.6 节：玩法元素（平台、尖刺）提亮、略收饱和、加站立面亮边；UI 面板和按钮收敛；环境（墙外、背景）压暗、降饱和，背景轻微模糊；光源（灯笼）不压暗 |
| 7. 导入设置 | Claude | 每单位像素 200、九宫格边界、过滤与压缩（长图需把最大纹理尺寸设为 4096）；最终文件放 `Assets/Art/Shaft/` |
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
| `ArtSource/Shaft/Work/` | 后期中间文件（错位图、遮罩），修补完成后删除 |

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

## 8.5 去 AI 味

**AI 味的来源**：太规整（同样的石块、等距排列）、描边粗细全都一样没有主次、各图单独生成导致光照不统一、颜色饱和度和亮度顶满、缺少磨损等使用痕迹、缺少环境氛围。

| 手段 | 状态 |
|---|---|
| 物件类调色收敛（压饱和、压高光、暗部偏冷） | 已完成 |
| 环境氛围：四角暗角、浮尘层 | 已完成 |
| 墙和背景打破规整（大小不一、不对称、随机分布、磨损、统一左上光） | 已完成（第二版已接入，接缝已修） |
| 背景去描边、降饱和，拉开前后层次 | 随新背景一起做 |
| 墙外装饰独立化（水晶随机生成，打破周期重复） | 已完成（DecorField） |
| 同类平台做 2–3 个变体随机使用 | 未做（需要出图） |
| 灯笼光晕等发光效果 | 未做（墙图定稿后再加，避免位置对不上） |
| 美术手工修关键素材 | 可选，效果最好 |

## 8.6 视觉层级

**原则**：亮度和饱和度只留给玩法元素；环境整体压暗、降饱和；主角用"唯一的颜色 + 一点光"强调。

| 优先级 | 元素 | 处理 |
|---|---|---|
| 1 | 主角 | 身后暖色光晕；场景里的橙色（木支架）降为暖棕，橙色留给主角 |
| 2 | 平台、尖刺 | 提亮、站立面亮边；尖刺保持亮白作为危险信号 |
| 3 | HUD | 保持清晰 |
| 4 | 墙（内壁石块、支架） | 中等存在感：石块压暗 15%，支架暖棕 |
| 5 | 墙外岩洞、竖井背景、浮尘 | 最弱：墙外压暗 38%、降饱和 40%；背景压暗 22%、降饱和 25%、轻微模糊；浮尘透明度 0.18 |
| 例外 | 灯笼 | 光源不压暗，作为环境里唯一的暖色亮点 |

## 9. 以后可选的增强

- **平台动画**（不需要重新出图，由 Claude 从现有素材拆分部件）：传送带拆成框架、箭头条、滚轮，箭头条循环平移、滚轮旋转，速度跟随传送带实际速度；弹簧拆成顶板、弹簧圈、底座，落地时压缩回弹；易碎平台切成 4–6 块碎片，碎掉时带初速度和旋转下落渐隐，配尘土粒子。
- **装饰独立化**已对水晶完成（DecorField）；灯笼仍画在墙图里，若还觉得单调，可把灯笼也做成随机装饰（需挂在支架旁）。注意 16:9 下只能看到墙图右侧 70%（5.6 / 8 单位），以后出墙图时内容应集中在右侧 70%。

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

### 10.2 接缝修补

（表中三项都已完成，`Work/` 里的错位图与遮罩已删除；以后有新的接缝修补，按同样格式在表中加行。）

| 素材 | 输入 | 遮罩（透明 = 重绘） | 重绘范围 | 输出 |
|---|---|---|---|---|
| wall_left（第一版，已完成） | `ArtSource/Shaft/Work/wall_left_offset.png` | `ArtSource/Shaft/Work/wall_left_offset_mask.png` | y = 412–612 的整条横带 | `ArtSource/Shaft/Raw/wall_left_fixed.png` |
| wall_left_v2（左墙，已完成） | `ArtSource/Shaft/Work/wall_left_v2_offset.png` | `ArtSource/Shaft/Work/wall_left_v2_offset_mask.png` | y = 668–868 的整条横带 | `ArtSource/Shaft/Raw/wall_left_v2_fixed.png` |
| wall_left_v2_b（右墙，已完成） | `ArtSource/Shaft/Work/wall_left_v2_b_offset.png` | `ArtSource/Shaft/Work/wall_left_v2_b_offset_mask.png` | y = 668–868 的整条横带 | `ArtSource/Shaft/Raw/wall_left_v2_b_fixed.png` |

```
请修补一张平铺贴图的接缝，说明见 Docs/Shaft/Art.md 第 7 节"接缝修补流程"和第 10.2 节表格。

对表格中标注"待修"的每个素材（已完成的跳过）：
1. 编辑"输入"图片，只重绘遮罩中透明的区域（一条水平横带）。横带中间有一条接缝：上下两部分的岩石、石块柱、木支架和铁箍没有对齐。
2. 重绘后让岩石、石块柱、木支架（含铁箍、斜撑）自然连续地穿过横带，风格与图片其余部分完全一致；不要在横带里加灯笼、水晶等新的显眼物件。
3. 横带以外的像素保持不变，图片尺寸保持不变。
4. 保存为表格中的"输出"文件名，不要修改其他任何文件。
5. 完成后告诉我生成了哪些文件。
```

---

### 10.3 重新生成墙和背景（打破规整）

```
请重新生成两张环境长图，说明在 Docs/Shaft/Art.md：
- 风格要求看第 2 节和第 8.5 节；
- 提示词看第 6 节表格中的 wall_left_v2、shaft_bg_v2 两行，前面加"平铺类通用前缀"；
- 参考图附 ArtSource/Shaft/Concept/artconcept_1.png 和已有的 ArtSource/Shaft/Raw/wall_left_fixed.png（保持同样的画风和配色，但构图要更不规整）。

要求：
1. 画幅用竖幅 1024 × 1536。
2. 重点：石块大小差异要明显、排列不规则；水晶成簇、随机分布，不能排成一条线或等距；支架的铁箍和斜撑间距不等；整体不对称。
3. 光从左上方来，颜色比上一版略收敛，不要荧光感。
4. 每张可以出 2–3 个备选，保存为 ArtSource/Shaft/Raw/wall_left_v2.png、shaft_bg_v2.png（备选加 _b、_c）。
5. 上下接缝尽量做好，但不用反复重画，接缝由后期修补。不要做其他后期处理，不要修改 Assets 目录和其他任何文件。
6. 完成后列出生成了哪些文件。
```

---

## 11. 定稿记录

| 项目 | 结果 |
|---|---|
| 选定方向 | A. 地下矿井 |
| 概念图 | `ArtSource/Shaft/Concept/artconcept_1.png`（B、C 的 artconcept_2、3 留作参考） |
| 尺寸规格 | 第 4 节 |
| 最终素材清单 | 第 1 节表格（原图在 `ArtSource/Shaft/Raw/`，墙用的是修好接缝的 `wall_left_fixed.png`） |
| 最终提示词 | 第 6 节即实际使用的版本 |

**修改日志**

| 日期 | 内容 |
|---|---|
| 2026-12-02 | 建立文档：占位资源、风格基准、三个概念方向与提示词、素材规格、生图工具建议 |
| 2026-12-02 | 三张概念图出图，选定方向 A：地下矿井 |
| 2026-12-02 | 确定尺寸规格（1080p、1 单位 = 100 像素、2 倍出图）、画面分层（墙与墙外一体、竖井背景独立）与循环滚动；重写矿井主题素材提示词；增加后期处理流程与生图 agent 任务说明；概念图移到 `ArtSource/Shaft/Concept/`；墙与背景换上可看出滚动的占位纹理 |
| 2026-12-02 | 试风格两张（platform_normal、wall_left）确认通过；wall_left 上下有接缝，确定"错位 + 局部重绘"修补流程，生成 wall_left 错位图与遮罩；任务说明拆为"生成素材"和"接缝修补"两段 |
| 2026-12-02 | Codex 完成接缝修补与其余 9 个素材，全部检查通过（shaft_bg 接缝不明显，无需修补）；后期处理后接入游戏：墙、背景、6 种平台、尖刺、心形、面板、按钮；删除全部程序占位图 |
| 2026-12-02 | 去 AI 味第一轮：物件类调色收敛、加暗角和浮尘层；墙和背景改为竖幅长图（一个循环超过一屏）并重写提示词以打破规整，待重新生成；记录平台动画的拆图方案 |
| 2026-12-02 | Codex 出第二版墙和背景（各 2 张备选），选用 wall_left_v2、shaft_bg_v2 接入（1600 × 2400，节点高 36）；背景接缝不明显，墙接缝生成错位图与遮罩待修 |
| 2026-12-02 | 视觉层级调整：环境（墙外、背景、浮尘）压弱，木支架改暖棕，平台和尖刺改为提亮处理并加站立面亮边，主角加暖色光晕；记录第 8.6 节层级原则 |
| 2026-12-02 | 右墙改用另一张备选 wall_left_v2_b（Wall_Right.png，翻转），左右两侧内容不同；生成其接缝修补用的错位图与遮罩 |
| 2026-12-02 | 墙外看得见的只有墙图靠竖井的 70%，水晶多在看不见的区域：从原图抠出 6 簇水晶做成羽化贴花（Decor_Crystal_1~6），由 DecorField 在左右墙外可见区域随机生成 |
| 2026-12-02 | 修正尖刺切口：平台尖刺改用完整一排（Spikes_Platform，不平铺）；天花板平铺单元改为谷底到谷底切，两端延伸到墙后 |
| 2026-12-02 | Codex 修好两张第二版墙图的接缝（横带外像素未改动，衔接自然），按相同的层级处理重新生成 Wall.png、Wall_Right.png |
| 2026-12-02 | 整体 review：墙外装饰范围收窄避开木支架；摄像机背景色改为岩洞暗紫；清理接缝修补的中间文件；文档补充渲染顺序表 |
