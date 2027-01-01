import json, math, os
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
RAW_ROOT = REPO / "ArtSource/Models/Meshy_Raw_Batch1"
OUT_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"
OUT_DIR.mkdir(parents=True, exist_ok=True)
VERIFY_DIR = Path(r"C:\Users\Administrator\.gemini\antigravity\brain\351b3829-4c89-4674-a8b7-41205af9a282\scratch\batch1_final")
VERIFY_DIR.mkdir(parents=True, exist_ok=True)

# Updated 2026-12-28 budget standard (legacy 100k / 1000-tri limit abolished):
# Complex buildings/vehicles/hubs: 3,000-5,000 Tris | Medium gatherables (trees/ores/hives): 1,000-2,000 Tris
# Decor/props/hats: 400-600 Tris | High-frequency ground clutter/crops: <=200-250 Tris | Scene total: <=350,000 Tris
SPECS = [
    {"id": "G01_Hat_Cashier",  "target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_strength": 0.34, "ao_dist": 0.18},
    {"id": "G01_Hat_Chicken",  "target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_strength": 0.34, "ao_dist": 0.18},
    {"id": "G01_Hat_Cow",      "target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_strength": 0.32, "ao_dist": 0.18},
    {"id": "G01_Hat_Mechanic", "target_tris": 550,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_strength": 0.34, "ao_dist": 0.18},
    {"id": "G01_Hat_Sheep",    "target_tris": 450,  "tex_size": 256, "norm_axis": "xy", "target_m": 0.42, "ao_strength": 0.32, "ao_dist": 0.18},
    {"id": "A10_AppleTree",    "target_tris": 1500, "tex_size": 512, "norm_axis": "z",  "target_m": 2.60, "ao_strength": 0.45, "ao_dist": 0.55},
]

ao_jobs = []

for sp in SPECS:
    aid = sp["id"]
    fbx_in = list((RAW_ROOT / aid).rglob("*.fbx"))[0]
    png_in = [p for p in (RAW_ROOT / aid).rglob("*.png") if not any(s in p.name for s in ("_normal", "_metallic", "_roughness"))][0]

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

    # Rotate 180 deg around Z so raw front (-Y -> Unity -Z) becomes +Y -> Unity +Z (yaw=0)
    obj.rotation_euler = (0.0, 0.0, math.radians(180.0))
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)

    # Normalize scale + bottom-center pivot (X=0, Y=0, minZ=0)
    verts = [v.co for v in obj.data.vertices]
    xs = [v.x for v in verts]; ys = [v.y for v in verts]; zs = [v.z for v in verts]
    sx, sy, sz = max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs)
    cur_dim = max(sx, sy) if sp["norm_axis"] == "xy" else sz
    scale_factor = sp["target_m"] / max(cur_dim, 1e-6)
    cx, cy, min_z = (min(xs)+max(xs))*0.5, (min(ys)+max(ys))*0.5, min(zs)
    for v in obj.data.vertices:
        v.co.x = (v.co.x - cx) * scale_factor
        v.co.y = (v.co.y - cy) * scale_factor
        v.co.z = (v.co.z - min_z) * scale_factor
    obj.data.update()

    raw_tris = sum(max(1, len(p.vertices) - 2) for p in obj.data.polygons)
    final_tris = raw_tris

    # Clean material slot (1 clean material, no embedded PBR textures)
    obj.data.materials.clear()
    clean_mat = bpy.data.materials.new(f"Mat_{aid}")
    obj.data.materials.append(clean_mat)

    verts = [v.co for v in obj.data.vertices]
    xs = [v.x for v in verts]; ys = [v.y for v in verts]; zs = [v.z for v in verts]
    max_z = max(zs)

    # Rule 7 Empty Sockets (direct root children, Scale = (1,1,1))
    sockets = {}
    if aid.startswith("G01_Hat_"):
        sockets["Socket_HeadMount"] = (0.0, 0.0, 0.0)
        sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.15, 4))
    else:
        sockets["Socket_TopUI"] = (0.0, 0.0, round(max_z + 0.20, 4))
        sockets["Socket_VFX"] = (0.0, 0.0, round(max_z * 0.68, 4))

    for sname, sloc in sockets.items():
        emp = bpy.data.objects.new(sname, None)
        emp.empty_display_type = 'PLAIN_AXES'
        emp.empty_display_size = 0.08
        emp.location = Vector(sloc)
        bpy.context.collection.objects.link(emp)

    # Export clean FBX (Mesh + Empty sockets, no embedded textures)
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

    # Refresh clean Albedo PNG (bake_self_ao_to_albedo will read BaseRaw backup idempotently)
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
        "preset": "warm",
        "tint": "#5C361A",
        "world_size": world_size,
        "ao_distance": sp["ao_dist"],
        "ao_gamma": 1.00,
        "strength": sp["ao_strength"],
        "ground_ao": (aid == "A10_AppleTree"),
        "height_bottom": 0.90 if aid == "A10_AppleTree" else 0.94,
        "height_top": 1.03,
        "normal_contrast": 0.12,
        "albedo_gain": 1.02,
        "samples": 48,
        "margin": 8,
    })

    print(f"[PROCESSED] {aid}: {raw_tris} -> {final_tris} Tris | size=({max(xs)-min(xs):.2f}, {max(ys)-min(ys):.2f}, {max(zs)-min(zs):.2f})m | tex={sp['tex_size']}px | fbx={fbx_out.stat().st_size}B")

cfg_path = REPO / "Tools/Blender/batch1_meshy_ao.json"
cfg_path.write_text(json.dumps(ao_jobs, indent=2, ensure_ascii=False), encoding="utf-8", newline="\n")
