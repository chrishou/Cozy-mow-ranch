Cozy Mow Ranch (暖阳小牧场) — 方案二（清新糖果果冻风）UI 透明底切图包
====================================================================
解压后请将 Components/ 与 Icons/ 整体放入团结引擎：
  Assets/_Game/Art/UI/Style2_Jelly/

一、Unity Sprite Import 设置建议
- Texture Type: Sprite (2D and UI)
- Alpha Is Transparency: Checked
- Max Size: Components 512 / Icons 256
- 全部打入同一张 Sprite Atlas: UI_Atlas_Main (1024x1024)

二、9-Slice 九宫格 Border 推荐值 (L, B, R, T)
- Components/UI_Card_Main_9Slice.png   -> Border (64, 64, 64, 64)
- Components/UI_Row_Pill_9Slice.png    -> Border (72, 48, 72, 48)
- Components/UI_Btn_Green_9Slice.png   -> Border (56, 48, 56, 48)
- Components/UI_Btn_Orange_9Slice.png  -> Border (56, 48, 56, 48)
- Components/UI_Btn_Grey_9Slice.png    -> Border (56, 48, 56, 48)
- Components/UI_Ribbon_Orange.png      -> 保持 Simple (Preserve Aspect) 或仅横向九宫格
- Components/UI_Ribbon_Blue.png        -> 保持 Simple (Preserve Aspect)
- Components/UI_Ribbon_Green.png       -> 保持 Simple (Preserve Aspect)
- Components/UI_Btn_Close_Red.png      -> Simple (Preserve Aspect), 76x76

三、包含的 16 枚透明底图标 (Icons/, 256x256 居中对齐)
- 资源/时间: Icon_Coin, Icon_Gem, Icon_Star, Icon_Sun, Icon_Moon
- 仓储/建筑: Icon_Hay, Icon_Backpack, Icon_Barn
- 畜牧/产品: Icon_Egg, Icon_Milk, Icon_Cow, Icon_Sheep, Icon_Chicken
- 载具/交互: Icon_Mower, Icon_Megaphone, Icon_TourBus
