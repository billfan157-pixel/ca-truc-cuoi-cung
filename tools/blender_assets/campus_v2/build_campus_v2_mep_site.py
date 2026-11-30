"""Campus V2.0 — B1 MEP Infrastructure & Campus Courtyard Utility Stations Kit.

Builds & Cycles-bakes 6 authentic Vietnamese district hospital MEP & campus site kits (B 2005 <-> R 2012):
  1. CTCC_ENV_B1PipeRack            -> B1_PipeRack          (4.0m overhead insulated steam, water, O2 copper & cable tray)
  2. CTCC_ENV_BoosterPumpSkid       -> B1_BoosterPump       (2.1m dual blue cast-iron water pumps, pressure tank & panel)
  3. CTCC_ENV_OxygenManifoldShed    -> CAMPUS2_O2Shed       (4.2x2.4m caged 10-cylinder medical O2 station + manifold, UT-01)
  4. CTCC_ENV_TransformerStation    -> CAMPUS2_Transformer  (3.6x3.0m fenced 250kVA finned oil substation + HV bushings, UT-02)
  5. CTCC_ENV_CourtyardCanteenKiosk -> CAMPUS2_Canteen      (4.2x2.8m Vietnamese hospital 'Nước sôi – Căng-tin' kiosk, UT-04)
  6. CTCC_ENV_CampusSiteDetails     -> CAMPUS2_SiteDetails  (separate_parts: FireHydrant, FlagpolePlinth, BulletinVitrine,
                                                             MedicalWasteBinSet, BikeRack, WallDownspout)

Run via:
  "C:/Program Files/Blender Foundation/Blender 4.5/blender.exe" --background --python tools/blender_assets/campus_v2/build_campus_v2_mep_site.py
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
import hero_lib as H  # noqa: E402


# ======================================================================================
# 1. B1 OVERHEAD MEP PIPE RACK & CABLE TRAY (LOC09 / LOC11 / LOC12)
# ======================================================================================

def build_b1_pipe_rack():
    """4.0m long overhead hospital basement mechanical pipe rack (aligned along Y from -2.0 to +2.0,
    top anchor at Z=0 so placing at ceiling soffit Z=3.05 hangs cleanly downward 0.45m!)."""
    objs = []
    # 3 steel trapeze ceiling hangers suspended from soffit (Z=0 down to Z=-0.42)
    for hy in (-1.55, 0.0, 1.55):
        objs.append(H.box(f"CrossBar_{hy:+.2f}", (0.0, hy, -0.38), (1.36, 0.05, 0.045), "b1_corroded_steel", bevel=0.003))
        for rx in (-0.64, 0.64):
            objs.append(H.cyl(f"Rod_{hy:+.2f}_{rx:+.2f}", (rx, hy, -0.40), (rx, hy, 0.02), 0.011, "ext_galv_zinc", seg=6))
    # Insulated large steam main (X=-0.42), galvanized domestic water main (X=-0.16),
    # copper/green medical O2 trunk (X=+0.08), and perforated steel electrical cable tray (X=+0.40)
    objs.append(H.cyl("SteamPipe", (-0.42, -2.00, -0.26), (-0.42, 2.00, -0.26), 0.075, "pipe_insul_canvas", seg=12))
    objs.append(H.cyl("WaterPipe", (-0.16, -2.00, -0.28), (-0.16, 2.00, -0.28), 0.048, "ext_galv_zinc", seg=10))
    objs.append(H.cyl("O2CopperPipe", (0.06, -2.00, -0.30), (0.06, 2.00, -0.30), 0.026, "copper_pipe", seg=8))
    objs.append(H.cyl("VacuumPipe", (0.16, -2.00, -0.30), (0.16, 2.00, -0.30), 0.024, "yellow_hazard", seg=8))
    # Perforated cable tray with bundled black power conduits
    objs.append(H.box("CableTrayBot", (0.42, 0.0, -0.34), (0.34, 4.00, 0.018), "ext_galv_zinc", bevel=0.002))
    for sx in (0.25, 0.59):
        objs.append(H.box(f"TrayLip_{sx:.2f}", (sx, 0.0, -0.30), (0.016, 4.00, 0.075), "ext_galv_zinc", bevel=0.002))
    for cx in (0.32, 0.42, 0.52):
        objs.append(H.cyl(f"PowerCable_{cx:.2f}", (cx, -2.00, -0.31), (cx, 2.00, -0.31), 0.016, "plastic_black", seg=6))
    # Flanged pipe joints & brass shutoff valve near center
    for py in (-0.85, 0.85):
        objs.append(H.cyl(f"SteamFlange_{py:+.2f}", (-0.42, py - 0.025, -0.26), (-0.42, py + 0.025, -0.26), 0.105, "b1_corroded_steel", seg=12))
    objs.append(H.cyl("ValveStem", (-0.16, 0.15, -0.28), (-0.16, 0.15, -0.44), 0.016, "brass", seg=8))
    objs.append(H.cyl("ValveWheel", (-0.16, 0.15, -0.44), (-0.16, 0.15, -0.47), 0.085, "enamel_red", seg=12))
    return objs


# ======================================================================================
# 2. B1 / K-F DUAL WATER BOOSTER PUMP SKID & PRESSURE TANK
# ======================================================================================

def build_booster_pump_skid():
    """2.10m x 1.05m x 1.48m hospital domestic water booster pump assembly on concrete inertia pad."""
    objs = []
    # Concrete housekeeping pad
    objs.append(H.box("PumpPad", (0.0, 0.0, 0.08), (2.10, 1.04, 0.16), "ext_concrete_washed", bevel=0.012))
    # Twin cast-iron blue centrifugal electric pumps side by side
    for px in (-0.52, 0.18):
        objs.append(H.box(f"PumpBase_{px:+.2f}", (px, -0.18, 0.21), (0.54, 0.34, 0.10), "b1_corroded_steel", bevel=0.006))
        objs.append(H.cyl(f"Motor_{px:+.2f}", (px - 0.22, -0.18, 0.42), (px + 0.08, -0.18, 0.42), 0.14, "ind_pump_blue", seg=14))
        objs.append(H.cyl(f"Volute_{px:+.2f}", (px + 0.14, -0.18, 0.42), (px + 0.24, -0.18, 0.42), 0.16, "ind_pump_blue", seg=14))
        objs.append(H.cyl(f"DischargeRiser_{px:+.2f}", (px + 0.19, -0.18, 0.56), (px + 0.19, -0.18, 1.06), 0.042, "ext_galv_zinc", seg=10))
    # Overhead steel header manifold + red handwheel gate valves + vertical hydro-pneumatic tank
    objs.append(H.cyl("HeaderMain", (-0.75, -0.18, 1.06), (0.76, -0.18, 1.06), 0.052, "ext_galv_zinc", seg=12))
    objs.append(H.cyl("PressureTank", (0.72, 0.16, 0.22), (0.72, 0.16, 1.38), 0.26, "ind_pump_blue", seg=18))
    objs.append(H.cyl("TankDome", (0.72, 0.16, 1.36), (0.72, 0.16, 1.48), 0.25, "ind_pump_blue", seg=16, r2=0.06))
    # Wall/frame electrical starter cabinet with red/green indicator lamps
    objs.append(H.box("StarterStandL", (-0.82, 0.34, 0.65), (0.05, 0.05, 1.12), "b1_corroded_steel", bevel=0.003))
    objs.append(H.box("StarterStandR", (-0.28, 0.34, 0.65), (0.05, 0.05, 1.12), "b1_corroded_steel", bevel=0.003))
    objs.append(H.box("StarterBox", (-0.55, 0.30, 1.10), (0.58, 0.24, 0.68), "ind_olive_machinery", bevel=0.008))
    objs.append(H.box("StarterGauge", (-0.64, 0.175, 1.24), (0.14, 0.015, 0.10), "paper", bevel=0.002))
    return objs


# ======================================================================================
# 3. UT-01 CENTRAL MEDICAL OXYGEN MANIFOLD SHED (K-D / K-F East Courtyard)
# ======================================================================================

def build_oxygen_manifold_shed():
    """4.20m x 2.40m x 2.75m caged Vietnamese hospital medical O2 cylinder bank ('TRẠM KHÍ Y TẾ — OXY')."""
    objs = []
    # Raised concrete pad + steel tubular cage columns + sloped corrugated iron shade roof
    objs.append(H.box("O2Pad", (0.0, 0.0, 0.08), (4.20, 2.40, 0.16), "ext_concrete_washed", bevel=0.012))
    for px in (-1.98, 0.0, 1.98):
        for py in (-1.08, 1.08):
            h = 2.66 if py > 0 else 2.44
            objs.append(H.box(f"CageCol_{px:+.2f}_{py:+.2f}", (px, py, 0.16 + h * 0.5), (0.08, 0.08, h), "b1_corroded_steel", bevel=0.004))
    objs.append(H.box("O2Roof", (0.0, 0.0, 2.68), (4.48, 2.74, 0.065), "zinc_sheet_corrugated", bevel=0.004, rot=(math.radians(5), 0, 0)))
    # Horizontal steel guard rails & vertical cage bars on back & sides (open front inspection view!)
    for rz in (0.65, 1.35, 2.05):
        objs.append(H.box(f"BackRail_{rz:.2f}", (0.0, 1.08, rz), (4.00, 0.04, 0.04), "b1_corroded_steel", bevel=0.002))
        for sx in (-1.98, 1.98):
            objs.append(H.box(f"SideRail_{sx:+.2f}_{rz:.2f}", (sx, 0.0, rz), (0.04, 2.16, 0.04), "b1_corroded_steel", bevel=0.002))
    # Rear concrete masonry firewall backing + horizontal copper high-pressure header manifold
    objs.append(H.box("O2BackWall", (0.0, 0.94, 1.15), (3.86, 0.16, 2.00), "ext_concrete_washed", bevel=0.008))
    objs.append(H.cyl("CopperHeader", (-1.75, 0.78, 1.72), (1.75, 0.78, 1.72), 0.024, "copper_pipe", seg=10))
    objs.append(H.box("RegulatorBox", (0.0, 0.82, 1.72), (0.34, 0.14, 0.28), "brass", bevel=0.006))
    # 10 tall dark-green 40L medical oxygen cylinders chained in 2 neat banks (5 left, 5 right)
    xs = [-1.62, -1.26, -0.90, -0.54, -0.18, 0.18, 0.54, 0.90, 1.26, 1.62]
    for idx, cx in enumerate(xs):
        objs.append(H.cyl(f"O2Cyl_{idx}", (cx, 0.48, 0.16), (cx, 0.48, 1.44), 0.115, "oxygen_green", seg=14))
        objs.append(H.cyl(f"O2Shoulder_{idx}", (cx, 0.48, 1.44), (cx, 0.48, 1.56), 0.115, "oxygen_green", seg=14, r2=0.036))
        objs.append(H.cyl(f"O2Valve_{idx}", (cx, 0.48, 1.56), (cx, 0.48, 1.66), 0.024, "brass", seg=8))
        objs.append(H.pipe(f"O2Pigtail_{idx}", [(cx, 0.48, 1.64), (cx, 0.62, 1.76), (cx, 0.78, 1.72)], 0.008, "copper_pipe", res=3))
    # Safety retainer chain & front yellow hazard bar
    objs.append(H.box("RetainBar", (0.0, 0.34, 1.02), (3.65, 0.035, 0.045), "yellow_hazard", bevel=0.003))
    objs.append(H.box("FrontWarningRail", (0.0, -1.04, 1.04), (3.92, 0.045, 0.095), "hazard_stripes", bevel=0.003))
    return objs


# ======================================================================================
# 4. UT-02 HOSPITAL 250kVA ELECTRICAL TRANSFORMER SUBSTATION
# ======================================================================================

def build_transformer_station():
    """3.60m x 3.00m x 2.85m fenced hospital 250kVA finned-oil electrical transformer substation."""
    objs = []
    # Concrete containment sump pad + perimeter yellow/black steel safety fence
    objs.append(H.box("SubPad", (0.0, 0.0, 0.10), (3.56, 2.96, 0.20), "ext_concrete_washed", bevel=0.014))
    objs.append(H.box("OilPlinth", (0.0, 0.0, 0.28), (1.76, 1.32, 0.18), "ext_concrete_washed", bevel=0.010))
    # Main finned steel oil-cooled transformer core + cooling radiator fins
    objs.append(H.box("TransCore", (0.0, 0.0, 1.02), (1.42, 0.88, 1.32), "ind_olive_machinery", bevel=0.012))
    for i in range(8):
        fx = -0.56 + i * 0.16
        objs.append(H.box(f"RadFinF_{i}", (fx, -0.54, 1.00), (0.035, 0.22, 1.12), "ind_olive_machinery", bevel=0.003))
        objs.append(H.box(f"RadFinB_{i}", (fx, 0.54, 1.00), (0.035, 0.22, 1.12), "ind_olive_machinery", bevel=0.003))
    # Cylindrical oil conservator tank on top + 3 ribbed brown ceramic high-voltage bushings!
    objs.append(H.cyl("OilTank", (-0.54, 0.24, 1.98), (0.54, 0.24, 1.98), 0.19, "ind_olive_machinery", seg=14))
    for bx in (-0.42, 0.0, 0.42):
        objs.append(H.cyl(f"HVBush_{bx:+.2f}", (bx, -0.18, 1.68), (bx, -0.18, 2.28), 0.052, "ext_ceramic_brown", seg=12, r2=0.036))
        for rz in (1.82, 1.96, 2.10, 2.22):
            objs.append(H.cyl(f"BushSkirt_{bx:+.2f}_{rz:.2f}", (bx, -0.18, rz), (bx, -0.18, rz + 0.025), 0.078, "ext_ceramic_brown", seg=12))
    # Concrete H-pole portal risers flanking substation
    for px in (-1.45, 1.45):
        objs.append(H.cyl(f"SubPole_{px:+.2f}", (px, 0.92, 0.18), (px, 0.92, 2.86), 0.11, "ext_concrete_washed", seg=12))
    objs.append(H.box("SubCrossArm", (0.0, 0.92, 2.66), (3.16, 0.14, 0.14), "b1_corroded_steel", bevel=0.005))
    # Perimeter steel caution rail posts & hazard rails
    for px in (-1.68, 0.0, 1.68):
        for py in (-1.38, 1.38):
            objs.append(H.box(f"FencePost_{px:+.2f}_{py:+.2f}", (px, py, 0.98), (0.06, 0.06, 1.64), "b1_corroded_steel", bevel=0.003))
    for rz in (0.62, 1.24, 1.72):
        objs.append(H.box(f"RailF_{rz:.2f}", (0.0, -1.38, rz), (3.40, 0.04, 0.05), "hazard_stripes" if rz == 1.24 else "b1_corroded_steel", bevel=0.002))
        objs.append(H.box(f"RailB_{rz:.2f}", (0.0, 1.38, rz), (3.40, 0.04, 0.05), "b1_corroded_steel", bevel=0.002))
        for sx in (-1.68, 1.68):
            objs.append(H.box(f"RailS_{sx:+.2f}_{rz:.2f}", (sx, 0.0, rz), (0.04, 2.78, 0.05), "b1_corroded_steel", bevel=0.002))
    return objs


# ======================================================================================
# 5. UT-04 VIETNAMESE HOSPITAL COURTYARD CANTEEN & HOT WATER KIOSK ('NƯỚC SÔI – CĂNG-TIN')
# ======================================================================================

def build_courtyard_canteen_kiosk():
    """4.20m x 2.80m x 2.95m Vietnamese hospital patient-family hot-water & canteen pavilion."""
    objs = []
    # Concrete plinth deck + 4 steel tubular awning columns + sloped blue/zinc corrugated canopy
    objs.append(H.box("CanDeck", (0.0, 0.0, 0.08), (4.24, 2.84, 0.16), "ext_concrete_washed", bevel=0.012))
    for px in (-1.92, 1.92):
        for py in (-1.22, 1.22):
            h = 2.74 if py > 0 else 2.50
            objs.append(H.cyl(f"CanPost_{px:+.2f}_{py:+.2f}", (px, py, 0.16), (px, py, 0.16 + h), 0.048, "b1_corroded_steel", seg=10))
    objs.append(H.box("CanRoof", (0.0, 0.0, 2.82), (4.65, 3.24, 0.065), "zinc_sheet_corrugated", bevel=0.004, rot=(math.radians(5), 0, 0)))
    objs.append(H.box("CanFascia", (0.0, -1.56, 2.66), (4.56, 0.06, 0.24), "ind_pump_blue", bevel=0.005))
    # Rear tiled masonry kiosk counter (Y=+0.52) with stainless hot-water boiling urn ('Nước sôi') & thermos rack!
    objs.append(H.box("KioskCounter", (0.0, 0.56, 0.58), (3.44, 0.72, 0.88), "tile_lab_white", bevel=0.010))
    objs.append(H.box("KioskTop", (0.0, 0.54, 1.04), (3.54, 0.80, 0.055), "inox_brushed", bevel=0.008))
    objs.append(H.box("KioskBackWall", (0.0, 1.18, 1.38), (3.76, 0.16, 2.48), "ext_ochre_stucco", bevel=0.008))
    # Iconic 80L stainless hospital boiling water urn + brass tap!
    objs.append(H.cyl("BoilingUrn", (-1.12, 0.52, 1.06), (-1.12, 0.52, 1.72), 0.24, "inox_brushed", seg=18))
    objs.append(H.cyl("UrnLid", (-1.12, 0.52, 1.72), (-1.12, 0.52, 1.78), 0.25, "inox_brushed", seg=18, r2=0.08))
    objs.append(H.cyl("UrnSpigot", (-1.12, 0.28, 1.18), (-1.12, 0.18, 1.18), 0.018, "brass", seg=8))
    # Classic Vietnamese Rạng Đông red/silver vacuum thermos flasks lined up on counter!
    for i in range(4):
        tx = -0.35 + i * 0.24
        objs.append(H.cyl(f"Thermos_{i}", (tx, 0.54, 1.06), (tx, 0.54, 1.42), 0.062, "enamel_red" if i % 2 == 0 else "plastic_blue", seg=12))
        objs.append(H.cyl(f"ThermosCap_{i}", (tx, 0.54, 1.42), (tx, 0.54, 1.47), 0.046, "enamel_white_clinic", seg=10))
    # Small stainless eating table + 4 classic Vietnamese blue plastic stools in front courtyard!
    objs.append(H.box("EatTableTop", (0.45, -0.58, 0.72), (1.12, 0.68, 0.035), "inox_brushed", bevel=0.006))
    for lx in (-0.04, 0.94):
        for ly in (-0.86, -0.30):
            objs.append(H.cyl(f"EatLeg_{lx:.2f}_{ly:.2f}", (lx, ly, 0.16), (lx, ly, 0.72), 0.016, "inox_brushed", seg=8))
    for sx, sy in ((0.18, -1.04), (0.72, -1.04), (-0.42, -0.56), (1.26, -0.56)):
        objs.append(H.box(f"StoolSeat_{sx:.2f}", (sx, sy, 0.58), (0.28, 0.28, 0.032), "plastic_blue", bevel=0.008))
        for dx in (-0.11, 0.11):
            for dy in (-0.11, 0.11):
                objs.append(H.cyl(f"StoolLeg_{sx:.2f}_{dx:+.2f}_{dy:+.2f}", (sx + dx * 1.15, sy + dy * 1.15, 0.16), (sx + dx, sy + dy, 0.57), 0.012, "plastic_blue", seg=6))
    return objs


# ======================================================================================
# 6. CAMPUS SITE MICRO-INFRASTRUCTURE (Hydrant, Flagpole, Vitrine, Waste Bins, Bike Rack, Downspout)
# ======================================================================================

def build_campus_site_details():
    """Modular micro-architecture details that make An Sinh read like a lived-in Vietnamese hospital."""
    hydrant = []
    # Red Vietnamese twin-outlet cast-iron fire hydrant pillar (height 0.92m)
    hydrant.append(H.cyl("HydBase", (0.0, 0.0, 0.0), (0.0, 0.0, 0.09), 0.17, "ext_concrete_washed", seg=14))
    hydrant.append(H.cyl("HydBarrel", (0.0, 0.0, 0.08), (0.0, 0.0, 0.76), 0.095, "enamel_red", seg=16))
    hydrant.append(H.cyl("HydCap", (0.0, 0.0, 0.76), (0.0, 0.0, 0.88), 0.105, "enamel_red", seg=16, r2=0.045))
    hydrant.append(H.cyl("HydNut", (0.0, 0.0, 0.88), (0.0, 0.0, 0.93), 0.028, "brass", seg=6))
    hydrant.append(H.cyl("HydOutlets", (-0.16, 0.0, 0.58), (0.16, 0.0, 0.58), 0.046, "enamel_red", seg=12))
    for sx in (-0.17, 0.17):
        hydrant.append(H.cyl(f"HydCapSide_{sx:+.2f}", (sx, 0.0, 0.58), (sx + (0.03 if sx > 0 else -0.03), 0.0, 0.58), 0.052, "brass", seg=10))

    flagpole = []
    # Stepped Vietnamese institutional concrete flagpole plinth + 8.5m stainless mast
    flagpole.append(H.box("FlagStep1", (0.0, 0.0, 0.12), (1.80, 1.80, 0.24), "ext_concrete_washed", bevel=0.012))
    flagpole.append(H.box("FlagStep2", (0.0, 0.0, 0.34), (1.28, 1.28, 0.20), "ext_terrazzo_fine", bevel=0.010))
    flagpole.append(H.box("FlagPed", (0.0, 0.0, 0.78), (0.68, 0.68, 0.68), "ext_concrete_washed", bevel=0.012))
    flagpole.append(H.cyl("FlagMast", (0.0, 0.0, 1.10), (0.0, 0.0, 8.60), 0.055, "inox_brushed", seg=14, r2=0.028))
    flagpole.append(H.sphere("FlagFinial", (0.0, 0.0, 8.66), (0.11, 0.11, 0.11), "brass", seg=12, rings=8))

    vitrine = []
    # Courtyard glass-front hospital public notice vitrine ('BẢNG TIN BỆNH VIỆN') on concrete legs
    for sx in (-0.98, 0.98):
        vitrine.append(H.box(f"VitPost_{sx:+.2f}", (sx, 0.0, 1.14), (0.09, 0.09, 2.28), "b1_corroded_steel", bevel=0.005))
    vitrine.append(H.box("VitRoof", (0.0, 0.0, 2.34), (2.36, 0.64, 0.075), "zinc_sheet_corrugated", bevel=0.005, rot=(math.radians(8), 0, 0)))
    vitrine.append(H.box("VitCase", (0.0, 0.0, 1.56), (1.92, 0.14, 1.22), "ext_ironwood_wet", bevel=0.008))
    vitrine.append(H.box("VitBacking", (0.0, -0.04, 1.56), (1.76, 0.02, 1.06), "cloth_olive", bevel=0.002))
    vitrine.append(H.box("VitGlass", (0.0, -0.072, 1.56), (1.78, 0.012, 1.08), "Glass", bevel=0.0))

    bins = []
    # Paired Vietnamese hospital wheeled 120L waste bins: Yellow Biohazard (Rác y tế) + Green Domestic
    for bx, knd in ((-0.38, "yellow_hazard"), (0.38, "bio_green")):
        bins.append(H.box(f"BinBody_{bx:+.2f}", (bx, 0.0, 0.48), (0.50, 0.54, 0.84), knd, bevel=0.018))
        bins.append(H.box(f"BinLid_{bx:+.2f}", (bx, 0.0, 0.92), (0.54, 0.58, 0.08), knd, bevel=0.014))
        for wx in (-0.25, 0.25):
            bins.append(H.cyl(f"BinWheel_{bx:+.2f}_{wx:+.2f}", (bx + wx - 0.02, 0.24, 0.09), (bx + wx + 0.02, 0.24, 0.09), 0.09, "rubber", seg=12))

    bikerack = []
    # 3.0m galvanized tubular bicycle/motorbike parking wheel-slot rack
    for ry in (-0.28, 0.28):
        bikerack.append(H.cyl(f"RackBase_{ry:+.2f}", (-1.45, ry, 0.03), (1.45, ry, 0.03), 0.022, "ext_galv_zinc", seg=8))
    for i in range(6):
        rx = -1.25 + i * 0.50
        bikerack.append(H.pipe(f"RackLoop_{i}", [
            (rx - 0.06, -0.28, 0.03), (rx - 0.06, -0.14, 0.52), (rx + 0.06, 0.14, 0.52), (rx + 0.06, 0.28, 0.03)
        ], 0.015, "ext_galv_zinc", res=3))

    downspout = []
    # 4.0m vertical galvanized exterior rainwater downspout pipe + 3 wall brackets + bottom splash elbow
    downspout.append(H.cyl("SpoutPipe", (0.0, -0.06, 0.26), (0.0, -0.06, 4.00), 0.048, "ext_galv_zinc", seg=10))
    downspout.append(H.cyl("SpoutElbow", (0.0, -0.06, 0.26), (0.0, -0.26, 0.10), 0.048, "ext_galv_zinc", seg=10))
    for bz in (0.90, 2.20, 3.50):
        downspout.append(H.box(f"SpoutStrap_{bz:.2f}", (0.0, -0.03, bz), (0.14, 0.08, 0.035), "b1_corroded_steel", bevel=0.002))

    return {
        "FireHydrant": hydrant,
        "FlagpolePlinth": flagpole,
        "BulletinVitrine": vitrine,
        "MedicalWasteBinSet": bins,
        "BikeRack": bikerack,
        "WallDownspout": downspout,
    }


def main():
    t0 = time.time()
    print("=== Campus V2.0 B1 MEP & Site Utility Infrastructure Kit ===", flush=True)

    V2.export_v2_asset("CTCC_ENV_B1PipeRack", build_b1_pipe_rack,
                       {"B1_PipeRack": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_BoosterPumpSkid", build_booster_pump_skid,
                       {"B1_BoosterPump": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_OxygenManifoldShed", build_oxygen_manifold_shed,
                       {"CAMPUS2_O2Shed": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_TransformerStation", build_transformer_station,
                       {"CAMPUS2_Transformer": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_CourtyardCanteenKiosk", build_courtyard_canteen_kiosk,
                       {"CAMPUS2_Canteen": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=True, ao_samples=8)
    V2.export_v2_asset("CTCC_ENV_CampusSiteDetails", build_campus_site_details,
                       {"CAMPUS2_SiteDetails": {"res": 1024, "bake_r": True, "parts": None}}, make_lods=False, separate_parts=True, ao_samples=8)

    print(f"\n[CAMPUS V2 MEP & SITE KIT COMPLETE] Elapsed: {time.time() - t0:.1f}s", flush=True)


if __name__ == "__main__":
    main()
