#!/usr/bin/env python3
"""
Generates V10.0 stylized sunlit hand-painted Macro Albedo ground texture (P0 Polished):
  Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png
Exact 1:1 world mapping to PlanD_MacroTerrainPlane:
  X in [-18.0, +18.0] (width = 36.0m) -> u in [0, 1]
  Z in [-36.6, +32.0] (length = 68.6m) -> v in [0, 1] (top of PNG = +32.0 North, bottom = -36.6 South)
Matches GDD V10.0 Fig.1:
  - Clean, lush sunlit meadow grass across both South & North banks (NO bulky brown mud blobs!)
  - Graceful slender sandy-cream country footpaths (~1.25-1.50m) matching GDD Fig.1 proportions
  - North Bank central axis flanked by pristine green meadow grass (zero giant brown mud patch!)
  - Clean green grass under Sheep Pen, Cow Pen, and Canteen Lv.1
  - Sunken sandy-turquoise creek bed exactly synced with creek_center_z(x) in build_v10_assets.py!
"""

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

    # 2. Graceful Slender Dirt Footpath Network (matches GDD Fig.1 — ZERO giant mud blobs!)
    path_mask_img = Image.new("L", (W, H), 0)
    draw = ImageDraw.Draw(path_mask_img)

    def draw_spline(world_pts, width_m=1.40):
        pts = [world_to_px(x, z) for x, z in catmull_rom(world_pts, steps=24)]
        pw = max(6, int(round(width_m * (W / (X_MAX - X_MIN)))))
        draw.line(pts, fill=255, width=pw, joint="curve")
        r = pw // 2
        for px, py in pts[::3]:
            draw.ellipse((px - r, py - r, px + r, py + r), fill=255)

    def draw_plaza(cx, cz, rx_m, rz_m):
        x0, y0 = world_to_px(cx - rx_m, cz + rz_m)
        x1, y1 = world_to_px(cx + rx_m, cz - rz_m)
        draw.ellipse((x0, y0, x1, y1), fill=255)

    # Compact South Shop Front Forecourt (under front 4 customer pads & cash zone, keeping green grass around sides!)
    draw_plaza(0.0, -23.6, 4.4, 2.0)
    # Subtle south entry stub below shop
    draw_spline([(0.0, -24.5), (0.0, -27.2)], width_m=1.45)

    # South-West slender loop: Shop -> Wheat pallet -> Junction -> Sawmill / Blacksmith -> Left Bridge
    draw_spline([(-3.6, -23.4), (-6.3, -21.2), (-6.0, -16.8), (-3.8, -14.4), (0.0, -13.8)], width_m=1.45)
    draw_spline([(-3.8, -14.4), (-7.2, -13.0), (-11.4, -12.8), (-12.5, -11.4)], width_m=1.35)
    draw_spline([(-7.2, -13.0), (-7.6, -9.2), (-7.8, -3.8)], width_m=1.45)

    # South-East slender loop: Shop -> Chicken/Cash -> Junction -> Well / Bakery -> Right Bridge
    draw_spline([(3.8, -23.4), (6.8, -21.2), (6.8, -16.8), (4.2, -14.4), (0.0, -13.8)], width_m=1.45)
    draw_spline([(4.2, -14.4), (7.5, -13.0), (11.6, -12.8), (12.6, -11.6)], width_m=1.35)
    draw_spline([(7.5, -13.0), (7.8, -9.2), (7.8, -4.2)], width_m=1.45)

    # Canteen front pad connector (NO mud blob under Canteen itself — clean meadow grass around Canteen!)
    draw_spline([(0.0, -14.2), (0.0, -12.4)], width_m=1.40)
    # Waterwheel delicate spur
    draw_spline([(7.7, -6.4), (5.2, -5.0), (3.6, -4.4)], width_m=1.15)

    # North Bank — Graceful slender Y-fork from Left & Right Bridges meeting at (0, +8.0) -> clean green grass on BOTH sides!
    draw_spline([(-7.8, 1.4), (-7.8, 4.8), (-5.8, 7.6), (0.0, 8.2)], width_m=1.40)
    draw_spline([(7.8, 1.0), (7.8, 4.6), (6.0, 7.6), (0.0, 8.2)], width_m=1.40)

    # North-West delicate trail: Left fork -> Clover pallet -> Loom/Wool -> Red Barn!
    draw_spline([(-5.8, 7.6), (-7.6, 10.6), (-7.6, 15.2), (-8.8, 18.8), (-12.2, 19.4)], width_m=1.30)
    draw_spline([(-7.6, 15.2), (-4.8, 15.2)], width_m=1.15)
    draw_spline([(-5.8, 7.6), (-3.6, 9.6), (-2.8, 10.6)], width_m=1.15)

    # North-East delicate trail: Right fork -> Apple/Alfalfa edge -> Milk/Cheese -> Cow -> Windmill
    draw_spline([(6.0, 7.6), (8.2, 11.4), (8.4, 15.4), (10.8, 15.4)], width_m=1.30)
    draw_spline([(8.2, 11.4), (11.6, 10.4), (12.6, 11.6)], width_m=1.20)
    draw_spline([(10.8, 15.4), (14.4, 19.8), (14.8, 24.0)], width_m=1.10)

    # North Central Trunk -> Top-Center Stage 2 Wooden Arch (slender 1.35m country lane, ZERO mud blob!)
    draw_spline([(0.0, 8.2), (0.0, 14.5), (0.0, 22.0), (0.0, 31.8)], width_m=1.38)

    # Crisp soft painterly edge blend (tighter radius=6 so trails stay slender & clean!)
    path_blur = path_mask_img.filter(ImageFilter.GaussianBlur(radius=6))
    pm = np.array(path_blur, dtype=np.float32) / 255.0
    edge_warp = (n2 * 0.65 + n3 * 0.35 - 0.5) * 0.28
    dirt_mask = np.clip((pm + edge_warp - 0.38) / 0.22, 0.0, 1.0)

    dirt_a = np.array([216.0, 180.0, 120.0], dtype=np.float32)  # warm sunlit sandy trail
    dirt_b = np.array([198.0, 158.0, 102.0], dtype=np.float32)  # deeper warm ochre
    dt = np.clip(n2 * 0.6 + n3 * 0.4, 0.0, 1.0)[..., None]
    dirt_col = dirt_b * (1.0 - dt) + dirt_a * dt
    col = col * (1.0 - dirt_mask[..., None]) + dirt_col * dirt_mask[..., None]

    # 3. Creek riverbed & sandy shoreline underlay (synced 1:1 with V10_CreekWater & V10_CreekBanks!)
    cz = creek_center_z(X)
    hw = creek_half_width(X)
    dist_creek = np.abs(Z - cz)
    shore_mask = np.clip(1.0 - (dist_creek - hw) / 0.80, 0.0, 1.0) * np.clip((dist_creek - (hw - 0.22)) / 0.30, 0.0, 1.0)
    shore_col = np.array([196.0, 162.0, 108.0], dtype=np.float32)
    col = col * (1.0 - shore_mask[..., None] * 0.78) + shore_col * (shore_mask[..., None] * 0.78)
    water_under = np.clip(1.0 - (dist_creek - (hw - 0.08)) / 0.30, 0.0, 1.0)
    water_col = np.array([58.0, 152.0, 198.0], dtype=np.float32)
    col = col * (1.0 - water_under[..., None]) + water_col * water_under[..., None]

    # 4. Scattered tiny meadow wildflowers (purely painterly dots on open grass only!)
    rng = np.random.RandomState(2026)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), mode="RGB")
    d2 = ImageDraw.Draw(img)
    flower_cols = [(250, 246, 224), (248, 214, 92), (245, 165, 185)]
    for _ in range(420):
        fx = rng.uniform(X_MIN + 1.0, X_MAX - 1.0)
        fz = rng.uniform(Z_MIN + 2.0, Z_MAX - 1.5)
        px, py = world_to_px(fx, fz)
        ix, iy = int(px), int(py)
        if dirt_mask[iy, ix] < 0.12 and water_under[iy, ix] < 0.05 and shore_mask[iy, ix] < 0.1:
            fc = flower_cols[rng.randint(0, len(flower_cols))]
            r = rng.randint(1, 2)
            d2.ellipse((ix - r, iy - r, ix + r, iy + r), fill=fc)

    img.save(OUT_PNG, optimize=True)
    print(f"[DONE] Saved P0 V10.0 Macro Albedo Ground Map ({W}x{H}) -> {OUT_PNG}")


if __name__ == "__main__":
    main()
