#!/usr/bin/env python3
"""
V10.0 Cozy Mow Ranch — Stylized Low-Poly 3D Asset Factory (Blender 5.x)
=======================================================================
Builds all new V10.0 3D assets faithful to GDD Fig.1 & Fig.2:
- V10_Canteen_Lv1 .. Lv4 (4-tier Staff Canteen, Fig.2 exact designs)
- V10_Blacksmith (Open-air forge + anvil + tool rack + quench barrel)
- V10_Sawmill (Open-air sawmill + Pivot_SawBlade + stacked logs/planks)
- V10_WoodBridge (Arched timber creek bridge)
- V10_Waterwheel (Riverbank frame + separate rotating Pivot_Wheel)
- V10_WishingWell (Cobblestone well + pitched shingle roof + bucket)
- V10_Stage2Arch (Top-center wooden archway gate)
- V10_ShopShelter (Compact cozy open-front south-center market pavilion)
- V10_CreekWater & V10_CreekBanks (Exact S-curve creek ribbon & sandy banks)
- V10_Pallet, V10_Crop_Wheat, V10_Crop_Clover, V10_Crop_Alfalfa
- V10_WildRockCluster, V10_WildBush, V10_PineTree
- V10_FenceSeg_White, V10_FenceSeg_Wood
- V10_PadRing, V10_SlotFrame, V10_CashZone

Standards enforced:
- Flat-shaded stylized Low-Poly geometry (zero PBR bloat, WebGL-friendly Tris)
- Smart-UV projected single UV map + Cycles Diffuse-Color-only pure Albedo PNG
- Single clean material slot Mat_<AssetID> (ready for CozyLowPolyToon + Self-AO bake)
- Front aligned to Blender +Y (Unity +Z on FBX export axis_forward='-Z', axis_up='Y')
- Bottom-center pivot (minZ = 0.0)
- Rule 7 Empty Sockets (Scale = 1,1,1, direct root children)
- Emits Tools/Blender/v10_assets_ao.json for bake_self_ao_to_albedo.py
"""

from __future__ import annotations

import json
import math
import random
from pathlib import Path
from typing import Dict, List, Optional, Tuple

import bpy
import bmesh
from mathutils import Euler, Matrix, Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
OUT_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"
AO_CFG_PATH = REPO / "Tools/Blender/v10_assets_ao.json"
OUT_DIR.mkdir(parents=True, exist_ok=True)


# ---------------------------------------------------------------------------
# Shared Creek Centerline Math (Synced 1:1 with T_Map_MacroAlbedo_V10.png!)
# Unity world (X, Z) -> Blender (X_b = -X_u, Y_b = Z_u) when exported with
# axis_forward='-Z', axis_up='Y'? Wait: verify!
# In Unity FBX importer with bakeAxisConversion=true:
# Exported with axis_forward='-Z', axis_up='Y' in Blender:
#   Blender (bx, by, bz) -> Unity (-bx, bz, by)
# Let's check:
#   bx = +1 -> Unity x = -1
#   by = +1 -> Unity z = +1  (so Blender +Y = Unity +Z Front!)
#   bz = +1 -> Unity y = +1  (so Blender +Z = Unity +Y Up!)
# Therefore for world-aligned creek mesh, to place a point at Unity (ux, uy, uz),
# put it in Blender at (-ux, uz, uy)!
# ---------------------------------------------------------------------------
def creek_center_z(ux: float) -> float:
    return -1.25 + 0.95 * math.cos(ux * 0.22) - 0.25 * math.sin(ux * 0.14)


def creek_half_width(ux: float) -> float:
    return 1.65 + 0.22 * math.sin(ux * 0.31 + 0.7)


# ---------------------------------------------------------------------------
# Color Palette (Warm Sunny Cozy Low-Poly — Matches Fig.1 & Fig.2!)
# ---------------------------------------------------------------------------
def hex_to_linear(h: str) -> Tuple[float, float, float, float]:
    h = h.lstrip("#")
    r, g, b = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]

    def s2l(c: float) -> float:
        return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

    return (s2l(r), s2l(g), s2l(b), 1.0)


PALETTE = {
    "wood_warm":      "#B87B44",
    "wood_light":     "#D49E62",
    "wood_dark":      "#754927",
    "wood_plank":     "#C58A4F",
    "wood_bark":      "#6A4326",
    "wood_cut":       "#E5BC7E",
    "white_wood":     "#F2ECE0",
    "stone_light":    "#BDB8AE",
    "stone_mid":      "#9B968C",
    "stone_dark":     "#76736C",
    "stone_paver":    "#C8BEAA",
    "terracotta":     "#D9683D",
    "terracotta_lt":  "#E58152",
    "awning_cream":   "#F6EAD2",
    "awning_orange":  "#DF7846",
    "iron_dark":      "#474C54",
    "iron_mid":       "#6D7580",
    "steel_bright":   "#B7C2CC",
    "ember_orange":   "#FF7A26",
    "ember_gold":     "#FFBE3D",
    "coal_dark":      "#38363A",
    "glass_sky":      "#9ED4EC",
    "leaf_green":     "#5BA83C",
    "leaf_light":     "#7AC24B",
    "leaf_dark":      "#3F7D2E",
    "pine_dark":      "#3C7735",
    "pine_mid":       "#4D8D3E",
    "pine_tip":       "#64A64A",
    "soil_dark":      "#825732",
    "soil_warm":      "#9B6B3E",
    "sand_bank":      "#C9A36B",
    "wheat_gold":     "#E8B838",
    "wheat_light":    "#F5D15C",
    "wheat_stem":     "#C6982E",
    "clover_mid":     "#4EA63B",
    "clover_hi":      "#6EC44E",
    "alfalfa_leaf":   "#599A44",
    "alfalfa_bloom":  "#9F78CC",
    "alfalfa_hi":     "#BC9AE3",
    "apple_red":      "#E03E32",
    "flower_pink":    "#F27B9B",
    "flower_yellow":  "#F7CF46",
    "flower_white":   "#FBF7EE",
    "flower_blue":    "#66B3E8",
    "bread_gold":     "#DFA14C",
    "cake_cream":     "#FFF2DC",
    "cake_berry":     "#DB4D66",
    "cloth_red":      "#DC4E41",
    "cloth_white":    "#FBF3E6",
    "ceramic_white":  "#F5EFE6",
    "water_blue":     "#58B3DF",
    "water_foam":     "#DCF4FF",
    "lantern_glow":   "#FFE285",
    "chalk_dark":     "#38403D",
    "pad_white":      "#FAF5EA",
    "pad_orange":     "#F28B30",
    "slot_blue":      "#4CA6E8",
    "cash_green":     "#52C462",
    "cash_bill":      "#67CC5B",
    "cash_band":      "#F3D25B",
    "dirt_patch":     "#CFA76C",
    "rope_tan":       "#C9A86B",
}


# ---------------------------------------------------------------------------
# Blender Scene & Mesh Builder Helpers
# ---------------------------------------------------------------------------
class MeshBuilder:
    def __init__(self, name: str):
        self.name = name
        self.mat_cache: Dict[str, bpy.types.Material] = {}
        self.parts: List[bpy.types.Object] = []

    def get_mat(self, key: str) -> bpy.types.Material:
        if key not in self.mat_cache:
            mat = bpy.data.materials.new(f"Tmp_{key}")
            mat.use_nodes = True
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            if bsdf:
                bsdf.inputs["Base Color"].default_value = hex_to_linear(PALETTE[key])
                if "Roughness" in bsdf.inputs:
                    bsdf.inputs["Roughness"].default_value = 1.0
                if "Specular IOR Level" in bsdf.inputs:
                    bsdf.inputs["Specular IOR Level"].default_value = 0.0
            self.mat_cache[key] = mat
        return self.mat_cache[key]

    def _add_bm(self, bm: bmesh.types.BMesh, color_key: str, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
        for f in bm.faces:
            f.smooth = False
        mesh = bpy.data.meshes.new(f"{self.name}_p{len(self.parts)}")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(mesh.name, mesh)
        obj.location = Vector(loc)
        obj.rotation_euler = Euler(tuple(math.radians(a) for a in rot), 'XYZ')
        obj.scale = Vector(scale)
        obj.data.materials.append(self.get_mat(color_key))
        bpy.context.collection.objects.link(obj)
        self.parts.append(obj)
        return obj

    def box(self, size, center=(0, 0, 0), rot=(0, 0, 0), color="wood_warm", bevel=0.0):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        sx, sy, sz = size
        for v in bm.verts:
            v.co.x *= sx
            v.co.y *= sy
            v.co.z *= sz
        if bevel > 0.0:
            bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=1, affect='EDGES', clamp_overlap=True)
        return self._add_bm(bm, color, loc=center, rot=rot)

    def cyl(self, radius_bottom, radius_top, height, segs=8, center=(0, 0, 0), rot=(0, 0, 0), color="wood_dark"):
        bm = bmesh.new()
        bmesh.ops.create_cone(
            bm, cap_ends=True, cap_tris=False, segments=segs,
            radius1=radius_bottom, radius2=radius_top, depth=height
        )
        return self._add_bm(bm, color, loc=center, rot=rot)

    def icosphere(self, radius, subdiv=1, center=(0, 0, 0), scale=(1, 1, 1), rot=(0, 0, 0), color="leaf_green", jitter=0.0, seed=0):
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=subdiv, radius=radius)
        if jitter > 0.0:
            rng = random.Random(seed)
            for v in bm.verts:
                v.co.x *= 1.0 + rng.uniform(-jitter, jitter)
                v.co.y *= 1.0 + rng.uniform(-jitter, jitter)
                v.co.z *= 1.0 + rng.uniform(-jitter, jitter)
        return self._add_bm(bm, color, loc=center, rot=rot, scale=scale)

    def prism_roof(self, width_x, depth_y, ridge_h, center=(0, 0, 0), color="terracotta", overhang=0.0):
        """Gable roof triangular prism (ridge along X or Y: here ridge along X)."""
        hw = width_x * 0.5 + overhang
        hd = depth_y * 0.5 + overhang
        bm = bmesh.new()
        v0 = bm.verts.new((-hw, -hd, 0))
        v1 = bm.verts.new((hw, -hd, 0))
        v2 = bm.verts.new((hw, hd, 0))
        v3 = bm.verts.new((-hw, hd, 0))
        v4 = bm.verts.new((-hw, 0, ridge_h))
        v5 = bm.verts.new((hw, 0, ridge_h))
        bm.faces.new((v0, v1, v5, v4))
        bm.faces.new((v2, v3, v4, v5))
        bm.faces.new((v0, v4, v3))
        bm.faces.new((v1, v2, v5))
        bm.faces.new((v0, v3, v2, v1))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return self._add_bm(bm, color, loc=center)

    def ring_flat(self, r_inner, r_outer, segs=24, z=0.02, color="pad_white"):
        bm = bmesh.new()
        in_v, out_v = [], []
        for i in range(segs):
            a = 2.0 * math.pi * i / segs
            ca, sa = math.cos(a), math.sin(a)
            in_v.append(bm.verts.new((ca * r_inner, sa * r_inner, z)))
            out_v.append(bm.verts.new((ca * r_outer, sa * r_outer, z)))
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((in_v[i], out_v[i], out_v[ni], in_v[ni]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return self._add_bm(bm, color)

    def rect_frame_flat(self, w, d, border, z=0.02, color="slot_blue"):
        hw, hd = w * 0.5, d * 0.5
        self.box((w, border, 0.015), (0, hd - border * 0.5, z), color=color)
        self.box((w, border, 0.015), (0, -hd + border * 0.5, z), color=color)
        self.box((border, d - 2 * border, 0.015), (hw - border * 0.5, 0, z), color=color)
        self.box((border, d - 2 * border, 0.015), (-hw + border * 0.5, 0, z), color=color)

    def pyramid_tuft(self, base_w, base_d, height, center=(0, 0, 0), rot=(0, 0, 0), lean=(0.0, 0.0), color="wheat_gold"):
        """4-triangle open-bottom stylized tapered blade/sheaf pyramid (super lush at 4 tris!)."""
        hw, hd = base_w * 0.5, base_d * 0.5
        bm = bmesh.new()
        v0 = bm.verts.new((-hw, -hd, 0.0))
        v1 = bm.verts.new((hw, -hd, 0.0))
        v2 = bm.verts.new((hw, hd, 0.0))
        v3 = bm.verts.new((-hw, hd, 0.0))
        vt = bm.verts.new((lean[0], lean[1], height))
        bm.faces.new((v0, v1, vt))
        bm.faces.new((v1, v2, vt))
        bm.faces.new((v2, v3, vt))
        bm.faces.new((v3, v0, vt))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        return self._add_bm(bm, color, loc=center, rot=rot)

    def join_mesh(self, obj_name: str) -> bpy.types.Object:
        bpy.ops.object.select_all(action='DESELECT')
        for o in self.parts:
            o.select_set(True)
        bpy.context.view_layer.objects.active = self.parts[0]
        if len(self.parts) > 1:
            bpy.ops.object.join()
        obj = bpy.context.view_layer.objects.active
        obj.name = obj_name
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        self.parts = []
        return obj


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def smart_uv_and_bake_albedo(
    meshes: List[bpy.types.Object],
    albedo_path: Path,
    tex_size: int = 512,
    mat_name: str = "Mat_Asset",
):
    """Smart-UV projects all meshes into a shared non-overlapping UV atlas,
    bakes pure flat Diffuse Color (ZERO lighting/shadow) into albedo_path,
    then replaces all material slots with 1 clean Mat_<AssetID>."""
    # Pack all mesh objects together into one UV space by selecting all in edit mode
    bpy.ops.object.select_all(action='DESELECT')
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(66.0), island_margin=0.015)
    bpy.ops.object.mode_set(mode='OBJECT')

    # Setup Cycles CPU for pure DIFFUSE COLOR bake
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 4
    scene.cycles.use_denoising = False
    scene.render.bake.use_pass_direct = False
    scene.render.bake.use_pass_indirect = False
    scene.render.bake.use_pass_color = True
    scene.render.bake.margin = 6
    scene.render.bake.use_clear = True

    img = bpy.data.images.new(name=f"Bake_{mat_name}", width=tex_size, height=tex_size, alpha=False)
    img.colorspace_settings.name = 'sRGB'

    # Add unselected target image texture node to every temp material on every mesh
    seen_mats = set()
    for m in meshes:
        for slot in m.material_slots:
            mat = slot.material
            if mat and mat.name not in seen_mats:
                seen_mats.add(mat.name)
                nodes = mat.node_tree.nodes
                for n in nodes:
                    n.select = False
                tex_node = nodes.new("ShaderNodeTexImage")
                tex_node.image = img
                tex_node.select = True
                nodes.active = tex_node

    bpy.ops.object.select_all(action='DESELECT')
    for m in meshes:
        m.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.bake(type='DIFFUSE')

    img.filepath_raw = str(albedo_path)
    img.file_format = 'PNG'
    img.save()

    # Strip temp materials -> 1 clean material slot
    clean_mat = bpy.data.materials.new(mat_name)
    for m in meshes:
        m.data.materials.clear()
        m.data.materials.append(clean_mat)


def align_pivot_bottom_center(meshes: List[bpy.types.Object], skip_xy: bool = False, skip_z: bool = False) -> Tuple[float, float, float, float, float, float]:
    all_pts = []
    for m in meshes:
        mat_w = m.matrix_world
        for v in m.data.vertices:
            all_pts.append(mat_w @ v.co)
    min_x = min(p.x for p in all_pts)
    max_x = max(p.x for p in all_pts)
    min_y = min(p.y for p in all_pts)
    max_y = max(p.y for p in all_pts)
    min_z = min(p.z for p in all_pts)
    max_z = max(p.z for p in all_pts)
    dx = 0.0 if skip_xy else (min_x + max_x) * 0.5
    dy = 0.0 if skip_xy else (min_y + max_y) * 0.5
    dz = 0.0 if skip_z else min_z
    for m in meshes:
        if m.parent is None:
            for v in m.data.vertices:
                v.co.x -= dx
                v.co.y -= dy
                v.co.z -= dz
            m.data.update()
        else:
            m.location.x -= dx
            m.location.y -= dy
            m.location.z -= dz
    return (min_x - dx, max_x - dx, min_y - dy, max_y - dy, min_z - dz, max_z - dz)


def export_asset(
    aid: str,
    meshes: List[bpy.types.Object],
    sockets: Dict[str, Tuple[float, float, float]],
    tex_size: int = 512,
    ao_preset: str = "warm",
    ao_strength: float = 0.45,
    ao_dist: float = 0.45,
    ground_ao: bool = True,
    skip_pivot_xy: bool = False,
    skip_pivot_z: bool = False,
    skip_ao: bool = False,
    ao_jobs: Optional[list] = None,
):
    bounds = align_pivot_bottom_center(meshes, skip_xy=skip_pivot_xy, skip_z=skip_pivot_z)
    sx = bounds[1] - bounds[0]
    sy = bounds[3] - bounds[2]
    sz = bounds[5] - bounds[4]

    albedo_path = OUT_DIR / f"{aid}_Albedo.png"
    smart_uv_and_bake_albedo(meshes, albedo_path, tex_size=tex_size, mat_name=f"Mat_{aid}")

    # Embed Rule 7 Empty Sockets (Scale=1,1,1, direct root children)
    if "Socket_TopUI" not in sockets:
        sockets["Socket_TopUI"] = (0.0, 0.0, round(bounds[5] + 0.22, 4))
    for sname, sloc in sockets.items():
        emp = bpy.data.objects.new(sname, None)
        emp.empty_display_type = 'PLAIN_AXES'
        emp.empty_display_size = 0.12
        emp.location = Vector(sloc)
        bpy.context.collection.objects.link(emp)

    # Export FBX (Blender +Y -> Unity +Z, Blender +Z -> Unity +Y)
    fbx_path = OUT_DIR / f"{aid}.fbx"
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={'MESH', 'EMPTY'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z',
        axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        path_mode='AUTO',
        embed_textures=False,
    )

    tris = sum(sum(max(1, len(p.vertices) - 2) for p in m.data.polygons) for m in meshes)
    print(f"[BUILT] {aid:22s} | {tris:5d} Tris | size=({sx:.2f}, {sy:.2f}, {sz:.2f})m | tex={tex_size}px")

    if ao_jobs is not None and not skip_ao:
        world_size = round(max(sx, sy, sz), 3)
        ao_jobs.append({
            "name": aid,
            "fbx": f"Project/Assets/_Game/Art/Models/Stage1/{aid}.fbx",
            "albedo": f"Project/Assets/_Game/Art/Models/Stage1/{aid}_Albedo.png",
            "preset": ao_preset,
            "tint": "#5C361A" if ao_preset == "warm" else "#3A546E",
            "world_size": world_size,
            "ao_distance": ao_dist,
            "ao_gamma": 1.05,
            "strength": ao_strength,
            "ground_ao": ground_ao,
            "height_bottom": 0.88 if ground_ao else 0.94,
            "height_top": 1.04,
            "normal_contrast": 0.14,
            "albedo_gain": 1.02,
            "samples": 40,
            "margin": 6,
        })


# ---------------------------------------------------------------------------
# Reusable Sub-Assemblies (Picnic Table, Flower Box, Barrel, Chair, etc.)
# ---------------------------------------------------------------------------
def add_picnic_table(b: MeshBuilder, cx, cy, z0=0.0, rot_z=0.0, scale=1.0):
    """Chunky cozy wooden picnic table + 2 benches + mugs."""
    def pt(lx, ly, lz):
        a = math.radians(rot_z)
        rx = lx * math.cos(a) - ly * math.sin(a)
        ry = lx * math.sin(a) + ly * math.cos(a)
        return (cx + rx * scale, cy + ry * scale, z0 + lz * scale)

    # Tabletop 3 planks
    for i, oy in enumerate((-0.24, 0.0, 0.24)):
        col = "wood_warm" if i != 1 else "wood_light"
        b.box((1.55 * scale, 0.21 * scale, 0.07 * scale), pt(0, oy, 0.72), (0, 0, rot_z), col)
    # Crossbars & A-frame legs
    for ox in (-0.52, 0.52):
        b.box((0.09 * scale, 1.38 * scale, 0.08 * scale), pt(ox, 0, 0.36), (0, 0, rot_z), "wood_dark")
        b.box((0.08 * scale, 0.09 * scale, 0.74 * scale), pt(ox, -0.25, 0.36), (18, 0, rot_z), "wood_dark")
        b.box((0.08 * scale, 0.09 * scale, 0.74 * scale), pt(ox, 0.25, 0.36), (-18, 0, rot_z), "wood_dark")
    # 2 Benches
    for oy in (-0.64, 0.64):
        b.box((1.55 * scale, 0.26 * scale, 0.06 * scale), pt(0, oy, 0.42), (0, 0, rot_z), "wood_plank")
    # 2 ceramic mugs on table
    b.cyl(0.055 * scale, 0.06 * scale, 0.11 * scale, 6, pt(-0.22, 0.10, 0.81), color="ceramic_white")
    b.cyl(0.055 * scale, 0.06 * scale, 0.11 * scale, 6, pt(0.26, -0.08, 0.81), color="ceramic_white")
    b.cyl(0.075 * scale, 0.055 * scale, 0.16 * scale, 6, pt(0.02, 0.0, 0.84), color="terracotta")


def add_barrel(b: MeshBuilder, cx, cy, z0=0.0, scale=1.0, water_top=False):
    b.cyl(0.28 * scale, 0.31 * scale, 0.36 * scale, 8, (cx, cy, z0 + 0.18 * scale), color="wood_warm")
    b.cyl(0.31 * scale, 0.27 * scale, 0.36 * scale, 8, (cx, cy, z0 + 0.54 * scale), color="wood_warm")
    # Iron bands
    b.cyl(0.305 * scale, 0.315 * scale, 0.05 * scale, 8, (cx, cy, z0 + 0.22 * scale), color="iron_dark")
    b.cyl(0.315 * scale, 0.300 * scale, 0.05 * scale, 8, (cx, cy, z0 + 0.52 * scale), color="iron_dark")
    if water_top:
        b.cyl(0.24 * scale, 0.24 * scale, 0.04 * scale, 8, (cx, cy, z0 + 0.71 * scale), color="water_blue")


def add_flower_box(b: MeshBuilder, cx, cy, z0=0.0, w=1.05, d=0.40, rot_z=0.0, seed=1):
    rng = random.Random(seed)
    b.box((w, d, 0.30), (cx, cy, z0 + 0.15), (0, 0, rot_z), "wood_warm")
    b.box((w + 0.06, d + 0.06, 0.06), (cx, cy, z0 + 0.30), (0, 0, rot_z), "wood_dark")
    b.box((w - 0.10, d - 0.10, 0.06), (cx, cy, z0 + 0.29), (0, 0, rot_z), "soil_dark")
    a = math.radians(rot_z)
    n_clumps = max(2, int(w / 0.32))
    flower_cols = ["flower_pink", "flower_yellow", "flower_white", "apple_red"]
    for i in range(n_clumps):
        t = (i + 0.5) / n_clumps - 0.5
        lx = t * (w - 0.24)
        ly = rng.uniform(-0.04, 0.04)
        wx = cx + lx * math.cos(a) - ly * math.sin(a)
        wy = cy + lx * math.sin(a) + ly * math.cos(a)
        b.icosphere(0.16, 1, (wx, wy, z0 + 0.38), (1.1, 1.0, 0.75), color="leaf_green" if i % 2 == 0 else "leaf_light")
        fcol = flower_cols[(seed + i) % len(flower_cols)]
        b.icosphere(0.075, 1, (wx + rng.uniform(-0.06, 0.06), wy + rng.uniform(-0.05, 0.05), z0 + 0.49), color=fcol)


def add_cafe_table_checkered(b: MeshBuilder, cx, cy, z0=0.0):
    """Square cafe table with red-white checkered cloth & 2 wooden chairs (Fig.2 Lv.4)."""
    # Table leg & base
    b.cyl(0.06, 0.06, 0.70, 6, (cx, cy, z0 + 0.35), color="wood_dark")
    b.box((0.46, 0.46, 0.05), (cx, cy, z0 + 0.03), color="wood_dark")
    # Checkered tablecloth top (3x3 tiles)
    b.box((0.86, 0.86, 0.12), (cx, cy, z0 + 0.67), color="cloth_white")
    for ix in range(3):
        for iy in range(3):
            col = "cloth_red" if (ix + iy) % 2 == 0 else "cloth_white"
            b.box((0.28, 0.28, 0.03), (cx + (ix - 1) * 0.28, cy + (iy - 1) * 0.28, z0 + 0.74), color=col)
    # 2 Wooden chairs (left & right)
    for side in (-0.64, 0.64):
        b.box((0.36, 0.36, 0.05), (cx + side, cy, z0 + 0.42), color="wood_warm")
        for lx in (-0.14, 0.14):
            for ly in (-0.14, 0.14):
                b.box((0.05, 0.05, 0.42), (cx + side + lx, cy + ly, z0 + 0.21), color="wood_dark")
        back_x = cx + side + (0.16 if side > 0 else -0.16)
        b.box((0.05, 0.36, 0.44), (back_x, cy, z0 + 0.64), color="wood_warm")


# ---------------------------------------------------------------------------
# Asset Builders (All Front = Blender +Y -> Unity +Z!)
# ---------------------------------------------------------------------------
def build_canteen_lv1(ao_jobs):
    """Fig.2 Lv.1: Rustic open-air log picnic corner (1 table + water barrel + lantern post + crate + pavers)."""
    reset_scene()
    b = MeshBuilder("V10_Canteen_Lv1")
    # Flat stepping stones (subtle dirt & pavers)
    pavers = [
        (-1.1, 0.8, 0.55, 0.42), (-0.4, 1.15, 0.48, 0.38), (0.55, 1.05, 0.52, 0.36),
        (1.15, 0.65, 0.44, 0.38), (-0.95, -0.75, 0.50, 0.40), (0.85, -0.80, 0.48, 0.38),
        (0.0, 0.0, 0.65, 0.55),
    ]
    for px, py, pw, pd in pavers:
        b.box((pw, pd, 0.04), (px, py, 0.02), (0, 0, (px * 37) % 25), "stone_paver", bevel=0.01)

    # Central picnic table
    add_picnic_table(b, 0.0, 0.05, z0=0.0, rot_z=0.0, scale=1.05)

    # Water barrel on stand (left-back: -X, -Y)
    bx, by = -1.45, -0.55
    b.box((0.68, 0.68, 0.08), (bx, by, 0.32), color="wood_dark")
    for lx in (-0.26, 0.26):
        for ly in (-0.26, 0.26):
            b.box((0.08, 0.08, 0.32), (bx + lx, by + ly, 0.16), color="wood_dark")
    add_barrel(b, bx, by, z0=0.36, scale=0.95)
    # Ladle leaning on barrel
    b.cyl(0.025, 0.025, 0.62, 5, (bx + 0.34, by + 0.12, 0.34), (12, -22, 0), color="wood_light")
    b.icosphere(0.09, 1, (bx + 0.42, by + 0.16, 0.10), (1.0, 1.0, 0.65), color="wood_warm")

    # Rustic hanging lantern post (right-back: +X, -Y)
    px, py = 1.45, -0.65
    b.box((0.15, 0.15, 1.85), (px, py, 0.925), color="wood_dark")
    b.box((0.62, 0.12, 0.12), (px - 0.24, py, 1.72), color="wood_dark")
    b.box((0.08, 0.08, 0.36), (px - 0.14, py, 1.56), (0, -45, 0), color="wood_dark")
    # Hanging lantern
    b.box((0.24, 0.24, 0.06), (px - 0.46, py, 1.56), color="iron_dark")
    b.box((0.20, 0.20, 0.26), (px - 0.46, py, 1.40), color="lantern_glow")
    b.box((0.24, 0.24, 0.05), (px - 0.46, py, 1.25), color="iron_dark")
    # Small wooden crate beside post
    b.box((0.52, 0.52, 0.46), (px + 0.18, py + 0.42, 0.23), (0, 0, 12), "wood_light")
    b.box((0.55, 0.55, 0.06), (px + 0.18, py + 0.42, 0.43), (0, 0, 12), "wood_warm")

    # Small wildflower tufts
    for fx, fy, col in [(-1.5, 0.55, "flower_white"), (1.55, 0.65, "flower_yellow"), (-0.75, -1.15, "flower_white")]:
        b.icosphere(0.11, 1, (fx, fy, 0.08), (1.2, 1.2, 0.6), color="leaf_light")
        b.icosphere(0.055, 1, (fx, fy, 0.15), color=col)

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Canteen_Lv1", [mesh],
        sockets={
            "Socket_LanternCenter": (0.99, -0.65, 1.40),
            "Socket_GroundGlow": (0.99, -0.65, 0.02),
            "Socket_Seat_1": (-0.35, 0.70, 0.42),
            "Socket_Seat_2": (0.35, -0.60, 0.42),
        },
        tex_size=512, ao_preset="warm", ao_strength=0.45, ao_dist=0.42, ao_jobs=ao_jobs
    )


def build_canteen_lv2(ao_jobs):
    """Fig.2 Lv.2: Striped canvas-awning stone terrace shed (2 tables + bread/coffee counter + barrel + planters)."""
    reset_scene()
    b = MeshBuilder("V10_Canteen_Lv2")
    # Flagstone stone patio slab
    b.box((5.2, 4.1, 0.10), (0, 0, 0.05), color="stone_paver")
    # Stone tile grid lines accents (subtle beveled tiles)
    for ix in (-1.6, 0.0, 1.6):
        for iy in (-1.1, 0.0, 1.1):
            b.box((1.42, 0.96, 0.03), (ix, iy, 0.105), color="stone_light" if (int(ix + iy) % 2 == 0) else "stone_paver")

    # 4 timber awning posts covering the back-left dining zone
    ax0, ax1 = -2.15, 0.85
    ay0, ay1 = -1.65, 0.45
    h_back, h_front = 2.65, 2.20
    for px, py, ph in [(ax0, ay0, h_back), (ax1, ay0, h_back), (ax0, ay1, h_front), (ax1, ay1, h_front)]:
        b.box((0.20, 0.20, 0.24), (px, py, 0.22), color="stone_dark")
        b.box((0.15, 0.15, ph), (px, py, 0.10 + ph * 0.5), color="wood_dark")
    # Cross beams
    b.box((ax1 - ax0 + 0.30, 0.14, 0.14), ((ax0 + ax1) * 0.5, ay0, h_back), color="wood_dark")
    b.box((ax1 - ax0 + 0.30, 0.14, 0.14), ((ax0 + ax1) * 0.5, ay1, h_front), color="wood_dark")

    # Striped terracotta & cream sloped canvas awning (9 crisp strips!)
    n_stripes = 9
    span_x = (ax1 - ax0) + 0.48
    strip_w = span_x / n_stripes
    slope_deg = math.degrees(math.atan2(h_back - h_front, ay1 - ay0))
    depth_roof = math.hypot(ay1 - ay0, h_back - h_front) + 0.36
    mid_y = (ay0 + ay1) * 0.5
    mid_z = 0.10 + (h_back + h_front) * 0.5 + 0.08
    for i in range(n_stripes):
        sx = (ax0 - 0.24) + (i + 0.5) * strip_w
        col = "awning_orange" if i % 2 == 0 else "awning_cream"
        b.box((strip_w - 0.01, depth_roof, 0.07), (sx, mid_y, mid_z), (-slope_deg, 0, 0), col)
        # Front hanging valance flap
        b.box((strip_w - 0.01, 0.05, 0.24), (sx, ay1 + 0.16, h_front - 0.02), color=col)

    # 2 Picnic Tables (one under awning left, one front-center)
    add_picnic_table(b, -0.75, -0.60, z0=0.12, rot_z=0.0, scale=0.92)
    add_picnic_table(b, -0.45, 1.05, z0=0.12, rot_z=0.0, scale=0.92)

    # Bread & Coffee side counter (right side: +X)
    cx, cy = 1.65, -0.35
    b.box((0.92, 1.75, 0.88), (cx, cy, 0.10 + 0.44), color="wood_warm")
    b.box((1.02, 1.85, 0.08), (cx, cy, 0.10 + 0.90), color="wood_light")
    # Bread basket with golden baguettes
    b.box((0.46, 0.54, 0.24), (cx - 0.05, cy - 0.42, 0.10 + 1.05), color="wood_plank")
    for bo in (-0.12, 0.0, 0.12):
        b.cyl(0.065, 0.055, 0.44, 6, (cx - 0.05 + bo, cy - 0.42, 0.10 + 1.24), (14, 8, 0), color="bread_gold")
    # Coffee pot & cups
    b.cyl(0.11, 0.08, 0.26, 7, (cx, cy + 0.35, 0.10 + 1.07), color="iron_dark")
    b.cyl(0.05, 0.055, 0.10, 6, (cx - 0.24, cy + 0.48, 0.10 + 0.99), color="ceramic_white")
    # Barrel beside counter
    add_barrel(b, 1.85, 1.05, z0=0.10, scale=0.92)

    # 3 Corner flower boxes
    add_flower_box(b, -2.15, 1.55, z0=0.10, w=1.0, d=0.40, rot_z=0.0, seed=11)
    add_flower_box(b, 1.25, 1.85, z0=0.10, w=1.0, d=0.40, rot_z=0.0, seed=12)
    add_flower_box(b, 2.25, -1.55, z0=0.10, w=0.85, d=0.40, rot_z=90.0, seed=13)

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Canteen_Lv2", [mesh],
        sockets={
            "Socket_LanternCenter": (-0.65, 0.45, 2.05),
            "Socket_GroundGlow": (-0.65, 0.45, 0.12),
            "Socket_Seat_1": (-1.10, -0.60, 0.50),
            "Socket_Seat_2": (-0.40, -0.60, 0.50),
            "Socket_Seat_3": (-0.80, 1.05, 0.50),
            "Socket_Seat_4": (-0.10, 1.05, 0.50),
        },
        tex_size=512, ao_preset="warm", ao_strength=0.48, ao_dist=0.50, ao_jobs=ao_jobs
    )


def build_canteen_lv3(ao_jobs):
    """Fig.2 Lv.3: Vine-covered pergola terrace canteen (4 tables + L-bar + espresso + apple baskets)."""
    reset_scene()
    b = MeshBuilder("V10_Canteen_Lv3")
    # Stone terrace base
    b.box((6.0, 4.8, 0.12), (0, 0, 0.06), color="stone_paver")
    for ix in (-2.0, -0.65, 0.70, 2.05):
        for iy in (-1.5, 0.0, 1.5):
            b.box((1.22, 1.26, 0.025), (ix, iy, 0.125), color="stone_light" if (int(ix + iy) % 2 == 0) else "stone_paver")

    # Heavy timber pergola posts (6 posts)
    posts = [(-2.65, -2.05), (0.15, -2.05), (2.65, -2.05), (-2.65, 0.65), (0.15, 0.65), (2.65, 0.65)]
    h_p = 2.65
    for px, py in posts:
        b.box((0.22, 0.22, 0.24), (px, py, 0.22), color="stone_dark")
        b.box((0.17, 0.17, h_p), (px, py, 0.12 + h_p * 0.5), color="wood_dark")
    # Top beams
    for py in (-2.05, 0.65):
        b.box((5.75, 0.18, 0.18), (0.0, py, h_p + 0.12), color="wood_dark")
    # Pergola cross rafters (9 rafters spanning Y)
    for i in range(9):
        rx = -2.55 + i * (5.10 / 8.0)
        b.box((0.11, 3.25, 0.12), (rx, -0.70, h_p + 0.25), color="wood_warm")

    # Lush vines draped across pergola roof & posts
    rng = random.Random(303)
    for i in range(18):
        vx = rng.uniform(-2.6, 2.5)
        vy = rng.uniform(-2.1, 0.8)
        vz = h_p + rng.uniform(0.24, 0.42)
        col = "leaf_green" if i % 3 != 0 else ("leaf_light" if i % 2 == 0 else "leaf_dark")
        b.icosphere(rng.uniform(0.26, 0.42), 1, (vx, vy, vz), (1.3, 1.1, 0.55), color=col)
    # 3 hanging flower baskets under rafters
    for bx, by in [(-1.35, 0.65), (1.40, 0.65), (-2.65, -0.70)]:
        b.cyl(0.02, 0.02, 0.42, 4, (bx, by, h_p - 0.10), color="iron_dark")
        b.cyl(0.14, 0.22, 0.18, 6, (bx, by, h_p - 0.36), color="wood_warm")
        b.icosphere(0.24, 1, (bx, by, h_p - 0.24), (1.1, 1.1, 0.7), color="leaf_light")
        b.icosphere(0.09, 1, (bx + 0.08, by + 0.06, h_p - 0.14), color="flower_pink")

    # Low X-braced wooden railings on left & front-left
    b.box((0.10, 2.70, 0.08), (-2.65, -0.70, 0.82), color="wood_warm")
    b.box((0.10, 2.70, 0.08), (-2.65, -0.70, 0.30), color="wood_warm")
    b.box((1.80, 0.10, 0.08), (-1.75, 2.15, 0.82), color="wood_warm")
    b.box((1.80, 0.10, 0.08), (-1.75, 2.15, 0.30), color="wood_warm")
    b.box((0.14, 0.14, 0.78), (-2.65, 2.15, 0.51), color="wood_dark")
    b.box((0.14, 0.14, 0.78), (-0.85, 2.15, 0.51), color="wood_dark")

    # 4 Dining tables + round stools (2x2 on left-center)
    for tx, ty in [(-1.75, -1.05), (-0.45, -1.05), (-1.75, 0.85), (-0.45, 0.85)]:
        b.box((0.95, 0.72, 0.07), (tx, ty, 0.12 + 0.70), color="wood_light")
        b.box((0.12, 0.12, 0.70), (tx, ty, 0.12 + 0.35), color="wood_dark")
        for sy in (-0.56, 0.56):
            b.cyl(0.18, 0.18, 0.06, 7, (tx, ty + sy, 0.12 + 0.42), color="wood_warm")
            b.cyl(0.05, 0.05, 0.42, 5, (tx, ty + sy, 0.12 + 0.21), color="wood_dark")

    # L-shaped bar counter (right side)
    b.box((0.90, 2.55, 0.92), (1.95, -0.60, 0.12 + 0.46), color="wood_warm")
    b.box((1.00, 2.65, 0.08), (1.95, -0.60, 0.12 + 0.94), color="wood_light")
    b.box((1.55, 0.82, 0.92), (1.15, -1.45, 0.12 + 0.46), color="wood_warm")
    b.box((1.65, 0.92, 0.08), (1.15, -1.45, 0.12 + 0.94), color="wood_light")
    # Glass pastry display case + espresso machine + red apple baskets!
    b.box((0.68, 0.48, 0.42), (1.05, -1.42, 0.12 + 1.19), color="glass_sky")
    b.box((0.52, 0.34, 0.10), (1.05, -1.42, 0.12 + 1.08), color="bread_gold")
    b.box((0.46, 0.42, 0.44), (1.95, -1.30, 0.12 + 1.20), color="iron_mid")
    # 2 Red apple baskets on counter
    for ax, ay in [(1.95, -0.35), (1.95, 0.30)]:
        b.cyl(0.20, 0.26, 0.22, 7, (ax, ay, 0.12 + 1.09), color="wood_plank")
        for da in ((-0.08, 0.06), (0.08, 0.06), (0.0, -0.07), (0.0, 0.02)):
            b.icosphere(0.085, 1, (ax + da[0], ay + da[1], 0.12 + 1.24), color="apple_red")

    # Lush perimeter flower planters
    add_flower_box(b, -1.75, 2.25, z0=0.12, w=1.65, d=0.45, seed=31)
    add_flower_box(b, 1.65, 2.15, z0=0.12, w=1.75, d=0.45, seed=32)
    add_flower_box(b, -2.80, 1.35, z0=0.12, w=1.20, d=0.42, rot_z=90.0, seed=33)

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Canteen_Lv3", [mesh],
        sockets={
            "Socket_LanternCenter": (0.15, 0.65, 2.35),
            "Socket_GroundGlow": (0.15, 0.65, 0.14),
            "Socket_AppleFeed": (1.95, 0.30, 1.35),
            "Socket_Seat_1": (-1.75, -1.60, 0.54),
            "Socket_Seat_2": (-0.45, -1.60, 0.54),
            "Socket_Seat_3": (-1.75, 0.30, 0.54),
            "Socket_Seat_4": (-0.45, 0.30, 0.54),
            "Socket_Seat_5": (-1.75, 1.40, 0.54),
            "Socket_Seat_6": (-0.45, 1.40, 0.54),
        },
        tex_size=512, ao_preset="warm", ao_strength=0.48, ao_dist=0.52, ao_jobs=ao_jobs
    )


def build_canteen_lv4(ao_jobs):
    """Fig.2 Lv.4: Sunlit red-tile & skylight garden restaurant (6 checkered tables + buffet dessert counter)."""
    reset_scene()
    b = MeshBuilder("V10_Canteen_Lv4")
    # Grand stone terrace base
    b.box((6.5, 5.2, 0.14), (0, 0, 0.07), color="stone_paver")
    for ix in (-2.2, -0.75, 0.75, 2.2):
        for iy in (-1.7, 0.0, 1.7):
            b.box((1.35, 1.45, 0.025), (ix, iy, 0.145), color="stone_light" if (int(ix + iy) % 2 == 0) else "stone_paver")

    # Timber structure columns
    h_eave = 2.60
    cols = [(-2.95, -2.25), (0.0, -2.25), (2.95, -2.25), (-2.95, 0.55), (0.0, 0.55), (2.95, 0.55)]
    for px, py in cols:
        b.box((0.24, 0.24, 0.28), (px, py, 0.24), color="stone_dark")
        b.box((0.18, 0.18, h_eave), (px, py, 0.14 + h_eave * 0.5), color="wood_dark")
    # Horizontal roof fascia beams
    b.box((6.25, 0.18, 0.18), (0.0, -2.25, h_eave + 0.10), color="wood_dark")
    b.box((6.25, 0.18, 0.18), (0.0, 0.55, h_eave + 0.10), color="wood_dark")

    # Left Wing: Ribbed Warm Terracotta Red-Tile Pitched Roof (-3.25..+0.25)
    b.prism_roof(3.55, 3.25, 1.15, center=(-1.48, -0.85, h_eave + 0.18), color="terracotta")
    # Terracotta tile ridge cap + roof ribs for crisp silhouette
    b.cyl(0.11, 0.11, 3.65, 6, (-1.48, -0.85, h_eave + 1.33), (0, 90, 0), color="terracotta_lt")
    for i in range(8):
        rx = -3.05 + i * 0.45
        b.box((0.14, 1.75, 0.08), (rx, -0.02, h_eave + 0.72), (-35, 0, 0), "terracotta_lt")
        b.box((0.14, 1.75, 0.08), (rx, -1.68, h_eave + 0.72), (35, 0, 0), "terracotta_lt")

    # Right Wing: Timber-Framed Clear Glass Skylight Conservatory Roof (+0.25..+3.20)
    b.prism_roof(2.95, 3.15, 0.98, center=(1.70, -0.85, h_eave + 0.18), color="glass_sky")
    # Timber skylight mullions
    b.box((3.05, 0.14, 0.14), (1.70, -0.85, h_eave + 1.16), color="wood_dark")
    for i in range(5):
        mx = 0.35 + i * 0.68
        b.box((0.10, 1.78, 0.10), (mx, -0.04, h_eave + 0.66), (-32, 0, 0), "wood_dark")
        b.box((0.10, 1.78, 0.10), (mx, -1.66, h_eave + 0.66), (32, 0, 0), "wood_dark")

    # Festive triangular bunting flags across front eave!
    flag_cols = ["cloth_red", "flower_yellow", "flower_blue", "flower_pink", "leaf_light"]
    for i in range(11):
        fx = -2.65 + i * 0.53
        b.cyl(0.14, 0.01, 0.24, 3, (fx, 0.62, h_eave - 0.06), (0, 180, 0), color=flag_cols[i % len(flag_cols)])

    # 6 Checkered Cafe Tables + Chairs (2 rows x 3 cols? Wait: left/front garden seating = 4 under/front + 2 inner = 6!)
    # Let's place 6 tables neatly (4 on left-center + 2 front terrace, keeping right side clear for grand buffet!)
    table_pts = [
        (-2.05, -1.35), (-0.55, -1.35),
        (-2.05, 0.25),  (-0.55, 0.25),
        (-1.85, 1.65),  (0.15, 1.65),
    ]
    for tx, ty in table_pts:
        add_cafe_table_checkered(b, tx, ty, z0=0.14)

    # Grand L-shaped Buffet Dessert Counter (right wing)
    b.box((0.95, 2.85, 0.92), (2.15, -0.55, 0.14 + 0.46), color="wood_warm")
    b.box((1.05, 2.95, 0.08), (2.15, -0.55, 0.14 + 0.94), color="ceramic_white")
    # Buffet Pies, Tiered Cake, Apple Basket, Coffee Urn!
    b.cyl(0.24, 0.22, 0.10, 8, (2.15, -1.45, 0.14 + 1.03), color="bread_gold")
    b.cyl(0.22, 0.20, 0.12, 8, (2.15, -0.82, 0.14 + 1.04), color="bread_gold")
    # Tiered strawberry cake
    b.cyl(0.24, 0.24, 0.16, 8, (2.15, -0.15, 0.14 + 1.06), color="cake_cream")
    b.cyl(0.15, 0.15, 0.14, 8, (2.15, -0.15, 0.14 + 1.21), color="cake_cream")
    b.icosphere(0.06, 1, (2.15, -0.15, 0.14 + 1.32), color="cake_berry")
    # Red apple basket
    b.cyl(0.20, 0.26, 0.22, 7, (2.15, 0.48, 0.14 + 1.09), color="wood_plank")
    for da in ((-0.07, 0.06), (0.07, 0.06), (0.0, -0.06)):
        b.icosphere(0.085, 1, (2.15 + da[0], 0.48 + da[1], 0.14 + 1.24), color="apple_red")
    # Coffee urn
    b.cyl(0.16, 0.15, 0.42, 8, (2.15, -1.95, 0.14 + 1.18), color="steel_bright")

    # A-frame chalkboard menu sign (front-right entrance)
    b.box((0.48, 0.08, 0.72), (1.75, 1.55, 0.14 + 0.36), (-12, 0, -18), "wood_dark")
    b.box((0.38, 0.09, 0.56), (1.75, 1.56, 0.14 + 0.38), (-12, 0, -18), "chalk_dark")

    # Lush flower boxes framing front & sides
    add_flower_box(b, -2.55, 2.35, z0=0.14, w=1.25, d=0.45, seed=41)
    add_flower_box(b, -0.85, 2.35, z0=0.14, w=1.25, d=0.45, seed=42)
    add_flower_box(b, 2.15, 2.25, z0=0.14, w=1.45, d=0.45, seed=43)
    add_flower_box(b, -3.05, 1.35, z0=0.14, w=1.30, d=0.42, rot_z=90.0, seed=44)

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Canteen_Lv4", [mesh],
        sockets={
            "Socket_LanternCenter": (0.0, 0.55, 2.45),
            "Socket_GroundGlow": (0.0, 0.55, 0.16),
            "Socket_AppleFeed": (2.15, 0.48, 1.40),
            "Socket_Seat_1": (-2.05, -1.35, 0.56),
            "Socket_Seat_2": (-0.55, -1.35, 0.56),
            "Socket_Seat_3": (-2.05, 0.25, 0.56),
            "Socket_Seat_4": (-0.55, 0.25, 0.56),
            "Socket_Seat_5": (-1.85, 1.65, 0.56),
            "Socket_Seat_6": (0.15, 1.65, 0.56),
        },
        tex_size=512, ao_preset="warm", ao_strength=0.48, ao_dist=0.55, ao_jobs=ao_jobs
    )


def build_blacksmith(ao_jobs):
    """Open-air Blacksmith (Stone hearth forge + glowing embers + iron anvil on stump + tool rack + quench barrel)."""
    reset_scene()
    b = MeshBuilder("V10_Blacksmith")
    # Compact cobble hearth base pad
    b.box((3.2, 2.6, 0.08), (0, 0, 0.04), color="stone_paver")
    for px, py in [(-1.0, 0.7), (0.2, 0.8), (1.0, -0.6), (-0.8, -0.7)]:
        b.box((0.72, 0.56, 0.025), (px, py, 0.085), (0, 0, px * 15), "stone_light")

    # Stone Forge Furnace (back-right: +0.65, -0.55)
    fx, fy = 0.65, -0.55
    b.box((1.35, 1.15, 0.92), (fx, fy, 0.08 + 0.46), color="stone_mid")
    # Arched hood + tapered stone chimney
    b.box((1.22, 1.02, 0.68), (fx, fy - 0.04, 0.08 + 1.24), color="stone_light")
    b.cyl(0.46, 0.30, 1.05, 4, (fx, fy - 0.08, 0.08 + 2.08), (0, 0, 45), color="stone_mid")
    b.box((0.68, 0.68, 0.10), (fx, fy - 0.08, 0.08 + 2.62), color="stone_dark")
    # Recessed dark firebox & glowing orange-gold coal embers facing front (+Y)
    b.box((0.78, 0.45, 0.48), (fx, fy + 0.34, 0.08 + 1.12), color="coal_dark")
    b.icosphere(0.28, 1, (fx, fy + 0.38, 0.08 + 0.96), (1.2, 0.8, 0.55), color="ember_orange")
    b.icosphere(0.18, 1, (fx - 0.12, fy + 0.42, 0.08 + 1.02), (1.0, 0.7, 0.5), color="ember_gold")
    b.icosphere(0.16, 1, (fx + 0.14, fy + 0.40, 0.08 + 1.00), (1.0, 0.7, 0.5), color="ember_gold")

    # Classic Horned Iron Anvil on Stout Oak Stump (front-left: -0.35, +0.42)
    ax, ay = -0.35, 0.42
    b.cyl(0.32, 0.30, 0.54, 8, (ax, ay, 0.08 + 0.27), color="wood_bark")
    b.cyl(0.28, 0.28, 0.04, 8, (ax, ay, 0.08 + 0.55), color="wood_cut")
    # Anvil base, waist, face & horn
    b.box((0.52, 0.34, 0.12), (ax, ay, 0.08 + 0.62), color="iron_dark")
    b.box((0.36, 0.24, 0.16), (ax, ay, 0.08 + 0.76), color="iron_dark")
    b.box((0.68, 0.32, 0.16), (ax, ay, 0.08 + 0.92), color="iron_mid")
    b.cyl(0.13, 0.02, 0.34, 6, (ax + 0.48, ay, 0.08 + 0.94), (0, 90, 0), color="iron_mid")
    # Hammer resting on anvil
    b.cyl(0.028, 0.028, 0.42, 5, (ax - 0.12, ay + 0.06, 0.08 + 1.03), (0, 82, 22), color="wood_warm")
    b.box((0.10, 0.18, 0.10), (ax + 0.08, ay + 0.10, 0.08 + 1.06), (0, 0, 22), color="iron_dark")

    # Wooden Tool Rack (left-back: -1.10, -0.45) holding Axe, Shovel & Scythe Blade!
    rx, ry = -1.10, -0.45
    b.box((0.92, 0.10, 0.09), (rx, ry, 0.08 + 1.15), color="wood_dark")
    b.box((0.92, 0.10, 0.09), (rx, ry, 0.08 + 0.48), color="wood_dark")
    for ox in (-0.42, 0.42):
        b.box((0.10, 0.12, 1.32), (rx + ox, ry, 0.08 + 0.66), color="wood_dark")
        b.box((0.12, 0.42, 0.10), (rx + ox, ry, 0.08 + 0.05), color="wood_dark")
    # Axe
    b.cyl(0.03, 0.03, 1.05, 5, (rx - 0.24, ry + 0.10, 0.08 + 0.62), (6, 0, 0), color="wood_light")
    b.box((0.22, 0.06, 0.16), (rx - 0.16, ry + 0.14, 0.08 + 1.05), color="steel_bright")
    # Shovel
    b.cyl(0.03, 0.03, 1.08, 5, (rx, ry + 0.10, 0.08 + 0.64), (6, 0, 0), color="wood_light")
    b.box((0.20, 0.05, 0.26), (rx, ry + 0.12, 0.08 + 0.22), color="steel_bright")
    # Blade / Scythe
    b.cyl(0.03, 0.03, 1.05, 5, (rx + 0.24, ry + 0.10, 0.08 + 0.62), (6, 0, 0), color="wood_light")
    b.box((0.32, 0.05, 0.11), (rx + 0.36, ry + 0.14, 0.08 + 1.04), (0, 0, -18), color="steel_bright")

    # Quench Water Barrel (front-right: +1.05, +0.48)
    add_barrel(b, 1.05, 0.48, z0=0.08, scale=0.88, water_top=True)

    # Coal pile beside forge
    for cx, cy, cr in [(0.05, -0.82, 0.16), (0.20, -0.92, 0.13), (-0.08, -0.94, 0.12)]:
        b.icosphere(cr, 1, (cx, cy, 0.08 + cr * 0.65), color="coal_dark")

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Blacksmith", [mesh],
        sockets={
            "Socket_VFX": (0.65, -0.15, 1.15),
            "Socket_AnvilVFX": (-0.35, 0.42, 1.12),
            "Socket_Output": (-0.35, 0.95, 0.55),
        },
        tex_size=512, ao_preset="cool", ao_strength=0.50, ao_dist=0.48, ao_jobs=ao_jobs
    )


def build_sawmill(ao_jobs):
    """Open-air Sawmill (Timber lean-to shelter + log bench + separate rotating Pivot_SawBlade + stacked logs & planks)."""
    reset_scene()
    b = MeshBuilder("V10_Sawmill_Base")
    # 4 corner posts + tilted plank lean-to canopy (open on all 4 sides)
    for px, py, ph in [(-1.35, -0.95, 2.25), (1.35, -0.95, 2.25), (-1.35, 0.75, 1.85), (1.35, 0.75, 1.85)]:
        b.box((0.15, 0.15, ph), (px, py, ph * 0.5), color="wood_dark")
    # Sloped wood plank roof
    b.box((3.15, 2.15, 0.10), (0.0, -0.10, 2.12), (-13, 0, 0), color="wood_warm")
    for i in range(6):
        b.box((3.20, 0.30, 0.04), (0.0, -0.95 + i * 0.34, 2.34 - i * 0.075), (-13, 0, 0), "wood_plank" if i % 2 == 0 else "wood_light")

    # Heavy saw carriage bench
    b.box((2.15, 0.78, 0.12), (0.0, -0.05, 0.82), color="wood_warm")
    for ox in (-0.88, 0.88):
        for oy in (-0.28, 0.28):
            b.box((0.11, 0.11, 0.80), (ox, -0.05 + oy, 0.40), color="wood_dark")
    # Log being sawn on bench
    b.cyl(0.18, 0.17, 1.65, 8, (-0.18, -0.05, 1.02), (0, 90, 0), color="wood_bark")
    b.cyl(0.16, 0.16, 0.04, 8, (0.65, -0.05, 1.02), (0, 90, 0), color="wood_cut")
    b.cyl(0.16, 0.16, 0.04, 8, (-1.01, -0.05, 1.02), (0, 90, 0), color="wood_cut")

    # Stacked raw logs in front-left (-1.15, +1.05)
    for row_z, xs in [(0.16, (-0.34, 0.0, 0.34)), (0.44, (-0.17, 0.17))]:
        for ox in xs:
            b.cyl(0.16, 0.16, 1.25, 7, (-1.15 + ox * 0.65, 1.15, row_z), (0, 90, 28), color="wood_bark")
            b.cyl(0.14, 0.14, 0.04, 7, (-0.58 + ox * 0.65, 1.44, row_z), (0, 90, 28), color="wood_cut")

    # Stacked cut fresh planks on right (+1.15, +0.95)
    for k in range(4):
        b.box((0.95, 0.32, 0.07), (1.05, 0.95, 0.04 + k * 0.08), (0, 0, -10), "wood_cut" if k % 2 == 0 else "wood_light")

    base_mesh = b.join_mesh("MeshBody")

    # Separate rotating circular saw blade (Pivot_SawBlade)
    sb = MeshBuilder("Pivot_SawBlade")
    sb.cyl(0.34, 0.34, 0.035, 12, (0, 0, 0), (90, 0, 0), color="steel_bright")
    sb.cyl(0.09, 0.09, 0.06, 8, (0, 0, 0), (90, 0, 0), color="iron_dark")
    saw_mesh = sb.join_mesh("Pivot_SawBlade")
    saw_mesh.location = Vector((0.35, -0.05, 0.96))
    saw_mesh.parent = base_mesh

    export_asset(
        "V10_Sawmill", [base_mesh, saw_mesh],
        sockets={
            "Socket_VFX": (0.35, -0.05, 1.10),
            "Socket_Output": (1.05, 0.95, 0.50),
        },
        tex_size=512, ao_preset="warm", ao_strength=0.46, ao_dist=0.45, ao_jobs=ao_jobs
    )


def build_wood_bridge(ao_jobs):
    """Arched wooden plank bridge spanning North-South (Y axis = 5.8m, width X = 3.4m)."""
    reset_scene()
    b = MeshBuilder("V10_WoodBridge")
    span_y = 5.8
    width_x = 3.3
    n_planks = 15

    # Arched transverse wooden deck planks
    for i in range(n_planks):
        t = (i + 0.5) / n_planks  # 0..1
        py = (t - 0.5) * span_y
        arch_z = 0.24 * math.sin(t * math.pi)
        slope = math.degrees(math.atan2(0.24 * math.pi / span_y * math.cos(t * math.pi), 1.0))
        col = "wood_plank" if i % 3 != 0 else ("wood_light" if i % 2 == 0 else "wood_warm")
        b.box((width_x, span_y / n_planks - 0.04, 0.11), (0.0, py, arch_z + 0.055), (slope, 0, 0), col)

    # 2 stout side deck stringer curbs + 4 vertical posts + double handrails on each side
    for sx in (-width_x * 0.5 + 0.10, width_x * 0.5 - 0.10):
        # Stringer segments (3 arch pieces)
        for seg_y, seg_z, rot_x in [(-1.85, 0.14, 7), (0.0, 0.25, 0), (1.85, 0.14, -7)]:
            b.box((0.18, 2.05, 0.20), (sx, seg_y, seg_z), (rot_x, 0, 0), "wood_dark")
        # 4 posts per side
        post_ys = [-2.65, -0.90, 0.90, 2.65]
        for py in post_ys:
            t = (py / span_y) + 0.5
            az = 0.24 * math.sin(max(0.0, min(1.0, t)) * math.pi)
            b.box((0.20, 0.20, 0.98), (sx, py, az + 0.48), color="wood_dark")
            b.box((0.24, 0.24, 0.08), (sx, py, az + 0.99), color="wood_warm")
        # Handrails connecting posts
        for i in range(3):
            y0, y1 = post_ys[i], post_ys[i + 1]
            t0, t1 = (y0 / span_y) + 0.5, (y1 / span_y) + 0.5
            z0 = 0.24 * math.sin(t0 * math.pi)
            z1 = 0.24 * math.sin(t1 * math.pi)
            dy = y1 - y0
            dz = z1 - z0
            ang = math.degrees(math.atan2(dz, dy))
            length = math.hypot(dy, dz) + 0.06
            for rail_h in (0.86, 0.50):
                b.box((0.11, length, 0.10), (sx, (y0 + y1) * 0.5, (z0 + z1) * 0.5 + rail_h), (ang, 0, 0), "wood_warm")

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_WoodBridge", [mesh],
        sockets={"Socket_Center": (0.0, 0.0, 0.35)},
        tex_size=512, ao_preset="warm", ao_strength=0.45, ao_dist=0.45, ao_jobs=ao_jobs
    )


def build_waterwheel(ao_jobs):
    """Wooden paddle waterwheel on sleek mossy stone/timber riverbank mount + separate rotating Pivot_Wheel."""
    reset_scene()
    b = MeshBuilder("V10_Waterwheel_Frame")
    # Compact mossy stone riverside pier + timber A-frame axle support
    b.box((0.68, 0.96, 0.88), (-0.64, -0.10, 0.44), color="stone_mid")
    b.box((0.76, 1.04, 0.10), (-0.64, -0.10, 0.92), color="stone_light")
    b.icosphere(0.24, 1, (-0.82, -0.45, 0.22), (1.1, 1.0, 0.7), color="leaf_green")
    # Timber A-frame posts supporting the horizontal axle
    b.box((0.15, 0.15, 1.50), (-0.28, -0.38, 0.75), (-15, 0, 0), color="wood_dark")
    b.box((0.15, 0.15, 1.50), (-0.28, 0.38, 0.75), (15, 0, 0), color="wood_dark")
    b.box((0.15, 0.15, 1.50), (0.64, -0.38, 0.75), (-15, 0, 0), color="wood_dark")
    b.box((0.15, 0.15, 1.50), (0.64, 0.38, 0.75), (15, 0, 0), color="wood_dark")
    # Wooden axle shaft
    b.cyl(0.10, 0.10, 1.35, 8, (0.16, 0.0, 1.30), (0, 90, 0), color="wood_dark")
    frame_mesh = b.join_mesh("MeshBody")

    # Rotating Waterwheel child mesh (Pivot_Wheel centered on axle at (0.18, 0.0, 1.30))
    wb = MeshBuilder("Pivot_Wheel")
    r_outer = 1.22
    r_inner = 0.96
    wheel_w = 0.62
    wb.cyl(0.22, 0.22, wheel_w + 0.10, 8, (0, 0, 0), (0, 90, 0), color="iron_dark")
    n_paddles = 8
    for i in range(n_paddles):
        ang = i * (360.0 / n_paddles)
        rad = math.radians(ang)
        wb.box((0.08, r_outer * 1.92, 0.09), (-wheel_w * 0.42, 0, 0), (ang, 0, 0), color="wood_dark")
        wb.box((0.08, r_outer * 1.92, 0.09), (wheel_w * 0.42, 0, 0), (ang, 0, 0), color="wood_dark")
        py = math.cos(rad) * (r_outer + 0.06)
        pz = math.sin(rad) * (r_outer + 0.06)
        wb.box((wheel_w + 0.08, 0.34, 0.07), (0, py, pz), (ang, 0, 0), color="wood_plank")
        rad_mid = math.radians(ang + 180.0 / n_paddles)
        ry = math.cos(rad_mid) * ((r_outer + r_inner) * 0.5)
        rz = math.sin(rad_mid) * ((r_outer + r_inner) * 0.5)
        seg_len = 2.0 * r_outer * math.sin(math.pi / n_paddles) + 0.05
        for side_x in (-wheel_w * 0.42, wheel_w * 0.42):
            wb.box((0.10, 0.18, seg_len), (side_x, ry, rz), (ang + 180.0 / n_paddles, 0, 0), color="wood_warm")
    wheel_mesh = wb.join_mesh("Pivot_Wheel")
    wheel_mesh.location = Vector((0.18, 0.0, 1.30))
    wheel_mesh.parent = frame_mesh

    export_asset(
        "V10_Waterwheel", [frame_mesh, wheel_mesh],
        sockets={"Socket_VFX": (0.18, 0.0, 0.25)},
        tex_size=512, ao_preset="warm", ao_strength=0.46, ao_dist=0.50, ao_jobs=ao_jobs
    )


def build_wishing_well(ao_jobs):
    """Cobblestone Wishing Well with shingled pitched roof, windlass & bucket."""
    reset_scene()
    b = MeshBuilder("V10_WishingWell")
    # Octagonal cobblestone well wall (base ring + rim)
    b.cyl(0.84, 0.80, 0.80, 8, (0, 0, 0.40), color="stone_mid")
    b.cyl(0.88, 0.88, 0.14, 8, (0, 0, 0.84), color="stone_light")
    # Inner water surface
    b.cyl(0.62, 0.62, 0.08, 8, (0, 0, 0.72), color="water_blue")
    # Decorative protruding stones
    for i in range(6):
        a = math.radians(i * 60 + 15)
        b.box((0.26, 0.22, 0.20), (math.cos(a) * 0.78, math.sin(a) * 0.78, 0.28 + (i % 2) * 0.26), (0, 0, i * 60), "stone_light")
    # Twin roof support posts
    for sx in (-0.72, 0.72):
        b.box((0.14, 0.14, 1.55), (sx, 0, 1.48), color="wood_dark")
    # Pitched shingled roof
    b.prism_roof(1.95, 1.55, 0.72, center=(0, 0, 2.15), color="wood_warm")
    b.cyl(0.08, 0.08, 2.02, 6, (0, 0, 2.88), (0, 90, 0), color="wood_dark")
    # Windlass axle + crank + hanging bucket
    b.cyl(0.07, 0.07, 1.56, 7, (0, 0, 1.55), (0, 90, 0), color="wood_light")
    b.box((0.06, 0.24, 0.06), (0.86, 0.10, 1.55), color="iron_dark")
    b.cyl(0.03, 0.03, 0.45, 5, (0, 0, 1.32), color="rope_tan")
    b.cyl(0.14, 0.19, 0.26, 7, (0, 0, 1.04), color="wood_plank")
    b.cyl(0.195, 0.195, 0.04, 7, (0, 0, 1.12), color="iron_dark")

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_WishingWell", [mesh],
        sockets={"Socket_VFX": (0.0, 0.0, 0.90)},
        tex_size=512, ao_preset="cool", ao_strength=0.45, ao_dist=0.40, ao_jobs=ao_jobs
    )


def build_stage2_arch(ao_jobs):
    """Top-center wooden ranch archway gate (Fig.1 Stage 2 temporary exit)."""
    reset_scene()
    b = MeshBuilder("V10_Stage2Arch")
    span_x = 3.40
    h_post = 2.95
    # 2 stout timber posts + stone bases
    for sx in (-span_x * 0.5, span_x * 0.5):
        b.box((0.46, 0.46, 0.36), (sx, 0, 0.18), color="stone_mid")
        b.box((0.28, 0.28, h_post), (sx, 0, h_post * 0.5), color="wood_dark")
        # Diagonal top knee braces
        sign = -1 if sx > 0 else 1
        b.box((0.14, 0.14, 0.85), (sx + sign * 0.34, 0, h_post - 0.46), (0, sign * 45, 0), color="wood_warm")
    # Heavy protruding top crossbeam + decorative wooden signboard
    b.box((span_x + 1.15, 0.30, 0.30), (0, 0, h_post - 0.06), color="wood_warm")
    b.box((span_x + 1.25, 0.36, 0.10), (0, 0, h_post + 0.12), color="wood_dark")
    b.box((1.55, 0.10, 0.48), (0, 0, h_post - 0.46), color="wood_light")
    # Flanking short fence wings on left & right
    for side in (-1, 1):
        wx = side * (span_x * 0.5 + 0.65)
        b.box((0.18, 0.18, 1.08), (side * (span_x * 0.5 + 1.20), 0, 0.54), color="wood_dark")
        b.box((1.22, 0.09, 0.11), (wx, 0, 0.82), color="wood_warm")
        b.box((1.22, 0.09, 0.11), (wx, 0, 0.40), color="wood_warm")

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_Stage2Arch", [mesh],
        sockets={"Socket_PortalCenter": (0.0, 0.0, 0.50)},
        tex_size=256, ao_preset="warm", ao_strength=0.45, ao_dist=0.45, ao_jobs=ao_jobs
    )


def build_shop_shelter(ao_jobs):
    """Compact cozy wooden gable-roof shop booth behind front display shelves (Fig.1 exact scale)."""
    reset_scene()
    b = MeshBuilder("V10_ShopShelter")
    w_x, d_y = 6.2, 3.0
    h_post = 2.40
    # Low warm timber floor deck
    b.box((w_x + 0.3, d_y + 0.4, 0.08), (0, 0, 0.04), color="wood_light")
    # 4 sturdy corner timber columns + 1 back-center column
    for px in (-w_x * 0.5 + 0.20, 0.0, w_x * 0.5 - 0.20):
        b.box((0.20, 0.20, h_post), (px, -d_y * 0.5 + 0.20, 0.08 + h_post * 0.5), color="wood_dark")
    for px in (-w_x * 0.5 + 0.20, w_x * 0.5 - 0.20):
        b.box((0.20, 0.20, h_post), (px, d_y * 0.5 - 0.20, 0.08 + h_post * 0.5), color="wood_dark")
    # Back wood counter wall (low, cozy)
    b.box((w_x - 0.2, 0.16, 1.15), (0, -d_y * 0.5 + 0.20, 0.08 + 0.58), color="wood_warm")
    # Top beams
    b.box((w_x + 0.3, 0.18, 0.18), (0, d_y * 0.5 - 0.20, h_post + 0.08), color="wood_dark")
    b.box((w_x + 0.3, 0.18, 0.18), (0, -d_y * 0.5 + 0.20, h_post + 0.08), color="wood_dark")
    # Compact cozy planked gable roof (leaves front 4 shelves 100% sunlit!)
    b.prism_roof(w_x + 0.8, d_y + 0.8, 1.25, center=(0, 0, h_post + 0.16), color="wood_warm")
    b.cyl(0.12, 0.12, w_x + 0.9, 6, (0, 0, h_post + 1.42), (0, 90, 0), color="wood_dark")
    for i in range(5):
        t = (i + 0.5) / 5.0
        b.box((w_x + 0.84, 0.34, 0.05), (0, t * (d_y * 0.5 + 0.35), h_post + 1.38 - t * 1.22), (-32, 0, 0),
              "wood_plank" if i % 2 == 0 else "wood_light")
    # Small crates on side of shop (matching Fig.1!)
    b.box((0.62, 0.62, 0.54), (-w_x * 0.5 - 0.45, 0.2, 0.27), (0, 0, 12), "wood_plank")
    b.box((0.52, 0.52, 0.46), (-w_x * 0.5 - 0.55, -0.45, 0.23), (0, 0, -8), "wood_light")

    mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_ShopShelter", [mesh],
        sockets={"Socket_LanternCenter": (0.0, d_y * 0.5 + 0.15, h_post - 0.1)},
        tex_size=512, ao_preset="warm", ao_strength=0.46, ao_dist=0.50, ao_jobs=ao_jobs
    )


def build_creek_meshes(ao_jobs):
    """Builds exact world-space S-curve creek water ribbon (5-strip smooth flowing surface + Socket_FlowCenter!) + sandy banks."""
    # 1. Creek Water Ribbon (5 verts across x 64 segments along X=-24..24, strict +Z normal, embedded Socket_FlowCenter so Unity keeps orientation!)
    reset_scene()
    bm = bmesh.new()
    segs_x = 64
    x_min, x_max = -24.0, 24.0
    v_fracs = (0.0, 0.22, 0.50, 0.78, 1.0)
    z_profile = (0.088, 0.102, 0.108, 0.102, 0.088)
    rows = []
    uv_layer = bm.loops.layers.uv.new("UVMap")
    for i in range(segs_x + 1):
        t = i / segs_x
        ux = x_min + t * (x_max - x_min)
        cz = creek_center_z(ux)
        hw = creek_half_width(ux) + 0.08  # Slight overlap tucked cleanly under sandy banks (zero gap!)
        row_verts = []
        for vf, zp in zip(v_fracs, z_profile):
            uz = cz + (vf * 2.0 - 1.0) * hw
            # Unity (ux, uy, uz) -> Blender (-ux, uz, uy)
            row_verts.append(bm.verts.new((-ux, uz, zp)))
        rows.append((row_verts, t))
    for i in range(segs_x):
        r0, t0 = rows[i]
        r1, t1 = rows[i + 1]
        for k in range(len(v_fracs) - 1):
            # Winding order for strict +Z (upward) normal when bx decreases from r0 to r1: (r0[k], r0[k+1], r1[k+1], r1[k])
            f = bm.faces.new((r0[k], r0[k + 1], r1[k + 1], r1[k]))
            f.smooth = True
            u0 = t0 * 16.0
            u1 = t1 * 16.0
            f.loops[0][uv_layer].uv = (u0, v_fracs[k])
            f.loops[1][uv_layer].uv = (u0, v_fracs[k + 1])
            f.loops[2][uv_layer].uv = (u1, v_fracs[k + 1])
            f.loops[3][uv_layer].uv = (u1, v_fracs[k])
    mesh = bpy.data.meshes.new("MeshBody")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("MeshBody", mesh)
    mat = bpy.data.materials.new("Mat_V10_CreekWater")
    obj.data.materials.append(mat)
    bpy.context.collection.objects.link(obj)
    # CRITICAL: Add Socket_FlowCenter Empty so Unity FBX creates a root parent and NEVER collapses MeshBody onto root!
    emp = bpy.data.objects.new("Socket_FlowCenter", None)
    emp.empty_display_type = 'PLAIN_AXES'
    emp.empty_display_size = 0.2
    emp.location = Vector((0.0, creek_center_z(0.0), 0.12))
    bpy.context.collection.objects.link(emp)

    fbx_path = OUT_DIR / "V10_CreekWater.fbx"
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path), use_selection=True, object_types={'MESH', 'EMPTY'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        mesh_smooth_type='FACE', path_mode='AUTO', embed_textures=False,
    )
    print(f"[BUILT] V10_CreekWater         | {len(mesh.polygons)*2:5d} Tris | world S-curve X=-24..24 Y=0.088..0.108 + Socket_FlowCenter")

    # 2. Creek Sandy Embankments & Riverbed Rocks (BOTH North & South banks forced strict +Z normal!)
    reset_scene()
    b = MeshBuilder("V10_CreekBanks")
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        prev = None
        for i in range(segs_x + 1):
            t = i / segs_x
            ux = x_min + t * (x_max - x_min)
            cz = creek_center_z(ux)
            hw = creek_half_width(ux)
            w_in = hw - 0.18
            w_out = hw + 0.62
            v_in = bm.verts.new((-ux, cz + side * w_in, 0.05))
            v_mid = bm.verts.new((-ux, cz + side * (hw + 0.16), 0.17))
            v_out = bm.verts.new((-ux, cz + side * w_out, 0.02))
            if prev is not None:
                p_in, p_mid, p_out = prev
                if side > 0:
                    bm.faces.new((p_in, p_mid, v_mid, v_in))
                    bm.faces.new((p_mid, p_out, v_out, v_mid))
                else:
                    bm.faces.new((p_mid, p_in, v_in, v_mid))
                    bm.faces.new((p_out, p_mid, v_mid, v_out))
            prev = (v_in, v_mid, v_out)
    b._add_bm(bm, "sand_bank")

    # Smooth river pebbles along both banks (avoiding Left Bridge x=-7.8 & Right Bridge x=+7.8 & Waterwheel x=+3.6)
    rng = random.Random(77)
    for ux in [-16.5, -14.0, -11.8, -4.5, -2.2, 0.6, 5.5, 11.2, 13.8, 16.2]:
        cz = creek_center_z(ux)
        hw = creek_half_width(ux)
        for side in (-1.0, 1.0):
            if abs(ux - 3.6) < 1.8 and side < 0:
                continue
            r = rng.uniform(0.24, 0.42)
            bx = -(ux + rng.uniform(-0.4, 0.4))
            by = cz + side * (hw + rng.uniform(0.08, 0.36))
            b.icosphere(r, 1, (bx, by, r * 0.45), (1.3, 1.0, 0.58), (0, 0, rng.uniform(0, 180)),
                        color="stone_light" if rng.random() > 0.4 else "stone_mid", jitter=0.14, seed=int(ux * 10 + side))
            if rng.random() > 0.35:
                b.icosphere(0.22, 1, (bx + 0.35, by + side * 0.25, 0.16), (1.1, 1.0, 0.8), color="leaf_green")

    bank_mesh = b.join_mesh("MeshBody")
    export_asset(
        "V10_CreekBanks", [bank_mesh], sockets={},
        tex_size=512, ao_preset="warm", ao_strength=0.35, ao_dist=0.35, ground_ao=False,
        skip_pivot_xy=True, skip_pivot_z=True, ao_jobs=ao_jobs
    )


def build_shared_kit(ao_jobs):
    """Pallets, Crops (Wheat/Clover/Alfalfa), Wilderness Obstacles (Rocks/Bushes/Pine), Fences, Ground Pads."""

    # 1. V10_Pallet (1.35m x 1.35m slatted wood pallet)
    reset_scene()
    b = MeshBuilder("V10_Pallet")
    for sy in (-0.52, 0.0, 0.52):
        b.box((1.30, 0.14, 0.09), (0, sy, 0.045), color="wood_dark")
    for i in range(5):
        sy = -0.54 + i * 0.27
        b.box((1.34, 0.20, 0.05), (0, sy, 0.115), color="wood_light" if i % 2 == 0 else "wood_plank")
    m = b.join_mesh("MeshBody")
    export_asset("V10_Pallet", [m], sockets={"Socket_Cargo": (0, 0, 0.14)}, tex_size=256, ao_preset="warm", ao_strength=0.45, ao_dist=0.25, ao_jobs=ao_jobs)

    # 2. V10_Crop_Wheat (2.6m x 4.6m seamless modular dense golden wheat wave tile: 3 lush rows x 8 overlapping multi-stalk sheaves = 24 dense sheaves, ~350 Tris!)
    reset_scene()
    b = MeshBuilder("V10_Crop_Wheat")
    # Slim recessed furrow soil bed (subtle dark brown peeking between thick golden rows — zero raised flower-pot rim!)
    b.box((2.52, 4.52, 0.025), (0, 0, 0.012), color="soil_dark")
    rng = random.Random(101)
    for row in range(3):
        rx = -0.84 + row * 0.84
        for col_i in range(8):
            cy = -1.96 + col_i * 0.56
            h_main = rng.uniform(0.96, 1.24)
            # 3 overlapping splayed golden wheat sheaf pyramids per clump -> lush continuous golden wave!
            b.pyramid_tuft(0.54, 0.48, h_main * 0.68, (rx + rng.uniform(-0.05, 0.05), cy, 0.02),
                           rot=(0, 0, rng.uniform(-18, 18)), lean=(rng.uniform(-0.08, 0.08), rng.uniform(-0.08, 0.08)), color="wheat_stem")
            b.pyramid_tuft(0.48, 0.44, h_main, (rx - 0.14 + rng.uniform(-0.04, 0.04), cy + 0.08, 0.02),
                           rot=(0, 0, rng.uniform(-25, 25)), lean=(-0.14 + rng.uniform(-0.05, 0.05), 0.10), color="wheat_gold")
            b.pyramid_tuft(0.46, 0.44, h_main * 1.04, (rx + 0.14 + rng.uniform(-0.04, 0.04), cy - 0.08, 0.02),
                           rot=(0, 0, rng.uniform(-25, 25)), lean=(0.14 + rng.uniform(-0.05, 0.05), -0.10), color="wheat_light" if (row + col_i) % 2 == 0 else "wheat_gold")
    m = b.join_mesh("MeshBody")
    export_asset("V10_Crop_Wheat", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.34, ao_dist=0.35, ao_jobs=ao_jobs)

    # 3. V10_Crop_Clover (2.6m x 4.6m seamless modular dense emerald mowable pasture grass/clover tile: 3 lush rows x 8 dense 4-blade grass clumps = ~396 Tris!)
    reset_scene()
    b = MeshBuilder("V10_Crop_Clover")
    b.box((2.52, 4.52, 0.025), (0, 0, 0.012), color="soil_dark")
    rng = random.Random(102)
    for row in range(3):
        rx = -0.84 + row * 0.84
        for col_i in range(8):
            cy = -1.96 + col_i * 0.56
            h0 = rng.uniform(0.68, 0.88)
            # 4 splayed vibrant emerald & sunlit-lime grass blades per clump -> unmistakable thick mowable grass!
            b.pyramid_tuft(0.52, 0.48, h0 * 0.90, (rx - 0.14, cy + 0.09, 0.02),
                           rot=(0, 0, rng.uniform(0, 45)), lean=(-0.16, 0.10), color="clover_mid")
            b.pyramid_tuft(0.50, 0.46, h0 * 1.02, (rx + 0.14, cy - 0.09, 0.02),
                           rot=(0, 0, rng.uniform(20, 75)), lean=(0.16, -0.10), color="clover_hi")
            b.pyramid_tuft(0.46, 0.44, h0 * 0.84, (rx + 0.06, cy + 0.14, 0.02),
                           rot=(0, 0, rng.uniform(-30, 30)), lean=(0.08, 0.15), color="leaf_green")
            b.pyramid_tuft(0.44, 0.44, h0 * 0.96, (rx - 0.06, cy - 0.12, 0.02),
                           rot=(0, 0, rng.uniform(-45, 45)), lean=(-0.08, -0.14), color="clover_hi" if (row + col_i) % 2 == 0 else "clover_mid")
    m = b.join_mesh("MeshBody")
    export_asset("V10_Crop_Clover", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.34, ao_dist=0.32, ao_jobs=ao_jobs)

    # 4. V10_Crop_Alfalfa (2.6m x 4.6m seamless modular dense emerald-and-lavender alfalfa tile: 3 lush rows x 8 clumps = ~396 Tris!)
    reset_scene()
    b = MeshBuilder("V10_Crop_Alfalfa")
    b.box((2.52, 4.52, 0.025), (0, 0, 0.012), color="soil_dark")
    rng = random.Random(103)
    for row in range(3):
        rx = -0.84 + row * 0.84
        for col_i in range(8):
            cy = -1.96 + col_i * 0.56
            h0 = rng.uniform(0.74, 0.96)
            # 2 broad fresh-green alfalfa foliage bases + 2 tall lavender-purple flower spires per clump!
            b.pyramid_tuft(0.56, 0.50, h0 * 0.72, (rx - 0.12, cy + 0.08, 0.02),
                           rot=(0, 0, rng.uniform(-20, 20)), lean=(-0.14, 0.08), color="alfalfa_leaf")
            b.pyramid_tuft(0.56, 0.50, h0 * 0.74, (rx + 0.12, cy - 0.08, 0.02),
                           rot=(0, 0, rng.uniform(15, 65)), lean=(0.14, -0.08), color="clover_mid")
            b.pyramid_tuft(0.36, 0.36, h0 * 1.05, (rx - 0.08 + rng.uniform(-0.04, 0.04), cy - 0.06, 0.02),
                           rot=(0, 0, rng.uniform(-25, 25)), lean=(-0.10, -0.06), color="alfalfa_bloom")
            b.pyramid_tuft(0.34, 0.34, h0 * 1.12, (rx + 0.10 + rng.uniform(-0.04, 0.04), cy + 0.09, 0.02),
                           rot=(0, 0, rng.uniform(-25, 25)), lean=(0.10, 0.08), color="alfalfa_hi" if (row + col_i) % 2 == 0 else "alfalfa_bloom")
    m = b.join_mesh("MeshBody")
    export_asset("V10_Crop_Alfalfa", [m], sockets={}, tex_size=256, ao_preset="cool", ao_strength=0.34, ao_dist=0.32, ao_jobs=ao_jobs)

    # 5. V10_WildRockCluster (Crisp faceted gray stone pile + grass tufts — lean 48 Tris for WebGL budget!)
    reset_scene()
    b = MeshBuilder("V10_WildRockCluster")
    b.icosphere(0.72, 1, (0.0, 0.0, 0.42), (1.18, 0.95, 0.76), (8, -6, 18), color="stone_light", jitter=0.18, seed=1)
    b.icosphere(0.46, 1, (0.60, 0.30, 0.26), (1.1, 0.9, 0.72), (-10, 12, 42), color="stone_mid", jitter=0.18, seed=2)
    b.pyramid_tuft(0.48, 0.44, 0.48, (-0.52, 0.38, 0.0), rot=(0, 0, 22), lean=(-0.10, 0.08), color="leaf_green")
    b.pyramid_tuft(0.42, 0.40, 0.42, (0.44, -0.42, 0.0), rot=(0, 0, -35), lean=(0.08, -0.08), color="leaf_light")
    m = b.join_mesh("MeshBody")
    export_asset("V10_WildRockCluster", [m], sockets={}, tex_size=256, ao_preset="cool", ao_strength=0.45, ao_dist=0.40, ao_jobs=ao_jobs)

    # 6. V10_WildBush (Crisp lush low-poly wilderness shrub + wildflower accents — lean 52 Tris!)
    reset_scene()
    b = MeshBuilder("V10_WildBush")
    b.icosphere(0.62, 1, (0.0, 0.0, 0.42), (1.15, 1.05, 0.82), color="leaf_dark", jitter=0.12, seed=21)
    b.icosphere(0.48, 1, (0.46, 0.20, 0.34), (1.05, 1.0, 0.82), color="leaf_green", jitter=0.12, seed=22)
    b.pyramid_tuft(0.55, 0.50, 0.62, (-0.38, -0.22, 0.0), rot=(0, 0, 18), lean=(-0.10, -0.06), color="leaf_light")
    b.pyramid_tuft(0.24, 0.24, 0.24, (0.14, 0.34, 0.52), rot=(0, 0, 40), color="flower_yellow")
    b.pyramid_tuft(0.22, 0.22, 0.22, (-0.26, 0.14, 0.48), rot=(0, 0, 10), color="flower_pink")
    m = b.join_mesh("MeshBody")
    export_asset("V10_WildBush", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.40, ao_dist=0.35, ao_jobs=ao_jobs)

    # 7. V10_PineTree (Chunky 3-tier stylized low-poly conifer matching Fig.1!)
    reset_scene()
    b = MeshBuilder("V10_PineTree")
    b.cyl(0.24, 0.16, 1.10, 6, (0, 0, 0.55), color="wood_bark")
    b.cyl(1.12, 0.18, 1.35, 7, (0, 0, 1.45), color="pine_dark")
    b.cyl(0.88, 0.14, 1.25, 7, (0, 0, 2.25), (0, 0, 25), color="pine_mid")
    b.cyl(0.60, 0.04, 1.10, 7, (0, 0, 3.00), (0, 0, 50), color="pine_tip")
    m = b.join_mesh("MeshBody")
    export_asset("V10_PineTree", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.40, ao_dist=0.45, ao_jobs=ao_jobs)

    # 7b. V10_AppleTree (Ultra-low-poly ~190 Tris lush round orchard tree dotted with red apples — saves 27k Tris vs Meshy A10!)
    reset_scene()
    b = MeshBuilder("V10_AppleTree")
    b.cyl(0.22, 0.15, 1.15, 6, (0, 0, 0.575), color="wood_bark")
    b.icosphere(0.95, 1, (0.0, 0.0, 1.85), (1.05, 1.05, 0.92), color="leaf_green", jitter=0.08, seed=71)
    b.icosphere(0.62, 1, (0.45, 0.32, 2.08), (1.0, 1.0, 0.88), color="leaf_light", jitter=0.06, seed=72)
    b.icosphere(0.56, 1, (-0.42, -0.25, 1.98), (1.0, 1.0, 0.88), color="leaf_dark", jitter=0.06, seed=73)
    # 7 bright red apples nestled on outer canopy
    for ax, ay, az in [(0.75, 0.45, 1.72), (-0.72, 0.40, 1.82), (0.15, 0.88, 1.92), (-0.25, -0.82, 1.75), (0.62, -0.52, 2.05), (-0.58, 0.12, 2.35), (0.28, 0.22, 2.58)]:
        b.icosphere(0.14, 1, (ax, ay, az), color="apple_red")
    m = b.join_mesh("MeshBody")
    export_asset("V10_AppleTree", [m], sockets={"Socket_VFX": (0.0, 0.0, 1.80)}, tex_size=256, ao_preset="warm", ao_strength=0.38, ao_dist=0.42, ao_jobs=ao_jobs)

    # 8. V10_FenceSeg_White (2.0m white ranch fence segment for Chicken Pen, Fig.1)
    reset_scene()
    b = MeshBuilder("V10_FenceSeg_White")
    for px in (-0.95, 0.0, 0.95):
        b.box((0.12, 0.12, 0.92), (px, 0, 0.46), color="white_wood")
    b.box((2.0, 0.07, 0.12), (0, 0, 0.72), color="white_wood")
    b.box((2.0, 0.07, 0.12), (0, 0, 0.34), color="white_wood")
    m = b.join_mesh("MeshBody")
    export_asset("V10_FenceSeg_White", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.32, ao_dist=0.22, ao_jobs=ao_jobs)

    # 9. V10_FenceSeg_Wood (2.0m warm ranch wood fence segment for Sheep & Cow Pens, Fig.1)
    reset_scene()
    b = MeshBuilder("V10_FenceSeg_Wood")
    for px in (-0.95, 0.0, 0.95):
        b.box((0.14, 0.14, 1.02), (px, 0, 0.51), color="wood_dark")
    b.box((2.0, 0.08, 0.13), (0, 0, 0.78), color="wood_warm")
    b.box((2.0, 0.08, 0.13), (0, 0, 0.38), color="wood_warm")
    m = b.join_mesh("MeshBody")
    export_asset("V10_FenceSeg_Wood", [m], sockets={}, tex_size=256, ao_preset="warm", ao_strength=0.38, ao_dist=0.25, ao_jobs=ao_jobs)

    # 10. V10_PadRing (White & orange concentric circle ground pad matching Fig.1!)
    reset_scene()
    b = MeshBuilder("V10_PadRing")
    b.ring_flat(0.56, 0.76, segs=24, z=0.025, color="pad_white")
    b.ring_flat(0.32, 0.56, segs=24, z=0.022, color="pad_orange")
    b.ring_flat(0.02, 0.32, segs=16, z=0.020, color="pad_white")
    m = b.join_mesh("MeshBody")
    export_asset("V10_PadRing", [m], sockets={}, tex_size=128, skip_pivot_z=True, skip_ao=True)

    # 11. V10_SlotFrame (Blue square pallet outline matching Fig.1!)
    reset_scene()
    b = MeshBuilder("V10_SlotFrame")
    b.rect_frame_flat(1.75, 1.75, 0.14, z=0.025, color="slot_blue")
    m = b.join_mesh("MeshBody")
    export_asset("V10_SlotFrame", [m], sockets={}, tex_size=128, skip_pivot_z=True, skip_ao=True)

    # 12. V10_CashZone (Emerald green cash zone outline + starter green bill stacks matching Fig.1!)
    reset_scene()
    b = MeshBuilder("V10_CashZone")
    b.rect_frame_flat(2.10, 2.10, 0.16, z=0.025, color="cash_green")
    # Neat starter stacks of green bills on low pallet
    for ix in (-0.42, 0.0, 0.42):
        for iy in (-0.42, 0.0, 0.42):
            stacks = 2 if (abs(ix) + abs(iy) > 0.5) else 3
            for k in range(stacks):
                b.box((0.30, 0.18, 0.07), (ix, iy, 0.04 + k * 0.075), color="cash_bill")
                b.box((0.08, 0.19, 0.075), (ix, iy, 0.04 + k * 0.075), color="cash_band")
    m = b.join_mesh("MeshBody")
    export_asset("V10_CashZone", [m], sockets={"Socket_CashCenter": (0, 0, 0.35)}, tex_size=256, ao_preset="warm", ao_strength=0.30, ao_dist=0.22, ao_jobs=ao_jobs)


def main():
    ao_jobs: list = []
    build_canteen_lv1(ao_jobs)
    build_canteen_lv2(ao_jobs)
    build_canteen_lv3(ao_jobs)
    build_canteen_lv4(ao_jobs)
    build_blacksmith(ao_jobs)
    build_sawmill(ao_jobs)
    build_wood_bridge(ao_jobs)
    build_waterwheel(ao_jobs)
    build_wishing_well(ao_jobs)
    build_stage2_arch(ao_jobs)
    build_shop_shelter(ao_jobs)
    build_creek_meshes(ao_jobs)
    build_shared_kit(ao_jobs)

    AO_CFG_PATH.write_text(json.dumps(ao_jobs, indent=2, ensure_ascii=False), encoding="utf-8", newline="\n")
    print(f"[DONE] Built all V10.0 assets and wrote {len(ao_jobs)} Self-AO bake jobs -> {AO_CFG_PATH}")


if __name__ == "__main__":
    main()
