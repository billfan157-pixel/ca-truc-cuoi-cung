"""AAA Horror Hospital Architectural Detail Kit (Blender 4.5 LTS + Cycles PBR).

Builds 10 sculpted, game-ready modular 3D architectural realism assets in a single
multi-part FBX (`CTCC_ARCH_AAADetails.fbx`) with paired 2048x2048 B (2005 operational)
& R (2012 decaying) Cycles-baked PBR maps (`AAA_ArchDetailsB/R_Color/Mask` + `_Normal`):

  1. DroppedCeilingBay_2x2      - 2.4x2.4m aluminum T-bar ceiling grid, mineral-fiber tiles,
                                  recessed parabolic louvered T8 troffer, suspension rods & sprinkler.
  2. DroppedCeilingBay_Damaged  - Sagging/broken T-bar ceiling, missing tiles exposing dark plenum,
                                  overhead pipes, crooked tile & dangling wire (Layer R horror!).
  3. PlasterSpallBrick3D_A      - 1.38x1.06m real 3D jagged broken plaster crust exposing 24 hand-laid
                                  Vietnamese red clay bricks, recessed mortar bed & exposed conduit.
  4. PlasterSpallBrick3D_B      - 0.86x1.24m vertical pier/corridor 3D plaster spall & exposed brickwork.
  5. WallCrack3D_Vertical       - 0.42x1.56m sculpted 3D structural settlement fissure w/ chipped lips.
  6. SaggingCableRun_3m         - 3.0m catenary-sagging twin electrical & telecom cables on wall cleats.
  7. SaggingCableDrop           - Ceiling open junction box w/ askew lid & dangling broken cable loops.
  8. ExposedCeilingMEPCluster   - 3.2m Unistrut trapeze rack, insulated chilled-water pipe, color-coded
                                  medical gas pipes (O2/VAC/AIR) & perforated cable tray.
  9. ExpansionJointStrip_4m     - 4.0m recessed beveled aluminum & ribbed neoprene floor expansion joint
                                  with countersunk hex screws.
 10. WallDrainRunoffAssembly    - 2.75m vertical AC/clinical condensate drainpipe w/ rusted wall clamps,
                                  leaky coupling & elbow (physical origin of directional water streaks).

Run:
    "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python tools/blender_assets/build_aaa_arch_details.py
"""
from __future__ import annotations

import math
import random
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE / "loc02"))
sys.path.insert(0, str(HERE / "loc03"))
sys.path.insert(0, str(HERE / "hall_staff"))

import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
import hall_staff_lib as HS  # noqa: E402

ROOT = C.ROOT
SRC_DIR = ROOT / "ArtSource" / "Blender" / "AAA_ARCH"
RENDER_DIR = ROOT / "output" / "aaa-arch-20261221" / "blender-renders"
SRC_DIR.mkdir(parents=True, exist_ok=True)
RENDER_DIR.mkdir(parents=True, exist_ok=True)


# --------------------------------------------------------------------------------------
# Calibrated AAA Architectural Decay Cycles Material Kinds
# --------------------------------------------------------------------------------------

def _k_vn_red_brick(b, A, P, gv, rnd, edge, cav):
    """Porous kiln-fired Vietnamese terracotta red clay brick — dusty weathered matte."""
    n1 = b.noise(P, 26.0, 5, 0.72)
    n2 = b.noise(P, 95.0, 4, 0.65)
    col_b = b.mix(H.srgb(0.38, 0.20, 0.14), H.srgb(0.48, 0.25, 0.17), b.mapr(n1, 0.25, 0.78))
    col_r = b.mix(H.srgb(0.30, 0.16, 0.12), H.srgb(0.41, 0.21, 0.15), b.mapr(n1, 0.25, 0.78))
    base = b.mix(col_b, col_r, A)
    # Mortar lime dust heavily settled into crevices and brick faces
    base = b.mix(base, H.srgb(0.39, 0.38, 0.34), b.math("MULTIPLY", cav, 0.56))
    base = b.mix(base, H.srgb(0.22, 0.14, 0.11), b.math("MULTIPLY", edge, 0.30))
    h = b.math("ADD", b.math("MULTIPLY", n1, 0.55), b.math("MULTIPLY", n2, 0.45))
    return base, b.mixf(0.88, 0.96, A), 0.0, h, 0.52


def _k_raw_mortar(b, A, P, gv, rnd, edge, cav):
    """Rough sandy grey lime-cement mortar render bed inside spalled wall cavities."""
    n1 = b.noise(P, 38.0, 5, 0.75)
    n2 = b.noise(P, 140.0, 4, 0.65)
    col_b = b.mix(H.srgb(0.34, 0.35, 0.32), H.srgb(0.44, 0.44, 0.40), n1)
    col_r = b.mix(H.srgb(0.22, 0.24, 0.21), H.srgb(0.33, 0.33, 0.29), n1)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.11, 0.13, 0.11), b.math("MULTIPLY", cav, 0.62))
    h = b.math("ADD", b.math("MULTIPLY", n1, 0.5), b.math("MULTIPLY", n2, 0.5))
    return base, b.mixf(0.90, 0.96, A), 0.0, h, 0.54


def _k_broken_plaster(b, A, P, gv, rnd, edge, cav):
    """Fractured limewash plaster crust tone-matched to An Sinh PlasterR/B with chalky broken edge."""
    n1 = b.noise(P, 18.0, 5, 0.68)
    n2 = b.noise(P, 72.0, 4, 0.60)
    col_b = b.mix(H.srgb(0.60, 0.61, 0.53), H.srgb(0.68, 0.67, 0.58), n1)
    col_r = b.mix(H.srgb(0.36, 0.39, 0.34), H.srgb(0.47, 0.45, 0.37), n1)
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.50, 0.49, 0.41), b.math("MULTIPLY", edge, 0.36))
    base = b.mix(base, H.srgb(0.14, 0.17, 0.14), b.math("MULTIPLY", cav, 0.52))
    h = b.math("ADD", b.math("MULTIPLY", n1, 0.60), b.math("MULTIPLY", n2, 0.40))
    return base, b.mixf(0.86, 0.95, A), 0.0, h, 0.42


def _k_acoustic_tile(b, A, P, gv, rnd, edge, cav):
    """Perforated mineral-fiber acoustic ceiling panel (crisp matte ivory stipple + subtle damp edge stain in R)."""
    pin = b.voronoi(P, 260.0, "F1", 0.78, "Distance")
    fine = b.noise(P, 85.0, 3, 0.55)
    stain = b.mapr(b.noise(P, 3.8, 4, 0.58), 0.44, 0.80)
    col_b = b.mix(H.srgb(0.80, 0.80, 0.76), H.srgb(0.76, 0.75, 0.69), b.math("MULTIPLY", stain, 0.16))
    col_r = b.mix(H.srgb(0.66, 0.65, 0.59), H.srgb(0.50, 0.44, 0.34), b.math("MULTIPLY", stain, 0.52))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.46, 0.45, 0.41), b.math("MULTIPLY", cav, 0.18))
    h = b.math("ADD", b.math("MULTIPLY", pin, 0.55), b.math("MULTIPLY", fine, 0.45))
    return base, b.mixf(0.93, 0.97, A), 0.0, h, 0.07


def _k_acoustic_tile_stained(b, A, P, gv, rnd, edge, cav):
    """Subtly water-ringed mineral-fiber ceiling tile (realistic amber-brown leak rings, never pitch black)."""
    pin = b.voronoi(P, 260.0, "F1", 0.78, "Distance")
    fine = b.noise(P, 85.0, 3, 0.55)
    stain = b.mapr(b.noise(P, 4.4, 4, 0.62), 0.36, 0.78)
    col_b = b.mix(H.srgb(0.75, 0.74, 0.68), H.srgb(0.66, 0.61, 0.49), b.math("MULTIPLY", stain, 0.34))
    col_r = b.mix(H.srgb(0.55, 0.51, 0.42), H.srgb(0.36, 0.30, 0.21), b.math("MULTIPLY", stain, 0.68))
    base = b.mix(col_b, col_r, A)
    h = b.math("ADD", b.math("MULTIPLY", pin, 0.55), b.math("MULTIPLY", fine, 0.45))
    return base, b.mixf(0.92, 0.97, A), 0.0, h, 0.09


def _k_plenum_dark(b, A, P, gv, rnd, edge, cav):
    """Deep dusty dark above-ceiling plenum void."""
    n = b.noise(P, 12.0, 3, 0.6)
    base = b.mix(H.srgb(0.055, 0.060, 0.058), H.srgb(0.032, 0.036, 0.035), A)
    return base, 0.95, 0.0, n, 0.12


def _k_tbar_white(b, A, P, gv, rnd, edge, cav):
    """Painted galvanized aluminum T-bar ceiling suspension grid."""
    return H._k_paint(
        b, A, P, gv, rnd, edge, cav,
        col_b=H.srgb(0.80, 0.82, 0.79),
        col_r=H.srgb(0.56, 0.58, 0.54),
        rough_b=0.46, rough_r=0.68,
        primer=H.srgb(0.58, 0.60, 0.58),
        rust=H.srgb(0.32, 0.19, 0.10),
        metal_sheet=True,
    )


def _k_cable_pvc(b, A, P, gv, rnd, edge, cav):
    """Matte aged black electrical cable PVC jacket with dust settling in R."""
    n = b.noise(P, 32.0, 3, 0.55)
    base = b.mix(H.srgb(0.085, 0.090, 0.092), H.srgb(0.16, 0.17, 0.15), b.math("MULTIPLY", A, 0.62))
    return base, b.mixf(0.58, 0.78, A), 0.0, n, 0.10


def _k_cable_grey(b, A, P, gv, rnd, edge, cav):
    """Faded institutional grey telephone/nurse-call cable jacket."""
    n = b.noise(P, 28.0, 3, 0.55)
    base = b.mix(H.srgb(0.44, 0.46, 0.43), H.srgb(0.30, 0.31, 0.28), A)
    return base, b.mixf(0.62, 0.82, A), 0.0, n, 0.12


def _k_pipe_insulated(b, A, P, gv, rnd, edge, cav):
    """Foil-wrapped / canvas-lagged overhead chilled-water pipe insulation."""
    rib = b.wave(P, 22.0, "BANDS", "Y", profile="SIN")
    stain = b.mapr(b.noise(P, 8.0, 4, 0.6), 0.35, 0.75)
    col_b = b.mix(H.srgb(0.62, 0.64, 0.62), H.srgb(0.50, 0.51, 0.48), stain)
    col_r = b.mix(H.srgb(0.42, 0.44, 0.40), H.srgb(0.28, 0.24, 0.18), stain)
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.48, 0.74, A), b.mixf(0.38, 0.18, A), rib, 0.20


def _k_pipe_med_green(b, A, P, gv, rnd, edge, cav):
    """ISO 7396-1 medical oxygen green enameled copper pipe."""
    return H._k_paint(
        b, A, P, gv, rnd, edge, cav,
        col_b=H.srgb(0.18, 0.48, 0.32),
        col_r=H.srgb(0.14, 0.32, 0.23),
        rough_b=0.40, rough_r=0.66,
        primer=H.srgb(0.55, 0.36, 0.22),
        metal_sheet=True,
    )


def _k_pipe_med_yellow(b, A, P, gv, rnd, edge, cav):
    """ISO 7396-1 medical vacuum yellow enameled pipe."""
    return H._k_paint(
        b, A, P, gv, rnd, edge, cav,
        col_b=H.srgb(0.76, 0.62, 0.18),
        col_r=H.srgb(0.52, 0.42, 0.16),
        rough_b=0.42, rough_r=0.68,
        primer=H.srgb(0.48, 0.46, 0.42),
        metal_sheet=True,
    )


def _k_pvc_drain(b, A, P, gv, rnd, edge, cav):
    """Vietnamese grey Binh Minh uPVC condensate drainpipe with mineral crust in R."""
    n = b.noise(P, 20.0, 4, 0.6)
    col_b = H.srgb(0.46, 0.50, 0.52)
    col_r = b.mix(H.srgb(0.34, 0.37, 0.36), H.srgb(0.48, 0.45, 0.36), b.mapr(n, 0.45, 0.78))
    base = b.mix(col_b, col_r, A)
    base = b.mix(base, H.srgb(0.20, 0.22, 0.18), b.math("MULTIPLY", cav, 0.40))
    return base, b.mixf(0.46, 0.72, A), 0.0, n, 0.14


def _k_rust_clamp(b, A, P, gv, rnd, edge, cav):
    """Oxidized iron pipe saddle bracket & corroded concrete fastener."""
    n = b.noise(P, 35.0, 4, 0.7)
    col_b = b.mix(H.srgb(0.32, 0.34, 0.33), H.srgb(0.36, 0.24, 0.15), b.math("MULTIPLY", n, 0.35))
    col_r = b.mix(H.srgb(0.28, 0.15, 0.08), H.srgb(0.44, 0.22, 0.10), n)
    base = b.mix(col_b, col_r, A)
    return base, b.mixf(0.56, 0.84, A), b.mixf(0.62, 0.24, A), n, 0.30


def register_aaa_arch_kinds():
    HS.register_hall_staff_kinds()
    H.KINDS.update({
        "vn_red_brick":        _k_vn_red_brick,
        "raw_mortar":          _k_raw_mortar,
        "broken_plaster":      _k_broken_plaster,
        "acoustic_tile":       _k_acoustic_tile,
        "acoustic_tile_stain": _k_acoustic_tile_stained,
        "plenum_dark":         _k_plenum_dark,
        "tbar_white":          _k_tbar_white,
        "cable_pvc":           _k_cable_pvc,
        "cable_grey":          _k_cable_grey,
        "pipe_insulated":      _k_pipe_insulated,
        "pipe_med_green":      _k_pipe_med_green,
        "pipe_med_yellow":     _k_pipe_med_yellow,
        "pvc_drain":           _k_pvc_drain,
        "rust_clamp":          _k_rust_clamp,
    })


register_aaa_arch_kinds()


# --------------------------------------------------------------------------------------
# Helper: Catmull/Catenary Cable Curve
# --------------------------------------------------------------------------------------

def _catenary_pts(p0, p1, sag: float, steps: int = 10, lateral_jitter: float = 0.0):
    v0, v1 = Vector(p0), Vector(p1)
    pts = []
    for i in range(steps + 1):
        t = i / float(steps)
        p = v0.lerp(v1, t)
        # Parabolic/catenary sag peaking at t=0.5
        s = 4.0 * t * (1.0 - t)
        p.z -= sag * s
        p.x += lateral_jitter * math.sin(t * math.pi)
        pts.append((p.x, p.y, p.z))
    return pts


# --------------------------------------------------------------------------------------
# 1. DroppedCeilingBay_2x2 (2.40m x 2.40m, top at Z=0, grid at Z=-0.22m)
# --------------------------------------------------------------------------------------
def build_dropped_ceiling_bay():
    objs = []
    span = 2.40
    half = span * 0.5
    grid_z = -0.22
    cell = 0.60

    # 5 main aluminum T-runners along Y + 5 cross-tees along X (0.60m modular clinical ceiling grid)
    for i in range(5):
        pos = -half + i * cell
        # Main inverted-T bottom flange + vertical web
        objs.append(H.box(f"TMainFlange_{i}", (pos, 0.0, grid_z), (0.026, span + 0.01, 0.006), "tbar_white", bevel=0.001))
        objs.append(H.box(f"TMainWeb_{i}", (pos, 0.0, grid_z + 0.018), (0.006, span, 0.032), "anodized_alu", bevel=0.001))
        objs.append(H.box(f"TCrossFlange_{i}", (0.0, pos, grid_z), (span + 0.01, 0.024, 0.006), "tbar_white", bevel=0.001))
        objs.append(H.box(f"TCrossWeb_{i}", (0.0, pos, grid_z + 0.016), (span, 0.006, 0.028), "anodized_alu", bevel=0.001))

    # 4 corner suspension rods anchoring up to concrete ceiling slab (Z=0)
    for sx in (-0.90, 0.90):
        for sy in (-0.90, 0.90):
            objs.append(H.cyl(f"SuspRod_{sx:.1f}_{sy:.1f}", (sx, sy, grid_z + 0.02), (sx, sy, 0.0), 0.0045, "galv_conduit", seg=6))

    # 16 cells (4x4): cells (1,1) & (1,2) hold recessed parabolic aluminum T8 fluorescent troffer!
    for ix in range(4):
        for iy in range(4):
            cx = -half + (ix + 0.5) * cell
            cy = -half + (iy + 0.5) * cell
            if ix == 1 and iy in (1, 2):
                continue
            stained = (ix == 3 and iy == 0) or (ix == 0 and iy == 3)
            mat = "acoustic_tile_stain" if stained else "acoustic_tile"
            # Subtle micro-tilt on 1 corner panel for authentic lived-in institutional ceiling
            rot = (math.radians(1.6), math.radians(-1.2), 0.0) if (ix == 3 and iy == 0) else (0.0, 0.0, 0.0)
            z_off = 0.008 if (ix == 3 and iy == 0) else 0.0
            objs.append(H.box(f"Tile_{ix}_{iy}", (cx, cy, grid_z + 0.014 + z_off), (cell - 0.022, cell - 0.022, 0.018),
                              mat, bevel=0.002, rot=rot))

    # Recessed 0.60x1.20m parabolic louvered fluorescent troffer in cells (1,1)+(1,2)
    tx = -half + 1.5 * cell
    ty = 0.0
    objs.append(H.box("TrofferHousing", (tx, ty, grid_z + 0.048), (0.56, 1.16, 0.088), "tbar_white", bevel=0.003))
    objs.append(H.box("TrofferCavity", (tx, ty, grid_z + 0.036), (0.50, 1.10, 0.060), "anodized_alu", bevel=0.002))
    # Longitudinal reflector divider + 7 transverse parabolic specular louvers
    objs.append(H.box("TrofferMidRib", (tx, ty, grid_z + 0.016), (0.016, 1.10, 0.032), "satin_inox", bevel=0.001))
    for k in range(7):
        ly = -0.48 + k * 0.16
        objs.append(H.box(f"TrofferLouver_{k}", (tx, ly, grid_z + 0.015), (0.51, 0.012, 0.030), "satin_inox", bevel=0.001))
    # Twin T8 fluorescent tubes tucked inside troffer
    for dx in (-0.12, 0.12):
        objs.append(H.cyl(f"TrofferTube_{dx:.2f}", (tx + dx, -0.52, grid_z + 0.042), (tx + dx, 0.52, grid_z + 0.042),
                          0.013, "pa_cream", seg=10))

    # Pendent brass fire sprinkler head in bay (2,2)
    sx, sy = -half + 2.5 * cell, -half + 2.5 * cell
    objs.append(H.cyl("SprinklerEscutch", (sx, sy, grid_z - 0.002), (sx, sy, grid_z + 0.010), 0.026, "satin_inox", seg=12))
    objs.append(H.cyl("SprinklerStem", (sx, sy, grid_z - 0.036), (sx, sy, grid_z), 0.009, "brass", seg=8))
    objs.append(H.cyl("SprinklerDeflect", (sx, sy, grid_z - 0.042), (sx, sy, grid_z - 0.036), 0.018, "brass", seg=10))

    return objs


# --------------------------------------------------------------------------------------
# 2. DroppedCeilingBay_Damaged (Layer R horror ceiling: missing/collapsed tiles, plenum & pipes!)
# --------------------------------------------------------------------------------------
def build_dropped_ceiling_damaged():
    objs = []
    span = 2.40
    half = span * 0.5
    grid_z = -0.22
    cell = 0.60

    # Dark shallow plenum backing tray above missing tiles so player sees authentic shadowy MEP void
    objs.append(H.box("PlenumBacking", (0.0, 0.0, -0.015), (span - 0.06, span - 0.06, 0.03), "plenum_dark", bevel=0.002))
    # Exposed pipes & galvanized conduit running inside the dark ceiling plenum
    objs.append(H.cyl("PlenumPipeA", (-0.42, -1.14, -0.095), (-0.42, 1.14, -0.095), 0.036, "pipe_insulated", seg=12))
    objs.append(H.cyl("PlenumPipeB", (0.28, -1.14, -0.085), (0.28, 1.14, -0.085), 0.016, "galv_conduit", seg=10))
    objs.append(H.cyl("PlenumPipeC", (0.40, -1.14, -0.085), (0.40, 1.14, -0.085), 0.014, "pipe_med_green", seg=10))

    # Perimeter & intact T-bar runners; runner #2 is snapped and sags downward!
    for i in range(5):
        pos = -half + i * cell
        if i == 2:
            # Bent/sagging broken main runner drooping down 16cm near center
            objs.append(H.box("BrokenMainA", (pos, -0.62, grid_z - 0.04), (0.026, 1.18, 0.008),
                              "tbar_white", bevel=0.001, rot=(math.radians(7.5), 0.0, 0.0)))
            objs.append(H.box("BrokenMainB", (pos, 0.60, grid_z - 0.055), (0.026, 1.16, 0.008),
                              "tbar_white", bevel=0.001, rot=(math.radians(-9.5), math.radians(3.0), 0.0)))
        else:
            objs.append(H.box(f"DTMain_{i}", (pos, 0.0, grid_z), (0.026, span, 0.006), "tbar_white", bevel=0.001))
            objs.append(H.box(f"DTMainW_{i}", (pos, 0.0, grid_z + 0.016), (0.006, span, 0.028), "anodized_alu", bevel=0.001))
        objs.append(H.box(f"DTCross_{i}", (0.0, pos, grid_z), (span, 0.024, 0.006), "tbar_white", bevel=0.001))

    # Tiles: leave (1,1), (2,1), (2,2) OPEN/MISSING; tilt (1,2) dramatically ajar hanging into the room!
    missing = {(1, 1), (2, 1), (2, 2)}
    for ix in range(4):
        for iy in range(4):
            if (ix, iy) in missing:
                continue
            cx = -half + (ix + 0.5) * cell
            cy = -half + (iy + 0.5) * cell
            if (ix, iy) == (1, 2):
                # Dislodged water-soaked tile wedged askew through the broken grid
                objs.append(H.box("TileCollapsedAskew", (cx + 0.06, cy - 0.04, grid_z - 0.095),
                                  (cell - 0.025, cell - 0.025, 0.018), "acoustic_tile_stain", bevel=0.002,
                                  rot=(math.radians(22.0), math.radians(-16.0), math.radians(8.0))))
            else:
                mat = "acoustic_tile_stain" if ((ix + iy) % 2 == 0 or ix in (1, 2)) else "acoustic_tile"
                z_j = -0.010 if (ix == 2 and iy == 0) else 0.0
                rot = (math.radians(-3.5), math.radians(2.0), 0.0) if (ix == 2 and iy == 0) else (0.0, 0.0, 0.0)
                objs.append(H.box(f"DTile_{ix}_{iy}", (cx, cy, grid_z + 0.014 + z_j), (cell - 0.022, cell - 0.022, 0.018),
                                  mat, bevel=0.002, rot=rot))

    # Dangling broken ceiling electrical wire loop hanging out of the open bay (2,1)!
    wire1 = _catenary_pts((0.26, -0.35, -0.08), (0.14, 0.25, -0.10), sag=0.38, steps=12, lateral_jitter=0.06)
    objs.append(H.pipe("DanglingPlenumWireA", wire1, 0.0065, "cable_pvc", res=4))
    wire2 = [
        (0.32, -0.20, -0.09), (0.36, -0.16, -0.26), (0.31, -0.10, -0.44), (0.35, -0.06, -0.56)
    ]
    objs.append(H.pipe("DanglingPlenumWireB", wire2, 0.0055, "cable_grey", res=4))

    return objs


# --------------------------------------------------------------------------------------
# 3 & 4. PlasterSpallBrick3D_A & _B (TRUE SCULPTED ORGANIC BMESH FRACTURED PLASTER + CHIPPED BRICKS!)
#        Zero boxy rectangular rim tiles: continuous displaced plaster shell feathers invisibly to X=-0.002m
#        around the outer perimeter, rises into an organically torn fractured lip around an irregular cutout,
#        and exposes hand-chipped 3D Vietnamese red clay bricks recessed cleanly inside the organic mortar bed!
# --------------------------------------------------------------------------------------
def _fbm2(y: float, z: float, seed: float) -> float:
    v = 0.0
    amp = 0.55
    freq = 1.0
    for k in range(4):
        v += amp * math.sin(y * 6.3 * freq + seed * (1.7 + k * 1.1) + math.cos(z * 5.7 * freq - seed * (2.3 + k * 0.7)))
        v += amp * 0.65 * math.cos(z * 7.1 * freq - y * 4.2 * freq + seed * (3.1 + k * 1.3))
        freq *= 2.08
        amp *= 0.48
    return v


def _spall_sdf(y: float, z: float, wy: float, hz: float, seed: float) -> float:
    """Negative inside irregular multi-lobe broken hole, positive on surviving outer plaster crust."""
    ny = y / max(wy * 0.40, 1e-4)
    nz = z / max(hz * 0.38, 1e-4)
    d1 = math.hypot(ny + 0.10, nz - 0.06)
    d2 = math.hypot((ny - 0.24) * 1.25, (nz + 0.18) * 1.15)
    d3 = math.hypot((ny + 0.16) * 1.35, (nz + 0.24) * 1.30)
    d = min(d1, d2, d3)
    warp = 0.22 * _fbm2(ny * 0.9, nz * 0.9, seed) + 0.09 * _fbm2(ny * 2.4, nz * 2.4, seed + 17.3)
    return (d + warp) - 0.74


def _make_bmesh_obj(name: str, bm, kind: str, smooth_angle: float = 55.0):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj = C.finalize_mesh(obj, name, "Black", smooth_angle=smooth_angle)
    return H.set_kind(obj, kind)


def _sculpted_chipped_brick(name: str, cx: float, cy: float, cz: float, sx: float, sy: float, sz: float, seed: int):
    """Individually subdivided & chipped organic 3D clay brick (never a sharp factory box!)."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
    for v in bm.verts:
        px = v.co.x * sx
        py = v.co.y * sy
        pz = v.co.z * sz
        # Organic edge bevel rounding + irregular kiln/chipped surface relief
        edge_dist = max(abs(v.co.x), abs(v.co.y), abs(v.co.z))
        corner_wear = max(0.0, (abs(v.co.y) + abs(v.co.z) - 0.72) * 0.55)
        n = _fbm2(py * 12.0 + seed * 0.7, pz * 14.0 - seed * 0.5, float(seed))
        if v.co.x > 0.0:
            px += n * 0.0028 - corner_wear * 0.0045
        py += _fbm2(pz * 10.0, px * 10.0, seed + 5.1) * 0.0022
        pz += _fbm2(py * 10.0, px * 10.0, seed + 9.7) * 0.0018
        v.co = Vector((cx + px, cy + py, cz + pz))
    return _make_bmesh_obj(name, bm, "vn_red_brick", smooth_angle=48.0)


def _build_plaster_spall_brick(seed: int, width_y: float, height_z: float, cols: int, rows: int, with_conduit: bool):
    rng = random.Random(seed)
    objs = []
    fseed = float(seed) * 0.13

    # 1. SINGLE CONTINUOUS ORGANIC DISPLACED PLASTER CRUST SHEET WITH JAGGED HOLE CUTOUT!
    #    Outer edge feathers smoothly to X=-0.002m (tucked cleanly into wall: ZERO visible rectangular seam!).
    #    Inner torn perimeter rises into a rugged chipped plaster lip (X=+0.013..+0.017m) with an undercut drop wall!
    ny_g, nz_g = 46, 38
    bm_plaster = bmesh.new()
    grid_v = [[None] * ny_g for _ in range(nz_g)]
    sdf_grid = [[0.0] * ny_g for _ in range(nz_g)]
    for iz in range(nz_g):
        vz = (iz / float(nz_g - 1) - 0.5) * height_z
        for iy in range(ny_g):
            vy = (iy / float(ny_g - 1) - 0.5) * width_y
            s = _spall_sdf(vy, vz, width_y, height_z, fseed)
            sdf_grid[iz][iy] = s
            # Outer boundary radial feather (1 inside, 0 at outer box boundary -> invisible wall merge!)
            ry = abs(vy) / (width_y * 0.5)
            rz = abs(vz) / (height_z * 0.5)
            outer_fade = max(0.0, 1.0 - max(0.0, (max(ry, rz) - 0.56) / 0.42))
            outer_fade = outer_fade * outer_fade * (3.0 - 2.0 * outer_fade)
            # Raised curled/chipped broken edge lip peaking right near s=0.04..0.16
            lip_env = math.exp(-((max(s, 0.0) - 0.07) / 0.18) ** 2)
            micro = _fbm2(vy * 4.5, vz * 4.5, fseed + 4.2) * 0.0024
            x_h = -0.0025 + outer_fade * (0.0065 + 0.0095 * lip_env + micro)
            if s < 0.0:
                x_h = -0.001
            grid_v[iz][iy] = bm_plaster.verts.new((x_h, vy, vz))

    # Create surviving outer plaster faces (skip faces inside the jagged cutout hole!)
    for iz in range(nz_g - 1):
        for iy in range(ny_g - 1):
            s_avg = 0.25 * (sdf_grid[iz][iy] + sdf_grid[iz][iy + 1] + sdf_grid[iz + 1][iy + 1] + sdf_grid[iz + 1][iy])
            if s_avg <= 0.0:
                continue
            bm_plaster.faces.new((grid_v[iz][iy], grid_v[iz][iy + 1], grid_v[iz + 1][iy + 1], grid_v[iz + 1][iy]))

    # Extrude inner torn cliff boundary backward to X=-0.002m so the broken plaster edge has real 3D thickness!
    bm_plaster.edges.ensure_lookup_table()
    inner_edges = []
    for e in bm_plaster.edges:
        if len(e.link_faces) == 1:
            v0, v1 = e.verts[0].co, e.verts[1].co
            if max(abs(v0.y) / (width_y * 0.5), abs(v0.z) / (height_z * 0.5)) < 0.92 and \
               max(abs(v1.y) / (width_y * 0.5), abs(v1.z) / (height_z * 0.5)) < 0.92:
                inner_edges.append(e)
    if inner_edges:
        ret = bmesh.ops.extrude_edge_only(bm_plaster, edges=inner_edges)
        for el in ret["geom"]:
            if isinstance(el, bmesh.types.BMVert):
                el.co.x = -0.002
    # Remove isolated unused vertices
    unused = [v for v in bm_plaster.verts if not v.link_faces]
    if unused:
        bmesh.ops.delete(bm_plaster, geom=unused, context="VERTS")
    objs.append(_make_bmesh_obj("OrganicPlasterMantle", bm_plaster, "broken_plaster", smooth_angle=52.0))

    # 2. ORGANIC IRREGULAR ROUGH MORTAR BED (strictly trimmed to the jagged hole — ZERO square box!)
    bm_mort = bmesh.new()
    m_v = [[None] * ny_g for _ in range(nz_g)]
    for iz in range(nz_g):
        vz = (iz / float(nz_g - 1) - 0.5) * height_z
        for iy in range(ny_g):
            vy = (iy / float(ny_g - 1) - 0.5) * width_y
            bump = _fbm2(vy * 9.0, vz * 9.0, fseed + 11.4) * 0.0022
            m_v[iz][iy] = bm_mort.verts.new((0.0032 + bump, vy, vz))
    for iz in range(nz_g - 1):
        for iy in range(ny_g - 1):
            s_min = min(sdf_grid[iz][iy], sdf_grid[iz][iy + 1], sdf_grid[iz + 1][iy + 1], sdf_grid[iz + 1][iy])
            if s_min > 0.07:
                continue
            bm_mort.faces.new((m_v[iz][iy], m_v[iz][iy + 1], m_v[iz + 1][iy + 1], m_v[iz + 1][iy]))
    unused_m = [v for v in bm_mort.verts if not v.link_faces]
    if unused_m:
        bmesh.ops.delete(bm_mort, geom=unused_m, context="VERTS")
    objs.append(_make_bmesh_obj("OrganicMortarBed", bm_mort, "raw_mortar", smooth_angle=58.0))

    # 3. HAND-CHIPPED ORGANIC 3D VIETNAMESE CLAY BRICKS (strictly recessed INSIDE the jagged hole!)
    brick_w = 0.175
    brick_h = 0.058
    pitch_y = brick_w + 0.015
    pitch_z = brick_h + 0.014
    b_idx = 0
    for r in range(rows):
        bz = (r - (rows - 1) * 0.5) * pitch_z
        row_shift = (r % 2) * (pitch_y * 0.5)
        for c in range(cols):
            by = (c - (cols - 1) * 0.5) * pitch_y + row_shift - (pitch_y * 0.25)
            # Only expose bricks sitting cleanly inside the organic cutout hole!
            if _spall_sdf(by, bz, width_y, height_z, fseed) > -0.05:
                continue
            bw = brick_w * rng.uniform(0.80, 0.96)
            bh = brick_h * rng.uniform(0.86, 0.98)
            bx = 0.0055 + rng.uniform(-0.0015, 0.0022)
            objs.append(_sculpted_chipped_brick(f"ChippedBrick_{b_idx}", bx, by, bz, 0.010, bw, bh, seed + b_idx * 13))
            b_idx += 1

    # 4. Subtle recessed rusted conduit inside cavity (only inside open hole height)
    if with_conduit:
        cy = width_y * 0.08
        objs.append(H.cyl("ExposedConduit", (0.0085, cy, -height_z * 0.24), (0.0085, cy, height_z * 0.24), 0.0075, "rust_clamp", seg=10))

    return objs


def build_plaster_spall_a():
    return _build_plaster_spall_brick(seed=3101, width_y=1.28, height_z=0.96, cols=6, rows=10, with_conduit=True)


def build_plaster_spall_b():
    return _build_plaster_spall_brick(seed=3109, width_y=0.88, height_z=1.18, cols=4, rows=12, with_conduit=False)


# --------------------------------------------------------------------------------------
# 5. WallCrack3D_Vertical (CONTINUOUS SCULPTED BMESH ORGANIC SETTLEMENT FISSURE — ZERO DOMINO BLOCKS!)
#    Outer edges feather invisibly into wall (X=-0.0018m); central zigzag cleft pinches dark with chipped lips!
# --------------------------------------------------------------------------------------
def build_wall_crack_vertical():
    objs = []
    width_y = 0.34
    height_z = 1.44
    ny_g, nz_g = 26, 68
    bm = bmesh.new()
    grid_v = [[None] * ny_g for _ in range(nz_g)]

    def crack_center_y(z: float) -> float:
        return (
            0.032 * math.sin(z * 4.4 + 0.6)
            + 0.018 * math.cos(z * 9.8 - 1.1)
            + 0.009 * math.sin(z * 19.5 + 2.3)
        )

    for iz in range(nz_g):
        tz = iz / float(nz_g - 1)
        vz = (tz - 0.5) * height_z
        # Smooth taper to zero at top & bottom ends of the vertical settlement crack
        end_fade = math.sin(tz * math.pi)
        end_fade = end_fade ** 0.75
        cy = crack_center_y(vz)
        for iy in range(ny_g):
            ty = iy / float(ny_g - 1)
            vy = (ty - 0.5) * width_y
            dist = abs(vy - cy)
            # Outer left/right boundary feathers cleanly to X=-0.0018m (100% invisible wall blend!)
            side_fade = max(0.0, 1.0 - abs(vy) / (width_y * 0.48))
            side_fade = side_fade * side_fade * (3.0 - 2.0 * side_fade)
            # Narrow deep V-fissure groove right along dist < 0.010m + organically chipped raised lip at dist ~ 0.016..0.055m
            groove = math.exp(-((dist / 0.0085) ** 2))
            lip = math.exp(-(((dist - 0.022) / 0.024) ** 2))
            chip = _fbm2(vy * 14.0, vz * 9.5, 41.7) * 0.0018
            x_h = -0.0018 + end_fade * side_fade * (0.0030 + 0.0052 * lip - 0.0058 * groove + chip)
            grid_v[iz][iy] = bm.verts.new((x_h, vy, vz))

    for iz in range(nz_g - 1):
        for iy in range(ny_g - 1):
            bm.faces.new((grid_v[iz][iy], grid_v[iz][iy + 1], grid_v[iz + 1][iy + 1], grid_v[iz + 1][iy]))
    objs.append(_make_bmesh_obj("OrganicSettlementCrack", bm, "broken_plaster", smooth_angle=52.0))

    # Ultra-thin recessed dark shadow crevice thread nested inside the V-groove
    pts = []
    for k in range(18):
        tk = k / 17.0
        vz = (tk - 0.5) * (height_z * 0.88)
        pts.append((0.0008, crack_center_y(vz), vz))
    objs.append(H.pipe("CrackDarkCrevice", pts, 0.0028, "plenum_dark", res=3))
    return objs


# --------------------------------------------------------------------------------------
# 6. SaggingCableRun_3m (Wall-mounted catenary electrical & telephone cables with cleats)
#    Wall at X=0, protrudes +X, runs along Y=[-1.50..+1.50]
# --------------------------------------------------------------------------------------
def build_sagging_cable_run():
    objs = []
    anchors_y = (-1.48, -0.52, 0.48, 1.48)
    # Wall porcelain insulator cleats & saddle clips
    for i, ay in enumerate(anchors_y):
        objs.append(H.box(f"CleatBase_{i}", (0.010, ay, 0.0), (0.020, 0.036, 0.052), "pa_cream", bevel=0.003))
        objs.append(H.cyl(f"CleatScrew_{i}", (0.018, ay, 0.0), (0.025, ay, 0.0), 0.0045, "rust_clamp", seg=6))

    # Main heavy black electrical cable draping with organic asymmetric catenary sag
    sags_a = (0.11, 0.19, 0.09)
    for i in range(3):
        pts = _catenary_pts((0.026, anchors_y[i], 0.012), (0.026, anchors_y[i + 1], 0.012),
                            sag=sags_a[i], steps=10, lateral_jitter=0.014 if i == 1 else 0.006)
        objs.append(H.pipe(f"CableMain_{i}", pts, 0.0072, "cable_pvc", res=4))

    # Secondary faded grey telecom/nurse-call cable sagging deeper with broken mid-clip!
    pts_b1 = _catenary_pts((0.022, anchors_y[0], -0.014), (0.022, anchors_y[2], -0.014),
                           sag=0.26, steps=14, lateral_jitter=0.022)
    pts_b2 = _catenary_pts((0.022, anchors_y[2], -0.014), (0.022, anchors_y[3], -0.014),
                           sag=0.14, steps=10, lateral_jitter=0.010)
    objs.append(H.pipe("CableTel_0", pts_b1, 0.0052, "cable_grey", res=4))
    objs.append(H.pipe("CableTel_1", pts_b2, 0.0052, "cable_grey", res=4))
    return objs


# --------------------------------------------------------------------------------------
# 7. SaggingCableDrop (Ceiling broken junction box w/ dangling lid & hanging cable loop)
#    Ceiling at Z=0, drops downward -Z
# --------------------------------------------------------------------------------------
def build_sagging_cable_drop():
    objs = []
    # Open cast ceiling junction box + rusted lid dangling askew on 1 corner screw!
    objs.append(H.box("DropJBox", (0.0, 0.0, -0.028), (0.11, 0.11, 0.056), "breaker_grey", bevel=0.005))
    objs.append(H.box("DropJLidAskew", (0.035, 0.028, -0.082), (0.115, 0.115, 0.008), "rust_clamp",
                      bevel=0.002, rot=(math.radians(48.0), math.radians(-26.0), math.radians(15.0))))
    # Hanging black coiled power loop + dangling stripped wire tail
    loop_pts = [
        (0.0, -0.02, -0.05),
        (0.05, -0.07, -0.24),
        (0.03, 0.01, -0.46),
        (-0.04, 0.08, -0.32),
        (-0.02, 0.03, -0.05),
    ]
    objs.append(H.pipe("DropCableLoop", loop_pts, 0.0068, "cable_pvc", res=4))
    tail_pts = [
        (-0.01, -0.01, -0.05),
        (-0.06, -0.04, -0.26),
        (-0.03, -0.09, -0.48),
        (-0.05, -0.06, -0.64),
    ]
    objs.append(H.pipe("DropCableTail", tail_pts, 0.0055, "cable_grey", res=4))
    # Exposed copper tip at bottom of snapped cable
    objs.append(H.cyl("DropCopperTip", (-0.05, -0.06, -0.64), (-0.052, -0.058, -0.675), 0.0032, "brass", seg=6))
    return objs


# --------------------------------------------------------------------------------------
# 8. ExposedCeilingMEPCluster (3.2m Unistrut trapeze rack + chilled pipe + med gas + cable tray)
#    Ceiling at Z=0, runs along Y=[-1.60..+1.60]
# --------------------------------------------------------------------------------------
def build_exposed_ceiling_mep():
    objs = []
    span = 3.20
    half = span * 0.5

    # 3 Unistrut galvanized steel trapeze frames hung from ceiling slab (Z=0 -> Z=-0.28)
    for hy in (-1.22, 0.0, 1.22):
        for sx in (-0.28, 0.28):
            objs.append(H.cyl(f"TrapRod_{hy:.1f}_{sx:.2f}", (sx, hy, -0.29), (sx, hy, 0.0), 0.006, "galv_conduit", seg=8))
            objs.append(H.box(f"TrapAnchor_{hy:.1f}_{sx:.2f}", (sx, hy, -0.008), (0.044, 0.044, 0.016), "rust_clamp", bevel=0.002))
        objs.append(H.box(f"TrapBar_{hy:.1f}", (0.0, hy, -0.275), (0.62, 0.036, 0.028), "galv_conduit", bevel=0.003))

    # 1. Insulated chilled-water / steam main pipe with flange rings & aluminum band straps
    objs.append(H.cyl("MEPChilledMain", (-0.17, -half, -0.205), (-0.17, half, -0.205), 0.044, "pipe_insulated", seg=14))
    for fy in (-1.05, 0.18, 1.05):
        objs.append(H.cyl(f"MEPFlange_{fy:.2f}", (-0.17, fy - 0.014, -0.205), (-0.17, fy + 0.014, -0.205), 0.052, "rust_clamp", seg=12))

    # 2. Color-coded hospital medical gas lines (O2 green, VAC yellow, AIR galv)
    objs.append(H.cyl("MEPMedO2", (-0.03, -half, -0.242), (-0.03, half, -0.242), 0.014, "pipe_med_green", seg=10))
    objs.append(H.cyl("MEPMedVAC", (0.02, -half, -0.242), (0.02, half, -0.242), 0.014, "pipe_med_yellow", seg=10))
    objs.append(H.cyl("MEPMedAIR", (0.07, -half, -0.242), (0.07, half, -0.242), 0.013, "galv_conduit", seg=10))

    # 3. Perforated galvanized overhead steel cable tray + bundled dark power cables
    objs.append(H.box("MEPTrayBase", (0.19, 0.0, -0.252), (0.15, span, 0.010), "anodized_alu", bevel=0.001))
    for sx in (0.118, 0.262):
        objs.append(H.box(f"MEPTraySide_{sx:.3f}", (sx, 0.0, -0.232), (0.008, span, 0.046), "anodized_alu", bevel=0.001))
    for k, cx in enumerate((0.155, 0.190, 0.225)):
        objs.append(H.cyl(f"MEPTrayCable_{k}", (cx, -half, -0.238), (cx, half, -0.238), 0.010,
                          "cable_pvc" if k != 1 else "cable_grey", seg=8))

    return objs


# --------------------------------------------------------------------------------------
# 9. ExpansionJointStrip_4m (Beveled aluminum + recessed neoprene floor movement joint)
#    Floor at Z=0, runs along Y=[-2.00..+2.00]
# --------------------------------------------------------------------------------------
def build_expansion_joint_strip():
    objs = []
    span = 4.00
    # Twin chamfered anodized aluminum flush side rails
    for side in (-1.0, 1.0):
        objs.append(H.box(f"ExpRail_{int(side)}", (side * 0.036, 0.0, 0.0042), (0.036, span, 0.0084),
                          "anodized_alu", bevel=0.0025, seg=2))
        # Countersunk stainless fastener heads spaced every 0.34m along each rail
        for k in range(11):
            sy = -1.70 + k * 0.34
            objs.append(H.cyl(f"ExpScrew_{int(side)}_{k}", (side * 0.038, sy, 0.0072), (side * 0.038, sy, 0.0094),
                              0.0042, "steel_dark", seg=8))
    # Central recessed dark ribbed elastomeric neoprene gasket (sits 2mm lower than rail crest!)
    objs.append(H.box("ExpGasketCore", (0.0, 0.0, 0.0028), (0.034, span, 0.0056), "rubber_ribbed", bevel=0.001))
    for rx in (-0.008, 0.0, 0.008):
        objs.append(H.box(f"ExpGasketRib_{rx:.3f}", (rx, 0.0, 0.0058), (0.004, span, 0.0022), "cable_pvc", bevel=0.0006))
    return objs


# --------------------------------------------------------------------------------------
# 10. WallDrainRunoffAssembly (2.75m exposed AC/clinical condensate drainpipe w/ clamps)
#     Wall at X=0, protrudes +X, runs vertically Z=[0.08..2.75]
# --------------------------------------------------------------------------------------
def build_wall_drain_runoff():
    objs = []
    # Main vertical uPVC condensate pipe with top ceiling elbow & bottom floor splash elbow
    pts = [
        (0.005, 0.0, 2.74),
        (0.048, 0.0, 2.71),
        (0.048, 0.0, 0.16),
        (0.072, 0.0, 0.09),
    ]
    objs.append(H.pipe("DrainPipeMain", pts, 0.022, "pvc_drain", res=5))
    # Leaky rubber coupling sleeve mid-pipe (physical origin of downward water streak!)
    objs.append(H.cyl("DrainCoupling", (0.048, 0.0, 1.54), (0.048, 0.0, 1.66), 0.028, "rubber_ribbed", seg=12, bevel=0.003))
    objs.append(H.cyl("DrainCleanoutCap", (0.048, 0.0, 0.56), (0.048, 0.0, 0.65), 0.027, "pvc_drain", seg=12))
    # 4 rusted steel saddle wall clamps bolted to plaster wall
    for cz in (0.40, 1.12, 1.88, 2.48):
        objs.append(H.box(f"DrainBack_{cz:.2f}", (0.008, 0.0, cz), (0.014, 0.095, 0.024), "rust_clamp", bevel=0.002))
        objs.append(H.cyl(f"DrainStrap_{cz:.2f}", (0.048, 0.0, cz - 0.010), (0.048, 0.0, cz + 0.010), 0.0265, "rust_clamp", seg=12))
        for sy in (-0.036, 0.036):
            objs.append(H.cyl(f"DrainBolt_{cz:.2f}_{sy:.2f}", (0.012, sy, cz), (0.022, sy, cz), 0.004, "steel_dark", seg=6))
    return objs


# --------------------------------------------------------------------------------------
# 11. WallTechBoxAssembly (Recessed steel hospital telemetry/junction wall box w/ screws,
#     hinged cover, rubber gasket, warning badge, conduit risers & bolted saddles)
#     Wall at X=0, protrudes +X, centered Z=0
# --------------------------------------------------------------------------------------
def build_wall_tech_box():
    objs = []
    # Rubber perimeter wall seal gasket + flanged back mounting plate w/ 4 slotted corner screws
    objs.append(H.box("WTB_WallGasket", (0.002, 0.0, 0.0), (0.004, 0.34, 0.44), "rubber_ribbed", bevel=0.001))
    objs.append(H.box("WTB_BackFlange", (0.009, 0.0, 0.0), (0.014, 0.36, 0.46), "breaker_grey", bevel=0.003))
    for sy in (-0.160, 0.160):
        for sz in (-0.210, 0.210):
            objs.append(H.cyl(f"WTB_MountBolt_{sy:+.2f}_{sz:+.2f}", (0.014, sy, sz), (0.022, sy, sz), 0.0055, "steel_dark", seg=8))
            objs.append(H.box(f"WTB_MountSlot_{sy:+.2f}_{sz:+.2f}", (0.0225, sy, sz), (0.0015, 0.009, 0.0022), "cable_pvc", bevel=0.0))
    # Main steel box enclosure + top rain-drip eyebrow + recessed door seam gap
    objs.append(H.box("WTB_Enclosure", (0.068, 0.0, 0.0), (0.112, 0.31, 0.41), "breaker_grey", bevel=0.006, seg=2))
    objs.append(H.box("WTB_TopHood", (0.074, 0.0, 0.212), (0.132, 0.33, 0.018), "breaker_grey", bevel=0.003))
    objs.append(H.box("WTB_DoorGap", (0.125, 0.0, 0.0), (0.006, 0.298, 0.398), "cable_pvc", bevel=0.001))
    objs.append(H.box("WTB_DoorLeaf", (0.134, 0.0, 0.0), (0.014, 0.288, 0.388), "breaker_grey", bevel=0.004, seg=2))
    # Dual barrel hinges on -Y side + quarter-turn hex latch & warning label plate on door
    for hz in (-0.12, 0.12):
        objs.append(H.cyl(f"WTB_Hinge_{hz:+.2f}", (0.136, -0.146, hz - 0.028), (0.136, -0.146, hz + 0.028), 0.0065, "satin_inox", seg=10))
        objs.append(H.box(f"WTB_HingeLeaf_{hz:+.2f}", (0.138, -0.130, hz), (0.005, 0.028, 0.052), "satin_inox", bevel=0.001))
    objs.append(H.cyl("WTB_CamLatch", (0.139, 0.118, 0.0), (0.154, 0.118, 0.0), 0.013, "brass", seg=12))
    objs.append(H.box("WTB_CamSlot", (0.155, 0.118, 0.0), (0.003, 0.004, 0.018), "cable_pvc", bevel=0.0))
    objs.append(H.box("WTB_WarnBadge", (0.142, -0.01, 0.085), (0.004, 0.14, 0.075), "pipe_med_yellow", bevel=0.0015))
    objs.append(H.box("WTB_WarnStripe", (0.1445, -0.01, 0.085), (0.002, 0.11, 0.018), "cable_pvc", bevel=0.0))
    for vy in (-0.08, -0.04, 0.0, 0.04, 0.08):
        objs.append(H.box(f"WTB_Vent_{vy:+.2f}", (0.142, vy, -0.125), (0.005, 0.022, 0.045), "cable_pvc", bevel=0.001))
    # Twin galvanized conduit risers up & down with cable glands + bolted wall saddle clamps
    for cy in (-0.065, 0.065):
        objs.append(H.cyl(f"WTB_GlandTop_{cy:+.3f}", (0.045, cy, 0.205), (0.045, cy, 0.236), 0.016, "brass", seg=8))
        objs.append(H.cyl(f"WTB_PipeTop_{cy:+.3f}", (0.045, cy, 0.232), (0.045, cy, 0.92), 0.011, "galv_conduit", seg=12))
        objs.append(H.cyl(f"WTB_GlandBot_{cy:+.3f}", (0.045, cy, -0.236), (0.045, cy, -0.205), 0.016, "brass", seg=8))
        objs.append(H.cyl(f"WTB_PipeBot_{cy:+.3f}", (0.045, cy, -0.62), (0.045, cy, -0.232), 0.011, "galv_conduit", seg=12))
        for cz in (-0.42, 0.48, 0.78):
            objs.append(H.box(f"WTB_Clamp_{cy:+.3f}_{cz:+.2f}", (0.024, cy, cz), (0.048, 0.042, 0.018), "rust_clamp", bevel=0.002))
            for dy in (-0.015, 0.015):
                objs.append(H.cyl(f"WTB_ClampBolt_{cy:+.3f}_{cz:+.2f}_{dy:+.3f}", (0.046, cy + dy, cz), (0.054, cy + dy, cz), 0.0035, "steel_dark", seg=6))
    return objs


# --------------------------------------------------------------------------------------
# 12. PipeValveManifold (Vertical hospital water/med-gas pipe manifold w/ 6-bolt flanges,
#     spoked cast-iron gate valve wheel, pressure gauge, flow collars & bolted wall clamps)
#     Wall at X=0, protrudes +X, Z in [0.0..2.70]
# --------------------------------------------------------------------------------------
def build_pipe_valve_manifold():
    objs = []
    # Twin parallel vertical risers (left: insulated/green O2 supply, right: galvanized service water)
    for py, r_p, kind in ((-0.095, 0.026, "pipe_med_green"), (0.095, 0.022, "galv_conduit")):
        objs.append(H.cyl(f"PVM_Pipe_{py:+.3f}", (0.068, py, 0.08), (0.068, py, 2.68), r_p, kind, seg=16))
        # Flow-direction color identification bands
        for bz in (0.72, 1.88):
            objs.append(H.cyl(f"PVM_Band_{py:+.3f}_{bz:.2f}", (0.068, py, bz - 0.032), (0.068, py, bz + 0.032), r_p + 0.0025, "pipe_med_yellow", seg=16))
        # Bolted 6-stud pipe flange couplings at Z=1.08 and Z=1.56
        for fz in (1.08, 1.56):
            objs.append(H.cyl(f"PVM_Flange_{py:+.3f}_{fz:.2f}", (0.068, py, fz - 0.016), (0.068, py, fz + 0.016), r_p + 0.022, "rust_clamp", seg=16, bevel=0.002))
            for k in range(6):
                a = k * math.tau / 6.0
                bx = 0.068 + math.cos(a) * (r_p + 0.014)
                by = py + math.sin(a) * (r_p + 0.014)
                objs.append(H.cyl(f"PVM_Stud_{py:+.3f}_{fz:.2f}_{k}", (bx, by, fz - 0.024), (bx, by, fz + 0.024), 0.0042, "steel_dark", seg=6))
    # Cross-over manifold bridge & central brass valve body at Z=1.32
    objs.append(H.cyl("PVM_CrossPipe", (0.068, -0.095, 1.32), (0.068, 0.095, 1.32), 0.018, "brass", seg=12))
    objs.append(H.cyl("PVM_ValveBody", (0.068, -0.095, 1.24), (0.068, -0.095, 1.40), 0.038, "brass", seg=16, bevel=0.004))
    objs.append(H.cyl("PVM_ValveStem", (0.068, -0.095, 1.32), (0.165, -0.095, 1.32), 0.010, "satin_inox", seg=10))
    # Spoked handwheel (outer torus rim approximated via 16-segment cyclic pipe + 4 spokes + center hub nut)
    wheel_pts = [(0.165, -0.095 + 0.068 * math.cos(k * math.tau / 16.0), 1.32 + 0.068 * math.sin(k * math.tau / 16.0)) for k in range(16)]
    objs.append(H.pipe("PVM_HandwheelRim", wheel_pts, 0.0085, "pipe_med_yellow", res=4, cyclic=True))
    for k in range(4):
        a = k * math.tau / 4.0
        objs.append(H.cyl(f"PVM_Spoke_{k}", (0.165, -0.095, 1.32),
                          (0.165, -0.095 + 0.066 * math.cos(a), 1.32 + 0.066 * math.sin(a)), 0.0055, "pipe_med_yellow", seg=8))
    objs.append(H.cyl("PVM_WheelNut", (0.162, -0.095, 1.32), (0.178, -0.095, 1.32), 0.014, "steel_dark", seg=6))
    # Analog pressure gauge mounted off right riser at Z=1.44
    objs.append(H.cyl("PVM_GaugeStem", (0.068, 0.095, 1.44), (0.128, 0.095, 1.44), 0.008, "brass", seg=10))
    objs.append(H.cyl("PVM_GaugeCase", (0.122, 0.095, 1.44), (0.154, 0.095, 1.44), 0.044, "satin_inox", seg=20, bevel=0.003))
    objs.append(H.cyl("PVM_GaugeFace", (0.154, 0.095, 1.44), (0.157, 0.095, 1.44), 0.038, "tbar_white", seg=20))
    objs.append(H.box("PVM_GaugeNeedle", (0.159, 0.104, 1.450), (0.003, 0.028, 0.004), "cable_pvc", rot=(0.55, 0, 0)))
    # Unistrut wall mounting bars + pipe saddle clamps + masonry anchor bolts at 3 heights
    for cz in (0.45, 1.32, 2.22):
        objs.append(H.box(f"PVM_WallStrut_{cz:.2f}", (0.014, 0.0, cz), (0.028, 0.34, 0.036), "rust_clamp", bevel=0.003))
        for sy in (-0.148, 0.148):
            objs.append(H.cyl(f"PVM_Anchor_{cz:.2f}_{sy:+.3f}", (0.026, sy, cz), (0.036, sy, cz), 0.006, "steel_dark", seg=6))
        for py, r_p in ((-0.095, 0.026), (0.095, 0.022)):
            objs.append(H.cyl(f"PVM_Clamp_{cz:.2f}_{py:+.3f}", (0.068, py, cz - 0.014), (0.068, py, cz + 0.014), r_p + 0.006, "rust_clamp", seg=14))
    return objs


# --------------------------------------------------------------------------------------
# 13. WallHandrailEndKit (1.8m precision hospital wall grab/handrail end section w/ 4-bolt
#     wall rosettes, knurled sleeves, expansion gap & beveled end returns)
#     Wall at X=0, protrudes +X, runs along Y=[-0.90..+0.90], Z=0.88
# --------------------------------------------------------------------------------------
def build_wall_handrail_end_kit():
    objs = []
    # Main stainless tubular grab bar w/ curved wall returns at both ends
    pts = [
        (0.012, -0.88, 0.88), (0.082, -0.88, 0.88), (0.090, -0.84, 0.88),
        (0.090, 0.84, 0.88), (0.082, 0.88, 0.88), (0.012, 0.88, 0.88),
    ]
    objs.append(H.pipe("WHE_MainRail", pts, 0.021, "satin_inox", res=6))
    # Expansion-gap dark rubber collar rings + knurled anti-slip grip bands
    for ky in (-0.52, 0.0, 0.52):
        objs.append(H.cyl(f"WHE_GapRing_{ky:+.2f}", (0.090, ky - 0.009, 0.88), (0.090, ky + 0.009, 0.88), 0.0235, "rubber_ribbed", seg=16))
    # 3 heavy wall rose flanges w/ 4 hex anchor bolts & swan-neck brackets
    for by in (-0.88, 0.0, 0.88):
        z_f = 0.88 if by != 0.0 else 0.82
        objs.append(H.cyl(f"WHE_Rosette_{by:+.2f}", (0.002, by, z_f), (0.018, by, z_f), 0.044, "satin_inox", seg=18, bevel=0.003))
        objs.append(H.cyl(f"WHE_Gasket_{by:+.2f}", (0.000, by, z_f), (0.004, by, z_f), 0.046, "rubber_ribbed", seg=18))
        for k in range(4):
            a = k * math.tau / 4.0 + math.pi * 0.25
            objs.append(H.cyl(f"WHE_Bolt_{by:+.2f}_{k}", (0.016, by + math.cos(a) * 0.031, z_f + math.sin(a) * 0.031),
                              (0.024, by + math.cos(a) * 0.031, z_f + math.sin(a) * 0.031), 0.0042, "steel_dark", seg=6))
        if by == 0.0:
            objs.append(H.pipe("WHE_MidNeck", [(0.014, 0.0, 0.82), (0.090, 0.0, 0.82), (0.090, 0.0, 0.865)], 0.0095, "satin_inox", res=4))
            objs.append(H.box("WHE_MidSaddle", (0.090, 0.0, 0.864), (0.026, 0.056, 0.009), "satin_inox", bevel=0.002))
    # Lower bolted hospital aluminum bumper rail w/ rubber insert & countersunk screws
    objs.append(H.box("WHE_CrashBase", (0.016, 0.0, 0.72), (0.028, 1.78, 0.095), "anodized_alu", bevel=0.004, seg=2))
    objs.append(H.box("WHE_CrashRubber", (0.033, 0.0, 0.72), (0.012, 1.76, 0.056), "rubber_ribbed", bevel=0.003))
    for sy in (-0.82, -0.41, 0.0, 0.41, 0.82):
        for sz in (0.684, 0.756):
            objs.append(H.cyl(f"WHE_BumpScr_{sy:+.2f}_{sz:.3f}", (0.029, sy, sz), (0.033, sy, sz), 0.0035, "steel_dark", seg=6))
    return objs


# --------------------------------------------------------------------------------------
# 14. FacadeShutterAndEaveDetail (Exterior 1987 Vietnamese hospital louvered shutter leaf
#     w/ tilted slats, iron pintle strap hinges, shutter dog hook & masonry anchor bolts)
#     Wall at X=0, protrudes +X, Z centered at 0 (1.36m tall x 0.54m wide)
# --------------------------------------------------------------------------------------
def build_facade_shutter_detail():
    objs = []
    sh_w, sh_h, sh_t = 0.54, 1.36, 0.042
    # Outer beveled hardwood/painted stiles & rails (faces +X outward from facade!)
    for sy in (-sh_w * 0.5 + 0.034, sh_w * 0.5 - 0.034):
        objs.append(H.box(f"FSH_Stile_{sy:+.3f}", (0.036, sy, 0.0), (sh_t, 0.068, sh_h), "pipe_med_green", bevel=0.004, seg=2))
    for sz, rh in ((-sh_h * 0.5 + 0.048, 0.096), (0.0, 0.068), (sh_h * 0.5 - 0.042, 0.084)):
        objs.append(H.box(f"FSH_Rail_{sz:+.3f}", (0.036, 0.0, sz), (sh_t, sh_w - 0.12, rh), "pipe_med_green", bevel=0.004, seg=2))
    # 16 angled ventilation louver blades (8 lower bay + 8 upper bay)
    for bay_z0 in (-0.54, 0.08):
        for i in range(8):
            lz = bay_z0 + i * 0.060
            objs.append(H.box(f"FSH_Slat_{bay_z0:+.2f}_{i}", (0.036, 0.0, lz), (0.034, sh_w - 0.132, 0.011),
                              "pipe_med_green", bevel=0.0015, rot=(0.0, math.radians(-32.0), 0.0)))
    # Twin forged iron strap hinges w/ pintle pins & 6 coach bolts
    for hz in (-0.48, 0.48):
        objs.append(H.box(f"FSH_Strap_{hz:+.2f}", (0.060, -0.09, hz), (0.008, 0.34, 0.038), "rust_clamp", bevel=0.002))
        objs.append(H.cyl(f"FSH_Pintle_{hz:+.2f}", (0.036, -sh_w * 0.5 - 0.014, hz - 0.034), (0.036, -sh_w * 0.5 - 0.014, hz + 0.034), 0.010, "rust_clamp", seg=10))
        objs.append(H.box(f"FSH_WallPlate_{hz:+.2f}", (0.010, -sh_w * 0.5 - 0.020, hz), (0.020, 0.048, 0.095), "rust_clamp", bevel=0.002))
        for by in (-0.21, -0.10, 0.02):
            objs.append(H.cyl(f"FSH_Bolt_{hz:+.2f}_{by:+.2f}", (0.062, by, hz), (0.070, by, hz), 0.0055, "steel_dark", seg=6))
    # Bottom wrought-iron shutter catch dog + concrete wall anchor plug
    objs.append(H.pipe("FSH_CatchHook", [(0.012, sh_w * 0.5 + 0.04, -0.58), (0.075, sh_w * 0.5 + 0.04, -0.58),
                                         (0.075, sh_w * 0.5 - 0.02, -0.52)], 0.006, "rust_clamp", res=4))
    return objs


def build_all_parts():
    return {
        "DroppedCeilingBay_2x2":      build_dropped_ceiling_bay(),
        "DroppedCeilingBay_Damaged":  build_dropped_ceiling_damaged(),
        "PlasterSpallBrick3D_A":      build_plaster_spall_a(),
        "PlasterSpallBrick3D_B":      build_plaster_spall_b(),
        "WallCrack3D_Vertical":       build_wall_crack_vertical(),
        "SaggingCableRun_3m":         build_sagging_cable_run(),
        "SaggingCableDrop":           build_sagging_cable_drop(),
        "ExposedCeilingMEPCluster":   build_exposed_ceiling_mep(),
        "ExpansionJointStrip_4m":     build_expansion_joint_strip(),
        "WallDrainRunoffAssembly":    build_wall_drain_runoff(),
        "WallTechBoxAssembly":        build_wall_tech_box(),
        "PipeValveManifold":          build_pipe_valve_manifold(),
        "WallHandrailEndKit":         build_wall_handrail_end_kit(),
        "FacadeShutterAndEaveDetail": build_facade_shutter_detail(),
    }


def run():
    H.SRC_DIR = SRC_DIR
    H.RENDER_DIR = RENDER_DIR
    H.export_hero_asset(
        "CTCC_ARCH_AAADetails",
        build_all_parts,
        {"AAA_ArchDetails": {"res": 2048, "bake_r": True, "margin": 0.012}},
        make_lods=False,
        separate_parts=True,
        render=False,
        ao_samples=10,
    )


if __name__ == "__main__":
    run()
