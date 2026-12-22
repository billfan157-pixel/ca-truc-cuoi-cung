"""Project An Sinh — Campus V2.0 Blender 4.5 Cycles PBR Production Library.

Extends `hero_lib.py` + `loc01_lib.py` + `hall_staff_lib.py` with calibrated Vietnamese
1987-2012 hospital clinical, morgue, X-ray, industrial boiler/generator, B1 concrete/soot,
and exterior infrastructure procedural PBR shaders (B 2005 operational <-> R 2012 abandoned).

Outputs:
  - Editable .blend sources  -> ArtSource/Blender/CampusV2/<Asset>.blend
  - Game-ready FBX (+LOD0-2) -> Prototype/Assets/CTCC/Art/Meshes/<Asset>.fbx
  - Cycles PBR maps (B & R)  -> Prototype/Assets/CTCC/Art/Textures/<Atlas>{B,R}_{Color,Mask}.png + _Normal.png
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bpy

HERE = Path(__file__).resolve().parent
TOOLS_BLENDER = HERE.parent
for sub in ("", "loc02", "loc03", "hall_staff", "loc01"):
    p = str(TOOLS_BLENDER / sub) if sub else str(TOOLS_BLENDER)
    if p not in sys.path:
        sys.path.insert(0, p)

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import loc01_lib as L  # noqa: E402

ROOT = C.ROOT
SRC_DIR = ROOT / "ArtSource" / "Blender" / "CampusV2"
RENDER_DIR = ROOT / "output" / "campus-v2" / "blender-renders"
PRINT_DIR = ROOT / "ArtSource" / "CampusV2" / "prints"
SRC_DIR.mkdir(parents=True, exist_ok=True)
RENDER_DIR.mkdir(parents=True, exist_ok=True)
PRINT_DIR.mkdir(parents=True, exist_ok=True)

H.SRC_DIR = SRC_DIR
H.RENDER_DIR = RENDER_DIR
H.PRINT_DIR = PRINT_DIR


# --------------------------------------------------------------------------------------
# Campus V2.0 Calibrated Clinical, Morgue, Industrial & Site Shaders
# --------------------------------------------------------------------------------------

def _k_inox_brushed(b, A, P, gv, rnd, edge, cav):
    """DEC-WORLD-20 P2-8: Scan-grade medical 304 directional brushed stainless steel (morgue cold bank,
    autopsy table, sterilizer). Ultra-fine anisotropic horizontal hairline brush (no hammered noise!),
    organic condensation water-film streaks & subtle wipe-cloth sheen modulation."""
    # Ultra-fine horizontal anisotropic hairline polish along X across morgue doors
    fine_brush = b.noise(b.vmath("MULTIPLY", P, (2.2, 185.0, 185.0)), 1.0, 5, 0.58)
    micro_grain = b.noise(b.vmath("MULTIPLY", P, (4.5, 420.0, 420.0)), 1.0, 3, 0.50)
    wipe_broad = b.noise(P, 3.6, 4, 0.55)
    condense = b.mapr(b.noise(L._streak_coord(b, P, 7.5, 7.5, 0.55), 3.4, 4, 0.62), 0.52, 0.84)
    tarnish = b.mapr(b.noise(P, 5.2, 4, 0.60), 0.50, 0.82)
    brush = b.math("ADD", b.math("MULTIPLY", fine_brush, 0.72), b.math("MULTIPLY", micro_grain, 0.28))

    col_b = b.mix(H.srgb(0.75, 0.78, 0.79), H.srgb(0.85, 0.87, 0.88), b.mapr(brush, 0.28, 0.74))
    col_r = b.mix(H.srgb(0.58, 0.62, 0.62), H.srgb(0.70, 0.73, 0.72), b.mapr(brush, 0.28, 0.74))
    col_r = b.mix(col_r, H.srgb(0.36, 0.37, 0.34), b.math("MULTIPLY", tarnish, 0.36))
    col_r = b.mix(col_r, H.srgb(0.46, 0.50, 0.50), b.math("MULTIPLY", condense, 0.26))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.24, 0.26, 0.27), b.math("MULTIPLY", cav, b.mixf(0.22, 0.44, A)))
    # Smooth satin roughness variation from wipe patches & condensation (prevents noisy specular sparkle!)
    rough_b = b.mixf(0.24, 0.33, b.mapr(wipe_broad, 0.25, 0.75))
    rough_r = b.mixf(0.28, 0.48, b.math("ADD", b.math("MULTIPLY", tarnish, 0.65), b.math("MULTIPLY", wipe_broad, 0.35)))
    rough_r = b.mixf(rough_r, 0.20, b.math("MULTIPLY", condense, 0.40))
    rough = b.mixf(rough_b, rough_r, A)
    metal = b.mixf(0.76, 0.64, A)
    return base, rough, metal, brush, 0.024


def _k_enamel_red(b, A, P, gv, rnd, edge, cav):
    """Emergency crimson enamel paint (crash carts, fire hydrants, G3 ambulance arch accents)."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 6.0, 6.0, 0.6), 3.0, 4, 0.65), 0.50, 0.80)
    col_b = H.srgb(0.66, 0.11, 0.10)
    col_r = b.mix(H.srgb(0.46, 0.09, 0.085), H.srgb(0.24, 0.08, 0.07), b.math("MULTIPLY", streaks, 0.48))
    col_r = b.mix(col_r, H.srgb(0.42, 0.43, 0.42), b.math("MULTIPLY", edge, 0.30))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.14, 0.04, 0.04), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.24, 0.46, A), 0.14, b.noise(P, 80.0, 3), 0.06


def _k_enamel_white_clinic(b, A, P, gv, rnd, edge, cav):
    """Clean powder-coated medical ivory baked enamel (subtle micro orange-peel, zero cloudy mottling)."""
    micro = b.noise(P, 190.0, 3, 0.50)
    subtle_patina = b.mapr(b.noise(P, 7.5, 3, 0.52), 0.46, 0.82)
    grime = b.mapr(b.noise(L._streak_coord(b, P, 8.5, 8.5, 0.55), 5.0, 3, 0.56), 0.58, 0.88)
    col_b = b.mix(H.srgb(0.81, 0.82, 0.78), H.srgb(0.85, 0.86, 0.82), b.mapr(subtle_patina, 0.30, 0.75))
    col_r = b.mix(H.srgb(0.68, 0.69, 0.64), H.srgb(0.73, 0.74, 0.68), b.mapr(subtle_patina, 0.30, 0.75))
    col_r = b.mix(col_r, H.srgb(0.42, 0.42, 0.37), b.math("MULTIPLY", grime, 0.24))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.28, 0.29, 0.26), b.math("MULTIPLY", cav, b.mixf(0.14, 0.34, A)))
    base = b.mix(base, H.srgb(0.50, 0.51, 0.48), b.math("MULTIPLY", edge, b.mixf(0.06, 0.22, A)))
    return base, b.mixf(0.32, 0.48, A), 0.08, micro, 0.025


def _k_clinic_teal_vinyl(b, A, P, gv, rnd, edge, cav):
    """DEC-WORLD-20 P2-8: Scan-grade pebbled medical leather/vinyl (wheelchair, exam couch, cushions)
    with Voronoi leather-cell grain, tension compression creases & glossy seat-wear rub zones."""
    pebble = b.voronoi(P, 260.0, "F1", 0.85, "Distance")
    micro = b.noise(P, 180.0, 3, 0.60)
    crease = b.noise(b.vmath("MULTIPLY", P, (8.0, 14.0, 10.0)), 1.4, 4, 0.62)
    wear = b.mapr(b.noise(P, 3.2, 3, 0.55), 0.35, 0.78)
    col_b = b.mix(H.srgb(0.11, 0.31, 0.26), H.srgb(0.17, 0.40, 0.34), b.mapr(crease, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.08, 0.20, 0.17), H.srgb(0.14, 0.29, 0.24), b.mapr(crease, 0.22, 0.78))
    # Subtle pale cracked-vinyl rub patina along worn edges & folds in R
    col_r = b.mix(col_r, H.srgb(0.24, 0.34, 0.30), b.math("MULTIPLY", edge, 0.34))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.04, 0.08, 0.07), b.math("MULTIPLY", cav, 0.52))
    rough = b.mixf(b.mixf(0.30, 0.42, wear), b.mixf(0.42, 0.60, wear), A)
    h = b.math("ADD", b.math("MULTIPLY", pebble, 0.46), b.math("ADD", b.math("MULTIPLY", crease, 0.36), b.math("MULTIPLY", micro, 0.18)))
    return base, rough, 0.0, h, 0.18


def _k_ind_pump_blue(b, A, P, gv, rnd, edge, cav):
    """Industrial cast-iron booster pump & valve teal-blue hammered paint."""
    rust = b.mapr(b.noise(P, 8.5, 4, 0.68), 0.54, 0.80)
    col_b = H.srgb(0.14, 0.34, 0.46)
    col_r = b.mix(H.srgb(0.11, 0.23, 0.31), H.srgb(0.32, 0.16, 0.08), b.math("MULTIPLY", rust, 0.68))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.06, 0.10, 0.12), b.math("MULTIPLY", cav, 0.48))
    return base, b.mixf(0.34, 0.58, A), b.mixf(0.38, 0.26, A), b.noise(P, 70.0, 4), 0.24


def _k_ind_olive_machinery(b, A, P, gv, rnd, edge, cav):
    """Olive-grey industrial machinery enamel (generator canopy, safe, switchgear, transformer)."""
    rust = b.mapr(b.noise(P, 7.2, 4, 0.66), 0.56, 0.82)
    col_b = H.srgb(0.36, 0.43, 0.38)
    col_r = b.mix(H.srgb(0.26, 0.31, 0.27), H.srgb(0.38, 0.21, 0.11), b.math("MULTIPLY", rust, 0.58))
    col_r = b.mix(col_r, H.srgb(0.48, 0.50, 0.48), b.math("MULTIPLY", edge, 0.30))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.14, 0.16, 0.15), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.38, 0.58, A), b.mixf(0.24, 0.18, A), b.noise(P, 65.0, 3), 0.18


def _k_copper_pipe(b, A, P, gv, rnd, edge, cav):
    """Medical oxygen copper manifold pipe with green verdigris patina in R."""
    patina = b.mapr(b.noise(P, 11.0, 4, 0.65), 0.52, 0.80)
    col_b = H.srgb(0.74, 0.42, 0.25)
    col_r = b.mix(H.srgb(0.52, 0.30, 0.18), H.srgb(0.24, 0.44, 0.34), b.math("MULTIPLY", patina, 0.68))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.14, 0.10, 0.07), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.26, 0.54, A), b.mixf(0.90, 0.58, A), b.noise(P, 85.0, 3), 0.10


def _k_oxygen_green(b, A, P, gv, rnd, edge, cav):
    """Vietnamese dark-green medical oxygen cylinder enamel."""
    scuff = b.mapr(b.noise(P, 14.0, 4, 0.65), 0.58, 0.82)
    col_b = H.srgb(0.10, 0.38, 0.22)
    col_r = b.mix(H.srgb(0.08, 0.26, 0.16), H.srgb(0.28, 0.16, 0.09), b.math("MULTIPLY", scuff, 0.55))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.04, 0.10, 0.06), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.22, 0.44, A), 0.18, b.noise(P, 70.0, 3), 0.08


def _k_yellow_hazard(b, A, P, gv, rnd, edge, cav):
    """Medical biohazard yellow plastic / safety rail paint."""
    grime = b.mapr(b.noise(P, 12.0, 4, 0.64), 0.50, 0.80)
    col_b = H.srgb(0.84, 0.64, 0.10)
    col_r = b.mix(H.srgb(0.58, 0.44, 0.09), H.srgb(0.26, 0.22, 0.12), b.math("MULTIPLY", grime, 0.55))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.13, 0.04), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.32, 0.52, A), 0.05, b.noise(P, 60.0, 3), 0.08


def _k_hazard_stripes(b, A, P, gv, rnd, edge, cav):
    """Diagonal yellow/black industrial caution stripes (transformer, boom gate, B1 door jamb)."""
    px, py, pz = b.sep(P)
    diag = b.math("ADD", b.math("MULTIPLY", px, 10.5), b.math("MULTIPLY", pz, 10.5))
    band = b.mapr(b.math("SINE", diag), -0.08, 0.08)
    yel = b.mix(H.srgb(0.84, 0.63, 0.11), H.srgb(0.58, 0.44, 0.10), A)
    blk = H.srgb(0.08, 0.085, 0.085)
    base = b.mix(blk, yel, band)
    base = b.mix(base, H.srgb(0.08, 0.08, 0.08), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.34, 0.56, A), 0.10, b.noise(P, 50.0, 3), 0.10


def _k_red_white_boom(b, A, P, gv, rnd, edge, cav):
    """Red & white striped hospital ambulance boom barrier pole."""
    px = b.sep(P)[0]
    band = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 8.5)), -0.05, 0.05)
    red = b.mix(H.srgb(0.72, 0.11, 0.10), H.srgb(0.48, 0.09, 0.08), A)
    wht = b.mix(H.srgb(0.86, 0.86, 0.83), H.srgb(0.62, 0.62, 0.58), A)
    return b.mix(wht, red, band), b.mixf(0.28, 0.46, A), 0.12, b.noise(P, 70.0, 2), 0.05


def _k_b1_soot_brick(b, A, P, gv, rnd, edge, cav):
    """2004 hand-laid red clay brick infill w/ damp mortar & basement fire-soot darkening (E05b / Chimney)."""
    base_b, rough_b, m_b, h_b, s_b = L._k_ext_brick_1987(b, A, P, gv, rnd, edge, cav)
    pz = b.sep(P)[2]
    soot = b.math("MULTIPLY", b.mapr(pz, 1.35, 2.55), b.mapr(b.noise(P, 3.2, 4, 0.65), 0.35, 0.80))
    base = b.mix(base_b, H.srgb(0.11, 0.10, 0.095), b.math("MULTIPLY", soot, b.mixf(0.18, 0.68, A)))
    return base, rough_b, m_b, h_b, s_b


def _k_e05b_clay_brick(b, A, P, gv, rnd, edge, cav):
    """Single kiln-fired Vietnamese clay brick shader (NO nested multi-brick grid! Per-brick color variation,
    porous mineral clay grain, rising capillary damp near Z<0.65m and subtle basement soot near top)."""
    pz = b.sep(P)[2]
    grain = b.noise(P, 62.0, 4, 0.65)
    pores = b.noise(P, 180.0, 3, 0.60)
    mottle = b.noise(P, 9.5, 4, 0.58)
    # Per-brick kiln firing variation via Object Info Random (terracotta red <-> burnt ochre <-> kiln brown)
    clay_a = H.srgb(0.47, 0.20, 0.13)
    clay_b = H.srgb(0.35, 0.15, 0.10)
    clay_c = H.srgb(0.54, 0.25, 0.15)
    base = b.mix(clay_a, clay_b, b.mapr(rnd, 0.0, 0.65))
    base = b.mix(base, clay_c, b.mapr(rnd, 0.55, 1.0))
    base = b.mix(base, H.srgb(0.26, 0.11, 0.08), b.math("MULTIPLY", b.mapr(mottle, 0.38, 0.78), 0.45))
    # Subtle dusty mortar residue clinging to brick edges & aged R darkening
    base = b.mix(base, H.srgb(0.46, 0.45, 0.41), b.math("MULTIPLY", edge, 0.24))
    base = b.mix(base, H.srgb(0.24, 0.13, 0.09), b.math("MULTIPLY", A, 0.32))
    # Rising capillary dampness from B1 cellar threshold (Z < 0.68m)
    damp_h = b.mapr(b.math("SUBTRACT", 0.68, b.math("ADD", pz, b.math("MULTIPLY", mottle, 0.22))), 0.0, 0.62)
    damp_mask = b.math("MULTIPLY", damp_h, b.mixf(0.42, 0.92, A), clamp=True)
    base = b.mix(base, H.srgb(0.11, 0.085, 0.075), b.math("MULTIPLY", damp_mask, 0.62))
    # Subtle upper basement soot darkening near lintel
    soot = b.math("MULTIPLY", b.mapr(pz, 1.55, 2.45), b.mapr(b.noise(P, 3.8, 4, 0.65), 0.35, 0.78))
    base = b.mix(base, H.srgb(0.12, 0.11, 0.10), b.math("MULTIPLY", soot, b.mixf(0.16, 0.52, A)))
    base = b.mix(base, H.srgb(0.08, 0.06, 0.05), b.math("MULTIPLY", cav, 0.48))
    rough = b.mixf(0.86, 0.60, damp_mask)
    h = b.math("ADD", b.math("MULTIPLY", grain, 0.62), b.math("MULTIPLY", pores, 0.38))
    return base, rough, 0.0, h, 0.36


def _k_e05b_mortar_bed(b, A, P, gv, rnd, edge, cav):
    """Hand-mixed 2004 rough Portland cement mortar bed, perimeter caulk seam & feathered trowel smears."""
    pz = b.sep(P)[2]
    sand = b.noise(P, 140.0, 4, 0.68)
    trowel = b.noise(b.vmath("MULTIPLY", P, (3.5, 16.0, 14.0)), 1.6, 4, 0.62)
    mottle = b.noise(P, 5.2, 4, 0.60)
    col_b = b.mix(H.srgb(0.44, 0.44, 0.40), H.srgb(0.55, 0.54, 0.49), b.mapr(trowel, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.32, 0.33, 0.29), H.srgb(0.42, 0.41, 0.37), b.mapr(trowel, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    # Capillary rising damp + mineral efflorescence near threshold (Z < 0.72m)
    damp_h = b.mapr(b.math("SUBTRACT", 0.72, b.math("ADD", pz, b.math("MULTIPLY", mottle, 0.24))), 0.0, 0.65)
    damp_mask = b.math("MULTIPLY", damp_h, b.mixf(0.45, 0.95, A), clamp=True)
    base = b.mix(base, H.srgb(0.13, 0.145, 0.125), b.math("MULTIPLY", damp_mask, 0.66))
    # Pale lime efflorescence tide-mark right at the top of the capillary damp zone (Z ~ 0.45-0.70m)
    effl = b.math("MULTIPLY", b.mapr(damp_h, 0.10, 0.45), b.mapr(b.math("SUBTRACT", 0.55, damp_h), 0.0, 0.45))
    base = b.mix(base, H.srgb(0.62, 0.62, 0.56), b.math("MULTIPLY", effl, b.math("MULTIPLY", b.mapr(sand, 0.4, 0.8), 0.55)))
    base = b.mix(base, H.srgb(0.11, 0.11, 0.10), b.math("MULTIPLY", cav, 0.52))
    rough = b.mixf(0.90, 0.58, damp_mask)
    h = b.math("ADD", b.math("MULTIPLY", sand, 0.58), b.math("MULTIPLY", trowel, 0.42))
    return base, rough, 0.0, h, 0.38


def _k_e05b_damp_concrete(b, A, P, gv, rnd, edge, cav):
    """1987 B1 cellar concrete jamb/lintel/threshold with strong capillary rising damp & moss seepage at base."""
    pz = b.sep(P)[2]
    coarse = b.noise(P, 8.5, 4, 0.62)
    grit = b.noise(P, 95.0, 4, 0.65)
    streak = b.noise(L._streak_coord(b, P, 4.5, 4.5, 0.6), 3.4, 4, 0.64)
    col_b = b.mix(H.srgb(0.45, 0.46, 0.43), H.srgb(0.56, 0.57, 0.53), b.mapr(coarse, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.32, 0.33, 0.30), H.srgb(0.42, 0.43, 0.39), b.mapr(coarse, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.20, 0.22, 0.18), b.math("MULTIPLY", b.mapr(streak, 0.45, 0.80), b.mixf(0.22, 0.55, A)))
    # Saturated dark capillary dampness across threshold & lower jambs (Z < 0.62m)
    damp_h = b.mapr(b.math("SUBTRACT", 0.62, b.math("ADD", pz, b.math("MULTIPLY", coarse, 0.20))), 0.0, 0.58)
    damp_mask = b.math("MULTIPLY", damp_h, b.mixf(0.45, 0.96, A), clamp=True)
    base = b.mix(base, H.srgb(0.11, 0.13, 0.105), b.math("MULTIPLY", damp_mask, 0.68))
    base = b.mix(base, H.srgb(0.10, 0.10, 0.09), b.math("MULTIPLY", cav, 0.48))
    rough = b.mixf(0.86, 0.48, damp_mask)
    h = b.math("ADD", b.math("MULTIPLY", coarse, 0.48), b.math("MULTIPLY", grit, 0.52))
    return base, rough, 0.0, h, 0.32


def _k_b1_corroded_steel(b, A, P, gv, rnd, edge, cav):
    """1987 dark institutional steel door/frame/boiler with damp basement rust scaling."""
    rust = b.mapr(b.noise(L._streak_coord(b, P, 4.5, 4.5, 0.7), 3.8, 5, 0.68), 0.46, 0.78)
    col_b = H.srgb(0.34, 0.40, 0.39)
    col_r = b.mix(H.srgb(0.24, 0.29, 0.28), H.srgb(0.38, 0.19, 0.10), b.math("MULTIPLY", rust, 0.70))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.13, 0.15, 0.15), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.42, 0.64, A), b.mixf(0.38, 0.24, A), b.noise(P, 55.0, 4), 0.24


def _k_shutter_corrugated(b, A, P, gv, rnd, edge, cav):
    """Ribbed Vietnamese grey-teal steel roller shutter (cửa cuốn) for K-F service bays."""
    pz = b.sep(P)[2]
    slats = b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 76.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(P, 5.5, 4, 0.65), 0.54, 0.80)
    col_b = b.mix(H.srgb(0.32, 0.39, 0.39), H.srgb(0.42, 0.49, 0.48), slats)
    col_r = b.mix(H.srgb(0.20, 0.25, 0.25), H.srgb(0.28, 0.33, 0.33), slats)
    col_r = b.mix(col_r, H.srgb(0.28, 0.14, 0.08), b.math("MULTIPLY", rust, 0.65))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.10, 0.11, 0.11), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.38, 0.56, A), b.mixf(0.48, 0.32, A), slats, 0.34


def _k_zinc_sheet_corrugated(b, A, P, gv, rnd, edge, cav):
    """Corrugated galvanized zinc fence/canopy sheet with tropical weathering."""
    px = b.sep(P)[0]
    rib = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 56.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(L._streak_coord(b, P, 4.0, 4.0, 0.6), 3.6, 4, 0.66), 0.50, 0.78)
    col_b = b.mix(H.srgb(0.56, 0.60, 0.61), H.srgb(0.66, 0.70, 0.71), rib)
    col_r = b.mix(H.srgb(0.34, 0.37, 0.36), H.srgb(0.44, 0.47, 0.45), rib)
    col_r = b.mix(col_r, H.srgb(0.32, 0.16, 0.09), b.math("MULTIPLY", rust, 0.72))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.14, 0.15, 0.14), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.34, 0.54, A), b.mixf(0.72, 0.44, A), rib, 0.36


def _k_tile_lab_white(b, A, P, gv, rnd, edge, cav):
    """Glazed 15x15cm clinical ceramic bench tile with subtle grout lines."""
    px, py, pz = b.sep(P)
    gx = b.mapr(b.math("ABSOLUTE", b.math("SINE", b.math("MULTIPLY", px, 21.0))), 0.0, 0.09)
    gy = b.mapr(b.math("ABSOLUTE", b.math("SINE", b.math("MULTIPLY", py, 21.0))), 0.0, 0.09)
    tile_mask = b.math("MULTIPLY", gx, gy)
    col_b = b.mix(H.srgb(0.48, 0.52, 0.50), H.srgb(0.84, 0.88, 0.86), tile_mask)
    col_r = b.mix(H.srgb(0.28, 0.31, 0.28), H.srgb(0.64, 0.68, 0.64), tile_mask)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.20, 0.22, 0.20), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.18, 0.36, A), 0.0, tile_mask, 0.22


def _k_pipe_insul_canvas(b, A, P, gv, rnd, edge, cav):
    """Canvas-wrapped insulated steam pipe lagging (pale beige/grey w/ damp stains in R)."""
    stain = b.mapr(b.noise(P, 6.0, 4, 0.66), 0.46, 0.78)
    col_b = H.srgb(0.68, 0.65, 0.57)
    col_r = b.mix(H.srgb(0.46, 0.44, 0.38), H.srgb(0.26, 0.25, 0.20), b.math("MULTIPLY", stain, 0.62))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.16, 0.14), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.76, 0.84, A), 0.0, b.noise(P, 95.0, 4), 0.24


def _k_curtain_mint(b, A, P, gv, rnd, edge, cav):
    """Hospital privacy screen fabric (pale mint cotton, faded & wrinkled)."""
    fold = b.noise(P, 8.0, 4, 0.58)
    col_b = b.mix(H.srgb(0.58, 0.74, 0.68), H.srgb(0.68, 0.82, 0.76), b.mapr(fold, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.40, 0.49, 0.44), H.srgb(0.48, 0.56, 0.50), b.mapr(fold, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.18, 0.22, 0.20), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.84, 0.90, A), 0.0, fold, 0.22


def _k_plastic_blue(b, A, P, gv, rnd, edge, cav):
    """Vietnamese courtyard plastic stool / water crate blue resin."""
    col_b = H.srgb(0.15, 0.38, 0.64)
    col_r = H.srgb(0.12, 0.27, 0.44)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.06, 0.12, 0.20), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.32, 0.52, A), 0.0, b.noise(P, 70.0, 2), 0.05


def _k_bio_green(b, A, P, gv, rnd, edge, cav):
    """Hospital domestic waste bin dark emerald HDPE."""
    col_b = H.srgb(0.14, 0.44, 0.26)
    col_r = H.srgb(0.10, 0.30, 0.19)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.05, 0.12, 0.08), b.math("MULTIPLY", cav, 0.40))
    return base, b.mixf(0.34, 0.54, A), 0.0, b.noise(P, 60.0, 2), 0.06


def _k_hospital_enamel_mint(b, A, P, gv, rnd, edge, cav):
    """1987-2005 Vietnamese hospital mint-sage baked metal enamel (cabinets, stands, racks)."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 5.2, 5.2, 0.65), 3.4, 4, 0.66), 0.48, 0.80)
    rust = b.mapr(b.noise(P, 9.5, 4, 0.68), 0.56, 0.82)
    col_b = b.mix(H.srgb(0.42, 0.56, 0.49), H.srgb(0.48, 0.62, 0.55), b.mapr(b.noise(P, 4.2, 3), 0.25, 0.78))
    col_r = b.mix(H.srgb(0.28, 0.38, 0.33), H.srgb(0.38, 0.22, 0.12), b.math("MULTIPLY", rust, 0.62))
    col_r = b.mix(col_r, H.srgb(0.20, 0.24, 0.20), b.math("MULTIPLY", streaks, 0.42))
    col_r = b.mix(col_r, H.srgb(0.52, 0.54, 0.52), b.math("MULTIPLY", edge, 0.34))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.11, 0.15, 0.13), b.math("MULTIPLY", cav, b.mixf(0.26, 0.52, A)))
    return base, b.mixf(0.32, 0.54, A), b.mixf(0.16, 0.22, A), b.noise(P, 75.0, 3), 0.12


def _k_amber_bottle(b, A, P, gv, rnd, edge, cav):
    """Glossy amber-brown apothecary/soap/antiseptic glass bottle."""
    col_b = H.srgb(0.42, 0.19, 0.065)
    col_r = H.srgb(0.28, 0.14, 0.055)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.10, 0.045, 0.02), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.12, 0.34, A), 0.04, b.noise(P, 90.0, 2), 0.04


def _k_saline_glass(b, A, P, gv, rnd, edge, cav):
    """Cool aqua-tinted medical IV saline bottle / suction canister glass."""
    col_b = H.srgb(0.68, 0.82, 0.80)
    col_r = H.srgb(0.44, 0.52, 0.48)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.18, 0.26, 0.24), b.math("MULTIPLY", cav, 0.38))
    return base, b.mixf(0.14, 0.38, A), 0.08, b.noise(P, 70.0, 2), 0.04


def _k_mirror_baked(b, A, P, gv, rnd, edge, cav):
    """Silvered hospital wall mirror with soft glass sheen in B and damp edge foxing/tarnish in R."""
    fox = b.mapr(b.noise(P, 7.5, 4, 0.68), 0.48, 0.78)
    px, py, pz = b.sep(P)
    sheen = b.mapr(b.math("SINE", b.math("ADD", b.math("MULTIPLY", px, 5.0), b.math("MULTIPLY", pz, 3.6))), -0.8, 0.95)
    col_b = b.mix(H.srgb(0.46, 0.54, 0.53), H.srgb(0.68, 0.75, 0.74), b.math("MULTIPLY", sheen, 0.55))
    col_r = b.mix(H.srgb(0.32, 0.37, 0.35), H.srgb(0.15, 0.17, 0.14), b.math("MULTIPLY", fox, 0.72))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.12, 0.14, 0.13), b.math("MULTIPLY", edge, b.mixf(0.18, 0.62, A)))
    return base, b.mixf(0.14, b.mixf(0.24, 0.48, fox), A), b.mixf(0.38, 0.22, A), fox, 0.06


def _k_doctor_blouse(b, A, P, gv, rnd, edge, cav):
    """Institutional white cotton poplin doctor coat / sterile drape / gauze."""
    fold = b.noise(P, 11.0, 4, 0.60)
    weave = b.noise(P, 210.0, 3, 0.55)
    col_b = b.mix(H.srgb(0.84, 0.85, 0.81), H.srgb(0.90, 0.91, 0.87), b.mapr(fold, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.58, 0.56, 0.48), H.srgb(0.68, 0.66, 0.57), b.mapr(fold, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.24, 0.24, 0.21), b.math("MULTIPLY", cav, b.mixf(0.22, 0.48, A)))
    h = b.math("ADD", b.math("MULTIPLY", fold, 0.55), b.math("MULTIPLY", weave, 0.45))
    return base, b.mixf(0.84, 0.92, A), 0.0, h, 0.20


def _k_lead_apron_blue(b, A, P, gv, rnd, edge, cav):
    """Heavy leaded-rubber medical X-ray protective apron (steel-blue)."""
    grain = b.noise(P, 140.0, 4, 0.65)
    col_b = H.srgb(0.16, 0.30, 0.44)
    col_r = H.srgb(0.11, 0.20, 0.29)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.05, 0.09, 0.14), b.math("MULTIPLY", cav, 0.48))
    return base, b.mixf(0.42, 0.58, A), 0.04, grain, 0.18


def _k_foliage_tropical(b, A, P, gv, rnd, edge, cav):
    """Lush variegated tropical Vietnamese fern/alocasia/palm foliage (wet sheen in R)."""
    vein = b.wave(P, 26.0, "BANDS", "X", distortion=2.8, detail=3.0)
    mottle = b.noise(P, 6.5, 4, 0.62)
    col_b = b.mix(H.srgb(0.09, 0.26, 0.11), H.srgb(0.20, 0.40, 0.16), b.mapr(mottle, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.06, 0.18, 0.08), H.srgb(0.15, 0.28, 0.11), b.mapr(mottle, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.03, 0.08, 0.03), b.math("MULTIPLY", cav, 0.50))
    return base, b.mixf(0.42, 0.24, A), 0.0, vein, 0.24


def _k_laminate_oak(b, A, P, gv, rnd, edge, cav):
    """Warm phenolic/formica laminate hospital overbed/desk top with wood grain & scratches."""
    grain = b.wave(b.vmath("MULTIPLY", P, (1.0, 5.5, 1.0)), 9.0, "BANDS", "Y", distortion=4.5, detail=4.0)
    col_b = b.mix(H.srgb(0.62, 0.49, 0.30), H.srgb(0.72, 0.59, 0.39), b.mapr(grain, 0.2, 0.8))
    col_r = b.mix(H.srgb(0.42, 0.34, 0.22), H.srgb(0.52, 0.42, 0.28), b.mapr(grain, 0.2, 0.8))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.13, 0.09), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.36, 0.56, A), 0.0, grain, 0.12


def _k_linen_hospital(b, A, P, gv, rnd, edge, cav):
    """Woven pale teal-blue hospital cotton towel, sheet & hamper canvas."""
    weave = b.noise(P, 180.0, 3, 0.58)
    crease = b.noise(P, 9.0, 4, 0.60)
    col_b = b.mix(H.srgb(0.34, 0.50, 0.53), H.srgb(0.44, 0.60, 0.62), b.mapr(crease, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.28, 0.35, 0.34), H.srgb(0.36, 0.42, 0.39), b.mapr(crease, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.12, 0.17, 0.17), b.math("MULTIPLY", cav, b.mixf(0.28, 0.52, A)))
    h = b.math("ADD", b.math("MULTIPLY", crease, 0.6), b.math("MULTIPLY", weave, 0.4))
    return base, b.mixf(0.84, 0.92, A), 0.0, h, 0.24


def register_campus_v2_kinds():
    H.KINDS.update({
        "inox_brushed":        _k_inox_brushed,
        "enamel_red":          _k_enamel_red,
        "enamel_white_clinic": _k_enamel_white_clinic,
        "clinic_teal_vinyl":   _k_clinic_teal_vinyl,
        "ind_pump_blue":       _k_ind_pump_blue,
        "ind_olive_machinery": _k_ind_olive_machinery,
        "copper_pipe":         _k_copper_pipe,
        "oxygen_green":        _k_oxygen_green,
        "yellow_hazard":       _k_yellow_hazard,
        "hazard_stripes":      _k_hazard_stripes,
        "red_white_boom":      _k_red_white_boom,
        "b1_soot_brick":       _k_b1_soot_brick,
        "e05b_clay_brick":     _k_e05b_clay_brick,
        "e05b_mortar_bed":     _k_e05b_mortar_bed,
        "e05b_damp_concrete":  _k_e05b_damp_concrete,
        "b1_corroded_steel":   _k_b1_corroded_steel,
        "shutter_corrugated":  _k_shutter_corrugated,
        "zinc_sheet_corrugated": _k_zinc_sheet_corrugated,
        "tile_lab_white":      _k_tile_lab_white,
        "pipe_insul_canvas":   _k_pipe_insul_canvas,
        "curtain_mint":        _k_curtain_mint,
        "plastic_blue":        _k_plastic_blue,
        "bio_green":           _k_bio_green,
        "hospital_enamel_mint": _k_hospital_enamel_mint,
        "amber_bottle":        _k_amber_bottle,
        "saline_glass":        _k_saline_glass,
        "mirror_baked":        _k_mirror_baked,
        "doctor_blouse":       _k_doctor_blouse,
        "lead_apron_blue":     _k_lead_apron_blue,
        "foliage_tropical":    _k_foliage_tropical,
        "laminate_oak":        _k_laminate_oak,
        "linen_hospital":      _k_linen_hospital,
    })


register_campus_v2_kinds()

PASSTHROUGH_MATS = (
    "Glass", "FrostedGlass", "TulleSheer", "DeadTube", "LiveTube", "WarmGlow",
    "CrimsonGlow", "WindowDarkR", "WindowLitB", "TropicalLeaf", "TropicalShrub",
    "Sign_CampusMap", "ExteriorFacade", "BaseTrim", "CampusStuccoR", "DadoR",
    "Frame", "MetalOld", "WoodDoor", "CorrugatedRoof", "ConcreteRaw",
)

_PREV_GET_MAT = H.get_mat


def _campus_v2_get_mat(kind: str):
    if kind in PASSTHROUGH_MATS:
        return C.get_material(kind)
    return _PREV_GET_MAT(kind)


H.get_mat = _campus_v2_get_mat


def export_v2_asset(
    asset_name: str,
    build_fn,
    atlas_specs: dict,
    make_lods: bool = True,
    separate_parts: bool = False,
    cam_dir=(1.45, -1.65, 0.72),
    render: bool = False,
    ao_samples: int = 8,
):
    H.SRC_DIR = SRC_DIR
    H.RENDER_DIR = RENDER_DIR
    H.PRINT_DIR = PRINT_DIR
    return H.export_hero_asset(
        asset_name,
        build_fn,
        atlas_specs,
        make_lods=make_lods,
        separate_parts=separate_parts,
        cam_dir=cam_dir,
        render=render,
        ao_samples=ao_samples,
        passthrough_kinds=PASSTHROUGH_MATS,
    )
