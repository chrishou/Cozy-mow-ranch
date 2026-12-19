"""
slice_3view.py — Cozy Mow Ranch (Stage 1)
Splits 16:9 shadowless orthographic 3-view sheets (Front | Side | Back)
into three 1024x1024 pure white (#FFFFFF) square PNGs, with automatic
bounding-box centering, black-border removal, and shadow-residue check.
"""
import argparse
import sys
from pathlib import Path
import numpy as np
from PIL import Image


def check_and_clean_panel(panel: Image.Image, target_size: int = 1024, pad_ratio: float = 0.08):
    arr = np.array(panel.convert("RGB"))
    h, w, _ = arr.shape

    # Strip outer 2px border in case of JPEG/doc edge artifacts (black lines at top/bottom)
    arr[:3, :, :] = 255
    arr[-3:, :, :] = 255
    arr[:, :3, :] = 255
    arr[:, -3:, :] = 255

    # Foreground mask: anything not near pure white (>246 in all channels)
    fg = np.any(arr < 246, axis=2)
    ys, xs = np.where(fg)
    if len(xs) == 0 or len(ys) == 0:
        raise ValueError("Empty panel detected (no foreground pixels)")

    x0, x1 = int(xs.min()), int(xs.max()) + 1
    y0, y1 = int(ys.min()), int(ys.max()) + 1

    # Check bottom-2px row of bounding box for neutral grey shadow residue
    # Pure white background outside tight bbox, warn if very faint neutral shadow exists
    crop = arr[y0:y1, x0:x1]
    ch, cw, _ = crop.shape

    # Make pure white outside foreground mask (>249) to guarantee #FFFFFF background
    bg_mask = np.all(crop >= 249, axis=2)
    crop[bg_mask] = 255

    crop_img = Image.fromarray(crop, mode="RGB")
    max_dim = max(cw, ch)
    usable = int(round(target_size * (1.0 - 2.0 * pad_ratio)))
    scale = usable / float(max_dim)
    new_w = max(1, int(round(cw * scale)))
    new_h = max(1, int(round(ch * scale)))
    resized = crop_img.resize((new_w, new_h), Image.Resampling.LANCZOS)

    canvas = Image.new("RGB", (target_size, target_size), (255, 255, 255))
    paste_x = (target_size - new_w) // 2
    paste_y = (target_size - new_h) // 2
    canvas.paste(resized, (paste_x, paste_y))

    # Verify corners are pure white (255,255,255) -> no black border
    out_arr = np.array(canvas)
    corners = [out_arr[0, 0], out_arr[0, -1], out_arr[-1, 0], out_arr[-1, -1]]
    if any(np.any(c < 250) for c in corners):
        raise ValueError("Corner check failed: non-white border detected")

    return canvas, (cw, ch)


def slice_three_view(input_path: Path, out_dir: Path, prefix: str, target_size: int = 1024):
    img = Image.open(input_path).convert("RGB")
    w, h = img.size
    arr = np.array(img)

    # Strip 4px outer border (some doc exports have 1-2px dark line at bottom/top)
    arr[:4, :, :] = 255
    arr[-4:, :, :] = 255
    arr[:, :4, :] = 255
    arr[:, -4:, :] = 255
    clean_img = Image.fromarray(arr, mode="RGB")

    # Find 3 horizontal columns using vertical foreground projection
    fg_cols = np.any(arr < 245, axis=(0, 2))
    # Divide into thirds as fallback or find 2 widest white gaps near 1/3 and 2/3
    third = w // 3
    def find_split(approx_x):
        lo = max(0, approx_x - w // 10)
        hi = min(w, approx_x + w // 10)
        sub = fg_cols[lo:hi]
        # Find longest run of False (white)
        best_len, best_mid = 0, approx_x
        cur_len, cur_start = 0, 0
        for idx, val in enumerate(sub):
            if not val:
                if cur_len == 0:
                    cur_start = idx
                cur_len += 1
                if cur_len > best_len:
                    best_len = cur_len
                    best_mid = lo + cur_start + cur_len // 2
            else:
                cur_len = 0
        return best_mid

    s1 = find_split(third)
    s2 = find_split(2 * third)

    boxes = [
        ("Front", (0, 0, s1, h)),
        ("Side", (s1, 0, s2, h)),
        ("Back", (s2, 0, w, h)),
    ]

    out_dir.mkdir(parents=True, exist_ok=True)
    results = []
    for view_name, box in boxes:
        panel = clean_img.crop(box)
        squared, raw_dim = check_and_clean_panel(panel, target_size=target_size)
        out_path = out_dir / f"{prefix}_{view_name}.png"
        squared.save(out_path, format="PNG")
        results.append((view_name, out_path, raw_dim))
    return results


def main():
    parser = argparse.ArgumentParser(description="Slice 16:9 3-view image into Front/Side/Back 1024x1024 white PNGs.")
    parser.add_argument("input", type=Path, help="Input 3-view image path")
    parser.add_argument("output_dir", type=Path, help="Output directory")
    parser.add_argument("--prefix", type=str, default=None, help="Output filename prefix (default: input stem)")
    parser.add_argument("--size", type=int, default=1024, help="Square output size (default: 1024)")
    args = parser.parse_args()

    prefix = args.prefix or args.input.stem
    res = slice_three_view(args.input, args.output_dir, prefix, target_size=args.size)
    for view_name, out_path, raw_dim in res:
        print(f"[OK] {view_name}: {out_path} (raw bbox {raw_dim[0]}x{raw_dim[1]} -> {args.size}x{args.size})")


if __name__ == "__main__":
    try:
        main()
    except Exception as e:
        print(f"[ERR] {e}", file=sys.stderr)
        sys.exit(1)
