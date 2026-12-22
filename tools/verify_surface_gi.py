"""Offline preflight for the R/B lighting assets used by the Windows player."""

import math
import re
from pathlib import Path

CTCC = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC"
SCENES = CTCC / "Scenes"
REAL = SCENES / "AnSinh_Bootstrap"
REPORT = CTCC / "Generated/Lightmaps"


def require(ok, message):
    if not ok:
        raise ValueError(message)


def asset_guid(asset):
    meta = Path(str(asset) + ".meta").read_text(encoding="utf-8")
    match = re.search(r"^guid: ([0-9a-f]{32})$", meta, re.M)
    require(match and asset.stat().st_size > 0, f"Bad GI asset {asset}")
    return match[1]


def textures(directory, pattern):
    result = {}
    for path in directory.glob(pattern):
        guid = asset_guid(path)
        require(guid not in result, f"Duplicate GUID {guid} for {path}")
        result[guid] = path
    require(result, f"No {pattern} in {directory}")
    return result


def mesh_ids(path):
    """The receiver mesh copies and the unmodified details must both resolve."""
    ids = set(re.findall(rb"^--- !u!43 &(-?\d+)\r?$", path.read_bytes(), re.M))
    require(ids, f"No mesh data in {path}")
    return asset_guid(path), {i.decode() for i in ids}


def validate_zone(scene, text, maps, cubes):
    def entries(group, key, class_id):
        block = re.search(rf"^  {group}:\n((?:  (?:- |  ).+\n)+)", text, re.M)
        require(block, f"{scene}: missing {group}")
        parts = block[1].split(f"  - {key}: ")[1:]
        refs = set(re.findall(rf"^--- !u!{class_id} &(-?\d+)$", text, re.M))
        seen = set()
        for entry in parts:
            ref = re.match(r"\{fileID: (-?\d+)\}", entry)
            require(ref and ref[1] in refs and ref[1] not in seen, f"{scene}: invalid or repeated {key}")
            seen.add(ref[1])
        require(parts, f"{scene}: empty {group}")
        return parts

    surfaces = entries("bakedSurfaces", "renderer", 23)
    rooms = entries("roomCaptures", "probe", 215)
    for layer in ("real", "report"):
        for entry in surfaces:
            atlas = re.search(rf"{layer}Atlas: \{{fileID: 2800000, guid: (\w+),", entry)
            require(atlas and atlas[1] in maps[layer], f"{scene}: invalid {layer} atlas")
            st = re.search(rf"{layer}ST: \{{x: (.+?), y: (.+?), z: (.+?), w: (.+?)\}}", entry)
            require(st and all(math.isfinite(float(v)) for v in st.groups())
                    and float(st[1]) > 0 and float(st[2]) > 0, f"{scene}: invalid {layer} UV transform")
        for entry in rooms:
            cube = re.search(rf"{layer}: \{{fileID: 8900000, guid: (\w+),", entry)
            require(cube and cube[1] in cubes[layer], f"{scene}: invalid {layer} cubemap")
    print(f"{scene}: {len(surfaces)} surfaces, {len(rooms)} room probes")
    return len(surfaces), len(rooms)


def main():
    maps = {"real": textures(REAL, "Lightmap-*_comp_light.exr"), "report": textures(REPORT, "Report-*.exr")}
    cubes = {"real": textures(REAL, "ReflectionProbe-*.exr"), "report": textures(REPORT, "*-Room-*.exr")}
    for pair in (maps, cubes):
        require(not (pair["real"].keys() & pair["report"].keys()), "R/B asset GUID collision")
    lighting = asset_guid(REAL / "LightingData.asset")
    geometry = dict(mesh_ids(path) for path in (REPORT / "ReceiverUV.asset", CTCC / "Generated/TileGeometry.asset"))
    require(len(geometry) == 2, "Receiver and detail geometry GUID collision")
    scenes = [p for p in sorted(SCENES.glob("*.unity")) if p.stem != "AnSinh"]
    require(len(scenes) == 9, "Expected bootstrap and eight playable regions")
    local_ids = set()
    n = rooms = 0
    for path in scenes:
        text = path.read_text(encoding="utf-8")
        for ref, guid in re.findall(r"m_Mesh: \{fileID: (-?\d+), guid: (\w+), type: 2\}", text):
            if guid in geometry:
                require(ref in geometry[guid], f"{path.stem}: broken mesh {guid} {ref}")
        data = re.search(r"m_LightingDataAsset: \{fileID: (-?\d+), guid: (\w+),", text)
        require(data and data[2] == lighting and data[1] != "0" and data[1] not in local_ids,
                f"{path.stem}: missing or incorrect lighting data")
        local_ids.add(data[1])
        if path.stem != "AnSinh_Bootstrap":
            count, captures = validate_zone(path.stem, text, maps, cubes)
            n += count
            rooms += captures
    print(f"WORLD-GI-Q01 PASS: {len(scenes)} scenes, {n} surfaces, {rooms} room probes, "
          f"{len(maps['real'])} R and {len(maps['report'])} B lightmaps")


if __name__ == "__main__":
    main()
