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
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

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
    # Brass door hinge barrels on jamb
    for hz in (0.36, 1.10, 1.88):
        dr.append(H.cyl(f"Hinge_{hz:.2f}", (lx + 0.01, 0.09, hz - 0.05), (lx + 0.01, 0.09, hz + 0.05), 0.014, "brass", seg=8))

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
    # Hoist eye I-beam stub & stainless rooftop lightning rod mast (kim thu sét)
    ph.append(H.box("HoistBeam", (0.0, -1.78, 2.66), (0.14, 0.72, 0.16), "ext_iron_wrought", bevel=0.004))
    ph.append(H.cyl("LightningBase", (0.0, 0.0, 3.08), (0.0, 0.0, 3.30), 0.08, "ext_concrete_washed", seg=10))
    ph.append(H.cyl("LightningMast", (0.0, 0.0, 3.28), (0.0, 0.0, 5.85), 0.022, "inox_brushed", seg=8, r2=0.008))

    # 4. FullHeightDownspoutRun (modular 4.0m galvanized downspout pipe + flared collector hopper at top + brackets, back at Y=0, front -Y)
    ds = []
    ds.append(H.cyl("PipeShaft", (0.0, -0.095, 0.0), (0.0, -0.095, 3.85), 0.058, "ext_galv_zinc", seg=14))
    # Flared rainwater collector hopper box near top (Z in [3.55..3.98])
    ds.append(H.box("HopperTop", (0.0, -0.14, 3.86), (0.30, 0.24, 0.24), "ext_galv_zinc", bevel=0.006))
    ds.append(H.cyl("HopperFunnel", (0.0, -0.11, 3.60), (0.0, -0.13, 3.76), 0.068, "ext_galv_zinc", seg=12, r2=0.13))
    # Steel collar wall brackets every 1.2m
    for bz in (0.45, 1.65, 2.85):
        ds.append(H.cyl(f"Clamp_{bz:.2f}", (0.0, -0.095, bz - 0.025), (0.0, -0.095, bz + 0.025), 0.068, "ext_iron_wrought", seg=12))
        ds.append(H.box(f"ClampArm_{bz:.2f}", (0.0, -0.045, bz), (0.18, 0.09, 0.032), "ext_iron_wrought", bevel=0.003))
    # Bottom discharge elbow shoe
    ds.append(H.cyl("BottomShoe", (0.0, -0.095, 0.14), (0.0, -0.22, 0.04), 0.060, "ext_galv_zinc", seg=12))

    # 5. StairWallHandrailBay (3.2m continuous varnished ironwood stairwell wall handrail along X, back Y=0, height Z=0.92m)
    hr = []
    hr.append(H.cyl("HandrailBar", (-1.58, -0.095, 0.92), (1.58, -0.095, 0.92), 0.028, "ext_ironwood_wet", seg=12))
    # Curved end returns into wall (prevents clothing snag per hospital safety code!)
    for sx in (-1.58, 1.58):
        hr.append(H.cyl(f"Return_{sx:+.2f}", (sx, -0.095, 0.92), (sx, -0.01, 0.92), 0.024, "ext_ironwood_wet", seg=10))
    for bx in (-1.20, 0.0, 1.20):
        hr.append(H.box(f"WallPlate_{bx:+.2f}", (bx, -0.010, 0.84), (0.065, 0.020, 0.11), "ext_iron_wrought", bevel=0.003))
        hr.append(H.cyl(f"BracketStem_{bx:+.2f}", (bx, -0.015, 0.84), (bx, -0.095, 0.84), 0.012, "ext_iron_wrought", seg=8))
        hr.append(H.cyl(f"BracketRise_{bx:+.2f}", (bx, -0.095, 0.84), (bx, -0.095, 0.90), 0.012, "ext_iron_wrought", seg=8))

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

    # 7. ExteriorCorbelBracket (0.38m wide x 1.85m projection along -Y x 0.95m tall reinforced-concrete cantilever bracket)
    cb = []
    cb.append(H.box("CorbelTopArm", (0.0, -0.92, 0.80), (0.38, 1.85, 0.30), "ext_concrete_washed", bevel=0.012))
    cb.append(H.box("CorbelBackPost", (0.0, -0.16, 0.48), (0.40, 0.32, 0.95), "ext_concrete_washed", bevel=0.012))
    cb.append(H.box("CorbelHaunch", (0.0, -0.88, 0.44), (0.34, 1.72, 0.26), "ext_concrete_washed", bevel=0.010, rot=(math.radians(22), 0, 0)))

    # 8. RoofParapetScupper (0.68m wide x 0.56m tall rooftop parapet drainage scupper & zinc collector hood, back Y=0)
    sc = []
    sc.append(H.box("ScupperCollar", (0.0, -0.06, 0.28), (0.58, 0.14, 0.44), "ext_concrete_washed", bevel=0.008))
    sc.append(H.box("ScupperThroat", (0.0, -0.16, 0.28), (0.32, 0.22, 0.20), "ext_galv_zinc", bevel=0.004))
    sc.append(H.box("ScupperHood", (0.0, -0.22, 0.36), (0.40, 0.24, 0.06), "ext_galv_zinc", bevel=0.004, rot=(math.radians(14), 0, 0)))
    sc.append(H.box("ScupperLip", (0.0, -0.24, 0.18), (0.34, 0.20, 0.03), "ext_galv_zinc", bevel=0.003, rot=(math.radians(10), 0, 0)))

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
        {"CAMPUS2_RealArchKit": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    print(f"\n[HOSPITAL ARCH UPGRADE KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
