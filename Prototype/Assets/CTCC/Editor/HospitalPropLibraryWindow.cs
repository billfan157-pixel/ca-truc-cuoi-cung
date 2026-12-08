using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CTCC.Editor
{
    /// <summary>
    /// DEC-WORLD-08 · Interactive Unity Editor Visual Asset Manager for An Sinh Hospital Library.
    /// Open via Menu: CTCC -> Library -> Hospital Asset Manager (Visual Browser).
    /// Provides 3-tier scientific browsing (8 Categories -> 32 Sub-Families + 09_Room_Presets),
    /// real 3D preview thumbnails, room-archetype BOM filters, 1-click Scene View spawn with Undo,
    /// Project Ping, and clipboard copy of PlaceLib("LIB-...") C# calls.
    /// </summary>
    public sealed class HospitalPropLibraryWindow : EditorWindow
    {
        private HospitalPropLibraryAsset catalog;
        private string searchText = "";
        private string selectedCategory = "";
        private string selectedSubFamily = "";
        private string selectedRoom = "";
        private int selectedMountIdx = 0;
        private int selectedLayerIdx = 0;
        private bool showPresetsTab = false;

        private HospitalPropEntry selectedEntry;
        private HospitalRoomPreset selectedPreset;

        private Vector2 sidebarScroll;
        private Vector2 gridScroll;
        private Vector2 detailScroll;

        private readonly Dictionary<string, Texture2D> thumbCache = new(StringComparer.OrdinalIgnoreCase);
        private string[] roomOptions = { "All Rooms" };
        private static readonly string[] MountOptions = { "All Mounts", "Floor", "Wall", "Ceiling", "Tabletop", "ExteriorGround", "Structural" };
        private static readonly string[] LayerOptions = { "All Layers", "PermanentRB", "ReportBOnly", "RealROnly" };

        [MenuItem("CTCC/Library/Hospital Asset Manager (Visual Browser)")]
        public static void OpenWindow()
        {
            var win = GetWindow<HospitalPropLibraryWindow>("An Sinh Asset Manager");
            win.minSize = new Vector2(960f, 580f);
            win.Show();
        }

        private void OnEnable()
        {
            ReloadCatalog();
        }

        private void OnDisable()
        {
            ClearThumbCache();
        }

        private void ClearThumbCache()
        {
            foreach (var kv in thumbCache)
                if (kv.Value != null) DestroyImmediate(kv.Value);
            thumbCache.Clear();
        }

        private void ReloadCatalog()
        {
            catalog = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
            ClearThumbCache();
            if (catalog != null)
            {
                var rooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var e in catalog.entries)
                    if (e.roomTypes != null)
                        foreach (var r in e.roomTypes)
                            rooms.Add(r);
                roomOptions = new[] { "All Rooms" }.Concat(rooms.OrderBy(x => x)).ToArray();
            }
        }

        private static string RepoRootAbs() =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        private Texture2D GetThumbnail(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (thumbCache.TryGetValue(id, out var cached)) return cached;
            string p = Path.Combine(RepoRootAbs(), "docs", "campus", "hospital-library", "thumbnails", id + ".png");
            if (!File.Exists(p))
            {
                thumbCache[id] = null;
                return null;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (tex.LoadImage(File.ReadAllBytes(p)))
            {
                tex.hideFlags = HideFlags.HideAndDontSave;
                thumbCache[id] = tex;
                return tex;
            }
            DestroyImmediate(tex);
            thumbCache[id] = null;
            return null;
        }

        private void OnGUI()
        {
            DrawTopToolbar();
            if (catalog == null)
            {
                EditorGUILayout.HelpBox(
                    "HospitalPropLibrary.asset not found at " + HospitalPropLibraryAsset.AssetPath +
                    ". Click 'Rebuild Library' above to generate all 228 standardized Prefabs & 10 Room Presets.",
                    MessageType.Warning);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            DrawSidebar();
            DrawMainGrid();
            DrawDetailInspector();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Toggle(!showPresetsTab, $"Props ({catalog?.entries.Count ?? 0})", EditorStyles.toolbarButton, GUILayout.Width(96f)))
                showPresetsTab = false;
            if (GUILayout.Toggle(showPresetsTab, $"Room Presets ({catalog?.roomPresets.Count ?? 0})", EditorStyles.toolbarButton, GUILayout.Width(122f)))
                showPresetsTab = true;

            GUILayout.Space(8f);
            searchText = GUILayout.TextField(searchText, EditorStyles.toolbarSearchField, GUILayout.MinWidth(180f));

            int roomIdx = Array.IndexOf(roomOptions, selectedRoom);
            if (roomIdx < 0) roomIdx = 0;
            int newRoomIdx = EditorGUILayout.Popup(roomIdx, roomOptions, EditorStyles.toolbarPopup, GUILayout.Width(115f));
            selectedRoom = newRoomIdx == 0 ? "" : roomOptions[newRoomIdx];

            selectedMountIdx = EditorGUILayout.Popup(selectedMountIdx, MountOptions, EditorStyles.toolbarPopup, GUILayout.Width(98f));
            selectedLayerIdx = EditorGUILayout.Popup(selectedLayerIdx, LayerOptions, EditorStyles.toolbarPopup, GUILayout.Width(98f));

            if (GUILayout.Button("Reset", EditorStyles.toolbarButton, GUILayout.Width(48f)))
            {
                searchText = "";
                selectedCategory = "";
                selectedSubFamily = "";
                selectedRoom = "";
                selectedMountIdx = 0;
                selectedLayerIdx = 0;
            }

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Open HTML Catalog", EditorStyles.toolbarButton, GUILayout.Width(122f)))
            {
                string htmlPath = Path.Combine(RepoRootAbs(), "docs", "campus", "hospital-library", "catalog.html");
                if (File.Exists(htmlPath)) Application.OpenURL("file:///" + htmlPath.Replace('\\', '/'));
            }
            if (GUILayout.Button("Verify", EditorStyles.toolbarButton, GUILayout.Width(54f)))
                HospitalPropLibraryBuilder.VerifyLibraryIntegrity();
            if (GUILayout.Button("Rebuild Library", EditorStyles.toolbarButton, GUILayout.Width(100f)))
            {
                HospitalPropLibraryBuilder.RebuildAndVerifyLibrary();
                ReloadCatalog();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSidebar()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(250f));
            sidebarScroll = EditorGUILayout.BeginScrollView(sidebarScroll);

            GUILayout.Label("3-Tier Scientific Taxonomy", EditorStyles.boldLabel);
            if (GUILayout.Button($"All Categories ({catalog.entries.Count})",
                string.IsNullOrEmpty(selectedCategory) && !showPresetsTab ? EditorStyles.miniButtonMid : EditorStyles.miniButton))
            {
                showPresetsTab = false;
                selectedCategory = "";
                selectedSubFamily = "";
            }

            var cats = catalog.entries.GroupBy(e => e.categoryFolder).OrderBy(g => g.Key);
            foreach (var cg in cats)
            {
                bool catSel = !showPresetsTab && selectedCategory == cg.Key && string.IsNullOrEmpty(selectedSubFamily);
                GUI.backgroundColor = catSel ? new Color(0.32f, 0.78f, 0.56f) : Color.white;
                if (GUILayout.Button($"{cg.Key} ({cg.Count()})", EditorStyles.miniButtonLeft))
                {
                    showPresetsTab = false;
                    selectedCategory = cg.Key;
                    selectedSubFamily = "";
                }
                GUI.backgroundColor = Color.white;

                var sfs = cg.GroupBy(e => e.subFamilyFolder).OrderBy(g => g.Key);
                foreach (var sfg in sfs)
                {
                    bool sfSel = !showPresetsTab && selectedSubFamily == sfg.Key;
                    EditorGUILayout.BeginHorizontal();
                    GUILayout.Space(14f);
                    GUI.backgroundColor = sfSel ? new Color(0.38f, 0.72f, 0.84f) : Color.white;
                    if (GUILayout.Button($"{sfg.Key} ({sfg.Count()})", EditorStyles.miniButton))
                    {
                        showPresetsTab = false;
                        selectedCategory = cg.Key;
                        selectedSubFamily = sfg.Key;
                    }
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(10f);
            GUILayout.Label("Room Dressing Presets", EditorStyles.boldLabel);
            GUI.backgroundColor = showPresetsTab ? new Color(0.88f, 0.66f, 0.34f) : Color.white;
            if (GUILayout.Button($"09_Room_Presets ({catalog.roomPresets.Count} kits)", EditorStyles.miniButton))
                showPresetsTab = true;
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private List<HospitalPropEntry> FilterEntries()
        {
            string q = (searchText ?? "").Trim().ToLowerInvariant();
            string mountFilter = selectedMountIdx > 0 ? MountOptions[selectedMountIdx] : "";
            string layerFilter = selectedLayerIdx > 0 ? LayerOptions[selectedLayerIdx] : "";
            var list = new List<HospitalPropEntry>();
            for (int i = 0; i < catalog.entries.Count; i++)
            {
                var e = catalog.entries[i];
                if (!string.IsNullOrEmpty(selectedCategory) && e.categoryFolder != selectedCategory) continue;
                if (!string.IsNullOrEmpty(selectedSubFamily) && e.subFamilyFolder != selectedSubFamily) continue;
                if (!string.IsNullOrEmpty(selectedRoom) && (e.roomTypes == null || !e.roomTypes.Contains(selectedRoom))) continue;
                if (!string.IsNullOrEmpty(mountFilter) && e.mountType.ToString() != mountFilter) continue;
                if (!string.IsNullOrEmpty(layerFilter) && e.defaultLayer.ToString() != layerFilter) continue;
                if (!string.IsNullOrEmpty(q))
                {
                    bool hit = (e.libId != null && e.libId.ToLowerInvariant().Contains(q))
                        || (e.viName != null && e.viName.ToLowerInvariant().Contains(q))
                        || (e.enName != null && e.enName.ToLowerInvariant().Contains(q))
                        || (e.sourceFbx != null && e.sourceFbx.ToLowerInvariant().Contains(q))
                        || (e.subFamilyFolder != null && e.subFamilyFolder.ToLowerInvariant().Contains(q));
                    if (!hit) continue;
                }
                list.Add(e);
            }
            return list;
        }

        private void DrawMainGrid()
        {
            EditorGUILayout.BeginVertical(GUILayout.ExpandWidth(true));
            gridScroll = EditorGUILayout.BeginScrollView(gridScroll);

            float availW = Mathf.Max(260f, position.width - 250f - 310f - 28f);
            const float cardW = 148f;
            const float cardH = 186f;
            int cols = Mathf.Max(1, Mathf.FloorToInt(availW / (cardW + 8f)));

            if (!showPresetsTab)
            {
                var list = FilterEntries();
                GUILayout.Label($"Showing {list.Count} / {catalog.entries.Count} standardized prefabs", EditorStyles.miniBoldLabel);
                int idx = 0;
                while (idx < list.Count)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int c = 0; c < cols && idx < list.Count; c++, idx++)
                    {
                        var e = list[idx];
                        bool isSel = selectedEntry == e;
                        GUI.backgroundColor = isSel ? new Color(0.32f, 0.78f, 0.56f) : Color.white;
                        EditorGUILayout.BeginVertical("box", GUILayout.Width(cardW), GUILayout.Height(cardH));
                        GUI.backgroundColor = Color.white;

                        var thumb = GetThumbnail(e.libId);
                        var btnContent = thumb != null ? new GUIContent(thumb) : new GUIContent(e.libId);
                        if (GUILayout.Button(btnContent, GUILayout.Width(cardW - 12f), GUILayout.Height(112f)))
                        {
                            selectedEntry = e;
                            selectedPreset = null;
                        }
                        GUILayout.Label($"{e.libId} · {e.subFamilyCode}", EditorStyles.miniBoldLabel);
                        GUILayout.Label(e.viName, EditorStyles.wordWrappedMiniLabel, GUILayout.Height(30f));
                        EditorGUILayout.EndVertical();
                    }
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                GUILayout.Label($"Showing {catalog.roomPresets.Count} reusable Nested-Prefab Room Presets", EditorStyles.miniBoldLabel);
                int idx = 0;
                while (idx < catalog.roomPresets.Count)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int c = 0; c < cols && idx < catalog.roomPresets.Count; c++, idx++)
                    {
                        var pr = catalog.roomPresets[idx];
                        bool isSel = selectedPreset == pr;
                        GUI.backgroundColor = isSel ? new Color(0.88f, 0.66f, 0.34f) : Color.white;
                        EditorGUILayout.BeginVertical("box", GUILayout.Width(cardW), GUILayout.Height(cardH));
                        GUI.backgroundColor = Color.white;

                        var thumb = GetThumbnail(pr.presetId);
                        var btnContent = thumb != null ? new GUIContent(thumb) : new GUIContent(pr.presetId);
                        if (GUILayout.Button(btnContent, GUILayout.Width(cardW - 12f), GUILayout.Height(112f)))
                        {
                            selectedPreset = pr;
                            selectedEntry = null;
                        }
                        GUILayout.Label(pr.presetId, EditorStyles.miniBoldLabel);
                        GUILayout.Label(pr.viName, EditorStyles.wordWrappedMiniLabel, GUILayout.Height(30f));
                        EditorGUILayout.EndVertical();
                    }
                    GUILayout.FlexibleSpace();
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawDetailInspector()
        {
            EditorGUILayout.BeginVertical("box", GUILayout.Width(300f));
            detailScroll = EditorGUILayout.BeginScrollView(detailScroll);

            if (selectedEntry != null)
            {
                var e = selectedEntry;
                GUILayout.Label($"{e.libId}", EditorStyles.boldLabel);
                GUILayout.Label(e.viName, EditorStyles.wordWrappedLabel);
                GUILayout.Label(e.enName, EditorStyles.miniLabel);

                var thumb = GetThumbnail(e.libId);
                if (thumb != null)
                {
                    var rect = GUILayoutUtility.GetRect(240f, 220f);
                    GUI.DrawTexture(rect, thumb, ScaleMode.ScaleToFit);
                }

                GUILayout.Space(6f);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Spawn in Scene")) SpawnPrefabInScene(e.prefab);
                if (GUILayout.Button("Ping Prefab")) PingAsset(e.prefab);
                EditorGUILayout.EndHorizontal();

                if (GUILayout.Button("Copy PlaceLib(...) C#"))
                {
                    EditorGUIUtility.systemCopyBuffer = $"PlaceLib(\"{e.libId}\", parentGroup, new Vector3(0f, 0f, 0f), 0f);";
                    ShowNotification(new GUIContent($"Copied PlaceLib(\"{e.libId}\")"));
                }

                GUILayout.Space(8f);
                DrawField("Category", e.categoryFolder);
                DrawField("Sub-Family", $"{e.subFamilyFolder}\n({e.subFamilyViName})");
                DrawField("Dimensions", $"{e.measuredSizeMeters.x:F2} × {e.measuredSizeMeters.y:F2} × {e.measuredSizeMeters.z:F2} m");
                DrawField("Triangles", $"{e.triangleCount:N0} tris");
                DrawField("Mount / Layer", $"{e.mountType} / {e.defaultLayer}");
                DrawField("Collider / Era", $"{e.colliderPolicy} / {e.era}");
                DrawField("Rooms", e.roomTypes != null ? string.Join(", ", e.roomTypes) : "—");
                DrawField("Research", e.researchRefs != null ? string.Join(", ", e.researchRefs) : "—");
                DrawField("Prefab Path", e.prefabPath);
                DrawField("Source FBX", string.IsNullOrEmpty(e.subPart) ? e.sourceFbx : $"{e.sourceFbx}.{e.subPart}");
                DrawField("Source .blend", e.sourceBlend);
                DrawField("Generator .py", e.generatorScript);
                if (!string.IsNullOrEmpty(e.notes)) DrawField("Notes", e.notes);
            }
            else if (selectedPreset != null)
            {
                var pr = selectedPreset;
                GUILayout.Label(pr.presetId, EditorStyles.boldLabel);
                GUILayout.Label(pr.viName, EditorStyles.wordWrappedLabel);
                var thumb = GetThumbnail(pr.presetId);
                if (thumb != null)
                {
                    var rect = GUILayoutUtility.GetRect(240f, 220f);
                    GUI.DrawTexture(rect, thumb, ScaleMode.ScaleToFit);
                }

                GUILayout.Space(6f);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Spawn Room Kit")) SpawnPrefabInScene(pr.prefab);
                if (GUILayout.Button("Ping Preset")) PingAsset(pr.prefab);
                EditorGUILayout.EndHorizontal();

                DrawField("Sub-Group", pr.subFamilyFolder);
                DrawField("Room Type", pr.roomType);
                DrawField("Footprint", $"{pr.footprintMeters.x:F2} × {pr.footprintMeters.y:F2} m");
                DrawField("Prefab Path", pr.prefabPath);
                if (pr.items != null)
                {
                    GUILayout.Space(6f);
                    GUILayout.Label($"Nested Items ({pr.items.Length}):", EditorStyles.boldLabel);
                    foreach (var it in pr.items)
                        GUILayout.Label($"• {it.libId} @ ({it.localPosition.x:F2}, {it.localPosition.y:F2}, {it.localPosition.z:F2})", EditorStyles.miniLabel);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Select any hospital prop or room preset to inspect dimensions, source traceability, or 1-click spawn into the active scene.", MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private static void DrawField(string label, string value)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(label, EditorStyles.miniBoldLabel, GUILayout.Width(86f));
            EditorGUILayout.SelectableLabel(value ?? "—", EditorStyles.wordWrappedMiniLabel, GUILayout.MinHeight(18f), GUILayout.MaxHeight(46f));
            EditorGUILayout.EndHorizontal();
        }

        private static void PingAsset(UnityEngine.Object obj)
        {
            if (obj == null) return;
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }

        private static void SpawnPrefabInScene(GameObject prefab)
        {
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (go == null) return;
            Vector3 pos = Vector3.zero;
            if (SceneView.lastActiveSceneView != null)
                pos = SceneView.lastActiveSceneView.pivot;
            go.transform.position = pos;
            Undo.RegisterCreatedObjectUndo(go, "Spawn Hospital Library Asset " + prefab.name);
            Selection.activeGameObject = go;
        }
    }
}
