# 迷宫逃脱 · 玩法与技术

> 场景：`Assets/Scenes/Scene_02.unity`　引擎：Unity 6000.3（URP 2D Renderer、2D 物理、Tilemap、Input System）　平台：PC，基准分辨率 1920 × 1080
> 状态：**M1 白模**。本文档随代码同步维护：玩法或代码有改动时，在同一轮更新对应章节。

---

## 1. 概述

**一句话**：玩家在一座预先做好的黑暗迷宫里，靠有限的视野一点点摸索路线，最终找到出口逃出去。

**参考**：[10 Blaze Escape](https://rawg.io/games/10-blaze-escape)（3D 第一人称）。只参考它的**流程模式**（在迷宫中探索 → 完成目标 → 逃出，期间有威胁追赶），不照搬具体玩法和美术。

**核心循环（当前范围）**：探索迷宫 → 视野受墙遮挡，看不到墙后 → 找路 → 到达出口 → 胜利。

**后续扩展（待定）**：逃出条件（火把，或机关解谜）、鬼怪追逐（类型和数量都不限）、伤害机关与生命值、躲藏。

**里程碑**

| 阶段 | 内容 | 状态 |
|---|---|---|
| M0 | 文档、Renderer2D、场景骨架 | 完成 |
| M1 | 迷宫 Tilemap（白模）、玩家俯视移动、冲刺与体力、相机跟随、Y 排序遮挡 | 已实现，待在 Unity 里验证 |
| M2 | 视野：暗环境 + 玩家光源 + 墙体阴影 | 未开始 |
| M3 | 出口与流程（开始 / 暂停 / 胜利 / 重开） | 未开始 |
| M4 | 逃出条件（火把或机关解谜，待定） | 待设计 |
| M5 | 威胁：鬼怪 AI、伤害机关、生命值、失败流程 | 待设计 |
| M6 | 氛围（音效、暗角、心跳）、正式美术 | 待设计 |

---

## 2. 玩法规则

### 2.1 操作

| 操作 | 默认按键 | 在哪里改 |
|---|---|---|
| 移动（8 方向，斜向不加速） | WASD、方向键、手柄左摇杆 | `MazePlayer` prefab → `PlayerInputController` 的 Move |
| 冲刺（按住） | Left Shift、手柄左扳机 | `MazePlayer` prefab → `PlayerInputController` 的 Sprint |
| 开始 / 暂停 / 重开 | 未实现（M3） | — |

### 2.2 冲刺与体力

| 规则 | 默认值 |
|---|---|
| 冲刺速度 = 行走速度 × 倍率 | 行走 3 单位/秒，倍率 1.7 |
| 按住冲刺且在移动时消耗体力；站着不动按冲刺不消耗 | 每秒 30（满体力约冲 3.3 秒） |
| 停止消耗后延迟一段时间才开始恢复 | 延迟 0.8 秒，每秒恢复 20 |
| 体力耗尽进入"力竭"，恢复到一定比例前不能冲刺 | 恢复到 30% 才能再冲 |
| HUD 左下角显示体力条，力竭时变红 | — |

### 2.3 视野

M2 实现。规划：场景整体很暗，只有玩家身边一圈是亮的；光被墙挡住，墙后看不到。当前 M1 是全亮的。

### 2.4 胜负

| 结果 | 条件 | 状态 |
|---|---|---|
| 胜利 | 进入出口触发区 | M3 |
| 失败 · 被抓 | 碰到鬼，立即死亡 | M5 |
| 失败 · 血量耗尽 | 碰到伤害机关会掉血，血量为 0 时死亡 | M5 |

---

## 3. 设计原则

| 原则 | 落到本项目 |
|---|---|
| 所见即所得 | 迷宫的墙、通道位置由场景里的 Tilemap 决定；玩家的碰撞大小由 MazePlayer 上的 CapsuleCollider2D 决定。代码不另存地图数据，将来 AI 寻路也直接读 Tilemap |
| 优先用引擎能力 | 墙体碰撞用 TilemapCollider2D；遮挡用 Renderer2D 的 Transparency Sort Axis；视野（M2）用 2D Light + Shadow Caster 2D；胜利判定（M3）用 Trigger 回调 |
| 地图是预置的 | 迷宫搭好后存进场景，每次开局都一样，不在运行时生成 |
| 复用通用模块 | 主角外观沿用 Pirate prefab，嵌套在本玩法的 MazePlayer prefab 里；通用逻辑放在 `Scripts/Characters`、`Scripts/Input`、`Scripts/Effects`、`Scripts/UI`，迷宫专属逻辑以后放在 `Scripts/Maze` |

---

## 4. 技术结构

### 4.1 脚本

| 脚本 | 目录 | 职责 |
|---|---|---|
| `ICharacterMotor` | Characters | 移动组件的统一接口：输入通过它下达移动意图（`SetMoveInput`、`SetSprint`），表现层通过它读状态（`IsMoving`、`FacingX`）。`PlatformerMovement`（Shaft）和 `TopDownMovement` 都实现它 |
| `TopDownMovement` | Characters | 俯视移动：Rigidbody2D 驱动 8 方向速度；冲刺倍率；有 `CharacterStamina` 时冲刺消耗体力 |
| `CharacterStamina` | Characters | 体力：消耗、延迟恢复、力竭门槛 |
| `SpineCharacterView` | Characters | Spine 表现层，读 `ICharacterMotor` 驱动 run 动画和左右朝向（两个玩法共用） |
| `PlayerInputController` | Input | 各玩法通用：读 Move（2D）/ Sprint 输入，转交同节点的 `ICharacterMotor` |
| `CameraFollow` | Effects | 挂在 CameraRig 上平滑跟随目标。相机是它的子节点，以后加震屏只动子节点，互不干扰 |
| `StaminaBar` | UI | 按体力比例横向缩放填充条，力竭换色 |

以上都是通用脚本（放在 Characters / Input / Effects / UI，不带玩法前缀），本玩法目前还没有专属脚本。以后的专属脚本放在 `Scripts/Maze/`，其中名字看起来像通用组件的，类名以 `Maze` 开头。

**血量**：M5 加伤血机关时，直接给 MazePlayer 挂通用的 `CharacterHealth`（和 Shaft 共用），不另做一套。

### 4.2 渲染：Maze_Renderer2D

| 项 | 做法 |
|---|---|
| 渲染器 | `Assets/Settings/Maze_Renderer2D.asset`，在 `PC_RPAsset` 和 `Mobile_RPAsset` 的 Renderer List 里排第 2 个（索引 1）。只有 Scene_02 的 Main Camera 选它，默认渲染器不变，Scene_01 不受影响 |
| 排序 | Transparency Sort Mode = Custom Axis (0, 1, 0)：Y 越小越靠前 |
| 灯光 | 场景里有一个 Global Light 2D（白色，强度 1，M1 全亮）。M2 再调暗并加玩家光源和阴影 |
| 材质 | Tilemap 用 `Sprite-Lit-Default`，受 2D 灯光影响。Spine 主角用的是内置管线的 shader，不受 2D 灯光影响（见 §7） |

### 4.3 迷宫 Tilemap

```
Maze (Grid, Cell Size 1×1，原点在左下角)
├── Ground  地面；Tilemap Renderer Chunk 模式，Order in Layer = -10；无碰撞
└── Walls   墙；Tilemap Renderer Individual 模式（每格单独参与 Y 排序），Order = 0；TilemapCollider2D
```

| 资产 | 路径 | 说明 |
|---|---|---|
| `Floor` | `Assets/Art/Maze/Tiles/Floor.asset` | 普通 Tile，地面，无碰撞 |
| `Wall` | `Assets/Art/Maze/Tiles/Wall.asset` | **Rule Tile**（`com.unity.2d.tilemap.extras`），整格碰撞。规则：下方是 Wall → 用 `Wall_Top` 贴图（整张墙顶）；否则用默认贴图 `Wall_Front`（下 1.5 格墙正面 + 上 0.5 格墙顶） |
| `Maze_Palette` | `Assets/Art/Maze/Palettes/Maze_Palette.prefab` | 调色盘，里面放着 Floor 和 Wall 两枚图章。Ground 层刷 Floor，Walls 层刷 Wall |

- **刷墙**：只用 `Wall` 一枚图章，正面还是墙顶由 Rule Tile 根据下方邻格自动选，不用手动判断。
- **2.5D 的做法**：墙贴图是 1 × 2 格，比碰撞格高出 1 格，向上压住北边那一整格。墙正面 1.5 格高，比人物（约 1.1 格）高一截。玩家走到墙的北侧时，脚底的 Y 比墙大，排在墙后面，身体被墙挡住、只露出头；走到墙的南侧时排在墙前面。代价是 2 格宽的通道，北边那一行会被南边的墙盖住。
- **当前迷宫**：40 × 28 格。逻辑上是 13 × 9 个房格，通道宽 2 格，墙厚 1 格，带少量环路留给以后的追逐。玩家出生在左下角 (2, 2)。出口在 M3 加。

### 4.4 场景层级（Scene_02）

| 节点 | 内容 |
|---|---|
| CameraRig | `CameraFollow`（目标 = Player，平滑 0.15 秒） |
| CameraRig/Main Camera | 正交，Size 5.4，Renderer 索引 1（Maze_Renderer2D），背景近黑 |
| Global Light 2D | 环境光 |
| Maze | Grid + Ground / Walls 两层 Tilemap（见 §4.3） |
| Player | `Prefabs/Maze/MazePlayer.prefab` 的实例，场景里只覆盖了名字和位置（见下表） |
| HUD | Screen Space Overlay Canvas（参考分辨率 1920 × 1080）；左下角 StaminaBar（底条 + Fill） |

**MazePlayer prefab**（`Assets/Prefabs/Maze/MazePlayer.prefab`）

| 节点 | 内容 |
|---|---|
| MazePlayer（根） | Rigidbody2D（Gravity Scale 0，锁旋转）、CapsuleCollider2D（横向胶囊，脚底一条：0.72 × 0.22，偏移 y 0.11，NoFriction）、TopDownMovement、CharacterStamina、PlayerInputController |

和 ShaftPlayer 对比：物理和输入组件相同；移动组件按移动方式区分（`TopDownMovement` / `PlatformerMovement`）；ShaftPlayer 多了 `CharacterHealth` 和本玩法专属的 `ShaftLandingHeal`，MazePlayer 多了 `CharacterStamina`。
| Pirate | 嵌套的 `Prefabs/Characters/Heroes/Pirate.prefab`，只有外观 |

### 4.5 数值放在哪

目前没有 `MazeConfig`。行走速度、冲刺倍率、体力数值都是 `MazePlayer` prefab 上组件的 Inspector 字段（和 Shaft 里 `PlatformerMovement` / `CharacterHealth` 的做法一致）。等有了关卡级的纯数值（例如鬼的出现节奏）再建配置资产。

---

## 5. 关键机制实现

### 5.1 俯视移动与冲刺（TopDownMovement）

- `FixedUpdate` 里直接设置 `Rigidbody2D.linearVelocity = 输入 × 速度`，输入长度截到 1，所以斜向不会更快。
- 冲刺条件：按着冲刺键、正在移动、`CharacterStamina.TryDrain` 返回 true（力竭时返回 false）。三个条件都满足才乘以倍率。
- 朝向：只有横向输入不为 0 时才更新 `FacingX`；纯上下移动保持上一次的左右朝向（Pirate 只有侧面动画）。

### 5.2 体力（CharacterStamina）

- `TryDrain(dt)`：扣体力并记下时间；扣到 0 进入力竭。
- `Update`：距离上次消耗超过 `regenDelay` 才开始恢复；力竭状态下恢复到 `recoverRatio` 以上才解除。

### 5.3 遮挡排序

- 玩家的 Pirate prefab 在 Render 节点上有 Sorting Group，节点位置就是脚底，所以按脚底 Y 参与排序。
- Walls Tilemap 用 Individual 模式，每格按格子中心 Y 参与排序，和玩家在同一个 Sorting Layer / Order（0）里互相比较。Ground 在 -10，始终在最底下。
- 玩家碰撞框和人物美术一样宽，所以贴着竖墙时美术不会伸进墙里；需要遮挡的只有"墙在玩家南边"这一种情况。
- Scene 视图的相机用的是管线默认的 3D 渲染器，不走 `Maze_Renderer2D`。项目的 Graphics 设置（Transparency Sort Mode = Custom Axis (0, 1, 0)）也设成了按 Y 排序，所以 Scene 视图里墙和人物的前后关系和 Game 视图一致，刷地图时看到的就是实际效果。

---

## 6. 设计决策记录

| 决策 | 原因 |
|---|---|
| 新增 Renderer2D，只给 Scene_02 用 | 视野遮挡需要 2D 灯光和阴影，排序轴也要单独设。Shaft 不需要光影，继续用原来的 Universal Renderer，互不影响 |
| 迷宫预置，不随机生成 | 解谜和追逐需要精心设计的路线；也符合"所见即所得" |
| 主角沿用 Shaft 的 Spine 角色 | 复用现有资源；俯视下只用侧面动画 |
| 生命值、鬼、机关、躲藏延后 | 先把迷宫、视野、逃出的基础流程跑通，再决定逃出条件走火把路线还是机关解谜路线 |
| 视角借鉴星露谷（3/4 俯视），但不做像素风 | 需要纵深感，美术风格另定 |
| 新建 `TopDownMovement`，不改 `PlatformerMovement` | 后者是平台跳跃逻辑（重力、单向平台、击落），和俯视移动没有共同点；两者共用 `ICharacterMotor` 接口，`SpineCharacterView` 只写一份 |
| 血量不拆分，以后直接复用通用的 `CharacterHealth`；Shaft 的平台移动改名为 `PlatformerMovement` | 两个玩法的差异体现在"挂了哪些组件"上，组件本身不分玩法；移动组件按移动方式命名，和 `TopDownMovement` 对称，在 prefab 里一眼分清 |
| 输入组件各玩法通用（`PlayerInputController`），删掉了 `TopDownInputController` | 输入只是"按键 → 移动意图"，和玩法无关；两个玩法各写一份是重复实现。移动组件用不到的输入（平台跳跃的纵向、冲刺）由移动组件自己忽略 |
| 英雄 prefab 只有外观，每个玩法有自己的玩家 prefab（MazePlayer / ShaftPlayer）嵌套英雄 | 最初在场景里对 Pirate 实例删组件再加组件，结构混乱。物理、碰撞框、移动属于玩法，不属于角色长相；换英雄只换嵌套子物体，不用为"英雄 × 玩法"建一堆变体 |
| 墙用 Rule Tile，调色盘只放 Floor 和 Wall 两枚图章 | 最初用两枚普通墙 Tile，刷图时要手动判断用正面还是墙顶，容易刷错；Rule Tile 根据邻格自动选，也是 Unity 2D 项目刷墙的常规做法 |
| 地面去掉棋盘格，只用一枚 Floor | 棋盘格是脚本生成时加的，手工刷图不会这样做；地面贴图自带格线，移动仍然看得出来 |
| 墙贴图比碰撞格高 1 格（墙正面 1.5 格） | 用来做"走到墙后被挡住"的立体感。最初只高 0.5 格、正面 1 格，实际看墙比人物矮、压迫感不够；加高后墙比人高，代价是 2 格宽通道的北边一行被盖住。如果太挤，以后把通道加宽到 3 格（要重刷迷宫） |
| 项目全局排序也设为按 Y（Graphics → Transparency Sort Mode = Custom Axis (0, 1, 0)） | Scene 视图相机不用 `Maze_Renderer2D`，原先按默认规则排序，墙与墙、墙与人物的叠放顺序是乱的，刷地图时看到的和游戏里不一样。Shaft 的前后关系主要靠排序层级数字决定，受影响很小 |
| 玩家碰撞框改为横向胶囊，宽度约等于人物美术宽度（0.72） | 原先 0.44 宽的方框比美术窄，贴着竖墙走时美术伸进墙里，忽前忽后地穿模；方框在墙角和格子接缝处也容易卡住。胶囊两端是圆的，能顺着墙角滑过去 |
| 相机拆成 CameraRig（跟随）+ Main Camera（子节点） | 跟随和以后的震屏各改各的位置，不冲突 |
| 冲刺力竭后不要求松开按键 | 力竭期间本来就冲不了，恢复到门槛后继续按着即可冲刺，规则更简单 |

---

## 7. 待定事项

| 事项 | 选项 | 什么时候定 |
|---|---|---|
| Spine 主角在 2D 灯光下的表现 | (a) 保持现状不受光：主角永远清晰，自身光源只照亮环境（推荐先这样）；(b) 引入 Spine 官方 URP shader 包，让主角也受光 | M2 |
| 逃出条件 | 火把路线（仿 10 Blaze Escape）或机关解谜 | M3 之后 |
| 躲藏机制 | — | M5 设计时 |

---

## 8. 注意事项与待办

- **改迷宫**：用 Tile Palette 打开 `Maze_Palette`。Active Tilemap 选 Walls 刷 / 擦 Wall；选 Ground 刷 Floor。新开出来的通道记得在 Ground 层补上地面。
- **镜头大小**：Main Camera 的 Orthographic Size 是 5.4（画面高 10.8 格），视野和恐怖感在 M2 再调。
- **Scene_02 迷宫是脚本一次性生成后写进场景的**，生成脚本没有保留；以后就以场景里的 Tilemap 为准。
