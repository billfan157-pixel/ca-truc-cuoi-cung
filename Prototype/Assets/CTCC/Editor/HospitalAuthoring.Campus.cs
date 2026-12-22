using System.Collections.Generic;
using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// Full An Sinh Hospital Campus Expansion (Core 03 Campus-v0 / DEC-WORLD-01 / 1987-2005-2012).
        /// Builds all 6 functional blocks (K-A Main 3F+B1, K-B Outpatient 2F, K-C Inpatient 3F,
        /// K-D Emergency 1F + Ambulance Canopy, K-E Admin 2F, K-F Logistics 1F + 17.5m Water Tower),
        /// 4 segregated circulation streams & gates, covered walkways, Inner Light Court (Sân sáng),
        /// Rear Sunken Court (-1.90m), utility streetlamps, and rich R (2012) vs B (2005) duality.
        ///
        /// Strictly preserves all locked core gameplay coordinates (LOC01-LOC12, Room 101, AP00-AP09, AN03,
        /// gates G01-G08, S1/S2/S3 stairs, and CH01-CH08 progression).
        /// </summary>
        private void BuildFullCampus()
        {
            Transform extPerm = multiScene ? zones["CAMPUS_EXT"].permanent : Group("Campus Grounds", permanent);
            Transform extReal = multiScene ? zones["CAMPUS_EXT"].real : Group("Campus Grounds R", real);
            Transform extRep = multiScene ? zones["CAMPUS_EXT"].report : Group("Campus Grounds B", report);

            Transform wingPerm = multiScene ? zones["CAMPUS_WINGS"].permanent : Group("Campus Interiors", permanent);
            Transform wingReal = multiScene ? zones["CAMPUS_WINGS"].real : Group("Campus Interiors R", real);
            Transform wingRep = multiScene ? zones["CAMPUS_WINGS"].report : Group("Campus Interiors B", report);

            BuildSiteGroundAndRoads(extPerm, extReal, extRep);
            BuildPerimeterWallAndGates(extPerm, extReal, extRep);

            // 6 Architectural Blocks (using modular Blender 4.5 assets w/ LOD0-2 & automatic R/B material pairing!)
            BuildBlockKA_MainHospital(extPerm, extReal, extRep, wingPerm, wingRep);
            BuildBlockKB_OutpatientWing(extPerm, extReal, extRep, wingPerm, wingRep);
            BuildBlockKD_EmergencyWing(extPerm, extReal, extRep, wingPerm, wingRep);
            BuildBlockKC_InpatientWing(extPerm, extReal, extRep, wingPerm, wingRep);
            BuildBlockKE_AdminWing(extPerm, extReal, extRep);
            BuildBlockKF_LogisticsAndWaterTower(extPerm, extReal, extRep);

            // Connecting Walkways, Rear Sunken Court, Landscape, Streetlamps & Distant Night Horizon
            BuildCoveredLinksAndRearCourt(extPerm, extReal, extRep);
            BuildCampusLandscapeAndLighting(extPerm, extReal, extRep);

            // Project An Sinh Campus V2.0: Complete furnished interiors (K-A..K-F) + Courtyard Utility Stations (UT-01..05)
            BuildCampusV2InteriorsAndUtilities(extPerm, extReal, extRep, wingPerm, wingReal, wingRep);

            // DEC-WORLD-09: Full 4-Sided Vietnamese Urban Neighborhood, 4-Street Road Ring, 3 Alleys, Bus Shelter & Street Life
            BuildSurroundingNeighborhood(extPerm, extReal, extRep);
        }

        // -----------------------------------------------------------------------------------------
        // 1. SITE GROUND, 4 CIRCULATION ROADS, SIDEWALKS & OUTER HOSPITAL AVENUE
        // -----------------------------------------------------------------------------------------
        private void BuildSiteGroundAndRoads(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Site Ground & Roads", perm);

            // Full 100x110m campus turf/earth substrate split cleanly around the 3 sky/stairwell cutouts:
            //   1) Rear Sunken Court (-1.90m) & B1 E05b trench: x in [34.4..52.2], z in [34.8..45.2]
            //   2) West Morgue Sunken Service Ramp (-3.40m):    x in [-20.0..-1.4], z in [37.5..43.2]
            //   3) S2 Subterranean Stairwell Shaft (1F -> B1):  x in [5.50..8.50],   z in [22.0..31.5] (DEC-WORLD-12 fix!)
            // Sits below y=-0.16 so LOC01 wet apron y=0 never z-fights!
            Box("Campus terrain South-Front", new Vector3(8f, -0.26f, -13.5f), new Vector3(132f, 0.20f, 71.0f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain South-Back", new Vector3(8f, -0.26f, 33.15f), new Vector3(132f, 0.20f, 3.3f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain South-S2West", new Vector3(-26.25f, -0.26f, 26.75f), new Vector3(63.5f, 0.20f, 9.5f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain South-S2East", new Vector3(41.25f, -0.26f, 26.75f), new Vector3(65.5f, 0.20f, 9.5f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain North", new Vector3(8f, -0.26f, 72.1f), new Vector3(132f, 0.20f, 53.8f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain Mid-West", new Vector3(-39.0f, -0.26f, 40.0f), new Vector3(38.0f, 0.20f, 10.6f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain Mid-Center", new Vector3(16.5f, -0.26f, 40.0f), new Vector3(35.8f, 0.20f, 10.6f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain Mid-East", new Vector3(63.1f, -0.26f, 40.0f), new Vector3(21.8f, 0.20f, 10.6f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain Morgue-South lip", new Vector3(-10.7f, -0.26f, 36.15f), new Vector3(18.6f, 0.20f, 2.7f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);
            Box("Campus terrain Morgue-North lip", new Vector3(-10.7f, -0.26f, 44.2f), new Vector3(18.6f, 0.20f, 2.0f),
                Mat("CampusLawn"), g, solid: false, tile: 6.5f, isStatic: true);

            // Outer South Hospital Avenue (z in [-39.4..-30.2]) + hospital-side curb (opposite terrazzo sidewalk authored in Neighborhood.cs!)
            Box("South public avenue asphalt", new Vector3(8f, -0.135f, -34.8f), new Vector3(130f, 0.20f, 9.2f),
                Mat("WetAsphalt"), g, solid: false, tile: 4.5f, isStatic: true);
            Surface("South road sidewalk curb N", new Vector3(8f, -0.055f, -30.15f), new Vector3(114f, 0.14f, 1.10f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.0f, isStatic: true, parent: g);

            // Recessed Night Gate approach apron connecting South Avenue (-30) smoothly to LOC01 approach (-26.6)
            Box("Night gate outer approach apron", new Vector3(4f, -0.115f, -28.0f), new Vector3(18.2f, 0.20f, 4.8f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.4f, isStatic: true);

            // STREAM 1 — PUBLIC OUTPATIENT ROAD & FORECOURT (Main Gate -30,-30 -> K-B -> K-A West Courtyard)
            Box("Public main gate driveway", new Vector3(-30f, -0.11f, -19.0f), new Vector3(9.0f, 0.20f, 22.5f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.6f, isStatic: true);
            Surface("Public outpatient forecourt plaza", new Vector3(-16.5f, -0.105f, -18.5f), new Vector3(21.5f, 0.20f, 21.0f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.8f, isStatic: true, parent: g);
            Surface("West courtyard walkway K-B to K-A", new Vector3(-18.5f, -0.105f, 16.0f), new Vector3(7.2f, 0.20f, 48.0f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.4f, isStatic: true, parent: g);
            Surface("West garden path to K-E", new Vector3(-30.0f, -0.105f, 34.5f), new Vector3(6.0f, 0.20f, 15.0f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.4f, isStatic: true, parent: g);

            // STREAM 2 — DEDICATED AMBULANCE DRIVEWAY (East Gate 53,-30 -> K-D Ambulance Canopy 43..49, 16..29)
            Box("Ambulance driveway main", new Vector3(52.5f, -0.11f, 3.0f), new Vector3(9.2f, 0.20f, 66.5f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.8f, isStatic: true);
            Box("Ambulance turning apron", new Vector3(46.0f, -0.108f, 22.5f), new Vector3(13.5f, 0.20f, 17.5f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.4f, isStatic: true);
            // Painted red-white curb markers along ambulance driveway west edge
            for (float z = -26f; z <= 10f; z += 4.5f)
            {
                Box("Ambulance curb white", new Vector3(47.8f, -0.02f, z), new Vector3(0.24f, 0.14f, 2.2f), Mat("AmbulanceWhite"), g, isStatic: true);
                Box("Ambulance curb red", new Vector3(47.8f, -0.02f, z + 2.25f), new Vector3(0.24f, 0.14f, 2.2f), Mat("RedPaint"), g, isStatic: true);
            }
            // Front east garden apron between LOC01 courtyard (x=13) and Ambulance Road (x=47.8)
            Surface("East front terrace walk", new Vector3(28.5f, -0.105f, 4.0f), new Vector3(21.0f, 0.20f, 18.0f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.8f, isStatic: true, parent: g);

            // STREAM 4 — NORTH SERVICE ROAD, K-F LOADING YARD & MORGUE DISCREET BRANCH (Service Gate 14, 80)
            Box("North service road", new Vector3(14.0f, -0.11f, 67.5f), new Vector3(8.5f, 0.20f, 25.5f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.8f, isStatic: true);
            Box("Service cross lane to morgue", new Vector3(-3.0f, -0.11f, 56.0f), new Vector3(36.0f, 0.20f, 5.2f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.6f, isStatic: true);
            Box("Morgue discreet west branch", new Vector3(-20.0f, -0.11f, 47.5f), new Vector3(5.2f, 0.20f, 18.0f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.6f, isStatic: true);
            Box("Service east loop to rear court", new Vector3(33.5f, -0.11f, 75.5f), new Vector3(42.0f, 0.20f, 5.4f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.8f, isStatic: true);
            Box("East rear court connector road", new Vector3(52.5f, -0.11f, 58.0f), new Vector3(6.8f, 0.20f, 38.0f),
                Mat("WetAsphalt"), g, solid: false, tile: 3.8f, isStatic: true);
        }

        // -----------------------------------------------------------------------------------------
        // 2. CONTINUOUS 100x110m PERIMETER WALL & 4 DIFFERENTIATED GATES
        // -----------------------------------------------------------------------------------------
        private void BuildPerimeterWallAndGates(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Perimeter Walls & 4 Gates", perm);

            void FenceRun(Vector3 start, Vector3 end, float yawDeg)
            {
                float dist = Vector3.Distance(start, end);
                int bays = Mathf.Max(1, Mathf.CeilToInt(dist / 4.0f));
                float segLen = dist / bays;
                Vector3 dir = (end - start) / bays;
                for (int i = 0; i < bays; i++)
                {
                    Vector3 center = start + dir * (i + 0.5f);
                    if (art)
                    {
                        var bay = PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", g, center, yawDeg, pairRB: false,
                            scale: new Vector3(segLen / 4.0f, 1f, 1f), castShadows: false);
                        staticArchitecture.Add(bay);
                    }
                    else
                    {
                        Box("Fence proxy", center + Vector3.up * 1.1f, new Vector3(Mathf.Abs(dir.x) > 0.5f ? segLen : 0.24f, 2.2f, Mathf.Abs(dir.z) > 0.5f ? segLen : 0.24f),
                            Mat("WeatheredBrick"), g, isStatic: true);
                    }
                }
            }

            // South perimeter along z = -30 (skipping Main Gate [-35..-25], Night Gate alcove [-5..13], Ambulance Gate [48..58])
            FenceRun(new Vector3(-42f, 0f, -30f), new Vector3(-35f, 0f, -30f), 0f);
            FenceRun(new Vector3(-25f, 0f, -30f), new Vector3(-5f, 0f, -30f), 0f);
            // Recessed Night Gate approach sidewalls along x=-5 and x=13 from z=-30 to z=-20 (frames AP00 without blocking!)
            FenceRun(new Vector3(-5f, 0f, -30f), new Vector3(-5f, 0f, -20f), 90f);
            FenceRun(new Vector3(13f, 0f, -30f), new Vector3(13f, 0f, -20f), -90f);
            FenceRun(new Vector3(13f, 0f, -30f), new Vector3(48f, 0f, -30f), 0f);

            // West perimeter along x = -42 (z = -30..80)
            FenceRun(new Vector3(-42f, 0f, -30f), new Vector3(-42f, 0f, 80f), 90f);
            // East perimeter along x = 58 (z = -30..80)
            FenceRun(new Vector3(58f, 0f, -30f), new Vector3(58f, 0f, 80f), -90f);
            // North perimeter along z = 80 (skipping North Service Gate [10..18])
            FenceRun(new Vector3(-42f, 0f, 80f), new Vector3(10f, 0f, 80f), 180f);
            FenceRun(new Vector3(18f, 0f, 80f), new Vector3(58f, 0f, 80f), 180f);

            // DEC-V331-01 seals the existing public and service openings in R.
            BuildDemolitionGateSeal(realRoot, "K-B", new Vector3(-30f, 0f, -30f), 10f);
            BuildDemolitionGateSeal(realRoot, "K-D", new Vector3(53f, 0f, -30f), 10f);
            BuildDemolitionGateSeal(realRoot, "K-F", new Vector3(14f, 0f, 79.8f), 8f);

            if (!art) return;

            // GATE 1: MAIN PUBLIC ENTRANCE ARCHWAY (Cổng chính at -30, -30) + Main Security Guardhouse
            var mainArch = PlaceBlenderModel("CTCC_ENV_MainHospitalArchGate", g, new Vector3(-30f, 0f, -30f), 0f, pairRB: true);
            staticArchitecture.Add(mainArch);
            Sign("Main hospital arch sign S", "Sign_MainArch", new Vector3(-30f, 4.66f, -30.36f), Vector3.back, new Vector2(4.68f, 0.86f), g, metalBacking: false);
            Sign("Main hospital arch sign N", "Sign_MainArch", new Vector3(-30f, 4.66f, -29.64f), Vector3.forward, new Vector2(4.68f, 0.86f), g, metalBacking: false);
            var mainGuard = PlaceBlenderModel("CTCC_ENV_Gatehouse", g, new Vector3(-23.2f, 0f, -27.5f), 0f, pairRB: true);
            staticArchitecture.Add(mainGuard);
            Lamp("Main gate archway warm glow", LightType.Point, new Vector3(-30f, 4.2f, -31.8f), 6.5f, 19f, new Color(0.98f, 0.74f, 0.42f), perm);

            // GATE 3: EAST AMBULANCE GATE (Cổng cấp cứu at 53, -30) — Cycles PBR Arch Gate + Boom Barrier!
            var ambGate = PlaceBlenderModel("CTCC_ENV_AmbulanceArchGate", g, new Vector3(52.9f, 0f, -30f), 0f, pairRB: true,
                scale: new Vector3(1.42f, 1f, 1f), castShadows: false);
            staticArchitecture.Add(ambGate);
            Sign("Ambulance gate sign", "Sign_AmbulanceGate", new Vector3(52.9f, 3.88f, -30.38f), Vector3.back, new Vector2(5.2f, 0.92f), g, metalBacking: false);
            Lamp("Ambulance gate crimson beacon", LightType.Point, new Vector3(52.9f, 3.55f, -31.6f), 4.8f, 16f, new Color(0.95f, 0.28f, 0.22f), perm);

            // GATE 4: NORTH SERVICE GATE (Cổng hậu cần at 14, 80) — Cycles PBR Industrial Steel Lattice Gate!
            var svcGate = PlaceBlenderModel("CTCC_ENV_ServiceSteelGate", g, new Vector3(14f, 0f, 80f), 180f, pairRB: true,
                scale: new Vector3(1.32f, 1f, 1f), castShadows: false);
            staticArchitecture.Add(svcGate);
            Sign("Service gate sign", "Sign_KF_Service", new Vector3(14f, 2.75f, 79.62f), Vector3.back, new Vector2(3.6f, 0.85f), g, metalBacking: true);
        }

        private void BuildDemolitionGateSeal(Transform realRoot, string gate, Vector3 center, float width)
        {
            var root = Group(gate + " demolition seal", realRoot, center);
            // Keep visible thin core inside sculpted Cycles demolition barrier so V33-Q05 VerifyDemolitionGateSeals
            // verifies MeshRenderer.enabled + SolidLayer + full-width BoxCollider without any z-fighting!
            var colBox = Box(gate + " solid corrugated fence", new Vector3(0f, 1.15f, 0f), new Vector3(width + .08f, 2.24f, .016f),
                Mat("CorrugatedRoofR"), root, solid: true, tile: 1.2f);
            var bc = colBox.GetComponent<BoxCollider>();
            if (bc != null) bc.size = new Vector3(1f, 1.05f, 15f);
            if (art)
            {
                float yaw = center.z < 0f ? 0f : 180f;
                var seal = PlaceBlenderModel("CTCC_ENV_DemolitionFenceSeal", root, Vector3.zero, yaw, pairRB: false, forceAged: true,
                    scale: new Vector3((width + 0.12f) / 6.1f, 1f, 1f), castShadows: false);
                staticArchitecture.Add(seal);
            }
        }

        // -----------------------------------------------------------------------------------------
        // 3. BLOCK K-A — MAIN 3-STORY 1987 HOSPITAL BLOCK (+B1) WRAPPING LOCKED LOC02..LOC08
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKA_MainHospital(Transform perm, Transform realRoot, Transform repRoot, Transform wingPerm, Transform wingRep)
        {
            var g = Group("Block K-A · Main 3F Hospital (1987)", perm);
            var interior = Group("K-A · Background Interior Depth", wingPerm);

            void Bay1987(Vector3 pos, float yaw, bool breeze = false, float widthScale = 1f)
            {
                if (!art)
                {
                    Box("K-A mass", pos + Vector3.up * 2f, new Vector3(4f * widthScale, 4f, 0.3f), Mat("ExteriorFacade"), g, isStatic: true);
                    return;
                }
                string model = breeze ? "CTCC_ENV_StairwellBreezeBay_1987" : "CTCC_ENV_MainFacadeBay_Glazed";
                var obj = PlaceBlenderModel(model, g, pos, yaw, pairRB: true,
                    scale: Mathf.Approximately(widthScale, 1f) ? null : new Vector3(widthScale, 1f, 1f),
                    castShadows: pos.y < 8.5f && pos.z < 16f);
                staticArchitecture.Add(obj);
            }

            // --- A. SOUTH FRONT ELEVATION (z = -8.0, full 33m span x = -15..+18, 3 stories Y=0..12m!) ---
            // Ground floor flanks OUTSIDE locked LOC02 lobby (x in [-1.1..9.1] stays 100% untouched!)
            foreach (float x in new[] { -13.0f, -9.0f, -5.0f })
                Bay1987(new Vector3(x, 0f, -8.0f), 0f);
            BuildS1CourtyardDischarge(g, realRoot);
            // East ground flank (x = 9.1..18.0) — exact full 4.0m corner closure (fixes 0.40m SE cornice gap!)
            foreach (float x in new[] { 11.1f, 15.1f })
                Bay1987(new Vector3(x, 0f, -8.0f), 0f);
            Surface("K-A South ground corner E", new Vector3(17.55f, 2.00f, -7.86f), new Vector3(0.95f, 4.00f, 0.28f),
                "ExteriorFacade", "ExteriorFacadeB", tile: 2.2f, isStatic: true, parent: g);

            // Floors 2 (Y=4.0) & 3 (Y=8.0): full monumental 3-story South elevation across ENTIRE width x=-15..+18!
            // Center bay at x=4.0 directly above reception canopy uses iconic perforated stairwell breeze blocks!
            foreach (float y in new[] { 4.0f, 8.0f })
            {
                foreach (float x in new[] { -12.0f, -8.0f, -4.0f, 0.0f, 4.0f, 8.0f, 12.0f, 16.0f })
                    Bay1987(new Vector3(x, y, -8.0f), 0f, breeze: Mathf.Abs(x - 4.0f) < 0.1f);
                // West end corner closure x=-15..-14
                Surface($"K-A South corner W y={y}", new Vector3(-14.5f, y + 2.0f, -7.86f), new Vector3(1.1f, 4.0f, 0.30f), "ExteriorFacade", "ExteriorFacadeB", tile: 2.2f, isStatic: true, parent: g);
            }
            // Ground-floor brick plinth along exposed K-A front flanks
            var discharge = layout.s1Discharge;
            float westJamb = discharge.x - discharge.width / 2f;
            float eastJamb = discharge.x + discharge.width / 2f;
            Box("K-A plinth W", new Vector3((-14.9f + westJamb) / 2f, 0.42f, -8.05f),
                new Vector3(westJamb + 14.9f, 0.84f, 0.36f), Mat("WeatheredBrick"), g, tile: 1.4f, isStatic: true);
            Box("K-A plinth S1 east jamb", new Vector3((eastJamb - 1.1f) / 2f, 0.42f, -8.05f),
                new Vector3(-1.1f - eastJamb, 0.84f, 0.36f), Mat("WeatheredBrick"), g, tile: 1.4f, isStatic: true);
            Box("K-A plinth E", new Vector3(13.6f, 0.42f, -8.05f), new Vector3(8.8f, 0.84f, 0.36f), Mat("WeatheredBrick"), g, tile: 1.4f, isStatic: true);

            // --- B. WEST ELEVATION (x = -15.0, z = -8..40, 3 stories enclosing S1 West Gallery!) ---
            // Ground floor (z=-6..10, step back to x=-8 north of z=12 per Campus-v0) + Floors 2 & 3!
            void Portal1987(Vector3 pos, float yaw, float widthScale = 1f)
            {
                if (!art) { Bay1987(pos, yaw, false, widthScale); return; }
                var obj = PlaceBlenderModel("CTCC_ENV_MainEntrancePortal_1987", g, pos, yaw, pairRB: true,
                    scale: Mathf.Approximately(widthScale, 1f) ? null : new Vector3(widthScale, 1f, 1f), castShadows: false);
                staticArchitecture.Add(obj);
            }

            foreach (float z in new[] { -6.0f, -2.0f, 2.0f, 6.0f, 10.0f, 14.0f, 18.0f, 22.0f, 26.0f, 30.0f, 34.0f, 38.0f })
            {
                if (z <= 10.5f)
                {
                    if (Mathf.Abs(z - 6.0f) < 0.1f)
                        Portal1987(new Vector3(-15.0f, 0f, z), 90f); // Real glazed double-door portal for K-B <-> K-A Covered Link!
                    else
                        Bay1987(new Vector3(-15.0f, 0f, z), 90f, breeze: Mathf.Abs(z + 2.0f) < 0.1f);
                }
                // Floor 2 encloses S1 West Gallery (x=[-13.7..-11]) with open-air breeze blocks & windows at x=-15!
                Bay1987(new Vector3(-15.0f, 4.0f, z), 90f, breeze: z < 32f && ((int)Mathf.Round(z) % 8 == 2));
                // Floor 3 steps out to x=-17.0 at z>=28.0 (bays 30, 34, 38) to clear S1 Archive Landing (x=-16.2) cleanly!
                float x3 = z >= 29.5f ? -17.0f : -15.0f;
                Bay1987(new Vector3(x3, 8.0f, z), 90f, breeze: z >= 32f);
            }
            // Ground floor step-in closure wall at z=12.0 (x=[-15..-8]) with real glazed double entrance portal (fixes 7m open hole!)
            Portal1987(new Vector3(-11.5f, 0f, 12.0f), 180f);
            Surface("K-A 1F West Step Closure W", new Vector3(-14.25f, 2.0f, 11.86f), new Vector3(1.55f, 4.0f, 0.28f), "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 2.0f, isStatic: true, parent: g);
            Surface("K-A 1F West Step Closure E", new Vector3(-8.75f, 2.0f, 11.86f), new Vector3(1.55f, 4.0f, 0.28f), "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 2.0f, isStatic: true, parent: g);
            // Ground floor step-in wall along x=-8.0 from z=12..40
            foreach (float z in new[] { 14.0f, 18.0f, 22.0f, 26.0f, 30.0f, 34.0f, 38.0f })
                Bay1987(new Vector3(-8.0f, 0f, z), 90f);
            // 1F NW exterior closure at z=40.0 (x=[-8..-6]) — closes 2m open hole into KA-108W!
            Surface("K-A 1F NW Wall Closure", new Vector3(-7.0f, 2.0f, 39.86f), new Vector3(2.12f, 4.0f, 0.28f), "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 2.0f, isStatic: true, parent: g);
            // West wing underside soffit slab at y=3.90 (x=[-15..-8], z=[12..40]) supporting overhanging 2F S1 gallery
            Surface("K-A West gallery soffit", new Vector3(-11.5f, 3.85f, 26.0f), new Vector3(7.2f, 0.28f, 28.4f), "BaseTrim", "PlasterB", tile: 2.2f, isStatic: true, parent: g);
            // Square concrete columns supporting overhanging West 2F gallery
            for (float z = 14f; z <= 38f; z += 6f)
                Box($"K-A West colonnade col z={z}", new Vector3(-14.6f, 1.92f, z), new Vector3(0.42f, 3.84f, 0.42f), Mat("ExteriorFacade"), g, isStatic: true);

            // --- C. EAST ELEVATION (x = 18.0, z = -8..40 on 1F/2F; on 3F steps to x = 10.5 cleanly NORTH of Light Court z=14.1!) ---
            foreach (float y in new[] { 0f, 4.0f })
            {
                foreach (float z in new[] { -6.0f, -2.0f, 2.0f, 6.0f, 10.0f, 14.0f, 18.0f, 22.0f, 26.0f, 30.0f, 34.0f, 38.0f })
                {
                    // On Ground floor, skip z in [14..32] where K-D Emergency connects directly onto K-A East!
                    if (y < 0.5f && z >= 13.5f && z <= 32.5f) continue;
                    Bay1987(new Vector3(18.0f, y, z), -90f);
                }
            }
            // Floor 3 East elevation: full x=18.0 up to exact z=14.1 (clears Light Court 100%!), then x=10.5 across z=[14.1..40.0]
            foreach (float z in new[] { -6.0f, -2.0f, 2.0f, 6.0f, 10.0f })
                Bay1987(new Vector3(18.0f, 8.0f, z), -90f);
            Bay1987(new Vector3(18.0f, 8.0f, 13.05f), -90f, widthScale: 2.1f / 4.0f);
            for (int i = 0; i < 6; i++)
            {
                float step = 25.9f / 6f;
                Bay1987(new Vector3(10.5f, 8.0f, 14.1f + (i + 0.5f) * step), -90f, widthScale: step / 4.0f);
            }

            // --- D. NORTH CORE ELEVATION (x = -6..10, z = 40..50, 2 stories enclosing LOC06 Duty Corridor — ZERO 48..50m gap!) ---
            foreach (float y in new[] { 0f, 4.0f })
            {
                foreach (float x in new[] { -4.0f, 0.0f, 4.0f, 8.0f })
                    Bay1987(new Vector3(x, y, 50.0f), 180f);
                // West wall x=-6.0 spans exact 10.0m (z=40..50) in 3 zero-gap bays
                for (int i = 0; i < 3; i++)
                {
                    float step = 10.0f / 3f;
                    Bay1987(new Vector3(-6.0f, y, 40.0f + (i + 0.5f) * step), 90f, widthScale: step / 4.0f);
                }
                // East wall x=10.0: 2 regular bays (z=40..46) + Glazed Double-Door Bridge Portal at z=48.0 (z=46..50) matching 2-Story K-A <-> K-C Bridge!
                Bay1987(new Vector3(10.0f, y, 41.5f), -90f, widthScale: 0.75f);
                Bay1987(new Vector3(10.0f, y, 44.5f), -90f, widthScale: 0.75f);
                Portal1987(new Vector3(10.0f, y, 48.0f), -90f);
            }
            // Floor 1 & 2 North wall closure outside LOC06 core (z=40: west [-15..-6] on 2F, east [10..18] on 1F/2F)
            Bay1987(new Vector3(-12.75f, 4.0f, 40.0f), 180f, widthScale: 1.125f);
            Bay1987(new Vector3(-8.25f, 4.0f, 40.0f), 180f, widthScale: 1.125f);
            foreach (float y in new[] { 0f, 4.0f })
            {
                Bay1987(new Vector3(12.0f, y, 40.0f), 180f);
                Bay1987(new Vector3(16.0f, y, 40.0f), 180f);
            }
            // Floor 3 North wall closing behind LOC07/08 at z=40 (clean non-overlapping 7-bay span x=[-17..10.5]!)
            for (int i = 0; i < 7; i++)
            {
                float step = 27.5f / 7f;
                Bay1987(new Vector3(-17.0f + (i + 0.5f) * step, 8.0f, 40.0f), 180f, widthScale: step / 4.0f);
            }
            // Floor 3 step-in return walls closing exact West (z=28.0, x=[-17..-15]) + underside cantilever slab & exact East (z=14.1, x=[10.5..18.0])!
            Surface("K-A 3F West step return", new Vector3(-16.0f, 10.0f, 28.0f), new Vector3(2.12f, 4.0f, 0.28f), "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 2.0f, isStatic: true, parent: g);
            Surface("K-A 3F West cantilever soffit", new Vector3(-16.0f, 7.88f, 34.0f), new Vector3(2.18f, 0.26f, 12.16f), "BaseTrim", "PlasterB", solid: true, tile: 2.2f, isStatic: true, parent: g);
            Surface("K-A 3F East step return", new Vector3(14.28f, 10.0f, 14.12f), new Vector3(7.60f, 4.0f, 0.32f), "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 2.0f, isStatic: true, parent: g);
            Surface("K-A 3F East step cornice", new Vector3(14.28f, 11.86f, 14.12f), new Vector3(7.72f, 0.28f, 0.48f), "BaseTrim", "PlasterB", solid: false, tile: 2.0f, isStatic: true, parent: g);

            // --- E. INNER LIGHT COURT (SÂN SÁNG: x=[5.6..14.2], z=[8.1..14.1]) — HERO VIEW OUT ROOM 101 WINDOWS! ---
            // Opposite North wall of light court at z=14.1: 1F/2F span full [5.6..14.2]; 3F window bay spans [5.6..10.5] backing KA-303 while [10.5..14.2] is solid ochre facade backing open 2F East Terrace!
            foreach (float y in new[] { 0f, 4.0f })
            {
                Bay1987(new Vector3(7.75f, y, 14.1f), 0f, widthScale: 1.075f);
                Bay1987(new Vector3(12.05f, y, 14.1f), 0f, widthScale: 1.075f);
            }
            Bay1987(new Vector3(8.05f, 8.0f, 14.1f), 0f, widthScale: 4.9f / 4.0f);
            // East wall (x=14.2) & West wall (x=5.6) span 6.0m (z=8.1..14.1): 2 scaled 3.0m bays seal 100% of corners!
            foreach (float y in new[] { 0f, 4.0f, 8.0f })
            {
                Bay1987(new Vector3(14.2f, y, 9.6f), 90f, widthScale: 0.75f);
                Bay1987(new Vector3(14.2f, y, 12.6f), 90f, widthScale: 0.75f);
            }
            foreach (float y in new[] { 4.0f, 8.0f })
            {
                Bay1987(new Vector3(5.6f, y, 9.6f), -90f, widthScale: 0.75f);
                Bay1987(new Vector3(5.6f, y, 12.6f), -90f, widthScale: 0.75f);
            }
            // South wall of light court directly ABOVE Room 101's 3 windows (Floor 2 & Floor 3 at z=8.1 facing North!)
            foreach (float y in new[] { 4.0f, 8.0f })
            {
                Bay1987(new Vector3(7.75f, y, 8.1f), 180f, widthScale: 1.075f);
                Bay1987(new Vector3(12.05f, y, 8.1f), 180f, widthScale: 1.075f);
            }
            // Dark structural corner seals around the 4 light-court corners (west piers start above ground-floor ceiling y=3.70 so ZERO bleed into HALL east wall!)
            foreach (var c in new[] { (5.6f, 8.1f, true), (14.2f, 8.1f, false), (5.6f, 14.1f, true), (14.2f, 14.1f, false) })
                Box("LightCourt corner pier", new Vector3(c.Item1, c.Item3 ? 7.85f : 6.0f, c.Item2), new Vector3(0.45f, c.Item3 ? 8.30f : 12.0f, 0.45f), Mat("BaseTrim"), g, isStatic: true);

            // --- F. K-A ROOF SLAB (+11.70m), PARAPET, PITCHED CORRUGATED OVER-ROOF & ROOFTOP WATER TANKS ---
            // Split flat roof slabs around the open Inner Light Court (x=[5.6..14.2], z=[8.1..14.1]) using RooftopConcreteR/B!
            Surface("K-A Roof slab South", new Vector3(1.5f, 11.82f, 0.0f), new Vector3(33.4f, 0.28f, 16.2f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.5f, isStatic: true, parent: g);
            Surface("K-A Roof slab West-Mid", new Vector3(-4.7f, 11.82f, 11.1f), new Vector3(20.6f, 0.28f, 6.2f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.5f, isStatic: true, parent: g);
            Surface("K-A Roof slab East-Mid", new Vector3(16.1f, 11.82f, 11.1f), new Vector3(4.0f, 0.28f, 6.2f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.0f, isStatic: true, parent: g);
            Surface("K-A Roof slab North-3F", new Vector3(-3.2f, 11.82f, 27.15f), new Vector3(28.0f, 0.28f, 25.9f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.5f, isStatic: true, parent: g);
            Surface("K-A Roof slab East-2F terrace", new Vector3(14.25f, 7.82f, 27.15f), new Vector3(7.6f, 0.28f, 25.8f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.2f, isStatic: true, parent: g);
            Surface("K-A Roof slab North-2F wing", new Vector3(2.0f, 7.82f, 45.0f), new Vector3(16.4f, 0.28f, 10.4f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.2f, isStatic: true, parent: g);

            // Rooftop parapet trim around South 3F main roofline (weathered ExteriorConcreteR/B!)
            Box("K-A Parapet South", new Vector3(1.5f, 12.18f, -8.05f), new Vector3(33.4f, 0.65f, 0.30f), Mat("ExteriorFacade"), g, isStatic: true);
            Surface("K-A Parapet Copings", new Vector3(1.5f, 12.54f, -8.05f), new Vector3(33.6f, 0.14f, 0.44f), "ExteriorConcreteR", "ExteriorConcreteB", tile: 2.5f, isStatic: true, parent: g);

            if (art)
            {
                // Pitched corrugated-iron tropical heat-shield roof modules atop K-A South & North 3F ridges
                foreach (float rx in new[] { -10.5f, -2.5f, 5.5f, 13.5f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(rx, 11.95f, -3.5f), 0f, pairRB: true, castShadows: false));
                foreach (float rx in new[] { -11.0f, -3.0f, 5.0f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(rx, 11.95f, 27.5f), 0f, pairRB: true, castShadows: false));
                // Rooftop stainless-steel water tank clusters positioned cleanly clear of pitched roof & lift/stair penthouses!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_RooftopTankCluster", g, new Vector3(10.5f, 11.95f, 4.4f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_RooftopTankCluster", g, new Vector3(-3.5f, 11.95f, 34.5f), 180f, pairRB: true, castShadows: false));

                // Background contextual plaques on K-A outer/upper facades
                Sign("K-A Ward 201 sign", "Sign_Ward201", new Vector3(7.9f, 6.72f, 14.02f), Vector3.back, new Vector2(0.92f, 0.32f), g, metalBacking: true);
                Sign("K-A Ward 202 sign", "Sign_Ward202", new Vector3(11.9f, 6.72f, 14.02f), Vector3.back, new Vector2(0.92f, 0.32f), g, metalBacking: true);
            }

            // B-layer warm interior window glow fills inside K-A South ground flanks & light-court rooms
            Lamp("K-A West flank interior B", LightType.Point, new Vector3(-9.0f, 2.5f, -5.0f), 2.8f, 11f, new Color(0.86f, 0.96f, 0.86f), wingRep);
        }

        // -----------------------------------------------------------------------------------------
        // 4. BLOCK K-B — 2-STORY OUTPATIENT CLINIC WING (1998-2002: x=[-38..-22], z=[-8..28])
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKB_OutpatientWing(Transform perm, Transform realRoot, Transform repRoot, Transform wingPerm, Transform wingRep)
        {
            var g = Group("Block K-B · Outpatient Clinic 2F (2002)", perm);

            void Bay2002(Vector3 pos, float yaw)
            {
                if (!art)
                {
                    Box("K-B bay", pos + Vector3.up * 2f, new Vector3(4f, 4f, 0.3f), Mat("CampusStuccoR"), g, isStatic: true);
                    return;
                }
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, pos, yaw, pairRB: true, castShadows: false));
            }

            // Base concrete plinth & interior floor slabs (Ground Y=0, Floor 2 Y=4 split around SW Stairwell [-37.7..-35.0, -7.6..0.6], Roof Y=8)
            Box("K-B plinth", new Vector3(-30f, 0.15f, 10f), new Vector3(16.6f, 0.32f, 36.6f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-B Floor 2 slab East", new Vector3(-28.45f, 3.92f, 10f), new Vector3(13.1f, 0.24f, 36.2f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-B Floor 2 slab NW", new Vector3(-36.55f, 3.92f, 14.35f), new Vector3(3.1f, 0.24f, 27.5f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-B Roof slab", new Vector3(-30f, 7.92f, 10f), new Vector3(16.6f, 0.26f, 36.6f), Mat("BaseTrim"), g, isStatic: true);

            // 4 modular elevations across Floor 1 & Floor 2 — with REAL double-leaf glazed entrance portals at South Portico & East K-A Link!
            foreach (float y in new[] { 0f, 4.0f })
            {
                // South front (z=-8): on 1F center [-32..-28] is real glazed hospital entrance portal under portico (zero AC boxes blocking entry!)
                if (y < 0.5f && art)
                {
                    Bay2002(new Vector3(-36f, y, -8f), 0f);
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-33f, y, -8f), 0f, pairRB: true, scale: new Vector3(0.5f, 1f, 1f), castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicEntrancePortal_2002", g, new Vector3(-30f, y, -8f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-27f, y, -8f), 0f, pairRB: true, scale: new Vector3(0.5f, 1f, 1f), castShadows: false));
                    Bay2002(new Vector3(-24f, y, -8f), 0f);
                    foreach (float x in new[] { -36f, -32f, -28f, -24f })
                        Bay2002(new Vector3(x, y, 28f), 180f);
                }
                else
                {
                    foreach (float x in new[] { -36f, -32f, -28f, -24f })
                    {
                        Bay2002(new Vector3(x, y, -8f), 0f);
                        Bay2002(new Vector3(x, y, 28f), 180f);
                    }
                }
                // East courtyard elevation (x=-22, facing K-A & LOC01!) & West elevation (x=-38): 9 bays z=-6..26
                for (float z = -6f; z <= 26f; z += 4f)
                {
                    if (y < 0.5f && art && Mathf.Abs(z - 6f) < 0.1f)
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicEntrancePortal_2002", g, new Vector3(-22f, y, z), -90f, pairRB: true, castShadows: false));
                    else
                        Bay2002(new Vector3(-22f, y, z), -90f);
                    Bay2002(new Vector3(-38f, y, z), 90f);
                }
            }

            // Ground-floor South Entrance Portico Canopy (projecting to z=-11.2 over Main Outpatient Entry)
            Box("K-B Entry canopy slab", new Vector3(-30f, 3.45f, -9.6f), new Vector3(8.4f, 0.28f, 3.4f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-B Entry canopy fascia", new Vector3(-30f, 3.55f, -11.3f), new Vector3(8.5f, 0.52f, 0.14f), Mat("DadoR"), g, isStatic: true);
            foreach (float cx in new[] { -33.6f, -26.4f })
                Box($"K-B Portico col {cx}", new Vector3(cx, 1.72f, -10.8f), new Vector3(0.38f, 3.44f, 0.38f), Mat("CampusStuccoR"), g, isStatic: true);

            if (art)
            {
                // Pitched corrugated iron roof along K-B length (Y=8.0, 2 rows x 4 modules)
                for (float z = -4f; z <= 24f; z += 8f)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(-34f, 8.05f, z), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(-26f, 8.05f, z), 90f, pairRB: true, castShadows: false));
                }
                // Departmental Fascia Signs visible from Main Gate AND Night Courtyard!
                Sign("K-B Main Sign S", "Sign_KB_Outpatient", new Vector3(-30f, 4.45f, -8.38f), Vector3.back, new Vector2(5.6f, 1.15f), g, metalBacking: true);
                Sign("K-B East Courtyard Sign", "Sign_KB_Outpatient", new Vector3(-21.62f, 4.45f, 0.0f), Vector3.right, new Vector2(5.2f, 1.05f), g, metalBacking: true);
                Sign("K-B Pharmacy Sign", "Sign_Pharmacy", new Vector3(-21.62f, 2.85f, -5.8f), Vector3.right, new Vector2(2.1f, 0.65f), g, metalBacking: true);

                // Concrete parking apron pad (top at y=+0.08m -> eliminates 24cm floating motorbikes over lawn!)
                Surface("K-B Parking Concrete Apron", new Vector3(-37.2f, -0.04f, -16.5f), new Vector3(5.6f, 0.24f, 14.8f),
                    "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.0f, isStatic: true, parent: g);
                // Patient Motorbike Parking Shelters (Nhà xe bệnh nhân) + 2 parked commuter motorbikes seated flush on concrete apron!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ParkingShedBay", g, new Vector3(-37.5f, 0.08f, -19.5f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ParkingShedBay", g, new Vector3(-37.5f, 0.08f, -13.5f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_CommuterMotorbike", g, new Vector3(-36.9f, 0.08f, -19.8f), 78f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_CommuterMotorbike", g, new Vector3(-36.9f, 0.08f, -14.2f), 102f, pairRB: true, castShadows: false));
                // Exterior terrazzo waiting benches kept in CAMPUS_EXT so they never vanish when CAMPUS_WINGS unloads!
                foreach (float bz in new[] { -4f, 10f, 18f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_TerrazzoBench", g, new Vector3(-20.6f, 0f, bz), -90f, pairRB: true, castShadows: false));
            }

            // Subtle K-B canopy lighting (warm dim security in R, crisp outpatient tubes in B!)
            Lamp("K-B canopy porch R", LightType.Point, new Vector3(-30f, 3.1f, -9.8f), 3.6f, 14f, new Color(0.86f, 0.72f, 0.50f), realRoot);
            Lamp("K-B canopy tubes B", LightType.Point, new Vector3(-30f, 3.1f, -9.8f), 6.2f, 18f, new Color(0.88f, 0.96f, 0.88f), repRoot);
            Lamp("K-B east facade wash B", LightType.Point, new Vector3(-19.5f, 3.4f, 2.0f), 4.5f, 16f, new Color(0.84f, 0.94f, 0.86f), wingRep);
        }

        // -----------------------------------------------------------------------------------------
        // 5. BLOCK K-D — EMERGENCY DEPARTMENT & AMBULANCE CANOPY (1995-2000: x=[18..43], z=[14..32])
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKD_EmergencyWing(Transform perm, Transform realRoot, Transform repRoot, Transform wingPerm, Transform wingRep)
        {
            var g = Group("Block K-D · Emergency & Ambulance Wing", perm);
            var interior = Group("K-D · Trauma & Observation Interior", wingPerm);

            // Main K-D 1-story tall emergency mass (x=[18..43], z=[14..32], height 4.25m + parapet)
            Box("K-D floor plinth", new Vector3(30.5f, 0.08f, 23.0f), new Vector3(25.4f, 0.24f, 18.4f), Mat("ExteriorConcreteR"), g, isStatic: true);
            Surface("K-D roof slab", new Vector3(30.5f, 4.32f, 23.0f), new Vector3(25.6f, 0.28f, 18.6f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.2f, isStatic: true, parent: g);
            Box("K-D red parapet band S", new Vector3(30.5f, 4.66f, 13.85f), new Vector3(25.6f, 0.42f, 0.28f), Mat("RedPaint"), g, isStatic: true);
            Box("K-D red parapet band E", new Vector3(43.15f, 4.66f, 23.0f), new Vector3(0.28f, 0.42f, 18.6f), Mat("RedPaint"), g, isStatic: true);
            Box("K-D parapet N", new Vector3(30.5f, 4.66f, 32.15f), new Vector3(25.6f, 0.42f, 0.28f), Mat("CampusStuccoR"), g, isStatic: true);

            // Transition bridge bay connecting locked LOC04 East (x=9.2..18.0, z=14.2..22.0 — clears LightCourt z<=14.1!)
            Box("K-D to LOC04 bridge roof", new Vector3(13.6f, 3.85f, 18.1f), new Vector3(8.8f, 0.26f, 7.8f), Mat("BaseTrim"), g, isStatic: true);
            Surface("K-D to LOC04 bridge floor", new Vector3(13.6f, -0.05f, 18.1f), new Vector3(8.8f, 0.16f, 7.8f), "FloorR", "FloorB", tile: 2.0f, isStatic: true, parent: g);

            if (art)
            {
                // Exact zero-gap glazed 2002 clinical facades wrapping K-D South (z=14), North (z=32) [25m = 6 bays @ 1.042] & East (x=43) [18m = 5 bays @ 0.90]
                for (int i = 0; i < 6; i++)
                {
                    float step = 25.0f / 6f;
                    float bx = 18.0f + (i + 0.5f) * step;
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(bx, 0f, 14f), 0f, pairRB: true, scale: new Vector3(step / 4f, 1f, 1f), castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(bx, 0f, 32f), 180f, pairRB: true, scale: new Vector3(step / 4f, 1f, 1f), castShadows: false));
                }
                for (int i = 0; i < 5; i++)
                {
                    float step = 18.0f / 5f;
                    float bz = 14.0f + (i + 0.5f) * step;
                    if (i == 2)
                        AddAmbulanceEntrance(g, realRoot, repRoot, bz, step);
                    else
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(43f, 0f, bz), -90f, pairRB: true, scale: new Vector3(step / 4f, 1f, 1f), castShadows: false));
                }

                // HERO AMBULANCE PORTE-COCHÈRE (Mái đón xe cấp cứu: x=[43..49.5], z=[16..29], yaw=-90 projects East!)
                var canopy = PlaceBlenderModel("CTCC_ENV_AmbulanceCanopy", g, new Vector3(43.0f, 0f, 22.5f), -90f, pairRB: true, castShadows: false);
                staticArchitecture.Add(canopy);
                // Grounded contact AO under all 4 K-D canopy plinths + mineral drain-runoff stains at the 2 downspout catch basins (R)
                foreach (float cz in new[] { 16.90f, 20.60f, 24.40f, 28.10f })
                    Decal($"KD_ColBaseAO_{cz:F1}", "BedContact", new Vector3(48.85f, 0.012f, cz), Vector3.up, 1.05f, 1.05f, 0.18f, perm, 0.62f, drawDistance: 34f);
                Decal("KD_CanopyDrainRunoff_S", "Interior_DrainDeposit", new Vector3(48.35f, 0.013f, 16.90f), Vector3.up, 1.20f, 1.35f, 0.14f, realRoot, 0.80f, 12f, drawDistance: 34f);
                Decal("KD_CanopyDrainRunoff_N", "Interior_DrainDeposit", new Vector3(48.35f, 0.013f, 28.10f), Vector3.up, 1.20f, 1.35f, 0.14f, realRoot, 0.80f, -14f, drawDistance: 34f);
                Decal("KD_CanopyEaveDripSplash_R", "DampFloor", new Vector3(49.75f, 0.014f, 22.50f), Vector3.up, 1.15f, 12.8f, 0.12f, realRoot, 0.68f, 0f, drawDistance: 38f);

                // Illuminated Crimson 'CẤP CỨU · EMERGENCY' signs (East facing Ambulance Road AND South facing LOC01 Courtyard!)
                Sign("KD Emergency Roof Sign E", "Sign_KD_Emergency", new Vector3(49.54f, 5.52f, 22.5f), Vector3.right, new Vector2(5.4f, 1.38f), g, metalBacking: false);
                // South-facing rooftop crimson lightbox directly visible from LOC01 Courtyard diagonal (x=7.2, z=-17)!
                Box("KD South Sign Box", new Vector3(24.5f, 5.45f, 14.0f), new Vector3(5.6f, 1.52f, 0.36f), Mat("MetalOld"), g, isStatic: true);
                Sign("KD Emergency Roof Sign S", "Sign_KD_Emergency", new Vector3(24.5f, 5.45f, 13.79f), Vector3.back, new Vector2(5.35f, 1.36f), g, metalBacking: false);
                Sign("KD XRay Plaque", "Sign_XRay", new Vector3(36.0f, 2.85f, 13.85f), Vector3.back, new Vector2(2.2f, 0.68f), g, metalBacking: true);

                // Museum-Grade Cycles-Baked 1995-2002 Vietnamese Hospital Ambulance Van under Porte-Cochère!
                // Active clean gloss-white operational van in B (2005); rain-streaked road-grime derelict in R (2012)!
                var ambB = PlaceBlenderModel("CTCC_PROP_VintageAmbulance", repRoot, new Vector3(46.5f, 0f, 22.5f), 0f, pairRB: false, castShadows: false);
                var ambR = PlaceBlenderModel("CTCC_PROP_VintageAmbulance", realRoot, new Vector3(47.2f, 0f, 11.2f), 28f, pairRB: true, forceAged: true, castShadows: false);
                staticArchitecture.Add(ambB);
                staticArchitecture.Add(ambR);

                // Faded Vietnamese ambulance bay road markings ('CẤP CỨU · KHÔNG ĐỖ XE') on wet asphalt apron!
                Decal("KD_AmbulanceRoadMark_A", "RoadCrosswalkMark", new Vector3(46.6f, 0.04f, 22.5f), Vector3.up, 4.4f, 6.2f, 0.42f, perm, 0.88f, 0f);
                Decal("KD_AmbulanceRoadMark_B", "RoadCrosswalkMark", new Vector3(50.2f, 0.04f, 15.5f), Vector3.up, 4.2f, 5.6f, 0.42f, perm, 0.82f, 0f);
                // Subtle cool-crimson strobe & headlamp catch-light sculpting the derelict ambulance silhouette in C08 & C24!
                Lamp("KD Ambulance strobe rim R", LightType.Point, new Vector3(46.8f, 2.55f, 12.4f), 2.8f, 9.5f, new Color(0.95f, 0.26f, 0.20f), realRoot);
                Lamp("KD Ambulance hood moon fill R", LightType.Point, new Vector3(50.2f, 1.95f, 9.8f), 2.9f, 11.5f, new Color(0.64f, 0.78f, 0.90f), realRoot);
            }

            // Iconic Crimson Emergency Canopy & South Lightbox Spill (creates unforgettable landmark glow in night fog!)
            Lamp("KD South Emergency Crimson Glow", LightType.Point, new Vector3(24.5f, 5.2f, 12.2f), 7.5f, 22f, new Color(0.95f, 0.22f, 0.16f), perm);
            Lamp("KD Ambulance Canopy Crimson Glow R", LightType.Point, new Vector3(46.8f, 3.85f, 22.5f), 5.5f, 18f, new Color(0.92f, 0.28f, 0.20f), realRoot);
            Lamp("KD Ambulance Canopy Flood B", LightType.Point, new Vector3(46.8f, 3.85f, 22.5f), 9.5f, 22f, new Color(0.92f, 0.98f, 0.92f), repRoot);
            Lamp("KD Trauma Interior B", LightType.Point, new Vector3(28.0f, 3.4f, 22.5f), 5.5f, 18f, new Color(0.86f, 0.96f, 0.88f), wingRep);
        }

        // -----------------------------------------------------------------------------------------
        // 6. BLOCK K-C — 3-STORY INPATIENT WARD BLOCK (2001-2004: x=[22..48], z=[46..68], 56 beds)
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKC_InpatientWing(Transform perm, Transform realRoot, Transform repRoot, Transform wingPerm, Transform wingRep)
        {
            var g = Group("Block K-C · Inpatient Ward 3F (2004)", perm);

            Box("K-C plinth", new Vector3(35f, 0.14f, 57f), new Vector3(26.4f, 0.30f, 22.4f), Mat("BaseTrim"), g, isStatic: true);
            // Split 2F & 3F structural slabs cleanly around K-C East Stairwell opening x=[44.85..47.85], z=[54.2..62.2]!
            foreach (float y in new[] { 4.0f, 8.0f })
            {
                Box($"K-C slab W y={y}", new Vector3(33.325f, y - 0.08f, 57f), new Vector3(23.05f, 0.24f, 22.4f), Mat("BaseTrim"), g, isStatic: true);
                Box($"K-C slab ES y={y}", new Vector3(46.525f, y - 0.08f, 50.0f), new Vector3(3.35f, 0.24f, 8.4f), Mat("BaseTrim"), g, isStatic: true);
                Box($"K-C slab EN y={y}", new Vector3(46.525f, y - 0.08f, 65.2f), new Vector3(3.35f, 0.24f, 6.0f), Mat("BaseTrim"), g, isStatic: true);
            }
            Box("K-C slab Roof y=12", new Vector3(35f, 11.92f, 57f), new Vector3(26.4f, 0.24f, 22.4f), Mat("BaseTrim"), g, isStatic: true);

            if (art)
            {
                // Exact zero-gap glazed 2004 balconies (26m = 7 bays @ 0.929) & E/W flanks (22m = 6 bays @ 0.917)
                foreach (float y in new[] { 0f, 4.0f, 8.0f })
                {
                    for (int i = 0; i < 7; i++)
                    {
                        float stepX = 26.0f / 7f;
                        float bx = 22.0f + (i + 0.5f) * stepX;
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WardBalconyBay_Glazed", g, new Vector3(bx, y, 46f), 0f, pairRB: true, scale: new Vector3(stepX / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(bx, y, 68f), 180f, pairRB: true, scale: new Vector3(stepX / 4f, 1f, 1f), castShadows: false));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float stepZ = 22.0f / 6f;
                        float bz = 46.0f + (i + 0.5f) * stepZ;
                        bool stair = i == 2 || i == 3;
                        staticArchitecture.Add(PlaceBlenderModel(stair ? "CTCC_ENV_StairwellBreezeBay_1987" : "CTCC_ENV_ClinicFacadeBay_Glazed",
                            g, new Vector3(48f, y, bz), -90f, pairRB: true, scale: new Vector3(stepZ / 4f, 1f, 1f), castShadows: false));
                        // West bay i=0 (z=47.83) on 1F & 2F is real Glazed Double-Door Bridge Portal connecting K-A <-> K-C!
                        string westModel = (i == 0 && y < 7.5f) ? "CTCC_ENV_ClinicEntrancePortal_2002" : "CTCC_ENV_ClinicFacadeBay_Glazed";
                        staticArchitecture.Add(PlaceBlenderModel(westModel, g, new Vector3(22f, y, bz), 90f, pairRB: true, scale: new Vector3(stepZ / 4f, 1f, 1f), castShadows: false));
                    }
                }
                // Pitched corrugated metal roof + rooftop stainless water tank cluster
                for (float x = 26f; x <= 44f; x += 8f)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(x, 12.1f, 52.5f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(x, 12.1f, 61.5f), 0f, pairRB: true, castShadows: false));
                }
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_RooftopTankCluster", g, new Vector3(36f, 12.1f, 57f), 0f, pairRB: true, castShadows: false));
                Sign("K-C Inpatient Sign", "Sign_KC_Inpatient", new Vector3(35f, 12.45f, 44.55f), Vector3.back, new Vector2(6.8f, 1.25f), g, metalBacking: true);
            }
            else
            {
                Box("K-C mass", new Vector3(35f, 6.0f, 57f), new Vector3(26f, 12f, 22f), Mat("CampusStuccoR"), g, isStatic: true);
            }

            // Subtle upper-balcony night beacon (cool moonlit presence in R, operational floor glow in B!)
            Lamp("K-C South balconies B F2", LightType.Point, new Vector3(35f, 6.5f, 42.5f), 8.5f, 26f, new Color(0.84f, 0.94f, 0.85f), repRoot);
            Lamp("K-C South balconies R moon", LightType.Point, new Vector3(35f, 8.5f, 41.0f), 4.5f, 26f, new Color(0.46f, 0.64f, 0.78f), realRoot);
        }

        // -----------------------------------------------------------------------------------------
        // 7. BLOCK K-E — 2-STORY ADMINISTRATION & RECORDS BLOCK (1990s: x=[-40..-26], z=[41..63])
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKE_AdminWing(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Block K-E · Administration 2F", perm);

            Box("K-E plinth", new Vector3(-33f, 0.14f, 52f), new Vector3(14.4f, 0.30f, 22.4f), Mat("BaseTrim"), g, isStatic: true);
            // Split K-E 2F structural slab cleanly around SW Stairwell shaft x=[-39.7..-37.0], z=[41.4..48.2]!
            Box("K-E floor2 slab East", new Vector3(-31.4f, 3.92f, 52f), new Vector3(11.2f, 0.24f, 22.4f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-E floor2 slab NW", new Vector3(-38.6f, 3.92f, 55.7f), new Vector3(3.2f, 0.24f, 15.0f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-E roof slab", new Vector3(-33f, 7.92f, 52f), new Vector3(14.6f, 0.26f, 22.6f), Mat("BaseTrim"), g, isStatic: true);

            if (art)
            {
                // Exact zero-gap glazed 2002 clinical facades (S/N 14m = 4 bays; East 1F features real Glazed Double-Door Entry Portal at z=52.0!)
                foreach (float y in new[] { 0f, 4.0f })
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float stepX = 14.0f / 4f;
                        float bx = -40.0f + (i + 0.5f) * stepX;
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(bx, y, 41f), 0f, pairRB: true, scale: new Vector3(stepX / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(bx, y, 63f), 180f, pairRB: true, scale: new Vector3(stepX / 4f, 1f, 1f), castShadows: false));
                    }
                    if (y < 0.5f)
                    {
                        // East 1F (22m z=41..63): [41..45.5]=4.5m, [45.5..50.0]=4.5m, [50.0..54.0]=PORTAL 4m, [54.0..58.5]=4.5m, [58.5..63.0]=4.5m
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-26f, y, 43.25f), -90f, pairRB: true, scale: new Vector3(4.5f / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-26f, y, 47.75f), -90f, pairRB: true, scale: new Vector3(4.5f / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicEntrancePortal_2002", g, new Vector3(-26f, y, 52.0f), -90f, pairRB: true, castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-26f, y, 56.25f), -90f, pairRB: true, scale: new Vector3(4.5f / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-26f, y, 60.75f), -90f, pairRB: true, scale: new Vector3(4.5f / 4f, 1f, 1f), castShadows: false));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        float stepZ = 22.0f / 6f;
                        float bz = 41.0f + (i + 0.5f) * stepZ;
                        if (y >= 0.5f)
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-26f, y, bz), -90f, pairRB: true, scale: new Vector3(stepZ / 4f, 1f, 1f), castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ClinicFacadeBay_Glazed", g, new Vector3(-40f, y, bz), 90f, pairRB: true, scale: new Vector3(stepZ / 4f, 1f, 1f), castShadows: false));
                    }
                }
                // K-E East Admin Entry Portico Canopy & Concrete Steps facing central garden (x=-24.6, z=52.0)
                Box("K-E Entry Canopy", new Vector3(-24.6f, 3.35f, 52.0f), new Vector3(2.8f, 0.24f, 5.2f), Mat("BaseTrim"), g, isStatic: true);
                foreach (float cz in new[] { 49.8f, 54.2f })
                    Box($"K-E Entry Col {cz}", new Vector3(-23.4f, 1.68f, cz), new Vector3(0.32f, 3.36f, 0.32f), Mat("CampusStuccoR"), g, isStatic: true);
                for (float z = 46f; z <= 58f; z += 8f)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(-36.5f, 8.05f, z), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(-29.5f, 8.05f, z), 90f, pairRB: true, castShadows: false));
                }
                Sign("K-E Admin Sign", "Sign_KE_Admin", new Vector3(-25.62f, 4.45f, 52f), Vector3.right, new Vector2(5.0f, 1.05f), g, metalBacking: true);
            }
            else
            {
                Box("K-E mass", new Vector3(-33f, 3.8f, 52f), new Vector3(14f, 7.6f, 22f), Mat("CampusStuccoR"), g, isStatic: true);
            }
        }

        // -----------------------------------------------------------------------------------------
        // 8. BLOCK K-F — LOGISTICS, KITCHEN, LAUNDRY, BOILER & 17.5m HOSPITAL WATER TOWER
        // -----------------------------------------------------------------------------------------
        private void BuildBlockKF_LogisticsAndWaterTower(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Block K-F · Logistics & Water Tower", perm);

            // Real structural plinth & roof slab (replaces solid cube shell so K-F houses real 4-bay interior!)
            Box("K-F concrete plinth", new Vector3(-2f, 0.08f, 66f), new Vector3(24.4f, 0.16f, 14.4f), Mat("ExteriorConcreteR"), g, isStatic: true);
            Surface("K-F roof slab", new Vector3(-2f, 4.04f, 66f), new Vector3(24.6f, 0.22f, 14.6f), "RooftopConcreteR", "RooftopConcreteB", tile: 4.0f, isStatic: true, parent: g);
            // East loading dock apron & canopy facing North Service Road (x=10..12.8, z=61..71)
            Box("K-F loading dock slab", new Vector3(11.0f, 0.42f, 66f), new Vector3(2.2f, 0.84f, 10.0f), Mat("BaseTrim"), g, isStatic: true);
            Box("K-F loading dock canopy", new Vector3(11.4f, 3.65f, 66f), new Vector3(3.0f, 0.16f, 10.6f), Mat("CorrugatedRoofR"), g, isStatic: true);

            if (art)
            {
                // Hollow perimeter industrial clerestory masonry bays wrapping x=[-14..10] (24m = 6 bays), z=[59..73] (14m = 4 bays @ 0.875)
                for (int i = 0; i < 6; i++)
                {
                    float bx = -12.0f + i * 4.0f;
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_KF_IndustrialBay", g, new Vector3(bx, 0f, 59f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_KF_IndustrialBay", g, new Vector3(bx, 0f, 73f), 180f, pairRB: true, castShadows: false));
                }
                for (int i = 0; i < 4; i++)
                {
                    float stepZ = 14.0f / 4f;
                    float bz = 59.0f + (i + 0.5f) * stepZ;
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_KF_IndustrialBay", g, new Vector3(-14f, 0f, bz), 90f, pairRB: true, scale: new Vector3(stepZ / 4f, 1f, 1f), castShadows: false));
                    // East face: 2 ribbed industrial roller shutters (3.5m wide exact) on center bays + masonry bays on corners
                    bool isShutter = (i == 1 || i == 2);
                    string eastModel = isShutter ? "CTCC_ENV_KF_RollerShutter" : "CTCC_ENV_KF_IndustrialBay";
                    float wScale = isShutter ? (stepZ / 3.45f) : (stepZ / 4f);
                    staticArchitecture.Add(PlaceBlenderModel(eastModel, g, new Vector3(10f, 0f, bz), -90f, pairRB: true, scale: new Vector3(wScale, 1f, 1f), castShadows: false));
                }
                // Concrete lintel sealing the 0.55m spandrel directly above the 3.5m K-F East roller shutters up to the 4.0m roof!
                Surface("K-F East Shutter Header", new Vector3(9.92f, 3.74f, 66.0f), new Vector3(0.32f, 0.56f, 7.2f), "ExteriorConcreteR", "ExteriorConcreteB", tile: 2.0f, isStatic: true, parent: g);
                // Hero 12.2m Cycles-baked tapered red-brick hospital boiler smokestack w/ iron bands & ladder!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_KF_BrickChimney", g, new Vector3(-12.5f, 0f, 71.5f), 0f, pairRB: true, castShadows: false));

                for (float rx = -10f; rx <= 6f; rx += 8f)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CorrugatedRoofModule", g, new Vector3(rx, 4.15f, 66f), 0f, pairRB: true, castShadows: false));
                // Iconic 17.5m Vietnamese Hospital Concrete Water Tower (Đài nước An Sinh) rising on north skyline!
                var tower = PlaceBlenderModel("CTCC_ENV_WaterTowerAndRoofKit", g, new Vector3(-18.5f, 0f, 66.5f), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(tower);
                // F-02: KF-104 Pump House beneath the 17.5m water tower (rect [-20.5..−16.5, 64.5..68.5] in campus-layout-concept.json)
                BuildKF104PumpHouse(g, repRoot, new Vector3(-18.5f, 0f, 66.5f));
                Sign("K-F Service Sign", "Sign_KF_Service", new Vector3(10.35f, 4.15f, 66f), Vector3.right, new Vector2(4.6f, 0.98f), g, metalBacking: true);
            }
            else
            {
                Box("K-F mass", new Vector3(-2f, 2.05f, 66f), new Vector3(24.0f, 4.10f, 14.0f), Mat("ExteriorFacade"), g, tile: 2.8f, isStatic: true);
                Box("K-F boiler chimney", new Vector3(-12.5f, 5.8f, 71.5f), new Vector3(1.15f, 11.6f, 1.15f), Mat("WeatheredBrick"), g, tile: 1.4f, isStatic: true);
            }
            Lamp("Water tower aviation red beacon", LightType.Point, new Vector3(-18.5f, 16.6f, 66.5f), 3.8f, 14f, new Color(0.95f, 0.18f, 0.14f), perm);
        }

        // F-02: Architectural 1-story reinforced-concrete & yellow-stucco Pump House (KF-104) seated cleanly inside
        // the 6 hexagonal water-tower legs (leg radius = 2.05m at base, 1.92m at y=4.0m) with zero leg clipping and
        // full clearance for the east steel access ladder at x=+1.92m.
        private void BuildKF104PumpHouse(Transform perm, Transform repRoot, Vector3 center)
        {
            var ph = Group("KF-104 · Pump House (Nhà bơm Đài nước)", perm, center);
            // Foundation plinth matching KF-104 footprint [-20.5..-16.5, 64.5..68.5] (4.0m x 4.0m)
            Surface("KF-104 plinth pad", new Vector3(0f, 0.09f, 0f), new Vector3(4.02f, 0.22f, 4.02f),
                "ConcretePavingR", "ConcretePavingB", solid: true, tile: 2.0f, isStatic: true, parent: ph);
            // Main masonry enclosure (2.76m x 2.66m clear inside the 6 legs, y=0.58..3.32m)
            const float bw = 2.76f, bd = 2.66f, y0 = 0.56f, bh = 2.76f, t = 0.20f;
            // North, West, East solid stucco walls + base dado plinth
            Surface("KF-104 Wall N", new Vector3(0f, y0 + bh * 0.5f, bd * 0.5f - t * 0.5f), new Vector3(bw, bh, t),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.8f, isStatic: true, parent: ph);
            Surface("KF-104 Wall W", new Vector3(-bw * 0.5f + t * 0.5f, y0 + bh * 0.5f, 0f), new Vector3(t, bh, bd),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.8f, isStatic: true, parent: ph);
            Surface("KF-104 Wall E", new Vector3(bw * 0.5f - t * 0.5f, y0 + bh * 0.5f, 0f), new Vector3(t, bh, bd),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.8f, isStatic: true, parent: ph);
            // South wall split around double steel service doorway (width=1.24m, height=2.14m)
            float doorW = 1.24f, sideW = (bw - doorW) * 0.5f;
            Surface("KF-104 Wall SW", new Vector3(-(doorW + sideW) * 0.5f, y0 + bh * 0.5f, -bd * 0.5f + t * 0.5f), new Vector3(sideW, bh, t),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.6f, isStatic: true, parent: ph);
            Surface("KF-104 Wall SE", new Vector3((doorW + sideW) * 0.5f, y0 + bh * 0.5f, -bd * 0.5f + t * 0.5f), new Vector3(sideW, bh, t),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.6f, isStatic: true, parent: ph);
            Surface("KF-104 Wall S Header", new Vector3(0f, y0 + 2.14f + (bh - 2.14f) * 0.5f, -bd * 0.5f + t * 0.5f), new Vector3(doorW, bh - 2.14f, t),
                "ExteriorFacade", "ExteriorFacadeB", solid: true, tile: 1.6f, isStatic: true, parent: ph);
            // Concrete corner pilasters & weathered dark-green lower dado band wrapping exterior
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box("KF-104 Pilaster", new Vector3(sx * (bw * 0.5f - 0.04f), y0 + bh * 0.5f, sz * (bd * 0.5f - 0.04f)),
                    new Vector3(0.24f, bh + 0.04f, 0.24f), Mat("BaseTrim"), ph, solid: true, isStatic: true);
            Box("KF-104 Dado N", new Vector3(0f, y0 + 0.42f, bd * 0.5f + 0.01f), new Vector3(bw + 0.04f, 0.84f, 0.04f), Mat("DadoR"), ph, isStatic: true);
            Box("KF-104 Dado W", new Vector3(-bw * 0.5f - 0.01f, y0 + 0.42f, 0f), new Vector3(0.04f, 0.84f, bd + 0.04f), Mat("DadoR"), ph, isStatic: true);
            Box("KF-104 Dado E", new Vector3(bw * 0.5f + 0.01f, y0 + 0.42f, 0f), new Vector3(0.04f, 0.84f, bd + 0.04f), Mat("DadoR"), ph, isStatic: true);
            // Projecting RC roof slab with perimeter drip coping & riser pipe flange collar embracing water tower risers
            Surface("KF-104 Roof Slab", new Vector3(0f, y0 + bh + 0.10f, 0f), new Vector3(bw + 0.42f, 0.20f, bd + 0.42f),
                "RooftopConcreteR", "RooftopConcreteB", solid: true, tile: 1.8f, isStatic: true, parent: ph);
            Box("KF-104 Roof Coping Trim", new Vector3(0f, y0 + bh + 0.21f, 0f), new Vector3(bw + 0.48f, 0.06f, bd + 0.48f),
                Mat("BaseTrim"), ph, isStatic: true);
            Box("KF-104 Pipe Collar Main", new Vector3(0.22f, y0 + bh + 0.26f, 0f), new Vector3(0.32f, 0.12f, 0.32f), Mat("MetalOld"), ph, isStatic: true);
            Box("KF-104 Pipe Collar Over", new Vector3(-0.24f, y0 + bh + 0.26f, 0.12f), new Vector3(0.24f, 0.12f, 0.24f), Mat("MetalOld"), ph, isStatic: true);
            // Double steel technical service doors (locked slightly recessed) + door frame + handles + rain hood canopy
            Box("KF-104 Door Frame L", new Vector3(-doorW * 0.5f, y0 + 1.07f, -bd * 0.5f + 0.02f), new Vector3(0.08f, 2.16f, 0.26f), Mat("Frame"), ph, solid: true, isStatic: true);
            Box("KF-104 Door Frame R", new Vector3(doorW * 0.5f, y0 + 1.07f, -bd * 0.5f + 0.02f), new Vector3(0.08f, 2.16f, 0.26f), Mat("Frame"), ph, solid: true, isStatic: true);
            Box("KF-104 Door Frame T", new Vector3(0f, y0 + 2.14f, -bd * 0.5f + 0.02f), new Vector3(doorW + 0.12f, 0.08f, 0.26f), Mat("Frame"), ph, solid: true, isStatic: true);
            foreach (float ds in new[] { -1f, 1f })
            {
                Box("KF-104 Door Leaf", new Vector3(ds * (doorW * 0.25f), y0 + 1.06f, -bd * 0.5f + 0.08f), new Vector3(doorW * 0.48f, 2.10f, 0.055f), Mat("MetalOld"), ph, solid: true, isStatic: true);
                Box("KF-104 Door Handle", new Vector3(ds * 0.09f, y0 + 1.02f, -bd * 0.5f + 0.03f), new Vector3(0.028f, 0.20f, 0.055f), Mat("Steel"), ph, isStatic: true);
                // Slatted ventilation louvers inside upper door panel
                for (int lv = 0; lv < 4; lv++)
                    Box("KF-104 Door Louver", new Vector3(ds * (doorW * 0.25f), y0 + 1.50f + lv * 0.08f, -bd * 0.5f + 0.045f),
                        new Vector3(doorW * 0.34f, 0.022f, 0.03f), Mat("Frame"), ph, isStatic: true);
            }
            Box("KF-104 Door Rain Canopy", new Vector3(0f, y0 + 2.28f, -bd * 0.5f - 0.30f), new Vector3(1.62f, 0.08f, 0.62f), Mat("CorrugatedRoofR"), ph, isStatic: true);
            // Concrete entry steps descending cleanly to the ground south of the plinth
            Box("KF-104 Entry Step A", new Vector3(0f, 0.42f, -bd * 0.5f - 0.28f), new Vector3(1.48f, 0.28f, 0.34f), Mat("BaseTrim"), ph, solid: true, isStatic: true);
            Box("KF-104 Entry Step B", new Vector3(0f, 0.16f, -bd * 0.5f - 0.60f), new Vector3(1.48f, 0.32f, 0.34f), Mat("BaseTrim"), ph, solid: true, isStatic: true);
            // Side louvered ventilation windows (West, East & North) + exterior electrical conduit
            foreach (var (pos, size) in new[]
            {
                (new Vector3(-bw * 0.5f - 0.015f, y0 + 1.95f, 0f), new Vector3(0.06f, 0.66f, 1.18f)),
                (new Vector3(bw * 0.5f + 0.015f, y0 + 1.95f, 0f), new Vector3(0.06f, 0.66f, 1.18f)),
                (new Vector3(0f, y0 + 1.95f, bd * 0.5f + 0.015f), new Vector3(1.18f, 0.66f, 0.06f)),
            })
            {
                Box("KF-104 Vent Frame", pos, size, Mat("Frame"), ph, isStatic: true);
                for (int lv = 0; lv < 5; lv++)
                {
                    bool xSide = size.x < size.z;
                    Vector3 s = xSide ? new Vector3(0.08f, 0.025f, 1.06f) : new Vector3(1.06f, 0.025f, 0.08f);
                    Box("KF-104 Vent Slat", pos + Vector3.up * (-0.22f + lv * 0.11f), s, Mat("MetalOld"), ph, isStatic: true);
                }
            }
            // Exterior galvanized booster manifold riser pipes connecting into pump room from East/South
            Box("KF-104 Suction Pipe", new Vector3(-0.78f, y0 + 1.38f, -bd * 0.5f - 0.08f), new Vector3(0.09f, 1.85f, 0.09f), Mat("GreenOxygen"), ph, isStatic: true);
            Box("KF-104 Discharge Pipe", new Vector3(0.78f, y0 + 1.48f, -bd * 0.5f - 0.08f), new Vector3(0.09f, 2.05f, 0.09f), Mat("EnamelBlue"), ph, isStatic: true);
            Box("KF-104 Control Box", new Vector3(0.98f, y0 + 1.46f, -bd * 0.5f - 0.10f), new Vector3(0.36f, 0.48f, 0.16f), Mat("MetalOld"), ph, isStatic: true);
            // Internal booster pump skid & signage + warm bulkhead practical lamp over doorway
            if (art)
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_BoosterPumpSkid", ph, new Vector3(0f, y0, 0.25f), 0f, pairRB: true, scale: new Vector3(0.84f, 0.84f, 0.84f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_BulkheadLamp", ph, new Vector3(0f, y0 + 2.48f, -bd * 0.5f - 0.06f), 0f, pairRB: false, castShadows: false));
                Sign("KF-104 Pump House Plaque", "Sign_KF_Service", new Vector3(0f, y0 + 2.52f, -bd * 0.5f - 0.06f), Vector3.back, new Vector2(1.08f, 0.28f), ph, metalBacking: true);
            }
            Lamp("KF-104 Pump House Warm Bulkhead", LightType.Point, center + new Vector3(0f, y0 + 2.38f, -bd * 0.5f - 0.48f), 2.8f, 10.5f, new Color(1.0f, 0.78f, 0.42f), perm);
        }

        // -----------------------------------------------------------------------------------------
        // 9. COVERED CONNECTING WALKWAYS & SUNKEN REAR COURT (-1.90m, Core 03 §3.5)
        //    Sunken courts live in CAMPUS_EXT (perm) so unloading CAMPUS_WINGS NEVER opens terrain voids!
        // -----------------------------------------------------------------------------------------
        private void BuildCoveredLinksAndRearCourt(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Covered Walkways & Rear Sunken Court", perm);

            if (art)
            {
                // Covered Link 1: K-B to K-A (x=[-22..-15], centered at z=6.0 matching BOTH glazed double-door portals!)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CoveredWalkwayBay", g, new Vector3(-20.0f, 0f, 6.0f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CoveredWalkwayBay", g, new Vector3(-16.5f, 0f, 6.0f), 0f, pairRB: true, castShadows: false));

                // Covered Link 2: 2-Story Covered Bridge K-A to K-C (x=[10..22], z=48.0, Ground & Floor 2 — aligns with K-A & K-C double portals!)
                foreach (float y in new[] { 0f, 4.0f })
                {
                    foreach (float x in new[] { 12.0f, 16.0f, 20.0f })
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CoveredWalkwayBay", g, new Vector3(x, y, 48.0f), 0f, pairRB: true, castShadows: false));
                }
            }
            else
            {
                Box("Link KB-KA", new Vector3(-18.5f, 1.6f, 6.0f), new Vector3(7f, 3.2f, 4f), Mat("BaseTrim"), g, isStatic: true);
                Box("Link KA-KC", new Vector3(16.0f, 1.6f, 48.0f), new Vector3(12f, 3.2f, 4f), Mat("BaseTrim"), g, isStatic: true);
            }
            Lamp("Link KB-KA fluorescent B", LightType.Point, new Vector3(-18.5f, 2.65f, 6.0f), 3.6f, 12f, new Color(0.86f, 0.96f, 0.86f), repRoot);
            Lamp("Link KA-KC fluorescent B", LightType.Point, new Vector3(16.0f, 2.65f, 48.0f), 3.6f, 13f, new Color(0.86f, 0.96f, 0.86f), repRoot);

            // F-01: REAR SUNKEN COURT (Sân sau hạ cốt y = -1.90m) — spans full terrain cutout x=[37.1..52.2], z=[34.8..45.2]
            // Sealed on South, North, East, AND beneath both ramp cheek flanks so ZERO sky/terrain void is ever visible!
            var rc = Group("Rear Sunken Court (-1.90m)", perm);
            Surface("Rear sunken court slab", new Vector3(44.7f, -2.00f, 40.0f), new Vector3(15.2f, 0.20f, 10.4f),
                "B1ConcretePitR", "B1ConcretePitB", solid: true, tile: 2.2f, isStatic: true, parent: rc);
            Box("Rear court retaining wall S", new Vector3(44.75f, -0.95f, 34.85f), new Vector3(15.5f, 2.18f, 0.34f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Rear court retaining wall N", new Vector3(44.75f, -0.95f, 45.15f), new Vector3(15.5f, 2.18f, 0.34f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Rear court retaining wall E", new Vector3(52.28f, -1.04f, 40.0f), new Vector3(0.36f, 2.00f, 10.6f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            // Perimeter coping lip bridging cleanly flush to CampusLawn y=-0.16 (hides raw terrain cutout edge!)
            Box("Rear court coping S", new Vector3(44.75f, 0.04f, 34.82f), new Vector3(15.6f, 0.16f, 0.48f), Mat("BaseTrim"), rc, isStatic: true);
            Box("Rear court coping N", new Vector3(44.75f, 0.04f, 45.18f), new Vector3(15.6f, 0.16f, 0.48f), Mat("BaseTrim"), rc, isStatic: true);
            Box("Rear court coping E_S", new Vector3(52.28f, 0.02f, 36.25f), new Vector3(0.46f, 0.14f, 2.95f), Mat("BaseTrim"), rc, isStatic: true);
            Box("Rear court coping E_N", new Vector3(52.28f, 0.02f, 43.75f), new Vector3(0.46f, 0.14f, 2.95f), Mat("BaseTrim"), rc, isStatic: true);
            // Solid flanking earth/concrete infill walls under the East driveway lip on both sides of the vehicle ramp (zero floating edge!)
            Box("Rear court flank fill S", new Vector3(49.85f, -0.96f, 36.30f), new Vector3(5.0f, 1.98f, 2.86f), Mat("ExteriorConcreteR"), rc, solid: true, isStatic: true);
            Box("Rear court flank fill N", new Vector3(49.85f, -0.96f, 43.70f), new Vector3(5.0f, 1.98f, 2.86f), Mat("ExteriorConcreteR"), rc, solid: true, isStatic: true);
            // Asphalt vehicle ramp connecting court floor (x=47.35, y=-1.90) flush up to east road (x=52.15, y=0.0)
            var ramp = Box("Rear court vehicle ramp", new Vector3(49.75f, -1.03f, 40.0f), new Vector3(5.32f, 0.22f, 4.66f), Mat("WetAsphalt"), rc, tile: 2.2f, isStatic: true);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, 21.6f);
            // Solid concrete triangular cheek walls + low wheel-guard curbs sealing both sloped ramp sides (eliminates sky void triangles!)
            CreateSolidWedgeRampWall(rc, "Rear court ramp cheek S", 47.30f, 52.22f, -2.02f, 0.02f, 37.66f, 0.30f, Mat("ExteriorConcreteR"));
            CreateSolidWedgeRampWall(rc, "Rear court ramp cheek N", 47.30f, 52.22f, -2.02f, 0.02f, 42.34f, 0.30f, Mat("ExteriorConcreteR"));
            foreach (float cz in new[] { 37.66f, 42.34f })
            {
                var curb = Box("Rear court ramp curb", new Vector3(49.75f, -0.82f, cz), new Vector3(5.30f, 0.22f, 0.28f), Mat("HazardYellow"), rc, isStatic: true);
                curb.transform.localRotation = Quaternion.Euler(0f, 0f, 21.6f);
            }
            // Trench drain grate across the foot of the ramp + weathered bulkhead lamp
            Box("Rear court ramp drain grate", new Vector3(47.15f, -1.89f, 40.0f), new Vector3(0.32f, 0.04f, 4.7f), Mat("MetalOld"), rc, isStatic: true);
            Lamp("Rear court security bulkhead", LightType.Point, new Vector3(46.2f, -0.35f, 44.3f), 2.8f, 12.5f, new Color(0.95f, 0.78f, 0.46f), perm);

            // F-04: Discreet West Morgue Ramp descending from West Service Branch (-20, 40.4, y=0) toward LOC10 exterior wall (-1.5, 40.95, y=-3.4)
            // Fully sealed retaining pit + NE/SE LOC10 closures + solid under-ramp cheek walls + concrete soffit under K-A slab (zero sky void & zero indoor tile soffit!)
            Box("Morgue exterior service pit", new Vector3(-10.8f, -3.52f, 40.35f), new Vector3(19.2f, 0.24f, 6.0f), Mat("B1ConcretePitR"), rc, tile: 2.0f, isStatic: true);
            Box("Morgue pit retaining N", new Vector3(-10.8f, -1.72f, 43.20f), new Vector3(19.4f, 3.72f, 0.44f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Morgue pit retaining S", new Vector3(-10.8f, -1.72f, 37.55f), new Vector3(19.4f, 3.72f, 0.44f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Morgue pit retaining W", new Vector3(-20.1f, -1.72f, 40.35f), new Vector3(0.42f, 3.72f, 6.0f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            // F-04 closures bridging the ~1m NE gap between LOC10 west wall (z=36..42) and Morgue pit retaining N (z=42.98) & SE lip!
            Box("Morgue pit closure NE", new Vector3(-1.46f, -1.72f, 42.65f), new Vector3(0.44f, 3.72f, 1.56f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Morgue pit closure SE", new Vector3(-1.46f, -1.72f, 37.65f), new Vector3(0.44f, 3.72f, 0.78f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            Box("Morgue pit closure TopE", new Vector3(-1.46f, -0.20f, 40.35f), new Vector3(0.44f, 0.68f, 6.0f), Mat("ExteriorConcreteR"), rc, isStatic: true);
            // Concrete soffit liner underneath the overhanging K-A 1F slab above the morgue service pit (replaces exposed indoor tile underside!)
            Surface("Morgue pit concrete soffit", new Vector3(-8.20f, -0.14f, 40.38f), new Vector3(13.5f, 0.14f, 5.42f),
                "B1ConcretePitR", "B1ConcretePitB", solid: false, tile: 2.2f, isStatic: true, parent: rc);
            Box("Morgue pit curb N", new Vector3(-10.8f, 0.04f, 43.24f), new Vector3(19.4f, 0.22f, 0.52f), Mat("BaseTrim"), rc, isStatic: true);
            Box("Morgue pit curb S", new Vector3(-10.8f, 0.04f, 37.50f), new Vector3(19.4f, 0.22f, 0.52f), Mat("BaseTrim"), rc, isStatic: true);
            var morgueRamp = Box("Morgue service ramp", new Vector3(-13.8f, -1.75f, 40.4f), new Vector3(11.6f, 0.22f, 5.36f), Mat("WetAsphalt"), rc, tile: 2.4f, isStatic: true);
            morgueRamp.transform.localRotation = Quaternion.Euler(0f, 0f, -17.5f);
            // Solid triangular sub-ramp wedges flush against retaining walls so zero underside void shows!
            CreateSolidWedgeRampWall(rc, "Morgue ramp cheek S", -19.4f, -8.2f, -3.50f, -0.12f, 37.82f, 0.26f, Mat("ExteriorConcreteR"), slopeDescendingX: true);
            CreateSolidWedgeRampWall(rc, "Morgue ramp cheek N", -19.4f, -8.2f, -3.50f, -0.12f, 42.96f, 0.26f, Mat("ExteriorConcreteR"), slopeDescendingX: true);
            Box("Morgue door drain grate", new Vector3(-2.15f, -3.39f, 40.4f), new Vector3(0.32f, 0.04f, 5.15f), Mat("MetalOld"), rc, isStatic: true);
            Lamp("Morgue pit cool service lamp", LightType.Point, new Vector3(-3.0f, -1.1f, 40.4f), 2.4f, 11.0f, new Color(0.68f, 0.84f, 0.88f), perm);

            if (art)
            {
                // Safety perimeter guardrails along grade-level drop lips of both sunken courts!
                for (float gx = 38.2f; gx <= 50.8f; gx += 2.0f)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(gx, 0f, 34.82f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(gx, 0f, 45.18f), 180f, pairRB: true, castShadows: false));
                }
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(52.28f, 0f, 36.2f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(52.28f, 0f, 43.8f), 90f, pairRB: true, castShadows: false));
                for (float mx = -9.0f; mx <= -3.0f; mx += 2.0f)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(mx, 0f, 37.65f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", rc, new Vector3(mx, 0f, 43.15f), 180f, pairRB: true, castShadows: false));
                }
                // Weather canopy over discreet West Morgue exterior door
                Box("Morgue pit rain awning", new Vector3(-3.0f, -0.55f, 40.4f), new Vector3(3.4f, 0.14f, 5.2f), Mat("CorrugatedRoofR"), rc, isStatic: true);
                if (multiScene)
                {
                    Decal("RearCourt_DrainWear", "DrainStain", new Vector3(46.2f, -1.89f, 40.0f), Vector3.up, 2.4f, 4.4f, 0.14f, rc, 0.72f);
                    Decal("RearCourt_RampMossN", "MossDamp", new Vector3(44.0f, -1.35f, 44.95f), Vector3.back, 6.2f, 1.0f, 0.14f, rc, 0.72f);
                }
            }
        }

        // Generates a watertight solid extruded right-triangular concrete cheek wall sealing sloped ramps (zero sky voids!).
        private GameObject CreateSolidWedgeRampWall(Transform parent, string name, float xLow, float xHigh, float yBottom, float yTop,
            float zCenter, float thickness, Material mat, bool slopeDescendingX = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float hz = thickness * 0.5f;
            float yAtLow = slopeDescendingX ? yTop : yBottom;
            float yAtHigh = slopeDescendingX ? yBottom : yTop;
            var v = new Vector3[]
            {
                // Front face (z - hz)
                new(xLow, yBottom, zCenter - hz), new(xHigh, yBottom, zCenter - hz),
                new(xHigh, yAtHigh, zCenter - hz), new(xLow, yAtLow, zCenter - hz),
                // Back face (z + hz)
                new(xLow, yBottom, zCenter + hz), new(xHigh, yBottom, zCenter + hz),
                new(xHigh, yAtHigh, zCenter + hz), new(xLow, yAtLow, zCenter + hz),
            };
            var uv = new Vector2[]
            {
                new(0,0), new(2,0), new(2, slopeDescendingX ? 0 : 1), new(0, slopeDescendingX ? 1 : 0),
                new(0,0), new(2,0), new(2, slopeDescendingX ? 0 : 1), new(0, slopeDescendingX ? 1 : 0),
            };
            int[] tris =
            {
                0, 3, 2, 0, 2, 1,   // Front
                4, 5, 6, 4, 6, 7,   // Back
                3, 7, 6, 3, 6, 2,   // Sloped top
                0, 1, 5, 0, 5, 4,   // Bottom
                0, 4, 7, 0, 7, 3,   // West vertical end
                1, 2, 6, 1, 6, 5,   // East vertical end
            };
            var mesh = new Mesh { name = name + "_Mesh", vertices = v, uv = uv, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh;
            go.layer = HospitalScene.SolidLayer;
            go.isStatic = true;
            staticArchitecture.Add(go);
            return go;
        }

        // -----------------------------------------------------------------------------------------
        // 10. LANDSCAPE, STREET UTILITY POLES, ARCHITECTURAL LIGHTING & NIGHT HORIZON
        // -----------------------------------------------------------------------------------------
        private void BuildCampusLandscapeAndLighting(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Campus Landscape, Poles & Night Horizon", perm);

            if (art)
            {
                // Concrete Utility Poles + Sodium Streetlamps along South Avenue, Public Court, Ambulance Drive & Service Road
                var poles = new (Vector3 pos, float yaw, bool addLight)[]
                {
                    (new Vector3(-37.0f, 0f, -31.0f), 180f, false),
                    (new Vector3(-18.0f, 0f, -31.0f), 180f, true),
                    (new Vector3(-7.0f, 0f, -28.0f), 180f, true),
                    (new Vector3(16.0f, 0f, -29.0f), 180f, true),
                    (new Vector3(34.0f, 0f, -31.0f), 180f, true),
                    (new Vector3(56.5f, 0f, -16.0f), 90f, true),
                    (new Vector3(56.5f, 0f, 6.0f), 90f, true),
                    (new Vector3(56.5f, 0f, 36.0f), 90f, false),
                    (new Vector3(-19.5f, 0f, -14.0f), -90f, true),
                    (new Vector3(17.2f, 0f, 66.0f), 90f, false),
                };
                foreach (var pl in poles)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_UtilityPoleAndLamp", g, pl.pos, pl.yaw, pairRB: true, castShadows: false));
                    if (pl.addLight)
                    {
                        Vector3 lampPos = pl.pos + Quaternion.Euler(0, pl.yaw, 0) * new Vector3(0, 6.6f, 2.0f);
                        Lamp("Campus sodium streetlamp", LightType.Point, lampPos, 7.8f, 22f, new Color(0.98f, 0.72f, 0.38f), perm);
                    }
                }
                // Sagging overhead catenary street power wires spanning south avenue utility poles (visible looking out gate in B07!)
                var wirePoles = new[] { new Vector3(-18.0f, 8.18f, -31.0f), new Vector3(-7.0f, 8.18f, -28.0f), new Vector3(16.0f, 8.18f, -29.0f), new Vector3(34.0f, 8.18f, -31.0f) };
                for (int wi = 0; wi < wirePoles.Length - 1; wi++)
                {
                    Vector3 a = wirePoles[wi], b = wirePoles[wi + 1];
                    foreach (float zOff in new[] { -0.32f, 0.32f })
                    {
                        for (int seg = 0; seg < 6; seg++)
                        {
                            float t0 = seg / 6f, t1 = (seg + 1) / 6f;
                            Vector3 p0 = Vector3.Lerp(a, b, t0) + new Vector3(0f, -0.58f * Mathf.Sin(t0 * Mathf.PI), zOff);
                            Vector3 p1 = Vector3.Lerp(a, b, t1) + new Vector3(0f, -0.58f * Mathf.Sin(t1 * Mathf.PI), zOff);
                            Vector3 mid = (p0 + p1) * 0.5f;
                            var segGo = Box($"OverheadWire_{wi}_{seg}", mid, new Vector3(0.022f, 0.022f, Vector3.Distance(p0, p1)), Mat("Black"), g, isStatic: true);
                            segGo.transform.LookAt(p1);
                            segGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        }
                    }
                }
                // Warm sodium road pool & wet asphalt glow across outer street outside GATE-CONG (grounds B07 look-back!)
                Lamp("Outer avenue B07 sodium wash", LightType.Point, new Vector3(4.0f, 5.4f, -27.5f), 4.4f, 18f, new Color(0.96f, 0.68f, 0.34f), perm);

                // Tropical Hospital Campus Trees (cây bàng / xà cừ / phượng vĩ) framing courtyards & avenues
                // Carefully placed outside every doorway, road lane, sightline cone to K-B/K-A/K-D signs, and locked core!
                var campusTrees = new (Vector3 pos, float yaw, float scale, bool varA)[]
                {
                    // West garden between K-B and K-A (scaled & positioned strictly clear of K-B 2F windows at x=-22 and K-A at x=-15!)
                    (new Vector3(-17.8f, 0f, -23.5f), 25f, 1.30f, true),
                    (new Vector3(-18.8f, 0f, -12.6f), 110f, 1.05f, false),
                    (new Vector3(-18.5f, 0f, 15.5f), 210f, 0.62f, true),
                    (new Vector3(-21.2f, 0f, 33.2f), 65f, 1.05f, false),
                    (new Vector3(-24.0f, 0f, 36.0f), 160f, 1.10f, true),
                    // East lawn framing K-D Emergency & Ambulance approach (kept low/wide so 'CẤP CỨU' sign stays clear!)
                    (new Vector3(22.5f, 0f, -24.5f), 85f, 1.35f, false),
                    (new Vector3(36.0f, 0f, -24.0f), 240f, 1.40f, true),
                    (new Vector3(38.0f, 0f, -12.0f), 15f, 1.25f, false),
                    (new Vector3(34.5f, 0f, 5.5f), 175f, 1.15f, true),
                    // North & Rear perimeter trees (all outer street trees now placed inside TCXDVN 362 sidewalk pits in Neighborhood.cs!)
                    (new Vector3(-34.0f, 0f, 71.0f), 40f, 1.45f, true),
                    (new Vector3(-22.0f, 0f, 74.5f), 195f, 1.40f, false),
                    (new Vector3(34.0f, 0f, 74.0f), 305f, 1.35f, true),
                    (new Vector3(53.0f, 0f, 68.0f), 120f, 1.40f, false),
                };
                foreach (var t in campusTrees)
                {
                    staticArchitecture.Add(PlaceBlenderModel(t.varA ? "CTCC_ENV_CourtyardTree_A" : "CTCC_ENV_CourtyardTree_B",
                        g, t.pos, t.yaw, pairRB: t.varA, scale: Vector3.one * t.scale, castShadows: false));
                }

                // Warm dim night-watch porch bulb glow across the street flanking Ngõ 14 opposite GATE-CONG!
                // (Full 4-sided 65+ building Vietnamese neighborhood & deep Ngõ 14 authored in HospitalAuthoring.Neighborhood.cs!)
                Lamp("Opposite pharmacy dim porch glow", LightType.Point, new Vector3(9.5f, 3.05f, -42.4f), 2.15f, 11.5f, new Color(0.98f, 0.72f, 0.38f), perm);
                Lamp("Opposite eatery dim porch glow", LightType.Point, new Vector3(-1.5f, 3.05f, -42.4f), 1.85f, 10.5f, new Color(0.94f, 0.66f, 0.34f), perm);

                // Raised 1987 Red-Brick & Washed-Stone Tree Planters + Tropical Undergrowth + Pathway Garden Bollards
                // Transforming the barren East Lawn & West Outpatient Forecourt into a layered Vietnamese hospital campus!
                var planterTrees = new Vector3[]
                {
                    new Vector3(-17.8f, 0f, -23.5f), new Vector3(-19.2f, 0f, -10.5f),
                    new Vector3(22.5f, 0f, -24.5f),  new Vector3(36.0f, 0f, -24.0f),
                    new Vector3(38.0f, 0f, -12.0f),  new Vector3(34.5f, 0f, 5.5f),
                };
                int pIdx = 0;
                foreach (var pt in planterTrees)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardPlanter", g, pt, (pIdx % 2) * 90f, pairRB: true, castShadows: false));
                    // Lush elephant-ear shrubs nestled inside the raised planter earth!
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", g, pt + new Vector3(0.55f, 0.24f, -0.45f), 35f + pIdx * 52f, pairRB: false, scale: Vector3.one * 0.92f, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", g, pt + new Vector3(-0.52f, 0.24f, 0.48f), 190f + pIdx * 41f, pairRB: false, scale: Vector3.one * 0.86f, castShadows: false));
                    Decal($"PlanterLeaves_{pIdx}", "FallenLeaves", pt + new Vector3(0.9f, 0.015f, -1.35f), Vector3.up, 2.2f, 2.0f, 0.16f, realRoot, 0.85f, pIdx * 47f);
                    pIdx++;
                }

                // East Courtyard Vietnamese Terrazzo Benches + Cast-Iron Garden Pathway Bollard Lamps
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_TerrazzoBench", g, new Vector3(22.8f, 0f, -3.4f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_TerrazzoBench", g, new Vector3(30.4f, 0f, -3.4f), 0f, pairRB: true, castShadows: false));
                var gardenBollards = new Vector3[]
                {
                    new Vector3(19.2f, 0f, -12.5f), new Vector3(26.5f, 0f, -5.0f), new Vector3(34.0f, 0f, -5.0f),
                    new Vector3(41.5f, 0f, 4.5f),   new Vector3(-16.2f, 0f, -14.5f), new Vector3(-16.2f, 0f, -2.5f),
                };
                foreach (var bp in gardenBollards)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_GardenBollard", g, bp, 0f, pairRB: true, castShadows: false));
                // Subtle warm low garden pathway glow accenting East Terrace Walk & West Forecourt
                Lamp("East garden bollard glow", LightType.Point, new Vector3(26.5f, 0.95f, -5.0f), 2.1f, 11.0f, new Color(0.96f, 0.76f, 0.44f), perm);
                Lamp("West garden bollard glow", LightType.Point, new Vector3(-16.2f, 0.95f, -14.5f), 2.1f, 11.0f, new Color(0.96f, 0.76f, 0.44f), perm);

                // Courtyard elephant-ear shrubs lining K-A front planters & Inner Light Court
                var campusShrubs = new (Vector3 p, float yaw, float s)[]
                {
                    (new Vector3(-7.5f, 0f, -9.2f), 25f, 1.15f),
                    (new Vector3(-12.0f, 0f, -9.2f), 160f, 1.10f),
                    (new Vector3(15.2f, 0f, -9.2f), 80f, 1.15f),
                    (new Vector3(19.5f, 0f, -6.5f), 210f, 1.25f),
                    (new Vector3(20.5f, 0f, 11.5f), 45f, 1.20f),
                    (new Vector3(25.5f, 0f, 12.8f), 125f, 1.15f),
                    (new Vector3(31.5f, 0f, 12.8f), 260f, 1.18f),
                    (new Vector3(8.0f, 0.14f, 11.3f), 90f, 1.05f),
                    (new Vector3(10.5f, 0.14f, 12.1f), 220f, 1.10f),
                };
                foreach (var sp in campusShrubs)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", g, sp.p, sp.yaw, pairRB: false, scale: Vector3.one * sp.s, castShadows: false));

                // DEC-WORLD-20 P1-5: Campus-wide Areca palms, monsoon ferns, architectural facade vines & 3D coping moss
                var campusPalms = new (Vector3 p, float yaw, float s)[]
                {
                    (new Vector3(-13.8f, 0f, -9.4f), 40f, 1.06f),
                    (new Vector3(17.8f, 0f, -9.6f), 155f, 1.08f),
                    (new Vector3(24.5f, 0f, -4.6f), 72f, 1.02f),
                    (new Vector3(-17.8f, 0f, -4.2f), 220f, 0.96f),
                    (new Vector3(21.2f, 0f, 12.2f), 115f, 1.04f),
                };
                foreach (var cp in campusPalms)
                {
                    // Raised planter base beneath paved courtyard palms so trunks never pierce bare concrete!
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardPlanter", g, cp.p, cp.yaw, pairRB: true,
                        scale: new Vector3(0.56f, 0.62f, 0.56f), castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArecaPalmCluster", g, cp.p + Vector3.up * 0.14f, cp.yaw, pairRB: false,
                        scale: Vector3.one * cp.s, castShadows: false));
                }

                var campusFerns = new (Vector3 p, float yaw, float s)[]
                {
                    (new Vector3(-9.5f, 0f, -9.1f), 20f, 1.15f),
                    (new Vector3(13.2f, 0f, -9.1f), 140f, 1.10f),
                    (new Vector3(21.5f, 0f, -3.9f), 75f, 1.12f),
                    (new Vector3(28.5f, 0f, -3.9f), 255f, 1.05f),
                    (new Vector3(-17.4f, 0.24f, -22.8f), 45f, 1.02f),
                    (new Vector3(23.1f, 0.24f, -23.9f), 185f, 1.04f),
                };
                foreach (var cf in campusFerns)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", g, cf.p, cf.yaw, pairRB: false, scale: Vector3.one * cf.s, castShadows: false));

                // Cascading vines on K-A outer wings, K-B West Outpatient facade & K-D Emergency parapet (Layer R decay)
                var campusVines = new (Vector3 p, float yaw, Vector3 s)[]
                {
                    (new Vector3(-10.8f, 7.65f, -8.32f), 90f, new Vector3(1f, 1.18f, 1.15f)),
                    (new Vector3(15.6f, 7.65f, -8.32f), 90f, new Vector3(1f, 1.12f, 1.12f)),
                    (new Vector3(-15.0f, 6.20f, -2.5f), 0f, new Vector3(1f, 1.05f, 1.10f)),
                    (new Vector3(18.0f, 5.80f, 11.8f), 180f, new Vector3(1f, 1.05f, 1.08f)),
                };
                foreach (var cv in campusVines)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", realRoot, cv.p, cv.yaw, pairRB: false, scale: cv.s, castShadows: false));

                // 3D damp moss cushions along South perimeter fence coping & courtyard planter caps (Layer R)
                var campusMoss = new (Vector3 p, float yaw, float s)[]
                {
                    (new Vector3(-3.5f, 1.00f, -20.0f), 0f, 1.15f),
                    (new Vector3(12.2f, 1.00f, -20.0f), 180f, 1.12f),
                    (new Vector3(18.5f, 1.00f, -20.0f), 0f, 1.08f),
                    (new Vector3(-17.8f, 0.38f, -22.4f), 90f, 1.05f),
                    (new Vector3(22.5f, 0.38f, -23.4f), 90f, 1.05f),
                };
                foreach (var cm in campusMoss)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", realRoot, cm.p, cm.yaw, pairRB: false, scale: Vector3.one * cm.s, castShadows: false));
            }

            // Sculpted AAA horror chiaroscuro architectural moonlight & facade depth fills (DEC-WORLD-20 P1-5/P1-7:
            // raking silver-blue upper moonlight + subtle ground-wing rim fills give crisp 3D depth to brise-soleil,
            // shutters, vines & wet masonry instead of flat black exterior shadows!)
            Lamp("K-A Upper Facade Moon Wash R", LightType.Point, new Vector3(4.0f, 9.6f, -15.6f), 13.5f, 38f, new Color(0.46f, 0.69f, 0.92f), realRoot);
            Lamp("K-A Upper Facade Flank W R", LightType.Point, new Vector3(-9.5f, 8.2f, -14.8f), 9.2f, 30f, new Color(0.44f, 0.67f, 0.90f), realRoot);
            Lamp("K-A Upper Facade Flank E R", LightType.Point, new Vector3(15.5f, 8.2f, -14.8f), 9.2f, 30f, new Color(0.44f, 0.67f, 0.90f), realRoot);
            Lamp("K-A Ground Wing Raking Rim W R", LightType.Point, new Vector3(-3.8f, 3.6f, -12.4f), 6.6f, 18f, new Color(0.48f, 0.68f, 0.88f), realRoot);
            Lamp("K-A Ground Wing Raking Rim E R", LightType.Point, new Vector3(11.6f, 3.6f, -12.4f), 6.6f, 18f, new Color(0.48f, 0.68f, 0.88f), realRoot);
            Lamp("K-A Upper Facade Night Glow B", LightType.Point, new Vector3(4.0f, 8.6f, -15.5f), 16.5f, 42f, new Color(0.80f, 0.92f, 0.84f), repRoot);
            Lamp("K-B Courtyard Moon Wash R", LightType.Point, new Vector3(-20.0f, 8.0f, -13.0f), 11.8f, 35f, new Color(0.46f, 0.68f, 0.86f), realRoot);
            Lamp("K-B Courtyard Operational B", LightType.Point, new Vector3(-20.0f, 8.0f, -13.0f), 14.5f, 34f, new Color(0.80f, 0.92f, 0.84f), repRoot);
            // F-08: Architectural rim moonlight balancing shaded West/North facades of K-B, K-C and K-E!
            Lamp("K-B West Facade Moon Fill R", LightType.Point, new Vector3(-43.5f, 6.8f, 10.0f), 11.5f, 32f, new Color(0.56f, 0.72f, 0.88f), realRoot);
            Lamp("K-B West Facade Fill B", LightType.Point, new Vector3(-43.5f, 6.8f, 10.0f), 13.5f, 34f, new Color(0.82f, 0.90f, 0.88f), repRoot);
            Lamp("K-B North Facade Fill B", LightType.Point, new Vector3(-30.0f, 6.5f, 34.0f), 10.5f, 28f, new Color(0.82f, 0.90f, 0.88f), repRoot);
            Lamp("K-C North Facade Moon Fill R", LightType.Point, new Vector3(35.0f, 9.0f, 74.0f), 11.5f, 34f, new Color(0.54f, 0.70f, 0.88f), realRoot);
            Lamp("K-C North Facade Fill B", LightType.Point, new Vector3(35.0f, 9.0f, 74.0f), 13.0f, 34f, new Color(0.82f, 0.90f, 0.88f), repRoot);
            Lamp("K-E West Facade Moon Fill R", LightType.Point, new Vector3(-46.0f, 7.2f, 52.0f), 10.5f, 30f, new Color(0.54f, 0.70f, 0.88f), realRoot);
            Lamp("K-E West Facade Fill B", LightType.Point, new Vector3(-46.0f, 7.2f, 52.0f), 12.0f, 32f, new Color(0.84f, 0.91f, 0.88f), repRoot);
            Lamp("Inner Light Court Moon Fill R", LightType.Point, new Vector3(9.9f, 5.4f, 11.1f), 10.2f, 20f, new Color(0.50f, 0.72f, 0.90f), realRoot);
            Lamp("Inner Light Court Ward Glow B", LightType.Point, new Vector3(9.9f, 5.4f, 11.1f), 11.5f, 19f, new Color(0.84f, 0.94f, 0.86f), repRoot);
            Lamp("East Wing Overview Moon R", LightType.Point, new Vector3(26.0f, 9.0f, 3.0f), 12.0f, 36f, new Color(0.46f, 0.68f, 0.88f), realRoot);
            Lamp("Canopy Sign Subtle Wash", LightType.Point, new Vector3(4.0f, 3.85f, -12.6f), 3.6f, 9.5f, new Color(0.88f, 0.90f, 0.82f), perm);
            // Floor 2 S1 West Gallery subtle breeze-block moonlight & 2005 operational tube fill
            Lamp("S1 West Gallery Moon Mid R", LightType.Point, new Vector3(-12.3f, 6.4f, 14.0f), 4.2f, 16f, new Color(0.50f, 0.70f, 0.86f), realRoot);
            Lamp("S1 West Gallery Moon North R", LightType.Point, new Vector3(-12.3f, 6.4f, 31.0f), 4.8f, 16f, new Color(0.52f, 0.72f, 0.88f), realRoot);
            Lamp("S1 West Gallery Operational B", LightType.Point, new Vector3(-12.3f, 6.4f, 22.0f), 6.5f, 22f, new Color(0.84f, 0.94f, 0.86f), repRoot);

            if (art)
            {
                // Soft sodium atmospheric rain-cones beneath nearest South Avenue streetlamps (frames B07 gate return & LOC01 approach!)
                VolumetricCone("Streetlamp sodium cone W", new Vector3(-7.0f, 6.55f, -30.0f), new Vector3(-7.0f, 0.20f, -30.0f), 0.35f, 3.2f, "BeamWarm", realRoot, "CH01_StreetConeW");
                VolumetricCone("Streetlamp sodium cone E", new Vector3(16.0f, 6.55f, -31.0f), new Vector3(16.0f, 0.20f, -31.0f), 0.35f, 3.2f, "BeamWarm", realRoot, "CH01_StreetConeE");
                VolumetricCone("KD Emergency crimson mist cone", new Vector3(24.5f, 5.15f, 12.2f), new Vector3(24.5f, 0.40f, 10.4f), 0.85f, 3.6f, "BeamCrimson", realRoot, "CH01_KDEmergencyCone");
            }

            // Seamless 360-degree organic layered treeline & distant Vietnamese town skyline ring (replaces 4 flat HorizonTree cubes!)
            BuildOrganicHorizonRing(g);

            if (multiScene && art && zones.TryGetValue("CAMPUS_EXT", out var extZone))
            {
                var campusProbe = CreateReflectionProbe("Local reflection · Campus Courtyard", new Vector3(8.0f, 3.6f, -14.0f), new Vector3(72.0f, 18.0f, 64.0f), perm);
                extZone.probes.Add(campusProbe);
            }
        }

        private void BuildOrganicHorizonRing(Transform parent)
        {
            const int segs = 72;
            const float radius = 152f;
            const float yBottom = -2.5f;
            const float yTop = 36.0f;
            Vector3 center = new Vector3(8f, 0f, 22f);

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            int ti = 0;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * Mathf.PI * 2f;
                float x = center.x + Mathf.Cos(a) * radius;
                float z = center.z + Mathf.Sin(a) * radius;
                verts[i * 2] = new Vector3(x, yBottom, z);
                verts[i * 2 + 1] = new Vector3(x, yTop, z);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    // Inward-facing cylinder winding (viewed from inside campus)
                    tris[ti++] = b0; tris[ti++] = b1; tris[ti++] = t0;
                    tris[ti++] = b1; tris[ti++] = t1; tris[ti++] = t0;
                }
            }

            var mesh = new Mesh { name = "CTCC_OrganicHorizonRing", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreMesh(mesh);

            var ringGo = Group("Organic Horizon Ring 360", parent).gameObject;
            ringGo.isStatic = true;
            ringGo.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = ringGo.AddComponent<MeshRenderer>();
            rend.sharedMaterial = Mat("HorizonTree");
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            staticArchitecture.Add(ringGo);
        }
    }
}
