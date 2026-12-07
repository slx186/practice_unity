# 任务单 · 迷宫：火把的显示状态（看得见 / 记忆中 / 没去过）

> 设计：Claude　执行：Codex　验收：用户（在 Unity 里运行）
> 状态：**已完成，待用户按第 5 节验收**
> 先读 `AGENTS.md`、`Docs/Maze/Gameplay.md`（§2.3 视野、§4.1 空间约定、§5.4 探索记忆、MazeTorch prefab 结构表）。
> 通用要求：直接改 YAML，不写需要用户手动运行的编辑器工具；临时脚本放仓库外、用完删除；保留已有 GUID；只做本单内容，不清楚就停下来问。

---

## 1. 问题

火盆现在用受光材质（URP Lit）。它是一张朝南的竖立面片，人物站在它旁边或北边时，眼睛光贴着面片平面照、或照在背面，正面几乎不受光，变成一团黑。地标不能随玩家站位忽明忽暗。

但也不能简单改成"不受光、一直原色"：玩家离开后，火盆在暗蓝的记忆区里会像主角一样亮眼，和路的记忆不在一个档次。

## 2. 目标：火盆和路一样分三种显示状态

| 状态 | 判定 | 显示 | 给玩家的信息 |
|---|---|---|---|
| 没去过 | 探索记忆还没揭开火盆所在的位置 | 不显示（被探索记忆涂黑，和周围一起黑） | 不会提前知道火把在哪 |
| 视线内 | 眼睛光范围内，且眼睛到火把根节点之间没有墙挡（和探索记忆用同一条判定） | 原色，清晰，不受玩家站位影响 | 看清这是个火把 |
| 去过、不在视线内 | 其余情况 | **记忆色**：变暗、偏冷，和记忆区的路同一档 | 记得那里有个火把，但不抢眼 |
| 已点燃 | `IsLit` | 一直原色（自己有火光），火焰和暖光照常 | 点亮的火把是地标 |

状态切换时颜色在 0.25 秒内渐变，不跳变。

## 3. 做法

| 要点 | 做法 | 原因 |
|---|---|---|
| 火盆不受光 | `M_TorchBrazier` 改用 URP **Unlit**：Surface Opaque，Alpha Clipping 开、阈值 0.5，Base Map = `T_TorchBrazier`，Base Color 白色 | 符合 §4.1"立着的 2D 物体用不受光材质"，亮度不再取决于光的方向 |
| 没去过时隐藏 | 不写代码，交给现有的探索记忆 Decal | URP 的 Unlit 着色器也会接收 DBuffer 贴花（`UnlitForwardPass.hlsl` 里有 `ApplyDecalToBaseColor`），没去过的地方会被涂黑。火盆是竖立面片，贴花按世界 XY 取样，整张面片取的都是火盆脚下那一点的探索状态 |
| 视线判定只写一份 | `ExplorationMap` 新增 `public bool IsInSight(Vector2 point)`：点在眼睛光 Range 内，且 `Physics2D.Linecast(眼睛, 点, occluders)` 没有打到墙。`Reveal` 里现有的同样判断改为调用它 | 探索记忆和火把（以后还有 M5 的鬼怪）用同一个"看得见"的定义，不各写一套 |
| 变色 | 新的通用组件 `SightTint` 用 `MaterialPropertyBlock` 设置 `_BaseColor` | 不改共享材质，5 个火把各自变色 |

### 3.1 `SightTint`（新，`Scripts/Effects/`，通用，不带前缀）

立着的 2D 物体按"是否在玩家视线内"在原色和记忆色之间渐变。

| 字段 | 默认 | 说明 |
|---|---|---|
| `map` | — | 场景里的 `ExplorationMap`（视线判定来源） |
| `renderers` | — | 要变色的 Renderer 列表（火把里只拖 Brazier） |
| `visibleColor` | (1, 1, 1, 1) | 视线内的颜色 |
| `memoryColor` | (0.32, 0.36, 0.48, 1) | 去过、不在视线内的颜色（初始值，用户在 Unity 里对照记忆区的路调） |
| `fadeTime` | 0.25 | 渐变时间（秒） |

| 成员 | 说明 |
|---|---|
| `public bool AlwaysVisible { get; set; }` | 为 true 时固定用 `visibleColor`，不做视线判定 |
| 判定点 | 本物体自己的位置（XY）。火把里挂在根节点上，判定点就是火把脚下 |
| 开局 | 直接设为记忆色（没去过时反正被探索记忆涂黑），不从原色渐变过去 |
| 每帧 | `AlwaysVisible || map.IsInSight(transform.position)` 决定目标颜色，按 `fadeTime` 向目标颜色移动，写进各 Renderer 的 PropertyBlock |

### 3.2 其他改动

| 对象 | 改动 |
|---|---|
| `Scripts/Effects/ExplorationMap.cs` | 加 `IsInSight`（见上），`Reveal` 改为调用它，行为不变；类注释里"人物用不受光材质，不受贴花影响"改准确：Spine 着色器不接收贴花，所以主角不受影响；URP Unlit 会接收贴花，立着的道具靠这一点在没去过时隐藏 |
| `Scripts/Maze/MazeTorch.cs` | 新增字段 `sightTint`（SightTint，同物体）；`Ignite()` 里设 `sightTint.AlwaysVisible = true` |
| `Prefabs/Maze/MazeTorch.prefab` | 根节点加 `SightTint`，`renderers` = Brazier 的 MeshRenderer；`MazeTorch.sightTint` 指向它 |
| `Art/Maze/Materials/M_TorchBrazier.mat` | 改为 URP Unlit（见 §3 表格第一行） |
| `Scenes/Scene_02.unity` | Torch1～Torch5 五个实例各覆盖 `SightTint.map` → 场景里的 `ExplorationFog` 上的 `ExplorationMap` |

## 4. 文档（同一次任务内完成）

| 文件 | 章节 | 改什么 |
|---|---|---|
| `Docs/Maze/Gameplay.md` | §2.3 视野表 | "鬼怪、道具（M5）"这一行拆成两行：**火把**——按本单 §2 的四种状态显示；**鬼怪（M5）**——只在视线内显示（会移动，不能用记忆）。表下加一句：视线判定统一用 `ExplorationMap.IsInSight` |
| 同上 | §4.1 空间约定 | "立着的 2D 物体"一行补充：没去过时靠探索记忆 Decal 隐藏（URP Unlit 接收贴花）；需要区分"视线内 / 记忆中"的挂 `SightTint` |
| 同上 | §4.2 脚本表 | 加 `SightTint`；`ExplorationMap` 加上"提供视线判定 `IsInSight`" |
| 同上 | MazeTorch prefab 结构表、§5.4 | Brazier 材质改为 Unlit + `SightTint`；§5.4 补一句视线判定的复用 |
| 同上 | §6 设计决策记录 | 加行："火盆改为不受光 + 按视线在原色 / 记忆色之间渐变"，原因：受光时随玩家站位忽明忽暗；一直原色又会在记忆区里过于抢眼；三种状态和路的显示规则一致 |
| `Docs/Maze/Art.md` | §3 尺寸规格的火盆一行 | 材质改为 URP Unlit，Alpha Clipping 0.5；颜色由 `SightTint` 控制 |

## 5. 用户验收

| 看什么 | 预期 |
|---|---|
| 没去过的火把 | 看不见，和周围一起黑 |
| 走到火把附近（视线内） | 火盆原色、清晰；人物站在火盆左、右、北边时都不会变黑 |
| 离开到看不见的地方 | 火盆渐变成暗、偏冷的记忆色，和记忆区的路同一档，不抢眼；回到视线内再渐变回原色 |
| 隔着墙 | 火盆在墙另一边、眼睛看不到时是记忆色，不会因为离得近就变亮 |
| 点燃后 | 火盆一直原色，火焰和暖光正常 |
| 记忆色合适吗 | 不合适就在 prefab 里调 `memoryColor`，以 prefab 为准 |

---

## 完成记录（执行者填写）

| 完成日期 | 和本单不一致的地方 / 遗留问题 |
|---|---|
| 2026-12-07 | 按任务单实现并同步第 4 节文档。Unity 6000.3.12f1 的 Direct3D 11 批处理检查通过：5 个火把均绑定同一 ExplorationMap；未探索的火盆采样为黑色，东侧与北侧视线内保持原色，经过探索后隔墙渐变为记忆色，超出光源范围点燃后仍恢复并保持原色。记忆色与周围地面的整体观感待第 5 节验收。 |
