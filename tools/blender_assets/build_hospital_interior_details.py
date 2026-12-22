"""Build An Sinh's 15 hospital interior fixtures in Blender 4.5 with Cycles PBR baking.

Each CTCC_INTERIOR_* FBX preserves its exact metric pivot, front-facing (-Y) orientation,
footprint, single-mesh / single-material contract (CheckMountedInteriorDetails PASS),
while upgrading geometry and textures to museum-grade Cycles-baked B (2005) <-> R (2012)
PBR with raytraced Ambient Occlusion, edge wear, crevice grime, and crisp Vietnamese prints.

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/build_hospital_interior_details.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
for sub in ("", "loc02", "loc03", "hall_staff", "loc01", "campus_v2"):
    p = str(HERE / sub) if sub else str(HERE)
    if p not in sys.path:
        sys.path.insert(0, p)

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import campus_v2_lib as V2  # noqa: E402
import aaa_detail_lib as AD  # noqa: E402


def cell_rect(col: int, row: int, pad: float = 0.014):
    """UV rect (u0, v0, u1, v1) for cell (col, row) in a 4x4 Pillow atlas (row 0 = top)."""
    u0 = (col + pad) / 4.0
    u1 = (col + 1.0 - pad) / 4.0
    v0 = (3.0 - row + pad) / 4.0
    v1 = (4.0 - row - pad) / 4.0
    return (u0, v0, u1, v1)


# Labels in ArtSource/CampusV2/prints/labels_medical_atlas.png
UV_SALINE    = cell_rect(0, 0)
UV_ALCOHOL   = cell_rect(1, 0)
UV_FORMALIN  = cell_rect(2, 0)
UV_BIOHAZARD = cell_rect(3, 0)
UV_ARCHIVE   = cell_rect(0, 1)
UV_SOAP      = cell_rect(1, 1)
UV_SHIPPING  = cell_rect(2, 1)
UV_WETFLOOR  = cell_rect(3, 1)
UV_FIRE      = cell_rect(0, 2)
UV_HV        = cell_rect(1, 2)
UV_DIRECTOR  = cell_rect(2, 2)
UV_THERMOS   = cell_rect(3, 2)
UV_HANDWASH  = cell_rect(0, 3)
UV_DRINKING  = cell_rect(1, 3)
UV_CLEAN     = cell_rect(2, 3)
UV_LAUNDRY   = cell_rect(3, 3)


def rounded_rings(name: str, rings, center, kind: str, seg_corner: int = 5):
    """Closed rounded rectangle loft (basin, tray, draped towel, hamper bag)."""
    vertices = []
    for width, depth, radius, z in rings:
        for corner_x, corner_y, start in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for step in range(seg_corner):
                a = math.radians(start + (90.0 / seg_corner) * step)
                vertices.append((
                    center[0] + corner_x * (width * 0.5 - radius) + radius * math.cos(a),
                    center[1] + corner_y * (depth * 0.5 - radius) + radius * math.sin(a),
                    z,
                ))
    n = seg_corner * 4
    faces = [tuple(reversed(range(n)))]
    for row in range(len(rings) - 1):
        for corner in range(n):
            a = row * n + corner
            b = row * n + (corner + 1) % n
            faces.append((a, b, b + n, a + n))
    faces.append(tuple(range(len(vertices) - n, len(vertices))))
    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata(vertices, [], faces)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj = C.finalize_mesh(obj, name, "Black", smooth_angle=44.0)
    return H.set_kind(obj, kind)


def fastener(objs, x: float, y: float, z: float, radius: float = 0.0055):
    objs.append(H.cyl("ScrewHead", (x, y, z), (x, y - 0.0032, z), radius, "ext_moto_chrome", seg=8))
    objs.append(H.box("ScrewSlot", (x, y - 0.0035, z), (radius * 1.2, 0.001, 0.0015), "plastic_black", bevel=0.0002, rot=(0, 0.38, 0)))


def caster(objs, x: float, y: float, z: float = 0.038):
    objs.append(H.cyl("CasterTire", (x - 0.013, y, z), (x + 0.013, y, z), 0.036, "rubber", seg=16))
    objs.append(H.cyl("CasterHub", (x - 0.016, y, z), (x + 0.016, y, z), 0.019, "ext_moto_chrome", seg=12))
    objs.append(H.box("CasterFork", (x + 0.020, y, z + 0.026), (0.014, 0.042, 0.060), "inox_brushed", bevel=0.002))
    objs.append(H.cyl("CasterStem", (x, y, z + 0.052), (x, y, z + 0.070), 0.022, "inox_brushed", seg=10))


def print_label_front(objs, name: str, x: float, y: float, z: float, w: float, h: float, uv_rect, sheet: str = "labels_medical_atlas"):
    objs.append(H.print_quad(name, (x, y, z), (w, h), axis="Y", kind=f"print:{sheet}", uv_rect=uv_rect, facing=-1))


# ======================================================================================
# 1. WASH SINK — Sculpted 3D Beveled Tile Splashback + Tarnished Mirror + T-Valves + Tap
# ======================================================================================

def build_wash_sink():
    objs = []
    # 3D individually beveled ceramic splashback tile grid (6 cols x 4 rows) on mortar bed!
    objs.append(H.box("SplashMortar", (0.0, -0.012, 1.055), (0.88, 0.020, 0.70), "plaster", bevel=0.003))
    cols, rows = 6, 4
    tw, th = 0.141, 0.168
    for r in range(rows):
        for c in range(cols):
            tx = -0.355 + c * 0.142
            tz = 0.798 + r * 0.171
            objs.append(H.box(f"Tile_{r}_{c}", (tx, -0.024, tz), (tw - 0.004, 0.014, th - 0.004), "tile_lab_white", bevel=0.003))
    # Aluminum perimeter edge trim molding around splashback
    objs.append(H.box("TileTrimTop", (0.0, -0.023, 1.404), (0.884, 0.020, 0.012), "inox_brushed", bevel=0.002))
    objs.append(H.box("TileTrimBot", (0.0, -0.023, 0.706), (0.884, 0.020, 0.012), "inox_brushed", bevel=0.002))

    # Wall-mounted framed Vietnamese hospital mirror + glass shelf above basin (z=1.18..1.66)
    objs.append(H.box("MirrorFrame", (0.0, -0.036, 1.445), (0.42, 0.022, 0.50), "inox_brushed", bevel=0.004))
    objs.append(H.box("MirrorGlass", (0.0, -0.048, 1.445), (0.378, 0.006, 0.456), "mirror_baked", bevel=0.001))
    # Stainless toothbrush/soap shelf beneath mirror
    objs.append(H.box("MirrorShelf", (0.0, -0.088, 1.155), (0.42, 0.112, 0.014), "inox_brushed", bevel=0.003))
    objs.append(H.pipe("ShelfRail", [(-0.19, -0.042, 1.192), (-0.19, -0.132, 1.192), (0.19, -0.132, 1.192), (0.19, -0.042, 1.192)], 0.0045, "ext_moto_chrome", res=3))

    # Enamel handwash sign mounted neatly above mirror (z=1.78)
    objs.append(H.box("EnamelNotice", (0.0, -0.024, 1.775), (0.33, 0.016, 0.132), "hospital_enamel_mint", bevel=0.004))
    print_label_front(objs, "HandwashPrint", 0.0, -0.034, 1.775, 0.305, 0.112, UV_HANDWASH)
    for sx in (-0.15, 0.15):
        fastener(objs, sx, -0.033, 1.775, 0.0048)

    # Vitreous porcelain basin + molded rear ledge
    objs.append(H.box("BasinBackLedge", (0.0, -0.072, 0.892), (0.638, 0.138, 0.098), "ceramic", bevel=0.020))
    objs.append(rounded_rings("VitreousBasin", (
        (0.295, 0.185, 0.078, 0.726), (0.420, 0.265, 0.096, 0.739), (0.565, 0.354, 0.115, 0.833),
        (0.618, 0.374, 0.125, 0.873), (0.618, 0.374, 0.125, 0.894), (0.578, 0.335, 0.113, 0.909),
        (0.484, 0.268, 0.103, 0.897), (0.406, 0.218, 0.090, 0.853), (0.276, 0.151, 0.068, 0.784),
        (0.152, 0.108, 0.047, 0.773),
    ), (0.0, -0.247), "ceramic"))
    # Recessed soap pocket on left ledge with white bar soap
    objs.append(H.box("BarSoap", (-0.21, -0.095, 0.948), (0.088, 0.056, 0.024), "plastic_ivory", bevel=0.009, rot=(0, 0, 0.14)))

    # Chrome waste drain strainer + overflow ring
    objs.append(H.cyl("DrainBezel", (0.0, -0.247, 0.774), (0.0, -0.247, 0.779), 0.030, "ext_moto_chrome", seg=16))
    for i in range(6):
        a = i * math.tau / 6.0
        dx, dy = 0.014 * math.sin(a), -0.247 + 0.014 * math.cos(a)
        objs.append(H.cyl(f"DrainHole_{i}", (dx, dy, 0.778), (dx, dy, 0.780), 0.0034, "plastic_black", seg=6))
    objs.append(H.cyl("OverflowRing", (0.0, -0.106, 0.864), (0.0, -0.113, 0.864), 0.012, "ext_moto_chrome", seg=12))
    objs.append(H.cyl("OverflowHole", (0.0, -0.113, 0.864), (0.0, -0.115, 0.864), 0.007, "plastic_black", seg=10))

    # Hospital chrome gooseneck faucet + dual wrist-blade/cross handles (hot/cold buttons)
    objs.append(H.cyl("TapEsc", (0.0, -0.079, 0.938), (0.0, -0.079, 0.960), 0.028, "ext_moto_chrome", seg=16))
    objs.append(H.pipe("Gooseneck", [
        (0.0, -0.079, 0.955), (0.0, -0.079, 1.055), (0.0, -0.096, 1.092),
        (0.0, -0.140, 1.106), (0.0, -0.228, 1.104), (0.0, -0.250, 1.084), (0.0, -0.250, 1.056),
    ], 0.011, "ext_moto_chrome", res=5))
    objs.append(H.cyl("Aerator", (0.0, -0.250, 1.048), (0.0, -0.250, 1.064), 0.014, "ext_moto_chrome", seg=14))
    for side, col_kind in ((-1, "enamel_red"), (1, "plastic_blue")):
        hx = side * 0.068
        objs.append(H.cyl(f"ValveBody_{side}", (hx, -0.079, 0.938), (hx, -0.079, 0.986), 0.015, "ext_moto_chrome", seg=12))
        objs.append(H.box(f"Lever_{side}", (hx + side * 0.032, -0.079, 0.985), (0.072, 0.018, 0.012), "ext_moto_chrome", bevel=0.004))
        objs.append(H.cyl(f"TempDot_{side}", (hx, -0.079, 0.988), (hx, -0.079, 0.993), 0.007, col_kind, seg=10))

    # Exposed P-trap + brass slip nuts + wall escutcheon + braided supply hoses & T-angle shutoff valves
    objs.append(H.pipe("BottleTrapPipe", [(0.0, -0.247, 0.728), (0.0, -0.247, 0.504), (0.0, -0.145, 0.504), (0.0, -0.016, 0.504)], 0.020, "inox_brushed", res=4))
    objs.append(H.lathe("TrapCup", ((0.031, 0), (0.038, 0.012), (0.038, 0.138), (0.026, 0.152)), (0.0, -0.247, 0.456), "ext_moto_chrome", seg=20))
    objs.append(H.cyl("WallDrainCollar", (0.0, -0.014, 0.504), (0.0, -0.030, 0.504), 0.038, "ext_moto_chrome", seg=16))
    for sx in (-0.22, 0.22):
        objs.append(H.pipe(f"Bracket_{sx:+.2f}", [(sx, -0.026, 0.575), (sx, -0.220, 0.760), (sx, -0.285, 0.774)], 0.014, "hospital_enamel_mint", res=3))
        vx = sx * 0.50
        # Brass angle shutoff valve + wall flange + curved braided stainless supply line
        objs.append(H.cyl(f"AngleFlange_{sx:+.2f}", (vx, -0.014, 0.544), (vx, -0.028, 0.544), 0.024, "ext_moto_chrome", seg=12))
        objs.append(H.cyl(f"AngleValve_{sx:+.2f}", (vx, -0.026, 0.544), (vx, -0.078, 0.544), 0.013, "brass", seg=10))
        objs.append(H.box(f"AngleKnob_{sx:+.2f}", (vx, -0.088, 0.544), (0.034, 0.014, 0.012), "ext_moto_chrome", bevel=0.003))
        objs.append(H.pipe(f"BraidedHose_{sx:+.2f}", [
            (vx, -0.062, 0.556), (vx * 0.92, -0.105, 0.67), (vx * 0.76, -0.095, 0.80), (vx * 0.62, -0.082, 0.910)
        ], 0.0072, "inox_brushed", res=4))
    return objs


# ======================================================================================
# 2. SOAP & TOWEL — Labeled Antiseptic Dispenser + Sculpted Rippled Draped Cotton Towel
# ======================================================================================

def build_soap_and_towel():
    objs = []
    # Glazed ceramic wall soap dish + stainless wall bracket
    objs.append(H.box("SoapShelf", (0.0, -0.068, 0.018), (0.194, 0.130, 0.028), "ceramic", bevel=0.010))
    for sx in (-0.078, 0.078):
        fastener(objs, sx, -0.134, 0.020, 0.0044)
    # Glossy amber pump flask with printed Vietnamese antiseptic label!
    objs.append(H.lathe("SoapFlask", ((0, 0), (0.041, 0), (0.046, 0.012), (0.045, 0.122),
                                      (0.026, 0.148), (0.020, 0.165), (0, 0.165)), (-0.026, -0.071, 0.034), "amber_bottle", seg=24))
    objs.append(H.cyl("PumpCollar", (-0.026, -0.071, 0.180), (-0.026, -0.071, 0.206), 0.024, "plastic_ivory", seg=16))
    objs.append(H.pipe("PumpNozzle", [(-0.026, -0.071, 0.196), (-0.026, -0.071, 0.228), (-0.026, -0.114, 0.224)], 0.0095, "plastic_ivory", res=4))
    # Front curved label badge on bottle
    print_label_front(objs, "SoapLabel", -0.026, -0.118, 0.104, 0.064, 0.074, UV_SOAP)
    # Small green antiseptic cake beside bottle
    objs.append(H.box("SpareSoap", (0.052, -0.070, 0.045), (0.056, 0.042, 0.022), "bio_green", bevel=0.007, rot=(0, 0, -0.22)))

    # Chrome towel rail + escutcheons + realistically rippled draped cotton hand towel!
    for sx in (0.116, 0.314):
        objs.append(H.cyl(f"TowelPlate_{sx:.2f}", (sx, 0.002, 0.053), (sx, -0.010, 0.053), 0.021, "ext_moto_chrome", seg=14))
    objs.append(H.pipe("TowelBar", [
        (0.116, -0.009, 0.053), (0.116, -0.064, 0.053), (0.134, -0.082, 0.053),
        (0.296, -0.082, 0.053), (0.314, -0.064, 0.053), (0.314, -0.009, 0.053),
    ], 0.0075, "ext_moto_chrome", res=4))

    def towel_front(u, v):
        x = 0.142 + u * 0.154
        ripple = 0.008 * math.sin(u * math.tau * 2.5 + 0.4) * (1.0 - v * 0.65)
        y = -0.095 - ripple - 0.010 * math.sin(v * math.pi)
        z = -0.108 + v * 0.168
        return (x, y, z)

    def towel_back(u, v):
        x = 0.145 + u * 0.148
        ripple = 0.006 * math.sin(u * math.tau * 2.0) * (1.0 - v * 0.7)
        y = -0.071 + ripple
        z = -0.095 + v * 0.154
        return (x, y, z)

    objs.append(H.sculpted_grid("TowelFrontDrape", 14, 10, towel_front, "linen_hospital", thickness=0.006))
    objs.append(H.sculpted_grid("TowelBackDrape", 12, 8, towel_back, "linen_hospital", thickness=0.005))
    objs.append(H.cyl("TowelFoldTop", (0.142, -0.083, 0.058), (0.296, -0.083, 0.058), 0.015, "linen_hospital", seg=14))
    objs.append(H.box("TowelHemStripe", (0.219, -0.101, -0.088), (0.150, 0.004, 0.012), "doctor_blouse", bevel=0.001))
    return objs


# ======================================================================================
# 3. PEDAL BIN — Brushed Inox Body + Overhanging Biohazard Liner Bag + Rear Linkage Rod
# ======================================================================================

def build_pedal_bin():
    objs = []
    objs.append(H.lathe("BinBody", ((0, 0), (0.138, 0), (0.148, 0.015), (0.143, 0.042), (0.142, 0.378),
                                    (0.149, 0.409), (0.146, 0.418), (0, 0.422)), (0, 0, 0), "inox_brushed", seg=28))
    objs.append(H.lathe("RubberFoot", ((0.126, 0.006), (0.154, 0.006), (0.154, 0.038), (0.129, 0.043)), (0, 0, 0), "rubber", seg=24))
    # Wrinkled overhanging yellow medical liner cuff peeking out under lid rim!
    def liner_fn(u, v):
        ang = u * math.tau
        rad = 0.149 + 0.006 * math.sin(ang * 7.0) * (1.0 - v) + 0.004 * math.cos(ang * 11.0)
        z = 0.352 + v * 0.068 - 0.012 * (1.0 - v) * abs(math.sin(ang * 3.0))
        return (rad * math.cos(ang), rad * math.sin(ang), z)
    objs.append(H.sculpted_grid("LinerCuff", 28, 4, liner_fn, "yellow_hazard", thickness=0.003))
    objs.append(H.lathe("BinLid", ((0, 0.417), (0.139, 0.417), (0.151, 0.424), (0.151, 0.445),
                                   (0.134, 0.456), (0, 0.460)), (0, 0, 0), "enamel_white_clinic", seg=28))
    objs.append(H.box("LidHinge", (0, 0.142, 0.415), (0.084, 0.034, 0.044), "ext_moto_chrome", bevel=0.004))
    # Rear articulated vertical pushrod connecting foot pedal to lid hinge
    objs.append(H.cyl("RearLinkRod", (0, 0.154, 0.038), (0, 0.154, 0.418), 0.0055, "ext_moto_chrome", seg=8))
    objs.append(H.box("PedalArm", (0, -0.158, 0.033), (0.094, 0.124, 0.024), "inox_brushed", bevel=0.007))
    for ty in (-0.201, -0.187, -0.173):
        objs.append(H.box(f"Tread_{ty:.3f}", (0, ty, 0.046), (0.077, 0.007, 0.006), "rubber", bevel=0.002))
    # Front biohazard waste label plate
    print_label_front(objs, "BinBioLabel", 0.0, -0.145, 0.225, 0.128, 0.128, UV_BIOHAZARD)
    return objs


# ======================================================================================
# 4. WATER STATION — Insulated Inox Drinking Urn + Sight Gauge + Stacked Enamel Cups
# ======================================================================================

def build_water_station():
    objs = []
    # Angle-iron enameled hospital stand + leveling feet
    for sx in (-0.25, 0.25):
        for sy in (-0.339, -0.075):
            objs.append(H.box(f"Leg_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.399), (0.030, 0.030, 0.778), "hospital_enamel_mint", bevel=0.004))
            objs.append(H.box(f"Foot_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.020), (0.044, 0.045, 0.040), "rubber", bevel=0.004))
    for sz in (0.279, 0.780):
        objs.append(H.box(f"Shelf_{sz:.2f}", (0, -0.211, sz), (0.562, 0.354, 0.030), "hospital_enamel_mint", bevel=0.007))
        objs.append(H.box(f"Lip_{sz:.2f}", (0, -0.380, sz - 0.015), (0.550, 0.017, 0.036), "hospital_enamel_mint", bevel=0.003))
    # Removable inox drip tray + slotted grate
    objs.append(H.box("DripTray", (0, -0.355, 0.808), (0.478, 0.218, 0.026), "inox_brushed", bevel=0.008))
    for i in range(-7, 8):
        objs.append(H.box(f"Grate_{i}", (i * 0.028, -0.355, 0.822), (0.007, 0.172, 0.003), "b1_corroded_steel", bevel=0.001))
    # Heavy stainless insulated urn + rolled ribs + welded side drop handles + sight-glass gauge
    objs.append(H.lathe("UrnBody", ((0.141, 0), (0.154, 0.010), (0.178, 0.028), (0.177, 0.342),
                                    (0.170, 0.370), (0.158, 0.398), (0, 0.410)), (0, -0.179, 0.802), "inox_brushed", seg=32))
    for rz in (0.834, 1.015, 1.157):
        objs.append(H.lathe(f"UrnBand_{rz:.2f}", ((0.168, -0.010), (0.183, -0.006), (0.183, 0.006), (0.172, 0.010)),
                            (0, -0.179, rz), "rubber" if rz != 1.015 else "ext_moto_chrome", seg=28))
    for side in (-1, 1):
        objs.append(H.pipe(f"SideHandle_{side}", [
            (side * 0.176, -0.179, 1.09), (side * 0.218, -0.179, 1.08),
            (side * 0.218, -0.179, 0.99), (side * 0.176, -0.179, 0.98)
        ], 0.008, "ext_moto_chrome", res=3))
    # Vertical clear sight-glass water-level tube on front-right of urn
    objs.append(H.cyl("SightGlass", (0.092, -0.345, 0.88), (0.092, -0.345, 1.12), 0.009, "saline_glass", seg=10))
    for gz in (0.875, 1.125):
        objs.append(H.cyl(f"SightCap_{gz:.2f}", (0.092, -0.320, gz), (0.092, -0.354, gz), 0.013, "brass", seg=10))
    objs.append(H.box("LidKnob", (0, -0.180, 1.234), (0.114, 0.042, 0.042), "plastic_black", bevel=0.012))
    # Brass & chrome gravity tap + Bakelite push lever
    objs.append(H.pipe("GravityTap", [(0, -0.343, 0.950), (0, -0.422, 0.950), (0, -0.438, 0.941), (0, -0.438, 0.912)], 0.013, "ext_moto_chrome", res=4))
    objs.append(H.box("TapLever", (0, -0.413, 0.980), (0.052, 0.064, 0.016), "plastic_red", bevel=0.005))
    # Stacked upside-down stainless drinking cups on lower shelf + 1 resting on drip grate!
    for cx, cy, cz in ((-0.16, -0.22, 0.296), (-0.06, -0.22, 0.296), (-0.11, -0.22, 0.372), (0.15, -0.355, 0.824)):
        objs.append(H.lathe(f"Cup_{cx:.2f}_{cz:.2f}", ((0, 0), (0.036, 0), (0.039, 0.078), (0.035, 0.080), (0.032, 0.008), (0, 0.008)),
                            (cx, cy, cz), "enamel_white", seg=16))
        objs.append(H.pipe(f"CupH_{cx:.2f}_{cz:.2f}", [(cx + 0.038, cy, cz + 0.020), (cx + 0.056, cy, cz + 0.026),
                                                       (cx + 0.056, cy, cz + 0.058), (cx + 0.038, cy, cz + 0.064)], 0.0045, "enamel_blue", res=3))
    # Enamel drinking notice plaque above
    objs.append(H.box("DrinkPlaque", (0, -0.039, 1.430), (0.362, 0.022, 0.138), "hospital_enamel_mint", bevel=0.004))
    print_label_front(objs, "DrinkPrint", 0, -0.052, 1.430, 0.340, 0.116, UV_DRINKING)
    for sx in (-0.167, 0.167):
        fastener(objs, sx, -0.052, 1.430)
    return objs


# ======================================================================================
# 5. OVERBED TABLE — Telescoping C-Frame + Laminated Oak Top + Protective Rim + Knob
# ======================================================================================

def build_overbed_table():
    objs = []
    for sy in (-0.154, 0.154):
        objs.append(H.box(f"BaseLeg_{sy:+.2f}", (-0.026, sy, 0.119), (0.652, 0.040, 0.034), "hospital_enamel_mint", bevel=0.008))
        caster(objs, -0.313, sy)
        caster(objs, 0.268, sy)
    objs.append(H.box("BaseCross", (-0.294, 0, 0.119), (0.042, 0.348, 0.036), "hospital_enamel_mint", bevel=0.005))
    objs.append(H.box("OuterPost", (-0.303, 0, 0.366), (0.050, 0.066, 0.484), "hospital_enamel_mint", bevel=0.007))
    objs.append(H.box("InnerPost", (-0.303, 0, 0.654), (0.029, 0.042, 0.338), "ext_moto_chrome", bevel=0.005))
    objs.append(H.cyl("LockKnob", (-0.300, -0.034, 0.566), (-0.300, -0.066, 0.566), 0.020, "plastic_black", seg=14))
    objs.append(H.box("Cantilever", (-0.054, 0, 0.802), (0.534, 0.052, 0.050), "hospital_enamel_mint", bevel=0.008))
    objs.append(H.box("TableTop", (0, 0, 0.842), (0.750, 0.420, 0.033), "laminate_oak", bevel=0.012))
    for sy in (-0.203, 0.203):
        objs.append(H.box(f"RimLong_{sy:+.2f}", (0, sy, 0.858), (0.730, 0.013, 0.020), "inox_brushed", bevel=0.004))
    for sx in (-0.368, 0.368):
        objs.append(H.box(f"RimEnd_{sx:+.2f}", (sx, 0, 0.858), (0.013, 0.394, 0.020), "inox_brushed", bevel=0.004))
    return objs


# ======================================================================================
# 6. BEDSIDE THINGS — Floral Rạng Đông Thermos + 3-Tier Inox Tiffin + Cup + Pill Blisters
# ======================================================================================

def build_bedside_things():
    objs = []
    # Iconic Vietnamese red/floral Rạng Đông thermos
    objs.append(H.lathe("ThermosBody", ((0, 0), (0.052, 0), (0.057, 0.018), (0.056, 0.228), (0.042, 0.250),
                                        (0.034, 0.266), (0, 0.266)), (-0.098, 0.018, 0.0), "thermos_red", seg=24))
    objs.append(H.lathe("ThermosCap", ((0.034, 0), (0.046, 0.004), (0.050, 0.020), (0.047, 0.042), (0, 0.043)),
                        (-0.098, 0.018, 0.253), "plastic_ivory", seg=20))
    objs.append(H.pipe("ThermosHandle", [(-0.144, 0.018, 0.222), (-0.166, 0.018, 0.208), (-0.172, 0.018, 0.122),
                                         (-0.156, 0.018, 0.082), (-0.150, 0.018, 0.078)], 0.007, "plastic_ivory", res=4))
    print_label_front(objs, "ThermosBand", -0.098, -0.040, 0.125, 0.072, 0.115, UV_THERMOS)

    # Enamel drinking mug with blue rolled lip & stainless teaspoon
    objs.append(H.lathe("EnamelCup", ((0, 0), (0.029, 0), (0.036, 0.008), (0.040, 0.082), (0.039, 0.087),
                                      (0.035, 0.083), (0.030, 0.014), (0, 0.012)), (0.028, -0.042, 0.0), "enamel_white", seg=20))
    objs.append(H.lathe("CupBlueRim", ((0.037, 0.084), (0.041, 0.084), (0.041, 0.088), (0.037, 0.088)),
                        (0.028, -0.042, 0.0), "enamel_blue", seg=20))
    objs.append(H.pipe("CupHandle", [(0.068, -0.042, 0.022), (0.088, -0.042, 0.028), (0.091, -0.042, 0.061), (0.068, -0.042, 0.067)],
                       0.0055, "enamel_white", res=3))
    objs.append(H.cyl("Teaspoon", (0.024, -0.042, 0.015), (0.045, -0.028, 0.118), 0.0032, "ext_moto_chrome", seg=6))

    # 3-tier stainless Vietnamese lunch tiffin carrier (cặp lồng inox)
    tx, ty = 0.135, 0.036
    for tier in range(3):
        tz = tier * 0.056
        objs.append(H.cyl(f"TiffinTier_{tier}", (tx, ty, tz), (tx, ty, tz + 0.054), 0.058, "inox_brushed", seg=20))
    objs.append(H.lathe("TiffinLid", ((0, 0), (0.061, 0), (0.061, 0.016), (0.050, 0.024), (0, 0.024)), (tx, ty, 0.168), "inox_brushed", seg=20))
    objs.append(H.pipe("TiffinBail", [(tx - 0.062, ty, 0.012), (tx - 0.064, ty, 0.215), (tx + 0.064, ty, 0.215), (tx + 0.062, ty, 0.012)],
                       0.0045, "ext_moto_chrome", res=3))

    # Foil medicine blister pack + folded cotton face cloth
    objs.append(H.box("BlisterFoil", (-0.018, 0.068, 0.005), (0.086, 0.046, 0.005), "inox_brushed", bevel=0.001, rot=(0, 0, 0.26)))
    for bx in (-0.042, -0.018, 0.006):
        for by in (0.058, 0.078):
            objs.append(H.sphere(f"Pill_{bx:.3f}_{by:.3f}", (bx, by, 0.009), (0.012, 0.008, 0.006), "enamel_white", seg=8, rings=6))
    objs.append(H.box("FoldedCloth", (-0.195, -0.056, 0.011), (0.128, 0.112, 0.022), "linen_hospital", bevel=0.008, rot=(0, 0, 0.16)))
    return objs


# ======================================================================================
# 7. PREP CABINET — Hospital Metal Utility Cabinet + Recessed Doors, Hinges, Drawer & Lock
# ======================================================================================

def build_prep_cabinet():
    objs = []
    objs.append(H.box("Carcass", (0, -0.249, 0.472), (1.128, 0.464, 0.730), "hospital_enamel_mint", bevel=0.012))
    for sx in (-0.510, 0.510):
        for sy in (-0.057, -0.433):
            objs.append(H.box(f"Leg_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.090), (0.050, 0.053, 0.180), "hospital_enamel_mint", bevel=0.006))
            objs.append(H.box(f"Glide_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.015), (0.055, 0.058, 0.026), "rubber", bevel=0.003))
    # Upper recessed instrument drawer + label frame + pull
    objs.append(H.box("TopDrawer", (0, -0.486, 0.772), (1.06, 0.028, 0.122), "hospital_enamel_mint", bevel=0.006))
    objs.append(H.box("DrawerPull", (0, -0.512, 0.772), (0.18, 0.022, 0.016), "ext_moto_chrome", bevel=0.003))
    # Twin lower recessed doors with vertical hinges, keyhole cylinder, louver vents & chrome handles
    for sx in (-0.283, 0.283):
        objs.append(H.box(f"Door_{sx:+.2f}", (sx, -0.486, 0.402), (0.548, 0.030, 0.578), "hospital_enamel_mint", bevel=0.008))
        hx = sx - math.copysign(0.198, sx)
        objs.append(H.pipe(f"Handle_{sx:+.2f}", [(hx, -0.500, 0.556), (hx, -0.540, 0.552), (hx, -0.544, 0.452), (hx, -0.500, 0.448)], 0.0095, "ext_moto_chrome", res=4))
        hinge_x = sx + math.copysign(0.270, sx)
        for hz in (0.24, 0.56):
            objs.append(H.cyl(f"Hinge_{sx:+.2f}_{hz:.2f}", (hinge_x, -0.496, hz - 0.025), (hinge_x, -0.496, hz + 0.025), 0.008, "ext_moto_chrome", seg=8))
        for vz in (0.182, 0.204, 0.226):
            objs.append(H.box(f"Vent_{sx:+.2f}_{vz:.3f}", (sx, -0.502, vz), (0.240, 0.005, 0.007), "plastic_black", bevel=0.001))
    objs.append(H.cyl("LockCyl", (0.042, -0.498, 0.625), (0.042, -0.510, 0.625), 0.011, "ext_moto_chrome", seg=10))
    # Brushed stainless folded tabletop + tall backsplash with rivets
    objs.append(H.box("InoxTop", (0, -0.270, 0.863), (1.192, 0.528, 0.049), "inox_brushed", bevel=0.014))
    objs.append(H.box("InoxSplash", (0, -0.028, 0.918), (1.192, 0.046, 0.104), "inox_brushed", bevel=0.010))
    print_label_front(objs, "CleanTag", -0.34, -0.502, 0.772, 0.240, 0.068, UV_CLEAN)
    return objs


# ======================================================================================
# 8. CLINICAL SUPPLIES — Kidney Dish + Cotton Drum + Antiseptic Bottles + Forceps + Gauze
# ======================================================================================

def build_clinical_supplies():
    objs = []
    # Main stainless rectangular dressing tray
    objs.append(rounded_rings("DressingTray", (
        (0.302, 0.206, 0.040, 0.0), (0.346, 0.242, 0.046, 0.031),
        (0.346, 0.242, 0.046, 0.036), (0.326, 0.220, 0.044, 0.037), (0.280, 0.182, 0.036, 0.009)
    ), (-0.115, 0.0), "inox_brushed"))
    # Wrapped sterile gauze packs & folded surgical swabs inside tray
    for i in range(3):
        objs.append(H.box(f"GauzePack_{i}", (-0.145 + i * 0.046, 0.016 - i * 0.015, 0.022 + i * 0.008),
                          (0.128, 0.082, 0.014), "doctor_blouse", bevel=0.004, rot=(0, 0, 0.12 + i * 0.18)))
    # Surgical forceps & scissors resting diagonally across tray
    objs.append(H.cyl("ForcepsA", (-0.21, -0.06, 0.038), (-0.02, 0.04, 0.042), 0.0038, "ext_moto_chrome", seg=8))
    objs.append(H.cyl("ForcepsB", (-0.21, -0.05, 0.038), (-0.02, 0.04, 0.042), 0.0038, "ext_moto_chrome", seg=8))

    # Classic stainless sterilization drum (hộp hấp bông gạc tròn)
    objs.append(H.lathe("CottonDrum", ((0, 0), (0.065, 0), (0.068, 0.008), (0.067, 0.124), (0.064, 0.131), (0, 0.131)),
                        (0.165, 0.032, 0.0), "inox_brushed", seg=24))
    objs.append(H.lathe("DrumLid", ((0.061, 0.126), (0.072, 0.126), (0.073, 0.140), (0.064, 0.149), (0, 0.149)),
                        (0.165, 0.032, 0.0), "inox_brushed", seg=24))
    objs.append(H.box("DrumClasp", (0.165, -0.044, 0.118), (0.030, 0.016, 0.030), "ext_moto_chrome", bevel=0.004))
    for i in range(8):
        a = i * math.tau / 8.0
        px, py = 0.165 + 0.067 * math.cos(a), 0.032 + 0.067 * math.sin(a)
        objs.append(H.cyl(f"DrumVent_{i}", (px, py, 0.105), (px + 0.002 * math.cos(a), py + 0.002 * math.sin(a), 0.105), 0.0055, "plastic_black", seg=6))

    # Amber antiseptic alcohol 70° bottle + saline bottle + kidney dish!
    objs.append(H.lathe("AlcoholBottle", ((0, 0), (0.036, 0), (0.038, 0.115), (0.018, 0.145), (0.018, 0.165), (0, 0.165)),
                        (0.315, 0.045, 0.0), "amber_bottle", seg=18))
    objs.append(H.cyl("AlcoholCap", (0.315, 0.045, 0.160), (0.315, 0.045, 0.184), 0.020, "plastic_red", seg=12))
    print_label_front(objs, "AlcoholLbl", 0.315, 0.005, 0.072, 0.056, 0.068, UV_ALCOHOL)

    objs.append(H.lathe("SalineBottle", ((0, 0), (0.038, 0), (0.040, 0.145), (0.020, 0.175), (0.020, 0.192), (0, 0.192)),
                        (0.398, -0.020, 0.0), "saline_glass", seg=18))
    objs.append(H.cyl("SalineCap", (0.398, -0.020, 0.188), (0.398, -0.020, 0.210), 0.022, "plastic_blue", seg=12))
    print_label_front(objs, "SalineLbl", 0.398, -0.062, 0.088, 0.060, 0.078, UV_SALINE)

    # Small yellow sharps disposal mini-box on far left
    objs.append(H.box("SharpsMini", (-0.365, 0.032, 0.078), (0.112, 0.098, 0.156), "yellow_hazard", bevel=0.006))
    objs.append(H.box("SharpsLid", (-0.365, 0.032, 0.160), (0.118, 0.104, 0.016), "enamel_red", bevel=0.004))
    print_label_front(objs, "SharpsBio", -0.365, -0.019, 0.082, 0.078, 0.078, UV_BIOHAZARD)
    return objs


# ======================================================================================
# 9-11. TOILET FITTINGS, TOILET PAPER, GRAB RAIL — Chrome Hooded Dispenser & Beveled Escutcheons
# ======================================================================================

def build_toilet_fittings():
    k = AD.Kit("hero")
    objs = []
    objs.append(k.box("RollWallGasket", (0, -0.002, 0.013), (0.194, 0.004, 0.144), "rubber", bevel=0.0015, seg=1))
    objs.append(k.box("RollBacking", (0, -0.016, 0.013), (0.186, 0.028, 0.136), "inox_brushed", bevel=0.006, seg=2))
    objs.append(k.box("RollBackingStep", (0, -0.032, 0.013), (0.166, 0.008, 0.116), "inox_brushed", bevel=0.004, seg=1))
    for sx in (-0.068, 0.068):
        for sz in (-0.040, 0.066):
            fastener(objs, sx, -0.037, sz, 0.0045)
    for sx in (-0.071, 0.071):
        objs.append(k.box(f"RollArm_{sx:+.2f}", (sx, -0.070, -0.013), (0.022, 0.118, 0.102), "inox_brushed", bevel=0.006, seg=2))
        objs.append(k.box(f"RollArmRib_{sx:+.2f}", (sx, -0.075, 0.020), (0.012, 0.090, 0.012), "ext_moto_chrome", bevel=0.003, seg=1))
        for sz in (-0.052, 0.036):
            fastener(objs, sx, -0.130, sz, 0.0038)
    objs.append(k.cyl("RollSpindle", (-0.084, -0.081, -0.029), (0.084, -0.081, -0.029), 0.014, "ext_moto_chrome", seg=16))
    for sx in (-1, 1):
        objs.append(k.cyl(f"RollSpindleBoss{sx:+d}", (sx * 0.082, -0.081, -0.029), (sx * 0.093, -0.081, -0.029),
                          0.019, "inox_brushed", seg=16))
        objs.append(k.cyl(f"RollSpindleCap{sx:+d}", (sx * 0.093, -0.081, -0.029), (sx * 0.096, -0.081, -0.029),
                          0.012, "ext_moto_chrome", seg=12))
        AD.screw(k, objs, f"RollSpindleScr{sx:+d}", (sx * 0.0965, -0.081, -0.029), (sx, 0, 0),
                 mat="ext_moto_chrome", r=0.004, h=0.0015, slot_mat="plastic_black", seg=8)
    # hinged stainless protective hood: hinge barrel, top/front panels, side cheeks, lift tab
    objs.append(k.cyl("RollHoodHinge", (-0.073, -0.034, 0.046), (0.073, -0.034, 0.046), 0.007, "ext_moto_chrome", seg=12))
    for sx in (-1, 1):
        objs.append(k.cyl(f"RollHoodHingeCap{sx:+d}", (sx * 0.074, -0.034, 0.046), (sx * 0.080, -0.034, 0.046),
                          0.009, "inox_brushed", seg=12))
    objs.append(k.box("RollHoodTop", (0, -0.071, 0.044), (0.146, 0.078, 0.006), "ext_moto_chrome",
                      bevel=0.002, seg=1, rot=(math.radians(6), 0, 0)))
    objs.append(k.box("RollHoodFront", (0, -0.110, 0.018), (0.146, 0.006, 0.052), "ext_moto_chrome", bevel=0.002, seg=1))
    for sx in (-1, 1):
        objs.append(k.box(f"RollHoodCheek{sx:+d}", (sx * 0.070, -0.073, 0.012), (0.006, 0.082, 0.058),
                          "inox_brushed", bevel=0.002, seg=1))
    objs.append(k.box("RollHoodLift", (0, -0.114, -0.010), (0.034, 0.014, 0.006), "inox_brushed", bevel=0.002, seg=1))
    AD.label_plate(k, objs, "RollHoodLabel", (0, -0.1135, 0.030), (0.070, 0.012), mat="paper",
                   normal=(0, -1, 0), thickness=0.001, rivets=False)
    return objs


def build_toilet_paper():
    k = AD.Kit("hero")
    objs = []
    objs.append(k.cyl("CardboardCore", (-0.060, -0.081, -0.029), (0.060, -0.081, -0.029), 0.018, "kraft", seg=18))
    objs.append(k.cyl("CoreBore", (-0.0605, -0.081, -0.029), (0.0605, -0.081, -0.029), 0.0145, "plastic_black", seg=16))
    for sx in (-1, 1):
        AD._annulus(k, objs, f"CoreEnd{sx:+d}", (sx * 0.0598, -0.081, -0.029), (sx, 0, 0), 0.018, 0.0145, 0.002,
                    "kraft", seg=18)
    objs.append(k.cyl("PaperRoll", (-0.059, -0.081, -0.029), (0.059, -0.081, -0.029), 0.044, "paper", seg=28))
    for sx in (-1, 1):
        AD._annulus(k, objs, f"PaperEnd{sx:+d}", (sx * 0.0592, -0.081, -0.029), (sx, 0, 0), 0.044, 0.018, 0.0012,
                    "paper", seg=24)
    # perforation dash rows around the roll
    for ri, ang in enumerate((0.35, 1.90, 3.50, 5.10)):
        cy = -0.081 + 0.0442 * math.cos(ang)
        cz = -0.029 + 0.0442 * math.sin(ang)
        for di in range(6):
            dx = -0.047 + di * 0.019
            objs.append(k.box(f"Perf_{ri}_{di}", (dx, cy, cz), (0.011, 0.0012, 0.0012), "kraft",
                              bevel=0.0, seg=1, rot=(ang, 0, 0)))
    # draped loose tail built from three gently curled sheets + torn edge
    objs.append(k.box("LooseTailA", (0, -0.124, -0.050), (0.118, 0.0025, 0.040), "paper",
                      bevel=0.0006, seg=1, rot=(math.radians(-8), 0, 0)))
    objs.append(k.box("LooseTailB", (0, -0.127, -0.092), (0.118, 0.0025, 0.050), "paper",
                      bevel=0.0006, seg=1, rot=(math.radians(6), 0, 0)))
    objs.append(k.box("LooseTailC", (0, -0.124, -0.128), (0.118, 0.0025, 0.026), "paper",
                      bevel=0.0006, seg=1, rot=(math.radians(18), 0, 0)))
    objs.append(k.box("LooseTailPerf", (0, -0.1285, -0.079), (0.112, 0.001, 0.0014), "kraft", bevel=0.0, seg=1))
    for ti in range(6):
        tx = -0.050 + ti * 0.020
        tz = -0.141 - (0.006 if ti % 2 else 0.0)
        objs.append(k.box(f"TornEdge_{ti}", (tx, -0.122, tz), (0.019, 0.0025, 0.012), "paper",
                          bevel=0.0, seg=1, rot=(math.radians(18), 0, 0)))
    return objs


def build_grab_rail():
    k = AD.Kit("hero")
    objs = []
    for sx in (-0.245, 0.245):
        AD._annulus(k, objs, f"EscGasket{sx:+.2f}", (sx, -0.001, 0), (0, -1, 0), 0.047, 0.038, 0.002,
                    "rubber", seg=20)
        objs.append(k.cyl(f"Esc_{sx:+.2f}", (sx, 0.0, 0.0), (sx, -0.012, 0.0), 0.042, "ext_moto_chrome", seg=20))
        objs.append(k.cyl(f"EscStep{sx:+.2f}", (sx, -0.012, 0.0), (sx, -0.020, 0.0), 0.033, "ext_moto_chrome", seg=18))
        objs.append(k.cyl(f"EscCollar{sx:+.2f}", (sx, -0.020, 0.0), (sx, -0.034, 0.0), 0.021, "inox_brushed", seg=16))
        for ang in (45, 135, 225, 315):
            a = math.radians(ang)
            px, pz = sx + math.cos(a) * 0.036, math.sin(a) * 0.036
            AD.screw(k, objs, f"EscScr{sx:+.2f}_{ang}", (px, -0.013, pz), (0, -1, 0),
                     mat="inox_brushed", r=0.0038, h=0.0015, slot_mat="plastic_black", seg=8)
        objs.append(k.cyl(f"BarWeld{sx:+.2f}", (sx, -0.092, 0.0), (sx, -0.082, 0.0), 0.0185,
                          "ext_moto_chrome", seg=16))
    objs.append(H.pipe("GrabBar", [
        (-0.245, -0.013, 0), (-0.245, -0.100, 0), (-0.232, -0.123, 0),
        (-0.207, -0.132, 0), (0.207, -0.132, 0), (0.232, -0.123, 0),
        (0.245, -0.100, 0), (0.245, -0.013, 0),
    ], 0.0165, "ext_moto_chrome", res=6))
    return objs


# ======================================================================================
# 12-13. STOCK SHELF & DENSE MEDICAL SUPPLY STOCK CARTONS + IV CRATES + COTTON ROLLS
# ======================================================================================

def build_stock_shelf():
    objs = []
    for sx in (-0.445, 0.445):
        for sy in (-0.396, -0.040):
            objs.append(H.box(f"Post_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.861), (0.038, 0.036, 1.722), "hospital_enamel_mint", bevel=0.003))
            objs.append(H.box(f"Foot_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.014), (0.048, 0.048, 0.028), "rubber", bevel=0.003))
            if sy < -0.2:
                for sz in (0.242, 0.565, 0.897, 1.211, 1.538):
                    fastener(objs, sx, sy - 0.019, sz, 0.0055)
    for sz in (0.15, 0.53, 0.91, 1.29, 1.674):
        objs.append(H.box(f"Tray_{sz:.2f}", (0, -0.218, sz), (0.868, 0.394, 0.033), "hospital_enamel_mint", bevel=0.006))
        objs.append(H.box(f"Channel_{sz:.2f}", (0, -0.421, sz - 0.013), (0.868, 0.017, 0.045), "inox_brushed", bevel=0.003))
    for sx in (-0.434, 0.434):
        objs.append(H.box(f"Brace_{sx:+.2f}", (sx, -0.217, 0.868), (0.019, 0.026, 1.35), "hospital_enamel_mint", bevel=0.002, rot=(0.279, 0, 0)))
    print_label_front(objs, "StockTag", 0.0, -0.432, 1.662, 0.264, 0.054, UV_CLEAN)
    return objs


def build_stock_cartons():
    objs = []
    # Shelf 1 (z=0.168): Heavy medical supply shipping cartons + blue plastic IV bottle crate!
    cartons = (
        (-0.228, -0.175, 0.168, 0.34, 0.28, 0.24, "kraft", 0.03, UV_SHIPPING),
        (0.205, -0.185, 0.548, 0.32, 0.27, 0.21, "kraft", -0.04, UV_SHIPPING),
        (-0.218, -0.198, 0.548, 0.30, 0.27, 0.20, "enamel_white_clinic", 0.01, UV_SALINE),
        (-0.235, -0.195, 0.928, 0.29, 0.24, 0.19, "kraft", -0.06, UV_SHIPPING),
        (0.245, -0.208, 1.308, 0.26, 0.23, 0.18, "kraft", 0.05, UV_ARCHIVE),
    )
    for idx, (cx, cy, cz, w, d, h, kind, yaw, uv_r) in enumerate(cartons):
        objs.append(H.box(f"Carton_{idx}", (cx, cy, cz + h * 0.5), (w, d, h), kind, bevel=0.007, rot=(0, 0, yaw)))
        objs.append(H.box(f"Tape_{idx}", (cx, cy, cz + h + 0.001), (0.042, d * 0.98, 0.003), "laminate_oak", bevel=0.0005, rot=(0, 0, yaw)))
        if abs(yaw) < 0.07:
            print_label_front(objs, f"CartonLbl_{idx}", cx, cy - d * 0.5 - 0.002, cz + h * 0.54, min(w * 0.72, 0.20), min(h * 0.62, 0.13), uv_r)

    # Shelf 1 right: Blue plastic crate holding 6 saline IV bottles!
    objs.append(H.box("SalineCrate", (0.195, -0.195, 0.224), (0.33, 0.28, 0.112), "plastic_blue", bevel=0.006))
    for r in range(2):
        for c in range(3):
            bx = 0.095 + c * 0.098
            by = -0.255 + r * 0.115
            objs.append(H.cyl(f"CrateSaline_{r}_{c}", (bx, by, 0.19), (bx, by, 0.375), 0.036, "saline_glass", seg=12))
            objs.append(H.cyl(f"CrateCap_{r}_{c}", (bx, by, 0.375), (bx, by, 0.398), 0.018, "plastic_blue", seg=10))

    # Shelf 3 right (z=0.928): Row of amber antiseptic bottles + medicine boxes + stacked cotton rolls!
    for k in range(4):
        ax = 0.02 + k * 0.088
        objs.append(H.cyl(f"AmberStock_{k}", (ax, -0.25, 0.928), (ax, -0.25, 1.095), 0.034, "amber_bottle", seg=12))
        objs.append(H.cyl(f"AmberCap_{k}", (ax, -0.25, 1.095), (ax, -0.25, 1.118), 0.018, "plastic_black", seg=8))
    for k in range(3):
        objs.append(H.box(f"MedBox_{k}", (0.06 + k * 0.11, -0.12, 0.985), (0.092, 0.12, 0.112),
                          ("bio_green", "enamel_red", "plastic_blue")[k], bevel=0.004))

    # Shelf 4 left (z=1.308): Stacked folded sterile hospital cotton & green surgical sheets + yellow sharps box
    for k in range(3):
        objs.append(H.box(f"LinenPack_{k}", (-0.24, -0.20, 1.335 + k * 0.056), (0.28, 0.24, 0.050),
                          "doctor_blouse" if k % 2 == 0 else "curtain_mint", bevel=0.012, rot=(0, 0, 0.04 * (k - 1))))
    objs.append(H.box("ShelfSharps", (-0.01, -0.21, 1.398), (0.14, 0.13, 0.178), "yellow_hazard", bevel=0.006))
    print_label_front(objs, "ShelfSharpsLbl", -0.01, -0.277, 1.40, 0.10, 0.10, UV_BIOHAZARD)
    return objs


# ======================================================================================
# 14-15. LINEN CART & SCULPTED WRINKLED LAUNDRY BAG WITH OVERFLOWING HOSPITAL SHEETS
# ======================================================================================

def build_linen_cart():
    objs = []
    for sx in (-0.276, 0.276):
        for sy in (-0.211, 0.211):
            caster(objs, sx, sy)
            objs.append(H.pipe(f"Leg_{sx:+.2f}_{sy:+.2f}", [(sx, sy, 0.103), (sx, sy, 0.922), (sx * 0.94, sy, 0.953)], 0.019, "hospital_enamel_mint", res=4))
    objs.append(H.pipe("TopRim", [
        (-0.259, -0.211, 0.953), (0.259, -0.211, 0.953), (0.276, -0.190, 0.953),
        (0.276, 0.196, 0.953), (0.252, 0.211, 0.953), (-0.252, 0.211, 0.953),
        (-0.276, 0.191, 0.953), (-0.276, -0.194, 0.953), (-0.259, -0.211, 0.953),
    ], 0.022, "inox_brushed", res=4))
    objs.append(H.box("BotShelf", (0, 0, 0.168), (0.552, 0.436, 0.034), "hospital_enamel_mint", bevel=0.010))
    objs.append(H.box("CartPlate", (0, -0.226, 0.882), (0.300, 0.024, 0.102), "hospital_enamel_mint", bevel=0.006))
    print_label_front(objs, "LaundryLbl", 0, -0.240, 0.882, 0.276, 0.080, UV_LAUNDRY)
    for sx in (-0.135, 0.135):
        fastener(objs, sx, -0.241, 0.882)
    return objs


def build_linen_bag():
    objs = []
    # Sculpted sagged canvas laundry bag with organic fabric folds & brass grommet tabs!
    objs.append(rounded_rings("CanvasHamper", (
        (0.398, 0.298, 0.059, 0.199), (0.444, 0.338, 0.068, 0.245),
        (0.430, 0.354, 0.072, 0.425), (0.472, 0.336, 0.068, 0.635),
        (0.482, 0.382, 0.077, 0.805), (0.498, 0.394, 0.074, 0.930),
        (0.506, 0.388, 0.075, 0.952), (0.476, 0.368, 0.074, 0.952),
        (0.449, 0.338, 0.073, 0.796), (0.414, 0.315, 0.067, 0.705),
    ), (0, 0), "linen_hospital"))
    for sx in (-0.212, 0.208):
        for sy in (-0.159, 0.161):
            objs.append(H.box(f"Tab_{sx:+.2f}_{sy:+.2f}", (sx, sy, 0.924), (0.048, 0.032, 0.082), "doctor_blouse", bevel=0.006))
            objs.append(H.cyl(f"Grommet_{sx:+.2f}_{sy:+.2f}", (sx, sy - 0.018, 0.905), (sx, sy + 0.018, 0.905), 0.009, "brass", seg=10))
    # Crumpled white & mint hospital bedsheets piled realistically inside the open hamper!
    for idx, (bx, by, bz, sx, sy, sz, yaw, kind) in enumerate((
        (-0.06, 0.02, 0.81, 0.29, 0.23, 0.13, 0.28, "doctor_blouse"),
        (0.08, -0.03, 0.84, 0.26, 0.22, 0.12, -0.42, "curtain_mint"),
        (-0.02, -0.05, 0.90, 0.24, 0.19, 0.10, 0.65, "doctor_blouse"),
    )):
        objs.append(H.sphere(f"SheetBundle_{idx}", (bx, by, bz), (sx, sy, sz), kind, seg=16, rings=10, rot=(0.18, -0.12, yaw)))
    return objs


ASSETS = (
    ("WashSink",         build_wash_sink,         2048),
    ("SoapAndTowel",     build_soap_and_towel,    2048),
    ("PedalBin",         build_pedal_bin,         2048),
    ("WaterStation",     build_water_station,     2048),
    ("OverbedTable",     build_overbed_table,     2048),
    ("BedsideThings",    build_bedside_things,    2048),
    ("PrepCabinet",      build_prep_cabinet,      2048),
    ("ClinicalSupplies", build_clinical_supplies, 2048),
    ("ToiletFittings",   build_toilet_fittings,   2048),
    ("ToiletPaper",      build_toilet_paper,      2048),
    ("GrabRail",         build_grab_rail,         2048),
    ("StockShelf",       build_stock_shelf,       2048),
    ("StockCartons",     build_stock_cartons,     2048),
    ("LinenCart",        build_linen_cart,        2048),
    ("LinenBag",         build_linen_bag,         2048),
)


def main():
    t0 = time.time()
    print("=== Building 15 Cycles-Baked AAA Hospital Interior Fixtures ===", flush=True)
    for suffix, build_fn, res in ASSETS:
        fbx_name = f"CTCC_INTERIOR_{suffix}"
        atlas_key = f"CAMPUS2_Int{suffix}"
        V2.export_v2_asset(
            fbx_name,
            build_fn,
            {atlas_key: {"res": res, "bake_r": True, "parts": None, "print_boost": 2.2}},
            make_lods=False,
            separate_parts=False,
            render=False,
            ao_samples=8,
        )
    print(f"\n[15 CYCLES INTERIOR FIXTURES COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
