# AGENT.md — Cozy Mow Ranch（暖阳割草牧场）项目接管与开发规范

本文件用于指导 **Antigravity** 及后续 AI 编程 Agent 在本地仓库 `D:\Project\tuanjie\Cozy-mow-ranch\` 中无缝接管开发，确保所有代码、Shader、数值与架构决策严格符合小游戏首发与单人开发约束。

---

## 1. 项目基础信息与权威资料

- **项目名称**：暖阳割草牧场 / **Cozy Mow Ranch**（仓库：[chrishou/Cozy-mow-ranch](https://github.com/chrishou/Cozy-mow-ranch)）
- **本地路径**：`D:\Project\tuanjie\Cozy-mow-ranch`（团结工程根目录位于 `Project/` 子目录）
- **引擎版本**：**Tuanjie Engine 1.11.1**（`2022.3.62t18`，见 `Project/ProjectSettings/ProjectVersion.txt`）
- **渲染管线**：**URP Mobile**（`com.unity.render-pipelines.universal`）
- **输入系统**：默认 **Legacy Input Manager**（`UnityEngine.Input`）。`com.unity.inputsystem` 未安装，**禁止**引入 `UnityEngine.InputSystem` 命名空间。
- **开发者画像**：单人独立开发，擅长程序与策划，不擅长手绘美术。美术方案固定为 **极简 Low-Poly 3D 通用资产包 + 暖色二阶卡通渲染（2-Step Toon Shader）+ 程序化弹性动画（DOTween / 弹簧阻尼）**。
- **核心设计文档（Source of Truth）**：
  - 数值平衡、5 关卡经济、40 个 IAA 点位与 ROI 测算：[暖阳割草牧场 — 5关卡数值平衡与7日经济模型 (Google Sheet)](https://docs.google.com/spreadsheets/d/1BmMsHJcVbcbA9UTbf8ecKKKPmTyXuHI376WI9eklT-o/edit?usp=drivesdk&ouid=101709926883441160615)
  - 团结引擎架构与小游戏优化规范：[暖阳割草牧场 — 团结引擎（Tuanjie）小游戏首发与出海技术架构文档 (Google Doc)](https://docs.google.com/document/d/19fvUfV-0fmqQYtfDVa1BniyhUp_7SCxgmXcrgEDJpqM/edit?usp=drivesdk&ouid=101709926883441160615)

---

## 2. 不可违背的平台与性能红线

### 发行阶段策略
1. **Phase 1（当前主攻）**：中国小游戏平台 **抖音小游戏（抖小）** 与 **微信小游戏（微小）**，验证低买量成本（CPI ¥1.40–¥1.80）下的正 ROI。
2. **Phase 2（跑通后出海）**：原生 Android / iOS（AppLovin MAX 聚合 + 轻度 IAP）。

### 小游戏 WebGL 2.0 / WASM 性能红线
- **WASM 代码包体**：`<= 4 MB`（避免引入重型第三方库，开发后期移除未使用的 `com.unity.visualscripting` 与 `com.unity.collab-proxy`）。
- **首包资源体积**：`<= 15–20 MB`（纹理统一使用 ASTC 6×6 或 8×8）。
- **运行时内存**：`<= 300 MB`（严格规避 iOS 微信小游戏 OOM 闪退）。
- **草地渲染架构（绝对红线）**：
  - 单关草丛规模 `2,000–3,500` 株，**必须**采用纯数据网格（`GrassFieldGrid`）+ `Graphics.DrawMeshInstanced`（单批上限 `1023`，`Update/LateUpdate` 保持 `0 B GC Alloc`）。
  - **严禁**为每株草创建 `GameObject` 或 `Collider`。
  - **严禁**使用 `ComputeShader`（WebGL 2.0 / 小游戏平台不兼容）。
- **URP Mobile 设置**：关闭 Depth Texture、Opaque Texture 与 HDR；主光阴影使用 1 Cascade、`1024` 分辨率、基准阴影距离 `45m`（随 `CozyCameraFollow.ShadowRange` 动态联动，低端机优先保持 SoftShadow `Low`）。
- **美术与 Shader 终版定稿红线（2026-12-31「晨光草原 / Sunrise」规范）**：
  - 核心 5 套 Shader（`CozyLowPolyToon`、`DynamicGround`、`CreekWater`、`GrassInstancedURP`、`MeadowDetails`）统一接入全局昼夜 Uniform（`_DuskFactor`、`_NightFactor`、`_DayCloudShadowAmt`、`_AtmosphereShadowTint`），保持 SRP Batcher 兼容与零额外贴图原则。
  - 农作物须使用 `CropTuftMesh` 差异化低面程序化网格（≤ 33 Tris/株）+ 顶点分色 + 3 批 `DrawMeshInstanced`（单批 ≤ 1023），场景静态 `CropVisualRoot` 保持隐藏防重影。
  - 花木、芦苇睡莲、雨棚、全图软接触影与夜灯萤火统一走 `RanchMeadow` 双 Mesh 合并（2 DrawCall、0 贴图、0 GameObject）；不透明装饰材质严禁开启 Alpha Blend（`MeadowDetails` 必须保持不透明 `Blend One Zero` 保护移动端 Early-Z）。完整视觉与参数规范见 `Docs/Art/Art_Style_Guide.md` 第 7 节。

### 变现红线（纯 IAA）
- **仅允许激励视频（Rewarded Video，已规划 40 个点位 `RV-01`–`RV-40`）** + 平台免费流量裂变（抖小侧边栏复访/录屏分享、微小转发/添加我的小程序）。
- **严禁**添加 Banner 广告或在玩家割草过程中弹出强制插屏。
- 所有广告调用必须经过 `IAdService` 抽象接口（Editor 使用 Mock 实现，Phase 1 接入抖音/微信 SDK，Phase 2 切换 AppLovin MAX）。

### UI 与 UGUI 多分辨率适配铁律（绝对红线）
- **UI 必须做完整的 UGUI 自适应适配（铁律）**：所有正式界面（HUD、任务卡、弹窗、底部抽屉、结算/离线收益页）必须使用 UGUI 标准响应式布局，**严禁**使用固定绝对像素宽度导致窄屏裁切，**严禁**在正式玩法界面残留未适配的 `OnGUI`。
- **CanvasScaler 标准配置**：统一使用 `Scale With Screen Size`，参考分辨率 `1080×1920`，`Screen Match Mode` 设为 `Match Width Or Height`（竖屏以宽度为主 `match = 0` 或按长宽比动态插值 / `Expand`），确保 `9:16`、`19.5:9`、`20:9` 与 `3:4` 屏幕均**不出现左右裁切或元素挤压出屏**。
- **SafeArea 与小游戏胶囊安全区**：顶栏、底栏及贴边控件必须归入 `SafeArea` 适配容器，实时对齐 `Screen.safeArea` 并为微信/抖音小游戏右上角胶囊按钮预留安全边距，禁止与刘海/胶囊重叠。
- **弹窗宽度与排版自适应**：所有弹窗与列表项必须使用锚点拉伸（Anchor Stretch + 左右安全边距）配合 `LayoutGroup` / `ContentSizeFitter` 排版；禁止硬编码超宽 `RectTransform.sizeDelta` 造成标题、说明或按钮在窄竖屏被截断。
- **文本防溢出与层级隔离**：所有 HUD 数值与按钮文字必须启用 `Best Fit`（合理 Min/Max 字号）或可控换行/省略策略，禁止文字超出背景框；世界投影标签（如踩点提示/头顶状态）必须严格位于弹窗模态层之下（独立父节点或更低 `SortingOrder`），弹窗打开时严禁被 3D 世界标签穿透遮挡。
- **交付验收硬门禁**：任何涉及 UI 的新增或修改，交付前必须在 `9:16 (1080×1920)`、`20:9 细长屏 (1080×2400)`、`3:4 宽屏` 下核验无裁切、无溢出、无层级穿透。

### Meshy 3D 模型与动作导入坐标系铁律（绝对红线）
- **静态 FBX 必须保留自身直立旋转（禁止直接覆写 `localRotation`）**：Meshy「智能拓扑」导出的静态 `.fbx` 内部节点自带 `X = -90°` 扶正旋转（即便开启 `bakeAxisConversion = true` 也不一定清零根节点旋转）。封装 Prefab 或实例化时，**必须**包一层 `(0,0,0)` 空父节点 `Root`，子网格旋转必须用 **`Quaternion.Euler(0, yawOffset, 0) * fbx.transform.localRotation`** 乘算，**严禁**直接赋值 `localRotation = Quaternion.Euler(0, yaw, 0)` 抹除直立轴向（否则动物/建筑/载具会躺平或屁股朝上）。
- **正面朝向统一校准至 Unity `+Z`**：Meshy 图生 3D 静态资产默认正面朝 `-Z`；制作动物、载具 Prefab 时子网格需叠乘 `180°` Y 轴旋转使其正面严格对齐 Unity `+Z` 前进方向；扁平旋转件（如割草刀盘）须由外层空枢轴绕世界 Y 轴旋转、子网格放平至水平面。
- **几何中心 Pivot 必须归底对齐 `y = 0`**：Meshy 静态资产默认 Pivot 在包围盒中心（直接放置会半身陷地）。封装 Prefab 时**必须**根据 `Renderer.bounds` 将子网格偏移至 `(-b.center.x, -b.min.y, -b.center.z)`，且运行时生成接口须自带贴地兜底，确保脚底/底座严格踩在 `y = 0`。
- **Humanoid 骨骼与动作复用铁律**：Meshy 动画端导出统一选 `格式=FBX`、`骨架模板=Unity Humanoid`、`30fps`；Unity 导入时母体 `CreateFromThisModel`，全部动作 `.fbx`（`Idle/Walk/Run/M01–M12`）均选 `CopyFromOther` 复用同一母体 `Avatar`；同一角色切换形态（如步行/驾驶）必须实例化同一母体骨架并仅切换 `AnimatorController`。
- **骨骼挂件（帽子/手持道具）世界空间先摆正再 `SetParent(bone, true)`**：Meshy 自动绑骨的 `Neck`/`Head`/手部骨骼自带约 `47°` 局部俯仰角与骨架缩放，**严禁**挂在骨骼下直接写死 `localPosition/localRotation`；必须先在世界空间按角色 `Bounds` 摆正、等比缩放到位，最后调用 **`SetParent(targetBone, worldPositionStays: true)`** 自动抵消骨骼局部旋转与缩放。
- **严禁在 Meshy 之外二次减面（铁律 8，2026-12-21 绝对红线）**：模型在 Meshy 生成/重拓扑（`智能拓扑` / `remesh`）完成后，**严禁**再于 Blender（`DECIMATE` / `remove_doubles` / `TRIANGULATE`）或 Unity（`DecimateByVertexClustering`）执行任何额外减面！二次减面会彻底破坏轮廓与 UV（导致"面目全非"）。若需更低面数，必须在 Meshy 端重拓扑完成。
- **交付验收硬门禁**：每次新增或替换 Meshy 资产后，必须在场景/运行时核验「直立不倒、脚底不陷地、前进朝向 `+Z`、头/手挂件在全部动作形态下正位可见、网格未经过任何非 Meshy 二次减面」。

### ArtSource 场景资源同步铁律（绝对红线）
- **所有场景资源、预制体、动态物体尺寸、材质、假阴影、锚点和预览表现的新增或修改，必须同步更新 `Stage1ArtSceneBuilder.BuildStage1ArtScene`（编辑器菜单 `CozyMow/重建 Stage 1 场景 (Build Stage 1 Scene)`）及其调用的构建函数；禁止只手改场景或只写运行时补丁。**
- **交付前必须点击第二条构建入口重建并核验修改完整保留，确保反重力与其他 Agent 每次重建后的场景资源表现都与当前修改一致。**

---

## 3. 核心玩法循环与 5 关卡规格

### 核心短循环（Golden Triangle）
**驾驶割草车割草（草地 HP vs 刀片攻击力）→ 驶过动物围栏自动投喂 → 收集初级农副产品（羊毛/牛奶/鸡蛋等）与工坊深加工 → 卖给路边集市顾客或批发载具（皮卡/卡车/小火车/游艇/飞艇）→ 获得金币与牧场徽章（⭐）→ 升级割草车/自动化设施并解锁更大主题牧场。**

### 5 关卡缩放与数值基准
| 关卡 | 主题名称 | 地图缩放 | 草地最高 HP | 动物种类 | 解锁条件 | 老牧场分红（每 10s） | 批发载具 |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| Stage 1 | 晨光草原 | `1.0×` | 3 | 3 种 | 初始解锁 | 18 G | 蓝色皮卡 |
| Stage 2 | 向日葵风车谷 | `1.4×` | 8 | 4 种 | 550 G / 2⭐ | 65 G | 乡村货车 |
| Stage 3 | 雪山温泉牧场 | `1.8×` | 14 | 5 种 | 1,600 G / 5⭐ | 180 G | 山地小火车 |
| Stage 4 | 海岛热带花田 | `2.2×` | 22 | 6 种 | 4,200 G / 8⭐ | 480 G | 白色游艇 |
| Stage 5 | 云端天空庄园 | `2.8×` | 45 | 8 种 | 12,000 G / 14⭐ | 1,200 G | 天空飞艇 |

### 跨关继承与 D3–D7 防重复机制
- **永久跨关继承**：刀片攻击力（Blade ATK）、割草车阶位、牧场徽章（⭐）、徽章赐福（每级 `+25%` 收益）以及已解锁老牧场的自动分红。
- **防枯燥微玩法**：草坪图案修剪挑战（Lawn Pattern Trim）、调皮地鼠追逐（Gopher Chase）、温泉加速 Buff、自动化割草无人机。

---

## 4. 当前工程目录与已有白盒代码

核心代码与 Shader 位于 `Project/Assets/_Game/`，统一使用命名空间 `CozyMowRanch`：

- `Project/Assets/_Game/Shaders/CozyToonURP.shader`：通用二阶暖色卡通 Shader（兼容 SRP Batcher，支持主光阴影与暖色边缘光）。
- `Project/Assets/_Game/Shaders/GrassInstancedURP.shader`：草地专用 GPU Instancing URP Shader（通过 `MaterialPropertyBlock` 传入每株 `_BaseColor`、`_TipColor`、`_HeightScale`、`_WindPhase`，带微风摆动与受击缩放）。
- `Project/Assets/_Game/Scripts/Core/GameConfigSO.cs`：关卡与数值配置 `ScriptableObject`（网格大小、草地 HP/产出、割草车属性、升级倍率 `1.45`、主题色板）。
- `Project/Assets/_Game/Scripts/Grass/GrassFieldGrid.cs`：纯数据草地网格，支持圆形刀片范围伤害、多血量分层（绿草 HP=1、薰衣草 HP=3）与自动再生。
- `Project/Assets/_Game/Scripts/Grass/GrassInstancedRenderer.cs`：按 1023 分批调用 `Graphics.DrawMeshInstanced`，内置程序化低模三叶草丛网格兜底（零外部模型即可运行）。
- `Project/Assets/_Game/Scripts/Mower/MowerController.cs`：支持键盘 WASD 与移动端/鼠标浮动拖拽摇杆，含刀片旋转、割草 Tick、草屑粒子喷发与背包容量。
- `Project/Assets/_Game/Scripts/Mower/CozyCameraFollow.cs`：3/4 俯视平滑跟随相机。
- `Project/Assets/_Game/Scripts/Loop/WhiteboxGameLoop.cs`：第 1 关白盒最小闭环（割草 → 投喂区换金币 → 升级踏板升级属性 + 临时 `OnGUI` 调试 HUD）。
- `Project/Assets/_Game/Scripts/Editor/WhiteboxSceneBuilder.cs`：菜单 `CozyMow -> Build Stage 1 Whitebox Scene`，一键生成第 1 关白盒场景（仅编译在 `#if UNITY_EDITOR` 下）。

---

## 5. 接管后需第一时间核查的已知问题

1. **URP 材质变粉修复**：
   - 检查 `Project/Packages/manifest.json` 是否已安装 `com.unity.render-pipelines.universal`。
   - 检查 `ProjectSettings/GraphicsSettings.asset` 与 `QualitySettings.asset` 是否均已绑定同一个 URP Asset。
   - 若旧材质资产缓存了空 Shader，删除 `Assets/_Game/WhiteboxMaterials/` 后重新执行 `CozyMow -> Build Stage 1 Whitebox Scene`。
   - 修正 `WhiteboxSceneBuilder.cs`：为 `GrassClippingFX` 的 `ParticleSystemRenderer` 显式指定 `Universal Render Pipeline/Particles/Unlit` 材质，避免粒子在 URP 下显示粉色；并在 `CreateOrLoadToonMaterial` / `CreateOrLoadGrassMaterial` 中对已存在但 `shader == null` 的 `.mat` 自动修复 Shader。
2. **微信小游戏模块报错**：
   - 本地团结编辑器若在微信小游戏平台下报 `WeixinMiniGameSupport\BuildTools\Emscripten\node\node.exe` 缺失，开发白盒期间请保持 Build Target 为 **Windows Standalone**，待出包前再在 Tuanjie Hub 修复安装微信小游戏模块。
3. **Git 仓库卫生**：
   - 确保根目录 `.gitignore` 生效，不再把 `Project/Logs/`、`Project/UserSettings/`、`*.sln`、`*.csproj` 提交到远端。

---

## 6. 后续开发路线（Antigravity 执行优先级）

1. **Milestone 1（Sprint 1 收尾 — 白盒闭环完善）**：
   - 修复上述 URP 材质与粒子材质初始化逻辑，跑通第 1 关割草手感（加入受击震屏、草丛倒伏/缩放反馈、割草连击音效占位）。
   - 拆分 `WhiteboxGameLoop` 为独立系统：`EconomyManager`、`AnimalPenController`（羊/牛/鸡独立产出与掉落拾取）、`ProcessorBuilding`（织布机/奶酪坊）、`MarketStall` 与 `WholesaleVehicle`（批发皮卡 1.65× 溢价）。
   - 用 UGUI 极简胶囊 HUD 替换 `OnGUI` 调试面板，适配竖屏 `9:16` 安全区（顶部留出微信/抖音胶囊按钮边距）。
2. **Milestone 2（多关卡与存档系统）**：
   - 扩展 `StageConfigSO` 支持 5 关地图尺寸、地形配色与草地 HP 曲线，实现世界地图切换与老牧场离线/在线分红。
   - 实现本地存档（`JsonUtility` + 节流自动保存），预留小游戏云存档适配器接口。
3. **Milestone 3（IAA 变现与小游戏真机压测）**：
   - 实现 `IAdService` 与首期 P0 激励视频点位（双倍批发收益、临时金色狂暴刀片、免费升级、离线翻倍、一键收割无人机等）。
   - 接入微信/抖音小游戏 SDK，完成真机首包体积与内存压测（确保 WASM `<= 4 MB`、RAM `<= 300 MB`）。

---

## 7. Agent 编码约定

- **命名空间与目录**：所有运行时代码放入 `Project/Assets/_Game/Scripts/<Module>/`，统一使用 `namespace CozyMowRanch`；编辑器脚本严格放在 `Editor/` 目录并包裹 `#if UNITY_EDITOR`。
- **数据驱动**：关卡、动物、升级曲线与草地参数一律通过 `ScriptableObject` 或 JSON 配置表驱动，禁止将多关数值硬编码在 `MonoBehaviour` 中。
- **GC 控制**：`Update` / `LateUpdate` / `FixedUpdate` 内禁止 `new` 容器、LINQ 查询、字符串高频拼接或 `GetComponent` 调用。
- **零侵入替换美术**：保持逻辑组件与视觉模型节点分离（如 `Chassis` / `BladeVisual`），方便开发者后续直接替换低模资产包而不破坏脚本引用。
