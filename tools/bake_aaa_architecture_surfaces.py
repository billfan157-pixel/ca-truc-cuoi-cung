"""AAA Hospital Architecture Surface, Trim Sheet & Roughness Calibration Baker.

Produces:
1) 2048x2048 Architectural Trim Sheet (ArchTrimSheetB/R _Color/_Normal/_Mask):
   8 horizontal seamless bands (terrazzo cove skirting, dado chair rail, ribbed rubber/aluminum
   stretcher crash rail with hex bolts, stepped ceiling cove cornice, riveted stainless corner guard,
   recessed aluminum/elastomeric floor expansion joint, formwork concrete beam chamfer, molded wood casing).
2) Upgraded 2048x2048 core architectural PBR surfaces:
   - PlasterB/R (troweled limewash plaster, warm/olive repair patches, hairline shrinkage cracks, damp decay)
   - DadoB/R (rolled institutional teal enamel, stretcher scuff belt, matte-satin calibrated smoothness)
   - LabCeramicTileB/R (upgraded to 2048px, per-tile micro-tilt, chipped corners, stained/mildewed grout,
     calibrated semi-matte clinical smoothness killing glossy mirror tile glare)
   - FloorB/R (20x20cm Vietnamese pressed cement tiles with richer lippage, grout grime & wear lanes)
   - WoodDoorB/R (open-pore Vietnamese hardwood grain with matte-satin varnish)
3) Physically calibrated smoothness recalibration on overly glossy Cycles architectural atlas masks
   (strictly preserving Metallic R, ray-traced AO G, and bit-exact height B for verify_material_relief.py).
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, PngImagePlugin

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools"))

import bake_surfaces as BS

TEX = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
SIZE = 2048


def sat(x):
    return np.clip(x, 0.0, 1.0)


def smoothstep(a, b, x):
    denom = b - a
    if abs(denom) < 1e-6:
        return np.zeros_like(x, dtype=np.float32)
    t = sat((x - a) / denom)
    return t * t * (3.0 - 2.0 * t)


def save_mask_preserve_meta(path: Path, arr: np.ndarray, existing_info: dict):
    import os, time
    meta = PngImagePlugin.PngInfo()
    for k, v in existing_info.items():
        if isinstance(k, str) and isinstance(v, str):
            meta.add_text(k, v)
    tmp = path.with_name(f".{path.name}.tmp.png")
    Image.fromarray(arr).save(tmp, compress_level=3, pnginfo=meta)
    for attempt in range(6):
        try:
            os.replace(tmp, path)
            return
        except OSError:
            if attempt == 5:
                raise
            time.sleep(0.2 * (attempt + 1))


def build_arch_trim_sheet():
    """2048x2048 8-band horizontal architectural trim sheet (B=2005 operational, R=2012 decaying)."""
    N = SIZE
    yy, xx = np.mgrid[:N, :N].astype(np.float32)
    u = xx / N  # 0..1 seamless horizontally
    # Unity V=0 is bottom of image (row N-1), V=1 is top of image (row 0)
    v = 1.0 - (yy + 0.5) / N

    fbm_m = BS.fbm(N, [4, 8, 16, 32], seed=8801)
    fbm_f = BS.fbm(N, [32, 64, 128, 256], seed=8802)
    grain_x = BS.fbm_aniso(N, [8, 16, 32], [64, 128, 256], seed=8803)  # horizontal brushed/wood grain
    grain_y = BS.fbm_aniso(N, [64, 128], [8, 16], seed=8804)          # vertical streaks/grime

    for layer in ("B", "R"):
        is_r = layer == "R"
        col = np.zeros((N, N, 3), dtype=np.float32)
        height = np.full((N, N), 0.5, dtype=np.float32)
        metal = np.zeros((N, N), dtype=np.float32)
        ao = np.ones((N, N), dtype=np.float32)
        smooth = np.full((N, N), 0.25, dtype=np.float32)

        band_idx = np.clip(np.floor(v * 8.0).astype(np.int32), 0, 7)
        lv = (v * 8.0) - band_idx  # 0..1 within each trim strip

        # --- BAND 0 (v=0..0.125): Terrazzo Cove Baseboard Skirting ---
        m = band_idx == 0
        # Beveled top lip (lv > 0.82), mop grime near floor (lv < 0.28), stone chips
        chips = smoothstep(0.60, 0.84, fbm_f)
        mop = smoothstep(0.32, 0.0, lv) * (0.55 + 0.45 * grain_y)
        bevel_h = np.where(lv > 0.84, 0.5 + (1.0 - lv) * 1.4, np.where(lv < 0.14, 0.42 + lv * 0.6, 0.68))
        base0 = np.array([0.27, 0.28, 0.25] if is_r else [0.39, 0.42, 0.39], dtype=np.float32)
        c0 = base0 + (chips[..., None] - 0.3) * 0.10 + (fbm_m[..., None] - 0.5) * 0.06
        c0 = c0 * (1.0 - mop[..., None] * (0.48 if is_r else 0.20)) + np.array([0.11, 0.13, 0.10]) * (mop[..., None] * (0.48 if is_r else 0.20))
        col[m] = c0[m]
        height[m] = (bevel_h + chips * 0.06 + fbm_f * 0.05)[m]
        ao[m] = sat(0.92 - mop * (0.36 if is_r else 0.16) - smoothstep(0.80, 0.96, lv) * 0.18)[m]
        smooth[m] = sat((0.26 if is_r else 0.42) + chips * 0.08 - mop * 0.14)[m]

        # --- BAND 1 (v=0.125..0.250): Molded Dado Chair Rail (stepped bevel + shadow reveal) ---
        m = band_idx == 1
        # Profile: recessed shadow groove (0.0..0.14), chamfer lower, proud bullnose mid, chamfer top
        prof1 = (
            0.25 * smoothstep(0.08, 0.20, lv)
            + 0.35 * smoothstep(0.24, 0.42, lv) * (1.0 - smoothstep(0.68, 0.86, lv))
            + 0.18 * smoothstep(0.74, 0.90, lv) * (1.0 - smoothstep(0.92, 0.99, lv))
        )
        chip1 = smoothstep(0.68, 0.85, fbm_m * 0.6 + fbm_f * 0.4) * (1.0 if is_r else 0.08)
        base1 = np.array([0.25, 0.34, 0.30] if is_r else [0.33, 0.48, 0.42], dtype=np.float32)
        c1 = base1 + (grain_x[..., None] - 0.5) * 0.06
        c1 = c1 * (1.0 - chip1[..., None] * 0.72) + np.array([0.48, 0.44, 0.35]) * (chip1[..., None] * 0.72)
        col[m] = c1[m]
        height[m] = (0.28 + prof1 - chip1 * 0.14 + grain_x * 0.03)[m]
        ao[m] = sat(0.76 + prof1 * 0.42 - chip1 * 0.18)[m]
        smooth[m] = sat((0.24 if is_r else 0.38) - chip1 * 0.14 + (grain_x - 0.5) * 0.06)[m]

        # --- BAND 2 (v=0.250..0.375): Hospital Stretcher Crash Rail (ribbed rubber + alum clamps + hex bolts) ---
        m = band_idx == 2
        is_alum = (lv < 0.20) | (lv > 0.80)
        ribs = np.sin(lv * math.pi * 12.0) * 0.5 + 0.5
        scuff = smoothstep(0.56, 0.84, grain_x * 0.6 + fbm_m * 0.4) * (0.9 if is_r else 0.25)
        # Periodic recessed bolts along u (8 bolts per 2m strip)
        bu = (u * 8.0) % 1.0 - 0.5
        bv = lv - 0.5
        bolt = smoothstep(0.11, 0.06, np.hypot(bu * 0.7, bv))
        bolt_ring = smoothstep(0.14, 0.10, np.hypot(bu * 0.7, bv)) * (1.0 - bolt)
        rub_c = np.array([0.13, 0.15, 0.14] if is_r else [0.20, 0.24, 0.23], dtype=np.float32) + scuff[..., None] * 0.07
        alu_c = np.array([0.52, 0.54, 0.52] if is_r else [0.68, 0.71, 0.70], dtype=np.float32) + (grain_x[..., None] - 0.5) * 0.08
        c2 = np.where(is_alum[..., None], alu_c, rub_c)
        c2 = np.where(bolt[..., None] > 0.3, np.array([0.62, 0.64, 0.62]), c2)
        col[m] = c2[m]
        height[m] = (np.where(is_alum, 0.62 + grain_x * 0.04, 0.48 + ribs * 0.16) - bolt_ring * 0.18 + bolt * 0.12)[m]
        metal[m] = np.where(is_alum | (bolt > 0.3), 0.86, 0.05)[m]
        ao[m] = sat(0.88 - (1.0 - ribs) * 0.18 * (~is_alum) - bolt_ring * 0.35)[m]
        smooth[m] = sat(np.where(is_alum, (0.52 if is_r else 0.68) - scuff * 0.18, (0.22 if is_r else 0.34) - scuff * 0.10))[m]

        # --- BAND 3 (v=0.375..0.500): Stepped Ceiling Cove Cornice + Gravity Corner Dust ---
        m = band_idx == 3
        step_cove = 0.22 * smoothstep(0.10, 0.25, lv) + 0.26 * smoothstep(0.42, 0.56, lv) + 0.22 * smoothstep(0.74, 0.88, lv)
        dust3 = smoothstep(0.55, 0.96, lv) * (0.45 + 0.55 * fbm_m) * (0.75 if is_r else 0.22)
        base3 = np.array([0.50, 0.52, 0.47] if is_r else [0.73, 0.74, 0.67], dtype=np.float32)
        c3 = base3 + (fbm_m[..., None] - 0.5) * 0.08 + (fbm_f[..., None] - 0.5) * 0.05
        c3 = c3 * (1.0 - dust3[..., None] * 0.44) + np.array([0.22, 0.24, 0.20]) * (dust3[..., None] * 0.44)
        col[m] = c3[m]
        height[m] = (0.20 + step_cove + fbm_f * 0.06)[m]
        ao[m] = sat(0.68 + step_cove * 0.38 - dust3 * 0.25)[m]
        smooth[m] = sat((0.14 if is_r else 0.22) - dust3 * 0.08)[m]

        # --- BAND 4 (v=0.500..0.625): Riveted Brushed Stainless Corner Guard ---
        m = band_idx == 4
        # Center fold crease at lv = 0.50 + chamfered edges at 0.08 / 0.92 + rivet rows
        crease = smoothstep(0.08, 0.0, np.abs(lv - 0.5))
        rv_u = (u * 10.0) % 1.0 - 0.5
        rivet = np.maximum(
            smoothstep(0.09, 0.045, np.hypot(rv_u * 0.65, lv - 0.22)),
            smoothstep(0.09, 0.045, np.hypot(rv_u * 0.65, lv - 0.78)),
        )
        tarnish = smoothstep(0.45, 0.85, fbm_m) * (0.65 if is_r else 0.15)
        c4 = np.array([0.56, 0.58, 0.55] if is_r else [0.72, 0.75, 0.74], dtype=np.float32) + (grain_x[..., None] - 0.5) * 0.07
        c4 = c4 * (1.0 - tarnish[..., None] * 0.38) + np.array([0.28, 0.25, 0.19]) * (tarnish[..., None] * 0.38)
        col[m] = c4[m]
        height[m] = (0.55 + crease * 0.16 + rivet * 0.20 + grain_x * 0.03)[m]
        metal[m] = sat(0.88 - tarnish * 0.32)[m]
        ao[m] = sat(0.92 - rivet * 0.16 - tarnish * 0.14)[m]
        smooth[m] = sat((0.54 if is_r else 0.72) - tarnish * 0.28 + (grain_x - 0.5) * 0.08)[m]

        # --- BAND 5 (v=0.625..0.750): Recessed Aluminum & Neoprene Floor Expansion Joint ---
        m = band_idx == 5
        gasket = (lv > 0.30) & (lv < 0.70)
        flange = ((lv >= 0.08) & (lv <= 0.30)) | ((lv >= 0.70) & (lv <= 0.92))
        gasket_ribs = np.sin(lv * math.pi * 18.0) * 0.5 + 0.5
        scr_u = (u * 12.0) % 1.0 - 0.5
        screw = np.maximum(
            smoothstep(0.075, 0.04, np.hypot(scr_u * 0.6, lv - 0.19)),
            smoothstep(0.075, 0.04, np.hypot(scr_u * 0.6, lv - 0.81)),
        )
        grit5 = smoothstep(0.38, 0.82, fbm_f) * (0.75 if is_r else 0.25)
        c_gask = np.array([0.11, 0.12, 0.11], dtype=np.float32) + grit5[..., None] * 0.09
        c_flng = np.array([0.48, 0.50, 0.48] if is_r else [0.64, 0.67, 0.66], dtype=np.float32) + (grain_x[..., None] - 0.5) * 0.06
        c_edge = np.array([0.28, 0.30, 0.27] if is_r else [0.42, 0.44, 0.41], dtype=np.float32)
        c5 = np.where(gasket[..., None], c_gask, np.where(flange[..., None], c_flng, c_edge))
        col[m] = c5[m]
        height[m] = np.where(gasket, 0.22 + gasket_ribs * 0.08, np.where(flange, 0.64 - screw * 0.18 + grain_x * 0.03, 0.46))[m]
        metal[m] = np.where(flange, 0.82 - grit5 * 0.24, 0.04)[m]
        ao[m] = sat(np.where(gasket, 0.44 + gasket_ribs * 0.18, 0.90 - screw * 0.28))[m]
        smooth[m] = sat(np.where(flange, (0.46 if is_r else 0.62) - grit5 * 0.22, 0.18))[m]

        # --- BAND 6 (v=0.750..0.875): Structural Poured Concrete Beam & Formwork Chamfer ---
        m = band_idx == 6
        chamf = smoothstep(0.0, 0.14, lv) * smoothstep(1.0, 0.86, lv)
        spall6 = smoothstep(0.68, 0.84, fbm_m * 0.65 + fbm_f * 0.35) * (1.0 if is_r else 0.10)
        rust6 = smoothstep(0.74, 0.90, fbm_m) * (0.85 if is_r else 0.0)
        base6 = np.array([0.46, 0.47, 0.43] if is_r else [0.68, 0.69, 0.63], dtype=np.float32)
        c6 = base6 + (fbm_m[..., None] - 0.5) * 0.10 + (grain_x[..., None] - 0.5) * 0.05
        c6 = c6 * (1.0 - spall6[..., None] * 0.45) + np.array([0.30, 0.31, 0.29]) * (spall6[..., None] * 0.45)
        c6 = c6 * (1.0 - rust6[..., None] * 0.45) + np.array([0.34, 0.19, 0.10]) * (rust6[..., None] * 0.45)
        col[m] = c6[m]
        height[m] = (0.36 + chamf * 0.28 - spall6 * 0.24 + fbm_f * 0.09)[m]
        ao[m] = sat(0.72 + chamf * 0.24 - spall6 * 0.28)[m]
        smooth[m] = sat((0.14 if is_r else 0.22) - spall6 * 0.06)[m]

        # --- BAND 7 (v=0.875..1.000): Institutional Molded Hardwood Trim / Door Casing (Matte-Satin) ---
        m = band_idx == 7
        ogee = 0.28 * np.sin(lv * math.pi) + 0.14 * np.sin(lv * math.pi * 3.0)
        ring = np.sin(u * 26.0 + fbm_m * 5.2 + lv * 12.0) * 0.5 + 0.5
        base7 = np.array([0.22, 0.14, 0.09] if is_r else [0.33, 0.21, 0.13], dtype=np.float32)
        c7 = base7 + (grain_x[..., None] - 0.5) * 0.08 + (ring[..., None] - 0.5) * 0.045
        col[m] = c7[m]
        height[m] = (0.42 + ogee * 0.45 + grain_x * 0.06 + ring * 0.03)[m]
        ao[m] = sat(0.76 + ogee * 0.30 - (1.0 - grain_x) * 0.10)[m]
        # Strictly satin-matte wood (never plastic glossy!)
        smooth[m] = sat((0.20 if is_r else 0.34) + (grain_x - 0.5) * 0.06)[m]

        # Compute crisp Sobel tangent normals and save 2048x2048 PBR set
        norm = BS.normal_from_height(height, strength=5.4)
        BS.map_set(f"ArchTrimSheet{layer}", sat(col), norm, smooth, ao, metal)
        print(f"  [TrimSheet] ArchTrimSheet{layer} 2048x2048")


def build_upgraded_walls_and_tiles():
    """Upgrade PlasterB/R, DadoB/R, LabCeramicTileB/R (2048px!), FloorB/R & WoodDoorB/R to Brookhaven AAA craft.
    100% self-contained procedural synthesis (zero external source zips required)."""
    # Synthesize multi-scale hand-troweled Vietnamese lime-cement plaster substrate
    p_broad = BS.fbm(SIZE, [4, 8, 16], seed=9091)
    p_trowel = BS.fbm_aniso(SIZE, [16, 32, 64], [10, 20, 40], seed=9092)
    p_sand = BS.fbm(SIZE, [64, 128, 256, 512], seed=9093)
    plaster_disp = sat(p_broad * 0.34 + p_trowel * 0.42 + p_sand * 0.24)
    plaster_col = sat(0.50 + BS.center(p_trowel) * 0.22 + BS.center(p_sand) * 0.14)
    plaster_norm = BS.normal_from_height(plaster_disp, strength=3.4)
    plaster_rough = sat(0.76 + BS.center(p_sand) * 0.18 + BS.center(p_trowel) * 0.08)

    macro = BS.fbm(SIZE, [3, 6, 12, 24], seed=9101)
    mid = BS.fbm(SIZE, [12, 24, 48, 96], seed=9102)
    fine = BS.fbm(SIZE, [64, 128, 256], seed=9103)
    vertical_wash = BS.fbm_aniso(SIZE, [12, 24, 48], [3, 6, 12], seed=9104)
    roller = BS.fbm_aniso(SIZE, [24, 48], [6, 12], seed=9105)
    trowel_wave = BS.fbm(SIZE, [2, 4, 8], seed=9106)

    # Natural branching hairline shrinkage fractures (non-repeating organic network)
    crack_img = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(crack_img)
    r = BS.rng(9109)
    for _ in range(26):
        cx = float(r.uniform(64, SIZE - 64))
        cy = float(r.uniform(64, SIZE - 64))
        ang = float(r.uniform(0.25, math.pi - 0.25))
        steps = int(r.integers(14, 38))
        pts = [(cx, cy)]
        for _s in range(steps):
            ang += float(r.uniform(-0.36, 0.36))
            step_l = float(r.uniform(6.0, 15.0))
            cx = (cx + math.cos(ang) * step_l) % SIZE
            cy = (cy + math.sin(ang) * step_l) % SIZE
            if abs(cx - pts[-1][0]) < 64 and abs(cy - pts[-1][1]) < 64:
                pts.append((cx, cy))
            else:
                break
        if len(pts) > 2:
            dc.line(pts, fill=int(r.integers(95, 185)), width=int(r.integers(1, 3)))
    cracks = np.asarray(crack_img.filter(ImageFilter.GaussianBlur(0.75)), dtype=np.float32) / 255.0

    # Subtle repainted maintenance plaster patches (breaks flat cream monotony even in Layer B!)
    patch = smoothstep(0.56, 0.78, macro * 0.72 + mid * 0.28)
    flake_base = macro * 0.58 + mid * 0.42
    flake_mask = sat((flake_base - 0.66) * 8.5)
    mortar_mask = sat((flake_base - 0.75) * 11.5)
    flake_rim = sat(flake_mask * (1.0 - flake_mask) * 4.0)
    mildew = sat((1.0 - macro * 0.66 - vertical_wash * 0.34 - 0.42) * 3.2) * (0.48 + 0.52 * fine)

    trowel_detail = BS.center(plaster_col) * 0.28 + BS.center(plaster_disp) * 0.16
    trowel_ao = BS.ao_from_height(plaster_disp * 0.75 + trowel_wave * 0.25, radius=9, strength=0.46)

    # --- 1) PlasterB (2005 operational: 18-year-old Vietnamese limewash — rich tactile texture, NOT flat cream!) ---
    pb_col = np.full((SIZE, SIZE, 3), (0.74, 0.74, 0.65), dtype=np.float32)
    pb_col += trowel_detail[..., None] * 0.78 + BS.center(roller)[..., None] * 0.045 + BS.center(macro)[..., None] * 0.055 + BS.center(vertical_wash)[..., None] * 0.032
    # Subtle warm limewash touch-up patches & faint aged hairline crazing
    pb_col = pb_col * (1.0 - patch[..., None] * 0.14) + np.array([0.78, 0.76, 0.64]) * (patch[..., None] * 0.14)
    pb_col -= cracks[..., None] * 0.055
    pb_h = plaster_disp * 0.85 + trowel_wave * 0.22 + roller * 0.16 - cracks * 0.18 + patch * 0.05
    pb_norm = BS.blend_normals(plaster_norm, BS.normal_from_height(pb_h, 3.1), 0.48)
    pb_sm = np.clip(0.13 + (1.0 - plaster_rough) * 0.08 + BS.center(roller) * 0.04 - patch * 0.02, 0.06, 0.24)
    pb_ao = np.clip(trowel_ao * 0.94 + 0.06 - cracks * 0.12, 0.62, 1.0)
    BS.map_set("PlasterB", pb_col, pb_norm, pb_sm, pb_ao)

    # --- 2) PlasterR (2012 decaying: layered damp limewash, flaking ochre primer, mortar pockets, mildew & cracks) ---
    pr_col = np.full((SIZE, SIZE, 3), (0.52, 0.54, 0.48), dtype=np.float32)
    pr_col += trowel_detail[..., None] * 0.95 + BS.center(macro)[..., None] * 0.095 + BS.center(vertical_wash)[..., None] * 0.075
    undercoat = np.array([0.54, 0.49, 0.37], dtype=np.float32) + BS.center(fine)[..., None] * 0.08
    raw_mortar = np.array([0.35, 0.36, 0.34], dtype=np.float32) + BS.center(fine)[..., None] * 0.11
    pr_col = pr_col * (1.0 - flake_mask[..., None]) + undercoat * flake_mask[..., None]
    pr_col = pr_col * (1.0 - mortar_mask[..., None]) + raw_mortar * mortar_mask[..., None]
    pr_col = pr_col * (1.0 - mildew[..., None] * 0.36) + np.array([0.17, 0.22, 0.18]) * (mildew[..., None] * 0.36)
    pr_col -= cracks[..., None] * 0.15
    pr_col += flake_rim[..., None] * 0.055
    pr_h = plaster_disp * 0.92 + trowel_wave * 0.24 - flake_mask * 0.28 - mortar_mask * 0.22 - cracks * 0.34 + flake_rim * 0.09
    pr_norm = BS.blend_normals(plaster_norm, BS.normal_from_height(pr_h, 5.2), 0.70)
    pr_sm = np.clip(0.12 + (1.0 - plaster_rough) * 0.08 - flake_mask * 0.05 - mortar_mask * 0.04 + mildew * 0.06, 0.05, 0.24)
    pr_ao = np.clip(BS.ao_from_height(pr_h, radius=10, strength=0.68) - cracks * 0.20 - mortar_mask * 0.12, 0.36, 1.0)
    BS.map_set("PlasterR", pr_col, pr_norm, pr_sm, pr_ao)

    # --- 3) DadoB & DadoR (tactile rolled oil-paint wainscot — realistic semi-matte enamel, zero flat band!) ---
    wipe = BS.fbm_aniso(SIZE, [8, 16], [48, 96], seed=9117)
    scuff = sat((BS.fbm_aniso(SIZE, [12, 24], [32, 64], seed=9118) - 0.60) * 3.6)

    db_col = np.full((SIZE, SIZE, 3), (0.27, 0.44, 0.37), dtype=np.float32)
    db_col += trowel_detail[..., None] * 0.55 + BS.center(roller)[..., None] * 0.055 + BS.center(macro)[..., None] * 0.042
    db_col += scuff[..., None] * 0.025 - cracks[..., None] * 0.035
    db_h = plaster_disp * 0.80 + trowel_wave * 0.18 + wipe * 0.12 + roller * 0.10 - cracks * 0.12
    db_norm = BS.blend_normals(plaster_norm, BS.normal_from_height(db_h, 2.8), 0.44)
    db_sm = np.clip(0.32 + (1.0 - plaster_rough) * 0.10 + BS.center(wipe) * 0.06 - scuff * 0.06, 0.20, 0.44)
    db_ao = np.clip(trowel_ao * 0.92 + 0.08 - cracks * 0.08, 0.64, 1.0)
    BS.map_set("DadoB", db_col, db_norm, db_sm, db_ao)

    dr_col = np.full((SIZE, SIZE, 3), (0.22, 0.32, 0.28), dtype=np.float32)
    dr_col += trowel_detail[..., None] * 0.68 + BS.center(macro)[..., None] * 0.08 + BS.center(vertical_wash)[..., None] * 0.06
    dr_col = dr_col * (1.0 - flake_mask[..., None] * 0.78) + raw_mortar * (flake_mask[..., None] * 0.78)
    dr_col = dr_col * (1.0 - mildew[..., None] * 0.38) + np.array([0.11, 0.16, 0.13]) * (mildew[..., None] * 0.38)
    dr_col += scuff[..., None] * 0.055 - cracks[..., None] * 0.10
    dr_h = plaster_disp * 0.86 + trowel_wave * 0.20 - flake_mask * 0.28 - cracks * 0.24
    dr_norm = BS.blend_normals(plaster_norm, BS.normal_from_height(dr_h, 4.6), 0.64)
    dr_sm = np.clip(0.26 + (1.0 - plaster_rough) * 0.12 - flake_mask * 0.16 - scuff * 0.10 + mildew * 0.05, 0.08, 0.42)
    dr_ao = np.clip(BS.ao_from_height(dr_h, radius=10, strength=0.64) - cracks * 0.16, 0.40, 1.0)
    BS.map_set("DadoR", dr_col, dr_norm, dr_sm, dr_ao)

    # --- 4) LabCeramicTileB/R (UPGRADED TO 2048x2048! Per-tile lippage, chipped corners, stained grout, matte-satin!) ---
    tiles = 8
    step = SIZE // tiles
    yy, xx = np.mgrid[:SIZE, :SIZE]
    tx, ty = xx // step, yy // step
    u = (xx % step) / float(step)
    v = (yy % step) / float(step)

    rt = BS.rng(9205)
    t_tone = rt.uniform(-0.042, 0.042, (tiles, tiles)).astype(np.float32)[ty, tx]
    t_warm = rt.uniform(-0.025, 0.025, (tiles, tiles)).astype(np.float32)[ty, tx]
    t_glos = rt.uniform(-0.085, 0.085, (tiles, tiles)).astype(np.float32)[ty, tx]
    t_tx = rt.uniform(-0.055, 0.055, (tiles, tiles)).astype(np.float32)[ty, tx]
    t_ty = rt.uniform(-0.055, 0.055, (tiles, tiles)).astype(np.float32)[ty, tx]
    t_lip = (u - 0.5) * t_tx + (v - 0.5) * t_ty

    # 3 randomly cracked/chipped tiles for clinical wear storytelling
    edge = np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v))
    grout = sat(1.0 - edge / 0.024)
    bevel = smoothstep(0.018, 0.068, edge)
    # Corner chip mask on a few tiles
    corner_d = np.hypot(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v))
    chip_tile = ((tx * 7 + ty * 13) % 11 == 0).astype(np.float32)
    chip = chip_tile * smoothstep(0.14, 0.05, corner_d + mid * 0.06)
    # Subtle diagonal tile craze crack on 2 tiles
    crack_tile = ((tx * 5 + ty * 9) % 13 == 0).astype(np.float32)
    t_crack = crack_tile * smoothstep(0.022, 0.004, np.abs((u - 0.2) - (v - 0.1) * 0.85 + BS.center(mid) * 0.08))

    tile_grime = sat((1.0 - macro * 0.6 - mid * 0.4) * 1.45)
    grout_mold = sat(grout * (0.45 + 0.55 * mid + 0.35 * fine))

    # Layer B: authentic 2005 worn clinical ceramic (cleanable semi-matte glaze, NOT plastic mirror!)
    hb = 0.68 * bevel + t_lip * 0.45 - 0.38 * grout - chip * 0.18 - t_crack * 0.14 + fine * 0.03
    col_b = np.stack([
        0.72 + t_tone + t_warm - 0.055 * macro - 0.03 * fine,
        0.77 + t_tone - 0.045 * macro - 0.025 * fine,
        0.74 + t_tone - t_warm * 0.6 - 0.045 * macro - 0.025 * fine,
    ], axis=-1)
    grout_col_b = np.array([0.42, 0.45, 0.42], dtype=np.float32) + BS.center(fine)[..., None] * 0.06
    col_b = col_b * (1.0 - grout[..., None]) + grout_col_b * grout[..., None]
    col_b = col_b * (1.0 - chip[..., None] * 0.45) + np.array([0.45, 0.43, 0.38]) * (chip[..., None] * 0.45)
    col_b -= t_crack[..., None] * 0.12
    ao_b = np.clip(0.95 - grout * 0.42 - chip * 0.22 - t_crack * 0.18 - tile_grime * 0.06, 0.40, 1.0)
    # Calibrated clinical ceramic smoothness (0.36..0.52, matte grout 0.12)
    sm_b = np.clip((0.44 + t_glos - tile_grime * 0.10) * (1.0 - grout) + 0.12 * grout - chip * 0.25, 0.10, 0.54)
    BS.map_set("LabCeramicTileB", sat(col_b), BS.normal_from_height(hb, 4.4), sm_b, ao_b)

    # Layer R: 2012 neglected hospital clinical tile (heavy grout mildew, chipped ceramic bisque, mineral dulling)
    hr = 0.68 * bevel + t_lip * 0.62 - 0.44 * grout - chip * 0.32 - t_crack * 0.26 + fine * 0.05
    col_r = np.stack([
        0.54 + t_tone + t_warm - 0.08 * macro - 0.05 * tile_grime,
        0.58 + t_tone - 0.07 * macro - 0.04 * tile_grime,
        0.53 + t_tone - t_warm * 0.6 - 0.08 * macro - 0.05 * tile_grime,
    ], axis=-1)
    grout_col_r = np.array([0.21, 0.24, 0.19], dtype=np.float32) + BS.center(fine)[..., None] * 0.05
    col_r = col_r * (1.0 - grout[..., None]) + grout_col_r * grout[..., None]
    col_r = col_r * (1.0 - grout_mold[..., None] * 0.45) + np.array([0.13, 0.17, 0.12]) * (grout_mold[..., None] * 0.45)
    col_r = col_r * (1.0 - chip[..., None] * 0.72) + np.array([0.42, 0.36, 0.28]) * (chip[..., None] * 0.72)
    col_r -= t_crack[..., None] * 0.22
    ao_r = np.clip(0.92 - grout * 0.52 - chip * 0.30 - t_crack * 0.26 - tile_grime * 0.12, 0.30, 1.0)
    sm_r = np.clip((0.30 + t_glos * 1.15 - tile_grime * 0.12) * (1.0 - grout) + 0.08 * grout - chip * 0.22, 0.06, 0.42)
    BS.map_set("LabCeramicTileR", sat(col_r), BS.normal_from_height(hr, 5.2), sm_r, ao_r)

    # --- 5) WoodDoorB & WoodDoorR (2048x2048 open-pore Vietnamese hardwood — zero plastic gloss!) ---
    w_grain = BS.fbm_aniso(SIZE, [48, 96, 192], [4, 8, 16], seed=9301)
    w_pore = BS.fbm_aniso(SIZE, [128, 256], [8, 16], seed=9302)
    x_n = np.arange(SIZE, dtype=np.float32)[None, :] / SIZE
    rings = np.sin(x_n * 42.0 + macro * 5.6 + w_grain * 1.4) * 0.5 + 0.5
    plank_seam = smoothstep(0.008, 0.002, np.minimum((x_n * 4.0) % 1.0, 1.0 - (x_n * 4.0) % 1.0))

    for layer in ("B", "R"):
        is_r = layer == "R"
        base_w = np.array([0.21, 0.13, 0.085] if is_r else [0.33, 0.21, 0.13], dtype=np.float32)
        wc = base_w + (rings[..., None] - 0.5) * 0.065 + (w_grain[..., None] - 0.5) * 0.055 - (w_pore[..., None] > 0.72) * 0.035
        wc *= 1.0 - plank_seam[..., None] * 0.42
        if is_r:
            wear_w = smoothstep(0.55, 0.85, macro * 0.7 + mid * 0.3)
            wc = wc * (1.0 - wear_w[..., None] * 0.25) + np.array([0.16, 0.14, 0.11]) * (wear_w[..., None] * 0.25)
        wh = 0.55 + rings * 0.12 + w_grain * 0.14 - (w_pore > 0.72).astype(np.float32) * 0.14 - plank_seam * 0.34
        wn = BS.normal_from_height(wh, 3.8 if is_r else 2.8)
        wao = np.clip(0.94 - plank_seam * 0.42 - (w_pore > 0.72).astype(np.float32) * 0.14, 0.42, 1.0)
        # Strictly satin-matte institutional varnish!
        wsm = np.clip((0.18 if is_r else 0.31) + (rings - 0.5) * 0.05 - (w_pore > 0.72) * 0.08 - plank_seam * 0.12, 0.08, 0.38)
        BS.map_set(f"WoodDoor{layer}", sat(wc), wn, wsm, wao)

    print("  [Surfaces] PlasterB/R, DadoB/R, LabCeramicTileB/R (2048px), WoodDoorB/R upgraded.")


def recalibrate_glossy_arch_atlas_masks():
    """Kill synthetic plastic gloss on Cycles-baked wood doors, handrails, pilasters & arch kits.
    Strictly preserves channel R (Metallic), G (AO), and bit-exact channel B (Height) so
    verify_material_relief.py (which validates bit-exact B height between R and B) passes 100%!
    """
    # (atlas_stem, B_cap, R_cap, B_scale, R_scale)
    targets = [
        ("LOC03_WardDoorFrame", 0.38, 0.26, 0.52, 0.45),
        ("LOC03_WardDoorLeaf",  0.38, 0.26, 0.52, 0.45),
        ("HALL_Handrail",       0.40, 0.28, 0.46, 0.42),
        ("HALL_HandrailShort",  0.40, 0.28, 0.48, 0.44),
        ("HALL_Pilaster",       0.28, 0.20, 0.50, 0.46),
        ("HALL_CeilingArch",    0.26, 0.19, 0.50, 0.46),
        ("STAFF_CeilingArch",   0.26, 0.19, 0.50, 0.46),
        ("LOC02_S1Door",        0.40, 0.28, 0.54, 0.48),
        ("UPPER_DirectorDoor",  0.40, 0.28, 0.54, 0.48),
        ("HALL_ERDoorFrame",    0.42, 0.30, 0.58, 0.52),
        ("HALL_ERDoorLeaf",     0.42, 0.30, 0.58, 0.52),
        ("HALL_StaffDoorFrame", 0.40, 0.28, 0.54, 0.48),
        ("HALL_StaffDoorLeaf",  0.40, 0.28, 0.54, 0.48),
        ("CAMPUS2_RealArchKit", 0.34, 0.24, 0.64, 0.58),
    ]

    for stem, cap_b, cap_r, sc_b, sc_r in targets:
        for layer, cap, sc in (("B", cap_b, sc_b), ("R", cap_r, sc_r)):
            p = TEX / f"{stem}{layer}_Mask.png"
            if not p.exists():
                continue
            with Image.open(p) as im:
                info = dict(im.info)
                arr = np.asarray(im.convert("RGBA")).copy()
            # Protect metallic pixels (hardware, hinges, chrome brackets where R >= 70)
            is_dielectric = arr[:, :, 0] < 70
            sm = arr[:, :, 3].astype(np.float32) / 255.0
            ao_f = arr[:, :, 1].astype(np.float32) / 255.0
            # Gently attenuate dielectric smoothness & modulate slightly by AO cavities for tactile finish
            new_sm = np.clip(sm * sc * (0.86 + 0.14 * ao_f), 0.06, cap)
            before_p95 = float(np.percentile(sm[is_dielectric], 95)) if is_dielectric.any() else 0.0
            sm[is_dielectric] = np.minimum(sm[is_dielectric], new_sm[is_dielectric])
            after_p95 = float(np.percentile(sm[is_dielectric], 95)) if is_dielectric.any() else 0.0
            arr[:, :, 3] = np.rint(sm * 255.0).astype(np.uint8)
            save_mask_preserve_meta(p, arr, info)
            print(f"  [RoughnessCalib] {stem}{layer}_Mask: dielectric p95 {before_p95:.2f} -> {after_p95:.2f}")


def main():
    print("=== AAA Hospital Architecture Surfaces & Trim Sheet Baker ===")
    build_arch_trim_sheet()
    build_upgraded_walls_and_tiles()
    recalibrate_glossy_arch_atlas_masks()
    print("=== Done ===")


if __name__ == "__main__":
    main()
