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
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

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
    objs.append(H.cyl("CTire", (x - 0.012, y, z), (x + 0.012, y, z), 0.034, "rubber", seg=12))
    objs.append(H.box("CFork", (x, y, z + 0.025), (0.026, 0.032, 0.052), "inox_brushed", bevel=0.002))


# ======================================================================================
# KIT 1: CTCC_REAL_ArchMEP — Fire Cabinet, Bedhead Gas/Humidifier, AC Units, Switchgear, Posters
# ======================================================================================

def build_arch_mep_kit():
    # 1. Wall-mounted Vietnamese Red Steel Fire Hose Cabinet + Break-Glass Call Point
    fire = []
    fire.append(H.box("FireCabBody", (0.0, 0.11, 0.0), (0.58, 0.22, 0.78), "enamel_red", bevel=0.008))
    fire.append(H.box("FireCabRecess", (0.0, 0.04, 0.0), (0.50, 0.14, 0.68), "b1_corroded_steel", bevel=0.004))
    # Visible coiled canvas fire hose + brass nozzle + red valve inside recessed cabinet!
    hose_prof = [(0.115, -0.026), (0.178, -0.026), (0.178, 0.026), (0.115, 0.026), (0.115, -0.026)]
    fire.append(H.lathe("FireHoseCoil", hose_prof, (-0.04, 0.04, -0.06), "pipe_insul_canvas", seg=22, rot=(math.radians(90), 0, 0)))
    fire.append(H.cyl("FireNozzle", (0.14, 0.04, -0.24), (0.14, 0.04, 0.06), 0.024, "brass", seg=12, r2=0.014))
    fire.append(H.cyl("FireValve", (-0.15, 0.05, 0.22), (-0.15, 0.00, 0.22), 0.044, "enamel_red", seg=12))
    # Front steel door frame + red fire lettering panel
    for sx in (-0.265, 0.265):
        fire.append(H.box(f"FireStile_{sx:+.2f}", (sx, -0.005, 0.0), (0.055, 0.022, 0.78), "enamel_red", bevel=0.004))
    for sz in (-0.365, 0.365):
        fire.append(H.box(f"FireRail_{sz:+.2f}", (0.0, -0.005, sz), (0.58, 0.022, 0.055), "enamel_red", bevel=0.004))
    fire.append(H.box("FireLatch", (0.245, -0.022, 0.0), (0.024, 0.026, 0.085), "ext_moto_chrome", bevel=0.003))
    fire.append(H.print_quad("FireDoorPrint", (0.0, -0.018, 0.18), (0.44, 0.30), "Y", "print:labels_medical_atlas", uv_rect=UV_FIRE, facing=-1))
    # Manual fire-alarm break-glass call box mounted beside cabinet
    fire.append(H.box("AlarmBox", (0.40, 0.035, 0.14), (0.11, 0.07, 0.11), "enamel_red", bevel=0.005))
    fire.append(H.box("AlarmGlass", (0.40, -0.002, 0.14), (0.065, 0.008, 0.065), "paper", bevel=0.001))
    fire.append(H.cyl("AlarmBell", (0.40, 0.04, 0.32), (0.40, -0.02, 0.32), 0.072, "enamel_red", seg=18))

    # 2. Complete Hospital Bedhead Service Panel (O2 Flowmeter + Humidifier + Reading Lamp + Call Cord)
    head = []
    head.append(H.box("HeadRail", (0.0, 0.045, 0.0), (0.94, 0.09, 0.19), "enamel_white_clinic", bevel=0.008))
    head.append(H.box("HeadStripe", (0.0, -0.002, 0.0), (0.92, 0.006, 0.045), "hospital_enamel_mint", bevel=0.001))
    # Green O2 wall outlet + vertical flowmeter column + bubbling glass humidifier jar!
    head.append(H.box("O2Plate", (-0.28, -0.008, 0.0), (0.09, 0.018, 0.09), "oxygen_green", bevel=0.003))
    head.append(H.cyl("O2Stem", (-0.28, -0.015, 0.0), (-0.28, -0.075, 0.0), 0.016, "ext_moto_chrome", seg=10))
    head.append(H.cyl("FlowTube", (-0.28, -0.075, 0.0), (-0.28, -0.075, 0.145), 0.013, "saline_glass", seg=10))
    head.append(H.cyl("FlowKnob", (-0.24, -0.075, 0.025), (-0.21, -0.075, 0.025), 0.014, "oxygen_green", seg=10))
    head.append(H.cyl("HumidJar", (-0.28, -0.075, -0.155), (-0.28, -0.075, -0.025), 0.038, "saline_glass", seg=16))
    head.append(H.cyl("HumidCap", (-0.28, -0.075, -0.025), (-0.28, -0.075, -0.005), 0.041, "enamel_white_clinic", seg=16))
    # Blue Vacuum suction outlet + power socket + switch + hanging coiled nurse call cord
    head.append(H.box("VacPlate", (-0.10, -0.008, 0.0), (0.09, 0.018, 0.09), "plastic_blue", bevel=0.003))
    head.append(H.box("PowerSocket", (0.14, -0.006, 0.0), (0.12, 0.016, 0.078), "plastic_ivory", bevel=0.003))
    head.append(H.box("CallSocket", (0.32, -0.006, 0.0), (0.085, 0.016, 0.078), "plastic_ivory", bevel=0.003))
    head.append(H.pipe("NurseCallCord", [
        (0.32, -0.016, -0.01), (0.34, -0.045, -0.16), (0.31, -0.035, -0.34), (0.36, -0.025, -0.46)
    ], 0.0045, "plastic_ivory", res=3))
    head.append(H.cyl("CallButton", (0.36, -0.025, -0.46), (0.36, -0.025, -0.535), 0.014, "enamel_red", seg=10))
    # Top slim bedside fluorescent reading sconce housing
    head.append(H.box("BedSconce", (0.0, -0.035, 0.135), (0.64, 0.085, 0.055), "enamel_white_clinic", bevel=0.006))

    # 3. Split AC Indoor Unit (2002-2005 Yellowed ABS + Louver + Copper Line & Drain Pipe)
    ac_in = []
    ac_in.append(H.box("ACBody", (0.0, 0.10, 0.0), (0.86, 0.20, 0.28), "plastic_ivory", bevel=0.016))
    ac_in.append(H.box("ACIntake", (0.0, 0.002, 0.045), (0.78, 0.018, 0.14), "enamel_white_clinic", bevel=0.004))
    for i in range(5):
        ac_in.append(H.box(f"ACSlit_{i}", (0.0, -0.008, 0.005 + i * 0.022), (0.72, 0.006, 0.008), "plastic_black", bevel=0.001))
    ac_in.append(H.box("ACLouver", (0.0, -0.004, -0.092), (0.74, 0.028, 0.042), "plastic_ivory", bevel=0.004, rot=(0.35, 0, 0)))
    ac_in.append(H.box("ACLedBox", (0.31, -0.005, -0.04), (0.09, 0.006, 0.026), "plastic_black", bevel=0.001))
    # Insulated refrigerant trunking + wall hole cover
    ac_in.append(H.pipe("ACLineSet", [(0.42, 0.14, -0.07), (0.56, 0.14, -0.08), (0.58, 0.14, -0.28), (0.58, 0.22, -0.28)], 0.022, "pipe_insul_canvas", res=4))

    # 4. Exterior Weathered AC Outdoor Condenser Unit on Rusty Wall Brackets
    ac_out = []
    ac_out.append(H.box("CondCase", (0.0, 0.16, 0.0), (0.78, 0.30, 0.56), "enamel_white_clinic", bevel=0.010))
    ac_out.append(H.box("CondTop", (0.0, 0.16, 0.285), (0.80, 0.32, 0.024), "b1_corroded_steel", bevel=0.004))
    ac_out.append(H.cyl("FanCavity", (-0.12, 0.012, 0.0), (-0.12, -0.005, 0.0), 0.215, "plastic_black", seg=22))
    ac_out.append(H.cyl("FanRing", (-0.12, 0.002, 0.0), (-0.12, -0.012, 0.0), 0.225, "b1_corroded_steel", seg=22))
    for i in range(6):
        z_bar = -0.175 + i * 0.07
        ac_out.append(H.box(f"GrilleH_{i}", (-0.12, -0.014, z_bar), (0.40, 0.008, 0.008), "b1_corroded_steel", bevel=0.001))
    # Rusty steel L-wall mounting brackets + insulated pipe loop
    for sx in (-0.28, 0.28):
        ac_out.append(H.box(f"BrkH_{sx:+.2f}", (sx, 0.16, -0.30), (0.04, 0.38, 0.04), "b1_corroded_steel", bevel=0.003))
        ac_out.append(H.box(f"BrkV_{sx:+.2f}", (sx, 0.33, -0.44), (0.04, 0.04, 0.34), "b1_corroded_steel", bevel=0.003))
    ac_out.append(H.pipe("CondPipe", [(0.39, 0.18, -0.12), (0.48, 0.18, -0.14), (0.48, 0.28, 0.08), (0.48, 0.38, 0.08)], 0.018, "copper_pipe", res=4))

    # 5. Industrial Floor-Standing Electrical Switchgear Cabinet (B1 LOC09 & K-F)
    sw = []
    sw.append(H.box("SwPlinth", (0.0, 0.0, 0.06), (0.94, 0.56, 0.12), "b1_corroded_steel", bevel=0.006))
    sw.append(H.box("SwBody", (0.0, 0.0, 1.00), (0.90, 0.52, 1.76), "ind_olive_machinery", bevel=0.010))
    for sx in (-0.22, 0.22):
        sw.append(H.box(f"SwDoor_{sx:+.2f}", (sx, -0.268, 0.98), (0.42, 0.022, 1.66), "ind_olive_machinery", bevel=0.006))
    # 3 recessed analog voltmeter/ammeter dial faces + rotary main breaker switch + pilot lamps
    for idx, gx in enumerate((-0.28, 0.0, 0.28)):
        sw.append(H.box(f"MeterRim_{idx}", (gx, -0.282, 1.56), (0.14, 0.022, 0.14), "plastic_black", bevel=0.004))
        sw.append(H.print_quad(f"MeterFace_{idx}", (gx, -0.295, 1.56), (0.115, 0.115), "Y", "print:dials_instruments_atlas", uv_rect=UV_GAUGE, facing=-1))
    for lx, col in ((-0.20, "enamel_red"), (-0.08, "yellow_hazard"), (0.04, "bio_green")):
        sw.append(H.cyl(f"PilotLamp_{lx:.2f}", (lx, -0.28, 1.36), (lx, -0.30, 1.36), 0.016, col, seg=10))
    # Heavy rotary disconnect lever + yellow high-voltage lightning placard
    sw.append(H.box("DiscBase", (0.28, -0.284, 1.18), (0.11, 0.024, 0.14), "plastic_black", bevel=0.004))
    sw.append(H.box("DiscLever", (0.28, -0.314, 1.14), (0.028, 0.045, 0.13), "enamel_red", bevel=0.004))
    sw.append(H.print_quad("SwHVSign", (-0.18, -0.282, 0.92), (0.26, 0.26), "Y", "print:labels_medical_atlas", uv_rect=UV_HV, facing=-1))
    # Overhead steel conduit risers emerging from top of cabinet
    for cx in (-0.30, -0.14, 0.14, 0.30):
        sw.append(H.cyl(f"SwCond_{cx:+.2f}", (cx, 0.08, 1.88), (cx, 0.08, 2.38), 0.022, "b1_corroded_steel", seg=10))

    # 6. Framed Vietnamese Clinical Wall Posters (6 distinct authentic hospital posters!)
    def make_poster(tag, w, h, sheet, frame_kind="ext_ironwood_wet"):
        p = []
        p.append(H.box(f"{tag}_Back", (0.0, 0.014, 0.0), (w + 0.05, 0.024, h + 0.05), frame_kind, bevel=0.004))
        p.append(H.box(f"{tag}_Mat", (0.0, 0.003, 0.0), (w + 0.01, 0.006, h + 0.01), "paper", bevel=0.001))
        p.append(H.print_quad(f"{tag}_Print", (0.0, -0.002, 0.0), (w, h), "Y", f"print:{sheet}", facing=-1))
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

    # 2. Classic Vietnamese Standing Mechanical Hospital Weight & Height Scale
    scale = []
    scale.append(H.box("ScaleBase", (0.0, 0.0, 0.055), (0.36, 0.46, 0.11), "enamel_white_clinic", bevel=0.010))
    scale.append(H.box("ScaleMat", (0.0, -0.02, 0.114), (0.31, 0.38, 0.010), "rubber", bevel=0.003))
    scale.append(H.box("ScalePost", (0.0, 0.21, 0.72), (0.075, 0.065, 1.32), "enamel_white_clinic", bevel=0.006))
    scale.append(H.box("ScaleBeamBox", (0.0, 0.16, 1.36), (0.48, 0.10, 0.09), "inox_brushed", bevel=0.006))
    scale.append(H.box("ScaleSlider", (0.08, 0.11, 1.36), (0.05, 0.03, 0.055), "brass", bevel=0.003))
    # Telescoping chrome height rod + horizontal measuring bar
    scale.append(H.box("HeightRod", (0.0, 0.245, 1.32), (0.022, 0.016, 1.36), "ext_moto_chrome", bevel=0.002))
    scale.append(H.box("HeightArm", (0.0, 0.14, 1.94), (0.032, 0.22, 0.018), "enamel_red", bevel=0.003))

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

    # 7. Clinical Lab Biohazard Refrigerator + Swivel Lab Stool + Sharps Box
    lab = []
    lab.append(H.box("LabFridge", (0.0, 0.0, 0.78), (0.64, 0.64, 1.56), "enamel_white_clinic", bevel=0.014))
    lab.append(H.box("FridgeDoorTop", (0.0, -0.326, 1.32), (0.60, 0.030, 0.42), "enamel_white_clinic", bevel=0.008))
    lab.append(H.box("FridgeDoorBot", (0.0, -0.326, 0.56), (0.60, 0.030, 1.04), "enamel_white_clinic", bevel=0.008))
    lab.append(H.box("FridgeHandle", (0.24, -0.355, 0.88), (0.026, 0.036, 0.26), "ext_moto_chrome", bevel=0.004))
    lab.append(H.print_quad("FridgeBio", (0.0, -0.344, 1.32), (0.20, 0.20), "Y", "print:labels_medical_atlas", uv_rect=UV_BIOHAZARD, facing=-1))
    # Stainless lab swivel stool beside fridge
    sx, sy = 0.68, -0.12
    lab.append(H.cyl("StoolPost", (sx, sy, 0.12), (sx, sy, 0.52), 0.018, "ext_moto_chrome", seg=10))
    lab.append(H.cyl("StoolSeat", (sx, sy, 0.52), (sx, sy, 0.565), 0.165, "clinic_teal_vinyl", seg=20))
    for a in range(0, 360, 72):
        rad = math.radians(a)
        lab.append(H.cyl(f"StoolLeg_{a}", (sx, sy, 0.16), (sx + math.cos(rad) * 0.22, sy + math.sin(rad) * 0.22, 0.02), 0.012, "ext_moto_chrome", seg=8))

    # 8. Hanging IV Saline 500ml Bottle + Drip Chamber + Coiled Tubing (attaches to IVStand hook!)
    iv = []
    iv.append(H.pipe("IVHookLoop", [(0, 0, 0.0), (0, 0, -0.05), (-0.042, 0, -0.08), (-0.042, 0, -0.24)], 0.003, "plastic_ivory", res=3))
    iv.append(H.pipe("IVHookLoop2", [(0, 0, -0.05), (0.042, 0, -0.08), (0.042, 0, -0.24)], 0.003, "plastic_ivory", res=3))
    iv.append(H.lathe("IVBottle", ((0, 0), (0.036, 0), (0.039, 0.02), (0.039, 0.155), (0.020, 0.182), (0.018, 0.200), (0, 0.200)),
                      (0, 0, -0.25), "saline_glass", seg=18, rot=(math.radians(180), 0, 0)))
    iv.append(H.print_quad("IVLbl", (0.0, -0.041, -0.15), (0.058, 0.085), "Y", "print:labels_medical_atlas", uv_rect=UV_SALINE, facing=-1))
    iv.append(H.cyl("DripChamber", (0, 0, -0.25), (0, 0, -0.33), 0.011, "saline_glass", seg=10))
    iv.append(H.pipe("IVTubing", [
        (0, 0, -0.33), (0.018, -0.02, -0.52), (-0.024, -0.03, -0.76), (0.032, -0.02, -0.96), (0.0, 0.0, -1.08)
    ], 0.0038, "saline_glass", res=4))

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
    ns.append(H.lathe("Pitcher", ((0, 0), (0.054, 0), (0.062, 0.165), (0.058, 0.175), (0, 0.178)), (-0.09, 0.02, 0.0), "plastic_blue", seg=18))
    ns.append(H.pipe("PitcherH", [(-0.148, 0.02, 0.145), (-0.175, 0.02, 0.135), (-0.175, 0.02, 0.055), (-0.145, 0.02, 0.045)], 0.008, "plastic_blue", res=3))
    # Ceramic soup bowl + spoon + paper medicine packet + pill blister + folded newspaper
    ns.append(H.lathe("RiceBowl", ((0, 0), (0.036, 0), (0.064, 0.056), (0.060, 0.060), (0.034, 0.010), (0, 0.010)), (0.08, -0.03, 0.0), "ceramic", seg=18))
    ns.append(H.cyl("BowlSpoon", (0.04, -0.03, 0.016), (0.14, -0.01, 0.072), 0.005, "ext_moto_chrome", seg=6))
    ns.append(H.box("MedPacket", (0.06, 0.09, 0.008), (0.12, 0.08, 0.012), "paper", bevel=0.002, rot=(0, 0, -0.22)))
    ns.append(H.box("MedBottle", (-0.02, -0.10, 0.034), (0.036, 0.036, 0.068), "amber_bottle", bevel=0.008))
    ns.append(H.box("FoldedPaper", (-0.11, -0.09, 0.006), (0.14, 0.10, 0.010), "paper", bevel=0.002, rot=(0, 0, 0.30)))

    # 2. Vietnamese Patient-Family Floor Care Cluster (Plastic Tote Basket + Washbasin + Rolled Mat + Slippers!)
    fam = []
    # Woven plastic hospital carry basket (giỏ nhựa đi viện)
    fam.append(H.box("ToteBot", (-0.16, 0.0, 0.14), (0.32, 0.22, 0.28), "plastic_blue", bevel=0.018))
    fam.append(H.box("ToteCloth", (-0.16, 0.0, 0.29), (0.28, 0.18, 0.07), "doctor_blouse", bevel=0.016, rot=(0, 0, 0.12)))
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
        fam.append(H.box(f"SlipStrap_{sx:+.2f}", (sx, -0.28, 0.036), (0.090, 0.095, 0.036), "plastic_ivory", bevel=0.012, rot=(0, 0, yaw)))

    # 3. Yellow Wet-Floor A-Frame Sign + Wheeled Janitor Mop Bucket + Cotton Mop
    mop = []
    # Yellow folding A-frame caution sign
    mop.append(H.box("WetSignF", (-0.28, -0.10, 0.30), (0.30, 0.018, 0.60), "yellow_hazard", bevel=0.004, rot=(-0.22, 0, 0)))
    mop.append(H.box("WetSignB", (-0.28, 0.10, 0.30), (0.30, 0.018, 0.60), "yellow_hazard", bevel=0.004, rot=(0.22, 0, 0)))
    mop.append(H.print_quad("WetSignPrint", (-0.28, -0.114, 0.31), (0.26, 0.34), "Y", "print:labels_medical_atlas", uv_rect=UV_WETFLOOR, facing=-1, rot=(-0.22, 0, 0)))
    # Yellow/blue wheeled janitor mop bucket + wringer press + leaning wooden cotton mop!
    mop.append(H.box("MopBucket", (0.24, 0.02, 0.22), (0.38, 0.44, 0.34), "yellow_hazard", bevel=0.016))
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
            crutch.append(H.cyl(f"CrRod_{idx}_{side:+.2f}", (ox + side, -0.14, 0.03), (ox + side * 1.4, 0.02, 1.18), 0.010, "inox_brushed", seg=8))
        crutch.append(H.box(f"CrPad_{idx}", (ox, 0.02, 1.20), (0.20, 0.042, 0.042), "rubber", bevel=0.014, rot=(tilt, 0, 0)))
        crutch.append(H.cyl(f"CrGrip_{idx}", (ox - 0.06, -0.06, 0.72), (ox + 0.06, -0.06, 0.72), 0.014, "rubber", seg=8))
        crutch.append(H.cyl(f"CrTip_{idx}", (ox, -0.14, 0.0), (ox, -0.14, 0.045), 0.022, "rubber", seg=10))
    # Stack of 4 classic blue/green plastic Vietnamese hospital stools
    for k in range(4):
        sz = 0.44 + k * 0.062
        col = "plastic_blue" if k % 2 == 0 else "bio_green"
        crutch.append(H.box(f"PlStoolTop_{k}", (0.26, 0.0, sz), (0.28, 0.28, 0.026), col, bevel=0.010))
        if k == 0:
            for lx in (0.14, 0.38):
                for ly in (-0.12, 0.12):
                    crutch.append(H.cyl(f"PlStoolLeg_{lx:.2f}_{ly:+.2f}", (lx, ly, 0.0), (lx * 0.96 + 0.01, ly * 0.85, 0.43), 0.014, col, seg=8))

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
    coat.append(H.sculpted_grid("DoctorBlouse", 14, 12, coat_fn, "doctor_blouse", thickness=0.014))
    # Hanging stethoscope loop on right peg
    coat.append(H.pipe("WallSteth", [
        (0.22, -0.048, 1.63), (0.16, -0.056, 1.38), (0.20, -0.062, 1.18), (0.26, -0.056, 1.38), (0.22, -0.048, 1.63)
    ], 0.006, "rubber", res=4))
    coat.append(H.cyl("WallStethHead", (0.20, -0.062, 1.15), (0.20, -0.062, 1.19), 0.024, "ext_moto_chrome", seg=12))

    # 6. Aluminum-Framed Vietnamese Hospital Cork Noticeboard (BẢNG THÔNG BÁO)
    board = []
    board.append(H.box("CorkFrame", (0.0, 0.022, 0.0), (1.32, 0.040, 0.96), "inox_brushed", bevel=0.006))
    board.append(H.box("CorkTray", (0.0, -0.028, -0.48), (1.32, 0.065, 0.022), "inox_brushed", bevel=0.003))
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
            z = 0.32 + v * hl - 0.10 * (v ** 3)
            lx = c * r - s * (u - 0.5) * w * 2.0
            ly = s * r + c * (u - 0.5) * w * 2.0
            return (lx, ly, z)
        palm.append(H.sculpted_grid(f"PalmLeaf_{k}", 4, 7, leaf_fn, "foliage_tropical", thickness=0.004))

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

    # 3. Spilled Abandoned Folders & Scattered Papers (R 2012 Environmental Storytelling!)
    spill = []
    spill.append(H.box("TippedBox", (-0.28, 0.12, 0.16), (0.38, 0.30, 0.26), "kraft", bevel=0.006, rot=(0.45, 0.20, 0.52)))
    for k in range(8):
        ang = k * 0.78
        px = 0.05 + math.cos(ang) * (0.14 + (k % 3) * 0.14)
        py = -0.08 + math.sin(ang) * (0.12 + (k % 2) * 0.14)
        spill.append(H.box(f"LooseFolder_{k}", (px, py, 0.007 + (k % 2) * 0.004), (0.24, 0.31, 0.007),
                           "paper" if k % 2 == 0 else "kraft", bevel=0.001, rot=(0, 0, ang * 1.3)))

    # 4. Vintage Wooden 4-Step Archive Library Step-Ladder
    lad = []
    for sx in (-0.22, 0.22):
        lad.append(H.box(f"LadF_{sx:+.2f}", (sx, -0.18, 0.56), (0.036, 0.068, 1.18), "wood", bevel=0.004, rot=(0.24, 0, 0)))
        lad.append(H.box(f"LadB_{sx:+.2f}", (sx, 0.20, 0.55), (0.032, 0.052, 1.16), "wood", bevel=0.004, rot=(-0.22, 0, 0)))
    for step in range(4):
        sz = 0.25 + step * 0.24
        sy = -0.25 + step * 0.068
        lad.append(H.box(f"LadStep_{step}", (0.0, sy, sz), (0.44, 0.14, 0.026), "wood_light", bevel=0.004))
    lad.append(H.box("LadTop", (0.0, 0.02, 1.12), (0.46, 0.24, 0.032), "wood", bevel=0.005))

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

    # 6. Classic Vietnamese Oscillating Iron-Blade Pedestal Floor Fan (Quạt cây Điện Cơ) + Wooden Coat Tree
    fan = []
    fan.append(H.cyl("FanBase", (0.0, 0.0, 0.0), (0.0, 0.0, 0.055), 0.22, "hospital_enamel_mint", seg=22))
    fan.append(H.cyl("FanPoleLow", (0.0, 0.0, 0.055), (0.0, 0.0, 0.78), 0.022, "hospital_enamel_mint", seg=12))
    fan.append(H.cyl("FanPoleHi", (0.0, 0.0, 0.78), (0.0, 0.0, 1.24), 0.014, "ext_moto_chrome", seg=12))
    fan.append(H.cyl("FanMotor", (0.0, 0.08, 1.28), (0.0, -0.08, 1.28), 0.072, "hospital_enamel_mint", seg=16))
    cage_prof = [(0.228, -0.035), (0.240, -0.035), (0.240, 0.035), (0.228, 0.035), (0.228, -0.035)]
    fan.append(H.lathe("FanCageRim", cage_prof, (0.0, -0.08, 1.28), "ext_moto_chrome", seg=24, rot=(math.radians(90), 0, 0)))
    for b in range(3):
        ang = b * (math.tau / 3.0)
        bx = math.cos(ang) * 0.11
        bz = 1.28 + math.sin(ang) * 0.11
        fan.append(H.box(f"FanBlade_{b}", (bx, -0.08, bz), (0.18, 0.012, 0.088), "plastic_blue", bevel=0.004, rot=(0.24, ang, 0)))
    for r in range(8):
        ang = r * (math.tau / 8.0)
        fan.append(H.cyl(f"CageSpoke_{r}", (0.0, -0.115, 1.28), (math.cos(ang) * 0.23, -0.10, 1.28 + math.sin(ang) * 0.23), 0.003, "ext_moto_chrome", seg=4))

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

    # 4. Industrial Steel Oil/Diesel Drums + Spare Galvanized Pipes + Floor Trench Drain Grate
    drum = []
    for dx, dy, col in ((-0.36, 0.0, "ind_pump_blue"), (0.28, 0.14, "ind_olive_machinery")):
        drum.append(H.cyl(f"Drum_{dx:+.2f}", (dx, dy, 0.0), (dx, dy, 0.88), 0.285, col, seg=22))
        for rz in (0.02, 0.30, 0.58, 0.86):
            drum.append(H.cyl(f"DrumRib_{dx:+.2f}_{rz:.2f}", (dx, dy, rz), (dx, dy, rz + 0.022), 0.296, col, seg=22))
    # Stacked spare pipes resting beside drums
    for k in range(4):
        drum.append(H.cyl(f"SparePipe_{k}", (-0.55, -0.44 - k * 0.075, 0.045), (0.75, -0.44 - k * 0.075, 0.045), 0.032, "b1_corroded_steel", seg=10))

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
