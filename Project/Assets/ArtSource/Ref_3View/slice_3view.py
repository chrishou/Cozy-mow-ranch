#!/usr/bin/env python3
"""
正交三视图自动切分脚本（16:9 三视图 -> 3 张 1024x1024 1:1 白底标准视角图）
用法：在当前目录直接运行 `python slice_3view.py`
"""

from pathlib import Path
from PIL import Image

SUPPORTED_EXTS = {".png", ".jpg", ".jpeg", ".webp"}
VIEW_NAMES = ("Front", "Side", "Back")
WHITE_THRESHOLD = 248
CANVAS_SIZE = 1024
MARGIN_RATIO = 0.08
RESAMPLE_LANCZOS = getattr(getattr(Image, "Resampling", Image), "LANCZOS")


def to_rgb_on_white(img: Image.Image) -> Image.Image:
    """Convert image to RGB, compositing any alpha channel onto pure white."""
    if img.mode in ("RGBA", "LA") or (img.mode == "P" and "transparency" in img.info):
        rgba = img.convert("RGBA")
        bg = Image.new("RGBA", rgba.size, (255, 255, 255, 255))
        return Image.alpha_composite(bg, rgba).convert("RGB")
    return img.convert("RGB")


def find_foreground_bbox(panel: Image.Image, threshold: int = WHITE_THRESHOLD):
    """Find bounding box of pixels with any RGB channel < threshold."""
    width, height = panel.size
    gray = panel.convert("L")
    # Any channel < threshold => min(R, G, B) < threshold.
    r, g, b = panel.split()
    mask_r = r.point(lambda v: 255 if v < threshold else 0)
    mask_g = g.point(lambda v: 255 if v < threshold else 0)
    mask_b = b.point(lambda v: 255 if v < threshold else 0)

    from PIL import ImageChops
    fg_mask = ImageChops.lighter(ImageChops.lighter(mask_r, mask_g), mask_b)
    bbox = fg_mask.getbbox()
    if bbox is None:
        return (0, 0, width, height)
    return bbox


def normalize_to_square(panel: Image.Image) -> Image.Image:
    """Crop white margins, scale proportionally with 8% margin, and center on 1024x1024 #FFFFFF."""
    bbox = find_foreground_bbox(panel)
    cropped = panel.crop(bbox)
    cw, ch = cropped.size

    margin = int(round(CANVAS_SIZE * MARGIN_RATIO))
    max_side = CANVAS_SIZE - 2 * margin
    scale = min(max_side / cw, max_side / ch)
    new_w = max(1, int(round(cw * scale)))
    new_h = max(1, int(round(ch * scale)))

    resized = cropped.resize((new_w, new_h), RESAMPLE_LANCZOS)
    canvas = Image.new("RGB", (CANVAS_SIZE, CANVAS_SIZE), (255, 255, 255))
    paste_x = (CANVAS_SIZE - new_w) // 2
    paste_y = (CANVAS_SIZE - new_h) // 2
    canvas.paste(resized, (paste_x, paste_y))
    return canvas


def process_image(src_path: Path, sliced_root: Path) -> str:
    """Split a 16:9 3-view image into Front/Side/Back 1024x1024 PNGs."""
    asset_key = src_path.stem[len("Ref_3View_"):]
    out_dir = sliced_root / asset_key
    out_dir.mkdir(parents=True, exist_ok=True)

    with Image.open(src_path) as raw:
        img = to_rgb_on_white(raw)

    width, height = img.size
    x1 = width // 3
    x2 = (2 * width) // 3
    boxes = (
        (0, 0, x1, height),
        (x1, 0, x2, height),
        (x2, 0, width, height),
    )

    for view_name, box in zip(VIEW_NAMES, boxes):
        panel = img.crop(box)
        square = normalize_to_square(panel)
        out_path = out_dir / f"{asset_key}_{view_name}.png"
        square.save(out_path, format="PNG")

    return asset_key


def main() -> None:
    base_dir = Path(__file__).resolve().parent
    sliced_root = base_dir / "Sliced"

    candidates = sorted(
        p for p in base_dir.iterdir()
        if p.is_file()
        and not p.name.startswith(".")
        and p.name.startswith("Ref_3View_")
        and p.suffix.lower() in SUPPORTED_EXTS
    )

    if not candidates:
        print(f"[slice_3view] 未在 {base_dir} 发现 Ref_3View_* 原图。")
        return

    processed = []
    for src_path in candidates:
        asset_key = process_image(src_path, sliced_root)
        processed.append(asset_key)
        print(f"[OK] {src_path.name} -> Sliced/{asset_key}/{asset_key}_{{Front,Side,Back}}.png (1024x1024)")

    print(f"[slice_3view] 完成，共处理 {len(processed)} 个资产（输出 {len(processed) * 3} 张 1024x1024 PNG）。")


if __name__ == "__main__":
    main()
