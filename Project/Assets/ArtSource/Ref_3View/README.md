# Ref_3View — 正交三视图本地归档与自动切分管线

> 本目录仅作美术源参考（**严禁**被任何 Scene / `Resources` / Addressables 引用，避免打进小游戏包体）。

## 使用方法

1. 将 16:9 白底正交三视图（左 `Front`、中 `Side`、右 `Back`）按下方标准命名放入本目录。
2. 在本目录运行：

```bash
python slice_3view.py
```

3. 切分结果自动输出至 `Sliced/<AssetKey>/<AssetKey>_{Front,Side,Back}.png`（`1024×1024` 纯白 `#FFFFFF` 方图，四周保留 `8%` 安全边距，可直接上传 Meshy Multi-View）。

## 13 个核心资产标准命名清单

| 编号 | 资产键 (`AssetKey`) | 标准原图文件名 |
| :--- | :--- | :--- |
| 1 | `A03_Windmill` | `Ref_3View_A03_Windmill.png` |
| 2 | `C05_ChickenCoop` | `Ref_3View_C05_ChickenCoop.png` |
| 3 | `D05_WorkshopShell` | `Ref_3View_D05_WorkshopShell.png` |
| 4 | `D01_StoneOven` | `Ref_3View_D01_StoneOven.png` |
| 5 | `D02_WoodenLoom` | `Ref_3View_D02_WoodenLoom.png` |
| 6 | `D03_CheeseMaker` | `Ref_3View_D03_CheeseMaker.png` |
| 7 | `E02_TractorBarn` | `Ref_3View_E02_TractorBarn.png` |
| 8 | `E13_WholesaleGarage` | `Ref_3View_E13_WholesaleGarage.png` |
| 9 | `E01_RedBarnSilo` | `Ref_3View_E01_RedBarnSilo.png` |
| 10 | `F06_PickupTruck` | `Ref_3View_F06_PickupTruck.png` |
| 11 | `F03_WholesaleTruck` | `Ref_3View_F03_WholesaleTruck.png` |
| 12 | `E04_ShopShelf` | `Ref_3View_E04_ShopShelf.png` |
| 13 | `E05_CashierCounter` | `Ref_3View_E05_CashierCounter.png` |
