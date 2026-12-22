"""Measure tangent normals before and after import-source bakes, including lower mips."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path

import numpy as np
from PIL import Image

from bake_layered_wear import DECALS
from bake_material_relief import LARGE, PACKED

ROOT = Path(__file__).resolve().parents[1]
TEXTURES = ROOT / "Prototype/Assets/CTCC/Art/Textures"
HERO = ("CAMPUS2_RealArchKit", "CAMPUS2_RealMainInfra", "CAMPUS2_RealVN2005Ward", "LOC03_WardBed")


def measure(path):
    with Image.open(path) as im:
        image = np.asarray(im.convert("RGB"))
    # Stream 128 rows at a time. Average the X and Y population standard deviations.
    total = np.zeros(3)
    sq = np.zeros(3)
    n = 0
    bad = 0
    for start in range(0, image.shape[0], 128):
        v = image[start:start+128].astype(np.float32) * (2/255) - 1
        lengths = np.sqrt(np.einsum("ijk,ijk->ij", v, v))
        bad += np.count_nonzero((lengths < .975) | (lengths > 1.025) | (v[:,:,2] < 0))
        v /= lengths[:,:,None]
        total += v.sum(axis=(0,1), dtype=np.float64)
        sq += (v*v).sum(axis=(0,1), dtype=np.float64)
        n += lengths.size
    sigma = np.sqrt(np.maximum(0, sq[:2]/n - (total[:2]/n)**2))
    box = Image.fromarray(image).resize((256,256), Image.Resampling.BOX)
    v = np.asarray(box, np.float32) * (2/255) - 1
    v /= np.linalg.norm(v, axis=-1, keepdims=True)
    return dict(size=image.shape[1], height=image.shape[0], xy=round(float(sigma.mean()),6),
                xy256=round(float(v[:,:,:2].std(axis=(0,1)).mean()),6),
                invalid=int(bad), sha256=hashlib.sha256(path.read_bytes()).hexdigest())


def summary(entries, metric="xy"):
    values = np.array([m[metric] for m in entries])
    return dict(count=len(entries), below05=int((values < .05).sum()), below08=int((values < .08).sum()),
                p50_p90_p95_p99=np.percentile(values,[50,90,95,99]).round(5).tolist())


def validate_set(maps):
    """Check all authored channels, including the two layers sharing an atlas."""
    for key in LARGE | {"WardLinen"}:
        if (maps[key]["size"], maps[key]["height"]) != (4096,4096) or maps[key]["invalid"]:
            raise ValueError("Invalid 4K normal: " + key)
    for suffix in ("Color", "Mask"):
        with Image.open(TEXTURES / ("WardLinen_" + suffix + ".png")) as im:
            if im.size != (4096,4096):
                raise ValueError("Missing 4K linen " + suffix)
    for key in PACKED:
        size = maps[key]["size"] // (2 if key in LARGE else 1)
        for layer in ("R", "B"):
            with Image.open(TEXTURES / (key + layer + "_Mask.png")) as im:
                if im.mode != "RGBA" or im.size != (size,size):
                    raise ValueError("Invalid mask: " + key + layer)
                height = np.asarray(im.getchannel("B"))
            if np.ptp(height) < 16:
                raise ValueError("No height variation: " + key + layer)
            if layer == "R":
                reference = height
            elif not np.array_equal(reference, height):
                raise ValueError("Height changes when switching layers: " + key)
    for key in DECALS:
        if (maps[key]["size"], maps[key]["height"]) != (2048,2048) or maps[key]["invalid"]:
            raise ValueError("Bad decal normal: " + key)
        for suffix in ("", "_Mask"):
            with Image.open(TEXTURES / (key + suffix + ".png")) as im:
                if im.mode != "RGBA" or im.size != (2048,2048):
                    raise ValueError("Bad decal channels: " + key + suffix)
                alpha = np.asarray(im.getchannel("A"))
            if not np.ptp(alpha) or (not suffix and (alpha[[0,-1]].any() or alpha[:,[0,-1]].any())):
                raise ValueError("Check decal edge or smoothness: " + key + suffix)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("output", type=Path)
    ap.add_argument("--before", type=Path)
    ap.add_argument("--capture-baseline", action="store_true", help="Measure a fresh export before applying relief")
    args = ap.parse_args()
    images = sorted(TEXTURES.glob("*.png"))
    sizes = Counter()
    for p in images:
        with Image.open(p) as im:
            sizes["%dx%d" % im.size] += 1
    maps = {p.stem[:-7]: measure(p) for p in images if p.name.endswith("_Normal.png")}
    info = dict(png=len(images), sizes=sizes, normals=summary(maps.values()),
                normals256=summary(maps.values(), "xy256"))
    if not args.capture_baseline:
        validate_set(maps)
    if args.before:
        baseline = json.loads(args.before.read_text(encoding="utf-8"))
        old = baseline.get("baseline", baseline)["maps"]
        fixed = [maps[key] for key in old]
        changed = [k for k in old if old[k]["sha256"] != maps[k]["sha256"]]
        info.update(originalSet=summary(fixed), originalSet256=summary(fixed, "xy256"), changed=len(changed))
        for key in HERO:
            if maps[key]["size"] != 4096 or maps[key]["xy256"] <= old[key]["xy256"]:
                raise ValueError("Missing real mid-scale relief: " + key)
        bad = [key for key in maps if (key in changed or key not in old) and maps[key]["invalid"]]
        if bad:
            raise ValueError("Bad normals: " + str(bad))
    print(json.dumps(info, indent=2))
    for key in HERO:
        print(key, maps[key])
    args.output.write_text(json.dumps(dict(**info, maps=maps), indent=2) + "\n")


if __name__ == "__main__":
    main()
