"""Check the actual Blender kit outputs and the Unity library built for DEC-WORLD-15."""
from collections import Counter
import json
from pathlib import Path
import re
import struct

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Prototype/Assets/CTCC/Art"
LIB = ROOT / "docs/campus/hospital-prop-library.json"


def verify():
    items = json.loads(LIB.read_text(encoding="utf-8"))["items"]
    props = [p for p in items if p["sourceFbx"].startswith("CTCC_REAL_Dressing")]
    parts = {p["subPart"] for p in props}
    assert len(parts) == len(props) == 60, len(parts)
    assert Counter(name[-2:] for name in parts) == {"_R": 30, "_B": 30}
    assert all(name[:-2]+"_R" in parts and name[:-2]+"_B" in parts for name in parts)
    assert len({p["sourceFbx"] for p in props}) == 5
    counts = [p["triangleCount"] for p in props]
    assert min(counts) >= 1200 and max(counts) <= 9500 and sum(counts) <= 320000, (min(counts), max(counts), sum(counts))
    maps = list((ART/"Textures").glob("CAMPUS2_Dressing*.png"))
    assert len(maps) == 2
    for path in maps:
        assert struct.unpack(">IIBB", path.read_bytes()[16:26]) == (2048,2048,8,6)
    def guid(asset):
        return re.search(r"^guid: (\w+)",Path(str(asset)+".meta").read_text(),re.M).group(1)
    materials = ART.parent / "Generated/Materials"
    for p in props:
        assert p["colliderPolicy"] == "NonSolid"
        assert (ROOT / p["sourceBlend"]).is_file()
        assert (ROOT / p["thumbnailPath"]).stat().st_size > 256
        prefab = (ROOT / "Prototype" / p["prefabPath"]).read_text(encoding="utf-8")
        assert "Collider:" not in prefab and "m_CastShadows: 1" not in prefab
        assert "LODGroup:" in prefab and "m_FadeMode: 1" in prefab, p["libId"]
        assert p["subPart"] in prefab
        state = p["subPart"][-1]
        atlas = ART / "Textures" / f"CAMPUS2_Dressing_{state}.png"
        names = (["DressingPreview_"+p["subPart"]] if p["sourceFbx"].endswith("Wet")
                 else ["CAMPUS2_Dressing"+suffix+state for suffix in ("","Metal")])
        mats = [materials / f"Reference_{n}.mat" for n in names]
        bound = [m for m in mats if guid(m) in prefab]
        assert bound and all(guid(atlas) in m.read_text() for m in bound), p["libId"]
        assert "m_AnimateCrossFading: 1" in prefab
        assert "m_CastShadows: 0" in prefab
        assert all(int(f) & 1 == 0 for f in re.findall(r"m_StaticEditorFlags: (\d+)",prefab))
        if max(p["measuredSizeMeters"]) < .45:
            assert "screenRelativeHeight: 0.036" in prefab, p["libId"]
    cabinet = next(p for p in items if p["libId"] == "LIB-WARD-005")
    case = (ROOT / "Prototype" / cabinet["prefabPath"]).read_text(encoding="utf-8")
    for part in ("CabinetCase","CabinetDoor","CabinetDrawer"):
        assert "m_Name: "+part in case, part
    print(f"DEC-WORLD-15 5 kits / 30 pairs / {min(counts)}..{max(counts)} tris / total {sum(counts)}")
    print("60 prefab bindings, no colliders or shadows, CrossFade, two 2048 RGBA atlases, three cabinet parts")


if __name__ == "__main__":
    verify()
