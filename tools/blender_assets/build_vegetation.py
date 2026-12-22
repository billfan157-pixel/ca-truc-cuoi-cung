"""AAA 3D Tropical Vietnamese Hospital Flora & Overgrowth Kit (DEC-WORLD-20 · P1-5) built in Blender 4.5.

Produces 6 lush, high-silhouette botanical exterior assets into Prototype/Assets/CTCC/Art/Meshes/:
  1. CTCC_ENV_CourtyardTree_A  - Tall 5.2m Vietnamese cay bang / xa cu w/ fluted buttress roots, 3-tier boughs,
                                 4-quadrant 3D arched compound frond domes & clinging trunk vines (~9k tris LOD0)
  2. CTCC_ENV_CourtyardTree_B  - Medium 4.2m gnarled monsoon courtyard tree w/ asymmetric crown (~7.5k tris LOD0)
  3. CTCC_ENV_ArecaPalmCluster - 5-cane ringed Vietnamese cau canh palm clump + 18 gracefully arched pinnate fronds
  4. CTCC_ENV_FacadeVineDrape  - 2.2m wide x 2.6m cascading architectural trau ba / than lan vine curtain (X=0, +X)
  5. CTCC_ENV_WallMossClump    - 1.4m contoured 3D velvety bryophyte damp moss cushion + feathery fringe skirts
  6. CTCC_ENV_TropicalFernClump- 16-frond radial tropical monsoon sword-fern cluster w/ fiddlehead shoots
"""
from __future__ import annotations

import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C


def add_tapered_branch(bm, points, radii, segs=10, flute_amp=0.0, flute_freq=5):
    """Add a curved organic tapered branch tube with optional buttress fluting directly into a bmesh."""
    rings = []
    for idx, (pt, rad) in enumerate(zip(points, radii)):
        p = Vector(pt)
        if idx == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif idx == len(points) - 1:
            tangent = (p - Vector(points[idx - 1])).normalized()
        else:
            tangent = (Vector(points[idx + 1]) - Vector(points[idx - 1])).normalized()
        up = Vector((0, 0, 1)) if abs(tangent.z) < 0.92 else Vector((1, 0, 0))
        side = tangent.cross(up).normalized()
        binorm = side.cross(tangent).normalized()
        t_height = idx / max(len(points) - 1, 1)
        flute_fade = max(0.0, 1.0 - t_height * 1.45)
        ring = []
        for k in range(segs):
            a = math.tau * k / segs
            r_local = rad * (1.0 + flute_amp * flute_fade * math.cos(a * flute_freq))
            offset = (side * math.cos(a) + binorm * math.sin(a)) * r_local
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)
    for r_i in range(len(rings) - 1):
        r0, r1 = rings[r_i], rings[r_i + 1]
        for k in range(segs):
            nk = (k + 1) % segs
            bm.faces.new((r0[k], r0[nk], r1[nk], r1[k]))
    tip_c = bm.verts.new(Vector(points[-1]))
    for k in range(segs):
        bm.faces.new((rings[-1][k], rings[-1][(k + 1) % segs], tip_c))


def add_arched_card(bm, uv_layer, origin, direction, up_hint, width, length,
                    droop=0.16, cup=0.10, nx=3, ny=3, uv_rect=(0.01, 0.01, 0.49, 0.49)):
    """Add a curved 3D arched & transversely cupped foliage card mapped cleanly to uv_rect=(u0,v0,u1,v1)."""
    d = direction.normalized()
    right = d.cross(up_hint)
    if right.length < 1e-4:
        right = d.cross(Vector((1, 0, 0)))
    right.normalize()
    real_up = right.cross(d).normalized()

    u0, v0, u1, v1 = uv_rect
    grid = []
    for j in range(ny + 1):
        tv = j / float(ny)
        row = []
        for i in range(nx + 1):
            tu = i / float(nx)
            lx = (tu - 0.5) * width
            # Gentle transverse cupping + natural parabolic frond arch & tip droop
            arch_z = math.sin(tv * math.pi) * (length * 0.14) - (tv * tv) * (length * droop)
            cup_z = -abs(tu - 0.5) * 2.0 * (width * cup) * (0.4 + 0.6 * tv)
            p = origin + d * (tv * length) + right * lx + real_up * (arch_z + cup_z)
            row.append(bm.verts.new(p))
        grid.append(row)

    for j in range(ny):
        for i in range(nx):
            f = bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
            f.smooth = True
            uvs = [
                (u0 + (u1 - u0) * (i / float(nx)),       v0 + (v1 - v0) * (j / float(ny))),
                (u0 + (u1 - u0) * ((i + 1) / float(nx)), v0 + (v1 - v0) * (j / float(ny))),
                (u0 + (u1 - u0) * ((i + 1) / float(nx)), v0 + (v1 - v0) * ((j + 1) / float(ny))),
                (u0 + (u1 - u0) * (i / float(nx)),       v0 + (v1 - v0) * ((j + 1) / float(ny))),
            ]
            for loop, uv in zip(f.loops, uvs):
                loop[uv_layer].uv = uv


def add_leaf_dome_cluster(bm, uv_layer, origin, direction, size, rng):
    """Add a volumetric 3-card interlocking botanical bough dome sampling the 2x2 TropicalLeaf atlas."""
    d = direction.normalized()
    up = Vector((0, 0, 1)) if abs(d.z) < 0.90 else Vector((1, 0, 0))
    right = d.cross(up).normalized()
    real_up = right.cross(d).normalized()

    quads = [
        (0.01, 0.01, 0.49, 0.49),
        (0.51, 0.01, 0.99, 0.49),
        (0.01, 0.51, 0.49, 0.99),
        (0.51, 0.51, 0.99, 0.99),
    ]
    # 3 interlocking angled 3x3 arched cards create rich 3D silhouette from every camera angle (ground & upper floors!)
    rolls = (-0.52, 0.06, 0.58)
    pitches = (-0.18, 0.24, -0.10)
    for card_i in range(3):
        roll = rolls[card_i] + rng.uniform(-0.18, 0.18)
        pitch = pitches[card_i] + rng.uniform(-0.16, 0.16)
        yaw = (card_i - 1) * 0.36 + rng.uniform(-0.15, 0.15)
        rot = Matrix.Rotation(yaw, 3, real_up) @ Matrix.Rotation(roll, 3, d) @ Matrix.Rotation(pitch, 3, right)
        c_dir = (rot @ d).normalized()
        c_up = (rot @ real_up).normalized()
        uv_q = quads[rng.randrange(4)]
        add_arched_card(
            bm, uv_layer,
            origin - c_dir * (size * 0.10),
            c_dir, c_up,
            width=size * rng.uniform(0.76, 1.04),
            length=size * rng.uniform(0.92, 1.22),
            droop=rng.uniform(0.12, 0.24),
            cup=0.14, nx=2, ny=3, uv_rect=uv_q,
        )


def build_courtyard_tree(seed=701, height=5.1, spread=2.45):
    """Build an AAA 3D Vietnamese tropical courtyard tree (cay bang / xa cu) with fluted buttress roots,
    3-tier branching skeleton, dense 4-quadrant 3D leaf domes & clinging trunk ivy vines."""
    rng = random.Random(seed)
    bm_wood = bmesh.new()
    bm_leaf = bmesh.new()
    bm_vine = bmesh.new()
    uv_leaf = bm_leaf.loops.layers.uv.new("UVMap")
    uv_vine = bm_vine.loops.layers.uv.new("UVMap")

    # 1. Organic fluted main trunk with subtle tropical lean & root flare
    trunk_pts = []
    trunk_r = []
    steps = 10
    lean_x = rng.uniform(-0.22, 0.22)
    lean_y = rng.uniform(-0.22, 0.22)
    for i in range(steps):
        t = i / float(steps - 1)
        z = t * height * 0.62
        x = lean_x * t + math.sin(t * 3.4 + seed) * 0.10
        y = lean_y * t + math.cos(t * 2.8 + seed) * 0.10
        r = 0.26 * math.exp(-t * 3.2) + 0.155 * (1.0 - t * 0.48)
        trunk_pts.append((x, y, z))
        trunk_r.append(r)
    add_tapered_branch(bm_wood, trunk_pts, trunk_r, segs=14, flute_amp=0.16, flute_freq=6)

    # 6 sinuous buttress roots gripping the raised planter soil
    for k in range(6):
        a = k * math.tau / 6.0 + rng.uniform(-0.26, 0.26)
        reach = rng.uniform(0.46, 0.68)
        rpts = [
            (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.56),
            (math.cos(a) * reach * 0.45, math.sin(a) * reach * 0.45, 0.22),
            (math.cos(a) * reach * 0.80, math.sin(a) * reach * 0.80, 0.05),
            (math.cos(a) * reach, math.sin(a) * reach, -0.08),
        ]
        add_tapered_branch(bm_wood, rpts, [0.095, 0.068, 0.040, 0.018], segs=8)

    # Clinging tropical trunk vines spiraling up lower 2.2m of bark (true Southeast Asian monsoon atmosphere!)
    for v_i in range(2):
        va0 = v_i * math.pi + rng.uniform(-0.4, 0.4)
        v_pts = []
        v_rad = []
        for s in range(9):
            tv = s / 8.0
            vz = 0.22 + tv * height * 0.42
            ang = va0 + tv * 2.6 * (1 if v_i == 0 else -1)
            rr = 0.19 * (1.0 - tv * 0.28) + 0.025
            cx = lean_x * (vz / (height * 0.62)) + math.cos(ang) * rr
            cy = lean_y * (vz / (height * 0.62)) + math.sin(ang) * rr
            v_pts.append((cx, cy, vz))
            v_rad.append(0.014 * (1.0 - tv * 0.5))
            if s in (2, 4, 6):
                out_dir = Vector((math.cos(ang), math.sin(ang), -0.35)).normalized()
                add_arched_card(
                    bm_vine, uv_vine, Vector((cx, cy, vz)), out_dir, Vector((0, 0, 1)),
                    width=0.38, length=0.46, droop=0.32, cup=0.08, nx=2, ny=2, uv_rect=(0.05, 0.05, 0.95, 0.95),
                )
        add_tapered_branch(bm_wood, v_pts, v_rad, segs=6)

    # 2. Three-tier horizontally layered Cay Bang boughs + forked tertiary twigs + volumetric leaf domes
    crown_base = Vector(trunk_pts[-1])
    n_boughs = 9
    for b in range(n_boughs):
        tier = 0 if b < 4 else (1 if b < 7 else 2)
        az = b * 2.39996 + rng.uniform(-0.24, 0.24)
        start_z = height * (0.43 + tier * 0.12 + rng.uniform(-0.03, 0.04))
        t_tr = min(1.0, start_z / (height * 0.62))
        origin = Vector((lean_x * t_tr, lean_y * t_tr, start_z))
        b_len = spread * (1.12 if tier == 0 else (0.88 if tier == 1 else 0.62)) * rng.uniform(0.86, 1.14)
        elev = rng.uniform(0.22, 0.46) if tier == 0 else (rng.uniform(0.48, 0.72) if tier == 1 else rng.uniform(0.75, 1.05))
        dir_xy = Vector((math.cos(az), math.sin(az), 0))
        p1 = origin + dir_xy * (b_len * 0.38) + Vector((0, 0, b_len * math.sin(elev) * 0.50))
        p2 = origin + dir_xy * (b_len * 0.74) + Vector((0, 0, b_len * math.sin(elev) * 0.82 + rng.uniform(-0.08, 0.14)))
        p3 = origin + dir_xy * b_len + Vector((0, 0, b_len * math.sin(elev) * 0.96))
        add_tapered_branch(bm_wood, [origin, p1, p2, p3], [0.078, 0.052, 0.030, 0.013], segs=8)

        # Secondary forked branches & volumetric 3-card foliage domes
        for sub in range(4):
            t_s = 0.40 + sub * 0.19
            base_s = origin.lerp(p3, t_s)
            sub_az = az + (0.68 if sub % 2 == 0 else -0.68) + rng.uniform(-0.22, 0.22)
            sub_dir = Vector((math.cos(sub_az), math.sin(sub_az), rng.uniform(0.12, 0.58))).normalized()
            sub_len = b_len * rng.uniform(0.32, 0.52)
            tip_s = base_s + sub_dir * sub_len
            add_tapered_branch(bm_wood, [base_s, (base_s + tip_s) * 0.5 + Vector((0, 0, 0.08)), tip_s],
                               [0.024, 0.015, 0.006], segs=6)
            for lf in range(3):
                l_orig = base_s.lerp(tip_s, 0.42 + lf * 0.26) + Vector((rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12), rng.uniform(-0.06, 0.12)))
                l_dir = (sub_dir + Vector((rng.uniform(-0.45, 0.45), rng.uniform(-0.45, 0.45), rng.uniform(-0.15, 0.38)))).normalized()
                add_leaf_dome_cluster(bm_leaf, uv_leaf, l_orig, l_dir, rng.uniform(0.62, 0.94), rng)

        # Terminal bough crown fan
        for lf in range(3):
            l_dir = (dir_xy + Vector((rng.uniform(-0.45, 0.45), rng.uniform(-0.45, 0.45), rng.uniform(0.08, 0.48)))).normalized()
            add_leaf_dome_cluster(bm_leaf, uv_leaf, p3 + Vector((rng.uniform(-0.10, 0.10), rng.uniform(-0.10, 0.10), rng.uniform(-0.06, 0.12))),
                                  l_dir, rng.uniform(0.68, 0.98), rng)

    # Top central leader crown foliage dome
    for lf in range(7):
        a = lf * math.tau / 7.0
        l_orig = crown_base + Vector((math.cos(a) * 0.30, math.sin(a) * 0.30, height * 0.28 + rng.uniform(-0.14, 0.24)))
        l_dir = Vector((math.cos(a) * 0.82, math.sin(a) * 0.82, rng.uniform(0.24, 0.72))).normalized()
        add_leaf_dome_cluster(bm_leaf, uv_leaf, l_orig, l_dir, rng.uniform(0.72, 1.02), rng)

    bmesh.ops.recalc_face_normals(bm_wood, faces=bm_wood.faces)
    m_wood = bpy.data.meshes.new("TreeWood_mesh")
    bm_wood.to_mesh(m_wood)
    bm_wood.free()
    obj_wood = bpy.data.objects.new("TreeWood", m_wood)
    bpy.context.collection.objects.link(obj_wood)
    C.finalize_mesh(obj_wood, "TreeWood", "Bark", smooth_angle=55.0, uv_scale=0.65, apply_mods=False)

    m_leaf = bpy.data.meshes.new("TreeCanopy_mesh")
    bm_leaf.to_mesh(m_leaf)
    bm_leaf.free()
    obj_leaf = bpy.data.objects.new("TreeCanopy", m_leaf)
    bpy.context.collection.objects.link(obj_leaf)
    C.assign_mat(obj_leaf, "TropicalLeaf")
    for poly in m_leaf.polygons:
        poly.use_smooth = True

    m_vine = bpy.data.meshes.new("TreeVines_mesh")
    bm_vine.to_mesh(m_vine)
    bm_vine.free()
    obj_vine = bpy.data.objects.new("TreeVines", m_vine)
    bpy.context.collection.objects.link(obj_vine)
    C.assign_mat(obj_vine, "TropicalVine")
    for poly in m_vine.polygons:
        poly.use_smooth = True

    return [obj_wood, obj_leaf, obj_vine]


def build_areca_palm_cluster(seed=911):
    """Multi-stem Vietnamese courtyard Areca palm (cau canh, 3.1m tall) with ringed cane trunks,
    sheathing crownshafts & 18 gracefully arching pinnate feather fronds using TropicalPalm atlas (left half)."""
    rng = random.Random(seed)
    bm_cane = bmesh.new()
    bm_frond = bmesh.new()
    uv_frond = bm_frond.loops.layers.uv.new("UVMap")

    cane_specs = [
        (0.00,  0.00, 2.35, 0.048,  0.14,  0.08),
        (0.18,  0.12, 1.95, 0.042,  0.34,  0.22),
        (-0.17, 0.14, 1.72, 0.038, -0.32,  0.26),
        (0.14, -0.18, 1.52, 0.036,  0.26, -0.34),
        (-0.15,-0.14, 1.18, 0.032, -0.28, -0.24),
    ]
    for ci, (ox, oy, ch, r0, lx, ly) in enumerate(cane_specs):
        pts, rads = [], []
        for s in range(9):
            t = s / 8.0
            curve = t * t
            pts.append((ox + lx * curve, oy + ly * curve, t * ch))
            # Annular bamboo-like leaf-scar node ridges along palm cane
            ring_bump = 1.08 if (s % 2 == 1 and s < 7) else 1.0
            rads.append(r0 * (1.0 - t * 0.35) * ring_bump)
        add_tapered_branch(bm_cane, pts, rads, segs=10)

        crown = Vector(pts[-1])
        n_fronds = 5 if ci < 2 else 4
        for fi in range(n_fronds):
            az = fi * math.tau / n_fronds + ci * 0.9 + rng.uniform(-0.22, 0.22)
            elev = rng.uniform(0.32, 0.85)
            f_dir = Vector((math.cos(az) * math.cos(elev), math.sin(az) * math.cos(elev), math.sin(elev))).normalized()
            f_len = rng.uniform(1.18, 1.62) * (0.85 + 0.15 * (ch / 2.35))
            # 3D arched rachis stem following the frond centerline
            r_pts = []
            r_rad = []
            for rs in range(6):
                tv = rs / 5.0
                arch_z = math.sin(tv * math.pi) * (f_len * 0.18) - (tv * tv) * (f_len * 0.36)
                rp = crown + f_dir * (tv * f_len) + Vector((0, 0, arch_z))
                r_pts.append(rp)
                r_rad.append(0.011 * (1.0 - tv * 0.78))
            add_tapered_branch(bm_cane, r_pts, r_rad, segs=5)
            add_arched_card(
                bm_frond, uv_frond, crown, f_dir, Vector((0, 0, 1)),
                width=f_len * 0.56, length=f_len, droop=0.38, cup=0.16, nx=4, ny=6,
                uv_rect=(0.01, 0.02, 0.49, 0.98),
            )

    bmesh.ops.recalc_face_normals(bm_cane, faces=bm_cane.faces)
    m_cane = bpy.data.meshes.new("PalmCanes_mesh")
    bm_cane.to_mesh(m_cane)
    bm_cane.free()
    obj_cane = bpy.data.objects.new("PalmCanes", m_cane)
    bpy.context.collection.objects.link(obj_cane)
    C.finalize_mesh(obj_cane, "PalmCanes", "Bark", smooth_angle=55.0, uv_scale=0.6, apply_mods=False)

    m_frond = bpy.data.meshes.new("PalmFronds_mesh")
    bm_frond.to_mesh(m_frond)
    bm_frond.free()
    obj_frond = bpy.data.objects.new("PalmFronds", m_frond)
    bpy.context.collection.objects.link(obj_frond)
    C.assign_mat(obj_frond, "TropicalPalm")
    for poly in m_frond.polygons:
        poly.use_smooth = True

    return [obj_cane, obj_frond]


def build_facade_vine_drape(seed=922):
    """Cascading 3D architectural facade vine curtain (2.2m wide along Y, 2.5m drop along -Z).
    Wall flush at X=0, protrudes +X outward (matches CTCC_ARCH_AAADetails wall yaw convention!)."""
    rng = random.Random(seed)
    bm_wood = bmesh.new()
    bm_vine = bmesh.new()
    uv_vine = bm_vine.loops.layers.uv.new("UVMap")

    # 5 twisted woody main stems clinging to concrete brise-soleil / parapet and draping downward
    for si in range(5):
        sy = -0.88 + si * 0.44 + rng.uniform(-0.08, 0.08)
        drop = rng.uniform(1.65, 2.48)
        pts, rads = [], []
        for k in range(10):
            t = k / 9.0
            vx = 0.032 + 0.045 * math.sin(t * 4.5 + si) + (t * t) * 0.09
            vy = sy + 0.085 * math.sin(t * 6.2 + si * 1.7)
            vz = -t * drop
            pts.append((vx, vy, vz))
            rads.append(0.014 * (1.0 - t * 0.65))
        add_tapered_branch(bm_wood, pts, rads, segs=6)

    # 8 overlapping billowing 3D foliage drape curtains layered at varied standoff depths (X=0.04..0.19m)
    for ci in range(8):
        cy = -0.82 + ci * 0.235 + rng.uniform(-0.05, 0.05)
        cx = 0.048 + (ci % 3) * 0.042
        cw = rng.uniform(0.56, 0.86)
        cl = rng.uniform(1.45, 2.38)
        u0 = rng.uniform(0.0, 0.35)
        u1 = min(0.99, u0 + rng.uniform(0.45, 0.64))
        # Build vertical undulating drape hanging down -Z with outward wind-belly along +X
        nx, ny = 4, 8
        grid = []
        for j in range(ny + 1):
            tv = j / float(ny)
            row = []
            for i in range(nx + 1):
                tu = i / float(nx)
                py = cy + (tu - 0.5) * cw
                pz = -tv * cl
                # Outward billowing depth & curled leaf-sheet waves so facade shows genuine 3D thickness in raking moonlight!
                px = cx + math.sin(tv * math.pi) * 0.065 + 0.038 * math.sin(tu * math.pi * 2.2 + tv * 5.0 + ci)
                row.append(bm_vine.verts.new((px, py, pz)))
            grid.append(row)
        for j in range(ny):
            for i in range(nx):
                f = bm_vine.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
                f.smooth = True
                # Top of vine atlas is V=1.0 (in Blender UV, image top=1.0), bottom=0.0!
                v_top = 1.0 - j / float(ny)
                v_bot = 1.0 - (j + 1) / float(ny)
                uvs = [
                    (u0 + (u1 - u0) * (i / float(nx)),       v_top),
                    (u0 + (u1 - u0) * ((i + 1) / float(nx)), v_top),
                    (u0 + (u1 - u0) * ((i + 1) / float(nx)), v_bot),
                    (u0 + (u1 - u0) * (i / float(nx)),       v_bot),
                ]
                for loop, uv in zip(f.loops, uvs):
                    loop[uv_vine].uv = uv

    bmesh.ops.recalc_face_normals(bm_wood, faces=bm_wood.faces)
    m_wood = bpy.data.meshes.new("VineStems_mesh")
    bm_wood.to_mesh(m_wood)
    bm_wood.free()
    obj_wood = bpy.data.objects.new("VineStems", m_wood)
    bpy.context.collection.objects.link(obj_wood)
    C.finalize_mesh(obj_wood, "VineStems", "Bark", smooth_angle=55.0, uv_scale=0.6, apply_mods=False)

    m_vine = bpy.data.meshes.new("VineFoliage_mesh")
    bm_vine.to_mesh(m_vine)
    bm_vine.free()
    obj_vine = bpy.data.objects.new("VineFoliage", m_vine)
    bpy.context.collection.objects.link(obj_vine)
    C.assign_mat(obj_vine, "TropicalVine")
    for poly in m_vine.polygons:
        poly.use_smooth = True

    return [obj_wood, obj_vine]


def build_wall_moss_clump(seed=933):
    """3D contoured velvety bryophyte moss cushion + feathered edge tufts (1.40m x 0.45m, base Z=0)
    for parapet copings, fence wall tops, gate piers & wet planter curbs."""
    rng = random.Random(seed)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    # 7 overlapping organic 3D pillowed moss cushions + feathery overhanging drip skirts
    blobs = [
        (0.00,  0.00, 0.56, 0.34, 0.085),
        (-0.36, 0.03, 0.46, 0.30, 0.072),
        (0.38, -0.02, 0.48, 0.31, 0.078),
        (-0.58,-0.04, 0.32, 0.24, 0.055),
        (0.58,  0.04, 0.34, 0.25, 0.058),
        (-0.18,-0.12, 0.38, 0.26, 0.062),
        (0.20,  0.11, 0.36, 0.24, 0.060),
    ]
    for bi, (bx, by, rx, ry, h_max) in enumerate(blobs):
        nu, nv = 12, 8
        grid = []
        for j in range(nv + 1):
            tv = j / float(nv)
            row = []
            for i in range(nu + 1):
                tu = i / float(nu)
                dx = (tu - 0.5) * 2.0
                dy = (tv - 0.5) * 2.0
                r2 = min(1.0, dx * dx + dy * dy)
                dome = math.sqrt(max(0.0, 1.0 - r2)) * h_max
                lump = 0.016 * math.sin(dx * 5.2 + bi) * math.cos(dy * 4.8 + bi * 1.3) * (1.0 - r2)
                px = bx + dx * rx * 0.5
                py = by + dy * ry * 0.5
                pz = max(-0.012, dome + lump)
                row.append(bm.verts.new((px, py, pz)))
            grid.append(row)
        for j in range(nv):
            for i in range(nu):
                f = bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
                f.smooth = True
                for loop, (ui, vj) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                    loop[uv_layer].uv = (ui / float(nu), vj / float(nv))

    # Feathery angled moss tuft cards sprouting along crest for soft silhouette breakdown
    for ti in range(10):
        tx = -0.58 + ti * 0.13 + rng.uniform(-0.03, 0.03)
        ty = rng.uniform(-0.10, 0.10)
        az = rng.uniform(0.0, math.tau)
        add_arched_card(
            bm, uv_layer, Vector((tx, ty, 0.02)),
            Vector((math.cos(az), math.sin(az), 0.65)).normalized(), Vector((0, 0, 1)),
            width=0.22, length=0.18, droop=0.22, cup=0.12, nx=2, ny=2, uv_rect=(0.05, 0.05, 0.95, 0.95),
        )

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("WallMoss_mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new("WallMoss", mesh)
    bpy.context.collection.objects.link(obj)
    C.assign_mat(obj, "TropicalMoss")
    for poly in mesh.polygons:
        poly.use_smooth = True
    return [obj]


def build_tropical_fern_clump(seed=944):
    """Lush 16-frond radial Vietnamese tropical sword-fern cluster (duong xi, Ø1.25m x H 0.72m)
    using right half of TropicalPalm atlas + central mossy rhizome crown."""
    rng = random.Random(seed)
    bm_stem = bmesh.new()
    bm_frond = bmesh.new()
    uv_frond = bm_frond.loops.layers.uv.new("UVMap")

    # Central mossy rhizome crown + 16 arched fern fronds in 2 concentric tiers (outer drooping + inner upright!)
    for tier, count in ((0, 10), (1, 6)):
        for i in range(count):
            az = i * math.tau / count + tier * 0.32 + rng.uniform(-0.16, 0.16)
            elev = rng.uniform(0.28, 0.56) if tier == 0 else rng.uniform(0.66, 1.05)
            f_len = rng.uniform(0.58, 0.82) if tier == 0 else rng.uniform(0.42, 0.62)
            f_dir = Vector((math.cos(az) * math.cos(elev), math.sin(az) * math.cos(elev), math.sin(elev))).normalized()
            orig = Vector((math.cos(az) * 0.05, math.sin(az) * 0.05, 0.03))
            # Thin woody fern rachis stem
            r_pts = []
            for rs in range(5):
                tv = rs / 4.0
                arch_z = math.sin(tv * math.pi) * (f_len * 0.16) - (tv * tv) * (f_len * 0.34)
                r_pts.append(orig + f_dir * (tv * f_len * 0.92) + Vector((0, 0, arch_z)))
            add_tapered_branch(bm_stem, r_pts, [0.007, 0.0055, 0.004, 0.0028, 0.0015], segs=5)
            add_arched_card(
                bm_frond, uv_frond, orig, f_dir, Vector((0, 0, 1)),
                width=f_len * 0.44, length=f_len, droop=0.36, cup=0.14, nx=3, ny=5,
                uv_rect=(0.51, 0.02, 0.99, 0.98),
            )

    bmesh.ops.recalc_face_normals(bm_stem, faces=bm_stem.faces)
    m_stem = bpy.data.meshes.new("FernStems_mesh")
    bm_stem.to_mesh(m_stem)
    bm_stem.free()
    obj_stem = bpy.data.objects.new("FernStems", m_stem)
    bpy.context.collection.objects.link(obj_stem)
    C.finalize_mesh(obj_stem, "FernStems", "Bark", smooth_angle=55.0, uv_scale=0.6, apply_mods=False)

    m_frond = bpy.data.meshes.new("FernFronds_mesh")
    bm_frond.to_mesh(m_frond)
    bm_frond.free()
    obj_frond = bpy.data.objects.new("FernFronds", m_frond)
    bpy.context.collection.objects.link(obj_frond)
    C.assign_mat(obj_frond, "TropicalPalm")
    for poly in m_frond.polygons:
        poly.use_smooth = True

    return [obj_stem, obj_frond]


def run_all():
    C.export_asset("CTCC_ENV_CourtyardTree_A", lambda: build_courtyard_tree(701, 5.1, 2.45),
                   make_lods=True, render=False, cam_dir=(1.6, -1.8, 0.6),
                   material_order=("Bark", "TropicalLeaf", "TropicalVine"))
    C.export_asset("CTCC_ENV_CourtyardTree_B", lambda: build_courtyard_tree(809, 4.2, 2.05),
                   make_lods=True, render=False, cam_dir=(1.6, -1.8, 0.6),
                   material_order=("Bark", "TropicalLeaf", "TropicalVine"))
    C.export_asset("CTCC_ENV_ArecaPalmCluster", lambda: build_areca_palm_cluster(911),
                   make_lods=True, render=False, cam_dir=(1.4, -1.7, 0.65),
                   material_order=("Bark", "TropicalPalm"))
    C.export_asset("CTCC_ENV_FacadeVineDrape", lambda: build_facade_vine_drape(922),
                   make_lods=True, render=False, cam_dir=(1.5, -1.2, 0.25),
                   material_order=("Bark", "TropicalVine"))
    C.export_asset("CTCC_ENV_WallMossClump", lambda: build_wall_moss_clump(933),
                   make_lods=False, render=False, cam_dir=(1.1, -1.5, 1.15),
                   material_order=("TropicalMoss",))
    C.export_asset("CTCC_ENV_TropicalFernClump", lambda: build_tropical_fern_clump(944),
                   make_lods=True, render=False, cam_dir=(1.3, -1.5, 0.85),
                   material_order=("Bark", "TropicalPalm"))


if __name__ == "__main__":
    run_all()
