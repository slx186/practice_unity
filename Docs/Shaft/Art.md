# 是男人就下100层 · 美术方案

> 本文档记录美术方向、素材规格、生图提示词与定稿结果。方向或素材定稿后，更新第 9 节，并把第 4、6 节的提示词改成最终使用的版本。
> 玩法与技术见 [Gameplay.md](Gameplay.md)。

---

## 1. 现状：占位资源

| 文件 | 尺寸 | 每单位像素 | 用在哪里 |
|---|---|---|---|
| `Art/Shaft/Square.png` | 32 × 32 白方块 | 32 | 墙（平铺）、平台 Visual（平铺 + 着色） |
| `Art/Shaft/Spike.png` | 32 × 32 三角 | 64 | 天花板尖刺、尖刺平台的 Spikes（平铺） |
| `Art/Shaft/Arrow.png` | 32 × 32 箭头 | 64 | 传送带平台的 Arrows |
| `Art/Shaft/Heart.png` | 128 × 128 白色心形 | 100 | HUD 心形底图和填充图（着色） |
| `Audio/Shaft/*.wav` | 合成占位音 | — | 开始、受伤、回血、弹簧、碎裂、死亡、新纪录 |

平台颜色靠变体上的着色区分：普通灰、传送带黄、弹簧绿、易碎棕色半透明。UI 文字用 Unity 自带字体（LegacyRuntime），面板是纯色半透明底。

角色保留现有 Spine 角色（Pirate），不换。

---

## 2. 风格基准

新素材统一以现有角色的画风为准（来源：`Art/Characters/Heroes/Pirate/Pirate.png`）：

- 卡通 Q 版比例
- 深棕色粗描边，线条带轻微手绘抖动感
- 平涂 + 一层阴影（cel shading），不用渐变
- 色彩饱和、偏暖
- 严格侧视角，不用等距斜 45°，不用透视

**可读性要求**：平台和危险物要比背景对比度高；不同平台类型轮廓上就能区分，不只靠颜色。

---

## 3. 方案历程

| 时间 | 内容 |
|---|---|
| 早期 | 评估过 mac 工程的现有资源：平台类素材是等距斜 45° 视角，背景图不适合做竖井背景，**决定不用** |
| M1–M4 | 全部使用程序占位图（方块、三角、箭头、心形） |
| 当前 | 计划先用 GPT 出三个方向的概念图，选定方向后再生成具体素材。用户同时在找现成素材 |

**三个候选方向**（状态：待选）

| 方向 | 主题 | 特点 |
|---|---|---|
| A. 地下矿井 | 岩壁 + 木支架、灯笼暖光、发光水晶 | 最贴合"往下走"；与角色的冒险感契合 |
| B. 魔法塔 | 砖墙、书架、药水、漂浮蜡烛、紫青魔法光 | 俏皮奇幻；与角色的头盔、光剑也搭 |
| C. 玩具工厂 | 糖果色铆钉金属墙、管道齿轮、玩具积木平台 | 与传送带、弹簧等机关最协调；明亮跳跃 |

---

## 4. 概念图提示词

用法：每个方向单独生成一张，生成时附上人物截图。通用描述 + 方向描述拼在一起，三张构图一致、只换风格，方便对比。

**通用描述**

```
Game concept art mockup, a single 16:9 gameplay screenshot of a 2D side-view vertical descending platformer. Use the attached chibi cat character as the player and match its art style exactly: cartoon, thick dark-brown outlines, flat cel shading with one shadow tone, saturated colors, slightly wobbly hand-drawn lines.
Layout: a vertical shaft in the center third of the screen, bounded by tall solid walls on the left and right; a row of sharp spikes along the ceiling at the top of the shaft; about six floating horizontal platforms at different heights inside the shaft. Platform types, each visually distinct: a normal ledge, a ledge with upward spikes, a conveyor belt with arrows, a bouncy spring platform, a cracked crumbling platform. The cat character stands on one platform near the middle.
HUD: three hearts in the top-left corner, a floor counter label at the top center.
Clean readable silhouettes, background lower in contrast than the platforms, no perspective, no isometric view.
```

**方向 A：地下矿井**

```
Theme: an old underground mine shaft. Rock walls with wooden support beams, hanging lanterns giving warm orange light, glowing crystals in the dark background, platforms made of stone ledges and wooden planks. Mood: cozy adventure.
```

**方向 B：魔法塔**

```
Theme: the inside of a whimsical wizard tower, descending floor by floor. Brick walls with bookshelves and potion jars, floating candles, purple and teal magical glow in the background, platforms made of carved stone and floating books. Mood: playful magic.
```

**方向 C：玩具工厂**

```
Theme: a colorful toy factory shaft. Riveted metal walls in candy colors, pipes and gears in the background, platforms made of painted metal and toy blocks, conveyor belts and springs feel mechanical. Mood: bright and bouncy.
```

---

## 5. 素材清单与规格

| 素材 | 建议尺寸（px） | 平铺 / 九宫格 | 接入位置 | 备注 |
|---|---|---|---|---|
| 普通平台 | 512 × 64 | 九宫格：两端收口，中间横向重复 | Platform 基础 prefab 的 Visual | 其他平台变体在此基础上覆盖 |
| 尖刺条 | 512 × 64 | 横向无缝平铺 | 尖刺平台的 Spikes；天花板尖刺（翻转） | 一张图两处用 |
| 传送带平台 | 512 × 64 | 九宫格 | Platform_ConveyorLeft / Right 的 Visual | 左右共用，靠翻转区分方向 |
| 弹簧平台 | 512 × 96 | 九宫格或固定宽度 | Platform_Spring 的 Visual | |
| 易碎平台 | 512 × 64 | 九宫格 | Platform_Fragile 的 Visual | |
| 墙面 | 256 × 256 | 四方向无缝平铺 | LeftWall / RightWall | |
| 背景 | 1024 × 1024 | 纵向无缝平铺 | 新增背景物体（在摄像机后方） | 对比度低于平台 |
| 心形（满） | 128 × 128 | — | HUD 的 Fill | |
| 心形（空） | 128 × 128 | — | HUD 的 Heart 底图 | 半心继续用填充实现 |
| UI 面板 | 256 × 256 | 九宫格 | 暂停 / 结算面板底 | |
| UI 按钮 | 256 × 96 | 九宫格 | 各按钮底 | |

**与碰撞框的关系**：碰撞框代表平台的物理大小，贴图可以略大（如带阴影、装饰），换图后在编辑器里对着新图调碰撞框和 Visual 的位置，不在代码里改。

---

## 6. 素材提示词

> 这是选定方向前的通用版本（默认按方向 A 地下矿井写）。定稿后按选定方向改写，并以最终使用的版本为准。

**通用风格前缀**（每条前面都加）

```
2D side-view game asset, cartoon style matching the attached chibi cat character: thick dark-brown outlines, flat cel shading with a single shadow tone, saturated warm colors, slightly wobbly hand-drawn lines, no gradients, no text. Orthographic side view, NOT isometric, NOT perspective. Single object centered on a transparent background, PNG.
```

若工具输出不了透明背景，把 `transparent background` 换成 `solid pure magenta (#FF00FF) background`，接入时再抠图。

| 素材 | 提示词 |
|---|---|
| 普通平台 | `A floating stone ledge platform, flat walkable top with a little moss, distinct rounded left and right end caps, the middle section uniform so it can repeat horizontally.` |
| 尖刺条 | `A horizontal row of sharp metal spikes pointing up, seamlessly tileable left-to-right, no base.` |
| 传送带平台 | `A conveyor belt platform with rollers at both ends and a dark rubber belt with chevron arrows pointing right, middle section uniform for horizontal repeat.` |
| 弹簧平台 | `A bouncy platform: a short wooden plank on top of two big red coil springs, playful and springy.` |
| 易碎平台 | `A fragile cracked rock ledge platform, visible cracks and a few loose pebbles, looks about to crumble, same shape as a stone ledge.` |
| 墙面 | `Seamless tileable dark rock cave wall texture, flat front view, low contrast so it stays in the background.` |
| 背景 | `Seamless vertically tileable deep mine shaft background, dark blue-purple tones, faint wooden support beams and distant glowing crystals, low contrast, no foreground objects.` |
| 心形（满） | `A cute red heart icon with thick outline and a small white highlight.` |
| 心形（空） | `The same heart icon shape but empty: dark gray fill with the same outline.` |
| UI 面板 | `A rounded rectangle UI panel, dark wood/stone frame, plain flat center, suitable for 9-slice scaling.` |
| UI 按钮 | `A rounded game UI button, warm orange, thick outline, plain center for text, suitable for 9-slice.` |

**要点**

- 每张都附同一张参考图（人物截图；方向定稿后改为附选定的概念图），保证描边和配色统一。
- 先生成"普通平台"和"尖刺条"试风格，满意再批量生成。
- 平台类两端要有收口、中间可重复，接入时设置九宫格边界，平台宽度可任意拉长。

---

## 7. 生图工具建议

| 用途 | 推荐 | 原因 |
|---|---|---|
| 概念图 | GPT 生图 | 对构图、氛围、整体画面理解好 |
| 基础素材 | 优先 GPT（附概念图参考） | 总共十来张，能保持风格就最省事 |
| 大量变体 / GPT 风格不稳 | 本地 SD | 可控性高，但需要先配置好 |

**本地 SD 需要解决的问题**

| 问题 | 原因 | 解决办法 |
|---|---|---|
| 风格不统一 | 每张单独生成，描边粗细、配色容易跑偏 | 固定同一模型和 LoRA；用 IP-Adapter 或图生图，以选定的概念图为参考 |
| 没有透明背景 | SD 默认不输出透明通道 | LayerDiffuse 直接出透明图，或纯色背景 + rembg 抠图 |
| 平铺有接缝 | 墙面、背景、尖刺条需要无缝 | 开 tiling / seamless 选项，接入时检查接缝 |
| 形状不规整 | 平台需要两端收口、中间均匀 | ControlNet（线稿或轮廓）约束外形 |

**原则**：基础素材选定一种工具后就全部用它生成，不要混用，否则风格差异明显。

---

## 8. 接入流程

1. 生成的图放进 `Assets/Art/Shaft/Raw/`。
2. Claude 逐张打开检查：风格是否统一、视角是否正确、透明背景、平铺接缝、两端收口。
3. 设置导入参数：每单位像素数（按平台高度 0.3 单位反推）、九宫格边界、过滤模式。
4. 替换进 prefab 和场景：平台换 Visual 贴图，墙和尖刺换平铺贴图，HUD 换心形和面板。
5. 用户在编辑器里对着新图微调碰撞框和 Visual 的位置。
6. 更新本文档第 1 节（现状）和第 9 节（定稿记录）。

---

## 9. 定稿记录

| 项目 | 结果 |
|---|---|
| 选定方向 | 待定 |
| 概念图 | 待定 |
| 最终素材清单 | 待定 |
| 最终提示词 | 待定（以第 4、6 节为准，定稿时更新） |

**修改日志**

| 日期 | 内容 |
|---|---|
| 2026-12-02 | 建立文档：记录占位资源、风格基准、三个概念方向与提示词、素材规格、生图工具建议 |
