"""Pixel checks for the controlled Editor and Windows material captures.

python tools/verify_material_views.py --editor <capture> --reference <pre-upgrade>
python tools/verify_material_views.py --player <folder-containing-gameplay.txt>
"""
import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image

EDITOR = ("bed", "sheet", "blanket", "wall", "corridor", "ward", "frame", "bedside",
          "flaking", "tracks", "drain", "bank", "steel", "desk", "reception", "switch", "timber")
CONTROLS = ("wall", "corridor", "flaking", "tracks", "drain", "switch")
PLAYER = ("bed", "side", "hall", "wheels", "desk", "morgue")


def pixels(path, size):
    with Image.open(path) as frame:
        if frame.size != size:
            raise ValueError(f"{path}: expected {size}, found {frame.size}")
        rgb = np.asarray(frame.convert("RGB"))
    r, g, b = rgb.transpose(2, 0, 1)
    if ((r > 230) & (b > 230) & (g < 30)).any():
        raise ValueError(f"Magenta pixels, check shader support: {path}")
    return rgb


def compare(a, b, name, limit):
    delta = np.abs(a.astype(np.int16) - b).max(axis=2)
    changed = int(np.count_nonzero(delta > 4))
    if changed < limit:
        raise ValueError(f"{name}: only {changed} pixels changed above 4/255")
    return changed


def editor(captures, reference):
    size = (1536, 960)
    result = {"frames": 0, "beforeAfter": {}, "wearOffOn": {}}
    for layer in ("R", "B"):
        for subject in EDITOR:
            name = f"{subject}-{layer}"
            after = pixels(captures / (name + ".png"), size)
            if after.mean() < 1:
                raise ValueError(f"Blank Editor capture: {name}")
            result["frames"] += 1
            if reference:
                before = pixels(reference / (name + ".png"), size)
                if before.mean() < 1:
                    raise ValueError(f"Blank reference: {name}")
                result["beforeAfter"][name] = compare(before, after, name, 1)
            if layer != "R" or subject not in CONTROLS:
                continue
            clean = pixels(captures / (name + "-no-wear.png"), size)
            if clean.mean() < 1:
                raise ValueError(f"Blank control: {name}")
            result["wearOffOn"][name] = compare(clean, after, name, 20)
            if subject == "wall":
                # Fixed camera in MaterialReliefQA. The printed instructions
                # stand 40 mm proud of the wall behind them.
                area = np.s_[277:624, 897:1116]
                peak = int(np.abs(clean[area].astype(np.int16) - after[area]).max())
                if peak > 2:
                    raise ValueError(f"Projected wear on the wash chart: {peak}/255")
                result["chartMaxDelta"] = peak
    return result


def player(captures):
    verification = (captures / "gameplay.txt").read_text(encoding="utf-8-sig").splitlines()
    if not verification or verification[-1] != "RESULT=PASS":
        raise ValueError("Runtime material verification failed")
    if sum("4096x4096 BC5 mips=13" in row for row in verification) != 8:
        raise ValueError("Missing 4K normal bindings")
    if sum(row.startswith("PBR decal ") for row in verification) != 19:
        raise ValueError("Missing projector families (expected 19 DEC-WORLD-18 layered wear families)")
    changes = {}
    for layer in ("R", "B"):
        for subject in PLAYER:
            name = f"{subject}-{layer}"
            off, on = (pixels(captures / f"{name}-{state}.png", (1920, 1080))
                       for state in ("ambient", "torch"))
            if on.mean() < 1 or not np.any(off):
                raise ValueError(f"Blank Player capture: {name}")
            changes[name] = compare(off, on, name, 1000)
    return changes


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    mode = ap.add_mutually_exclusive_group(required=True)
    mode.add_argument("--editor", type=Path)
    mode.add_argument("--player", type=Path)
    ap.add_argument("--reference", type=Path)
    args = ap.parse_args()
    if args.reference and not args.editor:
        ap.error("--reference requires --editor")
    report = editor(args.editor, args.reference) if args.editor else player(args.player)
    print(json.dumps(report, indent=2))

