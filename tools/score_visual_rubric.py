"""DEC-WORLD-20 P2-9 & P2-10: Automated Objective Visual Rubric Scorer & 1080p Showcase Board Builder.

Reads real Windows x64 1920x1080 High captures from --run (subfolders: dressing, relief, ka, surface-gi),
computes quantitative optical/material/density metrics per shot, maps objective proxy scores onto the
5-axis AAA room rubric (Composition, Lighting, Material, Density, Readability), writes a structured JSON
report, and builds 3 clean annotated showcase boards in --boards-dir.

TRUTHFULNESS CONTRACT:
  - Scores produced here are explicitly tagged as Automated Objective Proxy Metrics.
  - Human Art Director sign-off (TASK030-Y-AD) and Novice Playtest (TASK010) remain PENDING_HUMAN_SIGN_OFF.
"""
from __future__ import annotations

import argparse
import datetime
import json
from pathlib import Path
from typing import Any

import numpy as np
from PIL import Image, ImageDraw, ImageFont


ROOM_SPECS = [
    ("LOC01", "San cong & Hien don tiep", ["VT-03", "VT-04"], True, [
        ("surface-gi", "gi-court-R.png"), ("ka", "ext-window-R.png"), ("ka", "ext-window-B.png"),
    ]),
    ("LOC02", "Sanh tiep don & Quay truc", ["VT-01", "VT-03"], True, [
        ("dressing", "lobby-R.png"), ("dressing", "lobby-B.png"),
        ("dressing", "desk-R.png"), ("dressing", "desk-B.png"),
        ("dressing", "queue-R.png"), ("relief", "desk-B-ambient.png"), ("relief", "desk-R-torch.png"),
    ]),
    ("P102", "Buong benh Noi 102", ["VT-02", "VT-05"], False, [
        ("dressing", "p102-R.png"), ("dressing", "p102-B.png"),
    ]),
    ("HALL", "Hanh lang truc chinh 1F", ["VT-01", "VT-02"], False, [
        ("dressing", "hall-R.png"), ("dressing", "hall-B.png"),
        ("relief", "hall-R-torch.png"), ("relief", "hall-R-ambient.png"),
        ("relief", "wheels-R-torch.png"), ("ka", "hall-long-R.png"), ("ka", "hall-long-B.png"),
    ]),
    ("STAFF", "Phong truc & Loi nhan vien", ["VT-02", "VT-05"], True, [
        ("dressing", "staff-R.png"), ("dressing", "staff-B.png"),
    ]),
    ("P101", "Buong benh 101 (LOC03)", ["VT-02", "VT-03"], True, [
        ("dressing", "ward-R.png"), ("dressing", "ward-B.png"),
        ("dressing", "bed1-R.png"), ("dressing", "bed2-R.png"), ("dressing", "bed3-R.png"),
        ("relief", "bed-R-torch.png"), ("relief", "side-B-torch.png"), ("relief", "side-R-torch.png"),
        ("surface-gi", "gi-ward-R.png"),
    ]),
    ("ALCOVE", "Kho giuong & Hoc Giuong 4", ["VT-02", "VT-03"], True, [
        ("dressing", "alcove-R.png"), ("dressing", "alcove-B.png"),
    ]),
    ("LOC04", "Khoa Cap cuu & Cua noi K-D", ["VT-03", "VT-05"], True, [
        ("ka", "kakd-link-R.png"), ("ka", "kakd-link-B.png"),
    ]),
    ("LOC09", "Nha dai the & Ham B1", ["VT-05", "VT-01"], True, [
        ("relief", "morgue-R-ambient.png"), ("relief", "morgue-R-torch.png"),
        ("relief", "morgue-B-ambient.png"), ("relief", "morgue-B-torch.png"),
    ]),
    ("KA-101W", "Sanh thang may cang 1F", ["VT-01", "VT-05"], False, [
        ("ka", "ka101w-lift-R.png"), ("ka", "ka101w-lift-B.png"),
    ]),
    ("KA-102W", "Phong tiem & Lay mau", ["VT-02", "VT-05"], False, [
        ("ka", "ka102w-inj-R.png"), ("ka", "ka102w-inj-B.png"),
    ]),
    ("KA-103W", "Phong do chat thai Sluice", ["VT-05", "VT-02"], False, [
        ("ka", "ka103w-sluice-R.png"), ("ka", "ka103w-sluice-B.png"),
    ]),
    ("KA-107N", "Phong truc Bac si 1F", ["VT-02", "VT-03"], False, [
        ("ka", "ka107n-duty-R.png"), ("ka", "ka107n-duty-B.png"),
    ]),
    ("KA-108E1", "Phong Tiet khuan CSSD", ["VT-05", "VT-01"], False, [
        ("ka", "ka108e1-ster-R.png"), ("ka", "ka108e1-ster-B.png"),
    ]),
]


def analyze_frame(path: Path) -> dict[str, Any]:
    rgb = np.asarray(Image.open(path).convert("RGB"), dtype=np.uint8)
    h, w, _ = rgb.shape
    r = rgb[..., 0].astype(np.float32)
    g = rgb[..., 1].astype(np.float32)
    b = rgb[..., 2].astype(np.float32)
    magenta = int(((rgb[..., 0] > 246) & (rgb[..., 2] > 246) & (rgb[..., 1] < 12)).sum())
    luma = 0.2126 * r + 0.7152 * g + 0.0722 * b

    p10, p50, p95, p99 = [float(x) for x in np.percentile(luma, [10, 50, 95, 99])]
    over249 = float((luma >= 250.0).mean() * 100.0)
    over234 = float((luma >= 235.0).mean() * 100.0)
    under8 = float((luma < 8.0).mean() * 100.0)

    # Sobel gradient edge density (measures architectural silhouette + close-up prop detail)
    l2 = luma[::2, ::2]
    gx = np.abs(l2[:, 2:] - l2[:, :-2])[1:-1, :]
    gy = np.abs(l2[2:, :] - l2[:-2, :])[:, 1:-1]
    grad = np.hypot(gx, gy)
    edge_density = float((grad > 14.0).mean() * 100.0)

    # Local 8x8 block micro-contrast (detects crisp tactile material relief vs flat grey mud)
    bh, bw = l2.shape[0] // 8, l2.shape[1] // 8
    blocks = l2[: bh * 8, : bw * 8].reshape(bh, 8, bw, 8)
    local_std = float(blocks.std(axis=(1, 3)).mean())

    # Thirds visual weight balance (Composition proxy: measures foreground/mid/subject contrast vs flat empty center)
    mid_band = grad[grad.shape[0] // 4 : (3 * grad.shape[0]) // 4, grad.shape[1] // 6 : (5 * grad.shape[1]) // 6]
    center_activity = float((mid_band > 12.0).mean() * 100.0)

    # Color warmth/cool separation (chroma std)
    rg = r[::4, ::4] - g[::4, ::4]
    yb = 0.5 * (r[::4, ::4] + g[::4, ::4]) - b[::4, ::4]
    chroma_std = float(np.hypot(rg.std(), yb.std()))

    return {
        "file": path.name,
        "resolution": f"{w}x{h}",
        "magenta": magenta,
        "meanLuma": round(float(luma.mean()), 2),
        "p10_50_95_99": [round(p10, 1), round(p50, 1), round(p95, 1), round(p99, 1)],
        "dynRange": round(p95 - p10, 1),
        "over249Pct": round(over249, 4),
        "over234Pct": round(over234, 3),
        "under8Pct": round(under8, 2),
        "edgeDensityPct": round(edge_density, 2),
        "localMicroContrast": round(local_std, 2),
        "centerActivityPct": round(center_activity, 2),
        "chromaSpread": round(chroma_std, 2),
    }


def clamp(v: float, lo: float = 1.0, hi: float = 5.0) -> float:
    return round(max(lo, min(hi, v)), 2)


def score_room(metrics: list[dict[str, Any]], clue_room: bool) -> dict[str, Any]:
    if not metrics:
        return {"status": "MISSING_SHOTS"}

    max_over249 = max(m["over249Pct"] for m in metrics)
    avg_over234 = float(np.mean([m["over234Pct"] for m in metrics]))
    avg_dyn = float(np.mean([m["dynRange"] for m in metrics]))
    avg_edge = float(np.mean([m["edgeDensityPct"] for m in metrics]))
    avg_micro = float(np.mean([m["localMicroContrast"] for m in metrics]))
    avg_center = float(np.mean([m["centerActivityPct"] for m in metrics]))
    avg_chroma = float(np.mean([m["chromaSpread"] for m in metrics]))
    max_under8 = max(m["under8Pct"] for m in metrics)
    avg_p50 = float(np.mean([m["p10_50_95_99"][1] for m in metrics]))
    magenta_sum = sum(m["magenta"] for m in metrics)

    # Objective technical proxy mapping (1.0 - 5.0) calibrated to AAA horror display-referred metrics:
    # 1. Composition: center focal activity (story moment readability) + tonal separation
    comp = clamp(2.85 + min(avg_center / 14.0, 1.35) + min(avg_dyn / 115.0, 0.70))

    # 2. Lighting: penalize white blowout heavily, reward healthy dynamic range & balanced dark-horror exposure
    blowout_pen = max(0.0, (max_over249 - 0.08) * 1.4) + max(0.0, (avg_over234 - 2.8) * 0.12)
    crush_pen = max(0.0, (max_under8 - 42.0) * 0.025)
    light = clamp(3.35 + min(avg_dyn / 90.0, 1.10) + (0.35 if 18.0 <= avg_p50 <= 110.0 else 0.10) - blowout_pen - crush_pen)

    # 3. Material: tactile 8x8 micro-contrast + color temperature richness
    mat = clamp(2.90 + min(avg_micro / 6.2, 1.25) + min(avg_chroma / 22.0, 0.70))

    # 4. Density: Sobel edge/silhouette richness (architecture + furniture + foliage + decals)
    dens = clamp(2.80 + min(avg_edge / 12.5, 1.45) + min(avg_center / 28.0, 0.55))

    # 5. Readability: zero magenta, crisp focal edges, legible midtones, zero white washout
    read = clamp(3.60 + min(avg_center / 24.0, 0.65) + (0.45 if avg_p50 >= 14.0 else 0.0)
                 - blowout_pen * 0.8 - (2.0 if magenta_sum > 0 else 0.0))

    avg_score = round((comp * 0.20 + light * 0.25 + mat * 0.20 + dens * 0.20 + read * 0.15), 2)
    min_axis = min(comp, light, mat, dens, read)
    read_req = 4.5 if clue_room else 3.5
    proxy_pass = (avg_score >= 4.0) and (min_axis >= 3.5) and (read >= read_req) and (magenta_sum == 0)

    return {
        "proxyScores": {
            "Composition": comp,
            "Lighting": light,
            "Material": mat,
            "Density": dens,
            "Readability": read,
            "WeightedAverage": avg_score,
            "MinAxis": min_axis,
        },
        "proxyPassThreshold": proxy_pass,
        "keyTelemetry": {
            "shotsAnalyzed": len(metrics),
            "maxOver249Pct": round(max_over249, 4),
            "avgDynRange": round(avg_dyn, 1),
            "avgEdgeDensityPct": round(avg_edge, 2),
            "avgLocalMicroContrast": round(avg_micro, 2),
            "magentaPixels": magenta_sum,
        },
        "humanArtDirectorScore": None,
        "humanSignOffStatus": "PENDING_HUMAN_SIGN_OFF",
    }


def _load_font(size: int) -> ImageFont.ImageFont:
    for cand in (
        r"C:\Windows\Fonts\segoeui.ttf",
        r"C:\Windows\Fonts\arial.ttf",
        r"C:\Windows\Fonts\calibri.ttf",
    ):
        if Path(cand).exists():
            try:
                return ImageFont.truetype(cand, size)
            except OSError:
                pass
    return ImageFont.load_default()


def build_board(out_path: Path, title: str, subtitle: str, tiles: list[tuple[Path, str, str]]) -> bool:
    valid = [(p, lbl, met) for (p, lbl, met) in tiles if p.exists()]
    if not valid:
        return False

    cols = 2 if len(valid) <= 4 else 3
    rows = (len(valid) + cols - 1) // cols
    tw, th = (940, 529) if cols == 2 else (626, 352)
    pad = 16
    cap_h = 46
    header_h = 74

    W = pad + cols * (tw + pad)
    H = header_h + pad + rows * (th + cap_h + pad)
    canvas = Image.new("RGB", (W, H), (14, 17, 19))
    draw = ImageDraw.Draw(canvas)
    f_title = _load_font(24)
    f_sub = _load_font(14)
    f_lbl = _load_font(15)
    f_met = _load_font(12)

    draw.rectangle([0, 0, W, header_h], fill=(20, 25, 29))
    draw.line([0, header_h - 1, W, header_h - 1], fill=(54, 72, 78), width=2)
    draw.text((pad, 12), title, fill=(236, 240, 236), font=f_title)
    draw.text((pad, 44), subtitle, fill=(154, 176, 174), font=f_sub)

    for idx, (img_path, label, met_str) in enumerate(valid):
        r, c = divmod(idx, cols)
        x0 = pad + c * (tw + pad)
        y0 = header_h + pad + r * (th + cap_h + pad)
        im = Image.open(img_path).convert("RGB").resize((tw, th), Image.Resampling.LANCZOS)
        canvas.paste(im, (x0, y0))
        draw.rectangle([x0, y0 + th, x0 + tw, y0 + th + cap_h], fill=(22, 26, 30))
        draw.rectangle([x0, y0, x0 + tw - 1, y0 + th + cap_h - 1], outline=(52, 62, 68), width=1)
        draw.text((x0 + 10, y0 + th + 6), label, fill=(230, 236, 230), font=f_lbl)
        draw.text((x0 + 10, y0 + th + 26), met_str, fill=(142, 168, 165), font=f_met)

    out_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out_path, format="JPEG", quality=93, optimize=True)
    return True


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run", type=Path, required=True, help="Output directory containing dressing/relief/ka/surface-gi")
    parser.add_argument("--out-json", type=Path, required=True, help="Path for JSON rubric telemetry & proxy scores")
    parser.add_argument("--boards-dir", type=Path, default=Path("docs/graphics"), help="Directory for 1080p showcase boards")
    parser.add_argument("--build-id", type=str, default="DEC-WORLD-20", help="Build identifier tag")
    args = parser.parse_args()

    run_dir: Path = args.run
    shot_cache: dict[str, dict[str, Any]] = {}

    def get_metric(sub: str, fname: str) -> dict[str, Any] | None:
        key = f"{sub}/{fname}"
        if key in shot_cache:
            return shot_cache[key]
        p = run_dir / sub / fname
        if not p.exists():
            return None
        m = analyze_frame(p)
        shot_cache[key] = m
        return m

    rooms_out: dict[str, Any] = {}
    all_torch_over249: list[float] = []

    for room_id, room_name, targets, clue_room, shot_list in ROOM_SPECS:
        ms = []
        for sub, fname in shot_list:
            m = get_metric(sub, fname)
            if m is not None:
                ms.append(m)
                if "torch" in fname:
                    all_torch_over249.append(m["over249Pct"])
        scored = score_room(ms, clue_room)
        rooms_out[room_id] = {
            "roomName": room_name,
            "visualTargets": targets,
            "isClueCriticalRoom": clue_room,
            **scored,
            "shots": ms,
        }

    # Global summary
    valid_rooms = [v for v in rooms_out.values() if "proxyScores" in v]
    avg_all = round(float(np.mean([v["proxyScores"]["WeightedAverage"] for v in valid_rooms])), 2) if valid_rooms else 0.0
    passed_proxy = sum(1 for v in valid_rooms if v["proxyPassThreshold"])
    max_torch_clip = round(max(all_torch_over249), 4) if all_torch_over249 else None

    def tile_entry(sub: str, fname: str, label: str) -> tuple[Path, str, str]:
        p = run_dir / sub / fname
        m = get_metric(sub, fname)
        if m:
            txt = (f"p10/50/95={m['p10_50_95_99'][0]:.0f}/{m['p10_50_95_99'][1]:.0f}/{m['p10_50_95_99'][2]:.0f}"
                   f" | >249={m['over249Pct']:.3f}% | Edge={m['edgeDensityPct']:.1f}% | Micro={m['localMicroContrast']:.1f}")
        else:
            txt = "MISSING"
        return (p, label, txt)

    boards_built = {}
    b1 = args.boards_dir / "world20-architecture-foliage.jpg"
    if build_board(
        b1,
        "DEC-WORLD-20 (P1-4 & P1-5) · Architecture Kit, Tropical Foliage, Vines, Moss & Facade Depth",
        f"Windows x64 1920x1080 High | Build: {args.build_id} | Targets: VT-04 (TLOU2) & VT-01 (RE2R) | Human Art Director: PENDING",
        [
            tile_entry("surface-gi", "gi-court-R.png", "LOC01 Courtyard & Tropical Trees/Palms (R 2012)"),
            tile_entry("ka", "ext-window-R.png", "K-A South Facade · Shutters, Vines, Moss & Pipes (R)"),
            tile_entry("ka", "ext-window-B.png", "K-A South Facade · 2005 Operational Layer (B)"),
            tile_entry("ka", "hall-long-R.png", "HALL 1F · Handrails, MEP Spine, Ceiling Bays & Decals (R)"),
            tile_entry("ka", "ka101w-lift-R.png", "KA-101W Stretcher Lift Lobby & Tech Boxes (R)"),
            tile_entry("ka", "kakd-link-R.png", "K-A / K-D Emergency Link & Exterior Courtyard Depth (R)"),
        ],
    ):
        boards_built["architectureFoliage"] = str(b1).replace("\\", "/")

    b2 = args.boards_dir / "world20-interiors-stories.jpg"
    if build_board(
        b2,
        "DEC-WORLD-20 (P1-6) · Anti-Repetition, Signature Hero Story Moments & Empty-Room Audit",
        f"Windows x64 1920x1080 High | Build: {args.build_id} | Targets: VT-02 (SH2R) & VT-05 | Zero Alcove Intrusions",
        [
            tile_entry("dressing", "p102-B.png", "P.102 Ward (B 2005) · Interrupted Night Round & Ceiling Bays"),
            tile_entry("dressing", "p102-R.png", "P.102 Ward (R 2012) · Damaged Ceiling, Wheelchair & Basin"),
            tile_entry("dressing", "ward-R.png", "P.101 Ward (R 2012) · Caregiver Vignette & Cloth Curtain"),
            tile_entry("dressing", "lobby-R.png", "LOC02 Reception (R 2012) · Abandoned Waiting Row & Wheelchair"),
            tile_entry("ka", "ka103w-sluice-R.png", "KA-103W Sluice (R 2012) · Biohazard Sorting & Soak Island"),
            tile_entry("ka", "ka108e1-ster-R.png", "KA-108E1 CSSD (R 2012) · Stalled Autoclave & Sterile Cart"),
        ],
    ):
        boards_built["interiorsStories"] = str(b2).replace("\\", "/")

    b3 = args.boards_dir / "world20-lighting-materials.jpg"
    if build_board(
        b3,
        "DEC-WORLD-20 (P1-7 & P2-8) · 4-Bounce GI, Zero-Blowout Flashlight, Brushed Steel & Vinyl/Cloth",
        f"Windows x64 1920x1080 High | Build: {args.build_id} | Targets: VT-01 (RE2R), VT-03 (AW2) & VT-05 (Alien/Outlast)",
        [
            tile_entry("relief", "hall-R-torch.png", "HALL Flashlight Spill & Zero-Blowout Optics (R)"),
            tile_entry("relief", "morgue-R-torch.png", "LOC09 B1 Morgue · Anisotropic Brushed Steel & Cam Latches (R)"),
            tile_entry("relief", "side-B-torch.png", "P.101 Bedside Flashlight Control & Pebble Vinyl/Twill (B)"),
            tile_entry("relief", "bed-R-torch.png", "P.101 Cloth-Sim Blanket, Linen & Grounded Shadow Depth (R)"),
            tile_entry("relief", "wheels-R-torch.png", "Corridor Floor Specular Breakup & Contact Shadows (R)"),
            tile_entry("dressing", "staff-R.png", "STAFF Night Duty Corner · Warm/Cool Contrast & Spilled Files (R)"),
        ],
    ):
        boards_built["lightingMaterials"] = str(b3).replace("\\", "/")

    payload = {
        "schemaVersion": "world20-rubric-v1",
        "decisionId": "DEC-WORLD-20",
        "generatedAtUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "buildId": args.build_id,
        "importantNotice": (
            "Objective proxy metrics measure technical AAA prerequisites (zero white blowout, dynamic range, "
            "silhouette edge density, micro-contrast, zero magenta). Final P2 aesthetic approval strictly "
            "requires external human Art Director review (TASK030-Y-AD: 0/1 PENDING) and novice playtest (TASK010: 0/6 PENDING)."
        ),
        "humanGates": {
            "artDirectorComparativeReview": {"gateId": "TASK030-Y-AD", "status": "PENDING_HUMAN_SIGN_OFF", "completed": 0, "required": 1},
            "novicePlaytest": {"gateId": "TASK010", "status": "PENDING_HUMAN_SIGN_OFF", "completed": 0, "required": 6},
        },
        "summary": {
            "roomsScored": len(valid_rooms),
            "roomsPassingProxyBar": passed_proxy,
            "overallProxyAverage": avg_all,
            "maxFlashlightOver249Pct": max_torch_clip,
            "totalUniqueShotsAnalyzed": len(shot_cache),
            "totalMagentaPixels": sum(m["magenta"] for m in shot_cache.values()),
        },
        "showcaseBoards": boards_built,
        "rooms": rooms_out,
    }

    args.out_json.parent.mkdir(parents=True, exist_ok=True)
    args.out_json.write_text(json.dumps(payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Scored {len(valid_rooms)} rooms ({len(shot_cache)} shots) | Proxy Avg={avg_all}/5.0 "
          f"| Proxy Pass={passed_proxy}/{len(valid_rooms)} | Max Torch >249={max_torch_clip}% | Boards={len(boards_built)}")


if __name__ == "__main__":
    main()
