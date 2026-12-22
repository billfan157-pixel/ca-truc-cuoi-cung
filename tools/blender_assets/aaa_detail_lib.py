"""AAA micro-detail geometry helpers for Ca truc cuoi cung (Blender 4.5 LTS).

The original kits stopped at "bevelled boxes + trim planes". This module supplies
shared construction-level primitives so both the tileable architecture bays
(`common` material namespace) and the Cycles-baked hero props (`hero` material
namespace) gain real modelled detail:

  - stepped architrave / cornice / sill profiles (swept extrusions & layered rails)
  - real dentil courses, corbels, keystones, rusticated quoin blocks
  - slotted screws / bolt heads, hinge knuckles + leaves + pins
  - louvered vent frames with dark plenum + individual tilted blades
  - conduit saddles, junction boxes, downpipe hoops, drip shoes
  - expansion-joint reveals, panel moldings, grab-rail flanges
  - condenser fan guards (concentric rings + radial spokes)
  - cloth nap / label plates / gasket rings / knurled collars

Every helper appends Blender objects to the caller's list and keeps triangle
counts deliberate (bevel segments default to 1 for micro parts, 2 only on hero
silhouettes) so LOD0 stays game-ready.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

import common as C  # noqa: E402


class Kit:
    """Material-namespace adapter: `common` (tileable PREVIEW_PALETTE keys) or `hero` (Cycles PBR kinds)."""

    def __init__(self, backend: str = "common"):
        self.backend = backend
        self.hero = backend == "hero"
        self._H = None
        if self.hero:
            import hero_lib as H  # noqa: E402
            self._H = H

    # -- primitive wrappers ----------------------------------------------------------
    def box(self, name, loc, size, mat, bevel=0.003, seg=1, rot=(0.0, 0.0, 0.0)):
        if self.hero:
            return self._H.box(name, loc, size, mat, bevel=bevel, seg=seg, rot=rot)
        return C.make_box(name, loc, size, mat, bevel=bevel, segments=seg, rot=rot)

    def cyl(self, name, p0, p1, r, mat, seg=12, r2=None, bevel=0.0):
        if self.hero:
            return self._H.cyl(name, p0, p1, r, mat, seg=seg, r2=r2, bevel=bevel)
        return C.make_cylinder(name, p0, p1, r, mat, segments=seg, r_end=r2, bevel=bevel)

    def pipe(self, name, pts, r, mat, res=3, cyclic=False):
        if self.hero:
            return self._H.pipe(name, pts, r, mat, res=res, cyclic=cyclic)
        return C.make_pipe(name, pts, r, mat, bevel_res=res, cyclic=cyclic)

    def lathe(self, name, profile_rz, loc, mat, seg=20, rot=(0.0, 0.0, 0.0)):
        if self.hero:
            return self._H.lathe(name, profile_rz, loc, mat, seg=seg, rot=rot)
        return C.make_lathe(name, profile_rz, loc, mat, segments=seg, rot=rot)

    def sweep(self, name, profile, path, mat, closed=True, caps=True, up=(0.0, 0.0, 1.0), smooth=38.0):
        """Sweep a 2D profile (u = lateral, v = up) along a 3D polyline."""
        path = [Vector(p) for p in path]
        upv = Vector(up)
        bm = bmesh.new()
        rings = []
        n = len(path)
        count = len(profile)
        for i, p in enumerate(path):
            if i == 0:
                t = (path[1] - p).normalized()
            elif i == n - 1:
                t = (p - path[i - 1]).normalized()
            else:
                t = ((path[i + 1] - p).normalized() + (p - path[i - 1]).normalized()).normalized()
            side = t.cross(upv)
            if side.length < 1e-6:
                side = t.cross(Vector((1.0, 0.0, 0.0)))
            side.normalize()
            vup = side.cross(t).normalized()
            scale = 1.0
            if 0 < i < n - 1:
                a = (p - path[i - 1]).normalized()
                b = (path[i + 1] - p).normalized()
                half = math.acos(max(-1.0, min(1.0, a.dot(b)))) / 2.0
                scale = 1.0 / max(math.cos(half), 0.35)
            rings.append([bm.verts.new(p + side * (u * scale) + vup * v) for (u, v) in profile])
        for i in range(n - 1):
            for j in range(count if closed else count - 1):
                a, b = rings[i][j], rings[i][(j + 1) % count]
                c, d = rings[i + 1][(j + 1) % count], rings[i + 1][j]
                bm.faces.new((a, b, c, d))
        if caps and closed:
            bm.faces.new(rings[0][::-1])
            bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        mesh = bpy.data.meshes.new(name + "_mesh")
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(obj)
        if self.hero:
            obj = C.finalize_mesh(obj, name, "Black", smooth_angle=smooth)
            return self._H.set_kind(obj, mat)
        return C.finalize_mesh(obj, name, mat, smooth_angle=smooth)

    def sphere(self, name, loc, dims, mat, seg=14, rings=8, rot=(0.0, 0.0, 0.0)):
        if self.hero:
            return self._H.sphere(name, loc, dims, mat, seg=seg, rings=rings, rot=rot)
        return C.make_sphere(name, loc, dims, mat, segs=seg, rings=rings, rot=rot)


# ======================================================================================
# Screws, bolts, rivets
# ======================================================================================

def _axis_index(axis) -> int:
    v = Vector(axis)
    ax = (abs(v.x), abs(v.y), abs(v.z))
    return max(range(3), key=lambda i: ax[i])


def _hero_mat(k: Kit, mat):
    """Map legacy preview-palette defaults to registered hero kinds when in hero mode."""
    if getattr(k, "hero", False):
        return {"Steel": "steel", "Brass": "brass", "Black": "steel_dark", "Rubber": "rubber",
                "Paper": "paper", "RedPaint": "enamel_red"}.get(mat, mat)
    return mat


def screw(k: Kit, objs, name, pos, axis=(0, -1, 0), mat="Steel", r=0.0035, h=0.0016,
          slot_mat="Black", slot=True, seg=10):
    """Slotted round-head screw seated on a surface, driven along `axis`."""
    mat = _hero_mat(k, mat)
    slot_mat = _hero_mat(k, slot_mat)
    p = Vector(pos)
    a = Vector(axis).normalized()
    head = k.cyl(name, p, p + a * h, r, mat, seg=seg, bevel=0.0)
    objs.append(head)
    if slot:
        ai = _axis_index(a)
        # slot bar on the outer face, rotated 30 deg around the drive axis for variety
        s_len, s_w, s_t = r * 1.75, r * 0.34, h * 0.42
        c = p + a * (h + s_t * 0.28)
        if ai == 1:
            slot_obj = k.box(name + "_Slot", c, (s_len, s_t, s_w), slot_mat, bevel=0.0, seg=1)
        elif ai == 0:
            slot_obj = k.box(name + "_Slot", c, (s_t, s_len, s_w), slot_mat, bevel=0.0, seg=1)
        else:
            slot_obj = k.box(name + "_Slot", c, (s_len, s_w, s_t), slot_mat, bevel=0.0, seg=1)
        objs.append(slot_obj)
    return head


def screw_grid(k: Kit, objs, name, origin, axis, u_dir, v_dir, nu, nv, du, dv,
               mat="Steel", r=0.0035, h=0.0016, slot_mat="Black"):
    o = Vector(origin)
    u = Vector(u_dir)
    v = Vector(v_dir)
    for iu in range(nu):
        for iv in range(nv):
            pos = o + u * (du * (iu - (nu - 1) * 0.5)) + v * (dv * (iv - (nv - 1) * 0.5))
            screw(k, objs, f"{name}_{iu}_{iv}", pos, axis, mat=mat, r=r, h=h, slot_mat=slot_mat)


def rivet(k: Kit, objs, name, pos, axis=(0, -1, 0), mat="Steel", r=0.0045, h=0.0022, seg=8):
    mat = _hero_mat(k, mat)
    p = Vector(pos)
    a = Vector(axis).normalized()
    objs.append(k.cyl(name, p, p + a * h, r, mat, seg=seg, r2=r * 0.55))


# ======================================================================================
# Frames, casings, panels, reveals
# ======================================================================================

def rect_ring(k: Kit, objs, name, cx, cy, cz, w_out, h_out, bar_w, depth, mat,
              bevel=0.004, seg=1, side="Y", rails="TBLR"):
    """Rectangular frame (4 mitred rails) around an opening. `side='Y'` builds it in
    the XZ plane (thickness along Y, centred on cy); `side='X'` builds it in the YZ
    plane (thickness along X, centred on cx). `rails` selects which bars to emit
    (T/B/L/R) so casings can die cleanly under hoods or into sills."""
    hw, hh = w_out * 0.5, h_out * 0.5
    inner_h = h_out - 2.0 * bar_w
    if side == "Y":
        if "T" in rails:
            objs.append(k.box(f"{name}_T", (cx, cy, cz + hh - bar_w * 0.5), (w_out, depth, bar_w), mat, bevel=bevel, seg=seg))
        if "B" in rails:
            objs.append(k.box(f"{name}_B", (cx, cy, cz - hh + bar_w * 0.5), (w_out, depth, bar_w), mat, bevel=bevel, seg=seg))
        if "L" in rails:
            objs.append(k.box(f"{name}_L", (cx - hw + bar_w * 0.5, cy, cz), (bar_w, depth, inner_h), mat, bevel=bevel, seg=seg))
        if "R" in rails:
            objs.append(k.box(f"{name}_R", (cx + hw - bar_w * 0.5, cy, cz), (bar_w, depth, inner_h), mat, bevel=bevel, seg=seg))
    else:  # X plane: thickness along X, width along Y
        if "T" in rails:
            objs.append(k.box(f"{name}_T", (cx, cy, cz + hh - bar_w * 0.5), (depth, w_out, bar_w), mat, bevel=bevel, seg=seg))
        if "B" in rails:
            objs.append(k.box(f"{name}_B", (cx, cy, cz - hh + bar_w * 0.5), (depth, w_out, bar_w), mat, bevel=bevel, seg=seg))
        if "L" in rails:
            objs.append(k.box(f"{name}_L", (cx, cy - hw + bar_w * 0.5, cz), (depth, bar_w, inner_h), mat, bevel=bevel, seg=seg))
        if "R" in rails:
            objs.append(k.box(f"{name}_R", (cx, cy + hw - bar_w * 0.5, cz), (depth, bar_w, inner_h), mat, bevel=bevel, seg=seg))


def stepped_casing(k: Kit, objs, name, cx, cy_front, cz, open_w, open_h, steps, facing=-1,
                   side="Y", rails="TBLR"):
    """Layered architrave around a window/door opening.

    `steps` is a list of (bar_w, protrude, depth, mat, bevel) ordered inner -> outer.
    Each layer grows outward from `open_w/open_h` and steps forward toward `facing`.
    Use `rails="LR"` for jamb-only casings that die into a sill below and a hood above.
    """
    cur_w, cur_h = open_w, open_h
    for idx, (bar_w, protrude, depth, mat, bevel) in enumerate(steps):
        w = cur_w + bar_w * 2.0
        h = cur_h + bar_w * 2.0
        c = cy_front + facing * (protrude - depth * 0.5)
        rect_ring(k, objs, f"{name}_S{idx}", cx, c, cz, w, h, bar_w, depth, mat, bevel=bevel, seg=1,
                  side=side, rails=rails)
        cur_w, cur_h = w, h
    return cur_w, cur_h


def molding_run(k: Kit, objs, name, x0, x1, y, z, profile, mat, bevel=0.0):
    """Horizontal swept molding along X at facade plane y; profile is [(du, dv), ...]
    where +dv is up and +du leans toward the viewer (-Y is outward, so u maps to -Y)."""
    pts = [(x0, y, z), (x1, y, z)]
    # sweep builds lateral axis = t x up = (+X) x (+Z) = -Y → u=+1 pushes outward (-Y). Perfect.
    objs.append(k.sweep(f"{name}", profile, pts, mat, closed=True, caps=True, up=(0.0, 0.0, 1.0)))


def dentil_course(k: Kit, objs, name, x0, x1, y, z, pitch, block, mat, bevel=0.003):
    """Row of small projecting dentil blocks under a cornice."""
    bw, bd, bh = block
    span = x1 - x0 - bw
    n = max(2, int(span / pitch) + 1)
    for i in range(n):
        bx = x0 + bw * 0.5 + span * i / (n - 1)
        objs.append(k.box(f"{name}_{i:02d}", (bx, y, z), (bw, bd, bh), mat, bevel=bevel, seg=1))


def corbel(k: Kit, objs, name, cx, y_face, cz, w=0.14, h=0.22, depth=0.20, mat="BaseTrim",
           facing=-1):
    """Stepped stucco/concrete console bracket under a sill or slab."""
    layers = 4
    for i in range(layers):
        t = i / float(layers - 1)
        lw = w * (1.0 - 0.32 * t)
        ld = depth * (1.0 - 0.55 * t)
        lh = h / layers * 1.08
        lz = cz + h * 0.5 - (i + 0.5) * (h / layers)
        ly = y_face + facing * (ld * 0.5)
        objs.append(k.box(f"{name}_{i}", (cx, ly, lz), (lw, ld, lh), mat, bevel=0.006, seg=1))
    # scroll volute curl at the bottom nose
    vy = y_face + facing * (depth * 0.22)
    vz = cz - h * 0.42
    objs.append(k.cyl(f"{name}_Volute", (cx - w * 0.36, vy, vz), (cx + w * 0.36, vy, vz), h * 0.12, mat, seg=12))


def quoin_blocks(k: Kit, objs, name, anchor_x, y_face, z0, z1, grow_dir=1, mat="BaseTrim",
                 block_len=0.27, alt_len=0.185, block_h=0.305, gap=0.030, depth=0.065,
                 facing=-1, start_long=True):
    """Alternating long/short rusticated stone quoins growing inward from `anchor_x`
    (e.g. the tile seam at x=±2.0). Long blocks extend `block_len`, short `alt_len`
    in `grow_dir` (+1/-1) so mirrored adjacent bays meet cleanly at the seam with no overlap."""
    z = z0
    idx = 0
    while z + block_h <= z1 + 1e-4:
        is_long = (idx % 2 == 0) == start_long
        bl = block_len if is_long else alt_len
        cx = anchor_x + grow_dir * (bl * 0.5)
        cy = y_face + facing * (depth * 0.5)
        objs.append(k.box(f"{name}_{idx:02d}", (cx, cy, z + block_h * 0.5),
                          (bl, depth, block_h - gap), mat, bevel=0.007, seg=1))
        z += block_h
        idx += 1


def joint_reveal(k: Kit, objs, name, p0, p1, width=0.006, depth=0.008, mat="Black",
                 normal=(0, -1, 0)):
    """Dark recessed expansion/control joint strip between two points on a face."""
    a, b = Vector(p0), Vector(p1)
    mid = (a + b) * 0.5
    d = b - a
    n = Vector(normal)
    # build a thin box oriented to the strip, slightly proud of the face so it reads as a shadow gap
    # Vertices of strip prism
    side = d.cross(n).normalized() * (width * 0.5)
    nn = n.normalized() * (depth * 0.5)
    verts = [
        a + side + nn, b + side + nn, b - side + nn, a - side + nn,
        a + side - nn * 1.5, b + side - nn * 1.5, b - side - nn * 1.5, a - side - nn * 1.5,
    ]
    faces = [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata([tuple(v) for v in verts], [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if k.hero:
        obj = C.finalize_mesh(obj, name, "Black", smooth_angle=42.0)
        obj = k._H.set_kind(obj, mat)
    else:
        obj = C.finalize_mesh(obj, name, mat, smooth_angle=42.0)
    objs.append(obj)


# ======================================================================================
# Hinges & door/window hardware
# ======================================================================================

def hinge(k: Kit, objs, name, center, axis="Z", length=0.085, leaf_dir=(1, 0, 0),
          knuckle_r=0.0085, leaf_w=0.045, leaf_t=0.004, mat="Steel", pin_mat="Brass",
          knuckles=3, face_dir=(0, -1, 0)):
    """Barrel hinge: segmented knuckle, pin caps and two screw-on leaves.
    `face_dir` orients visible screw heads toward the viewer-facing leaf face."""
    mat = _hero_mat(k, mat)
    pin_mat = _hero_mat(k, pin_mat)
    c = Vector(center)
    ax = {"X": Vector((1, 0, 0)), "Y": Vector((0, 1, 0)), "Z": Vector((0, 0, 1))}[axis]
    ai = {"X": 0, "Y": 1, "Z": 2}[axis]
    half = length * 0.5
    seg_len = length / float(knuckles)
    for i in range(knuckles):
        t0 = -half + i * seg_len + seg_len * 0.08
        t1 = t0 + seg_len * 0.84
        objs.append(k.cyl(f"{name}_Knuckle{i}", tuple(c + ax * t0), tuple(c + ax * t1), knuckle_r, mat, seg=10))
    # pin + domed caps
    objs.append(k.cyl(f"{name}_Pin", tuple(c - ax * (half + 0.006)), tuple(c + ax * (half + 0.006)), knuckle_r * 0.42, pin_mat, seg=8))
    for s in (-1, 1):
        objs.append(k.cyl(f"{name}_Cap{s:+d}", tuple(c + ax * (s * half)), tuple(c + ax * (s * (half + 0.007))),
                          knuckle_r * 0.72, mat, seg=10))
    # leaves
    ld = Vector(leaf_dir)
    if ld.length < 1e-6:
        ld = Vector((1, 0, 0))
    ld.normalize()
    ldi = _axis_index(ld)
    # perpendicular face normal (third axis)
    perp = Vector((0, 0, 0))
    perp[3 - ai - ldi] = 1.0
    if face_dir is not None and perp.dot(Vector(face_dir)) < 0.0:
        perp = -perp
    for s in (-1, 1):
        lc = c + ld * (s * (leaf_w * 0.5 + knuckle_r * 0.85))
        size = [leaf_t, leaf_t, leaf_t]
        size[ai] = length * 0.92
        size[ldi] = leaf_w
        objs.append(k.box(f"{name}_Leaf{s:+d}", tuple(lc), tuple(size), mat, bevel=0.002, seg=1))
        # countersunk screw on leaf face
        sc = lc + ld * (s * leaf_w * 0.10) + perp * (leaf_t * 0.5)
        screw(k, objs, f"{name}_Scr{s:+d}", tuple(sc), tuple(perp),
              mat=pin_mat, r=knuckle_r * 0.36, h=0.0012, slot=False, seg=8)


def lever_handle(k: Kit, objs, name, escutcheon_pos, normal, lever_dir, mat="Brass",
                 esc_h=0.16, esc_w=0.052, lever_len=0.115, rose_r=0.026):
    """Mortise lock escutcheon + spindle rose + tubular lever handle."""
    p = Vector(escutcheon_pos)
    n = Vector(normal).normalized()
    d = Vector(lever_dir).normalized()
    ai = _axis_index(n)
    if ai == 1:
        esc_size = (esc_w, 0.010, esc_h)
    elif ai == 0:
        esc_size = (0.010, esc_w, esc_h)
    else:
        esc_size = (esc_w, esc_h, 0.010)
    objs.append(k.box(f"{name}_Esc", tuple(p), esc_size, mat, bevel=0.003, seg=1))
    objs.append(k.cyl(f"{name}_Rose", tuple(p + n * 0.004), tuple(p + n * 0.011), rose_r, mat, seg=14))
    objs.append(k.cyl(f"{name}_Neck", tuple(p + n * 0.011), tuple(p + n * 0.036), rose_r * 0.34, mat, seg=10))
    lp = p + n * 0.036
    objs.append(k.cyl(f"{name}_Lever", tuple(lp), tuple(lp + d * lever_len), 0.011, mat, seg=12))
    objs.append(k.cyl(f"{name}_LeverTip", tuple(lp + d * lever_len), tuple(lp + d * (lever_len + 0.012)), 0.0135, mat, seg=12, r2=0.011))
    # keyhole escutcheon lower down
    objs.append(k.cyl(f"{name}_Keyhole", tuple(p + Vector((0, 0, -esc_h * 0.28))), tuple(p + Vector((0, 0, -esc_h * 0.28)) + n * 0.012), 0.010, "plastic_black" if k.hero else "Black", seg=10))


# ======================================================================================
# Ventilation grilles & louvered doors
# ======================================================================================

def louver_vent(k: Kit, objs, name, center, width, height, n_blades, frame_mat, blade_mat,
                back_mat="Black", bar_w=0.028, depth=0.055, blade_tilt=math.radians(30.0),
                bevel=0.003, screws=True):
    """Wall-facing (-Y) louvered exhaust grille: bevelled frame, dark plenum, tilted blades, corner screws."""
    cx, cy, cz = center
    back_mat = _hero_mat(k, back_mat)
    # plenum back
    objs.append(k.box(f"{name}_Plenum", (cx, cy + 0.012, cz), (width - bar_w * 1.4, 0.008, height - bar_w * 1.4),
                      back_mat, bevel=0.0, seg=1))
    rect_ring(k, objs, f"{name}_Frame", cx, cy, cz, width, height, bar_w, depth, frame_mat, bevel=bevel, seg=1)
    inner_w = width - bar_w * 2.0
    inner_h = height - bar_w * 2.0
    for i in range(n_blades):
        z = cz - inner_h * 0.5 + inner_h * (i + 0.5) / n_blades
        objs.append(k.box(f"{name}_Blade{i:02d}", (cx, cy - 0.004, z), (inner_w + 0.01, 0.052, 0.008),
                          blade_mat, bevel=0.0015, seg=1, rot=(blade_tilt, 0.0, 0.0)))
    if screws:
        for sx in (-1, 1):
            for sz in (-1, 1):
                screw(k, objs, f"{name}_Scr{sx:+d}{sz:+d}",
                      (cx + sx * (width * 0.5 - bar_w * 0.5), cy - depth * 0.5, cz + sz * (height * 0.5 - bar_w * 0.5)),
                      (0, -1, 0), mat="steel_dark" if k.hero else "Steel", r=0.004, h=0.0016,
                      slot_mat="Black")


def _annulus(k: Kit, objs, name, center, normal, r_outer, r_inner, thickness, mat, seg=20,
             u_dir=None, v_dir=None):
    """Extruded flat ring (annulus) facing `normal`; used for fan-guard wire rings and rubber gaskets."""
    c = Vector(center)
    n = Vector(normal).normalized()
    if u_dir is None:
        ref = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
        u = n.cross(ref).normalized()
        v = n.cross(u).normalized()
    else:
        u = Vector(u_dir).normalized()
        v = Vector(v_dir).normalized()
    bm = bmesh.new()
    rings = []
    for r in (r_outer, r_inner):
        ring = []
        for i in range(seg):
            a = math.tau * i / seg
            p = c + u * (math.cos(a) * r) + v * (math.sin(a) * r)
            ring.append(bm.verts.new(p))
        rings.append(ring)
    for i in range(seg):
        j = (i + 1) % seg
        bm.faces.new((rings[0][i], rings[0][j], rings[1][j], rings[1][i]))
    res = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:])
    verts = [e for e in res["geom"] if isinstance(e, bmesh.types.BMVert)]
    bmesh.ops.translate(bm, verts=verts, vec=n * thickness)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if k.hero:
        obj = C.finalize_mesh(obj, name, "Black", smooth_angle=50.0)
        obj = k._H.set_kind(obj, mat)
    else:
        obj = C.finalize_mesh(obj, name, mat, smooth_angle=50.0)
    objs.append(obj)


def fan_guard(k: Kit, objs, name, center, normal, radius, mat="Steel", dark_mat="Black",
              rings=4, spokes=8, ring_r=0.007, hub_r=None, u_dir=None, v_dir=None):
    """Condenser fan guard: dark plenum, 3 blades, concentric wire rings + radial spokes + hub badge."""
    mat = _hero_mat(k, mat)
    dark_mat = _hero_mat(k, dark_mat)
    c = Vector(center)
    n = Vector(normal).normalized()
    hub_r = hub_r if hub_r is not None else radius * 0.22
    if u_dir is None:
        ref = Vector((0, 0, 1)) if abs(n.z) < 0.9 else Vector((1, 0, 0))
        u = n.cross(ref).normalized()
        v = n.cross(u).normalized()
    else:
        u = Vector(u_dir).normalized()
        v = Vector(v_dir).normalized()
    # dark recess behind the guard
    objs.append(k.cyl(f"{name}_Recess", tuple(c - n * 0.020), tuple(c + n * 0.004), radius * 0.98, dark_mat, seg=20))
    # fan blades behind the guard (subtle, radial in the guard plane)
    for i in range(3):
        ang = math.tau * i / 3.0 + 0.35
        radial = u * math.cos(ang) + v * math.sin(ang)
        tangent = -u * math.sin(ang) + v * math.cos(ang)
        bc = c + radial * (radius * 0.34) + n * 0.006
        # tiny swept blade using a rotated box aligned to the guard plane
        blade = k.pipe(f"{name}_Blade{i}", [
            tuple(c + radial * (hub_r * 0.7) + tangent * 0.02 + n * 0.006),
            tuple(bc + tangent * 0.05 + n * 0.006),
            tuple(c + radial * (radius * 0.72) - tangent * 0.02 + n * 0.006),
        ], radius * 0.10, dark_mat, res=1)
        objs.append(blade)
    for r_i in range(rings):
        rr = radius * (0.34 + 0.66 * (r_i / max(1, rings - 1)))
        _annulus(k, objs, f"{name}_Ring{r_i}", c + n * 0.020, n, rr, rr - ring_r * 2.1, 0.004, mat,
                 seg=20, u_dir=u, v_dir=v)
    for i in range(spokes):
        ang = math.tau * i / spokes
        radial = u * math.cos(ang) + v * math.sin(ang)
        sp0 = c + radial * hub_r + n * 0.025
        sp1 = c + radial * radius + n * 0.025
        objs.append(k.cyl(f"{name}_Spoke{i}", tuple(sp0), tuple(sp1), ring_r * 0.62, mat, seg=6))
    objs.append(k.cyl(f"{name}_Hub", tuple(c + n * 0.006), tuple(c + n * 0.030), hub_r, mat, seg=16, bevel=0.003))


# ======================================================================================
# Downpipes, conduits, clamps, junction boxes, dripping shoes
# ======================================================================================

def pipe_clamp(k: Kit, objs, name, center, r_pipe, mat="Steel", strap_w=0.022, depth=0.05,
               normal=(0, -1, 0)):
    """Wall saddle bracket hugging a vertical pipe (approximated as a C-shaped strap block + standoff)."""
    c = Vector(center)
    n = Vector(normal).normalized()
    # standoff plate against wall + strap wrapping front of pipe
    objs.append(k.box(f"{name}_Plate", tuple(c + n * (depth * 0.5)), (r_pipe * 2.6, depth * 0.28, strap_w),
                      mat, bevel=0.002, seg=1))
    objs.append(k.box(f"{name}_Strap", tuple(c + n * (r_pipe * 0.9 + 0.012)), (r_pipe * 2.2, 0.010, strap_w),
                      mat, bevel=0.002, seg=1))
    for sx in (-1, 1):
        screw(k, objs, f"{name}_Scr{sx:+d}", tuple(c + Vector((sx * r_pipe * 1.05, 0, 0)) + n * (depth * 0.64)),
              tuple(n), mat=mat, r=0.0032, h=0.0014, slot=False, seg=8)


def conduit_run(k: Kit, objs, name, points, r, mat="Frame", clip_mat="Steel",
                clip_every=None, clip_normal=(0, -1, 0), clip_w=0.030):
    """Conduit/cable pipe polyline with spaced saddle clamps along the first straight span.
    `clip_normal` points OUT of the wall (default -Y); the conduit centreline should sit
    ~r+0.003 in front of the wall so the saddle block bridges pipe and wall."""
    objs.append(k.pipe(name, points, r, mat, res=4))
    if not clip_every:
        return
    p0, p1 = Vector(points[0]), Vector(points[1])
    seg = p1 - p0
    L = seg.length
    if L <= 1e-4:
        return
    n = max(1, int(L / clip_every))
    d = seg.normalized()
    nrm = Vector(clip_normal).normalized()
    pi = _axis_index(d)
    ni = _axis_index(nrm)
    if pi == ni:
        ni = (pi + 1) % 3
    ai = 3 - pi - ni
    for i in range(n + 1):
        t = i / float(max(1, n))
        c = p0 + seg * t
        # saddle block: wraps across the pipe front and reaches back into the wall plane
        size = [r * 3.0, r * 2.4, clip_w * 0.85]
        span_n = r * 2.6 + 0.003
        size[ni] = span_n
        size[pi] = clip_w * 0.85
        size[ai] = r * 3.0
        clip_c = c - nrm * (r * 0.2 + 0.0015)
        objs.append(k.box(f"{name}_Clip{i:02d}", tuple(clip_c), tuple(size),
                          clip_mat, bevel=0.0025, seg=1))
        for side in (-1, 1):
            sp = c + nrm * (r * 1.12)
            off = [0.0, 0.0, 0.0]
            off[ai] = side * r * 1.02
            sp = sp + Vector(off)
            screw(k, objs, f"{name}_ClipScr{i:02d}{side:+d}", tuple(sp), tuple(nrm),
                  mat=clip_mat if not k.hero else "steel_dark", r=r * 0.24, h=r * 0.12,
                  slot=False, seg=6)


def junction_box(k: Kit, objs, name, center, size, mat="Frame", normal=(0, -1, 0),
                 lid_gap=0.006, screws=True, screw_mat="Steel"):
    """Surface-mounted electrical junction box with separate lid, gasket reveal and 4 corner screws."""
    cx, cy, cz = center
    w, d, h = size
    # body sits against wall behind lid
    body = k.box(f"{name}_Body", (cx, cy, cz), (w, d, h), mat, bevel=0.006, seg=2)
    objs.append(body)
    lid_d = 0.012
    lid_y = cy - d * 0.5 - lid_d * 0.5 - 0.002
    objs.append(k.box(f"{name}_Lid", (cx, lid_y, cz), (w - 0.014, lid_d, h - 0.014), mat, bevel=0.004, seg=1))
    # dark gasket reveal line between lid and body
    objs.append(k.box(f"{name}_Gasket", (cx, lid_y + lid_d * 0.5 + 0.001, cz), (w - 0.008, 0.003, h - 0.008),
                      _hero_mat(k, "Black"), bevel=0.0, seg=1))
    if screws:
        for sx in (-1, 1):
            for sz in (-1, 1):
                screw(k, objs, f"{name}_Scr{sx:+d}{sz:+d}",
                      (cx + sx * (w * 0.5 - 0.026), lid_y - lid_d * 0.5, cz + sz * (h * 0.5 - 0.026)),
                      (0, -1, 0), mat=screw_mat, r=0.004, h=0.0016, slot=True, seg=8)


def downpipe(k: Kit, objs, name, x, y, z0, z1, r=0.046, mat="Frame", clip_mat="Steel",
             bracket_every=0.85, normal=(0, -1, 0), wall_y=None):
    """Vertical rainwater downpipe with hopper head, elbow shoe, wall hoops and standoff brackets."""
    nrm = Vector(normal)
    # main barrel
    objs.append(k.cyl(f"{name}_Barrel", (x, y, z0 + 0.22), (x, y, z1 - 0.24), r, mat, seg=14))
    # hopper head at top (flared collector box + rim)
    objs.append(k.box(f"{name}_Hopper", (x, y - 0.01, z1 - 0.10), (r * 4.6, r * 3.4, 0.24), mat, bevel=0.008, seg=1))
    objs.append(k.box(f"{name}_HopperRim", (x, y - 0.01, z1 + 0.03), (r * 5.0, r * 3.8, 0.035), mat, bevel=0.004, seg=1))
    objs.append(k.cyl(f"{name}_Neck", (x, y, z1 - 0.24), (x, y, z1 - 0.18), r * 1.15, mat, seg=14))
    # elbow shoe at bottom kicking water away from wall
    objs.append(k.pipe(f"{name}_Shoe", [
        (x, y, z0 + 0.24), (x, y, z0 + 0.12), (x, y - 0.07, z0 + 0.05), (x, y - 0.16, z0 + 0.03)
    ], r * 0.95, mat, res=4))
    objs.append(k.cyl(f"{name}_ShoeCollar", (x, y, z0 + 0.21), (x, y, z0 + 0.25), r * 1.12, clip_mat, seg=14))
    # hoops / brackets
    L = (z1 - 0.28) - (z0 + 0.30)
    count = max(2, int(L / bracket_every) + 1)
    if wall_y is None:
        wall_y = y + r + 0.14
    for i in range(count):
        cz = (z0 + 0.30) + L * i / float(count - 1)
        # hoop ring around barrel
        objs.append(k.cyl(f"{name}_Hoop{i}", (x, y, cz - 0.016), (x, y, cz + 0.016), r * 1.16, clip_mat, seg=14))
        # standoff arm from pipe back to wall plane
        span = abs(wall_y - y)
        objs.append(k.box(f"{name}_Arm{i}", (x, (y + wall_y) * 0.5, cz), (0.032, max(0.02, span), 0.036),
                          clip_mat, bevel=0.002, seg=1))
        objs.append(k.box(f"{name}_WallPlate{i}", (x, wall_y - 0.008, cz), (0.085, 0.018, 0.060), clip_mat, bevel=0.003, seg=1))
        for sx in (-1, 1):
            screw(k, objs, f"{name}_Scr{i}{sx:+d}", (x + sx * 0.026, wall_y - 0.017, cz), (0, -1, 0),
                  mat=clip_mat, r=0.004, h=0.0016, slot=True, seg=8)


def cable_bundle(k: Kit, objs, name, points, mats=("Black", "RedPaint", "Black"), r=0.007, offsets=None):
    """Parallel sagging cables clipped along a wall (for authentic exposed retrofit wiring)."""
    if offsets is None:
        offsets = [(0.0, 0.0, i * 0.011 - 0.011) for i in range(len(mats))]
    for i, (mat, off) in enumerate(zip(mats, offsets)):
        pts = [(p[0] + off[0], p[1] + off[1], p[2] + off[2]) for p in points]
        objs.append(k.pipe(f"{name}_{i}", pts, r, mat, res=2))


# ======================================================================================
# Soft goods / small close-up details
# ======================================================================================

def gasket_ring(k: Kit, objs, name, center, normal, r_outer, r_inner, mat="Rubber", seg=20,
                thickness=0.003):
    """Flat rubber gasket ring (annulus extruded between outer and inner radius)."""
    _annulus(k, objs, name, center, normal, r_outer, r_inner, thickness, mat, seg=seg)


def knurled_collar(k: Kit, objs, name, p0, p1, r, mat="Steel", seg=14, ribs=10):
    """Cylindrical collar with raised grip ribs (for bottle caps, pump collars, valve bodies)."""
    a, b = Vector(p0), Vector(p1)
    objs.append(k.cyl(name, tuple(a), tuple(b), r, mat, seg=seg))
    d = b - a
    L = d.length
    if L < 1e-4:
        return
    dn = d.normalized()
    ai = _axis_index(dn)
    ref = Vector((0, 0, 1)) if abs(dn.z) < 0.9 else Vector((1, 0, 0))
    u = dn.cross(ref).normalized()
    v = dn.cross(u).normalized()
    rib = r * 0.26
    for i in range(ribs):
        ang = math.tau * i / ribs
        radial = u * math.cos(ang) + v * math.sin(ang)
        c = (a + b) * 0.5 + radial * (r * 0.94)
        size = [rib, rib, rib]
        size[ai] = L * 0.86
        objs.append(k.box(f"{name}_Rib{i}", tuple(c), tuple(size), mat, bevel=0.0, seg=1))


def label_plate(k: Kit, objs, name, center, size, mat="Paper", normal=(0, -1, 0), thickness=0.0012,
                rivets=True, rivet_mat="Brass"):
    """Thin printed/embossed plate (rating plate, room tag, inspection label) with optional corner rivets."""
    mat = _hero_mat(k, mat)
    rivet_mat = _hero_mat(k, rivet_mat)
    c = Vector(center)
    w, h = size
    n = Vector(normal).normalized()
    if abs(n.y) > 0.5:
        objs.append(k.box(name, tuple(c), (w, thickness, h), mat, bevel=0.0008, seg=1))
        if rivets:
            for sx in (-1, 1):
                for sz in (-1, 1):
                    rivet(k, objs, f"{name}_R{sx:+d}{sz:+d}",
                          (c.x + sx * (w * 0.5 - 0.012), c.y + n.y * (thickness * 0.5), c.z + sz * (h * 0.5 - 0.012)),
                          tuple(n), mat=rivet_mat, r=0.0035, h=0.0016)
    elif abs(n.x) > 0.5:
        objs.append(k.box(name, tuple(c), (thickness, w, h), mat, bevel=0.0008, seg=1))
        if rivets:
            for sy in (-1, 1):
                for sz in (-1, 1):
                    rivet(k, objs, f"{name}_R{sy:+d}{sz:+d}",
                          (c.x + n.x * (thickness * 0.5), c.y + sy * (w * 0.5 - 0.012), c.z + sz * (h * 0.5 - 0.012)),
                          tuple(n), mat=rivet_mat, r=0.0035, h=0.0016)
    else:
        objs.append(k.box(name, tuple(c), (w, h, thickness), mat, bevel=0.0008, seg=1))


def cloth_nap(k: Kit, objs, name, center, width, length, mat="Cotton", folds=3, fold_h=0.012,
              thickness=0.004, seed=0.0):
    """Sculpted cloth patch with soft overlapping folds (gently draped towel/nap/sheet corner)."""
    c = Vector(center)
    nx, ny = 14, 14
    verts, faces = [], []
    for j in range(ny + 1):
        v = j / float(ny)
        for i in range(nx + 1):
            u = i / float(nx)
            x = (u - 0.5) * width
            y = (v - 0.5) * length
            edge = math.sin(math.pi * u) * math.sin(math.pi * v)
            wave = math.sin((u * folds + seed) * math.tau) * fold_h * (0.35 + 0.65 * edge)
            ripple = math.cos((v * 2.0 + seed * 0.7) * math.tau) * fold_h * 0.25 * edge
            z = (wave + ripple) * (0.4 + 0.6 * edge)
            # slight corner curl
            z += 0.004 * (u - 0.5) * (v - 0.5) * 2.0
            verts.append((c.x + x, c.y + y, c.z + z))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            faces.append((a, a + 1, a + nx + 2, a + nx + 1))
    mesh = bpy.data.meshes.new(name + "_mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = thickness
    if k.hero:
        obj = C.finalize_mesh(obj, name, "Black", smooth_angle=65.0)
        obj = k._H.set_kind(obj, mat)
    else:
        obj = C.finalize_mesh(obj, name, mat, smooth_angle=65.0)
    objs.append(obj)
