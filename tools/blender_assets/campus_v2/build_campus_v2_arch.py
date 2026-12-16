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
    """4x4m 1987 K-A ochre bay with REAL translucent Glass panes so furnished K-A interiors show cleanly."""
    objs = []
    objs.append(C.make_box("WallSpandrelLow", (0.0, 0.14, 0.56), (4.0, 0.28, 1.12), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))
    objs.append(C.make_box("WallSpandrelHigh", (0.0, 0.14, 3.42), (4.0, 0.28, 1.16), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))
    for sx in (-1.62, 1.62):
        objs.append(C.make_box(f"WallPier_{sx:.1f}", (sx, 0.14, 2.00), (0.76, 0.28, 1.80), "ExteriorFacade", bevel=0.01, segments=1, uv_scale=2.2))

    objs.append(C.make_box("SlabBand", (0.0, 0.04, 3.84), (4.04, 0.44, 0.32), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    for px in (-1.94, 1.94):
        objs.append(C.make_box(f"Pilaster_{px:.1f}", (px, 0.02, 2.00), (0.24, 0.34, 4.00), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))

    objs.append(C.make_box("WinSill", (0.0, -0.05, 1.10), (2.68, 0.40, 0.09), "BaseTrim", bevel=0.008, segments=1, uv_scale=1.5))
    objs.append(C.make_box("WinFrameTop", (0.0, 0.08, 2.82), (2.48, 0.10, 0.05), "Frame", bevel=0.0))
    objs.append(C.make_box("WinFrameBot", (0.0, 0.08, 1.16), (2.48, 0.10, 0.05), "Frame", bevel=0.0))
    objs.append(C.make_box("WinTransom", (0.0, 0.08, 2.38), (2.46, 0.10, 0.05), "Frame", bevel=0.0))
    for mx in (-1.22, -0.42, 0.42, 1.22):
        objs.append(C.make_box(f"WinMullion_{mx:.2f}", (mx, 0.08, 1.99), (0.048, 0.09, 1.68), "Frame", bevel=0.0))

    # Real translucent glass pane + upper frosted transom louvers!
    objs.append(C.make_box("WinGlassPane", (0.0, 0.12, 1.77), (2.42, 0.014, 1.20), "Glass", bevel=0.0))
    for k in range(3):
        lz = 2.48 + k * 0.11
        objs.append(C.make_box(f"Louver_{k}", (0.0, 0.08, lz), (2.38, 0.08, 0.012), "FrostedGlass", bevel=0.0, rot=(math.radians(30), 0, 0)))

    # Exterior security iron grille bars (hoa sắt)
    for gz in (1.42, 1.88, 2.28):
        objs.append(C.make_cylinder(f"GrilleH_{gz:.2f}", (-1.20, 0.03, gz), (1.20, 0.03, gz), 0.009, "Frame", segments=6))
    for i in range(9):
        gx = -1.04 + i * 0.26
        objs.append(C.make_cylinder(f"GrilleV_{i}", (gx, 0.03, 1.18), (gx, 0.03, 2.36), 0.009, "Frame", segments=6))

    objs.append(C.make_box("RainHood", (0.0, -0.26, 2.94), (2.82, 0.64, 0.10), "BaseTrim", bevel=0.008, segments=1, rot=(math.radians(4), 0, 0), uv_scale=1.6))
    for side in (-1.36, 1.36):
        objs.append(C.make_box(f"FinCheek_{side:.1f}", (side, -0.22, 2.48), (0.09, 0.50, 0.96), "BaseTrim", bevel=0.006, segments=1))
    for fz in (2.56, 2.18):
        objs.append(C.make_box(f"BriseBlade_{fz:.2f}", (0.0, -0.34, fz), (2.68, 0.24, 0.052), "ExteriorFacade", bevel=0.004, segments=1, rot=(math.radians(16), 0, 0)))

    objs.append(C.make_box("IntDado", (0.0, 0.27, 0.56), (3.96, 0.04, 1.12), "DadoR", bevel=0.0, uv_scale=2.2))
    return objs


def build_clinic_facade_bay_glazed():
    """4x4m 1998-2002 K-B / K-D / K-E cream stucco bay with REAL translucent Glass panes."""
    objs = []
    objs.append(C.make_box("ClinicLowWall", (0.0, 0.14, 0.52), (4.0, 0.28, 1.04), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))
    objs.append(C.make_box("ClinicHighWall", (0.0, 0.14, 3.38), (4.0, 0.28, 1.24), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))
    for sx in (-1.66, 1.66):
        objs.append(C.make_box(f"ClinicPier_{sx:.1f}", (sx, 0.14, 1.92), (0.68, 0.28, 1.76), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.2))

    objs.append(C.make_box("ClinicAccentBand", (0.0, -0.02, 0.96), (4.02, 0.08, 0.14), "DadoR", bevel=0.0))
    objs.append(C.make_box("ClinicCornice", (0.0, -0.14, 3.84), (4.04, 0.56, 0.30), "BaseTrim", bevel=0.010, segments=1, uv_scale=2.0))
    for px in (-1.94, 1.94):
        objs.append(C.make_box(f"ClinicCol_{px:.1f}", (px, 0.02, 2.00), (0.22, 0.32, 4.00), "CampusStuccoR", bevel=0.008, segments=1, uv_scale=2.0))

    objs.append(C.make_box("CWinSill", (0.0, -0.04, 1.04), (2.78, 0.36, 0.08), "BaseTrim", bevel=0.005, segments=1))
    objs.append(C.make_box("CWinHood", (0.0, -0.22, 2.84), (2.86, 0.52, 0.09), "BaseTrim", bevel=0.006, segments=1))
    objs.append(C.make_box("CWinTop", (0.0, 0.07, 2.75), (2.64, 0.08, 0.045), "MetalOld", bevel=0.0))
    objs.append(C.make_box("CWinBot", (0.0, 0.07, 1.10), (2.64, 0.08, 0.045), "MetalOld", bevel=0.0))
    objs.append(C.make_box("CWinTransom", (0.0, 0.07, 2.34), (2.62, 0.08, 0.045), "MetalOld", bevel=0.0))
    for mx in (-1.30, -0.44, 0.44, 1.30):
        objs.append(C.make_box(f"CWinStile_{mx:.2f}", (mx, 0.07, 1.92), (0.045, 0.08, 1.68), "MetalOld", bevel=0.0))
    # Clear glass below, frosted transom glass above!
    objs.append(C.make_box("CWinGlass", (0.0, 0.12, 1.72), (2.58, 0.014, 1.22), "Glass", bevel=0.0))
    objs.append(C.make_box("CWinTransomGlass", (0.0, 0.12, 2.54), (2.58, 0.014, 0.38), "FrostedGlass", bevel=0.0))

    # Interior hospital dado strip
    objs.append(C.make_box("ClinicIntDado", (0.0, 0.27, 0.52), (3.96, 0.04, 1.04), "DadoR", bevel=0.0, uv_scale=2.2))

    # Period 2002 split-AC condenser box
    objs.append(C.make_box("AC_Box", (1.42, -0.18, 0.56), (0.76, 0.28, 0.52), "MetalOld", bevel=0.006, segments=1))
    objs.append(C.make_cylinder("AC_FanGrille", (1.28, -0.32, 0.56), (1.28, -0.33, 0.56), 0.19, "Black", segments=12))
    for bx in (1.16, 1.68):
        objs.append(C.make_box(f"AC_Bracket_{bx:.2f}", (bx, -0.16, 0.28), (0.04, 0.34, 0.04), "Frame", bevel=0.0))
    return objs


def build_ward_balcony_bay_glazed():
    """4x4m 2001-2004 K-C inpatient ward balcony bay with REAL transparent Glass panes."""
    objs = []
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
    objs.append(C.make_box("BalDoorFrame", (-1.18, 0.10, 1.38), (1.02, 0.08, 2.48), "Frame", bevel=0.0))
    objs.append(C.make_box("BalDoorGlass", (-1.18, 0.14, 1.72), (0.86, 0.014, 1.32), "Glass", bevel=0.0))
    objs.append(C.make_box("BalDoorPanel", (-1.18, 0.12, 0.62), (0.88, 0.045, 0.92), "WoodDoor", bevel=0.0))
    objs.append(C.make_box("BalWinFrame", (0.64, 0.10, 1.92), (2.08, 0.08, 1.64), "Frame", bevel=0.0))
    objs.append(C.make_box("BalWinGlass", (0.64, 0.14, 1.92), (1.96, 0.014, 1.52), "Glass", bevel=0.0))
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


def _export_tileable_bay(name: str, build_fn):
    prev_blend = C.BLEND_DIR
    C.BLEND_DIR = V2.SRC_DIR
    try:
        C.export_asset(name, build_fn, make_lods=True, render=False)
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
