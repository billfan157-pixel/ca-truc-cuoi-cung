"""Generate AAA 3D Pressing Hand + Forearm + Blurred Shoulders Silhouette behind frosted glass (CTCC_PROP_An01GlassHand.fbx).

Matches the audit's exact visual target for Act 1 Shot 2 (and Act 2 Shot 1):
- Anatomically sculpted life-size human left hand (~18.5cm height) pressed flat against x = 0.0 (inner glass face)
- 5 sculpted fingers (thumb, index, middle, ring, pinky) with realistic phalanx tapers & flattened press tips
- Wrist & forearm sweeping diagonally down-left into a dark shrouded shoulder/head figure standing ~28cm behind glass
- Viewed through refractive frosted ReceptionGlazing.shader: fingertips & palm contact remain crisp against glass
  while the forearm & looming torso blur naturally behind the condensation mist!
- Zero colliders, lightweight (~2,800 tris), AR03 100% original procedural Blender 4.5 geometry.
"""
from __future__ import annotations

import math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
BLEND_DIR = ROOT / "ArtSource" / "Blender" / "LOC02"


def build_glass_hand() -> None:
    import bmesh
    import bpy
    from mathutils import Euler, Vector

    bpy.ops.wm.read_factory_settings(use_empty=True)

    # Materials:
    # Slot 0: GlassHand_Skin (damp cold pale skin pressing against the inner glass surface)
    # Slot 1: GlassHand_Silhouette (dark hospital fabric/torso looming behind frosted glass)
    mat_skin = bpy.data.materials.new("GlassHand_Skin")
    mat_skin.use_nodes = True
    bsdf_skin = mat_skin.node_tree.nodes.get("Principled BSDF")
    if bsdf_skin:
        bsdf_skin.inputs["Base Color"].default_value = (0.48, 0.43, 0.40, 1.0)
        bsdf_skin.inputs["Roughness"].default_value = 0.36

    mat_sil = bpy.data.materials.new("GlassHand_Silhouette")
    mat_sil.use_nodes = True
    bsdf_sil = mat_sil.node_tree.nodes.get("Principled BSDF")
    if bsdf_sil:
        bsdf_sil.inputs["Base Color"].default_value = (0.045, 0.055, 0.062, 1.0)
        bsdf_sil.inputs["Roughness"].default_value = 0.88

    # Coordinate convention (Blender local space before FBX export axis_forward='-Z', axis_up='Y'):
    #   +X = toward visitor/glass surface (palm press plane sits at x = -0.002 m, fingertips touch x = -0.001 m!)
    #   -X = deeper inside reception booth behind the glass
    #   +Y = along reception counter (+Z in Unity -> right when viewer stands at +X looking -X!)
    #   +Z = world UP (+Y in Unity)
    # Origin (0, 0, 0) = center of palm pressed against inner glass plane!
    skin_bm = bmesh.new()
    sil_bm = bmesh.new()

    def add_metaball_ellipsoid(bm: bmesh.types.BMesh, center, radii, rot=(0.0, 0.0, 0.0), u_seg=16, v_seg=10, flatten_x: float | None = None):
        ret = bmesh.ops.create_uvsphere(bm, u_segments=u_seg, v_segments=v_seg, radius=1.0)
        verts = ret["verts"]
        rot_m = Euler(rot, "XYZ").to_matrix()
        c = Vector(center)
        rx, ry, rz = radii
        for v in verts:
            p = Vector((v.co.x * rx, v.co.y * ry, v.co.z * rz))
            p = rot_m @ p + c
            if flatten_x is not None and p.x > flatten_x:
                # Flatten front skin pad softly against the rigid cold glass plane!
                p.x = flatten_x - (p.x - flatten_x) * 0.08
            v.co = p
        for f in set(f for v in verts for f in v.link_faces):
            f.smooth = True

    def add_tapered_limb(bm: bmesh.types.BMesh, pts: list[tuple[Vector, float, float]], segs: int = 14, flatten_x: float | None = None):
        """Swept organic elliptical tube along 3D points (pos, r_depth_x, r_width_yz) with rounded caps."""
        rings = []
        n = len(pts)
        for i, (pos, rx, rw) in enumerate(pts):
            if i == 0:
                tang = (pts[1][0] - pos).normalized()
            elif i == n - 1:
                tang = (pos - pts[i - 1][0]).normalized()
            else:
                tang = (pts[i + 1][0] - pts[i - 1][0]).normalized()
            # Build stable frame: primary axis along +X (glass normal)
            ref = Vector((1.0, 0.0, 0.0))
            if abs(tang.dot(ref)) > 0.92:
                ref = Vector((0.0, 1.0, 0.0))
            b_side = tang.cross(ref).normalized()
            b_depth = b_side.cross(tang).normalized()
            ring = []
            for s in range(segs):
                th = (s / float(segs)) * math.tau
                p = pos + b_depth * (math.cos(th) * rx) + b_side * (math.sin(th) * rw)
                if flatten_x is not None and p.x > flatten_x:
                    p.x = flatten_x - (p.x - flatten_x) * 0.06
                ring.append(bm.verts.new(p))
            rings.append(ring)

        for i in range(n - 1):
            r0, r1 = rings[i], rings[i + 1]
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.smooth = True

        # Cap both ends smoothly
        for end_idx, flip in ((0, True), (-1, False)):
            r = rings[end_idx]
            center = pts[end_idx][0]
            if end_idx == 0:
                tip_dir = (pts[0][0] - pts[1][0]).normalized()
            else:
                tip_dir = (pts[-1][0] - pts[-2][0]).normalized()
            cap_p = center + tip_dir * (pts[end_idx][2] * 0.72)
            if flatten_x is not None and cap_p.x > flatten_x:
                cap_p.x = flatten_x
            cv = bm.verts.new(cap_p)
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((cv, r[sn], r[s]) if flip else (cv, r[s], r[sn]))
                f.smooth = True

    GLASS_X = -0.0018

    # 1) SCULPTED ANATOMICAL PALM (slightly tilted -7 deg like desperate press against glass)
    # Main palm core + fleshy thenar (thumb ball), hypothenar (pinky edge), sub-knuckle ridge, wrist heel
    add_metaball_ellipsoid(skin_bm, (-0.014, 0.000, -0.010), (0.015, 0.044, 0.048), (0.0, 0.0, 0.0), 18, 12, flatten_x=GLASS_X)
    add_metaball_ellipsoid(skin_bm, (-0.011, 0.025, -0.024), (0.014, 0.022, 0.030), (-0.30, 0.0, 0.0), 14, 10, flatten_x=GLASS_X)  # thenar (+Y = right thumb side!)
    add_metaball_ellipsoid(skin_bm, (-0.012, -0.028, -0.018), (0.013, 0.017, 0.032), (0.14, 0.0, 0.0), 14, 10, flatten_x=GLASS_X)  # hypothenar (-Y = left pinky side)
    add_metaball_ellipsoid(skin_bm, (-0.011, 0.000, 0.026), (0.013, 0.042, 0.016), (0.0, 0.0, 0.0), 16, 10, flatten_x=GLASS_X)     # metacarpal knuckle pad
    add_metaball_ellipsoid(skin_bm, (-0.016, -0.004, -0.052), (0.015, 0.031, 0.016), (0.0, 0.0, 0.0), 14, 10, flatten_x=GLASS_X)   # wrist heel

    # 2) 5 SCULPTED FINGERS (life-size human proportions: middle ~8.4cm, index ~7.4cm, ring ~7.6cm, pinky ~5.8cm, thumb ~5.6cm)
    # Viewed from +X looking -X: +Y is RIGHT, -Y is LEFT -> Right hand palm facing viewer has Thumb on +Y (right) just like img_2.png!
    fingers = [
        # Thumb (splayed out right +Y, pressing tip pad firmly against glass)
        [
            (Vector((-0.016, 0.032, -0.026)), 0.0125, 0.0125),
            (Vector((-0.012, 0.054, -0.008)), 0.0105, 0.0105),
            (Vector((-0.007, 0.072, 0.009)), 0.0092, 0.0092),
            (Vector((-0.005, 0.083, 0.022)), 0.0082, 0.0086),
        ],
        # Index finger
        [
            (Vector((-0.012, 0.029, 0.030)), 0.0096, 0.0096),
            (Vector((-0.010, 0.035, 0.058)), 0.0085, 0.0085),
            (Vector((-0.007, 0.040, 0.082)), 0.0076, 0.0076),
            (Vector((-0.005, 0.043, 0.100)), 0.0068, 0.0072),
        ],
        # Middle finger (longest)
        [
            (Vector((-0.012, 0.008, 0.035)), 0.0100, 0.0100),
            (Vector((-0.010, 0.009, 0.068)), 0.0088, 0.0088),
            (Vector((-0.007, 0.010, 0.095)), 0.0078, 0.0078),
            (Vector((-0.005, 0.010, 0.115)), 0.0070, 0.0074),
        ],
        # Ring finger
        [
            (Vector((-0.012, -0.013, 0.033)), 0.0094, 0.0094),
            (Vector((-0.010, -0.017, 0.063)), 0.0082, 0.0082),
            (Vector((-0.007, -0.021, 0.088)), 0.0073, 0.0073),
            (Vector((-0.005, -0.024, 0.106)), 0.0065, 0.0069),
        ],
        # Pinky finger (distinctly shorter, splayed left -Y)
        [
            (Vector((-0.013, -0.032, 0.024)), 0.0084, 0.0084),
            (Vector((-0.011, -0.041, 0.047)), 0.0073, 0.0073),
            (Vector((-0.008, -0.048, 0.067)), 0.0064, 0.0064),
            (Vector((-0.006, -0.053, 0.081)), 0.0058, 0.0060),
        ],
    ]
    for fpts in fingers:
        add_tapered_limb(skin_bm, fpts, segs=12, flatten_x=GLASS_X)

    # 3) WRIST + BARE FOREARM sweeping diagonally down-left into frosted haze (matching img_2.png!)
    forearm_pts = [
        (Vector((-0.018, -0.006, -0.055)), 0.022, 0.028),
        (Vector((-0.058, -0.065, -0.108)), 0.028, 0.033),
        (Vector((-0.118, -0.145, -0.155)), 0.034, 0.038),
        (Vector((-0.190, -0.215, -0.175)), 0.040, 0.044),
    ]
    add_tapered_limb(skin_bm, forearm_pts, segs=14, flatten_x=None)

    # 4) LOOMING DARK FIGURE SILHOUETTE (upper arm + full coat/torso extending BELOW counter sill + head!)
    # Torso reaches z = -0.78m (world Y = 0.96m, 17cm BELOW the opaque Y=1.13m countertop!) so the solid desk
    # naturally occludes the lower body — ZERO floating oval/egg cutout anywhere in the glass frame!
    upper_arm_pts = [
        (Vector((-0.185, -0.212, -0.172)), 0.044, 0.047),
        (Vector((-0.265, -0.205, -0.095)), 0.052, 0.055),
        (Vector((-0.345, -0.185, -0.015)), 0.062, 0.065),
    ]
    add_tapered_limb(sil_bm, upper_arm_pts, segs=12, flatten_x=None)

    torso_pts = [
        (Vector((-0.455, -0.032, -0.780)), 0.125, 0.215),  # lower coat well below Y=1.13m counter!
        (Vector((-0.425, -0.028, -0.460)), 0.118, 0.208),  # waist / lower ribs
        (Vector((-0.388, -0.022, -0.180)), 0.115, 0.218),  # mid chest leaning forward
        (Vector((-0.362, -0.016,  0.005)), 0.102, 0.206),  # slumped shoulders
        (Vector((-0.342, -0.012,  0.088)), 0.072, 0.128),  # trapezius / collar slope
    ]
    add_tapered_limb(sil_bm, torso_pts, segs=18, flatten_x=None)

    # Neck + shadowed head tilted slightly behind the palm (softly blurred by frosted refraction!)
    add_metaball_ellipsoid(sil_bm, (-0.326, -0.010, 0.132), (0.052, 0.054, 0.062), (0.0, 0.10, 0.0), 12, 8)
    add_metaball_ellipsoid(sil_bm, (-0.308, -0.008, 0.228), (0.094, 0.082, 0.110), (0.05, 0.16, 0.0), 16, 12)

    bmesh.ops.recalc_face_normals(skin_bm, faces=skin_bm.faces)
    bmesh.ops.recalc_face_normals(sil_bm, faces=sil_bm.faces)

    # Combine cleanly into one lightweight mesh with 2 material slots (0 = Skin, 1 = Silhouette)
    mesh = bpy.data.meshes.new("AN01_GlassHand_Mesh")
    obj = bpy.data.objects.new("AN01_GlassHand", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_skin)
    obj.data.materials.append(mat_sil)

    merged = bmesh.new()
    for f in skin_bm.faces:
        f.material_index = 0
    for f in sil_bm.faces:
        f.material_index = 1

    tmp_skin = bpy.data.meshes.new("_tmp_skin")
    tmp_sil = bpy.data.meshes.new("_tmp_sil")
    skin_bm.to_mesh(tmp_skin)
    sil_bm.to_mesh(tmp_sil)
    skin_bm.free()
    sil_bm.free()

    merged.from_mesh(tmp_skin)
    offset_faces = len(merged.faces)
    merged.from_mesh(tmp_sil)
    merged.faces.ensure_lookup_table()
    for i in range(offset_faces, len(merged.faces)):
        merged.faces[i].material_index = 1
    bmesh.ops.triangulate(merged, faces=merged.faces[:])
    # Unity FBX import negates Blender X when converting RH -> LH; mirror X & flip normals here so in Unity:
    #   +X = flattened palm pressing tightly against inner glass face (toward visitor camera at +X!)
    #   -X = forearm & shadowed head/shoulders looming 26-38cm BEHIND the frosted glass inside the booth!
    for v in merged.verts:
        v.co.x = -v.co.x
    bmesh.ops.reverse_faces(merged, faces=merged.faces[:])
    bmesh.ops.recalc_face_normals(merged, faces=merged.faces[:])
    merged.to_mesh(mesh)
    merged.free()
    bpy.data.meshes.remove(tmp_skin)
    bpy.data.meshes.remove(tmp_sil)
    mesh.update()

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    FBX_DIR.mkdir(parents=True, exist_ok=True)
    blend_path = BLEND_DIR / "CTCC_PROP_An01GlassHand.blend"
    fbx_path = FBX_DIR / "CTCC_PROP_An01GlassHand.fbx"

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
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
    )
    print(f"Exported 3D Pressing Hand {fbx_path} ({len(mesh.polygons)} tris) and {blend_path}")


if __name__ == "__main__":
    build_glass_hand()
