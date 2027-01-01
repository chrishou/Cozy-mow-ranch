# 暖阳小牧场 · Stage 1 文档目录

**当前试玩版 V110**　120 m × 120 m · 竖屏 · 抖音、微信、小红书小游戏

| 想查什么 | 入口 | 如何使用 |
|---|---|---|
| 新玩家怎么开始 | [一页速览](Design/GDD_Overview.md) · [动线图](Design/Stage1_V106_Map.svg) | 动线图沿用 V10.6 编号，河道为示意 |
| 规则、数值与验收 | [GDD 正文](Design/暖阳小牧场%20Stage1%20—%20核心游戏设计文档%20%28GDD%29.md) · [Word 阅读版](Design/暖阳小牧场%20Stage1%20—%20核心游戏设计文档%20%28GDD%29.docx) | 先修改 Markdown，再同步 Word 中的文字、费用表和图片 |
| 当前做到哪一步 | [PROGRESS.md](../PROGRESS.md) · [开发规范](../agent.md) | 查看实测证据、未验证内容与工程入口 |
| 角色、场景、界面、特效 | [美术资源总表](Art/美术资源总表_V110.xlsx) · [CSV 数据源](Art/Art_Assets_V10.csv) | 116 条，按类别和状态筛选。同组共用网格的物件按组登记 |
| 还要补什么 | [美术待办](Art/Stage1_未制作美术资源缺口总清单.md) · [美术风格](Art/Art_Style_Guide.md) | 制作前核对运行时生成内容和场景绑定 |
| 界面布局 | [方案 B](Art/UI设计规范文档_方案B定稿版.md) · [1080×2400 标注](Art/UI_1080x2400_Redline_Spec.md) | 以当前安全区、订单气泡和主界面实现为准 |
| 费用与小游戏测试 | [经济与广告](Economy/Economy_And_IAA.md) · [平台检查表](Tech/MiniGame_Tech_Checklist.md) | 区分项目预算、配置和实际测量 |

## 运行时资料

[20 个建造区](../Project/Assets/_Game/Resources/V10_3/v10_3_plots.csv) · [12 条工坊配方](../Project/Assets/_Game/Resources/V10_3/v10_3_recipes.csv) · [35 条资源配置](../Project/Assets/_Game/Resources/V10_3/v10_3_resources.csv)

[动作演示](../verification/V107/index.html) · [河道与池塘](../verification/V108/index.html) · [顾客和雇员](../verification/V110/index.html) · [PlayMode 结果](../verification/V110/results.xml)

视觉资料页依赖仓库内对应的 `verification/` 目录。Word 内嵌了人物和水岸图，可以单独阅读。

## 历史资料的使用范围

[历史索引](Archive/README.md)说明归档和保留原因。旧版原型、早期经济模拟、制作台账和未采用的讨论稿不再用于当前开发排期。工程中的 `V10`、`V10_3` 和测试类名沿用原路径。
