# 迷宫逃脱 · 美术方案

> 场景：`Assets/Scenes/Scene_02.unity`
> 状态：**白模阶段**，火把已接入手绘风格的贴图，待 Unity 画面验收。场景采用 3D 空间和 2D 美术，墙是贴图方块，角色是竖立的 Spine。

---

## 1. 现状

| 项 | 状态 |
|---|---|
| 主角 | 沿用 Shaft 的 Spine 角色 Pirate（`Assets/Art/Characters/Heroes/Pirate`），只有侧面动画 |
| 迷宫 | 白模：墙是 3D 方块（`Prefabs/Maze/Wall.prefab`），墙顶纯色材质 `M_WallTop`，南面贴砖墙图 `Textures/T_WallFront.png`（128 × 154）；地面是一整块面片，平铺 `Textures/T_Floor.png`（128 × 128）。调色盘预览图 `Tiles/Wall_Preview.png` |
| 火把 | 火盆用手绘风格的 `T_TorchBrazier.png` 立牌，由视线和探索记忆决定显示颜色。点燃后火盆保持原色，并显示随暖光轻微跳动的 `T_TorchFlame.png` |
| 鬼怪 | 白模为半透明的竖椭圆立牌，材质 `M_GhostPlaceholder`，由 `SightTint` 淡入淡出 |
| 出口 | 白模：锁定时为暗红色门（`M_ExitDoorLocked`）和红光，开启时为冷青色门（`M_ExitDoor`）和冷青色引导光 |
| 界面 | MazeHUD 沿用 Shaft 的面板和按钮贴图。火把头顶的徽章使用程序绘制的圆底和圆环，锁门提示加自适应底板 |
| 概念图 | 未做，等基础玩法跑通后再生成 |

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
| 鬼怪 | 白模用 `T_UICircle.png` 拉成竖椭圆；玩法确定后生成正式素材 |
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

### 4.2 后期处理

原图存 `ArtSource/Maze/Raw/`（不进 Assets）。逐张检查画风（和 Pirate 一致）、视角（3/4 俯视的正面）、内容（火盆里没有火、没有地面和投影），不合格重新生成。工具出不了透明背景时，火盆用纯品红底（#FF00FF）、火焰用纯绿底（#00FF00），抠图并去色边。裁到物体边界、四周留 4 px 透明；保留真透明通道，等比缩放并用透明像素补齐规格，底部留 4 px。透明像素的 RGB 统一为描边色。火盆和火焰按 Default、Clamp、Mip Maps、双线性和 Alpha Is Transparency 导入；徽章按 Sprite Single 导入，关闭压缩和 Mip Maps。

---

## 5. 定稿记录

暂无。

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
