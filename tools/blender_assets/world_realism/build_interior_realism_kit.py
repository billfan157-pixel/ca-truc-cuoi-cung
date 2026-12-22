"""Deep Interior Realism Hero Kit (LOC04 Emergency, LOC02 Waiting Hall & LOC05-12 Furnishings) — Blender 4.5 LTS.

Builds & Cycles-bakes 11 high-craft B (2005 operational) <-> R (2012 abandoned) PBR interior assets:
  1. CTCC_LOC04_CeilingArch       -> LOC04_CeilingArch (2048² B/R + DeadTube) — beams, pilasters, bumper rails, conduits & troffers
  2. CTCC_LOC04_ServiceDoor       -> LOC04_ServiceDoor (2048² B/R) — heavy industrial B1 double steel door (fixes black slab S2!)
  3. CTCC_LOC04_ExamLamp          -> LOC04_ExamLamp    (1024² B/R + WarmGlow) — ceiling articulated minor-surgery exam lamp
  4. CTCC_LOC04_XRayViewer        -> LOC04_XRayViewer  (1024² B/R + XRayFilmMat) — wall dual-panel backlit chest X-ray lightbox
  5. CTCC_PROP_PatientMonitorCart -> LOC04_MonitorCart (2048² B/R + MonitorScreen) — sculpted CRT ECG monitor (fixes green cube!)
  6. CTCC_ENV_StairwellBarrier    -> LOC04_Barrier     (1024² B/R) — realistic painted steel hospital A-frame caution barricade
  7. CTCC_PROP_EmergencyStretcher -> LOC04_Stretcher   (2048² B/R) — Cycles-baked trauma gurney w/ creased vinyl, pillow & rails
  8. CTCC_PROP_OxygenCylinderCart -> LOC04_O2Cart      (1024² B/R + SalineFluid) — glossy green O2 tank, brass gauges & hand truck
  9. CTCC_PROP_InstrumentTrolley  -> LOC04_Trolley     (1024² B/R + Glass/SalineFluid) — 2-tier inox trolley w/ cotton drum & bottles
 10. CTCC_PROP_WallGasManifold    -> LOC04_GasManifold (1024² B/R + Glass/SalineFluid) — headwall O2/Vac outlets & suction jar
 11. CTCC_LOC02_InfoCabinet       -> LOC02_InfoCabinet (2048² B/R + Glass) — glass-fronted ironwood directory board for LOC02 East wall
 12. CTCC_LOC08_AdminDesk         -> LOC08_AdminDesk   (2048² B/R) — sculpted 1987 varnished ironwood executive desk (LOC08/LOC05)

Also re-bakes CTCC_LOC02_WaitingBench with upgraded fine micro-perforated stainless steel (86.0 pitch).
Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/world_realism/build_interior_realism_kit.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
sys.path.insert(0, str(HERE.parent / "loc02"))
sys.path.insert(0, str(HERE.parent / "loc03"))
sys.path.insert(0, str(HERE.parent / "hall_staff"))

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import ward_lib as W  # noqa: E402
import hall_staff_lib as HS  # noqa: E402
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
# Additional Calibrated Clinical / Industrial Interior Materials
# --------------------------------------------------------------------------------------

def _k_hazard_stripe(b, A, P, gv, rnd, edge, cav):
    """Diagonal Vietnamese industrial amber-yellow & matte-black caution hazard stripes."""
    px, py, pz = b.sep(P)
    diag = b.math("ADD", b.math("MULTIPLY", px, 11.0), b.math("MULTIPLY", pz, 11.0))
    band = b.mapr(b.math("SINE", diag), -0.08, 0.08)
    yel = b.mix(H.srgb(0.82, 0.62, 0.12), H.srgb(0.58, 0.44, 0.11), A)
    blk = b.mix(H.srgb(0.08, 0.085, 0.085), H.srgb(0.10, 0.105, 0.10), A)
    base = b.mix(blk, yel, band)
    scuff = b.mapr(b.noise(P, 22.0, 4, 0.65), 0.56, 0.82)
    base = b.mix(base, H.srgb(0.28, 0.29, 0.28), b.math("MULTIPLY", scuff, b.mixf(0.15, 0.45, A)))
    base = b.mix(base, H.srgb(0.08, 0.08, 0.08), b.math("MULTIPLY", cav, 0.40))
    return base, b.mixf(0.36, 0.58, A), 0.14, b.math("MULTIPLY", b.noise(P, 60.0, 3), 0.12), 0.10


def _k_oxygen_green(b, A, P, gv, rnd, edge, cav):
    """Glossy dark-green Vietnamese medical oxygen tank enamel with subtle shoulder scuffs."""
    return H._k_paint(
        b, A, P, gv, rnd, edge, cav,
        col_b=H.srgb(0.10, 0.36, 0.22),
        col_r=H.srgb(0.085, 0.25, 0.16),
        rough_b=0.22, rough_r=0.44,
        primer=H.srgb(0.52, 0.54, 0.50),
        rust=H.srgb(0.26, 0.14, 0.08),
        metal_sheet=True,
    )


def _k_trauma_vinyl(b, A, P, gv, rnd, edge, cav):
    """Pebbled dark teal-green hospital stretcher vinyl mattress with subtle usage sheen & creases."""
    grain = b.noise(P, 125.0, 4, 0.68)
    crease = b.noise(P, 8.5, 4, 0.58)
    col_b = b.mix(H.srgb(0.12, 0.32, 0.27), H.srgb(0.17, 0.39, 0.33), b.mapr(crease, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.09, 0.22, 0.19), H.srgb(0.13, 0.28, 0.24), b.mapr(crease, 0.22, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.05, 0.10, 0.09), b.math("MULTIPLY", cav, 0.46))
    rough = b.mixf(0.34, 0.48, A)
    h = b.math("ADD", b.math("MULTIPLY", grain, 0.45), b.math("MULTIPLY", crease, 0.55))
    return base, rough, 0.0, h, 0.22


def _k_monitor_ivory(b, A, P, gv, rnd, edge, cav):
    """Early-2000s medical instrument ABS shell (warm pale putty-ivory, satin textured finish)."""
    micro = b.noise(P, 130.0, 3, 0.62)
    col_b = H.srgb(0.76, 0.76, 0.70)
    col_r = H.srgb(0.56, 0.56, 0.48)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.24, 0.24, 0.21), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.32, 0.52, A), 0.04, b.math("MULTIPLY", micro, 0.08), 0.08


def _k_green_baize(b, A, P, gv, rnd, edge, cav):
    """Deep institutional green desk blotter felt/leatherette inset."""
    weave = b.noise(P, 140.0, 4, 0.65)
    col_b = H.srgb(0.11, 0.27, 0.20)
    col_r = H.srgb(0.08, 0.18, 0.14)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.04, 0.08, 0.06), b.math("MULTIPLY", cav, 0.40))
    return base, b.mixf(0.68, 0.80, A), 0.0, weave, 0.18


H.KINDS.update({
    "hazard_stripe": _k_hazard_stripe,
    "oxygen_green":  _k_oxygen_green,
    "trauma_vinyl":  _k_trauma_vinyl,
    "monitor_ivory": _k_monitor_ivory,
    "green_baize":   _k_green_baize,
})

_EXTRA_PASSTHROUGH = ("MonitorScreen", "XRayFilmMat", "SalineFluid", "CrimsonGlow")
_PREV_GET_MAT = H.get_mat


def _interior_get_mat(kind: str):
    if kind in _EXTRA_PASSTHROUGH:
        return C.get_material(kind)
    return _PREV_GET_MAT(kind)


H.get_mat = _interior_get_mat


def _passthrough_screen_quad(name, loc, size2d, axis, kind, facing=-1, rot=(0, 0, 0)):
    """Create a passthrough emissive display quad whose TEXCOORD0 ('UVMap') spans exactly [0..1]x[0..1] in Unity!"""
    q = H.print_quad(name, loc, size2d, axis=axis, kind=kind, uv_rect=(0.0, 0.0, 1.0, 1.0), facing=facing, rot=rot)
    me = q.data
    if "PRINT" in me.uv_layers and "UVMap" in me.uv_layers:
        src = me.uv_layers["PRINT"].data
        dst = me.uv_layers["UVMap"].data
        for i in range(len(src)):
            dst[i].uv = src[i].uv
        me.uv_layers.remove(me.uv_layers["PRINT"])
    return q


# --------------------------------------------------------------------------------------
# 1. CTCC_LOC04_CeilingArch — Full 1987 Emergency Bay Structural Envelope
#    Origin at LOC04 center (4.0, 0.0, 19.0) -> local X in [-5..+5], Y in [-3..+3], Z in [0..3.60]!
# --------------------------------------------------------------------------------------

def build_loc04_ceiling_arch():
    body = []
    tubes = []

    # 1. Stepped reinforced concrete ceiling girders & perimeter cornice (zero coplanar overlaps!)
    for bx in (-1.90, 1.90):
        body.append(H.box(f"ER_BeamNS_{bx:+.1f}", (bx, 0.0, 3.43), (0.30, 5.76, 0.34), "concrete_beam", bevel=0.014, seg=2))
        body.append(H.box(f"ER_BeamNSCap_{bx:+.1f}", (bx, 0.0, 3.255), (0.32, 5.78, 0.026), "paint_cream", bevel=0.004))
    body.append(H.box("ER_BeamEW", (0.0, 0.0, 3.465), (9.66, 0.26, 0.27), "concrete_beam", bevel=0.012, seg=2))

    # Perimeter ceiling cornice around all 4 walls
    body.append(H.box("ER_CorniceN", (0.0, 2.91, 3.50), (9.80, 0.18, 0.20), "concrete_beam", bevel=0.010))
    body.append(H.box("ER_CorniceS", (0.0, -2.91, 3.50), (9.80, 0.18, 0.20), "concrete_beam", bevel=0.010))
    body.append(H.box("ER_CorniceW", (-4.91, 0.0, 3.50), (0.18, 5.60, 0.20), "concrete_beam", bevel=0.010))
    body.append(H.box("ER_CorniceE", (4.91, 0.0, 3.50), (0.18, 5.60, 0.20), "concrete_beam", bevel=0.010))

    # 2. Corner structural pilasters + East/West intermediate piers (placed cleanly clear of XRayViewer z=17.76 & GasManifold z=19.0!)
    pilasters = [
        (-4.91, -2.91, 0.20, 0.20), (-4.91, 2.91, 0.20, 0.20),
        (4.91, -2.91, 0.20, 0.20),  (4.91, 2.91, 0.20, 0.20),
        (-1.90, 2.91, 0.26, 0.16),  (1.58, 2.91, 0.24, 0.16),  # framing S3/S2 doorway piers cleanly!
        (4.91, -2.28, 0.16, 0.24),  (4.91, 1.98, 0.16, 0.24),  # z=16.72 & z=20.98 -> clear of X-ray lightbox & gas manifold!
    ]
    for pi, (px, py, pw, pd) in enumerate(pilasters):
        body.append(H.box(f"ER_PilUpper_{pi}", (px, py, 2.26), (pw, pd, 2.22), "concrete_beam", bevel=0.008))
        body.append(H.box(f"ER_PilDado_{pi}", (px, py, 0.625), (pw + 0.012, pd + 0.012, 1.05), "dado_pilaster", bevel=0.006))
        body.append(H.box(f"ER_PilBase_{pi}", (px, py, 0.05), (pw + 0.022, pd + 0.022, 0.10), "terrazzo_dark", bevel=0.005))

    # 3. Continuous Hospital Stretcher Wall Bumper Rails (thanh chống va băng ca) along East & West walls!
    for sx, face_in in ((-4.96, 1.0), (4.96, -1.0)):
        bx = sx + face_in * 0.032
        body.append(H.box(f"BumperRail_{sx:+.1f}", (bx, 0.0, 0.86), (0.045, 5.42, 0.135), "satin_inox", bevel=0.008))
        body.append(H.box(f"BumperRubber_{sx:+.1f}", (bx + face_in * 0.020, 0.0, 0.86), (0.018, 5.38, 0.055), "rubber", bevel=0.004))
        # Continuous glazed terrazzo floor skirting along East & West walls
        body.append(H.box(f"Skirting_{sx:+.1f}", (sx + face_in * 0.012, 0.0, 0.052), (0.024, 5.56, 0.104), "terrazzo_dark", bevel=0.004))

    # 4. Continuous galvanized overhead electrical trunking + 3 recessed hospital dual-T8 fluorescent troffers!
    body.append(H.cyl("ER_ConduitMain", (-4.75, 0.0, 3.55), (4.75, 0.0, 3.55), 0.011, "galv_conduit", seg=8))
    for lx in (-3.30, 0.05, 3.35):
        body.append(H.box(f"ER_TrofferBody_{lx:+.1f}", (lx, 0.0, 3.54), (1.36, 0.28, 0.075), "enamel_white", bevel=0.006))
        body.append(H.box(f"ER_TrofferTrim_{lx:+.1f}", (lx, 0.0, 3.50), (1.32, 0.24, 0.015), "satin_inox", bevel=0.003))
        for ty in (-0.055, 0.055):
            tubes.append(H.cyl(f"ER_Tube_{lx:+.1f}_{ty:+.2f}", (lx - 0.59, ty, 3.49), (lx + 0.59, ty, 3.49), 0.016, "DeadTube", seg=10))
        # Transverse wire louver guards
        for k in range(5):
            gx = lx - 0.48 + k * 0.24
            body.append(H.box(f"ER_Louver_{lx:+.1f}_{k}", (gx, 0.0, 3.475), (0.014, 0.22, 0.024), "satin_inox", bevel=0.002))

    return {"ArchBody": body, "ArchTubes": tubes}


# --------------------------------------------------------------------------------------
# 2. CTCC_LOC04_ServiceDoor — Heavy Industrial 1987 B1 Technical Double Steel Door
#    Replaces primitive black box 'S2 · Kỹ thuật B1' at (7.0, 0, 22.02), front faces -Y into LOC04!
#    Width = 2.66m (X in [-1.33..+1.33]), Height = 2.42m (Z in [0..2.42])
# --------------------------------------------------------------------------------------

def build_loc04_service_door():
    """AAA Heavy Industrial 1987 B1 Technical Double Steel Door (S2 -> B1, CTCC_LOC04_ServiceDoor).
    Integrates & surpasses hero-closeup S2 candidate inside Cycles PBR (LOC04_ServiceDoor 2048² B/R):
    6 multi-knuckle bolted mortise pin hinges, beveled wear threshold w/ 5 anchor bolts, riveted
    steel perimeter stiffeners, deep ventilation louvers, detailed crash bars w/ end-caps & dogging
    locks, bolted security hasp + sculpted shackle padlock, and recessed vision-slit steel frames."""
    objs = []
    w, h = 2.66, 2.42

    # Heavy welded structural steel door frame & stepped industrial casing trim w/ anchor bolts
    objs.append(H.box("SD_JambL", (-w * 0.5 + 0.05, 0.0, h * 0.5), (0.10, 0.18, h), "steel_dark", bevel=0.006, seg=2))
    objs.append(H.box("SD_JambR", (w * 0.5 - 0.05, 0.0, h * 0.5), (0.10, 0.18, h), "steel_dark", bevel=0.006, seg=2))
    objs.append(H.box("SD_Header", (0.0, 0.0, h - 0.05), (w, 0.18, 0.10), "steel_dark", bevel=0.006, seg=2))
    objs.append(H.box("SD_TrimL", (-w * 0.5 - 0.012, -0.095, h * 0.5 + 0.01), (0.078, 0.032, h + 0.02), "breaker_grey", bevel=0.005, seg=2))
    objs.append(H.box("SD_TrimR", (w * 0.5 + 0.012, -0.095, h * 0.5 + 0.01), (0.078, 0.032, h + 0.02), "breaker_grey", bevel=0.005, seg=2))
    objs.append(H.box("SD_TrimTop", (0.0, -0.095, h + 0.022), (w + 0.11, 0.038, 0.082), "breaker_grey", bevel=0.005, seg=2))
    # Frame masonry expansion bolts along jamb trims
    for side in (-1, 1):
        for bz in (0.36, 0.96, 1.56, 2.16):
            objs.append(H.cyl(f"SD_FrameWasher_{side}_{bz:.2f}", (side * (w * 0.5 + 0.012), -0.112, bz), (side * (w * 0.5 + 0.012), -0.110, bz), 0.009, "steel_dark", seg=14))
            objs.append(H.cyl(f"SD_FrameBolt_{side}_{bz:.2f}", (side * (w * 0.5 + 0.012), -0.117, bz), (side * (w * 0.5 + 0.012), -0.111, bz), 0.0062, "satin_inox", seg=6, bevel=0.0008))

    # AAA Low-profile beveled floor wear threshold plate w/ anti-slip grooves & 5 countersunk anchor bolts
    objs.append(H.box("SD_FloorThreshold", (0.0, -0.088, 0.013), (w - 0.20, 0.125, 0.026), "satin_inox", bevel=0.007, seg=3))
    for gy in (-0.115, -0.098, -0.080, -0.062):
        objs.append(H.box(f"SD_ThreshGroove_{gy:.3f}", (0.0, gy, 0.0262), (w - 0.24, 0.004, 0.0025), "steel_dark", bevel=0.0))
    for tx in (-1.02, -0.54, 0.0, 0.54, 1.02):
        objs.append(H.cyl(f"SD_ThreshBolt_{tx:+.2f}", (tx, -0.088, 0.024), (tx, -0.088, 0.0295), 0.0065, "steel_dark", seg=6, bevel=0.0008))

    # Twin heavy-gauge riveted industrial steel leaves + overlapping rubber-gasketed center astragal bar
    leaf_w = (w - 0.20) * 0.5 - 0.006
    objs.append(H.box("SD_Astragal", (0.0, -0.068, 1.16), (0.056, 0.024, 2.28), "steel_dark", bevel=0.0045, seg=2))
    objs.append(H.box("SD_AstragalSeal", (0.0, -0.056, 1.16), (0.018, 0.012, 2.26), "rubber", bevel=0.002))
    for az in (0.28, 0.72, 1.54, 1.98, 2.22):
        objs.append(H.cyl(f"SD_AstragalBolt_{az:.2f}", (0.0, -0.083, az), (0.0, -0.078, az), 0.005, "satin_inox", seg=6, bevel=0.0006))

    for side in (-1, 1):
        xc = side * (leaf_w * 0.5 + 0.006)
        objs.append(H.box(f"SD_Leaf_{side}", (xc, -0.022, 1.16), (leaf_w, 0.064, 2.30), "breaker_grey", bevel=0.0065, seg=2))
        # Upper recessed stiffener panel frame + bolted corner gussets + 9 deep beveled ventilation louvers
        objs.append(H.box(f"SD_UpFrame_{side}", (xc, -0.056, 1.72), (leaf_w - 0.20, 0.016, 0.80), "steel_dark", bevel=0.0045, seg=2))
        objs.append(H.box(f"SD_UpInset_{side}", (xc, -0.052, 1.72), (leaf_w - 0.26, 0.016, 0.72), "breaker_grey", bevel=0.003))
        objs.append(H.box(f"SD_LouverBack_{side}", (xc, -0.059, 1.72), (leaf_w - 0.34, 0.006, 0.62), "plastic_black", bevel=0.0))
        for k in range(9):
            lz = 1.44 + k * 0.068
            objs.append(H.box(f"SD_Louver_{side}_{k}", (xc, -0.068, lz), (leaf_w - 0.35, 0.022, 0.024),
                              "breaker_grey", bevel=0.0025, seg=2, rot=(math.radians(-28), 0, 0)))
        # Lower diagonal yellow-black industrial caution kickplate w/ 6 perimeter steel rivets
        objs.append(H.box(f"SD_HazardKick_{side}", (xc, -0.058, 0.23), (leaf_w - 0.05, 0.011, 0.31), "hazard_stripe", bevel=0.0035, seg=2))
        for rx_off in (-leaf_w * 0.44, 0.0, leaf_w * 0.44):
            for rz in (0.10, 0.36):
                objs.append(H.cyl(f"SD_KickRivet_{side}_{rx_off:+.2f}_{rz:.2f}", (xc + rx_off, -0.066, rz), (xc + rx_off, -0.061, rz), 0.0048, "satin_inox", seg=10))
        # Brushed steel horizontal panic crash bar + sculpted end actuator housings + pivot arms + bolts
        objs.append(H.cyl(f"SD_CrashBar_{side}", (xc - leaf_w * 0.34, -0.118, 1.04), (xc + leaf_w * 0.34, -0.118, 1.04), 0.0175, "satin_inox", seg=22, bevel=0.002))
        for bx in (-leaf_w * 0.34, leaf_w * 0.34):
            objs.append(H.box(f"SD_BarBase_{side}_{bx:+.2f}", (xc + bx, -0.064, 1.04), (0.068, 0.022, 0.115), "steel_dark", bevel=0.004, seg=2))
            objs.append(H.box(f"SD_BarArm_{side}_{bx:+.2f}", (xc + bx, -0.092, 1.04), (0.044, 0.064, 0.068), "steel_dark", bevel=0.004, seg=2))
            objs.append(H.cyl(f"SD_BarPivot_{side}_{bx:+.2f}", (xc + bx, -0.098, 1.002), (xc + bx, -0.098, 1.078), 0.006, "satin_inox", seg=12))
            for bdz in (-0.042, 0.042):
                objs.append(H.cyl(f"SD_BarBolt_{side}_{bx:+.2f}_{bdz:+.3f}", (xc + bx, -0.078, 1.04 + bdz), (xc + bx, -0.072, 1.04 + bdz), 0.0048, "satin_inox", seg=6))
        # AAA 5-Knuckle Heavy Industrial Mortise Pin Hinges w/ bolted leaf plates & removable top/bottom cap pins!
        hx = side * (leaf_w + 0.008)
        for hz in (0.34, 1.18, 2.02):
            for ki in range(5):
                kz = hz - 0.056 + ki * 0.023
                objs.append(H.cyl(f"SD_Knuckle_{side}_{hz:.2f}_{ki}", (hx, -0.074, kz), (hx, -0.074, kz + 0.021), 0.0135, "steel_dark", seg=22, bevel=0.0012))
                lx = hx + side * (0.036 if ki % 2 == 0 else -0.032)
                ly = -0.066 if ki % 2 == 0 else -0.056
                objs.append(H.box(f"SD_HingeLeaf_{side}_{hz:.2f}_{ki}", (lx, ly, kz + 0.0105), (0.064, 0.012, 0.020), "steel_dark", bevel=0.0018))
                if ki != 2:
                    objs.append(H.cyl(f"SD_HingeBolt_{side}_{hz:.2f}_{ki}", (lx, ly - 0.011, kz + 0.0105), (lx, ly - 0.005, kz + 0.0105), 0.0048, "satin_inox", seg=6, bevel=0.0006))
            objs.append(H.cyl(f"SD_HingePin_{side}_{hz:.2f}", (hx, -0.074, hz - 0.066), (hx, -0.074, hz + 0.068), 0.0068, "satin_inox", seg=16, bevel=0.0015))
            for pz in (hz - 0.066, hz + 0.068):
                objs.append(H.sphere(f"SD_PinTip_{side}_{hz:.2f}_{pz:.2f}", (hx, -0.074, pz), (0.019, 0.019, 0.014), "satin_inox", seg=14, rings=8))

    # Heavy bolted center padlock hasp + staple loop + sculpted brass padlock body w/ curved hardened steel shackle & keyhole!
    objs.append(H.box("SD_HaspPlate", (0.0, -0.084, 1.20), (0.165, 0.014, 0.072), "steel_dark", bevel=0.0035, seg=2))
    for rx in (-0.065, 0.065):
        for rz in (1.178, 1.222):
            objs.append(H.cyl(f"SD_HaspBolt_{rx:+.3f}_{rz:.3f}", (rx, -0.095, rz), (rx, -0.089, rz), 0.0048, "satin_inox", seg=6))
    objs.append(H.pipe("SD_StapleLoop", [(0.0, -0.088, 1.212), (0.0, -0.118, 1.212), (0.0, -0.118, 1.188), (0.0, -0.088, 1.188)], 0.006, "steel_dark", res=5))
    objs.append(H.pipe("SD_PadlockShackle", [
        (-0.019, -0.108, 1.168), (-0.019, -0.108, 1.214), (-0.012, -0.108, 1.228),
        (0.0, -0.108, 1.232), (0.012, -0.108, 1.228), (0.019, -0.108, 1.214), (0.019, -0.108, 1.168)
    ], 0.0062, "satin_inox", res=6))
    objs.append(H.box("SD_PadlockBody", (0.0, -0.108, 1.132), (0.062, 0.030, 0.074), "brass", bevel=0.006, seg=3))
    objs.append(H.cyl("SD_PadlockKeyCyl", (0.0, -0.108, 1.092), (0.0, -0.108, 1.098), 0.009, "steel_dark", seg=14))
    return objs


# --------------------------------------------------------------------------------------
# 3. CTCC_LOC04_ExamLamp — Ceiling Articulated Minor-Surgery Shadowless Exam Lamp
#    Origin at ceiling mount (Z=0), hangs down cleanly to Z=-1.30m (head at y=2.28m when mounted at y=3.58m!)
# --------------------------------------------------------------------------------------

def build_loc04_exam_lamp():
    body = []
    glow = []

    # Ceiling bolted steel mounting flange + swivel column
    body.append(H.cyl("LampCeilingPlate", (0, 0, -0.03), (0, 0, 0.0), 0.16, "enamel_white", seg=20, bevel=0.006))
    body.append(H.cyl("LampDownTube", (0, 0, -0.58), (0, 0, -0.02), 0.032, "satin_inox", seg=16))
    body.append(H.cyl("LampSwivelHub", (0, 0, -0.64), (0, 0, -0.54), 0.056, "cab_cream_mint", seg=16, bevel=0.006))

    # Counterbalanced angled articulation arm + spring cylinder + curved yoke!
    body.append(H.pipe("LampArmUpper", [(0, 0, -0.59), (0.28, -0.14, -0.78), (0.42, -0.22, -0.96)], 0.020, "cab_cream_mint", res=4))
    body.append(H.cyl("LampSpringCyl", (0.04, -0.02, -0.54), (0.24, -0.12, -0.70), 0.026, "satin_inox", seg=12))
    # Forked stainless C-yoke holding the circular shadowless reflector dome centered slightly offset at (0.18, -0.10, -1.24)
    cx, cy, cz = 0.18, -0.10, -1.24
    body.append(H.pipe("LampYoke", [
        (0.42, -0.22, -0.96), (0.46, -0.24, -1.16), (cx + 0.25, cy, cz),
    ], 0.015, "satin_inox", res=4))

    # Sculpted circular domed Vietnamese shadowless exam lamp head (Ø0.48m, tilted 8 deg toward stretcher!)
    rot_head = (math.radians(8), math.radians(-10), 0)
    body.append(H.lathe("LampDome", [
        (0.0, 0.145), (0.08, 0.140), (0.175, 0.108), (0.238, 0.048),
        (0.244, 0.010), (0.232, 0.0), (0.215, 0.022), (0.0, 0.035)
    ], (cx, cy, cz), "cab_cream_mint", seg=28, rot=rot_head))
    # Chrome perimeter positioning grab ring around dome rim
    ring_pts = [(cx + math.cos(k * math.tau / 24) * 0.265, cy + math.sin(k * math.tau / 24) * 0.265, cz + 0.01) for k in range(24)]
    body.append(H.pipe("LampGrabRing", ring_pts, 0.009, "satin_inox", res=4, cyclic=True))
    # Central detachable sterile positioning handle pointing down
    body.append(H.lathe("SterileHandle", [
        (0.0, -0.135), (0.018, -0.132), (0.015, -0.025), (0.028, 0.0), (0.0, 0.0)
    ], (cx, cy, cz), "enamel_white", seg=14))
    # 5 recessed frosted optical reflector lenses on underside of dome (WarmGlow!)
    for k in range(5):
        a = k * math.tau / 5.0
        lx = cx + math.cos(a) * 0.125
        ly = cy + math.sin(a) * 0.125
        glow.append(H.cyl(f"Lens_{k}", (lx, ly, cz - 0.008), (lx, ly, cz + 0.012), 0.056, "WarmGlow", seg=14))

    return {"LampBody": body, "LampGlow": glow}


# --------------------------------------------------------------------------------------
# 4. CTCC_LOC04_XRayViewer — Dual-Panel Wall-Mounted Vietnamese Hospital X-Ray Lightbox
#    Width 0.86m (X), Depth 0.11m (-Y), Height 0.58m (Z), back flush at Y=0, front faces -Y!
# --------------------------------------------------------------------------------------

def build_loc04_xray_viewer():
    k_ad = AD.Kit("hero")
    body = []
    screen = []
    w, h, d = 0.86, 0.58, 0.11

    # Wall rubber gasket + brushed stainless/cream-enameled sheet-metal viewer box + mitered stepped bezel
    body.append(H.box("XRayWallGasket", (0.0, -0.002, 0.0), (w + 0.012, 0.004, h + 0.012), "rubber", bevel=0.001, seg=1))
    body.append(H.box("XRayCase", (0.0, -d * 0.5, 0.0), (w, d, h), "cab_cream_mint", bevel=0.008, seg=2))
    AD.rect_ring(k_ad, body, "XRayBezel", 0.0, -d - 0.010, 0.0, w + 0.020, h + 0.020, 0.044, 0.024,
                 "satin_inox", bevel=0.005, seg=2, side="Y")
    body.append(H.box("XRayControlStrip", (0.0, -d - 0.012, -h * 0.5 + 0.032), (w - 0.06, 0.022, 0.064), "satin_inox", bevel=0.004, seg=2))
    # 8 perimeter stainless bezel screws + 4 corner wall mounting cleats
    for sx in (-1, 1):
        for sz in (-1, 1):
            AD.screw(k_ad, body, f"XRayBezScr_{sx:+d}_{sz:+d}",
                     (sx * (w * 0.5 - 0.016), -d - 0.022, sz * (h * 0.5 - 0.016)), (0, -1, 0),
                     mat="steel_dark", r=0.0048, h=0.002, seg=8)
            body.append(H.box(f"XRayWallCleat_{sx:+d}_{sz:+d}", (sx * (w * 0.5 + 0.018), -0.010, sz * (h * 0.5 - 0.07)),
                              (0.036, 0.014, 0.056), "satin_inox", bevel=0.003))
            AD.screw(k_ad, body, f"XRayCleatScr_{sx:+d}_{sz:+d}",
                     (sx * (w * 0.5 + 0.022), -0.018, sz * (h * 0.5 - 0.07)), (0, -1, 0),
                     mat="steel_dark", r=0.0045, h=0.002, seg=8)
    # Center dual-bay divider trim + top spring-loaded roller film-retention bar w/ 6 roller clips!
    body.append(H.box("XRayCenterMullion", (0.0, -d - 0.012, 0.006), (0.016, 0.016, h - 0.096), "satin_inox", bevel=0.003, seg=2))
    body.append(H.cyl("FilmClipBar", (-w * 0.44, -d - 0.024, h * 0.5 - 0.044), (w * 0.44, -d - 0.024, h * 0.5 - 0.044), 0.009, "satin_inox", seg=16))
    for fx in (-0.34, -0.20, -0.06, 0.06, 0.20, 0.34):
        body.append(H.cyl(f"FilmRoller_{fx:+.2f}", (fx - 0.018, -d - 0.024, h * 0.5 - 0.044),
                          (fx + 0.018, -d - 0.024, h * 0.5 - 0.044), 0.013, "rubber", seg=14, bevel=0.002))
        body.append(H.box(f"FilmClipSpring_{fx:+.2f}", (fx, -d - 0.018, h * 0.5 - 0.032), (0.014, 0.014, 0.022), "satin_inox", bevel=0.002))
    body.append(H.box("BottomLedge", (0.0, -d - 0.026, -h * 0.5 + 0.056), (w - 0.05, 0.036, 0.014), "satin_inox", bevel=0.003, seg=2))
    # Dual bay power rockers, pilot indicator lamps, knurled dimmer & cooling louvers on both side cheeks!
    for swx in (-0.34, 0.06):
        body.append(H.box(f"PowerBezel_{swx:+.2f}", (swx, -d - 0.024, -h * 0.5 + 0.028), (0.034, 0.010, 0.042), "plastic_black", bevel=0.002))
        body.append(H.box(f"PowerSwitch_{swx:+.2f}", (swx, -d - 0.028, -h * 0.5 + 0.028), (0.022, 0.016, 0.030), "pccc_red", bevel=0.003, rot=(0.18, 0, 0)))
    body.append(H.cyl("PowerLedBezel", (-0.295, -d - 0.022, -h * 0.5 + 0.028), (-0.295, -d - 0.028, -h * 0.5 + 0.028), 0.0085, "satin_inox", seg=12))
    body.append(H.cyl("PowerLed", (-0.295, -d - 0.027, -h * 0.5 + 0.028), (-0.295, -d - 0.033, -h * 0.5 + 0.028), 0.006, "oxygen_green", seg=12))
    AD.knurled_collar(k_ad, body, "DimmerKnob", (-0.24, -d - 0.018, -h * 0.5 + 0.028), (-0.24, -d - 0.040, -h * 0.5 + 0.028), 0.016,
                      "plastic_black", seg=16, ribs=12)
    body.append(H.cyl("DimmerCap", (-0.24, -d - 0.038, -h * 0.5 + 0.028), (-0.24, -d - 0.043, -h * 0.5 + 0.028), 0.011, "satin_inox", seg=14))
    AD.label_plate(k_ad, body, "XRayRatingPlate", (0.28, -d - 0.024, -h * 0.5 + 0.028), (0.12, 0.032), mat="paper",
                   normal=(0, -1, 0), thickness=0.0018, rivets=True, rivet_mat="steel_dark")
    for sx in (-w * 0.5 - 0.003, w * 0.5 + 0.003):
        for kz in range(7):
            body.append(H.box(f"XRaySideVent_{sx:+.3f}_{kz}", (sx, -d * 0.5, -0.14 + kz * 0.045),
                              (0.008, 0.062, 0.012), "steel_dark", bevel=0.001))
    # Strain-relief gland + hanging black power cord dropping cleanly down from bottom left
    body.append(H.cyl("PowerGland", (-0.36, -0.04, -h * 0.5 + 0.004), (-0.36, -0.04, -h * 0.5 - 0.028), 0.012, "plastic_black", seg=12))
    body.append(H.pipe("PowerCord", [
        (-0.36, -0.04, -h * 0.5 - 0.022), (-0.38, -0.02, -h * 0.5 - 0.22),
        (-0.36, -0.015, -h * 0.5 - 0.38), (-0.34, -0.015, -h * 0.5 - 0.52)
    ], 0.0065, "rubber", res=5))

    # Crisp 0..1 planar-UV backlit radiograph face (passthrough material XRayFilmMat mapped in Unity!)
    screen.append(_passthrough_screen_quad("XRayAcrylicFace", (0.0, -d - 0.005, 0.006), (w - 0.08, h - 0.115),
                                           axis="Y", kind="XRayFilmMat", facing=-1))
    return {"ViewerBody": body, "ViewerScreen": screen}


# --------------------------------------------------------------------------------------
# 5. CTCC_PROP_PatientMonitorCart (COMPLETE CYCLES HERO REBUILD — fixes glowing green cube!)
#    Screen faces -Y with exact 0..1 UV on passthrough MonitorScreen! Height 1.38 m.
# --------------------------------------------------------------------------------------

def build_patient_monitor_cart_hero():
    body = []
    screen = []

    # 5-leg rolling stainless base w/ dual-wheel medical casters + heavy chrome column
    for k in range(5):
        a = k * math.tau / 5.0
        ex, ey = math.cos(a) * 0.29, math.sin(a) * 0.29
        body.append(H.cyl(f"BaseArm_{k}", (0, 0, 0.095), (ex, ey, 0.068), 0.018, "satin_inox", seg=10))
        body.append(H.cyl(f"CasterStem_{k}", (ex, ey, 0.036), (ex, ey, 0.072), 0.010, "satin_inox", seg=8))
        body.append(H.cyl(f"CasterWheel_{k}", (ex - 0.014, ey, 0.030), (ex + 0.014, ey, 0.030), 0.030, "rubber", seg=14))
    body.append(H.cyl("BaseHub", (0, 0, 0.07), (0, 0, 0.14), 0.048, "steel_dark", seg=16))
    body.append(H.cyl("CenterPole", (0, 0, 0.12), (0, 0, 1.02), 0.028, "satin_inox", seg=18))
    # Steel wire accessory basket w/ rolled navy NIBP blood pressure cuff & coiled SpO2 cable!
    body.append(H.box("BasketFrame", (0, -0.10, 0.70), (0.30, 0.20, 0.14), "cab_cream_mint", bevel=0.008))
    body.append(H.box("BasketCavity", (0, -0.10, 0.715), (0.26, 0.16, 0.12), "steel_dark", bevel=0.004))
    body.append(H.cyl("BPCuffRoll", (-0.06, -0.10, 0.72), (-0.06, -0.10, 0.84), 0.044, "cloth_navy", seg=14))
    body.append(H.box("MonitorPlate", (0, 0, 1.02), (0.40, 0.32, 0.028), "steel_dark", bevel=0.006))

    # Sculpted early-2000s medical CRT vital-signs monitor casing tilted gently upward (-5 deg)
    tilt = (math.radians(-5), 0, 0)
    body.append(H.box("MonitorShell", (0, 0.02, 1.19), (0.36, 0.27, 0.30), "monitor_ivory", bevel=0.018, seg=3, rot=tilt))
    # Rear cooling vent louvers on back of monitor shell
    for k in range(5):
        body.append(H.box(f"RearVent_{k}", (0, 0.156, 1.13 + k * 0.030), (0.24, 0.010, 0.012), "steel_dark", bevel=0.002, rot=tilt))
    # Deep recessed matte-black CRT front bezel frame surrounding screen cleanly!
    body.append(H.box("FrontBezelFrame", (0, -0.118, 1.212), (0.32, 0.030, 0.228), "plastic_black", bevel=0.008, rot=tilt))
    # Exact 0..1 planar-UV CRT screen quad sitting 1mm proud of inner bezel (facing -Y!)
    screen.append(_passthrough_screen_quad("MonitorCRTFace", (0.0, -0.136, 1.213), (0.275, 0.195),
                                           axis="Y", kind="MonitorScreen", facing=-1, rot=tilt))
    # Lower control strip: chrome rotary dial, 5 tactile softkeys & power indicator LED
    body.append(H.cyl("RotaryEncoder", (0.115, -0.122, 1.078), (0.115, -0.152, 1.078), 0.016, "enamel_blue", seg=16))
    for i, kmat in enumerate(("pccc_red", "enamel_blue", "cab_cream_mint", "cab_cream_mint", "cab_cream_mint")):
        body.append(H.box(f"SoftKey_{i}", (-0.115 + i * 0.044, -0.130, 1.076), (0.028, 0.014, 0.018), kmat, bevel=0.002, rot=tilt))
    # Top chrome carrying handle + side sensor connector block + realistic coiled multi-lead ECG harness!
    body.append(H.pipe("CarryHandle", [(-0.12, 0.0, 1.335), (-0.12, 0.0, 1.395), (0.12, 0.0, 1.395), (0.12, 0.0, 1.335)], 0.012, "satin_inox", res=4))
    body.append(H.box("SensorJackBlock", (0.184, -0.02, 1.15), (0.022, 0.14, 0.10), "steel_dark", bevel=0.003))
    cable = [(0.195 + 0.032 * math.sin(k * 0.85), -0.02 + 0.036 * math.cos(k * 0.85), 1.14 - k * 0.036) for k in range(13)]
    body.append(H.pipe("ECGLeadHarness", cable, 0.0065, "rubber", res=3))
    cable2 = [(0.195 + 0.024 * math.cos(k * 0.9), -0.06 + 0.028 * math.sin(k * 0.9), 1.12 - k * 0.034) for k in range(11)]
    body.append(H.pipe("SpO2LeadCable", cable2, 0.005, "enamel_blue", res=3))

    return {"MonitorBody": body, "MonitorScreenPart": screen}


# --------------------------------------------------------------------------------------
# 6. CTCC_ENV_StairwellBarrier — Realistic 1987 Vietnamese Hospital Folding Steel Caution Barricade
#    Exact footprint matching existing sign mount (W=2.16m, H=1.12m, D=0.46m)!
# --------------------------------------------------------------------------------------

def build_stairwell_barrier_hero():
    objs = []
    # Twin heavy welded tubular A-frame steel legs w/ rubber floor glides & diagonal cross-braces
    for sx in (-0.98, 0.98):
        objs.append(H.cyl(f"LegF_{sx:+.2f}", (sx, -0.22, 0.02), (sx, -0.02, 1.08), 0.020, "er_door_sage", seg=12))
        objs.append(H.cyl(f"LegB_{sx:+.2f}", (sx, 0.22, 0.02), (sx, 0.02, 1.08), 0.020, "er_door_sage", seg=12))
        objs.append(H.cyl(f"LegTie_{sx:+.2f}", (sx, -0.17, 0.26), (sx, 0.17, 0.26), 0.014, "steel_dark", seg=10))
        for sy in (-0.22, 0.22):
            objs.append(H.cyl(f"LegFoot_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.0), (sx, sy, 0.038), 0.026, "rubber", seg=12))
    # Main wide yellow-black diagonal caution crossbeam (Z = 0.86) + lower tubular stabilizer bar (Z = 0.42)
    objs.append(H.box("HazardCrossBeam", (0.0, 0.0, 0.84), (2.14, 0.048, 0.165), "hazard_stripe", bevel=0.006))
    objs.append(H.cyl("LowerRail", (-0.98, 0.0, 0.42), (0.98, 0.0, 0.42), 0.018, "er_door_sage", seg=12))
    # Upper sign mounting yoke holding Sign_KhuBClosed cleanly at Z=1.18!
    for sx in (-0.36, 0.36):
        objs.append(H.cyl(f"SignPost_{sx:+.2f}", (sx, 0.0, 0.90), (sx, 0.0, 1.38), 0.014, "steel_dark", seg=10))
    objs.append(H.box("SignBackPlate", (0.0, 0.012, 1.18), (0.88, 0.022, 0.46), "steel_dark", bevel=0.004))
    # Draped steel caution chain hanging in a natural catenary under the hazard beam
    chain_pts = [(-0.92 + (k / 14.0) * 1.84, -0.035, 0.74 - 0.16 * math.sin((k / 14.0) * math.pi)) for k in range(15)]
    objs.append(H.pipe("CautionChain", chain_pts, 0.009, "satin_inox", res=3))
    return objs


# --------------------------------------------------------------------------------------
# 7. Cycles Hero Upgrades of LOC04 Stretcher, O2 Cart, Instrument Trolley & Wall Gas Manifold
# --------------------------------------------------------------------------------------

def build_emergency_stretcher_hero():
    objs = []
    # Lower welded satin-inox tubular chassis + 9-bar wire storage rack + 4 rubber casters w/ forks & bumpers
    for sx in (-0.32, 0.32):
        objs.append(H.cyl(f"LowRail_{sx:+.2f}", (sx, -0.78, 0.26), (sx, 0.78, 0.26), 0.018, "satin_inox", seg=12))
    for sy in (-0.76, 0.76):
        objs.append(H.cyl(f"LowCross_{sy:+.2f}", (-0.32, sy, 0.26), (0.32, sy, 0.26), 0.018, "satin_inox", seg=12))
    for i in range(9):
        wy = -0.64 + i * 0.16
        objs.append(H.cyl(f"WireShelf_{i}", (-0.30, wy, 0.27), (0.30, wy, 0.27), 0.0055, "satin_inox", seg=6))
    for sx in (-0.32, 0.32):
        for sy in (-0.74, 0.74):
            objs.append(H.cyl(f"Wheel_{sx:+.2f}_{sy:+.2f}", (sx - 0.022, sy, 0.072), (sx + 0.022, sy, 0.072), 0.072, "rubber", seg=16))
            objs.append(H.cyl(f"WheelHub_{sx:+.2f}_{sy:+.2f}", (sx - 0.026, sy, 0.072), (sx + 0.026, sy, 0.072), 0.034, "satin_inox", seg=12))
            objs.append(H.cyl(f"Col_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.13), (sx, sy, 0.74), 0.021, "satin_inox", seg=12))
            objs.append(H.cyl(f"Bumper_{sx:+.2f}_{sy:+.2f}", (sx * 1.15, sy * 1.28, 0.72), (sx * 1.15, sy * 1.28, 0.775), 0.050, "rubber", seg=14))
    # Deck pan, sculpted pebbled trauma vinyl mattress, inclined head pad & soft creased hospital pillow
    objs.append(H.box("DeckPan", (0, 0, 0.745), (0.72, 1.96, 0.048), "cab_cream_mint", bevel=0.008))
    objs.append(H.box("TraumaMattress", (0, -0.14, 0.81), (0.69, 1.48, 0.095), "trauma_vinyl", bevel=0.030, seg=3))
    objs.append(H.box("HeadRestPad", (0, 0.73, 0.875), (0.69, 0.45, 0.090), "trauma_vinyl", bevel=0.028, seg=3, rot=(math.radians(18), 0, 0)))
    objs.append(H.box("TraumaPillow", (0, 0.74, 0.945), (0.49, 0.29, 0.098), "cotton_sheet", bevel=0.038, seg=3, rot=(math.radians(16), 0, 0.04)))
    # Folded green surgical patient sheet resting neatly across foot end of stretcher
    objs.append(H.box("FootBlanket", (0, -0.64, 0.88), (0.66, 0.44, 0.052), "blanket_jade", bevel=0.018, seg=3, rot=(0, 0, -0.02)))
    # Side folding stainless guard rails, end push bars & corner IV rod
    for sx in (-0.37, 0.37):
        objs.append(H.pipe(f"SideRail_{sx:+.2f}", [(sx, -0.52, 0.76), (sx, -0.48, 1.04), (sx, 0.48, 1.04), (sx, 0.52, 0.76)], 0.013, "satin_inox", res=4))
        for ry in (-0.22, 0.0, 0.22):
            objs.append(H.cyl(f"RailBal_{sx:+.2f}_{ry:+.2f}", (sx, ry, 0.76), (sx, ry, 1.04), 0.008, "satin_inox", seg=8))
    for sy in (-0.98, 0.98):
        objs.append(H.pipe(f"PushBar_{sy:+.2f}", [(-0.28, sy, 0.76), (-0.28, sy, 0.98), (0.28, sy, 0.98), (0.28, sy, 0.76)], 0.014, "satin_inox", res=4))
    objs.append(H.cyl("ER_IVPole", (0.35, 0.92, 0.74), (0.35, 0.92, 1.88), 0.011, "satin_inox", seg=10))
    objs.append(H.pipe("ER_IVHook", [(0.24, 0.92, 1.84), (0.35, 0.92, 1.88), (0.46, 0.92, 1.84)], 0.005, "satin_inox", res=3))
    return objs


def build_oxygen_cylinder_cart_hero():
    body = []
    fluid = []
    # Glossy green high-pressure medical O2 cylinder w/ white medical shoulder collar!
    body.append(H.lathe("O2TankBody", [
        (0.0, 0.06), (0.108, 0.06), (0.112, 0.08), (0.112, 1.08), (0.0, 1.08)
    ], (0, 0.02, 0), "oxygen_green", seg=26))
    body.append(H.lathe("O2TankShoulder", [
        (0.0, 1.08), (0.112, 1.08), (0.104, 1.18), (0.072, 1.26), (0.036, 1.32), (0.036, 1.37), (0.0, 1.37)
    ], (0, 0.02, 0), "enamel_white", seg=26))
    body.append(H.cyl("ValveStem", (0, 0.02, 1.37), (0, 0.02, 1.49), 0.018, "brass", seg=14))
    wheel_pts = [(0.044 * math.cos(k * math.tau / 14), 0.02 + 0.044 * math.sin(k * math.tau / 14), 1.50) for k in range(14)]
    body.append(H.pipe("ValveWheel", wheel_pts, 0.008, "plastic_black", res=3, cyclic=True))
    body.append(H.cyl("RegArm", (0, 0.02, 1.43), (0.115, -0.04, 1.43), 0.014, "brass", seg=12))
    for gx, gz in ((0.085, 1.49), (0.148, 1.47)):
        body.append(H.cyl(f"Gauge_{gx:.2f}", (gx, -0.02, gz), (gx, -0.065, gz), 0.031, "satin_inox", seg=16))
        body.append(H.cyl(f"GaugeFace_{gx:.2f}", (gx, -0.063, gz), (gx, -0.068, gz), 0.025, "paper", seg=16))
    fluid.append(H.cyl("HumidifierJar", (0.12, -0.04, 1.24), (0.12, -0.04, 1.38), 0.032, "SalineFluid", seg=16))
    body.append(H.cyl("HumidifierCap", (0.12, -0.04, 1.38), (0.12, -0.04, 1.41), 0.034, "monitor_ivory", seg=16))
    # Welded steel hand truck cart w/ cradle collar, safety chain & rubber wheels
    body.append(H.box("CartToePlate", (0, 0.02, 0.05), (0.31, 0.31, 0.018), "steel_dark", bevel=0.004))
    body.append(H.pipe("CartFrame", [
        (-0.14, 0.14, 0.06), (-0.14, 0.14, 1.18), (-0.14, 0.25, 1.24),
        (0.14, 0.25, 1.24), (0.14, 0.14, 1.18), (0.14, 0.14, 0.06)
    ], 0.014, "breaker_grey", res=4))
    collar = [(0.126 * math.cos(a), 0.02 + 0.126 * math.sin(a), 0.82) for a in [i * math.tau / 20 for i in range(20)]]
    body.append(H.pipe("TankCradle", collar, 0.010, "satin_inox", res=3, cyclic=True))
    body.append(H.cyl("Axle", (-0.23, 0.17, 0.105), (0.23, 0.17, 0.105), 0.012, "satin_inox", seg=10))
    for sx in (-0.20, 0.20):
        body.append(H.cyl(f"CartWheel_{sx:+.2f}", (sx - 0.022, 0.17, 0.105), (sx + 0.022, 0.17, 0.105), 0.104, "rubber", seg=18))
        body.append(H.cyl(f"CartHub_{sx:+.2f}", (sx - 0.026, 0.17, 0.105), (sx + 0.026, 0.17, 0.105), 0.048, "satin_inox", seg=14))
    return {"O2Body": body, "O2Fluid": fluid}


def build_instrument_trolley_hero():
    body = []
    glass = []
    for sx in (-0.33, 0.33):
        for sy in (-0.20, 0.20):
            body.append(H.cyl(f"TLeg_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.06), (sx, sy, 0.86), 0.013, "satin_inox", seg=10))
            body.append(H.cyl(f"TCaster_{sx:+.2f}_{sy:+.2f}", (sx - 0.012, sy, 0.034), (sx + 0.012, sy, 0.034), 0.034, "rubber", seg=12))
    for tz in (0.28, 0.78):
        body.append(H.box(f"Tray_{tz:.2f}", (0, 0, tz), (0.68, 0.42, 0.024), "satin_inox", bevel=0.005))
        body.append(H.pipe(f"Guard_{tz:.2f}", [
            (-0.33, -0.20, tz + 0.068), (0.33, -0.20, tz + 0.068), (0.33, 0.20, tz + 0.068), (-0.33, 0.20, tz + 0.068)
        ], 0.006, "satin_inox", res=3, cyclic=True))
    body.append(H.pipe("PushHandleL", [(-0.33, -0.20, 0.86), (-0.38, -0.20, 0.91), (-0.38, 0.20, 0.91), (-0.33, 0.20, 0.86)], 0.012, "satin_inox", res=3))
    # Top tray clinical instruments: stainless cotton drum, kidney basin, forceps, antiseptic bottles & yellow sharps box!
    body.append(H.cyl("CottonDrum", (-0.17, 0.02, 0.792), (-0.17, 0.02, 0.918), 0.088, "satin_inox", seg=22, bevel=0.006))
    body.append(H.cyl("DrumLid", (-0.17, 0.02, 0.914), (-0.17, 0.02, 0.932), 0.092, "satin_inox", seg=22, bevel=0.004))
    body.append(H.box("KidneyTray", (0.12, -0.06, 0.808), (0.21, 0.11, 0.032), "satin_inox", bevel=0.014, seg=3, rot=(0, 0, 0.14)))
    body.append(H.cyl("ForcepsA", (0.04, -0.06, 0.824), (0.20, -0.04, 0.828), 0.004, "satin_inox", seg=6))
    for bx, by, bh, bmat in ((0.06, 0.09, 0.138, "amber_glass"), (0.15, 0.11, 0.118, "pccc_red"), (0.23, 0.07, 0.128, "SalineFluid")):
        target = glass if bmat == "SalineFluid" else body
        target.append(H.cyl(f"Bottle_{bx:.2f}", (bx, by, 0.792), (bx, by, 0.792 + bh), 0.028, bmat, seg=14, bevel=0.004))
        body.append(H.cyl(f"Cap_{bx:.2f}", (bx, by, 0.792 + bh), (bx, by, 0.792 + bh + 0.022), 0.014, "plastic_black", seg=12))
    # Lower shelf sterile green drapes + yellow biohazard sharps container!
    body.append(H.box("SterileStackA", (-0.12, 0.0, 0.335), (0.32, 0.28, 0.082), "blanket_jade", bevel=0.016, seg=3))
    body.append(H.box("SterileStackB", (-0.12, 0.0, 0.415), (0.28, 0.24, 0.072), "cotton_sheet", bevel=0.014, seg=3, rot=(0, 0, 0.06)))
    body.append(H.box("SharpsBox", (0.19, 0.0, 0.41), (0.16, 0.16, 0.23), "hazard_stripe", bevel=0.008))
    body.append(H.box("SharpsLid", (0.19, 0.0, 0.532), (0.172, 0.172, 0.022), "pccc_red", bevel=0.004))
    return {"TrolleyBody": body, "TrolleyGlass": glass}


def build_wall_gas_manifold_hero():
    k = AD.Kit("hero")
    body = []
    glass = []
    # wall gasket + extruded headwall trunking with shadow reveals
    body.append(k.box("HeadwallGasket", (0, -0.002, 0), (1.38, 0.004, 0.222), "rubber", bevel=0.0015, seg=1))
    body.append(k.box("HeadwallStrip", (0, -0.045, 0), (1.42, 0.09, 0.24), "cab_cream_mint", bevel=0.008, seg=2))
    for rz in (-0.074, 0.074):
        AD.joint_reveal(k, body, f"HeadwallGroove_{rz:+.3f}", (-0.70, -0.092, rz), (0.70, -0.092, rz),
                        width=0.005, depth=0.003, mat="plastic_black", normal=(0, -1, 0))
    # satin stainless bumper rails with end caps and countersunk fasteners
    for s, rz in ((1, 0.122), (-1, -0.122)):
        body.append(k.box(f"HeadwallTrim_{s:+d}", (0, -0.050, rz), (1.44, 0.104, 0.018), "satin_inox", bevel=0.004, seg=2))
        body.append(k.box(f"HeadwallTrimStep_{s:+d}", (0, -0.056, rz + s * 0.013), (1.42, 0.090, 0.010),
                          "satin_inox", bevel=0.002, seg=1))
        for ex in (-0.715, 0.715):
            body.append(k.box(f"HeadwallTrimCap_{s:+d}_{ex:+.2f}", (ex, -0.050, rz), (0.026, 0.108, 0.026),
                              "satin_inox", bevel=0.004, seg=1))
            AD.screw(k, body, f"HeadwallTrimScr_{s:+d}_{ex:+.2f}", (ex, -0.104, rz), (0, -1, 0),
                     mat="steel_dark", r=0.0045, h=0.0015, slot_mat="plastic_black", seg=8)
    # gas outlet stations: stepped bezel, quick-connect port, color-coded ring, label
    stations = (
        (-0.44, "oxygen_green", "oxygen_green"),
        (-0.14, "hazard_stripe", "hazard_stripe"),
        (0.24, "enamel_blue", "enamel_blue"),
        (0.50, "monitor_ivory", "plastic_ivory"),
    )
    for ox, mat, ringmat in stations:
        body.append(k.box(f"OutletBox_{ox:+.2f}", (ox, -0.092, 0), (0.135, 0.042, 0.135), mat, bevel=0.006, seg=2))
        AD.rect_ring(k, body, f"OutletBead_{ox:+.2f}", ox, -0.118, 0, 0.118, 0.118, 0.014, 0.010,
                     "monitor_ivory", bevel=0.002, seg=1, side="Y")
        body.append(k.cyl(f"OutletPort_{ox:+.2f}", (ox, -0.108, 0), (ox, -0.140, 0), 0.022, "satin_inox", seg=16))
        AD._annulus(k, body, f"OutletRing_{ox:+.2f}", (ox, -0.141, 0), (0, -1, 0), 0.027, 0.016, 0.005,
                    ringmat, seg=18)
        body.append(k.cyl(f"OutletBore_{ox:+.2f}", (ox, -0.140, 0), (ox, -0.145, 0), 0.015, "plastic_black", seg=14))
        for pin in (-0.007, 0.007):
            body.append(k.cyl(f"OutletPin_{ox:+.2f}_{pin:+.3f}", (ox + pin, -0.144, 0), (ox + pin, -0.149, 0),
                              0.0028, "brass", seg=8))
        for sx in (-1, 1):
            for sz in (-1, 1):
                AD.screw(k, body, f"OutletScr_{ox:+.2f}_{sx:+d}{sz:+d}",
                         (ox + sx * 0.052, -0.114, sz * 0.052), (0, -1, 0), mat="steel_dark",
                         r=0.004, h=0.0014, slot_mat="plastic_black", seg=8)
        AD.label_plate(k, body, f"OutletLabel_{ox:+.2f}", (ox, -0.1138, -0.078), (0.092, 0.018),
                       mat="plastic_ivory", normal=(0, -1, 0), thickness=0.0012, rivets=False)
    # oxygen flowmeter: glass tube, scale backing, control knob, outlet nipple
    body.append(k.box("FlowScaleBack", (-0.44, -0.128, -0.008), (0.036, 0.016, 0.196), "satin_inox", bevel=0.004, seg=1))
    for gi in range(5):
        body.append(k.box(f"FlowScaleTick_{gi}", (-0.4585, -0.137, -0.086 + gi * 0.038), (0.005, 0.002, 0.0018),
                          "plastic_black", bevel=0.0, seg=1))
    glass.append(k.cyl("Flowmeter", (-0.44, -0.146, -0.100), (-0.44, -0.146, 0.090), 0.014, "Glass", seg=16))
    body.append(k.cyl("FlowBase", (-0.44, -0.146, -0.122), (-0.44, -0.146, -0.098), 0.020, "satin_inox", seg=14))
    body.append(k.cyl("FlowTop", (-0.44, -0.146, 0.088), (-0.44, -0.146, 0.116), 0.020, "satin_inox", seg=14))
    AD.knurled_collar(k, body, "FlowKnob", (-0.44, -0.146, 0.120), (-0.44, -0.146, 0.142), 0.017,
                      "oxygen_green", seg=14, ribs=10)
    body.append(k.cyl("FlowNipple", (-0.44, -0.158, -0.060), (-0.44, -0.172, -0.060), 0.006, "brass", seg=10))
    # vacuum regulator: gauge dial, control knob, jar yoke, lid wing nuts, overflow trap
    body.append(k.cyl("VacGaugeBody", (-0.14, -0.122, 0.048), (-0.14, -0.146, 0.048), 0.032, "satin_inox", seg=20))
    body.append(k.cyl("VacGaugeFace", (-0.14, -0.146, 0.048), (-0.14, -0.149, 0.048), 0.026, "plastic_ivory", seg=18))
    body.append(k.box("VacGaugeNeedle", (-0.14, -0.1505, 0.052), (0.003, 0.0012, 0.022), "pccc_red", bevel=0.0,
                      seg=1, rot=(0, math.radians(30), 0)))
    body.append(k.cyl("VacGaugeHub", (-0.14, -0.149, 0.048), (-0.14, -0.153, 0.048), 0.005, "steel_dark", seg=10))
    AD.knurled_collar(k, body, "VacRegKnob", (-0.14, -0.145, -0.026), (-0.14, -0.168, -0.026), 0.018,
                      "hazard_stripe", seg=14, ribs=12)
    body.append(k.box("VacJarBracket", (-0.14, -0.095, -0.140), (0.150, 0.070, 0.022), "satin_inox", bevel=0.004, seg=1))
    body.append(k.box("VacJarYoke", (-0.14, -0.132, -0.225), (0.132, 0.012, 0.022), "satin_inox", bevel=0.003, seg=1))
    for sx in (-0.062, 0.062):
        body.append(k.box(f"VacJarStrap_{sx:+.2f}", (-0.14 + sx, -0.095, -0.215), (0.010, 0.060, 0.155),
                          "satin_inox", bevel=0.003, seg=1))
    glass.append(k.cyl("SuctionJar", (-0.14, -0.125, -0.390), (-0.14, -0.125, -0.145), 0.058, "SalineFluid", seg=22))
    glass.append(k.cyl("SuctionJarNeck", (-0.14, -0.125, -0.145), (-0.14, -0.125, -0.128), 0.036, "SalineFluid", seg=18))
    body.append(k.cyl("SuctionLid", (-0.14, -0.125, -0.150), (-0.14, -0.125, -0.112), 0.062, "plastic_black", seg=20))
    body.append(k.cyl("SuctionLidStep", (-0.14, -0.125, -0.112), (-0.14, -0.125, -0.100), 0.044, "plastic_black", seg=18))
    for sx in (-0.040, 0.040):
        body.append(k.cyl(f"SuctionWingNut_{sx:+.3f}", (-0.14 + sx, -0.125, -0.110), (-0.14 + sx, -0.125, -0.094),
                          0.011, "brass", seg=8, bevel=0.002))
    body.append(k.cyl("SuctionElbow", (-0.14, -0.125, -0.100), (-0.14, -0.125, -0.060), 0.014, "satin_inox", seg=12))
    body.append(k.box("SuctionHanger", (0.10, -0.100, -0.080), (0.020, 0.056, 0.064), "satin_inox", bevel=0.003, seg=1))
    body.append(H.pipe("SuctionTube", [(-0.14, -0.125, -0.062), (-0.03, -0.160, -0.030), (0.06, -0.155, -0.105),
                                       (0.10, -0.130, -0.085), (0.10, -0.125, -0.060)], 0.006, "monitor_ivory", res=3))
    # electrical socket station detail (rightmost ivory box)
    body.append(k.box("ElecSwitch", (0.50, -0.117, 0), (0.036, 0.010, 0.052), "plastic_ivory", bevel=0.003, seg=1))
    body.append(k.box("ElecSwitchRocker", (0.50, -0.123, 0.002), (0.022, 0.008, 0.034), "plastic_ivory", bevel=0.002,
                      seg=1, rot=(0.10, 0, 0)))
    # top conduit drop with compression fitting and saddle clamps
    body.append(k.cyl("HeadwallConduit", (0.62, -0.045, 0.125), (0.62, -0.045, 0.360), 0.014, "galv_conduit", seg=14))
    body.append(k.cyl("HeadwallConduitGland", (0.62, -0.045, 0.122), (0.62, -0.045, 0.158), 0.020, "satin_inox", seg=14))
    body.append(k.cyl("HeadwallConduitCoupler", (0.62, -0.045, 0.270), (0.62, -0.045, 0.302), 0.019, "steel_dark", seg=6))
    body.append(k.box("HeadwallConduitSaddle", (0.62, -0.020, 0.320), (0.052, 0.040, 0.018), "satin_inox", bevel=0.003, seg=1))
    return {"ManifoldBody": body, "ManifoldGlass": glass}


# --------------------------------------------------------------------------------------
# 8. CTCC_LOC02_InfoCabinet — Glass-Fronted Hospital Department Directory Cabinet (LOC02 East Wall!)
#    Back flush at X=0, faces -X into LOC02 waiting hall when placed at (8.985, 1.72, -6.15)!
# --------------------------------------------------------------------------------------

def build_loc02_info_cabinet():
    k = AD.Kit("hero")
    body = []
    glass = []
    w, h = 1.24, 1.18
    # wall gasket + varnished ironwood display case
    body.append(k.box("CabWallGasket", (-0.002, 0.0, 0.0), (0.004, w + 0.02, h + 0.02), "rubber", bevel=0.0015, seg=1))
    body.append(k.box("CabCaseBack", (-0.018, 0.0, 0.0), (0.036, w - 0.02, h - 0.02), "wood", bevel=0.004, seg=2))
    # layered outer case frame + raised glazed-door bead frame (facing -X)
    AD.rect_ring(k, body, "CabFrame", -0.040, 0.0, 0.0, w + 0.04, h + 0.04, 0.060, 0.070,
                 "wood_light", bevel=0.006, seg=2, side="X")
    AD.rect_ring(k, body, "CabDoorSight", -0.074, 0.0, 0.0, w - 0.060, h - 0.060, 0.026, 0.014,
                 "wood_light", bevel=0.003, seg=1, side="X")
    AD.rect_ring(k, body, "CabGlassGasket", -0.069, 0.0, 0.0, w - 0.104, h - 0.104, 0.010, 0.006,
                 "rubber", bevel=0.001, seg=1, side="X")
    # Crisp printed hospital directory sheet inside cabinet facing -X (axis='X', facing=-1 -> flip_u=True!)
    body.append(H.print_quad("DirectorySheet", (-0.042, 0.0, 0.0), (w - 0.12, h - 0.12),
                             axis="X", kind="print:loc02_directory", uv_rect=(0.0, 0.0, 1.0, 1.0), facing=-1, flip_u=True))
    # Protective glass door pane
    glass.append(H.box("CabGlassPane", (-0.066, 0.0, 0.0), (0.008, w - 0.11, h - 0.11), "Glass", bevel=0.0))
    # stepped crown cornice with dentil course and top bead
    body.append(k.box("CabCrownBase", (-0.040, 0.0, h * 0.5 + 0.002), (0.086, w + 0.065, 0.022), "wood_light", bevel=0.005, seg=1))
    body.append(k.box("CabCrownCap", (-0.044, 0.0, h * 0.5 + 0.020), (0.100, w + 0.095, 0.020), "wood_light", bevel=0.006, seg=2))
    n_dent = 21
    span = w - 0.04
    for di in range(n_dent):
        dy = -span * 0.5 + span * di / (n_dent - 1)
        body.append(k.box(f"CabDentil_{di:02d}", (-0.081, dy, h * 0.5 - 0.004), (0.016, 0.030, 0.020),
                          "wood_light", bevel=0.002, seg=1))
    # bottom plinth rail with stepped sill and bracket blocks
    body.append(k.box("CabSill", (-0.042, 0.0, -h * 0.5 - 0.006), (0.092, w + 0.070, 0.026), "wood_light", bevel=0.005, seg=2))
    body.append(k.box("CabSillStep", (-0.046, 0.0, -h * 0.5 - 0.022), (0.076, w + 0.040, 0.014), "wood_light", bevel=0.004, seg=1))
    for sy in (-1, 1):
        body.append(k.box(f"CabSillBlock_{sy:+d}", (-0.044, sy * (w * 0.5 - 0.105), -h * 0.5 - 0.036),
                          (0.070, 0.070, 0.022), "wood_light", bevel=0.004, seg=1))
    # brass corner plates with slotted screws
    for sy in (-1, 1):
        for sz in (-1, 1):
            cy, cz = sy * (w * 0.5 - 0.010), sz * (h * 0.5 - 0.010)
            body.append(k.box(f"CabCorner_{sy:+d}{sz:+d}", (-0.078, cy, cz), (0.012, 0.048, 0.048),
                              "brass", bevel=0.003, seg=1))
            AD.screw(k, body, f"CabCornerScr_{sy:+d}{sz:+d}", (-0.084, cy, cz), (-1, 0, 0),
                     mat="satin_inox", r=0.0055, h=0.0018, slot_mat="plastic_black", seg=8)
    # brass title plate on lower rail
    AD.label_plate(k, body, "CabTitlePlate", (-0.0762, 0.0, -h * 0.5 + 0.030), (0.30, 0.024),
                   mat="brass", normal=(-1, 0, 0), thickness=0.002, rivets=True, rivet_mat="satin_inox")
    # brass barrel hinges on +Y door stile
    for hz in (-0.34, 0.34):
        AD.hinge(k, body, f"CabHinge_{hz:+.2f}", (-0.082, w * 0.5 - 0.042, hz), axis="Z", length=0.085,
                 leaf_dir=(0, 1, 0), knuckle_r=0.008, leaf_w=0.026, leaf_t=0.004, mat="brass",
                 pin_mat="satin_inox", knuckles=3, face_dir=(-1, 0, 0))
    # brass cam lock with escutcheon, barrel and keyhole on -Y stile
    ly = -w * 0.5 + 0.030
    body.append(k.box("CabLockPlate", (-0.078, ly, 0.0), (0.010, 0.044, 0.088), "brass", bevel=0.004, seg=1))
    AD.screw(k, body, "CabLockScrT", (-0.0835, ly, 0.030), (-1, 0, 0), mat="satin_inox", r=0.004, h=0.0014,
             slot_mat="plastic_black", seg=8)
    AD.screw(k, body, "CabLockScrB", (-0.0835, ly, -0.030), (-1, 0, 0), mat="satin_inox", r=0.004, h=0.0014,
             slot_mat="plastic_black", seg=8)
    body.append(k.cyl("CabLockBarrel", (-0.080, ly, 0.0), (-0.092, ly, 0.0), 0.013, "brass", seg=16))
    body.append(k.cyl("CabLockFace", (-0.092, ly, 0.0), (-0.0945, ly, 0.0), 0.010, "satin_inox", seg=14))
    body.append(k.box("CabKeySlot", (-0.0955, ly, -0.001), (0.0015, 0.004, 0.015), "plastic_black", bevel=0.0, seg=1))
    body.append(k.box("CabCamBar", (-0.086, ly + 0.022, 0.020), (0.006, 0.032, 0.008), "brass", bevel=0.002, seg=1))
    # inner backing felt/backing board shadow strip behind print
    body.append(k.box("CabBackingStripe", (-0.039, 0.0, 0.0), (0.004, w - 0.14, h - 0.14), "paper", bevel=0.0, seg=1))
    return {"CabBody": body, "CabGlass": glass}


# --------------------------------------------------------------------------------------
# 9. CTCC_LOC08_AdminDesk — Sculpted 1987 Varnished Ironwood Institutional Desk (LOC08 / LOC05)
#    Exact footprint matching LOC08 admin desk collider: 0.90m (X) x 1.75m (Y) x 0.88m (Z), base Z=0!
# --------------------------------------------------------------------------------------

def build_loc08_admin_desk():
    objs = []
    dx, dy, h = 0.90, 1.74, 0.88
    # Molded wooden desktop with chamfered edge & recessed green baize writing blotter inset!
    objs.append(H.box("DeskTop", (0.0, 0.0, h - 0.024), (dx, dy, 0.048), "wood_light", bevel=0.008, grain="Y"))
    objs.append(H.box("DeskBlotter", (-0.02, -0.08, h + 0.002), (0.58, 0.92, 0.006), "green_baize", bevel=0.002))
    # Twin side drawer pedestals (leaving generous central kneehole!) + modest rear panel
    for sy in (-0.62, 0.62):
        objs.append(H.box(f"Pedestal_{sy:+.2f}", (0.0, sy, 0.44), (0.80, 0.44, 0.78), "wood", bevel=0.006, grain="Z"))
        objs.append(H.box(f"PedPlinth_{sy:+.2f}", (0.0, sy, 0.035), (0.82, 0.46, 0.07), "wood", bevel=0.004))
        # 3 front recessed drawer faces w/ curved brass pulls facing -X
        for di, dz in enumerate((0.20, 0.44, 0.68)):
            objs.append(H.box(f"Drawer_{sy:+.2f}_{di}", (-0.405, sy, dz), (0.022, 0.38, 0.20), "wood_light", bevel=0.004, grain="Y"))
            objs.append(H.pipe(f"Pull_{sy:+.2f}_{di}", [
                (-0.415, sy - 0.055, dz), (-0.442, sy - 0.048, dz),
                (-0.442, sy + 0.048, dz), (-0.415, sy + 0.055, dz)
            ], 0.007, "brass", res=3))
    # Modesty panel along back (+X) & central pencil drawer
    objs.append(H.box("ModestyPanel", (0.36, 0.0, 0.48), (0.04, 0.84, 0.68), "wood", bevel=0.005, grain="Y"))
    objs.append(H.box("CenterDrawer", (-0.38, 0.0, 0.78), (0.03, 0.76, 0.11), "wood_light", bevel=0.004, grain="Y"))
    objs.append(H.cyl("CenterKeyhole", (-0.398, 0.0, 0.78), (-0.406, 0.0, 0.78), 0.011, "brass", seg=12))
    return objs


def main():
    t0 = time.time()

    H.export_hero_asset(
        "CTCC_LOC04_CeilingArch", build_loc04_ceiling_arch,
        atlas_specs={"LOC04_CeilingArch": {"res": 2048, "bake_r": True, "parts": ["ArchBody"]}},
        make_lods=False, separate_parts=False, render=False, ao_samples=14,
        passthrough_kinds=("DeadTube", "LiveTube"),
    )
    H.export_hero_asset(
        "CTCC_LOC04_ServiceDoor", build_loc04_service_door,
        atlas_specs={"LOC04_ServiceDoor": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, separate_parts=False, render=False, ao_samples=14,
    )
    H.export_hero_asset(
        "CTCC_LOC04_ExamLamp", build_loc04_exam_lamp,
        atlas_specs={"LOC04_ExamLamp": {"res": 2048, "bake_r": True, "parts": ["LampBody"]}},
        make_lods=True, separate_parts=False, render=False, ao_samples=10,
        passthrough_kinds=("WarmGlow",),
    )
    H.export_hero_asset(
        "CTCC_LOC04_XRayViewer", build_loc04_xray_viewer,
        atlas_specs={"LOC04_XRayViewer": {"res": 2048, "bake_r": True, "parts": ["ViewerBody"]}},
        make_lods=False, separate_parts=False, render=False, ao_samples=10,
        passthrough_kinds=("XRayFilmMat",),
    )
    H.export_hero_asset(
        "CTCC_PROP_PatientMonitorCart", build_patient_monitor_cart_hero,
        atlas_specs={"LOC04_MonitorCart": {"res": 2048, "bake_r": True, "parts": ["MonitorBody"]}},
        make_lods=True, separate_parts=False, render=False, ao_samples=14,
        passthrough_kinds=("MonitorScreen",),
    )
    H.export_hero_asset(
        "CTCC_ENV_StairwellBarrier", build_stairwell_barrier_hero,
        atlas_specs={"LOC04_Barrier": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, separate_parts=False, render=False, ao_samples=10,
    )
    H.export_hero_asset(
        "CTCC_PROP_EmergencyStretcher", build_emergency_stretcher_hero,
        atlas_specs={"LOC04_Stretcher": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, separate_parts=False, render=False, ao_samples=14,
    )
    H.export_hero_asset(
        "CTCC_PROP_OxygenCylinderCart", build_oxygen_cylinder_cart_hero,
        atlas_specs={"LOC04_O2Cart": {"res": 2048, "bake_r": True, "parts": ["O2Body"]}},
        make_lods=True, separate_parts=False, render=False, ao_samples=10,
        passthrough_kinds=("SalineFluid",),
    )
    H.export_hero_asset(
        "CTCC_PROP_InstrumentTrolley", build_instrument_trolley_hero,
        atlas_specs={"LOC04_Trolley": {"res": 2048, "bake_r": True, "parts": ["TrolleyBody"]}},
        make_lods=True, separate_parts=False, render=False, ao_samples=10,
        passthrough_kinds=("Glass", "SalineFluid"),
    )
    H.export_hero_asset(
        "CTCC_PROP_WallGasManifold", build_wall_gas_manifold_hero,
        atlas_specs={"LOC04_GasManifold": {"res": 2048, "bake_r": True, "parts": ["ManifoldBody"]}},
        make_lods=False, separate_parts=False, render=False, ao_samples=10,
        passthrough_kinds=("Glass", "SalineFluid"),
    )
    H.export_hero_asset(
        "CTCC_LOC02_InfoCabinet", build_loc02_info_cabinet,
        atlas_specs={"LOC02_InfoCabinet": {"res": 2048, "bake_r": True, "parts": ["CabBody"], "print_boost": 3.2}},
        make_lods=False, separate_parts=False, render=False, ao_samples=12,
        passthrough_kinds=("Glass",),
    )
    H.export_hero_asset(
        "CTCC_LOC08_AdminDesk", build_loc08_admin_desk,
        atlas_specs={"LOC08_AdminDesk": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, separate_parts=False, render=False, ao_samples=12,
    )

    # Re-bake LOC02 WaitingBench with upgraded fine micro-perforated brushed stainless shader (86.0 pitch!)
    H.SRC_DIR = ROOT / "ArtSource" / "Blender" / "LOC02"
    H.PRINT_DIR = ROOT / "ArtSource" / "LOC02" / "prints"
    import build_hall_arch as B2  # noqa: E402
    H.export_hero_asset(
        "CTCC_LOC02_WaitingBench", B2.build_waiting_bench,
        atlas_specs={"LOC02_WaitingBench": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, separate_parts=False, render=False, ao_samples=14,
    )

    print(f"\n[INTERIOR REALISM KIT COMPLETE] Total elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
