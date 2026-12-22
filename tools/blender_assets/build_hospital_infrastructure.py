"""Original porcelain WC and enamel cup for the An Sinh ward kit."""

import sys
from math import cos, pi, sin
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C
import aaa_detail_lib as AD


def toilet():
    pedestal = C.make_lathe("Pedestal", [(0.0, 0.001), (0.13, 0.001), (0.15, 0.045),
                                        (0.12, 0.13), (0.13, 0.29), (0.0, 0.30)],
                            (0, -0.17, 0), "Ceramic")
    bowl = C.make_lathe("Bowl", [(0.0, 0.21), (0.11, 0.21), (0.17, 0.31),
                                (0.194, 0.385), (0.196, 0.410), (0.175, 0.420),
                                (0.157, 0.403), (0.142, 0.343), (0.070, 0.27),
                                (0.0, 0.27)], (0, -0.20, 0), "Ceramic", segments=40)
    bowl.scale.y = 1.28
    seat = [(0.178 * cos(i * pi / 24), -0.20 + 0.23 * sin(i * pi / 24), 0.425) for i in range(48)]
    return [
        pedestal, bowl, C.make_pipe("Seat", seat, 0.013, "PlasticIvory", cyclic=True),
        C.make_box("Cistern", (0, 0.068, 0.62), (0.35, 0.15, 0.27), "Ceramic", bevel=0.035, segments=4),
        C.make_box("Cistern lid", (0, 0.067, 0.76), (0.36, 0.16, 0.025), "Ceramic", bevel=0.010),
        C.make_cylinder("Flush button", (0, 0.065, 0.768), (0, 0.065, 0.781), 0.019, "Steel"),
        C.make_pipe("Cistern inlet", [(0.15, 0.09, 0.52), (0.19, 0.09, 0.47),
                                      (0.19, 0.12, 0.22)], 0.008, "Steel"),
    ]


def enamel_cup():
    k = AD.Kit("common")
    lip = [(0.0475 * cos(i * pi / 16), 0.0475 * sin(i * pi / 16), 0.0945) for i in range(32)]
    inner_lip = [(0.0458 * cos(i * pi / 16), 0.0458 * sin(i * pi / 16), 0.0928) for i in range(32)]
    foot = [(0.036 * cos(i * pi / 12), 0.036 * sin(i * pi / 12), 0.0045) for i in range(24)]
    objs = [
        k.lathe("Ivory enamel body", [(0, 0.002), (0.035, 0.002), (0.042, 0.012),
                                      (0.049, 0.092), (0.047, 0.094), (0.045, 0.086),
                                      (0.039, 0.014), (0, 0.014)], (0, 0, 0), "Ceramic", seg=32),
        k.pipe("Blue rim", lip, 0.0028, "EnamelBlue", res=4, cyclic=True),
        k.pipe("Inner lip bead", inner_lip, 0.0015, "Ceramic", res=3, cyclic=True),
        k.pipe("Foot ring", foot, 0.0024, "Ceramic", res=3, cyclic=True),
        k.pipe("Handle", [(0.044, 0, 0.077), (0.067, 0, 0.081), (0.079, 0, 0.064),
                          (0.078, 0, 0.043), (0.063, 0, 0.029), (0.043, 0, 0.031)], 0.005, "Ceramic", res=4),
    ]
    # thin blue pinstripe band below the lip and base band
    objs.append(k.cyl("Blue Pinstripe", (0, 0, 0.0735), (0, 0, 0.0785), 0.04775, "EnamelBlue", seg=32))
    objs.append(k.cyl("Base Blue Band", (0, 0, 0.016), (0, 0, 0.0205), 0.04255, "EnamelBlue", seg=32))
    # ceramic handle scallop bosses hiding the joins
    objs.append(k.sphere("Handle Boss Top", (0.0435, 0, 0.0765), (0.014, 0.018, 0.018), "Ceramic", seg=12, rings=8))
    objs.append(k.sphere("Handle Boss Bot", (0.0425, 0, 0.0315), (0.014, 0.018, 0.017), "Ceramic", seg=12, rings=8))
    # small dark-blue enamel chip on the rim + hairline glaze crack (keeps the original 2-slot material contract)
    objs.append(k.sphere("Rim Chip", (-0.020, -0.044, 0.0942), (0.010, 0.008, 0.0045), "EnamelBlue", seg=10, rings=6,
                         rot=(0.2, 0.1, 0.35)))
    AD.joint_reveal(k, objs, "GlazeHairline", (-0.0267, -0.0403, 0.088), (-0.0255, -0.0385, 0.062),
                    width=0.0012, depth=0.0015, mat="EnamelBlue", normal=(-0.55, -0.83, 0.0))
    return objs


if __name__ == "__main__":
    C.export_asset("CTCC_PROP_WardToilet", toilet, make_lods=False, render=False)
    C.export_asset("CTCC_PROP_WardEnamelCup", enamel_cup, make_lods=False, render=False,
                   material_order=("Ceramic", "EnamelBlue"))
