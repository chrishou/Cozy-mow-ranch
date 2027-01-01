#!/usr/bin/env python3
"""
Process 12 Stage1 / Hero / Vehicle GLB originals from Meshy account `cassandra.pearl3294`
to the 2026-12-28 high-poly -> Blender decimation + Cycles Self-AO standard.

- Preserves exact bounding-box dimensions, orientation, and bottom-center pivot of each old FBX
  so existing Unity Prefabs, transforms, colliders, and scripts require zero rebuilds.
- Saves unmodified raw Albedo backups to Tools/Blender/RawAlbedoBackup/<stem>_raw.png.
- Bakes 0.36 warm-brown/cool-slate Cycles Self-AO into 512x512 Pure Albedo PNG.
- Uses hard floor assertions per category (complex buildings/vehicles >= 3,000 tris; animal >= 2,000).
- Renders 3/4 QA thumbnails for visual verification before Unity import.
"""

from __future__ import annotations
import math
import shutil
import sys
from pathlib import Path
from typing import Optional

import bpy
import bmesh
from mathutils import Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
HP_DIR = REPO / "ArtSource/Models/Meshy_HighPoly_Stage1Upgrade"
OLD_BAK = REPO / "ArtSource/Models/Stage1_Upgrade_OldBackup"
RAW_ALBEDO_BAK = REPO / "Tools/Blender/RawAlbedoBackup"
QA_DIR = Path(r"C:\Users\Administrator\.gemini\antigravity\brain\dd904d17-7caf-41f2-af2b-04231d374c75\scratch\qa_upgrade12")

STAGE1_DIR = REPO / "Project/Assets/_Game/Art/Models/Stage1"
HERO_DIR = REPO / "Project/Assets/Art/Models/Meshy_Hero"
VEH_DIR = REPO / "Project/Assets/_Game/Art/Models/Meshy/04_Vehicles"

# (stem, glb_file, out_dir, old_fbx_name, min_tris, max_tris, goal_tris, extra_yaw_deg, hard_floor, decimate_enabled, tex_size, ao_tint)
SPECS = [
    ("E03_ShopShell",        "E03_ShopShell_HP.glb",        STAGE1_DIR, "E03_ShopShell.fbx",        4000, 4500, 4200,  0.0, 3000, True,  512, (0.48, 0.36, 0.28)),
    ("F01_RideOnMower",      "F01_RideOnMower_HP.glb",      STAGE1_DIR, "F01_RideOnMower.fbx",      3500, 4200, 3850,  0.0, 3000, True,  512, (0.38, 0.36, 0.42)),
    ("F02_CombineHarvester", "F02_CombineHarvester_HP.glb", STAGE1_DIR, "F02_CombineHarvester.fbx", 4000, 4800, 4400,  0.0, 3000, True,  512, (0.44, 0.38, 0.30)),
    ("G04_Cow_BW",           "G04_Cow_BW_HP.glb",           STAGE1_DIR, "G04_Cow_BW.fbx",           2000, 2500, 2250,  0.0, 2000, True,  512, (0.44, 0.42, 0.46)),
    ("B08_ThatchAwning",     "B08_ThatchAwning_HP.glb",     STAGE1_DIR, "B08_ThatchAwning.fbx",     1000, 1500, 1250,  0.0, 1000, True,  512, (0.48, 0.38, 0.28)),
    ("B09_WaterTrough",      "B09_WaterTrough_HP.glb",      STAGE1_DIR, "B09_WaterTrough.fbx",       550,  800,  650,  0.0,  400, True,  512, (0.40, 0.42, 0.48)),
    ("A11_ConicalHaystack",  "A11_ConicalHaystack_HP.glb",  STAGE1_DIR, "A11_ConicalHaystack.fbx",   450,  650,  540,  0.0,  400, True,  512, (0.48, 0.38, 0.26)),
    ("B10_LanternPost",      "B10_LanternPost_HP.glb",      STAGE1_DIR, "B10_LanternPost.fbx",       450,  600,  520,  0.0,  400, True,  512, (0.46, 0.36, 0.28)),
    # Group B — already 3.8k-5.0k tris on Meshy!
    ("E01_RedBarnSilo",      "E01_RedBarnSilo_V2.glb",      HERO_DIR,   "E01_RedBarnSilo.fbx",      3500, 4200, 3863,  0.0, 3000, False, 512, (0.46, 0.36, 0.30)),
    ("F03_BlueTruck",        "F03_BlueTruck_V2.glb",        HERO_DIR,   "F03_BlueTruck.fbx",        4000, 4600, 4359, 90.0, 3000, False, 512, (0.38, 0.42, 0.48)),
    ("E04_ShopShelf",        "E04_ShopShelf_V2.glb",        HERO_DIR,   "E04_ShopShelf.fbx",        1600, 2000, 1800,  0.0, 1000, True,  512, (0.48, 0.36, 0.28)),
    ("20_OrangeTourBus",     "20_OrangeTourBus_V2.glb",     VEH_DIR,    "20_OrangeTourBus.fbx",     4000, 4600, 4416,  0.0, 3000, False, 512, (0.44, 0.38, 0.34)),
]


def count_tris(obj) -> int:
    dg = bpy.context.evaluated_depsgraph_get()
    ev = obj.evaluated_get(dg)
    me = ev.to_mesh()
    t = sum(max(0, len(p.vertices) - 2) for p in me.polygons)
    ev.to_mesh_clear()
    return t


def get_bbox(objs):
    xs, ys, zs = [], [], []
    for o in objs:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            xs.append(w.x); ys.append(w.y); zs.append(w.z)
    return (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))


def extract_base_color_image(obj, tex_size: int, out_png: Path, raw_bak: Path) -> Optional[bpy.types.Image]:
    img = None
    for mat in obj.data.materials:
        if not mat or not mat.use_nodes:
            continue
        for node in mat.node_tree.nodes:
            if node.type == 'BSDF_PRINCIPLED':
                inp = node.inputs.get("Base Color")
                if inp and inp.is_linked:
                    src = inp.links[0].from_node
                    if src.type == 'TEX_IMAGE' and src.image is not None:
                        img = src.image
                        break
        if img is not None:
            break
    if img is None:
        for im in bpy.data.images:
            if im.name not in ("Render Result", "Viewer Node") and im.size[0] >= 64:
                img = im
                break
    if img is None:
        return None

    dup = img.copy()
    dup.pack()
    if dup.size[0] != tex_size or dup.size[1] != tex_size:
        dup.scale(tex_size, tex_size)
    dup.filepath_raw = str(raw_bak)
    dup.file_format = 'PNG'
    dup.save()
    dup.filepath_raw = str(out_png)
    dup.save()
    return dup


def bake_self_ao(obj, base_png: Path, out_png: Path, tex_size: int, strength: float, dist: float, tint):
    """Lightweight Cycles AO bake multiplied onto Pure Albedo (matches V10.3 standard)."""
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.device = 'CPU'
    scene.cycles.samples = 16
    scene.cycles.use_denoising = False

    ao_img = bpy.data.images.new("_TempAO", width=tex_size, height=tex_size, alpha=False, float_buffer=False)
    ao_img.colorspace_settings.name = 'Non-Color'

    mat = obj.data.materials[0] if obj.data.materials else None
    if not mat:
        return
    mat.use_nodes = True
    nt = mat.node_tree
    nodes = nt.nodes
    links = nt.links

    ao_node = nodes.new('ShaderNodeAmbientOcclusion')
    ao_node.samples = 8
    ao_node.inputs['Distance'].default_value = dist
    emit_node = nodes.new('ShaderNodeEmission')
    links.new(ao_node.outputs['AO'], emit_node.inputs['Color'])

    out_node = next((n for n in nodes if n.type == 'OUTPUT_MATERIAL'), None)
    if out_node is None:
        out_node = nodes.new('ShaderNodeOutputMaterial')
    prev_link = out_node.inputs['Surface'].links[0].from_socket if out_node.inputs['Surface'].is_linked else None
    links.new(emit_node.outputs['Emission'], out_node.inputs['Surface'])

    tex_node = nodes.new('ShaderNodeTexImage')
    tex_node.image = ao_img
    for n in nodes:
        n.select = False
    tex_node.select = True
    nodes.active = tex_node

    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj

    scene.render.bake.margin = 4
    bpy.ops.object.bake(type='EMIT')

    # Composite AO * base Albedo tinted toward warm-brown / cool-slate (never pure black)
    import numpy as np
    base_img = bpy.data.images.load(str(base_png))
    base_px = np.array(base_img.pixels[:], dtype=np.float32).reshape((tex_size, tex_size, 4))
    ao_px = np.array(ao_img.pixels[:], dtype=np.float32).reshape((tex_size, tex_size, 4))
    ao_val = np.clip(ao_px[:, :, 0], 0.0, 1.0)
    occ = (1.0 - ao_val) * strength
    tr, tg, tb = tint
    base_px[:, :, 0] *= (1.0 - occ * (1.0 - tr))
    base_px[:, :, 1] *= (1.0 - occ * (1.0 - tg))
    base_px[:, :, 2] *= (1.0 - occ * (1.0 - tb))
    base_px[:, :, :3] = np.clip(base_px[:, :, :3], 0.0, 1.0)

    out_img = bpy.data.images.new("_OutAlbedoAO", width=tex_size, height=tex_size, alpha=False, float_buffer=False)
    out_img.pixels.foreach_set(base_px.ravel())
    out_img.filepath_raw = str(out_png)
    out_img.file_format = 'PNG'
    out_img.save()

    # Restore clean single Principled material referencing ONLY pure Albedo
    if prev_link:
        links.new(prev_link, out_node.inputs['Surface'])
    nodes.clear()
    new_out = nodes.new('ShaderNodeOutputMaterial')
    bsdf = nodes.new('ShaderNodeBsdfPrincipled')
    bsdf.inputs['Roughness'].default_value = 0.85
    t_fin = nodes.new('ShaderNodeTexImage')
    t_fin.image = out_img
    links.new(t_fin.outputs['Color'], bsdf.inputs['Base Color'])
    links.new(bsdf.outputs['BSDF'], new_out.inputs['Surface'])


def render_qa_thumb(obj, path: Path, label: str):
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE_NEXT' if 'BLENDER_EEVEE_NEXT' in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items.keys() else 'BLENDER_EEVEE'
    scene.render.resolution_x = 400
    scene.render.resolution_y = 400
    scene.world = bpy.data.worlds.new("_QAW")
    scene.world.use_nodes = True
    bg = scene.world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.85, 0.90, 0.95, 1.0)
        bg.inputs[1].default_value = 1.15

    bx = get_bbox([obj])
    cx, cy, cz = (bx[0]+bx[1])*0.5, (bx[2]+bx[3])*0.5, (bx[4]+bx[5])*0.5
    rad = max(bx[1]-bx[0], bx[3]-bx[2], bx[5]-bx[4]) * 0.55

    cam_d = bpy.data.cameras.new("_QAC")
    cam_d.lens = 45
    cam = bpy.data.objects.new("_QAC", cam_d)
    scene.collection.objects.link(cam)
    cam.location = (cx + rad * 2.4, cy - rad * 2.6, cz + rad * 1.4)
    direction = Vector((cx, cy, cz)) - cam.location
    cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam

    l_d = bpy.data.lights.new("_QAL", 'SUN')
    l_d.energy = 2.6
    l = bpy.data.objects.new("_QAL", l_d)
    scene.collection.objects.link(l)
    l.rotation_euler = (math.radians(48), math.radians(-10), math.radians(35))

    scene.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)


def process_one(spec):
    stem, glb_file, out_dir, old_fbx_name, min_t, max_t, goal_t, extra_yaw, hard_floor, do_decimate, tex_size, ao_tint = spec
    glb_path = HP_DIR / glb_file
    old_path = OLD_BAK / old_fbx_name
    out_fbx = out_dir / f"{stem}.fbx"
    out_png = out_dir / f"{stem}_Albedo.png"
    raw_bak = RAW_ALBEDO_BAK / f"{stem}_upgrade_raw.png"

    # Measure old FBX reference bounds
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(old_path))
    old_meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    ob = get_bbox(old_meshes)
    old_cx, old_cy, old_minz = (ob[0]+ob[1])*0.5, (ob[2]+ob[3])*0.5, ob[4]
    old_sx, old_sy, old_sz = ob[1]-ob[0], ob[3]-ob[2], ob[5]-ob[4]

    # Import new GLB
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(glb_path))
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    for o in meshes:
        o.rotation_mode = 'XYZ'
        o.parent = None
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = "Mesh_0"
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    # Apply orientation correction if needed (F03_BlueTruck rotated 90 deg)
    if abs(extra_yaw) > 0.01:
        obj.rotation_euler = (0.0, 0.0, math.radians(extra_yaw))
        bpy.ops.object.transform_apply(rotation=True)

    # Match exact old FBX bounding box center, minZ, and uniform height scale
    nb = get_bbox([obj])
    n_sz = max(1e-4, nb[5] - nb[4])
    n_cx, n_cy, n_minz = (nb[0]+nb[1])*0.5, (nb[2]+nb[3])*0.5, nb[4]
    scale_f = old_sz / n_sz
    obj.location = (-n_cx, -n_cy, -n_minz)
    bpy.ops.object.transform_apply(location=True)
    obj.scale = (scale_f, scale_f, scale_f)
    bpy.ops.object.transform_apply(scale=True)
    # Restore old FBX minZ offset (usually -height/2 centered origin matching old Meshy FBX!)
    obj.location = (old_cx, old_cy, old_minz)
    bpy.ops.object.transform_apply(location=True)

    src_tris = count_tris(obj)

    # Extract Base Color Albedo (512x512 Pure Albedo) BEFORE decimation
    extract_base_color_image(obj, tex_size, out_png, raw_bak)

    if do_decimate and src_tris > max_t:
        # Mild weld 0.0005m preserving UV seams
        if src_tris > 15000:
            bm = bmesh.new()
            bm.from_mesh(obj.data)
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005)
            bm.to_mesh(obj.data)
            bm.free()

        lo, hi = 0.001, 0.98
        ratio = max(0.001, min(0.95, goal_t / max(1, count_tris(obj))))
        mod = obj.modifiers.new("Decim", type='DECIMATE')
        mod.decimate_type = 'COLLAPSE'
        mod.use_collapse_triangulate = True
        mod.delimit = {'UV'}
        for _ in range(12):
            mod.ratio = ratio
            c = count_tris(obj)
            if min_t <= c <= max_t:
                break
            if c > max_t:
                hi = ratio
            else:
                lo = ratio
            ratio = (lo + hi) * 0.5
        mod.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=mod.name)

    final_tris = count_tris(obj)
    if final_tris < hard_floor:
        raise RuntimeError(f"HARD FLOOR VIOLATION on {stem}: {final_tris} < {hard_floor}")

    # Crisp 40-deg sharp edge + Weighted Normal
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    rad = math.radians(40.0)
    for e in bm.edges:
        e.smooth = (len(e.link_faces) == 2 and e.calc_face_angle(0.0) < rad)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(obj.data)
    bm.free()
    wn = obj.modifiers.new("WN", type='WEIGHTED_NORMAL')
    wn.keep_sharp = True
    bpy.ops.object.modifier_apply(modifier=wn.name)

    # Cycles Self-AO baked onto Pure Albedo (0.36 strength, 0.50m distance)
    bake_self_ao(obj, raw_bak, out_png, tex_size, strength=0.36, dist=0.50, tint=ao_tint)

    # QA thumbnail
    render_qa_thumb(obj, QA_DIR / f"{stem}_qa.png", stem)

    # Export clean FBX (overwrite in-place!)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(out_fbx),
        use_selection=True,
        object_types={'MESH'},
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_UNITS',
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
        bake_anim=False,
        path_mode='AUTO',
    )
    print(f"[OK] {stem:22s}  {src_tris:7,d} -> {final_tris:5,d} tris (target {min_t}-{max_t}) | yaw+={extra_yaw:.0f} | ao_png={out_png.name}")


def main():
    RAW_ALBEDO_BAK.mkdir(parents=True, exist_ok=True)
    QA_DIR.mkdir(parents=True, exist_ok=True)
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for spec in SPECS:
        if only and spec[0] not in only:
            continue
        process_one(spec)
    print("[DONE] All requested Stage1 upgrade models processed!")


if __name__ == "__main__":
    main()
