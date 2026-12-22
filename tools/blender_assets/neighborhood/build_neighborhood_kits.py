"""An Sinh Surrounding Neighborhood & Urban Streetscape — Blender 4.5 Cycles PBR Kits (DEC-WORLD-09).

Builds & Cycles-bakes 7 authentic Vietnamese provincial hospital-district architectural, street-furniture,
and vehicle kits (1987-2012, 100% original AR03, LOD0-2 where applicable, paired B 2005 <-> R 2012):

  1. CTCC_URBAN_TubeHouse3F      -> URBAN_TubeHouse   (2048^2 B/R + UrbanWinWarmB/UrbanWinNightB/Glass)
     Twin 3-story 1995-2005 Vietnamese narrow shophouses (10.0 x 7.2 x 11.4m): offset heights, ground
     shopfront roller/accordion shutters + corrugated rain awnings, 2F concrete-baluster balcony + green
     wooden louvered doors, 3F loggia + iron 'chuồng cọp' security cage + laundry bar, rooftop stair
     penthouse, horizontal stainless water tanks on steel cradle, TV Yagi antenna, AC condensers.

  2. CTCC_URBAN_CornerHouse      -> URBAN_CornerHouse (2048^2 B/R + UrbanWinWarmB/UrbanWinNightB/Glass)
     Chamfered 45-deg street-intersection 3-story Vietnamese corner shophouse (9.6 x 9.6 x 10.8m):
     wrap-around corrugated awning over corner shopfront, ground corner column, 2F/3F wrap balconies,
     printed pharmacy fascia & illuminated corner vertical blade sign, rooftop heat-shield shed + tank.

  3. CTCC_URBAN_TileRoofHouse    -> URBAN_TileHouse   (2048^2 B/R + UrbanWinWarmB/Glass)
     Authentic Vietnamese 1980s-90s pitched terracotta tile-roof residential house cluster (9.6 x 7.6 x 6.4m):
     1.5-story front house + 1-story side kitchen wing, weathered ochre/limewash walls, sloped red clay
     tile roofs with ridge caps & eaves, wooden 4-leaf veranda doors, low brick front yard wall & iron gate.

  4. CTCC_URBAN_CollectiveBlock  -> URBAN_Collective  (2048^2 B/R + UrbanWinWarmB/UrbanWinNightB/Glass)
     4-story 1980s Vietnamese 'Khu tập thể' collective housing block (22.0 x 9.4 x 13.6m): central breeze-block
     stairwell tower, open-gallery corridors, organic protruding iron 'chuồng cọp' cages at varied depths,
     AC boxes, laundry poles, rooftop pitched tin heat-shield & concrete communal water tank.

  5. CTCC_URBAN_BusShelter       -> URBAN_BusShelter  (1024^2 B/R + Glass/UrbanShopGlowB)
     2005-2012 Vietnamese municipal bus shelter (4.2 x 1.55 x 2.78m): blue painted steel frame, curved
     translucent polycarbonate barrel canopy, 4-seat perforated stainless bench, printed 'TRẠM XE BUÝT ·
     BỆNH VIỆN ĐA KHOA AN SINH · TUYẾN 04 - 11' lightbox fascia, route map backboard & circular stop pole.

  6. CTCC_URBAN_StreetPropsKit   -> URBAN_StreetProps (2048^2 B/R + Glass/UrbanShopGlowB, separate_parts=True)
     8 independent reusable Vietnamese streetscape & sidewalk life props:
       - TrafficSignHospital   (QCVN 41 I.425 Hospital sign + 'CẤM BÓP CÒI' + 'PHỐ AN SINH' street plate)
       - TrafficSignSpeed30    (QCVN 41 P.127 30 km/h speed limit post)
       - AlleyArchSign         (5.4m steel arch portal 'NGÕ 14 PHỐ AN SINH' spanning opposite alley!)
       - SidewalkTeaStall      (Low wood tea table, Rạng Đông thermos, cups, 4 plastic stools & folded umbrella)
       - FoodVendorCart        (Stainless/glass night porridge & pho vendor cart w/ printed glass decal & warm bulb)
       - StreetUtilityCabinet  (Municipal LV power distribution cabinet + telecom box on concrete plinth)
       - TreeGrateCurb         (TCXDVN 362 1.35x1.35m concrete sidewalk tree pit curb w/ wet humus mound)
       - PublicTrashAndBlade   (Municipal dual-tone sidewalk trash bin + corner shop vertical blade sign post)

  7. CTCC_URBAN_StreetVehicles   -> URBAN_Vehicles    (2048^2 B/R + Glass/WarmGlow/CrimsonGlow, separate_parts=True)
     3 original 1995-2008 Vietnamese street vehicles (100% fictional AR03):
       - VintageSedan          (4.35m 1990s-2000s provincial sedan car w/ blue-silver body & plate 29B-408.15)
       - LightCargoTruck       (4.85m 1.25-ton blue-cab canvas-bed local delivery truck w/ plate 29C-118.42)
       - OldBicycle            (1.72m classic Vietnamese steel commuter bicycle w/ front basket & rear rack)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/neighborhood/build_neighborhood_kits.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
TOOLS_BLENDER = HERE.parent
for sub in ("", "loc02", "loc03", "hall_staff", "loc01", "campus_v2", "world_realism"):
    p = str(TOOLS_BLENDER / sub) if sub else str(TOOLS_BLENDER)
    if p not in sys.path:
        sys.path.insert(0, p)

import aaa_detail_lib as AD  # noqa: E402
import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import loc01_lib as L  # noqa: E402
import campus_v2_lib as V2  # noqa: E402
import build_exterior_realism_kit as EXT  # noqa: E402

ROOT = C.ROOT
SRC_DIR = ROOT / "ArtSource" / "Blender" / "Neighborhood"
RENDER_DIR = ROOT / "output" / "neighborhood-upgrade" / "blender-renders"
PRINT_DIR = ROOT / "ArtSource" / "Neighborhood" / "prints"
SRC_DIR.mkdir(parents=True, exist_ok=True)
RENDER_DIR.mkdir(parents=True, exist_ok=True)
PRINT_DIR.mkdir(parents=True, exist_ok=True)

H.SRC_DIR = SRC_DIR
H.RENDER_DIR = RENDER_DIR
H.PRINT_DIR = PRINT_DIR

# Register paired urban architectural emissive window/glow passthrough materials
# so exported FBX material slots match Unity PrepareMaterials() / ReportKey() / AgedKey() 1:1!
_URBAN_PASSTHROUGH = ("UrbanWinWarmB", "UrbanWinNightB", "UrbanShopGlowB")
C.PREVIEW_PALETTE.update({
    "UrbanWinWarmB":  ((0.98, 0.78, 0.44), 0.0, 0.25, None),
    "UrbanWinNightB": ((0.88, 0.94, 0.84), 0.0, 0.25, None),
    "UrbanShopGlowB": ((1.00, 0.84, 0.52), 0.0, 0.20, None),
})
_PREV_URBAN_GET_MAT = H.get_mat


def _urban_get_mat(kind: str):
    if kind in _URBAN_PASSTHROUGH:
        return C.get_material(kind)
    return _PREV_URBAN_GET_MAT(kind)


H.get_mat = _urban_get_mat


# --------------------------------------------------------------------------------------
# Calibrated Vietnamese Residential & Urban Procedural PBR Shaders (B 2005 <-> R 2012)
# --------------------------------------------------------------------------------------

def _k_clay_roof_tile(b, A, P, gv, rnd, edge, cav):
    """Weathered Vietnamese terracotta clay roof tiles (ngói đỏ đất nung cũ) w/ moss patina in R."""
    px, py, pz = b.sep(P)
    # Corrugated tile ribs along X + overlapping horizontal shingle courses along Y
    rib = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 34.0)), -1.0, 1.0)
    course = b.mapr(b.math("SINE", b.math("MULTIPLY", py, 24.0)), -1.0, 1.0)
    moss = b.mapr(b.noise(P, 3.8, 4, 0.68), 0.50, 0.78)
    soot = b.mapr(b.noise(P, 2.2, 4, 0.60), 0.35, 0.78)
    col_b = b.mix(H.srgb(0.42, 0.16, 0.10), H.srgb(0.54, 0.22, 0.13), rib)
    col_b = b.mix(col_b, H.srgb(0.24, 0.12, 0.08), b.math("MULTIPLY", soot, 0.35))
    col_r = b.mix(H.srgb(0.26, 0.11, 0.075), H.srgb(0.35, 0.15, 0.095), rib)
    col_r = b.mix(col_r, H.srgb(0.11, 0.14, 0.09), b.math("MULTIPLY", moss, 0.62))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.08, 0.06, 0.05), b.math("MULTIPLY", cav, 0.50))
    h = b.math("ADD", b.math("MULTIPLY", rib, 0.65), b.math("MULTIPLY", course, 0.35))
    return base, b.mixf(0.74, 0.60, A), 0.0, h, 0.42


def _k_stucco_cream_vn(b, A, P, gv, rnd, edge, cav):
    """Warm Vietnamese 1990s pale cream-peach residential lime stucco w/ tropical rain streaks."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 4.2, 4.2, 0.5), 2.8, 5, 0.65), 0.46, 0.78)
    broad = b.noise(P, 2.4, 4, 0.56)
    col_b = b.mix(H.srgb(0.72, 0.66, 0.54), H.srgb(0.80, 0.75, 0.63), b.mapr(broad, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.46, 0.43, 0.36), H.srgb(0.56, 0.52, 0.44), b.mapr(broad, 0.22, 0.78))
    col_r = b.mix(col_r, H.srgb(0.20, 0.21, 0.17), b.math("MULTIPLY", streaks, 0.62))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.16, 0.16, 0.14), b.math("MULTIPLY", cav, 0.44))
    return base, b.mixf(0.78, 0.66, A), 0.0, b.noise(P, 48.0, 4), 0.28


def _k_stucco_blue_vn(b, A, P, gv, rnd, edge, cav):
    """1995-2005 Vietnamese pastel sky-slate residential facade plaster."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 4.5, 4.5, 0.5), 2.8, 5, 0.65), 0.46, 0.78)
    broad = b.noise(P, 2.5, 4, 0.56)
    col_b = b.mix(H.srgb(0.52, 0.60, 0.66), H.srgb(0.62, 0.70, 0.75), b.mapr(broad, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.32, 0.38, 0.42), H.srgb(0.41, 0.47, 0.51), b.mapr(broad, 0.22, 0.78))
    col_r = b.mix(col_r, H.srgb(0.15, 0.18, 0.19), b.math("MULTIPLY", streaks, 0.64))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.12, 0.14, 0.15), b.math("MULTIPLY", cav, 0.44))
    return base, b.mixf(0.76, 0.64, A), 0.0, b.noise(P, 46.0, 4), 0.28


def _k_collective_plaster(b, A, P, gv, rnd, edge, cav):
    """Aged 1980s Vietnamese Khu Tập Thể weathered yellow-grey limewash concrete panel facade."""
    streaks = b.mapr(b.noise(L._streak_coord(b, P, 3.6, 3.6, 0.45), 2.4, 5, 0.68), 0.42, 0.78)
    broad = b.noise(P, 1.8, 4, 0.60)
    col_b = b.mix(H.srgb(0.54, 0.52, 0.43), H.srgb(0.64, 0.61, 0.50), b.mapr(broad, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.35, 0.35, 0.30), H.srgb(0.45, 0.44, 0.37), b.mapr(broad, 0.22, 0.78))
    col_r = b.mix(col_r, H.srgb(0.15, 0.17, 0.14), b.math("MULTIPLY", streaks, 0.72))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.12, 0.13, 0.11), b.math("MULTIPLY", cav, 0.50))
    return base, b.mixf(0.82, 0.70, A), 0.0, b.noise(P, 42.0, 4), 0.34


def _k_facade_ceramic_tile(b, A, P, gv, rnd, edge, cav):
    """1990s Vietnamese narrow glazed ceramic wall cladding tile (gạch thẻ ốp mặt tiền nâu/xanh)."""
    px, py, pz = b.sep(P)
    gx = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 42.0)), 0.85, 0.98)
    gz = b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 76.0)), 0.85, 0.98)
    grout = b.math("MAXIMUM", gx, gz)
    col_b = b.mix(H.srgb(0.32, 0.24, 0.20), H.srgb(0.46, 0.44, 0.40), grout)
    col_r = b.mix(H.srgb(0.22, 0.17, 0.15), H.srgb(0.28, 0.28, 0.26), grout)
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.26, 0.36, A), 0.04, grout, 0.24


def _k_louver_green(b, A, P, gv, rnd, edge, cav):
    """Classic Vietnamese dark emerald-green painted wooden louvered shutters (cửa gỗ chớp xanh)."""
    pz = b.sep(P)[2]
    slats = b.mapr(b.math("SINE", b.math("MULTIPLY", pz, 90.0)), -1.0, 1.0)
    col_b = b.mix(H.srgb(0.10, 0.30, 0.22), H.srgb(0.16, 0.40, 0.30), slats)
    col_r = b.mix(H.srgb(0.08, 0.20, 0.15), H.srgb(0.13, 0.28, 0.22), slats)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.05, 0.09, 0.07), b.math("MULTIPLY", cav, 0.45))
    return base, b.mixf(0.46, 0.60, A), 0.0, slats, 0.30


def _k_awning_red(b, A, P, gv, rnd, edge, cav):
    """Faded Vietnamese burgundy/terracotta corrugated shop awning (mái tôn đỏ cũ)."""
    px = b.sep(P)[0]
    rib = b.mapr(b.math("SINE", b.math("MULTIPLY", px, 50.0)), -1.0, 1.0)
    rust = b.mapr(b.noise(P, 5.5, 4, 0.65), 0.55, 0.80)
    col_b = b.mix(H.srgb(0.44, 0.14, 0.12), H.srgb(0.56, 0.20, 0.16), rib)
    col_r = b.mix(H.srgb(0.28, 0.10, 0.09), H.srgb(0.36, 0.15, 0.12), rib)
    col_r = b.mix(col_r, H.srgb(0.24, 0.13, 0.08), b.math("MULTIPLY", rust, 0.55))
    return b.mix(col_b, col_r, A), b.mixf(0.38, 0.48, A), 0.34, rib, 0.32


def _k_car_silver_blue(b, A, P, gv, rnd, edge, cav):
    """1990s-2000s metallic steel-blue/silver sedan automotive paint."""
    grime = b.mapr(b.noise(P, 6.0, 4, 0.64), 0.50, 0.80)
    col_b = H.srgb(0.42, 0.50, 0.58)
    col_r = b.mix(H.srgb(0.30, 0.36, 0.42), H.srgb(0.18, 0.19, 0.17), b.math("MULTIPLY", grime, 0.42))
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.22, 0.30, A), 0.48, b.noise(P, 95.0, 2), 0.04


def _k_truck_blue(b, A, P, gv, rnd, edge, cav):
    """Classic Vietnamese 1.25-ton delivery truck royal-blue cab paint."""
    rust = b.mapr(b.noise(P, 8.0, 4, 0.65), 0.56, 0.82)
    col_b = H.srgb(0.11, 0.27, 0.54)
    col_r = b.mix(H.srgb(0.08, 0.19, 0.38), H.srgb(0.26, 0.14, 0.08), b.math("MULTIPLY", rust, 0.48))
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.26, 0.40, A), 0.30, b.noise(P, 85.0, 3), 0.08


def _k_truck_canvas(b, A, P, gv, rnd, edge, cav):
    """Heavy olive-grey rain-soaked truck tarpaulin canopy (bạt thùng xe tải)."""
    fold = b.noise(P, 4.5, 4, 0.62)
    col_b = b.mix(H.srgb(0.26, 0.31, 0.27), H.srgb(0.34, 0.39, 0.34), fold)
    col_r = b.mix(H.srgb(0.16, 0.20, 0.18), H.srgb(0.22, 0.26, 0.23), fold)
    return b.mix(col_b, col_r, A), b.mixf(0.68, 0.46, A), 0.0, fold, 0.26


def _k_bus_polycarb(b, A, P, gv, rnd, edge, cav):
    """Translucent-look tinted cyan-blue polycarbonate bus-shelter barrel roof."""
    col_b = H.srgb(0.14, 0.40, 0.56)
    col_r = H.srgb(0.10, 0.27, 0.38)
    return b.mix(col_b, col_r, A), b.mixf(0.22, 0.34, A), 0.12, b.noise(P, 40.0, 2), 0.06


H.KINDS.update({
    "clay_roof_tile":    _k_clay_roof_tile,
    "stucco_cream_vn":   _k_stucco_cream_vn,
    "stucco_blue_vn":    _k_stucco_blue_vn,
    "collective_plaster": _k_collective_plaster,
    "facade_ceramic_tile": _k_facade_ceramic_tile,
    "louver_green":      _k_louver_green,
    "awning_red":        _k_awning_red,
    "car_silver_blue":   _k_car_silver_blue,
    "truck_blue":        _k_truck_blue,
    "truck_canvas":      _k_truck_canvas,
    "bus_polycarb":      _k_bus_polycarb,
})


def _add_rooftop_water_tank(body, name, cx, cy, base_z, rot_z=0.0):
    """Iconic Vietnamese horizontal cylindrical stainless-steel rooftop water tank (bồn inox Sơn Hà style,
    100% unbranded) on welded angle-iron stand — defines Vietnamese urban skylines!"""
    # 4 tubular legs + cross-bars
    for dx in (-0.52, 0.52):
        for dy in (-0.36, 0.36):
            body.append(H.box(f"{name}_Leg_{dx:+.1f}_{dy:+.1f}", (cx + dx, cy + dy, base_z + 0.38),
                              (0.055, 0.055, 0.76), "b1_corroded_steel", bevel=0.003))
    body.append(H.box(f"{name}_Cradle", (cx, cy, base_z + 0.74), (1.16, 0.80, 0.06), "b1_corroded_steel", bevel=0.003))
    # Horizontal stainless steel drum (1.52m long, 0.46m radius)
    if abs(rot_z) > 0.5:
        body.append(H.cyl(f"{name}_Tank", (cx, cy - 0.74, base_z + 1.22), (cx, cy + 0.74, base_z + 1.22), 0.45, "inox_brushed", seg=16))
        body.append(H.cyl(f"{name}_CapA", (cx, cy - 0.74, base_z + 1.22), (cx, cy - 0.86, base_z + 1.22), 0.44, "inox_brushed", seg=14, r2=0.14))
        body.append(H.cyl(f"{name}_CapB", (cx, cy + 0.74, base_z + 1.22), (cx, cy + 0.86, base_z + 1.22), 0.44, "inox_brushed", seg=14, r2=0.14))
    else:
        body.append(H.cyl(f"{name}_Tank", (cx - 0.74, cy, base_z + 1.22), (cx + 0.74, cy, base_z + 1.22), 0.45, "inox_brushed", seg=16))
        body.append(H.cyl(f"{name}_CapA", (cx - 0.74, cy, base_z + 1.22), (cx - 0.86, cy, base_z + 1.22), 0.44, "inox_brushed", seg=14, r2=0.14))
        body.append(H.cyl(f"{name}_CapB", (cx + 0.74, cy, base_z + 1.22), (cx + 0.86, cy, base_z + 1.22), 0.44, "inox_brushed", seg=14, r2=0.14))


def _add_tv_antenna(body, name, cx, cy, base_z):
    """1990s-2000s Vietnamese rooftop aluminum Yagi fishbone TV antenna mast."""
    body.append(H.cyl(f"{name}_Mast", (cx, cy, base_z), (cx, cy, base_z + 2.35), 0.024, "ext_galv_zinc", seg=8))
    body.append(H.cyl(f"{name}_Boom", (cx - 0.65, cy, base_z + 2.22), (cx + 0.65, cy, base_z + 2.22), 0.014, "anodized_alu", seg=6))
    for k, ex in enumerate((-0.55, -0.28, 0.0, 0.28, 0.55)):
        span = 0.56 - k * 0.055
        body.append(H.cyl(f"{name}_Elem_{k}", (cx + ex, cy - span, base_z + 2.22), (cx + ex, cy + span, base_z + 2.22), 0.009, "anodized_alu", seg=6))


def _add_chuong_cop(body, name, cx, cy, z_bot, w, depth, h, front_dir=1.0):
    """Iconic Vietnamese 'chuồng cọp' welded steel security cage protruding from balcony/loggia."""
    y_out = cy + front_dir * depth
    # Top & bottom horizontal perimeter bars + roof sheet
    for hz in (z_bot, z_bot + h):
        body.append(H.box(f"{name}_HFront_{hz:.1f}", (cx, y_out, hz), (w, 0.045, 0.045), "b1_corroded_steel", bevel=0.002))
        for sx in (-w * 0.5, w * 0.5):
            body.append(H.box(f"{name}_HSide_{sx:+.1f}_{hz:.1f}", (cx + sx, cy + front_dir * depth * 0.5, hz), (0.045, depth, 0.045), "b1_corroded_steel", bevel=0.002))
    # Corrugated sun/rain cap over cage
    body.append(H.box(f"{name}_Roof", (cx, cy + front_dir * depth * 0.52, z_bot + h + 0.04), (w + 0.16, depth + 0.18, 0.045), "ext_galv_zinc", bevel=0.002))
    # Vertical steel security bars across front face (sparse enough to keep triangle budget lean!)
    n_bars = max(5, int(w / 0.42))
    for k in range(n_bars + 1):
        bx = cx - w * 0.5 + k * (w / n_bars)
        body.append(H.box(f"{name}_Bar_{k}", (bx, y_out, z_bot + h * 0.5), (0.028, 0.028, h), "b1_corroded_steel", bevel=0.0))
    # Horizontal mid tie bar
    body.append(H.box(f"{name}_MidBar", (cx, y_out, z_bot + h * 0.48), (w, 0.032, 0.032), "b1_corroded_steel", bevel=0.0))


# ======================================================================================
# 1. TWIN 3-STORY VIETNAMESE NARROW SHOPHOUSES (CTCC_URBAN_TubeHouse3F)
#    Width 10.0m (X in [-5..+5]), Depth 7.2m (Y in [-3.6..+3.6]), Front faces +Y!
# ======================================================================================

def build_tube_house_3f():
    """Pair of authentic 1995-2005 Vietnamese 3-story narrow tube houses ('nhà ống') with offset
    heights (10.2m & 11.4m), 1F storefronts, 2F balconies/louvered French doors, 3F 'chuồng cọp'
    security cage, stair penthouse, stainless rooftop water tank & Yagi TV antenna."""
    body = []
    glow = []

    # Shared curb plinth
    body.append(H.box("TubePlinth", (0.0, 0.0, 0.12), (10.04, 7.24, 0.24), "ext_concrete_washed", bevel=0.012))

    # --- LEFT HOUSE (X in [-5.0..0.0]): 3-story cream-stucco w/ 1990s ceramic lower cladding (H=10.2m) ---
    body.append(H.box("L_Core", (-2.50, -0.15, 5.15), (4.94, 6.70, 9.88), "stucco_cream_vn", bevel=0.016))
    body.append(H.box("L_FacadeTile", (-2.50, 3.22, 2.00), (4.92, 0.10, 3.60), "facade_ceramic_tile", bevel=0.008))
    body.append(H.box("L_Parapet", (-2.50, 0.0, 10.28), (5.02, 7.00, 0.44), "ext_concrete_washed", bevel=0.012))
    # 1F closed metal roll shutter + red awning + signboard mounting frame
    for px in (-4.80, -0.20):
        body.append(H.box(f"L_Pier_{px:.1f}", (px, 3.30, 1.72), (0.36, 0.36, 3.24), "ext_concrete_washed", bevel=0.008))
    body.append(H.box("L_Shutter", (-2.50, 3.16, 1.62), (4.24, 0.12, 2.96), "shutter_steel", bevel=0.004))
    body.append(H.box("L_Awning", (-2.50, 3.96, 3.22), (4.88, 1.56, 0.06), "awning_red", bevel=0.004, rot=(math.radians(-16), 0, 0)))
    for ax in (-4.60, -0.40):
        body.append(H.cyl(f"L_Strut_{ax:.1f}", (ax, 3.34, 2.66), (ax, 4.52, 3.04), 0.020, "ext_iron_wrought", seg=6))
    # 2F Baluster Balcony + Green Louvered French Doors + Warm Lit Transom (UrbanWinWarmB -> dim warm in R!)
    body.append(H.box("L_Bal2Slab", (-2.50, 3.66, 3.98), (4.84, 1.06, 0.18), "ext_concrete_washed", bevel=0.010))
    body.append(H.box("L_Bal2Rail", (-2.50, 4.10, 4.92), (4.80, 0.12, 0.10), "ext_concrete_washed", bevel=0.008))
    for k in range(9):
        bx = -4.65 + k * 0.54
        body.append(H.box(f"L_Bal2Post_{k}", (bx, 4.10, 4.46), (0.09, 0.09, 0.84), "ext_concrete_washed", bevel=0.006))
    body.append(H.box("L_Door2Frame", (-2.50, 3.22, 5.38), (2.10, 0.16, 2.55), "louver_green", bevel=0.008))
    glow.append(H.box("L_Win2Warm", (-2.50, 3.315, 5.76), (1.76, 0.03, 1.24), "UrbanWinWarmB", bevel=0.0))
    body.append(H.box("L_Win2Mull", (-2.50, 3.34, 5.76), (0.07, 0.04, 1.26), "louver_green", bevel=0.002))
    # 3F Recessed Loggia + Iron 'Chuồng Cọp' Cage + Dark/B-Lit Window
    body.append(H.box("L_Bal3Slab", (-2.50, 3.58, 7.18), (4.84, 0.90, 0.18), "ext_concrete_washed", bevel=0.010))
    _add_chuong_cop(body, "L_Cage3", -2.50, 3.22, 7.28, 4.40, 0.86, 2.45, front_dir=1.0)
    body.append(H.box("L_Win3Frame", (-2.50, 3.22, 8.55), (2.20, 0.14, 1.75), "ext_ironwood_wet", bevel=0.006))
    glow.append(H.box("L_Win3Night", (-2.50, 3.305, 8.55), (1.96, 0.03, 1.50), "UrbanWinNightB", bevel=0.0))
    body.append(H.box("L_Win3Mull", (-2.50, 3.33, 8.55), (0.06, 0.03, 1.52), "ext_ironwood_wet", bevel=0.002))
    # Rooftop sloped tin heat-shield + horizontal stainless water tank + AC unit
    body.append(H.box("L_RoofTin", (-2.50, -0.35, 10.72), (4.80, 6.20, 0.07), "zinc_sheet_corrugated", bevel=0.004, rot=(math.radians(-6), 0, 0)))
    _add_rooftop_water_tank(body, "L_Tank", -2.50, -1.60, 10.48, rot_z=0.0)
    body.append(H.box("L_AC2", (-0.86, 3.44, 5.05), (0.78, 0.30, 0.54), "ext_galv_zinc", bevel=0.008))

    # --- RIGHT HOUSE (X in [0.0..+5.0]): Taller 3.5-story pastel sky-slate tube house w/ stair tum (H=11.4m) ---
    body.append(H.box("R_Core", (2.50, -0.20, 5.55), (4.94, 6.60, 10.68), "stucco_blue_vn", bevel=0.016))
    body.append(H.box("R_Parapet", (2.50, -0.05, 11.08), (5.02, 6.88, 0.44), "ext_concrete_washed", bevel=0.012))
    # Staircase penthouse ('tum thang') + rooftop terrace wall + Yagi antenna
    body.append(H.box("R_Tum", (2.50, -1.25, 11.96), (3.85, 3.40, 1.95), "stucco_blue_vn", bevel=0.012))
    body.append(H.box("R_TumRoof", (2.50, -1.25, 12.98), (4.20, 3.76, 0.14), "awning_blue", bevel=0.006, rot=(math.radians(-5), 0, 0)))
    _add_tv_antenna(body, "R_Antenna", 4.15, -0.15, 11.15)
    # 1F accordion iron gate + recessed shop interior glow in B + blue corrugated awning
    for px in (0.20, 4.80):
        body.append(H.box(f"R_Pier_{px:.1f}", (px, 3.22, 1.72), (0.36, 0.34, 3.24), "ext_concrete_washed", bevel=0.008))
    body.append(H.box("R_IntDark", (2.50, 2.95, 1.62), (4.24, 0.12, 2.94), "plastic_black", bevel=0.0))
    for k in range(13):
        gx = 0.52 + k * 0.33
        body.append(H.box(f"R_AccBar_{k}", (gx, 3.12, 1.62), (0.032, 0.04, 2.90), "ext_iron_wrought", bevel=0.002))
    body.append(H.box("R_Awning", (2.50, 3.88, 3.18), (4.88, 1.48, 0.06), "awning_blue", bevel=0.004, rot=(math.radians(-17), 0, 0)))
    glow.append(H.sphere("R_PorchBulb", (2.50, 3.34, 3.04), (0.10, 0.10, 0.12), "UrbanShopGlowB", seg=10, rings=6))
    # 2F Iron Balcony + Wide Casement Window (NightB -> dark in R, lit in B!)
    body.append(H.box("R_Bal2Slab", (2.50, 3.55, 4.10), (4.82, 0.96, 0.18), "ext_concrete_washed", bevel=0.010))
    body.append(H.box("R_Bal2Top", (2.50, 3.96, 4.98), (4.76, 0.05, 0.05), "ext_iron_wrought", bevel=0.003))
    for k in range(11):
        bx = 0.25 + k * 0.45
        body.append(H.box(f"R_Bal2Bar_{k}", (bx, 3.96, 4.54), (0.026, 0.026, 0.84), "ext_iron_wrought", bevel=0.0))
    body.append(H.box("R_Win2Frame", (2.50, 3.16, 5.56), (2.46, 0.14, 2.10), "ext_ironwood_wet", bevel=0.006))
    glow.append(H.box("R_Win2Night", (2.50, 3.245, 5.56), (2.18, 0.03, 1.82), "UrbanWinNightB", bevel=0.0))
    body.append(H.box("R_Win2Mull", (2.50, 3.27, 5.56), (0.06, 0.03, 1.84), "ext_ironwood_wet", bevel=0.002))
    # 3F Concrete Rain Hood + Window Grille + Warm Lamp Lit Bedroom Window!
    body.append(H.box("R_Hood3", (2.50, 3.44, 9.72), (2.96, 0.64, 0.12), "ext_concrete_washed", bevel=0.008, rot=(math.radians(-6), 0, 0)))
    body.append(H.box("R_Sill3", (2.50, 3.26, 8.05), (2.78, 0.30, 0.10), "ext_concrete_washed", bevel=0.006))
    body.append(H.box("R_Win3Frame", (2.50, 3.16, 8.88), (2.52, 0.14, 1.54), "louver_green", bevel=0.006))
    glow.append(H.box("R_Win3Warm", (2.50, 3.245, 8.88), (2.24, 0.03, 1.32), "UrbanWinWarmB", bevel=0.0))
    body.append(H.box("R_Win3Mull", (2.50, 3.27, 8.88), (0.06, 0.03, 1.34), "louver_green", bevel=0.002))
    body.append(H.box("R_AC3", (4.12, 3.36, 8.55), (0.78, 0.30, 0.54), "ext_galv_zinc", bevel=0.008))
    body.append(H.cyl("R_Downspout", (4.86, 3.26, 0.15), (4.86, 3.26, 10.95), 0.048, "ext_galv_zinc", seg=8))

    return {"TubeBody": body, "TubeGlow": glow}


# ======================================================================================
# 2. STREET-INTERSECTION CHAMFERED CORNER SHOPHOUSE (CTCC_URBAN_CornerHouse)
#    9.6 x 9.6 x 10.8m; primary corner chamfer faces (+X, +Y) Northeast!
# ======================================================================================

def build_corner_house():
    """3-story Vietnamese intersection corner shophouse with chamfered 45-deg entry bay facing (+X,+Y),
    wrap-around corrugated rain awning, 2F/3F balconies, printed pharmacy fascia & corner vertical blade sign."""
    body = []
    glow = []

    # Main L-chamfered octagonal-like footprint extruded smoothly via stacked structural blocks
    # Base core (X in [-4.7..+4.7], Y in [-4.7..+4.7]) stepped cleanly with corner entrance porch at (+3.2, +3.2)
    body.append(H.box("CorPlinth", (0.0, 0.0, 0.12), (9.60, 9.60, 0.24), "ext_concrete_washed", bevel=0.012))
    # Main body 3F (H=10.0m, ochre-cream heritage Vietnamese corner house!)
    body.append(H.box("CorMainW", (-1.10, -0.20, 5.10), (7.10, 8.80, 9.76), "ext_ochre_stucco", bevel=0.016))
    body.append(H.box("CorMainS", (0.20, -1.10, 8.80 * 0 + 5.10), (8.80, 7.10, 9.76), "ext_ochre_stucco", bevel=0.016))
    # Corner chamfered bay pier filling NE diagonal cleanly
    body.append(H.box("CorChamfer", (2.45, 2.45, 5.10), (4.20, 2.80, 9.76), "ext_ochre_stucco", bevel=0.016, rot=(0, 0, math.radians(-45))))
    # Parapet crown + pitched corrugated heat-shield roof + stainless tank
    body.append(H.box("CorParapet", (0.0, 0.0, 10.18), (9.35, 9.35, 0.44), "ext_concrete_washed", bevel=0.014))
    body.append(H.box("CorRoof", (-0.40, -0.40, 10.68), (8.20, 8.20, 0.10), "awning_blue", bevel=0.005, rot=(math.radians(-5), 0, 0)))
    _add_rooftop_water_tank(body, "CorTank", -2.20, -2.00, 10.42)

    # Corner round structural ground column at (+4.25, +4.25) supporting overhanging 2F wrap balcony!
    body.append(H.cyl("CorRoundCol", (4.15, 4.15, 0.20), (4.15, 4.15, 3.85), 0.24, "ext_concrete_washed", seg=14))
    # 1F closed shutters along +Y (North face) and +X (East face)
    body.append(H.box("CorShutN", (-1.20, 4.24, 1.68), (5.20, 0.14, 2.96), "shutter_steel", bevel=0.004))
    body.append(H.box("CorShutE", (4.24, -1.20, 1.68), (0.14, 5.20, 2.96), "shutter_steel", bevel=0.004))
    # Wrap-around corrugated awnings on +Y and +X
    body.append(H.box("CorAwnN", (-0.60, 4.92, 3.24), (8.20, 1.48, 0.06), "awning_blue", bevel=0.004, rot=(math.radians(-16), 0, 0)))
    body.append(H.box("CorAwnE", (4.92, -0.60, 3.24), (1.48, 8.20, 0.06), "awning_blue", bevel=0.004, rot=(0, math.radians(16), 0)))

    # Printed high-res corner shop fascia signboards on BOTH +Y and +X street faces (clear below 2F balcony z=4.38!)
    body.append(H.box("CorSignBoxN", (-0.60, 4.38, 3.74), (6.40, 0.20, 0.96), "ext_galv_zinc", bevel=0.008))
    body.append(H.print_quad("CorSignFaceN", (-0.60, 4.49, 3.74), (6.24, 0.86),
                             axis="Y", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.505, 0.255, 0.995, 0.495), facing=1, flip_u=True))
    body.append(H.box("CorSignBoxE", (4.38, -0.60, 3.74), (0.20, 6.40, 0.96), "ext_galv_zinc", bevel=0.008))
    body.append(H.print_quad("CorSignFaceE", (4.49, -0.60, 3.74), (6.24, 0.86),
                             axis="X", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.505, 0.255, 0.995, 0.495), facing=1, flip_u=False))

    # Projecting Vertical Illuminated Blade Sign ('NHÀ THUỐC TÂN DƯỢC 24/24') mounted cleanly at NE corner!
    # Frame extends radially along (+1,+1), so its two wide display faces point perpendicular along (+1,-1) and (-1,+1)!
    body.append(H.box("CorBladeFrame", (4.72, 4.72, 5.45), (0.18, 1.24, 2.15), "ext_iron_wrought", bevel=0.008, rot=(0, 0, math.radians(-45))))
    body.append(H.print_quad("CorBladeFaceA", (4.72 + 0.071, 4.72 - 0.071, 5.45), (1.14, 1.98),
                             axis="X", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.005, 0.005, 0.245, 0.245), facing=1, flip_u=False, rot=(0, 0, math.radians(-45))))
    body.append(H.print_quad("CorBladeFaceB", (4.72 - 0.071, 4.72 + 0.071, 5.45), (1.14, 1.98),
                             axis="X", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.005, 0.005, 0.245, 0.245), facing=-1, flip_u=True, rot=(0, 0, math.radians(-45))))
    glow.append(H.sphere("CorCornerBulb", (4.15, 4.15, 3.40), (0.12, 0.12, 0.12), "UrbanShopGlowB", seg=10, rings=6))

    # 2F & 3F Wrap Balconies + Windows on +Y and +X elevations
    for flz, is_warm in ((4.38, True), (7.52, False)):
        body.append(H.box(f"CorBalN_{flz:.0f}", (-0.50, 4.66, flz), (7.80, 0.88, 0.16), "ext_concrete_washed", bevel=0.008))
        body.append(H.box(f"CorBalE_{flz:.0f}", (4.66, -0.50, flz), (0.88, 7.80, 0.16), "ext_concrete_washed", bevel=0.008))
        body.append(H.box(f"CorRailN_{flz:.0f}", (-0.50, 5.04, flz + 0.86), (7.70, 0.05, 0.05), "ext_iron_wrought", bevel=0.002))
        body.append(H.box(f"CorRailE_{flz:.0f}", (5.04, -0.50, flz + 0.86), (0.05, 7.70, 0.05), "ext_iron_wrought", bevel=0.002))
        for k in range(10):
            off = -4.1 + k * 0.82
            body.append(H.box(f"CorBarN_{flz:.0f}_{k}", (off, 5.04, flz + 0.44), (0.025, 0.025, 0.82), "ext_iron_wrought", bevel=0.0))
            body.append(H.box(f"CorBarE_{flz:.0f}_{k}", (5.04, off, flz + 0.44), (0.025, 0.025, 0.82), "ext_iron_wrought", bevel=0.0))
        wmat = "UrbanWinWarmB" if is_warm else "UrbanWinNightB"
        for wx in (-2.40, 0.60):
            body.append(H.box(f"CorWinNF_{flz:.0f}_{wx:.0f}", (wx, 4.24, flz + 1.38), (1.76, 0.14, 1.88), "louver_green", bevel=0.006))
            glow.append(H.box(f"CorWinNG_{flz:.0f}_{wx:.0f}", (wx, 4.325, flz + 1.38), (1.46, 0.03, 1.56), wmat, bevel=0.0))
            body.append(H.box(f"CorWinNM_{flz:.0f}_{wx:.0f}", (wx, 4.35, flz + 1.38), (0.06, 0.03, 1.58), "louver_green", bevel=0.002))
        for wy in (-2.40, 0.60):
            body.append(H.box(f"CorWinEF_{flz:.0f}_{wy:.0f}", (4.24, wy, flz + 1.38), (0.14, 1.76, 1.88), "louver_green", bevel=0.006))
            glow.append(H.box(f"CorWinEG_{flz:.0f}_{wy:.0f}", (4.325, wy, flz + 1.38), (0.03, 1.46, 1.56), "UrbanWinNightB" if is_warm else "UrbanWinWarmB", bevel=0.0))
            body.append(H.box(f"CorWinEM_{flz:.0f}_{wy:.0f}", (4.35, wy, flz + 1.38), (0.03, 0.06, 1.58), "louver_green", bevel=0.002))

    return {"CornerBody": body, "CornerGlow": glow}


# ======================================================================================
# 3. TRADITIONAL VIETNAMESE TERRACOTTA TILE-ROOF HOUSE (CTCC_URBAN_TileRoofHouse)
#    9.6 x 7.6 x 6.4m; front porch + low brick garden wall & iron gate faces +Y!
# ======================================================================================

def build_tile_roof_house():
    """Authentic 1980s-90s Vietnamese pitched red-clay tile-roof residence ('nhà mái ngói / nhà cấp 4')
    adding organic skyline rhythm along alleys, side streets & north neighborhood."""
    body = []
    glow = []

    # Concrete yard foundation & raised porch plinth
    body.append(H.box("TileYard", (0.0, 0.20, 0.08), (9.60, 7.60, 0.16), "ext_concrete_washed", bevel=0.010))
    # Main house hall (X in [-4.5..+1.5], Y in [-3.4..+1.2], wall H=3.75m, roof ridge Z=5.85m!)
    body.append(H.box("TileMainWall", (-1.50, -1.10, 2.02), (6.00, 4.60, 3.75), "ext_ochre_stucco", bevel=0.014))
    # Front shaded colonnade veranda (Y in [+1.2..+2.5])
    body.append(H.box("TileVerandaSlab", (-1.50, 1.85, 0.24), (6.10, 1.50, 0.32), "ext_concrete_washed", bevel=0.008))
    for vx in (-4.25, -2.40, -0.60, 1.25):
        body.append(H.box(f"TileVerCol_{vx:+.1f}", (vx, 2.45, 1.82), (0.24, 0.24, 2.95), "ext_ochre_stucco", bevel=0.008))
    # Sloped pitched terracotta clay tile roof (front & back slopes + ridge cap + gable triangles!)
    body.append(H.box("TileSlopeF", (-1.50, 0.45, 4.70), (6.50, 3.85, 0.16), "clay_roof_tile", bevel=0.008, rot=(math.radians(-30), 0, 0)))
    body.append(H.box("TileSlopeB", (-1.50, -2.45, 4.70), (6.50, 3.35, 0.16), "clay_roof_tile", bevel=0.008, rot=(math.radians(32), 0, 0)))
    body.append(H.box("TileRidge", (-1.50, -1.05, 5.66), (6.62, 0.28, 0.26), "ext_concrete_washed", bevel=0.010))
    # Gable infill walls (west & east peaks)
    for gx in (-4.42, 1.42):
        body.append(H.box(f"TileGable_{gx:+.1f}", (gx, -1.05, 4.45), (0.22, 3.10, 1.55), "ext_ochre_stucco", bevel=0.006))
        body.append(H.box(f"TileGableTop_{gx:+.1f}", (gx, -1.05, 5.18), (0.22, 1.55, 0.72), "ext_ochre_stucco", bevel=0.006))

    # Wooden 4-leaf veranda front doors + side wooden shutter windows (warm domestic interior lamp!)
    body.append(H.box("TileFrontDoor", (-1.50, 1.22, 1.56), (1.96, 0.12, 2.38), "ext_ironwood_wet", bevel=0.006))
    glow.append(H.box("TileDoorTransom", (-1.50, 1.295, 2.52), (1.72, 0.03, 0.42), "UrbanWinWarmB", bevel=0.0))
    for wx in (-3.45, 0.42):
        body.append(H.box(f"TileWin_{wx:+.1f}", (wx, 1.22, 1.72), (1.12, 0.14, 1.28), "louver_green", bevel=0.006))
        glow.append(H.box(f"TileWinG_{wx:+.1f}", (wx, 1.305, 1.72), (0.86, 0.03, 0.98), "UrbanWinWarmB", bevel=0.0))
        body.append(H.box(f"TileWinM_{wx:+.1f}", (wx, 1.33, 1.72), (0.05, 0.03, 1.00), "louver_green", bevel=0.002))

    # Side lower 1-story kitchen / storage wing (X in [+1.5..+4.5], Y in [-3.4..+0.4], roof Z=3.8m)
    body.append(H.box("TileWingWall", (3.00, -1.50, 1.62), (3.00, 3.80, 2.95), "stucco_cream_vn", bevel=0.012))
    body.append(H.box("TileWingRoof", (3.00, -1.25, 3.38), (3.36, 4.30, 0.14), "clay_roof_tile", bevel=0.006, rot=(math.radians(-18), 0, 0)))
    body.append(H.box("TileWingDoor", (3.00, 0.42, 1.32), (1.05, 0.10, 2.15), "ext_ironwood_wet", bevel=0.005))

    # Front low weathered brick courtyard wall (Y = +3.65) + 2 square gate pillars + iron double gate!
    body.append(H.box("YardWallL", (-2.65, 3.65, 0.92), (4.10, 0.24, 1.68), "ext_brick_1987", bevel=0.008))
    body.append(H.box("YardWallR", (3.20, 3.65, 0.92), (2.90, 0.24, 1.68), "ext_brick_1987", bevel=0.008))
    body.append(H.box("YardWallCapL", (-2.65, 3.65, 1.80), (4.18, 0.32, 0.10), "ext_concrete_washed", bevel=0.006))
    body.append(H.box("YardWallCapR", (3.20, 3.65, 1.80), (2.98, 0.32, 0.10), "ext_concrete_washed", bevel=0.006))
    for px in (-0.48, 1.62):
        body.append(H.box(f"GatePier_{px:+.1f}", (px, 3.65, 1.18), (0.36, 0.36, 2.20), "ext_concrete_washed", bevel=0.008))
    # Slatted steel neighborhood gate between piers
    body.append(H.box("YardGateTop", (0.57, 3.65, 1.88), (1.84, 0.05, 0.06), "ext_iron_wrought", bevel=0.002))
    body.append(H.box("YardGateBot", (0.57, 3.65, 0.42), (1.84, 0.05, 0.56), "shutter_steel", bevel=0.002))
    for k in range(7):
        gx = -0.22 + k * 0.26
        body.append(H.box(f"YardGateBar_{k}", (gx, 3.65, 1.28), (0.024, 0.024, 1.20), "ext_iron_wrought", bevel=0.0))
    glow.append(H.sphere("YardPorchLamp", (-1.50, 2.38, 2.86), (0.09, 0.09, 0.11), "UrbanShopGlowB", seg=8, rings=6))

    return {"TileBody": body, "TileGlow": glow}


# ======================================================================================
# 4. 1980s VIETNAMESE COLLECTIVE APARTMENT BLOCK 'KHU TẬP THỂ' (CTCC_URBAN_CollectiveBlock)
#    22.0m wide x 9.4m deep x 13.6m tall (4 stories); front faces +Y!
# ======================================================================================

def build_collective_block():
    """Authentic 1980s Vietnamese 4-story 'Khu tập thể' collective housing block framing the
    mid-background district skyline with central breeze-block stairwell & organic 'chuồng cọp' cages."""
    body = []
    glow = []

    # Main 4-story reinforced concrete & limewash mass (X in [-11..+11], Y in [-4.5..+4.5], Z in [0..12.8])
    body.append(H.box("ColPlinth", (0.0, 0.0, 0.22), (22.20, 9.20, 0.44), "ext_concrete_washed", bevel=0.014))
    body.append(H.box("ColBody", (0.0, -0.10, 6.50), (21.80, 8.60, 12.40), "collective_plaster", bevel=0.016))
    # Horizontal concrete floor-slab stringcourses across all 4 floors
    for fz in (3.30, 6.40, 9.50, 12.68):
        body.append(H.box(f"ColSlab_{fz:.1f}", (0.0, 0.05, fz), (22.10, 9.10, 0.24), "ext_concrete_washed", bevel=0.010))
    # Central projecting stairwell tower (X in [-1.8..+1.8], rises to Z=14.4m w/ concrete water tank!)
    body.append(H.box("ColStairTower", (0.0, 4.38, 7.20), (3.60, 1.25, 14.10), "collective_plaster", bevel=0.014))
    body.append(H.box("ColStairRoof", (0.0, 4.38, 14.35), (3.90, 1.55, 0.22), "ext_concrete_washed", bevel=0.010))
    # Perforated breeze-block vertical stairwell grilles on floors 2-4
    for sz in (4.85, 7.95, 11.05):
        body.append(H.box(f"ColBreeze_{sz:.1f}", (0.0, 5.02, sz), (2.10, 0.10, 1.85), "ext_concrete_washed", bevel=0.004))
        glow.append(H.box(f"ColStairLit_{sz:.1f}", (0.0, 5.085, sz), (1.75, 0.03, 1.50), "UrbanWinWarmB" if sz < 6.0 else "UrbanWinNightB", bevel=0.0))
        for bbar in (-0.52, 0.0, 0.52):
            body.append(H.box(f"ColBrBar_{sz:.1f}_{bbar:+.1f}", (bbar, 5.11, sz), (0.08, 0.03, 1.54), "ext_concrete_washed", bevel=0.002))

    # 4 Apartment bays on Left (-9.0, -4.6) & Right (+4.6, +9.0) across Floors 1..4
    bay_xs = (-8.80, -4.60, 4.60, 8.80)
    # Deterministic organic pattern of lit warm windows vs dark windows vs protruding 'chuồng cọp' cages!
    warm_set = {(0, 1), (2, 1), (1, 2), (3, 2), (0, 3), (2, 3)}
    cage_set = {(0, 1), (1, 1), (3, 1), (0, 2), (2, 2), (3, 2), (1, 3), (3, 3)}
    for bi, bx in enumerate(bay_xs):
        # Vertical concrete bay divider fins
        body.append(H.box(f"ColFin_{bi}", (bx - 2.10, 4.46, 6.50), (0.24, 0.56, 12.20), "ext_concrete_washed", bevel=0.008))
        for fl in range(4):
            fz = 0.40 + fl * 3.10
            # Open-corridor parapet wall on front
            body.append(H.box(f"ColBal_{bi}_{fl}", (bx, 4.54, fz + 0.52), (3.85, 0.18, 0.96), "collective_plaster", bevel=0.006))
            # Apartment doorway & window behind balcony (glowing pane proud of frame w/ mullion!)
            body.append(H.box(f"ColWinF_{bi}_{fl}", (bx, 4.20, fz + 1.56), (2.40, 0.14, 1.52), "louver_green", bevel=0.005))
            wmat = "UrbanWinWarmB" if (bi, fl) in warm_set else "UrbanWinNightB"
            glow.append(H.box(f"ColWinG_{bi}_{fl}", (bx, 4.285, fz + 1.56), (2.06, 0.03, 1.24), wmat, bevel=0.0))
            body.append(H.box(f"ColWinM_{bi}_{fl}", (bx, 4.31, fz + 1.56), (0.06, 0.03, 1.26), "louver_green", bevel=0.002))
            # Organic protruding iron 'chuồng cọp' extensions on selected upper apartments!
            if (bi, fl) in cage_set:
                c_depth = 0.78 + ((bi + fl) % 2) * 0.24
                _add_chuong_cop(body, f"ColCage_{bi}_{fl}", bx, 4.52, fz + 0.96, 3.55, c_depth, 1.88, front_dir=1.0)
            # Rear windows so block reads authentically from all 360° aerial/side angles!
            body.append(H.box(f"ColBackW_{bi}_{fl}", (bx, -4.42, fz + 1.56), (2.10, 0.12, 1.38), "ext_ironwood_wet", bevel=0.005))
            if (bi + fl) % 3 == 0:
                glow.append(H.box(f"ColBackG_{bi}_{fl}", (bx, -4.495, fz + 1.56), (1.80, 0.03, 1.12), "UrbanWinWarmB", bevel=0.0))

    # Rooftop corrugated heat-shield canopies + communal concrete tank + 2 stainless tanks!
    for rx in (-6.80, 6.80):
        body.append(H.box(f"ColRoofTin_{rx:+.1f}", (rx, -0.20, 13.45), (8.40, 7.60, 0.09), "zinc_sheet_corrugated", bevel=0.004, rot=(math.radians(-6), 0, 0)))
    _add_rooftop_water_tank(body, "ColTankL", -5.20, 1.80, 12.82)
    _add_rooftop_water_tank(body, "ColTankR", 5.80, 1.80, 12.82)
    _add_tv_antenna(body, "ColAnt", 9.60, 2.20, 12.80)

    return {"CollectiveBody": body, "CollectiveGlow": glow}


# ======================================================================================
# 5. VIETNAMESE MUNICIPAL BUS SHELTER 2005-2012 (CTCC_URBAN_BusShelter)
#    4.20m wide x 1.55m deep x 2.78m tall; front faces +Y (toward street)!
# ======================================================================================

def build_bus_shelter():
    """Authentic 2005-2012 Vietnamese municipal bus shelter ('TRẠM XE BUÝT · BỆNH VIỆN ĐA KHOA AN SINH')
    with curved polycarbonate barrel canopy, 4-seat perforated stainless bench, route map backboard & stop pole."""
    body = []
    pass_objs = []

    # Raised concrete pad & 3 vertical blue-painted tubular steel structural columns along rear (Y=-0.52)
    body.append(H.box("BusPad", (0.0, 0.0, 0.05), (4.40, 1.72, 0.10), "ext_concrete_washed", bevel=0.010))
    for px in (-1.92, 0.0, 1.92):
        body.append(H.cyl(f"BusCol_{px:+.1f}", (px, -0.52, 0.10), (px, -0.52, 2.48), 0.055, "ind_pump_blue", seg=12))
        body.append(H.cyl(f"BusCantilever_{px:+.1f}", (px, -0.52, 2.38), (px, 0.72, 2.52), 0.040, "ind_pump_blue", seg=10))
        body.append(H.cyl(f"BusBrace_{px:+.1f}", (px, -0.52, 1.92), (px, 0.22, 2.46), 0.022, "ind_pump_blue", seg=8))

    # Curved arched barrel polycarbonate roof (swept smoothly along X from -2.18 to +2.18!)
    roof_prof = [(-0.76, -0.14), (-0.42, 0.04), (0.0, 0.14), (0.42, 0.06), (0.78, -0.10)]
    body.append(H.sweep("BusCanopy", roof_prof, [(-2.18, 0.12, 2.58), (2.18, 0.12, 2.58)], "bus_polycarb", closed=False, caps=False, up=(0, 0, 1)))
    # Front aluminum fascia header lightbox ('TRẠM XE BUÝT · BỆNH VIỆN ĐA KHOA AN SINH · TUYẾN 04 - 11')
    body.append(H.box("BusHeaderBox", (0.0, 0.86, 2.54), (4.16, 0.16, 0.44), "ind_pump_blue", bevel=0.008))
    body.append(H.print_quad("BusHeaderSign", (0.0, 0.945, 2.54), (4.02, 0.36),
                             axis="Y", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.505, 0.505, 0.995, 0.745), facing=1, flip_u=True))
    # Overhead fluorescent tube housing under canopy
    pass_objs.append(H.box("BusTubeGlow", (0.0, 0.10, 2.46), (2.40, 0.10, 0.06), "UrbanShopGlowB", bevel=0.004))

    # Rear glazed transit route-map display backboard + protective glass pane
    body.append(H.box("BusBackFrame", (0.0, -0.46, 1.44), (3.72, 0.10, 1.54), "ind_pump_blue", bevel=0.008))
    body.append(H.print_quad("BusRouteMap", (0.0, -0.402, 1.44), (3.52, 1.38),
                             axis="Y", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.005, 0.255, 0.495, 0.495), facing=1, flip_u=True))
    pass_objs.append(H.box("BusBackGlass", (0.0, -0.39, 1.44), (3.56, 0.015, 1.42), "Glass", bevel=0.0))

    # Fixed 4-seat stainless steel municipal waiting bench (height 0.44m per R89!)
    body.append(H.box("BusBenchSeat", (0.0, -0.05, 0.44), (2.76, 0.42, 0.048), "inox_brushed", bevel=0.010))
    body.append(H.box("BusBenchBack", (0.0, -0.26, 0.72), (2.76, 0.04, 0.32), "inox_brushed", bevel=0.008, rot=(math.radians(-10), 0, 0)))
    for bx in (-1.15, 0.0, 1.15):
        body.append(H.cyl(f"BusBenchLeg_{bx:+.1f}", (bx, -0.05, 0.10), (bx, -0.05, 0.44), 0.032, "ind_pump_blue", seg=10))

    # Standalone circular Vietnamese Bus Stop pole right beside shelter (+2.42, +0.42)
    body.append(H.cyl("BusStopPole", (2.42, 0.42, 0.0), (2.42, 0.42, 2.75), 0.036, "ext_galv_zinc", seg=10))
    body.append(H.cyl("BusStopDisc", (2.42, 0.39, 2.42), (2.42, 0.45, 2.42), 0.28, "ind_pump_blue", seg=20))
    body.append(H.print_quad("BusStopIconF", (2.42, 0.455, 2.42), (0.48, 0.48),
                             axis="Y", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.505, 0.755, 0.745, 0.995), facing=1, flip_u=True))
    body.append(H.print_quad("BusStopIconB", (2.42, 0.385, 2.42), (0.48, 0.48),
                             axis="Y", kind="print:urban_street_signs_atlas",
                             uv_rect=(0.505, 0.755, 0.745, 0.995), facing=-1, flip_u=False))

    return {"BusBody": body, "BusGlass": pass_objs}


# ======================================================================================
# 6. VIETNAMESE STREET FURNITURE, TRAFFIC SIGNS & SIDEWALK LIFE (CTCC_URBAN_StreetPropsKit)
#    separate_parts=True -> 8 modular parts for flexible placement across all 4 streets!
# ======================================================================================

def build_street_props_kit():
    k_ad = AD.Kit("hero")
    # Part 1: TrafficSignHospital (QCVN 41 I.425 + No Honking + Street Name Plate 'PHỐ AN SINH' — AAA bolted clamps & plinth!)
    sign_hosp = [
        H.cyl("TSH_Base", (0.0, 0.0, 0.0), (0.0, 0.0, 0.15), 0.135, "ext_concrete_washed", seg=24, bevel=0.008),
        H.cyl("TSH_BaseFlange", (0.0, 0.0, 0.145), (0.0, 0.0, 0.172), 0.095, "ext_galv_zinc", seg=20, bevel=0.003),
        H.cyl("TSH_Pole", (0.0, 0.0, 0.16), (0.0, 0.0, 3.24), 0.039, "ext_galv_zinc", seg=22),
        H.sphere("TSH_TopCap", (0.0, 0.0, 3.25), (0.088, 0.088, 0.056), "ext_galv_zinc", seg=18, rings=10),
        # Blue square I.425 Hospital sign at z=2.72 w/ rolled border rim
        H.box("TSH_Board", (0.0, 0.0, 2.72), (0.64, 0.036, 0.64), "ext_galv_zinc", bevel=0.006, seg=2),
        H.print_quad("TSH_FaceF", (0.0, 0.022, 2.72), (0.60, 0.60), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.005, 0.755, 0.245, 0.995), facing=1, flip_u=True),
        H.print_quad("TSH_FaceB", (0.0, -0.022, 2.72), (0.60, 0.60), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.005, 0.755, 0.245, 0.995), facing=-1, flip_u=False),
        # Sub-plaque 'CẤM BÓP CÒI' at z=2.20
        H.box("TSH_Sub", (0.0, 0.0, 2.20), (0.62, 0.030, 0.28), "ext_galv_zinc", bevel=0.005, seg=2),
        H.print_quad("TSH_SubF", (0.0, 0.018, 2.20), (0.58, 0.24), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.755, 0.755, 0.995, 0.870), facing=1, flip_u=True),
        # Street name plate 'PHỐ AN SINH' mounted high at z=3.24
        H.box("TSH_StreetPlate", (0.28, 0.0, 3.24), (0.76, 0.032, 0.34), "ind_pump_blue", bevel=0.005, seg=2),
        H.print_quad("TSH_StreetF", (0.28, 0.020, 3.24), (0.72, 0.30), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.755, 0.880, 0.995, 0.995), facing=1, flip_u=True),
        H.print_quad("TSH_StreetB", (0.28, -0.020, 3.24), (0.72, 0.30), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.755, 0.880, 0.995, 0.995), facing=-1, flip_u=False),
    ]
    for bi in range(4):
        ang = bi * math.tau / 4.0 + 0.4
        sign_hosp.append(H.cyl(f"TSH_FootBolt_{bi}", (math.cos(ang) * 0.072, math.sin(ang) * 0.072, 0.170),
                               (math.cos(ang) * 0.072, math.sin(ang) * 0.072, 0.192), 0.009, "ext_iron_wrought", seg=6))
    for bz in (0.52, 0.92, 1.32, 1.72):
        sign_hosp.append(H.cyl(f"TSH_Band_{bz:.2f}", (0.0, 0.0, bz), (0.0, 0.0, bz + 0.18), 0.0415, "enamel_red", seg=22))
    for cz in (2.12, 2.28, 2.54, 2.90, 3.16, 3.32):
        sign_hosp.append(H.cyl(f"TSH_Clamp_{cz:.2f}", (0.0, 0.0, cz - 0.014), (0.0, 0.0, cz + 0.014), 0.048, "ext_iron_wrought", seg=18, bevel=0.002))
        sign_hosp.append(H.box(f"TSH_ClampLug_{cz:.2f}", (0.0, -0.036, cz), (0.11, 0.022, 0.026), "ext_iron_wrought", bevel=0.002))
        for sx in (-0.042, 0.042):
            sign_hosp.append(H.cyl(f"TSH_ClampBolt_{cz:.2f}_{sx:+.3f}", (sx, -0.052, cz), (sx, -0.018, cz), 0.006, "satin_inox", seg=6))
    AD.rect_ring(k_ad, sign_hosp, "TSH_BoardRim", 0.0, 0.0, 2.72, 0.652, 0.652, 0.016, 0.042, "ext_galv_zinc", bevel=0.003, seg=2, side="Y")

    # Part 2: TrafficSignSpeed30 (QCVN 41 P.127 30 km/h speed-limit post — AAA bolted plinth, stripe bands & clamps!)
    sign_30 = [
        H.cyl("TS30_Base", (0.0, 0.0, 0.0), (0.0, 0.0, 0.15), 0.132, "ext_concrete_washed", seg=24, bevel=0.008),
        H.cyl("TS30_Flange", (0.0, 0.0, 0.145), (0.0, 0.0, 0.172), 0.092, "ext_galv_zinc", seg=20, bevel=0.003),
        H.cyl("TS30_Pole", (0.0, 0.0, 0.16), (0.0, 0.0, 2.94), 0.037, "ext_galv_zinc", seg=22),
        H.sphere("TS30_TopCap", (0.0, 0.0, 2.95), (0.084, 0.084, 0.054), "ext_galv_zinc", seg=18, rings=10),
        H.cyl("TS30_Disc", (0.0, -0.018, 2.66), (0.0, 0.018, 2.66), 0.325, "ext_galv_zinc", seg=36, bevel=0.004),
        H.lathe("TS30_Rim", [(0.312, -0.022), (0.332, -0.022), (0.332, 0.022), (0.312, 0.022), (0.312, -0.022)],
                (0.0, 0.0, 2.66), "enamel_red", seg=36, rot=(math.radians(90), 0, 0)),
        H.print_quad("TS30_FaceF", (0.0, 0.023, 2.66), (0.58, 0.58), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.255, 0.755, 0.495, 0.995), facing=1, flip_u=True),
        H.print_quad("TS30_FaceB", (0.0, -0.023, 2.66), (0.58, 0.58), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.255, 0.755, 0.495, 0.995), facing=-1, flip_u=False),
    ]
    for bi in range(4):
        ang = bi * math.tau / 4.0 + 0.4
        sign_30.append(H.cyl(f"TS30_Bolt_{bi}", (math.cos(ang) * 0.070, math.sin(ang) * 0.070, 0.170),
                             (math.cos(ang) * 0.070, math.sin(ang) * 0.070, 0.192), 0.009, "ext_iron_wrought", seg=6))
    for bz in (0.48, 0.88, 1.28, 1.68, 2.08):
        sign_30.append(H.cyl(f"TS30_Band_{bz:.2f}", (0.0, 0.0, bz), (0.0, 0.0, bz + 0.18), 0.0395, "enamel_red", seg=22))
    for cz in (2.48, 2.84):
        sign_30.append(H.cyl(f"TS30_Clamp_{cz:.2f}", (0.0, 0.0, cz - 0.015), (0.0, 0.0, cz + 0.015), 0.046, "ext_iron_wrought", seg=18, bevel=0.002))
        sign_30.append(H.box(f"TS30_Channel_{cz:.2f}", (0.0, -0.030, cz), (0.36, 0.022, 0.030), "ext_galv_zinc", bevel=0.003))
        for sx in (-0.14, -0.042, 0.042, 0.14):
            sign_30.append(H.cyl(f"TS30_Cbolt_{cz:.2f}_{sx:+.3f}", (sx, -0.044, cz), (sx, -0.014, cz), 0.006, "satin_inox", seg=6))

    # Part 3: AlleyArchSign (5.40m tubular steel Vietnamese neighborhood arch 'NGÕ 14 PHỐ AN SINH'!)
    alley_arch = []
    for sx in (-2.55, 2.55):
        alley_arch.append(H.box(f"ArchFoot_{sx:+.1f}", (sx, 0.0, 0.18), (0.34, 0.34, 0.36), "ext_concrete_washed", bevel=0.010))
        alley_arch.append(H.cyl(f"ArchPostA_{sx:+.1f}", (sx, -0.10, 0.34), (sx, -0.10, 4.45), 0.048, "ind_pump_blue", seg=10))
        alley_arch.append(H.cyl(f"ArchPostB_{sx:+.1f}", (sx, 0.10, 0.34), (sx, 0.10, 4.45), 0.048, "ind_pump_blue", seg=10))
        for rz in (1.2, 2.2, 3.2, 4.1):
            alley_arch.append(H.box(f"ArchRung_{sx:+.1f}_{rz:.1f}", (sx, 0.0, rz), (0.04, 0.24, 0.04), "ind_pump_blue", bevel=0.002))
    alley_arch.append(H.box("ArchHeader", (0.0, 0.0, 4.18), (5.24, 0.24, 0.92), "ind_pump_blue", bevel=0.010))
    alley_arch.append(H.print_quad("ArchSignF", (0.0, 0.128, 4.18), (4.86, 0.78), axis="Y", kind="print:urban_street_signs_atlas",
                                   uv_rect=(0.005, 0.505, 0.495, 0.745), facing=1, flip_u=True))
    alley_arch.append(H.print_quad("ArchSignB", (0.0, -0.128, 4.18), (4.86, 0.78), axis="Y", kind="print:urban_street_signs_atlas",
                                   uv_rect=(0.005, 0.505, 0.495, 0.745), facing=-1, flip_u=False))
    # Subtle warm alley bulb hanging under center of arch
    alley_arch.append(H.sphere("ArchBulb", (0.0, 0.0, 3.62), (0.11, 0.11, 0.14), "UrbanShopGlowB", seg=10, rings=6))

    # Part 4: SidewalkTeaStall (Classic Vietnamese sidewalk 'trà đá vỉa hè' set!)
    tea = [
        # Low wooden table (0.85 x 0.55 x 0.50m)
        H.box("TeaTableTop", (0.0, 0.0, 0.50), (0.86, 0.54, 0.04), "ext_ironwood_wet", bevel=0.006),
        H.box("TeaTableShelf", (0.0, 0.0, 0.16), (0.74, 0.44, 0.025), "ext_ironwood_wet", bevel=0.004),
        # Classic red Rạng Đông vacuum thermos + glass jar + enamel tray + cups
        H.cyl("TeaThermos", (-0.24, 0.05, 0.52), (-0.24, 0.05, 0.88), 0.064, "enamel_red", seg=12),
        H.cyl("TeaThermosCap", (-0.24, 0.05, 0.88), (-0.24, 0.05, 0.93), 0.048, "enamel_white_clinic", seg=10),
        H.cyl("TeaPitcher", (0.06, -0.04, 0.52), (0.06, -0.04, 0.74), 0.075, "plastic_blue", seg=12),
        H.box("TeaTray", (0.24, 0.02, 0.535), (0.26, 0.22, 0.022), "inox_brushed", bevel=0.003),
        # Folded canvas sidewalk sun-umbrella leaning beside table
        H.cyl("TeaUmbPole", (-0.64, -0.26, 0.0), (-0.54, -0.18, 2.05), 0.018, "ext_galv_zinc", seg=8),
        H.cyl("TeaUmbCloth", (-0.58, -0.21, 0.92), (-0.54, -0.18, 1.98), 0.11, "awning_blue", seg=10, r2=0.03),
    ]
    for lx in (-0.36, 0.36):
        for ly in (-0.20, 0.20):
            tea.append(H.box(f"TeaLeg_{lx:+.1f}_{ly:+.1f}", (lx, ly, 0.25), (0.045, 0.045, 0.48), "ext_ironwood_wet", bevel=0.003))
    # 4 low Vietnamese blue/red plastic sidewalk stools around table
    for idx, (sx, sy, scol) in enumerate(((-0.56, 0.46, "plastic_blue"), (0.12, 0.54, "enamel_red"), (0.64, 0.14, "plastic_blue"), (0.48, -0.44, "enamel_red"))):
        tea.append(H.box(f"TeaStool_{idx}", (sx, sy, 0.26), (0.25, 0.25, 0.032), scol, bevel=0.006))
        for dx in (-0.09, 0.09):
            for dy in (-0.09, 0.09):
                tea.append(H.cyl(f"TeaSLeg_{idx}_{dx:+.1f}_{dy:+.1f}", (sx + dx * 1.15, sy + dy * 1.15, 0.0), (sx + dx, sy + dy, 0.25), 0.012, scol, seg=6))

    # Part 5: FoodVendorCart (AAA Vietnamese sidewalk night porridge / pho pushcart w/ spoked wheels, bowls & stove!)
    cart = [
        H.box("CartChassis", (0.0, 0.0, 0.21), (1.40, 0.74, 0.048), "ext_iron_wrought", bevel=0.005, seg=2),
        H.box("CartBase", (0.0, 0.0, 0.55), (1.36, 0.72, 0.66), "inox_brushed", bevel=0.012, seg=2),
        H.box("CartCounter", (0.0, 0.0, 0.90), (1.46, 0.80, 0.052), "inox_brushed", bevel=0.008, seg=2),
        # Lower cabinet hinged doors + push handlebar on right end
        H.box("CartDoorL", (-0.32, -0.365, 0.55), (0.58, 0.018, 0.56), "inox_brushed", bevel=0.004, seg=2),
        H.box("CartDoorR", (0.32, -0.365, 0.55), (0.58, 0.018, 0.56), "inox_brushed", bevel=0.004, seg=2),
        H.pipe("CartPushBar", [(0.72, -0.28, 0.90), (0.86, -0.28, 0.94), (0.86, 0.28, 0.94), (0.72, 0.28, 0.90)], 0.015, "inox_brushed", res=5),
        # Upper aluminum-framed glass food showcase w/ interior shelf, stacked ceramic pho bowls, condiment jars & menu!
        H.box("CartGlassCab", (-0.18, 0.0, 1.32), (0.96, 0.66, 0.78), "Glass", bevel=0.002),
        H.box("CartGlassShelf", (-0.18, 0.0, 1.28), (0.90, 0.58, 0.018), "inox_brushed", bevel=0.003),
        H.print_quad("CartMenuF", (-0.18, 0.34, 1.32), (0.86, 0.68), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.755, 0.005, 0.995, 0.245), facing=1, flip_u=True),
        # Broth pot with rolled rim, domed lid, side handles & ladle + sloped corrugated awning roof + ribs!
        H.cyl("BrothPot", (0.46, 0.0, 0.92), (0.46, 0.0, 1.30), 0.195, "inox_brushed", seg=26, bevel=0.004),
        H.cyl("BrothPotRim", (0.46, 0.0, 1.29), (0.46, 0.0, 1.315), 0.208, "inox_brushed", seg=26),
        H.lathe("BrothLid", [(0, 1.36), (0.14, 1.345), (0.205, 1.315), (0.205, 1.305)], (0.46, 0.0, 0.0), "inox_brushed", seg=26),
        H.cyl("BrothLadle", (0.34, -0.18, 1.04), (0.56, -0.06, 1.44), 0.008, "inox_brushed", seg=10),
        H.box("CartRoof", (0.0, 0.0, 2.02), (1.74, 1.14, 0.052), "awning_red", bevel=0.006, seg=2, rot=(math.radians(-6), 0, 0)),
        H.cyl("CartBulbCord", (-0.10, 0.0, 1.88), (-0.10, 0.0, 2.00), 0.005, "plastic_black", seg=8),
        H.sphere("CartBulb", (-0.10, 0.0, 1.84), (0.085, 0.085, 0.105), "UrbanShopGlowB", seg=14, rings=8),
    ]
    AD.rect_ring(k_ad, cart, "CartGlassTrimF", -0.18, 0.332, 1.32, 0.98, 0.80, 0.028, 0.022, "inox_brushed", bevel=0.003, seg=2, side="Y")
    AD.rect_ring(k_ad, cart, "CartGlassTrimB", -0.18, -0.332, 1.32, 0.98, 0.80, 0.028, 0.022, "inox_brushed", bevel=0.003, seg=2, side="Y")
    for bi in range(4):
        cart.append(H.cyl(f"PhoBowl_{bi}", (-0.42, 0.0, 0.94 + bi * 0.055), (-0.42, 0.0, 0.99 + bi * 0.055), 0.085, "ceramic", seg=18, r2=0.062))
    for ji, jx in enumerate((-0.14, -0.02, 0.10)):
        cart.append(H.cyl(f"CondJar_{ji}", (jx, 0.02, 1.29), (jx, 0.02, 1.42), 0.036, "enamel_red" if ji == 0 else "ceramic", seg=14))
    for ri in range(7):
        rx = -0.78 + ri * 0.26
        cart.append(H.box(f"CartRoofRib_{ri}", (rx, 0.0, 2.055), (0.024, 1.12, 0.020), "awning_red", bevel=0.002, rot=(math.radians(-6), 0, 0)))
    for cx in (-0.64, 0.64):
        for cy in (-0.32, 0.32):
            cart.append(H.cyl(f"CartPost_{cx:+.1f}_{cy:+.1f}", (cx, cy, 0.90), (cx, cy, 2.00), 0.022, "inox_brushed", seg=14))
            cart.append(H.box(f"CartFork_{cx:+.1f}_{cy:+.1f}", (cx, cy, 0.16), (0.052, 0.068, 0.11), "ext_iron_wrought", bevel=0.003))
            cart.append(H.cyl(f"CartWheel_{cx:+.1f}_{cy:+.1f}", (cx - 0.032, cy, 0.11), (cx + 0.032, cy, 0.11), 0.11, "rubber", seg=22, bevel=0.006))
            cart.append(H.cyl(f"CartHub_{cx:+.1f}_{cy:+.1f}", (cx - 0.038, cy, 0.11), (cx + 0.038, cy, 0.11), 0.055, "ext_moto_chrome", seg=18))

    # Part 6: StreetUtilityCabinet (AAA municipal LV power + telecom cabinet w/ hinges, louvers, latches & conduits!)
    cab = [
        H.box("CabPlinth", (0.0, 0.0, 0.14), (1.30, 0.70, 0.28), "ext_concrete_washed", bevel=0.012, seg=2),
        H.box("CabMain", (-0.18, 0.0, 0.92), (0.82, 0.52, 1.28), "ind_olive_machinery", bevel=0.012, seg=2),
        H.box("CabCap", (-0.18, 0.0, 1.60), (0.90, 0.60, 0.075), "ind_olive_machinery", bevel=0.008, seg=2, rot=(math.radians(4), 0, 0)),
        H.box("CabDoorL", (-0.38, 0.266, 0.92), (0.37, 0.022, 1.18), "ind_olive_machinery", bevel=0.006, seg=2),
        H.box("CabDoorR", (0.02, 0.266, 0.92), (0.37, 0.022, 1.18), "ind_olive_machinery", bevel=0.006, seg=2),
        H.box("CabHandleL", (-0.22, 0.286, 0.94), (0.028, 0.028, 0.12), "ext_moto_chrome", bevel=0.004),
        H.box("CabHandleR", (-0.14, 0.286, 0.94), (0.028, 0.028, 0.12), "ext_moto_chrome", bevel=0.004),
        H.box("CabTelecom", (0.44, 0.0, 0.74), (0.34, 0.38, 0.92), "breaker_grey", bevel=0.010, seg=2),
        H.box("CabTeleDoor", (0.44, 0.196, 0.74), (0.30, 0.018, 0.84), "breaker_grey", bevel=0.005, seg=2),
        H.box("CabTeleCap", (0.44, 0.0, 1.215), (0.38, 0.44, 0.044), "ext_galv_zinc", bevel=0.005, seg=2, rot=(math.radians(6), 0, 0)),
        H.box("CabWarn", (-0.38, 0.282, 1.18), (0.24, 0.010, 0.24), "yellow_hazard", bevel=0.003),
    ]
    for hz in (0.52, 1.32):
        AD.hinge(k_ad, cab, f"CabHingeL_{hz:.2f}", (-0.57, 0.272, hz), axis="Z", length=0.072, leaf_dir=(1, 0, 0),
                 knuckle_r=0.009, leaf_w=0.022, leaf_t=0.004, mat="ext_iron_wrought", pin_mat="satin_inox", knuckles=3, face_dir=(0, 1, 0))
        AD.hinge(k_ad, cab, f"CabHingeR_{hz:.2f}", (0.21, 0.272, hz), axis="Z", length=0.072, leaf_dir=(1, 0, 0),
                 knuckle_r=0.009, leaf_w=0.022, leaf_t=0.004, mat="ext_iron_wrought", pin_mat="satin_inox", knuckles=3, face_dir=(0, 1, 0))
    for lx_v in (-0.38, 0.02):
        for kz in range(5):
            cab.append(H.box(f"CabLouv_{lx_v:+.2f}_{kz}", (lx_v, 0.280, 0.44 + kz * 0.036), (0.26, 0.014, 0.014),
                             "b1_corroded_steel", bevel=0.002, rot=(math.radians(-26), 0, 0)))
    for bx in (-0.56, 0.56):
        for by in (-0.28, 0.28):
            cab.append(H.cyl(f"CabAnchor_{bx:+.2f}_{by:+.2f}", (bx, by, 0.28), (bx, by, 0.305), 0.014, "ext_iron_wrought", seg=6))

    # Part 7: TreeGrateCurb (TCXDVN 362:2005 1.36x1.36m interlocking concrete tree pit curb + sculpted wet soil + cast grate!)
    tree_curb = []
    # 8 interlocking chamfered concrete curb blocks w/ expansion gaps + corner masonry miters
    for sy in (-0.64, 0.64):
        for sx in (-0.34, 0.34):
            tree_curb.append(H.box(f"TC_H_{sy:+.2f}_{sx:+.2f}", (sx, sy, 0.062), (0.665, 0.125, 0.125), "ext_concrete_washed", bevel=0.010, seg=2))
    for sx in (-0.64, 0.64):
        for sy in (-0.29, 0.29):
            tree_curb.append(H.box(f"TC_V_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.062), (0.125, 0.565, 0.125), "ext_concrete_washed", bevel=0.010, seg=2))
    # Sculpted organic wet tropical soil mound + mossy pebbles + cast-iron slotted grate frame
    def pit_soil_fn(u, v):
        x, y = (u - 0.5) * 1.14, (v - 0.5) * 1.14
        r = math.hypot(x, y)
        z = 0.045 + 0.042 * math.exp(-(r / 0.45) ** 2) + 0.010 * math.sin(x * 7.5 + y * 5.2)
        return (x, y, z)
    tree_curb.append(H.sculpted_grid("TC_SoilMound", 16, 16, pit_soil_fn, "ext_wet_soil", thickness=0.025))
    AD.rect_ring(k_ad, tree_curb, "TC_IronFrame", 0.0, 0.0, 0.095, 1.14, 1.14, 0.045, 0.022, "ext_iron_wrought", bevel=0.003, seg=2, side="Z")
    for gi in range(6):
        off = -0.44 + gi * 0.176
        if abs(off) > 0.24:
            tree_curb.append(H.box(f"TC_BarX_{gi}", (0.0, off, 0.095), (1.06, 0.022, 0.018), "ext_iron_wrought", bevel=0.002))
            tree_curb.append(H.box(f"TC_BarY_{gi}", (off, 0.0, 0.095), (0.022, 1.06, 0.018), "ext_iron_wrought", bevel=0.002))

    # Part 8: PublicTrashAndBlade (AAA hooded sidewalk bin w/ swing mouth + bolted freestanding lightbox blade sign!)
    trash_blade = [
        H.box("PubBinFoot", (-0.60, 0.0, 0.06), (0.45, 0.45, 0.12), "ext_concrete_washed", bevel=0.010, seg=2),
        H.box("PubBinBody", (-0.60, 0.0, 0.49), (0.38, 0.36, 0.74), "bio_green", bevel=0.014, seg=2),
        H.box("PubBinRim", (-0.60, 0.0, 0.85), (0.41, 0.39, 0.038), "bio_green", bevel=0.006, seg=2),
        H.box("PubBinHood", (-0.60, 0.0, 0.99), (0.42, 0.40, 0.24), "yellow_hazard", bevel=0.018, seg=2),
        H.box("PubBinMouth", (-0.60, 0.195, 0.96), (0.28, 0.028, 0.14), "plastic_black", bevel=0.004),
        H.box("PubBinFlap", (-0.60, 0.185, 0.98), (0.25, 0.014, 0.10), "inox_brushed", bevel=0.003, rot=(0.24, 0, 0)),
        # Freestanding sidewalk illuminated vertical blade sign ('PHỞ BÒ · CHÁO ĐÊM') w/ bolted truss base & bezel!
        H.box("BladeFoot", (0.45, 0.0, 0.055), (0.60, 0.48, 0.11), "ext_iron_wrought", bevel=0.008, seg=2),
        H.box("BladeFrame", (0.45, 0.0, 0.90), (0.52, 0.14, 1.48), "ext_iron_wrought", bevel=0.008, seg=2),
        H.box("BladeRainCap", (0.45, 0.0, 1.655), (0.58, 0.22, 0.036), "ext_galv_zinc", bevel=0.005, seg=2),
        H.print_quad("BladeF", (0.45, 0.076, 0.90), (0.46, 1.38), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.255, 0.005, 0.495, 0.245), facing=1, flip_u=True),
        H.print_quad("BladeB", (0.45, -0.076, 0.90), (0.46, 1.38), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.255, 0.005, 0.495, 0.245), facing=-1, flip_u=False),
    ]
    for sx in (0.18, 0.72):
        trash_blade.append(H.cyl(f"BladePost_{sx:.2f}", (sx, 0.0, 0.10), (sx, 0.0, 1.64), 0.018, "ext_iron_wrought", seg=14))
        for sy in (-0.18, 0.18):
            trash_blade.append(H.cyl(f"BladeFootBolt_{sx:.2f}_{sy:+.2f}", (sx, sy, 0.108), (sx, sy, 0.128), 0.010, "satin_inox", seg=6))
    AD.rect_ring(k_ad, trash_blade, "BladeBezelF", 0.45, 0.075, 0.90, 0.53, 1.49, 0.028, 0.016, "ext_galv_zinc", bevel=0.004, seg=2, side="Y")
    AD.rect_ring(k_ad, trash_blade, "BladeBezelB", 0.45, -0.075, 0.90, 0.53, 1.49, 0.028, 0.016, "ext_galv_zinc", bevel=0.004, seg=2, side="Y")

    return {
        "TrafficSignHospital": sign_hosp,
        "TrafficSignSpeed30": sign_30,
        "AlleyArchSign": alley_arch,
        "SidewalkTeaStall": tea,
        "FoodVendorCart": cart,
        "StreetUtilityCabinet": cab,
        "TreeGrateCurb": tree_curb,
        "PublicTrashAndBlade": trash_blade,
    }


# ======================================================================================
# 7. VIETNAMESE STREET VEHICLES (CTCC_URBAN_StreetVehicles, separate_parts=True)
#    VintageSedan, LightCargoTruck, OldBicycle — 100% original fictional AR03!
# ======================================================================================

def _add_car_wheel(objs, name, cx, cy, r_out=0.31, w=0.18):
    objs.append(H.cyl(f"{name}_Tire", (cx - w * 0.5, cy, r_out), (cx + w * 0.5, cy, r_out), r_out, "ext_moto_tire", seg=16))
    objs.append(H.cyl(f"{name}_Rim", (cx - w * 0.52, cy, r_out), (cx + w * 0.52, cy, r_out), r_out * 0.58, "ext_moto_alu", seg=14))


def build_street_vehicles():
    # Part 1: VintageSedan (4.36m 1998-2005 provincial 4-door sedan w/ sleek raked greenhouse, front faces -Y!)
    sedan = [
        H.box("SedChassis", (0.0, 0.0, 0.34), (1.66, 4.08, 0.16), "ext_moto_exhaust", bevel=0.01),
        # Sculpted 3-box lower beltline (hood + mid-body + trunk deck, tapered front nose)
        H.box("SedLowerMid", (0.0, 0.06, 0.64), (1.72, 3.74, 0.48), "car_silver_blue", bevel=0.06, seg=3),
        H.box("SedHoodSlope", (0.0, -1.48, 0.66), (1.64, 1.24, 0.34), "car_silver_blue", bevel=0.06, seg=3, rot=(math.radians(6), 0, 0)),
        H.box("SedTrunkDeck", (0.0, 1.62, 0.72), (1.66, 1.00, 0.36), "car_silver_blue", bevel=0.06, seg=3, rot=(math.radians(-4), 0, 0)),
        # Sleek tapered greenhouse roof + flush raked windshield & rear window (no boxy overhang!)
        H.box("SedRoof", (0.0, 0.14, 1.32), (1.36, 1.46, 0.10), "car_silver_blue", bevel=0.04, seg=2),
        H.box("SedCoreCab", (0.0, 0.14, 1.08), (1.38, 1.34, 0.42), "car_silver_blue", bevel=0.03, seg=2),
        # Sloped A-pillars & C-pillars + raked windshields clearly proud of cabin!
        H.box("SedWindF", (0.0, -0.68, 1.07), (1.34, 0.06, 0.56), "Glass", bevel=0.004, rot=(math.radians(-38), 0, 0)),
        H.box("SedWindR", (0.0, 0.96, 1.08), (1.34, 0.06, 0.54), "Glass", bevel=0.004, rot=(math.radians(40), 0, 0)),
        H.box("SedSideWin", (0.0, 0.14, 1.10), (1.42, 1.32, 0.34), "Glass", bevel=0.004),
        # Side mirrors
        H.box("SedMirL", (-0.86, -0.58, 0.94), (0.14, 0.10, 0.09), "steel_dark", bevel=0.01),
        H.box("SedMirR", ( 0.86, -0.58, 0.94), (0.14, 0.10, 0.09), "steel_dark", bevel=0.01),
        H.box("SedBumperF", (0.0, -2.12, 0.40), (1.72, 0.18, 0.22), "steel_dark", bevel=0.03, seg=2),
        H.box("SedBumperR", (0.0, 2.12, 0.42), (1.72, 0.18, 0.22), "steel_dark", bevel=0.03, seg=2),
        H.box("SedGrille", (0.0, -2.10, 0.62), (0.82, 0.05, 0.15), "plastic_black", bevel=0.005),
        H.print_quad("SedPlateF", (0.0, -2.22, 0.40), (0.38, 0.11), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.51, 0.13, 0.74, 0.24), facing=-1),
        H.print_quad("SedPlateR", (0.0, 2.22, 0.56), (0.38, 0.11), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.51, 0.13, 0.74, 0.24), facing=1, flip_u=True),
    ]
    for sx in (-0.64, 0.64):
        sedan.append(H.box(f"SedHead_{sx:+.1f}", (sx, -2.10, 0.64), (0.28, 0.06, 0.14), "Glass", bevel=0.008))
        sedan.append(H.box(f"SedTail_{sx:+.1f}", (sx, 2.10, 0.70), (0.32, 0.06, 0.16), "amb_red", bevel=0.008))
    for sx in (-0.80, 0.80):
        for wy in (-1.30, 1.26):
            _add_car_wheel(sedan, f"SedW_{sx:+.1f}_{wy:+.1f}", sx, wy, r_out=0.31, w=0.18)

    # Part 2: LightCargoTruck (4.85m 1.25-ton blue-cab canvas-bed Vietnamese delivery truck, front faces -Y!)
    truck = [
        H.box("TrkFrame", (0.0, 0.10, 0.46), (1.56, 4.55, 0.22), "ext_moto_exhaust", bevel=0.01),
        # Flat-nose blue steel truck cab (Y in [-2.35..-0.95])
        H.box("TrkCabLow", (0.0, -1.66, 0.96), (1.76, 1.38, 0.86), "truck_blue", bevel=0.04, seg=2),
        H.box("TrkCabTop", (0.0, -1.58, 1.66), (1.68, 1.24, 0.66), "truck_blue", bevel=0.04, seg=2),
        H.box("TrkWind", (0.0, -2.21, 1.64), (1.52, 0.08, 0.56), "Glass", bevel=0.0, rot=(math.radians(-12), 0, 0)),
        H.box("TrkBumperF", (0.0, -2.40, 0.48), (1.80, 0.18, 0.22), "steel_dark", bevel=0.012),
        H.print_quad("TrkPlateF", (0.0, -2.50, 0.48), (0.40, 0.12), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.51, 0.01, 0.74, 0.12), facing=-1),
        # Steel-sided flatbed + arched olive-grey rainproof canvas cargo box (Y in [-0.85..+2.35])
        H.box("TrkBedSide", (0.0, 0.74, 0.96), (1.84, 3.16, 0.58), "truck_blue", bevel=0.014),
        H.box("TrkCanvas", (0.0, 0.74, 1.78), (1.80, 3.12, 1.18), "truck_canvas", bevel=0.06, seg=2),
        H.print_quad("TrkPlateR", (-0.52, 2.34, 0.54), (0.40, 0.12), axis="Y", kind="print:urban_street_signs_atlas",
                     uv_rect=(0.51, 0.01, 0.74, 0.12), facing=1, flip_u=True),
    ]
    for sx in (-0.64, 0.64):
        truck.append(H.box(f"TrkHead_{sx:+.1f}", (sx, -2.36, 0.76), (0.28, 0.05, 0.16), "Glass", bevel=0.005))
        truck.append(H.box(f"TrkTail_{sx:+.1f}", (sx, 2.34, 0.66), (0.26, 0.05, 0.14), "amb_red", bevel=0.005))
    for sx in (-0.82, 0.82):
        for wy in (-1.52, 1.26):
            _add_car_wheel(truck, f"TrkW_{sx:+.1f}_{wy:+.1f}", sx, wy, r_out=0.35, w=0.22)

    # Part 3: OldBicycle (AAA 1.72m Vietnamese Thống Nhất steel commuter bicycle w/ spoked wheels, fenders, chainset & wire basket!)
    bike = []
    # Front & rear toroidal spoked wheels (r=0.32m, 16 spokes each, fenders & hubs!)
    tire_p = [(0.300 + math.cos(k * math.tau / 12.0) * 0.022, math.sin(k * math.tau / 12.0) * 0.019) for k in range(13)]
    rim_p = [(0.270, -0.012), (0.284, -0.012), (0.284, 0.012), (0.270, 0.012), (0.270, -0.012)]
    for wy, tag in ((-0.54, "F"), (0.54, "R")):
        bike.append(H.lathe(f"BikTire_{tag}", tire_p, (0.0, wy, 0.32), "ext_moto_tire", seg=28, rot=(0, math.radians(90), 0)))
        bike.append(H.lathe(f"BikRim_{tag}", rim_p, (0.0, wy, 0.32), "ext_moto_chrome", seg=28, rot=(0, math.radians(90), 0)))
        bike.append(H.cyl(f"BikHub_{tag}", (-0.045, wy, 0.32), (0.045, wy, 0.32), 0.022, "ext_moto_chrome", seg=16))
        for sp in range(14):
            ang = sp * math.tau / 14.0
            side = -0.026 if sp % 2 == 0 else 0.026
            bike.append(H.cyl(f"BikSpoke_{tag}_{sp}", (side, wy, 0.32),
                              (0.0, wy + math.cos(ang) * 0.272, 0.32 + math.sin(ang) * 0.272), 0.0026, "ext_moto_chrome", seg=5))
        # Curved wheel mudguard fender arc
        f_pts = [(0.0, wy + math.cos(math.radians(a)) * 0.335, 0.32 + math.sin(math.radians(a)) * 0.335) for a in range(15, 166, 15)]
        bike.append(H.pipe(f"BikFender_{tag}", f_pts, 0.020, "ind_pump_blue", res=4))
    # Twin fork blades, frame tubes, crankset chainring, chain guard, pedals, curved handlebars w/ grips & brake levers!
    for sx in (-0.036, 0.036):
        bike.append(H.cyl(f"BikFork_{sx:+.3f}", (sx, -0.54, 0.32), (sx * 0.45, -0.36, 0.72), 0.012, "ind_pump_blue", seg=12))
        bike.append(H.cyl(f"BikChainStay_{sx:+.3f}", (sx * 0.6, 0.06, 0.32), (sx, 0.54, 0.32), 0.011, "ind_pump_blue", seg=10))
        bike.append(H.cyl(f"BikSeatStay_{sx:+.3f}", (sx * 0.5, 0.16, 0.74), (sx, 0.54, 0.32), 0.009, "ind_pump_blue", seg=10))
    bike.extend([
        H.cyl("BikHeadTube", (0.0, -0.36, 0.70), (0.0, -0.34, 0.90), 0.020, "ind_pump_blue", seg=14),
        H.cyl("BikDownTube", (0.0, -0.36, 0.74), (0.0, 0.06, 0.32), 0.018, "ind_pump_blue", seg=14),
        H.cyl("BikStepTube", (0.0, -0.35, 0.56), (0.0, 0.11, 0.44), 0.015, "ind_pump_blue", seg=12),
        H.cyl("BikSeatTube", (0.0, 0.06, 0.32), (0.0, 0.18, 0.84), 0.018, "ind_pump_blue", seg=14),
        H.cyl("BikChainring", (0.038, 0.06, 0.32), (0.048, 0.06, 0.32), 0.088, "ext_moto_chrome", seg=22),
        H.box("BikChainGuard", (0.054, 0.28, 0.33), (0.018, 0.52, 0.11), "ind_pump_blue", bevel=0.006),
        H.cyl("BikCrankR", (0.048, 0.06, 0.32), (0.062, -0.06, 0.24), 0.009, "ext_moto_chrome", seg=10),
        H.box("BikPedalR", (0.105, -0.06, 0.24), (0.088, 0.062, 0.022), "rubber", bevel=0.004),
        H.cyl("BikCrankL", (-0.048, 0.06, 0.32), (-0.062, 0.18, 0.40), 0.009, "ext_moto_chrome", seg=10),
        H.box("BikPedalL", (-0.105, 0.18, 0.40), (0.088, 0.062, 0.022), "rubber", bevel=0.004),
        H.pipe("BikHandlebar", [
            (-0.27, -0.22, 0.94), (-0.24, -0.32, 0.95), (0.0, -0.34, 0.95), (0.24, -0.32, 0.95), (0.27, -0.22, 0.94)
        ], 0.012, "ext_moto_chrome", res=5),
        H.cyl("BikGripL", (-0.27, -0.22, 0.94), (-0.255, -0.295, 0.946), 0.017, "rubber", seg=12),
        H.cyl("BikGripR", (0.27, -0.22, 0.94), (0.255, -0.295, 0.946), 0.017, "rubber", seg=12),
        H.box("BikSaddle", (0.0, 0.20, 0.89), (0.19, 0.26, 0.068), "ext_moto_leather", bevel=0.022, seg=2),
        H.box("BikRackDeck", (0.0, 0.54, 0.68), (0.17, 0.44, 0.022), "ext_moto_chrome", bevel=0.005, seg=2),
        H.cyl("BikKickstand", (-0.03, 0.48, 0.32), (-0.18, 0.52, 0.01), 0.009, "ext_iron_wrought", seg=10),
        # Open-mesh wire front basket (bottom tray + top rim + woven ribs!)
        H.box("BikBaskBot", (0.0, -0.49, 0.68), (0.26, 0.22, 0.012), "ext_iron_wrought", bevel=0.002),
    ])
    for bz in (0.74, 0.81, 0.88):
        bike.append(H.pipe(f"BikBaskRim_{bz:.2f}", [
            (-0.14, -0.60, bz), (0.14, -0.60, bz), (0.14, -0.38, bz), (-0.14, -0.38, bz)
        ], 0.005, "ext_iron_wrought", res=3, cyclic=True))
    for k_r in range(5):
        bx = -0.12 + k_r * 0.06
        bike.append(H.cyl(f"BikBaskRibF_{k_r}", (bx, -0.60, 0.68), (bx, -0.60, 0.88), 0.004, "ext_iron_wrought", seg=6))
        bike.append(H.cyl(f"BikBaskRibB_{k_r}", (bx, -0.38, 0.68), (bx, -0.38, 0.88), 0.004, "ext_iron_wrought", seg=6))

    return {
        "VintageSedan": sedan,
        "LightCargoTruck": truck,
        "OldBicycle": bike,
    }


def main():
    t0 = time.time()
    only: set[str] | None = None
    if "--only" in sys.argv:
        idx = sys.argv.index("--only")
        if idx + 1 < len(sys.argv):
            only = {s.strip() for s in sys.argv[idx + 1].split(",") if s.strip()}
    def want(tag: str) -> bool:
        return only is None or tag in only

    print("=== Building An Sinh Surrounding Neighborhood Kits (Blender 4.5 Cycles PBR, DEC-WORLD-09) ===", flush=True)

    if want("TubeHouse3F"):
        H.export_hero_asset(
            "CTCC_URBAN_TubeHouse3F",
            build_tube_house_3f,
            atlas_specs={"URBAN_TubeHouse": {"res": 2048, "bake_r": True, "parts": ["TubeBody"]}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=10,
            passthrough_kinds=("UrbanWinWarmB", "UrbanWinNightB", "UrbanShopGlowB", "Glass"),
        )

    if want("CornerHouse"):
        H.export_hero_asset(
            "CTCC_URBAN_CornerHouse",
            build_corner_house,
            atlas_specs={"URBAN_CornerHouse": {"res": 2048, "bake_r": True, "parts": ["CornerBody"], "print_boost": 2.6}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=10,
            passthrough_kinds=("UrbanWinWarmB", "UrbanWinNightB", "UrbanShopGlowB", "Glass"),
        )

    if want("TileRoofHouse"):
        H.export_hero_asset(
            "CTCC_URBAN_TileRoofHouse",
            build_tile_roof_house,
            atlas_specs={"URBAN_TileHouse": {"res": 2048, "bake_r": True, "parts": ["TileBody"]}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=10,
            passthrough_kinds=("UrbanWinWarmB", "UrbanWinNightB", "UrbanShopGlowB", "Glass"),
        )

    if want("CollectiveBlock"):
        H.export_hero_asset(
            "CTCC_URBAN_CollectiveBlock",
            build_collective_block,
            atlas_specs={"URBAN_Collective": {"res": 2048, "bake_r": True, "parts": ["CollectiveBody"]}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=10,
            passthrough_kinds=("UrbanWinWarmB", "UrbanWinNightB", "Glass"),
        )

    if want("BusShelter"):
        H.export_hero_asset(
            "CTCC_URBAN_BusShelter",
            build_bus_shelter,
            atlas_specs={"URBAN_BusShelter": {"res": 1024, "bake_r": True, "parts": ["BusBody"], "print_boost": 2.8}},
            make_lods=True,
            separate_parts=False,
            render=False,
            ao_samples=10,
            passthrough_kinds=("Glass", "UrbanShopGlowB"),
        )

    if want("StreetPropsKit"):
        H.export_hero_asset(
            "CTCC_URBAN_StreetPropsKit",
            build_street_props_kit,
            atlas_specs={"URBAN_StreetProps": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.8}},
            make_lods=False,
            separate_parts=True,
            render=False,
            ao_samples=10,
            passthrough_kinds=("Glass", "UrbanShopGlowB"),
        )

    if want("StreetVehicles"):
        H.export_hero_asset(
            "CTCC_URBAN_StreetVehicles",
            build_street_vehicles,
            atlas_specs={"URBAN_Vehicles": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
            make_lods=False,
            separate_parts=True,
            render=False,
            ao_samples=10,
            passthrough_kinds=("Glass", "WarmGlow", "CrimsonGlow"),
        )

    print(f"\n[NEIGHBORHOOD BLENDER KITS COMPLETE] Total elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
