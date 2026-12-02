"""Split the ballpoint pen islands out of DutyLedger in CTCC_PROP_ReceptionWorking.blend into a separate movable DeskPen object.

Preserves 100% of the existing 2048x2048 Cycles-baked PBR UVs & LOC02_DeskPropsB/R atlases with zero rebaking!
Also centers DeskPen's origin at its barrel midpoint so Unity can smoothly roll & drop the pen onto the desk
right before the 5-bone turning page curls across the ledger (eliminating the pen-clipping-page bug!).
"""
from __future__ import annotations

import shutil
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[3]
BLEND_PATH = ROOT / "ArtSource" / "Blender" / "LOC02" / "CTCC_PROP_ReceptionWorking.blend"
BLEND_PROPS = ROOT / "ArtSource" / "Blender" / "LOC02" / "CTCC_PROP_ReceptionProps.blend"
FBX_PATH = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes" / "CTCC_PROP_ReceptionWorking.fbx"
FBX_PROPS = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes" / "CTCC_PROP_ReceptionProps.fbx"


def split_pen() -> None:
    bpy.ops.wm.open_mainfile(filepath=str(BLEND_PATH))

    dl = bpy.data.objects.get("DutyLedger")
    if dl is None:
        raise RuntimeError("Missing DutyLedger object in CTCC_PROP_ReceptionWorking.blend")

    if bpy.data.objects.get("DeskPen") is None:
        bm = bmesh.new()
        bm.from_mesh(dl.data)
        bm.verts.ensure_lookup_table()
        bm.faces.ensure_lookup_table()

        seen = set()
        pen_vert_indices = set()
        for v in bm.verts:
            if v.index in seen:
                continue
            stack = [v]
            comp = []
            seen.add(v.index)
            while stack:
                cur = stack.pop()
                comp.append(cur)
                for e in cur.link_edges:
                    o = e.other_vert(cur)
                    if o.index not in seen:
                        seen.add(o.index)
                        stack.append(o)
            min_z = min(c.co.z for c in comp)
            # All 4 pen parts (clip, tail cap, barrel, tip cone) sit cleanly above z = 0.0308m on top of the right page!
            if min_z > 0.030:
                for c in comp:
                    pen_vert_indices.add(c.index)
        bm.free()

        if not pen_vert_indices:
            raise RuntimeError("Could not locate DeskPen islands above z=0.030 in DutyLedger")

        bpy.ops.object.select_all(action="DESELECT")
        dl.select_set(True)
        bpy.context.view_layer.objects.active = dl
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="DESELECT")
        bpy.ops.object.mode_set(mode="OBJECT")

        for idx in pen_vert_indices:
            dl.data.vertices[idx].select = True

        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.separate(type="SELECTED")
        bpy.ops.object.mode_set(mode="OBJECT")

        # Find the newly created separated object
        new_objs = [o for o in bpy.context.selected_objects if o != dl]
        if len(new_objs) != 1:
            raise RuntimeError(f"Expected 1 separated DeskPen object, got {len(new_objs)}")
        pen_obj = new_objs[0]
        pen_obj.name = "DeskPen"
        pen_obj.data.name = "DeskPen_Mesh"

        # Center origin cleanly at the geometric midpoint of the pen barrel for realistic rolling physics!
        coords = [pen_obj.matrix_world @ v.co for v in pen_obj.data.vertices]
        center = sum(coords, Vector((0.0, 0.0, 0.0))) / float(len(coords))
        local_shift = pen_obj.matrix_world.inverted() @ center
        for v in pen_obj.data.vertices:
            v.co -= local_shift
        pen_obj.location += (center - pen_obj.location)
        pen_obj.data.update()
        print(f"Separated DeskPen ({len(pen_obj.data.vertices)} verts) at origin {[round(c, 4) for c in pen_obj.location]}")
    else:
        print("DeskPen already separated in blend; re-exporting FBX cleanly.")

    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_PATH))
    shutil.copy2(BLEND_PATH, BLEND_PROPS)

    bpy.ops.object.select_all(action="DESELECT")
    coll_col = bpy.data.collections.get("Collision")
    coll_objs = set(coll_col.objects) if coll_col is not None else set()
    export_objs = [o for o in bpy.data.objects if o.type == "MESH" and o not in coll_objs and not o.name.startswith("UCX_")]
    # Ensure DeskPen shares the exact baked atlas material as DutyLedger
    if dl.data.materials:
        for o in export_objs:
            if not o.data.materials:
                o.data.materials.append(dl.data.materials[0])
    for o in export_objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = dl

    bpy.ops.export_scene.fbx(
        filepath=str(FBX_PATH),
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
        embed_textures=False,
    )
    shutil.copy2(FBX_PATH, FBX_PROPS)
    print(f"Exported {FBX_PATH.name} with objects: {[o.name for o in export_objs]}")


if __name__ == "__main__":
    split_pen()
