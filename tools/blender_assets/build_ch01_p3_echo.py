"""CH01 AAA Upgrade (DEC-V37-AN01-03) — Blender 4.5 Hero Asset: CTCC_VFX_B08Echo (100% Diegetic Paper Ink-Bleed).

Replaces the legacy floating cyan hologram cards/auras with a paper-hugging decal surface seated
+2.2 mm flush atop the actual right page of the open AN01 Duty Ledger (`DutyLedger` at world (1.61, 1.128, -3.40))!

B08_PerceptualEcho is mounted in LOC02 at world (2.02, 1.125, -3.24), yaw = 0:
  - DutyLedger sits in world space at (1.61, 1.128, -3.40) -> relative offset (-0.41, +0.003, -0.16) in Unity,
    which in Blender pre-export coordinates (Unity X = Blender X, Unity Y = Blender Z, Unity Z = -Blender Y?
    Wait: check exact export axis_forward='-Z', axis_up='Y' used by build_ch01_p3_echo.py!):
    In original build_ch01_p3_echo.py:
      tray_fn returned (x, y, z) where z=+0.030 became Unity Y=+0.030 (up),
      x=+0.295 became Unity X=+0.295 (visitor side), y in [-0.245..+0.175] became Unity Z!
    Let's verify: Unity desk is at (1.45, 0, -3.24); ReceptionWorking at local (0.32, 1.128, -0.18) -> world (1.77, 1.128, -3.42);
    DutyLedger inside ReceptionWorking has lx=-0.16 -> world X=1.61, ly=+0.02 -> world Z=-3.40!
    So relative to B08Echo world origin (2.02, 1.125, -3.24):
      Delta Unity X = 1.61 - 2.02 = -0.41 m (book spine!) -> right page spans X in [-0.405 .. -0.178] m!
      Delta Unity Z = -3.40 - (-3.24) = -0.16 m (book center!) -> page height spans Z in [-0.328 .. +0.008] m!
      Delta Unity Y = (1.128 - 1.125) + 0.020 + arch + 0.003 = 0.026 + arch m!

  - B08Echo_TrayImprint  (slot: EchoTray)  — curved ink-bleed decal hugging the right ledger page surface
                                             (ZERO hovering hologram! Ink bleeds right on the real paper!).
  - B08Echo_GlassImprint (slot: EchoGlass) — retained tiny hidden reference mesh (disabled at runtime so ZERO
                                             floating Sci-Fi 'Ø' ever appears on the glass!).
  - B08Echo_CounterAura  (slot: EchoHalo)  — retained tiny hidden reference mesh (disabled at runtime so ZERO
                                             cyan Sci-Fi halo ever glows over the counter!).
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

import bmesh
import bpy

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import common as C  # noqa: E402


def make_echo_material(name: str, rgba: tuple[float, float, float, float]):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = 0.35
        if "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = rgba[3]
    return mat


def create_uv_surface(name: str, nu: int, nv: int, fn, mat):
    mesh = bpy.data.meshes.new(name)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    grid = []
    for j in range(nv + 1):
        v = j / nv
        row = []
        for i in range(nu + 1):
            u = i / nu
            row.append(bm.verts.new(fn(u, v)))
        grid.append(row)

    bm.verts.ensure_lookup_table()
    for j in range(nv):
        for i in range(nu):
            v00 = grid[j][i]
            v10 = grid[j][i + 1]
            v11 = grid[j + 1][i + 1]
            v01 = grid[j + 1][i]
            face = bm.faces.new((v00, v10, v11, v01))
            face.smooth = True
            uvs = [
                (i / nu, j / nv),
                ((i + 1) / nu, j / nv),
                ((i + 1) / nu, (j + 1) / nv),
                (i / nu, (j + 1) / nv),
            ]
            for loop, uv in zip(face.loops, uvs):
                loop[uv_layer].uv = uv

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()

    obj.data.materials.append(mat)
    return obj


def build_b08_echo():
    C.fresh_scene()

    mat_tray = make_echo_material("EchoTray", (0.45, 0.08, 0.06, 0.92))
    mat_glass = make_echo_material("EchoGlass", (0.1, 0.1, 0.1, 0.0))
    mat_halo = make_echo_material("EchoHalo", (0.1, 0.1, 0.1, 0.0))

    # Exact arched contour matching DutyLedger right page (+0.0028 m paper-surface clearance, zero Z-fighting!)
    # Viewed by Minh standing at +X looking toward -X:
    #   u = 0..1 spans left-to-right across the page width (along Blender +Y = Unity +Z, from -0.32..+0.00!)
    #   v = 0..1 spans bottom-to-top from visitor edge (-0.18) back toward spine (-0.405)!
    # Wait: DutyLedger right page in world space has:
    #   X in [1.615 .. 1.842] -> local X = [-0.405 .. -0.178]
    #   Z in [-3.562 .. -3.238] -> local Y (Blender Y -> Unity Z) = [-0.322 .. +0.002]
    # Let's match exact arch_z from build_desk_props.py spread_fn(s = (x - spine) / 0.235)!
    # Centered arched ink-bleed decal hugging DutyLedger's near right page (+3.5 mm clearance, zero Z-fighting!)
    # Mounted in Unity directly at (ledger.center.x + 0.116, ledger.min.y + 0.024, ledger.center.z):
    #   u = 0..1 spans left-to-right across the ledger width (Unity Z = [-0.155 .. +0.155])
    #   v = 0..1 spans bottom (visitor edge) to top (spine gutter) (Unity X = [+0.104 .. -0.104] -> negated in Blender X!)
    pw = 0.235

    def tray_fn(u: float, v: float):
        # Visitor at +X looking -X: left of frame is -Z (local Y = -0.155), right of frame is +Z (local Y = +0.155),
        # wait: in Unity LH, looking -X puts +Z on the RIGHT and -Z on the LEFT! Since UV u=0 is left of PNG text,
        # let's check: in Screenshot 16, u=0 landed on the RIGHT (+Z) -> invert y = +0.155 - u * 0.310 so text reads L->R!
        y = 0.155 - u * 0.310
        unity_x_from_spine = (1.0 - v) * 0.208 + 0.012
        blender_x = -(unity_x_from_spine - 0.116)
        ab = max(0.0, min(1.0, unity_x_from_spine / pw))
        arch = 0.011 * math.sin(ab * math.pi) + 0.005 * (1.0 - math.exp(-ab * 7.0))
        curl = 0.003 * (ab ** 2) * (u ** 2)
        z = arch + curl + 0.0045
        return (blender_x, y, z)

    tray = create_uv_surface("B08Echo_TrayImprint", 16, 16, tray_fn, mat_tray)

    # Minimal legacy placeholder meshes (alpha 0 / disabled at runtime — 0 floating Sci-Fi holograms!)
    def tiny_hidden(u: float, v: float):
        return (u * 0.005, v * 0.005, 0.001)

    glass = create_uv_surface("B08Echo_GlassImprint", 1, 1, tiny_hidden, mat_glass)
    aura = create_uv_surface("B08Echo_CounterAura", 1, 1, tiny_hidden, mat_halo)

    objs = [tray, glass, aura]
    C.BLEND_DIR.mkdir(parents=True, exist_ok=True)
    C.FBX_DIR.mkdir(parents=True, exist_ok=True)

    blend_path = C.BLEND_DIR / "CTCC_VFX_B08Echo.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))

    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    fbx_path = C.FBX_DIR / "CTCC_VFX_B08Echo.fbx"
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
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
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)
    print(f"[BLENDER ASSET] Diegetic Paper-Flush CTCC_VFX_B08Echo: {tris} tris (0 colliders, 0 holograms) -> {fbx_path.name}")


if __name__ == "__main__":
    build_b08_echo()
