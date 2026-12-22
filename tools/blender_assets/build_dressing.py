"""DEC-WORLD-15 + AAA Props Overhaul (2026-12-21).
Blender -b --factory-startup -P tools/blender_assets/build_dressing.py
Metric meshes with smooth curved/cloth geometry, beveled rims, Catmull-Rom IV/cable splines,
2048x2048 B/R Cycles albedo+smoothness atlases (row 3 reserved for projector masks),
and companion 2048x2048 tangent-space relief normal map (`DressingRelief_Normal.png`).
"""
import json
import struct
import sys
import zlib
from math import pi, sin, cos, sqrt
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector, Euler

sys.path.insert(0, str(Path(__file__).resolve().parent))
import common as C

OUT = C.ROOT / "output" / "set-dressing-1218"
OUT.mkdir(exist_ok=True, parents=True)
bpy.context.preferences.filepaths.save_version = 0
STEEL, PAPER, BLUE, MINT, RED, AMBER, INK, KRAFT, IVORY, GLASS, GOLD, SAGE = range(12)
# Linear albedo, dry roughness
PALETTE = [(.43, .49, .53, .27), (.82, .78, .66, .78), (.09, .28, .44, .81), (.31, .56, .5, .67),
           (.46, .071, .026, .65), (.75, .47, .027, .57), (.025, .034, .038, .52), (.37, .19, .075, .79),
           (.69, .65, .5, .47), (.40, .65, .7, .18), (.49, .33, .13, .32), (.12, .22, .14, .73)]


def _write_png(path: Path, data_u8: np.ndarray):
    h, w, ch = data_u8.shape
    color_type = 2 if ch == 3 else 6
    scan = np.empty((h, w * ch + 1), dtype=np.uint8)
    scan[:, 0] = 0
    scan[:, 1:] = np.ascontiguousarray(data_u8).reshape(h, w * ch)

    def chunk(tag, data):
        return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack('>IIBBBBB', w, h, 8, color_type, 0, 0, 0)
    payload = (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr)
               + chunk(b'IDAT', zlib.compress(scan.tobytes(), 5)) + chunk(b'IEND', b''))
    import os, time
    tmp = path.with_name(f'.{path.name}.{os.getpid()}.tmp')
    for attempt in range(6):
        try:
            with open(tmp, 'wb') as f:
                f.write(payload)
            os.replace(tmp, path)
            return
        except OSError:
            if attempt == 5:
                raise
            time.sleep(0.25 * (attempt + 1))


def bake_relief_normal():
    """Generate a companion 2048x2048 tangent normal map (`DressingRelief_Normal.png`)
    matching the 4x4 swatch grid: brushed stainless, twill hospital cotton, fibrous paper/kraft,
    molded medical polymer/glass micro-grain. Leaves row 3 flat neutral normal."""
    n = 2048
    cell = 512
    hfield = np.zeros((n, n), dtype=np.float32)
    rng = np.random.default_rng(20261221)
    y_g, x_g = np.mgrid[0:cell, 0:cell].astype(np.float32)

    def tile_noise(scale_x, scale_y, amp):
        kx = max(2, int(cell // scale_x))
        ky = max(2, int(cell // scale_y))
        base = rng.standard_normal((ky, kx)).astype(np.float32)
        yy = np.linspace(0, ky - 1, cell, endpoint=False)
        xx = np.linspace(0, kx - 1, cell, endpoint=False)
        yi = yy.astype(np.int32)
        xi = xx.astype(np.int32)
        fy = (yy - yi)[:, None]
        fx = (xx - xi)[None, :]
        fy = fy * fy * (3 - 2 * fy)
        fx = fx * fx * (3 - 2 * fx)
        yi1 = (yi + 1) % ky
        xi1 = (xi + 1) % kx
        v00 = base[yi[:, None], xi[None, :]]
        v10 = base[yi[:, None], xi1[None, :]]
        v01 = base[yi1[:, None], xi[None, :]]
        v11 = base[yi1[:, None], xi1[None, :]]
        return ((v00 * (1 - fx) + v10 * fx) * (1 - fy) + (v01 * (1 - fx) + v11 * fx) * fy) * amp

    for k in range(12):
        row, col = divmod(k, 4)
        if k in (STEEL, GOLD):
            # Fine brushed metal streaks + micro handling scuff
            h = tile_noise(3, 42, 0.24) + tile_noise(18, 18, 0.14) + tile_noise(5, 5, 0.06)
        elif k in (BLUE, MINT, SAGE):
            # Hospital woven cotton twill + soft crease waves
            twill = np.sin((x_g + y_g * 0.5) * 1.15) * np.sin((y_g - x_g * 0.5) * 1.15) * 0.22
            h = twill + tile_noise(28, 28, 0.55) + tile_noise(9, 9, 0.20)
        elif k in (PAPER, KRAFT):
            # Pressed paper/corrugated fiber grain
            rib = (np.sin(x_g * 0.42) * 0.18) if k == KRAFT else 0.0
            h = rib + tile_noise(7, 7, 0.28) + tile_noise(22, 22, 0.34)
        elif k == GLASS:
            # Subtle molded glass optical ripple
            h = tile_noise(48, 48, 0.16) + tile_noise(16, 16, 0.05)
        else:
            # Molded medical polymer / rubber / clinical enamel orange-peel
            h = tile_noise(14, 14, 0.26) + tile_noise(5, 5, 0.14) + tile_noise(36, 36, 0.22)
        # Keep cell borders flat so UV clamping never creates edge seams
        edge = np.minimum(np.minimum(x_g, cell - 1 - x_g), np.minimum(y_g, cell - 1 - y_g))
        mask = np.clip(edge / 10.0, 0.0, 1.0)
        hfield[row * cell:(row + 1) * cell, col * cell:(col + 1) * cell] = h * mask

    # Flip vertically to match PNG top-down layout (row 0 in Blender UV is bottom)
    hf = hfield[::-1]
    dy, dx = np.gradient(hf)
    dx = np.clip(-dx * 1.8, -0.75, 0.75)
    dy = np.clip(dy * 1.8, -0.75, 0.75)
    inv = 127.5 / np.sqrt(1.0 + dx * dx + dy * dy)
    out = np.empty((n, n, 3), dtype=np.uint8)
    out[:, :, 0] = np.clip(128.0 + dx * inv, 0, 255)
    out[:, :, 1] = np.clip(128.0 + dy * inv, 0, 255)
    out[:, :, 2] = np.minimum(255, 128.0 + inv)
    path = C.TEX_DIR / "DressingRelief_Normal.png"
    _write_png(path, out)
    print("DRESSING_RELIEF_NORMAL", path, flush=True)


def bake_atlas(aged):
    """Bake the swatches in linear space. RGB = base colour, A = smoothness.
    Reserved decal row uses RG for relief, B for tint modulation and A for coverage.
    """
    C.fresh_scene()
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 1
    scene.render.bake.margin = 0
    n = 2048
    img = bpy.data.images.new('Dressing', n, n, float_buffer=True, alpha=True)
    img.colorspace_settings.name = 'Non-Color'
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=4, y_subdivisions=4)
    obj = bpy.context.object
    assert len(obj.data.polygons) == 16
    for k, (r, g, b, rough) in enumerate(PALETTE):
        mat = bpy.data.materials.new('Swatch%02d' % k)
        mat.use_nodes = True
        nodes, link = mat.node_tree.nodes, mat.node_tree.links.new
        bs = nodes.get('Principled BSDF')
        noise = nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value = (24 if aged else 64) + k
        noise.inputs['Detail'].default_value = 6
        noise.inputs['Roughness'].default_value = .74
        ramp = nodes.new('ShaderNodeValToRGB')
        low, high = ramp.color_ramp.elements
        low.position, high.position = (.29, .60) if aged else (.22, .74)
        low.color = (.068, .051, .024, 1) if aged else (r * .68, g * .70, b * .68, 1)
        high.color = (r, g, b, 1)
        link(noise.outputs['Fac'], ramp.inputs[0])
        link(ramp.outputs[0], bs.inputs['Base Color'])
        bs.inputs['Roughness'].default_value = min(.96, rough + (.13 if aged else 0))
        tex = nodes.new('ShaderNodeTexImage')
        tex.image = img
        nodes.active = tex
        obj.data.materials.append(mat)
    for face in obj.data.polygons:
        x, y, _ = face.center
        face.material_index = min(11, int(2 * x + 2) + int(2 * y + 2) * 4)
    a = np.empty((n, n, 4), dtype=np.float32)
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'})
    img.pixels.foreach_get(a.ravel())
    roughness = np.empty_like(a)
    bpy.ops.object.bake(type='ROUGHNESS')
    img.pixels.foreach_get(roughness.ravel())
    a[:, :, 3] = np.clip(1 - roughness[:, :, 0], .02, .98)
    for k, swatch in enumerate(PALETTE):
        row, col = divmod(k, 4)
        cell = a[row * 512 + 8:row * 512 + 504, col * 512 + 8:col * 512 + 504, 3]
        assert np.ptp(cell) < .01 and abs(float(cell.mean()) - max(.04, 1 - swatch[-1] - .13 * aged)) < .01
    y, x = np.mgrid[-1:1:512j, -1:1:512j]
    radius = np.hypot(x, y)
    phi = np.arctan2(y, x)
    rim = .72 + .12 * np.sin(5 * phi) + .054 * np.sin(9 * phi) + .047 * np.sin(41 * phi)
    jitter = np.sin(x * 23 + y * 37) * np.cos(y * 44 - x * 51)
    scratch = np.zeros_like(x)
    for j in range(7):
        scratch = np.maximum(
            scratch,
            np.maximum(0, 1 - abs(y + .51 - j * .16 - .06 * np.sin(x * 3 + j) + jitter * .012) / (.025 + .012 * sin(j)))
            * (np.abs(x) < .83 - .10 * cos(j)),
        )
    stain = np.maximum(
        np.clip((rim - radius) * 22, 0, 1) * (.45 + .4 * np.exp(-((radius - rim + .075) * 24) ** 2)),
        (np.cos(x * 20) * np.sin(y * 29) > .93) * .72,
    )
    sole = np.minimum(np.hypot((x + .08 + y * .19) * 2.8, (y - .32) * 2.0), np.hypot((x - .12) * 3.6, (y + .5) * 3.0))
    step = (sole < 1) * (.5 + .45 * np.cos(67 * y + 12 * np.abs(x)))
    wet = np.clip((rim - radius + .026 * jitter) * 28, 0, 1)
    if not aged:
        wet = np.clip((.78 * rim - radius + .012 * jitter) * 26, 0, 1)
        scratch *= (np.abs(y) < .30) * .65
        stain *= .54
        step *= .68
    for k, mask in enumerate([scratch, stain, step, wet]):
        v = a[1536:, k * 512:(k + 1) * 512]
        h = .17 * np.sin(np.hypot(x - .31, y - .23) * 89) * np.exp(-radius * 2.7) if k == 3 else mask
        dy, dx = np.gradient(h)
        v[:, :, 0] = .5 - np.clip(dx * 1.35, -.34, .34)
        v[:, :, 1] = .5 - np.clip(dy * 1.35, -.34, .34)
        v[:, :, 2] = .79 + .08 * jitter
        v[:, :, 3] = mask * np.clip((.96 - np.maximum(abs(x), abs(y))) * 17, 0, 1)
    rgb = a[:, :, :3]
    rgb[:] = np.where(rgb <= .0031308, rgb * 12.92, 1.055 * np.maximum(rgb, 0) ** (1 / 2.4) - .055)
    rgba = np.round(255 * np.clip(a[::-1], 0, 1)).astype('uint8')
    path = C.TEX_DIR / ('CAMPUS2_Dressing_' + ('R' if aged else 'B') + '.png')
    _write_png(path, rgba)
    print('CYCLES_PBR', path, flush=True)


def _catmull_rom(ctrl, steps=48):
    pts = [Vector(p) for p in ctrl]
    if len(pts) < 2:
        return pts
    ext = [pts[0] + (pts[0] - pts[1])] + pts + [pts[-1] + (pts[-1] - pts[-2])]
    out = []
    segs = len(pts) - 1
    for i in range(steps + 1):
        u = i / steps * segs
        s = min(segs - 1, int(u))
        t = u - s
        p0, p1, p2, p3 = ext[s], ext[s + 1], ext[s + 2], ext[s + 3]
        t2, t3 = t * t, t * t * t
        pos = 0.5 * (
            (2.0 * p1)
            + (-p0 + p2) * t
            + (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2
            + (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3
        )
        out.append(pos)
    return out


class Part:
    def __init__(self):
        self.v, self.faces, self.cells, self.smooth = [], [], [], []

    def face(self, cell, *indices, smooth=False):
        self.faces.append(indices)
        self.cells.append(cell)
        self.smooth.append(smooth)

    def box(self, cell, p, size, rot=(0, 0, 0), bevel=0.0):
        """Solid box with optional clean 1-step chamfer bevel so specular rims catch highlights."""
        m = Euler(rot).to_matrix()
        p = Vector(p)
        sx, sy, sz = size[0] * 0.5, size[1] * 0.5, size[2] * 0.5
        b = min(bevel, sx * 0.42, sy * 0.42, sz * 0.42)
        if b <= 1e-5:
            j = len(self.v)
            for z in (-1, 1):
                for x, y in [(-1, -1), (1, -1), (1, 1), (-1, 1)]:
                    self.v.append(p + m @ Vector((x * sx, y * sy, z * sz)))
            self.face(cell, j + 3, j + 2, j + 1, j, smooth=False)
            self.face(cell, j + 4, j + 5, j + 6, j + 7, smooth=False)
            for a in range(4):
                k = (a + 1) % 4
                self.face(cell, j + a, j + k, j + 4 + k, j + 4 + a, smooth=False)
            return
        # 4-layer octagonal chamfered prism (rounded-corner box with top & bottom bevels)
        ix, iy, iz = sx - b, sy - b, sz - b
        rings = [
            (-sz, [(ix, -iy), (ix, iy), (-ix, iy), (-ix, -iy)]),  # collapsed bottom inset -> use 8-pt ring
        ]
        def ring_pts(rx, ry, b_xy):
            bx = rx - b_xy
            by = ry - b_xy
            return [
                (-bx, -ry), (bx, -ry), (rx, -by), (rx, by),
                (bx, ry), (-bx, ry), (-rx, by), (-rx, -by),
            ]
        layers = [
            (-sz, ring_pts(ix, iy, b * 0.25)),
            (-iz, ring_pts(sx, sy, b)),
            (iz,  ring_pts(sx, sy, b)),
            (sz,  ring_pts(ix, iy, b * 0.25)),
        ]
        j = len(self.v)
        for z_val, pts2 in layers:
            for px, py in pts2:
                self.v.append(p + m @ Vector((px, py, z_val)))
        for li in range(len(layers) - 1):
            r0 = j + li * 8
            r1 = r0 + 8
            for a in range(8):
                k = (a + 1) % 8
                self.face(cell, r0 + a, r0 + k, r1 + k, r1 + a, smooth=(li != 1))
        self.face(cell, *reversed(range(j, j + 8)), smooth=False)
        self.face(cell, *range(j + 24, j + 32), smooth=False)

    def profile(self, cell, p, rings, count=18, aspect=1.0, warp=None, smooth=True, cap_bot=True, cap_top=True, rot=(0, 0, 0)):
        j = len(self.v)
        m = Euler(rot).to_matrix()
        p = Vector(p)
        for row, (radius, h) in enumerate(rings):
            for a in range(count):
                t = 2 * pi * a / count
                pt = Vector((radius * cos(t), radius * sin(t) * aspect, h))
                if warp:
                    pt = Vector(warp(row, t, *pt))
                self.v.append(p + m @ pt)
                if row:
                    i = j + (row - 1) * count + a
                    b = j + (row - 1) * count + (a + 1) % count
                    self.face(cell, i, b, b + count, i + count, smooth=smooth)
        if cap_bot:
            self.face(cell, *reversed(range(j, j + count)), smooth=False)
        if cap_top:
            self.face(cell, *range(len(self.v) - count, len(self.v)), smooth=False)

    def cord(self, cell, pts, radius=.004, sides=10, smooth=True, cap=True):
        pts = list(map(Vector, pts))
        normal = Vector((1, 0, 0))
        start_j = len(self.v)
        for i, p in enumerate(pts):
            tangent = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])
            if tangent.length < 1e-6:
                tangent = Vector((0, 0, -1))
            else:
                tangent.normalize()
            axis = tangent.cross(normal)
            if axis.length < .01:
                axis = tangent.orthogonal()
            axis.normalize()
            normal = axis.cross(tangent).normalized()
            j = len(self.v)
            for a in range(sides):
                t = 2 * pi * a / sides
                self.v.append(p + radius * (normal * cos(t) + axis * sin(t)))
                if i:
                    k = j + (a + 1) % sides
                    self.face(cell, j + a - sides, k - sides, k, j + a, smooth=smooth)
        if cap and len(pts) >= 2:
            self.face(cell, *reversed(range(start_j, start_j + sides)), smooth=False)
            end_j = len(self.v) - sides
            self.face(cell, *range(end_j, end_j + sides), smooth=False)

    def fabric(self, cell, nx, ny, shape, smooth=True):
        j = len(self.v)
        for b in range(ny + 1):
            for a in range(nx + 1):
                self.v.append(Vector(shape(a / nx, b / ny)))
                if a * b:
                    i = j + b * (nx + 1) + a
                    self.face(cell, i - nx - 2, i - nx - 1, i, i - 1, smooth=smooth)

    def finish(self, name, aged):
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(self.v, [], self.faces)
        mesh.update()
        o = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(o)
        uv = mesh.uv_layers.new(name="UVMap")
        kinds = sorted(set(cell in (STEEL, GOLD) for cell in self.cells))
        for metal in kinds:
            key = 'CAMPUS2_Dressing' + ('Metal' if metal else '') + ('R' if aged else 'B')
            mat = bpy.data.materials.get(key) or bpy.data.materials.new(key)
            mat.use_nodes = True
            bs = mat.node_tree.nodes.get('Principled BSDF')
            tex = next((n for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE'), None) or mat.node_tree.nodes.new('ShaderNodeTexImage')
            tex.image = bpy.data.images.load(str(C.TEX_DIR / ('CAMPUS2_Dressing_' + ('R' if aged else 'B') + '.png')), check_existing=True)
            mat.node_tree.links.new(tex.outputs[0], bs.inputs[0])
            bs.inputs['Metallic'].default_value = .79 if metal else 0
            mesh.materials.append(mat)
        limits = [(min(v[i] for v in self.v), max(v[i] for v in self.v)) for i in range(3)]
        for f, cell, sm in zip(mesh.polygons, self.cells, self.smooth):
            f.material_index = kinds.index(cell in (STEEL, GOLD))
            f.use_smooth = sm
            major = max(range(3), key=lambda i: abs(f.normal[i]))
            u, v = [i for i in range(3) if i != major]
            for idx in f.loop_indices:
                point = self.v[mesh.loops[idx].vertex_index]

                def coord(i):
                    low, high = limits[i]
                    return .036 + .928 * (point[i] - low) / max(high - low, .0001)

                uv.data[idx].uv = ((cell % 4 + coord(u)) * .25, (cell // 4 + coord(v)) * .25)
        count = sum(len(f) - 2 for f in self.faces)
        print('DRESSING_MESH', name, count, flush=True)
        return o, count


def clinical(tag, r):
    a = Part()
    if tag in ('Tray', 'Kidney', 'Bedpan'):
        bend = {'Tray': .003, 'Kidney': .042, 'Bedpan': .018}[tag]
        k = {'Tray': .165, 'Kidney': .114, 'Bedpan': .177}[tag]
        h = .087 if tag == 'Bedpan' else .033

        def rim(row, t, x, y, z):
            if tag == 'Tray':
                x, y = [np.sign(v) * abs(v / k) ** .42 * k for v in (x, y)]
                y *= .73
            return x, y + bend * cos(2 * t), z

        rings = [
            (k * .70, 0.0), (k * .80, .0015), (k * .89, .0045), (k * .95, .012),
            (k * .985, h * .52), (k, h - .007), (k + .0055, h - .002), (k + .0045, h + .0025),
            (k - .003, h + .0035), (k - .011, h), (k * .82 if tag != 'Bedpan' else k * .56, h - .008),
            (k * .80, h * .46), (k * .74, .010), (k * .65, .007),
        ]
        a.profile(STEEL, (0, 0, 0), rings, 48, .67, rim)
        if tag == 'Bedpan':
            # Contoured ergonomic rear carry handle loop + weld gussets tucked inside 0.355m world-AABB budget
            hpts = _catmull_rom([
                (-k * .82, -.036, h * .68), (-k * .97, -.032, h * .64),
                (-k * .99, 0.0, h * .60), (-k * .97, .032, h * .64), (-k * .82, .036, h * .68),
            ], 24)
            a.cord(STEEL, hpts, .0065, sides=14)
            for sy in (-1, 1):
                a.box(STEEL, (-k * .82, sy * .036, h * .68), (.022, .016, .018), bevel=.003)
            # Inner reinforcing splash baffle rib & subtle stamped side handles
            a.profile(STEEL, (0, 0, .010), [(k * .52, 0), (k * .54, .004), (k * .52, .007)], 32, .62)
            for sy in (-1, 1):
                a.cord(STEEL, _catmull_rom([
                    (-.055, sy * k * .61, h * .82), (0, sy * k * .65, h * .86), (.055, sy * k * .61, h * .82)
                ], 14), .0042, sides=10)
        elif tag == 'Kidney':
            # Folded surgical cotton gauze wad + curved dressing forceps + ampoule resting inside kidney dish
            a.fabric(IVORY if r else PAPER, 18, 14, lambda u, v: (
                -.022 + (u - .5) * .068, -.004 + (v - .5) * .048,
                .010 + .014 * (sin(u * pi) ** .7) * (sin(v * pi) ** .7) + .003 * sin(16 * u + 4 * v),
            ), smooth=True)
            # Curved stainless dressing forceps resting across rim
            for off in (-.006, .006):
                fpts = _catmull_rom([(-.078, -.018, .018), (-.010, off * 1.1, .020), (.055, off * .6, .028), (.092, off * .2, .036)], 18)
                a.cord(STEEL, fpts, .0026, sides=10)
            a.profile(STEEL, (-.078, -.018, .018), [(.005, -.002), (.005, .002)], 12)
            # Glass antiseptic vial resting beside swab
            a.profile(AMBER if r else GLASS, (.032, .018, .010), [
                (.008, 0), (.010, .004), (.010, .028), (.006, .035), (.006, .042), (.007, .045),
            ], 20, rot=(0, 1.38 if r else 0.12, .45))
        elif tag == 'Tray':
            # Articulated stainless surgical scissors/forceps with finger rings + pivot rivet + sterile cups + vials
            for side in (-1, 1):
                blade = _catmull_rom([(-.092, side * .002, .014), (-.010, side * .005, .015), (.068, side * .014, .016)], 16)
                a.cord(STEEL, blade, .0028, sides=10)
                ring_pts = [(.086 + .014 * cos(t), side * .022 + .011 * sin(t), .016) for t in [i * 2 * pi / 16 for i in range(17)]]
                a.cord(STEEL, ring_pts, .0024, sides=8)
            a.profile(GOLD, (-.010, 0, .013), [(.0042, 0), (.0042, .0045)], 12)
            # Antiseptic cotton bowl + folded sterile pads + 2 glass medicine ampoules
            a.profile(STEEL, (-.072, .044, .010), [
                (.020, 0), (.026, .006), (.029, .022), (.031, .026), (.027, .026), (.024, .008),
            ], 24)
            a.fabric(IVORY if r else PAPER, 14, 12, lambda u, v: (
                -.072 + (u - .5) * .040, .044 + (v - .5) * .040,
                .019 + .010 * sin(u * pi) * sin(v * pi) + .002 * sin(14 * u),
            ), smooth=True)
            for idx, (vx, vy, tilt) in enumerate([(.044, .048, 0.0 if not r else 1.45), (.076, .038, 0.0 if not r else 1.52)]):
                a.profile(BLUE if idx == 0 else AMBER, (vx, vy, .011), [
                    (.011, 0), (.0125, .005), (.0125, .030), (.007, .038), (.007, .046), (.0085, .049),
                ], 20, rot=(tilt, 0, .35 * idx))
        if r:
            a.fabric(RED, 16, 12, lambda u, v: ((u - .5) * .068, .015 + (v - .5) * .044,
                                                .0105 + .003 * sin(14 * u) * cos(12 * v)), smooth=True)
    elif tag == 'Urinal':
        rings = [
            (.062, 0.0), (.082, .003), (.102, .012), (.113, .028), (.115, .062), (.106, .082),
            (.092, .098), (.076, .114), (.056, .134), (.053, .154), (.059, .161), (.054, .164),
            (.045, .162), (.042, .146), (.040, .112),
        ]
        a.profile(STEEL, (0, 0, 0), rings, 38, .58, lambda i, t, x, y, z: (x + max(0, i - 5) * .010, y, z))
        hpts = _catmull_rom([(-.094, 0, .038), (-.132, 0, .062), (-.130, 0, .112), (-.090, 0, .125), (-.044, 0, .104)], 28)
        a.cord(STEEL, hpts, .0076, sides=14)
        # Welded handle collar pads + hinged flip-cap + thumb tab + volumetric gauge ridges
        for hz in (.038, .104):
            a.box(STEEL, (-.084, 0, hz), (.018, .022, .014), bevel=.003)
        a.profile(BLUE if not r else IVORY, (.090, 0, .162), [
            (.046, 0), (.050, .004), (.050, .010), (.045, .015), (.032, .017),
        ], 28)
        a.box(BLUE if not r else IVORY, (.136, 0, .168), (.024, .018, .008), bevel=.002)
        for gz in (.036, .062, .086):
            a.box(STEEL, (0, -.066, gz), (.022, .003, .0025), bevel=.0006)
    elif tag == 'Blister':
        # Primary embossed foil blister card with perimeter crimp flange + 10 sculpted pill wells
        a.box(STEEL, (0, 0, .002), (.068, .115, .004), bevel=.0015)
        for sx in (-1, 1):
            a.box(STEEL, (sx * .031, 0, .0042), (.003, .108, .0018), bevel=.0005)
        for sy in (-1, 1):
            a.box(STEEL, (0, sy * .054, .0042), (.062, .003, .0018), bevel=.0005)
        for i in range(10):
            px = (i % 2 - .5) * .028
            py = (i // 2 - 2.0) * .0205
            popped = r or i < 3
            if popped:
                a.profile(INK, (px, py, .004), [(.0092, 0), (.0084, .0022), (.0060, .0008), (.0032, .0016)], 20)
                a.fabric(STEEL, 6, 5, lambda u, v, x0=px, y0=py: (
                    x0 + (u - .3) * .014, y0 + (v - .5) * .012, .0045 + .005 * u + .0015 * sin(9 * v)
                ), smooth=True)
            else:
                a.profile(IVORY, (px, py, .004), [
                    (.0094, 0), (.0092, .0028), (.0082, .0060), (.0054, .0080), (.0020, .0086),
                ], 22)
                a.profile(RED if i % 3 == 0 else PAPER, (px, py, .0042), [(.0065, 0), (.0066, .0045), (.0042, .0068)], 18)
        # Companion partially-used blister strip angled beside primary + 3 loose spilled capsules/tablets!
        ox, oy = .056, -.018
        a.box(STEEL, (ox, oy, .0022), (.046, .072, .0035), (0, 0, .38), bevel=.0012)
        for k in range(4):
            lx = ox + ((k % 2) - .5) * .020
            ly = oy + ((k // 2) - .5) * .026
            a.profile(AMBER if k % 2 else IVORY, (lx, ly, .004), [(.0078, 0), (.0074, .005), (.0035, .0074)], 18)
        for tx, ty, yaw, c1, c2 in [(-.052, -.026, .4, RED, PAPER), (-.044, -.042, 1.1, BLUE, IVORY), (.040, .044, -.6, PAPER, PAPER)]:
            a.profile(c1, (tx, ty, .0045), [(.0035, -.007), (.0044, -.004), (.0044, 0)], 16, rot=(pi / 2, 0, yaw))
            a.profile(c2, (tx, ty, .0045), [(.0044, 0), (.0044, .004), (.0035, .007)], 16, rot=(pi / 2, 0, yaw))
    elif tag == 'Bottle':
        # Smooth 42-seg molded Vietnamese glass NaCl 0.9% infusion bottle w/ punt base, graduated rings, wire bail & stopper
        a.profile(GLASS, (0, 0, 0), [
            (.024, .004), (.032, 0.0), (.040, .004), (.0438, .014), (.0438, .142), (.0415, .158),
            (.032, .174), (.020, .188), (.0155, .196), (.0176, .206), (.015, .213),
        ], 42)
        # Aluminum crimp collar + tear-off ring + ribbed medical rubber septum stopper
        a.profile(STEEL, (0, 0, .204), [(.0176, 0), (.0186, .003), (.0186, .011), (.0160, .014)], 32)
        a.profile(MINT if not r else IVORY, (0, 0, .214), [(.0138, 0), (.0140, .005), (.0115, .008), (.006, .0085)], 26)
        # Wrapped medical paper label + blue clinical band + graduated glass volumetric ticks
        a.profile(PAPER, (0, 0, .048), [(.0443, 0), (.0445, .003), (.0445, .068), (.0441, .071)], 40)
        a.profile(BLUE if not r else SAGE, (0, 0, .118), [(.0446, 0), (.0446, .009)], 40)
        for gz in (.030, .060, .090, .120, .136):
            a.profile(GLASS, (0, 0, gz), [(.0439, 0), (.0449, .002), (.0439, .004)], 32)
        # Hanging stainless steel wire hanger bail wrapped around bottle base
        bail_ring = [(.046 * cos(t), .046 * sin(t), .024) for t in [i * 2 * pi / 28 for i in range(29)]]
        a.cord(STEEL, bail_ring, .0016, sides=8)
        bail_loop = _catmull_rom([(-.046, 0, .024), (-.049, -.010, -.018 if r else .002), (0, -.026 if r else -.048, -.022 if r else -.012), (.049, -.010, -.018 if r else .002), (.046, 0, .024)], 22)
        a.cord(STEEL, bail_loop, .0015, sides=8)
        if r:
            cpts = _catmull_rom([(.040, 0, .010), (.0438, .002, .034), (.0440, -.007, .062),
                                 (.0434, -.011, .095), (.0426, -.006, .128)], 28)
            a.cord(INK, cpts, .0015, sides=8)
    elif tag.startswith('Line'):
        # Smooth 72-step gravity-draped Catmull-Rom IV drip line + vented drip chamber + winged roller clamp + Y-port + Luer hub
        k = int(tag[-1])
        sway = (0.075 if r else 0.036) * (0.85 + 0.15 * k)
        ctrl = [
            (0.0, 0.0, 0.0),
            (0.038 + 0.012 * k, -0.020, -0.14),
            (0.088 + sway * 0.4, -0.048 - 0.018 * k, -0.34),
            (0.142 + sway * 0.85, -0.068 + 0.022 * (k - 2), -0.58),
            (0.190 + sway * 0.35, -0.082 - 0.015 * k, -0.82),
            (0.220, -0.093, -1.03),
        ]
        pts = _catmull_rom(ctrl, steps=72)
        a.cord(GLASS, pts, .0036, sides=14, smooth=True)
        # Lathed translucent drip chamber + internal spike dripper + air-vent cap (idx 10)
        dc = pts[10]
        a.profile(GLASS, (dc.x, dc.y, dc.z - .032), [
            (.0042, 0.0), (.0088, .006), (.0098, .014), (.0098, .050),
            (.0084, .058), (.0050, .065),
        ], 26)
        a.profile(IVORY, (dc.x, dc.y, dc.z + .030), [(.0086, 0), (.0090, .007), (.0054, .012)], 22)
        a.box(RED, (dc.x + .010, dc.y, dc.z + .027), (.006, .005, .012), bevel=.0015)
        # Winged anatomical roller-clamp body + ribbed thumb wheel (idx 34)
        rc = pts[34]
        a.box(IVORY, (rc.x, rc.y, rc.z), (.015, .017, .048), bevel=.003)
        a.profile(BLUE if not r else AMBER, (rc.x + .0075, rc.y, rc.z + .004),
                  [(.0065, -.0045), (.0080, -.0025), (.0080, .0025), (.0065, .0045)], 22, rot=(0, pi / 2, 0))
        # Y-injection septum port + rubber bung (idx 56)
        yp = pts[56]
        a.profile(IVORY, (yp.x, yp.y, yp.z - .011), [(.0050, 0), (.0062, .008), (.0062, .020), (.0050, .024)], 18)
        a.cord(IVORY, [yp, yp + Vector((.016, -.009, .016))], .0040, sides=12)
        a.profile(AMBER, (yp.x + .016, yp.y - .009, yp.z + .016), [(.0046, 0), (.0046, .006)], 14)
        # Lathed Luer-lock connector + wing ears + protective cap at line end
        en = pts[-1]
        a.profile(RED if r else MINT, (en.x, en.y, en.z - .018), [
            (.0038, 0.0), (.0060, .006), (.0076, .014), (.0070, .026), (.0044, .036),
        ], 22)
        a.box(MINT if not r else IVORY, (en.x, en.y, en.z - .004), (.020, .004, .008), bevel=.001)
    elif tag == 'Gauze':
        # 4 stacked folded woven cotton gauze pads with crinkled hems + adhesive tape spool + hollow bandage roll
        for i in range(4):
            a.box(IVORY if i != 1 else PAPER, (0, 0, .007 + .012 * i), (.084, .074, .011), (0, 0, .14 * i), bevel=.0035)
        a.profile(PAPER, (.056, .028, 0), [
            (.028, 0), (.032, .004), (.0335, .044), (.030, .049), (.016, .049), (.0145, .005),
        ], 32)
        a.fabric(IVORY, 16, 10, lambda u, v: (.056 + .031 + .040 * u, .028 - .022 * u + (v - .5) * .045,
                                              .004 + .034 * (1 - u) ** 1.4 + .0025 * sin(16 * u)), smooth=True)
        a.fabric(RED if r else PAPER, 26, 22,
                 lambda u, v: (.066 * (u - .5), .070 * (v - .5),
                               .054 + .006 * sin(16 * u + 2 * v) * cos(8 * v) + .0025 * sin(26 * u)), smooth=True)
        # Medical adhesive tape spool resting beside gauze stack
        a.profile(PAPER, (-.062, .022, 0), [
            (.024, 0), (.025, .002), (.025, .022), (.024, .024), (.013, .024), (.013, .002),
        ], 28)
        a.profile(BLUE, (-.062, .022, .001), [(.0132, 0), (.0132, .022)], 24)
        # Stainless bandage clip resting atop gauze
        a.box(STEEL, (.032, -.026, .010), (.026, .014, .004), (0, 0, .42), bevel=.001)
    return a


def textile(tag, r):
    a = Part()
    if tag in ('Fold', 'Thrown', 'Crushed'):
        k = ['Fold', 'Thrown', 'Crushed'].index(tag)
        width = (.71, .88, .82)[k]
        depth = (.37, .95, .70)[k]

        def folds(u, v):
            edge = min(u, v, 1 - u, 1 - v)
            ripple = (.44 * sin(20 * u + 4 * v) + .30 * sin(16 * v + 6 * u)
                      + .18 * cos(11 * u - 5 * v) + .08 * sin(34 * u + 12 * v))
            height = (.036 + .068 * min(1, edge * 16) + (k + .25) * .025 * ripple) * (.70 if r else 1)
            return ((u - .5) * width + .026 * k * sin(5 * v),
                    (v - .5) * depth + .038 * k * cos(6 * u),
                    max(.012, height))

        nx, ny = 38, 30
        a.fabric([MINT, BLUE, IVORY][k], nx, ny, folds, smooth=True)
        for side in [0, 1]:
            a.fabric(BLUE, nx, 3, lambda u, v: (*folds(u, side)[:2], folds(u, side)[2] * v), smooth=True)
            a.fabric(MINT, 3, ny, lambda u, v: (*folds(side, v)[:2], folds(side, v)[2] * u), smooth=True)
        if k == 2:
            # Plump sculpted pillow with pinched seam piping edges
            a.fabric(PAPER, 30, 22, lambda u, v: (
                .58 * (u - .5), .33 + .33 * v,
                .012 + (.052 if r else .094) * (sin(u * pi) ** .78) * (sin(v * pi) ** .78)
                + .005 * sin(14 * u) * cos(10 * v),
            ), smooth=True)
        else:
            a.box(SAGE, (0, 0, .009), (.68, .34, .018), bevel=.005)
    if tag == 'Curtain':
        # AAA B<->R Physical Deformation Hero Curtain:
        #   B: crisp evenly hung hospital privacy curtain with stainless header gliders
        #   R: 4 slipped/torn grommets sagging violently -0.68m diagonally, 4 empty dangling steel hooks left on track,
        #      deep diagonal gravity-tension pleats & jagged frayed/tattered lower hem!
        def pleat(u, v):
            if r:
                # Right 48% tore loose from rings -> steep diagonal catenary sag + twisted gravity wave
                slip = max(0.0, (u - .48) / .52)
                sag = (slip ** 1.42) * .68
                diag_wave = .062 * sin(24 * u - 5.2 * v) * slip
                primary = .054 * cos(42 * u) + .020 * sin(14 * u + 3.2 * v) + diag_wave
                secondary = .009 * sin(86 * u - 5.0 * v) * v
                fray = .055 * (abs(sin(23 * u + 1.1)) * cos(11 * u)) * (v ** 4) * (.35 + .65 * slip)
                return (.98 * u - .05 * slip * v,
                        primary + secondary,
                        -1.93 * v - sag * (1 - .58 * v) - fray + .018 * sin(38 * u) * v)
            else:
                sag = (max(0, u - .68) / .32) ** 1.48 * .055
                primary = .052 * cos(38 * u) + .016 * sin(12 * u + 2.6 * v)
                secondary = .007 * sin(78 * u - 4.0 * v) * v
                hem_roll = .006 * max(0.0, (v - 0.93) / 0.07)
                return (1.42 * u,
                        primary + secondary + hem_roll,
                        -1.93 * v - sag * (1 - .69 * v) + .014 * sin(35 * u) * v)

        a.fabric(MINT, 56, 22, lambda u, v: pleat(u, v * .91), smooth=True)
        a.fabric(SAGE, 56, 4, lambda u, v: pleat(u, .91 + .09 * v), smooth=True)
        # Reinforced white header tape band with 12 brass grommets & steel glider hooks
        for k in range(12):
            u = k / 11.0
            x, y, z = pleat(u, 0)
            a.profile(GOLD, (x, y, z - .022), [(.013, 0), (.016, .004), (.016, .018), (.012, .023)], 16)
            if not r or u <= .48:
                # Intact steel glider hook connecting grommet up to track
                a.cord(STEEL, [(x, y, z - .004), (x, y + .005, z + .018), (x, y, z + .034)], .0024, sides=8)
        if r:
            # 4 empty snapped steel hook-rings left dangling on the bare ceiling track where curtain ripped loose!
            for ek in range(4):
                ex = .56 + ek * .135
                a.profile(STEEL, (ex, 0.0, .024), [(.008, 0), (.009, .008), (.007, .014)], 14)
                a.cord(STEEL, [(ex, 0.0, .022), (ex + .008 * sin(ek * 2.1), .006, -.018), (ex + .014 * cos(ek), -.005, -.042)], .0024, sides=8)
    if tag == 'Towel':
        a.fabric(IVORY, 32, 36, lambda u, v: (
            (u - .5) * .278 + (.018 * r * sin(v * pi)),
            .033 * cos(pi * v) + .010 * sin(16 * u) + .004 * sin(31 * u + 4 * v),
            -.43 * abs(v - .5) * 1.7 + .015 * sin(18 * u) + .021 - (.028 * r * u),
        ), smooth=True)
        for sz in (-.32, -.285):
            a.fabric(BLUE, 32, 4, lambda u, v, z0=sz: (
                (u - .5) * .278,
                -.036 + .010 * sin(16 * u),
                z0 + .014 * v + .015 * sin(18 * u),
            ), smooth=True)
    if tag == 'Tote':
        f = .48 if r else 1.0
        a.profile(SAGE, (0, 0, 0), [
            (.126, 0), (.166, .008), (.186, .020), (.194, .052), (.188, .115 * f),
            (.178, .178 * f), (.164, .232 * f), (.154, .236 * f),
            (.146, .222 * f), (.138, .055),
        ], 42, .56, lambda i, t, x, y, z: (x + .015 * sin(5 * t) + .005 * cos(11 * t), y + .017 * cos(t * 6), z * (1 + .08 * sin(3 * t))))
        # Stitched rim cuff + 4 brass grommet rivets + twin braided rope handles + protruding rolled towel/papers inside!
        for s in [-1, 1]:
            hpts = _catmull_rom([
                (.105 * cos(i * pi / 9), s * (.074 + .012 * sin(i)), (.19 + .148 * sin(i * pi / 9)) * f)
                for i in range(10)
            ], 32)
            a.cord(KRAFT, hpts, .010, sides=14, smooth=True)
            for gx in (-.105, .105):
                a.profile(GOLD, (gx, s * .078, .205 * f), [(.008, -.003), (.008, .003)], 14, rot=(pi / 2, 0, 0))
        # Rolled magazine / hospital intake booklet peeking out of tote
        a.profile(PAPER, (.04, 0, .14 * f), [(.024, 0), (.026, .16 * f), (.022, .17 * f)], 20, rot=(.18, .26 if r else .08, .2))
        a.fabric(IVORY, 16, 12, lambda u, v: (
            -.04 + (u - .5) * .12, (v - .5) * .08, (.16 + .05 * sin(u * pi) * sin(v * pi)) * f
        ), smooth=True)
    return a


def cables(tag, r):
    a = Part()
    if tag == 'Coil':
        pts = [
            (.27 * i / 144,
             .0118 * cos(i * 0.56),
             .014 + .0118 * sin(i * 0.56) + (.044 if r else .007) * sin(i * pi / 144))
            for i in range(145)
        ]
        a.cord(INK, pts, .0032, sides=10, smooth=True)
        for ep in (pts[0], pts[-1]):
            a.box(INK, ep, (.020, .013, .013), bevel=.0025)
            a.box(GLASS, (ep[0], ep[1], ep[2] + .005), (.012, .010, .006), bevel=.001)
    if tag == 'Lead':
        ctrl = [
            (.21 * (1 - cos(i * pi / 14)) + .026 * sin(i * 1.05),
             .038 * sin(i * .70),
             -i / 14 - .085 * r * sin(i * .62))
            for i in range(15)
        ]
        pts = _catmull_rom(ctrl, steps=72)
        a.cord(INK, pts, .0060, sides=14, smooth=True)
        end = pts[-1]
        a.profile(INK, (end.x, end.y, end.z + .028), [(.008, 0), (.011, .010), (.010, .016), (.0125, .022), (.013, .028)], 20)
        a.box(INK, end, (.042, .028, .064), bevel=.006)
        for sx in (-1, 1):
            a.profile(GOLD, (end.x + sx * .0095, end.y, end.z - .048), [(.0024, 0), (.0026, .018), (.0018, .021)], 14)
    if tag == 'Strip':
        a.box(IVORY, (0, 0, .021), (.226, .082, .042), bevel=.006)
        for x in [-.068, -.004, .060]:
            a.box(PAPER, (x, 0, .0425), (.054, .062, .005), bevel=.002)
            a.profile(INK, (x, 0, .045), [(.016, 0), (.0185, .0015), (.014, .0015)], 24, cap_top=False)
            for s in [-1, 1]:
                a.profile(INK, (x, s * .011, .045), [(.0046, 0), (.0046, .003)], 16)
                a.box(GOLD, (x, s * .011, .043), (.004, .002, .004), bevel=.0005)
        a.box(RED, (.096, 0, .044), (.016, .024, .008), (0.14, 0, 0), bevel=.002)
        a.profile(INK, (.114, 0, .022), [(.010, 0), (.009, .006), (.008, .012), (.007, .018)], 18, rot=(0, pi / 2, 0))
        cpts = _catmull_rom([(.114, 0, .022), (.145, -.002, .020), (.192, -.018, .011), (.242, -.050, .007)], 36)
        a.cord(INK, cpts, .0060, sides=14, smooth=True)
        # Mounting screw tabs & brass screws at corners
        for sx in (-1, 1):
            for sy in (-1, 1):
                a.profile(GOLD, (sx * .102, sy * .032, .0415), [(.003, 0), (.003, .0015)], 12)
    if tag == 'Duct':
        a.box(IVORY, (0, 0, .48), (.054, .022, .96), bevel=.003)
        for k, cell in enumerate([INK, AMBER, BLUE]):
            ctrl = [
                (.011 * (k - 1) + r * (.042 + .028 * k) * sin(i * pi / 8),
                 -.015 - r * .058 * sin(i * pi / 8),
                 i * .12)
                for i in range(9)
            ]
            a.cord(cell, _catmull_rom(ctrl, steps=44), .0042, sides=12, smooth=True)
        a.box(PAPER, (0, -.028, .71), (.060, .017, .50), bevel=.003)
        a.box(IVORY, (.082 * r, -.052 if r else -.028, .232), (.060, .017, .48), (0, .34 * r, 0), bevel=.003)
        for cz in (.10, .34, .58, .84):
            a.box(STEEL, (0, -.008, cz), (.066, .012, .018), bevel=.002)
            for sx in (-1, 1):
                a.profile(GOLD, (sx * .028, -.014, cz), [(.0032, 0), (.0032, .0025)], 10, rot=(pi / 2, 0, 0))
    return a


def waste(tag, r):
    a = Part()
    if tag in ('Yellow', 'Black'):
        col = AMBER if tag == 'Yellow' else INK
        rings = [
            (.096, 0.0), (.132, .016), (.154, .045), (.166, .092), (.168, .148), (.160, .204),
            (.144, .258), (.124, .302), (.082 if r else .028, .338), (.138 if r else .064, .392),
            (.094 if r else .024, .368), (.058, .295),
        ]
        a.profile(col, (0, 0, 0), rings, 42, .86,
                  lambda i, t, x, y, z: (x + .015 * cos(5 * t) + .008 * sin(9 * t) + .004 * cos(13 * t) + .04 * z,
                                         y + .019 * sin(4 * t) + .007 * cos(8 * t) + .003 * sin(11 * t),
                                         z * (1 + .075 * sin(5 * t) + r * .065 * cos(7 * t))))
        if r:
            # Overflowing crumpled bloody/povidine gauze, crinkled hospital forms & spilled cartons bursting out!
            a.fabric(PAPER, 18, 14, lambda u, v: (.04 + (u - .5) * .11, (v - .5) * .14, .34 + .042 * sin(9 * u) * cos(7 * v)), smooth=True)
            a.fabric(IVORY, 18, 14, lambda u, v: (-.06 + (u - .5) * .10, .01 + (v - .5) * .12, .36 + .035 * cos(8 * u + v)), smooth=True)
            a.fabric(RED, 14, 10, lambda u, v: (.01 + (u - .5) * .07, -.05 + (v - .5) * .08, .37 + .026 * sin(10 * u) * sin(8 * v)), smooth=True)
            # Spilled crumpled medical paper & empty amber bottle beside torn bag base
            a.fabric(PAPER, 14, 12, lambda u, v: (.18 + (u - .5) * .11, -.08 + (v - .5) * .09, .006 + .024 * abs(sin(7 * u) * cos(6 * v))), smooth=True)
            a.profile(AMBER, (-.17, -.09, .016), [(.013, 0), (.015, .048), (.009, .062)], 18, rot=(pi / 2, 0, .7))
        else:
            # Cinched tie ribbon + knotted bow ears around bag neck
            a.profile(MINT, (.014, 0, .336), [(.042, 0), (.046, .009), (.042, .018)], 26)
            for side in (-1, 1):
                a.cord(MINT, _catmull_rom([(.014, 0, .344), (.014 + side * .038, .015, .362), (.014 + side * .055, -.010, .322)], 14), .0045, sides=10)
            # Companion neat folded spare bag tucked at base
            a.box(col, (.14, -.04, .012), (.11, .08, .022), (0, 0, .32), bevel=.005)
    if tag == 'Carton':
        a.box(KRAFT, (0, 0, .01), (.434, .318, .02), bevel=.003)
        for s in [-1, 1]:
            a.box(KRAFT, (s * .21, 0, .142), (.013, .32, .284), bevel=.0025)
            a.box(KRAFT, (0, .154 * s, .142), (.42, .013, .284), bevel=.0025)
            a.box(INK, (s * .217, 0, .218), (.003, .086, .026), bevel=.001)
            a.box(KRAFT, (0, s * (.083 + .098 * r), .289 + .06 * r), (.42, .151, .011), (-s * 1.88 * r, 0, 0), bevel=.0025)
        for i in range(9):
            a.box(PAPER if i % 2 else IVORY, (-.176 + i * .044, 0, .137), (.038, .278, .216 + .009 * (i % 4)),
                  (0, .038 * (i - 4) * r, 0), bevel=.002)
        a.box(IVORY, (0, -.163, .17), (.18, .004, .082), bevel=.0015)
        a.box(GOLD, (0, 0, .296), (.06, .309, .004), (0, .43 * r, 0), bevel=.001)
        if r:
            # Bursting curled archival sheets & spilled folder cascading out of torn carton!
            a.fabric(PAPER, 18, 14, lambda u, v: (-.06 + u * .19, -.165 - v * .13, .275 * (1 - v) + .018 * sin(9 * u)), smooth=True)
            a.fabric(IVORY, 16, 12, lambda u, v: (.04 + u * .16, -.19 - v * .11, .006 + .018 * abs(sin(8 * u) * cos(7 * v))), smooth=True)
        else:
            # Neat archive string tie & top index clipboard
            a.cord(KRAFT, [(-.218, 0, .14), (-.218, 0, .295), (.218, 0, .295), (.218, 0, .14)], .0035, sides=10)
            a.box(PAPER, (.02, 0, .304), (.22, .16, .008), (0, 0, .08), bevel=.002)
    if tag == 'Cart':
        # Preserve exact footprint (0.643 x 0.286) & shelf heights (0.232, 0.785) + tilt 0.085*r!
        for i in (-1, 1):
            for j in (-1, 1):
                x, y = .298 * i, .126 * j
                a.profile(STEEL, (x, y, .076), [(.012, 0), (.012, .794)], 18)
                a.profile(STEEL, (x, y, .072), [(.016, 0), (.0185, .012), (.014, .022)], 18)
                wheel = Part()
                wheel.profile(INK, (0, 0, 0), [
                    (.026, -.014), (.044, -.014), (.047, -.009), (.047, .009), (.044, .014), (.026, .014),
                ], 26)
                wheel.profile(STEEL, (0, 0, 0), [(.024, -.016), (.024, .016)], 18)
                broken = r and i == 1 and j == -1
                tilt = .34 if broken else pi / 2
                hub = Vector((x + (.042 if broken else 0), y, .047 * sin(tilt) + .014 * cos(tilt)))
                rotation = Euler((tilt, 0, .58 * i * r)).to_matrix()
                for pt in wheel.v:
                    pt.xyz = rotation @ pt + hub
                if broken:
                    a.cord(STEEL, _catmull_rom([(x, y, .103), (x, y, .074), (x + .032, y + .010, .060), tuple(hub)], 16), .0085, sides=10)
                else:
                    for fy in (-0.018, 0.018):
                        a.box(STEEL, (x, y + fy, .060), (.018, .004, .036), bevel=.001)
                n = len(a.v)
                a.v.extend(wheel.v)
                for f, c_id, sm in zip(wheel.faces, wheel.cells, wheel.smooth):
                    a.face(c_id, *[n + k for k in f], smooth=sm)
        for h in [.232, .785]:
            tilt = .085 * r if h > .5 else 0.0
            a.box(STEEL, (0, 0, h), (.643, .286, .024), (0, tilt, 0), bevel=.004)
            for s in (-1, 1):
                a.box(STEEL, (0, .141 * s, h + .023), (.641, .013, .048), (0, tilt, 0), bevel=.0025)
                # Upper wire safety rail
                a.cord(STEEL, [(-.30, .135 * s, h + .078), (.30, .135 * s, h + .078 - .05 * tilt)], .0045, sides=10)
            for sx in (-1, 1):
                a.box(STEEL, (sx * .315, 0, h + .022), (.012, .280, .042), (0, tilt, 0), bevel=.002)
        hpts = _catmull_rom([(-.30, -.126, .84), (-.30, -.126, .936), (-.30, 0, .942), (-.30, .126, .936), (-.30, .126, .84)], 32)
        a.cord(STEEL, hpts, .0125, sides=16, smooth=True)
        # Side wire instrument basket & sharps holder mounted on lower frame
        a.box(STEEL, (.20, 0, .285), (.18, .22, .075), bevel=.003)
    if tag == 'Debris':
        # AAA 3D Environmental Storytelling Floor Debris: sculpted broken plaster slabs + brick chunks + crumpled forms + dried leaves!
        for i in range(20):
            x, y = .265 * sin(i * 2.43), .105 * cos(3.47 * i)
            cell = [PAPER, IVORY, KRAFT, SAGE][i % 4]
            a.fabric(cell, 9, 7, lambda u, v, x0=x, y0=y, k=i: (
                x0 + u * .072 + .014 * sin(k + v * 5),
                y0 + v * .050,
                .004 + .024 * abs(sin(4 * u + k) * cos(v * 4)) + .004 * sin(10 * u + 8 * v),
            ), smooth=True)
        # Sculpted 3D fallen lime-plaster & terracotta red-brick rubble chunks (anchors peeling wall spalls!)
        for ci in range(9):
            cx = -.21 + .052 * ci + .018 * sin(ci * 3.1)
            cy = .072 * cos(ci * 2.3)
            cell = RED if ci % 3 == 0 else (IVORY if ci % 3 == 1 else KRAFT)
            sx = .024 + .018 * abs(sin(ci * 1.9))
            sy = .020 + .014 * abs(cos(ci * 2.7))
            sz = .012 + .010 * abs(sin(ci * 3.7))
            a.box(cell, (cx, cy, sz * .48), (sx, sy, sz), (.28 * sin(ci), .35 * cos(ci), ci * .8), bevel=.0035)
    if tag == 'Cups':
        for i in range(5):
            tilt = (0.0, 0.0, 0.0) if (not r or i < 3) else (1.42, 0.2 * i, 0.9 * i)
            pos = (.002 * i, 0, .014 * i) if (not r or i < 3) else (.065 + .035 * (i - 3), -.045 + .03 * (i - 3), .035)
            a.profile(PAPER, pos, [
                (.023, 0.0), (.0245, .003), (.0355, .086), (.0384, .089),
                (.0374, .093), (.0335, .092), (.027, .045),
            ], 32, rot=tilt)
    return a


def wet(tag, r):
    # High-resolution smooth library preview patches (the live scene projects DBuffer decals).
    a = Part()
    index = ['Scratch', 'Stain', 'Step', 'Puddle'].index(tag)
    a.fabric(12 + index, 28, 24, lambda u, v: ((u - .5) * .78, (v - .5) * .78, .0045 * sin(9 * u) * sin(9 * v)), smooth=True)
    return a


KITS = {
    'Clinical': (clinical, 'Tray Blister Kidney Bottle Line1 Line2 Line3 Gauze Bedpan Urinal'),
    'Textile': (textile, 'Fold Thrown Crushed Towel Curtain Tote'),
    'Cable': (cables, 'Coil Lead Strip Duct'),
    'Waste': (waste, 'Yellow Black Carton Cart Debris Cups'),
    'Wet': (wet, 'Scratch Stain Step Puddle'),
}


def main():
    if '--mesh-only' not in sys.argv:
        for r in (False, True):
            bake_atlas(r)
        bake_relief_normal()
    if '--bake-only' in sys.argv:
        return
    stats = {}
    for kit, (factory, tags) in KITS.items():
        C.fresh_scene()
        parts = {}
        for tag in tags.split():
            for r in [False, True]:
                name = tag + ('_R' if r else '_B')
                o, count = factory(tag, r).finish(name, r)
                stats[name] = count
                parts[name] = o
        stem = 'CTCC_REAL_Dressing' + kit
        path = C.BLEND_DIR / 'CampusV2' / (stem + '.blend')
        bpy.ops.wm.save_as_mainfile(filepath=str(path))
        import os as _os, time as _time
        fbx_dst = C.FBX_DIR / (stem + '.fbx')
        fbx_tmp = fbx_dst.with_name(f'.{fbx_dst.name}.{_os.getpid()}.tmp.fbx')
        bpy.ops.export_scene.fbx(
            filepath=str(fbx_tmp), axis_forward='-Z', axis_up='Y',
            object_types={'MESH'}, use_tspace=True, mesh_smooth_type='FACE', use_triangles=True,
            apply_scale_options='FBX_SCALE_UNITS', add_leaf_bones=False, bake_anim=False,
        )
        for _att in range(6):
            try:
                _os.replace(fbx_tmp, fbx_dst)
                break
            except OSError:
                if _att == 5:
                    raise
                _time.sleep(0.25 * (_att + 1))
    print('COUNT', len(stats), 'TOTAL', sum(stats.values()),
          'MIN/MAX', (min(stats.values()), max(stats.values())),
          'OUTSIDE', [(k, n) for k, n in stats.items() if not 1200 <= n <= 9500])
    (OUT / 'dressing-tris.json').write_text(json.dumps(stats, indent=2))
    assert all(1200 <= n <= 9500 for n in stats.values()) and sum(stats.values()) <= 320000


if __name__ == '__main__':
    main()
