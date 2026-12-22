"""Exterior Landscape, Urban Nightscape & Hero Ambulance Blender 4.5 Cycles PBR Kit.

Builds & Cycles-bakes 5 museum-grade exterior assets into Prototype/Assets/CTCC/Art/Meshes/ & Textures/:
  1. CTCC_PROP_VintageAmbulance   -> CAMPUS_Ambulance (2048² B/R + Glass/FrostedGlass/WarmGlow/CrimsonGlow)
  2. CTCC_ENV_StreetShophouse     -> CAMPUS_Shophouse (2048² B/R + WarmGlow/FrostedGlass)
  3. CTCC_ENV_CourtyardPlanter    -> CAMPUS_Planter   (1024² B/R)
  4. CTCC_ENV_GardenBollard       -> CAMPUS_Bollard   (1024² B/R + WarmGlow)
  5. CTCC_LOC01_PorticoDetails    -> LOC01_PorticoDetails (1024² B/R, separate_parts: EntryMat + UmbrellaStand)

Also re-bakes CTCC_PROP_CommuterMotorbike with updated weathered pearl-ivory leg-shield shader.
Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/world_realism/build_exterior_realism_kit.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
sys.path.insert(0, str(HERE.parent / "loc02"))
sys.path.insert(0, str(HERE.parent / "loc01"))

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import loc01_lib as L  # noqa: E402
import aaa_detail_lib as AD  # noqa: E402

ROOT = C.ROOT
SRC_DIR = ROOT / "ArtSource" / "Blender" / "WorldRealism"
RENDER_DIR = ROOT / "output" / "world-realism-upgrade" / "blender-renders"
PRINT_DIR = ROOT / "ArtSource" / "WorldRealism" / "prints"
SRC_DIR.mkdir(parents=True, exist_ok=True)
RENDER_DIR.mkdir(parents=True, exist_ok=True)

H.SRC_DIR = SRC_DIR
H.RENDER_DIR = RENDER_DIR
H.PRINT_DIR = PRINT_DIR


# --------------------------------------------------------------------------------------
# Additional Calibrated Exterior Automotive & Urban Shaders
# --------------------------------------------------------------------------------------

def _k_amb_white(b, A, P, gv, rnd, edge, cav):
    """Glossy 1990s Vietnamese ambulance white enamel: clean clinic-white in B,
    rain-streaked road grime & wheel-well mud splatter in R."""
    pz = b.sep(P)[2]
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 5.5, 5.5, 0.6), 3.0, 4, 0.65), 0.48, 0.78)
    mud = b.math("MULTIPLY", b.mapr(pz, 0.62, 0.24), b.mapr(b.noise(P, 14.0, 4, 0.68), 0.42, 0.78))
    col_b = H.srgb(0.84, 0.85, 0.82)
    col_r = H.srgb(0.68, 0.70, 0.67)
    col_r = b.mix(col_r, H.srgb(0.28, 0.29, 0.25), b.math("MULTIPLY", streaks, 0.48))
    col_r = b.mix(col_r, H.srgb(0.22, 0.19, 0.14), b.math("MULTIPLY", mud, 0.72))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.18, 0.19, 0.18), b.math("MULTIPLY", cav, b.mixf(0.22, 0.48, A)))
    rough = b.mixf(0.20, b.mixf(0.32, 0.72, mud), A)
    return base, rough, 0.14, b.math("MULTIPLY", b.noise(P, 90.0, 3), 0.08), 0.06


def _k_amb_red(b, A, P, gv, rnd, edge, cav):
    """Vietnamese 115 emergency crimson lacquer stripe & cross accent."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 6.0, 6.0, 0.65), 3.2, 4, 0.62), 0.50, 0.78)
    col_b = H.srgb(0.68, 0.11, 0.10)
    col_r = b.mix(H.srgb(0.48, 0.095, 0.085), H.srgb(0.26, 0.08, 0.07), b.math("MULTIPLY", streaks, 0.50))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.04, 0.04), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.24, 0.42, A), 0.12, b.math("MULTIPLY", b.noise(P, 90.0, 2), 0.06), 0.06


def _k_amber_lens(b, A, P, gv, rnd, edge, cav):
    """Turn-signal / marker amber polycarbonate lens."""
    return H.srgb(0.85, 0.46, 0.06), 0.16, 0.05, 0.0, 0.02


def _k_shutter_steel(b, A, P, gv, rnd, edge, cav):
    """Weathered Vietnamese painted grey-teal corrugated roll-down shop shutter (cửa cuốn)."""
    pz = b.sep(P)[2]
    slats = b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 78.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(L._streak_coord(b, P, 4.0, 4.0, 0.6), 3.5, 4, 0.66), 0.54, 0.80)
    col_b = b.mix(H.srgb(0.32, 0.40, 0.40), H.srgb(0.42, 0.50, 0.49), slats)
    col_r = b.mix(H.srgb(0.20, 0.25, 0.26), H.srgb(0.28, 0.34, 0.34), slats)
    col_r = b.mix(col_r, H.srgb(0.28, 0.15, 0.09), b.math("MULTIPLY", rust, 0.65))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.10, 0.12, 0.12), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.38, 0.56, A), b.mixf(0.45, 0.32, A), slats, 0.35


def _k_shop_stucco_sage(b, A, P, gv, rnd, edge, cav):
    """Weathered Vietnamese residential shophouse pale sage-blue stucco."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 4.8, 4.8, 0.5), 2.8, 5, 0.64), 0.46, 0.78)
    broad = b.noise(P, 2.6, 4, 0.56)
    col_b = b.mix(H.srgb(0.56, 0.65, 0.62), H.srgb(0.67, 0.74, 0.70), b.mapr(broad, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.34, 0.40, 0.39), H.srgb(0.44, 0.50, 0.48), b.mapr(broad, 0.22, 0.78))
    col_r = b.mix(col_r, H.srgb(0.16, 0.20, 0.18), b.math("MULTIPLY", streaks, 0.65))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.12, 0.14, 0.13), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.76, 0.64, A), 0.0, b.noise(P, 48.0, 4), 0.28


def _k_awning_blue(b, A, P, gv, rnd, edge, cav):
    """Faded Vietnamese blue-teal corrugated shop rain awning (mái tôn hiên)."""
    px = b.sep(P)[0]
    rib = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 52.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(P, 6.0, 4, 0.65), 0.58, 0.82)
    col_b = b.mix(H.srgb(0.14, 0.29, 0.42), H.srgb(0.20, 0.38, 0.52), rib)
    col_r = b.mix(H.srgb(0.10, 0.19, 0.27), H.srgb(0.15, 0.26, 0.35), rib)
    col_r = b.mix(col_r, H.srgb(0.28, 0.16, 0.09), b.math("MULTIPLY", rust, 0.55))
    return b.mix(col_b, col_r, A), b.mixf(0.36, 0.46, A), 0.38, rib, 0.32


def _k_rubber_mat(b, A, P, gv, rnd, edge, cav):
    """Heavy wet black ribbed/honeycomb Vietnamese rubber entrance doormat."""
    cell = b.voronoi(b.vmath("SCALE", P, 1.0, out="Vector"), 44.0, "F1", 0.0, "Distance")
    rib = b.mapr(cell, 0.32, 0.44, 0.0, 1.0)
    mud = b.mapr(b.noise(P, 8.0, 4, 0.65), 0.48, 0.78)
    base = b.mix(H.srgb(0.055, 0.058, 0.058), H.srgb(0.105, 0.108, 0.105), rib)
    base = b.mix(base, H.srgb(0.16, 0.14, 0.10), b.math("MULTIPLY", mud, b.mixf(0.18, 0.55, A)))
    rough = b.mixf(0.62, 0.34, A)  # wet rain sheen in R!
    return base, rough, 0.0, rib, 0.45


H.KINDS.update({
    "amb_white":       _k_amb_white,
    "amb_red":         _k_amb_red,
    "amber_lens":      _k_amber_lens,
    "shutter_steel":   _k_shutter_steel,
    "shop_stucco_sage": _k_shop_stucco_sage,
    "awning_blue":     _k_awning_blue,
    "rubber_mat":      _k_rubber_mat,
})


# --------------------------------------------------------------------------------------
# 1. Museum-Grade 1995-2002 Vietnamese Hospital Ambulance Van (CTCC_PROP_VintageAmbulance)
#    Exact footprint matching build_campus_kit.py: L=5.08m along Y (front=-Y), W=1.94m, H=2.34m, base Z=0!
# --------------------------------------------------------------------------------------

def _add_amb_wheel(objs, name, x_center, y_pos, flip_x=1.0):
    """Sculpted van wheel: treaded rubber tire, deep concave steel rim, center hubcap & 5 lug nuts."""
    cz = 0.355
    r_out, r_rim, w_half = 0.355, 0.215, 0.112
    # Toroidal treaded tire profile rotated around Y so axle runs along X
    prof = []
    segs = 14
    rm = (r_out + r_rim) * 0.50
    rt = (r_out - r_rim) * 0.52
    for i in range(segs + 1):
        a = i * math.tau / segs
        rr = rm + math.cos(a) * rt
        hh = math.sin(a) * w_half
        prof.append((rr, hh))
    objs.append(H.lathe(f"{name}_Tire", prof, (x_center, y_pos, cz), "ext_moto_tire", seg=28, rot=(0, math.radians(90), 0)))
    # Recessed stamped-steel wheel rim disc
    rim_prof = [
        (0.0, flip_x * 0.03), (0.068, flip_x * 0.045), (0.082, flip_x * 0.025),
        (0.155, flip_x * 0.015), (0.195, flip_x * 0.065), (r_rim + 0.008, flip_x * 0.072),
        (r_rim + 0.008, -flip_x * 0.072), (0.0, -flip_x * 0.04)
    ]
    objs.append(H.lathe(f"{name}_Rim", rim_prof, (x_center, y_pos, cz), "ext_moto_alu", seg=22, rot=(0, math.radians(90), 0)))
    # Center black dust cap & 5 chrome lug nuts on outward side
    objs.append(H.cyl(f"{name}_Cap", (x_center, y_pos, cz), (x_center + flip_x * 0.068, y_pos, cz), 0.042, "plastic_black", seg=12))
    for k in range(5):
        ang = k * math.tau / 5.0
        lx = x_center + flip_x * 0.046
        ly = y_pos + math.cos(ang) * 0.075
        lz = cz + math.sin(ang) * 0.075
        objs.append(H.cyl(f"{name}_Lug_{k}", (lx, ly, lz), (lx + flip_x * 0.016, ly, lz), 0.010, "ext_moto_chrome", seg=6))


def build_vintage_ambulance_hero():
    """Museum-grade 1995-2002 Vietnamese hospital emergency van (CẤP CỨU 115 · BỆNH VIỆN AN SINH).
    Front faces -Y, Length 5.08m (Y in [-2.54..+2.54]), Width 1.94m, Height 2.34m, base at Z=0."""
    body = []
    pass_objs = []

    # 1. Undercarriage chassis, axles, muffler & 4 detailed wheels with rubber mudflaps!
    body.append(H.box("ChassisFrame", (0.0, 0.02, 0.34), (1.42, 4.46, 0.16), "ext_moto_exhaust", bevel=0.01))
    body.append(H.cyl("RearAxle", (-0.82, 1.48, 0.355), (0.82, 1.48, 0.355), 0.055, "ext_moto_exhaust", seg=10))
    body.append(H.cyl("FrontAxle", (-0.82, -1.52, 0.355), (0.82, -1.52, 0.355), 0.048, "ext_moto_exhaust", seg=10))
    body.append(H.cyl("ExhaustTip", (0.58, 1.78, 0.25), (0.58, 2.48, 0.23), 0.032, "ext_moto_exhaust", seg=10))
    for sx, flip in ((-0.86, -1.0), (0.86, 1.0)):
        for wy in (-1.52, 1.48):
            _add_amb_wheel(body, f"W_{sx:+.1f}_{wy:+.1f}", sx, wy, flip_x=flip)
            # Molded black rubber wheel-arch flare & trailing mudflap!
            arch_pts = [(sx + flip * 0.08, wy + math.cos(a) * 0.415, 0.355 + math.sin(a) * 0.415)
                        for a in [math.radians(15 + k * 15) for k in range(11)]]
            body.append(H.pipe(f"ArchFlare_{sx:+.1f}_{wy:+.1f}", arch_pts, 0.034, "ext_moto_tire", res=3))
            body.append(H.box(f"Mudflap_{sx:+.1f}_{wy:+.1f}", (sx + flip * 0.02, wy + 0.42, 0.23), (0.24, 0.022, 0.26), "rubber", bevel=0.004))

    # 2. Sculpted Multi-Section Van Fuselage (tapered cab nose, recessed window beltline, rounded high roof!)
    # Lower side sill & rocker skirt (Z = 0.34..1.14) — split cleanly around wheel wells so wheels read in 3D!
    body.append(H.box("BodyCenterLower", (0.0, 0.0, 0.76), (1.90, 2.18, 0.80), "amb_white", bevel=0.038, seg=3))
    body.append(H.box("BodyFrontLower", (0.0, -2.18, 0.74), (1.88, 0.56, 0.74), "amb_white", bevel=0.035, seg=3))
    body.append(H.box("BodyRearLower", (0.0, 2.18, 0.76), (1.88, 0.62, 0.80), "amb_white", bevel=0.035, seg=3))
    body.append(H.box("BodyMidWheelArchBelt", (0.0, 0.0, 0.98), (1.90, 4.92, 0.36), "amb_white", bevel=0.028, seg=2))
    # Dark rubber lower body rub-strip molding along both sides
    for sx in (-0.955, 0.955):
        body.append(H.box(f"RubStripMid_{sx:+.2f}", (sx, -0.02, 0.66), (0.028, 2.16, 0.068), "rubber", bevel=0.006))
        body.append(H.box(f"RubStripRear_{sx:+.2f}", (sx, 2.16, 0.66), (0.028, 0.56, 0.068), "rubber", bevel=0.006))

    # Bold recessed crimson ambulance waist stripe wrapping front, rear & sides cleanly WITHOUT crossing SideSign!
    body.append(H.box("RedWaistFront", (0.0, -1.78, 0.94), (1.922, 1.42, 0.125), "amb_red", bevel=0.006))
    body.append(H.box("RedWaistRear", (0.0, 1.80, 0.94), (1.922, 1.38, 0.125), "amb_red", bevel=0.006))
    # Subtle lower crimson rocker accent bar below SideSign spanning full wheel-base
    for sx in (-0.954, 0.954):
        body.append(H.box(f"RedRocker_{sx:+.2f}", (sx, 0.02, 0.56), (0.022, 2.08, 0.045), "amb_red", bevel=0.004))

    # Upper greenhouse & tapered high-top medical cabin (Z = 1.14..2.06)
    # Recessed interior core so window openings have real dark depth + visible dashboard & seats!
    body.append(H.box("CabinDarkCore", (0.0, 0.12, 1.54), (1.68, 4.30, 0.78), "plastic_black", bevel=0.01))
    # Interior cab dashboard, steering wheel & twin seats visible through front windshield!
    body.append(H.box("CabDash", (0.0, -1.78, 1.24), (1.56, 0.34, 0.24), "steel_dark", bevel=0.015))
    sw_pts = [(-0.42 + math.cos(a) * 0.16, -1.56 + math.sin(a) * 0.05, 1.38 + math.sin(a) * 0.16)
              for a in [k * math.tau / 14 for k in range(14)]]
    body.append(H.pipe("SteeringWheel", sw_pts, 0.016, "rubber", res=3, cyclic=True))
    for sx in (-0.42, 0.42):
        body.append(H.box(f"CabSeatBack_{sx:+.2f}", (sx, -1.16, 1.42), (0.44, 0.12, 0.52), "steel_dark", bevel=0.025))
        body.append(H.box(f"CabHeadrest_{sx:+.2f}", (sx, -1.16, 1.74), (0.24, 0.09, 0.16), "steel_dark", bevel=0.02))

    # Sculpted exterior pillars (A, B, C, D) + high rounded ambulance roof cap + rain drip gutters!
    body.append(H.box("RoofCapMain", (0.0, 0.24, 1.98), (1.78, 4.38, 0.22), "amb_white", bevel=0.055, seg=3))
    body.append(H.box("RoofHighTop", (0.0, 0.46, 2.09), (1.56, 3.68, 0.12), "amb_white", bevel=0.036, seg=3))
    # Sloped A-pillars framing windshield (Y = -2.28..-1.88, Z = 1.14..1.94)
    for sx in (-0.84, 0.84):
        body.append(H.cyl(f"APillar_{sx:+.2f}", (sx, -2.32, 1.14), (sx * 0.96, -1.84, 1.94), 0.058, "amb_white", seg=10))
        # B-pillar, C-pillar, D-pillar & upper side window header rails
        body.append(H.box(f"BPillar_{sx:+.2f}", (sx, -0.84, 1.54), (0.14, 0.16, 0.82), "amb_white", bevel=0.012))
        body.append(H.box(f"CPillar_{sx:+.2f}", (sx, 0.86, 1.54), (0.14, 0.24, 0.82), "amb_white", bevel=0.012))
        body.append(H.box(f"DPillar_{sx:+.2f}", (sx, 2.38, 1.54), (0.16, 0.26, 0.82), "amb_white", bevel=0.016))
        body.append(H.box(f"SideHeader_{sx:+.2f}", (sx, 0.26, 1.88), (0.14, 4.32, 0.14), "amb_white", bevel=0.014))
        # Chrome rain drip rail running along roofline
        body.append(H.box(f"DripRail_{sx:+.2f}", (sx * 1.045, 0.26, 1.90), (0.025, 4.38, 0.026), "ext_moto_chrome", bevel=0.003))
        # Side door seams, sliding door track & exterior matte black door handles
        body.append(H.box(f"SlideTrack_{sx:+.2f}", (sx * 1.09, 1.44, 1.08), (0.024, 1.32, 0.038), "steel_dark", bevel=0.004))
        body.append(H.box(f"CabHandle_{sx:+.2f}", (sx * 1.12, -1.04, 1.08), (0.036, 0.15, 0.042), "plastic_black", bevel=0.006))
        body.append(H.box(f"SlideHandle_{sx:+.2f}", (sx * 1.12, -0.62, 1.08), (0.036, 0.15, 0.042), "plastic_black", bevel=0.006))
        # Wing mirrors on dual tubular steel brackets!
        body.append(H.pipe(f"MirrorArm_{sx:+.2f}", [
            (sx * 1.08, -1.86, 1.24), (sx * 1.26, -1.94, 1.26), (sx * 1.26, -1.94, 1.56), (sx * 1.06, -1.86, 1.56)
        ], 0.011, "steel_dark", res=3))
        body.append(H.box(f"MirrorHousing_{sx:+.2f}", (sx * 1.29, -1.95, 1.42), (0.055, 0.125, 0.24), "plastic_black", bevel=0.012))

    # Sloped recessed windshield + black rubber seal + twin wiper blades!
    body.append(H.box("WindshieldFrame", (0.0, -2.08, 1.54), (1.66, 0.07, 0.78), "rubber", bevel=0.01, rot=(math.radians(-27), 0, 0)))
    pass_objs.append(H.box("WindshieldGlass", (0.0, -2.09, 1.54), (1.56, 0.024, 0.70), "Glass", bevel=0.0, rot=(math.radians(-27), 0, 0)))
    for wx in (-0.34, 0.28):
        body.append(H.cyl(f"WiperArm_{wx:+.2f}", (wx, -2.28, 1.21), (wx + 0.34, -2.14, 1.44), 0.007, "plastic_black", seg=6))

    # Side cab glass & frosted medical-bay windows + rubber surrounds (with pale milk-frosted inner backing!)
    for sx in (-0.88, 0.88):
        inward = -1.0 if sx > 0 else 1.0
        body.append(H.box(f"CabWinFrame_{sx:+.2f}", (sx, -1.42, 1.50), (0.05, 0.96, 0.62), "rubber", bevel=0.006))
        pass_objs.append(H.box(f"CabWinGlass_{sx:+.2f}", (sx, -1.42, 1.50), (0.02, 0.88, 0.54), "Glass", bevel=0.0))
        body.append(H.box(f"BayWinFrameA_{sx:+.2f}", (sx, 0.01, 1.52), (0.05, 1.44, 0.58), "rubber", bevel=0.006))
        body.append(H.box(f"BayWinFrostA_{sx:+.2f}", (sx + inward * 0.024, 0.01, 1.52), (0.012, 1.34, 0.48), "amb_white", bevel=0.0))
        pass_objs.append(H.box(f"BayWinGlassA_{sx:+.2f}", (sx, 0.01, 1.52), (0.02, 1.36, 0.50), "FrostedGlass", bevel=0.0))
        body.append(H.box(f"BayWinFrameB_{sx:+.2f}", (sx, 1.62, 1.52), (0.05, 1.24, 0.58), "rubber", bevel=0.006))
        body.append(H.box(f"BayWinFrostB_{sx:+.2f}", (sx + inward * 0.024, 1.62, 1.52), (0.012, 1.14, 0.48), "amb_white", bevel=0.0))
        pass_objs.append(H.box(f"BayWinGlassB_{sx:+.2f}", (sx, 1.62, 1.52), (0.02, 1.16, 0.50), "FrostedGlass", bevel=0.0))

    # Printed high-res side medical signage panels ('CẤP CỨU 115 · BỆNH VIỆN ĐA KHOA AN SINH' + Red Cross!)
    # Mathematically verified: axis='X' u runs along +Y -> viewer right is +Y for facing=+1 (flip_u=False) and -Y for facing=-1 (flip_u=True)!
    for sx, facing in ((-0.964, -1), (0.964, 1)):
        body.append(H.print_quad(f"SideSign_{sx:+.2f}", (sx, 0.02, 0.90), (2.06, 0.56),
                                 axis="X", kind="print:ambulance_graphics",
                                 uv_rect=(0.01, 0.52, 0.99, 0.99), facing=facing, flip_u=(facing < 0)))

    # 3. Sculpted Front Fascia: Recessed Slatted Grille, Dual Headlamps + Amber Turn Signals, Heavy Bumper & Plate!
    body.append(H.box("FrontNoseSlope", (0.0, -2.38, 1.06), (1.84, 0.24, 0.34), "amb_white", bevel=0.025, rot=(math.radians(-16), 0, 0)))
    body.append(H.print_quad("FrontHoodSign", (0.0, -2.515, 1.07), (0.92, 0.24),
                             axis="Y", kind="print:ambulance_graphics",
                             uv_rect=(0.51, 0.08, 0.98, 0.42), facing=-1))
    body.append(H.box("GrilleRecess", (0.0, -2.47, 0.72), (1.12, 0.07, 0.24), "plastic_black", bevel=0.006))
    for gz in (0.64, 0.70, 0.76, 0.80):
        body.append(H.box(f"GrilleSlat_{gz:.2f}", (0.0, -2.50, gz), (1.06, 0.025, 0.016), "ext_moto_chrome", bevel=0.002))
    for lx in (-0.72, 0.72):
        # Recessed chrome headlamp housing + glowing lens + outer amber turn-signal corner!
        body.append(H.box(f"HeadlampBezel_{lx:+.2f}", (lx, -2.47, 0.72), (0.28, 0.07, 0.20), "steel_dark", bevel=0.006))
        pass_objs.append(H.box(f"HeadlampLens_{lx:+.2f}", (lx, -2.502, 0.72), (0.23, 0.02, 0.15), "WarmGlow", bevel=0.003))
        body.append(H.box(f"TurnSignal_{lx:+.2f}", (lx + (0.18 if lx > 0 else -0.18), -2.45, 0.72), (0.09, 0.09, 0.19), "amber_lens", bevel=0.006))
    # Heavy front steel bumper with wraparound ends, rubber overriders & Vietnamese blue plate 29M-115.08!
    body.append(H.box("FrontBumperMain", (0.0, -2.54, 0.39), (1.96, 0.18, 0.20), "steel_dark", bevel=0.016))
    for bx in (-0.54, 0.54):
        body.append(H.box(f"BumperGuard_{bx:+.2f}", (bx, -2.62, 0.40), (0.08, 0.06, 0.22), "rubber", bevel=0.008))
    body.append(H.box("FrontPlateBacking", (0.0, -2.635, 0.38), (0.30, 0.015, 0.20), "steel", bevel=0.002))
    body.append(H.print_quad("FrontPlate", (0.0, -2.645, 0.38), (0.28, 0.185),
                             axis="Y", kind="print:ambulance_graphics",
                             uv_rect=(0.03, 0.07, 0.47, 0.42), facing=-1))

    # 4. Rear Double Ambulance Doors, Step Bumper, Vertical Taillights & Rear Plate!
    body.append(H.box("RearDoorSeam", (0.0, 2.50, 1.22), (0.026, 0.04, 1.54), "rubber", bevel=0.003))
    for sx in (-0.42, 0.42):
        body.append(H.box(f"RearWinFrame_{sx:+.2f}", (sx, 2.48, 1.54), (0.68, 0.05, 0.52), "rubber", bevel=0.006))
        body.append(H.box(f"RearWinFrost_{sx:+.2f}", (sx, 2.46, 1.54), (0.58, 0.012, 0.42), "amb_white", bevel=0.0))
        pass_objs.append(H.box(f"RearWinGlass_{sx:+.2f}", (sx, 2.49, 1.54), (0.60, 0.02, 0.44), "FrostedGlass", bevel=0.0))
    body.append(H.box("RearDoorHandle", (0.08, 2.52, 1.06), (0.06, 0.04, 0.14), "ext_moto_chrome", bevel=0.004))
    for rx in (-0.82, 0.82):
        body.append(H.box(f"TailLampRed_{rx:+.2f}", (rx, 2.50, 0.68), (0.14, 0.06, 0.24), "amb_red", bevel=0.006))
        body.append(H.box(f"TailLampAmber_{rx:+.2f}", (rx, 2.50, 0.85), (0.14, 0.06, 0.10), "amber_lens", bevel=0.005))
    body.append(H.box("RearStepBumper", (0.0, 2.58, 0.38), (1.94, 0.22, 0.16), "steel_dark", bevel=0.014))
    body.append(H.box("RearStepTread", (0.0, 2.61, 0.465), (1.36, 0.14, 0.02), "ext_moto_alu", bevel=0.004))
    body.append(H.print_quad("RearPlate", (-0.42, 2.515, 0.72), (0.28, 0.185),
                             axis="Y", kind="print:ambulance_graphics",
                             uv_rect=(0.03, 0.07, 0.47, 0.42), facing=1, flip_u=True))

    # 5. Rooftop Emergency Rotating Twin Crimson Strobe Lightbar + PA Siren Speaker + Vent Scoop!
    body.append(H.box("LightbarRail", (0.0, -1.28, 2.13), (1.34, 0.28, 0.06), "ext_moto_alu", bevel=0.006))
    for sx in (-0.64, 0.64):
        body.append(H.box(f"LightbarFoot_{sx:+.2f}", (sx, -1.28, 2.06), (0.08, 0.18, 0.10), "steel_dark", bevel=0.004))
    for sx in (-0.44, 0.44):
        pass_objs.append(H.box(f"StrobeDome_{sx:+.2f}", (sx, -1.28, 2.24), (0.42, 0.24, 0.17), "CrimsonGlow", bevel=0.025, seg=3))
    body.append(H.box("SirenSpeakerBox", (0.0, -1.28, 2.23), (0.34, 0.24, 0.15), "ext_moto_chrome", bevel=0.012))
    body.append(H.box("SirenGrille", (0.0, -1.405, 2.23), (0.26, 0.02, 0.10), "plastic_black", bevel=0.003))
    body.append(H.box("RoofVentScoop", (0.0, 0.92, 2.20), (0.46, 0.56, 0.12), "amb_white", bevel=0.022))

    return {"AmbulanceBody": body, "AmbulanceGlass": pass_objs}


# --------------------------------------------------------------------------------------
# 2. Across-the-Street 2-Story Vietnamese Shophouse Row (CTCC_ENV_StreetShophouse)
#    Width 10.0m (X in [-5..+5]), Depth 4.4m (Y in [-2.2..+2.2]), Height 7.6m, front faces +Y!
# --------------------------------------------------------------------------------------

def build_street_shophouse():
    """Twin 1990s Vietnamese narrow shophouses (Nhà thuốc Minh Tâm + Quán Cháo/Cơm bình dân)
    framing South Avenue across from GATE-CONG (visible in B07 look-back C06 & C01/C07!)."""
    body = []
    pass_objs = []

    # Shared concrete curb plinth & side party walls
    body.append(H.box("ShopPlinth", (0.0, 0.0, 0.12), (10.06, 4.52, 0.24), "ext_concrete_washed", bevel=0.012))

    # --- LEFT UNIT (X in [-5.0..0.0]): Pharmacy 'NHÀ THUỐC TÂN DƯỢC MINH TÂM' ---
    body.append(H.box("LeftBody", (-2.50, -0.10, 3.80), (4.96, 4.10, 7.20), "ext_ochre_stucco", bevel=0.016))
    body.append(H.box("LeftParapet", (-2.50, 0.0, 7.55), (5.04, 4.35, 0.42), "ext_concrete_washed", bevel=0.014))
    # Ground floor recessed closed metal roll-down shutter (cửa cuốn) + side pilasters
    for px in (-4.82, -0.18):
        body.append(H.box(f"LPier_{px:.2f}", (px, 1.98, 1.75), (0.36, 0.34, 3.26), "ext_concrete_washed", bevel=0.010))
    body.append(H.box("LShutter", (-2.50, 1.88, 1.62), (4.28, 0.12, 2.98), "shutter_steel", bevel=0.004))
    body.append(H.box("LShutterBox", (-2.50, 1.98, 3.22), (4.36, 0.34, 0.32), "ext_galv_zinc", bevel=0.008))
    # Projecting corrugated iron rain awning (mái tôn hiên) + pipe struts
    body.append(H.box("LAwning", (-2.50, 2.66, 3.24), (4.92, 1.48, 0.06), "awning_blue", bevel=0.004, rot=(math.radians(-16), 0, 0)))
    for ax in (-4.65, -2.50, -0.35):
        body.append(H.cyl(f"LStrut_{ax:.2f}", (ax, 2.08, 2.65), (ax, 3.24, 3.04), 0.022, "ext_iron_wrought", seg=8))
    # Pharmacy weathered signboard fascia (facing +Y toward hospital -> flip_u=True!)
    body.append(H.box("LSignBox", (-2.50, 2.16, 3.84), (4.76, 0.18, 0.96), "ext_galv_zinc", bevel=0.008))
    body.append(H.print_quad("LSignFace", (-2.50, 2.26, 3.84), (4.64, 0.86),
                             axis="Y", kind="print:shop_signs", uv_rect=(0.01, 0.51, 0.99, 0.99), facing=1, flip_u=True))
    # 2nd-floor Vietnamese balcony + iron balustrade + wooden French shutter doors + subtle slatted warm interior glow!
    body.append(H.box("LBalconySlab", (-2.50, 2.38, 4.38), (4.86, 0.92, 0.18), "ext_concrete_washed", bevel=0.010))
    body.append(H.box("LBalRailTop", (-2.50, 2.78, 5.26), (4.80, 0.05, 0.05), "ext_iron_wrought", bevel=0.004))
    for k in range(13):
        bx = -4.75 + k * 0.375
        body.append(H.cyl(f"LBalBar_{k}", (bx, 2.78, 4.46), (bx, 2.78, 5.26), 0.011, "ext_iron_wrought", seg=6))
    body.append(H.box("LFrenchFrame", (-2.50, 1.98, 5.65), (1.88, 0.14, 2.35), "ext_ironwood_wet", bevel=0.006))
    pass_objs.append(H.box("LFrenchGlow", (-2.50, 2.01, 6.08), (1.42, 0.03, 0.78), "WarmGlow", bevel=0.0))
    body.append(H.box("LFrenchMullion", (-2.50, 2.04, 6.08), (0.09, 0.06, 0.84), "ext_ironwood_wet", bevel=0.003))
    for slat_z in (5.82, 5.96, 6.10, 6.24, 6.38):
        body.append(H.box(f"LFrenchTransom_{slat_z:.2f}", (-2.50, 2.045, slat_z), (1.52, 0.04, 0.042), "ext_ironwood_wet", bevel=0.002))
    # Wall AC outdoor box & downspout
    body.append(H.box("L_ACUnit", (-0.88, 2.18, 5.20), (0.78, 0.30, 0.54), "ext_galv_zinc", bevel=0.008))
    body.append(H.cyl("L_Downspout", (-4.88, 2.14, 0.15), (-4.88, 2.14, 7.35), 0.048, "ext_galv_zinc", seg=10))

    # --- RIGHT UNIT (X in [0.0..+5.0]): Eatery 'CHÁO DINH DƯỠNG · CƠM BÌNH DÂN' ---
    body.append(H.box("RightBody", (2.50, -0.15, 3.65), (4.96, 4.00, 6.90), "shop_stucco_sage", bevel=0.016))
    body.append(H.box("RightParapet", (2.50, -0.05, 7.22), (5.04, 4.24, 0.36), "ext_concrete_washed", bevel=0.014))
    for px in (0.18, 4.82):
        body.append(H.box(f"RPier_{px:.2f}", (px, 1.93, 1.70), (0.36, 0.32, 3.18), "ext_concrete_washed", bevel=0.010))
    # Dark interior behind accordion iron gate (cửa xếp sắt!)
    body.append(H.box("RInteriorDark", (2.50, 1.72, 1.60), (4.24, 0.12, 2.94), "plastic_black", bevel=0.0))
    for k in range(15):
        gx = 0.48 + k * 0.29
        body.append(H.box(f"RAccBar_{k}", (gx, 1.88, 1.60), (0.032, 0.04, 2.90), "ext_iron_wrought", bevel=0.003))
    for hz in (0.65, 1.60, 2.55):
        body.append(H.box(f"RAccCross_{hz:.2f}", (2.50, 1.89, hz), (4.24, 0.03, 0.035), "ext_iron_wrought", bevel=0.003))
    # Corrugated rain awning + weathered red eatery signboard
    body.append(H.box("RAwning", (2.50, 2.58, 3.18), (4.90, 1.42, 0.06), "ext_galv_zinc", bevel=0.004, rot=(math.radians(-18), 0, 0)))
    body.append(H.box("RSignBox", (2.50, 2.10, 3.76), (4.72, 0.18, 0.92), "ext_iron_wrought", bevel=0.008))
    body.append(H.print_quad("RSignFace", (2.50, 2.20, 3.76), (4.60, 0.82),
                             axis="Y", kind="print:shop_signs", uv_rect=(0.01, 0.01, 0.99, 0.49), facing=1, flip_u=True))
    # 2nd-floor steel security-cage window (chuồng cọp) + concrete rain hood
    body.append(H.box("RWinHood", (2.50, 2.18, 6.22), (2.74, 0.56, 0.10), "ext_concrete_washed", bevel=0.008, rot=(math.radians(-6), 0, 0)))
    body.append(H.box("RWinSill", (2.50, 2.02, 4.74), (2.60, 0.32, 0.09), "ext_concrete_washed", bevel=0.006))
    body.append(H.box("RWinFrame", (2.50, 1.88, 5.48), (2.42, 0.10, 1.44), "ext_ironwood_wet", bevel=0.004))
    pass_objs.append(H.box("RWinGlass", (2.50, 1.90, 5.48), (2.26, 0.03, 1.30), "FrostedGlass", bevel=0.0))
    for k in range(9):
        gx = 1.42 + k * 0.27
        body.append(H.cyl(f"RGrille_{k}", (gx, 1.96, 4.78), (gx, 1.96, 6.18), 0.010, "ext_iron_wrought", seg=6))
    # Small dim warm doorway porch bulb tucked under awning
    pass_objs.append(H.sphere("ShopPorchBulb", (-2.50, 2.18, 3.06), (0.09, 0.09, 0.11), "WarmGlow", seg=10, rings=6))

    return {"ShophouseBody": body, "ShophouseGlass": pass_objs}


# --------------------------------------------------------------------------------------
# 3. Raised Vietnamese Red-Brick & Washed-Stone Tree Planter Curb (CTCC_ENV_CourtyardPlanter)
#    2.36 x 2.36 m square perimeter curb, H = 0.40 m, filled w/ sculpted damp humus soil mound!
# --------------------------------------------------------------------------------------

def build_courtyard_planter():
    objs = []
    span = 2.32
    half = span * 0.5
    wall_t = 0.20
    wall_h = 0.34
    # 4 brick perimeter curb walls + 4 slightly taller beveled corner piers
    for sy in (-half + wall_t * 0.5, half - wall_t * 0.5):
        objs.append(H.box(f"PlanterBrickX_{sy:+.2f}", (0.0, sy, wall_h * 0.5), (span - 0.12, wall_t, wall_h), "ext_brick_1987", bevel=0.008))
        objs.append(H.box(f"PlanterCapX_{sy:+.2f}", (0.0, sy, wall_h + 0.035), (span + 0.06, wall_t + 0.08, 0.075), "ext_concrete_washed", bevel=0.010))
    for sx in (-half + wall_t * 0.5, half - wall_t * 0.5):
        objs.append(H.box(f"PlanterBrickY_{sx:+.2f}", (sx, 0.0, wall_h * 0.5), (wall_t, span - wall_t * 2.0, wall_h), "ext_brick_1987", bevel=0.008))
        objs.append(H.box(f"PlanterCapY_{sx:+.2f}", (sx, 0.0, wall_h + 0.035), (wall_t + 0.08, span - wall_t * 2.0 + 0.06, 0.075), "ext_concrete_washed", bevel=0.010))
    for sx in (-half + 0.11, half - 0.11):
        for sy in (-half + 0.11, half - 0.11):
            objs.append(H.box(f"CornerPier_{sx:+.1f}_{sy:+.1f}", (sx, sy, 0.21), (0.28, 0.28, 0.42), "ext_concrete_washed", bevel=0.012))

    # Sculpted damp tropical root-mound earth filling interior cleanly (rises slightly to Z=0.31 at center)
    def soil_fn(u, v):
        x = (u - 0.5) * (span - wall_t * 1.9)
        y = (v - 0.5) * (span - wall_t * 1.9)
        r2 = (x * x + y * y) / (half * half)
        z = 0.28 - 0.06 * r2 + 0.018 * math.sin(u * 9.0) * math.cos(v * 9.0)
        return (x, y, max(0.18, z))

    objs.append(H.sculpted_grid("SoilMound", 10, 10, soil_fn, "ext_wet_soil", thickness=0.04))
    return objs


# --------------------------------------------------------------------------------------
# 4. Vietnamese Hospital Courtyard Pathway Lantern Bollard (CTCC_ENV_GardenBollard)
#    Height 0.88 m, base at Z=0
# --------------------------------------------------------------------------------------

def build_garden_bollard():
    k = AD.Kit("hero")
    body = []
    glow = []
    # Stepped chamfered concrete base pad with bevelled cap, anchor bolts and drip groove
    body.append(k.box("BollardPlinth", (0.0, 0.0, 0.036), (0.27, 0.27, 0.072), "ext_concrete_washed", bevel=0.012, seg=2))
    body.append(k.box("BollardPlinthCap", (0.0, 0.0, 0.080), (0.235, 0.235, 0.022), "ext_concrete_washed", bevel=0.008, seg=1))
    body.append(k.box("BollardPlinthDrip", (0.0, 0.0, 0.092), (0.205, 0.205, 0.010), "ext_iron_wrought", bevel=0.003, seg=1))
    # Four slotted anchor bolts through the cast base flange into the concrete pad
    for sx in (-1, 1):
        for sy in (-1, 1):
            body.append(k.cyl(f"BaseFlangeBolt_{sx:+d}{sy:+d}", (sx * 0.088, sy * 0.088, 0.091),
                              (sx * 0.088, sy * 0.088, 0.104), 0.0125, "ext_iron_wrought", seg=6))
            AD.screw(k, body, f"BaseAnchorScr_{sx:+d}{sy:+d}", (sx * 0.088, sy * 0.088, 0.104), (0, 0, 1),
                     mat="steel_dark", r=0.009, h=0.003, slot_mat="steel", seg=8)
    # Octagonal cast-iron base flange with drip skirt
    body.append(k.lathe("BollardFlange", [
        (0.0, 0.092), (0.108, 0.092), (0.112, 0.102), (0.100, 0.116), (0.082, 0.128), (0.0, 0.128)
    ], (0.0, 0.0, 0.0), "ext_iron_wrought", seg=16))
    # Cast-iron pedestal flare with stepped bead rings
    body.append(k.lathe("BollardPost", [
        (0.0, 0.126), (0.082, 0.126), (0.078, 0.150), (0.064, 0.180), (0.056, 0.230),
        (0.0525, 0.300), (0.0525, 0.555), (0.056, 0.575), (0.075, 0.610), (0.088, 0.640),
        (0.0, 0.640)
    ], (0.0, 0.0, 0.0), "ext_iron_wrought", seg=20))
    for zi, (z, rr) in enumerate(((0.156, 0.080), (0.232, 0.060), (0.300, 0.058), (0.550, 0.059),
                                  (0.605, 0.078), (0.636, 0.091))):
        body.append(k.cyl(f"PostBeadRing_{zi}", (0, 0, z - 0.007), (0, 0, z + 0.007), rr, "ext_iron_wrought", seg=20))
    # Eight half-round cast fluting ribs along the shaft
    for fi in range(8):
        ang = fi * math.tau / 8.0 + math.tau / 16.0
        fx, fy = math.cos(ang), math.sin(ang)
        body.append(k.pipe(f"PostFlute_{fi}", [(fx * 0.0525, fy * 0.0525, 0.318),
                                               (fx * 0.0530, fy * 0.0530, 0.535)], 0.0065,
                           "ext_iron_wrought", res=3))
    # Cast pedestal access door on front (-Y) with barrel hinges, slotted screws and keyhole
    body.append(k.box("AccessDoor", (0.0, -0.0565, 0.405), (0.068, 0.012, 0.150), "ext_iron_wrought",
                      bevel=0.006, seg=2))
    AD.rect_ring(k, body, "AccessDoorBead", 0.0, -0.0630, 0.405, 0.054, 0.132, 0.008, 0.004,
                 "ext_iron_wrought", bevel=0.0015, seg=1, side="Y")
    for hx in (-0.0375,):
        for hz in (0.360, 0.450):
            body.append(k.cyl(f"AccessHinge_{hz:.3f}", (hx, -0.060, hz - 0.016), (hx, -0.060, hz + 0.016),
                              0.0075, "ext_iron_wrought", seg=8))
    AD.screw(k, body, "AccessLockScr", (0.014, -0.0642, 0.405), (0, -1, 0), mat="steel_dark", r=0.0065, h=0.0022,
             slot_mat="steel", seg=8)
    body.append(k.box("AccessKeySlot", (0.014, -0.0638, 0.405), (0.003, 0.0018, 0.012), "steel", bevel=0.0, seg=1))
    # Raised cast sleeve band + bolted cast ID plate on the front of the upper shaft
    body.append(k.cyl("PostSaddleBand", (0.0, 0.0, 0.488), (0.0, 0.0, 0.532), 0.0575, "ext_iron_wrought", seg=20))
    for zi in (0.490, 0.530):
        body.append(k.cyl(f"PostBandLip_{zi:.3f}", (0, 0, zi - 0.003), (0, 0, zi + 0.003), 0.0605, "ext_iron_wrought",
                          seg=20))
    body.append(k.box("PostIdPlate", (0.0, -0.0595, 0.510), (0.084, 0.006, 0.032), "steel_dark",
                      bevel=0.002, seg=1))
    for sx in (-0.033, 0.033):
        AD.rivet(k, body, f"PostIdRivet_{sx:+.3f}", (sx, -0.0628, 0.510), (0, -1, 0), mat="steel_dark", r=0.0038,
                 h=0.002, seg=8)
        body.append(k.box(f"PostIdClamp_{sx:+.3f}", (sx, -0.0585, 0.510), (0.010, 0.004, 0.044), "ext_iron_wrought",
                          bevel=0.0015, seg=1))
    # Lantern gallery ring, frosted glass lens with bottom/top clamp beads and 6 slender cage ribs
    body.append(k.cyl("LanternSeatRing", (0, 0, 0.638), (0, 0, 0.652), 0.080, "ext_iron_wrought", seg=20))
    glow.append(k.cyl("BollardLens", (0.0, 0.0, 0.652), (0.0, 0.0, 0.800), 0.063, "WarmGlow", seg=18))
    body.append(k.cyl("LensBottomClamp", (0, 0, 0.648), (0, 0, 0.662), 0.068, "ext_iron_wrought", seg=18))
    body.append(k.cyl("LensTopClamp", (0, 0, 0.792), (0, 0, 0.806), 0.070, "ext_iron_wrought", seg=18))
    for ci in range(6):
        a = ci * math.tau / 6.0
        px, py = math.cos(a) * 0.073, math.sin(a) * 0.073
        body.append(k.cyl(f"CageRib_{ci}", (px, py, 0.648), (px, py, 0.810), 0.0065, "ext_iron_wrought", seg=6))
        # small collar knuckles where ribs meet the clamps
        for zc in (0.662, 0.792):
            body.append(k.cyl(f"CageRibKnuckle_{ci}_{zc:.3f}", (px * 1.02, py * 1.02, zc - 0.005),
                              (px * 1.02, py * 1.02, zc + 0.005), 0.0095, "ext_iron_wrought", seg=6))
    # Overhanging pagoda rain cap: stepped eave, rolled lip bead and finial knob
    body.append(k.lathe("BollardCap", [
        (0.0, 0.800), (0.102, 0.796), (0.132, 0.790), (0.138, 0.806), (0.130, 0.816),
        (0.086, 0.850), (0.046, 0.872), (0.022, 0.884), (0.0, 0.886)
    ], (0.0, 0.0, 0.0), "ext_iron_wrought", seg=24))
    body.append(k.lathe("BollardCapRoll", [(0.0, 0.806), (0.140, 0.806), (0.144, 0.812), (0.138, 0.820),
                                           (0.0, 0.820)], (0.0, 0.0, 0.0), "ext_iron_wrought", seg=24))
    body.append(k.sphere("BollardFinial", (0.0, 0.0, 0.891), (0.040, 0.040, 0.036), "ext_iron_wrought", seg=14, rings=8))
    body.append(k.cyl("BollardFinialNeck", (0, 0, 0.878), (0, 0, 0.890), 0.012, "ext_iron_wrought", seg=10))
    # small drip notches under the eave (rain runoff)
    for di in range(4):
        a = di * math.tau / 4.0 + math.pi / 4.0
        body.append(k.box(f"EaveDrip_{di}", (math.cos(a) * 0.112, math.sin(a) * 0.112, 0.788),
                          (0.012, 0.012, 0.014), "ext_iron_wrought", bevel=0.002, seg=1,
                          rot=(0, 0, a)))
    return {"BollardBody": body, "BollardGlow": glow}


# --------------------------------------------------------------------------------------
# 5. LOC01 Entrance Portico Micro-Details (CTCC_LOC01_PorticoDetails)
#    separate_parts=True: "EntryMat" (wet rubber doormat) + "UmbrellaStand" (stainless cylinder + umbrellas)
# --------------------------------------------------------------------------------------

def build_portico_details():
    # Part A: Wet black honeycomb rubber hospital entrance doormat (1.50 x 0.84 x 0.018m) with 3D molded scraper ribs & corner bevels
    mat = [
        H.box("MatCore", (0.0, 0.0, 0.008), (1.44, 0.78, 0.014), "rubber_mat", bevel=0.004, seg=2),
        H.box("MatBorderN", (0.0, 0.405, 0.007), (1.50, 0.042, 0.012), "rubber", bevel=0.005, seg=2),
        H.box("MatBorderS", (0.0, -0.405, 0.007), (1.50, 0.042, 0.012), "rubber", bevel=0.005, seg=2),
        H.box("MatBorderW", (-0.735, 0.0, 0.007), (0.042, 0.84, 0.012), "rubber", bevel=0.005, seg=2),
        H.box("MatBorderE", (0.735, 0.0, 0.007), (0.042, 0.84, 0.012), "rubber", bevel=0.005, seg=2),
    ]
    # 3D raised wiper grid ribs + recessed drainage channels (catches wet glancing rain specular!)
    for ri in range(11):
        ry = -0.34 + ri * 0.068
        mat.append(H.box(f"MatRibH_{ri}", (0.0, ry, 0.0165), (1.38, 0.014, 0.005), "rubber", bevel=0.0015))
    for ci in range(9):
        cx = -0.60 + ci * 0.15
        mat.append(H.box(f"MatRibV_{ci}", (cx, 0.0, 0.0160), (0.014, 0.72, 0.004), "rubber", bevel=0.0012))
    # Brass hospital brass edge trim bar along threshold entry side (+Y) with 5 flush screws
    mat.append(H.box("MatBrassTrim", (0.0, 0.422, 0.008), (1.46, 0.012, 0.010), "brass", bevel=0.002))
    for sx in (-0.64, -0.32, 0.0, 0.32, 0.64):
        mat.append(H.cyl(f"MatTrimScr_{sx:+.2f}", (sx, 0.422, 0.012), (sx, 0.422, 0.0145), 0.0045, "brass", seg=8))

    # Part B: Brushed stainless hospital umbrella stand + removable drip tray + divider grid + 3 folded wet rain umbrellas
    stand = []
    stand.append(H.lathe("UmbrellaCan", [
        (0.0, 0.0), (0.148, 0.0), (0.148, 0.025), (0.132, 0.03),
        (0.136, 0.52), (0.150, 0.535), (0.132, 0.548), (0.125, 0.51),
        (0.122, 0.035), (0.0, 0.035)
    ], (0.0, 0.0, 0.0), "steel", seg=32))
    # Top & bottom rubber bumper rings + recessed internal stainless divider cross-bars + side grab handles
    for bz in (0.075, 0.485):
        stand.append(H.cyl(f"UmbrellaBand_{bz:.3f}", (0.0, 0.0, bz), (0.0, 0.0, bz + 0.024), 0.141, "rubber", seg=32))
    stand.append(H.cyl("UmbrellaDripTray", (0.0, 0.0, 0.036), (0.0, 0.0, 0.056), 0.120, "steel_dark", seg=24))
    stand.append(H.box("UmbrellaDivX", (0.0, 0.0, 0.515), (0.246, 0.008, 0.016), "steel", bevel=0.002))
    stand.append(H.box("UmbrellaDivY", (0.0, 0.0, 0.515), (0.008, 0.246, 0.016), "steel", bevel=0.002))
    for sx in (-1, 1):
        stand.append(H.pipe(f"CanHandle_{sx:+d}", [
            (sx * 0.135, -0.042, 0.42), (sx * 0.168, -0.042, 0.42),
            (sx * 0.168, 0.042, 0.42), (sx * 0.135, 0.042, 0.42)
        ], 0.0065, "steel", res=4))
        for hy in (-0.042, 0.042):
            stand.append(H.cyl(f"CanHandleRiv_{sx:+d}_{hy:+.3f}", (sx * 0.132, hy, 0.42), (sx * 0.142, hy, 0.42), 0.010, "brass", seg=10))
    # Three folded wet umbrellas with fabric pleats, tie-strap bands, brass tip ferrules & curved wood J-handles
    for idx, (ox, oy, tx, ty, hcol, top_z) in enumerate((
        (-0.045, 0.032, 0.052, -0.040, "cloth_navy", 0.69),
        (0.048, -0.034, -0.044, 0.052, "cloth_maroon", 0.66),
        (-0.015, -0.046, 0.020, 0.038, "plastic_black", 0.61),
    )):
        stand.append(H.cyl(f"UmbFold_{idx}", (ox, oy, 0.05), (tx, ty, top_z), 0.030, hcol, seg=14, r2=0.017))
        # Mid-canopy wrap tie strap + brass snap button
        mx, my, mz = (ox + tx) * 0.5, (oy + ty) * 0.5, (0.05 + top_z) * 0.5
        stand.append(H.cyl(f"UmbStrap_{idx}", (mx, my, mz - 0.014), (mx, my, mz + 0.014), 0.027, hcol, seg=14))
        stand.append(H.cyl(f"UmbCollar_{idx}", (tx, ty, top_z - 0.012), (tx, ty, top_z + 0.016), 0.018, "brass", seg=12))
        stand.append(H.cyl(f"UmbShaft_{idx}", (tx, ty, top_z), (tx * 1.16, ty * 1.16, top_z + 0.11), 0.006, "steel", seg=10))
        stand.append(H.pipe(f"UmbHook_{idx}", [
            (tx * 1.16, ty * 1.16, top_z + 0.10), (tx * 1.25, ty * 1.25, top_z + 0.16),
            (tx * 1.25 + 0.045, ty * 1.25, top_z + 0.175), (tx * 1.25 + 0.068, ty * 1.25, top_z + 0.125)
        ], 0.0105, "wood", res=5))

    return {"EntryMat": mat, "UmbrellaStand": stand}


def main():
    t0 = time.time()
    skip_amb = "--skip-amb" in sys.argv
    if not skip_amb:
        H.export_hero_asset(
            "CTCC_PROP_VintageAmbulance",
            build_vintage_ambulance_hero,
            atlas_specs={"CAMPUS_Ambulance": {"res": 2048, "bake_r": True, "parts": ["AmbulanceBody"], "print_boost": 3.0}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=14,
            passthrough_kinds=("Glass", "FrostedGlass", "WarmGlow", "CrimsonGlow"),
        )
    H.export_hero_asset(
        "CTCC_ENV_StreetShophouse",
        build_street_shophouse,
        atlas_specs={"CAMPUS_Shophouse": {"res": 2048, "bake_r": True, "parts": ["ShophouseBody"], "print_boost": 2.8}},
        make_lods=True,
        separate_parts=False,
        render=False,
        ao_samples=12,
        passthrough_kinds=("Glass", "FrostedGlass", "WarmGlow"),
    )
    H.export_hero_asset(
        "CTCC_ENV_CourtyardPlanter",
        build_courtyard_planter,
        atlas_specs={"CAMPUS_Planter": {"res": 1024, "bake_r": True, "parts": None}},
        make_lods=True,
        separate_parts=False,
        render=False,
        ao_samples=12,
    )
    H.export_hero_asset(
        "CTCC_ENV_GardenBollard",
        build_garden_bollard,
        atlas_specs={"CAMPUS_Bollard": {"res": 1024, "bake_r": True, "parts": ["BollardBody"]}},
        make_lods=True,
        separate_parts=False,
        render=False,
        ao_samples=12,
        passthrough_kinds=("WarmGlow",),
    )
    H.export_hero_asset(
        "CTCC_LOC01_PorticoDetails",
        build_portico_details,
        atlas_specs={"LOC01_PorticoDetails": {"res": 1024, "bake_r": True, "parts": None}},
        make_lods=False,
        separate_parts=True,
        render=False,
        ao_samples=12,
    )

    # 2. Re-bake polished CommuterMotorbike with weathered wet pearl-ivory leg-shield shader!
    import build_loc01_landscape_props as B1  # noqa: E402
    L.export_loc01_asset(
        "CTCC_PROP_CommuterMotorbike",
        B1.build_commuter_motorbike_hero,
        {
            "LOC01_Motorbike":       {"res": 2048, "bake_r": True, "parts": ["Body"]},
            "LOC01_MotorbikeDecals": {"res": 1024, "bake_r": True, "parts": ["Decals"]},
        },
        make_lods=True,
        separate_parts=False,
        render=False,
        ao_samples=12,
    )

    print(f"\n[EXTERIOR REALISM KIT COMPLETE] Total elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
