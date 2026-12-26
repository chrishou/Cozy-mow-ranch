import os
import shutil
import math
from pathlib import Path
import bpy
import bmesh
import numpy as np
from mathutils import Vector

REPO = Path(r"d:\Project\tuanjie\Cozy-mow-ranch")
FBX_PATH = REPO / "Project/Assets/_Game/Art/Models/Stage1/F02_CombineHarvester.fbx"
ALBEDO_PATH = REPO / "Project/Assets/_Game/Art/Models/Stage1/F02_CombineHarvester_Albedo.png"
BACKUP_PATH = REPO / "ArtSource/Models/F02_CombineHarvester_RawBackup.fbx"
VERIFY_DIR = Path(r"C:\Users\Administrator\.gemini\antigravity\brain\351b3829-4c89-4674-a8b7-41205af9a282\scratch\f02_views")
VERIFY_DIR.mkdir(parents=True, exist_ok=True)

BACKUP_PATH.parent.mkdir(parents=True, exist_ok=True)
if not BACKUP_PATH.exists():
    shutil.copy2(FBX_PATH, BACKUP_PATH)
    print(f"[Backup] Saved raw FBX to {BACKUP_PATH}")

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(BACKUP_PATH))
src_obj = [o for o in bpy.data.objects if o.type == 'MESH'][0]

# Ensure transforms are clean
bpy.context.view_layer.objects.active = src_obj
src_obj.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Load albedo for color-assisted segmentation
img = bpy.data.images.load(str(ALBEDO_PATH))
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))

bm = bmesh.new()
bm.from_mesh(src_obj.data)
uv_layer = bm.loops.layers.uv.active

def face_rgb(f):
    u = sum(l[uv_layer].uv.x for l in f.loops) / len(f.loops)
    v = sum(l[uv_layer].uv.y for l in f.loops) / len(f.loops)
    ix = max(0, min(w - 1, int(u * w)))
    iy = max(0, min(h - 1, int(v * h)))
    return px[iy, ix, :3]

# Pass 1: find precise wheel centers from dark tire faces
w_pts = {"FL": [], "FR": [], "RL": [], "RR": []}
for f in bm.faces:
    c = f.calc_center_median()
    r, g, b = face_rgb(f)
    luma = 0.299*r + 0.587*g + 0.114*b
    if luma < 0.18 and abs(c.y) > 0.22:
        if -0.42 < c.x < 0.06 and c.z < -0.12:
            w_pts["FL" if c.y > 0 else "FR"].append(c)
        elif 0.25 < c.x < 0.72 and c.z < -0.20:
            w_pts["RL" if c.y > 0 else "RR"].append(c)

wheel_centers = {}
for k, pts in w_pts.items():
    cx = sum(p.x for p in pts)/len(pts)
    cy = sum(p.y for p in pts)/len(pts)
    cz = sum(p.z for p in pts)/len(pts)
    rad = 0.235 if k.startswith("F") else 0.185
    wheel_centers[k] = (cx, cy, cz, rad)
    print(f"[WheelCenter] {k}: center=({cx:.3f},{cy:.3f},{cz:.3f}) r={rad} sample_faces={len(pts)}")

# Pass 2: assign every face to a part label
# Labels: HeaderReel_Front, Pivot_Wheel_FL/FR/RL/RR, HarvesterBody
face_part = {}
for f in bm.faces:
    c = f.calc_center_median()
    r, g, b = face_rgb(f)
    luma = 0.299*r + 0.587*g + 0.114*b
    sat = max(r,g,b) - min(r,g,b)

    assigned = "HarvesterBody"

    # 1. HeaderReel_Front: front cream/white rotating reel drum (above golden trough bottom, in front of cab)
    if c.x < -0.58 and -0.45 < c.z < -0.10:
        # Either cream/white slatted bars OR inside the central reel axle tube
        dx_r = c.x - (-0.79)
        dz_r = c.z - (-0.31)
        if (sat < 0.24 and luma > 0.30) or (dx_r*dx_r + dz_r*dz_r < 0.10*0.10 and c.z > -0.39):
            assigned = "HeaderReel_Front"

    # 2. 4 Wheels: cylindrical mask + dark tire or neutral light wheel hub
    if assigned == "HarvesterBody" and abs(c.y) > 0.205:
        for k, (cx, cy, cz, rad) in wheel_centers.items():
            if (c.y > 0) != (cy > 0):
                continue
            d2 = (c.x - cx)**2 + (c.z - cz)**2
            if d2 <= rad * rad:
                # Tire is dark (luma < 0.25) or hub is low-saturation grey/white (sat < 0.16)
                if luma < 0.26 or (sat < 0.17 and d2 <= (rad * 0.72)**2):
                    assigned = f"Pivot_Wheel_{k}"
                    break

    face_part[f.index] = assigned

# Count & report
from collections import Counter
counts = Counter(face_part.values())
print("[Part Face Counts]", dict(counts))

# Build separate mesh objects from bm
src_mat = src_obj.data.materials[0] if src_obj.data.materials else None
part_names = ["HarvesterBody", "HeaderReel_Front", "Pivot_Wheel_FL", "Pivot_Wheel_FR", "Pivot_Wheel_RL", "Pivot_Wheel_RR"]

created = {}
for pname in part_names:
    sub_bm = bm.copy()
    sub_bm.faces.ensure_lookup_table()
    to_del = [f for f in sub_bm.faces if face_part[f.index] != pname]
    bmesh.ops.delete(sub_bm, geom=to_del, context='FACES')
    # Remove loose verts/edges
    loose_v = [v for v in sub_bm.verts if not v.link_faces]
    if loose_v:
        bmesh.ops.delete(sub_bm, geom=loose_v, context='VERTS')

    # Compute desired pivot
    if pname == "HarvesterBody":
        pivot = Vector((0.0, 0.0, 0.0))
    elif pname == "HeaderReel_Front":
        xs = [v.co.x for v in sub_bm.verts]
        zs = [v.co.z for v in sub_bm.verts]
        pivot = Vector(((min(xs)+max(xs))*0.5, 0.0, (min(zs)+max(zs))*0.5))
    else:
        # Wheel axle center
        xs = [v.co.x for v in sub_bm.verts]
        ys = [v.co.y for v in sub_bm.verts]
        zs = [v.co.z for v in sub_bm.verts]
        pivot = Vector(((min(xs)+max(xs))*0.5, (min(ys)+max(ys))*0.5, (min(zs)+max(zs))*0.5))

    # Shift vertices so object origin = pivot, object location = pivot
    for v in sub_bm.verts:
        v.co -= pivot

    me = bpy.data.meshes.new(pname)
    sub_bm.to_mesh(me)
    sub_bm.free()
    if src_mat:
        me.materials.append(src_mat)

    o = bpy.data.objects.new(pname, me)
    o.location = pivot
    bpy.context.collection.objects.link(o)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    print(f"[Created] {pname}: tris={tris}, pivot=({pivot.x:.3f}, {pivot.y:.3f}, {pivot.z:.3f})")
    created[pname] = o

# Overall bounds for Rule 7 sockets
all_z = [v.co.z for v in src_obj.data.vertices]
max_z = max(all_z)

# Remove original monolith
bpy.data.objects.remove(src_obj, do_unlink=True)
bm.free()

# Create Rule 7 Empty Sockets (direct root children, Scale = (1,1,1))
sockets = {
    "Socket_TopUI": (0.0, 0.0, max_z + 0.11),
    "Socket_Cargo": (0.12, 0.0, 0.42),
    "Socket_VFX": (0.62, 0.14, 0.34),
}
for sname, sloc in sockets.items():
    emp = bpy.data.objects.new(sname, None)
    emp.empty_display_type = 'PLAIN_AXES'
    emp.empty_display_size = 0.15
    emp.location = Vector(sloc)
    bpy.context.collection.objects.link(emp)
    print(f"[Socket] {sname}: loc={sloc}")

# Export clean multi-part FBX back to Stage1/F02_CombineHarvester.fbx
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(
    filepath=str(FBX_PATH),
    use_selection=True,
    object_types={'MESH', 'EMPTY'},
    apply_scale_options='FBX_SCALE_NONE',
    axis_forward='-Z',
    axis_up='Y',
    use_mesh_modifiers=True,
    mesh_smooth_type='FACE',
    path_mode='AUTO',
    embed_textures=False,
)
print(f"[Exported] {FBX_PATH} ({FBX_PATH.stat().st_size} bytes)")

# Render exploded verification view (offset Reel forward -0.25 and Wheels outward +-0.18)
mat = bpy.data.materials.new("VerifyMat")
mat.use_nodes = True
nt = mat.node_tree
nt.nodes.clear()
out = nt.nodes.new("ShaderNodeOutputMaterial")
bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
tex = nt.nodes.new("ShaderNodeTexImage")
tex.image = img
nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.9
nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

for o in created.values():
    o.data.materials.clear()
    o.data.materials.append(mat)

# Offset parts slightly to visually prove clean separation
created["HeaderReel_Front"].location.x -= 0.22
created["HeaderReel_Front"].rotation_euler.y = math.radians(30)
for k in ["FL", "RL"]:
    created[f"Pivot_Wheel_{k}"].location.y += 0.18
for k in ["FR", "RR"]:
    created[f"Pivot_Wheel_{k}"].location.y -= 0.18

world = bpy.data.worlds.new("W")
bpy.context.scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (1, 1, 1, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 1.2

ld = bpy.data.lights.new("Sun", type='SUN')
ld.energy = 2.0
lo = bpy.data.objects.new("Sun", ld)
bpy.context.collection.objects.link(lo)
lo.rotation_euler = (math.radians(45), math.radians(20), math.radians(35))

cd = bpy.data.cameras.new("Cam")
cd.type = 'ORTHO'
cd.ortho_scale = 2.7
co = bpy.data.objects.new("Cam", cd)
bpy.context.collection.objects.link(co)
bpy.context.scene.camera = co

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.cycles.samples = 8
scene.render.resolution_x = 640
scene.render.resolution_y = 640

co.location = Vector((-2.8, 3.0, 2.0))
co.rotation_euler = (Vector((-0.1, 0, -0.1)) - co.location).to_track_quat('-Z', 'Y').to_euler()
scene.render.filepath = str(VERIFY_DIR / "split_verify_exploded.png")
bpy.ops.render.render(write_still=True)
print("[Verify] Rendered split_verify_exploded.png")
