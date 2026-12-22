using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC.Editor
{
    /// <summary>
    /// DEC-WORLD-07 / DEC-WORLD-08 · Standardized Studio Hospital Prop, Furniture & Equipment Library Builder.
    /// Reads docs/campus/hospital-prop-library.json (v2.0.0), builds a 3-tier scientific Prefab hierarchy
    /// (00_Catalog_Index + 8 Categories -> 32 Sub-Family folders + 09_Room_Presets -> 3 Sub-Groups = 35 sub-folders),
    /// removes legacy flat prefabs so zero duplicates remain, populates HospitalPropLibrary.asset,
    /// renders crisp 256x256 URP 3D studio preview thumbnails for all registered prefabs and room presets,
    /// and executes automated integrity verification.
    /// </summary>
    public static class HospitalPropLibraryBuilder
    {
        private const string LibraryRoot = "Assets/CTCC/Art/Library";
        private const string CatalogDir = LibraryRoot + "/00_Catalog_Index";
        private const string LegacyCatalogAsset = LibraryRoot + "/HospitalPropLibrary.asset";
        private const string MeshesRoot = "Assets/CTCC/Art/Meshes/";
        private const string RefMatRoot = "Assets/CTCC/Generated/Materials/Reference_";

        [Serializable]
        private sealed class ManifestDto
        {
            public string schemaVersion;
            public string decisionRef;
            public ItemDto[] items;
            public PresetDto[] roomPresets;
        }

        [Serializable]
        private sealed class ItemDto
        {
            public string libId;
            public string categoryCode;
            public string categoryFolder;
            public string subFamilyCode;
            public string subFamilyFolder;
            public string subFamilyViName;
            public string viName;
            public string enName;
            public string era;
            public string sourceFbx;
            public string subPart;
            public string sourceBlend;
            public string generatorScript;
            public string prefabPath;
            public string thumbnailPath;
            public string mountType;
            public string defaultLayer;
            public string colliderPolicy;
            public float recommendedClearanceM;
            public string[] roomTypes;
            public string[] researchRefs;
            public string license;
            public string notes;
        }

        [Serializable]
        private sealed class PresetItemDto
        {
            public string libId;
            public float[] localPos;
            public float yaw;
        }

        [Serializable]
        private sealed class PresetDto
        {
            public string presetId;
            public string subFamilyCode;
            public string subFamilyFolder;
            public string subFamilyViName;
            public string viName;
            public string enName;
            public string roomType;
            public float[] footprintMeters;
            public string prefabPath;
            public string thumbnailPath;
            public PresetItemDto[] items;
        }

        private static string RepoRootAbs() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        private static string ManifestAbsPath() =>
            Path.Combine(RepoRootAbs(), "docs", "campus", "hospital-prop-library.json");

        private static string ThumbnailDirAbs() =>
            Path.Combine(RepoRootAbs(), "docs", "campus", "hospital-library", "thumbnails");

        private static void EnsureFolder(string assetDir)
        {
            if (AssetDatabase.IsValidFolder(assetDir)) return;
            var parent = Path.GetDirectoryName(assetDir)?.Replace('\\', '/');
            var leaf = Path.GetFileName(assetDir);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static string CleanMatName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "MetalPaint";
            int dot = raw.IndexOf('.');
            if (dot > 0) raw = raw.Substring(0, dot);
            if (raw.EndsWith(" (Instance)", StringComparison.Ordinal))
                raw = raw.Substring(0, raw.Length - " (Instance)".Length);
            return raw.Trim();
        }

        private static Material WetPreview(string part)
        {
            // Visualize mask coverage in the library. The scene uses a projected DBuffer material.
            string path = RefMatRoot + "DressingPreview_" + part + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CTCC/Art/Textures/CAMPUS2_Dressing_" + part[^1] + ".png");
            m.SetTexture("_BaseMap", atlas);
            m.SetColor("_BaseColor", part.StartsWith("Stain") ? new Color(.56f, .18f, .04f) : new Color(.24f,.28f,.31f));
            m.SetFloat("_Smoothness", part.StartsWith("Puddle") ? .93f : .29f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", .16f);
            m.SetFloat("_Cull", 0);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material ResolvePreviewMaterial(string fbxName, string rawMatName)
        {
            string clean = CleanMatName(rawMatName);
            if (fbxName.StartsWith("CTCC_INTERIOR_", StringComparison.Ordinal))
            {
                string suffix = fbxName.Substring("CTCC_INTERIOR_".Length);
                var intMat = AssetDatabase.LoadAssetAtPath<Material>(RefMatRoot + "CAMPUS2_Int" + suffix + "B.mat");
                if (intMat != null) return intMat;
            }

            var candidates = new List<string> { clean };
            if (clean.EndsWith("R", StringComparison.Ordinal) && clean.Length > 2)
                candidates.Add(clean.Substring(0, clean.Length - 1) + "B");
            if (!clean.EndsWith("B", StringComparison.Ordinal))
                candidates.Add(clean + "B");
            candidates.Add("MetalPaint");

            for (int i = 0; i < candidates.Count; i++)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(RefMatRoot + candidates[i] + ".mat");
                if (mat != null) return mat;
            }
            return null;
        }

        private static HospitalPropMountType ParseMount(string s) =>
            Enum.TryParse(s, true, out HospitalPropMountType m) ? m : HospitalPropMountType.Floor;

        private static HospitalPropLayerDefault ParseLayer(string s) =>
            Enum.TryParse(s, true, out HospitalPropLayerDefault l) ? l : HospitalPropLayerDefault.PermanentRB;

        private static void CleanupLegacyFlatAssets(ManifestDto manifest)
        {
            // Remove legacy root catalog asset if present (canonical location is 00_Catalog_Index/HospitalPropLibrary.asset)
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(LegacyCatalogAsset) != null)
                AssetDatabase.DeleteAsset(LegacyCatalogAsset);

            // Remove any legacy flat .prefab directly under 01_..09_ top-level folders so only 3-tier sub-family prefabs exist
            var topFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "09_Room_Presets" };
            for (int i = 0; i < manifest.items.Length; i++)
                topFolders.Add(manifest.items[i].categoryFolder);

            var validPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < manifest.items.Length; i++)
                validPaths.Add(manifest.items[i].prefabPath.Replace('\\', '/'));
            if (manifest.roomPresets != null)
                for (int p = 0; p < manifest.roomPresets.Length; p++)
                    validPaths.Add(manifest.roomPresets[p].prefabPath.Replace('\\', '/'));

            int deleted = 0;
            foreach (var folder in topFolders)
            {
                string dirAbs = Path.Combine(Application.dataPath, "CTCC", "Art", "Library", folder);
                if (!Directory.Exists(dirAbs)) continue;
                foreach (var file in Directory.GetFiles(dirAbs, "*.prefab", SearchOption.AllDirectories))
                {
                    string assetPath = ("Assets/" + Path.GetRelativePath(Application.dataPath, file)).Replace('\\', '/');
                    if (!validPaths.Contains(assetPath))
                    {
                        AssetDatabase.DeleteAsset(assetPath);
                        deleted++;
                    }
                }
            }
            if (deleted > 0)
                Debug.Log($"CTCC_PROP_LIBRARY_CLEANUP removedLegacyPrefabs={deleted}");
        }

        [MenuItem("CTCC/Library/Rebuild Standardized Prefab Library")]
        public static void RebuildAndVerifyLibrary()
        {
            HospitalAuthoring.PrepareLibraryMaterials();
            HospitalAuthoring.DressingMaterials();
            string jsonPath = ManifestAbsPath();
            if (!File.Exists(jsonPath))
                throw new FileNotFoundException("Missing Hospital Prop Library manifest: " + jsonPath);

            var manifest = JsonUtility.FromJson<ManifestDto>(File.ReadAllText(jsonPath));
            if (manifest == null || manifest.items == null || manifest.items.Length == 0)
                throw new InvalidOperationException("Invalid or empty hospital-prop-library.json");

            EnsureFolder(LibraryRoot);
            EnsureFolder(CatalogDir);
            EnsureFolder(LibraryRoot + "/09_Room_Presets");

            // Ensure all 32 item sub-family folders + 3 preset sub-group folders exist
            for (int i = 0; i < manifest.items.Length; i++)
            {
                var it = manifest.items[i];
                EnsureFolder($"{LibraryRoot}/{it.categoryFolder}");
                EnsureFolder($"{LibraryRoot}/{it.categoryFolder}/{it.subFamilyFolder}");
            }
            if (manifest.roomPresets != null)
            {
                for (int p = 0; p < manifest.roomPresets.Length; p++)
                    EnsureFolder($"{LibraryRoot}/09_Room_Presets/{manifest.roomPresets[p].subFamilyFolder}");
            }

            CleanupLegacyFlatAssets(manifest);

            var catalog = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<HospitalPropLibraryAsset>();
                AssetDatabase.CreateAsset(catalog, HospitalPropLibraryAsset.AssetPath);
            }
            catalog.schemaVersion = manifest.schemaVersion;
            catalog.decisionRef = manifest.decisionRef;
            catalog.entries.Clear();
            catalog.roomPresets.Clear();

            var builtPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

            // 1. Build all 228 standardized Prefabs across 8 categories -> 32 sub-family folders
            for (int i = 0; i < manifest.items.Length; i++)
            {
                var it = manifest.items[i];
                var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(MeshesRoot + it.sourceFbx + ".fbx");
                if (fbx == null)
                    throw new InvalidOperationException($"Missing source FBX for {it.libId}: {it.sourceFbx}");

                var root = new GameObject(Path.GetFileNameWithoutExtension(it.prefabPath));
                try
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, root.transform);
                    if (PrefabUtility.IsPartOfPrefabInstance(inst))
                        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    inst.transform.localPosition = Vector3.zero;
                    // Unity's FBX importer already maps Blender's authored -Y front directly to local +Z!
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = Vector3.one;

                    if (!string.IsNullOrEmpty(it.subPart))
                    {
                        var toDestroy = new List<GameObject>();
                        bool found = false;
                        for (int c = 0; c < inst.transform.childCount; c++)
                        {
                            var ch = inst.transform.GetChild(c);
                            if (string.Equals(ch.name, it.subPart, StringComparison.OrdinalIgnoreCase))
                                found = true;
                            else
                                toDestroy.Add(ch.gameObject);
                        }
                        if (!found)
                            throw new InvalidOperationException($"Sub-part '{it.subPart}' not found in {it.sourceFbx} for {it.libId}");
                        for (int d = 0; d < toDestroy.Count; d++)
                            UnityEngine.Object.DestroyImmediate(toDestroy[d]);
                    }

                    var bounds = new Bounds(Vector3.zero, Vector3.zero);
                    bool hasBounds = false;
                    int totalTris = 0;

                    foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (mf.sharedMesh != null)
                            totalTris += mf.sharedMesh.triangles.Length / 3;
                    }

                    foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var mats = mr.sharedMaterials;
                        var mapped = new Material[mats.Length];
                        for (int m = 0; m < mats.Length; m++)
                        {
                            var resolved = it.sourceFbx == "CTCC_REAL_DressingWet" ? WetPreview(it.subPart) : ResolvePreviewMaterial(it.sourceFbx, mats[m] != null ? mats[m].name : "MetalPaint");
                            mapped[m] = resolved != null ? resolved : mats[m];
                        }
                        mr.sharedMaterials = mapped;

                        if (!hasBounds) { bounds = mr.bounds; hasBounds = true; }
                        else bounds.Encapsulate(mr.bounds);
                    }

                    if (it.sourceFbx.StartsWith("CTCC_REAL_Dressing", StringComparison.Ordinal))
                        HospitalAuthoring.ConfigureDressingProp(root);
                    var meta = root.AddComponent<HospitalPropMeta>();
                    meta.libId = it.libId;
                    meta.viName = it.viName;
                    meta.categoryCode = it.categoryCode;
                    meta.subFamilyCode = it.subFamilyCode;
                    meta.subFamilyFolder = it.subFamilyFolder;
                    meta.mountType = ParseMount(it.mountType);
                    meta.defaultLayer = ParseLayer(it.defaultLayer);
                    meta.measuredSizeMeters = hasBounds ? bounds.size : Vector3.zero;
                    meta.triangleCount = totalTris;
                    meta.sourceFbx = it.sourceFbx;
                    meta.subPart = it.subPart ?? "";
                    meta.sourceBlend = it.sourceBlend ?? "";
                    meta.generatorScript = it.generatorScript ?? "";

                    var saved = PrefabUtility.SaveAsPrefabAsset(root, it.prefabPath);
                    if (saved == null)
                        throw new InvalidOperationException($"Failed to save prefab {it.prefabPath}");
                    builtPrefabs[it.libId] = saved;

                    catalog.entries.Add(new HospitalPropEntry
                    {
                        libId = it.libId,
                        categoryCode = it.categoryCode,
                        categoryFolder = it.categoryFolder,
                        subFamilyCode = it.subFamilyCode,
                        subFamilyFolder = it.subFamilyFolder,
                        subFamilyViName = it.subFamilyViName,
                        viName = it.viName,
                        enName = it.enName,
                        era = it.era,
                        sourceFbx = it.sourceFbx,
                        subPart = it.subPart ?? "",
                        sourceBlend = it.sourceBlend ?? "",
                        generatorScript = it.generatorScript ?? "",
                        prefabPath = it.prefabPath,
                        thumbnailPath = it.thumbnailPath ?? "",
                        prefab = saved,
                        mountType = meta.mountType,
                        defaultLayer = meta.defaultLayer,
                        colliderPolicy = it.colliderPolicy,
                        recommendedClearanceM = it.recommendedClearanceM,
                        measuredSizeMeters = meta.measuredSizeMeters,
                        triangleCount = totalTris,
                        roomTypes = it.roomTypes ?? Array.Empty<string>(),
                        researchRefs = it.researchRefs ?? Array.Empty<string>(),
                        license = it.license,
                        notes = it.notes,
                    });
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            // 2. Build all 10 Reusable Composite Room Dressing Presets (09_Room_Presets/09A..09C/)
            if (manifest.roomPresets != null)
            {
                for (int p = 0; p < manifest.roomPresets.Length; p++)
                {
                    var pr = manifest.roomPresets[p];
                    string pPath = pr.prefabPath;
                    var root = new GameObject(pr.presetId);
                    try
                    {
                        var runtimeItems = new List<HospitalRoomPresetItem>();
                        if (pr.items != null)
                        {
                            for (int k = 0; k < pr.items.Length; k++)
                            {
                                var pi = pr.items[k];
                                if (!builtPrefabs.TryGetValue(pi.libId, out var itemPrefab))
                                    throw new InvalidOperationException($"Preset {pr.presetId} references unknown libId {pi.libId}");
                                var lp = pi.localPos != null && pi.localPos.Length == 3
                                    ? new Vector3(pi.localPos[0], pi.localPos[1], pi.localPos[2])
                                    : Vector3.zero;
                                var child = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab, root.transform);
                                child.transform.localPosition = lp;
                                child.transform.localRotation = Quaternion.Euler(0f, pi.yaw, 0f);
                                runtimeItems.Add(new HospitalRoomPresetItem
                                {
                                    libId = pi.libId,
                                    localPosition = lp,
                                    yawDeg = pi.yaw,
                                });
                            }
                        }
                        var savedPreset = PrefabUtility.SaveAsPrefabAsset(root, pPath);
                        if (savedPreset == null)
                            throw new InvalidOperationException($"Failed to save room preset {pPath}");
                        catalog.roomPresets.Add(new HospitalRoomPreset
                        {
                            presetId = pr.presetId,
                            subFamilyCode = pr.subFamilyCode,
                            subFamilyFolder = pr.subFamilyFolder,
                            subFamilyViName = pr.subFamilyViName,
                            viName = pr.viName,
                            enName = pr.enName,
                            roomType = pr.roomType,
                            footprintMeters = pr.footprintMeters != null && pr.footprintMeters.Length == 2
                                ? new Vector2(pr.footprintMeters[0], pr.footprintMeters[1])
                                : Vector2.one,
                            prefabPath = pPath,
                            thumbnailPath = pr.thumbnailPath ?? "",
                            prefab = savedPreset,
                            items = runtimeItems.ToArray(),
                        });
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(root);
                    }
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var subFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < catalog.entries.Count; i++)
                subFolders.Add(catalog.entries[i].subFamilyFolder);
            for (int p = 0; p < catalog.roomPresets.Count; p++)
                subFolders.Add(catalog.roomPresets[p].subFamilyFolder);

            Debug.Log($"CTCC_PROP_LIBRARY_BUILD items={catalog.entries.Count} presets={catalog.roomPresets.Count} categories=8 subFolders={subFolders.Count} asset={HospitalPropLibraryAsset.AssetPath}");

            // Export Unity-measured dimensions & triangle counts so tools/hospital_library_tool.py merges real bounds!
            var metricsPath = Path.Combine(RepoRootAbs(), "output", "hospital-realism-20261207", "library-unity-metrics.json");
            Directory.CreateDirectory(Path.GetDirectoryName(metricsPath));
            var sb = new System.Text.StringBuilder();
            sb.Append("{\n");
            for (int i = 0; i < catalog.entries.Count; i++)
            {
                var e = catalog.entries[i];
                var sz = e.measuredSizeMeters;
                sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                    "  \"{0}\": {{\"size\": [{1:F3}, {2:F3}, {3:F3}], \"tris\": {4}}}{5}\n",
                    e.libId, sz.x, sz.y, sz.z, e.triangleCount, i + 1 < catalog.entries.Count ? "," : "");
            }
            sb.Append("}\n");
            File.WriteAllText(metricsPath, sb.ToString());

            // 3. Render real 256x256 URP 3D studio thumbnails for all registered prefabs and room presets
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                RenderLibraryThumbnails(catalog);
            else
                Debug.LogWarning("CTCC_PROP_LIBRARY_THUMBS skipped (-nographics active; run without -nographics to render 3D thumbnails).");

            VerifyLibraryIntegrity();
        }

        [MenuItem("CTCC/Library/Render 3D Preview Thumbnails")]
        public static void RenderAllThumbnailsMenu()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
            if (catalog == null)
                throw new InvalidOperationException("HospitalPropLibrary.asset missing! Run Rebuild Standardized Prefab Library first.");
            RenderLibraryThumbnails(catalog);
        }

        private static void RenderLibraryThumbnails(HospitalPropLibraryAsset catalog)
        {
            string outDir = ThumbnailDirAbs();
            Directory.CreateDirectory(outDir);

            // Create clean temporary empty scene for isolated URP studio preview lighting (restores nothing since batchmode/single)
            var prevScenePath = EditorSceneManager.GetActiveScene().path;
            var studioScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.62f, 0.65f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.38f, 0.42f, 0.44f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.26f, 0.27f, 1f);
            RenderSettings.fog = false;

            var keyGo = new GameObject("StudioKeyLight");
            var key = keyGo.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.97f, 0.92f);
            key.intensity = 1.95f;
            key.shadows = LightShadows.None;
            keyGo.transform.rotation = Quaternion.Euler(40f, 152f, 0f); // Illuminates +Z front & +X right face

            var fillGo = new GameObject("StudioFillLight");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.76f, 0.88f, 0.96f);
            fill.intensity = 0.85f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(22f, -125f, 0f);

            var rimGo = new GameObject("StudioRimLight");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.90f, 0.96f, 0.94f);
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(18f, 18f, 0f);

            var camGo = new GameObject("StudioPreviewCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.085f, 0.115f, 0.130f, 1f);
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 200f;
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            urpCam.antialiasing = AntialiasingMode.None;

            const int size = 256;
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            cam.targetTexture = rt;

            int rendered = 0;
            try
            {
                void ShootPrefab(GameObject prefab, string outName, float azDeg, float elDeg, float margin)
                {
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    inst.transform.position = Vector3.zero;
                    inst.transform.rotation = Quaternion.identity;
                    try
                    {
                        var mrs = inst.GetComponentsInChildren<MeshRenderer>(true);
                        if (mrs.Length == 0) return;
                        var b = mrs[0].bounds;
                        for (int r = 1; r < mrs.Length; r++) b.Encapsulate(mrs[r].bounds);
                        float radius = Mathf.Max(0.06f, b.extents.magnitude);
                        float halfFovRad = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
                        float dist = (radius / Mathf.Sin(halfFovRad)) * margin;
                        cam.nearClipPlane = Mathf.Max(0.01f, dist - radius * 2.5f);
                        cam.farClipPlane = Mathf.Max(40f, dist + radius * 4f);

                        // Prefabs face +Z, so camera stands in +Z hemisphere looking back at center
                        float az = azDeg * Mathf.Deg2Rad;
                        float el = elDeg * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Cos(az) * Mathf.Cos(el));
                        cam.transform.position = b.center + dir * dist;
                        cam.transform.LookAt(b.center, Vector3.up);

                        cam.Render();
                        RenderTexture.active = rt;
                        tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                        tex.Apply();
                        var pngBytes = tex.EncodeToPNG();
                        string dstPath = Path.Combine(outDir, outName + ".png");
                        string tmpPath = dstPath + ".tmp";
                        for (int attempt = 0; attempt < 5; attempt++)
                        {
                            try
                            {
                                File.WriteAllBytes(tmpPath, pngBytes);
                                if (File.Exists(dstPath)) File.Delete(dstPath);
                                File.Move(tmpPath, dstPath);
                                break;
                            }
                            catch (IOException) when (attempt < 4)
                            {
                                System.Threading.Thread.Sleep(80 * (attempt + 1));
                            }
                        }
                        rendered++;
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(inst);
                    }
                }

                for (int i = 0; i < catalog.entries.Count; i++)
                {
                    var e = catalog.entries[i];
                    if (e.prefab == null) continue;
                    bool isWall = e.mountType == HospitalPropMountType.Wall;
                    bool isCeiling = e.mountType == HospitalPropMountType.Ceiling;
                    float az = isWall ? 16f : 31f;
                    float el = isWall ? 9f : (isCeiling ? -12f : 23f);
                    ShootPrefab(e.prefab, e.libId, az, el, 1.06f);
                }

                for (int p = 0; p < catalog.roomPresets.Count; p++)
                {
                    var pr = catalog.roomPresets[p];
                    if (pr.prefab == null) continue;
                    ShootPrefab(pr.prefab, pr.presetId, 34f, 30f, 1.08f);
                }
            }
            finally
            {
                RenderTexture.active = null;
                cam.targetTexture = null;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
                    EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"CTCC_PROP_LIBRARY_THUMBS rendered={rendered}/{catalog.entries.Count + catalog.roomPresets.Count} dir={outDir}");
        }

        [MenuItem("CTCC/Library/Verify Library Integrity")]
        public static void VerifyLibraryIntegrity()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
            if (catalog == null)
                throw new InvalidOperationException("HospitalPropLibrary.asset missing! Run Rebuild Standardized Prefab Library first.");

            int missingPrefabs = 0, missingMeshes = 0, missingMaterials = 0, invalidBounds = 0, badPresets = 0, missingThumbs = 0;
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string thumbDir = ThumbnailDirAbs();

            for (int i = 0; i < catalog.entries.Count; i++)
            {
                var e = catalog.entries[i];
                if (string.IsNullOrEmpty(e.libId) || !seenIds.Add(e.libId))
                    throw new InvalidOperationException("Duplicate or empty libId in HospitalPropLibrary.asset: " + e.libId);

                if (e.prefab == null) { missingPrefabs++; continue; }
                if (string.IsNullOrEmpty(e.subFamilyFolder) || !e.prefabPath.Contains("/" + e.subFamilyFolder + "/"))
                    throw new InvalidOperationException($"Prefab not organized under sub-family folder: {e.libId} -> {e.prefabPath}");

                var mfs = e.prefab.GetComponentsInChildren<MeshFilter>(true);
                var mrs = e.prefab.GetComponentsInChildren<MeshRenderer>(true);
                if (mfs.Length == 0 || mrs.Length == 0) missingMeshes++;
                for (int r = 0; r < mrs.Length; r++)
                {
                    var ms = mrs[r].sharedMaterials;
                    if (ms == null || ms.Length == 0) { missingMaterials++; continue; }
                    for (int m = 0; m < ms.Length; m++)
                        if (ms[m] == null || ms[m].shader == null || ms[m].shader.name == "Hidden/InternalErrorShader")
                            missingMaterials++;
                }
                if (e.measuredSizeMeters.sqrMagnitude < 1e-6f || e.triangleCount <= 0)
                    invalidBounds++;

                string tp = Path.Combine(thumbDir, e.libId + ".png");
                if (!File.Exists(tp) || new FileInfo(tp).Length < 200)
                    missingThumbs++;
            }

            for (int p = 0; p < catalog.roomPresets.Count; p++)
            {
                var pr = catalog.roomPresets[p];
                if (pr.prefab == null || pr.prefab.transform.childCount == 0)
                    badPresets++;
                string tp = Path.Combine(thumbDir, pr.presetId + ".png");
                if (!File.Exists(tp) || new FileInfo(tp).Length < 200)
                    missingThumbs++;
            }

            if (missingPrefabs > 0 || missingMeshes > 0 || missingMaterials > 0 || invalidBounds > 0 || badPresets > 0)
            {
                throw new InvalidOperationException(
                    $"CTCC_PROP_LIBRARY_VERIFY FAIL missingPrefabs={missingPrefabs} missingMeshes={missingMeshes} missingMaterials={missingMaterials} invalidBounds={invalidBounds} badPresets={badPresets}");
            }

            var verifySubFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < catalog.entries.Count; i++) verifySubFolders.Add(catalog.entries[i].subFamilyFolder);
            for (int p = 0; p < catalog.roomPresets.Count; p++) verifySubFolders.Add(catalog.roomPresets[p].subFamilyFolder);

            Debug.Log(
                $"CTCC_PROP_LIBRARY_VERIFY PASS items={catalog.entries.Count}/{catalog.entries.Count} " +
                $"presets={catalog.roomPresets.Count}/{catalog.roomPresets.Count} subFolders={verifySubFolders.Count} " +
                $"thumbs={catalog.entries.Count + catalog.roomPresets.Count - missingThumbs}/{catalog.entries.Count + catalog.roomPresets.Count} " +
                $"missingMeshes=0 missingMaterials=0 invalidBounds=0");
        }
    }
}
