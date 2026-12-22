using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        static readonly HashSet<string> LargeRelief = new(StringComparer.Ordinal)
        {
            "CAMPUS2_RealArchKit", "CAMPUS2_RealMainInfra", "CAMPUS2_RealVN2005Ward",
            "LOC03_WardBed", "LOC03_WardBedLived", "LOC03_WardBedCaregiver", "LOC03_Ward102Bed"
        };

        static readonly HashSet<string> WearDecals = new(StringComparer.Ordinal)
        {
            "WaterRun", "RustRun", "MossDamp", "WallBaseGrime", "PaintLoss", "PlasterPeel",
            "DrainStain", "DampFloor", "StretcherDragTrack", "Interior_HandPolish", "CH01_CeilingLeakStain",
            "PuddleMirror", "PovidineSpill", "PlasterCrumbScatter", "CornerWindDrift",
            "StretcherWallGouge", "BedDragScuff", "DoorKickGrime", "MattressTideStain"
        };

        // Also called by ConfigureAssetImporters so a level regeneration cannot
        // downsample the 4K normals or treat data channels as transparency.
        static bool ConfigureReliefMap(TextureImporter importer, string key)
        {
            bool normal = key.EndsWith("_Normal", StringComparison.Ordinal);
            bool mask = key.EndsWith("_Mask", StringComparison.Ordinal);
            string stem = normal ? key[..^7] : mask ? key[..^5] : key;
            bool linen = key is "WardLinen_Normal" or "WardLinen_Mask" or "WardLinen_Color";
            bool large = linen || (normal && LargeRelief.Contains(stem));
            bool tile = mask && stem is "ReliefMineral" or "ReliefFibre" or "ReliefTimber" or "ReliefEnamel";
            if (!large && !tile && !WearDecals.Contains(stem)) return false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            int limit = large ? 4096 : tile ? 512 : 2048;
            bool color = !mask && !normal;
            var wrap = tile || linen ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var pc = importer.GetPlatformTextureSettings("Standalone");
            var format = normal ? TextureImporterFormat.BC5 : TextureImporterFormat.BC7;
            if (importer.textureType == type && importer.sRGBTexture == color &&
                importer.alphaIsTransparency == (color && !linen) && importer.mipmapEnabled &&
                importer.maxTextureSize == limit && importer.streamingMipmaps == large &&
                importer.filterMode == FilterMode.Trilinear && importer.wrapMode == wrap &&
                importer.anisoLevel == 16 && pc.overridden && pc.format == format && pc.maxTextureSize == limit)
                return true;
            importer.textureType = type;
            importer.sRGBTexture = color;
            importer.alphaIsTransparency = color && !linen;
            importer.maxTextureSize = limit;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = large;
            importer.streamingMipmapsPriority = large ? 4 : 0;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = wrap;
            importer.anisoLevel = 16;
            importer.mipMapBias = 0;
            pc.overridden = true;
            pc.format = format;
            pc.maxTextureSize = limit;
            importer.SetPlatformTextureSettings(pc);
            importer.SaveAndReimport();
            return true;
        }

        public static void ImportRelief()
        {
            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string file in Directory.GetFiles(Maps, "*.png"))
                {
                    var importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as TextureImporter;
                    if (importer && ConfigureReliefMap(importer, Path.GetFileNameWithoutExtension(file)))
                        ++count;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            foreach (string key in LargeRelief)
            {
                Texture2D n = Tex(key + "_Normal");
                if (n.width != 4096 || n.height != 4096 || n.mipmapCount != 13 ||
                    !n.streamingMipmaps || n.format != TextureFormat.BC5)
                    throw new InvalidOperationException($"Bad import {n.name} {n.width} {n.format} {n.mipmapCount}");
            }
            foreach (string suffix in new[] { "Normal", "Color", "Mask" })
            {
                var t = Tex("WardLinen_" + suffix);
                if (t.width != 4096 || t.height != 4096 || t.mipmapCount != 13 || !t.streamingMipmaps ||
                    t.format != (suffix == "Normal" ? TextureFormat.BC5 : TextureFormat.BC7))
                    throw new InvalidOperationException("Invalid ward linen import " + t.name);
            }
            if (count != LargeRelief.Count + 3 * WearDecals.Count + 4 + 3)
                throw new InvalidOperationException("Incomplete relief set: " + count);
            Debug.Log("CTCC_RELIEF_IMPORT " + count);
        }

        static readonly HashSet<string> HeightAtlases = new(LargeRelief, StringComparer.Ordinal)
        {
            "LOC02_CounterTop", "LOC02_CounterBody", "LOC02_DeskDrawer", "B1_MorgueColdBank",
            "B1_AutopsyTable", "LOC03_BedsideCab", "LOC03_MedCabinet",
            "LOC03_IVStand", "LOC04_ServiceDoor",
            "HALL_Handrail", "HALL_HandrailShort", "LOC03_WardDoorFrame", "LOC03_WardDoorLeaf"
        };

        private static bool IsExcludedFromPropPBR(string key)
        {
            foreach (string token in new[]
            {
                "Dressing", "Glass", "Window", "Curtain", "Foliage", "Leaf", "Leaves", "Shrub", "Tree",
                "Plant", "Palm", "Lawn", "Grass", "Mirror", "Sky", "Water", "Beam", "Glow", "Tube",
                "Emiss", "Screen", "Paper", "Doc_", "Sign_", "F101", "Poster", "Calendar", "Photo",
                "CHR", "Lan", "AnApparition", "Gatekeeper", "MinhHand", "Skin", "Hair", "Eye",
                "Echo", "B08", "Silhouette", "Wristband", "Envelope", "Phone", "Ledger", "Newspaper",
                "Letter", "Tag", "TurnPage", "Drawing", "Socket", "BedList", "Transfer", "FileA",
                "FileB", "FileC", "Station", "Welcome", "Room101", "Emergency", "Staff", "Demolition",
                "WardRules", "Store", "MonitorECG", "M31_", "Asphalt", "ConcretePaving"
            })
            {
                if (key.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        private static string ClassifyReliefFamily(string stem, bool cloth, bool architecture)
        {
            if (cloth) return "Fibre";
            if (stem is "LOC02_CounterBody" or "LOC02_DeskDrawer" or "LOC03_WardDoorFrame" or "LOC03_WardDoorLeaf")
                return "Timber";
            if (stem is "CAMPUS2_RealArchKit" or "LOC02_CounterTop") return "Mineral";
            if (stem is "CAMPUS2_RealVN2005Ward") return "Fibre";
            if (stem is "Dado" or "LabCeramicTile") return "Enamel";
            if (architecture) return "Mineral";
            string low = stem.ToLowerInvariant();
            if (low.Contains("wood") || low.Contains("timber") || low.Contains("door") || low.Contains("desk") ||
                low.Contains("bench") || low.Contains("podium") || low.Contains("shelf") || low.Contains("rack") ||
                low.Contains("bookcase") || low.Contains("lectern") || low.Contains("cabinet") && low.Contains("info") ||
                low.Contains("board") || low.Contains("chair") || low.Contains("cork") || low.Contains("clipboard"))
                return "Timber";
            if (low.Contains("bed") || low.Contains("linen") || low.Contains("cloth") || low.Contains("fabric") ||
                low.Contains("towel") || low.Contains("bag") || low.Contains("blanket") || low.Contains("mat") ||
                low.Contains("pillow") || low.Contains("wardlife") || low.Contains("vn2005") || low.Contains("slipper") ||
                low.Contains("carton") || low.Contains("folder") || low.Contains("box"))
                return "Fibre";
            if (low.Contains("concrete") || low.Contains("brick") || low.Contains("plaster") || low.Contains("stone") ||
                low.Contains("terrazzo") || low.Contains("curb") || low.Contains("arch") || low.Contains("facade") ||
                low.Contains("planter") || low.Contains("canopy") || low.Contains("beam") || low.Contains("pilaster") ||
                low.Contains("stair") || low.Contains("sill") || low.Contains("gatehouse") || low.Contains("fence"))
                return "Mineral";
            return "Enamel";
        }

        static bool BindSurfaceRelief(Material mat, string key)
        {
            bool b = key.EndsWith("B", StringComparison.Ordinal);
            string stem = b || key.EndsWith("R", StringComparison.Ordinal) ? key[..^1] : key;
            bool packed = HeightAtlases.Contains(stem);
            bool cloth = key is "CloseupDrawSheet" or "CloseupCoverGreen" or "CloseupCoverBlue" or "CloseupHem";
            bool architecture = mat.shader.name == "CTCC/HospitalSurface" && key != "CampusLawn";
            bool isOpaqueLitOrProp = (mat.shader.name == "Universal Render Pipeline/Lit" || mat.shader.name == "CTCC/HospitalPropPBR")
                && mat.renderQueue < 2450
                && (!mat.HasProperty("_Surface") || mat.GetFloat("_Surface") < 0.5f)
                && (!mat.HasProperty("_AlphaClip") || mat.GetFloat("_AlphaClip") < 0.5f);
            bool cyclesProp = !architecture && !packed && !cloth && isOpaqueLitOrProp
                && !IsExcludedFromPropPBR(key)
                && mat.GetTexture("_BumpMap") != null
                && mat.GetTexture("_MetallicGlossMap") != null;
            if (!architecture && !packed && !cloth && !cyclesProp) return false;
            if (mat.shader.name == "Universal Render Pipeline/Lit")
            {
                mat.shader = Shader.Find("CTCC/HospitalPropPBR") ?? throw new InvalidOperationException("Missing HospitalPropPBR");
                mat.shaderKeywords = Array.Empty<string>();
            }
            if (!mat.HasProperty("_ReliefTex") || !mat.GetTexture("_BumpMap") || !mat.GetTexture("_MetallicGlossMap"))
                throw new InvalidOperationException("Incomplete relief material " + key);
            string family = ClassifyReliefFamily(stem, cloth, architecture);
            if (mat.shader.name == "CTCC/HospitalPropPBR")
            {
                mat.SetFloat("_DustStrength", cloth ? .025f : (cyclesProp && b ? .035f : .105f));
                mat.SetFloat("_BaseGrime", cloth ? 0f : (cyclesProp && b ? .03f : .13f));
                mat.SetFloat("_CavityStrength", cyclesProp ? .13f : .12f);
                mat.SetFloat("_MicroGrain", cyclesProp ? (b ? .06f : .09f) : 0f);
            }
            if (packed)
            {
                // Shared bake, different maintenance. Keep the brushed metal
                // highlight continuous on the newer, cleaner report fixtures.
                float scale = family switch
                {
                    "Enamel" => b ? .33f : .56f,
                    "Fibre" => b ? .58f : .72f,
                    _ => b ? .49f : .68f
                };
                mat.SetFloat("_BumpScale", scale);
            }
            if (cloth)
            {
                // FinishMesh.Cloth emits 3.8 repeats per metre. The linen spans 1.05 m.
                mat.SetTexture("_BaseMap", Tex("WardLinen_Color"));
                mat.SetTextureScale("_BaseMap", Vector2.one * .25f);
                mat.SetTexture("_BumpMap", Tex("WardLinen_Normal"));
                mat.SetTexture("_MetallicGlossMap", Tex("WardLinen_Mask"));
                mat.SetFloat("_BumpScale", .77f);
            }
            mat.SetTexture("_ReliefTex", Tex("Relief" + family + "_Mask"));
            float strength = cloth ? .36f : architecture ? .43f : cyclesProp ? .44f : .51f;
            float repeats = architecture ? 5.61f : cloth ? 7.23f : cyclesProp ? 10.4f : 11.37f;
            mat.SetVector("_ReliefParams", new Vector4(repeats,
                strength * (b ? .62f : 1f), packed || cloth ? 1f : 0f, b || cloth ? .14f : (cyclesProp ? .68f : .79f)));
            EditorUtility.SetDirty(mat);
            return true;
        }

        static void BindWearDecal(Material mat, string key)
        {
            mat.shader = Shader.Find("CTCC/Layered Wear") ?? throw new InvalidOperationException("Missing Layered Wear");
            mat.enableInstancing = true;
            mat.SetTexture("Base_Map", Tex(key));
            mat.SetTexture("Normal_Map", Tex(key + "_Normal"));
            mat.SetTexture("_Finish", Tex(key + "_Mask"));
            bool mirrorWet = key == "PuddleMirror";
            bool spill = key == "PovidineSpill";
            bool film = mirrorWet || key is "Interior_HandPolish" or "DampFloor" or "DrainStain";
            bool flake = key is "PaintLoss" or "PlasterPeel" or "PlasterCrumbScatter" or "CornerWindDrift" or "StretcherWallGouge";
            float pigment = mirrorWet ? .48f : spill ? .88f : film ? .59f : flake ? .94f : .82f;
            float normBlend = mirrorWet ? .36f : spill ? .62f : film ? .45f : flake ? .96f : .78f;
            int drawOrder = (film || spill) ? 3 : flake ? 2 : 1;
            mat.SetFloat("_Pigment", pigment);
            mat.SetFloat("Normal_Blend", normBlend);
            mat.SetFloat("_DrawOrder", drawOrder);
            if (mat.HasProperty("_ParallaxDepth"))
            {
                float pDepth = mirrorWet ? 0.002f : spill ? 0.005f : flake ? 0.014f :
                    key is "WaterRun" or "RustRun" ? 0.005f : 0.008f;
                mat.SetFloat("_ParallaxDepth", pDepth);
            }
            EditorUtility.SetDirty(mat);
        }

        // Update the shared material assets in place. No scene regeneration,
        // change to projector limits, colliders, receiver UV2 or story state.
        public static void UpgradeMaterialRelief()
        {
            ImportRelief();
            const string folder = Root + "/Generated/Materials/";
            int count = 0;
            foreach (string file in Directory.GetFiles(folder, "Reference_*.mat"))
            {
                string key = Path.GetFileNameWithoutExtension(file)["Reference_".Length..];
                var material = AssetDatabase.LoadAssetAtPath<Material>(file.Replace('\\', '/'));
                if (material && BindSurfaceRelief(material, key))
                {
                    AssetDatabase.SaveAssetIfDirty(material);
                    ++count;
                }
            }
            foreach (string key in WearDecals)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(folder + "Decal_" + key + ".mat");
                if (!mat) throw new InvalidOperationException("Missing projector " + key);
                BindWearDecal(mat, key);
                AssetDatabase.SaveAssetIfDirty(mat);
            }
            Debug.Log($"CTCC_RELIEF_BOUND detail={count} families={WearDecals.Count}");
        }

        // The ward signs and the wash chart stand only 24–40 mm off the
        // plaster. Limit the volume to that wall plane, including the two
        // centimetres of clearance on the original stand-off anchors.
        static void FitWearProjector(DecalProjector projector)
        {
            float offset = projector.name switch
            {
                "Ward101SinkWallPeelR" or "Ward101SouthWallPeelR" or
                "RefutedBed4PeelWall" or "RefutedBed4DampWall" => .02f,
                "PaintLoss_East" or "PaintLoss_South" or "PaintLoss_Corridor" or
                "PaintLoss_DoorHeader" or "CorridorPipeWater" or "WindowWaterRun_1" or
                "BaseGrime_North101" or "BaseGrime_East101" or "BaseGrime_CorridorE" or
                "BaseGrime_CorridorE2" or "RustWindow_1" or "RustWindow_2" or "RustRoomSign" => 0f,
                _ => -1f
            };
            projector.pivot = Vector3.forward * Mathf.Max(0f, offset);
            if (offset < 0f) return;
            var size = projector.size;
            size.z = .012f;
            projector.size = size;
        }

        // One-time migration of existing additive scenes. Keep hand-adjusted offsets.
        public static void CenterWearProjectors()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch migration only");
            int centered = 0;
            foreach (var spec in ZoneSpecs)
            {
                var scene = EditorSceneManager.OpenScene(Root + "/Scenes/" + spec.name + ".unity");
                int changed = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var projector in root.GetComponentsInChildren<DecalProjector>(true))
                {
                    var m = projector.material;
                    if (!m || m.shader.name != "CTCC/Layered Wear") continue;
                    var pivot = projector.pivot;
                    var size = projector.size;
                    if (pivot != Vector3.forward * .5f && pivot != Vector3.zero) continue;
                    FitWearProjector(projector);
                    if (pivot == projector.pivot && size == projector.size) continue;
                    EditorUtility.SetDirty(projector);
                    ++changed;
                }
                if (changed == 0) continue;
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
                centered += changed;
                Debug.Log($"CTCC_RELIEF_PIVOT {spec.name} {changed}");
            }
            Debug.Log($"CTCC_RELIEF_PIVOTS {centered}");
        }
    }
}
