# 《暖阳小牧场》四项改造验收报告

- 验收日期：2026-12-12
- 工作区：`D:\Project\tuanjie\Cozy-mow-ranch`
- 当前结论：**四项代码改造已落地，最新编辑器脚本编译通过；完整实机验收尚未完成。**
- 验证边界：未启动第二个团结实例，未关闭或重建当前编辑器场景，未把历史预览图、历史场景统计或静态代码推断冒充实机结果。
- 环境差异：任务基线为 Tuanjie 1.11.1 / `2022.3.62t18`，当前实际运行编辑器为 `2022.3.62t19`（进程 PID 11720）。本轮结果以 t19 为准，尚未补做 t18 对照。

## 1. 验收状态总览

| 项目 | 代码落地 | 当前已验证 | 尚待完成 |
|---|---|---|---|
| 牧草四象限默认全解锁 | 完成 | 编译、存档迁移规则静态检查、旧存档/null 测试代码 | Test Runner、开局与旧存档实机、割草/再生/货车收草录屏 |
| Meshy 全场景与 Prefab 轴向巡检 | 工具及 D01–D03 构建朝向修正完成 | 编辑器脚本编译、扫描范围和安全修复规则静态检查 | 在编辑器实际执行巡检、复核 REVIEW、生成完整 `.md/.csv`、实机确认动物和模型正面 |
| 鸡/羊/牛三级扩建 | 完成 | 编译、尺寸/容量/食槽/踏板坐标规则检查、JSON 解析 | 场景重建、三农场 LV.1→LV.3 扣款/动画/AI/存档实机与截图 |
| 叫卖范围圈与头顶 CD 条 | 完成 | 编译、状态规则检查、URP 透明 Shader 与禁用 API 静态检查 | 场景重建、同屏截图、生效/闪光/冷却录屏、Profiler 零 GC 验证 |

**因此，本报告是“代码与编译阶段验收记录”，不是全部实机项目已经通过的最终放行证明。**

## 2. 变更清单

### 2.1 主要脚本、配置与 Shader

- `Project/Assets/_Game/Scripts/Rules/RanchGameplayRules.cs`
- `Project/Assets/_Game/Scripts/Ranch/RanchGameManager.cs`
- `Project/Assets/_Game/Scripts/Ranch/RanchGameManager.Simulation.cs`
- `Project/Assets/_Game/Scripts/Grass/RanchGrassSystem.cs`
- `Project/Assets/_Game/Scripts/Save/RanchSaveSystem.cs`
- `Project/Assets/_Game/Scripts/Ranch/AnimalPenExpansionRig.cs`（新增）
- `Project/Assets/_Game/Scripts/Ranch/PenGroundController.cs`
- `Project/Assets/_Game/Scripts/Ranch/PlanDLogicGizmosDrawer.cs`
- `Project/Assets/_Game/Scripts/Ranch/StreetShoutFeedback.cs`（新增）
- `Project/Assets/_Game/Scripts/UI/RanchUIManager.cs`
- `Project/Assets/_Game/Scripts/Editor/MeshyAxisAuditWindow.cs`（新增）
- `Project/Assets/_Game/Scripts/Editor/Stage1ArtSceneBuilder.cs`
- `Project/Assets/_Game/Shaders/StreetShoutFeedback.shader`（新增）
- `Project/Assets/_Game/Resources/economy_v9.json`
- `Project/Assets/_Game/Tests/EditMode/RanchGameplayRulesTests.cs`

Unity 为新增脚本、Shader 和目录生成的 `.meta` 文件应保留。本轮未新增独立 Prefab；扩建表现由 `Stage1ArtSceneBuilder` 组合既有 Prefab 与生成几何，必须在场景重建后核验。

### 2.2 牧草全解锁与旧存档兼容

- 新游戏默认四块草场全部为 `true`，重置和读档都会执行全解锁迁移；旧存档字段仍保留，null 数组安全返回。
- 存档版本更新为 `904`，未删除旧 `plotsUnlocked` 序列化字段。
- 割草、成熟草搜索、割草工与草渲染路径不再按分块锁状态拒绝草场；原公开 API 参数保留以避免接口断裂。
- 不再生成草场分块解锁踏板，遗留锁头覆盖层只执行隐藏；中央草场保留草质升级。
- 原分块引导改为 `c2_harvest_all`：“在四象限草场累计收割 40 份鲜草”。

### 2.3 Meshy 轴向巡检与安全修正

- 新增菜单：
  - `CozyMow/Stage1/Meshy Axis Audit && Safe Fix`
  - `CozyMow/Stage1/Meshy Axis Audit (Report Only)`
- 批处理入口：`CozyMowRanch.Editor.MeshyAxisAuditWindow.BatchAuditAndFix`；本轮没有另开实例调用。
- 扫描范围：`Assets/_Game/Art/Models/`、`Assets/_Game/Prefabs/`、Meshy Prefab 目录、Stage 1 主场景，以及额外的 `Assets/Art/Models/Meshy_Hero/`。
- 自动修正仅针对 Prefab 的直接模型子节点：Bottom-Center Pivot、负缩放和已知 Yaw；源 FBX 旋转保留，朝向按 `Quaternion.Euler(0, yaw, 0) * sourceRotation` 乘算。
- Humanoid、未知正面、非均匀缩放及场景根节点不做盲目自动旋转，标为 `REVIEW` 或仅记录信息。
- 本地 `E03` 是 `ShopShell`，鸡舍实际为 `C05_ChickenCoop`；报告保留该命名差异，不重命名资产。

### 2.4 三大农场三级扩建

- 显示等级 LV.1/LV.2/LV.3 对应内部存档索引 0/1/2。
- 尺寸固定为 `8 / 12 / 16 m × 5.2 m`，东侧锚点不动，仅向西扩建；动物漫游边界四周内缩 `0.60 m`。
- 东围栏、东侧主食槽和主路投喂逻辑使用固定锚点；动物进食目标不再依赖扩建后的中心位置。
- 升级事务包含余额与满级检查、扣款、等级更新、地表和围栏联动、食槽等级提升、动物补至新容量、位置 Clamp 与自动存档。
- 读档先恢复扩建边界，再按已保存数量和容量生成动物，避免在旧边界内生成后越界。
- 各农场独立停止旧地表 Coroutine，扩建 Rig 也会停止旧动画，避免快速连续升级竞争。
- LV.2 包含第二食槽、B03 和第二鸡舍；LV.3 包含 B08、B09（鸡场使用 0.65 Prefab）与 B03，新增挂件有 Pop-in。
- 南门踏板统一在南围栏外 `0.2 m`，X 均为 `-7.6`：牛 `Z=16.4`、羊 `Z=9.4`、鸡 `Z=2.3`。
- 升级按钮显示目标等级与目标动物容量。

JSON 实际解析结果：

```text
CAPS {'chicken': [3, 5, 7], 'sheep': [2, 4, 6], 'cow': [2, 4, 6]}
EXPAND {'chicken': [0, 160, 475], 'sheep': [0, 375, 1050], 'cow': [0, 900, 2250]}
UNLOCK sheep=240, cow=670
SHOUT {'trigger_min_y': 1880, 'interval_sec': 6, 'active_sec': 1.2, 'radius_px': 190}
```

### 2.5 叫卖反馈

- `StreetShoutFeedback` 在玩家对象上由 `Stage1ArtSceneBuilder` 挂载并绑定 `RanchGameManager`。
- 半径动态读取同一 SSOT：`190 px = 4.75 m`；圆环外半径按该值缩放，世界高度 `Y=0.03`。
- 预建 64 段圆环和 Billboard Quad；生效状态为绿色，冷却为橙色，结束闪光时长 `0.18 s`，随后隐藏。
- 使用 `MaterialPropertyBlock` 与 `sharedMaterial`，没有运行时 `renderer.material`、URP Decal、ComputeShader 或 TextMesh。
- 头顶条复用网格与材质，不做逐帧字符串拼接。
- “逐帧零 GC”目前只是代码结构检查结论，**尚未由 Unity Profiler 证实**。

## 3. D01–D03 朝向修正清单

以下为构建器中的明确代码修正，不等于全场景模型巡检已经完成：

| 资产 | 构建入口调用 | 修正前 | 修正后 | 当前状态 |
|---|---|---:|---:|---|
| `D01_BakeryOven` | `PlacePrefabFit(..., 2.05f, yaw, ...)` | `-90°` | `180°` | 代码已落地，待重建与正面截图 |
| `D02_LoomMachine` | 同上 | `-90°` | `180°` | 代码已落地，待重建与正面截图 |
| `D03_CheeseMachine` | 同上 | `-90°` | `180°` | 代码已落地，待重建与正面截图 |

### 完整巡检报告状态

`Docs/Design/Meshy_Axis_Audit.md` 与 `Docs/Design/Meshy_Axis_Audit.csv` **目前尚未生成**。它们只会在当前编辑器实际运行巡检工具后由工具写入，本报告不虚构异常资产数量、修复数量或 REVIEW 清单。

建议先执行只读巡检并审查结果，再在安全修复窗口勾选“应用安全修复”。安全修复会写 Prefab，执行后需检查差异、重建场景并实机复核；对 REVIEW 项不得仅凭欧拉角猜测模型正面。

## 4. 本轮实际验证结果

| 检查 | 结果 | 证据与边界 |
|---|---|---|
| 最新脚本编译 | **通过** | 当前编辑器刷新后日志出现 `*** Tundra build success (1.91 seconds), 17 items updated, 765 evaluated`；运行、编辑器、规则及测试程序集均于 01:45 更新 |
| 最终源码覆盖 | **通过** | `StreetShoutFeedback.cs`、`Stage1ArtSceneBuilder.cs`、`RanchGameManager.Simulation.cs`、`RanchGameplayRules.cs` 的修改时间均早于对应最新程序集；`Assembly-CSharp.csproj` 已包含叫卖组件 |
| C# / Shader 编译错误 | **未发现** | 最新日志无 `error CS`、无 Shader error；只有既有 `CozyCameraFollow.cs(24,40)` 的 `CS0414` 未使用字段警告 |
| EditMode 测试 | **31 项已编写，未实跑** | 源码识别到 31 个 `[Test]`；没有 Test Runner 结果，不能记为 31/31 通过 |
| JSON 解析及关键 SSOT | **通过** | 实际输出见 2.4；文件为 `Resources/economy_v9.json` |
| 定向 `git diff --check` | **通过** | 只有 LF→CRLF 提示；未批量处理仓库中既有场景尾随空白和日志 EOF 问题 |
| 草场分块锁条件 | **静态通过** | `RanchGrassSystem` 未检出按 `PlotsUnlocked/plotsUnlocked/IsPlotUnlocked` 拦截的条件 |
| 叫卖高频禁用项 | **静态通过** | `LateUpdate` 未检出 `.material`、Decal、ComputeShader、TextMesh、GetComponent、Find、Instantiate 或 LINQ |
| Shader 基础规则 | **静态通过** | URP Tag、`Blend SrcAlpha OneMinusSrcAlpha`、`ZWrite Off` 均存在 |
| 独立旧 MSBuild | **不作为业务结论** | 系统旧编译器不支持工程 C# 9，报 `CS1617 /langversion 9.0`；以团结自身编译结果为准 |

## 5. 未验证矩阵与实机采集清单

| 验收项 | 当前状态 | 必须采集的结果 |
|---|---|---|
| 31 项 EditMode 测试 | 未执行 | Test Runner Run All 结果与失败详情，目标 31/31 |
| 开局四草场全解锁 | 未实机 | 开局全景截图；玩家/割草机跨四象限割草短片；再生与货车收草过程 |
| 旧存档迁移 | 未实机 | 含旧锁定值的存档加载前后状态、无 NullReference 的 Console 记录 |
| Meshy 全量轴向/Pivot | 未执行工具 | 自动生成的 `.md/.csv`、REVIEW 项人工结论、D01–D03 正面截图、动物行走短片 |
| 三农场扩建 | 未实机 | 每农场 LV.1/LV.2/LV.3 对照图，扣款、容量、食槽、固定东锚与踏板无遮挡画面 |
| 连续升级与读档 | 未实机 | 快速连续升级无动画竞争、LV.3 保存重进后边界/动物/挂件一致 |
| 叫卖反馈 | 未实机 | 范围圈与头顶条同屏截图；生效→闪光→冷却→隐藏短片；半径与实际吸引范围对照 |
| Play Mode Console | 未验证 | 完整操作期间零报错记录；当前“无错误”只限编辑器编译日志 |

建议录屏时长每段 20–40 秒，保持游戏画面与 Console/Profiler 关键读数可辨认。本轮未新增截图或录屏文件。

## 6. 性能红线回填表

| 指标 | 红线 | 本轮实测 | 待回填位置 |
|---|---:|---|---|
| 视锥内总三角面（含阴影/描边/草） | ≤ 100k Tris | 未测量 | 重建后 Stats / Frame Debugger：____ |
| Opaques DrawCalls / Batches | ≤ 50 | 未测量 | 重建后 Stats / Frame Debugger：____ |
| 实时阴影投射体 | ≤ 30 | 未测量 | 场景帧账单：____ |
| 叫卖反馈逐帧 GC | 0 B | 未测量 | Profiler 连续叫卖与冷却采样：____ |
| Play Mode Console | 0 Error | 未验证 | 完整实机回归日志：____ |
| WebGL 2.0 URP Decal | 禁止 | 静态未使用，未出包 | WebGL 构建与真机：____ |

历史 `Stage1SceneStats.txt` 或旧预览中的 Tris/Batches 不属于本轮结果，禁止直接填入上表。

## 7. 后续执行顺序

1. 在当前 t19 编辑器运行 Test Runner 的全部 EditMode 测试，记录真实通过数。
2. 先运行 Meshy 只读巡检，审查 REVIEW；确认安全修复范围后再执行修复并保存自动报告。
3. 点击 `CozyMow/2. Build Stage 1 3D Scene (ArtSource Models)`，确认本轮所有表现修改在重建后仍存在。
4. 进入 Play Mode，按第 5 节采集草地、扩建、叫卖、存档和模型朝向的截图/录屏。
5. 用 Profiler 与帧账单回填第 6 节；只有所有必验项有真实证据后，才将总状态改为“实机验收通过”。
