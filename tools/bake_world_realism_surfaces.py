"""Deep Landscape & Interior Graphics Realism PBR Surface, Decal & Print Generator.

Generates 100% original / CC0-derived PBR texture sets, decals, and Vietnamese hospital
architectural/medical prints into Prototype/Assets/CTCC/Art/Textures/ and ArtSource/WorldRealism/prints/:

1. CorrugatedRoofR / CorrugatedRoofB (1024x1024 PBR) — realistic fine trapezoidal Vietnamese
   corrugated sheet metal (tôn sóng) replacing harsh high-contrast blotchy roofs on K-A/K-B/K-C/K-E/K-F.
2. RooftopConcreteR / RooftopConcreteB (1024x1024 PBR) — weathered flat concrete hospital roof slabs
   with expansion joints, tar waterproofing seams & damp pooling (replaces Dalmatian BaseTrim roofs!).
3. ExteriorConcreteR / ExteriorConcreteB (1024x1024 PBR) — clean cast-in-place architectural concrete
   for parapets, arch caps, retaining walls, plinths & water tower (zero oversized terrazzo dots!).
4. RoadCrosswalkMark + _Normal (1024x1024 RGBA decal) — faded Vietnamese ambulance bay striping.
5. PlasterPeel + _Normal (1024x1024 RGBA decal) — flaking tropical limewash & damp plaster patch.
6. FloorScuffGrime + _Normal (1024x1024 RGBA decal) — doorway wet-boot grit & stretcher caster marks.
7. XRayChestFilm.png (1024x768) — backlit dual-panel medical chest radiograph for LOC04 X-Ray Viewer.
8. Sign_Loc02Directory.png (1024x1024) — framed Vietnamese hospital department & fee board for LOC02.
9. MonitorECG_B.png & MonitorECG_R.png (1024x768) — crisp CRT patient monitor readouts (2005 B vs 2012 R).
10. ArtSource/WorldRealism/prints/{ambulance_graphics,shop_signs,xray_film,loc02_directory,monitor_ecg_b,monitor_ecg_r}.png
    for Blender 4.5 Cycles multi-pass PBR baking.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bake_surfaces as BS  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
PRINTS = ROOT / "ArtSource" / "WorldRealism" / "prints"
FONTS = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SZ = 1024


def _font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    path = FONTS / ("BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf")
    return ImageFont.truetype(str(path), size)


def build_corrugated_roof_pbr():
    """Realistic Vietnamese ribbed trapezoidal corrugated metal roof (tôn sóng) — ZERO zebra camo blotches!"""
    yy, xx = np.mgrid[:SZ, :SZ]
    metal_disp = BS.luma(BS.source("Metal032", "Displacement", size=SZ))
    metal_norm = BS.source("Metal032", "NormalGL", size=SZ)

    # 44 crisp trapezoidal ribs across 1024px (real ~18cm rib pitch on 8m roof module)
    phase = (xx / float(SZ)) * 44.0
    frac = phase - np.floor(phase)
    # Trapezoid crest profile: flat valley -> sharp bevel -> flat crest -> sharp bevel
    rib = np.clip(np.minimum(frac * 5.2, (1.0 - frac) * 5.2) - 0.55, 0.0, 1.0)
    # Horizontal sheet overlap seams every 256px (with subtle shadow lip + fastener bolt rows)
    seam_dist = (yy % 256).astype(np.float32)
    seam_lip = np.exp(-((seam_dist - 2.0) ** 2) / 5.5)
    # Fastener screw dots sitting on every 2nd rib crest right along overlap seam
    screw_x = ((np.floor(phase) % 2) == 0) & (np.abs(frac - 0.5) < 0.14)
    screw_y = np.abs(seam_dist - 10.0) < 3.5
    screws = (screw_x & screw_y).astype(np.float32)

    # Subtle per-sheet value variation (4 horizontal courses x 2 widths)
    rng = BS.rng(9501)
    course = (yy // 256) % 4
    panel = (xx // 512) % 2
    sheet_var = rng.uniform(-0.022, 0.022, (4, 2)).astype(np.float32)[course, panel]

    # Fine vertical oxidation & rainwater rust streaks ONLY bleeding downward from seams & valleys
    streak_v = BS.fbm_aniso(SZ, [40, 80, 160], [4, 8, 16], seed=9502)
    micro = BS.fbm(SZ, [32, 64, 128], seed=9503)
    seam_bleed = np.exp(-seam_dist / 42.0) * np.clip((streak_v - 0.36) * 2.4, 0.0, 1.0)
    valley_rust = (1.0 - rib) * np.clip((streak_v * 0.65 + micro * 0.35 - 0.52) * 2.6, 0.0, 1.0)
    rust_r = np.clip(seam_bleed * 0.85 + valley_rust * 0.55 + screws * 0.65, 0.0, 0.88)

    roof_h = rib * 0.78 - seam_lip * 0.28 + screws * 0.14 + BS.center(metal_disp) * 0.06
    roof_norm = BS.blend_normals(metal_norm, BS.normal_from_height(roof_h, 6.2), 0.82)
    roof_ao = np.clip(0.76 + rib * 0.24 - seam_lip * 0.30 - valley_rust * 0.10, 0.42, 1.0)

    # Reality B (2005): institutional painted dark teal-green corrugated iron (tôn xanh bệnh viện)
    b_col = np.full((SZ, SZ, 3), (0.145, 0.275, 0.255), dtype=np.float32) + sheet_var[..., None]
    b_col += BS.center(micro)[..., None] * 0.022
    b_col *= (0.90 + 0.14 * rib[..., None])
    b_col *= (1.0 - seam_lip[..., None] * 0.22)
    b_sm = np.clip(0.32 + rib * 0.10 + BS.center(micro) * 0.05, 0.20, 0.48)
    BS.map_set("CorrugatedRoofB", b_col, roof_norm, b_sm, roof_ao, metal=0.28)

    # Reality R (2012): rain-darkened oxidized galvanized teal-slate with realistic seam rust streaks
    r_col = np.full((SZ, SZ, 3), (0.115, 0.165, 0.162), dtype=np.float32) + sheet_var[..., None]
    r_col += BS.center(micro)[..., None] * 0.028
    rust_rgb = np.array([0.275, 0.145, 0.088], dtype=np.float32) + BS.center(micro)[..., None] * 0.03
    r_col = r_col * (1.0 - rust_r[..., None] * 0.72) + rust_rgb * (rust_r[..., None] * 0.72)
    r_col *= (0.86 + 0.18 * rib[..., None])
    r_col *= (1.0 - seam_lip[..., None] * 0.28)
    # Damp oxidized iron: subtle wet sheen on clean ribs, matte rough where rusted!
    r_sm = np.clip(0.36 + (1.0 - rib) * 0.08 - rust_r * 0.24, 0.10, 0.48)
    r_met = np.clip(0.32 - rust_r * 0.24, 0.04, 0.36)
    BS.map_set("CorrugatedRoofR", r_col, roof_norm, r_sm, roof_ao, metal=r_met)
    print("[REALISM] Rebuilt clean non-blotchy CorrugatedRoofR & CorrugatedRoofB (1024x1024)")


def build_rooftop_and_exterior_concrete():
    """Replace Dalmatian TerrazzoBench BaseTrim on flat roofs & exterior architectural concrete!"""
    yy, xx = np.mgrid[:SZ, :SZ]
    plaster_disp = BS.luma(BS.source("PaintedPlaster017", "Displacement", size=SZ))
    plaster_norm = BS.source("PaintedPlaster017", "NormalGL", size=SZ)

    # --- A. RooftopConcreteR / RooftopConcreteB (screeded flat hospital roof slabs w/ bitumen joints) ---
    grid = 4
    step = SZ // grid
    gx = (xx % step) / float(step)
    gy = (yy % step) / float(step)
    joint = ((gx < 0.018) | (gx > 0.982) | (gy < 0.018) | (gy > 0.982)).astype(np.float32)
    joint = np.asarray(Image.fromarray(np.uint8(joint * 255)).filter(ImageFilter.GaussianBlur(1.4)), dtype=np.float32) / 255.0
    bitumen = ((gx < 0.038) | (gx > 0.962) | (gy < 0.038) | (gy > 0.962)).astype(np.float32)
    bitumen = np.asarray(Image.fromarray(np.uint8(bitumen * 255)).filter(ImageFilter.GaussianBlur(2.4)), dtype=np.float32) / 255.0

    macro = BS.fbm(SZ, [3, 6, 12, 24], seed=9510)
    fine = BS.fbm(SZ, [32, 64, 128, 256], seed=9511)
    puddle = np.clip((0.46 - macro) * 3.6, 0.0, 1.0)
    moss = np.clip((joint * 0.7 + (macro - 0.52) * 0.8 - 0.25) * 2.6, 0.0, 1.0)
    rng_s = BS.rng(9512)
    slab_var = rng_s.uniform(-0.025, 0.025, (grid, grid)).astype(np.float32)[(yy // step) % grid, (xx // step) % grid]

    rh = 0.70 - joint * 0.38 + BS.center(plaster_disp) * 0.20 + BS.center(fine) * 0.14
    rnorm_b = BS.blend_normals(plaster_norm, BS.normal_from_height(rh, 4.4), 0.58)
    rnorm_r = BS.blend_normals(plaster_norm, BS.normal_from_height(rh * (1.0 - puddle * 0.65), 4.6), 0.58)
    rao = np.clip(0.92 - joint * 0.44 - moss * 0.12, 0.42, 1.0)

    rcb_col = np.full((SZ, SZ, 3), (0.36, 0.37, 0.35), dtype=np.float32) + slab_var[..., None]
    rcb_col += BS.center(macro)[..., None] * 0.05 + BS.center(fine)[..., None] * 0.04
    rcb_col = rcb_col * (1.0 - bitumen[..., None] * 0.55) + np.array([0.11, 0.115, 0.11]) * (bitumen[..., None] * 0.55)
    BS.map_set("RooftopConcreteB", rcb_col, rnorm_b, np.clip(0.18 + BS.center(fine) * 0.05, 0.10, 0.28), rao)

    rcr_col = np.full((SZ, SZ, 3), (0.21, 0.225, 0.22), dtype=np.float32) + slab_var[..., None]
    rcr_col += BS.center(macro)[..., None] * 0.05 + BS.center(fine)[..., None] * 0.035
    rcr_col = rcr_col * (1.0 - bitumen[..., None] * 0.62) + np.array([0.075, 0.08, 0.08]) * (bitumen[..., None] * 0.62)
    rcr_col = rcr_col * (1.0 - moss[..., None] * 0.45) + np.array([0.10, 0.15, 0.10]) * (moss[..., None] * 0.45)
    rcr_col = rcr_col * (1.0 - puddle[..., None] * 0.32)
    rcr_sm = np.clip(0.20 + puddle * 0.36 - moss * 0.08, 0.10, 0.62)
    BS.map_set("RooftopConcreteR", rcr_col, rnorm_r, rcr_sm, rao)

    # --- B. ExteriorConcreteR / ExteriorConcreteB (clean cast-in-place beams, arch caps, plinths, retaining walls) ---
    ec_macro = BS.fbm(SZ, [4, 8, 16, 32], seed=9520)
    ec_fine = BS.fbm(SZ, [48, 96, 192], seed=9521)
    ec_streak = BS.fbm_aniso(SZ, [24, 48, 96], [4, 8, 16], seed=9522)
    # Subtle horizontal concrete formwork pour lines every 256px
    form_line = (np.abs((yy % 256) - 2) < 2).astype(np.float32)
    form_line = np.asarray(Image.fromarray(np.uint8(form_line * 255)).filter(ImageFilter.GaussianBlur(1.0)), dtype=np.float32) / 255.0
    rain_stain = np.clip((ec_streak * 0.6 + (1.0 - ec_macro) * 0.4 - 0.50) * 2.8, 0.0, 1.0)
    algae = np.clip((ec_streak * 0.5 + ec_fine * 0.5 - 0.62) * 3.4, 0.0, 1.0)

    ech = 0.55 + BS.center(plaster_disp) * 0.25 + BS.center(ec_fine) * 0.18 - form_line * 0.18
    ec_norm = BS.blend_normals(plaster_norm, BS.normal_from_height(ech, 3.8), 0.55)
    ec_ao = np.clip(BS.ao_from_height(ech, 7, 0.45) - form_line * 0.18, 0.46, 1.0)

    ecb_col = np.full((SZ, SZ, 3), (0.58, 0.59, 0.55), dtype=np.float32) + BS.center(ec_macro)[..., None] * 0.055 + BS.center(ec_fine)[..., None] * 0.04
    ecb_col *= (1.0 - form_line[..., None] * 0.14)
    BS.map_set("ExteriorConcreteB", ecb_col, ec_norm, np.clip(0.20 + BS.center(ec_fine) * 0.04, 0.10, 0.30), ec_ao)

    ecr_col = np.full((SZ, SZ, 3), (0.41, 0.43, 0.40), dtype=np.float32) + BS.center(ec_macro)[..., None] * 0.065 + BS.center(ec_fine)[..., None] * 0.045
    ecr_col = ecr_col * (1.0 - rain_stain[..., None] * 0.42) + np.array([0.17, 0.20, 0.18]) * (rain_stain[..., None] * 0.42)
    ecr_col = ecr_col * (1.0 - algae[..., None] * 0.35) + np.array([0.14, 0.19, 0.13]) * (algae[..., None] * 0.35)
    ecr_col *= (1.0 - form_line[..., None] * 0.18)
    ecr_sm = np.clip(0.22 + rain_stain * 0.18 - algae * 0.06, 0.10, 0.44)
    BS.map_set("ExteriorConcreteR", ecr_col, ec_norm, ecr_sm, ec_ao)
    print("[REALISM] Generated RooftopConcrete{R,B} and ExteriorConcrete{R,B} (1024x1024)")


def build_realism_decals():
    """Generate 3 photorealistic RGBA + Normal URP DBuffer decals: RoadCrosswalkMark, PlasterPeel, FloorScuffGrime."""
    yy, xx = np.mgrid[:SZ, :SZ]
    u = xx / float(SZ)
    v = yy / float(SZ)
    edge_x = np.minimum(u, 1.0 - u) * 16.0
    edge_y = np.minimum(v, 1.0 - v) * 16.0
    border = np.clip(np.minimum(edge_x, edge_y), 0.0, 1.0)

    # 1. RoadCrosswalkMark (faded Vietnamese ambulance-bay no-parking box & stripes)
    img = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Outer yellow ambulance-zone frame + diagonal no-parking hatch bars
    d.rectangle((72, 72, SZ - 72, SZ - 72), outline=(218, 174, 58, 220), width=26)
    for off in range(-SZ, SZ * 2, 132):
        d.line([(off, 86), (off + 860, SZ - 86)], fill=(214, 170, 56, 175), width=28)
    # Mask hatch cleanly inside frame
    mask_box = Image.new("L", (SZ, SZ), 0)
    ImageDraw.Draw(mask_box).rectangle((72, 72, SZ - 72, SZ - 72), fill=255)
    arr = np.asarray(img, dtype=np.float32) / 255.0
    m_arr = np.asarray(mask_box, dtype=np.float32) / 255.0
    # Center painted box label: CẤP CỨU · KHÔNG ĐỖ XE
    txt_img = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    dt = ImageDraw.Draw(txt_img)
    dt.rectangle((140, 390, SZ - 140, 634), fill=(26, 28, 30, 185), outline=(222, 178, 62, 225), width=12)
    dt.text((SZ // 2, 468), "CẤP CỨU", font=_font(96, True), fill=(228, 222, 198, 235), anchor="mm")
    dt.text((SZ // 2, 566), "KHÔNG ĐỖ XE · NO PARKING", font=_font(38, True), fill=(226, 182, 68, 225), anchor="mm")
    t_arr = np.asarray(txt_img, dtype=np.float32) / 255.0
    # Composite label over diagonal hatch
    ta = t_arr[..., 3:4]
    arr[..., :3] = arr[..., :3] * (1.0 - ta) + t_arr[..., :3] * ta
    arr[..., 3] = np.clip(arr[..., 3] * m_arr + t_arr[..., 3], 0.0, 1.0)
    # Heavy road tire wear & bitumen flake erosion
    wear = BS.fbm(SZ, [6, 12, 24, 48, 96], seed=9530)
    tire_tracks = 1.0 - 0.55 * (np.exp(-((u - 0.30) / 0.09) ** 2) + np.exp(-((u - 0.70) / 0.09) ** 2))
    erode = np.clip((wear * 0.9 + 0.18) * tire_tracks - 0.22, 0.0, 1.0)
    arr[..., 3] = np.clip(arr[..., 3] * erode * 0.88 * border, 0.0, 0.88)
    Image.fromarray(np.clip(arr * 255.0, 0, 255).astype(np.uint8), mode="RGBA").save(DEST / "RoadCrosswalkMark.png", optimize=True)
    BS.save("RoadCrosswalkMark_Normal", BS.normal_from_height(arr[..., 3] * 0.22, 2.2))

    # 2. PlasterPeel (flaking tropical Vietnamese limewash & damp water-stain patch for interior walls)
    dx = (u - 0.5) * 2.0
    dy = (v - 0.5) * 2.0
    rad = np.clip(1.0 - (dx * dx * 1.05 + dy * dy * 0.92), 0.0, 1.0) ** 1.25
    n1 = BS.fbm(SZ, [4, 8, 16, 32], seed=9540)
    n2 = BS.fbm(SZ, [24, 48, 96, 192], seed=9541)
    n_streak = BS.fbm_aniso(SZ, [20, 40], [4, 8], seed=9542)
    damp_halo = np.clip((rad * (0.55 + 0.45 * n1) - 0.16) * 2.4, 0.0, 0.78)
    peel_core = np.clip((rad * (0.52 + 0.48 * (n1 * 0.6 + n2 * 0.4)) - 0.44) * 7.5, 0.0, 1.0)
    peel_rim = np.clip(peel_core * (1.0 - peel_core) * 4.2, 0.0, 1.0)
    alpha = np.clip(np.maximum(damp_halo * 0.65, peel_core * 0.94) * border, 0.0, 0.94)

    damp_col = np.array([0.24, 0.27, 0.22], dtype=np.float32) + BS.center(n_streak)[..., None] * 0.04
    mortar_col = np.array([0.36, 0.35, 0.31], dtype=np.float32) + BS.center(n2)[..., None] * 0.07
    rim_col = np.array([0.62, 0.61, 0.54], dtype=np.float32)
    pcol = damp_col * (1.0 - peel_core[..., None]) + mortar_col * peel_core[..., None]
    pcol = pcol * (1.0 - peel_rim[..., None] * 0.65) + rim_col * (peel_rim[..., None] * 0.65)
    p_rgba = np.zeros((SZ, SZ, 4), dtype=np.uint8)
    p_rgba[..., :3] = np.clip(pcol * 255.0, 0, 255).astype(np.uint8)
    p_rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(p_rgba, mode="RGBA").save(DEST / "PlasterPeel.png", optimize=True)
    ph = 0.60 - peel_core * 0.45 + peel_rim * 0.16 + BS.center(n2) * 0.10 * peel_core
    BS.save("PlasterPeel_Normal", BS.normal_from_height(ph, 5.4))

    # 3. FloorScuffGrime (subtle doorway wet-boot grime & rubber stretcher caster streaks)
    f_rad = np.clip(1.0 - (dx * dx * 0.95 + dy * dy * 1.10), 0.0, 1.0) ** 1.4
    fn1 = BS.fbm(SZ, [4, 8, 16, 32], seed=9550)
    fn_s = BS.fbm_aniso(SZ, [6, 12], [28, 56], seed=9551)
    fn_fine = BS.fbm(SZ, [48, 96, 192], seed=9552)
    scuff_a = np.clip((f_rad * (0.45 * fn1 + 0.35 * fn_s + 0.20 * fn_fine) - 0.14) * 2.5, 0.0, 0.78) * border
    scuff_col = np.full((SZ, SZ, 3), (0.12, 0.13, 0.115), dtype=np.float32) + BS.center(fn_fine)[..., None] * 0.04
    s_rgba = np.zeros((SZ, SZ, 4), dtype=np.uint8)
    s_rgba[..., :3] = np.clip(scuff_col * 255.0, 0, 255).astype(np.uint8)
    s_rgba[..., 3] = np.clip(scuff_a * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(s_rgba, mode="RGBA").save(DEST / "FloorScuffGrime.png", optimize=True)
    BS.save("FloorScuffGrime_Normal", BS.normal_from_height(scuff_a * (0.4 + 0.6 * fn_fine), 2.8))
    print("[REALISM] Generated RoadCrosswalkMark, PlasterPeel & FloorScuffGrime RGBA decals + Normals")


def build_medical_and_world_prints():
    """Generate high-craft clinical & Vietnamese urban print sheets for Blender Cycles & Unity."""
    PRINTS.mkdir(parents=True, exist_ok=True)

    # 1. Dual-Panel Medical Chest X-Ray Film (XRayChestFilm.png — 1024x768)
    w, h = 1024, 768
    img = Image.new("RGB", (w, h), "#c6d8db")
    d = ImageDraw.Draw(img)
    # Subtle fluorescent illuminator tube glow banding behind acrylic panel
    arr_bg = np.asarray(img, dtype=np.float32) / 255.0
    yy, xx = np.mgrid[:h, :w]
    tube_glow = 0.86 + 0.14 * np.sin((yy / float(h)) * math.pi * 3.0) ** 2
    vign = 1.0 - 0.18 * (((xx - w * 0.5) / (w * 0.55)) ** 2 + ((yy - h * 0.5) / (h * 0.55)) ** 2)
    arr_bg = np.clip(arr_bg * tube_glow[..., None] * vign[..., None], 0.0, 1.0)
    img = Image.fromarray((arr_bg * 255).astype(np.uint8))
    d = ImageDraw.Draw(img)

    # Draw 2 realistic monochrome blue-grey chest radiograph sheets clipped onto lightbox
    for idx, (fx0, fx1, code) in enumerate(((42, 488, "PA-CHEST #0418"), (536, 982, "LAT-THORAX #0419"))):
        fy0, fy1 = 44, 720
        # Dark blue-black exposed silver-halide film base
        d.rounded_rectangle((fx0, fy0, fx1, fy1), 10, fill="#111a20", outline="#283842", width=4)
        cx = (fx0 + fx1) // 2
        cy = (fy0 + fy1) // 2 + 12
        # Soft anatomical lung field ovals (darker air-filled lungs inside paler ribcage silhouette)
        if idx == 0:
            # PA Chest: torso soft-tissue silhouette, clavicles, spine, 8 curved rib pairs, cardiac shadow!
            d.ellipse((cx - 172, cy - 235, cx + 172, cy + 255), fill="#3b4d57")
            # Left & right darker aerated lung cavities
            d.ellipse((cx - 146, cy - 190, cx - 18, cy + 165), fill="#1a262e")
            d.ellipse((cx + 18, cy - 190, cx + 146, cy + 150), fill="#1a262e")
            # Thoracic spine & mediastinum bright radiopaque central column
            d.rectangle((cx - 26, cy - 245, cx + 26, cy + 235), fill="#8aa1aa")
            for v_y in range(cy - 220, cy + 220, 34):
                d.rounded_rectangle((cx - 22, v_y, cx + 22, v_y + 22), 5, fill="#adc4cc")
            # Cardiac silhouette (asymmetric left-leaning heart shadow)
            d.ellipse((cx - 22, cy - 18, cx + 96, cy + 145), fill="#7c939c")
            # Diaphragm domes
            d.chord((cx - 165, cy + 118, cx + 12, cy + 265), 180, 360, fill="#9bb1ba")
            d.chord((cx - 12, cy + 132, cx + 165, cy + 275), 180, 360, fill="#96acb5")
            # Clavicle arches + 8 posterior curved rib pairs
            d.arc((cx - 165, cy - 218, cx - 10, cy - 135), 195, 345, fill="#bfd6de", width=11)
            d.arc((cx + 10, cy - 218, cx + 165, cy - 135), 195, 345, fill="#bfd6de", width=11)
            for ri in range(8):
                ry = cy - 175 + ri * 40
                span = 148 - abs(ri - 3) * 8
                d.arc((cx - span, ry, cx + span, ry + 78), 192, 348, fill="#8ca4ad", width=8)
        else:
            # Lateral chest view: spine along right, sternum left, arched ribs, domed diaphragm
            d.ellipse((cx - 145, cy - 230, cx + 150, cy + 245), fill="#364852")
            d.ellipse((cx - 115, cy - 175, cx + 82, cy + 155), fill="#1b2730")
            # Posterior vertebral column
            for v_y in range(cy - 215, cy + 215, 34):
                d.rounded_rectangle((cx + 68, v_y, cx + 116, v_y + 24), 6, fill="#a4bbc4")
            # Anterior sternum & heart shadow
            d.line([(cx - 104, cy - 165), (cx - 92, cy + 95)], fill="#9fb6bf", width=12)
            d.ellipse((cx - 96, cy - 10, cx + 22, cy + 138), fill="#728992")
            for ri in range(7):
                ry = cy - 155 + ri * 42
                d.arc((cx - 110, ry, cx + 115, ry + 84), 210, 345, fill="#7c949e", width=7)

        # Soft Gaussian radiograph blur + crisp clinical film corner stamp
        crop = img.crop((fx0 + 6, fy0 + 6, fx1 - 6, fy1 - 6)).filter(ImageFilter.GaussianBlur(4.2))
        img.paste(crop, (fx0 + 6, fy0 + 6))
        d = ImageDraw.Draw(img)
        d.text((fx0 + 18, fy0 + 14), f"BV AN SINH · {code}", font=_font(18, True), fill="#a8c2ca")
        d.text((fx1 - 22, fy0 + 14), "R" if idx == 0 else "L", font=_font(28, True), fill="#c4dde6", anchor="ra")
        d.text((fx0 + 18, fy1 - 30), "11/2005 · KHOA CẤP CỨU", font=_font(16, False), fill="#89a5ae")

    img.save(DEST / "XRayChestFilm.png", optimize=True)
    img.save(PRINTS / "xray_film.png", optimize=True)

    # 2. LOC02 Framed Hospital Department & Consultation Directory (Sign_Loc02Directory.png — 1024x1024)
    dw, dh = 1024, 1024
    dir_img = Image.new("RGB", (dw, dh), "#ded8c2")
    dd = ImageDraw.Draw(dir_img)
    dd.rectangle((18, 18, dw - 19, dh - 19), outline="#1d3f39", width=10)
    dd.rectangle((32, 32, dw - 33, dh - 33), outline="#8d8368", width=3)
    dd.rectangle((32, 32, dw - 33, 178), fill="#1b423c")
    dd.text((dw // 2, 82), "BỆNH VIỆN ĐA KHOA AN SINH", font=_font(48, True), fill="#f0ebd8", anchor="mm")
    dd.text((dw // 2, 140), "SƠ ĐỒ CÁC KHOA PHÒNG  ·  QUY ĐỊNH KHÁM CHỮA BỆNH", font=_font(24, False), fill="#cad9cf", anchor="mm")

    sections = [
        ("TẦNG TRỆT (KHU A)", [
            "• Quầy Tiếp nhận — Cửa số 1 (Cấp sổ, chuyển tuyến, trực đêm 24/24)",
            "• Buồng bệnh 101 – 102 (Khoa Nội trú tầng trệt · Hốc điều dưỡng)",
            "• Khoa Cấp cứu & Mái đón xe (Lối hành lang Bắc · Tiếp nhận 24/24)",
        ]),
        ("TẦNG 2 & TẦNG 3", [
            "• Khu B Nội trú & Trạm điều dưỡng tầng 2 (Lối cầu thang S1 & S3)",
            "• Phòng Lưu trữ hồ sơ bệnh án & Phòng họp giao ban (Tầng 3)",
            "• Khối Hành chính — Ban Giám đốc — Kế hoạch tổng hợp",
        ]),
        ("TẦNG HẦM KỸ THUẬT (B1)", [
            "• Trạm điện, Kỹ thuật cơ điện & Kho bản vẽ công trình",
            "• Nhà đại thể — Khu vực hạn chế (Lối dịch vụ riêng phía Tây)",
        ]),
        ("GIỜ THĂM BỆNH & NỘI QUY CHUNG", [
            "• Sáng: 11:00 – 13:00   |   Chiều: 16:30 – 19:30   |   Tắt đèn: 21:30",
            "• Người nhà xuất trình phiếu thăm tại Bàn trực; giữ trật tự tuyệt đối.",
            "• Cấm hút thuốc, mang chất dễ cháy vào buồng bệnh và hành lang.",
        ]),
    ]
    y_cur = 212
    for heading, lines in sections:
        dd.rectangle((56, y_cur, dw - 56, y_cur + 44), fill="#c7c3ab", outline="#2e4a44", width=2)
        dd.text((74, y_cur + 22), heading, font=_font(24, True), fill="#1b3a34", anchor="lm")
        y_cur += 58
        for ln in lines:
            dd.text((74, y_cur), ln, font=_font(21, False), fill="#26312d")
            y_cur += 36
        y_cur += 16
    dd.line((60, dh - 94, dw - 60, dh - 94), fill="#6a6554", width=2)
    dd.text((dw // 2, dh - 62), "BAN GIÁM ĐỐC BỆNH VIỆN ĐA KHOA AN SINH  ·  THÀNH LẬP 1987",
            font=_font(21, True), fill="#384741", anchor="mm")
    dir_img = BS.add_paper_grain(dir_img, seed=9560, foxing=0.45)
    dir_img.save(DEST / "Sign_Loc02Directory.png", optimize=True)
    dir_img.save(PRINTS / "loc02_directory.png", optimize=True)

    # 3. MonitorECG_B & MonitorECG_R (1024x768) — Crisp dark CRT medical monitor readouts!
    def make_ecg(operational: bool, fname: str, print_name: str):
        mw, mh = 1024, 768
        bg = "#06110f" if operational else "#040908"
        m = Image.new("RGB", (mw, mh), bg)
        dm = ImageDraw.Draw(m)
        grid_c = "#0e241f" if operational else "#091513"
        for gx in range(0, mw, 48):
            dm.line((gx, 0, gx, mh), fill=grid_c, width=1)
        for gy in range(0, mh, 48):
            dm.line((0, gy, mw, gy), fill=grid_c, width=1)
        dm.rectangle((14, 14, mw - 14, mh - 14), outline="#1f4c41" if operational else "#142c27", width=4)
        dm.text((40, 34), "AN SINH · CẤP CỨU · M-02", font=_font(26, True), fill="#56b892" if operational else "#2f6450")
        dm.text((820, 34), "03:17" if operational else "--:--", font=_font(32, True), fill="#8ce0bc" if operational else "#3b7662")

        # Lead II ECG waveform (authentic P-QRS-T spikes in B; dim standby flatline in R)
        pts_ecg = []
        for x in range(38, 690, 4):
            if operational:
                ph = ((x - 38) % 136) / 136.0
                if 0.14 < ph < 0.22:
                    dy = -12 * math.sin((ph - 0.14) / 0.08 * math.pi)
                elif 0.30 < ph < 0.34:
                    dy = 16
                elif 0.34 <= ph < 0.39:
                    dy = -108 * math.sin((ph - 0.34) / 0.05 * math.pi)
                elif 0.39 <= ph < 0.43:
                    dy = 28
                elif 0.56 < ph < 0.72:
                    dy = -24 * math.sin((ph - 0.56) / 0.16 * math.pi)
                else:
                    dy = 0.0
                y = 248 + int(dy)
            else:
                y = 248 + int(math.sin(x * 0.05) * 1.5)
            pts_ecg.append((x, y))
        dm.line(pts_ecg, fill="#3ee88b" if operational else "#1e6e48", width=4)

        pts_pleth = []
        for x in range(38, 690, 4):
            if operational:
                ph = ((x - 10) % 136) / 136.0
                dy = -42 * math.sin(ph * math.pi) ** 2 - 14 * math.exp(-((ph - 0.52) / 0.10) ** 2)
                y = 472 + int(dy)
            else:
                y = 472 + int(math.sin(x * 0.03) * 1.5)
            pts_pleth.append((x, y))
        dm.line(pts_pleth, fill="#45bce0" if operational else "#1c5468", width=3)

        c_hr = "#3ee88b" if operational else "#236847"
        c_sp = "#45bce0" if operational else "#1e5266"
        c_bp = "#e2c468" if operational else "#665830"
        dm.text((735, 138), "HR (bpm)", font=_font(24, True), fill=c_hr)
        dm.text((735, 182), "74" if operational else "---", font=_font(94, True), fill=c_hr)
        dm.text((735, 354), "SpO2 (%)", font=_font(24, True), fill=c_sp)
        dm.text((735, 398), "98" if operational else "--", font=_font(94, True), fill=c_sp)
        dm.text((735, 562), "NIBP (mmHg)", font=_font(24, True), fill=c_bp)
        dm.text((735, 606), "118/76" if operational else "---/---", font=_font(48, True), fill=c_bp)
        dm.text((40, 692),
                "LEAD II · 25 mm/s · CẢM BIẾN SẴN SÀNG" if operational else "STANDBY · CHỜ KẾT NỐI CẢM BIẾN",
                font=_font(23, False), fill="#9fb874" if operational else "#5e5735")
        m.save(DEST / fname, optimize=True)
        m.save(PRINTS / print_name, optimize=True)

    make_ecg(True, "MonitorECG.png", "monitor_ecg_b.png")
    make_ecg(False, "MonitorECG_R.png", "monitor_ecg_r.png")

    # 4. Ambulance Graphics Print Sheet (1024x1024 -> 4 clean UV quadrants for Cycles Hero Ambulance)
    #    Top-left (0..1, 0.5..1): Side medical bay lettering 'CẤP CỨU 115 · BỆNH VIỆN AN SINH' + Red Cross
    #    Bottom-left (0..0.5, 0..0.5): License plate '29M-115.08'
    #    Bottom-right (0.5..1, 0..0.5): Front hood emblem 'CẤP CỨU 115'
    amb = Image.new("RGB", (1024, 1024), "#e4e6e0")
    da = ImageDraw.Draw(amb)
    # Top half: clean side body band graphic (y 0..512 in PIL = v 0.5..1.0 in Blender!)
    da.rectangle((0, 0, 1024, 512), fill="#e2e4de")
    da.rectangle((0, 340, 1024, 446), fill="#b21c18")
    # Crisp red medical cross on left
    da.rectangle((80, 68, 280, 268), fill="#f2f3ee", outline="#b21c18", width=6)
    da.rectangle((154, 92, 206, 244), fill="#b21c18")
    da.rectangle((104, 142, 256, 194), fill="#b21c18")
    da.text((624, 132), "CẤP CỨU 115", font=_font(96, True), fill="#b21c18", anchor="mm")
    da.text((624, 232), "BỆNH VIỆN ĐA KHOA AN SINH", font=_font(40, True), fill="#1d3935", anchor="mm")
    da.text((512, 393), "XE CẤP CỨU CHUYÊN DỤNG  ·  ƯU TIÊN 24/24", font=_font(34, True), fill="#f7f4ea", anchor="mm")
    # Bottom-left (x 0..512, y 512..1024 = u 0..0.5, v 0..0.5): Vietnamese institutional blue/white plate 29M-115.08
    da.rectangle((32, 600, 480, 920), fill="#1b4384", outline="#e8ecec", width=12)
    da.text((256, 706), "29M", font=_font(112, True), fill="#f4f6f4", anchor="mm")
    da.text((256, 836), "115.08", font=_font(104, True), fill="#f4f6f4", anchor="mm")
    # Bottom-right (x 512..1024, y 512..1024 = u 0.5..1.0, v 0..0.5): Front hood 'CẤP CỨU' banner
    da.rectangle((512, 512, 1024, 1024), fill="#e2e4de")
    da.rectangle((536, 624, 1000, 900), fill="#b21c18", outline="#f2f3ee", width=8)
    da.text((768, 720), "CẤP CỨU", font=_font(82, True), fill="#ffffff", anchor="mm")
    da.text((768, 822), "115 · AN SINH", font=_font(42, True), fill="#ffdfd2", anchor="mm")
    amb = BS.add_paper_grain(amb, seed=9570, foxing=0.22)
    amb.save(PRINTS / "ambulance_graphics.png", optimize=True)

    # 5. Across-the-Street Vietnamese Shophouse Signboards (1024x512 -> top & bottom units)
    sh = Image.new("RGB", (1024, 512), "#1b4540")
    ds = ImageDraw.Draw(sh)
    # Top half: Fictional neighborhood pharmacy across hospital gate
    ds.rectangle((8, 8, 1016, 248), fill="#1a4a44", outline="#e6e2cf", width=6)
    ds.rectangle((38, 52, 158, 172), fill="#ece9da")
    ds.rectangle((82, 68, 114, 156), fill="#1b7444")
    ds.rectangle((54, 96, 142, 128), fill="#1b7444")
    ds.text((575, 96), "NHÀ THUỐC TÂN DƯỢC MINH TÂM", font=_font(48, True), fill="#f2efe0", anchor="mm")
    ds.text((575, 176), "BÁN LẺ THEO ĐƠN  ·  VẬT TƯ Y TẾ  ·  MỞ CỬA 06:00 – 22:00", font=_font(24, False), fill="#c7dbd1", anchor="mm")
    # Bottom half: Fictional hospital-gate porridge & tea eatery
    ds.rectangle((8, 264, 1016, 504), fill="#7b2920", outline="#e8d39c", width=6)
    ds.text((512, 348), "CHÁO DINH DƯỠNG · CƠM BÌNH DÂN", font=_font(50, True), fill="#f6e9c8", anchor="mm")
    ds.text((512, 430), "TRÀ ĐÁ · NƯỚC SÔI · PHỤC VỤ NGƯỜI NHÀ BỆNH NHÂN", font=_font(25, False), fill="#e8cfa8", anchor="mm")
    sh = BS.add_paper_grain(sh, seed=9580, foxing=0.62)
    sh.save(PRINTS / "shop_signs.png", optimize=True)
    print("[REALISM] Generated XRayChestFilm, Sign_Loc02Directory, MonitorECG_{B,R}, ambulance_graphics & shop_signs")


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    PRINTS.mkdir(parents=True, exist_ok=True)
    build_corrugated_roof_pbr()
    build_rooftop_and_exterior_concrete()
    build_realism_decals()
    build_medical_and_world_prints()
    print("[WORLD REALISM SURFACES COMPLETE]")


if __name__ == "__main__":
    main()
