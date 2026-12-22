"""Original near-field An Sinh props for the Chapter 01 art pass."""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C
import aaa_detail_lib as AD


def drain():
    k = AD.Kit("common")
    parts = []
    # The pipe begins at the downspout shoe and meets the canopy fascia at 2.78 m.
    parts.append(k.pipe("Galvanized downpipe", [
        (0.14, -0.14, 0.14), (0.12, -0.11, 0.17), (0, -0.045, 0.27),
        (0, -0.045, 2.45), (0.02, -0.084, 2.60), (0.23, -0.24, 2.76),
    ], 0.038, "MetalPaint", res=4))
    # flared shoe at the base with clamp bands, strainer and splash collar
    parts.append(k.lathe("ShoeBell", [
        (0.0, 0.115), (0.041, 0.115), (0.048, 0.130), (0.050, 0.155),
        (0.043, 0.160), (0.037, 0.130), (0.0, 0.125),
    ], (0.14, -0.14, 0.0), "MetalPaint", seg=18))
    for dz, rr in ((0.128, 0.051), (0.150, 0.049)):
        parts.append(k.cyl(f"ShoeClamp_{dz:.3f}", (0.14, -0.14, dz), (0.14, -0.14, dz + 0.012), rr, "Steel", seg=16))
        AD.screw(k, parts, f"ShoeClampBolt_{dz:.3f}", (0.14 + rr, -0.14, dz + 0.006), (1, 0, 0),
                 mat="Steel", r=0.005, h=0.002, slot_mat="Black", seg=8)
    parts.append(k.cyl("ShoeStrainerRing", (0.14, -0.14, 0.116), (0.14, -0.14, 0.124), 0.042, "MetalOld", seg=16))
    for sx in (-0.022, 0.0, 0.022):
        parts.append(k.box(f"ShoeStrainerBar_{sx:+.3f}", (0.14 + sx, -0.14, 0.118), (0.005, 0.076, 0.006),
                           "Steel", bevel=0.001, seg=1))
    # vertical expansion couplings with rolled sleeves, gasket beads and bolt lugs
    for ci, z in enumerate((0.58, 1.02, 1.62, 2.02)):
        parts.append(k.cyl(f"CouplingSleeve_{ci}", (0, -0.045, z - 0.048), (0, -0.045, z + 0.048),
                           0.0435, "MetalPaint", seg=16))
        for ez in (-0.052, 0.052):
            parts.append(k.cyl(f"CouplingBead_{ci}_{ez:+.3f}", (0, -0.045, z + ez - 0.006),
                               (0, -0.045, z + ez + 0.006), 0.0465, "Steel", seg=16))
        parts.append(k.box(f"CouplingLug_{ci}", (0.050, -0.045, z), (0.036, 0.026, 0.030),
                           "MetalOld", bevel=0.004, seg=1))
        AD.screw(k, parts, f"CouplingBolt_{ci}", (0.069, -0.045, z), (1, 0, 0), mat="Steel",
                 r=0.0055, h=0.0022, slot_mat="Black", seg=8)
    # wall saddle brackets with standoff blocks, steel U-straps and expansion screws
    for bi, z in enumerate((0.42, 1.24, 2.21)):
        parts.append(k.cyl(f"FoldedSaddleCollar_{bi}", (0, -0.045, z), (0, -0.045, z + 0.028),
                           0.044, "Steel", seg=16))
        parts.append(k.box(f"WallTab_{bi}", (-0.046, -0.018, z + 0.014), (0.105, 0.025, 0.036),
                           "MetalOld", bevel=0.004, seg=1))
        parts.append(k.box(f"StrapEarL_{bi}", (-0.034, -0.056, z + 0.014), (0.014, 0.032, 0.034),
                           "Steel", bevel=0.002, seg=1))
        parts.append(k.box(f"StrapEarR_{bi}", (0.034, -0.056, z + 0.014), (0.014, 0.032, 0.034),
                           "Steel", bevel=0.002, seg=1))
        for sx in (-0.084, -0.012):
            parts.append(k.box(f"WallPlug_{bi}_{sx:+.3f}", (sx, -0.010, z + 0.014), (0.014, 0.020, 0.048),
                               "Rubber", bevel=0.003, seg=1))
            AD.screw(k, parts, f"WallBolt_{bi}_{sx:+.3f}", (sx, -0.0305, z + 0.014), (0, -1, 0),
                     mat="Steel", r=0.005, h=0.002, slot_mat="Black", seg=8)
    # clean-out inspection hatch on lower vertical run
    parts.append(k.box("CleanoutPlate", (0, -0.085, 0.80), (0.086, 0.010, 0.092), "MetalOld", bevel=0.005, seg=1))
    for sx in (-1, 1):
        for sz in (-1, 1):
            AD.screw(k, parts, f"CleanoutScrew_{sx:+d}{sz:+d}", (sx * 0.030, -0.090, 0.80 + sz * 0.032),
                     (0, -1, 0), mat="Steel", r=0.0045, h=0.0018, slot_mat="Black", seg=8)
    # top hopper receiving the canopy outlet, flange plate and drip collar
    parts.append(k.lathe("CanopyHopper", [
        (0.0, 2.688), (0.030, 2.688), (0.036, 2.705), (0.078, 2.752), (0.088, 2.760),
        (0.084, 2.770), (0.072, 2.762), (0.034, 2.718), (0.0, 2.712),
    ], (0.23, -0.24, 0.0), "MetalPaint", seg=20))
    parts.append(k.box("HopperFlange", (0.23, -0.24, 2.764), (0.210, 0.210, 0.012), "MetalOld",
                       bevel=0.006, seg=1, rot=(0.24, -0.18, 0.0)))
    for sx in (-0.080, 0.080):
        for sy in (-0.080, 0.080):
            AD.screw(k, parts, f"HopperScrew_{sx:+.3f}_{sy:+.3f}",
                     (0.23 + sx, -0.24 + sy, 2.772), (0, 0, 1), mat="Steel", r=0.0055, h=0.002,
                     slot_mat="Black", seg=8)
    parts.append(k.cyl("HopperDripBand", (0.099, -0.143, 2.660), (0.151, -0.182, 2.700), 0.045, "Steel", seg=16))
    # patched anchor wall plaster with raised trowel lip, crack reveals and fixings
    parts.append(k.box("Patched anchor plaster", (0, 0.009, 1.26), (0.17, 0.025, 0.24), "BaseTrim",
                       bevel=0.012, seg=2))
    parts.append(k.box("PatchTrowelLip", (0, -0.006, 1.26), (0.156, 0.012, 0.226), "BaseTrim",
                       bevel=0.008, seg=2))
    AD.joint_reveal(k, parts, "PatchCrackA", (-0.060, -0.012, 1.352), (-0.020, -0.012, 1.315),
                    width=0.0045, depth=0.003, mat="Black", normal=(0, -1, 0))
    AD.joint_reveal(k, parts, "PatchCrackB", (-0.020, -0.012, 1.315), (-0.006, -0.012, 1.270),
                    width=0.0035, depth=0.003, mat="Black", normal=(0, -1, 0))
    for sx in (-0.058, 0.058):
        for sz in (1.185, 1.335):
            AD.screw(k, parts, f"PatchAnchor_{sx:+.3f}_{sz:.3f}", (sx, -0.012, sz), (0, -1, 0),
                     mat="Steel", r=0.004, h=0.0016, slot_mat="Black", seg=8)
    return parts


def shutter():
    parts = [
        C.make_box("Replacement sash", (0, 0, 0), (0.63, 0.046, 0.49), "Frame", bevel=0.009),
        C.make_box("Rolled blind behind sash", (0, -0.026, 0.165),
                   (0.552, 0.034, 0.064), "WoodDoor", bevel=0.006),
    ]
    for i in range(5):
        parts.append(C.make_box("Brake-fold louver", (0, -0.044, -0.168 + i * 0.082),
                                (0.55, 0.079, 0.021), "MetalPaint", bevel=0.003,
                                rot=(math.radians(18), 0, 0)))
    for x in (-0.26, 0.26):
        parts.append(C.make_box("Side stile", (x, -0.055, 0),
                                (0.021, 0.029, 0.41), "Frame", bevel=0.003))
    return parts


def duty_chair():
    legs = [
        C.make_pipe("Bent tube side frame", [(x, -0.31, 0.025), (x, -0.14, 0.43),
                    (x, 0.15, 0.43), (x, 0.20, 0.025)], 0.014, "MetalPaint", bevel_res=3)
        for x in (-0.19, 0.19)
    ]
    for x in (-0.19, 0.19):
        legs.append(C.make_pipe("Backstay", [(x, 0.14, 0.36), (x, 0.19, 0.72),
                                           (x, 0.17, 0.80)], 0.012, "MetalPaint", bevel_res=3))
    return legs + [
        C.make_cylinder("Footrest cross tube", (-0.19, -0.234, 0.203), (0.19, -0.234, 0.203),
                        0.013, "MetalPaint", segments=14),
        C.make_box("Burnished plywood seat", (0, 0, 0.468),
                   (0.43, 0.398, 0.032), "WoodDoor", bevel=0.016, segments=3),
        C.make_box("Rounded backrest", (0, 0.182, 0.764), (0.40, 0.027, 0.19),
                   "WoodDoor", bevel=0.015, segments=3, rot=(math.radians(-6), 0, 0)),
    ]


def file_rack():
    parts = [
        C.make_box("Plywood back", (0, 0, 0.22), (1.17, 0.022, 0.44), "WoodDoor", bevel=0.006)
    ]
    for z in (0.014, 0.22, 0.432):
        parts.append(C.make_box("Dovetailed shelf", (0, -0.11, z),
                                (1.17, 0.25, 0.026), "WoodDoor", bevel=0.007))
    for x in (-0.572, -0.213, 0.178, 0.572):
        parts.append(C.make_box("Divider", (x, -0.11, 0.22),
                                (0.022, 0.25, 0.43), "WoodDoor", bevel=0.004))
    for x, z, width, height, lean, key in [
        (-0.46, 0.128, 0.041, 0.178, -5, "KraftPaper"),
        (-0.405, 0.122, 0.040, 0.165, -2, "Paper"),
        (-0.346, 0.117, 0.043, 0.153, 2, "Olive"),
        (0.031, 0.337, 0.074, 0.168, -4, "KraftPaper"),
        (0.107, 0.324, 0.053, 0.149, 5, "Paper"),
        (0.337, 0.040, 0.215, 0.023, 0, "KraftPaper"),
    ]:
        parts.append(C.make_box("Filed folder", (x, -0.115, z),
                                (width, 0.206, height), key, bevel=0.004,
                                rot=(0, math.radians(lean), 0)))
    return parts


def duty_book():
    return [
        C.make_box("Cloth-bound cover", (0, 0, 0.004), (0.316, 0.231, 0.010), "WoodDoor", bevel=0.004),
        C.make_box("Left laid sheets", (-0.076, -0.001, 0.013), (0.149, 0.216, 0.011), "Paper",
                   bevel=0.003, rot=(0, math.radians(-2), 0)),
        C.make_box("Right laid sheets", (0.076, 0.001, 0.015), (0.149, 0.216, 0.015), "Paper",
                   bevel=0.003, rot=(0, math.radians(3), 0)),
        C.make_cylinder("Binding fold", (0, -0.104, 0.017), (0, 0.104, 0.017),
                        0.003, "KraftPaper", segments=8),
    ]


def clean_utility():
    """Legacy preview builder kept for reference; active CTCC_PROP_CH01CareSupplies is
    exported by loc03/build_ward_props_store.py::build_care_supplies (baked LOC03_CareProps)."""
    parts = [
        C.make_lathe("Enamel supply basin", [(0, 0.009), (0.077, 0.009), (0.081, 0.017),
                     (0.104, 0.062), (0.109, 0.069), (0.102, 0.069), (0.097, 0.061),
                     (0.074, 0.021), (0, 0.021)],
                    (-0.071, 0, 0), "MetalPaint", segments=24)
    ]
    for x, y, h in [(0.085, 0.04, 0.125), (0.134, -0.033, 0.106)]:
        parts.extend([
            C.make_lathe("Amber bottle", [(0, 0), (0.022, 0), (0.025, 0.007),
                         (0.025, h - 0.025), (0.012, h - 0.011), (0.012, h), (0, h)],
                         (x, y, 0), "Bakeli", segments=16),
            C.make_cylinder("Phenolic cap", (x, y, h - 0.007), (x, y, h + 0.009),
                            0.014, "Black", segments=16)
        ])
    parts.append(C.make_box("Folded gauze stack", (-0.077, 0.010, 0.038),
                            (0.091, 0.073, 0.028), "Cotton", bevel=0.009,
                            rot=(0, 0, math.radians(11))))
    return parts


if __name__ == "__main__":
    for name, builder in [
        ("CTCC_ENV_CH01CanopyDrain", drain),
        ("CTCC_ENV_CH01ReplacementShutter", shutter),
        ("CTCC_PROP_CH01DutyChair", duty_chair),
        ("CTCC_PROP_CH01FileRack", file_rack),
        ("CTCC_PROP_CH01DutyBook", duty_book),
    ]:
        C.export_asset(name, builder, make_lods=True, render=False,
                       material_order=("MetalPaint", "Steel", "MetalOld", "BaseTrim") if name == "CTCC_ENV_CH01CanopyDrain" else None)
