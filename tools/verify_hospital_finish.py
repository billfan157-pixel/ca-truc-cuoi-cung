"""Verify DEC-WORLD-19 floor projections, compiled map bindings and matched Windows views."""
import argparse
import csv
import hashlib
import json
import re
from collections import Counter
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Prototype/Assets/CTCC/Art"


def check(condition, message):
    if not condition:
        raise ValueError(message)


def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def coverage():
    # A prefab with two materials only counts once. This measures direct serialized
    # references, not runtime replacements, mesh count or visible screen area.
    def guid(path):
        meta = Path(str(path) + ".meta").read_text(encoding="utf-8")
        return re.search(r"^guid: (\w+)", meta, re.M)[1]

    names = {"HospitalSurface", "CloseUpHeroPBR", "HospitalPropPBR"}
    shaders = {guid(ART / (name + ".shader")): name for name in names}
    materials = {}
    for path in (ART.parent / "Generated/Materials").glob("*.mat"):
        match = re.search(r"m_Shader: .+guid: (\w+)", path.read_text(encoding="utf-8"))
        if match and match[1] in shaders:
            materials[guid(path)] = shaders[match[1]]

    def references(path):
        ids = re.findall(r"fileID: 2100000, guid: (\w+)", path.read_text(encoding="utf-8"))
        return {materials[g] for g in ids if g in materials}

    groups = {}
    for path in sorted((ART / "Library").rglob("LIB-*.prefab")):
        key = path.stem.split("_")[0].split("-")[1]
        row = groups.setdefault(key, Counter())
        matches = references(path)
        row["items"] += 1
        row["hasFinishShader"] += int(bool(matches))
        row.update(sorted(matches))
    scenes = {path.stem: sorted(references(path)) for path in sorted((ART.parent / "Scenes").glob("*.unity"))
              if path.stem.startswith(("LOC", "Campus_"))}
    check(len(scenes) >= 8 and all(scenes.values()) and groups, "Missing hospital material references")
    return dict(prefabGroups=groups, sceneMaterialRefs=scenes)


def sources():
    info = {}
    for name, shape, fmt in (("AnSinhFloorContacts", (4096, 2048), 27), ("AnSinhFinish", (1024, 1024), 25)):
        path = ART / "Resources" / (name + ".png")
        meta = Path(str(path) + ".meta").read_text(encoding="utf-8")
        for field in ("sRGBTexture: 0", "enableMipMap: 1", f"textureFormat: {fmt}", "streamingMipmaps: 0"):
            check(field in meta, f"{name} importer: missing {field}")
        image = Image.open(path)
        check(image.size == shape, f"{name} size {image.size}")
        info[name] = {"size": image.size, "sha256": sha(path)}
        if name == "AnSinhFinish":
            channels = np.asarray(image)
            check(channels.shape[-1] == 4, "Missing finish channel")
            check(all(channels[:, :, c].std() > 9 for c in range(4)), "Flat numerical surface")
            continue
        field = np.asarray(image)[::-1, :, :2]
        pages = {}
        for page, u, v, side in (("core", 0, 0, 2048), ("1F", 2048, 0, 1024),
                                 ("2F", 3072, 0, 1024), ("3F", 2048, 1024, 1024), ("B1", 3072, 1024, 1024)):
            a = field[v:v+side, u:u+side]
            counts = (a > 18).sum(axis=(0, 1))
            check(all(32 < c < side*side*.85 for c in counts), "Empty/saturated page " + page)
            diff = int((np.abs(a[:, :, 0].astype(np.int16) - a[:, :, 1]) > 10).sum())
            pages[page] = dict(occupiedRB=counts.tolist(), diffOver10=diff)
        info[name]["pages"] = pages
        check(pages["core"]["diffOver10"] > 5000, "R and B room imprints are not separated")
        # World-to-PNG registration. Open circulation at x=4, bed at (8,7).
        def at(x, z):
            return field[round((z+12)*64), round((x+16)*64)]
        check(all(at(4, z).max() < 16 for z in (-6, -4, 0, 4, 8)), "Imprint across circulation")
        check(at(8, 7).min() > 20 and at(8, 4.7).max() < 16, "Bed/aisle registration")
    for shader in ["HospitalSurface", "HospitalPropPBR", "CloseUpHeroPBR"]:
        text = (ART / (shader + "Pass.hlsl")).read_text(encoding="utf-8")
        for token in ("HospitalFinish.hlsl", "IndirectFinish(", "FilterFinish(", "SoftenHotspot("):
            check(token in text, f"{shader}: {token}")
    return info


def frame(path):
    rgb = np.asarray(Image.open(path).convert("RGB"))
    check(rgb.shape == (1080, 1920, 3), str(path))
    r, g, b = rgb.transpose(2, 0, 1)
    check(((r > 246) & (b > 246) & (g < 12)).sum() < 64, f"Magenta {path}")
    # Display-referred 8-bit luma. Neither lux nor a human visibility score.
    y = (54*r.astype(np.uint16) + 183*g.astype(np.uint16) + 19*b.astype(np.uint16) + 128) >> 8
    hist = np.bincount(y.ravel(), minlength=256)
    pct = np.searchsorted(np.cumsum(hist), np.array([.1, .5, .95, .99])*y.size)
    check(y.mean() > .8 and y.max() > 12, f"Blank {path}")
    return y, dict(p10_50_95_99=pct.tolist(), under8=round(100*hist[:8].sum()/y.size, 3),
                   over234=round(100*hist[235:].sum()/y.size, 3),
                   over249=round(100*hist[250:].sum()/y.size, 4))


def paired(before, after, expected):
    poses = []
    for folder in (before, after):
        log = (folder / "gameplay.txt").read_text(encoding="utf-8-sig")
        check(log.strip().endswith("RESULT=PASS"), f"Probe failed {folder}")
        poses.append(sorted(re.findall(r"^.*? eye=\([^\n)]+\)", log, re.M)))
    check(poses[0] and poses[0] == poses[1], f"Different camera positions {after}")
    files = {f.name for f in before.glob("*.png")}
    check(files == {f.name for f in after.glob("*.png")} and len(files) == expected, str(after))
    result = {}
    for key in sorted(files):
        a, base = frame(before/key)
        b, new = frame(after/key)
        diff = int((np.abs(a.astype(np.int16) - b) > 4).sum())
        result[key[:-4]] = dict(before=base, after=new, changedOver4=diff)
        if key.startswith("ka103w-sluice"):
            # Old visibility failure left a smooth sky gradient at the back of the room.
            def edges(im):
                return int((np.abs(np.diff(im[260:680, 240:1680].astype(np.int16), axis=1)) > 6).sum())
            result[key[:-4]]["wallEdges"] = [edges(a), edges(b)]
            check(edges(b) > 1800, "Check back wall and sluice equipment " + key)
    return result


def benchmark(folder):
    result = (folder/"result.txt").read_text(encoding="utf-8-sig")
    check("passed=True" in result, str(folder))
    with (folder/"frames.csv").open(encoding="utf-8-sig") as f:
        rows = list(csv.DictReader(f))
    stats = dict(total=len(rows), focused=sum(int(x["focused"]) for x in rows))
    for key in ("wall_ms", "gpu_ms", "draws", "triangles", "system_bytes", "unity_bytes"):
        vals = np.array([float(row[key]) for row in rows])
        vals = vals[vals > 0]
        check(len(vals) > 0, "Missing samples " + key)
        stats[key] = {"positive": len(vals), "p50_p95": np.round(np.percentile(vals, [50, 95]), 4).tolist()}
    return stats


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, help="Folder containing dressing, relief, ka, before-ka")
    parser.add_argument("--baseline", type=Path, help="Prior Player captures qa-dressing and qa-relief (defaults to --run)")
    parser.add_argument("--json", type=Path)
    args = parser.parse_args()
    report = {"sources": sources(), "coverage": coverage()}
    if args.run:
        run = args.run
        txt = (run/"relief/gameplay.txt").read_text(encoding="utf-8-sig")
        check("4096x2048 BC5" in txt and "1024x1024 BC7" in txt, "Missing finish bindings in Player")
        baseline = args.baseline or run
        report["dressing"] = paired(baseline/"qa-dressing", run/"dressing", 30)
        report["relief"] = paired(baseline/"qa-relief", run/"relief", 24)
        report["ka"] = paired(run/"before-ka", run/"ka", 20)
        for name in ("bench", "before-bench"):
            if (run/name/"result.txt").exists():
                report[name] = benchmark(run/name)
    if args.json:
        args.json.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("WORLD-FINISH validation passed", list(report))
