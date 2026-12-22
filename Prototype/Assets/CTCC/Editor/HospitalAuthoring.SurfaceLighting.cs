using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private const string MapRoot = Root + "/Generated/Lightmaps";
        private const string UvAsset = MapRoot + "/ReceiverUV.asset";

        [MenuItem("Ca Trực Cuối Cùng/Lighting/Bake surface GI (B + R)")]
        public static void BakeSurfaceLighting()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int prevMipLimit = QualitySettings.globalTextureMipmapLimit;
            if (Application.isBatchMode)
            {
                QualitySettings.streamingMipmapsActive = true;
                QualitySettings.streamingMipmapsMemoryBudget = 512f;
                // BakeSurfaceLighting opens all 8 additive scenes simultaneously for 128px reflection probes
                // and 8 texels/m CPU lightmaps; quarter-res mip cap prevents 2048² atlas OOM on 16GB shared iGPU.
                QualitySettings.globalTextureMipmapLimit = 2;
            }
            try
            {
            if (!AssetDatabase.LoadAssetAtPath<Mesh>(GeometryFile))
                throw new InvalidOperationException("Missing detail geometry before lighting bake: " + GeometryFile);
            Scene boot = EditorSceneManager.OpenScene(BootstrapSceneFile);
            var regions = new List<ZoneRegion>();
            foreach (var spec in ZoneSpecs)
            {
                var scene = EditorSceneManager.OpenScene(Root + "/Scenes/" + spec.name + ".unity", OpenSceneMode.Additive);
                regions.Add(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ZoneRegion>(true)).Single());
            }
            SceneManager.SetActiveScene(boot);
            var world = boot.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HospitalScene>(true)).Single();
            CalibrateGrade(false);
            CalibrateGrade(true);
            if (!AssetDatabase.IsValidFolder(MapRoot)) AssetDatabase.CreateFolder(Root + "/Generated", "Lightmaps");
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(MapRoot + "/SurfaceGI.lighting");
            if (!settings)
            {
                settings = new LightingSettings();
                AssetDatabase.CreateAsset(settings, MapRoot + "/SurfaceGI.lighting");
            }
            settings.realtimeGI = false;
            settings.bakedGI = true;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.lightmapResolution = 8;
            settings.lightmapMaxSize = 1024;
            settings.lightmapPadding = 4;
            settings.directSampleCount = 24;
            settings.indirectSampleCount = 96;
            settings.environmentSampleCount = 48;
            settings.maxBounces = 4;
            settings.ao = true;
            settings.aoMaxDistance = .65f;
            settings.aoExponentIndirect = 1.45f;
            settings.aoExponentDirect = 0;
            settings.lightProbeSampleCountMultiplier = 1;
            settings.indirectScale = 1.24f;
            EditorUtility.SetDirty(settings);
            Lightmapping.lightingSettings = settings;
            // Zones are also opened directly for art reviews. Match the bootstrap
            // so opening order cannot substitute Unity's default sunny sky.
            Material sky = RenderSettings.skybox;
            Color skyColor = RenderSettings.ambientSkyColor;
            Color equator = RenderSettings.ambientEquatorColor;
            Color ground = RenderSettings.ambientGroundColor;
            foreach (var region in regions)
            {
                SceneManager.SetActiveScene(region.gameObject.scene);
                Lightmapping.lightingSettings = settings;
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = skyColor;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
            }
            SceneManager.SetActiveScene(boot);
            var receivers = new Dictionary<ZoneRegion, List<MeshRenderer>>();
            var meshes = (File.Exists(UvAsset) ? AssetDatabase.LoadAllAssetsAtPath(UvAsset) : Array.Empty<UnityEngine.Object>()).OfType<Mesh>()
                .ToDictionary(m => m.name, StringComparer.Ordinal);
            var originalFlags = new Dictionary<GameObject, StaticEditorFlags>();
            foreach (var zone in regions)
            {
                if (zone.zoneId == "CAMPUS_EXT") BindGlazedBays(zone);
                zone.ApplyLayerVisuals(false);
                PlaceRoomProbes(zone);
                CalibrateFixtures(zone);
                var list = receivers[zone] = new List<MeshRenderer>();
                var fixedRoot = zone.transform.Find("Physical continuity");
                foreach (var r in zone.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (!r.enabled) continue;
                    var flags = GameObjectUtility.GetStaticEditorFlags(r.gameObject);
                    var filter = r.GetComponent<MeshFilter>();
                    var m = filter ? filter.sharedMesh : null;
                    if (!m || !r.sharedMaterial) continue;
                    var size = r.bounds.size;
                    float area = Mathf.Max(size.x * size.z, size.x * size.y, size.y * size.z);
                    bool opaque = r.sharedMaterial.renderQueue < 2450;
                    // Only the invariant, opaque shell gets a lightmap. Never bake an
                    // interactive leaf, a layer toggle or a moving character into a chart.
                    string sourcePath = AssetDatabase.GetAssetPath(m);
                    bool procedural = sourcePath == GeometryFile || sourcePath == UvAsset || sourcePath == "Library/unity default resources";
                    if (opaque && procedural && r.gameObject.activeInHierarchy && r.transform.IsChildOf(fixedRoot) &&
                        (flags & StaticEditorFlags.ContributeGI) != 0 && m.vertexCount == 24 &&
                        m.subMeshCount == 1 && area >= .48f && size.magnitude < 125 &&
                        r.sharedMaterial.shader.name is "CTCC/HospitalSurface" or "CTCC/WetMonsoonSurface"
                            or "CTCC/HospitalPropPBR" or "Universal Render Pipeline/Lit")
                    {
                        filter.sharedMesh = ReceiverMesh(filter, meshes);
                        r.receiveGI = ReceiveGI.Lightmaps;
                        // Unity static batching folds the first chart ST into vertex data.
                        // B is packed independently, so the transform must stay per renderer.
                        GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags & ~StaticEditorFlags.BatchingStatic);
                        float density = zone.zoneId switch
                        {
                            "LOC02" or "LOC03" => 2.2f,
                            "LOC01" or "LOC04" => 1.25f,
                            "CAMPUS_WINGS" => .46f,
                            "CAMPUS_EXT" => .28f,
                            _ => .8f
                        };
                        r.scaleInLightmap = Mathf.Min(density, 52f / Mathf.Max(1, size.magnitude));
                        list.Add(r);
                    }
                    else if ((flags & StaticEditorFlags.ContributeGI) != 0)
                    {
                        // Small trim and LOD duplicates should not produce extra, unpaired charts.
                        r.receiveGI = ReceiveGI.LightProbes;
                        if (!opaque || area < .025f || m.vertexCount > 30000 || r.GetComponentInParent<LODGroup>() != null)
                        {
                            originalFlags[r.gameObject] = flags;
                            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags & ~StaticEditorFlags.ContributeGI);
                        }
                    }
                }
                Debug.Log($"CTCC_SURFACE_PREP {zone.zoneId} receivers={list.Count}");
            }
            AssetDatabase.SaveAssets();
            if (receivers.Values.Any(x => x.Count == 0)) throw new InvalidOperationException("Zone without GI receivers");
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var l in lights)
                if (l.type is LightType.Point or LightType.Spot or LightType.Directional)
                    l.lightmapBakeType = LightmapBakeType.Mixed;

            // Retain native R lighting data on disk. Archive B first as independently
            // imported HDR lightmaps, before clearing the temporary lightmapper state.
            var report = new Dictionary<MeshRenderer, (string path, Vector4 st)>();
            var roomMaps = new Dictionary<ReflectionProbe, string>();
            foreach (bool b in new[] { true, false })
            {
                foreach (var zone in regions) zone.ApplyLayerVisuals(b);
                Shader.SetGlobalFloat("_CTCCLayerB", b ? 1f : 0f);
                Shader.SetGlobalFloat("_CTCCMonsoonWetness", b ? 0f : 1f);
                RenderSettings.ambientSkyColor = b ? new Color(.35f,.41f,.37f) : new Color(.138f,.196f,.238f);
                RenderSettings.ambientEquatorColor = b ? new Color(.28f,.30f,.26f) : new Color(.096f,.128f,.148f);
                RenderSettings.ambientGroundColor = b ? new Color(.17f,.15f,.12f) : new Color(.038f,.042f,.040f);
                string layer = b ? "B" : "R";
                var start = EditorApplication.timeSinceStartup;
                Debug.Log($"CTCC_SURFACE_BAKE start {layer} activeLights={lights.Count(l => l.isActiveAndEnabled)}");
                if (!Lightmapping.Bake()) throw new InvalidOperationException("Progressive CPU failed " + layer);
                var maps = LightmapSettings.lightmaps;
                if (maps.Length == 0 || maps.Any(x => !x.lightmapColor) ||
                    LightmapSettings.lightmapsMode != LightmapsMode.NonDirectional)
                    throw new InvalidOperationException("Missing or unexpected lightmaps " + layer);
                var textures = maps.Select(m => m.lightmapColor).ToArray();
                // Keep the matching SH solution for the same geometry and fixtures.
                var sh = LightmapSettings.lightProbes;
                if (!sh || sh.count == 0) throw new InvalidOperationException("No SH solution for " + layer);
                var shAsset = b ? world.reportLightProbes : world.realLightProbes;
                if (!shAsset)
                {
                    string path = Root + "/Generated/LightProbes_" + layer + ".asset";
                    shAsset = AssetDatabase.LoadAssetAtPath<LightProbes>(path);
                    if (!shAsset)
                    {
                        shAsset = UnityEngine.Object.Instantiate(sh);
                        AssetDatabase.CreateAsset(shAsset, path);
                    }
                    if (b) world.reportLightProbes = shAsset;
                    else world.realLightProbes = shAsset;
                }
                EditorUtility.CopySerialized(sh, shAsset);
                shAsset.name = "LightProbes_" + layer;
                EditorUtility.SetDirty(shAsset);
                foreach (var zone in regions)
                {
                    var cached = new List<RoomCapture>();
                    int slot = 0;
                    foreach (var probe in zone.reflectionProbes)
                    {
                        if (!probe || !probe.name.StartsWith("Room capture · ", StringComparison.Ordinal)) continue;
                        string target = $"{MapRoot}/{zone.zoneId}-Room-{slot++:D2}.exr";
                        if (b)
                        {
                            var baked = probe.bakedTexture;
                            if (!baked) throw new InvalidOperationException("No baked cubemap " + probe.name);
                            ArchiveTexture<Cubemap>(baked, target);
                            roomMaps.Add(probe, target);
                        }
                        else
                        {
                            if (!(probe.bakedTexture is Cubemap real)) throw new InvalidOperationException("No R cubemap " + probe.name);
                            cached.Add(new RoomCapture { probe = probe, real = real, report = AssetDatabase.LoadAssetAtPath<Cubemap>(roomMaps[probe]) });
                        }
                    }
                    if (!b) zone.roomCaptures = cached.ToArray();
                }
                if (b)
                {
                    for (int i = 0; i < textures.Length; ++i)
                    {
                        string copy = $"{MapRoot}/Report-{i:D2}.exr";
                        textures[i] = ArchiveTexture<Texture2D>(textures[i], copy);
                    }
                }
                foreach (var pair in receivers)
                {
                    var surfaces = new List<BakedSurface>();
                    foreach (var r in pair.Value)
                    {
                        int i = r.lightmapIndex;
                        if (i < 0 || i >= textures.Length) continue;
                        if (b) report[r] = (AssetDatabase.GetAssetPath(textures[i]), r.lightmapScaleOffset);
                        else if (report.TryGetValue(r, out var other))
                            surfaces.Add(new BakedSurface { renderer = r, realAtlas = textures[i],
                                realST = r.lightmapScaleOffset, reportAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(other.path), reportST = other.st });
                    }
                    if (!b)
                    {
                        pair.Key.bakedSurfaces = surfaces.ToArray();
                        Debug.Log($"CTCC_SURFACE_PAIR {pair.Key.zoneId} {surfaces.Count}/{pair.Value.Count}");
                        if (surfaces.Count != pair.Value.Count)
                            throw new InvalidOperationException("Incomplete GI pairing in " + pair.Key.zoneId);
                    }
                }
                Debug.Log($"CTCC_SURFACE_BAKE finish {layer} maps={textures.Length} seconds={EditorApplication.timeSinceStartup-start:F2}");
                if (b)
                {
                    Lightmapping.ClearLightingDataAsset();
                    Lightmapping.Clear();
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                }
            }
            WriteFloorContacts(regions);
            foreach (var pair in originalFlags)
                GameObjectUtility.SetStaticEditorFlags(pair.Key, pair.Value);
            foreach (var zone in regions)
                EditorSceneManager.SaveScene(zone.gameObject.scene);
            EditorSceneManager.SaveScene(boot);
            AssetDatabase.SaveAssets();
            Debug.Log("CTCC_SURFACE_GI_COMPLETE");
            }
            finally
            {
                QualitySettings.globalTextureMipmapLimit = prevMipLimit;
            }
        }

        // Preserve existing R/B overrides and fill the new hardware slots from
        // the model. The three bay meshes use different material orders.
        private static void BindGlazedBays(ZoneRegion zone)
        {
            var slots = new Dictionary<Mesh, string[]>();
            var materials = new Dictionary<string, Material>();
            Material Resolve(string key)
            {
                if (materials.TryGetValue(key, out var mat)) return mat;
                string path = Root + "/Generated/Materials/Reference_" + key + ".mat";
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!mat) throw new InvalidOperationException("Missing facade material " + path);
                return materials[key] = mat;
            }
            int count = 0;
            foreach (var finish in zone.finishes)
            {
                if (!finish.renderer || !finish.renderer.name.Contains("Bay_Glazed")) continue;
                var filter = finish.renderer.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh) continue;
                var mesh = filter.sharedMesh;
                if (!slots.TryGetValue(mesh, out var keys))
                {
                    string path = AssetDatabase.GetAssetPath(mesh);
                    string bay = Path.GetFileNameWithoutExtension(path);
                    if (bay is not ("CTCC_ENV_MainFacadeBay_Glazed" or "CTCC_ENV_ClinicFacadeBay_Glazed" or "CTCC_ENV_WardBalconyBay_Glazed")) continue;
                    var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var original = model.GetComponentsInChildren<MeshRenderer>(true)
                        .Single(r => r.GetComponent<MeshFilter>().sharedMesh == mesh);
                    keys = original.sharedMaterials.Select(m => CleanMatName(m.name)).ToArray();
                    if (keys.Length != mesh.subMeshCount || !keys.Contains("Glass"))
                        throw new InvalidOperationException("Glazing material layout lost on " + original.name);
                    slots.Add(mesh, keys);
                }
                int before = finish.realMaterials?.Length ?? 0;
                if (before > keys.Length || before != (finish.reportMaterials?.Length ?? 0))
                    throw new InvalidOperationException("Invalid facade overrides on " + finish.renderer.name);
                Array.Resize(ref finish.realMaterials, keys.Length);
                Array.Resize(ref finish.reportMaterials, keys.Length);
                for (int i = 0; i < keys.Length; ++i)
                {
                    string key = ReportKey(keys[i]);
                    if (i >= before || !finish.realMaterials[i]) finish.realMaterials[i] = Resolve(AgedKey(key));
                    if (i >= before || !finish.reportMaterials[i]) finish.reportMaterials[i] = Resolve(key);
                    if (keys[i] == "Glass")
                    {
                        finish.realMaterials[i] = Resolve("RainGlassR");
                        finish.reportMaterials[i] = Resolve("WindowGlassB");
                    }
                }
                ++count;
            }
            Debug.Log($"CTCC_FACADE_GI renderers={count} meshes={slots.Count}");
        }

        private static T ArchiveTexture<T>(Texture texture, string copy) where T : Texture
        {
            string path = AssetDatabase.GetAssetPath(texture);
            if (File.Exists(copy))
            {
                File.Copy(path, copy, true);
                AssetDatabase.ImportAsset(copy, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            }
            else if (!AssetDatabase.CopyAsset(path, copy)) throw new IOException("Cannot archive " + path);
            var result = AssetDatabase.LoadAssetAtPath<T>(copy);
            if (!result) throw new IOException("Cannot read " + copy);
            return result;
        }

        // Planar box charts scaled in metres, independent of the tiled base UVs.
        // Stack the two largest faces and place thin edge strips alongside them.
        private static Mesh ReceiverMesh(MeshFilter filter, Dictionary<string, Mesh> cache)
        {
            var source = filter.sharedMesh;
            if (AssetDatabase.GetAssetPath(source) == UvAsset) return source;
            if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long id))
                throw new InvalidOperationException("Transient receiver mesh " + filter.name);
            Vector3 s = filter.transform.lossyScale;
            Vector3 size = Vector3.Scale(source.bounds.size, new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)));
            string key = FormattableString.Invariant($"{guid}_{id}_{size.x:F3}_{size.y:F3}_{size.z:F3}");
            if (cache.TryGetValue(key, out var existing)) return existing;
            var axes = new[] { 0, 1, 2 }.OrderByDescending(k => size[k]).ToArray();
            int u = axes[0], v = axes[1], w = axes[2];
            float a = size[u], b = size[v], c = Mathf.Max(.08f, size[w]);
            float g = Mathf.Max(.18f, a * .016f);
            var uv = new Vector2[24];
            var positions = source.vertices;
            var normals = source.normals;
            for (int i = 0; i < uv.Length; i++)
            {
                Vector3 p = positions[i] - source.bounds.min;
                Vector3 n = normals[i];
                float x = p[u] / source.bounds.size[u], y = p[v] / source.bounds.size[v], z = p[w] / source.bounds.size[w];
                Vector2 q;
                if (Mathf.Abs(n[w]) > .99f)
                    q = new Vector2(x*a, y*b + (n[w] > 0 ? b+g : 0));
                else if (Mathf.Abs(n[v]) > .99f)
                    q = new Vector2(x*a, 2*(b+g) + z*c + (n[v] > 0 ? c+g : 0));
                else
                    q = new Vector2(a+g+z*c, y*b + (n[u] > 0 ? b+g : 0));
                uv[i] = new Vector2((q.x+g*.5f)/(a+c+2*g), (q.y+g*.5f)/(2*b+2*c+4*g));
            }
            Mesh copy = UnityEngine.Object.Instantiate(source);
            copy.name = key;
            copy.uv2 = uv;
            if (cache.Count == 0) AssetDatabase.CreateAsset(copy, UvAsset);
            else AssetDatabase.AddObjectToAsset(copy, UvAsset);
            cache.Add(key, copy);
            return copy;
        }
    }
}
