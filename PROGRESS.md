# Cozy Mow Ranch 进度交接

[2026-12-31 01:20 | Antigravity] 改动模块：「晨光草原 / Sunrise」美术风格收口、MeadowDetails Early-Z 修复与规范沉淀
- 修改/新增文件：修复 `MeadowDetails.shader` + `RanchMeadow.cs` 不透明通道关闭 Alpha Blend（`Blend One Zero` 恢复移动端 Early-Z）；提炼全套美术与渲染规范写入 `Docs/Art/Art_Style_Guide.md`（第 7 节）、`agent.md` 与 `Docs/Design/AGENTS_多Agent协作与全流程制作铁律总宪法.md`；清理 `verification/` 临时对比图/日志并提交本轮美术改动。
- 接口/Prefab/红线影响：无序列化字段变更；URP 主光阴影基线定稿为 `1024 / 1 Cascade / 45m`（相机动态联动），`CropVisualRoot` 隐藏改由 3 批 `CropTuftMesh` 实例化渲染，`RanchMeadow` 维持 2 DrawCall。

[2026-12-18 03:10 | Kimi] 改动模块：鸡卡 LV2「空气门」最终根因修复——围栏动物豁免 NPC 穿门路点逻辑（响应 02:18「门没问题但鸡依然卡住」+ 录屏 37 帧分析）
- 根因（录屏 10fps 全帧 + 场景 YAML + 代码三方实锤，非碰撞体）：鸡整场钉在 (-6.3,-5.5)×(4.1,5.6) 一带微抖、永不散步——该点正是 `ComputePenGateWaypoint` 的**幻影西门路点** (gateX+0.35, c.z)=(-5.95, 4.8)。该函数本为 NPC 设计：拿 **LV1 尺寸**矩形（center±4.75/±2.62，硬编码半宽）判断「进出栏」，动物在 LV2 西侧新空地（x<-6.3）采样的巡逻目标被误判为「栏外」，每帧被强行路由到早已拆除的 LV1 西围栏门口空转；东侧目标又被反向路由拖回，形成「卡在空气门上来回摇摆」。已排除项：鸡舍（ChickenCoop_1/2 预制体零碰撞体）、鸡蛋/粪便（SpawnPrimitiveToken 销毁 Collider）、LV1 残留围栏碰撞体（forPenAnimal 按名跳过）、动物预制体（PF_Meshy_Chicken 仅 MeshRenderer）、安全边界（rig.GetSafeWorldBounds 按 LV2 实时计算 x∈[-8.75,1.65] 正确）。
- 修改 `RanchGameManager.Simulation.cs`（3 处，原地增量）：
  ①`MoveEntity`：steerTarget 改为 `avoidObstacles && !penAnimal` 才走 `ComputePenGateWaypoint`——围栏动物直线走向目标（ClampAnimalInsidePen 本就硬钳制在栏内，无需也不应套用 NPC 穿门）；NPC/helpers/顾客行为不变。
  ②`MoveEntity` 切线滑动兜底分支补传 `penAnimal`（原默认 false 会让动物在滑动分支把围栏碰撞体当实体，行为不一致）。
  ③`RebuildPenObstacles` 障碍关键字增补 `Coop`（ChickenCoop_1/2，预制体实例根含 MeshRenderer，LV1 时随 Props_LV2 组休眠自动排除）/`Awning`/`Processor`（Processor_Chicken 机身），渲染包围盒含 0.2m 余量登记为禁入矩形；无自身渲染器时退化为子渲染器合集。
- 校验：括号配平 OK。待验收：鸡/羊/牛 LV2 后在整个围栏（含西侧新空地）均匀散步、不再聚集原 LV1 西线、不再穿过鸡舍/加工机机身。

[2026-12-18 01:50 | Kimi] 改动模块：围栏三 Bug 根治——第二食槽禁用 / 幻影碰撞墙重建 / 升级圈对齐修正（场景级根因，运行时增量修复）
- 根因（全部经场景 YAML 实锤）：①`Trough_*_2`（-4.05, 围栏中南门后）藏在 `Props_*_LV2` 组随升级激活，east 食槽 (1.8, 东侧) 之外的重复食槽；②旧工具生成的 `FenceLineCollider` 子物体**世界位置/朝向残留**——鸡场 LV2 北栏碰撞体 AABB 在 z[4.64,4.96]（围栏正中间一堵东西向 phantom 墙，视觉在 z=7.4），羊场 SE/SW 栏碰撞体在 z≈6.7 伸进鸡场北带（视觉在 z=9.9），即"空气墙"；③升级圈门外方向写反（南门在 z=centerZ-2.6 一线，门外是更小 z，原写成 +1.05 压进门内）。
- 修改 `RanchGameManager.Simulation.cs`：新增 `DisableDuplicatePenTroughs(rig)`（禁用 Trough_*_2，东槽保留）+ `SyncPenFenceCollidersToVisuals(rig)`（每段 Fence[N/S/E/W/SW/SE]_LVn 的 FenceLineCollider 从当前渲染包围盒重建：世界轴对齐 identity 旋转、center=包围盒中心、size=max(0.32,包围盒)、高 1.6、保持父随扩建动画；南门/组根节点 Fences_*/FenceLineCollider 自身跳过；视觉缺席则禁用碰撞体）；`SyncPenManagePadToGate` 门外偏移改 `gp.z - 1.05`；三者在 `ApplyPenExpansionState` 内每次初始化/升级执行（Start 经存档/重置路径已全覆盖，无新菜单、无 Edit Mode 合批）。可行走边界本就由 GetPenSafeBounds 按 rig 当前等级实时计算（0.80m 内缩），非写死。
- 校验：括号配平 OK。待验收：升级鸡场后西侧空地可进、中间无重复食槽、升级圈对正南门中轴、羊牛场同逻辑生效。

[2026-12-17 17:40 | Kimi] 改动模块：围栏食槽/升级圈锚定 + 动物防卡死巡逻 + 全场 InteractiveSwingDoor（三任务，原地增量）
- 新增 `Ranch/InteractiveSwingDoor.cs`：通用互动摆动门。玩家/员工/顾客/载具（红皮卡 FeederPos、自动回库拖拉机）靠近触发（围栏门 2.2m/90°，车库 3.0m/95°），点积判侧顺行进方向推开；离开后弹簧（k=42,d=6.2 半隐式欧拉）过冲 ~10° 阻尼回正。零每帧 GC。门轴优先子节点 Pivot_Door_L/R（双开两片反向，L=-angle/R=+angle），无枢轴时整门绕渲染包围盒局部 -X 边估算铰链 RotateAround（当前 SouthGate_LV* 无枢轴，走此回退）；枢轴后补时每秒 1 次共 10 次重试自动识别。
- 改 `RanchGameManager.cs`：新增 `DoorBusNearest`（静态门总线，只收玩家/Helper/顾客/路人/货车/回库拖拉机——动物不触发）+ `EnsureSwingDoors`（Start 一次性扫描挂载，匹配 SouthGate_LV*/Gate_*/Door_* 前缀 + MeadowNorth/SouthDoubleGate + NorthStoneGate + P09_TractorGarage；父子去重；纯 AddComponent 不碰摆位）+ Start 里调用一次。
- 改 `RanchGameManager.Simulation.cs`：①ApplyPenExpansionState 每次从场景锚点回读食槽坐标+重建东侧喂草圈（铁律锚定复核，扩建本就不动食槽）；②新增 FindActiveSouthGate/SyncPenManagePadToGate——南侧升级互动圈对齐当前等级 SouthGate_LVn 中心 X、门外 1.05m；③新增 RebuildPenObstacles——东侧食槽 1.5×2.3m 投影 + 关键字（Coop/House/Hut/Shed/Nest/Henhouse）场景节点投影（±0.2m 余量），升级时重建，门轴豁免；④RoamAnimal 重写：8 次拒绝采样（障碍区内重采，失败回退空旷中心）+ 卡顿检测（想动但 0.4s 位移<0.05m → Idle 0.8~1.5s 后重选空旷目标）+ Idle 冷却期原地停留；⑤SpawnAnimal 出生点同走障碍回避采样；⑥PenSafeMargin 0.70→0.80；⑦ApplyPenExpansionState 保底给新激活南门补挂门组件。AnimalRuntime/PenRuntime 各加 3/1 个纯运行时字段（无序列化变化）。
- 已知边界（需用户/反重力知悉）：**商店后门**当前场景只有 ShopBackDoorPostL/PostR/Header，没有门扇节点，未挂（挂了也没东西可转）——反重力补 `Door_*` 节点后自动生效；南门 LV 组当前无 Pivot_Door 子节点，暂为整门绕左铰链摆动，补枢轴后自动切换双叶。
- 校验：3 文件括号配平 OK，关键符号 grep 全 FOUND；待编译验证。待验收：升级前后食槽/升级圈位置、鸡是否还卡边抽搐、各门靠近推开/离开回摆。

[2026-12-18 02:20 | Kimi] 改动模块：门方向修正 + 防摇摆硬化 + 围栏动物物理隔离（响应 01:56 两条反馈）
- 门开反：`InteractiveSwingDoor` 重写——开门符号改以门平面（forward 轴）为主判定来人侧，新增 `reverseOpen`（默认 true，立即反转现状；某扇门仍反可在 Inspector 单独勾掉）与 `hingeSide`（±1 选铰链边）两个序列化开关；加入退出 hysteresis（+0.7m）与 25° 方向锁，杜绝实体在触发边界/穿门时把门来回掰；damping 6.2→7.5；整门回退切枢轴模式时恢复累计旋转。
- 鸡仍卡 LV2 空气墙：治本——`ResolveCharacterObstacles` 新增 `forPenAnimal` 过滤（跳过 Fence*/SouthGate/FenceLineCollider 一切围栏碰撞体），`MoveEntity` 透传 `penAnimal`，RoamAnimal 与吃料寻路两处调用传 true。围栏动物从此只服从解析安全边界 ClampAnimalInsidePen，任何（现存的、未来的、编辑器残留的）幻影围栏碰撞体对动物永久无效；玩家/员工/顾客/浣熊的碰撞行为不变。注：上一轮"碰撞体按视觉重刷"仍保留（对 helpers/玩家依然必要）。
- 校验：3 文件括号配平 OK。待验收：门开向是否正确（不对先调该门 Inspector 的 reverseOpen/hingeSide）、鸡在 2 级围栏西侧自由活动。

[2026-12-17 15:35 | Kimi] 改动模块：Style2_Jelly 全部 PNG meta GUID 非法修复（引擎报 "does not have a valid GUID"）
- 根因：`gen_style2_metas.py` 把 GUID 写成 base64(sha256 32字节)，Unity/Tuanjie 要求 32 位十六进制（16 字节），46 个 meta 全部非法（Console 首批只报了 3 个，实际全中）。
- 修复：全目录 46 个 .meta 的 guid 行替换为 `secrets.token_hex(16)` 随机标准 GUID（已先 grep 全 Assets 确认这些 GUID 零外部引用——图集真源在 StreamingAssets，场景/Prefab/Asset 均不引用，换 GUID 安全）；逐文件正则复查全部通过。`gen_style2_metas.py` 的 `guid_for` 同步改为 `sha256(name)[:16].hex()` 防复发。
- 待验收：切回编辑器等重新导入完成，GUID 警告应消失；Play 确认 UI 图标正常（图标走 StreamingAssets 图集，不受本次影响）。

[2026-12-17 01:50 | Kimi] 改动模块：Stage 1 终版核心手感与交互升级（7 项之 ①②③④(半边)⑤⑥⑦，原地增量修改）
- 修改文件：`RanchGameManager.cs`（部分类新文件逻辑）与 `RanchGameManager.Simulation.cs`（两 partial class）；数据微调：`Stage1_Ranch.scene` L17671 tuftBaseScale 1.48→1.05、`Stage1_GameConfig.asset` L17 cellSize 0.53→0.36（仅数值，未动 3D 摆位）。
- ②逐个抛物线提交（4 处瞬清全改）：新增 `DeliveryStreamRuntime` + `QueueDelivery(from,to,prod,count,onLanded,interval≈0.075)` + `TickDeliveryStreams(dt)`（预扣源、每 0.06–0.09s 抛一件、落袋才 +1）；`SpawnFlyingDrop` 加 `onArrive` 回调。玩家喂槽/投加工机（保留 0.35s 读条）/P07 装草/红色 feederTruck「feeding」态（从车斗逐件扔进食槽）全走此流。递升音高＝程序合成 `PlayDeliverPop(landedIndex)`（430Hz 起每袋 +1 半音共 12 步，项目无音频资产，try/catch 静默降级）。
- ③数据驱动堆叠：feederTruck 两固定假草堆停用，改 `EnsureTruckGrassTokens()` 池化 24 个 token（2×2/层共 6 层）显示 `FeederCarriedGrass` 实数；新增 `BounceVisual`/`BounceTroughHay`/`BounceMachinePallet`（0.28s 回弹）。机器托盘/货架仍是场景预建槽位（铁律不动场景），靠逐个飞入+回弹强化。
- ①背后堆叠：场景预建背篓不可改，加 `SyncPlayerBackDrawerVisual` sway——按 PlayerPos 帧差估速，幅值≤5°，逐子项相位错开、层因子递增，只写 x/z 倾角保留 y。
- ⑥收银：双排排队（ShopCapLv≥2 且槽位≥4，两两成对，超 4 沿 S3→S2 外推）；`SyncGroundRings()` 三环均走 `_FillAmount`——FX_CashierCdRing（绿 1.15，跟随队列首位，轮转自动流转）、FX_PadHoldRing（交互读条）、FX_CashPileRing（白 0.95，钞票堆 px(775,1605) 呼吸待机，ShopCapLv<max 显示）；RefreshActivePads 新增 `cashier_upg_ring` 垫（同钞票堆坐标）。
- ⑦叫卖：触发线 `+2.5f` → `-0.4f`（必须走出店门踏上街道才激活）。
- ④草坪（2026-12-17 02:10 补齐）：「反重力」回报 4 块新边界经 RanchCoords 换算（WorldToPx：px=x*40+720，py=1280-z*40）后与 SSOT `economy_v9.json` plots **数值完全一致**（如 Plot1 x -0.85..11.35→px 686..1174、z -4.2..-9.5→py 1448..1660）——边界早已是最新，真正问题是草簇排布内缩。已改：`RanchGrassSystem.BuildTufts` 去掉 `(w-18)/pitch` 内缩、网格满铺 plot 并对 jitter 后坐标 `Mathf.Clamp` 进 plot 矩形（贴边零留白）；`economy_v9.json` grid_per_plot.pitch_px 28→22（密度 ×1.6，总草簇 940 ≤ MaxBatch 1023 单批次不破）。JSON 元数据（tufts/total_tufts/cols/rows）同步更新；括号配平 OK。**注意**：tufts 数量 ×1.6 会等比放大割草单位面积产量（单簇 yield/HP 未动），若经济节奏受影响可回调 pitch 或降 player_yield。
- 根因（用户点名回报）：**鸡跑丢**＝弹窗（AnyModalOpen&&IsBottomSheetModal 分支）只跑 TickIdleAnimalsVisualOnly，RoamAnimal 绕障滑步后无硬钳制，动物反复打开面板时慢慢漂出围栏（白天 UpdatePensAndAnimals 末尾才有 ClampAnimalInsidePen，弹窗路径漏了）。修复＝RoamAnimal 移动后统一钳制 pos+targetPos + GetPenSafeBounds 内缩 0.70m + 强制 y=0 + 销毁 Collider 处同删 Rigidbody。
- 校验状态：两 cs 括号配平 OK（校验器需先剥 char 字面量再剥字符串，否则 `'"'` 误报）；关键符号 grep 全 FOUND；**本机不能编译，一切待用户回编辑器反馈循环**。已知语法隐患已排除（ShopCapLv 为 partial 内自增合法；`EnsureGroundRing` 的 `out _` 需 C# 7+，引擎 2021+ 无碍）。
- 接口/Prefab/红线影响：无序列化/存档变化（DeliveryStreamRuntime 纯运行时；ShopCapLv 原有）；未写任何 MenuItem；未动场景摆位。
- 待验收：编译后实机图——喂草连击抛物线+递升音、货车沿途扔草、收银双排+脚下绿环、门外才叫卖、草坪密度；待输入：④草田新边界坐标、「反重力」PF_InteractRing 实际路径（现用共享 matConfirmRing 实例，若提供独立 Material 可直替换）；遗留：WASD 4 项测试仍未回复。

[2026-12-16 00:20 | Kimi] 改动模块：布局基准回传通道（F8 只读导出）——场景无 HUD 节点可回填，改走运行时导出工作流
- 排查结论：`Stage1_Ranch.scene`（13.4 万行 YAML）中 Canvas 仅有 `06c_WorldPadLabelsCanvas`（世界浮标），无任何 HUD/弹窗节点；`13_RanchGameManager_V9` 挂 RanchGameManager/RanchUIManager 等 4 脚本，UI 全部运行时构建从未落盘——用户在 Inspector 的手动调整没有可回填的磁盘数据。
- 修改文件：`RanchUIManager.cs` 新增 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 的 F8 只读导出（DumpUILayout/DumpNode，递归输出节点路径+anchor/pivot/pos/size/offset+LayoutElement+Image sprite/TMP 字号对齐文本，纯读取零修改，Update 中先于 gm 判空触发）；括号配平通过（首轮误报系校验器未处理 `'"'` 字符字面量）。
- 新基准工作流（配合 AGENTS.md 铁律）：Play 模式手动调到满意 → 按 F8 → Console 复制全部 `[LayoutDump]` 行贴回 → Kimi 回填为代码常量新基准。
- 待验收：编译后按 F8 确认 Console 输出两段（HUD Canvas / Popup Canvas）+ 末尾复制提示行。

[2026-12-16 | Kimi] 改动模块：编辑器「重建/刷新」菜单铁律清理（AGENTS.md 新规则）
- 排查结果：全工程 `[MenuItem]` 仅剩 3 个且均非场景/UI 重建类——`CozyFrameBudgetProfiler`（只读帧账单诊断，不改场景）、`JellyUIFontBaker`（TMP 中文字体一次性资产烘焙，不碰场景；InitializeOnLoad 自动补烘仅在字体资产缺失时触发一次）、`MeshyAxisAuditWindow`（Meshy 资产轴向修复，附加打开场景但不保存）。全部保留。
- 修改文件：`Stage1AssetPipeline.RebuildB10LanternWithSocketsAndGlass` 删除内部 `BuildStage1ArtScene()` 调用（该方法已无调用方；防御性拆除场景整体重建路径，改为只重建预制体 + 提示手动拖入）；`Stage1ArtSceneBuilder.BuildStage1ArtScene` / `WhiteboxSceneBuilder.BuildStage1Whitebox` / `MeshySampleVerifier.VerifySample01Batch` 三个批处理入口加铁律警示头注释（严禁挂菜单/编辑器内调用，仅限 -batchmode 命令行）。
- 重要现状提醒（需用户知悉）：当前主 HUD 是 `RanchUIManager.Start → BuildCanvasUI` 纯代码运行时构建，无 prefab——每次 Play 都会按代码常量重排。若用户在 Inspector 手动调过这些运行时节点，Play 后会被代码值覆盖。后续规则执行方式：Kimi 侧所有 UI 改动只做精准常量/代码增量修改；用户在 Inspector 调好后的数值（节点路径 + 最终值）发我，我回填进代码作为新基准。
- 待验收：无功能改动，无需截图。下次 UI 需求请直接给目标节点路径 + 期望数值，我按增量修改执行。

[2026-12-14 21:40 | Kimi] 改动模块：离线收益弹窗 + PopupFrame 底座最后 3 处微调（纯 UI）
- 修改/新增文件：改 `BasePopupView.cs`——Content 统一挂 VLG（Padding Left/Right/Bottom=24，子类复用组件只调 spacing，勿覆盖 padding；4 个子类 padding 覆写行已删）+ 遮罩显式 `raycastTarget=true`（同级首节点压在面板正下方，动画淡入 0→0.45）；改 `OfflineEarningsPopup.cs`——收益胶囊从 UI_Row_Sub 贴图（拉高出中间横线）换成 UI_Card 9-Slice 底板 `#FFF3C4` 暖黄 + Outline 细描边（高 170→150），金额文字补单位 `+N G`；改 `RanchGameManager.cs`——离线收益触发点加零保护：`PendingOfflineGold <= 0` 直接 return 不弹窗。括号配平 6 文件全 OK。
- 接口/Prefab/红线影响：无序列化/存档变化；零收益时不再弹离线窗（行为变更，符合需求）。
- 待验收（3 张实机截图）：离线收益弹窗（暖黄收益条无横线 + 数字带 G + 遮罩压暗 x2 钮）+ 天赋弹窗 + 蛋鸡场升级卡片。WASD 移动 4 项测试仍未回复。

[2026-12-14 17:50 | Kimi] 改动模块：Style2 公共组件抽离（UIStyle2Factory 四件套）+ 实机截图 5 处收口
- 修改/新增文件：新增 `UI/Jelly/UIStyle2Factory.cs`（BtnSkin 四皮肤 + JellyButton/RowCard/SideIconButton/EnsureBadge + SkinFromTint 旧色推断适配器，按钮统一 9-Slice 果冻皮 + JellyButtonFeedback）；改 `RanchUIManager.cs`——CreateButton(L~1396) 改工厂适配器（旧签名保留，bgColor 仅推断皮肤，LayoutElement 逻辑不变）、AddModalRow 改调 RowCard（新增可选 btnIcon/iconName 参数，BuildPenModal 4 行传 btnIcon:Icon_Coin + 添置动物行传动物图标，雇佣行亦加金币图标）、BuildJellyRightFloats 重写（bus/cam 全走 SideIconButton，x2 角标改 EnsureBadge）、顶栏天赋/设置钮改 BtnSkin.Grey 视觉 76×76（LayoutElement 84 留 4px 内边距）、任务胶囊 `_txtQuest` Left→MidlineLeft 垂直居中；改 `JellyUITheme.cs` 上轮已加 BtnBlueArt + 42 sprite（AI 生成 UI_Btn_Blue_9Slice 补齐蓝色按钮皮）；改 `BasePopupView.cs`（上轮）= Style2_PopupFrame 底座：遮罩 0.45 + VLG/CSF 自适应 + 标题 +12px；`PenUpgradePopup` 删冗余 VLG/CSF（基类提供）。括号配平静态校验 5 文件全 OK；子类弹窗按钮经查已全部走 MatchButtonArt 真实皮肤（无残留纯 color 置灰）。
- 接口/Prefab/红线影响：AddModalRow 旧 4 参调用全部兼容（新增参数可选）；CreateButton 语义不变；无序列化/存档变化。旧 BottomSheet 模态保留抽屉形态只换肤（用户明确要求保留底部位置）。
- 待验收（2 张实机截图）：① 天赋弹窗（遮罩/标题+12px/高度贴合 4 条/蓝丝带 art）；② 蛋鸡场升级底部卡片（RowCard 圆角条 + 绿果冻钮带金币图标 + 标题↔说明间距 8–12px）。WASD 移动 4 项测试仍未回复。

[2026-12-14 16:45 | Kimi] 改动模块：图标渲染修复验收通过（41/41），清理 Resources 摆设副本
- 修改/新增文件：删 `Resources/Jelly/T_UI_JellyAtlas_1024.png(.meta)` 与 `jelly_atlas_manifest.json(.meta)`（Resources 导入管线在本引擎对手写 meta 文件失效，已弃用）；UI 图集唯一真源 = `Assets/StreamingAssets/Jelly/`（pack_offline_atlas.py 输出路径已同步改到 StreamingAssets）；Resources/Jelly 下仅剩 TMP 字体资产。
- 实测确认：`[Jelly] probe tex=1024x1024 readable=True defs=41` + `offline atlas loaded: 41/41 sprites, _icons=41`，用户确认图标可见。
- 接口/Prefab/红线影响：无序列化/存档变化。待验收：主界面 + 扩建弹窗 + 天赋界面实机截图（彩带/红叉关钮/彩色按钮皮/全彩图标/扩建卡 CSF 高度）；WASD 移动 4 项测试仍未回复。

[2026-12-14 16:40 | Kimi] 改动模块：图集加载改 StreamingAssets 双路直读（绕过导入管线）
- 修改/新增文件：新增 `Assets/StreamingAssets/Jelly/`（T_UI_JellyAtlas_1024.png + jelly_atlas_manifest.json 副本，无 meta，随构建原样拷贝）；改 `JellyUITheme.LoadAtlas()`——先 Resources.Load，tex/json 任一 miss 则直读 StreamingAssets：File.ReadAllBytes + Texture2D.LoadImage(RGBA32 可读纹理) + File.ReadAllText，合并探针为一行 `[Jelly] probe tex=... defs=...`。
- 根因记录：Resources/Jelly 下两文件 Resources.Load 均返回 NULL（实测）——手写 meta 不被引擎接受后重建默认类型，导致主资产类型不匹配/未导入；StreamingAssets 纯文件 IO 不受导入管线影响。编辑器与 Standalone 直接可用；**若将来出 WeChat 小游戏包**，StreamingAssets 需改 UnityWebRequest 读取（File IO 在 minigame 沙箱不可用），届时再适配。待验收：Refresh 编译后 Play，Console 出现 `[Jelly] loaded from StreamingAssets ...` + `probe tex=1024x1024 readable=True defs=41` + `offline atlas loaded: 41/41`，截图确认图标恢复。

[2026-12-14 16:30 | Kimi] 改动模块：SpriteAtlas 方案放弃，回归离线单贴图（根因：手写 .spriteatlas 在 Tuanjie 引擎 Resources.Load 返回 null）
- 修改/新增文件：删 `Resources/Jelly/UI_Atlas_Main.spriteatlas(.meta)`（手写 YAML 在本引擎未被加载，Console 实测 `[Jelly] UI_Atlas_Main load failed`）；改 `JellyUITheme.LoadAtlas()` 回离线单轨（texture+manifest 运行时 Sprite.Create，与 Atlas 合批效果等价：单贴图+单材质）；离线贴图由 `Tools/JellyUI/pack_offline_atlas.py` 从 41 张源 PNG 直接打包（49.3% 占用，内容已目检），贴图 meta isReadable=1。
- 接口/Prefab/红线影响：无序列化/存档变化；2D 模块可留可卸（已不再依赖）；`Tools/JellyUI/gen_sprite_atlas.py` 保留备档。新增/替换 UI 切图后重跑 `python Tools/JellyUI/pack_offline_atlas.py` 即可。待验收：Refresh 编译后 Play，Console 应出现 `[Jelly] offline atlas loaded: 41/41 sprites`，截主界面 + 弹窗图。

[2026-12-14 15:45 | Kimi] 改动模块：图标白块紧急修复——textureType 枚举修正 + 离线双轨保底重建
- 修改/新增文件：修 `gen_style2_metas.py` 模板 textureType 8(SingleChannel)→3(Sprite) 并重新生成 41 个 meta（旧值导致 PNG 不生成 sprite，图集全空、UI 白块）；新增 `Tools/JellyUI/pack_offline_atlas.py`（从 41 张源 PNG 直接重打包离线保底贴图，无需旧图集）；恢复 `Resources/Jelly/T_UI_JellyAtlas_1024.png + jelly_atlas_manifest.json`（+手写 meta，贴图 isReadable=1）；改 `JellyUITheme.LoadAtlas()` 回双轨——SpriteAtlas 优先、逐 sprite miss 时回退离线 Sprite.Create（FindDef 按名查矩形），启动打一行 `[Jelly] atlas loaded: atlas=N fallback=M` 诊断汇总；恢复 JellyAtlasManifest/JellySpriteDef 反序列化类。
- 接口/Prefab/红线影响：无序列化/存档变化。SpriteAtlas 白块根因待 Console 诊断：若汇总行 atlas=0 → Resources.Load<SpriteAtlas> 失败（.spriteatlas 导入问题）；若 atlas=41 但此前白块 → 未 Refresh。待验收：Refresh 后 Play，截图 + 把 Console 里 `[Jelly]` 开头的行发我。

[2026-12-14 15:30 | Kimi] 改动模块：离线贴图彻底退役——JellyUITheme 单轨 SpriteAtlas
- 修改/新增文件：删 `Resources/Jelly/T_UI_JellyAtlas_1024.png(.meta)`、`jelly_atlas_manifest.json(.meta)`、`Tools/JellyUI/repack_atlas.py`；改 `JellyUITheme.cs`——LoadAtlas 重写为纯 SpriteAtlas 单轨（新增 AtlasSpriteNames 常量表 41 个 sprite：9 组件 + 28 彩色图标 + 4 白色 9-Slice 回退切片，逐个 SpriteAtlasExtensions.GetSprite + switch 绑字段；缺图集打 Warning 降级不炸；删除 JellyAtlasManifest/JellySpriteDef 反序列化类与 Sprite.Create 路径）。
- 接口/Prefab/红线影响：无序列化/存档变化；全工程 grep 确认零残留引用（T_UI_JellyAtlas/jelly_atlas_manifest/manifest 类）。UI 唯一真相源 = Resources/Jelly/UI_Atlas_Main.spriteatlas（41 sprite，MaxSize 1024）。若 2D 模块被移除，UI 将全部降级为无图（仅 Console Warning）——勿卸载 com.unity.2d.sprite。待验收：编辑器刷新后 Play，截主界面 + 扩建弹窗 + 天赋界面实机图。

[2026-12-14 15:25 | Kimi] 改动模块：旧 ic_* 白色剪影全面彩色化并退役离线贴图（41 sprite 全量官方 Atlas）
- 修改/新增文件：AI 生成 12 枚彩色图标（ArtGen/ 存 1024 原图，Icons/ 入库 256²：Icon_Medal 金牌/Icon_Gear 齿轮/Icon_Camera 相机/Icon_Cake 蛋糕/Icon_Wool 毛线球/Icon_Sweater 毛衣/Icon_Cheese 奶酪/Icon_Play 播放/Icon_Up 上升箭头/Icon_Speed 闪电/Icon_Box 木箱/Icon_Drop 水滴，风格参考 Icon_Chicken 保持一致，全透明底）；根目录 4 张白色 9-Slice 回退切片（UI_Row_Sub/UI_Ribbon_Header_White/UI_Btn_Jelly_White/UI_Progress_Bar）meta 重写为 Sprite 类型 + 原 border（48⁴/64,40,64,40/44⁴/48,40,48,40）；sed 全量替换 6 个脚本内 15 处 ic_*→Icon_*（天赋/设置/相机/任务奖章/CTA 播放/对比箭头/速度/箱子/水滴/蛋糕/毛线/毛衣/奶酪）；`gen_sprite_atlas.py` 扩展——UI_Atlas_Main 现含 41 sprite（9 组件 + 28 彩色图标 + 4 白色回退切片）。
- 接口/Prefab/红线影响：无序列化/存档变化；运行时全走 SpriteAtlas（Resources/Jelly/UI_Atlas_Main），旧 T_UI_JellyAtlas_1024.png + manifest（58 sprite 含旧 ic_*）降级为「2D 模块缺失」时的纯回退，真机验证 Atlas 正常后可整对删除；代码内已无任何 ic_* 引用（grep 全 Asset 目录验证）。待验收：编辑器刷新后 Play，截主界面 + 扩建弹窗 + 天赋界面实机图，重点看新彩色图标（右上奖章/齿轮、相机、任务胶囊奖章、各弹窗 ▶ 播放钮）。

[2026-12-14 15:10 | Kimi] 改动模块：2D 模块到位后落地官方 SpriteAtlas UI_Atlas_Main（25 张方案二切图）
- 修改/新增文件：新增 `Tools/JellyUI/gen_sprite_atlas.py`；新增 `Assets/_Game/Resources/Jelly/UI_Atlas_Main.spriteatlas`（+meta，NativeFormatImporter，含 25 个 sprite 引用 fileID 21300000 + 各 PNG meta 的 base64 GUID，MaxSize 1024 / padding 2 / 关 mipmap / bindAsDefault，GUID 已脚本校验全部匹配）；改 `JellyUITheme.LoadAtlas()`——优先 Resources.Load<SpriteAtlas>("Jelly/UI_Atlas_Main") + SpriteAtlasExtensions.GetSprite(name)（兼容各版本 API），miss 时回退旧离线贴图 Sprite.Create（旧 34 sprite 含 29 枚 ic_* 剪影仍只有离线贴图承载）；2D 模块缺失时 try/catch 回退不炸。
- 接口/Prefab/红线影响：无序列化/存档变化；atlas 在 Resources 下随包体发布，编辑器 Play 与真机一致走官方打包；旧的 T_UI_JellyAtlas_1024.png + manifest 保留作回退，勿删。注意：SpriteAtlas 的 border 取自各 PNG meta 的 spriteBorder（已按 README 填写），运行时不再用 manifest 数值。待验收：编辑器刷新后 Window→2D→Sprite Atlas 可查看打包结果，Play 截主界面 + 扩建弹窗实机图。

[2026-12-14 14:50 | Kimi] 改动模块：方案二 25 张真实切图全量替换（Sprite 导入 + 图集重打包 + HUD/弹窗换绑 + 扩建弹窗 CSF 收紧）
- 修改/新增文件：新增 `Tools/JellyUI/repack_atlas.py`（重打包 1024 图集：旧 34 sprite 像素全保留防残留引用——旧白色组件缩至 128 宽 border 同步换算、旧 29 枚 ic_* 剪影原尺寸保留；新 25 图追加——组件缩 256 宽（card 256×140 border 32⁴、rowpill 256×72 border 36/24/36/24、三按钮 256×92 border 28/24/28/24、三缎带 Simple、Close_Red 91×96）、16 图标 96²；shelf packing + 2px 间距；输出覆盖 Resources/Jelly/T_UI_JellyAtlas_1024.png + jelly_atlas_manifest.json，58 sprite 占 64.2%）与 `Tools/JellyUI/gen_style2_metas.py`（为 25 张新 PNG 生成 Tuanjie 风格 .meta：textureType 8 Sprite、alphaIsTransparency 1、mipmaps 关、README 九宫格 spriteBorder、MaxSize Components 512/Icons 256、spritePackingTag 记录 UI_Atlas_Main 意图、base64 GUID）；改 `JellyUITheme.cs`（新增 BtnGreenArt/BtnOrangeArt/BtnGreyArt/BtnCloseRed/RowPill 字段 + LoadAtlas switch 映射 + IsFullColorIcon（Icon_ 前缀）+ ResolveBtnSprite（tint→彩色 art 匹配，BtnGrayBlue/BtnGray→灰 art）+ Approx）；改 `JellyUGUI.cs`（Icon 对全彩图标强制白染、JellyButton 经 ApplyBtnVisual 选皮、新增 ApplyBtnVisual 运行时换肤 + CloseButton（UI_Btn_Close_Red Simple+preserveAspect，回退白底红染）、Pill 优先 RowPill 白染）；改 `BasePopupView.cs`（主卡白染、缎带高 110 宽 cardW-140 压顶边 + LayoutElement ignoreLayout、CloseButton 替换 ic_close 钮、新增 SetRibbon(spriteName) 换 UI_Ribbon_Orange/Blue/Green 彩带白染）；改 5 子类（日结/离线/旅游团→UI_Ribbon_Orange、天赋→Blue、扩建→Green；ic_coin→Icon_Coin、ic_grass→Icon_Hay、ic_star→Icon_Star、ic_gem→Icon_Gem、ic_bus→Icon_TourBus、ic_chicken/sheep/cow→Icon_Chicken/Sheep/Cow；运行时 _btnBg.color= 全部改 ApplyBtnVisual）；改 `RanchUIManager.cs`（顶栏 ic_star/sun/moon/coin/gem→Icon_*、昼夜切换名同步、库存 ic_grass/bag/barn→Icon_Hay/Backpack/Barn、成品 ic_egg/milk→Icon_Egg/Milk、巴士 ic_bus→Icon_TourBus、旧模态关闭钮改 CloseButton、ModalCard/顶栏/胶囊 Card 全改白染）；改 `PenUpgradePopup.cs`（卡片挂 VerticalLayoutGroup+ContentSizeFitter(vertical PreferredSize)、padding 顶 120 底 40，Content 改顶锚定+自身 CSF，删除弹性 Filler，预览 300→260）。
- 接口/Prefab/红线影响：无序列化/存档变化；工程无 com.unity.2d.sprite 包故走等价单图集（spritePackingTag 已写入 meta，将来装包可直接转 SpriteAtlas）；彩色 art 一律白色染色渲染，禁止代码色块盖色；无新图可替代的旧剪影（ic_medal/ic_gear/ic_camera/ic_play/ic_up/ic_speed/ic_box/ic_drop/ic_wool/ic_cake/ic_sweater/ic_cheese/ic_clock）保留原白染方案。待验收：回编辑器编译后 Play，截主界面 + 扩建弹窗 Game 视图实机图，重点核验：彩带压卡顶边/关闭钮红圆叉/绿橙灰按钮真实 art/顶栏与库存全彩图标/扩建卡片高度收紧无底部留白。

[2026-12-14 03:10 | Kimi] 改动模块：PenUpgradePopup 巨大/穿插 3D 场景修复——全部二级弹窗归入独立顶层 PopupCanvas
- 修改/新增文件：改 `JellyPopupHost.cs`（Create 重构：PopupCanvas 为场景根级独立对象，Screen Space-Overlay + sortingOrder 100 + CanvasScaler 1080×1920 MatchWidthOrHeight 0.5，不再挂 RanchUIManager 节点下；签名去掉 parent 参数）；改 `RanchUIManager.cs`（Create(_gm) 调用点同步）；改 `BasePopupView.cs`（Create 内显式重置 anchoredPosition=zero、localScale=one，等价 Instantiate worldPositionStays=false）；改 `PenUpgradePopup.cs`（主卡 860×900→900×1150，预览区 220→300，间距 20→24，新增 flexibleHeight=1 弹性占位把升级钮推至卡片底部；全屏遮罩本已由基类提供）。
- 接口/Prefab/红线影响：无序列化/存档变化；根因＝PopupHost 原 Canvas 无 CanvasScaler（像素坐标），小屏/窄预览窗口下 860px 卡片超出屏幕（视觉上「巨大」），且编辑器 Scene 视图里 Overlay 画布与 3D 场景穿插显示；修复后所有 BasePopupView 子类弹窗（日结/天赋/扩建/旅游团/离线）统一受新 scaler 约束。待验收：触发农场扩建时的 Game 视图实机图 1 张。

[2026-12-14 02:20 | Kimi] 改动模块：UI 收口 3 项（离线收益弹窗接入 BasePopupView / 顶栏沉底修复 / 任务胶囊排版微调）+ 旧模态全局换肤
- 修改/新增文件：新增 `Assets/_Game/Scripts/UI/Jelly/OfflineEarningsPopup.cs`（暖橙缎带「离线收益」+ 灰字副标题「离线 N 分钟（上限 3 小时）」+ 金色收益胶囊大金币 +NG + 糖果绿宽幅主 CTA「双倍领取 +2N」（offline_2x 配额不可用置灰）+ 浅灰蓝次钮「直接领取 +N」）；改 `JellyPopupHost.cs`（挂 OfflineEarningsPopup 860×720，SyncModal/IsPopupModal/AnyPopupOpen 接入 Offline）；改 `RanchUIManager.cs`：①删除旧 BuildOfflineModal 及 switch 分支（Offline 完全由果冻弹窗接管）；②旧 BottomSheet 模态全局换肤——遮罩 alpha 0.35→MaskDim 0.5、ModalCard 换 UI_Card_Main_9Slice 奶白圆角、米色「✕ 关闭」矩形钮换 76×76 红色圆形 ic_close 果冻钮、标题/副标题色换 TextNavy/TextGrayBlue、AddModalRow 与存档槽位米色行换 RowSubBg+Row 9-Slice 圆角条；③任务胶囊任务文字 23→21pt 开 AutoSize（min 14）防过早 "..."、行高 34→30、进度条 16→14px；④ApplySafeArea 删除编辑器假刘海边距（aspect<0.5 时强加 59pt/34pt 的启发式），无刘海屏顶栏现距顶 24px。
- 接口/Prefab/红线影响：无序列化/存档/类名变化；离线收益 gm 状态机不变（TriggerOfflineEarnings→OpenModal(Offline)→弹窗 SyncModal 接管→ClaimOfflineEarnings→CloseModal）；设置齿轮仍开调试抽屉（无直角白框/米色钮，不在本次禁令范围）；顶栏沉底根因＝编辑器 0.451 高宽比触发假刘海预留（约 89px）叠加 -24 偏移，已整体移除该启发式（真机安全区由 Screen.safeArea 真实内嵌接管）。待验收：离线收益弹窗实机图 1 张（顶栏距顶 24px、任务胶囊文字/进度条上下分离一并核验）。

[2026-12-13 02:20 | Kimi] 改动模块：实机验收 6 项 UGUI 修复（TMP 中文乱码 / 库存栏 / 顶栏 / 右上按钮 / 任务胶囊 / 金币色）
- 修改/新增文件：新增 `Assets/_Game/Scripts/Editor/JellyUIFontBaker.cs`（菜单「CozyMow/Jelly UI/烘焙 TMP 中文字体」+ InitializeOnLoadMethod 缺失自动烘焙，扫描全部 .cs 与 economy_v9.json 字符，用工程内 `Assets/_Game/Art/Fonts/simhei.ttf`+`seguiemj.ttf`（从 C:\Windows\Fonts 复制的 SimHei/Segoe UI Emoji，放 Art/Fonts 而非 Resources，不进构建包体）经 AssetDatabase 加载后 CreateFontAsset 烘焙 SDFAA 静态字体资产（中文主资产 + emoji fallback 资产），输出 Resources/Jelly/JellyCJK_TMP.asset 与 JellyEmoji_TMP.asset）；改 `JellyUITheme.LoadFont()` 优先 Resources 加载烘焙资产；改 `JellyUGUI.cs`（Icon 全量 preserveAspect 防压扁、Text 新增可选 autoSize 参数：enableAutoSizing 16–N + Overflow 防 "..." 截断）；改 `RanchUIManager.cs`（底栏改锚 0.06–0.94=88% 宽、y36 高104、HLayout childForceExpandWidth=true + 槽位 flexibleWidth=1 等宽、图标 48×48、数字 AutoSize；顶栏 y -6→-24 贴安全区、金币 Pill 图标 #FFB82E 金黄；天赋/设置钮 80→84×84 iconSize 46；右浮标 x -16→-44 防 x2 角标裁切；任务胶囊 524×88→560×96 y-116→-128，删除 _txtQuestReward 元素及其字段/两处 SetText，三段式只留 图标+文字/进度条+固定宽领奖钮）。
- 接口/Prefab/红线影响：无序列化字段/类名/存档变化；JellyUGUI.Text 新参数默认 false 不影响既有调用；底栏 ContentSizeFitter 已移除（改锚定宽度）。风险点（均已按本机 TMP 3.0.10 包源码核实）：① FontEngine 无法加载 OS 动态字体，已弃用该路径；② GlyphRenderMode 在此包为 internal，改用「先建临时资产拿 atlasRenderMode 值再传 7 参重载」技巧降到 36pt 采样（默认 90pt 会摊十几个图集）；③ CreateAsset 不会内嵌材质/图集引用（旧资产仅 391KB 即因此），已按 TMP Font Asset Creator 同款做法 AddObjectToAsset 显式入库 + 保存后重载复核材质；④ fallback 改用公共属性 fallbackFontAssetTable；⑤ 运行时 OutlinedMaterial 加 null 兜底；旧的无材质资产已删除，回编辑器会自动重烘。emoji 渲染为单色描边而非彩色；烘焙脚本位于 Editor 目录，运行时零开销。待验收：回编辑器自动烘焙字体后 Play，截主界面 1 张 + 二级弹窗 1–2 张核验 6 项修复。

[2026-12-13 01:30 | Kimi] 改动模块：方案二「清新糖果果冻风」全套 UGUI 换肤 + 4 大二级弹窗（BasePopupView 体系）落地
- 修改/新增文件：新增 `Assets/_Game/Scripts/UI/Jelly/`（JellyUITheme/JellyUGUI/JellyButtonFeedback/BasePopupView/DailySummaryPopup/TalentUpgradePopup/PenUpgradePopup/TourBusBoostPopup/JellyPopupHost 共 9 个）、重写 `RanchUIManager` HUD 构建与更新循环、`RanchGameManager`（枚举追加 `PenExpand`、新增零 GC `GetClockHourMin`、CloseModal 踩圈 CD）；新增 `Art/UI/Style2_Jelly/` 5 张九宫格切片、`Resources/Jelly/T_UI_JellyAtlas_1024.png + jelly_atlas_manifest.json`（1024 单图集，运行时 Sprite.Create，因工程无 com.unity.2d.sprite 包改用离线打包图集等价实现）、29 枚白色业务图标；生成器 `Tools/JellyUI/gen_jelly_ui.py`（幂等可重跑）。
- 接口/Prefab/红线影响：未改任何已序列化字段/类名；存档版本不变；日结横幅已从主界面移除（改 DailySummaryPopup 自动弹出， dismiss 语义不变）；天赋/旅游团/围栏扩建三个模态改由果冻弹窗接管（gm 模态状态仍为唯一真相源）；文本全部 TMP（运行时 CreateFontAsset 动态中文字体，退化可换 Resources/Jelly/JellyCJK_TMP 静态资产），HUD 数值全事件驱动零每帧 GC。待验收：需回编辑器刷新编译后 Play 核验 5 张 9:16 截图、HUD ≤4 Batches / 弹窗新增 ≤3 Batches / 总 ≤50 Batches 与零 Console 报错。

[2026-12-12 02:00 | Kimi] 改动模块：修复夜间主地表不变暗，接入主光 Half-Lambert、SampleSH 环境光与昼夜 Trilight 联动
- 修改/新增文件：`Project/Assets/_Game/Art/Shaders/CozyRanch_DynamicGround.shader`、`Project/Assets/_Game/Scripts/Ranch/RanchGameManager.cs`。
- 接口/Prefab/红线影响：无接口/Prefab 结构变化；夜间主光强度由 0.58 降为 0.30，同步压低 `ambientLight`、三色环境光与强度，白天初始 ArtSource 配置不变；当前 t19 编辑器 Tundra 编译及 Shader 导入通过，D3 23:37 实机画面仍待 Play Mode 核验。

[2026-12-12 01:48 | Kimi] 改动模块：牧草四象限全解锁、Meshy 轴向巡检工具、三农场三级扩建、叫卖范围圈与头顶 CD 条及验收交接
- 修改/新增文件：`RanchGameplayRules.cs`、`RanchGameManager(.Simulation).cs`、`RanchGrassSystem.cs`、`RanchSaveSystem.cs`、`AnimalPenExpansionRig.cs`、`PenGroundController.cs`、`StreetShoutFeedback.cs/.shader`、`MeshyAxisAuditWindow.cs`、`Stage1ArtSceneBuilder.cs`、`RanchUIManager.cs`、`economy_v9.json`、EditMode 测试与 `Docs/Design/CozyMow_2026-12-12_Acceptance.md`。
- 接口/Prefab/红线影响：存档版本 904 并保留旧字段；ArtSource 构建器已同步；当前实际 t19 编辑器最新 Tundra 编译通过且无 C#/Shader 编译错误。31 项测试已编写未实跑，场景重建、Meshy 全量 `.md/.csv`、实机截图/录屏及 100k Tris/50 Batches/逐帧 GC 仍待验收，严禁沿用历史数据。

[2026-12-11 23:55 | Antigravity] 改动模块：主地表动态 SDF 混合（CozyRanch_DynamicGround.shader + PenGroundController）、三大动物农场 LV.1–LV.3 东侧锚定向西扩建与 Stage1 场景接入
- 修改/新增文件：`Project/Assets/_Game/Art/Shaders/CozyRanch_DynamicGround.shader`、`Project/Assets/_Game/Scripts/Ranch/PenGroundController.cs`、`Project/Assets/_Game/Scripts/Ranch/AnimalPenExpansionRig.cs`、`Project/Assets/_Game/Scripts/Editor/Stage1ArtSceneBuilder.cs`、`Project/Assets/_Game/Scripts/Editor/CozyRenderOptimizer.cs`、`Project/Assets/_Game/Scripts/Editor/Stage1AssetPipeline.cs`
- 接口/Prefab/红线影响：已从场景移除旧 `A12` 硬边底板与 `ChickenPen_SoftMudDecal`；`D01 / D02 / D03` SHA256 哈希核对未改；全场景静态合批 40 Batches（≤50）、`ShadowCasters = 25`（≤30）、`StaticMeshTris = 88,728`（≤100k）。

[2026-12-11 22:12 | Antigravity] 改动模块：Stage 1 增量与缺口 3D 资产（Meshy 7.1 多视图 + A12 独立底板 + Stage1 自动化入库管线）
- 修改/新增文件：`Tools/slice_3view.py`、`Project/Assets/_Game/Scripts/Editor/Stage1AssetPipeline.cs`、`Project/Assets/_Game/Art/Models/Stage1/`（`G04_Cow_BW` / `B08_ThatchAwning` / `B09_WaterTrough` / `A11_ConicalHaystack` / `E03_ShopShell` / `F01_RideOnMower` / `F02_CombineHarvester` + `A12` 网格）、`Project/Assets/_Game/Prefabs/Stage1/`（14 个 Prefab）及 `Docs/Design/Stage1_3D_Previews/Stage1_Priority1_*.png`
- 接口/Prefab/红线影响：严格未改动 `D01 / D02 / D03`（SHA256 校验一致）且未生成 `D05`；仅保留单张纯 Albedo（ASTC 6x6、Read/Write OFF、无 Normal/Metallic/Roughness）；`B09` 与 `A11` 为 Meshy 7.1 最低重拓扑 100 Tris（单件 +20 Tris，总计仅 +40 Tris，保留完整 UV）。

## 2026-12-10：正交三视图本地归档与自动切分管线
- 完成：`Project/Assets/ArtSource/Ref_3View/` 目录、`slice_3view.py` 批量切图脚本及 `README.md`（13 个核心资产命名清单）搭建。
- 验证：临时 16:9 测试图（含 `250` 近白噪点）实测通过，输出 `1024×1024` 纯白底 `Front/Side/Back` PNG 且保留 `8%` 边距，临时文件已清理。
- 下一步：将 13 组 `Ref_3View_*.png` 原图放入 `Project/Assets/ArtSource/Ref_3View/` 并运行 `python slice_3view.py` 批量切分供 Meshy Multi-View 使用。

## 2026-12-10：街道环境汽车、动态假阴影与 ArtSource 同步铁律

### 本次完成

- 汽车从普通星级客流中拆出，使用独立生成计时与数量限制；新游戏和读档都会在街道视野附近预置车辆，之后每 4–5.5 秒补车，昼夜均持续巡航，双向汽车使用两个子车道并保留离屏回收。
- 环境汽车从 1 星起可见，但 4 星前 `riders=0` 且不会被吆喝拦停；4 星后现有及新生汽车均恢复 4 位载客。静态 `StreetPreviewTraffic` 在运行时隐藏，不再冒充动态交通。
- 新增共享假阴影尺寸规则：人形使用小椭圆，鸡/羊/牛/浣熊按物种与体型区分，汽车/三轮/自行车/旅游巴士使用长椭圆；玩家、割草车、喂草皮卡和批发车也统一调整。
- 运行时生成会重设已有预制体阴影并为缺失阴影的动态实体补齐，阴影不参与包围盒、不投射实时阴影且始终贴地；第二条 `Build Stage 1 3D Scene (ArtSource Models)` 构建入口同步覆盖全部上述资源表现及预览车辆方向。
- `Docs/AGENTS.md` 与根目录 `agent.md` 新增 ArtSource 场景资源同步铁律：资源、预制体、尺寸、材质、阴影、锚点及预览修改必须同步到第二条构建入口，禁止只手改场景或只写运行时补丁。
- EditMode 回归用例由 20 个扩展至 24 个，新增汽车载客星级边界、人形紧凑椭圆、车辆分类 footprint、动物物种尺寸及交通配置覆盖。

### 验证状态

- 本轮文件定向 `git diff --check` 与交通 JSON 解析/边界断言通过；DOCX 规范已重新读取确认，临时脚本和日志副本已清理。
- 编辑器历史日志存在 Tundra 成功记录且未见 `error CS`，但最新源码时间晚于现有 `Library/ScriptAssemblies` 程序集，不能据此认定本轮最新修改已完成编译；仅有历史日志中的原有 `CozyCameraFollow.mowerExtraWidth` 警告。
- 24 个 EditMode 用例尚未在 Test Runner 中实际执行；需先回到团结编辑器刷新并完成最新脚本编译，再点击第二条 ArtSource 场景构建按钮。Play Mode 中汽车持续移动、双向车道、阴影观感和读档/重置仍需运行核验。

## 2026-12-10：V9.0 经济规则与割草工资源修复

### 本次完成

- 第二关解锁门槛从“最高日营业额 18000G”改为“完成度 ≥75% 且每分净利 ≥1350G”；判断使用营业额减员工日薪，HUD、日结面板、场景构建日志与运行配置已同步。
- 离线收益从近 3 日平均每分净利的 4% 改为 25%，保留 180 分钟上限，移除额外 1.5 游戏日收益上限和最低 40 G/min 的旧兜底。
- 割草工在食槽已满或目标失效时，将剩余鲜草送往 P07 皮卡装草点并完整加入 `FeederGrassStock`，不再进入旧 `toBaler` 路径或丢失携带物。
- 新增纯 C# `CozyMowRanch.Rules` 程序集，集中承载门槛、离线收益和割草工资源交接规则。
- 新增 `CozyMowRanch.Tests.EditMode` 测试程序集及 11 个 EditMode 回归用例，覆盖门槛边界、营业额与净利差异、25% 离线收益、180 分钟封顶、资源配置值和鲜草完整交接。

### 验证状态

- 相关文件 `git diff --check` 通过。
- 运行配置和两个 asmdef 的 JSON 解析通过。
- 静态规则边界检查通过；运行脚本中已无 `min_daily_revenue`、`max_game_days_equiv`、`toBaler`、旧 18000 门槛和 4% 离线文案。
- 团结编辑器当前已打开本项目，未启动第二实例执行命令行编译或测试；因此 11 个 EditMode 用例尚未实际运行，仍需在编辑器 Test Runner 中确认。

### 下一步

1. 在团结编辑器完成脚本重新导入，运行 EditMode 测试并处理可能的编译问题。
2. 在 Play Mode 验证日结解锁、离线结算和割草工到皮卡的实际走位与资源守恒。
3. 继续处理发布版 Debug 隔离、存档迁移/备份和平台发布能力。

## 2026-12-10：皮卡存档、读档清理与商品标签修复

### 本次完成

- 存档版本升级为 903，新增皮卡库存、速度等级、载草、位置、朝向、状态机、发车计时、投喂步骤及三畜栏分配数组；重置会恢复全部初始状态。
- 旧存档缺少皮卡字段时按 idle 默认状态兼容加载；非法历史状态统一回退到 idle。
- 日销量、累计销量、仓库、地块、背包和皮卡分配数组统一通过 `CopySavedArray` 先清空再复制，消除运行中读档的残值。
- 商品短标签收拢到 `RanchProductRules`，顺序与 `ProductType` 数值一致：草捆、蛋、糕、毛、衣、奶、酪；UI 不再维护独立的错位数组。
- EditMode 回归用例由 11 个扩展至 16 个，新增数组残留、容量限制、商品顺序和皮卡非法状态回退覆盖。

### 验证边界

- 静态引用、配置 JSON、差异格式及规则边界检查已通过；确认 6 组读档数组均先清空再复制，16 个测试特性已识别。
- 团结编辑器已打开本项目，16 个 EditMode 用例尚未实际运行，Play Mode 存档重载与重置也仍需人工验证。


## 2026-12-10：Debug 隔离、动态堆叠与街道交通修复

### 本次完成

- 发布版不再编译“20点日结、+1kG、全开、重置”作弊按钮及其 Debug 方法；正常存档、经营状态和镜头缩放入口保留。
- 新增统一 `SyncStackVisuals`，从实际库存同步 6 组货架的 9 个商品槽、3 组成品托盘、3 个食槽、皮卡两层草料和玩家背部货斗；未解锁或库存归零时也会清除样品显示。
- 堆叠槽位只在初始化时解析一次，日常刷新仅更新显隐、缩放和位置，不在逐帧刷新中查找、创建或销毁对象。
- 背部货斗移除“总数相同就提前返回”的缓存，驾驶状态变化会立即刷新根节点显隐。
- 动态模型生成时保持逻辑根节点位于地面坐标，将离地偏移应用到模型子节点，避免后续每帧位置同步覆盖车辆高度；同时强制动态实例非静态并保持激活。
- 街道交通位移与双侧离屏回收接入共享规则，保留四星解锁汽车、吆喝暂停和夜间加速规则。
- EditMode 回归用例由 16 个扩展至 20 个，新增堆叠槽位上限、食槽填充边界、双向/夜间交通位移和双侧离屏边界覆盖。

### 验证状态

- 本轮相关文件 `git diff --check` 通过。
- 场景绑定核对：54 个 `Item_t_c` 货架商品槽、9 个 `PalletSample_n` 托盘样品槽，以及食槽、皮卡和背部货斗节点均存在。
- 团结编辑器已完成脚本重编译，Tundra 构建成功，规则与 EditMode 测试程序集已更新；仅有原有的 `CozyCameraFollow.mowerExtraWidth` 未使用字段警告。
- 20 个 EditMode 用例尚未在 Test Runner 中实际执行，Play Mode 的上下车显隐、库存增减、读档/重置和街道车辆巡航仍需实际运行验证。
