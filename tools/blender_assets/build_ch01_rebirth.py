"""Build the individually authored parts of the CH01 working props."""
from pathlib import Path
import math
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import common as C
from build_furniture import build_reception_props
from build_props import build_pedal_bin
from build_ch01r_props import build_bed4_blanket_trace, _triangulate_ngons


def reception():
    parts = build_reception_props()
    handset = [part for part in parts if part.name.startswith("Handset")]
    ledger = [part for part in parts if part.name.startswith(("Ledger", "DeskPen"))]
    dressing = [part for part in parts if part not in handset and part not in ledger]
    return {"CounterDressing": dressing, "Handset": handset, "DutyLedger": ledger}


def enamel_bin():
    parts = build_pedal_bin()
    old_body = parts.pop(0)
    bpy.data.objects.remove(old_body, do_unlink=True)
    body = C.make_lathe("EnamelShell", [
        (0.0, 0.0), (.135, 0.0), (.142, .015), (.142, .346), (.148, .354),
        (.136, .356), (.130, .343), (.129, .029), (.124, .019), (0.0, .019),
    ], (0, 0, 0), "MetalPaint", segments=32)
    lining = C.make_lathe("Clean liner seam", [
        (0, .024), (.123, .024), (.128, .032), (.129, .270), (.131, .286),
    ], (0, 0, 0), "MetalOld", segments=26)
    return {"BinShell": [body, lining], "BinLid": [parts[0]],
            "BinPedal": parts[1:3], "BinHinge": [parts[3]]}


def drawer_contents():
    # The unpacked Unity scene retains these three mesh names and their material-slot order.
    along_x = (0, math.pi / 2, 0)
    pencil = C.make_lathe("Hexagonal barrel and cut facets", [
        (0, -.052), (.0041, -.052), (.0041, .042), (.0035, .045), (.00115, .0542),
    ], (0, 0, .0041), "WoodDoor", segments=6, rot=along_x, uv_scale=.055)
    pencil.data.materials.append(C.get_material("Steel"))
    pencil.data.materials.append(C.get_material("Black"))
    ferrule = C.make_lathe("Swaged ferrule", [
        (0, -.058), (.0038, -.058), (.0043, -.0576), (.0043, -.0561),
        (.00385, -.0558), (.0043, -.0554), (.0043, -.0538), (.00385, -.0534),
        (.00425, -.0531), (.00425, -.052), (.0039, -.0517),
    ], (0, 0, .0041), "Steel", segments=18, rot=along_x)
    tip = C.make_lathe("Worn writing point", [
        (.00118, .054), (.00110, .0555), (.00043, .0585), (0, .0587),
    ], (0, 0, .0041), "Black", segments=9, rot=along_x)
    gauze = C.make_lathe("Cloth roll", [
        (.0062, .001), (.0208, .0008), (.0225, .0027), (.0229, .013),
        (.0222, .026), (.0208, .0300), (.0064, .0301), (.0057, .0285), (.0062, .001),
    ], (0, 0, 0), "Cotton", segments=36, uv_scale=.075)
    spiral = []
    for i in range(145):
        u = i / 144
        a = math.tau * 3.75 * u
        radius = .0067 + .0138 * u
        spiral.append((radius * math.cos(a), radius * math.sin(a), .0302 + .00032 * math.sin(3*a)))
    winding = C.make_pipe("Folded spiral selvedge", spiral, .00049, "CottonOld", bevel_res=1)
    # Draped free end follows the tangent to the roll. Its folded-back corner catches raking light.
    rows = [(.014, -.015, .003), (.020, -.010, .002), (.022, -.002, .002),
            (.023, .007, .0035), (.026, .012, .006)]
    vertices = [(x, y, z + side * (.024 if i < 4 else .018))
                for i, (x, y, z) in enumerate(rows) for side in (0, 1)]
    tail = folded_sheet("Turned-back gauze end", vertices, .0007, "CottonOld")

    # A binder clip is a hollow spring-steel shell. Its two handles pivot in rolled lips.
    profile = [(-.0075, .014), (-.008, .012), (-.0032, .0015),
               (.0032, .0015), (.008, .012), (.0075, .014)]
    jaws = folded_sheet("Bent spring steel", [(x, y, z) for y, z in profile
                        for x in (-.014, .014)], .00075, "MetalOld")
    clip = [jaws]
    for side in (-1, 1):
        clip.append(C.make_cylinder("Rolled hinge", (-.014, side*.0075, .0135),
                    (.014, side*.0075, .0135), .0013, "MetalOld", segments=12))
        # One ear lies on the drawer, the other folds back against the jaw.
        reach, rise = (.024, .004) if side < 0 else (.0092, .014)
        points = [(-.0105,.0075,.0135), (-.009,.009,.0135), (-.0065,reach-.003,.0135+rise),
                  (-.004,reach,.014+rise), (.004,reach,.014+rise), (.0065,reach-.003,.0135+rise),
                  (.009,.009,.0135), (.0105,.0075,.0135)]
        clip.append(C.make_pipe("Bent wire ear", [(x, y*side, z) for x,y,z in points],
                                .00087, "Steel", bevel_res=2))
    return {"DrawerPencil": [pencil, ferrule, tip], "DrawerGauze": _triangulate_ngons([gauze, winding, tail]),
            "DrawerClip": _triangulate_ngons(clip)}


def folded_sheet(name, vertices, thickness, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], [(i, i+1, i+3, i+2) for i in range(0, len(vertices)-2, 2)])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    solid = obj.modifiers.new("Sheet thickness", "SOLIDIFY")
    solid.thickness = thickness
    edge = obj.modifiers.new("Rolled light-catching edge", "BEVEL")
    edge.width = thickness * .35
    edge.segments = 2
    return C.finalize_mesh(obj, name, material, uv_scale=.065)


def bed4_traces():
    parts = build_bed4_blanket_trace()
    return {
        "Bed4CottonTrace": [part for part in parts if part.name.startswith("FoldedBlanket")],
        "Bed4RubberTrace": [part for part in parts if part.name.startswith("Small")],
        "Bed4ContactTrace": [part for part in parts if not part.name.startswith(("FoldedBlanket", "Small"))],
    }


for name, fn in (("CTCC_PROP_ReceptionWorking", reception),
                 ("CTCC_PROP_PedalBinWorking", enamel_bin),
                 ("CTCC_PROP_CH01DrawerContents", drawer_contents),
                 ("CTCC_PROP_Bed4TracesWorking", bed4_traces)):
    if "--" not in sys.argv or name in sys.argv[sys.argv.index("--") + 1:]:
        C.export_asset(name, fn, make_lods=False, render=False, separate_parts=True)
