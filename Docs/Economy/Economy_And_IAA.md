# 暖阳小牧场 · Stage 1 经济与广告

## 可修改的参数

| 内容 | 当前来源 | 核对重点 |
|---|---|---|
| 20 个建造区 | [建造表](../../Project/Assets/_Game/Resources/V10_3/v10_3_plots.csv) | 前置区、现金、投料、基础时间、预告标志 |
| 12 条加工配方 | [配方表](../../Project/Assets/_Game/Resources/V10_3/v10_3_recipes.csv) | 工坊键、输入、产量、秒数与售价 |
| 35 条资源 | [资源表](../../Project/Assets/_Game/Resources/V10_3/v10_3_resources.csv) | 工具、产出、再生、售价与货盘容量 |
| 起步产线与卖货 | [番茄循环](../../Project/Assets/_Game/Scripts/Ranch/V10/RanchV10System.TomatoLoop.cs) · [集市逻辑](../../Project/Assets/_Game/Scripts/Ranch/V10/RanchV10System.World.cs) | 首单、预留、换购、热销与 VIP |
| 清障和升级 | [地块](../../Project/Assets/_Game/Scripts/Ranch/V10/EditablePlotZone.cs) · [规则](../../Project/Assets/_Game/Scripts/Ranch/V10/RanchV10Rules.cs) | 分区清障等级、工具、交付与施工 |

## 核心平衡检查

1. 首位顾客买一捆干草。两格番茄产 12 果，榨 6 杯，首次镰刀升级预留 3 杯并需要 80G。核对两种上架操作。
2. 热销倍率 1.5，VIP 倍率 2，叠加为 3。核对缺货时的换购、等待时间和实际收款。
3. 审核左桥后的鱼与羊毛、右桥后的芝士和缆绳。检查上游投入是否会被出售或其它工坊消耗。地铁为预告，单独标记。
4. 建造表改动后运行 `python Tools/sync_stage1_plots.py --write`，再省略 `--write` 检查并同步 Word。该脚本不检查配方的可达性。

## 变现与历史数据

小游戏以自愿激励视频为变现方向，沿用 [IAdService](../../Project/Assets/_Game/Scripts/Ads/AdService.cs)。不加 Banner 或强制插屏。平台接入和发奖结果在[真机清单](../Tech/MiniGame_Tech_Checklist.md)记录。

`economy_v9.json` 和同版工作簿保留给历史模拟工具，`IAA_Placements_40.csv` 为历史候选点位。当前可用点位以实际调用和平台验证为准。
