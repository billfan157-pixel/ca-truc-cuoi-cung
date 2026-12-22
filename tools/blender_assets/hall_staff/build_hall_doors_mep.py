"""Kit A (Part 2): Reusable Hospital Doors, Safety, Wayfinding & MEP Fixtures (Blender 4.5 LTS).

Produces Cycles-baked B (2005 operational) / R (2012 abandoned) PBR assets:
  1. CTCC_ENV_StaffCrossDoorFrame    - Molded 1987 ironwood passage casing wrapping x=[1.2..2.4], z=7.50
                                       cleanly on BOTH HALL & STAFF faces + stainless threshold + hinges.
  2. CTCC_ENV_StaffCrossDoor         - Upgraded 0.94 x 2.18m ironwood & frosted-glass staff door leaf
                                       w/ overhead closer, kickplates, curved anti-snag hospital levers.
  3. CTCC_ENV_EmergencyDoorFrame     - Heavy 1.40 x 2.20m institutional ER doorway frame + stainless
                                       jamb bumpers + ribbed stretcher threshold ramp (Door A & Door B!).
  4. CTCC_ENV_EmergencySwingDoorLeaf - Upgraded 0.692 x 2.18m sage-enamel & satin-inox ER swing door
                                       leaf w/ rounded gasketed porthole, tubular crash bars & rubber edge.
  5. CTCC_PROP_EmergencyLightBox     - Upgraded extruded anodized-aluminum hanging CẤP CỨU lightbox
                                       w/ ceiling flanges, suspension rods, electrical flex & louver vents.
  6. CTCC_PROP_PASpeaker             - Upgraded slanted ironwood/cream-enamel corridor PA intercom box
                                       w/ woven acoustic mesh, 9 louvers, volume knob & full riser conduit.
  7. CTCC_PROP_FireExtinguisher      - Upgraded Vietnamese PCCC MFZ4 fire extinguisher + printed label +
                                       yellowed 2005 inspection tag + pressure dial + fire alarm bell/box!
  8. CTCC_HALL_WayfindingAndMEP      - Reusable corridor fittings (separate parts):
                                       FloorMapBoard, BladeSign, HandSanitizer, BreakerPanel, WallVentGrille.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.path.insert(0, str(HERE.parent))
sys.path.insert(0, str(HERE.parent / "loc02"))
sys.path.insert(0, str(HERE.parent / "loc03"))

import hero_lib as H  # noqa: E402
import hall_staff_lib as HS  # noqa: E402
import aaa_detail_lib as AD  # noqa: E402


# --------------------------------------------------------------------------------------
# 1. CTCC_ENV_StaffCrossDoorFrame (Wraps FULL 1.40m spine x=[1.10 STAFF .. 2.50 HALL], z=[6.98..8.02], H=2.22m!)
#    Placed at (1.80, 0, 7.50), yaw=0: passage runs along X (-0.70 STAFF face to +0.70 HALL face),
#    architraves & terrazzo plinths sit PROUD on both STAFF (x=1.086) and HALL (x=2.514) wall faces!
#    Clear opening width along Y in [-0.484..+0.484] (0.968m clear inside jamb liners).
# --------------------------------------------------------------------------------------
def build_staff_cross_door_frame():
    objs = []
    # Exact spine thickness: STAFF wall face x=1.10 (-0.70) to HALL wall face x=2.50 (+0.70) -> 1.40m + 1.2cm proud!
    depth = 1.424
    half_d = depth * 0.5
    open_w = 1.04
    h = 2.22
    jamb_t = 0.036

    # Deep interior ironwood reveal jamb linings (South Y=-0.502, North Y=+0.502) + Overhead soffit lining
    for sy in (-1, 1):
        jy = sy * (open_w * 0.5 - jamb_t * 0.5)
        objs.append(H.box(f"PassageJamb_{sy}", (0.0, jy, h * 0.5), (depth, jamb_t, h), "wood", bevel=0.004, grain="Z"))
        # Stainless lower jamb kick-guards inside passage (clean horizontal brushing!)
        objs.append(H.box(f"PassageGuard_{sy}", (0.0, jy - sy * (jamb_t * 0.5 + 0.003), 0.16),
                          (depth - 0.04, 0.006, 0.30), "satin_inox", bevel=0.0015, grain="X"))
    objs.append(H.box("PassageHeader", (0.0, 0.0, h - 0.018), (depth, open_w, 0.036), "wood", bevel=0.004, grain="Y"))

    # Door stop rabbet strip at HALL side (local X = +0.525 -> world x = 2.325, cleanly behind door leaf at x = 2.36!)
    # Plus continuous black EPDM rubber perimeter acoustic/draft door stop gasket seated along the stop edge!
    for sy in (-1, 1):
        stop_y = sy * (open_w * 0.5 - jamb_t - 0.009)
        objs.append(H.box(f"StopStrip_{sy}", (0.524, stop_y, h * 0.5),
                          (0.028, 0.018, h - 0.032), "wood_light", bevel=0.002, grain="Z"))
        objs.append(H.box(f"StopGasket_{sy}", (0.539, stop_y, h * 0.5),
                          (0.007, 0.010, h - 0.042), "rubber", bevel=0.0015))
    objs.append(H.box("StopTop", (0.524, 0.0, h - 0.045), (0.028, open_w - jamb_t * 2, 0.018), "wood_light", bevel=0.002, grain="Y"))
    objs.append(H.box("StopGasketTop", (0.539, 0.0, h - 0.045), (0.007, open_w - jamb_t * 2 - 0.02, 0.010), "rubber", bevel=0.0015))

    # Molded stepped outer architrave casings + grounded terrazzo plinths sitting PROUD on BOTH HALL (x=2.514) & STAFF (x=1.086)!
    for sx, tag in ((-1, "STAFF"), (1, "HALL")):
        ax = sx * (half_d + 0.002)
        for sy in (-1, 1):
            # Terrazzo plinth block at floor (z = 0..0.145) cleanly grounding architrave to floor tiles!
            objs.append(H.box(f"ArchPlinth_{tag}_{sy}", (ax + sx * 0.004, sy * (open_w * 0.5 + 0.040), 0.0725),
                              (0.038, 0.104, 0.145), "terrazzo_dark", bevel=0.005))
            # Molded vertical architrave leg resting cleanly atop terrazzo plinth (z = 0.145..2.22)
            objs.append(H.box(f"ArchSide_{tag}_{sy}", (ax, sy * (open_w * 0.5 + 0.038), 0.145 + (h - 0.145) * 0.5),
                              (0.032, 0.094, h - 0.145), "wood_light", bevel=0.005, grain="Z"))
            # Inner ogee step bead framing the passage corner cleanly
            objs.append(H.box(f"ArchStep_{tag}_{sy}", (ax + sx * 0.008, sy * (open_w * 0.5 + 0.006), 0.145 + (h - 0.145) * 0.5),
                              (0.022, 0.024, h - 0.145), "wood", bevel=0.003, grain="Z"))
        # Header lintel architrave + stepped cap crown
        objs.append(H.box(f"ArchTop_{tag}", (ax, 0.0, h + 0.052), (0.034, open_w + 0.190, 0.104), "wood_light", bevel=0.005, grain="Y"))
        objs.append(H.box(f"ArchCrown_{tag}", (ax + sx * 0.010, 0.0, h + 0.112), (0.050, open_w + 0.224, 0.024), "wood", bevel=0.004, grain="Y"))

    # Unified beveled brushed-stainless saddle threshold at HALL doorway edge (local X = +0.54..+0.72 -> world x = 2.34..2.52!)
    # Replaces duplicate overlapping CH01DoorSill; spans cleanly beneath door sweep & out flush with HALL tile edge!
    objs.append(H.box("StaffDoorThreshold", (0.625, 0.0, 0.006), (0.200, open_w - 0.030, 0.012), "satin_inox", bevel=0.0045, grain="Y"))
    for rx in (-0.064, -0.022, 0.022, 0.064):
        objs.append(H.box(f"ThreshRib_{rx:.3f}", (0.625 + rx, 0.0, 0.013), (0.008, open_w - 0.070, 0.003), "rubber", bevel=0.0008))
    # Flush beveled brass threshold transition strip cleanly at STAFF wall face (local X = -0.695 -> world x = 1.105!)
    objs.append(H.box("StaffEntryBrassStrip", (-0.695, 0.0, 0.0045), (0.085, open_w - 0.030, 0.009), "brass", bevel=0.003, grain="Y"))

    # 3 Articulated heavy brass butt hinges mounted visibly on HALL South jamb reveal (local X = +0.562, Y = -0.474 -> world 2.362, 7.026!)
    for k, hz in enumerate((0.28, 1.08, 1.88)):
        # Jamb mounting mortise plate + 3 recessed screw heads
        objs.append(H.box(f"StaffHingePlate_{k}", (0.585, -0.482, hz), (0.048, 0.006, 0.112), "brass", bevel=0.0015))
        for sz in (-0.036, 0.0, 0.036):
            objs.append(H.cyl(f"StaffHingeScrew_{k}_{sz:.3f}", (0.588, -0.483, hz + sz), (0.588, -0.477, hz + sz), 0.0042, "steel_dark", seg=8))
        # Cylindrical hinge barrel + top/bottom finials
        objs.append(H.cyl(f"StaffFrameHinge_{k}", (0.564, -0.472, hz - 0.056), (0.564, -0.472, hz + 0.056), 0.0105, "brass", seg=14))
        objs.append(H.cyl(f"StaffHingeCapT_{k}", (0.564, -0.472, hz + 0.055), (0.564, -0.472, hz + 0.066), 0.0125, "brass", seg=14))
        objs.append(H.cyl(f"StaffHingeCapB_{k}", (0.564, -0.472, hz - 0.066), (0.564, -0.472, hz - 0.055), 0.0125, "brass", seg=14))
    # Brass mortise strike plate inset cleanly on North HALL latch jamb (Y = +0.482, Z = 1.02)
    objs.append(H.box("StaffStrikePlate", (0.562, 0.481, 1.02), (0.032, 0.006, 0.155), "brass", bevel=0.0015))
    objs.append(H.box("StaffStrikeSlot", (0.562, 0.480, 1.04), (0.016, 0.009, 0.032), "plastic_black", bevel=0.0))

    return objs


# --------------------------------------------------------------------------------------
# 2. CTCC_ENV_StaffCrossDoor (Upgraded hero 0.94 x 2.18m hardwood & frosted-glass leaf)
#    Pivot at hinge edge X=0, Y=0, Z=0; extends along +X to 0.94m!
# --------------------------------------------------------------------------------------
def build_staff_cross_door():
    opaque = []
    glass = []
    w, h, t = 0.94, 2.18, 0.046
    stile = 0.112
    inner_w = w - stile * 2

    # Molded ironwood stiles & rails (latch stile uses localized hand-touch wear shader around lever height!)
    opaque.append(H.box("SCD_HingeStile", (stile * 0.5, 0.0, h * 0.5), (stile, t, h), "wood", bevel=0.004, grain="Z"))
    opaque.append(H.box("SCD_LatchStile", (w - stile * 0.5, 0.0, h * 0.5), (stile, t, h), "door_wood_touch", bevel=0.004, grain="Z"))
    opaque.append(H.box("SCD_BotRail", (w * 0.5, 0.0, 0.150), (inner_w + 0.01, t, 0.26), "wood", bevel=0.004, grain="X"))
    opaque.append(H.box("SCD_MidRail", (w * 0.5, 0.0, 1.05), (inner_w + 0.01, t, 0.16), "door_wood_touch", bevel=0.004, grain="X"))
    opaque.append(H.box("SCD_TopRail", (w * 0.5, 0.0, h - 0.085), (inner_w + 0.01, t, 0.17), "wood", bevel=0.004, grain="X"))

    # Bottom anodized aluminum carrier & EPDM vulcanized rubber acoustic sweep seal (closes floor-threshold gap cleanly!)
    opaque.append(H.box("SCD_SweepCarrier", (w * 0.5, 0.0, 0.024), (w - 0.004, t + 0.004, 0.022), "anodized_alu", bevel=0.002, grain="X"))
    opaque.append(H.box("SCD_SweepRubber", (w * 0.5, 0.0, 0.010), (w - 0.008, 0.012, 0.014), "rubber", bevel=0.001))

    # Lower recessed & raised beveled timber panel (z = 0.28..0.97)
    opaque.append(H.box("SCD_LowPanelBack", (w * 0.5, 0.0, 0.625), (inner_w - 0.01, t * 0.44, 0.69), "wood_light", bevel=0.003, grain="Z"))
    opaque.append(H.box("SCD_LowPanelRaise", (w * 0.5, 0.0, 0.625), (inner_w - 0.09, t * 0.78, 0.58), "wood", bevel=0.008, seg=2, grain="Z"))

    # Upper recessed frosted wired-glass observation pane (z = 1.13..2.01) + wooden glazing beads, rubber seals & cross muntins
    glass.append(H.box("SCD_Glass", (w * 0.5, 0.0, 1.57), (inner_w - 0.02, 0.010, 0.88), "FrostedGlass", bevel=0.0))
    opaque.append(H.box("SCD_MuntinH", (w * 0.5, 0.0, 1.57), (inner_w, 0.030, 0.028), "wood", bevel=0.003, grain="X"))
    opaque.append(H.box("SCD_MuntinV", (w * 0.5, 0.0, 1.57), (0.028, 0.024, 0.88), "wood", bevel=0.003, grain="Z"))
    for s in (-1, 1):
        opaque.append(H.box(f"SCD_BeadTop_{s}", (w * 0.5, s * 0.014, 2.00), (inner_w, 0.014, 0.020), "wood_light", bevel=0.002, grain="X"))
        opaque.append(H.box(f"SCD_BeadBot_{s}", (w * 0.5, s * 0.014, 1.14), (inner_w, 0.014, 0.020), "wood_light", bevel=0.002, grain="X"))
        opaque.append(H.box(f"SCD_GlassSealBot_{s}", (w * 0.5, s * 0.007, 1.150), (inner_w - 0.01, 0.005, 0.008), "rubber", bevel=0.0005))
        opaque.append(H.box(f"SCD_GlassSealTop_{s}", (w * 0.5, s * 0.007, 1.990), (inner_w - 0.01, 0.005, 0.008), "rubber", bevel=0.0005))

    # Brushed satin-inox stretcher kickplates (horizontal grain="X", seated cleanly above sweep!), push escutcheons, brass cylinder & curved anti-snag levers
    hx, hz = w - 0.088, 1.02
    opaque.append(H.box("SCD_LatchPlate", (w + 0.001, 0.0, hz), (0.004, 0.024, 0.175), "satin_inox", bevel=0.001))
    opaque.append(H.box("SCD_LatchBolt", (w + 0.008, 0.0, hz + 0.022), (0.014, 0.014, 0.024), "brass", bevel=0.002))
    for s in (-1, 1):
        ey = s * (t * 0.5 + 0.004)
        opaque.append(H.box(f"SCD_Kick_{s}", (w * 0.5, ey, 0.180), (w - 0.044, 0.005, 0.28), "satin_inox", bevel=0.0015, grain="X"))
        for rx in (0.06, w * 0.5, w - 0.06):
            for rz in (0.065, 0.295):
                opaque.append(H.cyl(f"SCD_KickScrew_{s}_{rx:.2f}_{rz:.2f}",
                                    (rx, ey, rz), (rx, ey + s * 0.004, rz), 0.0035, "steel_dark", seg=8))
        opaque.append(H.box(f"SCD_Esc_{s}", (hx, ey, hz - 0.022), (0.048, 0.008, 0.215), "satin_inox", bevel=0.003, grain="Z"))
        opaque.append(H.cyl(f"SCD_Cyl_{s}", (hx, ey, hz - 0.082), (hx, ey + s * 0.007, hz - 0.082), 0.012, "brass", seg=14))
        opaque.append(H.pipe(f"SCD_Lever_{s}", [
            (hx, ey, hz), (hx, ey + s * 0.056, hz), (hx - 0.128, ey + s * 0.056, hz), (hx - 0.128, ey + s * 0.016, hz)
        ], 0.010, "satin_inox", res=4))

    # Overhead hydraulic door closer + scissor arm on STAFF side (-Y) & 3 brass hinge leaves
    opaque.append(H.box("SCD_CloserBox", (0.24, -t * 0.5 - 0.026, h - 0.082), (0.20, 0.044, 0.052), "anodized_alu", bevel=0.005))
    opaque.append(H.pipe("SCD_CloserArm", [
        (0.18, -t * 0.5 - 0.030, h - 0.052), (0.30, -t * 0.5 - 0.145, h + 0.008), (0.38, -t * 0.5 - 0.020, h + 0.028)
    ], 0.0075, "steel_dark", res=3))
    for k, hz_p in enumerate((0.28, 1.08, 1.88)):
        opaque.append(H.box(f"SCD_HingeLeaf_{k}", (0.026, -t * 0.5 - 0.002, hz_p), (0.048, 0.005, 0.105), "brass", bevel=0.001))
        opaque.append(H.box(f"SCD_HingeEdge_{k}", (-0.002, 0.0, hz_p), (0.006, t - 0.008, 0.105), "brass", bevel=0.001))

    return {"LeafBody": opaque, "LeafGlass": glass}


# --------------------------------------------------------------------------------------
# 3. CTCC_ENV_EmergencyDoorFrame (Heavy 1.40 x 2.20m ER portal casing for Door A & Door B!)
#    Origin at bottom center (0, 0, 0) -> placed at (4.0, 0, 16.0) & (0.05, 0, 16.0), yaw=0!
# --------------------------------------------------------------------------------------
def build_emergency_door_frame():
    objs = []
    w, h, wall_t = 1.40, 2.20, 0.25
    jamb_w = 0.072

    # Heavy enameled-steel/ironwood outer jambs + deep wall reveal casings + stainless stretcher bumper guards
    k_er = AD.Kit("hero")
    for s in (-1, 1):
        jx = s * (w * 0.5 + jamb_w * 0.5)
        objs.append(H.box(f"ERF_JambCore_{s}", (jx, 0.0, h * 0.5 + 0.035), (jamb_w, wall_t, h + 0.07), "er_door_sage", bevel=0.006, seg=2))
        objs.append(H.box(f"ERF_JambGasket_{s}", (s * (w * 0.5 - 0.002), 0.0, h * 0.5), (0.006, 0.024, h - 0.02), "rubber", bevel=0.001))
        for sy in (-1, 1):
            objs.append(H.box(f"ERF_Architrave_{s}_{sy}", (s * (w * 0.5 + 0.056), sy * (wall_t * 0.5 + 0.011), h * 0.5 + 0.048),
                              (0.095, 0.024, h + 0.096), "er_door_sage", bevel=0.005, seg=2))
            for gz in (0.14, 0.48, 0.82, 1.16):
                AD.screw(k_er, objs, f"ERF_GuardScr_{s}_{sy}_{gz:.2f}", (s * (w * 0.5 + 0.036), sy * (wall_t * 0.5 + 0.007), gz),
                         (0, sy, 0), mat="steel_dark", r=0.0045, h=0.002, slot_mat="satin_inox", seg=8)
        # Tall brushed satin-inox stretcher bumper guards wrapping lower 1.25m of jambs!
        objs.append(H.box(f"ERF_JambGuard_{s}", (s * (w * 0.5 + 0.036), 0.0, 0.62), (0.080, wall_t + 0.012, 1.24), "er_kick_inox", bevel=0.004, seg=2))
        objs.append(H.box(f"ERF_JambCap_{s}", (s * (w * 0.5 + 0.036), 0.0, 1.244), (0.084, wall_t + 0.016, 0.010), "rubber", bevel=0.002))

    # Heavy header lintel box & stepped architrave header trim (both sides!) + corner gusset plates
    objs.append(H.box("ERF_HeaderCore", (0.0, 0.0, h + 0.036), (w + jamb_w * 2, wall_t, 0.072), "er_door_sage", bevel=0.006, seg=2))
    for sy in (-1, 1):
        objs.append(H.box(f"ERF_HeaderTrim_{sy}", (0.0, sy * (wall_t * 0.5 + 0.012), h + 0.052),
                          (w + 0.21, 0.026, 0.096), "er_door_sage", bevel=0.006, seg=2))
        objs.append(H.box(f"ERF_HeaderCap_{sy}", (0.0, sy * (wall_t * 0.5 + 0.018), h + 0.104),
                          (w + 0.24, 0.036, 0.022), "anodized_alu", bevel=0.003))
        for hx in (-0.64, 0.0, 0.64):
            AD.screw(k_er, objs, f"ERF_HeadScr_{sy}_{hx:+.2f}", (hx, sy * (wall_t * 0.5 + 0.025), h + 0.052),
                     (0, sy, 0), mat="steel_dark", r=0.0045, h=0.002, slot_mat="satin_inox", seg=8)

    # Twin recessed overhead spring-closer housing blocks w/ pivot screws
    for s in (-1, 1):
        objs.append(H.box(f"ERF_TopPivot_{s}", (s * (w * 0.5 - 0.10), 0.0, h - 0.010), (0.18, 0.072, 0.022), "satin_inox", bevel=0.003))
        for dx in (-0.06, 0.06):
            AD.screw(k_er, objs, f"ERF_PivScr_{s}_{dx:+.2f}", (s * (w * 0.5 - 0.10) + dx, 0.0, h - 0.021), (0, 0, -1), mat="steel_dark", r=0.004, h=0.0018, seg=8)

    # Ribbed brushed-stainless hospital stretcher ramp threshold plate (flush Z=0..0.015) + countersunk hex screws
    objs.append(H.box("ERF_ThresholdBase", (0.0, 0.0, 0.007), (w + 0.02, 0.24, 0.014), "satin_inox", bevel=0.005, seg=2))
    for ky in (-0.068, -0.034, 0.0, 0.034, 0.068):
        objs.append(H.box(f"ERF_ThreshRib_{ky:.3f}", (0.0, ky, 0.015), (w - 0.03, 0.009, 0.003), "steel_dark", bevel=0.001))
    for tx in (-0.58, -0.20, 0.20, 0.58):
        for ty in (-0.095, 0.095):
            AD.screw(k_er, objs, f"ERF_ThreshScr_{tx:+.2f}_{ty:+.3f}", (tx, ty, 0.014), (0, 0, 1), mat="steel_dark", r=0.0042, h=0.0016, seg=8)

    return objs


# --------------------------------------------------------------------------------------
# 4. CTCC_ENV_EmergencySwingDoorLeaf (0.692 x 2.18m heavy swinging Vietnamese ER door leaf)
#    Pivot at hinge edge X=0, Y=0, Z=0 -> spans X in [0..0.692]!
#    Paired cleanly in Unity: Leaf 1 at x=0.004 yaw=0, Leaf 2 at x=1.396 yaw=180 -> ZERO gaps!
# --------------------------------------------------------------------------------------
def build_emergency_swing_door_leaf():
    opaque = []
    glass = []
    w, h, t = 0.692, 2.18, 0.052

    # Clean institutional sage-green enameled steel door body (NO ugly blotchy red splats!)
    # Lower panel (0..1.10), Top rail (1.92..2.18), Hinge stile (0..0.155), Meeting stile (0.535..0.692)
    opaque.append(H.box("ERL_LowerPanel", (w * 0.5, 0.0, 0.55), (w, t, 1.10), "er_door_sage", bevel=0.005))
    opaque.append(H.box("ERL_TopRail", (w * 0.5, 0.0, 2.05), (w, t, 0.26), "er_door_sage", bevel=0.005))
    opaque.append(H.box("ERL_HingeStile", (0.078, 0.0, 1.51), (0.156, t, 0.82), "er_door_sage", bevel=0.005))
    opaque.append(H.box("ERL_MeetStile", (w - 0.078, 0.0, 1.51), (0.156, t, 0.82), "er_door_sage", bevel=0.005))

    # Heavy brushed satin-inox stretcher kickplates on both faces (Z = 0.02..0.90) with perimeter rivets + bottom rubber sweep!
    k_erl = AD.Kit("hero")
    opaque.append(H.box("ERL_BottomSweep", (w * 0.5, 0.0, 0.012), (w - 0.008, 0.014, 0.018), "rubber", bevel=0.001))
    for sy in (-1, 1):
        ky = sy * (t * 0.5 + 0.003)
        opaque.append(H.box(f"ERL_KickPlate_{sy}", (w * 0.5, ky, 0.46), (w - 0.04, 0.006, 0.88), "er_kick_inox", bevel=0.002, seg=2))
        for rx in (0.055, w * 0.35, w * 0.65, w - 0.055):
            for rz in (0.06, 0.46, 0.86):
                AD.screw(k_erl, opaque, f"ERL_Rivet_{sy}_{rx:.2f}_{rz:.2f}", (rx, ky + sy * 0.003, rz),
                         (0, sy, 0), mat="steel_dark", r=0.0042, h=0.002, slot_mat="satin_inox", seg=8)

    # Heavy black vulcanized rubber meeting-edge safety astragal bumper along X = w
    opaque.append(H.box("ERL_MeetRubber", (w - 0.004, 0.0, 1.09), (0.018, t + 0.004, 2.16), "rubber_ribbed", bevel=0.004))

    # Classic recessed hospital porthole viewing window with rounded-corner neoprene glazing gasket, clamp screws + frosted safety glass
    win_cx, win_cz = w * 0.5, 1.51
    win_w, win_h = 0.34, 0.78
    opaque.append(H.box("ERL_GasketTop", (win_cx, 0.0, win_cz + win_h * 0.5), (win_w + 0.04, t + 0.014, 0.036), "rubber", bevel=0.008, seg=2))
    opaque.append(H.box("ERL_GasketBot", (win_cx, 0.0, win_cz - win_h * 0.5), (win_w + 0.04, t + 0.014, 0.036), "rubber", bevel=0.008, seg=2))
    for sx in (-1, 1):
        opaque.append(H.box(f"ERL_GasketSide_{sx}", (win_cx + sx * (win_w * 0.5 + 0.008), 0.0, win_cz),
                            (0.036, t + 0.014, win_h + 0.02), "rubber", bevel=0.008, seg=2))
    for sy in (-1, 1):
        AD.rect_ring(k_erl, opaque, f"ERL_GlazeBead_{sy:+d}", win_cx, sy * (t * 0.5 + 0.008), win_cz, win_w + 0.032, win_h + 0.032, 0.016, 0.008, "satin_inox", bevel=0.002, seg=1, side="Y")
        for gx in (win_cx - win_w * 0.5, win_cx + win_w * 0.5):
            for gz in (win_cz - win_h * 0.36, win_cz, win_cz + win_h * 0.36):
                AD.screw(k_erl, opaque, f"ERL_GlazeScr_{sy:+d}_{gx:.2f}_{gz:.2f}", (gx, sy * (t * 0.5 + 0.012), gz),
                         (0, sy, 0), mat="steel_dark", r=0.0036, h=0.0016, seg=8)
    glass.append(H.box("ERL_PortholeGlass", (win_cx, 0.0, win_cz), (win_w - 0.01, 0.012, win_h - 0.01), "FrostedGlass", bevel=0.0))

    # Heavy tubular brushed-stainless horizontal stretcher push crash bars + bolted flange escutcheons on both faces!
    for sy in (-1, 1):
        py = sy * (t * 0.5 + 0.004)
        bar_y = sy * (t * 0.5 + 0.056)
        opaque.append(H.pipe(f"ERL_CrashBar_{sy}", [
            (0.095, py, 1.02), (0.095, bar_y, 1.02), (w - 0.095, bar_y, 1.02), (w - 0.095, py, 1.02)
        ], 0.016, "er_kick_inox", res=6))
        for fx in (0.095, w - 0.095):
            opaque.append(H.cyl(f"ERL_BarFlange_{sy}_{fx:.2f}", (fx, py - sy * 0.002, 1.02), (fx, py + sy * 0.008, 1.02), 0.032, "steel_dark", seg=16))
            for k in range(3):
                a = k * math.tau / 3.0 + 0.5
                AD.screw(k_erl, opaque, f"ERL_BarBolt_{sy}_{fx:.2f}_{k}", (fx + math.cos(a) * 0.022, py + sy * 0.008, 1.02 + math.sin(a) * 0.022),
                         (0, sy, 0), mat="satin_inox", r=0.0035, h=0.0018, seg=8)

    # 3 Heavy double-action brass/steel hospital spring hinges + leaf plates w/ screws along X = 0
    for hz in (0.30, 1.10, 1.88):
        opaque.append(H.cyl(f"ERL_SpringHinge_{hz:.2f}", (0.004, 0.0, hz - 0.068), (0.004, 0.0, hz + 0.068), 0.017, "satin_inox", seg=16))
        opaque.append(H.cyl(f"ERL_HingeCapT_{hz:.2f}", (0.004, 0.0, hz + 0.066), (0.004, 0.0, hz + 0.078), 0.019, "brass", seg=16))
        opaque.append(H.cyl(f"ERL_HingeCapB_{hz:.2f}", (0.004, 0.0, hz - 0.078), (0.004, 0.0, hz - 0.066), 0.019, "brass", seg=16))
        for sy in (-1, 1):
            opaque.append(H.box(f"ERL_HingeLeaf_{hz:.2f}_{sy}", (0.036, sy * (t * 0.5 + 0.003), hz), (0.056, 0.005, 0.118), "satin_inox", bevel=0.001))
            for dz in (-0.038, 0.038):
                AD.screw(k_erl, opaque, f"ERL_HingeScr_{hz:.2f}_{sy}_{dz:+.3f}", (0.044, sy * (t * 0.5 + 0.006), hz + dz), (0, sy, 0), mat="steel_dark", r=0.0036, h=0.0016, seg=8)

    return {"ERDoorBody": opaque, "ERDoorGlass": glass}


# --------------------------------------------------------------------------------------
# 5. CTCC_PROP_EmergencyLightBox (Upgraded anodized aluminum hanging CẤP CỨU lightbox)
#    Origin at center (0,0,0) -> placed at (4.0 / 0.05, 2.94, 15.84); ceiling is at Z=+0.66!
# --------------------------------------------------------------------------------------
def build_emergency_lightbox():
    body = []
    glow = []

    bw, bd, bh = 1.18, 0.145, 0.39
    # Extruded anodized aluminum perimeter housing frame (4 mitered rails + corner brackets)
    body.append(H.box("ELB_CaseTop", (0.0, 0.0, bh * 0.5 - 0.016), (bw, bd, 0.032), "anodized_alu", bevel=0.005))
    body.append(H.box("ELB_CaseBot", (0.0, 0.0, -bh * 0.5 + 0.016), (bw, bd, 0.032), "anodized_alu", bevel=0.005))
    for sx in (-1, 1):
        body.append(H.box(f"ELB_CaseSide_{sx}", (sx * (bw * 0.5 - 0.016), 0.0, 0.0), (0.032, bd, bh - 0.05), "anodized_alu", bevel=0.005))
        # Side heat-dissipation cooling louver slots
        for kz in (-0.08, -0.04, 0.0, 0.04, 0.08):
            body.append(H.box(f"ELB_Vent_{sx}_{kz:.2f}", (sx * (bw * 0.5 + 0.001), 0.0, kz), (0.005, 0.078, 0.010), "steel_dark", bevel=0.001))
        # Riveted corner angle brackets
        for sz in (-1, 1):
            body.append(H.box(f"ELB_Corner_{sx}_{sz}", (sx * (bw * 0.5 - 0.018), 0.0, sz * (bh * 0.5 - 0.018)),
                              (0.044, bd + 0.008, 0.044), "steel_dark", bevel=0.003))

    # Recessed aluminum front/back acrylic bezel lip framing the glowing red face
    for sy in (-1, 1):
        fy = sy * (bd * 0.5 - 0.008)
        body.append(H.box(f"ELB_BezelTop_{sy}", (0.0, fy, bh * 0.5 - 0.030), (bw - 0.04, 0.016, 0.020), "steel_dark", bevel=0.002))
        body.append(H.box(f"ELB_BezelBot_{sy}", (0.0, fy, -bh * 0.5 + 0.030), (bw - 0.04, 0.016, 0.020), "steel_dark", bevel=0.002))
        glow.append(H.box(f"ELB_GlowFace_{sy}", (0.0, sy * (bd * 0.5 - 0.005), 0.0), (bw - 0.07, 0.012, bh - 0.072), "CrimsonGlow", bevel=0.001))

    # Twin ceiling suspension steel rods + top ceiling flange rosettes + knurled lock nuts + flexible electrical feed conduit!
    for rx in (-0.42, 0.42):
        body.append(H.cyl(f"ELB_Rod_{rx:.2f}", (rx, 0.0, bh * 0.5), (rx, 0.0, 0.66), 0.0095, "satin_inox", seg=12))
        body.append(H.cyl(f"ELB_BoxNut_{rx:.2f}", (rx, 0.0, bh * 0.5 - 0.004), (rx, 0.0, bh * 0.5 + 0.020), 0.020, "brass", seg=8))
        body.append(H.cyl(f"ELB_CeilFlange_{rx:.2f}", (rx, 0.0, 0.642), (rx, 0.0, 0.664), 0.042, "anodized_alu", seg=16))
    body.append(H.pipe("ELB_PowerFlex", [
        (0.0, 0.0, bh * 0.5), (0.0, 0.0, 0.36), (0.045, 0.02, 0.52), (0.0, 0.0, 0.66)
    ], 0.008, "rubber", res=4))
    body.append(H.cyl("ELB_CableGland", (0.0, 0.0, bh * 0.5 - 0.004), (0.0, 0.0, bh * 0.5 + 0.024), 0.016, "brass", seg=12))

    return {"LightBoxBody": body, "LightBoxGlow": glow}


# --------------------------------------------------------------------------------------
# 6. CTCC_PROP_PASpeaker (Upgraded hospital corridor PA intercom broadcast box!)
#    Back at Y=0, grille faces -Y tilted slightly downward.
#    Placed at (5.50, 2.62, 3.35), yaw=90 -> faces -X into HALL; conduit rises Z=+0.55 to y=3.17m!
# --------------------------------------------------------------------------------------
def build_pa_speaker():
    objs = []
    tilt = math.radians(8.5)

    # Slanted dovetailed varnished ironwood speaker cabinet (0.30w x 0.14d x 0.22h)
    objs.append(H.box("PA_Cabinet", (0.0, -0.068, 0.0), (0.30, 0.135, 0.22), "wood", bevel=0.007, seg=2, rot=(tilt, 0, 0), grain="X"))
    # Recessed cream-enamel front frame bezel + woven dark acoustic grille cloth backing
    objs.append(H.box("PA_FrontBezel", (0.0, -0.132, -0.008), (0.275, 0.016, 0.195), "pa_cream", bevel=0.004, rot=(tilt, 0, 0)))
    objs.append(H.box("PA_ClothBaffle", (0.0, -0.136, -0.009), (0.246, 0.008, 0.166), "acoustic_cloth", bevel=0.0, rot=(tilt, 0, 0)))
    # 9 Crisp angled cream-enamel acoustic louver slats + central vertical reinforcing rib
    for k in range(9):
        sz = -0.072 + k * 0.018
        objs.append(H.box(f"PA_Slat_{k}", (0.0, -0.141 - sz * 0.15, sz - 0.008),
                          (0.244, 0.012, 0.0075), "pa_cream", bevel=0.0015, rot=(math.radians(-16), 0, 0)))
    objs.append(H.box("PA_CenterRib", (0.0, -0.142, -0.009), (0.010, 0.012, 0.168), "pa_cream", bevel=0.0015, rot=(tilt, 0, 0)))

    # Small riveted brass speaker serial emblem at bottom center bezel
    objs.append(H.box("PA_Badge", (0.0, -0.130, -0.096), (0.056, 0.006, 0.016), "brass", bevel=0.0015, rot=(tilt, 0, 0)))

    # Side rotary transformer impedance/volume attenuator dial (+X side) + rear steel wall bracket
    objs.append(H.cyl("PA_VolPlate", (0.149, -0.062, -0.025), (0.156, -0.062, -0.025), 0.020, "satin_inox", seg=16))
    objs.append(H.cyl("PA_VolKnob", (0.154, -0.062, -0.025), (0.172, -0.062, -0.025), 0.012, "plastic_black", seg=14, bevel=0.002))
    objs.append(H.box("PA_WallBracket", (0.0, -0.006, 0.0), (0.22, 0.012, 0.16), "steel_dark", bevel=0.002))

    # Galvanized electrical conduit riser rising cleanly +0.55m into overhead east-wall ConduitRun (y=3.17m) — ZERO floating wire!
    objs.append(H.pipe("PA_ConduitRiser", [
        (0.085, -0.032, 0.095), (0.085, -0.020, 0.16), (0.085, -0.020, 0.555)
    ], 0.0085, "galv_conduit", res=4))
    objs.append(H.box("PA_ConduitClamp", (0.085, -0.018, 0.34), (0.034, 0.024, 0.016), "satin_inox", bevel=0.002))
    return objs


# --------------------------------------------------------------------------------------
# 7. CTCC_PROP_FireExtinguisher (Hero PCCC MFZ4 Extinguisher + Wall Cradle + Fire Alarm Bell!)
#    Back at Y=+0.095, front faces -Y. Placed at (2.60, 0.95, 5.66), yaw=180 -> back against West wall x=2.50, faces +X!
#    Matches CH01_EXTINGUISHER description: yellowed 2005 inspection tag + brighter metal under strap!
# --------------------------------------------------------------------------------------
def build_fire_extinguisher():
    objs = []

    # Heavy riveted wall-mounted steel backing plate & cradle bracket (mounts at Y=+0.092 against wall!)
    objs.append(H.box("PCCC_BackPlate", (0.0, 0.088, 0.44), (0.25, 0.014, 0.88), "breaker_grey", bevel=0.004))
    for sx in (-0.098, 0.098):
        for sz in (0.05, 0.83):
            objs.append(H.cyl(f"PCCC_MountBolt_{sx:.2f}_{sz:.2f}", (sx, 0.082, sz), (sx, 0.074, sz), 0.006, "satin_inox", seg=8))

    # Lower tank foot cradle shelf + protective steel retention strap (around Z=0.29m)
    objs.append(H.box("PCCC_FootRest", (0.0, 0.022, -0.008), (0.145, 0.135, 0.014), "steel_dark", bevel=0.003))
    objs.append(H.box("PCCC_StrapBack", (0.0, 0.075, 0.295), (0.175, 0.024, 0.036), "satin_inox", bevel=0.002))
    strap_pts = [
        (-0.082, 0.072, 0.295), (-0.084, -0.020, 0.295), (-0.055, -0.072, 0.295),
        (0.0, -0.084, 0.295), (0.055, -0.072, 0.295), (0.084, -0.020, 0.295), (0.082, 0.072, 0.295)
    ]
    objs.append(H.pipe("PCCC_RetainStrap", strap_pts, 0.0075, "satin_inox", res=4))
    # Brighter protected red-steel ring right beneath retention strap (CH01_EXTINGUISHER tactile clue!)
    objs.append(H.cyl("PCCC_BrightBand", (0.0, 0.0, 0.268), (0.0, 0.0, 0.292), 0.0792, "plastic_red", seg=28, cap=False))

    # Seamless red-enameled CO2/ABC powder steel cylinder (Ø15.8cm x 51cm)
    objs.append(H.lathe("PCCC_Tank", [
        (0.0, 0.0), (0.072, 0.0), (0.0785, 0.016), (0.0785, 0.395),
        (0.068, 0.442), (0.036, 0.478), (0.024, 0.492), (0.024, 0.512), (0.0, 0.512)
    ], (0.0, 0.0, 0.0), "pccc_red", seg=32))
    # Bottom black rubber protective foot ring
    objs.append(H.cyl("PCCC_BottomRing", (0.0, 0.0, -0.001), (0.0, 0.0, 0.028), 0.0802, "rubber", seg=28))

    # Crisp printed Vietnamese PCCC instruction wrap label (cylindrical PRINT UV around tank front -Y!)
    lbl = H.cyl("PCCC_WrapLabel", (0.0, 0.0, 0.115), (0.0, 0.0, 0.262), 0.0796, "print:pccc_extinguisher_label", seg=32, cap=False)
    H.set_cylindrical_print_uv(lbl, 0.115, 0.262, angle_offset=math.pi)
    objs.append(lbl)

    # Brass valve neck assembly, safety pin & pull ring, pressure gauge dial & black steel squeeze levers
    objs.append(H.cyl("PCCC_ValveNeck", (0.0, 0.0, 0.508), (0.0, 0.0, 0.562), 0.018, "brass", seg=16))
    objs.append(H.cyl("PCCC_ValveNut", (0.0, 0.0, 0.505), (0.0, 0.0, 0.524), 0.025, "brass", seg=6))
    objs.append(H.pipe("PCCC_CarryHandle", [(0.0, 0.0, 0.540), (-0.065, 0.0, 0.532), (-0.105, 0.0, 0.518)], 0.0075, "steel_dark", res=4))
    objs.append(H.pipe("PCCC_SqueezeLever", [(0.0, 0.0, 0.558), (-0.055, 0.0, 0.578), (-0.102, 0.0, 0.602)], 0.0075, "steel_dark", res=4))
    # Safety pull ring & wire lead seal
    ring_pts = [(-0.028 + 0.015 * math.cos(k * math.tau / 14), -0.022, 0.556 + 0.015 * math.sin(k * math.tau / 14)) for k in range(14)]
    objs.append(H.pipe("PCCC_SafetyRing", ring_pts, 0.0028, "satin_inox", res=3, cyclic=True))
    # Pressure gauge housing facing front (-Y)
    objs.append(H.cyl("PCCC_GaugeBody", (0.0, -0.016, 0.540), (0.0, -0.036, 0.540), 0.017, "satin_inox", seg=18))
    objs.append(H.cyl("PCCC_GaugeDial", (0.0, -0.034, 0.540), (0.0, -0.038, 0.540), 0.014, "enamel_white", seg=18))

    # Yellowed hanging PCCC 2005 inspection tag dangling on brass wire from valve neck (CH01_EXTINGUISHER clue!)
    objs.append(H.pipe("PCCC_TagWire", [(-0.015, -0.012, 0.522), (-0.048, -0.048, 0.478), (-0.064, -0.065, 0.445)], 0.0018, "brass", res=3))
    tag = H.box("PCCC_InspectTag", (-0.068, -0.068, 0.398), (0.064, 0.004, 0.094), "print:pccc_inspect_tag",
                bevel=0.001, rot=(math.radians(6), math.radians(-8), math.radians(18)))
    H.set_planar_print_uv(tag, axis="Y", uv_rect=(0.0, 0.0, 1.0, 1.0))
    objs.append(tag)

    # Curved ribbed rubber discharge hose & flared conical black discharge horn clipped to right side
    objs.append(H.pipe("PCCC_Hose", [
        (0.018, 0.0, 0.542), (0.076, -0.010, 0.525), (0.105, -0.022, 0.450),
        (0.108, -0.026, 0.250), (0.098, -0.022, 0.115)
    ], 0.009, "rubber_ribbed", res=4))
    objs.append(H.cyl("PCCC_NozzleHorn", (0.098, -0.022, 0.125), (0.094, -0.022, 0.022), 0.013, "plastic_black", seg=16, r2=0.028))

    # Iconic Vietnamese red circular fire alarm bell (chuông báo cháy) mounted on upper steel plate (Z=0.73m)!
    objs.append(H.cyl("PCCC_BellBase", (-0.045, 0.080, 0.73), (-0.045, 0.052, 0.73), 0.048, "steel_dark", seg=18))
    objs.append(H.lathe("PCCC_BellDome", [
        (0.0, 0.032), (0.042, 0.030), (0.064, 0.018), (0.072, 0.0), (0.068, -0.014), (0.062, -0.014)
    ], (-0.045, 0.048, 0.73), "pccc_red", seg=24, rot=(math.radians(90), 0, 0)))
    objs.append(H.cyl("PCCC_BellCap", (-0.045, 0.024, 0.73), (-0.045, 0.010, 0.73), 0.012, "brass", seg=12))
    # Red manual pull-box beside alarm bell (+X side, Z=0.73)
    objs.append(H.box("PCCC_PullBox", (0.066, 0.062, 0.73), (0.078, 0.042, 0.088), "pccc_red", bevel=0.005))
    objs.append(H.box("PCCC_PullGlass", (0.066, 0.040, 0.73), (0.056, 0.006, 0.058), "enamel_white", bevel=0.001))
    objs.append(H.cyl("PCCC_PullButton", (0.066, 0.040, 0.73), (0.066, 0.031, 0.73), 0.014, "plastic_black", seg=14))
    # Galvanized alarm conduit riser connecting cleanly up to West overhead ConduitRun (0.95 + 2.21 = 3.16m!)
    objs.append(H.cyl("PCCC_AlarmPipe", (0.0, 0.074, 0.86), (0.0, 0.074, 2.21), 0.0095, "galv_conduit", seg=12))
    for cz in (1.38, 1.92):
        objs.append(H.box(f"PCCC_PipeClamp_{cz:.2f}", (0.0, 0.076, cz), (0.036, 0.026, 0.018), "satin_inox", bevel=0.002))

    return objs


# --------------------------------------------------------------------------------------
# 8. CTCC_HALL_WayfindingAndMEP (5 reusable hospital corridor fittings as separate parts!)
#    All wall parts have back at X=0 and face +X (yaw=0 on West wall, yaw=180 on East wall).
#    BladeSign hangs from ceiling beam (origin at top mount Z=0, drops down to Z=-0.62m).
# --------------------------------------------------------------------------------------
def build_wayfinding_and_mep(only: str | None = None):
    k = AD.Kit("hero")
    # Part A: Framed Glass-Front Hospital Ground-Floor Directory & Evacuation Plan (1.06 x 0.78m)
    fmap = []
    if only in (None, "FloorMapBoard"):
        mw, mh = 1.06, 0.78
        # wall gasket shadow + solid back board
        fmap.append(k.box("FMap_WallGasket", (0.002, 0.0, 0.0), (0.004, mw, mh), "rubber", bevel=0.002, seg=1))
        fmap.append(k.box("FMap_Back", (0.012, 0.0, 0.0), (0.024, mw - 0.02, mh - 0.02), "wood", bevel=0.004, seg=2))
        # heavy stepped ironwood outer frame with mitred corners and inner sight reveal
        AD.rect_ring(k, fmap, "FMap_Frame", 0.040, 0.0, 0.0, 1.08, 0.80, 0.052, 0.036,
                     "wood_light", bevel=0.006, seg=1, side="X")
        AD.rect_ring(k, fmap, "FMap_SightBead", 0.040, 0.0, 0.0, 0.990, 0.710, 0.012, 0.022,
                     "wood_light", bevel=0.002, seg=1, side="X")
        mface = H.print_quad("FMap_Print", (0.0285, 0.0, 0.0), (mw - 0.094, mh - 0.094), axis="X", kind="print:hall_floor_map", facing=1)
        fmap.append(mface)
        # top cap, bottom sill rail and shadow reveals
        fmap.append(k.box("FMap_TopCap", (0.062, 0.0, mh * 0.5 + 0.022), (0.054, mw + 0.06, 0.028), "wood_light", bevel=0.006, seg=1))
        fmap.append(k.box("FMap_BotSill", (0.060, 0.0, -mh * 0.5 - 0.022), (0.058, mw + 0.06, 0.032), "wood_light", bevel=0.006, seg=1))
        for sz in (mh * 0.5 + 0.004, -mh * 0.5 - 0.004):
            AD.joint_reveal(k, fmap, f"FMap_CapReveal{sz:+.3f}", (0.064, -mw * 0.5 - 0.02, sz), (0.064, mw * 0.5 + 0.02, sz),
                            width=0.005, depth=0.003, mat="plastic_black", normal=(1, 0, 0))
        # brass corner blocks with countersunk screws
        for sy in (-1, 1):
            for sz in (-1, 1):
                cy, cz = sy * (mw * 0.5 - 0.020), sz * (mh * 0.5 - 0.020)
                fmap.append(k.box(f"FMap_Corner_{sy:+d}{sz:+d}", (0.061, cy, cz), (0.014, 0.058, 0.058),
                                  "brass", bevel=0.004, seg=1))
                AD.screw(k, fmap, f"FMap_CornerScr_{sy:+d}{sz:+d}", (0.068, cy, cz), (1, 0, 0),
                         mat="satin_inox", r=0.0055, h=0.0018, slot_mat="plastic_black", seg=10)
        # top title plaque
        AD.label_plate(k, fmap, "FMap_TitlePlaque", (0.090, 0.0, mh * 0.5 + 0.022), (0.30, 0.017),
                       mat="plastic_ivory", normal=(1, 0, 0), thickness=0.0015, rivets=True, rivet_mat="brass")
        # lock cylinder + cam catch on latch side, twin barrel hinges on hinge side
        fmap.append(k.cyl("FMap_LockBarrel", (0.052, mw * 0.5 + 0.014, 0.0), (0.073, mw * 0.5 + 0.014, 0.0),
                          0.013, "brass", seg=14, bevel=0.002))
        fmap.append(k.cyl("FMap_LockFace", (0.073, mw * 0.5 + 0.014, 0.0), (0.076, mw * 0.5 + 0.014, 0.0),
                          0.010, "satin_inox", seg=14))
        fmap.append(k.box("FMap_KeySlot", (0.077, mw * 0.5 + 0.014, -0.002), (0.002, 0.004, 0.016),
                          "plastic_black", bevel=0.0, seg=1))
        fmap.append(k.box("FMap_CamLever", (0.075, mw * 0.5 - 0.006, 0.018), (0.008, 0.030, 0.008),
                          "brass", bevel=0.002, seg=1))
        for hz in (-0.25, 0.25):
            AD.hinge(k, fmap, f"FMap_Hinge_{hz:+.2f}", (0.040, -mw * 0.5 - 0.012, hz), axis="Z", length=0.070,
                     leaf_dir=(0, 1, 0), knuckle_r=0.007, leaf_w=0.020, leaf_t=0.004, mat="brass",
                     pin_mat="satin_inox", knuckles=3, face_dir=(1, 0, 0))
        # DEC-WORLD-20 close-up detail: top/bottom perimeter wall mounting ears + glass retainer clips + legend pins
        for sy in (-0.36, 0.0, 0.36):
            for sz in (-1, 1):
                fmap.append(k.box(f"FMap_WallTab_{sy:+.2f}_{sz:+d}", (0.008, sy, sz * (mh * 0.5 + 0.044)), (0.014, 0.048, 0.026), "satin_inox", bevel=0.002))
                AD.screw(k, fmap, f"FMap_WallTabScr_{sy:+.2f}_{sz:+d}", (0.015, sy, sz * (mh * 0.5 + 0.046)), (1, 0, 0), mat="steel_dark", r=0.0045, h=0.002, slot_mat="plastic_black", seg=8)
                AD.rivet(k, fmap, f"FMap_InnerPin_{sy:+.2f}_{sz:+d}", (0.056, sy, sz * (mh * 0.5 - 0.016)), (1, 0, 0), mat="brass", r=0.004, h=0.002, seg=8)

    # Part B: Hanging Double-Sided Corridor Directional Blade Sign (0.98w x 0.36h, drops from ceiling slab Z=0 down to Z=-0.80!)
    #         Geographically accurate dual prints: -Y faces South (seen heading North to ER), +Y faces North (seen heading South to Reception)!
    blade = []
    if only in (None, "BladeSign"):
        bw, bh = 0.98, 0.36
        bc_z = -0.62
        blade.append(k.box("Blade_Case", (0.0, 0.0, bc_z), (bw, 0.044, bh), "anodized_alu", bevel=0.008, seg=2))
        # extruded perimeter frame, proud of both printed faces
        blade.append(k.box("Blade_FrameT", (0.0, 0.0, bc_z + bh * 0.5 - 0.010), (bw + 0.008, 0.060, 0.026),
                           "anodized_alu", bevel=0.004, seg=1))
        blade.append(k.box("Blade_FrameB", (0.0, 0.0, bc_z - bh * 0.5 + 0.010), (bw + 0.008, 0.060, 0.026),
                           "anodized_alu", bevel=0.004, seg=1))
        for sx in (-1, 1):
            blade.append(k.box(f"Blade_FrameS_{sx:+d}", (sx * (bw * 0.5 - 0.006), 0.0, bc_z), (0.020, 0.060, bh - 0.030),
                               "anodized_alu", bevel=0.004, seg=1))
        for sx in (-1, 1):
            for sz in (-1, 1):
                ccx, ccz = sx * (bw * 0.5 - 0.006), bc_z + sz * (bh * 0.5 - 0.008)
                blade.append(k.box(f"Blade_Corner_{sx:+d}{sz:+d}", (ccx, 0.0, ccz),
                                   (0.038, 0.070, 0.034), "steel_dark", bevel=0.004, seg=1))
        for sy, flip, pkind in ((-1, False, "print:hall_blade_sign"), (1, True, "print:hall_blade_sign_south")):
            bf = H.print_quad(f"Blade_Face_{sy}", (0.0, sy * 0.024, bc_z), (bw - 0.04, bh - 0.04), axis="Y", kind=pkind, facing=sy, flip_u=flip)
            blade.append(bf)
            # countersunk frame screws on each printed face
            for sx, sz in ((-1, -1), (-1, 1), (1, -1), (1, 1)):
                AD.screw(k, blade, f"Blade_FrameScr_{sy:+d}_{sx:+d}{sz:+d}",
                         (sx * (bw * 0.5 - 0.020), sy * 0.031, bc_z + sz * (bh * 0.5 - 0.020)),
                         (0, sy, 0), mat="steel", r=0.0045, h=0.0016, slot_mat="plastic_black", seg=8)
                ccx, ccz = sx * (bw * 0.5 - 0.006), bc_z + sz * (bh * 0.5 - 0.008)
                AD.screw(k, blade, f"Blade_CornerScr_{sy:+d}_{sx:+d}{sz:+d}",
                         (ccx, sy * 0.037, ccz), (0, sy, 0), mat="steel", r=0.004,
                         h=0.0015, slot_mat="plastic_black", seg=8)
        # bottom drip rail + drain slots
        blade.append(k.box("Blade_DripRail", (0.0, 0.0, bc_z - bh * 0.5 - 0.010), (bw - 0.02, 0.058, 0.014),
                           "anodized_alu", bevel=0.003, seg=1))
        for dx in (-0.22, 0.22):
            blade.append(k.box(f"Blade_Drain_{dx:+.2f}", (dx, 0.0, bc_z - bh * 0.5 - 0.018), (0.030, 0.030, 0.003),
                               "plastic_black", bevel=0.0, seg=1))
        # ceiling plate, threaded rods, turnbuckle couplers and clevis brackets
        blade.append(k.box("Blade_CeilingPlate", (0.0, 0.0, -0.007), (0.46, 0.150, 0.014), "anodized_alu", bevel=0.003, seg=1))
        for ax, ay in ((-0.18, -0.050), (-0.18, 0.050), (0.18, -0.050), (0.18, 0.050)):
            AD.screw(k, blade, f"Blade_CeilBolt_{ax:+.2f}_{ay:+.2f}", (ax, ay, -0.014), (0, 0, -1),
                     mat="steel", r=0.005, h=0.0022, slot_mat="plastic_black", seg=8)
        for rx in (-0.34, 0.34):
            blade.append(k.cyl(f"Blade_Rod_{rx:.2f}", (rx, 0.0, bc_z + bh * 0.5 - 0.010), (rx, 0.0, -0.012),
                               0.007, "satin_inox", seg=12))
            blade.append(k.cyl(f"Blade_Flange_{rx:.2f}", (rx, 0.0, -0.022), (rx, 0.0, -0.010), 0.020,
                               "anodized_alu", seg=14))
            blade.append(k.cyl(f"Blade_LockNut_{rx:.2f}", (rx, 0.0, -0.040), (rx, 0.0, -0.028), 0.012,
                               "steel_dark", seg=12))
            AD.knurled_collar(k, blade, f"Blade_Coupler_{rx:.2f}", (rx, 0.0, -0.265), (rx, 0.0, -0.200),
                              0.011, "satin_inox", seg=12, ribs=8)
            blade.append(k.box(f"Blade_Clevis_{rx:.2f}", (rx, 0.0, bc_z + bh * 0.5 - 0.024), (0.060, 0.078, 0.032),
                               "anodized_alu", bevel=0.004, seg=1))
            blade.append(k.cyl(f"Blade_ClevisPin_{rx:.2f}", (rx, -0.044, bc_z + bh * 0.5 - 0.024),
                               (rx, 0.044, bc_z + bh * 0.5 - 0.024), 0.006, "brass", seg=10))
            for sy in (-1, 1):
                AD.screw(k, blade, f"Blade_ClevisScr_{rx:.2f}_{sy:+d}", (rx, sy * 0.040, bc_z + bh * 0.5 - 0.024), (0, sy, 0), mat="steel_dark", r=0.0042, h=0.0018, seg=8)
        # DEC-WORLD-20: power conduit entry box on ceiling plate + central stiffening ribs & bottom inspection screws
        blade.append(k.box("Blade_JBox", (0.0, 0.0, -0.032), (0.11, 0.11, 0.048), "anodized_alu", bevel=0.004, seg=2))
        blade.append(k.pipe("Blade_PowerCord", [(0.0, 0.0, -0.056), (0.025, 0.015, -0.24), (-0.015, -0.010, -0.44)], 0.0065, "rubber", res=4))
        for bx in (-0.34, 0.0, 0.34):
            AD.screw(k, blade, f"Blade_BotScr_{bx:+.2f}", (bx, 0.0, bc_z - bh * 0.5 - 0.018), (0, 0, -1), mat="steel_dark", r=0.0042, h=0.0018, seg=8)

    # Part C: Wall-Mounted Alcohol Hand-Sanitizer Dispenser
    sani = []
    if only in (None, "HandSanitizer"):
        # wall gasket, beveled backplate, corner fasteners
        sani.append(k.box("Sani_WallGasket", (0.002, 0.0, 0.0), (0.004, 0.132, 0.272), "rubber", bevel=0.0015, seg=1))
        sani.append(k.box("Sani_BackPlate", (0.009, 0.0, 0.0), (0.018, 0.140, 0.280), "satin_inox", bevel=0.004, seg=2))
        for sy in (-1, 1):
            for sz in (-1, 1):
                AD.screw(k, sani, f"Sani_BackScr_{sy:+d}{sz:+d}", (0.018, sy * 0.055, sz * 0.122),
                         (1, 0, 0), mat="steel_dark", r=0.005, h=0.0018, slot_mat="plastic_black", seg=8)
        # top cap + brand plate
        sani.append(k.box("Sani_TopCap", (0.018, 0.0, 0.140), (0.030, 0.148, 0.030), "satin_inox", bevel=0.004, seg=1))
        AD.label_plate(k, sani, "Sani_BrandPlate", (0.034, 0.0, 0.140), (0.092, 0.017), mat="plastic_ivory",
                       normal=(1, 0, 0), thickness=0.0015, rivets=True, rivet_mat="steel_dark")
        # twin support brackets + tray shelf with front/side lips and drip slots
        for sy in (-1, 1):
            sani.append(k.box(f"Sani_Bracket_{sy:+d}", (0.052, sy * 0.043, -0.082), (0.090, 0.010, 0.050),
                              "satin_inox", bevel=0.003, seg=1))
            sani.append(k.box(f"Sani_BracketWeb_{sy:+d}", (0.030, sy * 0.043, -0.055), (0.040, 0.008, 0.055),
                              "satin_inox", bevel=0.002, seg=1))
        sani.append(k.box("Sani_Shelf", (0.060, 0.0, -0.110), (0.112, 0.122, 0.014), "satin_inox", bevel=0.003, seg=2))
        sani.append(k.box("Sani_ShelfLip", (0.112, 0.0, -0.100), (0.010, 0.122, 0.018), "satin_inox", bevel=0.003, seg=1))
        for sy in (-1, 1):
            sani.append(k.box(f"Sani_ShelfSide_{sy:+d}", (0.060, sy * 0.057, -0.101), (0.106, 0.008, 0.016),
                              "satin_inox", bevel=0.002, seg=1))
        for dy in (-0.036, -0.012, 0.012, 0.036):
            sani.append(k.box(f"Sani_DrainSlot_{dy:+.3f}", (0.112, dy, -0.098), (0.004, 0.010, 0.006),
                              "plastic_black", bevel=0.0, seg=1))
        # guard rail with wall flanges and ball ends
        sani.append(H.pipe("Sani_GuardRail", [
            (0.012, -0.052, -0.025), (0.095, -0.052, -0.025), (0.095, 0.052, -0.025), (0.012, 0.052, -0.025)
        ], 0.005, "satin_inox", res=4))
        for sy in (-1, 1):
            sani.append(k.cyl(f"Sani_RailFlange_{sy:+d}", (0.008, sy * 0.052, -0.025), (0.020, sy * 0.052, -0.025),
                              0.012, "satin_inox", seg=12))
            AD.screw(k, sani, f"Sani_RailScr_{sy:+d}", (0.021, sy * 0.052, -0.025), (1, 0, 0),
                     mat="steel_dark", r=0.004, h=0.0015, slot_mat="plastic_black", seg=8)
            sani.append(k.sphere(f"Sani_RailBall_{sy:+d}", (0.095, sy * 0.052, -0.025), (0.012, 0.012, 0.012),
                                 "satin_inox", seg=12, rings=8))
        # labelled bottle: body, shoulder, neck collar, pump head and actuator
        sani.append(k.cyl("Sani_Bottle", (0.056, 0.0, -0.101), (0.056, 0.0, 0.042), 0.036, "enamel_white", seg=20, bevel=0.006))
        sani.append(k.cyl("Sani_BottleShoulder", (0.056, 0.0, 0.042), (0.056, 0.0, 0.056), 0.036, "enamel_white", seg=20, r2=0.024))
        sani.append(k.cyl("Sani_LabelBand", (0.056, 0.0, -0.042), (0.056, 0.0, 0.028), 0.0368, "paper", seg=20))
        for bz in (-0.048, 0.034):
            sani.append(k.cyl(f"Sani_LabelTrim_{bz:+.3f}", (0.056, 0.0, bz), (0.056, 0.0, bz + 0.007), 0.0372,
                              "enamel_blue", seg=20))
        sani.append(k.box("Sani_LabelMark", (0.0938, 0.0, -0.008), (0.0015, 0.030, 0.030), "enamel_blue", bevel=0.0, seg=1))
        AD.knurled_collar(k, sani, "Sani_NeckCollar", (0.056, 0.0, 0.056), (0.056, 0.0, 0.076), 0.017,
                          "enamel_blue", seg=14, ribs=12)
        sani.append(k.cyl("Sani_PumpNeck", (0.056, 0.0, 0.076), (0.056, 0.0, 0.100), 0.009, "satin_inox", seg=12))
        sani.append(k.box("Sani_PumpHead", (0.058, 0.0, 0.106), (0.050, 0.020, 0.016), "enamel_blue", bevel=0.004, seg=1))
        sani.append(k.cyl("Sani_PumpSpout", (0.080, 0.0, 0.104), (0.104, 0.0, 0.100), 0.006, "enamel_blue", seg=10))
        # wall-pivot push paddle, rubber grip and stop pad
        sani.append(k.cyl("Sani_PaddlePivot", (0.008, 0.0, 0.118), (0.024, 0.0, 0.118), 0.014, "satin_inox", seg=14))
        AD.screw(k, sani, "Sani_PaddlePivotScr", (0.024, 0.0, 0.118), (1, 0, 0), mat="steel_dark",
                 r=0.005, h=0.0016, slot_mat="plastic_black", seg=8)
        sani.append(H.pipe("Sani_ElbowArm", [
            (0.020, 0.0, 0.118), (0.072, 0.0, 0.118), (0.115, 0.0, 0.088), (0.115, 0.0, 0.046)
        ], 0.006, "satin_inox", res=4))
        sani.append(k.cyl("Sani_GripSleeve", (0.115, 0.0, 0.080), (0.115, 0.0, 0.046), 0.0085, "rubber_ribbed", seg=14))
        sani.append(k.box("Sani_PaddleStop", (0.112, 0.0, 0.040), (0.030, 0.030, 0.007), "satin_inox", bevel=0.002, seg=1))
        # DEC-WORLD-20: drip-catch tray + hinge pivot spring + rear lock tab + shelf rivets
        sani.append(k.box("Sani_DripTray", (0.068, 0.0, -0.155), (0.118, 0.128, 0.018), "satin_inox", bevel=0.004, seg=2))
        for sy in (-0.042, 0.0, 0.042):
            AD.rivet(k, sani, f"Sani_ShelfRiv_{sy:+.3f}", (0.118, sy, -0.100), (1, 0, 0), mat="steel_dark", r=0.0032, h=0.0018, seg=8)
            AD.screw(k, sani, f"Sani_DripScr_{sy:+.3f}", (0.018, sy, -0.155), (1, 0, 0), mat="steel_dark", r=0.0038, h=0.0018, seg=8)

    # Part D: Institutional Wall-Mounted Electrical Distribution Breaker Panel (TỦ ĐIỆN TẦNG TRỆT)
    panel = []
    if only in (None, "BreakerPanel"):
        pw, pd, ph = 0.48, 0.11, 0.68
        # wall flange with rubber gasket and six fasteners
        panel.append(k.box("Brk_WallGasket", (0.002, 0.0, 0.0), (0.004, pw + 0.032, ph + 0.052), "rubber", bevel=0.002, seg=1))
        panel.append(k.box("Brk_Flange", (0.008, 0.0, 0.0), (0.016, pw + 0.040, ph + 0.060), "breaker_grey", bevel=0.004, seg=2))
        for sy in (-1, 1):
            for sz in (-1, 1):
                AD.screw(k, panel, f"Brk_FlangeScr_{sy:+d}{sz:+d}", (0.017, sy * (pw * 0.5 + 0.010), sz * (ph * 0.5 + 0.020)),
                         (1, 0, 0), mat="steel_dark", r=0.0055, h=0.002, slot_mat="plastic_black", seg=8)
        panel.append(k.box("Brk_Box", (pd * 0.5 + 0.006, 0.0, 0.0), (pd - 0.004, pw, ph), "breaker_grey", bevel=0.008, seg=2))
        # top weather cap + shadow reveal
        panel.append(k.box("Brk_TopCap", (0.062, 0.0, ph * 0.5 + 0.016), (0.136, pw + 0.028, 0.030), "breaker_grey", bevel=0.005, seg=1))
        AD.joint_reveal(k, panel, "Brk_CapReveal", (0.132, -pw * 0.5, ph * 0.5 + 0.001), (0.132, pw * 0.5, ph * 0.5 + 0.001),
                        width=0.004, depth=0.003, mat="plastic_black", normal=(1, 0, 0))
        panel.append(k.box("Brk_Door", (pd + 0.008, 0.0, 0.0), (0.020, pw - 0.024, ph - 0.024), "breaker_grey", bevel=0.006, seg=2))
        AD.rect_ring(k, panel, "Brk_DoorBead", pd + 0.019, 0.0, 0.0, 0.460, 0.660, 0.015, 0.008,
                     "breaker_grey", bevel=0.003, seg=1, side="X")
        pface = H.print_quad("Brk_Print", (pd + 0.0195, 0.0, 0.0), (pw - 0.052, ph - 0.052), axis="X", kind="print:breaker_schedule", facing=1)
        panel.append(pface)
        # latch escutcheon, lock barrel and rotating T-handle
        panel.append(k.box("Brk_LatchPlate", (pd + 0.023, pw * 0.42, 0.0), (0.010, 0.044, 0.112), "satin_inox", bevel=0.003, seg=1))
        for sz in (-1, 1):
            AD.screw(k, panel, f"Brk_LatchScr{sz:+d}", (pd + 0.028, pw * 0.42, sz * 0.044), (1, 0, 0),
                     mat="steel_dark", r=0.004, h=0.0014, slot_mat="plastic_black", seg=8)
        panel.append(k.cyl("Brk_LockBarrel", (pd + 0.028, pw * 0.42, 0.018), (pd + 0.042, pw * 0.42, 0.018),
                           0.013, "brass", seg=14))
        panel.append(k.box("Brk_KeySlot", (pd + 0.0425, pw * 0.42, 0.018), (0.0015, 0.004, 0.016),
                           "plastic_black", bevel=0.0, seg=1))
        panel.append(k.box("Brk_TurnHandle", (pd + 0.043, pw * 0.42, -0.012), (0.014, 0.018, 0.086),
                           "satin_inox", bevel=0.004, seg=1))
        panel.append(k.cyl("Brk_TurnHub", (pd + 0.041, pw * 0.42, -0.012), (pd + 0.050, pw * 0.42, -0.012),
                           0.014, "steel_dark", seg=12))
        # three-phase indicator lamps with metal bezels and hoods
        for li, (ly, lkind) in enumerate(((-0.090, "pccc_red"), (0.0, "enamel_lamp"), (0.090, "enamel_blue"))):
            panel.append(k.cyl(f"Brk_LampBezel_{li}", (pd + 0.020, ly, ph * 0.5 - 0.012), (pd + 0.034, ly, ph * 0.5 - 0.012),
                               0.0115, "satin_inox", seg=14))
            panel.append(k.cyl(f"Brk_LampLens_{li}", (pd + 0.034, ly, ph * 0.5 - 0.012), (pd + 0.040, ly, ph * 0.5 - 0.012),
                               0.0080, lkind, seg=14))
            panel.append(k.box(f"Brk_LampHood_{li}", (pd + 0.038, ly, ph * 0.5 + 0.002), (0.018, 0.030, 0.006),
                               "steel_dark", bevel=0.002, seg=1))
        # hazard label + vent louvres on door bottom border
        AD.label_plate(k, panel, "Brk_HazardLabel", (pd + 0.031, -0.145, -0.321), (0.080, 0.010), mat="pccc_red",
                       normal=(1, 0, 0), thickness=0.0012, rivets=False)
        for i in range(4):
            panel.append(k.box(f"Brk_DoorVent_{i}", (pd + 0.031, 0.060 + i * 0.018, -0.321), (0.004, 0.010, 0.010),
                               "plastic_black", bevel=0.0, seg=1))
        # three barrel hinges
        for hz in (-0.22, 0.0, 0.22):
            AD.hinge(k, panel, f"Brk_Hinge_{hz:+.2f}", (pd + 0.021, -pw * 0.5 + 0.006, hz), axis="Z", length=0.075,
                     leaf_dir=(0, 1, 0), knuckle_r=0.0075, leaf_w=0.026, leaf_t=0.004, mat="satin_inox",
                     pin_mat="steel_dark", knuckles=3, face_dir=(1, 0, 0))
        # twin galvanized risers with weatherheads, locknuts and pipe saddles
        for cy in (-0.09, 0.09):
            panel.append(k.cyl(f"Brk_TopPipe_{cy:.2f}", (0.035, cy, ph * 0.5), (0.035, cy, ph * 0.5 + 1.24), 0.014,
                               "galv_conduit", seg=14))
            panel.append(k.cyl(f"Brk_PipeCollar_{cy:.2f}", (0.035, cy, ph * 0.5 + 0.020), (0.035, cy, ph * 0.5 + 0.052),
                               0.019, "steel_dark", seg=14))
            for pz in (0.55, 1.05):
                panel.append(k.box(f"Brk_PipeSaddle_{cy:.2f}_{pz:.2f}", (0.018, cy, pz), (0.046, 0.040, 0.020),
                                   "satin_inox", bevel=0.003, seg=1))
                AD.screw(k, panel, f"Brk_PipeSaddleScr_{cy:.2f}_{pz:.2f}", (0.042, cy, pz), (1, 0, 0),
                         mat="steel_dark", r=0.004, h=0.0014, slot_mat="plastic_black", seg=8)
            panel.append(k.cyl(f"Brk_PipeCoupler_{cy:.2f}", (0.035, cy, 0.94), (0.035, cy, 0.98), 0.018,
                               "steel_dark", seg=14))
            # Split riser conduit keeper rings & wall clamps (10_Breaker hero-closeup)
            for kz in (0.68, 1.20):
                ring_pts = [(0.035 + 0.018 * math.cos(t * math.pi / 16.0), cy + 0.018 * math.sin(t * math.pi / 16.0), kz) for t in range(33)]
                panel.append(H.pipe(f"Brk_SplitKeeper_{cy:.2f}_{kz:.2f}", ring_pts, 0.0026, "galv_conduit", res=3))
                panel.append(k.box(f"Brk_SplitClamp_{cy:.2f}_{kz:.2f}", (0.016, cy, kz), (0.036, 0.052, 0.012),
                                   "galv_conduit", bevel=0.002, seg=1))
                for dy_b in (-0.019, 0.019):
                    AD.screw(k, panel, f"Brk_SplitBolt_{cy:.2f}_{kz:.2f}_{dy_b:+.3f}", (0.035, cy + dy_b, kz), (1, 0, 0),
                             mat="satin_inox", r=0.0038, h=0.0018, slot_mat="plastic_black", seg=8)
        for wy_b in (-0.235, 0.235):
            panel.append(k.box(f"Brk_WeatherBead_{wy_b:+.3f}", (0.115, wy_b, 0.164), (0.018, 0.009, 0.296),
                               "rubber", bevel=0.002, seg=1))
        panel.append(H.box("Brk_ClampTop", (0.030, 0.0, ph * 0.5 + 0.65), (0.036, 0.24, 0.024), "satin_inox", bevel=0.002))

    # Part E: High Wall Louvered Hospital Ventilation Exhaust Grille
    vent = []
    if only in (None, "WallVentGrille"):
        vw, vh = 0.44, 0.24
        # wall gasket + wide mounting flange
        vent.append(k.box("Vent_WallGasket", (0.002, 0.0, 0.0), (0.004, vw + 0.040, vh + 0.040), "rubber", bevel=0.0015, seg=1))
        AD.rect_ring(k, vent, "Vent_Flange", 0.014, 0.0, 0.0, vw + 0.040, vh + 0.040, 0.030, 0.024,
                     "anodized_alu", bevel=0.004, seg=1, side="X")
        for sy in (-1, 1):
            for sz in (-1, 1):
                AD.screw(k, vent, f"Vent_FlangeScr_{sy:+d}{sz:+d}", (0.027, sy * (vw * 0.5 + 0.004), sz * (vh * 0.5 + 0.004)),
                         (1, 0, 0), mat="steel_dark", r=0.0045, h=0.0016, slot_mat="plastic_black", seg=8)
        # dark plenum + insect mesh + centre stiffener
        vent.append(k.box("Vent_BackDark", (0.003, 0.0, 0.0), (0.006, vw - 0.04, vh - 0.04), "plastic_black", bevel=0.0, seg=1))
        for i in range(6):
            vent.append(k.box(f"Vent_MeshV_{i}", (0.008, -0.160 + i * 0.064, 0.0), (0.002, 0.002, vh - 0.050),
                              "steel_dark", bevel=0.0, seg=1))
        for i in range(4):
            vent.append(k.box(f"Vent_MeshH_{i}", (0.008, 0.0, -0.080 + i * 0.053), (0.002, vw - 0.050, 0.002),
                              "steel_dark", bevel=0.0, seg=1))
        AD.rect_ring(k, vent, "Vent_InnerFrame", 0.030, 0.0, 0.0, vw - 0.024, vh - 0.024, 0.014, 0.028,
                     "anodized_alu", bevel=0.003, seg=1, side="X")
        # eight tilted louver blades with folded leading lips
        for i in range(8):
            vz = -vh * 0.40 + i * (vh * 0.80 / 7.0)
            vent.append(k.box(f"Vent_Louver_{i}", (0.016, 0.0, vz), (0.054, vw - 0.070, 0.008), "anodized_alu",
                              bevel=0.0015, seg=1, rot=(0, math.radians(-30), 0)))
            vent.append(k.box(f"Vent_LouverLip_{i}", (0.040, 0.0, vz - 0.010), (0.006, vw - 0.070, 0.014),
                              "anodized_alu", bevel=0.001, seg=1))
        vent.append(k.box("Vent_Stiffener", (0.005, 0.0, 0.0), (0.008, 0.014, vh - 0.050), "steel_dark", bevel=0.001, seg=1))
        # top rain lip + side mounting clips
        vent.append(k.box("Vent_DripLip", (0.030, 0.0, vh * 0.5 + 0.014), (0.064, vw + 0.040, 0.012),
                          "anodized_alu", bevel=0.003, seg=1))
        for sy in (-1, 1):
            vent.append(k.box(f"Vent_Clip_{sy:+d}", (0.012, sy * (vw * 0.5 + 0.030), 0.0), (0.020, 0.014, 0.080),
                              "steel_dark", bevel=0.002, seg=1))
            AD.screw(k, vent, f"Vent_ClipScr_{sy:+d}", (0.014, sy * (vw * 0.5 + 0.038), 0.0), (1, 0, 0),
                     mat="steel_dark", r=0.0035, h=0.0014, slot_mat="plastic_black", seg=8)
        AD.label_plate(k, vent, "Vent_Tag", (0.045, -0.165, -0.118), (0.070, 0.016), mat="plastic_ivory",
                       normal=(1, 0, 0), thickness=0.0012, rivets=True, rivet_mat="steel_dark")
        # DEC-WORLD-20: individual louver pivot pins, vertical damper linkage rod, thumbscrew & 4 mid-frame bolts
        vent.append(k.cyl("Vent_DamperRod", (0.030, 0.185, -vh * 0.42), (0.030, 0.185, vh * 0.42), 0.004, "steel_dark", seg=8))
        for i in range(8):
            vz = -vh * 0.40 + i * (vh * 0.80 / 7.0)
            for sy in (-1, 1):
                vent.append(k.cyl(f"Vent_PivotPin_{i}_{sy:+d}", (0.022, sy * (vw * 0.5 - 0.040), vz), (0.022, sy * (vw * 0.5 - 0.022), vz), 0.0035, "brass", seg=8))
        for sy in (-0.12, 0.12):
            for sz in (-1, 1):
                AD.screw(k, vent, f"Vent_MidScr_{sy:+.2f}_{sz:+d}", (0.027, sy, sz * (vh * 0.5 + 0.004)), (1, 0, 0), mat="steel_dark", r=0.0042, h=0.0016, slot_mat="plastic_black", seg=8)
        AD.knurled_collar(k, vent, "Vent_DamperKnob", (0.030, 0.185, -0.02), (0.056, 0.185, -0.02), 0.010, "brass", seg=12, ribs=8)

    return {
        "FloorMapBoard": fmap,
        "BladeSign": blade,
        "HandSanitizer": sani,
        "BreakerPanel": panel,
        "WallVentGrille": vent,
    }


def build_floor_map_board():
    return build_wayfinding_and_mep("FloorMapBoard")["FloorMapBoard"]


def build_blade_sign():
    return build_wayfinding_and_mep("BladeSign")["BladeSign"]


def build_hand_sanitizer():
    return build_wayfinding_and_mep("HandSanitizer")["HandSanitizer"]


def build_breaker_panel():
    return build_wayfinding_and_mep("BreakerPanel")["BreakerPanel"]


def build_wall_vent_grille():
    return build_wayfinding_and_mep("WallVentGrille")["WallVentGrille"]


def run_split_fixes():
    HS.export_hs_asset(
        "CTCC_HALL_FloorMapBoard", build_floor_map_board,
        {"HALL_FloorMap": {"res": 2048, "bake_r": True, "print_boost": 2.8}},
        make_lods=False, render=False, cam_dir=(1.85, -0.75, 0.25), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_HALL_BladeSign", build_blade_sign,
        {"HALL_BladeSign": {"res": 2048, "bake_r": True, "print_boost": 2.8}},
        make_lods=False, render=False, cam_dir=(0.65, -1.85, -0.20), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_HALL_HandSanitizer", build_hand_sanitizer,
        {"HALL_Sanitizer": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, cam_dir=(1.55, -0.95, 0.35), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_HALL_BreakerPanel", build_breaker_panel,
        {"HALL_BreakerPanel": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, cam_dir=(1.65, -0.95, 0.30), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_HALL_WallVentGrille", build_wall_vent_grille,
        {"HALL_VentGrille": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, ao_samples=8,
    )


def run_all():
    HS.export_hs_asset(
        "CTCC_ENV_StaffCrossDoorFrame", build_staff_cross_door_frame,
        {"HALL_StaffDoorFrame": {"res": 1024, "bake_r": True}},
        make_lods=True, cam_dir=(1.85, -1.35, 0.45), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_ENV_StaffCrossDoor", build_staff_cross_door,
        {"HALL_StaffDoorLeaf": {"res": 1024, "bake_r": True, "parts": ["LeafBody"]}},
        make_lods=True, cam_dir=(1.05, -2.05, 0.42), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_ENV_EmergencyDoorFrame", build_emergency_door_frame,
        {"HALL_ERDoorFrame": {"res": 1024, "bake_r": True}},
        make_lods=True, cam_dir=(1.15, -2.10, 0.45), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_ENV_EmergencySwingDoorLeaf", build_emergency_swing_door_leaf,
        {"HALL_ERDoorLeaf": {"res": 1024, "bake_r": True, "parts": ["ERDoorBody"]}},
        make_lods=True, cam_dir=(1.15, -2.05, 0.42), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_PROP_EmergencyLightBox", build_emergency_lightbox,
        {"HALL_ERLightBox": {"res": 2048, "bake_r": True, "parts": ["LightBoxBody"]}},
        make_lods=False, cam_dir=(0.95, -1.85, 0.30), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_PROP_PASpeaker", build_pa_speaker,
        {"HALL_PASpeaker": {"res": 2048, "bake_r": True}},
        make_lods=True, cam_dir=(1.15, -1.75, 0.35), ao_samples=10,
    )
    HS.export_hs_asset(
        "CTCC_PROP_FireExtinguisher", build_fire_extinguisher,
        {"HALL_FireStation": {"res": 2048, "bake_r": True}},
        make_lods=True, cam_dir=(1.15, -1.85, 0.45), ao_samples=12,
    )
    run_split_fixes()


if __name__ == "__main__":
    run_all()
