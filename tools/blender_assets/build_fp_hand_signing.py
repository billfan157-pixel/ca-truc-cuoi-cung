"""Generate AAA First-Person Signing Hand, Ballpoint Pen & Hospital Rubber Stamp (DEC-V39, AR03 100% Original).

Outputs (both editable ArtSource/.blend + Unity Prototype/Assets/CTCC/Art/Meshes/*.fbx + 1024x1024 PBR textures):
  1) CTCC_CHR_MinhHand_FP.fbx   — 20-bone anatomically sculpted Vietnamese male right hand + 2012 jacket/shirt cuff
                                  (Unity space: wrist=(0,0,0), fingers along +Z, dorsum +Y, thumb -X, pinky +X!)
  2) CTCC_PROP_BallpointPen.fbx — Authentic 2005 Vietnamese blue-ink hospital ballpoint pen (origin = exact nib tip,
                                  barrel runs along +Z in Unity from 0.000 to +0.142 m for exact surface contact!)
  3) CTCC_PROP_RubberStamp.fbx  — Vintage Vietnamese hospital turned-hardwood shift rubber stamp (origin = center of
                                  bottom red-inked rubber face, handle rises along +Y in Unity from 0.000 to +0.088 m!)

Usage:
  1) Textures only (Python + Pillow/NumPy):
       python tools/blender_assets/build_fp_hand_signing.py --textures-only
  2) Full Blender 4.5 LTS mesh/rig build + FBX export:
       "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python tools/blender_assets/build_fp_hand_signing.py
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
SRC_TEX_DIR = ROOT / "ArtSource" / "Characters" / "Textures"
BLEND_DIR = ROOT / "ArtSource" / "Blender"


def generate_textures() -> None:
    import numpy as np
    from PIL import Image, ImageFilter

    TEX_DIR.mkdir(parents=True, exist_ok=True)
    SRC_TEX_DIR.mkdir(parents=True, exist_ok=True)

    sz = 1024
    rng = np.random.default_rng(2039)

    def fbm_grid(octaves: list[tuple[int, float]]) -> np.ndarray:
        acc = np.zeros((sz, sz), dtype=np.float32)
        tot = 0.0
        for res, wt in octaves:
            n = rng.normal(0.0, 1.0, (res, res)).astype(np.float32)
            im = Image.fromarray(np.clip((n * 0.25 + 0.5) * 255, 0, 255).astype(np.uint8), mode="L")
            up = np.asarray(im.resize((sz, sz), Image.Resampling.BICUBIC), dtype=np.float32) / 255.0 - 0.5
            acc += up * wt
            tot += wt
        return acc / max(tot, 1e-5)

    def height_to_normal(h: np.ndarray, strength: float) -> np.ndarray:
        gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
        gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
        nz = np.sqrt(np.clip(1.0 - gx * gx - gy * gy, 0.08, 1.0))
        return np.stack([-gx * 0.5 + 0.5, -gy * 0.5 + 0.5, nz * 0.5 + 0.5], axis=-1)

    def save_pair(name: str, arr: np.ndarray, mode: str = "RGB") -> None:
        img = Image.fromarray(np.clip(arr * 255.0 + 0.5, 0, 255).astype(np.uint8), mode=mode)
        for d in (TEX_DIR, SRC_TEX_DIR):
            img.save(d / f"{name}.png", optimize=True)

    # 1) MinhHandSkin (Warm weathered Vietnamese adult male hand skin + knuckle micro-creases + subtle veins)
    # UV layout: V in [0.0..0.78] = palm/dorsum/fingers; V in [0.78..1.0] = warm pinkish-ivory fingernail beds!
    yy, xx = np.mgrid[:sz, :sz].astype(np.float32) / float(sz)
    macro = fbm_grid([(12, 0.55), (28, 0.30), (64, 0.15)])
    micro = fbm_grid([(128, 0.55), (256, 0.45)])
    creases = np.sin((yy * 46.0 + macro * 2.2) * math.tau) * np.exp(-((np.mod(yy * 5.0, 1.0) - 0.5) ** 2) * 18.0)

    nail_mask = np.clip((yy - 0.80) / 0.04, 0.0, 1.0)
    # Warm Southeast Asian male skin (slightly warmer/deeper than Lan's indoor nurse complexion)
    skin_r = 0.72 + macro * 0.055 + micro * 0.018
    skin_g = 0.56 + macro * 0.042 + micro * 0.015
    skin_b = 0.44 + macro * 0.036 + micro * 0.014
    # Subtle warmer capillary blush near finger tips / knuckles (V around 0.55..0.78)
    knuckle_warm = np.clip((yy - 0.42) / 0.34, 0.0, 1.0) * (1.0 - nail_mask)
    skin_r += knuckle_warm * 0.045
    skin_g += knuckle_warm * 0.012
    skin_b += knuckle_warm * 0.008
    # Faint cool subcutaneous dorsal veins on V < 0.42
    vein = np.exp(-((np.sin((xx * 5.5 + macro * 1.4) * math.pi)) ** 2) * 42.0) * np.clip((0.44 - yy) / 0.25, 0.0, 1.0)
    skin_r -= vein * 0.032
    skin_g -= vein * 0.016
    skin_b += vein * 0.006

    # Fingernail bed tint (natural pale rose-ivory lunula + clean tip)
    nail_tip = np.clip((yy - 0.92) / 0.05, 0.0, 1.0)
    nr = 0.79 * (1.0 - nail_tip) + 0.86 * nail_tip
    ng = 0.65 * (1.0 - nail_tip) + 0.80 * nail_tip
    nb = 0.60 * (1.0 - nail_tip) + 0.73 * nail_tip

    col = np.stack([
        skin_r * (1.0 - nail_mask) + nr * nail_mask,
        skin_g * (1.0 - nail_mask) + ng * nail_mask,
        skin_b * (1.0 - nail_mask) + nb * nail_mask,
    ], axis=-1)
    save_pair("MinhHandSkin_Color", np.clip(col, 0.0, 1.0))

    h_skin = (micro * 0.45 + creases * 0.22 * (1.0 - nail_mask) + macro * 0.18) * (1.0 - nail_mask * 0.82)
    h_skin = np.asarray(Image.fromarray(np.clip((h_skin * 0.45 + 0.5) * 255, 0, 255).astype(np.uint8), mode="L")
                        .filter(ImageFilter.GaussianBlur(radius=0.5)), dtype=np.float32) / 255.0
    save_pair("MinhHandSkin_Normal", height_to_normal(h_skin, 1.85))

    # Mask: R=0, G=AO, B=SSS thickness, A=Smoothness (nails glossier ~0.68, skin ~0.34..0.42)
    ao = np.clip(0.88 - np.abs(creases) * 0.14 * (1.0 - nail_mask) + macro * 0.08, 0.55, 1.0)
    sss = np.clip((0.52 + knuckle_warm * 0.18) * (1.0 - nail_mask * 0.45), 0.18, 0.82)
    smooth = np.clip(0.36 + micro * 0.05 + nail_mask * 0.34, 0.20, 0.76)
    mask_rgba = np.stack([np.zeros_like(ao), ao, sss, smooth], axis=-1)
    save_pair("MinhHandSkin_Mask", mask_rgba, mode="RGBA")

    # 2) MinhSleeve (Dark charcoal-slate 2012 Vietnamese cotton-twill windbreaker cuff + pale gray shirt under-cuff)
    # UV layout: V < 0.72 = dark twill jacket cuff; V >= 0.72 = folded pale-gray cotton shirt cuff!
    cuff_split = np.clip((yy - 0.72) / 0.018, 0.0, 1.0)
    twill = np.sin(((xx * 180.0 + yy * 180.0)) * math.tau) * 0.5 + np.sin(((xx * 90.0 - yy * 90.0)) * math.tau) * 0.25
    poplin = np.sin(xx * 240.0 * math.tau) * 0.5 + np.sin(yy * 240.0 * math.tau) * 0.5
    stitch_seam = np.exp(-(((yy - 0.67) / 0.008) ** 2)) * (np.sin(xx * 95.0 * math.tau) > 0.1).astype(np.float32)
    f_macro = fbm_grid([(10, 0.60), (24, 0.40)])

    j_r = 0.145 + f_macro * 0.025 + twill * 0.012 + stitch_seam * 0.04
    j_g = 0.162 + f_macro * 0.026 + twill * 0.012 + stitch_seam * 0.04
    j_b = 0.175 + f_macro * 0.028 + twill * 0.012 + stitch_seam * 0.04

    s_r = 0.62 + f_macro * 0.03 + poplin * 0.010
    s_g = 0.64 + f_macro * 0.03 + poplin * 0.010
    s_b = 0.62 + f_macro * 0.03 + poplin * 0.010

    scol = np.stack([
        j_r * (1.0 - cuff_split) + s_r * cuff_split,
        j_g * (1.0 - cuff_split) + s_g * cuff_split,
        j_b * (1.0 - cuff_split) + s_b * cuff_split,
    ], axis=-1)
    save_pair("MinhSleeve_Color", np.clip(scol, 0.0, 1.0))

    h_cloth = twill * 0.22 * (1.0 - cuff_split) + poplin * 0.14 * cuff_split + stitch_seam * 0.35 + f_macro * 0.28
    save_pair("MinhSleeve_Normal", height_to_normal(h_cloth, 1.9))

    s_ao = np.clip(0.84 - stitch_seam * 0.22 - np.exp(-(((yy - 0.72) / 0.025) ** 2)) * 0.26, 0.45, 1.0)
    s_sm = np.clip(0.24 * (1.0 - cuff_split) + 0.18 * cuff_split + twill * 0.04, 0.10, 0.38)
    save_pair("MinhSleeve_Mask", np.stack([np.zeros_like(s_ao), s_ao, np.zeros_like(s_ao), s_sm], axis=-1), mode="RGBA")
    print("[TEXTURE] Generated MinhHandSkin_* & MinhSleeve_* (1024x1024, AR03 100% original)")


def build_all_blender_assets() -> None:
    import bmesh
    import bpy
    from mathutils import Euler, Matrix, Vector

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    FBX_DIR.mkdir(parents=True, exist_ok=True)

    def make_mat(name: str, rgba: tuple[float, float, float, float], metallic: float = 0.0, roughness: float = 0.5):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = rgba
            bsdf.inputs["Metallic"].default_value = metallic
            bsdf.inputs["Roughness"].default_value = roughness
        return m

    def export_fbx(objs: list, active_obj, blend_name: str, fbx_name: str, has_armature: bool = False) -> None:
        bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_DIR / blend_name))
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = active_obj
        bpy.ops.export_scene.fbx(
            filepath=str(FBX_DIR / fbx_name),
            use_selection=True,
            apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS",
            axis_forward="-Z",
            axis_up="Y",
            object_types={"ARMATURE", "MESH"} if has_armature else {"MESH"},
            use_mesh_modifiers=True,
            mesh_smooth_type="FACE",
            use_tspace=True,
            add_leaf_bones=False,
            bake_anim=False,
        )

    # =========================================================================
    # 1) CTCC_CHR_MinhHand_FP.fbx — 20-Bone Sculpted Vietnamese Male Right Hand
    # =========================================================================
    # Coordinate convention (remember Unity FBX import negates Blender X!):
    #   Blender (x, y, z) -> Unity (-x, z, y)
    #   So in Blender:
    #     Origin (0,0,0) = Wrist joint center
    #     +Y = fingers extending forward (+Z in Unity)
    #     +Z = dorsal / back of hand (+Y UP in Unity)
    #     -Z = palmar / underside (-Y DOWN in Unity)
    #     +X = Thumb / radial side (becomes -X LEFT in Unity -> anatomically exact RIGHT hand!)
    #     -X = Pinky / ulnar side (becomes +X RIGHT in Unity!)
    bpy.ops.wm.read_factory_settings(use_empty=True)

    mat_skin = make_mat("MinhHandSkin", (0.72, 0.56, 0.44, 1.0), 0.0, 0.58)
    mat_sleeve = make_mat("MinhSleeve", (0.15, 0.165, 0.18, 1.0), 0.0, 0.78)

    # Armature setup
    arm_data = bpy.data.armatures.new("MinhHandArmature")
    arm_obj = bpy.data.objects.new("MinhHandArmature", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    bones_spec: list[tuple[str, str | None, tuple[float, float, float], tuple[float, float, float]]] = [
        ("Minh_Forearm", None, (0.000, -0.220, -0.008), (0.000, 0.000, 0.000)),
        ("Minh_Hand", "Minh_Forearm", (0.000, 0.000, 0.000), (0.000, 0.088, 0.000)),
        # Thumb (+X side in Blender -> -X LEFT side in Unity!)
        ("Minh_Thumb1", "Minh_Hand", (0.026, 0.018, -0.009), (0.048, 0.048, -0.013)),
        ("Minh_Thumb2", "Minh_Thumb1", (0.048, 0.048, -0.013), (0.062, 0.076, -0.015)),
        ("Minh_Thumb3", "Minh_Thumb2", (0.062, 0.076, -0.015), (0.070, 0.100, -0.015)),
        # Index (+0.031)
        ("Minh_Index1", "Minh_Hand", (0.031, 0.086, 0.001), (0.032, 0.125, 0.000)),
        ("Minh_Index2", "Minh_Index1", (0.032, 0.125, 0.000), (0.032, 0.152, -0.001)),
        ("Minh_Index3", "Minh_Index2", (0.032, 0.152, -0.001), (0.032, 0.174, -0.002)),
        # Middle (+0.009)
        ("Minh_Middle1", "Minh_Hand", (0.009, 0.090, 0.003), (0.009, 0.133, 0.002)),
        ("Minh_Middle2", "Minh_Middle1", (0.009, 0.133, 0.002), (0.009, 0.163, 0.000)),
        ("Minh_Middle3", "Minh_Middle2", (0.009, 0.163, 0.000), (0.009, 0.186, -0.001)),
        # Ring (-0.013)
        ("Minh_Ring1", "Minh_Hand", (-0.013, 0.086, 0.001), (-0.014, 0.125, 0.000)),
        ("Minh_Ring2", "Minh_Ring1", (-0.014, 0.125, 0.000), (-0.014, 0.153, -0.001)),
        ("Minh_Ring3", "Minh_Ring2", (-0.014, 0.153, -0.001), (-0.014, 0.174, -0.002)),
        # Pinky (-0.033)
        ("Minh_Pinky1", "Minh_Hand", (-0.033, 0.078, -0.002), (-0.035, 0.109, -0.003)),
        ("Minh_Pinky2", "Minh_Pinky1", (-0.035, 0.109, -0.003), (-0.036, 0.130, -0.004)),
        ("Minh_Pinky3", "Minh_Pinky2", (-0.036, 0.130, -0.004), (-0.036, 0.148, -0.004)),
        # Helper attachment sockets (parented to hand for crisp tool alignment)
        ("Minh_PenSocket", "Minh_Hand", (0.036, 0.118, -0.032), (0.018, 0.068, 0.022)),
        ("Minh_StampSocket", "Minh_Hand", (0.016, 0.108, -0.026), (0.016, 0.108, 0.026)),
    ]

    eb_map = {}
    for bname, pname, head, tail in bones_spec:
        eb = arm_data.edit_bones.new(bname)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        eb.roll = 0.0
        if pname:
            eb.parent = eb_map[pname]
            eb.use_connect = (eb.head - eb.parent.tail).length < 0.002
        eb_map[bname] = eb

    bpy.ops.object.mode_set(mode="OBJECT")

    # Build sculpted mesh with clean UV coordinates and per-vertex exact bone-group assignments
    mesh = bpy.data.meshes.new("MinhHand_FP_Mesh")
    hand_obj = bpy.data.objects.new("MinhHand_FP", mesh)
    bpy.context.collection.objects.link(hand_obj)
    hand_obj.data.materials.append(mat_skin)
    hand_obj.data.materials.append(mat_sleeve)

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    vert_weights: list[list[tuple[str, float]]] = []

    def add_vert(co: Vector, weights: list[tuple[str, float]]):
        v = bm.verts.new(co)
        vert_weights.append(weights)
        return v

    def add_lofted_tube(
        sections: list[tuple[Vector, float, float, float, float, list[tuple[str, float]], float]],
        segs: int,
        mat_idx: int,
        cap_start: bool = False,
        cap_end: bool = True,
        dorsal_ridge: float = 0.0,
        nail_end: bool = False,
    ) -> None:
        """sections: (center, rx, rz_top, rz_bot, v_uv, weights, shift_x)"""
        rings = []
        n = len(sections)
        for i, (center, rx, rzt, rzb, v_uv, wts, sx) in enumerate(sections):
            if i == 0:
                tang = (sections[1][0] - center).normalized()
            elif i == n - 1:
                tang = (center - sections[i - 1][0]).normalized()
            else:
                tang = (sections[i + 1][0] - sections[i - 1][0]).normalized()
            ref_up = Vector((0.0, 0.0, 1.0))
            if abs(tang.dot(ref_up)) > 0.95:
                ref_up = Vector((0.0, 1.0, 0.0))
            side = tang.cross(ref_up).normalized()
            up = side.cross(tang).normalized()
            if up.z < 0.0:
                up = -up
                side = -side

            ring = []
            for s in range(segs):
                th = (s / float(segs)) * math.tau
                ct, st = math.cos(th), math.sin(th)
                rz = rzt if st >= 0.0 else rzb
                # Subtle organic squaring on palm/dorsum + slight dorsal tendon ridges
                r_mod = 1.0
                if dorsal_ridge > 0.0 and st > 0.25:
                    r_mod += dorsal_ridge * math.sin(ct * 3.0 * math.pi) * (st ** 1.5)
                # Subtle flat fingernail plate on top of distal phalanx
                z_val = st * rz * r_mod
                if nail_end and i >= n - 2 and st > 0.55:
                    z_val = rz * (0.55 + (st - 0.55) * 0.65)
                p = center + side * (ct * rx + sx) + up * z_val
                ring.append(add_vert(p, wts))
            rings.append((ring, v_uv))

        for i in range(n - 1):
            r0, v0 = rings[i]
            r1, v1 = rings[i + 1]
            for s in range(segs):
                sn = (s + 1) % segs
                u0 = s / float(segs)
                u1 = (s + 1) / float(segs)
                f = bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = mat_idx
                f.smooth = True
                # Map dorsal distal tip faces into fingernail UV band [0.82..0.98]
                is_nail = nail_end and i == n - 2 and (0.12 <= u0 <= 0.38)
                vv0 = 0.83 if is_nail else v0
                vv1 = 0.97 if is_nail else v1
                for lp, uv in zip(f.loops, ((u0, vv0), (u1, vv0), (u1, vv1), (u0, vv1))):
                    lp[uv_layer].uv = uv

        if cap_start:
            r0, v0 = rings[0]
            tang = (sections[0][0] - sections[1][0]).normalized()
            cv = add_vert(sections[0][0] + tang * (sections[0][1] * 0.45), sections[0][5])
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((cv, r0[sn], r0[s]))
                f.material_index = mat_idx
                f.smooth = True
                for lp in f.loops:
                    lp[uv_layer].uv = (0.5, v0)
        if cap_end:
            rn, vn = rings[-1]
            tang = (sections[-1][0] - sections[-2][0]).normalized()
            cv = add_vert(sections[-1][0] + tang * (sections[-1][1] * 0.62), sections[-1][5])
            for s in range(segs):
                sn = (s + 1) % segs
                f = bm.faces.new((cv, rn[s], rn[sn]))
                f.material_index = mat_idx
                f.smooth = True
                for lp in f.loops:
                    lp[uv_layer].uv = (0.5, vn)

    # A) Forearm Jacket Sleeve + Folded Pale-Gray Shirt Under-Cuff (Material 1 = MinhSleeve)
    sleeve_sections = [
        (Vector((0.000, -0.240, -0.010)), 0.052, 0.046, 0.044, 0.02, [("Minh_Forearm", 1.0)], 0.0),
        (Vector((0.000, -0.170, -0.008)), 0.048, 0.042, 0.040, 0.24, [("Minh_Forearm", 1.0)], 0.0),
        (Vector((0.000, -0.105, -0.005)), 0.045, 0.039, 0.037, 0.46, [("Minh_Forearm", 0.95), ("Minh_Hand", 0.05)], 0.0),
        (Vector((0.000, -0.056, -0.003)), 0.044, 0.037, 0.035, 0.65, [("Minh_Forearm", 0.90), ("Minh_Hand", 0.10)], 0.0),
        # Thick turned jacket cuff lip stepping inward to shirt under-cuff
        (Vector((0.000, -0.052, -0.003)), 0.037, 0.030, 0.029, 0.71, [("Minh_Forearm", 0.88), ("Minh_Hand", 0.12)], 0.0),
        # Crisp folded pale-gray shirt under-cuff peeking 1.6cm toward wrist!
        (Vector((0.000, -0.035, -0.002)), 0.036, 0.028, 0.027, 0.86, [("Minh_Forearm", 0.82), ("Minh_Hand", 0.18)], 0.0),
        (Vector((0.000, -0.033, -0.002)), 0.031, 0.023, 0.022, 0.96, [("Minh_Forearm", 0.78), ("Minh_Hand", 0.22)], 0.0),
    ]
    add_lofted_tube(sleeve_sections, segs=20, mat_idx=1, cap_start=True, cap_end=False)

    # B) Anatomical Bare Wrist + Sculpted Palm (Material 0 = MinhHandSkin)
    # Cross-sections progress smoothly from oval wrist -> widened palmar arch + thenar mound -> knuckle bridge
    palm_sections = [
        (Vector((0.000, -0.044, -0.002)), 0.030, 0.021, 0.021, 0.02, [("Minh_Forearm", 0.85), ("Minh_Hand", 0.15)], 0.000),
        (Vector((0.000, -0.016, -0.001)), 0.031, 0.020, 0.020, 0.10, [("Minh_Forearm", 0.55), ("Minh_Hand", 0.45)], 0.000),
        (Vector((0.001, 0.006, 0.000)), 0.036, 0.018, 0.022, 0.18, [("Minh_Forearm", 0.20), ("Minh_Hand", 0.80)], 0.001),
        (Vector((0.003, 0.028, -0.001)), 0.044, 0.017, 0.024, 0.27, [("Minh_Hand", 1.0)], 0.003),
        (Vector((0.002, 0.052, 0.000)), 0.046, 0.016, 0.021, 0.36, [("Minh_Hand", 1.0)], 0.002),
        (Vector((0.000, 0.074, 0.001)), 0.044, 0.015, 0.017, 0.44, [("Minh_Hand", 1.0)], 0.000),
        (Vector((-0.001, 0.089, 0.000)), 0.041, 0.013, 0.013, 0.49, [("Minh_Hand", 1.0)], -0.001),
    ]
    add_lofted_tube(palm_sections, segs=22, mat_idx=0, cap_start=False, cap_end=True, dorsal_ridge=0.065)

    # Fleshy Thenar Eminence (thumb muscle ball on palmar +X side) blended smoothly with Thumb1 + Hand!
    thenar_sections = [
        (Vector((0.018, 0.008, -0.011)), 0.014, 0.011, 0.012, 0.16, [("Minh_Hand", 0.78), ("Minh_Thumb1", 0.22)], 0.0),
        (Vector((0.028, 0.024, -0.013)), 0.018, 0.013, 0.015, 0.24, [("Minh_Hand", 0.45), ("Minh_Thumb1", 0.55)], 0.0),
        (Vector((0.036, 0.040, -0.013)), 0.016, 0.012, 0.013, 0.32, [("Minh_Hand", 0.20), ("Minh_Thumb1", 0.80)], 0.0),
    ]
    add_lofted_tube(thenar_sections, segs=12, mat_idx=0, cap_start=True, cap_end=True)

    # C) 5 Articulated Sculpted Fingers with organic knuckle pads & dorsal nail beds!
    def build_finger(
        prefix: str,
        p0: Vector, p1: Vector, p2: Vector, p3: Vector,
        r0: float, r1: float, r2: float, r3: float,
        segs: int = 14,
    ) -> None:
        b1, b2, b3 = f"{prefix}1", f"{prefix}2", f"{prefix}3"
        # Root embedded slightly inside palm for seamless knuckle crease
        dir01 = (p1 - p0).normalized()
        p_root = p0 - dir01 * 0.010
        m01 = p0.lerp(p1, 0.50)
        m12 = p1.lerp(p2, 0.50)
        m23 = p2.lerp(p3, 0.52)

        secs = [
            (p_root, r0 * 1.12, r0 * 1.05, r0 * 1.05, 0.46, [("Minh_Hand", 0.82), (b1, 0.18)], 0.0),
            (p0, r0 * 1.04, r0 * 0.98, r0 * 1.02, 0.50, [("Minh_Hand", 0.38), (b1, 0.62)], 0.0),
            (m01, r0 * 0.94, r0 * 0.90, r0 * 0.96, 0.56, [(b1, 1.0)], 0.0),
            # PIP knuckle slight bulge
            (p1, r1 * 1.02, r1 * 0.98, r1 * 0.98, 0.62, [(b1, 0.50), (b2, 0.50)], 0.0),
            (m12, r1 * 0.92, r1 * 0.88, r1 * 0.94, 0.67, [(b2, 1.0)], 0.0),
            # DIP knuckle slight bulge
            (p2, r2 * 0.98, r2 * 0.94, r2 * 0.96, 0.72, [(b2, 0.50), (b3, 0.50)], 0.0),
            (m23, r2 * 0.90, r2 * 0.84, r2 * 0.96, 0.76, [(b3, 1.0)], 0.0),
            (p3, r3 * 0.76, r3 * 0.68, r3 * 0.82, 0.79, [(b3, 1.0)], 0.0),
        ]
        add_lofted_tube(secs, segs=segs, mat_idx=0, cap_start=True, cap_end=True, nail_end=True)

    # Thumb (slightly thicker phalanges)
    build_finger(
        "Minh_Thumb",
        Vector((0.026, 0.018, -0.009)),
        Vector((0.048, 0.048, -0.013)),
        Vector((0.062, 0.076, -0.015)),
        Vector((0.070, 0.100, -0.015)),
        0.0132, 0.0112, 0.0100, 0.0092, segs=14,
    )
    # Index
    build_finger(
        "Minh_Index",
        Vector((0.031, 0.086, 0.001)),
        Vector((0.032, 0.125, 0.000)),
        Vector((0.032, 0.152, -0.001)),
        Vector((0.032, 0.174, -0.002)),
        0.0102, 0.0090, 0.0080, 0.0072, segs=14,
    )
    # Middle
    build_finger(
        "Minh_Middle",
        Vector((0.009, 0.090, 0.003)),
        Vector((0.009, 0.133, 0.002)),
        Vector((0.009, 0.163, 0.000)),
        Vector((0.009, 0.186, -0.001)),
        0.0106, 0.0094, 0.0084, 0.0075, segs=14,
    )
    # Ring
    build_finger(
        "Minh_Ring",
        Vector((-0.013, 0.086, 0.001)),
        Vector((-0.014, 0.125, 0.000)),
        Vector((-0.014, 0.153, -0.001)),
        Vector((-0.014, 0.174, -0.002)),
        0.0098, 0.0086, 0.0076, 0.0068, segs=14,
    )
    # Pinky
    build_finger(
        "Minh_Pinky",
        Vector((-0.033, 0.078, -0.002)),
        Vector((-0.035, 0.109, -0.003)),
        Vector((-0.036, 0.130, -0.004)),
        Vector((-0.036, 0.148, -0.004)),
        0.0086, 0.0075, 0.0066, 0.0059, segs=12,
    )

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.verts.ensure_lookup_table()
    # Map vertex index -> bone weights BEFORE to_mesh
    idx_weights = {v.index: vert_weights[v.index] for v in bm.verts if v.index < len(vert_weights)}
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    vg_map = {bname: hand_obj.vertex_groups.new(name=bname) for bname, *_ in bones_spec}
    for vidx, wlist in idx_weights.items():
        tot = sum(w for _, w in wlist)
        if tot <= 1e-6:
            vg_map["Minh_Hand"].add([vidx], 1.0, "REPLACE")
        else:
            for bn, w in wlist:
                vg_map[bn].add([vidx], w / tot, "REPLACE")

    hand_obj.parent = arm_obj
    arm_mod = hand_obj.modifiers.new(name="Armature", type="ARMATURE")
    arm_mod.object = arm_obj

    export_fbx([arm_obj, hand_obj], arm_obj, "CTCC_CHR_MinhHand_FP.blend", "CTCC_CHR_MinhHand_FP.fbx", has_armature=True)
    print(f"[BLENDER] Exported CTCC_CHR_MinhHand_FP.fbx ({len(mesh.polygons)} tris, {len(bones_spec)} bones)")

    # =========================================================================
    # 2) CTCC_PROP_BallpointPen.fbx — 2005 Vietnamese Hospital Ballpoint Pen
    # =========================================================================
    # Origin (0,0,0) = exact steel ballpoint nib tip; barrel extends along Blender +Y -> Unity +Z (0..0.142m)!
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_barrel = make_mat("PenBarrel", (0.075, 0.125, 0.220, 1.0), 0.04, 0.28)
    m_brass = make_mat("PenBrass", (0.76, 0.62, 0.36, 1.0), 0.88, 0.24)
    m_steel = make_mat("PenSteelTip", (0.78, 0.80, 0.82, 1.0), 0.94, 0.20)

    pen_mesh = bpy.data.meshes.new("CTCC_PROP_BallpointPen_Mesh")
    pen_obj = bpy.data.objects.new("CTCC_PROP_BallpointPen", pen_mesh)
    bpy.context.collection.objects.link(pen_obj)
    for m in (m_barrel, m_brass, m_steel):
        pen_obj.data.materials.append(m)

    pbm = bmesh.new()
    puv = pbm.loops.layers.uv.new("UVMap")

    def add_lathe_y(profile: list[tuple[float, float, int]], segs: int = 16) -> None:
        """profile: (y_pos, radius, mat_idx_of_segment_starting_here)"""
        rings = []
        for y, r, _ in profile:
            ring = []
            for s in range(segs):
                th = (s / float(segs)) * math.tau
                ring.append(pbm.verts.new(Vector((math.cos(th) * r, y, math.sin(th) * r))))
            rings.append((ring, y))
        for i in range(len(profile) - 1):
            r0, y0 = rings[i]
            r1, y1 = rings[i + 1]
            midx = profile[i][2]
            for s in range(segs):
                sn = (s + 1) % segs
                f = pbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                f.material_index = midx
                f.smooth = True
                for lp, uv in zip(f.loops, ((s / segs, y0 * 7.0), ((s + 1) / segs, y0 * 7.0), ((s + 1) / segs, y1 * 7.0), (s / segs, y1 * 7.0))):
                    lp[puv].uv = uv
        # Cap ends
        for idx_end, flip in ((0, True), (-1, False)):
            r, y = rings[idx_end]
            cv = pbm.verts.new(Vector((0.0, y, 0.0)))
            for s in range(segs):
                sn = (s + 1) % segs
                f = pbm.faces.new((cv, r[sn], r[s]) if flip else (cv, r[s], r[sn]))
                f.material_index = profile[idx_end][2]
                f.smooth = True

    pen_profile = [
        # Ballpoint tip + steel writing nib (0..10 mm)
        (0.0000, 0.00055, 2),
        (0.0012, 0.00090, 2),
        (0.0065, 0.00125, 2),
        (0.0095, 0.00150, 2),
        # Tapered brass nose ferrule cone (9.5..26 mm)
        (0.0098, 0.00165, 1),
        (0.0235, 0.00415, 1),
        (0.0260, 0.00440, 1),
        # Contoured navy resin finger-grip with tactile micro-ribs (26..56 mm)
        (0.0264, 0.00445, 0),
        (0.0320, 0.00462, 0),
        (0.0335, 0.00438, 0),
        (0.0355, 0.00465, 0),
        (0.0370, 0.00440, 0),
        (0.0390, 0.00466, 0),
        (0.0405, 0.00442, 0),
        (0.0425, 0.00465, 0),
        (0.0560, 0.00460, 0),
        # Brass mid-ring collar (56..60 mm)
        (0.0564, 0.00478, 1),
        (0.0600, 0.00478, 1),
        # Main resin barrel (60..130 mm)
        (0.0604, 0.00458, 0),
        (0.1280, 0.00432, 0),
        # Brass clip collar + rear click plunger (128..142 mm)
        (0.1284, 0.00450, 1),
        (0.1340, 0.00435, 1),
        (0.1345, 0.00290, 2),
        (0.1415, 0.00275, 2),
        (0.1422, 0.00210, 2),
    ]
    add_lathe_y(pen_profile, segs=16)

    # Stamped brass pocket clip along +Z side of upper barrel (y=0.084..0.133)
    clip_pts = [
        (0.132, 0.0044, 0.0020),
        (0.131, 0.0066, 0.0019),
        (0.124, 0.0068, 0.0018),
        (0.092, 0.0062, 0.0014),
        (0.084, 0.0052, 0.0013),
        (0.082, 0.0059, 0.0011),
    ]
    c_rings = []
    for cy, cz, cw in clip_pts:
        t = 0.00075
        ring = [
            pbm.verts.new(Vector((-cw, cy, cz - t))),
            pbm.verts.new(Vector((cw, cy, cz - t))),
            pbm.verts.new(Vector((cw, cy, cz + t))),
            pbm.verts.new(Vector((-cw, cy, cz + t))),
        ]
        c_rings.append(ring)
    for i in range(len(c_rings) - 1):
        a, b = c_rings[i], c_rings[i + 1]
        for k in range(4):
            kn = (k + 1) % 4
            f = pbm.faces.new((a[k], a[kn], b[kn], b[k]))
            f.material_index = 1
            f.smooth = False
    pbm.faces.new(c_rings[0][::-1]).material_index = 1
    pbm.faces.new(c_rings[-1]).material_index = 1

    bmesh.ops.recalc_face_normals(pbm, faces=pbm.faces[:])
    bmesh.ops.triangulate(pbm, faces=pbm.faces[:])
    pbm.to_mesh(pen_mesh)
    pbm.free()
    pen_mesh.update()

    export_fbx([pen_obj], pen_obj, "CTCC_PROP_BallpointPen.blend", "CTCC_PROP_BallpointPen.fbx", has_armature=False)
    print(f"[BLENDER] Exported CTCC_PROP_BallpointPen.fbx ({len(pen_mesh.polygons)} tris)")

    # =========================================================================
    # 3) CTCC_PROP_RubberStamp.fbx — Vintage Hospital Turned-Wood Rubber Stamp
    # =========================================================================
    # Origin (0,0,0) = center of bottom red-inked rubber pad; handle rises along Blender +Z -> Unity +Y (0..0.088m)!
    bpy.ops.wm.read_factory_settings(use_empty=True)
    m_wood = make_mat("StampWood", (0.28, 0.14, 0.075, 1.0), 0.0, 0.34)
    m_sbrass = make_mat("StampBrass", (0.72, 0.56, 0.30, 1.0), 0.86, 0.28)
    m_rubber = make_mat("StampRubber", (0.44, 0.085, 0.080, 1.0), 0.0, 0.52)

    st_mesh = bpy.data.meshes.new("CTCC_PROP_RubberStamp_Mesh")
    st_obj = bpy.data.objects.new("CTCC_PROP_RubberStamp", st_mesh)
    bpy.context.collection.objects.link(st_obj)
    for m in (m_wood, m_sbrass, m_rubber):
        st_obj.data.materials.append(m)

    sbm = bmesh.new()
    suv = sbm.loops.layers.uv.new("UVMap")

    def add_box_part(sx: float, sy: float, z0: float, z1: float, bevel: float, mat_idx: int) -> None:
        ret = bmesh.ops.create_cube(sbm, size=1.0)
        verts = ret["verts"]
        for v in verts:
            v.co.x *= sx
            v.co.y *= sy
            v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
        faces = list({f for v in verts for f in v.link_faces})
        edges = list({e for f in faces for e in f.edges})
        if bevel > 0.0:
            bmesh.ops.bevel(sbm, geom=edges, offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
        for f in sbm.faces:
            if all(v.co.z >= z0 - 1e-4 and v.co.z <= z1 + 1e-4 for v in f.verts):
                f.material_index = mat_idx
                f.smooth = False

    # Red-inked vulcanized rubber die pad (z=0.000..0.0055m)
    add_box_part(0.048, 0.024, 0.000, 0.0055, 0.0009, 2)
    # Beveled hardwood rectangular block mount (z=0.0055..0.018m)
    add_box_part(0.052, 0.028, 0.0055, 0.0185, 0.0022, 0)

    # Lathe-turned brass collar + hardwood handle knob along +Z (z=0.018..0.088m)
    handle_profile = [
        (0.0180, 0.0108, 1),
        (0.0225, 0.0102, 1),
        (0.0240, 0.0085, 1),
        (0.0250, 0.0080, 0),
        (0.0360, 0.0068, 0),
        (0.0480, 0.0082, 0),
        (0.0600, 0.0132, 0),
        (0.0720, 0.0156, 0),
        (0.0805, 0.0144, 0),
        (0.0858, 0.0102, 0),
        (0.0880, 0.0045, 0),
    ]
    segs = 18
    hrings = []
    for hz, hr, _ in handle_profile:
        ring = []
        for s in range(segs):
            th = (s / float(segs)) * math.tau
            ring.append(sbm.verts.new(Vector((math.cos(th) * hr, math.sin(th) * hr, hz))))
        hrings.append((ring, hz))
    for i in range(len(handle_profile) - 1):
        r0, z0 = hrings[i]
        r1, z1 = hrings[i + 1]
        midx = handle_profile[i][2]
        for s in range(segs):
            sn = (s + 1) % segs
            f = sbm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            f.material_index = midx
            f.smooth = True
    # Cap top of knob
    r_top, z_top = hrings[-1]
    cv_top = sbm.verts.new(Vector((0.0, 0.0, z_top + 0.0012)))
    for s in range(segs):
        sn = (s + 1) % segs
        f = sbm.faces.new((cv_top, r_top[s], r_top[sn]))
        f.material_index = 0
        f.smooth = True

    # Simple planar UV mapping for wood/rubber micro-detail
    for f in sbm.faces:
        for lp in f.loops:
            co = lp.vert.co
            lp[suv].uv = (co.x * 14.0 + 0.5, co.z * 11.0 + co.y * 8.0)

    bmesh.ops.recalc_face_normals(sbm, faces=sbm.faces[:])
    bmesh.ops.triangulate(sbm, faces=sbm.faces[:])
    sbm.to_mesh(st_mesh)
    sbm.free()
    st_mesh.update()

    export_fbx([st_obj], st_obj, "CTCC_PROP_RubberStamp.blend", "CTCC_PROP_RubberStamp.fbx", has_armature=False)
    print(f"[BLENDER] Exported CTCC_PROP_RubberStamp.fbx ({len(st_mesh.polygons)} tris)")


if __name__ == "__main__":
    if "--textures-only" in sys.argv:
        generate_textures()
    else:
        try:
            import bpy  # noqa: F401
            build_all_blender_assets()
        except ImportError:
            generate_textures()
