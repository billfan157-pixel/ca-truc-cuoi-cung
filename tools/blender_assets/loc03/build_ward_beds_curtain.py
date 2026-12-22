"""LOC03 Ward 101 Hero Beds, Cloth-Simulated Privacy Curtain & Bed 4 Traces (Blender 4.5 LTS).

Produces (with real Blender 4.5 Cloth Physics Simulation + Cycles PBR baking):
  1. CTCC_PROP_WardBed         -> LOC03_WardBed (2048² B/R, 1 draw call!) — Jade striped cloth-simmed blanket + readable clinical chart
  2. CTCC_LOC03_WardBedLived   -> LOC03_WardBedLived (2048² B/R, 1 draw call!) — Bed 2 variant w/ turned-back blue blanket + aligned OBS101C frame
  3. CTCC_ENV_CurtainAssembly  -> LOC03_Curtain (1024² B/R, separate CurtainTrack + readable CurtainCloth!) — Real cloth-simmed pleated drapery + upper mesh band
  4. CTCC_PROP_Bed4TracesWorking -> LOC03_Bed4Trace (1024² B-only, separate Bed4CottonTrace + Bed4RubberTrace + Bed4ContactTrace!)
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
sys.path.insert(0, str(HERE.parent / "loc02"))

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import ward_lib as W  # noqa: E402


def _caster_wheel(objs, prefix, x, y, wheel_r=0.046, z_top=0.19, mount_plate=False):
    """AAA swivel hospital caster: bolted flange or leg ferrule, dual-raceway ball-bearing turret,
    stamped ribbed swivel fork, crowned rubber tire w/ shoulder groove, flanged steel hubcap,
    hex axle bolt & locknut, and articulated stepped red foot-brake pedal with traction ribs."""
    if mount_plate:
        objs.append(H.box(f"{prefix}_Plate", (x, y, z_top - 0.005), (0.072, 0.072, 0.010), "satin_inox", bevel=0.0025, seg=2))
        for bx in (-0.024, 0.024):
            for by in (-0.024, 0.024):
                objs.append(H.cyl(f"{prefix}_Washer_{bx:.2f}_{by:.2f}", (x + bx, y + by, z_top - 0.0115), (x + bx, y + by, z_top - 0.0095), 0.0062, "satin_inox", seg=12))
                objs.append(H.cyl(f"{prefix}_Bolt_{bx:.2f}_{by:.2f}", (x + bx, y + by, z_top - 0.0165), (x + bx, y + by, z_top - 0.011), 0.0046, "steel_dark", seg=6, bevel=0.0006))
    # Machined stem + dual-raceway stepped swivel bearing turret + dust seal + grease nipple
    z_fork = wheel_r * 2.0 + 0.008
    objs.append(H.cyl(f"{prefix}_Stem", (x, y, z_fork + 0.018), (x, y, z_top), 0.0155, "satin_inox", seg=18))
    objs.append(H.lathe(f"{prefix}_SwivelTurret", [
        (0.0, z_fork), (0.0265, z_fork), (0.028, z_fork + 0.005), (0.024, z_fork + 0.009),
        (0.0275, z_fork + 0.015), (0.0275, z_fork + 0.023), (0.022, z_fork + 0.028),
        (0.018, z_fork + 0.032), (0.0, z_fork + 0.032),
    ], (x, y, 0.0), "satin_inox", seg=24))
    objs.append(H.cyl(f"{prefix}_DustSeal", (x, y, z_fork + 0.007), (x, y, z_fork + 0.012), 0.0268, "rubber", seg=20))
    # Stamped steel swivel fork crown + twin tapered side cheek yokes with pressed stiffening ribs
    objs.append(H.box(f"{prefix}_ForkCrown", (x, y - 0.004, z_fork), (0.056, 0.052, 0.010), "satin_inox", bevel=0.0025, seg=2))
    for side in (-1, 1):
        sx = x + side * 0.0235
        objs.append(H.box(f"{prefix}_Yoke_{side}", (sx, y - 0.002, wheel_r + 0.027), (0.0065, 0.044, 0.064), "satin_inox", bevel=0.002, seg=2))
        objs.append(H.box(f"{prefix}_YokeRib_{side}", (sx + side * 0.0032, y - 0.002, wheel_r + 0.027), (0.0025, 0.018, 0.048), "satin_inox", bevel=0.001, seg=1))
    # Crowned vulcanized rubber wheel tire (lathed along X axis) + flanged steel hub + dust cap + hex axle nut
    r = wheel_r
    objs.append(H.lathe(f"{prefix}_Tire", [
        (r * 0.54, -0.0175), (r * 0.86, -0.0185), (r * 0.96, -0.0145), (r, -0.0075),
        (r, 0.0075), (r * 0.96, 0.0145), (r * 0.86, 0.0185), (r * 0.54, 0.0175),
    ], (x, y, r), "rubber", seg=32, rot=(0.0, math.pi * 0.5, 0.0)))
    objs.append(H.lathe(f"{prefix}_HubRim", [
        (0.009, -0.019), (r * 0.56, -0.019), (r * 0.60, -0.015), (r * 0.60, 0.015),
        (r * 0.56, 0.019), (0.009, 0.019),
    ], (x, y, r), "satin_inox", seg=24, rot=(0.0, math.pi * 0.5, 0.0)))
    objs.append(H.cyl(f"{prefix}_Axle", (x - 0.0285, y, r), (x + 0.0285, y, r), 0.0072, "steel_dark", seg=14))
    for side in (-1, 1):
        objs.append(H.cyl(f"{prefix}_AxleWasher_{side}", (x + side * 0.0268, y, r), (x + side * 0.0285, y, r), 0.0115, "satin_inox", seg=16))
        objs.append(H.cyl(f"{prefix}_AxleNut_{side}", (x + side * 0.0285, y, r), (x + side * 0.0345, y, r), 0.0092, "steel_dark", seg=6, bevel=0.001))
    # Articulated foot-brake cam arm + stepped red thermoplastic tread pedal with 5 anti-slip ribs & pivot pin
    objs.append(H.box(f"{prefix}_BrakeArm", (x, y - 0.028, r + 0.045), (0.020, 0.032, 0.006), "satin_inox", bevel=0.0015, rot=(math.radians(14), 0, 0)))
    objs.append(H.cyl(f"{prefix}_BrakePivot", (x - 0.027, y - 0.016, r + 0.048), (x + 0.027, y - 0.016, r + 0.048), 0.0038, "steel_dark", seg=10))
    objs.append(H.box(f"{prefix}_BrakePedal", (x, y - 0.050, r + 0.039), (0.028, 0.036, 0.0095), "plastic_red", bevel=0.0025, seg=2, rot=(math.radians(20), 0, 0)))
    for k in (-2, -1, 0, 1, 2):
        dy_rib = k * 0.0056
        objs.append(H.box(f"{prefix}_BrakeRib_{k}", (x, y - 0.050 + dy_rib, r + 0.0445 - dy_rib * 0.36), (0.024, 0.0026, 0.0028), "plastic_red", bevel=0.0006, seg=1, rot=(math.radians(20), 0, 0)))


def _build_ward_bed_common(variant: str = "neat", include_chart: bool = True):
    """AAA 1987 Vietnamese tubular steel hospital bed (exact 0.88 x 2.06 m footprint).
    Variants:
      - 'neat'      : Bed 1 (CTCC_PROP_WardBed) — GIƯỜNG 01, neat jade-striped shift blanket, bed_chart_01
      - 'lived'     : Bed 2 (CTCC_LOC03_WardBedLived) — GIƯỜNG 02, thrown-back blue-striped blanket, empty OBS101C clip
      - 'caregiver' : Bed 3 (CTCC_LOC03_WardBedCaregiver) — GIƯỜNG 03, folded-back olive-jade blanket, bed_chart_03, distinct rail/towel
    High-res Blender 4.5 Cloth Physics Simulation (ZERO rail clipping, ZERO faceted triangles!)."""
    objs = []
    lived_bed2 = (variant == "lived")
    caregiver_bed3 = (variant == "caregiver")

    # 1. Tubular enameled steel bedframe, continuous corner legs into AAA casters, welded gussets & undercarriage
    for x in (-0.385, 0.385):
        objs.append(H.box(f"SideFrame_{x:.2f}", (x, 0, 0.545), (0.038, 1.94, 0.050), "bed_enamel_green", bevel=0.006, seg=2, grain="Y"))
        # Welded lower angle flange lip under longitudinal rail
        objs.append(H.box(f"SideFlange_{x:.2f}", (x - (0.022 if x > 0 else -0.022), 0, 0.525), (0.018, 1.88, 0.012), "bed_enamel_green", bevel=0.002))
        for y in (-0.96, 0.96):
            _caster_wheel(objs, f"BedCaster_{x:.2f}_{y:.2f}", x, y, wheel_r=0.046, z_top=0.195)
            objs.append(H.cyl(f"LegSocket_{x:.2f}_{y:.2f}", (x, y, 0.172), (x, y, 0.262), 0.0265, "satin_inox", seg=20, bevel=0.003))
            objs.append(H.cyl(f"LegWeldRing_{x:.2f}_{y:.2f}", (x, y, 0.258), (x, y, 0.268), 0.028, "bed_enamel_green", seg=18, bevel=0.002))
            objs.append(H.cyl(f"LegCollar_{x:.2f}_{y:.2f}", (x, y, 0.512), (x, y, 0.580), 0.029, "bed_enamel_green", seg=20, bevel=0.0035))
            # Corner L-gusset reinforcement plate + hex frame bolts
            gx = x - (0.038 if x > 0 else -0.038)
            gy = y - (0.048 if y > 0 else -0.048)
            objs.append(H.box(f"CornerGusset_{x:.2f}_{y:.2f}", (gx, gy, 0.535), (0.046, 0.062, 0.038), "bed_enamel_green", bevel=0.003))
            objs.append(H.cyl(f"FrameBolt_{x:.2f}_{y:.2f}", (x + (0.022 if x > 0 else -0.022), gy, 0.545),
                              (x + (0.030 if x > 0 else -0.030), gy, 0.545), 0.0055, "satin_inox", seg=6, bevel=0.0008))
        objs.append(H.cyl(f"LowerRail_{x:.2f}", (x, -0.96, 0.31), (x, 0.96, 0.31), 0.0145, "bed_enamel_green", seg=16))

    # Cross undercarriage tie bars + articulated backrest hinge bar + elevation leadscrew & worm-gear housing
    for cy in (-0.54, 0.08, 0.54):
        objs.append(H.cyl(f"UnderCross_{cy:.2f}", (-0.385, cy, 0.31), (0.385, cy, 0.31), 0.0125, "bed_enamel_green", seg=14))
        for sx in (-0.365, 0.365):
            objs.append(H.cyl(f"CrossWeld_{cy:.2f}_{sx:.2f}", (sx, cy, 0.31), (sx + (0.018 if sx > 0 else -0.018), cy, 0.31), 0.017, "bed_enamel_green", seg=14))
    # Backrest elevation ratchet stay mechanism under head half
    objs.append(H.cyl("LeadScrew", (0.14, -0.96, 0.43), (0.14, 0.38, 0.43), 0.011, "steel_dark", seg=14))
    for ty in range(-8, 4):
        objs.append(H.cyl(f"ScrewCollar_{ty}", (0.14, ty * 0.095, 0.43), (0.14, ty * 0.095 + 0.012, 0.43), 0.0138, "steel_dark", seg=12))
    objs.append(H.box("GearBoxHousing", (0.14, -0.92, 0.43), (0.064, 0.072, 0.068), "cast_iron_base", bevel=0.005, seg=2))
    objs.append(H.box("LiftBellCrank", (0.14, 0.36, 0.45), (0.048, 0.095, 0.056), "steel_dark", bevel=0.004))
    objs.append(H.cyl("BackrestPivot", (-0.36, 0.24, 0.535), (0.36, 0.24, 0.535), 0.010, "steel_dark", seg=12))

    # Head (+Y, 1.12m) & Foot (-Y, 0.91m) bent U-tube arches descending continuously to z=0.185 into caster sockets
    for idx, y in enumerate((-0.96, 0.96)):
        top_z = 1.12 if y > 0 else 0.91
        objs.append(H.pipe(f"EndArch_{idx}", C.make_rounded_u(y, 0.185, top_z, 0.385, radius=0.088), 0.0215, "bed_enamel_green", res=8))
        objs.append(H.cyl(f"EndCrossLow_{idx}", (-0.385, y, 0.43), (0.385, y, 0.43), 0.0165, "bed_enamel_green", seg=16))
        objs.append(H.cyl(f"EndCrossMid_{idx}", (-0.385, y, 0.62), (0.385, y, 0.62), 0.0155, "bed_enamel_green", seg=16))
        for sx in (-0.28, -0.14, 0.0, 0.14, 0.28):
            objs.append(H.cyl(f"Spindle_{idx}_{sx:.2f}", (sx, y, 0.62), (sx, y, top_z - 0.014), 0.0098, "bed_enamel_green", seg=14))
            objs.append(H.cyl(f"SpindleCollarB_{idx}_{sx:.2f}", (sx, y, 0.624), (sx, y, 0.634), 0.0122, "bed_enamel_green", seg=12))
        # Stamped recessed nameplate steel panel with rolled bead & 4 hex bolts
        objs.append(H.box(f"EndPanel_{idx}", (0, y, 0.72), (0.64, 0.018, 0.165), "bed_enamel_green", bevel=0.006, seg=2))
        objs.append(H.box(f"EndPanelBead_{idx}", (0, y, 0.72), (0.58, 0.022, 0.125), "bed_enamel_green", bevel=0.004, seg=2))
        for rx in (-0.275, 0.275):
            for rz in (0.665, 0.775):
                objs.append(H.cyl(f"PanelBolt_{idx}_{rx:.2f}_{rz:.2f}", (rx, y - 0.014, rz), (rx, y + 0.014, rz), 0.0055, "satin_inox", seg=6, bevel=0.0008))
        # Rotating rubber wall-guard donut bumpers with stainless retaining washers + IV pole corner sockets
        for sx in (-0.418, 0.418):
            objs.append(H.lathe(f"WallBumper_{idx}_{sx:.2f}", [
                (0.012, 0.530), (0.032, 0.533), (0.035, 0.548), (0.032, 0.563), (0.012, 0.566)
            ], (sx, y, 0.0), "rubber", seg=22))
            objs.append(H.cyl(f"BumperWasher_{idx}_{sx:.2f}", (sx, y, 0.565), (sx, y, 0.571), 0.018, "satin_inox", seg=16))
        objs.append(H.cyl(f"IVSocket_{idx}", (-0.39, y, 0.56), (-0.39, y, 0.655), 0.0165, "satin_inox", seg=16, bevel=0.002))
        objs.append(H.cyl(f"IVSocketCap_{idx}", (-0.39, y, 0.652), (-0.39, y, 0.660), 0.0185, "rubber", seg=16))

    # Bed number enameled badge mounted on footboard right side with 4 tiny brass corner rivets
    if caregiver_bed3:
        plate = H.box("BedNumberPlate", (0.19, -0.974, 0.73), (0.135, 0.005, 0.054), "print:bed_plate_03", bevel=0.0012)
        H.set_planar_print_uv(plate, axis="Y", uv_rect=(0.0, 0.0, 1.0, 1.0), flip_u=False)
    else:
        bed_plate_uv = (0.52, 0.69, 0.98, 0.83) if lived_bed2 else (0.52, 0.84, 0.98, 0.98)
        plate = H.box("BedNumberPlate", (0.19, -0.974, 0.73), (0.135, 0.005, 0.054), "print:med_labels", bevel=0.0012)
        H.set_planar_print_uv(plate, axis="Y", uv_rect=bed_plate_uv, flip_u=False)
    objs.append(plate)
    for px_off in (-0.058, 0.058):
        for pz_off in (-0.019, 0.019):
            objs.append(H.cyl(f"PlateRivet_{px_off:.3f}_{pz_off:.3f}",
                              (0.19 + px_off, -0.979, 0.73 + pz_off), (0.19 + px_off, -0.972, 0.73 + pz_off), 0.0024, "brass", seg=8))

    # Folding manual elevation crank handle at foot (-Y) with clevis pin & ribbed rubber grip
    objs.append(H.cyl("CrankShaft", (0.16, -0.96, 0.43), (0.16, -1.022, 0.43), 0.0105, "satin_inox", seg=16))
    objs.append(H.box("CrankClevis", (0.16, -1.018, 0.43), (0.024, 0.026, 0.026), "satin_inox", bevel=0.003))
    objs.append(H.cyl("CrankPin", (0.144, -1.020, 0.43), (0.176, -1.020, 0.43), 0.0045, "steel_dark", seg=10))
    objs.append(H.pipe("CrankArm", [(0.16, -1.018, 0.43), (0.16, -1.026, 0.31), (0.16, -1.074, 0.31)], 0.0085, "satin_inox", res=6))
    objs.append(H.lathe("CrankGrip", [
        (0.0, 0.0), (0.012, 0.003), (0.0135, 0.012), (0.0125, 0.024), (0.0135, 0.036),
        (0.0125, 0.048), (0.0135, 0.058), (0.0115, 0.066), (0.0, 0.068)
    ], (0.16, -1.032, 0.31), "rubber", seg=20, rot=(math.pi * 0.5, 0.0, 0.0)))

    # Bed-foot aluminum patient medical chart pocket
    if include_chart:
        cx = 0.0 if lived_bed2 else -0.13
        cz = 0.785 if lived_bed2 else 0.745
        objs.append(H.box("ChartBoardBack", (cx, -0.986, cz), (0.242, 0.008, 0.312), "satin_inox", bevel=0.003, seg=2))
        objs.append(H.box("ChartBoardLip", (cx, -0.996, cz - 0.151), (0.242, 0.024, 0.010), "satin_inox", bevel=0.0025))
        objs.append(H.box("ChartClip", (cx, -0.999, cz + 0.136), (0.092, 0.015, 0.028), "satin_inox", bevel=0.0025))
        objs.append(H.cyl("ChartClipSpring", (cx - 0.036, -0.999, cz + 0.146), (cx + 0.036, -0.999, cz + 0.146), 0.0045, "steel_dark", seg=12))
        for hx in (cx - 0.072, cx + 0.072):
            objs.append(H.pipe(f"ChartHook_{hx:.2f}", [(hx, -0.986, cz + 0.145), (hx, -0.986, 0.930), (hx, -0.942, 0.930)], 0.0048, "satin_inox", res=5))
        if not lived_bed2:
            chart_key = "print:bed_chart_03" if caregiver_bed3 else "print:bed_chart_01"
            paper = H.box("ChartPaper", (cx, -0.993, cz - 0.005), (0.206, 0.004, 0.272), chart_key, bevel=0.001)
            H.set_planar_print_uv(paper, axis="Y", uv_rect=(0.0, 0.0, 1.0, 1.0))
            objs.append(paper)

    # Welded deck slats with stamped lightening beads
    for i in range(10):
        sy = -0.82 + i * 0.182
        objs.append(H.box(f"DeckSlat_{i}", (0, sy, 0.562), (0.74, 0.072, 0.016), "bed_enamel_green", bevel=0.0035))

    # Folding satin-inox side protection rail (-X) with vertical pickets, locking latch, brass pull knob & rubber stop sleeves
    rx = -0.415
    rail_top = 0.88 if not caregiver_bed3 else 0.855
    objs.append(H.pipe("SideRailLoop", [
        (rx, 0.56, 0.56), (rx, 0.53, rail_top - 0.05), (rx, 0.47, rail_top),
        (rx, -0.46, rail_top), (rx, -0.53, rail_top - 0.05), (rx, -0.56, 0.56)
    ], 0.0138, "satin_inox", res=7))
    for sy in (-0.28, 0.0, 0.28):
        objs.append(H.cyl(f"SideRailBar_{sy:.2f}", (rx, sy, 0.565), (rx, sy, rail_top - 0.005), 0.0088, "satin_inox", seg=14))
        objs.append(H.cyl(f"SideRailBushing_{sy:.2f}", (rx, sy, 0.566), (rx, sy, 0.582), 0.0115, "rubber", seg=12))
    for sy in (-0.56, 0.56):
        objs.append(H.box(f"RailBracket_{sy:.2f}", (rx + 0.016, sy, 0.56), (0.040, 0.048, 0.052), "steel_dark", bevel=0.0035, seg=2))
        objs.append(H.cyl(f"RailPivotBolt_{sy:.2f}", (rx - 0.008, sy, 0.56), (rx + 0.038, sy, 0.56), 0.006, "satin_inox", seg=10))
    # Spring-loaded rail release latch + knurled brass knob
    objs.append(H.box("RailLatchHousing", (rx, -0.515, 0.605), (0.026, 0.042, 0.032), "steel_dark", bevel=0.003))
    objs.append(H.cyl("RailLatchPin", (rx, -0.538, 0.605), (rx, -0.564, 0.605), 0.005, "satin_inox", seg=10))
    objs.append(H.cyl("RailLatchKnob", (rx, -0.562, 0.605), (rx, -0.578, 0.605), 0.0115, "brass", seg=16, bevel=0.002))

    # 2. AAA Sculpted Quilted Mattress + Continuous Perimeter Piping Welt + Hospital-Corner Fitted Sheet + Piped Pillow
    mattress = H.box("MattressBase", (0, 0.0, 0.625), (0.79, 1.84, 0.116), "mattress_ticking", bevel=0.028, seg=5)
    objs.append(mattress)
    # Continuous rolled cotton mattress piping welt around upper & lower seams (clears evidence!)
    for pz in (0.678, 0.574):
        pts = []
        for cx_c, cy_c, start in ((0.362, 0.884, 0), (-0.362, 0.884, 90), (-0.362, -0.884, 180), (0.362, -0.884, 270)):
            for k in range(9):
                a = math.radians(start + k * 10.0)
                pts.append((cx_c + 0.034 * math.cos(a), cy_c + 0.034 * math.sin(a), pz))
        objs.append(H.pipe(f"MattressPiping_{pz:.3f}", pts, 0.0038, "cotton_sheet", res=5, cyclic=True))

    # High-resolution sculpted fitted sheet with quilted mattress indents & tucked hospital-corner folds
    def sheet_pos(u, v):
        x = (u - 0.5) * 0.806
        y = (v - 0.5) * 1.856
        ex = max(0.0, 1.0 - (abs(x) / 0.403) ** 6)
        ey = max(0.0, 1.0 - (abs(y) / 0.928) ** 8)
        crown = 0.028 * (ex * ey) ** 0.52
        sag_y = 0.06 if not caregiver_bed3 else -0.04
        sag = -0.017 * math.exp(-((x / 0.24) ** 2 + ((y - sag_y) / 0.52) ** 2))
        # Subtle hospital mattress quilted channel relief + realistic diagonal wrinkles
        quilt = -0.0032 * (math.sin(u * math.pi * 6.0) ** 2) * (math.sin(v * math.pi * 12.0) ** 2) * ex * ey
        phase = 1.4 if lived_bed2 else (2.7 if caregiver_bed3 else 0.0)
        crease = (0.0036 * math.sin(u * 19.0 + v * 13.0 + phase) + 0.0022 * math.cos(u * 11.0 - v * 21.0)) * ex * ey
        return (x, y, 0.678 + crown + sag + quilt + crease)

    sheet = H.sculpted_grid("FittedSheet", 34, 48, sheet_pos, "cotton_sheet", thickness=0.009)
    objs.append(sheet)
    objs.append(H.box("SheetTuckBand", (0, 0, 0.618), (0.806, 1.856, 0.048), "cotton_sheet", bevel=0.016, seg=4))

    # Plump AAA cotton hospital pillow (36x24 sculpted + piped edge seam welt)
    if lived_bed2:
        pil_yaw, pil_cx, pil_cy = -0.15, -0.038, 0.625
    elif caregiver_bed3:
        pil_yaw, pil_cx, pil_cy = 0.19, 0.042, 0.645
    else:
        pil_yaw, pil_cx, pil_cy = 0.04, 0.010, 0.655
    ca, sa = math.cos(pil_yaw), math.sin(pil_yaw)

    def pillow_pos(u, v):
        lx = (u - 0.5) * 0.57
        ly = (v - 0.5) * 0.37
        ex = math.sin(u * math.pi)
        ey = math.sin(v * math.pi)
        loft = 0.102 * (ex * ey) ** 0.56
        indent_depth = -0.034 if lived_bed2 else (-0.026 if caregiver_bed3 else -0.022)
        indent = indent_depth * math.exp(-(((lx + 0.01) / 0.135) ** 2 + (ly / 0.095) ** 2))
        crease = (0.0055 * math.sin(u * 15.0 + v * 11.0) + 0.0025 * math.cos(u * 23.0 - v * 9.0)) * ex * ey
        wx = pil_cx + lx * ca - ly * sa
        wy = pil_cy + lx * sa + ly * ca
        return (wx, wy, 0.694 + loft + indent + crease)

    pillow = H.sculpted_grid("HospitalPillow", 36, 24, pillow_pos, "cotton_sheet", thickness=0.034)
    objs.append(pillow)
    # Piped pillowcase perimeter seam
    pil_seam = []
    for k in range(36):
        ang = k * math.tau / 36.0
        lx = math.copysign(abs(math.cos(ang)) ** 0.68 * 0.286, math.cos(ang))
        ly = math.copysign(abs(math.sin(ang)) ** 0.68 * 0.186, math.sin(ang))
        pil_seam.append((pil_cx + lx * ca - ly * sa, pil_cy + lx * sa + ly * ca, 0.710))
    objs.append(H.pipe("PillowPiping", pil_seam, 0.0032, "cotton_sheet", res=4, cyclic=True))

    # Bed 3 extra folded cotton neck bolster / caregiver towel draped cleanly over head bar (+Y)
    if caregiver_bed3:
        def head_towel_init(u, v):
            x = -0.18 + (u - 0.5) * 0.24
            ang = (v - 0.5) * math.pi * 1.1
            if abs(v - 0.5) < 0.14:
                y = 0.96 + math.sin(ang * 2.5) * 0.024
                z = 1.122 + 0.025 * math.cos(ang * 2.5)
            else:
                side = 1.0 if v > 0.5 else -1.0
                drop = (abs(v - 0.5) - 0.14) / 0.36
                y = 0.96 + side * (0.024 + 0.005 * math.sin(u * 11.0))
                z = 1.122 - drop * (0.24 if side < 0 else 0.18)
            return (x, y, z)
        ht_col = H.cyl("__HeadBarCol", (-0.36, 0.96, 1.12), (0.36, 0.96, 1.12), 0.023, "bed_enamel_green", seg=14)
        htowel = W.create_cloth_grid("HeadRailTowel", 22, 26, head_towel_init, "towel_terry",
                                     pin_fn=lambda u, v: (0.44 < v < 0.56))
        W.simulate_cloth_drape(htowel, [ht_col], frames=16, mass=0.28, tension=16.0, bending=0.35,
                               collision_dist=0.006, solidify_thickness=0.006, cleanup_colliders=True)
        objs.append(htowel)

    # 3. HIGH-RES AAA BLENDER 4.5 CLOTH PHYSICS SIMULATION FOR THE HOSPITAL BLANKET
    # Balanced center-of-mass + authentic cotton-on-cotton friction (44.0) keeps the blanket seated
    # firmly on the mattress while optimal physics grid (36x42, edge ~2.8cm >> collision_dist=0.008m)
    # + quality=8 + soft bending + Catmull-Clark subsurf_after=1 produces deep, natural, silky AAA
    # cloth folds (zero uniform washboard sine ripples and zero rail clipping!).
    col_mattress = H.box("__ColMattress", (0.0, 0.0, 0.625), (0.812, 1.852, 0.166), "cotton_sheet", bevel=0.042, seg=5)
    # Exact side-rail collider along y in [-0.565, +0.565] (keeps 0mm rail penetration while leaving
    # the foot-left mattress edge y < -0.565 completely open for natural corner overhang!)
    col_rail = H.box("__ColRail", (-0.428, 0.0, 0.74), (0.052, 1.13, 0.38), "satin_inox", bevel=0.016, seg=2)
    col_foot = H.box("__ColFoot", (0.0, -0.955, 0.74), (0.82, 0.072, 0.48), "bed_enamel_green", bevel=0.016, seg=2)
    colliders = [col_mattress, col_rail, col_foot]

    if lived_bed2:
        blanket_kind = "blanket_blue"
        # Authentic "patient just kicked back the blanket & climbed out" pose (OBS101C):
        # True horizontal cloth compression (+16% excess fabric buckled into 3D S-arches along the
        # left rail & upper-chest diagonal) + 4 soft fold-mound formers + crisp cotton bending=0.16
        # -> collapses under real gravity into deep, sharp-crested, asymmetric lived-in cloth folds
        # with ZERO metal penetration and natural free-hanging foot-left & +X overhangs!
        f1 = H.cyl("__FoldRidge1", (-0.33, 0.24, 0.708), (0.22, -0.28, 0.703), 0.038, "cotton_sheet", seg=14)
        f2 = H.cyl("__FoldRidge2", (-0.34, -0.08, 0.707), (-0.04, -0.66, 0.701), 0.036, "cotton_sheet", seg=14)
        f3 = H.cyl("__FoldRidge3", (-0.31, 0.38, 0.712), (0.08, 0.14, 0.705), 0.044, "cotton_sheet", seg=14)
        f4 = H.cyl("__FoldRidge4", (-0.06, -0.40, 0.702), (0.34, -0.78, 0.699), 0.028, "cotton_sheet", seg=12)
        colliders.extend([f1, f2, f3, f4])

        byaw = -0.105
        bca, bsa = math.cos(byaw), math.sin(byaw)

        def blanket_init(u, v):
            # Generous width (1.02m) balanced around mattress center so foot-left drops ~10cm & +X drops ~12cm
            lx = -0.470 + u * 1.020
            ly = (v - 0.5) * 1.34

            # Horizontal compression toward left-rail / chest side (simulates hand pushing blanket aside!)
            # Pulling outer u slightly inward + pinching diagonally creates REAL excess cloth arc-length
            # that buckles into sharp, tactile S-creases instead of flat waves!
            left_gather = ((1.0 - u) ** 1.65) * (0.35 + 0.65 * math.sin(v * math.pi))
            peel = max(0.0, (u - 0.36) / 0.64) * max(0.0, (v - 0.56) / 0.44)
            # Compress cloth toward diagonal crease line (u*0.7 + v*0.6 = 0.65)
            diag_t = u * 0.72 + v * 0.64 - 0.66
            pinch_x = -0.055 * math.tanh(diag_t * 5.5) * math.exp(-((diag_t / 0.24) ** 2)) * (1.0 - 0.35 * u)
            pinch_y = -0.045 * math.tanh(diag_t * 5.5) * math.exp(-((diag_t / 0.24) ** 2))

            lx_p = lx + 0.055 * left_gather + pinch_x - 0.11 * (peel ** 1.3)
            ly_p = ly + pinch_y - 0.13 * (peel ** 1.25)

            wx = 0.012 + lx_p * bca - ly_p * bsa
            wy = -0.22 + lx_p * bsa + ly_p * bca

            # Keep cloth clear of the actual rail span (y in [-0.55, +0.55]) while foot-left (y < -0.56) drapes freely!
            in_rail = max(0.0, min(1.0, (wy + 0.57) / 0.07)) * max(0.0, min(1.0, (0.57 - wy) / 0.07))
            rail_push = max(0.0, (-0.376 - wx)) * in_rail
            wx = wx + rail_push

            # Deep asymmetric 3D buckling arches matching the compressed excess cloth (ZERO uniform grid!)
            # 1. Sharp gathered rumples along left rail side (u near 0, mid-to-upper bed)
            rail_pucker = (
                0.068 * math.exp(-(((u - 0.09) / 0.09) ** 2)) * (0.55 + 0.45 * math.cos(v * 14.5 + 0.4))
                + 0.052 * math.exp(-(((u - 0.22) / 0.11) ** 2)) * (0.50 + 0.50 * math.sin(v * 11.2 - 1.1))
            ) * max(0.0, min(1.0, (v - 0.08) / 0.25))
            # 2. Primary diagonal crease ridges radiating from bunched left hip toward right-foot & right-chest
            d1 = u * 0.76 + v * 0.65 - 0.68
            d2 = u * 0.85 - v * 0.52 - 0.08
            d3 = u * 0.60 - v * 0.80 + 0.14
            creases = (
                0.054 * math.exp(-((d1 / 0.065) ** 2)) * (1.0 - 0.35 * u)
                + 0.042 * math.exp(-((d2 / 0.058) ** 2)) * (0.45 + 0.55 * v)
                + 0.036 * math.exp(-((d3 / 0.062) ** 2)) * (1.0 - 0.4 * v)
            )
            # 3. Turned-back upper corner rumple & foot kick crease
            peel_lift = 0.064 * (peel ** 1.1)
            foot_kick = 0.032 * math.exp(-(((u - 0.18) / 0.14) ** 2 + ((v - 0.16) / 0.12) ** 2))

            wz = 0.758 + rail_pucker + creases + peel_lift + foot_kick + 0.042 * min(1.0, rail_push / 0.08)
            return (wx, wy, wz)

        nx, ny, frames, bend, tension, fric, self_col = 40, 46, 30, 0.16, 13.5, 44.0, True
    elif caregiver_bed3:
        blanket_kind = "blanket_bed4"
        # Folded-back caregiver blanket at lower 58% of bed with thick hand-folded double cuff & soft drape
        f_cuff = H.cyl("__FoldCuff3", (-0.34, -0.02, 0.706), (0.34, -0.06, 0.705), 0.030, "cotton_sheet", seg=14)
        f_diag = H.cyl("__FoldDiag3", (-0.28, -0.26, 0.700), (0.24, -0.58, 0.699), 0.020, "cotton_sheet", seg=12)
        colliders.extend([f_cuff, f_diag])

        def blanket_init(u, v):
            lx = -0.435 + u * 0.940
            ly = -0.905 + v * 0.98
            in_rail = max(0.0, min(1.0, (ly + 0.57) / 0.08)) * max(0.0, min(1.0, (0.57 - ly) / 0.08))
            rail_push = max(0.0, (-0.378 - lx)) * in_rail
            wx = lx + rail_push
            cuff = 0.044 * math.exp(-((v - 0.88) / 0.095) ** 2) * (0.78 + 0.22 * math.cos(u * 3.8 + 0.6))
            slack = 0.014 * math.exp(-(((u * 0.7 + v * 0.5 - 0.65) / 0.18) ** 2))
            return (wx, ly, 0.760 + cuff + slack + 0.036 * min(1.0, rail_push / 0.08))

        nx, ny, frames, bend, tension, fric, self_col = 34, 38, 26, 0.52, 19.0, 46.0, True
    else:
        blanket_kind = "blanket_jade"
        # Bed 1: crisp shift-ready hospital blanket tucked neatly beside the rail (zero flipped edge!)
        # with soft folded upper cuff and gentle organic cloth drape down the open +X & foot-left sides
        f_cuff1 = H.cyl("__FoldCuff1", (-0.35, 0.35, 0.704), (0.35, 0.34, 0.704), 0.022, "cotton_sheet", seg=14)
        colliders.append(f_cuff1)

        def blanket_init(u, v):
            lx = -0.386 + u * 0.896
            ly = -0.21 + (v - 0.5) * 1.28
            # Gently widen only at the foot-left corner (y < -0.58) so the lower corner drapes softly over the mattress
            foot_open = max(0.0, min(1.0, (-0.58 - ly) / 0.14))
            wx = lx - 0.045 * ((1.0 - u) ** 2) * foot_open
            cuff = 0.026 * math.exp(-((v - 0.93) / 0.075) ** 2) * (0.86 + 0.14 * math.sin(u * 3.6 + 0.4))
            soft_drape = 0.012 * math.exp(-(((u * 0.65 - v * 0.55 - 0.08) / 0.22) ** 2))
            return (wx, ly, 0.742 + cuff + soft_drape)

        nx, ny, frames, bend, tension, fric, self_col = 36, 42, 26, 0.58, 22.0, 48.0, False

    blanket = W.create_cloth_grid("DrapedBlanket", nx, ny, blanket_init, blanket_kind, pin_fn=None)
    W.simulate_cloth_drape(
        blanket,
        colliders,
        frames=frames,
        mass=0.56,
        tension=tension,
        bending=bend,
        air_damping=1.65,
        collision_dist=0.008,
        self_collide=self_col,
        solidify_thickness=0.009,
        subsurf_after=1,
        cleanup_colliders=True,
        quality=8,
        collider_friction=fric,
    )
    # Targeted safety guard ONLY along the actual side-rail span (y in [-0.565, +0.565], z > 0.55),
    # preserving the free-hanging organic drape around the foot-left corner (y < -0.565)!
    for v in blanket.data.vertices:
        if -0.565 < v.co.y < 0.565 and v.co.z > 0.55 and v.co.x < -0.394:
            v.co.x = -0.394
    blanket.data.update()
    objs.append(blanket)
    return objs


def build_ward_bed():
    return _build_ward_bed_common(variant="neat")


def build_ward_bed_lived():
    return _build_ward_bed_common(variant="lived")


def build_ward_bed_caregiver():
    return _build_ward_bed_common(variant="caregiver")


def build_curtain_assembly():
    """AAA hospital ceiling privacy curtain track + ceiling hangers + wheeled chrome glider hooks +
    HIGH-RESOLUTION Blender Cloth-Simulated pleated privacy curtain (2.38 m wide x 1.92 m tall).
    Preserves EXACT part names 'CurtainTrack' & 'CurtainCloth' and exact origin (X=0, Z=0)!"""
    track_objs = []
    w = 2.38
    ch = 1.92

    # Extruded anodized aluminum I-track rail + recessed glider channel + upper flange + end bumpers + screws
    track_objs.append(H.box("TrackRailMain", (w * 0.5, 0, 0.080), (w + 0.10, 0.026, 0.028), "satin_inox", bevel=0.0035, seg=2))
    track_objs.append(H.box("TrackRailTopFlange", (w * 0.5, 0, 0.095), (w + 0.10, 0.036, 0.006), "satin_inox", bevel=0.0015))
    track_objs.append(H.box("TrackRailSlot", (w * 0.5, 0, 0.064), (w + 0.08, 0.010, 0.008), "steel_dark", bevel=0.0))
    track_objs.append(H.box("TrackRailLip", (w * 0.5, 0, 0.062), (w + 0.10, 0.038, 0.009), "satin_inox", bevel=0.0025, seg=2))
    for ex in (-0.05, w + 0.05):
        track_objs.append(H.box(f"TrackEndCap_{ex:.2f}", (ex, 0, 0.076), (0.022, 0.040, 0.038), "plastic_black", bevel=0.003, seg=2))
        track_objs.append(H.cyl(f"TrackEndBolt_{ex:.2f}", (ex, -0.022, 0.078), (ex, 0.022, 0.078), 0.004, "satin_inox", seg=8))

    # 3 Ceiling suspension rods + turnbuckle adjustment sleeves + bolted ceiling rosettes (3 screws each)
    for hx in (0.06, w * 0.5, w - 0.06):
        track_objs.append(H.cyl(f"TrackHanger_{hx:.2f}", (hx, 0, 0.092), (hx, 0, 0.86), 0.0085, "satin_inox", seg=16))
        track_objs.append(H.box(f"TrackClamp_{hx:.2f}", (hx, 0, 0.098), (0.032, 0.040, 0.024), "satin_inox", bevel=0.003))
        track_objs.append(H.cyl(f"TrackClampNut_{hx:.2f}", (hx, 0, 0.110), (hx, 0, 0.128), 0.013, "satin_inox", seg=6, bevel=0.0015))
        track_objs.append(H.cyl(f"TrackTurnbuckle_{hx:.2f}", (hx, 0, 0.44), (hx, 0, 0.50), 0.0135, "satin_inox", seg=6, bevel=0.0015))
        track_objs.append(H.cyl(f"CeilingFlange_{hx:.2f}", (hx, 0, 0.842), (hx, 0, 0.866), 0.042, "satin_inox", seg=24, bevel=0.003))
        for si in range(3):
            sa = si * math.tau / 3.0
            track_objs.append(H.cyl(f"FlangeScrew_{hx:.2f}_{si}",
                                    (hx + math.cos(sa) * 0.028, math.sin(sa) * 0.028, 0.836),
                                    (hx + math.cos(sa) * 0.028, math.sin(sa) * 0.028, 0.846), 0.0035, "steel_dark", seg=8))

    # 15 detailed twin-wheel nylon glider carriers, brass axles & smooth 3D chrome S-hooks aligned to all 15 grommets!
    n_hooks = 15
    hook_xs = [0.024 + (w - 0.048) * k / float(n_hooks - 1) for k in range(n_hooks)]
    for k, gx in enumerate(hook_xs):
        track_objs.append(H.box(f"GliderBody_{k}", (gx, 0, 0.056), (0.018, 0.018, 0.016), "plastic_ivory", bevel=0.0025))
        for side in (-1, 1):
            track_objs.append(H.cyl(f"GliderWheel_{k}_{side}", (gx - 0.004, side * 0.009, 0.062),
                                    (gx + 0.004, side * 0.009, 0.062), 0.0065, "plastic_ivory", seg=12))
        track_objs.append(H.cyl(f"GliderAxle_{k}", (gx, -0.013, 0.062), (gx, 0.013, 0.062), 0.0024, "brass", seg=8))
        track_objs.append(H.pipe(f"Hook_{k}", [
            (gx, 0.0, 0.052), (gx, 0.0075, 0.032), (gx, 0.0085, 0.006), (gx, 0.0, -0.014), (gx, -0.0075, -0.008)
        ], 0.0032, "satin_inox", res=6))

    # HIGH-RESOLUTION CLOTH SIMULATION FOR AAA PRIVACY CURTAIN DRAPERY!
    # 128 x 44 mesh -> silky multi-frequency pleats, organic hanging folds, reinforced header & weighted rolled bottom hem!
    nx, ny = 128, 44
    n_spans = n_hooks - 1

    def curtain_init(u, v):
        x = 0.024 + u * (w - 0.048)
        s = u * n_spans
        bay_mod = 0.84 + 0.26 * math.sin(u * 6.8 + 0.6)
        header_pinch = math.sin(s * math.pi)
        amp_top = 0.026 * bay_mod
        amp_body = 0.060 * bay_mod
        amp = amp_top + (amp_body - amp_top) * (v ** 0.72)
        # Primary drapery pleats + secondary fabric wave ripples + weighted lower hem roll
        secondary = 0.011 * math.cos(u * 21.0 - v * 2.6) * (v ** 1.05) + 0.0042 * math.sin(u * 53.0 + v * 4.0) * (v ** 1.3)
        hem_roll = 0.0048 * math.exp(-((v - 0.975) / 0.016) ** 2)
        y = header_pinch * amp + secondary + hem_roll
        z = -v * ch + 0.008 * (v ** 2.2) * math.sin(u * 14.0 + 0.4)
        return (x, y, z)

    pin_fn = lambda u, v: (v < 0.028)
    cloth = W.create_cloth_grid("CurtainFabric", nx, ny, curtain_init, "curtain_ward", pin_fn=pin_fn)
    W.simulate_cloth_drape(
        cloth,
        collider_objs=[],
        frames=24,
        mass=0.36,
        tension=26.0,
        bending=0.42,
        air_damping=2.0,
        solidify_thickness=0.0,  # Two-sided CTCC/HospitalCurtain shader with backface lighting & translucency!
        wind_strength=1.9,
        wind_dir=(0.14, 0.96, -0.07),
    )
    # 2-piece lathed brass grommet eyelet rings embedded cleanly in the header tape at all 15 hook positions
    cloth_parts = [cloth]
    for k, gx in enumerate(hook_xs):
        cloth_parts.append(H.lathe(f"GrommetRing_{k}", [
            (0.0068, -0.0062), (0.0115, -0.0062), (0.0122, -0.0035), (0.0095, -0.0015),
            (0.0095, 0.0015), (0.0122, 0.0035), (0.0115, 0.0062), (0.0068, 0.0062),
        ], (gx, 0.0, -0.014), "brass", seg=20, rot=(math.pi * 0.5, 0.0, 0.0)))
    return {"CurtainTrack": track_objs, "CurtainCloth": cloth_parts}


def _make_contoured_slipper_hero(prefix: str, loc, yaw: float, scale: float = 1.0, mirror: float = 1.0):
    """High-detail Vietnamese ivory-yellow honeycomb EVA rubber slipper (dép tổ ong)."""
    parts = []
    ca, sa = math.cos(yaw), math.sin(yaw)

    def xform(lx, ly, lz):
        sx = lx * mirror * scale
        sy = ly * scale
        sz = lz * scale
        return (loc[0] + sx * ca - sy * sa, loc[1] + sx * sa + sy * ca, loc[2] + sz)

    # 1. Contoured anatomical sole
    outline = [
        (-0.033, -0.118), (-0.038, -0.072), (-0.032, -0.018),
        (-0.043,  0.042), (-0.041,  0.095), (-0.018,  0.122),
        ( 0.016,  0.123), ( 0.039,  0.098), ( 0.044,  0.045),
        ( 0.036, -0.018), ( 0.036, -0.075), ( 0.029, -0.118),
        ( 0.000, -0.126),
    ]
    bm = bmesh.new()
    bot_v, top_v = [], []
    for lx, ly in outline:
        lift = 0.007 if ly > 0.088 else (0.003 if ly < -0.10 else 0.0)
        bot_v.append(bm.verts.new(xform(lx, ly, lift)))
        top_v.append(bm.verts.new(xform(lx * 0.95, ly * 0.98, 0.016 + lift)))
    n = len(outline)
    bm.faces.new(bot_v[::-1])
    bm.faces.new(top_v)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bot_v[i], bot_v[j], top_v[j], top_v[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{prefix}Sole_mesh")
    bm.to_mesh(mesh)
    bm.free()
    sole = bpy.data.objects.new(f"{prefix}Sole", mesh)
    bpy.context.collection.objects.link(sole)
    b = sole.modifiers.new("Bevel", "BEVEL")
    b.width = 0.0035 * scale
    b.segments = 2
    b.limit_method = "ANGLE"
    sole = C.finalize_mesh(sole, f"{prefix}Sole", "Black", smooth_angle=52.0)
    H.set_kind(sole, "slipper_honey")
    parts.append(sole)

    # 2. Hollow arched molded upper vamp strap
    bm2 = bmesh.new()
    y_stations = (-0.022, -0.002, 0.022, 0.046, 0.066)
    rings_out, rings_in = [], []
    arch_steps = 11
    for yi, ly in enumerate(y_stations):
        width_scale = 0.94 + 0.10 * math.sin((yi / 4.0) * math.pi)
        arch_h = 0.046 - yi * 0.0022
        half_w = 0.041 * width_scale
        ro, ri = [], []
        for k in range(arch_steps):
            ang = (k / float(arch_steps - 1)) * math.pi
            cx = -math.cos(ang) * half_w
            cz = 0.013 + math.sin(ang) * arch_h
            ix = -math.cos(ang) * (half_w - 0.0065)
            iz = 0.013 + max(0.0, math.sin(ang) * (arch_h - 0.0065))
            ro.append(bm2.verts.new(xform(cx, ly, cz)))
            ri.append(bm2.verts.new(xform(ix, ly, iz)))
        rings_out.append(ro)
        rings_in.append(ri)
    for yi in range(len(y_stations) - 1):
        for k in range(arch_steps - 1):
            bm2.faces.new((rings_out[yi][k], rings_out[yi][k + 1], rings_out[yi + 1][k + 1], rings_out[yi + 1][k]))
            bm2.faces.new((rings_in[yi + 1][k], rings_in[yi + 1][k + 1], rings_in[yi][k + 1], rings_in[yi][k]))
    for k in range(arch_steps - 1):
        bm2.faces.new((rings_out[0][k + 1], rings_out[0][k], rings_in[0][k], rings_in[0][k + 1]))
        bm2.faces.new((rings_out[-1][k], rings_out[-1][k + 1], rings_in[-1][k + 1], rings_in[-1][k]))
    bmesh.ops.recalc_face_normals(bm2, faces=bm2.faces)
    mesh2 = bpy.data.meshes.new(f"{prefix}Vamp_mesh")
    bm2.to_mesh(mesh2)
    bm2.free()
    vamp = bpy.data.objects.new(f"{prefix}Vamp", mesh2)
    bpy.context.collection.objects.link(vamp)
    vamp = C.finalize_mesh(vamp, f"{prefix}Vamp", "Black", smooth_angle=52.0)
    H.set_kind(vamp, "slipper_honey")
    parts.append(vamp)

    # 3. Signature recessed honeycomb ventilation dots along strap arch
    for hy in (-0.006, 0.018, 0.042):
        for hx in (-0.018, 0.0, 0.018):
            r_frac = abs(hx) / 0.043
            hz = 0.013 + math.sqrt(max(0.05, 1.0 - r_frac * r_frac)) * 0.044
            parts.append(H.cyl(f"{prefix}Dot_{hy:.3f}_{hx:.3f}",
                               xform(hx, hy, hz - 0.002), xform(hx, hy, hz + 0.0018),
                               0.0038 * scale, "rubber", seg=8))
    return parts


def build_bed4_traces_working():
    """Physical trace cluster for OBS101A inside Bed 4 alcove (Layer B):
    MUST preserve exact child names: 'Bed4CottonTrace', 'Bed4RubberTrace', 'Bed4ContactTrace'!
    Uses real Blender Cloth Simulation on the hastily folded pediatric blanket & draw-sheet."""
    # Temporary floor + soft fold cushion collider so cloth drapes with genuine creases onto floor
    col_floor = H.box("__TraceFloor", (0, 0, -0.02), (1.4, 1.4, 0.04), "cotton_sheet", bevel=0.0)
    col_core = H.box("__TraceCore", (-0.12, 0.04, 0.022), (0.42, 0.30, 0.042), "blanket_bed4", bevel=0.018, seg=3)

    # Lower hastily folded sage hospital blanket simulated over soft folded core
    def lower_init(u, v):
        x = -0.12 + (u - 0.5) * 0.56
        y = 0.04 + (v - 0.5) * 0.42
        ripple = 0.008 * math.sin(u * 12.0 + v * 7.0)
        return (x, y, 0.052 + ripple)

    b1 = W.create_cloth_grid("FoldedBlanketBase", 22, 18, lower_init, "blanket_bed4")
    W.simulate_cloth_drape(
        b1, [col_floor, col_core], frames=20, mass=0.45, tension=14.0, bending=0.45,
        collision_dist=0.006, solidify_thickness=0.014, cleanup_colliders=False,
    )

    # Upper tucked cloth flap draped softly over lower blanket (warm toned cotton, soft rounded edges!)
    def upper_init(u, v):
        lx = (u - 0.5) * 0.38
        ly = (v - 0.5) * 0.28
        ca, sa = math.cos(0.18), math.sin(0.18)
        wx = -0.10 + lx * ca - ly * sa
        wy = 0.05 + lx * sa + ly * ca
        dome = 0.016 * math.sin(u * math.pi) * math.sin(v * math.pi)
        return (wx, wy, 0.080 + dome + 0.005 * math.cos(u * 8.0 - v * 7.0))

    b2 = W.create_cloth_grid("FoldedBlanketTop", 22, 18, upper_init, "towel_terry")
    W.simulate_cloth_drape(
        b2, [col_floor, col_core, b1], frames=24, mass=0.42, tension=18.0, bending=0.75,
        collision_dist=0.006, solidify_thickness=0.010, cleanup_colliders=False,
    )

    # Clean up temporary floor/core colliders
    bpy.data.objects.remove(col_floor, do_unlink=True)
    bpy.data.objects.remove(col_core, do_unlink=True)

    # Child-sized contoured honeycomb slippers beside folded blanket
    slippers = []
    slippers.extend(_make_contoured_slipper_hero("SmallL_", (0.23, -0.05, 0.0), yaw=0.26, scale=0.76, mirror=1.0))
    slippers.extend(_make_contoured_slipper_hero("SmallR_", (0.35, 0.03, 0.0), yaw=-0.32, scale=0.76, mirror=-1.0))

    # Subtle physical crumpled cotton tissue / corner pad anchor for Bed4ContactTrace (keeps non-empty part!)
    pad = H.box("Bed4FloorCrumple", (-0.11, 0.04, 0.004), (0.38, 0.26, 0.008), "blanket_bed4", bevel=0.003)

    return {
        "Bed4CottonTrace": [b1, b2],
        "Bed4RubberTrace": slippers,
        "Bed4ContactTrace": [pad],
    }


def export_curtain(render=False):
    W.export_ward_asset(
        "CTCC_ENV_CurtainAssembly",
        build_curtain_assembly,
        {"LOC03_Curtain": {"res": 2048, "bake_r": True}},
        make_lods=False,
        separate_parts=True,
        cam_dir=(1.05, -2.05, 0.30),
        render=render,
        ao_samples=12,
    )


def export_beds_only(render=False):
    W.export_ward_asset(
        "CTCC_PROP_WardBed",
        build_ward_bed,
        {"LOC03_WardBed": {"res": 2048, "bake_r": True}},
        make_lods=True,
        cam_dir=(1.45, -1.55, 0.92),
        render=render,
        ao_samples=12,
    )
    W.export_ward_asset(
        "CTCC_LOC03_WardBedLived",
        build_ward_bed_lived,
        {"LOC03_WardBedLived": {"res": 2048, "bake_r": True}},
        make_lods=True,
        cam_dir=(1.45, -1.55, 0.92),
        render=render,
        ao_samples=12,
    )
    W.export_ward_asset(
        "CTCC_LOC03_WardBedCaregiver",
        build_ward_bed_caregiver,
        {"LOC03_WardBedCaregiver": {"res": 2048, "bake_r": True}},
        make_lods=True,
        cam_dir=(1.45, -1.55, 0.92),
        render=render,
        ao_samples=12,
    )


def run_all():
    export_beds_only(render=False)
    export_curtain(render=False)
    W.export_ward_asset(
        "CTCC_PROP_Bed4TracesWorking",
        build_bed4_traces_working,
        {"LOC03_Bed4Trace": {"res": 1024, "bake_r": False}},
        make_lods=False,
        separate_parts=True,
        cam_dir=(0.95, -1.35, 0.95),
        render=False,
        ao_samples=10,
    )


if __name__ == "__main__":
    run_all()
