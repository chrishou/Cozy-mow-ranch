import json, math

d = json.load(open("economy_v9.json", encoding="utf-8"))
M = d["map_layout_portrait_9_16"]
W, H = M["world"]["w"], M["world"]["h"]

rects = []
def add_rect(name, x, y, w, h, group="solid"):
    rects.append((name, x, y, x + w, y + h, group))

def add_center(name, cx, cy, w, h, group="pad"):
    add_rect(name, cx - w / 2, cy - h / 2, w, h, group)

for k, v in M["left_service_strip"].items():
    add_center("left." + k, v["cx"], v["cy"], v["w"], v["h"], "service")

for k, v in M["pen_pipelines"].items():
    r = v["pen_max_rect"]
    add_rect(f"pen.{k}", r["x"], r["y"], r["w"], r["h"], "pen")
    t = v["trough"]; add_center(f"trough.{k}", t["cx"], t["cy"], t["w"], t["h"], "trough")
    p = v["processor"]; add_center(f"proc.{k}", p["cx"], p["cy"], p["w"], p["h"], "proc")
    mp = v["manage_pad"]; add_center(f"pen_pad.{k}", mp["cx"], mp["cy"], mp["w"], mp["h"], "pad")
    if "processor_upgrade_pad" in v:
        up = v["processor_upgrade_pad"]; add_center(f"proc_pad.{k}", up["cx"], up["cy"], up["w"], up["h"], "pad")
    if "trough_upgrade_pad" in v:
        tp = v["trough_upgrade_pad"]; add_center(f"trough_pad.{k}", tp["cx"], tp["cy"], tp["w"], tp["h"], "pad")

RL = M["right_logistics_column"]
for k in ["stage2_gate", "workshop_hire", "mower_bench", "hay_baler", "hay_baler_upgrade"]:
    v = RL[k]; add_center("right." + k, v["cx"], v["cy"], v["w"], v["h"], "right")
wh = RL["warehouse"]
add_rect("right.warehouse", wh["x"], wh["y"], wh["w"], wh["h"], "warehouse")

gf = M["grass_field_frame"]
add_rect("grass_frame", gf["x"], gf["y"], gf["w"], gf["h"], "frame")
for p in d["grass_system"]["plots"]:
    add_rect(p["id"], p["x"], p["y"], p["w"], p["h"], "plot")

sh = M["shop"]
sb = sh["bounds"]; add_rect("shop.bounds", sb["x"], sb["y"], sb["w"], sb["h"], "shop")
for k, v in sh["south_pads"].items():
    add_center("south." + k, v["cx"], v["cy"], v["w"], v["h"], "pad")

tb = M["wholesale_truck_bay"]["bounds"]
add_rect("truck.bounds", tb["x"], tb["y"], tb["w"], tb["h"], "truck")
st = M["street"]["bounds"]
add_rect("street.bounds", st["x"], st["y"], st["w"], st["h"], "street")

print("=== Bounds Check (1260 x 2240, margin 40) ===")
for name, x1, y1, x2, y2, g in rects:
    if x1 < 40 or y1 < 40 or x2 > W - 40 or y2 > H - 40:
        print(f"  OUT/MARGIN: {name}: ({x1},{y1})..({x2},{y2})")

print("\n=== Overlap Check (excluding plots inside grass_frame) ===")
for i in range(len(rects)):
    for j in range(i + 1, len(rects)):
        n1, a1, b1, a2, b2, g1 = rects[i]
        n2, c1, d1, c2, d2, g2 = rects[j]
        if {g1, g2} == {"frame", "plot"}:
            continue
        ox = min(a2, c2) - max(a1, c1)
        oy = min(b2, d2) - max(b1, d1)
        if ox > -12 and oy > -12:  # overlap or <12px clearance
            tag = "OVERLAP" if (ox > 0 and oy > 0) else "TIGHT(<12px)"
            print(f"  {tag}: {n1} <-> {n2}: dx={ox:.1f}, dy={oy:.1f}")

print("\n=== Grass Grid Fit Check ===")
grid = d["grass_system"]["grid_per_plot"]
for p in d["grass_system"]["plots"]:
    span_w = (grid["cols"] - 1) * grid["pitch_px"]
    span_h = (grid["rows"] - 1) * grid["pitch_px"]
    print(f"  {p['id']}: rect={p['w']}x{p['h']}, tuft_centers_span={span_w}x{span_h}, margin_x={(p['w']-span_w)/2:.1f}, margin_y={(p['h']-span_h)/2:.1f}")

print("\n=== Key Walking Distances & Times @ 250 px/s ===")
spd = d["time_and_progression"]["player_base_speed_px_s"]
pts = {
    "plot_1": (478 + 182, 842 + 100),
    "plot_3": (84 + 182, 842 + 100),
    "trough_chicken": (287, 655),
    "trough_sheep": (287, 415),
    "trough_cow": (287, 175),
    "bakery": (790, 655),
    "loom": (790, 415),
    "cheese": (790, 175),
    "baler": (970, 1075),
    "bench": (1045, 895),
    "warehouse": (965, 700),
    "shop_shelves": (355, 1495),
    "cashier": (735, 1495),
    "truck": (955, 1555),
    "street": (500, 1920),
}
pairs = [
    ("plot_1", "trough_chicken"), ("plot_1", "trough_cow"), ("plot_1", "baler"),
    ("plot_1", "bench"), ("trough_chicken", "bakery"), ("bakery", "shop_shelves"),
    ("cheese", "shop_shelves"), ("warehouse", "truck"), ("cashier", "street"),
    ("plot_1", "cheese"), ("trough_cow", "street")
]
for a, b in pairs:
    (x1, y1), (x2, y2) = pts[a], pts[b]
    dist = math.hypot(x1 - x2, y1 - y2)
    print(f"  {a:15s} -> {b:15s}: {dist:6.1f} px  ({dist/spd:.2f}s straight, {dist*1.18/spd:.2f}s w/detour)")
