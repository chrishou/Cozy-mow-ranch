# 暖阳小牧场（Cozy Mow Ranch）— Meshy Image-to-3D 避坑指南与美术制作铁律

> **历史制作记录**　保留各批次原始参数与返工记录。当前需求按[资源总表](Art_Assets_V10.csv)和[风格指南](Art_Style_Guide.md)执行。既有程序网格、NPC 挂件、水岸及特效按各自实现维护。历史面数、积分和验收统计仅适用于当时批次。

> 适用范围：团结引擎（Tuanjie 1.11.1）+ URP Mobile Forward \+ WebGL 2.0  
> 配套清单：[暖阳小牧场 V9.0 — 3D 资产清单与色板复用规划](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit)

---

## 铁律 0（最高优先级）：必须出三视图 \+ Meshy 必须开启多视图模式

单张 3/4 视角图存在大面积侧面与背面盲区，Meshy 在盲区必然出现随机乱加窗户、门洞偏位、风车叶片/车体拍扁粘连、多出奇怪侧箱等畸形问题。

1. **严禁单图直出正式资产**：所有需要走 Meshy Image-to-3D 的核心 3D 建筑、载具、加工机器与商店道具，必须先输出**纯白底（`#FFFFFF`）正交三视图（正面 Front、侧面 Side、背面 Back）**，必要时对顶面结构复杂者补俯视图。  
2. **三视图出图标准**：同一资产的正/侧/背三视图必须**严格等高、比例完全一致、纯平正交视角（减少透视畸变）、零阴影、零烟火特效**；导出后切分为 3 张独立单图。  
3. **Meshy 强制开启多视图模式（Multi-View）**：在 Meshy 左侧图像上传区切换至**多视图模式（Multi-View）**，分别对应上传正面、侧面、背面 3 张白底图，彻底锁死模型四面结构与门窗位置，杜绝盲区脑补。

---

## 铁律 1：参考图禁区（严防“2D 特效变成 3D 实体泥块”）

Meshy 等图生 3D 模型无法区分“动态气体/光效”与“实体网格”，凡是参考图中画出来的非实体元素，都会被直接建成一坨丑陋的实心硬块。

1. **严禁出现任何动态特效**：参考图内禁止出现烟雾、蒸汽、火焰苗、火星、光晕、飘浮粒子、水花或魔法环。所有烟、火、气泡一律留空，进团结引擎后用粒子系统实现。  
2. **严禁出现地面、投影与杂物**：必须使用**纯白底（`#FFFFFF`）正交三视图（左正/中侧/右背）**，切分后通过 `slice_3view.py` 居中补白为 `1024×1024` 1:1 纯白方图送入 Meshy Multi-View；禁止带草地底座、地面接触阴影、背景墙或周边杂物。  
3. **严禁使用 Meshy 内置“生成图片”替代已审定白底图**：Meshy 自带生图倾向于加烟雾、高光和写实木纹，极易破坏方案 D 统一的治愈系 Low-Poly 风格。  
4. **细碎结构必须加粗**：栏杆、织布机框架、风车叶片格栅、推车把手等细长件，在参考图阶段就必须画得粗壮敦实，避免 Meshy 断肢、粘连或飘浮碎块。

## 铁律 1.5：参考图绝对零阴影（Zero Shadows & Flat Unlit Lighting）

5. **严禁地面投影（Zero Ground/Drop Shadow）**：哪怕是极淡的灰椭圆底影，Meshy 也会将其误识别为实体底座、浮空片面或导致底部轮廓畸变/生成失败。  
6. **严禁结构互投硬影（Zero Cast Shadow）**：例如风车叶片投在塔身上的长条阴影、屋檐投在墙面的深色硬影、车体投在轮子上的黑块，Meshy 会把阴影直接“烤死”进 Albedo 贴图甚至误建为凸起结构。  
7. **强制纯平光（Flat Even Ambient / Unlit Albedo）**：所有三视图参考图必须采用 100% 均匀无方向环境平光，禁止强方向光暗面与重 AO 烘焙；所有光影与冷阴影统一交由团结引擎 `CozyLowPolyToon.shader` 与 `RanchTerrainBlend.shader` 实时计算。  
8. **生图/入库前必检**：凡发现带底影或结构投射硬影的三视图，一律打回重出或先擦除阴影后再送入 Meshy Multi-View。

## 铁律 1.8：视图分级生成规则（大件三视图 / 小装饰单视图）

9. **主要物体 / 体积较大资产（强制三视图 Multi-View）**：谷仓（E01）、风车（A03）、加工台（D01–D03）、小人与动物（G01–G04）、载具（F01/F02/F03/F06）、遮阳棚（B08）等核心大件，必须输出**无阴影平光正交三视图**，经 `slice_3view.py` 切分为 3 张独立 1:1 白底图后，送入 Meshy 6 **Multi-View Image-to-3D** 彻底锁死结构与门窗比例。  
10. **小型装饰品 / 小体积道具（允许单视图 Single-View）**：圆锥草垛（A11）、石质饮水槽（B09）、木桶、花箱、干草捆等结构简单的小物件，直接使用**无阴影平光单视图**调用 Meshy 6 **Single-View Image-to-3D**（无需强制切分三视图；若已有三视图图集，直接截取单张正交正视图输入即可，大幅提高吞吐效率）。  
11. **共同红线底线**：无论单视图或多视图，两者均须严格遵守**铁律 1.5**，做到**纯白背景（`#FFFFFF`）、100% 均匀平光、零地面投影与零结构互投硬影**。

---

## 铁律 2：Meshy 参数与拓扑红线（严防“硬表面歪扭与盲区脑补”）

1. **禁止用 `1000 面 + 三角面` 硬压复杂建筑**：带屋檐、门洞、斜梯、镂空框架的建筑在 1000 面极限下必然出现屋顶塌陷、门框歪斜和盲区畸形脑补。  
2. **推荐生成参数**：  
   - **拓扑**：优先选 **`四边形（Quad）`**（硬表面建筑墙面与屋檐布线笔直，导出 FBX 进团结引擎会自动转三角面，无性能副作用）。  
   - **新面数分级标准（2026-12-28 云端同步定稿，旧版 `100k` / 单体 `1,000 面` 红线已永久废止）**：
     - **同屏总面数上限**：**`≤ 350,000 Tris`**（常规游玩 `160k–250k Tris`；DrawCalls ≤ 50 / 极限 ≤ 150；ShadowCasters ≤ 30；RAM ≤ 300MB；WASM ≤ 4MB；首包资源 ≤ 15–20MB）。
     - **复杂建筑 / 工坊 / 载具 / 交通枢纽**：**`3,000 – 5,000 Tris`**（**硬下限 `3,000 Tris`**，严禁再压到 1,000 面；码头/帆船/钓鱼台 **`2,000 – 3,500 Tris`**）。
     - **中型采集物（果树 / 矿石 / 蜂箱 / 脚手架）**：**`1,000 – 2,000 Tris`**。
     - **角色 / NPC / 动物**：主角 **`≤ 5,000 Tris`**，NPC / 动物 **`2,000 – 2,500 Tris`**。
     - **地表装饰（花草 / 碎石 / 路灯）**：**`400 – 600 Tris`**。
     - **高频铺地红线（单株农作物 / 牧草簇 / 堆叠小货物）**：**`≤ 200 – 250 Tris`**。  
3. **硬表面发歪时的回退路线**：若 `智能拓扑（T3 Preview）` 对方正建筑仍出现倾斜或背面多出杂块，改用 **`高细节` 生成完整方正白模 → 再用底部工具栏 `重新拓扑/减面` 压回 2,000–2,500 面**。  
4. **对称物体与坏种子处理**：左右对称的建筑/载具尽量开启对称选项；单图背面若出现明显脑补多余块体，直接换种子重抽 1 次，或在 Blender/反重力入库前 5 秒删面封口，不要硬着头皮直接用。

---

## 铁律 3：动画件与动态载物必须物理拆分（严防“牵一发动全身”）

1. **建筑空壳 vs 独立开工机器必须拆开做**：  
   - **取消 `D05` 生产间外壳，3 台加工机器直接露天摆放于东侧石板广场**（直省 6,600 面 \+ 1 DC \+ 零视角遮挡），并按大幅度关联动画拆件：`D01` 露天灰石烘焙烤炉拆 `OvenBody` \+ `ChimneyCap` \+ `HearthFireAnchor` \+ `SmokeAnchor`（开工 Q 弹挤压拉伸 ±18% \+ 炉口火光脉冲 \+ 烟囱白烟球粒子）；`D02` 露天木质织布机拆 `LoomFrame` \+ `TopRoller_Gear`（滚轴齿轮旋转）+ `ShuttleBar`（梭杆左右往复）+ `Pedals`（踏板交替上下）；`D03` 露天奶酪压榨机拆 `VatBarrel`（桶身呼吸膨胀）+ `PressScrew_Crank`（压盘大幅上下压榨 \+ 顶杆摇把自转）+ `BubbleAnchor`（金黄气泡粒子）。  
   - 拖拉机车库（`E02`）内部留空，拖拉机独立摆放。  
   - 直营商店主体（`E03`）：仅红白条纹屋檐与敞开式木墙框（Static Batch），内部地板、6 货架（`E04`）、收银台（`E05`）与北后门通道（`E12`）彻底独立拆开。  
2. **动态装卸载体参考图必须 100% 留空**：  
   - 红色自动拉草皮卡（`F06`）货斗留空，进引擎后挂可动态显隐的绿草堆子网格。  
   - 农夫商店通用货架（`E04`）留空，6 个货架位共用 1 个母体 Prefab，商品按库存动态堆叠。  
3. **旋转部件入库拆子网格**：东北角风车（`A03`）导入后由反重力/Blender 将 4 片叶片拆分为独立子物体，绕中心轴匀速自转。  
4. **载具与角色部件物理拆分**：  
   - `F01` 骑乘割草机：拆 `ChassisBody` \+ `MowerDeck_Front`（独立旋转/升降刀盘）+ `GrassBin_Rear`（空斗动态显隐草堆）+ `4 Wheels`。  
   - `F02` 联合收割机：拆 `HarvesterBody` \+ `HeaderReel_Front`（独立旋转前滚筒）+ `4 Wheels`。  
   - `G01` 通用小人母体：无帽 A-Pose 本体（共用 1 套 Humanoid 骨架）+ `HeadHatSlot` 独立帽子挂点 \+ `HandPropSlot` 手持物挂点。  
   - `G03` 绵羊：拆 `SheepBody` \+ 独立 `WoolMesh`（剪毛时缩放至 50% 后渐进复原）。  
   - `G05` 淘气浣熊：A-Pose 骨架 \+ `CarrySlot` 抱赃物挂点。

---

## 铁律 4：导出与团结引擎入库红线（破除“PBR 油腻泥塑错觉”）

1. **不要被 Meshy 深灰预览器误导返工**：Meshy 默认自带强 PBR 高光、凹凸法线和深灰暗光环境，会让治愈系 Low-Poly 看起来像“油腻橡皮泥”。只要**大轮廓方正、无多余畸形块**，先导出进引擎套项目 Shader 再验收。  
2. **Meshy 下载弹窗强制设置**：  
   - **原点（Pivot）**：必选 **`底部`**（落地对齐 Y=0）。  
   - **格式**：必选 **`FBX`**。  
3. **团结引擎贴图与材质铁律（反重力执行口径）**：  
   - 每个 Meshy 模型仅保留 **1 张 `512×512`、格式 `ASTC 6×6` 的纯 Albedo 贴图**。  
   - **彻底删除** Meshy 附带的 Normal、Metallic、Roughness、AO 贴图（省显存、去油光）。  
   - 统一替换为项目 `CozyLowPolyToon.shader`：采用 Half-Lambert `0.58–1.0`，清透薰衣草蓝暗面 `#9EA6C8`，底部极轻 Contact AO `8%–10%`（限高度 `0–0.25m`），前景暖深棕外勾边（`#4A301D`，宽度 `0.012–0.014`）；环境光 Gradient 模式（Sky `#CFE8FF` / Equator `#FFF4DE` / Ground `#B8CA8C`，Intensity `1.15`）。  
4. **Windows 下载 `.webp` 兼容**：浏览器批量保存的 `.webp` 参考图若 Meshy 或 Unity 无法直接读取，交给反重力一键批量转为 `.png`。  
5. **朝向校准与 `+Z` 父节点封装铁律（彻底根治偏 90°/180° 或横着走）**：  
   - Meshy 导出 FBX（右手坐标系/Z-up 转 Y-up）进团结引擎（左手坐标系，正前为 `+Z`）后，原始网格极易偏转 90°、180° 或携带 `(-90, 180, 0)` 残留脏旋转。  
   - **FBX 导入设置**：在 `Model` 面板强制勾选 **`Bake Axis Conversion`**。  
   - **Prefab 封装规范**：严禁直接把原始 FBX 拖入场景写逻辑；必须统一创建 `Rotation = (0,0,0)` 的**空父节点**作为 Prefab 根物体，将 Meshy 网格作为子物体 `Model` 挂入，**仅在子物体 `Model` 上一次性将正门/车头转正对齐父节点的蓝色 `+Z` 轴**。后续所有摆位、寻路与脚本动画一律只操作父节点。

---

## 铁律 5：2D 无缝地表与石墙严禁走 Meshy

主地表 `A01` 采用终版无框纯净宏观底图 `T_Map_MacroAlbedo`（`1024/2048 ASTC 6×6`，`Aniso=4`）叠加 2 张 `512×512` 无缝高频细节图（`T_Env_GrassBase_512` / `T_Env_DirtPath_512`，`Tiling 18–22`，`RanchTerrainBlend.shader` 1 DC，清透天空蓝阴影 `#84A8C4`），蛋鸡栏泥地独立使用 `T_Decal_ChickenMud_256.png`，北部低石墙使用 `T_Env_StoneWall_512.png`，均严禁走 Meshy。

---

## 铁律 6：Meshy 导出至团结引擎的坐标系、朝向校准与核心绑点规范（强制执行）

### 6.1 导入与封装铁律（严禁直接覆写 FBX 节点旋转）

* **FBX 导入必开（2026-12-28 更新）**：所有静态 Meshy `.fbx` 导入时必须开启 `bakeAxisConversion = true`、`meshCompression = Medium`、`isReadable = false`、`Optimize Mesh = Everything`（`optimizeMeshPolygons = true` + `optimizeMeshVertices = true`）；`Cast Shadows` 仅建筑/大树/角色开启，作物/小装饰/堆叠货物关闭。（Rigged Humanoid / Quadruped 骨骼模型保持默认兼容。）  
* **空父节点 Root（强制）**：封装 Prefab 或场景摆放时，必须包一层 `Rotation = (0,0,0)` 的空父节点 `Root`；任何运行时会改写 `transform.rotation` 的物体（如 `ParkedGarageMower`、`PF_FeederPickupTruck`、动物、NPC、载具）严禁将脚本直接绑在原始 FBX 节点上，否则会抹除 FBX 自带的 `X = ±90°` 直立补偿旋转导致模型躺倒。  
* **旋转乘算公式**：子网格 `Model` 旋转一律采用 `Quaternion.Euler(0, yawDeg, 0) * fbx.transform.localRotation` 乘算，严禁直接赋值 `localRotation = Quaternion.Euler(0, yaw, 0)`。  
* **归底对齐（Bottom-Center Pivot）**：按 `Renderer.bounds`（排除 `BlobShadow`）将子网格偏移至 `(-b.center.x, -b.min.y, -b.center.z)`，确保脚底/轮底/底座严格贴地 `y = 0`。

### 6.2 正面朝向校准至 Unity \+Z（实测 KnownYaw 权威表）

## 

| 导出类别 | 原始正面/长轴 | 校准至 Unity `+Z` 需叠乘 `yawDeg` | 代表资产清单 |
| :---- | :---- | :---- | :---- |
| 常规正视/单视图导出 | `-Z` | `180°` | `G04_Cow_BW`、`04_Sheep_Shaved`、`06_Chicken`、`F06_GrassPickup`、`E02_TractorBarn`、`E04_ShopShelf`、`E13_BlueGarage`、`D01–D03`、`B08`、`B09`、`A11`、`E03` |
| 三视图/侧向长轴在 X 导出 | `-X` / `X` | **`90°`（严禁盲套 180°）** | `F01_RideOnMower`（骑乘割草机）、`F02_CombineHarvester`（联合收割机）、`05_Sheep_WoolBall`（绵羊毛球） |

* **场景世界朝向换算（Unity 左手系俯视顺时针为正）**：  
  * 已校准 `+Z` 的标准 Prefab：朝东 (`+X`) 用 `yaw = +90°`、朝南 (`-Z`) 用 `yaw = 180°`、朝西南 (`-X, -Z`) 用 `yaw = -135°`。  
  * 未翻转的原始 `-Z` 建筑（如 `E02_TractorBarn`）：门洞朝西南用 **`yaw = +48°`**（`-38°` 会朝向东南背对泥土路）。

### 6.3 核心组合模型与场景绑点实测规范

* **绵羊羊毛（`PF_Meshy_Sheep`）**：`SheepBody`（`04_Sheep_Shaved.fbx`）用 `yaw = 180°` 对齐 `+Z`；`SheepWoolShell`（`05_Sheep_WoolBall.fbx`）因原始长轴在 `X`，必须用 **`yaw = 90°`** 对齐脊柱 `+Z`，缩放目标 `bodyBounds.size.z * 0.78`，居中于躯干 `(0, min.y + size.y * 0.56, center.z - size.z * 0.09)`，完整包裹躯干且不遮挡黑脸与四肢。  
* **货台摆货点（`E04_ShopShelf`，缩放 `2.40m`）**：三层木板实测顶面高度与阶梯中心为 **`tierY = { 0.365, 0.860, 1.410 }`**、**`tierZ = { -0.40, +0.01, +0.39 }`**、列坐标 `X = { -0.64, 0, +0.64 }`；所有 `Item_0_0..Item_2_2` 按 `bounds.min.y` 精准落于板顶，严禁沿用旧程序化货架高度导致中上层商品陷入木板。  
* **人坐拖拉机（`PlayerMowerVisual`）**：`TractorModel`（`F01_RideOnMower.fbx`，缩放 `2.15m`）用 **`yaw = 90°`** 使车头与方向盘严格朝 `+Z`；在座椅绑点 `DriverSeatAnchor = (0, 0.44, -0.22)`（`localRotation = identity`）下挂 `MowerDriver_Meshy01`（Humanoid 默认朝 `+Z`，`yaw = 0°`）；前方刀盘 `MowerBladeVisual` 位于 `(0, 0.14, +1.08)`。  
* **拖拉机车库与停放拖拉机（`E02_TractorBarn` \+ `ParkedGarageMower`）**：车库位于 `(12.8, 0.03, -8.8)` 用 **`yaw = +48°`** 使双开门正对西南泥土路与 P09 踩点；`ParkedGarageMower` 必须使用空父节点（`pos = (11.9, 0.04, -9.5)`、`yaw = -135°` 朝西南出库）+ 子节点 `Model`（`F01_RideOnMower`，`yaw = 90°`），确保运行时自动回库不破坏子模型直立轴向。  
* **拉草喂食皮卡（`PF_FeederPickupTruck`）**：`MeshyFeederPickupTruck`（`F06_GrassPickup.fbx`）必须用 **`yaw = 180°`** 使车头对齐本地 `+Z`、货斗对齐本地 `-Z`（匹配 `BedGrass_Half/Full` 在 `z = -0.78`）；Root 停放 `yaw = 90°` 时车头朝东 (`+X`) 面向装草台，运行时 L 型巡航全程车头向前。  
* **Humanoid 骨骼挂件（帽子/手持道具）**：必须先在世界空间按角色 `Bounds` 摆正并等比缩放，最后调用 `SetParent(targetBone, worldPositionStays: true)` 抵消 Meshy 骨骼 `Neck/Head` 约 `47°` 局部倾角，严禁在骨骼局部空间写死旋转偏移。

### 6.4 Stage 1 收尾排查与 B10 入库台账（2026-12-14）

* **E05（收银台 E05\_CashierCounter.fbx）：**工程已入库（bakeAxisConversion \= 1、globalScale \= 1、isReadable \= 0）；通过 PlacePrefabFit(..., 2.30m) 归底居中 Y=0、原始正面朝 \-Z（主场景中以 yaw \= 0° 面向南侧排队区，+Z 校准需 180°）。  
* **F03（蓝色批发大货车 F03\_BlueTruck.fbx）：**工程已入库（bakeAxisConversion \= 1、globalScale \= 1、isReadable \= 0）；归一化 4.20m、归底居中 Y=0；原始长轴沿 X，主场景中以 yaw \= 90° 车头朝南停靠斑马线上方。  
* **E01（东北角红谷仓与筒仓 E01\_RedBarnSilo.fbx）：**工程已入库（bakeAxisConversion \= 1、globalScale \= 1、isReadable \= 0）；归一化 6.80m、归底居中 Y=0；主场景中以 yaw \= 22° 门洞朝西南。  
* **A03（东北角风车 A03\_Windmill.fbx）：**工程已入库（bakeAxisConversion \= 1、globalScale \= 1、isReadable \= 0），3.50m 归底居中 Y=0；注：源 FBX 为单网格，场景中由 Stage1ArtSceneBuilder.AttachWindmillBladesSpinner 自动挂载 WindmillBladesPivot 旋转子节点（4 叶片绕 Vector3.forward 匀速旋转 38°/s）。  
* **B10（牧场木质吊灯路灯 B10\_LanternPost.fbx）：**已通过 Meshy 6 Single-View \+ 免费三角面重拓扑生成，实测 **150 Tris**（256 顶点数，达标 120–160 Tris 预算）；Origin \= Bottom（Y=0）、512×512 纯 Albedo（灯罩玻璃 UV 独立成区，无 Normal/Metallic/Roughness）；入库 Assets/\_Game/Art/Models/Stage1/B10\_LanternPost.fbx，封装 PF\_B10\_LanternPost.prefab 时挑臂挂灯朝 \+Z（yawDeg \= 180°），夜间切换 Unlit 自发光 \+ 64×64 地面光斑 Quad（禁用实时 Point Light）。  
* **G05（淘气浣熊 07\_Raccoon.fbx）：**工程已入库（含 07\_Raccoon\_Walk.fbx、、07\_Raccoon\_Run.fbx、AC\_Raccoon.controller 与 PF\_Meshy\_Raccoon.prefab），bakeAxisConversion \= 1。  
* **保护项确认：**D01 / D02 / D03 保持现有模型未覆盖；本机未安装独立 Blender，FBX 面数与场景节点在团结引擎端统一核验与封装。  
* **Stage 1 终版场景微调与封版登记：**  
  * A03 东北角风车：拆分静态扇叶为独立 BladesPivot 旋转节点（A03\_Windmill\_Tower.asset \+ A03\_Windmill\_Blades.asset），彻底消除 8 片重叠，仅保留唯一一套 4 片扇叶绕中心轴匀速旋转（WindmillBladesSpinner）。  
  * B10 提灯路灯柱：夜间启用 URP/Unlit 暖黄自发光灯罩核心 LanternGlass\_Night（\#FFE082，局部坐标 (0, 1.92, 0.38)）+ 地面共享 Additive 暖光面片 GlowSpot\_Night（局部坐标 (0, 0.035, 0.42)），白天隐藏，全程零实时 Point Light；羊圈东侧 StreetLamp\_NorthPens 向东微移 0.5m 至 X=1.65m 避让食槽踩圈，南侧商业街 2 根路灯均位于人行道内侧不占斑马线与车行道。  
  * D01 / D02 / D03 东侧露天加工机器：保持现有源模型不变，场景内统一微放大至 1.2×（2.46m）且贴地 Y=0，不遮挡前方成品木栈板（O01–O03）与解锁踩圈（P11–P13）。  
* **Stage 1 昼夜打光与实时阴影封版红线：**  
  * 真机 0 阴影根因与修复：CozyRanch\_DynamicGround.shader 此前仅在片元阶段调用 TransformWorldToShadowCoord(IN.positionWS)，未在顶点阶段通过 GetVertexPositionInputs \+ GetShadowCoord 输出 TEXCOORD3 shadowCoord（移动端/WebGL 依赖顶点插值），且缺少 URP 14 软阴影分级关键字 \_SHADOWS\_SOFT\_LOW/MEDIUM/HIGH；补齐后地表即可正常接收主角、围栏、树木与建筑投影。同时修正 CozyMow\_URP\_Mobile.asset 中 m\_SoftShadowQuality 与 m\_PrefilterSoftShadowsQualityMedium 预过滤不一致问题，并在场景保存时显式绑定 RenderSettings.sun \= SunLight。  
  * 锁死 URP 与打光参数：主管线锁定 CozyMow\_URP\_Mobile（Shadow Max Distance \= 140m\~160m、m\_CascadeBorder \= 0.1、Resolution \= 2048、DepthBias \= 0.45、NormalBias \= 0.55）；SunLight 角度 Rotation (48, \-35, 0)、Soft Shadows、Shadow Strength \= 0.70；夜间月光 \#79A8FF（Intensity 0.85）+ Trilight 环境光 Sky \#263D6E / Equator \#1E325C / Ground \#14203B \+ Global Volume ACES Tonemapping & Color Filter \#DCE8FF（Contrast \+10）；全场景暖光（B10 5m 琥珀池 \#FFB74D、D01 烤炉 \#FF7A29、F06/割草机车灯、商店木地板 \#FFA726 抬至 bounds.max.y \+ 0.03m）全部共享 1 个 Mat\_NightGlow\_Additive 材质（顶点色染色），严禁使用实时 Point Light 与 URP Decal。  
  * 已知批处理限制：Tuanjie \-batchmode 下的 TempPreviewCam.Render() 高空远距全景易淡出/不完全体现远景阴影，阴影效果验收必须以交互式 Editor Game/Play 视图或近景实机为准。

## 附表：全场景 23 项英雄资产白底零阴影三视图质检与拆件台账

*注：全套 23 项核心资产均已重出 100% 零阴影纯平光正交三视图（左正/中侧/右背，纯 \#FFFFFF 白底），专供 Meshy Multi-View 生产；最终引擎光影与冷阴影氛围请对标文末「最终光影与氛围效果参考图」。另：A12 动物农场独立低模底板为 12–30 Tris 扁平微抬 Quad（Y=+0.02m，关闭 Cast Shadows），直接在团结引擎/Blender 构建，不走 Meshy 生成。*

| 编号 | 资产名称 | 质检结果 | 排查说明与 Meshy 参数建议 |
| :---- | :---- | :---- | :---- |
| D01 | 露天灰石烘焙烤炉 | ✅ 已按 stage1 重出露天拆件版 | 对齐 stage1 纯露天独立石烤炉，100% 零烟雾零火焰零阴影；建议 `四边形 + 1800 面`；拆 OvenBody \+ ChimneyCap \+ 挂点 |
| D02 | 露天木质织布机 | ✅ 已按 stage1 重出露天拆件版 | 对齐 stage1 纯露天木质织布机，四边形 \+ 2200 面；入库拆滚轴齿轮 TopRoller\_Gear、梭杆 ShuttleBar 与踏板 Pedals |
| D03 | 露天奶酪压榨机 | ✅ 已按 stage1 重出露天拆件版 | 对齐 stage1 纯露天带压盘螺杆压榨机，四边形 \+ 1800 面；入库拆 VatBarrel、PressScrew\_Crank 摇把与气泡挂点 |
| E13 | 蓝色波纹顶采购车库 | ✅ 通过 | 结构方正无特效；建议 `四边形 + 2500 面` |
| E02 | 红色拖拉机车库 | ✅ 通过 | 双开门空壳无拖拉机与杂物；建议 `四边形 + 2500 面` |
| F06 | 红色自动拉草皮卡 | ✅ 通过 | 货斗 100% 留空无尾气；建议 `四边形 + 2500 面` |
| C05 | 蛋鸡场木质鸡舍小屋 | ✅ 通过 | 参考图干净无特效；**严禁用 1000 面**，请用 `四边形 + 2500–3000 面` 或 `高细节→减面` |
| A03 | 东北角风车 | ✅ 已重出零阴影纯平光三视图 | 已消除原版风车底影与叶片投射影，纯平光无阴影，四边形 \+ 2400 面，入库拆 `BladesPivot` 自转 |
| E01 | 东北大红谷仓 \+ 红色筒仓 | ✅ 通过 | 轮廓方正无草垛与地面；建议 `四边形 + 3000 面` |
| F03 | 蓝色批发小货车 | ✅ 通过 | 厢体干净无尾气；建议 `四边形 + 2500 面` |
| E04 | 农夫商店通用木质空货架（6处复用） | ✅ 通过 | 100% 空架无商品；建议 `四边形 + 1500 面` |
| E05 | 农夫商店直排木质收银台 | ✅ 通过 | 纯直排带收银机无杂物；建议 `四边形 + 1800 面`（留意收银机摇把勿粘连） |
| E03 | 直营商店红白条纹敞开主体 | ✅ 已补三视图 | 四边形 \+ 2200 面；仅建外壳框架与红白棚，地板/货架/收银台彻底拆离 |
| F01 | T1–T3 骑乘割草拖拉机 | ✅ 已补三视图 | 四边形 \+ 2400 面；入库拆前刀盘 `MowerDeck_Front`、后空草箱 `GrassBin_Rear` 与 4 轮 |
| F02 | T4–T5 黄金联合收割机 | ✅ 已补三视图 | 四边形 \+ 2800 面；入库拆前旋转滚筒 `HeaderReel_Front` 与 4 轮 |
| G01 | 通用小人母体（无帽 A-Pose） | ✅ 已补三视图 | A-Pose 多视图生成后减面至 1000 面；绑 Humanoid 骨架 \+ `HeadHatSlot` 独立换帽 |
| G02 | 蛋鸡（肥萌白母鸡） | ✅ 已补三视图 | 生成后减面至 600 面；静态/轻弹跳复用 |
| G03 | 绵羊（可拆羊毛球） | ✅ 已补三视图 | 生成后减面至 800 面；拆出独立 `WoolMesh` 支持剪毛缩放 50% |
| G04 | 纯黑白花奶牛 | ✅ 已按 stage1 重出纯黑白花版 | 对齐 stage1 纯黑白经典花纹低模奶牛，零阴影；生成后减面至 1000 面；保留 512 纯 Albedo |
| G05 | 淘气浣熊（A-Pose 环纹尾） | ✅ 已补三视图 | A-Pose 生成后减面至 1000 面；加 `CarrySlot` 抱货挂点 |

---

## 附：全场景 24 项核心资产 100% 零阴影纯平光正交三视图图集（Meshy 多视图生产专用）最终光影与氛围效果参考图（引擎渲染对标 · 可带清透冷阴影）

本效果参考图专门用于对标团结引擎内最终光照、材质饱和度与清透冷阴影氛围（暖阳主光 \+ 天空蓝地面阴影 \#84A8C4 \+ 薰衣草蓝暗面 \#9EA6C8 \+ 暖深棕描边 \#4A301D）。严禁将带阴影的效果图直接送入 Meshy；实际 Meshy Multi-View 建模生产必须严格使用下方全套 24 张「100% 零阴影纯平光正交三视图」。  

## 

### 1\. A03 东北角风车 · 零阴影纯平光版（正 / 右侧 / 背｜建议：四边形 \+ 2400 面｜拆 BladesPivot 自转）


### 2\. C05 蛋鸡场木质鸡舍小屋（正 / 右侧 / 背｜建议：四边形 \+ 2500–3000 面）


### 3\. D01 露天灰石烘焙烤炉 · 对齐 stage1 零烟零火苗零阴影版（正 / 右侧 / 背｜四边形 \+ 1800 面｜齐平灰石底座无外挑木板、全三视图零投影平光）


### 4\. D02 露天木质织布机 · 与 D01 统一的纯平光块面 Low-Poly 风格（无描边、无内部复杂结构与踏板）：实心木底座 \+ 顶置两卷大号彩色毛线轴 \+ 粗壮蓝白布卷滚轴 \+ 侧面八角大木轮，远距离一眼识别且极易分件旋转动画


### 5\. D03 露天奶酪压榨机 · 与 D01 统一的纯平光块面 Low-Poly 风格，已取消侧面奶酪招牌：齐平实心木底座 \+ 粗壮橡木发酵桶与顶部醒目金黄奶酪块 \+ 顶置大螺杆压盘与 T 型摇把，远距离靠金黄奶酪块与压榨造型直接识别


### 7\. E02 红色拖拉机车库 · 空壳双开门（正 / 右侧 / 背｜建议：四边形 \+ 2500 面）


### 8\. E13 蓝色波纹顶采购车库（正 / 右侧 / 背｜建议：四边形 \+ 2500 面）


### 9\. E01 东北大红谷仓 \+ 红色筒仓（正 / 右侧 / 背｜建议：四边形 \+ 3000 面）


### 10\. F06 红色自动拉草皮卡 · 空货斗版（正 / 右侧 / 背｜建议：四边形 \+ 2500 面）


### 11\. F03 蓝色批发小货车（正 / 右侧 / 背｜建议：四边形 \+ 2500 面）


### 12\. E04 农夫商店通用木质空货架 · 6处复用（正 / 右侧 / 背｜建议：四边形 \+ 1500 面）


### 13\. E05 农夫商店直排木质收银台（正 / 右侧 / 背｜建议：四边形 \+ 1800 面）


### 14\. E03 直营商店红白条纹空壳（正 / 右侧 / 背｜建议：四边形 \+ 2200 面｜独立空壳，拆离地板与内部道具）


### 15\. F01 T1–T3 骑乘割草拖拉机（正 / 右侧 / 背｜建议：四边形 \+ 2400 面｜拆前刀盘+后草箱+4轮）


### 16\. F02 T4–T5 黄金联合收割机（正 / 右侧 / 背｜建议：四边形 \+ 2800 面｜拆前滚筒+4轮）


### 17\. G01 通用小人农夫母体 · 无帽 A-Pose（正 / 右侧 / 背｜建议：减面至 1000 面｜拆 HeadHatSlot 换帽）


### 18\. G02 蛋鸡 · 肥萌白母鸡（正 / 右侧 / 背｜建议：减面至 600 面）


### 19\. G03 绵羊 · 可拆羊毛球版（正 / 右侧 / 背｜建议：减面至 800 面｜拆独立 WoolMesh）


### 19\. G04 纯黑白花奶牛 · 对齐 stage1 零阴影版（正 / 右侧 / 背｜减面至 1000 面）


### 21\. G05 淘气浣熊 · A-Pose 眼罩环纹尾（正 / 右侧 / 背｜建议：减面至 1000 面｜加 CarrySlot 抱货挂点）


### 22\. B08 通用茅草遮阳棚 · 动物农场 LV.3 共享空棚拆件（正 / 右侧 / 背｜拆件规范：仅生成纯木架+倾斜金黄茅草顶空棚，棚下完全留空，严禁粘连干草捆或动物，引擎内复用 B03 干草捆自由摆放，鸡/羊/牛农场 LV.3 通用复用）


### 23\. B09 通用石质饮水槽 · 动物农场 LV.3 共享一模两用（正 / 右侧 / 背｜拆件规范：粗壮灰石水槽 \+ 顶面平铺浅蓝低模水面，无水花粘连；羊/牛场按标准 1.0× 摆放，养鸡场直接 0.65× 缩放作饮水盆复用）


### 24\. A11 北部圆锥草垛装饰 · 单件拆件复用（正 / 右侧 / 背｜拆件规范：单座独立圆锥草垛+顶绳，场景内通过实例化与错落缩放摆出双垛效果）


### 25\. B10 牧场木质吊灯路灯（夜间照明装饰，单视图 Single-View｜生成规范：直接将此 1:1 纯白底无阴影单视图输入 Meshy 6 Single-View Image-to-3D（免切图），目标面数约 120–160 Tris，共享低模色板材质静态合批；灯芯面夜间叠加暖黄 Emission，地面配 1 片 64×64 径向渐变 Additive 暖光斑 Quad（严禁使用实时 Point Light，白天隐藏光斑））


*说明：A12 动物农场独立低模底板为 12–30 Tris 扁平微抬 Quad（Y=+0.02m，关闭 Cast Shadows），直接在团结引擎/Blender 构建，不走 Meshy 生成。*

---

## 实机验收反馈与模型返工铁律记录表（持续更新）

1. **轴向与 Pivot 返工铁律（P0）**：Meshy 导出的 FBX/GLB 多次出现正面非 `+Z`、自带 `-90°/180°` 旋转偏移或轴心悬空问题。今后反重力在 Blender 导出前必须强制执行 `Apply All Transforms`、正面统一对齐 `+Z`、轴心归底中心，并在 Unity 导入后验证无负缩放。  
2. **小型装饰件单视图提效铁律**：体积小、结构简单的装饰件（`B09` 饮水槽、`A11` 圆锥草垛、`B10` 牧场路灯等）不再做三视图切图，直接用无阴影单视图走 Meshy 6 Single-View，实机验证 `B09 / A11` 效果完全达标。  
3. **碎景造型去塑料感铁律**：场景小石子必须使用压扁不规则 6–8 面低模扁石（禁用正方体），散落稻草使用浅金稻草色（`#E0BF59`）扁片（禁用亮绿方块条）。  
4. **资产保护清单**：`D01 / D02 / D03` 暂沿用旧版不重做；`D05` 外壳与 `A12` 独立硬边底板已永久移除。

---

## 铁律 7：3D 资产挂点（Socket / Anchor）与独立发光/可动子节点前置规范

### 7.1 问题溯源（2026-12-14 实机复盘）

`B10` 农场提灯路灯柱导出时未在 Blender 中预埋挂点，也未拆分灯罩玻璃材质槽，导致引擎端靠猜测局部坐标生成的发光方块直接悬停在木柱中央，与挑臂灯笼完全错位。

### 7.2 核心红线（资产制作前置规则）

凡是包含**夜间发光体、粒子特效位、旋转/可动部件、装货/产出点、头顶 UI 锚点**的 3D 资产，**必须在 Blender 清理与导出 FBX 阶段就预埋标准命名的 Empty 挂点或拆分独立材质槽/子网格**。严禁在团结引擎 C\# 代码或 Prefab 中硬编码猜测局部偏移坐标（Magic Offset），也严禁用额外立方体代替真实灯罩发光。

### 7.3 标准挂点与子节点命名规范（强制统一）

* **灯具与夜间发光**：  
  * 优先在 Blender 中将灯罩玻璃面单独拆分为独立材质槽（如 `Mat_LanternGlass`）或独立子网格（`Mesh_LanternGlass`），引擎端夜间直接切换 `URP/Unlit` 暖黄自发光材质，白天切回常规玻璃材质（零多余几何体、零实时 Point Light）。  
  * 同步预埋 Empty 挂点 `Socket_LanternCenter`（位于灯罩精确几何中心）与 `Socket_GroundGlow`（位于灯罩正下方地面 `Y = 0.02` 处，供夜间共享 Additive 地面光晕面片精准对齐）。  
* **旋转与可动部件**：  
  * `Pivot_Blades`（风车扇叶）、`Pivot_Wheel_FL/FR/RL/RR`（车轮）、`Pivot_Door`（门扇）等：独立子节点，轴心精准落在自身旋转中心，且主网格内严禁残留重复的静态重影部件。  
* **特效、产出与装货点**：  
  * `Socket_VFX`（烟囱/机器特效口）、`Socket_Output`（加工成品弹出点）、`Socket_Cargo`（割草机/卡车装货堆叠基准点）。  
* **头顶 UI 锚点**：  
  * `Socket_TopUI`（动物、NPC、食槽与加工机头顶进度条/状态气泡挂点，位于模型最高点上方 `+0.2m`）。

### 7.4 Blender 导出与引擎接入验收标准

5. 所有 `Socket_*` / `Pivot_*` 挂点均为根节点下的直接子物体（Empty 或独立子 Mesh），导出前必须确保 `Scale = (1, 1, 1)` 且无负缩放，FBX 导出勾选保留层级（Hierarchy）。  
6. 引擎端（场景装配与代码）一律通过挂点名称（如 `transform.Find("Socket_LanternCenter")`）或独立材质槽绑定，若缺失挂点应立刻退回反重力在源模型补埋，严禁在引擎里盲猜坐标凑合。

---

## 铁律 8（最高优先级，2026-12-28 正式修订）：高模统一走 Blender 防变形减面流水线

> **修订说明**：经 `BrickKiln` / `IronSmelter` / `CargoCart` 同屏三视角实测对比，**Blender 单次均匀减面在屋脊直边、石材折角、车轮辐条与细框架上明显优于 Meshy 四边面重拓扑**（且同样 0 额外积分消耗）。即日起正式废止旧版“禁止 Blender 减面”，切换为以下统一标准流程：

1. **Meshy 端只出高模，不做低面重拓扑**：所有 3D 资产在 Meshy 中以**高细节 + 纹理**直出后，**直接下载原始未减面高模 `GLB`（或 `FBX`）**归档至 `ArtSource/Models/Meshy_HighPoly_*/`，不再在 Meshy 端压低面。
2. **Blender 统一减面与法线规范（`Tools/Blender/process_v10_3_highpoly_batch.py`）**：
   - 导入后先执行 `Merge by Distance (0.0005m)` 清理重叠顶点（禁止破坏开放边界与接缝）。
   - 执行**单次均匀 `Decimate (Collapse)`**，勾选 `Triangulate = True`、`Delimit: {'UV'}`，按目标区间动态计算 `Ratio = goal_tris / current_tris`（**严禁**使用反向顶点组权重挤压主体）。
   - 执行 `Shade Smooth` + `40°` 锐边标记 + `Weighted Normal (keep_sharp=True)`，保持低模体积折面 crisp 且无黑面/翻转法线。
   - **硬性面数校验断言（`HARD_FLOOR_TRIS`）**：导出前自动校验，建筑/工坊/载具/枢纽 `< 3,000 Tris`、码头/帆船/钓鱼台 `< 2,000 Tris`、中型采集物 `< 1,000 Tris` 直接报错中断导出，禁止覆盖入库。
3. **Unity 导入优化规范**：静态 FBX 开启 `Mesh Compression = Medium`、`isReadable = false`、`Optimize Mesh = Everything`（`optimizeMeshPolygons = true` + `optimizeMeshVertices = true`）、`bakeAxisConversion = true`；仅建筑/大树/角色开启 `Cast Shadows`。
4. **2026-12-21 历史回查归档留存**：Batch 1/2/3（23 件）与 Stage1_Meshy（8 件）此前记录保持不变，后续新批次/返修件一律按 2026-12-28 新版高模→Blender 流水线执行。

---

## 2026-12-20 硬性规则覆盖：Stage 1 全部未制作 3D 资产 100% 使用 Meshy（禁止第三方拼凑）

> **同步来源**：云端 [《Meshy 避坑指南与入库台账》](https://docs.google.com/document/d/1zNiOEB4p5z6letG_1zwKc-Qz3fh1qbjRRRweJKoOH20/edit)（正文内嵌的 25 张三视图原图见云端原文档与 `ArtSource/Ref_3View/`，本地同步版已去除 base64 冗余以保持文本可读）+ 2026-12-20 规则覆盖指令。

1. **100% Meshy 强制覆盖范围**：
   - Stage 1 全部未制作的 3D 模型与道具（含 `B08`、`B09`、`F02`、`G01-Hat` 8 顶职业帽、`H04` 手持道具、`A10`、`A08`、`E09` 装饰件、`H03/H02`、`F05` 街道车辆及缺失的铰链门板）一律 **100% 使用 Meshy 生成**，禁止再从第三方资源包（`ThirdParty/`）拼凑或复用。
   - **大型 / 主体 / 需拆件资产**：使用纯白底（`#FFFFFF`）无影三视图（**Multi-View**）走 Meshy，活动件单独拆分（如 `F02` 的 `HeaderReel_Front`、门板 `Pivot_Door_L/R`）。
   - **小型道具 / 饰品 / 街道装饰**：使用纯白底（`#FFFFFF`）无影单视图（**Single-View**）走 Meshy。
   - **豁免项**：纯 2D / Shader / 动画项（2D UI 图集、粒子贴图、★5 传送光环 Shader、角色与动物动作剪辑）不受此限。
2. **入库前强制流水线（每件 Meshy 模型必过）**：
   - Blender 控面减面（对齐预算面数、正面朝向 Unity `+Z`、底部中心归零 `Y = 0`、`Apply All Transforms` 无负缩放）；
   - 删除多余 Normal / Metallic / Roughness 贴图，仅保留 1 张纯 Albedo 贴图（`ASTC 6×6` / `8×8`）；
   - 按**铁律 7** 配置标准空节点挂点（`Socket_*` / `Pivot_*`）或独立材质槽；
   - 执行 `Tools/Blender/bake_self_ao_to_albedo.py` 烘焙暖棕/冷灰自闭塞 AO 叠进 Albedo（原贴图自动备份至 `Tools/Blender/RawAlbedoBackup/`，**严禁放入 `Assets/`**）。
3. **批次完成后的云端与本地双向同步铁律**：
   - 每完成一批资产入库与 Prefab 原地增量更新后，必须同步更新云端三份权威文档的完成状态：
     1. [《暖阳小牧场 Stage1 — 未制作美术资源缺口总清单》](https://docs.google.com/document/d/117dDItLNMItLxa9JLwcVXAkE9-SnBTHJGyDtJgsAYLg/edit)
     2. [《暖阳小牧场 V9.0 — 3D 资产清单与色板复用规划》](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit)
     3. [《Meshy 铁律与台账》](https://docs.google.com/document/d/1zNiOEB4p5z6letG_1zwKc-Qz3fh1qbjRRRweJKoOH20/edit)
   - 并将最新云端文档同步覆盖回本地 `Docs/Art/` 目录。

### 2026-12-20 Batch 1 生产入库与全量 Self-AO 烘焙台账（Meshy 剩余积分：803）

| 资产编号 | 处理方式 | 实测面数 (Tris) | 纯 Albedo 规格 | Rule 7 挂点 / 拆件 | 状态 |
| :--- | :--- | ---: | :--- | :--- | :--- |
| `F02_CombineHarvester` | Blender 物理拆件 + Self-AO | 2,800 | 512px ASTC 6×6 + 暖棕 AO | `HarvesterBody` + `HeaderReel_Front` + `Pivot_Wheel_FL/FR/RL/RR` + `Socket_TopUI/Cargo/VFX` | ✅ 已入库（待编辑器点增量菜单刷新 Prefab） |
| `G01_Hat_Cashier` | Meshy Single-View + Blender 减面 + Self-AO | 160 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Chicken` | Meshy Single-View + Blender 减面 + Self-AO | 160 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Cow` | Meshy Single-View + Blender 减面 + Self-AO | 160 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Mechanic` | Meshy Single-View + Blender 减面 + Self-AO | 235 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Sheep` | Meshy Single-View + Blender 减面 + Self-AO | 140 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `A10_AppleTree` | Meshy Single-View + Blender 减面 + Self-AO | 272 | 512px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_VFX`（+Z 归零，2.6m） | ✅ 已入库 |
| 存量 12 件 Stage1/Hero | 补齐全量 Self-AO 烘焙 | — | 256/512px Pure Albedo | `B08`/`B09`/`A11`/`B10`/`E03`/`F01`/`G04`/`A03`/`C05`/`F03`/`F06` + 前 8 件 = **26/26 全覆盖** | ✅ 原图全量备份至 `Tools/Blender/RawAlbedoBackup/` |

### 2026-12-20 Batch 2 生产入库与 Self-AO 烘焙台账（Meshy 剩余积分：423）

| 资产编号 | 处理方式 | 实测面数 (Tris) | 纯 Albedo 规格 | Rule 7 挂点 / 拆件 | 状态 |
| :--- | :--- | ---: | :--- | :--- | :--- |
| `B08_ThatchAwning`（复用） | 已于前期入库 + Self-AO | 256 | 512px ASTC 6×6 + 暖棕 AO | `PF_B08_ThatchAwning`（未重复消耗积分） | ✅ 已入库 |
| `B09_WaterTrough`（复用） | 已于前期入库 + Self-AO | 100 | 512px ASTC 6×6 + 冷灰 AO | `PF_B09_WaterTrough` / `_Chicken065`（未重复消耗积分） | ✅ 已入库 |
| `Door_FenceGateLeaf` | Meshy Single-View + Blender 减面 + Self-AO | 140 | 256px ASTC 6×6 + 暖棕 AO | `Pivot_Door_Hinge`（左侧 `X=0`）、`Socket_Handle`（复用 11 处栅栏门） | ✅ 已入库 |
| `Door_ShopBackLeaf` | Meshy Single-View + Blender 减面 + Self-AO | 120 | 256px ASTC 6×6 + 暖棕 AO | `Pivot_Door_Hinge`（左侧 `X=0`）、`Socket_Handle`（`Door_ShopNorthBack`） | ✅ 已入库 |
| `Door_GarageLeaf` | Meshy Single-View + Blender 减面 + Self-AO | 250 | 256px ASTC 6×6 + 暖棕 AO | `Pivot_Door_Hinge`（左侧 `X=0`）、`Socket_Handle`（`Door_TractorGarage`） | ✅ 已入库 |
| `G01_Hat_Straw` | Meshy Single-View + Blender 减面 + Self-AO | 119 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Vet` | Meshy Single-View + Blender 减面 + Self-AO | 120 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `G01_Hat_Security` | Meshy Single-View + Blender 减面 + Self-AO | 249 | 256px ASTC 6×6 + 冷灰 AO | `Socket_HeadMount`、`Socket_TopUI`（+Z 归零） | ✅ 已入库 |
| `H04_Prop_Syringe` | Meshy Single-View + Blender 减面 + Self-AO | 120 | 256px ASTC 6×6 + 冷灰 AO | `Socket_HandGrip`、`Socket_VFX`（0.65m） | ✅ 已入库 |
| `H04_Prop_Megaphone` | Meshy Single-View + Blender 减面 + Self-AO | 120 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HandGrip`、`Socket_VFX`（0.54m） | ✅ 已入库 |
| `H04_Prop_Broom` | Meshy Single-View + Blender 减面 + Self-AO | 120 | 256px ASTC 6×6 + 暖棕 AO | `Socket_HandGrip`、`Socket_VFX`（1.15m） | ✅ 已入库 |
| `H03_ShopTrash` | Meshy Single-View + Blender 减面 + Self-AO | 80 | 256px ASTC 6×6 + 冷灰 AO | `Socket_TopUI`、`Socket_GroundShadow`（0.52m） | ✅ 已入库 |
| `H03_AnimalPoop` | Meshy Single-View + Blender 减面 + Self-AO | 59 | 256px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_GroundShadow`（0.39m） | ✅ 已入库 |
| `H02_BlueDiamond` | Meshy Single-View + Blender 减面 + Self-AO | 64 | 256px ASTC 6×6 + 冷灰 AO | `Socket_TopUI`、`Socket_VFX`（0.54m） | ✅ 已入库 |
| 5 套顾客调色变体 | 复用模型 + `MaterialPropertyBlock` | — | 零新增贴图/材质运行时开销 | `Mat_Meshy_Shopper_1..5.mat` + `RanchGameManager.Simulation.cs` | ✅ 已完成 |

> 注：`Tools/Blender/RawAlbedoBackup/` 累计已备份 **38/38** 份原始 Albedo 贴图；`F02` 联合收割机及任何新版割草车模型按指令暂缓，未做任何改动。

### 2026-12-20 Batch 3 生产入库与 Self-AO 烘焙台账（Meshy 剩余积分：323）

| 资产编号 | 处理方式 | 实测面数 (Tris) | 纯 Albedo 规格 | Rule 7 挂点 / 拆件 | 状态 |
| :--- | :--- | ---: | :--- | :--- | :--- |
| `A08_FlowerBed` | Meshy Single-View + Blender 减面 + Self-AO | 248 | 512px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_GroundShadow`（1.80m） | ✅ 已入库 |
| `A08_WoodBench` | Meshy Single-View + Blender 减面 + Self-AO | 180 | 256px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_GroundShadow`（1.74m） | ✅ 已入库 |
| `E09_BuntingFlags` | Meshy Single-View + Blender 减面 + Self-AO | 160 | 256px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_GroundShadow`（2.57m） | ✅ 已入库 |
| `E09_WeatherVane` | Meshy Single-View + Blender 减面 + Self-AO | 180 | 256px ASTC 6×6 + 暖棕 AO | `Socket_TopUI`、`Socket_GroundShadow`（2.20m） | ✅ 已入库 |
| `F05_CarSedan` | Meshy Single-View + Blender 减面 + Self-AO | 400 | 512px ASTC 6×6 + 冷灰 AO | `Socket_TopUI`、`Socket_GroundGlow`（2.86m） | ✅ 已入库 |
| `E09_StarArch` | Multi-View 待出图 | — | — | 入口星级拱门（受 Nano Banana 配额 429 限制，剩余积分充足） | ⏳ 待补参考图 |
| `F05_Trike` / `F05_Bicycle` | Single-View 待出图 | — | — | 街景三轮车 / 单车（受 Nano Banana 配额 429 限制，剩余积分充足） | ⏳ 待补参考图 |

> 累计 `Tools/Blender/RawAlbedoBackup/` 已备份 **43/43** 份原始 Albedo 贴图；Batch 4 审计结果：`G01`/`G05` 核心与交互动画 FBX、`RanchVfxController` 单材质 `MAT_FX_Soft` 粒子池、`StreetShoutFeedback` 声波环、`WorkshopMachineAnimator`、`InteractiveSwingDoor` 以及 `T_UI_JellyAtlas_1024.png`（54 精灵单图集，含方案 B 底部 4 格与可折叠任务抽屉）均已存在于工程中，仅余 4 套二级弹窗缩略主图待配额重置后补烘。
>
> **2026-12-21 Tuanjie 1.11.2 无损恢复与门扇铰链精准修复已完成**（严格遵循**铁律 8：零非 Meshy 二次减面**，`ExitCode=0`，详情见 [batch23_inplace_report.txt](file:///d:/Project/tuanjie/Cozy-mow-ranch/Docs/Design/Stage1_3D_Previews/batch23_inplace_report.txt)）：
> - **23/23 Batch 1/2/3 模型全部从原包无损重导出并重烘 Self-AO**（零 `DECIMATE` / `remove_doubles` / `TRIANGULATE`）：`G01_Hat_*` (1,496–3,256)、`A10_AppleTree` (4,773)、`Door_*` (2,490–2,987)、`H04_*` (2,422–3,097)、`H03_ShopTrash` (3,884)、`H03_AnimalPoop` (4,285)、`H02_BlueDiamond` (2,856)、`A08_FlowerBed` (3,151)、`A08_WoodBench` (3,332)、`E09_BuntingFlags` (2,848)、`E09_WeatherVane` (2,773)、`F05_CarSedan` (3,000)。
> - **已清除 Unity 二次减面残留**：删除 `A11_ConicalHaystack_Decimated.asset` 与 `B09_WaterTrough_Decimated.asset`，重建 `PF_A11_ConicalHaystack` / `PF_B09_WaterTrough` / `_Chicken065` 直引原生 FBX（各 100 Tris）。
> - **全部 26 扇门板严格铰链边锁死**（`Pivot_Door_L` 严格 `X∈[0.000,+W]`、`Pivot_Door_R` 严格 `X∈[-W,0.000]`，`Z` 居中于 `0.000`，闭门态重置 `localRotation=identity`、零负缩放）。
> - **性能提醒**：如需压缩高频复用件面数（如 `Door_FenceGateLeaf` / `A10_AppleTree` / `H03_*`），后续必须且只能在 **Meshy 端重拓扑**完成，严禁再在 Blender/Unity 减面。

---

### 2026-12-26 V10.0 场景改版：现成资产复用、朝向校正与临时占位资源登记表

> **说明**：本次 V10.0 改版已按云端《美术资源表》与工程既有库最大化复用现成模型及原版草系统，并完成全场景朝向校准（商店、红谷仓、三大加工机台、水车、羊/牛围栏入口与 4 叠绿钞）；仅工程内无对应物的 V10.0 全新构件保留为**临时占位资源（Temp Placeholder）**，待 Meshy 生成精模后原地替换。

1. **已复用/恢复的工程现成资产**：
   - **原版草系统**：重新激活 `09_GrassField_Instanced`（`RanchGrassSystem` GPU 实例化可割草，`InitializeV10` 自动按三块 `GrassBounds_*` 渲染），三大作物田仅留低矮翻耕泥土床。
   - **正式 Meshy 资产**：`E03_ShopShell.fbx`（实机核验红白敞开门面正朝南）+ 2× `PF_E14_VeggieCrate`、`PF_E09_StarArch`、4× `H02_CashBundle.fbx`（`CashSlot_1..4` 四叠清晰排布）、3× `PF_B09_WaterTrough`（羊/牛槽调至可见角）、3× `PF_B08_ThatchAwning`（Lv.3）、`E01_RedBarnSilo`（已回正 `0°` 朝南）、`A03_Windmill`、`D01`–`D03`（已全部回正 `0°` 朝南）、`E04_ShopShelf`、`E05_CashierCounter`、`C05_ChickenCoop`、`PF_B10_LanternPost`、`PF_A11_ConicalHaystack`、`G01`–`G04`。
   - **工程现成 `CozyLowPolyToon` 风格低模**：
     - 围栏：`Farm Life/Fence_3.prefab`（复用明快奶油白 `Mat_S1_AwningCream`，白色鸡栏 290 Tris/段）+ `CartoonTown/Fence_Field.fbx`（原木羊/牛栏 538 Tris/整栏，`yaw=180°` 门洞朝南）
     - 苹果树：`CartoonTown/Tree_Fruits_Apples.fbx`（1,102 Tris/棵，`Colors`+`GlossyColors`；替代 4,773 面超预算的旧 `A10_AppleTree`）
     - 松树：`CartoonTown/PineTree_Bright.fbx`（298 Tris/棵，`Colors.mat`）
     - 许愿井：`Farm Life/Well.prefab`（964 Tris，复用暖木+浅石明快材质）
     - 荒地石堆与灌木：`CartoonTown/StonesX2.fbx`（60 Tris，`Colors.mat`）+ `Farm Life/Bush1.prefab`（147 Tris，复用 `Mat_S1_TreeFoliage` 明快叶绿）
2. **仅余【临时占位资源 — 待 Meshy 替换】的 Blender 临时资产（7 组）**：
   - **P0 核心建筑（优先 Meshy Multi-View）**：`V10_Canteen_Lv1..Lv4`（三视图已归档 `ArtSource/MeshyRefs/Batch_V10/`）、`V10_Blacksmith`、`V10_Sawmill`（含 `Pivot_SawBlade`）、`V10_Waterwheel`（含 `Pivot_Wheel`，已校准 `yaw=-90°` 顺东西水流）、`V10_WoodBridge`。
   - **P1 过渡件**：`V10_Pallet`（待换 Meshy `E11` 木托盘）、`V10_CreekBanks`（已裁剪至 `X=-18..18` 贴齐地图边缘）、`V10_Crop_*`（极简 48 面翻耕泥土床）。
   - **已替换弃用的临时件**：`V10_ShopShelter`、`V10_Stage2Arch`、`V10_WishingWell`、`V10_AppleTree`、`V10_PineTree`、`V10_FenceSeg_White/Wood`、`V10_WildRockCluster`、`V10_WildBush`（均已从主场景移除，不再实例化）。
   - **豁免项（按铁律 5 无需 Meshy）**：`T_Map_MacroAlbedo_V10.png`、`CozyRanch_CreekWater.shader` + `V10_CreekWater.fbx`（已裁剪至 `X=-18..18`）、`V10_PadRing` / `V10_SlotFrame` / `V10_CashZone`。

---

### 2026-12-28 Wave 1 + Wave 2 正式入库台账（25/25 高模 GLB → Blender 统一减面，已实机验收）

> **统一流程**：Meshy 原生未减面高模 `GLB`（或 5 件原生 Smart-Topology `FBX`）归档于 `ArtSource/Models/Meshy_HighPoly_V10_3/`，经 `Tools/Blender/process_v10_3_highpoly_batch.py` 导出至 `Project/Assets/_Game/Art/Models/Stage1/V10_3_Meshy/`（全量 `isReadable: 0`、`meshCompression: Medium`、`optimizeMeshPolygons/Vertices: true`、512px/256px 纯 Albedo ASTC 6×6、`CozyMow/CozyLowPolyToon`）。Wave 2 后实测场景预算：**`ActiveSceneTris = 160,879 / 350,000`、`UniqueMats = 65`、`ShadowCasters = 23`**。

#### Wave 1（11 项 — 表D/表E 2026-12-27 批次）
| 资产 / Prefab | 最终 Tris | 阴影 | 备注 |
| :--- | ---: | :---: | :--- |
| `Bldg_BrickKiln` (`PF_V10_3_BrickKiln`) | 3,998 | On | 保留 `NightFireGlow` |
| `Bldg_IronSmelter` (`PF_V10_3_IronSmelter`) | 4,000 | On | 保留 `NightFireGlow` |
| `Bldg_CargoCart` (`PF_V10_3_CargoCart`) | 4,000 | On | 新账号生成高模 2.21M → 4,000 |
| `Bldg_RopeWorkshop` (`PF_V10_3_RopeWorkshop`) | 3,500 | On | 高模 2.57M → 3,500 |
| `Bldg_JamOilMill` (`PF_V10_3_JamOilMill`) | 4,500 | On | 高模 2.76M → 4,500 |
| `Hub_NorthTrainStation` (`TrainStation_Building`) | 4,500 | On | `YawOffsetDeg=180`，保留 `BoxCollider` |
| `Hub_SteamTrain` (`Train_Animated`) | 4,500 | On | `YawOffsetDeg=90`，轨面 `Y=2.02` |
| `Hub_BoatPier` (`PF_V10_3_BoatPier`) | 3,000 | Off | 高模 1.20M → 3,000 |
| `Hub_Sailboat` (`Boat_Animated`) | 2,999 | Off | `YawOffsetDeg=90`，开阔溪面 |
| `Res_FishingDock` (`PF_V10_3_FishingDock`) | 2,500 | Off | 高模 964k → 2,500 |
| `Res_ReedBeehive` (`PF_V10_3_BeehiveCluster`) | 1,249 | Off | 新账号生成高模 754k → 1,249 |

#### Wave 2（14 项 — 表A/表C 占位替换 + 地铁口 + 脚手架 + 手持工具）
| 资产 / Prefab | 最终 Tris | 阴影 | 备注 |
| :--- | ---: | :---: | :--- |
| `V10_Blacksmith_Meshy` (`PF_V10_Blacksmith`) | 4,000 | On | 替换 V10.0 临时占位 |
| `V10_Sawmill_Meshy` (`PF_V10_Sawmill`) | 4,000 | On | 保留空锚点 `Pivot_SawBlade` |
| `V10_Waterwheel_Meshy` (`PF_V10_Waterwheel`) | 3,500 | On | 保留空锚点 `Pivot_Wheel` |
| `V10_WoodBridge_Meshy` (`PF_V10_WoodBridge`) | 3,500 | On | `rotation_mode='XYZ'` + `yaw=90°` 跨河修正 |
| `V10_3_SubwayEntrance_Meshy` (`PF_V10_3_SubwayEntrance`) | 3,498 | On | 高度归一化 `3.80m` |
| `V10_Canteen_Lv1_Meshy` (`PF_V10_Canteen_Lv1`) | 3,500 | On | 露天野餐桌+提灯柱+木桶 |
| `V10_Canteen_Lv2_Meshy` (`PF_V10_Canteen_Lv2`) | 7,500 | On | `two_stage_free` + `skip_pre_merge` 修复塌陷 |
| `V10_Canteen_Lv3_Meshy` (`PF_V10_Canteen_Lv3`) | 15,000 | On | `two_stage_free` 保花架藤蔓与栏杆细节 |
| `V10_Canteen_Lv4_Meshy` (`PF_V10_Canteen_Lv4`) | 5,000 | On | 红瓦+玻璃花房顶食堂 |
| `V10_3_BuildScaffold_Meshy` (`PF_V10_3_BuildScaffold`) | 744 | Off | 原生 Smart-Topology 直出 |
| `V10_Pallet_Meshy` (`PF_V10_Pallet`) | 456 | Off | 原生 Smart-Topology 直出 |
| `Tool_HandSickle_Meshy` (`Tools/PF_Tool_HandSickle`) | 750 | Off | 新建手持工具 Prefab |
| `Tool_HandAxe_Meshy` (`Tools/PF_Tool_HandAxe`) | 818 | Off | 新建手持工具 Prefab |
| `Tool_HandPickaxe_Meshy` (`Tools/PF_Tool_HandPickaxe`) | 802 | Off | 新建手持工具 Prefab |

#### Wave 3A + 3B（7 项全部入库 + 3 把手持工具已预挂载至 `PlayerFootVisual/V103_HandheldToolMount`）
| 资产 / Prefab | 最终 Tris | 阴影 | 备注 |
| :--- | ---: | :---: | :--- |
| `V10_3_HubLoader_Meshy` (`PF_V10_3_HubLoader`) | 3,000 | On | 高模 1.87M → 3,000（煤斗/货运站共用，已移至 `Z=31.80` 脱离石堤） |
| `V10_3_QuarryOreNode_Meshy` (`PF_V10_3_QuarryOreNode`) | 1,500 | Off | 高模 723k → 1,500（铜银晶石矿） |
| `V10_3_CoalNode_Meshy` (`PF_V10_3_CoalNode`) | 1,500 | Off | 高模 680k → 1,500（黑曜煤矿） |
| `V10_3_RedClayPit_Meshy` (`PF_V10_3_RedClayPit`) | 1,200 | Off | 高模 484k → 1,200（红粘土坑+木桶） |
| `V10_3_BambooCluster_Meshy` (`PF_V10_3_BambooCluster`) | 1,050 | Off | 高模 834k → 1,050（中空竹节竹林簇） |
| `V10_3_BerryBush_Meshy` (`PF_V10_3_BerryBush`) | 6,000 | Off | 高模 2.26M → 6,000（`single_pass_uv + skip_pre_merge`） |
| `V10_3_CottonCluster_Meshy` (`PF_V10_3_CottonCluster`) | 5,999 | Off | 高模 2.43M → 5,999（`single_pass_uv + skip_pre_merge`） |

> **Wave 1 + 2 + 3 + 自然精加工 全量收口（35/35 `.fbx.meta` 全过 `isReadable: 0`、`meshCompression: Medium`）**：

#### 自然精加工批次（3 项替代简易占位树木/向日葵 + 炉火光斑校准）
| 资产 / Prefab | 最终 Tris | 阴影 | 备注 |
| :--- | ---: | :---: | :--- |
| `V10_3_CitrusOrchard_Meshy` (`PF_V10_3_CitrusOrchard`) | 4,000 | Off | 高模 1.03M → 4,000（原位替换 `Gather_Citrus_1..4`） |
| `V10_3_HardwoodTree_Meshy` (`PF_V10_3_HardwoodTree`) | 4,000 | Off | 高模 1.26M → 4,000（原位替换 `Gather_Hardwood_1..3`） |
| `V10_3_SunflowerCluster_Meshy` (`PF_V10_3_SunflowerCluster`) | 3,500 | Off | 高模 1.17M → 3,500（原位替换 `Gather_Sunflower_1..5`，已修复残留多材质槽橙色问题并移出装煤塔石板） |
| `IronSmelter` / `BrickKiln` `NightFireGlow` | — | — | 已居中收进炉口并在白昼默认隐藏 |

> 最终实测场景预算：**`ActiveSceneTris = 266,980 / 350,000`**（余量 83k）、**`UniqueMats = 71`**、**`ShadowCasters = 25 / 30`**；Meshy 剩余积分 **`1,319`**。
