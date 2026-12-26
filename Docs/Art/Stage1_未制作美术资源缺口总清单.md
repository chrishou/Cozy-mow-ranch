# **暖阳小牧场（Cozy Mow Ranch）Stage 1 — 未制作美术资源缺口总清单**

**统计基准日期**：2026-12-20

**核对依据**：[V9.0 3D 资产清单与面数预算表](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit)、[Meshy 避坑指南与入库台账](https://docs.google.com/document/d/1zNiOEB4p5z6letG_1zwKc-Qz3fh1qbjRRRweJKoOH20/edit)、[UI 设计规范文档（2026-12-20 方案 B 定稿）](https://docs.google.com/document/d/1uBdP7fqJkkfH0Y1ZD5tIxPWWTTyUMVmXG9q93DQ-c9Y/edit)、[Stage 1 核心游戏设计文档 (GDD)](https://docs.google.com/document/d/1BVH-UhuHGcEKcRJvQVTFxl9lKVAA1EsudIui4v-TMfs/edit) 及 Stage 1 实机运行截图。

**说明**：本清单聚焦 **Stage 1 首发必需缺口**，已剔除已入库生效的核心资产（如 `A01` 双手绘地表与 SDF 泥地、`A03` 风车、`B10` 路灯、`C05` 鸡舍、`D01`–`D03` 露天机器保护项、`E01`–`E05`/`E10`–`E14`、`F01`/`F03`/`F06`、`G01`–`G05` 本体、`H01` 六类商品与 `PF_InteractRing`），并标注已永久废弃项（`A12`、`D05`、`E08`）。

# **一、全局缺口总览（Stage 1 剩余工作量速查）**

| 资产大类 | 未制作 / 待补齐总量 | P0（阻塞核心闭环/提审） | P1（体验与氛围完整度） | 推荐落地负责人与方式 |
| :---- | :---- | :---- | :---- | :---- |
| **1\. 3D 模型与场景构件** | **10 项核心 \+ 1 项贴图 AO 精修** | **4 项** | **6 项 \+ 1 项精修** | 反重力（**全量统一走 Meshy 生成**，大件三视图 Multi-View / 小装饰单视图 Single-View \+ Blender 清理与挂点烘焙） |
| **2\. 动作与机械/程序动效** | **4 大类（约 18 条）** | **11 条** | **7 条** | 反重力（骨骼重定向 / 拆件）+ 程序（DOTween / 曲线驱动） |
| **3\. 粒子与光效特效（VFX）** | **10 项** | **5 项** | **5 项** | 反重力 / 程序（统一共用 `MAT_FX_Soft`，严禁实时 Point Light） |
| **4\. 2D UI 切图与图标** | **4 组（归入 1 张 1024 Atlas）** | **3 组** | **1 组** | UI 美术 / 反重力（严格对齐 2026-12-20 方案 B 规范） |
| **5\. Stage 2–5 换皮预留** | **18–23 件专属低模 \+ 4 张色板** | **0** | **P2（首发后启动）** | 复用 Stage 1 骨架与脚本，零重模换皮 |

# **二、3D 模型与场景构件缺口明细（10 项核心 \+ 1 项精修）**

**统一生产铁律（2026-12-20 锁定）**：所有剩余 3D 模型与场景道具**100% 统一使用 Meshy 生成**以保证全场景 Low-Poly 风格高度统一，不再从第三方模型包拼凑；其中体积较大或结构复杂件（如 `B08`、`F02`、`E09` 木拱门等）走**无阴影纯白底三视图 Multi-View**，小型装饰与单件道具（如 `B09`、职业帽、`H04`、`A10`、`A08`、`H03`/`H02`、`F05` 等）走**无阴影纯白底单视图 Single-View**，全部严守铁律 1.5（纯平光零阴影）与铁律 4/6/7（仅留 1 张 ASTC 纯 Albedo、+Z 朝前归底、Blender 预埋标准挂点）。（仅 2D 地表贴图、Shader 粒子片与 2D UI 切图不走 Meshy。）

## **2.1 P0 — 首发核心闭环必补（4 项）**

| 编号 | 资产名称 | 当前状态 | 制作方式与规格要求 |
| :---- | :---- | :---- | :---- |
| **B08** | 通用茅草遮阳棚（动物场 LV.3 共享） | ✅ 已入库 + Self-AO 烘焙完成 | 纯木架 \+ 茅草顶空棚（256 Tris），棚内留空，鸡/羊/牛场 LV.3 西侧扩建区共享；`B08_ThatchAwning_Albedo.png` 已完成暖棕 Self-AO 烘焙（原图备份至 `RawAlbedoBackup/`） |
| **B09** | 通用石质饮水槽 / 饮水盆（动物场 LV.3 共享） | ✅ 已入库（含鸡场 0.65×）+ Self-AO 烘焙完成 | 100 Tris，Meshy Single-View；羊/牛 1.0×，鸡场 0.65× 缩放复用；`B09_WaterTrough_Albedo.png` 已完成冷灰 Self-AO 烘焙 |
| **F02** | T4–T5 黄金联合收割机 | ✅ 已完成入库 + Blender 物理拆件 + Rule 7 挂点 + Self-AO 烘焙 | 2,800 Tris，已拆分 `HarvesterBody` (1,893) + `HeaderReel_Front` (394，滚筒中心枢轴) + `Pivot_Wheel_FL/FR/RL/RR` (4 轮独立枢轴) + `Socket_TopUI/Cargo/VFX`，FBX 瘦身至 198 KB |
| **Door** | 全场景互动门扇与 `Pivot_Door_L/R` 铰链拆件 | ✅ Batch 2 Meshy 门扇已入库并完成场景原地替换 | 已由 Meshy Single-View 产出 3 套模块化门扇并校准左侧铰链枢轴 `X=0` + Self-AO 烘焙：`Door_FenceGateLeaf`（140 Tris）、`Door_ShopBackLeaf`（120 Tris）、`Door_GarageLeaf`（250 Tris）；已通过 Tuanjie 批处理完成全场景 13 处 `InteractiveSwingDoor` 共 **26 扇** `Pivot_Door_L/R` 原地挂载替换 |

## **2.2 P1 — 场景丰富度与玩法完整度（6 项 \+ 1 项质感精修）**

| 编号 | 资产名称 | 当前状态 | 制作方式与规格要求 |
| :---- | :---- | :---- | :---- |
| **G01-Hat** | 8 种雇员职业帽子 \+ 5 类顾客服装色板变体 | ✅ 8/8 职业帽 Meshy 全量入库 + 5 套顾客调色变体完成（Batch 1+2） | Batch 1（5 顶）：`Cashier` 160 / `Chicken` 160 / `Cow` 160 / `Mechanic` 235 / `Sheep` 140 Tris；Batch 2（3 顶）：`Straw` 119 / `Vet` 120 / `Security` 249 Tris（256px Pure Albedo + Self-AO + `Socket_HeadMount`/`Socket_TopUI`）；5 套柔和顾客调色已通过零额外材质 `MaterialPropertyBlock` 写入 `RanchGameManager.Simulation.cs` 并补建 `Mat_Meshy_Shopper_4/5.mat` |
| **H04** | 角色手持强化道具包（针筒 / 大喇叭 / 扫帚） | ✅ Batch 2 Meshy 全量入库 | Meshy Single-View 产出 3 件：`H04_Prop_Syringe`（120 Tris，0.65m）、`H04_Prop_Megaphone`（120 Tris，0.54m）、`H04_Prop_Broom`（120 Tris，1.15m），256px Pure Albedo + Self-AO + `Socket_HandGrip`/`Socket_VFX` |
| **A10** | 北部苹果树（带红苹果） | ✅ 已完成 Meshy Single-View 入库（Batch 1） | 272 Tris（`A10_AppleTree.fbx`），512px Pure Albedo ASTC 6×6 + Self-AO + `Socket_TopUI`/`Socket_VFX` + `PF_A10_AppleTree` GPU Instancing 1 DC |
| **A08** | 门前街道花坛 / 木长椅 / 路灯细节套装 | ✅ Batch 3 Meshy 已入库 | `A08_FlowerBed`（248 Tris，512px Pure Albedo + 暖棕 Self-AO）、`A08_WoodBench`（180 Tris，256px Pure Albedo + 暖棕 Self-AO），含 `Socket_TopUI`/`Socket_GroundShadow` |
| **E09** | ★1–★5 五星牧场升星焕新装饰包 | ⏳ 2/4 核心件已完成 Meshy 入库（Batch 3） | 已入库：`E09_BuntingFlags`（160 Tris，256px）、`E09_WeatherVane`（180 Tris，256px）；待补：`E09_StarArch` 入口星级拱门（Multi-View 参考图受图像配额 429 限制待重置）；花坛复用 `A08_FlowerBed`；★5 风车传送门光环沿用轻量 Shader |
| **F05** | 门前街道过路车辆（轿车 / 三轮车 / 单车） | ⏳ 1/3 已完成 Meshy 入库（Batch 3） | 已入库：`F05_CarSedan`（400 Tris，512px Pure Albedo + 冷灰 Self-AO + `Socket_TopUI`/`Socket_GroundGlow`）；待补：`F05_Trike`、`F05_Bicycle`（参考图受图像配额 429 限制待重置） |
| **H03 / H02** | 商店垃圾、动物便便模型 \+ 独立蓝钻石掉落件 | ✅ Batch 2 全部 3 件 Meshy 入库 | `H03_ShopTrash`（80 Tris，牛奶盒+纸团+香蕉皮）、`H03_AnimalPoop`（59 Tris，卡通螺旋）、`H02_BlueDiamond`（64 Tris，亮蓝切面钻），256px Pure Albedo + Self-AO + Rule 7 挂点 |
| **AO 精修** | 核心 Meshy 模型自身 AO 叠进 Albedo \+ 底部假接触阴影片 | ✅ 存量 26 件 + Batch 2 新 12 件 + Batch 3 新 5 件（**43/43**）Self-AO 全部烘焙完成 | 已通过 `Tools/Blender/bake_self_ao_to_albedo.py` 全量烘焙暖棕/冷灰 Self-AO 叠进 `Base Map`（43 份原图备份至 `Tools/Blender/RawAlbedoBackup/`，0 新增开销）+ 全场景共用 `FX_ContactShadow` |

# **三、动作与动画资源缺口明细（4 大类，约 18 条）**

| 分类 | 具体动作 / 动效项 | 优先级 | 实现方案建议（低成本 / 高表现） |
| :---- | :---- | :---- | :---- |
| **1\. 人形角色动画（`G01` 共用 Humanoid）** | `Idle` 待机、`Run` 奔跑、`Carry_Idle` 抱货待机、`Carry_Run` 抱货奔跑、`Drive_Sit` 驾驶割草机坐姿 | **P0** | 直接重定向第三方包 `4110 Animated People` / `4361` 基础动作，全员共用 1 套 Animator Controller |
| **1\. 人形角色扩展动作** | `Work_Action`（投喂/收银/清扫/治病通用作业）、`Shout_Megaphone`（街边举喇叭招客） | **P1** | 2 条通用上半身/全身循环动作，搭配 `H04` 手持道具即可覆盖全部职业反馈 |
| **2\. 动物动画（鸡/羊/牛/浣熊）** | 鸡/羊/牛：`Walk` 漫步、`Eat` 低头吃草、`Produce` 产出 Q 弹缩放、`Sick` 生病垂头/抖动；绵羊：`WoolMesh` 剪毛缩 50% 渐进复原 | **P0** | 优先采用轻量程序化摇摆/挤压缩放 \+ 简单骨骼，严格杜绝高面蒙皮开销 |
| **2\. 浣熊专属动画（`G05`）** | `Steal_Carry`（胸前抱赃物逃跑）、`Scared_Flee`（被赶跑受惊加速） | **P1** | 工程已有 `Walk`/`Run`，仅需补 2 条交互态动作并绑定 `CarrySlot` |
| **3\. 机器、载具与门扇机械动效** | `D01` 烤炉开工挤压拉伸 ±18%、`D02` 织布机大木轮/布卷旋转与毛线轴弹跳、`D03` 奶酪机摇把旋压与桶身呼吸；`F01`/`F02` 刀盘/滚筒与车轮自转；全场景门扇 `InteractiveSwingDoor` ±90° 弹性摆动 | **P0** | 全部采用脚本/DOTween 驱动拆件节点（零 Animator 负担），需确保源模型按铁律 3/7 完成拆件与 Pivot 归位 |
| **4\. UI 微动效（方案二定稿）** | 二级弹窗 `0.22s EaseOutBack` 弹入、果冻按钮 `0.92×` 按压回弹、右下角任务抽屉 `0.22s` 向左滑出 / `0.20s` 缩回右侧 | **P0** | `RectTransform.anchoredPosition` 与 `localScale` 补间实现，零每帧 GC |

### **3.1 2026-12-21 动作资源 Meshy 生产定稿清单与接入红线（✅ 已全部完成并接入）**

- **执行报告**：`Docs/Design/Stage1_3D_Previews/stage1_animation_report.txt`（Tuanjie 批处理 `ExitCode=0`）
- **单骨架修复**：`01_BaseCharacter_Rigged.fbx` 显式映射 22 根 `mixamorig:*` 骨骼 → **`G01_Avatar`（`valid=True, isHuman=True`）**，彻底消除历史 `Transform 'Hips' not found` 报错。
- **省包减重**：删除 21 份重复动作 FBX（含 `01_BaseCharacter_Textured.fbx` 与 3 份浣熊动画 FBX），**释放 63.71 MB**；仅保留 `01_BaseCharacter_Rigged.fbx` 与 `07_Raccoon.fbx` 各 1 份源骨架。
- **人形 `.anim`（`Assets/Animations/Humanoid/`，共 17 条 + `Mask_Human_UpperBody.mask`）**：全部 10 条定稿动作已入库接入 `AC_PlayerFoot`（11 Base 状态 + `UpperBody` 层）与 `AC_PlayerMowerDriver`：
  - **2026-12-22 待机动作更新**：已用 Meshy 免费预设 `待机 9`（`Idle_9`，0 积分）原地替换 `Anim_Human_Idle.anim`（`len=2.00s, loop=True, keepOriginalPositionY=1`），动作幅度更沉稳自然；临时 `01_BaseCharacter_Idle_Calm.fbx` 已删除。
  - **P0（7/7）**：`Anim_Human_Idle`、`Anim_Human_Run`、`Anim_Human_Carry_Idle`、`Anim_Human_Carry_Run`、`Anim_Human_Push_Mow`（Meshy 预设 `向前边推东西边走`，0 积分）、`Anim_Human_Drive_Sit`、`Anim_Human_Work_Action`（`M08_SweepFloor`）
  - **P1（3/3）**：`Anim_Human_Treat_Heal`（`M07_SyringePlunge`）、`Anim_Human_Shout_Megaphone`（`M04_MegaphoneShout`）、`Anim_Human_Happy_Cheer`（`M10_HappyClap`）
  - **附加（7 条）**：`Anim_Human_Walk` + `FeedToss` / `BroomSwing` / `VictorySpin` / `AngryStomp` / `WipeSweat` / `OffDutyStretch`
- **浣熊 `.anim`（`Assets/Animations/Animals/Raccoon/`，3/3）**：`Raccoon_Sneak_Walk`（`狐狸-走`）、`Raccoon_Steal_Carry`（Meshy 预设 `狐狸-低头嗅闻`，0 积分）、`Raccoon_Scared_Flee`（`狐狸-跑`），已升级 `AC_Raccoon.controller`。
- **奶牛 / 绵羊（Meshy 四足 Auto-Rig，0 积分，余额 323）**：
  - 奶牛（`03_Cow_Rigged.fbx`，`Mooosaic` 1,000 面 33 骨 + 512px ASTC 6×6 纯 Albedo）：已提取 `Cow_Idle`（`牛-待机01`）、`Cow_Walk`（`牛-走`）、`Cow_Eat`（`小鹿-低头嗅闻`）至 `Assets/Animations/Animals/Cow/`，搭建 `AC_Cow.controller` 并原地升级 `PF_Meshy_Cow.prefab`。
  - 绵羊（`04_Sheep_Rigged.fbx`，`Low Poly Lamb` 536 面 29 骨）：已提取 `Sheep_Idle`（`小鹿-待机01`）、`Sheep_Walk`（`小鹿-走01`）至 `Assets/Animations/Animals/Sheep/`，搭建 `AC_Sheep.controller` 并原地升级 `PF_Meshy_Sheep.prefab`（保留 `SheepWoolShell` 50% 剪毛缩放）。
  - 删除 5 份重复动物动作 FBX，**额外释放 24.92 MB**。
- **鸡（轻量程序化 4 态）**：Meshy 四足（127 个）与双足（652 个）预设库均无任何鸟/鸡动作，按定稿保持无蒙皮静态低模零额外开销，走程序化 `Walk / Eat / Produce / Sick` 动作。
- **浮空与帽子修正**：14 条人形动作 `RootT.y` 已归地（站立/搬运/工作 `0.93m`、驾驶 `0.72m`、`XZ` 锁原地）；8 个员工 Prefab + `PlayerFoot` 帽子 `localPosition.y` 下调至 `0.26`、`MowerDriver` 下调至 `0.20`。
- **原地挂载**：已重绑 12 个角色/动物 Prefab 与 8 个场景 `Animator`，并接入 `CozyMeshyPlayerMotion.cs`（零每帧 GC）。

# **四、粒子与光效特效缺口明细（10 项，统一共用 `MAT_FX_Soft`）**

| 序号 | 特效名称 | 优先级 | 触发场景与表现规格 |
| :---- | :---- | :---- | :---- |
| 1 | **割草爆草屑粒子 \+ 高阶草双倍闪光** | **P0** | 割草机切割成熟草丛时喷溅低模草叶粒子；Lv.2+ 高阶草与黄金巨草触发金色爆草闪光 |
| 2 | **收银金币弹跳 \+ 65px 钞票吸附拖尾** | **P0** | 结账弹出绿钞/金币，玩家靠近 65px 范围内弧线吸附飞向角色 |
| 3 | **产出 & 加工完工微光星花** | **P0** | 动物下蛋/产毛/产奶、或 `D01`–`D03` 加工产出成品落至木托盘时触发轻盈星花 |
| 4 | **动物/设施头顶异常状态气泡效** | **P0** | 生病（红十字/紫感叹号）、缺草、满仓等 World-Space 轻量提示动画 |
| 5 | **建筑/围栏升级扩建光柱与落尘烟圈** | **P0** | 踩满 `PF_InteractRing` 升级或动物场向西扩建时，底部扩散一圈柔和尘烟 \+ 暖金光柱 |
| 6 | **`D01` 烤炉白烟球 \+ 炉膛暖火脉冲** | **P1** | 绑定 `SmokeAnchor`/`HearthFireAnchor`，烟囱飘出低模白烟球，炉口暖橙自发光呼吸（禁 Point Light） |
| 7 | **`D03` 奶酪机金黄发酵气泡** | **P1** | 绑定 `BubbleAnchor`，开工时桶口冒出金黄色低模气泡 |
| 8 | **街边大喇叭叫卖声波扩散环** | **P1** | 角色在南侧街道叫卖时，以角色为中心向外扩散 2–3 圈半透明声波环 |
| 9 | **批发蓝卡车满载喷钻粒子** | **P1** | 完成度 ≥35% 批发装满发车时，抛物线喷出低模蓝钻石粒子与星光 |
| 10 | **★1–★5 升星礼花彩带 \+ 第 2 关风车光环** | **P1** | 达成星级里程碑时全场礼花；★5 通关后点亮东北角风车传送门旋转光环 |

# **五、2D UI 切图与图集缺口明细（对齐 2026-12-20 方案 B 定稿）**

所有 2D UI 切图与业务图标统一打包进 **1 张 `1024×1024` Sprite Atlas（ASTC 6×6）**，确保主 HUD 常驻 `≤ 4 Batches`：

| 组别 | 缺口明细 | 优先级 | 说明 |
| :---- | :---- | :---- | :---- |
| **1\. 5 张通用 9-Slice 基础切片** | `UI_Card_Main_9Slice`、`UI_Row_Sub_9Slice`、`UI_Ribbon_Header_White_9Slice`、`UI_Btn_Jelly_White_9Slice`、`UI_Progress_Bar_9Slice` | **P0** | 白底切片运行时通过 `Image.color` 染色复用，覆盖主界面与全部二级弹窗 |
| **2\. 2026-12-20 新版主界面新增切片** | 方案 B 底部 4 格满宽横块底托（暖杏橙 / 薄荷绿 / 半透浅蓝）、底部图标（员工草帽 / 天赋嫩芽 / 锁定图标）、右下角贴边任务抽屉底托（左圆角右齐边）与绿勾角标 | **P0** | 同步移除原底部库存条切图；右上角完全留空适配微信/抖音小游戏胶囊 |
| **3\. 核心业务图标与头顶气泡集** | 6 类商品 2D 图标（蛋/毛/奶/糕/衣/酪）、8 种雇员头像、天赋技能图标、货币（金币/钻石）、13 处剩余地面交互圈图标、头顶状态气泡 | **P0** | 可基于第三方 `4039` 低面 3D 图标包统一风格渲染出图后打入图集 |
| **4\. 4 套二级弹窗专属主图** | 动物农场 LV.1–LV.3 扩建缩略预览图（3 动物 × 3 档）、旅游团巴士 IAA 弹窗主图 | **P1** | 用于扩建弹窗与双倍客流激励视频弹窗，提升点击转化率 |

# **六、已废弃项与后期预留说明**

* **已永久废弃（无需再制作）**：`A12` 动物场独立泥地板块（已由 `CozyRanch_DynamicGround.shader` 动态 SDF 替代）、`D05` 加工车间外壳（改为东侧露天广场）、`E08` 旧版方形踩点块（已全面替换为 `PF_InteractRing` 发光圆环，且员工/天赋 2 处地面圈已迁入底部常驻 UI）。  
* **Stage 2–5 后期换皮预留（P2，不阻塞首发）**：第 2 关（风车花田）、第 3 关（海滨果园）、第 4 关（雪山奶酪谷）、第 5 关（星辉蜜蜂庄园）全部 100% 复用 Stage 1 角色骨架、动作与交互系统，每关仅需额外制作 **1 张 `256×256` 主色板 \+ 4–6 件专属低模装饰件**（4 关合计 18–23 件），待 Stage 1 首发跑通核心留存与商业化数据后再启动。

# **七、2026-12-22 实机场景临时资源全量审计与补录**

经直接扫描 `Stage1_Ranch.scene`（共 **701 个** Unity 原生 Cube/Cylinder/Sphere/Quad 节点）与 `RanchGameManager.Simulation.cs` 运行时生成逻辑，补录以下临时/占位/未接线资产：

## **7.1 零美术成本 — 已有 Meshy 资产但代码未接线（P0 立即改绑）**

| 编号 | 资产 / 绑定字段 | 当前实机临时状态 | 已有正式资产 |
| :---- | :---- | :---- | :---- |
| **F04-Fix** | `prefabTourBus` 旅游大巴 | 场景绑定为 `fileID: 0`（空），运行时用 `prefabPickup` 放大 4.4m 顶替 | `PF_Meshy_TourBus.prefab`（已存在） |
| **H03-Fix** | `ShopTrash` 商店垃圾 | `Simulation.cs:4240` 硬编码 `PrimitiveType.Cylinder` | `PF_H03_ShopTrash`（已绑 `prefabTrash`） |
| **H02-Fix** | `DroppedLoot` 蓝钻掉落 | `Simulation.cs:4505` 硬编码 `PrimitiveType.Cube` | `PF_H02_BlueDiamond`（已绑 `prefabDiamond`） |
| **H01-Fix** | `GroundEgg` / `FlyingDrop` / `CrateItem` / `CustCarryItem` | 全量使用原生 Sphere / Cube / Cylinder | `prefabEgg` / `prefabMilk` / `prefabCheese` / `prefabCake` / `PF_Meshy_Sweater`（缺独立羊毛球） |
| **F05-Fix** | `SpawnPasserby("car")` 轿车 | `Simulation.cs:3583` 仍用 `prefabJeep`（ThirdParty） | `PF_F05_CarSedan.prefab`（Batch 3 已入库） |
| **H04-Fix** | 手持道具 3 件（针筒/喇叭/扫把） | 已入库绑定，运行时 0 调用 | `PF_H04_Prop_Syringe / Megaphone / Broom` 挂 `Socket_HandGrip` |

## **7.2 Unity 原生几何体占位项（待补 Meshy 或静态合批替换）**

| 编号 | 占位对象组 | 当前数量与形态 | 优先级 | 处理建议 |
| :---- | :---- | :---- | :---- | :---- |
| **H01-W** | 羊毛球（生毛 `Wool`） | 运行时 Sphere | **P0** | Meshy Single-View `H01_WoolBall`（~80 Tris） |
| **H02-B** | 绿钞捆 `CashBill` / `CashStack` | ✅ 已入库并完成接线（`PF_H02_CashBundle.prefab`） | **P0** | 2026-12-22 Meshy `T3 Preview` 产出 320 Tris（`256px` Pure Albedo + 暖棕 Self-AO + `H=0.48, S=0.38`），已绑定 `prefabCashBundle` 替换运行时钞票堆与飞行钞票 |
| **H04-Bag** | 玩家背后木箱 & 手持草篮 | 场景 Cube ×4 + 运行时隔板 ×3 + `BasketBase` ×1 | **P1** | Meshy Single-View 精致木框与草篮（~80–120 Tris） |
| **C01-Seg** | 牧场木围栏主体（仅门扇已换） | 场景 Cube ×436（`Post`184/`Brace`138/`Rail`92/`PostL/R`22） | **P1** | 模块化拼接并静态合批，降对象数与 DC |
| **E03-Clean** | 商店残留拼墙与条纹雨棚 | 场景 Cube ×27（`ShopAwning*`17 + 墙体/门框 10） | **P1** | 核对 `PF_E03_ShopShell` 覆盖后清理多余 Cube |
| **E04-Crate** | 货架木箱底座/锁罩/托盘样本 | 场景 Cube ×43（`CrateBox/Rim`12/`PalletSample`9/`Slot`16/`ShelfLockOverlay`6） | **P1** | 补 Meshy 陈列箱/货盘或保持低面静态合批 |
| **C02-Hay** | 食槽木壁与草料填充块 | 场景 Cube ×62（`Wall*`24/`BaseBottom`6/`HayFill`6/`Runner`9/`Slat`12/`ScatteredHay`5） | **P1** | 统一换 Meshy `C02_FeedTrough` + `B03_HayPile` |
| **E05-Rope** | 收银排队红绒绳隔离桩 | 场景 Cylinder `Stanchion`×8 + Cube `Rope_*`×6 | **P2** | Meshy Single-View `E05_QueueStanchion`（~90 Tris） |
| **E15** | 车库木桶与木箱装饰 | 场景 Cylinder `GarageBarrelW`×1 + Cube `GarageCrateE1/E2`×2 | **P2** | 复用 `E14` 或 Meshy 装饰木桶木箱 |
| **E16** | 牧场木质指示牌 `SignPost`/`SignBoard` | 场景 Cube ×2 | **P2** | Meshy Single-View 小木牌（~80 Tris） |
| **A02-Env** | 远景草丘与白云 | 场景 Sphere ×17（`SunnyHill*`8 + `Puff`9） | **P2** | 低面纯色远景球可保留或换低面云丘网格 |

## **7.3 仍依赖 ThirdParty 第三方包（违反 100% Meshy 铁律，待替换）**

| 编号 | 绑定字段 / 场景实例 | 当前来源 | 优先级 | 替换目标 |
| :---- | :---- | :---- | :---- | :---- |
| **F05-Bike** | `prefabBike`（及 `StreetBike_E/W`） | `ThirdParty/City Adventure/Vehicle_Bike_Bike.prefab` | **P1** | Meshy Single-View `F05_Bicycle`（~250 Tris） |
| **F05-Trike** | `prefabPickup` / `prefabRickshaw` | `ThirdParty/City Adventure` 车辆复用 | **P1** | Meshy Single-View `F05_Trike`（~320 Tris） |
| **F05-Jeep** | `prefabJeep` | `ThirdParty/City Adventure` | **P1** | 切换为已入库 `PF_F05_CarSedan` |
| **H01-3P** | `prefabHayBale` / `prefabCrate` / `prefabMilk` / `prefabEgg` | `ThirdParty/Farm Life` & `polyperfect` | **P1** | 补 Meshy 统一风格低模（`H01_Egg / Milk / HayBale`）并接入运行时池 |

*(注：场景中的 `BlobShadow`×29、`ZoneVisualQuad`×18、`WindowGlow_Night`×2、`OvenMouthGlow`×1、`SouthRoadExtension`×1、`RingSeg`×12 属正常 Shader/功能面片，非待替换美术占位。)*

---

# **八、2026-12-26 V10.0 改版资产复用与临时占位资源台账**

> **执行原则**：严格对照云端《美术资源表》（Sheet 1 `3D资产与面数预算` + Sheet 4 `V10.0新增与废弃资产清单`）及工程现存美术资产，优先复用工程内已有的正式 Meshy 模型、`09_GrassField_Instanced` 可割草系统及 `CozyLowPolyToon` 兼容的现成低模资源（围栏/苹果树/松树/水井/石头/灌木），保证 WebGL 红线（`≤ 100k Tris`、`≤ 50 Batches`）；仅 V10.0 全新引入且工程内无对应物的地标与地形过渡模型保留为**【临时占位资源】**，后续待 Meshy 生成正式精模后原地替换。

## **8.1 已优先复用的工程现成资产（Meshy 正式模型 + 原版草系统 + 现成 CozyLowPolyToon 资产）**

| V10.0 场景节点 / 用途 | 实际复用的工程现成资产 | 来源 / 编号 | 状态与说明 |
| :--- | :--- | :--- | :--- |
| 三大可割草作物田 (`09_GrassField_Instanced`) | 原版 GPU 实例化可割草系统 `RanchGrassSystem`（`CozyMow/GrassInstancedURP`）+ 低矮翻耕泥土床 | `B01` / V9 原版草系统 | ✅ 已重新启用 `09_GrassField_Instanced`（`m_IsActive: 1`），移除尖刺状占位模型，运行态由 `InitializeV10` 在 Wheat/Clover/Alfalfa 三大田渲染原版随风摆动可割草簇 |
| 南岸中轴商店棚 (`Shop_Pavilion`) | `E03_ShopShell.fbx` + `Mat_Stage1_E03_ShopShell`（2,200 Tris） | Meshy `E03` | ✅ 已替换临时 `V10_ShopShelter`，经 Tuanjie 实机截图验证 `yaw=180°` 红白条纹敞开店面正朝南（`-Z`） |
| 商店旁果蔬装饰木箱 (`Shop_VeggieCrate_1..2`) | `PF_E14_VeggieCrate.prefab`（106 Tris ×2） | Meshy `E14` | ✅ 已复用正式 Meshy 资产 |
| 北岸顶中第二关出口牌坊 (`Stage2_WoodenArch`) | `PF_E09_StarArch.prefab`（384 Tris） | Meshy `E09` | ✅ 已替换原临时 `V10_Stage2Arch` |
| 商店收钱区绿钞堆 (`Zone_Cash_Shop/CashSlot_1..4`) | `H02_CashBundle.fbx` + `Mat_Stage1_H02_CashBundle`（320 Tris ×4） | Meshy `H02-B` | ✅ 通过 `CashSlot_1..4` 清晰排布 4 叠绿钞于翠绿地框内 |
| 鸡/羊/牛栏石质饮水槽 (`WaterTrough_*`) | `PF_B09_WaterTrough.prefab`（Meshy 100 Tris ×3，鸡栏 0.65×） | Meshy `B09` | ✅ 已复用正式 Meshy 资产，羊/牛槽调至左上角避免被动物遮挡 |
| 鸡/羊/牛栏 Lv.3 茅草遮阳棚 (`ThatchAwning_*_Lv3`) | `PF_B08_ThatchAwning.prefab`（Meshy 256 Tris ×3，Lv.3 激活） | Meshy `B08` | ✅ 已复用正式 Meshy 资产 |
| 鸡栏白色围栏 (`PlotGroup_Chicken`) | `ThirdParty/Farm Life/Content/Prefabs/Fences/Fence_3.prefab`（290 Tris/段，`CozyLowPolyToon`） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_FenceSeg_White`，0°/90° 正交围栏留西侧入口 |
| 羊栏 / 牛栏原木围栏 (`PlotGroup_Sheep` / `Cow`) | `ThirdParty/CartoonTown-LowPolyAssets/Models/Fences/Fence_Field.fbx`（538 Tris/整栏，`Colors.mat`） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_FenceSeg_Wood`，`yaw=180°` 门洞正朝南对准投喂踩圈 |
| 东岸苹果林 (`PlotGroup_Apple`) | `ThirdParty/CartoonTown-LowPolyAssets/Models/Trees/Tree_Fruits_Apples.fbx`（1,102 Tris/棵，`Colors`+`GlossyColors`） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_AppleTree`（注：V9 `PF_A10_AppleTree` 单棵 4,773 面会超 WebGL 100k 红线，故直接复用工程现成 1,102 面苹果树） |
| 周边松树林带 (`Perimeter_Forest_And_Decor`) | `ThirdParty/CartoonTown-LowPolyAssets/Models/Trees/PineTree_Bright.fbx`（298 Tris/棵，`Colors.mat`） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_PineTree` |
| 食堂旁许愿井 (`WishingWell`) | `ThirdParty/Farm Life/Content/Prefabs/Small Buildings/Well.prefab`（964 Tris，`CozyLowPolyToon`） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_WishingWell` |
| 外扩荒地灰石堆与灌木 (`Obstacles_*`) | `CartoonTown/StonesX2.fbx`（60 Tris，`Colors.mat`）+ `Farm Life/Bush1.prefab`（147 Tris，复用 `Mat_S1_TreeFoliage` 明快叶绿） | 工程现成模型 | ✅ 已替换原临时 `PF_V10_WildRockCluster` / `PF_V10_WildBush` |
| 西北角红谷仓 (`BigBarn_Warehouse`) | `E01_RedBarnSilo.fbx` | Meshy `E01` | ✅ 正式 Meshy 资产沿用迁址，已回正 `0°` 白门正朝南对准 `Pad_Barn` |
| 东北角风车 (`NE_Stage2_Windmill`) | `A03_Windmill.fbx` | Meshy `A03` | ✅ 正式 Meshy 资产沿用迁址（纯景观，已去光环） |
| 露天加工机台 (`Processor_Chicken/Sheep/Cow`) | `D01_BakeryOven` / `D02_LoomMachine` / `D03_CheeseMachine` | Meshy `D01`–`D03` | ✅ 正式 Meshy 资产沿用迁址，已消除旧斜角全部回正 `0°` 朝南对准交互垫 |
| 商店 4+2 货架与收银台 (`ShopShelf_1..6`, `CashierCounter`) | `E04_ShopShelf.fbx` / `E05_CashierCounter.fbx` | Meshy `E04` / `E05` | ✅ 正式 Meshy 资产沿用迁址（预留 `ShopShelf_5/6` 初始关闭待解锁） |
| 鸡舍、角色与动物 (`ChickenCoop_1`, `G01–G04`) | `C05_ChickenCoop.fbx` / `PF_Meshy_*` | Meshy `C05`, `G01`–`G04` | ✅ 正式 Meshy 资产沿用迁址 |
| 牧场提灯路灯与北部草垛 (`Lantern_*`, `NorthHaystack_*`) | `PF_B10_LanternPost.prefab` / `PF_A11_ConicalHaystack.prefab` | Meshy `B10` / `A11` | ✅ 正式 Meshy 资产沿用迁址 |

## **8.2 剩余临时占位资源清单（仅工程无对应物的 V10.0 新增构件 — 均标记为【临时资源 / 待 Meshy 替换】）**

| 资产 / Prefab 命名 | 归属图集 | 单件面数 | 当前定位 | 待 Meshy 替换说明 |
| :--- | :--- | ---: | :--- | :--- |
| `PF_V10_Canteen_Lv1` .. `Lv4` | `Mat_Stage1_V10_LandmarkAtlas` | 980–3,544 | **⚠️ 临时资源（占位）** | 已按 `1.8m` 主角尺度重做 `Lv.1`（`6.0×4.5×3.6m`）至 `Lv.4`（`9.0×6.5×4.8m`），三视图见 `ArtSource/MeshyRefs/Batch_V10/V10_Canteen_Lv1..4_3View.jpg`，待 Meshy Multi-View 精模替换 |
| `PF_V10_Blacksmith` | `Mat_Stage1_V10_LandmarkAtlas` | 676 | **⚠️ 临时资源（占位）** | 南岸露天铁匠铺（`(-10.5,-10.0)`，`4.5×4.0m`，熔炉+铁砧+工具架），待出三视图走 Meshy Multi-View 替换 |
| `PF_V10_Sawmill` | `Mat_Stage1_V10_LandmarkAtlas` | 636 | **⚠️ 临时资源（占位）** | 南岸露天锯木台（`(-20.0,-10.0)`，`4.5×4.0m`，含 `Pivot_SawBlade`），待出三视图走 Meshy Multi-View 拆件替换 |
| `PF_V10_Waterwheel` | `Mat_Stage1_V10_LandmarkAtlas` | 792 | **⚠️ 临时资源（占位）** | 中央溪流水车（`(+5.2,-1.8)`，`yaw=0°`，直径 `3.6m×厚0.9m` 竖直东西向切入水面，`Pivot_Wheel` 严格绕世界 Z 轴顺流单轴旋转），待 Meshy Multi-View 拆件替换 |
| `PF_V10_WoodBridge` | `Mat_Stage1_V10_EnvAtlas` | 600 | **⚠️ 临时资源（占位）** | 1号左桥 `(-11,0)` / 2号右桥 `(+11,0)`（`宽4.8m×跨度6.4m`），待 Meshy Multi-View 替换 |
| `PF_V10_Pallet` | `Mat_Stage1_V10_EnvAtlas` | 96 | **⚠️ 临时资源（占位）** | 12 处 `1.6m×1.6m` 员工堆叠木托盘，待 Meshy Single-View 正式 `E11` 木托盘替换 |
| `PF_V10_CreekBanks` | `Mat_Stage1_V10_EnvAtlas` | 1,004 | **⚠️ 临时资源（地形过渡）** | 直线东西向 `X ∈ [-36,+36]` 沙质河岸（两端 `X = ±28.5..±36.8` 已用巨石+松林自然封口遮挡），后续岸边卵石可换 Meshy 鹅卵石 |
| `PF_V10_Crop_Wheat` / `Clover` / `Alfalfa` | `Mat_Stage1_V10_EnvAtlas` | 260/块 | **⚠️ 风格化作物簇（占位）** | `3.5×4.0m` 模块化 `0.76m–0.92m` 齐腰贴地作物簇（金黄 `#F5C542` / 亮翠绿 `#52C41A` / 绿叶紫花 `#A855F7`），与 `09_GrassField_Instanced` 运行态割草系统协同 |
| `PF_V10_PineTree` / `PF_V10_WildBush` | `Mat_Stage1_V10_EnvAtlas` | 84 / 52 | **⚠️ 远景缓冲低模（占位）** | 专用于 `76.0m×76.0m` 外围森林缓冲带与荒地灌木（压控 WebGL 总面数 ≤ 100k）；可玩区内伐木松林继续使用现成 `CartoonTown/PineTree_Bright` |
| `PF_V10_ShopShelter` / `Stage2Arch` / `WishingWell` / `AppleTree` / `FenceSeg_White` / `WildRockCluster` | *(已从场景移除)* | — | **🗑️ 已替换废弃** | 均已替换为工程现成 Meshy / `Farm Life` / `CartoonTown` 资产，不再实例化 |

## **8.3 豁免项（按铁律 5 无需 Meshy）与 56.0m × 56.0m 封版验收指标**
- `T_Map_MacroAlbedo_V10.png`（2048×2048 2D 手绘宏观底图，覆盖 `76.0m×76.0m` 地形与 `56.0m×56.0m` 可玩区，南侧纯草地无马路）
- `CozyRanch_CreekWater.shader` + `V10_CreekWater.fbx`（384 Tris 程序化流动河面，`Z ∈ [-2.5,+2.5]`、`X ∈ [-36,+36]`）
- `PF_V10_PadRing`（80 Tris 直径 `2.2m` 纯白空心互动圆环 + `Ring_ProgressFill` 进度填充层，`Y=0.03`）/ `PF_V10_SlotFrame`（`1.6×1.6m` 蓝框）/ `PF_V10_CashZone`（`2.4×2.4m` 翠绿地框 + 6 叠 Meshy 绿钞）
- **56.0m × 56.0m 改版实机 WebGL 预算核验**：`EstRenderedTrisInclOutline ≤ 100,000`、`UniqueMats = 46 (≤ 50)`、`ShadowCasters = 24 (≤ 80)`、`PointLight = 0`、`SSAO = 0`、`URP Decals = 0`、`0` 加载告警。


