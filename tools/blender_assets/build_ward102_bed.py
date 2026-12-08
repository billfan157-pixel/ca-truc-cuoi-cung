"""Export the An Sinh ward bed with independently removable bedding and mattress."""

from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C
from build_furniture import build_ward_bed


def ward_bed_parts():
    parts = {"Frame": [], "Mattress": [], "Linen": []}
    for mesh in build_ward_bed():
        name = mesh.name
        if name.startswith("Chart"):
            bpy.data.objects.remove(mesh, do_unlink=True)
        elif name == "MattressBase":
            parts["Mattress"].append(mesh)
        elif name.startswith(("MattressTopSheet", "SheetTuckBand", "PillowTop", "DrapedBlanket")):
            parts["Linen"].append(mesh)
        else:
            parts["Frame"].append(mesh)
    return parts


if __name__ == "__main__":
    C.export_asset("CTCC_PROP_Ward102Bed", ward_bed_parts, make_lods=False, render=False, separate_parts=True)
