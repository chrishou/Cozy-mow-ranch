# 暖阳小牧场 · 开发交接规范

适用范围为本仓库的 Stage 1，当前基线 V110。目标平台为抖音、微信、小红书小游戏。引擎工程在 `Project/`，打开前核对 [ProjectVersion.txt](Project/ProjectSettings/ProjectVersion.txt)。当前为团结引擎 1.11.2（2022.3.62t19）、URP Mobile、Legacy Input Manager。沿用 `UnityEngine.Input`。

## 开工先读

1. [进度与测试](PROGRESS.md)记录已验证项和待办。[GDD](Docs/Design/暖阳小牧场%20Stage1%20—%20核心游戏设计文档%20%28GDD%29.md)定义玩家体验和验收条件，[地图](Docs/Design/Stage1_V106_Map.svg)用于查路线。
2. [建造表](Project/Assets/_Game/Resources/V10_3/v10_3_plots.csv)、[配方表](Project/Assets/_Game/Resources/V10_3/v10_3_recipes.csv)、[资源表](Project/Assets/_Game/Resources/V10_3/v10_3_resources.csv)管理相应参数。查实际行为时读调用代码，尤其是起步产线、任务、清障和存档恢复。`V10_3` 是资源加载路径，`V105_StarterLayout` 是既有锚点名。
3. [美术资源总表](Docs/Art/Art_Assets_V10.csv)登记当前资产和来源，[风格指南](Docs/Art/Art_Style_Guide.md)说明人物、环境和性能要求，[待办](Docs/Art/Stage1_未制作美术资源缺口总清单.md)只列尚需处理的问题。
4. 先查工作区差异，保留已有改动。多人接力时注明修改的场景节点、Prefab、接口、配置和测试。历史档案、生成记录及讨论稿仅供追溯。

## 主场景与代码

- 唯一主场景为 [Stage1_Ranch.scene](Project/Assets/_Game/Scenes/Stage1_Ranch.scene)。原地修改目标节点和资源，保留手调变换、引用、GUID、碰撞体和交互锚点。不要清空场景、整棵 Canvas 或运行全量场景生成器。编辑期不持久化静态合批。
- 修改现有生成资源时同步其实际生成逻辑。静态资产保留可编辑节点，动态顾客、农活道具和水岸网格在所属系统内维护，检查进入、卸载和再次进入。避免在 Awake 或 Start 覆写无关手调位置。不要把重新生成场景交给制作人。
- 运行时代码在 `Project/Assets/_Game/Scripts/`，命名空间 `CozyMowRanch`。编辑器代码隔离在 `Editor/`。从 `Ranch/RanchGameManager.V10.cs` 进入 `Ranch/V10/RanchV10System`。新配置沿用现有表或 ScriptableObject，保持存档字段、枚举序号与资源键兼容。
- `TomatoLoop`、`FarmTiles` 管起步种植和营救，`World` 管动物、顾客与收银，`Customers` 管装扮，`V103` 和 `EditablePlotZone` 管扩建。修改建造费用后从仓库根目录执行 `python Tools/sync_stage1_plots.py --write`，检查差异后执行 `python Tools/sync_stage1_plots.py`。保留 GDD 的 `V106_COSTS` 起止标记，另行同步 Word。
- 保留首单一捆、首次升级前留三杯、双队独立、两桥分区、暂停结清搬运及恢复不补算离线加工。玩法变更同步更新 GDD 和对应测试。

## 美术与性能

- 主角与 20 套 NPC 外观共用 `01_BaseCharacter_Rigged`、Humanoid、步行动作及身体世界缩放。比对 `sharedMesh` 和 `lossyScale`。年龄、职业和 VIP 身份不改变体型。服装使用 `_TOWN_OUTFIT` 和 MaterialPropertyBlock，挂件按 Look 缓存，头饰跟 Head，胸背件跟 Chest 或 Spine。雇员调岗保留外观。
- 导入模型保留 FBX 自身扶正旋转，外层根节点归正，叠加水平朝向，正面 +Z、脚底 y=0。动作按 30 fps、Humanoid、共用母体 Avatar 导入。先在世界空间摆正挂件，再 `SetParent(bone, true)`。保护已定稿模型轮廓、接缝、法线和 UV。只对源高模按对应制作流程处理，避免重复减面。
- 热路径缓存引用与容器，避免逐帧分配、LINQ、查组件及高频拼接字符串。草地用纯数据与 `DrawMeshInstanced`，单批至多 1023，无逐株对象和碰撞体，不依赖 Compute Shader。作物静态预览与运行时网格避免叠画。
- 主光单级联、1024 阴影图、基准距离 45 米，关闭 HDR、Depth Texture 和 Opaque Texture。地表植被与接触影分开合批，水面、岸景倒影和云层另计。适当增加近景面数前后用同机同帧位比较 CPU、GPU、内存、批次和面数。
- 项目预算为 WASM ≤4 MB、首包资源目标 15–20 MB、运行内存 ≤300 MB。逐平台记录实测。激励视频走 `IAdService` 抽象，编辑器使用模拟实现。禁止 Banner 和强制插屏。

## 界面与交付

- 沿用 `RanchUIManager` 的 UGUI 配置，`Scale With Screen Size`、1080×2400、`matchWidthOrHeight = 1`。沿用 SafeAreaRoot、平台胶囊留白和弹性锚点，弹窗和列表适应窄屏，长文案可控换行。世界标签在模态框下方。新增静态面板优先保留编辑器可编辑结构。
- UI 改动检查 1080×1920、1080×2400、3∶4，覆盖顶部、底部、满队订单、长数字和弹窗遮挡。角色改动看正背面、移动、作业与完整排队。地形改动走两座桥和三处池岸。
- PlayMode 选择 `CozyMowRanch.Tests.Stage1V106PlayModeTests`，沿用隔离存档。记录实际执行范围、通过数及未验证平台。文档改动检查链接、配置和对应 Word、CSV、Excel 内容。最后更新 [PROGRESS.md](PROGRESS.md)，避免提交 Library、日志、用户设置或机器本地路径。
