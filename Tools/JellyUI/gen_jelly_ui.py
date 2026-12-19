# -*- coding: utf-8 -*-
"""
Cozy Mow Ranch — 方案二「清新糖果果冻风」UI 基础切片 + 图集生成器
生成物:
  1) Project/Assets/_Game/Art/UI/Style2_Jelly/          5 张通用九宫格基础切片(单图,供参考/审阅)
  2) Project/Assets/_Game/Resources/Jelly/T_UI_JellyAtlas_1024.png   1024x1024 打包图集(运行时唯一 UI 纹理)
  3) Project/Assets/_Game/Resources/Jelly/jelly_atlas_manifest.json  图集内各 Sprite 矩形与九宫格边框清单
运行: python Tools/JellyUI/gen_jelly_ui.py   (幂等,可重复执行)
"""
import json
import math
import os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SLICE_DIR = os.path.join(ROOT, "Project", "Assets", "_Game", "Art", "UI", "Style2_Jelly")
RES_DIR = os.path.join(ROOT, "Project", "Assets", "_Game", "Resources", "Jelly")
ATLAS_SIZE = 1024
SS = 4  # 4x supersample

for d in (SLICE_DIR, RES_DIR):
    os.makedirs(d, exist_ok=True)


def hex2rgba(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


# ---------------------------------------------------------------- slices
def canvas(w, h):
    """4x supersampled transparent canvas + matching draw"""
    return Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))


def down(img, w, h):
    return img.resize((w, h), Image.LANCZOS)


def rounded_shadow(size, radius, blur, alpha, dy=0):
    """soft rounded-rect shadow layer (supersampled coords already applied by caller)"""
    layer = Image.new("RGBA", size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    d.rounded_rectangle([blur, blur + dy, size[0] - blur, size[1] - blur + dy],
                        radius=radius, fill=(38, 52, 70, alpha))
    return layer.filter(ImageFilter.GaussianBlur(blur))


def make_card(w=256, h=256, radius=56):
    img = canvas(w, h)
    blur, alpha = 7 * SS, 64
    img.alpha_composite(rounded_shadow(img.size, radius * SS, blur, alpha, dy=3 * SS))
    d = ImageDraw.Draw(img)
    m = 10 * SS  # margin so shadow never bleeds out of the sprite cell
    d.rounded_rectangle([m, m, w * SS - m, h * SS - m], radius=radius * SS,
                        fill=hex2rgba("#FFFDF7"), outline=hex2rgba("#D8E4EE"), width=2 * SS)
    return down(img, w, h)


def make_row(w=256, h=256, radius=40):
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    m = 6 * SS
    d.rounded_rectangle([m, m, w * SS - m, h * SS - m], radius=radius * SS,
                        fill=hex2rgba("#FBF7EE"), outline=hex2rgba("#E7DEC9"), width=2 * SS)
    # subtle top gloss band
    gloss = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.rounded_rectangle([m + 2 * SS, m + 2 * SS, w * SS - m - 2 * SS, h * SS // 2],
                         radius=radius * SS, fill=(255, 255, 255, 90))
    gloss = gloss.filter(ImageFilter.GaussianBlur(4 * SS))
    img.alpha_composite(gloss)
    return down(img, w, h)


def make_ribbon(w=256, h=256, radius=36):
    """white glossy arched ribbon with little corner tails (tinted at runtime)"""
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    arch = 46 * SS  # arch lift at center
    x0, x1 = 4 * SS, w * SS - 4 * SS
    y_bot = h * SS - 26 * SS
    pts = []
    steps = 40
    for i in range(steps + 1):
        t = i / steps
        x = x0 + (x1 - x0) * t
        y = y_bot - arch * math.sin(math.pi * t) ** 1.6 - (radius * SS) * 0.55
        pts.append((x, y))
    # side tails going down
    poly = pts + [(x1, h * SS - 8 * SS), (x1 - 26 * SS, y_bot - 6 * SS),
                  (x0 + 26 * SS, y_bot - 6 * SS), (x0, h * SS - 8 * SS)]
    d.polygon(poly, fill=hex2rgba("#FFFFFF"), outline=hex2rgba("#D8E4EE"))
    d.line(pts, fill=hex2rgba("#D8E4EE"), width=2 * SS)
    # gloss highlight along the arch
    gloss = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gpts = [(x, y + 16 * SS) for (x, y) in pts]
    gd.polygon(gpts + [gpts[-1][0], y_bot - 18 * SS, gpts[0][0], y_bot - 18 * SS],
               fill=(255, 255, 255, 120))
    gloss = gloss.filter(ImageFilter.GaussianBlur(5 * SS))
    img.alpha_composite(gloss)
    return down(img, w, h)


def make_btn(w=256, h=256, radius=40):
    """white jelly button; gray bottom band becomes dark edge after Image.color tint"""
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    m = 6 * SS
    band_h = int(h * SS * 0.24)
    d.rounded_rectangle([m, m, w * SS - m, h * SS - m], radius=radius * SS,
                        fill=hex2rgba("#FFFFFF"), outline=hex2rgba("#C4CBD4"), width=2 * SS)
    # bottom dark-edge band (light gray so tint yields colored dark edge)
    d.rounded_rectangle([m, h * SS - m - band_h, w * SS - m, h * SS - m],
                        radius=radius * SS, fill=hex2rgba("#9AA1AB"))
    d.rectangle([m, h * SS - m - band_h, w * SS - m, h * SS - m - band_h // 2],
                fill=hex2rgba("#9AA1AB"))
    d.rounded_rectangle([m, m, w * SS - m, h * SS - m], radius=radius * SS,
                        outline=hex2rgba("#C4CBD4"), width=2 * SS)
    # gloss highlight
    gloss = Image.new("RGBA", img.size, (0, 0, 0, 0))
    gd = ImageDraw.Draw(gloss)
    gd.ellipse([m + 14 * SS, m + 6 * SS, w * SS - m - 14 * SS, m + h * SS * 0.42],
               fill=(255, 255, 255, 150))
    gloss = gloss.filter(ImageFilter.GaussianBlur(8 * SS))
    img.alpha_composite(gloss)
    return down(img, w, h)


def make_progress(w=256, h=128, radius=44):
    img = canvas(w, h)
    d = ImageDraw.Draw(img)
    m = 6 * SS
    d.rounded_rectangle([m, m, w * SS - m, h * SS - m], radius=radius * SS,
                        fill=hex2rgba("#EDF1F5"), outline=hex2rgba("#D4DCE4"), width=2 * SS)
    d.rounded_rectangle([m + 4 * SS, m + 4 * SS, w * SS - m - 4 * SS, h * SS - m - 4 * SS],
                        radius=(radius - 4) * SS, fill=(0, 0, 0, 26))
    return down(img, w, h)


SLICES = {
    "UI_Card_Main_9Slice": (make_card(), [64, 64, 64, 64]),
    "UI_Row_Sub_9Slice": (make_row(), [48, 48, 48, 48]),
    "UI_Ribbon_Header_White_9Slice": (make_ribbon(), [64, 40, 64, 40]),
    "UI_Btn_Jelly_White_9Slice": (make_btn(), [44, 44, 44, 44]),
    "UI_Progress_Bar_9Slice": (make_progress(), [48, 40, 48, 40]),
}

for name, (img, _) in SLICES.items():
    img.save(os.path.join(SLICE_DIR, name + ".png"))

# ---------------------------------------------------------------- icons (white, tinted at runtime)
IC = 96  # icon size


def ic_canvas():
    return Image.new("RGBA", (IC * SS, IC * SS), (0, 0, 0, 0))


def S(v):
    return v * SS


WHITE = (255, 255, 255, 255)
SOFT = (255, 255, 255, 235)


def star_points(cx, cy, r_out, r_in, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        r = r_out if i % 2 == 0 else r_in
        a = math.radians(rot + i * 180.0 / n)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def icon_star():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon(star_points(S(48), S(50), S(34), S(14)), fill=WHITE)
    return img


def icon_sun():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy, r = S(48), S(48), S(20)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    for i in range(8):
        a = math.radians(i * 45)
        x0 = cx + math.cos(a) * S(28); y0 = cy + math.sin(a) * S(28)
        x1 = cx + math.cos(a) * S(40); y1 = cy + math.sin(a) * S(40)
        d.line([x0, y0, x1, y1], fill=WHITE, width=S(7))
    return img


def icon_moon():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy, r = S(50), S(46), S(32)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.ellipse([cx - r + S(18), cy - r - S(8), cx + r + S(18), cy + r - S(8)], fill=(0, 0, 0, 0))
    # punch crescent with destination-out
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([cx - r + S(16), cy - r - S(10), cx + r + S(16), cy + r - S(10)], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    return img


def icon_clock():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy, r = S(48), S(50), S(34)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.ellipse([cx - S(24), cy - S(24), cx + S(24), cy + S(24)], fill=(0, 0, 0, 0))
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=WHITE, width=S(8))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([cx - S(23), cy - S(23), cx + S(23), cy + S(23)], fill=255)
    a = img.getchannel("A")
    img.putalpha(Image.composite(Image.new("L", img.size, 0), a, mask))
    d = ImageDraw.Draw(img)
    d.line([cx, cy, cx, cy - S(18)], fill=WHITE, width=S(7))
    d.line([cx, cy, cx + S(14), cy + S(8)], fill=WHITE, width=S(7))
    return img


def icon_coin():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy, r = S(48), S(48), S(36)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.rounded_rectangle([cx - S(14), cy - S(14), cx + S(14), cy + S(14)], radius=S(6),
                        fill=(0, 0, 0, 0), outline=(0, 0, 0, 0))
    # inner ring: punch then re-outline
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([cx - S(26), cy - S(26), cx + S(26), cy + S(26)], fill=255)
    a = img.getchannel("A")
    img.putalpha(Image.composite(Image.new("L", img.size, 0), a, mask))
    d = ImageDraw.Draw(img)
    d.ellipse([cx - S(26), cy - S(26), cx + S(26), cy + S(26)], outline=WHITE, width=S(8))
    return img


def icon_gem():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy = S(48), S(52)
    pts = [(cx - S(34), cy - S(10)), (cx - S(16), cy - S(32)), (cx + S(16), cy - S(32)),
           (cx + S(34), cy - S(10)), (cx, cy + S(34))]
    d.polygon(pts, fill=WHITE)
    d.line([cx - S(34), cy - S(10), cx + S(34), cy - S(10)], fill=(0, 0, 0, 0), width=S(4))
    return img


def icon_medal():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy, r = S(48), S(58), S(24)
    d.polygon([(cx - S(20), S(6)), (cx - S(4), S(34)), (cx - S(26), S(44))], fill=WHITE)
    d.polygon([(cx + S(20), S(6)), (cx + S(4), S(34)), (cx + S(26), S(44))], fill=WHITE)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=WHITE)
    d.polygon(star_points(cx, cy, S(13), S(6)), fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.polygon(star_points(cx, cy, S(12), S(5)), fill=255)
    a = img.getchannel("A")
    img.putalpha(Image.composite(Image.new("L", img.size, 0), a, mask))
    d = ImageDraw.Draw(img)
    d.polygon(star_points(cx, cy, S(13), S(6)), fill=(0, 0, 0, 0))
    return img


def icon_gear():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    cx, cy = S(48), S(48)
    for i in range(8):
        a = math.radians(i * 45)
        x0 = cx + math.cos(a) * S(26); y0 = cy + math.sin(a) * S(26)
        x1 = cx + math.cos(a) * S(40); y1 = cy + math.sin(a) * S(40)
        d.line([x0, y0, x1, y1], fill=WHITE, width=S(12))
    d.ellipse([cx - S(30), cy - S(30), cx + S(30), cy + S(30)], fill=WHITE)
    d.ellipse([cx - S(12), cy - S(12), cx + S(12), cy + S(12)], fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([cx - S(11), cy - S(11), cx + S(11), cy + S(11)], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    d = ImageDraw.Draw(img)
    d.ellipse([cx - S(12), cy - S(12), cx + S(12), cy + S(12)], fill=(0, 0, 0, 0))
    return img


def icon_grass():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    base = S(70)
    for (top_x, bend) in [(-22, -10), (0, 0), (22, 10)]:
        pts = [(S(48) + top_x - S(8), base), (S(48) + top_x + bend, S(18)),
               (S(48) + top_x + S(8), base)]
        d.polygon(pts, fill=WHITE)
    return img


def icon_bag():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(20), S(28), S(76), S(84)], radius=S(14), fill=WHITE)
    d.pieslice([S(30), S(8), S(66), S(44)], 180, 360, fill=WHITE)
    d.rounded_rectangle([S(34), S(48), S(62), S(66)], radius=S(6), fill=(0, 0, 0, 0))
    d.rounded_rectangle([S(34), S(48), S(62), S(66)], radius=S(6), outline=(0, 0, 0, 0), width=S(2))
    return img


def icon_barn():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rectangle([S(18), S(44), S(78), S(84)], fill=WHITE)
    d.polygon([(S(14), S(46)), (S(48), S(14)), (S(82), S(46))], fill=WHITE)
    d.rounded_rectangle([S(40), S(56), S(56), S(84)], radius=S(3), fill=(0, 0, 0, 0))
    d.rounded_rectangle([S(40), S(56), S(56), S(84)], radius=S(3), outline=(0, 0, 0, 0), width=S(2))
    return img


def icon_egg():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.ellipse([S(28), S(16), S(68), S(82)], fill=WHITE)
    d.ellipse([S(38), S(26), S(52), S(42)], fill=(255, 255, 255, 180))
    return img


def icon_wool():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    for (x, y, r) in [(36, 52, 18), (54, 40, 20), (64, 58, 16), (44, 64, 16)]:
        d.ellipse([S(x - r), S(y - r), S(x + r), S(y + r)], fill=WHITE)
    return img


def icon_milk():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rectangle([S(40), S(10), S(56), S(24)], fill=WHITE)
    d.polygon([(S(36), S(24)), (S(60), S(24)), (S(66), S(44)), (S(66), S(84)),
               (S(30), S(84)), (S(30), S(44))], fill=WHITE)
    return img


def icon_cake():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(22), S(46), S(74), S(82)], radius=S(8), fill=WHITE)
    d.pieslice([S(26), S(22), S(70), S(62)], 180, 360, fill=WHITE)
    d.ellipse([S(42), S(14), S(54), S(26)], fill=WHITE)
    return img


def icon_sweater():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(34), S(20)), (S(62), S(20)), (S(78), S(34)), (S(68), S(48)),
               (S(62), S(40)), (S(62), S(84)), (S(34), S(84)), (S(34), S(40)),
               (S(28), S(48)), (S(18), S(34))], fill=WHITE)
    d.rectangle([S(34), S(62), S(62), S(70)], fill=(255, 255, 255, 190))
    return img


def icon_cheese():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(16), S(76)), (S(80), S(76)), (S(80), S(30))], fill=WHITE)
    for (x, y, r) in [(58, 62, 7), (46, 70, 5), (66, 48, 5)]:
        d.ellipse([S(x - r), S(y - r), S(x + r), S(y + r)], fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    for (x, y, r) in [(58, 62, 6), (46, 70, 4), (66, 48, 4)]:
        md.ellipse([S(x - r), S(y - r), S(x + r), S(y + r)], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    return img


def icon_play():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(8), S(8), S(88), S(88)], radius=S(26), fill=WHITE)
    d.polygon([(S(40), S(30)), (S(40), S(66)), (S(72), S(48))], fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.polygon([(S(41), S(32)), (S(41), S(64)), (S(68), S(48))], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    d = ImageDraw.Draw(img)
    d.polygon([(S(40), S(30)), (S(40), S(66)), (S(72), S(48))], fill=(0, 0, 0, 0))
    return img


def icon_camera():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(12), S(30), S(84), S(78)], radius=S(12), fill=WHITE)
    d.rounded_rectangle([S(34), S(18), S(62), S(32)], radius=S(6), fill=WHITE)
    d.ellipse([S(34), S(36), S(62), S(64)], fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([S(36), S(38), S(60), S(62)], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    d = ImageDraw.Draw(img)
    d.ellipse([S(34), S(36), S(62), S(64)], fill=(0, 0, 0, 0))
    return img


def icon_bus():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(10), S(20), S(86), S(72)], radius=S(14), fill=WHITE)
    d.rounded_rectangle([S(18), S(28), S(78), S(46)], radius=S(6), fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([S(20), S(30), S(76), S(44)], radius=S(5), fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(18), S(28), S(78), S(46)], radius=S(6), fill=(0, 0, 0, 0))
    for x in (28, 48):
        d.ellipse([S(x - 9), S(64), S(x + 9), S(82)], fill=WHITE)
    d.rectangle([S(10), S(58), S(86), S(62)], fill=(255, 255, 255, 200))
    return img


def icon_close():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.ellipse([S(8), S(8), S(88), S(88)], fill=WHITE)
    d.line([S(32), S(32), S(64), S(64)], fill=(0, 0, 0, 0), width=S(10))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.line([S(32), S(32), S(64), S(64)], fill=255, width=S(9))
    md.line([S(64), S(32), S(32), S(64)], fill=255, width=S(9))
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    d = ImageDraw.Draw(img)
    d.line([S(32), S(32), S(64), S(64)], fill=(0, 0, 0, 0), width=S(10))
    d.line([S(64), S(32), S(32), S(64)], fill=(0, 0, 0, 0), width=S(10))
    return img


def icon_up():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(40), S(30), S(56), S(84)], radius=S(6), fill=WHITE)
    d.polygon([(S(48), S(8)), (S(76), S(44)), (S(20), S(44))], fill=WHITE)
    return img


def icon_chicken():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.ellipse([S(24), S(34), S(72), S(80)], fill=WHITE)               # body
    d.ellipse([S(42), S(16), S(70), S(44)], fill=WHITE)               # head
    d.ellipse([S(46), S(10), S(56), S(20)], fill=WHITE)               # comb
    d.ellipse([S(56), S(10), S(66), S(20)], fill=WHITE)
    d.polygon([(S(68), S(24)), (S(86), S(30)), (S(68), S(36))], fill=WHITE)  # beak
    d.polygon([(S(28), S(48)), (S(14), S(38)), (S(24), S(60))], fill=WHITE)  # tail
    return img


def icon_sheep():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    for (x, y, r) in [(38, 46, 16), (56, 38, 18), (68, 54, 15), (46, 62, 15), (62, 62, 14)]:
        d.ellipse([S(x - r), S(y - r), S(x + r), S(y + r)], fill=WHITE)
    d.rounded_rectangle([S(62), S(44), S(84), S(68)], radius=S(9), fill=WHITE)  # head
    d.ellipse([S(58), S(40), S(70), S(52)], fill=WHITE)                          # ear
    return img


def icon_cow():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.rounded_rectangle([S(28), S(24), S(68), S(80)], radius=S(16), fill=WHITE)  # head
    d.ellipse([S(14), S(30), S(34), S(48)], fill=WHITE)                            # L ear
    d.ellipse([S(62), S(30), S(82), S(48)], fill=WHITE)                            # R ear
    d.polygon([(S(34), S(24)), (S(28), S(10)), (S(42), S(20))], fill=WHITE)        # L horn
    d.polygon([(S(62), S(24)), (S(68), S(10)), (S(54), S(20))], fill=WHITE)        # R horn
    d.rounded_rectangle([S(36), S(58), S(60), S(80)], radius=S(10), fill=WHITE)      # muzzle
    return img


def icon_speed():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(56), S(8)), (S(24), S(54)), (S(44), S(54)), (S(36), S(88)),
               (S(72), S(40)), (S(52), S(40))], fill=WHITE)
    return img


def icon_box():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(48), S(12)), (S(82), S(30)), (S(82), S(66)), (S(48), S(84)),
               (S(14), S(66)), (S(14), S(30))], fill=WHITE)
    d.polygon([(S(48), S(12)), (S(82), S(30)), (S(48), S(48)), (S(14), S(30))], fill=(255, 255, 255, 210))
    d.line([S(48), S(48), S(48), S(84)], fill=(0, 0, 0, 0), width=S(4))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.line([S(48), S(48), S(48), S(84)], fill=255, width=S(3))
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    return img


def icon_drop():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(48), S(8)), (S(76), S(52)), (S(76), S(62))], fill=WHITE)
    d.ellipse([S(24), S(40), S(76), S(86)], fill=WHITE)
    d.ellipse([S(38), S(52), S(62), S(74)], fill=(0, 0, 0, 0))
    mask = Image.new("L", img.size, 0)
    md = ImageDraw.Draw(mask)
    md.ellipse([S(40), S(54), S(60), S(72)], fill=255)
    img.putalpha(Image.composite(Image.new("L", img.size, 0), img.getchannel("A"), mask))
    return img


def icon_megaphone():
    img = ic_canvas(); d = ImageDraw.Draw(img)
    d.polygon([(S(16), S(40)), (S(56), S(24)), (S(56), S(72)), (S(16), S(56))], fill=WHITE)
    d.rectangle([S(22), S(42), S(34), S(78)], fill=WHITE)
    d.pieslice([S(48), S(24), S(88), S(72)], -60, 60, fill=WHITE)
    return img


ICONS = {
    "ic_star": icon_star, "ic_sun": icon_sun, "ic_moon": icon_moon, "ic_clock": icon_clock,
    "ic_coin": icon_coin, "ic_gem": icon_gem, "ic_medal": icon_medal, "ic_gear": icon_gear,
    "ic_grass": icon_grass, "ic_bag": icon_bag, "ic_barn": icon_barn, "ic_egg": icon_egg,
    "ic_wool": icon_wool, "ic_milk": icon_milk, "ic_cake": icon_cake, "ic_sweater": icon_sweater,
    "ic_cheese": icon_cheese, "ic_play": icon_play, "ic_camera": icon_camera, "ic_bus": icon_bus,
    "ic_close": icon_close, "ic_up": icon_up, "ic_chicken": icon_chicken, "ic_sheep": icon_sheep,
    "ic_cow": icon_cow, "ic_speed": icon_speed, "ic_box": icon_box, "ic_drop": icon_drop,
    "ic_megaphone": icon_megaphone,
}

# ---------------------------------------------------------------- pack atlas (top-left authoring coords)
atlas = Image.new("RGBA", (ATLAS_SIZE, ATLAS_SIZE), (0, 0, 0, 0))
sprites = []  # unity coords: origin bottom-left


def place(img, x, y, name, border):
    atlas.paste(img, (x, y), img)
    w, h = img.size
    sprites.append({"name": name, "x": x, "y": ATLAS_SIZE - y - h, "w": w, "h": h,
                    "border": border})


# slices: 4x 256x256 in top row; progress 256x128 below first cell
xs = 0
slice_items = list(SLICES.items())
for name, (img, border) in slice_items[:4]:
    place(img, xs, 0, name, border)
    xs += 256
place(slice_items[4][1][0], 0, 256, slice_items[4][0], slice_items[4][1][1])

# icons grid below (cell 112, gutter included), region y 384..1024
cell = 112
cols = 9
names = list(ICONS.keys())
for i, name in enumerate(names):
    col = i % cols
    row = i // cols
    x = col * cell + (cell - IC) // 2
    y = 384 + row * cell + (cell - IC) // 2
    icon = down(ICONS[name](), IC, IC)
    place(icon, x, y, name, [0, 0, 0, 0])

atlas_path = os.path.join(RES_DIR, "T_UI_JellyAtlas_1024.png")
atlas.save(atlas_path)

manifest = {"texture": "T_UI_JellyAtlas_1024", "size": ATLAS_SIZE, "sprites": sprites}
with open(os.path.join(RES_DIR, "jelly_atlas_manifest.json"), "w", encoding="utf-8") as f:
    json.dump(manifest, f, ensure_ascii=False, indent=1)

print("slices:", len(SLICES), "icons:", len(ICONS), "sprites:", len(sprites))
print("atlas:", atlas_path)
