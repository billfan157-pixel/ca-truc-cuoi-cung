"""Project An Sinh — Hospital Building Architectural Integrity & Construction Upgrade Kit (DEC-WORLD-12).

Exports 3 production FBX assets (10 architectural components) to Prototype/Assets/CTCC/Art/Meshes/
and 5 paired B (2005) <-> R (2012) 2048x2048 Cycles PBR maps (CAMPUS2_RealArchKit_*):

  A. Seamless Glazed Hospital Entrance Portal Bays (exact material/grid match to MainFacadeBay & ClinicFacadeBay):
     1. CTCC_ENV_MainEntrancePortal_1987   (4.0 x 4.0m K-A ochre double aluminum-glass entrance/bridge portal bay)
     2. CTCC_ENV_ClinicEntrancePortal_2002 (4.0 x 4.0m K-B/K-C/K-E cream double aluminum-glass entrance/bridge portal bay)

  B. Cycles PBR Hero Hospital Construction Kit (2048^2 paired B/R atlas CAMPUS2_RealArchKit, 8 sub-assets):
     3. CTCC_REAL_HospitalArchKit:
        - WheelchairRampAndSteps    (4.2m terrazzo 3-step stair + 1:12 QCVN 10 wheelchair ramp + inox handrails)
        - HospitalInteriorDoorSet   (1.38x2.66m Vietnamese hospital interior door frame, transom, open leaf & threshold)
        - RoofPenthouseMachineRoom  (3.2x3.2x2.95m rooftop elevator machine room / stair headhouse + louvers + lightning rod)
        - FullHeightDownspoutRun    (4.0m galvanized downspout stack + flared roof collector hopper + wall brackets)
        - StairWallHandrailBay      (3.2m ironwood stairwell wall handrail on dark-steel standoff brackets)
        - DrainTrenchGrateBay       (2.0x0.32m cast-iron slotted stormwater trench grate in concrete channel)
        - ExteriorCorbelBracket     (0.38x0.95x1.85m reinforced-concrete cantilever corbel bracket)
        - RoofParapetScupper        (0.68x0.56m parapet stormwater scupper + galvanized collector hood)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_hospital_arch_upgrade_kit.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
for _p in (HERE, HERE.parent):
    if str(_p) not in sys.path:
        sys.path.insert(0, str(_p))

import aaa_detail_lib as AD  # noqa: E402
import campus_v2_lib as V2  # noqa: E402
import common as C  # noqa: E402
import hero_lib as H  # noqa: E402


# ======================================================================================
# A. SEAMLESS GLAZED HOSPITAL ENTRANCE / LINK PORTAL BAYS (4.0 x 4.0m, REAL GLASS)
# ======================================================================================

def _build_entrance_portal_bay(wall_mat: str, frame_mat: str, is_1987: bool):
    """4.0m wide x 4.0m tall hospital glazed double-door entrance bay (front -Y, base Z=0).
    Replaces window bays cleanly at main porticos (K-B/K-E) and covered bridge ends (K-A/K-B/K-C)."""
    objs = []
    # Side masonry piers (X in [-2.00..-1.28] and [+1.28..+2.00]) + upper spandrel header (Z in [2.88..4.00])
    for sx in (-1.64, 1.64):
        objs.append(C.make_box(f"PortalPier_{sx:+.2f}", (sx, 0.14, 1.44), (0.72, 0.28, 2.88), wall_mat, bevel=0.008, segments=1, uv_scale=2.2))
        objs.append(C.make_box(f"PortalIntDado_{sx:+.2f}", (sx, 0.27, 0.56), (0.68, 0.04, 1.12), "DadoR", bevel=0.0, uv_scale=2.0))
    objs.append(C.make_box("PortalHeader", (0.0, 0.14, 3.44), (4.00, 0.28, 1.12), wall_mat, bevel=0.008, segments=1, uv_scale=2.2))

    # Structural pilasters & floor slab cornice matching adjacent modular facade bays 100%
    objs.append(C.make_box("PortalSlabBand", (0.0, 0.04 if is_1987 else -0.14, 3.84),
                           (4.04, 0.44 if is_1987 else 0.56, 0.32 if is_1987 else 0.30), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    for px in (-1.94, 1.94):
        objs.append(C.make_box(f"PortalPilaster_{px:+.2f}", (px, 0.02, 2.00),
                               (0.24 if is_1987 else 0.22, 0.34 if is_1987 else 0.32, 4.00),
                               "BaseTrim" if is_1987 else wall_mat, bevel=0.008, segments=1, uv_scale=2.0))
    if not is_1987:
        for sx in (-1.64, 1.64):
            objs.append(C.make_box(f"PortalAccent_{sx:+.2f}", (sx, -0.02, 0.96), (0.72, 0.08, 0.14), "DadoR", bevel=0.0))

    # Rain hood (ô văng) over portal
    objs.append(C.make_box("PortalRainHood", (0.0, -0.28, 2.94), (2.96, 0.68, 0.10), "BaseTrim",
                           bevel=0.008, segments=1, rot=(math.radians(4 if is_1987 else 0), 0, 0), uv_scale=1.6))

    # Outer heavy aluminum/painted-steel portal frame (opening X in [-1.28..+1.28], Z in [0.0..2.88])
    for sx in (-1.24, 1.24):
        objs.append(C.make_box(f"FrameJamb_{sx:+.2f}", (sx, 0.10, 1.44), (0.08, 0.18, 2.88), frame_mat, bevel=0.004))
    objs.append(C.make_box("FrameHead", (0.0, 0.10, 2.84), (2.56, 0.18, 0.08), frame_mat, bevel=0.004))
    objs.append(C.make_box("FrameTransom", (0.0, 0.10, 2.28), (2.48, 0.16, 0.07), frame_mat, bevel=0.004))
    # Stone / stainless stretcher-friendly low bevel threshold
    objs.append(C.make_box("PortalThreshold", (0.0, 0.10, 0.018), (2.54, 0.34, 0.036), "Steel", bevel=0.004))

    # Upper glazed transom band (Z in [2.32..2.80]) with 3 vertical mullions
    objs.append(C.make_box("TransomGlass", (0.0, 0.12, 2.56), (2.40, 0.014, 0.46), "FrostedGlass", bevel=0.0))
    for mx in (-0.60, 0.0, 0.60):
        objs.append(C.make_box(f"TransomMul_{mx:+.2f}", (mx, 0.10, 2.56), (0.042, 0.09, 0.48), frame_mat, bevel=0.0))

    # Twin hospital double-leaf aluminum-glass swing doors (each 1.16m wide x 2.24m tall, subtle 1.5cm center meeting seam)
    for side, cx in (("L", -0.59), ("R", 0.59)):
        # Door stiles, top rail, mid lock rail, bottom kickplate rail
        objs.append(C.make_box(f"LeafTop_{side}", (cx, 0.10, 2.18), (1.14, 0.06, 0.11), frame_mat, bevel=0.003))
        objs.append(C.make_box(f"LeafMid_{side}", (cx, 0.10, 1.02), (1.14, 0.06, 0.10), frame_mat, bevel=0.003))
        objs.append(C.make_box(f"LeafBot_{side}", (cx, 0.10, 0.42), (1.14, 0.06, 0.78), frame_mat, bevel=0.003))
        # Brushed stainless stretcher kickplate on both faces
        for fy in (-0.033, 0.033):
            objs.append(C.make_box(f"LeafKick_{side}_{fy:+.2f}", (cx, 0.10 + fy, 0.24), (1.04, 0.008, 0.38), "Steel", bevel=0.002))
        for ex in (-0.52, 0.52):
            objs.append(C.make_box(f"LeafStile_{side}_{ex:+.2f}", (cx + ex, 0.10, 1.14), (0.10, 0.06, 2.20), frame_mat, bevel=0.003))
        # Upper transparent glass pane (lets interior lobby/ward light glow through!)
        objs.append(C.make_box(f"LeafGlass_{side}", (cx, 0.10, 1.60), (0.94, 0.014, 1.08), "Glass", bevel=0.0))
        # Vertical stainless push/pull handles on both faces near center meeting stile
        hx = cx + (0.40 if side == "L" else -0.40)
        for fy in (-1.0, 1.0):
            objs.append(C.make_cylinder(f"PushBar_{side}_{fy:+.0f}", (hx, 0.10 + fy * 0.085, 0.88), (hx, 0.10 + fy * 0.085, 1.24), 0.013, "Steel", segments=8))
            for hz in (0.90, 1.22):
                objs.append(C.make_cylinder(f"PushPost_{side}_{fy:+.0f}_{hz:.2f}", (hx, 0.10 + fy * 0.03, hz), (hx, 0.10 + fy * 0.085, hz), 0.010, "Steel", segments=6))
    return objs


def build_main_entrance_portal_1987():
    return _build_entrance_portal_bay("ExteriorFacade", "Frame", is_1987=True)


def build_clinic_entrance_portal_2002():
    return _build_entrance_portal_bay("CampusStuccoR", "MetalOld", is_1987=False)


# ======================================================================================
# B. CYCLES PBR HOSPITAL ARCHITECTURAL CONSTRUCTION KIT (8 SUB-ASSETS, 2048^2 B<->R)
# ======================================================================================

def build_hospital_arch_upgrade_kit():
    # 1. WheelchairRampAndSteps (front -Y, top landing at Y=0, Z=0.31m, base Z=0.0)
    #    Left side (X in [-2.10..+0.40]): 3 broad terrazzo steps rising 0.30m over 1.20m run
    #    Right side (X in [+0.45..+2.10]): 1:10/1:12 concrete wheelchair ramp + twin-height inox handrail!
    wr = []
    # Top landing deck spanning full 4.2m width (Y in [-0.70..0.0], Z in [0..0.30])
    wr.append(H.box("LandingDeck", (0.0, -0.35, 0.15), (4.20, 0.72, 0.30), "ext_terrazzo_fine", bevel=0.008))
    # 3 broad hospital steps on left (X in [-2.10..+0.42])
    for i in range(3):
        step_h = 0.10 * (3 - i)
        step_y = -0.88 - i * 0.34
        wr.append(H.box(f"Step_{i}", (-0.84, step_y, step_h * 0.5), (2.52, 0.36, step_h), "ext_terrazzo_fine", bevel=0.006))
        wr.append(H.box(f"StepNose_{i}", (-0.84, step_y - 0.16, step_h - 0.006), (2.46, 0.045, 0.014), "hazard_stripes", bevel=0.002))
    # Wheelchair ramp slope on right (X in [+0.45..+2.10], Y from -0.70 down to -2.35)
    ramp_len = math.hypot(1.68, 0.30)
    ramp_ang = math.atan2(0.30, 1.68)
    wr.append(H.box("RampSlab", (1.28, -1.52, 0.13), (1.62, ramp_len, 0.12), "ext_concrete_washed", bevel=0.006, rot=(-ramp_ang, 0, 0)))
    wr.append(H.box("RampBaseFill", (1.28, -1.12, 0.08), (1.60, 0.86, 0.16), "ext_concrete_washed", bevel=0.004))
    # Protective concrete side curbs & yellow safety edges
    for cx in (-2.08, 0.44, 2.08):
        cy = -1.18 if cx < 0.0 else -1.52
        clen = 1.65 if cx < 0.0 else 1.72
        wr.append(H.box(f"SideCurb_{cx:+.2f}", (cx, cy, 0.14), (0.12, clen, 0.28), "ext_concrete_washed", bevel=0.006))
    # Brushed stainless twin-height handrails flanking the wheelchair ramp & center divider (QCVN 10:2014)
    for rx in (0.44, 2.04):
        for rz_off in (0.72, 0.94):
            wr.append(H.cyl(f"RampRail_{rx:+.2f}_{rz_off:.2f}", (rx, -0.45, 0.30 + rz_off), (rx, -2.28, 0.02 + rz_off), 0.020, "inox_brushed", seg=10))
        for k in range(3):
            t = k / 2.0
            py = -0.50 - t * 1.74
            zb = 0.28 * (1.0 - t)
            wr.append(H.cyl(f"RampPost_{rx:+.2f}_{k}", (rx, py, zb), (rx, py, zb + 0.96), 0.020, "inox_brushed", seg=10))

    # 2. HospitalInteriorDoorSet (origin at floor center of doorway opening, X width=1.28m clear, wall axis Y=0, door swings into +Y)
    #    Features painted ironwood/steel casing, overhead frosted ventilation transom (ô gió 2.22..2.66m),
    #    parked-open panelled wooden hospital door leaf (88 deg open into room +Y so walkthrough is 100% clear!),
    #    stainless kickplate, lever handle & floor threshold strip!
    dr = []
    clear_w = 1.28
    clear_h = 2.22
    # Heavy casing jambs & header wrapping 0.16m partition cleanly (depth 0.22m spans Y in [-0.11..+0.11])
    for sx in (-1.0, 1.0):
        jx = sx * (clear_w * 0.5 + 0.045)
        dr.append(H.box(f"DoorJamb_{sx:+.0f}", (jx, 0.0, 1.33), (0.09, 0.22, 2.66), "ext_ironwood_wet", bevel=0.005))
        # Moulded architrave trim flanges on both wall faces
        for fy in (-0.115, 0.115):
            dr.append(H.box(f"ArchV_{sx:+.0f}_{fy:+.2f}", (jx + sx * 0.02, fy, 1.34), (0.11, 0.02, 2.68), "ext_ironwood_wet", bevel=0.003))
    dr.append(H.box("DoorTransomBar", (0.0, 0.0, clear_h + 0.035), (clear_w + 0.12, 0.22, 0.07), "ext_ironwood_wet", bevel=0.004))
    dr.append(H.box("DoorTopHeader", (0.0, 0.0, 2.63), (clear_w + 0.20, 0.22, 0.07), "ext_ironwood_wet", bevel=0.004))
    for fy in (-0.115, 0.115):
        dr.append(H.box(f"ArchTop_{fy:+.2f}", (0.0, fy, 2.64), (clear_w + 0.26, 0.02, 0.09), "ext_ironwood_wet", bevel=0.003))
    # Overhead ventilation transom louvers (classic Vietnamese hospital ô gió trên cửa!)
    dr.append(H.box("TransomBack", (0.0, 0.0, 2.44), (clear_w - 0.02, 0.018, 0.34), "enamel_white_clinic", bevel=0.0))
    for mx in (-0.36, 0.36):
        dr.append(H.box(f"TransomMul_{mx:+.2f}", (mx, 0.0, 2.44), (0.04, 0.09, 0.34), "ext_ironwood_wet", bevel=0.002))
    for k in range(3):
        dr.append(H.box(f"TransomBlade_{k}", (0.0, 0.0, 2.34 + k * 0.10), (clear_w - 0.04, 0.075, 0.016), "ext_ironwood_wet", bevel=0.001, rot=(math.radians(28), 0, 0)))
    # Brushed stainless floor threshold strip (flush 1.4cm high)
    dr.append(H.box("DoorThreshold", (0.0, 0.0, 0.007), (clear_w + 0.04, 0.20, 0.014), "inox_brushed", bevel=0.002))
    # Parked-open panelled hospital door leaf on right jamb (+X), swung 86 deg into room (+Y) so passage stays 100% clear!
    leaf_w = 0.88
    lx = clear_w * 0.5 - 0.03
    dr.append(H.box("OpenLeafBody", (lx, 0.09 + leaf_w * 0.5, 1.09), (0.046, leaf_w, 2.16), "ext_ironwood_wet", bevel=0.004))
    # Recessed door panel & narrow frosted-white clinical observation window slit + inox kickplate + lever handle
    for fx in (-0.025, 0.025):
        dr.append(H.box(f"LeafKick_{fx:+.2f}", (lx + fx, 0.09 + leaf_w * 0.5, 0.18), (0.008, leaf_w - 0.06, 0.30), "inox_brushed", bevel=0.002))
        dr.append(H.box(f"LeafGlassSlit_{fx:+.2f}", (lx + fx, 0.09 + leaf_w * 0.68, 1.54), (0.010, 0.22, 0.68), "enamel_white_clinic", bevel=0.003))
        dr.append(H.box(f"LeafPlate_{fx:+.2f}", (lx + fx, 0.09 + leaf_w - 0.10, 0.98), (0.012, 0.05, 0.18), "inox_brushed", bevel=0.002))
        dr.append(H.cyl(f"LeafLever_{fx:+.2f}", (lx + fx * 2.4, 0.09 + leaf_w - 0.10, 1.02), (lx + fx * 2.4, 0.09 + leaf_w - 0.22, 1.02), 0.011, "inox_brushed", seg=8))
    # Brass door hinge barrels + mortise leaves w/ slotted screws + rubber door-stop gasket & threshold screws (DEC-WORLD-20 >=3.6k tris!)
    k_ad_dr = AD.Kit("hero")
    for hz in (0.36, 1.10, 1.88):
        AD.hinge(k_ad_dr, dr, f"IntDoorHinge_{hz:.2f}", (lx + 0.016, 0.088, hz), axis="Z", length=0.092,
                 leaf_dir=(0, 1, 0), knuckle_r=0.011, leaf_w=0.032, leaf_t=0.004, mat="brass", pin_mat="steel_dark", knuckles=3, face_dir=(-1, 0, 0))
    for sy in (-0.08, 0.08):
        for tx in (-0.52, -0.18, 0.18, 0.52):
            AD.screw(k_ad_dr, dr, f"IntThreshScr_{tx:+.2f}_{sy:+.2f}", (tx, sy, 0.014), (0, 0, 1), mat="steel_dark", r=0.004, h=0.0018, seg=8)
    dr.append(H.box("DoorStopGasketL", (-clear_w * 0.5 + 0.003, -0.012, clear_h * 0.5), (0.008, 0.014, clear_h - 0.02), "rubber", bevel=0.001))
    dr.append(H.box("DoorCloserBox", (lx - 0.030, 0.24, 2.08), (0.044, 0.19, 0.052), "satin_inox", bevel=0.004))
    dr.append(H.pipe("DoorCloserArm", [(lx - 0.032, 0.22, 2.11), (lx - 0.14, 0.14, 2.18), (lx - 0.02, 0.04, 2.21)], 0.007, "steel_dark", res=3))
    for rx in (0.14, 0.52, 0.90):
        for rz in (0.06, 0.30):
            AD.rivet(k_ad_dr, dr, f"IntKickRiv_{rx:.2f}_{rz:.2f}", (lx - 0.030, rx, rz), (-1, 0, 0), mat="steel_dark", r=0.0035, h=0.002, seg=8)

    # 3. RoofPenthouseMachineRoom (3.2x3.2x2.95m concrete rooftop elevator machine room / stair headhouse, base Z=0)
    ph = []
    ph.append(H.box("PentWalls", (0.0, 0.0, 1.40), (3.00, 3.00, 2.80), "ext_ochre_stucco", bevel=0.014))
    ph.append(H.box("PentBaseCurb", (0.0, 0.0, 0.16), (3.12, 3.12, 0.32), "ext_concrete_washed", bevel=0.010))
    # Overhanging reinforced concrete roof slab + waterproof parapet rim
    ph.append(H.box("PentRoofSlab", (0.0, 0.0, 2.88), (3.44, 3.44, 0.22), "ext_concrete_washed", bevel=0.012))
    ph.append(H.box("PentRoofRim", (0.0, 0.0, 3.04), (3.36, 3.36, 0.14), "ext_concrete_washed", bevel=0.008))
    # Corner RC pilasters
    for sx in (-1.44, 1.44):
        for sy in (-1.44, 1.44):
            ph.append(H.box(f"PentCol_{sx:+.1f}_{sy:+.1f}", (sx, sy, 1.40), (0.24, 0.24, 2.80), "ext_concrete_washed", bevel=0.008))
    # Riveted steel maintenance access door on front (-Y) + high-voltage red warning sign + rain hood
    ph.append(H.box("PentDoorFrame", (0.0, -1.52, 1.12), (1.16, 0.12, 2.18), "ext_iron_wrought", bevel=0.006))
    ph.append(H.box("PentDoorLeaf", (0.0, -1.55, 1.10), (1.02, 0.06, 2.08), "b1_corroded_steel", bevel=0.005))
    ph.append(H.box("PentDoorHandle", (0.36, -1.61, 1.02), (0.04, 0.08, 0.20), "inox_brushed", bevel=0.003))
    ph.append(H.box("PentDoorHood", (0.0, -1.68, 2.28), (1.42, 0.42, 0.09), "ext_concrete_washed", bevel=0.006))
    ph.append(H.box("PentWarnPlate", (0.0, -1.59, 1.56), (0.34, 0.015, 0.24), "enamel_red", bevel=0.002))
    # Galvanized machine-room exhaust louver grilles on East/West walls
    for sx in (-1.52, 1.52):
        ph.append(H.box(f"PentLouverFrame_{sx:+.1f}", (sx, 0.0, 2.02), (0.09, 1.40, 0.68), "ext_iron_wrought", bevel=0.005))
        for k in range(5):
            ph.append(H.box(f"PentLouver_{sx:+.1f}_{k}", (sx, 0.0, 1.76 + k * 0.12), (0.11, 1.28, 0.025), "ext_galv_zinc", bevel=0.002, rot=(0, math.radians(28 * (1 if sx > 0 else -1)), 0)))
    # Hoist eye I-beam stub, bolted roof parapet rail caps, conduit drop & stainless rooftop lightning rod mast (DEC-WORLD-20 >=3.8k tris!)
    ph.append(H.box("HoistBeam", (0.0, -1.78, 2.66), (0.14, 0.72, 0.16), "ext_iron_wrought", bevel=0.004, seg=2))
    ph.append(H.cyl("HoistEye", (0.0, -2.04, 2.54), (0.0, -2.04, 2.58), 0.042, "satin_inox", seg=14))
    for hz in (0.42, 1.12, 1.82):
        AD.hinge(k_ad_dr, ph, f"PentHinge_{hz:.2f}", (-0.52, -1.585, hz), axis="Z", length=0.095, leaf_dir=(1, 0, 0),
                 knuckle_r=0.010, leaf_w=0.036, leaf_t=0.005, mat="ext_iron_wrought", pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    for cx in (-1.68, 1.68):
        ph.append(H.box(f"PentCapX_{cx:+.2f}", (cx, 0.0, 3.12), (0.14, 3.48, 0.045), "ext_galv_zinc", bevel=0.004))
    for cy in (-1.68, 1.68):
        ph.append(H.box(f"PentCapY_{cy:+.2f}", (0.0, cy, 3.12), (3.48, 0.14, 0.045), "ext_galv_zinc", bevel=0.004))
    AD.conduit_run(k_ad_dr, ph, "PentLightningCond", [(0.0, 0.0, 3.30), (1.52, 0.0, 3.15), (1.55, 0.0, 0.15)], 0.014, mat="copper_pipe", clip_mat="ext_iron_wrought", clip_every=0.75, clip_normal=(0, 0, 1))
    ph.append(H.cyl("LightningBase", (0.0, 0.0, 3.08), (0.0, 0.0, 3.30), 0.08, "ext_concrete_washed", seg=14))
    ph.append(H.cyl("LightningMast", (0.0, 0.0, 3.28), (0.0, 0.0, 5.85), 0.022, "inox_brushed", seg=12, r2=0.008))
    for k in range(3):
        a = k * math.tau / 3.0
        ph.append(H.cyl(f"LightningGuy_{k}", (0.0, 0.0, 4.45), (math.cos(a) * 1.15, math.sin(a) * 1.15, 3.10), 0.006, "satin_inox", seg=6))

    # 4. FullHeightDownspoutRun (modular 4.0m galvanized downspout pipe + flared collector hopper + bolted hoops, back at Y=0, front -Y)
    k_ad = AD.Kit("hero")
    ds = []
    ds.append(H.cyl("PipeShaft", (0.0, -0.095, 0.18), (0.0, -0.095, 3.64), 0.058, "ext_galv_zinc", seg=24))
    # Swaged slip-joint coupling collars every 1.2m along galvanized stack
    for jz in (1.10, 2.30, 3.45):
        ds.append(H.cyl(f"SlipJoint_{jz:.2f}", (0.0, -0.095, jz - 0.036), (0.0, -0.095, jz + 0.036), 0.064, "ext_galv_zinc", seg=24, bevel=0.002))
        ds.append(H.cyl(f"SlipBead_{jz:.2f}", (0.0, -0.095, jz - 0.006), (0.0, -0.095, jz + 0.006), 0.068, "ext_galv_zinc", seg=24))
    # Flared rainwater collector hopper box near top (Z in [3.55..4.00]) w/ rolled cornice rim, leaf screen & ribs
    ds.append(H.box("HopperTop", (0.0, -0.145, 3.86), (0.31, 0.25, 0.24), "ext_galv_zinc", bevel=0.008, seg=2))
    AD.rect_ring(k_ad, ds, "HopperRim", 0.0, -0.145, 3.985, 0.35, 0.29, 0.028, 0.028, "ext_galv_zinc", bevel=0.004, seg=2, side="Z")
    ds.append(H.box("HopperCavity", (0.0, -0.145, 3.95), (0.25, 0.19, 0.04), "b1_corroded_steel", bevel=0.002))
    for rx in (-0.095, -0.048, 0.0, 0.048, 0.095):
        ds.append(H.cyl(f"HopperGrate_{rx:+.3f}", (rx, -0.24, 3.972), (rx, -0.05, 3.972), 0.0045, "ext_iron_wrought", seg=8))
    for rx in (-0.11, 0.0, 0.11):
        ds.append(H.box(f"HopperRib_{rx:+.2f}", (rx, -0.273, 3.86), (0.014, 0.010, 0.18), "ext_galv_zinc", bevel=0.002))
    for sx in (-0.175, 0.175):
        ds.append(H.box(f"HopperEar_{sx:+.3f}", (sx, -0.014, 3.88), (0.055, 0.016, 0.085), "ext_iron_wrought", bevel=0.003))
        AD.screw(k_ad, ds, f"HopperEarScr_{sx:+.3f}", (sx, -0.024, 3.88), (0, -1, 0), mat="steel_dark", r=0.006, h=0.003, seg=8)
    ds.append(H.cyl("HopperFunnel", (0.0, -0.11, 3.60), (0.0, -0.135, 3.76), 0.068, "ext_galv_zinc", seg=22, r2=0.138))
    # Two-piece bolted steel collar wall brackets w/ standoff lugs & masonry anchor plates
    for bz in (0.45, 1.65, 2.85):
        ds.append(H.cyl(f"Clamp_{bz:.2f}", (0.0, -0.095, bz - 0.024), (0.0, -0.095, bz + 0.024), 0.069, "ext_iron_wrought", seg=22, bevel=0.002))
        for sx in (-0.082, 0.082):
            ds.append(H.box(f"ClampEar_{bz:.2f}_{sx:+.3f}", (sx, -0.095, bz), (0.032, 0.026, 0.044), "ext_iron_wrought", bevel=0.002))
            ds.append(H.cyl(f"ClampHex_{bz:.2f}_{sx:+.3f}", (sx, -0.114, bz), (sx, -0.076, bz), 0.007, "satin_inox", seg=6))
        ds.append(H.box(f"ClampArm_{bz:.2f}", (0.0, -0.048, bz), (0.038, 0.095, 0.040), "ext_iron_wrought", bevel=0.003))
        ds.append(H.box(f"ClampPlate_{bz:.2f}", (0.0, -0.010, bz), (0.175, 0.018, 0.068), "ext_iron_wrought", bevel=0.004, seg=2))
        for sx in (-0.062, 0.062):
            AD.screw(k_ad, ds, f"ClampScr_{bz:.2f}_{sx:+.3f}", (sx, -0.020, bz), (0, -1, 0), mat="steel_dark", r=0.0055, h=0.003, seg=8)
    # Curved bottom discharge elbow shoe + drip collar
    ds.append(H.pipe("BottomShoe", [
        (0.0, -0.095, 0.26), (0.0, -0.095, 0.14), (0.0, -0.155, 0.072), (0.0, -0.235, 0.040)
    ], 0.060, "ext_galv_zinc", res=6))
    ds.append(H.cyl("ShoeCollar", (0.0, -0.095, 0.22), (0.0, -0.095, 0.27), 0.068, "ext_iron_wrought", seg=20, bevel=0.002))

    # 5. StairWallHandrailBay (3.2m continuous varnished ironwood stairwell wall handrail along X, back Y=0, height Z=0.92m)
    hr = []
    # Smooth curved continuous handrail with 90-degree safety end returns into wall rosettes!
    hr.append(H.pipe("HandrailContinuous", [
        (-1.58, -0.014, 0.92), (-1.58, -0.068, 0.92), (-1.53, -0.095, 0.92),
        (1.53, -0.095, 0.92), (1.58, -0.068, 0.92), (1.58, -0.014, 0.92)
    ], 0.028, "ext_ironwood_wet", res=7))
    # Brass end-return wall collars & decorative mid-span splice rings
    for sx in (-1.58, 1.58):
        hr.append(H.cyl(f"EndRosette_{sx:+.2f}", (sx, 0.0, 0.92), (sx, -0.020, 0.92), 0.044, "ext_iron_wrought", seg=20, bevel=0.003))
        for ang_d in (0, 120, 240):
            ra = math.radians(ang_d)
            AD.screw(k_ad, hr, f"EndRosScr_{sx:+.2f}_{ang_d}", (sx + math.cos(ra) * 0.032, -0.021, 0.92 + math.sin(ra) * 0.032),
                     (0, -1, 0), mat="brass", r=0.004, h=0.002, seg=8)
    for mx in (-0.60, 0.60):
        hr.append(H.cyl(f"SpliceCollar_{mx:+.2f}", (mx - 0.014, -0.095, 0.92), (mx + 0.014, -0.095, 0.92), 0.0305, "brass", seg=20, bevel=0.0015))
    # 3 cast-iron swan-neck standoff brackets w/ molded wall plates, bolts & curved under-rail saddle plates
    for bx in (-1.20, 0.0, 1.20):
        hr.append(H.cyl(f"WallRosette_{bx:+.2f}", (bx, 0.0, 0.835), (bx, -0.018, 0.835), 0.048, "ext_iron_wrought", seg=22, bevel=0.003))
        for ang_d in (30, 150, 270):
            ra = math.radians(ang_d)
            AD.screw(k_ad, hr, f"BrkScr_{bx:+.2f}_{ang_d}", (bx + math.cos(ra) * 0.034, -0.019, 0.835 + math.sin(ra) * 0.034),
                     (0, -1, 0), mat="steel_dark", r=0.0048, h=0.0022, seg=8)
        hr.append(H.pipe(f"SwanNeck_{bx:+.2f}", [
            (bx, -0.015, 0.835), (bx, -0.055, 0.832), (bx, -0.095, 0.855), (bx, -0.095, 0.892)
        ], 0.012, "ext_iron_wrought", res=5))
        hr.append(H.box(f"SaddlePlate_{bx:+.2f}", (bx, -0.095, 0.893), (0.068, 0.038, 0.010), "ext_iron_wrought", bevel=0.002))
        for dx_s in (-0.022, 0.022):
            AD.screw(k_ad, hr, f"SaddleScr_{bx:+.2f}_{dx_s:+.3f}", (bx + dx_s, -0.095, 0.888), (0, 0, -1),
                     mat="brass", r=0.0038, h=0.0018, seg=8)

    # 6. DrainTrenchGrateBay (2.0m long x 0.34m wide x 0.06m tall cast-iron slotted courtyard/apron storm drain grate)
    dg = []
    dg.append(H.box("TrenchFrameL", (0.0, -0.145, 0.028), (2.00, 0.05, 0.056), "ext_concrete_washed", bevel=0.004))
    dg.append(H.box("TrenchFrameR", (0.0, 0.145, 0.028), (2.00, 0.05, 0.056), "ext_concrete_washed", bevel=0.004))
    dg.append(H.box("TrenchChannelBed", (0.0, 0.0, 0.010), (1.98, 0.24, 0.020), "b1_corroded_steel", bevel=0.0))
    for sy in (-0.115, 0.115):
        dg.append(H.box(f"GrateRail_{sy:+.2f}", (0.0, sy, 0.044), (1.98, 0.022, 0.024), "ext_iron_wrought", bevel=0.002))
    for i in range(25):
        gx = -0.96 + i * 0.08
        dg.append(H.box(f"GrateBar_{i}", (gx, 0.0, 0.046), (0.026, 0.22, 0.020), "ext_iron_wrought", bevel=0.002))

    # 7. ExteriorCorbelBracket (0.38m wide x 1.85m projection along -Y x 0.95m tall reinforced-concrete cantilever corbel)
    cb = []
    # Main stepped concrete arm + moulded upper cornice cap & drip grooves
    cb.append(H.box("CorbelTopCap", (0.0, -0.94, 0.915), (0.44, 1.90, 0.085), "ext_concrete_washed", bevel=0.010, seg=2))
    cb.append(H.box("CorbelTopArm", (0.0, -0.92, 0.775), (0.38, 1.84, 0.24), "ext_concrete_washed", bevel=0.012, seg=2))
    cb.append(H.box("CorbelBackPost", (0.0, -0.16, 0.48), (0.40, 0.32, 0.95), "ext_concrete_washed", bevel=0.012, seg=2))
    cb.append(H.box("CorbelBasePlinth", (0.0, -0.17, 0.045), (0.46, 0.38, 0.09), "ext_concrete_washed", bevel=0.008, seg=2))
    cb.append(H.box("CorbelHaunch", (0.0, -0.88, 0.44), (0.34, 1.72, 0.24), "ext_concrete_washed", bevel=0.010, seg=2, rot=(math.radians(22), 0, 0)))
    # Classical Indochine stepped underside console tiers + decorative scroll volute + recessed side cheek coffers!
    for si in range(5):
        t = si / 4.0
        sy_c = -0.34 - t * 1.24
        sz_c = 0.22 + t * 0.48
        cb.append(H.box(f"CorbelStep_{si}", (0.0, sy_c, sz_c), (0.36 - 0.02 * (si % 2), 0.28, 0.10), "ext_concrete_washed", bevel=0.008, seg=2))
    for vy, vz, vr in ((-1.72, 0.72, 0.085), (-0.28, 0.16, 0.095)):
        cb.append(H.cyl(f"CorbelVolute_{vy:.2f}", (-0.185, vy, vz), (0.185, vy, vz), vr, "ext_concrete_washed", seg=22, bevel=0.006))
        cb.append(H.cyl(f"CorbelVolEye_{vy:.2f}", (-0.200, vy, vz), (0.200, vy, vz), vr * 0.42, "ext_concrete_washed", seg=16, bevel=0.003))
    for sx in (-0.188, 0.188):
        cb.append(H.box(f"CorbelCheekTop_{sx:+.3f}", (sx, -0.92, 0.775), (0.020, 1.56, 0.12), "ext_concrete_washed", bevel=0.004, seg=2))
        cb.append(H.box(f"CorbelCheekBack_{sx:+.3f}", (sx, -0.16, 0.48), (0.020, 0.18, 0.68), "ext_concrete_washed", bevel=0.004, seg=2))
        for bz in (0.28, 0.68):
            AD.screw(k_ad, cb, f"CorbelTie_{sx:+.3f}_{bz:.2f}", (sx + (0.012 if sx > 0 else -0.012), -0.16, bz),
                     (1 if sx > 0 else -1, 0, 0), mat="ext_iron_wrought", r=0.014, h=0.008, seg=6)

    # 8. RoofParapetScupper (0.68m wide x 0.56m tall rooftop parapet drainage scupper & zinc collector hood, back Y=0)
    sc = []
    sc.append(H.box("ScupperCollar", (0.0, -0.06, 0.28), (0.58, 0.14, 0.44), "ext_concrete_washed", bevel=0.010, seg=2))
    AD.rect_ring(k_ad, sc, "ScupperMold", 0.0, -0.132, 0.28, 0.54, 0.40, 0.042, 0.024, "ext_concrete_washed", bevel=0.006, seg=2, side="Y")
    sc.append(H.box("ScupperCavity", (0.0, -0.135, 0.28), (0.28, 0.04, 0.16), "b1_corroded_steel", bevel=0.002))
    sc.append(H.box("ScupperThroat", (0.0, -0.165, 0.28), (0.33, 0.23, 0.21), "ext_galv_zinc", bevel=0.006, seg=2))
    AD.rect_ring(k_ad, sc, "ScupperFlange", 0.0, -0.145, 0.28, 0.42, 0.30, 0.045, 0.012, "ext_galv_zinc", bevel=0.003, seg=2, side="Y")
    for sx in (-0.188, 0.188):
        for sz in (0.158, 0.280, 0.402):
            AD.rivet(k_ad, sc, f"ScupRiv_{sx:+.3f}_{sz:.3f}", (sx, -0.152, sz), (0, -1, 0), mat="ext_iron_wrought", r=0.006, h=0.004, seg=8)
    # Anti-leaf wire strainer grille bars across scupper mouth
    for gx in (-0.115, -0.069, -0.023, 0.023, 0.069, 0.115):
        sc.append(H.cyl(f"ScupBar_{gx:+.3f}", (gx, -0.265, 0.195), (gx, -0.265, 0.365), 0.0055, "ext_iron_wrought", seg=10))
    sc.append(H.cyl("ScupCrossBar", (-0.155, -0.265, 0.280), (0.155, -0.265, 0.280), 0.006, "ext_iron_wrought", seg=10))
    sc.append(H.box("ScupperHood", (0.0, -0.23, 0.375), (0.42, 0.26, 0.055), "ext_galv_zinc", bevel=0.005, seg=2, rot=(math.radians(14), 0, 0)))
    sc.append(H.box("ScupperLip", (0.0, -0.26, 0.175), (0.36, 0.24, 0.028), "ext_galv_zinc", bevel=0.004, seg=2, rot=(math.radians(10), 0, 0)))
    for sx in (-0.185, 0.185):
        sc.append(H.box(f"ScupperCheek_{sx:+.3f}", (sx, -0.22, 0.28), (0.018, 0.22, 0.20), "ext_galv_zinc", bevel=0.003, seg=2))
        for sz in (0.19, 0.36):
            AD.screw(k_ad, sc, f"ScupCheekScr_{sx:+.3f}_{sz:.2f}", (sx + (0.010 if sx > 0 else -0.010), -0.24, sz), (1 if sx > 0 else -1, 0, 0), mat="steel_dark", r=0.005, h=0.0025, seg=8)
    for gx in (-0.14, -0.05, 0.05, 0.14):
        AD.rivet(k_ad, sc, f"ScupHoodRiv_{gx:+.2f}", (gx, -0.34, 0.365), (0, -1, 0), mat="steel_dark", r=0.0045, h=0.0025, seg=8)
    sc.append(H.box("ScupperDripFlange", (0.0, -0.372, 0.158), (0.36, 0.016, 0.036), "ext_galv_zinc", bevel=0.003))

    return {
        "WheelchairRampAndSteps":   wr,
        "HospitalInteriorDoorSet":  dr,
        "RoofPenthouseMachineRoom": ph,
        "FullHeightDownspoutRun":   ds,
        "StairWallHandrailBay":     hr,
        "DrainTrenchGrateBay":      dg,
        "ExteriorCorbelBracket":    cb,
        "RoofParapetScupper":       sc,
    }


def _export_tileable_bay(name: str, build_fn):
    prev_blend = C.BLEND_DIR
    C.BLEND_DIR = V2.SRC_DIR
    try:
        C.export_asset(name, build_fn, make_lods=True, render=False)
    finally:
        C.BLEND_DIR = prev_blend


def main():
    t0 = time.time()
    print("=== Building Hospital Architectural Integrity & Upgrade Kit (DEC-WORLD-12) ===", flush=True)

    # A. Seamless Glazed Hospital Entrance Portal Bays (exact material pairing w/ MainFacadeBay & ClinicFacadeBay)
    _export_tileable_bay("CTCC_ENV_MainEntrancePortal_1987", build_main_entrance_portal_1987)
    _export_tileable_bay("CTCC_ENV_ClinicEntrancePortal_2002", build_clinic_entrance_portal_2002)

    # B. Cycles PBR 2048^2 Hero Architectural Construction Kit (8 sub-assets, paired B<->R)
    V2.export_v2_asset(
        "CTCC_REAL_HospitalArchKit",
        build_hospital_arch_upgrade_kit,
        {"CAMPUS2_RealArchKit": {"res": 4096, "bake_r": True, "parts": None}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    print(f"\n[HOSPITAL ARCH UPGRADE KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
