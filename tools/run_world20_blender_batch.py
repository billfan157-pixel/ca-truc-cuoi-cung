"""DEC-WORLD-20 Surgical Blender 4.5 LTS Batch Exporter (Steps 1, 2, 5).

Exports ONLY the exact FBX assets and Cycles PBR atlases modified by DEC-WORLD-20 (P1-4, P1-5, P2-8),
in 4 isolated stages (pass `-- --stage 1|2|3|4|all`) to prevent cross-library global material registry
bleed and guarantee zero accidental overwrites of untouched hero assets.
"""
from __future__ import annotations

import os
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
BLENDER_DIR = os.path.join(ROOT, "tools", "blender_assets")
for sub in ("", "hall_staff", "loc02", "loc03", "world_realism", "campus_v2"):
    p = os.path.join(BLENDER_DIR, sub) if sub else BLENDER_DIR
    if p not in sys.path:
        sys.path.insert(0, p)


def timed(label: str, fn):
    t0 = time.time()
    print(f"\n>>> [WORLD20] {label} ...", flush=True)
    res = fn()
    print(f"<<< [WORLD20] {label} DONE in {time.time() - t0:.1f}s", flush=True)
    return res


def run_stage1():
    """Fast procedural mesh assets + P1-5 tropical foliage kit (19 FBXs)."""
    import common as C
    import build_vegetation as veg
    timed("P1-5 Foliage & Trees (6 FBX)", veg.run_all)

    import build_architecture as arch
    timed("P1-4 HandrailBay", lambda: C.export_asset("CTCC_ENV_HandrailBay", arch.build_handrail_bay, make_lods=True, render=False))
    timed("P1-4 EnamelSignPlate", lambda: C.export_asset("CTCC_ENV_EnamelSignPlate", arch.build_enamel_sign_plate, make_lods=False, render=False, material_order=("MetalOld", "Brass")))

    import build_props as props
    timed("P1-4 ThermosAndMug", lambda: C.export_asset("CTCC_PROP_ThermosAndMug", props.build_thermos_and_mug, make_lods=False, render=False))
    timed("P1-4 WashbasinAndMat", lambda: C.export_asset("CTCC_PROP_WashbasinAndMat", props.build_washbasin_and_mat, make_lods=False, render=False))
    timed("P1-4 HoneycombSlippers", lambda: C.export_asset("CTCC_PROP_HoneycombSlippers", props.build_honeycomb_slippers, make_lods=False, render=False))
    timed("P1-4 BulkheadLamp", lambda: C.export_asset("CTCC_PROP_BulkheadLamp", props.build_bulkhead_lamp, make_lods=False, render=False))

    import build_m2_architecture as m2a
    timed("P1-4 CourtyardFenceBay", lambda: C.export_asset("CTCC_ENV_CourtyardFenceBay", m2a.build_courtyard_fence_bay, make_lods=True, render=False))
    timed("P1-4 StairwellBarrier", lambda: C.export_asset("CTCC_ENV_StairwellBarrier", m2a.build_stairwell_barrier, make_lods=True, render=False))

    import build_m2_props as m2p
    timed("P1-4 TerrazzoBench", lambda: C.export_asset("CTCC_PROP_TerrazzoBench", m2p.build_terrazzo_bench, make_lods=True, render=False))

    import build_campus_kit as ck
    timed("P1-4 CorrugatedRoofModule", lambda: C.export_asset("CTCC_ENV_CorrugatedRoofModule", ck.build_corrugated_roof_module, make_lods=True, render=False))
    timed("P1-4 WaterTowerAndRoofKit", lambda: C.export_asset("CTCC_ENV_WaterTowerAndRoofKit", ck.build_water_tower_and_roof_kit, make_lods=True, render=False))
    timed("P1-4 RooftopTankCluster", lambda: C.export_asset("CTCC_ENV_RooftopTankCluster", ck.build_rooftop_tank_cluster, make_lods=True, render=False))
    timed("P1-4 ParkingShedBay", lambda: C.export_asset("CTCC_ENV_ParkingShedBay", ck.build_parking_shed_bay, make_lods=True, render=False))


def run_stage2():
    """Cycles PBR AAA arch details, LOC01 portico, LOC02 ceiling fan, LOC03 outlet & fixture."""
    import hero_lib as H
    import build_aaa_arch_details as aaa_arch
    timed("P1-4 CTCC_ARCH_AAADetails (14 parts, 2048^2)", aaa_arch.run)

    import build_hall_arch as loc02_arch
    timed("P1-4 CTCC_LOC02_CeilingFan (1024^2)", lambda: H.export_hero_asset(
        "CTCC_LOC02_CeilingFan", loc02_arch.build_ceiling_fan,
        atlas_specs={"LOC02_CeilingFan": {"res": 1024, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, render=False, ao_samples=12,
    ))

    import build_exterior_realism_kit as ext_kit
    timed("P1-4 CTCC_LOC01_PorticoDetails (1024^2)", lambda: H.export_hero_asset(
        "CTCC_LOC01_PorticoDetails", ext_kit.build_portico_details,
        atlas_specs={"LOC01_PorticoDetails": {"res": 1024, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, render=False, ao_samples=10,
    ))

    import ward_lib as W
    import build_ward_furniture_arch as loc03_arch
    timed("P1-4 CTCC_ENV_WallOutlet (2048^2)", lambda: W.export_ward_asset(
        "CTCC_ENV_WallOutlet", loc03_arch.build_wall_outlet,
        {"LOC03_WallOutlet": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, ao_samples=8,
    ))
    timed("P1-4 CTCC_ENV_FluorescentFixture (2048^2)", lambda: W.export_ward_asset(
        "CTCC_ENV_FluorescentFixture", loc03_arch.build_fluorescent_fixture,
        {"LOC03_TubeFixture": {"res": 2048, "bake_r": True}},
        make_lods=True, render=False, ao_samples=8,
    ))


def run_stage3():
    """Cycles PBR Hall & Staff upgraded close-up assets (7 FBXs)."""
    import hall_staff_lib as HS
    import build_staff_kit as staff_kit
    timed("P1-4 CTCC_STAFF_BedStatusBoard (2048^2)", lambda: HS.export_hs_asset(
        "CTCC_STAFF_BedStatusBoard", staff_kit.build_bed_status_board,
        {"STAFF_BedBoard": {"res": 2048, "bake_r": True, "print_boost": 2.8}},
        make_lods=False, render=False, ao_samples=10,
    ))

    import build_hall_doors_mep as hall_mep
    timed("P1-4 CTCC_HALL_FloorMapBoard (2048^2)", lambda: HS.export_hs_asset(
        "CTCC_HALL_FloorMapBoard", hall_mep.build_floor_map_board,
        {"HALL_FloorMap": {"res": 2048, "bake_r": True, "print_boost": 2.8}},
        make_lods=False, render=False, ao_samples=10,
    ))
    timed("P1-4 CTCC_HALL_BladeSign (2048^2)", lambda: HS.export_hs_asset(
        "CTCC_HALL_BladeSign", hall_mep.build_blade_sign,
        {"HALL_BladeSign": {"res": 2048, "bake_r": True, "print_boost": 2.8}},
        make_lods=False, render=False, ao_samples=10,
    ))
    timed("P1-4 CTCC_HALL_HandSanitizer (2048^2)", lambda: HS.export_hs_asset(
        "CTCC_HALL_HandSanitizer", hall_mep.build_hand_sanitizer,
        {"HALL_Sanitizer": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, ao_samples=10,
    ))
    timed("P1-4 CTCC_HALL_WallVentGrille (2048^2)", lambda: HS.export_hs_asset(
        "CTCC_HALL_WallVentGrille", hall_mep.build_wall_vent_grille,
        {"HALL_VentGrille": {"res": 2048, "bake_r": True}},
        make_lods=False, render=False, ao_samples=8,
    ))
    timed("P1-4 CTCC_ENV_EmergencyDoorFrame (1024^2)", lambda: HS.export_hs_asset(
        "CTCC_ENV_EmergencyDoorFrame", hall_mep.build_emergency_door_frame,
        {"HALL_ERDoorFrame": {"res": 1024, "bake_r": True}},
        make_lods=True, render=False, ao_samples=10,
    ))
    timed("P1-4 CTCC_ENV_EmergencySwingDoorLeaf (1024^2)", lambda: HS.export_hs_asset(
        "CTCC_ENV_EmergencySwingDoorLeaf", hall_mep.build_emergency_swing_door_leaf,
        {"HALL_ERDoorLeaf": {"res": 1024, "bake_r": True, "parts": ["ERDoorBody"]}},
        make_lods=True, render=False, ao_samples=10,
    ))


def run_stage4():
    """Campus V2 Cycles PBR clinical/arch/hero kits w/ new brushed inox & pebbled vinyl (8 FBXs)."""
    import campus_v2_lib as V2
    import build_medical_standard_kit as med_std
    timed("P1-4 CTCC_REAL_MedicalStandardKit (2048^2)", lambda: V2.export_v2_asset(
        "CTCC_REAL_MedicalStandardKit", med_std.build_medical_standard_kit,
        {"CAMPUS2_RealMedStd": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))

    import build_hospital_realism_kits as real_kits
    timed("P1-4 CTCC_REAL_ArchMEP (2048^2)", lambda: V2.export_v2_asset(
        "CTCC_REAL_ArchMEP", real_kits.build_arch_mep_kit,
        {"CAMPUS2_RealArchMEP": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))

    import build_mainblock_clinical_kits as mb_kits
    timed("P1-4 CTCC_REAL_MainBlockClinical (2048^2)", lambda: V2.export_v2_asset(
        "CTCC_REAL_MainBlockClinical", mb_kits.build_mainblock_clinical_kit,
        {"CAMPUS2_RealMainClin": {"res": 2048, "bake_r": True, "parts": None, "print_boost": 2.4}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))

    import build_hospital_arch_upgrade_kit as arch_upg
    timed("P1-4 CTCC_REAL_HospitalArchKit (4096^2 — MaterialReliefQA contract!)", lambda: V2.export_v2_asset(
        "CTCC_REAL_HospitalArchKit", arch_upg.build_hospital_arch_upgrade_kit,
        {"CAMPUS2_RealArchKit": {"res": 4096, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))

    import build_campus_v2_equipment as equip
    timed("P2-8 CTCC_PROP_MorgueColdBank (2048^2 Brushed Inox)", lambda: V2.export_v2_asset(
        "CTCC_PROP_MorgueColdBank", equip.build_morgue_cold_bank,
        {"B1_MorgueColdBank": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_AutopsyTable (2048^2 Brushed Inox)", lambda: V2.export_v2_asset(
        "CTCC_PROP_AutopsyTable", equip.build_autopsy_table,
        {"B1_AutopsyTable": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_HospitalWheelchair (2048^2 Pebbled Vinyl)", lambda: V2.export_v2_asset(
        "CTCC_PROP_HospitalWheelchair", equip.build_hospital_wheelchair,
        {"CAMPUS2_Wheelchair": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_OutpatientExamSet (2048^2 Cloth+Vinyl)", lambda: V2.export_v2_asset(
        "CTCC_PROP_OutpatientExamSet", equip.build_outpatient_exam_set,
        {"CAMPUS2_ExamSet": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))


def run_stage4b():
    """Remaining 5 kits of Stage 4 (HospitalArchKit 4K + 4 P2-8 sculpted equipment kits)."""
    import campus_v2_lib as V2
    import build_hospital_arch_upgrade_kit as arch_upg
    timed("P1-4 CTCC_REAL_HospitalArchKit (4096^2 — MaterialReliefQA contract!)", lambda: V2.export_v2_asset(
        "CTCC_REAL_HospitalArchKit", arch_upg.build_hospital_arch_upgrade_kit,
        {"CAMPUS2_RealArchKit": {"res": 4096, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))

    import build_campus_v2_equipment as equip
    timed("P2-8 CTCC_PROP_MorgueColdBank (2048^2 Brushed Inox)", lambda: V2.export_v2_asset(
        "CTCC_PROP_MorgueColdBank", equip.build_morgue_cold_bank,
        {"B1_MorgueColdBank": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_AutopsyTable (2048^2 Brushed Inox)", lambda: V2.export_v2_asset(
        "CTCC_PROP_AutopsyTable", equip.build_autopsy_table,
        {"B1_AutopsyTable": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_HospitalWheelchair (2048^2 Pebbled Vinyl)", lambda: V2.export_v2_asset(
        "CTCC_PROP_HospitalWheelchair", equip.build_hospital_wheelchair,
        {"CAMPUS2_Wheelchair": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=True, ao_samples=8,
    ))
    timed("P2-8 CTCC_PROP_OutpatientExamSet (2048^2 Cloth+Vinyl)", lambda: V2.export_v2_asset(
        "CTCC_PROP_OutpatientExamSet", equip.build_outpatient_exam_set,
        {"CAMPUS2_ExamSet": {"res": 2048, "bake_r": True, "parts": None}},
        make_lods=False, separate_parts=True, ao_samples=8,
    ))


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    stage = "all"
    if "--stage" in argv:
        stage = argv[argv.index("--stage") + 1]
    t0 = time.time()
    stages = {
        "1": run_stage1,
        "2": run_stage2,
        "3": run_stage3,
        "4": run_stage4,
        "4b": run_stage4b,
    }
    if stage == "all":
        for k in ("1", "2", "3", "4"):
            stages[k]()
    elif stage in stages:
        stages[stage]()
    else:
        raise ValueError(f"Unknown stage: {stage}")
    print(f"\n=== [WORLD20 BLENDER STAGE {stage} COMPLETE] Total elapsed: {time.time() - t0:.1f}s ===", flush=True)


if __name__ == "__main__":
    main()
