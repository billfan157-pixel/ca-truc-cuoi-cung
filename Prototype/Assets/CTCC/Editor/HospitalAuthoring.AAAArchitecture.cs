using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-14 · AAA Horror Hospital Architectural Craft & Clinical Film-Set Density Upgrade.
        ///
        /// Deploys Blender 4.5 sculpted 3D architectural kits (CTCC_ARCH_AAADetails.fbx, 2K Cycles PBR B/R)
        /// plus lived-in clinical film-set clutter across Hero Corridors (LOC02, HALL, P.101, LOC04, B1)
        /// and ALL Main Block K-A 1F clinical spaces (KA-102W, KA-101W, KA-103W, KA-KD-LINK, KA-107N,
        /// KA-108E1, KA-108E2, KA-108-HALL):
        ///   - Dropped acoustic T-bar ceilings (clean operational in B <-> sagging/missing plenum panels in R)
        ///   - Exposed overhead Unistrut MEP pipe racks (chilled water, O2/VAC/AIR med gas, perforated cable trays)
        ///   - Real 3D fractured plaster spalls exposing Vietnamese red-clay brick courses & 3D settlement cracks (R)
        ///   - Catenary sagging electrical & telecom cables + broken dangling ceiling wire drops (R)
        ///   - Recessed beveled aluminum/neoprene 3D floor expansion joints across major corridor bays
        ///   - Exposed vertical AC/clinical condensate drainpipes anchoring directional water/rust streaks
        ///   - Mid-room clinical furniture islands, rolling carts, trays & lived-in props breaking empty floor voids
        ///
        /// Strictly 100% non-solid (zero colliders), preserving 72/72 VerifyHospitalDimensions, Light Court open sky,
        /// S1/S2/S3 stairwells, Bed 4 alcove B purity (DEC-V361-CH01-01), LOC02/LOC03/LOC05 decal limits (<=24/room),
        /// and Save v7 contracts.
        /// </summary>
        private void BuildAAAArchitectureUpgrade()
        {
            if (!art || !multiScene) return;

            PlaceAAAArchDetails_HeroZones();
            PlaceAAAArchDetails_MainBlock1F_ClinicalFilmSets();
            PlaceAAAArchDetails_UpperAndBasement();
        }

        // Helper for CTCC_ARCH_AAADetails (Orientation for wall X=0/+X parts: West=0, East=180, South=-90, North=90;
        // for linear Y parts like MEP/ExpansionJoint: 0=along Z, 90=along X)
        private GameObject PlaceAAAArch(string part, Transform parent, Vector3 pos, float yaw = 0f,
            bool pairRB = true, bool forceAged = false, Vector3? scale = null, bool castShadows = false)
        {
            var go = PlaceBlenderPart("CTCC_ARCH_AAADetails", part, parent, pos, yaw,
                pairRB: pairRB, forceAged: forceAged, scale: scale, castShadows: castShadows);
            ConfigureAAAArchPerformance(go, part);
            return go;
        }

        private static void ConfigureAAAArchPerformance(GameObject holder, string partName)
        {
            if (holder == null) return;
            var renderers = holder.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return;
            foreach (var r in renderers)
            {
                r.receiveGI = ReceiveGI.LightProbes;
                UnityEditor.GameObjectUtility.SetStaticEditorFlags(r.gameObject, UnityEditor.StaticEditorFlags.OccludeeStatic);
            }
            bool isLargeCeilingOrMEP = partName.StartsWith("DroppedCeiling", StringComparison.Ordinal) ||
                                       partName.StartsWith("ExposedCeiling", StringComparison.Ordinal);
            float cullHeight = isLargeCeilingOrMEP ? 0.016f : 0.032f;
            var lod = holder.GetComponent<LODGroup>();
            if (lod == null) lod = holder.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.CrossFade;
            lod.animateCrossFading = true;
            lod.SetLODs(new[] { new LOD(cullHeight, renderers) { fadeTransitionWidth = 0.20f } });
            lod.RecalculateBounds();
        }

        // =========================================================================================
        // 1. HERO ZONES (LOC02 RECEPTION, LOC03 HALL / P.101 / STAFF, LOC04 ER, LOC09 B1 MORGUE)
        //    Note: ZERO extra DecalProjectors added to LOC02/LOC03/LOC05 to respect <=24/room VerifyDressing cap!
        // =========================================================================================
        private void PlaceAAAArchDetails_HeroZones()
        {
            // --- LOC02 RECEPTION LOBBY ---
            var loc02Perm = Group("AAA Arch · LOC02", zones["LOC02"].permanent);
            var loc02Real = Group("AAA Arch · LOC02 (R)", zones["LOC02"].real);
            var loc02RepB = Group("AAA Arch · LOC02 (B)", zones["LOC02"].report);

            // Recessed 3D aluminum/neoprene structural floor expansion joints crossing lobby bays
            PlaceAAAArch("ExpansionJointStrip_4m", loc02Perm, new Vector3(4.00f, 0.002f, -1.60f), 90f, scale: new Vector3(1f, 1f, 1.35f));
            PlaceAAAArch("ExpansionJointStrip_4m", loc02Perm, new Vector3(4.00f, 0.002f, -5.85f), 90f, scale: new Vector3(1f, 1f, 1.35f));
            // Exposed overhead MEP spine tucked high along East & West lobby ceiling edges (clear of Lan/F101 sightlines!)
            PlaceAAAArch("ExposedCeilingMEPCluster", loc02Perm, new Vector3(7.85f, 3.59f, -4.10f), 0f, scale: new Vector3(1f, 1f, 1.15f));
            // High catenary wall cables on East lobby wall & West back wall
            PlaceAAAArch("SaggingCableRun_3m", loc02Perm, new Vector3(-0.98f, 3.04f, -4.60f), 0f);
            // Layer R 3D structural plaster spall & crack on flanking lobby walls (keeps Reception desk / AN01 crystal clean)
            PlaceAAAArch("WallCrack3D_Vertical", loc02Real, new Vector3(-0.98f, 2.02f, -3.55f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", loc02Real, new Vector3(-0.98f, 1.98f, -6.25f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallDrainRunoffAssembly", loc02Perm, new Vector3(-0.98f, 0.0f, -7.25f), 0f);
            // Dropped acoustic ceiling bays flanking North-East waiting area (intact B <-> damaged R exposing plenum!)
            PlaceAAAArch("DroppedCeilingBay_2x2", loc02RepB, new Vector3(6.85f, 3.595f, -5.20f), 0f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_Damaged", loc02Real, new Vector3(6.85f, 3.595f, -5.20f), 0f, pairRB: false, forceAged: true);
            // DEC-WORLD-20 P1-4: Wall telemetry box & precision stainless handrail end kit in LOC02 reception flanks
            PlaceAAAArch("WallTechBoxAssembly", loc02Perm, new Vector3(-0.985f, 1.52f, -2.05f), 0f);
            PlaceAAAArch("WallHandrailEndKit", loc02Perm, new Vector3(8.985f, 0.0f, -2.25f), 180f);

            // --- LOC01 EXTERIOR FACADE DEPTH HARDWARE (Shutters, Exterior Telemetry Box & Pipe Valve Manifold) ---
            if (zones.TryGetValue("LOC01", out var loc01))
            {
                var loc01Perm = Group("AAA Arch · LOC01 Exterior", loc01.permanent);
                // Flanking 1987 wooden louvered exterior shutters framing K-A ground & 2F South facade bays (facing -Z = yaw 90)
                foreach (float fx in new[] { -4.45f, -1.85f, 9.85f, 12.45f })
                {
                    PlaceAAAArch("FacadeShutterAndEaveDetail", loc01Perm, new Vector3(fx, 1.98f, -8.14f), 90f, castShadows: true);
                    PlaceAAAArch("FacadeShutterAndEaveDetail", loc01Perm, new Vector3(fx, 5.75f, -8.14f), 90f, castShadows: true);
                }
                // Exterior utility conduit telemetry box & standpipe valve manifold on West/East reception wings
                PlaceAAAArch("WallTechBoxAssembly", loc01Perm, new Vector3(-0.65f, 1.56f, -8.12f), 90f);
                PlaceAAAArch("PipeValveManifold", loc01Perm, new Vector3(8.75f, 0.0f, -8.12f), 90f);
            }

            // --- LOC03 MAIN CORRIDOR (HALL), STAFF CORRIDOR & WARD P.101 ---
            var loc03Perm = Group("AAA Arch · LOC03", zones["LOC03"].permanent);
            var loc03Real = Group("AAA Arch · LOC03 (R)", zones["LOC03"].real);

            // 3D Floor expansion joints aligned cleanly under HALL structural RC girder bay lines (z=1.0, 5.25, 9.50, 13.75)!
            foreach (float ez in new[] { 1.00f, 5.25f, 9.50f, 13.75f })
            {
                PlaceAAAArch("ExpansionJointStrip_4m", loc03Perm, new Vector3(4.00f, 0.002f, ez), 90f, scale: new Vector3(1f, 1f, 0.74f));
            }
            // Real 3D fractured plaster & exposed red-brick spalls + 3D settlement cracks in HALL Layer R!
            // Positioned cleanly ABOVE the 1.15m dado rail and clear of doors/signs/handrails!
            // 1) Right beside hall-R-ambient close-up inspection wall (x=5.49, z=7.30, y=1.96) + crisp vertical crack at z=6.92!
            PlaceAAAArch("WallCrack3D_Vertical", loc03Real, new Vector3(5.495f, 1.96f, 7.05f), 180f, pairRB: false, forceAged: true, scale: new Vector3(1.1f, 0.88f, 1f));
            PlaceAAAArch("PlasterSpallBrick3D_B", loc03Real, new Vector3(5.495f, 1.92f, 8.22f), 180f, pairRB: false, forceAged: true);
            // 2) West HALL wall across from P.101 doorway & north bay
            PlaceAAAArch("PlasterSpallBrick3D_A", loc03Real, new Vector3(2.505f, 1.95f, 3.45f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", loc03Real, new Vector3(2.505f, 2.02f, 10.65f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", loc03Real, new Vector3(5.495f, 1.96f, 12.65f), 180f, pairRB: false, forceAged: true);
            // 3) High catenary electrical/telecom cables along HALL upper walls (y=2.92m, safely below 3.16m conduit!)
            PlaceAAAArch("SaggingCableRun_3m", loc03Perm, new Vector3(2.505f, 2.88f, 3.15f), 0f);
            PlaceAAAArch("SaggingCableRun_3m", loc03Perm, new Vector3(5.495f, 2.90f, 7.45f), 180f);
            PlaceAAAArch("SaggingCableRun_3m", loc03Perm, new Vector3(2.505f, 2.88f, 11.65f), 0f);
            // 4) Broken dangling ceiling junction cable drop in HALL north end (Layer R horror silhouette!)
            PlaceAAAArch("SaggingCableDrop", loc03Real, new Vector3(3.45f, 3.595f, 11.45f), 32f, pairRB: false, forceAged: true);
            // 5) Condensate drain pipe on West HALL wall north of pilaster (z=4.39 — physically grounds CorridorPipeWater leak!)
            PlaceAAAArch("WallDrainRunoffAssembly", loc03Perm, new Vector3(2.505f, 0.0f, 4.38f), 0f);
            // DEC-WORLD-20 P1-4: Corridor telemetry junction box & bolted pipe-valve riser (high-density close-up craft!)
            PlaceAAAArch("WallTechBoxAssembly", loc03Perm, new Vector3(2.505f, 1.55f, 11.85f), 0f);
            PlaceAAAArch("PipeValveManifold", loc03Perm, new Vector3(5.495f, 0.0f, 11.45f), 180f);

            // STAFF corridor exposed ceiling cables & R wall fissure (keeps >=1.72m Door-B escape lane completely clear!)
            PlaceAAAArch("SaggingCableRun_3m", loc03Perm, new Vector3(-0.985f, 2.94f, 4.60f), 0f);
            PlaceAAAArch("WallTechBoxAssembly", loc03Perm, new Vector3(-0.985f, 1.56f, 6.25f), 0f);
            PlaceAAAArch("WallCrack3D_Vertical", loc03Real, new Vector3(-0.985f, 1.98f, 9.60f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("SaggingCableDrop", loc03Real, new Vector3(0.45f, 3.595f, 9.80f), -45f, pairRB: false, forceAged: true);

            // Ward P.101 Layer R architectural decay (strictly clear of Bed 4 alcove B purity & Ward101 washbasin/handwash chart!)
            PlaceAAAArch("PlasterSpallBrick3D_B", loc03Real, new Vector3(13.685f, 2.08f, 5.15f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", loc03Real, new Vector3(8.55f, 2.10f, 2.015f), -90f, pairRB: false, forceAged: true);
            PlaceAAAArch("SaggingCableRun_3m", loc03Perm, new Vector3(8.45f, 2.96f, 2.015f), -90f);
            PlaceAAAArch("WallTechBoxAssembly", loc03Perm, new Vector3(5.72f, 1.56f, 7.65f), 0f);

            // --- LOC04 EMERGENCY CORRIDOR ---
            var loc04Perm = Group("AAA Arch · LOC04", zones["LOC04"].permanent);
            var loc04Real = Group("AAA Arch · LOC04 (R)", zones["LOC04"].real);
            var loc04RepB = Group("AAA Arch · LOC04 (B)", zones["LOC04"].report);

            PlaceAAAArch("ExposedCeilingMEPCluster", loc04Perm, new Vector3(5.60f, 3.59f, 18.70f), 0f, scale: new Vector3(1f, 1f, 1.45f));
            PlaceAAAArch("ExpansionJointStrip_4m", loc04Perm, new Vector3(5.65f, 0.002f, 18.60f), 90f, scale: new Vector3(1f, 1f, 1.48f));
            PlaceAAAArch("DroppedCeilingBay_2x2", loc04RepB, new Vector3(4.15f, 3.595f, 18.80f), 0f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_Damaged", loc04Real, new Vector3(4.15f, 3.595f, 18.80f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_A", loc04Real, new Vector3(2.515f, 1.98f, 18.90f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("SaggingCableRun_3m", loc04Perm, new Vector3(8.86f, 2.94f, 18.70f), 180f);
            PlaceAAAArch("SaggingCableDrop", loc04Real, new Vector3(6.85f, 3.595f, 17.60f), 120f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallDrainRunoffAssembly", loc04Perm, new Vector3(2.515f, 0.0f, 20.65f), 0f);
            PlaceAAAArch("PipeValveManifold", loc04Perm, new Vector3(8.86f, 0.0f, 20.10f), 180f);
            PlaceAAAArch("WallHandrailEndKit", loc04Perm, new Vector3(2.515f, 0.0f, 17.55f), 0f);
        }

        // =========================================================================================
        // 2. MAIN BLOCK K-A 1F CLINICAL FILM-SET UPGRADE (Directly solves mainblock-ka-1f-clinical-rbn.jpg!)
        //    Adds dropped acoustic ceilings, exposed MEP racks, 3D plaster/brick spall, wall cracks,
        //    catenary cables, expansion joints, condensate drain pipes, directional stains AND dense
        //    mid-room clinical work islands & storytelling props across every wide K-A 1F room!
        // =========================================================================================
        private void PlaceAAAArchDetails_MainBlock1F_ClinicalFilmSets()
        {
            var perm = Group("AAA Arch · MainBlock K-A 1F", zones["CAMPUS_WINGS"].permanent);
            var realR = Group("AAA Arch · MainBlock K-A 1F (R)", zones["CAMPUS_WINGS"].real);
            var repB = Group("AAA Arch · MainBlock K-A 1F (B)", zones["CAMPUS_WINGS"].report);

            // --- A) KA-102W · PHÒNG TIÊM – THAY BĂNG (x=[-14.88..-11.02], z=[-7.86..0.36]) ---
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-12.95f, 3.595f, -1.95f), 0f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-12.95f, 3.595f, -5.35f), 0f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(-12.95f, 3.595f, -1.95f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("DroppedCeilingBay_2x2", realR, new Vector3(-12.95f, 3.595f, -5.35f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(-11.45f, 3.59f, -3.65f), 0f, scale: new Vector3(0.92f, 1f, 1.85f));
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(-14.84f, 0.0f, -3.55f), 0f);
            PlaceAAAArch("WallTechBoxAssembly", perm, new Vector3(-11.06f, 1.54f, -1.65f), 180f);
            PlaceAAAArch("WallHandrailEndKit", perm, new Vector3(-11.06f, 0.0f, -6.25f), 180f);
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(-14.84f, 2.86f, -1.80f), 0f);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(-11.06f, 1.94f, -4.85f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", realR, new Vector3(-11.06f, 1.92f, -2.65f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(-12.95f, 0.002f, -3.80f), 90f, scale: new Vector3(1f, 1f, 0.94f));
            // Mid-room clinical clutter breaking open floor void (non-solid, angled naturally!)
            PlaceLib("LIB-CLIN-035", perm, new Vector3(-13.35f, 0f, -2.20f), 36f);  // Stainless doctor stool by phlebotomy bay
            PlaceLib("LIB-CLIN-035", perm, new Vector3(-12.60f, 0f, -5.55f), -42f); // Stool by dressing couch
            PlaceLib("LIB-HYGN-003", perm, new Vector3(-13.45f, 0f, -3.65f), 18f);  // Foot-pedal clinical waste bin
            PlaceLib("LIB-WARD-007", perm, new Vector3(-12.40f, 0f, -5.15f), -18f); // IV drip stand beside procedure bed
            PlaceLib("LIB-WARD-015", perm, new Vector3(-11.42f, 0f, -6.95f), 90f);  // Patient chart rack
            PlaceLib("LIB-ADMN-023", realR, new Vector3(-12.65f, 0f, -3.35f), 42f, pairRBOverride: false, forceAgedOverride: true);
            Decal("KA102W · WaterRun AC", "WaterRun", new Vector3(-14.85f, 1.55f, -3.55f), Vector3.right, 0.85f, 2.35f, 0.16f, realR, 0.82f);
            Decal("KA102W · FloorWear R", "FloorScuffGrime", new Vector3(-12.90f, 0.012f, -3.50f), Vector3.up, 2.8f, 4.6f, 0.14f, realR, 0.62f);

            // --- B) KA-101W · SẢNH NỐI K-B & THANG MÁY CHỞ CÁNG (x=[-14.85..-8.35], z=[0.42..9.60]) ---
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(-11.85f, 3.59f, 5.05f), 0f, scale: new Vector3(1f, 1f, 2.45f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-13.20f, 3.595f, 2.85f), 0f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(-13.20f, 3.595f, 2.85f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-13.20f, 3.595f, 6.85f), 90f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_2x2", realR, new Vector3(-13.20f, 3.595f, 6.85f), 90f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(-12.95f, 0.002f, 3.20f), 90f, scale: new Vector3(1f, 1f, 0.94f));
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(-12.95f, 0.002f, 7.60f), 90f, scale: new Vector3(1f, 1f, 0.94f));
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(-14.82f, 2.86f, 4.85f), 0f);
            PlaceAAAArch("SaggingCableDrop", realR, new Vector3(-12.40f, 3.595f, 7.80f), 65f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(-14.82f, 1.92f, 6.90f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", realR, new Vector3(-11.08f, 1.96f, 4.35f), 180f, pairRB: false, forceAged: true);
            // Corridor staging props (stretcher waiting bay, spare O2 tanks, mop/wet-floor cone, stretcher tracks)
            PlaceLib("LIB-CLIN-008", perm, new Vector3(-11.55f, 0f, 2.05f), 18f);
            PlaceLib("LIB-CLIN-008", perm, new Vector3(-11.55f, 0f, 2.55f), -14f);
            PlaceLib("LIB-HYGN-003", perm, new Vector3(-14.30f, 0f, 5.25f), -24f);
            PlaceLib("LIB-WARD-014", perm, new Vector3(-10.15f, 0f, 3.15f), 28f);
            Decal("KA101W · StretcherTrack", "StretcherDragTrack", new Vector3(-12.90f, 0.012f, 5.10f), Vector3.up, 1.85f, 5.6f, 0.14f, realR, 0.72f);

            // --- C) KA-103W · SLUICE / PHÒNG ĐỒ BẨN (x=[-8.22..-1.16], z=[3.88..10.02]) & WC (z=[-2.38..3.85]) ---
            // Transform the wide bare-tile Sluice room into a dense, oppressive Brookhaven wet-utility film set!
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-4.65f, 3.595f, 6.95f), 0f, pairRB: false, scale: new Vector3(1.15f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(-4.65f, 3.595f, 6.95f), 0f, pairRB: false, forceAged: true, scale: new Vector3(1.15f, 1f, 1.15f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(-6.45f, 3.59f, 6.95f), 0f, scale: new Vector3(0.95f, 1f, 1.68f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(-2.65f, 3.59f, 6.95f), 0f, scale: new Vector3(0.95f, 1f, 1.68f));
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(-1.22f, 0.0f, 7.65f), 180f);
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(-7.65f, 0.0f, 9.94f), 90f);
            PlaceAAAArch("PipeValveManifold", perm, new Vector3(-1.22f, 0.0f, 8.95f), 180f);
            PlaceAAAArch("WallTechBoxAssembly", perm, new Vector3(-8.16f, 1.54f, 6.20f), 0f);
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(-1.22f, 2.86f, 6.85f), 180f);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(-1.22f, 1.92f, 5.85f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", realR, new Vector3(-5.85f, 1.98f, 9.94f), 90f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", realR, new Vector3(-8.16f, 1.94f, 8.20f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(-4.65f, 0.002f, 6.85f), 90f, scale: new Vector3(1f, 1f, 1.55f));
            // Dense central Sluice utility work island & soiled collection carts (breaks huge open tile center!)
            PlaceClinicalPrepStation(perm, repB, new Vector3(-4.75f, 0f, 6.90f), 180f, withSterilizer: false);
            PlaceClinicalLinenCart(perm, repB, new Vector3(-5.85f, 0f, 6.15f), -32f);
            PlaceLib("LIB-HYGN-019", perm, new Vector3(-3.35f, 0f, 7.85f), 148f);
            PlaceLib("LIB-HYGN-003", perm, new Vector3(-6.20f, 0f, 8.15f), 22f);
            PlaceLib("LIB-HYGN-003", perm, new Vector3(-3.80f, 0f, 5.25f), -18f);
            PlaceLib("LIB-SERV-017", perm, new Vector3(-5.30f, 0f, 5.05f), 40f);
            PlaceLib("LIB-CLIN-013", perm, new Vector3(-3.20f, 0f, 6.30f), 125f);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(-4.65f, 0f, 8.10f), -26f, pairRBOverride: false, forceAgedOverride: true);
            PlaceReal("WardLife", "WetFloorAndMopSet", perm, new Vector3(-5.25f, 0f, 7.85f), 34f);
            Decal("KA103W · SluiceWaterRun E", "WaterRun", new Vector3(-1.20f, 1.55f, 7.65f), Vector3.left, 1.15f, 2.40f, 0.16f, realR, 0.86f);
            Decal("KA103W · SluiceMoss N", "MossDamp", new Vector3(-5.85f, 0.42f, 9.95f), Vector3.back, 3.6f, 0.86f, 0.16f, realR, 0.78f);
            Decal("KA103W · SluiceGrimeFloor", "FloorScuffGrime", new Vector3(-4.65f, 0.012f, 6.95f), Vector3.up, 4.4f, 3.8f, 0.14f, realR, 0.68f);

            // --- D) KA-KD-LINK · HÀNH LANG CHUYỂN CẤP CỨU K-A <-> K-D (x=[9.25..17.90], z=[14.32..21.92]) ---
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(13.55f, 3.68f, 16.45f), 90f, scale: new Vector3(1f, 1f, 2.35f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(13.55f, 3.68f, 19.75f), 90f, scale: new Vector3(1f, 1f, 2.35f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(11.65f, 3.69f, 18.10f), 90f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(11.65f, 3.69f, 18.10f), 90f, pairRB: false, forceAged: true);
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(15.45f, 3.69f, 18.10f), 90f, pairRB: false);
            PlaceAAAArch("DroppedCeilingBay_2x2", realR, new Vector3(15.45f, 3.69f, 18.10f), 90f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(11.80f, 0.092f, 18.10f), 0f, scale: new Vector3(1f, 1f, 1.78f));
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(15.40f, 0.092f, 18.10f), 0f, scale: new Vector3(1f, 1f, 1.78f));
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(13.60f, 2.94f, 21.82f), 90f);
            PlaceAAAArch("SaggingCableDrop", realR, new Vector3(14.85f, 3.69f, 18.45f), -42f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(12.25f, 1.98f, 14.42f), -90f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", realR, new Vector3(16.15f, 2.02f, 21.82f), 90f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(10.55f, 0.09f, 14.42f), -90f);
            // Additional trauma transfer staging clutter along edges
            PlaceLib("LIB-WARD-007", perm, new Vector3(15.85f, 0.09f, 20.35f), 14f);
            PlaceLib("LIB-CLIN-016", perm, new Vector3(11.85f, 0.09f, 20.55f), 165f);
            PlaceLib("LIB-ADMN-010", perm, new Vector3(10.95f, 0.09f, 15.10f), 180f);
            Decal("KAKDLINK · StretcherDrag", "StretcherDragTrack", new Vector3(13.60f, 0.102f, 18.10f), Vector3.up, 2.2f, 6.8f, 0.14f, realR, 0.74f, 90f);
            Decal("KAKDLINK · WaterRun S", "WaterRun", new Vector3(10.55f, 1.65f, 14.42f), Vector3.forward, 0.95f, 2.25f, 0.16f, realR, 0.80f);

            // --- E) KA-107N · PHÒNG TRỰC BÁC SĨ & ĐIỀU DƯỠNG (x=[-7.88..2.38], z=[22.15..31.92]) ---
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-4.80f, 3.595f, 24.65f), 0f, pairRB: false, scale: new Vector3(1.20f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-0.65f, 3.595f, 24.65f), 90f, pairRB: false, scale: new Vector3(1.15f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(-4.80f, 3.595f, 24.65f), 0f, pairRB: false, forceAged: true, scale: new Vector3(1.20f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_2x2", realR, new Vector3(-0.65f, 3.595f, 24.65f), 90f, pairRB: false, forceAged: true, scale: new Vector3(1.15f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(-3.20f, 3.595f, 29.50f), 0f, pairRB: false, scale: new Vector3(1.25f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(-3.20f, 3.595f, 29.50f), 180f, pairRB: false, forceAged: true, scale: new Vector3(1.25f, 1f, 1.15f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(-3.10f, 3.59f, 26.55f), 90f, scale: new Vector3(0.90f, 1f, 2.40f));
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(-7.82f, 2.86f, 24.60f), 0f);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(2.32f, 1.94f, 25.80f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", realR, new Vector3(-4.20f, 1.96f, 22.22f), -90f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(-2.80f, 0.002f, 25.95f), 90f, scale: new Vector3(1f, 1f, 2.25f));
            // Dense lived-in duty room central briefing cluster & office storytelling props
            PlaceLib("LIB-ADMN-035", perm, new Vector3(-1.60f, 0.882f, 24.30f), 12f);  // Ceramic tea set seated cleanly on duty desk!
            PlaceLib("LIB-ADMN-008", perm, new Vector3(-4.55f, 0f, 23.45f), 32f);  // Angled consultation chair
            PlaceLib("LIB-ADMN-008", perm, new Vector3(-2.65f, 0f, 23.40f), -28f); // Angled nurse chair
            PlaceLib("LIB-WARD-015", perm, new Vector3(-5.95f, 0f, 26.55f), 0f);   // Duty patient chart rack
            PlaceLib("LIB-HYGN-020", perm, new Vector3(-0.30f, 0f, 26.50f), 15f);  // 20L Vietnamese water filter stand
            PlaceLib("LIB-CLIN-013", perm, new Vector3(0.65f, 0f, 24.20f), -110f); // Parked round trolley
            PlaceLib("LIB-HYGN-003", perm, new Vector3(-4.90f, 0f, 24.95f), 20f);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(-3.10f, 0f, 25.45f), 64f, pairRBOverride: false, forceAgedOverride: true);
            Decal("KA107N · FloorWear R", "FloorScuffGrime", new Vector3(-3.40f, 0.012f, 24.80f), Vector3.up, 5.2f, 3.6f, 0.14f, realR, 0.58f);

            // --- F) KA-108E1 · PHÒNG TIỆT KHUẨN TRUNG TÂM (x=[8.52..17.86], z=[22.15..31.02]) ---
            // Transform the wide bare-ceramic Sterilization room into a dense industrial CSSD autoclave bay!
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(11.45f, 3.595f, 24.80f), 0f, pairRB: false, scale: new Vector3(1.18f, 1f, 1.18f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(15.10f, 3.595f, 24.80f), 90f, pairRB: false, scale: new Vector3(1.18f, 1f, 1.18f));
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(13.20f, 3.595f, 28.45f), 0f, pairRB: false, scale: new Vector3(1.25f, 1f, 1.15f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(11.45f, 3.595f, 24.80f), 0f, pairRB: false, forceAged: true, scale: new Vector3(1.18f, 1f, 1.18f));
            PlaceAAAArch("DroppedCeilingBay_2x2", realR, new Vector3(15.10f, 3.595f, 24.80f), 90f, pairRB: false, forceAged: true, scale: new Vector3(1.18f, 1f, 1.18f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(13.20f, 3.595f, 28.45f), 180f, pairRB: false, forceAged: true, scale: new Vector3(1.25f, 1f, 1.15f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(16.25f, 3.59f, 26.55f), 0f, scale: new Vector3(1.05f, 1f, 2.35f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(10.10f, 3.59f, 26.55f), 0f, scale: new Vector3(1.05f, 1f, 2.35f));
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(17.78f, 0.0f, 26.85f), 180f);
            PlaceAAAArch("WallDrainRunoffAssembly", perm, new Vector3(8.58f, 0.0f, 27.60f), 0f);
            PlaceAAAArch("PipeValveManifold", perm, new Vector3(17.78f, 0.0f, 24.45f), 180f);
            PlaceAAAArch("WallTechBoxAssembly", perm, new Vector3(8.58f, 1.54f, 24.15f), 0f);
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(8.58f, 2.86f, 25.40f), 0f);
            PlaceAAAArch("SaggingCableDrop", realR, new Vector3(13.85f, 3.595f, 26.15f), 15f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(8.58f, 1.92f, 26.40f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", realR, new Vector3(17.78f, 1.98f, 27.40f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("WallCrack3D_Vertical", realR, new Vector3(12.60f, 1.96f, 22.22f), -90f, pairRB: false, forceAged: true);
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(13.15f, 0.002f, 26.50f), 90f, scale: new Vector3(1f, 1f, 2.15f));
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(13.15f, 0.002f, 26.50f), 0f, scale: new Vector3(1f, 1f, 2.05f));
            // Central CSSD stainless instrument packing island + tray trolleys + sterile racks (completely kills bare room center!)
            PlaceClinicalPrepStation(perm, repB, new Vector3(12.60f, 0f, 26.30f), 0f, withSterilizer: true);
            PlaceClinicalPrepStation(perm, repB, new Vector3(14.15f, 0f, 26.30f), 180f, withSterilizer: true);
            PlaceLib("LIB-CLIN-013", perm, new Vector3(11.35f, 0f, 27.25f), 42f);
            PlaceLib("LIB-CLIN-013", perm, new Vector3(15.20f, 0f, 24.45f), -35f);
            PlaceClinicalLinenCart(perm, repB, new Vector3(11.65f, 0f, 24.25f), 18f);
            PlaceLib("LIB-SERV-019", perm, new Vector3(9.45f, 0f, 27.95f), -90f);
            PlaceLib("LIB-CLIN-035", perm, new Vector3(13.35f, 0f, 27.55f), 26f);
            PlaceLib("LIB-CLIN-035", perm, new Vector3(12.40f, 0f, 25.10f), -52f);
            PlaceLib("LIB-HYGN-003", perm, new Vector3(14.85f, 0f, 27.45f), 12f);
            PlaceLib("LIB-SERV-017", perm, new Vector3(15.65f, 0f, 29.45f), -30f);
            PlaceLib("LIB-ADMN-023", realR, new Vector3(13.20f, 0f, 28.10f), 38f, pairRBOverride: false, forceAgedOverride: true);
            Decal("KA108E1 · SteamWaterRun E", "WaterRun", new Vector3(17.78f, 1.55f, 26.85f), Vector3.left, 1.10f, 2.35f, 0.16f, realR, 0.84f);
            Decal("KA108E1 · DampAutoclave", "DampFloor", new Vector3(15.70f, 0.012f, 24.60f), Vector3.up, 2.8f, 3.2f, 0.14f, realR, 0.72f);
            Decal("KA108E1 · FloorWear", "FloorScuffGrime", new Vector3(13.15f, 0.012f, 26.80f), Vector3.up, 5.4f, 4.6f, 0.14f, realR, 0.64f);

            // --- G) KA-108E2 (Rehab) & KA-108-HALL (North K-C Link Lobby) ---
            PlaceAAAArch("DroppedCeilingBay_2x2", repB, new Vector3(13.15f, 3.595f, 35.40f), 0f, pairRB: false, scale: new Vector3(1.25f, 1f, 1.25f));
            PlaceAAAArch("DroppedCeilingBay_Damaged", realR, new Vector3(13.15f, 3.595f, 35.40f), 0f, pairRB: false, forceAged: true, scale: new Vector3(1.25f, 1f, 1.25f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(5.45f, 3.59f, 36.20f), 0f, scale: new Vector3(1f, 1f, 2.20f));
            PlaceAAAArch("ExposedCeilingMEPCluster", perm, new Vector3(5.45f, 3.59f, 44.50f), 0f, scale: new Vector3(1f, 1f, 2.40f));
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(5.45f, 0.002f, 39.85f), 90f, scale: new Vector3(1f, 1f, 1.50f));
            PlaceAAAArch("ExpansionJointStrip_4m", perm, new Vector3(5.45f, 0.002f, 45.20f), 90f, scale: new Vector3(1f, 1f, 2.20f));
            PlaceAAAArch("PlasterSpallBrick3D_A", realR, new Vector3(8.42f, 1.94f, 36.85f), 180f, pairRB: false, forceAged: true);
            PlaceAAAArch("PlasterSpallBrick3D_B", realR, new Vector3(0.04f, 1.96f, 44.60f), 0f, pairRB: false, forceAged: true);
            PlaceAAAArch("SaggingCableRun_3m", perm, new Vector3(8.42f, 2.86f, 34.40f), 180f);
            PlaceAAAArch("SaggingCableDrop", realR, new Vector3(4.80f, 3.595f, 43.20f), 28f, pairRB: false, forceAged: true);
            Decal("KA108HALL · StretcherDrag", "StretcherDragTrack", new Vector3(5.45f, 0.012f, 40.50f), Vector3.up, 2.2f, 7.2f, 0.14f, realR, 0.68f);
        }

        // =========================================================================================
        // 3. UPPER FLOORS (2F/3F CORRIDORS) & B1 MORGUE / SERVICE WING
        // =========================================================================================
        private void PlaceAAAArchDetails_UpperAndBasement()
        {
            // --- B1 MORGUE & SERVICE WING (LOC09) ---
            if (zones.TryGetValue("LOC09", out var loc09))
            {
                var b1Perm = Group("AAA Arch · B1 Morgue & Service", loc09.permanent);
                var b1Real = Group("AAA Arch · B1 Morgue & Service (R)", loc09.real);

                // Heavy industrial basement ceiling pipe racks & dangling wires
                PlaceAAAArch("ExposedCeilingMEPCluster", b1Perm, new Vector3(1.65f, -0.22f, 38.60f), 0f, scale: new Vector3(1.05f, 1f, 1.55f));
                PlaceAAAArch("ExposedCeilingMEPCluster", b1Perm, new Vector3(4.00f, -0.22f, 30.50f), 0f, scale: new Vector3(1.05f, 1f, 2.10f));
                PlaceAAAArch("WallDrainRunoffAssembly", b1Perm, new Vector3(0.18f, -3.40f, 39.85f), 0f);
                PlaceAAAArch("PipeValveManifold", b1Perm, new Vector3(0.18f, -3.40f, 36.65f), 0f);
                PlaceAAAArch("WallTechBoxAssembly", b1Perm, new Vector3(3.85f, -1.85f, 37.85f), 180f);
                PlaceAAAArch("SaggingCableRun_3m", b1Perm, new Vector3(0.18f, -0.85f, 38.40f), 0f);
                PlaceAAAArch("WallCrack3D_Vertical", b1Real, new Vector3(0.18f, -1.70f, 37.80f), 0f, pairRB: false, forceAged: true);
                PlaceAAAArch("PlasterSpallBrick3D_B", b1Real, new Vector3(3.85f, -1.65f, 40.50f), 180f, pairRB: false, forceAged: true);
                PlaceAAAArch("SaggingCableDrop", b1Real, new Vector3(1.45f, -0.22f, 39.20f), -35f, pairRB: false, forceAged: true);
                PlaceAAAArch("ExpansionJointStrip_4m", b1Perm, new Vector3(2.00f, -3.398f, 38.90f), 90f, scale: new Vector3(1f, 1f, 0.90f));
            }

            // --- 2F & 3F MAIN CORRIDOR SPINES ---
            if (zones.TryGetValue("CAMPUS_WINGS", out var wings))
            {
                var upPerm = Group("AAA Arch · 2F/3F Corridors", wings.permanent);
                var upReal = Group("AAA Arch · 2F/3F Corridors (R)", wings.real);
                foreach (float fy in new[] { 4.0f, 8.0f })
                {
                    PlaceAAAArch("ExposedCeilingMEPCluster", upPerm, new Vector3(4.00f, fy + 3.59f, 5.50f), 0f, scale: new Vector3(1f, 1f, 2.10f));
                    PlaceAAAArch("ExpansionJointStrip_4m", upPerm, new Vector3(4.00f, fy + 0.002f, 5.25f), 90f, scale: new Vector3(1f, 1f, 0.74f));
                    PlaceAAAArch("ExpansionJointStrip_4m", upPerm, new Vector3(4.00f, fy + 0.002f, 13.75f), 90f, scale: new Vector3(1f, 1f, 0.74f));
                    PlaceAAAArch("SaggingCableRun_3m", upPerm, new Vector3(2.52f, fy + 2.90f, 7.20f), 0f);
                    PlaceAAAArch("PlasterSpallBrick3D_B", upReal, new Vector3(5.48f, fy + 1.94f, 6.80f), 180f, pairRB: false, forceAged: true);
                    PlaceAAAArch("SaggingCableDrop", upReal, new Vector3(4.10f, fy + 3.595f, 11.20f), 25f, pairRB: false, forceAged: true);
                }
            }
        }

        /// <summary>
        /// Fast in-place patch applying freshly sculpted CTCC_ARCH_AAADetails.fbx meshes across all scenes
        /// plus the 3 visual QA polish fixes (KA-103W airtight east wall, KA-102W spall clear of window,
        /// KA-107N ceramic tea set elevated onto duty desk) while preserving 100% of baked Dual GI lightmaps!
        /// </summary>
        public static void PatchAAAArchQuickFixes()
        {
            UnityEditor.AssetDatabase.Refresh();
            var fbxPath = Models + "CTCC_ARCH_AAADetails.fbx";
            var fbxMeshes = new System.Collections.Generic.Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);
            foreach (var obj in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is Mesh m)
                    fbxMeshes[m.name] = m;
            }
            var prefabRoot = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            var partMeshMap = new System.Collections.Generic.Dictionary<string, Mesh>(StringComparer.OrdinalIgnoreCase);
            if (prefabRoot != null)
            {
                foreach (var mf in prefabRoot.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh != null)
                        partMeshMap[mf.gameObject.name] = mf.sharedMesh;
                }
            }

            int rebound = 0;
            int batchedTrims = 0;
            int lodAdded = 0;
            foreach (var spec in ZoneSpecs)
            {
                string scenePath = Root + "/Scenes/" + spec.name + ".unity";
                if (!System.IO.File.Exists(scenePath)) continue;
                var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                bool dirty = false;

                foreach (var root in scene.GetRootGameObjects())
                {
                    // 0. Static-batch + OccludeeStatic every BeveledTrim / ArchTrimSheet strip across all 8 scenes (slashes draws50!)
                    foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mf = mr.GetComponent<MeshFilter>();
                        if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("BeveledTrim_", StringComparison.Ordinal))
                        {
                            var flags = UnityEditor.GameObjectUtility.GetStaticEditorFlags(mr.gameObject);
                            var target = UnityEditor.StaticEditorFlags.BatchingStatic | UnityEditor.StaticEditorFlags.OccludeeStatic;
                            if ((flags & target) != target || (flags & UnityEditor.StaticEditorFlags.ContributeGI) != 0)
                            {
                                UnityEditor.GameObjectUtility.SetStaticEditorFlags(mr.gameObject, target);
                                mr.receiveGI = ReceiveGI.LightProbes;
                                UnityEditor.EditorUtility.SetDirty(mr.gameObject);
                                dirty = true;
                                batchedTrims++;
                            }
                        }
                    }

                    // 1. Rebind every CTCC_ARCH_AAADetails.<part> MeshFilter cleanly & attach CrossFade LODGroup + OccludeeStatic!
                    foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (!tf.name.StartsWith("CTCC_ARCH_AAADetails.", StringComparison.Ordinal)) continue;
                        string partName = tf.name.Substring("CTCC_ARCH_AAADetails.".Length);
                        if (partMeshMap.TryGetValue(partName, out var freshMesh))
                        {
                            foreach (var mf in tf.GetComponentsInChildren<MeshFilter>(true))
                            {
                                if (mf.sharedMesh != freshMesh)
                                {
                                    mf.sharedMesh = freshMesh;
                                    UnityEditor.EditorUtility.SetDirty(mf);
                                    dirty = true;
                                    rebound++;
                                }
                            }
                        }
                        ConfigureAAAArchPerformance(tf.gameObject, partName);
                        UnityEditor.EditorUtility.SetDirty(tf.gameObject);
                        dirty = true;
                        lodAdded++;
                        // Fix #2: Relocate KA-102W spall off west window onto solid east S1 partition
                        if (spec.id == "CAMPUS_WINGS" && partName == "PlasterSpallBrick3D_A" &&
                            Vector3.Distance(tf.localPosition, new Vector3(-14.84f, 1.94f, -4.45f)) < 0.15f)
                        {
                            tf.localPosition = new Vector3(-11.06f, 1.94f, -4.85f);
                            tf.localRotation = Quaternion.Euler(0f, 360f, 0f);
                            UnityEditor.EditorUtility.SetDirty(tf);
                            dirty = true;
                        }
                    }

                    // Fix #3: Elevate KA-107N LIB-ADMN-035 tea set from floor onto the duty desk top (y = 0.882m)
                    if (spec.id == "CAMPUS_WINGS")
                    {
                        foreach (var tf in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (tf.name.StartsWith("LIB-ADMN-035", StringComparison.Ordinal) &&
                                Vector3.Distance(tf.localPosition, new Vector3(-3.85f, 0f, 24.60f)) < 0.25f)
                            {
                                tf.localPosition = new Vector3(-1.60f, 0.882f, 24.30f);
                                UnityEditor.EditorUtility.SetDirty(tf);
                                dirty = true;
                            }
                        }

                        // Fix #1: Add airtight East dado+plaster liner wall for KA-103W WC/Sluice/Clean Store at x = -1.16f
                        var region = root.GetComponent<ZoneRegion>();
                        var perm = root.transform.Find("Physical continuity");
                        if (region != null && perm != null && perm.Find("KA-103W · Vách Đông Kín (Patch)") == null)
                        {
                            var wallGroup = new GameObject("KA-103W · Vách Đông Kín (Patch)");
                            wallGroup.transform.SetParent(perm, false);
                            var plasterR = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_PlasterR.mat");
                            var plasterB = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_PlasterB.mat");
                            var dadoR = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_DadoR.mat");
                            var dadoB = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_DadoB.mat");
                            void AddBand(string n, float y0, float h, Material rM, Material bM, float tileM)
                            {
                                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                                box.name = n;
                                box.transform.SetParent(wallGroup.transform, false);
                                Vector3 pos = new Vector3(-1.16f, y0 + h * 0.5f, 6.73f);
                                Vector3 sz = new Vector3(0.08f, h, 18.22f);
                                box.transform.localPosition = pos;
                                box.transform.localScale = sz;
                                if (box.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
                                var mf = box.GetComponent<MeshFilter>();
                                var m = UnityEngine.Object.Instantiate(mf.sharedMesh);
                                m.name = "Patch_" + n.Replace(" ", "_");
                                var verts = m.vertices;
                                var norms = m.normals;
                                var uvs = new Vector2[verts.Length];
                                for (int i = 0; i < verts.Length; i++)
                                {
                                    Vector3 p = Vector3.Scale(verts[i], sz) + pos;
                                    uvs[i] = Mathf.Abs(norms[i].y) > 0.90f
                                        ? new Vector2(p.x, p.z) / tileM
                                        : new Vector2(Mathf.Abs(norms[i].x) > 0.90f ? p.z : p.x, p.y) / tileM;
                                }
                                m.uv = uvs;
                                m.RecalculateTangents();
                                UnityEditor.AssetDatabase.AddObjectToAsset(m, BeveledTrimAssetFile);
                                mf.sharedMesh = m;
                                var mr = box.GetComponent<MeshRenderer>();
                                mr.sharedMaterial = rM;
                                mr.shadowCastingMode = ShadowCastingMode.Off;
                                mr.receiveGI = ReceiveGI.LightProbes;
                                mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                                region.finishes.Add(new LayerFinish { renderer = mr, real = rM, report = bM });
                            }
                            AddBand("KA-103W East Dado", 0f, 1.15f, dadoR, dadoB, 2.2f);
                            AddBand("KA-103W East Upper Plaster", 1.15f, 2.45f, plasterR, plasterB, 2.4f);
                            UnityEditor.EditorUtility.SetDirty(region);
                            dirty = true;
                        }
                    }
                }

                if (dirty)
                {
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
                    UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
                }
            }
            UnityEditor.AssetDatabase.SaveAssets();
            // Re-bake fast multi-scene Occlusion Culling (~4s) so static-batched trims, AAA details & KA-103W partition are accurately occluded!
            var boot = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(BootstrapSceneFile, UnityEditor.SceneManagement.OpenSceneMode.Single);
            foreach (var spec in ZoneSpecs)
            {
                string sp = Root + "/Scenes/" + spec.name + ".unity";
                if (System.IO.File.Exists(sp))
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(sp, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            }
            UnityEngine.SceneManagement.SceneManager.SetActiveScene(boot);
            UnityEditor.StaticOcclusionCulling.smallestOccluder = 3.5f;
            UnityEditor.StaticOcclusionCulling.smallestHole = 0.25f;
            UnityEditor.StaticOcclusionCulling.backfaceThreshold = 100f;
            bool occOk = UnityEditor.StaticOcclusionCulling.Compute();
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(boot);
            Debug.Log($"CTCC_AAA_PATCH_COMPLETE rebound={rebound} batchedTrims={batchedTrims} lodAdded={lodAdded} occBake={occOk} parts={partMeshMap.Count}");
        }
    }
}
