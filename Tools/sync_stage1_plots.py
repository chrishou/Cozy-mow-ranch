"""Check Stage 1 plot costs against the runtime CSV. Pass --write to sync scene defaults."""
import argparse
import csv
import re
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "Project/Assets/_Game"
scene = root / "Scenes/Stage1_Ranch.scene"
rules = (root / "Scripts/Ranch/V10/RanchV10Rules.cs").read_text(encoding="utf-8")
resources = dict(re.findall(r"^        (\w+) = (\d+)", rules.split("enum RanchV10Tool")[0], re.M))
with (root / "Resources/V10_3/v10_3_plots.csv").open(encoding="utf-8-sig") as fp:
    rows = list(csv.DictReader(fp))
plots = {row["plotId"]: row for row in rows}
assert len(plots) == len(rows)
seen = set()


def sync(match):
    key = match[1]
    row = plots[key]
    assert key not in seen
    seen.add(key)
    text = match[0]
    for field, column in (("cashCost", "cashCost"), ("buildDurationSeconds", "buildDurationSec"),
                          ("unlockDay", "day"), ("prereqPlotId", "prereqPlotId"),
                          ("defaultUnlocked", "defaultUnlocked"), ("isLongTermTeaser", "isTeaser")):
        text, n = re.subn(r"^  " + field + r":.*$", f"  {field}: {row[column]}", text, flags=re.M)
        assert n == 1, (key, field)
    materials = ""
    for item in filter(None, row["materialCosts"].split(";")):
        resource, amount = item.split(":")
        assert int(amount) > 0
        materials += f"\n  - resource: {resources[resource]}\n    required: {amount}\n    deposited: 0"
    text, n = re.subn(r"  materialCosts:.*?(?=\n  buildDurationSeconds:)",
                      "  materialCosts:" + (materials or " []"), text, flags=re.S)
    assert n == 1
    return text


args = argparse.ArgumentParser()
args.add_argument("--write", action="store_true")
raw = scene.read_bytes()
src = raw.decode("utf-8").replace("\r\n", "\n")
result = re.sub(r"  plotId: (plot_\w+)\n.*?  payRingAnchor:", sync, src, flags=re.S)
assert seen == set(plots), seen ^ set(plots)
write_mode = args.parse_args().write
doc = next((root.parents[2] / "Docs/Design").glob("*GDD).md"))
before = doc.read_bytes()
text = before.decode("utf-8").replace("\r\n", "\n")
with (root / "Resources/V10_3/v10_3_resources.csv").open(encoding="utf-8-sig") as fp:
    names = {x["resourceKey"]: x["displayName"] for x in csv.DictReader(fp)}
table = ["| 编号 | 建造区 | 绿钞 | 材料 | 基础秒数 |", "|---:|---|---:|---|---:|"]
for i, row in enumerate(rows, 1):
    items = []
    for part in filter(None, row["materialCosts"].split(";")):
        key, count = part.split(":")
        items.append(f"{names.get(key, key)} × {count}")
    material = "、".join(items) or "—"
    table.append(f"| {i:02} | {row['displayName']} | {row['cashCost']} | {material} | {row['buildDurationSec']} |")
updated, changes = re.subn(r"(?<=<!-- V106_COSTS -->).*?(?=<!-- /V106_COSTS -->)",
                           "\n" + "\n".join(table) + "\n", text, flags=re.S)
assert changes == 1
for path, original, old, new in ((scene, raw, src, result), (doc, before, text, updated)):
    if old == new:
        continue
    if not write_mode:
        raise SystemExit(f"{path.name} differs from CSV. Run with --write to sync.")
    if b"\r\n" in original:
        new = new.replace("\n", "\r\n")
    path.write_bytes(new.encode("utf-8"))
print(f"{len(seen)} plot budgets in sync")
