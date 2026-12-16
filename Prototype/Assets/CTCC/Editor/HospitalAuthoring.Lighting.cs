using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private void LightAndStage()
        {
            ConfigureUrpPipeline();

            // Procedural layered monsoon storm-cloud skybox (zero white procedural sky glow; dramatic backlit moon break!)
            RenderSettings.skybox = art && materials.TryGetValue("MonsoonNightSky", out var skyMat) ? skyMat : null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.138f, .196f, .238f);
            RenderSettings.ambientEquatorColor = new Color(.096f, .128f, .148f);
            RenderSettings.ambientGroundColor = new Color(0.038f, 0.042f, 0.040f);
            RenderSettings.fog = art;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0022f;
            RenderSettings.reflectionIntensity = 0.94f;

            // Camera stays in Bootstrap persistent scene (positioned at AP00); farClipPlane 190m covers full 100x110m campus!
            Vector3 ap00Pos = layout.pads.Single(p => p.id == "AP00") is var p0 ? new Vector3(p0.x, 0.015f, p0.z) : new Vector3(4f, 0.015f, -21.2f);
            var rig = Group("Seeded player view", world.transform, ap00Pos + Vector3.up * 1.62f);
            var camera = rig.gameObject.AddComponent<Camera>();
            rig.tag = "MainCamera";
            camera.clearFlags = art && RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            // Atmospheric stormy indigo-slate monsoon night sky fallback
            camera.backgroundColor = new Color(0.058f, 0.095f, 0.125f);
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.055f;
            camera.farClipPlane = 290f;
            camera.allowHDR = true;
            camera.allowMSAA = false;
            var parameters = camera.GetUniversalAdditionalCameraData();
            parameters.renderPostProcessing = art;
            parameters.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            parameters.antialiasingQuality = AntialiasingQuality.Medium;
            rig.gameObject.AddComponent<AudioListener>();

            // Directional overcast monsoon moonlight lives in Bootstrap so all additive zones share consistent sun/moon shadows!
            var moon = Group("Overcast monsoon moonlight", permanent).gameObject.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.transform.rotation = Quaternion.Euler(34f, 192f, 0f);
            moon.color = new Color(.64f, .78f, .90f);
            moon.intensity = art ? 1.08f : 1.7f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = .84f;
            moon.shadowBias = 0.035f;
            moon.shadowNormalBias = 0.30f;

            // --- R (2012) Atmospheric Warm/Cool Contrast Lighting (auto-routed to LOC01..04!) ---
            var coolNight = new Color(0.48f, 0.68f, 0.84f);
            var warmSodium = new Color(0.95f, 0.72f, 0.44f);
            var subtleBounce = new Color(.65f, .73f, .76f);

            var canopyLamp = Lamp("Key below entry canopy", LightType.Spot, new Vector3(4.0f, 2.68f, -8.65f), 4.65f, 13.0f, warmSodium, permanent, shadow: art);
            canopyLamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            canopyLamp.spotAngle = 118f;
            canopyLamp.innerSpotAngle = 60f;
            canopyLamp.shadowStrength = 0.85f;
            Lamp("Street wash at the gate", LightType.Point, new Vector3(5.85f, 4.10f, -21.15f), 3.65f, 14.5f, new Color(.82f, .83f, .78f), permanent);
            if (art)
            {
                // Eye-guiding warm wet-courtyard specular lead pulling player gaze from GATE-CONG drain grate straight to AN SINH portico!
                Lamp("Sodium spill reflected by the wet court", LightType.Point, new Vector3(4.00f, 1.48f, -14.15f),
                    1.92f, 10.8f, new Color(.94f, .78f, .54f), real);
                var threshold = Lamp("Street-side wash along gate ironwork", LightType.Spot, new Vector3(3.9f, 3.85f, -23.3f),
                    3.6f, 10.5f, new Color(.82f, .80f, .72f), real);
                threshold.transform.LookAt(new Vector3(4.15f, 1.55f, -20.0f));
                threshold.spotAngle = 86f;
                threshold.innerSpotAngle = 46f;
                Lamp("Return from under the entry eave", LightType.Point, new Vector3(4.25f, 1.58f, -10.55f),
                    1.18f, 8.6f, new Color(.92f, .79f, .58f), real);
            }
            Lamp("Bounced entry spill", LightType.Point, new Vector3(4.6f, 2.35f, -4.5f), 1.15f, 8.6f, coolNight, permanent);
            Lamp("Emergency glass return", LightType.Point, new Vector3(6.20f, 2.65f, 19.48f), 1.48f, 9.8f, coolNight, permanent);
            Lamp("Wayfinding on staff corridor", LightType.Point, new Vector3(0.2f, 2.66f, 8.3f), 0.72f, 11.0f, coolNight, permanent);

            // Sculpted horror chiaroscuro bounce fills in R (tight Forward+ cluster ranges so moonlight gobo bars & crimson ER glow pop!)
            Lamp("Room 101 floor bounce R", LightType.Point, new Vector3(9.32f, 1.76f, 5.46f), 1.05f, 6.4f, subtleBounce, real);
            Lamp("Back wall warm dust bounce R", LightType.Point, new Vector3(12.15f, 2.50f, 4.02f), .96f, 5.0f, new Color(0.80f, 0.76f, 0.64f), real);
            // Subtle Bed 4 alcove investigative trace rim (keeps slippers, wheel tracks & wall "4" plaque readable in dark R without breaking dread!)
            Lamp("Room 101 Bed4 alcove trace rim R", LightType.Point, new Vector3(11.85f, 1.42f, 3.42f), 0.78f, 3.8f, new Color(0.62f, 0.78f, 0.88f), real);
            Lamp("Dry store readable spill R", LightType.Point, new Vector3(15.6f, 2.45f, 3.65f), 1.76f, 4.8f, new Color(0.86f, 0.78f, 0.62f), real);
            // Eye-guiding moonlit doorway floor slash spilling out of ajar DOOR-101 across dark HALL tiles (contrasts crimson ER ahead!)
            var corrSpill = Lamp("Corridor doorway spill R", LightType.Spot, new Vector3(6.55f, 2.38f, 4.75f), 5.35f, 9.6f, new Color(0.56f, 0.78f, 0.94f), real, shadow: art);
            corrSpill.transform.LookAt(new Vector3(3.25f, 0.12f, 4.75f));
            corrSpill.spotAngle = 64f;
            corrSpill.innerSpotAngle = 28f;
            Lamp("Corridor south spill R", LightType.Point, new Vector3(4.0f, 2.55f, 2.45f), 0.74f, 5.4f, coolNight, real);
            Lamp("Corridor ambient depth R", LightType.Point, new Vector3(4.0f, 2.55f, 5.25f), 0.82f, 7.0f, coolNight, real);
            Lamp("Corridor mid bounce R", LightType.Point, new Vector3(4.0f, 2.55f, 10.6f), 0.78f, 6.6f, coolNight, real);
            Lamp("Corridor far red emergency hint R", LightType.Point, new Vector3(4.0f, 2.75f, 14.15f), 1.62f, 8.0f, new Color(0.94f, 0.22f, 0.16f), real);
            // STAFF Corridor R (2012): tightly clustered ranges (<=5.4m), source-motivated floor/reveal bounces (zero global gamma lift!)
            // + focused grazing spot onto nursing desk logbook & DRAWER-NURSE pull, keeping crimson CẤP CỨU lightbox dominant!
            Lamp("Staff desk ambient R", LightType.Point, new Vector3(-0.18f, 2.15f, 3.55f), 0.56f, 4.6f, new Color(0.48f, 0.64f, 0.76f), real);
            Lamp("Staff south lobby floor bounce R", LightType.Point, new Vector3(0.05f, 0.72f, 2.35f), 0.68f, 4.8f, new Color(0.74f, 0.76f, 0.72f), real);
            Lamp("Staff cross-door reveal bounce R", LightType.Point, new Vector3(1.32f, 1.38f, 7.50f), 0.62f, 4.2f, new Color(0.58f, 0.74f, 0.86f), real);
            Lamp("Hall cross-door jamb graze R", LightType.Point, new Vector3(2.72f, 1.32f, 7.45f), 0.56f, 3.8f, new Color(0.56f, 0.72f, 0.84f), real);
            var staffDeskMoonSpot = Lamp("Staff workstation moonlight rim R", LightType.Spot, new Vector3(-0.32f, 2.08f, 3.02f), 2.15f, 4.4f, new Color(0.68f, 0.82f, 0.90f), real);
            staffDeskMoonSpot.transform.LookAt(new Vector3(0.88f, 0.88f, 3.58f));
            staffDeskMoonSpot.spotAngle = 68f;
            staffDeskMoonSpot.innerSpotAngle = 30f;
            Lamp("Staff north ER crimson floor bounce R", LightType.Point, new Vector3(0.05f, 0.80f, 11.35f), 0.58f, 5.0f, new Color(0.86f, 0.28f, 0.22f), real);
            Lamp("Staff north red emergency hint R", LightType.Point, new Vector3(0.05f, 2.68f, 13.65f), 1.24f, 5.8f, new Color(0.92f, 0.24f, 0.18f), real);
            Lamp("Desk readable spill R", LightType.Point, new Vector3(2.90f, 2.26f, -3.86f), 1.12f, 7.2f, new Color(0.60f, 0.72f, 0.78f), real);
            // Focused shadow-casting warm tungsten desk lamp cone emanating directly from inside the green-enamel bell shade
            // Tightened warm sanctuary cone (DEC-V39-POV-FIDELITY-01) so eye snaps straight to AN01 DutyLedger, Lan & BOARD in BOTH R and B!
            var deskConeR = Lamp("Reception desk lamp warm glow", LightType.Spot, new Vector3(1.56f, 1.50f, -3.94f), 2.35f, 3.60f, new Color(1.0f, 0.75f, 0.42f), real, shadow: art);
            deskConeR.transform.LookAt(new Vector3(1.58f, 1.12f, -3.42f));
            deskConeR.spotAngle = 86f;
            deskConeR.innerSpotAngle = 38f;
            deskConeR.shadowStrength = 0.80f;
            deskConeR.shadowBias = 0.018f;
            deskConeR.shadowNormalBias = 0.14f;
            var deskConeB = Lamp("Reception desk lamp active B", LightType.Spot, new Vector3(1.56f, 1.50f, -3.94f), 2.18f, 3.65f, new Color(1.0f, 0.82f, 0.50f), report, shadow: art);
            deskConeB.transform.LookAt(new Vector3(1.54f, 1.12f, -3.38f));
            deskConeB.spotAngle = 88f;
            deskConeB.innerSpotAngle = 40f;
            deskConeB.shadowStrength = 0.72f;
            deskConeB.shadowBias = 0.018f;
            deskConeB.shadowNormalBias = 0.14f;
            // Subtle cool monsoon entry spill from courtyard doorway into abandoned R lobby (sculpts counter relief & wet floor sheen!)
            var entrySpillR = Lamp("Reception entry monsoon spill R", LightType.Spot, new Vector3(4.05f, 2.38f, -7.75f), 2.65f, 9.2f, new Color(0.50f, 0.70f, 0.90f), real, shadow: false);
            entrySpillR.transform.LookAt(new Vector3(2.15f, 0.82f, -3.40f));
            entrySpillR.spotAngle = 92f;
            entrySpillR.innerSpotAngle = 40f;
            // Cool exterior window moonlight graze across LOC02 East Waiting Hall stainless benches (sculpted blue-steel C11-R!)
            var waitMoonR = Lamp("LOC02 East waiting moonlight rim R", LightType.Spot, new Vector3(6.65f, 2.55f, -7.25f), 4.4f, 9.6f, new Color(0.48f, 0.72f, 0.92f), real, shadow: false);
            waitMoonR.transform.LookAt(new Vector3(7.35f, 0.78f, -4.15f));
            waitMoonR.spotAngle = 104f;
            waitMoonR.innerSpotAngle = 44f;
            // Subtle warm desk-lamp indirect floor rebound in LOC02 R positioned lower so wainscoting, plinth & floor cove read cleanly without upper-slab glare!
            Lamp("Reception counter front warm bounce R", LightType.Point, new Vector3(3.05f, 0.78f, -3.50f), 0.92f, 5.4f, new Color(0.86f, 0.74f, 0.56f), real);
            // Faint cold moonlight graze across Room 101 tarnished basin & mirror in R (sculpts ceramic & rusted tap silhouette!)
            Lamp("Room 101 basin mirror moon rim R", LightType.Point, new Vector3(12.55f, 1.92f, 6.62f), 0.62f, 3.0f, new Color(0.50f, 0.72f, 0.88f), real);
            // Restrained lobby floor/apron bounce in B so warm desk lamp pool leads the player's eye across reception!
            Lamp("Reception counter front fill B", LightType.Point, new Vector3(3.15f, 0.98f, -3.95f), 0.56f, 5.4f, new Color(0.90f, 0.88f, 0.78f), report);
            // Warm localized shadow-casting gooseneck reading lamp pool over STAFF nursing desk in 2005 B!
            var staffSconceB = Lamp("Staff desk sconce B", LightType.Spot, new Vector3(0.68f, 1.56f, 3.30f), 1.85f, 3.8f, new Color(1.0f, 0.84f, 0.56f), report, shadow: art);
            staffSconceB.transform.LookAt(new Vector3(0.88f, 0.90f, 3.45f));
            staffSconceB.spotAngle = 96f;
            staffSconceB.innerSpotAngle = 42f;
            staffSconceB.shadowStrength = 0.74f;
            staffSconceB.shadowBias = 0.018f;
            staffSconceB.shadowNormalBias = 0.14f;

            // --- B (2005) Institutional Operational Fluorescent T8 Fixtures ---
            var cleanTube = new Color(.98f, 1f, .94f);
            Tube(new Vector3(4.00f, 3.59f, 4.75f), 0f, cleanTube, 3.1f, castShadow: art);
            Tube(new Vector3(4.00f, 3.59f, 10.60f), 0f, cleanTube, 2.5f, castShadow: false);
            Tube(new Vector3(1.28f, 3.59f, -3.21f), 0f, cleanTube, 2.05f, castShadow: art);
            Tube(new Vector3(6.32f, 3.59f, -4.58f), 0f, cleanTube, 2.15f, castShadow: false);
            // Room 101 T8 fluorescent fixtures offset cleanly clear of ceiling fan sweep circles (West N bay & East S Bed-4 bay!)
            Tube(new Vector3(7.70f, 3.59f, 6.55f), 90f, cleanTube, 3.4f, castShadow: art);
            var bed4Tube = Tube(new Vector3(11.65f, 3.59f, 3.45f), 90f, cleanTube, 3.1f, castShadow: art);
            Tube(new Vector3(0.05f, 3.59f, 3.85f), 0f, cleanTube, 2.15f, castShadow: false, range: 5.4f);
            Tube(new Vector3(0.05f, 3.59f, 11.80f), 0f, cleanTube, 2.05f, castShadow: false, range: 5.4f);
            if (multiScene && bed4Tube != null) zones["LOC03"].region.bed4TubeLight = bed4Tube;
            else if (bed4Tube != null) world.bed4TubeLight = bed4Tube;

            Lamp("Room 101 GI bounce B", LightType.Point, new Vector3(9.65f, 0.92f, 5.0f), 0.88f, 7.2f, new Color(0.76f, 0.82f, 0.72f), report);
            Lamp("Corridor GI bounce B", LightType.Point, new Vector3(4.0f, 0.95f, 5.2f), 0.68f, 7.4f, new Color(0.74f, 0.80f, 0.72f), report);
            Lamp("Corridor GI bounce N B", LightType.Point, new Vector3(4.0f, 0.98f, 11.6f), 0.62f, 6.2f, new Color(0.74f, 0.80f, 0.72f), report);
            Lamp("Staff GI bounce B", LightType.Point, new Vector3(0.05f, 1.02f, 7.60f), 0.58f, 5.6f, new Color(0.76f, 0.82f, 0.74f), report);
            // Soft operational B-only threshold fills at north ER Door A & Door B so sage enamel & stainless kickplates read crisply in 2005 B
            // while keeping 2012 R purely crimson-dramatic (tight Forward+ ranges prevent cross-corridor tile overlap)!
            Lamp("Hall north ER threshold fill B", LightType.Point, new Vector3(4.00f, 3.05f, 14.35f), 0.95f, 4.4f, new Color(0.90f, 0.95f, 0.88f), report);
            Lamp("Staff north ER threshold fill B", LightType.Point, new Vector3(0.05f, 3.05f, 14.35f), 0.82f, 3.8f, new Color(0.90f, 0.95f, 0.88f), report);
            Lamp("Reception GI bounce B", LightType.Point, new Vector3(3.35f, 1.10f, -3.5f), .64f, 7.0f, new Color(.84f, .86f, .80f), report);

            if (!art)
                return;

            // --- Hero Shadow-Casting Window Spotlights in R with 1987 Steel Security Grille & Louver Light Cookie! ---
            // Deliberate 3-point eye-guiding investigative choreography (DEC-V39-POV-FIDELITY-01):
            //   1) West window -> doorway floor & West wall F101 clipboard (AN02)
            //   2) Mid window  -> diagonal leading slash across floor wheel tracks & Bed 4 slippers!
            //   3) East window -> backlights HospitalCurtain onto Bed 4 wall "4" plaque, medicine cabinet & KHO GIƯỜNG!
            var windowCookie = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + "WindowGrateCookie_R.png");
            var winSpecs = new (float x, Vector3 aim, float intensity, float spotAngle, bool shadow)[]
            {
                (7.35f,  new Vector3(6.48f,  0.88f, 5.38f), 11.8f, 66f, true),
                (10.28f, new Vector3(11.15f, 0.10f, 3.65f), 11.4f, 64f, true),
                (12.39f, new Vector3(12.68f, 1.02f, 3.12f),  8.2f, 68f, false)
            };
            foreach (var w in winSpecs)
            {
                var from = new Vector3(w.x, 2.58f, 10.45f);
                var to = w.aim;
                var beam = Lamp("Window key moonlight", LightType.Spot, from, w.intensity, 11.2f, new Color(0.56f, 0.80f, 0.98f), real, shadow: w.shadow);
                beam.transform.LookAt(to);
                beam.spotAngle = w.spotAngle;
                beam.innerSpotAngle = w.spotAngle * 0.56f;
                if (windowCookie != null)
                    beam.cookie = windowCookie;
                if (w.shadow)
                {
                    beam.shadowStrength = 0.92f;
                    beam.shadowBias = 0.022f;
                    beam.shadowNormalBias = 0.18f;
                    var urpLight = beam.GetUniversalAdditionalLightData();
                    if (urpLight != null)
                    {
                        var so = new SerializedObject(urpLight);
                        var tierProp = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
                        if (tierProp != null) tierProp.intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
                if (w.shadow) LightShaft(new Vector3(w.x, 1.92f, 7.98f), to, .76f, .76f, real);
            }
            Lamp("Courtyard distant amber glow", LightType.Point, new Vector3(10.2f, 3.2f, 13.8f), 6.8f, 16f, new Color(0.92f, 0.64f, 0.36f), real);

            // --- Zone-Owned Box-Projected Reflection Probes (LOC03 Ward + HALL + STAFF; LOC01/02/04 added in Zones.cs!) ---
            var rp101 = CreateReflectionProbe("Local reflection · LOC03", new Vector3(9.71f, 1.75f, 5.05f), new Vector3(8.4f, 3.65f, 6.2f), ResolveParent(permanent, new Vector3(9.71f, 0, 5.05f)));
            var rpHall = CreateReflectionProbe("Local reflection · HALL", new Vector3(4.0f, 1.75f, 8.0f), new Vector3(3.3f, 3.65f, 16.0f), ResolveParent(permanent, new Vector3(4.0f, 0, 8.0f)));
            var rpStaff = CreateReflectionProbe("Local reflection · STAFF", new Vector3(0.05f, 1.75f, 8.0f), new Vector3(2.35f, 3.65f, 16.0f), ResolveParent(permanent, new Vector3(0.05f, 0, 8.0f)));
            if (multiScene)
            {
                zones["LOC03"].probes.Add(rp101);
                zones["LOC03"].probes.Add(rpHall);
                zones["LOC03"].probes.Add(rpStaff);
            }
            else
            {
                world.localReflection = rp101;
                world.corridorReflection = rpHall;
            }

            // --- Hero Cycles-Baked 3-Blade Enamel Ceiling Fans (centered in structural bays, 1.5m+ clear of T8 tubes & curtain tracks!) ---
            Fan(new Vector3(7.70f, 3.58f, 4.95f), "CTCC_LOC02_CeilingFan");
            Fan(new Vector3(11.65f, 3.58f, 5.12f), "CTCC_LOC02_CeilingFan");
            Fan(new Vector3(4.30f, 3.58f, -3.94f), "CTCC_LOC02_CeilingFan");

            // --- Weather & Atmosphere: Dense Multi-Tier Monsoon Rain, Ground Splash Mist, Dust Motes & Volumetric Cones ---
            Rain("Light court rain", new Vector3(9.72f, 4.1f, 9.2f), new Vector3(9.2f, .18f, 2.2f), 460,
                multiScene ? zones["LOC03"].real : real);
            Rain("Exterior rain", new Vector3(4f, 4.7f, -16.2f), new Vector3(16.5f, .24f, 13.5f), 690, real);
            Rain("Canopy eave runoff", new Vector3(5.94f, 2.73f, -11.06f), new Vector3(.66f, .025f, .060f), 36, real, runoff: true);
            Rain("Canopy front drip curtain", new Vector3(4.00f, 2.74f, -11.06f), new Vector3(3.8f, .025f, .060f), 42, real, runoff: true);
            Rain("Ward 101 eave runoff", new Vector3(10.56f, 2.92f, 8.19f), new Vector3(.50f, .03f, .060f), 26,
                multiScene ? zones["LOC03"].real : real, runoff: true);
            RainSplashes("Exterior rain splashes", new Vector3(4.0f, 0.05f, -16.8f), new Vector3(14.5f, 0.04f, 11.4f), 115, real);
            RainSplashes("Light court rain splashes", new Vector3(9.8f, -0.02f, 10.2f), new Vector3(7.6f, 0.04f, 3.4f), 54,
                multiScene ? zones["LOC03"].real : real);
            if (multiScene) AddCh01Puddles();
            DustMotes("Room 101 floating dust motes R", new Vector3(9.35f, 1.65f, 5.85f), new Vector3(5.6f, 2.1f, 3.4f), real,
                new Color(0.70f, 0.84f, 0.88f, 0.24f), maxParticles: 115, rate: 17f);
            DustMotes("Corridor floating dust motes B", new Vector3(4.00f, 2.15f, 7.60f), new Vector3(2.4f, 2.2f, 10.5f), report,
                new Color(0.78f, 0.90f, 0.80f, 0.19f), maxParticles: 65, rate: 10f);
            DustMotes("Corridor floating dust motes R", new Vector3(4.00f, 2.00f, 7.60f), new Vector3(2.4f, 2.0f, 10.5f), real,
                new Color(0.62f, 0.78f, 0.86f, 0.19f), maxParticles: 60, rate: 9f);
            DustMotes("Reception floating dust motes B", new Vector3(4.10f, 2.05f, -3.80f), new Vector3(5.4f, 2.0f, 4.4f), report,
                new Color(0.84f, 0.90f, 0.82f, 0.17f), maxParticles: 48, rate: 7.5f);
            CourtyardMist(new Vector3(4.0f, 0.72f, -15.6f), new Vector3(14.5f, 0.85f, 12.6f), real);

            // Volumetric light cones under corridor fluorescent tubes, crimson ER lightbox, canopy & gate lanterns (ALL smooth _CTCC_ROUND_BEAM!)
            VolumetricCone("Corridor tube cone S B", new Vector3(4.00f, 3.54f, 4.75f), new Vector3(4.00f, 0.85f, 4.75f), 0.36f, 1.18f, "BeamFluorescent", report, "CH01_HallBeamS");
            VolumetricCone("Corridor tube cone N B", new Vector3(4.00f, 3.54f, 10.60f), new Vector3(4.00f, 0.85f, 10.60f), 0.36f, 1.18f, "BeamFluorescent", report, "CH01_HallBeamN");
            VolumetricCone("Hall crimson ER cone R", new Vector3(4.00f, 2.86f, 15.65f), new Vector3(4.00f, 0.25f, 14.30f), 0.42f, 1.65f, "BeamCrimson", real, "CH01_HallCrimsonCone");
            VolumetricCone("Staff crimson ER cone R", new Vector3(0.05f, 2.86f, 15.65f), new Vector3(0.05f, 0.25f, 14.35f), 0.36f, 1.35f, "BeamCrimson", real, "CH01_StaffCrimsonCone");
            VolumetricCone("Canopy sodium cone", new Vector3(4.00f, 2.66f, -8.65f), new Vector3(4.00f, 0.10f, -9.20f), 0.34f, 1.95f, "BeamWarm", permanent, "CH01_CanopyBeam");
            VolumetricCone("Gate lantern cone W", new Vector3(2.56f, 3.68f, -20.22f), new Vector3(2.56f, 0.35f, -20.55f), 0.18f, 1.35f, "BeamWarm", real, "CH01_GateLanternConeW");
            VolumetricCone("Gate lantern cone E", new Vector3(5.44f, 3.68f, -20.22f), new Vector3(5.44f, 0.35f, -20.55f), 0.18f, 1.35f, "BeamWarm", real, "CH01_GateLanternConeE");
            VolumetricCone("Reception desk lamp cone", new Vector3(1.56f, 1.49f, -3.94f), new Vector3(1.56f, 1.12f, -3.45f), 0.10f, 0.56f, "BeamWarm", permanent, "CH01_DeskLampCone");

            // --- Filmic ACES Horror URP Post-Processing Profiles (Calibrated AAA Chiaroscuro R 2012 vs Clinical B 2005!) ---
            world.realGrade = Grade("2012", exposure: .28f, saturation: -13f, contrast: 14f,
                filter: new Color(.945f, .974f, 1f), vignette: .26f, grain: .13f, ca: .018f,
                shadowTone: new Color(.34f, .43f, .49f), highlightTone: new Color(.70f, .60f, .50f),
                bloomStrength: .30f, wbTemp: -7f, wbTint: 2f,
                smhShadow: new Vector4(0.85f, 0.94f, 1.05f, -0.05f),
                smhMid: new Vector4(0.97f, 1.00f, 0.99f, 0.0f),
                smhHigh: new Vector4(1.07f, 1.01f, 0.93f, 0.02f),
                flareStrength: 0.058f);
            world.reportGrade = Grade("2005", exposure: .18f, saturation: -6f, contrast: 9f,
                filter: new Color(.985f, 1f, .968f), vignette: .14f, grain: .055f, ca: .010f,
                shadowTone: new Color(.44f, .51f, .49f), highlightTone: new Color(.58f, .56f, .51f),
                bloomStrength: .18f, wbTemp: 2f, wbTint: -1f,
                smhShadow: new Vector4(0.95f, 1.02f, 1.00f, -0.01f),
                smhMid: new Vector4(1.00f, 1.01f, 0.99f, 0.0f),
                smhHigh: new Vector4(1.02f, 1.01f, 0.97f, 0.01f),
                flareStrength: 0.028f);

            var motion = Group("Ceiling fans and fabric", permanent).gameObject.AddComponent<EnvironmentMotion>();
            motion.blades = movingFans.ToArray();
            motion.tubes = livingTubes.ToArray();
            motion.curtains = movingCloth.ToArray();
            motion.moonlight = moon;
            world.motion = motion;
            world.atmosphere = BuildAudio();
            motion.stormAudio = world.atmosphere;
        }

        /// <summary>
        /// M2 Measured Indirect GI System: places a dense 3-tier LightProbeGroup spanning LOC01–LOC04,
        /// runs Unity 6.3 Progressive CPU Lightmapper for BOTH R (2012) and B (2005) lighting scenarios,
        /// and stores reusable LightProbes_R.asset & LightProbes_B.asset for atomic <0.05ms R<->B GI swaps!
        /// </summary>
        private void BakeDualLightProbes()
        {
            SceneManager.SetActiveScene(bootstrapScene);
            var probeHost = Group("Dual-Scenario GI LightProbes", permanent).gameObject;
            var group = probeHost.AddComponent<LightProbeGroup>();
            var pts = new List<Vector3>();

            void AddGrid(float x0, float x1, int nx, float z0, float z1, int nz, float[] ys)
            {
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        float x = nx == 1 ? (x0 + x1) * 0.5f : Mathf.Lerp(x0, x1, ix / (float)(nx - 1));
                        float z = nz == 1 ? (z0 + z1) * 0.5f : Mathf.Lerp(z0, z1, iz / (float)(nz - 1));
                        foreach (float y in ys) pts.Add(new Vector3(x, y, z));
                    }
            }

            float[] interiorHeights = { 0.55f, 1.58f, 2.75f };
            float[] exteriorHeights = { 0.65f, 1.85f, 3.20f };
            // LOC01 Courtyard & Gate approach
            AddGrid(1.0f, 7.0f, 3, -22.0f, -9.0f, 5, exteriorHeights);
            // LOC02 Reception Lobby & Desk (around Lan!)
            AddGrid(0.2f, 7.8f, 4, -7.2f, -0.8f, 3, interiorHeights);
            AddGrid(10.35f, 16.50f, 3, -6.65f, -.70f, 3, interiorHeights);
            // Four levels of falloff across the glass and the chair, shared between the R/B bakes.
            AddGrid(.32f, 2.28f, 3, -3.94f, -2.66f, 3, new[] { 1.20f, 1.94f });
            AddGrid(2.05f, 5.98f, 3, -11.05f, -10.44f, 2, new[] { .44f, 1.42f });
            // LOC03 Main Corridor + Staff Corridor (dense 3-tier Dual GI sampling across HALL & STAFF + DOOR-STAFF cross-passage!)
            AddGrid(3.0f, 5.0f, 2, 0.8f, 15.2f, 7, interiorHeights);
            AddGrid(-0.55f, 0.72f, 2, 0.9f, 15.1f, 6, interiorHeights);
            pts.Add(new Vector3(1.80f, 1.35f, 7.50f));
            pts.Add(new Vector3(1.80f, 2.10f, 7.50f));
            // LOC03 Room 101 + Store Room (Kho giường)
            AddGrid(6.2f, 13.2f, 5, 2.5f, 7.5f, 4, interiorHeights);
            AddGrid(14.3f, 16.6f, 2, 2.5f, 5.0f, 2, new[] { 0.75f, 1.85f });
            // LOC04 Emergency Bay
            AddGrid(0.2f, 8.2f, 4, 16.8f, 21.4f, 3, interiorHeights);
            // LOC05–08 Upper Floors (Khu B +4m, Archive & Director +8m) + B1 Technical / Morgue / E05b Gallery (-3.4m)
            AddGrid(-2.6f, 6.4f, 4, 32.5f, 45.5f, 4, new[] { 4.6f, 5.8f, 6.9f });
            AddGrid(-2.6f, 7.2f, 4, 30.0f, 38.0f, 3, new[] { 8.6f, 9.8f, 10.8f });
            AddGrid(0.0f, 14.0f, 4, 32.0f, 45.0f, 3, new[] { -2.8f, -1.6f });
            AddGrid(12.5f, 36.2f, 5, 42.0f, 50.8f, 2, new[] { -2.8f, -1.6f });
            // Inner Light Court (Sân sáng) & Front Campus Approach for accurate exterior GI bounce
            AddGrid(6.5f, 13.5f, 2, 9.0f, 13.2f, 2, exteriorHeights);
            AddGrid(-18.0f, 24.0f, 4, -24.0f, -12.0f, 2, new[] { 1.2f, 4.8f });
            // Campus V2.0 Dual-GI expansion: LOC12 Wing C, S1/S3 Stairwells, K-B, K-C, K-D, K-E & K-F interiors!
            AddGrid(16.0f, 32.5f, 4, 37.0f, 47.0f, 2, new[] { -2.7f, -1.5f });
            AddGrid(-12.5f, -11.5f, 1, -2.0f, 36.0f, 5, new[] { 4.8f, 6.2f });
            AddGrid(-35.0f, -25.0f, 2, -4.0f, 24.0f, 4, new[] { 1.5f, 5.5f });
            AddGrid(21.0f, 40.0f, 3, 16.0f, 30.0f, 2, new[] { 1.6f });
            AddGrid(25.0f, 45.0f, 3, 49.0f, 65.0f, 2, new[] { 1.6f, 5.6f, 9.6f });
            AddGrid(-37.0f, -28.0f, 2, 44.0f, 60.0f, 2, new[] { 1.6f, 5.6f });
            AddGrid(-11.0f, 7.0f, 3, 62.0f, 70.0f, 2, new[] { 1.6f });
            // DEC-WORLD-11 Main Block K-A Complete 4-Level Clinical Unit Dual-GI LightProbes (1F West/North/East, 2F Wards/NS/Util, 3F KA-301..303)
            AddGrid(-13.8f, -2.5f, 4, -6.5f, 14.5f, 4, new[] { 1.55f });
            AddGrid(-6.5f, 16.5f, 4, 16.0f, 46.0f, 5, new[] { 1.55f });
            AddGrid(-9.5f, 16.5f, 5, -6.0f, 38.0f, 6, new[] { 5.55f });
            AddGrid(-13.5f, 16.5f, 5, -6.0f, 28.0f, 5, new[] { 9.55f });

            group.probePositions = pts.ToArray();

            const string lsPath = Root + "/Generated/CTCC_ProbeGI.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (settings == null)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, lsPath);
            }
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.directSampleCount = 16;
            settings.indirectSampleCount = 48;
            settings.environmentSampleCount = 24;
            settings.maxBounces = 2;
            settings.lightmapResolution = 2f; // Low lightmap res since all dynamic R/B surfaces use ReceiveGI.LightProbes!
            settings.ao = true;
            settings.aoMaxDistance = 0.85f;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;

            // Collect all scene lights and temporarily set Mixed so Progressive CPU bounces their energy into LightProbes!
            var allLights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var originalBakeTypes = new Dictionary<Light, LightmapBakeType>(allLights.Length);
            foreach (var l in allLights)
            {
                originalBakeTypes[l] = l.lightmapBakeType;
                l.lightmapBakeType = LightmapBakeType.Mixed;
            }

            try
            {
                // 1) Bake Scenario R (2012)
                world.Present(false, 0, false, false, false, false);
                var t0 = EditorApplication.timeSinceStartup;
                bool okR = Lightmapping.Bake();
                double secR = EditorApplication.timeSinceStartup - t0;
                world.realLightProbes = SaveBakedProbesAsset(Root + "/Generated/LightProbes_R.asset");
                Lightmapping.ClearLightingDataAsset();
                Lightmapping.Clear();
                EditorUtility.UnloadUnusedAssetsImmediate();
                GC.Collect();

                // 2) Bake Scenario B (2005)
                world.Present(true, 0, true, true, false, false);
                var t1 = EditorApplication.timeSinceStartup;
                bool okB = Lightmapping.Bake();
                double secB = EditorApplication.timeSinceStartup - t1;
                world.reportLightProbes = SaveBakedProbesAsset(Root + "/Generated/LightProbes_B.asset");
                Lightmapping.ClearLightingDataAsset();
                Lightmapping.Clear();
                EditorUtility.UnloadUnusedAssetsImmediate();
                GC.Collect();

                int countR = world.realLightProbes != null ? world.realLightProbes.count : 0;
                int countB = world.reportLightProbes != null ? world.reportLightProbes.count : 0;
                Debug.Log($"CTCC_GI_PROBES_BAKE okR={okR} ({secR:F1}s, {countR} probes) okB={okB} ({secB:F1}s, {countB} probes)");
            }
            finally
            {
                foreach (var kv in originalBakeTypes)
                    if (kv.Key != null) kv.Key.lightmapBakeType = kv.Value;
                world.Present(false, 0, false, false, false, false);
                if (world.realLightProbes != null)
                    LightmapSettings.lightProbes = world.realLightProbes;
            }
        }

        private static LightProbes SaveBakedProbesAsset(string assetPath)
        {
            if (LightmapSettings.lightProbes == null || LightmapSettings.lightProbes.count == 0)
                return null;
            if (AssetDatabase.LoadAssetAtPath<LightProbes>(assetPath) != null)
                AssetDatabase.DeleteAsset(assetPath);
            var copy = UnityEngine.Object.Instantiate(LightmapSettings.lightProbes);
            copy.name = Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(copy, assetPath);
            EditorUtility.SetDirty(copy);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<LightProbes>(assetPath);
        }

        private void ConfigureUrpPipeline()
        {
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset") is { } pipeline)
            {
                pipeline.renderScale = 1.0f;
                pipeline.shadowDistance = 20f;
                pipeline.shadowCascadeCount = 1;
                pipeline.useSRPBatcher = true;
                pipeline.supportsCameraDepthTexture = true;
                pipeline.supportsCameraOpaqueTexture = false;

                var pipeSo = new SerializedObject(pipeline);
                var mainRes = pipeSo.FindProperty("m_MainLightShadowmapResolution");
                if (mainRes != null) mainRes.intValue = 1024;
                var addAtlas = pipeSo.FindProperty("m_AdditionalLightsShadowmapResolution");
                if (addAtlas != null) addAtlas.intValue = 1024;
                var addPerObj = pipeSo.FindProperty("m_AdditionalLightsPerObjectLimit");
                if (addPerObj != null) addPerObj.intValue = 4;
                var softQuality = pipeSo.FindProperty("m_SoftShadowQuality");
                if (softQuality != null) softQuality.intValue = 0;
                var cookieRes = pipeSo.FindProperty("m_AdditionalLightsCookieResolution");
                if (cookieRes != null) cookieRes.intValue = 512;
                var gpuOcc = pipeSo.FindProperty("m_GPUResidentDrawerEnableOcclusionCullingInCameras");
                if (gpuOcc != null) gpuOcc.boolValue = false;
                var smallMesh = pipeSo.FindProperty("m_SmallMeshScreenPercentage");
                if (smallMesh != null) smallMesh.floatValue = 0.35f;
                pipeSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
            }

            // Tune Low-tier RP asset cleanly below Medium (fixes legacy PC_Low having heavier 8 lights/obj & 2048px shadows!)
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_Low_RPAsset.asset") is { } lowPipe)
            {
                lowPipe.renderScale = 0.85f;
                lowPipe.shadowDistance = 14f;
                lowPipe.shadowCascadeCount = 1;
                lowPipe.useSRPBatcher = true;
                lowPipe.supportsCameraDepthTexture = true;
                lowPipe.supportsCameraOpaqueTexture = false;
                var lSo = new SerializedObject(lowPipe);
                var lMain = lSo.FindProperty("m_MainLightShadowmapResolution");
                if (lMain != null) lMain.intValue = 512;
                var lAdd = lSo.FindProperty("m_AdditionalLightsShadowmapResolution");
                if (lAdd != null) lAdd.intValue = 512;
                var lPerObj = lSo.FindProperty("m_AdditionalLightsPerObjectLimit");
                if (lPerObj != null) lPerObj.intValue = 2;
                var lSoft = lSo.FindProperty("m_SoftShadowQuality");
                if (lSoft != null) lSoft.intValue = 0;
                var lCookie = lSo.FindProperty("m_AdditionalLightsCookieResolution");
                if (lCookie != null) lCookie.intValue = 256;
                lSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(lowPipe);
            }

            // Upgrade High-tier RP asset to HDR 32-bit LUT Color Grading & 1024px Light Cookies (never downgrades High!)
            if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_High_RPAsset.asset") is { } highPipe)
            {
                highPipe.supportsCameraDepthTexture = true;
                var hSo = new SerializedObject(highPipe);
                var cgMode = hSo.FindProperty("m_ColorGradingMode");
                if (cgMode != null) cgMode.intValue = 1; // HighDynamicRange
                var lutSz = hSo.FindProperty("m_ColorGradingLutSize");
                if (lutSz != null) lutSz.intValue = 32;
                var supCookie = hSo.FindProperty("m_SupportsLightCookies");
                if (supCookie != null) supCookie.boolValue = true;
                var hCookieRes = hSo.FindProperty("m_AdditionalLightsCookieResolution");
                if (hCookieRes != null) hCookieRes.intValue = 1024;
                hSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(highPipe);
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (rendererData != null)
            {
                bool hasDecal = false;
                foreach (var feat in rendererData.rendererFeatures)
                {
                    if (feat == null) continue;
                    if (feat is ScreenSpaceAmbientOcclusion ssao)
                    {
                        var so = new SerializedObject(ssao);
                        var s = so.FindProperty("m_Settings");
                        if (s != null)
                        {
                            s.FindPropertyRelative("Intensity").floatValue = 0.44f;
                            s.FindPropertyRelative("Radius").floatValue = 0.45f;
                            s.FindPropertyRelative("DirectLightingStrength").floatValue = 0.25f;
                            s.FindPropertyRelative("Source").enumValueIndex = 0; // Depth (avoids extra DepthNormals prepass)
                            s.FindPropertyRelative("Samples").enumValueIndex = 2; // Low (4 samples, half-res)
                            s.FindPropertyRelative("NormalSamples").enumValueIndex = 1; // Medium
                            s.FindPropertyRelative("BlurQuality").enumValueIndex = 0; // Bilateral (eliminates corner speckle noise!)
                            s.FindPropertyRelative("Downsample").boolValue = true;
                            s.FindPropertyRelative("AfterOpaque").boolValue = true;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(ssao);
                        }
                    }
                    else if (feat.GetType().Name == "DecalRendererFeature")
                    {
                        hasDecal = true;
                        var dso = new SerializedObject(feat);
                        var tech = dso.FindProperty("m_Settings.technique");
                        if (tech != null) tech.enumValueIndex = 2; // ScreenSpace (eliminates full-scene DepthNormals prepass & DBuffer MRTs on Medium!)
                        var maxDist = dso.FindProperty("m_Settings.maxDrawDistance");
                        if (maxDist != null) maxDist.floatValue = 24f;
                        var dbuf = dso.FindProperty("m_Settings.dBufferSettings.surfaceData");
                        if (dbuf != null) dbuf.enumValueIndex = 1;
                        dso.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(feat);
                    }
                }

                if (!hasDecal)
                {
                    var decalFeat = ScriptableObject.CreateInstance<DecalRendererFeature>();
                    decalFeat.name = "DecalRendererFeature";
                    var dso = new SerializedObject(decalFeat);
                    var ds = dso.FindProperty("m_Settings");
                    if (ds != null)
                    {
                        var tech = ds.FindPropertyRelative("technique");
                        if (tech != null) tech.enumValueIndex = 1;
                        var maxDist = ds.FindPropertyRelative("maxDrawDistance");
                        if (maxDist != null) maxDist.floatValue = 35f;
                        var dbuf = ds.FindPropertyRelative("dBufferSettings");
                        if (dbuf != null)
                        {
                            var surf = dbuf.FindPropertyRelative("surfaceData");
                            if (surf != null) surf.enumValueIndex = 1;
                        }
                        dso.ApplyModifiedPropertiesWithoutUndo();
                    }
                    AssetDatabase.AddObjectToAsset(decalFeat, rendererData);
                    var rso = new SerializedObject(rendererData);
                    var listProp = rso.FindProperty("m_RendererFeatures");
                    int idx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(idx);
                    listProp.GetArrayElementAtIndex(idx).objectReferenceValue = decalFeat;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                    rendererData.SetDirty();
                    EditorUtility.SetDirty(rendererData);
                }
                EnsureAtmosphereFeature(rendererData);
            }

            var highRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_High_Renderer.asset");
            if (highRenderer != null)
                EnsureAtmosphereFeature(highRenderer);

            AssetDatabase.SaveAssets();
        }

        private static void EnsureAtmosphereFeature(UniversalRendererData rendererData)
        {
            var shader = Shader.Find("CTCC/AtmosphericHeightFog");
            CtccAtmosphereRendererFeature existing = null;
            foreach (var feat in rendererData.rendererFeatures)
            {
                if (feat is CtccAtmosphereRendererFeature atmos)
                {
                    existing = atmos;
                    break;
                }
            }
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<CtccAtmosphereRendererFeature>();
                existing.name = "CtccAtmosphereRendererFeature";
                AssetDatabase.AddObjectToAsset(existing, rendererData);
                var rso = new SerializedObject(rendererData);
                var listProp = rso.FindProperty("m_RendererFeatures");
                int idx = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(idx);
                listProp.GetArrayElementAtIndex(idx).objectReferenceValue = existing;
                rso.ApplyModifiedPropertiesWithoutUndo();
            }
            existing.atmosphereShader = shader;
            existing.fogDensityR = 0.0155f;
            existing.fogDensityB = 0.0075f;
            existing.heightFalloff = 0.52f;
            existing.indoorFogStrength = 0.17f;
            existing.haloStrength = 0.92f;
            existing.contactShadowStrength = 0.48f;
            existing.SetActive(true);
            EditorUtility.SetDirty(existing);
            rendererData.SetDirty();
            EditorUtility.SetDirty(rendererData);
        }

        private ReflectionProbe CreateReflectionProbe(string name, Vector3 pos, Vector3 size, Transform parent = null)
        {
            var probe = Group(name, ResolveParent(parent, pos), pos).gameObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.resolution = 128;
            probe.boxProjection = true;
            probe.size = size;
            probe.intensity = 0.85f;
            probe.shadowDistance = 0f;
            probe.farClipPlane = pos.z < -8.0f ? 42f : 18f;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.08f, 0.12f, 0.14f);
            return probe;
        }

        private Light Lamp(string label, LightType type, Vector3 p, float intensity, float range, Color color,
            Transform parent, bool shadow = false)
        {
            var l = Group(label, ResolveParent(parent, p), p).gameObject.AddComponent<Light>();
            l.type = type;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            if (shadow)
            {
                l.shadowStrength = 0.82f;
                l.shadowBias = 0.03f;
                l.shadowNormalBias = 0.25f;
            }
            return l;
        }

        private Light Tube(Vector3 p, float yaw, Color clean, float intensity, bool castShadow = false, float range = 7.8f)
        {
            var lit = Lamp("Mains tube pool", castShadow ? LightType.Spot : LightType.Point,
                p + Vector3.down * 0.14f, castShadow ? intensity * 2.2f : intensity, range, clean, report, shadow: castShadow);
            if (castShadow)
            {
                lit.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                lit.spotAngle = 128f;
                lit.innerSpotAngle = 72f;
                lit.shadowStrength = 0.72f;
            }
            if (multiScene) ZoneAt(p).tubes.Add(lit);
            else livingTubes.Add(lit);
            if (!art) return lit;
            var fixture = PlaceBlenderModel("CTCC_ENV_FluorescentFixture", permanent, p, yaw, pairRB: true);
            staticArchitecture.Add(fixture);
            return lit;
        }

        private void Fan(Vector3 p, string modelName = "CTCC_ENV_CeilingFan")
        {
            var fan = PlaceBlenderModel(modelName, permanent, p, 0f, pairRB: true);
            var rotor = FindDescendant(fan.transform, "FanRotor");
            if (rotor != null)
            {
                if (multiScene) ZoneAt(p).fans.Add(rotor);
                else movingFans.Add(rotor);
            }
        }

        private Volume Grade(string key, float exposure, float saturation, float contrast, Color filter,
            float vignette, float grain, float ca, Color shadowTone, Color highlightTone, float bloomStrength,
            float wbTemp = 0f, float wbTint = 0f, Vector4? smhShadow = null, Vector4? smhMid = null, Vector4? smhHigh = null,
            float flareStrength = 0.04f)
        {
            string path = Root + "/Generated/" + key + "-grade.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            T Part<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var component)) return component;
                component = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            var tone = Part<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);

            var color = Part<ColorAdjustments>();
            color.postExposure.Override(exposure);
            color.contrast.Override(contrast);
            color.saturation.Override(saturation);
            color.colorFilter.Override(filter);

            var wb = Part<WhiteBalance>();
            wb.temperature.Override(wbTemp);
            wb.tint.Override(wbTint);

            var smh = Part<ShadowsMidtonesHighlights>();
            smh.shadows.Override(smhShadow ?? new Vector4(1f, 1f, 1f, 0f));
            smh.midtones.Override(smhMid ?? new Vector4(1f, 1f, 1f, 0f));
            smh.highlights.Override(smhHigh ?? new Vector4(1f, 1f, 1f, 0f));
            smh.shadowsStart.Override(0f);
            smh.shadowsEnd.Override(0.32f);
            smh.highlightsStart.Override(0.58f);
            smh.highlightsEnd.Override(1.0f);

            var split = Part<SplitToning>();
            split.shadows.Override(shadowTone);
            split.highlights.Override(highlightTone);
            split.balance.Override(-18f);

            var bloom = Part<Bloom>();
            bloom.intensity.Override(bloomStrength);
            bloom.threshold.Override(1.08f);
            bloom.scatter.Override(0.68f);
            bloom.clamp.Override(4.5f);
            bloom.highQualityFiltering.Override(true);

            var flare = Part<ScreenSpaceLensFlare>();
            flare.active = true;
            flare.intensity.Override(flareStrength);
            flare.tintColor.Override(new Color(0.88f, 0.94f, 1.0f));
            flare.bloomMip.Override(1);
            flare.firstFlareIntensity.Override(0.35f);
            flare.secondaryFlareIntensity.Override(0.20f);
            flare.warpedFlareIntensity.Override(0.18f);
            flare.streaksIntensity.Override(0.14f);
            flare.streaksLength.Override(0.36f);
            flare.streaksOrientation.Override(0f);
            flare.streaksThreshold.Override(1.42f);

            var vig = Part<Vignette>();
            vig.intensity.Override(vignette);
            vig.smoothness.Override(0.46f);
            vig.color.Override(new Color(0.015f, 0.032f, 0.038f));

            var fg = Part<FilmGrain>();
            fg.type.Override(FilmGrainLookup.Thin1);
            fg.intensity.Override(grain);
            fg.response.Override(0.75f);

            var chrom = Part<ChromaticAberration>();
            chrom.intensity.Override(ca);

            var lens = Part<LensDistortion>();
            lens.intensity.Override(0f);

            var dof = Part<DepthOfField>();
            dof.active = false;
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(0.42f);
            dof.focalLength.Override(55f);
            dof.aperture.Override(4.2f);

            foreach (var comp in profile.components) EditorUtility.SetDirty(comp);
            EditorUtility.SetDirty(profile);
            var v = Group("Color grade · " + key, permanent).gameObject.AddComponent<Volume>();
            v.isGlobal = true;
            v.sharedProfile = profile;
            return v;
        }

        private void LightShaft(Vector3 source, Vector3 end, float width, float height, Transform parent)
        {
            var node = Group("Soft window scatter", ResolveParent(parent, source));
            Vector3 left = Vector3.right * (width * 0.5f), up = Vector3.up * (height * 0.5f);
            var mesh = new Mesh { name = "Authored window shaft" };
            mesh.vertices = new[]
            {
                source - left, source + left, end + left * 2.1f, end - left * 2.1f,
                source - up * 0.9f, source + up * 0.9f, end + up * 1.35f, end - up * 0.52f
            };
            mesh.uv = new[]
            {
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1)
            };
            mesh.triangles = new[] { 0, 1, 2, 2, 3, 0, 4, 5, 6, 6, 7, 4 };
            mesh.RecalculateBounds();
            StoreMesh(mesh);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Mat("Beam");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void VolumetricCone(string name, Vector3 top, Vector3 bottom, float topRadius, float bottomRadius, string matKey, Transform parent, string roundMatName = null)
        {
            var node = Group(name, ResolveParent(parent, top));
            const int segs = 16;
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6]; // Single-sided outward open frustum (half the overdraw, zero hard back-face double-blend!)
            int ti = 0;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float u = i / (float)segs;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts[i * 2] = top + dir * topRadius;
                verts[i * 2 + 1] = bottom + dir * bottomRadius;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                    // Unity left-handed clockwise outward front-face winding (works with _Cull = Back!)
                    tris[ti++] = a0; tris[ti++] = a1; tris[ti++] = b0;
                    tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = b1;
                }
            }
            var mesh = new Mesh { name = name, vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            StoreMesh(mesh);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            Material mat = Mat(matKey);
            if (!string.IsNullOrEmpty(roundMatName))
            {
                mat = RebirthMaterial(roundMatName, mat);
                mat.SetVector("_ConeTop", new Vector4(top.x, top.y, top.z, 0f));
                mat.SetVector("_ConeBottom", new Vector4(bottom.x, bottom.y, bottom.z, 0f));
                mat.SetFloat("_Cull", (float)CullMode.Back);
                mat.EnableKeyword("_CTCC_ROUND_BEAM");
                EditorUtility.SetDirty(mat);
            }
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void DustMotes(string name, Vector3 center, Vector3 boxSize, Transform layerRoot, Color tint, int maxParticles = 85, float rate = 12f)
        {
            var p = Group(name, ResolveParent(layerRoot, center), center).gameObject.AddComponent<ParticleSystem>();
            var main = p.main;
            main.loop = true;
            main.startLifetime = 6.5f;
            main.startSpeed = 0.024f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.011f);
            main.startColor = tint;
            main.maxParticles = maxParticles;
            main.prewarm = true;
            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var emission = p.emission;
            emission.rateOverTime = rate;
            var vel = p.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.032f, 0.032f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.018f, 0.016f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.032f, 0.032f);

            const string path = Root + "/Generated/Materials/DustMote.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", Tex("SoftParticle"));
            Transparent(mat, new Color(0.84f, 0.92f, 0.94f, 0.24f));
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            if (multiScene) ZoneAt(center).atmosphericParticles.Add(p);
            else atmosphericParticles.Add(p);
        }

        private void CourtyardMist(Vector3 center, Vector3 boxSize, Transform layerRoot)
        {
            var p = Group("LOC01 exterior courtyard mist", ResolveParent(layerRoot, center), center).gameObject.AddComponent<ParticleSystem>();
            var main = p.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 15f);
            main.startSpeed = 0.06f;
            main.startSize = new ParticleSystem.MinMaxCurve(2.8f, 4.8f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.62f, 0.78f, 0.86f, 0.24f);
            main.maxParticles = 48;
            main.prewarm = true;
            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var emission = p.emission;
            emission.rateOverTime = 4.6f;
            var vel = p.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.10f, 0.22f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.02f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var colLife = p.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.88f, 0.28f), new GradientAlphaKey(0.82f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(grad);

            const string path = Root + "/Generated/Materials/CourtyardMist.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", Tex("CourtyardMistTex"));
            Transparent(mat, new Color(0.72f, 0.84f, 0.90f, 0.28f));
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            if (multiScene) ZoneAt(center).atmosphericParticles.Add(p);
            else atmosphericParticles.Add(p);
        }

        private void Rain(string name, Vector3 position, Vector3 footprint, float rate, Transform parent, bool runoff = false)
        {
            var p = Group(name, ResolveParent(parent, position), position).gameObject.AddComponent<ParticleSystem>();
            var main = p.main;
            main.loop = true;
            main.startLifetime = runoff ? new ParticleSystem.MinMaxCurve(.44f, .60f) : new ParticleSystem.MinMaxCurve(.46f, .64f);
            main.startSpeed = 0f;
            // Razor-fine feathered monsoon needles instead of thick rectangular sticks!
            main.startSize = runoff ? new ParticleSystem.MinMaxCurve(.0055f, .010f) : new ParticleSystem.MinMaxCurve(.0024f, .0054f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.56f, .68f, .78f, .16f),
                new Color(.82f, .90f, .96f, runoff ? .46f : .38f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = runoff ? 48 : 640;
            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = footprint;
            var emission = p.emission;
            emission.rateOverTime = rate;
            var velocity = p.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = runoff ? new ParticleSystem.MinMaxCurve(-.10f, .14f) : new ParticleSystem.MinMaxCurve(1.18f, 2.05f);
            velocity.y = runoff ? new ParticleSystem.MinMaxCurve(-5.2f, -4.65f) : new ParticleSystem.MinMaxCurve(-10.8f, -8.2f);
            velocity.z = runoff ? new ParticleSystem.MinMaxCurve(-.08f, .08f) : new ParticleSystem.MinMaxCurve(-.68f, -.18f);
            const string path = Root + "/Generated/Materials/WeatherRain.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // Feathered soft particle map gives tapered luminous monsoon threads catching sodium & moonlight!
            mat.SetTexture("_BaseMap", Tex("SoftParticle"));
            Transparent(mat, new Color(.84f, .91f, .96f, .58f));
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = runoff ? 2.2f : 3.2f;
            renderer.velocityScale = runoff ? .022f : .042f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var particles = multiScene ? ZoneForTransform(p.transform).atmosphericParticles : atmosphericParticles;
            particles.Add(p);
        }

        private void RainSplashes(string name, Vector3 center, Vector3 boxSize, float rate, Transform parent)
        {
            var p = Group(name, ResolveParent(parent, center), center).gameObject.AddComponent<ParticleSystem>();
            var main = p.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.14f, 0.32f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.76f, 0.84f, 0.26f),
                new Color(0.84f, 0.90f, 0.94f, 0.42f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            main.prewarm = true;

            var shape = p.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;
            var emission = p.emission;
            emission.rateOverTime = rate;
            var vel = p.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.16f);
            vel.y = new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var sizeLife = p.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.42f), new Keyframe(0.55f, 1.0f), new Keyframe(1f, 1.25f)));
            var colLife = p.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.18f), new GradientAlphaKey(0f, 1f) });
            colLife.color = new ParticleSystem.MinMaxGradient(grad);

            const string path = Root + "/Generated/Materials/WeatherRainSplash.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", Tex("RainSplashParticle"));
            Transparent(mat, new Color(0.80f, 0.88f, 0.94f, 0.56f));
            var renderer = p.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var particles = multiScene ? ZoneForTransform(p.transform).atmosphericParticles : atmosphericParticles;
            particles.Add(p);
        }

        /// <summary>
        /// DEC-AUDIO-AAA-02: Official UnityEditor.AudioImporter optimization across all CTCC WAV assets.
        /// Never hand-edits .wav.meta YAML; preserves exact 48 kHz mono contract while choosing optimal
        /// LoadType + CompressionFormat per duration (zero decode latency on short transients, low RAM on long loops).
        /// </summary>
        private static void ConfigureAudioImporters()
        {
            string[] roots = { Root + "/Art/Audio", Root + "/Art/Resources/CTCC" };
            var guids = AssetDatabase.FindAssets("t:AudioClip", roots);
            var dirtyPaths = new List<string>();
            int checkedCount = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (AssetImporter.GetAtPath(assetPath) is not AudioImporter importer)
                        continue;
                    checkedCount++;

                    // Estimate clip duration directly from 48 kHz 16-bit mono WAV file size (96000 bytes/sec)
                    float estSeconds = 1.5f;
                    try
                    {
                        var fi = new FileInfo(assetPath);
                        if (fi.Exists && fi.Length > 44)
                            estSeconds = (fi.Length - 44f) / 96000f;
                    }
                    catch { /* fallback 1.5s */ }

                    AudioClipLoadType wantLoad;
                    AudioCompressionFormat wantFmt;
                    float wantQuality;
                    if (estSeconds < 0.55f)
                    {
                        wantLoad = AudioClipLoadType.DecompressOnLoad;
                        wantFmt = AudioCompressionFormat.PCM;
                        wantQuality = 1.0f;
                    }
                    else if (estSeconds < 10.0f)
                    {
                        wantLoad = AudioClipLoadType.DecompressOnLoad;
                        wantFmt = AudioCompressionFormat.Vorbis;
                        wantQuality = 0.85f;
                    }
                    else
                    {
                        wantLoad = AudioClipLoadType.CompressedInMemory;
                        wantFmt = AudioCompressionFormat.Vorbis;
                        wantQuality = 0.78f;
                    }

                    var cur = importer.defaultSampleSettings;
                    bool needsUpdate =
                        !importer.forceToMono ||
                        importer.loadInBackground ||
                        cur.loadType != wantLoad ||
                        cur.compressionFormat != wantFmt ||
                        cur.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate ||
                        (wantFmt == AudioCompressionFormat.Vorbis && Mathf.Abs(cur.quality - wantQuality) > 0.02f);

                    if (!needsUpdate) continue;

                    importer.forceToMono = true;
                    importer.loadInBackground = false;
                    var next = cur;
                    next.loadType = wantLoad;
                    next.compressionFormat = wantFmt;
                    next.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    if (wantFmt == AudioCompressionFormat.Vorbis)
                        next.quality = wantQuality;
                    importer.defaultSampleSettings = next;
                    dirtyPaths.Add(assetPath);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            foreach (string path in dirtyPaths)
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            Debug.Log($"CTCC_AUDIO_IMPORTERS checked={checkedCount} updated={dirtyPaths.Count}");
        }

        private EnvironmentalAudio BuildAudio()
        {
            const string audioPath = Root + "/Art/Audio/";
            AudioClip Clip(string id) => AssetDatabase.LoadAssetAtPath<AudioClip>(audioPath + id + ".wav");
            var root = Group("Spatial ambience and prop cues", permanent);
            var bus = root.gameObject.AddComponent<EnvironmentalAudio>();

            AudioSource Source(string name, Transform parent, Vector3 point, float max)
            {
                var item = Group(name, parent, point).gameObject.AddComponent<AudioSource>();
                item.playOnAwake = false;
                item.dopplerLevel = 0;
                item.minDistance = 1.5f;
                item.maxDistance = max;
                EnvironmentalAudio.ApplyNaturalRolloff(item);
                item.spatialBlend = 1.0f;
                return item;
            }
            var bootstrapLoops = new List<RoomLoop>();
            void AddLoop(string id, Vector3 point, float level, float max, bool b, bool occluded = false)
            {
                Transform loopParent = multiScene ? ZoneAt(point).permanent : root;
                var item = Source("Loop · " + id, loopParent, point, max);
                item.loop = true;
                item.clip = Clip(id);
                var rl = new RoomLoop { source = item, level = level, report = b, exteriorOccluded = occluded };
                if (multiScene)
                {
                    var zone = ZoneAt(point);
                    zone.loops.Add(rl);
                    if (zone.id == "LOC02" && id == "Fan") zone.region.receptionFan = item;
                }
                else bootstrapLoops.Add(rl);
            }

            // DEC-AUDIO-AAA-02: Calibrated headroom-rich spatial ambience levels (paired with -35..-38 LUFS beds + inverse-square rolloff + wall LPF)
            AddLoop("Rain", new Vector3(4, 1.2f, -12.2f), 0.46f, 22f, false, occluded: true);
            AddLoop("RainOnWindow", new Vector3(9.4f, 1.95f, 7.85f), 0.24f, 5.8f, false, occluded: true);
            AddLoop("RainOnWindow", new Vector3(5.6f, 1.85f, -7.85f), 0.20f, 6.0f, false, occluded: true);
            AddLoop("RainOnWindow", new Vector3(7.15f, 1.55f, -18.55f), 0.18f, 5.2f, false, occluded: true);
            AddLoop("Roof", new Vector3(9.4f, 2.3f, 8.85f), 0.42f, 13.5f, false, occluded: true);
            AddLoop("Roof", new Vector3(-16.0f, 3.2f, -10.0f), 0.30f, 24f, false, occluded: true);
            AddLoop("Rumble", new Vector3(5.52f, 2.2f, -10.0f), 0.36f, 22f, false, occluded: true);
            AddLoop("Drips", new Vector3(5.97f, .30f, -10.98f), 0.20f, 5.6f, false, occluded: false);
            AddLoop("Drips", new Vector3(10.42f, .37f, 8.46f), 0.34f, 6.8f, false, occluded: false);
            AddLoop("Drips", new Vector3(35.8f, -2.5f, 42.0f), 0.38f, 9.0f, false, occluded: false);
            AddLoop("Fan", new Vector3(1.36f, 2.85f, -3.77f), 0.32f, 10.5f, true, occluded: false);
            AddLoop("Fan", new Vector3(9.31f, 2.94f, 5.41f), 0.36f, 9.0f, true, occluded: false);
            AddLoop("Tube", new Vector3(4.07f, 3.31f, 4.75f), 0.26f, 8.5f, true, occluded: false);
            AddLoop("Tube", new Vector3(9.65f, 3.31f, 5.10f), 0.24f, 7.5f, true, occluded: false);
            AddLoop("EmergencyHum", new Vector3(4.0f, 2.50f, 19.2f), 0.28f, 9.0f, false, occluded: false);
            // Campus V2.0 — 8 Spatial Ambience Loops across B1, Upper Floors & 6-Block Courtyard
            AddLoop("B1_MechHum", new Vector3(7.5f, -2.0f, 38.0f), 0.34f, 14f, false, occluded: false);
            AddLoop("B1_MorgueCompressor", new Vector3(1.5f, -2.0f, 39.0f), 0.32f, 10f, false, occluded: false);
            AddLoop("B1_PipeDrip", new Vector3(24.0f, -2.0f, 50.0f), 0.34f, 14f, false, occluded: false);
            AddLoop("S1_BreezeWind", new Vector3(-12.3f, 5.5f, 16.0f), 0.32f, 18f, false, occluded: true);
            AddLoop("Archive_RoomTone", new Vector3(1.5f, 9.6f, 33.5f), 0.28f, 12f, false, occluded: false);
            AddLoop("Campus_WindTrees", new Vector3(-18.0f, 2.5f, -10.0f), 0.30f, 26f, false, occluded: true);
            AddLoop("Campus_DistantTraffic", new Vector3(4.0f, 2.5f, -33.0f), 0.26f, 28f, false, occluded: true);
            AddLoop("KF_BoilerHum_B", new Vector3(-8.0f, 2.0f, 66.0f), 0.30f, 18f, true, occluded: true);
            // DEC-WORLD-09 — 2 Surrounding Neighborhood 48 kHz Spatial Night Ambience Loops (R 2012 vs B 2005)
            AddLoop("Urban_DistantTownNight_R", new Vector3(4.0f, 3.0f, -44.0f), 0.26f, 40f, false, occluded: true);
            AddLoop("Urban_HospitalStreetNight_B", new Vector3(4.0f, 3.0f, -42.0f), 0.28f, 40f, true, occluded: true);

            bus.loops = bootstrapLoops.ToArray();
            bus.propCue = Source("Localized interaction cue", root, Vector3.zero, 16);
            bus.paper = Clip("Paper");
            bus.stamp = Clip("Stamp");
            bus.slippers = Clip("Slipper");
            bus.step = Clip("Step");
            bus.stepWet = Clip("StepWet");
            bus.stepCorridor = Clip("StepCorridor");
            bus.switchLayer = Clip("Switch");
            bus.switchToB = Clip("SwitchToB");
            bus.switchToR = Clip("SwitchToR");
            bus.doorCreak = Clip("DoorCreak");
            bus.doorLatch = Clip("DoorLatch");
            bus.curtainSlide = Clip("CurtainSlide");
            bus.cabinetRoll = Clip("CabinetRoll");

            // M2 Spatial SFX & Original 5-note Lan Motif
            bus.keyJingle = Clip("KeyJingle");
            bus.trolleyRoll = Clip("TrolleyRoll");
            bus.phoneBuzz = Clip("PhoneBuzz");
            bus.paStatic = Clip("PAStatic");
            bus.breakerCut = Clip("BreakerCut");
            bus.emergencyHum = Clip("EmergencyHum");
            bus.distantThunder = Clip("DistantThunder");
            bus.drawerSlide = Clip("DrawerSlide");
            bus.paperFlip = Clip("PaperFlip");
            bus.clockTick = Clip("ClockTick");
            bus.distantSteps = Clip("DistantSteps");
            bus.chairScrape = Clip("ChairScrape");
            bus.partitionKnock = Clip("PartitionKnock");
            bus.lanMotif = Clip("MUS_LanMotif");

            // Load canonical Vietnamese Temp VO clips (TASK009-B) with hard LOCK-V22-02 & DEC-VO-01 needsVO filter!
            var allowedVoIds = LoadAllowedVoIdsFromDialogueJson();
            var voList = new List<VoiceClipEntry>();
            int skippedNonVo = 0;
            string voDir = audioPath + "VO/";
            if (Directory.Exists(voDir))
            {
                foreach (var wav in Directory.GetFiles(voDir, "*.wav").OrderBy(x => x))
                {
                    string id = Path.GetFileNameWithoutExtension(wav);
                    if (id == "CH01-D16b" || id == "CH04-D06") continue;
                    if (allowedVoIds.Count > 0 && !allowedVoIds.Contains(id))
                    {
                        skippedNonVo++;
                        continue;
                    }
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(wav.Replace('\\', '/'));
                    if (clip != null) voList.Add(new VoiceClipEntry { id = id, clip = clip });
                }
            }
            bus.voiceClips = voList.ToArray();
            Debug.Log($"CTCC_AUDIO_WIRED {voList.Count} VO clips (DEC-VO-01 filtered out {skippedNonVo} non-VO WAVs), lanMotif={(bus.lanMotif != null)}");

            // DEC-AUDIO-AAA-02: Physically calibrated User Architectural Acoustic Reverb Profiles
            // (eliminates metallic stock Bathroom/SewerPipe resonances; authentic RT60 per room surface material)
            void AddCustomReverb(
                string rName, Vector3 pos, float minD, float maxD,
                float decayTime, float decayHFRatio, int room, int roomHF,
                int reflections, float reflectionsDelay, int reverb, float reverbDelay,
                float hfRef = 4000f, float diffusion = 85f, float density = 82f)
            {
                var rz = Group(rName, root, pos).gameObject.AddComponent<AudioReverbZone>();
                rz.minDistance = minD;
                rz.maxDistance = maxD;
                rz.reverbPreset = AudioReverbPreset.User;
                rz.room = room;
                rz.roomHF = roomHF;
                rz.roomLF = -180;
                rz.decayTime = decayTime;
                rz.decayHFRatio = decayHFRatio;
                rz.reflections = reflections;
                rz.reflectionsDelay = reflectionsDelay;
                rz.reverb = reverb;
                rz.reverbDelay = reverbDelay;
                rz.HFReference = hfRef;
                rz.LFReference = 240f;
                rz.diffusion = diffusion;
                rz.density = density;
            }
            AddCustomReverb("Reverb · LOC02 Reception Terrazzo", new Vector3(3.60f, 1.75f, -3.80f), 3.2f, 7.4f,
                decayTime: 0.88f, decayHFRatio: 0.68f, room: -1150, roomHF: -850, reflections: -1100, reflectionsDelay: 0.012f, reverb: -750, reverbDelay: 0.022f, hfRef: 4200f);
            AddCustomReverb("Reverb · Room 101 Tiled Ward", new Vector3(9.64f, 1.65f, 4.98f), 2.8f, 5.6f,
                decayTime: 0.72f, decayHFRatio: 0.64f, room: -1200, roomHF: -950, reflections: -1050, reflectionsDelay: 0.010f, reverb: -850, reverbDelay: 0.018f, hfRef: 3800f);
            AddCustomReverb("Reverb · Long Tiled Corridor", new Vector3(4.00f, 1.65f, 7.50f), 2.2f, 7.8f,
                decayTime: 1.18f, decayHFRatio: 0.72f, room: -950, roomHF: -750, reflections: -820, reflectionsDelay: 0.014f, reverb: -520, reverbDelay: 0.026f, hfRef: 4400f);
            AddCustomReverb("Reverb · Dry Store Closet", new Vector3(15.50f, 1.45f, 3.60f), 1.2f, 2.8f,
                decayTime: 0.38f, decayHFRatio: 0.48f, room: -1650, roomHF: -1600, reflections: -1300, reflectionsDelay: 0.005f, reverb: -1400, reverbDelay: 0.010f, hfRef: 3200f, diffusion: 65f, density: 60f);
            AddCustomReverb("Reverb · Emergency Bay", new Vector3(4.00f, 1.65f, 19.0f), 2.5f, 6.2f,
                decayTime: 0.96f, decayHFRatio: 0.70f, room: -1050, roomHF: -800, reflections: -900, reflectionsDelay: 0.012f, reverb: -650, reverbDelay: 0.022f, hfRef: 4200f);
            // Campus V2.0 — 7 Additional Calibrated Architectural Reverb Zones (12 Total across B1, Upper Floors & Campus)
            AddCustomReverb("Reverb · S1 Concrete Stairwell", new Vector3(-12.3f, 5.6f, 16.0f), 3.0f, 14.0f,
                decayTime: 1.62f, decayHFRatio: 0.66f, room: -820, roomHF: -900, reflections: -750, reflectionsDelay: 0.016f, reverb: -380, reverbDelay: 0.030f, hfRef: 3600f);
            AddCustomReverb("Reverb · LOC05 Upper Ward Khu B", new Vector3(2.0f, 5.6f, 35.0f), 3.0f, 8.5f,
                decayTime: 0.85f, decayHFRatio: 0.62f, room: -1150, roomHF: -1000, reflections: -1050, reflectionsDelay: 0.011f, reverb: -820, reverbDelay: 0.020f, hfRef: 3800f);
            AddCustomReverb("Reverb · LOC07 Timber Archive", new Vector3(0.0f, 9.6f, 34.0f), 2.5f, 7.5f,
                decayTime: 0.48f, decayHFRatio: 0.50f, room: -1500, roomHF: -1550, reflections: -1250, reflectionsDelay: 0.007f, reverb: -1250, reverbDelay: 0.014f, hfRef: 3000f, diffusion: 72f, density: 68f);
            AddCustomReverb("Reverb · LOC09 B1 Technical Concrete", new Vector3(7.5f, -1.8f, 38.0f), 3.0f, 10.0f,
                decayTime: 1.48f, decayHFRatio: 0.58f, room: -900, roomHF: -1150, reflections: -860, reflectionsDelay: 0.015f, reverb: -460, reverbDelay: 0.028f, hfRef: 3400f);
            AddCustomReverb("Reverb · LOC10 B1 Tiled Morgue", new Vector3(1.5f, -1.8f, 39.0f), 2.2f, 5.8f,
                decayTime: 1.05f, decayHFRatio: 0.74f, room: -1020, roomHF: -700, reflections: -880, reflectionsDelay: 0.010f, reverb: -600, reverbDelay: 0.020f, hfRef: 4600f);
            AddCustomReverb("Reverb · LOC12 B1 Wing C Dormitory", new Vector3(24.5f, -1.8f, 42.0f), 4.0f, 13.0f,
                decayTime: 1.32f, decayHFRatio: 0.56f, room: -1050, roomHF: -1100, reflections: -980, reflectionsDelay: 0.018f, reverb: -680, reverbDelay: 0.032f, hfRef: 3500f);
            AddCustomReverb("Reverb · Exterior Courtyard Open", new Vector3(4.0f, 2.0f, -18.0f), 6.0f, 26.0f,
                decayTime: 0.56f, decayHFRatio: 0.52f, room: -1550, roomHF: -1350, reflections: -1400, reflectionsDelay: 0.022f, reverb: -1200, reverbDelay: 0.034f, hfRef: 3400f, diffusion: 55f, density: 48f);

            return bus;
        }

        [Serializable]
        private sealed class DialogueFilterVariant
        {
            public string variantId;
            public bool needsVO;
        }

        [Serializable]
        private sealed class DialogueFilterEntry
        {
            public string id;
            public bool needsVO;
            public DialogueFilterVariant[] variants;
        }

        [Serializable]
        private sealed class DialogueFilterSheet
        {
            public DialogueFilterEntry[] entries;
        }

        /// <summary>
        /// Core v3.6.2 (DEC-VO-01 / D6): Only audio clips explicitly flagged needsVO=true in Dialogue.json
        /// may be wired into the build, excluding all 9 forbidden CH01 WAVs and 4 forbidden CH02-03 WAVs.
        /// </summary>
        private static HashSet<string> LoadAllowedVoIdsFromDialogueJson()
        {
            var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string jsonPath = Root + "/Art/Resources/CTCC/Dialogue.json";
            if (!File.Exists(jsonPath))
                return allowed;
            var sheet = JsonUtility.FromJson<DialogueFilterSheet>(File.ReadAllText(jsonPath));
            if (sheet?.entries == null)
                return allowed;
            foreach (var entry in sheet.entries)
            {
                if (entry == null) continue;
                if (entry.variants != null && entry.variants.Length > 0)
                {
                    foreach (var v in entry.variants)
                    {
                        if (v != null && v.needsVO && !string.IsNullOrEmpty(v.variantId))
                            allowed.Add(v.variantId);
                    }
                    // Also honor top-level ID if any variant uses the parent ID with needsVO=true
                    if (entry.needsVO && !string.IsNullOrEmpty(entry.id) &&
                        !Array.Exists(entry.variants, v => v != null && v.variantId == entry.id && !v.needsVO))
                        allowed.Add(entry.id);
                }
                else if (entry.needsVO && !string.IsNullOrEmpty(entry.id))
                {
                    allowed.Add(entry.id);
                }
            }
            return allowed;
        }
    }
}
