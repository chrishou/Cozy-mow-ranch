# **暖阳小牧场（Cozy Mow Ranch）— UI 设计规范文档**

**定稿风格**：方案二 · 清新糖果果冻风（Fresh Glossy Arcade-Idle Jelly UI）  
**适配目标**：9:16 竖屏移动端（微信/抖音小游戏纯 IAA 优先，兼顾海外 Android/iOS），运行引擎为团结引擎 1.11.1（UGUI \+ WebGL 2.0）。

# **1\. UI 视觉定位与设计原则**

* **高对比与高点击欲**：采用纯白/奶白圆润胶囊底托 \+ 糖果绿/暖橙/天蓝高光果冻按钮，在暖绿牧场背景上对比度极强，符合超休闲与模拟经营小游戏高转化视觉习惯。  
* **视野优先（\>82% 无遮挡）**：彻底移除旧开发版顶部连叠 3 条深色长条的布局；将"日结横幅"迁出至独立居中双倍弹窗，顶部常驻栏高度严控在屏幕 7% 以内。  
* **去纯文字化**：底部库存、顶部资源、围栏提示全面改用"大图标 \+ 紧凑数字"胶囊，手机小屏 0.3 秒即可扫读。

# **2\. 主界面（HUD）信息架构与小游戏定稿布局（2026-12-20 封版）**

为适配微信/抖音小游戏右上角系统胶囊并进一步提升 3D 牧场与南侧街道的视野透气度，主界面采用「右上留空 \+ 中上货币 \+ 底部满宽四格独立果冻横块（方案 B）+ 右下角贴边可折叠任务浮签」架构，并彻底移除原底部物品库存条及场景内员工/天赋地面交互圈。  
主界面 HUD 视觉定稿图（方案 B \+ 右下角任务浮签双态）

| UI 层级 | 核心模块 | 布局与交互策略 | 核心作用 |
| :---- | :---- | :---- | :---- |
| 顶部安全区布局 | 中上方居中货币胶囊（金币 \+ 钻石，带 \+ 号）；左上日期/时钟胶囊（Dxx HH:mm）及正下方成就/设置小圆钮；右上角完全留空 | 严格避让微信/抖音小游戏右上角系统胶囊位；整体轻量化单层排布，留足刘海屏安全区 | 核心货币一目了然，零遮挡小游戏系统菜单 |
| 底部满宽四格常驻栏（方案 B） | Btn\_Staff（暖杏橙·员工）、Btn\_Talent（薄荷绿·天赋）、Btn\_Reserved\_1 / Btn\_Reserved\_2（半透浅灰蓝·敬请期待） | 取消整体大白底框与原底部物品/库存信息栏；4 块等宽低矮横排果冻卡片（左图标+右文字，间距 6\~8px 透出下方街面）贴底占满 100% 宽度，高度控制在屏幕 6.5%\~7.5% | 替代原场景内员工/天赋地面交互圈，点击热区宽大且极致透气 |
| 右下角抽屉式任务浮签 | 仅展示「需要完成什么（图标 \+ 简短目标/进度）」与「得到什么奖励（+金币）」 | 紧贴右侧屏幕边缘、位于底部右侧横块正上方；默认收起态仅露极窄小耳朵（\< \+ 图标 \+ 进度或绿勾“可领取”）；玩家主动点击后从右向左平滑滑出展开单行轻透胶囊，领奖、点 \>、点空白处或无操作 5s 后自动缩回右侧 | 极致透气不挡商店与街道，同时满足随时查看与一键领奖 |
| 场景交互与摄像机配合 | 移除场景中员工与天赋 2 个地面 PF\_InteractRing；主摄像机向南边界（minZ）再放宽 4.0m\~5.5m | 玩家走到南侧商店与人行道叫卖时，整条石砖人行道与马路稳稳露在底部四格横块与任务浮签上方 | 消除界面与南街玩法的遮挡冲突 |
| 3D 场景轻量化浮标 | 围栏草量条、待收银气泡、街上叫卖脚下范围圈 \+ 首位结账绿色圆形 CD 条 | World-Space 轻量化浮标，不抢主画面，CD 结束自动隐藏 | 即时空间反馈，减少界面跳转 |

## 

**1\. 默认收起态（右上角留空 \+ 底部满宽四格横块 \+ 右下角贴边任务小耳朵）：**  
![][image1]  
**2\. 点击展开态（点击后从右向左平滑弹出单行透气任务胶囊，仅展示目标与奖励）：**  
![][image2]

# **3\. 核心二级弹窗设计规范（4 套定稿示例）**

所有二级弹窗统一使用"半透明深色遮罩（Alpha 0.45–0.55）+ 居中奶白圆角大卡片 \+ 顶部拱形光泽缎带 \+ 右上角红色圆叉关闭钮"的家族式结构。

## **3.1 日结双倍结算弹窗（IAA 核心变现入口）**

* **顶栏配色**：暖橙拱形缎带（DAY X \+ 日结标题）。  
* **信息分层**：收入（销售额 \+240）、支出（草料消耗 \-40）、高亮金色净利行（PROFIT \+200）。  
* **按钮层级**：主 CTA 为大号糖果绿果冻按钮（带视频图标 `x2 +400`），次按钮为弱化浅灰蓝普通领取（`CLAIM +200`），引导玩家优先点击激励视频翻倍。

![][image3]

## **3.2 天赋升级界面**

* **顶栏配色**：天蓝拱形缎带（勋章图标 \+ TALENTS）。  
* **卡片结构**：单列大卡垂直排布（割草移速、背包扩容、牧草生长、街边叫卖），每张卡包含左侧大图标、中部等级标签与绿色分段进度条、右侧果冻金币升级按钮（常规项用糖果绿，高阶/重点突破项用暖橙高亮）。

![][image4]

## **3.3 动物农场扩建升级弹窗（LV.1 → LV.2 → LV.3）**

* **顶栏配色**：草绿拱形缎带（对应动物头像 \+ `LV.2 -> LV.3`）。  
* **核心内容**：顶部预留圆角浅蓝缩略预览框，直观展示扩建后的牧场低模造型（含 LV.3 茅草遮阳棚与石质饮水槽）；中部用 3 条数值对比胶囊清晰标出动物上限、草料容量与产出增幅；底部居中宽幅糖果绿金币升级按钮。

![][image5]

## **3.4 旅游团双倍客流激励弹窗**

* **顶栏配色**：暖橙拱形缎带（TOUR BUS）。  
* **核心内容**：居中大号卡通旅游巴士视觉主图 \+ `x2 CUSTOMERS · 120s` 缎带标签，下方配双利益点胶囊（客流 ×2、收益 \+100%）；底部主 CTA 为大号糖果绿免费激励视频按钮（`FREE BOOST`），最下方仅留低调灰色文字链 `NO THANKS`。

![][image6]

# **4\. 色彩、九宫格切片与 UGUI 性能落地规范（Tuanjie 1.11.1 / WebGL 2.0）**

## **4.1 统一色彩 Token**

* **主容器底板**：奶白 `#FFFDF7`（描边浅蓝灰 `#D8E4EE`）  
* **内嵌子条底色**：浅米白 `#F6F1E6` / 浅天蓝 `#ECF5FC` / 高亮金条 `#FFE066`→`#F5B82E`  
* **拱形顶栏缎带（白底单切图，运行时 `Image.color` 染色复用）**：  
  * 暖橙（日结 / 活动激励）：`#FF9E2C`  
  * 天蓝（天赋 / 系统功能）：`#2FA4FF`  
  * 草绿（农场扩建 / 生态成长）：`#4CD048`  
* **果冻按钮 4 色标准**：  
  * 糖果绿（主操作 / 确认 / 激励视频）：`#3FD13F`（底部暗边 `#259625`）  
  * 暖橙（次主操作 / 领奖 / 强提醒）：`#FFA326`（底部暗边 `#D47208`）  
  * 浅灰蓝（普通领取 / 次要取消）：`#E2EBF2`（深蓝灰文字 `#3D5166`）  
  * 草莓红（关闭按钮 / 警告）：`#F24949`  
* **文字规范**：主标题/按钮白字配 2px 深色外描边（避免亮底看不清）；卡片内正文使用深棕 `#4A3525` 或深蓝灰 `#2C3E50`。

## **4.2 极简切图清单（单张 1024×1024 UI Atlas）**

全套主 HUD 与全部二级弹窗只需 5 张通用九宫格（9-Slice）基础切片 \+ 业务图标散图，统一打入 1 张 1024×1024 Sprite Atlas：

* UI\_Card\_Main\_9Slice（圆角奶白主卡 \+ 柔阴影）  
* UI\_Row\_Sub\_9Slice（浅色内嵌信息条 / 顶部胶囊底）  
* UI\_Ribbon\_Header\_White\_9Slice（白底光泽拱形缎带，通过染色通用于橙/蓝/绿三色顶栏）  
* UI\_Btn\_Jelly\_White\_9Slice（白底高光果冻按钮，通过染色通用于绿/橙/灰蓝按钮）  
* UI\_Progress\_Bar\_9Slice（圆角进度条底槽与填充条）

## **4.3 UGUI 动效与性能红线**

* 动静分离 Canvas：静态底板与高频刷新数字（时钟、金币、进度条、头顶 CD 条）拆分独立 Canvas，避免单数字变动触发整屏 Rebatch。  
* DrawCall 预算：主 HUD 常驻 ≤ 4 Batches，任意二级弹窗弹出时新增 ≤ 3 Batches（均共用单张 Atlas \+ 同一套 TMP 字体材质）。  
* 零每帧 GC：严禁在 Update() 中使用字符串拼接更新金币/容量文本，统一采用数值变化触发 \+ SetText("{0}/{1}", cur, max)（TextMeshPro 无 GC 接口）。  
* 微动效手感：弹窗开启采用 0.22s EaseOutBack（0.85 → 1.0）轻弹入场；果冻按钮按下缩放 0.92×、松手 0.12s 回弹。  
* 右下角任务抽屉动效：默认收起贴右侧边缘（可领取态带轻微呼吸缩放提示）；玩家点击后以 `0.22s`（`EaseOutBack` 轻回弹）从右向左平滑滑出，点击 `>`、点击场景空白处或展开后无操作 `5s` 以 `0.20s`（`EaseInOutCubic`）平滑缩回右侧；全程使用 `RectTransform.anchoredPosition` 插值，严格零每帧 GC。

## **2026-12-22 全局天赋系统弹窗（Global Talent UI）设计规范**

### **1\. 入口与层级规范**

* **入口**：绑定底部 Option B 通栏薄荷绿按钮 `Btn_Talent`（原场景地面交互圈已移除）。  
* **弹窗动效与层级**：点击弹出 `0.22s EaseOutBack` 糖果圆角弹窗，全屏半透遮罩压暗背景；**弹窗 Canvas Sorting Order 必须高于右下角任务抽屉**，防止任务标签压边或误触。  
* **事件驱动红点（零每帧 GC）**：仅在蓝钻变动或通关解锁新上限时计算「当前蓝钻 ≥ 任意未达本关上限的天赋费用」，满足则点亮底部 `Btn_Talent` 右上角小红点。

### **2\. UI 示意图**

![][image7]

### **3\. 面板模块拆解**

1. **顶部标题栏**：薄荷绿糖果渐变横幅 \+ 嫩芽图标 \+ 「全局天赋」标题 \+ 右侧珊瑚红圆形关闭按钮。  
2. **关卡上限状态条**：固定在标题下方，左侧显示「当前：第 X 关 · 上限 Lv.2X」，右侧琥珀色胶囊提示「通关第 X+1 关解锁 Lv.2(X+1)」。  
3. **3 组纵向滚动卡片（复用 1024×1024 单图集 9-Slice 底板，HUD ≤ 4 Batches）**：按「效率与移动」「牧场与产线」「商业与经济」分组，展示 3 种清晰状态：  
   * **可升级态**：亮薄荷绿糖果按钮 \+ 蓝钻图标与价格，副标题展示 `当前数值 → 下级数值` 对比。  
   * **已达本关上限态**：进度条满格，按钮变为柔和灰绿锁定态并显示锁图标 \+ 「第 X 关解锁」。  
   * **高阶关卡未解锁态**：卡片整体柔和半透灰化，图标叠锁，右侧显示「第 X 关解锁」预告胶囊。  
4. **底部吸底补钻条**：不随卡片列表滚动，左侧「钻石不足？」，右侧亮橙色激励视频按钮「免费领 25 钻」（与顶部蓝钻 `+` 共用冷却）。

## **2026-12-22 1080×2400 全量 UI 红线标注、资源命名与切图执行规范（最终执行母本）**

### **1\. 全局画布与字体色彩基线（1080×2400 标准）**

* **Unity CanvasScaler 锁定**：Reference Resolution \= `1080 × 2400`，Screen Match Mode \= `Match Width Or Height`，Match \= `1.0`（或以宽 1080 基准配合 SafeArea 顶部/底部锚点自适应）。  
* **微信/抖音小游戏系统安全区**：右上角 `270 × 120px`（`x: 790–1060, y: 20–140`）100% 留空给系统胶囊，严禁放置任何 UI。  
* **全局标准字体（TextMeshPro SDF）**：  
  * 中文主字体：`SourceHanSansCN-Bold`（标题/按钮/标签）、`SourceHanSansCN-Heavy`（弹窗大标题）、`SourceHanSansCN-Medium / Regular`（任务目标与卡片说明）。  
  * 数字专用字体：`DIN-Bold`（货币金额、倒计时、蓝钻价格、进度数字），确保等宽跳动不抖动。  
* **单图集与性能红线**：全部切图打包进 **1 张 1024×1024 SpriteAtlas**（ASTC 6×6），全主界面 HUD 严格控制在 `≤ 4 Batches`。

### **2\. 三大核心界面 1080×2400 标注图**

#### **2.1 主界面 HUD（Option B · 右下角任务折叠态）**

![UI_Redline_01_MainHUD_Collapsed_1080x2400.png](UI_Redlines/UI_Redline_01_MainHUD_Collapsed_1080x2400.png)

#### **2.2 主界面 HUD（Option B · 任务展开态）**

![UI_Redline_02_MainHUD_Expanded_1080x2400.png](UI_Redlines/UI_Redline_02_MainHUD_Expanded_1080x2400.png)

#### **2.3 全局天赋弹窗（Global Talent Popup）**

![UI_Redline_03_GlobalTalent_Popup_1080x2400.png](UI_Redlines/UI_Redline_03_GlobalTalent_Popup_1080x2400.png)

### **3\. 全量 UI 控件字号、字体、颜色与贴图资源映射表（1080×2400）**

| 界面模块 | 贴图资源名（Atlas 内） | 尺寸与 9-Slice (L,R,T,B) | 字体与字号 | 颜色 Hex / 描边 |
| :---- | :---- | :---- | :---- | :---- |
| 顶部日期胶囊 | `UI_HUD_Pill_Cream + UI_Icon_Sun` | 213×80px / (24,24,20,20) | SourceHanSansCN-Bold 28px | `#2C3A2B` |
| 顶部奖杯/设置键 | `UI_Btn_Sq_Orange / UI_Btn_Sq_Blue + UI_Icon_Trophy / UI_Icon_Settings` | 76×76px / 间距 16px | 无文字 | 橙 `#FF9F5A` / 蓝 `#7BB8F5` |
| 顶部居中货币条 | `UI_HUD_CurrencyBar + UI_Icon_Coin / UI_Icon_Diamond / UI_Btn_Plus_Green` | 410×80px / (32,32,20,20) | DIN-Bold 32px | `#2B2B2B` |
| 底部通栏·员工 | `UI_Tab_Orange + UI_Icon_Hat` | 246×130px / (24,24,24,24) | SourceHanSansCN-Bold 34px | 底 `#FF9F5A` / 字 `#5C2E14` |
| 底部通栏·天赋 | `UI_Tab_Mint + UI_Icon_Sprout` | 246×130px / (24,24,24,24) | SourceHanSansCN-Bold 34px | 底 `#6EE09B` / 字 `#1E4D33` |
| 底部通栏·预留×2 | `UI_Tab_Locked + UI_Icon_Lock` | 246×130px / (24,24,24,24) | SourceHanSansCN-Bold 30px | 底 `#C9D9EC` / 字 `#5B6B82` |
| 右下任务折叠签 | `UI_Quest_Tab_Collapsed + UI_Icon_ArrowL / UI_Icon_MedalCheck` | 242×97px / (36,0,24,24) | SourceHanSansCN-Bold 30px | `#2C3A2B` |
| 右下任务展开条 | `UI_Quest_Drawer_Expanded + UI_Btn_Reward_Orange + UI_Icon_ArrowR` | 542×97px / (36,0,24,24) | 目标 Medium 28px / 奖励 DIN-Bold 30px | 目标 `#333A42` / 奖励 `#FFFFFF` |
| 天赋弹窗顶栏 | `UI_Popup_Header_Mint + UI_Btn_Close_Red (84×84)` | 635×108px / (48,48,24,24) | SourceHanSansCN-Heavy 48px | 字 `#FFFDF5` 描边 `#2C6E49` 4px |
| 关卡上限状态条 | `UI_Banner_MintSoft + UI_Pill_Amber` | 784×80px / (24,24,16,16) | 左 Bold 30px / 右 Bold 26px | 左 `#254738` / 右底 `#FCD164` 字 `#5C3A0E` |
| 天赋卡片底板 | `UI_Card_White / UI_Card_Locked (Alpha 70%)` | 784×138px / (28,28,28,28) | 标题 Bold 34px / 说明 Regular 26px | 标题 `#222B35` / 说明 `#4A5568` / 增量 `#1E9E63` |
| 天赋升级/满限键 | `UI_Btn_Upgrade_Mint / UI_Btn_Locked` | 188×72px / (24,24,20,20) | 价格 DIN-Bold 34px / 锁态 Bold 26px | 价格 `#FFFFFF` / 锁底 `#D8E3DF` 字 `#5C7068` |
| 天赋进度条 | `UI_Bar_Bg + UI_Bar_Fill_Mint` | 360×18px / (9,9,4,4) | 无文字 | 底 `#E2E8F0` / 填 `#52D68A` |
| 吸底补钻条 | `UI_Footer_SkyBlue + UI_Btn_Ad_Orange (250×72) + UI_Icon_VideoAd` | 784×100px / (24,24,20,20) | 提示 Bold 30px / 按钮 Bold 30px | 底 `#E1F1FD` 提示 `#254B6E` / 按钮 `#FFFFFF` 描边 `#B85200` |

### **4\. 切图参考图集与洁净透明底切图提示词（给美术/反重力执行）**

![UI_Slices_Reference_Sheet.png](UI_Redlines/UI_Slices_Reference_Sheet.png)  
**为何不直接拿示意图硬抠做正式贴图**：示意图自带 3D 场景背景与文字烘培，上面参考图集仅用于 Unity 布局与比例校准。正式入库的透明底 PNG 切图请严格按以下两套规则批量产出并合入 1 张 1024×1024 SpriteAtlas：

5. **纯底板 9-Slice 控件（14 个，程序/矢量或纯白底无字生成后抠透明底）**：  
   * 切图提示词（供 AI 绘图或矢量脚本批量生成空白无字底板）：`Clean 2D mobile game UI kit sprite sheet on pure solid white background (#FFFFFF), cute cozy glossy candy-jelly style matching Cozy Mow Ranch, zero text, zero icons, neatly separated with generous margins: (1) cream-white rounded pill bar, (2) warm orange glossy rounded rectangle tab, (3) fresh mint-green glossy rounded rectangle tab, (4) soft pale blue-gray translucent locked tab, (5) mint-green glossy popup header ribbon, (6) coral-red circular close button with white X, (7) warm cream-white rounded popup card with soft tan border, (8) bright mint-green glossy pill upgrade button, (9) warm orange glossy pill reward/ad button, (10) soft muted gray-green locked button, (11) left-rounded right-flat frosted white tab for right-edge quest drawer. Crisp vector-like edges, soft subtle top highlight and bottom rim shadow, ready for alpha background removal and Unity 9-slice.`  
6. **独立功能与天赋图标（18 个，统一 128×128px 透明底 PNG）**：  
   * 清单：`UI_Icon_Sun`、`UI_Icon_Coin`、`UI_Icon_Diamond`、`UI_Btn_Plus_Green`、`UI_Icon_Trophy`、`UI_Icon_Settings`、`UI_Icon_Hat`、`UI_Icon_Sprout`、`UI_Icon_Lock`、`UI_Icon_MedalCheck`、`UI_Icon_Egg`、`UI_Icon_VideoAd` \+ 9 个天赋图标（`UI_Talent_Boot` 疾风脚步、`UI_Talent_Blade` 锋利刀锋、`UI_Talent_Bag` 无底行囊、`UI_Talent_MilkHay` 丰饶牧草、`UI_Talent_Team` 金牌团队、`UI_Talent_Dew` 夜露祝福、`UI_Talent_Sign` 金字招牌、`UI_Talent_Fund` 启动资金、`UI_Talent_VIP` 贵宾络绎）。  
   * 切图提示词（供 AI 批量出透明/白底图标集后按网格裁切去底）：`Clean 2D mobile game UI icon sheet arranged in a strict uniform grid on pure solid white background (#FFFFFF), cute cozy stylized 2.5D candy-glossy farm game icons with subtle warm brown outline (#4A301D), zero text, zero overlapping shadows, generous padding between icons: [填入本批图标名称]. Centered in square cells, crisp edges ready for automated 128x128 transparent PNG slicing.`  
7. **自动去底与图集打包脚本规范**：  
   * 使用 Python（Pillow / rembg 或色度抠图）批量去除纯白背景、裁剪至最小包围盒并留 4px 安全边距（防双线性过滤溢色），输出至 `Assets/Art/UI/Sprites/`，在 Unity 中统一配置 `Sprite Mode = Single`、按上表填好 `9-Slice Border (L,R,T,B)`，并打包至单一 `Assets/Art/UI/Atlas_MainUI.spriteatlas`（Max Size 1024，ASTC 6×6）。

### **5\. 精细到 Icon 级透明底切图成品（24 枚 128×128 RGBA PNG 已产出）**

![UI_Icons_24pcs_Sliced_Catalog.png](UI_Redlines/UI_Icons_24pcs_Sliced_Catalog.png)  
说明：以下 24 枚独立 Icon 已全部完成纯白底生成、边缘泛洪抠透明底（保留牛奶/鸡蛋/翅膀等内部白色，自动镂空齿轮/挂锁/奖杯/背包内孔）并统一输出为 `128×128 RGBA PNG`（含 6px 防溢边安全距），可直接解压至 `Assets/Art/UI/Sprites/Icons/` 并打入 `Atlas_MainUI.spriteatlas`：

* **主界面 HUD 与通用图标（12 枚）**：`UI_Icon_Sun`、`UI_Icon_Moon`、`UI_Icon_Coin`、`UI_Icon_Diamond`、`UI_Btn_Plus_Green`、`UI_Icon_Trophy`、`UI_Icon_Settings`、`UI_Icon_Hat`、`UI_Icon_Sprout`、`UI_Icon_Lock`、`UI_Icon_MedalCheck`、`UI_Icon_VideoAd`。  
* **全局天赋与核心产物图标（12 枚）**：`UI_Talent_Boot`（疾风脚步）、`UI_Talent_Blade`（锋利刀锋）、`UI_Talent_Bag`（无底行囊）、`UI_Talent_MilkHay`（丰饶牧草）、`UI_Talent_Team`（金牌团队）、`UI_Talent_Dew`（夜露祝福）、`UI_Talent_Sign`（金字招牌）、`UI_Talent_Fund`（启动资金）、`UI_Talent_VIP`（贵宾络绎）、`UI_Icon_Egg`（鸡蛋）、`UI_Icon_Milk`（牛奶）、`UI_Icon_Grass`（绿草捆）。
