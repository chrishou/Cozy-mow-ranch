#!/usr/bin/env python3
"""
Generates V10.0 stylized sunlit hand-painted Macro Albedo ground texture:
  Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png
Exact 1:1 world mapping to PlanD_MacroTerrainPlane:
  X in [-18.0, +18.0] (width = 36.0m) -> u in [0, 1]
  Z in [-36.6, +32.0] (length = 68.6m) -> v in [0, 1] (top of PNG = +32.0 North, bottom = -36.6 South)
Matches GDD V10.0 Fig.1:
  - Organic lush sunlit meadow grass with subtle painterly fBm variation & tiny daisies
  - Zero South Street! Seamless lush meadow extending past southern perimeter
  - Organic warm sandy dirt path network connecting Shop, Wheat, Chicken, Sawmill, Blacksmith,
    Canteen, Wishing Well, Bakery, Left/Right Bridges, Clover, Loom, Sheep, Barn, Alfalfa,
    Cow, Cheese, Apple Orchard, Windmill & Top-Center Stage 2 Wooden Arch
  - Sunken sandy-turquoise creek bed exactly synced with creek_center_z(x) in build_v10_assets.py!
"""

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
OUT_PNG = REPO / "Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png"

W, H = 1024, 1920
X_MIN, X_MAX = -18.0, 18.0
Z_MIN, Z_MAX = -36.6, 32.0


def creek_center_z(x):
    return -1.25 + 0.95 * np.cos(x * 0.22) - 0.25 * np.sin(x * 0.14)


def creek_half_width(x):
    return 1.65 + 0.22 * np.sin(x * 0.31 + 0.7)


def world_to_px(x: float, z: float):
    u = (x - X_MIN) / (X_MAX - X_MIN)
    v = (z - Z_MIN) / (Z_MAX - Z_MIN)
    px = u * (W - 1)
    py = (1.0 - v) * (H - 1)
    return (px, py)


def value_noise_2d(gx, gy, seed=0):
    rng = np.random.RandomState(seed)
    ix = np.floor(gx).astype(np.int32)
    iy = np.floor(gy).astype(np.int32)
    fx = gx - ix
    fy = gy - iy
    fx = fx * fx * (3.0 - 2.0 * fx)
    fy = fy * fy * (3.0 - 2.0 * fy)

    # Hash via small periodic table
    tbl = rng.rand(256, 256).astype(np.float32)
    a = tbl[ix & 255, iy & 255]
    b = tbl[(ix + 1) & 255, iy & 255]
    c = tbl[ix & 255, (iy + 1) & 255]
    d = tbl[(ix + 1) & 255, (iy + 1) & 255]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def catmull_rom(pts, steps=24):
    if len(pts) < 2:
        return pts
    ext = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = [np.array(p, dtype=np.float64) for p in ext[i - 1:i + 3]]
        for s in range(steps):
            t = s / steps
            t2, t3 = t * t, t * t * t
            p = 0.5 * (
                (2 * p1)
                + (-p0 + p2) * t
                + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2
                + (-p0 + 3 * p1 - 3 * p2 + p3) * t3
            )
            out.append((float(p[0]), float(p[1])))
    out.append(pts[-1])
    return out


def main():
    xs = np.linspace(X_MIN, X_MAX, W, dtype=np.float32)
    zs = np.linspace(Z_MAX, Z_MIN, H, dtype=np.float32)  # top row = North (+32)
    X, Z = np.meshgrid(xs, zs)

    # 1. Painterly sunlit meadow grass base (matches Fig.1 vibrant warm olive-lime meadow)
    n1 = value_noise_2d(X * 0.14 + 5.0, Z * 0.14 + 3.0, seed=11)
    n2 = value_noise_2d(X * 0.42 + 12.0, Z * 0.42 + 8.0, seed=22)
    n3 = value_noise_2d(X * 1.35 + 1.0, Z * 1.35 + 19.0, seed=33)
    fbm = n1 * 0.55 + n2 * 0.30 + n3 * 0.15

    grass_a = np.array([154.0, 200.0, 88.0], dtype=np.float32)   # sunlit fresh meadow
    grass_b = np.array([132.0, 182.0, 72.0], dtype=np.float32)   # lush deeper green
    grass_c = np.array([172.0, 210.0, 98.0], dtype=np.float32)   # warm sunny highlight

    t_mid = np.clip((fbm - 0.25) / 0.50, 0.0, 1.0)[..., None]
    col = grass_b * (1.0 - t_mid) + grass_a * t_mid
    t_hi = np.clip((n1 * 0.7 + n2 * 0.3 - 0.58) / 0.28, 0.0, 1.0)[..., None]
    col = col * (1.0 - t_hi * 0.55) + grass_c * (t_hi * 0.55)

    # 2. Organic Dirt Path Network Mask (drawn as smooth soft-edged splines matching Fig.1!)
    path_mask_img = Image.new("L", (W, H), 0)
    draw = ImageDraw.Draw(path_mask_img)

    def draw_spline(world_pts, width_m=2.15):
        pts = [world_to_px(x, z) for x, z in catmull_rom(world_pts, steps=20)]
        pw = int(round(width_m * (W / (X_MAX - X_MIN))))
        draw.line(pts, fill=255, width=pw, joint="curve")
        r = pw // 2
        for px, py in pts[::4]:
            draw.ellipse((px - r, py - r, px + r, py + r), fill=255)

    def draw_plaza(cx, cz, rx_m, rz_m):
        x0, y0 = world_to_px(cx - rx_m, cz + rz_m)
        x1, y1 = world_to_px(cx + rx_m, cz - rz_m)
        draw.ellipse((x0, y0, x1, y1), fill=255)

    # South Shop Hub & Front Forecourt
    draw_plaza(0.0, -23.0, 5.2, 3.2)
    draw_plaza(0.0, -15.2, 3.4, 2.2)

    # South-West loop: Shop -> Wheat pallet -> Left path -> Sawmill -> Blacksmith -> Left Bridge
    draw_spline([(-3.5, -23.5), (-6.4, -21.0), (-6.2, -16.8), (-4.2, -14.8), (0.0, -14.2)], width_m=2.1)
    draw_spline([(-4.2, -14.8), (-7.8, -12.6), (-11.8, -12.4), (-12.5, -10.8)], width_m=1.9)
    draw_spline([(-7.8, -12.6), (-7.8, -9.0), (-7.8, -4.0)], width_m=2.1)
    draw_spline([(-7.8, -12.6), (-5.2, -12.8), (0.0, -14.0)], width_m=1.9)

    # South-East loop: Shop -> Cash/Chicken pallet -> Well -> Bakery -> Right Bridge
    draw_spline([(3.5, -23.5), (6.8, -21.2), (6.8, -16.6), (4.6, -14.8), (0.0, -14.2)], width_m=2.1)
    draw_spline([(4.6, -14.8), (7.6, -12.8), (11.8, -12.6), (12.6, -11.4)], width_m=1.9)
    draw_spline([(7.6, -12.8), (7.8, -9.2), (7.8, -4.4)], width_m=2.1)
    draw_spline([(7.6, -12.8), (4.0, -13.6), (0.0, -14.0)], width_m=1.9)

    # Canteen front apron & south link
    draw_plaza(0.0, -10.4, 3.3, 2.6)
    draw_spline([(0.0, -14.2), (0.0, -17.5), (0.0, -20.5)], width_m=2.2)
    # Waterwheel spur
    draw_spline([(7.6, -6.5), (5.0, -5.2), (3.6, -4.4)], width_m=1.6)

    # North Bank — Left Bridge -> Central Hub -> Loom -> Sheep -> Red Barn
    draw_spline([(-7.8, 1.5), (-7.6, 5.8), (-5.5, 8.8), (0.0, 9.6)], width_m=2.2)
    draw_spline([(-5.5, 8.8), (-7.6, 11.4), (-7.6, 15.2), (-8.8, 18.8), (-12.2, 19.6)], width_m=2.0)
    draw_spline([(-7.6, 15.2), (-4.5, 15.2), (-2.8, 13.0), (-2.8, 10.2)], width_m=1.9)

    # North Bank — Right Bridge -> Apple -> Central Hub -> Cheese -> Cow -> Windmill
    draw_spline([(7.8, 1.0), (7.8, 5.6), (6.4, 8.8), (0.0, 9.6)], width_m=2.2)
    draw_spline([(6.4, 8.8), (8.4, 11.8), (8.4, 15.6), (10.5, 15.6)], width_m=1.9)
    draw_spline([(8.4, 11.8), (11.8, 10.8), (12.6, 12.2)], width_m=1.8)
    draw_spline([(10.5, 15.6), (13.6, 20.5), (14.6, 23.8)], width_m=1.5)

    # North Central Trunk -> Top-Center Stage 2 Wooden Arch!
    draw_spline([(0.0, 9.6), (0.0, 16.5), (0.0, 23.0), (0.0, 31.8)], width_m=2.3)

    # Soft organic blur + noise erosion on path edge so dirt looks hand-painted!
    path_blur = path_mask_img.filter(ImageFilter.GaussianBlur(radius=9))
    pm = np.array(path_blur, dtype=np.float32) / 255.0
    edge_warp = (n2 * 0.65 + n3 * 0.35 - 0.5) * 0.38
    dirt_mask = np.clip((pm + edge_warp - 0.34) / 0.24, 0.0, 1.0)

    dirt_a = np.array([216.0, 178.0, 116.0], dtype=np.float32)  # warm sandy cream dirt
    dirt_b = np.array([196.0, 154.0, 96.0], dtype=np.float32)   # deeper ochre dirt
    dt = np.clip(n2 * 0.6 + n3 * 0.4, 0.0, 1.0)[..., None]
    dirt_col = dirt_b * (1.0 - dt) + dirt_a * dt
    col = col * (1.0 - dirt_mask[..., None]) + dirt_col * dirt_mask[..., None]

    # 3. Creek riverbed & sandy shoreline underlay (exact match to build_v10_assets.py!)
    cz = creek_center_z(X)
    hw = creek_half_width(X)
    dist_creek = np.abs(Z - cz)
    # Sandy shore band outside water edge
    shore_mask = np.clip(1.0 - (dist_creek - hw) / 0.85, 0.0, 1.0) * np.clip((dist_creek - (hw - 0.25)) / 0.35, 0.0, 1.0)
    shore_col = np.array([196.0, 162.0, 108.0], dtype=np.float32)
    col = col * (1.0 - shore_mask[..., None] * 0.78) + shore_col * (shore_mask[..., None] * 0.78)
    # Riverbed deep turquoise underlay (so even seam edges never show green grass!)
    water_under = np.clip(1.0 - (dist_creek - (hw - 0.10)) / 0.32, 0.0, 1.0)
    water_col = np.array([82.0, 176.0, 214.0], dtype=np.float32)
    col = col * (1.0 - water_under[..., None]) + water_col * water_under[..., None]

    # 4. Subtle scattered tiny meadow wildflowers (purely painterly dots on grass only!)
    rng = np.random.RandomState(2026)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), mode="RGB")
    d2 = ImageDraw.Draw(img)
    flower_cols = [(250, 246, 224), (248, 214, 92), (245, 165, 185)]
    for _ in range(360):
        fx = rng.uniform(X_MIN + 1.0, X_MAX - 1.0)
        fz = rng.uniform(Z_MIN + 2.0, Z_MAX - 1.5)
        px, py = world_to_px(fx, fz)
        ix, iy = int(px), int(py)
        if dirt_mask[iy, ix] < 0.15 and water_under[iy, ix] < 0.05 and shore_mask[iy, ix] < 0.1:
            fc = flower_cols[rng.randint(0, len(flower_cols))]
            r = rng.randint(1, 2)
            d2.ellipse((ix - r, iy - r, ix + r, iy + r), fill=fc)

    img.save(OUT_PNG, optimize=True)
    print(f"[DONE] Saved V10.0 Macro Albedo Ground Map ({W}x{H}) -> {OUT_PNG}")


if __name__ == "__main__":
    main()
