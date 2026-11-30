"""An Sinh terrazzo and stainless door sill, in metres with pivot at finished floor."""

import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE / "loc02"))
import hero_lib as H  # noqa: E402


def build_sill():
    # The bronze screw-slots and recessed rubber joint are built into the sill.
    # The top sits 4 mm above finished floor and spans a 1.20 m opening.
    pieces = [
        H.box("HonedTerrazzoBed", (0, 0, -0.006), (1.18, 0.232, 0.018), "terrazzo_dark",
              bevel=0.002, seg=2),
        H.box("BrushedStainlessTransition", (0, 0, 0.001), (1.15, 0.067, 0.006), "steel_dark",
              bevel=0.0015, seg=2, grain="X"),
    ]
    for y in (-0.103, 0.103):
        pieces.append(H.box("FlexibleExpansionJoint", (0, y, 0.001), (1.175, 0.005, 0.005),
                            "rubber", bevel=0.0008, seg=1))
    for i, x in enumerate((-0.48, -0.24, 0, 0.24, 0.48)):
        pieces.append(H.cyl(f"FlatHead_{i}", (x, 0, 0.003), (x, 0, 0.0042), 0.005, "brass",
                            seg=12, bevel=0.0004))
        pieces.append(H.box(f"ScrewSlot_{i}", (x, 0, 0.0042), (0.0074, 0.0013, 0.0006),
                            "steel_dark", bevel=0, rot=(0, 0, 0.22 + i * 0.49)))
    return pieces


if __name__ == "__main__":
    source_dir = H.C.ROOT / "ArtSource" / "Blender" / "LOC01"
    source_dir.mkdir(parents=True, exist_ok=True)
    H.SRC_DIR = source_dir
    H.export_hero_asset(
        "CTCC_ENV_CH01DoorSill", build_sill,
        {"LOC01_ChapterDoorSill": {"res": 512, "bake_r": True}},
        make_lods=False, render=False, ao_samples=8,
    )
