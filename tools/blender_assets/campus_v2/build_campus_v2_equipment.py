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

import bpy

HERE = Path(__file__).resolve().parent
for _p in (HERE, HERE.parent):
    if str(_p) not in sys.path:
        sys.path.insert(0, str(_p))

import aaa_detail_lib as AD  # noqa: E402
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

    # Folding X-crossbrace under seat w/ central pivot bolt + hand brake toggle levers
    objs.append(H.cyl("CrossA", (-0.23, 0.02, 0.27), (0.23, 0.02, 0.46), 0.010, "ext_moto_chrome", seg=10))
    objs.append(H.cyl("CrossB", (0.23, 0.02, 0.27), (-0.23, 0.02, 0.46), 0.010, "ext_moto_chrome", seg=10))
    objs.append(H.cyl("CrossPivotBolt", (0.0, -0.005, 0.365), (0.0, 0.045, 0.365), 0.009, "brass", seg=10))
    for side in (-1.0, 1.0):
        # Mechanical tire-lock hand brake lever + rubber tip knob on both sides!
        bx = side * 0.255
        objs.append(H.box(f"BrakeClamp_{side:+.0f}", (bx, -0.05, 0.46), (0.026, 0.042, 0.036), "inox_brushed", bevel=0.003))
        objs.append(H.cyl(f"BrakeLever_{side:+.0f}", (bx, -0.04, 0.46), (bx + side * 0.025, -0.09, 0.575), 0.0065, "ext_moto_chrome", seg=10))
        objs.append(H.cyl(f"BrakeKnob_{side:+.0f}", (bx + side * 0.020, -0.082, 0.555), (bx + side * 0.032, -0.102, 0.602), 0.011, "rubber", seg=12))
    # Sculpted softly sagging hospital teal-green vinyl sling seat & lumbar-creased backrest w/ piped stitch seams!
    def seat_sling(u, v):
        x = (u - 0.5) * 0.46
        y = -0.21 + v * 0.44
        sag = -0.018 * math.sin(u * math.pi) * math.sin(v * math.pi)
        wrinkle = 0.004 * math.sin(u * 13.0 + v * 9.0) * math.sin(u * math.pi) * math.sin(v * math.pi)
        return (x, y, 0.492 + sag + wrinkle)

    def back_sling(u, v):
        x = (u - 0.5) * 0.46
        z = 0.50 + v * 0.38
        curve = 0.022 * math.sin(u * math.pi) * math.sin(v * math.pi)
        wrinkle = 0.0035 * math.cos(u * 11.0 - v * 15.0) * math.sin(u * math.pi) * math.sin(v * math.pi)
        return (x, 0.232 + curve + wrinkle, z)

    objs.append(H.sculpted_grid("VinylSeat", 16, 16, seat_sling, "clinic_teal_vinyl", thickness=0.024))
    objs.append(H.sculpted_grid("VinylBack", 16, 14, back_sling, "clinic_teal_vinyl", thickness=0.022))
    # Riveted upholstery retaining strips along both chrome frame rails
    for side in (-1.0, 1.0):
        for ri in range(5):
            objs.append(H.cyl(f"SeatRiv_{side:+.0f}_{ri}", (side * 0.228, -0.16 + ri * 0.085, 0.488),
                              (side * 0.228, -0.16 + ri * 0.085, 0.504), 0.0042, "ext_moto_chrome", seg=8))
            objs.append(H.cyl(f"BackRiv_{side:+.0f}_{ri}", (side * 0.228, 0.222, 0.54 + ri * 0.075),
                              (side * 0.228, 0.246, 0.54 + ri * 0.075), 0.0042, "ext_moto_chrome", seg=8))
    objs.append(H.box("BackPocket", (0.0, 0.264, 0.65), (0.34, 0.018, 0.24), "clinic_teal_vinyl", bevel=0.006, seg=2))
    objs.append(H.box("CalfStrap", (0.0, -0.34, 0.22), (0.42, 0.012, 0.075), "plastic_black", bevel=0.003))
    return objs


# ======================================================================================
# 2. MORGUE 6-BAY STAINLESS REFRIGERATED BODY STORAGE BANK (LOC10)
# ======================================================================================

def build_morgue_cold_bank():
    """DEC-WORLD-20 P2-8 AAA Hero 2.60m x 2.15m x 2.22m brushed 304 stainless steel 6-bay (3x2)
    morgue refrigerated body storage bank w/ recessed stainless trim mullions, bellows rubber seals,
    cast-chrome cam compression levers + strikers, multi-knuckle strap hinges w/ hex bolts, riveted brass
    ID card holders, louvered top refrigeration condenser shroud, copper manifold & analog thermostat."""
    k_ad = AD.Kit("hero")
    objs = []
    # Main insulated stainless steel cabinet carcass + recessed front mullion dividers + bolted plinth base
    objs.append(H.box("ColdBankBody", (0.0, 0.0, 1.00), (2.56, 2.08, 1.96), "inox_brushed", bevel=0.014, seg=3))
    objs.append(H.box("ColdBankPlinth", (0.0, 0.0, 0.05), (2.60, 2.12, 0.10), "b1_corroded_steel", bevel=0.008, seg=2))
    objs.append(H.box("ColdBankDripLip", (0.0, -1.06, 0.11), (2.56, 0.05, 0.022), "inox_brushed", bevel=0.003, seg=2))
    # Vertical & horizontal structural front stainless stile mullions framing the 6 bay openings
    for mx in (-1.22, -0.40, 0.40, 1.22):
        objs.append(H.box(f"FrontMullionV_{mx:+.2f}", (mx, -1.045, 1.01), (0.068, 0.026, 1.84), "inox_brushed", bevel=0.004, seg=2))
    for mz in (0.14, 1.01, 1.88):
        objs.append(H.box(f"FrontMullionH_{mz:.2f}", (0.0, -1.045, mz), (2.52, 0.028, 0.065), "inox_brushed", bevel=0.004, seg=2))
    # Top refrigeration condenser shroud with genuine 3D angled cooling louver slats, service hatch & copper pipes
    objs.append(H.box("CondenserHood", (0.0, 0.18, 2.11), (2.42, 1.66, 0.28), "ind_olive_machinery", bevel=0.012, seg=2))
    for i in range(4):
        vx = -0.84 + i * 0.56
        objs.append(H.box(f"HoodVentRecess_{i}", (vx, -0.652, 2.11), (0.44, 0.022, 0.20), "plastic_black", bevel=0.002))
        for si in range(5):
            sz = 2.03 + si * 0.038
            objs.append(H.box(f"HoodLouver_{i}_{si}", (vx, -0.668, sz), (0.42, 0.020, 0.009), "ind_olive_machinery",
                              bevel=0.0015, rot=(math.radians(32), 0, 0)))
    # Exposed copper refrigeration suction/discharge pipes entering right top corner + shutoff brass valve
    for px_off in (1.23, 1.29):
        objs.append(H.pipe(f"RefrigCopper_{px_off:.2f}", [
            (px_off, -0.25, 2.14), (px_off + 0.06, -0.25, 2.14), (px_off + 0.06, -0.25, 1.45), (px_off - 0.02, -0.25, 1.45)
        ], 0.012, "copper_pipe", res=4))
    objs.append(H.cyl("RefrigValveWheel", (1.29, -0.34, 1.72), (1.29, -0.36, 1.72), 0.038, "enamel_red", seg=14))

    # 6 heavily insulated morgue compartment doors (3 columns x 2 rows) on front face (-Y = -1.04)
    col_xs = (-0.80, 0.0, 0.80)
    row_zs = (0.58, 1.44)
    for r_idx, rz in enumerate(row_zs):
        for c_idx, cx in enumerate(col_xs):
            tag = f"R{r_idx}C{c_idx}"
            # Double-ribbed compressible black neoprene bellows perimeter gasket
            objs.append(H.box(f"GasketOuter_{tag}", (cx, -1.055, rz), (0.745, 0.028, 0.785), "rubber", bevel=0.005, seg=2))
            objs.append(H.box(f"GasketInner_{tag}", (cx, -1.074, rz), (0.728, 0.018, 0.768), "rubber", bevel=0.004, seg=2))
            # Thick insulated beveled stainless cold door + subtle recessed stamped front border lip
            objs.append(H.box(f"Door_{tag}", (cx, -1.102, rz), (0.710, 0.058, 0.750), "inox_brushed", bevel=0.012, seg=3))
            AD.rect_ring(k_ad, objs, f"DoorTrimBead_{tag}", cx, -1.132, rz, 0.655, 0.695, 0.014, 0.006,
                         "inox_brushed", bevel=0.002, seg=1, side="Y")
            # Cast-chrome compression cam-latch body + striker catch + sculpted ergonomic lever handle + padlock eye!
            lx = cx + 0.268
            objs.append(H.box(f"LatchStriker_{tag}", (cx + 0.365, -1.088, rz), (0.044, 0.048, 0.095), "ext_moto_chrome", bevel=0.004, seg=2))
            objs.append(H.box(f"LatchBase_{tag}", (lx, -1.142, rz), (0.072, 0.032, 0.195), "ext_moto_chrome", bevel=0.006, seg=2))
            objs.append(H.cyl(f"LatchCam_{tag}", (lx + 0.032, -1.132, rz), (lx + 0.072, -1.104, rz), 0.011, "ext_moto_chrome", seg=10))
            objs.append(H.pipe(f"LatchLever_{tag}", [
                (lx, -1.152, rz + 0.045), (lx, -1.195, rz + 0.032),
                (lx, -1.212, rz - 0.055), (lx, -1.196, rz - 0.135)
            ], 0.013, "ext_moto_chrome", res=5))
            objs.append(H.cyl(f"LatchTip_{tag}", (lx, -1.196, rz - 0.132), (lx, -1.192, rz - 0.168), 0.0155, "rubber", seg=12))
            for bz in (rz - 0.072, rz + 0.072):
                AD.screw(k_ad, objs, f"LatchBolt_{tag}_{bz:.2f}", (lx, -1.159, bz), (0, -1, 0),
                         mat="inox_brushed", r=0.006, h=0.0025, slot_mat="plastic_black", seg=8)
            # Heavy 2x cast-chrome strap hinges (left side) with cylindrical knuckle barrel, brass pin & 3 hex bolts
            for hz in (rz - 0.22, rz + 0.22):
                objs.append(H.box(f"HingeWall_{tag}_{hz:.2f}", (cx - 0.365, -1.088, hz), (0.045, 0.045, 0.068), "ext_moto_chrome", bevel=0.004, seg=2))
                objs.append(H.cyl(f"HingePin_{tag}_{hz:.2f}", (cx - 0.352, -1.124, hz - 0.038), (cx - 0.352, -1.124, hz + 0.038), 0.011, "brass", seg=12))
                objs.append(H.box(f"HingeStrap_{tag}_{hz:.2f}", (cx - 0.292, -1.138, hz), (0.128, 0.022, 0.054), "ext_moto_chrome", bevel=0.004, seg=2))
                for hx_b in (cx - 0.315, cx - 0.255):
                    AD.screw(k_ad, objs, f"HingeBolt_{tag}_{hz:.2f}_{hx_b:.3f}", (hx_b, -1.150, hz), (0, -1, 0),
                             mat="inox_brushed", r=0.0055, h=0.0022, slot_mat="plastic_black", seg=8)
            # Riveted brass compartment ID card holder frame + slightly yellowed paper tag at top center of each door
            objs.append(H.box(f"CardHolder_{tag}", (cx, -1.136, rz + 0.22), (0.152, 0.014, 0.092), "brass", bevel=0.003, seg=2))
            objs.append(H.box(f"CardPaper_{tag}", (cx, -1.144, rz + 0.22), (0.122, 0.004, 0.064), "paper", bevel=0.0))
            for crx in (-0.066, 0.066):
                for crz in (-0.036, 0.036):
                    AD.rivet(k_ad, objs, f"CardRiv_{tag}_{crx:+.3f}_{crz:+.3f}", (cx + crx, -1.144, rz + 0.22 + crz),
                             (0, -1, 0), mat="brass", r=0.0032, h=0.0018, seg=8)

    # Analog temperature dial gauge w/ chrome bezel, capillary tube & electrical defrost control box on upper header
    objs.append(H.cyl("TempDialBezel", (-0.98, -1.045, 1.91), (-0.98, -1.098, 1.91), 0.062, "ext_moto_chrome", seg=22, bevel=0.004))
    objs.append(H.cyl("TempFace", (-0.98, -1.096, 1.91), (-0.98, -1.102, 1.91), 0.050, "paper", seg=22))
    objs.append(H.box("TempNeedle", (-0.972, -1.105, 1.922), (0.036, 0.003, 0.005), "enamel_red", rot=(0, math.radians(38), 0)))
    objs.append(H.box("PowerBox", (0.98, -1.072, 1.91), (0.22, 0.072, 0.115), "ind_olive_machinery", bevel=0.005, seg=2))
    objs.append(H.cyl("PowerPilotRed", (0.92, -1.106, 1.91), (0.92, -1.122, 1.91), 0.011, "enamel_red", seg=12))
    objs.append(H.cyl("PowerSwitch", (1.03, -1.106, 1.91), (1.03, -1.128, 1.91), 0.014, "plastic_black", seg=10))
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
    # Curved heavy high-voltage rubber cables + coil strain springs drooping from column top to tube head!
    for cx in (-0.28, 0.08):
        objs.append(H.pipe(f"HVCable_{cx:+.2f}", [
            (cx, 0.62, 2.26), (cx, 0.44, 2.12), (cx, 0.22, 1.98), (cx, 0.02, 1.90), (cx, -0.12, 1.82)
        ], 0.017, "rubber", res=5))
        objs.append(H.cyl(f"HVBoot_{cx:+.2f}", (cx, -0.12, 1.80), (cx, -0.12, 1.88), 0.026, "brass", seg=10))
    # Tube head positioning handles + collimator knobs + radiation warning badge
    for hx in (-0.22, 0.02):
        objs.append(H.pipe(f"TubeGrip_{hx:+.2f}", [(hx, -0.22, 1.66), (hx, -0.32, 1.66), (hx, -0.32, 1.56), (hx, -0.22, 1.56)], 0.008, "ext_moto_chrome", res=3))
        objs.append(H.cyl(f"CollimKnob_{hx:+.2f}", (hx + 0.06, -0.21, 1.54), (hx + 0.06, -0.245, 1.54), 0.015, "plastic_black", seg=10))
    objs.append(H.box("ColumnCounterWeight", (-0.10, 0.72, 1.15), (0.22, 0.14, 0.62), "ind_olive_machinery", bevel=0.008))
    # Patient Bucky Table underneath tube (2.0m x 0.76m x 0.78m) + foot pedal switch + mat + side rails
    objs.append(H.box("BuckyBase", (0.0, -0.12, 0.36), (1.36, 0.54, 0.72), "enamel_white_clinic", bevel=0.012))
    objs.append(H.box("BuckyPlinth", (0.0, -0.12, 0.03), (1.42, 0.60, 0.06), "b1_corroded_steel", bevel=0.006))
    objs.append(H.box("BuckyTop", (0.0, -0.12, 0.76), (2.04, 0.76, 0.065), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("BuckyPad", (0.0, -0.12, 0.805), (1.92, 0.66, 0.028), "clinic_teal_vinyl", bevel=0.008))
    objs.append(H.box("CassetteTray", (0.0, -0.49, 0.68), (0.50, 0.04, 0.055), "inox_brushed", bevel=0.004))
    objs.append(H.cyl("CassetteHandle", (-0.12, -0.525, 0.68), (0.12, -0.525, 0.68), 0.009, "ext_moto_chrome", seg=8))
    objs.append(H.box("FootPedal", (-0.42, -0.62, 0.03), (0.26, 0.16, 0.055), "b1_corroded_steel", bevel=0.006))
    # Protective leaded-steel operator screen with thick yellow-green lead-glass window (at X=+1.35)
    objs.append(H.box("ShieldBot", (1.32, -0.15, 0.56), (0.08, 0.96, 1.12), "ind_olive_machinery", bevel=0.008))
    for sy in (-0.61, 0.31):
        objs.append(H.box(f"ShieldPost_{sy:+.2f}", (1.32, sy, 1.00), (0.09, 0.08, 2.00), "ind_olive_machinery", bevel=0.006))
    objs.append(H.box("ShieldTop", (1.32, -0.15, 1.96), (0.09, 0.98, 0.08), "ind_olive_machinery", bevel=0.006))
    pass_objs.append(H.box("LeadGlass", (1.32, -0.15, 1.52), (0.024, 0.82, 0.74), "Glass", bevel=0.0))
    objs.append(H.box("ControlConsole", (1.56, -0.15, 0.52), (0.38, 0.56, 1.04), "enamel_white_clinic", bevel=0.010))
    objs.append(H.box("ConsolePanel", (1.52, -0.15, 1.06), (0.34, 0.52, 0.08), "plastic_black", bevel=0.006, rot=(0, math.radians(-18), 0)))
    objs.append(H.print_quad("ConsoleFace", (1.50, -0.15, 1.106), (0.30, 0.46), "Z", "print:dials_instruments_atlas", uv_rect=(0.51, 0.51, 0.99, 0.99), facing=1, rot=(0, math.radians(-18), 0)))
    objs.append(H.pipe("TriggerCord", [(1.62, -0.35, 1.04), (1.72, -0.44, 0.78), (1.76, -0.38, 0.92)], 0.007, "rubber", res=4))
    objs.append(H.cyl("TriggerSwitch", (1.76, -0.38, 0.92), (1.76, -0.38, 1.02), 0.018, "enamel_red", seg=10))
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
    # White tubular hospital exam couch (1.92m x 0.68m x 0.76m) w/ contoured vinyl cushions, ratchet backrest & paper roll
    for lx in (-0.82, 0.82):
        for ly in (-0.28, 0.28):
            couch.append(H.cyl(f"CouchLeg_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.025), (lx, ly, 0.68), 0.021, "enamel_white_clinic", seg=16))
            couch.append(H.cyl(f"CouchLegCollar_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.028), (lx, ly, 0.048), 0.024, "ext_moto_chrome", seg=16))
            couch.append(H.cyl(f"CouchFoot_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.032), 0.026, "rubber", seg=16))
        couch.append(H.cyl(f"CouchEndTie_{lx:+.2f}", (lx, -0.28, 0.26), (lx, 0.28, 0.26), 0.015, "enamel_white_clinic", seg=12))
    couch.append(H.box("CouchFrame", (0.0, 0.0, 0.67), (1.74, 0.60, 0.045), "enamel_white_clinic", bevel=0.006, seg=2))
    couch.append(H.box("CouchCross", (0.0, 0.0, 0.26), (1.64, 0.032, 0.032), "enamel_white_clinic", bevel=0.004, seg=2))
    # Notched chrome backrest ratchet support struts under headrest
    for sy in (-0.22, 0.22):
        couch.append(H.cyl(f"HeadRatchet_{sy:+.2f}", (-0.52, sy, 0.68), (-0.72, sy, 0.84), 0.009, "ext_moto_chrome", seg=10))
    # Soft sculpted teal vinyl exam mattress w/ subtle body impression & stitched welt piping!
    def exam_pad_fn(u, v):
        x = -0.44 + u * 1.36
        y = (v - 0.5) * 0.66
        crown = 0.014 * math.sin(u * math.pi) * math.sin(v * math.pi)
        dip = -0.012 * math.exp(-(((u - 0.45) / 0.24) ** 2 + ((v - 0.5) / 0.28) ** 2))
        return (x, y, 0.778 + crown + dip)
    couch.append(H.box("CouchMatMain", (0.24, 0.0, 0.735), (1.36, 0.66, 0.088), "clinic_teal_vinyl", bevel=0.022, seg=4))
    couch.append(H.sculpted_grid("CouchMatTop", 18, 14, exam_pad_fn, "clinic_teal_vinyl", thickness=0.018))
    couch.append(H.box("CouchMatHead", (-0.68, 0.0, 0.84), (0.54, 0.66, 0.090), "clinic_teal_vinyl", bevel=0.022, seg=4, rot=(0, math.radians(-22), 0)))
    # Draped white paper examination sheet + cylindrical bolster pillow + folded green clinic blanket + stainless paper dispenser brackets!
    couch.append(H.box("ExamPaperSheet", (0.12, 0.0, 0.795), (1.16, 0.54, 0.006), "paper", bevel=0.002))
    couch.append(H.cyl("CouchBolster", (-0.74, -0.24, 0.94), (-0.74, 0.24, 0.94), 0.068, "doctor_blouse", seg=22, bevel=0.012))
    couch.append(H.box("FoldedClinicBlanket", (0.72, 0.0, 0.825), (0.34, 0.56, 0.068), "curtain_mint", bevel=0.020, seg=3))
    couch.append(H.cyl("ExamPaperRoll", (-0.96, -0.28, 0.68), (-0.96, 0.28, 0.68), 0.045, "paper", seg=18))
    for py in (-0.30, 0.30):
        couch.append(H.pipe(f"PaperArm_{py:+.2f}", [(-0.84, py, 0.67), (-0.96, py, 0.68)], 0.009, "ext_moto_chrome", res=3))

    k_ad = AD.Kit("hero")
    stool = []
    # Two-step inox patient step stool (0.44m x 0.48m x 0.38m) — AAA tubular frame, cross braces, ribbed non-slip treads!
    for lx in (-0.19, 0.19):
        stool.append(H.cyl(f"StLegF_{lx:+.2f}", (lx, -0.20, 0.024), (lx, -0.20, 0.19), 0.013, "ext_moto_chrome", seg=18))
        stool.append(H.cyl(f"StLegM_{lx:+.2f}", (lx, -0.01, 0.024), (lx, -0.01, 0.37), 0.013, "ext_moto_chrome", seg=18))
        stool.append(H.cyl(f"StLegB_{lx:+.2f}", (lx, 0.20, 0.024), (lx, 0.20, 0.37), 0.013, "ext_moto_chrome", seg=18))
        stool.append(H.pipe(f"StRail_{lx:+.2f}", [
            (lx, -0.20, 0.185), (lx, -0.01, 0.185), (lx, -0.01, 0.365), (lx, 0.20, 0.365)
        ], 0.012, "ext_moto_chrome", res=5))
        stool.append(H.cyl(f"StTie_{lx:+.2f}", (lx, -0.20, 0.085), (lx, 0.20, 0.085), 0.009, "ext_moto_chrome", seg=12))
        for ly in (-0.20, -0.01, 0.20):
            stool.append(H.cyl(f"StFoot_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.032), 0.018, "rubber", seg=16, bevel=0.003))
    stool.append(H.cyl("StCrossF", (-0.19, -0.20, 0.085), (0.19, -0.20, 0.085), 0.009, "ext_moto_chrome", seg=12))
    stool.append(H.cyl("StCrossB", (-0.19, 0.20, 0.085), (0.19, 0.20, 0.085), 0.009, "ext_moto_chrome", seg=12))
    for s_idx, (sy_s, sz_s) in enumerate(((-0.115, 0.190), (0.105, 0.370))):
        stool.append(H.box(f"StepDeck_{s_idx}", (0.0, sy_s, sz_s - 0.006), (0.43, 0.228, 0.018), "inox_brushed", bevel=0.005, seg=2))
        stool.append(H.box(f"StepMat_{s_idx}", (0.0, sy_s, sz_s + 0.006), (0.405, 0.204, 0.010), "rubber", bevel=0.003, seg=2))
        for ri in range(6):
            ry = sy_s - 0.075 + ri * 0.030
            stool.append(H.box(f"StepRib_{s_idx}_{ri}", (0.0, ry, sz_s + 0.0125), (0.38, 0.010, 0.004), "rubber", bevel=0.001))
        for rx in (-0.185, 0.185):
            for ry in (sy_s - 0.088, sy_s + 0.088):
                AD.rivet(k_ad, stool, f"StepRiv_{s_idx}_{rx:+.3f}_{ry:+.3f}", (rx, ry, sz_s + 0.012), (0, 0, 1),
                         mat="ext_moto_chrome", r=0.0045, h=0.002, seg=8)

    screen = []
    # 3-panel wheeled hospital folding privacy screen (width ~1.95m, height 1.72m) w/ pleated draped cotton curtains & folding hinges
    panels = [(-0.66, 0.10, math.radians(16)), (0.0, 0.0, 0.0), (0.66, 0.10, math.radians(-16))]
    for idx, (px, py, yaw) in enumerate(panels):
        c, s = math.cos(yaw), math.sin(yaw)
        for end in (-0.31, 0.31):
            vx, vy = px + end * c, py + end * s
            screen.append(H.cyl(f"ScrPost_{idx}_{end:+.2f}", (vx, vy, 0.08), (vx, vy, 1.72), 0.013, "inox_brushed", seg=14))
            screen.append(H.sphere(f"ScrCap_{idx}_{end:+.2f}", (vx, vy, 1.73), (0.028, 0.028, 0.028), "ext_moto_chrome", seg=10, rings=6))
            screen.append(H.box(f"ScrCasterFork_{idx}_{end:+.2f}", (vx, vy, 0.058), (0.036, 0.036, 0.045), "ext_moto_chrome", bevel=0.003))
            screen.append(H.cyl(f"ScrWheel_{idx}_{end:+.2f}", (vx - 0.012, vy, 0.026), (vx + 0.012, vy, 0.026), 0.026, "rubber", seg=14))
        screen.append(H.box(f"ScrTop_{idx}", (px, py, 1.70), (0.64, 0.024, 0.024), "inox_brushed", bevel=0.004, seg=2, rot=(0, 0, yaw)))
        screen.append(H.box(f"ScrBot_{idx}", (px, py, 0.36), (0.64, 0.024, 0.024), "inox_brushed", bevel=0.004, seg=2, rot=(0, 0, yaw)))
        # Pleated hanging hospital cotton panel with organic gathered waves + 7 curtain rings along top bar!
        def scr_cloth_fn(u, v, _px=px, _py=py, _c=c, _s=s, _idx=idx):
            lx = (u - 0.5) * 0.58
            pleat = 0.016 * math.sin(u * math.pi * 11.0 + _idx * 0.8) * (0.45 + 0.55 * math.sin(v * math.pi))
            z = 0.38 + v * 1.29
            return (_px + lx * _c - pleat * _s, _py + lx * _s + pleat * _c, z)
        screen.append(H.sculpted_grid(f"ScrCloth_{idx}", 22, 10, scr_cloth_fn, "curtain_mint", thickness=0.008))
        for ri in range(7):
            rx_l = -0.25 + ri * (0.50 / 6.0)
            screen.append(H.cyl(f"ScrRing_{idx}_{ri}", (px + rx_l * c, py + rx_l * s, 1.685),
                                (px + rx_l * c, py + rx_l * s, 1.715), 0.015, "ext_moto_chrome", seg=10))
    # Folding hinge knuckles joining side panels to center frame
    for hx in (-0.33, 0.33):
        for hz in (0.52, 1.54):
            screen.append(H.cyl(f"ScrHinge_{hx:+.2f}_{hz:.2f}", (hx, 0.01, hz - 0.032), (hx, 0.01, hz + 0.032), 0.011, "brass", seg=12))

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
            # Teller intercom microphone + open pharmacy dispensing ledger + stamp + prescription basket!
            objs.append(H.box(f"IntercomBase_{wx:+.2f}", (wx + 0.34, -0.14, 0.99), (0.10, 0.12, 0.032), "plastic_black", bevel=0.004))
            objs.append(H.pipe(f"IntercomMic_{wx:+.2f}", [(wx + 0.34, -0.14, 1.00), (wx + 0.34, -0.18, 1.14), (wx + 0.30, -0.22, 1.18)], 0.005, "plastic_black", res=3))
            objs.append(H.box(f"PharmBasket_{wx:+.2f}", (wx - 0.32, 0.08, 1.02), (0.24, 0.18, 0.085), "plastic_blue", bevel=0.006))
    objs.append(H.box("PharmOpenLedger", (0.0, 0.02, 0.992), (0.40, 0.28, 0.022), "paper", bevel=0.003))
    objs.append(H.print_quad("PharmLedgerPage", (0.0, 0.02, 1.005), (0.37, 0.25), "Z", "print:dials_instruments_atlas", uv_rect=(0.01, 0.01, 0.49, 0.49), facing=1))
    objs.append(H.box("PharmStackBoxes", (0.48, 0.08, 1.05), (0.26, 0.22, 0.15), "kraft", bevel=0.005, rot=(0, 0, 0.12)))
    # Rear stocked medicine shelving unit behind counter (Y=+0.95)
    objs.append(H.box("MedRackBack", (0.0, 1.24, 1.08), (3.44, 0.04, 2.16), "enamel_white_clinic", bevel=0.006))
    for rx in (-1.70, -0.56, 0.56, 1.70):
        objs.append(H.box(f"MedRackSide_{rx:+.2f}", (rx, 1.04, 1.08), (0.045, 0.42, 2.16), "enamel_white_clinic", bevel=0.004))
    for sz in (0.18, 0.60, 1.02, 1.44, 1.86, 2.14):
        objs.append(H.box(f"MedShelf_{sz:.2f}", (0.0, 1.04, sz), (3.42, 0.40, 0.032), "enamel_white_clinic", bevel=0.003))
    # Dense varied Vietnamese pharmacy stock: amber syrup bottles, saline bottles, labeled boxes & crates!
    kinds = ("enamel_white_clinic", "plastic_blue", "bio_green", "enamel_red", "yellow_hazard", "kraft")
    for s_idx, sz in enumerate((0.20, 0.62, 1.04, 1.46, 1.88)):
        for k in range(14):
            bx = -1.56 + k * 0.24
            knd = kinds[(s_idx * 5 + k) % len(kinds)]
            if k % 4 == 0:
                objs.append(H.cyl(f"MedBottle_{s_idx}_{k}", (bx, 0.96, sz), (bx, 0.96, sz + 0.17), 0.040, "amber_bottle", seg=10))
                objs.append(H.cyl(f"MedCap_{s_idx}_{k}", (bx, 0.96, sz + 0.17), (bx, 0.96, sz + 0.195), 0.022, "plastic_black", seg=8))
            elif k % 4 == 2:
                objs.append(H.cyl(f"SalBottle_{s_idx}_{k}", (bx, 0.98, sz), (bx, 0.98, sz + 0.19), 0.042, "saline_glass", seg=10))
                objs.append(H.cyl(f"SalCap_{s_idx}_{k}", (bx, 0.98, sz + 0.19), (bx, 0.98, sz + 0.21), 0.020, "plastic_blue", seg=8))
            else:
                bh = 0.14 + ((s_idx + k) % 3) * 0.04
                objs.append(H.box(f"MedBox_{s_idx}_{k}", (bx, 0.98, sz + bh * 0.5), (0.16, 0.15, bh), knd, bevel=0.004))
    return {"Body": objs, "Glass": pass_objs}


# ======================================================================================
# 8. CLINICAL LABORATORY BENCH WITH MICROSCOPE, CENTRIFUGE & RACKS (K-B Lab)
# ======================================================================================

def build_lab_sink(cabinet, countertop):
    """Recessed stainless bowl with a rolled lip and a visible drain."""
    x, y = 0.86, -0.045
    cutter = H.box("LabSinkCutout", (x, y, 0.865), (0.378, 0.304, 0.32), "inox_brushed", bevel=0.033, seg=6)
    for surface in (cabinet, countertop):
        opening = surface.modifiers.new("Sink opening", "BOOLEAN")
        opening.operation = "DIFFERENCE"
        opening.object = cutter
        bpy.context.view_layer.objects.active = surface
        bpy.ops.object.modifier_apply(modifier=opening.name)
    bpy.data.objects.remove(cutter, do_unlink=True)

    # Half-width, half-depth, corner radius and height from the rim to the drain flange.
    rings = (
        (0.212, 0.174, 0.040, 0.891),
        (0.205, 0.168, 0.038, 0.895),
        (0.181, 0.144, 0.034, 0.893),
        (0.168, 0.132, 0.032, 0.876),
        (0.146, 0.109, 0.040, 0.758),
        (0.132, 0.096, 0.040, 0.744),
        (0.026, 0.026, 0.020, 0.737),
    )

    def bowl_surface(u, v):
        half_w, half_d, radius, height = rings[round(v * (len(rings) - 1))]
        corner, segment = divmod(round(u * 32) % 32, 8)
        angle = (corner + segment / 7) * math.pi / 2
        ox = half_w - radius if corner in (0, 3) else radius - half_w
        oy = half_d - radius if corner in (0, 1) else radius - half_d
        return x + ox + math.cos(angle) * radius, y + oy + math.sin(angle) * radius, height

    return [
        H.sculpted_grid("LabSinkBowl", 32, len(rings) - 1, bowl_surface, "inox_brushed", thickness=0.002),
        H.cyl("SinkDrainRecess", (x, y, 0.722), (x, y, 0.737), 0.030, "plastic_black", seg=20),
        H.lathe("SinkDrainFlange", ((0.016, 0), (0.029, 0), (0.031, 0.003), (0.016, 0.003)),
                (x, y, 0.735), "inox_brushed", seg=24),
        H.cyl("TapBaseCollar", (x, 0.195, 0.885), (x, 0.195, 0.906), 0.026, "inox_brushed", seg=16),
        H.pipe("LabTap", [(x, 0.195, 0.901), (x, 0.195, 1.107), (x, 0.169, 1.153),
                         (x, 0.124, 1.173), (x, 0.061, 1.161), (x, 0.034, 1.127)], 0.010, "ext_moto_chrome", res=4),
        H.cyl("TapAerator", (x, 0.034, 1.113), (x, 0.034, 1.130), 0.013, "inox_brushed", seg=14),
        H.cyl("TapValve", (0.97, 0.199, 0.888), (0.97, 0.199, 0.936), 0.019, "inox_brushed", seg=16),
        H.box("TapLever", (0.965, 0.169, 0.938), (0.028, 0.083, 0.010), "inox_brushed", bevel=0.003),
    ]


def build_lab_bench_set():
    """2.40m x 0.78m x 0.90m ceramic-tiled hospital laboratory workbench with reagent riser,
    binocular microscope, tabletop centrifuge, test-tube rack, reagent bottles & lab sink."""
    objs = []
    # Under-bench painted steel drawers & recessed cabinet doors w/ chrome pulls + ceramic tile countertop
    cabinet = H.box("LabCabinet", (0.0, 0.0, 0.42), (2.34, 0.70, 0.80), "enamel_white_clinic", bevel=0.008)
    objs.append(cabinet)
    objs.append(H.box("LabPlinth", (0.0, 0.0, 0.04), (2.36, 0.72, 0.08), "b1_corroded_steel", bevel=0.004))
    for dx in (-0.86, -0.28, 0.30, 0.86):
        objs.append(H.box(f"LabDrw_{dx:+.2f}", (dx, -0.356, 0.68), (0.52, 0.022, 0.16), "hospital_enamel_mint", bevel=0.004))
        objs.append(H.box(f"LabDrwPull_{dx:+.2f}", (dx, -0.376, 0.68), (0.14, 0.018, 0.016), "ext_moto_chrome", bevel=0.003))
        objs.append(H.box(f"LabDoor_{dx:+.2f}", (dx, -0.356, 0.34), (0.52, 0.022, 0.48), "enamel_white_clinic", bevel=0.005))
        objs.append(H.box(f"LabDoorPull_{dx:+.2f}", (dx - 0.18, -0.376, 0.46), (0.018, 0.022, 0.12), "ext_moto_chrome", bevel=0.003))
    countertop = H.box("LabTileTop", (0.0, 0.0, 0.855), (2.42, 0.78, 0.065), "tile_lab_white", bevel=0.008)
    objs.append(countertop)
    # Rear elevated double-tier reagent bottle shelf + glassware drying rack + power strip
    for px in (-0.98, 0.0, 0.98):
        objs.append(H.box(f"RiserPost_{px:+.2f}", (px, 0.26, 1.24), (0.045, 0.045, 0.72), "inox_brushed", bevel=0.003))
    objs.append(H.box("RiserShelf", (0.0, 0.26, 1.32), (2.28, 0.24, 0.032), "tile_lab_white", bevel=0.004))
    objs.append(H.box("RiserShelfHi", (0.0, 0.26, 1.60), (2.28, 0.22, 0.028), "inox_brushed", bevel=0.003))
    objs.extend(build_lab_sink(cabinet, countertop))
    objs.append(H.box("LabSharps", (-1.04, -0.14, 0.98), (0.14, 0.13, 0.18), "yellow_hazard", bevel=0.006))
    objs.append(H.box("LabSharpsCap", (-1.04, -0.14, 1.075), (0.15, 0.14, 0.016), "enamel_red", bevel=0.003))
    objs.append(H.box("LabLedgerCover", (0.44, -0.22, 0.894), (0.30, 0.22, 0.011), "cloth_navy", bevel=0.002))
    objs.append(H.box("LabLedgerPages", (0.44, -0.22, 0.901), (0.282, 0.202, 0.006), "paper", bevel=0.002))
    for row, py in enumerate((-0.292, -0.261, -0.230, -0.199, -0.168), start=1):
        objs.append(H.box(f"LedgerRule{row}", (0.44, py, 0.9045), (0.249, 0.003, 0.001), "plastic_blue", bevel=0))
    objs.append(H.box("LedgerBinding", (0.305, -0.22, 0.904), (0.009, 0.20, 0.003), "cloth_navy", bevel=0.0008))
    objs.append(H.cyl("LabPencil", (0.354, -0.289, 0.91), (0.506, -0.191, 0.91), 0.0045, "wood", seg=6))
    # Detailed 1990s Binocular Clinical Microscope on left side (X=-0.70) w/ 3 objectives & coaxial focus knobs
    objs.append(H.box("ScopeBase", (-0.70, -0.06, 0.91), (0.19, 0.25, 0.045), "enamel_white_clinic", bevel=0.006))
    objs.append(H.pipe("ScopeArm", [(-0.70, 0.02, 0.93), (-0.70, 0.08, 1.07), (-0.70, 0.02, 1.19)], 0.024, "enamel_white_clinic", res=4))
    objs.append(H.cyl("FocusKnob", (-0.76, 0.06, 0.99), (-0.64, 0.06, 0.99), 0.022, "plastic_black", seg=12))
    objs.append(H.box("ScopeStage", (-0.70, -0.07, 1.03), (0.15, 0.15, 0.016), "plastic_black", bevel=0.002))
    objs.append(H.cyl("ScopeNose", (-0.70, -0.06, 1.13), (-0.70, -0.06, 1.16), 0.032, "ext_moto_chrome", seg=12))
    for ox in (-0.72, -0.70, -0.68):
        objs.append(H.cyl(f"ObjLens_{ox:.2f}", (ox, -0.06, 1.07), (ox, -0.06, 1.13), 0.008, "ext_moto_chrome", seg=8))
    objs.append(H.cyl("ScopeHead", (-0.70, -0.02, 1.16), (-0.70, -0.10, 1.26), 0.030, "plastic_black", seg=10))
    for ex in (-0.73, -0.67):
        objs.append(H.cyl(f"Eyepiece_{ex:.2f}", (ex, -0.08, 1.25), (ex, -0.14, 1.32), 0.012, "plastic_black", seg=8))
    # Tabletop Clinical Centrifuge w/ timer dial & indicator + Glass Beakers & Flasks!
    objs.append(H.cyl("CentrifugeBody", (-0.16, -0.04, 0.89), (-0.16, -0.04, 1.10), 0.16, "enamel_white_clinic", seg=18, r2=0.145))
    objs.append(H.cyl("CentrifugeLid", (-0.16, -0.04, 1.10), (-0.16, -0.04, 1.15), 0.145, "ind_pump_blue", seg=18, r2=0.115))
    objs.append(H.cyl("CentTimer", (-0.16, -0.19, 0.98), (-0.16, -0.215, 0.98), 0.024, "plastic_black", seg=10))
    objs.append(H.lathe("ErlenFlask", ((0, 0), (0.048, 0), (0.048, 0.015), (0.018, 0.12), (0.020, 0.155), (0, 0.155)), (0.08, -0.12, 0.89), "saline_glass", seg=14))
    # Test tube rack w/ 6 blood/reagent vials + packed double-tier amber & clear reagent bottles on riser!
    objs.append(H.box("RackBot", (0.28, -0.02, 0.90), (0.28, 0.08, 0.018), "inox_brushed", bevel=0.002))
    objs.append(H.box("RackTop", (0.28, -0.02, 0.98), (0.28, 0.08, 0.014), "inox_brushed", bevel=0.002))
    for i in range(6):
        vx = 0.17 + i * 0.044
        objs.append(H.cyl(f"Vial_{i}", (vx, -0.02, 0.91), (vx, -0.02, 1.05), 0.010, "enamel_red" if i % 2 == 0 else "plastic_blue", seg=8))
    jars = (
        (-0.94, 0.23, 1.336, 0.043, 0.13, "amber_bottle", "plastic_black"),
        (-0.81, 0.27, 1.336, 0.043, 0.13, "amber_bottle", "plastic_black"),
        (-0.51, 0.22, 1.336, 0.034, 0.090, "saline_glass", "enamel_white_clinic"),
        (0.44, 0.26, 1.336, 0.048, 0.096, "enamel_white_clinic", "plastic_red"),
        (0.57, 0.21, 1.336, 0.048, 0.096, "enamel_white_clinic", "plastic_red"),
        (0.92, 0.25, 1.336, 0.057, 0.129, "amber_bottle", "plastic_black"),
        (-0.93, 0.26, 1.614, 0.048, 0.157, "enamel_white_clinic", "plastic_red"),
        (-0.76, 0.23, 1.614, 0.034, 0.122, "saline_glass", "plastic_black"),
        (0.46, 0.24, 1.614, 0.055, 0.14, "amber_bottle", "plastic_black"),
        (0.63, 0.27, 1.614, 0.042, 0.108, "saline_glass", "plastic_red"),
        (0.91, 0.23, 1.614, 0.047, 0.144, "amber_bottle", "enamel_white_clinic"),
    )
    for i, (jx, jy, z, radius, height, bottle, cap) in enumerate(jars, start=1):
        shoulder = z + height * 0.85
        objs.append(H.cyl(f"ReagentBottle{i}", (jx, jy, z), (jx, jy, shoulder), radius, bottle, seg=14, bevel=0.003))
        objs.append(H.cyl(f"ReagentNeck{i}", (jx, jy, shoulder), (jx, jy, z + height), radius, bottle, seg=14, r2=radius * 0.47))
        objs.append(H.cyl(f"ReagentCap{i}", (jx, jy, z + height), (jx, jy, z + height + 0.018),
                          radius * 0.55, cap, seg=12, bevel=0.0015))
        objs.append(H.box(f"ReagentLabel{i}", (jx, jy - radius + 0.004, z + height * 0.40),
                          (radius * 0.94, 0.010, height * 0.30), "paper", bevel=0.002))
    return objs


def export_lab_bench_set(render=False):
    return V2.export_v2_asset("CTCC_PROP_LabBenchSet", build_lab_bench_set,
                              {"CAMPUS2_LabBench": {"res": 2048, "bake_r": True, "parts": None}},
                              make_lods=True, render=render, ao_samples=8, cam_dir=(0.95, -1.90, 1.15))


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

    k_ad = AD.Kit("hero")
    safe = []
    # Heavy 1990s Vietnamese olive-grey steel document safe (0.62m x 0.56m x 0.96m) w/ vault hinges, dial & 3-spoke wheel!
    safe.append(H.box("SafeBody", (0.0, 0.0, 0.51), (0.62, 0.56, 0.90), "ind_olive_machinery", bevel=0.014, seg=2))
    safe.append(H.box("SafeFoot", (0.0, 0.0, 0.045), (0.65, 0.59, 0.055), "b1_corroded_steel", bevel=0.008, seg=2))
    for cx in (-0.25, 0.25):
        for cy in (-0.22, 0.22):
            safe.append(H.cyl(f"SafeWheel_{cx:+.2f}_{cy:+.2f}", (cx - 0.018, cy, 0.022), (cx + 0.018, cy, 0.022), 0.022, "b1_corroded_steel", seg=16))
    AD.rect_ring(k_ad, safe, "SafeFrontBezel", 0.0, -0.282, 0.51, 0.60, 0.88, 0.036, 0.020, "ind_olive_machinery", bevel=0.005, seg=2, side="Y")
    safe.append(H.box("SafeDoorSeam", (0.0, -0.280, 0.51), (0.552, 0.010, 0.852), "plastic_black", bevel=0.002))
    safe.append(H.box("SafeDoor", (0.0, -0.296, 0.51), (0.535, 0.042, 0.835), "ind_olive_machinery", bevel=0.010, seg=2))
    AD.rect_ring(k_ad, safe, "SafeDoorBead", 0.0, -0.318, 0.51, 0.495, 0.795, 0.016, 0.008, "ind_olive_machinery", bevel=0.003, seg=2, side="Y")
    # Heavy bolted external cast-iron vault hinges on left stile
    for hz in (0.24, 0.78):
        AD.hinge(k_ad, safe, f"SafeHinge_{hz:.2f}", (-0.282, -0.312, hz), axis="Z", length=0.095,
                 leaf_dir=(1, 0, 0), knuckle_r=0.014, leaf_w=0.036, leaf_t=0.008, mat="b1_corroded_steel",
                 pin_mat="ext_moto_chrome", knuckles=3, face_dir=(0, -1, 0))
    # Graduated chrome combination dial + knurled grip ring + keylock cylinder + 3-spoke vault handle!
    safe.append(H.cyl("SafeDialRing", (-0.04, -0.316, 0.60), (-0.04, -0.332, 0.60), 0.068, "ext_moto_chrome", seg=28, bevel=0.003))
    safe.append(H.cyl("SafeDialFace", (-0.04, -0.330, 0.60), (-0.04, -0.338, 0.60), 0.056, "plastic_black", seg=24))
    AD.knurled_collar(k_ad, safe, "SafeDialKnob", (-0.04, -0.338, 0.60), (-0.04, -0.362, 0.60), 0.038,
                      "ext_moto_chrome", seg=22, ribs=16)
    safe.append(H.cyl("SafeKeyEsc", (-0.04, -0.316, 0.46), (-0.04, -0.330, 0.46), 0.024, "brass", seg=18, bevel=0.002))
    safe.append(H.box("SafeKeySlot", (-0.04, -0.331, 0.46), (0.006, 0.004, 0.022), "plastic_black", bevel=0.0))
    # 3-spoke vault locking handle on right
    safe.append(H.cyl("SafeHandleRose", (0.145, -0.316, 0.50), (0.145, -0.334, 0.50), 0.036, "ext_moto_chrome", seg=20, bevel=0.003))
    safe.append(H.cyl("SafeHandleHub", (0.145, -0.334, 0.50), (0.145, -0.372, 0.50), 0.022, "ext_moto_chrome", seg=18, bevel=0.003))
    for k_sp in range(3):
        ang = math.radians(k_sp * 120 - 30)
        ex, ez = 0.145 + math.cos(ang) * 0.105, 0.50 + math.sin(ang) * 0.105
        safe.append(H.cyl(f"SafeSpoke_{k_sp}", (0.145, -0.362, 0.50), (ex, -0.362, ez), 0.010, "ext_moto_chrome", seg=12))
        safe.append(H.sphere(f"SafeSpokeTip_{k_sp}", (ex, -0.362, ez), (0.026, 0.026, 0.026), "plastic_black", seg=12, rings=8))
    AD.label_plate(k_ad, safe, "SafeBrandPlate", (0.0, -0.320, 0.80), (0.20, 0.056), mat="brass",
                   normal=(0, -1, 0), thickness=0.003, rivets=True, rivet_mat="ext_moto_chrome")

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
    """Authentic 1987-2005 Vietnamese district hospital K-F plant machinery — museum-grade industrial detail."""
    boiler = []
    # Horizontal riveted cast-iron hospital steam boiler (2.4m x 1.35m x 2.38m) w/ firebox wheel, sight glass, header valves!
    boiler.append(H.box("BoilerPlinth", (0.0, 0.0, 0.14), (2.28, 1.26, 0.28), "ext_concrete_washed", bevel=0.012))
    boiler.append(H.cyl("BoilerDrum", (-1.05, 0.0, 0.98), (1.05, 0.0, 0.98), 0.56, "b1_corroded_steel", seg=24))
    for rx in (-0.75, -0.25, 0.25, 0.75):
        boiler.append(H.cyl(f"BoilerBand_{rx:+.2f}", (rx - 0.025, 0.0, 0.98), (rx + 0.025, 0.0, 0.98), 0.578, "ext_iron_wrought", seg=24))
    boiler.append(H.cyl("BoilerSmokebox", (-1.05, 0.0, 0.98), (-1.30, 0.0, 0.98), 0.54, "ext_iron_wrought", seg=20))
    boiler.append(H.cyl("BoilerFlueStack", (-1.14, 0.0, 1.48), (-1.14, 0.0, 2.48), 0.21, "b1_corroded_steel", seg=16))
    boiler.append(H.cyl("BoilerSteamDome", (0.18, 0.0, 1.48), (0.18, 0.0, 1.84), 0.19, "pipe_insul_canvas", seg=16))
    boiler.append(H.pipe("SteamHeader", [(0.18, 0.0, 1.84), (0.18, 0.0, 2.22), (0.85, 0.0, 2.22), (0.85, 0.0, 1.56)], 0.055, "pipe_insul_canvas", res=4))
    # Red cast-iron gate handwheel on top steam header
    wh_p = [(0.085, -0.012), (0.105, -0.012), (0.105, 0.012), (0.085, 0.012), (0.085, -0.012)]
    boiler.append(H.lathe("BoilerValveWheel", wh_p, (0.52, -0.14, 2.22), "enamel_red", seg=16, rot=(math.radians(90), 0, 0)))
    boiler.append(H.cyl("BoilerValveStem", (0.52, 0.0, 2.22), (0.52, -0.14, 2.22), 0.018, "brass", seg=10))
    boiler.append(H.box("FireboxDoor", (1.06, 0.0, 0.86), (0.08, 0.48, 0.50), "ext_iron_wrought", bevel=0.008))
    boiler.append(H.box("AshPitDoor", (1.06, 0.0, 0.44), (0.07, 0.42, 0.22), "ext_iron_wrought", bevel=0.006))
    boiler.append(H.cyl("SightGlass", (1.09, -0.30, 0.96), (1.09, -0.30, 1.28), 0.016, "saline_glass", seg=10))
    boiler.append(H.cyl("BoilerGauge", (1.08, 0.30, 1.24), (1.15, 0.30, 1.24), 0.082, "brass", seg=16))
    boiler.append(H.print_quad("BoilerGaugeFace", (1.155, 0.30, 1.24), (0.13, 0.13), "X", "print:dials_instruments_atlas", uv_rect=(0.01, 0.51, 0.49, 0.99), facing=1))

    gen = []
    # 150kVA Industrial Backup Diesel Generator Skid — Louvered Access Doors, Exhaust Muffler, Day Tank & Analog Panel!
    gen.append(H.box("GenSkid", (0.0, 0.0, 0.10), (2.56, 1.16, 0.20), "b1_corroded_steel", bevel=0.010))
    gen.append(H.box("GenCanopy", (0.0, 0.0, 0.86), (2.36, 1.04, 1.32), "ind_olive_machinery", bevel=0.014))
    gen.append(H.box("GenRoofCap", (0.0, 0.0, 1.54), (2.42, 1.10, 0.055), "b1_corroded_steel", bevel=0.008))
    # Side recessed hinged engine access doors + horizontal louver vents + chrome T-latches on BOTH long sides!
    for side in (-1.0, 1.0):
        sy = side * 0.526
        for dx in (-0.64, 0.02, 0.68):
            gen.append(H.box(f"GenDoor_{side:+.0f}_{dx:+.2f}", (dx, sy, 0.88), (0.58, 0.022, 0.96), "ind_olive_machinery", bevel=0.006))
            gen.append(H.box(f"GenLatch_{side:+.0f}_{dx:+.2f}", (dx + 0.22, sy + side * 0.018, 0.86), (0.04, 0.024, 0.11), "ext_moto_chrome", bevel=0.003))
            for lv in range(5):
                gen.append(H.box(f"GenLouv_{side:+.0f}_{dx:+.2f}_{lv}", (dx, sy + side * 0.014, 0.62 + lv * 0.065), (0.42, 0.012, 0.024), "plastic_black", bevel=0.002))
    # Front radiator core grille louvers (-X)
    gen.append(H.box("GenRadiator", (-1.19, 0.0, 0.86), (0.06, 0.84, 0.98), "plastic_black", bevel=0.006))
    for rz in range(8):
        gen.append(H.box(f"RadBar_{rz}", (-1.224, 0.0, 0.44 + rz * 0.12), (0.016, 0.80, 0.024), "b1_corroded_steel", bevel=0.002))
    # Top cylindrical acoustic exhaust silencer drum + vertical stack + flex bellows!
    gen.append(H.cyl("GenMuffler", (-0.52, 0.0, 1.72), (0.42, 0.0, 1.72), 0.17, "b1_corroded_steel", seg=18))
    gen.append(H.cyl("GenExhaust", (0.45, 0.0, 1.54), (0.45, 0.0, 2.38), 0.068, "b1_corroded_steel", seg=12))
    gen.append(H.pipe("GenExhaustBend", [(0.42, 0.0, 1.72), (0.45, 0.0, 1.72), (0.45, 0.0, 1.98)], 0.065, "b1_corroded_steel", res=3))
    # Rear control console w/ 2 analog gauges, emergency stop button & HV warning sign (+X)
    gen.append(H.box("GenControlPanel", (1.20, 0.0, 1.06), (0.08, 0.56, 0.54), "enamel_white_clinic", bevel=0.006))
    for gy in (-0.14, 0.14):
        gen.append(H.print_quad(f"GenDial_{gy:+.2f}", (1.245, gy, 1.18), (0.16, 0.16), "X", "print:dials_instruments_atlas", uv_rect=(0.01, 0.51, 0.49, 0.99), facing=1))
    gen.append(H.cyl("GenEStop", (1.24, 0.0, 0.92), (1.28, 0.0, 0.92), 0.032, "enamel_red", seg=12))
    gen.append(H.print_quad("GenHV", (0.68, -0.542, 1.18), (0.24, 0.24), "Y", "print:labels_medical_atlas", uv_rect=(0.26, 0.26, 0.49, 0.49), facing=-1))
    gen.append(H.box("GenHazard", (0.0, -0.532, 0.24), (2.26, 0.02, 0.12), "hazard_stripes", bevel=0.002))

    k_ad = AD.Kit("hero")
    washer = []
    # Industrial hospital rotary stainless laundry washer / autoclave w/ 12-bolt chrome porthole, inner drum, louver vents & valves!
    washer.append(H.box("WashPlinth", (0.0, 0.0, 0.05), (1.30, 1.06, 0.10), "b1_corroded_steel", bevel=0.008, seg=2))
    washer.append(H.box("WashBody", (0.0, 0.0, 0.78), (1.26, 1.02, 1.40), "inox_brushed", bevel=0.014, seg=2))
    AD.rect_ring(k_ad, washer, "WashFrontBead", 0.0, -0.512, 0.68, 1.18, 1.08, 0.024, 0.014, "inox_brushed", bevel=0.004, seg=2, side="Y")
    # Heavy bolted chrome porthole flange w/ 12 perimeter hex bolts, rubber gasket & recessed inner perforated drum!
    washer.append(H.cyl("WashDoorCollar", (0.0, -0.512, 0.76), (0.0, -0.545, 0.76), 0.385, "inox_brushed", seg=32, bevel=0.004))
    washer.append(H.cyl("WashDoorGasket", (0.0, -0.542, 0.76), (0.0, -0.555, 0.76), 0.365, "rubber", seg=32))
    washer.append(H.cyl("WashDoorRing", (0.0, -0.550, 0.76), (0.0, -0.592, 0.76), 0.355, "ext_moto_chrome", seg=32, bevel=0.005))
    washer.append(H.cyl("WashDoorGlass", (0.0, -0.578, 0.76), (0.0, -0.598, 0.76), 0.268, "saline_glass", seg=28))
    washer.append(H.cyl("WashInnerDrum", (0.0, -0.552, 0.76), (0.0, -0.574, 0.76), 0.258, "b1_corroded_steel", seg=24))
    for bi in range(12):
        ang = bi * math.tau / 12.0
        bx, bz = math.cos(ang) * 0.322, 0.76 + math.sin(ang) * 0.322
        washer.append(H.cyl(f"WashPortBolt_{bi}", (bx, -0.590, bz), (bx, -0.606, bz), 0.011, "satin_inox", seg=6))
    AD.hinge(k_ad, washer, "WashDoorHinge", (-0.375, -0.555, 0.76), axis="Z", length=0.18,
             leaf_dir=(1, 0, 0), knuckle_r=0.016, leaf_w=0.042, leaf_t=0.010, mat="ext_moto_chrome",
             pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    washer.append(H.box("WashLatchBase", (0.365, -0.572, 0.76), (0.068, 0.045, 0.16), "ext_moto_chrome", bevel=0.006, seg=2))
    washer.append(H.pipe("WashLatchBar", [
        (0.365, -0.595, 0.82), (0.405, -0.630, 0.81), (0.405, -0.630, 0.71), (0.365, -0.595, 0.70)
    ], 0.012, "ext_moto_chrome", res=5))
    # Upper control panel w/ knurled selector dials, pilot lamps, gauge & soap dispenser hopper on top!
    washer.append(H.box("WashPanel", (0.0, -0.522, 1.33), (1.14, 0.048, 0.24), "ind_pump_blue", bevel=0.008, seg=2))
    for kx in (-0.42, -0.22, 0.22, 0.42):
        AD.knurled_collar(k_ad, washer, f"WashKnob_{kx:+.2f}", (kx, -0.544, 1.33), (kx, -0.578, 1.33), 0.028,
                          "plastic_black", seg=18, ribs=12)
        washer.append(H.cyl(f"WashKnobCap_{kx:+.2f}", (kx, -0.576, 1.33), (kx, -0.584, 1.33), 0.018, "ext_moto_chrome", seg=16))
    for lx, lcol in ((-0.52, "enamel_red"), (0.52, "bio_green")):
        washer.append(H.cyl(f"WashPilot_{lx:+.2f}", (lx, -0.544, 1.33), (lx, -0.562, 1.33), 0.014, lcol, seg=14))
    washer.append(H.cyl("WashGaugeRim", (0.0, -0.542, 1.33), (0.0, -0.560, 1.33), 0.084, "ext_moto_chrome", seg=24))
    washer.append(H.print_quad("WashGauge", (0.0, -0.562, 1.33), (0.14, 0.14), "Y", "print:dials_instruments_atlas", uv_rect=(0.01, 0.51, 0.49, 0.99), facing=-1))
    washer.append(H.box("WashSoapHopper", (-0.36, -0.22, 1.52), (0.28, 0.24, 0.10), "inox_brushed", bevel=0.008, seg=2))
    washer.append(H.cyl("WashSoapHandle", (-0.44, -0.34, 1.55), (-0.28, -0.34, 1.55), 0.009, "ext_moto_chrome", seg=12))
    # Rear steam & hot water supply pipes with flanged gate valves & handwheels
    wh_w = [(0.055, -0.009), (0.072, -0.009), (0.072, 0.009), (0.055, 0.009), (0.055, -0.009)]
    for px, col in ((-0.32, "enamel_red"), (0.32, "ind_pump_blue")):
        washer.append(H.pipe(f"WashPipe_{px:+.2f}", [(px, 0.51, 1.15), (px, 0.65, 1.15), (px, 0.65, 2.25)], 0.028, col, res=5))
        washer.append(H.cyl(f"WashFlange_{px:+.2f}", (px, 0.51, 1.15), (px, 0.54, 1.15), 0.052, "b1_corroded_steel", seg=16))
        washer.append(H.cyl(f"WashValveStem_{px:+.2f}", (px, 0.65, 1.58), (px + (0.10 if px > 0 else -0.10), 0.65, 1.58), 0.012, "brass", seg=12))
        washer.append(H.lathe(f"WashValveWheel_{px:+.2f}", wh_w, (px + (0.10 if px > 0 else -0.10), 0.65, 1.58), col, seg=18, rot=(0, math.radians(90), 0)))

    kettle = []
    # Authentic Vietnamese hospital stainless jacketed steam cauldron + hinged domed lid + brass spigot + cluttered prep table!
    for a in (0, 120, 240):
        rad = math.radians(a)
        lx, ly = -0.55 + math.cos(rad) * 0.34, math.sin(rad) * 0.34
        kettle.append(H.cyl(f"KettleLeg_{a}", (lx, ly, 0.0), (lx, ly, 0.40), 0.036, "b1_corroded_steel", seg=10))
        kettle.append(H.cyl(f"KettleFoot_{a}", (lx, ly, 0.0), (lx, ly, 0.03), 0.056, "b1_corroded_steel", seg=12))
    kettle.append(H.lathe("KettleVat", ((0, 0.28), (0.34, 0.29), (0.43, 0.42), (0.45, 0.94), (0.48, 0.97), (0.44, 0.97), (0.42, 0.92)),
                          (-0.55, 0.0, 0.0), "inox_brushed", seg=28))
    kettle.append(H.lathe("KettleLid", ((0, 1.10), (0.16, 1.09), (0.45, 0.98), (0.47, 0.96), (0.45, 0.95)),
                          (-0.55, 0.0, 0.0), "inox_brushed", seg=28))
    kettle.append(H.pipe("KettleLidHandle", [(-0.68, -0.34, 1.01), (-0.68, -0.42, 1.04), (-0.42, -0.42, 1.04), (-0.42, -0.34, 1.01)], 0.011, "plastic_black", res=3))
    kettle.append(H.box("KettleHinge", (-0.55, 0.46, 0.96), (0.14, 0.08, 0.10), "ext_moto_chrome", bevel=0.005))
    kettle.append(H.cyl("KettleVent", (-0.55, 0.22, 1.04), (-0.55, 0.22, 1.24), 0.045, "inox_brushed", seg=12))
    # Front brass draw-off drain spigot valve + steam pressure gauge on side!
    kettle.append(H.pipe("KettleSpigot", [(-0.55, -0.42, 0.42), (-0.55, -0.58, 0.42), (-0.55, -0.58, 0.34)], 0.022, "brass", res=3))
    kettle.append(H.box("SpigotLever", (-0.55, -0.54, 0.46), (0.11, 0.022, 0.018), "enamel_red", bevel=0.003))
    kettle.append(H.cyl("KettleGauge", (-0.98, 0.0, 0.88), (-1.04, 0.0, 0.88), 0.055, "brass", seg=14))
    # Stainless prep table populated with thick timber chopping block, soup pot, stacked aluminum trays & ladle!
    kettle.append(H.box("PrepTop", (0.58, 0.0, 0.84), (1.24, 0.76, 0.055), "inox_brushed", bevel=0.008))
    kettle.append(H.box("PrepBackRim", (0.58, 0.36, 0.92), (1.24, 0.036, 0.12), "inox_brushed", bevel=0.006))
    kettle.append(H.box("PrepShelf", (0.58, 0.0, 0.28), (1.16, 0.68, 0.035), "inox_brushed", bevel=0.004))
    for lx in (0.02, 1.14):
        for ly in (-0.34, 0.34):
            kettle.append(H.cyl(f"PrepLeg_{lx:.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx, ly, 0.84), 0.022, "inox_brushed", seg=8))
    kettle.append(H.cyl("ChopBlock", (0.28, -0.06, 0.87), (0.28, -0.06, 0.96), 0.17, "wood_light", seg=18))
    kettle.append(H.cyl("SoupPot", (0.86, 0.06, 0.87), (0.86, 0.06, 1.10), 0.145, "inox_brushed", seg=18))
    kettle.append(H.cyl("SoupPotBot", (0.34, 0.0, 0.30), (0.34, 0.0, 0.56), 0.165, "inox_brushed", seg=18))
    for k in range(5):
        kettle.append(H.box(f"TrayStack_{k}", (0.88, -0.10, 0.31 + k * 0.024), (0.34, 0.26, 0.018), "inox_brushed", bevel=0.004))
    kettle.append(H.cyl("LongLadle", (0.64, -0.22, 0.88), (0.98, 0.12, 0.88), 0.009, "ext_moto_chrome", seg=8))

    return {"SteamBoiler": boiler, "BackupGenerator": gen, "IndustrialWasher": washer, "KitchenSteamKettle": kettle}


# ======================================================================================
# 12. K-E 2F BRIEFING HALL SET (Podium, Auditorium Row Bench, Meeting Banner Backdrop)
# ======================================================================================

def build_briefing_podium():
    """Vietnamese hospital meeting/briefing hall furniture (Hội trường Giao ban K-E 2F)."""
    k_ad = AD.Kit("hero")
    podium = []
    # Stepped molded hardwood base plinth + fluted corner pilasters + sculpted pleated maroon velvet drape!
    podium.append(H.box("PodBaseLow", (0.0, 0.0, 0.035), (0.80, 0.60, 0.07), "ext_ironwood_wet", bevel=0.008, seg=2))
    podium.append(H.box("PodBaseTop", (0.0, 0.0, 0.095), (0.72, 0.52, 0.055), "ext_ironwood_wet", bevel=0.008, seg=2))
    podium.append(H.box("PodBody", (0.0, 0.0, 0.61), (0.64, 0.44, 1.00), "ext_ironwood_wet", bevel=0.010, seg=2))
    podium.append(H.box("PodCollar", (0.0, 0.0, 1.09), (0.72, 0.50, 0.055), "ext_ironwood_wet", bevel=0.008, seg=2))
    for sx in (-0.305, 0.305):
        podium.append(H.box(f"PodPilaster_{sx:+.3f}", (sx, -0.222, 0.61), (0.064, 0.030, 0.96), "wood", bevel=0.005, seg=2))
        for fi in (-0.014, 0.0, 0.014):
            podium.append(H.box(f"PodFlute_{sx:+.3f}_{fi:+.3f}", (sx + fi, -0.238, 0.61), (0.006, 0.006, 0.86), "ext_ironwood_wet", bevel=0.001))
    # Sculpted pleated maroon ceremonial velvet lectern banner + brass tassels & star emblem!
    def pod_cloth_fn(u, v):
        x = (u - 0.5) * 0.50
        y = -0.228 - 0.014 * math.sin(u * math.tau * 5.0) * (1.0 - 0.35 * v)
        z = 0.25 + v * 0.80
        return (x, y, z)
    podium.append(H.sculpted_grid("PodCloth", 24, 14, pod_cloth_fn, "cloth_maroon", thickness=0.012))
    podium.append(H.box("PodFringeBar", (0.0, -0.238, 0.25), (0.52, 0.018, 0.036), "brass", bevel=0.004, seg=2))
    for ti in range(11):
        tx = -0.225 + ti * 0.045
        podium.append(H.cyl(f"PodTassel_{ti}", (tx, -0.240, 0.195), (tx, -0.240, 0.238), 0.008, "brass", seg=10, r2=0.005))
    podium.append(H.cyl("PodEmblem", (0.0, -0.236, 0.72), (0.0, -0.252, 0.72), 0.075, "brass", seg=24, bevel=0.003))
    # Sloped reading desk + book-stop lip + open briefing dossier + pen + water glass + dual condenser mics!
    podium.append(H.box("PodDesk", (0.0, -0.02, 1.14), (0.80, 0.56, 0.048), "wood", bevel=0.009, seg=2, rot=(math.radians(10), 0, 0)))
    podium.append(H.box("PodDeskLip", (0.0, 0.245, 1.115), (0.78, 0.024, 0.038), "ext_ironwood_wet", bevel=0.004, seg=2, rot=(math.radians(10), 0, 0)))
    podium.append(H.box("PodFolder", (-0.04, -0.02, 1.174), (0.36, 0.26, 0.018), "cloth_navy", bevel=0.003, rot=(math.radians(10), 0, 0)))
    podium.append(H.box("PodNotes", (-0.04, -0.02, 1.186), (0.33, 0.23, 0.008), "paper", bevel=0.001, rot=(math.radians(10), 0, 0.04)))
    podium.append(H.cyl("PodPen", (0.14, 0.04, 1.178), (0.20, -0.08, 1.198), 0.005, "brass", seg=10))
    podium.append(H.lathe("PodWaterGlass", [(0, 0), (0.026, 0), (0.031, 0.095), (0.029, 0.095), (0.024, 0.008), (0, 0.008)],
                          (-0.29, -0.14, 1.155), "saline_glass", seg=22))
    for mx, side_s in ((0.18, 1.0), (-0.18, -1.0)):
        podium.append(H.cyl(f"PodMicBase_{mx:+.2f}", (mx, -0.14, 1.15), (mx, -0.14, 1.182), 0.024, "plastic_black", seg=16))
        podium.append(H.pipe(f"PodMic_{mx:+.2f}", [
            (mx, -0.14, 1.18), (mx * 0.85, -0.08, 1.29), (mx * 0.35, -0.01, 1.36), (mx * 0.16, 0.05, 1.38)
        ], 0.0065, "plastic_black", res=6))
        podium.append(H.sphere(f"PodMicFoam_{mx:+.2f}", (mx * 0.14, 0.06, 1.385), (0.028, 0.042, 0.028), "rubber", seg=14, rings=10))
    # Rear interior storage shelf
    podium.append(H.box("PodBackShelf", (0.0, 0.06, 0.72), (0.56, 0.34, 0.026), "wood", bevel=0.004))

    bench = []
    # 3-seat linked Vietnamese wooden/steel hospital auditorium row (1.68m x 0.54m x 0.84m)
    bench.append(H.box("RowBeam", (0.0, 0.0, 0.34), (1.56, 0.06, 0.06), "b1_corroded_steel", bevel=0.004))
    for lx in (-0.72, 0.72):
        bench.append(H.box(f"RowFoot_{lx:+.2f}", (lx, 0.0, 0.03), (0.06, 0.50, 0.06), "b1_corroded_steel", bevel=0.004))
        bench.append(H.box(f"RowLeg_{lx:+.2f}", (lx, 0.0, 0.20), (0.05, 0.08, 0.34), "b1_corroded_steel", bevel=0.004))
    for sx in (-0.54, 0.0, 0.54):
        bench.append(H.box(f"Seat_{sx:+.2f}", (sx, -0.02, 0.43), (0.48, 0.44, 0.042), "wood", bevel=0.008))
        bench.append(H.box(f"Back_{sx:+.2f}", (sx, 0.21, 0.67), (0.48, 0.038, 0.36), "wood", bevel=0.008))
        bench.append(H.box(f"SeatPad_{sx:+.2f}", (sx, -0.02, 0.456), (0.42, 0.38, 0.018), "cloth_maroon", bevel=0.006))

    banner = []
    # Sculpted pleated dark-green/maroon Vietnamese hospital conference velvet curtain + gold valance & emblem!
    banner.append(H.box("BackValance", (0.0, 0.0, 2.52), (4.60, 0.16, 0.18), "ext_ironwood_wet", bevel=0.008))
    def pleat_fn(u, v):
        x = (u - 0.5) * 4.48
        y = 0.04 + 0.048 * math.sin(u * math.tau * 11.0)
        z = 0.18 + v * 2.28
        return (x, y, z)
    banner.append(H.sculpted_grid("BackCurtainPleat", 44, 6, pleat_fn, "cloth_olive", thickness=0.016))
    banner.append(H.box("BannerStrip", (0.0, -0.025, 2.08), (3.80, 0.028, 0.36), "cloth_maroon", bevel=0.004))
    banner.append(H.cyl("EmblemDisc", (0.0, -0.02, 1.56), (0.0, -0.048, 1.56), 0.22, "brass", seg=20))

    return {"Podium": podium, "MeetingRowBench": bench, "BannerFrame": banner}


def main():
    t0 = time.time()
    only: set[str] | None = None
    if "--only" in sys.argv:
        idx = sys.argv.index("--only")
        if idx + 1 < len(sys.argv):
            only = {s.strip() for s in sys.argv[idx + 1].split(",") if s.strip()}
    def want(tag: str) -> bool:
        return only is None or tag in only

    print("=== Campus V2.0 Medical, Morgue, Clinic, Admin & Logistics Equipment Kit (2048^2) ===", flush=True)

    if want("Wheelchair"):
        V2.export_v2_asset("CTCC_PROP_HospitalWheelchair", build_hospital_wheelchair,
                           {"CAMPUS2_Wheelchair": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    if want("MorgueColdBank"):
        V2.export_v2_asset("CTCC_PROP_MorgueColdBank", build_morgue_cold_bank,
                           {"B1_MorgueColdBank": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    if want("AutopsyTable"):
        V2.export_v2_asset("CTCC_PROP_AutopsyTable", build_autopsy_table,
                           {"B1_AutopsyTable": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    if want("XRayMachine"):
        V2.export_v2_asset("CTCC_PROP_XRayMachine", build_xray_machine,
                           {"CAMPUS2_XRayMachine": {"res": 2048, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    if want("CrashCart"):
        V2.export_v2_asset("CTCC_PROP_CrashCart", build_crash_cart,
                           {"CAMPUS2_CrashCart": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    if want("ExamSet"):
        V2.export_v2_asset("CTCC_PROP_OutpatientExamSet", build_outpatient_exam_set,
                           {"CAMPUS2_ExamSet": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    if want("Pharmacy"):
        V2.export_v2_asset("CTCC_PROP_PharmacyCounter", build_pharmacy_counter,
                           {"CAMPUS2_Pharmacy": {"res": 2048, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    if want("LabBench"):
        export_lab_bench_set()
    if want("AdminSet"):
        V2.export_v2_asset("CTCC_PROP_AdminOfficeSet", build_admin_office_set,
                           {"UPPER_AdminSet": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    if want("ArchiveEquip"):
        V2.export_v2_asset("CTCC_PROP_ArchiveEquipment", build_archive_equipment,
                           {"UPPER_ArchiveEquip": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    if want("Logistics"):
        V2.export_v2_asset("CTCC_PROP_LogisticsMachinery", build_logistics_machinery,
                           {"CAMPUS2_Logistics": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)
    if want("Briefing"):
        V2.export_v2_asset("CTCC_PROP_BriefingPodium", build_briefing_podium,
                           {"CAMPUS2_Briefing": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)

    print(f"\n[CAMPUS V2 EQUIPMENT KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
