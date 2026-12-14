using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-13 (TASK030-Q) · Authentic 2005 Vietnamese District Hospital Identity Overhaul.
        /// Grounds An Sinh Hospital unmistakably in Vietnam circa 17–18/11/2005 (17/10 Ất Dậu) across
        /// all 6 campus blocks and courtyards — replacing Western hospital cliches with culturally
        /// authentic architecture, ward life, clinical desks, MOH signage, slogans, and site craft:
        ///   - Rooftop anti-heat steel-truss corrugated canopies & UHF/VHF fishbone TV antennas
        ///   - Whitewashed lower tree trunks (quét vôi trắng diệt sâu), 500đ/1.000đ bike parking booths,
        ///     courtyard canteen plastic stools, national flag at UT-05 (B), K-C balcony laundry lines
        ///   - 4-post stainless mosquito-net frames & white tulle nets, red-bordered woven sedge mats,
        ///     floral 2L thermoses, 3-tier stainless tiffins, blue/red plastic stools & folding cots (B)
        ///   - 2005 beige 15" CRT PCs, wall-mounted 21" CRT TVs, glass desk mats w/ internal phone list
        ///     & rattan-basket teapots, round stainless doctor stools, mint wood/glass medicine cabinets,
        ///     20L water filter stands, red bloc calendars (18/11/2005), 5-speed ceiling fan regulators,
        ///     and dual-pull-cord wall oscillating fans
        ///   - Crimson-and-gold slogans ("LƯƠNG Y NHƯ TỪ MẪU", "TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH"),
        ///     "12 ĐIỀU Y ĐỨC" (QĐ 2088/BYT-QĐ), 2005 Fee/BHYT Schedule, and Health Education Posters.
        ///
        /// 100% AR03 brand-free, zero spoilers, zero intrusion into Room 101 (LOC03), LOC02 reception
        /// sightlines/Lan/ledger, P.102 sweeps, Light Court open-sky shaft, NavMesh, or Save v7.
        /// </summary>
        private void BuildVN2005HospitalAuthenticity()
        {
            if (!art || !multiScene) return;

            var extPerm = Group("VN2005 · Exterior Architecture & Courtyard Culture", zones["CAMPUS_EXT"].permanent);
            var extRepB = Group("VN2005 · Courtyard Operational Life (B 2005)", zones["CAMPUS_EXT"].report);
            var loc02Perm = Group("VN2005 · LOC02 & P102 Identity", zones["LOC02"].permanent);
            var loc02RepB = Group("VN2005 · P102 Ward Life (B 2005)", zones["LOC02"].report);
            var loc04Perm = Group("VN2005 · LOC04 MEP Identity", zones["LOC04"].permanent);
            var upperPerm = Group("VN2005 · LOC08 & Upper Identity", zones["LOC05"].permanent);
            var wingPerm = Group("VN2005 · Campus Wings Identity", zones["CAMPUS_WINGS"].permanent);
            var wingRepB = Group("VN2005 · Campus Wings Ward & Desk Life (B 2005)", zones["CAMPUS_WINGS"].report);

            BuildVN2005_ExteriorCourtyardAndRoofs(extPerm, extRepB);
            BuildVN2005_BlockKA_GroundAndUpper(loc02Perm, loc02RepB, loc04Perm, upperPerm, wingPerm, wingRepB);
            BuildVN2005_BlockKB_OutpatientCulture(wingPerm, wingRepB);
            BuildVN2005_BlockKC_InpatientWardLife(wingPerm, wingRepB);
            BuildVN2005_BlockKD_And_KE_Culture(wingPerm, wingRepB);
        }

        // =========================================================================================
        // 1. EXTERIOR COURTYARDS, ANTI-HEAT ROOF CANOPIES, WHITEWASHED TREES, BIKES & BALCONY LAUNDRY
        // =========================================================================================
        private void BuildVN2005_ExteriorCourtyardAndRoofs(Transform extPerm, Transform extRepB)
        {
            // A. Anti-heat corrugated steel-truss canopies + fishbone UHF/VHF TV antennas atop K-A flat roofs
            //    Strictly clear of Light Court [5.55..14.25, 8.05..14.15], Lift Penthouse (-9.66, 6.65),
            //    S1 Headhouse (-14.60, 35.70), rooftop tanks (10.5, 4.4) & (-3.5, 34.5), and z=27.5 roof bay!
            PlaceLib("LIB-ARCH-061", extPerm, new Vector3(-9.0f, 11.95f, -1.0f), 0f);
            PlaceLib("LIB-ARCH-061", extPerm, new Vector3(1.5f, 11.95f, -1.0f), 0f);
            PlaceLib("LIB-ARCH-061", extPerm, new Vector3(-8.2f, 11.95f, 18.6f), 0f);
            PlaceLib("LIB-ARCH-061", extPerm, new Vector3(1.5f, 11.95f, 18.6f), 0f);
            PlaceLib("LIB-ARCH-061", extPerm, new Vector3(14.2f, 7.95f, 22.0f), 90f, scale: new Vector3(0.76f, 0.95f, 0.72f));

            // B. Whitewashed lower tree trunks (quét vôi trắng diệt sâu) around all 13 campus shade trees
            //    Scaled cleanly around the bark radius of 1.15–1.45x campus trees so whitewash reads boldly!
            var planterTreeCoords = new[]
            {
                new Vector3(-17.8f, 0.14f, -23.5f), new Vector3(-19.2f, 0.14f, -10.5f),
                new Vector3(22.5f, 0.14f, -24.5f),  new Vector3(36.0f, 0.14f, -24.0f),
                new Vector3(38.0f, 0.14f, -12.0f),  new Vector3(34.5f, 0.14f, 5.5f),
            };
            foreach (var p in planterTreeCoords)
                PlaceLib("LIB-EXT-051", extPerm, p + new Vector3(0f, 0.12f, 0f), p.x * 13f, scale: new Vector3(1.50f, 1.32f, 1.50f));

            var lawnTreeCoords = new[]
            {
                new Vector3(-18.6f, 0f, 15.5f), new Vector3(-18.4f, 0f, 29.0f), new Vector3(-24.0f, 0f, 36.0f),
                new Vector3(-34.0f, 0f, 71.0f), new Vector3(-22.0f, 0f, 74.5f),
                new Vector3(34.0f, 0f, 74.0f),  new Vector3(53.0f, 0f, 68.0f),
            };
            foreach (var p in lawnTreeCoords)
                PlaceLib("LIB-EXT-051", extPerm, p, p.z * 7f, scale: new Vector3(1.65f, 1.35f, 1.65f));

            // C. Iconic 2005 Hospital Bike/Motorbike Parking Ticket Booths (500đ/1.000đ) + classic bicycles
            PlaceLib("LIB-EXT-052", extPerm, new Vector3(-33.2f, 0.08f, -16.2f), 0f);
            GroundShadow(extPerm, "KB ParkingBooth", new Vector3(-33.2f, 0.08f, -16.2f), 3.4f, 1.6f);
            PlaceLib("LIB-EXT-052", extPerm, new Vector3(44.2f, 0.0f, 36.2f), 90f);
            GroundShadow(extPerm, "East ParkingBooth", new Vector3(44.2f, 0.0f, 36.2f), 1.6f, 3.4f);

            // D. UT-04 Courtyard Hot-Water & Canteen Kiosk (-13.8, 0, -24.2) — VN plastic stools & 20L water filter in B
            PlaceLib("LIB-WARD-025", extRepB, new Vector3(-12.2f, 0f, -26.2f), 18f, pairRBOverride: false);
            PlaceLib("LIB-WARD-025", extRepB, new Vector3(-15.2f, 0f, -26.1f), -42f, pairRBOverride: false);
            PlaceLib("LIB-HYGN-020", extRepB, new Vector3(-11.6f, 0f, -24.5f), -90f, pairRBOverride: false);

            // E. K-C 1F/2F/3F South Balconies — hanging striped patient laundry, towels & plastic washbasins (Layer B)
            var kcBalconyLines = new (float x, float y)[]
            {
                (25.1f, 0.30f), (36.3f, 0.30f),
                (25.1f, 4.04f), (30.7f, 4.04f), (41.9f, 4.04f),
                (30.7f, 8.04f), (41.9f, 8.04f),
            };
            foreach (var (bx, by) in kcBalconyLines)
                PlaceLib("LIB-WARD-027", extRepB, new Vector3(bx, by, 45.42f), 0f, pairRBOverride: false);

            // F. UT-05 Courtyard Flagpole (-12.6, 0, -14.8) — Hoisted Vietnamese National Flag in Layer B (2005)
            var flagGroup = Group("UT05 · Quốc kỳ Việt Nam (B 2005)", extRepB, new Vector3(-12.60f, 7.62f, -14.80f));
            var cloth = Box("Lá cờ đỏ", new Vector3(0.68f, 0f, 0f), new Vector3(1.32f, 0.88f, 0.018f), Mat("RedPaint"), flagGroup, solid: false, isStatic: false);
            cloth.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Crisp double-sided 5-point golden star mesh centered on both faces of the flag
            var starGo = new GameObject("Sao vàng năm cánh");
            starGo.transform.SetParent(flagGroup, false);
            starGo.transform.localPosition = new Vector3(0.68f, 0f, 0f);
            var starMesh = new Mesh { name = "VNFlagStar5" };
            var verts = new List<Vector3>();
            var tris = new List<int>();
            foreach (float zOff in new[] { -0.012f, 0.012f })
            {
                int baseIdx = verts.Count;
                verts.Add(new Vector3(0f, 0f, zOff));
                for (int k = 0; k < 10; k++)
                {
                    float ang = Mathf.Deg2Rad * (90f + k * 36f);
                    float rad = (k % 2 == 0) ? 0.23f : 0.088f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, Mathf.Sin(ang) * rad, zOff));
                }
                for (int k = 0; k < 10; k++)
                {
                    int a = baseIdx + 1 + k;
                    int b = baseIdx + 1 + ((k + 1) % 10);
                    if (zOff < 0f) { tris.Add(baseIdx); tris.Add(b); tris.Add(a); }
                    else { tris.Add(baseIdx); tris.Add(a); tris.Add(b); }
                }
            }
            starMesh.SetVertices(verts);
            starMesh.SetTriangles(tris, 0);
            starMesh.RecalculateNormals();
            starGo.AddComponent<MeshFilter>().sharedMesh = starMesh;
            var starMr = starGo.AddComponent<MeshRenderer>();
            starMr.sharedMaterial = Mat("HazardYellow");
            starMr.shadowCastingMode = ShadowCastingMode.Off;
            UnityEditor.AssetDatabase.AddObjectToAsset(starMesh, GeometryFile);
        }

        // =========================================================================================
        // 2. BLOCK K-A (LOC02, P.102, KA-102W, KA-107N, LOC04, 2F WARDS & NURSE STATION, 3F & LOC08)
        //    ZERO modifications inside Room 101 (LOC03) or LOC02 reception glass/Lan/ledger!
        // =========================================================================================
        private void BuildVN2005_BlockKA_GroundAndUpper(
            Transform loc02Perm, Transform loc02RepB, Transform loc04Perm,
            Transform upperPerm, Transform wingPerm, Transform wingRepB)
        {
            // --- 1F LOC02 Reception Lobby (strictly on 100% solid masonry walls — zero HALL portal overlap!) ---
            PlaceLib("LIB-MEP-048", loc02Perm, new Vector3(1.48f, 1.66f, -0.06f), 0f);    // 12 Điều Y Đức on solid NW pier x=[0.85..2.45]
            PlaceLib("LIB-MEP-045", loc02Perm, new Vector3(2.24f, 1.56f, -0.06f), 0f);    // Red Bloc Calendar 18/11/2005 on solid NW pier
            PlaceLib("LIB-MEP-044", loc02Perm, new Vector3(-0.96f, 1.38f, -5.65f), -90f); // 5-speed fan regulator on West pier
            PlaceLib("LIB-HYGN-020", loc02Perm, new Vector3(-0.52f, 0f, -6.25f), -90f);   // 20L water filter clear of benches
            GroundShadow(loc02Perm, "LOC02 WaterFilter20L", new Vector3(-0.52f, 0f, -6.25f), 0.48f, 0.48f);

            // --- 1F Ward P.102 (non-solid Layer-B VN2005 ward life — 100% clear of 1.20m/2.80m sweeps!) ---
            // Mosquito-net frames & tied-back white tulle canopies on fitted beds 0, 1, 3, 4
            PlaceLib("LIB-WARD-022", loc02RepB, new Vector3(10.47f, 0f, -6.67f), -90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-022", loc02RepB, new Vector3(10.47f, 0f, -4.86f), -90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-022", loc02RepB, new Vector3(16.38f, 0f, -6.37f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-022", loc02RepB, new Vector3(16.38f, 0f, -3.69f), 90f, pairRBOverride: false);
            // Red-bordered woven sedge mats & striped pillows on beds 2 & 4 (no AddWardTextiles overlap!)
            PlaceLib("LIB-WARD-023", loc02RepB, new Vector3(10.47f, 0.722f, -3.05f), -90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-023", loc02RepB, new Vector3(16.38f, 0.722f, -3.69f), 90f, pairRBOverride: false);
            // Floral 2L thermos, 3-tier stainless tiffin & orange/milk care basket on Bed 4 cabinet (no Overbed duplicate!)
            PlaceLib("LIB-WARD-024", loc02RepB, new Vector3(17.06f, 0.785f, -4.22f), 90f, pairRBOverride: false);
            // Stacked blue/red VN plastic stools & folded caregiver cot outside center aisle [x:12.15..14.95]
            PlaceLib("LIB-WARD-025", loc02RepB, new Vector3(11.35f, 0f, -5.68f), 18f, pairRBOverride: false);
            PlaceLib("LIB-WARD-025", loc02RepB, new Vector3(15.52f, 0f, -2.05f), -32f, pairRBOverride: false);
            PlaceLib("LIB-WARD-026", loc02RepB, new Vector3(16.92f, 0f, 1.05f), 0f, pairRBOverride: false);
            PlaceLib("LIB-MEP-044", loc02Perm, new Vector3(12.25f, 1.38f, 1.46f), 0f);

            // --- 1F LOC04 Emergency Threshold ---
            PlaceLib("LIB-MEP-044", loc04Perm, new Vector3(8.94f, 1.38f, 19.20f), 90f);

            // --- 1F K-A Clinical Support (KA-102W Injection, KA-106E Clean Store, KA-107N Duty, KA-108W Supply) ---
            PlaceLib("LIB-CLIN-035", wingPerm, new Vector3(-13.32f, 0f, -1.85f), 0f);
            PlaceLib("LIB-MEP-050", wingPerm, new Vector3(-7.20f, 1.58f, -7.76f), 180f);
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-11.12f, 1.56f, -2.95f), 90f);
            PlaceLib("LIB-ADMN-034", wingRepB, new Vector3(15.25f, 0.882f, 12.65f), -90f, pairRBOverride: false); // KA-106E desk
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-2.15f, 0.882f, 41.80f), 90f);                         // KA-108W Supply CRT PC
            PlaceLib("LIB-CLIN-036", wingPerm, new Vector3(1.65f, 0f, 23.60f), 90f);                              // KA-107N Duty Med Cabinet
            PlaceLib("LIB-WARD-024", wingRepB, new Vector3(-1.82f, 0.882f, 29.10f), 0f, pairRBOverride: false);   // KA-107N Rest Thermos
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-1.60f, 1.62f, 27.00f), 0f);
            PlaceLib("LIB-MEP-044", wingPerm, new Vector3(2.26f, 1.38f, 26.10f), 90f);

            // --- 2F K-A Nurse Station & Waiting Lounge (y = 4.0f, 100% solid masonry piers & walls!) ---
            const float y2 = WardLevel;
            PlaceLib("LIB-MEP-046", wingPerm, new Vector3(8.90f, y2 + 3.08f, 7.82f), 0f);      // "LƯƠNG Y NHƯ TỪ MẪU" on solid lintel above Light Court windows
            PlaceLib("LIB-MEP-048", wingPerm, new Vector3(8.60f, y2 + 1.66f, 0.56f), 180f);    // 12 Điều Y Đức on 100% solid South Lounge wall facing benches
            PlaceLib("LIB-ADMN-033", wingPerm, new Vector3(9.75f, y2 + 2.28f, 7.80f), 0f);     // Wall 21" CRT TV centered on solid center pier between windows
            PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(11.35f, y2, 6.25f), 90f);           // 20L Water Filter
            PlaceLib("LIB-CLIN-036", wingPerm, new Vector3(5.40f, y2, 4.45f), 90f);            // VN Glazed Med Cabinet
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-2.06f, y2 + 1.56f, 1.35f), -90f);   // Red Bloc Calendar
            PlaceLib("LIB-ADMN-034", wingRepB, new Vector3(1.05f, y2 + 0.882f, 41.60f), 90f, pairRBOverride: false); // 2F Nurse On-Call desk
            PlaceLib("LIB-CLIN-035", wingPerm, new Vector3(-4.55f, y2, 10.65f), 0f);           // 2F Procedure doctor stool

            // --- 2F K-A South Measured Wards P.201–P.203 (y = 4.03f, FurnishMeasuredWard) ---
            float[] p2Edges = { -0.90f, 5.40f, 11.60f, 17.60f };
            for (int i = 0; i < 3; i++)
            {
                float x0 = p2Edges[i], x1 = p2Edges[i + 1], cx = (x0 + x1) * 0.5f;
                const float wy = 4.03f;
                float xW = x0 + 1.21f, xE = x1 - 1.21f;
                // 3 Mosquito-net frames + 3 Sedge mats (strictly skipping (side=0,row=0) AddWardTextiles!)
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xW, wy, -6.50f), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, wy, -6.50f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, wy, -3.84f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xW, wy + 0.722f, -3.84f), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xE, wy + 0.722f, -6.50f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xE, wy + 0.722f, -3.84f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-024", wingRepB, new Vector3(x1 - 0.39f, wy + 0.785f, -5.72f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-025", wingRepB, new Vector3(x0 + 1.62f, wy, -5.18f), 24f, pairRBOverride: false);
                PlaceLib("LIB-WARD-026", wingRepB, new Vector3(cx - 0.85f, wy, -7.22f), 180f, pairRBOverride: false);
                PlaceLib("LIB-MEP-044", wingPerm, new Vector3(cx - 0.72f, wy + 1.38f, -2.72f), 0f);
            }

            // --- 2F K-A Measured Wards P.205, P.206, P.207 (y = 4.0f, AddMeasuredFourBedWardRoom) ---
            var p2NorthWards = new (float x0, float x1, float z0, float z1)[]
            {
                (10.08f, 17.70f, 14.28f, 22.90f), // P.205
                (10.08f, 17.70f, 23.04f, 31.80f), // P.207
                (-10.70f, -2.24f, 14.28f, 22.90f), // P.206
            };
            foreach (var (x0, x1, z0, z1) in p2NorthWards)
            {
                float cx = (x0 + x1) * 0.5f;
                float zA = z0 + 1.55f, zB = z1 - 1.55f;
                float xW = x0 + 1.22f, xE = x1 - 1.22f;
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xW, y2, zA), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xW, y2, zB), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, y2, zA), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, y2, zB), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xW, y2 + 0.722f, zB), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xE, y2 + 0.722f, zB), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-024", wingRepB, new Vector3(x1 - 0.44f, y2 + 0.785f, zB - 0.78f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-025", wingRepB, new Vector3(cx - 0.85f, y2, zA + 0.35f), 18f, pairRBOverride: false);
                PlaceLib("LIB-WARD-026", wingRepB, new Vector3(cx + 0.85f, y2, z1 - 0.42f), 0f, pairRBOverride: false);
                PlaceLib("LIB-MEP-044", wingPerm, new Vector3(cx - 0.42f, y2 + 1.38f, z0 + 0.11f), 180f);
            }

            // --- 3F K-A Briefing Hall (KA-301), Chief Office, On-Call Dorm (KA-303) & LOC08 Director ---
            const float y3 = ArchiveLevel;
            PlaceLib("LIB-MEP-046", wingPerm, new Vector3(-4.90f, y3 + 2.86f, 7.72f), 0f);       // "LƯƠNG Y NHƯ TỪ MẪU" above viewboxes
            PlaceLib("LIB-ADMN-035", wingPerm, new Vector3(2.05f, y3 + 0.46f, -1.65f), 0f);      // Chief Office coffee table tea set
            PlaceLib("LIB-ADMN-033", wingPerm, new Vector3(-14.74f, y3 + 2.38f, 19.20f), -90f);  // KA-303 Dorm Wall 21" CRT TV
            PlaceLib("LIB-WARD-024", wingRepB, new Vector3(-6.45f, y3 + 0.882f, 19.90f), 90f, pairRBOverride: false);
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-5.08f, y3 + 1.56f, 19.20f), 90f);
            // LOC08 Director Office (strictly clear of AN06 / binder / desk blotter at x=6.73..6.81!)
            PlaceLib("LIB-ADMN-035", upperPerm, new Vector3(5.60f, 8.45f, 30.25f), 180f);        // Executive guest tea set
            PlaceLib("LIB-MEP-045", upperPerm, new Vector3(4.40f, 9.65f, 35.38f), 0f);           // Red Bloc Calendar 18/11/2005
        }

        // =========================================================================================
        // 3. BLOCK K-B — OUTPATIENT WAITING HALL, CASHIER BHYT, PHARMACY & 6 EXAM CLINICS
        // =========================================================================================
        private void BuildVN2005_BlockKB_OutpatientCulture(Transform wingPerm, Transform wingRepB)
        {
            const float y1 = 0.31f;
            const float y2 = 4.04f;

            // 1F Waiting Hall — Slogans, 12 Ethics, 2005 Fee/BHYT Table, Health Posters, CRT TV, CRT PC & Pharmacy Cabinet
            // 100% mounted on solid masonry walls & piers (zero glazing overlap!)
            PlaceLib("LIB-MEP-046", wingPerm, new Vector3(-25.40f, y1 + 3.06f, 3.88f), 0f);     // "LƯƠNG Y NHƯ TỪ MẪU" high on solid North waiting wall
            PlaceLib("LIB-MEP-048", wingPerm, new Vector3(-22.38f, y1 + 1.62f, -0.35f), 90f);   // 12 Điều Y Đức on solid East masonry pier
            PlaceLib("LIB-MEP-050", wingPerm, new Vector3(-28.48f, y1 + 1.60f, 6.60f), 90f);    // Dengue / Vaccine / No-Smoke Trio on solid Clinic Corridor East wall
            PlaceLib("LIB-MEP-049", wingPerm, new Vector3(-25.10f, y1 + 1.56f, 3.88f), 0f);     // 2005 Fee Schedule & BHYT Board
            PlaceLib("LIB-ADMN-033", wingPerm, new Vector3(-27.80f, y1 + 2.48f, 3.88f), 0f);    // Wall 21" CRT TV overlooking benches
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-34.25f, y1 + 1.62f, 3.88f), 0f);     // Red Bloc Calendar behind Cashier
            PlaceLib("LIB-MEP-044", wingPerm, new Vector3(-22.38f, y1 + 1.38f, 0.55f), 90f);    // Ceiling Fan Regulator Box
            PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(-28.10f, y1, 3.35f), 0f);            // 20L Water Filter Stand
            PlaceLib("LIB-CLIN-036", wingPerm, new Vector3(-22.88f, y1, -3.50f), 90f);          // VN Glazed Medicine Cabinet behind Pharmacy
            // 2005 Beige 15" CRT PC on Cashier/Registration Counter + Glass Desk Mat w/ Rattan Tea & Pink BHYT Booklets
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-32.85f, y1 + 0.96f, 2.20f), 0f);
            PlaceLib("LIB-ADMN-034", wingRepB, new Vector3(-34.15f, y1 + 0.96f, 2.20f), 0f, pairRBOverride: false);
            PlaceLib("LIB-ADMN-034", wingRepB, new Vector3(-25.20f, y1 + 0.96f, -2.55f), 90f, pairRBOverride: false);

            // 1F 6 Outpatient Exam Clinics — Stainless Doctor Stools, VN Glazed Medicine Cabinets, Fan Regulators & Calendars
            var clinicCenters = new[]
            {
                new Vector3(-34.6f, y1, 6.6f), new Vector3(-34.6f, y1, 11.9f), new Vector3(-34.6f, y1, 17.2f),
                new Vector3(-25.4f, y1, 6.6f), new Vector3(-25.4f, y1, 11.9f), new Vector3(-25.4f, y1, 17.2f),
            };
            for (int i = 0; i < clinicCenters.Length; i++)
            {
                var c = clinicCenters[i];
                bool westSide = c.x < -30f;
                float innerWallX = westSide ? -31.70f : -28.30f;
                float innerYaw = westSide ? 90f : -90f;
                PlaceLib("LIB-CLIN-035", wingPerm, c + new Vector3(0.05f, 0f, 0.62f), 0f);
                PlaceLib("LIB-CLIN-036", wingPerm, c + new Vector3(westSide ? -2.45f : 2.45f, 0f, 1.55f), westSide ? -90f : 90f);
                PlaceLib("LIB-MEP-044", wingPerm, new Vector3(innerWallX, y1 + 1.38f, c.z + 0.55f), innerYaw);
                if (i % 2 == 0)
                    PlaceLib("LIB-MEP-045", wingPerm, c + new Vector3(westSide ? 0.95f : -0.95f, 1.56f, 2.52f), 0f);
                // Calibrated Layer-B fluorescent clinic light so exam rooms read crisply in 2005 active shift
                Lamp($"KB-1F Clinic {i + 1} Tube B", LightType.Point, c + new Vector3(0f, 3.05f, 0.25f), 2.8f, 7.2f, new Color(0.90f, 0.96f, 0.91f), wingRepB);
            }

            // 2F K-B Specialist Clinic 5 bare desk -> Glass Desk Mat, Rattan Tea & BHYT Booklets + Stool
            PlaceLib("LIB-ADMN-034", wingRepB, new Vector3(-25.0f, y2 + 0.882f, 21.4f), -90f, pairRBOverride: false);
            PlaceLib("LIB-CLIN-035", wingPerm, new Vector3(-25.85f, y2, 21.4f), 0f);
        }

        // =========================================================================================
        // 4. BLOCK K-C — 3-STORY INPATIENT WARDS (MOSQUITO NETS, SEDGE MATS, THERMOS, STOOLS, FANS)
        // =========================================================================================
        private void BuildVN2005_BlockKC_InpatientWardLife(Transform wingPerm, Transform wingRepB)
        {
            float[] kcFloors = { 0.30f, 4.04f, 8.04f };
            float[] kcX = { 22.30f, 27.92f, 33.54f, 39.16f };

            for (int f = 0; f < kcFloors.Length; f++)
            {
                float fy = kcFloors[f];
                // Floor Nurse Station — Slogan on solid upper lintel; 12 Ethics, Calendar & CRT TV on solid South corridor piers!
                PlaceLib("LIB-MEP-047", wingPerm, new Vector3(35.0f, fy + 2.78f, 67.68f), 0f);   // "TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH"
                PlaceLib("LIB-MEP-048", wingPerm, new Vector3(27.92f, fy + 1.62f, 63.10f), 180f);// 12 Điều Y Đức on solid South masonry pier
                PlaceLib("LIB-CLIN-036", wingPerm, new Vector3(40.65f, fy, 67.15f), 0f);         // VN Glazed Med Cabinet
                PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(29.25f, fy, 67.25f), 0f);         // 20L Water Filter
                PlaceLib("LIB-MEP-045", wingPerm, new Vector3(39.16f, fy + 1.58f, 63.10f), 180f);// Red Bloc Calendar on solid South pier
                if (f == 0)
                    PlaceLib("LIB-ADMN-033", wingPerm, new Vector3(33.54f, fy + 2.42f, 63.10f), 180f); // 1F Ward Hall CRT TV on solid South pier

                for (int w = 0; w < kcX.Length; w++)
                {
                    float x0 = kcX[w], x1 = x0 + 5.62f, cx = (x0 + x1) * 0.5f;
                    // Every K-C ward gets authentic VN 2005 Wall Oscillating Fan + Ceiling Fan Regulator
                    PlaceLib("LIB-MEP-043", wingPerm, new Vector3(x1 - 1.15f, fy + 2.66f, 51.55f), 0f);
                    PlaceLib("LIB-MEP-044", wingPerm, new Vector3(x0 + 1.85f, fy + 1.38f, 51.55f), 0f);

                    // Active 1F & 2F Layer-B wards (8 wards = 32 beds): Mosquito nets, sedge mats, thermoses, stools & cots!
                    if (f == 0 || f == 1)
                    {
                        float xW = x0 + 1.21f, xE = x1 - 1.21f;
                        const float zNear = 47.64f, zFar = 50.41f;
                        PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xW, fy, zNear), -90f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, fy, zNear), 90f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-022", wingRepB, new Vector3(xE, fy, zFar), 90f, pairRBOverride: false);
                        // Sedge mats on WardBed slots (skipping (side=0,row=0) AddWardTextiles!)
                        PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xW, fy + 0.722f, zFar), -90f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-023", wingRepB, new Vector3(xE, fy + 0.722f, zNear), 90f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-024", wingRepB, new Vector3(x1 - 0.39f, fy + 0.785f, 48.42f), 90f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-025", wingRepB, new Vector3(x1 - 1.20f, fy, 49.02f), -25f, pairRBOverride: false);
                        PlaceLib("LIB-WARD-026", wingRepB, new Vector3(cx, fy, 46.92f), 180f, pairRBOverride: false);
                    }
                }
            }
        }

        // =========================================================================================
        // 5. BLOCK K-D (EMERGENCY) & BLOCK K-E (ADMINISTRATION & 2F BRIEFING HALL)
        // =========================================================================================
        private void BuildVN2005_BlockKD_And_KE_Culture(Transform wingPerm, Transform wingRepB)
        {
            // --- K-D Emergency & Observation (y = 0.20f) ---
            const float kdY = 0.20f;
            PlaceLib("LIB-MEP-048", wingPerm, new Vector3(36.85f, kdY + 1.64f, 26.70f), 0f);   // 12 Điều Y Đức at Triage
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(40.15f, kdY + 1.56f, 26.70f), 0f);   // Red Bloc Calendar
            PlaceLib("LIB-MEP-043", wingPerm, new Vector3(38.80f, kdY + 2.72f, 26.70f), 0f);   // Triage Wall Fan
            PlaceLib("LIB-CLIN-035", wingPerm, new Vector3(38.20f, kdY, 24.45f), 0f);          // Triage Doctor Stool
            PlaceLib("LIB-CLIN-035", wingPerm, new Vector3(28.50f, kdY, 28.85f), 0f);          // Minor Surgery Stool
            PlaceLib("LIB-CLIN-036", wingPerm, new Vector3(34.72f, kdY, 28.45f), 90f);         // Minor Surgery VN Med Cabinet
            // KD-103 4-Bed Emergency Observation Ward (Rect 18.36..24.32, 14.38..27.32 -> near=15.56, far=26.16)
            PlaceLib("LIB-WARD-022", wingRepB, new Vector3(23.19f, kdY, 15.56f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-022", wingRepB, new Vector3(23.19f, kdY, 26.16f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-023", wingRepB, new Vector3(23.19f, kdY + 0.722f, 15.56f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-023", wingRepB, new Vector3(23.19f, kdY + 0.722f, 26.16f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-025", wingRepB, new Vector3(21.40f, kdY, 20.85f), 14f, pairRBOverride: false);
            PlaceLib("LIB-MEP-043", wingPerm, new Vector3(24.30f, kdY + 2.72f, 19.60f), 90f);

            // --- K-E 1F Admin Offices (KHTH & Accounting) & 2F Briefing Hall ---
            const float keY1 = 0.30f;
            const float keY2 = 4.04f;
            // Dedicated 2005 Accounting & KHTH Beige 15" CRT Computer Desks (zero overlap with existing desks!)
            PlaceLib("LIB-ADMN-006", wingPerm, new Vector3(-28.8f, keY1, 46.85f), -90f);
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-28.8f, keY1 + 0.882f, 46.85f), -90f);
            PlaceLib("LIB-ADMN-006", wingPerm, new Vector3(-37.2f, keY1, 50.10f), 90f);
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-37.2f, keY1 + 0.882f, 50.10f), 90f);
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-31.42f, keY1 + 1.56f, 45.20f), -90f);
            PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(-33.00f, keY1, 55.00f), 0f);
            // K-E 2F Hospital Morning Briefing Hall & Deputy Director Office
            PlaceLib("LIB-MEP-046", wingPerm, new Vector3(-26.38f, keY2 + 3.06f, 46.20f), 90f);  // "LƯƠNG Y NHƯ TỪ MẪU" on solid upper lintel above windows
            PlaceLib("LIB-MEP-048", wingPerm, new Vector3(-26.38f, keY2 + 1.62f, 51.80f), 90f);  // 12 Điều Y Đức
            PlaceLib("LIB-ADMN-035", wingPerm, new Vector3(-36.50f, keY2 + 0.46f, 60.20f), 0f);  // Deputy Office guest tea set
            PlaceLib("LIB-MEP-045", wingPerm, new Vector3(-32.92f, keY2 + 1.58f, 60.20f), -90f);
        }

        // =========================================================================================
        // 6. AUTOMATED VIETNAMESE 2005 HOSPITAL AUTHENTICITY VERIFIER (WORLD-VN2005-Q01)
        // =========================================================================================
        private void VerifyVN2005HospitalAuthenticity()
        {
            if (!art || !multiScene) return;

            int passed = 0, failed = 0;
            void Check(string id, bool ok, string detail)
            {
                if (ok) passed++;
                else failed++;
                Debug.Log($"CTCC_VN2005_AUTH_ITEM\t{id}\t{(ok ? "PASS" : "FAIL")}\t{detail}");
            }

            int CountPrefix(string libPrefix)
            {
                int n = 0;
                foreach (var slot in zones.Values)
                {
                    foreach (Transform root in new[] { slot.permanent, slot.real, slot.report })
                    {
                        if (root == null) continue;
                        foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                            if (tr.name.StartsWith(libPrefix, StringComparison.Ordinal))
                                n++;
                    }
                }
                return n;
            }

            int slogans = CountPrefix("LIB-MEP-046") + CountPrefix("LIB-MEP-047");
            int ethics = CountPrefix("LIB-MEP-048");
            int feeTable = CountPrefix("LIB-MEP-049");
            int posters = CountPrefix("LIB-MEP-050");
            int mosquitoNets = CountPrefix("LIB-WARD-022");
            int sedgeMats = CountPrefix("LIB-WARD-023");
            int thermosSets = CountPrefix("LIB-WARD-024");
            int plasticStools = CountPrefix("LIB-WARD-025");
            int foldingCots = CountPrefix("LIB-WARD-026");
            int laundryLines = CountPrefix("LIB-WARD-027");
            int wallFans = CountPrefix("LIB-MEP-043");
            int fanRegs = CountPrefix("LIB-MEP-044");
            int calendars = CountPrefix("LIB-MEP-045");
            int crtPcs = CountPrefix("LIB-ADMN-032");
            int crtTvs = CountPrefix("LIB-ADMN-033");
            int glassDesks = CountPrefix("LIB-ADMN-034");
            int teaSets = CountPrefix("LIB-ADMN-035");
            int docStools = CountPrefix("LIB-CLIN-035");
            int vnMedCabs = CountPrefix("LIB-CLIN-036");
            int water20L = CountPrefix("LIB-HYGN-020");
            int whitewashTrees = CountPrefix("LIB-EXT-051");
            int parkingBooths = CountPrefix("LIB-EXT-052");
            int antiHeatRoofs = CountPrefix("LIB-ARCH-061");

            Check("VN2005_SLOGANS_AND_ETHICS", slogans >= 6 && ethics >= 6 && feeTable >= 1 && posters >= 2,
                $"slogans={slogans}, ethics12={ethics}, feeTable2005={feeTable}, healthPosters={posters}");
            Check("VN2005_WARD_MOSQUITO_AND_SEDGE", mosquitoNets >= 40 && sedgeMats >= 30,
                $"mosquitoNets={mosquitoNets}, sedgeMats={sedgeMats}");
            Check("VN2005_PATIENT_CARE_LIFE", thermosSets >= 14 && plasticStools >= 16 && foldingCots >= 14 && laundryLines >= 6,
                $"thermosTiffin={thermosSets}, plasticStools={plasticStools}, foldingCots={foldingCots}, balconyLaundry={laundryLines}");
            Check("VN2005_FANS_AND_REGULATORS", wallFans >= 24 && fanRegs >= 24,
                $"wallOscFansVN={wallFans}, ceilingFanRegulators={fanRegs}");
            Check("VN2005_CRT_TECH_AND_DESKS", crtPcs >= 4 && crtTvs >= 4 && glassDesks >= 5 && teaSets >= 3 && calendars >= 10,
                $"crtPCs={crtPcs}, crtTVs={crtTvs}, glassDeskMats={glassDesks}, teaSets={teaSets}, blocCalendars={calendars}");
            Check("VN2005_CLINIC_AND_WATER_CULTURE", docStools >= 10 && vnMedCabs >= 12 && water20L >= 6,
                $"stainlessStools={docStools}, vnMedCabinets={vnMedCabs}, waterFilter20L={water20L}");
            Check("VN2005_COURTYARD_AND_ANTIHEAT_ROOFS", whitewashTrees == 13 && parkingBooths >= 2 && antiHeatRoofs >= 5,
                $"whitewashedTrees={whitewashTrees}/13, parkingBooths={parkingBooths}, antiHeatRoofs={antiHeatRoofs}");

            // 8. Canon Lock Guard: ZERO VN2005 props injected inside Room 101 (LOC03 zone)
            int loc03Leak = 0;
            if (zones.TryGetValue("LOC03", out var z03))
            {
                foreach (Transform r in new[] { z03.permanent, z03.real, z03.report })
                {
                    if (r == null) continue;
                    foreach (var tr in r.GetComponentsInChildren<Transform>(true))
                        if (tr.name.StartsWith("VN2005", StringComparison.Ordinal) ||
                            tr.name.StartsWith("LIB-WARD-022", StringComparison.Ordinal) ||
                            tr.name.StartsWith("LIB-MEP-046", StringComparison.Ordinal))
                            loc03Leak++;
                }
            }
            Check("VN2005_CANON_ROOM101_PURITY", loc03Leak == 0,
                loc03Leak == 0 ? "0 VN2005 props in LOC03 Room 101 (DEC-V361-CH01-01 preserved)" : $"leak={loc03Leak}");

            Debug.Log($"CTCC_VN2005_AUTH_SUMMARY\tpassed={passed}\tfailed={failed}\ttotal={passed + failed}\tstatus={(failed == 0 ? "PASS" : "FAIL")}");
            if (failed > 0)
                throw new InvalidOperationException($"VerifyVN2005HospitalAuthenticity failed ({failed}/{passed + failed} checks).");
        }
    }
}
