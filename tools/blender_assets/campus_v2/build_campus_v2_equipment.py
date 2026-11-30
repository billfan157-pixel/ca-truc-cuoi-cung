"""Campus V2.0 — Hero Medical, Morgue, X-Ray, Clinic, Admin, Archive & Logistics Equipment Kit.

Builds & Cycles-bakes 12 museum-grade Vietnamese 1987-2005 hospital equipment assets (B 2005 <-> R 2012):
  1. CTCC_PROP_HospitalWheelchair   -> CAMPUS2_Wheelchair     (true chrome/vinyl folding wheelchair for AN05/CH05)
  2. CTCC_PROP_MorgueColdBank       -> B1_MorgueColdBank      (6-bay 3x2 brushed stainless morgue body bank, LOC10)
  3. CTCC_PROP_AutopsyTable         -> B1_AutopsyTable        (stainless prep/autopsy table w/ sink & tap, LOC10)
  4. CTCC_PROP_XRayMachine          -> CAMPUS2_XRayMachine    (floor-rail X-ray column, bucky table & lead shield, K-D)
  5. CTCC_PROP_CrashCart            -> CAMPUS2_CrashCart      (5-drawer red ER cart + biphasic defibrillator, K-D)
  6. CTCC_PROP_OutpatientExamSet    -> CAMPUS2_ExamSet        (separate_parts: ExamCouch, StepStool, PrivacyScreen)
  7. CTCC_PROP_PharmacyCounter      -> CAMPUS2_Pharmacy       (3.6m glazed teller counter & stocked medicine shelves, K-B)
  8. CTCC_PROP_LabBenchSet          -> CAMPUS2_LabBench       (tiled clinical lab bench w/ microscope, centrifuge & racks)
  9. CTCC_PROP_AdminOfficeSet       -> UPPER_AdminSet         (separate_parts: GlassBookcase, GuestSofaSet, SteelSafe, FilingCabinet)
 10. CTCC_PROP_ArchiveEquipment     -> UPPER_ArchiveEquip     (separate_parts: ArchiveLectern, RadioDeskSet, BlueprintTable, PipeValvePanel)
 11. CTCC_PROP_LogisticsMachinery   -> CAMPUS2_Logistics      (separate_parts: SteamBoiler, BackupGenerator, IndustrialWasher, KitchenSteamKettle)
 12. CTCC_PROP_BriefingPodium       -> CAMPUS2_Briefing       (separate_parts: Podium, MeetingRowBench, BannerFrame)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_campus_v2_equipment.py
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
import hero_lib as H  # noqa: E402


# ======================================================================================
# 1. TRUE 1990s VIETNAMESE HOSPITAL CHROME FOLDING WHEELCHAIR (replaces fake trolley!)
# ======================================================================================

def build_hospital_wheelchair():
    """Authentic 1990s Vietnamese tubular chrome + dark teal-green vinyl folding wheelchair.
    Footprint: W=0.66m (X), D=0.96m (Y, front=-Y), H=0.92m, resting cleanly on Z=0."""
    objs = []
    # Main side tubular chrome frames + push handles + padded armrests
    for side in (-1.0, 1.0):
        sx = side * 0.24
        # Rear upright + push handle curving back (+Y)
        objs.append(H.pipe(f"FrameRear_{side:+.0f}", [
            (sx, 0.24, 0.26), (sx, 0.24, 0.88), (sx, 0.36, 0.90), (sx, 0.44, 0.89)
        ], 0.013, "ext_moto_chrome", res=4))
        # Black ribbed rubber push grip
        objs.append(H.cyl(f"Grip_{side:+.0f}", (sx, 0.34, 0.895), (sx, 0.45, 0.888), 0.018, "rubber", seg=10))
        # Seat rail & front leg curving down to front caster fork (-Y)
        objs.append(H.pipe(f"FrameLow_{side:+.0f}", [
            (sx, 0.24, 0.48), (sx, -0.22, 0.48), (sx, -0.28, 0.42), (sx, -0.28, 0.14)
        ], 0.013, "ext_moto_chrome", res=4))
        objs.append(H.pipe(f"FrameBot_{side:+.0f}", [
            (sx, 0.24, 0.26), (sx, -0.28, 0.26)
        ], 0.012, "ext_moto_chrome", res=3))
        # Armrest loop & padded vinyl arm cushion
        objs.append(H.pipe(f"ArmLoop_{side:+.0f}", [
            (sx, 0.23, 0.68), (sx, -0.18, 0.68), (sx, -0.22, 0.62), (sx, -0.22, 0.48)
        ], 0.011, "ext_moto_chrome", res=3))
        objs.append(H.box(f"ArmPad_{side:+.0f}", (sx, 0.02, 0.705), (0.048, 0.34, 0.028), "clinic_teal_vinyl", bevel=0.008))
        # Side stainless skirt guard panel
        objs.append(H.box(f"Skirt_{side:+.0f}", (sx * 1.03, 0.04, 0.58), (0.012, 0.38, 0.18), "inox_brushed", bevel=0.003))
        # Footrest hanger + flip-up black textured footplate
        objs.append(H.pipe(f"FootHang_{side:+.0f}", [
            (sx, -0.28, 0.36), (sx * 0.90, -0.44, 0.14)
        ], 0.011, "ext_moto_chrome", res=3))
        objs.append(H.box(f"FootPlate_{side:+.0f}", (side * 0.13, -0.46, 0.12), (0.16, 0.14, 0.016), "plastic_black", bevel=0.004))

        # Large 24-inch Rear Wheel (radius 0.305m, centered at Y=0.20, Z=0.305)
        wx = side * 0.305
        # Solid rubber tire torus (lathe rotated 90 deg around Y)
        tire_prof = []
        rm, rt = 0.290, 0.018
        for k in range(13):
            a = k * math.tau / 12.0
            tire_prof.append((rm + math.cos(a) * rt, math.sin(a) * 0.016))
        objs.append(H.lathe(f"RearTire_{side:+.0f}", tire_prof, (wx, 0.20, 0.305), "rubber", seg=28, rot=(0, math.radians(90), 0)))
        # Inner steel rim + outer chrome push handrim!
        rim_prof = [(0.264, -0.010), (0.278, -0.010), (0.278, 0.010), (0.264, 0.010), (0.264, -0.010)]
        objs.append(H.lathe(f"RearRim_{side:+.0f}", rim_prof, (wx, 0.20, 0.305), "ext_moto_chrome", seg=24, rot=(0, math.radians(90), 0)))
        push_prof = [(0.228, -0.007), (0.242, -0.007), (0.242, 0.007), (0.228, 0.007), (0.228, -0.007)]
        objs.append(H.lathe(f"PushRim_{side:+.0f}", push_prof, (wx + side * 0.024, 0.20, 0.305), "ext_moto_chrome", seg=24, rot=(0, math.radians(90), 0)))
        # Wheel hub + 12 radial wire spokes
        objs.append(H.cyl(f"Hub_{side:+.0f}", (wx - side * 0.035, 0.20, 0.305), (wx + side * 0.025, 0.20, 0.305), 0.024, "inox_brushed", seg=12))
        for sp in range(12):
            ang = sp * math.tau / 12.0
            ey = 0.20 + math.cos(ang) * 0.268
            ez = 0.305 + math.sin(ang) * 0.268
            objs.append(H.cyl(f"Spoke_{side:+.0f}_{sp}", (wx, 0.20, 0.305), (wx, ey, ez), 0.0032, "inox_brushed", seg=4))

        # Front 7-inch swivel caster wheel (radius 0.085m, centered at Y=-0.30, Z=0.085)
        objs.append(H.box(f"CasterFork_{side:+.0f}", (sx, -0.29, 0.125), (0.042, 0.048, 0.085), "inox_brushed", bevel=0.003))
        objs.append(H.cyl(f"FrontWheel_{side:+.0f}", (sx - 0.014, -0.30, 0.085), (sx + 0.014, -0.30, 0.085), 0.085, "rubber", seg=18))
        objs.append(H.cyl(f"FrontHub_{side:+.0f}", (sx - 0.017, -0.30, 0.085), (sx + 0.017, -0.30, 0.085), 0.042, "inox_brushed", seg=12))

    # Folding X-crossbrace under seat
    objs.append(H.cyl("CrossA", (-0.23, 0.02, 0.27), (0.23, 0.02, 0.46), 0.010, "ext_moto_chrome", seg=8))
    objs.append(H.cyl("CrossB", (0.23, 0.02, 0.27), (-0.23, 0.02, 0.46), 0.010, "ext_moto_chrome", seg=8))
    # Contoured hospital teal-green vinyl sling seat + padded backrest w/ rear chart pocket
    objs.append(H.box("VinylSeat", (0.0, 0.01, 0.49), (0.45, 0.44, 0.036), "clinic_teal_vinyl", bevel=0.010))
    objs.append(H.box("VinylBack", (0.0, 0.235, 0.69), (0.45, 0.034, 0.38), "clinic_teal_vinyl", bevel=0.010))
    objs.append(H.box("BackPocket", (0.0, 0.258, 0.65), (0.34, 0.016, 0.24), "clinic_teal_vinyl", bevel=0.005))
    objs.append(H.box("CalfStrap", (0.0, -0.34, 0.22), (0.42, 0.012, 0.075), "plastic_black", bevel=0.003))
    return objs


# ======================================================================================
# 2. MORGUE 6-BAY STAINLESS REFRIGERATED BODY STORAGE BANK (LOC10)
# ======================================================================================

def build_morgue_cold_bank():
    """2.60m wide x 2.15m deep x 2.22m tall brushed 304 stainless steel 6-compartment (3x2)
    hospital morgue cold storage cabinet w/ heavy lever latches, thermometer dials & condenser hood."""
    objs = []
    # Main insulated stainless steel box cabinet + top refrigeration condenser shroud
    objs.append(H.box("ColdBankBody", (0.0, 0.0, 1.00), (2.56, 2.08, 1.96), "inox_brushed", bevel=0.012))
    objs.append(H.box("ColdBankPlinth", (0.0, 0.0, 0.05), (2.60, 2.12, 0.10), "b1_corroded_steel", bevel=0.008))
    objs.append(H.box("CondenserHood", (0.0, 0.18, 2.11), (2.42, 1.66, 0.28), "ind_olive_machinery", bevel=0.010))
    # Front louvered vent slits on top condenser hood
    for i in range(6):
        vx = -0.95 + i * 0.38
        objs.append(H.box(f"HoodVent_{i}", (vx, -0.66, 2.11), (0.28, 0.03, 0.18), "plastic_black", bevel=0.003))
    # 6 insulated morgue compartment doors (3 columns x 2 rows) on front face (-Y = -1.04)
    col_xs = (-0.80, 0.0, 0.80)
    row_zs = (0.58, 1.44)
    for r_idx, rz in enumerate(row_zs):
        for c_idx, cx in enumerate(col_xs):
            tag = f"R{r_idx}C{c_idx}"
            # Rubber perimeter gasket + thick beveled stainless cold door
            objs.append(H.box(f"Gasket_{tag}", (cx, -1.055, rz), (0.74, 0.035, 0.78), "rubber", bevel=0.004))
            objs.append(H.box(f"Door_{tag}", (cx, -1.095, rz), (0.71, 0.065, 0.75), "inox_brushed", bevel=0.010))
            # Heavy chrome compression cam-latch lever handle (right side) & 2 strap hinges (left side)
            objs.append(H.box(f"LatchBase_{tag}", (cx + 0.26, -1.135, rz), (0.065, 0.035, 0.18), "ext_moto_chrome", bevel=0.005))
            objs.append(H.cyl(f"LatchHandle_{tag}", (cx + 0.26, -1.16, rz + 0.04), (cx + 0.26, -1.19, rz - 0.12), 0.015, "ext_moto_chrome", seg=8))
            for hz in (rz - 0.22, rz + 0.22):
                objs.append(H.box(f"Hinge_{tag}_{hz:.2f}", (cx - 0.31, -1.13, hz), (0.085, 0.04, 0.055), "ext_moto_chrome", bevel=0.004))
            # Brass compartment number card holder frame at top center of each door
            objs.append(H.box(f"CardHolder_{tag}", (cx, -1.132, rz + 0.22), (0.14, 0.012, 0.085), "brass", bevel=0.003))
            objs.append(H.box(f"CardPaper_{tag}", (cx, -1.139, rz + 0.22), (0.11, 0.004, 0.060), "paper", bevel=0.0))
    # Analog temperature dial gauge & red indicator light on upper header bar
    objs.append(H.cyl("TempDial", (-0.98, -1.04, 1.91), (-0.98, -1.09, 1.91), 0.055, "brass", seg=16))
    objs.append(H.cyl("TempFace", (-0.98, -1.088, 1.91), (-0.98, -1.095, 1.91), 0.046, "paper", seg=16))
    objs.append(H.box("PowerBox", (0.98, -1.06, 1.91), (0.18, 0.06, 0.10), "ind_olive_machinery", bevel=0.004))
    return objs


# ======================================================================================
# 3. MORGUE STAINLESS PREP / AUTOPSY TABLE WITH DRAIN & TAP (LOC10)
# ======================================================================================

def build_autopsy_table():
    """2.25m long x 0.84m wide x 0.88m tall medical stainless autopsy/prep table w/ recessed
    perimeter gutter, slatted removable body grid, pedestal base, end rinse sink & gooseneck faucet."""
    objs = []
    # Heavy central stainless pedestal column + wide flanged floor base
    objs.append(H.box("BaseFlange", (0.0, 0.0, 0.03), (0.68, 1.12, 0.06), "inox_brushed", bevel=0.008))
    objs.append(H.box("Pedestal", (0.0, 0.0, 0.42), (0.46, 0.86, 0.74), "inox_brushed", bevel=0.012))
    objs.append(H.box("AccessPanel", (0.235, 0.0, 0.42), (0.014, 0.56, 0.48), "b1_corroded_steel", bevel=0.004))
    # Main stainless table trough deck (Y from -1.12 to +1.12)
    objs.append(H.box("TableFloor", (0.0, 0.0, 0.80), (0.82, 2.22, 0.06), "inox_brushed", bevel=0.008))
    # Raised perimeter rolled drip rim (prevents fluid spill)
    for sx in (-0.39, 0.39):
        objs.append(H.box(f"RimSide_{sx:+.2f}", (sx, 0.0, 0.855), (0.055, 2.24, 0.075), "inox_brushed", bevel=0.012))
    for sy in (-1.09, 1.09):
        objs.append(H.box(f"RimEnd_{sy:+.2f}", (0.0, sy, 0.855), (0.84, 0.055, 0.075), "inox_brushed", bevel=0.012))
    # Perforated removable stainless deck panels + recessed end sink basin at +Y end
    for i in range(4):
        py = -0.82 + i * 0.44
        objs.append(H.box(f"DeckTray_{i}", (0.0, py, 0.845), (0.70, 0.40, 0.018), "inox_brushed", bevel=0.004))
    objs.append(H.box("SinkBasin", (0.0, 0.88, 0.74), (0.64, 0.36, 0.14), "inox_brushed", bevel=0.008))
    objs.append(H.cyl("DrainHole", (0.0, 0.88, 0.76), (0.0, 0.88, 0.815), 0.036, "plastic_black", seg=12))
    # Chrome gooseneck hospital mixing tap + curved spray hose at +Y end
    objs.append(H.pipe("GooseneckTap", [
        (0.0, 1.09, 0.88), (0.0, 1.09, 1.18), (0.0, 1.00, 1.24), (0.0, 0.90, 1.18), (0.0, 0.90, 1.08)
    ], 0.012, "ext_moto_chrome", res=5))
    for kx in (-0.09, 0.09):
        objs.append(H.cyl(f"TapKnob_{kx:+.2f}", (kx, 1.09, 0.89), (kx, 1.09, 0.95), 0.016, "ext_moto_chrome", seg=10))
    return objs


# ======================================================================================
# 4. DIAGNOSTIC X-RAY MACHINE + BUCKY TABLE + LEAD OPERATOR SCREEN (K-D X-Ray Room)
# ======================================================================================

def build_xray_machine():
    """1998 Vietnamese district hospital floor-rail X-ray machine, bucky table & leaded glass
    operator control screen. Footprint: W=2.8m, D=1.9m, H=2.35m."""
    objs = []
    pass_objs = []
    # Floor steel guide track rails (along X)
    for ry in (0.48, 0.76):
        objs.append(H.box(f"TrackRail_{ry:.2f}", (0.0, ry, 0.015), (2.40, 0.045, 0.03), "b1_corroded_steel", bevel=0.004))
    # Vertical counterweighted steel tube stand column (at X=-0.10, Y=0.62)
    objs.append(H.box("ColBase", (-0.10, 0.62, 0.08), (0.42, 0.44, 0.12), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("ColMast", (-0.10, 0.62, 1.22), (0.18, 0.22, 2.24), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("ColRailTrack", (-0.10, 0.50, 1.22), (0.06, 0.03, 2.15), "ext_moto_chrome", bevel=0.003))
    # Sliding carriage + horizontal support arm + cylindrical X-ray tube head + square collimator box
    objs.append(H.box("Carriage", (-0.10, 0.46, 1.72), (0.28, 0.18, 0.34), "enamel_white_clinic", bevel=0.008))
    objs.append(H.cyl("TubeArm", (-0.10, 0.42, 1.72), (-0.10, -0.10, 1.72), 0.042, "ext_moto_chrome", seg=12))
    objs.append(H.cyl("XRayTubeHead", (-0.34, -0.12, 1.72), (0.14, -0.12, 1.72), 0.105, "enamel_white_clinic", seg=18))
    for ex in (-0.34, 0.14):
        objs.append(H.cyl(f"TubeCap_{ex:+.2f}", (ex, -0.12, 1.72), (ex + (0.03 if ex > 0 else -0.03), -0.12, 1.72), 0.095, "plastic_black", seg=16))
    objs.append(H.box("Collimator", (-0.10, -0.12, 1.54), (0.18, 0.18, 0.16), "ind_olive_machinery", bevel=0.008))
    # Curved heavy high-voltage rubber cables drooping from column top to tube head!
    for cx in (-0.28, 0.08):
        objs.append(H.pipe(f"HVCable_{cx:+.2f}", [
            (cx, 0.62, 2.26), (cx, 0.32, 2.02), (cx, 0.05, 1.92), (cx, -0.12, 1.82)
        ], 0.016, "rubber", res=4))
    # Patient Bucky Table underneath tube (2.0m x 0.76m x 0.78m)
    objs.append(H.box("BuckyBase", (0.0, -0.12, 0.36), (1.36, 0.54, 0.72), "enamel_white_clinic", bevel=0.012))
    objs.append(H.box("BuckyTop", (0.0, -0.12, 0.76), (2.04, 0.76, 0.065), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("CassetteTray", (0.0, -0.49, 0.68), (0.48, 0.04, 0.05), "inox_brushed", bevel=0.004))
    # Protective leaded-steel operator screen with thick yellow-green lead-glass window (at X=+1.35)
    objs.append(H.box("ShieldBot", (1.32, -0.15, 0.56), (0.08, 0.96, 1.12), "ind_olive_machinery", bevel=0.008))
    for sy in (-0.61, 0.31):
        objs.append(H.box(f"ShieldPost_{sy:+.2f}", (1.32, sy, 1.00), (0.09, 0.08, 2.00), "ind_olive_machinery", bevel=0.006))
    objs.append(H.box("ShieldTop", (1.32, -0.15, 1.96), (0.09, 0.98, 0.08), "ind_olive_machinery", bevel=0.006))
    pass_objs.append(H.box("LeadGlass", (1.32, -0.15, 1.52), (0.024, 0.82, 0.74), "Glass", bevel=0.0))
    objs.append(H.box("ControlConsole", (1.56, -0.15, 0.52), (0.38, 0.56, 1.04), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("ConsolePanel", (1.52, -0.15, 1.06), (0.34, 0.52, 0.08), "plastic_black", bevel=0.006, rot=(0, math.radians(-18), 0)))
    return {"Body": objs, "Glass": pass_objs}


# ======================================================================================
# 5. EMERGENCY RED CRASH CART + DEFIBRILLATOR (K-D Trauma)
# ======================================================================================

def build_crash_cart():
    """0.85m x 0.54m x 1.25m red 5-drawer emergency resuscitation cart w/ CRT defibrillator & paddles."""
    objs = []
    # Main red enamel cabinet body + wraparound grey rubber bumper + 4 casters
    objs.append(H.box("CartBumper", (0.0, 0.0, 0.14), (0.86, 0.56, 0.06), "rubber", bevel=0.010))
    objs.append(H.box("CartBody", (0.0, 0.0, 0.54), (0.78, 0.48, 0.76), "enamel_red", bevel=0.010))
    objs.append(H.box("CartTopTray", (0.0, 0.0, 0.94), (0.82, 0.52, 0.04), "inox_brushed", bevel=0.006))
    for cx in (-0.34, 0.34):
        for cy in (-0.20, 0.20):
            objs.append(H.cyl(f"Caster_{cx:+.2f}_{cy:+.2f}", (cx, cy, 0.0), (cx, cy, 0.11), 0.055, "rubber", seg=12))
    # 5 stacked medicine drawers on front face (-Y) with chrome bar pulls
    for i in range(5):
        dz = 0.24 + i * 0.14
        objs.append(H.box(f"Drawer_{i}", (0.0, -0.246, dz), (0.70, 0.024, 0.12), "enamel_red", bevel=0.004))
        objs.append(H.box(f"Pull_{i}", (0.0, -0.272, dz + 0.02), (0.36, 0.024, 0.018), "ext_moto_chrome", bevel=0.003))
    # Side tubular push handle + IV pole + small portable green oxygen bottle
    objs.append(H.pipe("PushBar", [(-0.40, -0.18, 0.88), (-0.48, -0.18, 0.92), (-0.48, 0.18, 0.92), (-0.40, 0.18, 0.88)], 0.013, "ext_moto_chrome", res=3))
    objs.append(H.cyl("IVPole", (0.38, 0.22, 0.92), (0.38, 0.22, 1.72), 0.010, "ext_moto_chrome", seg=8))
    objs.append(H.cyl("MiniO2", (0.45, -0.02, 0.20), (0.45, -0.02, 0.76), 0.058, "oxygen_green", seg=14))
    objs.append(H.cyl("MiniO2Valve", (0.45, -0.02, 0.76), (0.45, -0.02, 0.84), 0.022, "brass", seg=10))
    # Top 1990s CRT Defibrillator unit with dual shock paddles resting in cradles
    objs.append(H.box("DefibUnit", (-0.10, 0.02, 1.08), (0.38, 0.30, 0.24), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("DefibScreen", (-0.16, -0.132, 1.11), (0.16, 0.012, 0.12), "plastic_black", bevel=0.003))
    for px in (0.18, 0.30):
        objs.append(H.box(f"Paddle_{px:.2f}", (px, -0.02, 1.01), (0.09, 0.14, 0.07), "enamel_red", bevel=0.008))
    return objs


# ======================================================================================
# 6. OUTPATIENT EXAM SET (Separate Parts: ExamCouch, StepStool, PrivacyScreen)
# ======================================================================================

def build_outpatient_exam_set():
    """Modular outpatient clinic furniture set for K-B Clinics & K-D Minor Surgery."""
    couch = []
    # White tubular hospital exam couch (1.92m x 0.68m x 0.76m) w/ raised headrest & paper roll
    for lx in (-0.82, 0.82):
        for ly in (-0.28, 0.28):
            couch.append(H.cyl(f"CouchLeg_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.68), 0.020, "enamel_white_clinic", seg=10))
            couch.append(H.cyl(f"CouchFoot_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.03), 0.024, "rubber", seg=10))
    couch.append(H.box("CouchFrame", (0.0, 0.0, 0.67), (1.74, 0.60, 0.045), "enamel_white_clinic", bevel=0.005))
    couch.append(H.box("CouchCross", (0.0, 0.0, 0.26), (1.64, 0.03, 0.03), "enamel_white_clinic", bevel=0.003))
    couch.append(H.box("CouchMatMain", (0.24, 0.0, 0.74), (1.36, 0.66, 0.095), "clinic_teal_vinyl", bevel=0.018))
    couch.append(H.box("CouchMatHead", (-0.68, 0.0, 0.84), (0.54, 0.66, 0.090), "clinic_teal_vinyl", bevel=0.018, rot=(0, math.radians(-22), 0)))
    couch.append(H.cyl("ExamPaperRoll", (-0.96, -0.28, 0.68), (-0.96, 0.28, 0.68), 0.045, "paper", seg=14))

    stool = []
    # Two-step inox patient step stool (0.44m x 0.48m x 0.38m)
    for lx in (-0.19, 0.19):
        stool.append(H.cyl(f"StLegF_{lx:+.2f}", (lx, -0.20, 0.0), (lx, -0.20, 0.19), 0.012, "ext_moto_chrome", seg=8))
        stool.append(H.cyl(f"StLegB_{lx:+.2f}", (lx, 0.20, 0.0), (lx, 0.20, 0.37), 0.012, "ext_moto_chrome", seg=8))
    stool.append(H.box("Step1", (0.0, -0.12, 0.19), (0.42, 0.22, 0.024), "rubber", bevel=0.005))
    stool.append(H.box("Step2", (0.0, 0.11, 0.37), (0.42, 0.22, 0.024), "rubber", bevel=0.005))

    screen = []
    # 3-panel wheeled hospital folding privacy screen (width ~1.95m, height 1.72m)
    panels = [(-0.66, 0.10, math.radians(16)), (0.0, 0.0, 0.0), (0.66, 0.10, math.radians(-16))]
    for idx, (px, py, yaw) in enumerate(panels):
        c, s = math.cos(yaw), math.sin(yaw)
        for end in (-0.31, 0.31):
            vx, vy = px + end * c, py + end * s
            screen.append(H.cyl(f"ScrPost_{idx}_{end:+.2f}", (vx, vy, 0.08), (vx, vy, 1.72), 0.012, "inox_brushed", seg=8))
            screen.append(H.cyl(f"ScrWheel_{idx}_{end:+.2f}", (vx, vy, 0.0), (vx, vy, 0.08), 0.026, "rubber", seg=8))
        screen.append(H.box(f"ScrTop_{idx}", (px, py, 1.70), (0.64, 0.024, 0.024), "inox_brushed", bevel=0.003, rot=(0, 0, yaw)))
        screen.append(H.box(f"ScrBot_{idx}", (px, py, 0.36), (0.64, 0.024, 0.024), "inox_brushed", bevel=0.003, rot=(0, 0, yaw)))
        screen.append(H.box(f"ScrCloth_{idx}", (px, py, 1.03), (0.58, 0.016, 1.28), "curtain_mint", bevel=0.004, rot=(0, 0, yaw)))

    return {"ExamCouch": couch, "StepStool": stool, "PrivacyScreen": screen}


# ======================================================================================
# 7. VIETNAMESE HOSPITAL GLAZED PHARMACY DISPENSING COUNTER + STOCKED SHELVES (K-B)
# ======================================================================================

def build_pharmacy_counter():
    """3.60m wide x 0.85m deep x 2.25m tall glazed hospital pharmacy counter ('QUẦY PHÁT THUỐC')
    with teller pass-through hatches, tiled counter base, medicine bins & rear apothecary rack."""
    objs = []
    pass_objs = []
    # Lower tiled/painted hospital counter desk (height 0.96m)
    objs.append(H.box("PharmBase", (0.0, 0.0, 0.46), (3.56, 0.72, 0.92), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("PharmPlinth", (0.0, 0.0, 0.05), (3.60, 0.76, 0.10), "ext_terrazzo_fine", bevel=0.006))
    objs.append(H.box("PharmCounterTop", (0.0, -0.04, 0.95), (3.66, 0.84, 0.055), "ext_ironwood_wet", bevel=0.008))
    # Upper glazed teller screen (z=0.98..2.22) with 2 semi-circular pass-through windows
    for mx in (-1.76, -0.60, 0.60, 1.76):
        objs.append(H.box(f"PharmMul_{mx:+.2f}", (mx, -0.26, 1.60), (0.055, 0.055, 1.26), "inox_brushed", bevel=0.004))
    objs.append(H.box("PharmHead", (0.0, -0.26, 2.22), (3.60, 0.08, 0.09), "enamel_white_clinic", bevel=0.006))
    for wx in (-1.18, 0.0, 1.18):
        # Leave 0.34m pass-through gap at bottom of left & right bays!
        bot_z = 1.32 if abs(wx) > 0.5 else 0.98
        h = 2.18 - bot_z
        pass_objs.append(H.box(f"PharmGlass_{wx:+.2f}", (wx, -0.26, bot_z + h * 0.5), (1.10, 0.014, h), "Glass", bevel=0.0))
        if abs(wx) > 0.5:
            objs.append(H.box(f"CashTray_{wx:+.2f}", (wx, -0.26, 0.985), (0.38, 0.24, 0.022), "inox_brushed", bevel=0.004))
    # Rear stocked medicine shelving unit behind counter (Y=+0.95)
    objs.append(H.box("MedRackBack", (0.0, 1.24, 1.08), (3.44, 0.04, 2.16), "enamel_white_clinic", bevel=0.006))
    for rx in (-1.70, -0.56, 0.56, 1.70):
        objs.append(H.box(f"MedRackSide_{rx:+.2f}", (rx, 1.04, 1.08), (0.045, 0.42, 2.16), "enamel_white_clinic", bevel=0.004))
    for sz in (0.18, 0.60, 1.02, 1.44, 1.86, 2.14):
        objs.append(H.box(f"MedShelf_{sz:.2f}", (0.0, 1.04, sz), (3.42, 0.40, 0.032), "enamel_white_clinic", bevel=0.003))
    # Colorful hospital medicine carton clusters & amber syrup bottles along shelves
    kinds = ("enamel_white_clinic", "plastic_blue", "bio_green", "enamel_red", "yellow_hazard")
    for s_idx, sz in enumerate((0.62, 1.04, 1.46, 1.88)):
        for k in range(12):
            bx = -1.52 + k * 0.275
            knd = kinds[(s_idx * 5 + k) % len(kinds)]
            if k % 3 == 0:
                objs.append(H.cyl(f"MedBottle_{s_idx}_{k}", (bx, 0.98, sz), (bx, 0.98, sz + 0.16), 0.042, "ext_ceramic_brown", seg=10))
            else:
                objs.append(H.box(f"MedBox_{s_idx}_{k}", (bx, 0.98, sz + 0.085), (0.16, 0.14, 0.16), knd, bevel=0.004))
    return {"Body": objs, "Glass": pass_objs}


# ======================================================================================
# 8. CLINICAL LABORATORY BENCH WITH MICROSCOPE, CENTRIFUGE & RACKS (K-B Lab)
# ======================================================================================

def build_lab_bench_set():
    """2.40m x 0.78m x 0.90m ceramic-tiled hospital laboratory workbench with reagent riser,
    binocular microscope, tabletop centrifuge, test-tube rack, reagent bottles & lab sink."""
    objs = []
    # Under-bench painted steel drawers & tiled ceramic countertop
    objs.append(H.box("LabCabinet", (0.0, 0.0, 0.42), (2.34, 0.70, 0.80), "enamel_white_clinic", bevel=0.008))
    objs.append(H.box("LabPlinth", (0.0, 0.0, 0.04), (2.36, 0.72, 0.08), "b1_corroded_steel", bevel=0.004))
    objs.append(H.box("LabTileTop", (0.0, 0.0, 0.855), (2.42, 0.78, 0.065), "tile_lab_white", bevel=0.008))
    # Rear elevated reagent bottle shelf
    for px in (-0.98, 0.0, 0.98):
        objs.append(H.box(f"RiserPost_{px:+.2f}", (px, 0.26, 1.12), (0.045, 0.045, 0.48), "inox_brushed", bevel=0.003))
    objs.append(H.box("RiserShelf", (0.0, 0.26, 1.34), (2.28, 0.24, 0.032), "tile_lab_white", bevel=0.004))
    # Lab sink & tall gooseneck tap on right end (+X)
    objs.append(H.box("LabSink", (0.86, -0.04, 0.86), (0.42, 0.36, 0.06), "inox_brushed", bevel=0.006))
    objs.append(H.pipe("LabTap", [(0.86, 0.18, 0.88), (0.86, 0.18, 1.16), (0.86, 0.04, 1.18), (0.86, 0.04, 1.08)], 0.010, "ext_moto_chrome", res=4))
    # 1990s Binocular Clinical Microscope on left side (X=-0.72)
    objs.append(H.box("ScopeBase", (-0.72, -0.06, 0.91), (0.18, 0.24, 0.045), "enamel_white_clinic", bevel=0.006))
    objs.append(H.pipe("ScopeArm", [(-0.72, 0.02, 0.93), (-0.72, 0.07, 1.06), (-0.72, 0.02, 1.18)], 0.022, "enamel_white_clinic", res=4))
    objs.append(H.box("ScopeStage", (-0.72, -0.07, 1.02), (0.14, 0.14, 0.015), "plastic_black", bevel=0.002))
    objs.append(H.cyl("ScopeHead", (-0.72, -0.02, 1.16), (-0.72, -0.10, 1.25), 0.028, "plastic_black", seg=10))
    for ex in (-0.75, -0.69):
        objs.append(H.cyl(f"Eyepiece_{ex:.2f}", (ex, -0.08, 1.24), (ex, -0.14, 1.30), 0.012, "plastic_black", seg=8))
    # Tabletop Clinical Centrifuge (X=-0.16)
    objs.append(H.cyl("CentrifugeBody", (-0.16, -0.04, 0.89), (-0.16, -0.04, 1.10), 0.16, "enamel_white_clinic", seg=18, r2=0.145))
    objs.append(H.cyl("CentrifugeLid", (-0.16, -0.04, 1.10), (-0.16, -0.04, 1.15), 0.145, "ind_pump_blue", seg=18, r2=0.115))
    # Wooden/inox test tube rack w/ 6 specimen vials (X=+0.30) + amber reagent jars on riser
    objs.append(H.box("RackBot", (0.30, -0.08, 0.90), (0.28, 0.08, 0.018), "inox_brushed", bevel=0.002))
    objs.append(H.box("RackTop", (0.30, -0.08, 0.98), (0.28, 0.08, 0.014), "inox_brushed", bevel=0.002))
    for i in range(6):
        vx = 0.19 + i * 0.044
        objs.append(H.cyl(f"Vial_{i}", (vx, -0.08, 0.91), (vx, -0.08, 1.04), 0.010, "enamel_red" if i % 2 == 0 else "plastic_blue", seg=8))
    for k in range(8):
        jx = -0.92 + k * 0.26
        objs.append(H.cyl(f"ReagentJar_{k}", (jx, 0.25, 1.36), (jx, 0.25, 1.54), 0.042, "ext_ceramic_brown" if k % 2 == 0 else "enamel_white_clinic", seg=10))
        objs.append(H.cyl(f"ReagentCap_{k}", (jx, 0.25, 1.54), (jx, 0.25, 1.57), 0.024, "plastic_black", seg=8))
    return objs


# ======================================================================================
# 9. ADMIN OFFICE SET (LOC08 & K-E: Bookcase, Guest Sofa Set, Safe, Filing Cabinet)
# ======================================================================================

def build_admin_office_set():
    """Modular Vietnamese hospital Director & Admin office furniture (1987-2005 ironwood & steel)."""
    bookcase = []
    # Glazed varnished ironwood cabinet (1.40m x 0.42m x 2.05m) packed with ledger binders!
    bookcase.append(H.box("CaseBack", (0.0, 0.19, 1.02), (1.38, 0.03, 2.02), "ext_ironwood_wet", bevel=0.004))
    for sx in (-0.68, 0.68):
        bookcase.append(H.box(f"CaseSide_{sx:+.2f}", (sx, 0.0, 1.02), (0.04, 0.42, 2.04), "ext_ironwood_wet", bevel=0.005))
    bookcase.append(H.box("CaseTop", (0.0, 0.0, 2.03), (1.44, 0.46, 0.06), "ext_ironwood_wet", bevel=0.008))
    bookcase.append(H.box("CaseLowDoors", (0.0, -0.19, 0.40), (1.32, 0.035, 0.72), "wood", bevel=0.005))
    for sz in (0.06, 0.78, 1.18, 1.58):
        bookcase.append(H.box(f"CaseShelf_{sz:.2f}", (0.0, 0.0, sz), (1.34, 0.38, 0.03), "wood", bevel=0.003))
    # Stacked ring-binders & ledger files on upper 3 shelves
    bk_cols = ("cloth_navy", "cloth_maroon", "cloth_olive", "kraft", "enamel_white_clinic")
    for s_idx, sz in enumerate((0.80, 1.20, 1.60)):
        for k in range(11):
            bx = -0.56 + k * 0.112
            bh = 0.28 + ((s_idx + k) % 3) * 0.025
            bookcase.append(H.box(f"Binder_{s_idx}_{k}", (bx, 0.02, sz + bh * 0.5), (0.075, 0.24, bh), bk_cols[(s_idx * 3 + k) % len(bk_cols)], bevel=0.004))
    # Front glazed cabinet door stiles
    for mx in (-0.64, -0.02, 0.02, 0.64):
        bookcase.append(H.box(f"GlassStile_{mx:+.2f}", (mx, -0.19, 1.38), (0.04, 0.03, 1.22), "ext_ironwood_wet", bevel=0.003))
    bookcase.append(H.box("GlassPaneL", (-0.33, -0.19, 1.38), (0.56, 0.012, 1.12), "Glass", bevel=0.0))
    bookcase.append(H.box("GlassPaneR", (0.33, -0.19, 1.38), (0.56, 0.012, 1.12), "Glass", bevel=0.0))

    sofa = []
    # Classic Vietnamese institutional hardwood guest salon set (2-seat sofa + tea table + ceramic teapot!)
    sofa.append(H.box("SofaSeat", (0.0, 0.36, 0.42), (1.32, 0.56, 0.08), "ext_ironwood_wet", bevel=0.010))
    sofa.append(H.box("SofaCushion", (0.0, 0.35, 0.49), (1.22, 0.50, 0.075), "cloth_maroon", bevel=0.016))
    sofa.append(H.box("SofaBack", (0.0, 0.61, 0.72), (1.32, 0.06, 0.54), "ext_ironwood_wet", bevel=0.010))
    for sx in (-0.63, 0.63):
        sofa.append(H.box(f"SofaArm_{sx:+.2f}", (sx, 0.36, 0.56), (0.07, 0.58, 0.24), "ext_ironwood_wet", bevel=0.008))
        for sy in (0.12, 0.60):
            sofa.append(H.box(f"SofaLeg_{sx:+.2f}_{sy:.2f}", (sx, sy, 0.20), (0.065, 0.065, 0.40), "ext_ironwood_wet", bevel=0.006))
    # Low wooden tea table in front (-Y = -0.34) w/ porcelain teapot & 2 teacups
    sofa.append(H.box("TeaTop", (0.0, -0.34, 0.48), (1.06, 0.56, 0.045), "ext_ironwood_wet", bevel=0.008))
    for tx in (-0.46, 0.46):
        for ty in (-0.56, -0.12):
            sofa.append(H.box(f"TeaLeg_{tx:+.2f}_{ty:.2f}", (tx, ty, 0.23), (0.05, 0.05, 0.46), "ext_ironwood_wet", bevel=0.005))
    sofa.append(H.cyl("Teapot", (-0.08, -0.34, 0.50), (-0.08, -0.34, 0.62), 0.068, "ceramic", seg=14, r2=0.045))
    for cx in (0.12, 0.24):
        sofa.append(H.cyl(f"Cup_{cx:.2f}", (cx, -0.30, 0.50), (cx, -0.30, 0.555), 0.026, "ceramic", seg=10))

    safe = []
    # Heavy 1990s Vietnamese olive-grey steel document safe (0.62m x 0.56m x 0.96m) w/ chrome dial!
    safe.append(H.box("SafeBody", (0.0, 0.0, 0.50), (0.62, 0.56, 0.92), "ind_olive_machinery", bevel=0.014))
    safe.append(H.box("SafeFoot", (0.0, 0.0, 0.03), (0.66, 0.60, 0.06), "b1_corroded_steel", bevel=0.006))
    safe.append(H.box("SafeDoor", (0.0, -0.29, 0.50), (0.54, 0.04, 0.84), "ind_olive_machinery", bevel=0.008))
    safe.append(H.cyl("SafeDial", (0.0, -0.31, 0.58), (0.0, -0.345, 0.58), 0.055, "ext_moto_chrome", seg=16))
    safe.append(H.cyl("SafeHandleHub", (0.15, -0.31, 0.46), (0.15, -0.355, 0.46), 0.025, "ext_moto_chrome", seg=10))
    safe.append(H.cyl("SafeLever", (0.15, -0.35, 0.46), (0.15, -0.35, 0.34), 0.012, "ext_moto_chrome", seg=8))

    cabinet = []
    # 4-drawer vertical institutional steel filing cabinet (0.48m x 0.64m x 1.34m)
    cabinet.append(H.box("CabShell", (0.0, 0.0, 0.67), (0.48, 0.64, 1.34), "ind_olive_machinery", bevel=0.008))
    for i in range(4):
        dz = 0.19 + i * 0.32
        cabinet.append(H.box(f"CabDrw_{i}", (0.0, -0.326, dz), (0.43, 0.024, 0.285), "ind_olive_machinery", bevel=0.004))
        cabinet.append(H.box(f"CabLabel_{i}", (0.0, -0.342, dz + 0.06), (0.11, 0.008, 0.055), "brass", bevel=0.002))
        cabinet.append(H.box(f"CabPull_{i}", (0.0, -0.348, dz - 0.02), (0.13, 0.022, 0.020), "ext_moto_chrome", bevel=0.003))

    return {"GlassBookcase": bookcase, "GuestSofaSet": sofa, "SteelSafe": safe, "FilingCabinet": cabinet}


# ======================================================================================
# 10. ARCHIVE & B1 PUZZLE HERO EQUIPMENT (AN03 Lectern, Radio, PZ07 Table, LOC09 Valve)
# ======================================================================================

def build_archive_equipment():
    """Upgrades primitive cubes in LOC07/LOC09 to Cycles-baked hospital archive & mechanical props."""
    lectern = []
    # Slanted varnished ironwood archive reading lectern (0.78m x 0.56m x 1.15m) for AN03!
    lectern.append(H.box("LecBase", (0.0, 0.0, 0.04), (0.68, 0.52, 0.08), "ext_ironwood_wet", bevel=0.008))
    lectern.append(H.box("LecBody", (0.0, 0.04, 0.56), (0.58, 0.40, 0.98), "ext_ironwood_wet", bevel=0.008))
    lectern.append(H.box("LecTopSlope", (0.0, 0.0, 1.09), (0.78, 0.58, 0.045), "wood", bevel=0.008, rot=(math.radians(16), 0, 0)))
    lectern.append(H.box("LecLip", (0.0, -0.26, 1.04), (0.76, 0.032, 0.048), "ext_ironwood_wet", bevel=0.004))
    lectern.append(H.box("LecOpenLedger", (0.0, 0.0, 1.13), (0.46, 0.32, 0.035), "paper", bevel=0.004, rot=(math.radians(16), 0, 0)))

    radio = []
    # 1990s Hospital VHF base radio transceiver + handset + whip antenna on metal stand
    radio.append(H.box("RadioChassis", (0.0, 0.0, 0.08), (0.34, 0.24, 0.14), "plastic_black", bevel=0.008))
    radio.append(H.box("RadioFace", (0.0, -0.122, 0.08), (0.31, 0.012, 0.11), "b1_corroded_steel", bevel=0.003))
    radio.append(H.box("RadioDial", (-0.06, -0.130, 0.095), (0.14, 0.006, 0.045), "yellow_hazard", bevel=0.002))
    for kx in (0.06, 0.11):
        radio.append(H.cyl(f"RadioKnob_{kx:.2f}", (kx, -0.128, 0.08), (kx, -0.152, 0.08), 0.016, "ext_moto_chrome", seg=10))
    radio.append(H.cyl("RadioAnt", (0.13, 0.08, 0.15), (0.13, 0.08, 0.68), 0.005, "ext_moto_chrome", seg=6))
    radio.append(H.box("Handset", (-0.22, -0.02, 0.055), (0.065, 0.16, 0.05), "plastic_black", bevel=0.008))

    blueprint = []
    # Architect drafting table w/ rolled architectural plans & T-square for PZ07 in LOC09!
    for lx in (-0.68, 0.68):
        blueprint.append(H.box(f"DraftLeg_{lx:+.2f}", (lx, 0.0, 0.44), (0.06, 0.72, 0.88), "b1_corroded_steel", bevel=0.005))
    blueprint.append(H.box("DraftCross", (0.0, 0.0, 0.26), (1.36, 0.05, 0.05), "b1_corroded_steel", bevel=0.003))
    blueprint.append(H.box("DraftTop", (0.0, 0.0, 0.92), (1.56, 0.96, 0.048), "wood", bevel=0.008, rot=(math.radians(10), 0, 0)))
    blueprint.append(H.box("DraftSheet", (-0.08, 0.0, 0.955), (1.16, 0.76, 0.006), "paper", bevel=0.0, rot=(math.radians(10), 0, 0)))
    for i, rx in enumerate((0.58, 0.66)):
        blueprint.append(H.cyl(f"PlanRoll_{i}", (rx, -0.34, 0.98 + i * 0.01), (rx, 0.34, 1.06 + i * 0.01), 0.032, "paper", seg=12))

    valve = []
    # B1 Mechanical Valve Wheel + Pressure Gauge + Steel Ventilation Damper Assembly (LOC09!)
    valve.append(H.box("DamperBox", (0.0, 0.0, 0.42), (0.64, 0.44, 0.68), "b1_corroded_steel", bevel=0.008))
    valve.append(H.cyl("ValvePipeV", (-0.44, 0.0, 0.0), (-0.44, 0.0, 1.45), 0.055, "ind_pump_blue", seg=12))
    valve.append(H.cyl("ValveStem", (-0.44, -0.04, 0.92), (-0.44, -0.22, 0.92), 0.022, "brass", seg=10))
    # Red cast-iron handwheel torus + spokes
    wheel_prof = [(0.115, -0.014), (0.140, -0.014), (0.140, 0.014), (0.115, 0.014), (0.115, -0.014)]
    valve.append(H.lathe("ValveWheel", wheel_prof, (-0.44, -0.22, 0.92), "enamel_red", seg=18, rot=(math.radians(90), 0, 0)))
    for a_deg in (0, 90):
        a = math.radians(a_deg)
        valve.append(H.cyl(f"WheelSpoke_{a_deg}", (-0.44 - math.cos(a) * 0.12, -0.22, 0.92 - math.sin(a) * 0.12),
                           (-0.44 + math.cos(a) * 0.12, -0.22, 0.92 + math.sin(a) * 0.12), 0.010, "enamel_red", seg=6))
    valve.append(H.cyl("GaugeBody", (-0.44, -0.06, 1.18), (-0.44, -0.11, 1.18), 0.055, "brass", seg=14))
    valve.append(H.cyl("GaugeFace", (-0.44, -0.108, 1.18), (-0.44, -0.114, 1.18), 0.046, "paper", seg=14))

    return {"ArchiveLectern": lectern, "RadioDeskSet": radio, "BlueprintTable": blueprint, "PipeValvePanel": valve}


# ======================================================================================
# 11. K-F LOGISTICS MACHINERY SET (Boiler, Diesel Generator, Laundry Washer, Kitchen Kettle)
# ======================================================================================

def build_logistics_machinery():
    """Authentic 1987-2005 Vietnamese district hospital K-F plant machinery."""
    boiler = []
    # Horizontal cylindrical cast-iron hospital steam boiler (2.4m x 1.35m x 1.85m)
    boiler.append(H.box("BoilerPlinth", (0.0, 0.0, 0.14), (2.25, 1.24, 0.28), "ext_concrete_washed", bevel=0.012))
    boiler.append(H.cyl("BoilerDrum", (-1.05, 0.0, 0.98), (1.05, 0.0, 0.98), 0.56, "b1_corroded_steel", seg=20))
    boiler.append(H.cyl("BoilerSmokebox", (-1.05, 0.0, 0.98), (-1.28, 0.0, 0.98), 0.54, "ext_iron_wrought", seg=18))
    boiler.append(H.cyl("BoilerFlueStack", (-1.12, 0.0, 1.48), (-1.12, 0.0, 2.38), 0.20, "b1_corroded_steel", seg=14))
    boiler.append(H.cyl("BoilerSteamDome", (0.18, 0.0, 1.48), (0.18, 0.0, 1.82), 0.18, "pipe_insul_canvas", seg=14))
    boiler.append(H.box("FireboxDoor", (1.06, 0.0, 0.86), (0.08, 0.44, 0.46), "ext_iron_wrought", bevel=0.008))
    boiler.append(H.cyl("BoilerGauge", (1.08, 0.30, 1.24), (1.14, 0.30, 1.24), 0.075, "brass", seg=14))

    gen = []
    # 150kVA olive-grey backup diesel generator skid (2.5m x 1.15m x 1.62m)
    gen.append(H.box("GenSkid", (0.0, 0.0, 0.10), (2.50, 1.12, 0.20), "b1_corroded_steel", bevel=0.010))
    gen.append(H.box("GenCanopy", (0.0, 0.0, 0.86), (2.36, 1.04, 1.32), "ind_olive_machinery", bevel=0.014))
    gen.append(H.box("GenRadiator", (-1.19, 0.0, 0.86), (0.06, 0.82, 0.96), "plastic_black", bevel=0.006))
    gen.append(H.cyl("GenExhaust", (0.45, 0.0, 1.50), (0.45, 0.0, 2.15), 0.065, "b1_corroded_steel", seg=10))
    gen.append(H.box("GenControlPanel", (1.19, 0.0, 1.06), (0.05, 0.52, 0.48), "enamel_white_clinic", bevel=0.006))
    gen.append(H.box("GenHazard", (0.0, -0.53, 0.24), (2.26, 0.02, 0.12), "hazard_stripes", bevel=0.002))

    washer = []
    # Industrial hospital rotary stainless laundry washer / linen autoclave (1.28m x 1.08m x 1.48m)
    washer.append(H.box("WashBody", (0.0, 0.0, 0.74), (1.26, 1.02, 1.46), "inox_brushed", bevel=0.012))
    washer.append(H.cyl("WashDoorRing", (0.0, -0.52, 0.78), (0.0, -0.56, 0.78), 0.34, "ext_moto_chrome", seg=20))
    washer.append(H.cyl("WashDoorGlass", (0.0, -0.555, 0.78), (0.0, -0.565, 0.78), 0.27, "Glass", seg=18))
    washer.append(H.box("WashPanel", (0.0, -0.52, 1.30), (1.12, 0.04, 0.22), "ind_pump_blue", bevel=0.006))

    kettle = []
    # Institutional kitchen stainless steam cauldron (nồi nấu cháo/cơm bệnh nhân) + prep counter
    kettle.append(H.cyl("KettlePed", (-0.55, 0.0, 0.0), (-0.55, 0.0, 0.32), 0.32, "b1_corroded_steel", seg=16))
    kettle.append(H.cyl("KettleVat", (-0.55, 0.0, 0.32), (-0.55, 0.0, 0.96), 0.44, "inox_brushed", seg=20))
    kettle.append(H.cyl("KettleLid", (-0.55, 0.0, 0.96), (-0.55, 0.0, 1.05), 0.45, "inox_brushed", seg=20, r2=0.14))
    kettle.append(H.box("PrepTop", (0.58, 0.0, 0.84), (1.24, 0.76, 0.055), "inox_brushed", bevel=0.008))
    kettle.append(H.box("PrepShelf", (0.58, 0.0, 0.28), (1.16, 0.68, 0.035), "inox_brushed", bevel=0.004))
    for lx in (0.02, 1.14):
        for ly in (-0.34, 0.34):
            kettle.append(H.cyl(f"PrepLeg_{lx:.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.84), 0.022, "inox_brushed", seg=8))

    return {"SteamBoiler": boiler, "BackupGenerator": gen, "IndustrialWasher": washer, "KitchenSteamKettle": kettle}


# ======================================================================================
# 12. K-E 2F BRIEFING HALL SET (Podium, Auditorium Row Bench, Meeting Banner Backdrop)
# ======================================================================================

def build_briefing_podium():
    """Vietnamese hospital meeting/briefing hall furniture (Hội trường Giao ban K-E 2F)."""
    podium = []
    podium.append(H.box("PodBase", (0.0, 0.0, 0.05), (0.76, 0.56, 0.10), "ext_ironwood_wet", bevel=0.008))
    podium.append(H.box("PodBody", (0.0, 0.0, 0.60), (0.64, 0.44, 1.02), "ext_ironwood_wet", bevel=0.010))
    podium.append(H.box("PodCloth", (0.0, -0.228, 0.64), (0.52, 0.018, 0.82), "cloth_maroon", bevel=0.004))
    podium.append(H.box("PodDesk", (0.0, -0.02, 1.14), (0.78, 0.54, 0.05), "wood", bevel=0.008, rot=(math.radians(10), 0, 0)))
    podium.append(H.pipe("PodMic", [(0.16, -0.10, 1.16), (0.12, -0.04, 1.32), (0.02, 0.04, 1.36)], 0.007, "plastic_black", res=4))

    bench = []
    # 3-seat linked Vietnamese wooden/steel hospital auditorium row (1.68m x 0.54m x 0.84m)
    bench.append(H.box("RowBeam", (0.0, 0.0, 0.34), (1.56, 0.06, 0.06), "b1_corroded_steel", bevel=0.004))
    for lx in (-0.72, 0.72):
        bench.append(H.box(f"RowFoot_{lx:+.2f}", (lx, 0.0, 0.03), (0.06, 0.50, 0.06), "b1_corroded_steel", bevel=0.004))
        bench.append(H.box(f"RowLeg_{lx:+.2f}", (lx, 0.0, 0.20), (0.05, 0.08, 0.34), "b1_corroded_steel", bevel=0.004))
    for sx in (-0.54, 0.0, 0.54):
        bench.append(H.box(f"Seat_{sx:+.2f}", (sx, -0.02, 0.43), (0.48, 0.44, 0.042), "wood", bevel=0.008))
        bench.append(H.box(f"Back_{sx:+.2f}", (sx, 0.21, 0.67), (0.48, 0.038, 0.36), "wood", bevel=0.008))

    banner = []
    # Deep velvet-green/maroon Vietnamese hospital conference backdrop curtain + gold wooden valance
    banner.append(H.box("BackValance", (0.0, 0.0, 2.52), (4.60, 0.16, 0.18), "ext_ironwood_wet", bevel=0.008))
    banner.append(H.box("BackCurtain", (0.0, 0.04, 1.32), (4.48, 0.06, 2.28), "cloth_olive", bevel=0.006))
    banner.append(H.box("BannerStrip", (0.0, -0.01, 2.08), (3.80, 0.025, 0.36), "cloth_maroon", bevel=0.004))

    return {"Podium": podium, "MeetingRowBench": bench, "BannerFrame": banner}


def main():
    t0 = time.time()
    print("=== Campus V2.0 Medical, Morgue, Clinic, Admin & Logistics Equipment Kit ===", flush=True)

    V2.export_v2_asset("CTCC_PROP_HospitalWheelchair", build_hospital_wheelchair,
                       {"CAMPUS2_Wheelchair": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_MorgueColdBank", build_morgue_cold_bank,
                       {"B1_MorgueColdBank": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_AutopsyTable", build_autopsy_table,
                       {"B1_AutopsyTable": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_XRayMachine", build_xray_machine,
                       {"CAMPUS2_XRayMachine": {"res": 1024, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_CrashCart", build_crash_cart,
                       {"CAMPUS2_CrashCart": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_OutpatientExamSet", build_outpatient_exam_set,
                       {"CAMPUS2_ExamSet": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_PharmacyCounter", build_pharmacy_counter,
                       {"CAMPUS2_Pharmacy": {"res": 1024, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_LabBenchSet", build_lab_bench_set,
                       {"CAMPUS2_LabBench": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_AdminOfficeSet", build_admin_office_set,
                       {"UPPER_AdminSet": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_ArchiveEquipment", build_archive_equipment,
                       {"UPPER_ArchiveEquip": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_LogisticsMachinery", build_logistics_machinery,
                       {"CAMPUS2_Logistics": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_PROP_BriefingPodium", build_briefing_podium,
                       {"CAMPUS2_Briefing": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)

    print(f"\n[CAMPUS V2 EQUIPMENT KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
