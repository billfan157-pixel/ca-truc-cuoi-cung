using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// High-fidelity M2 Environment Dressing & Character Staging across LOC01–LOC04 using
        /// our Blender 4.5 architectural modules, historical props, PBR materials, and rigged characters.
        /// Every placement strictly respects Core 03 / layout.json clear corridors and AP00–AP05 pads.
        /// </summary>
        private void BuildM2ZoneDressing()
        {
            DressLoc05ArchiveWing();
            if (!art) return;
            DressLoc01Exterior();
            DressLoc02Reception();
            DressLoc03Ward101AndStore();
            DressLoc04Emergency();
        }

        private void DressLoc01Exterior()
        {
            var loc01 = multiScene ? zones["LOC01"] : null;
            Transform perm = loc01 != null ? loc01.permanent : permanent;
            Transform realRoot = loc01 != null ? loc01.real : real;

            // Rain-soaked weathered wet asphalt in R (2012) <-> dry operational tarmac / large concrete paving slabs in B (2005)!
            var wet = CreateCh01Asphalt();
            var wetConcrete = CreateCh01CourtyardRain();
            Surface("Exterior wet asphalt approach", new Vector3(4.0f, -0.095f, -23.0f),
                new Vector3(18.0f, 0.20f, 7.2f), wet.name, "CH01_AsphaltDryB", solid: true,
                tile: 3.0f, parent: perm);
            Surface("Courtyard wet concrete apron", new Vector3(4.0f, -0.092f, -14.0f),
                new Vector3(17.8f, 0.20f, 11.8f), wetConcrete.name, "ConcretePavingB", tile: 1.55f, parent: perm);

            // Hero Cycles-Baked 1987 Brick Security Guardhouse w/ rich visible interior (strictly outside walking lane x in [2.8..5.2]!)
            var gatehouse = PlaceBlenderModel("CTCC_ENV_Gatehouse", perm, new Vector3(8.55f, 0f, -18.55f), 0f, pairRB: true, castShadows: true);
            Box("Gatehouse collider", new Vector3(8.55f, 1.35f, -18.55f), new Vector3(2.85f, 2.70f, 2.55f),
                Mat("WeatheredBrick"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(gatehouse);
            // Warm tungsten security gatehouse porch spill anchored outside the gate-facing WEST (-X) caged bulkhead lamp
            // + warm banker-lamp interior desk spill illuminating open ledger, notice board, calendar & key cabinet through the windows!
            // Balanced per DEC-V39-POV-FIDELITY-01 so guardhouse frames the right side warmly without competing against MAILBOX (T01).
            Lamp("Gatehouse warm porch light", LightType.Point, new Vector3(6.72f, 2.22f, -19.35f), 1.22f, 6.2f,
                new Color(0.98f, 0.70f, 0.38f), perm);
            Lamp("Gatehouse interior desk glow", LightType.Point, new Vector3(8.85f, 1.52f, -18.72f), 1.48f, 4.0f,
                new Color(1.0f, 0.78f, 0.44f), perm);
            // Warm paired glow from the twin sculpted cast-iron gate pillar lanterns illuminating lintel banner & wet ironwork!
            Lamp("Gate arch twin lantern warm wash", LightType.Point, new Vector3(4.00f, 3.82f, -20.38f), 1.48f, 6.6f,
                new Color(1.0f, 0.78f, 0.46f), perm);
            // Balanced cool monsoon moonlight rim + controlled warm street rebound sculpting Minh's Super-Dream plum lacquer & weathered ivory leg-shield!
            Lamp("Exterior motorbike cool rim R", LightType.Point, new Vector3(2.45f, 1.38f, -23.35f), 2.05f, 5.8f,
                new Color(0.76f, 0.86f, 0.95f), realRoot);
            Lamp("Exterior motorbike warm fill R", LightType.Point, new Vector3(2.35f, 0.78f, -21.55f), 0.74f, 3.6f,
                new Color(0.96f, 0.82f, 0.58f), realRoot);

            // Authentic An Sinh 1987 Enamel Gate Banner mounted centered on overhead gate lintel (zero doorway clipping!)
            // + flush West-pillar Night Gate plaque sized inside [2.34..2.80]
            Sign("Hospital gate plaque", "Sign_HospitalGate", new Vector3(4.00f, 3.11f, -20.235f), Vector3.back,
                new Vector2(1.68f, 0.30f), perm, metalBacking: true);
            Sign("Night gate notice plaque", "Sign_NightGate", new Vector3(2.57f, 1.56f, -20.235f), Vector3.back,
                new Vector2(0.42f, 0.18f), perm, metalBacking: true);

            // Core v3.6.2 (DEC-V36-CH01-01 / D4) + Hero Overhaul: Cycles-baked weathered iron mailbox mounted flush
            // on the South face (-Z, z=-20.22) of the East Gate Pillar (x in [5.20..5.66]), centered at x=5.36, y=1.18m.
            // Preserves EXACT MailboxBody / MailboxLid / MailboxPackageVisual names, MailboxLidPivot hinge & E10a/key pickup!
            var mailbox = PlaceBlenderModel("CTCC_PROP_GateMailbox", perm, new Vector3(5.36f, 1.18f, -20.29f), 0f, pairRB: true, castShadows: false);
            if (mailbox.transform.childCount > 0)
            {
                var prefabRoot = mailbox.transform.GetChild(0).gameObject;
                if (PrefabUtility.IsPartOfAnyPrefab(prefabRoot))
                    PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }
            var mailboxColGo = Box("Gate mailbox collider", new Vector3(5.36f, 1.18f, -20.29f), new Vector3(0.26f, 0.34f, 0.14f),
                Mat("MetalOld"), perm, solid: true);
            mailboxColGo.GetComponent<Renderer>().enabled = false;
            var mailboxLidTf = FindDescendant(mailbox.transform, "MailboxLid");
            var mailboxPkgTf = FindDescendant(mailbox.transform, "MailboxPackageVisual");
            Transform mailboxLidPivot = null;
            if (mailboxLidTf != null)
            {
                var lidRend = mailboxLidTf.GetComponentInChildren<Renderer>(true);
                Vector3 hingeWorld = lidRend != null
                    ? new Vector3(lidRend.bounds.max.x, lidRend.bounds.center.y, lidRend.bounds.min.z)
                    : new Vector3(5.486f, 1.162f, -20.376f);
                mailboxLidPivot = new GameObject("MailboxLidPivot").transform;
                mailboxLidPivot.SetParent(mailbox.transform.parent, false);
                mailboxLidPivot.position = hingeWorld;
                mailboxLidPivot.rotation = Quaternion.identity;
                mailboxLidTf.SetParent(mailboxLidPivot, true);
            }
            if (loc01 != null)
            {
                loc01.region.mailboxLidPivot = mailboxLidPivot;
                loc01.region.mailboxPackageVisual = mailboxPkgTf != null ? mailboxPkgTf.gameObject : null;
            }
            var mailboxMarker = CapsuleTarget("MAILBOX", "Hộp thư cũ cạnh trụ cổng",
                new Vector3(5.36f, 1.18f, -20.34f), new Vector3(0.36f, 0.44f, 0.24f), perm);
            mailboxMarker.transform.rotation = Quaternion.LookRotation(Vector3.back);
            var mailboxTarget = mailboxMarker.GetComponent<SceneTarget>();
            mailboxTarget.handhold = mailboxMarker.transform;
            mailboxTarget.visibilitySurface = mailboxColGo.GetComponent<Collider>();
            mailboxTarget.frontOnly = true;
            // Focused warm-amber grazing spot from above East pillar lantern onto the green MAILBOX (T01 focal hero in AP00 POV!)
            var mailboxSpot = Lamp("Mailbox warm rim R", LightType.Spot, new Vector3(5.32f, 2.08f, -20.92f), 2.55f, 3.4f,
                new Color(1.0f, 0.80f, 0.46f), perm);
            mailboxSpot.transform.LookAt(new Vector3(5.36f, 1.16f, -20.28f));
            mailboxSpot.spotAngle = 54f;
            mailboxSpot.innerSpotAngle = 22f;

            // Hero Cycles-Baked Glass-Front Roofed Campus Wayfinding Directory Kiosk (facing inward Southeast toward GATE-CONG & courtyard!)
            var mapBoard = Group("Campus wayfinding directory board", perm, new Vector3(-3.65f, 0f, -14.8f));
            mapBoard.localRotation = Quaternion.Euler(0f, -55f, 0f);
            var dirKiosk = PlaceBlenderModel("CTCC_LOC01_CampusDirectoryBoard", mapBoard, Vector3.zero, 0f, pairRB: true, castShadows: true);
            Box("Map kiosk col", new Vector3(0f, 1.05f, 0f), new Vector3(1.86f, 2.10f, 0.26f), Mat("MetalOld"), mapBoard, solid: true, isStatic: true)
                .GetComponent<Renderer>().enabled = false;
            Flat("Campus directory graphic", "Sign_CampusMap", new Vector3(0f, 1.38f, -0.036f), Vector3.back, new Vector2(1.56f, 1.16f), mapBoard);
            staticArchitecture.Add(dirKiosk);
            // F-05: Calibrated restrained overhead vitrine glow (readable cleanly under daylight/neutral, R & B without blowing out white!)
            Lamp("Directory kiosk cabinet glow", LightType.Point, new Vector3(-3.26f, 2.02f, -15.05f), 0.30f, 2.8f,
                new Color(0.96f, 0.80f, 0.52f), perm);

            // Hero Cycles-Baked Perimeter Brick & Forged-Iron Fence Bays seated cleanly on ground y=0 (zero overlap!)
            foreach (float z in new[] { -18.0f, -14.0f, -10.0f })
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(-5.0f, 0f, z), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(13.0f, 0f, z), -90f, pairRB: true, castShadows: false));
            }
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(-3.52f, 0f, -20.0f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(0.34f, 0f, -20.0f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(7.66f, 0f, -20.0f), 180f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CourtyardFenceBay", perm, new Vector3(11.52f, 0f, -20.0f), 180f, pairRB: true, castShadows: false));

            // Hero Cycles-Baked Minh's Parked Commuter Motorbike outside outer gate (x = 1.45, z = -22.25 — completely clear of AP00!)
            var bike = PlaceBlenderModel("CTCC_PROP_CommuterMotorbike", perm, new Vector3(1.45f, 0f, -22.25f), 42f, pairRB: true, castShadows: true);
            Box("Motorbike collider", new Vector3(1.45f, 0.55f, -22.25f), new Vector3(0.82f, 1.10f, 1.95f),
                Mat("Black"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(bike);
            // Shadow-casting warm amber motorbike headlamp cone sweeping across wet asphalt & casting iron gate bar shadows!
            var headlamp = Lamp("Motorbike headlamp cone", LightType.Spot, new Vector3(1.85f, 0.96f, -21.75f), 7.4f, 13.5f,
                new Color(1.0f, 0.86f, 0.58f), realRoot, shadow: art);
            headlamp.transform.LookAt(new Vector3(4.35f, 0.25f, -18.8f));
            headlamp.spotAngle = 58f;
            headlamp.innerSpotAngle = 24f;
            headlamp.shadowStrength = 0.86f;
            headlamp.shadowBias = 0.024f;
            headlamp.shadowNormalBias = 0.16f;
            // Subtle cool sky reflection rim under motorbike tires & wet tarmac so C03 feels physically grounded!
            Lamp("Exterior motorbike tarmac rim R", LightType.Point, new Vector3(1.85f, 0.56f, -22.95f), 0.92f, 4.4f,
                new Color(0.46f, 0.66f, 0.86f), realRoot);

            // Hero Cycles-Baked Curved Vietnamese Hospital Terrazzo Courtyard Benches (fine aggregate + An Sinh 1987 stencil!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_TerrazzoBench", perm, new Vector3(-1.35f, 0f, -13.2f), 90f, pairRB: true, castShadows: true));
            Box("Courtyard bench L col", new Vector3(-1.35f, 0.42f, -13.2f), new Vector3(0.60f, 0.84f, 1.56f),
                Mat("TerrazzoBench"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_TerrazzoBench", perm, new Vector3(-1.35f, 0f, -16.4f), 90f, pairRB: true, castShadows: true));
            Box("Courtyard bench L2 col", new Vector3(-1.35f, 0.42f, -16.4f), new Vector3(0.60f, 0.84f, 1.56f),
                Mat("TerrazzoBench"), perm, solid: true).GetComponent<Renderer>().enabled = false;

            // Hero Cycles-Baked Cast-Iron Monsoon Storm Drain Grates & Precast Walkway Curb Runs framing central walking lane!
            foreach (float z in new[] { -17.2f, -13.8f, -10.4f })
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_DrainGrateAndCurb", perm, new Vector3(1.75f, 0f, z), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_DrainGrateAndCurb", perm, new Vector3(6.25f, 0f, z), -90f, pairRB: true, castShadows: false));
            }
            foreach (float cz in new[] { -17.4f, -13.8f })
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC01_WalkwayCurbRun", perm, new Vector3(1.42f, 0f, cz), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC01_WalkwayCurbRun", perm, new Vector3(6.56f, 0f, cz), 180f, pairRB: true, castShadows: false));
            }

            // Cohesive Exterior Storytelling Yard Props (TrashBin by West portico, Approach Bollards clear of WR05, ElectricalCabinet on East wall)
            void PlaceYardProp(string partName, Vector3 pos, float yaw, bool addCol = false, Vector3 colSize = default)
            {
                var go = PlaceBlenderModel("CTCC_LOC01_CourtyardProps", perm, pos, yaw, pairRB: true, castShadows: false);
                foreach (var hide in new[] { "TrashBin", "Bollard", "ElectricalCabinet" })
                {
                    if (hide == partName) continue;
                    var tf = FindDescendant(go.transform, hide);
                    if (tf != null) tf.gameObject.SetActive(false);
                }
                if (addCol)
                    Box("YardPropCol_" + partName, pos + Vector3.up * (colSize.y * 0.5f), colSize, Mat("MetalOld"), perm, solid: true)
                        .GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(go);
            }
            PlaceYardProp("TrashBin", new Vector3(0.55f, 0f, -10.95f), 25f, addCol: true, colSize: new Vector3(0.42f, 0.95f, 0.42f));
            PlaceYardProp("Bollard", new Vector3(2.04f, 0f, -20.68f), 0f, addCol: true, colSize: new Vector3(0.24f, 0.72f, 0.24f));
            PlaceYardProp("Bollard", new Vector3(5.96f, 0f, -20.68f), 0f, addCol: true, colSize: new Vector3(0.24f, 0.72f, 0.24f));
            PlaceYardProp("ElectricalCabinet", new Vector3(12.78f, 1.38f, -12.60f), -90f);

            // Entrance Portico Micro-Details: Wet black honeycomb rubber doormat inside entry + stainless umbrella stand by East column (clear of x in [2.8..5.2]!)
            var matGo = PlaceBlenderModel("CTCC_LOC01_PorticoDetails", perm, new Vector3(4.00f, 0.004f, -8.72f), 0f, pairRB: true, castShadows: false);
            var umbOnMat = FindDescendant(matGo.transform, "UmbrellaStand");
            if (umbOnMat != null) umbOnMat.gameObject.SetActive(false);
            staticArchitecture.Add(matGo);

            var umbGo = PlaceBlenderModel("CTCC_LOC01_PorticoDetails", perm, new Vector3(5.68f, 0.0f, -9.90f), -22f, pairRB: true, castShadows: false);
            var matOnUmb = FindDescendant(umbGo.transform, "EntryMat");
            if (matOnUmb != null) matOnUmb.gameObject.SetActive(false);
            staticArchitecture.Add(umbGo);

            // Lush Tropical Elephant-Ear Shrubs (cây ráy / chuối cảnh) seated naturally in raised wet planter mound & corners
            var shrubSpots = new (Vector3 p, float yaw, float s)[]
            {
                (new Vector3(7.45f, 0.24f, -14.2f), 18f, 1.08f),
                (new Vector3(9.65f, 0.24f, -15.6f), 132f, 0.96f),
                (new Vector3(7.85f, 0.24f, -16.1f), 245f, 0.92f),
                (new Vector3(-3.35f, 0f, -11.4f), 55f, 1.12f),
                (new Vector3(-3.65f, 0f, -18.2f), 210f, 0.98f),
                (new Vector3(10.8f, 0f, -10.8f), 310f, 1.02f),
            };
            foreach (var sp in shrubSpots)
            {
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", perm, sp.p, sp.yaw,
                    pairRB: false, scale: Vector3.one * sp.s, castShadows: false));
            }

            // The crossfall sheds water toward the drain grates and the canopy downspout splash block.
            Decal("CourtyardPuddle_1", "DampFloor", new Vector3(2.28f, 0.01f, -17.00f), Vector3.up, 2.25f, 1.25f, .12f, realRoot, .82f, 31);
            Decal("CourtyardPuddle_2", "DampFloor", new Vector3(5.62f, 0.01f, -13.79f), Vector3.up, 2.10f, .96f, .12f, realRoot, .78f, -23);
            Decal("ApproachPuddle", "DampFloor", new Vector3(5.09f, 0.01f, -21.50f), Vector3.up, 1.85f, .92f, .12f, realRoot, .78f, 24);
            Decal("DownspoutSplashDamp", "DampFloor", new Vector3(6.42f, 0.01f, -10.84f), Vector3.up, 1.45f, 1.15f, .12f, realRoot, .84f, -14);

            // Dual Box-Projected Exterior Reflection Probes (Courtyard/Canopy + Outer Gate/Approach) for realistic wet reflections!
            var extProbeCourt = CreateReflectionProbe("Local reflection · LOC01 Courtyard", new Vector3(4.0f, 2.1f, -13.8f), new Vector3(18.0f, 7.2f, 13.0f), perm);
            var extProbeApproach = CreateReflectionProbe("Local reflection · LOC01 Approach", new Vector3(4.0f, 2.1f, -22.2f), new Vector3(18.0f, 7.2f, 9.5f), perm);
            if (loc01 != null)
            {
                loc01.probes.Add(extProbeCourt);
                loc01.probes.Add(extProbeApproach);
            }
        }

        private void DressLoc02Reception()
        {
            var loc02 = multiScene ? zones["LOC02"] : null;
            Transform perm = loc02 != null ? loc02.permanent : permanent;
            Transform realRoot = loc02 != null ? loc02.real : real;
            Transform repRoot = loc02 != null ? loc02.report : report;

            // Iconic Vietnamese Hospital Glazed Reception Partition mounted cleanly along east counter edge (x = 2.02, y = 1.125)
            // The pass-through and south end frame Lan and the F101 sheet in CH01.
            var partition = PlaceBlenderModel("CTCC_ENV_ReceptionPartition", perm, new Vector3(2.02f, 1.125f, -3.24f), 0f, pairRB: true);
            staticArchitecture.Add(partition);
            ConfigureReceptionGlazing(partition);
            Sign("Reception window plaque", "Sign_ReceptionWindow", new Vector3(2.09f, 2.34f, -3.24f), Vector3.right,
                new Vector2(0.86f, 0.24f), perm, metalBacking: true);

            // Authentic November 2005 Wall Calendar mounted on solid south west-wall pier (z in [-8..-5.35] — never floats over S1 stairwell!)
            Sign("Calendar Nov 2005", "Calendar2005", new Vector3(-0.985f, 1.56f, -5.85f), Vector3.right,
                new Vector2(0.46f, 0.64f), perm, metalBacking: false);

            // Reception Storytelling Details: true R vs B operational differentiation!
            // 2005 B active shift: Lan's warm ceramic teapot & cups set out on counter; 2012 R abandoned: tea tray cleared, fallen dusty slips!
            var details = PlaceBlenderModel("CTCC_PROP_ReceptionDetails", repRoot, new Vector3(1.62f, 1.128f, -4.52f), 12f, pairRB: false, castShadows: false);
            staticArchitecture.Add(details);
            var plant = PlaceBlenderModel("CTCC_PROP_ReceptionDetails", perm, new Vector3(8.15f, 0f, -7.15f), -35f, pairRB: true);
            // Hide tea tray on corner plant copy & hide plant on counter copy if both sub-meshes live inside ReceptionDetails
            var trayOnCorner = FindDescendant(plant.transform, "LanTeaSet");
            if (trayOnCorner != null) trayOnCorner.gameObject.SetActive(false);
            var potOnDesk = FindDescendant(details.transform, "PottedPlant");
            if (potOnDesk != null) potOnDesk.gameObject.SetActive(false);
            staticArchitecture.Add(plant);

            // 2012 R abandoned counter traces (tea ring wear + two stray weathered paper slips on floor/counter)
            Decal("ReceptionAbandonedTrayWearR", "CH01_VarnishWear", new Vector3(1.62f, 1.132f, -4.52f), Vector3.up, 0.42f, 0.36f, 0.08f, realRoot, 0.72f);
            Box("AbandonedCounterSlipA_R", new Vector3(1.56f, 1.132f, -4.42f), new Vector3(0.20f, 0.004f, 0.27f), Mat("KraftPaper"), realRoot).transform.localRotation = Quaternion.Euler(0, 17f, 0);
            Box("AbandonedFloorSlipB_R", new Vector3(6.62f, 0.004f, -4.85f), new Vector3(0.21f, 0.004f, 0.28f), Mat("Paper"), realRoot).transform.localRotation = Quaternion.Euler(0, -34f, 0);

            // Spare Flashlight Battery resting flush on lower accessible reception counter wing (CH01-Q09!)
            var battRoot = Group("Spare flashlight battery", perm, new Vector3(1.75f, 0.835f, -5.50f));
            PlaceBlenderModel("CTCC_LOC02_SpareBattery", battRoot, new Vector3(0f, -0.020f, 0f), 0f, pairRB: false, castShadows: true);
            CapsuleTarget("BATTERY", "Pin đèn pin dự phòng", Vector3.zero, new Vector3(0.32f, 0.28f, 0.32f), battRoot);

            // LOC02 1987 Architectural Ceiling Beams, Perimeter Cornice & Structural Pilasters
            var ceilingArch = PlaceBlenderModel("CTCC_LOC02_CeilingBeams", perm, new Vector3(4.0f, 0f, -4.0f), 0f, pairRB: true, castShadows: true);
            staticArchitecture.Add(ceilingArch);
            // Glass-fronted varnished ironwood Vietnamese hospital department & fee directory cabinet + regulations frame + oscillating wall fan!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC02_InfoCabinet", perm, new Vector3(8.985f, 1.72f, -6.58f), 0f, pairRB: true, castShadows: false));
            Sign("Waiting hall rules frame", "WardRules", new Vector3(8.982f, 1.66f, -3.76f), Vector3.left,
                new Vector2(0.58f, 0.76f), perm, metalBacking: true);
            staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallOscFan", perm, new Vector3(8.96f, 2.46f, -2.86f), 180f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_FireExtinguisher", perm, new Vector3(8.94f, 0.98f, -.35f), 90f, pairRB: true, castShadows: false));
            // Subtle aged tropical plaster-peel & entrance wet-boot scuff decals grounding LOC02!
            Decal("Loc02EastPlasterPeelR", "PlasterPeel", new Vector3(8.99f, 2.35f, -4.65f), Vector3.left, 1.45f, 1.20f, 0.16f, realRoot, 0.76f);
            Decal("Loc02NorthPlasterPeelR", "PlasterPeel", new Vector3(7.45f, 2.28f, -0.02f), Vector3.back, 1.65f, 1.15f, 0.16f, realRoot, 0.72f);
            Decal("Loc02EntryScuffGrimeR", "FloorScuffGrime", new Vector3(4.00f, 0.014f, -7.25f), Vector3.up, 1.85f, 1.55f, 0.10f, realRoot, 0.78f, 12f);

            // LOC02 Wall Fittings: Framed Vietnamese Duty Roster Board (south-west wall) & 1987 Fan Regulator / Switchboard!
            var rosterHost = PlaceBlenderModel("CTCC_LOC02_WallFittings", perm, new Vector3(-0.99f, 1.66f, -6.82f), 0f, pairRB: true, castShadows: true);
            var swOnRoster = FindDescendant(rosterHost.transform, "SwitchBoard");
            if (swOnRoster != null) swOnRoster.gameObject.SetActive(false);
            staticArchitecture.Add(rosterHost);

            var switchHost = PlaceBlenderModel("CTCC_LOC02_WallFittings", perm, new Vector3(-0.99f, 1.32f, -0.82f), 0f, pairRB: true, castShadows: true);
            var rbOnSwitch = FindDescendant(switchHost.transform, "RosterBoard");
            if (rbOnSwitch != null) rbOnSwitch.gameObject.SetActive(false);
            staticArchitecture.Add(switchHost);

            // Closed Khu B Stairwell Barrier in east reception bay (x = 7.95, z = -1.15) — CH01-Q11 authentic world boundary!
            var barrier = PlaceBlenderModel("CTCC_ENV_StairwellBarrier", perm, new Vector3(7.55f, 0f, -0.95f), 0f, pairRB: true);
            Box("Stairwell barrier col", new Vector3(7.55f, 0.72f, -0.95f), new Vector3(2.2f, 1.44f, 0.45f),
                Mat("MetalOld"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(barrier);
            Sign("Khu B closed sign", "Sign_KhuBClosed", new Vector3(7.55f, 1.18f, -1.18f), Vector3.back,
                new Vector2(0.84f, 0.42f), perm, metalBacking: true);
            CapsuleTarget("STAIRWELL", "Lối lên Khu B (Đã rào chắn)", new Vector3(7.55f, 1.15f, -1.35f), new Vector3(1.8f, 1.4f, 0.45f), perm);

            var glassSil = Lamp("Reception glass silhouette backlight", LightType.Point, new Vector3(-0.32f, 2.02f, -0.58f), 1.85f, 4.2f,
                new Color(0.68f, 0.78f, 0.72f), perm);

            var lanSilPt = Group("LanSilhouettePoint", perm, new Vector3(0.56f, 0.06f, -1.54f));
            lanSilPt.localRotation = Quaternion.Euler(0f, 122f, 0f);
            var lanDeskPt = Group("LanDeskPoint", perm, new Vector3(.41f, 0f, -3.23f));
            lanDeskPt.localRotation = Quaternion.Euler(0f, 92f, 0f);
            DressLanWorkstation(perm, lanDeskPt);

            // Keep the standing mark for legacy actor checks and neutral reference captures.
            var lanStepPt = Group("LanStepOutPoint", perm, new Vector3(2.55f, 0f, -3.68f));
            lanStepPt.localRotation = Quaternion.Euler(0f, 36f, 0f);

            var lanActor = PlaceCharacterActor("CTCC_CHR_Lan", perm, lanDeskPt.position, 92f, "CHAR002_Lan",
                isApparition: false, enableBlink: true, enableLipSync: true);
            AddLanReceptionClips(lanActor);
            Lamp("Lan face soft key B", LightType.Point, new Vector3(1.54f, 1.94f, -2.75f), 1.40f, 3.55f,
                new Color(.98f, .94f, .88f), repRoot);
            Lamp("Lan warm desk rim backlight B", LightType.Point, new Vector3(-.35f, 1.56f, -3.88f), .67f, 2.8f,
                new Color(1f, .86f, .69f), repRoot);
            Lamp("Lan glass cool rim fill B", LightType.Point, new Vector3(.84f, 1.85f, -4.40f), .38f, 2.75f,
                new Color(.83f, .91f, .93f), repRoot);

            var lanVoice = CreateVoiceAnchor("LanVoiceAnchor", lanActor.transform, new Vector3(0f, 1.35f, .04f), 14f);
            var phoneVoice = CreateVoiceAnchor("PhoneAnchor", perm, new Vector3(1.65f, 1.25f, -3.55f), 12f);

            // Reception Reflection Probe (calibrated for glazed partition, terrazzo counter & perforated stainless bench)
            var recProbe = CreateReflectionProbe("Local reflection · LOC02", new Vector3(3.2f, 1.80f, -3.6f), new Vector3(10.0f, 3.65f, 8.0f), perm);
            recProbe.intensity = .85f;

            if (loc02 != null)
            {
                loc02.region.lanActor = lanActor;
                loc02.region.lanSilhouettePoint = lanSilPt;
                loc02.region.lanDeskPoint = lanDeskPt;
                loc02.region.lanStepOutPoint = lanStepPt;
                loc02.region.lanVoiceAnchor = lanVoice;
                loc02.region.phoneAnchor = phoneVoice;
                loc02.region.spareBatteryProp = battRoot.gameObject;
                loc02.region.receptionGlassSilhouette = glassSil.gameObject;
                loc02.region.b08Echo = BuildB08PerceptualEcho(perm);
                MountB02ReceptionSilhouette(loc02.region);
                loc02.probes.Add(recProbe);
            }
        }

        private B08EchoController BuildB08PerceptualEcho(Transform perm)
        {
            var echoHolder = PlaceBlenderModel("CTCC_VFX_B08Echo", perm, new Vector3(1.726f, 1.152f, -3.40f), 0f,
                pairRB: false, castShadows: false);
            echoHolder.name = "B08_PerceptualEcho";

            // Pure perceptual manifestation: strictly ZERO colliders and ZERO shadow casting!
            foreach (var col in echoHolder.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            Renderer trayRend = null, glassRend = null, haloRend = null;
            foreach (var r in echoHolder.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (r.gameObject.name.Contains("TrayImprint")) trayRend = r;
                else if (r.gameObject.name.Contains("GlassImprint")) { glassRend = r; r.enabled = false; }
                else if (r.gameObject.name.Contains("CounterAura")) { haloRend = r; r.enabled = false; }
            }

            var echoShader = Shader.Find("CTCC/PerceptualEcho") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!AssetDatabase.IsValidFolder($"{Root}/Art/Materials"))
                AssetDatabase.CreateFolder($"{Root}/Art", "Materials");
            Material MakeEchoMat(string matName, string texName, string orderTexName, Color tint, float wetGloss)
            {
                string path = $"{Root}/Art/Materials/{matName}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                Material mat = existing != null ? existing : new Material(echoShader);
                mat.shader = echoShader;
                mat.name = matName;
                if (!string.IsNullOrEmpty(texName))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Textures/{texName}.png");
                    if (tex != null) mat.SetTexture("_BaseMap", tex);
                }
                if (!string.IsNullOrEmpty(orderTexName))
                {
                    string orderPath = $"{Root}/Art/Textures/{orderTexName}.png";
                    if (AssetImporter.GetAtPath(orderPath) is TextureImporter oImp && oImp.sRGBTexture)
                    {
                        oImp.sRGBTexture = false;
                        oImp.SaveAndReimport();
                    }
                    var orderTex = AssetDatabase.LoadAssetAtPath<Texture2D>(orderPath);
                    if (orderTex != null) mat.SetTexture("_OrderMap", orderTex);
                }
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_Alpha", 0.0f);
                mat.SetFloat("_InkBleed", 1.0f);
                mat.SetFloat("_WetGloss", wetGloss);
                mat.SetFloat("_ReduceMotion", 0.0f);
                if (existing == null) AssetDatabase.CreateAsset(mat, path);
                else EditorUtility.SetDirty(mat);
                return mat;
            }

            var trayA = MakeEchoMat("CTCC_B08Echo_Tray_A", "EchoB08_Affirmed", "EchoB08_Order_Affirmed", new Color(0.95f, 0.96f, 0.98f, 0.96f), 0.34f);
            var trayB = MakeEchoMat("CTCC_B08Echo_Tray_B", "EchoB08_Unverified", "EchoB08_Order_Unverified", new Color(0.96f, 0.93f, 0.88f, 0.96f), 0.36f);
            var trayC = MakeEchoMat("CTCC_B08Echo_Tray_C", "EchoB08_Refuted", "EchoB08_Order_Refuted", new Color(0.98f, 0.94f, 0.92f, 0.98f), 0.42f);

            if (trayRend != null) trayRend.sharedMaterial = trayC;

            // AAA v3.0 (DEC-V37-AN01-03): zero neon fill light — lit organically by Minh's real flashlight!
            var ctrl = echoHolder.AddComponent<B08EchoController>();
            ctrl.trayRenderer = trayRend;
            ctrl.glassRenderer = glassRend;
            ctrl.haloRenderer = haloRend;
            ctrl.echoFillLight = null;
            ctrl.trayAffirmedMat = trayA;
            ctrl.trayUnverifiedMat = trayB;
            ctrl.trayRefutedMat = trayC;

            echoHolder.SetActive(false);
            return ctrl;
        }

        private void DressLoc03Ward101AndStore()
        {
            var loc03 = multiScene ? zones["LOC03"] : null;
            Transform perm = loc03 != null ? loc03.permanent : permanent;
            Transform realRoot = loc03 != null ? loc03.real : real;

            // Hero Physical Payoff inside Store Room (Kho giường 101): Dismantled 4th Bed Frame + Folded Blankets!
            // Positioned cleanly along Store north wall (x=15.55, z=5.02) — completely clear of E11 dry shelf (z=2.61) and walkway (z=3.62)!
            var dismantled = PlaceBlenderModel("CTCC_PROP_DismantledBedFrame", realRoot, new Vector3(15.55f, 0f, 5.02f), 180f, pairRB: false, forceAged: true);
            Box("Dismantled bed col", new Vector3(15.55f, 0.45f, 5.02f), new Vector3(1.95f, 0.90f, 0.72f),
                Mat("MetalOld"), realRoot, solid: true).GetComponent<Renderer>().enabled = false;
            Decal("DismantledBedAO", "BedContact", new Vector3(15.55f, 0.01f, 5.02f), Vector3.up, 2.2f, 1.0f, 0.25f, realRoot, 0.85f);

            // Authentic 1987 Vietnamese ward wooden bed-head bumper guard rails (North Beds 1-2 & South Bed 3 ONLY — Bed 4 alcove x>10.4 stays 100% pure per DEC-V361-CH01-01!)
            // Seated flush to wall faces (z=8.00 / z=2.00) with UVs rotated 90 deg so timber grain runs horizontally along the rail.
            static void OrientHorizontalWoodGrain(GameObject go)
            {
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) return;
                var m = mf.sharedMesh;
                var uvs = m.uv;
                var norms = m.normals;
                for (int i = 0; i < uvs.Length; i++)
                {
                    if (Mathf.Abs(norms[i].y) < 0.90f)
                        uvs[i] = new Vector2(uvs[i].y, uvs[i].x);
                }
                m.uv = uvs;
                m.RecalculateTangents();
            }
            OrientHorizontalWoodGrain(Surface("Ward101 North bumper rail", new Vector3(9.65f, 0.78f, 7.978f), new Vector3(7.15f, 0.11f, 0.044f), "WoodDoorR", "WoodDoorB", solid: false, tile: 1.4f, isStatic: true, parent: perm));
            OrientHorizontalWoodGrain(Surface("Ward101 South Bed3 bumper rail", new Vector3(7.72f, 0.78f, 2.022f), new Vector3(3.35f, 0.11f, 0.044f), "WoodDoorR", "WoodDoorB", solid: false, tile: 1.4f, isStatic: true, parent: perm));
            // Subtle tropical damp limewash peeling & floor scuff decals grounding Room 101 in R (2012)
            Decal("Ward101SinkWallPeelR", "PlasterPeel", new Vector3(13.68f, 2.05f, 7.15f), Vector3.left, 1.35f, 1.10f, 0.16f, realRoot, 0.78f);
            Decal("Ward101SouthWallPeelR", "PlasterPeel", new Vector3(8.55f, 2.22f, 2.02f), Vector3.forward, 1.55f, 1.15f, 0.16f, realRoot, 0.74f);
            Decal("Ward101DoorScuffR", "FloorScuffGrime", new Vector3(6.45f, 0.014f, 4.75f), Vector3.up, 1.65f, 1.35f, 0.10f, realRoot, 0.70f, -15f);

            // Lush Tropical Shrubs outside Room 101's 3 north windows (framing monsoon rain view!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", perm, new Vector3(7.35f, -0.14f, 10.6f), 42f, pairRB: false, scale: Vector3.one * 1.15f, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", perm, new Vector3(10.35f, -0.14f, 11.2f), 165f, pairRB: false, scale: Vector3.one * 1.05f, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalShrub", perm, new Vector3(12.85f, -0.14f, 10.4f), 280f, pairRB: false, scale: Vector3.one * 0.95f, castShadows: false));

            // Rigged CHAR007 / C01 Bé An Apparition (hidden by default; gentle Fresnel fade during CH02-T02 & post-VerifyAn!)
            var anActor = PlaceCharacterActor("CTCC_CHR_AnApparition", perm, new Vector3(10.85f, 0f, 3.65f), -68f, "CHAR007_An",
                isApparition: true, enableBlink: true, enableLipSync: true);
            anActor.gameObject.SetActive(false);

            var anVoice = CreateVoiceAnchor("AnVoiceAnchor", anActor.transform, new Vector3(0f, 1.02f, 0f), 11f);
            var paVoice = CreateVoiceAnchor("PaSpeakerAnchor", perm, new Vector3(5.50f, 2.62f, 3.35f), 22f);

            if (loc03 != null)
            {
                loc03.region.anActor = anActor;
                loc03.region.anVoiceAnchor = anVoice;
                loc03.region.paSpeakerAnchor = paVoice;
            }
        }

        private void DressLoc04Emergency()
        {
            var loc04 = multiScene ? zones["LOC04"] : null;
            Transform perm = loc04 != null ? loc04.permanent : permanent;
            Transform realRoot = loc04 != null ? loc04.real : real;
            Transform repRoot = loc04 != null ? loc04.report : report;

            // Hero 1987 Emergency Bay Architectural Envelope: concrete ceiling girders, cornice, pilasters,
            // stainless/rubber stretcher bumper rails, overhead electrical conduits & 3 dual-T8 fluorescent troffers!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_CeilingArch", perm, new Vector3(4.0f, 0f, 19.0f), 0f, pairRB: true, castShadows: false));
            // Ceiling-mounted articulated Vietnamese minor-surgery shadowless exam lamp hovering cleanly above ER stretcher (y=2.28m)!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_ExamLamp", perm, new Vector3(7.20f, 3.58f, 18.95f), 15f, pairRB: true, castShadows: false));
            // Wall-mounted dual-panel backlit Chest X-Ray Film Viewer on East wall (100% clear of pilasters z=16.72/20.98 & gas manifold z=19.0!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC04_XRayViewer", perm, new Vector3(8.98f, 1.74f, 17.76f), 90f, pairRB: true, castShadows: false));
            Lamp("ER XRay viewer clinical glow B", LightType.Point, new Vector3(8.42f, 1.74f, 17.76f), 0.52f, 2.6f, new Color(0.84f, 0.94f, 0.96f), repRoot);
            // Subtle aged plaster-peel & rubber stretcher-wheel grime decals grounding LOC04!
            Decal("ER_EastPlasterPeelR", "PlasterPeel", new Vector3(8.98f, 2.38f, 20.65f), Vector3.left, 1.55f, 1.15f, 0.16f, realRoot, 0.78f);
            Decal("ER_WestPlasterPeelR", "PlasterPeel", new Vector3(-0.98f, 2.25f, 17.95f), Vector3.right, 1.45f, 1.10f, 0.16f, realRoot, 0.74f);
            Decal("ER_DoorScuffGrimeR", "FloorScuffGrime", new Vector3(4.00f, 0.014f, 17.20f), Vector3.up, 2.15f, 1.85f, 0.10f, realRoot, 0.76f, -8f);
            Decal("ER_StretcherScuff", "FloorScuffGrime", new Vector3(7.20f, 0.013f, 18.95f), Vector3.up, 1.65f, 2.55f, 0.10f, perm, 0.58f, 14f);
            // DEC-WORLD-18: Dense multi-layer ER horror decals (iodine spills, wet reflections, rubble scatter, stretcher gouges, door kicks)
            Decal("ER_PovidineSpill_Stretcher", "PovidineSpill", new Vector3(6.62f, 0.010f, 18.75f), Vector3.up, 0.92f, 0.84f, 0.10f, realRoot, 0.92f, 19f, 22f);
            Decal("ER_PovidineSpill_Trolley", "PovidineSpill", new Vector3(1.55f, 0.010f, 19.35f), Vector3.up, 0.76f, 0.68f, 0.10f, realRoot, 0.88f, -26f, 22f);
            Decal("ER_PuddleMirror_Center", "PuddleMirror", new Vector3(4.25f, 0.010f, 18.85f), Vector3.up, 2.15f, 1.65f, 0.10f, realRoot, 0.90f, 12f, 22f);
            Decal("ER_PlasterCrumb_East", "PlasterCrumbScatter", new Vector3(8.56f, 0.009f, 20.65f), Vector3.up, 1.48f, 0.88f, 0.09f, realRoot, 0.90f, -90f, 22f);
            Decal("ER_PlasterCrumb_West", "PlasterCrumbScatter", new Vector3(-0.56f, 0.009f, 17.95f), Vector3.up, 1.42f, 0.84f, 0.09f, realRoot, 0.88f, 90f, 22f);
            Decal("ER_StretcherWallGouge_W", "StretcherWallGouge", new Vector3(-0.98f, 0.86f, 19.65f), Vector3.right, 2.40f, 0.48f, 0.12f, realRoot, 0.90f, 0f, 22f);
            Decal("ER_BedDragScuff_Triage", "BedDragScuff", new Vector3(5.85f, 0.010f, 18.95f), Vector3.up, 1.65f, 1.85f, 0.10f, realRoot, 0.84f, 16f, 22f);
            Decal("ER_WindDrift_NE", "CornerWindDrift", new Vector3(8.35f, 0.009f, 21.35f), Vector3.up, 1.25f, 1.25f, 0.09f, realRoot, 0.86f, 270f, 22f);
            Decal("ER_DoorKickGrime_Main", "DoorKickGrime", new Vector3(4.00f, 0.34f, 16.05f), Vector3.forward, 1.65f, 0.68f, 0.10f, realRoot, 0.86f, 0f, 22f);

            // Illuminated Crimson Emergency Light Boxes above BOTH Door A (x=4.0) and Door B (x=0.05) facing corridor!
            var redLights = new List<Light>();
            foreach (float x in new[] { 4.0f, 0.05f })
            {
                var box = PlaceBlenderModel("CTCC_PROP_EmergencyLightBox", perm, new Vector3(x, 2.94f, 15.84f), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(box);
                Sign("EmergencyBoxFace_" + x.ToString("0"), "Sign_EmergencyBox", new Vector3(x, 2.94f, 15.762f), Vector3.back,
                    new Vector2(1.06f, 0.30f), perm, metalBacking: false);
                var rl = Lamp("Emergency crimson glow " + x.ToString("0"), LightType.Point, new Vector3(x, 2.74f, 15.35f),
                    1.15f, 7.2f, new Color(0.92f, 0.22f, 0.16f), perm);
                redLights.Add(rl);
            }

            // Atmospheric ER Interior Overhead Fluorescent + Cool Triage Spill (clear, eerie clinical contrast!)
            Lamp("ER triage overhead R", LightType.Point, new Vector3(4.2f, 3.25f, 19.3f), 2.1f, 11.0f, new Color(0.70f, 0.86f, 0.84f), perm);
            Lamp("ER stretcher exam key", LightType.Spot, new Vector3(7.25f, 3.35f, 18.85f), 5.2f, 8.5f, new Color(0.84f, 0.96f, 0.90f), perm, shadow: false)
                .transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Lamp("ER west door B fill", LightType.Point, new Vector3(0.45f, 2.85f, 18.8f), 1.35f, 7.5f, new Color(0.62f, 0.78f, 0.82f), perm);

            // High-Fidelity Blender ER Equipment Bay (East Side x in [6.2..8.9] — strictly clear of AP05 & walking paths!)
            var erStretcher = PlaceBlenderModel("CTCC_PROP_EmergencyStretcher", perm, new Vector3(7.20f, 0f, 18.95f), 14f, pairRB: true);
            Box("ER stretcher col", new Vector3(7.20f, 0.44f, 18.95f), new Vector3(0.82f, 0.88f, 2.08f),
                Mat("Steel"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(erStretcher);
            Decal("ERStretcherAO", "BedContact", new Vector3(7.20f, 0.01f, 18.95f), Vector3.up, 1.15f, 2.35f, 0.24f, perm, 0.85f);

            // Cycles-Baked Patient Vital Signs Monitor Cart rotated +54 deg facing South-West toward player & stretcher (fixes wall-facing neon cube!)
            var monCart = PlaceBlenderModel("CTCC_PROP_PatientMonitorCart", perm, new Vector3(8.22f, 0f, 19.95f), 54f, pairRB: true);
            Box("Monitor cart col", new Vector3(8.22f, 0.65f, 19.95f), new Vector3(0.58f, 1.30f, 0.56f),
                Mat("MetalOld"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(monCart);
            // Localized subtle CRT phosphor bounce cleanly in front of the matte screen — ZERO specular hotspot!
            Lamp("Monitor green screen glow", LightType.Point, new Vector3(7.68f, 1.24f, 19.56f), 0.14f, 1.15f, new Color(0.28f, 0.90f, 0.58f), repRoot);
            // Subtle dim concrete stairwell fill behind M31_Service doorway so B1 steps read cleanly instead of a pitch-black void!
            Lamp("Service stairwell landing fill", LightType.Point, new Vector3(7.00f, 1.92f, 23.10f), 0.55f, 4.6f, new Color(0.58f, 0.68f, 0.66f), perm);

            // Rolling Green Medical Oxygen Cylinder Cart + Stainless Instrument Trolley + Wall Medical Gas Manifold (all Cycles-baked R/B!)
            var o2Cart = PlaceBlenderModel("CTCC_PROP_OxygenCylinderCart", perm, new Vector3(8.25f, 0f, 17.16f), -35f, pairRB: true);
            Box("O2 cart col", new Vector3(8.25f, 0.68f, 17.16f), new Vector3(0.48f, 1.36f, 0.48f),
                Mat("GreenOxygen"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(o2Cart);

            var instTrolley = PlaceBlenderModel("CTCC_PROP_InstrumentTrolley", perm, new Vector3(1.3f, 0f, 19.45f), -22f, pairRB: true);
            Box("Inst trolley col", new Vector3(1.3f, 0.46f, 19.45f), new Vector3(0.68f, 0.92f, 0.48f),
                Mat("Steel"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(instTrolley);

            // Facing WEST (+90 deg yaw) into LOC04 so green O2 outlet, glass flowmeter, suction jar & hose are fully visible!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WallGasManifold", perm, new Vector3(8.98f, 1.48f, 19.0f), 90f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_IVStand", perm, new Vector3(6.48f, 0f, 18.25f), 25f, pairRB: true));

            // West ER Seating & Blocked Upper ICU Wing Barrier (strictly clear of Door B path x=0.05 -> x=4.0!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_WaitingBench", perm, new Vector3(-0.62f, 0f, 19.8f), 180f, pairRB: true));
            Box("ER bench col", new Vector3(-0.62f, 0.38f, 19.8f), new Vector3(0.56f, 0.76f, 2.10f),
                Mat("Steel"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_StairwellBarrier", perm, new Vector3(1.55f, 0f, 21.55f), 0f, pairRB: true));
            Box("ER barrier col", new Vector3(1.55f, 0.72f, 21.55f), new Vector3(2.15f, 1.44f, 0.45f),
                Mat("MetalOld"), perm, solid: true).GetComponent<Renderer>().enabled = false;
            Sign("ER wing closed sign", "Sign_KhuBClosed", new Vector3(1.55f, 1.18f, 21.32f), Vector3.back,
                new Vector2(0.80f, 0.40f), perm, metalBacking: true);
            CapsuleTarget("CH03_DOOR", "Lối sang Khu lưu trữ & Trạm điều dưỡng (CH03)", new Vector3(1.55f, 1.15f, 21.32f),
                new Vector3(1.4f, 1.4f, 0.45f), perm);

            // HE01 Frosted Glass Rolling Stretcher Shadow Prop (hidden until CH01 B04 corridor walk!)
            var shadowTrolley = PlaceBlenderModel("CTCC_PROP_TransportTrolley", perm, new Vector3(1.2f, 0f, 17.2f), 90f, pairRB: false);
            shadowTrolley.name = "HE01_TrolleyShadow";
            shadowTrolley.SetActive(false);

            // Rigged, Animated CHAR005 Kẻ Giữ Cửa (The Gatekeeper) — STRICTLY DORMANT until CH02 B06 after G02!
            var gkActor = PlaceCharacterActor("CTCC_CHR_Gatekeeper", perm, new Vector3(4.0f, 0f, -1.2f), 0f, "CHAR005_Gatekeeper",
                isApparition: false, enableBlink: false, enableLipSync: true);
            gkActor.gameObject.SetActive(false);
            var gkVoice = CreateVoiceAnchor("GatekeeperVoiceAnchor", gkActor.transform, new Vector3(0f, 1.78f, 0f), 20f);

            // Corridor stalk spline waypoints (south corridor -> Room 101 junction -> mid corridor -> ER glass threshold)
            var wpParent = Group("GatekeeperWaypoints", perm);
            var wps = new[]
            {
                Group("GK_WP0_South", wpParent, new Vector3(4.0f, 0f, -1.2f)),
                Group("GK_WP1_101", wpParent, new Vector3(4.0f, 0f, 4.75f)),
                Group("GK_WP2_Mid", wpParent, new Vector3(4.0f, 0f, 10.4f)),
                Group("GK_WP3_ERGlass", wpParent, new Vector3(4.0f, 0f, 14.3f)),
            };

            // ER Reflection Probe
            var erProbe = CreateReflectionProbe("Local reflection · LOC04", new Vector3(4.0f, 1.85f, 19.0f), new Vector3(10.0f, 3.65f, 6.2f), perm);

            if (loc04 != null)
            {
                loc04.region.gatekeeperActor = gkActor;
                loc04.region.gatekeeperVoiceAnchor = gkVoice;
                loc04.region.gatekeeperWaypoints = wps;
                loc04.region.trolleyShadowProp = shadowTrolley;
                loc04.emergencyRedLights.AddRange(redLights);
                loc04.probes.Add(erProbe);
            }
        }

        private void DressLoc05ArchiveWing()
        {
            var loc05 = multiScene ? zones["LOC05"] : null;
            var upper = loc05 != null ? loc05.permanent : permanent;
            Transform perm = Group("Archive dressing", upper, new Vector3(0, ArchiveLevel, 0));
            Transform ward = Group("Ward dressing", upper, new Vector3(0, WardLevel, WardOffset));
            Transform realRoot = Group("Archive R lights", loc05?.real ?? real, new Vector3(0, ArchiveLevel, 0));
            Transform wardR = Group("Ward R lights", loc05?.real ?? real, new Vector3(0, WardLevel, WardOffset));
            Transform repRoot = Group("Archive B lights", loc05?.report ?? report, new Vector3(0, ArchiveLevel, 0));
            Transform wardB = Group("Ward B lights", loc05?.report ?? report, new Vector3(0, WardLevel, WardOffset));
            Transform memRoot = Group("Archive memory", loc05?.memory ?? memory, new Vector3(0, ArchiveLevel, 0));

            // LOC05 Nurse Station Counter (east side x=6.15, z=27.2 — completely clear of AP06 at x=4.0, z=26.4!)
            var loc05DeskCol = Box("LOC05 nurse desk", new Vector3(6.15f, 0.44f, 27.25f), new Vector3(1.05f, 0.88f, 2.25f),
                Mat("Ceramic"), ward, solid: true, isStatic: true);
            if (art)
            {
                loc05DeskCol.GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(PlaceBlenderModel("CTCC_LOC08_AdminDesk", ward, new Vector3(6.15f, 0f, 27.25f), 0f, pairRB: true, scale: new Vector3(1.12f, 1.0f, 1.26f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_NurseChair", ward, new Vector3(7.00f, 0f, 27.25f), -90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", ward, new Vector3(7.42f, 1.65f, 27.25f), 90f, pairRB: true, castShadows: false));
                // Separated cleanly east of PZ04_STATUS_BOARD (x=5.45) to eliminate z-fighting overlap!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_BedStatusBoard", ward, new Vector3(6.62f, 1.68f, 31.02f), 90f, pairRB: true, castShadows: false));
                // Architectural ceiling fluorescent fixtures & plaster weathering across LOC05, LOC06 & LOC07!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", ward, new Vector3(2.0f, 3.56f, 28.0f), 90f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", ward, new Vector3(4.0f, 3.56f, 35.5f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FluorescentFixture", perm, new Vector3(0.0f, 3.26f, 33.8f), 0f, pairRB: true, castShadows: false));
                // Fixed floor-pivoted (y=0) & N-S aligned (yaw=0/180) handrails flush along LOC06 corridor walls (x=2.68 & 5.32)!
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_HandrailBay", ward, new Vector3(2.68f, 0f, 34.5f), 0f, pairRB: true, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_HandrailBay", ward, new Vector3(5.32f, 0f, 34.5f), 180f, pairRB: true, castShadows: false));
                Decal("LOC05_WallPeelR", "PlasterPeel", new Vector3(7.48f, 2.10f, 29.0f), Vector3.left, 1.6f, 1.2f, 0.16f, wardR, 0.72f);
                Decal("LOC05_PlasterCrumbR", "PlasterCrumbScatter", new Vector3(7.08f, 0.009f, 29.0f), Vector3.up, 1.45f, 0.84f, 0.09f, wardR, 0.88f, -90f, 22f);
                Decal("LOC05_PuddleMirrorR", "PuddleMirror", new Vector3(4.25f, 0.010f, 28.6f), Vector3.up, 1.85f, 1.45f, 0.10f, wardR, 0.86f, 14f, 22f);
                Decal("LOC06_StretcherGougeE", "StretcherWallGouge", new Vector3(5.32f, 0.86f, 34.4f), Vector3.left, 2.35f, 0.46f, 0.12f, wardR, 0.88f, 0f, 22f);
                Decal("LOC06_WindDriftR", "CornerWindDrift", new Vector3(2.98f, 0.009f, 36.2f), Vector3.up, 1.18f, 1.18f, 0.09f, wardR, 0.86f, 0f, 22f);
                Decal("LOC07_FloorScuffR", "FloorScuffGrime", new Vector3(-0.65f, 0.015f, 32.2f), Vector3.up, 1.8f, 1.6f, 0.10f, realRoot, 0.70f);
                Decal("LOC07_WindDriftR", "CornerWindDrift", new Vector3(-2.65f, 0.009f, 35.8f), Vector3.up, 1.25f, 1.25f, 0.09f, realRoot, 0.86f, 90f, 22f);
                Decal("LOC07_BedDragScuffR", "BedDragScuff", new Vector3(-0.85f, 0.010f, 33.4f), Vector3.up, 1.48f, 1.38f, 0.09f, realRoot, 0.82f, -22f, 22f);
            }
            Box("Pad · brass archive marker", new Vector3(-0.6f, 0.008f, 32.2f), new Vector3(0.88f, 0.014f, 0.092f),
                Mat("Brass"), perm, isStatic: true);

            // LOC07 Central Archive Reading Stand (x=-1.65, z=32.2) & Meeting Room Radio Side Table (x=-1.85, z=35.85)
            var lecternCol = Box("AN03 archive lectern", new Vector3(-1.65f, 0.46f, 32.2f), new Vector3(0.62f, 0.92f, 0.86f),
                Mat("Wood"), perm, solid: true, isStatic: true);
            Box("Meeting room radio table", new Vector3(-1.85f, 0.42f, 35.85f), new Vector3(0.66f, 0.84f, 0.66f),
                Mat("Wood"), perm, solid: true, isStatic: true);

            if (art)
            {
                lecternCol.GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_ArchiveEquipment", "ArchiveLectern", perm, new Vector3(-1.65f, 0f, 32.2f), -90f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_ArchiveEquipment", "RadioDeskSet", perm, new Vector3(-1.85f, 0.84f, 35.85f), 25f, pairRB: true));
                staticArchitecture.Add(PlaceBlenderPart("CTCC_PROP_AdminOfficeSet", "GlassBookcase", perm, new Vector3(0.2f, 0f, 38.22f), 0f, pairRB: true));
                Sign("LOC07 Archive Plaque", "Sign_LOC07_Archive", new Vector3(-3.36f, 2.58f, 36.8f), Vector3.right, new Vector2(1.42f, 0.36f), perm, metalBacking: true);
                // Blender 4.5 CH03 Props & Architectural Modules
                var rackA = PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", perm, new Vector3(-2.85f, 0f, 31.20f), -90f, pairRB: true);
                Box("Archive rack A col", new Vector3(-2.85f, 1.05f, 31.20f), new Vector3(0.54f, 2.10f, 1.84f),
                    Mat("MetalOld"), perm, solid: true).GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(rackA);

                var rackB = PlaceBlenderModel("CTCC_ENV_ArchiveShelfRack", perm, new Vector3(-2.85f, 0f, 33.40f), -90f, pairRB: true);
                Box("Archive rack B col", new Vector3(-2.85f, 1.05f, 33.40f), new Vector3(0.54f, 2.10f, 1.84f),
                    Mat("MetalOld"), perm, solid: true).GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(rackB);

                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_PatientRegisterE03", perm, new Vector3(-1.65f, 0.925f, 32.05f), -90f, pairRB: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_KnittingBagC02", perm, new Vector3(-2.69f, 1.10f, 31.15f), -85f, pairRB: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_UnnamedBoxC12", perm, new Vector3(-2.69f, 1.10f, 33.45f), -92f, pairRB: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_PROP_VintageRadio", perm, new Vector3(-1.85f, 0.845f, 35.85f), 25f, pairRB: false));

                // Atmospheric R/B/M lighting in LOC05–07
                Lamp("LOC05 nurse station spill R", LightType.Point, new Vector3(4.2f, 2.65f, 27.2f), 3.6f, 8.5f, new Color(0.78f, 0.86f, 0.84f), wardR);
                Lamp("LOC07 archive rack spill R", LightType.Point, new Vector3(-0.9f, 2.15f, 32.35f), 3.4f, 7.7f, new Color(0.79f, 0.83f, 0.72f), realRoot);
                Lamp("LOC07 bypass spill", LightType.Point, new Vector3(0.3f, 2.7f, 36.6f), 2.35f, 6f, new Color(.70f, .82f, .79f), realRoot);
                Lamp("LOC06 duty corridor spill R", LightType.Point, new Vector3(4.0f, 2.65f, 33.5f), 2.7f, 9.0f, new Color(0.71f, 0.83f, 0.81f), wardR);
                Lamp("LOC05 nurse tube B", LightType.Point, new Vector3(4.2f, 3.15f, 27.2f), 2.15f, 9.5f, new Color(0.86f, 0.96f, 0.87f), wardB);
                Lamp("LOC07 archive tube B", LightType.Point, new Vector3(-0.8f, 3.15f, 32.5f), 2.10f, 9.5f, new Color(0.86f, 0.96f, 0.87f), repRoot);
                Lamp("LOC06 corridor tube B", LightType.Point, new Vector3(4.0f, 3.15f, 33.5f), 2.05f, 9.5f, new Color(0.86f, 0.96f, 0.87f), wardB);
            }

            // Reality.M Memory Vignette Prop & Warm Golden Lamp (CH03 AN03 — active strictly during CH03 M!)
            Transform ch03Mem = Group("CH03 · AN03 Memory Stage", memRoot);
            Lamp("Bà Lành memory vignette warm key M", LightType.Point, new Vector3(-1.18f, 1.94f, 33.38f),
                4.6f, 6.5f, new Color(1.0f, 0.83f, 0.60f), ch03Mem);
            if (art)
            {
                PlaceBlenderModel("CTCC_PROP_ArchiveChair", ch03Mem, new Vector3(-1.68f, 0, 33.08f), -76, pairRB: false);
                PlaceBlenderModel("CTCC_PROP_KnittingBagC02", ch03Mem, new Vector3(-1.66f, .49f, 33.04f),
                    -30, pairRB: false, scale: Vector3.one * .87f);
            }
            var knit = Group("Memory · named needle performance", ch03Mem, new Vector3(-1.59f, .62f, 33.05f));
            var needleA = Box("Bamboo needle, near", new Vector3(0, 0, -.032f), new Vector3(.009f, .009f, .23f), Mat("Wood"), knit);
            var needleB = Box("Bamboo needle, far", new Vector3(-.025f, .014f, .02f), new Vector3(.009f, .009f, .20f), Mat("Wood"), knit);
            needleA.transform.localRotation = Quaternion.Euler(18, -36, 0);
            needleB.transform.localRotation = Quaternion.Euler(-12, 45, 0);
            var memoryMotion = knit.gameObject.AddComponent<ArchiveMemoryMotion>();
            memoryMotion.needleA = needleA.transform;
            memoryMotion.needleB = needleB.transform;

            // Phase C (TASK013-A) + P2-2B (DEC-V45-P2-DIEGETIC-REFACTOR-01):
            // CH05 AN05 Evacuation Memory Stage in LOC05 Khu B + S1 West Gallery (active strictly during CH05 M!)
            Transform ch05Mem = Group("CH05 · AN05 Evacuation Memory Stage", loc05?.memory ?? memory);
            var ch05Beacon1 = Lamp("CH05 Khu B warm fire glow M", LightType.Point, new Vector3(-0.4f, WardLevel + 2.65f, 35.4f),
                4.4f, 12.5f, new Color(1.0f, 0.68f, 0.34f), ch05Mem);
            var ch05Beacon2 = Lamp("CH05 S1 west gallery warm glow M", LightType.Point, new Vector3(-12.2f, WardLevel + 2.65f, 21.5f),
                4.0f, 14.0f, new Color(1.0f, 0.66f, 0.32f), ch05Mem);
            var ch05Beacon3 = Lamp("CH05 S1 descent warm glow M", LightType.Point, new Vector3(-9.5f, WardLevel + 1.85f, -4.0f),
                3.6f, 12.5f, new Color(1.0f, 0.72f, 0.38f), ch05Mem);

            // Layered drifting non-strobe directional smoke ribbons (disabled cleanly when reduceMotion == true per CH05-Q04!)
            Transform smokeRoot = Group("CH05 · Guidance Smoke Volumes", ch05Mem);
            var smokeMat = art && materials.TryGetValue("BeamWarm", out var bw) ? bw : Mat("Glass");
            var smokeTransforms = new List<Transform>(9);
            void AddSmokeLayer(string label, Vector3 pos, Vector3 size)
            {
                var s = Box(label, pos, size, smokeMat, smokeRoot, solid: false);
                smokeTransforms.Add(s.transform);
            }
            AddSmokeLayer("CH05 smoke ribbon Khu B upper", new Vector3(-2.6f, WardLevel + 2.48f, 36.8f), new Vector3(3.6f, .52f, 1.35f));
            AddSmokeLayer("CH05 smoke ribbon Khu B low", new Vector3(-1.4f, WardLevel + 0.62f, 36.4f), new Vector3(2.8f, .36f, 1.15f));
            AddSmokeLayer("CH05 smoke ribbon Khu B bend", new Vector3(-7.4f, WardLevel + 2.38f, 35.2f), new Vector3(4.2f, .58f, 1.45f));
            AddSmokeLayer("CH05 smoke ribbon Gallery N upper", new Vector3(-12.2f, WardLevel + 2.42f, 23.0f), new Vector3(2.3f, .62f, 5.4f));
            AddSmokeLayer("CH05 smoke ribbon Gallery N low", new Vector3(-12.1f, WardLevel + 0.56f, 21.6f), new Vector3(1.85f, .34f, 4.2f));
            AddSmokeLayer("CH05 smoke ribbon Gallery Mid", new Vector3(-12.2f, WardLevel + 2.34f, 14.8f), new Vector3(2.2f, .58f, 5.0f));
            AddSmokeLayer("CH05 smoke ribbon Gallery S upper", new Vector3(-12.2f, WardLevel + 2.46f, 7.5f), new Vector3(2.2f, .56f, 4.8f));
            AddSmokeLayer("CH05 smoke ribbon Gallery S low", new Vector3(-12.2f, WardLevel + 0.54f, 4.6f), new Vector3(1.9f, .32f, 4.0f));
            AddSmokeLayer("CH05 smoke ribbon S1 Head", new Vector3(-12.0f, WardLevel + 2.18f, -2.2f), new Vector3(2.6f, .54f, 3.2f));

            // Pair 2 non-blocking corridor obstacle visual along S1 west gallery (clear lane on west side so player never clips!)
            var evacObstacle = Group("CH05 · Pair 2 Corridor Obstacle", ch05Mem, new Vector3(-11.45f, WardLevel, 21.5f));
            Box("Obstacle linen cart", new Vector3(0f, .44f, 0f), new Vector3(.62f, .88f, 1.24f), Mat("MetalOld"), evacObstacle, solid: false);

            // Dynamic evacuation wheelchair prop repositioned smoothly per active pair (Pair 1 -> Pair 2 -> Pair 3)
            Transform evacChair = Group("CH05 · Evac Wheelchair M", ch05Mem, new Vector3(-1.35f, WardLevel, 36.65f));
            if (art)
            {
                var chairMesh = PlaceBlenderModel("CTCC_PROP_HospitalWheelchair", evacChair, Vector3.zero, 90f, pairRB: false);
                foreach (var c in chairMesh.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            }
            else
            {
                Box("Evac chair M proxy", new Vector3(0f, .44f, 0f), new Vector3(.64f, .88f, .92f), Mat("Steel"), evacChair, solid: false);
            }

            if (loc05 != null && art)
            {
                var upperProbe = CreateReflectionProbe("Local reflection · LOC05 Upper", new Vector3(2.0f, WardLevel + 1.85f, 35.0f), new Vector3(16.0f, 4.2f, 16.0f), upper);
                loc05.probes.Add(upperProbe);
            }

            // P2-2B: Warm-amber backlit Memory Silhouette styling for CH05 Evacuation figures (eliminates exposed Lan/Gatekeeper clone faces!)
            Material ch05MemorySilMat = null;
            if (art)
            {
                var silShader = Shader.Find("CTCC/ReceptionSilhouette");
                if (silShader != null)
                {
                    if (!AssetDatabase.IsValidFolder($"{Root}/Art/Materials"))
                        AssetDatabase.CreateFolder($"{Root}/Art", "Materials");
                    string silPath = $"{Root}/Art/Materials/CTCC_CH05_MemorySilhouette.mat";
                    ch05MemorySilMat = AssetDatabase.LoadAssetAtPath<Material>(silPath);
                    bool created = ch05MemorySilMat == null;
                    if (created) ch05MemorySilMat = new Material(silShader);
                    ch05MemorySilMat.shader = silShader;
                    ch05MemorySilMat.name = "CTCC_CH05_MemorySilhouette";
                    ch05MemorySilMat.SetTexture("_BaseMap", null);
                    ch05MemorySilMat.SetFloat("_Cutoff", 0f);
                    ch05MemorySilMat.SetFloat("_CullMode", (float)CullMode.Back);
                    ch05MemorySilMat.SetColor("_CoreColor", new Color(0.042f, 0.026f, 0.016f, 1f));
                    ch05MemorySilMat.SetColor("_WarmRimColor", new Color(1.0f, 0.72f, 0.36f, 1f));
                    ch05MemorySilMat.SetColor("_CoolRimColor", new Color(0.94f, 0.54f, 0.24f, 1f));
                    ch05MemorySilMat.SetVector("_BacklightPosWS", new Vector4(-12.2f, WardLevel + 2.65f, 21.5f, 0f));
                    ch05MemorySilMat.SetVector("_LampPosWS", new Vector4(-0.4f, WardLevel + 2.65f, 35.4f, 0f));
                    ch05MemorySilMat.SetFloat("_RimPower", 2.45f);
                    ch05MemorySilMat.SetFloat("_WarmRimStrength", 0.85f);
                    ch05MemorySilMat.SetFloat("_CoolRimStrength", 0.45f);
                    ch05MemorySilMat.SetFloat("_EdgeFeather", 0.14f);
                    ch05MemorySilMat.SetFloat("_Presence", 0.90f);
                    ch05MemorySilMat.SetFloat("_Dissolve", 0.05f);
                    ch05MemorySilMat.SetFloat("_CounterCutY", 0.0f);
                    ch05MemorySilMat.SetFloat("_ReducedMotion", 0.0f);
                    ch05MemorySilMat.renderQueue = (int)RenderQueue.Transparent - 10;
                    if (created) AssetDatabase.CreateAsset(ch05MemorySilMat, silPath);
                    else EditorUtility.SetDirty(ch05MemorySilMat);
                }
            }

            void StyleAsMemorySilhouette(CharacterActor actor)
            {
                if (actor == null || ch05MemorySilMat == null) return;
                foreach (var rend in actor.GetComponentsInChildren<Renderer>(true))
                {
                    string rn = rend.name ?? "";
                    if (rn.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        rn.IndexOf("Teeth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        rn.IndexOf("Tongue", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        rn.IndexOf("Brow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        rn.IndexOf("Lash", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        rend.gameObject.SetActive(false);
                        continue;
                    }
                    int count = Mathf.Max(1, rend.sharedMaterials.Length);
                    var mats = new Material[count];
                    for (int m = 0; m < count; m++) mats[m] = ch05MemorySilMat;
                    rend.sharedMaterials = mats;
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // Reused modular rigged NPCs restyled as warm-amber backlit memory silhouettes (colliders stripped!)
            CharacterActor colleagueActor = null;
            CharacterActor vinhActor = null;
            var patientActors = new List<CharacterActor>(6);
            if (art)
            {
                colleagueActor = PlaceCharacterActor("CTCC_CHR_Lan", ch05Mem, new Vector3(-2.35f, WardLevel, 36.85f), 90f,
                    "CH05_Colleague_Nurse", isApparition: false, enableBlink: false, enableLipSync: false);
                StripActorColliders(colleagueActor);
                StyleAsMemorySilhouette(colleagueActor);

                vinhActor = PlaceCharacterActor("CTCC_CHR_Gatekeeper", ch05Mem, new Vector3(-12.2f, WardLevel, -3.2f), 0f,
                    "CH05_Director_Vinh", isApparition: false, enableBlink: false, enableLipSync: false);
                StripActorColliders(vinhActor);
                StyleAsMemorySilhouette(vinhActor);
                vinhActor.gameObject.SetActive(false);

                Vector3[] patientSpots =
                {
                    new(-1.85f, WardLevel, 35.85f), new(-1.25f, WardLevel, 36.95f), // Pair 1 (Khu B)
                    new(-12.35f, WardLevel, 22.85f), new(-12.65f, WardLevel, 20.35f), // Pair 2 (S1 Gallery)
                    new(-12.35f, WardLevel, -1.85f), new(-11.85f, WardLevel, -2.95f), // Pair 3 (S1 Stair Head)
                };
                string[] patientModels =
                {
                    "CTCC_CHR_Lan", "CTCC_CHR_Gatekeeper",
                    "CTCC_CHR_Gatekeeper", "CTCC_CHR_Lan",
                    "CTCC_CHR_Lan", "CTCC_CHR_Gatekeeper"
                };
                for (int p = 0; p < 6; p++)
                {
                    var pa = PlaceCharacterActor(patientModels[p], ch05Mem, patientSpots[p], p < 2 ? -90f : 180f,
                        $"CH05_Patient_{p + 1}", isApparition: false, enableBlink: false, enableLipSync: false);
                    StripActorColliders(pa);
                    StyleAsMemorySilhouette(pa);
                    pa.gameObject.SetActive(p < 2);
                    patientActors.Add(pa);
                }
            }

            var ch05Motion = ch05Mem.gameObject.AddComponent<Ch05EvacuationStageMotion>();
            ch05Motion.smokeRibbons = smokeTransforms.ToArray();
            ch05Motion.guideBeacons = new[] { ch05Beacon1, ch05Beacon2, ch05Beacon3 };
            ch05Motion.evacWheelchair = evacChair;
            ch05Motion.colleagueActor = colleagueActor;

            // CH05 Layer M Interactive Targets (single-press E/K accessible, zero hold-drag!)
            CapsuleTarget("CH05_M_PAIR1", "Nhóm 1 (2 bệnh nhân) · Mở lối Khu B & phối hợp đẩy xe",
                new Vector3(-2.25f, WardLevel + 1.05f, 36.85f), new Vector3(1.15f, 1.35f, 1.15f), ch05Mem);
            CapsuleTarget("CH05_M_PAIR2", "Nhóm 2 (2 bệnh nhân) · Gọi đồng nghiệp & vượt vật cản hành lang S1",
                new Vector3(-12.2f, WardLevel + 1.05f, 21.5f), new Vector3(1.45f, 1.35f, 1.35f), ch05Mem);
            CapsuleTarget("CH05_M_EXIT", "Xe bệnh nhân Khu B",
                new Vector3(-0.18f, WardLevel + 1.08f, 32.85f), new Vector3(1.18f, 1.25f, 0.98f), ch05Mem);
            ch05Mem.gameObject.SetActive(false);

            // CH03 Interactive Targets (LOC05 Nurse Station, LOC07 Archive & Meeting Loop, LOC06 Duty Corridor)
            CapsuleTarget("E03", "Sổ đăng ký bệnh nhân 12 mã (E03)", new Vector3(-1.56f, 1.05f, 31.85f), new Vector3(0.55f, 0.29f, 0.40f), perm);
            Box("Folded note · B/2", new Vector3(-1.63f, .929f, 32.49f), new Vector3(.17f, .018f, .12f), Mat("Paper"), perm);
            CapsuleTarget("C02_NOTE", "Mảnh ghi chú kẹp sợi len đỏ", new Vector3(-1.57f, 1.04f, 32.57f), new Vector3(0.40f, 0.23f, 0.23f), perm);
            CapsuleTarget("AN03", "Bàn đọc kho hồ sơ tầng 3", new Vector3(-1.65f, 1.08f, 32.20f), new Vector3(0.55f, 0.48f, 0.65f), perm);
            CapsuleTarget("C02_BAG", "Túi vải ở kệ số 2", new Vector3(-2.62f, 1.20f, 31.15f), new Vector3(0.48f, 0.42f, 0.48f), perm);
            CapsuleTarget("C02_LETTER", "Phong thư thăm bệnh", new Vector3(-2.65f, 1.54f, 31.65f), new Vector3(0.42f, 0.35f, 0.42f), perm);
            CapsuleTarget("C12_BOX", "Hộp đồ cá nhân không tên", new Vector3(-2.62f, 1.20f, 33.45f), new Vector3(0.48f, 0.42f, 0.48f), perm);
            CapsuleTarget("FS10_LOCK", "Ổ khóa tủ hồ sơ niêm phong năm 2005", new Vector3(2.87f, 1.48f, 36.4f), new Vector3(0.40f, 0.36f, 0.40f), ward);
            CapsuleTarget("RADIO_LOC07", "Đài cassette cũ trong phòng họp (Đánh lạc hướng)", new Vector3(-1.85f, 0.98f, 35.85f), new Vector3(0.48f, 0.42f, 0.48f), perm);
            CapsuleTarget("G03", "Cửa thoát khu lưu trữ (G03)", new Vector3(4.0f, 1.25f, 37.05f), new Vector3(1.04f, 0.88f, 0.22f), ward);
            CapsuleTarget("CH03_EXIT", "Hành lang chuyển tiếp CH04 (AP07)", new Vector3(4.0f, 1.15f, 39.45f), new Vector3(0.85f, 0.75f, 0.45f), ward);

            var radioPt = Group("Ch03RadioPoint", perm, new Vector3(-1.85f, 0.85f, 35.85f));
            var wpParent = Group("Ch03PatrolWaypoints", perm);
            var wps = new[]
            {
                Group("CH03_WP0_South", wpParent, new Vector3(2.6f, 0f, 31.0f)),
                Group("CH03_WP1_Mid", wpParent, new Vector3(2.5f, 0f, 36.5f)),
                Group("CH03_WP2_North", wpParent, new Vector3(-0.35f, 0f, 37.25f)),
            };

            if (loc05 != null)
            {
                loc05.region.ch03MemoryStage = ch03Mem.gameObject;
                loc05.region.ch05MemoryStage = ch05Mem.gameObject;
                loc05.region.ch05SmokeVisuals = smokeRoot.gameObject;
                loc05.region.ch05Motion = ch05Motion;
                loc05.region.ch05EvacWheelchair = evacChair;
                loc05.region.ch05ColleagueActor = colleagueActor;
                loc05.region.ch05VinhActor = vinhActor;
                loc05.region.ch05PatientActors = patientActors.ToArray();
                loc05.region.namedMemory = knit.gameObject;
                loc05.region.memoryMotion = memoryMotion;
                loc05.region.ch03PatrolWaypoints = wps;
                loc05.region.ch03RadioPoint = radioPt;
                if (art)
                {
                    var arcProbe = CreateReflectionProbe("Local reflection · LOC05", new Vector3(0f, 1.65f, 34f), new Vector3(7f, 3.3f, 9f), perm);
                    loc05.probes.Add(arcProbe);
                }
            }
        }

        private static void StripActorColliders(CharacterActor actor)
        {
            if (actor == null) return;
            foreach (var col in actor.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);
        }

        private static AudioSource CreateVoiceAnchor(string name, Transform parent, Vector3 localPos, float maxDist)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.dopplerLevel = 0f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 1.6f;
            src.maxDistance = maxDist;
            src.spatialBlend = 0.78f;
            return src;
        }
    }
}
