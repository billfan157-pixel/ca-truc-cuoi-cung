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
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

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
    objs.append(H.cyl(f"{tag}_Fork", (x, y, r), (x, y, r * 2.1), 0.013, "inox_brushed", seg=10))
    objs.append(H.cyl(f"{tag}_Wheel", (x - 0.012, y, r), (x + 0.012, y, r), r, "rubber", seg=14))
    objs.append(H.cyl(f"{tag}_Hub", (x - 0.014, y, r), (x + 0.014, y, r), r * 0.42, "galv_conduit", seg=10))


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
    # =========================================================================
    waste = []
    bin_specs = [
        ("Yellow", -0.45, "yellow_hazard",       UV_WASTE_YELLOW),
        ("Green",  -0.15, "bio_green",           UV_WASTE_GREEN),
        ("Black",   0.15, "rubber",              UV_WASTE_BLACK),
        ("White",   0.45, "enamel_white_clinic", UV_WASTE_WHITE),
    ]
    # Compact stainless retainer tray underneath so the 4 bins sit neatly aligned
    waste.append(H.box("WasteBaseTray", (0, 0, 0.012), (1.24, 0.34, 0.024), "inox_brushed", bevel=0.005))
    for tag, bx, mat_kind, uv_lbl in bin_specs:
        waste.append(H.box(f"BinBody_{tag}", (bx, 0, 0.225), (0.26, 0.25, 0.40), mat_kind, bevel=0.014))
        waste.append(H.box(f"BinRim_{tag}", (bx, 0, 0.430), (0.278, 0.268, 0.026), mat_kind, bevel=0.007))
        waste.append(H.box(f"BinLid_{tag}", (bx, 0.004, 0.456), (0.266, 0.256, 0.032), mat_kind, bevel=0.012))
        # Foot pedal at front base
        waste.append(H.box(f"BinPedal_{tag}", (bx, -0.145, 0.044), (0.095, 0.056, 0.018), "galv_conduit", bevel=0.004))
        # Front classification label
        waste.append(pq(f"BinLbl_{tag}", bx, -0.128, 0.255, 0.21, 0.24, uv_lbl, "-Y"))

    # =========================================================================
    # 3. VerticalAutoclave — Nồi hấp tiệt trùng hơi nước đứng inox
    # =========================================================================
    auto = []
    # 3-leg powder-coated steel stand ring
    auto.append(H.cyl("AutoBaseRing", (0, 0, 0.04), (0, 0, 0.14), 0.235, "hospital_enamel_mint", seg=24))
    for k in range(3):
        ang = k * (math.tau / 3.0) + 0.5
        lx, ly = math.cos(ang) * 0.21, math.sin(ang) * 0.21
        auto.append(H.cyl(f"AutoFoot_{k}", (lx, ly, 0.0), (lx, ly, 0.055), 0.026, "rubber", seg=10))
    # Main cylindrical stainless pressure vessel
    auto.append(H.cyl("AutoVessel", (0, 0, 0.14), (0, 0, 0.78), 0.225, "inox_brushed", seg=28))
    auto.append(H.cyl("AutoFlange", (0, 0, 0.765), (0, 0, 0.805), 0.248, "satin_inox", seg=28))
    # Heavy domed pressure lid
    auto.append(H.sphere("AutoDome", (0, 0, 0.805), (0.45, 0.45, 0.19), "inox_brushed", seg=24, rings=12))
    # 6 clamping star-wheel hand knobs around lid rim!
    for k in range(6):
        ang = k * (math.tau / 6.0)
        kx, ky = math.cos(ang) * 0.232, math.sin(ang) * 0.232
        auto.append(H.cyl(f"AutoBolt_{k}", (kx, ky, 0.76), (kx, ky, 0.855), 0.010, "satin_inox", seg=8))
        auto.append(H.cyl(f"AutoKnob_{k}", (kx, ky, 0.845), (kx, ky, 0.875), 0.032, "rubber", seg=6))
    # Brass safety & steam release valves + angled analog MPa pressure gauge on top
    auto.append(H.cyl("AutoGaugeStem", (0.06, -0.08, 0.87), (0.06, -0.08, 0.94), 0.011, "brass", seg=10))
    auto.append(H.cyl("AutoGaugeBody", (0.06, -0.105, 0.955), (0.06, -0.055, 0.955), 0.048, "satin_inox", seg=18))
    auto.append(pq("AutoGaugeFace", 0.06, -0.108, 0.955, 0.084, 0.084, UV_MPa_DIAL, "-Y"))
    auto.append(H.cyl("AutoValve", (-0.09, -0.04, 0.87), (-0.09, -0.04, 0.955), 0.015, "brass", seg=10))
    auto.append(H.cyl("AutoValveT", (-0.13, -0.04, 0.955), (-0.05, -0.04, 0.955), 0.008, "enamel_red", seg=8))
    # Front lower electrical control box + instruction nameplate
    auto.append(H.box("AutoCtrlBox", (0, -0.238, 0.28), (0.19, 0.072, 0.16), "hospital_enamel_mint", bevel=0.006))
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
    sugg = []
    sugg.append(H.box("SuggBack", (0, -0.012, 0), (0.36, 0.024, 0.46), "wood_worn_desk", bevel=0.006))
    sugg.append(H.box("SuggBody", (0, -0.082, -0.02), (0.34, 0.14, 0.40), "enamel_white_clinic", bevel=0.008))
    # Sloped top cap with letter deposit slot
    sugg.append(H.box("SuggRoof", (0, -0.086, 0.20), (0.36, 0.165, 0.036), "wood_worn_desk", bevel=0.007))
    sugg.append(H.box("SuggSlot", (0, -0.092, 0.220), (0.16, 0.016, 0.008), "rubber", bevel=0.002))
    # Crisp navy-gold Vietnamese faceplate + brass padlock hasp
    sugg.append(pq("SuggFacePlate", 0, -0.155, -0.015, 0.30, 0.35, UV_SUGGESTION, "-Y"))
    sugg.append(H.box("SuggPadlock", (0.135, -0.158, -0.12), (0.028, 0.022, 0.038), "brass", bevel=0.004))

    # =========================================================================
    # 7. DryHeatSterilizer — Tủ sấy dụng cụ y tế để bàn (540 x 440 x 620 mm)
    # =========================================================================
    oven = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            oven.append(H.cyl(f"OvenFoot_{sx}_{sy}", (sx * 0.22, sy * 0.17, 0.0), (sx * 0.22, sy * 0.17, 0.028), 0.022, "rubber", seg=10))
    oven.append(H.box("OvenShell", (0, 0, 0.328), (0.54, 0.44, 0.60), "enamel_white_clinic", bevel=0.010))
    oven.append(H.box("OvenDoor", (0, -0.226, 0.388), (0.48, 0.034, 0.42), "hospital_enamel_mint", bevel=0.008))
    # Chrome cam-lever door handle + hinges
    oven.append(H.box("OvenLatchBase", (0.205, -0.248, 0.388), (0.036, 0.024, 0.075), "satin_inox", bevel=0.004))
    oven.append(H.cyl("OvenLatchLever", (0.205, -0.264, 0.388), (0.205, -0.264, 0.48), 0.009, "satin_inox", seg=10))
    for hz in (0.24, 0.53):
        oven.append(H.cyl(f"OvenHinge_{hz:.2f}", (-0.242, -0.232, hz - 0.025), (-0.242, -0.232, hz + 0.025), 0.010, "satin_inox", seg=10))
    # Lower control fascia with dials + top exhaust vent
    oven.append(H.box("OvenFascia", (0, -0.224, 0.095), (0.48, 0.018, 0.13), "rubber", bevel=0.004))
    oven.append(pq("OvenFasciaLbl", 0, -0.235, 0.095, 0.44, 0.115, UV_STERIL_PANEL, "-Y"))
    for kx in (-0.115, 0.115):
        oven.append(H.cyl(f"OvenDial_{kx:+.2f}", (kx, -0.236, 0.095), (kx, -0.258, 0.095), 0.022, "rubber", seg=12))
    oven.append(H.cyl("OvenVent", (0, 0.04, 0.628), (0, 0.04, 0.672), 0.042, "satin_inox", seg=16))
    oven.append(pq("OvenCalib", -0.15, -0.245, 0.52, 0.11, 0.075, UV_CALIBRATION, "-Y"))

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
