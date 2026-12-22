using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private const string Maps = Root + "/Art/Textures/";
        private const string Models = Root + "/Art/Meshes/";
        private readonly Dictionary<string, Material> decalMaterials = new();

        private void PrepareMaterials()
        {
            if (art && Array.IndexOf(Environment.GetCommandLineArgs(), "-ctcc-reuse-imports") < 0)
            {
                ConfigureAssetImporters();
            }

            // Physically calibrated PBR materials (ZERO smoothness override bug: smoothScale=1.0 preserves authored _Mask alpha!)
            // Authentic Vietnamese smooth-troweled limewash & oil-painted wainscot upgraded to AAA world-space CTCC/HospitalSurface!
            HospitalSurf("PlasterR", "PlasterR", bump: 0.44f, ao: 0.88f, macro: 0.34f, macroScale: 0.24f, risingDamp: 0.24f, ceilGrime: 0.36f, floorWear: 0f, microGrain: 0.14f, dust: 0.36f, cracks: 0.46f, streaks: 0.44f, contactAO: 0.42f);
            HospitalSurf("PlasterB", "PlasterB", bump: 0.32f, ao: 0.78f, macro: 0.22f, macroScale: 0.22f, risingDamp: 0.12f, ceilGrime: 0.16f, floorWear: 0f, microGrain: 0.11f, dust: 0.14f, cracks: 0.16f, streaks: 0.12f, contactAO: 0.26f);
            HospitalSurf("DadoR", "DadoR", bump: 0.30f, ao: 0.84f, macro: 0.28f, macroScale: 0.26f, risingDamp: 0.40f, ceilGrime: 0.14f, floorWear: 0f, microGrain: 0.07f, dust: 0.30f, cracks: 0.26f, streaks: 0.38f, contactAO: 0.40f);
            HospitalSurf("DadoB", "DadoB", bump: 0.22f, ao: 0.74f, macro: 0.16f, macroScale: 0.24f, risingDamp: 0.12f, ceilGrime: 0.06f, floorWear: 0f, microGrain: 0.05f, dust: 0.10f, cracks: 0.08f, streaks: 0.10f, contactAO: 0.24f);
            HospitalSurf("FloorR", "FloorR", bump: 0.76f, ao: 0.90f, macro: 0.26f, macroScale: 0.28f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.28f, microGrain: 0.10f, tileCells: 8f, dust: 0.40f, cracks: 0.12f, contactAO: 0.38f, expansionJoint: 3.60f);
            HospitalSurf("FloorB", "FloorB", bump: 0.60f, ao: 0.80f, macro: 0.16f, macroScale: 0.26f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.18f, microGrain: 0.06f, tileCells: 8f, dust: 0.10f, cracks: 0.04f, contactAO: 0.22f, expansionJoint: 3.60f);
            if (art && multiScene) PrepareChapterOneDetailMaterials();
            if (art && multiScene) PrepareCloseupMaterials();
            // Authentic Vietnamese cast-in-place architectural concrete trim (replaces oversized spotted Dalmatian terrazzo!)
            Lit("BaseTrim", 0.92f, 0.93f, 0.90f, maps: "ExteriorConcreteR", tint: true, bump: 0.42f, ao: 0.78f);

            Lit("WoodDoorB", 1f, 1f, 1f, maps: "WoodDoorB", bump: 0.35f, ao: 0.75f);
            Lit("WoodDoorR", 1f, 1f, 1f, maps: "WoodDoorR", bump: 0.52f, ao: 0.80f);
            Lit("DoorWood", 1f, 1f, 1f, maps: "WoodDoorR", bump: 0.50f, ao: 0.78f);
            Lit("Wood", 0.92f, 0.86f, 0.78f, maps: "WoodDoorR", tint: true, bump: 0.45f, ao: 0.78f);

            Lit("MetalPaint", 1f, 1f, 1f, maps: "PaintedMetalB", bump: 0.32f, ao: 0.72f);
            Lit("MetalOld", 1f, 1f, 1f, maps: "PaintedMetalR", bump: 0.55f, ao: 0.82f);
            Lit("CabinetPaint", 1.04f, 1.06f, 1.02f, maps: "PaintedMetalB", tint: true, bump: 0.32f, ao: 0.72f);
            Lit("CabinetOld", 1.02f, 1.04f, 1.00f, maps: "PaintedMetalR", tint: true, bump: 0.55f, ao: 0.82f);
            Lit("Frame", 0.72f, 0.80f, 0.74f, maps: "PaintedMetalR", tint: true, bump: 0.48f, ao: 0.78f);

            Lit("Steel", 1f, 1f, 1f, maps: "Steel", bump: 0.42f, ao: 0.75f);
            Lit("Brass", 0.76f, 0.61f, 0.34f, maps: "Steel", tint: true, bump: 0.35f, ao: 0.72f);
            Lit("InlaidBrass", 0.72f, 0.59f, 0.34f, metal: 0.54f, smooth: 0.40f);
            Lit("Rubber", 0.085f, 0.090f, 0.085f, smooth: 0.28f);

            Lit("Cotton", 1f, 1f, 1f, maps: "Cotton", bump: 0.58f, ao: 0.82f);
            Lit("CottonOld", 1f, 1f, 1f, maps: "CottonOld", bump: 0.68f, ao: 0.88f);
            Lit("Textile", 0.56f, 0.74f, 0.64f, maps: "Cotton", tint: true, bump: 0.62f, ao: 0.84f);
            Lit("TextileOld", 0.48f, 0.59f, 0.53f, maps: "CottonOld", tint: true, bump: 0.72f, ao: 0.88f);
            Lit("Mattress", 1f, 1f, 1f, maps: "MattressB", bump: 0.48f, ao: 0.78f);
            Lit("MattressOld", 1f, 1f, 1f, maps: "MattressR", bump: 0.58f, ao: 0.82f);
            Lit("Curtain", 0.80f, 0.89f, 0.84f, maps: "Cotton", tint: true, twoSided: true, bump: 0.55f, ao: 0.80f);
            Lit("CurtainOld", 0.62f, 0.68f, 0.60f, maps: "CottonOld", tint: true, twoSided: true, bump: 0.65f, ao: 0.85f);

            Lit("Ceramic", 1f, 1f, 1f, maps: "Ceramic", bump: 0.35f, ao: 0.72f);
            Lit("EnamelBlue", 0.14f, 0.27f, 0.42f, maps: "Ceramic", tint: true, bump: 0.28f, ao: 0.70f);
            Lit("Paper", 0.80f, 0.75f, 0.60f, smooth: 0.14f);
            Lit("KraftPaper", 1f, 1f, 1f, maps: "KraftPaper", bump: 0.28f, ao: 0.70f);
            Lit("PlasticIvory", 0.76f, 0.73f, 0.61f, smooth: 0.44f);
            Lit("RedPaint", 0.58f, 0.13f, 0.11f, metal: 0.18f, smooth: 0.52f);
            Lit("GreenOxygen", 0.17f, 0.40f, 0.27f, maps: "PaintedMetalB", tint: true, bump: 0.35f, ao: 0.72f);
            Lit("SlipperYellow", 0.76f, 0.70f, 0.48f, smooth: 0.26f);
            Lit("ReedMat", 0.68f, 0.60f, 0.39f, maps: "CottonOld", tint: true, bump: 0.85f, ao: 0.85f);

            // M2 Exterior, ER & Character PBR Materials (AAA World-Space Wetness & Architectural Patina)
            WetSurfaceMat("WetAsphalt", "WetAsphalt", new Color(0.95f, 0.97f, 1.0f), bump: 0.62f, ao: 0.84f,
                smooth: 0.64f, wetScale: 1.0f, puddles: 0.46f, puddleSmooth: 0.93f, wetDarken: 0.66f, macro: 0.24f, ripple: 0.62f);
            HospitalSurf("ExteriorFacade", "ExteriorFacade", bump: 0.52f, ao: 0.84f, macro: 0.28f, macroScale: 0.16f, risingDamp: 0.34f, ceilGrime: 0.32f, floorWear: 0f, microGrain: 0.08f);
            HospitalSurf("ExteriorFacadeB", "ExteriorFacadeB", bump: 0.34f, ao: 0.72f, macro: 0.12f, macroScale: 0.16f, risingDamp: 0.09f, ceilGrime: 0.10f, floorWear: 0f, microGrain: 0.04f);
            HospitalSurf("CampusStuccoR", "CampusStuccoR", bump: 0.48f, ao: 0.82f, macro: 0.26f, macroScale: 0.15f, risingDamp: 0.32f, ceilGrime: 0.28f, floorWear: 0f, microGrain: 0.07f);
            HospitalSurf("CampusStuccoB", "CampusStuccoB", bump: 0.28f, ao: 0.68f, macro: 0.11f, macroScale: 0.15f, risingDamp: 0.08f, ceilGrime: 0.09f, floorWear: 0f, microGrain: 0.04f);
            Lit("CorrugatedRoofR", 1f, 1f, 1f, maps: "CorrugatedRoofR", bump: 0.78f, ao: 0.88f);
            Lit("CorrugatedRoofB", 1f, 1f, 1f, maps: "CorrugatedRoofB", bump: 0.68f, ao: 0.78f);
            WetSurfaceMat("RooftopConcreteR", "RooftopConcreteR", new Color(0.95f, 0.97f, 0.96f), bump: 0.56f, ao: 0.86f,
                smooth: 0.42f, wetScale: 0.85f, puddles: 0.24f, puddleSmooth: 0.76f, wetDarken: 0.78f, macro: 0.20f, ripple: 0.34f);
            HospitalSurf("RooftopConcreteB", "RooftopConcreteB", bump: 0.44f, ao: 0.76f, macro: 0.14f, macroScale: 0.16f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.05f, microGrain: 0.04f);
            HospitalSurf("ExteriorConcreteR", "ExteriorConcreteR", bump: 0.46f, ao: 0.82f, macro: 0.22f, macroScale: 0.18f, risingDamp: 0.24f, ceilGrime: 0.22f, floorWear: 0f, microGrain: 0.06f);
            HospitalSurf("ExteriorConcreteB", "ExteriorConcreteB", bump: 0.30f, ao: 0.70f, macro: 0.10f, macroScale: 0.18f, risingDamp: 0.06f, ceilGrime: 0.08f, floorWear: 0f, microGrain: 0.04f);
            WetSurfaceMat("ConcretePavingR", "ConcretePavingR", new Color(0.94f, 0.96f, 0.94f), bump: 0.56f, ao: 0.84f,
                smooth: 0.58f, wetScale: 0.95f, puddles: 0.38f, puddleSmooth: 0.91f, wetDarken: 0.72f, macro: 0.22f, ripple: 0.52f);
            HospitalSurf("ConcretePavingB", "ConcretePavingB", bump: 0.44f, ao: 0.74f, macro: 0.14f, macroScale: 0.20f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.10f, microGrain: 0.05f);
            // DEC-WORLD-09 Vietnamese Municipal 40x40cm Terrazzo Sidewalk Pavers (R 2012 rain-damp mossy <-> B 2005 clean)
            WetSurfaceMat("SidewalkTileR", "SidewalkTileR", new Color(0.94f, 0.96f, 0.94f), bump: 0.60f, ao: 0.86f,
                smooth: 0.54f, wetScale: 0.90f, puddles: 0.34f, puddleSmooth: 0.90f, wetDarken: 0.74f, macro: 0.22f, ripple: 0.46f);
            HospitalSurf("SidewalkTileB", "SidewalkTileB", bump: 0.46f, ao: 0.76f, macro: 0.14f, macroScale: 0.22f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.08f, microGrain: 0.05f);
            Lit("BrickInfill2004", 1f, 1f, 1f, maps: "BrickInfill2004", bump: 0.82f, ao: 0.86f);
            Lit("WeatheredBrick", 1f, 1f, 1f, maps: "WeatheredBrick", bump: 0.78f, ao: 0.85f);
            Lit("TerrazzoBench", 1f, 1f, 1f, maps: "TerrazzoBench", bump: 0.38f, ao: 0.76f);
            Lit("MotorbikePaint", 0.24f, 0.055f, 0.068f, metal: 0.48f, smooth: 0.78f);
            Lit("AmbulanceWhite", 0.84f, 0.85f, 0.82f, metal: 0.14f, smooth: 0.62f);
            // Weathered matte concrete safety paint (kills glossy plastic specular on K-D canopy crash bases & curbs!)
            Lit("HazardYellow", 0.78f, 0.60f, 0.15f, maps: "ExteriorConcreteR", tint: true, bump: 0.34f, ao: 0.78f);

            // Campus Exterior & Interior Glazing Depth (3D Ray-Box Parallax Interior Rooms replacing flat solid cards!)
            var interiorWinShader = art ? Shader.Find("CTCC/HospitalInteriorWindow") : null;
            if (interiorWinShader != null)
            {
                var winR = MaterialAsset("WindowDarkR", interiorWinShader);
                winR.SetFloat("_RoomDepth", 1.35f);
                winR.SetFloat("_RoomAspect", 1.15f);
                winR.SetFloat("_OperationalBoost", 1.0f);
                winR.SetFloat("_ForceOperational", 0.0f);
                winR.SetFloat("_DustStrength", 0.62f);
                winR.SetFloat("_GlassReflect", 0.38f);
                winR.SetFloat("_CurtainChance", 0.52f);
                EditorUtility.SetDirty(winR);

                var winB = MaterialAsset("WindowLitB", interiorWinShader);
                winB.SetFloat("_RoomDepth", 1.35f);
                winB.SetFloat("_RoomAspect", 1.15f);
                winB.SetFloat("_OperationalBoost", 1.15f);
                winB.SetFloat("_ForceOperational", 1.0f);
                winB.SetFloat("_DustStrength", 0.22f);
                winB.SetFloat("_GlassReflect", 0.30f);
                winB.SetFloat("_CurtainChance", 0.44f);
                EditorUtility.SetDirty(winB);
            }
            else
            {
                Lit("WindowDarkR", 0.055f, 0.085f, 0.105f, metal: 0.18f, smooth: 0.82f);
                Mat("WindowDarkR").SetColor("_EmissionColor", new Color(0.03f, 0.055f, 0.075f) * 0.45f);
                Mat("WindowDarkR").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("WindowDarkR"));

                Lit("WindowLitB", 0.86f, 0.94f, 0.84f, metal: 0.05f, smooth: 0.74f);
                Mat("WindowLitB").SetColor("_EmissionColor", new Color(0.76f, 0.90f, 0.74f) * 1.35f);
                Mat("WindowLitB").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("WindowLitB"));
            }

            // 2048x2048 Wet Tropical Campus Lawn (velvety matte-damp tropical grass, zero icy aerial specular!)
            var lawnMat = HospitalSurf("CampusLawn", "CampusLawn", bump: 0.82f, ao: 0.84f, macro: 0.28f, macroScale: 0.09f, risingDamp: 0f, ceilGrime: 0f, floorWear: 0.04f, microGrain: 0.06f);
            lawnMat.SetFloat("_Smoothness", 0.46f);
            EditorUtility.SetDirty(lawnMat);
            // Seamless 360-degree layered tropical treeline & distant Vietnamese town skyline horizon ring
            var horizonShader = Shader.Find("CTCC/HorizonSilhouette");
            if (horizonShader != null && art)
            {
                var hm = MaterialAsset("HorizonTree", horizonShader);
                hm.SetColor("_TreeColorR", new Color(0.014f, 0.024f, 0.028f, 1f));
                hm.SetColor("_TreeColorB", new Color(0.024f, 0.038f, 0.036f, 1f));
                hm.SetColor("_FarRidgeColor", new Color(0.028f, 0.046f, 0.058f, 1f));
                hm.SetColor("_WindowGlow", new Color(0.95f, 0.68f, 0.34f, 1f));
                EditorUtility.SetDirty(hm);
            }
            else
            {
                Lit("HorizonTree", 0.035f, 0.055f, 0.045f, smooth: 0.10f);
            }

            // Procedural Layered Storm-Cloud Monsoon Night Skybox
            var skyShader = Shader.Find("CTCC/MonsoonNightSky");
            if (skyShader != null && art)
            {
                var sky = MaterialAsset("MonsoonNightSky", skyShader);
                sky.SetColor("_ZenithColorR", new Color(0.016f, 0.028f, 0.044f, 1f));
                sky.SetColor("_HorizonColorR", new Color(0.068f, 0.108f, 0.138f, 1f));
                sky.SetColor("_CloudLitColorR", new Color(0.24f, 0.35f, 0.44f, 1f));
                sky.SetColor("_CloudDarkColorR", new Color(0.022f, 0.034f, 0.046f, 1f));
                sky.SetColor("_TownGlowColor", new Color(0.32f, 0.21f, 0.11f, 1f));
                sky.SetColor("_ZenithColorB", new Color(0.030f, 0.054f, 0.060f, 1f));
                sky.SetColor("_HorizonColorB", new Color(0.088f, 0.145f, 0.148f, 1f));
                sky.SetColor("_CloudLitColorB", new Color(0.28f, 0.39f, 0.37f, 1f));
                sky.SetColor("_ZenithColorM", new Color(0.075f, 0.068f, 0.052f, 1f));
                sky.SetColor("_HorizonColorM", new Color(0.24f, 0.21f, 0.155f, 1f));
                sky.SetVector("_MoonDir", new Vector4(-0.18f, 0.56f, -0.81f, 0f));
                sky.SetFloat("_CloudSpeed", 0.012f);
                sky.SetFloat("_CloudCoverage", 0.56f);
                sky.SetFloat("_MoonGlow", 0.72f);
                sky.SetFloat("_TownGlowStrength", 0.46f);
                EditorUtility.SetDirty(sky);
            }

            // Tarnished Aged Hospital Ward Mirror (R 2012 foxed/misty <-> B 2005 clean silver reflection)
            var mirrorShader = Shader.Find("CTCC/TarnishedMirror");
            if (mirrorShader != null && art)
            {
                var mr = MaterialAsset("TarnishedMirrorR", mirrorShader);
                mr.SetColor("_SilverTint", new Color(0.76f, 0.82f, 0.79f, 1f));
                mr.SetColor("_TarnishColor", new Color(0.11f, 0.13f, 0.11f, 1f));
                mr.SetFloat("_TarnishAmount", 0.48f);
                mr.SetFloat("_FogMist", 0.22f);
                mr.SetFloat("_ReflectionBoost", 2.35f);
                EditorUtility.SetDirty(mr);

                var mb = MaterialAsset("TarnishedMirrorB", mirrorShader);
                mb.SetColor("_SilverTint", new Color(0.84f, 0.89f, 0.86f, 1f));
                mb.SetColor("_TarnishColor", new Color(0.14f, 0.16f, 0.15f, 1f));
                mb.SetFloat("_TarnishAmount", 0.22f);
                mb.SetFloat("_FogMist", 0.08f);
                mb.SetFloat("_ReflectionBoost", 1.32f);
                EditorUtility.SetDirty(mb);
            }
            else
            {
                Lit("TarnishedMirrorR", 0.42f, 0.48f, 0.46f, metal: 0.90f, smooth: 0.84f);
                Lit("TarnishedMirrorB", 0.58f, 0.64f, 0.62f, metal: 0.92f, smooth: 0.92f);
            }

            Lit("CrimsonGlow", 0.88f, 0.14f, 0.12f, smooth: 0.60f);
            Mat("CrimsonGlow").SetColor("_EmissionColor", new Color(0.95f, 0.16f, 0.12f) * 2.6f);
            Mat("CrimsonGlow").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("CrimsonGlow"));

            Lit("WarmGlow", 0.98f, 0.80f, 0.48f, smooth: 0.70f);
            Mat("WarmGlow").SetColor("_EmissionColor", new Color(1.0f, 0.78f, 0.42f) * 2.8f);
            Mat("WarmGlow").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("WarmGlow"));

            // DEC-WORLD-09 Neighborhood Lived-in Emissive Window & Shop Glow Materials (Paired B 2005 lively <-> R 2012 late-night sparse!)
            Lit("UrbanWinWarmB", 0.96f, 0.80f, 0.48f, smooth: 0.76f);
            Mat("UrbanWinWarmB").SetColor("_EmissionColor", new Color(1.0f, 0.76f, 0.38f) * 2.55f);
            Mat("UrbanWinWarmB").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanWinWarmB"));

            Lit("UrbanWinWarmR", 0.74f, 0.56f, 0.32f, smooth: 0.76f);
            Mat("UrbanWinWarmR").SetColor("_EmissionColor", new Color(0.96f, 0.66f, 0.30f) * 1.35f);
            Mat("UrbanWinWarmR").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanWinWarmR"));

            Lit("UrbanWinNightB", 0.88f, 0.95f, 0.84f, smooth: 0.76f);
            Mat("UrbanWinNightB").SetColor("_EmissionColor", new Color(0.78f, 0.94f, 0.82f) * 1.95f);
            Mat("UrbanWinNightB").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanWinNightB"));

            Lit("UrbanWinNightR", 0.06f, 0.09f, 0.115f, metal: 0.18f, smooth: 0.84f);
            Mat("UrbanWinNightR").SetColor("_EmissionColor", new Color(0.05f, 0.085f, 0.12f) * 0.55f);
            Mat("UrbanWinNightR").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanWinNightR"));

            Lit("UrbanShopGlowB", 1.0f, 0.86f, 0.56f, smooth: 0.74f);
            Mat("UrbanShopGlowB").SetColor("_EmissionColor", new Color(1.0f, 0.82f, 0.48f) * 2.95f);
            Mat("UrbanShopGlowB").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanShopGlowB"));

            Lit("UrbanShopGlowR", 0.52f, 0.40f, 0.24f, smooth: 0.68f);
            Mat("UrbanShopGlowR").SetColor("_EmissionColor", new Color(0.95f, 0.68f, 0.32f) * 1.05f);
            Mat("UrbanShopGlowR").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("UrbanShopGlowR"));

            // QCVN 41:2012/BGTVT Thermoplastic Road Paint Materials (URP/Lit Alpha Cutout — zero reflection box ghosting, zero transparent overdraw!)
            void RoadPaintMat(string key, string normalKey, float cutoff = 0.28f, float smooth = 0.34f)
            {
                var mat = MaterialAsset("RoadPaint_" + key, Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetFloat("_Surface", 0f);   // Opaque + AlphaTest Cutout!
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", cutoff);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.Zero);
                mat.SetFloat("_ZWrite", 1f);
                mat.SetFloat("_Cull", 2f);
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                mat.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.84f, 1.0f));
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", smooth);
                mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                var bt = Tex(key);
                if (bt != null) mat.SetTexture("_BaseMap", bt);
                if (!string.IsNullOrEmpty(normalKey) && File.Exists(Maps + normalKey + ".png"))
                {
                    mat.SetTexture("_BumpMap", Tex(normalKey));
                    mat.SetFloat("_BumpScale", 0.35f);
                    mat.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(mat);
            }
            RoadPaintMat("RoadLaneCenter", "RoadLaneCenter_Normal", 0.25f, 0.34f);
            RoadPaintMat("RoadZebraCrosswalk", "RoadZebraCrosswalk_Normal", 0.28f, 0.32f);
            RoadPaintMat("RoadSpeedBumpYellow", "RoadSpeedBumpYellow_Normal", 0.28f, 0.36f);
            RoadPaintMat("RoadIntersectionStop", "RoadIntersectionStop_Normal", 0.28f, 0.34f);

            // LOC02 Reception Hero Blender 4.5 Cycles-Baked PBR Materials (Paired B 2005 <-> R 2012)
            // DEC-V39: Close-interaction hero surfaces (<1.0 m) upgraded to CTCC/CloseUpHeroPBR with distance-attenuated micro-detail!
            CloseUpHeroAtlasMat("LOC02_CounterTop", hasR: true, microProfile: 1, microStrength: 0.36f, microScale: 72f, bump: 0.78f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC02_CounterBody", hasR: true, microProfile: 0, microStrength: 0.40f, microScale: 62f, bump: 0.84f, ao: 0.94f);
            CloseUpHeroAtlasMat("LOC02_Partition", hasR: true, microProfile: 0, microStrength: 0.38f, microScale: 64f, bump: 0.82f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC02_Notices", hasR: true, microProfile: 4, microStrength: 0.28f, microScale: 84f, bump: 0.30f, ao: 0.72f, inkSpec: 0.16f);
            // Warm aged bond tint prevents direct close-range flashlight from clipping notice lettering to flat white
            foreach (string nk in new[] { "LOC02_NoticesB", "LOC02_NoticesR" })
            {
                if (materials.TryGetValue(nk, out var nm) && nm != null)
                {
                    nm.SetColor("_BaseColor", nk.EndsWith("R") ? new Color(0.82f, 0.80f, 0.75f, 1f) : new Color(0.86f, 0.84f, 0.79f, 1f));
                    EditorUtility.SetDirty(nm);
                }
            }
            CloseUpHeroAtlasMat("LOC02_DeskProps", hasR: true, microProfile: 2, microStrength: 0.34f, microScale: 78f, bump: 0.76f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC02_DutyChair", hasR: true, microProfile: 0, microStrength: 0.34f, microScale: 60f, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("LOC02_FileRack", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("LOC02_Plant", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("LOC02_WallClock", hasR: true, bump: 0.70f, ao: 0.88f);
            HeroAtlasMat("LOC02_DeskDrawer", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC02_S1Door", hasR: true, bump: 0.86f, ao: 0.94f);
            HeroAtlasMat("LOC02_WaitingBench", hasR: true, bump: 0.92f, ao: 0.92f);
            HeroAtlasMat("LOC02_RosterBoard", hasR: true, bump: 0.70f, ao: 0.90f);
            HeroAtlasMat("LOC02_SwitchBoard", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC02_CeilingArch", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("LOC02_CeilingFan", hasR: true, bump: 0.75f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC02_DutyBook", hasR: false, microProfile: 4, microStrength: 0.36f, microScale: 88f, bump: 0.65f, ao: 0.88f, inkSpec: 0.22f);
            HeroAtlasMat("LOC02_TeaSet", hasR: false, bump: 0.62f, ao: 0.88f);
            HeroAtlasMat("LOC02_SpareBattery", hasR: false, bump: 0.65f, ao: 0.88f);

            // LOC03 Ward 101 & Store Room Hero Blender 4.5 Cloth-Sim + Cycles-Baked PBR Materials (Paired B 2005 <-> R 2012)
            HeroAtlasMat("LOC03_WardBed", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("LOC03_WardBedLived", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("LOC03_WardBedCaregiver", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("LOC03_Ward102Bed", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("LOC03_Curtain", hasR: true, bump: 0.72f, ao: 0.88f, twoSided: true);
            var curtainShader = Shader.Find("CTCC/HospitalCurtain");
            if (curtainShader != null)
            {
                foreach (string ck in new[] { "LOC03_CurtainB", "LOC03_CurtainR" })
                {
                    if (!materials.TryGetValue(ck, out var cm) || cm == null) continue;
                    bool isR = ck.EndsWith("R");
                    var bTex = cm.GetTexture("_BaseMap");
                    var nTex = cm.GetTexture("_BumpMap");
                    var mTex = cm.GetTexture("_MetallicGlossMap");
                    cm.shader = curtainShader;
                    if (bTex != null) cm.SetTexture("_BaseMap", bTex);
                    if (nTex != null) cm.SetTexture("_BumpMap", nTex);
                    if (mTex != null) cm.SetTexture("_MetallicGlossMap", mTex);
                    cm.SetColor("_BaseColor", isR ? new Color(0.88f, 0.90f, 0.86f, 1f) : new Color(0.96f, 0.98f, 0.95f, 1f));
                    cm.SetFloat("_BumpScale", 0.86f);
                    cm.SetFloat("_OcclusionStrength", 0.88f);
                    cm.SetFloat("_WeaveScale", 320f);
                    cm.SetFloat("_WeaveStrength", 0.09f);
                    cm.SetColor("_SheenColor", isR ? new Color(0.72f, 0.84f, 0.88f, 1f) : new Color(0.90f, 0.95f, 0.90f, 1f));
                    cm.SetFloat("_SheenIntensity", 0.24f);
                    cm.SetFloat("_Translucency", isR ? 0.24f : 0.28f);
                    cm.SetColor("_TransTint", isR ? new Color(0.60f, 0.78f, 0.86f, 1f) : new Color(0.84f, 0.92f, 0.84f, 1f));
                    EditorUtility.SetDirty(cm);
                }
            }
            Lit("CH01_GateDrainGrate", 1f, 1f, 1f, maps: "CH01_GateDrainGrate", bump: 0.92f, ao: 0.92f);
            HeroAtlasMat("LOC03_Bed4Trace", hasR: false, bump: 0.78f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC03_BedsideCab", hasR: true, microProfile: 2, microStrength: 0.34f, microScale: 70f, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("LOC03_Bed3Drawer", hasR: false, bump: 0.76f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC03_MedCabinet", hasR: true, microProfile: 2, microStrength: 0.36f, microScale: 72f, bump: 0.78f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC03_WardSink", hasR: true, microProfile: 1, microStrength: 0.28f, microScale: 80f, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC03_WardStool", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("LOC03_WardArch", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("LOC03_Bed4Conduit", hasR: true, bump: 0.76f, ao: 0.88f);
            HeroAtlasMat("LOC03_WindowWide", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC03_WindowMid", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC03_WindowNarrow", hasR: true, bump: 0.78f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC03_WardDoorFrame", hasR: true, microProfile: 0, microStrength: 0.36f, microScale: 58f, bump: 0.84f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC03_WardDoorLeaf", hasR: true, microProfile: 0, microStrength: 0.40f, microScale: 58f, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("LOC03_TubeFixture", hasR: true, bump: 0.72f, ao: 0.88f);
            HeroAtlasMat("LOC03_WallOutlet", hasR: true, bump: 0.72f, ao: 0.88f);
            HeroAtlasMat("LOC03_IVStand", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("LOC03_ThermosMug", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("LOC03_WashbasinMat", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("LOC03_Slippers", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("LOC03_CareProps", hasR: false, bump: 0.72f, ao: 0.88f);
            HeroAtlasMat("LOC03_PedalBin", hasR: true, bump: 0.74f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC03_Clipboard", hasR: false, microProfile: 0, microStrength: 0.42f, microScale: 72f, bump: 0.74f, ao: 0.88f);
            HeroAtlasMat("LOC03_ChartHolder", hasR: false, bump: 0.74f, ao: 0.88f);
            HeroAtlasMat("LOC03_DryShelf", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC03_StorePayoff", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("LOC03_PatientBag", hasR: true, bump: 0.80f, ao: 0.90f);

            // HALL & STAFF Architectural Modular Kit + Nursing Workstation Kit (Blender 4.5 Cycles-Baked PBR, Paired B 2005 <-> R 2012)
            HeroAtlasMat("HALL_Pilaster", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("HALL_CeilingArch", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("STAFF_CeilingArch", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("HALL_Handrail", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("HALL_HandrailShort", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("HALL_Conduit", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("HALL_StaffDoorFrame", hasR: true, bump: 0.82f, ao: 0.92f);
            CloseUpHeroAtlasMat("HALL_StaffDoorLeaf", hasR: true, microProfile: 0, microStrength: 0.36f, microScale: 58f, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("HALL_ERDoorFrame", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("HALL_ERDoorLeaf", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("HALL_ERLightBox", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("HALL_PASpeaker", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("HALL_FireStation", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("HALL_FloorMap", hasR: true, bump: 0.56f, ao: 0.88f);
            HeroAtlasMat("HALL_BladeSign", hasR: true, bump: 0.56f, ao: 0.88f);
            HeroAtlasMat("HALL_Sanitizer", hasR: true, bump: 0.70f, ao: 0.88f);
            HeroAtlasMat("HALL_BreakerPanel", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("HALL_VentGrille", hasR: true, bump: 0.76f, ao: 0.90f);
            CloseUpHeroAtlasMat("STAFF_NursingDesk", hasR: true, microProfile: 0, microStrength: 0.40f, microScale: 62f, bump: 0.78f, ao: 0.92f);
            CloseUpHeroAtlasMat("STAFF_NurseDrawer", hasR: true, microProfile: 2, microStrength: 0.34f, microScale: 70f, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("STAFF_NurseChair", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("STAFF_WallCabinet", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("STAFF_BedBoard", hasR: true, bump: 0.56f, ao: 0.88f);
            HeroAtlasMat("STAFF_WallFan", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("STAFF_LinenBin", hasR: true, bump: 0.76f, ao: 0.90f);

            // LOC01 Exterior & Entrance Hero Asset Kit + Block K-A 1987 Facade (Blender 4.5 Cycles-Baked PBR, Paired B 2005 <-> R 2012)
            HeroAtlasMat("LOC01_FacadeBay", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("LOC01_BreezeBay", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC01_KAGroundFacade", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC01_KAGroundPrints", hasR: true, bump: 0.28f, ao: 0.78f);
            HeroAtlasMat("LOC01_EntryCanopy", hasR: true, bump: 0.80f, ao: 0.92f);
            CloseUpHeroAtlasMat("LOC01_GateArch", hasR: true, microProfile: 1, microStrength: 0.36f, microScale: 58f, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC01_ExteriorGate", hasR: true, bump: 0.78f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC01_Mailbox", hasR: true, microProfile: 2, microStrength: 0.38f, microScale: 76f, bump: 0.72f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC01_MailboxLid", hasR: true, microProfile: 2, microStrength: 0.36f, microScale: 76f, bump: 0.58f, ao: 0.86f);
            HeroAtlasMat("LOC01_FenceBay", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("LOC01_Gatehouse", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("LOC01_GatehousePrints", hasR: true, bump: 0.24f, ao: 0.76f);
            HeroAtlasMat("LOC01_Motorbike", hasR: true, bump: 0.72f, ao: 0.90f);
            HeroAtlasMat("LOC01_MotorbikeDecals", hasR: true, bump: 0.22f, ao: 0.74f);
            HeroAtlasMat("LOC01_DirectoryBoard", hasR: true, bump: 0.76f, ao: 0.90f);
            CloseUpHeroAtlasMat("LOC01_TerrazzoBench", hasR: true, microProfile: 1, microStrength: 0.36f, microScale: 68f, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("LOC01_DrainGrate", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC01_Planter", hasR: true, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("LOC01_CurbRun", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC01_UtilityPole", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC01_YardProps", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("LOC01_TreeBark", hasR: true, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("LOC01_PorticoDetails", hasR: true, bump: 0.80f, ao: 0.92f);

            // Deep Landscape, Urban Streetscape & Hero Interior Cycles-Baked PBR Kits (Paired B 2005 <-> R 2012)
            HeroAtlasMat("CAMPUS_Ambulance", hasR: true, bump: 0.74f, ao: 0.92f);
            HeroAtlasMat("CAMPUS_Shophouse", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("CAMPUS_Planter", hasR: true, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("CAMPUS_Bollard", hasR: true, bump: 0.76f, ao: 0.90f);
            // DEC-WORLD-09 Surrounding Vietnamese Neighborhood 7 Cycles-Baked PBR Atlases (Paired B 2005 <-> R 2012)
            HeroAtlasMat("URBAN_TubeHouse", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("URBAN_CornerHouse", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("URBAN_TileHouse", hasR: true, bump: 0.84f, ao: 0.90f);
            HeroAtlasMat("URBAN_Collective", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("URBAN_BusShelter", hasR: true, bump: 0.72f, ao: 0.88f);
            HeroAtlasMat("URBAN_StreetProps", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("URBAN_Vehicles", hasR: true, bump: 0.72f, ao: 0.90f);
            HeroAtlasMat("LOC02_InfoCabinet", hasR: true, bump: 0.68f, ao: 0.90f);
            HeroAtlasMat("LOC04_CeilingArch", hasR: true, bump: 0.82f, ao: 0.90f);
            HeroAtlasMat("LOC04_ServiceDoor", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("LOC04_ExamLamp", hasR: true, bump: 0.72f, ao: 0.90f);
            HeroAtlasMat("LOC04_XRayViewer", hasR: true, bump: 0.72f, ao: 0.90f);
            HeroAtlasMat("LOC04_MonitorCart", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("LOC04_Barrier", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("LOC04_Stretcher", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("LOC04_O2Cart", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("LOC04_Trolley", hasR: true, bump: 0.74f, ao: 0.90f);
            HeroAtlasMat("LOC04_GasManifold", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("LOC08_AdminDesk", hasR: true, bump: 0.78f, ao: 0.92f);

            // Project An Sinh — Campus V2.0 Tileable Surfaces (B1 Pit Concrete, Lab Ceramic Tile 2K, B1 Soot Plaster)
            HospitalSurf("B1ConcretePitR", "B1ConcretePitR", bump: 0.62f, ao: 0.86f, macro: 0.28f, macroScale: 0.22f, risingDamp: 0.36f, ceilGrime: 0.20f, floorWear: 0.20f, microGrain: 0.08f, dust: 0.36f, cracks: 0.22f, contactAO: 0.36f, expansionJoint: 3.60f);
            HospitalSurf("B1ConcretePitB", "B1ConcretePitB", bump: 0.44f, ao: 0.74f, macro: 0.14f, macroScale: 0.22f, risingDamp: 0.10f, ceilGrime: 0.06f, floorWear: 0.10f, microGrain: 0.04f, dust: 0.10f, cracks: 0.06f, contactAO: 0.22f, expansionJoint: 3.60f);
            HospitalSurf("LabCeramicTileR", "LabCeramicTileR", bump: 0.56f, ao: 0.86f, macro: 0.24f, macroScale: 0.26f, risingDamp: 0.20f, ceilGrime: 0.12f, floorWear: 0.26f, microGrain: 0.06f, tileCells: 8f, dust: 0.34f, cracks: 0.14f, streaks: 0.22f, contactAO: 0.36f, expansionJoint: 3.60f);
            HospitalSurf("LabCeramicTileB", "LabCeramicTileB", bump: 0.40f, ao: 0.76f, macro: 0.14f, macroScale: 0.26f, risingDamp: 0.06f, ceilGrime: 0.04f, floorWear: 0.12f, microGrain: 0.04f, tileCells: 8f, dust: 0.08f, cracks: 0.04f, streaks: 0.06f, contactAO: 0.22f, expansionJoint: 3.60f);
            HospitalSurf("B1SootPlasterR", "B1SootPlasterR", bump: 0.52f, ao: 0.88f, macro: 0.34f, macroScale: 0.20f, risingDamp: 0.32f, ceilGrime: 0.46f, floorWear: 0f, microGrain: 0.10f, dust: 0.36f, cracks: 0.44f, streaks: 0.40f, contactAO: 0.44f);

            // AAA 2048x2048 8-Band Architectural Trim Sheet (Terrazzo skirting, dado rail, crash rail, cornice, corner guard, expansion joint, beam chamfer, hardwood trim)
            var propPbrShader = art ? Shader.Find("CTCC/HospitalPropPBR") : null;
            foreach (string layer in new[] { "B", "R" })
            {
                string key = "ArchTrimSheet" + layer;
                if (propPbrShader != null)
                {
                    var tm = MaterialAsset(key, propPbrShader);
                    tm.SetColor("_BaseColor", Color.white);
                    tm.SetTexture("_BaseMap", Tex(key + "_Color"));
                    tm.SetTexture("_BumpMap", Tex(key + "_Normal"));
                    tm.SetTexture("_MetallicGlossMap", Tex(key + "_Mask"));
                    tm.SetFloat("_BumpScale", layer == "R" ? 0.92f : 0.78f);
                    tm.SetFloat("_Metallic", 1.0f);
                    tm.SetFloat("_Smoothness", 1.0f);
                    tm.SetFloat("_OcclusionStrength", 0.90f);
                    tm.SetFloat("_DustStrength", layer == "R" ? 0.34f : 0.10f);
                    tm.SetFloat("_BaseGrime", layer == "R" ? 0.30f : 0.08f);
                    tm.SetFloat("_CavityStrength", 0.28f);
                    tm.SetFloat("_MicroGrain", 0.08f);
                    EditorUtility.SetDirty(tm);
                }
                else
                {
                    Lit(key, 1f, 1f, 1f, maps: key, bump: 0.78f, ao: 0.86f);
                }
            }
            // AAA Sculpted 3D Architectural Detail Kit (F-07: matte mineral-fiber ceilings, subtle bump/cavity, zero specular blotchiness)
            CloseUpHeroAtlasMat("AAA_ArchDetails", hasR: true, microProfile: 1, microStrength: 0.08f, microScale: 92f, bump: 0.54f, ao: 0.90f, inkSpec: 0.02f);
            foreach (string ak in new[] { "AAA_ArchDetailsB", "AAA_ArchDetailsR" })
            {
                if (materials.TryGetValue(ak, out var am) && am != null)
                {
                    am.SetFloat("_CavityStrength", 0.09f);
                    EditorUtility.SetDirty(am);
                }
            }

            // Project An Sinh — Campus V2.0 Cycles-Baked PBR Kits (30 Paired B 2005 <-> R 2012 Atlases)
            HeroAtlasMat("CAMPUS2_KF_Bay", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_KF_Shutter", hasR: true, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_KF_Chimney", hasR: true, bump: 0.86f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_AmbGate", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_ServiceGate", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_DemoSeal", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("B1_SealedDoorE05b", hasR: true, bump: 0.88f, ao: 0.94f);
            HeroAtlasMat("B1_BrokenSteps", hasR: true, bump: 0.84f, ao: 0.92f);
            HeroAtlasMat("UPPER_CorridorArch", hasR: true, bump: 0.80f, ao: 0.90f);
            HeroAtlasMat("B1_GlazedSecurityDoor", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("UPPER_DirectorDoor", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("UPPER_StairBalustrade", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("CAMPUS2_Wheelchair", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("B1_MorgueColdBank", hasR: true, bump: 0.74f, ao: 0.92f);
            HeroAtlasMat("B1_AutopsyTable", hasR: true, bump: 0.74f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_XRayMachine", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_CrashCart", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_ExamSet", hasR: true, bump: 0.76f, ao: 0.90f);
            HeroAtlasMat("CAMPUS2_Pharmacy", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_LabBench", hasR: true, bump: 0.76f, ao: 0.92f);
            HeroAtlasMat("UPPER_AdminSet", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("UPPER_ArchiveEquip", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_Logistics", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_Briefing", hasR: true, bump: 0.78f, ao: 0.90f);
            HeroAtlasMat("B1_PipeRack", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("B1_BoosterPump", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_O2Shed", hasR: true, bump: 0.80f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_Transformer", hasR: true, bump: 0.82f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_Canteen", hasR: true, bump: 0.78f, ao: 0.92f);
            HeroAtlasMat("CAMPUS2_SiteDetails", hasR: true, bump: 0.78f, ao: 0.92f);

            // DEC-WORLD-06 AAA Hospital Realism Kits (5 Modular 2048 Cycles PBR Atlases + 15 Upgraded Interior Fixtures)
            CloseUpHeroAtlasMat("CAMPUS2_RealArchMEP", hasR: true, microProfile: 2, microStrength: 0.28f, microScale: 72f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            CloseUpHeroAtlasMat("CAMPUS2_RealClinical", hasR: true, microProfile: 2, microStrength: 0.30f, microScale: 76f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            CloseUpHeroAtlasMat("CAMPUS2_RealWardLife", hasR: true, microProfile: 0, microStrength: 0.32f, microScale: 68f, bump: 0.82f, ao: 0.92f, inkSpec: 0.12f);
            CloseUpHeroAtlasMat("CAMPUS2_RealAdmin", hasR: true, microProfile: 0, microStrength: 0.34f, microScale: 64f, bump: 0.82f, ao: 0.92f, inkSpec: 0.14f);
            CloseUpHeroAtlasMat("CAMPUS2_RealService", hasR: true, microProfile: 2, microStrength: 0.32f, microScale: 70f, bump: 0.84f, ao: 0.92f, inkSpec: 0.12f);
            CloseUpHeroAtlasMat("CAMPUS2_RealMedStd", hasR: true, microProfile: 2, microStrength: 0.28f, microScale: 74f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            // DEC-WORLD-11 Main Block K-A Real Hospital Clinical & Infrastructure Kits (22 sub-assets, 2048 Cycles PBR B<->R)
            CloseUpHeroAtlasMat("CAMPUS2_RealMainClin", hasR: true, microProfile: 2, microStrength: 0.28f, microScale: 74f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            CloseUpHeroAtlasMat("CAMPUS2_RealMainInfra", hasR: true, microProfile: 2, microStrength: 0.30f, microScale: 72f, bump: 0.82f, ao: 0.92f, inkSpec: 0.14f);
            // DEC-WORLD-12 Hospital Building Architectural Integrity & Construction Upgrade Kit (8 sub-assets, 2048 Cycles PBR B<->R)
            CloseUpHeroAtlasMat("CAMPUS2_RealArchKit", hasR: true, microProfile: 2, microStrength: 0.30f, microScale: 68f, bump: 0.82f, ao: 0.92f, inkSpec: 0.12f);
            // DEC-WORLD-13 Vietnamese 2005 Hospital Identity Kits (24 sub-assets across 3 atlases, 2048 Cycles PBR B<->R)
            CloseUpHeroAtlasMat("CAMPUS2_RealVN2005Ward", hasR: true, microProfile: 0, microStrength: 0.30f, microScale: 68f, bump: 0.80f, ao: 0.92f, inkSpec: 0.12f);
            CloseUpHeroAtlasMat("CAMPUS2_RealVN2005Office", hasR: true, microProfile: 2, microStrength: 0.28f, microScale: 72f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            CloseUpHeroAtlasMat("CAMPUS2_RealVN2005Arch", hasR: true, microProfile: 2, microStrength: 0.28f, microScale: 70f, bump: 0.80f, ao: 0.92f, inkSpec: 0.14f);
            foreach (string intAsset in new[]
            {
                "WashSink", "SoapAndTowel", "PedalBin", "WaterStation", "OverbedTable", "BedsideThings",
                "PrepCabinet", "ClinicalSupplies", "ToiletFittings", "ToiletPaper", "GrabRail",
                "StockShelf", "StockCartons", "LinenCart", "LinenBag"
            })
            {
                CloseUpHeroAtlasMat("CAMPUS2_Int" + intAsset, hasR: true, microProfile: 2, microStrength: 0.30f, microScale: 74f, bump: 0.82f, ao: 0.92f, inkSpec: 0.14f);
            }

            // Clean weathered structural concrete alias pointing to dedicated ExteriorConcreteR PBR set (zero spotted terrazzo!)
            materials["ExteriorConcrete"] = Mat("ExteriorConcreteR");
            // Dry operational 2005 street asphalt (avoids turning outer street into square paving tiles in Layer B!)
            Lit("CH01_AsphaltDryB", 1.18f, 1.16f, 1.10f, maps: "WetAsphalt", tint: true, bump: 0.44f, ao: 0.74f);
            Mat("CH01_AsphaltDryB").SetFloat("_Smoothness", 0.24f);
            EditorUtility.SetDirty(Mat("CH01_AsphaltDryB"));

            // Calibrated Dual-Layer Clinical CRT Patient Monitor (matte phosphor CRT in B <-> dim standby in R; zero point-light glare!)
            Lit("MonitorScreen", 1f, 1f, 1f, smooth: 0.24f);
            Lit("MonitorScreenR", 0.72f, 0.76f, 0.74f, smooth: 0.22f);
            Lit("XRayFilmMat", 1f, 1f, 1f, smooth: 0.26f);
            Lit("XRayFilmMatR", 0.36f, 0.42f, 0.44f, smooth: 0.24f);
            if (art)
            {
                Mat("MonitorScreen").SetTexture("_BaseMap", Tex("MonitorECG"));
                Mat("MonitorScreen").SetTexture("_EmissionMap", Tex("MonitorECG"));
                Mat("MonitorScreen").SetColor("_EmissionColor", new Color(0.56f, 0.96f, 0.78f) * 1.12f);
                Mat("MonitorScreen").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("MonitorScreen"));

                Mat("MonitorScreenR").SetTexture("_BaseMap", Tex("MonitorECG_R"));
                Mat("MonitorScreenR").SetTexture("_EmissionMap", Tex("MonitorECG_R"));
                Mat("MonitorScreenR").SetColor("_EmissionColor", new Color(0.28f, 0.64f, 0.52f) * 0.42f);
                Mat("MonitorScreenR").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("MonitorScreenR"));

                Mat("XRayFilmMat").SetTexture("_BaseMap", Tex("XRayChestFilm"));
                Mat("XRayFilmMat").SetTexture("_EmissionMap", Tex("XRayChestFilm"));
                Mat("XRayFilmMat").SetColor("_EmissionColor", new Color(0.84f, 0.94f, 0.96f) * 1.42f);
                Mat("XRayFilmMat").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("XRayFilmMat"));

                Mat("XRayFilmMatR").SetTexture("_BaseMap", Tex("XRayChestFilm"));
                Mat("XRayFilmMatR").SetTexture("_EmissionMap", Tex("XRayChestFilm"));
                Mat("XRayFilmMatR").SetColor("_EmissionColor", new Color(0.18f, 0.28f, 0.32f) * 0.22f);
                Mat("XRayFilmMatR").EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(Mat("XRayFilmMatR"));
            }

            // M2-C High-Fidelity Digital Human URP 17.3 Forward+ Materials (Lan, Bé An, Gatekeeper)
            var dhSkinShader = Shader.Find("CTCC/DigitalHumanSkin");
            var dhEyeShader = Shader.Find("CTCC/DigitalHumanEye");
            var dhHairShader = Shader.Find("CTCC/DigitalHumanHair");
            var dhFabricShader = Shader.Find("CTCC/DigitalHumanFabric");
            var appHumanShader = Shader.Find("CTCC/ApparitionHuman");

            Material MakeSkinMat(string name, string prefix, float sss, float backScatter, float spec, float detailScale, float bump)
            {
                if (dhSkinShader != null && art)
                {
                    var m = MaterialAsset(name, dhSkinShader);
                    m.SetTexture("_BaseMap", Tex(prefix + "_Color"));
                    m.SetTexture("_BumpMap", Tex(prefix + "_Normal"));
                    m.SetTexture("_DetailNormalMap", Tex("SkinMicroPore_Normal"));
                    m.SetTexture("_MaskMap", Tex(prefix + "_Mask"));
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_BumpScale", bump);
                    m.SetFloat("_DetailTiling", 14.0f);
                    m.SetFloat("_DetailScale", detailScale);
                    m.SetFloat("_DetailFadeDist", 2.8f);
                    m.SetFloat("_SmoothnessScale", 0.90f);
                    m.SetFloat("_OcclusionStrength", 0.72f);
                    m.SetColor("_SSSColor", new Color(0.86f, 0.24f, 0.14f, 1f));
                    m.SetFloat("_SSSStrength", sss);
                    m.SetFloat("_BackScatter", backScatter);
                    m.SetFloat("_SpecIntensity", spec);
                    EditorUtility.SetDirty(m);
                    return m;
                }
                return Lit(name, 1f, 1f, 1f, maps: prefix, bump: 0.22f, ao: 0.65f);
            }

            Material MakeFabricMat(string name, string prefix, Color tint, float sheen, float bump, float tile = 1.6f)
            {
                if (dhFabricShader != null && art)
                {
                    var m = MaterialAsset(name, dhFabricShader);
                    if (!string.IsNullOrEmpty(prefix))
                    {
                        m.SetTexture("_BaseMap", Tex(prefix + "_Color"));
                        m.SetTexture("_BumpMap", Tex(prefix + "_Normal"));
                        m.SetTexture("_MaskMap", Tex(prefix + "_Mask"));
                        m.SetTextureScale("_BaseMap", new Vector2(tile, tile));
                        m.SetTextureScale("_BumpMap", new Vector2(tile, tile));
                        m.SetTextureScale("_MaskMap", new Vector2(tile, tile));
                    }
                    m.SetColor("_BaseColor", tint);
                    m.SetFloat("_BumpScale", bump);
                    m.SetFloat("_SmoothnessScale", 0.62f);
                    m.SetFloat("_OcclusionStrength", 0.78f);
                    m.SetColor("_SheenColor", new Color(0.92f, 0.93f, 0.90f, 1f));
                    m.SetFloat("_SheenIntensity", sheen);
                    m.SetFloat("_SheenRoughness", 0.56f);
                    EditorUtility.SetDirty(m);
                    return m;
                }
                return string.IsNullOrEmpty(prefix)
                    ? Lit(name, tint.r, tint.g, tint.b, smooth: 0.18f)
                    : Lit(name, tint.r, tint.g, tint.b, maps: prefix, bump: 0.30f, ao: 0.72f);
            }

            Material MakeHairMat(string name, string colorKey, string normKey, string flowKey, float cutoff, float specInt)
            {
                if (dhHairShader != null && art)
                {
                    var m = MaterialAsset(name, dhHairShader);
                    m.SetTexture("_BaseMap", Tex(colorKey));
                    if (!string.IsNullOrEmpty(normKey)) m.SetTexture("_BumpMap", Tex(normKey));
                    if (!string.IsNullOrEmpty(flowKey)) m.SetTexture("_FlowMap", Tex(flowKey));
                    m.SetColor("_BaseColor", Color.white);
                    m.SetFloat("_BumpScale", 0.55f);
                    m.SetFloat("_Cutoff", cutoff);
                    m.SetColor("_SpecColorPrimary", new Color(0.76f, 0.68f, 0.62f, 1f));
                    m.SetColor("_SpecColorSecondary", new Color(0.48f, 0.30f, 0.19f, 1f));
                    m.SetFloat("_SpecPowerPrimary", 84f);
                    m.SetFloat("_SpecPowerSecondary", 30f);
                    m.SetFloat("_SpecIntensity", specInt);
                    m.SetFloat("_BackScatter", 0.24f);
                    EditorUtility.SetDirty(m);
                    return m;
                }
                return Lit(name, 0.06f, 0.05f, 0.045f, smooth: 0.35f, twoSided: true);
            }

            // Skin (Lan, An, Gatekeeper, Minh FP Hand)
            MakeSkinMat("LanSkin", "LanSkin", sss: 0.44f, backScatter: 0.18f, spec: 0.50f, detailScale: 0.32f, bump: 0.72f);
            MakeSkinMat("AnSkin", "AnSkin", sss: 0.62f, backScatter: 0.28f, spec: 0.62f, detailScale: 0.24f, bump: 0.62f);
            MakeSkinMat("GatekeeperSkin", "GatekeeperSkin", sss: 0.03f, backScatter: 0.01f, spec: 0.08f, detailScale: 0.45f, bump: 0.95f);
            var minhSkin = MakeSkinMat("MinhHandSkin", "MinhHandSkin", sss: 0.52f, backScatter: 0.22f, spec: 0.58f, detailScale: 0.36f, bump: 0.92f);
            if (minhSkin != null && minhSkin.HasProperty("_DetailTiling"))
            {
                minhSkin.SetFloat("_DetailTiling", 24.0f);
                EditorUtility.SetDirty(minhSkin);
            }

            // Anatomical Eyes (Cornea IOR 1.376 parallax refraction + anterior chamber caustics + wet tear-film catchlight)
            if (dhEyeShader != null && art)
            {
                var eyeM = MaterialAsset("LanEye", dhEyeShader);
                eyeM.SetTexture("_BaseMap", Tex("LanEye_Color"));
                eyeM.SetTexture("_BumpMap", Tex("LanEye_Normal"));
                eyeM.SetColor("_BaseColor", Color.white);
                eyeM.SetFloat("_BumpScale", 0.72f);
                eyeM.SetFloat("_IrisRadius", 0.122f);
                eyeM.SetFloat("_RefractionDepth", 0.015f);
                eyeM.SetColor("_CausticTint", new Color(0.70f, 0.40f, 0.19f, 1f));
                eyeM.SetFloat("_CausticStrength", 1.15f);
                eyeM.SetFloat("_CorneaRoughness", 0.028f);
                eyeM.SetFloat("_CorneaSpecIntensity", 1.48f);
                eyeM.SetFloat("_LimbalDarkening", 0.36f);
                EditorUtility.SetDirty(eyeM);

                // P0-2 Dedicated Gatekeeper Sunken Shadow Eye (eliminates bright glowing white eyes in dark corridors!)
                var gkEyeM = MaterialAsset("GatekeeperEye", dhEyeShader);
                gkEyeM.SetTexture("_BaseMap", Tex("GatekeeperEye_Color"));
                gkEyeM.SetTexture("_BumpMap", Tex("LanEye_Normal"));
                gkEyeM.SetColor("_BaseColor", new Color(0.26f, 0.25f, 0.24f, 1f));
                gkEyeM.SetFloat("_BumpScale", 0.25f);
                gkEyeM.SetFloat("_IrisRadius", 0.135f);
                gkEyeM.SetFloat("_RefractionDepth", 0.004f);
                gkEyeM.SetColor("_CausticTint", new Color(0.12f, 0.10f, 0.09f, 1f));
                gkEyeM.SetFloat("_CausticStrength", 0.05f);
                gkEyeM.SetFloat("_CorneaRoughness", 0.44f);
                gkEyeM.SetFloat("_CorneaSpecIntensity", 0.08f);
                gkEyeM.SetFloat("_LimbalDarkening", 0.68f);
                EditorUtility.SetDirty(gkEyeM);
            }
            else
            {
                Lit("LanEye", 0.85f, 0.84f, 0.82f, smooth: 0.92f);
                Lit("GatekeeperEye", 0.10f, 0.10f, 0.10f, smooth: 0.16f);
            }

            // Oral cavity (Teeth & Tongue)
            var teethM = Lit("LanTeeth", 1f, 1f, 1f, smooth: 0.76f);
            if (art) { teethM.SetTexture("_BaseMap", Tex("LanTeeth_Color")); EditorUtility.SetDirty(teethM); }
            var tongueM = Lit("LanTongue", 1f, 1f, 1f, smooth: 0.62f);
            if (art) { tongueM.SetTexture("_BaseMap", Tex("LanTongue_Color")); EditorUtility.SetDirty(tongueM); }

            // Hair, Eyebrows & Eyelashes (Anisotropic Kajiya-Kay dual-pass — lush dense dark crown, soft silky specular!)
            MakeHairMat("LanHairCard", "LanHair_Color", "LanHair_Normal", "LanHair_Flow", cutoff: 0.14f, specInt: 0.22f);
            MakeHairMat("AnHairCard", "AnHair_Color", "AnHair_Normal", "AnHair_Flow", cutoff: 0.44f, specInt: 0.18f);
            MakeHairMat("GatekeeperHairCard", "GatekeeperHair_Color", "GatekeeperHair_Normal", "GatekeeperHair_Flow", cutoff: 0.44f, specInt: 0.14f);
            MakeHairMat("LanEyebrow", "LanEyebrow_Color", null, null, cutoff: 0.38f, specInt: 0.05f);
            MakeHairMat("LanEyelash", "LanEyelash_Color", null, null, cutoff: 0.45f, specInt: 0.04f);

            // Cloth-Simulated Garments (Charlie microfiber sheen + close-range woven poplin detail)
            MakeFabricMat("NurseBlouse", "NurseBlouse", new Color(.94f, .94f, .92f), sheen: 0.16f, bump: 0.91f, tile: 1.6f);
            if (art) SetLanPortraitMaterials(Mat("LanSkin"), Mat("LanEye"), Mat("LanEyelash"));
            MakeFabricMat("NurseTrim", null, new Color(0.56f, 0.72f, 0.74f, 1f), sheen: 0.22f, bump: 0.40f, tile: 1.0f);
            MakeFabricMat("DarkTrouser", "DarkTrouser", Color.white, sheen: 0.22f, bump: 0.82f, tile: 1.5f);
            MakeFabricMat("CharredBlouse", "CharredBlouse", Color.white, sheen: 0.12f, bump: 1.05f, tile: 1.4f);
            MakeFabricMat("AnCotton", "AnCotton", Color.white, sheen: 0.28f, bump: 0.65f, tile: 1.4f);
            MakeFabricMat("MinhSleeve", "MinhSleeve", Color.white, sheen: 0.28f, bump: 0.98f, tile: 1.0f);

            // DEC-V39 Close-Up Signing Tools (2005 Vietnamese Ballpoint Pen & Hospital Rubber Stamp)
            var closeUpPropShader = art ? (Shader.Find("CTCC/CloseUpHeroPBR") ?? Shader.Find("Universal Render Pipeline/Lit")) : Shader.Find("Universal Render Pipeline/Lit");
            Material MakeCloseUpPropMat(string key, Color col, float metal, float smooth, int profile, float microStr, float microScale)
            {
                var m = MaterialAsset(key, closeUpPropShader);
                m.SetColor("_BaseColor", col);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                if (closeUpPropShader != null && closeUpPropShader.name == "CTCC/CloseUpHeroPBR")
                {
                    m.SetFloat("_BumpScale", 0.35f);
                    m.SetFloat("_OcclusionStrength", 0.80f);
                    m.SetFloat("_MicroProfile", profile);
                    m.SetFloat("_MicroStrength", microStr);
                    m.SetFloat("_MicroScale", microScale);
                    m.SetFloat("_MicroFadeStart", 0.9f);
                    m.SetFloat("_MicroFadeEnd", 2.0f);
                    m.SetFloat("_CavityStrength", 0.14f);
                    m.SetFloat("_InkSpecBoost", 0.10f);
                }
                EditorUtility.SetDirty(m);
                return m;
            }
            MakeCloseUpPropMat("PenBarrel", new Color(0.08f, 0.14f, 0.26f, 1f), 0.04f, 0.66f, 2, 0.30f, 92f);
            MakeCloseUpPropMat("PenBrass", new Color(0.78f, 0.63f, 0.35f, 1f), 0.88f, 0.72f, 3, 0.34f, 110f);
            MakeCloseUpPropMat("PenSteelTip", new Color(0.80f, 0.82f, 0.85f, 1f), 0.94f, 0.78f, 3, 0.28f, 120f);
            MakeCloseUpPropMat("StampWood", new Color(0.30f, 0.15f, 0.085f, 1f), 0.0f, 0.56f, 0, 0.44f, 78f);
            MakeCloseUpPropMat("StampBrass", new Color(0.74f, 0.58f, 0.32f, 1f), 0.86f, 0.68f, 3, 0.36f, 105f);
            MakeCloseUpPropMat("StampRubber", new Color(0.46f, 0.085f, 0.080f, 1f), 0.0f, 0.38f, 2, 0.40f, 95f);
            // DEC-V48-MINH-HANDS-AAA-01: Vintage brushed-steel & stitched espresso leather dress watch (Left wrist)
            MakeCloseUpPropMat("MinhWatchSteel", new Color(0.76f, 0.78f, 0.80f, 1f), 0.92f, 0.78f, 3, 0.30f, 128f);
            MakeCloseUpPropMat("MinhWatchLeather", new Color(0.20f, 0.115f, 0.072f, 1f), 0.0f, 0.42f, 0, 0.44f, 96f);
            MakeCloseUpPropMat("MinhWatchDial", new Color(0.085f, 0.105f, 0.138f, 1f), 0.14f, 0.86f, 2, 0.14f, 110f);

            // Clinical Footwear, ID Badge, Hair Clip & Watch Trim
            Lit("ClinicalShoe", 1f, 1f, 1f, maps: "ClinicalShoe", bump: 0.52f, ao: 0.78f);
            var badgeM = Lit("LanBadge", 1f, 1f, 1f, smooth: 0.39f);
            if (art) { badgeM.SetTexture("_BaseMap", Tex("LanBadge")); EditorUtility.SetDirty(badgeM); }
            materials["LanBadgeMat"] = badgeM;
            Lit("MetalTrim", 0.74f, 0.76f, 0.78f, metal: 0.86f, smooth: 0.68f);
            // Keep line 61 Ceramic-textured EnamelBlue; calibrate matte worn Vietnamese honeycomb rubber ivory-ochre
            Lit("SlipperYellow", 0.76f, 0.70f, 0.49f, smooth: 0.22f);

            // Legacy compatibility aliases (if old FBX slots still referenced before scaling An/Gatekeeper)
            Lit("LanLip", 0.60f, 0.34f, 0.31f, smooth: 0.42f);
            materials["LanHair"] = Mat("LanHairCard");
            Lit("LanEyeWhite", 0.88f, 0.86f, 0.84f, smooth: 0.82f);
            Lit("LanIris", 0.14f, 0.09f, 0.06f, smooth: 0.88f);
            Lit("ObscuredFace", 1f, 1f, 1f, maps: "ObscuredFace", bump: 0.28f, ao: 0.85f);

            // Bé An Per-Slot Human-Beneath-Apparition Materials (preserves real child skin/hair/clothes/slippers!)
            Material MakeApparitionHumanMat(string name, string colorKey, string normKey, string maskKey, Color tint, float cutoff = 0f, float rimStr = 0.32f)
            {
                if (appHumanShader != null && art)
                {
                    var m = MaterialAsset(name, appHumanShader);
                    if (!string.IsNullOrEmpty(colorKey)) m.SetTexture("_BaseMap", Tex(colorKey));
                    if (!string.IsNullOrEmpty(normKey)) m.SetTexture("_BumpMap", Tex(normKey));
                    if (!string.IsNullOrEmpty(maskKey)) m.SetTexture("_MaskMap", Tex(maskKey));
                    m.SetColor("_BaseColor", tint);
                    m.SetFloat("_BumpScale", 0.68f);
                    m.SetFloat("_Cutoff", cutoff);
                    m.SetColor("_RimColor", new Color(0.76f, 0.90f, 0.88f, 1f));
                    m.SetFloat("_RimPower", 3.15f);
                    m.SetFloat("_RimStrength", rimStr);
                    m.SetFloat("_Desaturate", 0.12f);
                    m.SetFloat("_Alpha", 0f);
                    EditorUtility.SetDirty(m);
                    return m;
                }
                return Mat("AnCotton");
            }

            MakeApparitionHumanMat("AnSkin_Apparition", "AnSkin_Color", "AnSkin_Normal", "AnSkin_Mask", Color.white, 0f, 0.18f);
            MakeApparitionHumanMat("AnCotton_Apparition", "AnCotton_Color", "AnCotton_Normal", "AnCotton_Mask", Color.white, 0f, 0.18f);
            MakeApparitionHumanMat("AnHair_Apparition", "AnHair_Color", "AnHair_Normal", null, Color.white, 0.42f, 0.26f);
            MakeApparitionHumanMat("AnEye_Apparition", "LanEye_Color", "LanEye_Normal", null, Color.white, 0f, 0.18f);
            MakeApparitionHumanMat("AnTeeth_Apparition", "LanTeeth_Color", null, null, Color.white, 0f, 0.05f);
            MakeApparitionHumanMat("AnTongue_Apparition", "LanTongue_Color", null, null, Color.white, 0f, 0.03f);
            MakeApparitionHumanMat("AnEyebrow_Apparition", "LanEyebrow_Color", null, null, Color.white, 0.34f, 0.15f);
            MakeApparitionHumanMat("AnEyelash_Apparition", "LanEyelash_Color", null, null, Color.white, 0.34f, 0.15f);
            MakeApparitionHumanMat("AnSlipper_Apparition", null, null, null, new Color(0.88f, 0.72f, 0.24f, 1f), 0f, 0.28f);

            var appShader = Shader.Find("CTCC/ApparitionSoft");
            if (appShader != null)
            {
                var appMat = MaterialAsset("AnApparitionMat", appShader);
                appMat.SetColor("_BaseColor", new Color(0.76f, 0.88f, 0.86f, 1f));
                appMat.SetColor("_RimColor", new Color(0.72f, 0.96f, 0.92f, 1f));
                appMat.SetFloat("_RimPower", 2.35f);
                appMat.SetFloat("_Alpha", 0f);
                EditorUtility.SetDirty(appMat);
            }
            else
            {
                materials["AnApparitionMat"] = Mat("AnCotton");
            }

            Lit("Exterior", 0.58f, 0.60f, 0.58f, maps: "PlasterR", tint: true, bump: 0.48f, ao: 0.82f);
            Lit("Bay", 0.85f, 0.90f, 0.84f, maps: "DadoB", tint: true, bump: 0.25f, ao: 0.68f);
            Lit("Bark", 1f, 1f, 1f, maps: "Bark", bump: 0.95f, ao: 0.90f);
            Lit("Black", 0.055f, 0.062f, 0.060f, smooth: 0.30f);

            // Dusty interior cabinet & window glass: low specular reflectance so interior shelves show clearly!
            Lit("Glass", 0.18f, 0.24f, 0.22f, smooth: 0.42f, twoSided: true);
            Transparent(Mat("Glass"), new Color(0.18f, 0.24f, 0.22f, art ? 0.13f : 0.22f));
            // F-10: Smoked translucent architectural door/bridge glass (reads cleanly as glass, never opaque milky white!)
            Lit("FrostedGlass", 0.22f, 0.31f, 0.32f, smooth: 0.82f, twoSided: true);
            Transparent(Mat("FrostedGlass"), new Color(0.22f, 0.31f, 0.32f, 0.28f));
            Lit("SalineFluid", 0.76f, 0.86f, 0.88f, smooth: 0.82f, twoSided: true);
            Transparent(Mat("SalineFluid"), new Color(0.76f, 0.86f, 0.88f, 0.32f));

            // Organic feathered wet terrazzo floor sheen overlay (DampFloor alpha eliminates hard quad border!)
            var wetSheen = Lit("WetSheen", 0.16f, 0.22f, 0.24f, smooth: 0.90f);
            if (art) wetSheen.SetTexture("_BaseMap", Tex("DampFloor"));
            Transparent(wetSheen, new Color(0.22f, 0.30f, 0.32f, 0.48f));

            Lit("DeadTube", 0.46f, 0.50f, 0.48f, smooth: 0.76f);
            Lit("LiveTube", 0.88f, 0.95f, 0.87f, smooth: 0.72f);
            Mat("LiveTube").SetColor("_EmissionColor", new Color(0.72f, 0.95f, 0.83f) * 3.2f);
            Mat("LiveTube").EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(Mat("LiveTube"));

            if (art)
            {
                // Rain-streaked window glass shader (R 2012 monsoon + B 2005 realistic subtle interior glazing)
                var rainGlassShader = Shader.Find("CTCC/RainWindowGlass");
                if (rainGlassShader != null)
                {
                    var rg = MaterialAsset("RainGlassR", rainGlassShader);
                    rg.SetColor("_BaseColor", new Color(0.16f, 0.24f, 0.25f, 0.14f));
                    rg.SetColor("_SpecularColor", new Color(0.58f, 0.76f, 0.88f, 1f));
                    rg.SetFloat("_RainIntensity", 0.85f);
                    rg.SetFloat("_GrimeAmount", 0.42f);
                    rg.SetFloat("_StreakSpeed", 0.24f);
                    EditorUtility.SetDirty(rg);

                    var wgB = MaterialAsset("WindowGlassB", rainGlassShader);
                    wgB.SetColor("_BaseColor", new Color(0.14f, 0.22f, 0.23f, 0.16f));
                    wgB.SetColor("_SpecularColor", new Color(0.68f, 0.82f, 0.88f, 1f));
                    wgB.SetFloat("_RainIntensity", 0.04f);
                    wgB.SetFloat("_GrimeAmount", 0.26f);
                    wgB.SetFloat("_StreakSpeed", 0.06f);
                    EditorUtility.SetDirty(wgB);
                }
                else
                {
                    materials["RainGlassR"] = Mat("Glass");
                    materials["WindowGlassB"] = Mat("Glass");
                }

                // Sheer woven Vietnamese hospital mosquito-net tulle gauze shader (B 2005 clean ivory <-> R 2012 dusty yellowed)
                var tulleShader = Shader.Find("CTCC/HospitalTulle");
                if (tulleShader != null)
                {
                    var tb = MaterialAsset("TulleSheer", tulleShader);
                    tb.SetColor("_BaseColor", new Color(0.95f, 0.97f, 0.94f, 1f));
                    tb.SetColor("_SheenColor", new Color(0.99f, 1.0f, 0.98f, 1f));
                    tb.SetColor("_TransTint", new Color(0.88f, 0.94f, 0.90f, 1f));
                    tb.SetFloat("_MeshScale", 195f);
                    tb.SetFloat("_BaseAlpha", 0.26f);
                    tb.SetFloat("_EdgeAlpha", 0.76f);
                    tb.SetFloat("_FresnelPower", 2.15f);
                    tb.SetFloat("_SheenIntensity", 0.34f);
                    tb.SetFloat("_Translucency", 0.44f);
                    tb.SetFloat("_DustStain", 0.06f);
                    EditorUtility.SetDirty(tb);

                    var tr = MaterialAsset("TulleSheerR", tulleShader);
                    tr.SetColor("_BaseColor", new Color(0.76f, 0.75f, 0.68f, 1f));
                    tr.SetColor("_SheenColor", new Color(0.84f, 0.84f, 0.78f, 1f));
                    tr.SetColor("_TransTint", new Color(0.66f, 0.70f, 0.64f, 1f));
                    tr.SetFloat("_MeshScale", 195f);
                    tr.SetFloat("_BaseAlpha", 0.30f);
                    tr.SetFloat("_EdgeAlpha", 0.80f);
                    tr.SetFloat("_FresnelPower", 2.10f);
                    tr.SetFloat("_SheenIntensity", 0.22f);
                    tr.SetFloat("_Translucency", 0.32f);
                    tr.SetFloat("_DustStain", 0.42f);
                    EditorUtility.SetDirty(tr);
                }
                else
                {
                    Lit("TulleSheer", 0.92f, 0.94f, 0.91f, smooth: 0.12f, twoSided: true);
                    Transparent(Mat("TulleSheer"), new Color(0.92f, 0.94f, 0.91f, 0.36f));
                    materials["TulleSheerR"] = Mat("TulleSheer");
                }

                // Tropical courtyard tree, elephant-ear shrub, cascading vines, 3D moss & Areca palm/fern foliage shaders (DEC-WORLD-20 P1-5)
                var leafShader = Shader.Find("CTCC/TropicalFoliage");
                if (leafShader != null)
                {
                    void SetupFoliageMat(string matKey, string texStem, Color tint, float cutoff, float windSpeed, float windAmp,
                        float wet, float bump, float sss, Color sssCol, float canopyAo)
                    {
                        var fm = MaterialAsset(matKey, leafShader);
                        fm.SetTexture("_BaseMap", Tex(texStem + "_Color"));
                        if (File.Exists(Maps + texStem + "_Normal.png"))
                            fm.SetTexture("_BumpMap", Tex(texStem + "_Normal"));
                        if (File.Exists(Maps + texStem + "_Mask.png"))
                            fm.SetTexture("_MaskMap", Tex(texStem + "_Mask"));
                        fm.SetColor("_BaseColor", tint);
                        fm.SetFloat("_BumpScale", bump);
                        fm.SetFloat("_Cutoff", cutoff);
                        fm.SetFloat("_WindSpeed", windSpeed);
                        fm.SetFloat("_WindAmp", windAmp);
                        fm.SetFloat("_Wetness", wet);
                        fm.SetFloat("_SSSStrength", sss);
                        fm.SetColor("_SSSColor", sssCol);
                        fm.SetFloat("_CanopyAO", canopyAo);
                        EditorUtility.SetDirty(fm);
                    }

                    SetupFoliageMat("TropicalLeaf", "TropicalLeaf", new Color(0.84f, 0.94f, 0.78f, 1f),
                        0.38f, 1.65f, 0.058f, 0.64f, 0.92f, 0.56f, new Color(0.50f, 0.84f, 0.44f, 1f), 0.54f);
                    SetupFoliageMat("TropicalShrub", "TropicalShrub", new Color(0.86f, 0.96f, 0.82f, 1f),
                        0.34f, 1.45f, 0.044f, 0.72f, 0.96f, 0.62f, new Color(0.48f, 0.84f, 0.42f, 1f), 0.46f);
                    SetupFoliageMat("TropicalVine", "TropicalVine", new Color(0.82f, 0.92f, 0.76f, 1f),
                        0.36f, 1.85f, 0.068f, 0.68f, 0.95f, 0.54f, new Color(0.46f, 0.80f, 0.40f, 1f), 0.48f);
                    SetupFoliageMat("TropicalMoss", "TropicalMoss", new Color(0.82f, 0.92f, 0.74f, 1f),
                        0.28f, 0.45f, 0.006f, 0.30f, 1.15f, 0.24f, new Color(0.36f, 0.62f, 0.30f, 1f), 0.38f);
                    SetupFoliageMat("TropicalPalm", "TropicalPalm", new Color(0.85f, 0.95f, 0.80f, 1f),
                        0.35f, 1.55f, 0.072f, 0.66f, 0.92f, 0.66f, new Color(0.52f, 0.86f, 0.46f, 1f), 0.44f);
                }
                else
                {
                    Lit("TropicalLeaf", 0.18f, 0.29f, 0.19f, smooth: 0.42f, twoSided: true);
                    Lit("TropicalShrub", 0.17f, 0.33f, 0.18f, smooth: 0.48f, twoSided: true);
                    Lit("TropicalVine", 0.15f, 0.28f, 0.16f, smooth: 0.44f, twoSided: true);
                    Lit("TropicalMoss", 0.14f, 0.24f, 0.12f, smooth: 0.22f, twoSided: true);
                    Lit("TropicalPalm", 0.17f, 0.31f, 0.17f, smooth: 0.46f, twoSided: true);
                }

                foreach (string name in new[]
                {
                    "Room101", "Welcome", "Emergency", "Station", "FileA", "FileB", "FileC",
                    "Demolition", "Staff", "Store", "Socket1", "Socket2", "Socket3", "Socket4",
                    "F101", "F101_Back", "F101_SignedA", "F101_SignedB", "F101_SignedC",
                    "ObsCard", "ObsCard_Back", "Doc_Bed2Transfer", "Doc_Bed2Transfer_Back",
                    "Doc_Bed3Meds", "Doc_Bed3Meds_Back", "Doc_ShiftGuide", "Doc_ShiftGuide_Back",
                    "Doc_WardOverflow", "Doc_DutyRoster", "Doc_BayEnvelopeFront", "Doc_BayLetter", "Doc_BayLetter_Back",
                    "Doc_BayNote", "Doc_LanLetter2005", "Doc_LanLetter2005_Back", "Doc_Newspaper2005", "Doc_KeyCTag", "Doc_PhoneScreen",
                    "Sign_NursingAlcove",
                    "BedList", "Transfer", "Drawing", "WardRules", "ChartCard",
                    "Sign_EmergencyBox", "Sign_KhuBClosed", "Sign_ReceptionWindow", "Sign_HospitalGate",
                    "Calendar2005", "MonitorECG", "M31_KhuB", "M31_Kho", "M31_Service", "M31_Morgue",
                    "Sign_MainArch", "Sign_KB_Outpatient", "Sign_KC_Inpatient", "Sign_KD_Emergency",
                    "Sign_KE_Admin", "Sign_KF_Service", "Sign_NightGate", "Sign_AmbulanceGate",
                    "Sign_MorgueService", "Sign_CampusMap", "Sign_Pharmacy", "Sign_XRay",
                    "Sign_Ward102", "Sign_Ward201", "Sign_Ward202",
                    "Sign_KB_Registration", "Sign_KB_Lab", "Sign_KB_Clinics", "Sign_KD_Trauma",
                    "Sign_KD_XRayWarn", "Sign_KE_BriefingHall", "Sign_KF_OxygenWarn", "Sign_KF_Transformer",
                    "Sign_KF_Waste", "Sign_CourtyardCanteen", "Sign_B1_WingC_Warn", "Sign_B1_Morgue",
                    "Sign_LOC08_Director", "Sign_LOC07_Archive",
                    "Sign_PZ04_ScheduleBoard", "Sign_PZ04_WardStatusBoard", "Sign_HospitalBulletin",
                    "Doc_Ch05_PostedMap2005", "Doc_Ch05_AsBuilt2004_E05",
                    "Sign_Shop_1", "Sign_Shop_2", "Sign_Shop_3", "Sign_Shop_4",
                    "Sign_Shop_5", "Sign_Shop_6", "Sign_Shop_7", "Sign_Shop_8",
                    "Sign_Shop_9", "Sign_Shop_10", "Sign_Shop_11", "Sign_Shop_12",
                    "Sign_Shop_13", "Sign_Shop_14", "Sign_Shop_15", "Sign_Shop_16"
                })
                {
                    var m = Lit(name, 1f, 1f, 1f, smooth: name == "Sign_CampusMap" ? 0.04f : (name is "Room101" or "Welcome" or "Emergency" or "Sign_HospitalGate" or "Sign_ReceptionWindow" or "Sign_NursingAlcove" or "Sign_MainArch" or "Sign_KB_Outpatient" or "Sign_KC_Inpatient" ? 0.42f : 0.14f), twoSided: true);
                    m.SetTexture("_BaseMap", Tex(name));
                    m.SetColor("_BaseColor", name == "Sign_NursingAlcove" ? new Color(0.84f, 0.83f, 0.79f)
                        : name == "Sign_CampusMap" ? new Color(0.82f, 0.81f, 0.78f) : Color.white);
                    if (name == "Sign_EmergencyBox" || name == "Sign_KD_Emergency")
                    {
                        m.SetTexture("_EmissionMap", Tex(name));
                        m.SetColor("_EmissionColor", new Color(0.95f, 0.24f, 0.18f) * (name == "Sign_KD_Emergency" ? 2.15f : 1.85f));
                        m.EnableKeyword("_EMISSION");
                    }
                    EditorUtility.SetDirty(m);
                }

                foreach (string name in new[] { "DrawingPiece1", "DrawingPiece2", "DrawingPiece3", "ClockB", "ClockR", "CH01_PR01_Corner" })
                {
                    var m = Lit(name, 1f, 1f, 1f, smooth: 0.18f, twoSided: true);
                    m.SetTexture("_BaseMap", Tex(name));
                    Transparent(m, Color.white);
                }

                // True URP DBuffer Decal Projector materials (Base_Map + Normal_Map!)
                PrepareDecalMaterials();
                foreach (var pair in materials) BindSurfaceRelief(pair.Value, pair.Key);
                PrepareDressingDecals();
                foreach (var mat in DressingMaterials()) materials[mat.name] = mat;

                var beamShader = Shader.Find("CTCC/Window Light");
                if (beamShader == null) throw new InvalidOperationException("CTCC window beam shader missing");
                var beam = MaterialAsset("Beam", beamShader);
                beam.SetColor("_Tint", new Color(0.46f, 0.64f, 0.76f, 0.095f));
                beam.SetFloat("_MoteStrength", 0.45f);
                EditorUtility.SetDirty(beam);

                var beamFluorescent = MaterialAsset("BeamFluorescent", beamShader);
                beamFluorescent.SetColor("_Tint", new Color(0.72f, 0.84f, 0.74f, 0.030f));
                beamFluorescent.SetFloat("_MoteStrength", 0.28f);
                EditorUtility.SetDirty(beamFluorescent);

                var beamWarm = MaterialAsset("BeamWarm", beamShader);
                beamWarm.SetColor("_Tint", new Color(0.95f, 0.74f, 0.44f, 0.052f));
                beamWarm.SetFloat("_MoteStrength", 0.34f);
                EditorUtility.SetDirty(beamWarm);

                var beamCrimson = MaterialAsset("BeamCrimson", beamShader);
                beamCrimson.SetColor("_Tint", new Color(0.92f, 0.20f, 0.14f, 0.058f));
                beamCrimson.SetFloat("_MoteStrength", 0.32f);
                EditorUtility.SetDirty(beamCrimson);

                // Upgrade #6: Retain CTCC/InspectPaperRaking shader + reference material in standalone builds!
                var rakingShader = Shader.Find("CTCC/InspectPaperRaking");
                if (rakingShader != null)
                {
                    if (world != null) world.rakingPaperShader = rakingShader;
                    var rakingRef = MaterialAsset("InspectPaperRaking", rakingShader);
                    rakingRef.SetTexture("_BaseMap", Tex("ObsCard_Back"));
                    rakingRef.SetTexture("_IndentNormalMap", Tex("ObsCard_Back_Indent_Normal"));
                    rakingRef.SetTexture("_IndentMaskMap", Tex("ObsCard_Back_Indent_Mask"));
                    rakingRef.SetColor("_BaseColor", new Color(0.84f, 0.83f, 0.80f, 1f));
                    rakingRef.SetFloat("_IndentScale", 1.85f);
                    rakingRef.SetFloat("_RakingReveal", 0f);
                    EditorUtility.SetDirty(rakingRef);
                }

                // Retain CTCC/CloseUpHeroPBR shader + Profile 4 archival paper template in standalone builds for PhysicalInspector & DiegeticAn02Surface!
                var closeUpShader = Shader.Find("CTCC/CloseUpHeroPBR");
                if (world != null) world.closeUpHeroShader = closeUpShader;
                var inspectShader = closeUpShader ?? Shader.Find("Universal Render Pipeline/Lit");
                if (inspectShader != null)
                {
                    var inspectLit = MaterialAsset("InspectPaperLit", inspectShader);
                    inspectLit.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.83f, 1f));
                    inspectLit.SetFloat("_Smoothness", 0.06f);
                    inspectLit.SetFloat("_Metallic", 0f);
                    inspectLit.SetFloat("_Cull", 2f);
                    var fiber = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Resources/CTCC/PaperFiber_Normal.png");
                    if (fiber != null)
                    {
                        inspectLit.SetTexture("_BumpMap", fiber);
                        inspectLit.SetFloat("_BumpScale", 0.18f);
                        inspectLit.EnableKeyword("_NORMALMAP");
                    }
                    if (inspectShader == closeUpShader)
                    {
                        inspectLit.SetFloat("_MicroProfile", 4f);
                        inspectLit.SetFloat("_MicroStrength", 0.36f);
                        inspectLit.SetFloat("_MicroScale", 92f);
                        inspectLit.SetFloat("_MicroFadeStart", 0.9f);
                        inspectLit.SetFloat("_MicroFadeEnd", 2.2f);
                        inspectLit.SetFloat("_CavityStrength", 0.10f);
                        inspectLit.SetFloat("_InkSpecBoost", 0.24f);
                        inspectLit.SetFloat("_OcclusionStrength", 0.65f);
                    }
                    EditorUtility.SetDirty(inspectLit);
                    if (world != null) world.inspectPaperTemplate = inspectLit;
                }

                // Upgraded Real-Life 3D Envelope & Contained Objects CloseUpHeroPBR Materials (CTCC_PROP_EnvelopeInteractive & CTCC_PROP_WingCKey)
                void EnvHeroMat(string key, string baseTex, string normTex, string maskTex, Color tint,
                    int profile = 4, float metal = 0f, float smooth = 0.08f, float bump = 0.58f, float inkSpec = 0.18f, float microStr = 0.30f)
                {
                    var sh = closeUpShader ?? Shader.Find("Universal Render Pipeline/Lit");
                    var m = MaterialAsset(key, sh);
                    m.SetColor("_BaseColor", tint);
                    if (!string.IsNullOrEmpty(baseTex)) m.SetTexture("_BaseMap", Tex(baseTex));
                    if (!string.IsNullOrEmpty(normTex) && File.Exists(Maps + normTex + ".png"))
                    {
                        m.SetTexture("_BumpMap", Tex(normTex));
                        m.SetFloat("_BumpScale", bump);
                        m.EnableKeyword("_NORMALMAP");
                    }
                    else
                    {
                        m.SetFloat("_BumpScale", 0f);
                    }
                    bool hasMask = !string.IsNullOrEmpty(maskTex) && File.Exists(Maps + maskTex + ".png");
                    if (hasMask)
                    {
                        m.SetTexture("_MetallicGlossMap", Tex(maskTex));
                        m.SetFloat("_Metallic", 1.0f);
                        m.SetFloat("_Smoothness", 1.0f);
                        m.SetFloat("_OcclusionStrength", 0.82f);
                    }
                    else
                    {
                        m.SetFloat("_Metallic", metal);
                        m.SetFloat("_Smoothness", smooth);
                        m.SetFloat("_OcclusionStrength", 0.65f);
                    }
                    m.SetFloat("_Cull", 2f);
                    if (sh == closeUpShader)
                    {
                        m.SetFloat("_MicroProfile", profile);
                        m.SetFloat("_MicroStrength", microStr);
                        m.SetFloat("_MicroScale", profile == 3 ? 72f : 90f);
                        m.SetFloat("_MicroFadeStart", 0.90f);
                        m.SetFloat("_MicroFadeEnd", 2.20f);
                        m.SetFloat("_CavityStrength", 0.12f);
                        m.SetFloat("_InkSpecBoost", inkSpec);
                    }
                    EditorUtility.SetDirty(m);
                }

                EnvHeroMat("EnvKraftFront", "Doc_BayEnvelopeFront", "Doc_BayEnvelopeFront_Normal", "Doc_BayEnvelopeFront_Mask",
                    new Color(0.88f, 0.87f, 0.84f, 1f), profile: 4, bump: 0.62f, inkSpec: 0.20f, microStr: 0.34f);
                EnvHeroMat("EnvKraftBack", "Doc_BayEnvelopeBack", "Doc_BayEnvelopeBack_Normal", "Doc_BayEnvelopeBack_Mask",
                    new Color(0.88f, 0.87f, 0.84f, 1f), profile: 4, bump: 0.66f, inkSpec: 0.14f, microStr: 0.34f);
                EnvHeroMat("EnvKraftFlapOuter", "Doc_BayEnvelopeFlap", "Doc_BayEnvelopeFlap_Normal", "Doc_BayEnvelopeFlap_Mask",
                    new Color(0.88f, 0.87f, 0.84f, 1f), profile: 4, bump: 0.62f, inkSpec: 0.12f, microStr: 0.34f);
                EnvHeroMat("EnvKraftFlapInner", "Doc_BayEnvelopeFlapInner", "Doc_BayEnvelopeFlapInner_Normal", "Doc_BayEnvelopeFlapInner_Mask",
                    new Color(0.90f, 0.89f, 0.85f, 1f), profile: 4, bump: 0.56f, inkSpec: 0.18f, microStr: 0.32f);
                EnvHeroMat("EnvKraftInterior", null, null, null,
                    new Color(0.32f, 0.25f, 0.18f, 1f), profile: 4, metal: 0f, smooth: 0.05f, bump: 0f, inkSpec: 0f, microStr: 0.28f);
                EnvHeroMat("EnvClaspButton", null, null, null,
                    new Color(0.46f, 0.13f, 0.12f, 1f), profile: 4, metal: 0f, smooth: 0.14f, bump: 0f, inkSpec: 0f, microStr: 0.34f);
                EnvHeroMat("EnvBrassHardware", null, null, null,
                    new Color(0.76f, 0.61f, 0.32f, 1f), profile: 3, metal: 0.86f, smooth: 0.58f, bump: 0f, inkSpec: 0f, microStr: 0.26f);
                EnvHeroMat("EnvClaspTwine", null, null, null,
                    new Color(0.84f, 0.79f, 0.68f, 1f), profile: 4, metal: 0f, smooth: 0.06f, bump: 0f, inkSpec: 0f, microStr: 0.36f);
                EnvHeroMat("EnvIronKey", null, "MetalOld_Normal", null,
                    new Color(0.30f, 0.31f, 0.33f, 1f), profile: 3, metal: 0.88f, smooth: 0.46f, bump: 0.44f, inkSpec: 0f, microStr: 0.32f);
                EnvHeroMat("EnvDocBayNote", "Doc_BayNote", "Doc_BayNote_Normal", null,
                    new Color(0.84f, 0.83f, 0.79f, 1f), profile: 4, metal: 0f, smooth: 0.06f, bump: 0.52f, inkSpec: 0.20f, microStr: 0.28f);
                EnvHeroMat("EnvDocLanLetter", "Doc_LanLetter2005", "Doc_LanLetter2005_Normal", null,
                    new Color(0.84f, 0.83f, 0.79f, 1f), profile: 4, metal: 0f, smooth: 0.06f, bump: 0.52f, inkSpec: 0.20f, microStr: 0.28f);
                EnvHeroMat("EnvDocNewspaper", "Doc_Newspaper2005", "Doc_Newspaper2005_Normal", null,
                    new Color(0.82f, 0.80f, 0.75f, 1f), profile: 4, metal: 0f, smooth: 0.04f, bump: 0.56f, inkSpec: 0.12f, microStr: 0.34f);
                EnvHeroMat("EnvDocKeyCTagFront", "Doc_KeyCTag", "Doc_KeyCTag_Normal", "Doc_KeyCTag_Mask",
                    new Color(0.88f, 0.86f, 0.81f, 1f), profile: 4, bump: 0.52f, inkSpec: 0.20f, microStr: 0.30f);
                EnvHeroMat("EnvDocKeyCTagBack", "Doc_KeyCTag_Back", "Doc_KeyCTag_Normal", null,
                    new Color(0.86f, 0.84f, 0.79f, 1f), profile: 4, metal: 0f, smooth: 0.08f, bump: 0.42f, inkSpec: 0.12f, microStr: 0.30f);
            }
        }

        private static bool IsTextBearingTexture(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            return fileName.StartsWith("Doc_", StringComparison.Ordinal)
                || fileName.StartsWith("F101", StringComparison.Ordinal)
                || fileName.StartsWith("ObsCard", StringComparison.Ordinal)
                || fileName.StartsWith("Calendar2005", StringComparison.Ordinal)
                || fileName.StartsWith("BedList", StringComparison.Ordinal)
                || fileName.StartsWith("WardRules", StringComparison.Ordinal)
                || fileName.StartsWith("ChartCard", StringComparison.Ordinal)
                || fileName.StartsWith("Clock", StringComparison.Ordinal)
                || fileName.StartsWith("Welcome", StringComparison.Ordinal)
                || fileName.StartsWith("Room101", StringComparison.Ordinal)
                || fileName.StartsWith("Emergency", StringComparison.Ordinal)
                || fileName.StartsWith("Station", StringComparison.Ordinal)
                || fileName.StartsWith("Demolition", StringComparison.Ordinal)
                || fileName.StartsWith("Staff", StringComparison.Ordinal)
                || fileName.StartsWith("Store", StringComparison.Ordinal)
                || fileName.StartsWith("M31_", StringComparison.Ordinal)
                || fileName.StartsWith("Sign_", StringComparison.Ordinal)
                || fileName.StartsWith("LanBadge", StringComparison.Ordinal)
                || fileName.StartsWith("Transfer", StringComparison.Ordinal)
                || fileName.StartsWith("Drawing", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_Notices", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_RosterBoard", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_DutyBook", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_DeskProps", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_WallClock", StringComparison.Ordinal)
                || fileName.StartsWith("LOC01_DirectoryBoard", StringComparison.Ordinal)
                || fileName.StartsWith("HALL_FloorMap", StringComparison.Ordinal)
                || fileName.StartsWith("HALL_BladeSign", StringComparison.Ordinal)
                || fileName.StartsWith("STAFF_BedBoard", StringComparison.Ordinal)
                || fileName.StartsWith("STAFF_NursingDesk", StringComparison.Ordinal)
                || fileName.StartsWith("MonitorECG", StringComparison.Ordinal)
                || fileName.StartsWith("XRayChestFilm", StringComparison.Ordinal)
                || fileName.StartsWith("LOC02_InfoCabinet", StringComparison.Ordinal)
                || fileName.StartsWith("CAMPUS_Ambulance", StringComparison.Ordinal)
                || fileName.StartsWith("CAMPUS_Shophouse", StringComparison.Ordinal)
                || fileName.StartsWith("CAMPUS2_Real", StringComparison.Ordinal)
                || fileName.StartsWith("CAMPUS2_Int", StringComparison.Ordinal)
                || fileName.StartsWith("URBAN_", StringComparison.Ordinal);
        }

        private void ConfigureAssetImporters()
        {
            foreach (var f in Directory.GetFiles(Maps, "*.png"))
            {
                string path = f.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (ConfigureReliefMap(importer, fileName)) continue;

                // Dedicated Spotlight Light Cookie import (e.g. WindowGrateCookie_R.png — grayscale -> URP cookie alpha!)
                if (fileName.Contains("Cookie", StringComparison.Ordinal))
                {
                    if (importer.textureType == TextureImporterType.Cookie &&
                        importer.alphaSource == TextureImporterAlphaSource.FromGrayScale &&
                        importer.wrapMode == TextureWrapMode.Clamp &&
                        !importer.mipmapEnabled && !importer.streamingMipmaps)
                        continue;
                    importer.textureType = TextureImporterType.Cookie;
                    importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                    importer.sRGBTexture = false;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.mipmapEnabled = false;
                    importer.streamingMipmaps = false;
                    importer.maxTextureSize = 512;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                    continue;
                }

                bool normal = path.EndsWith("_Normal.png", StringComparison.Ordinal);
                bool linearData = path.EndsWith("_Mask.png", StringComparison.Ordinal) ||
                                  path.EndsWith("_Flow.png", StringComparison.Ordinal);
                bool repeat = path.EndsWith("_Color.png", StringComparison.Ordinal) || normal || linearData;
                bool leafOrHairAlpha = path.EndsWith("TropicalLeaf_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("TropicalShrub_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("TropicalVine_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("TropicalMoss_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("TropicalPalm_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("HairCards_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("LanHair_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("AnHair_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("GatekeeperHair_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("LanEyebrow_Color.png", StringComparison.Ordinal) ||
                                       path.EndsWith("LanEyelash_Color.png", StringComparison.Ordinal);
                string family = fileName.Split('_')[0];
                bool textBearing = !normal && !linearData && IsTextBearingTexture(fileName);
                bool chapterDetailDecal = fileName.StartsWith("CH01_PavementRepair", StringComparison.Ordinal) ||
                                          fileName.StartsWith("CH01_BasinRunoff", StringComparison.Ordinal) ||
                                          fileName.StartsWith("CH01_WetEntryTracks", StringComparison.Ordinal) ||
                                          fileName.StartsWith("CH01_RustBracketDrip", StringComparison.Ordinal) ||
                                          fileName.StartsWith("CH01_CeilingLeakStain", StringComparison.Ordinal);
                bool clampedAtlas = leafOrHairAlpha || textBearing || family is "Doc" or "Interior" or "LanSkin" or "AnSkin" or "GatekeeperSkin" or "MinhHandSkin" or "MinhSleeve"
                    or "LanEye" or "GatekeeperEye" or "LanTeeth" or "LanTongue" or "LanBadge" or "LanHair" or "AnHair"
                    or "GatekeeperHair" or "HairCards" or "LanEyebrow" or "LanEyelash" or "ObscuredFace"
                    or "ObsCard" or "F101" or "LOC01" or "LOC02" or "LOC03" or "LOC04" or "LOC08" or "HALL" or "STAFF" or "CAMPUS"
                    or "CAMPUS2" or "B1" or "UPPER" or "URBAN" or "AAA"
                    or "FallenLeaves" or "MossDamp" or "RainSplashParticle" or "RoadCrosswalkMark" or "PlasterPeel" or "FloorScuffGrime"
                    or "B1FireSoot" or "DrainStain" || chapterDetailDecal;
                bool heroAtlas = family is "LOC01" or "LOC02" or "LOC03" or "LOC04" or "LOC08" or "HALL" or "STAFF" or "CAMPUS" or "CAMPUS2" or "B1" or "UPPER" or "URBAN" or "AAA";
                bool noStreamCloseupHero = textBearing || path.Contains("Doc_") || path.Contains("LOC01_Mailbox") || path.Contains("LOC01_Gatehouse")
                    || path.Contains("LOC01_GateArch")
                    || path.Contains("LOC01_Motorbike") || path.Contains("LOC01_KAGroundPrints")
                    || path.Contains("LOC01_TerrazzoBench") || path.Contains("LOC01_UtilityPole")
                    || path.Contains("LOC02_CounterTop") || path.Contains("LOC02_CounterBody") || path.Contains("LOC02_Partition")
                    || path.Contains("LOC02_DeskProps") || path.Contains("LOC02_DutyBook")
                    || path.Contains("LOC03_Clipboard") || path.Contains("LOC03_MedCabinet") || path.Contains("LOC03_BedsideCab")
                    || path.Contains("STAFF_NursingDesk") || path.Contains("STAFF_NurseDrawer")
                    || path.Contains("MinhHandSkin") || path.Contains("MinhSleeve")
                    || path.Contains("LOC04_MonitorCart") || path.Contains("LOC04_XRayViewer") || path.Contains("LOC02_InfoCabinet")
                    || path.Contains("B1_SealedDoorE05b") || path.Contains("CAMPUS2_Wheelchair");
                bool stream = repeat && (!clampedAtlas || heroAtlas) && !noStreamCloseupHero && family is not ("WaterRun" or "PaintLoss" or "DampFloor" or "RustRun" or "WallBaseGrime" or "SkinMicroPore" or "TubeYellowStain" or "StretcherDragTrack" or "TerrazzoRainSeep" or "FallenLeaves" or "MossDamp" or "RainSplashParticle" or "RoadCrosswalkMark" or "PlasterPeel" or "FloorScuffGrime" or "B1FireSoot" or "DrainStain");
                var wantedType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                var wrap = repeat && !clampedAtlas ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                bool wantAlpha = (!repeat || leafOrHairAlpha) && !fileName.StartsWith("CAMPUS2_Dressing_", StringComparison.Ordinal);
                var npotScale = textBearing ? TextureImporterNPOTScale.None : importer.npotScale;
                var wantFilter = (textBearing || heroAtlas) ? FilterMode.Trilinear : FilterMode.Bilinear;
                int wantAniso = (textBearing || heroAtlas) ? 16 : 8;
                float wantMipBias = textBearing ? -0.55f : (heroAtlas ? -0.25f : 0f);
                var wantComp = (textBearing || heroAtlas) ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
                int wantPriority = heroAtlas ? 4 : 0;
                if (importer.textureType == wantedType && importer.sRGBTexture == !linearData &&
                    importer.wrapMode == wrap && importer.anisoLevel == wantAniso && importer.maxTextureSize == 2048 &&
                    importer.alphaIsTransparency == wantAlpha && importer.streamingMipmaps == stream &&
                    importer.streamingMipmapsPriority == wantPriority &&
                    importer.npotScale == npotScale && importer.filterMode == wantFilter &&
                    Mathf.Approximately(importer.mipMapBias, wantMipBias) && importer.textureCompression == wantComp)
                    continue;
                importer.textureType = wantedType;
                importer.sRGBTexture = !linearData;
                importer.wrapMode = wrap;
                importer.maxTextureSize = 2048;
                importer.anisoLevel = wantAniso;
                importer.filterMode = wantFilter;
                importer.mipMapBias = wantMipBias;
                importer.alphaIsTransparency = wantAlpha;
                importer.streamingMipmaps = stream;
                importer.streamingMipmapsPriority = wantPriority;
                importer.npotScale = npotScale;
                importer.textureCompression = wantComp;
                importer.SaveAndReimport();
            }

            // Ensure Resources/CTCC/Calendar2005_Previous.png also gets crisp Trilinear + aniso 16 + NPOT None + BC7!
            const string calPrevPath = Root + "/Art/Resources/CTCC/Calendar2005_Previous.png";
            if (AssetImporter.GetAtPath(calPrevPath) is TextureImporter calImp &&
                (calImp.anisoLevel != 16 || calImp.filterMode != FilterMode.Trilinear || calImp.npotScale != TextureImporterNPOTScale.None || !Mathf.Approximately(calImp.mipMapBias, -0.5f)))
            {
                calImp.wrapMode = TextureWrapMode.Clamp;
                calImp.anisoLevel = 16;
                calImp.filterMode = FilterMode.Trilinear;
                calImp.mipMapBias = -0.5f;
                calImp.npotScale = TextureImporterNPOTScale.None;
                calImp.textureCompression = TextureImporterCompression.CompressedHQ;
                calImp.SaveAndReimport();
            }

            foreach (var f in Directory.GetFiles(Models, "*.fbx"))
            {
                string path = f.Replace('\\', '/');
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;
                string fbxName = Path.GetFileName(path);
                bool isFpHand = fbxName.Equals("CTCC_CHR_MinhHand_FP.fbx", StringComparison.Ordinal) ||
                                fbxName.Equals("CTCC_CHR_MinhHand_Left_FP.fbx", StringComparison.Ordinal);
                bool isCharacter = !isFpHand && Path.GetFileName(path).StartsWith("CTCC_CHR_", StringComparison.Ordinal);
                bool needReadable = path.EndsWith("CTCC_ENV_CurtainAssembly.fbx", StringComparison.Ordinal);

                if (isFpHand)
                {
                    if (!importer.importBlendShapes && !importer.importAnimation &&
                        importer.animationType == ModelImporterAnimationType.Generic &&
                        importer.importTangents == ModelImporterTangents.CalculateMikk && !importer.isReadable)
                        continue;
                    importer.importBlendShapes = false;
                    importer.importAnimation = false;
                    importer.animationType = ModelImporterAnimationType.Generic;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.isReadable = false;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.importTangents = ModelImporterTangents.CalculateMikk;
                    importer.generateSecondaryUV = false;
                    importer.SaveAndReimport();
                }
                else if (isCharacter)
                {
                    var defaultClips = importer.defaultClipAnimations;
                    bool clipsMatch = defaultClips != null && importer.clipAnimations != null &&
                        importer.clipAnimations.Length == defaultClips.Length &&
                        importer.clipAnimations.Select(c => $"{c.name}|{c.takeName}|{Mathf.RoundToInt(c.lastFrame)}")
                            .SequenceEqual(defaultClips.Select(c => $"{c.name}|{c.takeName}|{Mathf.RoundToInt(c.lastFrame)}"));
                    if (importer.importBlendShapes && importer.importAnimation &&
                        importer.animationType == ModelImporterAnimationType.Generic &&
                        importer.importTangents == ModelImporterTangents.CalculateMikk && clipsMatch)
                        continue;
                    importer.importBlendShapes = true;
                    importer.importAnimation = true;
                    importer.animationType = ModelImporterAnimationType.Generic;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.isReadable = false;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.importTangents = ModelImporterTangents.CalculateMikk;
                    importer.generateSecondaryUV = false;
                    if (defaultClips != null && defaultClips.Length > 0)
                    {
                        foreach (var clip in defaultClips)
                            clip.loopTime = !clip.name.Contains("Handover") && !clip.name.Contains("TurnFade");
                        importer.clipAnimations = defaultClips;
                    }
                    importer.SaveAndReimport();
                }
                else
                {
                    if (importer.importAnimation == false && importer.importTangents == ModelImporterTangents.CalculateMikk &&
                        importer.generateSecondaryUV == true && importer.isReadable == needReadable)
                        continue;
                    importer.importBlendShapes = false;
                    importer.importAnimation = false;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.isReadable = needReadable;
                    importer.importNormals = ModelImporterNormals.Import;
                    importer.importTangents = ModelImporterTangents.CalculateMikk;
                    importer.generateSecondaryUV = true;
                    importer.SaveAndReimport();
                }
            }
        }

        private void PrepareDecalMaterials()
        {
            var template = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");
            var decalShader = template != null ? template.shader : Shader.Find("Shader Graphs/Decal");

            foreach (var spec in new (string key, string normalKey, float normalBlend)[]
            {
                ("WaterRun", "WaterRun_Normal", 0.72f),
                ("PaintLoss", "PaintLoss_Normal", 0.95f),
                ("DampFloor", "DampFloor_Normal", 0.45f),
                ("RustRun", "RustRun_Normal", 0.78f),
                ("WallBaseGrime", "WallBaseGrime_Normal", 0.70f),
                ("TubeYellowStain", "TubeYellowStain_Normal", 0.52f),
                ("StretcherDragTrack", "StretcherDragTrack_Normal", 0.60f),
                ("TerrazzoRainSeep", "TerrazzoRainSeep_Normal", 0.76f),
                ("FallenLeaves", "FallenLeaves_Normal", 0.82f),
                ("MossDamp", "MossDamp_Normal", 0.78f),
                ("RoadCrosswalkMark", "RoadCrosswalkMark_Normal", 0.42f),
                ("RoadLaneCenter", "RoadLaneCenter_Normal", 0.36f),
                ("RoadZebraCrosswalk", "RoadZebraCrosswalk_Normal", 0.42f),
                ("RoadSpeedBumpYellow", "RoadSpeedBumpYellow_Normal", 0.48f),
                ("RoadIntersectionStop", "RoadIntersectionStop_Normal", 0.38f),
                ("PlasterPeel", "PlasterPeel_Normal", 0.85f),
                ("FloorScuffGrime", "FloorScuffGrime_Normal", 0.50f),
                ("B1FireSoot", "B1FireSoot_Normal", 0.72f),
                ("DrainStain", "DrainStain_Normal", 0.65f),
                ("WheelMarks", null, 0f),
                ("BedContact", null, 0f),
                ("CH01_Capillary", null, 0f),
                ("CH01_LimeRunoff", null, 0f),
                ("CH01_EnamelChips", null, 0f),
                ("CH01_WheelWear", null, 0f),
                ("CH01_VarnishWear", null, 0f),
                ("CH01_PavementRepair", "CH01_PavementRepair_Normal", 0.62f),
                ("CH01_BasinRunoff", "CH01_BasinRunoff_Normal", 0.48f),
                ("CH01_WetEntryTracks", "CH01_WetEntryTracks_Normal", 0.54f),
                ("CH01_RustBracketDrip", "CH01_RustBracketDrip_Normal", 0.68f),
                ("CH01_CeilingLeakStain", "CH01_CeilingLeakStain_Normal", 0.62f),
                ("Interior_HandPolish", "Interior_HandPolish_Normal", 0.45f),
                ("Interior_CasterTurn", null, 0f),
                ("Interior_DrainDeposit", "Interior_DrainDeposit_Normal", 0.48f),
                ("Interior_ConduitRunoff", "Interior_ConduitRunoff_Normal", 0.53f),
                ("Interior_SkirtingScars", "Interior_SkirtingScars_Normal", 0.50f),
                ("PuddleMirror", "PuddleMirror_Normal", 0.36f),
                ("PovidineSpill", "PovidineSpill_Normal", 0.62f),
                ("PlasterCrumbScatter", "PlasterCrumbScatter_Normal", 0.96f),
                ("CornerWindDrift", "CornerWindDrift_Normal", 0.90f),
                ("StretcherWallGouge", "StretcherWallGouge_Normal", 0.92f),
                ("BedDragScuff", "BedDragScuff_Normal", 0.78f),
                ("DoorKickGrime", "DoorKickGrime_Normal", 0.72f),
                ("MattressTideStain", "MattressTideStain_Normal", 0.48f),
                ("Weathering_InventoryGhost", null, 0f),
                ("Weathering_PavementJoint", null, 0f),
            })
            {
                string path = Root + "/Generated/Materials/Decal_" + spec.key + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = template != null ? new Material(template) : new Material(decalShader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else if (decalShader != null && mat.shader != decalShader)
                {
                    mat.shader = decalShader;
                }
                mat.name = "Decal_" + spec.key;
                if (WearDecals.Contains(spec.key))
                {
                    BindWearDecal(mat, spec.key);
                    decalMaterials[spec.key] = mat;
                    continue;
                }
                var baseTex = Tex(spec.key);
                mat.SetTexture("Base_Map", baseTex);
                mat.SetTexture("_BaseMap", baseTex);
                if (spec.normalKey != null && File.Exists(Maps + spec.normalKey + ".png"))
                {
                    var normTex = Tex(spec.normalKey);
                    mat.SetTexture("Normal_Map", normTex);
                    mat.SetFloat("Normal_Blend", spec.normalBlend);
                }
                else
                {
                    mat.SetTexture("Normal_Map", null);
                    mat.SetFloat("Normal_Blend", 0f);
                }
                EditorUtility.SetDirty(mat);
                decalMaterials[spec.key] = mat;
            }
        }

        private Material Lit(string key, float r, float g, float b, float metal = 0f, float smooth = 0.32f,
            string maps = null, bool tint = false, bool twoSided = false, float bump = 1.0f, float ao = 0.85f)
        {
            var mat = MaterialAsset(key, Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(r, g, b));
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Cull", twoSided ? 0 : 2);
            if (art && maps != null)
            {
                mat.SetTexture("_BaseMap", Tex(maps + "_Color"));
                if (!tint) mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BumpMap", Tex(maps + "_Normal"));
                mat.SetFloat("_BumpScale", bump);
                mat.SetTexture("_MetallicGlossMap", Tex(maps + "_Mask"));
                mat.SetTexture("_OcclusionMap", Tex(maps + "_Mask"));
                mat.SetFloat("_OcclusionStrength", ao);
                // Smoothness multiplier = 1.0f so authored per-pixel smoothness in _Mask.a is NEVER overwritten!
                mat.SetFloat("_Smoothness", 1.0f);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.EnableKeyword("_OCCLUSIONMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private Material HospitalSurf(string key, string maps, float bump = 0.45f, float ao = 0.80f,
            float macro = 0.22f, float macroScale = 0.22f, float risingDamp = 0.24f, float ceilGrime = 0.20f,
            float floorWear = 0f, float microGrain = 0.08f, Color? tint = null, float tileCells = 0f,
            float dust = 0.14f, float cracks = 0.10f, float streaks = 0.10f, float contactAO = 0.28f, float expansionJoint = 0f)
        {
            var shader = art ? Shader.Find("CTCC/HospitalSurface") : null;
            if (shader == null)
                return Lit(key, 1f, 1f, 1f, maps: maps, bump: bump, ao: ao);
            var mat = MaterialAsset(key, shader);
            mat.SetColor("_BaseColor", tint ?? Color.white);
            mat.SetTexture("_BaseMap", Tex(maps + "_Color"));
            mat.SetTexture("_BumpMap", Tex(maps + "_Normal"));
            mat.SetFloat("_BumpScale", bump);
            mat.SetTexture("_MetallicGlossMap", Tex(maps + "_Mask"));
            mat.SetFloat("_OcclusionStrength", ao);
            mat.SetFloat("_Smoothness", 1.0f);
            mat.SetFloat("_MacroStrength", macro);
            mat.SetFloat("_MacroScale", macroScale);
            mat.SetFloat("_RisingDamp", risingDamp);
            mat.SetFloat("_CeilingGrime", ceilGrime);
            mat.SetFloat("_FloorWear", floorWear);
            mat.SetFloat("_MicroGrain", microGrain);
            mat.SetFloat("_TileCells", tileCells);
            if (mat.HasProperty("_DustStrength")) mat.SetFloat("_DustStrength", dust);
            if (mat.HasProperty("_CrackStrength")) mat.SetFloat("_CrackStrength", cracks);
            if (mat.HasProperty("_StreakStrength")) mat.SetFloat("_StreakStrength", streaks);
            if (mat.HasProperty("_ContactAO")) mat.SetFloat("_ContactAO", contactAO);
            if (mat.HasProperty("_ExpansionJoint")) mat.SetFloat("_ExpansionJoint", expansionJoint);
            mat.SetColor("_DampTint", new Color(0.32f, 0.36f, 0.31f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private Material WetSurfaceMat(string key, string maps, Color tint, float bump = 0.58f, float ao = 0.82f,
            float smooth = 0.62f, float wetScale = 1.0f, float puddles = 0.44f, float puddleSmooth = 0.93f,
            float wetDarken = 0.54f, float macro = 0.24f, float ripple = 0.58f, Texture2D overrideMask = null,
            float wetFilmLocalization = 0f)
        {
            var shader = art ? Shader.Find("CTCC/WetMonsoonSurface") : null;
            if (shader == null)
                return Lit(key, tint.r, tint.g, tint.b, maps: maps, tint: true, bump: bump, ao: ao);
            var mat = MaterialAsset(key, shader);
            mat.SetColor("_BaseColor", tint);
            mat.SetTexture("_BaseMap", Tex(maps + "_Color"));
            mat.SetTexture("_BumpMap", Tex(maps + "_Normal"));
            mat.SetFloat("_BumpScale", bump);
            mat.SetTexture("_MetallicGlossMap", overrideMask != null ? overrideMask : Tex(maps + "_Mask"));
            mat.SetFloat("_OcclusionStrength", ao);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_WetnessScale", wetScale);
            mat.SetFloat("_WetFilmLocalization", wetFilmLocalization);
            mat.SetFloat("_PuddleCoverage", puddles);
            mat.SetFloat("_PuddleSmoothness", puddleSmooth);
            mat.SetFloat("_WetDarken", wetDarken);
            mat.SetFloat("_MacroBreakup", macro);
            mat.SetFloat("_RippleStrength", ripple);
            mat.SetVector("_CanopyDryBox", new Vector4(1.65f, 6.35f, -10.95f, -7.80f));
            mat.SetVector("_CanopyDryBox2", new Vector4(43.0f, 49.45f, 16.05f, 28.95f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private void CloseUpHeroAtlasMat(string atlas, bool hasR, int microProfile, float microStrength = 0.36f,
            float microScale = 68f, float bump = 0.80f, float ao = 0.92f, float inkSpec = 0.16f, bool twoSided = false)
        {
            var shader = art ? Shader.Find("CTCC/CloseUpHeroPBR") : null;
            if (!art || shader == null)
            {
                HeroAtlasMat(atlas, hasR, bump: bump, ao: ao, twoSided: twoSided);
                return;
            }
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + atlas + "_Normal.png");
            void BuildVariant(string key)
            {
                var mat = MaterialAsset(key, shader);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", 1.0f);
                mat.SetFloat("_Cull", twoSided ? 0f : 2f);
                var col = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + key + "_Color.png");
                var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + key + "_Mask.png");
                if (col != null) mat.SetTexture("_BaseMap", col);
                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetFloat("_BumpScale", bump);
                }
                else
                {
                    mat.SetFloat("_BumpScale", 0f);
                }
                if (mask != null)
                {
                    mat.SetTexture("_MetallicGlossMap", mask);
                    mat.SetFloat("_OcclusionStrength", ao);
                }
                mat.SetFloat("_MicroProfile", microProfile);
                mat.SetFloat("_MicroStrength", microStrength);
                mat.SetFloat("_MicroScale", microScale);
                mat.SetFloat("_MicroFadeStart", 1.35f);
                mat.SetFloat("_MicroFadeEnd", 2.65f);
                mat.SetFloat("_CavityStrength", 0.16f);
                mat.SetFloat("_InkSpecBoost", inkSpec);
                EditorUtility.SetDirty(mat);
            }
            if (hasR)
            {
                BuildVariant(atlas + "B");
                BuildVariant(atlas + "R");
            }
            else BuildVariant(atlas);
        }

        private void HeroAtlasMat(string atlas, bool hasR, float bump = 0.82f, float ao = 0.90f, bool twoSided = false)
        {
            if (!art)
            {
                if (hasR)
                {
                    Lit(atlas + "B", 0.45f, 0.50f, 0.46f, twoSided: twoSided);
                    Lit(atlas + "R", 0.32f, 0.36f, 0.34f, twoSided: twoSided);
                }
                else Lit(atlas, 0.55f, 0.54f, 0.50f, twoSided: twoSided);
                return;
            }
            var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + atlas + "_Normal.png");
            void BuildVariant(string key)
            {
                var mat = MaterialAsset(key, Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Metallic", 1.0f);
                mat.SetFloat("_Smoothness", 1.0f);
                mat.SetFloat("_Cull", twoSided ? 0 : 2);
                var col = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + key + "_Color.png");
                var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + key + "_Mask.png");
                if (col != null) mat.SetTexture("_BaseMap", col);
                if (normalTex != null)
                {
                    mat.SetTexture("_BumpMap", normalTex);
                    mat.SetFloat("_BumpScale", bump);
                    mat.EnableKeyword("_NORMALMAP");
                }
                if (mask != null)
                {
                    mat.SetTexture("_MetallicGlossMap", mask);
                    mat.SetTexture("_OcclusionMap", mask);
                    mat.SetFloat("_OcclusionStrength", ao);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.EnableKeyword("_OCCLUSIONMAP");
                }
                EditorUtility.SetDirty(mat);
            }
            if (hasR)
            {
                BuildVariant(atlas + "B");
                BuildVariant(atlas + "R");
            }
            else BuildVariant(atlas);
        }

        private Material MaterialAsset(string key, Shader shader)
        {
            string flavor = art ? "Reference_" : "Blockout_";
            var path = Root + "/Generated/Materials/" + flavor + key + ".mat";
            var item = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (item == null)
            {
                item = new Material(shader);
                AssetDatabase.CreateAsset(item, path);
            }
            else if (item.shader != shader)
            {
                item.shader = shader;
            }
            item.name = key;
            materials[key] = item;
            return item;
        }

        private static void Transparent(Material m, Color tint)
        {
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false);
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        private Material Mat(string key) => materials.TryGetValue(key, out var m) ? m : materials["MetalOld"];

        private static Texture2D Tex(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(Maps + name + ".png") ?? throw new InvalidOperationException("Missing texture " + name);

        private GameObject Flat(string name, string material, Vector3 position, Vector3 normal, Vector2 scale, Transform parent = null)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(ResolveParent(parent, position), false);
            q.transform.localPosition = position;
            q.transform.localRotation = normal.y > 0.95f
                ? Quaternion.Euler(90, 0, 0)
                : Quaternion.LookRotation(-normal, Vector3.up);
            q.transform.localScale = new Vector3(scale.x, scale.y, 1);
            UnityEngine.Object.DestroyImmediate(q.GetComponent<MeshCollider>());
            var renderer = q.GetComponent<Renderer>();
            renderer.sharedMaterial = Mat(material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return q;
        }

        private void Decal(string name, string decalKey, Vector3 position, Vector3 surfaceNormal, float width, float height,
            float depth = 0.22f, Transform parent = null, float opacity = 1.0f, float rollDeg = 0f, float drawDistance = 30f)
        {
            if (!art || !decalMaterials.TryGetValue(decalKey, out var mat)) return;
            var go = Group(name, ResolveParent(parent, position), position).gameObject;
            // DecalProjector projects along local +Z, so point +Z into the receiving surface (-surfaceNormal)
            Vector3 up = Mathf.Abs(surfaceNormal.y) > 0.92f ? Vector3.forward : Vector3.up;
            go.transform.localRotation = Quaternion.LookRotation(-surfaceNormal, up) * Quaternion.Euler(0, 0, rollDeg);
            var proj = go.AddComponent<DecalProjector>();
            proj.material = mat;
            proj.size = new Vector3(width, height, depth);
            // Wear marks are authored at the receiver. URP's default 0.5 m
            // pivot puts these shallow volumes entirely behind the surface.
            if (WearDecals.Contains(decalKey)) FitWearProjector(proj);
            proj.fadeFactor = opacity;
            proj.drawDistance = decalKey.StartsWith("Dressing", StringComparison.Ordinal) ? 22f : drawDistance;
            proj.fadeScale = 0.9f;
            proj.startAngleFade = 150f;
            proj.endAngleFade = 180f;
        }

        private void Sign(string name, string map, Vector3 position, Vector3 normal, Vector2 scale, Transform parent = null, bool metalBacking = true)
        {
            if (!art) return;
            Transform root = ResolveParent(parent, position);
            bool isPermRoot = parent == null || parent == permanent || (multiScene && zones.Values.Any(z => z.permanent == root));
            if (metalBacking)
            {
                var plate = PlaceBlenderModel("CTCC_ENV_EnamelSignPlate", root, position - normal * 0.002f, 0f,
                    pairRB: false, castShadows: false);
                plate.transform.localRotation = Quaternion.LookRotation(normal, Vector3.up);
                plate.transform.localScale = new Vector3(scale.x, scale.y / 0.38f, 1f);
                if (isPermRoot) staticArchitecture.Add(plate);
            }
            var q = Flat(name, map, position + normal * 0.004f, normal, scale * 0.96f, root);
            if (isPermRoot) staticArchitecture.Add(q);
        }

        private GameObject CapsuleTarget(string id, string title, Vector3 position, Vector3 size, Transform parent = null)
        {
            var marker = Group(id, ResolveParent(parent, position), position).gameObject;
            marker.layer = HospitalScene.InteractLayer;
            var trigger = marker.AddComponent<BoxCollider>();
            trigger.size = size;
            trigger.isTrigger = true;
            var target = marker.AddComponent<SceneTarget>();
            target.id = id;
            target.title = title;
            return marker;
        }

        /// <summary>
        /// Instantiate a Blender 4.5 FBX asset inside a clean pivot holder so single-mesh FBX prefabs
        /// NEVER lose Unity's native -90 X Z-up-to-Y-up root rotation, while preserving LODGroup & R/B material swaps!
        /// </summary>
        private GameObject PlaceBlenderModel(string fbxName, Transform parent, Vector3 localPos, float yawDeg = 0f,
            bool pairRB = true, bool forceAged = false, Vector3? scale = null, bool castShadows = true, string onlyPart = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + fbxName + ".fbx");
            if (prefab == null) throw new InvalidOperationException("Missing Blender FBX asset: " + fbxName);

            var holder = new GameObject(string.IsNullOrEmpty(onlyPart) ? fbxName : fbxName + "." + onlyPart);
            holder.transform.SetParent(ResolveParent(parent, localPos), false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.Euler(0f, 180f + yawDeg, 0f);
            if (scale.HasValue) holder.transform.localScale = scale.Value;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            inst.transform.localPosition = Vector3.zero;

            if (!string.IsNullOrEmpty(onlyPart))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(inst))
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var toRemove = new List<GameObject>();
                bool matched = false;
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    var child = inst.transform.GetChild(i);
                    if (string.Equals(child.name, onlyPart, StringComparison.OrdinalIgnoreCase))
                        matched = true;
                    else
                        toRemove.Add(child.gameObject);
                }
                if (!matched)
                    Debug.LogWarning($"[CTCC] PlaceBlenderModel({fbxName}, onlyPart={onlyPart}): part not found among {inst.transform.childCount} children.");
                for (int i = 0; i < toRemove.Count; i++)
                    UnityEngine.Object.DestroyImmediate(toRemove[i]);
            }

            // Remap FBX placeholder materials to calibrated PBR materials + register R/B paired swaps
            foreach (var rend in inst.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!castShadows)
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                var orig = rend.sharedMaterials;
                var realMats = new Material[orig.Length];
                var repMats = new Material[orig.Length];
                bool differs = false;
                for (int i = 0; i < orig.Length; i++)
                {
                    string rawName = orig[i] != null ? CleanMatName(orig[i].name) : "MetalPaint";
                    if (fbxName.StartsWith("CTCC_INTERIOR_", StringComparison.Ordinal))
                    {
                        string intKey = "CAMPUS2_Int" + fbxName.Substring("CTCC_INTERIOR_".Length) + "B";
                        if (materials.ContainsKey(intKey)) rawName = intKey;
                    }
                    string repKey = ReportKey(rawName);
                    string realKey = AgedKey(repKey);
                    repMats[i] = Mat(repKey);
                    realMats[i] = Mat(forceAged ? realKey : (pairRB ? realKey : repKey));
                    if (realMats[i] != repMats[i]) differs = true;
                }
                rend.sharedMaterials = realMats;
                if (pairRB && differs)
                {
                    AddFinish(new LayerFinish
                    {
                        renderer = rend,
                        realMaterials = realMats,
                        reportMaterials = repMats
                    });
                }
            }
            AttachPropLODGroupIfEligible(holder, fbxName);
            return holder;
        }

        /// <summary>
        /// Instantiates a rigged, blendshaped, animated Blender 4.5 character FBX (Lan, Gatekeeper, Bé An),
        /// remaps SkinnedMeshRenderer PBR materials cleanly, and binds all embedded FBX AnimationClips to CharacterActor!
        /// </summary>
        private CharacterActor PlaceCharacterActor(string fbxName, Transform parent, Vector3 localPos, float yawDeg,
            string charId, bool isApparition = false, bool enableBlink = true, bool enableLipSync = true)
        {
            string fbxPath = Models + fbxName + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (prefab == null) throw new InvalidOperationException("Missing Blender character FBX: " + fbxName);

            var holder = new GameObject(fbxName + " · " + charId);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            inst.transform.localPosition = Vector3.zero;
            // The FBX importer maps Blender's authored front to local +Z.
            inst.transform.localRotation = Quaternion.identity;

            var actor = holder.AddComponent<CharacterActor>();
            actor.characterId = charId;
            actor.clips = ActorClips(fbxPath);
            actor.isApparition = isApparition;
            actor.enableBlink = enableBlink;
            actor.enableLipSync = enableLipSync;
            actor.enableLookAt = !isApparition;
            ConfigureActorModel(prefab, inst, isApparition, charId, key => Mat(key));

            // Attach toggleable physical 3D F101 Clipboard prop directly onto Lan's right-hand ClipboardSocket_R!
            if (charId.Contains("CHAR002"))
            {
                var sock = FindDescendant(inst.transform, "ClipboardSocket_R");
                if (sock != null)
                {
                    var clipPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_PROP_ClipboardF101.fbx");
                    if (clipPrefab != null)
                    {
                        var held = (GameObject)PrefabUtility.InstantiatePrefab(clipPrefab, sock);
                        held.name = "Lan_HeldClipboardF101";
                        held.transform.localPosition = new Vector3(0.02f, 0.07f, -0.02f);
                        held.transform.localRotation = Quaternion.Euler(-48f, 0f, 14f);
                        held.transform.localScale = Vector3.one * 0.90f;
                        foreach (var col in held.GetComponentsInChildren<Collider>(true))
                            UnityEngine.Object.DestroyImmediate(col);
                        foreach (var mr in held.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var ms = mr.sharedMaterials;
                            for (int i = 0; i < ms.Length; i++)
                            {
                                string mname = ms[i] != null ? CleanMatName(ms[i].name) : "";
                                if (mname == "Paper" || mname == "F101") ms[i] = Mat("F101");
                                else if (materials.ContainsKey(mname)) ms[i] = Mat(mname);
                            }
                            mr.sharedMaterials = ms;
                        }
                        held.SetActive(false);
                        actor.heldClipboard = held;
                    }
                }
            }
            return actor;
        }

        private static AnimationClip[] ActorClips(string fbxPath) => AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
            .ToArray();

        private static void ConfigureActorModel(GameObject prefab, GameObject instance, bool apparition, string charId, Func<string, Material> resolve)
        {
            var byName = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name);
            var levels = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
            bool isOrderly = charId != null && charId.Contains("CHAR006");
            bool isUnrecorded = charId != null && charId.Contains("CHAR007_Unrecorded");
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!byName.TryGetValue(renderer.name, out var source))
                    throw new InvalidOperationException($"Stale character renderer {renderer.name}");
                var slots = source.sharedMaterials;
                var mapped = new Material[slots.Length];
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) throw new InvalidOperationException($"Empty slot in {source.name}");
                    string key = CleanMatName(slots[i].name);
                    if (isOrderly && key == "CharredBlouse")
                        key = "NurseBlouse";
                    if (apparition)
                    {
                        key = key switch
                        {
                            "AnSkin" or "ObscuredFace" => "AnSkin_Apparition",
                            "AnCotton" => "AnCotton_Apparition",
                            "AnHairCard" or "GatekeeperHairCard" => "AnHair_Apparition",
                            "LanEye" or "GatekeeperEye" => "AnEye_Apparition",
                            "LanEyebrow" => "AnEyebrow_Apparition",
                            "LanEyelash" => "AnEyelash_Apparition",
                            "LanTeeth" => "AnTeeth_Apparition",
                            "LanTongue" => "AnTongue_Apparition",
                            "SlipperYellow" => "AnSlipper_Apparition",
                            _ when isUnrecorded => "AnCotton_Apparition",
                            _ => throw new InvalidOperationException($"Unknown apparition material {key}")
                        };
                    }
                    mapped[i] = resolve(key);
                    if (mapped[i] == null) throw new InvalidOperationException($"Missing material {key}");
                }
                renderer.sharedMaterials = mapped;
                renderer.updateWhenOffscreen = false;
                renderer.shadowCastingMode = apparition ? ShadowCastingMode.Off : ShadowCastingMode.On;
                int level = renderer.name.EndsWith("_LOD0", StringComparison.Ordinal) ? 0 :
                    renderer.name.EndsWith("_LOD1", StringComparison.Ordinal) ? 1 :
                    renderer.name.EndsWith("_LOD2", StringComparison.Ordinal) ? 2 : -1;
                if (level < 0) throw new InvalidOperationException($"Missing character LOD suffix on {renderer.name}");
                levels[level].Add(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            if (levels.Any(level => level.Count == 0))
                throw new InvalidOperationException($"{instance.name} must supply all three LOD levels");

            var group = instance.GetComponent<LODGroup>() ?? instance.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(0.22f, levels[0].ToArray()), new LOD(0.08f, levels[1].ToArray()),
                new LOD(0.01f, levels[2].ToArray())
            });
            group.RecalculateBounds();
            PrefabUtility.RecordPrefabInstancePropertyModifications(group);
        }

        public static void RefreshCurtainMaterials()
        {
            var curtainShader = Shader.Find("CTCC/HospitalCurtain");
            if (curtainShader == null || !curtainShader.isSupported)
                throw new InvalidOperationException("CTCC/HospitalCurtain shader missing or unsupported.");
            foreach (string ck in new[] { "LOC03_CurtainB", "LOC03_CurtainR" })
            {
                string path = Root + "/Generated/Materials/Reference_" + ck + ".mat";
                var cm = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (cm == null) throw new InvalidOperationException("Missing material: " + path);
                bool isR = ck.EndsWith("R");
                var bTex = cm.GetTexture("_BaseMap");
                var nTex = cm.GetTexture("_BumpMap");
                var mTex = cm.GetTexture("_MetallicGlossMap");
                cm.shader = curtainShader;
                if (bTex != null) cm.SetTexture("_BaseMap", bTex);
                if (nTex != null) cm.SetTexture("_BumpMap", nTex);
                if (mTex != null) cm.SetTexture("_MetallicGlossMap", mTex);
                cm.SetColor("_BaseColor", isR ? new Color(0.88f, 0.90f, 0.86f, 1f) : new Color(0.96f, 0.98f, 0.95f, 1f));
                cm.SetFloat("_BumpScale", 0.86f);
                cm.SetFloat("_OcclusionStrength", 0.88f);
                cm.SetFloat("_WeaveScale", 320f);
                cm.SetFloat("_WeaveStrength", 0.09f);
                cm.SetColor("_SheenColor", isR ? new Color(0.72f, 0.84f, 0.88f, 1f) : new Color(0.90f, 0.95f, 0.90f, 1f));
                cm.SetFloat("_SheenIntensity", 0.24f);
                cm.SetFloat("_Translucency", isR ? 0.24f : 0.28f);
                cm.SetColor("_TransTint", isR ? new Color(0.60f, 0.78f, 0.86f, 1f) : new Color(0.84f, 0.92f, 0.84f, 1f));
                EditorUtility.SetDirty(cm);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("CTCC_CURTAIN_MATERIALS_REFRESHED");
        }

        private static void SetLanPortraitMaterials(Material skin, Material eyes, Material lashes)
        {
            skin.SetFloat("_FaceAnatomy", 1f);
            skin.SetFloat("_SSSStrength", .88f);
            skin.SetFloat("_BackScatter", .22f);
            skin.SetFloat("_SpecIntensity", .44f);
            skin.SetFloat("_DetailScale", .22f);
            skin.SetFloat("_BumpScale", .70f);
            eyes.SetFloat("_LidOcclusion", 1f);
            eyes.SetFloat("_CorneaRoughness", .075f);
            eyes.SetFloat("_CorneaSpecIntensity", .86f);
            eyes.SetFloat("_CausticStrength", .68f);
            lashes.SetFloat("_Cutoff", .58f);
            EditorUtility.SetDirty(skin);
            EditorUtility.SetDirty(eyes);
            EditorUtility.SetDirty(lashes);
        }

        public static void RefreshCharacterModels()
        {
            Material Generated(string key) => AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_" + key + ".mat");
            SetLanPortraitMaterials(Generated("LanSkin"), Generated("LanEye"), Generated("LanEyelash"));
            foreach (var mapping in new[] { ("AnTeeth_Apparition", "LanTeeth_Color", 0.05f), ("AnTongue_Apparition", "LanTongue_Color", 0.03f) })
            {
                var material = Generated(mapping.Item1);
                if (material == null)
                {
                    material = new Material(Generated("AnEye_Apparition"));
                    AssetDatabase.CreateAsset(material, Root + "/Generated/Materials/Reference_" + mapping.Item1 + ".mat");
                }
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Textures/" + mapping.Item2 + ".png"));
                material.SetTexture("_BumpMap", null);
                material.SetFloat("_RimStrength", mapping.Item3);
                EditorUtility.SetDirty(material);
            }
            foreach (var zone in ZoneSpecs)
            {
                var scene = EditorSceneManager.OpenScene(Root + "/Scenes/" + zone.name + ".unity");
                var actors = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CharacterActor>(true)).ToArray();
                foreach (var actor in actors)
                {
                    var group = actor.GetComponentInChildren<LODGroup>(true);
                    if (group == null) throw new InvalidOperationException($"Missing character model on {actor.name}");
                    var model = group.gameObject;
                    string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(model);
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    ConfigureActorModel(source, model, actor.isApparition, actor.characterId, Generated);
                    actor.clips = ActorClips(path);
                    if (actor.receptionPen != null) BakeLanReceptionClips(actor);
                    EditorUtility.SetDirty(actor);
                }
                if (actors.Length > 0) EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static Transform FindDescendant(Transform root, string exactName)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == exactName)
                    return t;
            return null;
        }

        private static string CleanMatName(string name)
        {
            int dot = name.IndexOf('.');
            if (dot > 0) name = name.Substring(0, dot);
            int sp = name.IndexOf(' ');
            if (sp > 0) name = name.Substring(0, sp);
            return name;
        }

        private static string ReportKey(string key)
        {
            if ((key.StartsWith("LOC01_", StringComparison.Ordinal) || key.StartsWith("LOC02_", StringComparison.Ordinal) ||
                 key.StartsWith("LOC03_", StringComparison.Ordinal) || key.StartsWith("LOC04_", StringComparison.Ordinal) ||
                 key.StartsWith("LOC08_", StringComparison.Ordinal) || key.StartsWith("HALL_", StringComparison.Ordinal) ||
                 key.StartsWith("STAFF_", StringComparison.Ordinal) || key.StartsWith("CAMPUS_", StringComparison.Ordinal) ||
                 key.StartsWith("CAMPUS2_", StringComparison.Ordinal) || key.StartsWith("B1_", StringComparison.Ordinal) ||
                 key.StartsWith("UPPER_", StringComparison.Ordinal) || key.StartsWith("URBAN_", StringComparison.Ordinal))
                && key.EndsWith("R", StringComparison.Ordinal))
                return key.Substring(0, key.Length - 1) + "B";
            return key switch
            {
                "SidewalkTileR" => "SidewalkTileB",
                "UrbanWinWarmR" => "UrbanWinWarmB",
                "UrbanWinNightR" => "UrbanWinNightB",
                "UrbanShopGlowR" => "UrbanShopGlowB",
                "PlasterR" => "PlasterB",
                "B1SootPlasterR" => "PlasterB",
                "B1ConcretePitR" => "B1ConcretePitB",
                "LabCeramicTileR" => "LabCeramicTileB",
                "DadoR" => "DadoB",
                "FloorR" => "FloorB",
                "WoodDoor" or "WoodDoorR" => "WoodDoorB",
                "MetalOld" => "MetalPaint",
                "CabinetOld" => "CabinetPaint",
                "CottonOld" => "Cotton",
                "TextileOld" => "Textile",
                "MattressOld" => "Mattress",
                "CurtainOld" => "Curtain",
                "DeadTube" => "LiveTube",
                "ExteriorFacade" => "ExteriorFacadeB",
                "CampusStuccoR" => "CampusStuccoB",
                "CorrugatedRoofR" => "CorrugatedRoofB",
                "RooftopConcreteR" => "RooftopConcreteB",
                "ExteriorConcrete" or "ExteriorConcreteR" => "ExteriorConcreteB",
                "ConcretePavingR" => "ConcretePavingB",
                "WindowDarkR" => "WindowLitB",
                "TulleSheerR" => "TulleSheer",
                "MonitorScreenR" => "MonitorScreen",
                "XRayFilmMatR" => "XRayFilmMat",
                _ => key
            };
        }

        private static string AgedKey(string reportKey)
        {
            if ((reportKey.StartsWith("LOC01_", StringComparison.Ordinal) || reportKey.StartsWith("LOC02_", StringComparison.Ordinal) ||
                 reportKey.StartsWith("LOC03_", StringComparison.Ordinal) || reportKey.StartsWith("LOC04_", StringComparison.Ordinal) ||
                 reportKey.StartsWith("LOC08_", StringComparison.Ordinal) || reportKey.StartsWith("HALL_", StringComparison.Ordinal) ||
                 reportKey.StartsWith("STAFF_", StringComparison.Ordinal) || reportKey.StartsWith("CAMPUS_", StringComparison.Ordinal) ||
                 reportKey.StartsWith("CAMPUS2_", StringComparison.Ordinal) || reportKey.StartsWith("B1_", StringComparison.Ordinal) ||
                 reportKey.StartsWith("UPPER_", StringComparison.Ordinal) || reportKey.StartsWith("URBAN_", StringComparison.Ordinal))
                && reportKey.EndsWith("B", StringComparison.Ordinal))
                return reportKey.Substring(0, reportKey.Length - 1) + "R";
            return reportKey switch
            {
                "SidewalkTileB" => "SidewalkTileR",
                "UrbanWinWarmB" => "UrbanWinWarmR",
                "UrbanWinNightB" => "UrbanWinNightR",
                "UrbanShopGlowB" => "UrbanShopGlowR",
                "PlasterB" => "PlasterR",
                "B1ConcretePitB" => "B1ConcretePitR",
                "LabCeramicTileB" => "LabCeramicTileR",
                "DadoB" => "DadoR",
                "FloorB" => "FloorR",
                "WoodDoorB" => "WoodDoorR",
                "MetalPaint" => "MetalOld",
                "CabinetPaint" => "CabinetOld",
                "Cotton" => "CottonOld",
                "Textile" => "TextileOld",
                "Mattress" => "MattressOld",
                "Curtain" => "CurtainOld",
                "LiveTube" => "DeadTube",
                "ExteriorFacadeB" => "ExteriorFacade",
                "CampusStuccoB" => "CampusStuccoR",
                "CorrugatedRoofB" => "CorrugatedRoofR",
                "RooftopConcreteB" => "RooftopConcreteR",
                "ExteriorConcreteB" => "ExteriorConcreteR",
                "ConcretePavingB" => "ConcretePavingR",
                "WindowLitB" => "WindowDarkR",
                "TulleSheer" => "TulleSheerR",
                "MonitorScreen" => "MonitorScreenR",
                "XRayFilmMat" => "XRayFilmMatR",
                _ => reportKey
            };
        }

        private void BuildFurnishing()
        {
            // Reception & Duty Desk (LOC02) — Hero Blender 4.5 two-tier counter with preserved collision & heights!
            var desk = Group("Bàn trực · quầy hai cao độ", ResolveParent(permanent, new Vector3(1.45f, 0, -3.24f)), new Vector3(1.45f, 0, -3.24f));
            var plinthCol = Box("Terrazzo plinth", new Vector3(0, 0.06f, 0), new Vector3(1.35f, 0.12f, 3.88f), Mat("BaseTrim"), desk, true, isStatic: true);
            var apronCol = Surface("Counter apron", new Vector3(1.45f, 0.55f, -3.24f), new Vector3(1.25f, 0.98f, 3.8f), "DadoR", "DadoB", true, 1.8f, isStatic: true);
            var topCol = Box("Wide counter top", new Vector3(0, 1.08f, 0), new Vector3(1.48f, 0.095f, 4f), Mat("Ceramic"), desk, tile: 1.2f, isStatic: true);
            if (art)
            {
                // Preserve exact solid BoxColliders while hiding primitive cubes beneath our sculpted Blender counter!
                plinthCol.GetComponent<Renderer>().enabled = false;
                apronCol.GetComponent<Renderer>().enabled = false;
                topCol.GetComponent<Renderer>().enabled = false;
                var lowerApronCol = Box("Lower accessible apron", new Vector3(0.05f, 0.37f, -2.32f), new Vector3(1.16f, 0.74f, 0.64f), Mat("DadoR"), desk, true, tile: 1.8f, isStatic: true);
                var lowerEndCol = Box("Lower accessible end", new Vector3(0.05f, 0.78f, -2.32f), new Vector3(1.25f, 0.07f, 0.71f), Mat("Ceramic"), desk, true, isStatic: true);
                lowerApronCol.GetComponent<Renderer>().enabled = false;
                lowerEndCol.GetComponent<Renderer>().enabled = false;

                var heroCounter = PlaceBlenderModel("CTCC_LOC02_ReceptionCounter", desk, Vector3.zero, 0f, pairRB: true, castShadows: true);
                staticArchitecture.Add(heroCounter);

                // Blender Reception Props: open duty ledger + vintage landline phone + green desk lamp + folder tray + stamps!
                var recProps = PlaceBlenderModel("CTCC_PROP_ReceptionProps", desk, new Vector3(0.32f, 1.128f, -0.18f), 0f, pairRB: true, castShadows: true);
                staticArchitecture.Add(recProps);
                Decal("DeskContactAO", "BedContact", new Vector3(1.45f, 0.01f, -3.24f), Vector3.up, 1.85f, 4.45f, 0.25f, permanent, 0.85f);

                Sign("Quầy", "Station", new Vector3(2.085f, 0.67f, -3.35f), Vector3.right, new Vector2(0.93f, 0.35f));
                // Mounted on solid north pier of west wall (z in [-2.65..0]) above FileRack — never floats over S1 stairwell!
                Sign("Foundation plaque", "Welcome", new Vector3(-0.985f, 2.26f, -1.78f), Vector3.right, new Vector2(1.26f, 0.48f));

                // Real 3D Blender Wall Clock with baked high-res dial face + separate R (11:52) and B (03:17) 3D hands facing +X into LOC02!
                var clock = PlaceBlenderModel("CTCC_PROP_WallClock", permanent, new Vector3(-0.99f, 2.74f, -3.26f), -90f, pairRB: true, castShadows: true);
                var handsR = FindDescendant(clock.transform, "HandsR");
                var handsB = FindDescendant(clock.transform, "HandsB");
                if (multiScene)
                {
                    if (handsR != null) zones["LOC02"].region.clockHandsR = handsR.gameObject;
                    if (handsB != null) zones["LOC02"].region.clockHandsB = handsB.gameObject;
                }
                else
                {
                    if (handsR != null) world.clockHandsR = handsR.gameObject;
                    if (handsB != null) world.clockHandsB = handsB.gameObject;
                }
            }

            // Room 101 Beds 1-3 + Outlets 1-4 + Bedside Cabinets + IV Stands + Vietnamese Attendant Props!
            foreach (var bed in layout.beds)
            {
                bool fourth = bed.id == "4";
                Vector3 p = new Vector3(bed.x, 0, bed.z);
                if (!fourth)
                {
                    var root = Group("Bed " + bed.id, ResolveParent(permanent, p), p);
                    root.localRotation = Quaternion.Euler(0, bed.yaw, 0);
                    var proxy = Box("Bed clearance volume", new Vector3(0, 0.405f, 0),
                        new Vector3(layout.bedWidth, 0.81f, layout.bedLength), Mat("MetalPaint"), root, true);
                    if (art)
                    {
                        proxy.GetComponent<MeshRenderer>().enabled = false;
                        // Each Room 101 bed uses its own distinct sculpted hero mesh (Bed 1 neat, Bed 2 lived-in OBS101C, Bed 3 caregiver olive blanket + GIƯỜNG 03)!
                        string bedModel = bed.id == "2" ? "CTCC_LOC03_WardBedLived"
                            : bed.id == "3" ? "CTCC_LOC03_WardBedCaregiver"
                            : "CTCC_PROP_WardBed";
                        PlaceBlenderModel(bedModel, root, Vector3.zero, 0f, pairRB: true);
                        Decal("BedContact_" + bed.id, "BedContact", p + new Vector3(0, 0.01f, 0), Vector3.up, 1.38f, 2.48f, 0.24f, permanent, 0.88f);

                        var cabPos = p + new Vector3(0.74f, 0, bed.yaw == 0 ? 0.66f : -0.63f);
                        var cabinetRoot = Group("Tủ đầu giường " + bed.id, ResolveParent(permanent, cabPos), cabPos);
                        cabinetRoot.localRotation = root.localRotation;
                        var cabProxy = Box("Cabinet clearance", new Vector3(0, 0.36f, 0), new Vector3(0.54f, 0.72f, 0.45f), Mat("CabinetOld"), cabinetRoot, true);
                        cabProxy.GetComponent<Renderer>().enabled = false;
                        if (multiScene)
                            Ward101Cabinet(bed.id, cabPos, bed.yaw);
                        else
                            PlaceBlenderModel("CTCC_PROP_BedsideCabinet", cabinetRoot, Vector3.zero, 0f, pairRB: true);
                        Decal("CabContact_" + bed.id, "BedContact", cabPos + new Vector3(0, 0.01f, 0), Vector3.up, 0.72f, 0.64f, 0.22f, permanent, 0.78f);

                        // Iconic Vietnamese hospital ward storytelling props with authentic R (2012 abandoned) vs B (2005 operational) contrast!
                        if (bed.id == "1")
                        {
                            // Active 2005 operational IV stand & fresh sterile care tray appear ONLY in Layer B (cleared in abandoned 2012 R!)
                            var iv1Pos = p + new Vector3(-0.68f, 0f, 0.35f);
                            var iv1 = PlaceBlenderModel("CTCC_PROP_IVStand", report, iv1Pos, 25f, pairRB: false);
                            staticArchitecture.Add(iv1);
                            Decal("IVStand1_AO", "BedContact", iv1Pos + new Vector3(0f, 0.01f, 0f), Vector3.up, 0.66f, 0.66f, 0.16f, report, 0.58f);
                            var mat1 = PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", permanent, p + new Vector3(0.05f, 0f, -0.15f), 12f, pairRB: true, castShadows: false);
                            staticArchitecture.Add(mat1);
                            // Classic Vietnamese hospital attendant stool: neat upright in B (2005), shoved & knocked flat in R (2012)!
                            if (multiScene)
                            {
                                PlaceBlenderModel("CTCC_LOC03_WardStool", report, new Vector3(8.02f, 0f, 6.92f), 18f, pairRB: false, castShadows: false);
                                var stool1R = PlaceBlenderModel("CTCC_LOC03_WardStool", real, new Vector3(8.22f, 0f, 6.56f), 54f, pairRB: false, forceAged: true, castShadows: false);
                                GroundAt(stool1R, 0f, 92f);
                            }
                            else
                            {
                                var stool1 = PlaceBlenderModel("CTCC_LOC03_WardStool", permanent, new Vector3(8.02f, 0f, 6.92f), 18f, pairRB: true, castShadows: false);
                                staticArchitecture.Add(stool1);
                            }
                        }
                        else if (bed.id == "2")
                        {
                            // Vacuum thermos flask + enamel mug on Bed 2 cabinet: tidy in B (2005), pushed askew in R (2012) while keeping CH01_THERMOS upright!
                            if (multiScene)
                            {
                                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", report, cabPos + new Vector3(0f, 0.758f, 0f), bed.yaw + 18f, pairRB: false, castShadows: false);
                                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", real, cabPos + new Vector3(-0.04f, 0.758f, 0.05f), bed.yaw + 52f, pairRB: false, forceAged: true, castShadows: false);
                            }
                            else
                            {
                                PlaceBlenderModel("CTCC_PROP_ThermosAndMug", cabinetRoot, new Vector3(0f, 0.758f, 0f), 18f, pairRB: true, castShadows: false);
                            }
                            // Second rolling IV stand beside Bed 2 head: vertical in B (2005), bumped askew & tilted 5.5 deg in R (2012)!
                            var iv2Pos = p + new Vector3(-0.66f, 0f, 0.48f);
                            if (multiScene)
                            {
                                PlaceBlenderModel("CTCC_PROP_IVStand", report, iv2Pos, -42f, pairRB: false);
                                var iv2R = PlaceBlenderModel("CTCC_PROP_IVStand", real, iv2Pos + new Vector3(0.08f, 0f, -0.09f), -14f, pairRB: false, forceAged: true);
                                iv2R.transform.localRotation *= Quaternion.Euler(4.5f, 0f, -3.5f);
                            }
                            else
                            {
                                var iv2 = PlaceBlenderModel("CTCC_PROP_IVStand", permanent, iv2Pos, -42f, pairRB: true);
                                staticArchitecture.Add(iv2);
                            }
                            Decal("IVStand2_AO", "BedContact", iv2Pos + new Vector3(0f, 0.01f, 0f), Vector3.up, 0.66f, 0.66f, 0.16f, permanent, 0.60f);
                            // Iconic yellow Vietnamese honeycomb slippers beside Bed 2: neat pair in B, kicked askew in R!
                            if (multiScene)
                            {
                                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", report, p + new Vector3(0.66f, 0f, -0.08f), 61f, pairRB: false, castShadows: false);
                                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", real, p + new Vector3(0.46f, 0f, -0.34f), 146f, pairRB: false, forceAged: true, castShadows: false);
                            }
                            else
                            {
                                PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", permanent, p + new Vector3(0.66f, 0f, -0.08f), 61f, pairRB: true, castShadows: false);
                            }
                            // Second hospital attendant stool: tucked upright in B (2005), knocked sideways in R (2012)!
                            if (multiScene)
                            {
                                PlaceBlenderModel("CTCC_LOC03_WardStool", report, new Vector3(11.72f, 0f, 7.56f), -34f, pairRB: false, castShadows: false);
                                var stool2R = PlaceBlenderModel("CTCC_LOC03_WardStool", real, new Vector3(11.46f, 0f, 7.36f), 22f, pairRB: false, forceAged: true, castShadows: false);
                                GroundAt(stool2R, 0f, 88f);
                            }
                            else
                            {
                                var stool2 = PlaceBlenderModel("CTCC_LOC03_WardStool", permanent, new Vector3(11.72f, 0f, 7.56f), -34f, pairRB: true, castShadows: false);
                                staticArchitecture.Add(stool2);
                            }
                        }
                        else if (bed.id == "3")
                        {
                            // Under-bed washbasin & rolled sedge mat under Bed 3
                            PlaceBlenderModel("CTCC_PROP_WashbasinAndMat", real, p + new Vector3(0f, 0f, 0.08f), 172f, pairRB: false, forceAged: true, castShadows: false);
                        }
                    }
                }
                else if (art)
                {
                    // Child's smaller pair of honeycomb slippers left near Bed 4 / store edge in R (visual anchor for SFX-AN!)
                    PlaceBlenderModel("CTCC_PROP_HoneycombSlippers", real, new Vector3(10.85f, 0f, 3.85f), 125f, pairRB: false, scale: Vector3.one * 0.78f, castShadows: false);
                }

                // Period Vietnamese surface-mounted double wall outlet & rocker switch + conduit stub + bed number plaque (1-4)
                // Core v3.6.2 (DEC-V361-CH01-01 / D5): Beds 1-3 physical outlets stay on permanent; Bed 4 outlet & numbered plaques
                // Socket1..Socket4 belong exclusively to Layer R (real) for CH02 PZ01 so CH01 Layer B never leaks CH02 outlet clues!
                float back = bed.yaw == 0 ? 7.99f : 2.01f;
                float height = bed.yaw == 0 ? 0.92f : 1.31f;
                var direction = bed.yaw == 0 ? Vector3.back : Vector3.forward;
                if (art)
                {
                    bool isBed4 = bed.id == "4";
                    var outletParent = isBed4 ? real : permanent;
                    var outlet = PlaceBlenderModel("CTCC_ENV_WallOutlet", outletParent, new Vector3(bed.x, height, back), bed.yaw == 0 ? 0f : 180f, pairRB: !isBed4, castShadows: false);
                    if (!isBed4) staticArchitecture.Add(outlet);
                    Sign("Socket" + bed.id, "Socket" + bed.id, new Vector3(bed.x + 0.16f, height + 0.10f, back + direction.z * 0.015f),
                        direction, new Vector2(0.135f, 0.119f), real, metalBacking: false);
                }
                else
                {
                    Box("Outlet " + bed.id, new Vector3(bed.x, height, back), new Vector3(0.16f, 0.12f, 0.038f), Mat("Paper"), bed.id == "4" ? real : null);
                }
            }

            // Hero Rolling 2-Door Glass-and-Louver Steel Medical Cabinet blocking GATE-STORE
            var loc03Perm = ResolveParent(permanent, new Vector3(13.34f, 0, 3.62f));
            var loc03Rep = ResolveParent(report, new Vector3(12.0f, 0, 4.0f));
            var cupboard = Group("Tủ sắt kính 2 cánh · dấu bánh hướng kho", loc03Perm, new Vector3(13.34f, 0, 3.62f));
            var cabClosed = cupboard.localPosition;
            var cabOpen = cupboard.localPosition + new Vector3(0.02f, 0, 1.61f);
            if (multiScene)
            {
                zones["LOC03"].region.cabinet = cupboard;
                zones["LOC03"].region.cabinetClosed = cabClosed;
                zones["LOC03"].region.cabinetOpen = cabOpen;
            }
            else
            {
                world.cabinet = cupboard;
                world.cabinetClosed = cabClosed;
                world.cabinetOpen = cabOpen;
            }
            var cabCollider = Box("Cabinet frame", new Vector3(0, 1.04f, 0), new Vector3(0.48f, 2.06f, 1.36f), Mat("CabinetOld"), cupboard, true);
            if (art)
            {
                cabCollider.GetComponent<Renderer>().enabled = false;
                PlaceBlenderModel("CTCC_PROP_MedicalCabinet", cupboard, Vector3.zero, 0f, pairRB: true);
                Decal("MedicalCabAO", "BedContact", new Vector3(0, 0.01f, 0), Vector3.up, 0.60f, 1.48f, 0.18f, cupboard, 0.54f);
                Sign("Store", "Store", new Vector3(13.69f, 2.94f, 3.62f), Vector3.left, new Vector2(0.72f, 0.27f));
            }
            world.interactables.ConfigureCabinet(cupboard, cabClosed);

            // Store Room Dry Archive Shelving Unit (Kho giường)
            var dryShelf = Group("Tủ khô giữ đồ vật 101", loc03Perm, new Vector3(15.71f, 0, 2.61f));
            var shelfProxy = Box("Shelf base", new Vector3(0, 0.40f, 0), new Vector3(2.08f, 0.80f, 0.52f), Mat("Wood"), dryShelf, true);
            if (art)
            {
                shelfProxy.GetComponent<Renderer>().enabled = false;
                var shelf = PlaceBlenderModel("CTCC_PROP_DryShelf", dryShelf, Vector3.zero, 0f, pairRB: true);
                staticArchitecture.Add(shelf);
            }

            // F101 Branch B Modules: Denied Bay solid partition (A), Pending Privacy Curtain (B), & Refuted Destabilized Alcove (C)
            var hidden = Group("A · vách áp hồ sơ", loc03Rep);
            var pendingObj = Group("B · rèm giường 4", loc03Rep).gameObject;
            var refutedObj = Group("C · bất nhất giường 4", loc03Rep).gameObject;
            if (multiScene)
            {
                zones["LOC03"].region.deniedBay = hidden.gameObject;
                zones["LOC03"].region.pendingBay = pendingObj;
                zones["LOC03"].region.refutedBay = refutedObj;
            }
            else
            {
                world.deniedBay = hidden.gameObject;
                world.pendingBay = pendingObj;
                world.refutedBay = refutedObj;
            }
            // Keep exact collider names ("Denied bay front", "Denied bay return") queried by HospitalScene.CanSeeWardChange & InputQA!
            var deniedFrontCol = Box("Denied bay front", new Vector3(12.14f, 1.8f, 4.32f), new Vector3(3.14f, 3.6f, 0.16f), Mat("Bay"), hidden, true, tile: 2.2f);
            var deniedReturnCol = Box("Denied bay return", new Vector3(10.65f, 1.80f, 3.15f), new Vector3(0.16f, 3.6f, 2.28f), Mat("Bay"), hidden, true, tile: 2.2f);
            if (art)
            {
                // Seamless institutional split hospital partition (terrazzo cove skirting + DadoB + dado stripe + PlasterB + corner molding)
                deniedFrontCol.GetComponent<Renderer>().enabled = false;
                deniedReturnCol.GetComponent<Renderer>().enabled = false;
                Box("Denied front wainscot", new Vector3(12.14f, 0.575f, 4.32f), new Vector3(3.14f, 1.15f, 0.16f), Mat("DadoB"), hidden, false, tile: 2.4f);
                Box("Denied front plaster", new Vector3(12.14f, 2.375f, 4.32f), new Vector3(3.14f, 2.45f, 0.16f), Mat("PlasterB"), hidden, false, tile: 2.4f);
                Box("Denied front skirting", new Vector3(12.14f, 0.048f, 4.32f), new Vector3(3.18f, 0.096f, 0.19f), Mat("BaseTrim"), hidden, false, tile: 0.8f);
                Box("Denied front dado stripe", new Vector3(12.14f, 1.152f, 4.32f), new Vector3(3.16f, 0.024f, 0.176f), Mat("Frame"), hidden, false);

                Box("Denied return wainscot", new Vector3(10.65f, 0.575f, 3.15f), new Vector3(0.16f, 1.15f, 2.28f), Mat("DadoB"), hidden, false, tile: 2.4f);
                Box("Denied return plaster", new Vector3(10.65f, 2.375f, 3.15f), new Vector3(0.16f, 2.45f, 2.28f), Mat("PlasterB"), hidden, false, tile: 2.4f);
                Box("Denied return skirting", new Vector3(10.65f, 0.048f, 3.15f), new Vector3(0.19f, 0.096f, 2.32f), Mat("BaseTrim"), hidden, false, tile: 0.8f);
                Box("Denied return dado stripe", new Vector3(10.65f, 1.152f, 3.15f), new Vector3(0.176f, 0.024f, 2.30f), Mat("Frame"), hidden, false);

                Box("Denied corner guard", new Vector3(10.575f, 1.80f, 4.395f), new Vector3(0.055f, 3.60f, 0.055f), Mat("Frame"), hidden, false);
                Box("Denied ceiling cornice F", new Vector3(12.14f, 3.55f, 4.32f), new Vector3(3.18f, 0.10f, 0.21f), Mat("PlasterB"), hidden, false, tile: 2.0f);
                Box("Denied ceiling cornice R", new Vector3(10.65f, 3.55f, 3.15f), new Vector3(0.21f, 0.10f, 2.32f), Mat("PlasterB"), hidden, false, tile: 2.0f);
                Decal("DeniedFrontAO", "BedContact", new Vector3(12.14f, 0.012f, 4.44f), Vector3.up, 3.16f, 0.28f, 0.20f, hidden, 0.72f);
                Decal("DeniedReturnAO", "BedContact", new Vector3(10.53f, 0.012f, 3.15f), Vector3.up, 0.28f, 2.30f, 0.20f, hidden, 0.72f);
            }

            if (art)
            {
                // Interactive Blender Curtain Assembly for Bed 4 (track-anchored bunching + R partial curtain!)
                var bCurtain = PlaceBlenderModel("CTCC_ENV_CurtainAssembly", pendingObj.transform, new Vector3(10.68f, 2.74f, 4.27f), 0f, pairRB: false);
                RegisterCurtainMotion(bCurtain, wireInteractive: true);
                CapsuleTarget("CURTAIN-101", "Rèm che giường 4", new Vector3(12.25f, 1.50f, 4.27f), new Vector3(0.95f, 1.50f, 0.22f), pendingObj.transform);

                // Refuted (C) Layer B consequence (DEC-V361-CH01-01): wide-parted curtain + spreading damp wall + peeling plaster + CH01-PR01 crayon corner (ZERO wheel tracks in B!)
                var cCurtain = PlaceBlenderModel("CTCC_ENV_CurtainAssembly", refutedObj.transform, new Vector3(10.48f, 2.74f, 4.27f), 0f, pairRB: false, scale: new Vector3(0.18f, 1f, 1.22f));
                RegisterCurtainMotion(cCurtain, wireInteractive: false);
                Decal("RefutedBed4DampWall", "WaterRun", new Vector3(12.15f, 1.18f, 2.02f), Vector3.forward, 2.05f, 1.68f, 0.25f, refutedObj.transform, 0.92f);
                Decal("RefutedBed4PeelWall", "PaintLoss", new Vector3(11.95f, 1.52f, 2.02f), Vector3.forward, 1.48f, 1.05f, 0.25f, refutedObj.transform, 0.85f);
                Flat("CH01_PR01_CornerTrace", "CH01_PR01_Corner", new Vector3(12.62f, 0.015f, 3.18f), Vector3.up, new Vector2(0.30f, 0.30f), refutedObj.transform);
                Lamp("Refuted alcove cold highlight", LightType.Point, new Vector3(11.65f, 1.45f, 3.35f), 0.72f, 3.9f, new Color(0.60f, 0.80f, 0.88f), refutedObj.transform);

                // Curtain between Bed 1 & entrance sightline: permanent track + neat cloth in B (2005),
                // replaced by slipped-ring diagonally sagging Curtain_R (LIB-WARD-037) in R (2012) via DressClutter()!
                if (multiScene)
                {
                    PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainTrack", permanent,
                        new Vector3(6.52f, 2.75f, 5.68f), 0f, pairRB: true, scale: new Vector3(0.52f, 1f, 1f));
                    var midCurtainB = PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainCloth", report,
                        new Vector3(6.52f, 2.75f, 5.68f), 0f, pairRB: false, scale: new Vector3(0.52f, 1f, 1f));
                    RegisterCurtainMotion(midCurtainB, wireInteractive: false);
                }
                else
                {
                    var midCurtain = PlaceBlenderModel("CTCC_ENV_CurtainAssembly", permanent, new Vector3(6.52f, 2.75f, 5.68f), 0f, pairRB: true, scale: new Vector3(0.52f, 1f, 1f));
                    RegisterCurtainMotion(midCurtain, wireInteractive: false);
                }

                // Aged tattered R curtain partially drawn near Bed 4 alcove
                PlaceBlenderPart("CTCC_ENV_CurtainAssembly", "CurtainTrack", real,
                    new Vector3(10.72f, 2.74f, 4.28f), 0f, pairRB: false, forceAged: true);
            }
            else
            {
                Box("Soft partition proxy", new Vector3(11.85f, 1.68f, 4.25f), new Vector3(2.38f, 1.85f, 0.035f), Mat("Bay"), pendingObj.transform);
            }

            if (!art) return;
            DetailArchitecture();
            PropDetails();
            PlaceStorytellingDecals();
        }

        private void RegisterCurtainMotion(GameObject assembly, bool wireInteractive)
        {
            var clothTf = FindDescendant(assembly.transform, "CurtainCloth");
            if (clothTf == null) return;
            var mf = clothTf.GetComponent<MeshFilter>();
            if (mf != null)
            {
                if (multiScene) ZoneForTransform(clothTf)?.cloth.Add(mf);
                else movingCloth.Add(mf);
            }
            if (wireInteractive)
            {
                var openScale = new Vector3(clothTf.localScale.x * 0.28f, clothTf.localScale.y, clothTf.localScale.z * 1.25f);
                var closedPos = clothTf.localPosition;
                var openPos = closedPos + new Vector3(-0.74f, 0f, 0f);
                if (multiScene)
                {
                    zones["LOC03"].region.curtainCloth = clothTf;
                    zones["LOC03"].region.curtainClosedScale = clothTf.localScale;
                    zones["LOC03"].region.curtainOpenScale = openScale;
                    zones["LOC03"].region.curtainClosedPos = closedPos;
                    zones["LOC03"].region.curtainOpenPos = openPos;
                    zones["LOC03"].region.curtainHasPosTrack = true;
                }
                if (world.interactables != null)
                {
                    world.interactables.ConfigureCurtain(clothTf, clothTf.localScale, openScale, closedPos, openPos, true);
                }
            }
        }

        private void DetailArchitecture()
        {
            // HALL & STAFF Hero 1987 Structural RC Ceiling Girders, Portals, Cove Cornices & Galvanized Conduit Spines!
            // Flush ceiling/wall architectural trims rely on baked Cycles AO + URP SSAO + Dual GI (castShadows: false matches WardArch & avoids 4x shadow-pass amplification!)
            var hallBeams = PlaceBlenderModel("CTCC_HALL_CorridorBeams", permanent, new Vector3(4.0f, 0f, 8.0f), 0f, pairRB: true, castShadows: false);
            staticArchitecture.Add(hallBeams);
            var staffArch = PlaceBlenderModel("CTCC_STAFF_CorridorArch", permanent, new Vector3(0.05f, 0f, 8.0f), 0f, pairRB: true, castShadows: false);
            staticArchitecture.Add(staffArch);

            // Paired Chamfered RC Pilasters w/ Terrazzo Plinths, Hardwood Dado Rails & Riveted Satin-Inox Corner Guards
            // West wall (4 full pilasters); East wall (3 full pilasters — z=5.25 uses overhead EastDoor101Corbel to clear Door 101 & Form A/B/C!)
            foreach (float z in new[] { 1.0f, 5.25f, 9.50f, 13.75f })
            {
                var pilW = PlaceBlenderModel("CTCC_ENV_ColumnPilaster", permanent, new Vector3(2.63f, 0f, z), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(pilW);
            }
            foreach (float z in new[] { 1.0f, 9.50f, 13.75f })
            {
                var pilE = PlaceBlenderModel("CTCC_ENV_ColumnPilaster", permanent, new Vector3(5.37f, 0f, z), 180f, pairRB: true, castShadows: false);
                staticArchitecture.Add(pilE);
            }

            // Symmetric Hospital Hardwood Handrails & Stretcher Crash Bumpers on BOTH West & East HALL Walls (clear of doors & pilasters!)
            foreach (float z in new[] { 3.12f, 11.62f })
            {
                var railW = PlaceBlenderModel("CTCC_ENV_HandrailBay", permanent, new Vector3(2.50f, 0f, z), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(railW);
            }
            foreach (float z in new[] { 2.55f, 7.92f })
            {
                var railES = PlaceBlenderModel("CTCC_ENV_HandrailBay_Short", permanent, new Vector3(5.50f, 0f, z), 180f, pairRB: true, castShadows: false);
                staticArchitecture.Add(railES);
            }
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_HandrailBay", permanent, new Vector3(5.50f, 0f, 11.62f), 180f, pairRB: true, castShadows: false));

            // Elevated Modular Surface MEP Conduit Runs (y=3.16m cleanly CLEARS Room 101 transom 2.84m & enamel sign 3.08m!)
            foreach (float z in new[] { 3.10f, 7.30f, 11.50f })
            {
                var condE = PlaceBlenderModel("CTCC_ENV_ConduitRun", permanent, new Vector3(5.50f, 3.16f, z), 180f, pairRB: true, castShadows: false);
                staticArchitecture.Add(condE);
            }
            foreach (float z in new[] { 3.10f, 7.30f, 11.50f })
            {
                var condW = PlaceBlenderModel("CTCC_ENV_ConduitRun", permanent, new Vector3(2.50f, 3.14f, z), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(condW);
            }

            // Reusable HALL Wayfinding, Directory & Utility MEP Fittings (each standalone FBX w/ pure self-AO & crisp atlas!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_FloorMapBoard", permanent, new Vector3(5.49f, 1.62f, 11.45f), 180f, pairRB: true, castShadows: false));
            // Dual-sided hanging BladeSign dropped cleanly from ceiling at z=9.00 (50cm south of girder -> BOTH faces evenly lit!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_BladeSign", permanent, new Vector3(4.00f, 3.59f, 9.00f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_BreakerPanel", permanent, new Vector3(2.50f, 1.60f, 11.65f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_HandSanitizer", permanent, new Vector3(5.49f, 1.28f, 3.80f), 180f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_HandSanitizer", permanent, new Vector3(1.10f, 1.28f, 6.20f), 180f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_WallVentGrille", permanent, new Vector3(2.50f, 2.98f, 3.10f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_WallVentGrille", permanent, new Vector3(2.50f, 2.98f, 14.75f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_WallVentGrille", permanent, new Vector3(-0.99f, 2.98f, 6.80f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_HALL_WallVentGrille", permanent, new Vector3(-0.99f, 2.98f, 13.80f), 0f, pairRB: true, castShadows: false));

            // Hero Cycles-Baked Room 101 Structural Ceiling Beams, Corner Pilasters & Continuous Galvanized Conduits (replaces legacy primitive cubes!)
            var wardArch = PlaceBlenderModel("CTCC_LOC03_WardArch", permanent, new Vector3(9.70f, 0f, 5.00f), 0f, pairRB: true, castShadows: false);
            staticArchitecture.Add(wardArch);
            // DEC-V361-CH01-01 canon purity: Bed 4 vertical south-wall conduit drop exists ONLY in Layer R (meeting R-only physical WallOutlet #4!)
            PlaceBlenderModel("CTCC_LOC03_Bed4ConduitR", real, new Vector3(9.70f, 0f, 5.00f), 0f, pairRB: false, forceAged: true, castShadows: false);

            // Hero 1987 Wall-Hung Ceramic Hospital Handwashing Basin on Room 101 East Wall (physically grounds the existing 'Broken capillary line' leak!)
            var wardSink = PlaceBlenderModel("CTCC_LOC03_WardSink", permanent, new Vector3(13.68f, 0f, 6.57f), 90f, pairRB: true, castShadows: true);
            staticArchitecture.Add(wardSink);
            // Box-projected aged mercury-silver mirror face seated 3mm flush inside MirrorFrame (fixes pitch-black mirror glass!)
            var wardMirror = Flat("WardSink_TarnishedMirror", "TarnishedMirrorR", new Vector3(13.641f, 1.46f, 6.57f),
                Vector3.left, new Vector2(0.435f, 0.555f), permanent);
            var mirrorRend = wardMirror.GetComponent<Renderer>();
            if (mirrorRend != null)
            {
                AddFinish(new LayerFinish
                {
                    renderer = mirrorRend,
                    realMaterials = new[] { Mat("TarnishedMirrorR") },
                    reportMaterials = new[] { Mat("TarnishedMirrorB") }
                });
            }
            staticArchitecture.Add(wardMirror);
            Box("Ward sink collider", new Vector3(13.45f, 0.78f, 6.57f), new Vector3(0.46f, 0.42f, 0.62f), Mat("Ceramic"), permanent, solid: true)
                .GetComponent<Renderer>().enabled = false;
            Decal("WardSinkFloorAO", "BedContact", new Vector3(13.44f, 0.01f, 6.57f), Vector3.up, 0.66f, 0.96f, 0.22f, permanent, 0.68f);

            // Hero Cycles-Baked 1987 Block K-A Ground-Floor Reception Facade Cladding & Monumental Entry Portico Canopy
            // (Replaces ALL legacy primitive canopy cubes & seals the S1/Floor-2 gap while preserving exact ENTRY 1.80x2.42m clearance!)
            if (art)
            {
                var loc01Perm = multiScene ? zones["LOC01"].permanent : permanent;
                var kaGround = PlaceBlenderModel("CTCC_LOC01_KAGroundFacade", loc01Perm, new Vector3(4.0f, 0f, -8.06f), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(kaGround);
                var entryCanopy = PlaceBlenderModel("CTCC_LOC01_EntryCanopy", loc01Perm, new Vector3(4.0f, 0f, -8.08f), 0f, pairRB: true, castShadows: true);
                staticArchitecture.Add(entryCanopy);
                // Solid hidden colliders for the two structural portico columns (world x=1.88 & 6.12, z=-10.50)
                foreach (float cx in new[] { 1.88f, 6.12f })
                {
                    Box($"Canopy column col {cx:0.0}", new Vector3(cx, 1.40f, -10.50f), new Vector3(0.38f, 2.80f, 0.38f),
                        Mat("ExteriorConcrete"), loc01Perm, solid: true, isStatic: true).GetComponent<Renderer>().enabled = false;
                }
                // Hero Cycles-Baked Raised Brick Courtyard Planter & Organic Wet Tropical Soil Mound (replaces flat timber-bark boxes!)
                var planter = PlaceBlenderModel("CTCC_LOC01_PlanterCurbAndWalkway", loc01Perm, new Vector3(8.40f, 0f, -15.02f), 0f, pairRB: true, castShadows: false);
                staticArchitecture.Add(planter);
                Box("East planter collider", new Vector3(8.40f, 0.20f, -15.02f), new Vector3(4.56f, 0.40f, 3.94f),
                    Mat("WeatheredBrick"), loc01Perm, solid: true, isStatic: true).GetComponent<Renderer>().enabled = false;
            }
            else
            {
                Box("Courtyard entry canopy", new Vector3(4, 2.85f, -9.56f), new Vector3(4.55f, 0.22f, 2.92f), Mat("BaseTrim"), tile: 2f, isStatic: true);
                Box("Canopy column L", new Vector3(1.88f, 1.39f, -10.5f), new Vector3(0.29f, 2.78f, 0.29f), Mat("ExteriorFacade"), solid: true, tile: 2f, isStatic: true);
                Box("Canopy column R", new Vector3(6.12f, 1.39f, -10.5f), new Vector3(0.29f, 2.78f, 0.29f), Mat("ExteriorFacade"), solid: true, tile: 2f, isStatic: true);
                Box("Path edge", new Vector3(8.40f, 0.08f, -15.02f), new Vector3(4.5f, 0.17f, 3.89f), Mat("Exterior"), solid: true, isStatic: true);
            }
            // Inner Light Court (Sân sáng north of Room 101: x=[5.6..14.2], z=[8.1..14.1]) wet concrete paving & garden border
            Surface("Inner light court floor", new Vector3(9.9f, -0.14f, 11.1f), new Vector3(8.8f, 0.20f, 6.2f), "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.2f, isStatic: true);
            Box("Light court planter curb", new Vector3(9.9f, 0.06f, 11.6f), new Vector3(5.6f, 0.22f, 2.4f), Mat("WeatheredBrick"), isStatic: true);
            Box("Light court planter soil", new Vector3(9.9f, 0.16f, 11.6f), new Vector3(5.3f, 0.05f, 2.1f), Mat("Bark"), isStatic: true);

            // Authentic 3D Branching Blender Courtyard Trees (cây bàng / xà cừ) inside Inner Light Court & Front Courtyard
            var treeSpots = new (Vector3 pos, float yaw, float scale, bool variantA)[]
            {
                (new Vector3(8.6f, 0.12f, 11.7f), 28f, 0.72f, true),
                (new Vector3(11.6f, 0.12f, 11.5f), 142f, 0.76f, false),
                (new Vector3(8.75f, 0.24f, -14.8f), 45f, 1.08f, true),
            };
            foreach (var tr in treeSpots)
            {
                var tree = PlaceBlenderModel(tr.variantA ? "CTCC_ENV_CourtyardTree_A" : "CTCC_ENV_CourtyardTree_B",
                    permanent, tr.pos, tr.yaw, pairRB: tr.variantA, scale: Vector3.one * tr.scale, castShadows: false);
                staticArchitecture.Add(tree);
            }

            // DEC-WORLD-20 P1-5: Lush tropical Areca palms, cascading facade vines, 3D moss cushions & monsoon ferns
            // across LOC01 front courtyard, K-A South facade brise-soleil, portico canopy eaves & Inner Light Court!
            if (art)
            {
                var loc01Perm = multiScene ? zones["LOC01"].permanent : permanent;
                var loc01Real = multiScene ? zones["LOC01"].real : real;
                // Areca palm clusters flanking K-A reception wings & Inner Light Court (visible from Room 101 windows!)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArecaPalmCluster", loc01Perm, new Vector3(-2.65f, 0f, -9.25f), 28f, pairRB: false, scale: Vector3.one * 0.94f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArecaPalmCluster", loc01Perm, new Vector3(10.85f, 0f, -9.35f), 142f, pairRB: false, scale: Vector3.one * 0.98f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArecaPalmCluster", loc01Perm, new Vector3(7.15f, 0.24f, -15.45f), 64f, pairRB: false, scale: Vector3.one * 0.88f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_ArecaPalmCluster", permanent, new Vector3(10.05f, 0.14f, 12.15f), 205f, pairRB: false, scale: Vector3.one * 0.86f, castShadows: false));
                // Lush monsoon sword-fern clumps nestled under planters, portico corners & Inner Light Court
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", loc01Perm, new Vector3(9.65f, 0.24f, -13.95f), 15f, pairRB: false, scale: Vector3.one * 1.10f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", loc01Perm, new Vector3(7.45f, 0.24f, -13.85f), 125f, pairRB: false, scale: Vector3.one * 0.96f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", loc01Perm, new Vector3(-1.35f, 0f, -8.85f), 50f, pairRB: false, scale: Vector3.one * 1.05f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", loc01Perm, new Vector3(9.35f, 0f, -8.85f), 220f, pairRB: false, scale: Vector3.one * 1.05f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", permanent, new Vector3(7.25f, 0.14f, 11.45f), 85f, pairRB: false, scale: Vector3.one * 1.05f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_TropicalFernClump", permanent, new Vector3(12.25f, 0.14f, 11.35f), 265f, pairRB: false, scale: Vector3.one * 1.02f, castShadows: false));
                // Cascading 3D architectural facade vines (trau ba / than lan) draping down K-A South brise-soleil, portico & light court (Layer R!)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", loc01Real, new Vector3(-3.25f, 7.65f, -8.28f), 90f, pairRB: false, scale: new Vector3(1f, 1.15f, 1.10f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", loc01Real, new Vector3(11.45f, 7.65f, -8.28f), 90f, pairRB: false, scale: new Vector3(1f, 1.08f, 1.05f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", loc01Real, new Vector3(1.55f, 3.36f, -10.95f), 90f, pairRB: false, scale: new Vector3(0.85f, 0.72f, 0.78f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", loc01Real, new Vector3(6.45f, 3.36f, -10.95f), 90f, pairRB: false, scale: new Vector3(0.85f, 0.68f, 0.72f), castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_FacadeVineDrape", real, new Vector3(9.85f, 4.15f, 13.85f), 90f, pairRB: false, scale: new Vector3(1f, 1.15f, 1.25f), castShadows: false));
                // 3D velvety bryophyte damp moss cushions along planter curbs, canopy fascia & gate wall coping (Layer R!)
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", loc01Real, new Vector3(6.85f, 0.38f, -13.12f), 0f, pairRB: false, scale: Vector3.one * 1.05f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", loc01Real, new Vector3(9.95f, 0.38f, -16.92f), 180f, pairRB: false, scale: Vector3.one * 1.12f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", loc01Real, new Vector3(2.45f, 3.44f, -10.92f), 0f, pairRB: false, scale: Vector3.one * 0.92f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", loc01Real, new Vector3(5.65f, 3.44f, -10.92f), 180f, pairRB: false, scale: Vector3.one * 0.88f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", real, new Vector3(8.55f, 0.16f, 10.45f), 0f, pairRB: false, scale: Vector3.one * 1.08f, castShadows: false));
                staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallMossClump", real, new Vector3(11.35f, 0.16f, 10.45f), 180f, pairRB: false, scale: Vector3.one * 1.02f, castShadows: false));
            }

            // Enameled Beveled Institutional Signage (Room 101 sign sits crisply above overhead transom;
            // Emergency entrance uses the single 3D illuminated CTCC_PROP_EmergencyLightBox in DressLoc04Emergency — no duplicate flat sign!)
            Sign("Room 101 enamel", "Room101", new Vector3(5.485f, 3.08f, 4.75f), Vector3.left, new Vector2(0.68f, 0.255f));
            Sign("Phòng 101 inside", "Room101", new Vector3(5.715f, 3.06f, 4.74f), Vector3.right, new Vector2(0.54f, 0.205f));
            if (!art) Sign("Main emergency sign", "Emergency", new Vector3(4, 2.60f, 15.885f), Vector3.back, new Vector2(1.16f, 0.435f));
            Sign("Staff sign", "Staff", new Vector3(0, 2.67f, 0.29f), Vector3.back, new Vector2(0.97f, 0.365f));
            Sign("Staff cross door plaque HALL", "Staff", new Vector3(2.51f, 2.52f, 7.50f), Vector3.right, new Vector2(0.76f, 0.26f), permanent, metalBacking: true);
            Sign("Canopy letterboard", "Welcome", new Vector3(4, 3.44f, -11.04f), Vector3.back, new Vector2(2.62f, 0.88f));
            Sign("Demolition board", "Demolition", new Vector3(6.76f, 1.20f, -20.115f), Vector3.back, new Vector2(1.48f, 0.557f), real);
            Sign("Demolition marker return", "Demolition", new Vector3(6.76f, 1.20f, -19.885f), Vector3.forward, new Vector2(1.48f, 0.557f), real);

            // Framed Vietnamese Hospital Ward Regulations Notice Board inside Room 101 south wall
            Sign("WardRulesBoard", "WardRules", new Vector3(9.65f, 1.62f, 2.02f), Vector3.forward, new Vector2(0.56f, 0.74f));

            // Hero Perforated Stainless Waiting Hall Rows in Reception (LOC02 — 5 benches, authentic Vietnamese hospital waiting area!)
            // Preserves full 2.8m main entry->corridor axis (x in [2.6..5.4]), AP02 (4,-3.3), AP03 (6.55,-4.10), STAIRWELL & corner plant!
            var loc02Benches = new (string tag, Vector3 pos, float yaw, float lenScale)[]
            {
                ("EastS",   new Vector3(8.36f, 0f, multiScene ? -5.86f : -5.50f),  0f, 1.00f),
                ("EastN",   new Vector3(8.36f, 0f, multiScene ? -3.59f : -2.98f), 0f, 1.00f),
                ("CenterE", new Vector3(6.05f, 0f, -5.65f),  0f, 0.84f),
                ("SouthE",  new Vector3(6.72f, 0f, -7.42f), 90f, 1.00f),
                ("SouthW",  new Vector3(1.26f, 0f, -7.42f), 90f, 1.00f),
            };
            foreach (var b in loc02Benches)
            {
                var sc = Mathf.Approximately(b.lenScale, 1f) ? (Vector3?)null : new Vector3(1f, 1f, b.lenScale);
                bool askew = multiScene && b.tag is "CenterE" or "EastS" or "SouthE";
                var benchGo = PlaceBlenderModel("CTCC_LOC02_WaitingBench", askew ? report : permanent, b.pos, b.yaw, pairRB: !askew, scale: sc);
                if (askew)
                {
                    var (rDelta, rYaw) = b.tag switch
                    {
                        "CenterE" => (new Vector3(0.05f, 0f, 0.07f), 11.5f),
                        "EastS"   => (new Vector3(-0.08f, 0f, -0.05f), -8.5f),
                        _         => (new Vector3(0.06f, 0f, 0.08f), 9.0f),
                    };
                    PlaceBlenderModel("CTCC_LOC02_WaitingBench", real, b.pos + rDelta, b.yaw + rYaw, false, true, scale: sc);
                }
                bool rotated = Mathf.Abs(b.yaw) > 45f;
                float len = 2.08f * b.lenScale;
                var colSize = rotated ? new Vector3(len, 0.76f, 0.56f) : new Vector3(0.56f, 0.76f, len);
                Box("Bench collider " + b.tag, b.pos + new Vector3(0f, 0.38f, 0f), colSize, Mat("Steel"), permanent, solid: true)
                    .GetComponent<Renderer>().enabled = false;
                staticArchitecture.Add(benchGo);
                Decal("BenchAO_" + b.tag, "BedContact", b.pos + new Vector3(0f, 0.01f, 0f), Vector3.up,
                    rotated ? len + 0.20f : 0.78f, rotated ? 0.78f : len + 0.20f, 0.22f, permanent, 0.78f);
            }

            // Corridor PA Intercom Speaker outside Room 101 (visually anchors CH01-PA01..03 broadcasts; riser meets y=3.16m conduit!)
            var pa = PlaceBlenderModel("CTCC_PROP_PASpeaker", permanent, new Vector3(5.50f, 2.62f, 3.35f), 90f, pairRB: true, castShadows: false);
            staticArchitecture.Add(pa);

            // Corridor Wall-Mounted PCCC Fire Extinguisher & Alarm Bell Station (mounted flush on West wall x=2.50, cleanly clear of z=5.25 pilaster!)
            var ext = PlaceBlenderModel("CTCC_PROP_FireExtinguisher", permanent, new Vector3(2.592f, 0.95f, 5.66f), -90f, pairRB: true, castShadows: false);
            staticArchitecture.Add(ext);

            // Medical Foot-Pedal Waste Bin inside Room 101 near entrance corner
            var bin = PlaceBlenderModel("CTCC_PROP_PedalBin", permanent, new Vector3(6.12f, 0f, 2.38f), 32f, pairRB: true, castShadows: false);
            staticArchitecture.Add(bin);
        }

        private void PlaceStorytellingDecals()
        {
            // Moisture follows the failed flashing at one jamb. The other sills drain more cleanly.
            Decal("WindowWaterRun_1", "WaterRun", new Vector3(7.61f, .69f, 8f), Vector3.back, 1.81f, 1.15f, .22f, real, .78f, -4f);
            Decal("WindowWaterRun_2", "CH01_LimeRunoff", new Vector3(10.68f, .65f, 8f), Vector3.back, .90f, .99f, .18f, real, .49f, 4f);
            // Rain leak running down corridor pilaster conduit
            Decal("CorridorPipeWater", "WaterRun", new Vector3(2.50f, 1.48f, 4.39f), Vector3.right, 1.65f, 2.45f, 0.25f, real, 0.86f);

            // 2. Glistening mirror-wet monsoon puddles on terrazzo floor beneath Room 101 north windows + corridor foot track!
            Decal("WindowFloorDamp_1", "PuddleMirror", new Vector3(7.45f, 0.01f, 7.35f), Vector3.up, 2.25f, 1.38f, 0.14f, real, 0.92f, 6f, 22f);
            Decal("WindowFloorDamp_2", "PuddleMirror", new Vector3(10.25f, 0.01f, 7.22f), Vector3.up, 2.55f, 1.55f, 0.14f, real, 0.95f, -8f, 22f);
            Decal("CorridorFloorDamp", "DampFloor", new Vector3(4.55f, 0.01f, 5.45f), Vector3.up, 1.45f, 3.65f, 0.22f, real, 0.80f);

            // 3. Blistered peeling limewash patches with raised normal relief (exposing ochre undercoat, grey mortar & brick core)
            // Keep PaintLoss_Corridor cleanly above the 1.15m dado border (y=1.82m, h=1.12m => 1.26..2.38m) so it never smears across the dado seam!
            Decal("PaintLoss_East", "PaintLoss", new Vector3(13.70f, 1.82f, 6.25f), Vector3.left, 1.55f, 1.12f, 0.25f, real, 0.92f);
            Decal("PaintLoss_South", "PaintLoss", new Vector3(8.85f, 1.80f, 2.00f), Vector3.forward, 1.45f, 1.05f, 0.25f, real, 0.85f);
            Decal("PaintLoss_Corridor", "PaintLoss", new Vector3(5.50f, 1.82f, 6.55f), Vector3.left, 1.42f, 1.12f, 0.25f, real, 0.90f);
            Decal("PaintLoss_DoorHeader", "PaintLoss", new Vector3(5.50f, 2.72f, 3.85f), Vector3.left, 1.05f, 0.82f, 0.25f, real, 0.82f);

            // 4. Capillary rising damp + chalky white efflorescence along floor skirting (authentic Vietnamese monsoon aging!)
            Decal("BaseGrime_North101", "WallBaseGrime", new Vector3(9.75f, 0.34f, 8.00f), Vector3.back, 7.60f, 0.68f, 0.25f, real, 0.85f);
            Decal("BaseGrime_East101", "WallBaseGrime", new Vector3(13.70f, 0.34f, 5.85f), Vector3.left, 3.40f, 0.68f, 0.25f, real, 0.82f);
            Decal("BaseGrime_CorridorE", "WallBaseGrime", new Vector3(5.50f, 0.34f, 2.40f), Vector3.left, 3.80f, 0.68f, 0.25f, real, 0.82f);
            Decal("BaseGrime_CorridorE2", "WallBaseGrime", new Vector3(5.50f, 0.34f, 7.60f), Vector3.left, 4.40f, 0.68f, 0.25f, real, 0.82f);

            // 5. Concentrated iron-oxide rust streaks weeping below steel window corners & Room 101 enamel plaque
            Decal("RustWindow_1", "RustRun", new Vector3(8.38f, 0.82f, 8.00f), Vector3.back, 0.32f, 0.68f, 0.25f, real, 0.90f);
            Decal("RustWindow_2", "RustRun", new Vector3(11.28f, 0.82f, 8.00f), Vector3.back, 0.32f, 0.68f, 0.25f, real, 0.90f);
            Decal("RustRoomSign", "RustRun", new Vector3(5.50f, 2.86f, 4.46f), Vector3.left, 0.22f, 0.42f, 0.25f, real, 0.82f);

            // 6. Core Gameplay Clue (CH02 Layer R PZ01 ONLY — DEC-V361-CH01-01 removes wheel marks from CH01 Layer B!):
            Decal("FourthBedWheelMarks_R", "WheelMarks", new Vector3(11.66f, 0.01f, 3.25f), Vector3.up, 1.32f, 2.48f, 0.25f, real, 0.95f);

            // 7. Upgrade #7 Dedicated Organic Weathering Decal Pass (BOTH Layer R 2012 & lived-in Layer B 1987-2005!)
            // 7a. Ceiling T8 fluorescent ballast heat halos around all 7 fixtures
            var tubeSpots = new (string tag, Vector3 pos, float roll)[]
            {
                ("HallS", new Vector3(4.00f, 3.595f, 4.75f), 0f),
                ("HallN", new Vector3(4.00f, 3.595f, 10.60f), 0f),
                ("RecW", new Vector3(2.15f, 3.595f, -3.20f), 0f),
                ("RecE", new Vector3(6.32f, 3.595f, -4.58f), 0f),
                ("R101W", new Vector3(7.70f, 3.595f, 6.55f), 90f),
                ("R101E", new Vector3(11.65f, 3.595f, 3.45f), 90f),
                ("StaffS", new Vector3(0.05f, 3.595f, 3.85f), 0f),
                ("StaffN", new Vector3(0.05f, 3.595f, 11.80f), 0f),
            };
            foreach (var ts in tubeSpots)
            {
                Decal("TubeHalo_B_" + ts.tag, "TubeYellowStain", ts.pos, Vector3.down, 1.85f, 0.86f, 0.22f, report, 0.42f, ts.roll);
                Decal("TubeHalo_R_" + ts.tag, "TubeYellowStain", ts.pos, Vector3.down, 2.00f, 0.96f, 0.22f, real, 0.82f, ts.roll);
            }

            // 7b. Hospital stretcher rubber wheel drag tracks down terrazzo corridors & reception threshold
            var dragSpots = new (string tag, Vector3 pos, float w, float h, float roll)[]
            {
                ("RecEntry", new Vector3(4.00f, 0.01f, -1.85f), 1.45f, 3.20f, 2f),
                ("HallS", new Vector3(4.00f, 0.01f, 2.55f), 1.45f, 4.10f, 0f),
                ("HallMid", new Vector3(4.02f, 0.01f, 7.65f), 1.45f, 4.40f, -2f),
                ("HallN", new Vector3(3.98f, 0.01f, 12.60f), 1.45f, 4.10f, 1f),
                ("StaffLaneS", new Vector3(0.05f, 0.01f, 5.45f), 1.25f, 4.00f, 0f),
                ("StaffLaneN", new Vector3(0.05f, 0.01f, 11.80f), 1.25f, 4.20f, 1f),
            };
            foreach (var ds in dragSpots)
            {
                Decal("StretcherTrack_B_" + ds.tag, "StretcherDragTrack", ds.pos, Vector3.up, ds.w, ds.h, 0.20f, report, 0.44f, ds.roll);
                Decal("StretcherTrack_R_" + ds.tag, "StretcherDragTrack", ds.pos, Vector3.up, ds.w, ds.h, 0.20f, real, 0.82f, ds.roll);
            }

            // 7c. Terrazzo wall-base rain seepage & tropical limewash damp (subtle lived-in B + heavy decayed R)
            var seepSpots = new (string tag, Vector3 pos, Vector3 n, float w, float bAlpha, float rAlpha)[]
            {
                ("RecEast", new Vector3(8.48f, 0.36f, -5.20f), Vector3.left, 4.60f, 0.34f, 0.84f),
                ("RecWest", new Vector3(-0.98f, 0.36f, -6.20f), Vector3.right, 3.40f, 0.32f, 0.82f),
                ("HallWestS", new Vector3(2.50f, 0.36f, 3.60f), Vector3.right, 4.40f, 0.34f, 0.86f),
                ("HallWestN", new Vector3(2.50f, 0.36f, 11.40f), Vector3.right, 5.20f, 0.34f, 0.86f),
                ("HallEastN", new Vector3(5.50f, 0.36f, 11.40f), Vector3.left, 4.80f, 0.32f, 0.85f),
                ("StaffWestS", new Vector3(-0.98f, 0.36f, 5.20f), Vector3.right, 5.40f, 0.32f, 0.84f),
                ("StaffWestN", new Vector3(-0.98f, 0.36f, 12.20f), Vector3.right, 5.20f, 0.30f, 0.85f),
                ("StaffEastN", new Vector3(1.10f, 0.36f, 12.00f), Vector3.left, 4.60f, 0.28f, 0.82f),
                ("R101South", new Vector3(9.75f, 0.36f, 2.00f), Vector3.forward, 6.20f, 0.32f, 0.86f),
                ("R101NorthB", new Vector3(9.75f, 0.36f, 8.00f), Vector3.back, 6.80f, 0.34f, 0f),
            };
            foreach (var sp in seepSpots)
            {
                if (sp.bAlpha > 0f)
                    Decal("TerrazzoSeep_B_" + sp.tag, "TerrazzoRainSeep", sp.pos, sp.n, sp.w, 0.72f, 0.24f, report, sp.bAlpha);
                if (sp.rAlpha > 0f)
                    Decal("TerrazzoSeep_R_" + sp.tag, "TerrazzoRainSeep", sp.pos, sp.n, sp.w, 0.76f, 0.24f, real, sp.rAlpha);
            }
        }

        private void PropDetails()
        {
            // Legacy greybox/single-scene stretcher fallback (M2 DressLoc04Emergency places high-fidelity EmergencyStretcher!)
            if (!multiScene)
            {
                var trolley = Group("Cáng kiểm kích thước", permanent, new Vector3(7.17f, 0, 19.13f));
                trolley.localRotation = Quaternion.Euler(0, 16, 0);
                PlaceBlenderModel("CTCC_PROP_TransportTrolley", trolley, Vector3.zero, 0f, pairRB: true, forceAged: true);
                Box("Trolley clearance proxy", new Vector3(0, 0.43f, 0), new Vector3(0.72f, 0.86f, 2.05f), Mat("Steel"), trolley, true)
                    .GetComponent<Renderer>().enabled = false;
            }

            // Sculpted Blender Patient Canvas Bag in Room 101 Store (Kho giường)
            PlaceBlenderModel("CTCC_PROP_PatientBag", real, new Vector3(14.95f, 0.865f, 2.65f), 24f, pairRB: false, forceAged: true);
            for (int i = 0; i < 3; i++)
                Box("Folder", new Vector3(15.59f + 0.13f * i, 0.878f + i * 0.016f, 2.51f), new Vector3(0.28f, 0.013f, 0.26f),
                    Mat(i == 0 ? "Paper" : "KraftPaper"), real);
        }

        private void MarkInteractions()
        {
            CapsuleTarget("GATE-CONG", "Cổng phụ", new Vector3(4, 1.28f, -20.12f), new Vector3(1.10f, 1.18f, 0.22f));
            CapsuleTarget("SEAM", "Thử ra cổng", new Vector3(4, 1.09f, -20.46f), new Vector3(2, 1.6f, 0.2f));
            CapsuleTarget("AN01", "Sổ trực", new Vector3(1.95f, 1.17f, -3.42f), new Vector3(0.36f, 0.23f, 0.40f));
            CapsuleTarget("BOARD", "Phiếu bàn giao 101", new Vector3(2.14f, 1.21f, -2.91f), new Vector3(0.30f, 0.30f, 0.55f));
            // Core v3.6.2 (DEC-V36-CH01-01): E10a moved from ground canvas bag to the East Gate Pillar iron mailbox (MAILBOX in DressLoc01Exterior).
            CapsuleTarget("AN02", "Điểm neo phòng 101", new Vector3(6.51f, 0.55f, 5.14f), new Vector3(0.59f, 0.45f, 0.33f));

            // Hero Blender Wooden Clipboard F101 on Room 101 Wall (yaw=-90 faces +X into Room 101 so steel spring clip & pen sit cleanly in front!)
            if (art)
            {
                PlaceBlenderModel("CTCC_PROP_ClipboardF101", permanent, new Vector3(5.72f, 1.37f, 5.50f), -90f, pairRB: false, castShadows: false);
            }
            else
            {
                var file = Group("Bảng kẹp tại phòng 101", ResolveParent(permanent, new Vector3(5.758f, 1.37f, 5.50f)), new Vector3(5.758f, 1.37f, 5.50f));
                Box("Wall board", Vector3.zero, new Vector3(0.065f, 0.42f, 0.315f), Mat("DoorWood"), file);
            }
            CapsuleTarget("F101", "Xử lý phiếu 101", new Vector3(5.811f, 1.37f, 5.50f), new Vector3(0.14f, 0.52f, 0.52f));
            CapsuleTarget("OBS101A", "Dấu sử dụng tại vị trí giường 4", new Vector3(11.05f, 0.28f, 3.35f), new Vector3(0.86f, 0.44f, 0.90f), report);
            CapsuleTarget("OBS101B", "Thẻ bàn giao giường 4 (AS-05B)", new Vector3(11.35f, 1.34f, 4.48f), new Vector3(0.42f, 0.48f, 0.22f), report);
            CapsuleTarget("OBS101C", "Phiếu chuyển giường 02 (Đã hoàn tất)", new Vector3(10.25f, 0.84f, 5.92f), new Vector3(0.42f, 0.46f, 0.28f), report);
            CapsuleTarget("LAN_TALK", "Trò chuyện với Lan", new Vector3(2.17f, 1.57f, -3.24f), new Vector3(0.32f, 0.58f, 0.60f), report);
            CapsuleTarget("OBS_CLOCK_0317", "Đồng hồ treo tường (Dừng ở 03:17)", new Vector3(-0.92f, 2.42f, -3.26f), new Vector3(0.46f, 0.80f, 0.56f), permanent);
            CapsuleTarget("LIST", "Bản kê ba giường", new Vector3(6.65f, 1.34f, 2.127f), new Vector3(0.54f, 0.58f, 0.13f), real);
            CapsuleTarget("SOCKETS", "Bốn vị trí ổ cắm", new Vector3(11.54f, 1.31f, 2.115f), new Vector3(0.53f, 0.37f, 0.18f), real);
            CapsuleTarget("WHEELS", "Dấu bánh xe", new Vector3(11.66f, 0.10f, 3.57f), new Vector3(0.89f, 0.21f, 1.05f), real);
            CapsuleTarget("PZ01", "Đối chiếu chỗ kê giường", new Vector3(13.06f, 1.28f, 3.62f), new Vector3(0.18f, 0.66f, 0.51f), real);

            var loc03Perm = ResolveParent(permanent, new Vector3(14f, 0f, 3.6f));
            var storeObj = Group("E11 · physical provenance", loc03Perm).gameObject;
            var store = storeObj.transform;
            CapsuleTarget("DRAW1", "Mảnh tranh 1", new Vector3(14.68f, 0.98f, 2.73f), new Vector3(0.27f, 0.18f, 0.2f), store);
            CapsuleTarget("DRAW2", "Mảnh tranh 2", new Vector3(15.27f, 0.98f, 2.76f), new Vector3(0.29f, 0.18f, 0.23f), store);
            CapsuleTarget("DRAW3", "Mảnh tranh 3", new Vector3(16.30f, 1.807f, 2.76f), new Vector3(0.30f, 0.20f, 0.26f), store);
            CapsuleTarget("WRIST", "Vòng C01", new Vector3(15.71f, 0.972f, 2.76f), new Vector3(0.24f, 0.21f, 0.24f), store);
            CapsuleTarget("TRANSFER", "Phiếu chuyển 101/4", new Vector3(16.13f, 0.98f, 2.75f), new Vector3(0.30f, 0.20f, 0.25f), store);
            CapsuleTarget("G02", "Cửa cấp cứu", new Vector3(4, 1.25f, 15.82f), new Vector3(1.04f, 0.88f, 0.18f));
            CapsuleTarget("G02", "Cửa cấp cứu", new Vector3(0.05f, 1.25f, 15.82f), new Vector3(1.04f, 0.88f, 0.18f));
            CapsuleTarget("EXIT", "Sổ giao ca · cấp cứu", new Vector3(2.15f, 1.05f, 20.84f), new Vector3(0.72f, 0.64f, 0.54f));

            var statusAObj = Group("Biển xác nhận", loc03Perm).gameObject;
            var statusBObj = Group("Biển chờ", loc03Perm).gameObject;
            var statusCObj = Group("Biển phản chứng", loc03Perm).gameObject;
            if (multiScene)
            {
                zones["LOC03"].region.storeClues = storeObj;
                zones["LOC03"].region.statusA = statusAObj;
                zones["LOC03"].region.statusB = statusBObj;
                zones["LOC03"].region.statusC = statusCObj;
            }
            else
            {
                world.storeClues = storeObj;
                world.statusA = statusAObj;
                world.statusB = statusBObj;
                world.statusC = statusCObj;
            }
            if (!art) return;

            world.inspectImages = Array.ConvertAll(new[]
            {
                "F101", "F101_Back", "F101_SignedA", "F101_SignedB", "F101_SignedC",
                "F101_Back_Indent_Normal", "F101_Back_Indent_Mask",
                "ObsCard", "ObsCard_Back",
                "ObsCard_Back_Indent_Normal", "ObsCard_Back_Indent_Mask",
                "Doc_Bed2Transfer", "Doc_Bed2Transfer_Back",
                "Doc_Bed3Meds", "Doc_Bed3Meds_Back",
                "Doc_ShiftGuide", "Doc_ShiftGuide_Back",
                "Doc_WardOverflow", "Doc_DutyRoster", "Calendar2005",
                "Doc_BayEnvelopeFront", "Doc_BayEnvelopeBack", "Doc_BayEnvelopeFlap", "Doc_BayEnvelopeFlapInner",
                "Doc_BayLetter", "Doc_BayLetter_Back",
                "Doc_BayNote", "Doc_BayNote_Back", "Doc_BayNote_Normal",
                "Doc_LanLetter2005", "Doc_LanLetter2005_Back", "Doc_LanLetter2005_Normal",
                "Doc_Newspaper2005", "Doc_Newspaper2005_Back", "Doc_Newspaper2005_Normal",
                "Doc_KeyCTag", "Doc_KeyCTag_Back", "Doc_KeyCTag_Normal", "Doc_KeyCTag_Mask",
                "Doc_PhoneScreen",
                "Doc_Ch05_PostedMap2005", "Doc_Ch05_AsBuilt2004_E05",
                "BedList", "Transfer", "Drawing",
                "DrawingPiece1", "DrawingPiece2", "DrawingPiece3"
            }, id => new InspectImage { id = id, image = Tex(id) });

            // 3D Physical Inspector / Inventory / Interactive Hardware Model Templates (hidden container cloned on demand!)
            var templates = Group("Inspect3DTemplates", world.transform);
            var envTmpl = PlaceBlenderModel("CTCC_PROP_BayEnvelope", templates, Vector3.zero, 0f, pairRB: false);
            envTmpl.SetActive(false);
            var envInteractiveTmpl = PlaceBlenderModel("CTCC_PROP_EnvelopeInteractive", templates, Vector3.zero, 0f, pairRB: false);
            envInteractiveTmpl.SetActive(false);
            var gateKeyTmpl = PlaceBlenderModel("CTCC_PROP_GateKey", templates, Vector3.zero, 0f, pairRB: false);
            gateKeyTmpl.SetActive(false);
            var wingCKeyTmpl = PlaceBlenderModel("CTCC_PROP_WingCKey", templates, Vector3.zero, 0f, pairRB: false);
            wingCKeyTmpl.SetActive(false);
            var wristTmpl = PlaceBlenderModel("CTCC_PROP_WristbandC01", templates, Vector3.zero, 0f, pairRB: false);
            wristTmpl.SetActive(false);
            var phoneTmpl = PlaceBlenderModel("CTCC_PROP_MinhPhone", templates, Vector3.zero, 0f, pairRB: false);
            var phoneScreen = Flat("PhoneScreenFace", "Doc_PhoneScreen", new Vector3(0f, 0.023f, -0.0082f), Vector3.back, new Vector2(0.041f, 0.051f), phoneTmpl.transform);
            if (phoneScreen != null) phoneScreen.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            phoneTmpl.SetActive(false);

            // DEC-V39 First-Person Articulated Hand + 2005 Ballpoint Pen + Hospital Rubber Stamp (holder preserves native FBX -90X conversion, 0 colliders!)
            GameObject MakeNativeToolTemplate(string fbxName, bool castShadows)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + fbxName + ".fbx");
                if (prefab == null) throw new InvalidOperationException("Missing DEC-V39 tool FBX: " + fbxName);
                var holder = new GameObject(fbxName + "_Template");
                holder.transform.SetParent(templates, false);
                holder.transform.localPosition = Vector3.zero;
                holder.transform.localRotation = Quaternion.identity;
                holder.transform.localScale = Vector3.one;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.transform.localPosition = Vector3.zero;
                foreach (var col in holder.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
                foreach (var rend in holder.GetComponentsInChildren<Renderer>(true))
                {
                    rend.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    if (rend is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                    var orig = rend.sharedMaterials;
                    var mapped = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        string raw = orig[i] != null ? CleanMatName(orig[i].name) : "";
                        mapped[i] = materials.TryGetValue(raw, out var found) ? found : Mat(ReportKey(raw));
                    }
                    rend.sharedMaterials = mapped;
                }
                holder.SetActive(false);
                return holder;
            }
            var minhHandTmpl = MakeNativeToolTemplate("CTCC_CHR_MinhHand_FP", castShadows: false);
            var minhHandLeftTmpl = MakeNativeToolTemplate("CTCC_CHR_MinhHand_Left_FP", castShadows: false);
            var ballpointPenTmpl = MakeNativeToolTemplate("CTCC_PROP_BallpointPen", castShadows: false);
            var rubberStampTmpl = MakeNativeToolTemplate("CTCC_PROP_RubberStamp", castShadows: false);
            // DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-2): CH03 physical 3D inspection templates
            var e03LedgerTmpl = MakeNativeToolTemplate("CTCC_PROP_PatientRegisterE03", castShadows: false);
            var c12BoxTmpl = MakeNativeToolTemplate("CTCC_PROP_UnnamedBoxC12", castShadows: false);
            var c02BagTmpl = MakeNativeToolTemplate("CTCC_PROP_KnittingBagC02", castShadows: false);

            world.inspectModels = new[]
            {
                new InspectModel { id = "E10a", template = envTmpl },
                new InspectModel { id = "ENVELOPE_3D", template = envInteractiveTmpl },
                new InspectModel { id = "GATE_KEY", template = gateKeyTmpl },
                new InspectModel { id = "WINGC_KEY", template = wingCKeyTmpl },
                new InspectModel { id = "WRIST", template = wristTmpl },
                new InspectModel { id = "PHONE", template = phoneTmpl },
                new InspectModel { id = "MINH_HAND", template = minhHandTmpl },
                new InspectModel { id = "MINH_HAND_LEFT", template = minhHandLeftTmpl },
                new InspectModel { id = "BALLPOINT_PEN", template = ballpointPenTmpl },
                new InspectModel { id = "RUBBER_STAMP", template = rubberStampTmpl },
                new InspectModel { id = "E03_LEDGER", template = e03LedgerTmpl },
                new InspectModel { id = "C12_BOX", template = c12BoxTmpl },
                new InspectModel { id = "C02_BAG", template = c02BagTmpl }
            };

            // Ground bag & envelope at (3.17, 0, -21.44) removed per Core v3.6.2 (replaced by East Gate Pillar iron mailbox).

            var notice = new Vector3(5.492f, 1.92f, 5.96f);
            Sign("Form A", "FileA", notice, Vector3.left, new Vector2(0.91f, 0.34f), statusAObj.transform);
            Sign("Form B", "FileB", notice, Vector3.left, new Vector2(0.91f, 0.34f), statusBObj.transform);
            // Subtle neutral ward-side indicator for Unverified (B): clipped provisional review slip hanging off Bed 4 chart frame
            var unvTag = Box("Unverified bed4 review tag", new Vector3(11.18f, 1.38f, 4.54f), new Vector3(0.105f, 0.135f, 0.008f), Mat("Paper"), statusBObj.transform);
            unvTag.transform.localRotation = Quaternion.Euler(0f, 145f, -4f);
            var unvClip = Box("Unverified bed4 tag clip", new Vector3(11.18f, 1.448f, 4.54f), new Vector3(0.032f, 0.018f, 0.016f), Mat("Brass"), statusBObj.transform);
            unvClip.transform.localRotation = Quaternion.Euler(0f, 145f, -4f);
            Sign("Form C", "FileC", notice, Vector3.left, new Vector2(0.91f, 0.34f), statusCObj.transform);

            // Readable world-space document sheets atop physical props (F101 wall sheet dynamically swaps on A/B/C!)
            var f101WallFlat = Flat("F101", "F101", new Vector3(5.730f, 1.364f, 5.50f), Vector3.right, new Vector2(0.222f, 0.310f));
            var f101WallMr = f101WallFlat.GetComponent<Renderer>();
            if (multiScene)
            {
                zones["LOC03"].region.f101WallRenderer = f101WallMr;
                zones["LOC03"].region.f101MatPending = Mat("F101");
                zones["LOC03"].region.f101MatA = Mat("F101_SignedA");
                zones["LOC03"].region.f101MatB = Mat("F101_SignedB");
                zones["LOC03"].region.f101MatC = Mat("F101_SignedC");
            }
            else
            {
                world.f101WallRenderer = f101WallMr;
                world.f101MatPending = Mat("F101");
                world.f101MatA = Mat("F101_SignedA");
                world.f101MatB = Mat("F101_SignedB");
                world.f101MatC = Mat("F101_SignedC");
            }
            var receptionBoard = Flat("Reception F101 sheet", "F101", new Vector3(2.12f, 1.133f, -2.90f),
                Vector3.up, new Vector2(0.25f, 0.349f));
            if (multiScene) zones["LOC02"].region.receptionBoard = receptionBoard;

            // CH01-R Grounded Bed 4 Chart Holder (hidden cleanly behind deniedBay on F101 Affirmed per D5!), Bed 4 Blanket/Slippers trace, & Bed 2 Transfer Comparison Chart!
            var loc03RepRoot = ResolveParent(report, new Vector3(11.35f, 0f, 4.48f));
            var bed4Holder = PlaceBlenderModel("CTCC_PROP_Bed4ChartHolder", loc03RepRoot, new Vector3(11.35f, 0f, 4.48f), 145f, pairRB: false);
            Decal("Bed4ChartHolderAO", "BedContact", new Vector3(0f, 0.01f, 0f), Vector3.up, 0.56f, 0.56f, 0.14f, bed4Holder.transform, 0.58f);
            if (multiScene) zones["LOC03"].region.bed4ChartHolder = bed4Holder;
            else world.bed4ChartHolder = bed4Holder;
            PlaceBlenderModel("CTCC_PROP_Bed4BlanketTrace", loc03RepRoot, new Vector3(11.08f, 0f, 3.16f), -22f, pairRB: false, castShadows: false);
            Flat("OBS101C_Bed2Chart", "Doc_Bed2Transfer", new Vector3(10.25f, 0.782f, 5.972f), Vector3.back, new Vector2(0.206f, 0.272f), loc03RepRoot);

            // CH01-R Interactive Bed 3 Drawer (DRAWER-BED3 -> reveals OBS101D Bed-3 routine medication comparison record!)
            // Seated flush over BedsideCabinet's upper drawer opening (y=0.625, front z=2.615) so it reads as ONE seamless drawer!
            var bed3DrawerRoot = Group("Drawer_Bed3_Root", loc03RepRoot, new Vector3(8.64f, 0.622f, 2.502f));
            bed3DrawerRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PlaceBlenderModel("CTCC_LOC03_Bed3Drawer", bed3DrawerRoot, Vector3.zero, 180f, pairRB: false, scale: new Vector3(0.96f, 1.04f, 0.88f), castShadows: false);
            Flat("Bed3MedsSheet", "Doc_Bed3Meds", new Vector3(0f, -0.025f, 0.01f), Vector3.up, new Vector2(0.21f, 0.27f), bed3DrawerRoot);
            CapsuleTarget("DRAWER-BED3", "Ngăn tủ đầu giường 03", new Vector3(0f, -0.02f, -0.17f), new Vector3(0.42f, 0.14f, 0.08f), bed3DrawerRoot);
            CapsuleTarget("OBS101D", "Phiếu phát thuốc giường 03", new Vector3(0f, 0.06f, 0.02f), new Vector3(0.32f, 0.14f, 0.24f), bed3DrawerRoot);
            if (multiScene)
            {
                zones["LOC03"].region.drawerBed3 = bed3DrawerRoot;
                zones["LOC03"].region.drawerBed3ClosedPos = bed3DrawerRoot.localPosition;
                zones["LOC03"].region.drawerBed3OpenOffset = new Vector3(0f, 0f, 0.28f);
            }
            world.interactables?.ConfigureDrawer("DRAWER-BED3", bed3DrawerRoot, bed3DrawerRoot.localPosition, new Vector3(0f, 0f, 0.28f));

            // CH01-R Interactive Reception Desk Drawer (DRAWER-DESK -> reveals OBS_RECEPTION_DRAWER Shift Roster!)
            var loc02PermRoot = ResolveParent(permanent, new Vector3(1.96f, 0.66f, -5.06f));
            var deskDrawerRoot = Group("Drawer_Reception_Root", loc02PermRoot, new Vector3(1.96f, 0.66f, -5.06f));
            deskDrawerRoot.localRotation = Quaternion.Euler(0f, -90f, 0f);
            PlaceBlenderModel("CTCC_LOC02_DeskDrawer", deskDrawerRoot, Vector3.zero, 180f, pairRB: true, scale: new Vector3(0.92f, 0.92f, 0.92f), castShadows: false);
            Flat("ReceptionRosterSheet", "Doc_DutyRoster", new Vector3(0f, -0.025f, 0.01f), Vector3.up, new Vector2(0.22f, 0.28f), deskDrawerRoot);
            CapsuleTarget("DRAWER-DESK", "Ngăn kéo quầy tiếp nhận", new Vector3(0f, -0.02f, -0.17f), new Vector3(0.44f, 0.14f, 0.08f), deskDrawerRoot);
            CapsuleTarget("OBS_RECEPTION_DRAWER", "Sổ phân ca trực 17–18/11/2005", new Vector3(0f, 0.06f, 0.02f), new Vector3(0.34f, 0.14f, 0.24f), deskDrawerRoot);
            if (multiScene)
            {
                zones["LOC02"].region.drawerDesk = deskDrawerRoot;
                zones["LOC02"].region.drawerDeskClosedPos = deskDrawerRoot.localPosition;
                zones["LOC02"].region.drawerDeskOpenOffset = new Vector3(0.28f, 0f, 0f);
            }
            world.interactables?.ConfigureDrawer("DRAWER-DESK", deskDrawerRoot, deskDrawerRoot.localPosition, new Vector3(0.28f, 0f, 0f));

            // CH01-R Hero STAFF Nursing / Admin Alcove (x=0.92 against east wall -> preserves >=1.72m Door-B escape lane!)
            var staffPermRoot = ResolveParent(permanent, new Vector3(0.92f, 0f, 3.65f));
            var staffRepRoot = ResolveParent(report, new Vector3(0.92f, 0f, 3.65f));
            if (art && multiScene) zones["LOC03"].region.staffChair = MakeStaffChair(staffPermRoot, zones["LOC03"].region);
            var nursingDesk = PlaceBlenderModel("CTCC_PROP_NursingFilingDesk", staffPermRoot, new Vector3(0.92f, 0f, 3.65f), 90f, pairRB: true);
            // Gooseneck desk bulb glows warm ONLY in 2005 Layer B (dead glass in 2012 Layer R!)
            var deskBulbTf = FindDescendant(nursingDesk.transform, "DeskBulb");
            if (deskBulbTf != null && deskBulbTf.GetComponent<MeshRenderer>() is { } deskBulbMr)
            {
                deskBulbMr.sharedMaterial = Mat("DeadTube");
                AddFinish(new LayerFinish { renderer = deskBulbMr, real = Mat("DeadTube"), report = Mat("WarmGlow") });
            }
            Box("Nursing desk col", new Vector3(0.92f, 0.46f, 3.65f), new Vector3(0.36f, 0.92f, 1.18f), Mat("CabinetPaint"), staffPermRoot, solid: true).GetComponent<Renderer>().enabled = false;
            staticArchitecture.Add(nursingDesk);
            Decal("StaffDeskAO", "BedContact", new Vector3(0.84f, 0.01f, 3.52f), Vector3.up, 0.85f, 1.65f, 0.22f, staffPermRoot, 0.78f);
            // Wall light switch beside STAFF cross-door frame (yaw=+90 faces -X into STAFF, meeting StaffSwitchDrop conduit!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_WallOutlet", staffPermRoot, new Vector3(1.095f, 1.24f, 6.66f), 90f, pairRB: true, castShadows: false));
            Sign("Nursing alcove plaque", "Sign_NursingAlcove", new Vector3(1.09f, 2.54f, 3.65f), Vector3.left, new Vector2(0.84f, 0.28f), staffPermRoot, metalBacking: true);
            // Layer-B readable Ward Overflow Notice sheet pinned cleanly atop desk corkboard (absent in 2012 R, revealing ghost mark!)
            Flat("OBS_CorridorNotice_SheetB", "Doc_WardOverflow", new Vector3(1.066f, 1.945f, 3.65f), Vector3.left, new Vector2(0.40f, 0.52f), staffRepRoot);
            CapsuleTarget("OBS_CORRIDOR_NOTICE", "Thông báo kê giường tạm phòng 101", new Vector3(0.92f, 1.94f, 3.65f), new Vector3(0.32f, 0.62f, 0.64f), staffRepRoot);

            // Bespoke Cycles-baked interactive nursing desk drawer (permanent physical drawer paired R/B -> zero empty hole in 2012 R;
            // flush closed at x=0.922 inside desk bay; HospitalGame still gates DRAWER-NURSE & OBS_SHIFT_LOG interaction strictly to B!)
            var nurseDrawerRoot = Group("Drawer_NurseDesk_Root", staffPermRoot, new Vector3(0.922f, 0.77f, 3.92f));
            nurseDrawerRoot.localRotation = Quaternion.Euler(0f, 90f, 0f);
            PlaceBlenderModel("CTCC_STAFF_NurseDrawer", nurseDrawerRoot, Vector3.zero, 0f, pairRB: true, castShadows: false);
            Flat("ShiftGuideDrawerSheet", "Doc_ShiftGuide", new Vector3(0f, -0.025f, 0.01f), Vector3.up, new Vector2(0.21f, 0.27f), nurseDrawerRoot);
            CapsuleTarget("DRAWER-NURSE", "Ngăn bàn điều dưỡng", new Vector3(0f, -0.02f, -0.17f), new Vector3(0.42f, 0.14f, 0.08f), nurseDrawerRoot);
            CapsuleTarget("OBS_SHIFT_LOG", "Quy chế bàn giao ca đêm", new Vector3(0f, 0.06f, 0.02f), new Vector3(0.32f, 0.14f, 0.24f), nurseDrawerRoot);
            if (multiScene)
            {
                zones["LOC03"].region.drawerNurse = nurseDrawerRoot;
                zones["LOC03"].region.drawerNurseClosedPos = nurseDrawerRoot.localPosition;
                zones["LOC03"].region.drawerNurseOpenOffset = new Vector3(-0.28f, 0f, 0f);
            }
            world.interactables?.ConfigureDrawer("DRAWER-NURSE", nurseDrawerRoot, nurseDrawerRoot.localPosition, new Vector3(-0.28f, 0f, 0f));

            // STAFF Opposite-Wall & North Utility Kit (preserves full >=1.74m Door-B escape clearance; wall-flush props rely on baked AO + SSAO!)
            staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_BedStatusBoard", staffPermRoot, new Vector3(-0.99f, 1.62f, 3.85f), 0f, pairRB: true, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_WallOscFan", staffPermRoot, new Vector3(-0.99f, 2.52f, 2.75f), 0f, pairRB: true, castShadows: false));
            // North STAFF wall-hung glazed medicine cabinet (zero floor footprint!) + compact linen bin tucked tightly beneath!
            var staffMedCab = PlaceBlenderModel("CTCC_STAFF_WallMedCabinet", staffPermRoot, new Vector3(0.98f, 1.22f, 10.65f), 90f, pairRB: true, castShadows: false);
            staticArchitecture.Add(staffMedCab);
            staticArchitecture.Add(PlaceBlenderModel("CTCC_STAFF_LinenBin", staffPermRoot, new Vector3(0.94f, 0f, 10.65f), 90f, pairRB: true, castShadows: false));
            Box("Staff linen bin col", new Vector3(0.94f, 0.35f, 10.65f), new Vector3(0.30f, 0.70f, 0.42f), Mat("CabinetPaint"), staffPermRoot, solid: true).GetComponent<Renderer>().enabled = false;
            Decal("StaffLinenBinAO", "BedContact", new Vector3(0.92f, 0.01f, 10.65f), Vector3.up, 0.48f, 0.62f, 0.20f, staffPermRoot, 0.72f);

            Flat("Bản kê", "BedList", new Vector3(6.65f, 1.34f, 2.025f), Vector3.forward, new Vector2(0.31f, 0.41f), real);
            Flat("Transfer paper", "Transfer", new Vector3(16.13f, 0.868f, 2.75f), Vector3.up, new Vector2(0.224f, 0.30f), store);

            var drawingSpots = new[]
            {
                new Vector3(14.68f, 0.866f, 2.73f),
                new Vector3(15.27f, 0.868f, 2.76f),
                new Vector3(16.30f, 1.744f, 2.76f)
            };
            for (int i = 0; i < drawingSpots.Length; i++)
                Flat("Drawing fragment", "DrawingPiece" + (i + 1), drawingSpots[i], Vector3.up, new Vector2(0.095f, 0.195f), store);

            // Real 3D Curled Blender Wristband C01 on dry shelf in Store!
            PlaceBlenderModel("CTCC_PROP_WristbandC01", store, new Vector3(15.71f, 0.865f, 2.76f), 32f, pairRB: false);

            // Flush inlaid tarnished brass threshold divider strips (vạch đồng AP04 & AP02) seated cleanly at floor level
            Box("Pad · brass threshold marker", new Vector3(6.52f, 0.0008f, 4.95f), new Vector3(0.94f, 0.0018f, 0.022f), Mat("InlaidBrass"), isStatic: true);
            Box("Pad · brass reception marker", new Vector3(3.78f, 0.0008f, -3.28f), new Vector3(0.022f, 0.0018f, 1.12f), Mat("InlaidBrass"), isStatic: true);
            Box("ER ledger side counter", new Vector3(2.15f, 0.91f, 21.02f), new Vector3(1.17f, 0.10f, 0.72f), Mat("Ceramic"), solid: true, isStatic: true);
            Box("Ledger", new Vector3(2.15f, 0.973f, 20.85f), new Vector3(0.41f, 0.03f, 0.27f), Mat("Paper"), isStatic: true);
        }

        private void GroupFixedSurfaces()
        {
            var roots = multiScene
                ? zones.Values.Select(z => (z.permanent, (IEnumerable<LayerFinish>)z.region.finishes)).ToArray()
                : new[] { (permanent, (IEnumerable<LayerFinish>)world.finishes) };

            foreach (var (permRoot, zoneFinishes) in roots)
            {
                var changeable = new HashSet<Renderer>(zoneFinishes.Select(x => x.renderer));
                var fixedTrim = permRoot.Cast<Transform>()
                    .Select(t => t.GetComponent<MeshRenderer>())
                    .Where(r => r != null && r.enabled && !changeable.Contains(r) && r.sharedMaterials.Length == 1 &&
                              r.sharedMaterial.renderQueue < 3000 && r.GetComponent<MeshFilter>() != null &&
                              r.GetComponentInParent<LODGroup>() == null)
                    .GroupBy(r => (r.sharedMaterial,
                        Mathf.FloorToInt(r.transform.position.x / 7.5f), Mathf.FloorToInt(r.transform.position.z / 6.5f)))
                    .Where(g => g.Count() > 1).ToArray();
                foreach (var batch in fixedTrim)
                {
                    var joins = batch.Select(r => new CombineInstance
                    {
                        mesh = r.GetComponent<MeshFilter>().sharedMesh,
                        transform = r.localToWorldMatrix,
                        subMeshIndex = 0
                    }).ToArray();
                    var merged = new Mesh { name = "Fixed trim · " + batch.Key.Item1.name };
                    merged.CombineMeshes(joins);
                    StoreMesh(merged);
                    var item = Group(merged.name, permRoot).gameObject;
                    item.AddComponent<MeshFilter>().sharedMesh = merged;
                    var mr = item.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = batch.Key.Item1;
                    mr.receiveGI = ReceiveGI.LightProbes;
                    GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ContributeGI);
                    foreach (var r in batch) r.enabled = false;
                }
            }
        }
    }
}
