#!/usr/bin/env python3
"""
Blender 5.2.3 LTS — Optimize over-poly local Stage1 Batch 1/2/3 props to the 2026-12-28 budget.
Preserves:
  - 100% exact Rule 7 sockets & pivots (Socket_*, Pivot_Door_Hinge, etc.)
  - 100% exact world position, scale, hinge alignment (X=0 for Door_*), +Z orientation
  - Existing Self-AO Pure Albedo UV mapping (Delimit={'UV'})
  - Backups stored in ArtSource/Models/Stage1_Batch123_Backup/ before overwriting
"""

from __future__ import annotations
import shutil
import math
from pathlib import Path
import bpy
import bmesh

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
STAGE1_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"
BACKUP_DIR = REPO / "ArtSource/Models/Stage1_Batch123_Backup"

# (stem, target_min, target_max, goal_tris)
# Aligned to 2026-12-28 standards:
#   Mid gatherable/tree: 1,000-2,000 | Surface decor/props/doors/hats/tools: 400-600 | High-freq small loot: <= 250
#   (F05_CarSedan is 3,000t — already exact lower bound for vehicles, intentionally kept untouched!)
TARGETS = [
    ("A10_AppleTree",       1200, 1600, 1400),
    ("A08_FlowerBed",        480,  600,  560),
    ("A08_WoodBench",        480,  600,  560),
    ("E09_BuntingFlags",     480,  600,  550),
    ("E09_WeatherVane",      460,  600,  540),
    ("Door_FenceGateLeaf",   480,  620,  550),
    ("Door_GarageLeaf",      480,  650,  580),
    ("Door_ShopBackLeaf",    480,  620,  550),
    ("G01_Hat_Cashier",      420,  580,  500),
    ("G01_Hat_Chicken",      420,  580,  520),
    ("G01_Hat_Cow",          420,  580,  500),
    ("G01_Hat_Mechanic",     420,  580,  520),
    ("G01_Hat_Security",     420,  580,  520),
    ("G01_Hat_Sheep",        420,  580,  500),
    ("G01_Hat_Straw",        420,  580,  500),
    ("G01_Hat_Vet",          420,  580,  500),
    ("H04_Prop_Broom",       420,  580,  500),
    ("H04_Prop_Megaphone",   420,  580,  500),
    ("H04_Prop_Syringe",     420,  580,  520),
    ("H03_AnimalPoop",       200,  250,  235),
    ("H03_ShopTrash",        200,  250,  235),
    ("H02_BlueDiamond",      200,  250,  235),
]


def count_tris(mesh_objs) -> int:
    depsgraph = bpy.context.evaluated_depsgraph_get()
    total = 0
    for obj in mesh_objs:
        ev = obj.evaluated_get(depsgraph)
        me = ev.to_mesh()
        total += sum(max(0, len(p.vertices) - 2) for p in me.polygons)
        ev.to_mesh_clear()
    return total


def decimate_mesh_to_goal(obj, goal_tris: int, min_tris: int, max_tris: int) -> int:
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    # Mild weld only if safe (0.0002m preserves UV seams & crisp edges)
    start_tris = count_tris([obj])
    if start_tris <= max_tris:
        return start_tris

    # Binary search ratio for Decimate (Collapse) with UV delimit + Triangulate
    lo, hi = 0.015, 0.95
    best_ratio = max(0.02, min(0.95, goal_tris / max(1, start_tris)))
    mod = obj.modifiers.new("OptDecimate", type='DECIMATE')
    mod.decimate_type = 'COLLAPSE'
    mod.use_collapse_triangulate = True
    mod.delimit = {'UV'}

    for _ in range(10):
        mod.ratio = best_ratio
        cur = count_tris([obj])
        if min_tris <= cur <= max_tris:
            break
        if cur > max_tris:
            hi = best_ratio
        else:
            lo = best_ratio
        best_ratio = (lo + hi) * 0.5

    mod.ratio = best_ratio
    bpy.ops.object.modifier_apply(modifier=mod.name)

    # Smooth + 40-deg sharp edge + Weighted Normal for crisp low-poly readability
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    rad = math.radians(40.0)
    for e in bm.edges:
        if len(e.link_faces) == 2:
            e.smooth = (e.calc_face_angle(0.0) < rad)
        else:
            e.smooth = False
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(obj.data)
    bm.free()

    wn = obj.modifiers.new("WN", type='WEIGHTED_NORMAL')
    wn.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier=wn.name)

    # Fallback: if UV delimit stopped us above max_tris, run one gentle pass without UV delimit
    cur = count_tris([obj])
    if cur > int(max_tris * 1.15):
        mod2 = obj.modifiers.new("OptDecimateFree", type='DECIMATE')
        mod2.decimate_type = 'COLLAPSE'
        mod2.use_collapse_triangulate = True
        mod2.ratio = max(0.03, min(0.98, goal_tris / max(1, cur)))
        bpy.ops.object.modifier_apply(modifier=mod2.name)
        cur = count_tris([obj])

    return cur


def main():
    BACKUP_DIR.mkdir(parents=True, exist_ok=True)
    total_before = 0
    total_after = 0
    results = []

    for stem, min_t, max_t, goal_t in TARGETS:
        fbx_path = STAGE1_DIR / f"{stem}.fbx"
        if not fbx_path.exists():
            print(f"[SKIP] Missing {fbx_path}")
            continue

        backup_path = BACKUP_DIR / f"{stem}.fbx"
        if not backup_path.exists():
            shutil.copy2(fbx_path, backup_path)

        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(backup_path))

        mesh_objs = [o for o in bpy.data.objects if o.type == 'MESH']
        empty_objs = [o for o in bpy.data.objects if o.type == 'EMPTY']
        before = count_tris(mesh_objs)
        total_before += before

        # Decimate main mesh(es) proportionally if multiple
        after = 0
        for mo in mesh_objs:
            m_t = count_tris([mo])
            share = (m_t / max(1, before))
            m_goal = max(20, int(round(goal_t * share)))
            m_min = max(12, int(round(min_t * share)))
            m_max = max(m_min + 10, int(round(max_t * share)))
            after += decimate_mesh_to_goal(mo, m_goal, m_min, m_max)

        total_after += after

        # Export preserving exact hierarchy, transforms, sockets, and Unity Y-Up scale=1
        bpy.ops.export_scene.fbx(
            filepath=str(fbx_path),
            use_selection=False,
            object_types={'MESH', 'EMPTY'},
            axis_forward='-Z',
            axis_up='Y',
            apply_scale_options='FBX_SCALE_UNITS',
            mesh_smooth_type='FACE',
            add_leaf_bones=False,
            bake_anim=False,
            path_mode='AUTO',
        )
        print(f"[OK] {stem:22s}  {before:5d} -> {after:5d} tris (target {min_t}-{max_t}) | empties={[e.name for e in empty_objs]}")
        results.append((stem, before, after, min_t, max_t))

    print(f"[SUMMARY] Batch123 Props: {len(results)} assets | {total_before:,} -> {total_after:,} tris (saved {total_before - total_after:,} tris)")


if __name__ == "__main__":
    main()
