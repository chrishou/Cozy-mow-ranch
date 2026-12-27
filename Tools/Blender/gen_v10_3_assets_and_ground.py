#!/usr/bin/env python3
"""
V10.3 Cozy Mow Ranch — Shared 256x256 Palette, 96m x 96m Winding Ground Map,
and Low-Poly .obj Asset Generator (Pure Python + NumPy + Pillow, zero external deps).

Outputs:
  1. Project/Assets/_Game/Art/Textures/Stage1/T_V10_3_SharedPalette_256.png
  2. Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png (2048x2048, 96m x 96m)
  3. Project/Assets/_Game/Art/Models/Stage1/V10_3/*.obj (22 crisp faceted Low-Poly meshes)

Coordinate convention:
  Unity imports .obj by negating X (Right-Handed OBJ -> Left-Handed Unity) and reversing face winding.
  Writing OBJ vertex (-ux, uy, uz) with outward CCW winding in OBJ space guarantees EXACT Unity
  (ux, uy, uz) vertex positions and outward normals!
"""

from __future__ import annotations

import math
from pathlib import Path
from typing import Dict, List, Tuple
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
PALETTE_PNG = REPO / "Project/Assets/_Game/Art/Textures/Stage1/T_V10_3_SharedPalette_256.png"
GROUND_PNG = REPO / "Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png"
MODELS_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1/V10_3"

PALETTE_PNG.parent.mkdir(parents=True, exist_ok=True)
GROUND_PNG.parent.mkdir(parents=True, exist_ok=True)
MODELS_DIR.mkdir(parents=True, exist_ok=True)


# ---------------------------------------------------------------------------
# 1. Shared 256x256 Palette (8x8 grid = 64 solid 32x32 swatches -> zero bleed)
# ---------------------------------------------------------------------------
SWATCH_LIST: List[Tuple[str, str]] = [
    ("wood_warm",     "#C08046"),
    ("wood_light",    "#DEA96A"),
    ("wood_dark",     "#744827"),
    ("wood_bark",     "#5C381E"),
    ("wood_plank",    "#CE9254"),
    ("wood_white",    "#F0E8DA"),
    ("brick_red",     "#C95338"),
    ("brick_dark",    "#983A26"),

    ("clay_warm",     "#D46E42"),
    ("clay_pot",      "#DC8854"),
    ("stone_light",   "#C4BFB5"),
    ("stone_mid",     "#9B968D"),
    ("stone_dark",    "#6F6C67"),
    ("stone_slate",   "#545A63"),
    ("coal_black",    "#2F3138"),
    ("coal_shine",    "#4A4E58"),

    ("iron_dark",     "#474D57"),
    ("iron_mid",      "#737C88"),
    ("steel_bright",  "#BCC7D2"),
    ("copper_ore",    "#D8743B"),
    ("copper_shine",  "#F29D52"),
    ("ember_orange",  "#FF7624"),
    ("ember_gold",    "#FFC43A"),
    ("gold_accent",   "#F5C542"),

    ("leaf_bright",   "#75C947"),
    ("leaf_mid",      "#54A636"),
    ("leaf_dark",     "#397B2B"),
    ("bamboo_bright", "#68BD45"),
    ("bamboo_node",   "#448A2D"),
    ("reed_stalk",    "#87A844"),
    ("reed_head",     "#6E4427"),
    ("cotton_white",  "#FAF8F2"),

    ("berry_purple",  "#6E2B86"),
    ("berry_red",     "#D63854"),
    ("honey_gold",    "#F6B72E"),
    ("wax_cream",     "#F8E49E"),
    ("sunflower_yel", "#FCD02E"),
    ("sunflower_ctr", "#5A3820"),
    ("flower_pink",   "#F27C9E"),
    ("flower_blue",   "#64B4EB"),

    ("awning_cream",  "#F7EBD5"),
    ("awning_red",    "#D94B3E"),
    ("awning_teal",   "#2D9699"),
    ("awning_blue",   "#3A8BD8"),
    ("hazard_orange", "#F27B29"),
    ("rope_tan",      "#CFAE72"),
    ("sand_bank",     "#CCA56B"),
    ("pebble_warm",   "#B59E7D"),

    ("water_foam",    "#E6F9FF"),
    ("water_cyan",    "#4CC0DE"),
    ("glass_sky",     "#96D3EC"),
    ("lantern_glow",  "#FFE58C"),
    ("hill_meadow",   "#8EC54F"),
    ("hill_mid",      "#76B041"),
    ("hill_forest",   "#5D9436"),
    ("soil_rich",     "#875B34"),

    ("canvas_tan",    "#E8D7B7"),
    ("cloth_purple",  "#9258B8"),
    ("sign_cream",    "#FAF2DE"),
    ("sign_dark",     "#3C352E"),
    ("citrus_orange", "#F58B24"),
    ("apple_red",     "#DE3A2E"),
    ("fish_silver",   "#8AC8DC"),
    ("chalk_white",   "#FFFFFF"),
]

SWATCH_UV: Dict[str, Tuple[float, float]] = {}


def build_palette_png():
    img = Image.new("RGB", (256, 256), (146, 198, 83))
    draw = ImageDraw.Draw(img)
    cell = 32
    for idx, (name, hex_col) in enumerate(SWATCH_LIST):
        col = idx % 8
        row = idx // 8
        h = hex_col.lstrip("#")
        rgb = (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16))
        x0, y0 = col * cell, row * cell
        draw.rectangle([x0, y0, x0 + cell - 1, y0 + cell - 1], fill=rgb)
        u = (col + 0.5) / 8.0
        v = 1.0 - (row + 0.5) / 8.0
        SWATCH_UV[name] = (u, v)
    img.save(PALETTE_PNG, optimize=True)
    print(f"[PALETTE] Saved 256x256 ({len(SWATCH_LIST)} swatches) -> {PALETTE_PNG}")


# ---------------------------------------------------------------------------
# 2. Shared Winding Creek & Curved North Railway Math (Synced 1:1 with Unity!)
# ---------------------------------------------------------------------------
def smoothstep_np(e0: float, e1: float, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def smoothstep_f(e0: float, e1: float, x: float) -> float:
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3.0 - 2.0 * t)


def creek_center_z(x):
    if isinstance(x, np.ndarray):
        cove = -1.15 * np.exp(-((x + 1.8) / 5.2) ** 2) * (1.0 - smoothstep_np(6.5, 10.5, np.abs(x)))
        west = 11.4 * smoothstep_np(-13.0, -47.0, x) + 0.85 * np.sin((x + 13.0) * 0.24) * smoothstep_np(-13.0, -24.0, x)
        east = 2.35 * smoothstep_np(13.0, 45.0, x) - 0.45 * np.sin((x - 13.0) * 0.20) * smoothstep_np(13.0, 26.0, x)
        return cove + west + east
    cove = -1.15 * math.exp(-((x + 1.8) / 5.2) ** 2) * (1.0 - smoothstep_f(6.5, 10.5, abs(x)))
    west = 11.4 * smoothstep_f(-13.0, -47.0, x) + 0.85 * math.sin((x + 13.0) * 0.24) * smoothstep_f(-13.0, -24.0, x)
    east = 2.35 * smoothstep_f(13.0, 45.0, x) - 0.45 * math.sin((x - 13.0) * 0.20) * smoothstep_f(13.0, 26.0, x)
    return cove + west + east


def creek_half_width(x):
    if isinstance(x, np.ndarray):
        cove_w = 0.72 * np.exp(-((x + 0.5) / 5.4) ** 2) * (1.0 - smoothstep_np(7.0, 10.6, np.abs(x)))
        east_w = 1.95 * smoothstep_np(14.0, 42.0, x)
        west_narrow = -0.32 * smoothstep_np(-28.0, -44.0, x)
        return 2.45 + cove_w + east_w + west_narrow
    cove_w = 0.72 * math.exp(-((x + 0.5) / 5.4) ** 2) * (1.0 - smoothstep_f(7.0, 10.6, abs(x)))
    east_w = 1.95 * smoothstep_f(14.0, 42.0, x)
    west_narrow = -0.32 * smoothstep_f(-28.0, -44.0, x)
    return 2.45 + cove_w + east_w + west_narrow


def north_rail_z(x):
    if isinstance(x, np.ndarray):
        return 37.3 + 3.4 * smoothstep_np(17.0, 45.0, np.abs(x))
    return 37.3 + 3.4 * smoothstep_f(17.0, 45.0, abs(x))


# ---------------------------------------------------------------------------
# 3. 2048x2048 96m x 96m Winding Terrain Macro Albedo Map
# ---------------------------------------------------------------------------
def value_noise_2d(gx, gy, seed=0):
    rng = np.random.RandomState(seed)
    ix = np.floor(gx).astype(np.int32)
    iy = np.floor(gy).astype(np.int32)
    fx = gx - ix
    fy = gy - iy
    fx = fx * fx * (3.0 - 2.0 * fx)
    fy = fy * fy * (3.0 - 2.0 * fy)
    tbl = rng.rand(256, 256).astype(np.float32)
    a = tbl[ix & 255, iy & 255]
    b = tbl[(ix + 1) & 255, iy & 255]
    c = tbl[ix & 255, (iy + 1) & 255]
    d = tbl[(ix + 1) & 255, (iy + 1) & 255]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def build_ground_map_96m():
    W, H = 2048, 2048
    X_MIN, X_MAX = -48.0, 48.0
    Z_MIN, Z_MAX = -48.0, 48.0
    px_per_m = W / (X_MAX - X_MIN)

    def w2p(x: float, z: float) -> Tuple[float, float]:
        u = (x - X_MIN) / (X_MAX - X_MIN)
        v = (z - Z_MIN) / (Z_MAX - Z_MIN)
        return (u * (W - 1), (1.0 - v) * (H - 1))

    xs = np.linspace(X_MIN, X_MAX, W, dtype=np.float32)
    zs = np.linspace(Z_MAX, Z_MIN, H, dtype=np.float32)
    X, Z = np.meshgrid(xs, zs)

    n1 = value_noise_2d(X * 0.09 + 5.0, Z * 0.09 + 3.0, seed=11)
    n2 = value_noise_2d(X * 0.28 + 12.0, Z * 0.28 + 8.0, seed=22)
    n3 = value_noise_2d(X * 0.95 + 1.0, Z * 0.95 + 19.0, seed=33)
    fbm = n1 * 0.55 + n2 * 0.30 + n3 * 0.15

    # Warm sunny meadow grass (matches OuterMeadowSkirt [146, 198, 83] seamlessly!)
    grass_a = np.array([150.0, 202.0, 86.0], dtype=np.float32)
    grass_b = np.array([128.0, 184.0, 70.0], dtype=np.float32)
    grass_c = np.array([170.0, 214.0, 96.0], dtype=np.float32)

    t_mid = np.clip((fbm - 0.24) / 0.52, 0.0, 1.0)[..., None]
    col = grass_b * (1.0 - t_mid) + grass_a * t_mid
    t_hi = np.clip((n1 * 0.7 + n2 * 0.3 - 0.56) / 0.28, 0.0, 1.0)[..., None]
    col = col * (1.0 - t_hi * 0.52) + grass_c * (t_hi * 0.52)

    # Subtle biome ground tints inside the 76m x 76m playable base map:
    # 1) SW Quarry gravel + ore ground (-31.5, -16.5)
    q_dist = np.sqrt(((X + 31.5) / 6.2) ** 2 + ((Z + 16.5) / 7.5) ** 2)
    q_mask = np.clip(1.0 - (q_dist - 0.65 + (n2 - 0.5) * 0.28) / 0.48, 0.0, 1.0)[..., None]
    col = col * (1.0 - q_mask * 0.62) + np.array([162.0, 155.0, 138.0], dtype=np.float32) * (q_mask * 0.62)

    # 2) SW Red Clay Pit (-26.5, -30.5) & Brick Kiln (-31.5, -33.5)
    clay_dist = np.sqrt(((X + 28.0) / 6.8) ** 2 + ((Z + 31.5) / 4.2) ** 2)
    clay_mask = np.clip(1.0 - (clay_dist - 0.65 + (n2 - 0.5) * 0.26) / 0.45, 0.0, 1.0)[..., None]
    col = col * (1.0 - clay_mask * 0.68) + np.array([186.0, 124.0, 88.0], dtype=np.float32) * (clay_mask * 0.68)

    # 3) NW Deep Hardwood & Bamboo moss green (-31.0, +13.5)
    nw_dist = np.sqrt(((X + 31.5) / 7.2) ** 2 + ((Z - 14.0) / 10.5) ** 2)
    nw_mask = np.clip(1.0 - (nw_dist - 0.70 + (n2 - 0.5) * 0.25) / 0.50, 0.0, 1.0)[..., None]
    col = col * (1.0 - nw_mask * 0.45) + np.array([106.0, 164.0, 64.0], dtype=np.float32) * (nw_mask * 0.45)

    # 4) East Marsh Reed & Honey flower meadow (+30.5, -11.5)
    marsh_dist = np.sqrt(((X - 30.5) / 7.0) ** 2 + ((Z + 11.5) / 7.5) ** 2)
    marsh_mask = np.clip(1.0 - (marsh_dist - 0.65 + (n2 - 0.5) * 0.25) / 0.50, 0.0, 1.0)[..., None]
    col = col * (1.0 - marsh_mask * 0.38) + np.array([154.0, 198.0, 96.0], dtype=np.float32) * (marsh_mask * 0.38)

    # 5) North Highland Terrace sunlit warm grass (Z in [+26, +33], X in [-20, +20])
    hi_mask = (np.clip((Z - 25.0) / 2.2, 0.0, 1.0) * np.clip((33.5 - Z) / 2.0, 0.0, 1.0)
               * np.clip((20.0 - np.abs(X)) / 3.0, 0.0, 1.0))[..., None]
    col = col * (1.0 - hi_mask * 0.30) + np.array([168.0, 212.0, 94.0], dtype=np.float32) * (hi_mask * 0.30)

    # Smooth organic valley forest border outside 76m playable (strong natural wobble -> ZERO square frame!)
    rad_wobble = (n1 - 0.5) * 7.5 + (n2 - 0.5) * 3.0
    edge_dist = np.maximum(np.abs(X) - 38.2, np.abs(Z) - 38.2) + rad_wobble
    forest_in = np.clip(edge_dist / 4.2, 0.0, 1.0)
    outer_blend = np.clip((np.maximum(np.abs(X), np.abs(Z)) - 42.5) / 5.2, 0.0, 1.0)
    forest_mask = (forest_in * (1.0 - outer_blend))[..., None]
    col = col * (1.0 - forest_mask * 0.42) + np.array([118.0, 174.0, 68.0], dtype=np.float32) * (forest_mask * 0.42)
    skirt_col = np.array([146.0, 198.0, 83.0], dtype=np.float32)
    col = col * (1.0 - (outer_blend * 0.96)[..., None]) + skirt_col * (outer_blend * 0.96)[..., None]

    # --- Gently Curved Country Dirt Road Network ---
    path_img = Image.new("L", (W, H), 0)
    draw = ImageDraw.Draw(path_img)

    def draw_seg(p0, p1, width_m=3.0):
        x0, y0 = w2p(p0[0], p0[1])
        x1, y1 = w2p(p1[0], p1[1])
        pw = max(6, int(round(width_m * px_per_m)))
        draw.line([(x0, y0), (x1, y1)], fill=255, width=pw)
        r = pw // 2
        draw.ellipse((x0 - r, y0 - r, x0 + r, y0 + r), fill=255)
        draw.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill=255)

    def draw_curve(pts, width_m=2.8, steps=24):
        """Smooth quadratic/cubic Bezier or polyline country lane."""
        if len(pts) == 3:
            p0, p1, p2 = pts
            poly = []
            for i in range(steps + 1):
                t = i / steps
                u = 1.0 - t
                x = u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0]
                z = u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]
                poly.append((x, z))
        else:
            poly = pts
        for a, b in zip(poly[:-1], poly[1:]):
            draw_seg(a, b, width_m)

    def draw_rect_pad(cx, cz, w_m, d_m, radius_m=1.0):
        x0, y0 = w2p(cx - w_m * 0.5, cz + d_m * 0.5)
        x1, y1 = w2p(cx + w_m * 0.5, cz - d_m * 0.5)
        rad = max(2, int(round(radius_m * px_per_m)))
        draw.rounded_rectangle((x0, y0, x1, y1), radius=rad, fill=255)

    # South Core orthogonal arteries (keeping core working avenues ultra crisp!)
    draw_seg((0.0, -18.5), (0.0, -10.5), 3.8)
    draw_rect_pad(0.0, -16.8, 7.6, 3.0, 1.2)
    # Shop front apron & orthogonal -Z single-file customer queue lane (0,-23.5 -> 0,-31.8)
    draw_seg((-4.6, -23.3), (7.2, -23.3), 1.9)
    draw_seg((7.2, -23.3), (7.2, -19.5), 2.2)
    draw_seg((0.0, -24.0), (0.0, -31.8), 2.0)

    # Gently curving south outer ring connecting Kiln -> Clay -> RV -> Queue -> Cargo Cart -> Subway
    draw_curve([(-31.5, -33.5), (-25.0, -30.5), (-16.0, -32.0)], 2.3)
    draw_curve([(-16.0, -32.0), (-8.0, -32.8), (0.0, -31.8)], 2.4)
    draw_curve([(0.0, -31.8), (6.5, -33.2), (13.5, -32.5)], 2.5)
    draw_curve([(13.5, -32.5), (22.5, -31.2), (31.5, -32.5)], 2.4)
    # Smooth sweeping SW industrial curve from Sawmill (-20,-10.5) around Quarry (-31.5,-16.5) down to Clay/Kiln (-26.5,-30.5)
    draw_curve([(-20.0, -10.5), (-29.8, -11.6), (-31.2, -18.5)], 2.4)
    draw_curve([(-31.2, -18.5), (-31.8, -26.5), (-26.5, -30.8)], 2.4)

    # South Bank main east-west road with subtle natural curve at outer ends
    draw_seg((-20.0, -10.5), (18.5, -10.5), 3.3)
    draw_curve([(18.5, -10.5), (24.5, -9.8), (30.5, -11.5)], 2.5)
    draw_curve([(18.5, -10.5), (20.8, -7.8), (21.5, -5.8)], 2.2)

    # Bridge approaches (strict orthogonal straight approach onto both bridges!)
    draw_seg((-11.0, -10.5), (-11.0, -2.7), 3.5)
    draw_seg((11.0, -10.5), (11.0, -2.7), 3.5)
    # Smelter (-16.2,-5.8) & Fishing Dock (-2.5,-4.2) & Waterwheel (+5.2,-4.6) gentle spurs
    draw_curve([(-11.0, -6.4), (-13.8, -5.5), (-16.2, -5.8)], 2.2)
    draw_curve([(-11.0, -5.8), (-6.5, -5.2), (-2.5, -4.6)], 2.1)
    draw_curve([(11.0, -4.8), (8.0, -5.2), (5.2, -4.8)], 2.1)

    # SW / SE working loops around Wheat & Chicken
    draw_seg((-11.0, -10.5), (-11.0, -19.5), 2.7)
    draw_seg((-11.0, -16.8), (0.0, -16.8), 2.6)
    draw_seg((11.0, -10.5), (11.0, -19.5), 2.7)
    draw_seg((11.0, -16.8), (0.0, -16.8), 2.6)
    draw_seg((11.0, -19.5), (7.2, -19.5), 2.3)

    # North Bank bridge exits & organic cross-road
    draw_seg((-11.0, 2.7), (-11.0, 7.5), 3.5)
    draw_seg((11.0, 2.7), (11.0, 7.5), 3.5)
    draw_curve([(-13.0, 7.5), (0.0, 8.2), (14.2, 7.5)], 3.1)

    # Central North Road straight up to North Train Station (0, +35.0)
    draw_seg((0.0, 8.0), (0.0, 34.5), 3.6)
    # Station platform apron + Coal Loader spur (+13.5, +35.0)
    draw_rect_pad(0.0, 34.0, 9.0, 3.2, 1.0)
    draw_seg((0.0, 34.2), (13.5, 34.2), 2.6)

    # NW Working Avenues (all seamlessly connected — zero floating stubs!)
    draw_seg((-12.5, 7.5), (-12.5, 18.0), 2.5)
    draw_curve([(-12.5, 18.0), (-15.0, 19.8), (-19.2, 20.5)], 2.4)
    draw_seg((-12.5, 11.5), (-6.0, 11.5), 2.3)
    draw_seg((-8.5, 11.5), (-8.5, 15.0), 2.1)
    # Continuous curved lane west along Clover south edge to West Bamboo (-29.5, +8.5)
    draw_curve([(-12.5, 7.5), (-21.0, 6.2), (-29.5, 8.5)], 2.2)
    # Continuous curved loop NW from Red Barn -> Hardwoods (-31.5, +18.5) -> Jam/Oil Mill (-27.5, +31.5) -> Highland Cotton (-11.5, +29.2)
    draw_curve([(-19.2, 20.5), (-26.5, 20.2), (-31.5, 18.5)], 2.2)
    draw_curve([(-19.2, 20.5), (-25.0, 26.2), (-27.2, 31.2)], 2.3)
    draw_curve([(-27.2, 31.2), (-20.0, 32.0), (-11.5, 29.2)], 2.2)

    # NE Working Avenues (all seamlessly connected!)
    draw_seg((14.0, 6.0), (14.0, 17.8), 2.5)
    draw_seg((14.0, 11.5), (16.5, 11.5), 2.1)
    draw_seg((14.0, 15.0), (18.0, 15.0), 2.1)
    draw_seg((0.0, 15.0), (4.4, 15.0), 2.2)
    draw_curve([(14.2, 7.5), (22.5, 6.5), (29.5, 6.2)], 2.5)
    draw_curve([(29.5, 6.2), (32.2, 4.2), (34.2, 2.5)], 2.4)
    # Connected curved lane from NE Harbor/Apple up to Citrus Orchard (+30.5, +15.5)
    draw_curve([(22.5, 6.5), (26.8, 10.8), (30.5, 15.5)], 2.2)
    draw_curve([(0.0, 29.2), (6.0, 29.5), (11.5, 29.2)], 2.2)
    draw_curve([(0.0, 29.2), (-6.0, 29.5), (-11.5, 29.2)], 2.2)

    path_blur = path_img.filter(ImageFilter.GaussianBlur(radius=8))
    pm = np.array(path_blur, dtype=np.float32) / 255.0
    edge_warp = (n2 * 0.65 + n3 * 0.35 - 0.5) * 0.22
    dirt_mask = np.clip((pm + edge_warp - 0.39) / 0.20, 0.0, 1.0)

    dirt_a = np.array([220.0, 184.0, 124.0], dtype=np.float32)
    dirt_b = np.array([200.0, 160.0, 102.0], dtype=np.float32)
    dt = np.clip(n2 * 0.6 + n3 * 0.4, 0.0, 1.0)[..., None]
    dirt_col = dirt_b * (1.0 - dt) + dirt_a * dt
    col = col * (1.0 - dirt_mask[..., None]) + dirt_col * dirt_mask[..., None]

    # --- Curved North Railway Gravel Ballast Bed ---
    rz = north_rail_z(X)
    dist_rail = np.abs(Z - rz)
    rail_mask = np.clip(1.0 - (dist_rail - 1.55 + (n3 - 0.5) * 0.25) / 0.55, 0.0, 1.0)[..., None]
    rail_col = np.array([138.0, 134.0, 126.0], dtype=np.float32)
    col = col * (1.0 - rail_mask * 0.88) + rail_col * (rail_mask * 0.88)

    # --- Winding S-Curve Central Creek Bed + Pebble Shores ---
    cz = creek_center_z(X)
    hw = creek_half_width(X)
    dist_creek = np.abs(Z - cz)
    shore_mask = (np.clip(1.0 - (dist_creek - hw) / 1.05, 0.0, 1.0)
                  * np.clip((dist_creek - (hw - 0.24)) / 0.32, 0.0, 1.0))
    shore_col = np.array([202.0, 168.0, 114.0], dtype=np.float32)
    col = col * (1.0 - shore_mask[..., None] * 0.84) + shore_col * (shore_mask[..., None] * 0.84)

    water_under = np.clip(1.0 - (dist_creek - (hw - 0.06)) / 0.30, 0.0, 1.0)
    water_col = np.array([48.0, 152.0, 202.0], dtype=np.float32)
    col = col * (1.0 - water_under[..., None]) + water_col * water_under[..., None]

    # Scattered subtle meadow wildflowers
    rng = np.random.RandomState(2026103)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), mode="RGB")
    d2 = ImageDraw.Draw(img)
    flower_cols = [(252, 248, 228), (250, 218, 94), (246, 168, 188)]
    for _ in range(900):
        fx = rng.uniform(-37.2, 37.2)
        fz = rng.uniform(-37.2, 37.2)
        px, py = w2p(fx, fz)
        ix, iy = int(px), int(py)
        if dirt_mask[iy, ix] < 0.12 and water_under[iy, ix] < 0.05 and shore_mask[iy, ix] < 0.1 and rail_mask[iy, ix, 0] < 0.1:
            fc = flower_cols[rng.randint(0, len(flower_cols))]
            r = rng.randint(1, 2)
            d2.ellipse((ix - r, iy - r, ix + r, iy + r), fill=fc)

    img.save(GROUND_PNG, optimize=True)
    print(f"[GROUND] Saved 96m x 96m Winding Macro Albedo ({W}x{H}) -> {GROUND_PNG}")


# ---------------------------------------------------------------------------
# 4. Crisp Low-Poly .obj Mesh Builder (Flat Normals + Shared Palette UVs)
# ---------------------------------------------------------------------------
class ObjBuilder:
    def __init__(self, name: str):
        self.name = name
        self.verts: List[Tuple[float, float, float]] = []
        self.uvs: List[Tuple[float, float]] = []
        self.norms: List[Tuple[float, float, float]] = []
        self.faces: List[List[Tuple[int, int, int]]] = []  # each face = list of (vi, ti, ni) 1-based

    def _add_uv(self, u: float, v: float) -> int:
        self.uvs.append((u, v))
        return len(self.uvs)

    def _add_norm(self, nx: float, ny: float, nz: float) -> int:
        l = math.sqrt(nx * nx + ny * ny + nz * nz)
        if l < 1e-8:
            nx, ny, nz = 0.0, 1.0, 0.0
        else:
            nx, ny, nz = nx / l, ny / l, nz / l
        self.norms.append((nx, ny, nz))
        return len(self.norms)

    def add_tri(self, p0, p1, p2, swatch: str, uv_override=None):
        """Takes Unity-space points (ux, uy, uz) in CW-from-outside or CCW-from-outside:
        We convert (ux, uy, uz) -> OBJ (-ux, uy, uz) and compute outward right-handed normal.
        Pass vertices in CCW order when viewed from outside in Unity? Let's make it foolproof:
        Pass (p0, p1, p2) in Unity space such that (p1-p0) x (p2-p0) points OUTWARD in RIGHT-HANDED math
        — Wait: let's simply pass standard Unity-space points and supply an outward reference or use add_quad_outward!
        """
        a = (-p0[0], p0[1], p0[2])
        b = (-p1[0], p1[1], p1[2])
        c = (-p2[0], p2[1], p2[2])
        # Compute right-handed OBJ normal
        e1 = (b[0] - a[0], b[1] - a[1], b[2] - a[2])
        e2 = (c[0] - a[0], c[1] - a[1], c[2] - a[2])
        n = (e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0])
        v0 = len(self.verts) + 1
        self.verts.extend([a, b, c])
        ni = self._add_norm(*n)
        if uv_override is not None:
            t0 = self._add_uv(*uv_override[0])
            t1 = self._add_uv(*uv_override[1])
            t2 = self._add_uv(*uv_override[2])
            self.faces.append([(v0, t0, ni), (v0 + 1, t1, ni), (v0 + 2, t2, ni)])
        else:
            ti = self._add_uv(*SWATCH_UV[swatch])
            self.faces.append([(v0, ti, ni), (v0 + 1, ti, ni), (v0 + 2, ti, ni)])

    def add_poly_outward(self, pts_unity: List[Tuple[float, float, float]], outward_hint_unity: Tuple[float, float, float], swatch: str):
        """Adds a convex polygon in Unity space guaranteed to face along outward_hint_unity!"""
        if len(pts_unity) < 3:
            return
        # Convert to OBJ space (-ux, uy, uz) and outward hint (-hx, hy, hz)
        ob = [(-p[0], p[1], p[2]) for p in pts_unity]
        oh = (-outward_hint_unity[0], outward_hint_unity[1], outward_hint_unity[2])
        e1 = (ob[1][0] - ob[0][0], ob[1][1] - ob[0][1], ob[1][2] - ob[0][2])
        e2 = (ob[2][0] - ob[0][0], ob[2][1] - ob[0][1], ob[2][2] - ob[0][2])
        n = (e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0])
        if n[0] * oh[0] + n[1] * oh[1] + n[2] * oh[2] < 0.0:
            ob.reverse()
            n = (-n[0], -n[1], -n[2])
        base = len(self.verts) + 1
        self.verts.extend(ob)
        ni = self._add_norm(*n)
        ti = self._add_uv(*SWATCH_UV[swatch])
        for i in range(1, len(ob) - 1):
            self.faces.append([(base, ti, ni), (base + i, ti, ni), (base + i + 1, ti, ni)])

    @staticmethod
    def _rot_pt(p, center, rx_deg=0.0, ry_deg=0.0, rz_deg=0.0):
        x, y, z = p[0], p[1], p[2]
        if rz_deg:
            r = math.radians(rz_deg)
            c, s = math.cos(r), math.sin(r)
            x, y = x * c - y * s, x * s + y * c
        if rx_deg:
            r = math.radians(rx_deg)
            c, s = math.cos(r), math.sin(r)
            y, z = y * c - z * s, y * s + z * c
        if ry_deg:
            r = math.radians(ry_deg)
            c, s = math.cos(r), math.sin(r)
            x, z = x * c + z * s, -x * s + z * c
        return (x + center[0], y + center[1], z + center[2])

    def add_box(self, center, size, swatch: str, rot=(0.0, 0.0, 0.0), top_swatch: str = None):
        hx, hy, hz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        corners_local = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
            (-hx, -hy,  hz), (hx, -hy,  hz), (hx, hy,  hz), (-hx, hy,  hz),
        ]
        pts = [self._rot_pt(c, center, rot[0], rot[1], rot[2]) for c in corners_local]
        cx, cy, cz = center
        faces = [
            ([0, 1, 2, 3], swatch),                  # -Z
            ([4, 5, 6, 7], swatch),                  # +Z
            ([0, 4, 7, 3], swatch),                  # -X
            ([1, 5, 6, 2], swatch),                  # +X
            ([3, 2, 6, 7], top_swatch or swatch),    # +Y
            ([0, 1, 5, 4], swatch),                  # -Y
        ]
        for idxs, sw in faces:
            poly = [pts[i] for i in idxs]
            fc = (sum(p[0] for p in poly) / 4 - cx, sum(p[1] for p in poly) / 4 - cy, sum(p[2] for p in poly) / 4 - cz)
            self.add_poly_outward(poly, fc, sw)

    def add_cylinder(self, base_center, r_bot: float, r_top: float, height: float, segs: int, swatch: str,
                     top_swatch: str = None, rot=(0.0, 0.0, 0.0), cap_bot=True, cap_top=True):
        bx, by, bz = base_center
        bot_l, top_l = [], []
        for i in range(segs):
            a = 2.0 * math.pi * i / segs
            ca, sa = math.cos(a), math.sin(a)
            bot_l.append(self._rot_pt((r_bot * ca, 0.0, r_bot * sa), base_center, rot[0], rot[1], rot[2]))
            top_l.append(self._rot_pt((r_top * ca, height, r_top * sa), base_center, rot[0], rot[1], rot[2]))
        mid = self._rot_pt((0.0, height * 0.5, 0.0), base_center, rot[0], rot[1], rot[2])
        for i in range(segs):
            j = (i + 1) % segs
            poly = [bot_l[i], bot_l[j], top_l[j], top_l[i]]
            fc = (sum(p[0] for p in poly) / 4 - mid[0], sum(p[1] for p in poly) / 4 - mid[1], sum(p[2] for p in poly) / 4 - mid[2])
            self.add_poly_outward(poly, fc, swatch)
        if cap_top and r_top > 1e-4:
            up = self._rot_pt((0.0, 1.0, 0.0), (0, 0, 0), rot[0], rot[1], rot[2])
            self.add_poly_outward(top_l, up, top_swatch or swatch)
        if cap_bot and r_bot > 1e-4:
            dn = self._rot_pt((0.0, -1.0, 0.0), (0, 0, 0), rot[0], rot[1], rot[2])
            self.add_poly_outward(bot_l, dn, swatch)

    def add_cone(self, base_center, radius: float, height: float, segs: int, swatch: str, rot=(0.0, 0.0, 0.0)):
        apex = self._rot_pt((0.0, height, 0.0), base_center, rot[0], rot[1], rot[2])
        ring = []
        for i in range(segs):
            a = 2.0 * math.pi * i / segs
            ring.append(self._rot_pt((radius * math.cos(a), 0.0, radius * math.sin(a)), base_center, rot[0], rot[1], rot[2]))
        mid = self._rot_pt((0.0, height * 0.25, 0.0), base_center, rot[0], rot[1], rot[2])
        for i in range(segs):
            j = (i + 1) % segs
            poly = [ring[i], ring[j], apex]
            fc = (sum(p[0] for p in poly) / 3 - mid[0], sum(p[1] for p in poly) / 3 - mid[1], sum(p[2] for p in poly) / 3 - mid[2])
            self.add_poly_outward(poly, fc, swatch)
        dn = self._rot_pt((0.0, -1.0, 0.0), (0, 0, 0), rot[0], rot[1], rot[2])
        self.add_poly_outward(ring, dn, swatch)

    def add_rock(self, center, rx: float, ry: float, rz: float, swatch: str, seed: int = 1, rings=2, segs=6):
        """Low-poly faceted boulder / ore rock / bush tuft (grounded at center.y - ry*0.65)."""
        rng = np.random.RandomState(seed)
        verts_rings = []
        cx, cy, cz = center
        top_p = (cx + rng.uniform(-0.08, 0.08) * rx, cy + ry * rng.uniform(0.88, 1.06), cz + rng.uniform(-0.08, 0.08) * rz)
        bot_p = (cx, cy - ry * 0.55, cz)
        for ri in range(rings):
            phi = math.pi * (0.28 + 0.42 * ri / max(1, rings - 1))
            y_off = math.cos(phi) * ry
            r_mult = math.sin(phi)
            ring = []
            for si in range(segs):
                a = 2.0 * math.pi * (si + 0.35 * ri) / segs
                jitter = rng.uniform(0.76, 1.18)
                ring.append((cx + math.cos(a) * rx * r_mult * jitter,
                             cy + y_off * rng.uniform(0.86, 1.12),
                             cz + math.sin(a) * rz * r_mult * jitter))
            verts_rings.append(ring)
        # Top cap
        r0 = verts_rings[0]
        for si in range(segs):
            sj = (si + 1) % segs
            poly = [r0[si], r0[sj], top_p]
            fc = (sum(p[0] for p in poly) / 3 - cx, sum(p[1] for p in poly) / 3 - cy, sum(p[2] for p in poly) / 3 - cz)
            self.add_poly_outward(poly, fc, swatch)
        # Mid bands
        for ri in range(rings - 1):
            ra, rb = verts_rings[ri], verts_rings[ri + 1]
            for si in range(segs):
                sj = (si + 1) % segs
                poly = [ra[si], ra[sj], rb[sj], rb[si]]
                fc = (sum(p[0] for p in poly) / 4 - cx, sum(p[1] for p in poly) / 4 - cy, sum(p[2] for p in poly) / 4 - cz)
                self.add_poly_outward(poly, fc, swatch)
        # Bottom cap
        rb = verts_rings[-1]
        for si in range(segs):
            sj = (si + 1) % segs
            poly = [rb[si], rb[sj], bot_p]
            fc = (sum(p[0] for p in poly) / 3 - cx, sum(p[1] for p in poly) / 3 - cy, sum(p[2] for p in poly) / 3 - cz)
            self.add_poly_outward(poly, fc, swatch)

    def add_pitched_roof(self, center_base, width: float, depth: float, ridge_h: float, swatch: str):
        cx, by, cz = center_base
        hw, hd = width * 0.5, depth * 0.5
        bl = (cx - hw, by, cz - hd)
        br = (cx + hw, by, cz - hd)
        fl = (cx - hw, by, cz + hd)
        fr = (cx + hw, by, cz + hd)
        rl = (cx - hw, by + ridge_h, cz)
        rr = (cx + hw, by + ridge_h, cz)
        self.add_poly_outward([bl, br, rr, rl], (0, 0.7, -0.7), swatch)
        self.add_poly_outward([fl, fr, rr, rl], (0, 0.7, 0.7), swatch)
        self.add_poly_outward([bl, fl, rl], (-1, 0, 0), swatch)
        self.add_poly_outward([br, fr, rr], (1, 0, 0), swatch)

    def save(self, filename: str) -> int:
        path = MODELS_DIR / filename
        lines = [f"# {self.name} — Cozy Mow Ranch V10.3 Low-Poly Asset\n", f"o {self.name}\n"]
        for v in self.verts:
            lines.append(f"v {v[0]:.4f} {v[1]:.4f} {v[2]:.4f}\n")
        for uv in self.uvs:
            lines.append(f"vt {uv[0]:.5f} {uv[1]:.5f}\n")
        for n in self.norms:
            lines.append(f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}\n")
        for f in self.faces:
            toks = " ".join(f"{vi}/{ti}/{ni}" for (vi, ti, ni) in f)
            lines.append(f"f {toks}\n")
        path.write_text("".join(lines), encoding="utf-8")
        return len(self.faces)


# ---------------------------------------------------------------------------
# 5. All 22 V10.3 Low-Poly Meshes
# ---------------------------------------------------------------------------
def build_creek_water_meander() -> int:
    b = ObjBuilder("V10_3_CreekWater_Meander")
    segs_x = 76
    x_min, x_max = -47.0, 47.0
    v_fracs = (0.0, 0.22, 0.50, 0.78, 1.0)
    y_profile = (0.082, 0.098, 0.106, 0.098, 0.082)

    rows = []
    arc_len = 0.0
    prev_p = None
    for i in range(segs_x + 1):
        t = i / segs_x
        ux = x_min + t * (x_max - x_min)
        cz = creek_center_z(ux)
        # Tangent along centerline for perpendicular cross-section!
        dx = 0.25
        dz = creek_center_z(ux + dx) - creek_center_z(ux - dx)
        tlen = math.hypot(2 * dx, dz)
        nx_p, nz_p = -dz / tlen, (2 * dx) / tlen  # perpendicular pointing roughly +Z (North)
        if prev_p is not None:
            arc_len += math.hypot(ux - prev_p[0], cz - prev_p[1])
        prev_p = (ux, cz)
        hw = creek_half_width(ux) + 0.12
        # Stepped mountain cascade elevation at far west X < -37.5!
        y_cascade = 2.6 * smoothstep_f(-37.5, -46.8, ux)
        row = []
        for vf, yp in zip(v_fracs, y_profile):
            offset = (vf * 2.0 - 1.0) * hw
            px = ux + nx_p * offset
            pz = cz + nz_p * offset
            row.append((px, yp + y_cascade, pz))
        rows.append((row, arc_len))

    total_arc = max(1.0, rows[-1][1])
    for i in range(segs_x):
        r0, a0 = rows[i]
        r1, a1 = rows[i + 1]
        u0 = (a0 / total_arc) * 28.0
        u1 = (a1 / total_arc) * 28.0
        for k in range(len(v_fracs) - 1):
            p00, p01, p11, p10 = r0[k], r0[k + 1], r1[k + 1], r1[k]
            uv00 = (u0, v_fracs[k])
            uv01 = (u0, v_fracs[k + 1])
            uv11 = (u1, v_fracs[k + 1])
            uv10 = (u1, v_fracs[k])
            # Split quad into 2 upward-facing tris
            b.add_tri(p00, p10, p11, "water_cyan", (uv00, uv10, uv11))
            b.add_tri(p00, p11, p01, "water_cyan", (uv00, uv11, uv01))
    return b.save("V10_3_CreekWater_Meander.obj")


def build_creek_banks_meander() -> int:
    b = ObjBuilder("V10_3_CreekBanks_Meander")
    # Sandy pebble edge strips + west waterfall rocks + cove pebbles
    segs = 44
    x_min, x_max = -46.5, 46.5
    rng = np.random.RandomState(77)

    for side in (-1.0, 1.0):
        inner_pts, outer_pts = [], []
        for i in range(segs + 1):
            ux = x_min + (x_max - x_min) * (i / segs)
            cz = creek_center_z(ux)
            hw = creek_half_width(ux)
            y_c = 2.6 * smoothstep_f(-37.5, -46.8, ux)
            inner_pts.append((ux, 0.04 + y_c, cz + side * (hw - 0.15)))
            outer_pts.append((ux, 0.015 + y_c, cz + side * (hw + 0.72)))
        for i in range(segs):
            poly = [inner_pts[i], inner_pts[i + 1], outer_pts[i + 1], outer_pts[i]]
            b.add_poly_outward(poly, (0.0, 1.0, 0.0), "sand_bank")

    # West waterfall terraced cliffs + white foam boulders at X in [-46, -37]
    for k, wx in enumerate([-45.0, -42.5, -40.0, -38.0]):
        wz = creek_center_z(wx)
        yc = 2.6 * smoothstep_f(-37.5, -46.8, wx)
        b.add_rock((wx, yc + 0.9, wz - 3.3), 1.9, 1.7, 1.7, "stone_mid", seed=10 + k, rings=2, segs=5)
        b.add_rock((wx, yc + 1.0, wz + 3.4), 2.1, 1.9, 1.8, "stone_dark", seed=20 + k, rings=2, segs=5)
        b.add_rock((wx + 0.5, yc + 0.18, wz + rng.uniform(-0.8, 0.8)), 0.85, 0.35, 0.95, "water_foam", seed=30 + k, rings=1, segs=5)

    # Smooth decorative shoreline pebbles around central cove & east harbor
    pebble_xs = [-30.0, -24.0, -17.5, -6.2, -3.5, 1.2, 6.8, 16.5, 23.0, 29.5]
    for k, px in enumerate(pebble_xs):
        cz = creek_center_z(px)
        hw = creek_half_width(px)
        side = -1.0 if k % 2 == 0 else 1.0
        b.add_rock((px, 0.22, cz + side * (hw + 0.45)), 0.52, 0.32, 0.44,
                   "pebble_warm" if k % 2 == 0 else "stone_light", seed=40 + k, rings=1, segs=5)
    return b.save("V10_3_CreekBanks_Meander.obj")


def build_scaffold() -> int:
    b = ObjBuilder("V10_3_BuildScaffold")
    # Compact reusable 3.4m x 2.8m x 2.6m wooden construction scaffold
    hw, hd, h = 1.65, 1.30, 2.45
    # Ground dirt pad & perimeter timber sill
    b.add_box((0, 0.04, 0), (3.5, 0.08, 2.8), "sand_bank")
    # 4 vertical corner posts
    for sx in (-hw, hw):
        for sz in (-hd, hd):
            b.add_box((sx, h * 0.5, sz), (0.18, h, 0.18), "wood_dark")
            b.add_box((sx, h + 0.06, sz), (0.24, 0.12, 0.24), "hazard_orange")
    # Horizontal ledger rails at mid & upper deck
    for ry in (1.15, 2.15):
        b.add_box((0, ry, -hd), (3.45, 0.14, 0.14), "wood_warm")
        b.add_box((0, ry,  hd), (3.45, 0.14, 0.14), "wood_warm")
        b.add_box((-hw, ry, 0), (0.14, 0.14, 2.75), "wood_warm")
        b.add_box(( hw, ry, 0), (0.14, 0.14, 2.75), "wood_warm")
    # Diagonal X-braces on front & back
    b.add_box((0, 1.15, -hd - 0.06), (3.1, 0.10, 0.08), "wood_light", rot=(0, 0, 32))
    b.add_box((0, 1.15, -hd - 0.06), (3.1, 0.10, 0.08), "wood_light", rot=(0, 0, -32))
    # Upper work deck planks
    for i in range(4):
        b.add_box((0, 2.24, -0.78 + i * 0.52), (3.35, 0.09, 0.42), "wood_plank")
    # Tilted wooden ladder leaning on south side
    for lx in (-0.32, 0.32):
        b.add_box((lx, 1.12, -hd - 0.35), (0.09, 2.45, 0.09), "wood_dark", rot=(16, 0, 0))
    for r in range(5):
        ry = 0.35 + r * 0.42
        rz = -hd - 0.55 + r * 0.12
        b.add_box((0, ry, rz), (0.68, 0.07, 0.08), "wood_light")
    # Stacked lumber & crate underneath
    b.add_box((-0.65, 0.22, 0.25), (1.35, 0.32, 0.55), "wood_plank")
    b.add_box((0.75, 0.35, 0.20), (0.68, 0.62, 0.68), "wood_warm", top_swatch="wood_light")
    return b.save("V10_3_BuildScaffold.obj")


def build_brick_kiln() -> int:
    b = ObjBuilder("V10_3_BrickKiln")
    # Stone plinth + domed terracotta kiln + tall chimney + glowing arched fire mouth + stacked bricks & clay pots
    b.add_box((0, 0.10, 0), (3.4, 0.20, 2.9), "stone_mid")
    b.add_cylinder((-0.25, 0.20, 0.05), 1.32, 1.15, 1.35, 8, "brick_red")
    b.add_cylinder((-0.25, 1.55, 0.05), 1.15, 0.55, 0.85, 8, "brick_dark", top_swatch="brick_red")
    # Tall brick chimney
    b.add_cylinder((-0.25, 2.25, 0.20), 0.38, 0.30, 1.45, 6, "brick_red", top_swatch="coal_black")
    b.add_cylinder((-0.25, 3.60, 0.20), 0.36, 0.36, 0.16, 6, "stone_dark")
    # Firebox arch facing South (-Z)
    b.add_box((-0.25, 0.72, -1.18), (1.05, 1.05, 0.52), "stone_dark")
    b.add_box((-0.25, 0.62, -1.42), (0.68, 0.72, 0.12), "ember_orange")
    b.add_box((-0.25, 0.45, -1.45), (0.50, 0.32, 0.12), "ember_gold")
    # Stacked red bricks on right
    for row in range(3):
        b.add_box((1.22, 0.32 + row * 0.24, -0.35), (0.76, 0.20, 0.48), "brick_red" if row % 2 == 0 else "brick_dark")
    # Two clay pots on left
    b.add_cylinder((1.25, 0.20, 0.62), 0.24, 0.32, 0.42, 7, "clay_pot", top_swatch="clay_warm")
    b.add_cylinder((1.25, 0.62, 0.62), 0.32, 0.20, 0.18, 7, "clay_pot", top_swatch="coal_black")
    return b.save("V10_3_BrickKiln.obj")


def build_iron_smelter() -> int:
    b = ObjBuilder("V10_3_IronSmelter")
    # Stone blast furnace + iron hoops + molten glow + coal pile + steel ingot rack
    b.add_box((0, 0.10, 0), (3.2, 0.20, 2.8), "stone_dark")
    b.add_cylinder((-0.2, 0.20, 0.1), 1.18, 0.88, 1.75, 7, "stone_mid")
    b.add_cylinder((-0.2, 1.95, 0.1), 0.88, 0.56, 1.15, 7, "stone_dark", top_swatch="ember_orange")
    # Iron binding rings
    b.add_cylinder((-0.2, 0.85, 0.1), 1.10, 1.06, 0.16, 7, "iron_dark")
    b.add_cylinder((-0.2, 1.65, 0.1), 0.94, 0.90, 0.16, 7, "iron_dark")
    # Glowing crucible spout facing South
    b.add_box((-0.2, 0.62, -1.05), (0.95, 0.86, 0.45), "iron_dark")
    b.add_box((-0.2, 0.54, -1.26), (0.60, 0.58, 0.10), "ember_gold")
    # Coal heap left + Steel ingots right
    b.add_rock((-1.25, 0.45, -0.45), 0.55, 0.42, 0.52, "coal_black", seed=5, rings=1, segs=5)
    for k in range(3):
        b.add_box((1.05, 0.28 + k * 0.16, -0.35), (0.62, 0.14, 0.24), "steel_bright")
        b.add_box((1.05, 0.28 + k * 0.16,  0.02), (0.62, 0.14, 0.24), "iron_mid")
    return b.save("V10_3_IronSmelter.obj")


def build_rope_workshop() -> int:
    b = ObjBuilder("V10_3_RopeWorkshop")
    # Timber workbench + spoked twisting wheel + coiled rope reels + reed bundle
    b.add_box((0, 0.08, 0), (3.1, 0.16, 2.3), "wood_dark")
    # Workbench legs & top
    for sx in (-1.1, 1.1):
        for sz in (-0.65, 0.65):
            b.add_box((sx, 0.52, sz), (0.16, 0.88, 0.16), "wood_dark")
    b.add_box((0, 0.98, 0), (2.55, 0.14, 1.55), "wood_plank")
    # Overhead rope-twisting gantry + spoked wheel
    b.add_box((-1.1, 1.68, 0), (0.16, 1.4, 0.16), "wood_warm")
    b.add_box(( 1.1, 1.68, 0), (0.16, 1.4, 0.16), "wood_warm")
    b.add_box((0, 2.32, 0), (2.45, 0.14, 0.18), "wood_warm")
    b.add_cylinder((0.88, 1.55, 0.0), 0.55, 0.55, 0.16, 8, "wood_light", rot=(0, 0, 90))
    # Coiled rope spool on bench + floor reels
    b.add_cylinder((-0.35, 1.05, 0.0), 0.36, 0.36, 0.42, 8, "rope_tan", top_swatch="wood_dark")
    b.add_cylinder((-1.15, 0.16, -0.75), 0.34, 0.34, 0.36, 7, "rope_tan")
    b.add_cylinder(( 0.95, 0.16, -0.78), 0.32, 0.32, 0.45, 7, "reed_stalk", top_swatch="reed_head")
    return b.save("V10_3_RopeWorkshop.obj")


def build_jam_oil_mill() -> int:
    b = ObjBuilder("V10_3_JamOilMill")
    # Open-air stone press + copper boiling cauldron + shaded awning + berry jam jars & golden oil rack
    b.add_box((0, 0.10, 0), (3.8, 0.20, 2.8), "stone_light")
    # 4 pavilion posts + pitched terracotta awning
    for sx in (-1.65, 1.65):
        for sz in (-1.15, 1.15):
            b.add_box((sx, 1.35, sz), (0.18, 2.35, 0.18), "wood_dark")
    b.add_pitched_roof((0, 2.48, 0), 4.1, 2.8, 0.95, "awning_teal")
    # Left: Stone oil screw press
    b.add_cylinder((-0.95, 0.20, 0.05), 0.66, 0.62, 0.78, 8, "stone_mid")
    b.add_cylinder((-0.95, 0.98, 0.05), 0.14, 0.14, 0.95, 6, "iron_dark")
    b.add_box((-0.95, 1.78, 0.05), (1.15, 0.12, 0.12), "wood_warm")
    # Right: Copper jam kettle over glowing hearth
    b.add_cylinder((0.88, 0.20, 0.05), 0.62, 0.58, 0.52, 8, "brick_red")
    b.add_box((0.88, 0.42, -0.56), (0.42, 0.30, 0.10), "ember_orange")
    b.add_cylinder((0.88, 0.72, 0.05), 0.56, 0.64, 0.48, 8, "copper_ore", top_swatch="berry_red")
    # Front display shelf with berry jam & golden oil bottles
    b.add_box((0.0, 0.58, -1.05), (1.45, 0.14, 0.48), "wood_plank")
    b.add_cylinder((-0.42, 0.65, -1.05), 0.15, 0.14, 0.34, 6, "berry_red", top_swatch="awning_cream")
    b.add_cylinder(( 0.00, 0.65, -1.05), 0.15, 0.14, 0.34, 6, "berry_purple", top_swatch="awning_cream")
    b.add_cylinder(( 0.42, 0.65, -1.05), 0.15, 0.10, 0.40, 6, "honey_gold", top_swatch="wood_dark")
    return b.save("V10_3_JamOilMill.obj")


def build_fishing_dock() -> int:
    b = ObjBuilder("V10_3_FishingDock")
    # Cozy timber pier extending North (+Z) out into the central pebble cove
    for sx in (-1.35, 1.35):
        for sz in (-0.85, 0.65, 1.85):
            b.add_cylinder((sx, 0.0, sz), 0.14, 0.13, 0.95, 6, "wood_bark")
    # Timber decking planks
    for i in range(7):
        b.add_box((0, 0.52, -1.05 + i * 0.52), (3.1, 0.10, 0.44), "wood_plank" if i % 2 == 0 else "wood_warm")
    # Low side rail on left + fish crate + angled fishing pole
    b.add_box((-1.42, 0.98, 0.45), (0.12, 0.12, 2.95), "wood_dark")
    b.add_box((1.05, 0.80, -0.35), (0.72, 0.46, 0.55), "wood_light", top_swatch="fish_silver")
    b.add_cylinder((-0.95, 0.65, 1.65), 0.05, 0.03, 2.1, 5, "wood_light", rot=(58, 0, -10))
    return b.save("V10_3_FishingDock.obj")


def build_boat_pier() -> int:
    b = ObjBuilder("V10_3_BoatPier")
    # Larger East Harbor Timber Pier (5.2m x 3.2m) + wooden crane + harbor lantern post
    for sx in (-2.2, 0.0, 2.2):
        for sz in (-1.2, 1.2):
            b.add_cylinder((sx, 0.0, sz), 0.18, 0.16, 1.10, 6, "wood_bark")
    for i in range(9):
        b.add_box((-2.24 + i * 0.56, 0.58, 0.0), (0.48, 0.12, 3.15), "wood_plank" if i % 2 == 0 else "wood_warm")
    # Mooring bollards & coiled rope
    b.add_cylinder((2.25, 0.64, -1.15), 0.18, 0.18, 0.42, 6, "iron_dark")
    b.add_cylinder((2.25, 0.64,  1.15), 0.18, 0.18, 0.42, 6, "iron_dark")
    b.add_cylinder((1.45, 0.64,  0.95), 0.34, 0.34, 0.24, 7, "rope_tan")
    # Wooden loading crane arm & lantern
    b.add_box((-1.85, 1.85, 1.15), (0.24, 2.55, 0.24), "wood_dark")
    b.add_box((-1.15, 2.85, 1.15), (1.85, 0.18, 0.18), "wood_warm", rot=(0, 0, 14))
    b.add_box((-0.35, 2.45, 1.15), (0.34, 0.42, 0.34), "lantern_glow")
    return b.save("V10_3_BoatPier.obj")


def build_hub_loader() -> int:
    b = ObjBuilder("V10_3_HubLoader")
    # Reusable Supply Depot / Coal Loading Platform (3.6m x 2.6m)
    b.add_box((0, 0.22, 0), (3.6, 0.44, 2.5), "stone_mid")
    b.add_box((0, 0.48, 0), (3.4, 0.10, 2.3), "wood_plank")
    # Hopper funnel & chute
    b.add_cylinder((-0.65, 0.52, 0.15), 0.55, 1.05, 1.35, 6, "iron_dark", top_swatch="coal_black")
    b.add_box((0.25, 1.25, 0.15), (1.15, 0.22, 0.65), "iron_mid", rot=(0, 0, -24))
    # Supply crates & timber awning on right
    b.add_box((1.05, 0.85, -0.35), (0.80, 0.68, 0.72), "wood_light")
    b.add_box((1.05, 0.80,  0.48), (0.68, 0.58, 0.64), "canvas_tan")
    b.add_box((1.05, 1.48, -0.35), (0.58, 0.54, 0.56), "wood_warm")
    return b.save("V10_3_HubLoader.obj")


def build_subway_entrance() -> int:
    b = ObjBuilder("V10_3_SubwayEntrance")
    # Cozy brick & teal-canopy Town Metro Entrance + "Under Construction" timber barricade
    b.add_box((0, 0.12, 0), (5.2, 0.24, 3.4), "stone_light")
    # Side brick parapet walls
    b.add_box((-2.15, 0.85, 0.25), (0.45, 1.35, 2.75), "brick_red", top_swatch="stone_light")
    b.add_box(( 2.15, 0.85, 0.25), (0.45, 1.35, 2.75), "brick_red", top_swatch="stone_light")
    b.add_box((0.0, 1.15, 1.42), (4.75, 1.95, 0.45), "brick_dark", top_swatch="stone_light")
    # Descending dark stairs opening
    for s in range(4):
        b.add_box((0.0, 0.22 - s * 0.04, -0.45 + s * 0.42), (3.85, 0.14, 0.36), "stone_slate")
    # Arched teal metro canopy & glowing "M" sign header
    for sx in (-2.05, 2.05):
        b.add_box((sx, 2.15, -0.95), (0.20, 1.55, 0.20), "iron_dark")
        b.add_box((sx, 2.15,  1.25), (0.20, 1.55, 0.20), "iron_dark")
    b.add_pitched_roof((0, 2.82, 0.15), 4.95, 2.95, 0.85, "awning_teal")
    b.add_box((0, 2.72, -1.32), (2.45, 0.56, 0.18), "awning_blue")
    b.add_box((0, 2.72, -1.42), (1.95, 0.32, 0.06), "lantern_glow")
    # Front construction barricade sawhorse (orange/cream)
    b.add_box((0, 0.72, -1.45), (2.85, 0.26, 0.12), "hazard_orange")
    b.add_box((-1.15, 0.48, -1.45), (0.14, 0.78, 0.14), "wood_dark")
    b.add_box(( 1.15, 0.48, -1.45), (0.14, 0.78, 0.14), "wood_dark")
    return b.save("V10_3_SubwayEntrance.obj")


def build_cargo_cart() -> int:
    b = ObjBuilder("V10_3_CargoCart")
    # Cozy 4-wheel town merchant cargo wagon + arched canvas canopy + crates + order noticeboard
    for sx in (-1.35, 1.35):
        for sz in (-0.98, 0.98):
            b.add_cylinder((sx, 0.48, sz), 0.48, 0.48, 0.16, 8, "wood_dark", rot=(90, 0, 0))
            b.add_cylinder((sx, 0.48, sz), 0.22, 0.22, 0.20, 6, "iron_mid", rot=(90, 0, 0))
    # Wagon bed & slatted rails
    b.add_box((0, 0.62, 0), (3.45, 0.22, 1.85), "wood_warm")
    b.add_box((0, 1.05,  0.88), (3.40, 0.68, 0.12), "wood_plank")
    b.add_box((0, 1.05, -0.88), (3.40, 0.68, 0.12), "wood_plank")
    b.add_box((-1.66, 1.05, 0), (0.12, 0.68, 1.82), "wood_plank")
    # Arched canvas top over rear half
    b.add_pitched_roof((-0.45, 1.38, 0), 2.35, 1.88, 0.95, "canvas_tan")
    # Cargo crates & sacks in front
    b.add_box((1.05, 1.02, -0.35), (0.72, 0.58, 0.68), "wood_light")
    b.add_box((1.05, 1.00,  0.38), (0.68, 0.54, 0.62), "awning_cream")
    # Pull shafts facing East (+X)
    b.add_box((2.25, 0.62, -0.45), (1.35, 0.10, 0.10), "wood_dark")
    b.add_box((2.25, 0.62,  0.45), (1.35, 0.10, 0.10), "wood_dark")
    return b.save("V10_3_CargoCart.obj")


def build_quarry_ore_node() -> int:
    b = ObjBuilder("V10_3_QuarryOreNode")
    b.add_rock((0.0, 0.62, 0.0), 1.05, 0.85, 0.95, "stone_mid", seed=101, rings=2, segs=6)
    b.add_rock((-0.62, 0.40, 0.42), 0.62, 0.52, 0.58, "stone_dark", seed=102, rings=1, segs=5)
    # Gleaming copper/iron ore crystals embedded in rock
    b.add_rock((0.35, 0.86, -0.38), 0.34, 0.36, 0.32, "copper_ore", seed=103, rings=1, segs=5)
    b.add_rock((-0.28, 0.78, 0.32), 0.28, 0.32, 0.28, "copper_shine", seed=104, rings=1, segs=5)
    b.add_rock((0.48, 0.46, 0.38), 0.30, 0.26, 0.28, "steel_bright", seed=105, rings=1, segs=5)
    return b.save("V10_3_QuarryOreNode.obj")


def build_coal_node() -> int:
    b = ObjBuilder("V10_3_CoalNode")
    b.add_rock((0.0, 0.55, 0.0), 0.95, 0.78, 0.88, "coal_black", seed=201, rings=2, segs=6)
    b.add_rock((0.58, 0.38, -0.32), 0.58, 0.48, 0.52, "coal_shine", seed=202, rings=1, segs=5)
    b.add_rock((-0.52, 0.36, 0.36), 0.52, 0.44, 0.48, "stone_slate", seed=203, rings=1, segs=5)
    return b.save("V10_3_CoalNode.obj")


def build_red_clay_pit() -> int:
    b = ObjBuilder("V10_3_RedClayPit")
    b.add_rock((0.0, 0.32, 0.0), 1.35, 0.45, 1.15, "clay_warm", seed=301, rings=1, segs=7)
    b.add_rock((-0.45, 0.48, 0.28), 0.72, 0.42, 0.64, "brick_red", seed=302, rings=1, segs=6)
    b.add_rock((0.52, 0.42, -0.32), 0.64, 0.38, 0.56, "clay_pot", seed=303, rings=1, segs=5)
    # Wooden shovel stuck in clay mound
    b.add_cylinder((0.18, 0.42, 0.15), 0.05, 0.05, 1.15, 5, "wood_light", rot=(14, 0, -18))
    return b.save("V10_3_RedClayPit.obj")


def build_beehive_cluster() -> int:
    b = ObjBuilder("V10_3_BeehiveCluster")
    # 2 pastel wooden Langstroth beehives + straw skep + wildflower patch
    for idx, (hx, hz, yaw) in enumerate([(-0.52, 0.0, 12), (0.52, 0.18, -14)]):
        b.add_box((hx, 0.18, hz), (0.68, 0.36, 0.68), "wood_dark", rot=(0, yaw, 0))
        b.add_box((hx, 0.62, hz), (0.64, 0.52, 0.64), "honey_gold" if idx == 0 else "wax_cream", rot=(0, yaw, 0))
        b.add_pitched_roof((hx, 0.88, hz), 0.78, 0.78, 0.26, "awning_teal" if idx == 0 else "brick_red")
    # Flower tufts
    for k, (fx, fz, sw) in enumerate([(-0.85, -0.62, "flower_pink"), (0.05, -0.68, "sunflower_yel"), (0.85, -0.52, "flower_blue")]):
        b.add_rock((fx, 0.22, fz), 0.34, 0.26, 0.32, "leaf_bright", seed=400 + k, rings=1, segs=5)
        b.add_rock((fx, 0.42, fz), 0.16, 0.14, 0.16, sw, seed=410 + k, rings=1, segs=4)
    return b.save("V10_3_BeehiveCluster.obj")


def build_reed_cluster() -> int:
    b = ObjBuilder("V10_3_ReedCluster")
    # Cluster of graceful marsh reeds with brown cattails
    stalks = [
        (-0.42, -0.20, 1.35, 8, -6), (-0.15, 0.28, 1.55, -6, 9), (0.18, -0.25, 1.48, 7, 8),
        (0.45, 0.18, 1.28, -9, -7), (0.0, 0.0, 1.65, 3, -4), (-0.32, 0.35, 1.22, 10, 5),
    ]
    for sx, sz, h, rx, rz in stalks:
        b.add_cylinder((sx, 0.0, sz), 0.06, 0.04, h, 5, "reed_stalk", rot=(rx, 0, rz))
        # Cattail head near top
        b.add_cylinder((sx, h * 0.72, sz), 0.10, 0.09, 0.34, 5, "reed_head", rot=(rx, 0, rz))
    return b.save("V10_3_ReedCluster.obj")


def build_bamboo_cluster() -> int:
    b = ObjBuilder("V10_3_BambooCluster")
    # Tall segmented vibrant green bamboo stalks + top leaf tufts
    stalks = [(-0.45, -0.25, 3.4, 4, -5), (0.05, 0.10, 4.1, -3, 4), (0.48, -0.18, 3.6, 5, 6), (-0.18, 0.42, 3.1, -5, -4)]
    for k, (sx, sz, h, rx, rz) in enumerate(stalks):
        b.add_cylinder((sx, 0.0, sz), 0.12, 0.09, h, 6, "bamboo_bright", top_swatch="bamboo_node", rot=(rx, 0, rz))
        b.add_rock((sx, h - 0.25, sz), 0.65, 0.42, 0.58, "leaf_bright", seed=500 + k, rings=1, segs=5)
    return b.save("V10_3_BambooCluster.obj")


def build_cotton_cluster() -> int:
    b = ObjBuilder("V10_3_CottonCluster")
    b.add_rock((0.0, 0.36, 0.0), 0.72, 0.44, 0.68, "leaf_mid", seed=601, rings=1, segs=6)
    bolls = [(-0.34, 0.64, -0.20), (0.32, 0.68, -0.15), (0.0, 0.74, 0.28), (-0.15, 0.66, 0.05), (0.28, 0.58, 0.32)]
    for k, pos in enumerate(bolls):
        b.add_rock(pos, 0.22, 0.20, 0.22, "cotton_white", seed=610 + k, rings=1, segs=5)
    return b.save("V10_3_CottonCluster.obj")


def build_berry_bush() -> int:
    b = ObjBuilder("V10_3_BerryBush")
    b.add_rock((0.0, 0.48, 0.0), 0.82, 0.62, 0.78, "leaf_dark", seed=701, rings=2, segs=6)
    b.add_rock((0.46, 0.38, 0.28), 0.48, 0.42, 0.46, "leaf_mid", seed=702, rings=1, segs=5)
    berries = [(-0.38, 0.72, -0.35), (0.25, 0.82, -0.25), (0.45, 0.62, 0.22), (-0.18, 0.76, 0.42), (0.05, 0.94, 0.05)]
    for k, pos in enumerate(berries):
        b.add_rock(pos, 0.14, 0.14, 0.14, "berry_purple" if k % 2 == 0 else "berry_red", seed=710 + k, rings=1, segs=4)
    return b.save("V10_3_BerryBush.obj")


def build_hill_mound() -> int:
    b = ObjBuilder("V10_3_HillMound")
    # Organic multi-crest rolling valley hill ridge (~14m wide x 4.5m tall x 8m deep) for 96m outer horizon
    b.add_rock((0.0, 1.4, 0.0), 7.2, 3.6, 4.4, "hill_meadow", seed=801, rings=2, segs=8)
    b.add_rock((-4.6, 0.9, 0.8), 4.8, 2.5, 3.4, "hill_mid", seed=802, rings=2, segs=7)
    b.add_rock(( 4.8, 1.0, -0.5), 5.0, 2.7, 3.5, "hill_forest", seed=803, rings=2, segs=7)
    return b.save("V10_3_HillMound.obj")


def build_stone_embankment() -> int:
    b = ObjBuilder("V10_3_StoneEmbankment")
    # Stepped low-poly mountain stone retaining wall (6.0m x 1.6m x 2.0m) along curved North Railway
    b.add_box((0.0, 0.45, 0.0), (6.0, 0.90, 2.1), "stone_mid", top_swatch="stone_light")
    b.add_box((0.0, 1.15, 0.28), (5.85, 0.56, 1.45), "stone_dark", top_swatch="hill_forest")
    for k, bx in enumerate([-2.2, -0.4, 1.5, 2.6]):
        b.add_rock((bx, 0.42, -1.05), 0.75, 0.52, 0.48, "stone_light" if k % 2 == 0 else "stone_mid", seed=900 + k, rings=1, segs=5)
    return b.save("V10_3_StoneEmbankment.obj")


def main():
    build_palette_png()
    build_ground_map_96m()

    builders = [
        ("V10_3_CreekWater_Meander.obj", build_creek_water_meander),
        ("V10_3_CreekBanks_Meander.obj", build_creek_banks_meander),
        ("V10_3_BuildScaffold.obj", build_scaffold),
        ("V10_3_BrickKiln.obj", build_brick_kiln),
        ("V10_3_IronSmelter.obj", build_iron_smelter),
        ("V10_3_RopeWorkshop.obj", build_rope_workshop),
        ("V10_3_JamOilMill.obj", build_jam_oil_mill),
        ("V10_3_FishingDock.obj", build_fishing_dock),
        ("V10_3_BoatPier.obj", build_boat_pier),
        ("V10_3_HubLoader.obj", build_hub_loader),
        ("V10_3_SubwayEntrance.obj", build_subway_entrance),
        ("V10_3_CargoCart.obj", build_cargo_cart),
        ("V10_3_QuarryOreNode.obj", build_quarry_ore_node),
        ("V10_3_CoalNode.obj", build_coal_node),
        ("V10_3_RedClayPit.obj", build_red_clay_pit),
        ("V10_3_BeehiveCluster.obj", build_beehive_cluster),
        ("V10_3_ReedCluster.obj", build_reed_cluster),
        ("V10_3_BambooCluster.obj", build_bamboo_cluster),
        ("V10_3_CottonCluster.obj", build_cotton_cluster),
        ("V10_3_BerryBush.obj", build_berry_bush),
        ("V10_3_HillMound.obj", build_hill_mound),
        ("V10_3_StoneEmbankment.obj", build_stone_embankment),
    ]
    total_tris = 0
    for fname, fn in builders:
        tris = fn()
        total_tris += tris
        print(f"  [OBJ] {fname:32s} -> {tris:4d} tris")
    print(f"[DONE] Generated {len(builders)} Low-Poly .obj meshes (sum={total_tris} tris) -> {MODELS_DIR}")


if __name__ == "__main__":
    main()
