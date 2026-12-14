"""Author the tied groom, facial tissue masks and blouse correctives on Lan's metric rig.

Run from Blender with the production .blend open and -- <staging directory> to
export the editable revision and the matching FBX. The main character builder
also runs the same pass on freshly generated LODs.
"""
import math
import random
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, str(Path(__file__).resolve().parent))
import dh_core as dh

SCALP = Vector((0.0, -0.042, 1.520))
RADII = Vector((0.076, 0.097, 0.080))


def ramp(a, b, value):
    t = min(1.0, max(0.0, (value - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)


def hairline(yaw):
    side = abs(yaw)
    # Slight dip at the part, a rise above the lateral brow and softer temples.
    return (0.389 + 0.065 * math.exp(-((side - 0.58) / 0.25)**2)
            - 0.63 * ramp(0.60, 1.64, side) - 0.24 * ramp(1.65, 2.75, side)
            + 0.027 * math.sin(3.8 * yaw - 0.3))


def paint_tissue(body):
    me = body.data
    layer = me.color_attributes.new(name="Lan_Tissue", type="FLOAT_COLOR", domain="POINT")
    me.color_attributes.active_color = layer
    for vertex, datum in zip(me.vertices, layer.data):
        x, y, z = vertex.co
        dx, dy, dz = ((vertex.co[i] - SCALP[i]) / RADII[i] for i in range(3))
        yaw = math.atan2(dx, -dy)
        elevation = math.atan2(dz, math.hypot(dx, dy))
        root = ramp(hairline(yaw) - .055, hairline(yaw) + .12, elevation) * ramp(1.449, 1.49, z)
        ax = abs(x)
        def patch(cx, cz, rx, rz):
            return math.exp(-((ax - cx) / rx)**2 - ((z - cz) / rz)**2)
        front = ramp(-.075, -.125, y)
        socket = patch(.031, 1.499, .022, .008) + .40 * patch(.023, 1.488, .021, .009)
        crease = .24 * patch(.014, 1.449, .008, .005)
        blood = front * (.58 * patch(.042, 1.468, .026, .024) + .75 * patch(.010, 1.452, .012, .010))
        ear = patch(.073, 1.474, .009, .025) * ramp(-.086, -.050, y)
        # Linear RGB channels carry contact occlusion, local perfusion and follicle density.
        datum.color = (max(.50, 1 - front * (.34 * socket + crease)), min(1, blood + ear), root, 1)


def surface_tree(mesh):
    return BVHTree.FromPolygons([v.co for v in mesh.vertices], [p.vertices[:] for p in mesh.polygons])


def groom(hair, skin_surface, lod):
    old_surface = surface_tree(hair.data)
    bm = bmesh.new()
    bm.from_mesh(hair.data)
    uv = bm.loops.layers.uv.active
    groom_uv = bm.loops.layers.uv.new("Groom")
    weights = bm.verts.layers.deform.verify()
    head_group = hair.vertex_groups["mixamorig:Head"].index
    rng = random.Random(2405)
    samples = (12, 9, 6)[lod]

    def set_uv(loop, u, v):
        loop[groom_uv].uv = (u, v)
        loop[uv].uv = (.227 + (u % 1) * .088, .605 + v * .174)

    def scalp_point(yaw, elevation, t, lift):
        c = math.cos(elevation)
        ray = Vector((RADII.x * math.sin(yaw) * c, -RADII.y * math.cos(yaw) * c,
                      RADII.z * math.sin(elevation))).normalized()
        start = SCALP + .24 * ray
        point, normal, _, _ = skin_surface.ray_cast(start, -ray)
        if point is None:
            raise ValueError("Groom guide missed Lan's scalp")
        cap, _, _, _ = old_surface.ray_cast(start, -ray)
        cover = max(0.0, min(.012, (cap - point).dot(ray))) if cap is not None else 0.0
        return point + ray * (.00065 + cover * ramp(.04, .28, t) + lift), normal.normalized()

    def ribbon(path, width, uv_offset):
        rows = []
        for j, (pt, normal) in enumerate(path):
            t = j / (len(path) - 1)
            tangent = path[min(j + 1, len(path)-1)][0] - path[max(0, j - 1)][0]
            lateral = tangent.cross(normal).normalized()
            w = width * (.10 + .90 * ramp(0, .32, t)) * (1 - .72 * ramp(.70, 1, t))
            row = [bm.verts.new(pt + lateral * side * w * .5 + normal * (1 - abs(side)) * w * .075)
                   for side in (-1, 0, 1)]
            for v in row:
                v[weights][head_group] = 1.0
            rows.append(row)
        for j in range(len(rows)-1):
            for k in (0, 1):
                corners = ((j, k), (j, k+1), (j+1, k+1), (j+1, k))
                face = bm.faces.new([rows[r][c] for r,c in corners])
                face.smooth = True
                for loop, (r,c) in zip(face.loops, corners):
                    set_uv(loop, 1.05 + uv_offset + c * .24, r / (len(rows)-1))

    # Thin continuous scalp coverage beneath the groom, with feathered opacity at
    # the edge. Keeping it inside the main locks prevents scalp pinholes on turns.
    lanes = (72, 48, 30)[lod]
    rows = []
    for j in range(samples+1):
        t = j/samples
        row = []
        for i in range(lanes+1):
            yaw = -math.pi + math.tau*i/lanes
            edge = hairline(yaw) + .014*math.sin(yaw*15) + .010*math.sin(yaw*28+.7)
            e = edge * (1-t) + 1.555 * t
            pt, _ = scalp_point(yaw, e, 0, .00075)
            vertex = bm.verts.new(pt)
            vertex[weights][head_group] = 1
            row.append(vertex)
        rows.append(row)
    for j in range(samples):
        for i in range(lanes):
            corners = ((j,i), (j,i+1), (j+1,i+1), (j+1,i))
            face = bm.faces.new([rows[r][c] for r,c in corners])
            face.smooth = True
            for loop, (r,c) in zip(face.loops,corners):
                set_uv(loop, 2.03 + .86 * c/lanes, r/samples)

    # Coherent layered sweeps join the existing chignon. Hair is narrowest at emerging roots.
    count = (55, 39, 25)[lod]
    for i in range(count):
        yaw = -1.76 + (i + .5 + rng.uniform(-.22, .22)) * 3.52 / count
        direction = -1 if yaw < -.22 else 1
        elevation = hairline(yaw) + rng.uniform(.008, .092)
        lift = rng.uniform(.0015, .0038)
        path = []
        for j in range(samples+1):
            t = j/samples
            bend = ramp(0, 1, t)
            angle = yaw + (direction * 2.64 - yaw) * (.31*t + .69*bend)
            e = elevation * (1-t) - .12*t + (.90 - .27*abs(yaw)) * math.sin(math.pi*t)
            path.append(scalp_point(angle, e, t, lift * math.sin(math.pi*t)))
        ribbon(path, rng.uniform(.004, .009) * (1 + .24*lod), rng.uniform(.02,.35))
    # Short fine hairs break the contour between thicker roots at both temples and forehead.
    count = (71, 37, 15)[lod]
    for i in range(count):
        yaw = -1.68 + 3.36*(i+rng.random())/count
        base = hairline(yaw) - rng.uniform(.012, .055)
        side = -1 if yaw < -.22 else 1
        path = [scalp_point(yaw + side * .16*t, base + .17*t, t*.18, .00030)
                for t in (0, .25, .55, .8, 1)]
        ribbon(path, rng.uniform(.00062, .00114), rng.uniform(.02,.35))
    bm.to_mesh(hair.data)
    bm.free()
    hair.data.uv_layers.active_index = 0
    hair.data.update()


def sculpt_blouse(uniform):
    me = uniform.data
    blouse_slot = uniform.material_slots.find("NurseBlouse")
    fabric = {i for f in me.polygons if f.material_index == blouse_slot for i in f.vertices}
    rigid = {i for f in me.polygons if f.material_index != blouse_slot for i in f.vertices}
    basis = uniform.shape_key_add(name="Basis")
    reach = uniform.shape_key_add(name="Desk_ReachFold")
    creases = me.color_attributes.new(name="Lan_FabricOcclusion", type="FLOAT_COLOR", domain="POINT")
    me.color_attributes.active_color = creases
    for datum in creases.data:
        datum.color = (1, 1, 1, 1)
    def fold(distance, width):
        # The ridge casts its own shadow. Its compressed underside is narrower.
        return math.exp(-(distance/width)**2) - .54 * math.exp(-((distance + width*1.30)/(.82*width))**2)
    for i in fabric - rigid:
        v = me.vertices[i]
        x, y, z = v.co
        ax = abs(x)
        # Soft oblique drag lines below the armhole, tapering into the placket.
        chest = math.exp(-((ax-.098)/.077)**2) * ramp(.013,.038,ax) * ramp(.038,-.070,y)
        bias = .008 if x < 0 else 0.0
        drape = chest * (.0082*fold(z-(1.211+.44*ax+bias),.014)
                         + .0063*fold(z-(1.171+.38*ax+bias),.016)
                         + .0041*fold(z-(1.108+.25*ax+bias),.018))
        sleeve = math.exp(-((ax-.212)/.081)**2) * ramp(1.03,1.11,z)
        drape += sleeve * (.0084*fold(z-(1.395-.70*ax+.16*y),.014)
                           + .0038*fold(z-(1.369-.79*ax-.23*y),.016))
        arm_load = math.exp(-((x+.134)/.093)**2)*ramp(.04,-.055,y)
        tension = arm_load * (.010*fold(z-(1.20+.48*ax),.015) - .004*fold(z-(1.15+.28*ax),.018))
        recess = min(1.,max(0.,-drape/.0038))
        creases.data[i].color = (1.0 - .32*recess, 1, 1, 1)
        # Capture rest normals before modifying vertices. Skinning carries both shapes around the shoulder.
        pos = v.co + v.normal*drape
        basis.data[i].co = pos
        reach.data[i].co = pos + v.normal*tension
    for i in fabric - rigid:
        me.vertices[i].co = basis.data[i].co
    me.update()


def apply_surface():
    for image in bpy.data.images:
        texture = dh.TEX_DIR / image.name
        if image.filepath and texture.is_file():
            image.filepath = bpy.path.relpath(str(texture))
    skin_surface = surface_tree(bpy.data.objects["Lan_Body_LOD0"].data)
    for lod in range(3):
        body = bpy.data.objects[f"Lan_Body_LOD{lod}"]
        if body.data.color_attributes.get("Lan_Tissue"):
            continue
        paint_tissue(body)
        groom(bpy.data.objects[f"Lan_Hair_LOD{lod}"], skin_surface, lod)
        sculpt_blouse(bpy.data.objects[f"Lan_Uniform_LOD{lod}"])


if __name__ == "__main__":
    stage = Path(sys.argv[sys.argv.index("--")+1]).resolve()
    stage.mkdir(parents=True, exist_ok=True)
    apply_surface()
    rig, = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.endswith(("_LOD0","_LOD1","_LOD2"))]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(stage/"CTCC_CHR_Lan.blend"), relative_remap=True, copy=True)
    dh.export_character(stage/"CTCC_CHR_Lan.fbx", rig, meshes, colors_type="LINEAR")
