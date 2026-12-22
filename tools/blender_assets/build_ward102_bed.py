"""Export the AAA An Sinh Ward 102 hospital bed with independently removable Frame, Mattress & Linen.

Upgraded from legacy M1 procedural bed to full AAA Cycles PBR (2048² paired B/R) matching
Room 101's hero bed hardware: dual-raceway swivel casters w/ treaded brake pedals, welded corner
gussets, elevation gearbox & leadscrew, piped quilted mattress, and high-res cloth-simulated linen!
"""

from pathlib import Path
import shutil
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "loc02"))
sys.path.insert(0, str(HERE / "loc03"))

import bpy  # noqa: E402
import common as C  # noqa: E402
import ward_lib as W  # noqa: E402
from build_ward_beds_curtain import _build_ward_bed_common  # noqa: E402


def ward_bed_parts():
    parts = {"Frame": [], "Mattress": [], "Linen": []}
    for mesh in _build_ward_bed_common(variant="neat", include_chart=False):
        name = mesh.name
        if name.startswith(("Chart", "BedNumberPlate", "PlateRivet")):
            bpy.data.objects.remove(mesh, do_unlink=True)
        elif name.startswith(("MattressBase", "MattressPiping")):
            parts["Mattress"].append(mesh)
        elif name.startswith(("FittedSheet", "SheetTuckBand", "HospitalPillow", "PillowPiping", "DrapedBlanket")):
            parts["Linen"].append(mesh)
        else:
            parts["Frame"].append(mesh)
    return parts


def run():
    W.export_ward_asset(
        "CTCC_PROP_Ward102Bed",
        ward_bed_parts,
        {"LOC03_Ward102Bed": {"res": 2048, "bake_r": True}},
        make_lods=False,
        separate_parts=True,
        cam_dir=(1.45, -1.55, 0.92),
        render=False,
        ao_samples=10,
    )
    # Keep canonical root .blend copy synchronized for 100% library traceability
    src_blend = W.SRC_DIR / "CTCC_PROP_Ward102Bed.blend"
    dst_blend = C.ROOT / "ArtSource" / "Blender" / "CTCC_PROP_Ward102Bed.blend"
    if src_blend.exists() and src_blend.resolve() != dst_blend.resolve():
        shutil.copy2(src_blend, dst_blend)


if __name__ == "__main__":
    run()
