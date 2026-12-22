"""An Sinh terrazzo and stainless door sill, in metres with pivot at finished floor."""

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "loc02"))
import hero_lib as H  # noqa: E402
import aaa_detail_lib as AD  # noqa: E402


def build_sill():
    # The bronze screw-slots and recessed rubber joint are built into the sill.
    # The top sits 4 mm above finished floor and spans a 1.20 m opening.
    k = AD.Kit("hero")
    pieces = [
        k.box("HonedTerrazzoBed", (0, 0, -0.006), (1.18, 0.232, 0.018), "terrazzo_dark",
              bevel=0.0025, seg=2),
    ]
    # raised honed terrazzo nosing bands flanking the stainless transition
    for sy in (-1, 1):
        pieces.append(k.box(f"TerrazzoNosing_{sy:+d}", (0, sy * 0.080, 0.0008), (1.15, 0.036, 0.005),
                            "terrazzo_dark", bevel=0.0018, seg=1))
    # brass divider strips bedded lengthwise in the terrazzo
    for dy in (-0.062, -0.098, 0.062, 0.098):
        pieces.append(k.box(f"BrassDivider_{dy:+.3f}", (0, dy, 0.0034), (1.155, 0.0035, 0.0016),
                            "brass", bevel=0.0005, seg=1))
    # brushed stainless transition plate with side chamfers and anchor ribs
    pieces.append(k.box("BrushedStainlessTransition", (0, 0, 0.001), (1.15, 0.067, 0.006), "steel_dark",
                        bevel=0.0018, seg=2))
    for sy in (-1, 1):
        pieces.append(k.box(f"TransitionBevel_{sy:+d}", (0, sy * 0.031, 0.0016), (1.145, 0.005, 0.0045),
                            "steel", bevel=0.0012, seg=1))
        pieces.append(k.box(f"TransitionEndCap_{sy:+d}", (sy * 0.572, 0, 0.0016), (0.008, 0.070, 0.005),
                            "steel", bevel=0.0015, seg=1))
    # anti-slip machined grooves, recessed below the 4 mm floor threshold
    for gi, gy in enumerate((-0.022, -0.011, 0.0, 0.011, 0.022)):
        pieces.append(k.box(f"AntiSlipGroove_{gi}", (0, gy, 0.00405), (1.10, 0.0028, 0.0006),
                            "plastic_black", bevel=0.0, seg=1))
    # terrazzo joint kerfs aligned with brass strips
    for sx in (-0.579, 0.579):
        pieces.append(k.box(f"SillEndShadow_{sx:+.3f}", (sx, 0, -0.004), (0.010, 0.234, 0.008),
                            "rubber", bevel=0.001, seg=1))
    for y in (-0.103, 0.103):
        pieces.append(k.box("FlexibleExpansionJoint", (0, y, 0.001), (1.175, 0.005, 0.005),
                            "rubber", bevel=0.0008, seg=1))
        pieces.append(k.box(f"JointShoulder_{y:+.3f}", (0, y * 0.925, 0.0022), (1.170, 0.004, 0.0028),
                            "terrazzo_dark", bevel=0.0006, seg=1))
    for i, x in enumerate((-0.48, -0.24, 0, 0.24, 0.48)):
        # countersunk brass flat head seated on steel plate with turned slot
        pieces.append(k.cyl(f"Countersink_{i}", (x, 0, 0.0038), (x, 0, 0.0041), 0.0062, "steel_dark", seg=12))
        pieces.append(k.cyl(f"FlatHead_{i}", (x, 0, 0.0038), (x, 0, 0.0042), 0.0048, "brass",
                            seg=14, bevel=0.0004))
        pieces.append(k.box(f"ScrewSlot_{i}", (x, 0, 0.00423), (0.0068, 0.0012, 0.0005),
                            "steel_dark", bevel=0, rot=(0, 0, 0.22 + i * 0.49)))
    # four small countersunk terrazzo nosing screws
    for sx in (-0.555, 0.555):
        for sy in (-1, 1):
            AD.screw(k, pieces, f"NosingScr_{sx:+.3f}_{sy:+d}", (sx, sy * 0.080, 0.0033), (0, 0, 1),
                     mat="brass", r=0.0036, h=0.0009, slot_mat="steel_dark", seg=8)
    return pieces


if __name__ == "__main__":
    source_dir = H.C.ROOT / "ArtSource" / "Blender" / "LOC01"
    source_dir.mkdir(parents=True, exist_ok=True)
    H.SRC_DIR = source_dir
    H.export_hero_asset(
        "CTCC_ENV_CH01DoorSill", build_sill,
        {"LOC01_ChapterDoorSill": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, ao_samples=8,
    )
