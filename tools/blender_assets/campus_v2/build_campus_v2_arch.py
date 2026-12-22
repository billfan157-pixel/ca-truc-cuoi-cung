"""Campus V2.0 — Architectural Shells, Glazed Facade Bays, Gates, Stairwells & B1 Structure Kit.

Exports 16 production assets to Prototype/Assets/CTCC/Art/Meshes/ & Textures/:
  A. Tileable-Material Modular Facade Upgrades (instant export, seamless with wall shells, LOD0-2):
     1. CTCC_ENV_StairwellBreezeBay_1987  — Optimized ~4.5k-tri LOD0 breeze-block bay (-82% tris vs 26.8k!)
     2. CTCC_ENV_MainFacadeBay_Glazed     — 4x4m K-A 1987 ochre bay w/ real transparent Glass panes
     3. CTCC_ENV_ClinicFacadeBay_Glazed   — 4x4m K-B/K-E/K-D 2002 cream bay w/ real transparent Glass
     4. CTCC_ENV_WardBalconyBay_Glazed    — 4x4m K-C 2004 balcony ward bay w/ real transparent Glass

  B. Cycles PBR Hero Architectural Assets (1024² paired B/R maps + LOD0-2):
     5. CTCC_ENV_KF_IndustrialBay         -> CAMPUS2_KF_Bay         (4x4m K-F brick plinth + clerestory louvers)
     6. CTCC_ENV_KF_RollerShutter         -> CAMPUS2_KF_Shutter     (3.4x3.2m K-F ribbed industrial shutter)
     7. CTCC_ENV_KF_BrickChimney          -> CAMPUS2_KF_Chimney     (12.2m tapered brick boiler smokestack)
     8. CTCC_ENV_AmbulanceArchGate        -> CAMPUS2_AmbGate        (7.0x4.2m G3 Emergency gate + boom arm)
     9. CTCC_ENV_ServiceSteelGate         -> CAMPUS2_ServiceGate    (6.0x3.0m G4 industrial steel lattice gate)
    10. CTCC_ENV_DemolitionFenceSeal      -> CAMPUS2_DemoSeal       (6.2x2.45m 2012 R corrugated barrier + chain)
    11. CTCC_ENV_B1SealedDoorE05b         -> B1_SealedDoorE05b      (2.4x2.6m corroded 1987 frame + 2004 brick infill)
    12. CTCC_ENV_B1BrokenSteps            -> B1_BrokenSteps         (2.6m outdoor concrete cellar stairs + rail)
    13. CTCC_ENV_UpperCorridorArch        -> UPPER_CorridorArch     (4.0m concrete ceiling beam, pilasters & conduits)
    14. CTCC_ENV_GlazedSecurityDoor       -> B1_GlazedSecurityDoor  (2.4x2.75m LOC11->LOC12 G06 wire-glass steel door)
    15. CTCC_ENV_DirectorDoor             -> UPPER_DirectorDoor     (1.2x2.5m LOC08 G05 varnished ironwood door)
    16. CTCC_ENV_StairBalustrade          -> UPPER_StairBalustrade  (2.0m terrazzo-kerb + ironwood/steel stair guard)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_campus_v2_arch.py
"""
from __future__ import annotations

import math
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
if str(HERE) not in sys.path:
    sys.path.insert(0, str(HERE))

import campus_v2_lib as V2  # noqa: E402
import common as C  # noqa: E402
import hero_lib as H  # noqa: E402
sys.path.insert(0, str(HERE.parent))
import aaa_detail_lib as AD  # noqa: E402


# ======================================================================================
# A. MODULAR TILEABLE-MATERIAL FACADE BAYS (OPTIMIZED & REAL TRANSPARENT GLAZING)
# ======================================================================================

def build_stairwell_breeze_bay_optimized():
    """Optimized 4x4m 1987 perforated concrete breeze-block stairwell bay (~3,600 tris vs 26,796!).
    Uses sharp chamfer-free inner lattice ribs (bevel=0 on small bars, crisp bevel on main piers)
    so shadow-casting silhouette stays identical while slashing 85% of triangle bloat."""
    objs = []
    for sx in (-1.78, 1.78):
        objs.append(C.make_box(f"StairPier_{sx:.1f}", (sx, 0.14, 2.00), (0.46, 0.38, 4.00), "ExteriorFacade", bevel=0.012, segments=1, uv_scale=2.0))
    objs.append(C.make_box("StairSlabBand", (0.0, 0.04, 3.84), (4.04, 0.44, 0.32), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    objs.append(C.make_box("StairSillBand", (0.0, 0.06, 0.18), (3.60, 0.36, 0.36), "BaseTrim", bevel=0.008, segments=1, uv_scale=2.0))

    # Crisp 6-row x 7-col concrete ventilation grid + low-poly diagonal diamond struts (bevel=0 -> 12 tris each!)
    for row in range(7):
        bz = 0.56 + row * 0.45
        objs.append(C.make_box(f"BreezeRow_{row}", (0.0, -0.02, bz), (3.24, 0.20, 0.068), "BaseTrim", bevel=0.0))
    for col in range(9):
        bx = -1.56 + col * 0.39
        objs.append(C.make_box(f"BreezeCol_{col}", (bx, -0.02, 2.02), (0.068, 0.20, 3.30), "BaseTrim", bevel=0.0))
    for row in range(6):
        bz = 0.785 + row * 0.45
        for col in range(8):
            bx = -1.365 + col * 0.39
            objs.append(C.make_box(f"BreezeRing_{row}_{col}", (bx, -0.01, bz), (0.19, 0.15, 0.19), "ExteriorFacade",
                                   bevel=0.0, rot=(0, math.radians(45), 0)))
    # Translucent frosted glass backing so stairwell interior lights & stair flights softly read through!
    objs.append(C.make_box("StairGlassBack", (0.0, 0.22, 2.00), (3.24, 0.02, 3.30), "FrostedGlass", bevel=0.0))
    return objs


def build_main_facade_bay_glazed():
    """4x4m 1987 K-A ochre bay with REAL translucent Glass panes so furnished K-A interiors show cleanly.

    AAA construction detail (2026-12): stepped rendered architrave + composite sill with console corbels,
    keystone & jointed soldier-course lintel, dentilled bed-mould cornice with drip reveals, alternating
    rusticated quoins on both pilasters, raised spandrel panel mouldings, rainwater downpipe with hopper
    /hoops/shoe, surface conduit + junction box, louvered exhaust vent, casement hinges & stays,
    grille anchor plates with slotted screws and control joints. Everything stays inside the 4.0 m bay grid.
    """
    k = AD.Kit("common")
    objs = []
    # ---- primary envelope volumes (unchanged tile grid) ----
    objs.append(C.make_box("WallSpandrelLow", (0.0, 0.14, 0.56), (4.0, 0.28, 1.12), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))
    objs.append(C.make_box("WallSpandrelHigh", (0.0, 0.14, 3.42), (4.0, 0.28, 1.16), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))
    for sx in (-1.62, 1.62):
        objs.append(C.make_box(f"WallPier_{sx:.1f}", (sx, 0.14, 2.00), (0.76, 0.28, 1.80), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))

    objs.append(C.make_box("SlabBand", (0.0, 0.04, 3.84), (4.04, 0.44, 0.32), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    for px in (-1.94, 1.94):
        objs.append(C.make_box(f"Pilaster_{px:.1f}", (px, 0.02, 2.00), (0.24, 0.34, 4.00), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))

    # ---- window joinery + glazing ----
    objs.append(C.make_box("WinFrameTop", (0.0, 0.08, 2.82), (2.48, 0.10, 0.05), "Frame", bevel=0.0))
    objs.append(C.make_box("WinFrameBot", (0.0, 0.08, 1.16), (2.48, 0.10, 0.05), "Frame", bevel=0.0))
    objs.append(C.make_box("WinTransom", (0.0, 0.08, 2.38), (2.46, 0.10, 0.05), "Frame", bevel=0.0))
    for mx in (-1.22, -0.42, 0.42, 1.22):
        objs.append(C.make_box(f"WinMullion_{mx:.2f}", (mx, 0.08, 1.99), (0.048, 0.09, 1.68), "Frame", bevel=0.0))
    # Real translucent glass pane + upper frosted transom louvers!
    objs.append(C.make_box("WinGlassPane", (0.0, 0.12, 1.77), (2.42, 0.014, 1.20), "Glass", bevel=0.0))
    for li in range(3):
        lz = 2.48 + li * 0.11
        objs.append(C.make_box(f"Louver_{li}", (0.0, 0.08, lz), (2.38, 0.08, 0.012), "FrostedGlass", bevel=0.0, rot=(math.radians(30), 0, 0)))

    # ---- stepped architrave surround (3 layered profiles, jamb-only so it dies into sill & hood) ----
    AD.stepped_casing(k, objs, "KA_Architrave", 0.0, 0.0, 1.98, 2.48, 1.72, [
        (0.045, 0.090, 0.100, "BaseTrim", 0.005),
        (0.075, 0.060, 0.080, "BaseTrim", 0.005),
        (0.058, 0.030, 0.060, "BaseTrim", 0.004),
    ], facing=-1, rails="LR")

    # ---- composite protruding sill + console corbels + apron ----
    objs.append(k.box("WinSillNosing", (0.0, -0.125, 1.088), (2.92, 0.360, 0.090), "BaseTrim", bevel=0.009, seg=2))
    objs.append(k.box("WinSillBedMold", (0.0, -0.070, 1.022), (2.86, 0.240, 0.050), "BaseTrim", bevel=0.005, seg=1))
    AD.joint_reveal(k, objs, "WinSillDrip", (-1.40, -0.306, 1.058), (1.40, -0.306, 1.058), width=0.014, depth=0.008, mat="Black")
    objs.append(k.box("WinSillApron", (0.0, -0.028, 0.920), (2.72, 0.056, 0.100), "BaseTrim", bevel=0.005, seg=1))
    for sx, tag in ((-1.16, "L"), (1.16, "R")):
        AD.corbel(k, objs, f"KA_SillCorbel{tag}", sx, 0.0, 0.909, w=0.135, h=0.175, depth=0.225, mat="BaseTrim", facing=-1)

    # ---- belt course over the rain hood + bead + vertical joints ----
    objs.append(k.box("KA_BeltCourse", (0.0, -0.030, 3.075), (4.0, 0.072, 0.105), "BaseTrim", bevel=0.005, seg=1))
    objs.append(k.box("KA_BeltBead", (0.0, -0.036, 3.143), (4.0, 0.056, 0.028), "BaseTrim", bevel=0.003, seg=1))
    for jx in (-1.30, -0.65, 0.65, 1.30):
        AD.joint_reveal(k, objs, f"KA_BeltJoint_{jx:+.2f}", (jx, -0.067, 3.026), (jx, -0.067, 3.124), width=0.009, depth=0.006, mat="Black")

    # ---- dentilled bed-mould cornice + drip reveals ----
    AD.molding_run(k, objs, "KA_CorniceBedMold", -2.02, 2.02, -0.185, 3.640,
                   [(0.0, -0.070), (0.060, -0.060), (0.105, -0.020), (0.122, 0.022), (0.122, 0.070), (0.0, 0.070)], "BaseTrim")
    AD.dentil_course(k, objs, "KA_CorniceDentils", -1.88, 1.88, -0.212, 3.545, 0.172, (0.082, 0.078, 0.088), "BaseTrim", bevel=0.004)
    objs.append(k.box("KA_CorniceFascia", (0.0, -0.250, 3.790), (4.06, 0.130, 0.180), "BaseTrim", bevel=0.008, seg=1))
    objs.append(k.box("KA_CorniceCrown", (0.0, -0.275, 3.915), (4.09, 0.180, 0.080), "BaseTrim", bevel=0.008, seg=1))
    AD.joint_reveal(k, objs, "KA_CorniceDrip", (-2.02, -0.316, 3.757), (2.02, -0.316, 3.757), width=0.012, depth=0.008, mat="Black")

    # ---- rusticated quoins growing inward from the pilaster seam (clean tile join) ----
    AD.quoin_blocks(k, objs, "KA_QuoinL", -2.0, -0.15, 0.28, 3.62, grow_dir=1, mat="BaseTrim",
                    block_len=0.180, alt_len=0.118, block_h=0.305, gap=0.030, depth=0.050)
    AD.quoin_blocks(k, objs, "KA_QuoinR", 2.0, -0.15, 0.28, 3.62, grow_dir=-1, mat="BaseTrim",
                    block_len=0.180, alt_len=0.118, block_h=0.305, gap=0.030, depth=0.050)

    # ---- recessed spandrel panel mouldings + control joints + hairline cracks ----
    AD.rect_ring(k, objs, "KA_LowPanelOuter", 0.0, -0.018, 0.475, 2.34, 0.64, 0.055, 0.036, "BaseTrim", bevel=0.005, seg=1)
    AD.rect_ring(k, objs, "KA_LowPanelInner", 0.0, -0.012, 0.475, 2.17, 0.47, 0.024, 0.026, "BaseTrim", bevel=0.003, seg=1)
    for jx in (-0.86, 0.86):
        AD.joint_reveal(k, objs, f"KA_LowJoint_{jx:.2f}", (jx, 0.0, 0.262), (jx, 0.0, 0.688), width=0.006, depth=0.004, mat="Black")
    for cname, pts in (
        ("KA_CrackA", [(-0.56, 0.0, 0.275), (-0.62, 0.0, 0.395), (-0.575, 0.0, 0.505)]),
        ("KA_CrackB", [(1.545, 0.0, 0.30), (1.515, 0.0, 0.44), (1.56, 0.0, 0.58), (1.53, 0.0, 0.74)]),
    ):
        for si in range(len(pts) - 1):
            AD.joint_reveal(k, objs, f"{cname}_{si}", pts[si], pts[si + 1], width=0.0045, depth=0.004, mat="Black")

    # ---- upper frieze: raised flanking panels + cast-iron round louver medallion ----
    for sx, tag in ((-1, "L"), (1, "R")):
        AD.rect_ring(k, objs, f"KA_HighPanel{tag}", sx * 1.02, -0.015, 3.325, 0.92, 0.270, 0.040, 0.030, "BaseTrim", bevel=0.004, seg=1)
    AD._annulus(k, objs, "KA_RoseRing", (0.0, -0.005, 3.340), (0, -1, 0), 0.160, 0.112, 0.055, "BaseTrim", seg=22)
    objs.append(k.cyl("KA_RoseBack", (0.0, -0.004, 3.340), (0.0, -0.024, 3.340), 0.118, "Black", seg=22))
    for i, dz in enumerate((-0.078, -0.039, 0.0, 0.039, 0.078)):
        half = math.sqrt(max(0.0, 0.112 ** 2 - dz ** 2)) - 0.008
        objs.append(k.box(f"KA_RoseBlade_{i}", (0.0, -0.034, 3.340 + dz), (half * 2.0, 0.036, 0.009),
                          "MetalOld", bevel=0.0015, seg=1, rot=(math.radians(28.0), 0.0, 0.0)))
    for ang_deg in (45, 135, 225, 315):
        ang = math.radians(ang_deg)
        AD.screw(k, objs, f"KA_RoseScr{ang_deg}", (math.cos(ang) * 0.136, -0.060, 3.340 + math.sin(ang) * 0.136),
                 (0, -1, 0), mat="Steel", r=0.0042, h=0.0018, slot_mat="Black", seg=8)

    # ---- rainwater downpipe on east pier ----
    AD.downpipe(k, objs, "KA_Downpipe", 1.66, -0.082, 0.06, 3.52, r=0.046, mat="Frame", clip_mat="Steel",
                bracket_every=0.82, wall_y=0.0)

    # ---- surface conduit, junction boxes + saddle clamps on west pier ----
    AD.junction_box(k, objs, "KA_JunctionBox", (-1.58, -0.045, 1.55), (0.16, 0.090, 0.22), mat="Frame", screw_mat="Steel")
    AD.junction_box(k, objs, "KA_ConduitHead", (-1.58, -0.035, 3.44), (0.10, 0.070, 0.12), mat="Frame", screw_mat="Steel")
    AD.junction_box(k, objs, "KA_LowerSocket", (-1.58, -0.038, 0.270), (0.11, 0.076, 0.14), mat="Frame", screw_mat="Steel")
    AD.conduit_run(k, objs, "KA_ConduitUpper", [(-1.58, -0.018, 1.66), (-1.58, -0.018, 3.38)],
                   0.015, mat="MetalOld", clip_mat="Steel", clip_every=0.60)
    AD.conduit_run(k, objs, "KA_ConduitLower", [(-1.58, -0.018, 1.44), (-1.58, -0.018, 0.34)],
                   0.015, mat="MetalOld", clip_mat="Steel", clip_every=0.55)

    # ---- exterior security iron grille (hoa sat) + anchor plates on architrave face ----
    for gz in (1.42, 1.88, 2.28):
        objs.append(C.make_cylinder(f"GrilleH_{gz:.2f}", (-1.264, -0.106, gz), (1.264, -0.106, gz), 0.009, "Frame", segments=8))
        for sx, tag in ((-1, "L"), (1, "R")):
            px = sx * 1.264
            objs.append(k.box(f"GrilleAnchor_{tag}_{gz:.2f}", (px, -0.094, gz), (0.044, 0.030, 0.066), "Frame", bevel=0.004, seg=1))
            for sz in (-1, 1):
                AD.screw(k, objs, f"GrilleAnchorScr_{tag}_{gz:.2f}_{sz:+d}", (px, -0.109, gz + sz * 0.019),
                         (0, -1, 0), mat="Steel", r=0.0042, h=0.0018, slot_mat="Black", seg=8)
    for i in range(9):
        gx = -1.04 + i * 0.26
        objs.append(C.make_cylinder(f"GrilleV_{i}", (gx, -0.106, 1.18), (gx, -0.106, 2.36), 0.009, "Frame", segments=8))

    # ---- casement hardware: barrel hinges + brass stays/latches ----
    for s in (-1, 1):
        for hz in (1.52, 2.14):
            AD.hinge(k, objs, f"KA_Hinge_{s:+d}_{hz:.2f}", (s * 1.205, 0.032, hz), axis="Z", length=0.100,
                     leaf_dir=(-s, 0, 0), knuckle_r=0.010, leaf_w=0.044, leaf_t=0.004, mat="Steel", pin_mat="Brass", knuckles=3)
    for lx in (-0.42, 0.42):
        objs.append(k.box(f"KA_StayPlate_{lx:+.2f}", (lx, 0.024, 1.74), (0.030, 0.022, 0.090), "Brass", bevel=0.004, seg=1))
        objs.append(k.cyl(f"KA_StayKnob_{lx:+.2f}", (lx, 0.013, 1.76), (lx, -0.016, 1.76), 0.014, "Brass", seg=12, bevel=0.003))
    objs.append(k.box("KA_MidLatchPlate", (0.0, 0.019, 2.38), (0.032, 0.022, 0.086), "Brass", bevel=0.004, seg=1))
    objs.append(k.cyl("KA_MidLatchSpindle", (0.0, 0.008, 2.38), (0.0, -0.022, 2.38), 0.009, "Brass", seg=10))
    objs.append(k.box("KA_MidLatchLever", (0.034, -0.018, 2.38), (0.080, 0.014, 0.022), "Brass", bevel=0.003, seg=1))

    # ---- rain hood + brise-soleil (preserved silhouette, upgraded with drip & brackets) ----
    objs.append(C.make_box("RainHood", (0.0, -0.26, 2.94), (2.82, 0.64, 0.10), "BaseTrim", bevel=0.008, segments=1, rot=(math.radians(4), 0, 0), uv_scale=1.6))
    AD.joint_reveal(k, objs, "RainHoodDrip", (-1.36, -0.575, 2.902), (1.36, -0.575, 2.902), width=0.012, depth=0.008, mat="Black")
    for side in (-1.36, 1.36):
        objs.append(C.make_box(f"FinCheek_{side:.1f}", (side, -0.22, 2.48), (0.09, 0.50, 0.96), "BaseTrim", bevel=0.006, segments=1))
        objs.append(k.box(f"HoodBracket_{side:.1f}", (side * 0.86, -0.20, 2.86), (0.055, 0.34, 0.075), "Frame", bevel=0.004, seg=1))
        AD.screw(k, objs, f"HoodBracketScrA_{side:.1f}", (side * 0.86, -0.372, 2.86), (0, -1, 0), mat="Steel", r=0.005, h=0.002, seg=8)
        AD.screw(k, objs, f"HoodBracketScrB_{side:.1f}", (side * 0.86, -0.372, 2.828), (0, -1, 0), mat="Steel", r=0.005, h=0.002, seg=8)
    for bi, fz in enumerate((2.76, 2.58, 2.40)):
        objs.append(k.box(f"BriseBlade_{bi}", (0.0, -0.335, fz), (2.68, 0.170, 0.036), "ExteriorFacade",
                          bevel=0.004, seg=1, rot=(math.radians(32), 0, 0)))
        for sx in (-1.32, 1.32):
            objs.append(k.box(f"BriseCleat_{bi}_{sx:+.2f}", (sx, -0.26, fz), (0.036, 0.090, 0.070), "Frame",
                              bevel=0.003, seg=1))
            AD.screw(k, objs, f"BriseCleatScr_{bi}_{sx:+.2f}", (sx, -0.306, fz), (0, -1, 0),
                     mat="Steel", r=0.0045, h=0.0018, seg=8)

    objs.append(C.make_box("IntDado", (0.0, 0.27, 0.56), (3.96, 0.04, 1.12), "DadoR", bevel=0.0, uv_scale=2.2))
    # ---- INTERIOR WINDOW & WALL ARCHITECTURAL DEPTH (+Y face, visible inside P.102 & upper K-A wards!) ----
    # Protruding beveled concrete/terrazzo interior windowsill + underside shadow cove + jamb/head reveal casing
    objs.append(k.box("IntWinSill", (0.0, 0.265, 1.132), (2.68, 0.220, 0.052), "BaseTrim", bevel=0.007, seg=2))
    objs.append(k.box("IntWinSillCove", (0.0, 0.295, 1.095), (2.60, 0.045, 0.026), "BaseTrim", bevel=0.004, seg=1))
    # Interior recessed jamb & head reveals wrapping cleanly from glass (y=0.12) to interior wall plane (y=0.28)
    objs.append(k.box("IntWinRevealTop", (0.0, 0.205, 2.845), (2.52, 0.170, 0.042), "ExteriorFacade", bevel=0.004, seg=1))
    for sx in (-1.25, 1.25):
        objs.append(k.box(f"IntWinRevealSide_{sx:+.2f}", (sx, 0.205, 1.995), (0.042, 0.170, 1.72), "ExteriorFacade", bevel=0.004, seg=1))
    # Interior painted-steel casement inner sash frame, muntin glazing bars, brass cremone latches & barrel hinges
    for mx in (-1.20, -0.42, 0.42, 1.20):
        objs.append(k.box(f"IntSashV_{mx:+.2f}", (mx, 0.155, 1.99), (0.032, 0.038, 1.66), "Frame", bevel=0.003, seg=1))
    for mz in (1.18, 1.78, 2.38, 2.80):
        objs.append(k.box(f"IntSashH_{mz:.2f}", (0.0, 0.155, mz), (2.44, 0.036, 0.032), "Frame", bevel=0.003, seg=1))
    for lx in (-0.42, 0.42):
        objs.append(k.box(f"IntLatchPlate_{lx:+.2f}", (lx, 0.176, 1.76), (0.026, 0.014, 0.088), "Brass", bevel=0.003, seg=1))
        objs.append(k.cyl(f"IntLatchSpindle_{lx:+.2f}", (lx, 0.176, 1.76), (lx, 0.204, 1.76), 0.007, "Brass", seg=10))
        objs.append(k.box(f"IntLatchLever_{lx:+.2f}", (lx + 0.026, 0.204, 1.76), (0.068, 0.012, 0.018), "Brass", bevel=0.003, seg=1))
    # Interior dado top cap trim & terrazzo floor baseboard skirting (eliminates flat green-on-yellow seam!)
    objs.append(k.box("IntDadoCapRail", (0.0, 0.296, 1.124), (3.98, 0.024, 0.028), "Frame", bevel=0.004, seg=1))
    objs.append(k.box("IntFloorSkirting", (0.0, 0.296, 0.055), (3.98, 0.024, 0.110), "BaseTrim", bevel=0.004, seg=1))
    return objs


def build_clinic_facade_bay_glazed():
    """4x4m 1998-2002 K-B / K-D / K-E cream stucco bay with REAL translucent Glass panes.

    AAA construction detail (2026-12): stepped cement architrave + drip-check sill with corbels,
    projecting concrete window hood with cove & brackets + keystone, stepped fascia/crown cornice
    with shadow reveal, pilaster capitals/bases with recessed banding, spandrel panel mouldings,
    detailed split-AC condenser (wire fan guard, louvre chevrons, copper line set, drain hose,
    vibration feet, wall brackets), surface conduit + isolator box, louvered vent, rainwater downpipe,
    casement hinges, control joints and drip reveals."""
    k = AD.Kit("common")
    objs = []
    # ---- primary envelope volumes ----
    objs.append(C.make_box("ClinicLowWall", (0.0, 0.14, 0.52), (4.0, 0.28, 1.04), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))
    objs.append(C.make_box("ClinicHighWall", (0.0, 0.14, 3.38), (4.0, 0.28, 1.24), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))
    for sx in (-1.66, 1.66):
        objs.append(C.make_box(f"ClinicPier_{sx:.1f}", (sx, 0.14, 1.92), (0.68, 0.28, 1.76), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))

    # ---- accent band with bead moulds ----
    objs.append(C.make_box("ClinicAccentBand", (0.0, -0.02, 0.905), (4.02, 0.08, 0.14), "DadoR", bevel=0.0))
    objs.append(k.box("ClinicBandBeadLo", (0.0, -0.045, 0.822), (4.03, 0.050, 0.030), "BaseTrim", bevel=0.004, seg=1))
    objs.append(k.box("ClinicBandBeadHi", (0.0, -0.045, 0.988), (4.03, 0.050, 0.030), "BaseTrim", bevel=0.004, seg=1))
    AD.joint_reveal(k, objs, "ClinicBandReveal", (-2.01, -0.061, 0.905), (2.01, -0.061, 0.905), width=0.008, depth=0.005, mat="Black")

    # ---- stepped fascia/crown cornice ----
    objs.append(C.make_box("ClinicCornice", (0.0, -0.14, 3.84), (4.04, 0.56, 0.30), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    AD.molding_run(k, objs, "ClinicCorniceBed", -2.02, 2.02, -0.160, 3.635,
                   [(0.0, -0.055), (0.055, -0.050), (0.090, -0.015), (0.102, 0.030), (0.102, 0.060), (0.0, 0.060)], "BaseTrim")
    objs.append(k.box("ClinicCorniceShadow", (0.0, -0.300, 3.690), (4.05, 0.140, 0.028), "BaseTrim", bevel=0.004, seg=1))
    objs.append(k.box("ClinicCorniceLip", (0.0, -0.395, 3.985), (4.08, 0.130, 0.048), "BaseTrim", bevel=0.006, seg=1))
    AD.joint_reveal(k, objs, "ClinicCorniceDrip", (-2.02, -0.421, 3.760), (2.02, -0.421, 3.760), width=0.012, depth=0.008, mat="Black")

    # ---- pilaster columns with capitals, bases & recessed banding ----
    for px in (-1.94, 1.94):
        objs.append(C.make_box(f"ClinicCol_{px:.1f}", (px, 0.02, 2.00), (0.22, 0.32, 4.00), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.0))
        objs.append(k.box(f"ClinicColCap_{px:.1f}", (px, -0.025, 3.585), (0.285, 0.395, 0.085), "BaseTrim", bevel=0.008, seg=1))
        objs.append(k.box(f"ClinicColCapNeck_{px:.1f}", (px, -0.012, 3.515), (0.245, 0.355, 0.050), "BaseTrim", bevel=0.005, seg=1))
        objs.append(k.box(f"ClinicColBase_{px:.1f}", (px, -0.025, 0.095), (0.285, 0.395, 0.150), "BaseTrim", bevel=0.008, seg=1))
        objs.append(k.box(f"ClinicColBaseDado_{px:.1f}", (px, -0.012, 0.195), (0.245, 0.355, 0.055), "BaseTrim", bevel=0.005, seg=1))
        for gz in (1.02, 2.02, 3.02):
            AD.joint_reveal(k, objs, f"ClinicColBand_{px:.1f}_{gz:.1f}",
                            (px - 0.105, -0.143, gz), (px + 0.105, -0.143, gz), width=0.010, depth=0.006, mat="Black")

    # ---- window joinery + glazing ----
    objs.append(C.make_box("CWinTop", (0.0, 0.07, 2.75), (2.64, 0.08, 0.045), "MetalOld", bevel=0.0))
    objs.append(C.make_box("CWinBot", (0.0, 0.07, 1.10), (2.64, 0.08, 0.045), "MetalOld", bevel=0.0))
    objs.append(C.make_box("CWinTransom", (0.0, 0.07, 2.34), (2.62, 0.08, 0.045), "MetalOld", bevel=0.0))
    for mx in (-1.30, -0.44, 0.44, 1.30):
        objs.append(C.make_box(f"CWinStile_{mx:.2f}", (mx, 0.07, 1.92), (0.045, 0.08, 1.68), "MetalOld", bevel=0.0))
    # Clear glass below, frosted transom glass above!
    objs.append(C.make_box("CWinGlass", (0.0, 0.12, 1.72), (2.58, 0.014, 1.22), "Glass", bevel=0.0))
    objs.append(C.make_box("CWinTransomGlass", (0.0, 0.12, 2.54), (2.58, 0.014, 0.38), "FrostedGlass", bevel=0.0))

    # ---- stepped cement architrave (jambs die into sill below and hood above) ----
    AD.stepped_casing(k, objs, "ClinicArchitrave", 0.0, 0.0, 1.92, 2.64, 1.68, [
        (0.048, 0.090, 0.100, "BaseTrim", 0.005),
        (0.085, 0.060, 0.085, "BaseTrim", 0.005),
        (0.062, 0.030, 0.060, "BaseTrim", 0.004),
    ], facing=-1, rails="LR")

    # ---- composite sill with console corbels ----
    objs.append(k.box("CWinSillNosing", (0.0, -0.115, 1.050), (2.96, 0.370, 0.086), "BaseTrim", bevel=0.009, seg=2))
    objs.append(k.box("CWinSillBedMold", (0.0, -0.065, 0.990), (2.90, 0.230, 0.046), "BaseTrim", bevel=0.005, seg=1))
    AD.joint_reveal(k, objs, "CWinSillDrip", (-1.40, -0.301, 1.022), (1.40, -0.301, 1.022), width=0.014, depth=0.008, mat="Black")
    for sx, tag in ((-1.18, "L"), (1.18, "R")):
        AD.corbel(k, objs, f"ClinicSillCorbel{tag}", sx, 0.0, 0.875, w=0.140, h=0.185, depth=0.225, mat="BaseTrim", facing=-1)

    # ---- projecting concrete window hood + cove + brackets + drop keystone ----
    objs.append(k.box("CWinHoodSlab", (0.0, -0.215, 2.865), (3.02, 0.560, 0.096), "BaseTrim", bevel=0.009, seg=2))
    objs.append(k.box("CWinHoodCove", (0.0, -0.060, 2.940), (2.96, 0.190, 0.062), "BaseTrim", bevel=0.006, seg=1))
    AD.joint_reveal(k, objs, "CWinHoodDrip", (-1.48, -0.500, 2.822), (1.48, -0.500, 2.822), width=0.014, depth=0.008, mat="Black")
    for sx, tag in ((-1.24, "L"), (1.24, "R")):
        objs.append(k.box(f"ClinicHoodBracket{tag}", (sx, -0.145, 2.735), (0.062, 0.300, 0.165), "BaseTrim", bevel=0.005, seg=1))
        objs.append(k.cyl(f"ClinicHoodBracketVolute{tag}", (sx - 0.026, -0.262, 2.690), (sx + 0.026, -0.262, 2.690), 0.036, "BaseTrim", seg=12))
        AD.screw(k, objs, f"ClinicHoodBracketScr{tag}", (sx, -0.302, 2.760), (0, -1, 0), mat="Steel", r=0.006, h=0.0022, seg=8)
    objs.append(k.box("CWinKeystone", (0.0, -0.092, 2.790), (0.150, 0.105, 0.230), "BaseTrim", bevel=0.009, seg=2))
    objs.append(k.box("CWinKeystoneBase", (0.0, -0.088, 2.684), (0.128, 0.096, 0.030), "BaseTrim", bevel=0.005, seg=1))

    # ---- belt course + spandrel panels, control joints, hairline cracks & vent ----
    objs.append(k.box("ClinicBeltCourse", (0.0, -0.028, 3.075), (4.0, 0.070, 0.095), "BaseTrim", bevel=0.005, seg=1))
    for jx in (-1.35, -0.68, 0.68, 1.35):
        AD.joint_reveal(k, objs, f"ClinicBeltJoint_{jx:+.2f}", (jx, -0.064, 3.032), (jx, -0.064, 3.118), width=0.009, depth=0.005, mat="Black")
    AD.rect_ring(k, objs, "ClinicLowPanel", 0.0, -0.018, 0.435, 2.38, 0.57, 0.050, 0.034, "BaseTrim", bevel=0.005, seg=1)
    AD.rect_ring(k, objs, "ClinicLowPanelInner", 0.0, -0.012, 0.435, 2.22, 0.42, 0.022, 0.024, "BaseTrim", bevel=0.003, seg=1)
    AD.rect_ring(k, objs, "ClinicHighPanelA", -0.52, -0.015, 3.330, 1.30, 0.300, 0.042, 0.030, "BaseTrim", bevel=0.005, seg=1)
    for jx in (-0.84, 0.84):
        AD.joint_reveal(k, objs, f"ClinicLowJoint_{jx:.2f}", (jx, 0.0, 0.236), (jx, 0.0, 0.634), width=0.006, depth=0.004, mat="Black")
    for jx, z0, z1 in ((-1.44, 3.16, 3.50), (0.42, 3.16, 3.50)):
        AD.joint_reveal(k, objs, f"ClinicHighJoint_{jx:+.2f}", (jx, 0.0, z0), (jx, 0.0, z1), width=0.006, depth=0.004, mat="Black")
    for cname, pts in (
        ("ClinicCrackA", [(-1.47, 0.0, 0.24), (-1.50, 0.0, 0.40), (-1.46, 0.0, 0.56)]),
        ("ClinicCrackB", [(0.30, 0.0, 3.19), (0.33, 0.0, 3.33), (0.29, 0.0, 3.47)]),
    ):
        for si in range(len(pts) - 1):
            AD.joint_reveal(k, objs, f"{cname}_{si}", pts[si], pts[si + 1], width=0.0045, depth=0.004, mat="Black")
    AD.louver_vent(k, objs, "ClinicWallVent", (0.88, -0.025, 3.330), 0.36, 0.24, 5, "Frame", "MetalOld",
                   back_mat="Black", bar_w=0.026, depth=0.055, blade_tilt=math.radians(28.0))

    # ---- rainwater downpipe on west pier ----
    AD.downpipe(k, objs, "ClinicDownpipe", -1.60, -0.082, 0.06, 3.52, r=0.046, mat="Frame", clip_mat="Steel",
                bracket_every=0.82, wall_y=0.0)

    # ---- detailed 2002 split-AC condenser on east pier ----
    objs.append(k.box("AC_Box", (1.42, -0.170, 0.575), (0.780, 0.300, 0.500), "MetalOld", bevel=0.010, seg=2))
    objs.append(k.box("AC_TopRim", (1.42, -0.170, 0.836), (0.800, 0.320, 0.022), "MetalOld", bevel=0.005, seg=1))
    AD.fan_guard(k, objs, "AC_FanGuard", (1.235, -0.322, 0.575), (0, -1, 0), 0.180, mat="Steel", dark_mat="Black",
                 rings=3, spokes=8, ring_r=0.0075, hub_r=0.046)
    objs.append(k.box("AC_Divider", (1.465, -0.326, 0.575), (0.024, 0.014, 0.455), "MetalOld", bevel=0.003, seg=1))
    # right-hand louvre chevrons on condenser side panel
    for i in range(6):
        lz = 0.410 + i * 0.060
        objs.append(k.box(f"AC_SideLouver_{i}", (1.625, -0.324, lz), (0.250, 0.016, 0.026), "MetalOld",
                          bevel=0.002, seg=1, rot=(0.0, 0.0, math.radians(-22.0))))
    AD.label_plate(k, objs, "AC_RatingPlate", (1.625, -0.321, 0.778), (0.150, 0.058), mat="PlasticIvory", thickness=0.002,
                   rivets=True, rivet_mat="Steel")
    # rubber vibration feet + L wall brackets with bolts
    for bx in (1.12, 1.72):
        objs.append(k.box(f"AC_BracketArm_{bx:.2f}", (bx, -0.165, 0.292), (0.042, 0.340, 0.042), "Frame", bevel=0.004, seg=1))
        objs.append(k.box(f"AC_BracketWall_{bx:.2f}", (bx, -0.016, 0.240), (0.090, 0.032, 0.190), "Frame", bevel=0.004, seg=1))
        objs.append(k.cyl(f"AC_VibFoot_{bx:.2f}", (bx, -0.235, 0.312), (bx, -0.235, 0.327), 0.020, "Rubber", seg=10))
        for sz in (-1, 1):
            AD.screw(k, objs, f"AC_BracketScr_{bx:.2f}_{sz:+d}", (bx, -0.032, 0.240 + sz * 0.060), (0, -1, 0),
                     mat="Steel", r=0.0055, h=0.0022, seg=8)
    # refrigerant line set (insulated rubber + copper pair) into wall grommet
    objs.append(k.pipe("AC_LineSetInsul", [(1.50, -0.300, 0.80), (1.50, -0.300, 0.96), (1.52, -0.160, 1.07),
                                           (1.52, -0.070, 1.24), (1.52, -0.010, 1.275)], 0.013, "Rubber", res=4))
    objs.append(k.pipe("AC_LineSetCopper", [(1.47, -0.300, 0.80), (1.47, -0.300, 0.94), (1.485, -0.160, 1.05),
                                            (1.49, -0.070, 1.20), (1.495, -0.010, 1.248)], 0.006, "Brass", res=3))
    # grommet wall penetration collar
    objs.append(k.cyl("AC_Grommet", (1.51, -0.048, 1.263), (1.51, -0.002, 1.263), 0.030, "Rubber", seg=12))
    # condensate drain hose curving to the ground
    objs.append(k.pipe("AC_DrainHose", [(1.26, -0.300, 0.33), (1.26, -0.320, 0.22), (1.32, -0.350, 0.12),
                                        (1.42, -0.385, 0.06), (1.50, -0.420, 0.03)], 0.009, "Rubber", res=3))
    # weatherproof isolator switch box + conduit up to belt course
    AD.junction_box(k, objs, "AC_IsolatorBox", (1.80, -0.040, 1.42), (0.110, 0.080, 0.160), mat="Frame", screws=True, screw_mat="Steel")
    objs.append(k.box("AC_IsolatorLever", (1.80, -0.098, 1.42), (0.030, 0.014, 0.062), "RedPaint", bevel=0.003, seg=1))
    AD.conduit_run(k, objs, "AC_IsolatorConduit", [(1.80, -0.016, 1.50), (1.80, -0.016, 3.03)],
                   0.013, mat="MetalOld", clip_mat="Steel", clip_every=0.36)

    # ---- casement hinges & stays (seated on frame stile faces at y=0.030) ----
    for s in (-1, 1):
        for hz in (1.48, 2.10):
            AD.hinge(k, objs, f"ClinicHinge_{s:+d}_{hz:.2f}", (s * 1.285, 0.028, hz), axis="Z", length=0.095,
                     leaf_dir=(-s, 0, 0), knuckle_r=0.009, leaf_w=0.040, leaf_t=0.0035, mat="Steel", pin_mat="Brass", knuckles=3)
    for lx in (-0.44, 0.44):
        objs.append(k.box(f"ClinicStayPlate_{lx:+.2f}", (lx, 0.019, 1.70), (0.028, 0.022, 0.085), "Brass", bevel=0.004, seg=1))
        objs.append(k.cyl(f"ClinicStayKnob_{lx:+.2f}", (lx, 0.008, 1.72), (lx, -0.020, 1.72), 0.013, "Brass", seg=12, bevel=0.003))

    # Interior hospital dado strip
    objs.append(C.make_box("ClinicIntDado", (0.0, 0.27, 0.52), (3.96, 0.04, 1.04), "DadoR", bevel=0.0, uv_scale=2.2))
    return objs


def build_ward_balcony_bay_glazed():
    """4x4m 2001-2004 K-C inpatient ward balcony bay with REAL transparent Glass panes.

    AAA construction detail (2026-12): downstand soffit beams + support corbels, slab edge fascia
    with drip reveal and rainwater scupper, upgraded balustrade (moulded timber handrail, shoe rail,
    post collars, forged scroll rings, stanchion caps), fully dressed balcony door (architrave,
    threshold, moulded lower panel, louvre vent, lever handle, hinges) and sliding window (casing,
    twin sash frames, mosquito screen, latch, drip cap, hinges), split-AC condenser on the balcony
    with wire fan guard / line set / drain, stainless ceiling drying rod with brackets, floor drain
    grate, downpipe and soffit conduit + bulkhead lamp holder."""
    k = AD.Kit("common")
    objs = []
    # ---- primary volumes ----
    objs.append(C.make_box("BalconySlab", (0.0, -0.58, 0.10), (4.02, 1.48, 0.20), "BaseTrim", bevel=0.010, segments=1, uv_scale=1.8))
    objs.append(C.make_box("BalconySoffit", (0.0, -0.58, 3.88), (4.02, 1.48, 0.24), "BaseTrim", bevel=0.010, segments=1, uv_scale=1.8))
    objs.append(C.make_box("BalconyDwarfWall", (0.0, -1.24, 0.40), (4.00, 0.14, 0.44), "CampusStuccoR", bevel=0.006, segments=1, uv_scale=1.8))
    objs.append(C.make_box("BalconyCap", (0.0, -1.24, 0.64), (4.02, 0.18, 0.06), "BaseTrim", bevel=0.004, segments=1))
    objs.append(C.make_box("BalconyTopRail", (0.0, -1.24, 1.08), (4.00, 0.05, 0.045), "MetalOld", bevel=0.0))
    objs.append(C.make_box("BalconyMidRail", (0.0, -1.24, 0.86), (4.00, 0.035, 0.03), "MetalOld", bevel=0.0))
    for i in range(9):
        px = -1.80 + i * 0.45
        objs.append(C.make_cylinder(f"BalPost_{i}", (px, -1.24, 0.66), (px, -1.24, 1.08), 0.012, "MetalOld", segments=6))
    objs.append(C.make_box("BalCol", (-1.90, -1.20, 2.00), (0.24, 0.26, 3.88), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=1.8))
    objs.append(C.make_box("BalPrivacyFin", (-1.90, -0.58, 2.00), (0.12, 1.24, 3.76), "BaseTrim", bevel=0.006, segments=1, uv_scale=1.8))

    objs.append(C.make_box("InnerSpandrel", (0.62, 0.14, 0.56), (2.76, 0.24, 1.12), "CampusStuccoR", bevel=0.006, segments=1, uv_scale=2.0))
    objs.append(C.make_box("InnerHeader", (0.0, 0.14, 3.24), (4.00, 0.24, 1.16), "CampusStuccoR", bevel=0.006, segments=1, uv_scale=2.0))
    objs.append(C.make_box("InnerPierL", (-1.82, 0.14, 1.50), (0.36, 0.24, 2.76), "CampusStuccoR", bevel=0.006, segments=1))
    objs.append(C.make_box("InnerPierM", (-0.54, 0.14, 1.50), (0.32, 0.24, 2.76), "CampusStuccoR", bevel=0.006, segments=1))
    objs.append(C.make_box("InnerPierR", (1.82, 0.14, 1.50), (0.36, 0.24, 2.76), "CampusStuccoR", bevel=0.006, segments=1))

    # ---- downstand soffit beams + support corbels ----
    for bx in (-1.58, 0.10, 1.62):
        objs.append(k.box(f"BalSoffitBeam_{bx:+.2f}", (bx, -0.55, 3.715), (0.160, 1.32, 0.105), "BaseTrim", bevel=0.007, seg=1))
        AD.corbel(k, objs, f"BalBeamCorbel_{bx:+.2f}", bx, 0.020, 3.700, w=0.125, h=0.190, depth=0.230, mat="BaseTrim", facing=-1)

    # ---- slab edge fascia, drip reveal and scupper ----
    objs.append(k.box("BalSlabFascia", (0.0, -1.326, 0.118), (4.03, 0.030, 0.115), "BaseTrim", bevel=0.005, seg=1))
    AD.joint_reveal(k, objs, "BalSlabDrip", (-2.01, -1.322, 0.050), (2.01, -1.322, 0.050), width=0.012, depth=0.008, mat="Black")
    objs.append(k.box("BalScupperFrame", (1.52, -1.338, 0.135), (0.200, 0.034, 0.130), "MetalOld", bevel=0.006, seg=1))
    objs.append(k.box("BalScupperHole", (1.52, -1.356, 0.118), (0.140, 0.010, 0.072), "Black", bevel=0.0, seg=1))
    objs.append(k.pipe("BalScupperSpout", [(1.52, -1.33, 0.125), (1.52, -1.40, 0.105), (1.52, -1.41, 0.035)], 0.032, "MetalOld", res=3))

    # ---- upgraded balustrade: moulded handrail, shoe rail, post collars, newel posts, forged scroll rings ----
    objs.append(k.box("BalHandrailCap", (0.0, -1.24, 1.118), (4.02, 0.074, 0.040), "Frame", bevel=0.010, seg=2))
    AD.molding_run(k, objs, "BalHandrailOgee", -2.0, 2.0, -1.275, 1.086,
                   [(0.0, -0.014), (0.022, -0.010), (0.030, 0.006), (0.0, 0.012)], "Frame")
    objs.append(k.box("BalShoeRail", (0.0, -1.24, 0.686), (4.00, 0.062, 0.030), "MetalOld", bevel=0.004, seg=1))
    for i in range(9):
        px = -1.80 + i * 0.45
        is_newel = i in (0, 8)
        cr = 0.022 if is_newel else 0.018
        objs.append(k.cyl(f"BalPostCollarLo_{i}", (px, -1.24, 0.696), (px, -1.24, 0.734), cr, "MetalOld", seg=10))
        objs.append(k.cyl(f"BalPostCollarHi_{i}", (px, -1.24, 1.030), (px, -1.24, 1.068), cr, "MetalOld", seg=10))
        if is_newel:
            objs.append(k.box(f"BalNewelPost_{i}", (px, -1.24, 0.870), (0.056, 0.056, 0.430), "MetalOld", bevel=0.006, seg=1))
            objs.append(k.box(f"BalNewelCap_{i}", (px, -1.24, 1.150), (0.076, 0.076, 0.026), "MetalOld", bevel=0.006, seg=1))
    for rx in (-1.575, -1.125, -0.675, -0.225, 0.225, 0.675, 1.125, 1.575):
        AD._annulus(k, objs, f"BalScrollRing_{rx:+.3f}", (rx, -1.242, 0.872), (0, -1, 0), 0.102, 0.078, 0.014, "MetalOld", seg=18)

    # ---- balcony door: hollow frame fitted to wall opening (x -1.64..-0.76, z 0.20..2.66) ----
    objs.append(k.box("BalDoorJambL", (-1.61, 0.10, 1.43), (0.06, 0.16, 2.46), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorJambR", (-0.79, 0.10, 1.43), (0.06, 0.16, 2.46), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorHead", (-1.20, 0.10, 2.63), (0.88, 0.16, 0.06), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorThreshold", (-1.20, 0.02, 0.225), (0.90, 0.24, 0.05), "BaseTrim", bevel=0.006, seg=1))
    # door leaf (recessed toward interior; front face y=0.0825), x -1.58..-0.82
    objs.append(k.box("BalDoorStileL", (-1.5425, 0.105, 1.425), (0.075, 0.045, 2.350), "WoodDoor", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorStileR", (-0.8575, 0.105, 1.425), (0.075, 0.045, 2.350), "WoodDoor", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorRailBot", (-1.20, 0.105, 0.305), (0.610, 0.045, 0.110), "WoodDoor", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorRailLock", (-1.20, 0.105, 1.040), (0.610, 0.045, 0.110), "WoodDoor", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorRailTop", (-1.20, 0.105, 2.4925), (0.610, 0.045, 0.215), "WoodDoor", bevel=0.005, seg=1))
    objs.append(k.box("BalDoorPanel", (-1.20, 0.108, 0.6725), (0.610, 0.028, 0.625), "WoodDoor", bevel=0.004, seg=1))
    objs.append(k.box("BalDoorGlass", (-1.20, 0.108, 1.740), (0.610, 0.012, 1.290), "Glass", bevel=0.0))
    objs.append(k.box("BalDoorMuntin", (-1.20, 0.105, 1.930), (0.610, 0.035, 0.042), "WoodDoor", bevel=0.004, seg=1))
    AD.rect_ring(k, objs, "BalDoorGlazeBead", -1.20, 0.086, 1.740, 0.730, 1.410, 0.018, 0.016, "WoodDoor", bevel=0.002, seg=1)
    AD.rect_ring(k, objs, "BalDoorPanelMould", -1.20, 0.090, 0.6725, 0.540, 0.585, 0.036, 0.020, "WoodDoor", bevel=0.004, seg=1)
    AD.louver_vent(k, objs, "BalDoorLouvre", (-1.20, 0.082, 0.490), 0.440, 0.150, 4, "WoodDoor", "WoodDoor",
                   back_mat="Black", bar_w=0.022, depth=0.032, blade_tilt=math.radians(28.0), bevel=0.003, screws=False)
    # architrave on wall face (y=0.02), bead moulding; bottom rail omitted so jambs die into threshold
    AD.rect_ring(k, objs, "BalDoorArchitrave", -1.20, -0.010, 1.430, 1.010, 2.590, 0.065, 0.060, "Frame", bevel=0.005, seg=1, rails="TLR")
    AD.rect_ring(k, objs, "BalDoorArchitraveBead", -1.20, -0.032, 1.430, 0.890, 2.470, 0.022, 0.032, "Frame", bevel=0.003, seg=1, rails="TLR")
    AD.lever_handle(k, objs, "BalDoorHandle", (-0.858, 0.080, 1.040), (0, -1, 0), (-1, 0, 0), mat="Brass",
                    esc_h=0.150, esc_w=0.052, lever_len=0.110, rose_r=0.024)
    for hz in (0.52, 2.28):
        AD.hinge(k, objs, f"BalDoorHinge_{hz:.2f}", (-1.582, 0.0805, hz), axis="Z", length=0.105,
                 leaf_dir=(1, 0, 0), knuckle_r=0.011, leaf_w=0.045, leaf_t=0.0045, mat="Brass", pin_mat="Brass", knuckles=3)

    # ---- balcony sliding window fitted to wall opening (x -0.38..1.64, z 1.12..2.66) ----
    # hollow outer frame with real glass at mid-depth, twin sliding sashes + mosquito screen on the balcony face
    objs.append(k.box("BalWinRailTop", (0.63, 0.11, 2.63), (2.02, 0.10, 0.06), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalWinRailBot", (0.63, 0.11, 1.15), (2.02, 0.10, 0.06), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalWinStileL", (-0.35, 0.11, 1.89), (0.06, 0.10, 1.54), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalWinStileR", (1.61, 0.11, 1.89), (0.06, 0.10, 1.54), "Frame", bevel=0.005, seg=1))
    objs.append(k.box("BalWinGlass", (0.63, 0.125, 1.89), (1.96, 0.012, 1.42), "Glass", bevel=0.0))
    AD.rect_ring(k, objs, "BalWinCasing", 0.63, -0.012, 1.89, 2.16, 1.68, 0.070, 0.064, "Frame", bevel=0.006, seg=1)
    AD.rect_ring(k, objs, "BalWinCasingBead", 0.63, -0.030, 1.89, 2.06, 1.58, 0.026, 0.034, "Frame", bevel=0.003, seg=1)
    objs.append(k.box("BalWinDripCap", (0.63, -0.045, 2.760), (2.20, 0.160, 0.050), "BaseTrim", bevel=0.006, seg=1))
    AD.joint_reveal(k, objs, "BalWinDripReveal", (-0.47, -0.126, 2.745), (1.73, -0.126, 2.745), width=0.012, depth=0.007, mat="Black")
    # two overlapping sliding sashes inside frame depth, in front of glass (y 0.085..0.115)
    for sx in (0.19, 1.07):
        AD.rect_ring(k, objs, f"BalWinSash_{sx:.2f}", sx, 0.100, 1.89, 0.90, 1.42, 0.038, 0.030, "Frame", bevel=0.004, seg=1)
        AD.rect_ring(k, objs, f"BalWinSashInner_{sx:.2f}", sx, 0.086, 1.89, 0.80, 1.32, 0.016, 0.016, "Frame", bevel=0.002, seg=1)
    objs.append(k.box("BalWinSlidingTrack", (0.63, 0.092, 2.590), (1.94, 0.028, 0.020), "Frame", bevel=0.003, seg=1))
    objs.append(k.box("BalWinSillTrack", (0.63, 0.092, 1.190), (1.94, 0.030, 0.022), "BaseTrim", bevel=0.003, seg=1))
    objs.append(k.box("BalWinLatchPlate", (0.63, 0.076, 1.89), (0.036, 0.020, 0.105), "Brass", bevel=0.004, seg=1))
    objs.append(k.cyl("BalWinLatchKnob", (0.63, 0.066, 1.91), (0.63, 0.036, 1.91), 0.015, "Brass", seg=12, bevel=0.003))
    # mosquito screen frame within reveal (outer bars tuck behind casing) + fine mesh grid
    AD.rect_ring(k, objs, "BalWinScreenFrame", 0.63, -0.004, 1.89, 2.06, 1.58, 0.034, 0.024, "MetalOld", bevel=0.004, seg=1)
    for i in range(7):
        mz = 1.134 + (i + 1) * 1.512 / 8.0
        objs.append(k.box(f"BalWinScreenMeshH_{i}", (0.63, -0.004, mz), (1.990, 0.004, 0.005), "MetalOld", bevel=0.0, seg=1))
    for i in range(9):
        mx = -0.366 + (i + 1) * 1.992 / 10.0
        objs.append(k.box(f"BalWinScreenMeshV_{i}", (mx, -0.004, 1.89), (0.005, 0.004, 1.510), "MetalOld", bevel=0.0, seg=1))
    for hz in (1.42, 2.36):
        AD.hinge(k, objs, f"BalWinHinge_{hz:.2f}", (-0.378, -0.0245, hz), axis="Z", length=0.085,
                 leaf_dir=(1, 0, 0), knuckle_r=0.0085, leaf_w=0.032, leaf_t=0.003, mat="Steel", pin_mat="Brass", knuckles=3)

    # ---- split-AC outdoor unit on balcony ----
    objs.append(k.box("BalAC_Body", (1.28, -0.440, 0.455), (0.700, 0.270, 0.470), "MetalOld", bevel=0.010, seg=2))
    objs.append(k.box("BalAC_TopRim", (1.28, -0.440, 0.694), (0.720, 0.290, 0.020), "MetalOld", bevel=0.005, seg=1))
    for fx in (1.02, 1.54):
        objs.append(k.box(f"BalAC_Foot{fx:.2f}", (fx, -0.440, 0.226), (0.085, 0.310, 0.040), "Rubber", bevel=0.005, seg=1))
        objs.append(k.box(f"BalAC_Mount{fx:.2f}", (fx, -0.440, 0.208), (0.120, 0.360, 0.022), "Frame", bevel=0.004, seg=1))
    AD.fan_guard(k, objs, "BalAC_FanGuard", (1.16, -0.578, 0.455), (0, -1, 0), 0.150, mat="Steel", dark_mat="Black",
                 rings=3, spokes=7, ring_r=0.0065, hub_r=0.038)
    for i in range(5):
        objs.append(k.box(f"BalAC_SideLouver_{i}", (1.28, -0.578, 0.325 + i * 0.052), (0.150, 0.014, 0.022), "MetalOld",
                          bevel=0.002, seg=1, rot=(0.0, 0.0, math.radians(-24.0))))
    # insulated line set + copper pair running to wall sleeve, drain hose to floor
    objs.append(k.pipe("BalAC_LineSetInsul", [(1.63, -0.440, 0.62), (1.68, -0.380, 0.86), (1.74, -0.160, 1.06),
                                              (1.74, -0.036, 1.13), (1.74, -0.004, 1.155)], 0.012, "Rubber", res=4))
    objs.append(k.pipe("BalAC_LineSetCopper", [(1.61, -0.450, 0.62), (1.66, -0.390, 0.84), (1.72, -0.170, 1.02),
                                               (1.72, -0.040, 1.10), (1.72, -0.008, 1.135)], 0.006, "Brass", res=3))
    objs.append(k.cyl("BalAC_WallSleeve", (1.74, 0.020, 1.155), (1.74, -0.042, 1.155), 0.030, "Frame", seg=12))
    objs.append(k.pipe("BalAC_DrainHose", [(1.02, -0.500, 0.235), (1.02, -0.540, 0.215), (1.02, -0.620, 0.212),
                                           (1.02, -0.680, 0.214)], 0.008, "Rubber", res=3))

    # ---- stainless ceiling clothes-drying rod with brackets + hooks ----
    objs.append(k.cyl("BalDryingRod", (-0.30, -1.02, 3.36), (1.74, -1.02, 3.36), 0.016, "Steel", seg=12, bevel=0.003))
    for rx in (-0.26, 1.70):
        objs.append(k.box(f"BalRodHanger_{rx:+.2f}", (rx, -1.02, 3.555), (0.030, 0.030, 0.380), "Steel", bevel=0.003, seg=1))
        objs.append(k.box(f"BalRodHangerPlate_{rx:+.2f}", (rx, -1.02, 3.752), (0.100, 0.060, 0.020), "Steel", bevel=0.004, seg=1))
        AD.screw(k, objs, f"BalRodHangerScrA_{rx:+.2f}", (rx - 0.032, -1.02, 3.742), (0, 0, -1), mat="Steel", r=0.005, h=0.002, seg=8)
        AD.screw(k, objs, f"BalRodHangerScrB_{rx:+.2f}", (rx + 0.032, -1.02, 3.742), (0, 0, -1), mat="Steel", r=0.005, h=0.002, seg=8)
        objs.append(k.cyl(f"BalRodHangerClamp_{rx:+.2f}", (rx, -1.02, 3.345), (rx, -1.02, 3.375), 0.026, "Steel", seg=10))
    for hx in (-0.02, 0.42, 0.86, 1.30):
        objs.append(k.pipe(f"BalRodHook_{hx:+.2f}", [(hx, -1.02, 3.36), (hx, -1.02, 3.32), (hx, -1.00, 3.30),
                                                     (hx, -0.98, 3.32), (hx, -0.98, 3.35)], 0.0045, "Steel", res=2))

    # ---- floor drain grate on balcony slab ----
    objs.append(k.box("BalFloorDrainFrame", (-0.62, -0.84, 0.206), (0.230, 0.230, 0.014), "MetalOld", bevel=0.005, seg=1))
    for gi in range(5):
        objs.append(k.box(f"BalFloorDrainBar_{gi}", (-0.62, -0.84 - 0.075 + gi * 0.0375, 0.214), (0.195, 0.016, 0.008),
                          "Black", bevel=0.0, seg=1))

    # ---- downpipe on east wall + wall conduit + bulkhead lamp holder (clear of beams) ----
    AD.downpipe(k, objs, "BalDownpipe", 1.88, -0.045, 0.22, 3.62, r=0.042, mat="Frame", clip_mat="Steel",
                bracket_every=0.80, wall_y=0.02)
    AD.conduit_run(k, objs, "BalSoffitConduit", [(-1.78, 0.003, 3.60), (0.12, 0.003, 3.60), (0.12, 0.003, 3.56)],
                   0.014, mat="MetalOld", clip_mat="Steel", clip_every=0.34)
    objs.append(k.cyl("BalLampHolder", (0.12, 0.003, 3.56), (0.12, 0.003, 3.488), 0.042, "Frame", seg=14))
    objs.append(k.cyl("BalLampBulb", (0.12, 0.003, 3.488), (0.12, 0.003, 3.425), 0.034, "FrostedGlass", seg=14, r2=0.024))

    objs.append(C.make_box("BalTubeHousing", (0.0, -0.62, 3.74), (1.24, 0.12, 0.06), "MetalOld", bevel=0.0))
    objs.append(C.make_cylinder("BalTube", (-0.58, -0.62, 3.69), (0.58, -0.62, 3.69), 0.016, "DeadTube", segments=8))
    return objs


# ======================================================================================
# B. CYCLES PBR HERO ARCHITECTURAL & STRUCTURAL ASSETS (B 2005 <-> R 2012)
# ======================================================================================

def build_kf_industrial_bay():
    """4.0m wide x 4.0m tall K-F Logistics/Boiler/Kitchen industrial bay (replaces solid cube!)."""
    objs = []
    # Lower 1.1m exposed red brick plinth + concrete water table ledge
    objs.append(H.box("KF_BrickPlinth", (0.0, 0.14, 0.55), (4.00, 0.28, 1.10), "ext_brick_1987", bevel=0.008))
    objs.append(H.box("KF_WaterTable", (0.0, 0.02, 1.13), (4.04, 0.36, 0.08), "ext_concrete_washed", bevel=0.008))
    # Middle ochre-limewash industrial wall (z=1.16..2.74)
    objs.append(H.box("KF_MidWall", (0.0, 0.14, 1.95), (4.00, 0.26, 1.58), "ext_ochre_stucco", bevel=0.006))
    # Side structural concrete piers + top RC tie-beam
    for sx in (-1.88, 1.88):
        objs.append(H.box(f"KF_Col_{sx:+.2f}", (sx, 0.06, 2.00), (0.28, 0.38, 4.00), "ext_concrete_washed", bevel=0.010))
    objs.append(H.box("KF_TopBeam", (0.0, 0.04, 3.82), (4.04, 0.42, 0.36), "ext_concrete_washed", bevel=0.010))
    # High clerestory ventilation louver band (z=2.76..3.64) — authentic Vietnamese boiler/laundry/kitchen block!
    objs.append(H.box("KF_LouverSill", (0.0, 0.02, 2.75), (3.56, 0.34, 0.08), "ext_concrete_washed", bevel=0.006))
    objs.append(H.box("KF_LouverHood", (0.0, -0.18, 3.60), (3.62, 0.46, 0.08), "ext_concrete_washed", bevel=0.008))
    for mx in (-1.68, -0.56, 0.56, 1.68):
        objs.append(H.box(f"KF_LouverMul_{mx:+.2f}", (mx, 0.09, 3.18), (0.055, 0.12, 0.82), "ext_iron_wrought", bevel=0.003))
    for k in range(5):
        lz = 2.86 + k * 0.155
        objs.append(H.box(f"KF_LouverBlade_{k}", (0.0, 0.08, lz), (3.34, 0.14, 0.022), "ext_galv_zinc", bevel=0.002, rot=(math.radians(34), 0, 0)))
    # Exterior vertical galvanized conduit + switch box
    objs.append(H.cyl("KF_Conduit", (-1.58, -0.02, 0.10), (-1.58, -0.02, 3.65), 0.018, "ext_galv_zinc", seg=8))
    objs.append(H.box("KF_SwitchBox", (-1.58, -0.05, 1.48), (0.16, 0.09, 0.22), "ind_olive_machinery", bevel=0.005))
    return objs


def build_kf_roller_shutter():
    """3.6m wide x 3.5m tall K-F service bay ribbed steel roller shutter (cửa cuốn) + masonry jambs."""
    objs = []
    # Flanking concrete frame & protective concrete bumper bollards
    for sx in (-1.66, 1.66):
        objs.append(H.box(f"ShutJamb_{sx:+.2f}", (sx, 0.12, 1.75), (0.28, 0.36, 3.50), "ext_concrete_washed", bevel=0.010))
        objs.append(H.box(f"ShutTrack_{sx:+.2f}", (sx * 0.90, 0.02, 1.48), (0.075, 0.09, 2.94), "ext_iron_wrought", bevel=0.004))
        objs.append(H.cyl(f"ShutBollard_{sx:+.2f}", (sx * 0.98, -0.26, 0.0), (sx * 0.98, -0.26, 0.72), 0.065, "hazard_stripes", seg=12))
    # Overhead steel shutter drum housing box + rain hood
    objs.append(H.box("ShutDrumBox", (0.0, -0.06, 3.16), (3.32, 0.34, 0.42), "b1_corroded_steel", bevel=0.008))
    objs.append(H.box("ShutHood", (0.0, -0.24, 3.44), (3.76, 0.62, 0.10), "ext_concrete_washed", bevel=0.008))
    # Ribbed corrugated shutter curtain (partially down to ground, bottom locking bar & floor padlock hasp)
    objs.append(H.box("ShutCurtain", (0.0, 0.05, 1.48), (2.96, 0.045, 2.92), "shutter_corrugated", bevel=0.004))
    objs.append(H.box("ShutBottomBar", (0.0, 0.04, 0.055), (2.98, 0.075, 0.11), "b1_corroded_steel", bevel=0.005))
    for hx in (-0.82, 0.82):
        objs.append(H.box(f"ShutHandle_{hx:+.2f}", (hx, -0.01, 0.56), (0.18, 0.05, 0.04), "ext_iron_wrought", bevel=0.003))
    return objs


def build_kf_brick_chimney():
    """12.2m tall tapered 1987 Vietnamese hospital coal/oil boiler brick smokestack (ống khói lò hơi)."""
    objs = []
    # Square concrete foundation plinth & red-brick flue base (z=0..3.2m)
    objs.append(H.box("ChimneyFoot", (0.0, 0.0, 0.30), (2.15, 2.15, 0.60), "ext_concrete_washed", bevel=0.018))
    objs.append(H.box("ChimneyBase", (0.0, 0.0, 1.85), (1.76, 1.76, 2.55), "b1_soot_brick", bevel=0.014))
    objs.append(H.box("ChimneyBaseCap", (0.0, 0.0, 3.18), (1.92, 1.92, 0.18), "ext_concrete_washed", bevel=0.012))
    # Cleanout iron ash door at base
    objs.append(H.box("AshDoorFrame", (0.0, -0.89, 1.15), (0.64, 0.08, 0.84), "b1_corroded_steel", bevel=0.006))
    objs.append(H.box("AshDoorLeaf", (0.0, -0.92, 1.15), (0.52, 0.05, 0.72), "ext_iron_wrought", bevel=0.005))
    # Tapered octagonal/round brick shaft (z=3.2..11.8m)
    objs.append(H.cyl("ChimneyShaft", (0.0, 0.0, 3.22), (0.0, 0.0, 11.75), 0.78, "b1_soot_brick", seg=12, r2=0.46))
    # Flared brick crown + concrete coping + soot-darkened steel flue collar
    objs.append(H.cyl("ChimneyCrown", (0.0, 0.0, 11.65), (0.0, 0.0, 12.05), 0.48, "ext_concrete_washed", seg=12, r2=0.58))
    objs.append(H.cyl("ChimneyFlueTop", (0.0, 0.0, 12.02), (0.0, 0.0, 12.22), 0.38, "b1_corroded_steel", seg=12, r2=0.38))
    # 5 riveted wrought-iron structural tension bands around shaft
    for h_z in (4.5, 6.2, 7.9, 9.6, 11.1):
        t = (h_z - 3.22) / (11.75 - 3.22)
        rad = 0.78 + (0.46 - 0.78) * t + 0.025
        objs.append(H.cyl(f"IronBand_{h_z:.1f}", (0.0, 0.0, h_z - 0.055), (0.0, 0.0, h_z + 0.055), rad, "ext_iron_wrought", seg=12))
    # Vertical steel inspection ladder rungs on north face (+Y)
    for lx in (-0.18, 0.18):
        objs.append(H.cyl(f"LadRail_{lx:+.2f}", (lx, 0.88, 0.60), (lx, 0.56, 11.40), 0.018, "ext_iron_wrought", seg=6))
    for i in range(28):
        rz = 0.90 + i * 0.38
        t = max(0.0, (rz - 0.60) / (11.40 - 0.60))
        ry = 0.88 + (0.56 - 0.88) * t
        objs.append(H.cyl(f"LadRung_{i}", (-0.18, ry, rz), (0.18, ry, rz), 0.012, "ext_iron_wrought", seg=6))
    return objs


def build_ambulance_arch_gate():
    """7.0m wide x 4.2m tall K-D Emergency Gate G3 (Cổng Cấp cứu 115) with masonry piers,
    overhead crimson-accent lintel, boom barrier pedestal, red-white striped arm & beacon."""
    objs = []
    pass_objs = []
    for sx in (-3.25, 3.25):
        objs.append(H.box(f"G3Foot_{sx:+.2f}", (sx, 0.0, 0.35), (0.86, 0.86, 0.70), "ext_brick_1987", bevel=0.012))
        objs.append(H.box(f"G3Pier_{sx:+.2f}", (sx, 0.0, 2.25), (0.72, 0.72, 3.25), "ext_ochre_stucco", bevel=0.014))
        objs.append(H.box(f"G3Cap_{sx:+.2f}", (sx, 0.0, 3.96), (0.88, 0.88, 0.22), "ext_concrete_washed", bevel=0.012))
        objs.append(H.box(f"G3Stripe_{sx:+.2f}", (sx, -0.37, 1.80), (0.58, 0.03, 0.28), "enamel_red", bevel=0.004))
    # Overhead reinforced concrete portal beam + emergency red fascia trim
    objs.append(H.box("G3Beam", (0.0, 0.0, 3.88), (7.35, 0.66, 0.56), "ext_concrete_washed", bevel=0.014))
    objs.append(H.box("G3RedTrim", (0.0, -0.34, 3.88), (6.50, 0.04, 0.14), "enamel_red", bevel=0.004))
    # Emergency rotary warning beacon on west pier cap
    objs.append(H.cyl("G3BeaconBase", (-3.25, 0.0, 4.06), (-3.25, 0.0, 4.18), 0.11, "ext_iron_wrought", seg=12))
    pass_objs.append(H.cyl("G3BeaconDome", (-3.25, 0.0, 4.18), (-3.25, 0.0, 4.38), 0.095, "CrimsonGlow", seg=12, r2=0.065))
    # Boom barrier motor cabinet on east side + raised/angled red-white striped barrier arm (clear of drive!)
    objs.append(H.box("BoomPedestal", (2.52, -0.10, 0.56), (0.42, 0.36, 1.12), "enamel_red", bevel=0.010))
    objs.append(H.box("BoomBasePlate", (2.52, -0.10, 0.04), (0.52, 0.46, 0.08), "ext_concrete_washed", bevel=0.006))
    # Raised 58 deg so ambulance lane stays cleanly drivable/walkable!
    objs.append(H.box("BoomArm", (1.30, -0.10, 2.28), (3.85, 0.055, 0.085), "red_white_boom", bevel=0.005, rot=(0, math.radians(-56), 0)))
    return {"Body": objs, "Glow": pass_objs}


def build_service_steel_gate():
    """6.0m wide x 3.0m tall G4 North Service & Morgue Logistics steel lattice double gate."""
    objs = []
    for sx in (-2.95, 2.95):
        objs.append(H.box(f"G4Foot_{sx:+.2f}", (sx, 0.0, 0.30), (0.68, 0.68, 0.60), "ext_brick_1987", bevel=0.010))
        objs.append(H.box(f"G4Pier_{sx:+.2f}", (sx, 0.0, 1.68), (0.56, 0.56, 2.22), "ext_concrete_washed", bevel=0.012))
        objs.append(H.box(f"G4Cap_{sx:+.2f}", (sx, 0.0, 2.86), (0.68, 0.68, 0.16), "ext_concrete_washed", bevel=0.010))
    # Twin heavy painted-steel lattice gate leaves (swung slightly ajar at corners or closed symmetrically)
    for side, cx in (("L", -1.36), ("R", 1.36)):
        objs.append(H.box(f"LeafBot_{side}", (cx, 0.0, 0.36), (2.64, 0.06, 0.52), "b1_corroded_steel", bevel=0.005))
        objs.append(H.box(f"LeafTop_{side}", (cx, 0.0, 2.38), (2.64, 0.06, 0.07), "ext_iron_wrought", bevel=0.004))
        objs.append(H.box(f"LeafMid_{side}", (cx, 0.0, 1.42), (2.64, 0.055, 0.06), "ext_iron_wrought", bevel=0.004))
        for ex in (-1.30, 1.30):
            objs.append(H.box(f"LeafStile_{side}_{ex:+.1f}", (cx + ex, 0.0, 1.24), (0.07, 0.07, 2.36), "ext_iron_wrought", bevel=0.004))
        for k in range(11):
            px = cx - 1.15 + k * 0.23
            objs.append(H.cyl(f"LeafBar_{side}_{k}", (px, 0.0, 0.60), (px, 0.0, 2.52), 0.012, "ext_iron_wrought", seg=6))
    return objs


def build_demolition_fence_seal():
    """6.2m wide x 2.45m tall 2012 R-only corrugated zinc demolition barrier w/ steel frame,
    hazard rail, heavy iron chain & padlock (replaces ugly flat cube DemolitionGateSeal!)."""
    objs = []
    # Vertical steel H-posts + rear diagonal timber kickers
    for px in (-2.95, -1.00, 1.00, 2.95):
        objs.append(H.box(f"Post_{px:+.2f}", (px, 0.04, 1.24), (0.09, 0.09, 2.48), "ext_iron_wrought", bevel=0.005))
        objs.append(H.box(f"Foot_{px:+.2f}", (px, 0.04, 0.06), (0.24, 0.24, 0.12), "ext_concrete_washed", bevel=0.006))
        objs.append(H.box(f"Brace_{px:+.2f}", (px, 0.44, 0.72), (0.07, 0.07, 1.56), "ext_ironwood_wet", bevel=0.004, rot=(math.radians(-30), 0, 0)))
    # Horizontal cross purlins + 3 corrugated zinc fence panels
    for hz in (0.42, 1.32, 2.18):
        objs.append(H.box(f"Purlin_{hz:.2f}", (0.0, 0.05, hz), (6.05, 0.06, 0.075), "ext_ironwood_wet", bevel=0.004))
    for i, cx in enumerate((-2.00, 0.0, 2.00)):
        objs.append(H.box(f"ZincSheet_{i}", (cx, -0.02, 1.24), (1.98, 0.032, 2.30), "zinc_sheet_corrugated", bevel=0.002))
    # Prominent yellow/black demolition hazard warning strip across waist height + steel chain & padlock
    objs.append(H.box("HazardBand", (0.0, -0.05, 1.18), (5.85, 0.024, 0.16), "hazard_stripes", bevel=0.003))
    objs.append(H.pipe("LockChain", [
        (-0.38, -0.06, 1.04), (-0.18, -0.10, 0.96), (0.0, -0.11, 0.93),
        (0.18, -0.10, 0.96), (0.38, -0.06, 1.04),
    ], 0.014, "b1_corroded_steel", res=4))
    objs.append(H.box("PadlockBody", (0.0, -0.115, 0.86), (0.09, 0.045, 0.11), "brass", bevel=0.006))
    return objs


def build_b1_sealed_door_e05b():
    """Cycles PBR hero upgrade for E05b (B1 Khu C 2004 bricked-in rear door, 2.4x2.6m).
    1987 corroded steel jambs, overhead lintel, rusted strap hinges, genuine 3D running-bond
    individual clay bricks (single-brick shader, zero nested mini-brick artifacts!), recessed
    Portland cement mortar bed, irregular perimeter mortar caulk seam, organic feathered
    hand-troweled 2004 cement repair smears, and capillary threshold dampness."""
    objs = []
    # 1. Heavy 1987 cellar concrete doorway surround, lintel & damp threshold sill (preserves exact 2.4x2.6m footprint)
    for sx in (-1.12, 1.12):
        objs.append(H.box(f"DoorConcreteJamb_{sx:+.2f}", (sx, 0.12, 1.30), (0.24, 0.44, 2.60), "e05b_damp_concrete", bevel=0.012))
    objs.append(H.box("DoorLintel", (0.0, 0.10, 2.52), (2.60, 0.48, 0.24), "e05b_damp_concrete", bevel=0.012))
    objs.append(H.box("DoorThreshold", (0.0, 0.04, 0.05), (2.30, 0.50, 0.10), "e05b_damp_concrete", bevel=0.008))

    # 2. Corroded 1987 steel door frame + 6 remnant rusted strap hinges projecting from jambs (E05b recognition landmark!)
    for sx in (-0.96, 0.96):
        objs.append(H.box(f"SteelJamb_{sx:+.2f}", (sx, -0.04, 1.24), (0.09, 0.16, 2.38), "b1_corroded_steel", bevel=0.006))
    objs.append(H.box("SteelHeader", (0.0, -0.04, 2.39), (2.02, 0.16, 0.09), "b1_corroded_steel", bevel=0.006))
    for hz in (0.48, 1.24, 2.02):
        for sx in (-0.90, 0.90):
            objs.append(H.cyl(f"HingePin_{sx:+.1f}_{hz:.2f}", (sx, -0.13, hz - 0.06), (sx, -0.13, hz + 0.06), 0.022, "b1_corroded_steel", seg=10))
            objs.append(H.box(f"HingeStrap_{sx:+.1f}_{hz:.2f}", (sx * 0.86, -0.11, hz), (0.24, 0.03, 0.075), "b1_corroded_steel", bevel=0.004))

    # 3. Recessed rough 2004 cement mortar bed backing (front face at Y = +0.002, inside Y=-0.04 steel frame!)
    objs.append(H.box("BrickMortarCore", (0.0, 0.142, 1.23), (1.88, 0.28, 2.28), "e05b_mortar_bed", bevel=0.004))

    # 4. Irregular hand-packed perimeter mortar caulk seam sealing the 2004 infill tightly to the 1987 steel frame & threshold
    for sx, tag in ((-0.905, "L"), (0.905, "R")):
        for seg_i in range(8):
            sz0 = 0.12 + seg_i * 0.275
            w_jit = 0.044 + 0.014 * math.sin(seg_i * 2.1 + (0.0 if sx < 0 else 1.7))
            y_jit = -0.008 - 0.006 * math.cos(seg_i * 1.9)
            objs.append(H.box(f"PerimeterCaulk_{tag}_{seg_i}", (sx + (0.012 if sx < 0 else -0.012), y_jit, sz0 + 0.135),
                              (w_jit, 0.038, 0.282), "e05b_mortar_bed", bevel=0.005, seg=1))
    objs.append(H.box("PerimeterCaulkTop", (0.0, -0.010, 2.332), (1.84, 0.042, 0.048), "e05b_mortar_bed", bevel=0.006, seg=1))
    objs.append(H.box("PerimeterCaulkBot", (0.0, -0.014, 0.112), (1.86, 0.052, 0.044), "e05b_mortar_bed", bevel=0.006, seg=1))

    # 5. Authentic 3D running-bond individual clay bricks (23 courses x 8 bricks, real 1.4-1.6cm recessed mortar joints!)
    # Each brick uses single-brick `e05b_clay_brick` shader (ZERO nested mini-brick texture!)
    brick_h = 0.080
    course_pitch = 0.0955
    brick_w = 0.214
    col_pitch = 0.229
    x_min, x_max = -0.896, 0.896
    for row in range(23):
        bz = 0.165 + row * course_pitch
        if bz > 2.31:
            break
        row_shift = (col_pitch * 0.5) if (row % 2 == 1) else 0.0
        for col in range(-1, 9):
            bx0 = -0.896 + col * col_pitch - row_shift
            bx1 = bx0 + brick_w
            cx0 = max(bx0, x_min)
            cx1 = min(bx1, x_max)
            w = cx1 - cx0
            if w < 0.045:
                continue
            bx = 0.5 * (cx0 + cx1)
            # Subtle realistic hand-laid irregularity (depth +/-4mm, tiny pitch/roll +/-0.7 deg)
            seed_val = math.sin(row * 19.7 + col * 7.3)
            seed_val2 = math.cos(row * 11.3 - col * 13.1)
            depth_y = -0.006 + seed_val * 0.0045
            tilt_x = seed_val2 * 0.012
            tilt_y = seed_val * 0.010
            objs.append(H.box(
                f"InfillBrick_{row:02d}_{col + 1}",
                (bx, depth_y, bz),
                (w, 0.032, brick_h),
                "e05b_clay_brick",
                bevel=0.0028,
                seg=1,
                rot=(tilt_x, tilt_y, 0.0),
            ))

    # 6. Two organic feathered hand-troweled 2004 cement repair smears pressed OVER the brickwork (NEVER sharp rectangles,
    # NEVER with bricks protruding on top of plaster! Perimeter feathers cleanly behind brick face into mortar joints.)
    def make_trowel_smear(name, cx, cz, rx, rz, phase):
        # Elliptic-disc Cartesian grid (zero pole singularity, zero center pinhole, smooth feathered edge)
        def smear_fn(u, v):
            su = 2.0 * u - 1.0
            sv = 2.0 * v - 1.0
            dx = su * math.sqrt(max(0.0, 1.0 - 0.5 * sv * sv))
            dz = sv * math.sqrt(max(0.0, 1.0 - 0.5 * su * su))
            rad = min(1.0, math.hypot(dx, dz))
            ang = math.atan2(dz, dx)
            # Organic wavy trowel silhouette edge (scaled by rad so center stays C1-smooth)
            wobble = 1.0 + (0.16 * math.sin(ang * 3.0 + phase) + 0.10 * math.cos(ang * 5.0 - phase * 1.4)) * rad
            x = cx + dx * rx * wobble
            z = cz + dz * rz * wobble
            # Smooth dome feathered from proud -0.028m (in front of brick face -0.022m) down to -0.001m tucked into mortar!
            t = max(0.0, 1.0 - rad * rad)
            trowel_ridge = 0.0024 * math.sin((x - cx) * 26.0 + (z - cz) * 18.0 + phase) * t
            y = -0.001 - (0.027 * (t ** 0.72) + trowel_ridge)
            return (x, y, z)
        return H.sculpted_grid(name, 14, 14, smear_fn, "e05b_mortar_bed", thickness=0.006)

    objs.append(make_trowel_smear("MortarSmearUpperL", -0.26, 1.48, 0.34, 0.24, 0.8))
    objs.append(make_trowel_smear("MortarSmearLowerR", 0.32, 0.76, 0.30, 0.21, 2.5))
    objs.append(make_trowel_smear("MortarSmearSeamBase", -0.58, 0.34, 0.24, 0.17, 4.1))

    # 7. Corroded electrical junction conduit cut off at upper right corner
    objs.append(H.pipe("CutConduit", [(1.02, -0.10, 2.48), (1.02, -0.10, 1.92), (0.82, -0.08, 1.84)], 0.018, "b1_corroded_steel", res=4))
    return objs


def build_b1_broken_steps():
    """2.6m wide outdoor concrete cellar stair descending into E05b pit (10 treads, side cheek walls,
    rusted tubular safety handrail, chipped concrete step noses & bottom sump drain grate).
    Height: 3.30m rise over 3.90m run (Y from -3.90 top to 0.0 bottom, Z from 3.30 down to 0.0)."""
    objs = []
    steps = 10
    rise = 3.25 / steps
    run = 3.80 / steps
    for i in range(steps):
        # i=0 is top step (Y=-3.61, Z=2.92..3.25), i=9 is bottom step (Y=-0.19, Z=0..0.325)
        sz = (steps - i) * rise
        cy = -3.80 + (i + 0.5) * run
        objs.append(H.box(f"Step_{i}", (0.0, cy, sz * 0.5), (2.40, run + 0.02, sz), "ext_concrete_washed", bevel=0.012))
        # Subtle anti-slip cast nosing strip
        objs.append(H.box(f"Nose_{i}", (0.0, cy + run * 0.45, sz - 0.015), (2.36, 0.045, 0.032), "b1_corroded_steel", bevel=0.003))
    # Side concrete stair stringer cheek walls
    for sx in (-1.28, 1.28):
        objs.append(H.box(f"CheekBot_{sx:+.2f}", (sx, -1.90, 0.90), (0.18, 4.00, 1.80), "ext_concrete_washed", bevel=0.012))
        # Rusted tubular handrail descending along stairs
        objs.append(H.cyl(f"HandRail_{sx:+.2f}", (sx * 0.92, -3.75, 4.18), (sx * 0.92, -0.10, 1.06), 0.024, "b1_corroded_steel", seg=10))
        for k in range(4):
            t = k / 3.0
            py = -3.60 + t * 3.40
            pz_base = 3.10 * (1.0 - t) + 0.25
            pz_top = 4.05 * (1.0 - t) + 1.12
            objs.append(H.cyl(f"RailPost_{sx:+.2f}_{k}", (sx * 0.92, py, pz_base), (sx * 0.92, py, pz_top), 0.018, "b1_corroded_steel", seg=8))
    # Bottom stormwater trench drain grate flush at Y=+0.22
    objs.append(H.box("DrainFrame", (0.0, 0.24, 0.015), (2.32, 0.34, 0.03), "b1_corroded_steel", bevel=0.004))
    for k in range(11):
        gx = -1.05 + k * 0.21
        objs.append(H.box(f"DrainBar_{k}", (gx, 0.24, 0.028), (0.03, 0.28, 0.014), "ext_iron_wrought", bevel=0.002))
    return objs


def build_upper_corridor_arch():
    """4.0m modular concrete corridor structural frame (overhead drop beam, twin wall pilasters,
    double galvanized ceiling conduits, emergency junction box & PVC corner guard strips).
    Span along X = 3.20m (corridor width), clear height to beam soffit = 2.86m (total 3.30m)."""
    objs = []
    # Overhead reinforced concrete drop beam
    objs.append(H.box("CorrDropBeam", (0.0, 0.0, 3.08), (3.24, 0.34, 0.44), "ext_concrete_washed", bevel=0.010))
    # Twin side structural pilasters (inner span 2.84m, safe for corridor width 2.8-3.4m)
    for sx in (-1.52, 1.52):
        objs.append(H.box(f"CorrPilaster_{sx:+.2f}", (sx, 0.0, 1.55), (0.22, 0.30, 3.10), "ext_concrete_washed", bevel=0.008))
        objs.append(H.box(f"CorrSkirt_{sx:+.2f}", (sx * 0.96, 0.0, 0.08), (0.24, 0.33, 0.16), "ext_terrazzo_fine", bevel=0.005))
        # Hospital wooden/vinyl stretcher bumper guard bracket on pilaster waist
        objs.append(H.box(f"BumperBlock_{sx:+.2f}", (sx * 0.92, 0.0, 0.90), (0.04, 0.34, 0.14), "ext_ironwood_wet", bevel=0.005))
    # Twin ceiling electrical conduits + cast junction box running across soffit
    for cx in (-1.05, 1.05):
        objs.append(H.cyl(f"CeilConduit_{cx:+.2f}", (cx, -1.95, 3.22), (cx, 1.95, 3.22), 0.016, "ext_galv_zinc", seg=8))
    objs.append(H.box("CeilJuncBox", (1.05, -0.24, 3.20), (0.12, 0.12, 0.08), "ext_galv_zinc", bevel=0.004))
    return objs


def build_glazed_security_door():
    """2.40m wide x 2.75m tall iconic LOC11->LOC12 (G06) heavy painted-steel double security door
    with upper wire-glass observation panes, vertical security bars, brass mortise lock & transom."""
    objs = []
    pass_objs = []
    # Outer heavy welded steel jamb frame + overhead glazed transom
    for sx in (-1.16, 1.16):
        objs.append(H.box(f"SecJamb_{sx:+.2f}", (sx, 0.0, 1.375), (0.10, 0.22, 2.75), "b1_corroded_steel", bevel=0.006))
    objs.append(H.box("SecHeader", (0.0, 0.0, 2.71), (2.42, 0.22, 0.09), "b1_corroded_steel", bevel=0.006))
    objs.append(H.box("SecTransomBar", (0.0, 0.0, 2.26), (2.28, 0.18, 0.07), "b1_corroded_steel", bevel=0.005))
    pass_objs.append(H.box("SecTransomGlass", (0.0, 0.0, 2.48), (2.20, 0.016, 0.38), "FrostedGlass", bevel=0.0))
    for tx in (-0.72, 0.0, 0.72):
        objs.append(H.box(f"SecTransomMul_{tx:+.2f}", (tx, 0.0, 2.48), (0.036, 0.06, 0.38), "b1_corroded_steel", bevel=0.003))

    # Twin steel door leaves (each 1.08m wide x 2.20m tall)
    for side, cx in (("L", -0.55), ("R", 0.55)):
        # Lower solid riveted steel panel (z=0.03..1.18) + inox kickplate
        objs.append(H.box(f"LeafLow_{side}", (cx, 0.0, 0.60), (1.06, 0.065, 1.14), "b1_corroded_steel", bevel=0.006))
        objs.append(H.box(f"LeafKick_{side}", (cx, -0.036, 0.16), (0.98, 0.008, 0.24), "inox_brushed", bevel=0.002))
        objs.append(H.box(f"LeafKickB_{side}", (cx, 0.036, 0.16), (0.98, 0.008, 0.24), "inox_brushed", bevel=0.002))
        # Upper glazed stile & rail frame (z=1.18..2.22)
        objs.append(H.box(f"LeafTop_{side}", (cx, 0.0, 2.16), (1.06, 0.065, 0.11), "b1_corroded_steel", bevel=0.005))
        for ex in (-0.48, 0.48):
            objs.append(H.box(f"LeafStile_{side}_{ex:+.2f}", (cx + ex, 0.0, 1.66), (0.10, 0.065, 1.04), "b1_corroded_steel", bevel=0.005))
        # Translucent observation glass + 3 security grille bars so players can glimpse LOC12 beyond!
        pass_objs.append(H.box(f"LeafGlass_{side}", (cx, 0.0, 1.64), (0.86, 0.014, 0.94), "Glass", bevel=0.0))
        for gx in (-0.26, 0.0, 0.26):
            objs.append(H.cyl(f"SecBar_{side}_{gx:+.2f}", (cx + gx, 0.0, 1.18), (cx + gx, 0.0, 2.12), 0.009, "ext_iron_wrought", seg=6))
        # Heavy brushed brass/steel pull handles + mortise lock plate on both faces
        hx = cx + (0.40 if side == "L" else -0.40)
        for fy in (-1.0, 1.0):
            objs.append(H.pipe(f"Pull_{side}_{fy:+.0f}", [
                (hx, fy * 0.036, 1.14), (hx, fy * 0.095, 1.12),
                (hx, fy * 0.095, 0.88), (hx, fy * 0.036, 0.86),
            ], 0.012, "brass", res=4))
            objs.append(H.box(f"LockPlate_{side}_{fy:+.0f}", (hx, fy * 0.035, 1.00), (0.06, 0.008, 0.24), "brass", bevel=0.002))
    # Hazard warning stripe on lower rail
    objs.append(H.box("SecHazardL", (-0.55, -0.036, 1.10), (0.94, 0.008, 0.085), "hazard_stripes", bevel=0.002))
    objs.append(H.box("SecHazardR", (0.55, -0.036, 1.10), (0.94, 0.008, 0.085), "hazard_stripes", bevel=0.002))
    return {"Body": objs, "Glass": pass_objs}


def build_director_door():
    """1.20m wide x 2.55m tall LOC08 (G05) varnished Vietnamese ironwood panelled executive door."""
    objs = []
    pass_objs = []
    for sx in (-0.57, 0.57):
        objs.append(H.box(f"DirJamb_{sx:+.2f}", (sx, 0.0, 1.275), (0.07, 0.20, 2.55), "ext_ironwood_wet", bevel=0.006))
    objs.append(H.box("DirHead", (0.0, 0.0, 2.51), (1.22, 0.20, 0.08), "ext_ironwood_wet", bevel=0.006))
    objs.append(H.box("DirTransomBar", (0.0, 0.0, 2.14), (1.10, 0.16, 0.06), "ext_ironwood_wet", bevel=0.005))
    pass_objs.append(H.box("DirTransomGlass", (0.0, 0.0, 2.32), (1.06, 0.014, 0.30), "FrostedGlass", bevel=0.0))
    # Panelled hardwood door leaf (1.04m x 2.10m) with 4 recessed molding cassettes
    objs.append(H.box("DirLeafCore", (0.0, 0.0, 1.06), (1.04, 0.052, 2.10), "ext_ironwood_wet", bevel=0.005))
    for fy in (-0.028, 0.028):
        for cz, ch in ((0.52, 0.66), (1.46, 0.88)):
            for cx in (-0.24, 0.24):
                objs.append(H.box(f"DirPanel_{fy:+.2f}_{cz:.2f}_{cx:+.2f}", (cx, fy, cz), (0.34, 0.016, ch), "wood", bevel=0.006))
        # Brass lever handle & keyhole escutcheon
        objs.append(H.box(f"Escutcheon_{fy:+.2f}", (0.40, fy * 1.15, 0.98), (0.05, 0.01, 0.18), "brass", bevel=0.002))
        objs.append(H.cyl(f"Lever_{fy:+.2f}", (0.40, fy * 2.2, 1.02), (0.28, fy * 2.2, 1.02), 0.012, "brass", seg=8))
    # Small brass room nameplate ('PHÒNG GIÁM ĐỐC') centered at eye height
    objs.append(H.box("DirPlaque", (0.0, -0.032, 1.56), (0.32, 0.010, 0.095), "brass", bevel=0.003))
    return {"Body": objs, "Glass": pass_objs}


def build_stair_balustrade():
    """2.0m modular 1987 Vietnamese hospital stairwell safety guardrail (terrazzo floor kerb,
    painted dark-steel vertical balusters, middle rail & smooth varnished ironwood top handrail)."""
    objs = []
    # 12cm raised terrazzo kick kerb along floor edge (prevents water & foot slips!)
    objs.append(H.box("BalKerb", (0.0, 0.0, 0.065), (2.00, 0.14, 0.13), "ext_terrazzo_fine", bevel=0.008))
    # Heavy end newel posts + 9 vertical steel balusters
    for px in (-0.96, 0.96):
        objs.append(H.box(f"Newel_{px:+.2f}", (px, 0.0, 0.56), (0.055, 0.055, 0.96), "ext_iron_wrought", bevel=0.004))
    for i in range(9):
        bx = -0.80 + i * 0.20
        objs.append(H.cyl(f"Baluster_{i}", (bx, 0.0, 0.12), (bx, 0.0, 1.01), 0.011, "ext_iron_wrought", seg=6))
    # Mid horizontal tie bar + bottom bar
    objs.append(H.box("MidBar", (0.0, 0.0, 0.56), (1.96, 0.028, 0.028), "ext_iron_wrought", bevel=0.002))
    objs.append(H.box("TopSteelBar", (0.0, 0.0, 1.00), (1.96, 0.036, 0.024), "ext_iron_wrought", bevel=0.002))
    # Sculpted rounded varnished ironwood top handrail cap (height 1.05m per TCVN safety code!)
    objs.append(H.box("WoodHandrail", (0.0, 0.0, 1.045), (2.02, 0.072, 0.048), "ext_ironwood_wet", bevel=0.012, seg=3))
    return objs


# Original FBX material-slot prefixes. Campus_Grounds.unity overrides bay materials by
# slot index, so these leading slots MUST keep their exact order; new detail materials
# are appended after them.
_BAY_MATERIAL_ORDER = {
    "CTCC_ENV_MainFacadeBay_Glazed": ["ExteriorFacade", "BaseTrim", "Frame", "Glass", "FrostedGlass", "DadoR"],
    "CTCC_ENV_ClinicFacadeBay_Glazed": ["CampusStuccoR", "DadoR", "BaseTrim", "MetalOld", "Glass", "FrostedGlass", "Black", "Frame"],
    "CTCC_ENV_WardBalconyBay_Glazed": ["BaseTrim", "CampusStuccoR", "MetalOld", "Frame", "Glass", "WoodDoor", "DeadTube"],
}


def _export_tileable_bay(name: str, build_fn):
    prev_blend = C.BLEND_DIR
    C.BLEND_DIR = V2.SRC_DIR
    try:
        C.export_asset(name, build_fn, make_lods=True, render=False,
                       material_order=_BAY_MATERIAL_ORDER.get(name))
    finally:
        C.BLEND_DIR = prev_blend


def main():
    t0 = time.time()
    print("=== Campus V2.0 Architecture & Structural Kit ===", flush=True)

    # A. Modular Tileable-Material Bays (zero bake wait, exact texture match!)
    _export_tileable_bay("CTCC_ENV_StairwellBreezeBay_1987", build_stairwell_breeze_bay_optimized)
    _export_tileable_bay("CTCC_ENV_MainFacadeBay_Glazed", build_main_facade_bay_glazed)
    _export_tileable_bay("CTCC_ENV_ClinicFacadeBay_Glazed", build_clinic_facade_bay_glazed)
    _export_tileable_bay("CTCC_ENV_WardBalconyBay_Glazed", build_ward_balcony_bay_glazed)

    # B. Cycles PBR Hero Architecture (B 2005 <-> R 2012)
    V2.export_v2_asset("CTCC_ENV_KF_IndustrialBay", build_kf_industrial_bay,
                       {"CAMPUS2_KF_Bay": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_KF_RollerShutter", build_kf_roller_shutter,
                       {"CAMPUS2_KF_Shutter": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_KF_BrickChimney", build_kf_brick_chimney,
                       {"CAMPUS2_KF_Chimney": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_AmbulanceArchGate", build_ambulance_arch_gate,
                       {"CAMPUS2_AmbGate": {"res": 1024, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_ServiceSteelGate", build_service_steel_gate,
                       {"CAMPUS2_ServiceGate": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_DemolitionFenceSeal", build_demolition_fence_seal,
                       {"CAMPUS2_DemoSeal": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_B1SealedDoorE05b", build_b1_sealed_door_e05b,
                       {"B1_SealedDoorE05b": {"res": 2048, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=10)
    V2.export_v2_asset("CTCC_ENV_B1BrokenSteps", build_b1_broken_steps,
                       {"B1_BrokenSteps": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_UpperCorridorArch", build_upper_corridor_arch,
                       {"UPPER_CorridorArch": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_GlazedSecurityDoor", build_glazed_security_door,
                       {"B1_GlazedSecurityDoor": {"res": 1024, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_DirectorDoor", build_director_door,
                       {"UPPER_DirectorDoor": {"res": 1024, "bake_r": True, "parts": ["Body"]}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_StairBalustrade", build_stair_balustrade,
                       {"UPPER_StairBalustrade": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)

    print(f"\n[CAMPUS V2 ARCH KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
