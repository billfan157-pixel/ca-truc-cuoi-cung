"""Build True AAA First-Person Articulated Digital-Human Arms & Hands for Minh
(DEC-V48-MINH-HANDS-AAA-01 · MPFB 2.0.18 + MakeHuman CC0-1.0 + AR03 Original Cloth & Watch).

Replaces the legacy procedural tube hands with genuine artist-sculpted Vietnamese adult male
anatomy extracted directly from MPFB2 `hm08` (SubD Level 1 -> ~15k tris/arm):
  1) Dedicated Packed 2048x2048 MinhHandSkin_{Color,Normal,Mask}.png (ZERO wasted torso/head/feet!
     5.33x-25x higher close-up texel density than full-body UV):
     - Cropped & packed directly from MakeHuman CC0 `middleage_lightskinned_male_diffuse2.png`
       + `mpfb_fingernails.jpg` + `sss.png`
     - Calibrated warm 33yo Vietnamese male complexion (sun-warmed olive-tan dorsum vs lighter
       rose-warm palms, subtle branching bluish-olive dorsal veins, hemoglobin knuckle & tip blush,
       crisp recessed cuticle AO + keratin nail lunula/free edge, fine dermal pores & forearm hair!)
  2) Dedicated 2048x2048 MinhSleeve_{Color,Normal,Mask}.png:
     - Moody dark charcoal-navy 2/2 diagonal cotton-twill clinical field jacket + double topstitching
       + deep inner cuff shadow + muted warm-ivory woven cotton poplin shirt under-cuff!
  3) CTCC_CHR_MinhHand_FP.fbx (Right Arm, 20 bones) & CTCC_CHR_MinhHand_Left_FP.fbx (Left Arm, 20 bones):
     - True anatomical MPFB2 `hm08` hands & forearms + 3D anatomical sculpt pass (4 dorsal extensor
       tendons, inter-metacarpal valleys, MCP/PIP/DIP bony knuckles, ulnar styloid process,
       anatomical snuffbox tendon ridge, subtle bifurcating dorsal venous arch!)
     - Strictly det=+1 rigid orthonormal alignment to canonical FP space:
         Wrist=(0,0,0), Fingers=+Y, Dorsum=+Z
         Right hand: Thumb=-X, Pinky=+X  -> in Unity (after 180Y): Thumb=-X (inward), Pinky=+X (outward)!
         Left hand:  Thumb=+X, Pinky=-X  -> in Unity (after 180Y): Thumb=+X (inward), Pinky=-X (outward)!
     - Real MPFB2 `mixamo_unity` anatomical weights remapped cleanly to:
         Minh_Forearm, Minh_ForearmTwist (50/50 radius-ulna pronation twist!), Minh_Hand,
         Minh_Thumb1..3, Minh_Index1..3, Minh_Middle1..3, Minh_Ring1..3, Minh_Pinky1..3,
         Minh_PenSocket, Minh_StampSocket
     - Body-fitted layered creased jacket sleeve + crisp cotton poplin under-cuff (strict monotonic
       clearance -> ZERO self-intersection!) + sculpted 4-hole horn cuff button
     - Left Wrist Hero Prop: vintage 1990s/2005 Vietnamese doctor brushed-steel mechanical dress
       watch (4 tapered curved lugs, chamfered stepped bezel, recessed obsidian-navy dial, 12 raised
       steel indices, hands at 03:14, knurled 3-o'clock crown, stitched espresso leather strap +
       palmar steel pin buckle & dual keepers)!

Usage:
  1) Bake 2048x2048 packed MinhHandSkin_* & MinhSleeve_* PBR maps (system Python 3 + Pillow/NumPy):
       py tools/character_pipeline/build_minh_fp_arms.py --textures-only
  2) Build & export FBX + .blend + moody 3200K Cycles QA renders via Blender 4.5 LTS:
       "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python tools/character_pipeline/build_minh_fp_arms.py
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(ROOT / "tools"))

TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
SRC_TEX_DIR = ROOT / "ArtSource" / "Characters" / "Textures"
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
BLEND_DIR = ROOT / "ArtSource" / "Blender"
QA_OUT = ROOT / "output" / "an01-v48"

# Exact packed UV mapping from full-body hm08 UV space -> dedicated 2048x2048 FP Hand+Forearm Atlas
# Format: (u_src_min, u_src_max, v_src_min, v_src_max) -> (u_dst_min, u_dst_max, v_dst_min, v_dst_max)
PACK_REGIONS = {
    "R_HAND": ((0.354, 0.562, 0.004, 0.212), (0.015, 0.495, 0.015, 0.495)),  # 983x983 px (5.33x pixel density!)
    "L_HAND": ((0.562, 0.770, 0.004, 0.212), (0.505, 0.985, 0.015, 0.495)),  # 983x983 px (5.33x pixel density!)
    "R_FORE": ((0.004, 0.052, 0.785, 0.875), (0.020, 0.260, 0.525, 0.975)),  # 491x921 px (25.0x pixel density!)
    "L_FORE": ((0.710, 0.758, 0.785, 0.875), (0.520, 0.760, 0.525, 0.975)),  # 491x921 px (25.0x pixel density!)
}


def remap_uv_to_packed(u: float, v: float, is_left: bool) -> tuple[float, float]:
    """Deterministic affine UV remap from hm08 full-body UV -> packed 2048x2048 MinhHandSkin atlas."""
    if v < 0.40:
        key = "L_HAND" if is_left else "R_HAND"
    else:
        key = "L_FORE" if is_left else "R_FORE"
    (su0, su1, sv0, sv1), (du0, du1, dv0, dv1) = PACK_REGIONS[key]
    tu = max(0.0, min(1.0, (u - su0) / (su1 - su0)))
    tv = max(0.0, min(1.0, (v - sv0) / (sv1 - sv0)))
    return du0 + tu * (du1 - du0), dv0 + tv * (dv1 - dv0)


def bake_minh_skin_and_sleeve_textures() -> None:
    """Bake dedicated packed 2048x2048 MinhHandSkin_* & MinhSleeve_* PBR maps."""
    import numpy as np
    from PIL import Image, ImageFilter
    import bake_character_textures as BCT
    import bake_surfaces as BS

    TEX_DIR.mkdir(parents=True, exist_ok=True)
    SRC_TEX_DIR.mkdir(parents=True, exist_ok=True)

    src_male = BCT.MPFB_USER / "skins/middleage_asian_male/middleage_lightskinned_male_diffuse2.png"
    src_nails = BCT.MPFB_EXT / "textures/mpfb_fingernails.jpg"
    src_sss = BCT.MPFB_EXT / "textures/sss.png"
    if not src_male.exists():
        raise FileNotFoundError(f"Missing MakeHuman CC0 skin: {src_male}")

    sz = 2048
    img_male = Image.open(src_male).convert("RGB")
    img_nails = Image.open(src_nails).convert("L")
    img_sss = Image.open(src_sss).convert("L")

    # Compute warm base fill from hand skin median so mipmap margins NEVER show dark seams
    raw_arr = np.asarray(img_male, dtype=np.float32) / 255.0
    mw, mh = img_male.size
    sample_patch = raw_arr[int(mh * 0.84):int(mh * 0.90), int(mw * 0.42):int(mw * 0.49)]
    fill_rgb = np.median(sample_patch, axis=(0, 1))

    packed_rgb = np.broadcast_to(fill_rgb, (sz, sz, 3)).copy()
    packed_nails = np.zeros((sz, sz), dtype=np.float32)
    packed_sss = np.full((sz, sz), 0.55, dtype=np.float32)

    def blit_region(src_img: Image.Image, dst_arr: np.ndarray, src_uv, dst_uv, pad_px: int = 8) -> None:
        su0, su1, sv0, sv1 = src_uv
        du0, du1, dv0, dv1 = dst_uv
        sw, sh = src_img.size
        # UV V=0 is bottom of image, V=1 is top -> PIL y = (1 - V) * H
        x0 = max(0, int(round(su0 * sw)))
        x1 = min(sw, int(round(su1 * sw)))
        y0 = max(0, int(round((1.0 - sv1) * sh)))
        y1 = min(sh, int(round((1.0 - sv0) * sh)))
        dx0 = int(round(du0 * sz))
        dx1 = int(round(du1 * sz))
        dy0 = int(round((1.0 - dv1) * sz))
        dy1 = int(round((1.0 - dv0) * sz))
        crop = src_img.crop((x0, y0, x1, y1)).resize((dx1 - dx0, dy1 - dy0), Image.Resampling.LANCZOS)
        arr = np.asarray(crop, dtype=np.float32) / 255.0
        # Edge-bleed padding around island to eliminate mipmap seam bleeding
        px0, px1 = max(0, dx0 - pad_px), min(sz, dx1 + pad_px)
        py0, py1 = max(0, dy0 - pad_px), min(sz, dy1 + pad_px)
        if dst_arr.ndim == 3:
            padded = np.pad(arr, ((dy0 - py0, py1 - dy1), (dx0 - px0, px1 - dx1), (0, 0)), mode="edge")
            dst_arr[py0:py1, px0:px1] = padded
        else:
            padded = np.pad(arr, ((dy0 - py0, py1 - dy1), (dx0 - px0, px1 - dx1)), mode="edge")
            dst_arr[py0:py1, px0:px1] = padded

    for src_uv, dst_uv in PACK_REGIONS.values():
        blit_region(img_male, packed_rgb, src_uv, dst_uv, pad_px=12)
        blit_region(img_nails, packed_nails, src_uv, dst_uv, pad_px=4)
        blit_region(img_sss, packed_sss, src_uv, dst_uv, pad_px=8)

    # Coordinate grid in packed UV space (xx=U [0..1], yy=V [0=bottom..1=top])
    yy_img, xx = np.mgrid[:sz, :sz].astype(np.float32) / float(sz)
    yy = 1.0 - yy_img

    # Multi-scale dermal detail fields (full 2048x2048 high-frequency resolution!)
    rng = np.random.default_rng(4821)

    def fbm_2k(octaves: list[tuple[int, float]]) -> np.ndarray:
        acc = np.zeros((sz, sz), dtype=np.float32)
        tot = 0.0
        for res, wt in octaves:
            n = rng.normal(0.0, 1.0, (res, res)).astype(np.float32)
            im = Image.fromarray(np.clip((n * 0.25 + 0.5) * 255.0, 0, 255).astype(np.uint8), mode="L")
            up = np.asarray(im.resize((sz, sz), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0 - 0.5
            acc += up * wt
            tot += wt
        return acc / max(tot, 1e-5)

    macro = fbm_2k([(16, 0.45), (36, 0.35), (84, 0.20)])
    meso = fbm_2k([(140, 0.55), (280, 0.45)])
    pores = fbm_2k([(420, 0.55), (840, 0.45)])

    # Ultra-fine sub-millimeter epidermal micro-grid (delicate human skin grain — NEVER coarse ripples!)
    grid_a = np.sin((xx * 680.0 + yy * 540.0 + meso * 0.9) * math.tau)
    grid_b = np.sin((xx * 540.0 - yy * 680.0 + meso * 0.9) * math.tau)
    skin_diamond = np.clip(grid_a * grid_b, -1.0, 1.0) * 0.35

    # Authentic 33-year-old Vietnamese male skin calibration:
    # Richer Southeast Asian golden-olive warmth + natural melanin depth (prevents bleached pale/plastic look!)
    col = np.power(np.clip(packed_rgb, 0.005, 1.0), 1.24) * np.array([0.93, 0.84, 0.75], dtype=np.float32)
    col = np.clip(col, 0.02, 0.94)

    # Identify dorsal hand back areas (lower-center of each hand UV island, V_packed in [0.10..0.32])
    # and forearm strips (V_packed >= 0.51)
    r_dors_x = (xx - 0.255) / 0.145
    l_dors_x = (xx - 0.745) / 0.145
    dors_y = (yy - 0.205) / 0.115
    dorsal_mask = np.clip(
        np.exp(-(r_dors_x * r_dors_x + dors_y * dors_y)) + np.exp(-(l_dors_x * l_dors_x + dors_y * dors_y)),
        0.0, 1.0,
    )
    forearm_mask = np.clip((yy - 0.505) / 0.020, 0.0, 1.0)

    # Subtle dorsal melanin sun-tanning + hemoglobin micro-mottling + fine translucent bluish-olive dorsal veins!
    vein_field = 1.0 - np.abs(np.sin((xx * 28.0 + yy * 19.0 + macro * 3.8) * math.pi))
    vein_branch = 1.0 - np.abs(np.sin((xx * 21.0 - yy * 26.0 + macro * 3.2 + 0.9) * math.pi))
    veins = (np.power(np.clip(vein_field, 0.0, 1.0), 18.0) * 0.65 + np.power(np.clip(vein_branch, 0.0, 1.0), 22.0) * 0.50) * (dorsal_mask * 0.85 + forearm_mask * 0.55)
    veins = np.clip(veins, 0.0, 1.0)

    # Subtle sparse dark forearm hair strands (only on forearm UV strip!)
    hair_n = np.sin((xx * 260.0 + meso * 4.5) * math.tau) * np.sin((yy * 58.0 + macro * 3.0) * math.tau)
    forearm_hair = np.clip((hair_n - 0.76) * 4.5, 0.0, 1.0) * forearm_mask * 0.34

    # Slight sun-warmed dorsal contrast & hemoglobin variation
    col[..., 0] = col[..., 0] * (1.0 - dorsal_mask * 0.045) + macro * 0.022 + meso * 0.011 + pores * 0.006
    col[..., 1] = col[..., 1] * (1.0 - dorsal_mask * 0.055) + macro * 0.017 + meso * 0.009 + pores * 0.005
    col[..., 2] = col[..., 2] * (1.0 - dorsal_mask * 0.068) + macro * 0.012 + meso * 0.007 + pores * 0.004

    # Translucent bluish-olive venous shift under warm skin (subtle, realistic — never zombie-blue!)
    col[..., 0] -= veins * 0.048
    col[..., 1] -= veins * 0.014
    col[..., 2] += veins * 0.016

    # Forearm vellus hair subtle darkening
    col[..., 0] -= forearm_hair * 0.14
    col[..., 1] -= forearm_hair * 0.11
    col[..., 2] -= forearm_hair * 0.09

    # Keratin fingernails: crisp recessed cuticle groove + rose-pink translucent bed + subtle ivory free edge!
    nail_m = np.clip((packed_nails - 0.12) / 0.55, 0.0, 1.0)
    nail_dil = np.asarray(
        Image.fromarray((nail_m * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(7)),
        dtype=np.float32,
    ) / 255.0
    nail_erode = np.asarray(
        Image.fromarray((nail_m * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.MinFilter(5)),
        dtype=np.float32,
    ) / 255.0
    cuticle_groove = np.clip(nail_dil - nail_m, 0.0, 1.0)
    nail_rim = np.clip(nail_m - nail_erode, 0.0, 1.0)

    # Darken cuticle crease subtly & tint nail bed healthy rose-ivory (soft natural edge, zero cartoon outline!)
    col *= (1.0 - cuticle_groove[..., None] * 0.14)
    nail_col = np.array([0.75, 0.58, 0.52], dtype=np.float32)
    nail_edge_col = np.array([0.84, 0.78, 0.71], dtype=np.float32)
    col = col * (1.0 - nail_m[..., None] * 0.44) + nail_col * (nail_m[..., None] * 0.44)
    col = col * (1.0 - nail_rim[..., None] * 0.16) + nail_edge_col * (nail_rim[..., None] * 0.16)
    col = np.clip(col, 0.02, 0.94)

    # High-definition photographic + delicate dermal micro-pore normal map
    gray = packed_rgb[..., 0] * 0.299 + packed_rgb[..., 1] * 0.587 + packed_rgb[..., 2] * 0.114
    blur_s = np.asarray(Image.fromarray((gray * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)), dtype=np.float32) / 255.0
    blur_m = np.asarray(Image.fromarray((gray * 255).clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(13)), dtype=np.float32) / 255.0
    photo_hf = (gray - blur_s) * 0.85 + (blur_s - blur_m) * 0.50

    # Match forearm detail scale gently so wrist UV transition is 100% seamless
    fore_scale = 1.0 - forearm_mask * 0.35
    height = (
        (photo_hf * 0.95 + pores * 0.24 * fore_scale + skin_diamond * 0.06 * fore_scale + meso * 0.10 * fore_scale + veins * 0.24 - cuticle_groove * 0.34) * (1.0 - nail_m * 0.88)
        + nail_m * 0.14
    )
    normal = BS.normal_from_height(height, 1.72)

    # Mask: R=0, G=AO/Cavity, B=SSS thickness, A=Smoothness (skin matte-organic 0.28..0.38, keratin nails glossy 0.82!)
    cavity = np.clip(-photo_hf * 3.2, 0.0, 0.26)
    ao = np.clip(0.96 - cavity - cuticle_groove * 0.16 - forearm_hair * 0.08, 0.50, 1.0)
    sss = np.clip((0.44 + packed_sss * 0.28 - veins * 0.12) * (1.0 - nail_m * 0.62) + nail_m * 0.18, 0.16, 0.86)
    smooth = np.clip(
        (0.32 + pores * 0.05 - cavity * 0.18 - cuticle_groove * 0.14) * (1.0 - nail_m)
        + (0.82 - cuticle_groove * 0.30) * nail_m,
        0.16, 0.85,
    )
    mask = np.zeros((sz, sz, 4), dtype=np.float32)
    mask[..., 1] = ao
    mask[..., 2] = sss
    mask[..., 3] = smooth

    BCT.save_rgb("MinhHandSkin_Color", col)
    BCT.save_rgb("MinhHandSkin_Normal", normal)
    BCT.save_rgba("MinhHandSkin_Mask", mask)

    # =========================================================================
    # 2) Moody Dark Charcoal-Navy 2/2 Cotton-Twill Jacket + Muted Ivory Cotton Poplin Under-Cuff
    #    V in [0.00..0.67] = Dark charcoal-navy 2/2 cotton twill + organic cuff creases + double topstitching
    #    V in [0.67..0.74] = Shadowed hollow inner cuff fold recess (deep AO!)
    #    V in [0.74..1.00] = Warm muted ivory-grey hospital duty cotton poplin under-cuff
    # =========================================================================
    f_macro = fbm_2k([(12, 0.50), (28, 0.32), (64, 0.18)])
    f_micro = fbm_2k([(192, 0.55), (420, 0.45)])

    inner_recess = np.exp(-(((yy - 0.705) / 0.026) ** 2))
    cuff_split = np.clip((yy - 0.735) / 0.012, 0.0, 1.0)
    twill = (
        np.sin((xx * 340.0 + yy * 340.0) * math.tau) * 0.55
        + np.sin((xx * 170.0 - yy * 170.0) * math.tau) * 0.25
    )
    cloth_folds = np.sin(((yy * 13.0 + np.sin(xx * 3.0 * math.tau) * 0.65) + f_macro * 1.8) * math.tau) * np.clip((yy - 0.15) / 0.20, 0.0, 1.0) * (1.0 - cuff_split)
    stitch1 = np.exp(-(((yy - 0.635) / 0.0030) ** 2)) * (np.sin(xx * 195.0 * math.tau) > 0.15).astype(np.float32)
    stitch2 = np.exp(-(((yy - 0.654) / 0.0030) ** 2)) * (np.sin(xx * 195.0 * math.tau) > 0.15).astype(np.float32)
    stitch = np.clip(stitch1 + stitch2, 0.0, 1.0)

    poplin = np.sin(xx * 460.0 * math.tau) * 0.45 + np.sin(yy * 460.0 * math.tau) * 0.45
    shirt_stitch = np.exp(-(((yy - 0.955) / 0.0026) ** 2)) * (np.sin(xx * 215.0 * math.tau) > 0.18).astype(np.float32)

    # Rich dark charcoal-navy jacket (sRGB ~0.13..0.18 -> moody, never pale light grey!)
    j_r = 0.125 + f_macro * 0.022 + twill * 0.012 + cloth_folds * 0.014 + stitch * 0.055
    j_g = 0.145 + f_macro * 0.024 + twill * 0.012 + cloth_folds * 0.015 + stitch * 0.055
    j_b = 0.170 + f_macro * 0.026 + twill * 0.013 + cloth_folds * 0.016 + stitch * 0.058

    # Warm weathered off-white poplin shirt cuff (sRGB ~0.68..0.72)
    s_r = 0.685 + f_macro * 0.024 + poplin * 0.010 - shirt_stitch * 0.050
    s_g = 0.668 + f_macro * 0.024 + poplin * 0.010 - shirt_stitch * 0.050
    s_b = 0.625 + f_macro * 0.024 + poplin * 0.010 - shirt_stitch * 0.050

    recess_dim = 1.0 - inner_recess * 0.62
    scol = np.stack([
        (j_r * (1.0 - cuff_split) + s_r * cuff_split) * recess_dim,
        (j_g * (1.0 - cuff_split) + s_g * cuff_split) * recess_dim,
        (j_b * (1.0 - cuff_split) + s_b * cuff_split) * recess_dim,
    ], axis=-1)
    BCT.save_rgb("MinhSleeve_Color", np.clip(scol, 0.0, 1.0))

    h_cloth = (
        (twill * 0.24 + cloth_folds * 0.36 + stitch * 0.45 + f_macro * 0.25) * (1.0 - cuff_split)
        + (poplin * 0.15 + shirt_stitch * 0.38 + f_macro * 0.16) * cuff_split
        + f_micro * 0.08
    )
    BCT.save_rgb("MinhSleeve_Normal", BS.normal_from_height(h_cloth, 2.45))

    s_ao = np.clip(0.90 - inner_recess * 0.56 - stitch * 0.22 - shirt_stitch * 0.18 + cloth_folds * 0.10, 0.24, 1.0)
    s_sm = np.clip(0.22 * (1.0 - cuff_split) + 0.15 * cuff_split + twill * 0.03 + f_macro * 0.04, 0.08, 0.34)
    BCT.save_rgba("MinhSleeve_Mask", np.stack([np.zeros_like(s_ao), s_ao, np.zeros_like(s_ao), s_sm], axis=-1))

    print(f"[TEXTURE] Baked packed 2048x2048 MinhHandSkin_* (5.3x-25x denser!) & MinhSleeve_* from CC0 {src_male.name}")


def build_mpfb2_minh_arms() -> None:
    import bmesh
    import bpy
    from mathutils import Matrix, Vector
    import dh_core as DH
    from bl_ext.blender_org.mpfb.services.humanservice import HumanService
    from bl_ext.blender_org.mpfb.services.targetservice import TargetService

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    FBX_DIR.mkdir(parents=True, exist_ok=True)
    QA_OUT.mkdir(parents=True, exist_ok=True)

    if not (TEX_DIR / "MinhHandSkin_Color.png").exists():
        bake_minh_skin_and_sleeve_textures()

    def normalize_arm_weights(mesh_obj, rig_obj, fallback_name: str = "Minh_Forearm") -> None:
        """Cap & normalize deform influences strictly to our 20 MinhHandArmature bones (zero ghost Hips!)."""
        bone_names = {b.name for b in rig_obj.data.bones}
        for vg in list(mesh_obj.vertex_groups):
            if vg.name not in bone_names:
                mesh_obj.vertex_groups.remove(vg)
        groups = {g.index: g for g in mesh_obj.vertex_groups if g.name in bone_names}
        fb = mesh_obj.vertex_groups.get(fallback_name) or mesh_obj.vertex_groups.new(name=fallback_name)
        groups[fb.index] = fb
        for vertex in mesh_obj.data.vertices:
            weights = sorted(
                ((g.weight, g.group) for g in vertex.groups if g.group in groups and g.weight > 1e-5),
                reverse=True,
            )
            if not weights:
                fb.add([vertex.index], 1.0, "REPLACE")
                continue
            kept = weights[:4]
            total = sum(w for w, _ in kept)
            for _, index in weights[4:]:
                groups[index].remove([vertex.index])
            for weight, index in kept:
                groups[index].add([vertex.index], weight / total, "REPLACE")

    def build_one_arm(side: str, blend_name: str, fbx_name: str, render_preview: bool = False) -> None:
        is_left = side == "Left"
        DH.fresh_metric_scene()

        # 1. Create Minh's authentic 33-year-old Vietnamese adult male MPFB2 hm08 digital double (1.73m)
        macro = TargetService.get_default_macro_info_dict()
        macro["gender"] = 1.0
        macro["age"] = 0.56          # ~33yo Vietnamese adult male
        macro["muscle"] = 0.54
        macro["weight"] = 0.44
        macro["proportions"] = 0.52
        macro["height"] = 0.56
        macro["race"] = {"asian": 0.96, "caucasian": 0.04, "african": 0.0}
        human = DH.create_calibrated_human(macro, target_height_m=1.730)
        human.name = f"Minh_Raw_{side}"

        # 2. Attach MPFB2 `mixamo_unity` rig with real artist-painted anatomical finger/hand/forearm weights!
        rig = HumanService.add_builtin_rig(human, "mixamo_unity", import_weights=True)
        rig.name = f"Minh_TempRig_{side}"
        DH.strip_helper_geometry_preserving_shapekeys(human, extra_keep_fn=None)

        # 3. Exact rigid det=+1 orthonormal alignment from MPFB2 arm -> canonical FP space:
        #    Wrist=(0,0,0), Fingers=+Y, Dorsum=+Z, Right: Thumb=-X/Pinky=+X, Left: Thumb=+X/Pinky=-X!
        b_fore = rig.data.bones[f"mixamorig:{side}ForeArm"]
        b_hand = rig.data.bones[f"mixamorig:{side}Hand"]
        b_idx1 = rig.data.bones[f"mixamorig:{side}HandIndex1"]
        b_mid1 = rig.data.bones[f"mixamorig:{side}HandMiddle1"]
        b_pnk1 = rig.data.bones[f"mixamorig:{side}HandPinky1"]
        b_thm1 = rig.data.bones[f"mixamorig:{side}HandThumb1"]

        wrist_pos = b_hand.head_local.copy()
        e_y = (b_mid1.head_local - wrist_pos).normalized()
        to_thumb_raw = b_idx1.head_local - b_pnk1.head_local
        to_thumb = (to_thumb_raw - e_y * to_thumb_raw.dot(e_y)).normalized()

        e_x = to_thumb if is_left else -to_thumb
        e_z = e_x.cross(e_y).normalized()
        if (b_thm1.head_local - wrist_pos).dot(e_z) > 0.0:
            e_z = -e_z
            e_x = e_y.cross(e_z).normalized()
        else:
            e_x = e_y.cross(e_z).normalized()

        rot_mat = Matrix((
            (e_x.x, e_x.y, e_x.z, 0.0),
            (e_y.x, e_y.y, e_y.z, 0.0),
            (e_z.x, e_z.y, e_z.z, 0.0),
            (0.0,   0.0,   0.0,   1.0),
        ))
        xform = rot_mat @ Matrix.Translation(-wrist_pos)
        det = rot_mat.to_3x3().determinant()
        print(f"[ALIGN {side}] det={det:.3f}")

        # 4. Crop ONLY the target arm + hand cleanly (preserve forearm geometry for fitting sleeves/watch!)
        keep_bones = {
            f"mixamorig:{side}ForeArm",
            f"mixamorig:{side}Hand",
            f"mixamorig:{side}HandThumb1", f"mixamorig:{side}HandThumb2", f"mixamorig:{side}HandThumb3",
            f"mixamorig:{side}HandIndex1", f"mixamorig:{side}HandIndex2", f"mixamorig:{side}HandIndex3",
            f"mixamorig:{side}HandMiddle1", f"mixamorig:{side}HandMiddle2", f"mixamorig:{side}HandMiddle3",
            f"mixamorig:{side}HandRing1", f"mixamorig:{side}HandRing2", f"mixamorig:{side}HandRing3",
            f"mixamorig:{side}HandPinky1", f"mixamorig:{side}HandPinky2", f"mixamorig:{side}HandPinky3",
        }
        keep_vg_indices = {vg.index for vg in human.vertex_groups if vg.name in keep_bones}

        for v in human.data.vertices:
            v.co = xform @ v.co
        human.data.update()

        def crop_mesh_to_arm(obj, y_cut: float) -> None:
            bpy.ops.object.select_all(action="DESELECT")
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
            bpy.ops.object.mode_set(mode="EDIT")
            bm = bmesh.from_edit_mesh(obj.data)
            deform = bm.verts.layers.deform.active
            del_verts = []
            for v in bm.verts:
                w_keep = sum(w for gi, w in v[deform].items() if gi in keep_vg_indices) if deform else 0.0
                if w_keep < 0.15 or v.co.y < y_cut or v.co.x * v.co.x + v.co.z * v.co.z > 0.032:
                    del_verts.append(v)
            bmesh.ops.delete(bm, geom=del_verts, context="VERTS")
            bmesh.update_edit_mesh(obj.data)
            bpy.ops.object.mode_set(mode="OBJECT")

        forearm_ref = human.copy()
        forearm_ref.data = human.data.copy()
        bpy.context.collection.objects.link(forearm_ref)
        crop_mesh_to_arm(forearm_ref, y_cut=-0.265)
        # Keep real MPFB2 forearm skin extending 4.5cm inside sleeve (-0.092m) behind the opaque throat seal!
        crop_mesh_to_arm(human, y_cut=-0.092)

        # Remap ALL skin UVs from full-body hm08 -> dedicated packed 2048x2048 MinhHandSkin atlas!
        uv_layer = human.data.uv_layers.active.data
        for poly in human.data.polygons:
            for li in poly.loop_indices:
                uv = uv_layer[li].uv
                nu, nv = remap_uv_to_packed(uv.x, uv.y, is_left=is_left)
                uv.x = nu
                uv.y = nv
        human.data.update()

        # 5. Build canonical 20-bone MinhHandArmature from exact transformed MPFB2 joint positions!
        bone_rename = {
            f"mixamorig:{side}ForeArm": "Minh_Forearm",
            f"mixamorig:{side}Hand": "Minh_Hand",
            f"mixamorig:{side}HandThumb1": "Minh_Thumb1",
            f"mixamorig:{side}HandThumb2": "Minh_Thumb2",
            f"mixamorig:{side}HandThumb3": "Minh_Thumb3",
            f"mixamorig:{side}HandIndex1": "Minh_Index1",
            f"mixamorig:{side}HandIndex2": "Minh_Index2",
            f"mixamorig:{side}HandIndex3": "Minh_Index3",
            f"mixamorig:{side}HandMiddle1": "Minh_Middle1",
            f"mixamorig:{side}HandMiddle2": "Minh_Middle2",
            f"mixamorig:{side}HandMiddle3": "Minh_Middle3",
            f"mixamorig:{side}HandRing1": "Minh_Ring1",
            f"mixamorig:{side}HandRing2": "Minh_Ring2",
            f"mixamorig:{side}HandRing3": "Minh_Ring3",
            f"mixamorig:{side}HandPinky1": "Minh_Pinky1",
            f"mixamorig:{side}HandPinky2": "Minh_Pinky2",
            f"mixamorig:{side}HandPinky3": "Minh_Pinky3",
        }
        src_joints = {}
        for old_n, new_n in bone_rename.items():
            sb = rig.data.bones[old_n]
            src_joints[new_n] = (xform @ sb.head_local, xform @ sb.tail_local)

        bpy.data.objects.remove(rig, do_unlink=True)

        arm_data = bpy.data.armatures.new("MinhHandArmature")
        arm_obj = bpy.data.objects.new("MinhHandArmature", arm_data)
        bpy.context.collection.objects.link(arm_obj)
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.object.mode_set(mode="EDIT")
        eb = arm_data.edit_bones

        def make_bone(name: str, head: Vector, tail: Vector, parent_name: str | None = None, roll: float = 0.0, deform: bool = True):
            b = eb.new(name)
            b.head = head
            b.tail = tail if (tail - head).length > 1e-4 else head + Vector((0.0, 0.02, 0.0))
            b.roll = roll
            b.use_deform = deform
            if parent_name:
                b.parent = eb[parent_name]
                b.use_connect = False
            return b

        fore_head = Vector((0.0, -0.255, -0.004))
        fore_mid = Vector((0.0, -0.125, -0.002))
        wrist_h = Vector((0.0, 0.0, 0.0))
        hand_t = src_joints["Minh_Middle1"][0]
        make_bone("Minh_Forearm", fore_head, fore_mid, None)
        make_bone("Minh_ForearmTwist", fore_mid, wrist_h, "Minh_Forearm")
        make_bone("Minh_Hand", wrist_h, hand_t, "Minh_ForearmTwist")

        for finger in ("Thumb", "Index", "Middle", "Ring", "Pinky"):
            parent = "Minh_Hand"
            for seg in (1, 2, 3):
                bn = f"Minh_{finger}{seg}"
                bh, bt = src_joints[bn]
                make_bone(bn, bh, bt, parent, roll=0.0, deform=True)
                parent = bn

        idx1_h = src_joints["Minh_Index1"][0]
        thm2_h = src_joints["Minh_Thumb2"][0]
        pen_p = (idx1_h * 0.55 + thm2_h * 0.45) + Vector((0.0, 0.008, -0.012))
        make_bone("Minh_PenSocket", pen_p, pen_p + Vector((0.0, 0.028, -0.010)), "Minh_Hand", deform=False)
        stamp_p = src_joints["Minh_Middle1"][0] + Vector((0.0, 0.010, -0.028))
        make_bone("Minh_StampSocket", stamp_p, stamp_p + Vector((0.0, 0.025, 0.0)), "Minh_Hand", deform=False)
        bpy.ops.object.mode_set(mode="OBJECT")

        # Rename surviving vertex groups & split Forearm weights smoothly onto ForearmTwist!
        for vg in list(human.vertex_groups):
            if vg.name in bone_rename:
                vg.name = bone_rename[vg.name]
            else:
                human.vertex_groups.remove(vg)

        vg_fore = human.vertex_groups.get("Minh_Forearm") or human.vertex_groups.new(name="Minh_Forearm")
        vg_twist = human.vertex_groups.new(name="Minh_ForearmTwist")
        for v in human.data.vertices:
            fw = 0.0
            for g in v.groups:
                if g.group == vg_fore.index:
                    fw = g.weight
                    break
            if fw > 1e-4:
                t_twist = max(0.0, min(1.0, (v.co.y - (-0.20)) / 0.17))
                vg_fore.add([v.index], fw * (1.0 - t_twist), "REPLACE")
                vg_twist.add([v.index], fw * t_twist, "REPLACE")

        # Apply Catmull-Clark SubD Level 1 on the real MPFB2 hand skin -> smooth high-res skin with exact weights & UVs!
        bpy.ops.object.select_all(action="DESELECT")
        human.select_set(True)
        bpy.context.view_layer.objects.active = human
        sub = human.modifiers.new("HandSubD", "SUBSURF")
        sub.levels = 1
        sub.render_levels = 1
        bpy.ops.object.modifier_apply(modifier=sub.name)

        # 5B. TRUE 3D ANATOMICAL SCULPTING PASS on the high-res SubD hand mesh:
        #     Sculpts subtle extensor tendons, MCP/PIP/DIP bony knuckles, ulnar styloid bone,
        #     anatomical snuffbox tendon cord & bifurcating dorsal venous arch directly in 3D!
        def seg_dist_t(p: Vector, a: Vector, b: Vector) -> tuple[float, float]:
            ab = b - a
            l2 = max(ab.length_squared, 1e-8)
            t = max(0.0, min(1.0, (p - a).dot(ab) / l2))
            return (p - (a + ab * t)).length, t

        # Compute vertex normals first for clean outward displacement
        human.data.update()
        ulnar_sign = -1.0 if is_left else 1.0
        wrist_dors = Vector((0.0, -0.008, 0.017))
        mcp_pts = [src_joints[f"Minh_{f}1"][0] for f in ("Index", "Middle", "Ring", "Pinky")]
        pip_pts = [src_joints[f"Minh_{f}2"][0] for f in ("Index", "Middle", "Ring", "Pinky")]
        dip_pts = [src_joints[f"Minh_{f}3"][0] for f in ("Index", "Middle", "Ring", "Pinky")]
        thm_pts = [src_joints["Minh_Thumb1"][0], src_joints["Minh_Thumb2"][0], src_joints["Minh_Thumb3"][0]]

        # Measure dorsal surface Z near wrist ulnar side for ulnar styloid prominence
        wrist_pts = [v.co for v in human.data.vertices if -0.022 < v.co.y < 0.006]
        ulnar_x = ulnar_sign * (max(abs(p.x) for p in wrist_pts) if wrist_pts else 0.028)
        ulnar_styloid = Vector((ulnar_x * 0.88, -0.009, 0.015))

        # Dorsal venous arch control points (natural asymmetric Y-bifurcation across hand dorsum)
        vein_a = Vector((ulnar_sign * 0.006, 0.002, 0.019))
        vein_b = Vector((-ulnar_sign * 0.004, 0.036, 0.019))
        vein_c = Vector((ulnar_sign * 0.016, 0.056, 0.017))
        vein_d = Vector((-ulnar_sign * 0.018, 0.058, 0.017))

        for v in human.data.vertices:
            p = v.co
            n = v.normal
            # Dorsal weighting (smoothly fades off past sides toward palm)
            dors_w = max(0.0, min(1.0, (n.z - 0.15) / 0.55))
            if dors_w <= 0.001:
                continue

            disp = 0.0
            # (a) 4 Extensor digitorum tendons radiating from dorsal wrist -> 4 MCP knuckles + inter-metacarpal valleys!
            best_tendon = 0.0
            for idx_k, kp in enumerate(mcp_pts):
                kp_d = Vector((kp.x, kp.y, kp.z + 0.011))
                w_start = Vector((wrist_dors.x + (kp.x - wrist_dors.x) * 0.22, -0.004, wrist_dors.z))
                d_seg, t_seg = seg_dist_t(Vector((p.x, p.y, kp_d.z)), Vector((w_start.x, w_start.y, kp_d.z)), kp_d)
                env = math.sin(t_seg * math.pi) ** 0.72 if 0.0 < t_seg < 1.0 else 0.0
                ridge = math.exp(-((d_seg / 0.0038) ** 2)) * env * (0.00088 if idx_k < 3 else 0.00068)
                best_tendon = max(best_tendon, ridge)
            # Subtle metacarpal groove depressions between tendons
            if 0.012 < p.y < 0.068:
                valley_env = math.sin(max(0.0, min(1.0, (p.y - 0.012) / 0.056)) * math.pi)
                disp += best_tendon - (0.00034 * valley_env * max(0.0, 1.0 - best_tendon / 0.0005))
            else:
                disp += best_tendon

            # (b) 4 MCP bony knuckle prominences
            for idx_k, kp in enumerate(mcp_pts):
                d_xy = math.hypot(p.x - kp.x, p.y - kp.y)
                disp += math.exp(-((d_xy / 0.0068) ** 2)) * (0.00085 if idx_k < 3 else 0.00065)

            # (c) PIP & DIP finger joint bony flares + subtle transverse knuckle skin-fold swell
            for jp in pip_pts:
                d_xy = math.hypot(p.x - jp.x, p.y - jp.y)
                disp += math.exp(-((d_xy / 0.0052) ** 2)) * 0.00046
            for jp in dip_pts:
                d_xy = math.hypot(p.x - jp.x, p.y - jp.y)
                disp += math.exp(-((d_xy / 0.0044) ** 2)) * 0.00032
            # Thumb IP joint flare
            d_th = math.hypot(p.x - thm_pts[1].x, p.y - thm_pts[1].y)
            disp += math.exp(-((d_th / 0.0056) ** 2)) * 0.00042

            # (d) Ulnar styloid bony wrist bump (iconic male wrist silhouette beside watch!)
            d_uln = (p - ulnar_styloid).length
            disp += math.exp(-((d_uln / 0.0095) ** 2)) * 0.00140

            # (e) Extensor pollicis longus tendon cord (anatomical snuffbox ridge!)
            d_epl, t_epl = seg_dist_t(
                Vector((p.x, p.y, 0.016)),
                Vector((-ulnar_sign * 0.014, -0.005, 0.016)),
                Vector((thm_pts[1].x, thm_pts[1].y, 0.016)),
            )
            if 0.0 < t_epl < 1.0:
                disp += math.exp(-((d_epl / 0.0038) ** 2)) * math.sin(t_epl * math.pi) * 0.00072

            # (f) Subtle dorsal venous arch (catches raking 3200K desk-lamp light realistically!)
            for va, vb in ((vein_a, vein_b), (vein_b, vein_c), (vein_b, vein_d)):
                dv, tv = seg_dist_t(Vector((p.x, p.y, va.z)), va, vb)
                if 0.0 < tv < 1.0:
                    disp += math.exp(-((dv / 0.0024) ** 2)) * math.sin(tv * math.pi) * 0.00036

            if abs(disp) > 1e-6:
                v.co += n * (disp * dors_w)

        human.data.update()
        DH.set_smooth(human)

        # Create PBR materials (Blender linear colors carefully calibrated for Cycles + exact Unity slot names!)
        mat_skin = DH.create_pbr_material(
            "MinhHandSkin", "MinhHandSkin_Color.png", "MinhHandSkin_Normal.png", "MinhHandSkin_Mask.png",
            roughness=0.58, sss_weight=0.36, normal_strength=0.95,
        )
        # Keep Blender Cycles SSS radius anatomically crisp (2.4mm dermal scatter, NOT 12mm waxy blur!)
        bsdf_skin = mat_skin.node_tree.nodes.get("Principled BSDF")
        if bsdf_skin and "Subsurface Scale" in bsdf_skin.inputs:
            bsdf_skin.inputs["Subsurface Scale"].default_value = 0.0024

        mat_sleeve = DH.create_pbr_material(
            "MinhSleeve", "MinhSleeve_Color.png", "MinhSleeve_Normal.png", "MinhSleeve_Mask.png",
            roughness=0.80, normal_strength=0.98,
        )
        # Linear RGB calibrated! (0.60 linear brushed steel, 0.035 espresso leather, 0.008 obsidian-navy dial!)
        mat_watch_steel = DH.create_pbr_material(
            "MinhWatchSteel", base_color=(0.64, 0.66, 0.68, 1.0), roughness=0.22, metallic=0.94,
        )
        mat_watch_leather = DH.create_pbr_material(
            "MinhWatchLeather", base_color=(0.036, 0.015, 0.008, 1.0), roughness=0.56, metallic=0.0,
        )
        mat_watch_dial = DH.create_pbr_material(
            "MinhWatchDial", base_color=(0.009, 0.013, 0.019, 1.0), roughness=0.22, metallic=0.14, coat_weight=0.28,
        )
        DH.assign_material(human, mat_skin)

        # 6. Measure exact MPFB2 forearm cross-sections for zero-clipping layered jacket + shirt cuff + button!
        def measure_arm_ring(y_target: float, half_band: float = 0.012):
            pts = [v.co for v in forearm_ref.data.vertices if abs(v.co.y - y_target) <= half_band]
            if not pts:
                return Vector((0.0, y_target, 0.0)), 0.032, 0.024
            cx = sum(p.x for p in pts) / len(pts)
            cz = sum(p.z for p in pts) / len(pts)
            rx = max(abs(p.x - cx) for p in pts)
            rz = max(abs(p.z - cz) for p in pts)
            return Vector((cx, y_target, cz)), rx, rz

        cloth_mesh = bpy.data.meshes.new("MinhSleeve_Mesh")
        cloth_obj = bpy.data.objects.new("MinhSleeve", cloth_mesh)
        bpy.context.collection.objects.link(cloth_obj)
        cloth_obj.data.materials.append(mat_sleeve)

        cbm = bmesh.new()
        cuv = cbm.loops.layers.uv.new("UVMap")
        cloth_vw: dict = {}

        def add_fitted_sleeve_layer(y_specs, segs: int, fold_amp: float, grav: float, is_shirt: bool = False):
            rings = []
            ulnar_th = math.pi if is_left else 0.0
            for idx, (y, pad_x, pad_z, v_uv, f_scale, grav_scale) in enumerate(y_specs):
                ctr, rx0, rz0 = measure_arm_ring(max(-0.245, min(-0.010, y)))
                rx = rx0 + pad_x
                rz = rz0 + pad_z
                t_twist = max(0.0, min(1.0, (y - (-0.21)) / 0.17))
                wts = [("Minh_Forearm", 1.0 - t_twist), ("Minh_ForearmTwist", t_twist)]
                ring = []
                for s in range(segs):
                    th = (s / float(segs)) * math.tau
                    ct, st = math.cos(th), math.sin(th)
                    sag = -grav * grav_scale * max(0.0, -st)
                    w1 = math.sin(th * 3.0 + y * 36.0) * 0.55
                    w2 = math.cos(th * 5.0 - y * 54.0 + 1.1) * 0.30
                    w3 = math.sin(th * 2.0 + y * 21.0 + 2.0) * 0.42
                    fold = (w1 + w2 + w3) * fold_amp * f_scale
                    d_ang = math.atan2(math.sin(th - ulnar_th), math.cos(th - ulnar_th))
                    placket = 0.0018 * math.exp(-((d_ang / 0.22) ** 2)) if is_shirt and f_scale > 0.15 else 0.0
                    p = Vector((ctr.x + ct * (rx + fold + placket), y, ctr.z + st * (rz + fold * 0.85) + sag))
                    v = cbm.verts.new(p)
                    cloth_vw[v] = wts
                    ring.append(v)
                rings.append((ring, v_uv))
            for i in range(len(rings) - 1):
                r0, v0 = rings[i]
                r1, v1 = rings[i + 1]
                y0_r = y_specs[i][0]
                y1_r = y_specs[i + 1][0]
                r0_pad = y_specs[i][1]
                r1_pad = y_specs[i + 1][1]
                ctr_mid, _, _ = measure_arm_ring(max(-0.245, min(-0.010, 0.5 * (y0_r + y1_r))))
                is_throat = (r0_pad - r1_pad) > 0.0020 and abs(y1_r - y0_r) < 0.010
                is_inner = (y1_r < y0_r - 0.001) and not is_throat
                for s in range(segs):
                    sn = (s + 1) % segs
                    f = cbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                    f.material_index = 0
                    f.smooth = True
                    f.normal_update()
                    fc = f.calc_center_median()
                    radial = Vector((fc.x - ctr_mid.x, 0.0, fc.z - ctr_mid.z))
                    if is_throat:
                        if f.normal.y < 0.0:
                            f.normal_flip()
                    elif is_inner:
                        if f.normal.dot(radial) > 0.0:
                            f.normal_flip()
                    else:
                        if f.normal.dot(radial) < 0.0:
                            f.normal_flip()
                    u0, u1 = s / float(segs), (s + 1) / float(segs)
                    for lp, uv in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                        lp[cuv].uv = uv

        # Dark charcoal-navy 2/2 cotton-twill jacket sleeve (tailored fit + opaque inner cuff seal -> ZERO hollow ring!)
        jacket_specs = [
            (-0.258, 0.0142, 0.0132, 0.02, 0.50, 1.00),
            (-0.210, 0.0138, 0.0128, 0.16, 0.85, 0.95),
            (-0.162, 0.0134, 0.0124, 0.30, 1.05, 0.85),
            (-0.118, 0.0136, 0.0126, 0.43, 1.15, 0.72),
            (-0.084, 0.0138, 0.0128, 0.53, 1.20, 0.55),  # crisp organic wrist-bunching folds!
            (-0.062, 0.0126, 0.0118, 0.61, 0.68, 0.38),
            (-0.048, 0.0118, 0.0110, 0.66, 0.25, 0.25),  # outer double-stitched cuff lip
            (-0.046, 0.0102, 0.0094, 0.68, 0.06, 0.20),  # turned cuff bevel
            (-0.049, 0.0088, 0.0082, 0.70, 0.00, 0.16),  # inner turned hem (strictly outside shirt!)
            (-0.072, 0.0080, 0.0074, 0.71, 0.00, 0.14),  # dark shadowed jacket interior
            (-0.076, 0.0046, 0.0042, 0.71, 0.00, 0.12),  # opaque dark inner jacket throat seal onto shirt!
        ]
        add_fitted_sleeve_layer(jacket_specs, segs=40, fold_amp=0.0022, grav=0.0038, is_shirt=False)

        # Crisp warm-ivory cotton poplin hospital shirt under-cuff peeking 18mm cleanly below jacket cuff!
        # Uses ONE consistent measured cuff envelope + opaque dark inner throat seal onto forearm skin (ZERO see-through!)
        sh_ctr, sh_rx, sh_rz = measure_arm_ring(-0.040, half_band=0.016)
        shirt_rings = []
        ulnar_th = math.pi if is_left else 0.0
        shirt_profile = [
            (-0.068, 0.0054, 0.0050, 0.75, 0.15),
            (-0.048, 0.0058, 0.0054, 0.84, 0.28),
            (-0.030, 0.0056, 0.0052, 0.95, 0.18),  # crisp starched shirt cuff outer edge
            (-0.028, 0.0042, 0.0038, 0.98, 0.06),  # clean 1.8mm rolled hem edge
            (-0.031, 0.0028, 0.0024, 0.71, 0.00),  # inner shadow return strictly inside outer shell!
            (-0.056, 0.0024, 0.0020, 0.71, 0.00),
            (-0.064, -0.0020, -0.0020, 0.71, 0.00),  # opaque dark throat seal tucking cleanly inside forearm skin!
        ]
        s_segs = 40
        for y, px, pz, v_uv, f_sc in shirt_profile:
            t_tw = max(0.0, min(1.0, (y - (-0.21)) / 0.17))
            wts = [("Minh_Forearm", 1.0 - t_tw), ("Minh_ForearmTwist", t_tw)]
            ring = []
            for s in range(s_segs):
                th = (s / float(s_segs)) * math.tau
                ct, st = math.cos(th), math.sin(th)
                fold = math.sin(th * 3.0 + y * 34.0) * 0.0006 * f_sc
                d_ang = math.atan2(math.sin(th - ulnar_th), math.cos(th - ulnar_th))
                placket = 0.0014 * math.exp(-((d_ang / 0.20) ** 2)) if f_sc > 0.12 else 0.0
                v = cbm.verts.new(Vector((sh_ctr.x + ct * (sh_rx + px + fold + placket), y, sh_ctr.z + st * (sh_rz + pz + fold))))
                cloth_vw[v] = wts
                ring.append(v)
            shirt_rings.append((ring, v_uv))
        for i in range(len(shirt_rings) - 1):
            r0, v0 = shirt_rings[i]
            r1, v1 = shirt_rings[i + 1]
            y0_r, p0_r = shirt_profile[i][0], shirt_profile[i][1]
            y1_r, p1_r = shirt_profile[i + 1][0], shirt_profile[i + 1][1]
            is_throat = (p0_r - p1_r) > 0.0025
            is_inner = (y1_r < y0_r - 0.001) and not is_throat
            for s in range(s_segs):
                sn = (s + 1) % s_segs
                f = cbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = 0
                f.smooth = True
                f.normal_update()
                fc = f.calc_center_median()
                radial = Vector((fc.x - sh_ctr.x, 0.0, fc.z - sh_ctr.z))
                if is_throat:
                    if f.normal.y < 0.0:
                        f.normal_flip()
                elif is_inner:
                    if f.normal.dot(radial) > 0.0:
                        f.normal_flip()
                else:
                    if f.normal.dot(radial) < 0.0:
                        f.normal_flip()
                u0, u1 = s / float(s_segs), (s + 1) / float(s_segs)
                for lp, uv in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                    lp[cuv].uv = uv

        # Sculpted 4-hole horn cuff button on outer ulnar edge of shirt cuff!
        c_btn, rx_b, _ = measure_arm_ring(-0.038)
        btn_c = Vector((c_btn.x + ulnar_sign * (rx_b + 0.0068), -0.038, c_btn.z + 0.001))
        btn_r, btn_t, btn_segs = 0.0042, 0.0014, 16
        bf, bb = [], []
        for s in range(btn_segs):
            th = (s / float(btn_segs)) * math.tau
            py = btn_c.y + math.cos(th) * btn_r
            pz = btn_c.z + math.sin(th) * btn_r
            vf = cbm.verts.new(Vector((btn_c.x + ulnar_sign * btn_t, py, pz)))
            vb = cbm.verts.new(Vector((btn_c.x - ulnar_sign * btn_t * 0.4, py, pz)))
            cloth_vw[vf] = [("Minh_ForearmTwist", 0.78), ("Minh_Hand", 0.22)]
            cloth_vw[vb] = [("Minh_ForearmTwist", 0.78), ("Minh_Hand", 0.22)]
            bf.append(vf)
            bb.append(vb)
        bfc = cbm.verts.new(Vector((btn_c.x + ulnar_sign * btn_t * 1.15, btn_c.y, btn_c.z)))
        cloth_vw[bfc] = [("Minh_ForearmTwist", 0.78), ("Minh_Hand", 0.22)]
        for s in range(btn_segs):
            sn = (s + 1) % btn_segs
            for q in ((bf[s], bf[sn], bb[sn], bb[s]), (bfc, bf[s], bf[sn])):
                f = cbm.faces.new(q)
                f.material_index = 0
                f.smooth = True
                f.normal_update()
                if f.normal.dot(f.calc_center_median() - btn_c) < 0.0:
                    f.normal_flip()
                for lp in f.loops:
                    lp[cuv].uv = (0.12, 0.12)

        # NOTE: Do NOT call bmesh.ops.recalc_face_normals(cbm) — open folded sleeves have explicitly
        # oriented outer (+radial), inner (-radial), and throat-seal (+Y) normals verified above!
        cbm.verts.ensure_lookup_table()
        cloth_idx_wts = {v.index: cloth_vw[v] for v in cbm.verts if v in cloth_vw}
        cbm.to_mesh(cloth_mesh)
        cbm.free()
        cloth_mesh.update()

        cvg = {b.name: cloth_obj.vertex_groups.new(name=b.name) for b in arm_obj.data.bones}
        for vidx, wlist in cloth_idx_wts.items():
            for bn, w in wlist:
                if bn in cvg:
                    cvg[bn].add([vidx], w, "REPLACE")

        parts_to_join = [human, cloth_obj]

        # 7. LEFT WRIST ONLY: Authentic 1990s/2005 Vietnamese Doctor Vintage Brushed-Steel & Leather Dress Watch!
        if is_left:
            w_cy = -0.0115  # clear 16.5mm ahead of shirt cuff (-0.028), hugging wrist flexion smoothly!
            w_ctr, w_rx, w_rz = measure_arm_ring(w_cy, half_band=0.008)
            watch_mesh = bpy.data.meshes.new("MinhWatch_Mesh")
            watch_obj = bpy.data.objects.new("MinhWatch", watch_mesh)
            bpy.context.collection.objects.link(watch_obj)
            watch_obj.data.materials.append(mat_watch_steel)    # 0
            watch_obj.data.materials.append(mat_watch_leather)  # 1
            watch_obj.data.materials.append(mat_watch_dial)     # 2

            wbm = bmesh.new()
            wuv = wbm.loops.layers.uv.new("UVMap")

            def add_box(p0: Vector, p1: Vector, hw: float, hh: float, mat_idx: int, z_dir: Vector | None = None):
                d = (p1 - p0)
                if d.length < 1e-6:
                    return
                dn = d.normalized()
                up = z_dir.normalized() if z_dir is not None else Vector((0.0, 0.0, 1.0))
                sd = up.cross(dn)
                if sd.length < 1e-5:
                    sd = Vector((1.0, 0.0, 0.0))
                sd = sd.normalized() * hw
                hz = up * hh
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
                    for lp in f.loops:
                        lp[wuv].uv = (0.5, 0.5)

            # Stitched espresso leather strap hugging the exact MPFB2 wrist cross-section!
            strap_segs = 36
            strap_w = 0.0080
            strap_t = 0.0024
            si_a, si_b, so_a, so_b = [], [], [], []
            for s in range(strap_segs):
                th = (s / float(strap_segs)) * math.tau
                ct, st = math.cos(th), math.sin(th)
                # Slight padded crown along strap center
                rxi, rzi = w_rx + 0.0007, w_rz + 0.0007
                rxo, rzo = rxi + strap_t, rzi + strap_t
                si_a.append(wbm.verts.new(Vector((w_ctr.x + ct * rxi, w_cy - strap_w, w_ctr.z + st * rzi))))
                si_b.append(wbm.verts.new(Vector((w_ctr.x + ct * rxi, w_cy + strap_w, w_ctr.z + st * rzi))))
                so_a.append(wbm.verts.new(Vector((w_ctr.x + ct * rxo, w_cy - strap_w, w_ctr.z + st * rzo))))
                so_b.append(wbm.verts.new(Vector((w_ctr.x + ct * rxo, w_cy + strap_w, w_ctr.z + st * rzo))))
            for s in range(strap_segs):
                sn = (s + 1) % strap_segs
                for quad in (
                    (so_a[s], so_a[sn], so_b[sn], so_b[s]),
                    (si_b[s], si_b[sn], si_a[sn], si_a[s]),
                    (si_a[s], si_a[sn], so_a[sn], so_a[s]),
                    (so_b[s], so_b[sn], si_b[sn], si_b[s]),
                ):
                    f = wbm.faces.new(quad)
                    f.material_index = 1
                    f.smooth = True
                    for lp in f.loops:
                        lp[wuv].uv = (s / float(strap_segs), 0.5)

            # Palmar brushed-steel pin buckle + leather keeper loop on underside (-Z)
            buck_c = Vector((w_ctr.x, w_cy, w_ctr.z - (w_rz + strap_t + 0.0012)))
            add_box(buck_c + Vector((-0.0055, -strap_w - 0.0012, -0.0014)), buck_c + Vector((0.0055, -strap_w - 0.0012, -0.0014)), 0.0012, 0.0020, 0)
            add_box(buck_c + Vector((-0.0055, strap_w + 0.0012, -0.0014)), buck_c + Vector((0.0055, strap_w + 0.0012, -0.0014)), 0.0012, 0.0020, 0)
            add_box(buck_c + Vector((0.0052, -strap_w - 0.0014, -0.0014)), buck_c + Vector((0.0052, strap_w + 0.0014, -0.0014)), 0.0011, 0.0020, 0)
            add_box(buck_c + Vector((-0.0050, 0.0, -0.0012)), buck_c + Vector((0.0055, 0.0, -0.0012)), 0.0007, 0.0012, 0)

            # Brushed stainless-steel slim vintage dress case + stepped chamfered bezel + obsidian-navy dial (+Z)!
            case_c = Vector((w_ctr.x, w_cy, w_ctr.z + w_rz + 0.0004))
            case_profile = [
                (0.0000, 0.0144, 0),
                (0.0014, 0.0160, 0),
                (0.0038, 0.0162, 0),
                (0.0050, 0.0154, 0),
                (0.0058, 0.0140, 0),  # crisp chamfered bezel top rim
                (0.0049, 0.0133, 2),  # recessed obsidian-navy dial chapter ring!
            ]
            c_segs = 36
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
            dc = wbm.verts.new(case_c + Vector((0.0, 0.0, 0.0049)))
            for s in range(c_segs):
                sn = (s + 1) % c_segs
                f = wbm.faces.new((dc, c_rings[-1][s], c_rings[-1][sn]))
                f.material_index = 2
                f.smooth = False
                for lp in f.loops:
                    lp[wuv].uv = (0.5, 0.5)

            # 4 Sleek Curved Tapered Steel Lugs hugging downward into the leather strap (zero boxy overhang!)
            for sx in (-1.0, 1.0):
                for sy in (-1.0, 1.0):
                    p_root = case_c + Vector((sx * 0.0132, sy * 0.0074, 0.0018))
                    p_mid = case_c + Vector((sx * 0.0168, sy * 0.0080, 0.0004))
                    p_tip = case_c + Vector((sx * 0.0188, sy * 0.0082, -0.0024))
                    add_box(p_root, p_mid, 0.0011, 0.0020, 0)
                    add_box(p_mid, p_tip, 0.0009, 0.0018, 0)

            # 12 Raised Brushed-Steel Baton Indices (12 o'clock at +X toward thumb, 3 o'clock at +Y toward hand!)
            dial_z = case_c + Vector((0.0, 0.0, 0.0050))
            for hr in range(12):
                # Clockwise from 12 o'clock (+X): 3 o'clock = +Y? Wait: looking down (-Z) onto Left dorsal wrist,
                # +X is thumb (top = 12 o'clock), +Y is fingers (right = 3 o'clock)!
                # Angle from +X toward +Y is counter-clockwise in standard XY? No! Looking down from +Z:
                # +X is right, +Y is up -> rotate clock 90 deg CCW so 12 = +X, 3 = -Y? Wait:
                # When Minh holds his LEFT hand in front of him: palm down, wrist at bottom (-Y), fingers up (+Y),
                # thumb on the RIGHT (+X) -> actually wrist runs left-to-right across the chest!
                # When checking a watch on the LEFT wrist: elbow is on the LEFT (-Y in arm space), fingers point RIGHT (+Y),
                # thumb points UP (+X) = 12 o'clock, pinky points DOWN (-X) = 6 o'clock, fingers (+Y) = 3 o'clock!
                # Wait: looking down from +Z with +X UP and +Y RIGHT: +X=(1,0), +Y=(0,1) -> 3 o'clock is RIGHT (+Y)!
                # So angle theta clockwise from 12 (+X) toward 3 (+Y): dir = (cos(theta), sin(theta))!
                theta = hr * (math.tau / 12.0)
                dx_a, dy_a = math.cos(theta), math.sin(theta)
                is_cardinal = (hr % 3 == 0)
                r_in = 0.0098 if is_cardinal else 0.0108
                r_out = 0.0126
                hw_i = 0.00042 if is_cardinal else 0.00026
                if hr == 0:
                    # Iconic double-baton 12 o'clock marker!
                    for off in (-0.00065, 0.00065):
                        add_box(
                            dial_z + Vector((r_in, off, 0.0)),
                            dial_z + Vector((r_out, off, 0.0)),
                            0.00030, 0.00038, 0,
                        )
                else:
                    add_box(
                        dial_z + Vector((dx_a * r_in, dy_a * r_in, 0.0)),
                        dial_z + Vector((dx_a * r_out, dy_a * r_out, 0.0)),
                        hw_i, 0.00034, 0,
                    )

            # Hands set cleanly to 03:14 (just minutes before the 03:17 frozen clock!)
            # Hour hand (3.23h -> theta = 3.23/12 * tau)
            th_h = (3.23 / 12.0) * math.tau
            add_box(dial_z, dial_z + Vector((math.cos(th_h) * 0.0074, math.sin(th_h) * 0.0074, 0.0)), 0.00048, 0.00042, 0)
            # Minute hand (14m -> theta = 14/60 * tau)
            th_m = (14.0 / 60.0) * math.tau
            add_box(dial_z + Vector((0.0, 0.0, 0.00025)), dial_z + Vector((math.cos(th_m) * 0.0106, math.sin(th_m) * 0.0106, 0.00025)), 0.00034, 0.00035, 0)
            # Slender second hand (42s -> theta = 42/60 * tau)
            th_s = (42.0 / 60.0) * math.tau
            add_box(
                dial_z + Vector((-math.cos(th_s) * 0.0024, -math.sin(th_s) * 0.0024, 0.00048)),
                dial_z + Vector((math.cos(th_s) * 0.0114, math.sin(th_s) * 0.0114, 0.00048)),
                0.00014, 0.00022, 0,
            )
            # Center pinion cap
            add_box(dial_z + Vector((-0.0007, 0.0, 0.0)), dial_z + Vector((0.0007, 0.0, 0.0)), 0.0007, 0.00085, 0)

            # Cylindrical ridged steel winding crown at 3 o'clock (+Y toward hand!)
            cr_segs = 16
            cr_c = case_c + Vector((0.0, 0.0160, 0.0028))
            cr_in, cr_out = [], []
            for s in range(cr_segs):
                a = (s / float(cr_segs)) * math.tau
                rad = 0.00205 if (s % 2 == 0) else 0.00182  # subtle knurled crown grip!
                cr_in.append(wbm.verts.new(cr_c + Vector((math.cos(a) * rad, -0.0004, math.sin(a) * rad))))
                cr_out.append(wbm.verts.new(cr_c + Vector((math.cos(a) * rad, 0.0026, math.sin(a) * rad))))
            cr_cap = wbm.verts.new(cr_c + Vector((0.0, 0.0028, 0.0)))
            for s in range(cr_segs):
                sn = (s + 1) % cr_segs
                f1 = wbm.faces.new((cr_in[s], cr_in[sn], cr_out[sn], cr_out[s]))
                f2 = wbm.faces.new((cr_cap, cr_out[s], cr_out[sn]))
                for ff in (f1, f2):
                    ff.material_index = 0
                    ff.smooth = False
                    for lp in ff.loops:
                        lp[wuv].uv = (0.5, 0.5)

            bmesh.ops.recalc_face_normals(wbm, faces=wbm.faces[:])
            wbm.to_mesh(watch_mesh)
            wbm.free()
            watch_mesh.update()

            wvg = {b.name: watch_obj.vertex_groups.new(name=b.name) for b in arm_obj.data.bones}
            all_w = list(range(len(watch_mesh.vertices)))
            wvg["Minh_ForearmTwist"].add(all_w, 0.68, "REPLACE")
            wvg["Minh_Hand"].add(all_w, 0.32, "REPLACE")
            parts_to_join.append(watch_obj)

        bpy.data.objects.remove(forearm_ref, do_unlink=True)

        # 8. Join skin + layered creased sleeves (+ watch on Left) into ONE hero SkinnedMeshRenderer!
        bpy.ops.object.select_all(action="DESELECT")
        for o in parts_to_join:
            o.select_set(True)
        bpy.context.view_layer.objects.active = human
        bpy.ops.object.join()
        hand_obj = human
        hand_obj.name = "MinhHand_FP"
        hand_obj.data.name = "MinhHand_FP_Mesh"

        # Normalize & cap strictly at 4 bone weights per vertex (zero ghost Hips!)
        normalize_arm_weights(hand_obj, arm_obj, fallback_name="Minh_Forearm")

        # Triangulate cleanly for deterministic MikkTSpace tangents/normals
        tbm = bmesh.new()
        tbm.from_mesh(hand_obj.data)
        bmesh.ops.triangulate(tbm, faces=tbm.faces[:])
        tbm.to_mesh(hand_obj.data)
        tbm.free()
        hand_obj.data.update()

        DH.bind_rig(hand_obj, arm_obj)

        # Save .blend master & export clean Unity FBX
        bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_DIR / blend_name))
        bpy.ops.object.select_all(action="DESELECT")
        arm_obj.select_set(True)
        hand_obj.select_set(True)
        bpy.context.view_layer.objects.active = arm_obj
        bpy.ops.export_scene.fbx(
            filepath=str(FBX_DIR / fbx_name),
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            object_types={"ARMATURE", "MESH"},
            use_mesh_modifiers=True,
            mesh_smooth_type="FACE",
            use_tspace=True,
            add_leaf_bones=False,
            bake_anim=False,
        )
        print(f"[MPFB2-AAA] Exported {fbx_name} ({len(hand_obj.data.polygons)} tris, {len(arm_obj.data.bones)} bones, mats={len(hand_obj.data.materials)})")

        if render_preview:
            scene = bpy.context.scene
            scene.render.engine = "CYCLES"
            scene.cycles.device = "CPU"
            scene.cycles.samples = 48
            scene.cycles.use_denoising = True
            scene.render.resolution_x = 1280
            scene.render.resolution_y = 720
            scene.view_settings.view_transform = "AgX"

            world = bpy.data.worlds.new("QAWorld")
            scene.world = world
            world.use_nodes = True
            bg = world.node_tree.nodes.get("Background")
            if bg:
                bg.inputs["Color"].default_value = (0.018, 0.024, 0.032, 1.0)
                bg.inputs["Strength"].default_value = 0.22

            # Moody raking 3200K reception desk-lamp key + cool 6500K rain-window rim!
            for lname, lpos, ltarget, col, energy, sz_a in (
                ("KeyWarm", (0.34 if not is_left else -0.34, 0.14, 0.20), (0.0, 0.03, 0.0), (1.0, 0.78, 0.52), 5.8, 0.18),
                ("RimCool", (-0.36 if not is_left else 0.36, 0.16, 0.18), (0.0, 0.02, 0.0), (0.58, 0.78, 1.0), 3.4, 0.26),
                ("FillLow", (0.0, -0.26, 0.24), (0.0, 0.02, 0.0), (0.72, 0.78, 0.85), 0.75, 0.42),
            ):
                ld = bpy.data.lights.new(lname, type="AREA")
                ld.color = col
                ld.energy = energy
                ld.size = sz_a
                lo = bpy.data.objects.new(lname, ld)
                lo.location = Vector(lpos)
                lo.rotation_euler = (Vector(ltarget) - Vector(lpos)).to_track_quat("-Z", "Y").to_euler()
                bpy.context.collection.objects.link(lo)

            cam_d = bpy.data.cameras.new("QACam")
            cam_d.lens = 65.0
            cam_o = bpy.data.objects.new("QACam", cam_d)
            bpy.context.collection.objects.link(cam_o)
            scene.camera = cam_o
            cam_o.location = Vector((-0.14 if is_left else 0.14, -0.21, 0.24))
            cam_o.rotation_euler = (Vector((0.0, 0.04, 0.006)) - cam_o.location).to_track_quat("-Z", "Y").to_euler()

            out_png = QA_OUT / f"minh-hand-mpfb2-{side.lower()}.png"
            scene.render.filepath = str(out_png)
            bpy.ops.render.render(write_still=True)
            print(f"[QA RENDER] Saved {out_png}")

    build_one_arm("Right", "CTCC_CHR_MinhHand_FP.blend", "CTCC_CHR_MinhHand_FP.fbx", render_preview=True)
    build_one_arm("Left", "CTCC_CHR_MinhHand_Left_FP.blend", "CTCC_CHR_MinhHand_Left_FP.fbx", render_preview=True)


if __name__ == "__main__":
    if "--textures-only" in sys.argv:
        bake_minh_skin_and_sleeve_textures()
    else:
        build_mpfb2_minh_arms()
