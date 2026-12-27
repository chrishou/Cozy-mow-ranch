#!/usr/bin/env python3
"""
Slices and packages:
  1. 39 new Style-2 Fresh Candy Jelly 2D UI icons (256x256 transparent RGBA PNGs)
     -> Project/Assets/_Game/Art/UI/Style2_Jelly/Icons/Icon_*.png
  2. 6 new Meshy-ready 3D reference packages (Tools 3-pack Single-View + Blacksmith, Sawmill, Waterwheel 3-View)
     + 4 existing Canteen Lv1-4 3-View sheets -> 1024x1024 pure-white square PNGs under ArtSource/MeshyRefs/
  3. Generates a checkerboard visual QA sheet for all 39 transparent UI icons!
"""

from __future__ import annotations

from collections import deque
import json
from pathlib import Path
import shutil
import numpy as np
from PIL import Image, ImageDraw

BRAIN = Path(r"C:\Users\Administrator\.gemini\antigravity\brain\c25ac167-4c6c-4972-9c21-b59b6f135be0")
REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
UI_ICONS_DIR = REPO / "Project/Assets/_Game/Art/UI/Style2_Jelly/Icons"
RES_JELLY_DIR = REPO / "Project/Assets/_Game/Resources/Jelly"
SA_JELLY_DIR = REPO / "Project/Assets/StreamingAssets/Jelly"
MESHY_BATCH_DIR = REPO / "ArtSource/MeshyRefs/Batch_V10_3"
MESHY_V10_DIR = REPO / "ArtSource/MeshyRefs/Batch_V10"
QA_PNG = BRAIN / "scratch/verify_39_sliced_icons_qa.png"

UI_ICONS_DIR.mkdir(parents=True, exist_ok=True)
RES_JELLY_DIR.mkdir(parents=True, exist_ok=True)
SA_JELLY_DIR.mkdir(parents=True, exist_ok=True)
(MESHY_BATCH_DIR / "raw").mkdir(parents=True, exist_ok=True)
(MESHY_BATCH_DIR / "sliced").mkdir(parents=True, exist_ok=True)
(MESHY_V10_DIR / "sliced").mkdir(parents=True, exist_ok=True)


def remove_white_bg_floodfill(img_rgb: Image.Image, punch_interior_holes: bool = False) -> Image.Image:
    """Border flood-fill background removal with smooth anti-aliased edge de-fringing.
    Preserves 100% of internal white highlights/cotton/sails enclosed by dark outlines!"""
    arr = np.array(img_rgb.convert("RGB"), dtype=np.int32)
    h, w, _ = arr.shape
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]
    max_c = np.maximum(np.maximum(r, g), b)
    min_c = np.minimum(np.minimum(r, g), b)
    chroma = max_c - min_c
    luma = (r * 299 + g * 587 + b * 114) // 1000

    # Background candidate: bright neutral near-white pixels
    is_bg_cand = (luma >= 232) & (chroma <= 26)

    bg = np.zeros((h, w), dtype=bool)
    q = deque()
    for x in range(w):
        if is_bg_cand[0, x] and not bg[0, x]:
            bg[0, x] = True
            q.append((0, x))
        if is_bg_cand[h - 1, x] and not bg[h - 1, x]:
            bg[h - 1, x] = True
            q.append((h - 1, x))
    for y in range(h):
        if is_bg_cand[y, 0] and not bg[y, 0]:
            bg[y, 0] = True
            q.append((y, 0))
        if is_bg_cand[y, w - 1] and not bg[y, w - 1]:
            bg[y, w - 1] = True
            q.append((y, w - 1))

    if punch_interior_holes:
        # Punch enclosed pure-white holes (rope center, scaffold gaps, pot/bottle handles, cart wheel spokes)
        pure_holes = (min_c >= 242) & (chroma <= 12)
        hy, hx = np.where(pure_holes)
        for y, x in zip(hy, hx):
            if not bg[y, x]:
                bg[y, x] = True
                q.append((int(y), int(x)))

    while q:
        cy, cx = q.popleft()
        for ny, nx in ((cy - 1, cx), (cy + 1, cx), (cy, cx - 1), (cy, cx + 1)):
            if 0 <= ny < h and 0 <= nx < w and not bg[ny, nx] and is_bg_cand[ny, nx]:
                bg[ny, nx] = True
                q.append((ny, nx))

    alpha = np.where(bg, 0, 255).astype(np.uint8)

    # Soft 1-pixel anti-alias + white-fringe cleanup on foreground pixels touching background
    bg_dilated = bg.copy()
    bg_dilated[1:, :] |= bg[:-1, :]
    bg_dilated[:-1, :] |= bg[1:, :]
    bg_dilated[:, 1:] |= bg[:, :-1]
    bg_dilated[:, :-1] |= bg[:, 1:]
    fringe = bg_dilated & (~bg)

    out_rgb = arr.astype(np.float32)
    # On 1px outer fringe pixels that are still fairly bright (white anti-alias blend), reduce alpha & un-premultiply white!
    f_luma = luma.astype(np.float32)
    f_chroma = chroma.astype(np.float32)
    soft_mask = fringe & (f_luma > 180) & (f_chroma < 45)
    if np.any(soft_mask):
        # Map luma 180..248 -> alpha 220..25
        a_f = np.clip((248.0 - f_luma[soft_mask]) / (248.0 - 165.0), 0.10, 1.0)
        alpha[soft_mask] = (a_f * 255.0).astype(np.uint8)
        # Un-premultiply against white background (255, 255, 255)
        for ch in range(3):
            c_val = out_rgb[:, :, ch][soft_mask]
            out_rgb[:, :, ch][soft_mask] = np.clip((c_val - 255.0 * (1.0 - a_f)) / a_f, 0.0, 255.0)

    rgba = np.dstack([np.clip(out_rgb, 0, 255).astype(np.uint8), alpha])
    return Image.fromarray(rgba, mode="RGBA")


def crop_and_fit_square(rgba: Image.Image, out_size: int = 256, pad_ratio: float = 0.07) -> Image.Image:
    alpha = np.array(rgba)[:, :, 3]
    ys, xs = np.where(alpha > 20)
    if len(xs) == 0 or len(ys) == 0:
        return Image.new("RGBA", (out_size, out_size), (0, 0, 0, 0))
    x0, x1 = int(xs.min()), int(xs.max()) + 1
    y0, y1 = int(ys.min()), int(ys.max()) + 1
    cropped = rgba.crop((x0, y0, x1, y1))
    cw, ch = cropped.size
    inner = int(round(out_size * (1.0 - 2.0 * pad_ratio)))
    scale = min(inner / max(1, cw), inner / max(1, ch))
    nw, nh = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
    resized = cropped.resize((nw, nh), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (out_size, out_size), (0, 0, 0, 0))
    ox = (out_size - nw) // 2
    oy = (out_size - nh) // 2
    canvas.paste(resized, (ox, oy), resized)
    return canvas


def slice_ui_sheets():
    sheets = [
        (
            BRAIN / "farm_ui_icons_3x3_sheet_v2_1798352400137.jpg",
            3, 3,
            [
                "Icon_Cash_Green", "Icon_Wheat", "Icon_Clover",
                "Icon_Alfalfa", "Icon_Cotton", "Icon_Sunflower",
                "Icon_Reed", "Icon_Apple", "Icon_Citrus",
            ],
        ),
        (
            BRAIN / "farm_resource_icons_4x3_1798352379607.jpg",
            4, 3,
            [
                "Icon_PineLog", "Icon_Plank", "Icon_Hardwood", "Icon_Bamboo",
                "Icon_Resin", "Icon_Berry", "Icon_Stone", "Icon_CopperIron",
                "Icon_Coal", "Icon_RedClay", "Icon_Fish", "Icon_Honey",
            ],
        ),
        (
            BRAIN / "farm_game_icons_3x3_1798352377096.jpg",
            3, 3,
            [
                "Icon_Beeswax", "Icon_RedBrick", "Icon_ClayPot",
                "Icon_IronIngot", "Icon_GrilledFish", "Icon_Rope",
                "Icon_FineCloth", "Icon_BerryJam", "Icon_SunflowerOil",
            ],
        ),
        (
            BRAIN / "cozy_ranch_icons_3x3_1798352379240.jpg",
            3, 3,
            [
                "Icon_Tool_Sickle", "Icon_Tool_Axe", "Icon_Tool_Pickaxe",
                "Icon_Hub_Boat", "Icon_Hub_Train", "Icon_Hub_Subway",
                "Icon_CargoCart", "Icon_Scaffold", "Icon_Canteen",
            ],
        ),
    ]

    hole_punch_icons = {
        "Icon_Rope", "Icon_Scaffold", "Icon_ClayPot", "Icon_SunflowerOil", "Icon_CargoCart"
    }
    produced = []
    for sheet_path, cols, rows, names in sheets:
        im = Image.open(sheet_path).convert("RGB")
        W, H = im.size
        cell_w = W / cols
        cell_h = H / rows
        for idx, name in enumerate(names):
            r = idx // cols
            c = idx % cols
            x0 = int(round(c * cell_w))
            y0 = int(round(r * cell_h))
            x1 = int(round((c + 1) * cell_w))
            y1 = int(round((r + 1) * cell_h))
            cell = im.crop((x0, y0, x1, y1))
            rgba = remove_white_bg_floodfill(cell, punch_interior_holes=(name in hole_punch_icons))
            icon = crop_and_fit_square(rgba, out_size=256, pad_ratio=0.07)
            out_path = UI_ICONS_DIR / f"{name}.png"
            icon.save(out_path, optimize=True)
            produced.append((name, icon))
            print(f"  [UI] {name}.png (256x256 RGBA)")

    # Build visual QA contact sheet on mid-teal/slate checkerboard so ANY white halo jumps out immediately!
    qcols = 8
    qrows = (len(produced) + qcols - 1) // qcols
    tile = 160
    qa = Image.new("RGBA", (qcols * tile, qrows * tile), (72, 108, 128, 255))
    draw = ImageDraw.Draw(qa)
    for y in range(0, qa.height, 16):
        for x in range(0, qa.width, 16):
            if ((x // 16) + (y // 16)) % 2 == 0:
                draw.rectangle([x, y, x + 15, y + 15], fill=(92, 130, 150, 255))
    for i, (name, icon) in enumerate(produced):
        r, c = i // qcols, i % qcols
        sm = icon.resize((136, 136), Image.Resampling.LANCZOS)
        qa.paste(sm, (c * tile + 12, r * tile + 8), sm)
        draw.text((c * tile + 8, r * tile + 144), name.replace("Icon_", ""), fill=(255, 255, 255, 255))
    qa.convert("RGB").save(QA_PNG, optimize=True)
    print(f"[UI_DONE] Sliced {len(produced)} transparent 256x256 UI icons -> {UI_ICONS_DIR}")
    print(f"[UI_QA]   Saved checkerboard QA sheet -> {QA_PNG}")

    # Pack all 39 icons into a single 1024x1024 offline Sprite Atlas (8x5 grid of 120x120 icons with 4px gutter -> 1 DrawCall!)
    atlas_size = 1024
    atlas = Image.new("RGBA", (atlas_size, atlas_size), (0, 0, 0, 0))
    cell = 128
    icon_px = 120
    pad = 4
    manifest = {
        "texture": "T_UI_V103_Icons_1024.png",
        "size": atlas_size,
        "sprites": [],
    }
    for i, (name, icon) in enumerate(produced):
        col = i % 8
        row = i // 8
        px = col * cell + pad
        py_top = row * cell + pad
        resized = icon.resize((icon_px, icon_px), Image.Resampling.LANCZOS)
        atlas.paste(resized, (px, py_top), resized)
        # Unity Sprite.Create uses bottom-left Y origin!
        unity_y = atlas_size - (py_top + icon_px)
        manifest["sprites"].append({
            "name": name,
            "x": px,
            "y": unity_y,
            "w": icon_px,
            "h": icon_px,
            "border": [0, 0, 0, 0],
        })

    for target_dir in (RES_JELLY_DIR, SA_JELLY_DIR):
        atlas.save(target_dir / "T_UI_V103_Icons_1024.png", optimize=True)
        (target_dir / "v103_icons_manifest.json").write_text(
            json.dumps(manifest, indent=1, ensure_ascii=False), encoding="utf-8"
        )
    print(f"[ATLAS]   Packed {len(produced)} V10.3 icons into T_UI_V103_Icons_1024.png (Resources/Jelly & StreamingAssets/Jelly)")


def slice_three_horizontal_panels(src_path: Path, out_dir: Path, out_names: list[str], out_size: int = 1024):
    """Slices a 3-panel horizontal white-background sheet into 3 clean 1024x1024 pure-white centered PNGs."""
    out_dir.mkdir(parents=True, exist_ok=True)
    im = Image.open(src_path).convert("RGB")
    arr = np.array(im)
    h, w, _ = arr.shape
    # Detect non-white columns to split cleanly between the 3 views even if slightly asymmetric!
    non_white = np.any(arr < 240, axis=2)
    col_has = non_white.any(axis=0)
    # Find contiguous horizontal segments
    segs = []
    in_seg = False
    start = 0
    for x in range(w):
        if col_has[x] and not in_seg:
            in_seg = True
            start = x
        elif not col_has[x] and in_seg:
            in_seg = False
            if x - start > 30:
                segs.append((start, x))
    if in_seg and w - start > 30:
        segs.append((start, w))

    # Merge tiny gaps (< 18px) inside a single view if any
    merged = []
    for s0, s1 in segs:
        if merged and s0 - merged[-1][1] < 18:
            merged[-1] = (merged[-1][0], s1)
        else:
            merged.append((s0, s1))

    if len(merged) != 3:
        # Fallback to exact thirds if 3 clean islands weren't separated
        merged = [(0, w // 3), (w // 3, (2 * w) // 3), ((2 * w) // 3, w)]

    for (x0, x1), fname in zip(merged, out_names):
        sub = arr[:, x0:x1, :]
        nw = np.any(sub < 240, axis=2)
        ys, xs = np.where(nw)
        if len(xs) == 0:
            crop = im.crop((x0, 0, x1, h))
        else:
            pad = 8
            cy0 = max(0, int(ys.min()) - pad)
            cy1 = min(h, int(ys.max()) + pad)
            cx0 = max(0, x0 + int(xs.min()) - pad)
            cx1 = min(w, x0 + int(xs.max()) + pad)
            crop = im.crop((cx0, cy0, cx1, cy1))
        cw, ch = crop.size
        inner = int(out_size * 0.86)
        scale = min(inner / max(1, cw), inner / max(1, ch))
        nw_px, nh_px = max(1, int(round(cw * scale))), max(1, int(round(ch * scale)))
        res = crop.resize((nw_px, nh_px), Image.Resampling.LANCZOS)
        canvas = Image.new("RGB", (out_size, out_size), (255, 255, 255))
        canvas.paste(res, ((out_size - nw_px) // 2, (out_size - nh_px) // 2))
        canvas.save(out_dir / fname, optimize=True)
        print(f"  [MESHY] {out_dir.name}/{fname} ({out_size}x{out_size})")


def package_meshy_refs():
    # 1. Copy new raw reference sheets into ArtSource/MeshyRefs/Batch_V10_3/raw/
    raw_map = {
        "Tools_3Pack_SingleView.jpg": BRAIN / "farming_tools_lowpoly_sheet_1798352377643.jpg",
        "V10_Blacksmith_3View.jpg":   BRAIN / "blacksmith_station_turnaround_1798352383776.jpg",
        "V10_Sawmill_3View.jpg":      BRAIN / "sawmill_table_3view_turnaround_1798352383644.jpg",
        "V10_Waterwheel_3View.jpg":   BRAIN / "waterwheel_turnaround_1798352381088.jpg",
    }
    for dst_name, src in raw_map.items():
        shutil.copy2(src, MESHY_BATCH_DIR / "raw" / dst_name)

    # 2. Slice Tools 3-pack into 3 separate Single-View 1024x1024 PNGs
    slice_three_horizontal_panels(
        raw_map["Tools_3Pack_SingleView.jpg"],
        MESHY_BATCH_DIR / "sliced/V10_3_HandheldTools",
        ["Tool_HandSickle_SingleView.png", "Tool_HandAxe_SingleView.png", "Tool_HandPickaxe_SingleView.png"],
    )

    # 3. Slice Blacksmith, Sawmill, Waterwheel into Front/Side/Back 1024x1024 PNGs
    for stem, raw_key in [
        ("V10_Blacksmith", "V10_Blacksmith_3View.jpg"),
        ("V10_Sawmill", "V10_Sawmill_3View.jpg"),
        ("V10_Waterwheel", "V10_Waterwheel_3View.jpg"),
    ]:
        slice_three_horizontal_panels(
            raw_map[raw_key],
            MESHY_BATCH_DIR / "sliced" / stem,
            [f"{stem}_Front.png", f"{stem}_Side.png", f"{stem}_Back.png"],
        )

    # 4. Also slice existing Batch_V10 Canteen Lv1..Lv4 3-views so all 10 Meshy packs are drag-and-drop ready!
    for lv in range(1, 5):
        src = MESHY_V10_DIR / f"V10_Canteen_Lv{lv}_3View.jpg"
        if src.exists():
            slice_three_horizontal_panels(
                src,
                MESHY_V10_DIR / "sliced" / f"V10_Canteen_Lv{lv}",
                [f"V10_Canteen_Lv{lv}_Front.png", f"V10_Canteen_Lv{lv}_Side.png", f"V10_Canteen_Lv{lv}_Back.png"],
            )


if __name__ == "__main__":
    slice_ui_sheets()
    package_meshy_refs()
    print("[ALL DONE]")
