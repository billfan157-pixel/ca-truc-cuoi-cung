"""Project An Sinh — Authentic Vietnamese 2005 Hospital Identity Kits (Blender 4.5 Cycles PBR, DEC-WORLD-13).

Builds & Cycles-bakes 3 dedicated hero kits (24 richly detailed sub-assets, paired B 2005 operational
<-> R 2012 abandoned 2048x2048 PBR atlases, 100% original procedural & AR03 compliant):

  1. CTCC_REAL_VN2005WardLife       -> CAMPUS2_RealVN2005Ward (2048x2048, 8 sub-assets):
       MosquitoNetBedCanopy, SedgeMatAndBlanketSet, VietnameseThermosAndTiffin,
       PlasticStoolStackVN, FoldingCaregiverCot, WallOscillatingFanVN,
       CeilingFanRegulatorBox, BalconyClotheslineLaundry
  2. CTCC_REAL_VN2005ClinicalOffice -> CAMPUS2_RealVN2005Office (2048x2048, 8 sub-assets):
       DesktopCRTComputer2005, WallMountedCRTTV2005, DoctorDeskGlassMatAndTea,
       StainlessDoctorStool, VietnameseWoodMedicineCabinet, WaterFilterStand20L,
       WallRedBlocCalendar2005, CeramicTeaSetGuestTable
  3. CTCC_REAL_VN2005ArchSignage    -> CAMPUS2_RealVN2005Arch (2048x2048, 8 sub-assets):
       RedSloganBannerLuongY, RedSloganBannerSucKhoe, TwelveMedicalEthicsBoard,
       HospitalFeeTable2005Board, HealthEducationPosterPair, WhitewashedTreeTrunkCollar,
       ParkingTicketBoothAndBikes, AntiHeatRoofCanopyTruss

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_vn2005_hospital_kits.py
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
import loc01_lib as L  # noqa: E402


# --------------------------------------------------------------------------------------
# Custom Authentic Vietnamese 2005 Material Shaders (registered into H.KINDS)
# --------------------------------------------------------------------------------------

def _k_vn_tulle_net(b, A, P, gv, rnd, edge, cav):
    """Sheer white cotton tulle mosquito-net weave (màn tuyn trắng bệnh viện VN 2005)."""
    mesh_u = b.wave(P, 110.0, "BANDS", "X", distortion=0.6, detail=1.0)
    mesh_v = b.wave(P, 110.0, "BANDS", "Z", distortion=0.6, detail=1.0)
    fold = b.noise(P, 9.0, 4, 0.58)
    col_b = b.mix(H.srgb(0.86, 0.89, 0.88), H.srgb(0.95, 0.96, 0.94), b.mapr(fold, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.62, 0.60, 0.50), H.srgb(0.72, 0.70, 0.59), b.mapr(fold, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.32, 0.34, 0.32), b.math("MULTIPLY", cav, b.mixf(0.18, 0.44, A)))
    h = b.math("ADD", b.math("MULTIPLY", mesh_u, 0.35), b.math("MULTIPLY", mesh_v, 0.35))
    return base, b.mixf(0.86, 0.93, A), 0.0, h, 0.16


def _k_vn_striped_cloth(b, A, P, gv, rnd, edge, cav):
    """Classic Vietnamese hospital blue-and-white vertical striped cotton textile (vải sọc xanh-trắng)."""
    px = b.sep(P)[0]
    stripe = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 130.0)), -0.15, 0.15)
    fold = b.noise(P, 10.0, 4, 0.58)
    blue_b = H.srgb(0.34, 0.54, 0.74)
    wht_b = H.srgb(0.86, 0.88, 0.86)
    blue_r = H.srgb(0.24, 0.36, 0.46)
    wht_r = H.srgb(0.62, 0.61, 0.54)
    col_b = b.mix(wht_b, blue_b, stripe)
    col_r = b.mix(wht_r, blue_r, stripe)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.20, 0.24), b.math("MULTIPLY", cav, b.mixf(0.24, 0.48, A)))
    return base, b.mixf(0.84, 0.92, A), 0.0, fold, 0.20


def _k_vn_plastic_red(b, A, P, gv, rnd, edge, cav):
    """Iconic Vietnamese injection-molded red plastic stool & washbasin resin."""
    scuff = b.noise(P, 24.0, 3, 0.55)
    col_b = b.mix(H.srgb(0.68, 0.11, 0.11), H.srgb(0.78, 0.15, 0.14), b.mapr(scuff, 0.25, 0.75))
    col_r = b.mix(H.srgb(0.48, 0.12, 0.11), H.srgb(0.56, 0.16, 0.14), b.mapr(scuff, 0.25, 0.75))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.22, 0.05, 0.05), b.math("MULTIPLY", cav, 0.40))
    return base, b.mixf(0.28, 0.52, A), 0.0, scuff, 0.06


def _k_vn_crt_beige(b, A, P, gv, rnd, edge, cav):
    """Classic 1998-2005 yellowed ivory-beige ABS computer CRT monitor & tower casing."""
    yellow = b.mapr(b.noise(P, 5.5, 4, 0.60), 0.30, 0.80)
    col_b = b.mix(H.srgb(0.76, 0.74, 0.65), H.srgb(0.82, 0.79, 0.69), yellow)
    col_r = b.mix(H.srgb(0.60, 0.56, 0.44), H.srgb(0.68, 0.63, 0.49), yellow)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.24, 0.23, 0.19), b.math("MULTIPLY", cav, b.mixf(0.24, 0.48, A)))
    return base, b.mixf(0.40, 0.58, A), 0.0, b.noise(P, 95.0, 3), 0.06


def _k_vn_whitewash_lime(b, A, P, gv, rnd, edge, cav):
    """Vietnamese agricultural lime whitewash on hospital courtyard tree trunks (gốc cây quét vôi trắng)."""
    pz = b.sep(P)[2]
    bark = b.wave(b.vmath("MULTIPLY", P, (3.2, 3.2, 0.6)), 14.0, "BANDS", "X", distortion=3.6, detail=4.0)
    splash = b.math("MULTIPLY", b.mapr(pz, 0.24, 0.0), b.mapr(b.noise(P, 8.0, 4), 0.35, 0.82))
    peel = b.mapr(b.noise(P, 6.2, 4, 0.64), 0.58, 0.82)
    col_b = b.mix(H.srgb(0.82, 0.83, 0.79), H.srgb(0.91, 0.91, 0.88), b.mapr(bark, 0.25, 0.78))
    col_b = b.mix(col_b, H.srgb(0.44, 0.41, 0.33), b.math("MULTIPLY", splash, 0.55))
    col_r = b.mix(H.srgb(0.62, 0.64, 0.58), H.srgb(0.32, 0.34, 0.26), b.math("MULTIPLY", peel, 0.58))
    col_r = b.mix(col_r, H.srgb(0.22, 0.28, 0.18), b.math("MULTIPLY", splash, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.24, 0.24, 0.20), b.math("MULTIPLY", cav, b.mixf(0.24, 0.48, A)))
    return base, b.mixf(0.82, 0.90, A), 0.0, bark, 0.34


def _k_vn_wicker_rattan(b, A, P, gv, rnd, edge, cav):
    """Woven Vietnamese honey-brown rattan basket (giỏ mây ủ ấm tích trà)."""
    px, py, pz = b.sep(P)
    weave = b.math("MULTIPLY",
                   b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 110.0)), -0.8, 0.9),
                   b.mapr(b.math("SINE", b.math("MULTIPLY", b.math("ADD", px, py), 65.0)), -0.7, 0.9))
    col_b = b.mix(H.srgb(0.46, 0.30, 0.14), H.srgb(0.66, 0.46, 0.22), weave)
    col_r = b.mix(H.srgb(0.32, 0.21, 0.11), H.srgb(0.46, 0.32, 0.17), weave)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.14, 0.09, 0.04), b.math("MULTIPLY", cav, 0.48))
    return base, b.mixf(0.62, 0.78, A), 0.0, weave, 0.34


def _k_vn_ceramic_floral(b, A, P, gv, rnd, edge, cav):
    """Glossy white Vietnamese porcelain with cobalt-blue decorative band (ấm chén sứ hoa lam)."""
    pz = b.sep(P)[2]
    band = b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 75.0)), 0.55, 0.95)
    col_b = b.mix(H.srgb(0.88, 0.90, 0.90), H.srgb(0.14, 0.28, 0.58), band)
    col_r = b.mix(H.srgb(0.68, 0.70, 0.66), H.srgb(0.12, 0.22, 0.44), band)
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.12, 0.28, A), 0.0, b.noise(P, 60.0, 2), 0.04


def _k_vn_roof_tin_green(b, A, P, gv, rnd, edge, cav):
    """Authentic Vietnamese anti-heat corrugated steel roofing sheet (tôn sóng chống nóng xanh ngọc)."""
    px = b.sep(P)[0]
    rib = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 42.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(L._streak_coord(b, P, 3.2, 3.2, 0.5), 3.4, 4, 0.65), 0.48, 0.78)
    col_b = b.mix(H.srgb(0.14, 0.38, 0.32), H.srgb(0.20, 0.48, 0.41), rib)
    col_r = b.mix(H.srgb(0.14, 0.28, 0.24), H.srgb(0.36, 0.18, 0.10), b.math("MULTIPLY", rust, 0.72))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.08, 0.12, 0.11), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.32, 0.56, A), b.mixf(0.48, 0.26, A), rib, 0.36


def _k_vn_enamel_blue(b, A, P, gv, rnd, edge, cav):
    """Authentic Vietnamese public hospital enamel-blue painted steel (xanh dương công sở 2005)."""
    scuff = b.mapr(b.noise(P, 9.0, 4, 0.64), 0.52, 0.80)
    col_b = H.srgb(0.08, 0.26, 0.54)
    col_r = b.mix(H.srgb(0.07, 0.20, 0.40), H.srgb(0.32, 0.20, 0.11), b.math("MULTIPLY", scuff, 0.48))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.04, 0.10, 0.20), b.math("MULTIPLY", cav, 0.42))
    return base, b.mixf(0.26, 0.48, A), 0.18, b.noise(P, 70.0, 3), 0.08


def _k_vn_citrus_orange(b, A, P, gv, rnd, edge, cav):
    """Fresh Vietnamese green-orange fruit (cam sành thăm bệnh nhân)."""
    dimple = b.noise(P, 150.0, 3, 0.60)
    col_b = H.srgb(0.76, 0.46, 0.10)
    col_r = H.srgb(0.42, 0.26, 0.09)
    return b.mix(col_b, col_r, A), b.mixf(0.38, 0.62, A), 0.0, dimple, 0.16


H.KINDS.update({
    "vn_tulle_net":       _k_vn_tulle_net,
    "vn_striped_cloth":   _k_vn_striped_cloth,
    "vn_plastic_red":     _k_vn_plastic_red,
    "vn_crt_beige":       _k_vn_crt_beige,
    "vn_whitewash_lime":  _k_vn_whitewash_lime,
    "vn_wicker_rattan":   _k_vn_wicker_rattan,
    "vn_ceramic_floral":  _k_vn_ceramic_floral,
    "vn_roof_tin_green":  _k_vn_roof_tin_green,
    "vn_enamel_blue":     _k_vn_enamel_blue,
    "vn_citrus_orange":   _k_vn_citrus_orange,
})


def cell4(col: int, row: int, pad: float = 0.012):
    return ((col + pad) / 4.0, (3.0 - row + pad) / 4.0, (col + 1.0 - pad) / 4.0, (4.0 - row - pad) / 4.0)


def subrect(rect, u0: float, v0: float, u1: float, v1: float):
    ru0, rv0, ru1, rv1 = rect
    du, dv = ru1 - ru0, rv1 - rv0
    return (ru0 + u0 * du, rv0 + v0 * dv, ru0 + u1 * du, rv0 + v1 * dv)


ATLAS = "print:labels_vn2005_hospital_atlas"
UV_THERMOS_WRAP = cell4(0, 0)
UV_SEDGE_MAT    = cell4(1, 0)
UV_STRIPED      = cell4(2, 0)
UV_DESK_PHONE   = cell4(3, 0)
UV_CRT_SCREEN   = cell4(0, 1)
UV_TV_SCREEN    = cell4(1, 1)
UV_FAN_REG      = cell4(2, 1)
UV_MILK_AND_BK  = cell4(3, 1)
UV_MILK_LABEL   = subrect(UV_MILK_AND_BK, 0.02, 0.52, 0.98, 0.98)
UV_EXAM_BOOK    = subrect(UV_MILK_AND_BK, 0.02, 0.02, 0.98, 0.48)
UV_SIGN_CASHIER = cell4(0, 2)
UV_SIGN_PHARM   = cell4(1, 2)
UV_VN_FLAG      = cell4(2, 2)
UV_BENCH_TEXT   = cell4(3, 2)


def pq(name: str, cx: float, cy: float, cz: float, w: float, h: float, uv, normal: str = "-Y", img: str = ATLAS):
    if normal == "-Y":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Y", img, uv_rect=uv, facing=-1)
    if normal == "+Y":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Y", img, uv_rect=uv, facing=1)
    if normal == "+Z":
        return H.print_quad(name, (cx, cy, cz), (w, h), "Z", img, uv_rect=uv, facing=1)
    if normal == "+X":
        return H.print_quad(name, (cx, cy, cz), (w, h), "X", img, uv_rect=uv, facing=1)
    return H.print_quad(name, (cx, cy, cz), (w, h), "X", img, uv_rect=uv, facing=-1)


# ======================================================================================
# KIT 1: CTCC_REAL_VN2005WardLife (8 Authentic 2005 VN Ward & Patient-Care Sub-Assets)
# ======================================================================================

def build_vn2005_ward_life_kit():
    # 1. MosquitoNetBedCanopy — Iconic 4-post stainless mosquito-net frame & tied-back white tulle canopy!
    #    Pivot: Floor center (0,0,0), spans X in [-0.47..+0.47], Y in [-1.02..+1.02] (matches WardBed exactly!)
    mn = []
    px, py, z0, z1 = 0.465, 1.015, 0.48, 2.02
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            x, y = sx * px, sy * py
            # Vertical stainless mosquito-net corner post clamped onto bed frame corners
            mn.append(H.cyl(f"NetPost_{sx:+.0f}_{sy:+.0f}", (x, y, z0), (x, y, z1), 0.011, "inox_brushed", seg=10))
            mn.append(H.cyl(f"NetClamp_{sx:+.0f}_{sy:+.0f}", (x, y, z0 + 0.06), (x, y, z0 + 0.14), 0.018, "inox_brushed", seg=10))
            mn.append(H.sphere(f"NetCap_{sx:+.0f}_{sy:+.0f}", (x, y, z1 + 0.01), (0.028, 0.028, 0.028), "plastic_ivory", seg=10, rings=8))
            # Sculpted tied-back white tulle corner swag draping from top rod down to bed rail & cinched at z=1.24
            cinch_x = x * 0.90
            cinch_y = y * 0.91
            mn.append(H.cyl(f"TulleUpper_{sx:+.0f}_{sy:+.0f}", (x * 0.88, y * 0.92, z1 - 0.04), (cinch_x, cinch_y, 1.24),
                            0.088, "vn_tulle_net", seg=12, r2=0.042))
            mn.append(H.cyl(f"TulleLower_{sx:+.0f}_{sy:+.0f}", (cinch_x, cinch_y, 1.24), (x * 0.88, y * 0.92, 0.72),
                            0.042, "vn_tulle_net", seg=12, r2=0.095))
            # Pale-blue cotton tie ribbon holding the gathered tulle net neatly at corner post
            mn.append(H.cyl(f"NetTie_{sx:+.0f}_{sy:+.0f}", (cinch_x, cinch_y, 1.215), (cinch_x, cinch_y, 1.265),
                            0.048, "linen_hospital", seg=12))
    # Rectangular stainless top frame bars
    for sx in (-1.0, 1.0):
        mn.append(H.cyl(f"NetLongBar_{sx:+.0f}", (sx * px, -py, z1), (sx * px, py, z1), 0.009, "inox_brushed", seg=8))
    for sy in (-1.0, 1.0):
        mn.append(H.cyl(f"NetCrossBar_{sy:+.0f}", (-px, sy * py, z1), (px, sy * py, z1), 0.009, "inox_brushed", seg=8))
    # Soft white tulle canopy roof & draped side valances along top perimeter
    mn.append(H.box("TulleTopRoof", (0, 0, z1 - 0.015), (px * 1.96, py * 1.96, 0.024), "vn_tulle_net", bevel=0.008))
    for sx in (-1.0, 1.0):
        mn.append(H.box(f"TulleSideValance_{sx:+.0f}", (sx * (px - 0.015), 0, z1 - 0.14), (0.024, py * 1.94, 0.25), "vn_tulle_net", bevel=0.008))
    for sy in (-1.0, 1.0):
        mn.append(H.box(f"TulleEndValance_{sy:+.0f}", (0, sy * (py - 0.015), z1 - 0.16), (px * 1.94, 0.024, 0.29), "vn_tulle_net", bevel=0.008))

    # 2. SedgeMatAndBlanketSet — Woven Vietnamese sedge mat w/ red cloth border + striped pillow + folded quilt!
    #    Pivot: Z=0 rests directly atop mattress surface (Unity Y=0.66m), head at +Y, foot at -Y
    sm = []
    sm.append(H.box("SedgeMatCore", (0, 0, 0.008), (0.83, 1.84, 0.014), "laminate_oak", bevel=0.004))
    sm.append(pq("SedgeMatTop", 0, 0, 0.0165, 0.82, 1.82, UV_SEDGE_MAT, "+Z"))
    # Blue-and-white striped Vietnamese hospital pillow at head (+Y)
    sm.append(H.box("VNStripedPillow", (0, 0.68, 0.072), (0.50, 0.30, 0.115), "vn_striped_cloth", bevel=0.036, seg=3))
    # Folded thick Vietnamese cotton blanket neatly stacked at foot (-Y)
    sm.append(H.box("VNQuiltFoldBot", (0, -0.66, 0.048), (0.74, 0.42, 0.068), "linen_hospital", bevel=0.024, seg=2))
    sm.append(H.box("VNQuiltFoldTop", (0, -0.64, 0.106), (0.70, 0.38, 0.058), "vn_striped_cloth", bevel=0.022, seg=2))

    # 3. VietnameseThermosAndTiffin — Legendary 2005 bedside care set (Tabletop pivot Z=0)
    tt = []
    # 2L Metal-cased floral thermos (Phích nước nóng vỏ sắt hoa văn nắp đỏ)
    tx, ty = -0.15, 0.02
    tt.append(H.cyl("ThermosBase", (tx, ty, 0.0), (tx, ty, 0.022), 0.068, "inox_brushed", seg=18))
    tt.append(H.cyl("ThermosBody", (tx, ty, 0.022), (tx, ty, 0.285), 0.067, "enamel_red", seg=20))
    # 4 wrap print panels around thermos cylinder so floral motif reads cleanly from every side!
    for ang_deg in (0, 90, 180, 270):
        rad = math.radians(ang_deg)
        fx = tx + math.sin(rad) * 0.0685
        fy = ty - math.cos(rad) * 0.0685
        if ang_deg == 0:
            tt.append(pq("ThermosWrapS", fx, fy, 0.154, 0.095, 0.22, UV_THERMOS_WRAP, "-Y"))
        elif ang_deg == 180:
            tt.append(pq("ThermosWrapN", fx, fy, 0.154, 0.095, 0.22, UV_THERMOS_WRAP, "+Y"))
        elif ang_deg == 90:
            tt.append(pq("ThermosWrapE", fx, fy, 0.154, 0.095, 0.22, UV_THERMOS_WRAP, "+X"))
        else:
            tt.append(pq("ThermosWrapW", fx, fy, 0.154, 0.095, 0.22, UV_THERMOS_WRAP, "-X"))
    tt.append(H.cyl("ThermosShoulder", (tx, ty, 0.285), (tx, ty, 0.328), 0.067, "inox_brushed", seg=18, r2=0.044))
    tt.append(H.cyl("ThermosCupLid", (tx, ty, 0.324), (tx, ty, 0.374), 0.046, "vn_plastic_red", seg=18, r2=0.042))
    tt.append(H.pipe("ThermosHandle", [
        (tx + 0.065, ty, 0.275), (tx + 0.115, ty, 0.260), (tx + 0.118, ty, 0.110), (tx + 0.065, ty, 0.095)
    ], 0.009, "vn_plastic_red", res=3))

    # 3-Tier Stainless Steel Food Tiffin Carrier (Cặp lồng cơm inox 3 tầng có quai)
    cx, cy = 0.03, 0.06
    for tier in range(3):
        zt = 0.004 + tier * 0.064
        tt.append(H.cyl(f"TiffinTier_{tier}", (cx, cy, zt), (cx, cy, zt + 0.060), 0.068, "inox_brushed", seg=18))
        tt.append(H.cyl(f"TiffinRim_{tier}", (cx, cy, zt + 0.056), (cx, cy, zt + 0.063), 0.071, "inox_brushed", seg=18))
    tt.append(H.cyl("TiffinLid", (cx, cy, 0.194), (cx, cy, 0.214), 0.071, "inox_brushed", seg=18, r2=0.064))
    for sx in (-0.074, 0.074):
        tt.append(H.box(f"TiffinStrap_{sx:+.3f}", (cx + sx, cy, 0.115), (0.010, 0.018, 0.225), "inox_brushed", bevel=0.002))
    tt.append(H.pipe("TiffinBail", [
        (cx - 0.074, cy, 0.225), (cx - 0.055, cy, 0.268), (cx + 0.055, cy, 0.268), (cx + 0.074, cy, 0.225)
    ], 0.007, "plastic_blue", res=3))

    # Blue Plastic Care Basket w/ Condensed Milk Tin, Oranges & Mug (Rổ nhựa nan xanh chăm bệnh)
    bx, by = 0.16, -0.08
    tt.append(H.box("BasketFloor", (bx, by, 0.008), (0.22, 0.17, 0.014), "plastic_blue", bevel=0.004))
    for sx in (-0.105, 0.105):
        tt.append(H.box(f"BasketSideX_{sx:+.3f}", (bx + sx, by, 0.054), (0.012, 0.17, 0.095), "plastic_blue", bevel=0.004))
    for sy in (-0.080, 0.080):
        tt.append(H.box(f"BasketSideY_{sy:+.3f}", (bx, by + sy, 0.054), (0.22, 0.012, 0.095), "plastic_blue", bevel=0.004))
    # Condensed milk tin + 2 oranges + porcelain mug inside basket
    tt.append(H.cyl("MilkCan", (bx - 0.048, by + 0.02, 0.015), (bx - 0.048, by + 0.02, 0.098), 0.036, "yellow_hazard", seg=16))
    tt.append(pq("MilkCanLbl", bx - 0.048, by - 0.018, 0.056, 0.056, 0.068, UV_MILK_LABEL, "-Y"))
    tt.append(H.sphere("OrangeA", (bx + 0.036, by + 0.028, 0.048), (0.064, 0.064, 0.060), "vn_citrus_orange", seg=12, rings=8))
    tt.append(H.sphere("OrangeB", (bx + 0.052, by - 0.028, 0.046), (0.060, 0.060, 0.056), "vn_citrus_orange", seg=12, rings=8))
    tt.append(H.cyl("CareMug", (bx - 0.044, by - 0.042, 0.015), (bx - 0.044, by - 0.042, 0.092), 0.032, "enamel_white_clinic", seg=14))

    # 4. PlasticStoolStackVN — Iconic Vietnamese 4-leg plastic stools (blue + stacked red/blue, Floor Z=0)
    ps = []
    def add_vn_stool(tag, ox, oy, oz, mat):
        ps.append(H.box(f"{tag}_Top", (ox, oy, oz + 0.44), (0.27, 0.27, 0.030), mat, bevel=0.010))
        ps.append(H.box(f"{tag}_Skirt", (ox, oy, oz + 0.405), (0.25, 0.25, 0.045), mat, bevel=0.006))
        for lx in (-1.0, 1.0):
            for ly in (-1.0, 1.0):
                ps.append(H.cyl(f"{tag}_Leg_{lx:+.0f}_{ly:+.0f}",
                                (ox + lx * 0.105, oy + ly * 0.105, oz + 0.42),
                                (ox + lx * 0.155, oy + ly * 0.155, oz + 0.005), 0.016, mat, seg=8))
        # Mid brace ring
        for sy in (-0.125, 0.125):
            ps.append(H.box(f"{tag}_BrX_{sy:+.2f}", (ox, oy + sy, oz + 0.17), (0.26, 0.018, 0.022), mat, bevel=0.003))
        for sx in (-0.125, 0.125):
            ps.append(H.box(f"{tag}_BrY_{sx:+.2f}", (ox + sx, oy, oz + 0.17), (0.018, 0.26, 0.022), mat, bevel=0.003))
    add_vn_stool("StoolSolo", -0.18, 0.0, 0.0, "plastic_blue")
    add_vn_stool("StoolStack0", 0.18, 0.03, 0.0, "vn_plastic_red")
    add_vn_stool("StoolStack1", 0.18, 0.03, 0.12, "plastic_blue")

    # 5. FoldingCaregiverCot — Folded steel/striped-canvas caregiver cot + rolled sedge mat + red washbasin (Floor Z=0, back Y=0)
    fc = []
    # Upright folded steel tubular folding bed leaning slightly against wall
    tilt = math.radians(-8.0)
    fc.append(H.box("CotCanvas", (-0.16, -0.10, 0.54), (0.62, 0.065, 0.96), "vn_striped_cloth", bevel=0.014, rot=(tilt, 0, 0)))
    for sx in (-0.47, 0.15):
        fc.append(H.cyl(f"CotRail_{sx:+.2f}", (sx, -0.16, 0.04), (sx, -0.04, 1.04), 0.014, "inox_brushed", seg=10))
    for sz in (0.14, 0.52, 0.96):
        fc.append(H.cyl(f"CotCross_{sz:.2f}", (-0.47, -0.14 + sz * 0.10, sz), (0.15, -0.14 + sz * 0.10, sz), 0.012, "inox_brushed", seg=8))
    # Rolled red-bordered sedge mat leaning beside cot
    fc.append(H.cyl("RolledMat", (0.26, -0.12, 0.01), (0.24, -0.06, 0.88), 0.062, "laminate_oak", seg=16))
    for rz in (0.22, 0.64):
        fc.append(H.cyl(f"MatTie_{rz:.2f}", (0.255 - rz * 0.02, -0.105 + rz * 0.06, rz),
                        (0.253 - rz * 0.02, -0.10 + rz * 0.06, rz + 0.025), 0.066, "vn_plastic_red", seg=16))
    # Red plastic laundry washbasin on floor beside cot
    basin_prof = [(0.0, 0.0), (0.135, 0.0), (0.185, 0.132), (0.196, 0.138), (0.196, 0.125), (0.175, 0.125), (0.128, 0.012), (0.0, 0.012)]
    fc.append(H.lathe("LaundryBasin", basin_prof, (0.44, -0.24, 0.0), "vn_plastic_red", seg=22))
    fc.append(H.box("BasinTowel", (0.44, -0.24, 0.065), (0.22, 0.18, 0.055), "linen_hospital", bevel=0.018))

    # 6. WallOscillatingFanVN — Classic Vietnamese 2-pull-cord oscillating wall fan (Wall back Y=0, front -Y)
    wf = []
    # Ivory plastic contoured wall mounting housing + rotary dial
    wf.append(H.box("FanWallPlate", (0, -0.032, -0.14), (0.135, 0.064, 0.21), "enamel_white_clinic", bevel=0.012))
    wf.append(H.cyl("FanDial", (0, -0.066, -0.16), (0, -0.082, -0.16), 0.024, "vn_enamel_blue", seg=14))
    # Two iconic dangling pull cords (left = speed, right = oscillation) with plastic pulls!
    for cx, cmat, clen in ((-0.036, "plastic_ivory", 0.34), (0.036, "vn_enamel_blue", 0.30)):
        wf.append(H.cyl(f"PullCord_{cx:+.3f}", (cx, -0.048, -0.23), (cx, -0.048, -0.23 - clen), 0.0028, "plastic_ivory", seg=6))
        wf.append(H.cyl(f"PullBead_{cx:+.3f}", (cx, -0.048, -0.23 - clen), (cx, -0.048, -0.265 - clen), 0.011, cmat, seg=10))
    # Curved arm & rear motor housing tilted down -14 deg toward ward beds
    wf.append(H.cyl("FanNeck", (0, -0.05, -0.07), (0, -0.14, 0.05), 0.022, "enamel_white_clinic", seg=12))
    wf.append(H.cyl("FanMotor", (0, -0.09, 0.08), (0, -0.25, 0.04), 0.058, "enamel_white_clinic", seg=16, r2=0.050))
    wf.append(H.cyl("FanOscKnob", (0, -0.11, 0.135), (0, -0.11, 0.165), 0.012, "vn_enamel_blue", seg=10))
    # Circular safety wire grille (Ø0.44m) + 3 swept blue blades!
    tilt_f = math.radians(-14.0)
    cage_c = (0.0, -0.285, 0.032)
    for ring_r, ring_y in ((0.22, 0.0), (0.16, -0.024), (0.10, -0.038), (0.21, 0.042)):
        pts = []
        for s in range(21):
            a = s / 20.0 * math.tau
            pts.append((cage_c[0] + math.cos(a) * ring_r, cage_c[1] + ring_y, cage_c[2] + math.sin(a) * ring_r))
        wf.append(H.pipe(f"FanRing_{ring_r:.2f}_{ring_y:+.2f}", pts, 0.0038, "enamel_white_clinic", res=2))
    for k in range(8):
        a = k / 8.0 * math.tau
        wf.append(H.cyl(f"FanSpoke_{k}", (cage_c[0], cage_c[1] - 0.042, cage_c[2]),
                        (cage_c[0] + math.cos(a) * 0.22, cage_c[1], cage_c[2] + math.sin(a) * 0.22), 0.0028, "enamel_white_clinic", seg=6))
    wf.append(H.cyl("FanCenterBadge", (cage_c[0], cage_c[1] - 0.036, cage_c[2]), (cage_c[0], cage_c[1] - 0.052, cage_c[2]), 0.042, "vn_enamel_blue", seg=16))
    # 3 classic blue fan blades
    for k in range(3):
        a = math.radians(k * 120 + 25)
        bx = cage_c[0] + math.cos(a) * 0.105
        bz = cage_c[2] + math.sin(a) * 0.105
        wf.append(H.box(f"FanBlade_{k}", (bx, cage_c[1] - 0.008, bz), (0.16, 0.010, 0.095), "plastic_blue",
                        bevel=0.004, rot=(tilt_f, a, math.radians(18))))

    # 7. CeilingFanRegulatorBox — Classic Vietnamese 5-speed ceiling fan box + Bakelite switchboard (Wall back Y=0)
    fr = []
    # Left: White/ivory 5-speed ceiling fan regulator box with printed 0..5 dial & black rotary knob
    fr.append(H.box("FanRegBody", (-0.10, -0.032, 0.0), (0.115, 0.064, 0.165), "enamel_white_clinic", bevel=0.008))
    fr.append(pq("FanRegDial", -0.10, -0.066, 0.0, 0.098, 0.145, UV_FAN_REG, "-Y"))
    fr.append(H.cyl("FanRegKnob", (-0.10, -0.066, -0.015), (-0.10, -0.096, -0.015), 0.018, "plastic_black", seg=14))
    fr.append(H.box("FanRegPtr", (-0.10, -0.095, -0.002), (0.009, 0.014, 0.044), "plastic_black", bevel=0.002, rot=(0, math.radians(32), 0)))
    # Right: Classic wooden/Bakelite surface electrical switchboard w/ ceramic fuse & twin switches
    fr.append(H.box("SwitchPlank", (0.10, -0.016, 0.0), (0.21, 0.032, 0.165), "ext_ironwood_wet", bevel=0.005))
    fr.append(H.box("CeramicFuse", (0.04, -0.042, 0.035), (0.042, 0.036, 0.065), "enamel_white_clinic", bevel=0.005))
    for sx in (0.11, 0.16):
        fr.append(H.box(f"RockerBase_{sx:.2f}", (sx, -0.038, 0.035), (0.038, 0.022, 0.052), "plastic_ivory", bevel=0.003))
        fr.append(H.box(f"RockerKey_{sx:.2f}", (sx, -0.052, 0.035), (0.018, 0.012, 0.026), "enamel_white_clinic", bevel=0.002))
    fr.append(H.box("WallOutletVN", (0.10, -0.040, -0.042), (0.11, 0.024, 0.048), "plastic_ivory", bevel=0.004))
    # Surface PVC/galv vertical conduit rising up wall
    fr.append(H.cyl("RegConduit", (-0.02, -0.014, 0.082), (-0.02, -0.014, 1.05), 0.010, "enamel_white_clinic", seg=10))

    # 8. BalconyClotheslineLaundry — Iconic K-C inpatient balcony drying line w/ striped patient clothes & towels (Floor Z=0)
    cl = []
    # Two vertical steel clamp posts & sagging drying line across X = [-1.35..+1.35] at Z=1.52m
    for sx in (-1.35, 1.35):
        cl.append(H.cyl(f"LinePost_{sx:+.2f}", (sx, 0.0, 0.0), (sx, 0.0, 1.56), 0.014, "galv_conduit", seg=10))
    cl.append(H.pipe("ClothesWire", [
        (-1.35, 0.0, 1.52), (-0.65, 0.0, 1.44), (0.0, 0.0, 1.41), (0.65, 0.0, 1.44), (1.35, 0.0, 1.52)
    ], 0.004, "inox_brushed", res=4))
    # Hanging blue-and-white striped patient shirt, trousers & 3 cotton face towels!
    hangers = [
        (-0.88, 1.18, 0.44, 0.56, "vn_striped_cloth"),  # Patient striped pajama top
        (-0.34, 1.12, 0.34, 0.64, "vn_striped_cloth"),  # Patient striped pants
        (0.18,  1.22, 0.32, 0.44, "doctor_blouse"),     # White cotton towel
        (0.58,  1.23, 0.28, 0.40, "linen_hospital"),    # Pale teal wash towel
        (0.96,  1.25, 0.30, 0.42, "vn_striped_cloth"),  # Handkerchief / shirt
    ]
    for idx, (hx, hz, hw, hh, hmat) in enumerate(hangers):
        cl.append(H.box(f"HangCloth_{idx}", (hx, 0.0, hz), (hw, 0.022, hh), hmat, bevel=0.008, rot=(math.radians(4 if idx % 2 == 0 else -4), 0, 0)))
        for px_off in (-hw * 0.32, hw * 0.32):
            cl.append(H.box(f"Peg_{idx}_{px_off:+.2f}", (hx + px_off, 0.0, hz + hh * 0.5 + 0.012), (0.014, 0.022, 0.044),
                            "vn_plastic_red" if idx % 2 == 0 else "plastic_blue", bevel=0.002))
    # Plastic laundry bucket & washbasin sitting on balcony floor below
    cl.append(H.cyl("BalconyBucket", (-0.62, -0.14, 0.0), (-0.62, -0.14, 0.28), 0.12, "plastic_blue", seg=16, r2=0.145))
    cl.append(H.lathe("BalconyBasin", basin_prof, (0.48, -0.12, 0.0), "vn_plastic_red", seg=18))

    return {
        "MosquitoNetBedCanopy":      mn,
        "SedgeMatAndBlanketSet":     sm,
        "VietnameseThermosAndTiffin": tt,
        "PlasticStoolStackVN":       ps,
        "FoldingCaregiverCot":       fc,
        "WallOscillatingFanVN":      wf,
        "CeilingFanRegulatorBox":    fr,
        "BalconyClotheslineLaundry": cl,
    }


# ======================================================================================
# KIT 2: CTCC_REAL_VN2005ClinicalOffice (8 Authentic 2005 VN Clinical & Office Sub-Assets)
# ======================================================================================

def build_vn2005_clinical_office_kit():
    # 1. DesktopCRTComputer2005 — Iconic 2005 Beige 15" CRT Monitor + Mid-Tower PC + Keyboard + Ball Mouse (Tabletop Z=0)
    pc = []
    # Swivel monitor stand + boxy CRT front bezel + deep tapered rear CRT tube housing
    pc.append(H.cyl("CRTStandBase", (-0.12, 0.06, 0.0), (-0.12, 0.06, 0.028), 0.115, "vn_crt_beige", seg=18, r2=0.088))
    pc.append(H.cyl("CRTStandNeck", (-0.12, 0.06, 0.028), (-0.12, 0.06, 0.064), 0.056, "vn_crt_beige", seg=14))
    pc.append(H.box("CRTFront", (-0.12, -0.02, 0.245), (0.39, 0.16, 0.365), "vn_crt_beige", bevel=0.014))
    pc.append(H.box("CRTRearTube", (-0.12, 0.14, 0.255), (0.28, 0.22, 0.265), "vn_crt_beige", bevel=0.018))
    pc.append(H.box("CRTScreenRecess", (-0.12, -0.098, 0.258), (0.325, 0.012, 0.255), "plastic_black", bevel=0.004))
    pc.append(pq("CRTScreenUI", -0.12, -0.106, 0.258, 0.308, 0.238, UV_CRT_SCREEN, "-Y"))
    pc.append(H.box("CRTPowerLED", (0.02, -0.102, 0.095), (0.014, 0.008, 0.010), "oxygen_green", bevel=0.001))
    # Beige ATX mid-tower PC case to the right (+X)
    pc.append(H.box("PCTowerBody", (0.26, 0.06, 0.208), (0.19, 0.41, 0.415), "vn_crt_beige", bevel=0.010))
    pc.append(H.box("PCCDRom", (0.26, -0.147, 0.345), (0.155, 0.010, 0.044), "enamel_white_clinic", bevel=0.002))
    pc.append(H.box("PCFloppy35", (0.26, -0.147, 0.275), (0.115, 0.010, 0.028), "plastic_black", bevel=0.002))
    pc.append(H.cyl("PCPowerBtn", (0.26, -0.146, 0.195), (0.26, -0.156, 0.195), 0.014, "enamel_white_clinic", seg=12))
    # Classic beige mechanical keyboard + blue mouse pad + ball mouse in front
    pc.append(H.box("KeyboardBody", (-0.12, -0.22, 0.018), (0.44, 0.155, 0.032), "vn_crt_beige", bevel=0.006, rot=(math.radians(6), 0, 0)))
    pc.append(H.box("KeyBlockMain", (-0.18, -0.22, 0.035), (0.28, 0.11, 0.012), "enamel_white_clinic", bevel=0.003, rot=(math.radians(6), 0, 0)))
    pc.append(H.box("KeyBlockNum", (0.03, -0.22, 0.035), (0.088, 0.11, 0.012), "enamel_white_clinic", bevel=0.003, rot=(math.radians(6), 0, 0)))
    pc.append(H.box("MousePad", (0.19, -0.22, 0.004), (0.19, 0.17, 0.006), "vn_enamel_blue", bevel=0.002))
    pc.append(H.box("BallMouse", (0.19, -0.21, 0.020), (0.062, 0.105, 0.030), "vn_crt_beige", bevel=0.012))

    # 2. WallMountedCRTTV2005 — 21" Silver-Grey CRT TV on heavy L-bracket wall shelf (Wall back Y=0, front -Y)
    tv = []
    # Heavy welded angle-iron wall mount bracket
    for sx in (-0.24, 0.24):
        tv.append(H.box(f"TVBackStrut_{sx:+.2f}", (sx, -0.02, -0.16), (0.036, 0.036, 0.42), "b1_corroded_steel", bevel=0.003))
        tv.append(H.box(f"TVArm_{sx:+.2f}", (sx, -0.24, -0.06), (0.036, 0.46, 0.036), "b1_corroded_steel", bevel=0.003))
        tv.append(H.cyl(f"TVBrace_{sx:+.2f}", (sx, -0.03, -0.34), (sx, -0.38, -0.07), 0.014, "b1_corroded_steel", seg=8))
    tv.append(H.box("TVShelfPlate", (0, -0.25, -0.035), (0.58, 0.44, 0.022), "b1_corroded_steel", bevel=0.003))
    # 21" CRT TV housing tilted gently downward -10 deg for waiting patients!
    tv_tilt = math.radians(-10.0)
    tv.append(H.box("TVBodyFront", (0, -0.32, 0.21), (0.58, 0.22, 0.44), "ind_olive_machinery", bevel=0.018, rot=(tv_tilt, 0, 0)))
    tv.append(H.box("TVBodyRear", (0, -0.14, 0.24), (0.40, 0.24, 0.32), "plastic_black", bevel=0.018, rot=(tv_tilt, 0, 0)))
    tv.append(pq("TVScreenFace", 0, -0.432, 0.215, 0.43, 0.32, UV_TV_SCREEN, "-Y"))
    # Side speaker grilles & rabbit-ear indoor antenna
    for sx in (-0.25, 0.25):
        tv.append(H.box(f"TVSpk_{sx:+.2f}", (sx, -0.425, 0.21), (0.052, 0.012, 0.34), "plastic_black", bevel=0.002, rot=(tv_tilt, 0, 0)))
    tv.append(H.cyl("TVAntL", (-0.04, -0.22, 0.44), (-0.26, -0.20, 0.78), 0.005, "inox_brushed", seg=8))
    tv.append(H.cyl("TVAntR", (0.04, -0.22, 0.44), (0.26, -0.20, 0.78), 0.005, "inox_brushed", seg=8))

    # 3. DoctorDeskGlassMatAndTea — Glass desk pad w/ internal phone list + rattan teapot + stamps + BHYT booklets (Tabletop Z=0)
    dt = []
    # Desk glass sheet pressing internal hospital phone list
    dt.append(H.box("DeskGlassMat", (-0.12, -0.02, 0.006), (0.64, 0.40, 0.010), "saline_glass", bevel=0.003))
    dt.append(pq("DeskPhoneSheet", -0.12, -0.02, 0.0125, 0.42, 0.32, UV_DESK_PHONE, "+Z"))
    # Stack of pink 2005 BHYT Outpatient Exam Booklets + rubber stamp & red ink pad
    dt.append(H.box("ExamBookStack", (-0.34, 0.14, 0.022), (0.15, 0.21, 0.042), "paper", bevel=0.003))
    dt.append(pq("ExamBookTop", -0.34, 0.14, 0.0445, 0.145, 0.205, UV_EXAM_BOOK, "+Z"))
    dt.append(H.box("RedInkPad", (-0.14, 0.16, 0.012), (0.11, 0.072, 0.022), "enamel_red", bevel=0.004))
    dt.append(H.cyl("WoodStamp", (-0.04, 0.16, 0.0), (-0.04, 0.16, 0.076), 0.022, "ext_ironwood_wet", seg=12, r2=0.014))
    # Iconic Vietnamese rattan-basket insulated teapot (Ấm tích ủ trà giỏ mây) + 3 ceramic tea cups on tray!
    rx, ry = 0.30, 0.02
    dt.append(H.box("TeaTray", (rx, ry, 0.008), (0.32, 0.24, 0.014), "vn_enamel_blue", bevel=0.004))
    dt.append(H.cyl("RattanCozy", (rx - 0.065, ry + 0.01, 0.015), (rx - 0.065, ry + 0.01, 0.215), 0.088, "vn_wicker_rattan", seg=18, r2=0.076))
    dt.append(H.cyl("TeapotLidTop", (rx - 0.065, ry + 0.01, 0.215), (rx - 0.065, ry + 0.01, 0.238), 0.052, "vn_ceramic_floral", seg=16))
    dt.append(H.cyl("TeapotSpout", (rx - 0.13, ry + 0.01, 0.13), (rx - 0.175, ry + 0.01, 0.195), 0.012, "vn_ceramic_floral", seg=10))
    for cy_off in (-0.065, 0.0, 0.065):
        dt.append(H.cyl(f"TeaCup_{cy_off:+.2f}", (rx + 0.085, ry + cy_off, 0.015), (rx + 0.085, ry + cy_off, 0.062), 0.025, "vn_ceramic_floral", seg=14, r2=0.029))

    # 4. StainlessDoctorStool — Iconic round 4-leg stainless patient/doctor exam stool (Floor Z=0, H=0.50m)
    ss = []
    ss.append(H.cyl("StoolRim", (0, 0, 0.445), (0, 0, 0.468), 0.168, "inox_brushed", seg=22))
    ss.append(H.cyl("StoolCushion", (0, 0, 0.468), (0, 0, 0.512), 0.166, "vn_enamel_blue", seg=22, r2=0.158))
    for k in range(4):
        a = math.radians(k * 90 + 45)
        tx, ty = math.cos(a) * 0.125, math.sin(a) * 0.125
        bx, by = math.cos(a) * 0.185, math.sin(a) * 0.185
        ss.append(H.cyl(f"StoolLeg_{k}", (tx, ty, 0.452), (bx, by, 0.022), 0.013, "inox_brushed", seg=10))
        ss.append(H.cyl(f"StoolTip_{k}", (bx, by, 0.0), (bx, by, 0.026), 0.016, "rubber", seg=10))
    # Welded circular stainless footrest ring at Z=0.18m
    pts = [(math.cos(s / 20.0 * math.tau) * 0.158, math.sin(s / 20.0 * math.tau) * 0.158, 0.185) for s in range(21)]
    ss.append(H.pipe("StoolFootRing", pts, 0.009, "inox_brushed", res=2))

    # 5. VietnameseWoodMedicineCabinet — Classic glazed mint/white VN clinic medicine cabinet (Floor Z=0, front -Y)
    mc = []
    # 4 short cabinet legs (Z=0..0.12)
    for lx in (-0.41, 0.41):
        for ly in (-0.17, 0.17):
            mc.append(H.box(f"MedCabLeg_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.06), (0.045, 0.045, 0.12), "hospital_enamel_mint", bevel=0.004))
    # Lower closed locker cabinet (Z=0.12..0.82)
    mc.append(H.box("MedCabLower", (0, 0, 0.47), (0.88, 0.40, 0.70), "hospital_enamel_mint", bevel=0.008))
    for sx in (-0.21, 0.21):
        mc.append(H.box(f"MedLowDoor_{sx:+.2f}", (sx, -0.205, 0.47), (0.40, 0.020, 0.64), "enamel_white_clinic", bevel=0.005))
        mc.append(H.cyl(f"MedLowKnob_{sx:+.2f}", (sx * 0.18, -0.218, 0.66), (sx * 0.18, -0.236, 0.66), 0.012, "inox_brushed", seg=10))
    # Upper glazed showcase carcass (Z=0.82..1.68) with visible interior shelves & medical stock!
    mc.append(H.box("MedCabBack", (0, 0.185, 1.25), (0.88, 0.03, 0.86), "enamel_white_clinic", bevel=0.004))
    mc.append(H.box("MedCabTop", (0, 0, 1.665), (0.90, 0.42, 0.035), "hospital_enamel_mint", bevel=0.006))
    for sx in (-0.425, 0.425):
        mc.append(H.box(f"MedCabSide_{sx:+.3f}", (sx, 0, 1.25), (0.032, 0.40, 0.84), "hospital_enamel_mint", bevel=0.004))
    for sz in (1.08, 1.36):
        mc.append(H.box(f"MedShelf_{sz:.2f}", (0, 0.01, sz), (0.82, 0.34, 0.018), "saline_glass", bevel=0.002))
    # Front glass door frames (thin mint wood stiles + transparent glass panes so bottles/boxes read crisply!)
    for sx in (-0.405, -0.018, 0.018, 0.405):
        mc.append(H.box(f"MedGlassStile_{sx:+.3f}", (sx, -0.192, 1.25), (0.034, 0.024, 0.80), "enamel_white_clinic", bevel=0.003))
    for sz in (0.855, 1.635):
        mc.append(H.box(f"MedGlassRail_{sz:.3f}", (0, -0.192, sz), (0.84, 0.024, 0.034), "enamel_white_clinic", bevel=0.003))
    # Stocked Vietnamese clinic contents on shelves: amber alcohol bottles, stainless kidney dish, forceps jar, gauze boxes!
    for bx in (-0.30, -0.20, -0.10):
        mc.append(H.cyl(f"AmberBot_{bx:+.2f}", (bx, 0.02, 0.83), (bx, 0.02, 1.00), 0.032, "amber_bottle", seg=14))
        mc.append(H.cyl(f"AmberCap_{bx:+.2f}", (bx, 0.02, 1.00), (bx, 0.02, 1.022), 0.016, "enamel_white_clinic", seg=10))
    mc.append(H.cyl("ForcepsJar", (0.14, 0.02, 0.83), (0.14, 0.02, 1.01), 0.036, "inox_brushed", seg=14))
    mc.append(H.box("KidneyTray", (0.28, -0.02, 0.85), (0.16, 0.10, 0.032), "inox_brushed", bevel=0.012))
    for idx, (gx, gz, gw, gm) in enumerate((
        (-0.24, 1.15, 0.22, "enamel_white_clinic"), (0.02, 1.15, 0.20, "vn_enamel_blue"), (0.26, 1.15, 0.18, "enamel_red"),
        (-0.22, 1.43, 0.24, "doctor_blouse"), (0.06, 1.43, 0.22, "enamel_white_clinic"), (0.28, 1.43, 0.16, "amber_bottle")
    )):
        mc.append(H.box(f"MedStock_{idx}", (gx, 0.02, gz), (gw, 0.16, 0.115), gm, bevel=0.005))

    # 6. WaterFilterStand20L — Classic VN public hospital 20L water cooler jug on painted green steel stand (Floor Z=0)
    wf20 = []
    # Welded square-tube green steel stand (0.38 x 0.38 x 0.72m)
    for sx in (-0.175, 0.175):
        for sy in (-0.175, 0.175):
            wf20.append(H.box(f"WStandLeg_{sx:+.3f}_{sy:+.3f}", (sx, sy, 0.36), (0.024, 0.024, 0.72), "hospital_enamel_mint", bevel=0.003))
    for sz in (0.18, 0.71):
        wf20.append(H.box(f"WStandTray_{sz:.2f}", (0, 0, sz), (0.37, 0.37, 0.022), "hospital_enamel_mint", bevel=0.004))
    # Inverted plastic drinking cups on lower shelf
    for cx, cy, cm in ((-0.09, -0.06, "plastic_blue"), (0.01, -0.06, "vn_plastic_red"), (0.10, -0.05, "enamel_white_clinic")):
        wf20.append(H.cyl(f"WaterCup_{cx:+.2f}", (cx, cy, 0.192), (cx, cy, 0.282), 0.034, cm, seg=14, r2=0.027))
    # Classic 2-tier 20L white & aqua water filter urn with red/blue lever spigot!
    wf20.append(H.cyl("WaterUrnBot", (0, 0, 0.722), (0, 0, 0.98), 0.148, "saline_glass", seg=22))
    wf20.append(H.cyl("WaterUrnBand", (0, 0, 0.975), (0, 0, 1.025), 0.156, "vn_enamel_blue", seg=22))
    wf20.append(H.cyl("WaterUrnTop", (0, 0, 1.025), (0, 0, 1.24), 0.145, "enamel_white_clinic", seg=22))
    wf20.append(H.cyl("WaterUrnLid", (0, 0, 1.24), (0, 0, 1.27), 0.154, "vn_enamel_blue", seg=22, r2=0.135))
    wf20.append(H.cyl("WaterSpigot", (0, -0.145, 0.80), (0, -0.195, 0.80), 0.014, "enamel_red", seg=10))
    wf20.append(H.box("WaterSpigotLever", (0, -0.185, 0.835), (0.014, 0.022, 0.048), "vn_enamel_blue", bevel=0.002))

    # 7. WallRedBlocCalendar2005 — Iconic Vietnamese Red Lacquer Bloc Calendar 18/11/2005 (Wall back Y=0, front -Y)
    cal = []
    cal.append(H.box("CalBoard", (0, -0.012, 0.0), (0.31, 0.018, 0.50), "enamel_red", bevel=0.004))
    cal.append(H.box("CalPaperBlock", (0, -0.032, -0.085), (0.245, 0.026, 0.275), "paper", bevel=0.003))
    cal.append(pq("CalFrontPrint", 0, -0.047, 0.0, 0.30, 0.485, (0.0, 0.0, 1.0, 1.0), "-Y", img="print:vn2005_calendar_2005"))

    # 8. CeramicTeaSetGuestTable — Reception/Director floral ceramic tea set + thermos + flower vase (Tabletop Z=0)
    gt = []
    gt.append(H.box("GuestTeaTray", (0, 0, 0.010), (0.50, 0.32, 0.018), "ext_ironwood_wet", bevel=0.005))
    # White porcelain teapot w/ cobalt-blue floral band
    gt.append(H.sphere("GuestTeapot", (-0.11, 0.01, 0.072), (0.125, 0.125, 0.105), "vn_ceramic_floral", seg=18, rings=12))
    gt.append(H.cyl("GuestTeapotLid", (-0.11, 0.01, 0.118), (-0.11, 0.01, 0.145), 0.032, "vn_ceramic_floral", seg=14, r2=0.012))
    gt.append(H.cyl("GuestTeapotSpout", (-0.165, 0.01, 0.072), (-0.215, 0.01, 0.112), 0.011, "vn_ceramic_floral", seg=10))
    # 6 matching teacups neatly arranged in 2 rows
    for ix, cx in enumerate((0.02, 0.095, 0.17)):
        for cy in (-0.055, 0.055):
            gt.append(H.cyl(f"GuestCup_{ix}_{cy:+.2f}", (cx, cy, 0.019), (cx, cy, 0.062), 0.022, "vn_ceramic_floral", seg=14, r2=0.026))
    # Ceramic tea caddy + small red-flower table vase behind tray
    gt.append(H.cyl("TeaCaddy", (-0.16, 0.11, 0.019), (-0.16, 0.11, 0.125), 0.036, "vn_ceramic_floral", seg=16))
    gt.append(H.cyl("TableVase", (0.20, 0.12, 0.0), (0.20, 0.12, 0.165), 0.042, "vn_ceramic_floral", seg=16, r2=0.026))
    for fx, fy, fz in ((0.18, 0.11, 0.21), (0.22, 0.13, 0.22), (0.20, 0.10, 0.235)):
        gt.append(H.sphere(f"VaseFlower_{fz:.3f}", (fx, fy, fz), (0.044, 0.044, 0.040), "enamel_red", seg=10, rings=8))

    return {
        "DesktopCRTComputer2005":       pc,
        "WallMountedCRTTV2005":         tv,
        "DoctorDeskGlassMatAndTea":     dt,
        "StainlessDoctorStool":         ss,
        "VietnameseWoodMedicineCabinet": mc,
        "WaterFilterStand20L":          wf20,
        "WallRedBlocCalendar2005":      cal,
        "CeramicTeaSetGuestTable":      gt,
    }


# ======================================================================================
# KIT 3: CTCC_REAL_VN2005ArchSignage (8 Iconic VN 2005 Slogans, Ethics, Trees, Bikes & Roof)
# ======================================================================================

def build_vn2005_arch_signage_kit():
    def make_framed_board(tag: str, w: float, h: float, depth: float, frame_mat: str, img_name: str, border: float = 0.036):
        objs = []
        objs.append(H.box(f"{tag}_Back", (0, -depth * 0.5, 0), (w, depth, h), frame_mat, bevel=0.005))
        # Raised perimeter border strips
        for sz in (-h * 0.5 + border * 0.5, h * 0.5 - border * 0.5):
            objs.append(H.box(f"{tag}_HBar_{sz:+.2f}", (0, -depth - 0.006, sz), (w, 0.016, border), frame_mat, bevel=0.003))
        for sx in (-w * 0.5 + border * 0.5, w * 0.5 - border * 0.5):
            objs.append(H.box(f"{tag}_VBar_{sx:+.2f}", (sx, -depth - 0.006, 0), (border, 0.016, h), frame_mat, bevel=0.003))
        objs.append(pq(f"{tag}_Face", 0, -depth - 0.003, 0, w - border * 1.9, h - border * 1.9, (0.0, 0.0, 1.0, 1.0), "-Y", img=f"print:{img_name}"))
        return objs

    # 1. RedSloganBannerLuongY ("LƯƠNG Y NHƯ TỪ MẪU" — 2.75 x 0.66m steel-framed crimson banner, Wall back Y=0)
    b_ly = make_framed_board("SloganLuongY", 2.75, 0.66, 0.045, "yellow_hazard", "vn2005_slogan_luong_y", border=0.032)

    # 2. RedSloganBannerSucKhoe ("TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH" — 2.60 x 0.62m crimson banner, Wall back Y=0)
    b_sk = make_framed_board("SloganSucKhoe", 2.60, 0.62, 0.045, "yellow_hazard", "vn2005_slogan_suc_khoe", border=0.032)

    # 3. TwelveMedicalEthicsBoard (12 ĐIỀU Y ĐỨC — 1.02 x 1.34m ironwood-framed display, Wall back Y=0)
    b_et = make_framed_board("TwelveEthics", 1.02, 1.34, 0.042, "ext_ironwood_wet", "vn2005_twelve_ethics", border=0.042)

    # 4. HospitalFeeTable2005Board (BẢNG GIÁ VIỆN PHÍ & BHYT 2005 — 1.68 x 1.12m aluminum-framed board, Wall back Y=0)
    b_fe = make_framed_board("FeeTable2005", 1.68, 1.12, 0.042, "inox_brushed", "vn2005_fee_table_bhyt", border=0.036)

    # 5. HealthEducationPosterPair — Triple-panel 2005 VN Health Poster Cluster (Dengue + Vaccine + Visiting/NoSmoke)
    hp = []
    for ox, ptag, pimg in (
        (-0.66, "Dengue",  "vn2005_poster_dengue"),
        (0.00,  "Vaccine", "vn2005_poster_vaccine"),
        (0.66,  "NoSmoke", "vn2005_visiting_nosmoke"),
    ):
        hp.append(H.box(f"HP_{ptag}_Frame", (ox, -0.018, 0.0), (0.58, 0.032, 0.78), "vn_enamel_blue", bevel=0.005))
        hp.append(pq(f"HP_{ptag}_Print", ox, -0.036, 0.0, 0.53, 0.73, (0.0, 0.0, 1.0, 1.0), "-Y", img=f"print:{pimg}"))

    # 6. WhitewashedTreeTrunkCollar — Iconic Vietnamese whitewashed lower tree trunk + brick tree ring (Floor Z=0)
    wt = []
    # Tapered organic agricultural-lime coated trunk collar (Ø0.48m base -> Ø0.37m top, H=1.18m)
    wt.append(H.cyl("WhitewashTrunkBot", (0, 0, 0.0), (0, 0, 0.42), 0.245, "vn_whitewash_lime", seg=16, r2=0.205))
    wt.append(H.cyl("WhitewashTrunkTop", (0, 0, 0.41), (0, 0, 1.18), 0.206, "vn_whitewash_lime", seg=16, r2=0.185))
    # Subtle irregular lime paint top rim lip
    wt.append(H.cyl("WhitewashTopBand", (0, 0, 1.15), (0, 0, 1.20), 0.187, "vn_whitewash_lime", seg=16, r2=0.182))
    # Low circular brick & whitewashed mortar courtyard tree curb ring (Ø1.28m x H 0.16m)
    ring_prof = [(0.52, 0.0), (0.64, 0.0), (0.64, 0.16), (0.52, 0.16), (0.52, 0.0)]
    wt.append(H.lathe("TreeCurbBrick", ring_prof, (0, 0, 0.0), "b1_soot_brick", seg=20))
    cap_prof = [(0.51, 0.155), (0.65, 0.155), (0.65, 0.185), (0.51, 0.185), (0.51, 0.155)]
    wt.append(H.lathe("TreeCurbLimeCap", cap_prof, (0, 0, 0.0), "vn_whitewash_lime", seg=20))

    # 7. ParkingTicketBoothAndBikes — VN 2005 Hospital Bike Parking Desk + 500đ/1.000đ Fee Sign + 2 Classic Bikes (Floor Z=0)
    pk = []
    # Weathered wooden ticket-writing table & blue plastic guard stool
    pk.append(H.box("TicketDeskTop", (-1.05, 0.0, 0.74), (0.86, 0.56, 0.042), "laminate_oak", bevel=0.006))
    for lx in (-1.42, -0.68):
        for ly in (-0.24, 0.24):
            pk.append(H.box(f"TDeskLeg_{lx:+.2f}_{ly:+.2f}", (lx, ly, 0.36), (0.048, 0.048, 0.72), "ext_ironwood_wet", bevel=0.004))
    pk.append(H.box("TicketBook", (-1.15, -0.08, 0.774), (0.18, 0.12, 0.024), "paper", bevel=0.002))
    pk.append(H.box("ChalkBox", (-0.86, -0.12, 0.780), (0.09, 0.07, 0.036), "enamel_white_clinic", bevel=0.002))
    pk.append(H.box("GuardStoolTop", (-1.05, 0.42, 0.44), (0.27, 0.27, 0.030), "plastic_blue", bevel=0.008))
    for lx in (-0.11, 0.11):
        for ly in (-0.11, 0.11):
            pk.append(H.cyl(f"GStoolLeg_{lx:+.2f}_{ly:+.2f}", (-1.05 + lx, 0.42 + ly, 0.43), (-1.05 + lx * 1.35, 0.42 + ly * 1.35, 0.0), 0.015, "plastic_blue", seg=8))
    # Upright steel sign post holding the 2005 Parking Fee Sign (500đ / 1.000đ)
    pk.append(H.cyl("ParkSignPost", (-1.46, -0.28, 0.0), (-1.46, -0.28, 1.88), 0.024, "vn_enamel_blue", seg=10))
    pk.append(H.box("ParkSignBack", (-1.05, -0.28, 1.56), (0.94, 0.032, 0.62), "vn_enamel_blue", bevel=0.005))
    pk.append(pq("ParkSignFront", -1.05, -0.298, 1.56, 0.90, 0.58, (0.0, 0.0, 1.0, 1.0), "-Y", img="print:vn2005_parking_fees"))

    # Helper: Detailed Classic 2005 Vietnamese Commuter Bicycle (Thống Nhất / Mini Nhật)
    def add_vn_bike(tag: str, ox: float, oy: float, yaw_deg: float, frame_mat: str, has_basket: bool):
        rad = math.radians(yaw_deg)
        c_a, s_a = math.cos(rad), math.sin(rad)
        def pt(lx, ly, lz):
            return (ox + lx * c_a - ly * s_a, oy + lx * s_a + ly * c_a, lz)
        # Front & rear wheels (r=0.32m, hubs at y=-0.52 and y=+0.52)
        for wy, wtag in ((-0.52, "F"), (0.52, "R")):
            rim_pts = []
            for s in range(17):
                ang = s / 16.0 * math.tau
                rim_pts.append(pt(0.0, wy + math.cos(ang) * 0.31, 0.32 + math.sin(ang) * 0.31))
            pk.append(H.pipe(f"{tag}_Tire{wtag}", rim_pts, 0.022, "rubber", res=2))
            pk.append(H.cyl(f"{tag}_Hub{wtag}", pt(-0.045, wy, 0.32), pt(0.045, wy, 0.32), 0.018, "inox_brushed", seg=10))
            for sp in range(6):
                ang = sp / 6.0 * math.pi
                pk.append(H.cyl(f"{tag}_Spoke{wtag}_{sp}",
                                pt(0, wy - math.cos(ang) * 0.30, 0.32 - math.sin(ang) * 0.30),
                                pt(0, wy + math.cos(ang) * 0.30, 0.32 + math.sin(ang) * 0.30), 0.003, "inox_brushed", seg=4))
        # Main bicycle diamond/step-through steel frame tubes
        pk.append(H.cyl(f"{tag}_Fork", pt(0, -0.52, 0.32), pt(0, -0.36, 0.86), 0.014, frame_mat, seg=8))
        pk.append(H.cyl(f"{tag}_SeatTube", pt(0, 0.08, 0.30), pt(0, 0.14, 0.84), 0.015, frame_mat, seg=8))
        pk.append(H.cyl(f"{tag}_DownTube", pt(0, -0.38, 0.72), pt(0, 0.08, 0.30), 0.015, frame_mat, seg=8))
        pk.append(H.cyl(f"{tag}_TopTube", pt(0, -0.37, 0.78 if not has_basket else 0.56), pt(0, 0.13, 0.78 if not has_basket else 0.38), 0.014, frame_mat, seg=8))
        pk.append(H.cyl(f"{tag}_RearStay", pt(0, 0.52, 0.32), pt(0, 0.14, 0.76), 0.011, frame_mat, seg=8))
        pk.append(H.cyl(f"{tag}_ChainStay", pt(0, 0.52, 0.32), pt(0, 0.08, 0.30), 0.011, frame_mat, seg=8))
        # Handlebars, saddle, rear stainless luggage rack & optional front wire basket!
        pk.append(H.cyl(f"{tag}_Handlebar", pt(-0.26, -0.32, 0.94), pt(0.26, -0.32, 0.94), 0.012, "inox_brushed", seg=8))
        pk.append(H.cyl(f"{tag}_Stem", pt(0, -0.36, 0.84), pt(0, -0.34, 0.95), 0.012, "inox_brushed", seg=8))
        pk.append(H.box(f"{tag}_Saddle", pt(0, 0.15, 0.88), (0.16, 0.24, 0.065), "plastic_black", bevel=0.020, rot=(0, 0, rad)))
        pk.append(H.box(f"{tag}_RearRack", pt(0, 0.48, 0.68), (0.16, 0.38, 0.022), "inox_brushed", bevel=0.004, rot=(0, 0, rad)))
        if has_basket:
            pk.append(H.box(f"{tag}_Basket", pt(0, -0.50, 0.80), (0.28, 0.22, 0.20), "inox_brushed", bevel=0.008, rot=(0, 0, rad)))

    add_vn_bike("BikeThongNhat", 0.36, 0.05, 8.0, "oxygen_green", has_basket=False)
    add_vn_bike("BikeMiniBlue",  1.10, -0.02, -6.0, "vn_enamel_blue", has_basket=True)

    # 8. AntiHeatRoofCanopyTruss — Authentic Vietnamese Hospital Rooftop Anti-Heat Steel Truss & Corrugated Canopy + TV Antenna!
    #    Pivot: Roof slab center (0,0,0), footprint 7.8 x 6.0m, columns rise Z=0..0.82m, A-frame ridge Z=1.88m!
    rf = []
    half_x, half_y = 3.70, 2.75
    col_h = 0.82
    ridge_h = 1.88
    # 6 galvanized steel support columns + welded triangular A-frame steel roof trusses at x = -3.7, 0.0, +3.7
    for tx in (-half_x, 0.0, half_x):
        for ty in (-half_y, half_y):
            rf.append(H.box(f"RoofCol_{tx:+.1f}_{ty:+.1f}", (tx, ty, col_h * 0.5), (0.10, 0.10, col_h), "galv_conduit", bevel=0.005))
            rf.append(H.box(f"RoofFoot_{tx:+.1f}_{ty:+.1f}", (tx, ty, 0.025), (0.24, 0.24, 0.05), "b1_corroded_steel", bevel=0.004))
        # Horizontal tie chord & king post
        rf.append(H.box(f"TrussTie_{tx:+.1f}", (tx, 0.0, col_h), (0.08, half_y * 2.04, 0.08), "galv_conduit", bevel=0.003))
        rf.append(H.box(f"TrussKing_{tx:+.1f}", (tx, 0.0, (col_h + ridge_h) * 0.5), (0.07, 0.07, ridge_h - col_h), "galv_conduit", bevel=0.003))
        # Sloped A-frame rafters (South & North slopes)
        rafter_len = math.hypot(half_y + 0.32, ridge_h - col_h)
        slope_ang = math.atan2(ridge_h - col_h, half_y)
        rf.append(H.box(f"TrussRafS_{tx:+.1f}", (tx, -(half_y + 0.16) * 0.5, (col_h + ridge_h) * 0.5 - 0.03),
                        (0.08, rafter_len, 0.08), "galv_conduit", bevel=0.003, rot=(slope_ang, 0, 0)))
        rf.append(H.box(f"TrussRafN_{tx:+.1f}", (tx, +(half_y + 0.16) * 0.5, (col_h + ridge_h) * 0.5 - 0.03),
                        (0.08, rafter_len, 0.08), "galv_conduit", bevel=0.003, rot=(-slope_ang, 0, 0)))
    # Longitudinal steel purlins + pitched emerald-teal corrugated steel roof sheets + ridge cap!
    sheet_len = math.hypot(half_y + 0.42, ridge_h - col_h)
    slope_ang = math.atan2(ridge_h - col_h, half_y)
    rf.append(H.box("RoofSheetS", (0.0, -(half_y + 0.22) * 0.5, (col_h + ridge_h) * 0.5 + 0.06),
                    (half_x * 2.16, sheet_len, 0.055), "vn_roof_tin_green", bevel=0.006, rot=(slope_ang, 0, 0)))
    rf.append(H.box("RoofSheetN", (0.0, +(half_y + 0.22) * 0.5, (col_h + ridge_h) * 0.5 + 0.06),
                    (half_x * 2.16, sheet_len, 0.055), "vn_roof_tin_green", bevel=0.006, rot=(-slope_ang, 0, 0)))
    rf.append(H.box("RoofRidgeCap", (0.0, 0.0, ridge_h + 0.10), (half_x * 2.18, 0.34, 0.08), "zinc_sheet_corrugated", bevel=0.008))
    # Classic 2005 Vietnamese rooftop aluminum fishbone UHF/VHF TV antenna mast at West gable!
    rf.append(H.cyl("TVAntMast", (-half_x + 0.12, 0.0, ridge_h), (-half_x + 0.12, 0.0, ridge_h + 2.45), 0.018, "inox_brushed", seg=10))
    rf.append(H.cyl("TVAntBoom", (-half_x + 0.12, -0.78, ridge_h + 2.28), (-half_x + 0.12, 0.78, ridge_h + 2.28), 0.012, "inox_brushed", seg=8))
    for i, ay in enumerate((-0.70, -0.45, -0.20, 0.05, 0.30, 0.55, 0.72)):
        w_el = 0.72 - i * 0.065
        rf.append(H.cyl(f"TVAntEl_{i}", (-half_x + 0.12 - w_el, ay, ridge_h + 2.28),
                        (-half_x + 0.12 + w_el, ay, ridge_h + 2.28), 0.007, "inox_brushed", seg=6))

    return {
        "RedSloganBannerLuongY":      b_ly,
        "RedSloganBannerSucKhoe":     b_sk,
        "TwelveMedicalEthicsBoard":   b_et,
        "HospitalFeeTable2005Board":  b_fe,
        "HealthEducationPosterPair":  hp,
        "WhitewashedTreeTrunkCollar": wt,
        "ParkingTicketBoothAndBikes": pk,
        "AntiHeatRoofCanopyTruss":    rf,
    }


def main():
    t0 = time.time()
    print("=== Building Vietnamese 2005 Hospital Identity Kits (3 FBX, 24 Sub-Assets, DEC-WORLD-13) ===", flush=True)
    V2.export_v2_asset(
        "CTCC_REAL_VN2005WardLife",
        build_vn2005_ward_life_kit,
        {"CAMPUS2_RealVN2005Ward": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    V2.export_v2_asset(
        "CTCC_REAL_VN2005ClinicalOffice",
        build_vn2005_clinical_office_kit,
        {"CAMPUS2_RealVN2005Office": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    V2.export_v2_asset(
        "CTCC_REAL_VN2005ArchSignage",
        build_vn2005_arch_signage_kit,
        {"CAMPUS2_RealVN2005Arch": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.6}},
        make_lods=False,
        separate_parts=True,
        ao_samples=8,
    )
    print(f"\n[VN2005 HOSPITAL KITS COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
