"""Generate AAA First-Person Articulated Hands, Creased Sleeves, Wristwatch & Signing Tools
(DEC-V39 + DEC-V48-MINH-HANDS-AAA-01, AR03 100% Original).

Upgrades Minh's first-person arms/hands from low-poly tube primitives (1.7k tris) to true AAA
close-up digital-double fidelity (~11k tris/arm):
  1) CTCC_CHR_MinhHand_FP.fbx      — 21-bone continuous single-shell SubD sculpted Vietnamese male
                                     right hand & forearm (Minh_ForearmTwist + Minh_PalmArch +
                                     interdigital skin webbing + continuous extruded thumb web +
                                     sculpted MCP/PIP/DIP knuckles, dorsal extensor tendons,
                                     ulnar styloid wrist bump, thenar/hypothenar pads, recessed
                                     3D nail beds + curved keratin nail plates, creased double-walled
                                     dark cotton-twill windbreaker sleeve + pale poplin shirt cuff +
                                     4-hole horn cuff button).
  2) CTCC_CHR_MinhHand_Left_FP.fbx — True anatomically mirrored 21-bone left arm & hand + authentic
                                     1990s/2005 Vietnamese doctor/investigator vintage brushed-steel
                                     mechanical dress wristwatch & stitched worn brown leather strap.
  3) 2048x2048 anatomical PBR maps — MinhHandSkin_{Color,Normal,Mask}.png & MinhSleeve_{Color,Normal,Mask}.png
                                     with dorsal vs palmar skin zoning, branching dorsal venous arch,
                                     clustered MCP/PIP/DIP knuckle wrinkle fans, palmar flexion lines,
                                     subtle sparse dorsal forearm hair, fingernail lunula/cuticle detail,
                                     diagonal 2/2 twill weave, cuff topstitching & deep inner cuff AO.
  4) CTCC_PROP_BallpointPen.fbx & CTCC_PROP_RubberStamp.fbx preserved identically for F101 signing.

Usage:
  1) 2048x2048 PBR textures (Python 3 + NumPy + Pillow):
       py tools/blender_assets/build_fp_hand_signing.py --textures-only
  2) Full Blender 4.5 LTS SubD mesh/rig build + FBX export:
       "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python tools/blender_assets/build_fp_hand_signing.py
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
SRC_TEX_DIR = ROOT / "ArtSource" / "Characters" / "Textures"
BLEND_DIR = ROOT / "ArtSource" / "Blender"


def generate_textures() -> None:
    import numpy as np
    from PIL import Image, ImageFilter

    TEX_DIR.mkdir(parents=True, exist_ok=True)
    SRC_TEX_DIR.mkdir(parents=True, exist_ok=True)

    sz = 2048
    rng = np.random.default_rng(2048)

    def fbm_grid(octaves: list[tuple[int, float]]) -> np.ndarray:
        acc = np.zeros((sz, sz), dtype=np.float32)
        tot = 0.0
        for res, wt in octaves:
            n = rng.normal(0.0, 1.0, (res, res)).astype(np.float32)
            im = Image.fromarray(np.clip((n * 0.25 + 0.5) * 255.0, 0, 255).astype(np.uint8), mode="L")
            up = np.asarray(im.resize((sz, sz), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0 - 0.5
            acc += up * wt
            tot += wt
        return acc / max(tot, 1e-5)

    def height_to_normal(h: np.ndarray, strength: float) -> np.ndarray:
        # Wrap horizontally on U, clamp vertically on V
        gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
        gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
        nz = np.sqrt(np.clip(1.0 - gx * gx - gy * gy, 0.06, 1.0))
        return np.stack([-gx * 0.5 + 0.5, -gy * 0.5 + 0.5, nz * 0.5 + 0.5], axis=-1)

    def save_pair(name: str, arr: np.ndarray, mode: str = "RGB") -> None:
        img = Image.fromarray(np.clip(arr * 255.0 + 0.5, 0, 255).astype(np.uint8), mode=mode)
        for d in (TEX_DIR, SRC_TEX_DIR):
            img.save(d / f"{name}.png", optimize=True)

    # Coordinate grid: xx in [0..1] (U), yy in [0..1] (V, 0=forearm -> 0.48=MCP -> 0.80=fingertips, 0.82..0.99=3D nails!)
    # Note: image row 0 is TOP of PNG (V = 1.0 in Unity/Blender UV!), so yy = 1.0 at row 0 and 0.0 at bottom row!
    yy, xx = np.mgrid[:sz, :sz].astype(np.float32) / float(sz)
    yy = 1.0 - yy  # EXACT UV V-coordinate (V=0 bottom forearm, V=1 top nails!)

    # =========================================================================
    # 1) MinhHandSkin (2048x2048 Anatomical Vietnamese Male Hand + 3D Keratin Nails)
    #    UV map contract (matches build_minh_hand exact continuous UV layout):
    #      U in [0.00..0.50] = Dorsal surface (back of forearm, hand & fingers)
    #      U in [0.50..1.00] = Palmar surface (inner wrist, palm & finger pads)
    #      V in [0.00..0.18] = Wrist / distal forearm skin
    #      V in [0.18..0.48] = Metacarpal dorsum & palm body
    #      V in [0.48..0.80] = Fingers (MCP=0.50, PIP=0.61, DIP=0.71, Pulp/Tip=0.77..0.80)
    #      V in [0.81..1.00] = Dedicated 3D keratin fingernail plates (U=[0..1], V=0.82 cuticle -> 0.98 free tip)
    # =========================================================================
    macro = fbm_grid([(10, 0.45), (24, 0.35), (56, 0.20)])
    meso = fbm_grid([(96, 0.55), (192, 0.45)])
    micro = fbm_grid([(384, 0.60), (768, 0.40)])

    # Smooth dorsal (1.0) vs palmar (0.0) mask (blends softly across radial/ulnar sides U=0.0, 0.5, 1.0)
    dorsal_mask = np.clip(np.sin(np.clip(xx / 0.50, 0.0, 1.0) * math.pi), 0.0, 1.0)
    dorsal_mask = np.where(xx < 0.50, np.clip(dorsal_mask * 1.45, 0.0, 1.0), 0.0)
    palmar_mask = 1.0 - dorsal_mask
    nail_mask = np.clip((yy - 0.808) / 0.012, 0.0, 1.0)
    skin_area = 1.0 - nail_mask

    # Base Southeast Asian adult male complexion:
    #   Dorsal: weathered warm golden-olive-tan (natural melanin richness, NEVER chalky/plastic white!)
    #   Palmar: distinctly lighter warm peach-rose (classic human melanin contrast!)
    dors_r = 0.635 + macro * 0.055 + meso * 0.022 + micro * 0.010
    dors_g = 0.468 + macro * 0.044 + meso * 0.018 + micro * 0.009
    dors_b = 0.358 + macro * 0.035 + meso * 0.015 + micro * 0.008

    palm_r = 0.725 + macro * 0.036 + meso * 0.014
    palm_g = 0.558 + macro * 0.032 + meso * 0.012
    palm_b = 0.455 + macro * 0.028 + meso * 0.011

    skin_r = dors_r * dorsal_mask + palm_r * palmar_mask
    skin_g = dors_g * dorsal_mask + palm_g * palmar_mask
    skin_b = dors_b * dorsal_mask + palm_b * palmar_mask

    # Subtle warmer capillary hemoglobin blush over knuckles (V~0.50, 0.61, 0.71) & fingertip pads (V~0.76..0.80)
    knuckle_mcp = np.exp(-(((yy - 0.500) / 0.028) ** 2))
    knuckle_pip = np.exp(-(((yy - 0.612) / 0.024) ** 2))
    knuckle_dip = np.exp(-(((yy - 0.712) / 0.020) ** 2))
    tip_blush = np.clip((yy - 0.735) / 0.055, 0.0, 1.0) * skin_area
    joint_blush = np.clip(knuckle_mcp * 0.75 + knuckle_pip * 0.90 + knuckle_dip * 0.80 + tip_blush * 0.85, 0.0, 1.0)
    skin_r += joint_blush * 0.052
    skin_g -= joint_blush * 0.006
    skin_b -= joint_blush * 0.004

    # Subtle pale bone-tension sheen right on dorsal knuckle apexes + dorsal extensor tendon lines
    tendon_u = np.sin((xx * 16.0 + macro * 0.35) * math.pi) ** 2
    tendon_band = dorsal_mask * np.clip((yy - 0.14) / 0.10, 0.0, 1.0) * np.clip((0.50 - yy) / 0.06, 0.0, 1.0) * tendon_u
    skin_r += tendon_band * 0.020
    skin_g += tendon_band * 0.016
    skin_b += tendon_band * 0.012

    # Realistic branching subcutaneous dorsal venous arch (cool muted blue-teal veins on dorsum V=0.05..0.44)
    v_warp1 = xx * 7.2 + np.sin(yy * 14.0 + macro * 2.5) * 0.32 + macro * 0.95
    v_warp2 = xx * 11.5 - np.cos(yy * 19.0 - macro * 2.1) * 0.28 + macro * 0.80
    vein1 = np.exp(-((np.sin(v_warp1 * math.pi)) ** 2) * 85.0)
    vein2 = np.exp(-((np.sin(v_warp2 * math.pi)) ** 2) * 110.0) * 0.65
    vein_zone = dorsal_mask * np.clip((yy - 0.02) / 0.08, 0.0, 1.0) * np.clip((0.46 - yy) / 0.10, 0.0, 1.0)
    veins = np.clip((vein1 + vein2) * vein_zone, 0.0, 1.0)
    skin_r -= veins * 0.052
    skin_g -= veins * 0.020
    skin_b += veins * 0.012

    # Inner wrist subtle blue veins (palmar V=0.00..0.16)
    wrist_v = palmar_mask * np.clip((0.18 - yy) / 0.12, 0.0, 1.0) * np.exp(-((np.sin((xx * 9.0 + macro * 0.6) * math.pi)) ** 2) * 90.0)
    skin_r -= wrist_v * 0.036
    skin_g -= wrist_v * 0.012
    skin_b += wrist_v * 0.016

    # Clustered anatomical dorsal knuckle skin wrinkles (arched transverse creases over MCP, PIP, DIP!)
    arch_offset = np.cos((xx * 8.0) * math.tau) * 0.006
    wr_mcp = np.sin(((yy + arch_offset - 0.500) * 290.0 + meso * 3.5) * math.tau) * knuckle_mcp * dorsal_mask
    wr_pip = np.sin(((yy + arch_offset - 0.612) * 340.0 + meso * 3.0) * math.tau) * knuckle_pip * dorsal_mask * 1.15
    wr_dip = np.sin(((yy + arch_offset - 0.712) * 380.0 + meso * 2.5) * math.tau) * knuckle_dip * dorsal_mask * 0.90
    # Fine diamond cross-hatch skin micro-lines across dorsal hand & wrist
    diag1 = np.sin(((xx * 180.0 + yy * 240.0) + meso * 2.8) * math.tau)
    diag2 = np.sin(((xx * 180.0 - yy * 240.0) + meso * 2.8) * math.tau)
    micro_diamond = (diag1 * diag2) * 0.35 + micro * 0.65

    # Palmar flexion creases (palmar side U in [0.5..1.0]: crisp life-line/thenar arc + transverse creases + finger joint lines)
    p_u = np.clip((xx - 0.50) / 0.50, 0.0, 1.0)
    thenar_curve = np.exp(-(((p_u - (0.28 + (yy - 0.22) * 0.65)) / 0.014) ** 2)) * np.clip((yy - 0.18) / 0.04, 0.0, 1.0) * np.clip((0.44 - yy) / 0.04, 0.0, 1.0)
    trans_line1 = np.exp(-(((yy - (0.375 + p_u * 0.035 + macro * 0.012)) / 0.0065) ** 2)) * np.clip((p_u - 0.15) / 0.08, 0.0, 1.0)
    trans_line2 = np.exp(-(((yy - (0.435 - p_u * 0.022 + macro * 0.010)) / 0.0065) ** 2)) * np.clip((0.88 - p_u) / 0.10, 0.0, 1.0)
    finger_flex = (
        np.exp(-(((yy - 0.495) / 0.0055) ** 2))
        + np.exp(-(((yy - 0.608) / 0.0050) ** 2))
        + np.exp(-(((yy - 0.708) / 0.0045) ** 2))
    )
    palmar_creases = np.clip((thenar_curve + trans_line1 + trans_line2 + finger_flex * 0.85) * palmar_mask, 0.0, 1.0)

    # Subtle fingertip dermatoglyphic fingerprint ridges on palmar fingertip pads (V=0.73..0.80)
    fp_dist = np.hypot((np.mod(xx * 8.0, 1.0) - 0.5) * 1.4, (yy - 0.772) * 18.0)
    fp_ridges = np.sin(fp_dist * 46.0 + meso * 2.2) * palmar_mask * np.clip((yy - 0.730) / 0.020, 0.0, 1.0) * skin_area

    # Sparse realistic dark fine hairs on male dorsal wrist, outer forearm & proximal phalanges (subtle & organic!)
    hair_field = fbm_grid([(120, 0.45), (320, 0.55)])
    hair_dir = np.sin(((xx * 320.0 + yy * 65.0) + hair_field * 7.5) * math.tau)
    hair_mask_zone = dorsal_mask * (
        np.clip((0.36 - yy) / 0.14, 0.0, 1.0) * 0.85
        + np.exp(-(((yy - 0.555) / 0.028) ** 2)) * 0.42
    )
    hair_strands = np.clip((hair_dir - 0.88) / 0.12, 0.0, 1.0) * np.clip((hair_field + 0.12) * 2.5, 0.0, 1.0) * hair_mask_zone
    skin_r -= hair_strands * 0.15
    skin_g -= hair_strands * 0.13
    skin_b -= hair_strands * 0.11

    # Crease occlusion tint (subtle warm-brown cavity darkening in deep knuckle folds & palmar lines)
    crease_depth = np.clip(np.abs(wr_mcp) * 0.45 + np.abs(wr_pip) * 0.55 + np.abs(wr_dip) * 0.45 + palmar_creases * 0.85, 0.0, 1.0)
    skin_r -= crease_depth * 0.068
    skin_g -= crease_depth * 0.062
    skin_b -= crease_depth * 0.052

    # 3D Keratin Fingernail Plate texture (V in [0.81..1.00], U in [0..1] across width of each nail!)
    nu = np.clip(xx, 0.0, 1.0)
    nv = np.clip((yy - 0.815) / 0.175, 0.0, 1.0)
    # Cuticle dark fold at base (nv < 0.08) + lateral side walls
    cuticle_ao = np.clip(1.0 - np.exp(-((nv / 0.065) ** 2)) * 0.52, 0.40, 1.0)
    side_ao = np.clip(1.0 - (np.exp(-(((nu) / 0.07) ** 2)) + np.exp(-(((1.0 - nu) / 0.07) ** 2))) * 0.35, 0.55, 1.0)
    # Milky-ivory lunula crescent near nail base
    lunula_r = np.hypot((nu - 0.50) * 1.45, (nv - 0.02) * 2.8)
    lunula = np.clip((0.36 - lunula_r) / 0.10, 0.0, 1.0) * np.clip((nv - 0.03) / 0.04, 0.0, 1.0)
    # Natural pale vascular rose nail bed -> crisp ivory translucent free tip edge (nv > 0.78)
    nail_tip = np.clip((nv - 0.78 + ((nu - 0.50) ** 2) * 0.16) / 0.065, 0.0, 1.0)
    nail_striations = np.sin((nu * 58.0 + micro * 1.2) * math.tau) * 0.014
    nr = (0.76 * (1.0 - lunula * 0.30) + 0.86 * lunula * 0.30) * (1.0 - nail_tip) + 0.85 * nail_tip + nail_striations
    ng = (0.58 * (1.0 - lunula * 0.35) + 0.78 * lunula * 0.35) * (1.0 - nail_tip) + 0.80 * nail_tip + nail_striations
    nb = (0.52 * (1.0 - lunula * 0.38) + 0.72 * lunula * 0.38) * (1.0 - nail_tip) + 0.73 * nail_tip + nail_striations
    nr *= cuticle_ao * side_ao
    ng *= cuticle_ao * side_ao
    nb *= cuticle_ao * side_ao

    col = np.stack([
        skin_r * skin_area + nr * nail_mask,
        skin_g * skin_area + ng * nail_mask,
        skin_b * skin_area + nb * nail_mask,
    ], axis=-1)
    save_pair("MinhHandSkin_Color", np.clip(col, 0.0, 1.0))

    # High-frequency anatomical normal map
    h_skin = (
        micro_diamond * 0.24
        + (wr_mcp * 0.34 + wr_pip * 0.42 + wr_dip * 0.34)
        - palmar_creases * 0.62
        + fp_ridges * 0.12
        + veins * 0.16
        + tendon_band * 0.18
        + macro * 0.12
    ) * skin_area + (nail_striations * 3.0 - (1.0 - cuticle_ao) * 0.55) * nail_mask
    h_skin = np.asarray(
        Image.fromarray(np.clip((h_skin * 0.38 + 0.5) * 255.0, 0, 255).astype(np.uint8), mode="L")
        .filter(ImageFilter.GaussianBlur(radius=0.45)),
        dtype=np.float32,
    ) / 255.0
    save_pair("MinhHandSkin_Normal", height_to_normal(h_skin, 2.55))

    # Mask: R=0, G=AO, B=SSS thickness, A=Smoothness (matte dry knuckles 0.28, natural dorsal 0.36, glossy keratin nails 0.80!)
    ao = np.clip(
        (0.92 - crease_depth * 0.26 - hair_strands * 0.08 + macro * 0.06) * skin_area
        + (cuticle_ao * side_ao * 0.96) * nail_mask,
        0.42, 1.0,
    )
    sss = np.clip(
        (0.48 + tip_blush * 0.26 + palmar_mask * 0.10 - veins * 0.10) * skin_area
        + (0.20 + nail_tip * 0.18) * nail_mask,
        0.16, 0.86,
    )
    smooth = np.clip(
        (0.36 + micro * 0.06 - knuckle_pip * 0.06 - knuckle_mcp * 0.05 + palmar_mask * 0.04) * skin_area
        + (0.80 - (1.0 - cuticle_ao) * 0.32) * nail_mask,
        0.20, 0.86,
    )
    save_pair("MinhHandSkin_Mask", np.stack([np.zeros_like(ao), ao, sss, smooth], axis=-1), mode="RGBA")

    # =========================================================================
    # 2) MinhSleeve (2048x2048 Weathered 2012 Twill Jacket Cuff + Pale Poplin Under-Cuff)
    #    V in [0.00..0.67] = Dark charcoal-navy 2/2 cotton-twill windbreaker with diagonal creases & topstitching
    #    V in [0.67..0.74] = Shadowed hollow inner cuff fold recess (deep AO!)
    #    V in [0.74..1.00] = Pale gray-ivory hospital duty cotton poplin under-cuff + placket seam & horn button
    # =========================================================================
    f_macro = fbm_grid([(12, 0.50), (28, 0.32), (64, 0.18)])
    f_micro = fbm_grid([(192, 0.55), (420, 0.45)])

    inner_recess = np.exp(-(((yy - 0.705) / 0.028) ** 2))
    cuff_split = np.clip((yy - 0.735) / 0.012, 0.0, 1.0)
    # Diagonal 2/2 cotton twill ribs + subtle rain-dampened outer forearm sheen
    twill = (
        np.sin(((xx * 320.0 + yy * 320.0)) * math.tau) * 0.55
        + np.sin(((xx * 160.0 - yy * 160.0)) * math.tau) * 0.25
    )
    # Organic diagonal cloth-bunching folds near wrist cuff (V=0.40..0.65)
    cloth_folds = np.sin(((yy * 14.0 + np.sin(xx * 3.0 * math.tau) * 0.65) + f_macro * 1.8) * math.tau) * np.clip((yy - 0.15) / 0.20, 0.0, 1.0) * (1.0 - cuff_split)
    # Double-row stitched jacket cuff hem at V=0.635 & V=0.655
    stitch1 = np.exp(-(((yy - 0.635) / 0.0032) ** 2)) * (np.sin(xx * 190.0 * math.tau) > 0.15).astype(np.float32)
    stitch2 = np.exp(-(((yy - 0.655) / 0.0032) ** 2)) * (np.sin(xx * 190.0 * math.tau) > 0.15).astype(np.float32)
    stitch = np.clip(stitch1 + stitch2, 0.0, 1.0)

    # Fine cotton poplin weave on under-shirt cuff (V >= 0.74) + shirt cuff topstitch at V=0.955
    poplin = np.sin(xx * 440.0 * math.tau) * 0.45 + np.sin(yy * 440.0 * math.tau) * 0.45
    shirt_stitch = np.exp(-(((yy - 0.955) / 0.0028) ** 2)) * (np.sin(xx * 210.0 * math.tau) > 0.18).astype(np.float32)

    j_r = 0.118 + f_macro * 0.024 + twill * 0.011 + cloth_folds * 0.014 + stitch * 0.048
    j_g = 0.136 + f_macro * 0.025 + twill * 0.011 + cloth_folds * 0.015 + stitch * 0.048
    j_b = 0.154 + f_macro * 0.028 + twill * 0.012 + cloth_folds * 0.016 + stitch * 0.052

    s_r = 0.635 + f_macro * 0.028 + poplin * 0.010 - shirt_stitch * 0.045
    s_g = 0.648 + f_macro * 0.028 + poplin * 0.010 - shirt_stitch * 0.045
    s_b = 0.628 + f_macro * 0.028 + poplin * 0.010 - shirt_stitch * 0.045

    # Darken recessed inner cuff wall realistically
    recess_dim = 1.0 - inner_recess * 0.55
    scol = np.stack([
        (j_r * (1.0 - cuff_split) + s_r * cuff_split) * recess_dim,
        (j_g * (1.0 - cuff_split) + s_g * cuff_split) * recess_dim,
        (j_b * (1.0 - cuff_split) + s_b * cuff_split) * recess_dim,
    ], axis=-1)
    save_pair("MinhSleeve_Color", np.clip(scol, 0.0, 1.0))

    h_cloth = (
        (twill * 0.22 + cloth_folds * 0.34 + stitch * 0.42 + f_macro * 0.24) * (1.0 - cuff_split)
        + (poplin * 0.14 + shirt_stitch * 0.35 + f_macro * 0.16) * cuff_split
        + f_micro * 0.08
    )
    save_pair("MinhSleeve_Normal", height_to_normal(h_cloth, 2.35))

    s_ao = np.clip(0.88 - inner_recess * 0.52 - stitch * 0.20 - shirt_stitch * 0.16 + cloth_folds * 0.10, 0.26, 1.0)
    s_sm = np.clip(0.24 * (1.0 - cuff_split) + 0.16 * cuff_split + twill * 0.03 + f_macro * 0.04, 0.08, 0.36)
    save_pair("MinhSleeve_Mask", np.stack([np.zeros_like(s_ao), s_ao, np.zeros_like(s_ao), s_sm], axis=-1), mode="RGBA")
    print("[TEXTURE] Generated 2048x2048 AAA MinhHandSkin_* & MinhSleeve_* PBR maps (AR03 100% original)")


def build_all_blender_assets() -> None:
    import bmesh
    import bpy
    from mathutils import Euler, Matrix, Vector

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    FBX_DIR.mkdir(parents=True, exist_ok=True)

    def make_mat(name: str, rgba: tuple[float, float, float, float], metallic: float = 0.0, roughness: float = 0.5):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = rgba
            bsdf.inputs["Metallic"].default_value = metallic
            bsdf.inputs["Roughness"].default_value = roughness
        return m

    def export_fbx(objs: list, active_obj, blend_name: str, fbx_name: str, has_armature: bool = False) -> None:
        bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_DIR / blend_name))
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = active_obj
        bpy.ops.export_scene.fbx(
            filepath=str(FBX_DIR / fbx_name),
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            object_types={"ARMATURE", "MESH"} if has_armature else {"MESH"},
            use_mesh_modifiers=True,
            mesh_smooth_type="FACE",
            use_tspace=True,
            add_leaf_bones=False,
            bake_anim=False,
        )

    # =========================================================================
    # 1) CTCC_CHR_MinhHand_FP.fbx (Right) & CTCC_CHR_MinhHand_Left_FP.fbx (Left)
    #    AAA Single-Shell Continuous SubD Sculpted Hands + Creased Layered Cuffs + Left Wristwatch
    # =========================================================================
    def build_minh_hand(sx: float, blend_name: str, fbx_name: str) -> None:
        is_left = sx < 0.0
        bpy.ops.wm.read_factory_settings(use_empty=True)

        mat_skin = make_mat("MinhHandSkin", (0.64, 0.47, 0.36, 1.0), 0.0, 0.58)
        mat_sleeve = make_mat("MinhSleeve", (0.12, 0.14, 0.16, 1.0), 0.0, 0.78)
        mat_watch_steel = make_mat("MinhWatchSteel", (0.76, 0.77, 0.79, 1.0), 0.92, 0.24)
        mat_watch_leather = make_mat("MinhWatchLeather", (0.20, 0.12, 0.075, 1.0), 0.0, 0.52)
        mat_watch_dial = make_mat("MinhWatchDial", (0.065, 0.075, 0.085, 1.0), 0.10, 0.14)

        def mp(x: float, y: float, z: float) -> tuple[float, float, float]:
            return (x * sx, y, z)

        # 21-Bone Articulated FP Arm Rig (100% backwards-compatible with original 19 names + ForearmTwist + PalmArch!)
        arm_data = bpy.data.armatures.new("MinhHandArmature")
        arm_obj = bpy.data.objects.new("MinhHandArmature", arm_data)
        bpy.context.collection.objects.link(arm_obj)
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.object.mode_set(mode="EDIT")

        bones_spec: list[tuple[str, str | None, tuple[float, float, float], tuple[float, float, float]]] = [
            ("Minh_Forearm", None, mp(0.000, -0.265, -0.009), mp(0.000, -0.115, -0.004)),
            ("Minh_ForearmTwist", "Minh_Forearm", mp(0.000, -0.115, -0.004), mp(0.000, 0.000, 0.000)),
            ("Minh_Hand", "Minh_ForearmTwist", mp(0.000, 0.000, 0.000), mp(0.000, 0.088, 0.000)),
            ("Minh_PalmArch", "Minh_Hand", mp(-0.012, 0.022, -0.001), mp(-0.028, 0.078, -0.002)),
            ("Minh_Thumb1", "Minh_Hand", mp(0.026, 0.018, -0.009), mp(0.048, 0.048, -0.013)),
            ("Minh_Thumb2", "Minh_Thumb1", mp(0.048, 0.048, -0.013), mp(0.062, 0.076, -0.015)),
            ("Minh_Thumb3", "Minh_Thumb2", mp(0.062, 0.076, -0.015), mp(0.070, 0.100, -0.015)),
            ("Minh_Index1", "Minh_Hand", mp(0.0315, 0.085, 0.001), mp(0.0325, 0.125, 0.000)),
            ("Minh_Index2", "Minh_Index1", mp(0.0325, 0.125, 0.000), mp(0.0325, 0.153, -0.001)),
            ("Minh_Index3", "Minh_Index2", mp(0.0325, 0.153, -0.001), mp(0.0325, 0.175, -0.002)),
            ("Minh_Middle1", "Minh_Hand", mp(0.0090, 0.089, 0.003), mp(0.0090, 0.133, 0.002)),
            ("Minh_Middle2", "Minh_Middle1", mp(0.0090, 0.133, 0.002), mp(0.0090, 0.163, 0.000)),
            ("Minh_Middle3", "Minh_Middle2", mp(0.0090, 0.163, 0.000), mp(0.0090, 0.187, -0.001)),
            ("Minh_Ring1", "Minh_PalmArch", mp(-0.0135, 0.085, 0.001), mp(-0.0145, 0.125, 0.000)),
            ("Minh_Ring2", "Minh_Ring1", mp(-0.0145, 0.125, 0.000), mp(-0.0145, 0.153, -0.001)),
            ("Minh_Ring3", "Minh_Ring2", mp(-0.0145, 0.153, -0.001), mp(-0.0145, 0.174, -0.002)),
            ("Minh_Pinky1", "Minh_PalmArch", mp(-0.0335, 0.077, -0.002), mp(-0.0355, 0.109, -0.003)),
            ("Minh_Pinky2", "Minh_Pinky1", mp(-0.0355, 0.109, -0.003), mp(-0.0365, 0.130, -0.004)),
            ("Minh_Pinky3", "Minh_Pinky2", mp(-0.0365, 0.130, -0.004), mp(-0.0365, 0.149, -0.004)),
            ("Minh_PenSocket", "Minh_Hand", mp(0.036, 0.118, -0.032), mp(0.018, 0.068, 0.022)),
            ("Minh_StampSocket", "Minh_Hand", mp(0.016, 0.108, -0.026), mp(0.016, 0.108, 0.026)),
        ]

        eb_map = {}
        for bname, pname, head, tail in bones_spec:
            eb = arm_data.edit_bones.new(bname)
            eb.head = Vector(head)
            eb.tail = Vector(tail)
            eb.roll = 0.0
            if pname:
                eb.parent = eb_map[pname]
                eb.use_connect = (eb.head - eb.parent.tail).length < 0.002
            eb_map[bname] = eb
        bpy.ops.object.mode_set(mode="OBJECT")

        # ---------------------------------------------------------------------
        # PART A: SINGLE-SHELL PURE-QUAD MANIFOLD SKIN MESH (Built canonically in +X=thumb space,
        #         Subdivided via Catmull-Clark Level 1, anatomically sculpted in 3D, then mirrored if sx<0!)
        # ---------------------------------------------------------------------
        skin_mesh = bpy.data.meshes.new("MinhSkin_BaseMesh")
        skin_obj = bpy.data.objects.new("MinhSkin_Base", skin_mesh)
        bpy.context.collection.objects.link(skin_obj)
        skin_obj.data.materials.append(mat_skin)

        bm = bmesh.new()
        uv_layer = bm.loops.layers.uv.new("UVMap")
        v_weights: dict = {}

        def make_v(co: Vector, wts: list[tuple[str, float]]):
            v = bm.verts.new(co)
            v_weights[v] = wts
            return v

        def set_quad_uv(face, uvs):
            face.material_index = 0
            face.smooth = True
            for lp, uv in zip(face.loops, uvs):
                lp[uv_layer].uv = uv

        # 26-column anatomical cross-section template (s=0 radial outer, 1..12 dorsal I/M/R/P, 13 ulnar outer, 14..25 palmar P/R/M/I)
        # Assign exact X fractions matching the 4 fingers across [-1..+1] so edges flow straight into MCP knuckles!
        x_fracs_26 = [
            1.00,  # 0: outer radial
            0.91, 0.72, 0.50,  # 1,2,3: Index dorsal
            0.39, 0.20, 0.00,  # 4,5,6: Middle dorsal
            -0.12, -0.32, -0.52,  # 7,8,9: Ring dorsal
            -0.63, -0.78, -0.92,  # 10,11,12: Pinky dorsal
            -1.00,  # 13: outer ulnar
            -0.92, -0.78, -0.63,  # 14,15,16: Pinky palmar
            -0.52, -0.32, -0.12,  # 17,18,19: Ring palmar
            0.00, 0.20, 0.39,  # 20,21,22: Middle palmar
            0.50, 0.72, 0.91,  # 23,24,25: Index palmar
        ]
        # Normalized anatomical UV U coordinate: dorsal s=0..13 -> U=0.00..0.50; palmar s=13..25..0 -> U=0.50..1.00!
        u_26 = [s / 26.0 for s in range(26)]

        # 9 axial rings from mid-forearm inside sleeve (Y=-0.060) through wrist to distal MCP knuckle arch (Y~0.083)
        # Tuple: (y_base, half_x, z_dorsal, z_palmar, shift_x, v_uv, arch_curve, weights)
        palm_spec = [
            (-0.064, 0.0295, 0.0215, 0.0215, 0.000, 0.01, 0.000, [("Minh_ForearmTwist", 0.92), ("Minh_Hand", 0.08)]),
            (-0.036, 0.0290, 0.0205, 0.0205, 0.000, 0.07, 0.000, [("Minh_ForearmTwist", 0.75), ("Minh_Hand", 0.25)]),
            (-0.014, 0.0295, 0.0195, 0.0195, 0.000, 0.13, 0.000, [("Minh_ForearmTwist", 0.45), ("Minh_Hand", 0.55)]),
            (0.006, 0.0335, 0.0178, 0.0215, 0.001, 0.18, 0.001, [("Minh_ForearmTwist", 0.15), ("Minh_Hand", 0.85)]),  # r3: thumb base start
            (0.024, 0.0405, 0.0172, 0.0228, 0.002, 0.25, 0.002, [("Minh_Hand", 1.0)]),                               # r4: thumb base mid
            (0.042, 0.0445, 0.0165, 0.0215, 0.001, 0.32, 0.003, [("Minh_Hand", 1.0)]),                               # r5: thumb base distal
            (0.058, 0.0442, 0.0156, 0.0188, 0.000, 0.39, 0.004, [("Minh_Hand", 1.0)]),                               # r6: mid-metacarpal
            (0.072, 0.0432, 0.0148, 0.0164, -0.001, 0.44, 0.005, [("Minh_Hand", 1.0)]),                              # r7: pre-knuckle
            (0.083, 0.0422, 0.0132, 0.0132, -0.001, 0.49, 0.007, [("Minh_Hand", 1.0)]),                              # r8: knuckle line
        ]

        palm_rings = []
        for ri, (yb, hx, zd, zp, shx, v_uv, arch_c, base_wts) in enumerate(palm_spec):
            ring = []
            for s in range(26):
                xf = x_fracs_26[s]
                x = xf * hx + shx
                # Smooth oval profile in Z based on xf
                z_env = math.sqrt(max(0.06, 1.0 - (xf * 0.96) ** 2))
                if s == 0 or s == 13:
                    z = 0.0
                elif 1 <= s <= 12:
                    # Dorsal transverse arch rises over middle finger (xf ~ 0.18) and curves down toward pinky (-X)
                    arch_z = arch_c * (0.45 - ((xf - 0.15) ** 2) * 0.65)
                    z = zd * z_env + arch_z
                else:
                    # Slight anatomical hollowing of central palm on r5..r7
                    cup = -0.0026 * (1.0 - xf * xf) if 4 <= ri <= 7 else 0.0
                    z = -zp * z_env + cup

                # Natural curved distal knuckle line (Middle longest +0.0045m, Pinky slopes back -0.0065m!)
                y_knuckle_arc = 0.0
                if ri >= 6:
                    t_arc = (ri - 5) / 3.0
                    # Peak near Middle (xf ~ 0.22), drop sharply on Pinky (xf < -0.55)
                    y_knuckle_arc = t_arc * (0.0048 * math.exp(-((xf - 0.22) ** 2) * 3.5) - 0.0072 * max(0.0, (-xf - 0.35) / 0.65) ** 1.3)
                y = yb + y_knuckle_arc

                # Blend pinky/ring side weights cleanly onto Minh_PalmArch for realistic palmar cupping!
                wts = list(base_wts)
                if ri >= 4 and xf < -0.15:
                    pa_w = min(0.85, max(0.0, (-xf - 0.15) / 0.65) * ((ri - 3) / 5.0))
                    if pa_w > 0.05:
                        wts = [("Minh_Hand", 1.0 - pa_w), ("Minh_PalmArch", pa_w)]
                ring.append(make_v(Vector((x, y, z)), wts))
            palm_rings.append((ring, v_uv))

        # Stitch palm cylinder quads, recording the 4 radial-side faces at r3..r5 (s=25->0, 0->1) for thumb extrusion!
        thumb_hole_faces = []
        for ri in range(len(palm_rings) - 1):
            r0, v0 = palm_rings[ri]
            r1, v1 = palm_rings[ri + 1]
            for s in range(26):
                sn = (s + 1) % 26
                f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                u0 = u_26[s]
                u1 = u_26[sn] if sn > s else 1.0
                set_quad_uv(f, ((u0, v0), (u1, v0), (u1, v1), (u0, v1)))
                if ri in (3, 4) and s in (25, 0):
                    thumb_hole_faces.append(f)

        # Build the 3 sloped interdigital skin webs at the distal knuckle ring (r8)
        r8, v8 = palm_rings[-1]

        def make_web(top_l, top_r, bot_r, bot_l, u_l, u_r):
            # Two vertices spanning the narrow sloped commissure (angled slightly palmar for real skin webbing!)
            mid_l = top_l.co.lerp(bot_l.co, 0.54) + Vector((0.0, 0.0022, -0.0012))
            mid_r = top_r.co.lerp(bot_r.co, 0.54) + Vector((0.0, 0.0022, -0.0012))
            # Pull inner web vertices slightly inward to give crisp finger separation
            sep = (mid_l - mid_r) * 0.16
            wa = make_v(mid_l + sep, [("Minh_Hand", 1.0)])
            wb = make_v(mid_r - sep, [("Minh_Hand", 1.0)])
            f_top = bm.faces.new((top_l, top_r, wb, wa))
            set_quad_uv(f_top, ((u_l, v8), (u_r, v8), (u_r, v8 + 0.015), (u_l, v8 + 0.015)))
            f_bot = bm.faces.new((wa, wb, bot_r, bot_l))
            set_quad_uv(f_bot, ((1.0 - u_l, v8 + 0.015), (1.0 - u_r, v8 + 0.015), (1.0 - u_r, v8), (1.0 - u_l, v8)))
            return wa, wb

        w1_a, w1_b = make_web(r8[3], r8[4], r8[22], r8[23], u_26[3], u_26[4])
        w2_a, w2_b = make_web(r8[6], r8[7], r8[19], r8[20], u_26[6], u_26[7])
        w3_a, w3_b = make_web(r8[9], r8[10], r8[16], r8[17], u_26[9], u_26[10])

        # Exact 8-vertex closed loops for all 4 fingers (ordered consistently: 0=outer, 1..3=dorsal, 4=inner, 5..7=palmar)
        finger_loops = {
            "Minh_Index": [r8[0], r8[1], r8[2], r8[3], w1_a, r8[23], r8[24], r8[25]],
            "Minh_Middle": [w1_b, r8[4], r8[5], r8[6], w2_a, r8[20], r8[21], r8[22]],
            "Minh_Ring": [w2_b, r8[7], r8[8], r8[9], w3_a, r8[17], r8[18], r8[19]],
            "Minh_Pinky": [w3_b, r8[10], r8[11], r8[12], r8[13], r8[14], r8[15], r8[16]],
        }

        nail_specs: list[tuple[str, Vector, Vector, Vector, float, float]] = []

        def extrude_anatomical_digit(
            prefix: str,
            start_loop: list,
            p0: Vector, p1: Vector, p2: Vector, p3: Vector,
            r0: float, r1: float, r2: float, r3: float,
            parent_bone: str,
            u_center_dors: float,
            is_thumb: bool = False,
        ) -> None:
            """Extrudes an 8-vertex pure-quad finger/thumb seamlessly from its socket loop with sculpted
            PIP/DIP joint flares, phalanx waisting, plump volar fingertip pad, 3D sunken dorsal nail bed,
            and pure-quad rounded dome cap (ZERO triangles, ZERO pinch poles!)."""
            b1, b2, b3 = f"{prefix}1", f"{prefix}2", f"{prefix}3"
            # Compute consistent local orientation frame along the digit
            main_dir = (p3 - p0).normalized()
            ref_up = Vector((-0.38, 0.0, 0.92)).normalized() if is_thumb else Vector((0.0, 0.0, 1.0))
            side = main_dir.cross(ref_up).normalized()
            # Ensure side aligns with start_loop[0] -> start_loop[4] direction so zero twist occurs!
            loop_span = (start_loop[0].co - start_loop[4].co)
            if side.dot(loop_span) < 0.0:
                side = -side
            up = side.cross(main_dir).normalized()
            loop_up = (start_loop[2].co - start_loop[6].co)
            if up.dot(loop_up) < 0.0:
                up = -up
                side = -side

            # Anatomical 8-point cross-section angles: 0=+side, 1..3=+up(dorsal), 4=-side, 5..7=-up(palmar)
            angles = [0.0, math.pi * 0.25, math.pi * 0.50, math.pi * 0.75, math.pi, math.pi * 1.25, math.pi * 1.50, math.pi * 1.75]

            # 10 smooth anatomical stations along the digit
            stations = [
                # (pos, rx, r_dors, r_palm, v_uv, weights, nail_recess)
                (p0.lerp(p1, 0.14), r0 * 1.04, r0 * 0.96, r0 * 1.02, 0.515, [(parent_bone, 0.35), (b1, 0.65)], 0.0),
                (p0.lerp(p1, 0.52), r0 * 0.92, r0 * 0.86, r0 * 0.94, 0.562, [(b1, 1.0)], 0.0),
                (p1,                r1 * 1.05, r1 * 1.02, r1 * 0.98, 0.612, [(b1, 0.50), (b2, 0.50)], 0.0),  # PIP knuckle flare!
                (p1.lerp(p2, 0.52), r1 * 0.90, r1 * 0.85, r1 * 0.93, 0.662, [(b2, 1.0)], 0.0),
                (p2,                r2 * 1.02, r2 * 0.98, r2 * 0.96, 0.712, [(b2, 0.50), (b3, 0.50)], 0.0),  # DIP knuckle flare!
                (p2.lerp(p3, 0.36), r2 * 0.93, r2 * 0.92, r2 * 0.98, 0.738, [(b3, 1.0)], -0.0005),            # Raised cuticle eponychium lip!
                (p2.lerp(p3, 0.62), r2 * 0.90, r2 * 0.82, r2 * 1.05, 0.762, [(b3, 1.0)], +0.0011),            # Sunken nail bed + plump volar pulp!
                (p2.lerp(p3, 0.86), r3 * 0.82, r3 * 0.74, r3 * 0.94, 0.785, [(b3, 1.0)], +0.0008),            # Distal nail bed
                (p3,                r3 * 0.62, r3 * 0.52, r3 * 0.64, 0.798, [(b3, 1.0)], 0.0),                # Rounded fingertip rim
            ]

            prev_ring = start_loop
            prev_v = 0.490 if not is_thumb else 0.340

            def digit_u(k: int) -> float:
                # Dorsal k=0..4 -> U in [0.04..0.46]; Palmar k=4..7..0 -> U in [0.54..0.96]
                if k <= 4:
                    return 0.04 + (k / 4.0) * 0.42
                return 0.54 + ((k - 4) / 4.0) * 0.42

            for pos, rx, rd, rp, v_uv, wts, recess in stations:
                ring = []
                for k, th in enumerate(angles):
                    ct, st = math.cos(th), math.sin(th)
                    rz = rd if st >= 0.0 else rp
                    z_off = st * rz
                    # Sculpt realistic sunken dorsal nail groove & lateral paronychium ridges on k=2 (top center)
                    if k == 2 and recess != 0.0:
                        z_off -= recess
                    elif k in (1, 3) and recess > 0.0:
                        z_off += recess * 0.28  # subtle raised lateral nail wall folds!
                    ring.append(make_v(pos + side * (ct * rx) + up * z_off, wts))

                for k in range(8):
                    kn = (k + 1) % 8
                    f = bm.faces.new((prev_ring[k], prev_ring[kn], ring[kn], ring[k]))
                    u0, u1 = digit_u(k), digit_u(kn)
                    if k == 7:
                        u1 = 0.98
                    set_quad_uv(f, ((u0, prev_v), (u1, prev_v), (u1, v_uv), (u0, v_uv)))
                prev_ring = ring
                prev_v = v_uv

            # Pure-quad rounded fingertip dome cap (2 quads bridging the 8-vert rim cleanly -> 0 Catmull-Clark pinching!)
            tip_dir = (p3 - p2).normalized()
            tip_apex = p3 + tip_dir * (r3 * 0.38)
            c_left = make_v(tip_apex + side * (r3 * 0.18), [(b3, 1.0)])
            c_right = make_v(tip_apex - side * (r3 * 0.18), [(b3, 1.0)])
            # 6 clean quads closing the 8-vertex loop via the 2 central bridge vertices!
            cap_quads = [
                (prev_ring[0], prev_ring[1], c_left, prev_ring[7]),
                (prev_ring[1], prev_ring[2], c_right, c_left),
                (prev_ring[2], prev_ring[3], prev_ring[4], c_right),
                (prev_ring[4], prev_ring[5], prev_ring[6], c_right),
                (c_left, c_right, prev_ring[6], prev_ring[7]),
            ]
            for q in cap_quads:
                f = bm.faces.new(q)
                set_quad_uv(f, ((0.50, 0.795), (0.56, 0.795), (0.56, 0.802), (0.50, 0.802)))

            # Record exact 3D curved keratin fingernail placement for this digit!
            nail_center = p2.lerp(p3, 0.67) + up * (r2 * 0.81)
            nail_len = (p3 - p2).length * 0.66
            nail_w = r2 * 1.34
            nail_specs.append((b3, nail_center, tip_dir, up, nail_w, nail_len))

        # Extrude the 4 fingers seamlessly out of the palm webbing!
        extrude_anatomical_digit(
            "Minh_Index", finger_loops["Minh_Index"],
            Vector((0.0315, 0.085, 0.001)), Vector((0.0325, 0.125, 0.000)),
            Vector((0.0325, 0.153, -0.001)), Vector((0.0325, 0.175, -0.002)),
            0.0102, 0.0091, 0.0080, 0.0072, "Minh_Hand", 0.14,
        )
        extrude_anatomical_digit(
            "Minh_Middle", finger_loops["Minh_Middle"],
            Vector((0.0090, 0.089, 0.003)), Vector((0.0090, 0.133, 0.002)),
            Vector((0.0090, 0.163, 0.000)), Vector((0.0090, 0.187, -0.001)),
            0.0106, 0.0094, 0.0084, 0.0075, "Minh_Hand", 0.25,
        )
        extrude_anatomical_digit(
            "Minh_Ring", finger_loops["Minh_Ring"],
            Vector((-0.0135, 0.085, 0.001)), Vector((-0.0145, 0.125, 0.000)),
            Vector((-0.0145, 0.153, -0.001)), Vector((-0.0145, 0.174, -0.002)),
            0.0098, 0.0087, 0.0077, 0.0069, "Minh_PalmArch", 0.35,
        )
        extrude_anatomical_digit(
            "Minh_Pinky", finger_loops["Minh_Pinky"],
            Vector((-0.0335, 0.077, -0.002)), Vector((-0.0355, 0.109, -0.003)),
            Vector((-0.0365, 0.130, -0.004)), Vector((-0.0365, 0.149, -0.004)),
            0.0086, 0.0076, 0.0067, 0.0060, "Minh_PalmArch", 0.44,
        )

        # Carve the 2x2 radial palm patch and extrude the THUMB seamlessly (ZERO floating thenar seam!)
        r3, r4, r5 = palm_rings[3][0], palm_rings[4][0], palm_rings[5][0]
        bmesh.ops.delete(bm, geom=thumb_hole_faces, context="FACES_ONLY")
        # 8-vertex boundary loop ordered consistently (0=radial/outer, 1..3=dorsal, 4=inner-web, 5..7=palmar-thenar)
        thumb_socket = [r3[0], r3[1], r4[1], r5[1], r5[0], r5[25], r4[25], r3[25]]
        # Sculpt thenar base softly outward around the socket before extrusion
        r4[25].co += Vector((0.0045, 0.000, -0.0055))
        r5[0].co += Vector((0.0035, 0.004, -0.0020))

        extrude_anatomical_digit(
            "Minh_Thumb", thumb_socket,
            Vector((0.034, 0.028, -0.010)), Vector((0.050, 0.052, -0.013)),
            Vector((0.062, 0.077, -0.015)), Vector((0.071, 0.101, -0.015)),
            0.0138, 0.0114, 0.0102, 0.0094, "Minh_Hand", 0.08, is_thumb=True,
        )

        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bm.verts.ensure_lookup_table()
        base_idx_wts = {v.index: v_weights[v] for v in bm.verts if v in v_weights}
        bm.to_mesh(skin_mesh)
        bm.free()
        skin_mesh.update()

        # Assign exact smooth vertex groups BEFORE Catmull-Clark SubD so Blender interpolates weights seamlessly!
        skin_vg = {bname: skin_obj.vertex_groups.new(name=bname) for bname, *_ in bones_spec}
        for vidx, wlist in base_idx_wts.items():
            tot = sum(w for _, w in wlist)
            for bn, w in wlist:
                if bn in skin_vg and tot > 1e-6:
                    skin_vg[bn].add([vidx], w / tot, "REPLACE")

        # Apply Catmull-Clark Subdivision Level 1 (smooth organic webbing, knuckles & fingertip pads -> ~4,400 smooth quads!)
        bpy.context.view_layer.objects.active = skin_obj
        subd = skin_obj.modifiers.new(name="Subsurf", type="SUBSURF")
        subd.levels = 1
        subd.render_levels = 1
        bpy.ops.object.modifier_apply(modifier=subd.name)

        # 3D ANATOMICAL RELIEF SCULPT PASS directly on high-res SubD vertices!
        # Raises real bony knuckles, extensor tendons, ulnar styloid wrist bone & thenar/hypothenar muscle pads!
        knuckles_3d = [
            (Vector((0.0315, 0.084, 0.011)), 0.0085, 0.0022),  # Index MCP
            (Vector((0.0090, 0.088, 0.013)), 0.0090, 0.0025),  # Middle MCP (tallest!)
            (Vector((-0.0135, 0.084, 0.011)), 0.0082, 0.0019), # Ring MCP
            (Vector((-0.0335, 0.076, 0.008)), 0.0075, 0.0015), # Pinky MCP
        ]
        tendon_lines = [
            (Vector((0.012, 0.010, 0.015)), Vector((0.0315, 0.082, 0.011)), 0.0011),
            (Vector((0.004, 0.008, 0.016)), Vector((0.0090, 0.086, 0.013)), 0.0013),
            (Vector((-0.005, 0.008, 0.015)), Vector((-0.0135, 0.082, 0.011)), 0.0011),
            (Vector((-0.014, 0.010, 0.014)), Vector((-0.0335, 0.074, 0.008)), 0.0009),
        ]
        ulnar_styloid = Vector((-0.0255, -0.004, 0.010))
        thenar_pad = Vector((0.025, 0.024, -0.019))
        hypothenar_pad = Vector((-0.027, 0.026, -0.017))
        palm_hollow = Vector((0.001, 0.044, -0.016))

        for vert in skin_mesh.vertices:
            p = vert.co.copy()
            dz = 0.0
            dx = 0.0
            if p.z > 0.003:
                # 4 Raised MCP knuckle heads
                for kc, kr, kh in knuckles_3d:
                    d2 = (p.x - kc.x) ** 2 + (p.y - kc.y) ** 2
                    dz += kh * math.exp(-d2 / (kr * kr))
                # 4 Radiating dorsal extensor digitorum tendons
                if 0.008 <= p.y <= 0.084:
                    for ta, tb, th in tendon_lines:
                        ab = tb - ta
                        t_proj = max(0.0, min(1.0, (p - ta).dot(ab) / max(1e-6, ab.length_squared)))
                        closest = ta + ab * t_proj
                        dist2 = (p.x - closest.x) ** 2 + (p.y - closest.y) ** 2
                        dz += th * math.exp(-dist2 / (0.0038 ** 2)) * math.sin(t_proj * math.pi)
                # Ulnar styloid bony wrist prominence (pinky side!)
                du2 = (p.x - ulnar_styloid.x) ** 2 + (p.y - ulnar_styloid.y) ** 2
                u_bump = 0.0024 * math.exp(-du2 / (0.0095 ** 2))
                dz += u_bump * 0.72
                dx -= u_bump * 0.65
            elif p.z < -0.004:
                # Meaty thenar eminence + hypothenar cushion + anatomical central palm cup
                dt2 = (p.x - thenar_pad.x) ** 2 + (p.y - thenar_pad.y) ** 2
                dz -= 0.0038 * math.exp(-dt2 / (0.016 ** 2))
                dh2 = (p.x - hypothenar_pad.x) ** 2 + (p.y - hypothenar_pad.y) ** 2
                dz -= 0.0025 * math.exp(-dh2 / (0.015 ** 2))
                dc2 = (p.x - palm_hollow.x) ** 2 + (p.y - palm_hollow.y) ** 2
                dz += 0.0022 * math.exp(-dc2 / (0.017 ** 2))
                # Inner wrist flexor tendons (palmaris longus / FCR at Y=-0.032..0.004)
                if -0.042 <= p.y <= 0.005:
                    t_env = math.sin(max(0.0, min(1.0, (p.y + 0.042) / 0.047)) * math.pi)
                    dz -= 0.0010 * t_env * (math.exp(-((p.x - 0.004) / 0.0032) ** 2) + math.exp(-((p.x + 0.005) / 0.0032) ** 2))

            vert.co.x += dx
            vert.co.z += dz

        # ---------------------------------------------------------------------
        # PART B: 5 SCULPTED 3D CURVED KERATIN FINGERNAIL PLATES (Dedicated UV V=[0.82..0.99]!)
        # ---------------------------------------------------------------------
        nail_mesh = bpy.data.meshes.new("MinhNails_Mesh")
        nail_obj = bpy.data.objects.new("MinhNails", nail_mesh)
        bpy.context.collection.objects.link(nail_obj)
        nail_obj.data.materials.append(mat_skin)

        nbm = bmesh.new()
        nuv = nbm.loops.layers.uv.new("UVMap")
        nail_vw: dict = {}

        for b3_name, nc, ndir, nup, nw, nlen in nail_specs:
            nside = ndir.cross(nup).normalized()
            nu_s, nv_s = 7, 6
            grid_top = []
            grid_bot = []
            for j in range(nv_s + 1):
                fv = j / float(nv_s)
                # Natural tapered fingernail silhouette (slightly rounded cuticle base + arched free tip!)
                width_taper = math.sin(max(0.08, min(0.95, 0.14 + fv * 0.80)) * math.pi) ** 0.35
                y_off = (fv - 0.45) * nlen
                long_arch = math.sin(fv * math.pi) * 0.00055
                row_t, row_b = [], []
                for i in range(nu_s + 1):
                    fu = i / float(nu_s)
                    xu = (fu - 0.5) * 2.0  # -1..+1
                    x_off = xu * (nw * 0.5 * width_taper)
                    # Transverse cylindrical curvature of real human fingernail!
                    trans_arch = (1.0 - xu * xu) * (nw * 0.16)
                    base_p = nc + ndir * y_off + nside * x_off + nup * (trans_arch + long_arch)
                    vt = nbm.verts.new(base_p + nup * 0.00045)
                    vb = nbm.verts.new(base_p - nup * 0.00035)
                    nail_vw[vt] = [(b3_name, 1.0)]
                    nail_vw[vb] = [(b3_name, 1.0)]
                    row_t.append((vt, fu, 0.822 + fv * 0.168))
                    row_b.append((vb, fu, 0.822 + fv * 0.168))
                grid_top.append(row_t)
                grid_bot.append(row_b)

            for j in range(nv_s):
                for i in range(nu_s):
                    a, ua, va = grid_top[j][i]
                    b, ub, vb_ = grid_top[j][i + 1]
                    c, uc, vc = grid_top[j + 1][i + 1]
                    d, ud, vd = grid_top[j + 1][i]
                    f = nbm.faces.new((a, b, c, d))
                    f.material_index = 0
                    f.smooth = True
                    for lp, uv in zip(f.loops, ((ua, va), (ub, vb_), (uc, vc), (ud, vd))):
                        lp[nuv].uv = uv
            # Rim edges around free tip (j=nv_s) and sides so nail has crisp 0.8mm 3D keratin thickness!
            for i in range(nu_s):
                t0, u0, v0 = grid_top[nv_s][i]
                t1, u1, v1 = grid_top[nv_s][i + 1]
                b0, _, _ = grid_bot[nv_s][i]
                b1, _, _ = grid_bot[nv_s][i + 1]
                f = nbm.faces.new((t0, b0, b1, t1))
                f.material_index = 0
                f.smooth = True
                for lp in f.loops:
                    lp[nuv].uv = (u0, 0.985)

        bmesh.ops.recalc_face_normals(nbm, faces=nbm.faces[:])
        nbm.verts.ensure_lookup_table()
        nail_idx_wts = {v.index: nail_vw[v] for v in nbm.verts if v in nail_vw}
        nbm.to_mesh(nail_mesh)
        nbm.free()
        nail_mesh.update()

        nvg = {bname: nail_obj.vertex_groups.new(name=bname) for bname, *_ in bones_spec}
        for vidx, wlist in nail_idx_wts.items():
            for bn, w in wlist:
                nvg[bn].add([vidx], w, "REPLACE")

        # ---------------------------------------------------------------------
        # PART C: LAYERED CREASED JACKET SLEEVE (DOUBLE-WALLED HOLLOW CUFF!)
        #         + PALE COTTON POPLIN SHIRT UNDER-CUFF + 4-HOLE HORN BUTTON!
        # ---------------------------------------------------------------------
        cloth_mesh = bpy.data.meshes.new("MinhSleeve_Mesh")
        cloth_obj = bpy.data.objects.new("MinhSleeve", cloth_mesh)
        bpy.context.collection.objects.link(cloth_obj)
        cloth_obj.data.materials.append(mat_sleeve)

        cbm = bmesh.new()
        cuv = cbm.loops.layers.uv.new("UVMap")
        cloth_vw: dict = {}

        def add_cloth_tube(sections, segs: int, fold_amp: float, gravity_drop: float, is_shirt: bool = False):
            rings = []
            for idx, (y, rx, rz, v_uv, wts, f_scale) in enumerate(sections):
                ring = []
                for s in range(segs):
                    th = (s / float(segs)) * math.tau
                    ct, st = math.cos(th), math.sin(th)
                    # Organic gravity drape (slight sag underneath -Z) + helical wrist-bunching folds!
                    sag = -gravity_drop * max(0.0, -st) * (1.0 if idx < len(sections) - 2 else 0.4)
                    w1 = math.sin(th * 3.0 + y * 32.0) * 0.55
                    w2 = math.cos(th * 5.0 - y * 48.0 + 0.9) * 0.30
                    w3 = math.sin(th * 2.0 + y * 19.0 + 1.4) * 0.45
                    fold = (w1 + w2 + w3) * fold_amp * f_scale
                    # Shirt cuff overlap placket step along outer pinky side (-X, th ~ pi)
                    placket = 0.0024 * math.exp(-((th - math.pi) / 0.24) ** 2) if is_shirt and idx >= 1 else 0.0
                    px = ct * (rx + fold + placket)
                    pz = st * (rz + fold * 0.85) + sag - 0.004 * (abs(y) / 0.26)
                    v = cbm.verts.new(Vector((px, y, pz)))
                    cloth_vw[v] = wts
                    ring.append(v)
                rings.append((ring, v_uv))
            for i in range(len(rings) - 1):
                r0, v0 = rings[i]
                r1, v1 = rings[i + 1]
                for s in range(segs):
                    sn = (s + 1) % segs
                    f = cbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                    f.material_index = 0
                    f.smooth = True
                    u0, u1 = s / float(segs), (s + 1) / float(segs)
                    for lp, uv in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                        lp[cuv].uv = uv

        # 1) Dark cotton-twill windbreaker jacket sleeve with true turned-in hollow cuff edge!
        jacket_sections = [
            (-0.275, 0.056, 0.050, 0.02, [("Minh_Forearm", 1.0)], 0.50),
            (-0.225, 0.054, 0.048, 0.14, [("Minh_Forearm", 1.0)], 0.85),
            (-0.175, 0.051, 0.045, 0.27, [("Minh_Forearm", 0.96), ("Minh_ForearmTwist", 0.04)], 1.05),
            (-0.130, 0.049, 0.043, 0.39, [("Minh_Forearm", 0.84), ("Minh_ForearmTwist", 0.16)], 1.20),
            (-0.095, 0.048, 0.042, 0.49, [("Minh_Forearm", 0.62), ("Minh_ForearmTwist", 0.38)], 1.35),  # cuff bunching!
            (-0.068, 0.046, 0.040, 0.58, [("Minh_Forearm", 0.42), ("Minh_ForearmTwist", 0.58)], 0.95),
            (-0.050, 0.045, 0.039, 0.65, [("Minh_Forearm", 0.30), ("Minh_ForearmTwist", 0.70)], 0.45),  # outer cuff lip
            (-0.048, 0.043, 0.037, 0.67, [("Minh_Forearm", 0.30), ("Minh_ForearmTwist", 0.70)], 0.25),  # rounded cuff bevel
            (-0.050, 0.040, 0.034, 0.70, [("Minh_Forearm", 0.30), ("Minh_ForearmTwist", 0.70)], 0.15),  # inner turned hem!
            (-0.078, 0.039, 0.033, 0.72, [("Minh_Forearm", 0.48), ("Minh_ForearmTwist", 0.52)], 0.10),  # deep shadowed cuff interior!
        ]
        add_cloth_tube(jacket_sections, segs=32, fold_amp=0.0028, gravity_drop=0.0055, is_shirt=False)

        # 2) Layered pale-gray hospital-duty cotton poplin shirt under-cuff emerging cleanly from INSIDE jacket sleeve!
        shirt_sections = [
            (-0.066, 0.0375, 0.0305, 0.75, [("Minh_ForearmTwist", 0.88), ("Minh_Hand", 0.12)], 0.25),
            (-0.046, 0.0378, 0.0308, 0.83, [("Minh_ForearmTwist", 0.78), ("Minh_Hand", 0.22)], 0.55),
            (-0.026, 0.0365, 0.0295, 0.95, [("Minh_ForearmTwist", 0.62), ("Minh_Hand", 0.38)], 0.38),  # crisp cuff edge
            (-0.024, 0.0348, 0.0278, 0.98, [("Minh_ForearmTwist", 0.60), ("Minh_Hand", 0.40)], 0.18),  # beveled hem
            (-0.038, 0.0332, 0.0260, 0.71, [("Minh_ForearmTwist", 0.72), ("Minh_Hand", 0.28)], 0.10),  # inner cuff return
        ]
        add_cloth_tube(shirt_sections, segs=32, fold_amp=0.0011, gravity_drop=0.0018, is_shirt=True)

        # 3) Tiny sculpted 3D horn cuff button sewn onto outer ulnar side (-X) of pale shirt cuff!
        btn_center = Vector((-0.0382, -0.035, 0.001))
        btn_segs = 14
        btn_r = 0.0046
        btn_t = 0.0016
        b_front, b_back = [], []
        for s in range(btn_segs):
            th = (s / float(btn_segs)) * math.tau
            p_y = btn_center.y + math.cos(th) * btn_r
            p_z = btn_center.z + math.sin(th) * btn_r
            vf = cbm.verts.new(Vector((btn_center.x - btn_t, p_y, p_z)))
            vb = cbm.verts.new(Vector((btn_center.x + btn_t * 0.4, p_y, p_z)))
            cloth_vw[vf] = [("Minh_ForearmTwist", 0.70), ("Minh_Hand", 0.30)]
            cloth_vw[vb] = [("Minh_ForearmTwist", 0.70), ("Minh_Hand", 0.30)]
            b_front.append(vf)
            b_back.append(vb)
        bf_c = cbm.verts.new(Vector((btn_center.x - btn_t * 1.15, btn_center.y, btn_center.z)))
        cloth_vw[bf_c] = [("Minh_ForearmTwist", 0.70), ("Minh_Hand", 0.30)]
        for s in range(btn_segs):
            sn = (s + 1) % btn_segs
            f1 = cbm.faces.new((b_front[s], b_front[sn], b_back[sn], b_back[s]))
            f2 = cbm.faces.new((bf_c, b_front[sn], b_front[s]))
            for ff in (f1, f2):
                ff.material_index = 0
                ff.smooth = True
                for lp in ff.loops:
                    lp[cuv].uv = (0.12, 0.12)  # dark horn charcoal region

        bmesh.ops.recalc_face_normals(cbm, faces=cbm.faces[:])
        cbm.verts.ensure_lookup_table()
        cloth_idx_wts = {v.index: cloth_vw[v] for v in cbm.verts if v in cloth_vw}
        cbm.to_mesh(cloth_mesh)
        cbm.free()
        cloth_mesh.update()

        cvg = {bname: cloth_obj.vertex_groups.new(name=bname) for bname, *_ in bones_spec}
        for vidx, wlist in cloth_idx_wts.items():
            for bn, w in wlist:
                cvg[bn].add([vidx], w, "REPLACE")

        # Mirror Skin + Nails + Cloth cleanly across X ONLY when building the Left Hand (sx < 0)!
        parts_to_join = [skin_obj, nail_obj, cloth_obj]
        if is_left:
            for obj in parts_to_join:
                for v in obj.data.vertices:
                    v.co.x = -v.co.x
                mbm = bmesh.new()
                mbm.from_mesh(obj.data)
                bmesh.ops.recalc_face_normals(mbm, faces=mbm.faces[:])
                mbm.to_mesh(obj.data)
                mbm.free()
                obj.data.update()

            # -----------------------------------------------------------------
            # PART D (LEFT WRIST ONLY): AUTHENTIC 1990s/2005 VINTAGE STEEL & LEATHER DRESS WRISTWATCH!
            # Nestled naturally right at Minh's left wrist (-0.015m), peeking half-under his pale shirt cuff!
            # -----------------------------------------------------------------
            watch_mesh = bpy.data.meshes.new("MinhWatch_Mesh")
            watch_obj = bpy.data.objects.new("MinhWatch", watch_mesh)
            bpy.context.collection.objects.link(watch_obj)
            watch_obj.data.materials.append(mat_watch_steel)    # 0
            watch_obj.data.materials.append(mat_watch_leather)  # 1
            watch_obj.data.materials.append(mat_watch_dial)     # 2

            wbm = bmesh.new()
            wuv = wbm.loops.layers.uv.new("UVMap")
            w_cy = -0.0145  # wrist axis position (just distal of shirt cuff lip at -0.024!)

            # 1) Anatomical dark brown leather watch strap wrapping snugly around wrist (rx=0.0325, rz=0.0235)
            strap_segs = 30
            strap_w = 0.0085  # half-width = 17 mm strap
            strap_t = 0.0028
            s_out_a, s_out_b, s_in_a, s_in_b = [], [], [], []
            for s in range(strap_segs):
                th = (s / float(strap_segs)) * math.tau
                ct, st = math.cos(th), math.sin(th)
                rx_i, rz_i = 0.0308, 0.0212
                rx_o, rz_o = rx_i + strap_t, rz_i + strap_t
                s_in_a.append(wbm.verts.new(Vector((ct * rx_i, w_cy - strap_w, st * rz_i))))
                s_in_b.append(wbm.verts.new(Vector((ct * rx_i, w_cy + strap_w, st * rz_i))))
                s_out_a.append(wbm.verts.new(Vector((ct * rx_o, w_cy - strap_w, st * rz_o))))
                s_out_b.append(wbm.verts.new(Vector((ct * rx_o, w_cy + strap_w, st * rz_o))))
            for s in range(strap_segs):
                sn = (s + 1) % strap_segs
                for quad in (
                    (s_out_a[s], s_out_a[sn], s_out_b[sn], s_out_b[s]),
                    (s_in_b[s], s_in_b[sn], s_in_a[sn], s_in_a[s]),
                    (s_in_a[s], s_in_a[sn], s_out_a[sn], s_out_a[s]),
                    (s_out_b[s], s_out_b[sn], s_in_b[sn], s_in_b[s]),
                ):
                    f = wbm.faces.new(quad)
                    f.material_index = 1
                    f.smooth = True
                    for lp in f.loops:
                        lp[wuv].uv = (s / float(strap_segs), 0.5)

            # 2) Brushed stainless-steel round watch case + stepped bezel sitting flush on dorsal wrist (+Z)
            case_c = Vector((0.001, w_cy, 0.0222))
            case_profile = [
                (0.0000, 0.0155, 0),
                (0.0018, 0.0176, 0),
                (0.0046, 0.0178, 0),
                (0.0062, 0.0168, 0),  # tapered bezel shoulder
                (0.0072, 0.0152, 0),  # top bezel rim
                (0.0064, 0.0144, 2),  # recessed dark charcoal dial!
            ]
            c_segs = 28
            c_rings = []
            for cz, cr, _ in case_profile:
                ring = []
                for s in range(c_segs):
                    th = (s / float(c_segs)) * math.tau
                    ring.append(wbm.verts.new(case_c + Vector((math.cos(th) * cr, math.sin(th) * cr, cz))))
                c_rings.append(ring)
            for i in range(len(case_profile) - 1):
                r0, r1 = c_rings[i], c_rings[i + 1]
                midx = case_profile[i][2]
                for s in range(c_segs):
                    sn = (s + 1) % c_segs
                    f = wbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                    f.material_index = midx
                    f.smooth = True
                    for lp in f.loops:
                        lp[wuv].uv = (s / float(c_segs), i / 5.0)
            # Dark dial face cap
            dial_center_v = wbm.verts.new(case_c + Vector((0.0, 0.0, 0.0064)))
            for s in range(c_segs):
                sn = (s + 1) % c_segs
                f = wbm.faces.new((dial_center_v, c_rings[-1][s], c_rings[-1][sn]))
                f.material_index = 2
                f.smooth = False
                for lp in f.loops:
                    lp[wuv].uv = (0.5, 0.5)

            # 3) Tiny gleaming steel watch hands (showing ~11:50 canon pre-anomaly time) + ribbed steel crown knob!
            def add_watch_bar(p0: Vector, p1: Vector, hw: float, hh: float, mat_idx: int):
                d = (p1 - p0).normalized()
                sd = Vector((-d.y, d.x, 0.0)) * hw
                hz = Vector((0.0, 0.0, hh))
                vs = [
                    wbm.verts.new(p0 - sd), wbm.verts.new(p0 + sd),
                    wbm.verts.new(p1 + sd), wbm.verts.new(p1 - sd),
                    wbm.verts.new(p0 - sd + hz), wbm.verts.new(p0 + sd + hz),
                    wbm.verts.new(p1 + sd + hz), wbm.verts.new(p1 - sd + hz),
                ]
                for q in ((0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)):
                    f = wbm.faces.new(tuple(vs[k] for k in q))
                    f.material_index = mat_idx
                    f.smooth = False

            dial_z = case_c + Vector((0.0, 0.0, 0.0067))
            # Hour hand (~11:50) & Minute hand (~50 min)
            add_watch_bar(dial_z, dial_z + Vector((-0.0022, 0.0082, 0.0)), 0.00055, 0.0004, 0)
            add_watch_bar(dial_z, dial_z + Vector((-0.0095, 0.0062, 0.0)), 0.00038, 0.00045, 0)
            # 4 cardinal hour ticks (12, 3, 6, 9)
            for ang in (0.0, math.pi * 0.5, math.pi, math.pi * 1.5):
                dx_a, dy_a = math.cos(ang), math.sin(ang)
                add_watch_bar(dial_z + Vector((dx_a * 0.0108, dy_a * 0.0108, 0.0)),
                              dial_z + Vector((dx_a * 0.0135, dy_a * 0.0135, 0.0)), 0.00042, 0.00035, 0)
            # Winding crown knob on +Y (hand-facing) side of case
            crown_c = case_c + Vector((0.0, 0.0185, 0.0036))
            add_watch_bar(crown_c + Vector((0.0, -0.0015, -0.0015)), crown_c + Vector((0.0, 0.0024, -0.0015)), 0.0018, 0.0030, 0)

            bmesh.ops.recalc_face_normals(wbm, faces=wbm.faces[:])
            wbm.to_mesh(watch_mesh)
            wbm.free()
            watch_mesh.update()

            wvg = {bname: watch_obj.vertex_groups.new(name=bname) for bname, *_ in bones_spec}
            all_w = list(range(len(watch_mesh.vertices)))
            wvg["Minh_ForearmTwist"].add(all_w, 0.65, "REPLACE")
            wvg["Minh_Hand"].add(all_w, 0.35, "REPLACE")
            parts_to_join.append(watch_obj)

        # Join all rigged parts cleanly into single hero SkinnedMeshRenderer ("MinhHand_FP")!
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts_to_join:
            o.select_set(True)
        bpy.context.view_layer.objects.active = skin_obj
        bpy.ops.object.join()
        hand_obj = skin_obj
        hand_obj.name = "MinhHand_FP"
        hand_obj.data.name = "MinhHand_FP_Mesh"

        # Triangulate cleanly for deterministic Unity tangent-space & MikkTSpace normal baking
        tbm = bmesh.new()
        tbm.from_mesh(hand_obj.data)
        bmesh.ops.triangulate(tbm, faces=tbm.faces[:])
        tbm.to_mesh(hand_obj.data)
        tbm.free()
        hand_obj.data.update()

        hand_obj.parent = arm_obj
        arm_mod = hand_obj.modifiers.new(name="Armature", type="ARMATURE")
        arm_mod.object = arm_obj

        export_fbx([arm_obj, hand_obj], arm_obj, blend_name, fbx_name, has_armature=True)
        print(f"[BLENDER] Exported AAA {fbx_name} ({len(hand_obj.data.polygons)} tris, {len(bones_spec)} bones, materials={len(hand_obj.data.materials)})")

    build_minh_hand(+1.0, "CTCC_CHR_MinhHand_FP.blend", "CTCC_CHR_MinhHand_FP.fbx")
    build_minh_hand(-1.0, "CTCC_CHR_MinhHand_Left_FP.blend", "CTCC_CHR_MinhHand_Left_FP.fbx")

    # =========================================================================
    # 2) CTCC_PROP_BallpointPen.fbx — 2005 Vietnamese Hospital Ballpoint Pen
    # =========================================================================
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_barrel = make_mat("PenBarrel", (0.075, 0.125, 0.220, 1.0), 0.04, 0.28)
    m_brass = make_mat("PenBrass", (0.76, 0.62, 0.36, 1.0), 0.88, 0.24)
    m_steel = make_mat("PenSteelTip", (0.78, 0.80, 0.82, 1.0), 0.94, 0.20)

    pen_mesh = bpy.data.meshes.new("CTCC_PROP_BallpointPen_Mesh")
    pen_obj = bpy.data.objects.new("CTCC_PROP_BallpointPen", pen_mesh)
    bpy.context.collection.objects.link(pen_obj)
    for m in (m_barrel, m_brass, m_steel):
        pen_obj.data.materials.append(m)

    pbm = bmesh.new()
    puv = pbm.loops.layers.uv.new("UVMap")

    def add_lathe_y(profile: list[tuple[float, float, int]], segs: int = 16) -> None:
        rings = []
        for y, r, _ in profile:
            ring = []
            for s in range(segs):
                th = (s / float(segs)) * math.tau
                ring.append(pbm.verts.new(Vector((math.cos(th) * r, y, math.sin(th) * r))))
            rings.append((ring, y))
        for i in range(len(profile) - 1):
            r0, y0 = rings[i]
            r1, y1 = rings[i + 1]
            midx = profile[i][2]
            for s in range(segs):
                sn = (s + 1) % segs
                f = pbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = midx
                f.smooth = True
                for lp, uv in zip(f.loops, ((s / segs, y0 * 7.0), ((s + 1) / segs, y0 * 7.0), ((s + 1) / segs, y1 * 7.0), (s / segs, y1 * 7.0))):
                    lp[puv].uv = uv
        for idx_end, flip in ((0, True), (-1, False)):
            r, y = rings[idx_end]
            cv = pbm.verts.new(Vector((0.0, y, 0.0)))
            for s in range(segs):
                sn = (s + 1) % segs
                f = pbm.faces.new((cv, r[sn], r[s]) if flip else (cv, r[s], r[sn]))
                f.material_index = profile[idx_end][2]
                f.smooth = True

    pen_profile = [
        (0.0000, 0.00055, 2), (0.0012, 0.00090, 2), (0.0065, 0.00125, 2), (0.0095, 0.00150, 2),
        (0.0098, 0.00165, 1), (0.0235, 0.00415, 1), (0.0260, 0.00440, 1),
        (0.0264, 0.00445, 0), (0.0320, 0.00462, 0), (0.0335, 0.00438, 0), (0.0355, 0.00465, 0),
        (0.0370, 0.00440, 0), (0.0390, 0.00466, 0), (0.0405, 0.00442, 0), (0.0425, 0.00465, 0), (0.0560, 0.00460, 0),
        (0.0564, 0.00478, 1), (0.0600, 0.00478, 1),
        (0.0604, 0.00458, 0), (0.1280, 0.00432, 0),
        (0.1284, 0.00450, 1), (0.1340, 0.00435, 1),
        (0.1345, 0.00290, 2), (0.1415, 0.00275, 2), (0.1422, 0.00210, 2),
    ]
    add_lathe_y(pen_profile, segs=16)

    clip_pts = [
        (0.132, 0.0044, 0.0020), (0.131, 0.0066, 0.0019), (0.124, 0.0068, 0.0018),
        (0.092, 0.0062, 0.0014), (0.084, 0.0052, 0.0013), (0.082, 0.0059, 0.0011),
    ]
    c_rings = []
    for cy, cz, cw in clip_pts:
        t = 0.00075
        ring = [
            pbm.verts.new(Vector((-cw, cy, cz - t))), pbm.verts.new(Vector((cw, cy, cz - t))),
            pbm.verts.new(Vector((cw, cy, cz + t))), pbm.verts.new(Vector((-cw, cy, cz + t))),
        ]
        c_rings.append(ring)
    for i in range(len(c_rings) - 1):
        a, b = c_rings[i], c_rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            f = pbm.faces.new((a[k], a[kn], b[kn], b[k]))
            f.material_index = 1
            f.smooth = False
    pbm.faces.new(c_rings[0][::-1]).material_index = 1
    pbm.faces.new(c_rings[-1]).material_index = 1

    bmesh.ops.recalc_face_normals(pbm, faces=pbm.faces[:])
    bmesh.ops.triangulate(pbm, faces=pbm.faces[:])
    pbm.to_mesh(pen_mesh)
    pbm.free()
    pen_mesh.update()
    export_fbx([pen_obj], pen_obj, "CTCC_PROP_BallpointPen.blend", "CTCC_PROP_BallpointPen.fbx", has_armature=False)
    print(f"[BLENDER] Exported CTCC_PROP_BallpointPen.fbx ({len(pen_mesh.polygons)} tris)")

    # =========================================================================
    # 3) CTCC_PROP_RubberStamp.fbx — Vintage Hospital Turned-Wood Rubber Stamp
    # =========================================================================
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_wood = make_mat("StampWood", (0.28, 0.14, 0.075, 1.0), 0.0, 0.34)
    m_sbrass = make_mat("StampBrass", (0.72, 0.56, 0.30, 1.0), 0.86, 0.28)
    m_rubber = make_mat("StampRubber", (0.44, 0.085, 0.080, 1.0), 0.0, 0.52)

    st_mesh = bpy.data.meshes.new("CTCC_PROP_RubberStamp_Mesh")
    st_obj = bpy.data.objects.new("CTCC_PROP_RubberStamp", st_mesh)
    bpy.context.collection.objects.link(st_obj)
    for m in (m_wood, m_sbrass, m_rubber):
        st_obj.data.materials.append(m)

    sbm = bmesh.new()
    suv = sbm.loops.layers.uv.new("UVMap")

    def add_box_part(sx_b: float, sy_b: float, z0: float, z1: float, bevel: float, mat_idx: int) -> None:
        ret = bmesh.ops.create_cube(sbm, size=1.0)
        verts = ret["verts"]
        for v in verts:
            v.co.x *= sx_b
            v.co.y *= sy_b
            v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
        faces = list({f for v in verts for f in v.link_faces})
        edges = list({e for f in faces for e in f.edges})
        if bevel > 0.0:
            bmesh.ops.bevel(sbm, geom=edges, offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
        for f in sbm.faces:
            if all(v.co.z >= z0 - 1e-4 and v.co.z <= z1 + 1e-4 for v in f.verts):
                f.material_index = mat_idx
                f.smooth = False

    add_box_part(0.048, 0.024, 0.000, 0.0055, 0.0009, 2)
    add_box_part(0.052, 0.028, 0.0055, 0.0185, 0.0022, 0)

    handle_profile = [
        (0.0180, 0.0108, 1), (0.0225, 0.0102, 1), (0.0240, 0.0085, 1),
        (0.0250, 0.0080, 0), (0.0360, 0.0068, 0), (0.0480, 0.0082, 0),
        (0.0600, 0.0132, 0), (0.0720, 0.0156, 0), (0.0805, 0.0144, 0),
        (0.0858, 0.0102, 0), (0.0880, 0.0045, 0),
    ]
    segs = 18
    hrings = []
    for hz, hr, _ in handle_profile:
        ring = []
        for s in range(segs):
            th = (s / float(segs)) * math.tau
            ring.append(sbm.verts.new(Vector((math.cos(th) * hr, math.sin(th) * hr, hz))))
        hrings.append((ring, hz))
    for i in range(len(handle_profile) - 1):
        r0, _ = hrings[i]
        r1, _ = hrings[i + 1]
        midx = handle_profile[i][2]
        for s in range(segs):
            sn = (s + 1) % segs
            f = sbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = midx
            f.smooth = True
    r_top, z_top = hrings[-1]
    cv_top = sbm.verts.new(Vector((0.0, 0.0, z_top + 0.0012)))
    for s in range(segs):
        sn = (s + 1) % segs
        f = sbm.faces.new((cv_top, r_top[s], r_top[sn]))
        f.material_index = 0
        f.smooth = True

    for f in sbm.faces:
        for lp in f.loops:
            co = lp.vert.co
            lp[suv].uv = (co.x * 14.0 + 0.5, co.z * 11.0 + co.y * 8.0)

    bmesh.ops.recalc_face_normals(sbm, faces=sbm.faces[:])
    bmesh.ops.triangulate(sbm, faces=sbm.faces[:])
    sbm.to_mesh(st_mesh)
    sbm.free()
    st_mesh.update()
    export_fbx([st_obj], st_obj, "CTCC_PROP_RubberStamp.blend", "CTCC_PROP_RubberStamp.fbx", has_armature=False)
    print(f"[BLENDER] Exported CTCC_PROP_RubberStamp.fbx ({len(st_mesh.polygons)} tris)")


if __name__ == "__main__":
    if "--textures-only" in sys.argv:
        generate_textures()
    else:
        try:
            import bpy  # noqa: F401
            build_all_blender_assets()
        except ImportError:
            generate_textures()
