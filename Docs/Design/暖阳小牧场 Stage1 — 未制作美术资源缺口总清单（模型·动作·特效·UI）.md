# **暖阳小牧场（Cozy Mow Ranch）Stage 1 — 未制作美术资源缺口总清单**

**统计基准日期**：2026-12-20

**核对依据**：[V9.0 3D 资产清单与面数预算表](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit)、[Meshy 避坑指南与入库台账](https://docs.google.com/document/d/1zNiOEB4p5z6letG_1zwKc-Qz3fh1qbjRRRweJKoOH20/edit)、[UI 设计规范文档（2026-12-20 方案 B 定稿）](https://docs.google.com/document/d/1uBdP7fqJkkfH0Y1ZD5tIxPWWTTyUMVmXG9q93DQ-c9Y/edit)、[Stage 1 核心游戏设计文档 (GDD)](https://docs.google.com/document/d/1BVH-UhuHGcEKcRJvQVTFxl9lKVAA1EsudIui4v-TMfs/edit) 及 Stage 1 实机运行截图。

**说明**：本清单聚焦 **Stage 1 首发必需缺口**，已剔除已入库生效的核心资产（如 `A01` 双手绘地表与 SDF 泥地、`A03` 风车、`B10` 路灯、`C05` 鸡舍、`D01`–`D03` 露天机器保护项、`E01`–`E05`/`E10`–`E14`、`F01`/`F03`/`F06`、`G01`–`G05` 本体、`H01` 六类商品与 `PF_InteractRing`），并标注已永久废弃项（`A12`、`D05`、`E08`）。

## **最新进度同步（2026-12-20）**

* **Batch 1（已完成）**：`A10` 苹果树 \+ 5 顶 `G01-Hat` 职业帽（已完成 Meshy 下载、Blender 焊缝减面、去多余 PBR 贴图、Rule 7 挂点预埋、自闭塞 AO 烘焙与 Unity 增量代码接入）。  
* **暂缓项**：`F02` 联合收割机及新版割草车资产暂缓制作，待《\[讨论稿\] 割草车 T1–T8（24级）功能进化与拆件拼装设定案》评审定稿后再启动。  
* **当前推进**：Batch 2 核心场景与互动道具（`B08`、`B09`、铰链门板、剩余职业帽、`H04` 手持道具、`H03`/`H02` 福利事件道具）+ V9.1 玩法体验逻辑落地。

## **一、全局缺口总览（Stage 1 剩余工作量速查）**

| 资产大类 | 未制作 / 待补齐总量 | P0（阻塞核心闭环/提审） | P1（体验与氛围完整度） | 推荐落地负责人与方式 |
| :---- | :---- | :---- | :---- | :---- |
| **1\. 3D 模型与场景构件** | **10 项核心 \+ 1 项贴图 AO 精修** | **4 项** | **6 项 \+ 1 项精修** | 反重力（**全量统一走 Meshy 生成**，大件三视图 Multi-View / 小装饰单视图 Single-View \+ Blender 清理与挂点烘焙） |
| **2\. 动作与机械/程序动效** | **4 大类（约 18 条）** | **11 条** | **7 条** | 反重力（骨骼重定向 / 拆件）+ 程序（DOTween / 曲线驱动） |
| **3\. 粒子与光效特效（VFX）** | **10 项** | **5 项** | **5 项** | 反重力 / 程序（统一共用 `MAT_FX_Soft`，严禁实时 Point Light） |
| **4\. 2D UI 切图与图标** | **4 组（归入 1 张 1024 Atlas）** | **3 组** | **1 组** | UI 美术 / 反重力（严格对齐 2026-12-20 方案 B 规范） |
| **5\. Stage 2–5 换皮预留** | **18–23 件专属低模 \+ 4 张色板** | **0** | **P2（首发后启动）** | 复用 Stage 1 骨架与脚本，零重模换皮 |

## **二、3D 模型与场景构件缺口明细（10 项核心 \+ 1 项精修）**

**统一生产铁律（2026-12-20 锁定）**：所有剩余 3D 模型与场景道具**100% 统一使用 Meshy 生成**以保证全场景 Low-Poly 风格高度统一，不再从第三方模型包拼凑；其中体积较大或结构复杂件（如 `B08`、`F02`、`E09` 木拱门等）走**无阴影纯白底三视图 Multi-View**，小型装饰与单件道具（如 `B09`、职业帽、`H04`、`A10`、`A08`、`H03`/`H02`、`F05` 等）走**无阴影纯白底单视图 Single-View**，全部严守铁律 1.5（纯平光零阴影）与铁律 4/6/7（仅留 1 张 ASTC 纯 Albedo、+Z 朝前归底、Blender 预埋标准挂点）。（仅 2D 地表贴图、Shader 粒子片与 2D UI 切图不走 Meshy。）

### **2.1 P0 — 首发核心闭环必补（4 项）**

| 编号 | 资产名称 | 当前状态 | 制作方式与规格要求 |
| :---- | :---- | :---- | :---- |
| **B08** | 通用茅草遮阳棚（动物场 LV.3 共享） | 已有无阴影三视图，待入库装配 | 纯木架 \+ 茅草顶空棚（约 260 Tris），棚内留空，鸡/羊/牛场 LV.3 西侧扩建区共享 |
| **B09** | 通用石质饮水槽 / 饮水盆（动物场 LV.3 共享） | 已有无阴影单/三视图，待入库装配 | 约 80 Tris，支持 Meshy 6 Single-View；羊/牛 1.0×，鸡场 0.65× 缩放复用 |
| **F02** | T4–T5 黄金联合收割机 | 暂缓（待 T1–T8 割草车功能进化讨论稿定稿） | 约 2,800 Tris，拆 `HarvesterBody` \+ `HeaderReel_Front`（前旋转滚筒）+ 4 轮，用于 ★4 里程碑进化 |
| **Door** | 全场景互动门扇与 `Pivot_Door_L/R` 铰链拆件 | 待全场景统一改造 | 所有围栏门、商店门、谷仓门拆为默认闭合门扇，侧边烘焙 `Pivot_Door_L/R` 铰链，支持 ±90° 双向推开回弹 |

### **2.2 P1 — 场景丰富度与玩法完整度（6 项 \+ 1 项质感精修）**

| 编号 | 资产名称 | 当前状态 | 制作方式与规格要求 |
| :---- | :---- | :---- | :---- |
| **G01-Hat** | 8 种雇员职业帽子 \+ 5 类顾客服装色板变体 | 进行中（5/8 已完成，Batch 1；剩余 3 顶待补） | 全量由 Meshy Single-View 生成（约 80–120 Tris/顶），统一挂载于 `G01` 的 `HeadHatSlot`；5 类顾客通过色板/顶点色变体区分 |
| **H04** | 角色手持强化道具包（针筒 / 大喇叭 / 扫帚） | 资产包已有源件，待适配挂点 | 全量由 Meshy Single-View 生成（2 倍卡通比例，约 100–140 Tris/件），Blender 校准 `HandPropSlot` 手持枢轴 |
| **A10** | 北部苹果树（带红苹果） | 已完成（Batch 1） | 由 Meshy 生成（带饱满红苹果的低模树冠，约 260 Tris，GPU Instancing 1 DC） |
| **A08** | 门前街道花坛 / 木长椅 / 路灯细节套装 | 资产表标「待精修」 | 由 Meshy Single-View 统一生成花坛与木长椅（约 180–220 Tris，静态合批） |
| **E09** | ★1–★5 五星牧场升星焕新装饰包 | 待制作/装配 | ★2 彩旗、★3 两侧花坛、★4 入口木拱门与红白风向标均由 Meshy 生成（拱门走 Multi-View，小装饰走 Single-View），★5 风车传送门光环走 Shader 特效 |
| **H03 / H02** | 商店垃圾、动物便便模型 \+ 独立蓝钻石掉落件 | 待补齐 | 均由 Meshy Single-View 生成（垃圾/便便/蓝钻石约 40–80 Tris；街景三轮车/单车/轿车约 350–450 Tris，GPU Instancing） |
| **AO 精修** | 核心 Meshy 模型自身 AO 叠进 Albedo \+ 底部假接触阴影片 | 待批处理执行 | Blender 脚本自动烘焙暖棕/冷灰自身 AO 叠进现有 `Base Map`（原图放 `Assets/` 外备份，0 新增开销）+ 全场景共用材质 `FX_ContactShadow`（`≤ 2 Batches`） |

## **三、动作与动画资源缺口明细（4 大类，约 18 条）**

| 分类 | 具体动作 / 动效项 | 优先级 | 实现方案建议（低成本 / 高表现） |
| :---- | :---- | :---- | :---- |
| **1\. 人形角色动画（`G01` 共用 Humanoid）** | `Idle` 待机、`Run` 奔跑、`Carry_Idle` 抱货待机、`Carry_Run` 抱货奔跑、`Drive_Sit` 驾驶割草机坐姿 | **P0** | 直接重定向第三方包 `4110 Animated People` / `4361` 基础动作，全员共用 1 套 Animator Controller |
| **1\. 人形角色扩展动作** | `Work_Action`（投喂/收银/清扫/治病通用作业）、`Shout_Megaphone`（街边举喇叭招客） | **P1** | 2 条通用上半身/全身循环动作，搭配 `H04` 手持道具即可覆盖全部职业反馈 |
| **2\. 动物动画（鸡/羊/牛/浣熊）** | 鸡/羊/牛：`Walk` 漫步、`Eat` 低头吃草、`Produce` 产出 Q 弹缩放、`Sick` 生病垂头/抖动；绵羊：`WoolMesh` 剪毛缩 50% 渐进复原 | **P0** | 优先采用轻量程序化摇摆/挤压缩放 \+ 简单骨骼，严格杜绝高面蒙皮开销 |
| **2\. 浣熊专属动画（`G05`）** | `Steal_Carry`（胸前抱赃物逃跑）、`Scared_Flee`（被赶跑受惊加速） | **P1** | 工程已有 `Walk`/`Run`，仅需补 2 条交互态动作并绑定 `CarrySlot` |
| **3\. 机器、载具与门扇机械动效** | `D01` 烤炉开工挤压拉伸 ±18%、`D02` 织布机大木轮/布卷旋转与毛线轴弹跳、`D03` 奶酪机摇把旋压与桶身呼吸；`F01`/`F02` 刀盘/滚筒与车轮自转；全场景门扇 `InteractiveSwingDoor` ±90° 弹性摆动 | **P0** | 全部采用脚本/DOTween 驱动拆件节点（零 Animator 负担），需确保源模型按铁律 3/7 完成拆件与 Pivot 归位 |
| **4\. UI 微动效（方案二定稿）** | 二级弹窗 `0.22s EaseOutBack` 弹入、果冻按钮 `0.92×` 按压回弹、右下角任务抽屉 `0.22s` 向左滑出 / `0.20s` 缩回右侧 | **P0** | `RectTransform.anchoredPosition` 与 `localScale` 补间实现，零每帧 GC |

### **3.1 2026-12-21 动作资源 Meshy 生产定稿清单与接入红线**

#### **1\. 人形通用动作（G01 主角 / 8 类员工 / 顾客共用 1 套 Meshy Humanoid 骨架，共 10 个）**

仅对 1 个标准 T-Pose / A-Pose 的 G01 基础素体执行一次 Meshy Auto-Rig，再批量套用 Meshy 动作库导出（帽子 G01-Hat 与手持道具 H04 通过 Unity 挂点绑定，不进骨架）：

| 优先级 | 动作命名（Clip） | 使用角色与场景 | 是否循环 | Meshy 检索关键词 |
| :---- | :---- | :---- | :---- | :---- |
| **P0** | `Anim_Human_Idle` | 主角、全部员工、顾客待机 | Loop | Idle / Breathing Idle |
| **P0** | `Anim_Human_Run` | 主角、员工、顾客空手快跑 | Loop | Run / Jogging / Casual Run |
| **P0** | `Anim_Human_Carry_Idle` | 双手抱商品/草箱站立 | Loop | Carry Idle / Holding Box Idle |
| **P0** | `Anim_Human_Carry_Run` | 双手抱商品/草箱快跑搬运 | Loop | Carry Run / Running With Box |
| **P0** | `Anim_Human_Push_Mow` | T1 手推割草机推行（上草自动切） | Loop | Push / Pushing Cart / Wheelbarrow |
| **P0** | `Anim_Human_Drive_Sit` | T2+ 骑乘割草车/拖拉机驾驶 | Loop | Sitting Driving / Driving |
| **P0** | `Anim_Human_Work_Action` | 工坊加工、收银、扫垃圾/清粪便通用 | Loop | Working / Sweeping / Interacting |
| **P1** | `Anim_Human_Treat_Heal` | 兽医/主角靠近病畜打针安抚 | Once | Kneel / Petting / Healing |
| **P1** | `Anim_Human_Shout_Megaphone` | 安保举喇叭驱赶浣熊 / 揽客 | Once | Cheering / Calling / Shouting |
| **P1** | `Anim_Human_Happy_Cheer` | 里程碑升级庆祝 / 顾客买单满意 | Once | Victory / Happy Jump / Clap |

#### **2\. 动物动作（Meshy 双足优先 \+ 四足轻量化兜底）**

* **浣熊（双足直立 Q 版形态，走 Meshy 双足 Auto-Rig \+ 动作库，3 个动作）**：`Raccoon_Sneak_Walk`（鬼祟溜达，搜 Sneak）、`Raccoon_Steal_Carry`（抱赃物逃跑，搜 Carry Run）、`Raccoon_Scared_Flee`（被赶惊逃，搜 Scared Run）。  
* **鸡 / 绵羊 / 奶牛（各 4 状态：Walk / Eat / Produce / Sick）**：优先尝试 Meshy 四足绑定导出 Walk 与 Eat；若四足权重穿模或缺少预设，全部改用 Unity 轻量程序化动画（Q 弹缩放挤压 \+ 头部点头，绵羊剪毛 50% 缩放 WoolMesh），零蒙皮开销。

#### **3\. Meshy 动作导出与团结引擎接入红线**

* **单骨架复用到顶**：仅保留 G01 主体 1 份带蒙皮 FBX，其余 9 个动作 FBX 在 Unity 内仅提取 .anim 剪辑并删除冗余 Mesh/贴图。  
* **统一 Humanoid Avatar**：全部人形 .anim 设为 Humanoid 并复用同一份 G01\_Avatar，开启 Keyframe Reduction / Optimal 压缩并关闭多余 Scale 曲线。  
* **可选 UpperBody AvatarMask**：搬运奔跑（Carry\_Run）可通过上半身遮罩叠加下肢跑动与上肢托举，减少动作变体。

## **四、粒子与光效特效缺口明细（10 项，统一共用 `MAT_FX_Soft`）**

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

## **五、2D UI 切图与图集缺口明细（对齐 2026-12-20 方案 B 定稿）**

所有 2D UI 切图与业务图标统一打包进 **1 张 `1024×1024` Sprite Atlas（ASTC 6×6）**，确保主 HUD 常驻 `≤ 4 Batches`：

| 组别 | 缺口明细 | 优先级 | 说明 |
| :---- | :---- | :---- | :---- |
| **1\. 5 张通用 9-Slice 基础切片** | `UI_Card_Main_9Slice`、`UI_Row_Sub_9Slice`、`UI_Ribbon_Header_White_9Slice`、`UI_Btn_Jelly_White_9Slice`、`UI_Progress_Bar_9Slice` | **P0** | 白底切片运行时通过 `Image.color` 染色复用，覆盖主界面与全部二级弹窗 |
| **2\. 2026-12-20 新版主界面新增切片** | 方案 B 底部 4 格满宽横块底托（暖杏橙 / 薄荷绿 / 半透浅蓝）、底部图标（员工草帽 / 天赋嫩芽 / 锁定图标）、右下角贴边任务抽屉底托（左圆角右齐边）与绿勾角标 | **P0** | 同步移除原底部库存条切图；右上角完全留空适配微信/抖音小游戏胶囊 |
| **3\. 核心业务图标与头顶气泡集** | 6 类商品 2D 图标（蛋/毛/奶/糕/衣/酪）、8 种雇员头像、天赋技能图标、货币（金币/钻石）、13 处剩余地面交互圈图标、头顶状态气泡 | **P0** | 可基于第三方 `4039` 低面 3D 图标包统一风格渲染出图后打入图集 |
| **4\. 4 套二级弹窗专属主图** | 动物农场 LV.1–LV.3 扩建缩略预览图（3 动物 × 3 档）、旅游团巴士 IAA 弹窗主图 | **P1** | 用于扩建弹窗与双倍客流激励视频弹窗，提升点击转化率 |

## **六、已废弃项与后期预留说明**

* **已永久废弃（无需再制作）**：`A12` 动物场独立泥地板块（已由 `CozyRanch_DynamicGround.shader` 动态 SDF 替代）、`D05` 加工车间外壳（改为东侧露天广场）、`E08` 旧版方形踩点块（已全面替换为 `PF_InteractRing` 发光圆环，且员工/天赋 2 处地面圈已迁入底部常驻 UI）。  
* **Stage 2–5 后期换皮预留（P2，不阻塞首发）**：第 2 关（风车花田）、第 3 关（海滨果园）、第 4 关（雪山奶酪谷）、第 5 关（星辉蜜蜂庄园）全部 100% 复用 Stage 1 角色骨架、动作与交互系统，每关仅需额外制作 **1 张 `256×256` 主色板 \+ 4–6 件专属低模装饰件**（4 关合计 18–23 件），待 Stage 1 首发跑通核心留存与商业化数据后再启动。

【2026-12-20 Batch 1 完成同步】  
\- B08 通用茅草遮阳棚：✅ 已入库 \+ Self-AO 烘焙完成（256 Tris）  
\- B09 通用石质饮水槽：✅ 已入库（含鸡场 0.65×）+ Self-AO 烘焙完成（100 Tris）  
\- F02 T4–T5 黄金联合收割机：✅ 已入库 \+ Blender 物理拆件（HarvesterBody \+ HeaderReel\_Front \+ 4 轮 \+ Rule 7 挂点）+ Self-AO 烘焙（2,800 Tris）  
\- G01-Hat 8 顶职业帽：⏳ 5/8 已完成 Meshy Single-View 入库（Cashier 160 / Chicken 160 / Cow 160 / Mechanic 235 / Sheep 140 Tris，256px 纯 Albedo \+ AO \+ Rule 7 挂点）；余 3 顶待下批补齐  
\- A10 北部苹果树：✅ 已完成 Meshy Single-View 入库（272 Tris，512px 纯 Albedo \+ AO \+ Rule 7 挂点，GPU Instancing 1 DC）  
\- AO 精修：✅ 全量 26/26 件 Stage 1 Meshy 模型（存量 20 件 \+ Batch 1 新 6 件）已完成暖棕/冷灰 Self-AO 烘焙，原图均备份至 Tools/Blender/RawAlbedoBackup/

