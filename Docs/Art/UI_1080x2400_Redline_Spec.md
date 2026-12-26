# 暖阳小牧场 — 2026-12-22 1080×2400 全量 UI 红线标注、资源命名与切图执行规范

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
