#!/usr/bin/env python3
"""
Packs all 25 V10.0 Baked Self-AO Albedo textures into 2 Shared 1024x1024 Atlases
using Blender's built-in bpy.data.images + numpy (ZERO external PIL dependency!)
and remaps each FBX mesh's UV coordinates cleanly into its exact atlas tile!
"""

from pathlib import Path
import numpy as np
import bpy

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
MODELS_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"

ENV_TILES = [
    "V10_Pallet", "V10_Crop_Wheat", "V10_Crop_Clover", "V10_Crop_Alfalfa",
    "V10_WildRockCluster", "V10_WildBush", "V10_PineTree", "V10_AppleTree",
    "V10_FenceSeg_White", "V10_FenceSeg_Wood", "V10_PadRing", "V10_SlotFrame",
    "V10_CashZone", "V10_CreekBanks", "V10_WoodBridge", "V10_Stage2Arch",
]

LANDMARK_TILES = [
    "V10_Canteen_Lv1", "V10_Canteen_Lv2", "V10_Canteen_Lv3",
    "V10_Canteen_Lv4", "V10_Blacksmith",  "V10_Sawmill",
    "V10_Waterwheel",  "V10_WishingWell", "V10_ShopShelter",
]


def load_resized_rgba(png_path: Path, size: int) -> np.ndarray:
    img = bpy.data.images.load(str(png_path))
    if img.size[0] != size or img.size[1] != size:
        img.scale(size, size)
    arr = np.empty(size * size * 4, dtype=np.float32)
    img.pixels.foreach_get(arr)
    bpy.data.images.remove(img)
    # Blender pixels are stored bottom-to-top (row 0 = bottom, row size-1 = top)
    return arr.reshape((size, size, 4))


def pack_atlas(atlas_name: str, mat_name: str, tiles: list, grid_n: int, atlas_size: int = 1024):
    tile_px = atlas_size // grid_n
    # Allocate atlas buffer (bottom-to-top rows matching Blender UV v=0..1 directly!)
    atlas_buf = np.ones((atlas_size, atlas_size, 4), dtype=np.float32) * 0.5
    atlas_buf[:, :, 3] = 1.0

    for idx, aid in enumerate(tiles):
        col = idx % grid_n
        row = idx // grid_n  # 0 = bottom row -> direct match to UV v = row / grid_n!
        src_png = MODELS_DIR / f"{aid}_Albedo.png"
        tile_arr = load_resized_rgba(src_png, tile_px)

        y0 = row * tile_px
        x0 = col * tile_px
        atlas_buf[y0:y0 + tile_px, x0:x0 + tile_px, :] = tile_arr

        # Direct 1:1 UV remap (Blender UV v=0 is bottom row, identical to numpy y0=0!)
        u0 = col / grid_n
        v0 = row / grid_n
        scale = 1.0 / grid_n
        pad = 2.0 / atlas_size
        u_start = u0 + pad
        v_start = v0 + pad
        uv_span = scale - 2.0 * pad

        fbx_path = MODELS_DIR / f"{aid}.fbx"
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(fbx_path))

        shared_mat = bpy.data.materials.new(mat_name)
        for obj in bpy.data.objects:
            if obj.type == 'MESH':
                if obj.data.uv_layers.active:
                    uv_data = obj.data.uv_layers.active.data
                    for loop_uv in uv_data:
                        loop_uv.uv.x = u_start + max(0.0, min(1.0, loop_uv.uv.x)) * uv_span
                        loop_uv.uv.y = v_start + max(0.0, min(1.0, loop_uv.uv.y)) * uv_span
                obj.data.materials.clear()
                obj.data.materials.append(shared_mat)

        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(
            filepath=str(fbx_path),
            use_selection=True,
            object_types={'MESH', 'EMPTY'},
            apply_scale_options='FBX_SCALE_ALL',
            axis_forward='-Z',
            axis_up='Y',
            use_mesh_modifiers=False,
            mesh_smooth_type='FACE',
            path_mode='AUTO',
            embed_textures=False,
        )
        print(f"[ATLAS {atlas_name}] {aid:22s} -> tile ({col},{row}) mat={mat_name}")

    # Save atlas PNG via Blender native image writer
    bpy.ops.wm.read_factory_settings(use_empty=True)
    out_img = bpy.data.images.new(name=atlas_name, width=atlas_size, height=atlas_size, alpha=False)
    out_img.colorspace_settings.name = 'sRGB'
    out_img.pixels.foreach_set(atlas_buf.ravel())
    out_png = MODELS_DIR / f"{atlas_name}_Albedo.png"
    out_img.filepath_raw = str(out_png)
    out_img.file_format = 'PNG'
    out_img.save()
    print(f"[DONE] Saved {out_png} ({atlas_size}x{atlas_size})")


def main():
    pack_atlas("V10_EnvAtlas",      "Mat_V10_EnvAtlas",      ENV_TILES,      grid_n=4, atlas_size=1024)
    pack_atlas("V10_LandmarkAtlas", "Mat_V10_LandmarkAtlas", LANDMARK_TILES, grid_n=3, atlas_size=1024)


if __name__ == "__main__":
    main()
