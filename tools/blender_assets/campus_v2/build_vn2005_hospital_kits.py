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
for _p in (HERE, HERE.parent):
    if str(_p) not in sys.path:
        sys.path.insert(0, str(_p))

import aaa_detail_lib as AD  # noqa: E402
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
    """Iconic Vietnamese injection-molded red plastic stool & washbasin resin (calibrated realism, scuffs & chalking)."""
    scuff = b.noise(P, 28.0, 4, 0.58)
    chalk = b.mapr(b.noise(P, 8.5, 4, 0.62), 0.45, 0.80)
    col_b = b.mix(H.srgb(0.56, 0.10, 0.10), H.srgb(0.66, 0.135, 0.125), b.mapr(scuff, 0.22, 0.78))
    col_b = b.mix(col_b, H.srgb(0.72, 0.34, 0.32), b.math("MULTIPLY", edge, 0.32))
    col_r = b.mix(H.srgb(0.38, 0.11, 0.10), H.srgb(0.48, 0.16, 0.14), b.mapr(scuff, 0.25, 0.75))
    col_r = b.mix(col_r, H.srgb(0.54, 0.32, 0.28), b.math("MULTIPLY", chalk, 0.38))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.04, 0.04), b.math("MULTIPLY", cav, 0.52))
    rough = b.math("ADD", b.mixf(0.32, 0.58, A), b.math("MULTIPLY", scuff, 0.14))
    return base, rough, 0.0, scuff, 0.10


def _k_vn_plastic_blue(b, A, P, gv, rnd, edge, cav):
    """Iconic Vietnamese injection-molded cobalt-blue plastic stool & basket resin (scuffed, sun-faded edges)."""
    scuff = b.noise(P, 26.0, 4, 0.58)
    chalk = b.mapr(b.noise(P, 7.8, 4, 0.62), 0.44, 0.80)
    col_b = b.mix(H.srgb(0.08, 0.22, 0.48), H.srgb(0.12, 0.30, 0.58), b.mapr(scuff, 0.22, 0.78))
    col_b = b.mix(col_b, H.srgb(0.30, 0.46, 0.68), b.math("MULTIPLY", edge, 0.30))
    col_r = b.mix(H.srgb(0.07, 0.16, 0.34), H.srgb(0.12, 0.22, 0.42), b.mapr(scuff, 0.25, 0.75))
    col_r = b.mix(col_r, H.srgb(0.34, 0.42, 0.50), b.math("MULTIPLY", chalk, 0.40))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.03, 0.08, 0.18), b.math("MULTIPLY", cav, 0.52))
    rough = b.math("ADD", b.mixf(0.34, 0.60, A), b.math("MULTIPLY", scuff, 0.14))
    return base, rough, 0.0, scuff, 0.10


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
    "vn_plastic_blue":    _k_vn_plastic_blue,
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


def _make_molded_vn_stool(tag: str, ox: float, oy: float, oz: float, mat: str, yaw_deg: float = 0.0):
    """Authentic Vietnamese injection-molded plastic 4-leg stool (Song Long / Duy Tân style):
    - Rounded chamfered square seat with raised edge rim, gentle concave sit depression & TRUE beveled oval finger-lift hole
    - Smooth downturned apron skirt with perimeter mold-parting bead
    - Underside radial reinforcement ribs & corner gussets
    - 4 curved outward-splayed tapered L-section ribbed legs (hollow molded profile, NOT primitive cylinders!)
    - Arched molded mid-height stretcher rails with fillet corners & floor foot pads."""
    import bmesh
    import bpy
    import common as C
    from mathutils import Euler, Vector

    parts = []
    rad_z = math.radians(yaw_deg)
    rot_m = Euler((0.0, 0.0, rad_z)).to_matrix()
    origin = Vector((ox, oy, oz))

    def xf(lx, ly, lz):
        v = rot_m @ Vector((lx, ly, lz))
        return (origin.x + v.x, origin.y + v.y, origin.z + v.z)

    # 1. Sculpted rounded square seat top WITH REAL CENTRAL OVAL FINGER-LIFT HOLE (bmesh radial ring topology!)
    bm = bmesh.new()
    n_ang = 32
    # Radial stations from inner oval hole (r=0) to outer rounded-square rim & skirt lip
    # Each station: (frac_inner_to_outer, z_top, z_bot)
    rx_hole, ry_hole = 0.036, 0.0155
    half_seat = 0.136

    def rounded_sq(a, half_s, p=4.4):
        ca, sa = math.cos(a), math.sin(a)
        denom = (abs(ca) ** p + abs(sa) ** p) ** (1.0 / p)
        return (ca / denom) * half_s, (sa / denom) * half_s

    rings_top, rings_bot = [], []
    stations = [
        (0.00, 0.440, 0.428),  # inner hole wall lip (beveled)
        (0.04, 0.444, 0.425),  # hole chamfer rim
        (0.28, 0.443, 0.432),  # gentle concave center sit basin
        (0.68, 0.446, 0.434),  # mid seat deck
        (0.90, 0.448, 0.434),  # perimeter grip groove crest
        (0.97, 0.445, 0.430),  # rounded top corner roll
        (1.00, 0.436, 0.392),  # downturned smooth molded skirt outer edge
    ]
    for st_idx, (t, zt, zb) in enumerate(stations):
        rt, rb = [], []
        for k in range(n_ang):
            ang = k * math.tau / n_ang
            hx, hy = math.cos(ang) * rx_hole, math.sin(ang) * ry_hole
            sx, sy = rounded_sq(ang, half_seat)
            # Slight concave dish + micro mold edge bead
            lx = hx + (sx - hx) * t
            ly = hy + (sy - hy) * t
            # Slight outward draft angle at skirt bottom (st_idx == last)
            bx = lx * (1.035 if st_idx == len(stations) - 1 else 1.0)
            by = ly * (1.035 if st_idx == len(stations) - 1 else 1.0)
            rt.append(bm.verts.new(xf(lx, ly, zt)))
            rb.append(bm.verts.new(xf(bx, by, zb)))
        rings_top.append(rt)
        rings_bot.append(rb)

    # Connect top surface, bottom surface, inner finger-hole wall & outer skirt rim
    for s in range(len(stations) - 1):
        for k in range(n_ang):
            kn = (k + 1) % n_ang
            bm.faces.new((rings_top[s][k], rings_top[s][kn], rings_top[s + 1][kn], rings_top[s + 1][k]))
            bm.faces.new((rings_bot[s][kn], rings_bot[s][k], rings_bot[s + 1][k], rings_bot[s + 1][kn]))
    for k in range(n_ang):
        kn = (k + 1) % n_ang
        # Inner oval finger-lift hole vertical wall
        bm.faces.new((rings_bot[0][k], rings_bot[0][kn], rings_top[0][kn], rings_top[0][k]))
        # Outer bottom rolled skirt hem
        bm.faces.new((rings_top[-1][k], rings_top[-1][kn], rings_bot[-1][kn], rings_bot[-1][k]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{tag}_Seat_mesh")
    bm.to_mesh(mesh)
    bm.free()
    seat_obj = bpy.data.objects.new(f"{tag}_Seat", mesh)
    bpy.context.collection.objects.link(seat_obj)
    seat_obj = C.finalize_mesh(seat_obj, f"{tag}_Seat", "Black", smooth_angle=52.0)
    H.set_kind(seat_obj, mat)
    parts.append(seat_obj)

    # 2. Underside molded reinforcement cross-ribs (visible from low angles & through stacking!)
    for ra in (0.0, 90.0, 45.0, -45.0):
        parts.append(H.box(f"{tag}_UnderRib_{ra:+.0f}", xf(0.0, 0.0, 0.416), (0.22, 0.008, 0.028), mat, bevel=0.002, rot=(0, 0, rad_z + math.radians(ra))))

    # 3. 4 Curved outward-splayed tapered L-section ribbed injection-molded legs (authentic plastic stool silhouette!)
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            # Smoothly curved outward spine + 2 flanged stiffening webs forming true L-channel leg cross-section!
            spine_pts = []
            flange_a_pts = []
            flange_b_pts = []
            n_seg = 9
            for i in range(n_seg):
                u = i / float(n_seg - 1)  # 0 at top skirt (z=0.41), 1 at floor (z=0.008)
                z = 0.412 - u * 0.404
                # Gentle outward flare curve (slight belly out then straighter to floor)
                flare = 0.112 + 0.050 * (u ** 0.88)
                cx_l, cy_l = sx * flare, sy * flare
                spine_pts.append(xf(cx_l, cy_l, z))
                # Two perpendicular side flanges tapering thinner toward the foot
                w_fl = 0.024 * (1.0 - 0.34 * u)
                flange_a_pts.append(xf(cx_l - sx * w_fl, cy_l, z))
                flange_b_pts.append(xf(cx_l, cy_l - sy * w_fl, z))
            parts.append(H.pipe(f"{tag}_LegSpine_{sx:+.0f}_{sy:+.0f}", spine_pts, 0.0115, mat, res=5))
            parts.append(H.pipe(f"{tag}_LegWebA_{sx:+.0f}_{sy:+.0f}", flange_a_pts, 0.0075, mat, res=4))
            parts.append(H.pipe(f"{tag}_LegWebB_{sx:+.0f}_{sy:+.0f}", flange_b_pts, 0.0075, mat, res=4))
            # Molded corner gusset knee & anti-slip widened foot pad seated cleanly at z=0
            parts.append(H.box(f"{tag}_KneeGusset_{sx:+.0f}_{sy:+.0f}", xf(sx * 0.106, sy * 0.106, 0.382),
                               (0.036, 0.036, 0.034), mat, bevel=0.005, rot=(0, 0, rad_z)))
            parts.append(H.box(f"{tag}_FootPad_{sx:+.0f}_{sy:+.0f}", xf(sx * 0.161, sy * 0.161, 0.009),
                               (0.030, 0.030, 0.018), mat, bevel=0.004, rot=(0, 0, rad_z)))

    # 4. Arched molded mid-height stretcher rails (slightly curved upward in center like real Song Long stools!)
    for side in (-1.0, 1.0):
        bx_pts = [xf(-0.142 + i * 0.284 / 8.0, side * 0.142, 0.168 + 0.014 * math.sin(i * math.pi / 8.0)) for i in range(9)]
        by_pts = [xf(side * 0.142, -0.142 + i * 0.284 / 8.0, 0.168 + 0.014 * math.sin(i * math.pi / 8.0)) for i in range(9)]
        parts.append(H.pipe(f"{tag}_BraceX_{side:+.0f}", bx_pts, 0.0095, mat, res=5))
        parts.append(H.pipe(f"{tag}_BraceY_{side:+.0f}", by_pts, 0.0095, mat, res=5))
    return parts


def _sculpted_sheer_grid(name: str, nx: int, ny: int, pos_fn, mat_kind: str = "TulleSheer"):
    """Build a clean single-sided (two-sided shader) sculpted cloth mesh with crisp UVMap for sheer mosquito-net gauze."""
    import bmesh
    import bpy
    import common as C

    verts, faces = [], []
    for j in range(ny + 1):
        for i in range(nx + 1):
            u, v = i / float(nx), j / float(ny)
            verts.append(pos_fn(u, v))
            if i and j:
                k = j * (nx + 1) + i
                faces.append((k - nx - 2, k - nx - 1, k, k - 1))
    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    uv = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        poly.use_smooth = True
        for li in poly.loop_indices:
            vi = mesh.loops[li].vertex_index
            j, i = divmod(vi, nx + 1)
            uv.data[li].uv = (i / float(nx), j / float(ny))
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    C.set_smooth_by_angle(obj, 70.0)
    H.set_kind(obj, mat_kind)
    return obj


# ======================================================================================
# KIT 1: CTCC_REAL_VN2005WardLife (8 Authentic 2005 VN Ward & Patient-Care Sub-Assets)
# ======================================================================================

def build_vn2005_ward_life_kit():
    # 1. MosquitoNetBedCanopy — AAA 4-post stainless mosquito-net frame & SHEER DRAPED TULLE CANOPY!
    #    Stainless frame/clamps/ties bake into CAMPUS2_RealVN2005Ward; sheer gauze uses passthrough 'TulleSheer'
    #    bound to CTCC/HospitalTulle translucent woven mesh shader in Unity (ZERO cardboard boxes!).
    mn = []
    px, py, z0, z1 = 0.465, 1.015, 0.48, 2.02
    corner_seeds = {(-1, -1): 0.4, (1, -1): 1.9, (-1, 1): 3.2, (1, 1): 4.7}
    for sx in (-1.0, 1.0):
        for sy in (-1.0, 1.0):
            x, y = sx * px, sy * py
            sd = corner_seeds[(int(sx), int(sy))]
            # Vertical stainless mosquito-net corner post + bed-rail C-clamp bracket + wing-bolt + 3-way top elbow!
            mn.append(H.cyl(f"NetPost_{sx:+.0f}_{sy:+.0f}", (x, y, z0), (x, y, z1), 0.0115, "inox_brushed", seg=16))
            mn.append(H.box(f"NetClampBody_{sx:+.0f}_{sy:+.0f}", (x - sx * 0.014, y, z0 + 0.095), (0.042, 0.036, 0.075), "inox_brushed", bevel=0.003))
            mn.append(H.cyl(f"NetClampCollar_{sx:+.0f}_{sy:+.0f}", (x, y, z0 + 0.055), (x, y, z0 + 0.145), 0.0175, "inox_brushed", seg=16, bevel=0.002))
            mn.append(H.cyl(f"NetWingBolt_{sx:+.0f}_{sy:+.0f}", (x + sx * 0.016, y, z0 + 0.095), (x + sx * 0.046, y, z0 + 0.095), 0.0045, "inox_brushed", seg=10))
            mn.append(H.box(f"NetWingEar_{sx:+.0f}_{sy:+.0f}", (x + sx * 0.044, y, z0 + 0.095), (0.008, 0.028, 0.010), "inox_brushed", bevel=0.002))
            # 3-way stainless corner elbow joint + decorative ivory finial cap
            mn.append(H.cyl(f"NetElbowV_{sx:+.0f}_{sy:+.0f}", (x, y, z1 - 0.036), (x, y, z1 + 0.016), 0.0155, "inox_brushed", seg=16, bevel=0.002))
            mn.append(H.sphere(f"NetCap_{sx:+.0f}_{sy:+.0f}", (x, y, z1 + 0.022), (0.030, 0.030, 0.030), "plastic_ivory", seg=16, rings=10))

            # AAA ORGANIC MULTI-PLEAT GATHERED SHEER TULLE CORNER SWAG (replaces solid 12-sided cones!)
            # Sweeps smoothly from top corner rail down into tightly pleated waist gather at z=1.22, then flares organically!
            cinch_z = 1.22 + 0.04 * math.sin(sd)
            cinch_x, cinch_y = x * 0.905, y * 0.915
            drop_z = 0.66 + 0.06 * math.cos(sd * 1.3)

            def swag_fn(u, v, _x=x, _y=y, _sx=sx, _sy=sy, _sd=sd, _cz=cinch_z, _cx=cinch_x, _cy=cinch_y, _dz=drop_z):
                # v=0 at top rail (z1 - 0.01), v=0.58 at waist cinch, v=1.0 at bottom flared hem
                z = (z1 - 0.012) - v * ((z1 - 0.012) - _dz)
                ang = u * math.tau
                # Waist hourglass pinch profile (wide at top & bottom, cinched tight at v=0.58)
                dist_cinch = (v - 0.58)
                r_base = 0.034 + 0.068 * min(1.0, abs(dist_cinch) / 0.58) ** 1.25
                if v > 0.58:
                    r_base *= 1.14  # soft flared bottom skirt
                # 7 deep organic cloth pleats radiating through the waist tie!
                pleat_amp = (0.007 + 0.016 * (1.0 - math.exp(-(dist_cinch / 0.24) ** 2)))
                pleat = pleat_amp * math.sin(7.0 * ang + _sd + v * 2.2) + 0.0045 * math.cos(13.0 * ang - v * 3.1)
                r = max(0.018, r_base + pleat)
                # Centerline curves softly inward toward bed corner at top & bottom, hugging post at waist
                pull = math.exp(-((v - 0.58) / 0.26) ** 2)
                mx = _x * 0.87 + (_cx - _x * 0.87) * pull - _sx * 0.025 * (1.0 - pull) * (1.0 - v)
                my = _y * 0.91 + (_cy - _y * 0.91) * pull - _sy * 0.030 * (1.0 - pull) * (1.0 - v)
                return (mx + math.cos(ang) * r, my + math.sin(ang) * r, z + 0.012 * v * math.sin(5.0 * ang + _sd))

            mn.append(_sculpted_sheer_grid(f"TulleSwag_{sx:+.0f}_{sy:+.0f}", 28, 22, swag_fn, "TulleSheer"))

            # Woven pale-blue cotton tie-back ribbon wrapped around waist cinch + bow loops & hanging tails!
            tie_pts = [(cinch_x + math.cos(k * math.tau / 20) * 0.044, cinch_y + math.sin(k * math.tau / 20) * 0.044, cinch_z) for k in range(20)]
            mn.append(H.pipe(f"NetTieBand_{sx:+.0f}_{sy:+.0f}", tie_pts, 0.0085, "linen_hospital", res=5, cyclic=True))
            # Bow knot & twin dangling ribbon tails facing slightly inward
            bx_in, by_in = cinch_x - sx * 0.044, cinch_y - sy * 0.032
            mn.append(H.sphere(f"NetTieKnot_{sx:+.0f}_{sy:+.0f}", (bx_in, by_in, cinch_z), (0.022, 0.022, 0.020), "linen_hospital", seg=12, rings=8))
            for ts in (-1, 1):
                mn.append(H.pipe(f"NetTieTail_{sx:+.0f}_{sy:+.0f}_{ts:+d}", [
                    (bx_in, by_in, cinch_z),
                    (bx_in - sx * 0.018 + ts * 0.014, by_in - sy * 0.016, cinch_z - 0.055),
                    (bx_in - sx * 0.024 + ts * 0.026, by_in - sy * 0.010, cinch_z - 0.135),
                ], 0.0055, "linen_hospital", res=4))

    # Rectangular stainless top frame bars + corner cross sleeves
    for sx in (-1.0, 1.0):
        mn.append(H.cyl(f"NetLongBar_{sx:+.0f}", (sx * px, -py, z1), (sx * px, py, z1), 0.0095, "inox_brushed", seg=14))
    for sy in (-1.0, 1.0):
        mn.append(H.cyl(f"NetCrossBar_{sy:+.0f}", (-px, sy * py, z1), (px, sy * py, z1), 0.0095, "inox_brushed", seg=14))

    # AAA SOFT CATENARY-SAGGING SHEER TULLE CANOPY ROOF (replaces thick 2.4cm cardboard box!)
    def roof_fn(u, v):
        x = (u - 0.5) * (px * 1.98)
        y = (v - 0.5) * (py * 1.98)
        sag = -0.058 * math.sin(u * math.pi) * math.sin(v * math.pi)
        ripple = 0.006 * math.sin(u * 19.0 + v * 11.0) * math.sin(u * math.pi) * math.sin(v * math.pi)
        return (x, y, z1 + 0.006 + sag + ripple)

    mn.append(_sculpted_sheer_grid("TulleRoofSheer", 22, 34, roof_fn, "TulleSheer"))

    # AAA SOFT SCALLOPED & PLEATED SHEER SIDE/END VALANCES (gently arched up in middle & draped to corners!)
    for sx in (-1.0, 1.0):
        def side_val(u, v, _sx=sx):
            y = (u - 0.5) * (py * 1.96)
            # Valance hangs deeper near corners (0.28m) and arches gracefully up in the center (0.15m) with fine pleats!
            arch = 0.155 + 0.125 * ((2.0 * u - 1.0) ** 2)
            pleat_x = (0.008 + 0.016 * v) * math.sin(u * math.pi * 16.0 + _sx * 0.7)
            x = _sx * (px + 0.006) + pleat_x
            z = z1 - v * arch + 0.009 * v * math.sin(u * math.pi * 12.0)
            return (x, y, z)
        mn.append(_sculpted_sheer_grid(f"TulleSideVal_{sx:+.0f}", 36, 10, side_val, "TulleSheer"))

    for sy in (-1.0, 1.0):
        def end_val(u, v, _sy=sy):
            x = (u - 0.5) * (px * 1.96)
            arch = 0.175 + 0.115 * ((2.0 * u - 1.0) ** 2)
            pleat_y = (0.008 + 0.015 * v) * math.sin(u * math.pi * 10.0 + _sy * 1.1)
            y = _sy * (py + 0.006) + pleat_y
            z = z1 - v * arch + 0.008 * v * math.cos(u * math.pi * 8.0)
            return (x, y, z)
        mn.append(_sculpted_sheer_grid(f"TulleEndVal_{sy:+.0f}", 24, 10, end_val, "TulleSheer"))

    # 2. SedgeMatAndBlanketSet — Sculpted woven sedge mat w/ stitched red border + plump striped pillow + soft folded quilt!
    sm = []
    def mat_pos(u, v):
        x = (u - 0.5) * 0.83
        y = (v - 0.5) * 1.84
        wave = 0.0045 * math.sin(u * 13.0 + v * 9.0) * math.sin(u * math.pi)
        curl = 0.007 * (abs(2.0 * u - 1.0) ** 5 + abs(2.0 * v - 1.0) ** 6)
        return (x, y, 0.007 + wave + curl)
    sm.append(H.sculpted_grid("SedgeMatCore", 20, 32, mat_pos, "laminate_oak", thickness=0.010))
    sm.append(pq("SedgeMatTop", 0, 0, 0.015, 0.81, 1.81, UV_SEDGE_MAT, "+Z"))
    # Stitched red woven cloth end borders on head & foot of sedge mat
    for ey in (-0.915, 0.915):
        sm.append(H.box(f"SedgeRedTrim_{ey:+.2f}", (0.0, ey, 0.012), (0.835, 0.032, 0.014), "vn_plastic_red", bevel=0.004))
    # Plump sculpted blue-and-white striped Vietnamese hospital pillow w/ realistic head dent!
    def vn_pil(u, v):
        x = (u - 0.5) * 0.52
        y = 0.67 + (v - 0.5) * 0.32
        ex, ey = math.sin(u * math.pi), math.sin(v * math.pi)
        loft = 0.092 * (ex * ey) ** 0.56
        dent = -0.024 * math.exp(-((x / 0.13) ** 2 + ((y - 0.67) / 0.09) ** 2))
        return (x, y, 0.020 + loft + dent + 0.004 * math.sin(u * 14.0 + v * 10.0) * ex * ey)
    sm.append(H.sculpted_grid("VNStripedPillow", 26, 18, vn_pil, "vn_striped_cloth", thickness=0.026))
    # Soft sculpted layered folded cotton quilt at foot (-Y)
    def quilt_fold(u, v, z0_q, w_q, d_q, h_q, phase):
        x = (u - 0.5) * w_q
        y = -0.65 + (v - 0.5) * d_q
        ex, ey = math.sin(u * math.pi), math.sin(v * math.pi)
        puff = h_q * (ex * ey) ** 0.42
        crease = 0.006 * math.sin(u * 12.0 + v * 9.0 + phase) * ex * ey
        return (x, y, z0_q + puff + crease)
    sm.append(H.sculpted_grid("VNQuiltFoldBot", 22, 14, lambda u, v: quilt_fold(u, v, 0.018, 0.75, 0.42, 0.056, 0.2), "linen_hospital", thickness=0.022))
    sm.append(H.sculpted_grid("VNQuiltFoldTop", 22, 14, lambda u, v: quilt_fold(u, v, 0.068, 0.70, 0.37, 0.048, 1.7), "vn_striped_cloth", thickness=0.020))

    # 3. VietnameseThermosAndTiffin — AAA 2005 bedside care set (Tabletop pivot Z=0)
    tt = []
    tx, ty = -0.15, 0.02
    tt.append(H.lathe("ThermosBase", [(0, 0), (0.069, 0), (0.071, 0.008), (0.069, 0.024), (0, 0.024)], (tx, ty, 0), "inox_brushed", seg=28))
    tt.append(H.cyl("ThermosBody", (tx, ty, 0.022), (tx, ty, 0.285), 0.0675, "enamel_red", seg=32))
    for ang_deg in (0, 90, 180, 270):
        rad = math.radians(ang_deg)
        fx = tx + math.sin(rad) * 0.0688
        fy = ty - math.cos(rad) * 0.0688
        normal_s = {0: "-Y", 180: "+Y", 90: "+X", 270: "-X"}[ang_deg]
        tt.append(pq(f"ThermosWrap_{ang_deg}", fx, fy, 0.154, 0.096, 0.22, UV_THERMOS_WRAP, normal_s))
    tt.append(H.lathe("ThermosShoulder", [
        (0.068, 0.284), (0.067, 0.295), (0.052, 0.324), (0.045, 0.332), (0, 0.332)
    ], (tx, ty, 0), "inox_brushed", seg=28))
    tt.append(H.lathe("ThermosCupLid", [
        (0.0465, 0.324), (0.045, 0.368), (0.041, 0.376), (0, 0.376)
    ], (tx, ty, 0), "vn_plastic_red", seg=26))
    tt.append(H.pipe("ThermosHandle", [
        (tx + 0.065, ty, 0.275), (tx + 0.114, ty, 0.262), (tx + 0.118, ty, 0.112), (tx + 0.065, ty, 0.095)
    ], 0.009, "vn_plastic_red", res=6))
    # 3-Tier Stainless Tiffin Carrier w/ rolled bead rims & spring side locking latches
    cx, cy = 0.03, 0.06
    for tier in range(3):
        zt = 0.004 + tier * 0.064
        tt.append(H.cyl(f"TiffinTier_{tier}", (cx, cy, zt), (cx, cy, zt + 0.060), 0.068, "inox_brushed", seg=28))
        tt.append(H.cyl(f"TiffinRim_{tier}", (cx, cy, zt + 0.056), (cx, cy, zt + 0.064), 0.0715, "inox_brushed", seg=28, bevel=0.0015))
    tt.append(H.lathe("TiffinLid", [(0.072, 0.194), (0.071, 0.208), (0.063, 0.216), (0, 0.218)], (cx, cy, 0), "inox_brushed", seg=28))
    for sx in (-0.075, 0.075):
        tt.append(H.box(f"TiffinStrap_{sx:+.3f}", (cx + sx, cy, 0.115), (0.011, 0.020, 0.228), "inox_brushed", bevel=0.0025))
    tt.append(H.pipe("TiffinBail", [
        (cx - 0.075, cy, 0.226), (cx - 0.056, cy, 0.270), (cx + 0.056, cy, 0.270), (cx + 0.075, cy, 0.226)
    ], 0.0072, "vn_plastic_blue", res=5))
    # Slatted lattice blue plastic care basket (real perforated ribs + top rolled rim + handles!)
    bx, by = 0.16, -0.08
    tt.append(H.box("BasketFloor", (bx, by, 0.007), (0.22, 0.17, 0.014), "vn_plastic_blue", bevel=0.004))
    tt.append(H.box("BasketRimTop", (bx, by, 0.102), (0.236, 0.186, 0.014), "vn_plastic_blue", bevel=0.004))
    for k in range(5):
        lx = bx - 0.09 + k * 0.045
        for sy in (-0.084, 0.084):
            tt.append(H.box(f"BasketPostY_{k}_{sy:+.3f}", (lx, by + sy, 0.054), (0.014, 0.010, 0.094), "vn_plastic_blue", bevel=0.0025))
    for k in range(4):
        ly = by - 0.066 + k * 0.044
        for sx in (-0.109, 0.109):
            tt.append(H.box(f"BasketPostX_{k}_{sx:+.3f}", (bx + sx, ly, 0.054), (0.010, 0.014, 0.094), "vn_plastic_blue", bevel=0.0025))
    for hz in (0.036, 0.068):
        for sy in (-0.084, 0.084):
            tt.append(H.box(f"BasketBandY_{hz:.3f}_{sy:+.3f}", (bx, by + sy, hz), (0.226, 0.008, 0.012), "vn_plastic_blue", bevel=0.002))
        for sx in (-0.109, 0.109):
            tt.append(H.box(f"BasketBandX_{hz:.3f}_{sx:+.3f}", (bx + sx, by, hz), (0.008, 0.176, 0.012), "vn_plastic_blue", bevel=0.002))
    tt.append(H.cyl("MilkCan", (bx - 0.048, by + 0.02, 0.015), (bx - 0.048, by + 0.02, 0.098), 0.036, "yellow_hazard", seg=22, bevel=0.002))
    tt.append(pq("MilkCanLbl", bx - 0.048, by - 0.018, 0.056, 0.056, 0.068, UV_MILK_LABEL, "-Y"))
    tt.append(H.sphere("OrangeA", (bx + 0.036, by + 0.028, 0.048), (0.064, 0.064, 0.060), "vn_citrus_orange", seg=18, rings=12))
    tt.append(H.sphere("OrangeB", (bx + 0.052, by - 0.028, 0.046), (0.060, 0.060, 0.056), "vn_citrus_orange", seg=18, rings=12))
    tt.append(H.lathe("CareMug", [(0, 0.015), (0.031, 0.015), (0.033, 0.092), (0.035, 0.095), (0.029, 0.095), (0.028, 0.022), (0, 0.022)], (bx - 0.044, by - 0.042, 0), "enamel_white_clinic", seg=22))

    # 4. PlasticStoolStackVN — AAA Vietnamese Injection-Molded Plastic Stools (true oval finger hole, L-ribbed splayed legs!)
    ps = []
    ps.extend(_make_molded_vn_stool("StoolSolo", -0.20, -0.02, 0.0, "vn_plastic_blue", yaw_deg=11.0))
    ps.extend(_make_molded_vn_stool("StoolStack0", 0.19, 0.03, 0.0, "vn_plastic_red", yaw_deg=-5.0))
    ps.extend(_make_molded_vn_stool("StoolStack1", 0.19, 0.03, 0.105, "vn_plastic_blue", yaw_deg=2.5))

    # 5. FoldingCaregiverCot — Detailed folded tubular scissor-hinged cot w/ canvas folds, rolled sedge mat & flared basin
    fc = []
    tilt = math.radians(-8.0)
    # Sculpted taut striped canvas sling with hem folds & tubular edge loops
    def cot_canvas(u, v):
        x = -0.16 + (u - 0.5) * 0.60
        z = 0.09 + v * 0.90
        y_tilt = -0.14 + z * 0.138
        sag = -0.016 * math.sin(u * math.pi) * math.sin(v * math.pi) + 0.004 * math.sin(v * 24.0 + u * 6.0)
        return (x, y_tilt + sag, z)
    fc.append(H.sculpted_grid("CotCanvas", 18, 28, cot_canvas, "vn_striped_cloth", thickness=0.016))
    for sx in (-0.47, 0.15):
        fc.append(H.cyl(f"CotRail_{sx:+.2f}", (sx, -0.16, 0.03), (sx, -0.035, 1.04), 0.0145, "inox_brushed", seg=16))
        fc.append(H.cyl(f"CotFootCap_{sx:+.2f}", (sx, -0.163, 0.0), (sx, -0.158, 0.036), 0.017, "rubber", seg=14))
        # Folded rear support legs + bolted scissor hinge brackets
        fc.append(H.cyl(f"CotFoldLeg_{sx:+.2f}", (sx, -0.11, 0.04), (sx, -0.06, 0.58), 0.012, "inox_brushed", seg=12))
        fc.append(H.box(f"CotHinge_{sx:+.2f}", (sx, -0.095, 0.54), (0.028, 0.044, 0.046), "steel_dark", bevel=0.003))
        fc.append(H.cyl(f"CotPivotBolt_{sx:+.2f}", (sx - 0.018, -0.095, 0.54), (sx + 0.018, -0.095, 0.54), 0.005, "inox_brushed", seg=10))
    for sz in (0.14, 0.52, 0.98):
        fc.append(H.cyl(f"CotCross_{sz:.2f}", (-0.47, -0.14 + sz * 0.105, sz), (0.15, -0.14 + sz * 0.105, sz), 0.0125, "inox_brushed", seg=14))
    # Rolled red-bordered sedge mat with spiral end layers & braided ties
    fc.append(H.cyl("RolledMat", (0.26, -0.12, 0.01), (0.24, -0.06, 0.88), 0.062, "laminate_oak", seg=24, bevel=0.005))
    fc.append(H.cyl("RolledMatCore", (0.242, -0.066, 0.86), (0.239, -0.058, 0.885), 0.044, "laminate_oak", seg=18))
    for rz in (0.22, 0.64):
        fc.append(H.cyl(f"MatTie_{rz:.2f}", (0.255 - rz * 0.02, -0.105 + rz * 0.06, rz),
                        (0.253 - rz * 0.02, -0.10 + rz * 0.06, rz + 0.026), 0.0665, "vn_plastic_red", seg=22, bevel=0.002))
    # Smooth 36-seg flared red plastic washbasin w/ ergonomic rolled outer lip & sculpted cloth towel
    basin_prof = [(0.0, 0.0), (0.135, 0.0), (0.146, 0.012), (0.184, 0.128), (0.200, 0.138), (0.202, 0.130), (0.194, 0.122), (0.174, 0.124), (0.128, 0.012), (0.0, 0.012)]
    fc.append(H.lathe("LaundryBasin", basin_prof, (0.44, -0.24, 0.0), "vn_plastic_red", seg=36))
    fc.append(H.sculpted_grid("BasinTowel", 18, 16,
                              lambda u, v: (0.44 + (u - 0.5) * 0.23, -0.24 + (v - 0.5) * 0.19,
                                            0.036 + 0.044 * math.sin(u * math.pi) * math.sin(v * math.pi) + 0.008 * math.sin(u * 14.0 + v * 11.0)),
                              "linen_hospital", thickness=0.014))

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
    # Left: White/ivory 5-speed ceiling fan regulator box w/ stepped shroud, cooling slots, knurled rotary knob & brass screws
    fr.append(H.box("FanRegBack", (-0.10, -0.008, 0.0), (0.124, 0.016, 0.174), "rubber", bevel=0.003))
    fr.append(H.box("FanRegBody", (-0.10, -0.036, 0.0), (0.115, 0.064, 0.165), "enamel_white_clinic", bevel=0.008))
    for slot_z in (-0.065, -0.052, 0.052, 0.065):
        fr.append(H.box(f"RegVent_{slot_z:+.3f}", (-0.10, -0.038, slot_z), (0.118, 0.022, 0.004), "rubber", bevel=0.001))
    fr.append(pq("FanRegDial", -0.10, -0.069, 0.0, 0.098, 0.145, UV_FAN_REG, "-Y"))
    # Stepped Bakelite knob + fluted grip ribs + brass cap
    fr.append(H.lathe("FanRegKnobBase", ((0, 0), (0.024, 0), (0.024, 0.008), (0.020, 0.016), (0.018, 0.032), (0.014, 0.035), (0, 0.035)),
                      (-0.10, -0.068, -0.015), "plastic_black", seg=28, rot=(math.radians(90), 0, 0)))
    for rk in range(8):
        ra = rk * (math.tau / 8.0)
        fr.append(H.box(f"KnobRib_{rk}", (-0.10 + math.cos(ra) * 0.019, -0.086, -0.015 + math.sin(ra) * 0.019),
                        (0.004, 0.020, 0.004), "plastic_black", bevel=0.001, rot=(0, ra, 0)))
    fr.append(H.cyl("KnobCenterCap", (-0.10, -0.102, -0.015), (-0.10, -0.105, -0.015), 0.008, "brass", seg=18))
    fr.append(H.box("FanRegPtr", (-0.10, -0.098, -0.002), (0.009, 0.014, 0.044), "plastic_black", bevel=0.002, rot=(0, math.radians(32), 0)))
    # Right: Classic wooden/Bakelite surface electrical switchboard w/ porcelain fuse bridge, twin toggles & 2-pin sockets
    fr.append(H.box("SwitchPlank", (0.10, -0.016, 0.0), (0.21, 0.032, 0.165), "ext_ironwood_wet", bevel=0.006))
    for bx in (0.012, 0.188):
        for bz in (-0.068, 0.068):
            fr.append(H.cyl(f"PlankScrew_{bx:.2f}_{bz:+.2f}", (bx, -0.031, bz), (bx, -0.037, bz), 0.005, "brass", seg=14))
    fr.append(H.box("CeramicFuseBase", (0.04, -0.038, 0.035), (0.046, 0.024, 0.072), "enamel_white_clinic", bevel=0.004))
    fr.append(H.box("CeramicFuseBridge", (0.04, -0.056, 0.035), (0.034, 0.024, 0.050), "enamel_white_clinic", bevel=0.005))
    fr.append(H.cyl("FuseGrip", (0.04, -0.068, 0.035), (0.04, -0.074, 0.035), 0.009, "brass", seg=16))
    for sx in (0.11, 0.16):
        fr.append(H.box(f"RockerBase_{sx:.2f}", (sx, -0.038, 0.035), (0.038, 0.022, 0.052), "plastic_ivory", bevel=0.004))
        fr.append(H.box(f"RockerKey_{sx:.2f}", (sx, -0.053, 0.035), (0.018, 0.014, 0.028), "enamel_white_clinic", bevel=0.003, rot=(math.radians(10), 0, 0)))
        fr.append(H.cyl(f"SwitchScrew_{sx:.2f}", (sx, -0.048, 0.014), (sx, -0.052, 0.014), 0.003, "brass", seg=12))
    fr.append(H.box("WallOutletVN", (0.10, -0.040, -0.042), (0.115, 0.024, 0.050), "plastic_ivory", bevel=0.004))
    for ox in (0.072, 0.128):
        fr.append(H.cyl(f"OutletWell_{ox:.2f}", (ox, -0.049, -0.042), (ox, -0.054, -0.042), 0.016, "enamel_white_clinic", seg=20))
        for pin_d in (-0.007, 0.007):
            fr.append(H.cyl(f"PinHole_{ox:.2f}_{pin_d:+.3f}", (ox + pin_d, -0.053, -0.042), (ox + pin_d, -0.056, -0.042), 0.0028, "rubber", seg=12))
    # Surface PVC/galv vertical conduit rising up wall + 3 saddle pipe clamps & junction bell
    fr.append(H.cyl("RegConduit", (-0.02, -0.014, 0.082), (-0.02, -0.014, 1.05), 0.011, "enamel_white_clinic", seg=16))
    fr.append(H.cyl("RegConduitB", (0.035, -0.014, 0.082), (0.035, -0.014, 1.05), 0.009, "galv_conduit", seg=14))
    for cz in (0.24, 0.58, 0.92):
        fr.append(H.box(f"ConduitClamp_{cz:.2f}", (0.008, -0.016, cz), (0.095, 0.022, 0.018), "inox_brushed", bevel=0.003))
        for csx in (-0.040, 0.056):
            fr.append(H.cyl(f"ClampScrew_{cz:.2f}_{csx:+.2f}", (csx, -0.018, cz), (csx, -0.028, cz), 0.0032, "brass", seg=10))

    # 8. BalconyClotheslineLaundry — Iconic K-C inpatient balcony drying line w/ sculpted hanging garments & towels (Floor Z=0)
    cl = []
    for sx in (-1.35, 1.35):
        cl.append(H.cyl(f"LinePost_{sx:+.2f}", (sx, 0.0, 0.0), (sx, 0.0, 1.56), 0.015, "galv_conduit", seg=16))
        cl.append(H.cyl(f"PostBase_{sx:+.2f}", (sx, 0.0, 0.0), (sx, 0.0, 0.028), 0.045, "galv_conduit", seg=18))
        cl.append(H.cyl(f"PostCap_{sx:+.2f}", (sx, 0.0, 1.55), (sx, 0.0, 1.58), 0.019, "rubber", seg=14))
    cl.append(H.pipe("ClothesWire", [
        (-1.35, 0.0, 1.52), (-0.65, 0.0, 1.44), (0.0, 0.0, 1.41), (0.65, 0.0, 1.44), (1.35, 0.0, 1.52)
    ], 0.0045, "inox_brushed", res=8))
    hangers = [
        (-0.88, 1.18, 0.44, 0.56, "vn_striped_cloth", 0.0),
        (-0.34, 1.12, 0.34, 0.64, "vn_striped_cloth", 1.1),
        (0.18,  1.22, 0.32, 0.44, "doctor_blouse",    2.2),
        (0.58,  1.23, 0.28, 0.40, "linen_hospital",   3.1),
        (0.96,  1.25, 0.30, 0.42, "vn_striped_cloth", 4.3),
    ]
    for idx, (hx, hz, hw, hh, hmat, ph) in enumerate(hangers):
        def _cloth(u, v, cx=hx, cz=hz, w=hw, h=hh, p0=ph):
            # Top edge clipped taut to wire (v=1), lower hem swaying organically in humid night breeze!
            sway = (1.0 - v) ** 1.35
            lx = (u - 0.5) * w * (1.0 + 0.08 * sway)
            ly = 0.024 * math.sin(u * math.tau * 2.0 + p0) * sway + 0.036 * sway * math.cos(p0)
            lz = (v - 0.5) * h - 0.015 * math.sin(u * math.pi) * (1.0 - v)
            return (cx + lx, ly, cz + lz)
        cl.append(H.sculpted_grid(f"HangCloth_{idx}", 10, 10, _cloth, hmat, thickness=0.007))
        for px_off in (-hw * 0.32, hw * 0.32):
            cl.append(H.box(f"Peg_{idx}_{px_off:+.2f}", (hx + px_off, 0.0, hz + hh * 0.5 + 0.012), (0.014, 0.022, 0.046),
                            "vn_plastic_red" if idx % 2 == 0 else "plastic_blue", bevel=0.003))
    cl.append(H.cyl("BalconyBucket", (-0.62, -0.14, 0.0), (-0.62, -0.14, 0.28), 0.12, "plastic_blue", seg=26, r2=0.145))
    cl.append(H.pipe("BucketBail", [(-0.76, -0.14, 0.26), (-0.62, -0.26, 0.34), (-0.48, -0.14, 0.26)], 0.004, "inox_brushed", res=8))
    cl.append(H.lathe("BalconyBasin", basin_prof, (0.48, -0.12, 0.0), "vn_plastic_red", seg=28))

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

    # 3. DoctorDeskGlassMatAndTea — AAA Glass desk pad w/ corner clips + rattan teapot + lathe cups + stamps + BHYT stack (Tabletop Z=0)
    k_ad = AD.Kit("hero")
    dt = []
    # Desk glass sheet pressing internal hospital phone list w/ 4 chrome corner bumper clips
    dt.append(H.box("DeskGlassMat", (-0.12, -0.02, 0.006), (0.64, 0.40, 0.010), "saline_glass", bevel=0.003, seg=2))
    for sx in (-0.435, 0.195):
        for sy in (-0.215, 0.175):
            dt.append(H.box(f"GlassClip_{sx:+.3f}_{sy:+.3f}", (sx, sy, 0.008), (0.028, 0.028, 0.016), "inox_brushed", bevel=0.003, seg=2))
    dt.append(pq("DeskPhoneSheet", -0.12, -0.02, 0.0125, 0.42, 0.32, UV_DESK_PHONE, "+Z"))
    # Stack of pink 2005 BHYT Outpatient Exam Booklets (3 staggered fanned layers) + pen + hinged inkpad + turned stamp
    for bi in range(3):
        dt.append(H.box(f"ExamBook_{bi}", (-0.34 + bi * 0.004, 0.14 - bi * 0.003, 0.008 + bi * 0.014),
                        (0.152, 0.212, 0.013), "paper", bevel=0.002, rot=(0, 0, -0.05 + bi * 0.04)))
    dt.append(pq("ExamBookTop", -0.332, 0.134, 0.0445, 0.145, 0.205, UV_EXAM_BOOK, "+Z"))
    dt.append(H.cyl("DeskBallPen", (-0.22, -0.14, 0.017), (-0.08, -0.08, 0.017), 0.005, "vn_enamel_blue", seg=14))
    dt.append(H.cyl("DeskPenTip", (-0.08, -0.08, 0.017), (-0.062, -0.072, 0.017), 0.005, "inox_brushed", seg=12, r2=0.0012))
    dt.append(H.box("RedInkPadBase", (-0.14, 0.16, 0.010), (0.114, 0.076, 0.016), "enamel_red", bevel=0.004, seg=2))
    dt.append(H.box("RedInkPadLid", (-0.14, 0.16, 0.020), (0.110, 0.072, 0.008), "enamel_red", bevel=0.003, seg=2))
    dt.append(H.lathe("WoodStamp", [
        (0.0, 0.0), (0.024, 0.0), (0.024, 0.014), (0.014, 0.022), (0.011, 0.052),
        (0.018, 0.066), (0.016, 0.078), (0.0, 0.082)
    ], (-0.04, 0.16, 0.0), "ext_ironwood_wet", seg=22))
    # Iconic Vietnamese rattan-basket insulated teapot (Ấm tích ủ trà giỏ mây) + 3 lathe porcelain cups w/ saucers on tray!
    rx, ry = 0.30, 0.02
    dt.append(H.box("TeaTrayBase", (rx, ry, 0.006), (0.33, 0.25, 0.010), "vn_enamel_blue", bevel=0.004, seg=2))
    AD.rect_ring(k_ad, dt, "TeaTrayRim", rx, ry, 0.016, 0.336, 0.256, 0.014, 0.016, "vn_enamel_blue", bevel=0.003, seg=2, side="Z")
    # Sculpted woven rattan cozy with horizontal rattan hoops, lid & brass bail handle!
    dt.append(H.lathe("RattanCozy", [
        (0.0, 0.014), (0.084, 0.014), (0.092, 0.036), (0.090, 0.165), (0.084, 0.210),
        (0.076, 0.218), (0.062, 0.218), (0.062, 0.202), (0.0, 0.202)
    ], (rx - 0.065, ry + 0.01, 0.0), "vn_wicker_rattan", seg=28))
    for rz in (0.045, 0.095, 0.145, 0.195):
        dt.append(H.cyl(f"RattanHoop_{rz:.3f}", (rx - 0.065, ry + 0.01, rz - 0.006), (rx - 0.065, ry + 0.01, rz + 0.006), 0.093, "vn_wicker_rattan", seg=24))
    dt.append(H.pipe("RattanBail", [
        (rx - 0.065, ry - 0.085, 0.195), (rx - 0.065, ry - 0.068, 0.278),
        (rx - 0.065, ry + 0.010, 0.296), (rx - 0.065, ry + 0.088, 0.278), (rx - 0.065, ry + 0.105, 0.195)
    ], 0.0075, "brass", res=6))
    dt.append(H.lathe("TeapotLidTop", [
        (0.056, 0.212), (0.054, 0.228), (0.032, 0.238), (0.014, 0.244), (0.016, 0.256), (0.0, 0.258)
    ], (rx - 0.065, ry + 0.01, 0.0), "vn_ceramic_floral", seg=24))
    dt.append(H.pipe("TeapotSpout", [
        (rx - 0.135, ry + 0.01, 0.125), (rx - 0.165, ry + 0.01, 0.155), (rx - 0.184, ry + 0.01, 0.200)
    ], 0.012, "vn_ceramic_floral", res=6))
    cup_prof = [(0, 0.014), (0.019, 0.014), (0.025, 0.024), (0.029, 0.064), (0.026, 0.064), (0.022, 0.022), (0, 0.022)]
    saucer_prof = [(0, 0.011), (0.026, 0.011), (0.042, 0.019), (0.040, 0.021), (0.024, 0.015), (0, 0.015)]
    for cy_off in (-0.068, 0.0, 0.068):
        dt.append(H.lathe(f"TeaSaucer_{cy_off:+.2f}", saucer_prof, (rx + 0.085, ry + cy_off, 0.0), "vn_ceramic_floral", seg=24))
        dt.append(H.lathe(f"TeaCup_{cy_off:+.2f}", cup_prof, (rx + 0.085, ry + cy_off, 0.003), "vn_ceramic_floral", seg=24))

    # 4. StainlessDoctorStool — AAA round 4-leg stainless patient/doctor exam stool (Floor Z=0, H=0.50m)
    ss = []
    # Smooth 36-seg contoured vinyl cushion w/ perimeter piping bead, stainless dish pan & threaded screw spindle!
    ss.append(H.lathe("StoolCushion", [
        (0.0, 0.464), (0.166, 0.464), (0.172, 0.474), (0.172, 0.498),
        (0.160, 0.514), (0.115, 0.520), (0.0, 0.522)
    ], (0, 0, 0), "vn_enamel_blue", seg=36))
    ss.append(H.lathe("StoolRim", [
        (0.0, 0.440), (0.158, 0.442), (0.172, 0.452), (0.172, 0.468), (0.164, 0.468), (0.0, 0.460)
    ], (0, 0, 0), "inox_brushed", seg=36))
    ss.append(H.cyl("StoolSpindle", (0, 0, 0.305), (0, 0, 0.445), 0.020, "satin_inox", seg=20))
    ss.append(H.cyl("StoolSpindleCol", (0, 0, 0.355), (0, 0, 0.388), 0.032, "inox_brushed", seg=20, bevel=0.003))
    for k in range(4):
        a = math.radians(k * 90 + 45)
        ca, sa = math.cos(a), math.sin(a)
        tx, ty = ca * 0.125, sa * 0.125
        bx, by = ca * 0.185, sa * 0.185
        ss.append(H.cyl(f"StoolLeg_{k}", (tx, ty, 0.448), (bx, by, 0.026), 0.0135, "inox_brushed", seg=18))
        ss.append(H.cyl(f"StoolLegCol_{k}", (tx, ty, 0.422), (tx, ty, 0.452), 0.019, "inox_brushed", seg=16))
        ss.append(H.cyl(f"StoolStrut_{k}", (0, 0, 0.370), (ca * 0.145, sa * 0.145, 0.355), 0.010, "inox_brushed", seg=12))
        ss.append(H.lathe(f"StoolTip_{k}", [
            (0.0, 0.0), (0.020, 0.0), (0.021, 0.008), (0.017, 0.030), (0.0, 0.030)
        ], (bx, by, 0.0), "rubber", seg=18))
    # Dual welded circular stainless footrest rings (Z=0.16m & Z=0.22m)
    for rz, rr in ((0.165, 0.162), (0.235, 0.152)):
        pts = [(math.cos(s / 32.0 * math.tau) * rr, math.sin(s / 32.0 * math.tau) * rr, rz) for s in range(32)]
        ss.append(H.pipe(f"StoolFootRing_{rz:.3f}", pts, 0.0095, "inox_brushed", res=4, cyclic=True))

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
    cal.append(H.box("CalBoard", (0, -0.012, 0.0), (0.31, 0.020, 0.50), "enamel_red", bevel=0.006, seg=2))
    AD.rect_ring(k_ad, cal, "CalGoldBorder", 0.0, -0.024, 0.0, 0.322, 0.512, 0.014, 0.014, "brass", bevel=0.003, seg=2, side="Y")
    # Top brass hanging eye loop & mounting nail + corner brass studs
    cal.append(H.pipe("CalHangRing", [
        (-0.024, -0.012, 0.252), (-0.018, -0.012, 0.284), (0.0, -0.012, 0.292),
        (0.018, -0.012, 0.284), (0.024, -0.012, 0.252)
    ], 0.0045, "brass", res=5))
    cal.append(H.cyl("CalWallNail", (0.0, 0.0, 0.284), (0.0, -0.024, 0.284), 0.0055, "steel_dark", seg=12))
    for sx in (-0.145, 0.145):
        for sz in (-0.238, 0.238):
            AD.rivet(k_ad, cal, f"CalCornerStud_{sx:+.3f}_{sz:+.3f}", (sx, -0.031, sz), (0, -1, 0), mat="brass", r=0.006, h=0.003, seg=10)
    # Metal tear-off binder clamp bar w/ 2 brass clamping thumb-nuts + thick layered fanned bloc paper sheets!
    cal.append(H.box("CalClampBar", (0, -0.044, 0.056), (0.254, 0.014, 0.022), "brass", bevel=0.003, seg=2))
    for bx in (-0.088, 0.088):
        AD.screw(k_ad, cal, f"CalClampNut_{bx:+.3f}", (bx, -0.052, 0.056), (0, -1, 0), mat="brass", r=0.007, h=0.004, seg=12)
    for si in range(5):
        y_off = -0.026 - si * 0.0045
        cal.append(H.box(f"CalLeafLayer_{si}", (0, y_off, -0.086), (0.246, 0.004, 0.274), "paper", bevel=0.001))
    # Subtle sculpted curled top paper sheet peeking out below clamp!
    def cal_curl_fn(u, v):
        x = (u - 0.5) * 0.244
        z = -0.222 + v * 0.270
        curl = -0.014 * ((1.0 - v) ** 2.2) * (0.4 + 0.6 * u)
        return (x, -0.045 + curl, z)
    cal.append(H.sculpted_grid("CalCurledTopLeaf", 12, 14, cal_curl_fn, "paper", thickness=0.002))
    cal.append(pq("CalFrontPrint", 0, -0.048, 0.0, 0.30, 0.485, (0.0, 0.0, 1.0, 1.0), "-Y", img="print:vn2005_calendar_2005"))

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
    k_ad = AD.Kit("hero")
    def make_framed_board(tag: str, w: float, h: float, depth: float, frame_mat: str, img_name: str, border: float = 0.036):
        objs = []
        objs.append(H.box(f"{tag}_WallGasket", (0, -0.002, 0), (w + 0.012, 0.004, h + 0.012), "rubber", bevel=0.001, seg=1))
        objs.append(H.box(f"{tag}_Back", (0, -depth * 0.5, 0), (w, depth, h), frame_mat, bevel=0.006, seg=2))
        # Double-stepped mitered perimeter molding frame + brass corner brackets & wall mounting cleats!
        AD.rect_ring(k_ad, objs, f"{tag}_OuterFrame", 0.0, -depth - 0.008, 0.0, w + 0.016, h + 0.016, border, 0.022,
                     frame_mat, bevel=0.005, seg=2, side="Y")
        AD.rect_ring(k_ad, objs, f"{tag}_InnerBead", 0.0, -depth - 0.012, 0.0, w - border * 1.65, h - border * 1.65, 0.010, 0.010,
                     "brass", bevel=0.002, seg=2, side="Y")
        for sx in (-1, 1):
            for sz in (-1, 1):
                cx = sx * (w * 0.5 - border * 0.45)
                cz = sz * (h * 0.5 - border * 0.45)
                objs.append(H.box(f"{tag}_CornerCap_{sx:+d}{sz:+d}", (cx, -depth - 0.014, cz), (border * 1.15, 0.014, border * 1.15),
                                  "brass", bevel=0.003, seg=2))
                AD.screw(k_ad, objs, f"{tag}_CornerScr_{sx:+d}{sz:+d}", (cx, -depth - 0.021, cz), (0, -1, 0),
                         mat="steel_dark", r=0.0055, h=0.003, slot_mat="brass", seg=10)
        # Perimeter retainer rivets & top/bottom wall anchor cleats
        n_mid = max(2, int(w / 0.55))
        for mi in range(n_mid):
            rx = -w * 0.36 + (w * 0.72) * (mi / max(1, n_mid - 1))
            for sz in (-1, 1):
                AD.rivet(k_ad, objs, f"{tag}_EdgeRiv_{mi}_{sz:+d}", (rx, -depth - 0.019, sz * (h * 0.5 - border * 0.45)),
                         (0, -1, 0), mat="brass", r=0.0045, h=0.0025, seg=8)
                objs.append(H.box(f"{tag}_WallCleat_{mi}_{sz:+d}", (rx, -0.006, sz * (h * 0.5 + 0.014)), (0.068, 0.012, 0.032),
                                  "inox_brushed", bevel=0.002, seg=1))
        objs.append(pq(f"{tag}_Face", 0, -depth - 0.005, 0, w - border * 1.9, h - border * 1.9, (0.0, 0.0, 1.0, 1.0), "-Y", img=f"print:{img_name}"))
        return objs

    # 1. RedSloganBannerLuongY ("LƯƠNG Y NHƯ TỪ MẪU" — 2.75 x 0.66m steel-framed crimson banner, Wall back Y=0)
    b_ly = make_framed_board("SloganLuongY", 2.75, 0.66, 0.045, "yellow_hazard", "vn2005_slogan_luong_y", border=0.032)

    # 2. RedSloganBannerSucKhoe ("TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH" — 2.60 x 0.62m crimson banner, Wall back Y=0)
    b_sk = make_framed_board("SloganSucKhoe", 2.60, 0.62, 0.045, "yellow_hazard", "vn2005_slogan_suc_khoe", border=0.032)

    # 3. TwelveMedicalEthicsBoard (12 ĐIỀU Y ĐỨC — 1.02 x 1.34m ironwood-framed display, Wall back Y=0)
    b_et = make_framed_board("TwelveEthics", 1.02, 1.34, 0.042, "ext_ironwood_wet", "vn2005_twelve_ethics", border=0.042)

    # 4. HospitalFeeTable2005Board (BẢNG GIÁ VIỆN PHÍ & BHYT 2005 — 1.68 x 1.12m aluminum-framed board, Wall back Y=0)
    b_fe = make_framed_board("FeeTable2005", 1.68, 1.12, 0.042, "inox_brushed", "vn2005_fee_table_bhyt", border=0.036)

    # 5. HealthEducationPosterPair — Triple-panel 2005 VN Health Poster Cluster w/ mitered frames & mounting rail
    hp = []
    hp.append(H.box("HP_WallRailTop", (0.0, -0.008, 0.36), (1.96, 0.016, 0.026), "inox_brushed", bevel=0.003, seg=2))
    hp.append(H.box("HP_WallRailBot", (0.0, -0.008, -0.36), (1.96, 0.016, 0.026), "inox_brushed", bevel=0.003, seg=2))
    for ox, ptag, pimg in (
        (-0.66, "Dengue",  "vn2005_poster_dengue"),
        (0.00,  "Vaccine", "vn2005_poster_vaccine"),
        (0.66,  "NoSmoke", "vn2005_visiting_nosmoke"),
    ):
        hp.append(H.box(f"HP_{ptag}_Back", (ox, -0.018, 0.0), (0.58, 0.028, 0.78), "vn_enamel_blue", bevel=0.005, seg=2))
        AD.rect_ring(k_ad, hp, f"HP_{ptag}_Frame", ox, -0.034, 0.0, 0.592, 0.792, 0.026, 0.018, "vn_enamel_blue",
                     bevel=0.004, seg=2, side="Y")
        for sx in (-1, 1):
            for sz in (-1, 1):
                AD.screw(k_ad, hp, f"HP_{ptag}_Scr_{sx:+d}{sz:+d}", (ox + sx * 0.282, -0.044, sz * 0.382),
                         (0, -1, 0), mat="inox_brushed", r=0.005, h=0.0025, seg=8)
        hp.append(pq(f"HP_{ptag}_Print", ox, -0.035, 0.0, 0.53, 0.73, (0.0, 0.0, 1.0, 1.0), "-Y", img=f"print:{pimg}"))

    # 6. WhitewashedTreeTrunkCollar — Sculpted fluted whitewashed tree trunk + 18 individual brick curb blocks (Floor Z=0)
    wt = []
    def trunk_fn(u, v):
        ang = u * math.tau
        z = v * 1.18
        # Organic flared root buttresses at base tapering smoothly up trunk with natural bark grooves!
        base_flare = 0.055 * ((1.0 - v) ** 2.4) * (0.65 + 0.35 * math.sin(5.0 * ang + 0.4))
        bark_flute = 0.010 * math.sin(9.0 * ang + v * 2.4) + 0.005 * math.cos(17.0 * ang - v * 3.8)
        r = 0.212 - 0.030 * v + base_flare + bark_flute
        return (math.cos(ang) * r, math.sin(ang) * r, z)
    wt.append(H.sculpted_grid("WhitewashTrunkSculpt", 32, 18, trunk_fn, "vn_whitewash_lime", thickness=0.014))
    # Mortar core bed + 18 individually laid bevelled red clay bricks around circular courtyard planter ring!
    wt.append(H.lathe("TreeCurbMortar", [(0.525, 0.0), (0.625, 0.0), (0.625, 0.152), (0.525, 0.152), (0.525, 0.0)],
                      (0, 0, 0.0), "vn_whitewash_lime", seg=32))
    for bi in range(18):
        ang = bi * math.tau / 18.0
        for row_i, bz in enumerate((0.042, 0.118)):
            a_b = ang + (row_i * math.tau / 36.0)
            bx, by = math.cos(a_b) * 0.585, math.sin(a_b) * 0.585
            wt.append(H.box(f"CurbBrick_{row_i}_{bi}", (bx, by, bz), (0.115, 0.190, 0.068),
                            "b1_soot_brick", bevel=0.005, seg=1, rot=(0, 0, a_b)))
    cap_prof = [(0.505, 0.155), (0.658, 0.155), (0.662, 0.172), (0.652, 0.190), (0.512, 0.190), (0.505, 0.172), (0.505, 0.155)]
    wt.append(H.lathe("TreeCurbLimeCap", cap_prof, (0, 0, 0.0), "vn_whitewash_lime", seg=36))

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
