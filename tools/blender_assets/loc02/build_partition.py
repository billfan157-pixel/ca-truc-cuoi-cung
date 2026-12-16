"""Hero Blender 4.5 asset: CTCC_ENV_ReceptionPartition.

Authentic 1990s-2000s Vietnamese public hospital glazed ironwood reception counter screen:
  - Placed in Unity at (2.02, 1.125, -3.24), yaw=0, length 2.56m along Y (Unity Z)
  - 3-tier stepped cornice header crown + routed timber sill rail
  - 4 profiled vertical mullions with separate mitered glazing bead stops & brass corner brackets
  - Center service window with anodized sliding track bar, stainless finger pull, lower
    document pass-through opening (26cm clear), and recessed contoured stainless scoop tray
    spanning x in [-0.10, +0.14] so it NEVER clips AN01 DutyLedger!
  - Two slightly curled Scotch-taped Vietnamese period hospital notices inside the glass bays
  - Bolted ceiling suspension flanges + turnbuckles reaching exact ceiling z = 2.475m
  - Baked 2048x2048 PBR atlas (LOC02_PartitionB / LOC02_PartitionR) + preserved 'Glass' slot
    so Unity's ConfigureReceptionGlazing binds CTCC/ReceptionGlazing automatically!
"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import hero_lib as H


def _tray_stainless(b, age, position, grain, seed, _edge, cavity):
    direction = H._stretch(b, position, grain, seed, stretch=0.021)
    brushing = b.noise(direction, 180.0, 2)
    wear = b.mapr(b.noise(direction, 38.0, 2), 0.46, 0.69)
    residue = b.math("MULTIPLY", age, b.math("MULTIPLY", cavity, 0.52))
    base = b.mix(H.srgb(0.72, 0.74, 0.73), H.srgb(0.48, 0.50, 0.48), residue)
    rate = b.math("SUBTRACT", brushing, 0.5)
    roughness = b.math("ADD", b.mixf(0.38, 0.58, age), b.math("MULTIPLY", rate, 0.18))
    roughness = b.mixf(roughness, 0.34, b.math("MULTIPLY", wear, 0.35))
    return base, roughness, b.mixf(0.92, 0.52, residue), brushing, 0.10


def build_partition():
    H.KINDS["tray_stainless"] = _tray_stainless
    frame = []
    glass = []

    # =========================================================================
    # 1. MOLDED TIMBER BASE SILL RAIL — SPLIT CLEANLY AROUND CENTER PASS-THROUGH!
    #    South bay sill y in [-1.28, -0.392], North bay sill y in [+0.392, +1.28],
    #    leaving the center service window y in [-0.388, +0.388] 100% OPEN so the
    #    stainless document tray seats directly onto the terrazzo slab with ZERO clipping!
    # =========================================================================
    sill_prof = [
        (-0.054, 0.000), (0.054, 0.000), (0.054, 0.020), (0.044, 0.030),
        (0.042, 0.054), (0.034, 0.060), (-0.034, 0.060), (-0.042, 0.054),
        (-0.044, 0.030), (-0.054, 0.020),
    ]
    frame.append(H.sweep("RP_SillSouth", sill_prof, [(0.0, -1.28, 0.0), (0.0, -0.392, 0.0)],
                         "wood", grain="Y", smooth=32.0))
    frame.append(H.sweep("RP_SillNorth", sill_prof, [(0.0, 0.392, 0.0), (0.0, 1.28, 0.0)],
                         "wood", grain="Y", smooth=32.0))
    # Continuous vulcanized black rubber base-gasket strips bedding both sills onto terrazzo (z=0..0.004)
    for tag, y0, y1 in (("S", -1.28, -0.392), ("N", 0.392, 1.28)):
        ym, yl = 0.5 * (y0 + y1), (y1 - y0)
        frame.append(H.box(f"RP_SillGasket_{tag}", (0.0, ym, 0.002), (0.112, yl, 0.004), "rubber", bevel=0.0005))
    # Brass base anchor angle brackets on inside (-X) of both sills + mullions
    for by in (-1.20, -0.44, 0.44, 1.20):
        frame.append(H.box(f"RP_BaseBracket_{by:.2f}", (-0.052, by, 0.026), (0.026, 0.036, 0.046), "brass", bevel=0.002))
        frame.append(H.cyl(f"RP_BaseScrew_{by:.2f}", (-0.062, by, 0.032), (-0.068, by, 0.032), 0.004, "brass", seg=10))

    # =========================================================================
    # 2. STEPPED 3-TIER CORNICE HEADER CROWN (z = 1.07 .. 1.195)
    # =========================================================================
    header_prof = [
        (-0.048, 1.072), (0.048, 1.072), (0.048, 1.125),
        (0.058, 1.132), (0.058, 1.162),
        (0.074, 1.174), (0.074, 1.196),
        (-0.074, 1.196), (-0.074, 1.174),
        (-0.058, 1.162), (-0.058, 1.132), (-0.048, 1.125),
    ]
    frame.append(H.sweep("RP_HeaderCrown", header_prof, [(0.0, -1.32, 0.0), (0.0, 1.32, 0.0)],
                         "wood", grain="Y", smooth=38.0))
    # Decorative recessed frieze groove band along east/west header faces
    for sx in (-0.059, 0.059):
        frame.append(H.box(f"RP_HeaderBrassBead_{sx:.3f}", (sx, 0.0, 1.148), (0.006, 2.58, 0.009), "brass", bevel=0.001, grain="Y"))

    # =========================================================================
    # 3. 4 PROFILED VERTICAL TIMBER MULLIONS + GLAZING BEADS + BRASS BRACKETS
    # =========================================================================
    mullions = (-1.24, -0.42, 0.42, 1.24)
    for my in mullions:
        # Chamfered main post
        frame.append(H.box(f"RP_MullionCore_{my:.2f}", (0.0, my, 0.568), (0.076, 0.064, 1.02), "wood", bevel=0.006, seg=2, grain="Z"))
        # Subtle decorative fluting strips on visitor east & staff west faces
        for sx in (-0.040, 0.040):
            frame.append(H.box(f"RP_MullionFlute_{my:.2f}_{sx:.2f}", (sx, my, 0.568), (0.010, 0.036, 0.96), "wood_light", bevel=0.002, grain="Z"))
        # Brass L-corner mortise reinforcement plates at top & bottom of every mullion
        for bz in (0.088, 1.045):
            frame.append(H.box(f"RP_JointPlate_{my:.2f}_{bz:.2f}", (-0.041, my, bz), (0.006, 0.048, 0.044), "brass", bevel=0.001))
            for sy in (-0.014, 0.014):
                frame.append(H.cyl(f"RP_JointScrew_{my:.2f}_{bz:.2f}_{sy:.3f}", (-0.042, my + sy, bz), (-0.046, my + sy, bz), 0.0032, "brass", seg=8))

    # =========================================================================
    # 4. SIDE BAYS (South y in [-1.208, -0.452], North y in [+0.452, +1.208])
    #    Full glass + routed glazing bead strips + mid horizontal transom bar
    # =========================================================================
    for tag, y0, y1 in (("South", -1.208, -0.452), ("North", 0.452, 1.208)):
        ym = 0.5 * (y0 + y1)
        yw = y1 - y0
        # Transom rail at z = 0.84 with profiled lip
        frame.append(H.box(f"RP_Transom_{tag}", (0.0, ym, 0.845), (0.048, yw + 0.008, 0.036), "wood", bevel=0.004, grain="Y"))
        # Mitered inner glazing stop beads clamping the glass on both east & west sides
        for sx in (-0.016, 0.016):
            # Lower sub-pane beads (z = 0.060..0.827) + black glazing rubber gasket strip gripping the glass!
            frame.append(H.box(f"RP_BeadB_{tag}_{sx:.3f}", (sx, ym, 0.068), (0.012, yw, 0.014), "wood_light", bevel=0.002, grain="Y"))
            frame.append(H.box(f"RP_GasketB_{tag}_{sx:.3f}", (sx * 0.45, ym, 0.075), (0.006, yw - 0.010, 0.008), "rubber", bevel=0.001))
            frame.append(H.box(f"RP_BeadMT_{tag}_{sx:.3f}", (sx, ym, 0.819), (0.012, yw, 0.014), "wood_light", bevel=0.002, grain="Y"))
            frame.append(H.box(f"RP_BeadL_{tag}_{sx:.3f}", (sx, y0 + 0.008, 0.445), (0.012, 0.014, 0.76), "wood_light", bevel=0.002, grain="Z"))
            frame.append(H.box(f"RP_BeadR_{tag}_{sx:.3f}", (sx, y1 - 0.008, 0.445), (0.012, 0.014, 0.76), "wood_light", bevel=0.002, grain="Z"))
            # Upper transom sub-pane beads (z = 0.863..1.072)
            frame.append(H.box(f"RP_BeadUT_{tag}_{sx:.3f}", (sx, ym, 1.064), (0.012, yw, 0.014), "wood_light", bevel=0.002, grain="Y"))
            frame.append(H.box(f"RP_BeadUB_{tag}_{sx:.3f}", (sx, ym, 0.871), (0.012, yw, 0.014), "wood_light", bevel=0.002, grain="Y"))
            frame.append(H.box(f"RP_BeadUL_{tag}_{sx:.3f}", (sx, y0 + 0.008, 0.968), (0.012, 0.014, 0.21), "wood_light", bevel=0.002, grain="Z"))
            frame.append(H.box(f"RP_BeadUR_{tag}_{sx:.3f}", (sx, y1 - 0.008, 0.968), (0.012, 0.014, 0.21), "wood_light", bevel=0.002, grain="Z"))
        # Clean thin glass pane (preserves Glass material slot -> CTCC/ReceptionGlazing!)
        glass.append(H.box(f"RP_Glass_{tag}", (0.0, ym, 0.568), (0.008, yw - 0.006, 1.00), "Glass", bevel=0.0))

    # =========================================================================
    # 5. CENTER SERVICE WINDOW BAY (y in [-0.388, +0.388])
    #    Pass-through slit z = 0.018..0.255, sliding glass sash above z = 0.265!
    # =========================================================================
    cyw = 0.776
    # Slender horizontal sliding rail bar (z = 0.265) with lower rubber cushion & anodized aluminum U-track
    frame.append(H.box("RP_PassBarWood", (0.0, 0.0, 0.272), (0.044, cyw + 0.008, 0.030), "wood", bevel=0.004, grain="Y"))
    frame.append(H.box("RP_PassBarRubber", (0.0, 0.0, 0.254), (0.034, cyw, 0.009), "rubber", bevel=0.002, grain="Y"))
    frame.append(H.box("RP_SlideTrackBot", (0.0, 0.0, 0.290), (0.022, cyw, 0.012), "steel", bevel=0.002, grain="Y"))
    frame.append(H.box("RP_SlideTrackTop", (0.0, 0.0, 1.064), (0.022, cyw, 0.014), "steel", bevel=0.002, grain="Y"))
    # Glazing beads along center bay sides (above pass bar)
    for sx in (-0.016, 0.016):
        frame.append(H.box(f"RP_CenterBeadL_{sx:.3f}", (sx, -0.380, 0.675), (0.012, 0.014, 0.78), "wood_light", bevel=0.002, grain="Z"))
        frame.append(H.box(f"RP_CenterBeadR_{sx:.3f}", (sx, 0.380, 0.675), (0.012, 0.014, 0.78), "wood_light", bevel=0.002, grain="Z"))
    # Vertical brushed-aluminum finger-pull handle bonded to the sliding glass pane edge
    frame.append(H.box("RP_GlassPullRail", (0.0, -0.348, 0.44), (0.022, 0.016, 0.14), "steel", bevel=0.003, grain="Z"))
    frame.append(H.box("RP_GlassPullGrip", (0.016, -0.348, 0.44), (0.012, 0.012, 0.095), "brass", bevel=0.002, grain="Z"))
    # Center upper glass pane
    glass.append(H.box("RP_CenterGlass", (0.0, 0.0, 0.678), (0.008, cyw - 0.008, 0.775), "Glass", bevel=0.0))

    # =========================================================================
    # 6. RECESSED CONTOURED STAINLESS DOCUMENT / COIN PASS-THROUGH SCOOP TRAY
    #    Now seated cleanly in the OPEN pass-through gap (y in [-0.388, +0.388]) with
    #    ZERO wood sill clipping! Kept south of y=+0.20 so ZERO contact with F101 BOARD!
    # =========================================================================
    # Low flush hardwood spacer blocks cleanly joining center mullions to tray sides (y in [-0.388..-0.285] & [+0.205..+0.388])
    frame.append(H.box("RP_PassApronS", (0.0, -0.336, 0.008), (0.088, 0.104, 0.016), "wood", bevel=0.002, grain="Y"))
    frame.append(H.box("RP_PassApronN", (0.0, 0.296, 0.008), (0.088, 0.184, 0.016), "wood", bevel=0.002, grain="Y"))
    tray_x0, tray_x1 = -0.100, 0.115
    tray_y0, tray_y1 = -0.280, 0.200
    tray_xm = 0.5 * (tray_x0 + tray_x1)
    tray_ym = 0.5 * (tray_y0 + tray_y1)
    tray_w = tray_x1 - tray_x0
    tray_len = tray_y1 - tray_y0
    # Continuous perimeter EPDM rubber bedding gasket seated directly on the terrazzo top (z = 0.002..0.006)
    for sy in (tray_y0, tray_y1):
        frame.append(H.box("RP_TraySealEnd", (tray_xm, sy, 0.004), (tray_w + 0.008, 0.008, 0.005),
                           "rubber", bevel=0.001))
    for sx in (tray_x0, tray_x1):
        frame.append(H.box("RP_TraySealSide", (sx, tray_ym, 0.004), (0.008, tray_len + 0.004, 0.005),
                           "rubber", bevel=0.001))
    # Brushed stainless flange surround lip cleanly framing the concave dish (z = 0.006..0.016)
    frame.append(H.box("RP_TrayLipN", (tray_xm, tray_y1 - 0.015, 0.011), (tray_w, 0.030, 0.010), "tray_stainless", bevel=0.003, grain="X"))
    frame.append(H.box("RP_TrayLipS", (tray_xm, tray_y0 + 0.015, 0.011), (tray_w, 0.030, 0.010), "tray_stainless", bevel=0.003, grain="X"))
    frame.append(H.box("RP_TrayLipE", (tray_x1 - 0.015, tray_ym, 0.011), (0.030, tray_len - 0.056, 0.010), "tray_stainless", bevel=0.003, grain="Y"))
    frame.append(H.box("RP_TrayLipW", (tray_x0 + 0.015, tray_ym, 0.011), (0.030, tray_len - 0.056, 0.010), "tray_stainless", bevel=0.003, grain="Y"))
    # Concave brushed stainless scoop deck recessed cleanly inside the lip (z = 0.014 dipping to 0.005)
    def scoop_fn(u, v):
        x = (tray_x0 + 0.022) + u * (tray_w - 0.044)
        y = (tray_y0 + 0.022) + v * (tray_len - 0.044)
        dip = math.sin(u * math.pi) * math.sin(v * math.pi)
        z = 0.014 - 0.008 * (dip ** 0.72)
        return (x, y, z)
    frame.append(H.sculpted_grid("RP_TrayScoopWell", 12, 16, scoop_fn, "tray_stainless", thickness=0.0035, grain="Y"))
    # 4 recessed countersunk brass screws at tray flange corners
    for sx in (tray_x0 + 0.014, tray_x1 - 0.014):
        for sy in (tray_y0 + 0.014, tray_y1 - 0.014):
            frame.append(H.cyl(f"RP_TrayScrew_{sx:.3f}_{sy:.3f}", (sx, sy, 0.015), (sx, sy, 0.0175), 0.004, "brass", seg=12))
            frame.append(H.box("RP_TrayScrewSlot", (sx, sy, 0.0176), (0.0058, 0.0011, 0.0005),
                               "steel_dark", bevel=0, rot=(0, 0, sx * 3.2 + sy * 5.0)))

    # =========================================================================
    # 7. TWO TAPED VIETNAMESE PERIOD NOTICES AFFIXED TO LOWER GLASS BAYS
    #    Printed front faces visitors (+X); blank cream paper backing faces staff (-X) so ZERO mirrored bleed!
    # =========================================================================
    def notice_sheet(name, cy, cz, w_y, h_z, uv_rect, curl=0.003):
        def fn_front(u, v):
            y = cy + (u - 0.5) * w_y
            z = cz + (v - 0.5) * h_z
            x = -0.0065 - curl * ((1.0 - v) ** 2) * abs(u - 0.5) * 2.0
            return (x, y, z)
        def fn_back(u, v):
            y = cy + (u - 0.5) * w_y
            z = cz + (v - 0.5) * h_z
            x = -0.0092 - curl * ((1.0 - v) ** 2) * abs(u - 0.5) * 2.0
            return (x, y, z)
        front = H.sculpted_grid(name, 4, 4, fn_front, "print:partition_notices", thickness=0.0, print_uv=True, uv_rect=uv_rect)
        back = H.sculpted_grid(name + "_Back", 4, 4, fn_back, "paper", thickness=0.0012)
        return [front, back]

    # Top half of partition_notices.png (v in [0.52, 0.98]) on South bay
    notices = []
    notices.extend(notice_sheet("RP_NoticeSouth", -0.82, 0.25, 0.34, 0.22, (0.02, 0.52, 0.98, 0.98)))
    # Bottom half of partition_notices.png (v in [0.02, 0.48]) on North bay
    notices.extend(notice_sheet("RP_NoticeNorth", 0.82, 0.26, 0.32, 0.20, (0.02, 0.02, 0.98, 0.48)))
    # Yellowed Scotch-tape tabs at top corners of both notices
    for ny, nz, nw, nh in ((-0.82, 0.25, 0.34, 0.22), (0.82, 0.26, 0.32, 0.20)):
        for sgn in (-1, 1):
            notices.append(H.box(f"RP_Tape_{ny:.2f}_{sgn}", (-0.0055, ny + sgn * (nw * 0.44), nz + nh * 0.48),
                                 (0.002, 0.036, 0.016), "paper", bevel=0.0, rot=(sgn * 0.35, 0, 0)))

    # =========================================================================
    # 8. FLANGED CEILING SUSPENSION RODS + TURNBUCKLES (z = 1.196 .. 2.475)
    # =========================================================================
    for py in (-1.18, 1.18):
        # Bolted steel header mounting collar + 4 bolt heads
        frame.append(H.cyl(f"RP_HeadFlange_{py:.2f}", (0.0, py, 1.194), (0.0, py, 1.210), 0.044, "steel_dark", seg=20, bevel=0.002))
        frame.append(H.cyl(f"RP_HeadCollar_{py:.2f}", (0.0, py, 1.208), (0.0, py, 1.242), 0.026, "steel_dark", seg=16))
        # Lower threaded rod -> turnbuckle body -> upper rod
        frame.append(H.cyl(f"RP_RodLow_{py:.2f}", (0.0, py, 1.235), (0.0, py, 1.50), 0.015, "steel", seg=16))
        # Hex turnbuckle tension coupler
        frame.append(H.cyl(f"RP_Turnbuckle_{py:.2f}", (0.0, py, 1.50), (0.0, py, 1.61), 0.023, "brass", seg=6, bevel=0.002))
        frame.append(H.cyl(f"RP_LockNutL_{py:.2f}", (0.0, py, 1.482), (0.0, py, 1.502), 0.021, "steel_dark", seg=6))
        frame.append(H.cyl(f"RP_LockNutU_{py:.2f}", (0.0, py, 1.608), (0.0, py, 1.628), 0.021, "steel_dark", seg=6))
        frame.append(H.cyl(f"RP_RodHigh_{py:.2f}", (0.0, py, 1.62), (0.0, py, 2.465), 0.015, "steel", seg=16))
        # Ceiling anchor escutcheon plate right at z = 2.472 (ceiling y = 3.60)
        frame.append(H.cyl(f"RP_CeilFlange_{py:.2f}", (0.0, py, 2.458), (0.0, py, 2.476), 0.056, "steel_dark", seg=22, bevel=0.003))
        frame.append(H.cyl(f"RP_CeilCollar_{py:.2f}", (0.0, py, 2.432), (0.0, py, 2.460), 0.028, "steel_dark", seg=16))
        for k in range(4):
            a = k * math.pi * 0.5 + 0.4
            frame.append(H.cyl(f"RP_CeilBolt_{py:.2f}_{k}",
                               (math.cos(a) * 0.040, py + math.sin(a) * 0.040, 2.448),
                               (math.cos(a) * 0.040, py + math.sin(a) * 0.040, 2.460),
                               0.0045, "brass", seg=8))

    return {"Frame": frame, "Notices": notices, "Glass": glass}


def run(render=True):
    H.export_hero_asset(
        "CTCC_ENV_ReceptionPartition",
        build_partition,
        atlas_specs={
            "LOC02_Partition": {"res": 2048, "bake_r": True, "parts": ["Frame"], "margin": 0.004},
            "LOC02_Notices": {"res": 2048, "bake_r": True, "parts": ["Notices"], "margin": 0.006, "print_boost": 3.0},
        },
        make_lods=True,
        separate_parts=False,
        cam_dir=(1.65, -1.25, 0.52),
        render=render,
        ao_samples=16,
    )


if __name__ == "__main__":
    run()
