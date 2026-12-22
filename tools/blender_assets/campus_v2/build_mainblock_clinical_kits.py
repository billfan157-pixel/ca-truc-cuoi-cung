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
import aaa_detail_lib as AD  # noqa: E402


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
    k_ad = AD.Kit("hero")
    # 1. NurseCallMasterPanel — Wall-mounted Nurse Call Master Console (back at y=0, front -Y)
    nc = []
    nc.append(H.box("NCWallGasket", (0, -0.002, 0), (0.492, 0.004, 0.372), "rubber", bevel=0.001, seg=1))
    nc.append(H.box("NCBack", (0, -0.022, 0), (0.48, 0.044, 0.36), "enamel_white_clinic", bevel=0.009, seg=2))
    AD.rect_ring(k_ad, nc, "NCFrame", 0.0, -0.052, 0.01, 0.456, 0.336, 0.022, 0.024, "ind_olive_machinery",
                 bevel=0.004, seg=2, side="Y")
    nc.append(H.box("NCBezel", (0, -0.048, 0.01), (0.42, 0.022, 0.30), "ind_olive_machinery", bevel=0.005, seg=2))
    nc.append(pq("NCFace", 0, -0.062, 0.032, 0.39, 0.22, UV_NURSECALL_MASTER, "-Y"))
    # Physical lower switch strip: 10 bed-call toggle buttons, LED indicators, volume dial & speaker grille!
    for bi in range(10):
        bx = -0.175 + bi * 0.039
        nc.append(H.box(f"NCKey_{bi}", (bx, -0.068, -0.108), (0.024, 0.014, 0.022), "enamel_red" if bi in (0, 9) else "enamel_white_clinic", bevel=0.003))
        nc.append(H.cyl(f"NCLed_{bi}", (bx, -0.064, -0.088), (bx, -0.072, -0.088), 0.0055, "bio_green" if bi % 3 else "enamel_red", seg=10))
    for sx in (-0.218, 0.218):
        for sz in (-0.155, 0.165):
            AD.screw(k_ad, nc, f"NCScr_{sx:+.3f}_{sz:+.3f}", (sx, -0.064, sz), (0, -1, 0), mat="steel_dark", r=0.0045, h=0.002, seg=8)
    AD.louver_vent(k_ad, nc, "NCSpeaker", (-0.155, -0.064, -0.145), 0.11, 0.046, 4, "ind_olive_machinery", "ind_olive_machinery",
                   back_mat="plastic_black", bar_w=0.008, depth=0.010, bevel=0.001, screws=False)
    AD.knurled_collar(k_ad, nc, "NCVolDial", (0.175, -0.062, -0.145), (0.175, -0.082, -0.145), 0.015, "plastic_black", seg=14, ribs=10)
    # Side intercom handset cradle + coiled helical telephone cord!
    nc.append(H.box("NCCradle", (0.268, -0.038, 0.0), (0.056, 0.058, 0.23), "plastic_ivory", bevel=0.007, seg=2))
    nc.append(H.box("NCHookSwitch", (0.268, -0.070, 0.035), (0.026, 0.022, 0.018), "satin_inox", bevel=0.003))
    nc.append(H.cyl("NCHandsetBar", (0.278, -0.074, -0.085), (0.278, -0.074, 0.085), 0.016, "plastic_ivory", seg=18))
    for hz in (-0.085, 0.085):
        nc.append(H.cyl(f"NCHandsetCup_{hz:+.2f}", (0.278, -0.048, hz), (0.278, -0.088, hz), 0.030, "plastic_ivory", seg=20, bevel=0.004))
    coil_pts = [(0.268 + 0.014 * math.cos(t * 2.2), -0.056 + 0.014 * math.sin(t * 2.2), -0.14 - 0.007 * t) for t in range(18)]
    coil_pts.extend([(0.278, -0.074, -0.19), (0.278, -0.074, -0.095)])
    nc.append(H.pipe("NCCord", coil_pts, 0.0045, "plastic_black", res=4))
    AD.conduit_run(k_ad, nc, "NCConduit", [(-0.12, -0.018, 0.18), (-0.12, -0.018, 0.56)], 0.011,
                   mat="galv_conduit", clip_mat="satin_inox", clip_every=0.18, clip_normal=(0, -1, 0))

    # 2. CorridorCallDomeLight — Ward doorway corridor call indicator dome (back at y=0)
    dome = []
    dome.append(H.box("DomeGasket", (0, -0.002, 0), (0.152, 0.004, 0.152), "rubber", bevel=0.001, seg=1))
    dome.append(H.box("DomeBase", (0, -0.016, 0), (0.144, 0.030, 0.144), "enamel_white_clinic", bevel=0.007, seg=2))
    AD.rect_ring(k_ad, dome, "DomeRim", 0.0, -0.032, 0.0, 0.134, 0.134, 0.014, 0.012, "satin_inox", bevel=0.003, seg=2, side="Y")
    for sx in (-0.056, 0.056):
        for sz in (-0.056, 0.056):
            AD.screw(k_ad, dome, f"DomeScr_{sx:+.3f}_{sz:+.3f}", (sx, -0.038, sz), (0, -1, 0), mat="steel_dark", r=0.0042, h=0.002, seg=8)
    dome.append(H.cyl("DomeBezel", (0, -0.030, 0), (0, -0.044, 0), 0.054, "satin_inox", seg=24, bevel=0.003))
    # Two-tier translucent white & red nurse-call indicator dome + center divider collar & conduit gland
    dome.append(H.sphere("DomeWhite", (0, -0.054, -0.022), (0.092, 0.082, 0.054), "enamel_white_clinic", seg=26, rings=16))
    dome.append(H.sphere("DomeRed", (0, -0.058, 0.024), (0.092, 0.086, 0.052), "enamel_red", seg=26, rings=16))
    dome.append(H.box("DomeDivider", (0, -0.068, 0.001), (0.096, 0.048, 0.008), "satin_inox", bevel=0.002, seg=2))
    dome.append(H.cyl("DomeGland", (0, -0.016, 0.072), (0, -0.016, 0.094), 0.012, "galv_conduit", seg=12))
    dome.append(H.cyl("DomeStub", (0, -0.016, 0.092), (0, -0.016, 0.24), 0.0085, "galv_conduit", seg=12))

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

    # 4. SluiceHopperUnit — Dirty Utility Bedpan Sluice Hopper + Pressure Spray (DEC-WORLD-20 >=3.6k tris!)
    sl = []
    sl.append(H.box("SlBase", (0, 0.05, 0.24), (0.44, 0.38, 0.48), "inox_brushed", bevel=0.008, seg=2))
    sl.append(H.box("SlFloorFlange", (0, 0.05, 0.010), (0.50, 0.44, 0.020), "satin_inox", bevel=0.003))
    for fx in (-0.21, 0.21):
        for fy in (-0.13, 0.23):
            AD.screw(k_ad, sl, f"SlFloorBolt_{fx:+.2f}_{fy:+.2f}", (fx, fy, 0.020), (0, 0, 1), mat="steel_dark", r=0.006, h=0.003, seg=6)
    sl.append(H.cyl("SlTrapPipe", (0, 0.02, 0.0), (0, 0.02, 0.36), 0.062, "galv_conduit", seg=20))
    sl.append(H.cyl("SlTrapFlange", (0, 0.02, 0.005), (0, 0.02, 0.028), 0.082, "satin_inox", seg=20))
    sl.append(H.box("SlDeck", (0, 0.0, 0.72), (0.64, 0.56, 0.34), "inox_brushed", bevel=0.012, seg=2))
    sl.append(H.box("SlDeckRim", (0, 0.0, 0.892), (0.66, 0.58, 0.016), "satin_inox", bevel=0.004, seg=2))
    sl.append(H.box("SlBowlCavity", (0, -0.01, 0.78), (0.52, 0.44, 0.24), "b1_corroded_steel", bevel=0.008))
    sl.append(H.cyl("SlDrainStrainer", (0, -0.01, 0.662), (0, -0.01, 0.670), 0.062, "satin_inox", seg=20))
    for gx in (-0.18, -0.12, -0.06, 0.0, 0.06, 0.12, 0.18):
        sl.append(H.cyl(f"SlGrate_{gx:+.2f}", (gx, -0.20, 0.875), (gx, 0.18, 0.875), 0.007, "satin_inox", seg=10))
    sl.append(H.cyl("SlGratePivot", (-0.21, 0.18, 0.875), (0.21, 0.18, 0.875), 0.010, "brass", seg=12))
    sl.append(H.box("SlSplash", (0, 0.255, 1.18), (0.64, 0.045, 0.62), "inox_brushed", bevel=0.006, seg=2))
    for sx in (-0.28, 0.0, 0.28):
        for sz in (0.94, 1.44):
            AD.screw(k_ad, sl, f"SlSplashScr_{sx:+.2f}_{sz:.2f}", (sx, 0.232, sz), (0, -1, 0), mat="steel_dark", r=0.0045, h=0.002, seg=8)
    sl.append(H.box("SlCistern", (0, 0.19, 1.56), (0.44, 0.18, 0.32), "enamel_white_clinic", bevel=0.010, seg=2))
    sl.append(H.box("SlCisternLid", (0, 0.19, 1.726), (0.46, 0.20, 0.022), "enamel_white_clinic", bevel=0.006, seg=2))
    sl.append(H.cyl("SlFlushPipe", (0, 0.21, 0.89), (0, 0.21, 1.40), 0.022, "satin_inox", seg=16))
    for cz in (1.06, 1.28):
        AD.pipe_clamp(k_ad, sl, f"SlFlushClamp_{cz:.2f}", (0, 0.21, cz), 0.024, mat="satin_inox", strap_w=0.020, depth=0.05, normal=(0, -1, 0))
    sl.append(H.box("SlFlushLever", (0.25, 0.12, 1.56), (0.12, 0.022, 0.022), "satin_inox", bevel=0.003))
    sl.append(H.pipe("SlFaucet", [
        (-0.14, 0.22, 1.02), (-0.14, 0.10, 1.16), (-0.14, 0.00, 1.12), (-0.14, -0.02, 1.04)
    ], 0.011, "satin_inox", res=6))
    for vx in (-0.18, -0.10):
        AD.knurled_collar(k_ad, sl, f"SlTapKnob_{vx:+.2f}", (vx, 0.23, 1.02), (vx, 0.195, 1.02), 0.016, "brass", seg=12, ribs=8)
    sl.append(H.pipe("SlSprayHose", [
        (0.18, 0.22, 1.04), (0.26, 0.14, 0.84), (0.24, 0.06, 0.72), (0.18, 0.16, 0.96)
    ], 0.008, "rubber", res=6))
    sl.append(H.cyl("SlSprayNozzle", (0.18, 0.16, 0.96), (0.18, 0.12, 1.08), 0.016, "satin_inox", seg=14))
    sl.append(H.box("SlSprayTrigger", (0.18, 0.132, 1.00), (0.010, 0.028, 0.052), "enamel_red", bevel=0.002))
    sl.append(pq("SlProtocol", 0, 0.230, 1.24, 0.36, 0.34, UV_SLUICE_RULES, "-Y"))

    # 5. BedpanRackAndCloramin — Inox Bedpan/Urinal Drying Rack + Cloramin B 0.5% Disinfection Tub (DEC-WORLD-20 >=3.4k tris!)
    bp = []
    for sx in (-0.54, -0.02):
        for sy in (-0.18, 0.18):
            bp.append(H.cyl(f"BPLeg_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 1.24), 0.012, "inox_brushed", seg=14))
            bp.append(H.cyl(f"BPFoot_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.024), 0.018, "rubber", seg=12))
    for tz in (0.38, 0.78, 1.16):
        bp.append(H.box(f"BPFrame_{tz:.2f}", (-0.28, 0, tz), (0.54, 0.38, 0.022), "inox_brushed", bevel=0.004, seg=2))
        for ry in (-0.12, -0.04, 0.04, 0.12):
            bp.append(H.cyl(f"BPRod_{tz:.2f}_{ry:+.2f}", (-0.53, ry, tz + 0.008), (-0.03, ry, tz + 0.008), 0.0045, "satin_inox", seg=8))
    bp.append(H.box("BPDripTray", (-0.28, 0.0, 0.12), (0.52, 0.36, 0.028), "satin_inox", bevel=0.004, seg=2))
    for idx, bx in enumerate((-0.44, -0.28, -0.12)):
        bp.append(H.cyl(f"BedpanA_{idx}", (bx, -0.02, 0.80), (bx, 0.08, 0.98), 0.115, "satin_inox", seg=22, r2=0.095))
        bp.append(H.cyl(f"BedpanARim_{idx}", (bx, 0.072, 0.965), (bx, 0.088, 0.992), 0.104, "inox_brushed", seg=22))
        bp.append(H.cyl(f"BedpanB_{idx}", (bx, 0.0, 0.40), (bx, 0.06, 0.54), 0.055, "saline_glass", seg=18, r2=0.032))
        bp.append(H.pipe(f"BedpanBHandle_{idx}", [(bx + 0.045, 0.04, 0.52), (bx + 0.072, 0.04, 0.49), (bx + 0.055, 0.02, 0.43)], 0.005, "saline_glass", res=3))
    bp.append(H.box("ClorTub", (0.28, 0.0, 0.27), (0.46, 0.38, 0.54), "plastic_blue", bevel=0.020, seg=2))
    for tz in (0.14, 0.40):
        bp.append(H.box(f"ClorRib_{tz:.2f}", (0.28, 0.0, tz), (0.472, 0.392, 0.018), "plastic_blue", bevel=0.004))
    bp.append(H.box("ClorLid", (0.28, 0.0, 0.555), (0.49, 0.41, 0.042), "yellow_hazard", bevel=0.012, seg=2))
    for sx in (0.04, 0.52):
        bp.append(H.box(f"ClorLatch_{sx:.2f}", (sx, 0.0, 0.52), (0.022, 0.068, 0.085), "rubber", bevel=0.004))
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

    # 7. PhlebotomyInjectionChair — Vietnamese Inox Blood-Draw & Injection Chair w/ Dual Arm Trays (DEC-WORLD-20 >=3.4k tris!)
    ch = []
    for sx in (-0.24, 0.24):
        for sy in (-0.23, 0.23):
            ch.append(H.cyl(f"ChLeg_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.46), 0.015, "inox_brushed", seg=14))
            ch.append(H.cyl(f"ChFoot_{sx:.2f}_{sy:.2f}", (sx, sy, 0.0), (sx, sy, 0.022), 0.020, "rubber", seg=14))
        ch.append(H.cyl(f"ChSideRail_{sx:.2f}", (sx, -0.23, 0.20), (sx, 0.23, 0.20), 0.011, "inox_brushed", seg=10))
        ch.append(H.cyl(f"ChBackPost_{sx:.2f}", (sx, 0.23, 0.46), (sx, 0.26, 0.92), 0.014, "inox_brushed", seg=14))
        ch.append(H.cyl(f"ChBackCap_{sx:.2f}", (sx, 0.26, 0.918), (sx, 0.26, 0.935), 0.016, "rubber", seg=12))
    for sy in (-0.23, 0.23):
        ch.append(H.cyl(f"ChCrossBar_{sy:+.2f}", (-0.24, sy, 0.20), (0.24, sy, 0.20), 0.011, "inox_brushed", seg=10))
    ch.append(H.box("ChSeatFrame", (0, 0.0, 0.445), (0.48, 0.44, 0.022), "inox_brushed", bevel=0.004))
    ch.append(H.box("ChSeat", (0, 0.0, 0.485), (0.50, 0.46, 0.075), "clinic_teal_vinyl", bevel=0.018, seg=3))
    ch.append(H.box("ChSeatPiping", (0, 0.0, 0.520), (0.506, 0.466, 0.010), "rubber", bevel=0.003))
    ch.append(H.box("ChBackrest", (0, 0.245, 0.76), (0.48, 0.070, 0.34), "clinic_teal_vinyl", bevel=0.016, seg=3, rot=(-0.10, 0, 0)))
    for sx in (-0.31, 0.31):
        ch.append(H.cyl(f"ArmSleeve_{sx:+.2f}", (sx, -0.02, 0.42), (sx, -0.02, 0.56), 0.019, "satin_inox", seg=14))
        AD.knurled_collar(k_ad, ch, f"ArmLockKnob_{sx:+.2f}", (sx + (0.018 if sx > 0 else -0.018), -0.02, 0.52),
                          (sx + (0.044 if sx > 0 else -0.044), -0.02, 0.52), 0.014, "rubber", seg=12, ribs=8)
        ch.append(H.cyl(f"ArmPost_{sx:+.2f}", (sx, -0.02, 0.44), (sx, -0.02, 0.72), 0.013, "satin_inox", seg=14))
        ch.append(H.cyl(f"ArmCross_{sx:+.2f}", (sx * 0.78, -0.02, 0.46), (sx, -0.02, 0.46), 0.012, "inox_brushed", seg=12))
        ch.append(H.box(f"ArmPadBase_{sx:+.2f}", (sx, -0.06, 0.720), (0.13, 0.40, 0.012), "satin_inox", bevel=0.002))
        ch.append(H.box(f"ArmPad_{sx:+.2f}", (sx, -0.06, 0.745), (0.14, 0.42, 0.048), "clinic_teal_vinyl", bevel=0.012, seg=2))
    ch.append(H.box("ArmCaddy", (0.31, -0.32, 0.755), (0.16, 0.12, 0.032), "satin_inox", bevel=0.005, seg=2))
    ch.append(H.cyl("ArmCaddyJar", (0.31, -0.32, 0.770), (0.31, -0.32, 0.845), 0.030, "saline_glass", seg=14))

    # 8. FourBayXRayViewbox — 4-Panel Wall X-Ray Film Illuminator for Briefing & Duty Rooms (DEC-WORLD-20 >=3.4k tris!)
    xv = []
    vw, vh = 1.54, 0.56
    xv.append(H.box("XVWallGasket", (0, -0.002, 0), (vw + 0.016, 0.004, vh + 0.016), "rubber", bevel=0.001))
    xv.append(H.box("XVBody", (0, -0.055, 0), (vw, 0.11, vh), "enamel_white_clinic", bevel=0.008, seg=2))
    xv.append(H.box("XVTopTrim", (0, -0.115, vh * 0.5 - 0.024), (vw, 0.022, 0.046), "satin_inox", bevel=0.004, seg=2))
    xv.append(H.box("XVBotTrim", (0, -0.115, -vh * 0.5 + 0.028), (vw, 0.024, 0.056), "satin_inox", bevel=0.004, seg=2))
    # Top ventilation louver slots + side power cord & wall brackets
    for lx in (-0.56, -0.19, 0.19, 0.56):
        AD.louver_vent(k_ad, xv, f"XVVent_{lx:+.2f}", (lx, -0.055, vh * 0.5 + 0.002), 0.24, 0.055, 3, "satin_inox", "satin_inox", back_mat="plastic_black", bar_w=0.006, depth=0.008, bevel=0.001, screws=False)
    for dx in (-vw * 0.5 + 0.016, -0.38, 0.0, 0.38, vw * 0.5 - 0.016):
        xv.append(H.box(f"XVDiv_{dx:+.2f}", (dx, -0.114, 0), (0.022, 0.018, vh), "satin_inox", bevel=0.002))
        for sz in (-0.25, 0.25):
            AD.screw(k_ad, xv, f"XVDivScr_{dx:+.2f}_{sz:+.2f}", (dx, -0.124, sz), (0, -1, 0), mat="steel_dark", r=0.0038, h=0.0018, seg=8)
    for swx in (-0.56, -0.19, 0.19, 0.56):
        xv.append(H.box(f"XVSwitchBezel_{swx:+.2f}", (swx, -0.126, -vh * 0.5 + 0.028), (0.044, 0.010, 0.032), "plastic_black", bevel=0.002))
        xv.append(H.box(f"XVSwitch_{swx:+.2f}", (swx, -0.132, -vh * 0.5 + 0.028), (0.032, 0.016, 0.020), "enamel_red", bevel=0.002))
        AD.knurled_collar(k_ad, xv, f"XVDimmer_{swx:+.2f}", (swx + 0.068, -0.124, -vh * 0.5 + 0.028), (swx + 0.068, -0.140, -vh * 0.5 + 0.028), 0.011, "plastic_black", seg=10, ribs=6)
        xv.append(H.cyl(f"XVRollerBar_{swx:+.2f}", (swx - 0.14, -0.122, vh * 0.5 - 0.048), (swx + 0.14, -0.122, vh * 0.5 - 0.048), 0.0055, "satin_inox", seg=10))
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

    # 10. OnCallDutyBunkBed — AAA Doctor On-Call Single Rest Bed (sculpted mattress/pillow/blanket + spindle rails!)
    db = []
    bw, bl = 0.94, 1.98
    for sx in (-bw * 0.5 + 0.025, bw * 0.5 - 0.025):
        db.append(H.cyl(f"DBHead_{sx:+.2f}", (sx, bl * 0.5 - 0.025, 0.025), (sx, bl * 0.5 - 0.025, 0.90), 0.019, "hospital_enamel_mint", seg=16))
        db.append(H.cyl(f"DBFoot_{sx:+.2f}", (sx, -bl * 0.5 + 0.025, 0.025), (sx, -bl * 0.5 + 0.025, 0.68), 0.019, "hospital_enamel_mint", seg=16))
        db.append(H.cyl(f"DBHeadFoot_{sx:+.2f}", (sx, bl * 0.5 - 0.025, 0.0), (sx, bl * 0.5 - 0.025, 0.032), 0.024, "rubber", seg=14))
        db.append(H.cyl(f"DBFootCap_{sx:+.2f}", (sx, -bl * 0.5 + 0.025, 0.0), (sx, -bl * 0.5 + 0.025, 0.032), 0.024, "rubber", seg=14))
        db.append(H.sphere(f"DBHeadFin_{sx:+.2f}", (sx, bl * 0.5 - 0.025, 0.912), (0.044, 0.044, 0.040), "satin_inox", seg=14, rings=8))
        db.append(H.sphere(f"DBFootFin_{sx:+.2f}", (sx, -bl * 0.5 + 0.025, 0.692), (0.044, 0.044, 0.040), "satin_inox", seg=14, rings=8))
        db.append(H.box(f"DBSideRail_{sx:+.2f}", (sx, 0.0, 0.36), (0.036, bl - 0.05, 0.072), "hospital_enamel_mint", bevel=0.005, seg=2))
    # Headboard & footboard tubular rails + vertical picket bars + laminated panels
    db.append(H.cyl("DBHeadTopBar", (-bw * 0.47, bl * 0.5 - 0.025, 0.88), (bw * 0.47, bl * 0.5 - 0.025, 0.88), 0.016, "hospital_enamel_mint", seg=14))
    db.append(H.cyl("DBFootTopBar", (-bw * 0.47, -bl * 0.5 + 0.025, 0.66), (bw * 0.47, -bl * 0.5 + 0.025, 0.66), 0.016, "hospital_enamel_mint", seg=14))
    for pi in range(5):
        px = -0.32 + pi * 0.16
        db.append(H.cyl(f"DBHeadBar_{pi}", (px, bl * 0.5 - 0.025, 0.38), (px, bl * 0.5 - 0.025, 0.88), 0.009, "satin_inox", seg=10))
        db.append(H.cyl(f"DBFootBar_{pi}", (px, -bl * 0.5 + 0.025, 0.38), (px, -bl * 0.5 + 0.025, 0.66), 0.009, "satin_inox", seg=10))
    db.append(H.box("DBHeadPanel", (0, bl * 0.5 - 0.025, 0.64), (bw - 0.10, 0.026, 0.32), "laminate_oak", bevel=0.007, seg=2))
    db.append(H.box("DBFootPanel", (0, -bl * 0.5 + 0.025, 0.52), (bw - 0.10, 0.026, 0.20), "laminate_oak", bevel=0.007, seg=2))
    # Under-mattress steel slat deck (visible from low angles!)
    for si in range(7):
        sy = -0.78 + si * 0.26
        db.append(H.box(f"DBSlat_{si}", (0.0, sy, 0.365), (bw - 0.08, 0.048, 0.018), "hospital_enamel_mint", bevel=0.002))
    # Sculpted creased hospital mattress (18x26 grid)
    def db_matt(u, v):
        x = (u - 0.5) * (bw - 0.05)
        y = (v - 0.5) * (bl - 0.09)
        ex, ey = math.sin(u * math.pi), math.sin(v * math.pi)
        sag = -0.014 * math.exp(-((x / 0.24) ** 2 + ((y - 0.05) / 0.52) ** 2))
        crown = 0.024 * (ex * ey) ** 0.38
        wrinkle = 0.0045 * math.sin(u * 15.0 + v * 19.0) * ex * ey
        return (x, y, 0.515 + crown + sag + wrinkle)
    db.append(H.sculpted_grid("DBMattressTop", 18, 26, db_matt, "linen_hospital", thickness=0.135))
    # Sculpted plump pillow with organic head depression
    def db_pil(u, v):
        x = (u - 0.5) * 0.56
        y = bl * 0.5 - 0.30 + (v - 0.5) * 0.34
        ex, ey = math.sin(u * math.pi), math.sin(v * math.pi)
        loft = 0.092 * (ex * ey) ** 0.55
        dent = -0.022 * math.exp(-((x / 0.14) ** 2 + ((y - (bl * 0.5 - 0.30)) / 0.09) ** 2))
        return (x, y, 0.545 + loft + dent + 0.004 * math.sin(u * 13.0 + v * 9.0) * ex * ey)
    db.append(H.sculpted_grid("DBPillow", 20, 14, db_pil, "doctor_blouse", thickness=0.026))
    # Sculpted folded cotton duty blanket draped over foot of bed
    def db_blanket(u, v):
        x = (u - 0.5) * (bw - 0.02)
        y = -bl * 0.5 + 0.44 + (v - 0.5) * 0.64
        ex, ey = math.sin(u * math.pi), math.sin(v * math.pi)
        edge_drop = -0.085 * (max(0.0, abs(u - 0.5) - 0.40) / 0.10) ** 1.5
        fold = 0.022 * (ex * ey) ** 0.42 + 0.009 * math.sin(v * 18.0 + u * 8.0) * ex * ey
        return (x, y, 0.565 + fold + edge_drop)
    db.append(H.sculpted_grid("DBBlanket", 20, 16, db_blanket, "curtain_mint", thickness=0.024))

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
    k = AD.Kit("hero")

    # 1. EmergencyTwinSpotLight — TCVN 2622 Twin-Spot "Frog Eye" Emergency Light (back at y=0, front -Y)
    em = []
    em.append(k.box("EmWallGasket", (0, -0.003, 0), (0.292, 0.006, 0.222), "rubber", bevel=0.002, seg=1))
    em.append(k.box("EmBody", (0, -0.042, 0), (0.28, 0.084, 0.21), "enamel_white_clinic", bevel=0.010, seg=2))
    # raised front bezel frame + corner screws
    AD.rect_ring(k, em, "EmFaceFrame", 0.0, -0.087, 0.0, 0.246, 0.176, 0.014, 0.012, "enamel_white_clinic",
                 bevel=0.003, seg=1, side="Y")
    for sx in (-0.114, 0.114):
        for sz in (-0.076, 0.076):
            AD.screw(k, em, f"EmFaceScrew_{sx:+.3f}_{sz:+.3f}", (sx, -0.093, sz), (0, -1, 0),
                     mat="steel_dark", r=0.0048, h=0.002, slot_mat="steel", seg=8)
    # status legend strip, LED lens, test button and rating label on the front face
    em.append(k.box("EmStripe", (0, -0.090, -0.050), (0.205, 0.006, 0.026), "bio_green", bevel=0.0015, seg=1))
    em.append(k.cyl("EmLedBezel", (-0.072, -0.088, -0.050), (-0.072, -0.095, -0.050), 0.012, "satin_inox", seg=12))
    em.append(k.cyl("EmLed", (-0.072, -0.095, -0.050), (-0.072, -0.100, -0.050), 0.0075, "bio_green", seg=10))
    em.append(k.cyl("EmTestBezel", (0.070, -0.088, -0.050), (0.070, -0.094, -0.050), 0.014, "plastic_black", seg=12))
    em.append(k.cyl("EmTestBtn", (0.070, -0.094, -0.050), (0.070, -0.104, -0.050), 0.0095, "enamel_red", seg=12))
    AD.label_plate(k, em, "EmRatingPlate", (0.0, -0.0875, 0.006), (0.110, 0.030), mat="paper",
                   normal=(0, -1, 0), thickness=0.0015, rivets=False)
    # twin swivel stems, knuckle joints, fluted lamp heads, rims and lenses
    for sx in (-0.095, 0.095):
        em.append(k.cyl(f"EmStemBoss_{sx:+.2f}", (sx, -0.042, 0.104), (sx, -0.042, 0.118), 0.019, "satin_inox", seg=12))
        AD.screw(k, em, f"EmStemBossScr_{sx:+.2f}", (sx, -0.042, 0.118), (0, 0, 1), mat="steel_dark",
                 r=0.006, h=0.0022, slot_mat="steel", seg=8)
        em.append(k.cyl(f"EmStem_{sx:+.2f}", (sx, -0.042, 0.118), (sx, -0.042, 0.145), 0.011, "plastic_black", seg=10))
        em.append(k.sphere(f"EmKnuckle_{sx:+.2f}", (sx, -0.034, 0.151), (0.036, 0.036, 0.036), "satin_inox",
                           seg=12, rings=8))
        em.append(k.cyl(f"EmHead_{sx:+.2f}", (sx, -0.012, 0.166), (sx * 1.15, -0.095, 0.140), 0.036,
                        "enamel_white_clinic", seg=16, r2=0.048))
        hx, hy, hz = sx * 1.15, -0.095, 0.140
        em.append(k.cyl(f"EmHeadRim_{sx:+.2f}", (hx * 1.006, hy - 0.006, hz - 0.002), (hx * 1.03, hy - 0.017, hz - 0.005),
                        0.049, "satin_inox", seg=18))
        em.append(k.cyl(f"EmLens_{sx:+.2f}", (hx * 1.03, hy - 0.018, hz - 0.005), (hx * 1.04, hy - 0.022, hz - 0.007),
                        0.041, "saline_glass", seg=16))
        # parabolic reflector ring + wire guard bar across the lens
        em.append(k.box(f"EmGuard_{sx:+.2f}", (hx * 1.04, hy - 0.024, hz - 0.007), (0.074, 0.004, 0.005),
                        "satin_inox", bevel=0.0015, seg=1, rot=(math.radians(-62), 0, 0)))
    # bottom knock-out conduit gland
    em.append(k.cyl("EmConduitGland", (0.0, -0.042, -0.105), (0.0, -0.042, -0.124), 0.012, "plastic_black", seg=8))

    # 2. CorridorConvexMirror — Anti-Collision Stretcher Corridor Safety Mirror (back at y=0, front -Y)
    cm = []
    cm.append(k.box("CMWallGasket", (0, -0.002, 0), (0.132, 0.004, 0.132), "rubber", bevel=0.0015, seg=1))
    cm.append(k.box("CMPlate", (0, -0.012, 0), (0.12, 0.022, 0.12), "galv_conduit", bevel=0.005, seg=2))
    for sx in (-0.043, 0.043):
        for sz in (-0.043, 0.043):
            AD.screw(k, cm, f"CMPlateBolt_{sx:+.3f}_{sz:+.3f}", (sx, -0.023, sz), (0, -1, 0),
                     mat="steel_dark", r=0.007, h=0.004, slot_mat="steel", seg=8)
    # mounting collar, gusset knee and boom arm
    cm.append(k.cyl("CMBoomCollar", (0, -0.018, 0), (0, -0.052, -0.0095), 0.025, "galv_conduit", seg=12))
    cm.append(k.box("CMBoomGusset", (0, -0.032, -0.050), (0.026, 0.034, 0.060), "galv_conduit", bevel=0.004, seg=1,
                    rot=(math.radians(-11), 0, 0)))
    cm.append(k.cyl("CMBoom", (0, -0.018, 0), (0, -0.22, -0.04), 0.014, "galv_conduit", seg=12))
    cm.append(k.cyl("CMClampCollar", (0, -0.196, -0.0356), (0, -0.222, -0.0404), 0.024, "steel_dark", seg=12))
    AD.screw(k, cm, "CMClampBolt", (0, -0.200, -0.062), (0, 0, -1), mat="steel_dark", r=0.006, h=0.004,
             slot_mat="steel", seg=8)
    cm.append(k.sphere("CMSwivelBall", (0, -0.226, -0.044), (0.046, 0.046, 0.046), "steel_dark", seg=12, rings=8))
    # rear reflector bowl, rolled rim, six rim clamp bolts and convex glass
    cm.append(k.cyl("CMRearShell", (0, -0.222, -0.045), (0, -0.262, -0.069), 0.218, "galv_conduit", seg=28, r2=0.232))
    cm.append(k.cyl("CMRim", (0, -0.21, -0.04), (0, -0.265, -0.07), 0.225, "enamel_red", seg=28, r2=0.235))
    cm.append(k.cyl("CMRimLip", (0, -0.262, -0.068), (0, -0.270, -0.072), 0.238, "enamel_red", seg=28))
    cm.append(k.cyl("CMRimInnerGasket", (0, -0.268, -0.071), (0, -0.274, -0.0735), 0.222, "rubber", seg=28))
    for bi in range(6):
        a = bi * math.tau / 6.0 + 0.2
        bx, bz = math.cos(a) * 0.214, math.sin(a) * 0.214
        AD.screw(k, cm, f"CMRimBolt_{bi}", (bx, -0.263, -0.068 + bz), (0, -1, 0), mat="steel_dark",
                 r=0.008, h=0.004, slot_mat="steel", seg=8)
    cm.append(k.sphere("CMGlass", (0, -0.255, -0.068), (0.41, 0.11, 0.41), "mirror_baked", seg=24, rings=12))

    # 3. FloorDistPanelBox — Floor Electrical Distribution Panel w/ Generator Priority (back at y=0)
    dp = []
    dp.append(k.box("DPPlinthe", (0, -0.100, -0.372), (0.60, 0.210, 0.052), "ind_olive_machinery",
                    bevel=0.006, seg=1))
    dp.append(k.box("DPBody", (0, -0.090, 0), (0.56, 0.180, 0.72), "ind_olive_machinery", bevel=0.010, seg=2))
    dp.append(k.box("DPDoor", (0, -0.184, 0), (0.50, 0.018, 0.66), "ind_olive_machinery", bevel=0.006, seg=2))
    # raised door perimeter bead frame (stays clear of the 0.36 x 0.42 printed label)
    AD.rect_ring(k, dp, "DPDoorBead", 0.0, -0.195, 0.0, 0.482, 0.642, 0.014, 0.008,
                 "ind_olive_machinery", bevel=0.002, seg=1, side="Y")
    # three hinges on the left stile
    for hz in (-0.225, 0.0, 0.225):
        AD.hinge(k, dp, f"DPHinge_{hz:+.3f}", (-0.262, -0.196, hz), axis="Z", length=0.070,
                 leaf_dir=(1, 0, 0), knuckle_r=0.008, leaf_w=0.024, leaf_t=0.004, mat="satin_inox",
                 pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    # quarter-turn latch handle + escutcheon on the right stile
    dp.append(k.cyl("DPLatchRose", (0.212, -0.192, -0.02), (0.212, -0.199, -0.02), 0.024, "satin_inox", seg=16))
    dp.append(k.cyl("DPLatchHub", (0.212, -0.199, -0.02), (0.212, -0.210, -0.02), 0.015, "steel_dark", seg=12))
    dp.append(k.box("DPLatchHandle", (0.212, -0.214, -0.02), (0.022, 0.016, 0.110), "plastic_black",
                    bevel=0.004, seg=1, rot=(0, 0, 0.35)))
    dp.append(k.box("DPLatchGrip", (0.238, -0.216, 0.026), (0.026, 0.020, 0.030), "plastic_black",
                    bevel=0.005, seg=1, rot=(0, 0, 0.35)))
    # three pilot lights with chamfered bezels and domed lenses
    for lx, mat_l in ((-0.12, "enamel_red"), (0.0, "yellow_hazard"), (0.12, "bio_green")):
        dp.append(k.cyl(f"DPPilotBezel_{lx:+.2f}", (lx, -0.192, 0.282), (lx, -0.204, 0.282), 0.021,
                        "satin_inox", seg=14))
        dp.append(k.cyl(f"DPPilot_{lx:+.2f}", (lx, -0.204, 0.282), (lx, -0.214, 0.282), 0.0145, mat_l, seg=12))
    dp.append(pq("DPLabel", 0, -0.196, -0.04, 0.36, 0.42, UV_DIST_PANEL, "-Y"))
    # label frame bead + hazard header strip below label
    dp.append(k.box("DPHazardStrip", (0.0, -0.1945, -0.290), (0.380, 0.005, 0.022), "yellow_hazard",
                    bevel=0.001, seg=1))
    # twin louvered vent blocks at the door bottom
    for vx in (-0.115, 0.115):
        AD.louver_vent(k, dp, f"DPVent_{vx:+.3f}", (vx, -0.200, -0.300), 0.150, 0.050, 3,
                       "ind_olive_machinery", "ind_olive_machinery", back_mat="plastic_black",
                       bar_w=0.010, depth=0.012, bevel=0.002, screws=False)
    # rating plate in the top-left corner + conduit hubs and risers
    AD.label_plate(k, dp, "DPRatingPlate", (-0.165, -0.195, 0.282), (0.095, 0.036), mat="paper",
                   normal=(0, -1, 0), thickness=0.0015, rivets=True, rivet_mat="steel_dark")
    for cx in (-0.18, -0.06, 0.06, 0.18):
        dp.append(k.cyl(f"DPHub_{cx:+.2f}", (cx, -0.06, 0.355), (cx, -0.06, 0.388), 0.022, "steel_dark", seg=6))
        dp.append(k.cyl(f"DPHubBushing_{cx:+.2f}", (cx, -0.06, 0.388), (cx, -0.06, 0.402), 0.015, "galv_conduit", seg=10))
        dp.append(k.cyl(f"DPRiser_{cx:+.2f}", (cx, -0.06, 0.400), (cx, -0.06, 1.050), 0.016, "galv_conduit", seg=10))
        dp.append(k.box(f"DPRiserClamp_{cx:+.2f}", (cx, -0.036, 0.640), (0.058, 0.062, 0.020), "satin_inox",
                        bevel=0.004, seg=1))
        AD.screw(k, dp, f"DPRiserClampScr_{cx:+.2f}", (cx, -0.068, 0.640), (0, -1, 0), mat="steel_dark",
                 r=0.0045, h=0.002, slot_mat="steel", seg=8)

    # 4. BedheadVitalsChartBoard — Hanging Patient Vitals Chart Holder (back at y=0)
    vc = []
    vc.append(k.box("VCRail", (0, -0.007, 0.198), (0.330, 0.014, 0.026), "satin_inox", bevel=0.003, seg=1))
    for sx in (-0.132, 0.132):
        AD.screw(k, vc, f"VCRailScr_{sx:+.3f}", (sx, -0.014, 0.198), (0, -1, 0), mat="steel_dark", r=0.005,
                 h=0.0022, slot_mat="steel", seg=8)
    vc.append(k.box("VCBackGasket", (0, -0.004, 0), (0.272, 0.006, 0.352), "rubber", bevel=0.002, seg=1))
    vc.append(k.box("VCBoard", (0, -0.010, 0), (0.28, 0.014, 0.36), "satin_inox", bevel=0.004, seg=2))
    # rounded corner rivets and side guide tongues
    for sx in (-0.128, 0.128):
        for sz in (-0.160, 0.160):
            AD.screw(k, vc, f"VCBoardRivet_{sx:+.3f}_{sz:+.3f}", (sx, -0.017, sz), (0, -1, 0),
                     mat="steel_dark", r=0.0045, h=0.0022, slot_mat="steel", seg=8)
        for sz in (-0.060, 0.040):
            vc.append(k.box(f"VCGuide_{sx:+.3f}_{sz:+.2f}", (sx, -0.019, sz), (0.010, 0.008, 0.030),
                            "inox_brushed", bevel=0.002, seg=1))
    # top spring clip with hinge barrel, jaw plate and rivets
    vc.append(k.box("VCClipJaw", (0, -0.020, 0.158), (0.125, 0.012, 0.028), "inox_brushed", bevel=0.003, seg=1))
    vc.append(k.cyl("VCClipHinge", (-0.062, -0.026, 0.172), (0.062, -0.026, 0.172), 0.007, "satin_inox", seg=10))
    for sx in (-0.044, 0.044):
        AD.rivet(k, vc, f"VCClipRivet_{sx:+.3f}", (sx, -0.026, 0.152), (0, -1, 0), mat="steel_dark", r=0.0042,
                 h=0.0028, seg=8)
    vc.append(k.box("VCClipLip", (0, -0.021, 0.139), (0.118, 0.014, 0.012), "inox_brushed", bevel=0.003, seg=1))
    for hx in (-0.09, 0.09):
        vc.append(k.cyl(f"VCHookEye_{hx:+.2f}", (hx, -0.014, 0.198), (hx, 0.004, 0.198), 0.010, "satin_inox", seg=10))
        vc.append(k.pipe(f"VCHook_{hx:+.2f}", [
            (hx, 0.0, 0.16), (hx, 0.02, 0.20), (hx, 0.055, 0.19), (hx, 0.055, 0.13)
        ], 0.005, "satin_inox", res=4))
    vc.append(pq("VCChart", 0, -0.018, -0.010, 0.25, 0.31, UV_VITALS_CHART, "-Y"))
    # DEC-WORLD-20: hanging hospital ballpoint pen on nylon string, lower retainer pocket bar, spring coils & extra rivets!
    vc.append(k.box("VCPocketBar", (0, -0.021, -0.145), (0.258, 0.010, 0.026), "satin_inox", bevel=0.002))
    for rx in (-0.11, -0.04, 0.04, 0.11):
        AD.rivet(k, vc, f"VCPocketRiv_{rx:+.2f}", (rx, -0.026, -0.145), (0, -1, 0), mat="steel_dark", r=0.0034, h=0.002, seg=8)
    for cx in (-0.038, 0.038):
        vc.append(k.cyl(f"VCSpringCoil_{cx:+.3f}", (cx - 0.012, -0.026, 0.172), (cx + 0.012, -0.026, 0.172), 0.0095, "steel_dark", seg=12))
    vc.append(k.pipe("VCPenCord", [(0.088, -0.020, 0.165), (0.125, -0.032, 0.075), (0.118, -0.028, -0.020)], 0.0022, "plastic_black", res=4))
    vc.append(k.cyl("VCPenBody", (0.118, -0.028, -0.020), (0.118, -0.028, -0.150), 0.0048, "plastic_blue", seg=12))
    vc.append(k.cyl("VCPenTip", (0.118, -0.028, -0.150), (0.118, -0.028, -0.164), 0.0046, "satin_inox", seg=10, r2=0.0012))

    # 5. OverheadMedGasPipeRun — 3.60m Ceiling-Mounted Triple Medical Gas Pipe Run (top at Z=0, hangs -Z)
    gp = []
    plen = 3.60
    pipe_specs = [
        (-0.075, "oxygen_green",  subrect(UV_GAS_BANDS, 0.05, 0.68, 0.95, 0.98)),
        ( 0.000, "plastic_blue",  subrect(UV_GAS_BANDS, 0.05, 0.35, 0.95, 0.65)),
        ( 0.075, "yellow_hazard", subrect(UV_GAS_BANDS, 0.05, 0.02, 0.95, 0.32)),
    ]
    for py, pmat, band_uv in pipe_specs:
        gp.append(k.cyl(f"GPMain_{py:+.3f}", (-plen * 0.5, py, -0.18), (plen * 0.5, py, -0.18), 0.018,
                        "copper_pipe", seg=12))
        # brazed coupling sleeves at thirds
        for cx in (-0.52, 0.52, 1.56):
            gp.append(k.cyl(f"GPCoupling_{py:+.3f}_{cx:+.2f}", (cx - 0.038, py, -0.18), (cx + 0.038, py, -0.18),
                            0.0215, "brass", seg=12))
        for bx in (-1.05, 0.0, 1.05):
            gp.append(k.cyl(f"GPBand_{py:+.3f}_{bx:+.2f}", (bx - 0.11, py, -0.18), (bx + 0.11, py, -0.18),
                            0.0205, pmat, seg=12))
            for ex in (-0.118, 0.118):
                gp.append(k.cyl(f"GPBandBead_{py:+.3f}_{bx:+.2f}_{ex:+.3f}", (bx + ex - 0.006, py, -0.18),
                                (bx + ex + 0.006, py, -0.18), 0.0225, pmat, seg=12))
        # pipe end caps
        for ex in (-plen * 0.5, plen * 0.5):
            gp.append(k.cyl(f"GPEndCap_{py:+.3f}_{ex:+.2f}", (ex, py, -0.18), (ex + (0.012 if ex > 0 else -0.012), py, -0.18),
                            0.020, "brass", seg=12))
    # 3 ceiling trapeze drop hangers with anchors, threaded rods, strut channel and pipe saddle clamps
    for hx in (-1.35, 0.0, 1.35):
        for hy in (-0.125, 0.125):
            gp.append(k.box(f"GPAnchor_{hx:+.2f}_{hy:+.2f}", (hx, hy, -0.006), (0.044, 0.044, 0.012),
                            "ext_galv_zinc", bevel=0.002, seg=1))
            gp.append(k.cyl(f"GPRodNut_{hx:+.2f}_{hy:+.2f}", (hx, hy, -0.012), (hx, hy, -0.026), 0.010,
                            "steel_dark", seg=6))
            gp.append(k.cyl(f"GPRod_{hx:+.2f}_{hy:+.2f}", (hx, hy, -0.024), (hx, hy, -0.196), 0.006,
                            "galv_conduit", seg=8))
        gp.append(k.box(f"GPBar_{hx:+.2f}", (hx, 0, -0.205), (0.036, 0.28, 0.024), "galv_conduit", bevel=0.003, seg=1))
        for py in (-0.125, -0.075, 0.0, 0.075, 0.125):
            gp.append(k.cyl(f"GPBarWasher_{hx:+.2f}_{py:+.3f}", (hx - 0.019, py, -0.195), (hx + 0.019, py, -0.195),
                            0.011, "steel_dark", seg=8))
        for py in (-0.075, 0.0, 0.075):
            gp.append(k.cyl(f"GPSaddle_{hx:+.2f}_{py:+.3f}", (hx - 0.022, py, -0.18), (hx + 0.022, py, -0.18),
                            0.0235, "satin_inox", seg=12))
            AD.screw(k, gp, f"GPSaddleBolt_{hx:+.2f}_{py:+.3f}", (hx, py - 0.024, -0.18), (0, -1, 0),
                     mat="steel_dark", r=0.005, h=0.0025, slot_mat="steel", seg=8)
    # hanging gas identification legend plate on two strap hangers
    gp.append(k.box("GPLegendBack", (0, -0.092, -0.18), (0.460, 0.008, 0.156), "satin_inox", bevel=0.004, seg=1))
    for lx in (-0.200, 0.200):
        gp.append(k.cyl(f"GPLegendStrap_{lx:+.3f}", (lx, -0.040, -0.14),
                        (lx, -0.092, -0.14), 0.006, "satin_inox", seg=8))
        AD.rivet(k, gp, f"GPLegendRivet_{lx:+.3f}", (lx, -0.0965, -0.18), (0, -1, 0), mat="steel_dark",
                 r=0.005, h=0.003, seg=8)
    gp.append(pq("GPLegendFront", 0, -0.098, -0.18, 0.42, 0.12, UV_GAS_BANDS, "-Y"))

    # 6. WallExhaustFanBox — Square Wall Ventilation Exhaust Fan for WC/Sluice/Lab (back at y=0)
    ef = []
    ef.append(k.box("EFWallGasket", (0, -0.002, 0), (0.392, 0.004, 0.392), "rubber", bevel=0.0015, seg=1))
    ef.append(k.box("EFBackFlange", (0, -0.008, 0), (0.384, 0.014, 0.384), "enamel_white_clinic", bevel=0.006, seg=2))
    ef.append(k.box("EFFrame", (0, -0.044, 0), (0.36, 0.070, 0.36), "enamel_white_clinic", bevel=0.010, seg=2))
    ef.append(k.box("EFCavity", (0, -0.038, 0), (0.28, 0.060, 0.28), "plastic_black", bevel=0.004, seg=1))
    # fan rotor: motor hub + 4 pitched blades sitting behind the louver slats
    ef.append(k.cyl("EFMotorHousing", (0, -0.004, 0), (0, -0.030, 0), 0.060, "galv_conduit", seg=16))
    ef.append(k.cyl("EFHub", (0, -0.020, 0), (0, -0.068, 0), 0.042, "galv_conduit", seg=14))
    ef.append(k.cyl("EFHubNut", (0, -0.068, 0), (0, -0.082, 0), 0.014, "steel_dark", seg=6))
    for bi in range(4):
        a = bi * math.tau / 4.0 + math.pi / 4.0
        bx, bz = math.cos(a) * 0.088, math.sin(a) * 0.088
        ef.append(k.box(f"EFBlade_{bi}", (bx, -0.062, bz), (0.112, 0.008, 0.052), "plastic_ivory", bevel=0.004, seg=1,
                        rot=(0.32, 0, a + math.pi / 2.0)))
    # front louver grille frame, seven tilted slats, vertical divider, corner screws
    AD.louver_vent(k, ef, "EFGrille", (0.0, -0.100, 0.0), 0.318, 0.318, 7, "plastic_ivory", "plastic_ivory",
                   back_mat="plastic_black", bar_w=0.024, depth=0.040, blade_tilt=0.55, bevel=0.003, screws=True)
    # pull-cord switch hanging from bottom right of frame
    ef.append(k.cyl("EFCordGland", (0.140, -0.076, -0.176), (0.140, -0.076, -0.196), 0.010, "plastic_black", seg=8))
    ef.append(k.pipe("EFCord", [(0.140, -0.076, -0.194), (0.142, -0.080, -0.230), (0.144, -0.078, -0.262)],
                     0.0038, "plastic_ivory", res=2))
    ef.append(k.sphere("EFCordBead", (0.144, -0.078, -0.270), (0.022, 0.022, 0.026), "plastic_ivory", seg=10, rings=6))
    ef.append(k.cyl("EFCordKnot", (0.144, -0.078, -0.284), (0.144, -0.078, -0.294), 0.008, "plastic_black", seg=8))

    # 7. WardDutyRosterBoard — Framed Department Care & Duty Roster Board (back at y=0)
    rb = []
    rb.append(k.box("RBBoardBack", (0, -0.014, 0), (0.90, 0.028, 0.70), "satin_inox", bevel=0.005, seg=2))
    rb.append(k.box("RBCorkBack", (0, -0.029, 0), (0.862, 0.008, 0.662), "cork_board", bevel=0.002, seg=1))
    # moulded aluminium frame rails around the print opening (print stays at y=-0.038)
    AD.rect_ring(k, rb, "RBFrame", 0.0, -0.040, 0.0, 0.914, 0.714, 0.030, 0.020, "satin_inox",
                 bevel=0.005, seg=2, side="Y")
    for sx in (-1, 1):
        for sz in (-1, 1):
            rb.append(k.box(f"RBCornerCap_{sx:+d}{sz:+d}", (sx * 0.442, -0.043, sz * 0.342), (0.052, 0.016, 0.052),
                            "steel_dark", bevel=0.004, seg=1))
            AD.screw(k, rb, f"RBCornerScr_{sx:+d}{sz:+d}", (sx * 0.442, -0.051, sz * 0.342), (0, -1, 0),
                     mat="steel_dark", r=0.007, h=0.003, slot_mat="steel", seg=8)
    # marker ledge with end cheeks, two markers and eraser block
    rb.append(k.box("RBLedge", (0, -0.046, -0.358), (0.86, 0.052, 0.022), "satin_inox", bevel=0.004, seg=2))
    rb.append(k.box("RBLedgeLip", (0, -0.074, -0.346), (0.86, 0.008, 0.026), "satin_inox", bevel=0.003, seg=1))
    for sx in (-0.442, 0.442):
        rb.append(k.box(f"RBLedgeEnd_{sx:+.3f}", (sx, -0.048, -0.346), (0.016, 0.056, 0.046), "satin_inox",
                        bevel=0.004, seg=1))
    for mi, (mx, mmat) in enumerate(((-0.18, "enamel_red"), (-0.02, "plastic_blue"))):
        rb.append(k.cyl(f"RBMarker_{mi}", (mx, -0.058, -0.338), (mx + 0.135, -0.058, -0.338), 0.008, mmat, seg=10))
        rb.append(k.cyl(f"RBMarkerCap_{mi}", (mx + 0.135, -0.058, -0.338), (mx + 0.158, -0.058, -0.338), 0.0105,
                        "plastic_black", seg=10))
        rb.append(k.cyl(f"RBMarkerButt_{mi}", (mx - 0.020, -0.058, -0.338), (mx, -0.058, -0.338), 0.0098,
                        mmat, seg=10))
    rb.append(k.box("RBEraser", (0.250, -0.058, -0.342), (0.090, 0.038, 0.028), "paper", bevel=0.004, seg=1))
    rb.append(k.box("RBEraserSleeve", (0.250, -0.058, -0.342), (0.092, 0.026, 0.030), "enamel_red",
                    bevel=0.002, seg=1))
    # top wall-mount hanger clips
    for hx in (-0.30, 0.30):
        rb.append(k.box(f"RBHanger_{hx:+.2f}", (hx, 0.006, 0.372), (0.070, 0.014, 0.040), "satin_inox",
                        bevel=0.003, seg=1))
        AD.screw(k, rb, f"RBHangerScr_{hx:+.2f}", (hx, 0.013, 0.372), (0, 1, 0), mat="steel_dark",
                 r=0.006, h=0.003, slot_mat="steel", seg=8)
    rb.append(pq("RBFace", 0, -0.038, 0.004, 0.84, 0.64, UV_WARD_ROSTER, "-Y"))

    # 8. WallSanitizerAndGloves — Wall Elbow-Lever Alcohol 70 Dispenser + Gloves & Mask Cradle (back at y=0)
    sg = []
    sg.append(k.box("SGWallGasket", (0, -0.002, 0), (0.512, 0.004, 0.392), "rubber", bevel=0.0015, seg=1))
    sg.append(k.box("SGBack", (0, -0.010, 0), (0.50, 0.020, 0.38), "inox_brushed", bevel=0.005, seg=2))
    for sx in (-0.232, 0.232):
        for sz in (-0.172, 0.172):
            AD.screw(k, sg, f"SGBackScr_{sx:+.3f}_{sz:+.3f}", (sx, -0.020, sz), (0, -1, 0),
                     mat="steel_dark", r=0.006, h=0.0025, slot_mat="steel", seg=8)
    AD.rect_ring(k, sg, "SGBorderBead", 0.0, -0.020, 0.0, 0.468, 0.348, 0.010, 0.006, "satin_inox",
                 bevel=0.002, seg=1, side="Y")
    # Left: elbow-lever alcohol dispenser bottle, pump collar, elbow lever with pivot, nozzle & drip tray
    sg.append(k.box("SGBottle", (-0.15, -0.068, 0.02), (0.110, 0.095, 0.190), "enamel_white_clinic",
                    bevel=0.014, seg=2))
    sg.append(k.box("SGBottleShoulder", (-0.15, -0.068, 0.110), (0.086, 0.078, 0.026), "enamel_white_clinic",
                    bevel=0.009, seg=1))
    sg.append(k.cyl("SGBottleNeck", (-0.15, -0.068, 0.122), (-0.15, -0.068, 0.144), 0.024, "enamel_white_clinic",
                    seg=14))
    sg.append(k.cyl("SGBottleCollar", (-0.15, -0.068, 0.126), (-0.15, -0.068, 0.140), 0.028, "satin_inox", seg=14))
    # elbow lever arm with pivot pin, finger pad and nozzle
    sg.append(k.box("SGLeverHub", (-0.15, -0.068, 0.150), (0.034, 0.064, 0.022), "satin_inox", bevel=0.004, seg=1))
    sg.append(k.cyl("SGLeverPivot", (-0.176, -0.068, 0.150), (-0.124, -0.068, 0.150), 0.007, "brass", seg=10))
    sg.append(k.box("SGLever", (-0.15, -0.095, 0.135), (0.026, 0.120, 0.018), "satin_inox", bevel=0.004, seg=1))
    sg.append(k.box("SGLeverPad", (-0.15, -0.152, 0.132), (0.040, 0.030, 0.012), "plastic_black", bevel=0.004, seg=1))
    sg.append(k.cyl("SGNozzle", (-0.15, -0.118, 0.130), (-0.15, -0.118, 0.062), 0.0085, "satin_inox", seg=10))
    sg.append(k.cyl("SGNozzleTip", (-0.15, -0.118, 0.062), (-0.15, -0.118, 0.054), 0.0105, "plastic_black", seg=10))
    # slow-rise sight strip + label frame (label print remains at y=-0.118)
    sg.append(k.box("SGSightStrip", (-0.15, -0.1165, 0.056), (0.014, 0.004, 0.072), "saline_glass",
                    bevel=0.003, seg=1))
    for sx in (-0.098, -0.202):
        sg.append(k.box(f"SGBtlGuide_{sx:+.3f}", (sx, -0.090, 0.02), (0.010, 0.060, 0.150), "satin_inox",
                        bevel=0.003, seg=1))
    sg.append(k.box("SGDripTray", (-0.15, -0.072, -0.140), (0.130, 0.110, 0.024), "inox_brushed",
                    bevel=0.005, seg=2))
    sg.append(k.box("SGDripTrayWell", (-0.15, -0.072, -0.130), (0.096, 0.076, 0.010), "plastic_black",
                    bevel=0.003, seg=1))
    sg.append(k.box("SGDripTrayLip", (-0.15, -0.129, -0.130), (0.134, 0.010, 0.036), "inox_brushed",
                    bevel=0.004, seg=1))
    sg.append(pq("SGBtlLbl", -0.15, -0.118, 0.02, 0.095, 0.11, subrect(UV_SANITIZER_ALL, 0.04, 0.52, 0.96, 0.96), "-Y"))
    # Right: stacked glove + mask boxes inside a wire cradle (shelf, front lip rails, side dividers)
    sg.append(k.box("SGShelfLower", (0.10, -0.064, -0.128), (0.250, 0.115, 0.012), "satin_inox",
                    bevel=0.004, seg=1))
    sg.append(k.box("SGShelfMid", (0.10, -0.064, 0.016), (0.250, 0.115, 0.012), "satin_inox",
                    bevel=0.004, seg=1))
    sg.append(k.box("SGShelfUpper", (0.10, -0.064, 0.146), (0.250, 0.115, 0.012), "satin_inox",
                    bevel=0.004, seg=1))
    for sx in (0.004, 0.196):
        sg.append(k.box(f"SGShelfSide_{sx:+.3f}", (sx, -0.064, 0.010), (0.010, 0.115, 0.280), "satin_inox",
                        bevel=0.003, seg=1))
    for sz, sl in ((0.146, 0.024), (-0.128, 0.024)):
        sg.append(k.box(f"SGShelfLip_{sz:+.3f}", (0.10, -0.124, sz + 0.012), (0.238, 0.008, sl), "satin_inox",
                        bevel=0.003, seg=1))
    sg.append(k.box("SGGloveBox", (0.10, -0.062, 0.082), (0.220, 0.095, 0.120), "enamel_white_clinic",
                    bevel=0.007, seg=2))
    sg.append(k.box("SGGloveBoxFlap", (0.10, -0.063, 0.144), (0.224, 0.098, 0.010), "paper", bevel=0.002, seg=1))
    sg.append(k.box("SGGloveDispSlot", (0.10, -0.1125, 0.133), (0.150, 0.004, 0.014), "plastic_black",
                    bevel=0.004, seg=1))
    sg.append(pq("SGGloveLbl", 0.10, -0.112, 0.08, 0.19, 0.10, subrect(UV_SANITIZER_ALL, 0.04, 0.04, 0.48, 0.46), "-Y"))
    sg.append(k.box("SGMaskBox", (0.10, -0.062, -0.068), (0.220, 0.095, 0.110), "enamel_white_clinic",
                    bevel=0.007, seg=2))
    sg.append(k.box("SGMaskBoxFlap", (0.10, -0.063, -0.008), (0.224, 0.098, 0.010), "paper", bevel=0.002, seg=1))
    sg.append(k.box("SGMaskTearStrip", (0.10, -0.1125, -0.014), (0.190, 0.003, 0.010), "plastic_black",
                    bevel=0.0, seg=1))
    sg.append(pq("SGMaskLbl", 0.10, -0.112, -0.07, 0.19, 0.095, subrect(UV_SANITIZER_ALL, 0.52, 0.04, 0.96, 0.46), "-Y"))

    # 9. MopColorCodeRack — Infection-Control 3-Color Mop Hanger + 2-Bucket Caddy + Plaque (floor Z=0)
    mp = []
    # wheeled caddy frame: angle base, corner gussets, 4 swivel casters with forks and brake tabs
    mp.append(k.box("MPCaddyBase", (0, -0.04, 0.064), (0.76, 0.42, 0.036), "inox_brushed", bevel=0.006, seg=2))
    mp.append(k.box("MPCaddyLipFront", (0, -0.244, 0.082), (0.76, 0.012, 0.036), "inox_brushed", bevel=0.004, seg=1))
    for sx in (-0.32, 0.32):
        for sy in (-0.20, 0.12):
            # caster stem + fork cheeks + wheel + hex hub
            mp.append(k.cyl(f"MPCasterStem_{sx:.2f}_{sy:.2f}", (sx, sy, 0.046), (sx, sy, 0.070), 0.011, "steel_dark", seg=8))
            for fx in (-0.014, 0.014):
                mp.append(k.box(f"MPCasterFork_{sx:.2f}_{sy:.2f}_{fx:+.3f}", (sx + fx, sy, 0.036),
                                (0.006, 0.044, 0.052), "satin_inox", bevel=0.002, seg=1, rot=(0, fx * 4.0, 0)))
            mp.append(k.cyl(f"MPWheel_{sx:.2f}_{sy:.2f}", (sx - 0.012, sy, 0.025), (sx + 0.012, sy, 0.025), 0.025,
                            "rubber", seg=14))
            mp.append(k.cyl(f"MPWheelHub_{sx:.2f}_{sy:.2f}", (sx - 0.017, sy, 0.025), (sx + 0.017, sy, 0.025), 0.010,
                            "steel_dark", seg=8))
            mp.append(k.box(f"MPCasterBrake_{sx:.2f}_{sy:.2f}", (sx, sy - 0.032, 0.034), (0.026, 0.022, 0.010),
                            "enamel_red", bevel=0.002, seg=1))
    # twin mop buckets with rolled rims, wire carry handles, label plates and level ribs
    for bx, bmat, btag in ((-0.18, "enamel_red", "Red"), (0.18, "plastic_blue", "Blue")):
        mp.append(k.box(f"MPBucket{btag}", (bx, -0.04, 0.245), (0.320, 0.340, 0.320), bmat, bevel=0.016, seg=2))
        mp.append(k.box(f"MPBucketSkirt{btag}", (bx, -0.04, 0.094), (0.300, 0.320, 0.030), bmat, bevel=0.008, seg=1))
        # rolled rim as four chamfered rails
        AD.rect_ring(k, mp, f"MPBucketRim{btag}", bx, -0.04, 0.398, 0.352, 0.372, 0.026, 0.030, bmat,
                     bevel=0.007, seg=2, side="Z")
        # wire carry handle arc resting on side lugs
        for sy in (-0.21, 0.13):
            mp.append(k.cyl(f"MPBktLug{btag}_{sy:+.2f}", (bx - 0.170, sy, 0.320), (bx - 0.150, sy, 0.320), 0.014,
                            "satin_inox", seg=8))
            mp.append(k.cyl(f"MPBktLugR{btag}_{sy:+.2f}", (bx + 0.150, sy, 0.320), (bx + 0.170, sy, 0.320), 0.014,
                            "satin_inox", seg=8))
        mp.append(k.pipe(f"MPBktHandle{btag}", [
            (bx - 0.162, -0.205, 0.320), (bx - 0.150, -0.150, 0.455), (bx, -0.040, 0.492),
            (bx + 0.150, 0.070, 0.455), (bx + 0.162, 0.125, 0.320)
        ], 0.007, "satin_inox", res=3))
        # molded volume ribs on the front face
        for rz in (0.190, 0.265, 0.340):
            mp.append(k.box(f"MPBktRib{btag}_{rz:.3f}", (bx, -0.212, rz), (0.190, 0.006, 0.008),
                            "enamel_white_clinic" if btag == "Red" else "satin_inox", bevel=0.001, seg=1))
        AD.label_plate(k, mp, f"MPBktLabel{btag}", (bx, -0.2115, 0.122), (0.150, 0.040), mat="paper",
                       normal=(0, -1, 0), thickness=0.0015, rivets=False)
    # yellow down-press wringer on the blue bucket with rollers and crank lever
    mp.append(k.box("MPWringerBody", (0.18, -0.02, 0.475), (0.215, 0.235, 0.125), "yellow_hazard",
                    bevel=0.008, seg=2))
    AD.rect_ring(k, mp, "MPWringerRim", 0.18, -0.02, 0.538, 0.235, 0.255, 0.018, 0.014, "yellow_hazard",
                 bevel=0.004, seg=1, side="Z")
    mp.append(k.box("MPWringerChute", (0.18, -0.155, 0.475), (0.180, 0.045, 0.070), "yellow_hazard",
                    bevel=0.006, seg=1, rot=(math.radians(22), 0, 0)))
    for ry in (-0.072, 0.030):
        mp.append(k.cyl(f"MPWringerRoller_{ry:+.3f}", (0.082, ry, 0.502), (0.278, ry, 0.502), 0.020,
                        "rubber", seg=12))
        mp.append(k.cyl(f"MPWringerRollerAxle_{ry:+.3f}", (0.070, ry, 0.502), (0.290, ry, 0.502), 0.007,
                        "satin_inox", seg=8))
    mp.append(k.cyl("MPWringerCrankHub", (0.288, -0.02, 0.500), (0.310, -0.02, 0.500), 0.017, "steel_dark", seg=10))
    mp.append(k.box("MPWringerCrankArm", (0.300, -0.02, 0.535), (0.018, 0.018, 0.090), "satin_inox",
                    bevel=0.004, seg=1, rot=(math.radians(18), 0, 0)))
    mp.append(k.cyl("MPWringerGrip", (0.276, -0.048, 0.574), (0.324, 0.004, 0.574), 0.011, "plastic_black", seg=10))
    # twin uprights + wall rail with ladder hooks and base brackets
    for ux in (-0.245, 0.245):
        mp.append(k.box(f"MPUpright_{ux:+.3f}", (ux, 0.185, 1.050), (0.034, 0.044, 1.940), "inox_brushed",
                        bevel=0.005, seg=2))
        mp.append(k.box(f"MPUprightFoot_{ux:+.3f}", (ux, 0.150, 0.086), (0.060, 0.120, 0.012), "inox_brushed",
                        bevel=0.003, seg=1))
        mp.append(k.box(f"MPUprightGusset_{ux:+.3f}", (ux, 0.160, 0.128), (0.034, 0.050, 0.074), "inox_brushed",
                        bevel=0.004, seg=1))
        for bz in (0.70, 1.48, 1.96):
            AD.screw(k, mp, f"MPUprightBolt_{ux:+.3f}_{bz:.2f}", (ux, 0.208, bz), (0, 1, 0),
                     mat="steel_dark", r=0.0075, h=0.004, slot_mat="steel", seg=8)
    mp.append(k.box("MPWallRail", (0, 0.160, 1.48), (0.560, 0.045, 0.065), "inox_brushed", bevel=0.006, seg=2))
    mp.append(k.box("MPWallRailTop", (0, 0.160, 1.900), (0.560, 0.036, 0.040), "inox_brushed", bevel=0.004, seg=1))
    for mx, mcol in ((-0.24, "enamel_red"), (0.0, "plastic_blue"), (0.24, "yellow_hazard")):
        # ladder hook bracket + grip sleeve + pole + hanger ring + clamp collar
        mp.append(k.box(f"MPHook_{mx:+.2f}", (mx, 0.120, 1.430), (0.040, 0.040, 0.020), "satin_inox",
                        bevel=0.004, seg=1))
        mp.append(k.pipe(f"MPHookArm_{mx:+.2f}", [
            (mx, 0.160, 1.440), (mx, 0.070, 1.440), (mx, 0.060, 1.400), (mx, 0.100, 1.382), (mx, 0.115, 1.420)
        ], 0.009, "satin_inox", res=3))
        mp.append(k.cyl(f"MopPole_{mx:+.2f}", (mx, 0.125, 0.440), (mx, 0.125, 1.400), 0.014, mcol, seg=10))
        mp.append(k.cyl(f"MopGrip_{mx:+.2f}", (mx, 0.125, 1.230), (mx, 0.125, 1.390), 0.0175, "plastic_black", seg=10))
        mp.append(k.cyl(f"MopGripCap_{mx:+.2f}", (mx, 0.125, 1.390), (mx, 0.125, 1.402), 0.014, "plastic_black", seg=8))
        mp.append(k.cyl(f"MopCollar_{mx:+.2f}", (mx, 0.125, 0.452), (mx, 0.125, 0.490), 0.022, "satin_inox", seg=10))
        AD.screw(k, mp, f"MopCollarScr_{mx:+.2f}", (mx, 0.103, 0.471), (0, -1, 0), mat="steel_dark",
                 r=0.005, h=0.0024, slot_mat="steel", seg=8)
        # spread mop head: clamped ferrule + rounded apron + 11 hanging strands
        mp.append(k.box(f"MopHead_{mx:+.2f}", (mx, 0.115, 0.375), (0.175, 0.086, 0.120), "linen_hospital",
                        bevel=0.024, seg=2))
        mp.append(k.box(f"MopFerrule_{mx:+.2f}", (mx, 0.125, 0.436), (0.130, 0.060, 0.026), "satin_inox",
                        bevel=0.006, seg=1))
        for si in range(11):
            fu = (si - 5) / 5.0
            sx = mx + fu * 0.075
            sy = 0.115 + ((si * 37) % 5 - 2) * 0.012
            drop = 0.040 + ((si * 13) % 5) * 0.010
            mp.append(k.pipe(f"MopStrand_{mx:+.2f}_{si:02d}", [
                (sx, sy, 0.330), (sx + fu * 0.016, sy - 0.004, 0.330 - drop * 0.55),
                (sx + fu * 0.026, sy - 0.002, 0.330 - drop)
            ], 0.0075, "linen_hospital", res=2))
    # framed rules plaque on twin uprights with rivets
    mp.append(k.box("MPPlaqueBack", (0, 0.170, 1.820), (0.500, 0.022, 0.380), "inox_brushed", bevel=0.005, seg=2))
    AD.rect_ring(k, mp, "MPPlaqueFrame", 0.0, 0.158, 1.820, 0.500, 0.380, 0.026, 0.020, "satin_inox",
                 bevel=0.004, seg=1, side="Y")
    for sx in (-0.228, 0.228):
        for sz in (1.662, 1.978):
            AD.rivet(k, mp, f"MPPlaqueRivet_{sx:+.3f}_{sz:.3f}", (sx, 0.147, sz), (0, -1, 0),
                     mat="steel_dark", r=0.006, h=0.004, seg=8)
    mp.append(pq("MPPlaque", 0, 0.160, 1.82, 0.44, 0.32, UV_MOP_RULES, "-Y"))

    # 10-12. Framed Clinical Posters (back at y=0, front -Y)
    def make_poster(tag: str, w: float, h: float, sheet: str, frame_mat: str):
        p = []
        p.append(k.box(f"{tag}_BackBoard", (0, -0.006, 0), (w + 0.036, 0.012, h + 0.036), "cork_board",
                       bevel=0.003, seg=2))
        # Double-stepped moulded frame rails clearing the printed sheet cleanly
        AD.rect_ring(k, p, f"{tag}_Frame", 0.0, -0.018, 0.0, w + 0.064, h + 0.064, 0.032, 0.028,
                     frame_mat, bevel=0.006, seg=2, side="Y")
        AD.rect_ring(k, p, f"{tag}_InnerBead", 0.0, -0.026, 0.0, w + 0.020, h + 0.020, 0.010, 0.012,
                     "satin_inox", bevel=0.003, seg=2, side="Y")
        for sx in (-1, 1):
            for sz in (-1, 1):
                cx = sx * (w * 0.5 + 0.018)
                cz = sz * (h * 0.5 + 0.018)
                p.append(k.box(f"{tag}_Corner_{sx:+d}{sz:+d}", (cx, -0.023, cz), (0.044, 0.034, 0.044),
                               "satin_inox", bevel=0.005, seg=2))
                AD.screw(k, p, f"{tag}_CornerScr_{sx:+d}{sz:+d}", (cx, -0.040, cz), (0, -1, 0),
                         mat="steel_dark", r=0.0055, h=0.003, slot_mat="satin_inox", seg=10)
        # Mid-rail glass retention clips & top/bottom wall-hanger plates with mounting screws
        for sx in (-1, 1):
            p.append(k.box(f"{tag}_Clip_{sx:+d}", (sx * (w * 0.5 + 0.010), -0.032, 0.0), (0.016, 0.012, 0.042),
                           "satin_inox", bevel=0.003, seg=1))
        for hz in (-(h * 0.5 + 0.010), h * 0.5 + 0.010):
            p.append(k.box(f"{tag}_Hanger_{hz:+.3f}", (0.0, 0.004, hz), (0.110, 0.010, 0.034),
                           "satin_inox", bevel=0.003, seg=2))
            for hsx in (-0.036, 0.036):
                AD.screw(k, p, f"{tag}_HangScr_{hz:+.3f}_{hsx:+.3f}", (hsx, -0.002, hz), (0, -1, 0),
                         mat="steel_dark", r=0.0045, h=0.002, seg=8)
        p.append(k.box(f"{tag}_Mat", (0, -0.024, 0), (w + 0.008, 0.004, h + 0.008), "paper", bevel=0.001))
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
