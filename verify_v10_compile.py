from pathlib import Path
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parent
source = root / "Project" / "Assembly-CSharp.csproj"
target_dir = root / "verification"
target_dir.mkdir(exist_ok=True)
target = target_dir / "Assembly-CSharp.V10.Verify.csproj"
ns = "http://schemas.microsoft.com/developer/msbuild/2003"
ET.register_namespace("", ns)
tree = ET.parse(source)
project = tree.getroot()
compile_group = None
included = set()
for child in project:
    if child.tag != f"{{{ns}}}ItemGroup":
        continue
    for item in child:
        if item.tag == f"{{{ns}}}Compile":
            compile_group = child if compile_group is None else compile_group
            raw = item.attrib["Include"]
            included.add(str(Path(raw)).lower())
            item.attrib["Include"] = str((root / "Project" / raw).resolve())
        elif item.tag == f"{{{ns}}}None":
            raw = item.attrib.get("Include", "")
            if raw:
                item.attrib["Include"] = str((root / "Project" / raw).resolve())
        elif item.tag == f"{{{ns}}}ProjectReference":
            raw = item.attrib.get("Include", "")
            if raw:
                item.attrib["Include"] = str((root / "Project" / raw).resolve())
for hint in project.iter(f"{{{ns}}}HintPath"):
    if hint.text and not Path(hint.text).is_absolute():
        hint.text = str((root / "Project" / hint.text).resolve())
for output in project.iter(f"{{{ns}}}OutputPath"):
    output.text = str(target_dir / "bin") + "\\"
extra = [
    root / "Project" / "Assets" / "_Game" / "Scripts" / "Ranch" / "RanchGameManager.V10.cs",
    root / "Project" / "Assets" / "_Game" / "Scripts" / "UI" / "RanchUIManager.V10.cs",
]
extra.extend(sorted((root / "Project" / "Assets" / "_Game" / "Scripts" / "Ranch" / "V10").glob("*.cs")))
for path in extra:
    relative = str(path.relative_to(root / "Project")).lower()
    if relative in included:
        continue
    ET.SubElement(compile_group, f"{{{ns}}}Compile", {"Include": str(path)})
tree.write(target, encoding="utf-8", xml_declaration=True)
print(target)
