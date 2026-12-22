using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-06 · AAA Hospital Realism & Lived-In Environment Overhaul.
        /// Transforms bare architectural shells across ALL 6 blocks + B1 + Exterior Courtyards
        /// into an authentic, deeply lived-in 1987-2012 Vietnamese district hospital:
        ///   - Structural RC ceiling beams, skirting baseboards & dado chair-rail molding
        ///   - 31 Cycles-baked PBR clinical, ward, admin, archive, morgue & industrial props
        ///   - Paired B (2005 active shift) <-> R (2012 abandoned/weathered) storytelling layers
        ///   - Grounding contact-shadow & micro-weathering decals across every wing
        ///   - Purposeful practical lighting (desk lamps, surgical spots, B1 bulkheads)
        /// Preserves locked gameplay coordinates and validated clearances,
        /// P.102 sweeps, LOC05 overflow sweep, NavMesh routes, and Save v7 contracts.
        /// </summary>
        private HospitalPropLibraryAsset propLibrary;

        private void BuildHospitalRealismOverhaul()
        {
            if (!art || !multiScene) return;


            DressRealism_ExteriorAndCourtyards();
            DressRealism_LOC02AndWard102();
            DressRealism_LOC03AndLOC04();
            DressRealism_UpperWing_LOC05To08();
            DressRealism_Basement_LOC09To12();
            DressRealism_CampusWings_KB_To_KF();
            DressRealism_MohStandardLibraryShowcase();
            BuildMainBlockClinicalOverhaul();
            BuildHospitalBuildingArchitectureUpgrade();
            BuildVN2005HospitalAuthenticity();
            BuildAAAArchitectureUpgrade();
        }

        /// <summary>
        /// DEC-WORLD-07 · Standardized Reusable Hospital Library Spawner!
        /// Spawns any registered item by canonical Library ID (e.g. "LIB-CLIN-013", "LIB-HYGN-004"),
        /// applying calibrated Cycles PBR R/B pairing automatically while keeping zero magic FBX strings.
        /// </summary>
        private GameObject PlaceLib(string libId, Transform parent, Vector3 pos, float yaw = 0f,
            bool? pairRBOverride = null, bool? forceAgedOverride = null, Vector3? scale = null)
        {
            var entry = propLibrary != null ? propLibrary.Find(libId) : null;
            bool isLargeOrGroundedProp = entry != null
                ? (entry.mountType == HospitalPropMountType.Floor || entry.mountType == HospitalPropMountType.ExteriorGround)
                : !(libId.StartsWith("LIB-MEP-04", StringComparison.Ordinal) || libId.StartsWith("LIB-ADMN-01", StringComparison.Ordinal));
            if (entry != null)
            {
                bool pairRB = pairRBOverride ?? (entry.defaultLayer == HospitalPropLayerDefault.PermanentRB);
                bool forceAged = forceAgedOverride ?? (entry.defaultLayer == HospitalPropLayerDefault.RealROnly);
                var go = string.IsNullOrEmpty(entry.subPart)
                    ? PlaceBlenderModel(entry.sourceFbx, parent, pos, yaw, pairRB: pairRB, forceAged: forceAged, scale: scale, castShadows: isLargeOrGroundedProp)
                    : PlaceBlenderPart(entry.sourceFbx, entry.subPart, parent, pos, yaw, pairRB: pairRB, forceAged: forceAged, scale: scale, castShadows: isLargeOrGroundedProp);
                go.name = $"{entry.libId} · {entry.viName}";
                return go;
            }
            // Fallback before first Library asset bake (maps DEC-WORLD-07 MOH & DEC-WORLD-11 MainBlock IDs directly)
            (string fbx, string part, bool defReportOnly) fbSpec = libId switch
            {
                "LIB-CLIN-013" => ("CTCC_REAL_MedicalStandardKit", "InjectionCart", false),
                "LIB-HYGN-004" => ("CTCC_REAL_MedicalStandardKit", "WasteSortingQuad", false),
                "LIB-CLIN-014" => ("CTCC_REAL_MedicalStandardKit", "VerticalAutoclave", false),
                "LIB-CLIN-015" => ("CTCC_REAL_MedicalStandardKit", "GooseneckExamLamp", false),
                "LIB-CLIN-016" => ("CTCC_REAL_MedicalStandardKit", "DesktopECGCart", false),
                "LIB-ADMN-017" => ("CTCC_REAL_MedicalStandardKit", "SuggestionBoxWall", false),
                "LIB-CLIN-017" => ("CTCC_REAL_MedicalStandardKit", "DryHeatSterilizer", false),
                "LIB-WARD-015" => ("CTCC_REAL_MedicalStandardKit", "ChartBinderRack", false),
                // DEC-WORLD-11 MainBlockClinical (10 sub-assets)
                "LIB-CLIN-031" => ("CTCC_REAL_MainBlockClinical", "NurseCallMasterPanel", false),
                "LIB-MEP-033"  => ("CTCC_REAL_MainBlockClinical", "CorridorCallDomeLight", false),
                "LIB-MEP-034"  => ("CTCC_REAL_MainBlockClinical", "MedGasZoneValveBox", false),
                "LIB-HYGN-016" => ("CTCC_REAL_MainBlockClinical", "SluiceHopperUnit", false),
                "LIB-HYGN-017" => ("CTCC_REAL_MainBlockClinical", "BedpanRackAndCloramin", false),
                "LIB-CLIN-032" => ("CTCC_REAL_MainBlockClinical", "WardMedicineCupboard", false),
                "LIB-CLIN-033" => ("CTCC_REAL_MainBlockClinical", "PhlebotomyInjectionChair", false),
                "LIB-CLIN-034" => ("CTCC_REAL_MainBlockClinical", "FourBayXRayViewbox", false),
                "LIB-SERV-019" => ("CTCC_REAL_MainBlockClinical", "CleanLinenRackFolded", false),
                "LIB-ADMN-030" => ("CTCC_REAL_MainBlockClinical", "OnCallDutyBunkBed", false),
                // DEC-WORLD-11 MainBlockInfra (12 sub-assets)
                "LIB-MEP-035"  => ("CTCC_REAL_MainBlockInfra", "EmergencyTwinSpotLight", false),
                "LIB-MEP-036"  => ("CTCC_REAL_MainBlockInfra", "CorridorConvexMirror", false),
                "LIB-MEP-037"  => ("CTCC_REAL_MainBlockInfra", "FloorDistPanelBox", false),
                "LIB-WARD-021" => ("CTCC_REAL_MainBlockInfra", "BedheadVitalsChartBoard", true),
                "LIB-MEP-038"  => ("CTCC_REAL_MainBlockInfra", "OverheadMedGasPipeRun", false),
                "LIB-MEP-039"  => ("CTCC_REAL_MainBlockInfra", "WallExhaustFanBox", false),
                "LIB-ADMN-031" => ("CTCC_REAL_MainBlockInfra", "WardDutyRosterBoard", false),
                "LIB-HYGN-018" => ("CTCC_REAL_MainBlockInfra", "WallSanitizerAndGloves", false),
                "LIB-HYGN-019" => ("CTCC_REAL_MainBlockInfra", "MopColorCodeRack", false),
                "LIB-MEP-040"  => ("CTCC_REAL_MainBlockInfra", "PosterAnaphylaxis", false),
                "LIB-MEP-041"  => ("CTCC_REAL_MainBlockInfra", "PosterFloorEscape", false),
                "LIB-MEP-042"  => ("CTCC_REAL_MainBlockInfra", "PosterLiftRules", false),
                // DEC-WORLD-12 Hospital Building Architectural Integrity Kit (8 sub-assets + 2 entrance portals)
                "LIB-ARCH-051" => ("CTCC_ENV_MainEntrancePortal_1987", null, false),
                "LIB-ARCH-052" => ("CTCC_ENV_ClinicEntrancePortal_2002", null, false),
                "LIB-ARCH-053" => ("CTCC_REAL_HospitalArchKit", "WheelchairRampAndSteps", false),
                "LIB-ARCH-054" => ("CTCC_REAL_HospitalArchKit", "HospitalInteriorDoorSet", false),
                "LIB-ARCH-055" => ("CTCC_REAL_HospitalArchKit", "RoofPenthouseMachineRoom", false),
                "LIB-ARCH-056" => ("CTCC_REAL_HospitalArchKit", "FullHeightDownspoutRun", false),
                "LIB-ARCH-057" => ("CTCC_REAL_HospitalArchKit", "StairWallHandrailBay", false),
                "LIB-ARCH-058" => ("CTCC_REAL_HospitalArchKit", "DrainTrenchGrateBay", false),
                "LIB-ARCH-059" => ("CTCC_REAL_HospitalArchKit", "ExteriorCorbelBracket", false),
                "LIB-ARCH-060" => ("CTCC_REAL_HospitalArchKit", "RoofParapetScupper", false),
                // DEC-WORLD-13 Vietnamese 2005 Hospital Identity Kits (24 sub-assets)
                "LIB-WARD-022" => ("CTCC_REAL_VN2005WardLife", "MosquitoNetBedCanopy", true),
                "LIB-WARD-023" => ("CTCC_REAL_VN2005WardLife", "SedgeMatAndBlanketSet", true),
                "LIB-WARD-024" => ("CTCC_REAL_VN2005WardLife", "VietnameseThermosAndTiffin", true),
                "LIB-WARD-025" => ("CTCC_REAL_VN2005WardLife", "PlasticStoolStackVN", true),
                "LIB-WARD-026" => ("CTCC_REAL_VN2005WardLife", "FoldingCaregiverCot", true),
                "LIB-MEP-043"  => ("CTCC_REAL_VN2005WardLife", "WallOscillatingFanVN", false),
                "LIB-MEP-044"  => ("CTCC_REAL_VN2005WardLife", "CeilingFanRegulatorBox", false),
                "LIB-WARD-027" => ("CTCC_REAL_VN2005WardLife", "BalconyClotheslineLaundry", true),
                "LIB-ADMN-032" => ("CTCC_REAL_VN2005ClinicalOffice", "DesktopCRTComputer2005", false),
                "LIB-ADMN-033" => ("CTCC_REAL_VN2005ClinicalOffice", "WallMountedCRTTV2005", false),
                "LIB-ADMN-034" => ("CTCC_REAL_VN2005ClinicalOffice", "DoctorDeskGlassMatAndTea", true),
                "LIB-CLIN-035" => ("CTCC_REAL_VN2005ClinicalOffice", "StainlessDoctorStool", false),
                "LIB-CLIN-036" => ("CTCC_REAL_VN2005ClinicalOffice", "VietnameseWoodMedicineCabinet", false),
                "LIB-HYGN-020" => ("CTCC_REAL_VN2005ClinicalOffice", "WaterFilterStand20L", false),
                "LIB-MEP-045"  => ("CTCC_REAL_VN2005ClinicalOffice", "WallRedBlocCalendar2005", false),
                "LIB-ADMN-035" => ("CTCC_REAL_VN2005ClinicalOffice", "CeramicTeaSetGuestTable", false),
                "LIB-MEP-046"  => ("CTCC_REAL_VN2005ArchSignage", "RedSloganBannerLuongY", false),
                "LIB-MEP-047"  => ("CTCC_REAL_VN2005ArchSignage", "RedSloganBannerSucKhoe", false),
                "LIB-MEP-048"  => ("CTCC_REAL_VN2005ArchSignage", "TwelveMedicalEthicsBoard", false),
                "LIB-MEP-049"  => ("CTCC_REAL_VN2005ArchSignage", "HospitalFeeTable2005Board", false),
                "LIB-MEP-050"  => ("CTCC_REAL_VN2005ArchSignage", "HealthEducationPosterPair", false),
                "LIB-EXT-051"  => ("CTCC_REAL_VN2005ArchSignage", "WhitewashedTreeTrunkCollar", false),
                "LIB-EXT-052"  => ("CTCC_REAL_VN2005ArchSignage", "ParkingTicketBoothAndBikes", false),
                "LIB-ARCH-061" => ("CTCC_REAL_VN2005ArchSignage", "AntiHeatRoofCanopyTruss", false),
                _ => throw new InvalidOperationException($"Unknown Library ID '{libId}' (rebuild HospitalPropLibrary.asset first).")
            };
            bool defPair = pairRBOverride ?? !fbSpec.defReportOnly;
            bool defAged = forceAgedOverride ?? false;
            var fb = PlaceBlenderPart(fbSpec.fbx, fbSpec.part, parent, pos, yaw, pairRB: defPair, forceAged: defAged, scale: scale, castShadows: false);
            fb.name = $"{libId} · {fbSpec.part}";
            return fb;
        }

        /// <summary>
        /// DEC-WORLD-07 · Live deployment of the 8 iconic Vietnamese MOH District Hospital Standard Props
        /// (QD 1895/1997, QD 437/2002, QD 43/2007) placed via the reusable PlaceLib("LIB-...") API across
        /// LOC02, LOC04, K-B, K-C, K-D and K-F — preserving 72/72 TCVN clearances and zero window/bench overlap.
        /// </summary>
        private void DressRealism_MohStandardLibraryShowcase()
        {
            var loc02Perm = Group("Library · LOC02 MOH", zones["LOC02"].permanent);
            var loc04Perm = Group("Library · LOC04 MOH", zones["LOC04"].permanent);
            var wingPerm = Group("Library · Campus Wings MOH", zones["CAMPUS_WINGS"].permanent);

            // 1. LIB-ADMN-017 · Hòm thư góp ý & Đường dây nóng (QĐ 1895/1997) — solid interior walls & piers!
            PlaceLib("LIB-ADMN-017", loc02Perm, new Vector3(5.96f, 1.48f, -0.06f), 0f);
            PlaceLib("LIB-ADMN-017", wingPerm, new Vector3(-27.20f, 0.31f + 1.52f, 3.88f), 0f);
            PlaceLib("LIB-ADMN-017", wingPerm, new Vector3(37.45f, 0.30f + 1.56f, 67.68f), 0f);

            // 2. LIB-HYGN-004 · Cụm 4 thùng rác y tế phân loại màu chuẩn BYT (Vàng-Xanh-Đen-Trắng, QĐ 43/2007)
            PlaceLib("LIB-HYGN-004", loc04Perm, new Vector3(8.62f, 0f, 20.65f), 90f);
            GroundShadow(loc04Perm, "LOC04 WasteQuad", new Vector3(8.62f, 0f, 20.65f), 0.44f, 1.32f);
            PlaceLib("LIB-HYGN-004", wingPerm, new Vector3(-30.0f, 0.30f, 20.38f), 180f);
            GroundShadow(wingPerm, "KB Lab WasteQuad", new Vector3(-30.0f, 0.30f, 20.38f), 1.32f, 0.44f);
            PlaceLib("LIB-HYGN-004", wingPerm, new Vector3(24.78f, 0.20f, 20.45f), -90f);
            GroundShadow(wingPerm, "KD Trauma WasteQuad", new Vector3(24.78f, 0.20f, 20.45f), 0.44f, 1.32f);

            // 3. LIB-WARD-015 · Giá treo hồ sơ bệnh án inox 12 ngăn (K-C 1F/2F/3F Nurse Stations)
            foreach (float fy in new[] { 0.30f, 4.04f, 8.04f })
            {
                PlaceLib("LIB-WARD-015", wingPerm, new Vector3(33.15f, fy, 66.85f), 0f);
                GroundShadow(wingPerm, $"KC ChartRack {fy:0.0}", new Vector3(33.15f, fy, 66.85f), 0.78f, 0.46f);
            }

            // 4. LIB-CLIN-013 · Xe tiêm inox 2 tầng kèm hộp chống sốc phản vệ (LOC04, K-C Nurse, K-D Minor Surgery)
            PlaceLib("LIB-CLIN-013", loc04Perm, new Vector3(-0.32f, 0f, 16.65f), -72f);
            GroundShadow(loc04Perm, "LOC04 InjectionCart", new Vector3(-0.32f, 0f, 16.65f), 0.62f, 0.88f);
            PlaceLib("LIB-CLIN-013", wingPerm, new Vector3(37.25f, 0.30f, 66.85f), -16f);
            GroundShadow(wingPerm, "KC InjectionCart", new Vector3(37.25f, 0.30f, 66.85f), 0.88f, 0.62f);
            PlaceLib("LIB-CLIN-013", wingPerm, new Vector3(30.55f, 0.20f, 28.42f), 162f);
            GroundShadow(wingPerm, "KD Surg InjectionCart", new Vector3(30.55f, 0.20f, 28.42f), 0.88f, 0.62f);

            // 5. LIB-CLIN-014 · Nồi hấp tiệt trùng hơi nước đứng inox (K-D Minor Surgery & K-F Sterilization/Laundry)
            PlaceLib("LIB-CLIN-014", wingPerm, new Vector3(25.15f, 0.20f, 28.18f), -135f);
            GroundShadow(wingPerm, "KD Autoclave", new Vector3(25.15f, 0.20f, 28.18f), 0.62f, 0.62f);
            PlaceLib("LIB-CLIN-014", wingPerm, new Vector3(-4.85f, 0.16f, 71.82f), 0f);
            GroundShadow(wingPerm, "KF Autoclave", new Vector3(-4.85f, 0.16f, 71.82f), 0.62f, 0.62f);

            // 6. LIB-CLIN-015 · Đèn khám bệnh cổ ngỗng di động 5 bánh xe (6 K-B Clinics + K-D Minor Surgery)
            var kbClinics = new[]
            {
                new Vector3(-34.6f, 0.30f, 6.6f), new Vector3(-34.6f, 0.30f, 11.9f), new Vector3(-34.6f, 0.30f, 17.2f),
                new Vector3(-25.4f, 0.30f, 6.6f), new Vector3(-25.4f, 0.30f, 11.9f), new Vector3(-25.4f, 0.30f, 17.2f),
            };
            for (int i = 0; i < kbClinics.Length; i++)
            {
                var c = kbClinics[i];
                bool westSide = c.x < -30f;
                var lp = c + new Vector3(westSide ? -1.10f : 1.10f, 0f, -0.18f);
                PlaceLib("LIB-CLIN-015", wingPerm, lp, westSide ? -145f : 145f);
            }
            PlaceLib("LIB-CLIN-015", wingPerm, new Vector3(27.45f, 0.20f, 28.58f), 152f);

            // 7. LIB-CLIN-016 · Máy đo điện tim 3 cần ECG trên xe đẩy (K-D Trauma Bay & K-B Clinic 1)
            PlaceLib("LIB-CLIN-016", wingPerm, new Vector3(30.35f, 0.20f, 19.35f), 158f);
            GroundShadow(wingPerm, "KD Trauma ECG", new Vector3(30.35f, 0.20f, 19.35f), 0.58f, 0.52f);
            PlaceLib("LIB-CLIN-016", wingPerm, new Vector3(-33.35f, 0.30f, 7.65f), -32f);
            GroundShadow(wingPerm, "KB Clinic ECG", new Vector3(-33.35f, 0.30f, 7.65f), 0.58f, 0.52f);

            // 8. LIB-CLIN-017 · Tủ sấy dụng cụ y tế để bàn (K-B Lab North Bench & K-D Darkroom/Prep Bench)
            PlaceLib("LIB-CLIN-017", wingPerm, new Vector3(-30.65f, 0.30f + 0.88f, 26.82f), 0f);
            PlaceLib("LIB-CLIN-017", wingPerm, new Vector3(38.45f, 0.20f + 0.88f, 30.80f), 0f);
        }

        private const float ConcreteBeamDepth = 0.24f;
        private const float ClinicalLabBeamY = 3.66f;
        private const float ClinicalLabBeamZ = 23.8f;

        private void MountFluorescentUnderBeam(Transform parent, Vector3 beamCenter, bool alongX)
        {
            // The FBX pivot is the top of the ballast housing. Seat it just below the beam face.
            var mountingPoint = beamCenter - Vector3.up * (ConcreteBeamDepth * 0.5f + 0.001f);
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", parent,
                mountingPoint, alongX ? 90f : 0f, pairRB: true, castShadows: false));
        }

        // Helper: Place a realism kit part cleanly into staticArchitecture with optional R/B pairing.
        // Orientation table (for parts authored facing Blender -Y):
        //   yaw =   0f -> faces SOUTH (-Z) [mount on NORTH wall]
        //   yaw = 180f -> faces NORTH (+Z) [mount on SOUTH wall]
        //   yaw =  90f -> faces WEST  (-X) [mount on EAST  wall]
        //   yaw = -90f -> faces EAST  (+X) [mount on WEST  wall]
        private GameObject PlaceReal(string kit, string part, Transform parent, Vector3 pos, float yaw = 0f,
            bool pairRB = true, bool forceAged = false, Vector3? scale = null)
        {
            // Keep decorative realism kits out of ContributeGI staticArchitecture so LightBaker stays fast & lean;
            // all meshes still receive dual R/B LightProbes and R/B LayerFinish material swaps automatically.
            return PlaceBlenderPart("CTCC_REAL_" + kit, part, parent, pos, yaw,
                pairRB: pairRB, forceAged: forceAged, scale: scale, castShadows: false);
        }

        // Helper: Non-solid chamfered/beveled concrete ceiling beam mapped to 2K ArchTrimSheet Band 6!
        private void ArchBeam(Transform parent, string name, Vector3 center, float length, bool alongX, float depth = ConcreteBeamDepth, float width = 0.22f)
        {
            var size = alongX ? new Vector3(length, depth, width) : new Vector3(width, depth, length);
            var go = CreateTrimStrip(parent, name, center, size, trimBand: 6, lengthAlongX: alongX, chamfer: 0.022f);
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Helper: Non-solid chamfered terrazzo baseboard (Band 0) + molded dado chair-rail (Band 1) + ceiling cove cornice (Band 3)!
        private void WallTrimRun(Transform parent, string tag, float floorY, bool alongX, float wallAxis, float wallNormalSign, float from, float to)
        {
            float len = Mathf.Abs(to - from);
            if (len < 0.45f) return;
            float mid = (from + to) * 0.5f;
            float off = wallNormalSign * 0.014f;
            // Chamfered terrazzo cove baseboard (y = +0.068m, 13.6cm tall, Band 0)
            Vector3 basePos = alongX ? new Vector3(mid, floorY + 0.068f, wallAxis + off) : new Vector3(wallAxis + off, floorY + 0.068f, mid);
            Vector3 baseSize = alongX ? new Vector3(len, 0.136f, 0.028f) : new Vector3(0.028f, 0.136f, len);
            CreateTrimStrip(parent, tag + " · Baseboard", basePos, baseSize, trimBand: 0, lengthAlongX: alongX, chamfer: 0.008f);

            // Molded dado chair-rail trim at y = +1.152m (Band 1)
            Vector3 railPos = alongX ? new Vector3(mid, floorY + 1.152f, wallAxis + wallNormalSign * 0.018f) : new Vector3(wallAxis + wallNormalSign * 0.018f, floorY + 1.152f, mid);
            Vector3 railSize = alongX ? new Vector3(len, 0.054f, 0.034f) : new Vector3(0.034f, 0.054f, len);
            CreateTrimStrip(parent, tag + " · DadoRail", railPos, railSize, trimBand: 1, lengthAlongX: alongX, chamfer: 0.009f);

            // Stepped ceiling cove cornice at y = +3.52m (Band 3)
            Vector3 cornPos = alongX ? new Vector3(mid, floorY + 3.53f, wallAxis + wallNormalSign * 0.045f) : new Vector3(wallAxis + wallNormalSign * 0.045f, floorY + 3.53f, mid);
            Vector3 cornSize = alongX ? new Vector3(len, 0.12f, 0.09f) : new Vector3(0.09f, 0.12f, len);
            CreateTrimStrip(parent, tag + " · Cornice", cornPos, cornSize, trimBand: 3, lengthAlongX: alongX, chamfer: 0.020f);
        }

        private GameObject CreateTrimStrip(Transform parent, string name, Vector3 pos, Vector3 size, int trimBand, bool lengthAlongX, float chamfer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(ResolveParent(parent, pos), false);
            go.transform.localPosition = pos;
            UnityEditor.GameObjectUtility.SetStaticEditorFlags(go,
                UnityEditor.StaticEditorFlags.BatchingStatic | UnityEditor.StaticEditorFlags.OccludeeStatic);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateBeveledTrimMesh(size, trimBand, lengthAlongX, chamfer);
            var mr = go.AddComponent<MeshRenderer>();
            var rMat = materials.ContainsKey("ArchTrimSheetR") ? Mat("ArchTrimSheetR") : Mat("PlasterR");
            var bMat = materials.ContainsKey("ArchTrimSheetB") ? Mat("ArchTrimSheetB") : Mat("PlasterB");
            mr.sharedMaterial = rMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveGI = ReceiveGI.LightProbes;
            mr.lightProbeUsage = LightProbeUsage.BlendProbes;
            mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            if (rMat != bMat)
                AddFinish(new LayerFinish { renderer = mr, real = rMat, report = bMat });
            return go;
        }

        // Helper: Grounding contact shadow decal beneath furniture/equipment (eliminates floating-model look!)
        private void GroundShadow(Transform parent, string name, Vector3 floorPos, float w, float d, float yaw = 0f, float opacity = 0.72f)
        {
            Decal(name + " · Contact", "BedContact", floorPos + Vector3.up * 0.012f, Vector3.up, w, d, 0.12f, parent, opacity, yaw);
        }

        // =========================================================================================
        // 1. EXTERIOR COURTYARDS & FACADES (LOC01 + CAMPUS_EXT)
        // =========================================================================================
        private void DressRealism_ExteriorAndCourtyards()
        {
            var loc01Perm = Group("Realism · LOC01 Courtyard", zones["LOC01"].permanent);
            var extPerm = Group("Realism · Campus Grounds", zones["CAMPUS_EXT"].permanent);

            // Replace sparse flat-dirt appearance in LOC01 East Planter (x=[6.4..10.4], z=[-16.7..-13.3]) with lush multi-tier tropical foliage!
            PlaceReal("BasementService", "LushCourtyardPlanter", loc01Perm, new Vector3(7.15f, 0.30f, -15.65f), 24f, scale: new Vector3(0.88f, 0.92f, 0.88f));
            PlaceReal("BasementService", "LushCourtyardPlanter", loc01Perm, new Vector3(7.25f, 0.30f, -14.15f), 148f, scale: new Vector3(0.82f, 0.85f, 0.82f));
            PlaceReal("BasementService", "LushCourtyardPlanter", loc01Perm, new Vector3(9.55f, 0.30f, -15.80f), -65f, scale: new Vector3(0.95f, 0.96f, 0.95f));
            PlaceReal("BasementService", "LushCourtyardPlanter", loc01Perm, new Vector3(9.45f, 0.30f, -13.95f), 210f, scale: new Vector3(0.84f, 0.88f, 0.84f));

            // Inner Light Court Planter (visible through Room 101 windows!)
            var loc03Perm = Group("Realism · LightCourt Garden", zones["LOC03"].permanent);
            PlaceReal("BasementService", "LushCourtyardPlanter", loc03Perm, new Vector3(8.25f, 0.15f, 11.45f), 42f, scale: new Vector3(0.92f, 0.94f, 0.92f));
            PlaceReal("BasementService", "LushCourtyardPlanter", loc03Perm, new Vector3(11.05f, 0.15f, 11.75f), 195f, scale: new Vector3(0.96f, 0.98f, 0.96f));

            // Exterior Campus raised planters lush undergrowth
            foreach (var pt in new[]
            {
                new Vector3(-17.8f, 0.22f, -23.5f), new Vector3(-19.2f, 0.22f, -10.5f),
                new Vector3(22.5f, 0.22f, -24.5f),  new Vector3(36.0f, 0.22f, -24.0f),
                new Vector3(38.0f, 0.22f, -12.0f),  new Vector3(34.5f, 0.22f, 5.5f),
            })
            {
                PlaceReal("BasementService", "LushCourtyardPlanter", extPerm, pt + new Vector3(0.42f, 0f, -0.35f), pt.x * 17f, scale: Vector3.one * 0.86f);
            }

            // Weathered Exterior AC Outdoor Condenser Units on K-A, K-B, K-D & K-E facades (signature Vietnamese hospital realism!)
            var acSpecs = new (Vector3 pos, float yaw)[]
            {
                // K-A South facade flanks (2F & 3F — clear of LOC01 doorway & windows)
                (new Vector3(-11.2f, 4.72f, -8.20f), 0f), (new Vector3(-7.2f, 4.72f, -8.20f), 0f),
                (new Vector3(13.1f, 4.72f, -8.20f), 0f),  (new Vector3(13.1f, 8.72f, -8.20f), 0f),
                // K-B East & South outpatient facades
                (new Vector3(-21.88f, 4.55f, -3.6f), -90f), (new Vector3(-21.88f, 4.55f, 6.4f), -90f),
                (new Vector3(-21.88f, 4.55f, 16.4f), -90f),
                // K-D South Emergency & X-Ray facade
                (new Vector3(26.5f, 3.05f, 13.85f), 0f), (new Vector3(34.5f, 3.05f, 13.85f), 0f),
                // K-E East Admin facade
                (new Vector3(-25.88f, 4.55f, 46.5f), -90f), (new Vector3(-25.88f, 4.55f, 54.5f), -90f),
            };
            foreach (var ac in acSpecs)
                PlaceReal("ArchMEP", "ACOutdoorCondenser", extPerm, ac.pos, ac.yaw);
        }

        // =========================================================================================
        // 2. LOC02 RECEPTION HALL & WARD P.102 (6-Bed Restored Inpatient Ward)
        // =========================================================================================
        private void DressRealism_LOC02AndWard102()
        {
            var perm = Group("Realism · LOC02 & P102", zones["LOC02"].permanent);
            var realR = Group("Realism · LOC02 & P102 (R)", zones["LOC02"].real);
            var repB = Group("Realism · LOC02 & P102 (B)", zones["LOC02"].report);

            // --- LOC02 Reception Lobby lived-in details (zero blockage on AP02/S1/P102/HALL paths!) ---
            PlaceReal("ArchMEP", "FireHoseCabinet", perm, new Vector3(6.88f, 1.24f, -0.10f), 0f);
            // DEC-WORLD-13: Authentic 2005 Vietnamese wall oscillating fan on 100% solid North-East wall above FireHose/SuggestionBox
            PlaceLib("LIB-MEP-043", perm, new Vector3(6.42f, 2.74f, -0.08f), 0f);
            PlaceReal("WardLife", "CorkNoticeBoard", perm, new Vector3(8.94f, 1.66f, -0.82f), 90f);
            PlaceReal("WardLife", "PottedIndoorPalm", perm, new Vector3(-0.45f, 0f, -7.38f), 32f);
            GroundShadow(perm, "LOC02 Palm", new Vector3(-0.45f, 0f, -7.38f), 0.56f, 0.56f);
            GroundShadow(perm, "LOC02 WaterStation", new Vector3(8.06f, 0f, -7.68f), 0.72f, 0.58f);
            PlaceReal("WardLife", "WetFloorAndMopSet", repB, new Vector3(5.92f, 0f, -7.36f), -25f, pairRB: false);

            // --- Ward P.102 Architectural Trim, Structural Ceiling Beams & Realistic Medical Facilities ---
            // Keep VerifyWard102 entrance sweep [x:7.76..13.98, z:-2.46..-1.26] & center aisle [x:12.15..14.95, z:-7.49..1.41] 100% clear!
            ArchBeam(perm, "P102 · Dầm BTCT Nam", new Vector3(13.44f, 3.48f, -5.05f), 8.65f, true);
            ArchBeam(perm, "P102 · Dầm BTCT Bắc", new Vector3(13.44f, 3.48f, -1.65f), 8.65f, true);
            WallTrimRun(perm, "P102 · Bắc", 0f, true, 1.47f, -1f, 9.18f, 17.70f);
            WallTrimRun(perm, "P102 · Tây Bắc", 0f, false, 9.18f, 1f, -0.95f, 1.46f);
            WallTrimRun(perm, "P102 · Tây Nam", 0f, false, 9.18f, 1f, -7.68f, -2.75f);

            // Bedhead medical gas + O2 humidifier + reading sconce + call cord at fitted beds 1, 2, 4, 5 (synced to Ward102BedSlots!)
            PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(9.20f, 1.54f, Ward102BedSlots[0].pos.z), -90f);
            PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(9.20f, 1.54f, Ward102BedSlots[1].pos.z), -90f);
            PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(17.68f, 1.54f, Ward102BedSlots[3].pos.z), 90f);
            PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(17.68f, 1.54f, Ward102BedSlots[4].pos.z), 90f);

            // Hanging IV saline drip bottles & tubing on P.102 supplementary IV stands (slots 3 & 6) in B!
            PlaceReal("ClinicalProps", "IVSalineDrip", repB, Ward102BedSlots[2].pos + new Vector3(-0.62f, 1.98f, -0.57f), -90f, pairRB: false);
            PlaceReal("ClinicalProps", "IVSalineDrip", repB, Ward102BedSlots[5].pos + new Vector3(0.62f, 1.98f, 0.57f), 90f, pairRB: false);

            // Nightstand lived-in personal items (water pitcher, bowl, medicine packets) in B (synced to staggered cabinets!)
            PlaceReal("WardLife", "PatientBedsideClutter", repB, Ward102BedSlots[0].pos + new Vector3(-0.68f, 0.785f, -0.74f), -88.5f, pairRB: false);
            PlaceReal("WardLife", "PatientBedsideClutter", repB, Ward102BedSlots[1].pos + new Vector3(-0.68f, 0.785f, -0.74f), -92.0f, pairRB: false);
            PlaceReal("WardLife", "PatientBedsideClutter", repB, Ward102BedSlots[3].pos + new Vector3(0.68f, 0.785f, 0.74f), 92.5f, pairRB: false);

            // Patient-family floor care items tucked outside center aisle (plastic tote, basin, rolled mat, sandals) in B!
            PlaceReal("WardLife", "FamilyCareCluster", repB, new Vector3(10.85f, 0f, -7.32f), 170f, pairRB: false);
            PlaceReal("WardLife", "FamilyCareCluster", repB, new Vector3(15.68f, 0f, -5.22f), 85f, pairRB: false);

            // Framed Vietnamese clinical posters, authentic 2005 wall oscillating fan (replaces split AC in general ward), leaning crutches & stools
            PlaceReal("ArchMEP", "WallPosterHandwash", perm, new Vector3(10.22f, 1.48f, 1.46f), 0f);
            PlaceReal("ArchMEP", "WallPosterRules", perm, new Vector3(13.45f, 1.56f, 1.46f), 0f);
            PlaceLib("LIB-MEP-043", perm, new Vector3(13.45f, 2.66f, 1.45f), 0f);
            PlaceReal("WardLife", "CrutchesAndStools", perm, new Vector3(9.58f, 0f, 1.12f), 18f);
            PlaceReal("AdminArchive", "PedestalStandFan", repB, new Vector3(17.18f, 0f, 0.86f), 140f, pairRB: false);

            // Grounded contact shadows & R-2012 abandonment clutter in P.102
            GroundShadow(perm, "P102 Sink", new Vector3(11.31f, 0f, 1.24f), 0.78f, 0.56f);
            GroundShadow(perm, "P102 Overbed", new Vector3(16.08f, 0f, -2.53f), 0.88f, 0.56f, 14f);
            PlaceReal("AdminArchive", "SpilledFoldersFloor", realR, new Vector3(15.45f, 0f, 0.65f), 32f, pairRB: false, forceAged: true);
            Decal("P102 · R center grime", "FloorScuffGrime", new Vector3(13.52f, 0.012f, -3.85f), Vector3.up, 2.4f, 5.2f, 0.12f, realR, 0.58f, 4f);
        }

        // =========================================================================================
        // 3. LOC03 (P.101 / HALL / STAFF) & LOC04 (EMERGENCY THRESHOLD)
        // =========================================================================================
        private void DressRealism_LOC03AndLOC04()
        {
            var loc03Perm = Group("Realism · LOC03 & HALL", zones["LOC03"].permanent);
            var loc03RepB = Group("Realism · LOC03 (B)", zones["LOC03"].report);

            // Non-solid clinical wall posters & hallway fire cabinet (zero impact on HALL 3.0m / STAFF 1.8m colliders!)
            PlaceReal("ArchMEP", "FireHoseCabinet", loc03Perm, new Vector3(5.46f, 1.24f, 12.60f), 90f);
            PlaceReal("WardLife", "CorkNoticeBoard", loc03Perm, new Vector3(2.55f, 1.62f, 2.25f), -90f);
            PlaceReal("ArchMEP", "WallPosterHandwash", loc03Perm, new Vector3(13.66f, 1.54f, 5.82f), 90f);
            PlaceReal("ArchMEP", "WallPosterRules", loc03Perm, new Vector3(5.65f, 1.62f, 2.88f), -90f);
            PlaceReal("WardLife", "LabCoatRack", loc03Perm, new Vector3(-0.98f, 0f, 6.20f), -90f);
            // Active 2005 B-shift lived-in patient bedside items on Bed 1 (clear of Bed 3 interactive drawer & Bed 4 canon!)
            // Bedside clusters are anchored to the actual cabinets in DressExistingProps.

            // --- LOC04 Emergency Threshold (x=[-1..9], z=[16..22]) ---
            var loc04Perm = Group("Realism · LOC04 Emergency", zones["LOC04"].permanent);
            var loc04Real = Group("Realism · LOC04 (R)", zones["LOC04"].real);
            var loc04RepB = Group("Realism · LOC04 (B)", zones["LOC04"].report);

            WallTrimRun(loc04Perm, "LOC04 · Tây", 0f, false, -0.98f, 1f, 16.2f, 21.8f);
            WallTrimRun(loc04Perm, "LOC04 · Đông", 0f, false, 8.98f, -1f, 16.2f, 21.8f);
            PlaceReal("ArchMEP", "WallPosterER", loc04Perm, new Vector3(-0.96f, 1.72f, 19.75f), -90f);
            PlaceReal("ArchMEP", "WallPosterHandwash", loc04Perm, new Vector3(-0.96f, 1.58f, 17.98f), -90f);
            PlaceReal("ArchMEP", "FireHoseCabinet", loc04Perm, new Vector3(1.55f, 1.24f, 21.92f), 0f);
            PlaceLib("LIB-MEP-043", loc04Perm, new Vector3(8.92f, 2.68f, 19.20f), 90f);
            PlaceReal("ClinicalProps", "MayoInstrumentStand", loc04Perm, new Vector3(8.22f, 0f, 17.40f), 78f);
            PlaceReal("ClinicalProps", "WallSuctionSet", loc04Perm, new Vector3(8.32f, 0f, 18.88f), 90f);
            PlaceReal("WardLife", "WetFloorAndMopSet", loc04RepB, new Vector3(0.32f, 0f, 21.25f), -20f, pairRB: false);
            GroundShadow(loc04Perm, "LOC04 PrepCab", new Vector3(-0.56f, 0f, 17.98f), 0.72f, 1.28f);
            GroundShadow(loc04Perm, "LOC04 Mayo", new Vector3(8.22f, 0f, 17.40f), 0.68f, 0.56f);
            Decal("LOC04 · Floor wear", "FloorScuffGrime", new Vector3(4.0f, 0.012f, 19.0f), Vector3.up, 3.8f, 4.2f, 0.14f, loc04Real, 0.62f, 8f);
            Decal("LOC04 · Wall spall R", "PlasterPeel", new Vector3(8.96f, 1.85f, 17.9f), Vector3.left, 1.65f, 1.45f, 0.14f, loc04Real, 0.80f);
        }

        // =========================================================================================
        // 4. UPPER FLOORS — LOC05 (Khu B), LOC06 (Phòng trực), LOC07 (Kho Hồ sơ), LOC08 (Giám đốc)
        // =========================================================================================
        private void DressRealism_UpperWing_LOC05To08()
        {
            var perm = Group("Realism · Upper 2F/3F", zones["LOC05"].permanent);
            var realR = Group("Realism · Upper 2F/3F (R)", zones["LOC05"].real);
            var repB = Group("Realism · Upper 2F/3F (B)", zones["LOC05"].report);

            // --- LOC05 (2F Khu B: x=[-3.5..7.5], z=[32.1..38.2], y=4.0; keep center overflow sweep x=[2.8..5.2] clear!) ---
            ArchBeam(perm, "LOC05 · Dầm BTCT Tây", new Vector3(0.2f, 7.48f, 35.15f), 6.0f, false);
            ArchBeam(perm, "LOC05 · Dầm BTCT Đông", new Vector3(4.0f, 7.48f, 35.15f), 6.0f, false);
            WallTrimRun(perm, "LOC05 · Nam Tây", 4.0f, true, 32.18f, 1f, -3.4f, 2.8f);
            WallTrimRun(perm, "LOC05 · Bắc Tây", 4.0f, true, 38.12f, -1f, -3.4f, 2.8f);
            PlaceReal("WardLife", "CorkNoticeBoard", perm, new Vector3(0.15f, 5.62f, 32.20f), 180f);
            PlaceReal("ArchMEP", "FireHoseCabinet", perm, new Vector3(-2.15f, 5.24f, 32.20f), 180f);
            PlaceReal("ArchMEP", "WallPosterRules", perm, new Vector3(1.82f, 5.62f, 32.20f), 180f);
            PlaceReal("WardLife", "CrutchesAndStools", perm, new Vector3(-2.90f, 4.0f, 32.95f), 145f);
            PlaceReal("WardLife", "PottedIndoorPalm", perm, new Vector3(-2.85f, 4.0f, 37.65f), 30f);
            PlaceReal("WardLife", "WetFloorAndMopSet", repB, new Vector3(6.82f, 4.0f, 33.05f), 120f, pairRB: false);
            PlaceReal("WardLife", "LabCoatRack", perm, new Vector3(2.68f, 4.0f, 39.25f), -90f);
            GroundShadow(perm, "LOC05 Wheelchair", new Vector3(-0.6f, 4.0f, 33.4f), 0.95f, 1.15f);
            Decal("LOC05 · Corridor scuff R", "FloorScuffGrime", new Vector3(1.5f, 4.012f, 35.2f), Vector3.up, 4.8f, 2.8f, 0.14f, realR, 0.56f, 6f);
            Decal("LOC05 · Ceiling leak R", "CH01_CeilingLeakStain", new Vector3(-0.8f, 7.58f, 35.1f), Vector3.down, 2.4f, 1.9f, 0.14f, realR, 0.72f, 15f);

            // --- LOC06 (2F Phòng trực Khu B: x=[2.6..5.4], z=[38.2..47.1], y=4.0) ---
            WallTrimRun(perm, "LOC06 · Đông", 4.0f, false, 5.32f, -1f, 38.4f, 44.1f);
            PlaceReal("ArchMEP", "WallPosterER", perm, new Vector3(5.32f, 5.66f, 41.20f), 90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", perm, new Vector3(5.30f, 6.96f, 41.20f), 90f);
            PlaceReal("AdminArchive", "SpilledFoldersFloor", realR, new Vector3(3.15f, 4.0f, 43.35f), 40f, pairRB: false, forceAged: true);

            // --- LOC07 (3F Kho Hồ sơ: x=[-3.5..3.5], z=[29.5..38.5], y=8.0 — transform from bare box to crammed archive!) ---
            ArchBeam(perm, "LOC07 · Dầm BTCT Nam", new Vector3(0.0f, 11.18f, 32.0f), 6.9f, true);
            ArchBeam(perm, "LOC07 · Dầm BTCT Bắc", new Vector3(0.0f, 11.18f, 36.0f), 6.9f, true);
            WallTrimRun(perm, "LOC07 · Nam", 8.0f, true, 29.58f, 1f, -3.4f, 3.4f);
            WallTrimRun(perm, "LOC07 · Bắc", 8.0f, true, 38.42f, -1f, -3.4f, 3.4f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", perm, new Vector3(-2.55f, 8.0f, 30.25f), 176f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", perm, new Vector3(-0.25f, 8.0f, 30.25f), 184f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", perm, new Vector3(2.48f, 8.0f, 30.25f), 168f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", perm, new Vector3(-2.45f, 8.0f, 37.82f), 8f);
            PlaceReal("AdminArchive", "ArchiveStepLadder", perm, new Vector3(1.55f, 8.0f, 32.85f), -35f);
            // F-13 fix: moved clear of archive rack (previously clipping at x=-2.85, z=32.15!)
            PlaceReal("AdminArchive", "PedestalStandFan", perm, new Vector3(-1.90f, 8.0f, 30.85f), -135f);
            PlaceReal("WardLife", "CorkNoticeBoard", perm, new Vector3(-1.45f, 9.58f, 29.60f), 180f);
            // Abandoned R-2012 spilled files & dust pools across archive floor!
            PlaceReal("AdminArchive", "SpilledFoldersFloor", realR, new Vector3(-1.85f, 8.0f, 34.15f), 22f, pairRB: false, forceAged: true);
            PlaceReal("AdminArchive", "SpilledFoldersFloor", realR, new Vector3(2.15f, 8.0f, 33.95f), -65f, pairRB: false, forceAged: true);
            GroundShadow(perm, "LOC07 Lectern", new Vector3(-0.6f, 8.0f, 32.2f), 0.95f, 0.78f);
            GroundShadow(perm, "LOC07 BoxesS", new Vector3(-0.25f, 8.0f, 30.25f), 1.15f, 0.75f);
            Decal("LOC07 · Dust floor R", "FloorScuffGrime", new Vector3(0.0f, 8.012f, 34.0f), Vector3.up, 4.4f, 5.2f, 0.14f, realR, 0.64f, 12f);
            Decal("LOC07 · Plaster spall R", "PlasterPeel", new Vector3(-3.46f, 9.6f, 33.4f), Vector3.right, 1.8f, 1.6f, 0.14f, realR, 0.82f);
            var loc07Spot = Lamp("LOC07 Archive Warm Lectern Pool", LightType.Spot, new Vector3(-0.55f, 10.75f, 32.20f), 3.4f, 6.8f, new Color(0.98f, 0.82f, 0.56f), perm);
            loc07Spot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            loc07Spot.spotAngle = 68f;
            loc07Spot.innerSpotAngle = 28f;

            // --- LOC08 (3F Phòng Giám đốc: x=[3.5..8.5], z=[29.5..35.5], y=8.0 — executive Vietnamese hospital office!) ---
            ArchBeam(perm, "LOC08 · Dầm BTCT", new Vector3(6.0f, 11.18f, 32.5f), 4.9f, true);
            WallTrimRun(perm, "LOC08 · Đông", 8.0f, false, 8.42f, -1f, 29.6f, 35.4f);
            WallTrimRun(perm, "LOC08 · Nam", 8.0f, true, 29.58f, 1f, 3.6f, 8.4f);
            WallTrimRun(perm, "LOC08 · Bắc", 8.0f, true, 35.42f, -1f, 3.6f, 8.4f);
            // Framed hospital founding certificates & commendations on east executive wall behind desk!
            PlaceReal("ArchMEP", "WallPosterCert", perm, new Vector3(8.40f, 9.86f, 32.30f), 90f);
            PlaceReal("ArchMEP", "WallPosterCert", perm, new Vector3(8.40f, 9.86f, 33.65f), 90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", perm, new Vector3(6.00f, 10.78f, 35.38f), 0f);
            PlaceReal("WardLife", "PottedIndoorPalm", perm, new Vector3(7.92f, 8.0f, 29.96f), 45f);
            PlaceReal("WardLife", "PottedIndoorPalm", perm, new Vector3(4.08f, 8.0f, 29.96f), -45f);
            PlaceReal("AdminArchive", "PedestalStandFan", perm, new Vector3(4.32f, 8.0f, 30.88f), -140f);
            PlaceReal("WardLife", "LabCoatRack", perm, new Vector3(3.60f, 8.0f, 34.48f), -90f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", perm, new Vector3(7.95f, 8.0f, 31.38f), 90f);
            // Executive desk nameplate, banker's lamp & phone neatly positioned on the EAST clear half of LOC08 desk (x=7.08, clear of binder/AN06/blotter at x=6.73..6.81!)
            PlaceReal("AdminArchive", "DirectorDeskDressing", perm, new Vector3(7.06f, 8.882f, 32.30f), 90f, scale: new Vector3(0.72f, 0.72f, 0.72f));
            GroundShadow(perm, "LOC08 Desk", new Vector3(6.85f, 8.0f, 32.30f), 1.35f, 2.05f);
            GroundShadow(perm, "LOC08 Bookcase", new Vector3(6.20f, 8.0f, 35.18f), 1.65f, 0.65f);
            GroundShadow(perm, "LOC08 Sofa", new Vector3(5.60f, 8.0f, 30.25f), 1.65f, 1.45f);
            Lamp("LOC08 Banker Desk Warm Lamp", LightType.Point, new Vector3(7.05f, 9.35f, 32.62f), 1.85f, 4.2f, new Color(1.0f, 0.78f, 0.44f), perm);
        }

        // =========================================================================================
        // 5. BASEMENT B1 — LOC09 (Technical), LOC10 (Morgue), LOC11 (Ante-C), LOC12 (Wing C)
        // =========================================================================================
        private void DressRealism_Basement_LOC09To12()
        {
            var perm = Group("Realism · B1 Basement", zones["LOC09"].permanent);
            var realR = Group("Realism · B1 (R)", zones["LOC09"].real);
            const float b1 = BasementLevel; // -3.40f

            // --- LOC09 Technical / Mechanical Plant (x=[4.5..10.5], z=[31.1..45.5]) ---
            foreach (float bz in new[] { 34.4f, 38.4f, 42.4f })
                ArchBeam(perm, $"LOC09 · Dầm B1 {bz:0.0}", new Vector3(7.5f, b1 + 2.90f, bz), 5.9f, true, depth: 0.24f, width: 0.24f);
            WallTrimRun(perm, "LOC09 · Đông", b1, false, 10.42f, -1f, 31.3f, 40.8f);
            WallTrimRun(perm, "LOC09 · Tây Nam", b1, false, 4.58f, 1f, 31.3f, 37.8f);
            // Dual floor-standing electrical distribution switchgear cabinets along east wall
            PlaceReal("ArchMEP", "ElectricalSwitchgear", perm, new Vector3(10.02f, b1, 35.15f), 90f);
            PlaceReal("ArchMEP", "ElectricalSwitchgear", perm, new Vector3(10.02f, b1, 36.25f), 90f);
            // Maintenance workbench w/ vise, wrenches, toolbox & oil can along west wall
            PlaceReal("BasementService", "BasementWorkbench", perm, new Vector3(5.05f, b1, 34.10f), -90f);
            // Industrial steel diesel/oil drums & spare galvanized pipes in corners
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", perm, new Vector3(9.55f, b1, 44.35f), 32f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", perm, new Vector3(5.45f, b1, 32.05f), -45f);
            PlaceReal("ArchMEP", "FireHoseCabinet", perm, new Vector3(4.62f, b1 + 1.24f, 43.25f), -90f);
            GroundShadow(perm, "LOC09 Switchgear", new Vector3(10.02f, b1, 35.70f), 0.90f, 2.35f);
            GroundShadow(perm, "LOC09 Workbench", new Vector3(5.05f, b1, 34.10f), 1.05f, 1.95f);
            Decal("LOC09 · Floor seepage", "DampFloor", new Vector3(7.45f, b1 + 0.012f, 38.6f), Vector3.up, 3.6f, 4.8f, 0.14f, perm, 0.72f, 14f);
            Decal("LOC09 · PuddleMirror_Plant", "PuddleMirror", new Vector3(7.25f, b1 + 0.010f, 37.4f), Vector3.up, 2.35f, 1.85f, 0.10f, realR, 0.90f, -18f, 22f);
            Decal("LOC09 · Wall lime spall", "PlasterPeel", new Vector3(4.56f, b1 + 1.55f, 36.4f), Vector3.right, 1.9f, 1.7f, 0.14f, realR, 0.84f);
            Decal("LOC09 · PlasterCrumb_W", "PlasterCrumbScatter", new Vector3(4.94f, b1 + 0.009f, 36.4f), Vector3.up, 1.55f, 0.92f, 0.09f, realR, 0.90f, 90f, 22f);
            Decal("LOC09 · Baseboard moss", "MossDamp", new Vector3(10.42f, b1 + 0.36f, 39.2f), Vector3.left, 2.8f, 0.75f, 0.14f, realR, 0.80f);
            Decal("LOC09 · WindDrift_SE", "CornerWindDrift", new Vector3(9.85f, b1 + 0.009f, 32.1f), Vector3.up, 1.35f, 1.35f, 0.09f, realR, 0.88f, 180f, 22f);
            Lamp("LOC09 Technical Bulkhead Amber", LightType.Point, new Vector3(7.50f, b1 + 2.55f, 35.8f), 2.6f, 8.8f, new Color(0.92f, 0.74f, 0.46f), perm);

            // --- LOC10 Morgue (x=[-1.5..4.5], z=[36..42]) — cold clinical forensic realism! ---
            ArchBeam(perm, "LOC10 · Dầm B1", new Vector3(1.5f, b1 + 2.90f, 39.0f), 5.8f, true, depth: 0.22f);
            // Overhead articulated surgical lamp directly above the stainless autopsy table (2.15, 40.68)!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_ExamLamp", perm, new Vector3(2.15f, b1 + 2.98f, 40.68f), 0f, pairRB: true, castShadows: false));
            PlaceReal("ClinicalProps", "MayoInstrumentStand", perm, new Vector3(3.55f, b1, 40.65f), 85f);
            PlaceReal("BasementService", "MorguePrepRack", perm, new Vector3(-0.92f, b1, 36.95f), -90f);
            PlaceReal("BasementService", "MorgueGurney", perm, new Vector3(0.28f, b1, 41.32f), 90f);
            PlaceReal("ArchMEP", "WallPosterHandwash", perm, new Vector3(4.42f, b1 + 1.54f, 37.35f), 90f);
            PlaceReal("ArchMEP", "WallPosterER", perm, new Vector3(1.65f, b1 + 2.38f, 36.08f), 180f);
            GroundShadow(perm, "LOC10 ColdBank", new Vector3(1.65f, b1, 37.18f), 2.85f, 2.35f);
            GroundShadow(perm, "LOC10 Autopsy", new Vector3(2.15f, b1, 40.68f), 2.45f, 1.15f);
            GroundShadow(perm, "LOC10 Gurney", new Vector3(0.28f, b1, 41.32f), 2.15f, 0.95f);
            Decal("LOC10 · Cold damp floor", "DampFloor", new Vector3(1.85f, b1 + 0.012f, 39.4f), Vector3.up, 3.2f, 2.6f, 0.14f, perm, 0.68f, -12f);
            Decal("LOC10 · PuddleMirror_Autopsy", "PuddleMirror", new Vector3(2.05f, b1 + 0.010f, 39.95f), Vector3.up, 2.25f, 1.75f, 0.10f, realR, 0.92f, 8f, 22f);
            Decal("LOC10 · PovidineSpill_Autopsy", "PovidineSpill", new Vector3(2.82f, b1 + 0.010f, 40.42f), Vector3.up, 0.88f, 0.78f, 0.10f, realR, 0.90f, -24f, 22f);
            Decal("LOC10 · BedDragScuff_Gurney", "BedDragScuff", new Vector3(0.95f, b1 + 0.010f, 40.25f), Vector3.up, 1.55f, 1.75f, 0.09f, realR, 0.84f, 16f, 22f);
            Decal("LOC10 · DoorKickGrime", "DoorKickGrime", new Vector3(4.42f, b1 + 0.34f, 38.95f), Vector3.left, 1.25f, 0.66f, 0.10f, realR, 0.86f, 0f, 22f);
            var autopsySpot = Lamp("LOC10 Autopsy Surgical Spot", LightType.Spot, new Vector3(2.15f, b1 + 2.45f, 40.68f), 4.2f, 6.2f, new Color(0.84f, 0.95f, 0.98f), perm);
            autopsySpot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            autopsySpot.spotAngle = 72f;
            autopsySpot.innerSpotAngle = 32f;

            // --- LOC11 Ante-Wing C (x=[10.5..14.5], z=[39..45]; keep AP12/Mirror/G06 clear!) ---
            PlaceReal("ArchMEP", "FireHoseCabinet", perm, new Vector3(11.15f, b1 + 1.24f, 44.88f), 0f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", perm, new Vector3(13.80f, b1, 39.85f), 140f, scale: Vector3.one * 0.80f);
            Decal("LOC11 · Soot ceiling", "B1FireSoot", new Vector3(12.5f, b1 + 2.98f, 42.0f), Vector3.down, 3.6f, 3.8f, 0.18f, perm, 0.72f);
            Decal("LOC11 · Damp floor", "DampFloor", new Vector3(12.5f, b1 + 0.012f, 42.6f), Vector3.up, 2.8f, 3.2f, 0.14f, perm, 0.66f, 18f);

            // --- LOC12 Wing C (x=[14.5..34.5], z=[35..49]) — eerie abandoned basement ward ---
            foreach (float bx in new[] { 18.0f, 24.0f, 30.0f })
                ArchBeam(perm, $"LOC12 · Dầm {bx:0}", new Vector3(bx, b1 + 2.90f, 42.0f), 13.8f, false, depth: 0.24f);
            for (int bay = 0; bay < 3; bay++)
            {
                float bx = 18.35f + bay * 6f;
                PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(bx, b1 + 1.38f, 35.12f), 180f, pairRB: false, forceAged: true);
                PlaceReal("ArchMEP", "NurseCallHeadwall", perm, new Vector3(bx, b1 + 1.38f, 48.88f), 0f, pairRB: false, forceAged: true);
                PlaceReal("AdminArchive", "SpilledFoldersFloor", perm, new Vector3(bx, b1, 41.8f + (bay % 2 == 0 ? -1.4f : 1.4f)), bay * 48f, pairRB: false, forceAged: true);
                Decal($"LOC12 · Floor grime {bay}", "FloorScuffGrime", new Vector3(bx, b1 + 0.012f, 42.0f), Vector3.up, 3.6f, 4.4f, 0.14f, perm, 0.70f, bay * 20f);
                // Break empty center aisle of abandoned B1 Wing C ward with clinical props & puddle reflections
                PlaceReal("ClinicalProps", "MayoInstrumentStand", perm, new Vector3(bx + 1.15f, b1, 39.8f + (bay % 2) * 4.4f), 25f + bay * 42f, pairRB: false, forceAged: true);
                PlaceBlenderModel("CTCC_LOC03_WardStool", perm, new Vector3(bx - 1.05f, b1, 44.1f - (bay % 2) * 4.1f), bay * 38f, pairRB: false, forceAged: true, castShadows: false);
                if (bay == 1)
                    PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", perm, new Vector3(23.15f, b1, 43.25f), -52f, pairRB: false, forceAged: true, castShadows: false);
            }
            Decal("LOC12 · PuddleMirror center", "PuddleMirror", new Vector3(25.2f, b1 + 0.010f, 42.2f), Vector3.up, 2.8f, 2.1f, 0.10f, realR, 0.90f, 12f, 22f);
        }

        // =========================================================================================
        // 6. CAMPUS WINGS (K-B Outpatient/Lab, K-C Wards, K-D Trauma/X-Ray, K-E Admin/Hall, K-F Plant)
        // =========================================================================================
        private void DressRealism_CampusWings_KB_To_KF()
        {
            var wingPerm = Group("Realism · Campus Wings", zones["CAMPUS_WINGS"].permanent);
            var wingReal = Group("Realism · Campus Wings (R)", zones["CAMPUS_WINGS"].real);
            var wingRepB = Group("Realism · Campus Wings (B)", zones["CAMPUS_WINGS"].report);

            // -------------------------------------------------------------------------------------
            // A. BLOCK K-B — OUTPATIENT WAITING HALL, PHARMACY, 6 EXAM CLINICS & CLINICAL LAB
            // -------------------------------------------------------------------------------------
            const float kbY1 = 0.31f;
            const float kbY2 = 4.04f;
            // 1F Waiting Hall ceiling beams, fans, fluorescent arrays, planters, noticeboards & wet-floor set!
            foreach (float bz in new[] { -5.2f, -1.2f, 2.4f })
            {
                ArchBeam(wingPerm, $"KB-1F · Dầm {bz:0.0}", new Vector3(-30.0f, 3.66f, bz), 15.4f, true);
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", wingPerm, new Vector3(-34.0f, 3.68f, bz + 1.4f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", wingPerm, new Vector3(-26.0f, 3.68f, bz + 1.4f), 90f, pairRB: true, castShadows: false));
            }
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_CeilingFan", wingPerm, new Vector3(-31.8f, 3.66f, -3.2f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_CeilingFan", wingPerm, new Vector3(-27.8f, 3.66f, 0.6f), 0f, pairRB: true, castShadows: false));
            WallTrimRun(wingPerm, "KB-1F · Bắc Sảnh", kbY1, true, 3.92f, -1f, -37.6f, -31.3f);
            WallTrimRun(wingPerm, "KB-1F · Bắc Sảnh Đông", kbY1, true, 3.92f, -1f, -28.7f, -22.4f);
            PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(-37.66f, kbY1 + 1.62f, -1.6f), -90f);
            PlaceReal("ArchMEP", "WallPosterRules", wingPerm, new Vector3(-37.66f, kbY1 + 1.60f, 1.4f), -90f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(-22.38f, kbY1 + 1.24f, 1.65f), 90f);
            // DEC-WORLD-13: Authentic 2005 wall oscillating fan in open outpatient waiting hall (clear of North slogan banner)
            PlaceLib("LIB-MEP-043", wingPerm, new Vector3(-23.10f, kbY1 + 2.55f, 3.88f), 0f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-37.15f, kbY1, 3.35f), 35f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-22.95f, kbY1, 3.35f), -45f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-27.25f, kbY1, -7.15f), 110f);
            PlaceReal("WardLife", "WetFloorAndMopSet", wingRepB, new Vector3(-36.45f, kbY1, -6.25f), -35f, pairRB: false);
            GroundShadow(wingPerm, "KB Counter Reg", new Vector3(-33.4f, kbY1, 2.2f), 3.8f, 1.4f);
            GroundShadow(wingPerm, "KB Counter Pharm", new Vector3(-25.2f, kbY1, -3.5f), 1.4f, 3.8f);
            Decal("KB-1F · Waiting wear R", "FloorScuffGrime", new Vector3(-30.5f, kbY1 + 0.012f, -2.5f), Vector3.up, 5.2f, 6.4f, 0.14f, wingReal, 0.62f, 8f);
            Decal("KB-1F · Ceiling leak R", "CH01_CeilingLeakStain", new Vector3(-28.0f, 3.74f, -3.2f), Vector3.down, 2.8f, 2.2f, 0.14f, wingReal, 0.72f, 22f);

            // 1F Outpatient Exam Rooms (6 rooms!) — dress EVERY desk, add weight/height scale, Snellen chart, lab coat rack & AC!
            var clinicCenters = new[]
            {
                new Vector3(-34.6f, kbY1, 6.6f), new Vector3(-34.6f, kbY1, 11.9f), new Vector3(-34.6f, kbY1, 17.2f),
                new Vector3(-25.4f, kbY1, 6.6f), new Vector3(-25.4f, kbY1, 11.9f), new Vector3(-25.4f, kbY1, 17.2f),
            };
            for (int i = 0; i < clinicCenters.Length; i++)
            {
                var c = clinicCenters[i];
                bool westSide = c.x < -30f;
                float innerWallX = westSide ? -31.70f : -28.30f;
                float innerYaw = westSide ? 90f : -90f;
                // Doctor desk dressing (BP monitor, stethoscope, open exam logbook, desk lamp, stamps!) on AdminDesk at c+(0, 0.88, 1.45)
                PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, c + new Vector3(0f, 0.882f, 1.45f), 0f);
                // Standing mechanical hospital weight & height scale in front corner!
                PlaceReal("ClinicalProps", "ExamScaleHeight", wingPerm, c + new Vector3(westSide ? 2.15f : -2.15f, 0f, -1.75f), innerYaw);
                // Snellen eye chart + Handwash poster + hanging doctor's white lab coat on partition walls!
                PlaceReal("ArchMEP", "WallPosterSnellen", wingPerm, new Vector3(innerWallX, kbY1 + 1.62f, c.z - 0.85f), innerYaw);
                PlaceReal("WardLife", "LabCoatRack", wingPerm, new Vector3(innerWallX, kbY1, c.z + 1.55f), innerYaw);
                // DEC-WORLD-13: Authentic 2005 Vietnamese wall oscillating fan in outpatient clinics (replaces split AC)
                PlaceLib("LIB-MEP-043", wingPerm, new Vector3(c.x, kbY1 + 2.64f, c.z + 2.55f), 0f);
                GroundShadow(wingPerm, $"KB Clinic Desk {i}", c + new Vector3(0f, 0f, 1.45f), 1.55f, 0.95f);
                GroundShadow(wingPerm, $"KB Clinic Couch {i}", c + new Vector3(westSide ? -1.4f : 1.4f, 0f, -1.1f), 1.15f, 2.25f);
            }

            // 1F Clinical Laboratory (z=[20..27.7]) — transform from 2 lone boxes into a real packed lab!
            ArchBeam(wingPerm, "KB-Lab · Dầm", new Vector3(-30.0f, ClinicalLabBeamY, ClinicalLabBeamZ), 15.4f, true);
            MountFluorescentUnderBeam(wingPerm, new Vector3(-34.6f, ClinicalLabBeamY, ClinicalLabBeamZ), alongX: true);
            MountFluorescentUnderBeam(wingPerm, new Vector3(-25.4f, ClinicalLabBeamY, ClinicalLabBeamZ), alongX: true);
            PlaceReal("ClinicalProps", "LabFridgeAndClutter", wingPerm, new Vector3(-36.4f, kbY1, 20.65f), 180f);
            PlaceReal("ClinicalProps", "LabFridgeAndClutter", wingPerm, new Vector3(-23.6f, kbY1, 20.65f), 180f);
            PlaceReal("ClinicalProps", "MayoInstrumentStand", wingPerm, new Vector3(-26.6f, kbY1, 23.80f), -25f);
            PlaceReal("ClinicalProps", "MayoInstrumentStand", wingPerm, new Vector3(-32.8f, kbY1, 23.80f), 15f);
            PlaceReal("ArchMEP", "WallPosterHandwash", wingPerm, new Vector3(-34.8f, kbY1 + 1.58f, 20.12f), 180f);
            PlaceReal("ArchMEP", "WallPosterER", wingPerm, new Vector3(-25.2f, kbY1 + 1.62f, 20.12f), 180f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(-33.5f, kbY1 + 2.95f, 20.14f), 180f);
            PlaceReal("WardLife", "LabCoatRack", wingPerm, new Vector3(-27.6f, kbY1, 20.14f), 180f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(-37.1f, kbY1, 26.9f), -90f);
            GroundShadow(wingPerm, "KB Lab Bench W", new Vector3(-35.0f, kbY1, 23.8f), 1.05f, 2.65f);
            GroundShadow(wingPerm, "KB Lab Bench E", new Vector3(-25.0f, kbY1, 23.8f), 1.05f, 2.65f);
            GroundShadow(wingPerm, "KB Lab Bench N", new Vector3(-30.0f, kbY1, 26.8f), 2.65f, 1.05f);
            Decal("KB-Lab · Spill R", "DampFloor", new Vector3(-30.0f, kbY1 + 0.012f, 24.4f), Vector3.up, 3.2f, 2.8f, 0.14f, wingReal, 0.62f, -15f);

            // F-06: 2F K-B Specialist Clinics & Corridor — full 3A lived-in dressing, structural beams, trim & R/B contrast!
            foreach (float bz in new[] { 0.8f, 6.2f, 11.6f, 17.0f, 22.4f })
                ArchBeam(wingPerm, $"KB-2F · Dầm {bz:0.0}", new Vector3(-30.0f, kbY2 + 3.58f, bz), 15.2f, true);
            WallTrimRun(wingPerm, "KB-2F · Corr W", kbY2, false, -31.52f, 1f, 0.8f, 23.6f);
            WallTrimRun(wingPerm, "KB-2F · Corr E", kbY2, false, -28.48f, -1f, -7.2f, 23.6f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(-28.50f, kbY2 + 1.24f, 3.2f), 90f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(-31.48f, kbY2 + 1.24f, 16.4f), -90f);
            PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(-28.50f, kbY2 + 1.62f, 9.8f), 90f);
            PlaceReal("ArchMEP", "WallPosterRules", wingPerm, new Vector3(-31.48f, kbY2 + 1.60f, 6.8f), -90f);
            PlaceReal("ArchMEP", "WallPosterHandwash", wingPerm, new Vector3(-28.50f, kbY2 + 1.60f, 14.5f), 90f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-29.05f, kbY2, 23.2f), 32f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-31.05f, kbY2, 1.4f), -25f);
            PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(-28.95f, kbY2, 12.6f), 90f);
            Decal("KB-2F · Corr Wear R", "FloorScuffGrime", new Vector3(-30.0f, kbY2 + 0.012f, 10.5f), Vector3.up, 2.8f, 16.0f, 0.14f, wingReal, 0.58f, 4f);
            Decal("KB-2F · Corr Spilled R", "WaterRun", new Vector3(-31.50f, kbY2 + 1.60f, 13.8f), Vector3.right, 1.1f, 2.0f, 0.14f, wingReal, 0.72f);
            float[] kb2EastZ = { -4.4f, 2.1f, 8.7f, 15.3f, 21.4f };
            for (int ei = 0; ei < kb2EastZ.Length; ei++)
            {
                float cz = kb2EastZ[ei];
                PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(-25.0f, kbY2 + 0.882f, cz), -90f);
                PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-25.0f, kbY2 + 0.882f, cz + 0.36f), -90f);
                PlaceReal("ArchMEP", "WallPosterSnellen", wingPerm, new Vector3(-28.28f, kbY2 + 1.62f, cz - 0.85f), -90f);
                PlaceReal("WardLife", "LabCoatRack", wingPerm, new Vector3(-28.28f, kbY2, cz + 1.65f), -90f);
                PlaceLib("LIB-MEP-043", wingPerm, new Vector3(-22.45f, kbY2 + 2.60f, cz), 90f);
                GroundShadow(wingPerm, $"KB-2F EDesk {ei}", new Vector3(-25.0f, kbY2, cz), 0.95f, 1.65f);
            }
            float[] kb2WestZ = { 2.1f, 8.7f, 15.3f, 21.4f };
            for (int wi = 0; wi < kb2WestZ.Length; wi++)
            {
                float cz = kb2WestZ[wi];
                PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(-33.4f, kbY2 + 0.882f, cz + 1.45f), 0f);
                PlaceReal("ClinicalProps", "ExamScaleHeight", wingPerm, new Vector3(-32.25f, kbY2, cz - 1.55f), 90f);
                PlaceLib("LIB-CLIN-015", wingPerm, new Vector3(-35.25f, kbY2, cz + 0.15f), -135f);
                PlaceReal("ArchMEP", wi == 0 ? "WallPosterXRay" : "WallPosterHandwash", wingPerm, new Vector3(-31.72f, kbY2 + 1.62f, cz - 0.95f), 90f);
                PlaceLib("LIB-MEP-043", wingPerm, new Vector3(-37.55f, kbY2 + 2.60f, cz), -90f);
                if (wi == 1)
                    PlaceLib("LIB-CLIN-016", wingPerm, new Vector3(-36.45f, kbY2, cz + 0.75f), -35f);
                else if (wi == 3)
                    PlaceLib("LIB-HYGN-004", wingPerm, new Vector3(-32.35f, kbY2, cz + 1.60f), 90f);
                GroundShadow(wingPerm, $"KB-2F WCouch {wi}", new Vector3(-35.6f, kbY2, cz - 0.8f), 1.15f, 2.25f);
            }

            // -------------------------------------------------------------------------------------
            // B. BLOCK K-C — 3-STORY INPATIENT WARD BLOCK (1F-3F Wards & Nursing Corridors)
            // -------------------------------------------------------------------------------------
            float[] kcFloors = { 0.30f, 4.04f, 8.04f };
            for (int f = 0; f < kcFloors.Length; f++)
            {
                float fy = kcFloors[f];
                // Overhead structural beams along 3.0m north corridor (high at +3.45m, zero corridor clearance collision!)
                foreach (float bx in new[] { 25.2f, 30.8f, 36.4f, 42.0f })
                {
                    var beamCenter = new Vector3(bx, fy + 3.48f, 65.4f);
                    ArchBeam(wingPerm, $"KC-F{f + 1} · Dầm {bx:0}", beamCenter, 4.8f, false);
                    MountFluorescentUnderBeam(wingPerm, beamCenter, alongX: false);
                }
                // Nursing station desk dressing, corkboard, fire hose cabinet, scale & wet floor sign
                PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(35.0f, fy + 0.882f, 66.85f), 180f);
                PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(23.5f, fy + 1.24f, 63.10f), 180f);
                PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(33.55f, fy + 1.62f, 67.68f), 0f);
                PlaceReal("ClinicalProps", "ExamScaleHeight", wingPerm, new Vector3(38.9f, fy, 67.35f), 0f);
                PlaceReal("WardLife", "WetFloorAndMopSet", wingRepB, new Vector3(42.8f, fy, 67.15f), 30f, pairRB: false);
                // F-06: Break empty K-C wide corridors & blank dayhall walls with boards, water cooler, palms & trim!
                WallTrimRun(wingPerm, $"KC-F{f + 1} · CorrN", fy, true, 67.74f, -1f, 22.6f, 44.5f);
                PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(26.8f, fy + 1.62f, 67.68f), 0f);
                PlaceReal("ArchMEP", "WallPosterRules", wingPerm, new Vector3(41.2f, fy + 1.60f, 67.68f), 0f);
                PlaceLib("LIB-HYGN-020", wingPerm, new Vector3(31.2f, fy, 67.25f), 0f);
                PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(23.1f, fy, 67.20f), 30f + f * 24f);
                PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(44.1f, fy, 67.20f), -40f);
                // Decorate blank corridor divider face (x=27.92/33.54/39.16 facing open dayhall!) so kc1-dayhall-diag isn't plain white!
                PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(28.04f, fy + 1.62f, 59.5f), -90f);
                PlaceReal("ArchMEP", "WallPosterHandwash", wingPerm, new Vector3(33.66f, fy + 1.58f, 59.5f), -90f);
                PlaceReal("ArchMEP", "WallPosterER", wingPerm, new Vector3(39.28f, fy + 1.62f, 59.5f), -90f);
                Decal($"KC-F{f + 1} · Corr Wear R", "FloorScuffGrime", new Vector3(34.5f, fy + 0.012f, 65.1f), Vector3.up, 18.0f, 2.4f, 0.14f, wingReal, 0.54f, f * 5f);
                GroundShadow(wingPerm, $"KC-F{f + 1} NurseDesk", new Vector3(35.0f, fy, 66.85f), 1.65f, 0.95f);
                if (f == 0)
                    Lamp("KC-F1 Nurse Desk Warm Lamp B", LightType.Point, new Vector3(35.2f, fy + 1.48f, 66.75f), 1.55f, 5.2f, new Color(1.0f, 0.86f, 0.62f), wingRepB);

                // Dress the 4 measured wards per floor with bedside clutter, family totes, IV drips, posters & headwalls!
                var kcX = new[] { 22.30f, 27.92f, 33.54f, 39.16f };
                for (int w = 0; w < kcX.Length; w++)
                {
                    float x0 = kcX[w], x1 = x0 + 5.62f;
                    float cx = (x0 + x1) * 0.5f;
                    // Ward rules poster & AC unit on north divider wall of ward
                    PlaceReal("ArchMEP", "WallPosterRules", wingPerm, new Vector3(x0 + 1.15f, fy + 1.56f, 51.55f), 0f);
                    PlaceReal("ArchMEP", "NurseCallHeadwall", wingPerm, new Vector3(x0 + 0.14f, fy + 1.38f, 47.62f), -90f);
                    PlaceReal("ArchMEP", "NurseCallHeadwall", wingPerm, new Vector3(x1 - 0.14f, fy + 1.38f, 47.62f), 90f);
                    if (f == 0 || f == 1 || (f == 2 && w % 2 == 0))
                    {
                        PlaceReal("WardLife", "PatientBedsideClutter", wingRepB, new Vector3(x0 + 0.42f, fy + 0.785f, 48.35f + (w % 2) * 0.45f), -90f, pairRB: false);
                        PlaceReal("WardLife", "FamilyCareCluster", wingRepB, new Vector3(x0 + 1.45f + (w % 2) * 0.35f, fy, 46.85f), 160f + w * 18f, pairRB: false);
                        PlaceReal("ClinicalProps", "IVSalineDrip", wingRepB, new Vector3(cx - 0.4f + (f - 1) * 0.25f, fy + 1.98f, 49.0f), w * 25f, pairRB: false);
                    }
                    if ((f + w) % 3 == 0)
                        PlaceLib("LIB-CLIN-013", wingPerm, new Vector3(cx + 0.45f, fy, 49.85f), 15f + w * 16f);
                    else if ((f + w) % 3 == 1)
                        PlaceLib("LIB-CLIN-015", wingPerm, new Vector3(cx - 0.65f, fy, 48.10f), -135f);
                    else
                        PlaceReal("WardLife", "CrutchesAndStools", wingPerm, new Vector3(x1 - 0.55f, fy, 50.85f), 120f + w * 22f);
                    Decal($"KC-F{f + 1}W{w + 1} · Wear R", "FloorScuffGrime", new Vector3(cx, fy + 0.012f, 49.0f), Vector3.up, 2.2f, 3.8f, 0.14f, wingReal, 0.52f, w * 12f);
                }
            }

            // -------------------------------------------------------------------------------------
            // C. BLOCK K-D — EMERGENCY TRIAGE, TRAUMA BAY, MINOR SURGERY, X-RAY & DARKROOM
            // -------------------------------------------------------------------------------------
            const float kdY = 0.20f;
            foreach (float bx in new[] { 21.4f, 26.8f, 32.2f, 38.6f })
                ArchBeam(wingPerm, $"KD · Dầm {bx:0.0}", new Vector3(bx, 4.02f, 23.0f), 17.2f, false);
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", wingPerm, new Vector3(28.0f, 4.04f, 17.8f), 90f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", wingPerm, new Vector3(33.2f, 4.04f, 17.8f), 90f, pairRB: true, castShadows: false));
            MountFluorescentUnderBeam(wingPerm, new Vector3(38.6f, 4.02f, 23.2f), alongX: false);

            // KD-01 Triage Desk dressing + Corkboard + Palm + Wet floor sign
            PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(38.2f, kdY + 0.882f, 25.4f), 0f);
            PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(38.8f, kdY + 1.66f, 26.70f), 0f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(41.8f, kdY, 19.8f), -50f);
            PlaceReal("WardLife", "WetFloorAndMopSet", wingRepB, new Vector3(41.4f, kdY, 26.1f), 45f, pairRB: false);

            // KD-02 Trauma & Resuscitation Bay — headwalls mounted cleanly on solid interior partitions (never glass!), Mayo stands, suction units, ER poster & AC!
            for (int i = 0; i < 3; i++)
            {
                float tx = 26.4f + i * 3.2f;
                GroundShadow(wingPerm, $"KD Stretcher {i}", new Vector3(tx, kdY, 17.8f), 1.15f, 2.30f);
            }
            PlaceReal("ArchMEP", "NurseCallHeadwall", wingPerm, new Vector3(24.52f, kdY + 1.48f, 16.05f), -90f);
            PlaceReal("ArchMEP", "NurseCallHeadwall", wingPerm, new Vector3(35.28f, kdY + 1.48f, 15.20f), 90f);
            PlaceReal("ClinicalProps", "MayoInstrumentStand", wingPerm, new Vector3(27.55f, kdY, 18.85f), 25f);
            PlaceReal("ClinicalProps", "MayoInstrumentStand", wingPerm, new Vector3(33.85f, kdY, 18.85f), -32f);
            PlaceReal("ClinicalProps", "WallSuctionSet", wingPerm, new Vector3(25.25f, kdY, 16.50f), -90f);
            PlaceReal("ClinicalProps", "WallSuctionSet", wingPerm, new Vector3(34.65f, kdY, 16.50f), 90f);
            PlaceReal("ArchMEP", "WallPosterER", wingPerm, new Vector3(24.52f, kdY + 1.68f, 17.8f), -90f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(24.52f, kdY + 1.24f, 25.6f), -90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(30.0f, kdY + 3.22f, 27.30f), 0f);
            Decal("KD-Trauma · Grime R", "FloorScuffGrime", new Vector3(29.8f, kdY + 0.012f, 18.2f), Vector3.up, 5.8f, 4.4f, 0.14f, wingReal, 0.65f, 5f);
            Decal("KD-Trauma · Drain stain", "DrainStain", new Vector3(29.6f, kdY + 0.012f, 17.8f), Vector3.up, 2.6f, 2.0f, 0.14f, wingReal, 0.55f);

            // KD-04 Minor Surgery — Mayo stand, vacuum suction, handwash & ER posters, lab coat rack, AC & surgical spotlight!
            PlaceReal("ClinicalProps", "MayoInstrumentStand", wingPerm, new Vector3(27.2f, kdY, 29.8f), -40f);
            PlaceReal("ClinicalProps", "WallSuctionSet", wingPerm, new Vector3(25.5f, kdY, 30.8f), -90f);
            PlaceReal("ArchMEP", "WallPosterHandwash", wingPerm, new Vector3(35.30f, kdY + 1.56f, 28.05f), 90f);
            PlaceReal("ArchMEP", "WallPosterER", wingPerm, new Vector3(24.55f, kdY + 1.68f, 28.60f), -90f);
            PlaceReal("WardLife", "LabCoatRack", wingPerm, new Vector3(24.55f, kdY, 30.6f), -90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(35.28f, kdY + 3.15f, 29.50f), 90f);
            GroundShadow(wingPerm, "KD MinorSurg Couch", new Vector3(28.5f, kdY, 29.8f), 2.15f, 1.05f);
            GroundShadow(wingPerm, "KD PrepCabinet", new Vector3(32.87f, kdY, 31.26f), 1.32f, 0.72f);
            var surgSpot = Lamp("KD MinorSurg Surgical Spot B", LightType.Spot, new Vector3(28.5f, kdY + 3.15f, 29.8f), 5.4f, 7.2f, new Color(0.92f, 0.98f, 0.96f), wingRepB);
            surgSpot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            surgSpot.spotAngle = 68f;

            // KD-05 X-Ray Room & Wet Film Darkroom!
            PlaceReal("ClinicalProps", "XRayLeadApronRack", wingPerm, new Vector3(38.8f, kdY, 19.10f), 0f);
            PlaceReal("ArchMEP", "WallPosterXRay", wingPerm, new Vector3(35.52f, kdY + 1.64f, 18.25f), -90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(39.0f, kdY + 3.22f, 19.08f), 0f);
            PlaceReal("WardLife", "CrutchesAndStools", wingPerm, new Vector3(36.3f, kdY, 14.85f), 140f);
            GroundShadow(wingPerm, "KD XRay Table", new Vector3(38.8f, kdY, 16.6f), 2.85f, 1.85f);
            // F-12: Wet Film Darkroom 3-Tank Developing Station + illuminated 4-bay X-ray film viewer + cool viewing glow!
            PlaceReal("ClinicalProps", "DarkroomTankAndRack", wingPerm, new Vector3(38.8f, kdY, 27.45f), 180f);
            PlaceLib("LIB-CLIN-034", wingPerm, new Vector3(38.8f, kdY + 1.56f, 27.15f), 180f);
            Lamp("KD Darkroom Viewbox Cool Glow", LightType.Point, new Vector3(38.8f, kdY + 1.56f, 27.85f), 1.4f, 4.2f, new Color(0.68f, 0.88f, 0.96f), wingPerm);
            PlaceReal("ArchMEP", "WallPosterXRay", wingPerm, new Vector3(35.52f, kdY + 1.62f, 30.65f), -90f);

            // -------------------------------------------------------------------------------------
            // D. BLOCK K-E — ADMINISTRATION OFFICES & 2F HOSPITAL BRIEFING HALL (HỘI TRƯỜNG GIAO BAN)
            // -------------------------------------------------------------------------------------
            const float keY1 = 0.30f;
            const float keY2 = 4.04f;
            foreach (float bz in new[] { 44.5f, 49.0f, 53.5f })
                ArchBeam(wingPerm, $"KE-2F · Dầm {bz:0.0}", new Vector3(-33.0f, 7.64f, bz), 13.4f, true);
            foreach (float fz in new[] { 45.2f, 50.8f })
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_CeilingFan", wingPerm, new Vector3(-33.0f, 7.64f, fz), 0f, pairRB: true, castShadows: false));
            // Raised stage conference presidium table draped in green baize + framed hospital certificates + palms + stand fans!
            PlaceReal("AdminArchive", "ConferenceTableSet", wingPerm, new Vector3(-33.6f, keY2 + 0.36f, 54.65f), 0f);
            PlaceReal("ArchMEP", "WallPosterCert", wingPerm, new Vector3(-36.4f, keY2 + 2.18f, 57.38f), 0f);
            PlaceReal("ArchMEP", "WallPosterCert", wingPerm, new Vector3(-29.6f, keY2 + 2.18f, 57.38f), 0f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-38.2f, keY2, 53.2f), 25f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-27.8f, keY2, 53.2f), -25f);
            PlaceReal("AdminArchive", "PedestalStandFan", wingPerm, new Vector3(-39.1f, keY2, 47.6f), -95f);
            PlaceReal("AdminArchive", "PedestalStandFan", wingPerm, new Vector3(-26.9f, keY2, 47.6f), 95f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(-39.62f, keY2 + 3.05f, 49.8f), -90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(-26.38f, keY2 + 3.05f, 49.8f), 90f);
            // F-06: Two fully dressed Deputy Director Executive Offices (matching LOC08 quality!)
            PlaceReal("AdminArchive", "DirectorDeskDressing", wingPerm, new Vector3(-29.5f, keY2 + 0.882f, 60.2f), 0f);
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-29.95f, keY2 + 0.882f, 60.2f), 0f);
            PlaceLib("LIB-ADMN-035", wingPerm, new Vector3(-31.3f, keY2 + 0.44f, 58.65f), 0f);
            PlaceReal("ArchMEP", "WallPosterCert", wingPerm, new Vector3(-26.38f, keY2 + 1.72f, 60.2f), 90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(-29.5f, keY2 + 3.05f, 62.58f), 180f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-26.85f, keY2, 59.3f), -35f);
            PlaceReal("AdminArchive", "PedestalStandFan", wingPerm, new Vector3(-32.2f, keY2, 61.5f), -125f);
            Lamp("KE-2F Deputy East Banker Lamp", LightType.Point, new Vector3(-29.2f, keY2 + 1.38f, 60.2f), 1.6f, 4.5f, new Color(1.0f, 0.80f, 0.46f), wingRepB);

            PlaceReal("AdminArchive", "DirectorDeskDressing", wingPerm, new Vector3(-36.5f, keY2 + 0.882f, 61.1f), 0f);
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-36.95f, keY2 + 0.882f, 61.1f), 0f);
            PlaceLib("LIB-ADMN-035", wingPerm, new Vector3(-36.5f, keY2 + 0.44f, 59.1f), 180f);
            PlaceReal("ArchMEP", "WallPosterCert", wingPerm, new Vector3(-33.12f, keY2 + 1.72f, 60.0f), 90f);
            PlaceReal("ArchMEP", "ACIndoorUnit", wingPerm, new Vector3(-36.5f, keY2 + 3.05f, 62.58f), 180f);
            PlaceReal("WardLife", "PottedIndoorPalm", wingPerm, new Vector3(-39.05f, keY2, 58.3f), 30f);
            PlaceReal("AdminArchive", "PedestalStandFan", wingPerm, new Vector3(-33.8f, keY2, 58.4f), 135f);
            Lamp("KE-2F Deputy West Banker Lamp", LightType.Point, new Vector3(-36.2f, keY2 + 1.38f, 61.1f), 1.6f, 4.5f, new Color(1.0f, 0.80f, 0.46f), wingRepB);
            WallTrimRun(wingPerm, "KE-2F · Deputy N", keY2, true, 62.56f, -1f, -39.5f, -26.5f);
            Lamp("KE-2F Stage Warm Wash B", LightType.Point, new Vector3(-33.0f, keY2 + 2.85f, 55.6f), 2.8f, 9.5f, new Color(1.0f, 0.88f, 0.68f), wingRepB);
            // F-03 fix: K-E 1F Admin desks & KHTH KE-102 dressing (NEVER place floating DoctorDeskCluster under the SW stair!)
            PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(-35.65f, keY1 + 0.882f, 45.2f), 90f, scale: Vector3.one * 0.85f);
            PlaceLib("LIB-ADMN-032", wingPerm, new Vector3(-35.65f, keY1 + 0.882f, 45.55f), 90f);
            PlaceReal("WardLife", "CorkNoticeBoard", wingPerm, new Vector3(-36.90f, keY1 + 1.58f, 45.2f), -90f);
            WallTrimRun(wingPerm, "KE-1F · Corr W", keY1, false, -34.42f, 1f, 41.6f, 62.4f);
            WallTrimRun(wingPerm, "KE-1F · Corr E", keY1, false, -31.58f, -1f, 41.6f, 62.4f);
            foreach (float oz in new[] { 44.8f, 51.8f })
            {
                PlaceReal("AdminArchive", "DirectorDeskDressing", wingPerm, new Vector3(-28.8f, keY1 + 0.882f, oz), -90f, scale: Vector3.one * 0.85f);
                if (oz > 49.0f)
                    PlaceReal("ClinicalProps", "DoctorDeskCluster", wingPerm, new Vector3(-37.2f, keY1 + 0.882f, oz), 90f, scale: Vector3.one * 0.85f);
            }
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(-35.2f, keY1, 61.5f), 0f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(-27.2f, keY1, 61.5f), 0f);
            PlaceReal("AdminArchive", "ArchiveStepLadder", wingPerm, new Vector3(-33.0f, keY1, 59.5f), 180f);

            // -------------------------------------------------------------------------------------
            // E. BLOCK K-F — LOGISTICS PLANT (Boiler, Generator, Laundry, Kitchen & Supply Store)
            // -------------------------------------------------------------------------------------
            const float kfY = 0.16f;
            foreach (float bz in new[] { 62.5f, 66.0f, 69.5f })
                ArchBeam(wingPerm, $"KF · Dầm {bz:0.0}", new Vector3(-2.0f, 3.78f, bz), 23.2f, true);
            // Bay 1: Boiler & 150kVA Diesel Generator — Switchgear, Workshop Bench, Fuel Drums & Fire Cabinet!
            PlaceReal("ArchMEP", "ElectricalSwitchgear", wingPerm, new Vector3(-13.25f, kfY, 65.4f), -90f);
            PlaceReal("BasementService", "BasementWorkbench", wingPerm, new Vector3(-7.68f, kfY, 67.4f), 90f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", wingPerm, new Vector3(-12.45f, kfY, 60.4f), 25f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", wingPerm, new Vector3(-8.45f, kfY, 71.6f), 140f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(-7.42f, kfY + 1.24f, 64.2f), 90f);
            GroundShadow(wingPerm, "KF Generator", new Vector3(-10.8f, kfY, 62.8f), 2.85f, 1.45f);
            GroundShadow(wingPerm, "KF Boiler", new Vector3(-11.2f, kfY, 68.5f), 1.65f, 2.75f);
            Decal("KF-Plant · Oil seepage", "DampFloor", new Vector3(-10.6f, kfY + 0.012f, 65.6f), Vector3.up, 3.8f, 4.6f, 0.14f, wingPerm, 0.68f, 12f);

            // Bay 2: Hospital Laundry — Rolling Garment Rack of White Coats & Scrubs + Wet Floor Mop Set + Wall Rules + Folded Linen!
            PlaceReal("BasementService", "LaundryRackSet", wingPerm, new Vector3(-2.45f, kfY, 62.65f), 12f);
            PlaceLib("LIB-SERV-019", wingPerm, new Vector3(-6.45f, kfY, 69.85f), -90f);
            PlaceReal("WardLife", "WetFloorAndMopSet", wingRepB, new Vector3(-5.85f, kfY, 63.85f), -35f, pairRB: false);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(-7.04f, kfY + 1.24f, 64.2f), -90f);
            PlaceReal("ArchMEP", "WallPosterRules", wingPerm, new Vector3(-7.08f, kfY + 1.56f, 65.6f), -90f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(-1.45f, kfY, 71.2f), 90f);
            GroundShadow(wingPerm, "KF LinenCart", new Vector3(-6.58f, kfY, 67.03f), 0.78f, 0.68f);
            Decal("KF-Laundry · Wet drain", "DrainStain", new Vector3(-4.1f, kfY + 0.012f, 67.4f), Vector3.up, 3.4f, 3.2f, 0.14f, wingPerm, 0.64f);

            // Bay 3: Central Hospital Kitchen — Overhead Stainless Exhaust Hoods, Rice Sacks, Produce Crates, Meal Trays & Supply Racks!
            PlaceReal("BasementService", "KitchenStationSet", wingPerm, new Vector3(1.80f, kfY, 68.80f), 0f);
            PlaceReal("BasementService", "KitchenStationSet", wingPerm, new Vector3(2.20f, kfY, 63.40f), 180f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(4.35f, kfY, 69.60f), 90f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(0.05f, kfY, 71.25f), -90f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", wingPerm, new Vector3(4.25f, kfY, 60.45f), 18f);
            PlaceReal("ArchMEP", "WallPosterHandwash", wingPerm, new Vector3(-0.68f, kfY + 1.58f, 66.2f), -90f);
            PlaceReal("ArchMEP", "FireHoseCabinet", wingPerm, new Vector3(5.08f, kfY + 1.24f, 63.2f), 90f);
            GroundShadow(wingPerm, "KF Kettle N", new Vector3(1.80f, kfY, 68.80f), 2.25f, 1.15f);
            GroundShadow(wingPerm, "KF Kettle S", new Vector3(2.20f, kfY, 63.40f), 2.25f, 1.15f);
            Decal("KF-Kitchen · Floor wear", "FloorScuffGrime", new Vector3(2.1f, kfY + 0.012f, 66.1f), Vector3.up, 3.4f, 5.2f, 0.14f, wingReal, 0.60f, -6f);

            // Bay 4: Medical Supply Store — Extra Archive/Supply Box Stacks, Drums & Grounding
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(6.25f, kfY, 72.1f), 0f);
            PlaceReal("AdminArchive", "ArchiveBoxStack", wingPerm, new Vector3(9.05f, kfY, 64.2f), 90f);
            PlaceReal("BasementService", "IndustrialDrumsAndPipes", wingPerm, new Vector3(6.15f, kfY, 60.4f), -25f);
            GroundShadow(wingPerm, "KF StockShelf", new Vector3(8.26f, kfY, 72.44f), 1.15f, 0.68f);

            // Calibrated local B-shift practical fill lights for K-F bays (replaces dark corners!)
            Lamp("KF Boiler & Generator Warm Plant B", LightType.Point, new Vector3(-10.5f, kfY + 3.0f, 65.8f), 3.4f, 11.5f, new Color(0.96f, 0.86f, 0.66f), wingRepB);
            Lamp("KF Laundry Cool Tube B", LightType.Point, new Vector3(-4.0f, kfY + 3.0f, 66.5f), 3.6f, 11.0f, new Color(0.88f, 0.96f, 0.90f), wingRepB);
            Lamp("KF Kitchen Cool Tube B", LightType.Point, new Vector3(2.1f, kfY + 3.0f, 66.0f), 3.8f, 11.5f, new Color(0.90f, 0.96f, 0.90f), wingRepB);
            Lamp("KF Supply Store Tube B", LightType.Point, new Vector3(7.6f, kfY + 3.0f, 68.5f), 3.2f, 10.5f, new Color(0.92f, 0.94f, 0.84f), wingRepB);
        }
    }
}
