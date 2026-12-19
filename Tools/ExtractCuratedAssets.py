import os
import re
import shutil
import subprocess
import sys
import tarfile

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
MODELS_DIR = os.path.join(REPO_ROOT, "ArtSource", "Models")
THIRDPARTY_DIR = os.path.join(REPO_ROOT, "Project", "Assets", "ThirdParty")
SCRATCH_DIR = os.path.join(REPO_ROOT, "Tools", "_tmp_extract")
SEVEN_Z = r"C:\Program Files\AMD\AMDInstallManager\7z.exe"

GUID_RE = re.compile(rb"guid:\s*([0-9a-fA-F]{32})")


def swap_nibbles(raw: bytes) -> bytes:
    return bytes(((x & 0x0F) << 4) | ((x & 0xF0) >> 4) for x in raw)


def find_referenced_guids(blob: bytes, guid_nibble_map: dict[bytes, str]) -> list[str]:
    if not blob:
        return []
    if blob.startswith(b"%YAML") or b"guid:" in blob[:2048]:
        return [g.decode("ascii").lower() for g in GUID_RE.findall(blob)]
    # Binary Unity serialized asset (.prefab / .mat / .asset): GUIDs are stored nibble-swapped
    found: list[str] = []
    for nib, g in guid_nibble_map.items():
        if nib in blob:
            found.append(g)
    return found

ALLOWED_EXTS = {
    ".prefab", ".fbx", ".obj", ".dae", ".mat",
    ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff",
    ".anim", ".controller", ".overridecontroller", ".asset", ".mask",
}
FORBIDDEN_EXTS = {".cs", ".asmdef", ".asmref", ".dll", ".unity", ".lighting", ".shader", ".cginc"}
TEXT_SCAN_EXTS = {".prefab", ".mat", ".controller", ".overridecontroller", ".anim", ".asset", ".mask"}

CURATED_TARGETS = {
    "4143_低面风格资产合集.rar": [
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/lawn-mower-ride.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/car-passenger.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/rickshaw.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/bike-old.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Vehicles_T/cars/bus-passenger.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/egg.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/milk-box.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/hay-cube.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/cheese-circle.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/cheese-slice.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Stones_T/stone-diamond.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Tools_T/broom.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Farm_T/farm-flower-bed.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Clouds_T/cloud-small.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Leaves_T/leaf-triangle.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/banana-peel.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Food_T/water-bottle-crushed.prefab",
        "Assets/polyperfect/Low Poly Ultimate Pack/T/- Prefabs_T/Nature_T/Grass_T/grass-basic.prefab",
    ],
    "4103_幻想冒险城市场.rar": [
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_CargoTruck.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Truck_LightBlue.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Truck_White.prefab",
        "Assets/City Adventure/Prefabs/CityBuildings/Building_Pharmacy.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Bus_Yellow.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Red.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Yellow.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Car_Small_Blue.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Bike_Bike.prefab",
        "Assets/City Adventure/Prefabs/CityVehciles/Vehicle_Bike_Scooter_Orange.prefab",
        "Assets/City Adventure/Prefabs/CityProps/Trash.prefab",
    ],
    "4039_低面卡通图标资产.rar": [
        "Assets/PolygonIcons/Prefabs/SM_Icon_Syringe_01.prefab",
        "Assets/PolygonIcons/Prefabs/SM_Icon_Megaphone_01.prefab",
        "Assets/PolygonIcons/Prefabs/SM_Icon_Medical_01.prefab",
        "Assets/PolygonIcons/Prefabs/SM_Icon_Weather_Vane_01.prefab",
        "Assets/PolygonIcons/Prefabs/SM_Icon_Gem_01.prefab",
    ],
    "4110_低面动画人物集合.rar": [
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/man_farm.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/woman_farm.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/man_doctor.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/man_police.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/man_mechanic.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/man_casual.prefab",
        "Assets/polyperfect/Low Poly Animated People/- Prefabs/woman_casual.prefab",
    ],
    "4379_低面小岛场景包.rar": [
        "Assets/Low Poly Floating Islands/Prefabs/LPFI_Backyardland/Cake_1.prefab",
        "Assets/Low Poly Floating Islands/Prefabs/LPFI_Backyardland/Cake_2.prefab",
    ],
}


def is_safe_asset_path(asset_path: str) -> bool:
    norm = asset_path.replace("\\", "/")
    lower = norm.lower()
    if any(seg in lower for seg in ("/postprocessing/", "/demo/", "/demos/")):
        return False
    _, ext = os.path.splitext(lower)
    if ext in FORBIDDEN_EXTS:
        return False
    return ext in ALLOWED_EXTS


def extract_pack(rar_name: str, target_paths: list[str]) -> tuple[int, int, list[str]]:
    rar_path = os.path.join(MODELS_DIR, rar_name)
    if not os.path.isfile(rar_path):
        raise FileNotFoundError(f"Missing RAR archive: {rar_path}")

    if os.path.exists(SCRATCH_DIR):
        shutil.rmtree(SCRATCH_DIR)
    os.makedirs(SCRATCH_DIR, exist_ok=True)

    res = subprocess.run(
        [SEVEN_Z, "e", f"-o{SCRATCH_DIR}", "-y", "-r", rar_path, "*.unitypackage"],
        stdout=subprocess.DEVNULL,
        stderr=subprocess.PIPE,
    )
    if res.returncode != 0:
        raise RuntimeError(f"7z failed on {rar_name}: {res.stderr.decode('gbk', errors='ignore')}")

    pkgs = [
        os.path.join(SCRATCH_DIR, f)
        for f in os.listdir(SCRATCH_DIR)
        if f.lower().endswith(".unitypackage")
    ]
    if not pkgs:
        raise RuntimeError(f"No .unitypackage extracted from {rar_name}")
    pkg_path = pkgs[0]

    guid_to_path: dict[str, str] = {}
    path_to_guid: dict[str, str] = {}
    guid_members: dict[str, dict[str, tarfile.TarInfo]] = {}

    extracted_files = 0
    extracted_bytes = 0
    missing_targets: list[str] = []

    try:
        with tarfile.open(pkg_path, "r:gz") as tf:
            for member in tf.getmembers():
                if not member.isfile():
                    continue
                parts = member.name.lstrip("./").split("/")
                if len(parts) != 2:
                    continue
                guid, kind = parts[0].lower(), parts[1]
                if kind == "pathname":
                    f = tf.extractfile(member)
                    if f:
                        p = f.read().decode("utf-8", errors="ignore").splitlines()[0].strip().replace("\\", "/")
                        guid_to_path[guid] = p
                        path_to_guid[p] = guid
                elif kind in ("asset", "asset.meta"):
                    guid_members.setdefault(guid, {})[kind] = member

            guid_nibble_map = {
                swap_nibbles(bytes.fromhex(g)): g
                for g in guid_to_path
                if len(g) == 32
            }

            queue: list[str] = []
            visited: set[str] = set()
            for tp in target_paths:
                g = path_to_guid.get(tp)
                if not g:
                    missing_targets.append(tp)
                else:
                    queue.append(g)

            while queue:
                g = queue.pop(0)
                if g in visited:
                    continue
                visited.add(g)

                asset_path = guid_to_path.get(g)
                if not asset_path or not is_safe_asset_path(asset_path):
                    continue

                members = guid_members.get(g, {})
                if "asset" not in members:
                    continue

                _, ext = os.path.splitext(asset_path.lower())
                rel_path = asset_path[7:] if asset_path.startswith("Assets/") else asset_path
                dest_path = os.path.join(THIRDPARTY_DIR, rel_path.replace("/", os.sep))
                os.makedirs(os.path.dirname(dest_path), exist_ok=True)

                asset_bytes = tf.extractfile(members["asset"]).read()
                with open(dest_path, "wb") as out_f:
                    out_f.write(asset_bytes)
                extracted_files += 1
                extracted_bytes += len(asset_bytes)

                meta_bytes = b""
                if "asset.meta" in members:
                    meta_bytes = tf.extractfile(members["asset.meta"]).read()
                    with open(dest_path + ".meta", "wb") as out_m:
                        out_m.write(meta_bytes)

                if ext in TEXT_SCAN_EXTS:
                    for ref_l in find_referenced_guids(asset_bytes, guid_nibble_map):
                        if ref_l not in visited and ref_l in guid_to_path:
                            queue.append(ref_l)
                if meta_bytes:
                    for ref_l in find_referenced_guids(meta_bytes, guid_nibble_map):
                        if ref_l not in visited and ref_l in guid_to_path:
                            queue.append(ref_l)
    finally:
        if os.path.exists(SCRATCH_DIR):
            shutil.rmtree(SCRATCH_DIR, ignore_errors=True)

    return extracted_files, extracted_bytes, missing_targets


def main() -> int:
    total_files = 0
    total_bytes = 0
    all_missing: list[str] = []

    for rar_name, targets in CURATED_TARGETS.items():
        files, nbytes, missing = extract_pack(rar_name, targets)
        total_files += files
        total_bytes += nbytes
        all_missing.extend(missing)
        print(
            f"[Extract] {rar_name}: {files} assets ({nbytes / (1024 * 1024):.2f} MB), "
            f"missing={len(missing)}",
            flush=True,
        )
        for m in missing:
            print(f"  MISSING: {m}", flush=True)

    print(
        f"[Extract Summary] Total: {total_files} assets, {total_bytes / (1024 * 1024):.2f} MB",
        flush=True,
    )
    if all_missing:
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
