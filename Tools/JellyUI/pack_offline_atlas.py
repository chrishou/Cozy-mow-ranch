# -*- coding: utf-8 -*-
"""离线打包 1024 果冻 UI 贴图（双轨保底路径）：直接从源 PNG 打包 41 个 sprite。
Atlas 路径正常时不使用本贴图；仅当 UI_Atlas_Main 缺失/GetSprite 失败时由 JellyUITheme 回退。
"""
import json, os
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PROJ = os.path.join(ROOT, 'Project')
ART = os.path.join(PROJ, 'Assets/_Game/Art/UI/Style2_Jelly')
OUT = os.path.join(PROJ, 'Assets/StreamingAssets/Jelly')
SIZE, GAP = 1024, 2

def scale_border(b, k):
    return [max(1, round(v * k)) for v in b]

# (名称, 源相对路径, 目标宽或盒, 原始border)
COMPONENTS = [
    ('UI_Card_Main_9Slice',  'Components/UI_Card_Main_9Slice.png',  256, (64, 64, 64, 64)),
    ('UI_Row_Pill_9Slice',   'Components/UI_Row_Pill_9Slice.png',   256, (72, 48, 72, 48)),
    ('UI_Btn_Green_9Slice',  'Components/UI_Btn_Green_9Slice.png',  256, (56, 48, 56, 48)),
    ('UI_Btn_Orange_9Slice', 'Components/UI_Btn_Orange_9Slice.png', 256, (56, 48, 56, 48)),
    ('UI_Btn_Grey_9Slice',   'Components/UI_Btn_Grey_9Slice.png',   256, (56, 48, 56, 48)),
    ('UI_Btn_Blue_9Slice',   'Components/UI_Btn_Blue_9Slice.png',   256, (56, 48, 56, 48)),
    ('UI_Ribbon_Orange',     'Components/UI_Ribbon_Orange.png',     256, None),
    ('UI_Ribbon_Blue',       'Components/UI_Ribbon_Blue.png',       256, None),
    ('UI_Ribbon_Green',      'Components/UI_Ribbon_Green.png',      256, None),
    ('UI_Btn_Close_Red',     'Components/UI_Btn_Close_Red.png',     96,  None),  # 盒
]
WHITES = [  # 白色 9-Slice 回退切片，128 宽，border 从 256 原值等比换算
    ('UI_Row_Sub_9Slice',             'UI_Row_Sub_9Slice.png',             (48, 48, 48, 48)),
    ('UI_Ribbon_Header_White_9Slice', 'UI_Ribbon_Header_White_9Slice.png', (64, 40, 64, 40)),
    ('UI_Btn_Jelly_White_9Slice',     'UI_Btn_Jelly_White_9Slice.png',     (44, 44, 44, 44)),
    ('UI_Progress_Bar_9Slice',        'UI_Progress_Bar_9Slice.png',        (48, 40, 48, 40)),
]
ICON_BOX = 96

def load_scaled(rel, target_w=None, box=None):
    im = Image.open(os.path.join(ART, rel)).convert('RGBA')
    ow, oh = im.size
    if box:
        k = min(box / ow, box / oh)
        return im.resize((max(1, round(ow * k)), max(1, round(oh * k))), Image.LANCZOS)
    k = target_w / ow
    return im.resize((target_w, max(1, round(oh * k))), Image.LANCZOS), k

def main():
    items = []
    for name, rel, w, border in COMPONENTS:
        if name == 'UI_Btn_Close_Red':
            im = load_scaled(rel, box=w)
            items.append((name, im, [0, 0, 0, 0]))
        else:
            im, k = load_scaled(rel, target_w=w)
            items.append((name, im, scale_border(border, k) if border else [0, 0, 0, 0]))
    for name, rel, border in WHITES:
        im, k = load_scaled(rel, target_w=128)
        items.append((name, im, scale_border(border, k)))
    icons_dir = os.path.join(ART, 'Icons')
    for fn in sorted(os.listdir(icons_dir)):
        if fn.lower().endswith('.png'):
            im = load_scaled(os.path.join('Icons', fn), box=ICON_BOX)
            items.append((fn[:-4], im, [0, 0, 0, 0]))

    items.sort(key=lambda t: -t[1].height)
    out = Image.new('RGBA', (SIZE, SIZE), (0, 0, 0, 0))
    placed, x, y, shelf_h = [], GAP, GAP, 0
    for name, im, border in items:
        w, h = im.size
        if x + w + GAP > SIZE:
            x, y, shelf_h = GAP, y + shelf_h + GAP, 0
        if y + h + GAP > SIZE:
            raise RuntimeError('overflow at ' + name)
        out.paste(im, (x, y))
        placed.append(dict(name=name, x=x, y=SIZE - y - h, w=w, h=h, border=border))
        x += w + GAP
        shelf_h = max(shelf_h, h)

    out.save(os.path.join(OUT, 'T_UI_JellyAtlas_1024.png'))
    with open(os.path.join(OUT, 'jelly_atlas_manifest.json'), 'w', encoding='utf-8') as f:
        json.dump(dict(texture='T_UI_JellyAtlas_1024', size=SIZE, sprites=placed), f, indent=1)
    used = sum(p['w'] * p['h'] for p in placed)
    print('offline atlas: %d sprites, area %.1f%%' % (len(placed), 100.0 * used / (SIZE * SIZE)))

if __name__ == '__main__':
    main()
