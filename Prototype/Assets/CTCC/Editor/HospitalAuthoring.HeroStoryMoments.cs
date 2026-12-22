using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-20 · P1-6: Signature "Hero Story Moments" & Empty-Room Audit.
        ///
        /// Gives every major hospital space a distinct, grounded narrative focal vignette while eliminating
        /// barren floor centers and mirror-symmetry monotony (especially P.102, KA-103W, KA-108E1 & LOC04):
        ///   - 100% non-solid props (zero extra colliders -> preserves 72/72 VerifyHospitalDimensions & P.102 1.20m sweep)
        ///   - Zero extra DecalProjectors in LOC02/LOC03/LOC05 (preserves MaxRoomProjectors <= 84 budget)
        ///   - Strictly zero intrusions inside Room 101 Bed 4 Layer B alcove (DEC-V361-CH01-01)
        /// </summary>
        private void BuildHeroStoryMoments()
        {
            if (!art || !multiScene) return;

            var moments = new List<string>();

            // 1. P.102 (Buồng 102) — "Chuyển bệnh dở dang · Ca trực cuối"
            //    Breaks open center aisle monotony cleanly south of the z=-1.86 door sweep ([-2.16..-1.56])!
            if (zones.TryGetValue("LOC02", out var loc02))
            {
                var p102Perm = Group("HeroStory · P102", loc02.permanent);
                var p102RepB = Group("HeroStory · P102 (B)", loc02.report);
                var p102Real = Group("HeroStory · P102 (R)", loc02.real);

                // Overhead acoustic ceiling bays (intact in B <-> sagging/damaged in R) + exposed corridor MEP spine!
                PlaceAAAArch("DroppedCeilingBay_2x2", p102RepB, new Vector3(13.45f, 3.595f, -5.55f), 0f, pairRB: false, scale: new Vector3(1.12f, 1f, 1.12f));
                PlaceAAAArch("DroppedCeilingBay_Damaged", p102Real, new Vector3(13.45f, 3.595f, -5.55f), 0f, pairRB: false, forceAged: true, scale: new Vector3(1.12f, 1f, 1.12f));
                PlaceAAAArch("ExposedCeilingMEPCluster", p102Perm, new Vector3(10.35f, 3.59f, -4.40f), 0f, scale: new Vector3(0.92f, 1f, 1.85f));
                PlaceAAAArch("WallTechBoxAssembly", p102Perm, new Vector3(9.18f, 1.54f, -0.45f), 0f);
                PlaceAAAArch("PlasterSpallBrick3D_B", p102Real, new Vector3(9.18f, 2.02f, -4.10f), 0f, pairRB: false, forceAged: true);
                PlaceAAAArch("SaggingCableDrop", p102Real, new Vector3(14.55f, 3.595f, -6.25f), 28f, pairRB: false, forceAged: true);

                // Mid-south focal island ("interrupted night medicine round"): angled dressing trolley + IV stand + overturned basin!
                // Leaves >1.6m clear walking lane on the north/west entry corridor and >1.35m on both sides!
                PlaceLib("LIB-CLIN-013", p102RepB, new Vector3(13.55f, 0f, -6.08f), -12f, pairRBOverride: false);
                PlaceLib("LIB-CLIN-013", p102Real, new Vector3(13.78f, 0f, -6.24f), -28f, pairRBOverride: false, forceAgedOverride: true);
                PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", p102RepB, new Vector3(14.72f, 0f, -6.92f), -148f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", p102Real, new Vector3(14.48f, 0f, -6.78f), -116f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", p102RepB, new Vector3(11.12f, 0.762f, -5.58f), 22f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", p102RepB, new Vector3(10.88f, 0f, -3.76f), 14f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", p102Real, new Vector3(12.26f, 0f, -5.82f), 54f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", p102RepB, new Vector3(11.68f, 0f, -4.72f), -78f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", p102Real, new Vector3(12.68f, 0f, -4.96f), 38f, pairRB: false, forceAged: true, castShadows: false);
                PlaceReal("WardLife", "CrutchesAndStools", p102Real, new Vector3(15.22f, 0f, -6.88f), 142f, pairRB: false, forceAged: true);
                PlaceLib("LIB-HYGN-003", p102Perm, new Vector3(13.95f, 0f, 1.05f), 165f);
                moments.Add("P102:interrupted-round-trolley+wheelchair+ceiling");

                // 2. LOC02 (Sảnh tiếp đón) — "Hàng ghế chờ rời đi vội vã"
                var loc02RepB = Group("HeroStory · LOC02 (B)", loc02.report);
                var loc02Real = Group("HeroStory · LOC02 (R)", loc02.real);
                PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", loc02RepB, new Vector3(8.22f, 0f, -1.08f), -155f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", loc02Real, new Vector3(7.98f, 0f, -1.24f), -122f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_PatientBag", loc02RepB, new Vector3(7.65f, 0f, -4.62f), -18f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_PatientBag", loc02Real, new Vector3(7.42f, 0f, -4.78f), 34f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", loc02RepB, new Vector3(7.72f, 0.43f, -3.55f), 25f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", loc02Real, new Vector3(6.95f, 0f, -6.48f), 112f, pairRB: false, forceAged: true, castShadows: false);
                moments.Add("LOC02:abandoned-waiting-row+wheelchair");
            }

            // 3. LOC01 (Sân cổng & Hiên đón tiếp) — "Góc trực mưa bỏ dở"
            if (zones.TryGetValue("LOC01", out var loc01))
            {
                var loc01RepB = Group("HeroStory · LOC01 (B)", loc01.report);
                var loc01Real = Group("HeroStory · LOC01 (R)", loc01.real);
                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", loc01RepB, new Vector3(1.18f, 0.46f, -12.62f), -25f, pairRB: false, castShadows: false);
                PlaceReal("WardLife", "WetFloorAndMopSet", loc01Real, new Vector3(6.85f, 0f, -9.25f), -35f, pairRB: false, forceAged: true);
                PlaceLib("LIB-ADMN-023", loc01Real, new Vector3(0.45f, 0f, -8.85f), 22f, pairRBOverride: false, forceAgedOverride: true);
                moments.Add("LOC01:guard-rain-corner+portico-clutter");
            }

            // 4. LOC03 (HALL, STAFF & P.101) — Strictly clear of Bed 4 Layer B alcove [x:10.38..13.70, z:1.98..4.58]!
            if (zones.TryGetValue("LOC03", out var loc03))
            {
                var hallRepB = Group("HeroStory · HALL (B)", loc03.report);
                var hallReal = Group("HeroStory · HALL (R)", loc03.real);
                // HALL: "Vết cáng đẩy vội đêm mưa" tucked safely inside east edge (x=5.02..5.18, z=12.6..13.5, >2.1m lane clear)
                PlaceBlenderModel("CTCC_PROP_IVStand", hallRepB, new Vector3(5.06f, 0f, 12.65f), 14f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_IVStand", hallReal, new Vector3(4.92f, 0f, 12.92f), 46f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", hallReal, new Vector3(3.15f, 0f, 9.85f), -52f, pairRB: false, forceAged: true, castShadows: false);
                moments.Add("HALL:hurried-iv-stand+lost-slippers");

                // STAFF: "Ca đêm bỏ dở bên bàn trực" (x=0.68, z=2.12 — clear of 1.72m Door-B escape path)
                var staffRepB = Group("HeroStory · STAFF (B)", loc03.report);
                var staffReal = Group("HeroStory · STAFF (R)", loc03.real);
                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", staffRepB, new Vector3(0.74f, 0f, 2.18f), -32f, pairRB: false, castShadows: false);
                PlaceReal("AdminArchive", "SpilledFoldersFloor", staffReal, new Vector3(0.42f, 0f, 5.15f), 24f, pairRB: false, forceAged: true, scale: Vector3.one * 0.68f);
                moments.Add("STAFF:night-shift-thermos+spilled-charts");

                // P.101: "Dấu vết thăm nuôi còn ấm" strictly at Bed 1 west/foot (x~6.8..7.4, z~5.9..6.4) & Bed 2 foot (x~10.9, z~6.0) -> >2.2m away from Bed 4 alcove & clear of bed legs!
                var p101RepB = Group("HeroStory · P101 (B)", loc03.report);
                var p101Real = Group("HeroStory · P101 (R)", loc03.real);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", p101RepB, new Vector3(7.32f, 0f, 5.96f), 12f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", p101Real, new Vector3(7.48f, 0f, 5.84f), 64f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", p101RepB, new Vector3(10.88f, 0f, 5.96f), -18f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", p101Real, new Vector3(6.88f, 0f, 6.24f), -42f, pairRB: false, forceAged: true, castShadows: false);
                moments.Add("P101:caregiver-bed1-bed2-humanity");
            }

            // 5. LOC04 (Cấp cứu) — "Bàn hồi sức bỏ dở dưới đèn đỏ"
            if (zones.TryGetValue("LOC04", out var loc04))
            {
                var erRepB = Group("HeroStory · LOC04 (B)", loc04.report);
                var erReal = Group("HeroStory · LOC04 (R)", loc04.real);
                PlaceBlenderModel("CTCC_PROP_CrashCart", erRepB, new Vector3(7.45f, 0f, 19.85f), -142f, pairRB: false, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_CrashCart", erReal, new Vector3(7.28f, 0f, 19.62f), -118f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_PROP_OxygenCylinderCart", erReal, new Vector3(3.15f, 0f, 19.95f), 28f, pairRB: false, forceAged: true, castShadows: false);
                PlaceBlenderModel("CTCC_LOC03_WardStool", erReal, new Vector3(5.65f, 0f, 19.80f), 45f, pairRB: false, forceAged: true, castShadows: false);
                moments.Add("LOC04:abandoned-crash-cart-resuscitation");
            }

            // 6. LOC09 (Nhà đại thể B1) — "Bàn khám nghiệm dừng giữa chừng"
            if (zones.TryGetValue("LOC09", out var loc09))
            {
                var b1Perm = Group("HeroStory · LOC09", loc09.permanent);
                var b1Real = Group("HeroStory · LOC09 (R)", loc09.real);
                PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", b1Perm, new Vector3(2.42f, -3.40f, 38.68f), 16f, pairRB: true, castShadows: false);
                PlaceLib("LIB-HYGN-003", b1Perm, new Vector3(1.18f, -3.40f, 38.22f), -25f);
                PlaceBlenderModel("CTCC_LOC03_WardStool", b1Perm, new Vector3(2.85f, -3.40f, 39.42f), -42f, pairRB: true, castShadows: false);
                PlaceLib("LIB-ADMN-023", b1Real, new Vector3(0.85f, -3.40f, 37.35f), 34f, pairRBOverride: false, forceAgedOverride: true);
                moments.Add("LOC09:autopsy-prep-trolley+archive-boxes");
            }

            // 7. CAMPUS_WINGS (KA-103W Sluice & KA-108E1 CSSD Sterilization) — Extra mid-room narrative focal islands
            if (zones.TryGetValue("CAMPUS_WINGS", out var wings))
            {
                var cwPerm = Group("HeroStory · MainBlock Clinical", wings.permanent);
                var cwReal = Group("HeroStory · MainBlock Clinical (R)", wings.real);
                // KA-103W Sluice: biohazard sorting point & soak stool breaking remaining open floor
                PlaceLib("LIB-HYGN-012", cwPerm, new Vector3(-4.15f, 0f, 6.08f), 14f);
                PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", cwReal, new Vector3(-5.95f, 0f, 7.25f), -38f, pairRB: false, forceAged: true, castShadows: false);
                // KA-108E1 CSSD Sterilization: mid-cycle stalled autoclave + dressing cart & dropped sterile tray
                PlaceLib("LIB-CLIN-014", cwPerm, new Vector3(14.95f, 0f, 28.15f), -90f);
                PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", cwReal, new Vector3(13.38f, 0f, 25.35f), 26f, pairRB: false, forceAged: true, castShadows: false);
                PlaceReal("WardLife", "WetFloorAndMopSet", cwReal, new Vector3(11.95f, 0f, 28.45f), 58f, pairRB: false, forceAged: true);
                moments.Add("KA103W:sluice-biohazard-island");
                moments.Add("KA108E1:stalled-autoclave-cssd-island");
            }

            Debug.Log($"CTCC_HERO_STORY_MOMENTS count={moments.Count} rooms=[{string.Join(", ", moments)}]");
        }
    }
}
