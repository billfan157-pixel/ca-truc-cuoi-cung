"""Project An Sinh — Block K-A Main Clinical Hospital Kits (Blender 4.5 Cycles PBR, DEC-WORLD-11).

Builds & Cycles-bakes 2 dedicated high-detail clinical & infrastructure kits (22 sub-assets,
paired B 2005 operational <-> R 2012 abandoned 2048x2048 PBR atlases + original Vietnamese
clinical charts/signs/X-ray films, 100% AR03 original, 0 spoilers):

  1. CTCC_REAL_MainBlockClinical -> CAMPUS2_RealMainClin (2048x2048, 10 sub-assets):
       NurseCallMasterPanel, CorridorCallDomeLight, MedGasZoneValveBox, SluiceHopperUnit,
       BedpanRackAndCloramin, WardMedicineCupboard, PhlebotomyInjectionChair,
       FourBayXRayViewbox, CleanLinenRackFolded, OnCallDutyBunkBed
  2. CTCC_REAL_MainBlockInfra    -> CAMPUS2_RealMainInfra (2048x2048, 12 sub-assets):
       EmergencyTwinSpotLight, CorridorConvexMirror, FloorDistPanelBox,
       BedheadVitalsChartBoard, OverheadMedGasPipeRun, WallExhaustFanBox,
       WardDutyRosterBoard, WallSanitizerAndGloves, MopColorCodeRack,
       PosterAnaphylaxis, PosterFloorEscape, PosterLiftRules

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_mainblock_clinical_kits.py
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


def cell4(col: int, row: int, pad: float = 0.012):
    return ((col + pad) / 4.0, (3.0 - row + pad) / 4.0, (col + 1.0 - pad) / 4.0, (4.0 - row - pad) / 4.0)


def subrect(rect, u0: float, v0: float, u1: float, v1: float):
    ru0, rv0, ru1, rv1 = rect
    du, dv = ru1 - ru0, rv1 - rv0
    return (ru0 + u0 * du, rv0 + v0 * dv, ru0 + u1 * du, rv0 + v1 * dv)


UV_NURSECALL_MASTER = cell4(0, 0)
UV_ZVB_ALARM        = cell4(1, 0)
UV_CLORAMIN_TUB     = cell4(2, 0)
UV_POISON_AB        = cell4(3, 0)
UV_DIST_PANEL       = cell4(0, 1)
UV_VITALS_CHART     = cell4(1, 1)
UV_XRAY_AB          = cell4(2, 1)
UV_XRAY_CD          = cell4(3, 1)
UV_WARD_ROSTER      = cell4(0, 2)
UV_MED_LABELS       = cell4(1, 2)
UV_SANITIZER_ALL    = cell4(2, 2)
UV_MOP_RULES        = cell4(3, 2)
UV_GAS_BANDS        = cell4(0, 3)
UV_SALINE_CARTON    = cell4(1, 3)
UV_ZVB_GLASS        = cell4(2, 3)
UV_SLUICE_RULES     = cell4(3, 3)

ATLAS = "print:labels_mainblock_clinical_atlas"


def pq(name: str, cx: float, cy: float, cz: float, w: float, h: float, uv, normal: str = "-Y"):
    if normal == "-Y":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Y", ATLAS, uv_rect=uv, facing=-1)
    if normal == "+Z":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Z", ATLAS, uv_rect=uv, facing=1)
    if normal == "+X":
        return H.print_quad(name, (cx, cy, cz), (w, h), "X", ATLAS, uv_rect=uv, facing=1)
    return H.print_quad(name, (cx, cy, cz), (w, h), "X", ATLAS, uv_rect=uv, facing=-1)


# ======================================================================================
# KIT 1: CTCC_REAL_MainBlockClinical (10 High-Detail Clinical Sub-Assets)
# ======================================================================================

def build_mainblock_clinical_kit():
    # 1. NurseCallMasterPanel — Wall-mounted Nurse Call Master Console (back at y=0, front -Y)
    nc = []
    nc.append(H.box("NCBack", (0, -0.020, 0), (0.48, 0.04, 0.36), "enamel_white_clinic", bevel=0.008))
    nc.append(H.box("NCBezel", (0, -0.048, 0.01), (0.44, 0.026, 0.32), "ind_olive_machinery", bevel=0.006))
    nc.append(pq("NCFace", 0, -0.063, 0.01, 0.40, 0.28, UV_NURSECALL_MASTER, "-Y"))
    # Side intercom handset cradle + coiled cord
    nc.append(H.box("NCCradle", (0.265, -0.036, 0.0), (0.055, 0.055, 0.22), "plastic_ivory", bevel=0.006))
    nc.append(H.cyl("NCHandsetBar", (0.275, -0.070, -0.085), (0.275, -0.070, 0.085), 0.015, "plastic_ivory", seg=12))
    for hz in (-0.085, 0.085):
        nc.append(H.cyl(f"NCHandsetCup_{hz:+.2f}", (0.275, -0.050, hz), (0.275, -0.085, hz), 0.028, "plastic_ivory", seg=14))
    nc.append(H.pipe("NCCord", [
        (0.24, -0.04, -0.14), (0.27, -0.05, -0.22), (0.29, -0.07, -0.17), (0.275, -0.07, -0.095)
    ], 0.005, "plastic_black", res=4))
    nc.append(H.cyl("NCConduit", (-0.12, -0.018, 0.18), (-0.12, -0.018, 0.56), 0.010, "galv_conduit", seg=10))

    # 2. CorridorCallDomeLight — Ward doorway corridor call indicator dome (back at y=0)
    dome = []
    dome.append(H.box("DomeBase", (0, -0.014, 0), (0.14, 0.028, 0.14), "enamel_white_clinic", bevel=0.006))
    dome.append(H.box("DomeCollar", (0, -0.030, 0), (0.108, 0.018, 0.108), "satin_inox", bevel=0.004))
    # Two-tier translucent white & red nurse-call indicator dome
    dome.append(H.sphere("DomeWhite", (0, -0.048, -0.022), (0.086, 0.072, 0.052), "enamel_white_clinic", seg=16, rings=10))
    dome.append(H.sphere("DomeRed", (0, -0.052, 0.024), (0.086, 0.076, 0.050), "enamel_red", seg=16, rings=10))

    # 3. MedGasZoneValveBox — TCVN 8022-1 Medical Gas Zone Valve Box + Pressure Alarm (back at y=0)
    zvb = []
    # Main white recessed steel valve cabinet (recessed back so 3 copper pipes, valves & gauges sit proud & crisp inside!)
    zvb.append(H.box("ZVBBody", (0, -0.025, -0.04), (0.56, 0.05, 0.44), "enamel_white_clinic", bevel=0.006))
    zvb.append(H.box("ZVBRecess", (0, -0.052, -0.04), (0.48, 0.012, 0.36), "b1_corroded_steel", bevel=0.003))
    # Box perimeter side walls enclosing the valve recess
    for sx in (-0.262, 0.262):
        zvb.append(H.box(f"ZVBSide_{sx:+.3f}", (sx, -0.095, -0.04), (0.036, 0.11, 0.44), "enamel_white_clinic", bevel=0.004))
    for sz in (-0.242, 0.162):
        zvb.append(H.box(f"ZVBTopBot_{sz:+.3f}", (0, -0.095, sz), (0.56, 0.11, 0.036), "enamel_white_clinic", bevel=0.004))
    # 3 vertical copper medical gas pipes (O2 green, VAC blue, AIR yellow) with ball valves & circular gauges
    for gx, gmat in ((-0.14, "oxygen_green"), (0.0, "plastic_blue"), (0.14, "yellow_hazard")):
        zvb.append(H.cyl(f"ZVBPipe_{gx:+.2f}", (gx, -0.088, -0.34), (gx, -0.088, 0.56), 0.014, "copper_pipe", seg=12))
        zvb.append(H.cyl(f"ZVBCollar_{gx:+.2f}", (gx, -0.088, -0.14), (gx, -0.088, -0.02), 0.021, gmat, seg=12))
        # Quarter-turn valve lever handle
        zvb.append(H.box(f"ZVBHandle_{gx:+.2f}", (gx + 0.028, -0.118, -0.08), (0.072, 0.014, 0.016), gmat, bevel=0.003))
        # Circular analog pressure gauge above valve
        zvb.append(H.cyl(f"ZVBGaugeRim_{gx:+.2f}", (gx, -0.098, 0.05), (gx, -0.126, 0.05), 0.036, "satin_inox", seg=16))
        zvb.append(H.cyl(f"ZVBGaugeFace_{gx:+.2f}", (gx, -0.126, 0.05), (gx, -0.129, 0.05), 0.030, "enamel_white_clinic", seg=16))
        zvb.append(H.box(f"ZVBGaugeNeedle_{gx:+.2f}", (gx + 0.008, -0.132, 0.056), (0.022, 0.004, 0.004), "enamel_red", rot=(0, 0.45, 0)))
    # Front break-glass perimeter bezel + upper pressure alarm panel mounted PROUD in front of the 3 riser pipes!
    for sx in (-0.255, 0.255):
        zvb.append(H.box(f"ZVBStile_{sx:+.2f}", (sx, -0.152, -0.04), (0.048, 0.016, 0.44), "enamel_red", bevel=0.003))
    for sz in (-0.240, 0.160):
        zvb.append(H.box(f"ZVBRail_{sz:+.2f}", (0, -0.152, sz), (0.56, 0.016, 0.044), "enamel_red", bevel=0.003))
    zvb.append(pq("ZVBGlassWarn", 0, -0.162, -0.185, 0.44, 0.085, subrect(UV_ZVB_GLASS, 0.06, 0.04, 0.94, 0.28), "-Y"))
    # Upper Area Alarm module (extends cleanly to y=-0.168 in front of copper risers at y=-0.088!)
    zvb.append(H.box("ZVBAlarmBox", (0, -0.088, 0.34), (0.48, 0.16, 0.28), "enamel_white_clinic", bevel=0.008))
    zvb.append(pq("ZVBAlarmFace", 0, -0.170, 0.34, 0.42, 0.24, UV_ZVB_ALARM, "-Y"))

    # 4. SluiceHopperUnit — Dirty Utility Bedpan Sluice Hopper + Pressure Spray (floor Z=0, back near +Y)
    sl = []
    # Stainless floor/wall pedestal + deep flanged ceramic/inox hopper bowl
    sl.append(H.box("SlBase", (0, 0.05, 0.24), (0.44, 0.38, 0.48), "inox_brushed", bevel=0.008))
    sl.append(H.cyl("SlTrapPipe", (0, 0.02, 0.0), (0, 0.02, 0.36), 0.062, "galv_conduit", seg=16))
    sl.append(H.box("SlDeck", (0, 0.0, 0.72), (0.64, 0.56, 0.34), "inox_brushed", bevel=0.012))
    sl.append(H.box("SlBowlCavity", (0, -0.01, 0.78), (0.52, 0.44, 0.24), "b1_corroded_steel", bevel=0.008))
    # Internal hinged stainless grating bars for resting bedpans
    for gx in (-0.16, -0.08, 0.0, 0.08, 0.16):
        sl.append(H.cyl(f"SlGrate_{gx:+.2f}", (gx, -0.20, 0.875), (gx, 0.18, 0.875), 0.007, "satin_inox", seg=8))
    # Rear stainless splashback + high cistern tank + flush lever + gooseneck faucet + pressure spray hose!
    sl.append(H.box("SlSplash", (0, 0.255, 1.18), (0.64, 0.045, 0.62), "inox_brushed", bevel=0.006))
    sl.append(H.box("SlCistern", (0, 0.19, 1.56), (0.44, 0.18, 0.32), "enamel_white_clinic", bevel=0.010))
    sl.append(H.cyl("SlFlushPipe", (0, 0.21, 0.89), (0, 0.21, 1.40), 0.022, "satin_inox", seg=12))
    sl.append(H.box("SlFlushLever", (0.25, 0.12, 1.56), (0.12, 0.022, 0.022), "satin_inox", bevel=0.003))
    sl.append(H.pipe("SlFaucet", [
        (-0.14, 0.22, 1.02), (-0.14, 0.10, 1.16), (-0.14, 0.00, 1.12), (-0.14, -0.02, 1.04)
    ], 0.011, "satin_inox", res=6))
    sl.append(H.pipe("SlSprayHose", [
        (0.18, 0.22, 1.04), (0.26, 0.14, 0.84), (0.24, 0.06, 0.72), (0.18, 0.16, 0.96)
    ], 0.008, "rubber", res=6))
    sl.append(H.cyl("SlSprayNozzle", (0.18, 0.16, 0.96), (0.18, 0.12, 1.08), 0.016, "satin_inox", seg=12))
    sl.append(pq("SlProtocol", 0, 0.230, 1.24, 0.36, 0.34, UV_SLUICE_RULES, "-Y"))

    # 5. BedpanRackAndCloramin — Inox Bedpan/Urinal Drying Rack + Cloramin B 0.5% Disinfection Tub (floor Z=0)
    bp = []
    # Left side: tubular inox 2-tier drying rack (x=-0.26)
    for sx in (-0.54, -0.02):
        for sy in (-0.18, 0.18):
            bp.append(H.cyl(f"BPLeg_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 1.24), 0.012, "inox_brushed", seg=10))
    for tz in (0.38, 0.78, 1.16):
        bp.append(H.box(f"BPFrame_{tz:.2f}", (-0.28, 0, tz), (0.54, 0.38, 0.022), "inox_brushed", bevel=0.004))
    # 4 contoured stainless bedpans resting tilted on middle & upper tiers
    for idx, bx in enumerate((-0.44, -0.28, -0.12)):
        bp.append(H.cyl(f"BedpanA_{idx}", (bx, -0.02, 0.80), (bx, 0.08, 0.98), 0.115, "satin_inox", seg=18, r2=0.095))
        bp.append(H.cyl(f"BedpanB_{idx}", (bx, 0.0, 0.40), (bx, 0.06, 0.54), 0.055, "saline_glass", seg=14, r2=0.032))
    # Right side: large lidded Cloramin B 0.5% soaking tub (x=+0.28)
    bp.append(H.box("ClorTub", (0.28, 0.0, 0.27), (0.46, 0.38, 0.54), "plastic_blue", bevel=0.020))
    bp.append(H.box("ClorLid", (0.28, 0.0, 0.555), (0.49, 0.41, 0.042), "yellow_hazard", bevel=0.012))
    bp.append(H.box("ClorHandle", (0.28, 0.0, 0.590), (0.14, 0.036, 0.026), "rubber", bevel=0.005))
    bp.append(pq("ClorLabel", 0.28, -0.193, 0.29, 0.38, 0.36, UV_CLORAMIN_TUB, "-Y"))

    # 6. WardMedicineCupboard — Standing 2-Door Glazed Clinical Medicine Cabinet + Poison A-B Box (floor Z=0)
    mc = []
    mw, md, mh = 0.98, 0.42, 1.82
    for sx in (-0.44, 0.44):
        for sy in (-0.17, 0.17):
            mc.append(H.cyl(f"MCFoot_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.10), 0.016, "satin_inox", seg=10))
    # Lower solid enclosed supply compartment (z=0.10..0.76)
    mc.append(H.box("MCLowerBody", (0, 0.0, 0.43), (mw, md, 0.66), "enamel_white_clinic", bevel=0.008))
    for sx in (-0.235, 0.235):
        mc.append(H.box(f"MCLowDoor_{sx:+.2f}", (sx, -md * 0.5 - 0.008, 0.43), (0.45, 0.020, 0.60), "hospital_enamel_mint", bevel=0.005))
        mc.append(H.box(f"MCLowPull_{sx:+.2f}", (sx + (-0.16 if sx > 0 else 0.16), -md * 0.5 - 0.024, 0.54), (0.018, 0.022, 0.095), "satin_inox", bevel=0.003))
    # Upper glazed showcase body (back + sides + top + 4 shelves)
    mc.append(H.box("MCBack", (0, md * 0.5 - 0.015, 1.29), (mw, 0.030, 1.06), "enamel_white_clinic", bevel=0.004))
    mc.append(H.box("MCTop", (0, 0.0, mh - 0.018), (mw + 0.02, md + 0.02, 0.036), "enamel_white_clinic", bevel=0.006))
    for sx in (-mw * 0.5 + 0.018, mw * 0.5 - 0.018):
        mc.append(H.box(f"MCSide_{sx:+.2f}", (sx, 0.0, 1.29), (0.036, md, 1.06), "enamel_white_clinic", bevel=0.004))
    # 3 interior shelves stocked with medicine cartons, amber bottles, saline bottles & locked Poison A-B inner box!
    for si, sz in enumerate((0.80, 1.08, 1.36, 1.60)):
        mc.append(H.box(f"MCShelf_{si}", (0, 0.01, sz), (mw - 0.06, md - 0.06, 0.018), "enamel_white_clinic", bevel=0.002))
    # Stocked bottles & drug cartons
    box_mats = ("plastic_blue", "bio_green", "enamel_red", "yellow_hazard", "enamel_white_clinic", "hospital_enamel_mint")
    for k in range(7):
        bx = -0.36 + k * 0.115
        mc.append(H.box(f"MedBox1_{k}", (bx, 0.02, 1.44), (0.082, 0.14, 0.12), box_mats[k % len(box_mats)], bevel=0.004))
    for k in range(6):
        bx = -0.34 + k * 0.11
        mc.append(H.cyl(f"MedVial_{k}", (bx, -0.02, 1.09), (bx, -0.02, 1.22), 0.028, "amber_bottle" if k % 2 == 0 else "saline_glass", seg=12))
    # Lower visible shelf: 4 standing 500ml saline bottles + Locked Red/White Poison A-B strongbox!
    for k in range(4):
        bx = -0.36 + k * 0.105
        mc.append(H.cyl(f"SalineBtl_{k}", (bx, 0.0, 0.81), (bx, 0.0, 1.01), 0.038, "saline_glass", seg=14))
        mc.append(H.cyl(f"SalineCap_{k}", (bx, 0.0, 1.01), (bx, 0.0, 1.035), 0.022, "plastic_blue", seg=10))
    mc.append(H.box("PoisonBox", (0.24, 0.02, 0.94), (0.34, 0.28, 0.24), "enamel_white_clinic", bevel=0.006))
    mc.append(H.box("PoisonTrim", (0.24, -0.122, 0.94), (0.34, 0.012, 0.24), "enamel_red", bevel=0.003))
    mc.append(pq("PoisonLbl", 0.24, -0.130, 0.94, 0.29, 0.20, UV_POISON_AB, "-Y"))
    # Upper glass door stiles/rails (open-framed so stocked interior reads cleanly!)
    for sx in (-0.465, -0.018, 0.018, 0.465):
        mc.append(H.box(f"MCStile_{sx:+.3f}", (sx, -md * 0.5 + 0.012, 1.29), (0.034, 0.024, 1.02), "hospital_enamel_mint", bevel=0.003))
    for sz in (0.785, 1.790):
        mc.append(H.box(f"MCRail_{sz:.3f}", (0, -md * 0.5 + 0.012, sz), (mw - 0.02, 0.024, 0.036), "hospital_enamel_mint", bevel=0.003))
    mc.append(pq("MCCategoryList", -0.235, -md * 0.5 - 0.020, 0.43, 0.32, 0.34, UV_MED_LABELS, "-Y"))

    # 7. PhlebotomyInjectionChair — Vietnamese Inox Blood-Draw & Injection Chair w/ Dual Arm Trays (floor Z=0)
    ch = []
    for sx in (-0.24, 0.24):
        for sy in (-0.23, 0.23):
            ch.append(H.cyl(f"ChLeg_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.46), 0.015, "inox_brushed", seg=10))
            ch.append(H.cyl(f"ChFoot_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.022), 0.020, "rubber", seg=10))
        ch.append(H.cyl(f"ChBackPost_{sx:.2f}", (sx, 0.23, 0.46), (sx, 0.26, 0.92), 0.014, "inox_brushed", seg=10))
    ch.append(H.box("ChSeat", (0, 0.0, 0.485), (0.50, 0.46, 0.075), "clinic_teal_vinyl", bevel=0.018))
    ch.append(H.box("ChBackrest", (0, 0.245, 0.76), (0.48, 0.070, 0.34), "clinic_teal_vinyl", bevel=0.016, rot=(-0.10, 0, 0)))
    # Dual height-adjustable padded injection armrests + small stainless tray on right arm!
    for sx in (-0.31, 0.31):
        ch.append(H.cyl(f"ArmPost_{sx:+.2f}", (sx, -0.02, 0.44), (sx, -0.02, 0.72), 0.013, "satin_inox", seg=10))
        ch.append(H.cyl(f"ArmCross_{sx:+.2f}", (sx * 0.78, -0.02, 0.46), (sx, -0.02, 0.46), 0.012, "inox_brushed", seg=10))
        ch.append(H.box(f"ArmPad_{sx:+.2f}", (sx, -0.06, 0.745), (0.14, 0.42, 0.048), "clinic_teal_vinyl", bevel=0.012))
    ch.append(H.box("ArmCaddy", (0.31, -0.32, 0.755), (0.16, 0.12, 0.032), "satin_inox", bevel=0.005))

    # 8. FourBayXRayViewbox — 4-Panel Wall X-Ray Film Illuminator for Briefing & Duty Rooms (back at y=0)
    xv = []
    vw, vh = 1.54, 0.56
    xv.append(H.box("XVBody", (0, -0.055, 0), (vw, 0.11, vh), "enamel_white_clinic", bevel=0.008))
    xv.append(H.box("XVTopTrim", (0, -0.115, vh * 0.5 - 0.024), (vw, 0.022, 0.046), "satin_inox", bevel=0.004))
    xv.append(H.box("XVBotTrim", (0, -0.115, -vh * 0.5 + 0.028), (vw, 0.024, 0.056), "satin_inox", bevel=0.004))
    # 4 bay dividers + 4 bottom rocker switches + spring roller clips
    for dx in (-vw * 0.5 + 0.016, -0.38, 0.0, 0.38, vw * 0.5 - 0.016):
        xv.append(H.box(f"XVDiv_{dx:+.2f}", (dx, -0.114, 0), (0.022, 0.018, vh), "satin_inox", bevel=0.002))
    for swx in (-0.56, -0.19, 0.19, 0.56):
        xv.append(H.box(f"XVSwitch_{swx:+.2f}", (swx, -0.130, -vh * 0.5 + 0.028), (0.032, 0.016, 0.020), "enamel_red", bevel=0.002))
    # Crisp 4 backlit fictional X-ray films (left pair Chest+Skull, right pair Spine+Knee)
    xv.append(pq("XVFilmsAB", -0.38, -0.114, 0.006, 0.72, 0.44, UV_XRAY_AB, "-Y"))
    xv.append(pq("XVFilmsCD",  0.38, -0.114, 0.006, 0.72, 0.44, UV_XRAY_CD, "-Y"))

    # 9. CleanLinenRackFolded — 4-Tier Inox Clean Linen & IV Stock Rack (floor Z=0)
    lr = []
    lw, ld, lh = 1.16, 0.46, 1.72
    for sx in (-lw * 0.5 + 0.025, lw * 0.5 - 0.025):
        for sy in (-ld * 0.5 + 0.025, ld * 0.5 - 0.025):
            lr.append(H.cyl(f"LRPost_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, lh), 0.014, "inox_brushed", seg=10))
    for tz in (0.16, 0.62, 1.08, 1.54):
        lr.append(H.box(f"LRShelf_{tz:.2f}", (0, 0, tz), (lw - 0.02, ld - 0.02, 0.024), "inox_brushed", bevel=0.004))
    # Bottom shelf: 2 labeled NaCl 0.9% IV saline cartons
    for cx in (-0.28, 0.28):
        lr.append(H.box(f"IVBox_{cx:+.2f}", (cx, 0.0, 0.34), (0.44, 0.36, 0.32), "cork_board", bevel=0.006))
        lr.append(pq(f"IVBoxLbl_{cx:+.2f}", cx, -0.183, 0.34, 0.34, 0.24, UV_SALINE_CARTON, "-Y"))
    # Tier 2: stacks of folded white hospital bedsheets & pillows
    for sx in (-0.32, 0.0, 0.32):
        for st in range(4):
            lr.append(H.box(f"Sheet_{sx:+.2f}_{st}", (sx, (st % 2) * 0.008, 0.665 + st * 0.068), (0.28, 0.34, 0.062), "doctor_blouse", bevel=0.012))
    # Tier 3: stacks of folded mint/blue hospital blankets & patient pajamas
    for sx, mat_k in ((-0.32, "curtain_mint"), (0.0, "lead_apron_blue"), (0.32, "linen_hospital")):
        for st in range(3):
            lr.append(H.box(f"Blanket_{sx:+.2f}_{st}", (sx, -(st % 2) * 0.010, 1.135 + st * 0.088), (0.28, 0.35, 0.080), mat_k, bevel=0.016))
    # Top tier: stacked clean pillows
    for sx in (-0.26, 0.26):
        lr.append(H.box(f"PillowA_{sx:+.2f}", (sx, 0, 1.61), (0.44, 0.32, 0.11), "doctor_blouse", bevel=0.032))
        lr.append(H.box(f"PillowB_{sx:+.2f}", (sx, 0.01, 1.72), (0.42, 0.30, 0.10), "linen_hospital", bevel=0.030))

    # 10. OnCallDutyBunkBed — Doctor On-Call Single Rest Bed + Nightstand (floor Z=0)
    db = []
    bw, bl = 0.94, 1.98
    for sx in (-bw * 0.5 + 0.025, bw * 0.5 - 0.025):
        db.append(H.cyl(f"DBHead_{sx:+.2f}", (sx, bl * 0.5 - 0.025, 0.0), (sx, bl * 0.5 - 0.025, 0.88), 0.018, "hospital_enamel_mint", seg=10))
        db.append(H.cyl(f"DBFoot_{sx:+.2f}", (sx, -bl * 0.5 + 0.025, 0.0), (sx, -bl * 0.5 + 0.025, 0.68), 0.018, "hospital_enamel_mint", seg=10))
    db.append(H.box("DBHeadPanel", (0, bl * 0.5 - 0.025, 0.66), (bw - 0.04, 0.032, 0.36), "laminate_oak", bevel=0.008))
    db.append(H.box("DBFootPanel", (0, -bl * 0.5 + 0.025, 0.52), (bw - 0.04, 0.032, 0.24), "laminate_oak", bevel=0.008))
    db.append(H.box("DBFrame", (0, 0.0, 0.36), (bw, bl - 0.04, 0.075), "hospital_enamel_mint", bevel=0.006))
    db.append(H.box("DBMattress", (0, 0.0, 0.465), (bw - 0.04, bl - 0.08, 0.145), "linen_hospital", bevel=0.024))
    db.append(H.box("DBPillow", (0, bl * 0.5 - 0.30, 0.585), (0.56, 0.34, 0.115), "doctor_blouse", bevel=0.034))
    db.append(H.box("DBBlanket", (0, -bl * 0.5 + 0.42, 0.575), (bw - 0.06, 0.62, 0.095), "curtain_mint", bevel=0.022))

    return {
        "NurseCallMasterPanel":     nc,
        "CorridorCallDomeLight":    dome,
        "MedGasZoneValveBox":       zvb,
        "SluiceHopperUnit":         sl,
        "BedpanRackAndCloramin":    bp,
        "WardMedicineCupboard":     mc,
        "PhlebotomyInjectionChair": ch,
        "FourBayXRayViewbox":       xv,
        "CleanLinenRackFolded":     lr,
        "OnCallDutyBunkBed":        db,
    }


# ======================================================================================
# KIT 2: CTCC_REAL_MainBlockInfra (12 MEP, Safety, Signage & Infection-Control Assets)
# ======================================================================================

def build_mainblock_infra_kit():
    # 1. EmergencyTwinSpotLight — TCVN 2622 Twin-Spot "Frog Eye" Emergency Light (back at y=0)
    em = []
    em.append(H.box("EmBody", (0, -0.042, 0), (0.28, 0.084, 0.21), "enamel_white_clinic", bevel=0.008))
    em.append(H.box("EmStripe", (0, -0.085, -0.04), (0.24, 0.006, 0.026), "bio_green", bevel=0.001))
    em.append(H.cyl("EmLed", (-0.08, -0.084, -0.04), (-0.08, -0.092, -0.04), 0.007, "bio_green", seg=8))
    em.append(H.cyl("EmTestBtn", (0.08, -0.084, -0.04), (0.08, -0.093, -0.04), 0.008, "enamel_red", seg=8))
    for sx in (-0.095, 0.095):
        em.append(H.cyl(f"EmStem_{sx:+.2f}", (sx, -0.042, 0.105), (sx, -0.042, 0.148), 0.012, "plastic_black", seg=10))
        em.append(H.cyl(f"EmHead_{sx:+.2f}", (sx, -0.010, 0.168), (sx * 1.15, -0.095, 0.140), 0.036, "enamel_white_clinic", seg=16, r2=0.048))
        em.append(H.cyl(f"EmLens_{sx:+.2f}", (sx * 1.14, -0.092, 0.141), (sx * 1.17, -0.100, 0.139), 0.042, "saline_glass", seg=16))

    # 2. CorridorConvexMirror — Anti-Collision Stretcher Corridor Safety Mirror (back at y=0)
    cm = []
    cm.append(H.box("CMPlate", (0, -0.012, 0), (0.12, 0.024, 0.12), "galv_conduit", bevel=0.004))
    cm.append(H.cyl("CMBoom", (0, -0.015, 0), (0, -0.22, -0.04), 0.014, "galv_conduit", seg=12))
    cm.append(H.cyl("CMRim", (0, -0.21, -0.04), (0, -0.265, -0.07), 0.225, "enamel_red", seg=28, r2=0.235))
    cm.append(H.sphere("CMGlass", (0, -0.255, -0.068), (0.41, 0.11, 0.41), "mirror_baked", seg=24, rings=12))

    # 3. FloorDistPanelBox — Floor Electrical Distribution Panel w/ Generator Priority (back at y=0)
    dp = []
    dp.append(H.box("DPBody", (0, -0.090, 0), (0.56, 0.18, 0.72), "ind_olive_machinery", bevel=0.008))
    dp.append(H.box("DPDoor", (0, -0.184, 0), (0.50, 0.018, 0.66), "ind_olive_machinery", bevel=0.005))
    dp.append(H.box("DPLatch", (0.21, -0.198, 0), (0.028, 0.024, 0.095), "plastic_black", bevel=0.003))
    for lx, mat_l in ((-0.12, "enamel_red"), (0.0, "yellow_hazard"), (0.12, "bio_green")):
        dp.append(H.cyl(f"DPPilot_{lx:+.2f}", (lx, -0.192, 0.26), (lx, -0.208, 0.26), 0.014, mat_l, seg=10))
    dp.append(pq("DPLabel", 0, -0.196, -0.04, 0.36, 0.42, UV_DIST_PANEL, "-Y"))
    for cx in (-0.18, -0.06, 0.06, 0.18):
        dp.append(H.cyl(f"DPRiser_{cx:+.2f}", (cx, -0.06, 0.36), (cx, -0.06, 1.05), 0.016, "galv_conduit", seg=10))

    # 4. BedheadVitalsChartBoard — Hanging Patient Vitals Chart Holder (back at y=0)
    vc = []
    vc.append(H.box("VCBoard", (0, -0.008, 0), (0.28, 0.016, 0.36), "satin_inox", bevel=0.003))
    vc.append(H.box("VCClip", (0, -0.020, 0.155), (0.12, 0.016, 0.032), "inox_brushed", bevel=0.003))
    for hx in (-0.09, 0.09):
        vc.append(H.pipe(f"VCHook_{hx:+.2f}", [
            (hx, 0.0, 0.16), (hx, 0.02, 0.20), (hx, 0.055, 0.19), (hx, 0.055, 0.13)
        ], 0.005, "satin_inox", res=4))
    vc.append(pq("VCChart", 0, -0.018, -0.010, 0.25, 0.31, UV_VITALS_CHART, "-Y"))

    # 5. OverheadMedGasPipeRun — 3.60m Ceiling-Mounted Triple Medical Gas Pipe Run (top at Z=0, hangs -Z)
    gp = []
    plen = 3.60
    pipe_specs = [
        (-0.075, "oxygen_green",  subrect(UV_GAS_BANDS, 0.05, 0.68, 0.95, 0.98)),
        ( 0.000, "plastic_blue",  subrect(UV_GAS_BANDS, 0.05, 0.35, 0.95, 0.65)),
        ( 0.075, "yellow_hazard", subrect(UV_GAS_BANDS, 0.05, 0.02, 0.95, 0.32)),
    ]
    for py, pmat, band_uv in pipe_specs:
        gp.append(H.cyl(f"GPMain_{py:+.3f}", (-plen * 0.5, py, -0.18), (plen * 0.5, py, -0.18), 0.018, "copper_pipe", seg=12))
        for bx in (-1.05, 0.0, 1.05):
            gp.append(H.cyl(f"GPBand_{py:+.3f}_{bx:+.2f}", (bx - 0.11, py, -0.18), (bx + 0.11, py, -0.18), 0.0205, pmat, seg=12))
    # 3 ceiling trapeze drop hangers
    for hx in (-1.35, 0.0, 1.35):
        for hy in (-0.125, 0.125):
            gp.append(H.cyl(f"GPRod_{hx:+.2f}_{hy:+.2f}", (hx, hy, 0.0), (hx, hy, -0.21), 0.006, "galv_conduit", seg=8))
        gp.append(H.box(f"GPBar_{hx:+.2f}", (hx, 0, -0.205), (0.036, 0.28, 0.024), "galv_conduit", bevel=0.003))
    gp.append(pq("GPLegendFront", 0, -0.098, -0.18, 0.42, 0.12, UV_GAS_BANDS, "-Y"))

    # 6. WallExhaustFanBox — Square Wall Ventilation Exhaust Fan for WC/Sluice/Lab (back at y=0)
    ef = []
    ef.append(H.box("EFFrame", (0, -0.045, 0), (0.36, 0.09, 0.36), "enamel_white_clinic", bevel=0.010))
    ef.append(H.box("EFCavity", (0, -0.038, 0), (0.28, 0.06, 0.28), "plastic_black", bevel=0.004))
    ef.append(H.cyl("EFHub", (0, -0.020, 0), (0, -0.068, 0), 0.042, "galv_conduit", seg=14))
    for i in range(6):
        lz = -0.115 + i * 0.046
        ef.append(H.box(f"EFLouver_{i}", (0, -0.088, lz), (0.28, 0.024, 0.034), "plastic_ivory", bevel=0.003, rot=(0.45, 0, 0)))

    # 7. WardDutyRosterBoard — Framed Department Care & Duty Roster Board (back at y=0)
    rb = []
    rb.append(H.box("RBFrame", (0, -0.018, 0), (0.90, 0.036, 0.70), "satin_inox", bevel=0.006))
    rb.append(H.box("RBLedge", (0, -0.044, -0.358), (0.86, 0.052, 0.022), "satin_inox", bevel=0.003))
    rb.append(H.cyl("RBMarker1", (-0.18, -0.052, -0.340), (-0.06, -0.052, -0.340), 0.008, "enamel_red", seg=8))
    rb.append(H.cyl("RBMarker2", (0.04, -0.052, -0.340), (0.16, -0.052, -0.340), 0.008, "plastic_blue", seg=8))
    rb.append(pq("RBFace", 0, -0.038, 0.004, 0.84, 0.64, UV_WARD_ROSTER, "-Y"))

    # 8. WallSanitizerAndGloves — Wall Elbow-Lever Alcohol 70 Dispenser + Gloves & Mask Cradle (back at y=0)
    sg = []
    sg.append(H.box("SGBack", (0, -0.010, 0), (0.50, 0.020, 0.38), "inox_brushed", bevel=0.004))
    # Left: elbow-lever alcohol dispenser bottle + drip tray
    sg.append(H.box("SGBottle", (-0.15, -0.068, 0.02), (0.11, 0.095, 0.19), "enamel_white_clinic", bevel=0.014))
    sg.append(H.box("SGLever", (-0.15, -0.095, 0.135), (0.026, 0.12, 0.018), "satin_inox", bevel=0.003))
    sg.append(H.box("SGDripTray", (-0.15, -0.072, -0.14), (0.13, 0.11, 0.024), "inox_brushed", bevel=0.004))
    sg.append(pq("SGBtlLbl", -0.15, -0.118, 0.02, 0.095, 0.11, subrect(UV_SANITIZER_ALL, 0.04, 0.52, 0.96, 0.96), "-Y"))
    # Right: stacked Gloves box + Mask box in stainless bracket
    sg.append(H.box("SGGloveBox", (0.10, -0.062, 0.08), (0.22, 0.095, 0.12), "enamel_white_clinic", bevel=0.006))
    sg.append(pq("SGGloveLbl", 0.10, -0.112, 0.08, 0.19, 0.10, subrect(UV_SANITIZER_ALL, 0.04, 0.04, 0.48, 0.46), "-Y"))
    sg.append(H.box("SGMaskBox", (0.10, -0.062, -0.07), (0.22, 0.095, 0.11), "enamel_white_clinic", bevel=0.006))
    sg.append(pq("SGMaskLbl", 0.10, -0.112, -0.07, 0.19, 0.095, subrect(UV_SANITIZER_ALL, 0.52, 0.04, 0.96, 0.46), "-Y"))

    # 9. MopColorCodeRack — Infection-Control 3-Color Mop Hanger + 2-Bucket Caddy + Plaque (floor Z=0)
    mp = []
    # Dual mop buckets on wheeled base caddy (Red WC bucket & Blue Corridor bucket)
    mp.append(H.box("MPCaddyBase", (0, -0.04, 0.06), (0.76, 0.42, 0.04), "inox_brushed", bevel=0.006))
    for sx in (-0.32, 0.32):
        for sy in (-0.20, 0.12):
            mp.append(H.cyl(f"MPWheel_{sx:.2f}_{sy:.2f}", (sx - 0.01, sy, 0.025), (sx + 0.01, sy, 0.025), 0.025, "rubber", seg=10))
    mp.append(H.box("MPBucketRed", (-0.18, -0.04, 0.25), (0.32, 0.34, 0.34), "enamel_red", bevel=0.016))
    mp.append(H.box("MPBucketBlue", (0.18, -0.04, 0.25), (0.32, 0.34, 0.34), "plastic_blue", bevel=0.016))
    mp.append(H.box("MPWringer", (0.18, -0.04, 0.48), (0.22, 0.24, 0.16), "yellow_hazard", bevel=0.008))
    # Rear upright frame holding 3 color-coded mops (Red, Blue, Yellow) & rules plaque
    mp.append(H.box("MPWallRail", (0, 0.16, 1.48), (0.74, 0.045, 0.065), "inox_brushed", bevel=0.005))
    for mx, mcol in ((-0.24, "enamel_red"), (0.0, "plastic_blue"), (0.24, "yellow_hazard")):
        mp.append(H.cyl(f"MopPole_{mx:+.2f}", (mx, 0.12, 0.46), (mx, 0.12, 1.62), 0.014, mcol, seg=10))
        mp.append(H.box(f"MopHead_{mx:+.2f}", (mx, 0.11, 0.38), (0.18, 0.09, 0.14), "linen_hospital", bevel=0.024))
    mp.append(H.box("MPPlaqueBack", (0, 0.175, 1.82), (0.48, 0.024, 0.36), "inox_brushed", bevel=0.004))
    mp.append(pq("MPPlaque", 0, 0.160, 1.82, 0.44, 0.32, UV_MOP_RULES, "-Y"))

    # 10-12. Framed Clinical Posters (back at y=0, front -Y)
    def make_poster(tag: str, w: float, h: float, sheet: str, frame_mat: str):
        p = []
        p.append(H.box(f"{tag}_Frame", (0, -0.012, 0), (w + 0.048, 0.024, h + 0.048), frame_mat, bevel=0.004))
        p.append(H.box(f"{tag}_Mat", (0, -0.024, 0), (w + 0.008, 0.004, h + 0.008), "paper", bevel=0.001))
        p.append(H.print_quad(f"{tag}_Print", (0, -0.028, 0), (w, h), "Y", f"print:{sheet}", facing=-1))
        return p

    return {
        "EmergencyTwinSpotLight":  em,
        "CorridorConvexMirror":    cm,
        "FloorDistPanelBox":       dp,
        "BedheadVitalsChartBoard": vc,
        "OverheadMedGasPipeRun":   gp,
        "WallExhaustFanBox":       ef,
        "WardDutyRosterBoard":     rb,
        "WallSanitizerAndGloves":  sg,
        "MopColorCodeRack":        mp,
        "PosterAnaphylaxis":       make_poster("Anaphylaxis", 0.46, 0.62, "poster_anaphylaxis_1999", "enamel_red"),
        "PosterFloorEscape":       make_poster("FloorEscape", 0.64, 0.48, "poster_ka_floor_escape", "inox_brushed"),
        "PosterLiftRules":         make_poster("LiftRules",   0.46, 0.62, "poster_lift_rules", "ext_ironwood_wet"),
    }


def main():
    t0 = time.time()
    only_clin = "--only-clinical" in sys.argv
    print("=== Building Main Block K-A Clinical & Infrastructure Kits (22 Sub-Assets) ===", flush=True)
    V2.export_v2_asset(
        "CTCC_REAL_MainBlockClinical",
        build_mainblock_clinical_kit,
        {"CAMPUS2_RealMainClin": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    if not only_clin:
        V2.export_v2_asset(
            "CTCC_REAL_MainBlockInfra",
            build_mainblock_infra_kit,
            {"CAMPUS2_RealMainInfra": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
            make_lods=False,
            separate_parts=True,
            ao_samples=8,
        )
    print(f"\n[MAIN BLOCK K-A KITS COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
