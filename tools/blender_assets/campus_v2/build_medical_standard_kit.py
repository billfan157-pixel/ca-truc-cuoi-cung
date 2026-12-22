"""Project An Sinh — Vietnamese MOH District Hospital Standard Props Kit (Blender 4.5 Cycles PBR).

Fills the 8 iconic Vietnamese district hospital (1987-2012) equipment gaps identified from
MOH standards (QD 1895/1997/QD-BYT, QD 437/2002/QD-BYT, TCVN 6913:2001, QD 43/2007/QD-BYT):

  CTCC_REAL_MedicalStandardKit -> CAMPUS2_RealMedStd (2048x2048 paired B 2005 <-> R 2012):
    1. InjectionCart      (0.80 x 0.50 x 0.85m stainless 2-tier cart + anaphylaxis kit, sterile drum, tray, sharps box)
    2. WasteSortingQuad   (1.24 x 0.34 x 0.46m 4-color MOH pedal bins: Yellow/Green/Black/White with 3/4 limit labels)
    3. VerticalAutoclave  (0.52 x 0.52 x 0.94m vertical steam autoclave w/ 6 star knobs, brass valve & MPa dial)
    4. GooseneckExamLamp  (0.46 x 0.46 x 1.52m 5-caster mobile clinical gooseneck examination lamp)
    5. DesktopECGCart     (0.50 x 0.44 x 0.96m 3-channel ECG machine on mobile stand w/ thermal printout strip & leads)
    6. SuggestionBoxWall  (0.36 x 0.16 x 0.46m wall-mounted Vietnamese hospital suggestion & hotline box)
    7. DryHeatSterilizer  (0.54 x 0.44 x 0.62m countertop hot-air instrument sterilizing oven w/ chrome latch & dials)
    8. ChartBinderRack    (0.68 x 0.36 x 1.18m mobile 2-tier 12-slot stainless patient chart binder rack)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_medical_standard_kit.py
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


UV_WASTE_YELLOW = cell4(0, 0)
UV_WASTE_GREEN  = cell4(1, 0)
UV_WASTE_BLACK  = cell4(2, 0)
UV_WASTE_WHITE  = cell4(3, 0)
UV_ANAPHYLAXIS  = cell4(0, 1)
UV_CART_PLATE   = cell4(1, 1)
UV_AUTOCLAVE_PL = cell4(2, 1)
UV_STERIL_PANEL = cell4(3, 1)
UV_ECG_STRIP    = cell4(0, 2)
UV_SUGGESTION   = cell4(1, 2)
UV_CHART_COVER  = cell4(2, 2)
UV_CALIBRATION  = cell4(3, 2)
UV_MPa_DIAL     = cell4(0, 3)
UV_DRUM_TAG     = cell4(1, 3)
UV_SHARPS_BOX   = cell4(2, 3)
UV_ECG_CONSOLE  = cell4(3, 3)

ATLAS_KIND = "print:labels_moh_standard_atlas"


def pq(name: str, cx: float, cy: float, cz: float, w: float, h: float, uv, normal: str = "-Y"):
    if normal == "-Y":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Y", ATLAS_KIND, uv_rect=uv, facing=-1)
    elif normal == "+Z":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Z", ATLAS_KIND, uv_rect=uv, facing=1)
    else:
        return H.print_quad(name, (cx, cy, cz), (w, h), "X", ATLAS_KIND, uv_rect=uv, facing=1)


def caster(objs: list, tag: str, x: float, y: float, r: float = 0.036):
    """AAA hooded swivel clinical equipment caster with bearing race, cheek yokes, crowned tire & axle bolt."""
    objs.append(H.cyl(f"{tag}_Stem", (x, y, r * 2.0 + 0.008), (x, y, r * 2.25), 0.010, "inox_brushed", seg=14))
    objs.append(H.cyl(f"{tag}_Race", (x, y, r * 2.0), (x, y, r * 2.14), 0.017, "inox_brushed", seg=18, bevel=0.002))
    objs.append(H.box(f"{tag}_Crown", (x, y, r * 2.0), (0.036, 0.034, 0.007), "inox_brushed", bevel=0.002))
    for s in (-1, 1):
        objs.append(H.box(f"{tag}_Yoke_{s}", (x + s * 0.0155, y, r * 1.45), (0.005, 0.028, r * 1.25), "inox_brushed", bevel=0.0012))
    objs.append(H.cyl(f"{tag}_Wheel", (x - 0.012, y, r), (x + 0.012, y, r), r, "rubber", seg=24, bevel=0.0035))
    objs.append(H.cyl(f"{tag}_Hub", (x - 0.014, y, r), (x + 0.014, y, r), r * 0.48, "galv_conduit", seg=18))
    objs.append(H.cyl(f"{tag}_Axle", (x - 0.020, y, r), (x + 0.020, y, r), 0.005, "steel_dark", seg=8))


def build_medical_standard_kit():
    # =========================================================================
    # 1. InjectionCart — Xe tiêm inox 2 tầng chuẩn BYT (800 x 500 x 850 mm)
    # =========================================================================
    cart = []
    cw, cd, ch = 0.80, 0.50, 0.85
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * (cw * 0.5 - 0.025), sy * (cd * 0.5 - 0.025)
            caster(cart, f"CartC_{sx}_{sy}", px, py, 0.036)
            cart.append(H.cyl(f"CartLeg_{sx}_{sy}", (px, py, 0.072), (px, py, ch + 0.08), 0.013, "inox_brushed", seg=12))
    # Push handlebars on left & right ends
    for sx in (-1, 1):
        px = sx * (cw * 0.5 - 0.025)
        cart.append(H.cyl(f"CartPush_{sx}", (px, -cd * 0.5 + 0.025, ch + 0.08), (px, cd * 0.5 - 0.025, ch + 0.08), 0.013, "inox_brushed", seg=12))
    # Two stamped stainless shelves (z=0.26, z=0.80) + anti-fall guard rails
    for idx, tz in enumerate((0.26, 0.80)):
        cart.append(H.box(f"CartShelf_{idx}", (0, 0, tz), (cw - 0.03, cd - 0.03, 0.028), "inox_brushed", bevel=0.006))
        # Guard rail rods 5.5cm above shelf
        rz = tz + 0.056
        for sy in (-1, 1):
            cart.append(H.cyl(f"CartRailX_{idx}_{sy}", (-cw * 0.46, sy * (cd * 0.46), rz), (cw * 0.46, sy * (cd * 0.46), rz), 0.0055, "inox_brushed", seg=8))
        for sx in (-1, 1):
            cart.append(H.cyl(f"CartRailY_{idx}_{sx}", (sx * (cw * 0.46), -cd * 0.46, rz), (sx * (cw * 0.46), cd * 0.46, rz), 0.0055, "inox_brushed", seg=8))
    # Under-top stainless drawer + nameplate
    cart.append(H.box("CartDrawer", (0, 0, 0.71), (cw - 0.09, cd - 0.07, 0.125), "inox_brushed", bevel=0.006))
    cart.append(H.box("CartDrawerPull", (0, -cd * 0.5 + 0.022, 0.71), (0.14, 0.024, 0.022), "satin_inox", bevel=0.004))
    cart.append(pq("CartNamePlate", 0, -cd * 0.5 + 0.012, 0.785, 0.28, 0.055, UV_CART_PLATE, "-Y"))
    # Stocked top tray: Anaphylaxis Emergency Kit (Hộp chống sốc phản vệ)
    cart.append(H.box("AnaphylaxisBox", (-0.22, 0.04, 0.875), (0.25, 0.18, 0.12), "enamel_white_clinic", bevel=0.008))
    cart.append(H.box("AnaphylaxisLid", (-0.22, 0.04, 0.942), (0.258, 0.188, 0.022), "enamel_red", bevel=0.005))
    cart.append(H.box("AnaphylaxisHandle", (-0.22, -0.054, 0.895), (0.09, 0.018, 0.022), "satin_inox", bevel=0.003))
    cart.append(pq("AnaphylaxisLblFront", -0.22, -0.053, 0.875, 0.19, 0.088, UV_ANAPHYLAXIS, "-Y"))
    cart.append(pq("AnaphylaxisLblTop", -0.22, 0.04, 0.955, 0.21, 0.14, UV_ANAPHYLAXIS, "+Z"))
    # Stainless cotton sterilization drum with latches + date tag
    cart.append(H.cyl("SterileDrum", (0.10, 0.07, 0.814), (0.10, 0.07, 0.985), 0.088, "inox_brushed", seg=20))
    cart.append(H.cyl("SterileDrumLid", (0.10, 0.07, 0.985), (0.10, 0.07, 1.005), 0.092, "satin_inox", seg=20))
    cart.append(pq("SterileDrumTag", 0.10, -0.020, 0.90, 0.11, 0.072, UV_DRUM_TAG, "-Y"))
    # Kidney tray + syringes & gauze + amber alcohol/iodine bottles
    cart.append(H.box("KidneyTray", (0.26, -0.04, 0.828), (0.17, 0.12, 0.026), "satin_inox", bevel=0.007))
    cart.append(H.box("GauzePad", (0.25, -0.04, 0.846), (0.11, 0.075, 0.014), "doctor_blouse", bevel=0.004))
    cart.append(H.cyl("BottleIodine", (0.29, 0.11, 0.814), (0.29, 0.11, 0.945), 0.032, "amber_bottle", seg=14))
    cart.append(H.cyl("BottleAlcohol", (0.21, 0.13, 0.814), (0.21, 0.13, 0.960), 0.034, "saline_glass", seg=14))
    # Side-clipped yellow biohazard sharps container
    cart.append(H.box("SideSharps", (cw * 0.5 + 0.068, -0.05, 0.67), (0.12, 0.11, 0.18), "yellow_hazard", bevel=0.006))
    cart.append(H.box("SideSharpsLid", (cw * 0.5 + 0.068, -0.05, 0.768), (0.128, 0.118, 0.024), "enamel_red", bevel=0.005))
    cart.append(pq("SideSharpsLbl", cw * 0.5 + 0.068, -0.107, 0.67, 0.096, 0.125, UV_SHARPS_BOX, "-Y"))
    # Lower shelf: saline fluid boxes & gloves box
    cart.append(H.box("LowerBox1", (-0.18, 0.0, 0.365), (0.28, 0.24, 0.18), "cork_board", bevel=0.006))
    cart.append(H.box("LowerBox2", (0.18, 0.02, 0.340), (0.26, 0.20, 0.13), "enamel_white_clinic", bevel=0.006))

    # =========================================================================
    # 2. WasteSortingQuad — Cụm 4 thùng rác phân loại màu chuẩn BYT (QĐ 43/2007)
    #    DEC-WORLD-20 close-up upgrade (>=3.5k tris): pedal linkage rods, lid hinges,
    #    inner liner bag clips, tray rivets, rubber feet & gasket stops!
    # =========================================================================
    k_ad_w = AD.Kit("hero")
    waste = []
    bin_specs = [
        ("Yellow", -0.45, "yellow_hazard",       UV_WASTE_YELLOW),
        ("Green",  -0.15, "bio_green",           UV_WASTE_GREEN),
        ("Black",   0.15, "rubber",              UV_WASTE_BLACK),
        ("White",   0.45, "enamel_white_clinic", UV_WASTE_WHITE),
    ]
    # Compact stainless retainer tray underneath + corner rubber pads & perimeter lip rivets
    waste.append(H.box("WasteBaseTray", (0, 0, 0.016), (1.24, 0.34, 0.024), "inox_brushed", bevel=0.005, seg=2))
    for fx in (-0.58, 0.0, 0.58):
        for fy in (-0.145, 0.145):
            waste.append(H.cyl(f"TrayFoot_{fx:+.2f}_{fy:+.3f}", (fx, fy, 0.0), (fx, fy, 0.008), 0.016, "rubber", seg=10))
            AD.rivet(k_ad_w, waste, f"TrayRiv_{fx:+.2f}_{fy:+.3f}", (fx, fy, 0.028), (0, 0, 1), mat="steel_dark", r=0.0038, h=0.002, seg=8)
    for tag, bx, mat_kind, uv_lbl in bin_specs:
        waste.append(H.box(f"BinBody_{tag}", (bx, 0, 0.228), (0.26, 0.25, 0.40), mat_kind, bevel=0.014, seg=2))
        waste.append(H.box(f"BinRim_{tag}", (bx, 0, 0.432), (0.278, 0.268, 0.026), mat_kind, bevel=0.007, seg=2))
        waste.append(H.box(f"BinGasket_{tag}", (bx, 0, 0.445), (0.270, 0.260, 0.006), "rubber", bevel=0.001))
        waste.append(H.box(f"BinLid_{tag}", (bx, 0.004, 0.460), (0.266, 0.256, 0.032), mat_kind, bevel=0.012, seg=2))
        waste.append(H.box(f"BinLidTab_{tag}", (bx, -0.130, 0.456), (0.072, 0.022, 0.010), mat_kind, bevel=0.003))
        # Twin lid rear hinges + steel lift linkage rod + pivot clevis
        for hx in (-0.075, 0.075):
            waste.append(H.cyl(f"BinHinge_{tag}_{hx:+.3f}", (bx + hx - 0.016, 0.136, 0.448), (bx + hx + 0.016, 0.136, 0.448), 0.0075, "satin_inox", seg=10))
            waste.append(H.box(f"BinBagClip_{tag}_{hx:+.3f}", (bx + hx, -0.136, 0.428), (0.024, 0.012, 0.022), "satin_inox", bevel=0.002))
        waste.append(H.cyl(f"BinLinkRod_{tag}", (bx, 0.138, 0.045), (bx, 0.138, 0.446), 0.0048, "satin_inox", seg=8))
        waste.append(H.box(f"BinLinkGuide_{tag}", (bx, 0.130, 0.24), (0.028, 0.024, 0.016), "satin_inox", bevel=0.002))
        # Foot pedal w/ ribbed rubber tread & pivot pin
        waste.append(H.box(f"BinPedalArm_{tag}", (bx, -0.135, 0.044), (0.022, 0.060, 0.010), "satin_inox", bevel=0.002))
        waste.append(H.box(f"BinPedal_{tag}", (bx, -0.155, 0.046), (0.095, 0.056, 0.018), "rubber", bevel=0.004))
        for ry in (-0.172, -0.156, -0.140):
            waste.append(H.box(f"BinPedalRib_{tag}_{ry:+.3f}", (bx, ry, 0.056), (0.084, 0.006, 0.004), "galv_conduit", bevel=0.001))
        # Front classification label
        waste.append(pq(f"BinLbl_{tag}", bx, -0.128, 0.255, 0.21, 0.24, uv_lbl, "-Y"))

    # =========================================================================
    # 3. VerticalAutoclave — Nồi hấp tiệt trùng hơi nước đứng inox
    #    DEC-WORLD-20 close-up upgrade (>=3.8k tris): spoked clamping star-wheels,
    #    hex flange bolts, rear lid hinge, water sight glass, steam exhaust hose,
    #    control toggle switches, pilot lamps & riveted nameplate!
    # =========================================================================
    auto = []
    # 3-leg powder-coated steel stand ring + leveling pads & flange bolts
    auto.append(H.cyl("AutoBaseRing", (0, 0, 0.04), (0, 0, 0.14), 0.235, "hospital_enamel_mint", seg=32))
    for k in range(3):
        ang = k * (math.tau / 3.0) + 0.5
        lx, ly = math.cos(ang) * 0.21, math.sin(ang) * 0.21
        auto.append(H.cyl(f"AutoFoot_{k}", (lx, ly, 0.0), (lx, ly, 0.055), 0.026, "rubber", seg=14))
        auto.append(H.cyl(f"AutoFootBolt_{k}", (lx, ly, 0.048), (lx, ly, 0.068), 0.012, "satin_inox", seg=6))
    # Main cylindrical stainless pressure vessel + reinforced weld bead + upper/lower flange rings
    auto.append(H.cyl("AutoVessel", (0, 0, 0.14), (0, 0, 0.78), 0.225, "inox_brushed", seg=36))
    auto.append(H.cyl("AutoWeldMid", (0, 0, 0.455), (0, 0, 0.468), 0.229, "satin_inox", seg=32))
    auto.append(H.cyl("AutoFlange", (0, 0, 0.765), (0, 0, 0.805), 0.248, "satin_inox", seg=36, bevel=0.004))
    auto.append(H.cyl("AutoGasket", (0, 0, 0.802), (0, 0, 0.812), 0.240, "rubber", seg=32))
    # Heavy domed pressure lid + rear cast counterweight hinge & side grab handles
    auto.append(H.sphere("AutoDome", (0, 0, 0.808), (0.45, 0.45, 0.19), "inox_brushed", seg=32, rings=16))
    auto.append(H.box("AutoRearHinge", (0, 0.248, 0.795), (0.088, 0.065, 0.075), "satin_inox", bevel=0.005))
    auto.append(H.cyl("AutoHingePin", (-0.054, 0.264, 0.805), (0.054, 0.264, 0.805), 0.009, "brass", seg=10))
    for sx in (-1, 1):
        auto.append(H.pipe(f"AutoSideHandle_{sx:+d}", [
            (sx * 0.225, -0.055, 0.62), (sx * 0.275, -0.055, 0.62),
            (sx * 0.275, 0.055, 0.62), (sx * 0.225, 0.055, 0.62)
        ], 0.009, "satin_inox", res=4))
    # 6 clamping spoked star-wheel hand knobs + hinged clevis forks + brass washers around lid rim!
    for k in range(6):
        ang = k * (math.tau / 6.0)
        kx, ky = math.cos(ang) * 0.236, math.sin(ang) * 0.236
        auto.append(H.box(f"AutoClevis_{k}", (kx, ky, 0.785), (0.032, 0.032, 0.044), "satin_inox", bevel=0.003, rot=(0, 0, ang)))
        auto.append(H.cyl(f"AutoBolt_{k}", (kx, ky, 0.755), (kx, ky, 0.865), 0.010, "satin_inox", seg=10))
        auto.append(H.cyl(f"AutoWasher_{k}", (kx, ky, 0.818), (kx, ky, 0.828), 0.019, "brass", seg=12))
        auto.append(H.cyl(f"AutoKnobHub_{k}", (kx, ky, 0.848), (kx, ky, 0.878), 0.018, "rubber", seg=12))
        for sp in range(3):
            sa = ang + sp * (math.tau / 3.0)
            auto.append(H.cyl(f"AutoKnobSpoke_{k}_{sp}", (kx, ky, 0.862),
                              (kx + math.cos(sa) * 0.042, ky + math.sin(sa) * 0.042, 0.862), 0.0065, "rubber", seg=8))
    # Side water-level sight glass tube w/ upper/lower brass elbows & twin stainless guard rods
    auto.append(H.cyl("AutoSightGlass", (0.242, -0.045, 0.28), (0.242, -0.045, 0.56), 0.009, "saline_glass", seg=12))
    for gz in (0.28, 0.56):
        auto.append(H.cyl(f"AutoSightElbow_{gz:.2f}", (0.220, -0.045, gz), (0.246, -0.045, gz), 0.013, "brass", seg=10))
    for gy in (-0.062, -0.028):
        auto.append(H.cyl(f"AutoSightGuard_{gy:+.3f}", (0.244, gy, 0.28), (0.244, gy, 0.56), 0.0035, "satin_inox", seg=6))
    # Brass safety & steam release valves + flexible steam exhaust hose + analog MPa pressure gauge on top
    auto.append(H.cyl("AutoGaugeStem", (0.06, -0.08, 0.87), (0.06, -0.08, 0.94), 0.011, "brass", seg=12))
    auto.append(H.cyl("AutoGaugeBody", (0.06, -0.105, 0.955), (0.06, -0.055, 0.955), 0.048, "satin_inox", seg=22, bevel=0.003))
    auto.append(pq("AutoGaugeFace", 0.06, -0.108, 0.955, 0.084, 0.084, UV_MPa_DIAL, "-Y"))
    auto.append(H.cyl("AutoValve", (-0.09, -0.04, 0.87), (-0.09, -0.04, 0.955), 0.015, "brass", seg=12))
    auto.append(H.cyl("AutoValveT", (-0.13, -0.04, 0.955), (-0.05, -0.04, 0.955), 0.008, "enamel_red", seg=10))
    auto.append(H.pipe("AutoExhaustHose", [(-0.09, -0.04, 0.92), (-0.18, 0.04, 0.90), (-0.25, 0.14, 0.62), (-0.24, 0.18, 0.18)], 0.009, "rubber", res=5))
    # Front lower electrical control box w/ timer dial, rocker switches, indicator lamps, corner screws & power cord
    auto.append(H.box("AutoCtrlBox", (0, -0.238, 0.28), (0.195, 0.076, 0.165), "hospital_enamel_mint", bevel=0.006, seg=2))
    auto.append(H.box("AutoCtrlFace", (0, -0.277, 0.28), (0.175, 0.006, 0.145), "satin_inox", bevel=0.002))
    for sx in (-0.076, 0.076):
        for sz in (0.218, 0.342):
            AD.screw(k_ad_w, auto, f"AutoCtrlScr_{sx:+.3f}_{sz:.3f}", (sx, -0.281, sz), (0, -1, 0), mat="steel_dark", r=0.0038, h=0.0018, seg=8)
    AD.knurled_collar(k_ad_w, auto, "AutoTimerDial", (-0.042, -0.280, 0.285), (-0.042, -0.298, 0.285), 0.018, "rubber", seg=14, ribs=10)
    for ix, col in ((0.018, "enamel_red"), (0.048, "bio_green")):
        auto.append(H.cyl(f"AutoPilot_{ix:.3f}", (ix, -0.280, 0.312), (ix, -0.292, 0.312), 0.0085, col, seg=10))
    auto.append(H.box("AutoToggle", (0.034, -0.286, 0.255), (0.022, 0.014, 0.030), "enamel_red", bevel=0.002))
    auto.append(pq("AutoSpecPlate", 0, -0.228, 0.56, 0.18, 0.16, UV_AUTOCLAVE_PL, "-Y"))

    # =========================================================================
    # 4. GooseneckExamLamp — Đèn khám bệnh cổ ngỗng di động 5 bánh xe
    # =========================================================================
    lamp = []
    # 5-spoke wheeled caster base
    lamp.append(H.cyl("LampHub", (0, 0, 0.06), (0, 0, 0.14), 0.046, "enamel_white_clinic", seg=14))
    for k in range(5):
        ang = k * (math.tau / 5.0)
        ex, ey = math.cos(ang) * 0.22, math.sin(ang) * 0.22
        lamp.append(H.cyl(f"LampSpoke_{k}", (0, 0, 0.095), (ex, ey, 0.072), 0.014, "satin_inox", seg=10))
        caster(lamp, f"LampC_{k}", ex, ey, 0.026)
    # Telescoping vertical pole + adjustment collar
    lamp.append(H.cyl("LampPoleLow", (0, 0, 0.14), (0, 0, 0.92), 0.016, "enamel_white_clinic", seg=12))
    lamp.append(H.cyl("LampCollar", (0, 0, 0.90), (0, 0, 0.95), 0.024, "rubber", seg=12))
    lamp.append(H.cyl("LampPoleHigh", (0, 0, 0.94), (0, 0, 1.32), 0.011, "satin_inox", seg=12))
    # Sculpted curved flexible gooseneck arch curving forward (-Y)
    neck_pts = [
        (0, 0.00, 1.32), (0, -0.02, 1.44), (0, -0.09, 1.52),
        (0, -0.19, 1.53), (0, -0.27, 1.46), (0, -0.30, 1.37),
    ]
    lamp.append(H.pipe("LampGooseneck", neck_pts, 0.010, "satin_inox", res=8))
    # Conical clinical reflector dome & warm inner bulb
    lamp.append(H.cyl("LampHeadCap", (0, -0.30, 1.37), (0, -0.32, 1.31), 0.036, "hospital_enamel_mint", seg=16))
    lamp.append(H.cyl("LampShade", (0, -0.32, 1.31), (0, -0.35, 1.19), 0.038, "enamel_white_clinic", seg=20, r2=0.115))
    lamp.append(H.sphere("LampBulb", (0, -0.33, 1.24), (0.068, 0.068, 0.088), "WarmGlow", seg=12, rings=8))

    # =========================================================================
    # 5. DesktopECGCart — Máy đo điện tim 3 cần trên xe đẩy y tế
    # =========================================================================
    ecg = []
    ew, ed = 0.48, 0.42
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * (ew * 0.5 - 0.024), sy * (ed * 0.5 - 0.024)
            caster(ecg, f"EcgC_{sx}_{sy}", px, py, 0.030)
            ecg.append(H.cyl(f"EcgLeg_{sx}_{sy}", (px, py, 0.060), (px, py, 0.80), 0.012, "enamel_white_clinic", seg=10))
    ecg.append(H.box("EcgShelfLow", (0, 0, 0.24), (ew - 0.02, ed - 0.02, 0.024), "hospital_enamel_mint", bevel=0.005))
    ecg.append(H.box("EcgShelfTop", (0, 0, 0.78), (ew - 0.01, ed - 0.01, 0.028), "enamel_white_clinic", bevel=0.006))
    # 3-Channel ECG Console unit resting on top shelf
    ecg.append(H.box("EcgChassis", (0, 0.02, 0.845), (0.34, 0.28, 0.095), "enamel_white_clinic", bevel=0.010))
    ecg.append(H.box("EcgHood", (0, 0.08, 0.905), (0.33, 0.14, 0.055), "hospital_enamel_mint", bevel=0.008))
    ecg.append(pq("EcgConsoleFace", 0, -0.01, 0.896, 0.29, 0.20, UV_ECG_CONSOLE, "+Z"))
    # Emerging thermal red-grid ECG paper printout strip curling slightly over front edge!
    ecg.append(pq("EcgPaperTop", -0.09, -0.14, 0.896, 0.095, 0.12, UV_ECG_STRIP, "+Z"))
    ecg.append(pq("EcgPaperHang", -0.09, -0.202, 0.835, 0.095, 0.11, UV_ECG_STRIP, "-Y"))
    # Side cable hook + coiled multi-lead patient cable & electrode bulbs
    ecg.append(H.pipe("EcgLeadBundle", [
        (0.17, 0.02, 0.85), (0.25, 0.00, 0.76), (0.27, -0.04, 0.62), (0.25, 0.02, 0.50), (0.22, 0.06, 0.60)
    ], 0.009, "rubber", res=6))
    # Lower shelf: conductive gel bottle + extra ECG paper box + calibration sticker
    ecg.append(H.cyl("EcgGelBottle", (-0.11, -0.04, 0.252), (-0.11, -0.04, 0.42), 0.032, "plastic_blue", seg=12))
    ecg.append(H.box("EcgPaperBox", (0.08, 0.02, 0.31), (0.18, 0.14, 0.11), "cork_board", bevel=0.005))
    ecg.append(pq("EcgCalibLbl", 0.16, -0.212, 0.78, 0.08, 0.055, UV_CALIBRATION, "-Y"))

    # =========================================================================
    # 6. SuggestionBoxWall — Hòm thư góp ý & Đường dây nóng treo tường (back at y=0)
    # =========================================================================
    k_ad = AD.Kit("hero")
    sugg = []
    sugg.append(H.box("SuggWallGasket", (0, -0.002, 0), (0.37, 0.004, 0.47), "rubber", bevel=0.001, seg=1))
    sugg.append(H.box("SuggBack", (0, -0.014, 0), (0.36, 0.024, 0.46), "wood_worn_desk", bevel=0.006, seg=2))
    AD.rect_ring(k_ad, sugg, "SuggBackTrim", 0.0, -0.024, 0.0, 0.376, 0.476, 0.020, 0.014, "wood_worn_desk",
                 bevel=0.004, seg=2, side="Y")
    for sx in (-0.175, 0.175):
        for sz in (-0.222, 0.222):
            AD.screw(k_ad, sugg, f"SuggMountScr_{sx:+.3f}_{sz:+.3f}", (sx, -0.031, sz), (0, -1, 0),
                     mat="brass", r=0.005, h=0.0022, slot_mat="steel_dark", seg=10)
    sugg.append(H.box("SuggBody", (0, -0.084, -0.02), (0.34, 0.14, 0.40), "enamel_white_clinic", bevel=0.008, seg=2))
    AD.rect_ring(k_ad, sugg, "SuggDoorBead", 0.0, -0.155, -0.015, 0.326, 0.376, 0.014, 0.010, "satin_inox",
                 bevel=0.003, seg=2, side="Y")
    for hz in (-0.125, 0.095):
        AD.hinge(k_ad, sugg, f"SuggHinge_{hz:+.3f}", (-0.172, -0.154, hz), axis="Z", length=0.056,
                 leaf_dir=(1, 0, 0), knuckle_r=0.006, leaf_w=0.018, leaf_t=0.003, mat="brass",
                 pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    # Sloped overhanging rain-cap lid with hinged stainless slot flap & mail deposit slot
    sugg.append(H.box("SuggRoof", (0, -0.090, 0.198), (0.372, 0.180, 0.034), "wood_worn_desk", bevel=0.007, seg=2, rot=(0.10, 0, 0)))
    sugg.append(H.box("SuggSlotBezel", (0, -0.096, 0.219), (0.192, 0.036, 0.012), "satin_inox", bevel=0.003, seg=2, rot=(0.10, 0, 0)))
    sugg.append(H.box("SuggSlot", (0, -0.096, 0.223), (0.160, 0.016, 0.008), "rubber", bevel=0.002, rot=(0.10, 0, 0)))
    sugg.append(H.cyl("SuggSlotHinge", (-0.092, -0.080, 0.224), (0.092, -0.080, 0.224), 0.004, "satin_inox", seg=10))
    # Crisp navy-gold Vietnamese faceplate + bolted brass padlock hasp + sculpted padlock + side pen cradle
    sugg.append(pq("SuggFacePlate", 0, -0.157, -0.015, 0.295, 0.345, UV_SUGGESTION, "-Y"))
    sugg.append(H.box("SuggHaspPlate", (0.145, -0.158, -0.088), (0.044, 0.008, 0.028), "brass", bevel=0.002))
    for rx in (0.132, 0.158):
        AD.rivet(k_ad, sugg, f"SuggHaspRiv_{rx:.3f}", (rx, -0.162, -0.088), (0, -1, 0), mat="brass", r=0.0032, h=0.0018, seg=8)
    sugg.append(H.box("SuggPadlock", (0.145, -0.168, -0.130), (0.032, 0.022, 0.042), "brass", bevel=0.005, seg=2))
    sugg.append(H.pipe("SuggShackle", [
        (0.136, -0.168, -0.110), (0.136, -0.168, -0.088), (0.145, -0.168, -0.082),
        (0.154, -0.168, -0.088), (0.154, -0.168, -0.110)
    ], 0.0038, "satin_inox", res=5))
    # Side pen holder cup + ballpoint pen on beaded chain for patient feedback slips!
    sugg.append(H.cyl("SuggPenCup", (0.186, -0.095, -0.145), (0.186, -0.095, -0.055), 0.018, "satin_inox", seg=16, bevel=0.002))
    sugg.append(H.cyl("SuggPenBody", (0.188, -0.095, -0.120), (0.194, -0.100, 0.010), 0.0045, "plastic_blue", seg=12))
    sugg.append(H.pipe("SuggPenChain", [
        (0.172, -0.095, -0.040), (0.195, -0.120, -0.085), (0.205, -0.115, -0.030), (0.194, -0.100, 0.006)
    ], 0.0022, "satin_inox", res=4))

    # =========================================================================
    # 7. DryHeatSterilizer — Tủ sấy dụng cụ y tế để bàn (540 x 440 x 620 mm)
    # =========================================================================
    oven = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            oven.append(H.cyl(f"OvenFoot_{sx}_{sy}", (sx * 0.22, sy * 0.17, 0.0), (sx * 0.22, sy * 0.17, 0.030), 0.024, "rubber", seg=18, bevel=0.003))
            oven.append(H.cyl(f"OvenFootCol_{sx}_{sy}", (sx * 0.22, sy * 0.17, 0.024), (sx * 0.22, sy * 0.17, 0.040), 0.016, "satin_inox", seg=14))
    oven.append(H.box("OvenShell", (0, 0, 0.332), (0.54, 0.44, 0.60), "enamel_white_clinic", bevel=0.012, seg=2))
    oven.append(H.box("OvenGasket", (0, -0.214, 0.390), (0.495, 0.012, 0.435), "rubber", bevel=0.003, seg=1))
    oven.append(H.box("OvenDoor", (0, -0.228, 0.390), (0.48, 0.034, 0.42), "hospital_enamel_mint", bevel=0.009, seg=2))
    AD.rect_ring(k_ad, oven, "OvenDoorTrim", 0.0, -0.246, 0.390, 0.448, 0.388, 0.014, 0.010, "satin_inox",
                 bevel=0.003, seg=2, side="Y")
    # Recessed door analog chamber temperature gauge + stainless bezel
    oven.append(H.cyl("OvenThermoRim", (0.095, -0.244, 0.515), (0.095, -0.264, 0.515), 0.042, "satin_inox", seg=24, bevel=0.003))
    oven.append(H.cyl("OvenThermoFace", (0.095, -0.262, 0.515), (0.095, -0.266, 0.515), 0.034, "paper", seg=20))
    oven.append(H.box("OvenThermoNeedle", (0.098, -0.268, 0.520), (0.024, 0.003, 0.004), "enamel_red", rot=(0, 0.62, 0)))
    # Chrome cam-lever door handle w/ striker catch + bolted multi-knuckle hinges
    oven.append(H.box("OvenLatchBase", (0.205, -0.252, 0.390), (0.042, 0.026, 0.088), "satin_inox", bevel=0.005, seg=2))
    for lz in (0.358, 0.422):
        AD.screw(k_ad, oven, f"OvenLatchScr_{lz:.3f}", (0.205, -0.266, lz), (0, -1, 0), mat="steel_dark", r=0.0045, h=0.002, seg=8)
    oven.append(H.cyl("OvenLatchHub", (0.205, -0.256, 0.390), (0.205, -0.278, 0.390), 0.014, "satin_inox", seg=16))
    oven.append(H.cyl("OvenLatchLever", (0.205, -0.272, 0.385), (0.205, -0.272, 0.495), 0.0095, "satin_inox", seg=14, bevel=0.002))
    oven.append(H.sphere("OvenLatchTip", (0.205, -0.272, 0.502), (0.024, 0.024, 0.024), "rubber", seg=14, rings=10))
    for hz in (0.250, 0.530):
        AD.hinge(k_ad, oven, f"OvenHinge_{hz:.2f}", (-0.244, -0.238, hz), axis="Z", length=0.068,
                 leaf_dir=(1, 0, 0), knuckle_r=0.0085, leaf_w=0.024, leaf_t=0.004, mat="satin_inox",
                 pin_mat="steel_dark", knuckles=3, face_dir=(0, -1, 0))
    # Lower control fascia with knurled timer/temp dials, pilot lamps, power toggle & cooling vents
    oven.append(H.box("OvenFascia", (0, -0.226, 0.098), (0.48, 0.020, 0.132), "rubber", bevel=0.005, seg=2))
    oven.append(pq("OvenFasciaLbl", 0, -0.238, 0.098, 0.44, 0.115, UV_STERIL_PANEL, "-Y"))
    for kx in (-0.115, 0.115):
        AD.knurled_collar(k_ad, oven, f"OvenDial_{kx:+.2f}", (kx, -0.238, 0.098), (kx, -0.264, 0.098), 0.023,
                          "rubber", seg=18, ribs=12)
        oven.append(H.cyl(f"OvenDialCap_{kx:+.2f}", (kx, -0.262, 0.098), (kx, -0.268, 0.098), 0.015, "satin_inox", seg=16))
    for px_l, pmat in ((-0.195, "bio_green"), (-0.165, "enamel_red"), (0.195, "yellow_hazard")):
        oven.append(H.cyl(f"OvenLampBez_{px_l:+.3f}", (px_l, -0.236, 0.105), (px_l, -0.244, 0.105), 0.010, "satin_inox", seg=12))
        oven.append(H.cyl(f"OvenLamp_{px_l:+.3f}", (px_l, -0.243, 0.105), (px_l, -0.250, 0.105), 0.007, pmat, seg=12))
    oven.append(H.box("OvenPowerRock", (0.0, -0.242, 0.098), (0.024, 0.018, 0.036), "enamel_red", bevel=0.003))
    # Side cooling louver slots & top rotary exhaust damper chimney
    for sx in (-0.272, 0.272):
        for kz in range(5):
            oven.append(H.box(f"OvenSideVent_{sx:+.3f}_{kz}", (sx, 0.0, 0.12 + kz * 0.028), (0.010, 0.24, 0.010), "steel_dark", bevel=0.001))
    oven.append(H.cyl("OvenVentBase", (0, 0.04, 0.630), (0, 0.04, 0.646), 0.056, "satin_inox", seg=22, bevel=0.002))
    oven.append(H.cyl("OvenVent", (0, 0.04, 0.642), (0, 0.04, 0.692), 0.042, "satin_inox", seg=22))
    oven.append(H.cyl("OvenVentCap", (0, 0.04, 0.690), (0, 0.04, 0.706), 0.050, "satin_inox", seg=22, bevel=0.003))
    oven.append(H.cyl("OvenVentHandle", (0.036, 0.04, 0.704), (0.036, 0.04, 0.728), 0.007, "rubber", seg=10))
    oven.append(pq("OvenCalib", -0.145, -0.247, 0.515, 0.11, 0.075, UV_CALIBRATION, "-Y"))

    # =========================================================================
    # 8. ChartBinderRack — Giá treo hồ sơ bệnh án 12 ngăn cạnh trạm điều dưỡng
    # =========================================================================
    rack = []
    rw, rd, rh = 0.68, 0.36, 1.18
    for sx in (-1, 1):
        for sy in (-1, 1):
            px, py = sx * (rw * 0.5 - 0.025), sy * (rd * 0.5 - 0.025)
            caster(rack, f"RackC_{sx}_{sy}", px, py, 0.028)
        rack.append(H.box(f"RackBase_{sx}", (sx * (rw * 0.5 - 0.025), 0, 0.072), (0.028, rd - 0.02, 0.028), "inox_brushed", bevel=0.004))
        rack.append(H.cyl(f"RackPost_{sx}", (sx * (rw * 0.5 - 0.025), 0.02, 0.072), (sx * (rw * 0.5 - 0.025), 0.02, rh), 0.014, "inox_brushed", seg=12))
    # Top push bar & 2 inclined binder trough tiers (z=0.42, z=0.82)
    rack.append(H.cyl("RackTopBar", (-rw * 0.47, 0.02, rh), (rw * 0.47, 0.02, rh), 0.014, "inox_brushed", seg=12))
    binder_colors = ("plastic_blue", "hospital_enamel_mint", "enamel_white_clinic", "laminate_oak", "plastic_blue", "enamel_red")
    for tier_i, tz in enumerate((0.40, 0.80)):
        rack.append(H.box(f"RackTrough_{tier_i}", (0, 0.0, tz), (rw - 0.04, 0.24, 0.024), "inox_brushed", bevel=0.005))
        rack.append(H.box(f"RackBackStop_{tier_i}", (0, 0.11, tz + 0.14), (rw - 0.04, 0.018, 0.28), "inox_brushed", bevel=0.004))
        # 6 patient chart clipboards standing slightly tilted in each tier (12 total!)
        for slot in range(6):
            bx = -0.255 + slot * 0.102
            bkind = binder_colors[(slot + tier_i * 2) % len(binder_colors)]
            rack.append(H.box(f"Chart_{tier_i}_{slot}", (bx, 0.01 + (slot % 2) * 0.012, tz + 0.165), (0.032, 0.22, 0.30), bkind, bevel=0.004, rot=(0.12, 0, 0)))
            # Aluminum spring clip on spine/top
            rack.append(H.box(f"ChartClip_{tier_i}_{slot}", (bx, -0.095, tz + 0.27), (0.020, 0.018, 0.052), "satin_inox", bevel=0.003))
    # Front-most visible chart cover facing out so Vietnamese "BỆNH ÁN NỘI TRÚ" reads cleanly!
    rack.append(pq("ChartFrontCover", -0.22, -0.108, 0.96, 0.21, 0.27, UV_CHART_COVER, "-Y"))
    rack.append(pq("ChartFrontCover2", 0.18, -0.108, 0.56, 0.21, 0.27, UV_CHART_COVER, "-Y"))

    return {
        "InjectionCart":     cart,
        "WasteSortingQuad":  waste,
        "VerticalAutoclave": auto,
        "GooseneckExamLamp": lamp,
        "DesktopECGCart":    ecg,
        "SuggestionBoxWall": sugg,
        "DryHeatSterilizer": oven,
        "ChartBinderRack":   rack,
    }


def main():
    t0 = time.time()
    print("=== Building Vietnamese MOH Standard Medical Props Kit (8 Sub-Assets) ===", flush=True)
    V2.export_v2_asset(
        "CTCC_REAL_MedicalStandardKit",
        build_medical_standard_kit,
        {"CAMPUS2_RealMedStd": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    print(f"\n[MOH STANDARD MEDICAL KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
