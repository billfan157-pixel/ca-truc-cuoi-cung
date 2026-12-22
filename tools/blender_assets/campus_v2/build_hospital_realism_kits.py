"""Project An Sinh — AAA Hospital Realism & Lived-In Environment Kits (Blender 4.5 Cycles PBR).

Builds & Cycles-bakes 5 modular hospital realism kits (31 richly detailed sub-assets,
paired B 2005 operational <-> R 2012 abandoned PBR atlases + crisp Vietnamese medical prints):

  1. CTCC_REAL_ArchMEP        -> CAMPUS2_RealArchMEP (2048)
     - FireHoseCabinet, NurseCallHeadwall, ACIndoorUnit, ACOutdoorCondenser,
       ElectricalSwitchgear, WallPosterHandwash, WallPosterSnellen, WallPosterER,
       WallPosterRules, WallPosterXRay, WallPosterCert
  2. CTCC_REAL_ClinicalProps  -> CAMPUS2_RealClinical (2048)
     - DoctorDeskCluster, ExamScaleHeight, MayoInstrumentStand, WallSuctionSet,
       XRayLeadApronRack, DarkroomTankAndRack, LabFridgeAndClutter, IVSalineDrip
  3. CTCC_REAL_WardLife       -> CAMPUS2_RealWardLife (2048)
     - PatientBedsideClutter, FamilyCareCluster, WetFloorAndMopSet,
       CrutchesAndStools, LabCoatRack, CorkNoticeBoard, PottedIndoorPalm
  4. CTCC_REAL_AdminArchive   -> CAMPUS2_RealAdmin (2048)
     - DirectorDeskDressing, ArchiveBoxStack, SpilledFoldersFloor,
       ArchiveStepLadder, ConferenceTableSet, PedestalStandFan
  5. CTCC_REAL_BasementService -> CAMPUS2_RealService (2048)
     - MorguePrepRack, MorgueGurney, BasementWorkbench, IndustrialDrumsAndPipes,
       KitchenStationSet, LaundryRackSet, LushCourtyardPlanter

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_hospital_realism_kits.py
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
import hero_lib as H  # noqa: E402


def cell4(col: int, row: int, pad: float = 0.014):
    return ((col + pad) / 4.0, (3.0 - row + pad) / 4.0, (col + 1.0 - pad) / 4.0, (4.0 - row - pad) / 4.0)


def cell2(col: int, row: int, pad: float = 0.015):
    return ((col + pad) / 2.0, (1.0 - row + pad) / 2.0, (col + 1.0 - pad) / 2.0, (2.0 - row - pad) / 2.0)


UV_SALINE    = cell4(0, 0)
UV_ALCOHOL   = cell4(1, 0)
UV_FORMALIN  = cell4(2, 0)
UV_BIOHAZARD = cell4(3, 0)
UV_ARCHIVE   = cell4(0, 1)
UV_SHIPPING  = cell4(2, 1)
UV_WETFLOOR  = cell4(3, 1)
UV_FIRE      = cell4(0, 2)
UV_HV        = cell4(1, 2)
UV_DIRECTOR  = cell4(2, 2)
UV_THERMOS   = cell4(3, 2)

UV_GAUGE     = cell2(0, 0)
UV_XRAY_CON  = cell2(1, 0)
UV_LEDGER    = cell2(0, 1)
UV_BP_SCALE  = cell2(1, 1)


def _caster(objs, x, y, z=0.036):
    objs.append(H.cyl("CTire", (x - 0.012, y, z), (x + 0.012, y, z), 0.034, "rubber", seg=20, bevel=0.003))
    objs.append(H.cyl("CHub", (x - 0.015, y, z), (x + 0.015, y, z), 0.016, "inox_brushed", seg=16))
    objs.append(H.cyl("CRace", (x, y, z + 0.036), (x, y, z + 0.052), 0.016, "inox_brushed", seg=14))
    for s in (-1, 1):
        objs.append(H.box(f"CFork_{s}", (x + s * 0.015, y, z + 0.020), (0.005, 0.026, 0.044), "inox_brushed", bevel=0.001))


# ======================================================================================
# KIT 1: CTCC_REAL_ArchMEP — Fire Cabinet, Bedhead Gas/Humidifier, AC Units, Switchgear, Posters
# ======================================================================================

def build_arch_mep_kit():
    # 1. Wall-mounted Vietnamese Red Steel Fire Hose Cabinet + Break-Glass Call Point (DEC-WORLD-20 >=3.5k tris)
    k_am = AD.Kit("hero")
    fire = []
    fire.append(H.box("FireWallGasket", (0.0, 0.218, 0.0), (0.596, 0.006, 0.796), "rubber", bevel=0.001))
    fire.append(H.box("FireCabBody", (0.0, 0.11, 0.0), (0.58, 0.22, 0.78), "enamel_red", bevel=0.008, seg=2))
    fire.append(H.box("FireCabRecess", (0.0, 0.04, 0.0), (0.50, 0.14, 0.68), "b1_corroded_steel", bevel=0.004))
    # Visible coiled canvas fire hose w/ brass couplings + brass nozzle + spoked red gate valve inside recessed cabinet!
    hose_prof = [(0.115, -0.026), (0.178, -0.026), (0.178, 0.026), (0.115, 0.026), (0.115, -0.026)]
    fire.append(H.lathe("FireHoseCoil", hose_prof, (-0.04, 0.04, -0.06), "pipe_insul_canvas", seg=28, rot=(math.radians(90), 0, 0)))
    fire.append(H.cyl("FireHoseReelHub", (-0.04, 0.08, -0.06), (-0.04, -0.005, -0.06), 0.052, "enamel_red", seg=18))
    fire.append(H.cyl("FireNozzle", (0.14, 0.04, -0.24), (0.14, 0.04, 0.06), 0.024, "brass", seg=16, r2=0.014))
    fire.append(H.cyl("FireNozzleCollar", (0.14, 0.04, -0.25), (0.14, 0.04, -0.21), 0.030, "brass", seg=12))
    fire.append(H.cyl("FireRiserPipe", (-0.15, 0.06, -0.34), (-0.15, 0.06, 0.24), 0.022, "enamel_red", seg=14))
    fire.append(H.cyl("FireValve", (-0.15, 0.05, 0.22), (-0.15, -0.012, 0.22), 0.046, "enamel_red", seg=18))
    for k in range(4):
        a = k * math.tau / 4.0
        fire.append(H.cyl(f"FireValveSpoke_{k}", (-0.15, -0.006, 0.22), (-0.15 + math.cos(a) * 0.044, -0.006, 0.22 + math.sin(a) * 0.044), 0.005, "brass", seg=8))
    # Front steel door frame + 3 barrel hinges + perimeter screws + vent louvers + red fire lettering panel
    for sx in (-0.265, 0.265):
        fire.append(H.box(f"FireStile_{sx:+.2f}", (sx, -0.005, 0.0), (0.055, 0.022, 0.78), "enamel_red", bevel=0.004, seg=2))
    for sz in (-0.365, 0.365):
        fire.append(H.box(f"FireRail_{sz:+.2f}", (0.0, -0.005, sz), (0.58, 0.022, 0.055), "enamel_red", bevel=0.004, seg=2))
    for hz in (-0.26, 0.0, 0.26):
        AD.hinge(k_am, fire, f"FireHinge_{hz:+.2f}", (-0.292, -0.010, hz), axis="Z", length=0.064, leaf_dir=(1, 0, 0),
                 knuckle_r=0.007, leaf_w=0.022, leaf_t=0.004, mat="satin_inox", pin_mat="brass", knuckles=3, face_dir=(0, -1, 0))
    AD.louver_vent(k_am, fire, "FireVent", (0.0, -0.016, -0.30), 0.36, 0.072, 4, "enamel_red", "enamel_red", back_mat="plastic_black", bar_w=0.008, depth=0.012, bevel=0.001, screws=True)
    fire.append(H.box("FireLatch", (0.245, -0.022, 0.0), (0.024, 0.026, 0.085), "ext_moto_chrome", bevel=0.003))
    fire.append(H.cyl("FireLockCyl", (0.245, -0.026, -0.024), (0.245, -0.038, -0.024), 0.009, "brass", seg=12))
    fire.append(H.print_quad("FireDoorPrint", (0.0, -0.018, 0.18), (0.44, 0.30), "Y", "print:labels_medical_atlas", uv_rect=UV_FIRE, facing=-1))
    # Manual fire-alarm break-glass call box + bolted alarm bell + conduit riser
    fire.append(H.box("AlarmBox", (0.40, 0.035, 0.14), (0.11, 0.07, 0.11), "enamel_red", bevel=0.005, seg=2))
    fire.append(H.box("AlarmGlass", (0.40, -0.002, 0.14), (0.065, 0.008, 0.065), "paper", bevel=0.001))
    fire.append(H.cyl("AlarmBell", (0.40, 0.04, 0.32), (0.40, -0.02, 0.32), 0.072, "enamel_red", seg=24, bevel=0.004))
    fire.append(H.cyl("AlarmBellNut", (0.40, -0.018, 0.32), (0.40, -0.032, 0.32), 0.012, "brass", seg=8))
    AD.conduit_run(k_am, fire, "FireAlarmCond", [(0.40, 0.045, 0.39), (0.40, 0.045, 0.92)], 0.010, mat="galv_conduit", clip_mat="satin_inox", clip_every=0.24, clip_normal=(0, -1, 0))

    # 2. Complete Hospital Bedhead Service Panel (O2 Flowmeter + Humidifier + Reading Lamp + Call Cord, >=3.4k tris)
    head = []
    head.append(H.box("HeadWallGasket", (0.0, 0.088, 0.0), (0.955, 0.004, 0.205), "rubber", bevel=0.001))
    head.append(H.box("HeadRail", (0.0, 0.045, 0.0), (0.94, 0.09, 0.19), "enamel_white_clinic", bevel=0.008, seg=2))
    head.append(H.box("HeadStripe", (0.0, -0.002, 0.0), (0.92, 0.006, 0.045), "hospital_enamel_mint", bevel=0.001))
    for sx in (-0.468, 0.468):
        head.append(H.box(f"HeadEndCap_{sx:+.3f}", (sx, 0.045, 0.0), (0.016, 0.096, 0.198), "satin_inox", bevel=0.003))
        for sz in (-0.068, 0.068):
            AD.screw(k_am, head, f"HeadCapScr_{sx:+.3f}_{sz:+.3f}", (sx * 0.94, -0.002, sz), (0, -1, 0), mat="steel_dark", r=0.0042, h=0.0018, seg=8)
    head.append(H.box("O2Plate", (-0.28, -0.008, 0.0), (0.09, 0.018, 0.09), "oxygen_green", bevel=0.003, seg=2))
    head.append(H.cyl("O2Stem", (-0.28, -0.015, 0.0), (-0.28, -0.075, 0.0), 0.016, "ext_moto_chrome", seg=16))
    head.append(H.cyl("O2GaugeBody", (-0.34, -0.068, 0.065), (-0.34, -0.092, 0.065), 0.026, "satin_inox", seg=16))
    head.append(H.cyl("O2GaugeFace", (-0.34, -0.092, 0.065), (-0.34, -0.095, 0.065), 0.022, "enamel_white_clinic", seg=16))
    head.append(H.cyl("FlowTube", (-0.28, -0.075, 0.0), (-0.28, -0.075, 0.145), 0.013, "saline_glass", seg=16))
    head.append(H.cyl("FlowFloatBall", (-0.28, -0.075, 0.072), (-0.28, -0.075, 0.082), 0.006, "enamel_red", seg=10))
    AD.knurled_collar(k_am, head, "FlowKnob", (-0.245, -0.075, 0.025), (-0.205, -0.075, 0.025), 0.014, "oxygen_green", seg=12, ribs=8)
    head.append(H.cyl("HumidJar", (-0.28, -0.075, -0.155), (-0.28, -0.075, -0.025), 0.038, "saline_glass", seg=22))
    head.append(H.cyl("HumidCap", (-0.28, -0.075, -0.025), (-0.28, -0.075, -0.005), 0.041, "enamel_white_clinic", seg=22))
    head.append(H.box("VacPlate", (-0.10, -0.008, 0.0), (0.09, 0.018, 0.09), "plastic_blue", bevel=0.003, seg=2))
    head.append(H.cyl("VacCoupler", (-0.10, -0.016, 0.0), (-0.10, -0.046, 0.0), 0.014, "satin_inox", seg=14))
    head.append(H.box("PowerSocket", (0.14, -0.006, 0.0), (0.12, 0.016, 0.078), "plastic_ivory", bevel=0.003, seg=2))
    for px in (0.105, 0.175):
        head.append(H.cyl(f"PwrWell_{px:.3f}", (px, -0.014, 0.0), (px, -0.018, 0.0), 0.015, "plastic_black", seg=12))
    head.append(H.box("CallSocket", (0.32, -0.006, 0.0), (0.085, 0.016, 0.078), "plastic_ivory", bevel=0.003, seg=2))
    head.append(H.pipe("NurseCallCord", [
        (0.32, -0.016, -0.01), (0.34, -0.045, -0.16), (0.31, -0.035, -0.34), (0.36, -0.025, -0.46)
    ], 0.0045, "plastic_ivory", res=4))
    head.append(H.cyl("CallButton", (0.36, -0.025, -0.46), (0.36, -0.025, -0.535), 0.014, "enamel_red", seg=14))
    head.append(H.box("BedSconce", (0.0, -0.035, 0.135), (0.64, 0.085, 0.055), "enamel_white_clinic", bevel=0.006, seg=2))
    head.append(H.box("BedSconceDiff", (0.0, -0.042, 0.106), (0.60, 0.068, 0.010), "saline_glass", bevel=0.002))
    for sx in (-0.28, -0.10, 0.14, 0.32):
        for dz in (-0.034, 0.034):
            AD.screw(k_am, head, f"HeadModScr_{sx:+.2f}_{dz:+.3f}", (sx + 0.032, -0.015, dz), (0, -1, 0), mat="steel_dark", r=0.0032, h=0.0014, seg=8)

    # 3. Split AC Indoor Unit (2002-2005 Yellowed ABS + Louver + Copper Line & Drain Pipe, >=3.4k tris)
    ac_in = []
    ac_in.append(H.box("ACMountPlate", (0.0, 0.198, 0.0), (0.82, 0.010, 0.24), "galv_conduit", bevel=0.002))
    ac_in.append(H.box("ACBody", (0.0, 0.10, 0.0), (0.86, 0.20, 0.28), "plastic_ivory", bevel=0.016, seg=2))
    ac_in.append(H.box("ACIntake", (0.0, 0.002, 0.045), (0.78, 0.018, 0.14), "enamel_white_clinic", bevel=0.004, seg=2))
    for i in range(9):
        ac_in.append(H.box(f"ACSlit_{i}", (0.0, -0.008, -0.008 + i * 0.014), (0.74, 0.008, 0.006), "plastic_black", bevel=0.001))
    # Internal vertical guide vanes + twin motorized horizontal louver flaps + LED status panel
    for vx in (-0.30, -0.20, -0.10, 0.0, 0.10, 0.20, 0.30):
        ac_in.append(H.box(f"ACVane_{vx:+.2f}", (vx, 0.016, -0.092), (0.006, 0.048, 0.042), "plastic_black", bevel=0.001))
    ac_in.append(H.box("ACLouver", (0.0, -0.004, -0.092), (0.74, 0.028, 0.042), "plastic_ivory", bevel=0.004, rot=(0.35, 0, 0)))
    ac_in.append(H.box("ACLouverSub", (0.0, 0.004, -0.112), (0.74, 0.020, 0.024), "plastic_ivory", bevel=0.003, rot=(0.55, 0, 0)))
    ac_in.append(H.box("ACLedBox", (0.31, -0.005, -0.04), (0.09, 0.006, 0.026), "plastic_black", bevel=0.001))
    for lx, col in ((0.285, "bio_green"), (0.310, "yellow_hazard"), (0.335, "enamel_red")):
        ac_in.append(H.cyl(f"ACLed_{lx:.3f}", (lx, -0.006, -0.04), (lx, -0.011, -0.04), 0.0045, col, seg=8))
    AD.label_plate(k_am, ac_in, "ACSpecBadge", (-0.34, -0.002, -0.042), (0.088, 0.024), mat="satin_inox", normal=(0, -1, 0), thickness=0.0015, rivets=True, rivet_mat="steel_dark")
    # Insulated refrigerant trunking + drain pipe + bolted PVC wall saddle clamps + wall grommet
    ac_in.append(H.pipe("ACLineSet", [(0.42, 0.14, -0.07), (0.56, 0.14, -0.08), (0.58, 0.14, -0.28), (0.58, 0.22, -0.28)], 0.022, "pipe_insul_canvas", res=6))
    ac_in.append(H.pipe("ACDrainHose", [(0.42, 0.16, -0.11), (0.53, 0.16, -0.13), (0.54, 0.16, -0.34)], 0.011, "plastic_ivory", res=4))
    ac_in.append(H.cyl("ACWallGrommet", (0.58, 0.19, -0.28), (0.58, 0.215, -0.28), 0.038, "rubber", seg=16))
    for cz in (-0.12, -0.22):
        AD.pipe_clamp(k_am, ac_in, f"ACClamp_{cz:+.2f}", (0.58, 0.14, cz), 0.024, mat="satin_inox", strap_w=0.020, depth=0.06, normal=(0, -1, 0))

    # 4. Exterior Weathered AC Outdoor Condenser Unit on Rusty Wall Brackets (DEC-WORLD-20 >=3.8k tris!)
    ac_out = []
    ac_out.append(H.box("CondCase", (0.0, 0.16, 0.0), (0.78, 0.30, 0.56), "enamel_white_clinic", bevel=0.010, seg=2))
    ac_out.append(H.box("CondTop", (0.0, 0.16, 0.285), (0.80, 0.32, 0.024), "b1_corroded_steel", bevel=0.004, seg=2))
    # Full 3D concentric wire fan guard + inner blades + rear condenser louver fins + brass service valves!
    AD.fan_guard(k_am, ac_out, "CondFanGuard", (-0.12, 0.006, 0.0), (0, -1, 0), 0.215, mat="b1_corroded_steel", dark_mat="plastic_black", rings=5, spokes=8, ring_r=0.006)
    AD.louver_vent(k_am, ac_out, "CondSideVent", (0.24, 0.008, 0.04), 0.22, 0.34, 7, "enamel_white_clinic", "enamel_white_clinic", back_mat="plastic_black", bar_w=0.012, depth=0.018, bevel=0.002, screws=True)
    # Side brass refrigerant flare service valves + insulated twin copper pipe loop + rubber vibration feet
    for vz in (-0.16, -0.08):
        ac_out.append(H.cyl(f"CondValve_{vz:+.2f}", (0.39, 0.18, vz), (0.445, 0.18, vz), 0.016, "brass", seg=12))
    for sx in (-0.28, 0.28):
        ac_out.append(H.cyl(f"CondVibPad_{sx:+.2f}", (sx, 0.16, -0.285), (sx, 0.16, -0.275), 0.024, "rubber", seg=12))
        ac_out.append(H.box(f"BrkH_{sx:+.2f}", (sx, 0.16, -0.30), (0.04, 0.38, 0.04), "b1_corroded_steel", bevel=0.003))
        ac_out.append(H.box(f"BrkV_{sx:+.2f}", (sx, 0.33, -0.44), (0.04, 0.04, 0.34), "b1_corroded_steel", bevel=0.003))
        ac_out.append(H.box(f"BrkBrace_{sx:+.2f}", (sx, 0.24, -0.41), (0.028, 0.22, 0.028), "b1_corroded_steel", bevel=0.002, rot=(math.radians(42), 0, 0)))
        for az in (-0.34, -0.54):
            AD.screw(k_am, ac_out, f"BrkWallBolt_{sx:+.2f}_{az:+.2f}", (sx, 0.308, az), (0, -1, 0), mat="steel_dark", r=0.006, h=0.003, seg=6)
    ac_out.append(H.pipe("CondPipe", [(0.39, 0.18, -0.12), (0.48, 0.18, -0.14), (0.48, 0.28, 0.08), (0.48, 0.38, 0.08)], 0.018, "copper_pipe", res=5))
    ac_out.append(H.pipe("CondPipeReturn", [(0.39, 0.18, -0.08), (0.46, 0.18, -0.09), (0.46, 0.28, 0.12), (0.46, 0.38, 0.12)], 0.012, "pipe_insul_canvas", res=5))

    # 5. Industrial Floor-Standing Electrical Switchgear Cabinet (B1 LOC09 & K-F, DEC-WORLD-20 >=3.6k tris!)
    sw = []
    sw.append(H.box("SwPlinth", (0.0, 0.0, 0.06), (0.94, 0.56, 0.12), "b1_corroded_steel", bevel=0.006, seg=2))
    sw.append(H.box("SwBody", (0.0, 0.0, 1.00), (0.90, 0.52, 1.76), "ind_olive_machinery", bevel=0.010, seg=2))
    for sx in (-0.22, 0.22):
        sw.append(H.box(f"SwDoor_{sx:+.2f}", (sx, -0.268, 0.98), (0.42, 0.022, 1.66), "ind_olive_machinery", bevel=0.006, seg=2))
        AD.louver_vent(k_am, sw, f"SwVent_{sx:+.2f}", (sx, -0.282, 0.34), 0.30, 0.18, 5, "ind_olive_machinery", "ind_olive_machinery", back_mat="plastic_black", bar_w=0.012, depth=0.014, bevel=0.002, screws=True)
        for hz in (0.36, 0.98, 1.60):
            hx_side = -0.44 if sx < 0 else 0.44
            AD.hinge(k_am, sw, f"SwHinge_{sx:+.2f}_{hz:.2f}", (hx_side, -0.278, hz), axis="Z", length=0.075,
                     leaf_dir=(1 if sx < 0 else -1, 0, 0), knuckle_r=0.008, leaf_w=0.024, leaf_t=0.004, mat="satin_inox", pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    for idx, gx in enumerate((-0.28, 0.0, 0.28)):
        sw.append(H.box(f"MeterRim_{idx}", (gx, -0.282, 1.56), (0.14, 0.022, 0.14), "plastic_black", bevel=0.004, seg=2))
        sw.append(H.print_quad(f"MeterFace_{idx}", (gx, -0.295, 1.56), (0.115, 0.115), "Y", "print:dials_instruments_atlas", uv_rect=UV_GAUGE, facing=-1))
    for lx, col in ((-0.20, "enamel_red"), (-0.08, "yellow_hazard"), (0.04, "bio_green")):
        sw.append(H.cyl(f"PilotBezel_{lx:.2f}", (lx, -0.278, 1.36), (lx, -0.292, 1.36), 0.021, "satin_inox", seg=12))
        sw.append(H.cyl(f"PilotLamp_{lx:.2f}", (lx, -0.290, 1.36), (lx, -0.304, 1.36), 0.016, col, seg=12))
    sw.append(H.box("DiscBase", (0.28, -0.284, 1.18), (0.11, 0.024, 0.14), "plastic_black", bevel=0.004))
    sw.append(H.box("DiscLever", (0.28, -0.314, 1.14), (0.028, 0.045, 0.13), "enamel_red", bevel=0.004))
    sw.append(H.print_quad("SwHVSign", (-0.18, -0.282, 0.92), (0.26, 0.26), "Y", "print:labels_medical_atlas", uv_rect=UV_HV, facing=-1))
    for cx in (-0.30, -0.14, 0.14, 0.30):
        sw.append(H.cyl(f"SwGland_{cx:+.2f}", (cx, 0.08, 1.87), (cx, 0.08, 1.92), 0.030, "brass", seg=8))
        sw.append(H.cyl(f"SwCond_{cx:+.2f}", (cx, 0.08, 1.88), (cx, 0.08, 2.38), 0.022, "b1_corroded_steel", seg=14))

    # 6. Framed Vietnamese Clinical Wall Posters (6 distinct authentic hospital posters — AAA mitered frames & fasteners!)
    k_ad = AD.Kit("hero")
    def make_poster(tag, w, h, sheet, frame_kind="ext_ironwood_wet"):
        p = []
        p.append(H.box(f"{tag}_Gasket", (0.0, 0.024, 0.0), (w + 0.056, 0.004, h + 0.056), "rubber", bevel=0.001, seg=1))
        p.append(H.box(f"{tag}_Back", (0.0, 0.014, 0.0), (w + 0.044, 0.020, h + 0.044), frame_kind, bevel=0.005, seg=2))
        AD.rect_ring(k_ad, p, f"{tag}_OuterFrame", 0.0, 0.000, 0.0, w + 0.068, h + 0.068, 0.032, 0.026,
                     frame_kind, bevel=0.005, seg=2, side="Y")
        AD.rect_ring(k_ad, p, f"{tag}_InnerLip", 0.0, -0.008, 0.0, w + 0.018, h + 0.018, 0.009, 0.010,
                     "satin_inox", bevel=0.002, seg=2, side="Y")
        for sx in (-1, 1):
            for sz in (-1, 1):
                cx = sx * (w * 0.5 + 0.018)
                cz = sz * (h * 0.5 + 0.018)
                p.append(H.box(f"{tag}_Corner_{sx:+d}{sz:+d}", (cx, -0.006, cz), (0.042, 0.024, 0.042),
                               "satin_inox", bevel=0.004, seg=2))
                AD.screw(k_ad, p, f"{tag}_Scr_{sx:+d}{sz:+d}", (cx, -0.019, cz), (0, -1, 0),
                         mat="steel_dark", r=0.005, h=0.0025, slot_mat="satin_inox", seg=10)
        for sx in (-1, 1):
            p.append(H.box(f"{tag}_Clip_{sx:+d}", (sx * (w * 0.5 + 0.008), -0.012, 0.0), (0.014, 0.010, 0.036),
                           "satin_inox", bevel=0.002, seg=1))
        for hz in (-(h * 0.5 + 0.018), h * 0.5 + 0.018):
            p.append(H.box(f"{tag}_Cleat_{hz:+.3f}", (0.0, 0.018, hz), (0.100, 0.010, 0.028), "satin_inox", bevel=0.002))
        p.append(H.box(f"{tag}_Mat", (0.0, 0.002, 0.0), (w + 0.01, 0.005, h + 0.01), "paper", bevel=0.001))
        p.append(H.print_quad(f"{tag}_Print", (0.0, -0.004, 0.0), (w, h), "Y", f"print:{sheet}", facing=-1))
        return p

    return {
        "FireHoseCabinet":    fire,
        "NurseCallHeadwall":  head,
        "ACIndoorUnit":       ac_in,
        "ACOutdoorCondenser": ac_out,
        "ElectricalSwitchgear": sw,
        "WallPosterHandwash": make_poster("Handwash", 0.44, 0.58, "poster_handwash_6step", "inox_brushed"),
        "WallPosterSnellen":  make_poster("Snellen",  0.46, 0.62, "poster_snellen_chart",  "inox_brushed"),
        "WallPosterER":       make_poster("ERProto",  0.76, 0.56, "poster_er_protocol",    "inox_brushed"),
        "WallPosterRules":    make_poster("WardRule", 0.52, 0.68, "poster_ward_rules",     "ext_ironwood_wet"),
        "WallPosterXRay":     make_poster("XRayWarn", 0.48, 0.48, "poster_xray_safety",    "b1_corroded_steel"),
        "WallPosterCert":     make_poster("DirCert",  0.64, 0.48, "poster_director_cert",  "ext_ironwood_wet"),
    }


# ======================================================================================
# KIT 2: CTCC_REAL_ClinicalProps — Doctor Desk, Scale, Mayo Stand, Suction, X-Ray, Darkroom, Lab, IV
# ======================================================================================

def build_clinical_props_kit():
    # 1. Doctor's Outpatient Desk Clutter Ensemble (rests on desk top Z=0!)
    doc = []
    # Green/beige desk blotter + open Vietnamese clinical examination logbook & prescription pad
    doc.append(H.box("DocBlotter", (-0.02, -0.02, 0.004), (0.58, 0.38, 0.008), "cloth_olive", bevel=0.002))
    doc.append(H.box("ExamBook", (-0.06, -0.02, 0.016), (0.36, 0.25, 0.018), "paper", bevel=0.003, rot=(0, 0, -0.06)))
    doc.append(H.print_quad("ExamBookPage", (-0.06, -0.02, 0.027), (0.34, 0.23), "Z", "print:dials_instruments_atlas", uv_rect=UV_LEDGER, facing=1, rot=(0, 0, -0.06)))
    doc.append(H.cyl("DocPen", (0.14, -0.08, 0.014), (0.20, 0.05, 0.014), 0.0045, "plastic_blue", seg=8))
    # Open mercury sphygmomanometer (máy đo huyết áp thủy ngân để bàn) on right!
    doc.append(H.box("BPBase", (0.34, 0.05, 0.022), (0.12, 0.28, 0.044), "enamel_white_clinic", bevel=0.005, rot=(0, 0, -0.18)))
    doc.append(H.box("BPLid", (0.36, 0.18, 0.16), (0.11, 0.024, 0.26), "enamel_white_clinic", bevel=0.004, rot=(0.08, 0, -0.18)))
    doc.append(H.print_quad("BPScale", (0.354, 0.165, 0.16), (0.086, 0.23), "Y", "print:dials_instruments_atlas", uv_rect=UV_BP_SCALE, facing=-1, rot=(0.08, 0, -0.18)))
    doc.append(H.sphere("BPBulb", (0.29, -0.09, 0.026), (0.046, 0.082, 0.046), "rubber", seg=12, rings=8))
    # Coiled binaural doctor's stethoscope resting left of blotter!
    doc.append(H.pipe("StethTube", [
        (-0.34, -0.10, 0.012), (-0.42, -0.02, 0.012), (-0.40, 0.10, 0.014),
        (-0.30, 0.12, 0.014), (-0.26, 0.03, 0.012), (-0.33, -0.04, 0.014)
    ], 0.0055, "rubber", res=4))
    doc.append(H.cyl("StethChest", (-0.33, -0.04, 0.005), (-0.33, -0.04, 0.022), 0.024, "ext_moto_chrome", seg=14))
    # Wooden hospital stamp rack + blue ink pad + gooseneck clinical desk lamp + stacked patient files
    doc.append(H.box("InkPad", (0.18, 0.15, 0.012), (0.11, 0.075, 0.022), "plastic_blue", bevel=0.003))
    for k in range(3):
        doc.append(H.cyl(f"Stamp_{k}", (0.04 + k * 0.034, 0.17, 0.005), (0.04 + k * 0.034, 0.17, 0.075), 0.011, "wood", seg=8))
    doc.append(H.cyl("LampBase", (-0.42, 0.18, 0.0), (-0.42, 0.18, 0.028), 0.078, "enamel_lamp", seg=16))
    doc.append(H.pipe("LampNeck", [(-0.42, 0.18, 0.025), (-0.44, 0.21, 0.24), (-0.35, 0.14, 0.36), (-0.28, 0.09, 0.32)], 0.008, "ext_moto_chrome", res=4))
    doc.append(H.lathe("LampShade", ((0.018, 0), (0.032, 0.02), (0.088, 0.105), (0.084, 0.108), (0.015, 0.01)),
                       (-0.26, 0.08, 0.25), "enamel_lamp", seg=18, rot=(0.55, 0.45, 0)))

    # 2. Classic Vietnamese Standing Mechanical Hospital Weight & Height Scale (AAA ribbed mat, dual poises, wheels!)
    k_ad = AD.Kit("hero")
    scale = []
    scale.append(H.box("ScaleBase", (0.0, 0.0, 0.058), (0.36, 0.46, 0.105), "enamel_white_clinic", bevel=0.012, seg=2))
    scale.append(H.box("ScaleSkirt", (0.0, 0.0, 0.014), (0.38, 0.48, 0.024), "b1_corroded_steel", bevel=0.004, seg=2))
    for sx in (-0.15, 0.15):
        scale.append(H.cyl(f"ScaleWheel_{sx:+.2f}", (sx - 0.012, 0.23, 0.028), (sx + 0.012, 0.23, 0.028), 0.028, "rubber", seg=16))
        scale.append(H.cyl(f"ScaleFoot_{sx:+.2f}", (sx, -0.20, 0.0), (sx, -0.20, 0.016), 0.022, "rubber", seg=14))
    scale.append(H.box("ScaleMat", (0.0, -0.02, 0.114), (0.31, 0.38, 0.010), "rubber", bevel=0.003, seg=2))
    for ri in range(10):
        ry = -0.185 + ri * 0.036
        scale.append(H.box(f"ScaleTread_{ri}", (0.0, ry, 0.1205), (0.28, 0.012, 0.004), "rubber", bevel=0.001))
    # Bolted column flange + tapered steel pillar + graduated dual poise balance beam!
    scale.append(H.box("ScaleColFlange", (0.0, 0.21, 0.120), (0.125, 0.115, 0.024), "inox_brushed", bevel=0.004, seg=2))
    for fx in (-0.044, 0.044):
        AD.screw(k_ad, scale, f"ScaleFlangeScr_{fx:+.3f}", (fx, 0.165, 0.132), (0, 0, 1), mat="steel_dark", r=0.005, h=0.0025, seg=8)
    scale.append(H.box("ScalePost", (0.0, 0.21, 0.72), (0.075, 0.065, 1.30), "enamel_white_clinic", bevel=0.007, seg=2))
    scale.append(H.box("ScaleHeadYoke", (0.0, 0.175, 1.36), (0.12, 0.12, 0.11), "enamel_white_clinic", bevel=0.008, seg=2))
    scale.append(H.box("ScaleBeamBox", (0.0, 0.15, 1.36), (0.50, 0.085, 0.092), "inox_brushed", bevel=0.006, seg=2))
    scale.append(H.box("ScaleBeamUpper", (0.04, 0.105, 1.382), (0.44, 0.014, 0.018), "ext_moto_chrome", bevel=0.002))
    scale.append(H.box("ScaleBeamLower", (0.04, 0.105, 1.340), (0.44, 0.014, 0.018), "ext_moto_chrome", bevel=0.002))
    scale.append(H.box("ScaleSliderBig", (0.08, 0.102, 1.340), (0.056, 0.036, 0.042), "brass", bevel=0.004, seg=2))
    scale.append(H.box("ScaleSliderSml", (-0.07, 0.102, 1.382), (0.032, 0.028, 0.030), "brass", bevel=0.003, seg=2))
    scale.append(H.cyl("ScaleZeroKnob", (-0.23, 0.15, 1.36), (-0.265, 0.15, 1.36), 0.016, "brass", seg=16))
    # Telescoping chrome height rod + locking thumbscrew collar + hinged folding head-measurer arm
    scale.append(H.box("HeightRod", (0.0, 0.248, 1.32), (0.024, 0.018, 1.36), "ext_moto_chrome", bevel=0.003, seg=2))
    scale.append(H.box("HeightSlider", (0.0, 0.248, 1.94), (0.042, 0.036, 0.046), "inox_brushed", bevel=0.004, seg=2))
    AD.knurled_collar(k_ad, scale, "HeightLockKnob", (0.020, 0.248, 1.94), (0.044, 0.248, 1.94), 0.011, "plastic_black", seg=12, ribs=8)
    scale.append(H.box("HeightArm", (0.0, 0.135, 1.94), (0.034, 0.23, 0.018), "enamel_red", bevel=0.004, seg=2))
    scale.append(H.box("HeightArmTip", (0.0, 0.022, 1.932), (0.052, 0.024, 0.026), "rubber", bevel=0.005, seg=2))

    # 3. Mobile Stainless Mayo Surgical Instrument Stand (Trauma / Minor Surgery / Morgue)
    mayo = []
    mayo.append(H.box("MayoBaseL", (-0.22, 0.0, 0.075), (0.036, 0.50, 0.036), "ext_moto_chrome", bevel=0.004))
    mayo.append(H.box("MayoBaseR", (0.22, 0.0, 0.075), (0.036, 0.50, 0.036), "ext_moto_chrome", bevel=0.004))
    mayo.append(H.box("MayoBaseBack", (0.0, 0.23, 0.075), (0.48, 0.036, 0.036), "ext_moto_chrome", bevel=0.004))
    for cx in (-0.22, 0.22):
        for cy in (-0.23, 0.23):
            _caster(mayo, cx, cy, 0.032)
    mayo.append(H.cyl("MayoPost", (0.0, 0.23, 0.08), (0.0, 0.23, 0.92), 0.016, "ext_moto_chrome", seg=12))
    mayo.append(H.box("MayoTray", (0.0, 0.02, 0.92), (0.54, 0.38, 0.024), "inox_brushed", bevel=0.006))
    mayo.append(H.box("SurgDrape", (0.0, 0.02, 0.936), (0.48, 0.32, 0.008), "curtain_mint", bevel=0.003))
    # Kidney dish + surgical scissors + hemostats + gauze roll + amber betadine bottle
    mayo.append(H.cyl("KidneyDish", (-0.12, 0.02, 0.94), (-0.12, 0.02, 0.978), 0.075, "inox_brushed", seg=16))
    for k in range(3):
        mayo.append(H.cyl(f"Inst_{k}", (0.02 + k * 0.035, -0.09, 0.946), (0.04 + k * 0.035, 0.11, 0.946), 0.004, "ext_moto_chrome", seg=6))
    mayo.append(H.cyl("Betadine", (0.18, 0.08, 0.94), (0.18, 0.08, 1.07), 0.028, "amber_bottle", seg=14))
    mayo.append(H.cyl("GauzeRoll", (0.17, -0.06, 0.94), (0.17, -0.06, 1.01), 0.032, "doctor_blouse", seg=14))

    # 4. Twin-Jar Mobile Medical Vacuum Suction Unit (ER / Trauma / Minor Surgery)
    suct = []
    suct.append(H.box("SuctBase", (0.0, 0.0, 0.10), (0.44, 0.36, 0.08), "enamel_white_clinic", bevel=0.008))
    for cx in (-0.17, 0.17):
        for cy in (-0.13, 0.13):
            _caster(suct, cx, cy, 0.032)
    suct.append(H.box("SuctMotor", (0.0, 0.04, 0.34), (0.36, 0.28, 0.42), "enamel_white_clinic", bevel=0.010))
    suct.append(H.print_quad("SuctGauge", (0.0, -0.103, 0.46), (0.085, 0.085), "Y", "print:dials_instruments_atlas", uv_rect=UV_GAUGE, facing=-1))
    # Two clear glass suction collection jars on top with rubber stoppers & coiled tubing!
    for sx in (-0.095, 0.095):
        suct.append(H.cyl(f"SuctJar_{sx:+.2f}", (sx, 0.0, 0.55), (sx, 0.0, 0.80), 0.068, "saline_glass", seg=18))
        suct.append(H.cyl(f"SuctCap_{sx:+.2f}", (sx, 0.0, 0.80), (sx, 0.0, 0.83), 0.072, "rubber", seg=16))
    suct.append(H.pipe("SuctTube", [
        (-0.095, 0.0, 0.83), (-0.095, -0.04, 0.94), (0.095, -0.04, 0.94), (0.095, 0.0, 0.83)
    ], 0.008, "rubber", res=4))
    suct.append(H.pipe("SuctHandle", [(-0.18, 0.14, 0.52), (-0.18, 0.18, 0.86), (0.18, 0.18, 0.86), (0.18, 0.14, 0.52)], 0.011, "ext_moto_chrome", res=3))

    # 5. X-Ray Lead Protective Apron Wall Rack + Stacked Aluminum Film Cassettes
    apron = []
    apron.append(H.box("ApronRail", (0.0, 0.025, 1.56), (1.10, 0.05, 0.10), "inox_brushed", bevel=0.005))
    for ax in (-0.28, 0.28):
        apron.append(H.pipe(f"ApronHanger_{ax:+.2f}", [(ax - 0.20, -0.06, 1.52), (ax, -0.06, 1.58), (ax + 0.20, -0.06, 1.52)], 0.010, "ext_moto_chrome", res=3))
        # Draped heavy leaded-rubber X-ray protective apron!
        def apron_fn(u, v, ox=ax):
            x = ox + (u - 0.5) * (0.46 + (1.0 - v) * 0.08)
            y = -0.072 - 0.014 * math.sin(u * math.tau * 1.5) * (1.0 - v * 0.6)
            z = 0.58 + v * 0.96
            return (x, y, z)
        apron.append(H.sculpted_grid(f"LeadApron_{ax:+.2f}", 10, 10, apron_fn, "lead_apron_blue", thickness=0.012))
        apron.append(H.box(f"ApronPocket_{ax:+.2f}", (ax, -0.095, 1.04), (0.20, 0.016, 0.16), "lead_apron_blue", bevel=0.004))
    # Stacked aluminum X-ray film cassette box on floor beneath rack
    apron.append(H.box("CassetteRack", (0.0, -0.18, 0.22), (0.56, 0.34, 0.44), "hospital_enamel_mint", bevel=0.006))
    for k in range(5):
        apron.append(H.box(f"Cassette_{k}", (-0.18 + k * 0.09, -0.18, 0.26), (0.028, 0.30, 0.38), "inox_brushed", bevel=0.003))

    # 6. X-Ray Darkroom 3-Tank Wet Film Developing Station + Hanging Films + Red Safelight
    dark = []
    dark.append(H.box("TankBody", (0.0, 0.0, 0.44), (1.36, 0.62, 0.88), "inox_brushed", bevel=0.010))
    for idx, tx in enumerate((-0.40, 0.0, 0.40)):
        dark.append(H.box(f"TankWell_{idx}", (tx, 0.0, 0.86), (0.34, 0.48, 0.06), "b1_corroded_steel", bevel=0.004))
        dark.append(H.box(f"TankRim_{idx}", (tx, 0.0, 0.895), (0.38, 0.52, 0.018), "ext_moto_chrome", bevel=0.003))
    # Overhead film drying line with 4 clipped wet chest X-ray film hangers!
    dark.append(H.pipe("DryBar", [(-0.66, 0.26, 0.88), (-0.66, 0.26, 1.78), (0.66, 0.26, 1.78), (0.66, 0.26, 0.88)], 0.012, "ext_moto_chrome", res=3))
    for k in range(4):
        fx = -0.46 + k * 0.305
        dark.append(H.box(f"FilmClip_{k}", (fx, 0.26, 1.76), (0.24, 0.014, 0.020), "ext_moto_chrome", bevel=0.002))
        dark.append(H.box(f"DryFilm_{k}", (fx, 0.255, 1.56), (0.24, 0.006, 0.34), "lead_apron_blue", bevel=0.001, rot=(0.04 * (k % 2), 0, 0)))
    # Hanging darkroom red safelight lantern box
    dark.append(H.box("Safelight", (0.0, 0.24, 1.94), (0.24, 0.16, 0.16), "enamel_red", bevel=0.006))

    # 7. Clinical Lab Biohazard Refrigerator + Top Specimen Tray + 5-Caster Swivel Lab Stool
    lab = []
    lab.append(H.box("LabFridge", (0.0, 0.0, 0.79), (0.64, 0.64, 1.54), "enamel_white_clinic", bevel=0.014, seg=2))
    for fx in (-0.26, 0.26):
        for fy in (-0.26, 0.26):
            lab.append(H.cyl(f"FridgeFoot_{fx:+.2f}_{fy:+.2f}", (fx, fy, 0.0), (fx, fy, 0.026), 0.024, "rubber", seg=14))
    lab.append(H.box("FridgeGaskTop", (0.0, -0.320, 1.33), (0.61, 0.014, 0.43), "rubber", bevel=0.003))
    lab.append(H.box("FridgeGaskBot", (0.0, -0.320, 0.57), (0.61, 0.014, 1.05), "rubber", bevel=0.003))
    lab.append(H.box("FridgeDoorTop", (0.0, -0.334, 1.33), (0.60, 0.034, 0.42), "enamel_white_clinic", bevel=0.010, seg=2))
    lab.append(H.box("FridgeDoorBot", (0.0, -0.334, 0.57), (0.60, 0.034, 1.04), "enamel_white_clinic", bevel=0.010, seg=2))
    for hz in (0.14, 1.06, 1.52):
        AD.hinge(k_ad, lab, f"FridgeHinge_{hz:.2f}", (-0.304, -0.334, hz), axis="Z", length=0.056,
                 leaf_dir=(1, 0, 0), knuckle_r=0.008, leaf_w=0.022, leaf_t=0.005, mat="inox_brushed",
                 pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    for hz_h in (0.88, 1.24):
        lab.append(H.pipe(f"FridgeHandle_{hz_h:.2f}", [
            (0.24, -0.348, hz_h - 0.10), (0.24, -0.384, hz_h - 0.09),
            (0.24, -0.384, hz_h + 0.09), (0.24, -0.348, hz_h + 0.10)
        ], 0.011, "ext_moto_chrome", res=5))
    lab.append(H.box("FridgeThermoBox", (0.16, -0.354, 1.44), (0.14, 0.016, 0.058), "plastic_black", bevel=0.003))
    lab.append(H.print_quad("FridgeBio", (-0.04, -0.353, 1.33), (0.20, 0.20), "Y", "print:labels_medical_atlas", uv_rect=UV_BIOHAZARD, facing=-1))
    AD.louver_vent(k_ad, lab, "FridgeKickVent", (0.0, -0.324, 0.055), 0.52, 0.068, 3, "b1_corroded_steel", "b1_corroded_steel",
                   back_mat="plastic_black", bar_w=0.008, depth=0.012, bevel=0.001, screws=False)
    # Top specimen tray w/ test-tube rack (6 capped vials) + reagent bottles resting on fridge top (Z=1.56)!
    lab.append(H.box("FridgeTopTray", (-0.06, -0.02, 1.572), (0.36, 0.26, 0.020), "inox_brushed", bevel=0.004, seg=2))
    lab.append(H.box("FridgeTubeRack", (-0.14, -0.02, 1.615), (0.16, 0.072, 0.068), "inox_brushed", bevel=0.003))
    for vi in range(5):
        vx = -0.195 + vi * 0.028
        lab.append(H.cyl(f"FridgeVial_{vi}", (vx, -0.02, 1.585), (vx, -0.02, 1.690), 0.0085, "saline_glass", seg=12))
        lab.append(H.cyl(f"FridgeVialCap_{vi}", (vx, -0.02, 1.688), (vx, -0.02, 1.704), 0.0095, "enamel_red" if vi % 2 == 0 else "plastic_blue", seg=10))
    for bx, bmat in ((0.03, "amber_bottle"), (0.11, "saline_glass")):
        lab.append(H.cyl(f"FridgeBot_{bx:.2f}", (bx, 0.02, 1.582), (bx, 0.02, 1.705), 0.030, bmat, seg=16, bevel=0.003))
        lab.append(H.cyl(f"FridgeBotCap_{bx:.2f}", (bx, 0.02, 1.705), (bx, 0.02, 1.725), 0.018, "plastic_black", seg=12))
    # Stainless 5-caster swivel lab stool beside fridge w/ foot ring & pneumatic cylinder!
    sx, sy = 0.68, -0.12
    lab.append(H.cyl("StoolGasCyl", (sx, sy, 0.14), (sx, sy, 0.42), 0.026, "plastic_black", seg=18))
    lab.append(H.cyl("StoolPost", (sx, sy, 0.36), (sx, sy, 0.52), 0.018, "ext_moto_chrome", seg=16))
    lab.append(H.lathe("StoolSeat", [
        (0.0, 0.515), (0.165, 0.515), (0.172, 0.528), (0.172, 0.562), (0.158, 0.576), (0.0, 0.580)
    ], (sx, sy, 0.0), "clinic_teal_vinyl", seg=32))
    ring_pts = [(sx + math.cos(k * math.tau / 24) * 0.165, sy + math.sin(k * math.tau / 24) * 0.165, 0.22) for k in range(24)]
    lab.append(H.pipe("StoolRing", ring_pts, 0.0085, "ext_moto_chrome", res=3, cyclic=True))
    for a in range(0, 360, 72):
        rad = math.radians(a)
        ex, ey = sx + math.cos(rad) * 0.22, sy + math.sin(rad) * 0.22
        lab.append(H.cyl(f"StoolLeg_{a}", (sx, sy, 0.16), (ex, ey, 0.088), 0.013, "ext_moto_chrome", seg=12))
        _caster(lab, ex, ey, 0.032)

    # 8. Hanging IV Saline 500ml Bottle + Sculpted Hanging Cage + Drip Chamber + Roller Clamp + Coiled Tubing!
    iv = []
    # Wire/plastic hanging basket cradle gripping bottle bottom + suspension hook loop
    iv.append(H.pipe("IVHookLoop", [
        (0, 0, 0.0), (0.012, 0, -0.025), (0, 0, -0.055), (-0.044, 0, -0.082), (-0.044, 0, -0.242),
        (0.0, 0, -0.252), (0.044, 0, -0.242), (0.044, 0, -0.082), (0, 0, -0.055)
    ], 0.0038, "plastic_ivory", res=6))
    for rz in (-0.088, -0.165, -0.236):
        c_pts = [(math.cos(k * math.tau / 20) * 0.043, math.sin(k * math.tau / 20) * 0.043, rz) for k in range(20)]
        iv.append(H.pipe(f"IVCageRing_{rz:.3f}", c_pts, 0.0028, "plastic_ivory", res=3, cyclic=True))
    # Smooth 36-seg 500ml glass/HDPE IV saline bottle w/ aluminum crimp cap & rubber stopper!
    iv.append(H.lathe("IVBottle", [
        (0, 0), (0.036, 0), (0.040, 0.012), (0.040, 0.148), (0.035, 0.164),
        (0.021, 0.184), (0.021, 0.198), (0.023, 0.202), (0.018, 0.205), (0, 0.205)
    ], (0, 0, -0.252), "saline_glass", seg=36, rot=(math.radians(180), 0, 0)))
    iv.append(H.cyl("IVCrimpCap", (0, 0, -0.252), (0, 0, -0.268), 0.022, "inox_brushed", seg=24, bevel=0.002))
    iv.append(H.cyl("IVSpike", (0, 0, -0.266), (0, 0, -0.292), 0.009, "plastic_blue", seg=16))
    iv.append(H.print_quad("IVLbl", (0.0, -0.0415, -0.155), (0.060, 0.088), "Y", "print:labels_medical_atlas", uv_rect=UV_SALINE, facing=-1))
    # Transparent drip chamber + fluid meniscus + molded roller-clamp flow regulator + Y-port + luer needle hub!
    iv.append(H.lathe("DripChamber", [
        (0.009, -0.290), (0.013, -0.298), (0.013, -0.358), (0.007, -0.372), (0.005, -0.382)
    ], (0, 0, 0), "saline_glass", seg=24))
    iv.append(H.cyl("DripFluid", (0, 0, -0.358), (0, 0, -0.328), 0.011, "plastic_blue", seg=18))
    iv.append(H.box("RollerClampBody", (0.012, -0.016, -0.54), (0.018, 0.022, 0.056), "plastic_blue", bevel=0.004, seg=2))
    iv.append(H.cyl("RollerClampWheel", (0.004, -0.025, -0.54), (0.020, -0.025, -0.54), 0.011, "enamel_white_clinic", seg=16))
    iv.append(H.cyl("YInjectionPort", (-0.018, -0.026, -0.82), (-0.002, -0.026, -0.79), 0.0075, "yellow_hazard", seg=12))
    iv.append(H.cyl("LuerLockHub", (0.0, 0.0, -1.07), (0.0, 0.0, -1.11), 0.0065, "bio_green", seg=14))
    iv.append(H.pipe("IVTubing", [
        (0, 0, -0.378), (0.012, -0.016, -0.54), (-0.016, -0.028, -0.72),
        (-0.022, -0.024, -0.86), (0.028, -0.018, -0.97), (0.0, 0.0, -1.08)
    ], 0.0042, "saline_glass", res=7))

    return {
        "DoctorDeskCluster":   doc,
        "ExamScaleHeight":     scale,
        "MayoInstrumentStand": mayo,
        "WallSuctionSet":      suct,
        "XRayLeadApronRack":   apron,
        "DarkroomTankAndRack": dark,
        "LabFridgeAndClutter": lab,
        "IVSalineDrip":        iv,
    }


# ======================================================================================
# KIT 3: CTCC_REAL_WardLife — Nightstand Clutter, Family Tote/Mat, Mop/WetSign, Crutches, Coat, Board, Palm
# ======================================================================================

def build_ward_life_kit():
    # 1. Patient Nightstand Personal Clutter (rests on cabinet top Z=0)
    ns = []
    # Blue Vietnamese plastic water pitcher (ca nhựa có nắp)
    ns.append(H.lathe("Pitcher", ((0, .003), (.046, .003), (.047, 0), (.053, 0),
        (.055,.006), (.061,.152), (.064,.155), (.064,.16), (.059,.164), (0,.164)),
        (-.09,.02,0), "plastic_blue", seg=36))
    ns.append(H.lathe("PitcherLid", ((.057,.159), (.065,.161), (.065,.166), (.06,.168),
        (.052,.169), (.017,.171), (.012,.175), (.014,.181), (.009,.183), (0,.183)),
        (-.09,.02,0), "plastic_ivory", seg=36))
    for i in range(6):
        z = .032 + .019*i
        ns.append(H.box("RaisedTick", (-.09,-.035-.04*z,z), (.019 if i%2 else .01,.002,.0016),
                        "plastic_ivory", bevel=.0002, seg=1))
    ns.append(H.pipe("PitcherH", [(-0.148, 0.02, 0.145), (-0.175, 0.02, 0.135), (-0.175, 0.02, 0.055), (-0.145, 0.02, 0.045)], 0.008, "plastic_blue", res=3))
    # Ceramic soup bowl + spoon + paper medicine packet + pill blister + folded newspaper
    ns.append(H.lathe("RiceBowl", ((0,.005),(.024,.005),(.025,0),(.031,0),(.032,.007),
        (.042,.012),(.053,.023),(.061,.04),(.064,.057),(.063,.060),(.060,.060),(.057,.042),
        (.049,.025),(.039,.016),(.027,.012),(0,.012)), (.08,-.03,0), "ceramic", seg=40))
    ns.append(H.lathe("BlueGlaze", ((.063,.052),(.0645,.056),(.064,.057)), (.08,-.03,0), "plastic_blue", seg=40))
    ns.append(H.sphere("SpoonBowl", (.059,-.035,.021), (.037,.025,.006), "ext_moto_chrome",
                       seg=18, rings=8, rot=(0,-.29,.16)))
    ns.append(H.cyl("BowlSpoon", (.07,-.033,.023), (.158,-.017,.079), .0035, "ext_moto_chrome", seg=14))
    ns.append(H.box("MedPacket", (0.06, 0.09, 0.008), (0.12, 0.08, 0.012), "paper", bevel=0.002, rot=(0, 0, -0.22)))
    ns.append(H.lathe("MedBottle", ((0,0),(.018,0),(.02,.004),(.02,.047),(.018,.052),
        (.011,.056),(.011,.066),(0,.066)), (-.012,-.106,0), "amber_bottle", seg=28))
    ns.append(H.lathe("MedCap", ((.011,.056),(.014,.057),(.014,.068),(.012,.07),(0,.07)),
                      (-.012,-.106,0), "plastic_ivory", seg=24))
    ns.append(H.lathe("MedLabel", ((.0203,.01),(.0203,.041)),(-.012,-.106,0),"paper",seg=28))
    # Companion blister foil strip + 4 capsules + sculpted folded bedside washcloth
    ns.append(H.box("BlisterCard", (0.04, 0.09, 0.016), (0.074, 0.048, 0.0025), "inox_brushed", bevel=0.001, rot=(0, 0, -0.22)))
    for bk in range(6):
        bx = 0.04 + ((bk % 3) - 1.0) * 0.019
        by = 0.09 + ((bk // 3) - 0.5) * 0.018
        ns.append(H.sphere(f"PillDom_{bk}", (bx, by, 0.018), (0.0065, 0.0045, 0.0045), "enamel_red" if bk % 2 == 0 else "plastic_ivory", seg=12, rings=6))
    def _bedside_cloth(u, v):
        return (-0.11 + (u - 0.5) * 0.145, -0.09 + (v - 0.5) * 0.105,
                0.014 + 0.006 * math.sin(u * math.pi) * math.sin(v * math.pi) + 0.0025 * math.cos(14 * u + 7 * v))
    ns.append(H.sculpted_grid("BedsideCloth", 12, 10, _bedside_cloth, "linen_hospital", thickness=0.004))
    ns.append(H.box("FoldedPaper", (-0.11, -0.09, 0.006), (0.14, 0.10, 0.010), "paper", bevel=0.002, rot=(0, 0, 0.30)))

    # 2. Vietnamese Patient-Family Floor Care Cluster (Plastic Tote Basket + Washbasin + Rolled Mat + Slippers!)
    fam = []
    # Woven plastic hospital carry basket (giỏ nhựa đi viện)
    fam.append(H.box("ToteBot", (-.16,0,.018), (.31,.21,.036), "plastic_blue", bevel=.008))
    fam.append(H.box("ToteLining", (-.16,0,.15), (.277,.18,.258), "cloth_olive", bevel=.015))
    for side in (-1,1):
        for i in range(13):
            x=-.31+.025*i
            fam.append(H.box("ToteStrand", (x,side*.103,.15),(.012,.006,.265),"plastic_blue",bevel=.001,seg=1))
        for i in range(8):
            y=-.091+.026*i
            fam.append(H.box("ToteEnd",(-.16+side*.15,y,.15),(.006,.013,.265),"plastic_blue",bevel=.001,seg=1))
        for j in range(10):
            z=.043+j*.026
            shade = "plastic_ivory" if j in (2,8) else "plastic_blue"
            fam.append(H.box("ToteBand",(-.16,side*.106,z),(.316,.008,.014),shade,bevel=.001,seg=1))
            fam.append(H.box("ToteEndBand",(-.16+side*.155,0,z),(.008,.213,.014),shade,bevel=.001,seg=1))
    def folded_towel(u,v):
        return (-.30+.28*u, -.092+.184*v,
                .271+.038*math.sin(math.pi*v)**.6+.011*math.cos(27*u+4*v)+.004*math.cos(48*u-5*v))
    fam.append(H.sculpted_grid("ToteCloth",26,12,folded_towel,"doctor_blouse",thickness=.012))
    for sy in (-0.10, 0.10):
        fam.append(H.pipe(f"ToteH_{sy:+.2f}", [(-0.24, sy, 0.27), (-0.22, sy, 0.39), (-0.10, sy, 0.39), (-0.08, sy, 0.27)], 0.008, "plastic_ivory", res=3))
    # Green plastic washbasin (thau nhựa) + rolled reed mat (chiếu cói) leaning beside it
    fam.append(H.lathe("WashBasin", ((0, 0), (0.14, 0), (0.19, 0.11), (0.20, 0.12), (0.18, 0.12), (0.13, 0.012), (0, 0.012)), (0.24, 0.04, 0.0), "bio_green", seg=22))
    fam.append(H.cyl("ReedMat", (0.12, -0.22, 0.065), (0.12, 0.42, 0.065), 0.064, "kraft", seg=16))
    for my in (-0.18, 0.38):
        fam.append(H.cyl(f"MatTrim_{my:+.2f}", (0.12, my, 0.065), (0.12, my + 0.025, 0.065), 0.066, "enamel_red", seg=16))
    # Pair of classic Vietnamese ivory honeycomb sandals (dép tổ ong)
    for sx, yaw in ((-0.08, 0.18), (0.04, -0.12)):
        fam.append(H.box(f"SlipSole_{sx:+.2f}", (sx, -0.26, 0.012), (0.095, 0.23, 0.018), "plastic_ivory", bevel=0.008, rot=(0, 0, yaw)))
        for j in range(3):
            def strap(u,v):
                x=.044*math.cos(math.pi*u)
                y=-.067+.030*j+.024*v
                return (sx+x*math.cos(yaw)-y*math.sin(yaw),-.26+x*math.sin(yaw)+y*math.cos(yaw),
                        .017+(.039+.006*j)*math.sin(math.pi*u))
            fam.append(H.sculpted_grid("SlipStrap",14,2,strap,"plastic_ivory",thickness=.003))

    # 3. Yellow Wet-Floor A-Frame Sign + Wheeled Janitor Mop Bucket + Cotton Mop
    mop = []
    # Yellow folding A-frame caution sign
    mop.append(H.box("WetSignF", (-0.28, -0.10, 0.30), (0.30, 0.018, 0.60), "yellow_hazard", bevel=0.004, rot=(-0.22, 0, 0)))
    mop.append(H.box("WetSignB", (-0.28, 0.10, 0.30), (0.30, 0.018, 0.60), "yellow_hazard", bevel=0.004, rot=(0.22, 0, 0)))
    mop.append(H.print_quad("WetSignPrint", (-0.28, -0.114, 0.31), (0.26, 0.34), "Y", "print:labels_medical_atlas", uv_rect=UV_WETFLOOR, facing=-1, rot=(-0.22, 0, 0)))
    # Yellow/blue wheeled janitor mop bucket + wringer press + leaning wooden cotton mop!
    mop.append(H.box("MopBucket", (.24,.02,.066), (.38,.44,.032), "yellow_hazard", bevel=.009))
    for s in (-1,1):
        mop.append(H.box("BucketSide",(.24+.179*s,.02,.23),(.02,.44,.32),"yellow_hazard",bevel=.006))
        mop.append(H.box("BucketEnd",(.24,.02+.209*s,.23),(.35,.02,.32),"yellow_hazard",bevel=.006))
        mop.append(H.box("LipSide",(.24+.178*s,.02,.388),(.026,.44,.02),"yellow_hazard",bevel=.005))
        mop.append(H.box("LipEnd",(.24,.02+.208*s,.388),(.34,.027,.02),"yellow_hazard",bevel=.005))
    for k in range(12):
        t=k*math.tau/12
        mop.append(H.pipe("Cotton",[(.22,.02,.2),(.22+.064*math.cos(t),.02+.064*math.sin(t),.15),
            (.22+.103*math.cos(t),.02+.103*math.sin(t),.089)],.009,"pipe_insul_canvas",res=2))
    for cx in (0.10, 0.38):
        for cy in (-0.15, 0.19):
            _caster(mop, cx, cy, 0.028)
    mop.append(H.box("MopWringer", (0.24, 0.16, 0.44), (0.24, 0.18, 0.22), "plastic_blue", bevel=0.010))
    mop.append(H.cyl("MopStick", (0.22, 0.02, 0.14), (0.42, -0.16, 1.38), 0.014, "wood_light", seg=10))
    mop.append(H.sphere("MopHead", (0.22, 0.02, 0.16), (0.18, 0.18, 0.14), "pipe_insul_canvas", seg=12, rings=8))

    # 4. Pair of Leaning Aluminum Crutches + Stack of 4 Vietnamese Plastic Hospital Stools
    crutch = []
    for idx, ox in enumerate((-0.26, -0.14)):
        tilt = 0.14 if idx == 0 else 0.11
        for side in (-0.06, 0.06):
            crutch.append(H.pipe("CrRod",[(ox,-.1,.33),(ox+side,-.083,.465),
                (ox+side*1.31,-.046,.72),(ox+side*1.4,.02,1.18)],.010,"inox_brushed",res=4))
        crutch.append(H.cyl("CrFoot", (ox,-.14,.021),(ox,-.099,.349),.012,"inox_brushed",seg=16))
        for z in (.09,.31,.345):
            y=-.14+(z-.021)*.125
            crutch.append(H.cyl("CrFerrule",(ox,y,z),(ox,y+.002,z+.016),.016,"rubber",seg=16))
        crutch.append(H.box(f"CrPad_{idx}", (ox, 0.02, 1.20), (0.20, 0.042, 0.042), "rubber", bevel=0.014, rot=(tilt, 0, 0)))
        crutch.append(H.cyl(f"CrGrip_{idx}", (ox-.079,-.046,.72),(ox+.079,-.046,.72),.016,"rubber",seg=20))
        crutch.append(H.cyl(f"CrTip_{idx}", (ox, -0.14, 0.0), (ox, -0.14, 0.045), 0.022, "rubber", seg=10))
    # Stack of 4 classic blue/green plastic Vietnamese hospital stools
    for k in range(4):
        sz = 0.44 + k * 0.062
        col = "plastic_blue" if k % 2 == 0 else "bio_green"
        crutch.append(H.box(f"PlStoolTop_{k}", (0.26, 0.0, sz), (0.28, 0.28, 0.026), col, bevel=0.010))
        for dx in (-1,1):
            for dy in (-1,1):
                bottom=(.26+dx*.139,dy*.139,sz-.44)
                top=(.26+dx*.105,dy*.105,sz-.008)
                crutch.append(H.cyl("StoolLeg",bottom,top,.014,col,seg=12,r2=.019))
                if not k:
                    crutch.append(H.cyl("StoolShoe",bottom,(bottom[0],bottom[1],.026),.016,"rubber",seg=14))
            crutch.append(H.box("StoolApron",(.26,.117*dx,sz-.024),(.241,.012,.04),col,bevel=.003))

    # 5. Wall Peg Rack with Hanging White Doctor's Lab Coat (áo blouse trắng) & Stethoscope
    coat = []
    coat.append(H.box("CoatRail", (0.0, 0.018, 1.62), (0.64, 0.032, 0.085), "ext_ironwood_wet", bevel=0.005))
    for px in (-0.22, 0.0, 0.22):
        coat.append(H.cyl(f"CoatPeg_{px:+.2f}", (px, 0.005, 1.62), (px, -0.055, 1.64), 0.009, "brass", seg=8))
    # Sculpted hanging white doctor's lab coat on left peg
    def coat_fn(u, v):
        x = -0.22 + (u - 0.5) * (0.24 + (1.0 - v) * 0.16)
        fold = 0.022 * math.sin(u * math.tau * 2.5) * (1.0 - v * 0.5)
        y = -0.075 - fold - 0.035 * math.sin(v * math.pi)
        z = 0.68 + v * 0.94
        return (x, y, z)
    coat.append(H.sculpted_grid("DoctorBlouse", 32, 26, coat_fn, "doctor_blouse", thickness=0.014))
    for v in (.21,.34,.47,.60,.73):
        x,y,z = coat_fn(.5,v)
        coat.append(H.cyl("HornButton",(x,y,z),(x,y-.013,z),.008,"plastic_ivory",seg=14))
    # Hanging stethoscope loop on right peg
    coat.append(H.pipe("WallSteth", [
        (0.22, -0.048, 1.63), (0.16, -0.056, 1.38), (0.20, -0.062, 1.18), (0.26, -0.056, 1.38), (0.22, -0.048, 1.63)
    ], 0.006, "rubber", res=4))
    coat.append(H.cyl("WallStethHead", (0.20, -0.062, 1.15), (0.20, -0.062, 1.19), 0.024, "ext_moto_chrome", seg=12))

    # 6. Aluminum-Framed Vietnamese Hospital Cork Noticeboard (BẢNG THÔNG BÁO) — AAA pushpins, curled pinned slips & tray tools
    board = []
    board.append(H.box("CorkFrame", (0.0, 0.022, 0.0), (1.32, 0.040, 0.96), "inox_brushed", bevel=0.006))
    board.append(H.box("CorkTray", (0.0, -0.028, -0.48), (1.32, 0.065, 0.022), "inox_brushed", bevel=0.003))
    # Aluminum tray lip, chalk sticks, felt eraser & marker resting on ledge
    board.append(H.box("CorkTrayLip", (0.0, -0.058, -0.468), (1.32, 0.008, 0.018), "inox_brushed", bevel=0.002))
    board.append(H.box("BoardEraser", (-0.34, -0.030, -0.452), (0.125, 0.036, 0.030), "ext_ironwood_wet", bevel=0.004))
    board.append(H.cyl("BoardMarker", (0.18, -0.034, -0.460), (0.31, -0.030, -0.460), 0.008, "enamel_blue", seg=16))
    board.append(H.cyl("BoardMarkerCap", (0.31, -0.030, -0.460), (0.345, -0.029, -0.460), 0.009, "rubber", seg=16))
    for s in (-1, 1):
        board.append(H.box("PinRail", (.632 * s, -.001, 0), (.032, .015, .94), "ext_ironwood_wet", bevel=.003))
        board.append(H.box("PinTrim", (0, -.001, .45 * s), (1.23, .015, .026), "ext_ironwood_wet", bevel=.003))
        for t in (-1, 1):
            board.append(H.box(f"CornerCap_{s}_{t}", (.642 * s, .004, .462 * t), (.044, .048, .044), "rubber", bevel=.005))
            board.append(H.cyl("BoardStud", (.632 * s, -.009, t * .45), (.632 * s, -.016, t * .45), .008, "brass", seg=18))
            board.append(H.cyl("BoardPin", (.596 * s, -.001, t * .417), (.596 * s, -.012, t * .417), .006, "enamel_red", seg=18))
    # 10 lathed 3D pushpins + 3 slightly curled pinned hospital memo slips along lower edge (keeps main printed board legible!)
    for idx, (px, pz, pcol) in enumerate([
        (-0.46, 0.34, "enamel_red"), (-0.12, 0.36, "enamel_blue"), (0.24, 0.35, "brass"), (0.48, 0.33, "enamel_red"),
        (-0.44, -0.04, "brass"), (0.04, -0.06, "enamel_red"), (0.46, -0.02, "enamel_blue"),
        (-0.38, -0.32, "enamel_red"), (0.02, -0.34, "brass"), (0.42, -0.31, "enamel_blue"),
    ]):
        board.append(H.lathe(f"PushPin_{idx}", ((0, 0), (0.0015, 0), (0.0015, 0.005), (0.0065, 0.006),
                                                (0.0050, 0.011), (0.0062, 0.016), (0, 0.017)),
                             (px, -0.002, pz), pcol, seg=14, rot=(math.radians(90), 0, 0)))
    for idx, (sx, sz, sw, sh, tilt) in enumerate([(-0.42, -0.28, 0.14, 0.19, 0.05), (0.38, -0.26, 0.15, 0.18, -0.06)]):
        def _slip(u, v, cx=sx, cz=sz, w=sw, h=sh, tl=tilt):
            lx = (u - 0.5) * w
            lz = (v - 0.5) * h
            curl = -0.016 * ((1.0 - v) ** 2.2) - 0.003 * math.sin(u * math.pi)
            return (cx + lx * math.cos(tl) - lz * math.sin(tl), -0.004 + curl, cz + lx * math.sin(tl) + lz * math.cos(tl))
        board.append(H.sculpted_grid(f"PinnedSlip_{idx}", 6, 8, _slip, "paper", thickness=0.0015))
    board.append(H.print_quad("CorkPrint", (0.0, -0.001, 0.0), (1.22, 0.86), "Y", "print:poster_noticeboard_sheet", facing=-1))

    # 7. Glazed Ceramic Hospital Potted Indoor Palm / Sansevieria with Saucer & Soil
    palm = []
    palm.append(H.lathe("PotSaucer", ((0, 0), (0.16, 0), (0.18, 0.028), (0.17, 0.032), (0, 0.012)), (0, 0, 0), "ceramic_pot", seg=20))
    palm.append(H.lathe("PotBody", ((0, 0.012), (0.135, 0.012), (0.185, 0.34), (0.198, 0.36), (0.175, 0.36), (0.16, 0.31), (0, 0.31)), (0, 0, 0), "ceramic_pot", seg=22))
    palm.append(H.cyl("PotSoil", (0, 0, 0.30), (0, 0, 0.33), 0.165, "soil", seg=18))
    # 12 gracefully curving sculpted broad tropical leaves fanning outward!
    for k in range(12):
        ang = k * (math.tau / 12.0) + (k % 3) * 0.18
        ca, sa = math.cos(ang), math.sin(ang)
        h_leaf = 0.56 + (k % 4) * 0.12
        reach = 0.16 + (k % 3) * 0.08
        def leaf_fn(u, v, c=ca, s=sa, hl=h_leaf, rc=reach):
            w = 0.042 * math.sin(v * math.pi) * (1.0 - 0.25 * v)
            r = 0.03 + v * rc + 0.06 * (v ** 2.2)
            z = 0.32 + v * hl - 0.10 * (v ** 3) + w*(abs(u-.5)*.58+.09*math.sin(v*20+u))
            lx = c * r - s * (u - 0.5) * w * 2.0
            ly = s * r + c * (u - 0.5) * w * 2.0
            return (lx, ly, z)
        palm.append(H.sculpted_grid(f"PalmLeaf_{k}", 6, 12, leaf_fn, "foliage_tropical", thickness=0.004))

    return {
        "PatientBedsideClutter": ns,
        "FamilyCareCluster":     fam,
        "WetFloorAndMopSet":     mop,
        "CrutchesAndStools":     crutch,
        "LabCoatRack":           coat,
        "CorkNoticeBoard":       board,
        "PottedIndoorPalm":      palm,
    }


# ======================================================================================
# KIT 4: CTCC_REAL_AdminArchive — Director Desk, Archive Boxes, Spilled Folders, Ladder, Conf Table, Fan
# ======================================================================================

def build_admin_archive_kit():
    # 1. Director Executive Desk Ensemble (Z=0 rests cleanly on desk surface!)
    dir_d = []
    dir_d.append(H.box("DirBlotter", (0.0, -0.04, 0.005), (0.64, 0.42, 0.010), "cloth_olive", bevel=0.003))
    # Brass-on-ironwood Director Nameplate ('GIÁM ĐỐC BỆNH VIỆN') facing visitor (-Y)
    dir_d.append(H.box("NamePlateBase", (0.0, 0.22, 0.042), (0.30, 0.075, 0.082), "ext_ironwood_wet", bevel=0.005, rot=(0.24, 0, 0)))
    dir_d.append(H.print_quad("NamePlatePrint", (0.0, 0.180, 0.046), (0.27, 0.068), "Y", "print:labels_medical_atlas", uv_rect=UV_DIRECTOR, facing=-1, rot=(0.24, 0, 0)))
    # Green-glass shaded brass banker's desk lamp
    dir_d.append(H.box("BankLampBase", (-0.48, 0.14, 0.018), (0.14, 0.12, 0.036), "brass", bevel=0.006))
    dir_d.append(H.cyl("BankLampStem", (-0.48, 0.14, 0.036), (-0.48, 0.14, 0.34), 0.012, "brass", seg=10))
    dir_d.append(H.box("BankLampShade", (-0.48, 0.10, 0.34), (0.24, 0.14, 0.088), "enamel_lamp", bevel=0.018, rot=(0.25, 0, 0)))
    # Classic hospital landline telephone w/ handset & coiled cord
    dir_d.append(H.box("PhoneBody", (0.44, 0.08, 0.045), (0.18, 0.20, 0.088), "plastic_ivory", bevel=0.010, rot=(0.14, 0, -0.25)))
    dir_d.append(H.box("PhoneHandset", (0.44, 0.06, 0.105), (0.22, 0.055, 0.045), "plastic_ivory", bevel=0.012, rot=(0, 0, -0.25)))
    # Stacked red-ribbon confidential folders + brass pen holder + ceramic tea mug
    for k in range(4):
        dir_d.append(H.box(f"Dossier_{k}", (-0.44, -0.10, 0.014 + k * 0.026), (0.24, 0.32, 0.022),
                           ("cloth_maroon", "kraft", "cloth_navy", "kraft")[k], bevel=0.003, rot=(0, 0, 0.06 * (k - 1))))
    dir_d.append(H.cyl("DirMug", (0.34, -0.14, 0.0), (0.34, -0.14, 0.092), 0.038, "ceramic", seg=16))

    # 2. Stacked Dusty Corrugated Archive Banker Boxes (1998-2005) & Twine-Tied Ledger Bundles
    boxes = []
    specs = (
        (-0.24, 0.02, 0.0, 0.42, 0.32, 0.28, 0.04),
        (0.24, -0.02, 0.0, 0.42, 0.32, 0.28, -0.05),
        (-0.22, 0.01, 0.28, 0.42, 0.32, 0.28, -0.03),
        (0.22, 0.03, 0.28, 0.40, 0.30, 0.26, 0.08),
        (-0.20, 0.0, 0.56, 0.40, 0.30, 0.26, 0.05),
    )
    for idx, (bx, by, bz, w, d, h, yaw) in enumerate(specs):
        boxes.append(H.box(f"ArchBox_{idx}", (bx, by, bz + h * 0.5), (w, d, h), "kraft", bevel=0.006, rot=(0, 0, yaw)))
        boxes.append(H.box(f"ArchLid_{idx}", (bx, by, bz + h - 0.01), (w + 0.018, d + 0.018, 0.055), "kraft", bevel=0.005, rot=(0, 0, yaw)))
        if abs(yaw) < 0.06:
            boxes.append(H.print_quad(f"ArchLbl_{idx}", (bx, by - d * 0.5 - 0.002, bz + h * 0.48), (0.28, 0.16), "Y",
                                      "print:labels_medical_atlas", uv_rect=UV_ARCHIVE, facing=-1))
    # Tied stack of yellowing ledger books on top-right box
    for k in range(3):
        boxes.append(H.box(f"LedgerTie_{k}", (0.22, 0.03, 0.558 + k * 0.038), (0.26, 0.34, 0.032),
                           ("cloth_navy", "cloth_maroon", "cloth_olive")[k], bevel=0.003, rot=(0, 0, 0.12)))

    # 3. Spilled Abandoned Folders & Scattered Papers (AAA open-flap tipped banker box + curled paper sheets!)
    k_ad = AD.Kit("hero")
    spill = []
    # Open-top tipped archive banker box (4 side walls + 4 splayed open lid flaps + inner folder stack!)
    spill.append(H.box("TippedBoxBody", (-0.28, 0.12, 0.15), (0.38, 0.28, 0.24), "kraft", bevel=0.008, seg=2, rot=(0.45, 0.20, 0.52)))
    spill.append(H.box("TippedBoxRim", (-0.20, 0.02, 0.21), (0.40, 0.30, 0.036), "kraft", bevel=0.005, seg=2, rot=(0.45, 0.20, 0.52)))
    for fi, (ox, oy, oz, rot_f) in enumerate((
        (-0.08, -0.06, 0.23, (0.95, 0.22, 0.52)),
        (-0.34, 0.22, 0.26, (-0.25, 0.15, 0.52)),
        (-0.18, 0.16, 0.28, (0.45, 0.85, 0.52)),
    )):
        spill.append(H.box(f"TippedFlap_{fi}", (ox, oy, oz), (0.32, 0.14, 0.008), "kraft", bevel=0.002, rot=rot_f))
    for k in range(10):
        ang = k * 0.64
        px = 0.06 + math.cos(ang) * (0.12 + (k % 3) * 0.14)
        py = -0.06 + math.sin(ang) * (0.10 + (k % 2) * 0.15)
        spill.append(H.box(f"LooseFolder_{k}", (px, py, 0.007 + (k % 3) * 0.004), (0.24, 0.31, 0.008),
                           "paper" if k % 2 == 0 else "kraft", bevel=0.002, rot=(0, 0, ang * 1.3)))
        if k % 2 == 0:
            # Sculpted curled paper sheet fanning out of each open folder!
            def curled_page(u, v, _px=px, _py=py, _ang=ang, _k=k):
                lx, ly = (u - 0.5) * 0.21, (v - 0.5) * 0.29
                ca, sa = math.cos(_ang * 1.3), math.sin(_ang * 1.3)
                curl = 0.018 * ((u ** 2.2) + 0.5 * (v ** 2.0)) * (1.0 if _k % 4 == 0 else 0.6)
                return (_px + lx * ca - ly * sa, _py + lx * sa + ly * ca, 0.015 + (_k % 3) * 0.004 + curl)
            spill.append(H.sculpted_grid(f"CurledSheet_{k}", 8, 10, curled_page, "paper", thickness=0.002))
    spill.append(H.cyl("SpillRollPlan", (0.26, 0.14, 0.026), (-0.02, 0.28, 0.026), 0.024, "paper", seg=18))

    # 4. Vintage Wooden 4-Step Archive Library Step-Ladder (AAA hinges, grooved treads, bolts & rubber shoes!)
    lad = []
    for sx in (-0.22, 0.22):
        lad.append(H.box(f"LadF_{sx:+.2f}", (sx, -0.18, 0.56), (0.036, 0.068, 1.18), "wood", bevel=0.005, seg=2, rot=(0.24, 0, 0)))
        lad.append(H.box(f"LadB_{sx:+.2f}", (sx, 0.20, 0.55), (0.032, 0.052, 1.16), "wood", bevel=0.005, seg=2, rot=(-0.22, 0, 0)))
        lad.append(H.box(f"LadShoeF_{sx:+.2f}", (sx, -0.32, 0.018), (0.044, 0.076, 0.036), "rubber", bevel=0.005, seg=2))
        lad.append(H.box(f"LadShoeB_{sx:+.2f}", (sx, 0.32, 0.018), (0.040, 0.062, 0.036), "rubber", bevel=0.005, seg=2))
        # Folding galvanized steel spreader lock arm & top hinge bracket!
        lad.append(H.box(f"LadSpreadA_{sx:+.2f}", (sx + (0.022 if sx > 0 else -0.022), -0.08, 0.62), (0.008, 0.24, 0.020), "inox_brushed", bevel=0.002, rot=(0.14, 0, 0)))
        lad.append(H.box(f"LadSpreadB_{sx:+.2f}", (sx + (0.022 if sx > 0 else -0.022), 0.08, 0.62), (0.008, 0.24, 0.020), "inox_brushed", bevel=0.002, rot=(-0.14, 0, 0)))
        lad.append(H.cyl(f"LadSpreadPin_{sx:+.2f}", (sx - 0.026, 0.0, 0.605), (sx + 0.026, 0.0, 0.605), 0.006, "brass", seg=10))
        AD.hinge(k_ad, lad, f"LadTopHinge_{sx:+.2f}", (sx, 0.02, 1.09), axis="X", length=0.048,
                 leaf_dir=(0, 1, 0), knuckle_r=0.008, leaf_w=0.032, leaf_t=0.004, mat="inox_brushed",
                 pin_mat="steel_dark", knuckles=3, face_dir=(0, 0, 1))
    for step in range(4):
        sz = 0.25 + step * 0.24
        sy = -0.25 + step * 0.068
        lad.append(H.box(f"LadStep_{step}", (0.0, sy, sz), (0.44, 0.14, 0.026), "wood_light", bevel=0.005, seg=2))
        for ri in (-0.038, 0.0, 0.038):
            lad.append(H.box(f"LadTreadRib_{step}_{ri:+.3f}", (0.0, sy + ri, sz + 0.0145), (0.40, 0.010, 0.004), "rubber", bevel=0.001))
        lad.append(H.cyl(f"LadTieRod_{step}", (-0.238, sy, sz - 0.022), (0.238, sy, sz - 0.022), 0.006, "b1_corroded_steel", seg=10))
    for bz in (0.36, 0.78):
        lad.append(H.box(f"LadBackBrace_{bz:.2f}", (0.0, 0.24 - bz * 0.18, bz), (0.42, 0.022, 0.038), "wood", bevel=0.003))
    lad.append(H.box("LadTop", (0.0, 0.02, 1.12), (0.46, 0.24, 0.034), "wood", bevel=0.006, seg=2))

    # 5. Institutional Conference Table Draped in Dark-Green Baize Cloth w/ Carafe, Glasses & Mics
    conf = []
    conf.append(H.box("ConfCloth", (0.0, 0.0, 0.42), (2.40, 0.88, 0.72), "cloth_olive", bevel=0.016))
    conf.append(H.box("ConfTop", (0.0, 0.0, 0.78), (2.44, 0.92, 0.032), "cloth_olive", bevel=0.010))
    # Stainless water tray + glass pitcher + 4 inverted tumblers + 2 tabletop conference mics + notebooks
    conf.append(H.box("ConfTray", (0.0, 0.0, 0.802), (0.46, 0.28, 0.014), "inox_brushed", bevel=0.004))
    conf.append(H.lathe("ConfCarafe", ((0, 0), (0.048, 0), (0.058, 0.12), (0.034, 0.20), (0.042, 0.23), (0, 0.23)), (-0.10, 0.0, 0.81), "saline_glass", seg=16))
    for k in range(4):
        gx = 0.04 + (k % 2) * 0.09
        gy = -0.05 + (k // 2) * 0.10
        conf.append(H.cyl(f"ConfGlass_{k}", (gx, gy, 0.81), (gx, gy, 0.895), 0.028, "saline_glass", seg=12))
    for mx in (-0.78, 0.78):
        conf.append(H.box(f"MicBase_{mx:+.2f}", (mx, -0.22, 0.81), (0.11, 0.14, 0.032), "plastic_black", bevel=0.004))
        conf.append(H.pipe(f"MicNeck_{mx:+.2f}", [(mx, -0.22, 0.825), (mx, -0.18, 0.98), (mx, -0.10, 1.06)], 0.006, "plastic_black", res=4))
        conf.append(H.box(f"ConfNote_{mx:+.2f}", (mx + 0.24, -0.22, 0.805), (0.20, 0.26, 0.014), "paper", bevel=0.002))

    # 6. Classic Vietnamese Oscillating Iron-Blade Pedestal Floor Fan (Quạt cây Điện Cơ — AAA concentric wire guard!)
    fan = []
    fan.append(H.lathe("FanBase", [
        (0.0, 0.0), (0.225, 0.0), (0.228, 0.016), (0.210, 0.046), (0.125, 0.068), (0.052, 0.075), (0.0, 0.075)
    ], (0.0, 0.0, 0.0), "hospital_enamel_mint", seg=32))
    # Piano-key 4-speed switch panel on front of base!
    fan.append(H.box("FanSwitchBox", (0.0, -0.145, 0.056), (0.11, 0.055, 0.028), "plastic_ivory", bevel=0.005, seg=2, rot=(0.24, 0, 0)))
    for ki in range(4):
        kx = -0.036 + ki * 0.024
        fan.append(H.box(f"FanKey_{ki}", (kx, -0.148, 0.072), (0.016, 0.028, 0.012), "enamel_red" if ki == 0 else "enamel_white_clinic", bevel=0.002))
    fan.append(H.cyl("FanPoleLow", (0.0, 0.0, 0.065), (0.0, 0.0, 0.78), 0.024, "hospital_enamel_mint", seg=20))
    AD.knurled_collar(k_ad, fan, "FanHeightCollar", (0.0, 0.0, 0.76), (0.0, 0.0, 0.81), 0.032, "plastic_black", seg=18, ribs=12)
    fan.append(H.cyl("FanPoleHi", (0.0, 0.0, 0.80), (0.0, 0.0, 1.23), 0.015, "ext_moto_chrome", seg=18))
    fan.append(H.box("FanNeckPivot", (0.0, 0.0, 1.24), (0.048, 0.062, 0.058), "hospital_enamel_mint", bevel=0.006, seg=2))
    fan.append(H.lathe("FanMotor", [
        (0.0, -0.08), (0.056, -0.08), (0.072, -0.04), (0.074, 0.06), (0.058, 0.11), (0.024, 0.13), (0.0, 0.13)
    ], (0.0, 0.0, 1.28), "hospital_enamel_mint", seg=26, rot=(math.radians(90), 0, 0)))
    fan.append(H.cyl("FanOscPin", (0.0, 0.06, 1.345), (0.0, 0.06, 1.385), 0.010, "plastic_black", seg=12))
    # Concentric 5-ring wire cage guard + 16 radial spokes + curved blades + hub badge!
    for ring_r, ring_y in ((0.242, -0.080), (0.215, -0.116), (0.165, -0.124), (0.112, -0.128), (0.215, -0.044)):
        pts = [(math.cos(s * math.tau / 28) * ring_r, ring_y, 1.28 + math.sin(s * math.tau / 28) * ring_r) for s in range(28)]
        fan.append(H.pipe(f"FanRing_{ring_r:.3f}_{ring_y:+.3f}", pts, 0.0042, "ext_moto_chrome", res=3, cyclic=True))
    for r in range(16):
        ang = r * (math.tau / 16.0)
        ca, sa = math.cos(ang), math.sin(ang)
        fan.append(H.cyl(f"CageSpokeF_{r}", (ca * 0.048, -0.128, 1.28 + sa * 0.048),
                         (ca * 0.240, -0.080, 1.28 + sa * 0.240), 0.0028, "ext_moto_chrome", seg=6))
        if r % 2 == 0:
            fan.append(H.cyl(f"CageSpokeB_{r}", (ca * 0.068, -0.036, 1.28 + sa * 0.068),
                             (ca * 0.240, -0.080, 1.28 + sa * 0.240), 0.0028, "ext_moto_chrome", seg=6))
    fan.append(H.cyl("FanHubBadge", (0.0, -0.118, 1.28), (0.0, -0.136, 1.28), 0.046, "hospital_enamel_mint", seg=22, bevel=0.003))
    fan.append(H.cyl("FanBladeHub", (0.0, -0.065, 1.28), (0.0, -0.105, 1.28), 0.036, "plastic_blue", seg=18))
    for b in range(3):
        ang = b * (math.tau / 3.0)
        bx = math.cos(ang) * 0.115
        bz = 1.28 + math.sin(ang) * 0.115
        fan.append(H.box(f"FanBlade_{b}", (bx, -0.084, bz), (0.185, 0.010, 0.098), "plastic_blue", bevel=0.005, seg=2, rot=(0.28, ang, 0)))

    return {
        "DirectorDeskDressing": dir_d,
        "ArchiveBoxStack":      boxes,
        "SpilledFoldersFloor":  spill,
        "ArchiveStepLadder":    lad,
        "ConferenceTableSet":   conf,
        "PedestalStandFan":     fan,
    }


# ======================================================================================
# KIT 5: CTCC_REAL_BasementService — Morgue Prep, Gurney, Workshop, Drums, Kitchen, Laundry, Lush Planter
# ======================================================================================

def build_basement_service_kit():
    # 1. Morgue Clinical Prep Rack (Formalin 10% Jerrycans + Specimen Jars + Rubber Autopsy Apron & Boots)
    morg = []
    for sx in (-0.48, 0.48):
        for sy in (-0.20, 0.20):
            morg.append(H.cyl(f"MPole_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.0), (sx, sy, 1.62), 0.014, "inox_brushed", seg=8))
    for sz in (0.16, 0.62, 1.08, 1.54):
        morg.append(H.box(f"MShelf_{sz:.2f}", (0.0, 0.0, sz), (0.98, 0.42, 0.028), "inox_brushed", bevel=0.004))
    # 2 labeled white 5L FORMALIN 10% jerrycans on lower shelf
    for jx in (-0.26, 0.02):
        morg.append(H.box(f"FormalinCan_{jx:+.2f}", (jx, 0.0, 0.34), (0.20, 0.16, 0.32), "enamel_white_clinic", bevel=0.016))
        morg.append(H.cyl(f"FormalinCap_{jx:+.2f}", (jx + 0.05, 0.0, 0.50), (jx + 0.05, 0.0, 0.54), 0.022, "enamel_red", seg=10))
        morg.append(H.print_quad(f"FormalinLbl_{jx:+.2f}", (jx, -0.083, 0.34), (0.15, 0.18), "Y", "print:labels_medical_atlas", uv_rect=UV_FORMALIN, facing=-1))
    # Tall black rubber autopsy boots standing on bottom right
    for bx in (0.26, 0.38):
        morg.append(H.cyl(f"BootLeg_{bx:.2f}", (bx, 0.02, 0.18), (bx, 0.02, 0.54), 0.050, "rubber", seg=12))
        morg.append(H.box(f"BootFoot_{bx:.2f}", (bx, -0.05, 0.21), (0.10, 0.22, 0.075), "rubber", bevel=0.018))
    # Row of glass specimen jars with amber fluid & black bakelite lids on middle shelves
    for sz in (0.635, 1.095):
        for k in range(5):
            jx = -0.36 + k * 0.18
            morg.append(H.cyl(f"SpecJar_{sz:.2f}_{k}", (jx, -0.02, sz), (jx, -0.02, sz + 0.18), 0.044, "amber_bottle" if k % 2 == 0 else "saline_glass", seg=14))
            morg.append(H.cyl(f"SpecLid_{sz:.2f}_{k}", (jx, -0.02, sz + 0.18), (jx, -0.02, sz + 0.205), 0.046, "plastic_black", seg=12))

    # 2. Stainless Mortuary Body Gurney with Draped White Sheet & Restraint Straps
    gurn = []
    for sx in (-0.34, 0.34):
        for sy in (-0.84, 0.84):
            _caster(gurn, sx, sy, 0.048)
            gurn.append(H.cyl(f"GLeg_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.08), (sx, sy, 0.78), 0.018, "inox_brushed", seg=10))
    gurn.append(H.box("GLowTray", (0.0, 0.0, 0.28), (0.68, 1.66, 0.032), "inox_brushed", bevel=0.006))
    gurn.append(H.box("GTopPan", (0.0, 0.0, 0.80), (0.76, 1.98, 0.065), "inox_brushed", bevel=0.010))
    # Draped sculpted white cotton mortuary sheet covering gurney surface
    def sheet_fn(u, v):
        x = (u - 0.5) * 0.80
        y = (v - 0.5) * 1.94
        edge_drop = -0.08 * (max(0.0, abs(u - 0.5) - 0.42) / 0.08) ** 1.4
        wrinkle = 0.018 * math.sin(v * math.tau * 3.0 + u * 2.0) + 0.012 * math.cos(u * math.tau * 2.0)
        return (x, y, 0.86 + edge_drop + wrinkle)
    gurn.append(H.sculpted_grid("GurneySheet", 12, 16, sheet_fn, "doctor_blouse", thickness=0.012))
    for sy in (-0.45, 0.42):
        gurn.append(H.box(f"GStrap_{sy:+.2f}", (0.0, sy, 0.865), (0.78, 0.048, 0.014), "rubber", bevel=0.003))

    # 3. Basement B1 Maintenance Workbench (Vise + Tool Pegboard + Wrenches + Oil Can + Blueprint Roll)
    wb = []
    wb.append(H.box("WBTop", (0.0, 0.0, 0.86), (1.64, 0.76, 0.065), "wood", bevel=0.008))
    wb.append(H.box("WBShelf", (0.0, 0.0, 0.24), (1.52, 0.64, 0.038), "wood", bevel=0.004))
    for lx in (-0.74, 0.74):
        for ly in (-0.32, 0.32):
            wb.append(H.box(f"WBLeg_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.42), (0.065, 0.065, 0.84), "b1_corroded_steel", bevel=0.004))
    # Heavy cast-iron bench vise on left front corner + red oiler can + wrenches + pegboard
    wb.append(H.box("ViseBody", (-0.62, -0.30, 0.96), (0.16, 0.24, 0.14), "ind_pump_blue", bevel=0.008))
    wb.append(H.cyl("ViseHandle", (-0.72, -0.44, 0.96), (-0.52, -0.44, 0.96), 0.009, "ext_moto_chrome", seg=8))
    wb.append(H.cyl("OilCan", (0.48, -0.14, 0.89), (0.48, -0.14, 1.02), 0.048, "enamel_red", seg=14, r2=0.020))
    wb.append(H.box("ToolBox", (0.18, 0.10, 0.99), (0.44, 0.22, 0.20), "enamel_red", bevel=0.008))
    wb.append(H.box("PegBoard", (0.0, 0.36, 1.38), (1.56, 0.032, 0.84), "ind_olive_machinery", bevel=0.004))
    for k in range(6):
        tx = -0.52 + k * 0.20
        wb.append(H.box(f"Wrench_{k}", (tx, 0.335, 1.40 - (k % 2) * 0.06), (0.028, 0.012, 0.26 + (k % 3) * 0.05), "b1_corroded_steel", bevel=0.002))

    # 4. Industrial Steel Oil/Diesel Drums + Hand-Crank Rotary Siphon Pump + Strapped Galvanized Pipe Bundle
    drum = []
    for dx, dy, col in ((-0.36, 0.0, "ind_pump_blue"), (0.28, 0.14, "ind_olive_machinery")):
        drum.append(H.cyl(f"Drum_{dx:+.2f}", (dx, dy, 0.0), (dx, dy, 0.88), 0.285, col, seg=32))
        drum.append(H.cyl(f"DrumRecess_{dx:+.2f}", (dx, dy, 0.855), (dx, dy, 0.875), 0.268, col, seg=28))
        for rz in (0.015, 0.295, 0.575, 0.862):
            drum.append(H.cyl(f"DrumRib_{dx:+.2f}_{rz:.3f}", (dx, dy, rz), (dx, dy, rz + 0.024), 0.298, col, seg=32, bevel=0.003))
        # 2" & 3/4" threaded steel bung plugs on drum head
        drum.append(H.cyl(f"BungBig_{dx:+.2f}", (dx - 0.13, dy - 0.06, 0.872), (dx - 0.13, dy - 0.06, 0.896), 0.028, "brass", seg=14))
        drum.append(H.cyl(f"BungSml_{dx:+.2f}", (dx + 0.14, dy + 0.08, 0.872), (dx + 0.14, dy + 0.08, 0.892), 0.015, "ext_moto_chrome", seg=12))
    # Rotary hand-crank diesel barrel pump mounted on left blue drum + curved spout + drip bucket!
    px_d, py_d = -0.36 - 0.13, -0.06
    drum.append(H.cyl("PumpRiser", (px_d, py_d, 0.88), (px_d, py_d, 1.18), 0.018, "b1_corroded_steel", seg=16))
    drum.append(H.cyl("PumpBody", (px_d, py_d - 0.036, 1.24), (px_d, py_d + 0.036, 1.24), 0.072, "enamel_red", seg=22, bevel=0.005))
    drum.append(H.pipe("PumpSpout", [
        (px_d, py_d, 1.30), (px_d + 0.08, py_d - 0.05, 1.34), (px_d + 0.22, py_d - 0.14, 1.24), (px_d + 0.24, py_d - 0.16, 1.16)
    ], 0.014, "b1_corroded_steel", res=6))
    drum.append(H.cyl("PumpCrankShaft", (px_d, py_d - 0.036, 1.24), (px_d, py_d - 0.095, 1.24), 0.012, "ext_moto_chrome", seg=12))
    drum.append(H.box("PumpCrankArm", (px_d + 0.055, py_d - 0.098, 1.24), (0.12, 0.016, 0.024), "b1_corroded_steel", bevel=0.003))
    drum.append(H.cyl("PumpCrankGrip", (px_d + 0.11, py_d - 0.102, 1.24), (px_d + 0.11, py_d - 0.185, 1.24), 0.014, "wood", seg=14, bevel=0.003))
    # Strapped spare galvanized pipes with threaded end couplers resting on wooden chocks!
    for k in range(5):
        py_p = -0.44 - (k % 3) * 0.082
        pz_p = 0.048 if k < 3 else 0.112
        drum.append(H.cyl(f"SparePipe_{k}", (-0.56, py_p, pz_p), (0.76, py_p, pz_p), 0.033, "b1_corroded_steel", seg=16))
        for ex in (-0.55, 0.75):
            drum.append(H.cyl(f"PipeCoupler_{k}_{ex:+.2f}", (ex - 0.022, py_p, pz_p), (ex + 0.022, py_p, pz_p), 0.039, "brass", seg=16))
    for cx_b in (-0.28, 0.42):
        drum.append(H.box(f"PipeChock_{cx_b:+.2f}", (cx_b, -0.52, 0.016), (0.065, 0.28, 0.032), "wood", bevel=0.003))

    # 5. Hospital Kitchen Station (Overhead Exhaust Hood + Stacked Rice Sacks + Produce Crates + Meal Tray Shelf)
    kitch = []
    # Stainless overhead exhaust canopy hood (Z=2.15..2.75)
    kitch.append(H.box("HoodRim", (0.0, 0.0, 2.22), (1.92, 1.08, 0.24), "inox_brushed", bevel=0.010))
    kitch.append(H.box("HoodTap", (0.0, 0.0, 2.48), (1.36, 0.78, 0.30), "inox_brushed", bevel=0.012))
    kitch.append(H.cyl("HoodDuct", (0.0, 0.0, 2.62), (0.0, 0.0, 3.65), 0.24, "inox_brushed", seg=16))
    # Stacked woven hospital kitchen rice sacks + blue plastic produce crates on floor left!
    for k in range(3):
        kitch.append(H.sphere(f"RiceSack_{k}", (-0.72 + (k % 2) * 0.12, 0.08, 0.14 + k * 0.22), (0.58, 0.38, 0.22), "pipe_insul_canvas", seg=14, rings=8, rot=(0, 0, 0.15 * k)))
    for k in range(2):
        kitch.append(H.box(f"VegCrate_{k}", (0.66, 0.04, 0.15 + k * 0.30), (0.54, 0.38, 0.28), "plastic_blue" if k == 0 else "bio_green", bevel=0.010))
    # Stainless stacked patient meal trays & soup pot on top of crate
    for k in range(5):
        kitch.append(H.box(f"MealTray_{k}", (0.66, 0.04, 0.60 + k * 0.022), (0.36, 0.26, 0.018), "inox_brushed", bevel=0.004))

    # 6. Hospital Laundry Rolling Garment Rack (Hanging Ironed White Lab Coats & Green Scrubs) + Folding Table
    laun = []
    for sx in (-0.74, 0.74):
        for sy in (-0.24, 0.24):
            _caster(laun, sx, sy, 0.032)
        laun.append(H.box(f"RackFoot_{sx:+.2f}", (sx, 0.0, 0.07), (0.035, 0.52, 0.035), "ext_moto_chrome", bevel=0.003))
        laun.append(H.cyl(f"RackUp_{sx:+.2f}", (sx, 0.0, 0.08), (sx, 0.0, 1.66), 0.016, "ext_moto_chrome", seg=10))
    laun.append(H.cyl("RackBar", (-0.76, 0.0, 1.65), (0.76, 0.0, 1.65), 0.016, "ext_moto_chrome", seg=10))
    # 7 hanging ironed hospital coats & surgical gowns!
    for k in range(7):
        gx = -0.56 + k * 0.185
        kind = "doctor_blouse" if k % 3 != 1 else "curtain_mint"
        laun.append(H.box(f"Garment_{k}", (gx, 0.0, 1.12), (0.11, 0.44, 0.94), kind, bevel=0.024, rot=(0, 0.03 * (k % 2), 0.06 * ((k % 3) - 1))))

    # 7. Lush Multi-Layered Tropical Courtyard Planter Foliage Cluster (replaces 3 flat leaf triangles!)
    fol = []
    # Textured damp earth mound + mossy concrete garden stones
    fol.append(H.sphere("SoilMound", (0.0, 0.0, 0.04), (1.35, 1.35, 0.24), "soil", seg=18, rings=10))
    for rx, ry, rs in ((-0.42, -0.28, 0.18), (0.48, 0.22, 0.16), (0.14, -0.44, 0.14)):
        fol.append(H.sphere(f"MossStone_{rx:+.2f}", (rx, ry, 0.08), (rs * 1.4, rs, rs * 0.8), "ext_concrete_washed", seg=10, rings=6))
    # 18 arched multi-tier tropical fern & broad elephant-ear (alocasia/taro) fronds!
    for k in range(18):
        ang = k * (math.tau / 18.0) + (k % 3) * 0.22
        ca, sa = math.cos(ang), math.sin(ang)
        tier = k % 3
        h_f = 0.42 + tier * 0.24
        reach = 0.34 + tier * 0.18
        w_f = 0.095 if tier == 2 else 0.062
        def frond_fn(u, v, c=ca, s=sa, hf=h_f, rc=reach, wf=w_f):
            width = wf * math.sin(v * math.pi) * (1.2 - 0.35 * v)
            r = 0.06 + v * rc
            arch = math.sin(v * math.pi * 0.85) * hf - 0.12 * (v ** 2.4)
            fx = c * r - s * (u - 0.5) * width * 2.0
            fy = s * r + c * (u - 0.5) * width * 2.0
            return (fx, fy, 0.06 + arch)
        fol.append(H.sculpted_grid(f"TropFrond_{k}", 4, 7, frond_fn, "foliage_tropical", thickness=0.005))

    return {
        "MorguePrepRack":          morg,
        "MorgueGurney":            gurn,
        "BasementWorkbench":       wb,
        "IndustrialDrumsAndPipes": drum,
        "KitchenStationSet":       kitch,
        "LaundryRackSet":          laun,
        "LushCourtyardPlanter":    fol,
    }


def main():
    t0 = time.time()
    print("=== Building 5 AAA Hospital Realism & Lived-In Kits (31 Sub-Assets) ===", flush=True)

    V2.export_v2_asset("CTCC_REAL_ArchMEP", build_arch_mep_kit,
                       {"CAMPUS2_RealArchMEP": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
                       make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_REAL_ClinicalProps", build_clinical_props_kit,
                       {"CAMPUS2_RealClinical": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.2}},
                       make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_REAL_WardLife", build_ward_life_kit,
                       {"CAMPUS2_RealWardLife": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.2}},
                       make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_REAL_AdminArchive", build_admin_archive_kit,
                       {"CAMPUS2_RealAdmin": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.2}},
                       make_lods=False, separate_parts=True, ao_samples=8)
    V2.export_v2_asset("CTCC_REAL_BasementService", build_basement_service_kit,
                       {"CAMPUS2_RealService": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.0}},
                       make_lods=False, separate_parts=True, ao_samples=8)

    print(f"\n[5 AAA REALISM KITS COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
