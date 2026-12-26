#!/usr/bin/env python3
"""
Reusable Blender Cycles Self-AO -> Albedo Baker (Zero Runtime Cost)
--------------------------------------------------------------------
Bakes model self-structure Ambient Occlusion (strictly based on existing UV)
and composites a color-tinted AO pass into the existing Base Map (Albedo) PNG
in-place, with automatic raw backup outside Unity's Assets/ for guaranteed
idempotency (never double-darkens across repeated runs).

Usage examples:
  # Run Stage 1 core structural batch:
  blender --background --python Tools/Blender/bake_self_ao_to_albedo.py -- --batch stage1

  # Run a single model (for any future new/revised Meshy asset):
  blender --background --python Tools/Blender/bake_self_ao_to_albedo.py -- \
    --fbx Project/Assets/Art/Models/Meshy_Hero/E04_ShopShelf.fbx \
    --albedo Project/Assets/Art/Models/Meshy_Hero/E04_ShopShelf_Albedo.png \
    --preset warm --world-size 2.40 --ao-distance 0.35 --strength 0.40 \
    --samples 48 --margin 8

  # Run from a JSON manifest file:
  blender --background --python Tools/Blender/bake_self_ao_to_albedo.py -- --config my_batch.json
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
import shutil
import sys
from pathlib import Path
from typing import Any, Dict, List, Optional, Tuple

import bpy
import mathutils
import numpy as np


# ---------------------------------------------------------------------------
# Color presets (never multiply pure black #000000)
# ---------------------------------------------------------------------------
TINT_PRESETS: Dict[str, str] = {
    "warm": "#5C3B20",  # Wood / warm buildings (shelves, cashier, crates, red barn, coop, shed)
    "cool": "#3A546E",  # Stone / cool / metal (D01/D02/D03 machines, blue-roof warehouse)
}

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parent.parent
DEFAULT_BACKUP_DIR = SCRIPT_DIR / "RawAlbedoBackup"

# Stage 1 core structural batch matching Stage1ArtSceneBuilder.cs exact world sizes
STAGE1_BATCH: List[Dict[str, Any]] = [
    {
        "name": "E04_ShopShelf",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/E04_ShopShelf.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/E04_ShopShelf_Albedo.png",
        "preset": "warm",
        "tint": "#5C361A",
        "world_size": 2.40,
        "ao_distance": 0.55,
        "ao_gamma": 1.10,
        "strength": 0.68,
        "ground_ao": True,
        "height_bottom": 0.86,
        "height_top": 1.04,
        "normal_contrast": 0.16,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "E05_CashierCounter",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/E05_CashierCounter.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/E05_CashierCounter_Albedo.png",
        "preset": "warm",
        "tint": "#5C361A",
        "world_size": 2.30,
        "ao_distance": 0.45,
        "ao_gamma": 1.05,
        "strength": 0.56,
        "ground_ao": True,
        "height_bottom": 0.88,
        "height_top": 1.04,
        "normal_contrast": 0.14,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "D01_BakeryOven",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/D01_BakeryOven.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/D01_BakeryOven_Albedo.png",
        "preset": "cool",
        "tint": "#3A546E",
        "world_size": 2.46,
        "ao_distance": 0.50,
        "ao_gamma": 1.10,
        "strength": 0.60,
        "ground_ao": True,
        "height_bottom": 0.86,
        "height_top": 1.04,
        "normal_contrast": 0.16,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "D02_LoomMachine",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/D02_LoomMachine.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/D02_LoomMachine_Albedo.png",
        "preset": "cool",
        "tint": "#3A546E",
        "world_size": 2.46,
        "ao_distance": 0.52,
        "ao_gamma": 1.10,
        "strength": 0.64,
        "ground_ao": True,
        "height_bottom": 0.85,
        "height_top": 1.04,
        "normal_contrast": 0.16,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "D03_CheeseMachine",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/D03_CheeseMachine.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/D03_CheeseMachine_Albedo.png",
        "preset": "cool",
        "tint": "#3A546E",
        "world_size": 2.46,
        "ao_distance": 0.48,
        "ao_gamma": 1.05,
        "strength": 0.56,
        "ground_ao": True,
        "height_bottom": 0.88,
        "height_top": 1.04,
        "normal_contrast": 0.15,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "E01_RedBarnSilo",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/E01_RedBarnSilo_Albedo.png",
        "preset": "warm",
        "tint": "#5C3B20",
        "world_size": 6.80,
        "ao_distance": 0.65,
        "ao_gamma": 1.00,
        "strength": 0.52,
        "ground_ao": True,
        "height_bottom": 0.88,
        "height_top": 1.05,
        "normal_contrast": 0.14,
        "albedo_gain": 1.02,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "E02_TractorBarn",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/E02_TractorBarn.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/E02_TractorBarn_Albedo.png",
        "preset": "warm",
        "tint": "#5C3B20",
        "world_size": 4.60,
        "ao_distance": 0.55,
        "ao_gamma": 1.05,
        "strength": 0.56,
        "ground_ao": True,
        "height_bottom": 0.87,
        "height_top": 1.05,
        "normal_contrast": 0.15,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
    {
        "name": "E13_BlueGarage",
        "fbx": "Project/Assets/Art/Models/Meshy_Hero/E13_BlueGarage.fbx",
        "albedo": "Project/Assets/Art/Models/Meshy_Hero/E13_BlueGarage_Albedo.png",
        "preset": "cool",
        "tint": "#3A546E",
        "world_size": 5.20,
        "ao_distance": 0.60,
        "ao_gamma": 1.10,
        "strength": 0.64,
        "ground_ao": True,
        "height_bottom": 0.85,
        "height_top": 1.04,
        "normal_contrast": 0.16,
        "albedo_gain": 1.00,
        "samples": 48,
        "margin": 8,
    },
]


# ---------------------------------------------------------------------------
# Color space helpers
# ---------------------------------------------------------------------------
def parse_hex_color_srgb(hex_str: str) -> np.ndarray:
    s = hex_str.strip().lstrip("#")
    if len(s) != 6:
        raise ValueError(f"Invalid hex color '{hex_str}'. Expected #RRGGBB.")
    r = int(s[0:2], 16) / 255.0
    g = int(s[2:4], 16) / 255.0
    b = int(s[4:6], 16) / 255.0
    return np.array([r, g, b], dtype=np.float32)


def srgb_to_linear(c: np.ndarray) -> np.ndarray:
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def linear_to_srgb(c: np.ndarray) -> np.ndarray:
    c = np.clip(c, 0.0, 1.0)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * (c ** (1.0 / 2.4)) - 0.055)


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(65536), b""):
            h.update(chunk)
    return h.hexdigest()


def resolve_path(p: str) -> Path:
    path = Path(p)
    if path.is_absolute():
        return path
    return (REPO_ROOT / path).resolve()


# ---------------------------------------------------------------------------
# Backup & idempotency
# ---------------------------------------------------------------------------
def ensure_raw_backup(albedo_path: Path, backup_dir: Path) -> Tuple[Path, bool]:
    """
    Guarantees raw unmodified albedo backup exists in backup_dir/<stem>_BaseRaw.png.
    Returns (backup_path, created_new).
    """
    backup_dir.mkdir(parents=True, exist_ok=True)
    backup_path = backup_dir / f"{albedo_path.stem}_BaseRaw.png"
    if backup_path.exists():
        return backup_path, False
    shutil.copy2(albedo_path, backup_path)
    return backup_path, True


# ---------------------------------------------------------------------------
# Mesh import & metric normalization
# ---------------------------------------------------------------------------
def compute_world_bounds(mesh_objs: List[bpy.types.Object]) -> Tuple[mathutils.Vector, mathutils.Vector]:
    mins = mathutils.Vector((1e9, 1e9, 1e9))
    maxs = mathutils.Vector((-1e9, -1e9, -1e9))
    for obj in mesh_objs:
        for corner in obj.bound_box:
            wc = obj.matrix_world @ mathutils.Vector(corner)
            mins.x = min(mins.x, wc.x)
            mins.y = min(mins.y, wc.y)
            mins.z = min(mins.z, wc.z)
            maxs.x = max(maxs.x, wc.x)
            maxs.y = max(maxs.y, wc.y)
            maxs.z = max(maxs.z, wc.z)
    return mins, maxs


def import_and_normalize_mesh(fbx_path: Path, target_world_size: Optional[float]) -> bpy.types.Object:
    """
    Imports FBX into a fresh empty scene, handles Meshy Scale≈240 / Rotation X=90
    quirks inside a temporary copy, scales to real metric world size, joins all
    mesh parts into a single object so `only_local=True` computes true full-model
    self-structure AO, and returns the joined mesh object.
    """
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(fbx_path))

    mesh_objs = [o for o in bpy.data.objects if o.type == "MESH"]
    if not mesh_objs:
        raise RuntimeError(f"No mesh objects found in FBX: {fbx_path}")

    # Clear parent links while preserving world transform so scaling/applying never breaks hierarchy
    for obj in mesh_objs:
        mw = obj.matrix_world.copy()
        obj.parent = None
        obj.matrix_world = mw

    # Measure raw imported world bounds
    mins, maxs = compute_world_bounds(mesh_objs)
    raw_size = maxs - mins
    raw_max_dim = max(raw_size.x, raw_size.y, raw_size.z)
    print(
        f"  [Import] {fbx_path.name}: {len(mesh_objs)} mesh(es), "
        f"raw_size=({raw_size.x:.3f}, {raw_size.y:.3f}, {raw_size.z:.3f}), max_dim={raw_max_dim:.3f}"
    )

    if raw_max_dim <= 1e-6:
        raise RuntimeError(f"Degenerate mesh bounds in FBX: {fbx_path}")

    # Select all mesh objects and apply rotation & scale cleanly in temp scene
    bpy.ops.object.select_all(action="DESELECT")
    for obj in mesh_objs:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_objs[0]

    # Join all meshes into one temporary object so AO `only_local=True` captures inter-part self-occlusion
    if len(mesh_objs) > 1:
        bpy.ops.object.join()
    target_obj = bpy.context.view_layer.objects.active

    # Make sure object data is single-user before applying transforms
    if target_obj.data.users > 1:
        target_obj.data = target_obj.data.copy()

    # Apply existing rotation/scale (handles Meshy Rotation X=90 / Scale≈240 safely in temp copy)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)

    # Now compute post-apply bounds and normalize to metric target_world_size if specified
    mins, maxs = compute_world_bounds([target_obj])
    size = maxs - mins
    max_dim = max(size.x, size.y, size.z)

    if target_world_size is not None and target_world_size > 0.0:
        scale_factor = float(target_world_size) / max_dim
        target_obj.scale = (scale_factor, scale_factor, scale_factor)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        mins, maxs = compute_world_bounds([target_obj])
        size = maxs - mins
        print(
            f"  [Scale]  Normalized to target_world_size={target_world_size:.2f}m "
            f"(factor={scale_factor:.4f}), metric_size=({size.x:.3f}, {size.y:.3f}, {size.z:.3f})m"
        )
    else:
        print(
            f"  [Scale]  No --world-size provided; using native metric_size="
            f"({size.x:.3f}, {size.y:.3f}, {size.z:.3f})m"
        )

    # Verify UV map exists
    if not target_obj.data.uv_layers:
        raise RuntimeError(f"FBX has no UV layers: {fbx_path}")
    target_obj.data.uv_layers.active_index = 0
    return target_obj


# ---------------------------------------------------------------------------
# Cycles self-AO baking (distance-bounded, deterministic)
# ---------------------------------------------------------------------------
def _bake_emit_scalar(
    target_obj: bpy.types.Object,
    width: int,
    height: int,
    build_shader_fn,
    samples: int,
    margin: int,
    name: str,
) -> np.ndarray:
    """Generic deterministic Cycles EMIT baker returning float32 (H, W) in [0, 1]."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = int(samples)
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.use_denoising = False
    scene.cycles.seed = 0

    img = bpy.data.images.new(
        name=name,
        width=width,
        height=height,
        alpha=False,
        float_buffer=True,
    )
    img.colorspace_settings.name = "Non-Color"

    mat = bpy.data.materials.new(name=f"{name}_Mat")
    nt = mat.node_tree
    nt.nodes.clear()
    node_out = nt.nodes.new("ShaderNodeOutputMaterial")
    node_emit = nt.nodes.new("ShaderNodeEmission")
    out_socket = build_shader_fn(nt)
    nt.links.new(out_socket, node_emit.inputs["Color"])
    nt.links.new(node_emit.outputs["Emission"], node_out.inputs["Surface"])

    node_tex = nt.nodes.new("ShaderNodeTexImage")
    node_tex.image = img
    node_tex.select = True
    nt.nodes.active = node_tex

    target_obj.data.materials.clear()
    target_obj.data.materials.append(mat)
    for poly in target_obj.data.polygons:
        poly.material_index = 0

    bpy.ops.object.select_all(action="DESELECT")
    target_obj.select_set(True)
    bpy.context.view_layer.objects.active = target_obj

    scene.render.bake.margin = int(margin)
    if hasattr(scene.render.bake, "margin_type"):
        scene.render.bake.margin_type = "EXTEND"
    scene.render.bake.use_clear = True

    bpy.ops.object.bake(type="EMIT")

    buf = np.empty(width * height * 4, dtype=np.float32)
    img.pixels.foreach_get(buf)
    data = buf.reshape(height, width, 4)[:, :, 0].copy()
    bpy.data.images.remove(img)
    bpy.data.materials.remove(mat)
    return np.clip(data, 0.0, 1.0)


def bake_self_ao(
    target_obj: bpy.types.Object,
    width: int,
    height: int,
    ao_distance: float,
    samples: int,
    ao_samples: int,
    margin: int,
    ground_ao: bool = False,
) -> np.ndarray:
    """
    Bakes strictly self-structure distance-bounded AO (plus optional temporary
    floor plane contact AO at bbox min.z) using Cycles Emission bake with
    ShaderNodeAmbientOcclusion. Returns float32 (H, W) in [0, 1].
    """
    ground_obj = None
    if ground_ao:
        mins, maxs = compute_world_bounds([target_obj])
        span = max(maxs.x - mins.x, maxs.y - mins.y, 1.0) * 6.0
        cx = 0.5 * (mins.x + maxs.x)
        cy = 0.5 * (mins.y + maxs.y)
        bpy.ops.mesh.primitive_plane_add(size=span, location=(cx, cy, mins.z))
        ground_obj = bpy.context.view_layer.objects.active
        ground_obj.name = "__TempGroundOccluder__"

    def _build_ao(nt):
        node_ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
        node_ao.samples = int(ao_samples)
        # When baking with temp floor plane, empty scene guarantees only self + ground occlude
        node_ao.only_local = not ground_ao
        node_ao.inputs["Distance"].default_value = float(ao_distance)
        return node_ao.outputs["AO"]

    print(
        f"  [Bake]   Cycles EMIT-AO: {width}x{height}, distance={ao_distance:.2f}m, "
        f"samples={samples}, ao_samples={ao_samples}, margin={margin}px, ground_ao={ground_ao}"
    )
    ao = _bake_emit_scalar(target_obj, width, height, _build_ao, samples, margin, "__TempSelfAO__")

    if ground_obj is not None:
        bpy.data.objects.remove(ground_obj, do_unlink=True)
    return ao


def bake_height_norm(
    target_obj: bpy.types.Object,
    width: int,
    height: int,
    margin: int,
) -> np.ndarray:
    """Bakes normalized world Z height [0 at bottom .. 1 at top]."""
    mins, maxs = compute_world_bounds([target_obj])
    z_min = float(mins.z)
    z_span = max(float(maxs.z - mins.z), 1e-4)

    def _build_height(nt):
        geom = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.clamp = True
        mr.inputs["From Min"].default_value = z_min
        mr.inputs["From Max"].default_value = z_min + z_span
        mr.inputs["To Min"].default_value = 0.0
        mr.inputs["To Max"].default_value = 1.0
        nt.links.new(geom.outputs["Position"], sep.inputs["Vector"])
        nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
        return mr.outputs["Result"]

    return _bake_emit_scalar(target_obj, width, height, _build_height, 4, margin, "__TempHeight__")


def bake_normal_z01(
    target_obj: bpy.types.Object,
    width: int,
    height: int,
    margin: int,
) -> np.ndarray:
    """Bakes world normal Z remapped from [-1..1] to [0..1] (1=up, 0.5=vertical, 0=down)."""
    def _build_nz(nt):
        geom = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.clamp = True
        mr.inputs["From Min"].default_value = -1.0
        mr.inputs["From Max"].default_value = 1.0
        mr.inputs["To Min"].default_value = 0.0
        mr.inputs["To Max"].default_value = 1.0
        nt.links.new(geom.outputs["Normal"], sep.inputs["Vector"])
        nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
        return mr.outputs["Result"]

    return _bake_emit_scalar(target_obj, width, height, _build_nz, 4, margin, "__TempNormalZ__")


# ---------------------------------------------------------------------------
# Color-tinted AO composite & save
# ---------------------------------------------------------------------------
def composite_and_save(
    raw_backup_path: Path,
    out_albedo_path: Path,
    ao: np.ndarray,
    tint_hex: str,
    strength: float,
    ao_gamma: float = 1.0,
    height_norm: Optional[np.ndarray] = None,
    height_bottom: float = 1.0,
    height_top: float = 1.0,
    normal_z01: Optional[np.ndarray] = None,
    normal_contrast: float = 0.0,
    albedo_gain: float = 1.0,
    dump_ao_path: Optional[Path] = None,
) -> Dict[str, Any]:
    """
    Formula (in linear space to prevent muddy/black shadows):
      ao_shaped = ao ** ao_gamma
      TintedAO  = lerp(tint_lin, (1, 1, 1), ao_shaped)
      Final     = lerp(RawAlbedo, RawAlbedo * TintedAO, strength)
    Optional stylized zero-runtime-cost depth terms (applied cleanly via tint, never pure black):
      - height_norm: bottom-to-top warm grounding gradient
      - normal_z01:  top-facing vs vertical/underside face separation
      - albedo_gain: gentle overall value adjustment (e.g. separate shelf from bright floor)
    Preserves original alpha channel if source image has meaningful alpha.
    """
    raw_img = bpy.data.images.load(str(raw_backup_path))
    w, h = raw_img.size[0], raw_img.size[1]
    raw_buf = np.empty(w * h * 4, dtype=np.float32)
    raw_img.pixels.foreach_get(raw_buf)
    raw_rgba = raw_buf.reshape(h, w, 4)

    has_alpha = bool(raw_rgba[:, :, 3].min() < 0.999)
    raw_srgb = np.clip(raw_rgba[:, :, :3], 0.0, 1.0)
    raw_lin = srgb_to_linear(raw_srgb)

    tint_srgb = parse_hex_color_srgb(tint_hex)
    tint_lin = srgb_to_linear(tint_srgb)

    # 1. Color-tinted self-structure AO (shaped curve widens visible plank-joint falloff)
    ao_shaped = np.power(np.clip(ao, 0.0, 1.0), max(float(ao_gamma), 0.1))
    ao_3 = ao_shaped[:, :, None]
    tinted_ao = tint_lin[None, None, :] * (1.0 - ao_3) + ao_3
    s = float(np.clip(strength, 0.0, 1.0))
    final_lin = raw_lin * (1.0 - s) + (raw_lin * tinted_ao) * s

    # 2. Optional warm height gradient (grounding bottom tier -> airy top tier)
    if height_norm is not None and (abs(height_bottom - 1.0) > 1e-4 or abs(height_top - 1.0) > 1e-4):
        h_srgb = np.clip(height_bottom + (height_top - height_bottom) * np.clip(height_norm, 0.0, 1.0), 0.35, 1.25)
        # Convert scalar sRGB multiplier nicely with warm-tinted bottom shift
        h_lin = np.power(h_srgb, 2.2)[:, :, None]
        warm_bias = (1.0 - np.clip(height_norm, 0.0, 1.0))[:, :, None]
        h_tint = (1.0 - 0.35 * warm_bias) + 0.35 * warm_bias * tint_lin[None, None, :]
        final_lin = final_lin * np.clip(h_lin * (0.65 + 0.35 * h_tint), 0.25, 1.25)

    # 3. Optional top-vs-vertical/underside hemisphere contrast (separates plank tops from risers)
    if normal_z01 is not None and abs(normal_contrast) > 1e-4:
        # normal_z: -1..1 where 0=vertical, +1=up
        nz = np.clip(normal_z01 * 2.0 - 1.0, -1.0, 1.0)
        # smooth factor: up -> +0.12*c, vertical -> -0.55*c, down -> -1.0*c
        n_shift = np.where(nz >= 0.0, -0.42 + 0.56 * nz, -0.42 + 0.58 * nz)
        n_mul_srgb = np.clip(1.0 + float(normal_contrast) * n_shift, 0.55, 1.15)
        n_mul_lin = np.power(n_mul_srgb, 2.2)[:, :, None]
        final_lin = final_lin * n_mul_lin

    # 4. Optional overall value gain (helps light wood furniture separate from bright wood floor)
    if abs(albedo_gain - 1.0) > 1e-4:
        final_lin = final_lin * (float(albedo_gain) ** 2.2)

    final_srgb = np.clip(linear_to_srgb(final_lin), 0.0, 1.0)

    out_rgba = np.empty((h, w, 4), dtype=np.float32)
    out_rgba[:, :, :3] = final_srgb
    out_rgba[:, :, 3] = raw_rgba[:, :, 3] if has_alpha else 1.0

    # Save directly without view transform so exact albedo colors are preserved
    out_img = bpy.data.images.new(name="__TempOutAlbedo__", width=w, height=h, alpha=has_alpha)
    out_img.colorspace_settings.name = "sRGB"
    out_img.pixels.foreach_set(out_rgba.ravel())
    out_img.filepath_raw = str(out_albedo_path)
    out_img.file_format = "PNG"
    out_img.save()

    if dump_ao_path is not None:
        dump_ao_path.parent.mkdir(parents=True, exist_ok=True)
        ao_rgba = np.ones((h, w, 4), dtype=np.float32)
        ao_rgba[:, :, 0] = ao
        ao_rgba[:, :, 1] = ao
        ao_rgba[:, :, 2] = ao
        dbg_img = bpy.data.images.new(name="__TempDumpAO__", width=w, height=h, alpha=False)
        dbg_img.colorspace_settings.name = "Non-Color"
        dbg_img.pixels.foreach_set(ao_rgba.ravel())
        dbg_img.filepath_raw = str(dump_ao_path)
        dbg_img.file_format = "PNG"
        dbg_img.save()

    delta = final_srgb - raw_srgb
    stats = {
        "width": w,
        "height": h,
        "has_alpha": has_alpha,
        "ao_min": float(ao.min()),
        "ao_p10": float(np.percentile(ao, 10)),
        "ao_mean": float(ao.mean()),
        "raw_mean_luma": float((0.2126 * raw_srgb[:, :, 0] + 0.7152 * raw_srgb[:, :, 1] + 0.0722 * raw_srgb[:, :, 2]).mean()),
        "final_mean_luma": float((0.2126 * final_srgb[:, :, 0] + 0.7152 * final_srgb[:, :, 1] + 0.0722 * final_srgb[:, :, 2]).mean()),
        "max_darken": float((-delta).max()),
        "sha256": sha256_file(out_albedo_path),
    }
    return stats


# ---------------------------------------------------------------------------
# Entry pipeline per asset
# ---------------------------------------------------------------------------
def process_item(item: Dict[str, Any], backup_dir: Path, dump_ao_dir: Optional[Path] = None) -> Dict[str, Any]:
    name = item.get("name") or Path(item["fbx"]).stem
    fbx_path = resolve_path(item["fbx"])
    albedo_path = resolve_path(item["albedo"])

    if not fbx_path.exists():
        raise FileNotFoundError(f"FBX not found: {fbx_path}")
    if not albedo_path.exists():
        raise FileNotFoundError(f"Albedo PNG not found: {albedo_path}")

    preset = item.get("preset", "warm").lower()
    tint_hex = item.get("tint") or TINT_PRESETS.get(preset)
    if not tint_hex:
        raise ValueError(f"Unknown tint preset '{preset}'. Use 'warm', 'cool', or --tint '#RRGGBB'.")

    world_size = item.get("world_size")
    ao_distance = float(item.get("ao_distance", 0.35))
    ao_gamma = float(item.get("ao_gamma", 1.0))
    strength = float(item.get("strength", 0.40))
    ground_ao = bool(item.get("ground_ao", False))
    height_bottom = float(item.get("height_bottom", 1.0))
    height_top = float(item.get("height_top", 1.0))
    normal_contrast = float(item.get("normal_contrast", 0.0))
    albedo_gain = float(item.get("albedo_gain", 1.0))
    samples = int(item.get("samples", 48))
    ao_samples = int(item.get("ao_samples", 16))
    margin = int(item.get("margin", 8))

    print(
        f"\n=== [{name}] preset={preset} tint={tint_hex} strength={strength:.2f} "
        f"ao_dist={ao_distance:.2f}m gamma={ao_gamma:.2f} ground={ground_ao} "
        f"hgrad=({height_bottom:.2f}->{height_top:.2f}) ncon={normal_contrast:.2f} gain={albedo_gain:.2f} ==="
    )

    backup_path, created_new = ensure_raw_backup(albedo_path, backup_dir)
    if created_new:
        print(f"  [Backup] Created raw backup: {backup_path}")
    else:
        print(f"  [Backup] Reusing existing raw backup (idempotent): {backup_path}")

    # Load backup image just to read exact texture resolution before baking
    target_obj = import_and_normalize_mesh(fbx_path, world_size)
    raw_probe = bpy.data.images.load(str(backup_path))
    width, height = raw_probe.size[0], raw_probe.size[1]
    bpy.data.images.remove(raw_probe)

    ao = bake_self_ao(
        target_obj=target_obj,
        width=width,
        height=height,
        ao_distance=ao_distance,
        samples=samples,
        ao_samples=ao_samples,
        margin=margin,
        ground_ao=ground_ao,
    )

    height_norm = None
    if abs(height_bottom - 1.0) > 1e-4 or abs(height_top - 1.0) > 1e-4:
        height_norm = bake_height_norm(target_obj, width, height, margin)

    normal_z01 = None
    if abs(normal_contrast) > 1e-4:
        normal_z01 = bake_normal_z01(target_obj, width, height, margin)

    dump_ao_path = (dump_ao_dir / f"{name}_AO.png") if dump_ao_dir is not None else None
    stats = composite_and_save(
        raw_backup_path=backup_path,
        out_albedo_path=albedo_path,
        ao=ao,
        tint_hex=tint_hex,
        strength=strength,
        ao_gamma=ao_gamma,
        height_norm=height_norm,
        height_bottom=height_bottom,
        height_top=height_top,
        normal_z01=normal_z01,
        normal_contrast=normal_contrast,
        albedo_gain=albedo_gain,
        dump_ao_path=dump_ao_path,
    )

    print(
        f"  [Done]   {albedo_path.name} ({stats['width']}x{stats['height']}) | "
        f"AO min={stats['ao_min']:.3f} p10={stats['ao_p10']:.3f} mean={stats['ao_mean']:.3f} | "
        f"luma {stats['raw_mean_luma']:.3f}->{stats['final_mean_luma']:.3f} | "
        f"max_darken={stats['max_darken']:.3f} | sha256={stats['sha256'][:12]}"
    )

    return {
        "name": name,
        "fbx": str(fbx_path),
        "albedo": str(albedo_path),
        "backup": str(backup_path),
        "preset": preset,
        "tint": tint_hex,
        "world_size": world_size,
        "ao_distance": ao_distance,
        "strength": strength,
        "samples": samples,
        "margin": margin,
        **stats,
    }


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    else:
        argv = []

    p = argparse.ArgumentParser(description="Bake Cycles self-structure AO into Albedo PNG in-place.")
    p.add_argument("--batch", choices=["stage1"], help="Run a built-in batch preset.")
    p.add_argument("--config", help="Path to JSON file containing a list of job dicts.")
    p.add_argument("--fbx", help="Single model FBX path.")
    p.add_argument("--albedo", help="Single model Albedo PNG path.")
    p.add_argument("--name", help="Optional display name for single model mode.")
    p.add_argument("--preset", choices=list(TINT_PRESETS.keys()), default="warm", help="AO tint preset.")
    p.add_argument("--tint", help="Optional custom hex tint override, e.g. '#5C3B20'.")
    p.add_argument("--world-size", type=float, default=None, help="Target max dimension in meters (matches Unity scale).")
    p.add_argument("--ao-distance", type=float, default=0.35, help="Cycles AO ray distance in meters.")
    p.add_argument("--ao-gamma", type=float, default=1.0, help="AO curve exponent (>1 widens plank-joint falloff).")
    p.add_argument("--strength", type=float, default=0.40, help="Composite strength [0..1], default 0.40.")
    p.add_argument("--ground-ao", action="store_true", help="Add temp floor plane at min.z for grounded base contact AO.")
    p.add_argument("--height-bottom", type=float, default=1.0, help="Bottom height gradient multiplier (e.g. 0.72).")
    p.add_argument("--height-top", type=float, default=1.0, help="Top height gradient multiplier (e.g. 1.04).")
    p.add_argument("--normal-contrast", type=float, default=0.0, help="Upward-vs-vertical face contrast (e.g. 0.24).")
    p.add_argument("--albedo-gain", type=float, default=1.0, help="Overall sRGB value gain multiplier (e.g. 0.88).")
    p.add_argument("--samples", type=int, default=48, help="Cycles render samples (32~64), default 48.")
    p.add_argument("--ao-samples", type=int, default=16, help="Cycles AO node internal samples, default 16.")
    p.add_argument("--margin", type=int, default=8, help="Bake UV margin in pixels, default 8.")
    p.add_argument("--backup-dir", default=str(DEFAULT_BACKUP_DIR), help="Directory for *_BaseRaw.png backups (must be outside Assets/).")
    p.add_argument("--dump-ao-dir", default=None, help="Optional dir to save grayscale AO maps for debugging (outside Assets/).")
    p.add_argument("--report-json", default=None, help="Optional path to write batch summary JSON.")
    return p.parse_args(argv)


def main() -> int:
    args = parse_args()
    backup_dir = resolve_path(args.backup_dir)
    dump_ao_dir = resolve_path(args.dump_ao_dir) if args.dump_ao_dir else None

    # Safety guardrail: refuse to write raw backups inside Unity Assets/
    assets_root = (REPO_ROOT / "Project" / "Assets").resolve()
    if backup_dir == assets_root or assets_root in backup_dir.parents:
        raise ValueError(f"Backup dir must be strictly outside Project/Assets/: {backup_dir}")
    if dump_ao_dir is not None and (dump_ao_dir == assets_root or assets_root in dump_ao_dir.parents):
        raise ValueError(f"Dump AO dir must be strictly outside Project/Assets/: {dump_ao_dir}")

    jobs: List[Dict[str, Any]] = []
    if args.batch == "stage1":
        jobs = [dict(x) for x in STAGE1_BATCH]
        # Allow CLI overrides on top of stage1 preset when explicitly given
        for j in jobs:
            if args.tint:
                j["tint"] = args.tint
            if args.strength != 0.40:
                j["strength"] = args.strength
            if args.samples != 48:
                j["samples"] = args.samples
            if args.ao_samples != 16:
                j["ao_samples"] = args.ao_samples
            if args.margin != 8:
                j["margin"] = args.margin
    elif args.config:
        cfg_path = resolve_path(args.config)
        with open(cfg_path, "r", encoding="utf-8") as f:
            jobs = json.load(f)
    elif args.fbx and args.albedo:
        jobs = [
            {
                "name": args.name or Path(args.fbx).stem,
                "fbx": args.fbx,
                "albedo": args.albedo,
                "preset": args.preset,
                "tint": args.tint,
                "world_size": args.world_size,
                "ao_distance": args.ao_distance,
                "ao_gamma": args.ao_gamma,
                "strength": args.strength,
                "ground_ao": args.ground_ao,
                "height_bottom": args.height_bottom,
                "height_top": args.height_top,
                "normal_contrast": args.normal_contrast,
                "albedo_gain": args.albedo_gain,
                "samples": args.samples,
                "ao_samples": args.ao_samples,
                "margin": args.margin,
            }
        ]
    else:
        print("Error: specify --batch stage1, --config <json>, or both --fbx and --albedo.", file=sys.stderr)
        return 2

    results: List[Dict[str, Any]] = []
    for item in jobs:
        results.append(process_item(item, backup_dir=backup_dir, dump_ao_dir=dump_ao_dir))

    print(f"\nCompleted {len(results)} asset(s). Raw backups stored at: {backup_dir}")
    if args.report_json:
        report_path = resolve_path(args.report_json)
        report_path.parent.mkdir(parents=True, exist_ok=True)
        with open(report_path, "w", encoding="utf-8") as f:
            json.dump(results, f, indent=2, ensure_ascii=False)
        print(f"Summary JSON saved to: {report_path}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
