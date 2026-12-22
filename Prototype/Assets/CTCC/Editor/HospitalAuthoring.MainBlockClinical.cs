using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-11 / TASK030-O · Complete 4-Level Main Hospital Block (K-A — Nhà chính 1987)
        /// Clinical Unit, Infrastructure & Detail Investment.
        ///
        /// Transforms ALL 4 floors of Main Block K-A (B1 -3.40m, 1F ±0.00m, 2F +4.00m, 3F +8.00m)
        /// into an authentic, fully equipped Vietnamese district inpatient clinical block compliant with:
        ///   - TCVN 4470:2012 & TCVN 9213:2012 (R95: Injection/Dressing room, Nurse Station, Sluice Room,
        ///     Clean Linen Store, Doctor Duty, 32-bed 2F General Internal Medicine unit, 3F Briefing/Archive/On-call)
        ///   - QĐ 1895/1997/QĐ-BYT & QĐ 2032/1999/QĐ-BYT (R96: Duty medicine cupboard w/ Poison A-B lockbox,
        ///     bedhead vitals charts, patient records rack, 4-bay X-ray briefing viewbox, 24/24 staff duty)
        ///   - TT 08/1999/TT-BYT (R97: 1999-era anaphylaxis emergency protocol & shock kit)
        ///   - TCVN 8022-1:2009 / ISO 7396-1 (R98: Medical gas O2/VAC/AIR Zone Valve Box, color-coded overhead
        ///     copper pipes, 16-ward Nurse Call Master Station + over-door corridor dome lights)
        ///   - TT 18/2009/TT-BYT & QĐ 3671/2012/QĐ-BYT (R99: Sluice hopper, bedpan rack + Cloramin B 0.5% tub,
        ///     3-color mop rack, elbow-lever sanitizer & glove/mask wall stations, strict clean/dirty separation)
        ///   - TCVN 2622:1995 & stretcher safety (R100: Twin-spot emergency lights, corridor convex mirrors,
        ///     floor distribution panels, K-A floor escape map, stretcher elevator rules).
        ///
        /// Strictly preserves 100% locked LOC01–LOC12 coordinates, pads AP00–AP13, anchors AN01–AN08,
        /// Bed 4 alcove purity (DEC-V361-CH01-01), P.102 sweeps, 72/72 VerifyHospitalDimensions,
        /// VerifyHospitalInteriorDetails, S1/S2/S3 staircases, E05b pit, G01–G08, and Save v7.
        /// </summary>
        private void BuildMainBlockClinicalOverhaul()
        {
            if (!art || !multiScene) return;

            var wingPerm = Group("MainBlock K-A · Clinical Architecture & Equipment", zones["CAMPUS_WINGS"].permanent);
            var wingReal = Group("MainBlock K-A · Real 2012 (R)", zones["CAMPUS_WINGS"].real);
            var wingRepB = Group("MainBlock K-A · Operational 2005 (B)", zones["CAMPUS_WINGS"].report);

            BuildMainBlock_1F_WestAndSupport(wingPerm, wingReal, wingRepB);
            BuildMainBlock_1F_NorthAndEast(wingPerm, wingReal, wingRepB);
            BuildMainBlock_1F_CoreMicroInfra();
            BuildMainBlock_2F_CompleteClinicalUnit(wingPerm, wingReal, wingRepB);
            BuildMainBlock_3F_AdminBriefingArchiveOnCall(wingPerm, wingReal, wingRepB);
            BuildMainBlock_B1_InfraAndMorgueHygiene();
        }

        // =========================================================================================
        // REUSABLE CLINICAL ASSEMBLY HELPERS (PlaceLib orientation: yaw=0 South, 180 North, 90 West, -90 East)
        // =========================================================================================
        private void PlaceClinicalWashStation(Transform perm, Transform repB, Vector3 wallPos, float yaw, bool addHandwashPoster = true, bool addBin = true)
        {
            PlaceLib("LIB-HYGN-001", perm, wallPos, yaw);
            Quaternion rot = Quaternion.Euler(0f, 180f + yaw, 0f);
            PlaceLib("LIB-HYGN-002", repB, wallPos + rot * new Vector3(-0.39f, 0.973f, 0.03f), yaw, pairRBOverride: false);
            if (addBin)
                PlaceLib("LIB-HYGN-003", perm, wallPos + rot * new Vector3(0.46f, 0.004f, 0.24f), yaw + 14f);
            if (addHandwashPoster)
                PlaceLib("LIB-MEP-022", perm, wallPos + rot * new Vector3(-0.74f, 1.54f, 0.02f), yaw);
            GroundShadow(perm, "WashSink", wallPos + rot * new Vector3(0f, 0f, 0.24f), 0.72f, 0.52f, yaw);
        }

        private void PlaceClinicalPrepStation(Transform perm, Transform repB, Vector3 wallPos, float yaw, bool withSterilizer = false)
        {
            PlaceLib("LIB-CLIN-018", perm, wallPos, yaw);
            Quaternion rot = Quaternion.Euler(0f, 180f + yaw, 0f);
            PlaceLib("LIB-CLIN-019", repB, wallPos + rot * new Vector3(0.10f, 0.888f, 0.30f), yaw - 8f, pairRBOverride: false);
            if (withSterilizer)
                PlaceLib("LIB-CLIN-017", perm, wallPos + rot * new Vector3(-0.32f, 0.884f, 0.28f), yaw);
            GroundShadow(perm, "PrepCab", wallPos + rot * new Vector3(0f, 0f, 0.28f), 1.24f, 0.62f, yaw);
        }

        private void PlaceClinicalStockBay(Transform perm, Transform repB, Vector3 wallPos, float yaw)
        {
            PlaceLib("LIB-SERV-007", perm, wallPos, yaw);
            PlaceLib("LIB-SERV-008", repB, wallPos, yaw, pairRBOverride: false);
            Quaternion rot = Quaternion.Euler(0f, 180f + yaw, 0f);
            GroundShadow(perm, "StockShelf", wallPos + rot * new Vector3(0f, 0f, 0.24f), 1.02f, 0.54f, yaw);
        }

        private void PlaceClinicalLinenCart(Transform perm, Transform repB, Vector3 floorPos, float yaw)
        {
            PlaceLib("LIB-HYGN-012", perm, floorPos, yaw);
            PlaceLib("LIB-HYGN-013", repB, floorPos, yaw, pairRBOverride: false);
            GroundShadow(perm, "LinenCart", floorPos, 0.72f, 0.60f, yaw);
        }

        private void PlaceClinicalWCStall(Transform perm, Transform repB, Vector3 backWallCenter, float yaw, float floorY, string zoneId, string tag)
        {
            Quaternion rot = Quaternion.Euler(0f, 180f + yaw, 0f);
            PlaceLib("LIB-HYGN-007", perm, backWallCenter + rot * new Vector3(0f, 0.004f, 0.26f), yaw);
            PlaceLib("LIB-HYGN-010", perm, backWallCenter + rot * new Vector3(-0.48f, 0.73f, 0.52f), yaw + 90f);
            Vector3 paperAt = backWallCenter + rot * new Vector3(0.46f, 0.78f, 0.42f);
            PlaceLib("LIB-HYGN-008", perm, paperAt, yaw - 90f);
            PlaceLib("LIB-HYGN-009", repB, paperAt, yaw - 90f, pairRBOverride: false);
            AddEquipmentDrain(zoneId, tag + " · Phễu sàn WC", backWallCenter + rot * new Vector3(-0.32f, 0.006f, 0.58f));
        }

        private void PlaceDoorSignAndCallDome(Transform perm, string signKey, Vector3 doorCenter, Vector3 outwardNormal, float floorY, bool withCallDome = true, bool withSanitizer = true)
        {
            // outwardNormal points into the corridor; PlaceLib yaw aligns Blender -Y front with outwardNormal
            // Plaque seated cleanly at +2.82m above door overhead transom (2.22..2.66m) & call dome at +3.16m!
            float yaw = Mathf.Atan2(-outwardNormal.x, -outwardNormal.z) * Mathf.Rad2Deg;
            InfrastructureSign(signKey, new Vector3(doorCenter.x, floorY + 2.82f, doorCenter.z) + outwardNormal * 0.11f,
                outwardNormal, new Vector2(0.84f, 0.28f), perm);
            if (withCallDome)
                PlaceLib("LIB-MEP-033", perm, new Vector3(doorCenter.x, floorY + 3.16f, doorCenter.z) + outwardNormal * 0.09f, yaw);
            if (withSanitizer)
            {
                Vector3 right = Vector3.Cross(Vector3.up, outwardNormal).normalized;
                PlaceLib("LIB-HYGN-018", perm, new Vector3(doorCenter.x, floorY + 1.38f, doorCenter.z) + outwardNormal * 0.09f + right * 0.94f, yaw);
            }
        }

        private void AddClinicalRoomEnvelope(Transform perm, string id, float floorY, float ceilH, float x0, float x1, float z0, float z1,
            bool buildFloor = true, bool buildCeiling = true, bool ceramicFloor = false, int beamCount = 2, bool beamsAlongX = true)
        {
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            float w = x1 - x0, d = z1 - z0;
            if (buildFloor)
            {
                // Keep floor thickness 0.12m (bottom at floorY - 0.11m), safely above B1 ceiling top (-0.175m) on 1F!
                string fr = ceramicFloor ? "LabCeramicTileR" : "FloorR";
                string fb = ceramicFloor ? "LabCeramicTileB" : "FloorB";
                Surface(id + " · Floor", new Vector3(cx, floorY - 0.05f, cz), new Vector3(w, 0.12f, d),
                    fr, fb, solid: false, tile: ceramicFloor ? 1.6f : 2.2f, isStatic: true, parent: perm);
            }
            if (buildCeiling)
            {
                Surface(id + " · Ceiling", new Vector3(cx, floorY + ceilH + 0.08f, cz), new Vector3(w, 0.16f, d),
                    "PlasterR", "PlasterB", solid: false, tile: 2.4f, isStatic: true, parent: perm);
            }
            for (int i = 0; i < beamCount; i++)
            {
                float t = (i + 1f) / (beamCount + 1f);
                Vector3 bc = beamsAlongX
                    ? new Vector3(cx, floorY + ceilH - 0.12f, Mathf.Lerp(z0, z1, t))
                    : new Vector3(Mathf.Lerp(x0, x1, t), floorY + ceilH - 0.12f, cz);
                ArchBeam(perm, $"{id} · Dầm {i + 1}", bc, beamsAlongX ? w - 0.18f : d - 0.18f, beamsAlongX);
            }
        }

        private void AddMeasuredFourBedWardRoom(Transform perm, Transform realR, Transform repB, string id, string signKey,
            float y, float x0, float x1, float z0, float z1, bool doorOnSouth, bool doorOnWest, bool doorOnEast)
        {
            var g = Group(id + " · Buồng bệnh 4 giường", perm);
            var variation = new RoomVariation(signKey.Substring(3));
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            float w = x1 - x0, d = z1 - z0;

            AddClinicalRoomEnvelope(g, id, y, 3.60f, x0, x1, z0, z1, buildFloor: false, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: w >= d);
            WallTrimRun(g, id + " · N", y, true, z1 - 0.08f, -1f, x0 + 0.12f, x1 - 0.12f);
            WallTrimRun(g, id + " · S", y, true, z0 + 0.08f, 1f, x0 + 0.12f, x1 - 0.12f);

            // Place 4 full hospital beds (2 along West wall, 2 along East wall — or North/South if room wider than deep)
            bool bedsOnLR = w >= 5.6f;
            if (bedsOnLR)
            {
                float zA = z0 + 1.55f, zB = z1 - 1.55f;
                for (int side = 0; side < 2; side++)
                {
                    float wallX = side == 0 ? x0 + 0.10f : x1 - 0.10f;
                    float into = side == 0 ? 1f : -1f;
                    float bedYaw = side == 0 ? -90f : 90f;
                    foreach (var (bz, row) in new[] { (zA, 0), (zB, 1) })
                    {
                        var bedPos = new Vector3(wallX + into * 1.12f, y, bz);
                        VariedBed(variation, 2 * side + row, g, repB, realR, bedPos, bedYaw, true);
                        if (side == row && (side == 0 || variation.Story != RoomArchetype.Crowded))
                            AddWardTextiles(repB, bedPos, bedYaw, tucked: variation.Tucked(2 * side + row));
                        GroundShadow(g, $"{id} Bed{side}{row}", bedPos, 2.35f, 1.15f);
                        var cabPos = new Vector3(wallX + into * 0.34f, y, bz + (row == 0 ? 0.78f : -0.78f));
                        DressBay(variation, 2 * side + row, repB, realR, bedPos, bedYaw, cabPos);
                        PlaceLib("LIB-MEP-001", g, new Vector3(wallX + into * 0.02f, y + 1.48f, bz), bedYaw);
                        PlaceLib("LIB-WARD-021", repB, new Vector3(wallX + into * 0.03f, y + 1.24f, bz + (row == 0 ? -0.64f : 0.64f)), bedYaw, pairRBOverride: false);
                    }
                    // Privacy curtain track & cloth running cleanly perpendicular between the two beds!
                    Vector3 railAt = new Vector3(wallX + into * 1.15f, y + 2.74f, cz);
                    PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainTrack", g, railAt, 0f, scale: new Vector3(0.76f, 1f, 1f));
                    PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainCloth", repB, railAt, 0f, pairRB: false, scale: new Vector3(variation.Curtain(side), 1f, 0.85f));
                }
                // Rolling overbed table + IV stand + saline drip + family care tote (B)
                PlaceLib("LIB-WARD-006", repB, new Vector3(x0 + 1.55f, y, zA + 0.68f), 12f, pairRBOverride: false);
                PlaceLib("LIB-WARD-010", repB, new Vector3(x0 + 1.55f, y + 0.86f, zA + 0.68f), -18f, pairRBOverride: false);
                var pole = new Vector3(x1 - 1.55f, y, zB - .74f) + variation.Shift(8);
                PlaceLib("LIB-WARD-007", g, pole, variation.Yaw(8));
                PlaceLib("LIB-WARD-008", repB, pole + Vector3.up * 1.96f, variation.Yaw(8), pairRBOverride: false);
                PlaceLib("LIB-WARD-012", repB, new Vector3(x0 + 1.25f, y, cz), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-014", g, new Vector3(x1 - 1.05f, y, cz), -20f);
            }

            // Ward hygiene sink + soap/towel + pedal bin + rules poster + AC + ceiling fan + lights
            Vector3 sinkAt = doorOnSouth
                ? new Vector3(cx + 1.25f, y, z1 - 0.12f)
                : (doorOnWest ? new Vector3(x1 - 1.35f, y, z0 + 0.12f) : new Vector3(x0 + 1.35f, y, z0 + 0.12f));
            float sinkYaw = doorOnSouth ? 0f : 180f;
            PlaceClinicalWashStation(g, repB, sinkAt, sinkYaw, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-MEP-025", g, new Vector3(cx - 1.15f, y + 1.58f, doorOnSouth ? z1 - 0.11f : z0 + 0.11f), doorOnSouth ? 0f : 180f);
            // DEC-WORLD-13: General inpatient wards in 2005 VN use ceiling fans + wall oscillating fans rather than split AC
            PlaceLib("LIB-MEP-043", g, new Vector3(cx, y + 2.68f, doorOnSouth ? z1 - 0.12f : z0 + 0.12f), doorOnSouth ? 0f : 180f);
            PlaceLib("LIB-MEP-011", g, new Vector3(cx, y + 3.52f, cz), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(cx, y + 3.55f, z0 + d * 0.28f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(cx, y + 3.55f, z0 + d * 0.72f), 90f);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(cx + 0.25f, y, cz - 0.35f), 24f, pairRBOverride: false, forceAgedOverride: true);
            Decal(id + " · Floor wear R", "FloorScuffGrime", new Vector3(cx, y + 0.012f, cz), Vector3.up, 2.4f, 3.6f, 0.12f, realR, 0.56f, 6f);

            // Doorway signage & corridor nurse call dome
            if (doorOnSouth)
                PlaceDoorSignAndCallDome(g, signKey, new Vector3(cx, y, z0), Vector3.back, y);
            else if (doorOnWest)
                PlaceDoorSignAndCallDome(g, signKey, new Vector3(x0, y, cz), Vector3.left, y);
            else if (doorOnEast)
                PlaceDoorSignAndCallDome(g, signKey, new Vector3(x1, y, cz), Vector3.right, y);

            // B (2005 operational) & R (2012 atmospheric moonlight spill) calibrated lighting
            Lamp(id + " · Tubes B", LightType.Point, new Vector3(cx, y + 3.15f, cz), 3.4f, 9.5f, new Color(0.92f, 0.97f, 0.91f), repB);
            Lamp(id + " · Night moon spill R", LightType.Point, new Vector3(cx, y + 2.35f, cz), 1.55f, 8.8f, new Color(0.50f, 0.68f, 0.86f), realR);
        }

        // =========================================================================================
        // 1A. GROUND FLOOR 1F WEST & SUPPORT (KA-102W Injection/Dressing, KA-101W Lift Lobby,
        //     KA-103W Patient WC + Sluice Room + Clean Supply, KA-106E Clean Store, KA-KD-LINK)
        // =========================================================================================
        private void BuildMainBlock_1F_WestAndSupport(Transform perm, Transform realR, Transform repB)
        {
            var g = Group("KA-1F · West Clinical Support & Links", perm);

            // --- 1) KA-102W · PHÒNG TIÊM – THAY BĂNG & CHỐNG SỐC (x=[-14.85..-11.05], z=[-7.85..0.35], clear of S1 shaft at x>=-11, z=[-5.5..-2.5]!) ---
            AddClinicalRoomEnvelope(g, "KA-102W", 0f, 3.60f, -14.88f, -11.02f, -7.86f, 0.36f, buildFloor: true, buildCeiling: true, ceramicFloor: true, beamCount: 2, beamsAlongX: true);
            // South-west preparation alcove south of S1 lower shaft (x=[-11.05..-3.05], z=[-7.86..-5.58])
            AddClinicalRoomEnvelope(g, "KA-102W-Prep", 0f, 3.60f, -11.05f, -3.05f, -7.86f, -5.56f, buildFloor: true, buildCeiling: true, ceramicFloor: true, beamCount: 1, beamsAlongX: false);
            // Vestibule alcove north of S1 lower shaft (x=[-11.05..-8.35], z=[-2.44..0.36])
            AddClinicalRoomEnvelope(g, "KA-102W-Vest", 0f, 3.60f, -11.05f, -8.35f, -2.44f, 0.36f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 1, beamsAlongX: true);
            AddInteriorPartition(g, "KA-102W · Vách Đông S1", 0f, 3.60f, false, -11.05f, -5.52f, -2.48f);
            WallTrimRun(g, "KA-102W · Tây", 0f, false, -14.80f, 1f, -7.75f, 0.25f);
            WallTrimRun(g, "KA-102W · Bắc", 0f, true, 0.30f, -1f, -14.80f, -13.30f);

            // Injection / Phlebotomy Bay (North half of KA-102W)
            PlaceLib("LIB-CLIN-033", g, new Vector3(-14.15f, 0f, -1.25f), -90f);
            PlaceLib("LIB-CLIN-033", g, new Vector3(-14.15f, 0f, -2.55f), -90f);
            GroundShadow(g, "KA102W Chair1", new Vector3(-14.15f, 0f, -1.25f), 0.92f, 0.85f);
            GroundShadow(g, "KA102W Chair2", new Vector3(-14.15f, 0f, -2.55f), 0.92f, 0.85f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(-11.75f, 0f, -1.55f), 90f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(-11.75f, 0.882f, -1.55f), 90f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(-11.15f, 0f, -1.55f), -90f);
            PlaceLib("LIB-CLIN-013", g, new Vector3(-12.78f, 0f, -2.10f), -18f);
            GroundShadow(g, "KA102W InjCart", new Vector3(-12.78f, 0f, -2.10f), 0.88f, 0.62f);
            // Mandatory TT 08/1999/TT-BYT Anaphylaxis Protocol Poster + Double-Locked Duty Medicine Cupboard + Specimen/Vaccine Fridge
            PlaceLib("LIB-MEP-040", g, new Vector3(-11.12f, 1.62f, -3.95f), 90f);
            PlaceLib("LIB-CLIN-032", g, new Vector3(-11.45f, 0f, -4.92f), 90f);
            GroundShadow(g, "KA102W MedCupboard", new Vector3(-11.45f, 0f, -4.92f), 0.56f, 1.12f);
            PlaceLib("LIB-CLIN-024", g, new Vector3(-9.15f, 0f, -0.35f), 0f);
            PlaceLib("LIB-WARD-007", g, new Vector3(-13.35f, 0f, -0.55f), 22f);
            PlaceLib("LIB-WARD-008", repB, new Vector3(-13.35f, 1.96f, -0.55f), 22f, pairRBOverride: false);

            // Dressing / Minor Wound Procedure Bay (South half of KA-102W + South-West Alcove)
            PlaceLib("LIB-CLIN-010", g, new Vector3(-13.65f, 0f, -5.85f), -90f);
            PlaceLib("LIB-CLIN-011", g, new Vector3(-13.65f, 0f, -4.95f), -90f);
            PlaceLib("LIB-CLIN-012", g, new Vector3(-12.85f, 0f, -4.45f), 180f);
            PlaceLib("LIB-CLIN-015", g, new Vector3(-14.25f, 0f, -6.95f), -135f);
            PlaceLib("LIB-CLIN-020", g, new Vector3(-12.25f, 0f, -6.25f), 25f);
            GroundShadow(g, "KA102W Couch", new Vector3(-13.65f, 0f, -5.85f), 2.10f, 1.05f);
            // Prep & Sterilization bench in South-West Alcove (z=[-7.8..-5.6])
            PlaceClinicalPrepStation(g, repB, new Vector3(-9.25f, 0f, -5.66f), 0f, withSterilizer: true);
            PlaceLib("LIB-CLIN-014", g, new Vector3(-7.65f, 0f, -6.05f), 0f);
            PlaceClinicalWashStation(g, repB, new Vector3(-5.85f, 0f, -5.66f), 0f, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-HYGN-004", g, new Vector3(-4.15f, 0f, -6.02f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-14.78f, 2.98f, -3.85f), -90f);
            PlaceLib("LIB-MEP-039", g, new Vector3(-11.12f, 2.75f, -3.10f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-12.95f, 3.55f, -1.95f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-12.95f, 3.55f, -5.85f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-7.20f, 3.55f, -6.70f), 90f);
            AddEquipmentDrain("CAMPUS_WINGS", "KA-102W · Phễu sàn phòng tiêm", new Vector3(-5.85f, 0.005f, -6.45f));
            MountWallControl("CAMPUS_WINGS", "KA-102W · Công tắc phòng tiêm", new Vector3(-11.75f, 1.36f, 0.30f), 180f);
            PlaceDoorSignAndCallDome(g, "KA_TiemBang", new Vector3(-12.60f, 0f, 0.40f), Vector3.forward, 0f, withCallDome: true, withSanitizer: true);
            Lamp("KA-102W Clinical Tubes B", LightType.Point, new Vector3(-12.85f, 3.15f, -3.60f), 3.8f, 11f, new Color(0.92f, 0.98f, 0.94f), repB);
            Lamp("KA-102W Prep Alcove B", LightType.Point, new Vector3(-7.20f, 3.05f, -6.65f), 3.2f, 9f, new Color(0.92f, 0.98f, 0.94f), repB);
            Lamp("KA-102W Night Moon R", LightType.Point, new Vector3(-12.85f, 2.35f, -3.60f), 1.65f, 10.5f, new Color(0.48f, 0.68f, 0.88f), realR);
            Lamp("KA-102W Prep Moon R", LightType.Point, new Vector3(-7.20f, 2.35f, -6.65f), 1.35f, 9.0f, new Color(0.48f, 0.68f, 0.88f), realR);

            // --- 2) KA-101W · SẢNH NỐI K-B & THANG MÁY CHỞ CÁNG (x=[-14.85..-8.35], z=[0.42..9.60], Lift at x=-11, z=6.65) ---
            ArchBeam(g, "KA-101W · Dầm Nam", new Vector3(-12.95f, 3.48f, 3.20f), 3.8f, true);
            ArchBeam(g, "KA-101W · Dầm Bắc", new Vector3(-12.95f, 3.48f, 7.60f), 3.8f, true);
            WallTrimRun(g, "KA-101W · Tây", 0f, false, -14.80f, 1f, 0.55f, 9.45f);
            PlaceLib("LIB-MEP-042", g, new Vector3(-11.08f, 1.56f, 5.20f), 90f); // Lift usage & stretcher priority rules!
            PlaceLib("LIB-MEP-041", g, new Vector3(-11.08f, 1.56f, 3.45f), 90f); // K-A Floor Escape Map!
            PlaceLib("LIB-MEP-036", g, new Vector3(-14.74f, 2.38f, 6.65f), -90f); // Corridor convex anti-collision mirror!
            PlaceLib("LIB-MEP-037", g, new Vector3(-8.46f, 1.48f, 2.45f), 90f);   // 1F Floor Distribution Panel
            PlaceLib("LIB-MEP-034", g, new Vector3(-8.46f, 1.54f, 4.10f), 90f);   // 1F Medical Gas Zone Valve Box!
            PlaceLib("LIB-MEP-038", g, new Vector3(-12.85f, 3.44f, 4.85f), 90f);  // Overhead O2/VAC/AIR copper pipes
            PlaceLib("LIB-MEP-035", g, new Vector3(-11.08f, 2.98f, 8.55f), 90f);  // Twin-spot emergency light
            PlaceLib("LIB-MEP-003", g, new Vector3(-14.76f, 1.24f, 8.60f), -90f); // Fire hose cabinet
            PlaceLib("LIB-ADMN-017", g, new Vector3(-14.76f, 1.48f, 4.85f), -90f); // Suggestion & hotline box
            PlaceLib("LIB-ADMN-031", g, new Vector3(-14.76f, 1.58f, 2.45f), -90f); // Ward duty roster
            PlaceLib("LIB-ADMN-010", g, new Vector3(-14.25f, 0f, 3.55f), -90f);   // Waiting bench
            PlaceLib("LIB-HYGN-011", g, new Vector3(-14.48f, 0f, 1.35f), -90f);   // Drinking water station
            PlaceLib("LIB-SERV-018", g, new Vector3(-9.65f, 0f, 1.65f), 145f);    // Parked wheelchair in alcove
            PlaceLib("LIB-ADMN-029", g, new Vector3(-14.32f, 0f, 9.05f), 25f);    // Indoor palm
            PlaceLib("LIB-MEP-010", g, new Vector3(-12.90f, 3.55f, 2.50f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-12.90f, 3.55f, 6.65f), 0f);
            InfrastructureSign("KA_LinkKB", new Vector3(-14.80f, 2.65f, 6.65f), Vector3.right, new Vector2(1.05f, 0.34f), g);
            Lamp("KA-101W Lift Lobby B", LightType.Point, new Vector3(-12.95f, 3.15f, 5.20f), 3.4f, 11f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-101W Lift Lobby R", LightType.Point, new Vector3(-12.95f, 2.45f, 5.20f), 1.65f, 11f, new Color(0.50f, 0.70f, 0.88f), realR);

            // --- 3) KA-103W · KHU WC BỆNH NHÂN (z=-2.38..3.80), PHÒNG ĐỒ BẨN SLUICE (z=3.95..9.95) & KHO SẠCH TÂY (z=10.10..15.80) ---
            AddClinicalRoomEnvelope(g, "KA-103W-WC", 0f, 3.60f, -8.22f, -1.16f, -2.38f, 3.85f, buildFloor: true, buildCeiling: true, ceramicFloor: true, beamCount: 1, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-103W-Sluice", 0f, 3.60f, -8.22f, -1.16f, 3.85f, 10.02f, buildFloor: true, buildCeiling: true, ceramicFloor: true, beamCount: 1, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-103W-Clean", 0f, 3.60f, -7.88f, -1.16f, 10.02f, 15.84f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 1, beamsAlongX: true);
            // Complete enclosed west & east partitions closing WC, Sluice & Clean Store cleanly (eliminates corner gap & cross-zone occlusion look-through!)
            AddInteriorPartition(g, "KA-103W · Vách Tây WC", 0f, 3.60f, false, -8.24f, -2.38f, 3.88f, doorCenter: 1.55f, doorWidth: 1.20f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-103W · Vách Tây Sluice", 0f, 3.60f, false, -8.24f, 3.88f, 10.02f, doorCenter: 6.10f, doorWidth: 1.20f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-103W · Vách Đông Kín", 0f, 3.60f, false, -1.16f, -2.38f, 15.84f);
            AddInteriorPartition(g, "KA-103W · Vách ngăn WC-Sluice", 0f, 3.60f, true, 3.88f, -8.22f, -1.16f, doorCenter: -4.60f, doorWidth: 1.15f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-103W · Vách ngăn Bẩn-Sạch (TCVN 4470)", 0f, 3.60f, true, 10.02f, -8.24f, -1.16f); // Solid clean/dirty barrier!
            AddInteriorPartition(g, "KA-103W · Vách ngăn buồng WC 1", 0f, 2.45f, false, -5.65f, -2.35f, 0.35f);
            AddInteriorPartition(g, "KA-103W · Vách ngăn buồng WC 2", 0f, 2.45f, false, -3.45f, -2.35f, 0.35f);

            // 1F Patient WC (2 complete accessible stalls + double clinical sinks + exhaust fan)
            PlaceClinicalWCStall(g, repB, new Vector3(-6.85f, 0f, -2.28f), 180f, 0f, "CAMPUS_WINGS", "KA-1F WC Stall 1");
            PlaceClinicalWCStall(g, repB, new Vector3(-4.55f, 0f, -2.28f), 180f, 0f, "CAMPUS_WINGS", "KA-1F WC Stall 2");
            PlaceClinicalWashStation(g, repB, new Vector3(-6.20f, 0f, 3.74f), 0f, addHandwashPoster: true, addBin: true);
            PlaceClinicalWashStation(g, repB, new Vector3(-2.65f, 0f, 3.74f), 0f, addHandwashPoster: false, addBin: true);
            PlaceLib("LIB-MEP-039", g, new Vector3(-2.10f, 2.72f, -2.28f), 180f); // Negative-pressure exhaust fan
            PlaceLib("LIB-MEP-010", g, new Vector3(-4.70f, 3.55f, 1.10f), 90f);
            InfrastructureSign("KA_WC_1F2F", new Vector3(-8.12f, 2.82f, 1.45f), Vector3.right, new Vector2(0.84f, 0.28f), g);

            // 1F Sluice / Dirty Utility Room (TT 18/2009/TT-BYT: Sluice hopper, bedpan rack + Cloramin B 0.5%, soiled linen, 4-color waste, 3-color mop rack!)
            PlaceLib("LIB-HYGN-016", g, new Vector3(-6.95f, 0f, 9.45f), 0f);
            PlaceLib("LIB-HYGN-017", g, new Vector3(-4.95f, 0f, 9.45f), 0f);
            GroundShadow(g, "KA1F SluiceHopper", new Vector3(-6.95f, 0f, 9.45f), 1.05f, 0.72f);
            GroundShadow(g, "KA1F BedpanRack", new Vector3(-4.95f, 0f, 9.45f), 1.15f, 0.65f);
            PlaceClinicalWashStation(g, repB, new Vector3(-2.55f, 0f, 9.88f), 0f, addHandwashPoster: true, addBin: false);
            PlaceClinicalLinenCart(g, repB, new Vector3(-2.25f, 0f, 6.20f), 90f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(-7.45f, 0f, 6.45f), -90f);
            PlaceLib("LIB-HYGN-019", g, new Vector3(-2.45f, 0f, 4.45f), 180f);
            PlaceLib("LIB-HYGN-018", g, new Vector3(-8.10f, 1.38f, 4.85f), -90f);
            PlaceLib("LIB-MEP-039", g, new Vector3(-5.90f, 2.75f, 9.90f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-4.70f, 3.55f, 6.90f), 90f);
            AddEquipmentDrain("CAMPUS_WINGS", "KA-1F · Phễu sàn Phòng Đồ bẩn Sluice", new Vector3(-6.35f, 0.005f, 8.20f));
            Decal("KA-1F Sluice Damp", "DampFloor", new Vector3(-5.95f, 0.012f, 8.55f), Vector3.up, 2.4f, 1.9f, 0.14f, perm, 0.62f);
            InfrastructureSign("KA_DoBan", new Vector3(-8.12f, 2.82f, 7.20f), Vector3.right, new Vector2(0.88f, 0.28f), g);

            // 1F West Clean Linen & Consumable Store (strictly separated north of Sluice Room!)
            PlaceLib("LIB-SERV-019", g, new Vector3(-6.85f, 0f, 15.10f), 0f);
            PlaceLib("LIB-SERV-019", g, new Vector3(-4.85f, 0f, 15.10f), 0f);
            PlaceClinicalStockBay(g, repB, new Vector3(-2.35f, 0f, 15.55f), 0f);
            PlaceClinicalStockBay(g, repB, new Vector3(-2.35f, 0f, 10.30f), 180f);
            PlaceClinicalPrepStation(g, repB, new Vector3(-5.85f, 0f, 10.30f), 180f, withSterilizer: false);
            PlaceLib("LIB-MEP-010", g, new Vector3(-4.55f, 3.55f, 12.90f), 90f);
            InfrastructureSign("KA_DoSach", new Vector3(-7.78f, 2.44f, 12.90f), Vector3.right, new Vector2(0.88f, 0.28f), g);
            Lamp("KA-103W Support Utility B", LightType.Point, new Vector3(-4.65f, 3.15f, 6.80f), 3.4f, 12f, new Color(0.90f, 0.97f, 0.92f), repB);
            Lamp("KA-103W Clean Store B", LightType.Point, new Vector3(-4.55f, 3.15f, 12.90f), 3.0f, 10f, new Color(0.92f, 0.96f, 0.90f), repB);
            Lamp("KA-103W Sluice Moon R", LightType.Point, new Vector3(-4.80f, 2.35f, 7.20f), 1.50f, 10.5f, new Color(0.48f, 0.68f, 0.86f), realR);

            // --- 4) KA-106E · KHO ĐỒ SẠCH & VẬT TƯ 1F ĐÔNG (x=[14.32..17.78], z=[8.15..14.15], north of P.101 WC & east of Light Court!) ---
            AddClinicalRoomEnvelope(g, "KA-106E", 0f, 3.60f, 14.32f, 17.78f, 8.15f, 14.15f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 1, beamsAlongX: true);
            PlaceLib("LIB-SERV-019", g, new Vector3(17.15f, 0f, 9.65f), 90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(17.15f, 0f, 11.85f), 90f);
            PlaceClinicalStockBay(g, repB, new Vector3(15.65f, 0f, 8.42f), 180f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(15.25f, 0f, 12.65f), -90f);
            PlaceLib("LIB-MEP-004", g, new Vector3(14.48f, 1.18f, 10.65f), -90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(16.05f, 3.55f, 11.15f), 0f);
            MountWallControl("CAMPUS_WINGS", "KA-106E · Công tắc kho sạch", new Vector3(15.10f, 1.36f, 14.08f), 180f);
            InfrastructureSign("KA_DoSach", new Vector3(16.05f, 2.44f, 14.22f), Vector3.forward, new Vector2(0.84f, 0.28f), g);
            Lamp("KA-106E Clean Store B", LightType.Point, new Vector3(16.05f, 3.10f, 11.15f), 2.8f, 8.5f, new Color(0.92f, 0.96f, 0.90f), repB);

            // --- 5) KA-KD-LINK · HÀNH LANG CHUYỂN CẤP CỨU K-A ↔ K-D (x=[9.25..17.90], z=[14.32..21.92]) ---
            AddClinicalRoomEnvelope(g, "KA-KD-LINK", 0.09f, 3.70f, 9.25f, 17.90f, 14.32f, 21.92f, buildFloor: false, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: false);
            WallTrimRun(g, "KA-KD-LINK · Nam", 0.09f, true, 14.40f, 1f, 9.40f, 17.75f);
            WallTrimRun(g, "KA-KD-LINK · Bắc", 0.09f, true, 21.84f, -1f, 9.40f, 17.75f);
            // Corridor handrails running flush along both walls (CTCC_ENV_HandrailBay: SOUTH wall=-90, NORTH wall=+90, WEST=0, EAST=180!)
            foreach (float hx in new[] { 11.2f, 14.4f, 16.6f })
            {
                PlaceLib("LIB-ARCH-027", g, new Vector3(hx, 0.09f, 14.42f), -90f);
                PlaceLib("LIB-ARCH-027", g, new Vector3(hx, 0.09f, 21.82f), 90f);
            }
            // Overhead color-coded medical gas copper runs + Zone Valve Box + Fire + Convex Mirror + Twin-Spot Emergency
            PlaceLib("LIB-MEP-038", g, new Vector3(11.6f, 3.56f, 14.62f), 0f);
            PlaceLib("LIB-MEP-038", g, new Vector3(15.2f, 3.56f, 14.62f), 0f);
            PlaceLib("LIB-MEP-034", g, new Vector3(11.45f, 1.62f, 21.82f), 0f);
            PlaceLib("LIB-MEP-003", g, new Vector3(13.35f, 1.32f, 21.82f), 0f);
            PlaceLib("LIB-MEP-041", g, new Vector3(15.35f, 1.62f, 21.82f), 0f);
            PlaceLib("LIB-MEP-036", g, new Vector3(17.72f, 2.48f, 15.10f), 90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(13.60f, 3.12f, 21.82f), 0f);
            PlaceLib("LIB-HYGN-018", g, new Vector3(9.85f, 1.46f, 21.82f), 0f);
            // Prepared ER transfer stretcher + reserve O2 cylinders + wheelchair + injection cart + 4-color waste
            PlaceLib("LIB-CLIN-005", g, new Vector3(14.65f, 0.09f, 20.65f), 90f);
            AddStretcherLinen(repB, new Vector3(14.65f, 0.09f, 20.65f), 90f, 0);
            GroundShadow(g, "KAKDLINK Stretcher", new Vector3(14.65f, 0.09f, 20.65f), 2.25f, 1.05f);
            PlaceLib("LIB-SERV-018", g, new Vector3(11.20f, 0.09f, 15.45f), 42f);
            PlaceLib("LIB-CLIN-008", g, new Vector3(16.65f, 0.09f, 20.85f), -12f);
            PlaceLib("LIB-CLIN-008", g, new Vector3(17.25f, 0.09f, 20.85f), 18f);
            PlaceLib("LIB-CLIN-013", g, new Vector3(13.20f, 0.09f, 15.35f), 165f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(15.85f, 0.09f, 15.20f), 180f);
            PlaceLib("LIB-MEP-010", g, new Vector3(11.80f, 3.68f, 18.10f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(15.40f, 3.68f, 18.10f), 90f);
            InfrastructureSign("KA_LinkKD", new Vector3(13.60f, 2.75f, 14.42f), Vector3.forward, new Vector2(1.18f, 0.36f), g);
            Decal("KA-KD-LINK · Stretcher wear R", "FloorScuffGrime", new Vector3(13.6f, 0.102f, 18.1f), Vector3.up, 5.2f, 2.8f, 0.14f, realR, 0.58f);
            Lamp("KA-KD-LINK Corridor Tubes B", LightType.Point, new Vector3(13.60f, 3.28f, 18.10f), 3.8f, 12.5f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-KD-LINK Emergency Red R", LightType.Point, new Vector3(13.60f, 2.75f, 18.10f), 2.15f, 11.5f, new Color(0.90f, 0.30f, 0.22f), realR);
        }

        // =========================================================================================
        // 1B. GROUND FLOOR 1F NORTH & EAST (KA-107N Doctor Duty, KA-108E1 Sterilization,
        //     KA-108E2 Rehab/PT, KA-108W IV/Supply Store, KA-108-HALL K-C Link Lobby)
        //     Floor bottom = -0.11m strictly clears B1 ceiling top (-0.175m)!
        // =========================================================================================
        private void BuildMainBlock_1F_NorthAndEast(Transform perm, Transform realR, Transform repB)
        {
            var g = Group("KA-1F · North Clinical Support & K-C Link", perm);

            // --- 1) KA-107N · PHÒNG TRỰC BÁC SĨ & ĐIỀU DƯỠNG 1F (x=[-7.88..2.38], z=[22.15..31.92], west of S3 shaft!) ---
            AddClinicalRoomEnvelope(g, "KA-107N", 0f, 3.60f, -7.88f, 2.38f, 22.15f, 31.92f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-107N · Vách chia Trực-Nghỉ", 0f, 3.60f, true, 27.10f, -7.88f, 2.38f, doorCenter: -1.40f, doorWidth: 1.15f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-107N · Vách Bắc", 0f, 3.60f, true, 31.92f, -7.88f, 2.38f, doorCenter: 0.45f, doorWidth: 1.28f, doorHeight: 2.64f);
            WallTrimRun(g, "KA-107N · Đông", 0f, false, 2.30f, -1f, 22.25f, 31.80f);

            // Doctor Duty Office (South: z=22.2..27.0)
            PlaceLib("LIB-ADMN-006", g, new Vector3(-5.80f, 0f, 24.40f), 0f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(-5.80f, 0.882f, 24.40f), 0f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(-5.80f, 0f, 25.15f), 180f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(-1.85f, 0f, 24.40f), 0f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(-1.85f, 0.882f, 24.40f), 0f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(-1.85f, 0f, 25.15f), 180f);
            PlaceLib("LIB-CLIN-034", g, new Vector3(-3.85f, 1.62f, 27.00f), 0f);   // 4-Bay X-Ray Viewbox!
            PlaceLib("LIB-ADMN-031", g, new Vector3(2.26f, 1.58f, 24.50f), 90f);  // Ward Duty Roster!
            PlaceLib("LIB-ADMN-011", g, new Vector3(-7.32f, 0f, 26.20f), -90f);
            PlaceLib("LIB-ADMN-012", g, new Vector3(-7.32f, 0f, 23.20f), -90f);
            PlaceLib("LIB-ADMN-016", g, new Vector3(1.85f, 0f, 22.70f), 180f);    // Lab coat rack
            PlaceClinicalWashStation(g, repB, new Vector3(1.45f, 0f, 26.96f), 0f, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-MEP-031", g, new Vector3(-0.20f, 2.38f, 27.00f), 0f);   // Analog wall clock
            PlaceLib("LIB-MEP-008", g, new Vector3(-3.85f, 2.98f, 22.26f), 180f);
            PlaceLib("LIB-MEP-013", repB, new Vector3(-0.35f, 0f, 23.40f), -135f, pairRBOverride: false);
            PlaceLib("LIB-MEP-010", g, new Vector3(-3.20f, 3.55f, 24.60f), 90f);

            // On-Call Staff Rest Room (North: z=27.2..31.8)
            PlaceLib("LIB-ADMN-030", g, new Vector3(-6.10f, 0f, 29.50f), -90f);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-6.10f, 0f, 30.85f), -90f);
            GroundShadow(g, "KA107N Bunk1", new Vector3(-6.10f, 0f, 29.50f), 2.15f, 1.05f);
            GroundShadow(g, "KA107N Bunk2", new Vector3(-6.10f, 0f, 30.85f), 2.15f, 1.05f);
            PlaceLib("LIB-WARD-016", repB, new Vector3(-2.15f, 0.882f, 29.10f), 0f, pairRBOverride: false);
            PlaceLib("LIB-ADMN-006", g, new Vector3(-2.15f, 0f, 29.10f), 0f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(1.85f, 0f, 29.50f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-3.20f, 3.55f, 29.50f), 90f);
            InfrastructureSign("KA_TrucBS", new Vector3(0.45f, 2.82f, 32.04f), Vector3.forward, new Vector2(0.92f, 0.28f), g);
            Lamp("KA-107N Duty Desk Warm B", LightType.Point, new Vector3(-3.80f, 2.95f, 24.60f), 3.4f, 11f, new Color(0.98f, 0.90f, 0.74f), repB);
            Lamp("KA-107N Rest Room B", LightType.Point, new Vector3(-3.20f, 3.05f, 29.50f), 2.6f, 9f, new Color(0.94f, 0.92f, 0.82f), repB);

            // --- 2) KA-108E1 · PHÒNG TIỆT KHUẨN TRUNG TÂM K-A (x=[8.52..17.82], z=[22.15..31.00], east of S2!) ---
            // DEC-WORLD-12: Solid West wall separating from S2 stairwell drop + full floor-to-ceiling East closure at x=17.86 (eliminates A21 20cm gap under KD Obs Wall W!)
            AddClinicalRoomEnvelope(g, "KA-108E1-Steril", 0f, 3.60f, 8.52f, 17.88f, 22.15f, 31.02f, buildFloor: true, buildCeiling: true, ceramicFloor: true, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-108E1 · Vách Tây", 0f, 3.60f, false, 8.52f, 22.15f, 31.02f);
            AddInteriorPartition(g, "KA-108E1 · Vách Đông", 0f, 3.72f, false, 17.86f, 22.12f, 32.05f, solid: true);
            AddInteriorPartition(g, "KA-108E1 · Vách Bắc", 0f, 3.60f, true, 31.02f, 8.52f, 17.86f, doorCenter: 10.65f, doorWidth: 1.28f, doorHeight: 2.64f);
            PlaceLib("LIB-CLIN-014", g, new Vector3(16.75f, 0f, 23.45f), 90f);
            PlaceLib("LIB-CLIN-014", g, new Vector3(16.75f, 0f, 25.35f), 90f);
            GroundShadow(g, "KA108E1 Autoclave1", new Vector3(16.75f, 0f, 23.45f), 0.78f, 0.78f);
            GroundShadow(g, "KA108E1 Autoclave2", new Vector3(16.75f, 0f, 25.35f), 0.78f, 0.78f);
            PlaceClinicalPrepStation(g, repB, new Vector3(13.80f, 0f, 22.35f), 180f, withSterilizer: true);
            PlaceClinicalPrepStation(g, repB, new Vector3(11.40f, 0f, 22.35f), 180f, withSterilizer: true);
            PlaceClinicalWashStation(g, repB, new Vector3(16.95f, 0f, 28.60f), 90f, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-SERV-019", g, new Vector3(13.85f, 0f, 30.35f), 0f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(9.45f, 0f, 24.40f), -90f);
            PlaceLib("LIB-MEP-039", g, new Vector3(16.75f, 2.78f, 22.26f), 180f);
            PlaceLib("LIB-MEP-010", g, new Vector3(13.15f, 3.55f, 25.20f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(13.15f, 3.55f, 28.60f), 90f);
            AddEquipmentDrain("CAMPUS_WINGS", "KA-108E1 · Phễu sàn tiệt khuẩn", new Vector3(15.65f, 0.005f, 24.40f));
            InfrastructureSign("KA_TietKhuan", new Vector3(10.65f, 2.82f, 31.12f), Vector3.forward, new Vector2(0.92f, 0.28f), g);
            Lamp("KA-108E1 Steril Tubes B", LightType.Point, new Vector3(13.15f, 3.15f, 26.50f), 3.6f, 11.5f, new Color(0.92f, 0.98f, 0.94f), repB);
            // F-07: Balanced ceiling bay fill matching the northern bay so all 3 DroppedCeilingBay_2x2 read evenly!
            Lamp("KA-108E1 South Bay W Fill B", LightType.Point, new Vector3(11.45f, 2.95f, 24.80f), 2.1f, 7.5f, new Color(0.92f, 0.98f, 0.94f), repB);
            Lamp("KA-108E1 South Bay E Fill B", LightType.Point, new Vector3(15.10f, 2.95f, 24.80f), 2.1f, 7.5f, new Color(0.92f, 0.98f, 0.94f), repB);

            // --- 3) KA-108E2 · PHÒNG VẬT LÝ TRỊ LIỆU & PHỤC HỒI CHỨC NĂNG (x=[8.52..17.82], z=[31.02..39.85]) ---
            AddClinicalRoomEnvelope(g, "KA-108E2-Rehab", 0f, 3.60f, 8.52f, 17.82f, 31.02f, 39.85f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-108E2 · Vách Tây", 0f, 3.60f, false, 8.52f, 31.02f, 39.85f, doorCenter: 35.40f, doorWidth: 1.40f, doorHeight: 2.64f);
            PlaceLib("LIB-CLIN-010", g, new Vector3(16.15f, 0f, 33.40f), 90f);
            PlaceLib("LIB-CLIN-011", g, new Vector3(16.15f, 0f, 34.35f), 90f);
            PlaceLib("LIB-CLIN-012", g, new Vector3(15.20f, 0f, 35.25f), 0f);
            PlaceLib("LIB-CLIN-010", g, new Vector3(16.15f, 0f, 37.45f), 90f);
            PlaceLib("LIB-CLIN-015", g, new Vector3(14.70f, 0f, 37.45f), 145f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(10.85f, 0f, 38.45f), 0f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(10.85f, 0.882f, 38.45f), 0f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(10.85f, 0f, 39.15f), 180f);
            PlaceLib("LIB-CLIN-022", g, new Vector3(9.35f, 0f, 32.15f), -90f);
            PlaceLib("LIB-WARD-013", g, new Vector3(11.65f, 0f, 32.10f), 180f);
            PlaceLib("LIB-SERV-018", g, new Vector3(12.95f, 0f, 33.15f), -45f);
            PlaceLib("LIB-SERV-018", g, new Vector3(12.95f, 0f, 37.85f), -135f);
            PlaceLib("LIB-MEP-025", g, new Vector3(13.20f, 1.58f, 39.72f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(13.20f, 2.98f, 39.72f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(13.15f, 3.55f, 35.40f), 90f);
            InfrastructureSign("KA_VLTL", new Vector3(8.42f, 2.82f, 35.40f), Vector3.left, new Vector2(0.92f, 0.28f), g);
            Lamp("KA-108E2 Rehab Tubes B", LightType.Point, new Vector3(13.15f, 3.15f, 35.40f), 3.4f, 11.5f, new Color(0.92f, 0.96f, 0.90f), repB);

            // --- 4) KA-108W · KHO DỊCH TRUYỀN & VẬT TƯ TIÊU HAO 1F BẮC (x=[-7.88..2.38], z=[32.02..39.85] + x=[-5.85..-0.10], z=[39.85..49.75]) ---
            AddClinicalRoomEnvelope(g, "KA-108W-S", 0f, 3.60f, -7.88f, 2.38f, 32.02f, 39.85f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-108W-N", 0f, 3.60f, -5.85f, -0.10f, 39.85f, 49.75f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-108W · Vách Đông", 0f, 3.60f, false, 2.38f, 32.02f, 39.85f, doorCenter: 35.90f, doorWidth: 1.40f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-108W-N · Vách Đông", 0f, 3.60f, false, -0.10f, 39.85f, 49.75f, doorCenter: 44.50f, doorWidth: 1.40f, doorHeight: 2.64f);
            foreach (float sz in new[] { 33.4f, 35.6f, 37.8f })
                PlaceClinicalStockBay(g, repB, new Vector3(-7.45f, 0f, sz), -90f);
            foreach (float sz in new[] { 42.2f, 45.2f, 48.0f })
                PlaceClinicalStockBay(g, repB, new Vector3(-5.42f, 0f, sz), -90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(-3.80f, 0f, 33.40f), 180f);
            PlaceLib("LIB-SERV-019", g, new Vector3(-1.40f, 0f, 33.40f), 180f);
            PlaceLib("LIB-CLIN-024", g, new Vector3(-1.25f, 0f, 48.85f), 0f);
            PlaceLib("LIB-CLIN-024", g, new Vector3(-2.45f, 0f, 48.85f), 0f);
            PlaceLib("LIB-SERV-017", g, new Vector3(-2.65f, 0f, 36.85f), 32f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(-2.15f, 0f, 41.80f), 90f);
            PlaceLib("LIB-ADMN-021", g, new Vector3(-4.15f, 0f, 38.65f), 0f);
            PlaceLib("LIB-ADMN-021", g, new Vector3(-1.85f, 0f, 46.85f), 90f);
            PlaceLib("LIB-MEP-037", g, new Vector3(2.26f, 1.52f, 33.60f), 90f);
            PlaceLib("LIB-MEP-003", g, new Vector3(2.26f, 1.24f, 38.45f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-2.85f, 3.55f, 35.90f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-2.95f, 3.55f, 44.80f), 0f);
            InfrastructureSign("KA_DoSach", new Vector3(2.48f, 2.82f, 35.90f), Vector3.right, new Vector2(0.88f, 0.28f), g);
            Lamp("KA-108W Supply Store B", LightType.Point, new Vector3(-2.85f, 3.15f, 37.50f), 3.4f, 13f, new Color(0.92f, 0.96f, 0.90f), repB);

            // --- 5) KA-108-HALL · HÀNH LANG & SẢNH CẦU NỐI K-C 1F (x=[2.40..8.50], z=[32.02..39.85] + x=[-0.05..9.85], z=[39.85..49.80]) ---
            AddClinicalRoomEnvelope(g, "KA-108-HallS", 0f, 3.60f, 2.40f, 8.50f, 32.02f, 39.85f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-108-HallN", 0f, 3.60f, -0.05f, 9.85f, 39.85f, 49.80f, buildFloor: true, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            PlaceLib("LIB-ARCH-027", g, new Vector3(8.42f, 0f, 33.50f), 180f);
            PlaceLib("LIB-ARCH-027", g, new Vector3(8.42f, 0f, 37.80f), 180f);
            PlaceLib("LIB-ARCH-027", g, new Vector3(0.02f, 0f, 42.20f), 0f);
            PlaceLib("LIB-ARCH-027", g, new Vector3(0.02f, 0f, 47.20f), 0f);
            PlaceLib("LIB-MEP-038", g, new Vector3(5.45f, 3.46f, 35.80f), 90f);
            PlaceLib("LIB-MEP-038", g, new Vector3(5.45f, 3.46f, 43.20f), 90f);
            PlaceLib("LIB-MEP-034", g, new Vector3(0.04f, 1.56f, 41.20f), -90f);
            PlaceLib("LIB-MEP-036", g, new Vector3(0.08f, 2.42f, 48.20f), -90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(9.72f, 2.98f, 47.80f), 90f);
            PlaceLib("LIB-MEP-003", g, new Vector3(3.60f, 1.24f, 49.68f), 0f);
            PlaceLib("LIB-MEP-041", g, new Vector3(6.20f, 1.58f, 49.68f), 0f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(1.15f, 0f, 48.85f), 0f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(4.55f, 0f, 48.85f), 0f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(7.65f, 0f, 49.35f), 0f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(8.95f, 0f, 49.05f), -35f);
            PlaceLib("LIB-CLIN-005", g, new Vector3(3.15f, 0f, 41.60f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(5.45f, 3.55f, 35.90f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(5.45f, 3.55f, 44.80f), 90f);
            InfrastructureSign("KA_LinkKC", new Vector3(9.76f, 2.66f, 47.80f), Vector3.left, new Vector2(1.15f, 0.36f), g);
            Decal("KA-108-Hall · Floor wear R", "FloorScuffGrime", new Vector3(5.45f, 0.012f, 43.2f), Vector3.up, 3.2f, 6.2f, 0.14f, realR, 0.56f);
            Lamp("KA-108-Hall K-C Link B", LightType.Point, new Vector3(5.45f, 3.15f, 44.50f), 3.6f, 13f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-108-Hall K-C Link R", LightType.Point, new Vector3(5.45f, 2.45f, 44.50f), 1.65f, 12f, new Color(0.50f, 0.70f, 0.88f), realR);
        }

        // =========================================================================================
        // 1C. CORE 1F (LOC02/P.102, LOC03/HALL/P.101, LOC04) NON-BLOCKING REAL-HOSPITAL MICRO-INFRA
        //     100% solid:false, strictly clear of Bed 4 alcove, P.102 sweeps, HALL/STAFF spans & AP00-AP05!
        // =========================================================================================
        private void BuildMainBlock_1F_CoreMicroInfra()
        {
            // LOC02 Reception & Ward P.102 (non-solid wall fixtures — zero interference with 1.20m/2.80m sweeps!)
            var loc02Perm = Group("MainBlock K-A · LOC02 & P102 Micro-Infra", zones["LOC02"].permanent);
            var loc02RepB = Group("MainBlock K-A · P102 Vitals (B)", zones["LOC02"].report);
            PlaceLib("LIB-MEP-035", loc02Perm, new Vector3(-0.96f, 2.98f, -2.85f), -90f); // Twin-spot emergency light above S1 door
            PlaceLib("LIB-MEP-041", loc02Perm, new Vector3(7.92f, 1.62f, -0.06f), 0f);     // K-A floor escape map on north lobby wall
            PlaceLib("LIB-MEP-033", loc02Perm, new Vector3(8.98f, 2.86f, -1.86f), 90f);    // Corridor Nurse Call Dome above P.102 door!
            PlaceLib("LIB-HYGN-018", loc02Perm, new Vector3(9.20f, 1.38f, 0.65f), -90f);   // Elbow sanitizer & glove/mask station inside P.102 NW pier
            // Bedhead Vitals & Fever Charts (B operational shift only!) beside fitted P.102 beds 1, 2, 4, 5
            PlaceLib("LIB-WARD-021", loc02RepB, new Vector3(9.19f, 1.28f, -6.10f), -90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-021", loc02RepB, new Vector3(9.19f, 1.28f, -4.30f), -90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-021", loc02RepB, new Vector3(17.69f, 1.28f, -6.92f), 90f, pairRBOverride: false);
            PlaceLib("LIB-WARD-021", loc02RepB, new Vector3(17.69f, 1.28f, -3.14f), 90f, pairRBOverride: false);

            // LOC03 Main Corridor HALL (ZERO edits inside Room 101 Bed 4 alcove!)
            var loc03Perm = Group("MainBlock K-A · LOC03 HALL Micro-Infra", zones["LOC03"].permanent);
            PlaceLib("LIB-MEP-033", loc03Perm, new Vector3(5.48f, 2.78f, 4.75f), 90f);     // Over-door Nurse Call Dome above DOOR-101!
            PlaceLib("LIB-HYGN-018", loc03Perm, new Vector3(5.48f, 1.38f, 3.68f), 90f);    // Elbow sanitizer outside Room 101
            PlaceLib("LIB-MEP-034", loc03Perm, new Vector3(2.54f, 1.56f, 11.45f), -90f);   // 1F HALL Medical Gas Zone Valve Box (ZVB)!
            PlaceLib("LIB-MEP-035", loc03Perm, new Vector3(2.54f, 2.98f, 14.35f), -90f);   // Twin-spot emergency light at ER threshold
            foreach (float pz in new[] { 5.0f, 8.5f, 12.0f })
                PlaceLib("LIB-MEP-038", loc03Perm, new Vector3(5.26f, 3.38f, pz), 90f);    // High overhead color-coded O2/VAC/AIR copper pipes!

            // LOC04 Emergency Threshold (x=[-1..9], z=[16..22])
            var loc04Perm = Group("MainBlock K-A · LOC04 Micro-Infra", zones["LOC04"].permanent);
            PlaceLib("LIB-MEP-034", loc04Perm, new Vector3(-0.96f, 1.56f, 20.95f), -90f);  // ER Zone Valve Box
            PlaceLib("LIB-MEP-040", loc04Perm, new Vector3(8.96f, 1.62f, 16.95f), 90f);    // TT 08/1999 Anaphylaxis Poster
            PlaceLib("LIB-HYGN-018", loc04Perm, new Vector3(2.38f, 1.38f, 21.92f), 0f);    // Sanitizer & glove station beside S3
            PlaceLib("LIB-MEP-035", loc04Perm, new Vector3(5.50f, 2.98f, 21.92f), 0f);     // Twin-spot emergency light between S3 & S2
        }

        // =========================================================================================
        // 2. SECOND FLOOR 2F (Y = +4.00m) — KHOA NỘI TỔNG HỢP / KHU B (32 Beds: P.201–P.207,
        //    Nurse Station, Procedure Room, Light Court Gallery, 2F WC/Sluice/Clean, Doctors Office,
        //    2F North K-C Link & Staff On-Call — ZERO void anywhere on 2F!)
        // =========================================================================================
        private void BuildMainBlock_2F_CompleteClinicalUnit(Transform perm, Transform realR, Transform repB)
        {
            const float y = WardLevel; // 4.0f
            var g = Group("KA-2F · General Internal Medicine Clinical Unit", perm);

            // --- A. UPGRADE P.201–P.203 & SOUTH CORRIDOR (z=[-7.78..0.40], strictly solid:false so 72/72 passes 100%!) ---
            AddClinicalRoomEnvelope(g, "KA-2F-SouthSpan", y, 3.60f, -0.90f, 17.60f, -7.78f, 0.40f, buildFloor: false, buildCeiling: true, beamCount: 0);
            float[] wardEdges = { -0.90f, 5.40f, 11.60f, 17.60f };
            for (int i = 0; i < 3; i++)
            {
                float x0 = wardEdges[i], x1 = wardEdges[i + 1], cx = (x0 + x1) * 0.5f;
                string wid = $"P20{i + 1}";
                ArchBeam(g, $"KA-2F {wid} · Dầm", new Vector3(cx, y + 3.48f, -5.20f), x1 - x0 - 0.16f, true);
                WallTrimRun(g, $"KA-2F {wid} · Tây", y, false, x0 + 0.09f, 1f, -7.65f, -2.72f);
                WallTrimRun(g, $"KA-2F {wid} · Đông", y, false, x1 - 0.09f, -1f, -7.65f, -2.72f);
                // Enhanced bedside details (non-solid!), vitals charts (B), wash station, rules, AC, fan, corridor dome & plaque!
                PlaceLib("LIB-WARD-021", repB, new Vector3(x0 + 0.11f, y + 1.24f, -6.95f), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-021", repB, new Vector3(x1 - 0.11f, y + 1.24f, -6.95f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-011", repB, new Vector3(x0 + 0.40f, y + 0.785f, -5.75f), -90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-012", repB, new Vector3(x1 - 0.95f, y, -5.20f), 90f, pairRBOverride: false);
                PlaceLib("LIB-WARD-006", repB, new Vector3(x0 + 1.55f, y, -3.55f), 14f, pairRBOverride: false);
                PlaceLib("LIB-WARD-010", repB, new Vector3(x0 + 1.55f, y + 0.86f, -3.55f), -12f, pairRBOverride: false);
                PlaceLib("LIB-WARD-007", g, new Vector3(x1 - 1.48f, y, -3.72f), 20f);
                PlaceLib("LIB-WARD-008", repB, new Vector3(x1 - 1.48f, y + 1.96f, -3.72f), 20f, pairRBOverride: false);
                PlaceClinicalWashStation(g, repB, new Vector3(cx + 1.55f, y, -2.72f), 0f, addHandwashPoster: true, addBin: true);
                PlaceLib("LIB-MEP-025", g, new Vector3(cx - 1.55f, y + 1.58f, -2.72f), 0f);
                // DEC-WORLD-13: Authentic 2005 VN general ward wall oscillating fan (replaces split AC)
                PlaceLib("LIB-MEP-043", g, new Vector3(cx, y + 2.68f, -2.72f), 0f);
                PlaceLib("LIB-MEP-011", g, new Vector3(cx, y + 3.52f, -5.20f), 0f);
                PlaceDoorSignAndCallDome(g, $"KA_P20{i + 1}", new Vector3(cx, y, -2.60f), Vector3.forward, y);
                Decal($"KA-2F {wid} · Wear R", "FloorScuffGrime", new Vector3(cx, y + 0.012f, -5.20f), Vector3.up, 2.2f, 3.6f, 0.12f, realR, 0.54f, i * 10f);
            }

            // 2F South Stretcher Corridor (z=[-2.60..0.40], x=[-10.75..17.60] — non-solid trims/handrails/MEP!)
            foreach (float bx in new[] { -7.5f, -3.0f, 1.5f, 6.0f, 10.5f, 15.0f })
            {
                ArchBeam(g, $"KA-2F CorrS · Dầm {bx:0.0}", new Vector3(bx, y + 3.48f, -1.10f), 2.90f, false);
                MountFluorescentUnderBeam(g, new Vector3(bx, y + 3.48f, -1.10f), alongX: false);
            }
            foreach (float hx in new[] { -8.5f, -5.0f, -0.2f, 7.6f, 15.4f })
                PlaceLib("LIB-ARCH-027", g, new Vector3(hx, y, 0.30f), 90f);
            foreach (float px in new[] { -6.0f, -1.0f, 4.0f, 9.0f, 14.0f })
                PlaceLib("LIB-MEP-038", g, new Vector3(px, y + 3.44f, 0.14f), 0f); // Continuous O2/VAC/AIR overhead copper pipe run!
            PlaceLib("LIB-MEP-034", g, new Vector3(1.15f, y + 1.56f, 0.31f), 0f);     // 2F Floor Medical Gas Zone Valve Box!
            PlaceLib("LIB-MEP-003", g, new Vector3(8.55f, y + 1.24f, 0.31f), 0f);     // 2F Fire Hose Cabinet
            PlaceLib("LIB-MEP-037", g, new Vector3(-9.85f, y + 1.52f, 0.31f), 0f);    // 2F Floor Distribution Panel
            PlaceLib("LIB-MEP-035", g, new Vector3(-10.78f, y + 2.98f, -1.10f), -90f); // Twin-spot emergency light at S1 portal
            PlaceLib("LIB-MEP-035", g, new Vector3(17.50f, y + 2.98f, -1.10f), 90f);
            PlaceLib("LIB-MEP-036", g, new Vector3(17.50f, y + 2.42f, -1.10f), 90f);  // Corridor convex mirror
            PlaceLib("LIB-MEP-041", g, new Vector3(6.85f, y + 1.58f, 0.31f), 0f);     // 2F K-A Escape Map
            InfrastructureSign("KA_MainDept2F", new Vector3(4.00f, y + 2.68f, 0.30f), Vector3.back, new Vector2(1.45f, 0.42f), g);
            Lamp("KA-2F South Corr B W", LightType.Point, new Vector3(-3.5f, y + 3.15f, -1.10f), 3.2f, 12f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-2F South Corr B E", LightType.Point, new Vector3(10.5f, y + 3.15f, -1.10f), 3.2f, 12f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-2F South Corr Moon R W", LightType.Point, new Vector3(-4.0f, y + 2.55f, -1.10f), 1.65f, 12.5f, new Color(0.48f, 0.68f, 0.88f), realR);
            Lamp("KA-2F South Corr Moon R E", LightType.Point, new Vector3(10.0f, y + 2.55f, -1.10f), 1.55f, 12.5f, new Color(0.48f, 0.68f, 0.88f), realR);

            // --- B. P.204 (x=[-8.18..-2.20], z=[0.50..7.90], clear of Lift shaft at x=[-11..-8.32], z=[5.54..7.76]!) ---
            AddInteriorPartition(g, "KA-2F P204 · Vách Tây", y, 3.60f, false, -8.20f, 0.48f, 7.92f);
            AddInteriorPartition(g, "KA-2F P204 · Vách Đông", y, 3.60f, false, -2.18f, 0.48f, 7.92f);
            AddInteriorPartition(g, "KA-2F P204 · Vách Bắc", y, 3.60f, true, 7.92f, -8.20f, -2.18f);
            AddMeasuredFourBedWardRoom(g, realR, repB, "KA-2F · P204", "KA_P204", y, -8.16f, -2.22f, 0.50f, 7.88f, doorOnSouth: true, doorOnWest: false, doorOnEast: false);
            // West-of-P204 MEP & Linen Alcove (x=[-10.75..-8.30], z=[0.50..5.45] south of lift shaft!)
            AddClinicalRoomEnvelope(g, "KA-2F-WestAlcove", y, 3.60f, -10.75f, -8.28f, 0.50f, 5.45f, buildFloor: false, buildCeiling: true, beamCount: 1, beamsAlongX: true);
            PlaceLib("LIB-SERV-019", g, new Vector3(-9.50f, y, 4.85f), 0f);
            PlaceLib("LIB-SERV-018", g, new Vector3(-9.55f, y, 2.25f), 160f);
            PlaceLib("LIB-HYGN-019", g, new Vector3(-8.42f, y, 3.65f), 90f);
            PlaceLib("LIB-MEP-041", g, new Vector3(-8.40f, y + 1.56f, 2.10f), 90f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(-10.35f, y, 3.45f), -90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-9.50f, y + 3.55f, 3.00f), 0f);

            // --- C. KA-2F-NS · TRẠM ĐIỀU DƯỠNG KHOA NỘI 2F (x=[-2.10..5.45], z=[0.50..7.90]) + SẢNH CHỜ ĐÔNG (x=[5.55..11.80], z=[2.90..7.90]) ---
            AddClinicalRoomEnvelope(g, "KA-2F-NurseStation", y, 3.60f, -2.10f, 11.80f, 0.50f, 7.92f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            WallTrimRun(g, "KA-2F-NS · Tây", y, false, -2.08f, 1f, 0.65f, 7.80f);
            // L-shaped Nurse Counter (two AdminDesks + DoctorDeskCluster + 2 NurseChairs + ReceptionProps)
            PlaceLib("LIB-ADMN-006", g, new Vector3(1.15f, y, 3.65f), 0f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(1.15f, y + 0.882f, 3.65f), 0f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(1.15f, y, 4.42f), 180f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(2.85f, y, 3.65f), 0f);
            PlaceLib("LIB-ADMN-004", g, new Vector3(2.85f, y + 0.882f, 3.65f), 0f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(2.85f, y, 4.42f), 180f);
            GroundShadow(g, "KA2F NS Counter", new Vector3(2.00f, y, 3.65f), 3.45f, 1.05f);
            // Hero Nurse Call Master Station (16 wards!) + Ward Duty Roster + Analog Clock on West & North walls
            PlaceLib("LIB-CLIN-031", g, new Vector3(-2.06f, y + 1.54f, 4.10f), -90f);
            PlaceLib("LIB-ADMN-031", g, new Vector3(-2.06f, y + 1.56f, 2.35f), -90f);
            PlaceLib("LIB-MEP-031", g, new Vector3(-2.06f, y + 2.48f, 3.25f), -90f);
            PlaceLib("LIB-ADMN-017", g, new Vector3(5.25f, y + 1.48f, 0.56f), 180f);
            // Standing Double-Locked Duty Medicine Cupboard (Poison A-B!) + 12-Slot Chart Rack + Injection Cart + Prep Cabinet + Vaccine Fridge + ECG + Scale!
            PlaceLib("LIB-CLIN-032", g, new Vector3(-1.55f, y, 6.20f), -90f);
            GroundShadow(g, "KA2F NS MedCupboard", new Vector3(-1.55f, y, 6.20f), 0.58f, 1.15f);
            PlaceLib("LIB-WARD-015", g, new Vector3(-0.35f, y, 5.45f), 12f);
            PlaceLib("LIB-CLIN-013", g, new Vector3(4.35f, y, 4.10f), -22f);
            PlaceClinicalPrepStation(g, repB, new Vector3(1.85f, y, 7.62f), 0f, withSterilizer: false);
            PlaceLib("LIB-CLIN-024", g, new Vector3(3.65f, y, 7.35f), 0f);
            PlaceLib("LIB-CLIN-016", g, new Vector3(4.85f, y, 6.50f), 135f);
            PlaceLib("LIB-CLIN-022", g, new Vector3(5.65f, y, 1.45f), 180f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(0.15f, y, 7.45f), 0f);
            PlaceLib("LIB-HYGN-018", g, new Vector3(-2.06f, y + 1.38f, 5.15f), -90f);
            PlaceLib("LIB-MEP-040", g, new Vector3(1.85f, y + 1.66f, 7.82f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(1.85f, y + 3.00f, 7.82f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(2.00f, y + 3.55f, 3.65f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(2.00f, y + 3.55f, 6.60f), 90f);
            // East Nurse Waiting Lounge (south of Light Court, west of WC 2F)
            PlaceLib("LIB-ADMN-010", g, new Vector3(7.65f, y, 7.20f), 0f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(10.25f, y, 7.20f), 0f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(11.35f, y, 4.65f), 90f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(6.25f, y, 7.35f), 32f);
            PlaceLib("LIB-MEP-010", g, new Vector3(8.80f, y + 3.55f, 5.20f), 90f);
            InfrastructureSign("KA_TramDD2F", new Vector3(2.00f, y + 2.66f, 0.56f), Vector3.forward, new Vector2(1.18f, 0.34f), g);
            Lamp("KA-2F Nurse Station Tubes B", LightType.Point, new Vector3(2.00f, y + 3.18f, 4.50f), 3.8f, 12.5f, new Color(0.92f, 0.97f, 0.92f), repB);
            Lamp("KA-2F Nurse Desk Warm B", LightType.Point, new Vector3(1.35f, y + 1.65f, 3.65f), 1.85f, 5.2f, new Color(1.0f, 0.85f, 0.58f), repB);
            Lamp("KA-2F Nurse Night Moon R", LightType.Point, new Vector3(2.00f, y + 2.45f, 4.50f), 1.75f, 11.5f, new Color(0.50f, 0.70f, 0.88f), realR);

            // --- D. PHÒNG THỦ THUẬT – TIÊM 2F (x=[-10.75..-2.20], z=[8.00..14.15]) & SẢNH SÂN SÁNG 2F (x=[-2.10..5.45], z=[8.00..14.15]) ---
            AddClinicalRoomEnvelope(g, "KA-2F-Proc", y, 3.60f, -10.75f, -2.20f, 8.00f, 14.15f, buildFloor: false, buildCeiling: true, ceramicFloor: false, beamCount: 2, beamsAlongX: true);
            Surface("KA-2F-Proc Ceramic Overlay", new Vector3(-6.48f, y + 0.008f, 11.08f), new Vector3(8.45f, 0.012f, 6.05f), "LabCeramicTileR", "LabCeramicTileB", solid: false, tile: 1.6f, isStatic: true, parent: g);
            AddInteriorPartition(g, "KA-2F-Proc · Vách Đông", y, 3.60f, false, -2.18f, 8.00f, 14.15f, doorCenter: 11.10f, doorWidth: 1.32f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-2F-Proc · Vách Bắc", y, 3.60f, true, 14.18f, -10.75f, -2.18f);
            PlaceLib("LIB-CLIN-010", g, new Vector3(-8.85f, y, 10.65f), -90f);
            PlaceLib("LIB-CLIN-011", g, new Vector3(-8.85f, y, 11.60f), -90f);
            PlaceLib("LIB-CLIN-012", g, new Vector3(-7.75f, y, 12.15f), 0f);
            PlaceLib("LIB-CLIN-015", g, new Vector3(-9.85f, y, 9.55f), -135f);
            PlaceLib("LIB-CLIN-033", g, new Vector3(-5.25f, y, 9.25f), 180f);
            PlaceLib("LIB-CLIN-033", g, new Vector3(-3.85f, y, 9.25f), 180f);
            PlaceLib("LIB-CLIN-013", g, new Vector3(-6.35f, y, 10.45f), 15f);
            PlaceLib("LIB-CLIN-020", g, new Vector3(-7.45f, y, 9.85f), -25f);
            PlaceLib("LIB-CLIN-021", g, new Vector3(-10.15f, y, 12.35f), -90f);
            PlaceLib("LIB-CLIN-032", g, new Vector3(-10.22f, y, 13.45f), 0f);
            PlaceClinicalPrepStation(g, repB, new Vector3(-7.85f, y, 13.95f), 0f, withSterilizer: true);
            PlaceClinicalWashStation(g, repB, new Vector3(-4.45f, y, 13.95f), 0f, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-HYGN-004", g, new Vector3(-2.75f, y, 13.45f), 90f);
            PlaceLib("LIB-MEP-040", g, new Vector3(-6.15f, y + 1.62f, 8.12f), 180f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-6.15f, y + 2.98f, 8.12f), 180f);
            PlaceLib("LIB-MEP-039", g, new Vector3(-9.50f, y + 2.75f, 14.05f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-6.45f, y + 3.55f, 11.10f), 90f);
            AddEquipmentDrain("CAMPUS_WINGS", "KA-2F-Proc · Phễu sàn thủ thuật", new Vector3(-4.45f, y + 0.015f, 13.15f));
            PlaceDoorSignAndCallDome(g, "KA_ThuThuat2F", new Vector3(-2.18f, y, 11.10f), Vector3.right, y);
            Lamp("KA-2F Proc Tubes B", LightType.Point, new Vector3(-6.45f, y + 3.15f, 11.10f), 3.6f, 11f, new Color(0.92f, 0.98f, 0.94f), repB);

            // Sảnh Sân Sáng 2F (overlooking Inner Light Court at x=5.6) + DEC-WORLD-12 2F East Light Court Gallery (x=[14.22..17.78], z=[7.92..14.24] — closes A19!)
            AddClinicalRoomEnvelope(g, "KA-2F-LightGallery", y, 3.60f, -2.10f, 5.48f, 8.00f, 14.15f, buildFloor: false, buildCeiling: true, beamCount: 1, beamsAlongX: true);
            PlaceLib("LIB-ADMN-010", g, new Vector3(4.55f, y, 11.10f), 90f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(4.85f, y, 8.65f), 135f);
            PlaceLib("LIB-MEP-036", g, new Vector3(-2.04f, y + 2.42f, 13.45f), -90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(5.36f, y + 2.98f, 11.10f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(1.65f, y + 3.55f, 11.10f), 0f);

            AddClinicalRoomEnvelope(g, "KA-2F-EastLightGallery", y, 3.60f, 14.22f, 17.78f, 7.92f, 14.22f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-2F-EastGal · Vách Nam", y, 3.60f, true, 7.92f, 14.22f, 17.78f, doorCenter: 16.00f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-2F P205 · Vách Nam Đông", y, 3.60f, true, 14.24f, 14.18f, 17.80f);
            WallTrimRun(g, "KA-2F-EastGal · Đông", y, false, 17.70f, -1f, 8.05f, 14.10f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(17.15f, y, 11.10f), 90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(15.25f, y, 13.55f), 0f);
            PlaceLib("LIB-MEP-003", g, new Vector3(16.75f, y + 1.24f, 14.12f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(16.00f, y + 3.55f, 11.10f), 0f);
            Lamp("KA-2F East LightGallery B", LightType.Point, new Vector3(16.00f, y + 3.15f, 11.10f), 3.0f, 9.5f, new Color(0.90f, 0.96f, 0.90f), repB);
            Lamp("KA-2F East LightGallery R", LightType.Point, new Vector3(16.00f, y + 2.40f, 11.10f), 1.45f, 9.0f, new Color(0.50f, 0.68f, 0.86f), realR);

            // --- E. P.205 (x=[10.00..17.75], z=[14.25..22.90]), P.207 (x=[10.00..17.75], z=[23.00..31.80]) & P.206 (x=[-10.75..-2.20], z=[14.25..22.90]) ---
            // Note: P.205 south windows look directly into Inner Light Court (visible from Room 101!)
            AddInteriorPartition(g, "KA-2F P205 · Vách Tây", y, 3.60f, false, 10.02f, 14.22f, 22.95f, doorCenter: 18.60f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-2F P205-207 · Vách ngăn", y, 3.60f, true, 22.98f, 10.02f, 17.78f);
            AddInteriorPartition(g, "KA-2F P207 · Vách Tây", y, 3.60f, false, 10.02f, 22.98f, 31.85f, doorCenter: 27.40f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-2F P207 · Vách Bắc", y, 3.60f, true, 31.88f, 10.02f, 17.78f);
            AddMeasuredFourBedWardRoom(g, realR, repB, "KA-2F · P205", "KA_P205", y, 10.08f, 17.70f, 14.28f, 22.90f, doorOnSouth: false, doorOnWest: true, doorOnEast: false);
            AddMeasuredFourBedWardRoom(g, realR, repB, "KA-2F · P207", "KA_P207", y, 10.08f, 17.70f, 23.04f, 31.80f, doorOnSouth: false, doorOnWest: true, doorOnEast: false);
            // 2F East Corridor between S3/LightCourt and P.205/P.207 (x=[5.58..9.95], z=[14.25..31.85])
            AddClinicalRoomEnvelope(g, "KA-2F-EastCorr", y, 3.60f, 5.58f, 9.95f, 14.25f, 31.85f, buildFloor: true, buildCeiling: true, beamCount: 3, beamsAlongX: true);
            foreach (float pz in new[] { 17.5f, 23.0f, 28.5f })
            {
                PlaceLib("LIB-MEP-010", g, new Vector3(7.75f, y + 3.55f, pz), 0f);
                PlaceLib("LIB-MEP-038", g, new Vector3(9.72f, y + 3.44f, pz), 90f);
            }
            PlaceLib("LIB-MEP-003", g, new Vector3(5.68f, y + 1.24f, 25.50f), -90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(5.68f, y + 2.98f, 29.80f), -90f);

            // P.206 West Inpatient Ward (x=[-10.75..-2.20], z=[14.25..22.90])
            AddInteriorPartition(g, "KA-2F P206 · Vách Đông", y, 3.60f, false, -2.18f, 14.22f, 22.95f, doorCenter: 18.60f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-2F P206 · Vách Bắc", y, 3.60f, true, 22.98f, -10.75f, -2.18f);
            AddMeasuredFourBedWardRoom(g, realR, repB, "KA-2F · P206", "KA_P206", y, -10.70f, -2.24f, 14.28f, 22.90f, doorOnSouth: false, doorOnWest: false, doorOnEast: true);
            // 2F West Corridor (x=[-2.10..2.40], z=[14.25..31.85])
            AddClinicalRoomEnvelope(g, "KA-2F-WestCorr", y, 3.60f, -2.10f, 2.40f, 14.25f, 22.98f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            PlaceLib("LIB-MEP-010", g, new Vector3(0.15f, y + 3.55f, 18.60f), 0f);
            PlaceLib("LIB-MEP-036", g, new Vector3(2.30f, y + 2.42f, 21.80f), 90f);

            // --- F. KA-2F-UTIL · KHU WC, PHÒNG ĐỒ BẨN (SLUICE) & KHO ĐỒ SẠCH 2F (x=[-10.75..2.38], z=[23.02..31.85], west of S3!) ---
            AddClinicalRoomEnvelope(g, "KA-2F-Util", y, 3.60f, -10.75f, 2.38f, 23.02f, 31.85f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            Surface("KA-2F-Util Ceramic Wet Zone", new Vector3(-7.60f, y + 0.008f, 27.45f), new Vector3(6.25f, 0.012f, 8.75f), "LabCeramicTileR", "LabCeramicTileB", solid: false, tile: 1.6f, isStatic: true, parent: g);
            AddInteriorPartition(g, "KA-2F-Util · Vách ngăn Bẩn-Sạch", y, 3.60f, false, -4.45f, 23.02f, 31.85f); // Strict clean/dirty wall!
            AddInteriorPartition(g, "KA-2F-Util · Vách WC-Sluice", y, 3.60f, true, 27.45f, -10.75f, -4.45f);
            // 2F Patient WC West
            PlaceClinicalWCStall(g, repB, new Vector3(-9.65f, y, 23.15f), 180f, y, "CAMPUS_WINGS", "KA-2F WC Stall 1");
            PlaceClinicalWCStall(g, repB, new Vector3(-7.45f, y, 23.15f), 180f, y, "CAMPUS_WINGS", "KA-2F WC Stall 2");
            PlaceClinicalWashStation(g, repB, new Vector3(-5.65f, y, 27.28f), 0f, addHandwashPoster: true, addBin: true);
            PlaceLib("LIB-MEP-039", g, new Vector3(-5.65f, y + 2.75f, 23.14f), 180f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-7.60f, y + 3.55f, 25.20f), 90f);
            InfrastructureSign("KA_WC_1F2F", new Vector3(-4.56f, y + 2.46f, 25.20f), Vector3.left, new Vector2(0.84f, 0.28f), g);
            // 2F Sluice Room (Dirty Utility)
            PlaceLib("LIB-HYGN-016", g, new Vector3(-9.55f, y, 31.25f), 0f);
            PlaceLib("LIB-HYGN-017", g, new Vector3(-7.55f, y, 31.25f), 0f);
            PlaceClinicalLinenCart(g, repB, new Vector3(-5.35f, y, 30.80f), 90f);
            PlaceLib("LIB-HYGN-004", g, new Vector3(-9.95f, y, 28.40f), -90f);
            PlaceLib("LIB-HYGN-019", g, new Vector3(-5.45f, y, 28.05f), 180f);
            PlaceLib("LIB-MEP-039", g, new Vector3(-8.55f, y + 2.75f, 31.72f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-7.60f, y + 3.55f, 29.60f), 90f);
            AddEquipmentDrain("CAMPUS_WINGS", "KA-2F · Phễu sàn Sluice 2F", new Vector3(-8.65f, y + 0.015f, 30.10f));
            InfrastructureSign("KA_DoBan", new Vector3(-4.56f, y + 2.46f, 29.60f), Vector3.left, new Vector2(0.88f, 0.28f), g);
            // 2F Clean Linen & Supply Store (x=[-4.35..2.32], z=[23.02..31.85])
            PlaceLib("LIB-SERV-019", g, new Vector3(-3.35f, y, 24.45f), -90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(-3.35f, y, 26.85f), -90f);
            PlaceClinicalStockBay(g, repB, new Vector3(1.92f, y, 25.00f), 90f);
            PlaceClinicalStockBay(g, repB, new Vector3(1.92f, y, 27.60f), 90f);
            PlaceLib("LIB-SERV-017", g, new Vector3(-0.85f, y, 29.50f), 15f);
            PlaceLib("LIB-HYGN-018", g, new Vector3(2.26f, y + 1.38f, 30.50f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-1.05f, y + 3.55f, 27.40f), 0f);
            InfrastructureSign("KA_DoSach", new Vector3(-1.05f, y + 2.46f, 23.14f), Vector3.forward, new Vector2(0.88f, 0.28f), g);
            Lamp("KA-2F Util Zone B", LightType.Point, new Vector3(-4.50f, y + 3.15f, 27.45f), 3.4f, 13f, new Color(0.90f, 0.96f, 0.91f), repB);

            // --- G. 2F NORTH & EAST-NORTH CLOSURE (Doctors Office + 2F K-C Link + 2F Staff On-Call — ZERO voids around LOC05/LOC06!) ---
            // 1) Phòng Bác sĩ Điều trị Nội khoa 2F (x=[7.62..17.78], z=[31.95..39.85], east of LOC05!)
            AddClinicalRoomEnvelope(g, "KA-2F-DocOffice", y, 3.60f, 7.62f, 17.78f, 31.95f, 39.85f, buildFloor: true, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            foreach (float dx in new[] { 10.2f, 13.0f, 15.8f })
            {
                PlaceLib("LIB-ADMN-006", g, new Vector3(dx, y, 34.40f), 0f);
                PlaceLib("LIB-CLIN-026", g, new Vector3(dx, y + 0.882f, 34.40f), 0f);
                PlaceLib("LIB-ADMN-008", g, new Vector3(dx, y, 35.15f), 180f);
            }
            PlaceLib("LIB-CLIN-034", g, new Vector3(12.80f, y + 1.62f, 39.72f), 0f); // 4-Bay X-Ray Viewbox!
            PlaceLib("LIB-ADMN-031", g, new Vector3(7.76f, y + 1.58f, 35.60f), -90f);
            PlaceLib("LIB-ADMN-012", g, new Vector3(17.22f, y, 37.80f), 90f);
            PlaceLib("LIB-ADMN-011", g, new Vector3(8.18f, y, 38.60f), -90f);
            PlaceLib("LIB-ADMN-016", g, new Vector3(8.15f, y, 32.65f), -90f);
            PlaceLib("LIB-MEP-008", g, new Vector3(12.80f, y + 2.98f, 39.72f), 0f);
            PlaceLib("LIB-MEP-013", repB, new Vector3(16.95f, y, 33.15f), 145f, pairRBOverride: false);
            PlaceLib("LIB-MEP-010", g, new Vector3(12.70f, y + 3.55f, 35.80f), 90f);
            InfrastructureSign("KA_BSNoi2F", new Vector3(10.50f, y + 2.46f, 32.02f), Vector3.forward, new Vector2(0.96f, 0.28f), g);
            Lamp("KA-2F DocOffice B", LightType.Point, new Vector3(12.70f, y + 3.15f, 35.80f), 3.4f, 11.5f, new Color(0.94f, 0.96f, 0.88f), repB);

            // 2) 2F North-East K-C Link Corridor (x=[5.55..9.85], z=[38.30..49.80], flanking LOC06 East!)
            AddClinicalRoomEnvelope(g, "KA-2F-KCLink", y, 3.60f, 5.55f, 9.85f, 38.30f, 49.80f, buildFloor: true, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            PlaceLib("LIB-ARCH-027", g, new Vector3(5.60f, y, 41.80f), 0f);
            PlaceLib("LIB-ARCH-027", g, new Vector3(5.60f, y, 46.20f), 0f);
            PlaceLib("LIB-MEP-036", g, new Vector3(5.68f, y + 2.42f, 48.20f), -90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(9.72f, y + 2.98f, 47.60f), 90f);
            PlaceLib("LIB-MEP-041", g, new Vector3(7.65f, y + 1.58f, 49.68f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(7.70f, y + 3.55f, 44.00f), 0f);
            InfrastructureSign("KA_LinkKC", new Vector3(9.74f, y + 2.66f, 47.60f), Vector3.left, new Vector2(1.12f, 0.34f), g);

            // 3) 2F North-West Nursing On-Call Room (x=[-5.85..2.45], z=[38.30..49.80], flanking LOC06 West!)
            AddClinicalRoomEnvelope(g, "KA-2F-NurseOnCall", y, 3.60f, -5.85f, 2.45f, 38.30f, 49.80f, buildFloor: true, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-4.25f, y, 42.20f), -90f);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-4.25f, y, 46.40f), -90f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(1.05f, y, 41.60f), 90f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(1.68f, y, 41.60f), -90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(1.72f, y, 46.80f), 90f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(-1.85f, y, 49.30f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-1.85f, y + 2.98f, 49.68f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-1.70f, y + 3.55f, 44.00f), 0f);
            Lamp("KA-2F North Core B", LightType.Point, new Vector3(-1.70f, y + 3.15f, 44.00f), 3.0f, 12f, new Color(0.94f, 0.94f, 0.86f), repB);
        }

        // =========================================================================================
        // 3. THIRD FLOOR 3F (Y = +8.00m) — CORE 03 §3.1 TRUE PROGRAM:
        //    KA-301 Clinical Briefing & X-Ray Consultation + Dept Chief Office + 3F Foyer,
        //    KA-302 1987–1999 Medical Records Archive,
        //    KA-303 On-Call Doctors Dorm + 3F Staff WC + Reserve Medical Equipment Store + 3F Corridor
        // =========================================================================================
        private void BuildMainBlock_3F_AdminBriefingArchiveOnCall(Transform perm, Transform realR, Transform repB)
        {
            const float y = ArchiveLevel; // 8.0f
            var g = Group("KA-3F · Clinical Briefing, Archive 1987-1999 & On-Call", perm);

            // --- A. KA-301 · PHÒNG GIAO BAN KHOA & HỘI CHẨN (x=[-14.85..-1.50], z=[-7.78..7.85]) + 3F STRETCHER LIFT LOBBY ---
            AddClinicalRoomEnvelope(g, "KA-301-Briefing", y, 3.60f, -14.85f, -1.50f, -7.78f, 7.85f, buildFloor: false, buildCeiling: true, beamCount: 3, beamsAlongX: true);
            AddInteriorPartition(g, "KA-301 · Vách Đông", y, 3.60f, false, -1.48f, -7.78f, 7.85f, doorCenter: 4.20f, doorWidth: 1.50f, doorHeight: 2.64f);
            // DEC-WORLD-12 (R104): 3F Stretcher Lift Landing & Lobby (x=[-14.85..-11.00], z=[5.42..7.85]) facing Lift Shaft [-11.00..-8.32, 5.54..7.76]!
            AddLiftLanding(g, realR, repB, ArchiveLevel + 0.03f);
            AddInteriorPartition(g, "KA-3F LiftLobby · Vách Nam", y, 3.60f, true, 5.42f, -14.85f, -11.00f, doorCenter: -12.95f, doorWidth: 1.60f, doorHeight: 2.64f);
            PlaceLib("LIB-MEP-042", g, new Vector3(-11.08f, y + 1.56f, 5.52f), 90f); // 3F Lift usage & stretcher rules
            PlaceLib("LIB-MEP-036", g, new Vector3(-14.74f, y + 2.38f, 6.65f), -90f); // 3F Lift lobby convex mirror
            PlaceLib("LIB-MEP-035", g, new Vector3(-12.95f, y + 2.98f, 7.72f), 0f);   // 3F Lift lobby twin-spot emergency light
            WallTrimRun(g, "KA-301 · Đông", y, false, -1.56f, -1f, -7.65f, 3.20f);
            // Presidium conference tables + podium + audience briefing rows + DUAL 4-Bay X-Ray Viewboxes cleanly clear of 3F Lift Shaft!
            PlaceLib("LIB-ADMN-027", g, new Vector3(-8.40f, y, 3.55f), 0f);
            PlaceLib("LIB-ADMN-027", g, new Vector3(-4.40f, y, 3.55f), 0f);
            PlaceLib("LIB-ADMN-024", g, new Vector3(-11.35f, y, 3.45f), -20f);
            PlaceLib("LIB-CLIN-034", g, new Vector3(-6.45f, y + 1.66f, 7.72f), 0f);  // Left 4-Bay X-Ray Viewbox (east of shaft!)
            PlaceLib("LIB-CLIN-034", g, new Vector3(-3.35f, y + 1.66f, 7.72f), 0f);  // Right 4-Bay X-Ray Viewbox!
            PlaceLib("LIB-ADMN-031", g, new Vector3(-1.58f, y + 1.60f, 6.35f), 90f); // Dept Shift & Critical Roster!
            foreach (float rz in new[] { 0.40f, -2.20f, -4.80f })
            {
                PlaceLib("LIB-ADMN-026", g, new Vector3(-11.20f, y, rz), 180f);
                PlaceLib("LIB-ADMN-026", g, new Vector3(-5.80f, y, rz), 180f);
            }
            PlaceLib("LIB-ADMN-012", g, new Vector3(-2.05f, y, -4.80f), 90f);
            PlaceLib("LIB-ADMN-012", g, new Vector3(-2.05f, y, -1.40f), 90f);
            PlaceLib("LIB-MEP-027", g, new Vector3(-1.58f, y + 1.82f, 1.45f), 90f);
            PlaceLib("LIB-MEP-027", g, new Vector3(-1.58f, y + 1.82f, -3.10f), 90f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(-14.10f, y, 4.75f), 25f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(-2.35f, y, 6.95f), -35f);
            PlaceLib("LIB-MEP-011", g, new Vector3(-8.20f, y + 3.52f, 2.20f), 0f);
            PlaceLib("LIB-MEP-011", g, new Vector3(-8.20f, y + 3.52f, -3.60f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-14.72f, y + 2.98f, 1.50f), -90f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-14.72f, y + 2.98f, -3.50f), -90f);
            PlaceLib("LIB-MEP-013", repB, new Vector3(-14.10f, y, -0.80f), -100f, pairRBOverride: false);
            PlaceLib("LIB-MEP-013", repB, new Vector3(-2.35f, y, -0.80f), 100f, pairRBOverride: false);
            foreach (float lz in new[] { 5.2f, 0.2f, -4.8f })
            {
                PlaceLib("LIB-MEP-010", g, new Vector3(-11.2f, y + 3.55f, lz), 90f);
                PlaceLib("LIB-MEP-010", g, new Vector3(-5.2f, y + 3.55f, lz), 90f);
            }
            InfrastructureSign("KA_GiaoBan3F", new Vector3(-1.38f, y + 2.82f, 4.20f), Vector3.right, new Vector2(1.08f, 0.30f), g);
            Lamp("KA-301 Briefing Warm Wash B", LightType.Point, new Vector3(-8.20f, y + 3.10f, 4.60f), 4.0f, 14f, new Color(0.96f, 0.94f, 0.84f), repB);
            Lamp("KA-301 Briefing Rear B", LightType.Point, new Vector3(-8.20f, y + 3.10f, -3.20f), 3.6f, 13f, new Color(0.92f, 0.96f, 0.90f), repB);
            Lamp("KA-301 Night Moon R", LightType.Point, new Vector3(-8.20f, y + 2.45f, 0.50f), 1.85f, 14f, new Color(0.48f, 0.68f, 0.88f), realR);

            // --- B. PHÒNG TRƯỞNG KHOA NỘI (x=[-1.40..5.45], z=[-7.78..0.38]) & SẢNH 3F (x=[-1.40..5.45], z=[0.42..7.85]) ---
            AddClinicalRoomEnvelope(g, "KA-301-ChiefFoyer", y, 3.60f, -1.40f, 5.45f, -7.78f, 7.85f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-301-Chief · Vách Bắc", y, 3.60f, true, 0.40f, -1.40f, 5.45f, doorCenter: 2.00f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-302 · Vách Tây chống cháy", y, 3.60f, false, 5.48f, -7.78f, 7.85f, doorCenter: 4.20f, doorWidth: 1.40f, doorHeight: 2.64f);
            // Dept Chief Office
            PlaceLib("LIB-ADMN-006", g, new Vector3(2.20f, y, -4.85f), 180f);
            PlaceLib("LIB-ADMN-007", g, new Vector3(2.20f, y + 0.882f, -4.85f), 180f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(2.20f, y, -5.60f), 0f);
            PlaceLib("LIB-ADMN-014", g, new Vector3(2.05f, y, -1.65f), 0f);
            PlaceLib("LIB-ADMN-012", g, new Vector3(4.95f, y, -4.60f), 90f);
            PlaceLib("LIB-ADMN-011", g, new Vector3(4.95f, y, -2.05f), 90f);
            PlaceLib("LIB-ADMN-016", g, new Vector3(-0.85f, y, -0.45f), -90f);
            PlaceLib("LIB-MEP-027", g, new Vector3(-1.32f, y + 1.82f, -4.85f), -90f);
            PlaceLib("LIB-MEP-008", g, new Vector3(2.00f, y + 2.98f, 0.28f), 0f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(-0.85f, y, -7.10f), 45f);
            PlaceLib("LIB-MEP-010", g, new Vector3(2.00f, y + 3.55f, -3.60f), 90f);
            InfrastructureSign("KA_TruongKhoa3F", new Vector3(2.00f, y + 2.82f, 0.52f), Vector3.forward, new Vector2(0.96f, 0.28f), g);
            Lamp("KA-301 Chief Warm Lamp B", LightType.Point, new Vector3(2.20f, y + 2.45f, -4.60f), 3.0f, 9.5f, new Color(0.98f, 0.88f, 0.68f), repB);
            // 3F Central Foyer
            PlaceLib("LIB-ADMN-010", g, new Vector3(2.00f, y, 7.15f), 0f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(4.85f, y, 7.30f), 0f);
            PlaceLib("LIB-MEP-041", g, new Vector3(3.85f, y + 1.58f, 0.52f), 180f);
            PlaceLib("LIB-MEP-037", g, new Vector3(-0.35f, y + 1.52f, 0.52f), 180f);
            PlaceLib("LIB-MEP-003", g, new Vector3(5.38f, y + 1.24f, 1.95f), 90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(2.00f, y + 2.98f, 7.72f), 0f);
            PlaceLib("LIB-MEP-036", g, new Vector3(5.36f, y + 2.42f, 6.85f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(2.00f, y + 3.55f, 4.20f), 90f);

            // --- C. KA-302 · KHO LƯU HỒ SƠ BỆNH ÁN 1987–1999 (x=[5.56..17.78], z=[-7.78..7.85]) ---
            AddClinicalRoomEnvelope(g, "KA-302-Archive", y, 3.60f, 5.56f, 17.78f, -7.78f, 7.85f, buildFloor: false, buildCeiling: true, beamCount: 3, beamsAlongX: true);
            // 8 Double-Sided Metal Archive Shelf Racks arranged in 4 clean walkable rows
            foreach (float ax in new[] { 8.4f, 11.4f, 14.4f, 16.8f })
            {
                PlaceLib("LIB-ADMN-018", g, new Vector3(ax, y, -4.60f), 0f);
                PlaceLib("LIB-ADMN-018", g, new Vector3(ax, y, 1.20f), 0f);
            }
            // Stacked 1987-1999 banker boxes + Archive Reading Lectern + Folding Step-Ladder + Fire Protection + R Spilled Files!
            foreach (var bp in new[]
            {
                new Vector3(6.65f, y, -6.85f), new Vector3(9.85f, y, -6.85f), new Vector3(12.85f, y, -6.85f),
                new Vector3(15.85f, y, -6.85f), new Vector3(16.95f, y, 6.85f), new Vector3(13.60f, y, 6.85f),
            })
                PlaceLib("LIB-ADMN-021", g, bp, 180f);
            // Clean wooden archive reading desk + desktop file organizer + archive chair (replaces multi-part ArchiveEquipment!)
            PlaceLib("LIB-ADMN-006", g, new Vector3(8.20f, y, 5.45f), 0f);
            PlaceLib("LIB-ADMN-028", g, new Vector3(8.20f, y + 0.882f, 5.45f), 0f);
            PlaceLib("LIB-ADMN-020", g, new Vector3(8.20f, y, 4.65f), 180f);
            PlaceLib("LIB-ADMN-022", g, new Vector3(12.85f, y, -1.65f), -25f);
            PlaceLib("LIB-MEP-003", g, new Vector3(5.68f, y + 1.24f, 6.35f), -90f);
            PlaceLib("LIB-MEP-004", g, new Vector3(5.68f, y + 1.15f, -1.20f), -90f);
            PlaceLib("LIB-MEP-025", g, new Vector3(5.68f, y + 1.58f, 2.20f), -90f);
            PlaceLib("LIB-MEP-013", g, new Vector3(6.45f, y, 2.85f), -125f);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(9.85f, y, -1.60f), 18f, pairRBOverride: false, forceAgedOverride: true);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(15.20f, y, 4.85f), -52f, pairRBOverride: false, forceAgedOverride: true);
            foreach (float lz in new[] { -4.6f, 1.2f, 5.6f })
            {
                PlaceLib("LIB-MEP-010", g, new Vector3(9.8f, y + 3.55f, lz), 90f);
                PlaceLib("LIB-MEP-010", g, new Vector3(15.4f, y + 3.55f, lz), 90f);
            }
            InfrastructureSign("KA_KhoHS3F", new Vector3(5.38f, y + 2.82f, 4.20f), Vector3.left, new Vector2(1.08f, 0.30f), g);
            Decal("KA-302 · Dust floor R", "FloorScuffGrime", new Vector3(11.6f, y + 0.012f, 0.2f), Vector3.up, 5.5f, 7.2f, 0.14f, realR, 0.62f);
            Lamp("KA-302 Archive Tubes B", LightType.Point, new Vector3(11.6f, y + 3.15f, 0.2f), 3.6f, 15f, new Color(0.94f, 0.94f, 0.84f), repB);
            Lamp("KA-302 Archive Warm R", LightType.Point, new Vector3(10.5f, y + 2.45f, 1.5f), 1.80f, 13.5f, new Color(0.54f, 0.72f, 0.86f), realR);

            // --- D. KA-303 · NGHỈ TRỰC BÁC SĨ, WC NHÂN VIÊN 3F, KHO THIẾT BỊ DỰ PHÒNG & HÀNH LANG NỐI LOC07/08 ---
            // (x=[-14.85..10.25], z=[14.25..29.35] + West LightCourt Gallery x=[-14.85..5.45], z=[8.00..14.15] — 100% clear of LOC07/LOC08 z>=29.5!)
            AddClinicalRoomEnvelope(g, "KA-303-Gallery", y, 3.60f, -14.85f, 5.45f, 8.00f, 14.18f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: false);
            AddClinicalRoomEnvelope(g, "KA-303-Main", y, 3.60f, -14.85f, 10.25f, 14.18f, 29.35f, buildFloor: false, buildCeiling: true, beamCount: 3, beamsAlongX: true);
            // South enclosure partition along z=14.18 separating KA-303 Dorm & WC from the 3F Light Court Gallery!
            AddInteriorPartition(g, "KA-303 · Vách Nam Dorm", y, 3.60f, true, 14.18f, -14.85f, -4.95f, doorCenter: -9.80f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-303 · Vách Nam WC", y, 3.60f, true, 14.18f, -4.95f, 5.45f);
            AddInteriorPartition(g, "KA-303 · Vách Bắc hành lang", y, 3.60f, true, 25.60f, -14.85f, 10.25f, doorCenter: -9.80f, doorWidth: 1.28f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-303 · Vách Dorm-WC", y, 3.60f, false, -4.95f, 14.18f, 25.60f);
            AddInteriorPartition(g, "KA-303 · Vách WC-KhoTB", y, 3.60f, false, 1.45f, 14.18f, 25.60f, doorCenter: 22.80f, doorWidth: 1.40f, doorHeight: 2.64f);
            AddInteriorPartition(g, "KA-303 · Vách Bắc WC", y, 3.60f, true, 20.55f, -4.95f, 1.45f, doorCenter: -1.80f, doorWidth: 0.96f);

            // 1) Phòng Nghỉ trực Bác sĩ 3F (x=[-14.85..-5.00], z=[14.25..25.50]) — 4 Bunk Beds + 2 Desks + Water + AC!
            PlaceLib("LIB-ADMN-030", g, new Vector3(-13.10f, y, 16.40f), -90f);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-13.10f, y, 19.20f), -90f);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-13.10f, y, 22.00f), -90f);
            PlaceLib("LIB-ADMN-030", g, new Vector3(-6.75f, y, 16.40f), 90f);
            PlaceLib("LIB-ADMN-006", g, new Vector3(-6.45f, y, 20.40f), 90f);
            PlaceLib("LIB-CLIN-026", g, new Vector3(-6.45f, y + 0.882f, 20.40f), 90f);
            PlaceLib("LIB-ADMN-008", g, new Vector3(-5.80f, y, 20.40f), -90f);
            PlaceLib("LIB-ADMN-011", g, new Vector3(-5.55f, y, 23.60f), 90f);
            PlaceLib("LIB-ADMN-016", g, new Vector3(-8.20f, y, 25.10f), 0f);
            PlaceLib("LIB-HYGN-011", g, new Vector3(-11.40f, y, 25.15f), 0f);
            PlaceLib("LIB-MEP-008", g, new Vector3(-9.80f, y + 2.98f, 14.32f), 180f);
            PlaceLib("LIB-MEP-031", g, new Vector3(-5.08f, y + 2.40f, 20.40f), 90f);
            PlaceLib("LIB-MEP-013", repB, new Vector3(-9.80f, y, 21.80f), 150f, pairRBOverride: false);
            PlaceLib("LIB-MEP-010", g, new Vector3(-9.80f, y + 3.55f, 19.60f), 0f);
            InfrastructureSign("KA_NghiTruc3F", new Vector3(-9.80f, y + 2.82f, 25.72f), Vector3.forward, new Vector2(1.04f, 0.28f), g);

            // 2) WC Nhân viên 3F (x=[-4.85..1.35], z=[14.25..20.45])
            Surface("KA-303 WC Ceramic", new Vector3(-1.75f, y + 0.008f, 17.35f), new Vector3(6.15f, 0.012f, 6.10f), "LabCeramicTileR", "LabCeramicTileB", solid: false, tile: 1.6f, isStatic: true, parent: g);
            PlaceClinicalWCStall(g, repB, new Vector3(-3.65f, y, 14.38f), 180f, y, "CAMPUS_WINGS", "KA-3F WC Stall 1");
            PlaceClinicalWCStall(g, repB, new Vector3(-1.35f, y, 14.38f), 180f, y, "CAMPUS_WINGS", "KA-3F WC Stall 2");
            PlaceClinicalWashStation(g, repB, new Vector3(0.45f, y, 20.38f), 0f, addHandwashPoster: true, addBin: true);
            PlaceClinicalWashStation(g, repB, new Vector3(-3.65f, y, 20.38f), 0f, addHandwashPoster: false, addBin: false);
            PlaceLib("LIB-MEP-039", g, new Vector3(0.45f, y + 2.75f, 14.38f), 180f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-1.75f, y + 3.55f, 17.35f), 90f);
            InfrastructureSign("KA_WC_1F2F", new Vector3(-1.80f, y + 2.46f, 20.66f), Vector3.forward, new Vector2(0.84f, 0.28f), g);

            // 3) Kho Thiết bị Y tế Dự phòng 3F (x=[1.55..10.20], z=[14.25..25.50])
            PlaceLib("LIB-SERV-019", g, new Vector3(9.45f, y, 16.20f), 90f);
            PlaceLib("LIB-SERV-019", g, new Vector3(9.45f, y, 18.80f), 90f);
            PlaceClinicalStockBay(g, repB, new Vector3(9.80f, y, 21.80f), 90f);
            PlaceClinicalStockBay(g, repB, new Vector3(9.80f, y, 24.00f), 90f);
            PlaceClinicalStockBay(g, repB, new Vector3(5.60f, y, 14.55f), 180f);
            PlaceLib("LIB-CLIN-005", g, new Vector3(3.35f, y, 16.40f), 0f);
            PlaceLib("LIB-CLIN-005", g, new Vector3(5.25f, y, 16.40f), 0f);
            PlaceLib("LIB-SERV-018", g, new Vector3(2.85f, y, 19.60f), -45f);
            PlaceLib("LIB-SERV-018", g, new Vector3(4.15f, y, 19.60f), -25f);
            PlaceLib("LIB-WARD-007", g, new Vector3(6.85f, y, 19.20f), 12f);
            PlaceLib("LIB-WARD-007", g, new Vector3(7.45f, y, 19.60f), -18f);
            PlaceLib("LIB-CLIN-014", g, new Vector3(6.65f, y, 24.55f), 0f);
            PlaceLib("LIB-CLIN-016", g, new Vector3(4.85f, y, 24.35f), 165f);
            PlaceLib("LIB-SERV-017", g, new Vector3(5.80f, y, 21.50f), 40f);
            PlaceLib("LIB-MEP-003", g, new Vector3(1.68f, y + 1.24f, 16.20f), -90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(5.85f, y + 3.55f, 19.80f), 90f);
            InfrastructureSign("KA_KhoTB3F", new Vector3(1.34f, y + 2.82f, 22.80f), Vector3.left, new Vector2(1.04f, 0.28f), g);

            // 4) 3F North Corridor & West Light Court Gallery (z=[25.65..29.35] & z=[8.0..14.15])
            foreach (float cx in new[] { -11.0f, -5.0f, 1.0f, 7.0f })
                PlaceLib("LIB-MEP-010", g, new Vector3(cx, y + 3.55f, 27.50f), 90f);
            PlaceLib("LIB-MEP-037", g, new Vector3(-3.20f, y + 1.52f, 25.72f), 180f);
            PlaceLib("LIB-MEP-034", g, new Vector3(-1.20f, y + 1.56f, 25.72f), 180f);
            PlaceLib("LIB-MEP-003", g, new Vector3(4.80f, y + 1.24f, 25.72f), 180f);
            PlaceLib("LIB-MEP-041", g, new Vector3(7.40f, y + 1.58f, 25.72f), 180f);
            PlaceLib("LIB-MEP-036", g, new Vector3(10.12f, y + 2.42f, 27.50f), 90f);
            PlaceLib("LIB-MEP-035", g, new Vector3(-14.72f, y + 2.98f, 27.50f), -90f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(-6.50f, y, 11.10f), 0f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(-2.40f, y, 11.10f), 0f);
            PlaceLib("LIB-ADMN-010", g, new Vector3(1.50f, y, 11.10f), 0f);
            PlaceLib("LIB-ADMN-029", g, new Vector3(4.55f, y, 13.45f), 25f);
            PlaceLib("LIB-HYGN-020", g, new Vector3(-10.25f, y, 13.55f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-4.50f, y + 3.55f, 11.10f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(1.80f, y + 3.55f, 11.10f), 90f);
            Lamp("KA-303 Dorm & Equip B", LightType.Point, new Vector3(-9.50f, y + 3.15f, 20.50f), 3.4f, 13f, new Color(0.94f, 0.94f, 0.86f), repB);
            Lamp("KA-303 Equip Store B", LightType.Point, new Vector3(5.80f, y + 3.15f, 20.50f), 3.4f, 13f, new Color(0.90f, 0.96f, 0.92f), repB);
            Lamp("KA-303 North Corr B", LightType.Point, new Vector3(-2.00f, y + 3.15f, 27.50f), 3.2f, 14f, new Color(0.90f, 0.95f, 0.89f), repB);

            // --- E. DEC-WORLD-12: 3F EAST LIGHT COURT GALLERY (closes A19) & COMPLETE 3F PERIMETER ANNEXES (zero hollow voids around LOC07/LOC08!) ---
            AddClinicalRoomEnvelope(g, "KA-3F-EastLightGallery", y, 3.60f, 14.22f, 17.78f, 7.92f, 14.04f, buildFloor: false, buildCeiling: true, beamCount: 2, beamsAlongX: true);
            AddInteriorPartition(g, "KA-3F-EastGal · Vách Nam", y, 3.60f, true, 7.92f, 14.22f, 17.78f, doorCenter: 16.00f, doorWidth: 1.28f, doorHeight: 2.64f);
            PlaceLib("LIB-ADMN-018", g, new Vector3(17.10f, y, 11.10f), 90f);
            PlaceLib("LIB-ADMN-021", g, new Vector3(15.20f, y, 13.10f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(16.00f, y + 3.55f, 11.00f), 0f);
            Lamp("KA-3F East LightGallery B", LightType.Point, new Vector3(16.00f, y + 3.15f, 11.00f), 2.8f, 9.0f, new Color(0.92f, 0.95f, 0.88f), repB);

            // 3F West Cantilever Technical & Linen Annex (x=[-16.85..-3.62], z=[29.38..33.04] — clears S1 Archive Landing z>=33.15!)
            AddClinicalRoomEnvelope(g, "KA-303-WestAnnex", y, 3.60f, -16.85f, -3.62f, 29.38f, 33.04f, buildFloor: true, buildCeiling: true, beamCount: 2, beamsAlongX: false);
            PlaceClinicalStockBay(g, repB, new Vector3(-14.60f, y, 32.55f), 0f);
            PlaceClinicalStockBay(g, repB, new Vector3(-11.40f, y, 32.55f), 0f);
            PlaceLib("LIB-ADMN-021", g, new Vector3(-7.40f, y, 32.25f), 0f);
            PlaceLib("LIB-MEP-010", g, new Vector3(-10.50f, y + 3.55f, 31.20f), 90f);

            // 3F East & North Archive Reserve Annexes flanking LOC07/LOC08 (x=[3.62..10.38], z=[35.62..39.88] + x=[8.62..10.38], z=[29.38..35.62] + north service plenum)
            AddClinicalRoomEnvelope(g, "KA-303-EastAnnexN", y, 3.60f, 3.62f, 10.38f, 35.62f, 39.88f, buildFloor: true, buildCeiling: true, beamCount: 1, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-303-EastAnnexS", y, 3.60f, 8.62f, 10.38f, 29.38f, 35.62f, buildFloor: true, buildCeiling: true, beamCount: 1, beamsAlongX: true);
            AddClinicalRoomEnvelope(g, "KA-303-NorthPlenum", y, 3.60f, -16.85f, 3.62f, 38.38f, 39.88f, buildFloor: true, buildCeiling: true, beamCount: 0);
            PlaceLib("LIB-ADMN-018", g, new Vector3(6.80f, y, 38.60f), 0f);
            PlaceLib("LIB-ADMN-021", g, new Vector3(9.45f, y, 37.80f), 90f);
            PlaceLib("LIB-MEP-010", g, new Vector3(7.00f, y + 3.55f, 37.75f), 90f);
        }

        // =========================================================================================
        // 4. BASEMENT B1 (Y = -3.40m) — LOC09 TECHNICAL PLANT, LOC10 MORGUE HYGIENE & LOC11 SAFETY
        //    Strictly outside AP08/AP09/AP12/AP13, HunterOrderlyAI waypoints, PZ05/PZ07/E04_E07/CHAR007!
        // =========================================================================================
        private void BuildMainBlock_B1_InfraAndMorgueHygiene()
        {
            const float b1 = BasementLevel; // -3.40f
            var perm = Group("MainBlock K-A · B1 Clinical Infrastructure", zones["LOC09"].permanent);
            var repB = Group("MainBlock K-A · B1 Operational (B)", zones["LOC09"].report);

            // LOC09 Technical / MEP Hub (x=[4.5..10.5], z=[31.1..45.5])
            PlaceLib("LIB-MEP-034", perm, new Vector3(4.60f, b1 + 1.52f, 36.65f), -90f); // Main B1 Medical Gas Riser Shutoff ZVB!
            PlaceLib("LIB-MEP-037", perm, new Vector3(10.38f, b1 + 1.52f, 32.85f), 90f); // B1 Sub-Distribution Panel (clear of PZ05 at z=34.5!)
            PlaceLib("LIB-MEP-035", perm, new Vector3(4.60f, b1 + 2.58f, 32.25f), -90f); // Emergency twin-spot facing S2 descent
            PlaceLib("LIB-MEP-035", perm, new Vector3(10.38f, b1 + 2.58f, 44.35f), 90f); // Emergency twin-spot near north blueprints
            PlaceLib("LIB-MEP-039", perm, new Vector3(4.60f, b1 + 2.48f, 41.20f), -90f); // B1 mechanical exhaust fan
            InfrastructureSign("KA_B1Tech", new Vector3(7.00f, b1 + 2.66f, 31.22f), Vector3.forward, new Vector2(1.18f, 0.34f), perm);

            // LOC10 Morgue (x=[-1.5..4.5], z=[36..42]) — Handwash station, biohazard bin, sanitizer/gloves, exhaust fan & emergency light!
            // Strictly clear of AP09 (1.5,39), ColdBank (1.65,37.18), Autopsy (2.15,40.68), Mayo (3.55,40.65), Gurney (0.28,41.32), CHAR007 (-0.2,41.15)!
            PlaceClinicalWashStation(perm, repB, new Vector3(3.85f, b1, 41.88f), 0f, addHandwashPoster: false, addBin: true);
            PlaceLib("LIB-HYGN-018", perm, new Vector3(4.40f, b1 + 1.38f, 40.45f), 90f);  // Elbow sanitizer & glove/mask station
            PlaceLib("LIB-MEP-039", perm, new Vector3(0.25f, b1 + 2.48f, 41.88f), 0f);    // Morgue negative-pressure exhaust fan
            PlaceLib("LIB-MEP-035", perm, new Vector3(4.40f, b1 + 2.58f, 38.05f), 90f);   // Emergency twin-spot inside morgue door

            // LOC11 Ante-Wing C (x=[10.5..14.5], z=[39..45]) — clear of Mirror (12.5,39.22), G06 (14.5,42) & north door (12.5,45)!
            PlaceLib("LIB-MEP-035", perm, new Vector3(14.36f, b1 + 2.58f, 43.35f), 90f);  // Emergency twin-spot above G06 flank
            PlaceLib("LIB-MEP-039", perm, new Vector3(10.62f, b1 + 2.48f, 43.65f), -90f); // Corridor exhaust fan
        }
    }
}
