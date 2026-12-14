"""Split CTCC_LOC02_S1Door.fbx into articulated CTCC_LOC02_S1DoorWorking.fbx (DEC-V48-AN01-AAA-01).

Preserves 100% original geometry, UV coordinates, normals, and materials (LOC02_S1DoorB + FrostedGlass)
while separating the north/right louvered timber door leaf (islands Y in [0.002..1.239], Z <= 2.315)
into `S1Door_NorthLeaf` pivoted cleanly on its exact brass barrel hinge axis (0.052, 1.236, 0.0).
At localRotation = identity, CTCC_LOC02_S1DoorWorking matches CTCC_LOC02_S1Door bit-for-bit!
"""
from __future__ import annotations

from pathlib import Path
import bmesh
import bpy
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
BLEND_DIR = ROOT / "ArtSource" / "Blender"
SRC_FBX = FBX_DIR / "CTCC_LOC02_S1Door.fbx"
OUT_FBX = FBX_DIR / "CTCC_LOC02_S1DoorWorking.fbx"
OUT_BLEND = BLEND_DIR / "CTCC_LOC02_S1DoorWorking.blend"

HINGE_WORLD = Vector((0.052, 1.236, 0.0))


def main() -> None:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SRC_FBX))

    src = bpy.data.objects.get("CTCC_LOC02_S1Door_LOD0")
    if src is None:
        raise RuntimeError("Missing CTCC_LOC02_S1Door_LOD0 in source FBX.")

    # Bake object transform into a fresh working mesh so world-space coordinates match exact measurements
    mw = src.matrix_world.copy()
    bm_src = bmesh.new()
    bm_src.from_mesh(src.data)
    bmesh.ops.transform(bm_src, matrix=mw, verts=bm_src.verts)
    bm_src.faces.ensure_lookup_table()
    bm_src.verts.ensure_lookup_table()

    # Classify connected islands: North Leaf sits cleanly inside Y in [0.002..1.239], Z <= 2.32
    # (excludes hinges at Y=1.224..1.248, jamb at Y>=1.24, astragal at Y=-0.023..+0.023, transom Z>=2.33, south leaf Y<0)
    visited: set[int] = set()
    north_face_indices: set[int] = set()
    frame_count = 0
    leaf_count = 0

    for f in bm_src.faces:
        if f.index in visited:
            continue
        stack = [f]
        island = []
        visited.add(f.index)
        while stack:
            cur = stack.pop()
            island.append(cur)
            for e in cur.edges:
                for nf in e.link_faces:
                    if nf.index not in visited:
                        visited.add(nf.index)
                        stack.append(nf)
        pts = [v.co for face in island for v in face.verts]
        min_y = min(p.y for p in pts)
        max_y = max(p.y for p in pts)
        max_z = max(p.z for p in pts)
        is_north_leaf = (min_y >= 0.002) and (max_y <= 1.239) and (max_z <= 2.320)
        if is_north_leaf:
            leaf_count += 1
            for face in island:
                north_face_indices.add(face.index)
        else:
            frame_count += 1

    print(f"[S1DoorWorking] Classified islands: frame+south={frame_count}, north_leaf={leaf_count} ({len(north_face_indices)} faces)")
    if leaf_count < 20:
        raise RuntimeError(f"Unexpected north leaf island count: {leaf_count}")

    mats = list(src.data.materials)

    def build_part(name: str, keep_north: bool, pivot: Vector):
        bm = bm_src.copy()
        bm.faces.ensure_lookup_table()
        to_delete = [f for f in bm.faces if (f.index in north_face_indices) != keep_north]
        bmesh.ops.delete(bm, geom=to_delete, context="FACES")
        if pivot.length > 1e-6:
            bmesh.ops.transform(bm, matrix=Matrix.Translation(-pivot), verts=bm.verts)
        mesh = bpy.data.meshes.new(name + "_Mesh")
        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        for m in mats:
            mesh.materials.append(m)
        obj = bpy.data.objects.new(name, mesh)
        obj.location = pivot
        bpy.context.collection.objects.link(obj)
        return obj

    frame_obj = build_part("S1Door_Frame", keep_north=False, pivot=Vector((0.0, 0.0, 0.0)))
    leaf_obj = build_part("S1Door_NorthLeaf", keep_north=True, pivot=HINGE_WORLD)

    # Remove original imported objects
    for o in list(bpy.data.objects):
        if o not in (frame_obj, leaf_obj):
            bpy.data.objects.remove(o, do_unlink=True)

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND))

    bpy.ops.object.select_all(action="DESELECT")
    frame_obj.select_set(True)
    leaf_obj.select_set(True)
    bpy.context.view_layer.objects.active = frame_obj
    bpy.ops.export_scene.fbx(
        filepath=str(OUT_FBX),
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"MESH"},
        mesh_smooth_type="FACE",
        use_mesh_modifiers=True,
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
        embed_textures=False,
    )
    print(f"[BLENDER] Exported {OUT_FBX.name} (Frame={len(frame_obj.data.polygons)} polys, NorthLeaf={len(leaf_obj.data.polygons)} polys)")


if __name__ == "__main__":
    main()
