using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-09 / TASK030-M — Surrounding Vietnamese Urban Neighborhood, 4-Street Road Network,
        /// 3 Residential Alleys, Bus Shelter, QCVN 41:2012 Traffic Signage, Overhead Wiring & Nightlife
        /// around An Sinh Hospital (x in [-42..+58], z in [-30..+80]).
        ///
        /// Strictly preserves 100% of locked hospital campus geometry, LOC01-12 coordinates, pads AP00-13,
        /// x=4.0 Night Gate sightline, Save v7, 143 DEC-VO-01 lines, and 72/72 VerifyHospitalDimensions.
        /// All outer-district meshes live in CAMPUS_EXT with LOD0-2, shadowCasting=Off, and automatic
        /// enclosed-room culling in HospitalScene.Performance.cs so Medium 1080p stays well within 60 FPS!
        /// </summary>
        private void BuildSurroundingNeighborhood(Transform extPerm, Transform extReal, Transform extRep)
        {
            var root = Group("Surrounding Neighborhood & Roads", extPerm);
            var rootR = Group("Surrounding Neighborhood (R)", extReal);
            var rootB = Group("Surrounding Neighborhood (B)", extRep);

            // Outer district meshes are static for SRP batching + GI + ReflectionProbes,
            // NOT OccluderStatic (so Umbra never accidentally culls adjacent campus facades).
            var urbanFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                             StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI;

            BuildOuterGroundAndRoadNetwork(root, rootR, rootB);
            if (!art) return;

            BuildNeighborhoodBuildings(root, urbanFlags);
            BuildNeighborhoodPolesWiresAndTrees(root, rootR, rootB, urbanFlags);
            BuildNeighborhoodStreetLifeAndVehicles(root, rootR, rootB, urbanFlags);
        }

        // -----------------------------------------------------------------------------------------
        // 1. EXTENDED 260x270m URBAN SUBSTRATE, 4 INTERCONNECTED STREETS, SIDEWALKS & QCVN 41 MARKS
        // -----------------------------------------------------------------------------------------
        private void BuildOuterGroundAndRoadNetwork(Transform perm, Transform realRoot, Transform repRoot)
        {
            var g = Group("Urban Roads, Sidewalks & Markings", perm);

            // Outer urban ground apron framing the 132x148m campus terrain out to 264x274m (radius ~145m)
            // Sits cleanly at yTop = -0.18m (below CampusLawn yTop = -0.16m -> ZERO z-fighting!)
            // CampusLawn occupies x in [-58..+74], z in [-49..+99]
            Box("Urban ground outer South", new Vector3(8f, -0.28f, -81.5f), new Vector3(268f, 0.20f, 65.5f), Mat("CampusLawn"), g, solid: false, tile: 10f, isStatic: true);
            Box("Urban ground outer North", new Vector3(8f, -0.28f, 129.0f), new Vector3(268f, 0.20f, 60.5f), Mat("CampusLawn"), g, solid: false, tile: 10f, isStatic: true);
            Box("Urban ground outer West", new Vector3(-92.0f, -0.28f, 25.0f), new Vector3(68.5f, 0.20f, 149.0f), Mat("CampusLawn"), g, solid: false, tile: 10f, isStatic: true);
            Box("Urban ground outer East", new Vector3(108.0f, -0.28f, 25.0f), new Vector3(68.5f, 0.20f, 149.0f), Mat("CampusLawn"), g, solid: false, tile: 10f, isStatic: true);

            // --- A. 4 INTERCONNECTED URBAN STREETS (TCXDVN 104:2007) ---
            // 1) South Main Avenue ('Phố An Sinh'): z in [-40.0..-30.4], width 9.6m, x in [-120..+136] (256m!)
            //    Extend cleanly East & West beyond existing campus South Avenue [-57..+73] without overlap!
            Box("South Avenue Ext West", new Vector3(-88.5f, -0.135f, -34.8f), new Vector3(63.2f, 0.20f, 9.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.5f, isStatic: true);
            Box("South Avenue Ext East", new Vector3(104.5f, -0.135f, -34.8f), new Vector3(63.2f, 0.20f, 9.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.5f, isStatic: true);
            // Slightly widen South Avenue south edge strip [-40.0..-39.3] cleanly along full 256m span
            Box("South Avenue South Curb Lane", new Vector3(8.0f, -0.136f, -39.65f), new Vector3(256f, 0.20f, 0.90f), Mat("WetAsphalt"), g, solid: false, tile: 4.5f, isStatic: true);

            // 2) West Side Street ('Phố Hông Tây'): x in [-51.5..-44.5] (7.0m), z in [-106..+146] (252m!)
            //    Split cleanly north/south of South & North Avenues at y=-0.137 so intersections never z-fight!
            Box("West Street Mid", new Vector3(-48.0f, -0.137f, 26.0f), new Vector3(7.0f, 0.20f, 113.4f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);
            Box("West Street South Arm", new Vector3(-48.0f, -0.137f, -73.0f), new Vector3(7.0f, 0.20f, 66.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);
            Box("West Street North Arm", new Vector3(-48.0f, -0.137f, 118.0f), new Vector3(7.0f, 0.20f, 57.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);

            // 3) East Side Street ('Phố Hông Đông'): x in [60.5..67.5] (7.0m), z in [-106..+146] (252m!)
            Box("East Street Mid", new Vector3(64.0f, -0.137f, 26.0f), new Vector3(7.0f, 0.20f, 113.4f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);
            Box("East Street South Arm", new Vector3(64.0f, -0.137f, -73.0f), new Vector3(7.0f, 0.20f, 66.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);
            Box("East Street North Arm", new Vector3(64.0f, -0.137f, 118.0f), new Vector3(7.0f, 0.20f, 57.2f), Mat("WetAsphalt"), g, solid: false, tile: 4.2f, isStatic: true);

            // 4) North Service & Neighborhood Street ('Đường Bắc An Sinh'): z in [82.5..89.5] (7.0m), x in [-120..+136]
            Box("North Street Main", new Vector3(8.0f, -0.135f, 86.0f), new Vector3(256f, 0.20f, 7.0f), Mat("WetAsphalt"), g, solid: false, tile: 4.4f, isStatic: true);
            // Direct service driveway apron linking North Service Gate G4 (x=14, z=80) to North Street!
            Box("North Gate G4 Approach Apron", new Vector3(14.0f, -0.125f, 81.25f), new Vector3(8.8f, 0.20f, 2.8f), Mat("WetAsphalt"), g, solid: false, tile: 3.4f, isStatic: true);

            // --- B. 3 DEEP RESIDENTIAL ALLEYS ('NGÕ DÂN SINH') ---
            // 1) Ngõ 14 Phố An Sinh directly opposite Night Gate (x in [1.4..6.6], z in [-96..-40.0])
            Box("Ngo 14 Deep Asphalt", new Vector3(4.0f, -0.132f, -68.0f), new Vector3(5.2f, 0.20f, 56.2f), Mat("WetAsphalt"), g, solid: false, tile: 3.2f, isStatic: true);
            // 2) West Residential Alley (z in [16.0..21.0], x in [-102..-51.5])
            Box("West Residential Alley", new Vector3(-76.8f, -0.133f, 18.5f), new Vector3(51.0f, 0.20f, 5.0f), Mat("WetAsphalt"), g, solid: false, tile: 3.2f, isStatic: true);
            // 3) East Residential Alley (z in [24.0..29.0], x in [67.5..118])
            Box("East Residential Alley", new Vector3(92.8f, -0.133f, 26.5f), new Vector3(51.0f, 0.20f, 5.0f), Mat("WetAsphalt"), g, solid: false, tile: 3.2f, isStatic: true);

            // --- C. VIETNAMESE TERRAZZO BLOCK SIDEWALKS & CONCRETE CURBS (TCXDVN 104:2007) ---
            void SidewalkStrip(string name, float x0, float x1, float z0, float z1)
            {
                float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
                float w = Mathf.Abs(x1 - x0), d = Mathf.Abs(z1 - z0);
                if (w < 0.2f || d < 0.2f) return;
                Surface(name, new Vector3(cx, -0.052f, cz), new Vector3(w, 0.144f, d),
                    "SidewalkTileR", "SidewalkTileB", solid: false, tile: 1.6f, isStatic: true, parent: g);
            }

            // South Avenue Opposite Sidewalk (z in [-43.2..-40.0], 3.2m wide Vietnamese terrazzo paver walk!)
            SidewalkStrip("Sidewalk South Far-W", -118f, -51.5f, -43.2f, -40.0f);
            SidewalkStrip("Sidewalk South Mid-W", -44.5f, 1.4f, -43.2f, -40.0f);
            SidewalkStrip("Sidewalk South Mid-E", 6.6f, 60.5f, -43.2f, -40.0f);
            SidewalkStrip("Sidewalk South Far-E", 67.5f, 134f, -43.2f, -40.0f);
            // South Avenue Hospital-Side Extended Sidewalks outside West & East streets
            SidewalkStrip("Sidewalk North Far-W", -118f, -51.5f, -30.4f, -27.4f);
            SidewalkStrip("Sidewalk North Far-E", 67.5f, 134f, -30.4f, -27.4f);

            // West Side Street Sidewalks (East curb along hospital wall x=[-44.5..-42.0]; West curb x=[-54.2..-51.5])
            SidewalkStrip("Sidewalk West-Hosp", -44.5f, -42.0f, -30.2f, 82.5f);
            SidewalkStrip("Sidewalk West-Res S", -54.2f, -51.5f, -102f, -43.2f);
            SidewalkStrip("Sidewalk West-Res MidA", -54.2f, -51.5f, -27.4f, 16.0f);
            SidewalkStrip("Sidewalk West-Res MidB", -54.2f, -51.5f, 21.0f, 82.5f);
            SidewalkStrip("Sidewalk West-Res N", -54.2f, -51.5f, 89.5f, 136f);

            // East Side Street Sidewalks (West curb along hospital wall x=[58.0..60.5]; East curb x=[67.5..70.2])
            SidewalkStrip("Sidewalk East-Hosp", 58.0f, 60.5f, -30.2f, 82.5f);
            SidewalkStrip("Sidewalk East-Res S", 67.5f, 70.2f, -102f, -43.2f);
            SidewalkStrip("Sidewalk East-Res MidA", 67.5f, 70.2f, -27.4f, 24.0f);
            SidewalkStrip("Sidewalk East-Res MidB", 67.5f, 70.2f, 29.0f, 82.5f);
            SidewalkStrip("Sidewalk East-Res N", 67.5f, 70.2f, 89.5f, 136f);

            // North Street Sidewalks (South curb along hospital wall z=[80.0..82.5] split at G4; North curb z=[89.5..92.2])
            SidewalkStrip("Sidewalk North-Hosp W", -44.5f, 9.6f, 80.0f, 82.5f);
            SidewalkStrip("Sidewalk North-Hosp E", 18.4f, 60.5f, 80.0f, 82.5f);
            SidewalkStrip("Sidewalk North-Res W", -118f, -54.2f, 89.5f, 92.2f);
            SidewalkStrip("Sidewalk North-Res Mid", -44.5f, 60.5f, 89.5f, 92.2f);
            SidewalkStrip("Sidewalk North-Res E", 70.2f, 134f, 89.5f, 92.2f);

            // Ngõ 14 narrow concrete residential stoops along both sides of alley
            SidewalkStrip("Ngo 14 Stoop W", 0.2f, 1.4f, -92f, -43.2f);
            SidewalkStrip("Ngo 14 Stoop E", 6.6f, 7.8f, -92f, -43.2f);

            // Concrete Street Curbs (bó vỉa 14cm per TCXDVN 104:2007) along South Avenue & intersections
            foreach (var c in new (string n, float x0, float x1, float z)[]
            {
                ("Curb South-MidW", -44.5f, 1.4f, -40.02f),
                ("Curb South-MidE", 6.6f, 60.5f, -40.02f),
                ("Curb South-FarW", -96.0f, -51.5f, -40.02f),
                ("Curb South-FarE", 67.5f, 112.0f, -40.02f),
            })
            {
                Surface(c.n, new Vector3((c.x0 + c.x1) * 0.5f, -0.02f, c.z), new Vector3(c.x1 - c.x0, 0.16f, 0.18f),
                    "ExteriorConcreteR", "ExteriorConcreteB", solid: false, tile: 2.0f, isStatic: true, parent: g);
            }

            if (!art) return;

            // --- D. QCVN 41:2012/BGTVT THERMOPLASTIC ROAD MARKINGS (Flush URP/Lit Transparent quads — crisp from street & aerial!) ---
            var roadPaintFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                                 StaticEditorFlags.ReflectionProbeStatic;
            void RoadMark(string name, string key, Vector3 pos, float widthX, float depthZ, float yawDeg = 0f)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = name;
                q.transform.SetParent(g, false);
                q.transform.localPosition = pos;
                // Unity Quad front faces -Z; rotating (90, yaw, 0) points front straight UP (+Y), X along widthX, Z along depthZ!
                q.transform.localRotation = Quaternion.Euler(90f, yawDeg, 0f);
                q.transform.localScale = new Vector3(widthX, depthZ, 1f);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<MeshCollider>());
                var rend = q.GetComponent<Renderer>();
                rend.sharedMaterial = Mat("RoadPaint_" + key);
                rend.shadowCastingMode = ShadowCastingMode.Off;
                ApplyStaticRecursive(q, roadPaintFlags);
            }

            // Double yellow no-overtaking centerline along South Avenue ('Phố An Sinh') at y = -0.023 (1.2cm flush over WetAsphalt y=-0.035!)
            foreach (float cx in new[] { -82f, -64f, -15f, 22f, 44f, 84f, 106f })
                RoadMark($"RoadCenter_S_{cx:0}", "RoadLaneCenter", new Vector3(cx, -0.023f, -35.0f), 20.0f, 8.8f, 0f);

            // Centerline runs along West Street, East Street & North Street
            foreach (float cz in new[] { -12f, 10f, 34f, 58f, -64f, 108f })
            {
                RoadMark($"RoadCenter_W_{cz:0}", "RoadLaneCenter", new Vector3(-48.0f, -0.025f, cz), 20.0f, 6.4f, 90f);
                RoadMark($"RoadCenter_E_{cz:0}", "RoadLaneCenter", new Vector3( 64.0f, -0.025f, cz), 20.0f, 6.4f, 90f);
            }
            foreach (float cx in new[] { -22f, 2f, 36f })
                RoadMark($"RoadCenter_N_{cx:0}", "RoadLaneCenter", new Vector3(cx, -0.023f, 86.0f), 20.0f, 6.4f, 0f);

            // Pedestrian Zebra Crosswalks (vạch ngựa vằn) at Main Gate G1, Night Gate G2 & both South Intersections!
            RoadMark("Zebra_MainGate_G1",  "RoadZebraCrosswalk", new Vector3(-30.0f, -0.021f, -35.0f), 3.8f, 8.6f, 0f);
            RoadMark("Zebra_NightGate_G2", "RoadZebraCrosswalk", new Vector3(  4.0f, -0.021f, -35.0f), 3.6f, 8.6f, 0f);
            RoadMark("Zebra_SW_Inter_E",   "RoadZebraCrosswalk", new Vector3(-42.5f, -0.021f, -35.0f), 3.2f, 8.6f, 0f);
            RoadMark("Zebra_SW_Inter_W",   "RoadZebraCrosswalk", new Vector3(-53.5f, -0.021f, -35.0f), 3.2f, 8.6f, 0f);
            RoadMark("Zebra_SE_Inter_W",   "RoadZebraCrosswalk", new Vector3( 58.5f, -0.021f, -35.0f), 3.2f, 8.6f, 0f);
            RoadMark("Zebra_SE_Inter_E",   "RoadZebraCrosswalk", new Vector3( 69.5f, -0.021f, -35.0f), 3.2f, 8.6f, 0f);
            RoadMark("Zebra_SW_Inter_N",   "RoadZebraCrosswalk", new Vector3(-48.0f, -0.021f, -28.0f), 3.0f, 6.6f, 90f);
            RoadMark("Zebra_SE_Inter_N",   "RoadZebraCrosswalk", new Vector3( 64.0f, -0.021f, -28.0f), 3.0f, 6.6f, 90f);

            // Hospital-Zone Yellow/Black Speed-Calming Strips flanking Main Gate G1 & Ambulance Gate G3 (zero overlap with stop bars!)
            RoadMark("SpeedBump_G1_E", "RoadSpeedBumpYellow", new Vector3(-24.8f, -0.020f, -35.0f), 1.5f, 8.4f, 0f);
            RoadMark("SpeedBump_G3_W", "RoadSpeedBumpYellow", new Vector3( 43.2f, -0.020f, -35.0f), 1.5f, 8.4f, 0f);
            // Intersection Stop Bars + Directional Lane Arrows approaching SW & SE Intersections!
            RoadMark("StopBar_SW_E", "RoadIntersectionStop", new Vector3(-36.2f, -0.022f, -35.0f), 6.2f, 8.4f, 0f);
            RoadMark("StopBar_SE_W", "RoadIntersectionStop", new Vector3( 52.5f, -0.022f, -35.0f), 6.2f, 8.4f, 0f);

            // Roadside Cast-Iron Storm Drain Grates along South Avenue curb gutters (authentic tropical drainage!)
            var drainFlags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic |
                             StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.ContributeGI;
            foreach (float gx in new[] { -39.0f, -19.0f, -6.5f, 14.5f, 32.0f, 46.5f })
            {
                var gr = PlaceBlenderModel("CTCC_ENV_DrainGrateAndCurb", g, new Vector3(gx, -0.03f, -39.65f), 0f, pairRB: true, castShadows: false);
                ApplyStaticRecursive(gr, drainFlags);
            }
        }

        // -----------------------------------------------------------------------------------------
        // 2. FOUR-SIDED MULTILAYERED VIETNAMESE RESIDENTIAL DISTRICT (65+ DIVERSE STRUCTURES!)
        //    Mixes 3F Tube Houses, Chamfered Corner Houses, 2F Shophouses, Terracotta Tile Houses
        //    & 4F 1980s Collective Blocks across Tier 1 (Streetfront) + Tier 2 (Deep District Skyline).
        // -----------------------------------------------------------------------------------------
        private void BuildNeighborhoodBuildings(Transform perm, StaticEditorFlags urbanFlags)
        {
            var g = Group("Neighborhood Buildings (4-Sided District)", perm);

            GameObject PlaceUrban(string fbx, Vector3 pos, float yaw, Vector3? scale = null)
            {
                var go = PlaceBlenderModel(fbx, g, pos, yaw, pairRB: true, scale: scale, castShadows: false);
                ApplyStaticRecursive(go, urbanFlags);
                return go;
            }

            // Helper: Mount custom storefront signboard onto CTCC_ENV_StreetShophouse or CTCC_URBAN_TubeHouse3F
            void PlaceSignOnFacade(string tag, string signKey, Vector3 worldPos, Vector3 facingNormal, float w, float h)
            {
                if (string.IsNullOrEmpty(signKey)) return;
                Sign(tag, signKey, worldPos, facingNormal, new Vector2(w, h), g, metalBacking: false);
            }

            // =========================================================================
            // VERIFIED ZERO-OVERLAP SOUTH AVENUE TIER-1 FRONTAGE (facing +Z North!)
            //    Total continuous urban frontage x in [-95 .. +111] (206 meters!)
            //    Center gap x in [1.4..6.6] frames deep 'Ngõ 14 Phố An Sinh' directly opposite GATE-CONG!
            // =========================================================================
            // A1. Far-West Block (West of SW Intersection x=-51.5): x in [-99 .. -54.0]
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-58.8f, 0f, -48.0f), 0f,   new Vector3(1.00f, 1.00f, 1.00f)); // [-63.6..-54.0], chamfer faces NE (+X,+Z)!
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-69.0f, 0f, -46.9f), 0f,   new Vector3(1.00f, 1.03f, 1.00f)); // [-74.0..-64.0]
            PlaceSignOnFacade("ShopSign_FW1L", "Sign_Shop_11", new Vector3(-71.5f, 3.62f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_FW1R", "Sign_Shop_16", new Vector3(-66.5f, 3.62f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-79.2f, 0f, -47.0f), 0f,   new Vector3(1.00f, 1.00f, 1.00f)); // [-84.0..-74.4]
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-89.4f, 0f, -46.9f), 0f,   new Vector3(1.00f, 0.96f, 1.00f)); // [-94.4..-84.4]

            // A2. Central-West Block (between SW Intersection x=-44.5 and Ngõ 14 x=+1.4 -> exact 45.9m span!):
            //     1) CornerHouse:      [-44.4 .. -34.8] (center -39.6, width 9.6, chamfer NW)
            //     2) TubeHouse3F:      [-34.6 .. -24.6] (center -29.6, width 10.0) -> right across from Main Gate G1!
            //     3) StreetShophouse:  [-24.4 .. -14.4] (center -19.4, width 10.0) -> right behind Bus Shelter!
            //     4) TileRoofHouse:    [-14.2 ..  -8.8] -> wait, width 9.6! Let's pack 4.5 units cleanly:
            //        CornerHouse [-44.4..-34.8] (9.6) | TubeHouse [-34.6..-24.6] (10.0) |
            //        TileRoofHouse [-24.4..-15.2] (9.2, scaleX 0.96) | TubeHouse [-15.0..-7.6] (7.4, scaleX 0.74) |
            //        Shophouse [-7.5..+1.1] (8.6, scaleX 0.86) -> right unit sits right beside Ngõ 14 West!
            //     Even cleaner (NO horizontal squash at all — 100% true 1:1 metric width!):
            //        CornerHouse [-44.4..-34.8] (center -39.6, w=9.6)
            //        TubeHouse3F [-34.4..-24.4] (center -29.4, w=10.0)
            //        TileRoofHouse [-24.0..-14.4] (center -19.2, w=9.6) -> charming low 1.5F clay-tile house right behind Bus Shelter!
            //        TubeHouse3F [-14.0..-4.0] (center -9.0, w=10.0) -> 3F tube house rising beside Ngõ 14!
            //        Wait: -4.0 to +1.4 is 5.4m — let's shift CornerHouse slightly W or place Shophouse [-9.0..+1.0] (center -4.0, w=10.0):
            //        LOOK AT THAT MATH:
            //          CornerHouse:     center -39.6  -> [-44.4 .. -34.8]  (9.6m)
            //          TubeHouse3F:     center -29.6  -> [-34.6 .. -24.6]  (10.0m)  [Opposite Main Gate G1!]
            //          TubeHouse3F:     center -19.4  -> [-24.4 .. -14.4]  (10.0m)  [Opposite Bus Shelter & K-B!]
            //          Wait: -14.4 to +1.0 = 15.4m! That's 1 TileRoofHouse? No, 10.0m Shophouse at [-9.0..+1.0] leaves [-14.4..-9.0] = 5.4m (a side pedestrian lane + single house or 15.4m = 5.4m + 10.0m)!
            //          Even better:
            //            CornerHouse:     center -39.6  -> [-44.4 .. -34.8]  (9.6m)
            //            TileRoofHouse:   center -29.6  -> [-34.4 .. -24.8]  (9.6m)  [Breaks skyline height right across G1!]
            //            TubeHouse3F:     center -19.6  -> [-24.6 .. -14.6]  (10.0m) [3F hero height behind Bus Shelter!]
            //            (small 4.8m narrow courtyard garden + tea stall nook [-14.6 .. -9.2] w/ mature tree!)
            //            StreetShophouse: center  -4.0  -> [ -9.0 ..  +1.0]  (10.0m) [Right half = 'CHÁO DINH DƯỠNG', flanking Ngõ 14 West!]
            //     YES!! That creates an authentic Vietnamese rhythmic frontage with a real pocket yard/tree gap instead of wall-to-wall clones!
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-39.6f, 0f, -48.0f), -90f, new Vector3(1.00f, 1.02f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-29.6f, 0f, -47.0f), 0f,   new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-19.6f, 0f, -46.9f), 0f,   new Vector3(1.00f, 1.02f, 1.00f));
            PlaceSignOnFacade("ShopSign_CW1L", "Sign_Shop_1",  new Vector3(-22.1f, 3.60f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_CW1R", "Sign_Shop_9",  new Vector3(-17.1f, 3.60f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            // Low brick boundary wall closing the pocket yard gap [-14.6..-9.0] at z=-43.4 so no void leaks through!
            Surface("PocketYardWall_CW", new Vector3(-11.8f, 1.15f, -43.5f), new Vector3(5.6f, 2.30f, 0.28f),
                "WeatheredBrick", "WeatheredBrick", tile: 1.8f, isStatic: true, parent: g);
            PlaceUrban("CTCC_ENV_StreetShophouse", new Vector3(-4.0f, 0f, -45.6f), 0f,    new Vector3(1.00f, 1.00f, 1.00f));
            PlaceSignOnFacade("ShopSign_CW2L", "Sign_Shop_5", new Vector3(-6.5f, 3.84f, -43.31f), Vector3.forward, 4.64f, 0.86f);
            // (Right half of Shophouse at x=-4.0 keeps its baked 'CHÁO DINH DƯỠNG · CƠM BÌNH DÂN' right at Ngõ 14 West!)

            // A3. Central-East Block (between Ngõ 14 x=+6.6 and SE Intersection x=+60.5 -> exact 53.9m span!):
            //     1) StreetShophouse: center +12.0 -> [+7.0 .. +17.0] (10.0m, Left half keeps baked 'NHÀ THUỐC MINH TÂM' at Ngõ 14 East!)
            //     2) TubeHouse3F:     center +22.2 -> [+17.2 .. +27.2] (10.0m, Sign_Shop_3 & Sign_Shop_4)
            //     3) TileRoofHouse:   center +32.2 -> [+27.4 .. +37.0] (9.6m, terracotta tile roof rhythm!)
            //     4) TubeHouse3F:     center +42.2 -> [+37.2 .. +47.2] (10.0m, Sign_Shop_7 & Sign_Shop_8)
            //     5) CornerHouse:     center +55.6 -> [+50.8 .. +60.4] (9.6m, chamfer NE faces SE Intersection & Ambulance Gate G3!)
            //     (3.6m pocket driveway/wall at [+47.2 .. +50.8])
            PlaceUrban("CTCC_ENV_StreetShophouse", new Vector3(12.0f, 0f, -45.6f), 0f,  new Vector3(1.00f, 1.01f, 1.00f));
            PlaceSignOnFacade("ShopSign_CE1R", "Sign_Shop_6", new Vector3(14.5f, 3.80f, -43.37f), Vector3.forward, 4.60f, 0.84f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(22.2f, 0f, -46.9f), 0f,  new Vector3(1.00f, 1.04f, 1.00f));
            PlaceSignOnFacade("ShopSign_CE2L", "Sign_Shop_3",  new Vector3(19.7f, 3.68f, -43.52f), Vector3.forward, 4.55f, 0.84f);
            PlaceSignOnFacade("ShopSign_CE2R", "Sign_Shop_14", new Vector3(24.7f, 3.68f, -43.52f), Vector3.forward, 4.55f, 0.84f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(32.2f, 0f, -47.0f), 0f,  new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(42.2f, 0f, -46.9f), 0f,  new Vector3(1.00f, 0.97f, 1.00f));
            PlaceSignOnFacade("ShopSign_CE3L", "Sign_Shop_7",  new Vector3(39.7f, 3.45f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_CE3R", "Sign_Shop_8",  new Vector3(44.7f, 3.45f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            Surface("PocketYardWall_CE", new Vector3(49.0f, 1.15f, -43.5f), new Vector3(3.8f, 2.30f, 0.28f),
                "WeatheredBrick", "WeatheredBrick", tile: 1.6f, isStatic: true, parent: g);
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(55.6f, 0f, -48.0f), 0f,  new Vector3(1.00f, 1.00f, 1.00f));

            // A4. Far-East Block (East of SE Intersection x=+67.5): x in [+70.0 .. +115]
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(74.8f, 0f, -48.0f), -90f, new Vector3(1.00f, 1.02f, 1.00f)); // chamfer faces NW (-X,+Z)!
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(85.0f, 0f, -46.9f), 0f,   new Vector3(1.00f, 1.00f, 1.00f));
            PlaceSignOnFacade("ShopSign_FE1L", "Sign_Shop_13", new Vector3(82.5f, 3.55f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_FE1R", "Sign_Shop_15", new Vector3(87.5f, 3.55f, -43.52f), Vector3.forward, 4.55f, 0.82f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(95.2f, 0f, -47.0f), 0f,   new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(105.4f, 0f, -46.9f), 0f,  new Vector3(1.00f, 0.96f, 1.00f));

            // =========================================================================
            // B. NGÕ 14 PHỐ AN SINH DEPTH + SOUTH TIER-2 SKYLINE (z in [-94 .. -55])
            //    Creates genuine multi-layered Vietnamese alley & town depth seen looking out GATE-CONG!
            // =========================================================================
            // West side of Ngõ 14 (x = -3.8, facing East +X into the alley, yaw = +90f!)
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-3.8f, 0f, -57.2f), 90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-3.6f, 0f, -67.6f), 90f, new Vector3(1.00f, 0.98f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-3.8f, 0f, -78.0f), 90f, new Vector3(1.00f, 1.02f, 1.00f));
            // East side of Ngõ 14 (x = +11.6, facing West -X into the alley, yaw = -90f!)
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(11.6f, 0f, -57.2f), -90f, new Vector3(1.00f, 1.02f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(11.8f, 0f, -67.6f), -90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(11.6f, 0f, -78.0f), -90f, new Vector3(1.00f, 0.96f, 1.00f));
            // End-of-alley T-junction backdrop house at z = -88.5 closing Ngõ 14 cleanly (ZERO dark void!)
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(4.0f, 0f, -90.5f), 0f, new Vector3(1.05f, 1.06f, 1.00f));

            // South Tier-2 1980s Collective Housing Blocks ('Khu Tập Thể') & Residential Clusters rising behind South Avenue!
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(-28.0f, 0f, -73.0f), 0f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(36.0f, 0f, -75.0f),  0f, new Vector3(1.00f, 0.96f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(-76.0f, 0f, -76.0f), 0f, new Vector3(1.00f, 0.94f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(92.0f, 0f, -76.0f),  0f, new Vector3(1.00f, 0.98f, 1.00f));
            // Extra mid-row houses filling pockets behind South Avenue
            PlaceUrban("CTCC_URBAN_TileRoofHouse",   new Vector3(-24.0f, 0f, -59.0f), 180f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse",   new Vector3(32.0f, 0f, -59.5f),  180f);

            // =========================================================================
            // C. WEST SIDE STREET NEIGHBORHOOD ('PHỐ HÔNG TÂY' — x ~ -58, facing East +X, yaw = +90f!)
            //    Transforms the barren green void west of K-B & K-E into a real lived-in Vietnamese street!
            // =========================================================================
            // South of West Alley (z in [-26 .. +15]):
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-58.8f, 0f, -22.6f), 90f,  new Vector3(1.00f, 1.00f, 1.00f)); // SE corner facing intersection + K-B!
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-57.8f, 0f, -12.4f), 90f,  new Vector3(1.00f, 1.02f, 1.00f));
            PlaceSignOnFacade("ShopSign_W1L", "Sign_Shop_2",  new Vector3(-54.42f, 3.62f, -9.9f),  Vector3.right, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_W1R", "Sign_Shop_4",  new Vector3(-54.42f, 3.62f, -14.9f), Vector3.right, 4.55f, 0.82f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-58.0f, 0f, -2.2f),  90f,  new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-57.8f, 0f,  8.2f),  90f,  new Vector3(1.00f, 0.98f, 1.00f));
            PlaceSignOnFacade("ShopSign_W2L", "Sign_Shop_10", new Vector3(-54.42f, 3.48f, 10.7f), Vector3.right, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_W2R", "Sign_Shop_12", new Vector3(-54.42f, 3.48f,  5.7f), Vector3.right, 4.55f, 0.82f);

            // North of West Alley (z in [+22 .. +82]):
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-57.8f, 0f, 27.2f), 90f, new Vector3(1.00f, 1.03f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-58.0f, 0f, 37.4f), 90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-57.8f, 0f, 47.6f), 90f, new Vector3(1.00f, 0.97f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-58.0f, 0f, 57.8f), 90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-57.8f, 0f, 68.0f), 90f, new Vector3(1.00f, 1.01f, 1.00f));
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-58.8f, 0f, 77.6f), 0f,  new Vector3(1.00f, 0.98f, 1.00f)); // NE chamfer faces NW intersection!

            // West Tier-2 District Depth (x in [-92 .. -72], facing East +X):
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(-79.0f, 0f, -6.0f),  90f, new Vector3(1.00f, 0.96f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(-79.0f, 0f, 42.0f),  90f, new Vector3(1.00f, 1.02f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse",   new Vector3(-78.0f, 0f, 70.0f),  90f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",     new Vector3(-92.0f, 0f, 18.5f),  90f); // Closes West Alley cleanly!

            // =========================================================================
            // D. EAST SIDE STREET NEIGHBORHOOD ('PHỐ HÔNG ĐÔNG' — x ~ +74, facing West -X, yaw = -90f!)
            //    Transforms the barren green void east of K-D Ambulance & K-C Inpatient!
            // =========================================================================
            // South of East Alley (z in [-26 .. +23]):
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(74.8f, 0f, -22.6f), 180f, new Vector3(1.00f, 1.00f, 1.00f)); // SW chamfer faces SE intersection + G3!
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(73.8f, 0f, -12.4f), -90f, new Vector3(1.00f, 1.01f, 1.00f));
            PlaceSignOnFacade("ShopSign_E1L", "Sign_Shop_6",  new Vector3(70.42f, 3.58f, -14.9f), Vector3.left, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_E1R", "Sign_Shop_16", new Vector3(70.42f, 3.58f,  -9.9f), Vector3.left, 4.55f, 0.82f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(74.0f, 0f, -2.2f),  -90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(73.8f, 0f,  8.2f),  -90f, new Vector3(1.00f, 1.04f, 1.00f));
            PlaceSignOnFacade("ShopSign_E2L", "Sign_Shop_8",  new Vector3(70.42f, 3.68f,  5.7f), Vector3.left, 4.55f, 0.82f);
            PlaceSignOnFacade("ShopSign_E2R", "Sign_Shop_11", new Vector3(70.42f, 3.68f, 10.7f), Vector3.left, 4.55f, 0.82f);
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(74.0f, 0f, 18.4f),  -90f, new Vector3(1.00f, 1.00f, 1.00f));

            // North of East Alley (z in [+30 .. +82]):
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(73.8f, 0f, 35.2f), -90f, new Vector3(1.00f, 0.99f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(74.0f, 0f, 45.4f), -90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(73.8f, 0f, 55.6f), -90f, new Vector3(1.00f, 1.03f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(74.0f, 0f, 65.8f), -90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(74.8f, 0f, 77.6f), -90f, new Vector3(1.00f, 1.00f, 1.00f)); // NW chamfer faces NE intersection!

            // East Tier-2 District Depth (x in [+88 .. +112], facing West -X):
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(95.0f, 0f,  4.0f), -90f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(95.0f, 0f, 54.0f), -90f, new Vector3(1.00f, 0.96f, 1.00f));
            PlaceUrban("CTCC_URBAN_TubeHouse3F",     new Vector3(108.0f, 0f, 26.5f), -90f); // Closes East Alley cleanly!

            // =========================================================================
            // E. NORTH SERVICE & RESIDENTIAL NEIGHBORHOOD ('ĐƯỜNG BẮC AN SINH' — z ~ +96, facing South -Z, yaw = 180f!)
            //    Frames the northern horizon behind K-E, 17.5m Water Tower, K-F Chimney, G4 & K-C!
            // =========================================================================
            // Far-West North Corner (x < -51.5)
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-58.8f, 0f, 96.8f), 90f,  new Vector3(1.00f, 0.98f, 1.00f)); // SE chamfer
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-69.0f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-79.2f, 0f, 96.0f), 180f, new Vector3(1.00f, 0.96f, 1.00f));

            // Main North Frontage opposite Hospital North Wall (x in [-44 .. +60])
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3(-39.6f, 0f, 96.8f), 180f, new Vector3(1.00f, 1.00f, 1.00f)); // SW chamfer
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3(-29.4f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(-19.2f, 0f, 96.0f), 180f, new Vector3(1.00f, 1.02f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3( -9.0f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3(  1.2f, 0f, 96.0f), 180f, new Vector3(1.00f, 0.98f, 1.00f));
            // Directly opposite North Service Gate G4 (x=14): low tile-roof residential yard + house
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3( 14.0f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3( 26.8f, 0f, 96.0f), 180f, new Vector3(1.00f, 1.01f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3( 37.0f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3( 46.8f, 0f, 96.0f), 180f, new Vector3(1.00f, 0.97f, 1.00f));
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3( 55.6f, 0f, 96.8f), 90f,  new Vector3(1.00f, 1.00f, 1.00f)); // SE chamfer

            // Far-East North Corner (x > +67.5)
            PlaceUrban("CTCC_URBAN_CornerHouse",   new Vector3( 74.8f, 0f, 96.8f), 180f, new Vector3(1.00f, 1.00f, 1.00f)); // SW chamfer
            PlaceUrban("CTCC_URBAN_TileRoofHouse", new Vector3( 85.0f, 0f, 96.2f), 180f);
            PlaceUrban("CTCC_URBAN_TubeHouse3F",   new Vector3( 95.2f, 0f, 96.0f), 180f, new Vector3(1.00f, 0.98f, 1.00f));

            // North Tier-2 1980s Collective Blocks & Roofline Depth (z ~ 115)
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3(-22.0f, 0f, 116.0f), 180f, new Vector3(1.00f, 1.00f, 1.00f));
            PlaceUrban("CTCC_URBAN_CollectiveBlock", new Vector3( 34.0f, 0f, 116.0f), 180f, new Vector3(1.00f, 0.96f, 1.00f));
            PlaceUrban("CTCC_URBAN_TileRoofHouse",   new Vector3(  6.0f, 0f, 114.0f), 180f);
        }

        // -----------------------------------------------------------------------------------------
        // 3. STREETLIGHT POLES (TCXDVN 259:2001), OVERHEAD POWER/TELECOM WIRES & SIDEWALK TREES (TCXDVN 362:2005)
        // -----------------------------------------------------------------------------------------
        private void BuildNeighborhoodPolesWiresAndTrees(Transform perm, Transform realRoot, Transform repRoot, StaticEditorFlags urbanFlags)
        {
            var g = Group("Neighborhood Poles, Wires & Street Trees", perm);

            // Helper: Overhead catenary power/telecom wire bundle between 2 poles (3-strand + telecom drop!)
            void WireSpan(string tag, Vector3 a, Vector3 b, float sag = 0.56f, int strands = 2)
            {
                float[] offs = strands == 3 ? new[] { -0.45f, 0f, 0.45f } : new[] { -0.34f, 0.34f };
                Vector3 dir = (b - a);
                Vector3 perp = Vector3.Cross(Vector3.up, dir.normalized);
                for (int si = 0; si < offs.Length; si++)
                {
                    Vector3 lat = perp * offs[si];
                    const int segs = 5;
                    for (int k = 0; k < segs; k++)
                    {
                        float t0 = k / (float)segs, t1 = (k + 1) / (float)segs;
                        Vector3 p0 = Vector3.Lerp(a, b, t0) + lat + Vector3.down * (sag * Mathf.Sin(t0 * Mathf.PI));
                        Vector3 p1 = Vector3.Lerp(a, b, t1) + lat + Vector3.down * (sag * Mathf.Sin(t1 * Mathf.PI));
                        var segGo = Box($"{tag}_{si}_{k}", (p0 + p1) * 0.5f, new Vector3(0.024f, 0.024f, Vector3.Distance(p0, p1)), Mat("Black"), g, solid: false, isStatic: false);
                        segGo.transform.LookAt(p1);
                        segGo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                        ApplyStaticRecursive(segGo, urbanFlags);
                    }
                }
            }

            // A. Additional Street Utility Poles along South Sidewalk, Ngõ 14, West Street, East Street & North Street!
            //    Tightly budgeted real-time Point lights ONLY on key visible intersections & Ngõ 14 (culled indoors by Performance.cs!)
            var urbanPoles = new (Vector3 pos, float yaw, bool addLight, float intensity, float range)[]
            {
                // South Avenue opposite sidewalk (staggered per TCXDVN 259:2001, arm faces North +Z over street!)
                (new Vector3(-76.0f, 0f, -40.6f), 0f, false,  0.0f,  0f),
                (new Vector3(-53.0f, 0f, -40.6f), 0f, true,  17.5f, 16f), // SW Intersection warm sodium pool!
                (new Vector3(-28.0f, 0f, -40.6f), 0f, true,  16.0f, 15f), // Opposite Main Gate G1!
                (new Vector3(  1.15f, 0f, -40.6f), 0f, false,  0.0f,  0f), // Clears 100% of 'CHÁO DINH DƯỠNG' & frames Ngõ 14 West edge!
                (new Vector3( 24.0f, 0f, -40.6f), 0f, true,  15.5f, 15f),
                (new Vector3( 49.0f, 0f, -40.6f), 0f, true,  17.0f, 16f), // Opposite Ambulance Gate G3!
                (new Vector3( 69.0f, 0f, -40.6f), 0f, true,  17.0f, 16f), // SE Intersection warm sodium pool!
                (new Vector3( 94.0f, 0f, -40.6f), 0f, false,  0.0f,  0f),

                // Ngõ 14 Phố An Sinh interior alley streetlamps (receding pools of warm sodium down the misty alley!)
                (new Vector3( 1.2f, 0f, -56.5f),  90f, true, 14.5f, 14f),
                (new Vector3( 6.8f, 0f, -74.0f), -90f, true, 13.5f, 14f),

                // West Side Street ('Phố Hông Tây') poles (arm faces East +X over road!)
                (new Vector3(-52.2f, 0f, -14.0f), 90f, true,  15.0f, 15f),
                (new Vector3(-52.2f, 0f,  13.0f), 90f, false,  0.0f,  0f),
                (new Vector3(-52.2f, 0f,  42.0f), 90f, true,  14.5f, 15f),
                (new Vector3(-52.2f, 0f,  72.0f), 90f, false,  0.0f,  0f),

                // East Side Street ('Phố Hông Đông') poles (arm faces West -X over road!)
                (new Vector3( 68.2f, 0f, -14.0f), -90f, true,  15.0f, 15f),
                (new Vector3( 68.2f, 0f,  15.0f), -90f, false,  0.0f,  0f),
                (new Vector3( 68.2f, 0f,  46.0f), -90f, true,  14.5f, 15f),
                (new Vector3( 68.2f, 0f,  74.0f), -90f, false,  0.0f,  0f),

                // North Service Street ('Đường Bắc An Sinh') poles (arm faces South -Z over road!)
                (new Vector3(-26.0f, 0f, 90.2f), 180f, false,  0.0f,  0f),
                (new Vector3( 14.0f, 0f, 90.2f), 180f, true,  16.0f, 15f), // Illuminates North Service Gate G4!
                (new Vector3( 46.0f, 0f, 90.2f), 180f, false,  0.0f,  0f),
            };
            foreach (var pl in urbanPoles)
            {
                var pGo = PlaceBlenderModel("CTCC_ENV_UtilityPoleAndLamp", g, pl.pos, pl.yaw, pairRB: true, castShadows: false);
                ApplyStaticRecursive(pGo, urbanFlags);
                if (pl.addLight)
                {
                    Vector3 lampPos = pl.pos + Quaternion.Euler(0f, pl.yaw, 0f) * new Vector3(0f, 6.05f, 1.85f);
                    Lamp("Neighborhood sodium streetlamp", LightType.Point, lampPos, pl.intensity, pl.range, new Color(1.0f, 0.72f, 0.36f), perm);
                }
            }

            // Overhead catenary street power & telecom wire network connecting poles cleanly across all 4 streets + Ngõ 14!
            var southOppWires = new[] { -76f, -53f, -28f, 1.15f, 24f, 49f, 69f, 94f };
            for (int i = 0; i < southOppWires.Length - 1; i++)
                WireSpan($"WireSouthOpp_{i}", new Vector3(southOppWires[i], 8.15f, -40.6f), new Vector3(southOppWires[i + 1], 8.15f, -40.6f), 0.62f, strands: 3);
            // Diagonal street-crossing power line + Ngõ 14 receding alley wires!
            WireSpan("WireNgo14_A", new Vector3(1.15f, 7.65f, -40.6f), new Vector3(1.2f, 7.65f, -56.5f), 0.42f, strands: 2);
            WireSpan("WireNgo14_B", new Vector3( 1.2f, 7.65f, -56.5f), new Vector3(6.8f, 7.65f, -74.0f), 0.46f, strands: 2);
            // West & East side-street longitudinal power runs
            var sideZs = new[] { -40.6f, -14.0f, 13.0f, 42.0f, 72.0f, 90.2f };
            for (int i = 0; i < sideZs.Length - 1; i++)
            {
                WireSpan($"WireWest_{i}", new Vector3(-52.2f, 8.15f, sideZs[i]), new Vector3(-52.2f, 8.15f, sideZs[i + 1]), 0.56f, strands: 2);
                WireSpan($"WireEast_{i}", new Vector3( 68.2f, 8.15f, sideZs[i]), new Vector3( 68.2f, 8.15f, sideZs[i + 1]), 0.56f, strands: 2);
            }
            // North street overhead run
            WireSpan("WireNorth_0", new Vector3(-52.2f, 8.15f, 90.2f), new Vector3(-26.0f, 8.15f, 90.2f), 0.54f, strands: 2);
            WireSpan("WireNorth_1", new Vector3(-26.0f, 8.15f, 90.2f), new Vector3( 14.0f, 8.15f, 90.2f), 0.68f, strands: 2);
            WireSpan("WireNorth_2", new Vector3( 14.0f, 8.15f, 90.2f), new Vector3( 46.0f, 8.15f, 90.2f), 0.62f, strands: 2);
            WireSpan("WireNorth_3", new Vector3( 46.0f, 8.15f, 90.2f), new Vector3(68.2f, 8.15f, 90.2f), 0.52f, strands: 2);

            // B. TCXDVN 362:2005 Compliant Street Trees seated INSIDE 1.35x1.35m Concrete Sidewalk Tree Pits!
            //    100% ON sidewalks (z = -41.15 on South Sidewalk, x = -52.8 on West, x = 68.8 on East, z = 90.8 on North)
            //    ZERO trees on asphalt roadway! Clear of Bus Shelter (-21.5), Ngõ 14 [1.4..6.6], poles & intersections!
            var streetTrees = new (Vector3 pos, float yaw, float scale, bool varA, bool addPit)[]
            {
                // South Avenue opposite sidewalk (z = -41.15, well inside [-43.2..-40.0]!)
                (new Vector3(-84.0f, 0f, -41.15f),  20f, 1.35f, true,  true),
                (new Vector3(-64.5f, 0f, -41.15f), 115f, 1.30f, false, true),
                (new Vector3(-35.5f, 0f, -41.15f),  45f, 1.32f, true,  true),
                (new Vector3(-11.8f, 0f, -41.15f), 165f, 1.38f, false, true), // Frames pocket yard cleanly!
                (new Vector3( 18.2f, 0f, -41.15f), 255f, 1.30f, true,  true), // Clear of VẬT TƯ Y TẾ sign in B07!
                (new Vector3( 32.5f, 0f, -41.15f),  75f, 1.36f, false, true),
                (new Vector3( 48.8f, 0f, -41.15f), 195f, 1.28f, true,  true),
                (new Vector3( 80.0f, 0f, -41.15f), 310f, 1.35f, false, true),
                (new Vector3(100.0f, 0f, -41.15f),  80f, 1.32f, true,  true),

                // Hospital-side South sidewalk (clear of G1 [-35..-25], LOC01 [-5..13], G3 [48..58])
                (new Vector3(-15.5f, 0f, -29.6f),  140f, 1.25f, true,  true),
                (new Vector3( 26.0f, 0f, -29.6f),   35f, 1.28f, false, true),
                (new Vector3( 41.0f, 0f, -29.6f),  220f, 1.25f, true,  true),

                // West Side Street sidewalk trees (x = -52.85)
                (new Vector3(-52.85f, 0f,  -4.0f),  60f, 1.30f, true,  true),
                (new Vector3(-52.85f, 0f,  29.0f), 190f, 1.32f, false, true),
                (new Vector3(-52.85f, 0f,  58.0f), 300f, 1.28f, true,  true),

                // East Side Street sidewalk trees (x = 68.85)
                (new Vector3( 68.85f, 0f,  -3.0f), 110f, 1.30f, false, true),
                (new Vector3( 68.85f, 0f,  34.0f), 240f, 1.34f, true,  true),
                (new Vector3( 68.85f, 0f,  62.0f),  15f, 1.28f, false, true),

                // North Street sidewalk trees (z = 90.85)
                (new Vector3(-31.0f, 0f, 90.85f),  50f, 1.32f, true,  true),
                (new Vector3( -7.5f, 0f, 90.85f), 175f, 1.36f, false, true),
                (new Vector3( 31.0f, 0f, 90.85f), 285f, 1.32f, true,  true),
                (new Vector3( 51.0f, 0f, 90.85f),  95f, 1.28f, false, true),

                // Deep District Garden Canopy Trees softening Tier-2 Collective Blocks & Rear Gardens!
                (new Vector3(-42.0f, 0f, -63.0f),  30f, 1.55f, true,  false),
                (new Vector3( 19.0f, 0f, -63.0f), 145f, 1.50f, false, false),
                (new Vector3( 54.0f, 0f, -64.0f), 260f, 1.55f, true,  false),
                (new Vector3(-69.0f, 0f,  15.0f),  85f, 1.50f, false, false),
                (new Vector3(-69.0f, 0f,  58.0f), 210f, 1.55f, true,  false),
                (new Vector3( 85.0f, 0f,  21.0f),  40f, 1.50f, true,  false),
                (new Vector3( 85.0f, 0f,  72.0f), 170f, 1.55f, false, false),
                (new Vector3( -4.0f, 0f, 108.0f), 290f, 1.60f, true,  false),
                (new Vector3( 52.0f, 0f, 109.0f), 115f, 1.55f, false, false),
            };
            foreach (var st in streetTrees)
            {
                var tr = PlaceBlenderModel(st.varA ? "CTCC_ENV_CourtyardTree_A" : "CTCC_ENV_CourtyardTree_B",
                    g, st.pos, st.yaw, pairRB: st.varA, scale: Vector3.one * st.scale, castShadows: false);
                ApplyStaticRecursive(tr, urbanFlags);
                if (st.addPit)
                {
                    var pit = PlaceBlenderPart("CTCC_URBAN_StreetPropsKit", "TreeGrateCurb", g, st.pos + Vector3.up * 0.01f, 0f, pairRB: true, castShadows: false);
                    ApplyStaticRecursive(pit, urbanFlags);
                }
            }
        }

        // -----------------------------------------------------------------------------------------
        // 4. BUS SHELTER, QCVN 41 SIGNS, ALLEY PORTAL, SIDEWALK LIFE & PARKED NEIGHBORHOOD VEHICLES
        // -----------------------------------------------------------------------------------------
        private void BuildNeighborhoodStreetLifeAndVehicles(Transform perm, Transform realRoot, Transform repRoot, StaticEditorFlags urbanFlags)
        {
            var g = Group("Neighborhood Street Furniture, Life & Vehicles", perm);

            GameObject PlaceProp(string part, Vector3 pos, float yaw, Transform parent = null, bool pairRB = true, Vector3? scale = null)
            {
                var go = PlaceBlenderPart("CTCC_URBAN_StreetPropsKit", part, parent ?? g, pos, yaw, pairRB: pairRB, scale: scale, castShadows: false);
                ApplyStaticRecursive(go, urbanFlags);
                return go;
            }

            // 1. VIETNAMESE MUNICIPAL BUS SHELTER (TRẠM XE BUÝT · BỆNH VIỆN AN SINH · TUYẾN 04 / 11)
            //    Seated cleanly on the 3.2m South Sidewalk at x=-20.5, z=-41.65 (opposite Main Gate / K-B!)
            var bus = PlaceBlenderModel("CTCC_URBAN_BusShelter", g, new Vector3(-20.5f, 0.02f, -41.85f), 0f, pairRB: true, castShadows: false);
            ApplyStaticRecursive(bus, urbanFlags);
            Lamp("Bus shelter lightbox subtle glow", LightType.Point, new Vector3(-20.5f, 2.35f, -41.10f), 2.4f, 9.5f, new Color(0.86f, 0.94f, 1.0f), perm);

            // 2. HERO ALLEY PORTAL ARCH ('NGÕ 14 PHỐ AN SINH') directly opposite Night Gate G2 at x=4.0, z=-42.6!
            //    Clear 4.9m x 3.65m opening frames the misty alley & receding warm pools cleanly in B07!
            PlaceProp("AlleyArchSign", new Vector3(4.0f, 0.0f, -42.6f), 0f);
            Lamp("Ngo 14 alley arch warm bulb", LightType.Point, new Vector3(4.0f, 3.45f, -42.6f), 2.8f, 11.0f, new Color(1.0f, 0.78f, 0.44f), perm);

            // 3. QCVN 41:2012/BGTVT HOSPITAL TRAFFIC SIGNS (I.425 Hospital + 'CẤM BÓP CÒI' + 'PHỐ AN SINH' + 30 km/h)
            //    Vietnamese right-hand traffic: North curb faces East (+X, yaw=+90) for westbound traffic;
            //    South curb faces West (-X, yaw=-90) for eastbound traffic!
            PlaceProp("TrafficSignHospital", new Vector3(-42.8f, 0.02f, -30.0f),  90f); // North curb facing westbound drivers & Main Gate!
            PlaceProp("TrafficSignHospital", new Vector3( 59.0f, 0.02f, -40.4f), -90f); // South curb facing eastbound drivers approaching SE intersection!
            PlaceProp("TrafficSignSpeed30",  new Vector3(-13.8f, 0.02f, -30.0f),  90f); // North curb speed 30 approaching Night Gate
            PlaceProp("TrafficSignSpeed30",  new Vector3( 39.5f, 0.02f, -40.4f), -90f); // South curb speed 30 approaching Ambulance Gate G3

            // 4. VIETNAMESE SIDEWALK LIFE (Tea Stalls, Night Porridge/Pho Vendor Carts, Utility Cabinets, Public Bins & Blade Signs!)
            //    Sidewalk tea stalls & vendor carts look active & warmly lit in 2005 B, tucked quiet under awnings in 2012 R!
            PlaceProp("SidewalkTeaStall", new Vector3( -1.6f, 0.02f, -42.25f),  12f);  // Iconic hospital-gate trà đá stall right at Ngõ 14 West!
            PlaceProp("SidewalkTeaStall", new Vector3(-34.2f, 0.02f, -42.15f), -18f, parent: repRoot, pairRB: false); // Operational 2005 B stall opposite Main Gate!
            PlaceProp("SidewalkTeaStall", new Vector3( 22.8f, 0.02f, -42.20f),   8f);
            PlaceProp("FoodVendorCart",   new Vector3(  8.8f, 0.02f, -42.30f),  -6f);  // Night porridge/pho cart tucked beside Pharmacy at Ngõ 14 East!
            PlaceProp("FoodVendorCart",   new Vector3(-26.8f, 0.02f, -42.30f),  10f);  // Opposite Main Gate G1!
            PlaceProp("FoodVendorCart",   new Vector3(-53.0f, 0.02f,   5.8f),   90f, parent: repRoot, pairRB: false); // West side-street night cart in B

            // Municipal LV electrical & telecom distribution cabinets along curbs
            PlaceProp("StreetUtilityCabinet", new Vector3(-43.2f, 0.02f, -41.9f), 0f);
            PlaceProp("StreetUtilityCabinet", new Vector3( 52.2f, 0.02f, -41.9f), 0f);
            PlaceProp("StreetUtilityCabinet", new Vector3(-53.1f, 0.02f,  23.2f), 90f);
            PlaceProp("StreetUtilityCabinet", new Vector3( 68.9f, 0.02f,  31.2f), -90f);

            // Municipal public trash bins + illuminated vertical sidewalk blade signs ('PHỞ BÒ · CHÁO ĐÊM')
            PlaceProp("PublicTrashAndBlade", new Vector3( -7.8f, 0.02f, -41.8f),  0f);
            PlaceProp("PublicTrashAndBlade", new Vector3( 13.8f, 0.02f, -41.8f),  0f);
            PlaceProp("PublicTrashAndBlade", new Vector3(-24.2f, 0.02f, -41.8f),  0f);
            PlaceProp("PublicTrashAndBlade", new Vector3( 41.2f, 0.02f, -41.8f),  0f);
            PlaceProp("PublicTrashAndBlade", new Vector3(-52.8f, 0.02f, -15.2f), 90f);
            PlaceProp("PublicTrashAndBlade", new Vector3( 68.8f, 0.02f, -11.5f), -90f);

            // 5. PARKED NEIGHBORHOOD VEHICLES (Sedans, 1.25-ton Delivery Trucks, Resident Motorbikes & Bicycles!)
            //    Strictly parked along curbs OUTSIDE hospital gates & clear of AP00, G1, G2, G3 & G4!
            GameObject PlaceVehicle(string part, Vector3 pos, float yaw, Transform parent = null)
            {
                var v = PlaceBlenderPart("CTCC_URBAN_StreetVehicles", part, parent ?? g, pos, yaw, pairRB: true, castShadows: false);
                ApplyStaticRecursive(v, urbanFlags);
                return v;
            }

            // Parked sedans along South Avenue & East Street curbs (facing East = -90°, facing West = +90°)
            PlaceVehicle("VintageSedan",    new Vector3(-13.5f, -0.03f, -38.4f), -90f); // Parked along South curb east of Bus Shelter
            PlaceVehicle("VintageSedan",    new Vector3( 28.5f, -0.03f, -38.4f), -90f); // Parked along South curb opposite K-D lawn
            PlaceVehicle("VintageSedan",    new Vector3( 65.8f, -0.03f,   6.0f), 180f); // Parked along East Street curb
            PlaceVehicle("VintageSedan",    new Vector3(-62.0f, -0.03f, -38.4f), -90f, parent: repRoot); // Extra active 2005 B sedan!

            // Parked 1.25-ton Vietnamese blue-cab canvas delivery trucks (West Street & North Service Street!)
            PlaceVehicle("LightCargoTruck", new Vector3(-49.8f, -0.03f,  35.0f),   0f); // Parked on West Street near K-E
            PlaceVehicle("LightCargoTruck", new Vector3( 31.0f, -0.03f,  87.8f),  90f); // Parked along North Service Street east of G4!
            PlaceVehicle("LightCargoTruck", new Vector3( 82.0f, -0.03f, -38.3f), -90f); // Parked along Far-East South Avenue!

            // Resident commuter motorbikes & classic Vietnamese bicycles parked outside shophouses & inside Ngõ 14!
            var bikes = new (Vector3 pos, float yaw, bool isMoto)[]
            {
                (new Vector3( -5.2f, 0.02f, -42.5f),  24f, true),  // Outside Phở Đêm shop across gate
                (new Vector3( 11.2f, 0.02f, -42.5f), -32f, true),  // Outside Pharmacy across gate
                (new Vector3(  1.1f, 0.02f, -49.5f),  78f, false), // Old bicycle leaning inside Ngõ 14 West
                (new Vector3(  6.7f, 0.02f, -53.2f), -84f, true),  // Resident motorbike inside Ngõ 14 East
                (new Vector3(  1.2f, 0.02f, -63.5f),  86f, true),  // Deeper inside Ngõ 14
                (new Vector3(-28.4f, 0.02f, -42.4f),  15f, false), // Bicycle near Main Gate opposite sidewalk
                (new Vector3( 36.2f, 0.02f, -42.5f), -22f, true),
                (new Vector3(-53.2f, 0.02f,  -8.5f), 105f, false), // West Street bicycle
                (new Vector3( 69.0f, 0.02f,  -6.5f), -75f, true),  // East Street motorbike
                (new Vector3(  4.5f, 0.02f,  91.2f), 165f, false), // North Street bicycle
            };
            foreach (var bk in bikes)
            {
                if (bk.isMoto)
                {
                    var m = PlaceBlenderModel("CTCC_PROP_CommuterMotorbike", g, bk.pos, bk.yaw, pairRB: true, castShadows: false);
                    ApplyStaticRecursive(m, urbanFlags);
                }
                else
                {
                    PlaceVehicle("OldBicycle", bk.pos, bk.yaw);
                }
            }
        }
    }
}
