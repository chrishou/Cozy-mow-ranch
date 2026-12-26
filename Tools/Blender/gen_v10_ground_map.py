#!/usr/bin/env python3
"""
Generates V10.0 56.0m x 56.0m Playable + 76.0m x 76.0m Forest/Slope Buffer Macro Albedo Ground Map:
  Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png
Exact 1:1 world mapping to PlanD_MacroTerrainPlane (pos=(0,0,0), scale=(76/36, 1, 76/64)):
  X in [-38.0, +38.0] (width = 76.0m) -> u in [0, 1]
  Z in [-38.0, +38.0] (length = 76.0m) -> v in [0, 1] (top of PNG = +38.0 North, bottom = -38.0 South)
Strictly matches GDD V10.0 56.0m x 56.0m blueprint:
  - Playable ranch meadow X,Z in [-28.0, +28.0] in warm bright sunlit grass
  - Smooth transition into rich deeper valley forest border in [-38.0, +38.0]
  - Straight East-West Central Creek (width 5.0m, Z in [-2.5, +2.5], X in [-38.0, +38.0]) with sandy banks
  - Central N-S main road (4.0m), South horizontal road Z=-10.5 (3.4m), Bridge lanes X=+-11.0 (3.6m),
    North horizontal road Z=+7.5 (3.2m), working spurs to pallets & facilities
  - Pure clean green grass South of Shop (Z in [-28.0, -24.5], ZERO road!)
"""

from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
OUT_PNG = REPO / "Project/Assets/_Game/Art/Textures/Environment/T_Map_MacroAlbedo_V10.png"

W, H = 2048, 2048
X_MIN, X_MAX = -38.0, 38.0
Z_MIN, Z_MAX = -38.0, 38.0


def creek_center_z(x):
    return np.zeros_like(x) if isinstance(x, np.ndarray) else 0.0


def creek_half_width(x):
    return np.full_like(x, 2.5) if isinstance(x, np.ndarray) else 2.5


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


def main():
    xs = np.linspace(X_MIN, X_MAX, W, dtype=np.float32)
    zs = np.linspace(Z_MAX, Z_MIN, H, dtype=np.float32)  # top row = North (+38)
    X, Z = np.meshgrid(xs, zs)

    # 1. Warm bright sunlit meadow grass (matches reference video + GDD)
    n1 = value_noise_2d(X * 0.11 + 5.0, Z * 0.11 + 3.0, seed=11)
    n2 = value_noise_2d(X * 0.34 + 12.0, Z * 0.34 + 8.0, seed=22)
    n3 = value_noise_2d(X * 1.10 + 1.0, Z * 1.10 + 19.0, seed=33)
    fbm = n1 * 0.55 + n2 * 0.30 + n3 * 0.15

    grass_a = np.array([150.0, 202.0, 86.0], dtype=np.float32)   # sunlit vibrant meadow
    grass_b = np.array([128.0, 184.0, 70.0], dtype=np.float32)   # lush fresh green
    grass_c = np.array([172.0, 214.0, 98.0], dtype=np.float32)   # warm golden-green highlight

    t_mid = np.clip((fbm - 0.25) / 0.50, 0.0, 1.0)[..., None]
    col = grass_b * (1.0 - t_mid) + grass_a * t_mid
    t_hi = np.clip((n1 * 0.7 + n2 * 0.3 - 0.56) / 0.28, 0.0, 1.0)[..., None]
    col = col * (1.0 - t_hi * 0.55) + grass_c * (t_hi * 0.55)

    # Smooth forest-edge valley tint outside 56m x 56m playable boundary, feathering cleanly back into OuterMeadowSkirt at +-38m (ZERO horizon seam!)
    edge_dist = np.maximum(np.abs(X) - 27.6, np.abs(Z) - 27.6)
    forest_in = np.clip((edge_dist + (n2 - 0.5) * 1.8) / 3.2, 0.0, 1.0)
    outer_blend = np.clip((edge_dist - 6.2) / 3.8, 0.0, 1.0)
    forest_mask = (forest_in * (1.0 - outer_blend * 0.85))[..., None]
    forest_grass = np.array([108.0, 162.0, 62.0], dtype=np.float32)
    col = col * (1.0 - forest_mask * 0.65) + forest_grass * (forest_mask * 0.65)
    skirt_col = np.array([152.0, 198.0, 74.0], dtype=np.float32)
    col = col * (1.0 - (outer_blend * 0.78)[..., None]) + skirt_col * (outer_blend * 0.78)[..., None]

    # 2. Orthogonal & Clean GDD 56m x 56m Country Road Network (ZERO road South of Z=-24.5!)
    path_mask_img = Image.new("L", (W, H), 0)
    draw = ImageDraw.Draw(path_mask_img)
    px_per_m = W / (X_MAX - X_MIN)

    def draw_seg(p0, p1, width_m=3.0):
        x0, y0 = world_to_px(p0[0], p0[1])
        x1, y1 = world_to_px(p1[0], p1[1])
        pw = max(8, int(round(width_m * px_per_m)))
        draw.line([(x0, y0), (x1, y1)], fill=255, width=pw)
        r = pw // 2
        draw.ellipse((x0 - r, y0 - r, x0 + r, y0 + r), fill=255)
        draw.ellipse((x1 - r, y1 - r, x1 + r, y1 + r), fill=255)

    def draw_rect_pad(cx, cz, w_m, d_m, radius_m=1.0):
        x0, y0 = world_to_px(cx - w_m * 0.5, cz + d_m * 0.5)
        x1, y1 = world_to_px(cx + w_m * 0.5, cz - d_m * 0.5)
        rad = max(2, int(round(radius_m * px_per_m)))
        draw.rounded_rectangle((x0, y0, x1, y1), radius=rad, fill=255)

    # --- SOUTH BANK ROADS ---
    # Central N-S main road (4.0m wide): Shop north entrance (0,-18.5) -> Hero spawn (0,-16.5) -> Canteen (0,-10.5)
    draw_seg((0.0, -18.5), (0.0, -10.5), width_m=4.0)
    # Hero spawn / Shop north apron (connecting Shop to Wheat & Chicken avenues without crossing south of Z=-24.2!)
    draw_rect_pad(0.0, -16.8, 7.6, 3.2, radius_m=1.3)
    # Clean narrow path along Shop south shelf strip ONLY inside Z=[-24.2..-22.6] (keeping Z=-28..-24.5 pure grass!)
    draw_seg((-4.6, -23.3), (7.2, -23.3), width_m=1.8)
    draw_seg((7.2, -23.3), (7.2, -19.5), width_m=2.2)

    # South Bank main horizontal road (Z=-10.5, 3.4m wide): Sawmill (-20) -> Blacksmith (-10.5) -> Canteen (0) -> Well (+8.5) -> Bakery (+18.5)
    draw_seg((-20.0, -10.5), (18.5, -10.5), width_m=3.4)

    # Bridge approaches from South Bank horizontal road straight up to Left & Right Bridges (X=+-11.0, 3.6m wide)
    draw_seg((-11.0, -10.5), (-11.0, -2.8), width_m=3.6)
    draw_seg((11.0, -10.5),  (11.0, -2.8),  width_m=3.6)
    # Waterwheel side path from Right Bridge lane to Waterwheel pad (+5.2, -4.6)
    draw_seg((11.0, -4.8), (5.2, -4.8), width_m=2.2)

    # South-West connector down to Wheat pallet (-11.0, -19.5) and Hero spawn
    draw_seg((-11.0, -10.5), (-11.0, -19.5), width_m=2.8)
    draw_seg((-11.0, -16.8), (0.0, -16.8),   width_m=2.8)
    # South-East connector down to Chicken/Egg pallet (+11.0, -19.5) and Hero spawn
    draw_seg((11.0, -10.5),  (11.0, -19.5),  width_m=2.8)
    draw_seg((11.0, -16.8),  (0.0, -16.8),   width_m=2.8)
    draw_seg((11.0, -19.5),  (7.2, -19.5),   width_m=2.4)

    # --- NORTH BANK ROADS ---
    # Bridge north exits (X=+-11.0, 3.6m wide) up to North horizontal avenue (Z=+7.5)
    draw_seg((-11.0, 2.8), (-11.0, 7.5), width_m=3.6)
    draw_seg((11.0, 2.8),  (11.0, 7.5),  width_m=3.6)

    # North horizontal cross-road (Z=+7.5, 3.2m wide): X=-12.8 .. +14.2
    draw_seg((-12.8, 7.5), (14.2, 7.5), width_m=3.2)

    # Central N-S main road North (X=0, 4.0m wide): Z=+7.5 -> Stage 2 Wooden Arch (0,+25.5) -> +27.6
    draw_seg((0.0, 7.5), (0.0, 27.2), width_m=4.0)

    # North-West working avenue: Clover pallet (-12.2,+10.5) -> Wool pallet (-12.8,+17.5) -> Barn pallet (-16.2,+20.5) -> Red Barn
    draw_seg((-12.5, 7.5), (-12.5, 18.0), width_m=2.6)
    draw_seg((-12.5, 18.0), (-16.2, 20.5), width_m=2.6)
    draw_seg((-16.2, 20.5), (-19.0, 19.5), width_m=2.4)
    # Loom & Sheep feeder spur
    draw_seg((-12.5, 11.5), (-5.8, 11.5), width_m=2.4)
    draw_seg((-8.5, 11.5),  (-8.5, 15.0), width_m=2.2)

    # North-East working avenue: Apple pallet (+14,+6) -> Cheese (+15.2,+11.5) -> Milk (+13.5,+17.5) -> Cow feeder
    draw_seg((14.0, 6.0),  (14.0, 17.8), width_m=2.6)
    draw_seg((14.0, 11.5), (16.5, 11.5), width_m=2.2)
    draw_seg((14.0, 15.0), (18.0, 15.0), width_m=2.2)
    # Alfalfa pallet spur from central N-S road
    draw_seg((0.0, 15.0),  (4.4, 15.0),  width_m=2.4)

    # Crisp painterly organic edge blend
    path_blur = path_mask_img.filter(ImageFilter.GaussianBlur(radius=9))
    pm = np.array(path_blur, dtype=np.float32) / 255.0
    edge_warp = (n2 * 0.65 + n3 * 0.35 - 0.5) * 0.24
    dirt_mask = np.clip((pm + edge_warp - 0.39) / 0.20, 0.0, 1.0)

    # Ensure strictly ZERO dirt south of Z=-24.5 (pure grass south of Shop!)
    south_grass_guard = np.clip((Z - (-24.55)) / 0.35, 0.0, 1.0)
    dirt_mask *= south_grass_guard

    dirt_a = np.array([220.0, 184.0, 124.0], dtype=np.float32)  # warm sunlit sandy trail
    dirt_b = np.array([202.0, 162.0, 104.0], dtype=np.float32)  # cozy warm ochre
    dt = np.clip(n2 * 0.6 + n3 * 0.4, 0.0, 1.0)[..., None]
    dirt_col = dirt_b * (1.0 - dt) + dirt_a * dt
    col = col * (1.0 - dirt_mask[..., None]) + dirt_col * dirt_mask[..., None]

    # 3. Straight East-West Central Creek riverbed & sandy shores (width 5.0m: Z in [-2.5, +2.5], X in [-38, +38])
    cz = creek_center_z(X)
    hw = creek_half_width(X)
    dist_creek = np.abs(Z - cz)
    shore_mask = np.clip(1.0 - (dist_creek - hw) / 0.85, 0.0, 1.0) * np.clip((dist_creek - (hw - 0.22)) / 0.30, 0.0, 1.0)
    shore_col = np.array([200.0, 166.0, 112.0], dtype=np.float32)
    col = col * (1.0 - shore_mask[..., None] * 0.80) + shore_col * (shore_mask[..., None] * 0.80)
    water_under = np.clip(1.0 - (dist_creek - (hw - 0.06)) / 0.28, 0.0, 1.0)
    water_col = np.array([52.0, 154.0, 204.0], dtype=np.float32)
    col = col * (1.0 - water_under[..., None]) + water_col * water_under[..., None]

    # 4. Scattered tiny meadow wildflowers (purely painterly dots on open playable grass)
    rng = np.random.RandomState(2026)
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), mode="RGB")
    d2 = ImageDraw.Draw(img)
    flower_cols = [(252, 248, 228), (250, 218, 94), (246, 168, 188)]
    for _ in range(700):
        fx = rng.uniform(-27.2, 27.2)
        fz = rng.uniform(-27.2, 27.2)
        px, py = world_to_px(fx, fz)
        ix, iy = int(px), int(py)
        if dirt_mask[iy, ix] < 0.12 and water_under[iy, ix] < 0.05 and shore_mask[iy, ix] < 0.1:
            fc = flower_cols[rng.randint(0, len(flower_cols))]
            r = rng.randint(1, 2)
            d2.ellipse((ix - r, iy - r, ix + r, iy + r), fill=fc)

    img.save(OUT_PNG, optimize=True)
    print(f"[DONE] Saved V10.0 56m+76m Macro Albedo Ground Map ({W}x{H}) -> {OUT_PNG}")


if __name__ == "__main__":
    main()
