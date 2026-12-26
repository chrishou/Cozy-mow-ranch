# Cozy Mow Ranch（暖阳割草牧场）文档中心

本目录用于集中管理项目策划、数值经济、美术规范与技术架构文档。所有设计与数值均以仓库根目录的 [`agent.md`](../agent.md) 及以下权威在线文档为单一事实来源（Source of Truth）：

- **V9.0 核心策划案（方案 C 定稿）**：[暖阳割草牧场 V9.0 (方案C) — 核心策划案、全量数值规范与 Antigravity 审核定稿 (Google Doc)](https://docs.google.com/document/d/1BVH-UhuHGcEKcRJvQVTFxl9lKVAA1EsudIui4v-TMfs/edit)
- **V9.0 全量数值配置与经济平衡总表 (SSOT)**：[暖阳割草牧场 V9.0 (方案C) — 全量数值配置与经济平衡总表 (Google Sheet)](https://docs.google.com/spreadsheets/d/1JtW3GI93SjoUt6vFerxf6l7y51548mEOjJFxIaRrcpk/edit)
- **5 关卡数值与 40 个 IAA 点位**：[暖阳割草牧场 — 5关卡数值平衡与7日经济模型 (Google Sheet)](https://docs.google.com/spreadsheets/d/1BmMsHJcVbcbA9UTbf8ecKKKPmTyXuHI376WI9eklT-o/edit?usp=drivesdk&ouid=101709926883441160615)
- **3D 资产清单与色板复用规划**：[暖阳小牧场 V9.0 — 3D 资产清单与色板复用规划 (Google Sheet)](https://docs.google.com/spreadsheets/d/1waOqVvsS4q0jWJAm9qhoT51uWAVVJ-fgET87eQ1Wqqk/edit?gid=0#gid=0)
- **技术架构与小游戏优化**：[暖阳割草牧场 — 团结引擎（Tuanjie）小游戏首发与出海技术架构文档 (Google Doc)](https://docs.google.com/document/d/19fvUfV-0fmqQYtfDVa1BniyhUp_7SCxgmXcrgEDJpqM/edit?usp=drivesdk&ouid=101709926883441160615)

## 文档索引

| 目录 / 文件 | 用途 |
| :--- | :--- |
| [`Design/暖阳割草牧场 V9.0 (方案C) — 核心策划案、全量数值规范与 Antigravity 审核定稿 (agent.md).md`](Design/暖阳割草牧场%20V9.0%20(方案C)%20—%20核心策划案、全量数值规范与%20Antigravity%20审核定稿%20(agent.md).md) | V9.0 (方案 C) 完整策划案、方案 D `36m×64m` 精准点位与全量 SSOT 数值规范 |
| [`Design/GDD_Overview.md`](Design/GDD_Overview.md) | 核心玩法循环、5 关卡规格、跨关继承与 V9.0 策划概览 |
| [`Design/暖阳割草牧场 — 团结引擎（Tuanjie）小游戏首发与出海技术架构文档.md`](Design/暖阳割草牧场%20—%20团结引擎（Tuanjie）小游戏首发与出海技术架构文档.md) | 团结引擎架构与小游戏 WebGL 2.0 优化完整技术文档 |
| [`Economy/Economy_And_IAA.md`](Economy/Economy_And_IAA.md) | V9.0 方案 C 经济基准、IAA 激励视频策略与发行阶段规划 |
| [`Economy/IAA_Placements_40.csv`](Economy/IAA_Placements_40.csv) | 40 个 IAA 激励视频点位（`RV-01`–`RV-40`）完整明细表 |
| [`Economy/economy_v9.json`](Economy/economy_v9.json) | V9.0 (方案 C) SSOT 单一数据源 JSON 配置 |
| [`Art/Art_Style_Guide.md`](Art/Art_Style_Guide.md) | Low-Poly + 二阶卡通美术规范、零侵入替换约束、纹理压缩与资产清单 |
| [`Art/Stage1_未制作美术资源缺口总清单.md`](Art/Stage1_未制作美术资源缺口总清单.md) | 2026-12-20 云端同步缺口总清单 + 本地实机资产逐项核对台账 |
| [`Art/UI设计规范文档_方案B定稿版.md`](Art/UI设计规范文档_方案B定稿版.md) | 2026-12-20 方案 B 微信小游戏定稿 UI 规范（含 6 张定稿图） |
| [`Art/Art_Assets_V9.csv`](Art/Art_Assets_V9.csv) | 52 项 V9.0 3D 资产清单、面数预算、制作状态与贴图勾边执行规范 |
| [`Art/Custom_Models_Spec.md`](Art/Custom_Models_Spec.md) | 自建与局部改造 3D 补件的尺寸、面数与枢轴规范 |
| [`Tech/MiniGame_Tech_Checklist.md`](Tech/MiniGame_Tech_Checklist.md) | 团结引擎 1.11.1 + URP Mobile + WebGL 2.0 小游戏性能红线与核查清单 |

## 仓库目录总览

- `Docs/`：策划、数值、美术、技术文档（本目录）
- `ArtSource/`：工程外原始美术与音频源文件（`.blend`、Figma/PSD、未压缩素材备份，不进入 Unity 包体）
- `Project/Assets/_Game/`：游戏核心资产、脚本、Shader、预制体与配置表
- `Project/Assets/ThirdParty/`：第三方低模资产包、DOTween、小游戏 SDK 等外部插件
