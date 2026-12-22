using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// Instantiate a single named sub-mesh part from a multi-part Cycles-baked Blender 4.5 FBX
        /// (e.g. ExamCouch from CTCC_PROP_OutpatientExamSet, SteamBoiler from CTCC_PROP_LogisticsMachinery),
        /// preserving full paired R/B PBR materials and LOD hierarchy.
        /// </summary>
        private GameObject PlaceBlenderPart(string fbxName, string partName, Transform parent, Vector3 localPos,
            float yawDeg = 0f, bool pairRB = true, bool forceAged = false, Vector3? scale = null, bool castShadows = false) =>
            PlaceBlenderModel(fbxName, parent, localPos, yawDeg, pairRB, forceAged, scale, castShadows, onlyPart: partName);

        /// <summary>
        /// Project An Sinh — Campus V2.0 Full Architectural Interiors & Courtyard Utility Stations.
        /// Eliminates every hollow shell across all 6 blocks (K-A..K-F) + KA-KD-LINK + UT-01..UT-05,
        /// organized into named WingGroup_* containers inside Campus_Interiors for runtime culling.
        /// Strictly avoids every locked LOC01-12 coordinate, pad, door, trigger, and NavMesh corridor.
        /// </summary>
        private void BuildCampusV2InteriorsAndUtilities(Transform extPerm, Transform extReal, Transform extRep,
            Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            BuildCampusV2_BlockKA_Annexes(wingPerm, wingReal, wingRep);
            BuildCampusV2_BlockKB_Interiors(wingPerm, wingReal, wingRep);
            BuildCampusV2_BlockKC_Interiors(wingPerm, wingReal, wingRep);
            BuildCampusV2_BlockKD_Interiors(wingPerm, wingReal, wingRep);
            BuildCampusV2_BlockKE_Interiors(wingPerm, wingReal, wingRep);
            BuildCampusV2_BlockKF_Interiors(wingPerm, wingReal, wingRep);
            BuildCampusV2_CourtyardUtilities(extPerm, extReal, extRep);
        }

        private void AddInteriorPartition(Transform parent, string name, float y, float h, bool alongX,
            float axis, float a, float b, float doorCenter = float.NaN, float doorWidth = 1.20f, bool solid = false, float doorHeight = 2.22f)
        {
            void Span(float from, float to, float low, float tall)
            {
                if (to - from < 0.08f) return;
                if (low == 0f && tall > 1.25f)
                {
                    Span(from, to, 0f, 1.15f);
                    Span(from, to, 1.15f, tall - 1.15f);
                    return;
                }
                float mid = (from + to) * 0.5f;
                float cy = y + low + tall * 0.5f;
                string rMat = low == 0f && tall < 1.25f ? "DadoR" : "PlasterR";
                string bMat = rMat == "DadoR" ? "DadoB" : "PlasterB";
                var segment = Surface(name, alongX ? new Vector3(mid, cy, axis) : new Vector3(axis, cy, mid),
                    alongX ? new Vector3(to - from, tall, WardPartition) : new Vector3(WardPartition, tall, to - from),
                    rMat, bMat, solid: solid, tile: 2.0f, isStatic: true, parent: parent);
                if (art && multiScene && solid) hospitalWalls.Add(segment.GetComponent<BoxCollider>());
            }
            if (float.IsNaN(doorCenter))
            {
                Span(a, b, 0f, h);
            }
            else
            {
                float hw = doorWidth * 0.5f;
                Span(a, doorCenter - hw, 0f, h);
                Span(doorCenter + hw, b, 0f, h);
                Span(doorCenter - hw, doorCenter + hw, doorHeight, h - doorHeight);
            }
        }

        private void FurnishFourBedWard(Transform perm, Transform rep, string tag, Vector3 origin, float floorY, bool southFacing)
        {
            if (!art) return;
            float zRow1 = origin.z - 1.65f;
            float zRow2 = origin.z + 1.65f;
            float[] xs = { origin.x - 1.45f, origin.x + 1.45f };
            for (int i = 0; i < 2; i++)
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WardBed", perm, new Vector3(xs[i], floorY, zRow1), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_BedsideCabinet", perm, new Vector3(xs[i] + 0.78f, floorY, zRow1 - 0.55f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WardBed", perm, new Vector3(xs[i], floorY, zRow2), 180f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_BedsideCabinet", perm, new Vector3(xs[i] - 0.78f, floorY, zRow2 + 0.55f), 180f, pairRB: true, castShadows: false));
            }
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_IVStand", perm, new Vector3(origin.x, floorY, zRow1 + 0.25f), 25f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", perm, new Vector3(origin.x, floorY + 3.42f, origin.z), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_CeilingFan", perm, new Vector3(origin.x, floorY + 3.38f, origin.z + (southFacing ? -0.2f : 0.2f)), 0f, pairRB: true, castShadows: false));
        }

        // -----------------------------------------------------------------------------------------
        // 1. BLOCK K-A ANNEXES (1F West/East, 2F Wards P.201-P.206, 3F Wards P.301-P.304)
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKA_Annexes(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KA_Annex", wingPerm);
            var gB = Group("WingGroup_KA_Annex_B", wingRep);

            // 1F West Medical Records & Duty Doctors Annex (extended cleanly to z=12.02 step-in portal wall — closes A06 floor/ceiling gap!)
            Surface("KA-1F-W2 floor", new Vector3(-11.4f, -0.04f, 6.21f), new Vector3(6.4f, 0.14f, 11.62f), "FloorR", "FloorB", tile: 2.0f, isStatic: true, parent: g);
            Surface("KA-1F-W2 ceil", new Vector3(-11.4f, 3.68f, 6.21f), new Vector3(6.4f, 0.16f, 11.62f), "PlasterR", "PlasterB", tile: 2.2f, isStatic: true, parent: g);
            AddInteriorPartition(g, "KA-1F-W1 split", 0f, 3.6f, true, 0.4f, -14.7f, -8.3f, doorCenter: -12.6f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-1F-W2 east", 0f, 3.6f, false, -8.3f, 0.4f, 12.02f);

            // 2F Structural Floor Slabs (Y=4.0, cleanly split around S1 Stairwell [-11..-0.9, -7.9..-2.45], Inner Light Court [5.6..14.2, 8.1..14.1] & S3!)
            Surface("KA-2F South-East Slab", new Vector3(8.4f, 3.92f, 0.0f), new Vector3(18.6f, 0.22f, 15.8f), "FloorR", "FloorB", tile: 2.8f, isStatic: true, parent: g);
            Surface("KA-2F North-West Front Slab", new Vector3(-5.9f, 3.92f, 2.75f), new Vector3(10.0f, 0.22f, 10.3f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KA-2F West-Mid Slab", new Vector3(-2.6f, 3.92f, 11.1f), new Vector3(16.2f, 0.22f, 6.2f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KA-2F East-Mid Slab", new Vector3(16.0f, 3.92f, 11.1f), new Vector3(3.8f, 0.22f, 6.6f), "FloorR", "FloorB", tile: 2.2f, isStatic: true, parent: g);
            Surface("KA-2F East-North Slab", new Vector3(13.9f, 3.92f, 23.0f), new Vector3(7.6f, 0.22f, 17.4f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KA-2F West-North Slab", new Vector3(-4.2f, 3.92f, 23.0f), new Vector3(13.0f, 0.22f, 17.4f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            // 2F Corridor spine walls & Ward dividers (P.201..P.203 South-East clear of S1 stairwell void!)
            AddInteriorPartition(g, "KA-2F Corr N", 4.0f, 3.6f, true, 0.4f, -10.8f, 10.8f, 4.0f, 2.2f, solid: true);
            AddInteriorPartition(g, "KA-2F Corr N · WC", 4.0f, 3.6f, true, 0.4f, 10.8f, 17.6f, 13.12f, WcDoorClear, solid: true);
            var kaWardEdges = new[] { -.90f, 5.40f, 11.60f, 17.60f };
            foreach (float x in kaWardEdges)
                AddInteriorPartition(g, $"KA-2F WardDiv {x}", 4.0f, 3.6f, false, x, -7.78f, -2.6f, solid: true);
            AddInteriorPartition(g, "KA-2F Bậu cửa sổ buồng bệnh", 4f, .54f, true, -7.76f, -.90f, 17.60f, solid: true);
            for (int ward = 0; ward < kaWardEdges.Length - 1; ward++)
            {
                float x0 = kaWardEdges[ward], x1 = kaWardEdges[ward + 1];
                string id = "P20" + (ward + 1);
                AddWardEntrance(g, id, 4f, -2.6f, x0, x1);
                if (art)
                    FurnishMeasuredWard(g, gB, id, 4.03f, Rect.MinMaxRect(x0 + .08f, -7.68f, x1 - .08f, -2.68f));
            }

            // 3F Structural Floor Slabs (Y=8.0, split around Inner Light Court & LOC07/08; true Core 03 KA-301..303 partitions in MainBlockClinical.cs!)
            Surface("KA-3F South Slab", new Vector3(1.5f, 7.92f, 0.0f), new Vector3(32.6f, 0.22f, 15.8f), "FloorR", "FloorB", tile: 2.8f, isStatic: true, parent: g);
            Surface("KA-3F West-Mid Slab", new Vector3(-4.6f, 7.92f, 11.1f), new Vector3(20.2f, 0.22f, 6.2f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KA-3F East-Mid Slab", new Vector3(16.0f, 7.92f, 11.0f), new Vector3(3.8f, 0.22f, 6.4f), "FloorR", "FloorB", tile: 2.2f, isStatic: true, parent: g);
            Surface("KA-3F North-Core Slab", new Vector3(-2.2f, 7.92f, 21.8f), new Vector3(24.8f, 0.22f, 15.0f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);

            if (art)
            {
                AddWardWC(g, "KA · WC chung tầng 2", new Vector3(13.12f, 4.03f, .40f), 0f, 2.32f, 2.38f, existingFront: true);
                AddLiftLanding(g, wingReal, gB, .03f);
                // DEC-WORLD-12 (R104): Continuous stretcher elevator shaft spanning ALL floors 1F -> 2F -> 3F -> Rooftop Machine Room!
                AddInteriorPartition(g, "Thang cáng · Vách phía Tây", .03f, 11.75f, false, LiftWestX + .10f, LiftZ - 1.11f, LiftZ + 1.11f, solid: true);
                foreach (float endZ in new[] { LiftZ - 1.11f, LiftZ + 1.11f })
                    AddInteriorPartition(g, "Thang cáng · Vách bên", .03f, 11.75f, true, endZ, LiftWestX, -8.32f, solid: true);
                AddInteriorPartition(g, "Thang cáng · Vách phía Đông 3F", 7.95f, 3.83f, false, -8.32f, LiftZ - 1.11f, LiftZ + 1.11f, solid: true);
                Surface("Thang cáng · Trần giếng đỉnh", new Vector3(-9.66f, 11.78f, LiftZ), new Vector3(2.80f, 0.20f, 2.34f), "PlasterR", "PlasterB", solid: true, tile: 1.8f, isStatic: true, parent: g);
            }

            // Operational 2005 Layer-B interior glow fills visible through glazed K-A 2F/3F windows!
            Lamp("KA-2F South Ward Glow B", LightType.Point, new Vector3(4.0f, 6.8f, -4.8f), 4.8f, 16f, new Color(0.86f, 0.96f, 0.87f), gB);
            Lamp("KA-2F East LightCourt Ward B", LightType.Point, new Vector3(13.5f, 6.8f, 18.0f), 4.2f, 14f, new Color(0.86f, 0.96f, 0.87f), gB);
            Lamp("KA-3F South Ward Glow B", LightType.Point, new Vector3(-3.0f, 10.8f, -4.8f), 4.2f, 15f, new Color(0.86f, 0.96f, 0.87f), gB);
        }

        // -----------------------------------------------------------------------------------------
        // 2. BLOCK K-B — OUTPATIENT CLINIC 2F (Waiting, Pharmacy, 4 Clinics, Clinical Lab, 2F Specialists)
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKB_Interiors(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KB", wingPerm);
            var gB = Group("WingGroup_KB_B", wingRep);

            const float y1 = 0.31f;
            const float y2 = 4.04f;

            // 1F Terrazzo waiting hall, clinical lab ceramic floor & clean hospital plaster ceilings!
            // 2F floor & 1F ceiling cleanly split around SW Stairwell cutout x=[-37.7..-35.0], z=[-7.6..0.6] (DEC-WORLD-12)!
            Surface("KB-1F Main Floor", new Vector3(-30.0f, y1 - 0.04f, 6.2f), new Vector3(15.6f, 0.10f, 27.6f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KB-1F Lab Tile Floor", new Vector3(-30.0f, y1 - 0.04f, 23.9f), new Vector3(15.6f, 0.10f, 7.6f), "LabCeramicTileR", "LabCeramicTileB", tile: 1.8f, isStatic: true, parent: g);
            Surface("KB-1F Ceiling East", new Vector3(-28.60f, 3.78f, 10.0f), new Vector3(12.8f, 0.08f, 35.4f), "PlasterR", "PlasterB", tile: 3.0f, isStatic: true, parent: g);
            Surface("KB-1F Ceiling NW", new Vector3(-36.40f, 3.78f, 14.15f), new Vector3(2.8f, 0.08f, 27.1f), "PlasterR", "PlasterB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KB-2F Main Floor East", new Vector3(-28.60f, y2 - 0.04f, 10.0f), new Vector3(12.8f, 0.10f, 35.4f), "FloorR", "FloorB", tile: 2.6f, isStatic: true, parent: g);
            Surface("KB-2F Main Floor NW", new Vector3(-36.40f, y2 - 0.04f, 14.15f), new Vector3(2.8f, 0.10f, 27.1f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KB-2F Ceiling", new Vector3(-30.0f, 7.76f, 10.0f), new Vector3(15.6f, 0.08f, 35.4f), "PlasterR", "PlasterB", tile: 3.0f, isStatic: true, parent: g);

            // Real interior staircase connecting K-B 1F <-> 2F inside SW stairwell core (x=[-37.7..-35.0], z=[-7.6..0.6])!
            Flight(g, "KB-Stair-1Fto2F", new Vector3(-36.35f, y1, -7.2f), new Vector3(-36.35f, y2, 0.0f), 2.1f);
            if (art)
            {
                for (float bz = -6.6f; bz <= -0.6f; bz += 2.0f)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(-34.98f, y2, bz), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(-36.35f, y2, -7.56f), 0f, pairRB: true, castShadows: false));
            }

            // 1F Partitions: Waiting Hall (z=-7.7..4.0), Central Clinic Corridor (x=-31.6..-28.4, z=4..20), Lab (z=20..27.7)
            AddInteriorPartition(g, "KB-1F Hall North", y1, 3.55f, true, 4.0f, -37.7f, -22.3f, doorCenter: -30.0f, doorWidth: 2.4f);
            AddInteriorPartition(g, "KB-1F Lab South", y1, 3.55f, true, 20.0f, -37.7f, -22.3f, doorCenter: -30.0f, doorWidth: 1.8f);
            AddInteriorPartition(g, "KB-1F Corr W", y1, 3.55f, false, -31.6f, 4.0f, 20.0f, doorCenter: 12.0f, doorWidth: 1.4f, solid: true);
            AddInteriorPartition(g, "KB-1F Corr E", y1, 3.55f, false, -28.4f, 4.0f, 20.0f, doorCenter: 12.0f, doorWidth: 1.4f, solid: true);
            foreach (float cz in new[] { 9.2f, 14.6f })
            {
                AddInteriorPartition(g, $"KB-1F ClinicDivW {cz}", y1, 3.55f, true, cz, -37.7f, -31.6f);
                AddInteriorPartition(g, $"KB-1F ClinicDivE {cz}", y1, 3.55f, true, cz, -28.4f, -22.3f);
            }

            // 2F Partitions: Central corridor & 6 Specialist Clinics (Obstetrics, Dental, ENT, Ultrasound, ECG, Staff)
            AddInteriorPartition(g, "KB-2F Corr W", y2, 3.65f, false, -31.6f, -7.7f, 24.0f, doorCenter: 8.0f, doorWidth: 1.6f);
            AddInteriorPartition(g, "KB-2F Corr E", y2, 3.65f, false, -28.4f, -7.7f, 24.0f, doorCenter: 8.0f, doorWidth: 1.6f);
            foreach (float cz in new[] { -1.2f, 5.4f, 12.0f, 18.6f })
            {
                if (cz > 0.8f)
                    AddInteriorPartition(g, $"KB-2F DivW {cz}", y2, 3.65f, true, cz, -37.7f, -31.6f);
                AddInteriorPartition(g, $"KB-2F DivE {cz}", y2, 3.65f, true, cz, -28.4f, -22.3f);
            }

            if (art)
            {
                // 1F Waiting Hall: Registration/Pharmacy Counter + Waiting Benches + Signs!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PharmacyCounter", g, new Vector3(-33.4f, y1, 2.2f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PharmacyCounter", g, new Vector3(-25.2f, y1, -3.5f), 90f, pairRB: true, castShadows: false));
                AddClosedPharmacy(wingReal, new Vector3(-25.2f, y1, -3.5f));
                foreach (float bx in new[] { -33.4f, -29.6f })
                    foreach (float bz in new[] { -5.2f, -2.6f, -0.2f })
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g, new Vector3(bx, y1, bz), 180f, pairRB: true, castShadows: false));
                Sign("KB Registration Sign", "Sign_KB_Registration", new Vector3(-33.4f, y1 + 2.75f, 3.88f), Vector3.back, new Vector2(2.6f, 0.56f), g, metalBacking: true);
                Sign("KB Lab Sign", "Sign_KB_Lab", new Vector3(-30.0f, y1 + 2.75f, 19.88f), Vector3.back, new Vector2(2.4f, 0.54f), g, metalBacking: true);
                Sign("KB Clinics Sign", "Sign_KB_Clinics", new Vector3(-30.0f, y1 + 2.75f, 3.88f), Vector3.back, new Vector2(2.2f, 0.52f), g, metalBacking: true);

                // 1F Outpatient Clinics (4 fully equipped examination rooms!)
                var clinicCenters = new[]
                {
                    new Vector3(-34.6f, y1, 6.6f), new Vector3(-34.6f, y1, 11.9f), new Vector3(-34.6f, y1, 17.2f),
                    new Vector3(-25.4f, y1, 6.6f), new Vector3(-25.4f, y1, 11.9f), new Vector3(-25.4f, y1, 17.2f),
                };
                for (int i = 0; i < clinicCenters.Length; i++)
                {
                    var c = clinicCenters[i];
                    float yaw = c.x < -30f ? 90f : -90f;
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "ExamCouch", g, c + new Vector3(c.x < -30f ? -1.4f : 1.4f, 0f, -1.1f), yaw, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "StepStool", g, c + new Vector3(c.x < -30f ? -0.6f : 0.6f, 0f, -1.1f), yaw, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "PrivacyScreen", g, c + new Vector3(c.x < -30f ? -0.38f : 0.38f, 0f, -0.35f), yaw, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, c + new Vector3(0f, 0f, 1.45f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, c + new Vector3(0f, 0f, 2.05f), 180f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, c + new Vector3(0f, 3.45f, 0f), 90f, pairRB: true, castShadows: false));
                }

                // 1F Clinical Laboratory (Xét nghiệm) — 3 lab benches w/ microscopes, centrifuges & reagent jars!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(-35.0f, y1, 23.8f), -90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(-25.0f, y1, 23.8f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(-30.0f, y1, 26.8f), 0f, pairRB: true, castShadows: false));
                MountFluorescentUnderBeam(g, new Vector3(-30.0f, ClinicalLabBeamY, ClinicalLabBeamZ), alongX: true);

                // F-06: 2F Specialist Clinics (9 distinct clinical/diagnostic rooms + corridor waiting benches & lighting!)
                // West rooms (x=[-37.7..-31.6]): 1=Ultrasound, 2=ECG, 3=ENT, 4=Dental/Procedure (clear of SW stairwell cutout z<0.6!)
                float[] wCenters = { 2.1f, 8.7f, 15.3f, 21.4f };
                for (int wi = 0; wi < wCenters.Length; wi++)
                {
                    float cz = wCenters[wi];
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "ExamCouch", g, new Vector3(-35.6f, y2, cz - 0.8f), 90f, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "StepStool", g, new Vector3(-34.8f, y2, cz - 0.8f), 90f, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "PrivacyScreen", g, new Vector3(-34.5f, y2, cz + 0.1f), 90f, pairRB: true));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-33.4f, y2, cz + 1.45f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-33.4f, y2, cz + 2.05f), 180f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", g, new Vector3(-37.55f, y2 + 1.56f, cz + 1.15f), -90f, pairRB: true, castShadows: false));
                    if (wi == 0)
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PatientMonitorCart", g, new Vector3(-36.4f, y2, cz + 0.55f), 65f, pairRB: true, castShadows: false));
                    else if (wi == 1)
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", g, new Vector3(-36.2f, y2, cz + 0.70f), 20f, pairRB: true, castShadows: false));
                    else if (wi == 2)
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_OxygenCylinderCart", g, new Vector3(-36.9f, y2, cz - 1.95f), 90f, pairRB: true, castShadows: false));
                    else
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(-36.5f, y2, cz + 1.85f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-34.6f, y2 + 3.55f, cz), 90f, pairRB: true, castShadows: false));
                }
                // East rooms (x=[-28.4..-22.3]): Lab, Consultation, Head Doctor, Records, Specialist Diagnostics
                float[] eCenters = { -4.4f, 2.1f, 8.7f, 15.3f, 21.4f };
                for (int ei = 0; ei < eCenters.Length; ei++)
                {
                    float cz = eCenters[ei];
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-25.0f, y2, cz), -90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-24.2f, y2, cz), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "FilingCabinet", g, new Vector3(-22.85f, y2, cz + 1.75f), 90f, pairRB: true));
                    if (ei == 0 || ei == 3)
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(-26.8f, y2, cz - 1.95f), 0f, pairRB: true, castShadows: false));
                    else if (ei == 1)
                        staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GuestSofaSet", g, new Vector3(-27.0f, y2, cz - 1.85f), 0f, pairRB: true));
                    else if (ei == 2)
                        staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", g, new Vector3(-28.05f, y2, cz + 1.45f), -90f, pairRB: true));
                    else
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", g, new Vector3(-23.2f, y2, cz - 1.85f), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-25.4f, y2 + 3.55f, cz), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-30.0f, y2 + 3.55f, cz), 0f, pairRB: true, castShadows: false));
                }
                // Corridor waiting benches along central K-B 2F spine (leaving wide TCVN clear path!)
                foreach (float bz in new[] { 4.2f, 11.4f, 18.2f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g, new Vector3(-31.18f, y2, bz), -90f, pairRB: true, castShadows: false));
            }

            // Operational B lighting inside K-B 1F Waiting/Pharmacy, Lab & 2F Clinics (+ subtle moonlight R for 3A atmosphere!)
            Lamp("KB-1F Waiting Hall Tubes B", LightType.Point, new Vector3(-29.5f, y1 + 3.1f, -2.5f), 5.2f, 18f, new Color(0.88f, 0.96f, 0.88f), gB);
            Lamp("KB-1F Clinical Lab Tubes B", LightType.Point, new Vector3(-30.0f, y1 + 3.1f, 23.8f), 4.6f, 15f, new Color(0.88f, 0.97f, 0.92f), gB);
            Lamp("KB-2F Specialist Corridor B", LightType.Point, new Vector3(-30.0f, y2 + 3.1f, 8.0f), 4.5f, 18f, new Color(0.86f, 0.96f, 0.88f), gB);
            Lamp("KB-2F Specialist North B", LightType.Point, new Vector3(-30.0f, y2 + 3.1f, 18.5f), 3.6f, 15f, new Color(0.88f, 0.96f, 0.90f), gB);
            Lamp("KB-2F West Clinics B", LightType.Point, new Vector3(-34.6f, y2 + 3.05f, 11.8f), 3.2f, 16f, new Color(0.90f, 0.96f, 0.91f), gB);
            Lamp("KB-2F East Clinics B", LightType.Point, new Vector3(-25.4f, y2 + 3.05f, 11.8f), 3.2f, 16f, new Color(0.90f, 0.96f, 0.91f), gB);
        }

        // -----------------------------------------------------------------------------------------
        // 3. BLOCK K-C — 3-STORY INPATIENT WARD BLOCK (12 Wards / 48 Beds, 3 Nurse Stations, East Stair)
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKC_Interiors(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KC", wingPerm);
            var gB = Group("WingGroup_KC_B", wingRep);

            float[] floors = { 0.30f, 4.04f, 8.04f };
            for (int f = 0; f < floors.Length; f++)
            {
                float fy = floors[f];
                if (f == 0)
                {
                    Surface($"KC-F{f + 1} Floor", new Vector3(35.0f, fy - 0.04f, 57.0f), new Vector3(25.6f, 0.10f, 21.6f), "FloorR", "FloorB", tile: 2.8f, isStatic: true, parent: g);
                }
                else
                {
                    // Split upper floors cleanly around K-C East Stairwell opening x=[44.85..47.85], z=[54.2..62.2] (fixes A22 slab collision!)
                    Surface($"KC-F{f + 1} Floor W", new Vector3(33.525f, fy - 0.04f, 57.0f), new Vector3(22.65f, 0.10f, 21.6f), "FloorR", "FloorB", tile: 2.8f, isStatic: true, parent: g);
                    Surface($"KC-F{f + 1} Floor ES", new Vector3(46.325f, fy - 0.04f, 50.2f), new Vector3(2.95f, 0.10f, 8.0f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
                    Surface($"KC-F{f + 1} Floor EN", new Vector3(46.325f, fy - 0.04f, 65.0f), new Vector3(2.95f, 0.10f, 5.6f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
                    if (art)
                    {
                        for (float bz = 55.2f; bz <= 61.2f; bz += 2.0f)
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(44.86f, fy, bz), 90f, pairRB: true, castShadows: false));
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(46.30f, fy, 54.24f), 0f, pairRB: true, castShadows: false));
                    }
                }
                const float south = 46.38f, bedRoomEnd = 51.65f, corridor = 63f;
                var edges = new[] { 22.30f, 27.92f, 33.54f, 39.16f, 44.78f };
                foreach (float x in edges)
                    AddInteriorPartition(g, $"KC-F{f + 1} WardDiv {x}", fy, 3.62f, false, x, south, corridor, solid: true);
                AddInteriorPartition(g, "KC · Bậu cửa sổ Nam", fy, .56f, true, south, edges[0], edges[4], solid: true);
                AddInteriorPartition(g, "KC · Bậu cửa sổ Bắc", fy, .57f, true, 67.86f, edges[0], edges[4], solid: true);
                for (int ward = 0; ward < edges.Length - 1; ward++)
                {
                    float x0 = edges[ward], x1 = edges[ward + 1];
                    string id = $"KC-F{f + 1}-W{ward + 1}";
                    AddWardEntrance(g, id, fy, corridor, x0, x1);
                    AddInteriorPartition(g, id + " · Vách đệm", fy, 3.62f, true, bedRoomEnd, x0, x1,
                        (x0 + x1) * .5f, 1.46f, solid: true);
                    if (art)
                    {
                        FurnishMeasuredWard(g, gB, id, fy, Rect.MinMaxRect(x0 + .08f, south + .08f, x1 - .08f, bedRoomEnd - .08f));
                        // Flush WC enclosure against WardDiv x1 (eliminates double stepped wall seam seen in kc1-dayhall-diag!)
                        AddWardWC(g, id + " · WC", new Vector3(x1 - 1.20f, fy, 52.75f), 0f, 2.38f, 2.30f);
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g,
                            new Vector3(x0 + .67f, fy, 57.71f), -90f, pairRB: true, castShadows: false));
                        // F-06: Vary K-C wide ward bay alcoves & corridors by floor/ward index (oxygen, wheelchairs, linen carts, benches!)
                        int vIdx = f * 4 + ward;
                        if (vIdx % 3 == 0)
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g,
                                new Vector3(x0 + .67f, fy, 60.45f), -90f, pairRB: true, castShadows: false));
                        else if (vIdx % 3 == 1)
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", g,
                                new Vector3(x0 + .95f, fy, 59.85f), -75f + (ward * 18f), pairRB: true, castShadows: false));
                        else
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_OxygenCylinderCart", g,
                                new Vector3(x0 + .82f, fy, 60.15f), 110f, pairRB: true, castShadows: false));
                        if (ward % 2 == 1)
                            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", g,
                                new Vector3(x1 - 1.15f, fy, 59.10f), 14f * (f + 1), pairRB: true, castShadows: false));
                    }
                }

                if (art)
                {
                    // Keep the nursing bay on the north side of the stretcher route.
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(35.0f, fy, 66.85f), 180f, pairRB: true, castShadows: false));
                    Box("KC · Va chạm bàn điều dưỡng", new Vector3(35f, fy + .43f, 66.85f), new Vector3(1.32f, .86f, .65f),
                        Mat("Wood"), g, solid: true).GetComponent<Renderer>().enabled = false;
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(35.0f, fy, 67.53f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", g, new Vector3(36.12f, fy + 1.55f, 67.68f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_BedStatusBoard", g, new Vector3(32.5f, fy + 1.65f, 67.6f), 0f, pairRB: true, castShadows: false));
                }
                Lamp($"KC-F{f + 1} Ward Hall B", LightType.Point, new Vector3(35.0f, fy + 3.1f, 54.0f), 4.6f, 20f, new Color(0.86f, 0.96f, 0.87f), gB);
                Lamp($"KC-F{f + 1} Corridor West B", LightType.Point, new Vector3(26.2f, fy + 3.1f, 65.2f), 3.4f, 16f, new Color(0.88f, 0.96f, 0.89f), gB);
                Lamp($"KC-F{f + 1} Corridor East B", LightType.Point, new Vector3(41.8f, fy + 3.1f, 65.2f), 3.4f, 16f, new Color(0.88f, 0.96f, 0.89f), gB);
            }

            // East Concrete Staircase inside K-C stairwell core (x=[45.0..47.4], z=[54.5..62.0]) visible through breeze blocks!
            for (int f = 0; f < 2; f++)
            {
                Flight(g, $"KC-Stair-F{f + 1}", new Vector3(46.2f, floors[f], 54.6f), new Vector3(46.2f, floors[f + 1], 61.8f), 2.1f);
            }
        }

        // -----------------------------------------------------------------------------------------
        // 4. BLOCK K-D — EMERGENCY DEPARTMENT, TRAUMA, OBSERVATION, MINOR SURGERY, X-RAY & KA-KD-LINK
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKD_Interiors(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KD", wingPerm);
            var gB = Group("WingGroup_KD_B", wingRep);

            const float y = 0.20f;

            // KA-KD-LINK Transition Corridor (x=[9.3..17.9], z=[14.25..21.95] — strictly clears LOC04 wall at x=9.1 & LightCourt z<=14.1!)
            Surface("KA-KD-LINK Floor", new Vector3(13.6f, 0.02f, 18.1f), new Vector3(8.6f, 0.14f, 7.6f), "FloorR", "FloorB", tile: 2.0f, isStatic: true, parent: g);
            AddInteriorPartition(g, "KA-KD-LINK Wall S", 0f, 3.80f, true, 14.32f, 9.3f, 17.9f);
            AddInteriorPartition(g, "KA-KD-LINK Wall N", 0f, 3.80f, true, 21.92f, 9.3f, 17.9f);

            // K-D Main Interior Floor & clean hospital plaster ceiling
            Surface("KD Main Floor", new Vector3(30.5f, y - 0.03f, 23.0f), new Vector3(24.6f, 0.08f, 17.6f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KD Main Ceiling", new Vector3(30.5f, 4.14f, 23.0f), new Vector3(24.6f, 0.08f, 17.6f), "PlasterR", "PlasterB", tile: 3.0f, isStatic: true, parent: g);
            // Functional Room Partitions inside K-D:
            //   Observation Ward (West: x=18.3..24.4) | Trauma Bay (Center: x=24.4..35.4, z=14.3..27.4)
            //   Minor Surgery (North-Center: x=24.4..35.4, z=27.4..31.7) | X-Ray & Darkroom (SE/NE: x=35.4..42.7)
            AddInteriorPartition(g, "KD Obs Wall E", y, 3.95f, false, 24.4f, 14.3f, 31.7f, doorCenter: 22.5f, doorWidth: 2.4f, solid: true);
            AddInteriorPartition(g, "KD Obs Wall W", y, 3.95f, false, 18.28f, 14.3f, 31.7f, doorCenter: 18.02f, doorWidth: 1.64f, solid: true);
            AddInteriorPartition(g, "KD Obs South sill", y, .56f, true, 14.30f, 18.28f, 24.4f, solid: true);
            AddInteriorPartition(g, "KD Obs · Phần vệ sinh", y, 3.95f, true, 27.4f, 18.28f, 24.4f, 21.4f, 1.38f, solid: true);
            AddInteriorPartition(g, "KD MinorSurg S", y, 3.95f, true, 27.4f, 24.4f, 35.4f, doorCenter: 30.0f, doorWidth: 1.6f, solid: true);
            AddInteriorPartition(g, "KD XRay W", y, 3.95f, false, 35.4f, 14.3f, 19.2f, doorCenter: 16.8f, doorWidth: 1.4f, solid: true);
            AddInteriorPartition(g, "KD XRay N", y, 3.95f, true, 19.2f, 35.4f, 42.7f);
            AddInteriorPartition(g, "KD Darkroom W", y, 3.95f, false, 35.4f, 26.8f, 31.7f, doorCenter: 29.2f, doorWidth: 1.2f);
            AddInteriorPartition(g, "KD Darkroom S", y, 3.95f, true, 26.8f, 35.4f, 42.7f);

            if (art)
            {
                // KA-KD-LINK ceiling, beams, MEP & clinical transfer furnishings authored in MainBlockClinical.cs (DEC-WORLD-11)
                // KD-01 Triage Desk & Waiting at Ambulance Entry (x=36..42, z=20..26)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(38.2f, y, 25.4f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(38.2f, y, 26.0f), 180f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", g, new Vector3(41.2f, y, 24.8f), -70f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g, new Vector3(38.6f, y, 20.1f), 180f, pairRB: true, castShadows: false));
                Sign("KD Trauma Sign", "Sign_KD_Trauma", new Vector3(35.3f, y + 2.85f, 22.5f), Vector3.right, new Vector2(2.2f, 0.56f), g, metalBacking: true);

                // KD-02 Trauma & Resuscitation Bay (3 stretchers + 2 red crash carts + CRT monitor + O2 cart on proper Y=0.20 + exam lamps!)
                for (int i = 0; i < 3; i++)
                {
                    float tx = 26.4f + i * 3.2f;
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_EmergencyStretcher", g, new Vector3(tx, y, 17.8f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_ExamLamp", g, new Vector3(tx, y + 3.92f, 17.8f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WallGasManifold", g, new Vector3(tx, y + 1.48f, 14.32f), 0f, pairRB: true, castShadows: false));
                }
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_CrashCart", g, new Vector3(28.0f, y, 17.6f), 10f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_CrashCart", g, new Vector3(34.2f, y, 17.8f), -25f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PatientMonitorCart", g, new Vector3(31.2f, y, 17.2f), -18f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_OxygenCylinderCart", g, new Vector3(41.2f, y, 21.0f), -90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "PrivacyScreen", g, new Vector3(28.0f, y, 19.6f), 90f, pairRB: true));

                // KD-03 4-Bed Emergency Observation Ward (x=18.3..24.4)
                FurnishMeasuredWard(g, gB, "KD-103 · Lưu cấp cứu", y, Rect.MinMaxRect(18.36f, 14.38f, 24.32f, 27.32f), minPerBed: 15f);
                AddWardWC(g, "KD · WC lưu cấp cứu", new Vector3(21.4f, y, 28.09f), 0f, 2.28f, 2.29f);

                // KD-04 Minor Surgery & Cast Room (x=24.5..35.3, z=27.5..31.7)
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_OutpatientExamSet", "ExamCouch", g, new Vector3(28.5f, y, 29.8f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_ExamLamp", g, new Vector3(28.5f, y + 3.92f, 29.8f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", g, new Vector3(30.4f, y, 29.8f), 15f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", g, new Vector3(35.28f, y + 1.54f, 30.88f), 90f, pairRB: true, castShadows: false));

                // KD-05 Diagnostic X-Ray Machine & Lead Control Screen (x=35.5..42.7, z=14.3..19.1) + Darkroom
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_XRayMachine", g, new Vector3(38.8f, y, 16.6f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_XRayViewer", g, new Vector3(35.58f, y + 1.62f, 15.6f), -90f, pairRB: true, castShadows: false));
                Sign("KD XRay Radiation Sign", "Sign_KD_XRayWarn", new Vector3(35.3f, y + 1.75f, 17.8f), Vector3.left, new Vector2(0.88f, 0.36f), g, metalBacking: true);
                // Wet film darkroom bench (z=26.9..31.7)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_LabBenchSet", g, new Vector3(39.4f, y, 30.8f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(30.0f, y + 3.95f, 22.5f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(39.0f, y + 3.95f, 16.6f), 0f, pairRB: true, castShadows: false));
            }

            // Warm darkroom safelight glow & operational B trauma lights
            Lamp("KD Darkroom Red Safelight B", LightType.Point, new Vector3(39.0f, y + 2.8f, 29.4f), 2.4f, 8f, new Color(0.96f, 0.16f, 0.12f), gB);
            Lamp("KD XRay Room Tubes B", LightType.Point, new Vector3(39.0f, y + 3.4f, 16.6f), 4.2f, 12f, new Color(0.88f, 0.96f, 0.92f), gB);
        }

        // -----------------------------------------------------------------------------------------
        // 5. BLOCK K-E — ADMINISTRATION & 2F HOSPITAL BRIEFING HALL (x=[-40..-26], z=[41..63])
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKE_Interiors(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KE", wingPerm);
            var gB = Group("WingGroup_KE_B", wingRep);

            const float y1 = 0.30f;
            const float y2 = 4.04f;
            // 1F ceiling & 2F floor cleanly split around K-E SW Stairwell cutout x=[-39.7..-37.0], z=[41.4..48.2] (DEC-WORLD-12)!
            Surface("KE-1F Floor", new Vector3(-33.0f, y1 - 0.04f, 52.0f), new Vector3(13.6f, 0.10f, 21.6f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KE-1F Ceiling East", new Vector3(-31.6f, 3.78f, 52.0f), new Vector3(10.8f, 0.08f, 21.6f), "PlasterR", "PlasterB", tile: 2.8f, isStatic: true, parent: g);
            Surface("KE-1F Ceiling NW", new Vector3(-38.4f, 3.78f, 55.5f), new Vector3(2.8f, 0.08f, 14.6f), "PlasterR", "PlasterB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KE-2F Floor East", new Vector3(-31.6f, y2 - 0.04f, 52.0f), new Vector3(10.8f, 0.10f, 21.6f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KE-2F Floor NW", new Vector3(-38.4f, y2 - 0.04f, 55.5f), new Vector3(2.8f, 0.10f, 14.6f), "FloorR", "FloorB", tile: 2.4f, isStatic: true, parent: g);
            Surface("KE-2F Ceiling", new Vector3(-33.0f, 7.76f, 52.0f), new Vector3(13.6f, 0.08f, 21.6f), "PlasterR", "PlasterB", tile: 2.8f, isStatic: true, parent: g);

            // Real interior staircase connecting K-E 1F <-> 2F inside SW stairwell core (x=[-39.7..-37.0], z=[41.4..48.2])!
            Flight(g, "KE-Stair-1Fto2F", new Vector3(-38.35f, y1, 41.8f), new Vector3(-38.35f, y2, 47.55f), 2.1f);
            if (art)
            {
                for (float bz = 42.4f; bz <= 46.8f; bz += 2.0f)
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(-37.02f, y2, bz), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairBalustrade", g, new Vector3(-38.35f, y2, 41.44f), 0f, pairRB: true, castShadows: false));
            }

            // F-03: Enclosed SW Stairwell Core (x=[-39.7..-37.0], z=[41.3..48.2]) cleanly separating KE-Stair-1Fto2F from KHTH KE-102!
            AddInteriorPartition(g, "KE-1F StairCore E", y1, 3.55f, false, -37.0f, 41.3f, 48.2f, doorCenter: 42.15f, doorWidth: 1.24f, doorHeight: 2.30f);
            if (art)
            {
                AddInfrastructureDoorFrame(Group("KE-1F Stair Door Frame", g, new Vector3(-37.0f, y1, 42.15f)), 1.24f, 2.30f, 0.16f);
                Lamp("KE-1F Stairwell Bulkhead", LightType.Point, new Vector3(-38.35f, y1 + 2.85f, 44.5f), 2.8f, 9.5f, new Color(0.95f, 0.88f, 0.72f), g);
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_BulkheadLamp", g, new Vector3(-37.16f, y1 + 2.65f, 45.2f), 90f, pairRB: false, castShadows: false));
            }

            // 1F Office Partitions (KHTH, Accounting, Personnel, Central Archive)
            AddInteriorPartition(g, "KE-1F Corr W", y1, 3.55f, false, -34.5f, 41.3f, 62.7f, doorCenter: 52.0f, doorWidth: 1.4f);
            AddInteriorPartition(g, "KE-1F Corr E", y1, 3.55f, false, -31.5f, 41.3f, 62.7f, doorCenter: 52.0f, doorWidth: 1.4f);
            foreach (float cz in new[] { 48.2f, 55.4f })
            {
                AddInteriorPartition(g, $"KE-1F DivW {cz}", y1, 3.55f, true, cz, -39.7f, -34.5f);
                AddInteriorPartition(g, $"KE-1F DivE {cz}", y1, 3.55f, true, cz, -31.5f, -26.3f);
            }
            // 2F Briefing Hall north partition (z=57.5) separating Hall from 2 Deputy Offices
            AddInteriorPartition(g, "KE-2F Hall N", y2, 3.65f, true, 57.5f, -39.7f, -26.3f, doorCenter: -33.0f, doorWidth: 1.8f);
            AddInteriorPartition(g, "KE-2F Offices Mid", y2, 3.65f, false, -33.0f, 57.5f, 62.7f);
            // Briefing Hall raised timber stage (z=53.5..57.3)
            Box("KE-2F Stage Platform", new Vector3(-33.0f, y2 + 0.18f, 55.4f), new Vector3(10.6f, 0.36f, 3.6f), Mat("WoodDoorR"), g, isStatic: true);

            if (art)
            {
                // 1F Admin Offices (desks, safe, glass bookcases, archive racks — strictly clear of SW stairwell x=[-39.7..-37.0], z=[41.4..48.2]!)
                foreach (float oz in new[] { 44.8f, 51.8f })
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-28.8f, y1, oz), -90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-28.0f, y1, oz), 90f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "FilingCabinet", g, new Vector3(-26.8f, y1, oz + 1.6f), 90f, pairRB: true));
                    if (oz > 49.0f)
                    {
                        staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-37.2f, y1, oz), 90f, pairRB: true, castShadows: false));
                        staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", g, new Vector3(-39.2f, y1, oz - 1.4f), -90f, pairRB: true));
                    }
                }
                // F-03: Properly furnished KHTH office (KE-102, clear east of SW stairwell enclosure x=[-36.9..-34.6], z=[41.3..48.2]!)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-35.65f, y1, 45.2f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-36.28f, y1, 45.2f), -90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "FilingCabinet", g, new Vector3(-35.35f, y1, 47.45f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", g, new Vector3(-36.45f, y1, 47.45f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-35.75f, y1 + 3.45f, 44.8f), 0f, pairRB: true, castShadows: false));
                // K-E 1F central corridor waiting benches & fluorescent lighting
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g, new Vector3(-33.85f, y1, 45.6f), -90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_WaitingBench", g, new Vector3(-33.85f, y1, 56.8f), -90f, pairRB: true, castShadows: false));
                foreach (float fz in new[] { 45.0f, 52.0f, 59.0f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-33.0f, y1 + 3.45f, fz), 0f, pairRB: true, castShadows: false));

                // Accounting Steel Safe + Central Medical Records Archive rows
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "SteelSafe", g, new Vector3(-38.8f, y1, 53.8f), -90f, pairRB: true));
                for (int r = 0; r < 3; r++)
                {
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", g, new Vector3(-38.5f + r * 1.6f, y1, 59.0f), 0f, pairRB: true, castShadows: false));
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", g, new Vector3(-30.5f + r * 1.6f, y1, 59.0f), 0f, pairRB: true, castShadows: false));
                }

                // 2F Hospital Morning Briefing Hall (Hội trường Giao ban: Podium + Curtain Banner + 5 Rows cleanly clear of SW stairwell!)
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_BriefingPodium", "Podium", g, new Vector3(-30.6f, y2 + 0.36f, 54.4f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_BriefingPodium", "BannerFrame", g, new Vector3(-33.0f, y2 + 0.36f, 57.24f), 0f, pairRB: true));
                Sign("KE Briefing Hall Sign", "Sign_KE_BriefingHall", new Vector3(-33.0f, y2 + 3.24f, 57.05f), Vector3.back, new Vector2(3.6f, 0.68f), g, metalBacking: true);
                for (int row = 0; row < 5; row++)
                {
                    float rz = 43.4f + row * 1.95f;
                    float[] cols = row < 3 ? new[] { -34.6f, -31.4f, -28.2f } : new[] { -36.8f, -33.0f, -29.2f };
                    foreach (float bx in cols)
                        staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_BriefingPodium", "MeetingRowBench", g, new Vector3(bx, y2, rz), 180f, pairRB: true));
                }
                // F-06: Two fully furnished Deputy Director Executive Offices (matching LOC08 polish!)
                // East Deputy Office (x=[-32.9..-26.3], z=[57.6..62.7])
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-29.5f, y2, 60.2f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-29.5f, y2, 60.9f), 180f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", g, new Vector3(-29.5f, y2, 62.35f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "FilingCabinet", g, new Vector3(-26.85f, y2, 62.05f), 90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "SteelSafe", g, new Vector3(-26.85f, y2, 58.35f), 90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GuestSofaSet", g, new Vector3(-31.3f, y2, 58.65f), 180f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-29.5f, y2 + 3.56f, 60.2f), 90f, pairRB: true, castShadows: false));
                // West Deputy Office (x=[-39.7..-33.1], z=[57.6..62.7])
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GuestSofaSet", g, new Vector3(-36.5f, y2, 59.1f), 180f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", g, new Vector3(-36.5f, y2, 61.1f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", g, new Vector3(-36.5f, y2, 61.8f), 180f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", g, new Vector3(-39.15f, y2, 60.4f), -90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "FilingCabinet", g, new Vector3(-33.65f, y2, 62.1f), 90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-36.5f, y2 + 3.56f, 60.2f), 90f, pairRB: true, castShadows: false));
                foreach (float fz in new[] { 45.0f, 51.0f, 55.5f })
                    staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", g, new Vector3(-33.0f, y2 + 3.56f, fz), 90f, pairRB: true, castShadows: false));
            }

            Lamp("KE-1F Offices Tubes B", LightType.Point, new Vector3(-33.0f, y1 + 3.1f, 50.0f), 4.0f, 16f, new Color(0.86f, 0.95f, 0.86f), gB);
            Lamp("KE-1F KHTH Room Tube B", LightType.Point, new Vector3(-35.75f, y1 + 3.05f, 44.8f), 3.2f, 10f, new Color(0.90f, 0.96f, 0.90f), gB);
            Lamp("KE-2F Briefing Hall B", LightType.Point, new Vector3(-33.0f, y2 + 3.2f, 50.5f), 5.2f, 18f, new Color(0.92f, 0.96f, 0.88f), gB);
            Lamp("KE-2F Deputy East B", LightType.Point, new Vector3(-29.5f, y2 + 3.1f, 60.2f), 3.6f, 12f, new Color(0.95f, 0.94f, 0.86f), gB);
            Lamp("KE-2F Deputy West B", LightType.Point, new Vector3(-36.5f, y2 + 3.1f, 60.2f), 3.6f, 12f, new Color(0.95f, 0.94f, 0.86f), gB);
        }

        // -----------------------------------------------------------------------------------------
        // 6. BLOCK K-F — LOGISTICS, BOILER, GENERATOR, LAUNDRY, KITCHEN & PUMP ROOM (x=[-14..10], z=[59..73])
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_BlockKF_Interiors(Transform wingPerm, Transform wingReal, Transform wingRep)
        {
            var g = Group("WingGroup_KF", wingPerm);
            var gB = Group("WingGroup_KF_B", wingRep);

            const float y = 0.16f;
            // Real concrete plant floor + ceramic kitchen floor (replaces hollow/solid K-F cube!)
            Surface("KF Plant Floor", new Vector3(-5.0f, y - 0.04f, 66.0f), new Vector3(17.4f, 0.10f, 13.4f), "B1ConcretePitR", "B1ConcretePitB", tile: 2.2f, isStatic: true, parent: g);
            Surface("KF Kitchen Tile Floor", new Vector3(4.5f, y - 0.04f, 66.0f), new Vector3(10.6f, 0.10f, 13.4f), "LabCeramicTileR", "LabCeramicTileB", tile: 2.0f, isStatic: true, parent: g);
            Surface("KF Ceiling", new Vector3(-2.0f, 3.90f, 66.0f), new Vector3(23.6f, 0.08f, 13.6f), "PlasterR", "PlasterB", tile: 3.0f, isStatic: true, parent: g);

            // 3 Internal Concrete Firewalls separating Boiler/Generator | Laundry | Kitchen | Supply Store
            AddInteriorPartition(g, "KF Wall Boiler-Laundry", y, 3.85f, false, -7.2f, 59.3f, 72.7f, doorCenter: 62.0f, doorWidth: 1.6f);
            AddInteriorPartition(g, "KF Wall Laundry-Kitchen", y, 3.85f, false, -0.8f, 59.3f, 72.7f, doorCenter: 62.0f, doorWidth: 1.6f);
            AddInteriorPartition(g, "KF Wall Kitchen-Store", y, 3.85f, false, 5.2f, 59.3f, 72.7f, doorCenter: 66.0f, doorWidth: 1.8f);

            if (art)
            {
                // Bay 1: Coal/Oil Steam Boiler + 150kVA Backup Diesel Generator + Overhead Pipe Rack
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "SteamBoiler", g, new Vector3(-11.2f, y, 68.5f), 90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "BackupGenerator", g, new Vector3(-10.8f, y, 62.8f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_B1PipeRack", g, new Vector3(-10.5f, y + 3.65f, 66.0f), 0f, pairRB: true, castShadows: false));

                // Bay 2: Hospital Laundry & Autoclave Sterilization (yaw 180 faces 12-bolt porthole doors & control panels into room!)
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "IndustrialWasher", g, new Vector3(-5.2f, y, 69.2f), 180f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "IndustrialWasher", g, new Vector3(-3.0f, y, 69.2f), 180f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_LinenBin", g, new Vector3(-4.2f, y, 64.5f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_LinenBin", g, new Vector3(-3.2f, y, 64.5f), 15f, pairRB: true, castShadows: false));

                // Bay 3: Central Patient Kitchen (2 stainless steam kettles + prep counters)
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "KitchenSteamKettle", g, new Vector3(1.8f, y, 68.8f), 0f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_LogisticsMachinery", "KitchenSteamKettle", g, new Vector3(2.2f, y, 63.4f), 180f, pairRB: true));

                // Bay 4: Medical Supply Store & Water Tower Booster Pump Skid
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_BoosterPumpSkid", g, new Vector3(7.4f, y, 70.0f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", g, new Vector3(7.4f, y, 62.5f), 90f, pairRB: true, castShadows: false));
            }
            Lamp("KF Logistics Plant B", LightType.Point, new Vector3(-2.0f, y + 3.2f, 66.0f), 4.2f, 18f, new Color(0.92f, 0.88f, 0.72f), gB);
        }

        // -----------------------------------------------------------------------------------------
        // 7. 5 OUTDOOR COURTYARD UTILITY STATIONS (UT-01..UT-05) & SITE MICRO-INFRASTRUCTURE
        // -----------------------------------------------------------------------------------------
        private void BuildCampusV2_CourtyardUtilities(Transform extPerm, Transform extReal, Transform extRep)
        {
            var g = Group("Campus V2 · Utility Stations & Micro-Infrastructure", extPerm);
            if (!art) return;

            // UT-01: Central Medical Oxygen Manifold Shed (East Utility Apron, north of K-D z=32, west of Rear Court!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_OxygenManifoldShed", g, new Vector3(31.2f, 0f, 35.8f), 180f, pairRB: true, castShadows: false));
            Sign("UT01 Oxygen Sign", "Sign_KF_OxygenWarn", new Vector3(31.2f, 2.38f, 34.48f), Vector3.back, new Vector2(1.95f, 0.56f), g, metalBacking: true);

            // UT-02: 250kVA Electrical Transformer Substation (NW Service Yard, west of 17.5m Water Tower!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TransformerStation", g, new Vector3(-25.8f, 0f, 68.5f), 0f, pairRB: true, castShadows: false));
            Sign("UT02 Transformer Sign", "Sign_KF_Transformer", new Vector3(-25.8f, 1.85f, 66.95f), Vector3.back, new Vector2(1.85f, 0.56f), g, metalBacking: true);

            // UT-03: Medical Waste Segregation Pad (North of K-F, West of Service Gate G4!)
            Surface("UT03 Waste Pad", new Vector3(2.8f, 0.04f, 76.2f), new Vector3(5.2f, 0.14f, 3.4f), "ConcretePavingR", "ConcretePavingB", tile: 1.5f, isStatic: true, parent: g);
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "MedicalWasteBinSet", g, new Vector3(1.6f, 0.11f, 76.2f), 0f, pairRB: true));
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "MedicalWasteBinSet", g, new Vector3(3.9f, 0.11f, 76.2f), 0f, pairRB: true));
            Sign("UT03 Waste Sign", "Sign_KF_Waste", new Vector3(2.8f, 1.55f, 77.7f), Vector3.back, new Vector2(1.75f, 0.52f), g, metalBacking: true);

            // UT-04: Courtyard Hot-Water & Patient-Family Canteen Kiosk ('Quầy Nước sôi – Căng-tin', West Outpatient Plaza!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardCanteenKiosk", g, new Vector3(-13.8f, 0f, -24.2f), 0f, pairRB: true, castShadows: false));
            Sign("UT04 Canteen Sign", "Sign_CourtyardCanteen", new Vector3(-13.8f, 2.66f, -25.84f), Vector3.back, new Vector2(2.65f, 0.56f), g, metalBacking: true);
            Lamp("UT04 Canteen Warm Bulb B", LightType.Point, new Vector3(-13.8f, 2.48f, -24.5f), 3.4f, 11f, new Color(0.98f, 0.84f, 0.56f), extRep);

            // UT-05: Hospital Flagpole Plinth, Courtyard Public Bulletin Vitrine, Fire Hydrants, Waste Bins, Bike Racks & Downspouts!
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "FlagpolePlinth", g, new Vector3(-12.6f, 0f, -14.8f), 0f, pairRB: true));
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "BulletinVitrine", g, new Vector3(-10.4f, 0f, -11.4f), 15f, pairRB: true));
            Sign("Hospital Public Bulletin", "Sign_HospitalBulletin", new Vector3(-10.42f, 1.56f, -11.46f),
                Quaternion.Euler(0f, 15f, 0f) * Vector3.back, new Vector2(1.68f, 0.98f), g, metalBacking: false);

            // 4 Red Twin-Outlet Fire Hydrants along primary campus fire ring roads
            foreach (var hp in new[] { new Vector3(17.2f, 0f, -16.8f), new Vector3(-19.8f, 0f, -23.5f), new Vector3(45.2f, 0f, 5.2f), new Vector3(9.4f, 0f, 57.5f) })
                staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "FireHydrant", g, hp, 0f, pairRB: true));

            // Courtyard waste bin clusters & motorbike/bicycle wheel racks under K-B Parking Sheds
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "MedicalWasteBinSet", g, new Vector3(-20.4f, 0f, -8.5f), -90f, pairRB: true));
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "MedicalWasteBinSet", g, new Vector3(42.2f, 0f, 12.2f), 0f, pairRB: true));
            staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "BikeRack", g, new Vector3(-36.2f, 0.08f, -16.8f), 90f, pairRB: true));

            // Galvanized Rainwater Downspouts along K-A & K-B exterior pilasters
            foreach (var (dp, dyaw) in new[]
            {
                (new Vector3(-14.92f, 0f, -7.85f), 0f), (new Vector3(-14.92f, 4f, -7.85f), 0f),
                (new Vector3(17.92f, 0f, -7.85f), 0f),  (new Vector3(17.92f, 4f, -7.85f), 0f),
                (new Vector3(-22.05f, 0f, -7.85f), 0f), (new Vector3(-22.05f, 4f, -7.85f), 0f),
            })
                staticArchitecture.Add(PlaceBlenderPart("CTCC_ENV_CampusSiteDetails", "WallDownspout", g, dp, dyaw, pairRB: true));
        }
    }
}
