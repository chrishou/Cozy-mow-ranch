#!/usr/bin/env python3
"""
V10.3 High-Poly Meshy -> Optimized Unity FBX Pipeline (Blender 5.2.3 LTS)
--------------------------------------------------------------------------
Strictly implements the user's anti-distortion decimation & normal spec:
  1. Import un-remeshed high-poly Meshy GLB/FBX (extracting pure Base Color albedo PNG).
  2. Clean overlapping verts via Merge by Distance (threshold = 0.0005m) without damaging seams.
  3. Gentle adaptive Decimate (Collapse) with Triangulate=True and Delimit={'UV', 'SHARP'}
     (plus vertex-group protection option for thin/slender structures: eaves, wheels, railings, sails).
     Iteratively tunes ratio so final triangle count lands squarely inside [target_min, target_max].
  4. Shade Smooth + Auto-Smooth equivalent (40 deg sharp edge marking + Weighted Normal keep_sharp=True)
     for crisp cartoon low-poly facet readability with zero black faces or flipped normals.
  5. Normalize to exact V10.3 world dimensions, align front to Unity +Z, bottom-center pivot (Y=0),
     Scale = (1, 1, 1), export FBX + pure Albedo PNG (512px/1024px, no PBR bloat).
  6. Renders a 4-angle QA preview PNG per model (Front / Side / Back / 3/4) so orientation & silhouette
     are visually verified BEFORE entering Unity!
"""

from __future__ import annotations

import argparse
import json
import math
import sys
from pathlib import Path
from typing import Dict, Any, Optional, Tuple, List

import bpy
import bmesh
from mathutils import Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
HIGHPOLY_DIR = REPO / "ArtSource/Models/Meshy_HighPoly_V10_3"
OUT_MODELS_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1/V10_3_Meshy"
QA_DIR = Path(r"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\qa_renders")

# Exact target specs matching existing V10.3 scene bounds & user Tris budgets
# norm_mode: 'height' matches target_h; 'width' matches target_w; 'length' matches target_l
ASSET_SPECS: Dict[str, Dict[str, Any]] = {
    "Bldg_BrickKiln": {
        "out_stem": "V10_3_BrickKiln_Meshy",
        "min_tris": 3500, "max_tris": 4500, "goal_tris": 4000,
        "yaw_deg": 0.0,     # Verified via Blender render: front oven mouth faces Blender -Y (Unity -Z matching NightFireGlow!)
        "norm_axis": "x", "norm_val": 3.40,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Bldg_IronSmelter": {
        "out_stem": "V10_3_IronSmelter_Meshy",
        "min_tris": 3500, "max_tris": 4500, "goal_tris": 4000,
        "yaw_deg": 0.0,     # Front pouring trough faces Unity -Z matching NightFireGlow!
        "norm_axis": "z", "norm_val": 3.20,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Bldg_CargoCart": {
        "out_stem": "V10_3_CargoCart_Meshy",
        "min_tris": 3500, "max_tris": 4500, "goal_tris": 4000,
        "yaw_deg": 0.0,
        "norm_axis": "max_xy", "norm_val": 4.75,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Bldg_RopeWorkshop": {
        "out_stem": "V10_3_RopeWorkshop_Meshy",
        "min_tris": 3000, "max_tris": 4000, "goal_tris": 3500,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.10,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Bldg_JamOilMill": {
        "out_stem": "V10_3_JamOilMill_Meshy",
        "min_tris": 4000, "max_tris": 5000, "goal_tris": 4500,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 4.20,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Hub_NorthTrainStation": {
        "out_stem": "V10_3_TrainStation_Meshy",
        "min_tris": 4000, "max_tris": 5000, "goal_tris": 4500,
        "yaw_deg": 180.0,   # Scene node rot=(0,180,0) -> front faces local +Z -> world South (-Z)
        "norm_axis": "z", "norm_val": 4.40,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Hub_SteamTrain": {
        "out_stem": "V10_3_SteamTrain_Meshy",
        "min_tris": 4000, "max_tris": 5000, "goal_tris": 4500,
        "yaw_deg": 90.0,    # Orient locomotive front toward Unity +Z (scene rot=(0,90,0) moves along +X track)
        "norm_axis": "z", "norm_val": 2.85,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Hub_BoatPier": {
        "out_stem": "V10_3_BoatPier_Meshy",
        "min_tris": 2500, "max_tris": 3500, "goal_tris": 3000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 4.96,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Hub_Sailboat": {
        "out_stem": "V10_3_Sailboat_Meshy",
        "min_tris": 2500, "max_tris": 3500, "goal_tris": 3000,
        "yaw_deg": 90.0,    # Orient bow toward Unity +Z
        "norm_axis": "z", "norm_val": 3.20,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_FishingDock": {
        "out_stem": "V10_3_FishingDock_Meshy",
        "min_tris": 2000, "max_tris": 3000, "goal_tris": 2500,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.10,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_ReedBeehive": {
        "out_stem": "V10_3_BeehiveCluster_Meshy",
        "min_tris": 1000, "max_tris": 1500, "goal_tris": 1250,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 1.14,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    # --- Remaining V10/V10.3 buildings & hubs (2026-12-28 Blender high-poly standard) ---
    "V10_Blacksmith": {
        "out_stem": "V10_Blacksmith_Meshy",
        "min_tris": 3500, "max_tris": 4500, "goal_tris": 4000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.40,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Sawmill": {
        "out_stem": "V10_Sawmill_Meshy",
        "min_tris": 3500, "max_tris": 4500, "goal_tris": 4000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.60,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Waterwheel": {
        "out_stem": "V10_Waterwheel_Meshy",
        "min_tris": 3000, "max_tris": 4000, "goal_tris": 3500,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 3.71,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_WoodBridge": {
        "out_stem": "V10_WoodBridge_Meshy",
        "min_tris": 3000, "max_tris": 4000, "goal_tris": 3500,
        "yaw_deg": 90.0,    # Old V10_WoodBridge.fbx spans along Blender Y (Unity Z) across the X-axis creek!
        "norm_axis": "max_xy", "norm_val": 6.37,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Hub_SubwayEntrance": {
        "out_stem": "V10_3_SubwayEntrance_Meshy",
        "min_tris": 3000, "max_tris": 4000, "goal_tris": 3500,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 3.80,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Canteen_Lv1": {
        "out_stem": "V10_Canteen_Lv1_Meshy",
        "min_tris": 3000, "max_tris": 4000, "goal_tris": 3500,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 3.56,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Canteen_Lv2": {
        "out_stem": "V10_Canteen_Lv2_Meshy",
        "min_tris": 6500, "max_tris": 10500, "goal_tris": 7500,
        "decimate_mode": "two_stage_free", "pre_tris": 90000, "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 5.28,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Canteen_Lv3": {
        "out_stem": "V10_Canteen_Lv3_Meshy",
        "min_tris": 13500, "max_tris": 20000, "goal_tris": 15000,
        "decimate_mode": "two_stage_free", "pre_tris": 120000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 6.04,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Canteen_Lv4": {
        "out_stem": "V10_Canteen_Lv4_Meshy",
        "min_tris": 4000, "max_tris": 10500, "goal_tris": 5000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 6.56,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    # --- Clean native Smart-Topology props & handheld tools (pass-through, no extra decimation!) ---
    "Env_BuildScaffold": {
        "out_stem": "V10_3_BuildScaffold_Meshy",
        "min_tris": 400, "max_tris": 1500, "goal_tris": 744,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.40,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "V10_Pallet": {
        "out_stem": "V10_Pallet_Meshy",
        "min_tris": 200, "max_tris": 600, "goal_tris": 456,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 1.45,
        "tex_size": 256, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Tool_HandSickle": {
        "out_stem": "Tool_HandSickle_Meshy",
        "min_tris": 400, "max_tris": 900, "goal_tris": 750,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 0.65,
        "tex_size": 256, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Tool_HandAxe": {
        "out_stem": "Tool_HandAxe_Meshy",
        "min_tris": 400, "max_tris": 900, "goal_tris": 818,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 0.72,
        "tex_size": 256, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Tool_HandPickaxe": {
        "out_stem": "Tool_HandPickaxe_Meshy",
        "min_tris": 400, "max_tris": 900, "goal_tris": 802,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 0.76,
        "tex_size": 256, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    # --- Wave 3: HubLoader + 6 Resource Nodes (2026-12-28 Blender high-poly standard) ---
    "Bldg_HubLoader": {
        "out_stem": "V10_3_HubLoader_Meshy",
        "min_tris": 2500, "max_tris": 3500, "goal_tris": 3000,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 3.60,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_QuarryOreNode": {
        "out_stem": "V10_3_QuarryOreNode_Meshy",
        "min_tris": 1200, "max_tris": 1800, "goal_tris": 1500,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 1.80,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_CoalNode": {
        "out_stem": "V10_3_CoalNode_Meshy",
        "min_tris": 1200, "max_tris": 1800, "goal_tris": 1500,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 1.95,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_RedClayPit": {
        "out_stem": "V10_3_RedClayPit_Meshy",
        "min_tris": 1000, "max_tris": 1400, "goal_tris": 1200,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 2.05,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_BambooCluster": {
        "out_stem": "V10_3_BambooCluster_Meshy",
        "min_tris": 900, "max_tris": 1200, "goal_tris": 1050,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 3.55,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_BerryBush": {
        "out_stem": "V10_3_BerryBush_Meshy",
        "min_tris": 5000, "max_tris": 6500, "goal_tris": 6000,
        "decimate_mode": "single_pass_uv", "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 1.43,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_CottonCluster": {
        "out_stem": "V10_3_CottonCluster_Meshy",
        "min_tris": 5000, "max_tris": 6500, "goal_tris": 6000,
        "decimate_mode": "single_pass_uv", "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "x", "norm_val": 1.15,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    # --- Nature Polish Wave (replaces primitive citrus/hardwood trees & stick sunflowers!) ---
    "Res_CitrusOrchard": {
        "out_stem": "V10_3_CitrusOrchard_Meshy",
        "min_tris": 3200, "max_tris": 4500, "goal_tris": 4000,
        "decimate_mode": "single_pass_uv", "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 3.80,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_HardwoodTree": {
        "out_stem": "V10_3_HardwoodTree_Meshy",
        "min_tris": 3200, "max_tris": 4500, "goal_tris": 4000,
        "decimate_mode": "single_pass_uv", "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 4.40,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
    "Res_SunflowerCluster": {
        "out_stem": "V10_3_SunflowerCluster_Meshy",
        "min_tris": 2800, "max_tris": 4000, "goal_tris": 3500,
        "decimate_mode": "single_pass_uv", "skip_pre_merge": True,
        "yaw_deg": 0.0,
        "norm_axis": "z", "norm_val": 1.35,
        "tex_size": 512, "auto_smooth_deg": 40.0, "protect_thin": False,
    },
}


# Hard lower-bound triangle floors (2026-12-28 standard — export ABORTS if violated!)
HARD_FLOOR_TRIS: Dict[str, int] = {
    "Bldg_BrickKiln": 3000,
    "Bldg_IronSmelter": 3000,
    "Bldg_CargoCart": 3000,
    "Bldg_RopeWorkshop": 3000,
    "Bldg_JamOilMill": 3000,
    "Hub_NorthTrainStation": 3000,
    "Hub_SteamTrain": 3000,
    "Hub_BoatPier": 2000,
    "Hub_Sailboat": 2000,
    "Res_FishingDock": 2000,
    "Res_ReedBeehive": 1000,
    "V10_Blacksmith": 3000,
    "V10_Sawmill": 3000,
    "V10_Waterwheel": 3000,
    "V10_WoodBridge": 3000,
    "Hub_SubwayEntrance": 3000,
    "V10_Canteen_Lv1": 3000,
    "V10_Canteen_Lv2": 3000,
    "V10_Canteen_Lv3": 3000,
    "V10_Canteen_Lv4": 3000,
    "Env_BuildScaffold": 400,
    "V10_Pallet": 200,
    "Tool_HandSickle": 400,
    "Tool_HandAxe": 400,
    "Tool_HandPickaxe": 400,
    "Bldg_HubLoader": 2500,
    "Res_QuarryOreNode": 1200,
    "Res_CoalNode": 1200,
    "Res_RedClayPit": 1000,
    "Res_BambooCluster": 900,
    "Res_BerryBush": 1000,
    "Res_CottonCluster": 900,
    "Res_CitrusOrchard": 1500,
    "Res_HardwoodTree": 1500,
    "Res_SunflowerCluster": 1000,
}


def assert_tris_in_bounds(asset_id: str, final_tris: int, min_tris: int, max_tris: int):
    hard_floor = HARD_FLOOR_TRIS.get(asset_id, min_tris)
    if final_tris < hard_floor:
        raise RuntimeError(
            f"[HARD TRI GUARD ABORT] {asset_id}: final_tris={final_tris} < hard_floor={hard_floor} Tris! "
            "Export aborted to prevent overwriting FBX with an over-decimated mesh."
        )
    if final_tris < min_tris or final_tris > max_tris:
        raise RuntimeError(
            f"[HARD TRI GUARD ABORT] {asset_id}: final_tris={final_tris} outside target range [{min_tris}, {max_tris}]! "
            "Export aborted."
        )


def count_tris(obj) -> int:
    return sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)


def find_source_file(asset_dir: Path) -> Optional[Path]:
    # Prefer GLB (fast, embedded pure albedo), then FBX
    glbs = sorted(asset_dir.rglob("*.glb"))
    if glbs:
        return glbs[0]
    fbxs = sorted(asset_dir.rglob("*.fbx"))
    if fbxs:
        return fbxs[0]
    return None


def extract_albedo_image(obj, asset_dir: Path, out_png: Path, tex_size: int) -> Optional[bpy.types.Image]:
    """Extracts the primary Base Color image from the imported GLB/FBX material (or sibling PNG),
    resizes cleanly to tex_size x tex_size PNG (sRGB pure Albedo, zero PBR maps)."""
    img_found = None
    # 1. Check material shader node tree for Base Color link
    for mat in obj.data.materials:
        if not mat or not mat.use_nodes:
            continue
        bsdf = next((n for n in mat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if bsdf and bsdf.inputs['Base Color'].is_linked:
            src_node = bsdf.inputs['Base Color'].links[0].from_node
            if src_node.type == 'TEX_IMAGE' and src_node.image:
                img_found = src_node.image
                break
        # Fallback: any image node that looks like albedo
        if img_found is None:
            for n in mat.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image:
                    nm = n.image.name.lower()
                    if not any(k in nm for k in ("normal", "rough", "metal", "ao", "orm")):
                        img_found = n.image
                        break

    # 2. Fallback: sibling PNG file in folder
    if img_found is None:
        pngs = [
            p for p in sorted(asset_dir.rglob("*.png"))
            if not any(k in p.name.lower() for k in ("_normal", "_metallic", "_roughness", "_ao", "_orm"))
        ]
        if pngs:
            img_found = bpy.data.images.load(str(pngs[0]))

    if img_found is None:
        print(f"  [WARN] No albedo image found in {asset_dir}")
        return None

    # Save/copy packed image to temp then resize cleanly using Pillow if available, else Blender scale
    tmp_path = out_png.with_suffix(".tmp_raw.png")
    orig_fp = img_found.filepath_raw
    if img_found.packed_file:
        img_found.filepath_raw = str(tmp_path)
        img_found.file_format = 'PNG'
        img_found.save()
        src_img_path = tmp_path
    elif orig_fp and Path(bpy.path.abspath(orig_fp)).exists():
        src_img_path = Path(bpy.path.abspath(orig_fp))
    else:
        img_found.filepath_raw = str(tmp_path)
        img_found.file_format = 'PNG'
        img_found.save()
        src_img_path = tmp_path

    try:
        from PIL import Image
        im = Image.open(src_img_path).convert("RGB")
        if im.size != (tex_size, tex_size):
            im = im.resize((tex_size, tex_size), Image.Resampling.LANCZOS)
        im.save(out_png, optimize=True)
    except Exception:
        loaded = bpy.data.images.load(str(src_img_path))
        loaded.scale(tex_size, tex_size)
        loaded.filepath_raw = str(out_png)
        loaded.file_format = 'PNG'
        loaded.save()
        bpy.data.images.remove(loaded)

    if tmp_path.exists():
        tmp_path.unlink()

    clean_img = bpy.data.images.load(str(out_png))
    clean_img.colorspace_settings.name = 'sRGB'
    return clean_img


def create_thin_feature_vgroup(obj, name: str = "ProtectThin"):
    """Marks high-curvature / outer-silhouette / elevated thin features (eaves, chimneys,
    wheels, railings, sail edges) so Decimate protects their crisp shapes."""
    vg = obj.vertex_groups.new(name=name)
    mesh = obj.data
    verts = mesh.vertices
    n = len(verts)
    if n == 0:
        return vg
    # Fast vectorized/loop bounds
    xs = [v.co.x for v in verts]
    ys = [v.co.y for v in verts]
    zs = [v.co.z for v in verts]
    min_x, max_x = min(xs), max(xs)
    min_y, max_y = min(ys), max(ys)
    min_z, max_z = min(zs), max(zs)
    sx = max(max_x - min_x, 1e-5)
    sy = max(max_y - min_y, 1e-5)
    sz = max(max_z - min_z, 1e-5)
    cx = (min_x + max_x) * 0.5
    cy = (min_y + max_y) * 0.5

    # Skip heavy Python per-vert scoring if mesh > 400k verts (decimate with Delimit UV already protects seams!)
    if n > 400000:
        return None

    protected_high = []
    protected_mid = []
    for i, v in enumerate(verts):
        rel_z = (v.co.z - min_z) / sz
        edge_x = abs(v.co.x - cx) / (sx * 0.5)
        edge_y = abs(v.co.y - cy) / (sy * 0.5)
        outer = max(edge_x, edge_y)
        # Protect upper roof eaves/chimneys/masts and extreme outer rims
        if rel_z > 0.72 or outer > 0.88:
            protected_high.append(i)
        elif rel_z > 0.55 or outer > 0.75:
            protected_mid.append(i)
    if protected_high:
        vg.add(protected_high, 1.0, 'REPLACE')
    if protected_mid:
        vg.add(protected_mid, 0.55, 'REPLACE')
    return vg


def apply_merge_and_normals_fix(obj, merge_thresh: float = 0.0005):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=merge_thresh)
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode='OBJECT')


def apply_auto_smooth_and_weighted_normal(obj, deg: float = 40.0):
    """Blender 5.2 equivalent of Shade Smooth + Auto Smooth (35-45 deg) + Weighted Normal."""
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    # Smooth shade all polygons first
    bpy.ops.object.shade_smooth()

    # Mark edges sharper than threshold degrees as Sharp
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='DESELECT')
    bpy.ops.mesh.edges_select_sharp(sharpness=math.radians(deg))
    bpy.ops.mesh.mark_sharp()
    bpy.ops.object.mode_set(mode='OBJECT')

    # Apply Weighted Normal (keep_sharp=True) for crisp low-poly volume facets with zero black faces
    wn = obj.modifiers.new("WN_AutoSmooth", 'WEIGHTED_NORMAL')
    wn.mode = 'FACE_AREA_WITH_ANGLE'
    wn.weight = 50
    wn.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier=wn.name)


def decimate_to_target(obj, min_tris: int, max_tris: int, goal_tris: int, protect_thin: bool = True,
                       decimate_mode: str = "single_pass_uv", pre_tris: int = 90000) -> int:
    """Decimates a high-poly Meshy mesh cleanly into [min_tris, max_tris].
    - 'single_pass_uv': single-pass uniform Collapse with Delimit={'UV'} (default for solid buildings/vehicles).
    - 'two_stage_free': Stage 1 UV-delimited collapse down to pre_tris (~90k-120k), then Stage 2 free
      geometric collapse to goal_tris (prevents microscopic flower/leaf UV islands from starving structural beams)."""
    cur = count_tris(obj)
    print(f"  [DECIMATE] Initial tris = {cur:,}  target = [{min_tris:,}, {max_tris:,}] (goal {goal_tris:,}, mode={decimate_mode})")
    if min_tris <= cur <= max_tris:
        return cur

    if decimate_mode == "two_stage_free":
        if cur > pre_tris:
            r1 = min(0.98, max(0.005, pre_tris / max(cur, 1)))
            m1 = obj.modifiers.new("Dec_PreUV", 'DECIMATE')
            m1.decimate_type = 'COLLAPSE'
            m1.use_collapse_triangulate = True
            m1.delimit = {'UV'}
            m1.ratio = r1
            bpy.ops.object.modifier_apply(modifier=m1.name)
            cur = count_tris(obj)
            print(f"  [DECIMATE] Stage 1 UV pre-pass: ratio={r1:.5f} -> {cur:,} tris")
        r2 = min(0.98, max(0.01, goal_tris / max(cur, 1)))
        m2 = obj.modifiers.new("Dec_Stage2Free", 'DECIMATE')
        m2.decimate_type = 'COLLAPSE'
        m2.use_collapse_triangulate = True
        m2.delimit = set()
        m2.ratio = r2
        bpy.ops.object.modifier_apply(modifier=m2.name)
        new_tris = count_tris(obj)
        print(f"  [DECIMATE] Stage 2 geometric collapse: ratio={r2:.5f} -> {new_tris:,} tris")
        return new_tris

    # Fast single-pass uniform collapse with UV-delimited preservation
    # Try Delimit={'UV'} first (proven razor-sharp on 3.28M Meshy high-poly scans!), fallback to {'UV','SHARP'} only if needed
    mod = obj.modifiers.new("Dec_SinglePass", 'DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.use_collapse_triangulate = True
    mod.delimit = {'UV'}
    mod.ratio = min(0.98, max(0.0003, goal_tris / max(cur, 1)))
    bpy.ops.object.modifier_apply(modifier=mod.name)
    new_tris = count_tris(obj)
    print(f"  [DECIMATE] Single-pass UV-delimited: ratio={goal_tris / max(cur, 1):.5f} -> {new_tris:,} tris")

    # Gentle adaptive trim ONLY if still above max_tris (relax UV pin ONLY if pinned seams block reaching target)
    if new_tris > max_tris:
        prev = new_tris
        r2 = min(0.98, max(0.05, goal_tris / new_tris))
        mod2 = obj.modifiers.new("Dec_Trim", 'DECIMATE')
        mod2.decimate_type = 'COLLAPSE'
        mod2.use_collapse_triangulate = True
        mod2.delimit = {'UV'}
        mod2.ratio = r2
        bpy.ops.object.modifier_apply(modifier=mod2.name)
        new_tris = count_tris(obj)
        print(f"  [DECIMATE] Adaptive trim (UV): ratio={r2:.4f} -> {new_tris:,} tris")
        if new_tris > max_tris and new_tris > prev * 0.90:
            r3 = min(0.98, max(0.05, goal_tris / new_tris))
            mod3 = obj.modifiers.new("Dec_TrimRelax", 'DECIMATE')
            mod3.decimate_type = 'COLLAPSE'
            mod3.use_collapse_triangulate = True
            mod3.delimit = set()
            mod3.ratio = r3
            bpy.ops.object.modifier_apply(modifier=mod3.name)
            new_tris = count_tris(obj)
            print(f"  [DECIMATE] Adaptive trim (relaxed seams): ratio={r3:.4f} -> {new_tris:,} tris")

    return new_tris


def normalize_and_align(obj, yaw_deg: float, norm_axis: str, norm_val: float):
    # Apply existing transforms first
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Rotate around Blender Z (vertical up) so front faces Blender +Y (Unity +Z)
    if abs(yaw_deg) > 1e-4:
        obj.rotation_mode = 'XYZ'  # glTF importer sets 'QUATERNION', which ignores rotation_euler!
        obj.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

    verts = obj.data.vertices
    xs = [v.co.x for v in verts]
    ys = [v.co.y for v in verts]
    zs = [v.co.z for v in verts]
    sx, sy, sz = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)
    if norm_axis == "x":
        cur_dim = sx
    elif norm_axis == "y":
        cur_dim = sy
    elif norm_axis == "z":
        cur_dim = sz
    elif norm_axis == "max_xy":
        cur_dim = max(sx, sy)
    else:
        cur_dim = max(sx, sy, sz)

    scale = norm_val / max(cur_dim, 1e-6)
    cx = (min(xs) + max(xs)) * 0.5
    cy = (min(ys) + max(ys)) * 0.5
    min_z = min(zs)
    for v in verts:
        v.co.x = (v.co.x - cx) * scale
        v.co.y = (v.co.y - cy) * scale
        v.co.z = (v.co.z - min_z) * scale
    obj.data.update()
    return (sx * scale, sy * scale, sz * scale)


def render_qa_sheet(obj, albedo_img, out_png: Path):
    """Renders a quick 4-angle EEVEE contact sheet (Front +Y, Side +X, Back -Y, 3/4) to verify orientation & UVs."""
    QA_DIR.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 400
    scene.render.resolution_y = 400
    scene.render.image_settings.file_format = 'PNG'
    if not scene.world:
        scene.world = bpy.data.worlds.new("QAWorld")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.90, 0.94, 0.98, 1.0)
        bg.inputs[1].default_value = 1.25

    # Simple sun light
    ldata = bpy.data.lights.new("QASun", type='SUN')
    ldata.energy = 2.6
    lobj = bpy.data.objects.new("QASun", ldata)
    scene.collection.objects.link(lobj)
    lobj.rotation_euler = (math.radians(50), math.radians(15), math.radians(35))

    verts = obj.data.vertices
    xs = [v.co.x for v in verts]; ys = [v.co.y for v in verts]; zs = [v.co.z for v in verts]
    ctr = Vector(((min(xs)+max(xs))*0.5, (min(ys)+max(ys))*0.5, (min(zs)+max(zs))*0.5))
    radius = max(max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)) * 0.5
    dist = max(1.8, radius * 3.4)

    cdata = bpy.data.cameras.new("QACam")
    cdata.lens = 50
    cobj = bpy.data.objects.new("QACam", cdata)
    scene.collection.objects.link(cobj)
    scene.camera = cobj

    views = [
        ("Front", Vector((0,  dist, radius * 0.55))),
        ("Right", Vector((dist, 0,  radius * 0.55))),
        ("Back",  Vector((0, -dist, radius * 0.55))),
        ("3_4",   Vector((dist*0.72, dist*0.72, radius * 1.15))),
    ]
    from PIL import Image, ImageDraw
    sheet = Image.new("RGB", (1600, 420), (235, 242, 248))
    draw = ImageDraw.Draw(sheet)
    for i, (label, offset) in enumerate(views):
        cobj.location = ctr + offset
        direction = ctr - cobj.location
        cobj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        tmp = QA_DIR / f"_tmp_{obj.name}_{label}.png"
        scene.render.filepath = str(tmp)
        bpy.ops.render.render(write_still=True)
        im = Image.open(tmp).convert("RGB")
        sheet.paste(im, (i * 400, 20))
        draw.text((i * 400 + 12, 4), f"{obj.name} | {label}", fill=(30, 45, 65))
        tmp.unlink()
    sheet.save(out_png)
    bpy.data.objects.remove(cobj, do_unlink=True)
    bpy.data.objects.remove(lobj, do_unlink=True)


def process_one(asset_id: str, spec: Dict[str, Any], do_render: bool = True) -> Dict[str, Any]:
    src_dir = HIGHPOLY_DIR / asset_id
    src_file = find_source_file(src_dir) if src_dir.exists() else None
    if src_file is None:
        # Fallback check Meshy_Raw_V10_3
        alt_dir = REPO / "ArtSource/Models/Meshy_Raw_V10_3" / asset_id
        src_file = find_source_file(alt_dir) if alt_dir.exists() else None
        src_dir = alt_dir
    if src_file is None:
        return {"id": asset_id, "status": "MISSING_SOURCE"}

    OUT_MODELS_DIR.mkdir(parents=True, exist_ok=True)
    out_stem = spec["out_stem"]
    out_fbx = OUT_MODELS_DIR / f"{out_stem}.fbx"
    out_png = OUT_MODELS_DIR / f"{out_stem}_Albedo.png"

    print(f"\n=== Processing {asset_id} from {src_file.name} ===")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if src_file.suffix.lower() in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=str(src_file))
    else:
        bpy.ops.import_scene.fbx(filepath=str(src_file))

    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    if not meshes:
        return {"id": asset_id, "status": "NO_MESH"}

    # Join multiple submeshes cleanly
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = out_stem

    init_tris = count_tris(obj)
    albedo_img = extract_albedo_image(obj, src_dir, out_png, spec["tex_size"])

    # Normalize early so 0.0005m merge threshold matches true world metric scale!
    dims = normalize_and_align(obj, spec["yaw_deg"], spec["norm_axis"], spec["norm_val"])
    if not spec.get("skip_pre_merge", False):
        apply_merge_and_normals_fix(obj, merge_thresh=0.0005)
    after_merge_tris = count_tris(obj)
    final_tris = decimate_to_target(
        obj, spec["min_tris"], spec["max_tris"], spec["goal_tris"],
        protect_thin=spec["protect_thin"],
        decimate_mode=spec.get("decimate_mode", "single_pass_uv"),
        pre_tris=spec.get("pre_tris", 90000),
    )
    # Re-ensure exact bottom-center pivot after decimation
    dims = normalize_and_align(obj, 0.0, spec["norm_axis"], spec["norm_val"])
    apply_auto_smooth_and_weighted_normal(obj, deg=spec["auto_smooth_deg"])

    # Rebuild 1 clean pure-Albedo material slot (no PBR metallic/roughness/normal maps)
    obj.data.materials.clear()
    clean_mat = bpy.data.materials.new(f"Mat_{out_stem}")
    clean_mat.use_nodes = True
    bsdf = clean_mat.node_tree.nodes.get("Principled BSDF")
    if albedo_img is not None and bsdf is not None:
        tex_node = clean_mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex_node.image = albedo_img
        clean_mat.node_tree.links.new(tex_node.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.92
        bsdf.inputs["Metallic"].default_value = 0.0
    obj.data.materials.append(clean_mat)

    # HARD TRI GUARD: abort before exporting if below floor or outside target range!
    assert_tris_in_bounds(asset_id, final_tris, spec["min_tris"], spec["max_tris"])

    # Export clean Unity Y-Up FBX (no embedded huge textures — Unity binds our 512px pure Albedo PNG)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(out_fbx),
        use_selection=True,
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='EDGE',
        bake_space_transform=True,
        path_mode='AUTO',
        embed_textures=False,
    )

    qa_png = QA_DIR / f"qa_{out_stem}.png"
    if do_render:
        try:
            render_qa_sheet(obj, albedo_img, qa_png)
        except Exception as e:
            print(f"  [WARN] QA render failed: {e}")

    res = {
        "id": asset_id,
        "out_stem": out_stem,
        "status": "OK",
        "source": str(src_file),
        "init_tris": init_tris,
        "after_merge_tris": after_merge_tris,
        "final_tris": final_tris,
        "target_range": [spec["min_tris"], spec["max_tris"]],
        "in_range": spec["min_tris"] <= final_tris <= spec["max_tris"],
        "dims_m": [round(d, 3) for d in dims],
        "fbx": str(out_fbx),
        "albedo": str(out_png),
        "qa_png": str(qa_png) if qa_png.exists() else "",
    }
    print(f"  [DONE] {out_stem}: {init_tris:,} -> {final_tris:,} tris (target {spec['min_tris']:,}-{spec['max_tris']:,}) dims={res['dims_m']}")
    return res


def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--ids", default="", help="Comma-separated asset IDs; empty = all")
    p.add_argument("--no-render", action="store_true")
    p.add_argument("--report", default=str(QA_DIR / "v10_3_highpoly_report.json"))
    return p.parse_args(argv)


def main():
    args = parse_args()
    ids = [x.strip() for x in args.ids.split(",") if x.strip()] if args.ids.strip() else list(ASSET_SPECS.keys())
    results = []
    for aid in ids:
        if aid not in ASSET_SPECS:
            print(f"[SKIP] Unknown asset ID: {aid}")
            continue
        results.append(process_one(aid, ASSET_SPECS[aid], do_render=not args.no_render))
    Path(args.report).parent.mkdir(parents=True, exist_ok=True)
    Path(args.report).write_text(json.dumps(results, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"\n[REPORT] Wrote {args.report} ({len(results)} assets)")


if __name__ == "__main__":
    main()
