# 美术风格指南与资产规范（Art Style Guide）

## 1. 美术路线（单人独立开发约束）
- **整体风格**：**极简 Low-Poly 3D 资产 + 暖阳清透二阶卡通渲染（2-Step Toon Shader）+ 程序化微肌理/作物/地景合批 + 弹性动画（弹簧阻尼）**。
- **渲染管线**：URP Mobile Forward（关闭 Depth Texture / Opaque Texture / HDR，主光 1 Cascade / `1024×1024` 阴影，基准阴影距离 `45m` 并随相机缩放动态联动，详见第 7 节）。
- **核心 Shader 体系**：
  - 通用建筑/角色/道具：`Project/Assets/Shaders/CozyLowPolyToon.shader`（SRP Batcher 兼容，内置昼夜色温、接触 AO、暖色轮廓光、柔和高光、距离雾与可选风摆）
  - 宏观动态地表：`Project/Assets/_Game/Art/Shaders/CozyRanch_DynamicGround.shader`（1 DrawCall / 单贴图采样 + 程序化草纹/石子/畜栏泥渍/云影/距离雾）
  - 溪流水面：`Project/Assets/_Game/Art/Shaders/CozyRanch_CreekWater.shader`（米级细流波纹 + 十字星光 + 昼夜反射，≤3 次 `vnoise`）
  - 实例化农作物：`Project/Assets/_Game/Shaders/GrassInstancedURP.shader`（配合 `CropTuftMesh.cs` 实现 3 类独立作物、连贯风浪与收割退穗）
  - 程序化地景与软接触影：`Project/Assets/_Game/Resources/Materials/MeadowDetails.shader`（配合 `RanchMeadow.cs` 仅 2 DrawCall 渲染花草/木桩/芦苇睡莲/波浪雨棚/全图接触影与夜灯萤火）

## 2. 零侵入美术替换原则
- 所有 Prefab（位于 `Project/Assets/_Game/Prefabs/`）必须保持 **逻辑根节点与视觉模型节点分离**（例如 `Chassis` / `BladeVisual`）。
- 替换白盒占位网格时，只替换视觉子节点 Mesh/Material，不破坏父节点挂载的脚本引用与 Collider。
- 草地模型统一替换 `GrassInstancedRenderer.grassMesh`，严禁为单株草创建 GameObject 或 Collider。

## 3. 资源与性能规格
- **纹理压缩**：移动端/小游戏统一使用 **ASTC 6×6** 或 **ASTC 8×8**，优先使用共享调色板贴图（Color Palette Atlas）降低 DrawCall 与包体。
- **首包预算**：总资源体积 `<= 15–20 MB`，运行时内存 `<= 300 MB`。
- **源文件管理**：Blender `.blend`、Figma/PSD、未压缩音频等原始工程文件统一存放于仓库根目录 `ArtSource/`，仅将导出后的精简资产放入 `Project/Assets/_Game/Art/` 或 `Audio/`。

## 4. 5 关卡主题色板与核心资产清单

在线权威资源表（已同步标注复用状态）：[暖阳小牧场 V9.0 — 3D 资产清单与色板复用规划 (Google Sheet)](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit?gid=0#gid=0)

| 关卡 | 主题 | 主色调参考 | 核心模型需求 | 状态 |
| :--- | :--- | :--- | :--- | :--- |
| Stage 1 | 晨光草原 | 嫩绿 / 暖阳黄 / 薰衣草紫 | 割草车、三叶草丛、羊/牛/鸡、木围栏、红谷仓、织布机、奶酪坊、烘焙坊、蓝色皮卡、自动喂草皮卡 | 52 项（45 项活跃）：29 项已完成，13 项白底参考图已出(待 Meshy)，4 项待制作/精修 |
| Stage 2 | 向日葵风车谷 | 金黄 / 暖橙 / 浅绿 | 向日葵、风车、乡村货车、第 4 种动物 | 待定 |
| Stage 3 | 雪山温泉牧场 | 雪白 / 冰蓝 / 温泉暖雾 | 雪松、温泉池、山地小火车、第 5 种动物 | 待定 |
| Stage 4 | 海岛热带花田 | 碧海蓝 / 珊瑚粉 / 热带绿 | 棕榈树、热带花丛、白色游艇、第 6 种动物 | 待定 |
| Stage 5 | 云端天空庄园 | 云白 / 鎏金 / 柔紫 | 浮空岛装饰、天空飞艇、第 7–8 种动物 | 待定 |

### 4.1 Stage 1（V9.0 方案 D — 52 项资产同步总览）

> 完整 52 项资产明细（含面数预算、DrawCall、合批方式、制作状态、资产来源策略与贴图/勾边执行规范）已从 Google Sheet 同步导出至 [`Art_Assets_V9.csv`](Art_Assets_V9.csv)。

- **规格基线**：`9:16` 竖屏紧凑世界 `36.0m × 64.0m`（方案 D 标准版），性能红线 `DrawCalls ≤ 50`、`同屏三角面 ≤ 100,000 Tris`、`运行时内存 ≤ 300 MB`。
- **最新制作进度**：
  - `✅ 已完成制作`（25 项）+ `✅ 方案D新增完成`（4 项：`A07` 商店北侧 3.5–4.0m 绿地隔离缓冲带、`E10` 皮卡自动装草站台等）
  - `🎨 白底参考图已出(待Meshy)`（13 项：含 `A03` 山顶风车、`D01`–`D03` 车间机器、`F06` 自动巡航喂草皮卡等）
  - `🆕 待制作 / 待精修`（4 项）
  - `❌ 已移除 / 🔁 已合并`（6 项：按方案 D 精简或合并至通用工坊空壳）

> 需自建与局部改造补件的详细规格（尺寸、面数上限、Blender 枢轴与子节点命名规范）见：[Custom_Models_Spec.md](Custom_Models_Spec.md)。

| 编号 | 资产名称 | 状态 | 本地匹配资源包与 Prefab (`ArtSource/Models/`) | 复用 / 改造 / 重制说明 |
| :--- | :--- | :--- | :--- | :--- |
| `A01` | 牧场主地表与泥沙广场 | `✅ 已完成制作` | 无整图匹配（`4107 Ground_Base_*` / `4135 Floor_Grass` 仅方形拼砖） | 按 V9.0 方案 D `36.0×64.0m` 精准分区自建 400 面单网格地表（含 4 区草场凹槽/3.8m 缓冲带/东侧泥沙工坊区/南侧街道），使用 512px 无缝纯 Albedo |
| `A07` | 商店北侧绿地隔离缓冲带 | `✅ 方案D新增完成` | 自建（`36.0m×3.8m`） | 草场南界与商店北篷间 `3.5m–4.0m` 纯绿地缓冲带，180 面 Static Batch |
| `E10` | 皮卡自动装草站台 (`PF_GrassLoadingBay`) | `✅ 方案D新增完成` | 自建（`3.0m×2.2m`） | 草场东南外沿装草站台与专属踩点，320 面 |
| `F06` | 自动巡航喂草皮卡 (`PF_FeederPickupTruck`) | `🎨 白底参考图已出(待Meshy)` | 待 Meshy Image-to-3D | 装草台至 3 畜栏东食槽 L 型固定巡航，650 面 |
| `A02` | 北侧雪山峰群与起伏丘陵 | `✅ 可直接复用` | `4113 Lowpoly Style` (`DistantBackgroundMountains`, `GrassHillFlat`)；`4143` (`terrain-mountains`, `terrain-world-hill1~4`) | 已有低模雪山峰群与丘陵，统一改用 `MAT_Palette_Main` 调出柔和雪顶与嫩绿丘陵即可静态合批 |
| `A03` | 山顶风车(第2关远景地标) | `✅ 可直接复用` | `4107 Farm Life` (`Windmill.prefab`)；`4135 CartoonTown` (`Windmill_Red.prefab`)；`4143` (`windmill.prefab`) | `4107`/`4135` 红顶风车造型与参考图高度一致（已解压至 ThirdParty），拆分扇叶节点挂自转脚本即可 |
| `A04` | 低模松树/阔叶树(2变体) | `✅ 可直接复用` | `4107 Farm Life` (`Tree_1~7`)；`4143` (`Trees_T` 90款)；`4113` (`Conifer1_Low`/`Conifer2_Low`)；`4135` (`PineTree_*`) | 松树与阔叶树资源极丰富，优先从 `4107`/`4143` 挑 2 款低模树，映射 `MAT_Palette_Main` 并开启 GPU Instancing |
| `A05` | 石板主路与十字步砖 | `✅ 可直接复用` | `4135 CartoonTown` (`StonePath_Straight`/`Cross`/`Corner`)；`4107 Farm Life` (`Ground_Stone_Path_*`) | 石板直段/十字块已解压可用，按草场十字步砖比例缩放拼接并改浅灰石板色 (`#D8D2C5`) 静态合批 |
| `A06` | 门前双车道街道与人行道 | `⚠️ 局部可用/需改色改造` | `4381 ARCADE Vehicles` (`Road_Segment`, `Sidewalk_Single`, `Parking_Slot`)；`4103` (`CarRoad_Double_Straight`) | 可直接拼装街道与人行道，但为压到 260 面 + 1 DrawCall 并适配 `MAT_Ground_Decal` 虚线，建议合并简模 |
| `B01` | 5叶牧草簇(4阶缩放Mesh) | `⚠️ 局部可用/需改色改造` | `4143` (`grass-basic`, `grass-clumb`)；`4107` (`Grass_1~5`)；`4135` (`GrassStems`) | 现有草簇可抽网格作参考，但需严格减面至 `≤24 Tris` 并统一底面枢轴与高度 UV 以适配 `GrassInstancedURP` |
| `C01` | 木围栏模块(直段/转角/门柱) | `✅ 可直接复用` | `4107 Farm Life` (`Fence_1~5`, `Gate`)；`4143` (`fence-classic`, `fence`)；`4113` (`Fence1`/`FenceL`/`FenceGate`) | `4107`/`4143` 木围栏与参考图双横杆牧场围栏高度一致，拆分直段/转角/门柱 3 件套组装 `PF_Fence_Modular` |
| `C02` | 木质草料食槽(带草堆Mesh) | `✅ 可直接复用` | `4107 Farm Life` (`Feeder_1`, `Feeder_2`, `Feeder_2_w_Hay`) | `4107` 自带木质草料食槽及含草堆变体（已解压），与参考图畜栏食槽吻合，改用主色板即可直接复用 |
| `D01` | 奶酪坊(紧凑木压榨机) | `❌ 需重新制作` | 无（12包均无奶酪压榨机，仅 `4107`/`4143` 有通用 `Barrel`） | 现有场景用 `4107/Stable` 占位不符；需按参考图自建 520 面紧凑木压榨机/搅拌桶，预留 Squash&Stretch 节点 |
| `D02` | 织布机(紧凑蓝木框架) | `❌ 需重新制作` | 无（12包均无织布机模型） | 现有场景用 `4107/Woodshed` 占位不符；需按参考图自建 580 面紧凑蓝木框架织布机（含白色羊毛布细节） |
| `D03` | 烘焙坊(紧凑红砖小烤炉) | `❌ 需重新制作` | 无理想匹配（`4143 egypt-oven` / `4113 CookingFireplace` 风格差距大） | 现有场景用 `4107/Henhouse` 占位不符；需按参考图自建 540 面红砖穹顶面包小烤炉（带柴火洞与烟囱白烟挂点） |
| `D04` | 草加工机(干草打包机) | `❌ 需重新制作` | 无理想匹配（`4107 Agricultural_Machine_1~3` 为耕具非打包机） | `4107` 农机外观为耙/犁具，与参考图紧凑轮式方形干草打包机差距大；需自建 620 面打包机（带吐草口） |
| `E01` | 牧场大仓库(红坡顶木仓) | `✅ 可直接复用` | `4107 Farm Life` (`Warehouse.prefab`, `Silo.prefab`)；`4143` (`farm-house`) | `4107/Warehouse` 红坡顶大木仓造型与参考图高度一致（已解压），微调屋顶为牧场暖红 (`#D9483B`) 映射主色板即可 |
| `E02` | 割草机车库(橙白顶棚) | `⚠️ 局部可用/需改色改造` | `4107 Farm Life` (`Shed2.prefab`)；`4103 City Adventure` (`Building_Garage_A`) | `4107/Shed2` 敞口车棚轮廓合适，需将屋顶材质重绘/拆面为参考图的橙白条纹顶棚并补齐车库门框 |
| `E03` | 直营商店主体(红白条纹篷) | `❌ 需重新制作` | 无匹配（`4112` 为现代三层商场，`4113`/`4135` 均为封闭小摊） | 需按参考图自建 `20.0×8.5m` 敞开式 L 型红白条纹遮阳篷直营店主体（1,150 面），确保俯视角不遮挡内部货架 |
| `E04` | 通用木质货架(带容量层) | `❌ 需重新制作` | 无理想匹配（`4135 Fruit_Cart_Shop` 带顶篷挡视角，`4112` 家具合包且偏现代） | 需自建 240 面简洁三层原木展示货架（无顶篷遮挡），并预留标准化商品堆叠槽位锚点供 `PF_Product_Stack` 复用 |
| `E05` | 收银台+收银机+钞票槽 | `❌ 需重新制作` | 无完整匹配（`4379 Counter` 仅有空柜台，无收银机与钞票槽） | 现有场景用 `IceCreamCart` 占位不符；340 面结构简单，建议自建原木收银台 + 低模收银机 + 右侧绿钞堆叠槽 |
| `E06` | 牧场小药房(白红十字亭) | `✅ 可直接复用` | `4103 City Adventure` (`Building_Pharmacy`)；`4135 CartoonTown` (`Hospital`)；`4039` (`SM_Icon_Medical_01/02`) | `4103` 药房或 `4135` 白色卡通医院缩放到 `2.0×1.6m`，搭配 `4039` 医疗十字标牌即可直接复用 |
| `E07` | 第2关传送门(木拱门光环) | `⚠️ 局部可用/需改色改造` | `4107` (`Gate`, `Sign`)；`4113` (`Torii_Basic`, `FenceGate`)；`4143` (`gate-medieval_small`) | 无现成西式“Stage 2”牧场木拱门；可用 `4107` 木桩+横梁木匾快速拼装改造，或自建 480 面木拱门+地面光环 |
| `E08` | 通用地面斜边踩点块(底座) | `❌ 需重新制作` | 无（12包均无超休闲斜边地面踩点块） | 全图 26 处核心交互入口，仅 48 面奶油米白斜边木框底座，建议 Blender 极速自建并精准匹配 UV 读条圈与 GPU Instancing |
| `E09` | 星级装饰包(彩旗/花坛/风向标) | `✅ 可直接复用` | `4135 CartoonTown` (`ColorFlags`, `Balloon_*`)；`4143` (`farm-flower-bed`, `flag-big`)；`4039` (`SM_Icon_Weather_Vane_01`) | 彩旗、花坛、风向标三类星级焕新装饰均有现成低模，统一转 `MAT_Palette_Main` 静态合批即可 |
| `F01` | T1-T3 骑乘割草机(红/橙/蓝) | `⚠️ 局部可用/需改色改造` | `4143 Low Poly Ultimate` (`lawn-mower-ride.prefab`)；`4107` (`Tractor.prefab`) | `4143` 自带低模骑乘割草机！需拆分前部刀盘挂点、补加后部草箱斗，并配红/橙/蓝三阶色板材质做 `PF_Mower_Modular` |
| `F02` | T4-T5 联合收割机(金/星辉) | `⚠️ 局部可用/需改色改造` | `4107 Farm Life` (`Harvester.prefab` 含3变体) | `4107` 自带低模联合收割机（已解压），需拆分前滚筒旋转节点并改麦穗金 (`#F4B942`)/星辉青蓝 (`#4CC9F0`) 色板做 T4/T5 |
| `F03` | 批发钻石采购车(蓝白厢车) | `✅ 可直接复用` | `4103 City Adventure` (`Vehicle_Car_CargoTruck`, `Vehicle_Car_Truck_LightBlue`)；`4381` (`Land/Urban/Utility` 厢车) | 造型与参考图蓝白厢式采购车高度一致，直接改蓝车头+白车厢色板（替换当前不符的橙色农卡） |
| `F04` | 观光大巴(暖橙双层大巴) | `⚠️ 局部可用/需改色改造` | `4143` (`bus-passenger`, `bus-school`)；`4103` (`Vehicle_Car_Bus_Yellow`)；`4381` (多款大巴) | 三包均有低模单层大巴，改暖橙 (`#F08C2E`) 即可用；若严格需要双层观光大巴则需在此基础上加层改模 |
| `F05` | 街景交通包(轿车/三轮/单车) | `✅ 可直接复用` | `4143` (`car-passenger`, `rickshaw` 三轮车, `bike-old`)；`4103` (`Vehicle_Car_Small_*`, `Bike`/`Scooter`)；`4381` (轿车/摩托) | 轿车、三轮车、单车三类全覆盖！统一绑定 `MAT_Palette_Main` 并关闭刚体做纯数学直线巡航与 GPU Instancing |
| `G01` | 通用小人母体(农夫/雇员/顾客) | `⚠️ 局部可用/需改色改造` | `4110 Animated People` (78职业共用 `_MainRig`+35动画)；`4298` (25个Q版角色)；`4107` (`Farmer`/`Woman`/`Boy`/`Girl`) | `4110` 已含农夫/医生/保安/技工/顾客全职业且共用单骨骼可直接跑通，但体型偏修长；若严格贴合参考图 Q 版大头比例，可基于 `4298` 选型重绑统一帽子挂点 |
| `G02` | 蛋鸡(含地面草窝与蛋) | `✅ 可直接复用` | `4107 Farm Life` (`ChickenAnimations.prefab`)；`4143` (`hen`, `chick`, `egg`)；`4135` (`Chicken`) | `4107` 带动画白母鸡 + `4143` 鸡蛋直接复用；地面草窝可用 `4143/hay-pile` 压扁或极简 40 面草圈补齐 |
| `G03` | 绵羊(本体+独立缩放大毛球) | `⚠️ 局部可用/需改色改造` | `4107 Farm Life` (`SheepAnimations.prefab`)；`4143` (`sheep-white.prefab`) | 低模绵羊外观契合，但原模型为一体 Mesh；需在 Blender 拆出独立羊毛球子节点以支持剪毛缩 50% 动效 |
| `G04` | 奶牛(黑白花低模奶牛) | `✅ 可直接复用` | `4107 Farm Life` (`CowAnimations.prefab`)；`4143` (`cow.prefab`) | `4107` 带动画黑白花奶牛与参考图完全吻合（已解压），统一色板材质即可直接复用 |
| `G05` | 淘气浣熊(黑白环纹大尾巴) | `❌ 需重新制作` | 无（12包所有动物均无浣熊，仅有猫/狗/鼠/熊/狼） | 需自定义制作 480 面黑白环纹大尾巴 Q 版淘气浣熊（带骨骼与奔跑/偷抱商品动画） |
| `H01` | 7类农牧商品(蛋/毛/奶/捆/糕/衣/酪) | `⚠️ 局部可用/需改色改造` | `4143` (`egg`, `milk-box`, `hay-cube`, `cheese-circle`/`slice`)；`4107` (`Hay_1`)；`4379` (`Cake_1~4`)；`4039` (图标参考) | 7类商品已有 5 类（蛋/奶/干草捆/蛋糕/奶酪）；缺“羊毛球”与“折叠毛衣” 2 件需补建，并统一 7 件尺寸、堆叠锚点与主色板 |
| `H02` | 绿钞票堆与低模蓝钻石 | `⚠️ 局部可用/需改色改造` | `4143` (`stone-diamond`, `gems`)；`4039` (`SM_Icon_Gem_01`, `SM_Icon_Money_Dollar_01`)；`4379` (`Crystal_1`) | 蓝钻石直接复用 `4143/stone-diamond`；绿钞票缺立体捆扎钞票堆（仅 36 面，极简自建一叠带腰封绿钞即可） |
| `H03` | 商店垃圾与动物便便(2种) | `⚠️ 局部可用/需改色改造` | `4103` (`Trash`, `Prop_Garbage`)；`4143` (`banana-peel`, `apple-core`, `water-bottle-crushed`) | 商店垃圾可直接用 `4103/Trash` 或 `4143` 废品道具；12包均无动物便便，需自建 1 个 44 面卡通便便模型 |
| `H04` | 夸张道具包(针筒/大喇叭/扫帚) | `✅ 可直接复用` | `4039 POLYGON Icons` (`SM_Icon_Syringe_01/02` 针筒, `SM_Icon_Megaphone_01` 大喇叭)；`4143` (`broom.prefab` 扫帚) | 针筒、大喇叭、扫帚三件全齐！调整手持枢轴与尺寸，改用 `MAT_Palette_Main` 即可挂载到角色手部 |
| `H05` | 低模球形烟雾与草屑粒子Mesh | `✅ 可直接复用` | `4143` (`cloud-small`, `leaf-triangle`, `leaf-simple`)；`4039` (`SM_Icon_Smoke_01~03`) | 白烟球可用 `4143/cloud-small`（或内置 24 面低面球），草屑粒子可用 `4143/leaf-triangle`，绑定 `MAT_FX_Soft` 即可 |
| `H06` | 2D头顶气泡/状态图标/踩点字标 | `❌ 需重新制作` | 无现成 2D 图集（`4039` 含 520 个 3D 图标模型可拍图参考） | 需制作统一风格 2D UI 精灵图集 `T_HUD_Icons_1024.png`（头顶气泡/状态图标/26处踩点图标）；可用 `4039` 3D 图标批量渲染垫底 |

## 5. UI 规范与 UGUI 适配铁律
- **铁律：所有 UI 必须完成 UGUI 多分辨率适配**，严禁硬编码像素宽度导致窄屏左右裁切或文字溢出。
- **Canvas 缩放规范**：`CanvasScaler` 统一采用 `Scale With Screen Size`（基准 `1080×1920`），保证 `9:16`、`19.5:9`、`20:9` 及 `3:4` 屏幕下无裁切、不变形。
- **安全区（SafeArea）**：所有贴边 HUD（极简胶囊顶栏、底部库存栏、侧边提示）必须适配 `Screen.safeArea`，顶部强制预留微信/抖音小游戏右上角胶囊按钮安全区边距。
- **弹窗与层级规范**：弹窗/底部抽屉必须使用锚点拉伸 + 左右边距 + `LayoutGroup` 自适应宽度；文本开启 `Best Fit` 或防溢出换行；世界空间投影标签/踩点字标必须严格置于模态弹窗层级之下，严禁穿透遮挡弹窗内容。
- **2026-12-20 100% Meshy 生产铁律覆盖**：Stage 1 全部未制作或无贴图占位的 3D 模型与道具（`G01-Hat` 8 帽、`H04`、`A10`、`A08`、`E09`、`H03/H02`、`F05`、缺失铰链门板）**一律 100% 使用 Meshy 生成，严禁再从 `ThirdParty/` 拼凑或复用**（纯 2D / Shader / 动画除外）。详见 [`Meshy_铁律与台账.md`](Meshy_铁律与台账.md) 与 [`Stage1_未制作美术资源缺口总清单.md`](Stage1_未制作美术资源缺口总清单.md)。
- **2026-12-20 方案 B（微信小游戏定稿版）**：主界面采用「右上留空 + 中上货币胶囊 + 左上日期与成就/设置 + 底部满宽 4 格横块（员工/天赋/2×敬请期待）+ 右下角贴边可折叠任务抽屉（`0.22s EaseOutBack` 左滑展开、`5s` 无操作/`>`/空白处 `0.20s` 缩回）」，移除底部物品条及员工/天赋 2 处地面圈；摄像机 `minFocusZ` 放宽至 `-32.0m`。详见 [`UI设计规范文档_方案B定稿版.md`](UI设计规范文档_方案B定稿版.md) 与 [`Stage1_未制作美术资源缺口总清单.md`](Stage1_未制作美术资源缺口总清单.md)。

## 6. Meshy 3D 模型与动作坐标系及绑点铁律（强制执行）
- **保留直立轴向（外层空 Root + 旋转乘算）**：
  - 所有静态 Meshy `.fbx` 导入时必须开启 `bakeAxisConversion = true`、`meshCompression = Off`。
  - 封装 Prefab 或场景摆放时，**必须**包一层 `(0,0,0)` 空父节点 `Root`（尤其任何运行时会修改 `transform.rotation` 的物体，如 `ParkedGarageMower`、`PF_FeederPickupTruck`、动物、NPC 等），严禁把运行时脚本直接绑在原始 FBX 节点上覆写 `localRotation`（否则会抹除 FBX 自带的 `X = ±90°` 直立补偿旋转导致模型躺倒）。
  - 子网格旋转一律使用 **`Quaternion.Euler(0, yawDeg, 0) * fbx.transform.localRotation`** 乘算。
- **正面朝向统一校准至 Unity `+Z`（实测轴向表）**：
  - **常规单图/正视图静态资产**（如 `G04_Cow_BW`、`04_Sheep_Shaved`、`06_Chicken`、`F06_GrassPickup`、`E02_TractorBarn`、`E04_ShopShelf`、`E13_BlueGarage`、`D01–D03`）：原始正面朝 `-Z`，封装到标准 `+Z` 朝向时叠乘 **`yawDeg = 180°`**。
  - **侧向/三视图导出长轴在 X 的资产**（如 `F01_RideOnMower`、`F02_CombineHarvester`、`05_Sheep_WoolBall`）：原始长轴/车头在 **`-X` / `X`**，**不可盲目套用 `180°`**，必须叠乘 **`yawDeg = 90°`** 使车头/长轴严格对齐 Unity **`+Z`**！
  - **场景朝向公式**（Unity 左手系俯视顺时针为正）：若标准 Prefab 正面为 `+Z`，面朝东 (`+X`) 用 `yaw = +90°`，面朝南 (`-Z`) 用 `yaw = 180°`，面朝西南 (`-X, -Z`) 用 `yaw = -135°`；若直接使用未翻转的原始 `-Z` 建筑 FBX（如 `E02_TractorBarn`），面朝西南门洞用 **`yaw = +48°`**（`-Z` 顺时针转 `+48°` 指向西南，而非 `-38°` 指向东南）。
- **几何中心归底对齐（Bottom-Center Pivot）**：
  - 封装 Prefab 或摆放时按 `Renderer.bounds`（排除 `BlobShadow`）将子网格偏移至 `(-b.center.x, -b.min.y, -b.center.z)`，确保脚底/轮底/底座严格贴地 `y = 0`。
- **关键组合模型与场景绑点规范（实测坐标）**：
  - **绵羊羊毛 (`PF_Meshy_Sheep`)**：`SheepBody` (`04_Sheep_Shaved.fbx`) 用 `yaw = 180°` 对齐 `+Z`；`SheepWoolShell` (`05_Sheep_WoolBall.fbx`) 因原始长轴在 X，必须用 **`yaw = 90°`** 对齐绵羊脊柱 `+Z`，缩放目标 `bodyBounds.size.z * 0.78`，居中在躯干上后部 `(0, min.y + size.y * 0.56, center.z - size.z * 0.09)`，完整包裹躯干且不遮挡黑脸与四肢。
  - **货架摆货点 (`E04_ShopShelf`, 缩放 `2.40m`)**：3 层木板实测顶面高度与阶梯中心为 **`tierY = { 0.365, 0.860, 1.410 }`**、**`tierZ = { -0.40, +0.01, +0.39 }`**、`X = { -0.64, 0, +0.64 }`；所有 `Item_0_0..Item_2_2` 必须以 `bounds.min.y` 精准落于板顶，禁止沿用旧程序化货架高度导致中上层商品陷进木板。
  - **人坐割草拖拉机 (`PlayerMowerVisual`)**：`TractorModel` (`F01_RideOnMower.fbx`, 缩放 `2.15m`) 用 **`yaw = 90°`** 使车头与方向盘朝 `+Z`；在 `DriverSeatAnchor` = **`(0, 0.44, -0.22)`**（`localRotation = identity`）下挂 `MowerDriver_Meshy01`（Humanoid 默认朝 `+Z`，`yaw = 0°`），使角色正坐黄色座椅面对 `+Z` 方向盘，前方刀盘 `MowerBladeVisual` 位于 `(0, 0.14, +1.08)`。
  - **停放拖拉机 (`ParkedGarageMower`)**：必须使用空父节点 `ParkedGarageMower`（位置 `(11.9, 0.04, -9.5)`，旋转 `yaw = -135°` 面朝西南出库）+ 子节点 `Model`（`F01_RideOnMower.fbx`, `yaw = 90°`），确保运行时自动回库改写 `root.rotation` 不破坏子模型直立轴向。
  - **拉草喂食皮卡 (`PF_FeederPickupTruck`)**：`MeshyFeederPickupTruck` (`F06_GrassPickup.fbx`) 必须用 **`yaw = 180°`** 使车头对齐本地 `+Z`、货斗对齐本地 `-Z`（与 `BedGrass_Half/Full` 在 `z = -0.78` 一致）；Root 停放 `yaw = 90°` 时车头朝东 (`+X`) 面向装草台，运行时 L 型巡航始终车头向前行驶。
- **Humanoid 动作与骨骼挂件规范**：
  - 动画统一以 `Unity Humanoid` 30fps 导出并复用同一母体 `Avatar`；帽子/道具等骨骼挂件必须先在世界空间摆正缩放，再 `SetParent(headBone, worldPositionStays: true)` 抵消 `Neck/Head` 约 `47°` 局部倾角，禁止在骨骼局部空间硬设旋转和偏移。

---

## 7. 「晨光草原 / Sunrise」终版美术风格与渲染定稿规范（2026-12-31 定稿 · 强制执行）

本节沉淀自 Stage 1 全量美术风格升级（已通过多视角昼/昏/夜及收割态实拍验收），作为后续所有关卡、Shader、作物及地景装饰的**统一视觉与性能铁律**。

### 7.1 渲染管线与动态阴影基准（URP Mobile）
- **ShadowMap 预算**：`CozyMow_URP_Mobile.asset` 锁定 **1 Cascade、`1024×1024` 分辨率**、基准阴影距离 **`45m`**（`DepthBias = 0.20`、`NormalBias = 0.25`）。相比 `2048 / 160m`，显存与 ShadowCaster 填充率直降 75%，同时近景阴影密度反升至约 `22.8 texels/m` 并消除外围远景无效投射。
- **相机缩放联动阴影**：`CozyCameraFollow.ShadowRange(cameraDistance) = Mathf.Max(45f, cameraDistance * 1.34f)`，随竖屏视口拉远自动扩展阴影距离（差值 `> 0.25m` 才更新），兼顾近景锐利与广角不断影。
- **软阴影档位**：默认 `SoftShadowQuality = Medium (2)`；若微信小游戏/低端安卓机片元负载吃紧，优先降回 `Low (1)`（PCF 9-tap → 4-tap）换取显著帧率余量。

### 7.2 全场景昼夜大气耦合协议（0 额外 DrawCall）
- 所有核心场景 Shader（`CozyLowPolyToon`、`DynamicGround`、`CreekWater`、`GrassInstancedURP`、`MeadowDetails`）统一响应全局 Uniform：`_DuskFactor`、`_NightFactor`、`_DayCloudShadowAmt`、`_AtmosphereShadowTint`（由 `RanchGameManager` 驱动）。
- **三时段视觉锚点**：
  - **白天（Morning/Day）**：暖阳高对比亮面 + 清透薰衣草蓝/天蓝暗面（严禁灰黑脏影）+ 轻柔慢速流云影。
  - **黄昏（Dusk）**：暗面整体向紫蓝过渡，溪流叠加暖橙夕阳反光，集市雨棚暖灯与河畔萤火渐亮。
  - **夜晚（Night）**：环境压暗至清透靛蓝月光底色（保留低亮冷底光不死黑），突出建筑灯影、雨棚暖灯与河畔萤火的冷暖层次。
- **空间纵深**：建筑与地表统一启用线性距离雾（`#pragma multi_compile_fog` + `MixFog`），拉出前景清晰、远景通透的层次感。

### 7.3 五大核心 Shader 美术与性能规范
1. **通用物体（`CozyLowPolyToon.shader`）**：
   - **色阶与体量**：保持二阶卡通亮暗主关系，并在色阶内叠加 `0.32 × saturate(ndotl)` 细微建模过渡，杜绝平涂塑料感；亮侧叠加轻柔暖白轮廓光 + 随底色染色的柔和 Blinn-Phong 高光（16 次幂、`0.14` 强度）。
   - **零成本接触 AO**：世界高度 `0..0.45m` 施加 `26%` 冷灰蓝偏色接触 AO `(0.46, 0.44, 0.54)`，严禁乘向纯黑。
   - **动态与合批**：可选顶点风摆 `_WindSway`（默认 `0` 刚体零开销）；必须保持 **SRP Batcher 兼容**（材质属性放入共享 `UnityPerMaterial` CBUFFER，全局昼夜变量置于 CBUFFER 外且不写入 `Properties`）。
2. **动态大地形（`CozyRanch_DynamicGround.shader`，1 DrawCall）**：
   - **打破机械直边**：用双频世界噪声（`0.22 / 1.65`）对宏观底图做轻微 UV 扰动（`0.0026`），柔化道路与草地接缝而不偏移交互逻辑区。
   - **单贴图 + 纯程序化肌理**：移除畜栏二次贴图采样（`_DirtTex`），单次采样宏观 Albedo 后纯 ALU 叠加绿草冷暖斑块、畜栏踩踏泥渍磨损、像素级草丝/卵石微纹理与飘动云影。
   - **性能红线**：片元噪声严格控制在 **≤ 3 次 `vnoise`** 且禁止新增纹理采样；低端档位可裁掉像素级草丝/卵石微纹理。
3. **溪流水面（`CozyRanch_CreekWater.shader`）**：
   - **视觉**：浅滩青绿至深水湛蓝渐变、世界米级细碎流纹（近水车不拉粗）、瓦片哈希十字星形碎光（`glint`）、岸边波浪白沫与水车暗部投影。
   - **性能红线**：全片元 `vnoise` 严格控制在 **≤ 3 次**（已由旧版 8 次优化精简）。
4. **实例化农作物（`CropTuftMesh.cs` + `RanchGrassSystem.cs` + `GrassInstancedURP.shader`）**：
   - **差异化程序化作物**：放弃单一草簇，按作物定制轻量化程序化网格——小麦（麦穗 `33 Tris`）、三叶草（折痕三心叶 `27 Tris`）、紫花苜蓿（绿叶+紫花穗 `33 Tris`）；以 `UV.x` 编码色素渐变与花穗标记（`> 1.5`）、`UV.y` 编码风弯权重。
   - **风浪与收割反馈**：阵风按世界坐标连贯跨田传播；割草矮化时花穗/麦穗自动缩回茎内，留下整齐青绿短茬与割痕反差。
   - **性能红线**：按作物分 3 批 `Graphics.DrawMeshInstanced`（单批严格 `≤ 1023`，全图 2,142 株约 `66.2k Tris`）；**花叶分色与色素计算必须在顶点着色器完成**，片元着色器保持极简（禁止采样 `SampleSH` 或贴图）；V10 场景必须关闭静态 `CropVisualRoot` 避免重影。
5. **程序化地景装饰与软接触影（`RanchMeadow.cs` + `MeadowDetails.shader`）**：
   - **极简 DrawCall 合批**：田角木桩围栏、野花丛、河岸芦苇与睡莲、集市红白波浪雨棚、全图静物软接触影、夜灯与河畔萤火，统一合成为 **2 个程序化 Mesh**（`foliage` 不透明 + `contact` 半透明，总计约 `10.7k Tris`），**0 贴图、0 GameObject、0 Collider、仅 2 个 DrawCall**；建筑/障碍物显隐变化时每 `0.2s` 零 GC 刷新接触影索引。
   - **移动端 Early-Z 铁律**：`MeadowDetails.shader` 必须使用 `Blend [_SrcBlend] [_DstBlend]` 动态控制混合状态——不透明花木/木桩/雨棚强制 **`Blend One Zero` + `ZWrite On`**（保护移动端 TBDR GPU 的 Early-Z / HSR 优化），仅半透明接触影与夜灯光晕（`_CONTACT`，`renderQueue = 2980`）启用 `Blend SrcAlpha OneMinusSrcAlpha` + `ZWrite Off`。

### 7.4 后续新关卡复用原则
- 新增 Stage 2–5 时，**优先复用上述 5 套 Shader 与 `CropTuftMesh` / `RanchMeadow` 程序化合批架构**，仅通过替换主题色板、昼夜大气参数、作物顶点轮廓与点缀点位即可达成统一绘本级画质，**严禁为小花、芦苇、围栏木桩、软接触影或单株作物回退到逐物体 GameObject / 多材质贴图方案**。
