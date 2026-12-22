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
import aaa_detail_lib as AD  # noqa: E402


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
    """Modular micro-architecture details that make An Sinh read like a lived-in Vietnamese hospital.
    Every part carries construction-level detail: cast flanges, bolted brackets, hinges, gaskets,
    recessed panels and slotted fixings (AAA close-up pass)."""
    k = AD.Kit("hero")

    # ------------------------------------------------------------------------------------
    # 1. FireHydrant — Red Vietnamese twin-outlet cast-iron fire hydrant pillar (height ~0.93m)
    # ------------------------------------------------------------------------------------
    hydrant = []
    hydrant.append(k.lathe("HydBase", [
        (0.0, 0.0), (0.175, 0.0), (0.175, 0.032), (0.158, 0.050), (0.140, 0.058), (0.0, 0.058)
    ], (0.0, 0.0, 0.0), "ext_concrete_washed", seg=20))
    hydrant.append(k.lathe("HydFootFlange", [
        (0.0, 0.056), (0.138, 0.056), (0.142, 0.070), (0.130, 0.086), (0.104, 0.096), (0.0, 0.096)
    ], (0.0, 0.0, 0.0), "enamel_red", seg=20))
    for bi in range(4):
        a = bi * math.tau / 4.0 + math.pi / 4.0
        bx, by = math.cos(a) * 0.118, math.sin(a) * 0.118
        hydrant.append(k.cyl(f"HydFlangeNut_{bi}", (bx, by, 0.083), (bx, by, 0.101), 0.015, "enamel_red", seg=6))
        AD.screw(k, hydrant, f"HydFlangeStud_{bi}", (bx, by, 0.101), (0, 0, 1), mat="steel_dark", r=0.008,
                 h=0.004, slot_mat="steel", seg=8)
    hydrant.append(k.lathe("HydBarrel", [
        (0.0, 0.094), (0.103, 0.094), (0.099, 0.120), (0.089, 0.190), (0.085, 0.330),
        (0.094, 0.345), (0.094, 0.365), (0.085, 0.380), (0.085, 0.560), (0.095, 0.580),
        (0.092, 0.612), (0.0, 0.612)
    ], (0.0, 0.0, 0.0), "enamel_red", seg=20))
    # Bonnet dome, flange bolts and 5-sided operating nut
    hydrant.append(k.lathe("HydCap", [
        (0.0, 0.610), (0.097, 0.610), (0.103, 0.626), (0.101, 0.650), (0.084, 0.695),
        (0.060, 0.732), (0.034, 0.754), (0.0, 0.760)
    ], (0.0, 0.0, 0.0), "enamel_red", seg=20))
    for bi in range(6):
        a = bi * math.tau / 6.0
        bx, by = math.cos(a) * 0.090, math.sin(a) * 0.090
        hydrant.append(k.cyl(f"BonnetBolt_{bi}", (bx, by, 0.618), (bx, by, 0.632), 0.009, "brass", seg=6))
    hydrant.append(k.cyl("HydNutCollar", (0.0, 0.0, 0.752), (0.0, 0.0, 0.764), 0.034, "brass", seg=14))
    hydrant.append(k.cyl("HydNut", (0.0, 0.0, 0.764), (0.0, 0.0, 0.796), 0.027, "brass", seg=5))
    # Side twin outlet bosses + brass caps with lugs and retaining chains to barrel eyes
    hydrant.append(k.cyl("HydOutlets", (-0.155, 0.0, 0.480), (0.155, 0.0, 0.480), 0.055, "enamel_red", seg=16))
    for sx in (-1, 1):
        x0 = sx * 0.150
        hydrant.append(k.cyl(f"HydCollar_{sx:+d}", (x0, 0.0, 0.480), (x0 + sx * 0.026, 0.0, 0.480),
                             0.062, "enamel_red", seg=16))
        hydrant.append(k.cyl(f"HydCapSide_{sx:+d}", (x0 + sx * 0.026, 0.0, 0.480),
                             (x0 + sx * 0.060, 0.0, 0.480), 0.058, "brass", seg=14))
        hydrant.append(k.cyl(f"HydCapNut_{sx:+d}", (x0 + sx * 0.060, 0.0, 0.480),
                             (x0 + sx * 0.084, 0.0, 0.480), 0.034, "brass", seg=6))
        hydrant.append(k.cyl(f"HydCapBoss_{sx:+d}", (x0 + sx * 0.084, 0.0, 0.480),
                             (x0 + sx * 0.094, 0.0, 0.480), 0.018, "brass", seg=10))
        # heavy cast cap lugs (fore/aft)
        for sy in (-1, 1):
            hydrant.append(k.box(f"HydCapLug_{sx:+d}{sy:+d}", (x0 + sx * 0.036, sy * 0.048, 0.480),
                                 (0.032, 0.022, 0.036), "brass", bevel=0.004, seg=1))
        # retaining chain catenary from cap lug down to barrel eye (small linked beads)
        chain_pts = [
            (x0 + sx * 0.036, -0.058, 0.450), (x0 + sx * 0.020, -0.090, 0.385),
            (sx * 0.070, -0.098, 0.340), (sx * 0.045, -0.092, 0.330),
        ]
        hydrant.append(k.pipe(f"HydChain_{sx:+d}", chain_pts, 0.005, "steel_dark", res=2))
        hydrant.append(k.box(f"HydChainEye_{sx:+d}", (sx * 0.042, -0.090, 0.328), (0.026, 0.016, 0.026),
                             "enamel_red", bevel=0.005, seg=1))
        AD.screw(k, hydrant, f"HydChainEyeScr_{sx:+d}", (sx * 0.042, -0.099, 0.328), (0, -1, 0),
                 mat="steel_dark", r=0.006, h=0.0026, slot_mat="steel", seg=8)
    # Pumper outlet stub on front (-Y) with brass cap
    hydrant.append(k.cyl("HydPumper", (0.0, -0.088, 0.480), (0.0, -0.130, 0.480), 0.040, "enamel_red", seg=14))
    hydrant.append(k.cyl("HydPumperCap", (0.0, -0.130, 0.480), (0.0, -0.158, 0.480), 0.044, "brass", seg=6))

    # ------------------------------------------------------------------------------------
    # 2. FlagpolePlinth — Stepped concrete plinth + 8.5m stainless mast (height 8.715m)
    # ------------------------------------------------------------------------------------
    flagpole = []
    flagpole.append(k.box("FlagStep1", (0.0, 0.0, 0.120), (1.80, 1.80, 0.240), "ext_concrete_washed",
                          bevel=0.016, seg=2))
    flagpole.append(k.box("FlagStep1Nosing", (0.0, 0.0, 0.252), (1.85, 1.85, 0.028), "ext_concrete_washed",
                          bevel=0.008, seg=1))
    # recessed shadow-joint frames on the four faces of Step1
    for si, (ax, sx, sy) in enumerate((("Y", 0.0, -0.901), ("Y", 0.0, 0.901),
                                       ("X", -0.901, 0.0), ("X", 0.901, 0.0))):
        if ax == "Y":
            AD.rect_ring(k, flagpole, f"Step1Panel_{si}", 0.0, sy, 0.125, 1.56, 0.165, 0.014, 0.006,
                         "ext_concrete_washed", bevel=0.002, seg=1, side="Y")
            AD.rect_ring(k, flagpole, f"Step1Shadow_{si}", 0.0, sy, 0.125, 1.50, 0.130, 0.010, 0.004,
                         "steel_dark", bevel=0.0, seg=1, side="Y")
        else:
            AD.rect_ring(k, flagpole, f"Step1Panel_{si}", sx, 0.0, 0.125, 1.56, 0.165, 0.014, 0.006,
                         "ext_concrete_washed", bevel=0.002, seg=1, side="X")
            AD.rect_ring(k, flagpole, f"Step1Shadow_{si}", sx, 0.0, 0.125, 1.50, 0.130, 0.010, 0.004,
                         "steel_dark", bevel=0.0, seg=1, side="X")
    flagpole.append(k.box("FlagStep2", (0.0, 0.0, 0.375), (1.28, 1.28, 0.218), "ext_terrazzo_fine",
                          bevel=0.012, seg=2))
    # brass terrazzo divider strips inlaid around the Step2 top perimeter + base trim
    for zz, ww in ((0.486, 1.30), (0.270, 1.30)):
        for ax in ("Y", "X"):
            for sgn in (-1, 1):
                if ax == "Y":
                    flagpole.append(k.box(f"Step2Brass_{zz:.3f}_{ax}{sgn:+d}", (0.0, sgn * ww * 0.5, zz),
                                          (ww - 0.02, 0.006, 0.008), "brass", bevel=0.0015, seg=1))
                else:
                    flagpole.append(k.box(f"Step2Brass_{zz:.3f}_{ax}{sgn:+d}", (sgn * ww * 0.5, 0.0, zz),
                                          (0.006, ww - 0.02, 0.008), "brass", bevel=0.0015, seg=1))
    # pedestal skirt, shaft, cap molding
    flagpole.append(k.box("FlagPedSkirt", (0.0, 0.0, 0.515), (0.78, 0.78, 0.070), "ext_concrete_washed",
                          bevel=0.010, seg=2))
    flagpole.append(k.box("FlagPed", (0.0, 0.0, 0.805), (0.68, 0.68, 0.560), "ext_concrete_washed",
                          bevel=0.012, seg=2))
    flagpole.append(k.box("FlagPedCap", (0.0, 0.0, 1.115), (0.78, 0.78, 0.070), "ext_concrete_washed",
                          bevel=0.012, seg=2))
    # corner pilasters + recessed panel frames on the four pedestal faces
    for sx in (-1, 1):
        for sy in (-1, 1):
            flagpole.append(k.box(f"FlagPedPilaster_{sx:+d}{sy:+d}", (sx * 0.312, sy * 0.312, 0.805),
                                  (0.056, 0.056, 0.560), "ext_concrete_washed", bevel=0.008, seg=1))
    for si, (ax, sgn) in enumerate((("Y", -1), ("Y", 1), ("X", -1), ("X", 1))):
        off = sgn * 0.342
        if ax == "Y":
            AD.rect_ring(k, flagpole, f"PedPanel_{si}", 0.0, off, 0.805, 0.510, 0.430, 0.018, 0.010,
                         "ext_concrete_washed", bevel=0.003, seg=1, side="Y")
            AD.rect_ring(k, flagpole, f"PedPanelShadow_{si}", 0.0, off, 0.805, 0.470, 0.390, 0.012, 0.006,
                         "steel_dark", bevel=0.0, seg=1, side="Y")
        else:
            AD.rect_ring(k, flagpole, f"PedPanel_{si}", off, 0.0, 0.805, 0.510, 0.430, 0.018, 0.010,
                         "ext_concrete_washed", bevel=0.003, seg=1, side="X")
            AD.rect_ring(k, flagpole, f"PedPanelShadow_{si}", off, 0.0, 0.805, 0.470, 0.390, 0.012, 0.006,
                         "steel_dark", bevel=0.0, seg=1, side="X")
    # brass dedication plaque on front (-Y) face with rivets and frame
    AD.label_plate(k, flagpole, "FlagPlaqueFrame", (0.0, -0.360, 0.815), (0.42, 0.25), mat="b1_corroded_steel",
                   normal=(0, -1, 0), thickness=0.010, rivets=False)
    AD.label_plate(k, flagpole, "FlagPlaque", (0.0, -0.366, 0.815), (0.37, 0.20), mat="brass",
                   normal=(0, -1, 0), thickness=0.006, rivets=True, rivet_mat="brass")
    # inox mast base collar with 6 anchor bolts
    flagpole.append(k.lathe("FlagMastBase", [
        (0.0, 1.148), (0.150, 1.148), (0.156, 1.165), (0.150, 1.186), (0.112, 1.208),
        (0.084, 1.232), (0.070, 1.270), (0.0, 1.270)
    ], (0.0, 0.0, 0.0), "inox_brushed", seg=18))
    for bi in range(6):
        a = bi * math.tau / 6.0
        bx, by = math.cos(a) * 0.126, math.sin(a) * 0.126
        flagpole.append(k.cyl(f"MastBolt_{bi}", (bx, by, 1.168), (bx, by, 1.184), 0.013, "brass", seg=6))
        AD.screw(k, flagpole, f"MastBoltScr_{bi}", (bx, by, 1.184), (0, 0, 1), mat="steel_dark", r=0.007,
                 h=0.003, slot_mat="steel", seg=8)
    # tapered stainless mast with three stepped joint sleeves + halyard cleat and pulley
    flagpole.append(k.cyl("FlagMast", (0.0, 0.0, 1.240), (0.0, 0.0, 8.600), 0.055, "inox_brushed", seg=16, r2=0.028))
    for jz, jr in ((3.38, 0.051), (5.72, 0.044), (7.62, 0.036)):
        flagpole.append(k.cyl(f"MastJoint_{jz:.2f}", (0.0, 0.0, jz - 0.035), (0.0, 0.0, jz + 0.035), jr,
                              "satin_inox", seg=16))
        flagpole.append(k.cyl(f"MastJointLip_{jz:.2f}", (0.0, 0.0, jz - 0.006), (0.0, 0.0, jz + 0.006),
                              jr + 0.004, "satin_inox", seg=16))
    # halyard pulley truck + finial
    flagpole.append(k.cyl("FlagTruck", (0.0, 0.0, 8.545), (0.0, 0.0, 8.615), 0.048, "inox_brushed", seg=14))
    flagpole.append(k.box("FlagPulleyBlock", (0.0, 0.045, 8.560), (0.028, 0.060, 0.070), "satin_inox",
                          bevel=0.006, seg=1))
    flagpole.append(k.cyl("FlagPulleyWheel", (-0.014, 0.068, 8.548), (0.014, 0.068, 8.548), 0.024, "steel_dark", seg=14))
    flagpole.append(k.sphere("FlagFinial", (0.0, 0.0, 8.668), (0.105, 0.105, 0.105), "brass", seg=16, rings=10))
    flagpole.append(k.cyl("FlagFinialNeck", (0.0, 0.0, 8.612), (0.0, 0.0, 8.640), 0.022, "brass", seg=12))
    # halyard lines running down to brass cleat at 1.42m
    for line_i, dx in enumerate((-0.008, 0.008)):
        flagpole.append(k.pipe(f"Halyard_{line_i}", [
            (dx, 0.066 if line_i == 0 else 0.072, 8.548), (dx, 0.075, 4.8),
            (dx, 0.075, 1.55), (dx, 0.050, 1.42)
        ], 0.0035, "plastic_ivory", res=2))
    flagpole.append(k.box("HalyardCleatBase", (0.0, 0.056, 1.420), (0.030, 0.020, 0.090), "brass", bevel=0.004, seg=1))
    for cz in (1.402, 1.438):
        flagpole.append(k.cyl(f"HalyardCleatHorn_{cz:.3f}", (-0.062, 0.082, cz), (0.062, 0.082, cz), 0.010,
                              "brass", seg=8))
        flagpole.append(k.cyl(f"HalyardCleatPost_{cz:.3f}", (0.0, 0.060, cz), (0.0, 0.082, cz), 0.009, "brass", seg=8))

    # ------------------------------------------------------------------------------------
    # 3. BulletinVitrine — Glass-front public notice vitrine on steel legs (2.36w x 2.42h)
    # ------------------------------------------------------------------------------------
    vitrine = []
    for sx in (-0.98, 0.98):
        vitrine.append(k.box(f"VitFooting_{sx:+.2f}", (sx, 0.0, 0.040), (0.22, 0.22, 0.080), "ext_concrete_washed",
                             bevel=0.010, seg=2))
        vitrine.append(k.box(f"VitBasePlate_{sx:+.2f}", (sx, 0.0, 0.090), (0.17, 0.17, 0.020), "b1_corroded_steel",
                             bevel=0.004, seg=1))
        for ax in (-1, 1):
            for ay in (-1, 1):
                AD.screw(k, vitrine, f"VitBaseBolt_{sx:+.2f}_{ax:+d}{ay:+d}", (sx + ax * 0.060, ay * 0.060, 0.100),
                         (0, 0, 1), mat="steel_dark", r=0.008, h=0.004, slot_mat="steel", seg=8)
        vitrine.append(k.box(f"VitPost_{sx:+.2f}", (sx, 0.0, 1.190), (0.09, 0.09, 2.180), "b1_corroded_steel",
                             bevel=0.006, seg=2))
        # post collar rings at 1/3 heights + capital plate under roof
        for cz in (0.86, 1.92):
            vitrine.append(k.box(f"VitPostRing_{sx:+.2f}_{cz:.2f}", (sx, 0.0, cz), (0.108, 0.108, 0.036),
                                 "b1_corroded_steel", bevel=0.004, seg=1))
        vitrine.append(k.box(f"VitCapital_{sx:+.2f}", (sx, 0.0, 2.255), (0.15, 0.15, 0.030), "b1_corroded_steel",
                             bevel=0.004, seg=1))
        # diagonal knee braces under case
        for sy in (-1, 1):
            vitrine.append(k.pipe(f"VitBrace_{sx:+.2f}_{sy:+d}", [
                (sx, sy * 0.045, 0.86), (sx, sy * 0.19, 0.952)
            ], 0.012, "b1_corroded_steel", res=3))
    # sloped corrugated roof with ridge cap, eave gutters and three rafters
    roof_tilt = math.radians(8)
    vitrine.append(k.box("VitRoof", (0.0, 0.0, 2.345), (2.36, 0.64, 0.060), "zinc_sheet_corrugated",
                         bevel=0.006, seg=1, rot=(roof_tilt, 0, 0)))
    vitrine.append(k.cyl("VitRoofRidge", (-1.18, 0.0, 2.392), (1.18, 0.0, 2.392), 0.030, "b1_corroded_steel", seg=10))
    for rx in (-1.05, -0.35, 0.35, 1.05):
        vitrine.append(k.box(f"VitRafter_{rx:+.2f}", (rx, 0.0, 2.303), (0.045, 0.56, 0.028), "b1_corroded_steel",
                             bevel=0.004, seg=1, rot=(roof_tilt, 0, 0)))
    # front and back eave gutters
    for sy, sgn in ((-0.345, -1), (0.345, 1)):
        vitrine.append(k.box(f"VitGutter_{sgn:+d}", (0.0, sy, 2.298 - 0.003 * sgn), (2.32, 0.046, 0.036),
                             "b1_corroded_steel", bevel=0.006, seg=1))
        for ex in (-1.13, 1.13):
            vitrine.append(k.box(f"VitGutterEnd_{sgn:+d}_{ex:+.2f}", (ex, sy, 2.300), (0.014, 0.050, 0.042),
                                 "b1_corroded_steel", bevel=0.003, seg=1))
    # downpipe drop on the outer face of +X post
    vitrine.append(k.pipe("VitDownpipe", [
        (1.040, -0.330, 2.290), (1.040, -0.330, 2.220), (1.045, -0.150, 2.160),
        (1.045, 0.010, 2.070), (1.045, 0.060, 1.850), (1.045, 0.060, 0.160), (1.045, 0.115, 0.095)
    ], 0.017, "b1_corroded_steel", res=4))
    for sz in (0.46, 1.24, 1.98):
        vitrine.append(k.box(f"VitPipeClamp_{sz:.2f}", (1.010, 0.052, sz), (0.040, 0.030, 0.020), "satin_inox",
                             bevel=0.003, seg=1))
    # timber case carcass: back board, side walls, roof cornice, sill ledge and stepped door frame
    vitrine.append(k.box("VitCase", (0.0, 0.0, 1.560), (1.92, 0.100, 1.220), "ext_ironwood_wet", bevel=0.008, seg=2))
    vitrine.append(k.box("VitBackBoard", (0.0, 0.060, 1.560), (1.84, 0.024, 1.140), "ext_ironwood_wet",
                         bevel=0.005, seg=1))
    for px in (-0.88, -0.44, 0.0, 0.44, 0.88):
        vitrine.append(k.box(f"VitBackPlank_{px:+.2f}", (px, 0.050, 1.560), (0.014, 0.008, 1.120),
                             "ext_ironwood_wet", bevel=0.003, seg=1))
    vitrine.append(k.box("VitCornice", (0.0, -0.010, 2.188), (2.02, 0.170, 0.060), "ext_ironwood_wet",
                         bevel=0.010, seg=2))
    vitrine.append(k.box("VitSill", (0.0, -0.020, 0.940), (2.00, 0.190, 0.052), "ext_ironwood_wet",
                         bevel=0.010, seg=2))
    for sx in (-0.965, -0.330, 0.330, 0.965):
        vitrine.append(k.box(f"VitStile_{sx:+.3f}", (sx, -0.062, 1.560), (0.050, 0.030, 1.180), "ext_ironwood_wet",
                             bevel=0.006, seg=1))
    for sz in (0.985, 2.135):
        vitrine.append(k.box(f"VitRail_{sz:.3f}", (0.0, -0.062, sz), (1.960, 0.030, 0.050), "ext_ironwood_wet",
                             bevel=0.006, seg=1))
    # inner dark cork pinboard + pinned paper notices with coloured header bands
    vitrine.append(k.box("VitBacking", (0.0, -0.040, 1.560), (1.860, 0.016, 1.100), "cloth_olive", bevel=0.002))
    notices = (
        (-0.64, 1.76, 0.44, 0.32, "paper"), (-0.16, 1.80, 0.40, 0.24, "kraft"),
        (0.34, 1.75, 0.30, 0.38, "paper"), (0.70, 1.74, 0.28, 0.34, "kraft"),
        (-0.54, 1.34, 0.52, 0.26, "paper"), (0.06, 1.33, 0.44, 0.28, "paper"),
        (0.58, 1.36, 0.36, 0.22, "kraft"),
    )
    for ni, (nx, nz, nw, nh, nmat) in enumerate(notices):
        vitrine.append(k.box(f"NoticeSheet_{ni}", (nx, -0.052, nz), (nw, 0.006, nh), nmat, bevel=0.001, seg=1))
        vitrine.append(k.box(f"NoticeHeader_{ni}", (nx, -0.056, nz + nh * 0.5 - 0.030), (nw - 0.020, 0.004, 0.042),
                             "enamel_red" if ni % 3 == 0 else ("plastic_blue" if ni % 3 == 1 else "bio_green"),
                             bevel=0.0008, seg=1))
        for tx in (-nw * 0.5 + 0.025, nw * 0.5 - 0.025):
            AD.rivet(k, vitrine, f"NoticePin_{ni}_{tx:+.2f}", (nx + tx, -0.058, nz + nh * 0.5 - 0.014),
                     (0, -1, 0), mat="brass", r=0.006, h=0.005, seg=8)
    # glazed door panes + rubber gasket beads
    for gx, gw in ((-0.325, 0.590), (0.0, 0.600), (0.325, 0.590)):
        vitrine.append(k.box(f"VitGlass_{gx:+.2f}", (gx, -0.070, 1.560), (gw - 0.012, 0.008, 1.060),
                             "Glass", bevel=0.0))
        AD.rect_ring(k, vitrine, f"VitGasket_{gx:+.2f}", gx, -0.064, 1.560, gw, 1.072, 0.010, 0.008,
                     "rubber", bevel=0.002, seg=1, side="Y")
    # door hinges on -X stile, cam lock + pull on +X stile
    for hz in (1.12, 1.56, 2.00):
        AD.hinge(k, vitrine, f"VitHinge_{hz:.2f}", (-0.985, -0.080, hz), axis="Z", length=0.075,
                 leaf_dir=(1, 0, 0), knuckle_r=0.007, leaf_w=0.022, leaf_t=0.004, mat="satin_inox",
                 pin_mat="brass", knuckles=3, face_dir=(0, -1, 0))
    vitrine.append(k.box("VitLockPlate", (0.930, -0.080, 1.560), (0.040, 0.012, 0.095), "satin_inox",
                         bevel=0.004, seg=1))
    vitrine.append(k.cyl("VitLockBarrel", (0.930, -0.086, 1.560), (0.930, -0.100, 1.560), 0.014, "satin_inox", seg=14))
    vitrine.append(k.box("VitLockKey", (0.930, -0.101, 1.552), (0.004, 0.002, 0.016), "plastic_black", bevel=0.0, seg=1))
    vitrine.append(k.pipe("VitPull", [
        (0.700, -0.080, 1.610), (0.700, -0.108, 1.610), (0.700, -0.108, 1.510), (0.700, -0.080, 1.510)
    ], 0.008, "satin_inox", res=4))

    # ------------------------------------------------------------------------------------
    # 4. MedicalWasteBinSet — Paired 120L wheeled clinical waste bins (Yellow biohazard + Green domestic)
    # ------------------------------------------------------------------------------------
    bins = []
    for bx, knd in ((-0.38, "yellow_hazard"), (0.38, "bio_green")):
        # moulded tapered body + lower skirt + foot pads
        bins.append(k.box(f"BinBody_{bx:+.2f}", (bx, 0.0, 0.490), (0.480, 0.520, 0.800), knd, bevel=0.020, seg=2))
        bins.append(k.box(f"BinBodyLip_{bx:+.2f}", (bx, 0.0, 0.872), (0.520, 0.560, 0.048), knd, bevel=0.012, seg=1))
        bins.append(k.box(f"BinSkirt_{bx:+.2f}", (bx, 0.0, 0.105), (0.500, 0.540, 0.070), knd, bevel=0.010, seg=1))
        # vertical reinforcement ribs on front (-Y) and sides (±X)
        for rx in (-0.14, 0.14):
            bins.append(k.box(f"BinRibF_{bx:+.2f}_{rx:+.2f}", (bx + rx, -0.262, 0.480), (0.030, 0.014, 0.690),
                              knd, bevel=0.005, seg=1))
        for sx in (-1, 1):
            for ry in (-0.15, 0.15):
                bins.append(k.box(f"BinRibS_{bx:+.2f}_{sx:+d}_{ry:+.2f}", (bx + sx * 0.242, ry, 0.480),
                                  (0.014, 0.030, 0.690), knd, bevel=0.005, seg=1))
        # lid with overhanging rain lip, ribbed stiffeners, pull handle and hinge barrels at rear
        bins.append(k.box(f"BinLid_{bx:+.2f}", (bx, 0.0, 0.935), (0.540, 0.590, 0.075), knd, bevel=0.016, seg=2))
        bins.append(k.box(f"BinLidCrown_{bx:+.2f}", (bx, 0.0, 0.972), (0.430, 0.470, 0.020), knd, bevel=0.008, seg=1))
        bins.append(k.pipe(f"BinLidHandle_{bx:+.2f}", [
            (bx - 0.115, -0.215, 0.985), (bx - 0.100, -0.265, 1.020), (bx + 0.100, -0.265, 1.020),
            (bx + 0.115, -0.215, 0.985)
        ], 0.012, "plastic_black", res=4))
        for hx in (-0.16, 0.16):
            bins.append(k.cyl(f"BinLidHinge_{bx:+.2f}_{hx:+.2f}", (bx + hx - 0.030, 0.292, 0.902),
                              (bx + hx + 0.030, 0.292, 0.902), 0.016, "plastic_black", seg=10))
        # front foot pedal with linkage bar
        bins.append(k.box(f"BinPedal_{bx:+.2f}", (bx, -0.285, 0.070), (0.220, 0.070, 0.022), "steel_dark",
                          bevel=0.006, seg=1, rot=(math.radians(-10), 0, 0)))
        bins.append(k.pipe(f"BinPedalLink_{bx:+.2f}", [
            (bx, -0.255, 0.080), (bx, -0.268, 0.180), (bx, -0.252, 0.360), (bx, -0.262, 0.560)
        ], 0.007, "steel_dark", res=3))
        for fx in (-0.18, 0.18):
            bins.append(k.box(f"BinFrontFoot_{bx:+.2f}_{fx:+.2f}", (bx + fx, -0.200, 0.040), (0.055, 0.070, 0.075),
                              "rubber", bevel=0.008, seg=1))
        # rear wheels with treaded tire, steel hub, axle & hex cap
        for wx in (-0.25, 0.25):
            cx = bx + wx
            bins.append(k.cyl(f"BinWheel_{bx:+.2f}_{wx:+.2f}", (cx - 0.022, 0.250, 0.095), (cx + 0.022, 0.250, 0.095),
                              0.095, "rubber", seg=18))
            bins.append(k.cyl(f"BinWheelHub_{bx:+.2f}_{wx:+.2f}", (cx - 0.026, 0.250, 0.095),
                              (cx + 0.026, 0.250, 0.095), 0.042, "steel_dark", seg=12))
            bins.append(k.cyl(f"BinWheelCap_{bx:+.2f}_{wx:+.2f}", (cx + (0.026 if wx > 0 else -0.026), 0.250, 0.095),
                              (cx + (0.038 if wx > 0 else -0.038), 0.250, 0.095), 0.016, "steel_dark", seg=6))
        bins.append(k.cyl(f"BinAxle_{bx:+.2f}", (bx - 0.285, 0.250, 0.095), (bx + 0.285, 0.250, 0.095), 0.012,
                          "steel_dark", seg=10))
        # side lifting trunnions
        for sx in (-1, 1):
            bins.append(k.cyl(f"BinTrunnion_{bx:+.2f}_{sx:+d}", (bx + sx * 0.245, 0.060, 0.760),
                              (bx + sx * 0.285, 0.060, 0.760), 0.022, "plastic_black", seg=10))
        # liner bag rim band and clinical label plate on front
        bins.append(k.box(f"BinLinerBand_{bx:+.2f}", (bx, 0.0, 0.846), (0.526, 0.566, 0.016), "rubber",
                          bevel=0.003, seg=1))
        AD.label_plate(k, bins, f"BinLabelFrame_{bx:+.2f}", (bx, -0.263, 0.670), (0.255, 0.175),
                       mat="plastic_black", normal=(0, -1, 0), thickness=0.004, rivets=False)
        AD.label_plate(k, bins, f"BinLabel_{bx:+.2f}", (bx, -0.268, 0.670), (0.225, 0.145), mat="paper",
                       normal=(0, -1, 0), thickness=0.003, rivets=True, rivet_mat="brass")
        bins.append(k.box(f"BinLabelBand_{bx:+.2f}", (bx, -0.272, 0.722), (0.215, 0.003, 0.032),
                          "enamel_red" if knd == "yellow_hazard" else "bio_green", bevel=0.0, seg=1))
        bins.append(k.box(f"BinLabelMark_{bx:+.2f}", (bx, -0.272, 0.650), (0.062, 0.003, 0.062),
                          "enamel_red" if knd == "yellow_hazard" else "bio_green", bevel=0.004, seg=1,
                          rot=(0, math.radians(45), 0)))

    # ------------------------------------------------------------------------------------
    # 5. BikeRack — Galvanized tubular bicycle/motorbike wheel-slot rack (3.0m)
    # ------------------------------------------------------------------------------------
    bikerack = []
    for ry in (-0.28, 0.28):
        bikerack.append(k.cyl(f"RackBase_{ry:+.2f}", (-1.45, ry, 0.030), (1.45, ry, 0.030), 0.022,
                              "ext_galv_zinc", seg=12))
        for ex in (-1.45, 1.45):
            bikerack.append(k.cyl(f"RackBaseCap_{ry:+.2f}_{ex:+.2f}", (ex - 0.014, ry, 0.030),
                                  (ex + 0.014, ry, 0.030), 0.027, "plastic_black", seg=10))
    bikerack.append(k.cyl("RackSpine", (-1.42, 0.0, 0.028), (1.42, 0.0, 0.028), 0.017, "ext_galv_zinc", seg=10))
    for i in range(6):
        rx = -1.25 + i * 0.50
        bikerack.append(k.pipe(f"RackLoop_{i}", [
            (rx - 0.060, -0.280, 0.020), (rx - 0.060, -0.280, 0.300), (rx - 0.040, -0.160, 0.500),
            (rx - 0.040, 0.160, 0.500), (rx + 0.060, 0.280, 0.300), (rx + 0.060, 0.280, 0.020)
        ], 0.015, "ext_galv_zinc", res=4))
        # foot flange plates with two anchor bolts per leg + saddle clamps
        for sx in (-1, 1):
            fx, fy = rx + sx * 0.060, sx * 0.280
            bikerack.append(k.box(f"RackFoot_{i}_{sx:+d}", (fx, fy, 0.008), (0.075, 0.075, 0.014), "ext_galv_zinc",
                                  bevel=0.003, seg=1))
            for ax in (-0.022, 0.022):
                AD.screw(k, bikerack, f"RackAnchor_{i}_{sx:+d}_{ax:+.3f}", (fx, fy + ax, 0.015), (0, 0, 1),
                         mat="steel_dark", r=0.006, h=0.005, slot_mat="steel", seg=8)
            bikerack.append(k.box(f"RackSaddle_{i}_{sx:+d}", (fx, fy, 0.036), (0.052, 0.046, 0.036),
                                  "ext_galv_zinc", bevel=0.004, seg=1))
        # centre cross-tie between base rails
        bikerack.append(k.cyl(f"RackTie_{i}", (rx, -0.28, 0.030), (rx, 0.28, 0.030), 0.012, "ext_galv_zinc", seg=8))
        # yellow reflective safety sleeve on the leading leg
        bikerack.append(k.cyl(f"RackReflect_{i}", (rx - 0.060, -0.280, 0.360), (rx - 0.060, -0.280, 0.430),
                              0.0175, "yellow_hazard", seg=10))
        # rubber wheel stop bung on spine
        bikerack.append(k.box(f"RackStop_{i}", (rx, 0.0, 0.060), (0.036, 0.050, 0.036), "rubber", bevel=0.006, seg=1))

    # ------------------------------------------------------------------------------------
    # 6. WallDownspout — 4.0m galvanized exterior rainwater downspout + brackets + splash shoe
    # ------------------------------------------------------------------------------------
    downspout = []
    # galvanized pipe with rolled joint collars and top collector flange
    downspout.append(k.cyl("SpoutPipe", (0.0, -0.060, 0.320), (0.0, -0.060, 4.000), 0.048, "ext_galv_zinc", seg=16))
    for jz in (1.14, 2.04, 2.94, 3.66):
        downspout.append(k.cyl(f"SpoutSleeve_{jz:.2f}", (0.0, -0.060, jz - 0.036), (0.0, -0.060, jz + 0.036),
                               0.0525, "ext_galv_zinc", seg=16))
        for ez in (-0.036, 0.036):
            downspout.append(k.cyl(f"SpoutSleeveBead_{jz:.2f}_{ez:+.3f}", (0.0, -0.060, jz + ez - 0.006),
                                   (0.0, -0.060, jz + ez + 0.006), 0.056, "ext_galv_zinc", seg=16))
    # top outlet flange / rainwater head collar
    downspout.append(k.lathe("SpoutTopFlange", [
        (0.0, 3.985), (0.062, 3.985), (0.078, 3.968), (0.086, 3.950), (0.080, 3.938), (0.052, 3.958), (0.0, 3.962)
    ], (0.0, -0.060, 0.0), "ext_galv_zinc", seg=18))
    for bi in range(4):
        a = bi * math.tau / 4.0 + math.pi / 4.0
        AD.screw(k, downspout, f"SpoutTopScrew_{bi}", (math.cos(a) * 0.066, -0.060 + math.sin(a) * 0.066, 3.972),
                 (math.cos(a), math.sin(a), 0.6), mat="steel_dark", r=0.0055, h=0.004, slot_mat="steel", seg=8)
    # wall brackets: wall plate with plugs/screws, standoff arm, band clamp around pipe
    for bi, bz in enumerate((0.90, 2.20, 3.50)):
        downspout.append(k.box(f"SpoutWallPlate_{bi}", (0.0, -0.010, bz), (0.170, 0.020, 0.058),
                               "b1_corroded_steel", bevel=0.004, seg=1))
        downspout.append(k.box(f"SpoutStandOff_{bi}", (0.0, -0.032, bz), (0.044, 0.046, 0.034),
                               "b1_corroded_steel", bevel=0.005, seg=1))
        downspout.append(k.box(f"SpoutBandEar{bi}", (0.0, -0.046, bz), (0.116, 0.020, 0.028),
                               "b1_corroded_steel", bevel=0.004, seg=1))
        downspout.append(k.cyl(f"SpoutBand_{bi}", (0.0, -0.060, bz - 0.015), (0.0, -0.060, bz + 0.015),
                               0.0535, "b1_corroded_steel", seg=16))
        for sx in (-0.060, 0.060):
            AD.screw(k, downspout, f"SpoutWallScrew_{bi}_{sx:+.3f}", (sx, -0.020, bz), (0, -1, 0),
                     mat="steel_dark", r=0.0075, h=0.005, slot_mat="steel", seg=8)
            downspout.append(k.box(f"SpoutWallPlug_{bi}_{sx:+.3f}", (sx, -0.017, bz), (0.022, 0.016, 0.036),
                                   "rubber", bevel=0.003, seg=1))
        # band tightening bolt
        AD.screw(k, downspout, f"SpoutBandBolt_{bi}", (0.0, -0.112, bz), (0, -1, 0), mat="steel_dark",
                 r=0.007, h=0.006, slot_mat="steel", seg=8)
    # inspection cleanout plate on front of pipe
    downspout.append(k.box("SpoutCleanoutPlate", (0.0, -0.109, 0.640), (0.086, 0.010, 0.094),
                           "b1_corroded_steel", bevel=0.005, seg=2))
    AD.rect_ring(k, downspout, "SpoutCleanoutRim", 0.0, -0.1145, 0.640, 0.076, 0.084, 0.008, 0.004,
                 "b1_corroded_steel", bevel=0.0015, seg=1, side="Y")
    for sx in (-0.028, 0.028):
        for sz in (0.612, 0.668):
            AD.screw(k, downspout, f"SpoutCleanoutScr_{sx:+.3f}_{sz:.3f}", (sx, -0.115, sz), (0, -1, 0),
                     mat="steel_dark", r=0.0055, h=0.0026, slot_mat="steel", seg=8)
    # bottom swept elbow with bend collar, outlet shoe and concrete splash block
    downspout.append(k.pipe("SpoutElbow", [
        (0.0, -0.060, 0.340), (0.0, -0.060, 0.230), (0.0, -0.068, 0.170),
        (0.0, -0.100, 0.118), (0.0, -0.165, 0.090), (0.0, -0.240, 0.078)
    ], 0.048, "ext_galv_zinc", res=5))
    downspout.append(k.cyl("SpoutBendCollar", (0.0, -0.070, 0.208), (0.0, -0.076, 0.158), 0.053, "ext_galv_zinc", seg=16))
    downspout.append(k.cyl("SpoutOutletShoe", (0.0, -0.236, 0.078), (0.0, -0.262, 0.066), 0.058, "ext_galv_zinc", seg=18))
    downspout.append(k.cyl("SpoutOutletRim", (0.0, -0.256, 0.068), (0.0, -0.262, 0.066), 0.052, "steel_dark", seg=18))
    for gi in range(4):
        downspout.append(k.box(f"SpoutStrainer_{gi}", (-0.030 + gi * 0.020, -0.263, 0.068),
                               (0.006, 0.010, 0.086), "steel_dark", bevel=0.001, seg=1,
                               rot=(0, 0.4, 0)))
    downspout.append(k.box("SpoutSplashBlock", (0.0, -0.170, 0.016), (0.300, 0.250, 0.032), "ext_concrete_washed",
                           bevel=0.010, seg=2))
    downspout.append(k.box("SpoutSplashChannel", (0.0, -0.190, 0.028), (0.130, 0.190, 0.016), "ext_concrete_washed",
                           bevel=0.006, seg=1))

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
