"""
Reusable Blender Batch 2/3 Meshy standardization pipeline (100% Meshy rule + IRON LAW 8).
- Extracts FBX + Albedo PNG from ArtSource/Models/Meshy_Raw_Batch2/<id>/ (or zip)
- IRON LAW 8: ZERO extra decimation / remove_doubles / triangulate outside Meshy!
  Preserves 100% lossless Meshy geometry, normals, and UVs.
- Aligns front to Blender +Y (Unity +Z, yaw=0), normalizes metric size, bottom-center pivot (minZ=0)
- For door leaves (kind='door'): shifts pivot to left hinge edge (X=0, Y=0, minZ=0) for InteractiveSwingDoor
- Strips Normal/Metallic/Roughness, keeps 1 clean material slot + 1 pure Albedo PNG
- Embeds Rule 7 Empty Sockets (Scale=1,1,1)
- Writes AO manifest JSON for Tools/Blender/bake_self_ao_to_albedo.py

Usage:
  blender --background --python Tools/Blender/process_meshy_batch2.py -- --ids G01_Hat_Straw,G01_Hat_Vet,...
"""
import argparse, json, math, sys, zipfile
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
RAW_ROOT = REPO / "ArtSource/Models/Meshy_Raw_Batch2"
OUT_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"
OUT_DIR.mkdir(parents=True, exist_ok=True)

# Updated 2026-12-28 budget standard (legacy 100k / 1000-tri limit abolished):
# Complex buildings/vehicles/hubs: 3,000-5,000 Tris | Medium gatherables/props: 1,000-2,000 Tris
# Decor/props/hats/doors: 400-600 Tris | Stacked small cargo/ground clutter: <=200-250 Tris
SPECS = {
    # Batch 2 — Remaining 3 G01职业帽 (400-600 Tris decor budget, 256px Albedo)
    "G01_Hat_Straw":     {"target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.46, "ao_preset": "warm", "ao_strength": 0.34, "ao_dist": 0.18, "ground_ao": False, "kind": "hat"},
    "G01_Hat_Vet":       {"target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.40, "ao_preset": "warm", "ao_strength": 0.28, "ao_dist": 0.16, "ground_ao": False, "kind": "hat"},
    "G01_Hat_Security":  {"target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_preset": "cool", "ao_strength": 0.32, "ao_dist": 0.18, "ground_ao": False, "kind": "hat"},
    # Batch 2 — Modular hinged door leaves (pivot on left hinge edge X=0)
    "Door_FenceGateLeaf":{"target_tris": 450,  "tex_size": 256, "norm_axis": "x",  "target_m": 0.90, "ao_preset": "warm", "ao_strength": 0.42, "ao_dist": 0.25, "ground_ao": False, "kind": "door"},
    "Door_ShopBackLeaf": {"target_tris": 450,  "tex_size": 256, "norm_axis": "z",  "target_m": 2.15, "ao_preset": "warm", "ao_strength": 0.42, "ao_dist": 0.35, "ground_ao": False, "kind": "door"},
    "Door_GarageLeaf":   {"target_tris": 500,  "tex_size": 256, "norm_axis": "z",  "target_m": 2.40, "ao_preset": "warm", "ao_strength": 0.44, "ao_dist": 0.38, "ground_ao": False, "kind": "door"},
    # Batch 2 — H04 Handheld props (400-600 Tris budget)
    "H04_Prop_Syringe":  {"target_tris": 450,  "tex_size": 256, "norm_axis": "max", "target_m": 0.65, "ao_preset": "cool", "ao_strength": 0.28, "ao_dist": 0.16, "ground_ao": False, "kind": "prop"},
    "H04_Prop_Megaphone":{"target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.52, "ao_preset": "warm", "ao_strength": 0.34, "ao_dist": 0.18, "ground_ao": False, "kind": "prop"},
    "H04_Prop_Broom":    {"target_tris": 450,  "tex_size": 256, "norm_axis": "z",  "target_m": 1.15, "ao_preset": "warm", "ao_strength": 0.36, "ao_dist": 0.22, "ground_ao": False, "kind": "prop"},
    # Batch 2 — H03 / H02 Welfare event props (high-frequency small pickups <=250 Tris)
    "H03_ShopTrash":     {"target_tris": 220,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.55, "ao_preset": "cool", "ao_strength": 0.30, "ao_dist": 0.18, "ground_ao": True,  "kind": "ground_prop"},
    "H03_AnimalPoop":    {"target_tris": 200,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.38, "ao_preset": "warm", "ao_strength": 0.34, "ao_dist": 0.14, "ground_ao": True,  "kind": "ground_prop"},
    "H02_BlueDiamond":   {"target_tris": 200,  "tex_size": 256, "norm_axis": "z",  "target_m": 0.45, "ao_preset": "cool", "ao_strength": 0.16, "ao_dist": 0.14, "ground_ao": False, "kind": "pickup"},
    # Batch 3 — Street / Milestone / Vehicle props
    "A08_FlowerBed":     {"target_tris": 550,  "tex_size": 512, "norm_axis": "xy", "target_m": 1.80, "ao_preset": "warm", "ao_strength": 0.44, "ao_dist": 0.35, "ground_ao": True,  "kind": "ground_prop"},
    "A08_WoodBench":     {"target_tris": 500,  "tex_size": 256, "norm_axis": "xy", "target_m": 1.75, "ao_preset": "warm", "ao_strength": 0.44, "ao_dist": 0.35, "ground_ao": True,  "kind": "ground_prop"},
    "E09_BuntingFlags":  {"target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 2.60, "ao_preset": "warm", "ao_strength": 0.30, "ao_dist": 0.30, "ground_ao": True,  "kind": "ground_prop"},
    "E09_WeatherVane":   {"target_tris": 500,  "tex_size": 256, "norm_axis": "z",  "target_m": 2.20, "ao_preset": "warm", "ao_strength": 0.38, "ao_dist": 0.30, "ground_ao": True,  "kind": "ground_prop"},
    "F05_CarSedan":      {"target_tris": 3200, "tex_size": 512, "norm_axis": "xy", "target_m": 2.90, "ao_preset": "cool", "ao_strength": 0.42, "ao_dist": 0.45, "ground_ao": True,  "kind": "vehicle"},
}

def extract_if_zip(asset_dir: Path):
    zips = list(asset_dir.glob("*.zip"))
    if zips and not list(asset_dir.rglob("*.fbx")):
        with zipfile.ZipFile(zips[0], "r") as zf:
            zf.extractall(asset_dir)

def parse_args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    p = argparse.ArgumentParser()
    p.add_argument("--ids", default="", help="Comma-separated asset IDs; empty = all present in Meshy_Raw_Batch2")
    p.add_argument("--raw-root", default=str(RAW_ROOT))
    p.add_argument("--ao-config", default=str(REPO / "Tools/Blender/batch2_meshy_ao.json"))
    return p.parse_args(argv)

def main():
    args = parse_args()
    raw_root = Path(args.raw_root).resolve()
    if args.ids.strip():
        target_ids = [x.strip() for x in args.ids.split(",") if x.strip()]
    else:
        target_ids = [k for k in SPECS if (raw_root / k).exists()]

    ao_jobs = []
    for aid in target_ids:
        sp = SPECS[aid]
        asset_dir = raw_root / aid
        if not asset_dir.exists():
            print(f"[SKIP] Missing raw folder: {asset_dir}")
            continue
        extract_if_zip(asset_dir)
        fbxs = list(asset_dir.rglob("*.fbx"))
        pngs = [p for p in asset_dir.rglob("*.png") if not any(s in p.name.lower() for s in ("_normal", "_metallic", "_roughness", "_ao"))]
        if not fbxs or not pngs:
            print(f"[SKIP] Incomplete files in {asset_dir}: fbx={len(fbxs)} png={len(pngs)}")
            continue
        fbx_in, png_in = fbxs[0], pngs[0]

        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(fbx_in))
        objs = [o for o in bpy.data.objects if o.type == 'MESH']
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs) > 1:
            bpy.ops.object.join()
        obj = bpy.context.view_layer.objects.active
        obj.name = aid
        # IRON LAW 8 (2026-12-21): ZERO extra decimation / remove_doubles / triangulate outside Meshy!
        # Preserve 100% lossless Meshy vertices, faces, normals, and UVs.
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

        # Rotate 180 deg around Z -> raw Meshy front (-Y / Unity -Z) becomes +Y (Unity +Z, yaw=0)
        obj.rotation_euler = (0.0, 0.0, math.radians(180.0))
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

        # Measure & scale to metric target
        verts = [v.co for v in obj.data.vertices]
        xs = [v.x for v in verts]; ys = [v.y for v in verts]; zs = [v.z for v in verts]
        sx, sy, sz = max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)
        if sp["norm_axis"] == "xy":
            cur_dim = max(sx, sy)
        elif sp["norm_axis"] == "max":
            cur_dim = max(sx, sy, sz)
        elif sp["norm_axis"] == "x":
            cur_dim = max(sx, 1e-6)
        else:
            cur_dim = max(sz, 1e-6)
        scale_factor = sp["target_m"] / max(cur_dim, 1e-6)
        cx, cy, min_z = (min(xs)+max(xs))*0.5, (min(ys)+max(ys))*0.5, min(zs)
        for v in obj.data.vertices:
            v.co.x = (v.co.x - cx) * scale_factor
            v.co.y = (v.co.y - cy) * scale_factor
            v.co.z = (v.co.z - min_z) * scale_factor
        obj.data.update()

        raw_tris = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
        final_tris = raw_tris

        # Align pivot: bottom-center for normal assets, bottom-left hinge edge (X=0) for door leaves
        verts = [v.co for v in obj.data.vertices]
        min_x2, max_x2 = min(v.x for v in verts), max(v.x for v in verts)
        min_y2, max_y2 = min(v.y for v in verts), max(v.y for v in verts)
        min_z2, max_z2 = min(v.z for v in verts), max(v.z for v in verts)
        shift_x = min_x2 if sp["kind"] == "door" else (min_x2 + max_x2) * 0.5
        shift_y = (min_y2 + max_y2) * 0.5
        for v in obj.data.vertices:
            v.co.x -= shift_x
            v.co.y -= shift_y
            v.co.z -= min_z2
        obj.data.update()

        # Single clean material slot (no embedded PBR textures)
        obj.data.materials.clear()
        clean_mat = bpy.data.materials.new(f"Mat_{aid}")
        obj.data.materials.append(clean_mat)

        verts = [v.co for v in obj.data.vertices]
        xs = [v.x for v in verts]; ys = [v.y for v in verts]; zs = [v.z for v in verts]
        max_x, max_z = max(xs), max(zs)

        # Rule 7 Empty Sockets (direct root children, Scale = 1,1,1)
        sockets = {}
        k = sp["kind"]
        if k == "hat":
            sockets["Socket_HeadMount"] = (0.0, 0.0, 0.0)
            sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.15, 4))
        elif k == "door":
            sockets["Pivot_Door_Hinge"] = (0.0, 0.0, 0.0)
            sockets["Socket_Handle"] = (round(max_x * 0.85, 4), 0.0, round(max_z * 0.48, 4))
        elif k == "prop":
            sockets["Socket_HandGrip"] = (0.0, 0.0, round(max_z * 0.25, 4))
            sockets["Socket_VFX"] = (0.0, 0.0, round(max_z * 0.92, 4))
        elif k == "pickup":
            sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.20, 4))
            sockets["Socket_VFX"] = (0.0, 0.0, round(max_z * 0.50, 4))
        elif k == "vehicle":
            sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.20, 4))
            sockets["Socket_GroundGlow"] = (0.0, 0.0, 0.02)
        else:
            sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.20, 4))
            sockets["Socket_GroundShadow"] = (0.0, 0.0, 0.015)

        for sname, sloc in sockets.items():
            emp = bpy.data.objects.new(sname, None)
            emp.empty_display_type = 'PLAIN_AXES'
            emp.empty_display_size = 0.08
            emp.location = Vector(sloc)
            bpy.context.collection.objects.link(emp)

        fbx_out = OUT_DIR / f"{aid}.fbx"
        bpy.ops.object.select_all(action='SELECT')
        bpy.ops.export_scene.fbx(
            filepath=str(fbx_out),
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

        albedo_out = OUT_DIR / f"{aid}_Albedo.png"
        img = bpy.data.images.load(str(png_in))
        img.scale(sp["tex_size"], sp["tex_size"])
        img.filepath_raw = str(albedo_out)
        img.file_format = 'PNG'
        img.save()

        world_size = round(max(max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)), 3)
        ao_jobs.append({
            "name": aid,
            "fbx": f"Project/Assets/_Game/Art/Models/Stage1/{aid}.fbx",
            "albedo": f"Project/Assets/_Game/Art/Models/Stage1/{aid}_Albedo.png",
            "preset": sp["ao_preset"],
            "tint": "#5C361A" if sp["ao_preset"] == "warm" else "#3A546E",
            "world_size": world_size,
            "ao_distance": sp["ao_dist"],
            "ao_gamma": 1.00,
            "strength": sp["ao_strength"],
            "ground_ao": sp["ground_ao"],
            "height_bottom": 0.90 if sp["ground_ao"] else 0.94,
            "height_top": 1.03,
            "normal_contrast": 0.12,
            "albedo_gain": 1.02,
            "samples": 48,
            "margin": 8,
        })
        print(f"[PROCESSED] {aid}: {raw_tris} -> {final_tris} Tris | size=({max(xs)-min(xs):.2f}, {max(ys)-min(ys):.2f}, {max(zs)-min(zs):.2f})m | tex={sp['tex_size']}px | fbx={fbx_out.stat().st_size}B")

    cfg_path = Path(args.ao_config)
    cfg_path.write_text(json.dumps(ao_jobs, indent=2, ensure_ascii=False), encoding="utf-8", newline="\n")
    print(f"[DONE] Wrote AO config with {len(ao_jobs)} jobs -> {cfg_path}")

if __name__ == "__main__":
    main()
