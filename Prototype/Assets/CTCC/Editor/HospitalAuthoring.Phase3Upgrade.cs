using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    /// <summary>
    /// Phase 3 AAA Upgrade:
    /// 1) Multi-material hero slot resolution for interior furniture (breaking the strict 1-material cap).
    /// 2) Automated CrossFade LODGroup pipeline across all prop &amp; furniture FBX placements.
    /// 3) Physical 3D architectural trim breakup (baseboards, hospital crash rails, stainless corner guards, ceiling ribs)
    ///    to eliminate flat 24-vertex box-wall silhouettes in main playable corridors and wards.
    /// </summary>
    public sealed partial class HospitalAuthoring
    {
        private const string Phase3TrimGroup = "Phase3 · Chi tiết Kiến trúc 3D (Phào · Gờ băng ca · Nẹp góc)";

        [MenuItem("Ca Trực Cuối Cùng/Phase 3 · Chạy toàn bộ Nâng cấp Phase 3 (LOD + Vải + Kiến trúc)")]
        public static void RunFullPhase3Upgrade()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            UpdateCloseupGeometry();
            ApplyArchitecturalTrimAllZones(promptSave: false);
            ApplyPropLODGroupsAllZones(promptSave: false);

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
            Debug.Log("[CTCC Phase 3] Completed full Phase 3 upgrade (High-Density Cloth + 3D Architectural Trim + CrossFade LODGroups).");
        }

        [MenuItem("Ca Trực Cuối Cùng/Phase 3 · Tạo LODGroup hàng loạt cho Props & Nội thất")]
        public static void ApplyPropLODGroupsAllZonesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyPropLODGroupsAllZones(promptSave: false);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
        }

        [MenuItem("Ca Trực Cuối Cùng/Phase 3 · Bổ sung Chi tiết Kiến trúc 3D (Phào, Gờ băng ca, Nẹp góc)")]
        public static void ApplyArchitecturalTrimAllZonesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ApplyArchitecturalTrimAllZones(promptSave: false);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
        }

        // --- 1. MULTI-MATERIAL HERO INTERIOR SLOT RESOLVER ---
        private static void ResolveHeroInteriorSlot(string slotName, Material defaultAged, Material defaultInUse,
            out Material realMat, out Material reportMat)
        {
            string lower = (slotName ?? string.Empty).ToLowerInvariant();
            if (lower.Contains("glass") || lower.Contains("water") || lower.Contains("bottle") || lower.Contains("acrylic"))
            {
                realMat = LoadPhase3Material("Phase3_HeroGlassR", new Color(0.66f, 0.78f, 0.76f, 0.34f), 0.05f, 0.92f, transparent: true);
                reportMat = LoadPhase3Material("Phase3_HeroGlassB", new Color(0.78f, 0.90f, 0.88f, 0.28f), 0.05f, 0.95f, transparent: true);
                return;
            }
            if (lower.Contains("steel") || lower.Contains("chrome") || lower.Contains("inox") || lower.Contains("brass") || lower.Contains("metal"))
            {
                realMat = LoadPhase3Material("Phase3_HeroInoxR", new Color(0.56f, 0.58f, 0.56f, 1f), 0.86f, 0.62f, transparent: false);
                reportMat = LoadPhase3Material("Phase3_HeroInoxB", new Color(0.72f, 0.75f, 0.74f, 1f), 0.90f, 0.78f, transparent: false);
                return;
            }
            if (lower.Contains("screen") || lower.Contains("emissive") || lower.Contains("led"))
            {
                realMat = LoadPhase3Material("Phase3_HeroEmissiveR", new Color(0.08f, 0.14f, 0.12f, 1f), 0.15f, 0.82f, transparent: false,
                    emission: new Color(0.18f, 0.62f, 0.44f) * 1.4f);
                reportMat = LoadPhase3Material("Phase3_HeroEmissiveB", new Color(0.10f, 0.16f, 0.15f, 1f), 0.15f, 0.85f, transparent: false,
                    emission: new Color(0.28f, 0.78f, 0.62f) * 1.8f);
                return;
            }
            realMat = defaultAged;
            reportMat = defaultInUse;
        }

        // --- 2. AUTOMATED CROSSFADE LODGROUP PIPELINE ---
        private static void ApplyPropLODGroupsAllZones(bool promptSave)
        {
            if (promptSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int totalAdded = 0;
            int totalUpdated = 0;

            foreach (var spec in ZoneSpecs)
            {
                string scenePath = Root + "/Scenes/" + spec.name + ".unity";
                if (!System.IO.File.Exists(scenePath)) continue;
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                bool dirty = false;

                foreach (var root in scene.GetRootGameObjects())
                {
                    var allTransforms = root.GetComponentsInChildren<Transform>(true);
                    for (int i = 0; i < allTransforms.Length; i++)
                    {
                        var t = allTransforms[i];
                        if (t == null) continue;
                        string n = t.name;
                        if (!IsEligiblePropForLOD(n)) continue;
                        // Avoid nested LODGroups if an ancestor already manages LOD
                        if (t.parent != null && t.parent.GetComponentInParent<LODGroup>(true) != null) continue;

                        bool existed = t.GetComponent<LODGroup>() != null;
                        if (AttachPropLODGroupIfEligible(t.gameObject, n))
                        {
                            dirty = true;
                            if (existed) totalUpdated++;
                            else totalAdded++;
                        }
                    }
                }

                if (dirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            Debug.Log($"[CTCC Phase 3 LOD] Added={totalAdded}, Updated={totalUpdated} CrossFade LODGroups across hospital zones.");
        }

        private static bool IsEligiblePropForLOD(string objName)
        {
            if (string.IsNullOrEmpty(objName)) return false;
            return objName.StartsWith("CTCC_PROP_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_INTERIOR_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_REAL_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_LOC02_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_LOC03_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_ENV_", StringComparison.Ordinal)
                || objName.StartsWith("CTCC_HALL_", StringComparison.Ordinal);
        }

        private static bool AttachPropLODGroupIfEligible(GameObject holder, string fbxName)
        {
            if (holder == null || !IsEligiblePropForLOD(fbxName)) return false;
            // Skip structural shells, trees, facades, and curtains that must stay visible at long range
            if (fbxName.Contains("Facade") || fbxName.Contains("Arch") || fbxName.Contains("Curtain") ||
                fbxName.Contains("Beams") || fbxName.Contains("Canopy") || fbxName.Contains("Walkway"))
                return false;

            var renderers = holder.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r != null && r.enabled)
                .ToArray();
            if (renderers.Length == 0) return false;

            Bounds combined = renderers[0].bounds;
            int totalTris = 0;
            for (int i = 0; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
                if (renderers[i].TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null)
                    totalTris += mf.sharedMesh.triangles.Length / 3;
            }

            float maxExtent = Mathf.Max(combined.size.x, Mathf.Max(combined.size.y, combined.size.z));
            // Small clutter culls earlier (~3.5% screen height); medium furniture at ~1.8%; large hero vehicles/beds at ~0.9%
            float cullHeight = maxExtent < 0.45f ? 0.036f : (maxExtent < 1.35f ? 0.020f : 0.009f);

            if (maxExtent < .45f)
                foreach (var r in renderers)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                        GameObjectUtility.GetStaticEditorFlags(r.gameObject) & ~StaticEditorFlags.ContributeGI);
                }

            // Imported LOD0/1/2 already own their renderers. A second group on the
            // holder causes duplicate registration and re-enables hidden meshes.
            var imported = holder.GetComponentsInChildren<LODGroup>(true).Where(g => g.gameObject != holder).ToArray();
            if (imported.Length != 0)
            {
                foreach (var native in imported)
                {
                    native.fadeMode = LODFadeMode.CrossFade;
                    native.animateCrossFading = true;
                    var levels = native.GetLODs();
                    if (levels.Length > 0 && maxExtent < .45f)
                    {
                        int last = levels.Length - 1;
                        levels[last].screenRelativeTransitionHeight = last == 0 ? cullHeight :
                            Mathf.Min(cullHeight, levels[last - 1].screenRelativeTransitionHeight * .9f);
                        native.SetLODs(levels);
                    }
                    if (PrefabUtility.IsPartOfPrefabInstance(native))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(native);
                }
                return true;
            }
            var group = holder.GetComponent<LODGroup>();
            if (group == null) group = holder.AddComponent<LODGroup>();
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = true;

            // If multi-renderer prop has small detail sub-meshes, drop the smallest detail renderers at LOD1 (7% screen height)
            if (renderers.Length >= 3 && totalTris >= 1200)
            {
                float thresholdSize = maxExtent * 0.24f;
                var majorRenderers = renderers.Where(r => r.bounds.size.magnitude >= thresholdSize).ToArray();
                if (majorRenderers.Length > 0 && majorRenderers.Length < renderers.Length)
                {
                    var lods = new[]
                    {
                        new LOD(0.14f, renderers) { fadeTransitionWidth = 0.18f },
                        new LOD(cullHeight, majorRenderers) { fadeTransitionWidth = 0.22f }
                    };
                    group.SetLODs(lods);
                    group.RecalculateBounds();
                    return true;
                }
            }

            // Single-renderer or compact prop: crisp LOD0 with smooth CrossFade cull at distance
            var singleLods = new[]
            {
                new LOD(cullHeight, renderers) { fadeTransitionWidth = 0.22f }
            };
            group.SetLODs(singleLods);
            group.RecalculateBounds();
            return true;
        }

        // --- 3. 3D ARCHITECTURAL TRIM BREAKUP (PHÁ KHỐI HỘP 24-VERTEX — BEVELED + 2K TRIM SHEET!) ---
        private const string BeveledTrimAssetFile = Root + "/Generated/BeveledTrimMeshes.asset";
        private static readonly Dictionary<string, Mesh> BeveledTrimMeshCache = new(StringComparer.Ordinal);
        private static bool beveledTrimLoaded;

        internal static void ResetBeveledTrimAssets()
        {
            BeveledTrimMeshCache.Clear();
            beveledTrimLoaded = false;
            if (System.IO.File.Exists(BeveledTrimAssetFile))
                AssetDatabase.DeleteAsset(BeveledTrimAssetFile);
        }

        private static void EnsureBeveledTrimCacheLoaded()
        {
            if (beveledTrimLoaded) return;
            beveledTrimLoaded = true;
            if (!System.IO.File.Exists(BeveledTrimAssetFile)) return;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(BeveledTrimAssetFile))
            {
                if (obj is Mesh m && !string.IsNullOrEmpty(m.name))
                    BeveledTrimMeshCache[m.name] = m;
            }
        }

        /// <summary>
        /// Builds a real 45-degree chamfered/beveled 3D trim profile mesh UV-mapped cleanly to one of the
        /// 8 horizontal PBR bands (0..7) of ArchTrimSheetB/R (2048x2048), persisted inside BeveledTrimMeshes.asset.
        /// Band 0: Terrazzo baseboard | Band 1: Dado chair rail | Band 2: Stretcher crash rail
        /// Band 3: Ceiling cornice    | Band 4: Riveted inox guard | Band 5: Floor expansion joint
        /// Band 6: Concrete beam      | Band 7: Molded wood trim
        /// </summary>
        internal static Mesh GetOrCreateBeveledTrimMesh(Vector3 size, int trimBand, bool lengthAlongX, float chamfer = 0.008f)
        {
            EnsureBeveledTrimCacheLoaded();
            float len = lengthAlongX ? size.x : size.z;
            float dep = lengthAlongX ? size.z : size.x;
            float hgt = size.y;
            float c = Mathf.Clamp(chamfer, 0.002f, Mathf.Min(dep, hgt) * 0.34f);
            string meshName = $"BeveledTrim_{size.x:F3}_{size.y:F3}_{size.z:F3}_b{trimBand}_{(lengthAlongX ? "X" : "Z")}_{c:F3}";
            if (BeveledTrimMeshCache.TryGetValue(meshName, out var cached) && cached != null)
                return cached;

            // Octagonal chamfered 2D cross-section (8 vertices per end cap, hard-split normals for crisp bevel highlights!)
            float hx = dep * 0.5f;
            float hy = hgt * 0.5f;
            float hl = len * 0.5f;
            var prof = new Vector2[]
            {
                new(-hx + c, -hy), new( hx - c, -hy),
                new( hx, -hy + c), new( hx,  hy - c),
                new( hx - c,  hy), new(-hx + c,  hy),
                new(-hx,  hy - c), new(-hx, -hy + c),
            };
            float v0 = (trimBand + 0.025f) / 8.0f;
            float v1 = (trimBand + 0.975f) / 8.0f;
            float uRepeat = Mathf.Max(0.5f, len / 1.85f);

            var verts = new List<Vector3>(80);
            var uvs = new List<Vector2>(80);
            var tris = new List<int>(120);

            Vector3 ToLocal(float along, float across, float up) =>
                lengthAlongX ? new Vector3(along, up, across) : new Vector3(across, up, along);

            // Extruded chamfered perimeter faces (each facet uses clean split vertices for sharp architectural bevel normals)
            for (int i = 0; i < prof.Length; i++)
            {
                var pA = prof[i];
                var pB = prof[(i + 1) % prof.Length];
                float va = Mathf.Lerp(v0, v1, Mathf.InverseLerp(-hy, hy, pA.y));
                float vb = Mathf.Lerp(v0, v1, Mathf.InverseLerp(-hy, hy, pB.y));
                // For horizontal faces (top/bottom) map across to band span so concrete/wood grain never stretches
                if (Mathf.Abs(pA.y - pB.y) < 1e-4f)
                {
                    va = Mathf.Lerp(v0, v1, 0.15f);
                    vb = Mathf.Lerp(v0, v1, 0.85f);
                }
                int b = verts.Count;
                verts.Add(ToLocal(-hl, pA.x, pA.y)); uvs.Add(new Vector2(0f, va));
                verts.Add(ToLocal( hl, pA.x, pA.y)); uvs.Add(new Vector2(uRepeat, va));
                verts.Add(ToLocal( hl, pB.x, pB.y)); uvs.Add(new Vector2(uRepeat, vb));
                verts.Add(ToLocal(-hl, pB.x, pB.y)); uvs.Add(new Vector2(0f, vb));
                if (lengthAlongX)
                {
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 1);
                    tris.Add(b); tris.Add(b + 3); tris.Add(b + 2);
                }
                else
                {
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b); tris.Add(b + 2); tris.Add(b + 3);
                }
            }

            // Two beveled end caps
            foreach (float endSign in new[] { -1f, 1f })
            {
                int centerIdx = verts.Count;
                verts.Add(ToLocal(endSign * hl, 0f, 0f));
                uvs.Add(new Vector2(0.5f, (v0 + v1) * 0.5f));
                for (int i = 0; i < prof.Length; i++)
                {
                    verts.Add(ToLocal(endSign * hl, prof[i].x, prof[i].y));
                    uvs.Add(new Vector2(0.5f + prof[i].x * 0.4f, Mathf.Lerp(v0, v1, Mathf.InverseLerp(-hy, hy, prof[i].y))));
                }
                bool flip = (endSign > 0f) ^ lengthAlongX;
                for (int i = 0; i < prof.Length; i++)
                {
                    int next = (i + 1) % prof.Length;
                    if (flip)
                    {
                        tris.Add(centerIdx); tris.Add(centerIdx + 1 + next); tris.Add(centerIdx + 1 + i);
                    }
                    else
                    {
                        tris.Add(centerIdx); tris.Add(centerIdx + 1 + i); tris.Add(centerIdx + 1 + next);
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            if (!System.IO.File.Exists(BeveledTrimAssetFile))
            {
                AssetDatabase.CreateAsset(mesh, BeveledTrimAssetFile);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, BeveledTrimAssetFile);
            }
            BeveledTrimMeshCache[meshName] = mesh;
            return mesh;
        }

        private static void ApplyArchitecturalTrimAllZones(bool promptSave)
        {
            if (promptSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var spec in ZoneSpecs)
            {
                if (spec.id is not ("LOC02" or "LOC03" or "LOC04")) continue;
                UpdateRegion(spec.name, BuildPhase3ArchitecturalTrim);
            }
        }

        private static void BuildPhase3ArchitecturalTrim(ZoneRegion region)
        {
            var permanentRoot = region.transform.Find("Physical continuity");
            if (permanentRoot == null) return;

            var existing = permanentRoot.Find(Phase3TrimGroup);
            if (existing != null)
            {
                region.finishes.RemoveAll(f => f.renderer && f.renderer.transform.IsChildOf(existing));
                Object.DestroyImmediate(existing.gameObject);
            }
            var root = Group(Phase3TrimGroup, permanentRoot);

            // Use 2048x2048 PBR ArchTrimSheetR/B (real normals, AO, metallic, roughness) with clean fallback
            var trimR = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_ArchTrimSheetR.mat")
                     ?? LoadPhase3Material("Phase3_BaseboardTerrazzoR", new Color(0.24f, 0.25f, 0.23f, 1f), 0.05f, 0.36f, false);
            var trimB = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_ArchTrimSheetB.mat")
                     ?? LoadPhase3Material("Phase3_BaseboardTerrazzoB", new Color(0.38f, 0.42f, 0.40f, 1f), 0.05f, 0.52f, false);

            void AddBeveledTrim(string name, Vector3 pos, Vector3 size, int trimBand, bool lengthAlongX, float chamfer = 0.008f, bool castShadow = false)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                go.transform.localPosition = pos;
                go.isStatic = true;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = GetOrCreateBeveledTrimMesh(size, trimBand, lengthAlongX, chamfer);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = trimR;
                mr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                mr.lightProbeUsage = LightProbeUsage.BlendProbes;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                region.finishes.Add(new LayerFinish { renderer = mr, real = trimR, report = trimB });
            }

            void AddWallRun(string tag, float xWall, float zStart, float zEnd, float inwardSignX, bool addCrashRail)
            {
                float len = Mathf.Abs(zEnd - zStart);
                if (len < 0.25f) return;
                float zMid = (zStart + zEnd) * 0.5f;
                // Chamfered terrazzo cove baseboard skirting (Band 0) — real 45-degree beveled profile!
                AddBeveledTrim(tag + " · Phào chân tường vát", new Vector3(xWall + inwardSignX * 0.012f, 0.068f, zMid),
                    new Vector3(0.024f, 0.136f, len), trimBand: 0, lengthAlongX: false, chamfer: 0.007f, castShadow: false);

                if (addCrashRail)
                {
                    // Beveled hospital stretcher crash rail (Band 2: dark ribbed rubber + brushed aluminum + hex bolts!)
                    AddBeveledTrim(tag + " · Gờ chống va băng ca vát", new Vector3(xWall + inwardSignX * 0.022f, 0.88f, zMid),
                        new Vector3(0.044f, 0.124f, len), trimBand: 2, lengthAlongX: false, chamfer: 0.010f, castShadow: false);
                }
            }

            void AddCornerGuard(string tag, float x, float z, float dirX, float dirZ)
            {
                // Riveted brushed stainless L-corner guard (Band 4) ONLY at true 90-degree architectural exterior corners!
                AddBeveledTrim(tag + " · Nẹp góc X", new Vector3(x + dirX * 0.026f, 0.84f, z),
                    new Vector3(0.052f, 1.50f, 0.010f), trimBand: 4, lengthAlongX: false, chamfer: 0.003f, castShadow: false);
                AddBeveledTrim(tag + " · Nẹp góc Z", new Vector3(x, 0.84f, z + dirZ * 0.026f),
                    new Vector3(0.010f, 1.50f, 0.052f), trimBand: 4, lengthAlongX: true, chamfer: 0.003f, castShadow: false);
            }

            switch (region.zoneId)
            {
                case "LOC02":
                    // Reception & lobby perimeter chamfered skirting + crash rails + true portal corner guards
                    AddWallRun("Sảnh · Tường Tây", -0.98f, -7.85f, -0.40f, +1f, addCrashRail: true);
                    AddWallRun("Sảnh · Tường Đông", 16.95f, -7.85f, 1.25f, -1f, addCrashRail: true);
                    AddCornerGuard("Sảnh · Góc cửa hành lang Tây", 2.50f, 1.50f, -1f, -1f);
                    AddCornerGuard("Sảnh · Góc cửa hành lang Đông", 5.50f, 1.50f, +1f, -1f);
                    break;

                case "LOC03":
                    // HALL ALREADY HAS sculpted Blender CTCC_ENV_HandrailBay & CTCC_ENV_ColumnPilaster!
                    // Keep ONLY chamfered terrazzo baseboards tucked cleanly between pilasters & doorways (ZERO overlapping boxy crash rails,
                    // and DELETE the buggy floating stainless strips at z=3.70 & z=6.40 that stuck out of solid flat walls!).
                    AddWallRun("HALL · Tường Tây đoạn Nam", 2.51f, 1.25f, 5.00f, +1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Tây đoạn Giữa", 2.51f, 5.50f, 6.86f, +1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Tây đoạn Bắc", 2.51f, 8.14f, 9.25f, +1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Tây đoạn Cấp cứu", 2.51f, 9.75f, 13.50f, +1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Đông đoạn Nam", 5.49f, 1.25f, 4.02f, -1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Đông đoạn Giữa", 5.49f, 5.48f, 9.25f, -1f, addCrashRail: false);
                    AddWallRun("HALL · Tường Đông đoạn Bắc", 5.49f, 9.75f, 13.50f, -1f, addCrashRail: false);
                    // Molded dado chair-rail molding along HALL plaster/dado junction (y=1.152m, Band 1) between pilasters & doors!
                    AddBeveledTrim("HALL · Gờ chỉ Đông Giữa", new Vector3(5.475f, 1.152f, 7.36f),
                        new Vector3(0.032f, 0.052f, 3.74f), trimBand: 1, lengthAlongX: false, chamfer: 0.008f);
                    AddBeveledTrim("HALL · Gờ chỉ Đông Bắc", new Vector3(5.475f, 1.152f, 11.62f),
                        new Vector3(0.032f, 0.052f, 3.74f), trimBand: 1, lengthAlongX: false, chamfer: 0.008f);
                    AddBeveledTrim("HALL · Gờ chỉ Tây Nam", new Vector3(2.525f, 1.152f, 3.12f),
                        new Vector3(0.032f, 0.052f, 3.74f), trimBand: 1, lengthAlongX: false, chamfer: 0.008f);
                    AddBeveledTrim("HALL · Gờ chỉ Tây Bắc", new Vector3(2.525f, 1.152f, 11.62f),
                        new Vector3(0.032f, 0.052f, 3.74f), trimBand: 1, lengthAlongX: false, chamfer: 0.008f);
                    AddWallRun("STAFF · Tường Tây", -0.99f, 2.00f, 15.20f, +1f, addCrashRail: false);
                    AddWallRun("STAFF · Tường Đông Nam", 1.09f, 2.00f, 6.94f, -1f, addCrashRail: false);
                    AddWallRun("STAFF · Tường Đông Bắc", 1.09f, 8.06f, 15.20f, -1f, addCrashRail: false);
                    // Ward 101 chamfered skirting
                    AddWallRun("P.101 · Tường Đông", 13.70f, 2.00f, Ward101WcDoorZ - WcDoorClear * .5f, -1f, addCrashRail: false);
                    break;

                case "LOC04":
                    // Emergency Corridor (Cấp cứu) beveled crash rails & true doorway corner guards
                    AddWallRun("Cấp cứu · Tường Tây", 2.51f, 15.80f, 21.60f, +1f, addCrashRail: true);
                    AddWallRun("Cấp cứu · Tường Đông", 8.88f, 15.80f, 21.60f, -1f, addCrashRail: true);
                    AddCornerGuard("Cấp cứu · Góc cửa vào Tây", 2.51f, 15.75f, +1f, +1f);
                    AddCornerGuard("Cấp cứu · Góc cửa vào Đông", 5.49f, 15.75f, -1f, +1f);
                    break;
            }
        }

        private static Material LoadPhase3Material(string matName, Color baseColor, float metallic, float smoothness,
            bool transparent, Color? emission = null)
        {
            string dir = Root + "/Generated/Materials";
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder(Root + "/Generated", "Materials");
            string path = dir + "/" + matName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.renderQueue = (int)RenderQueue.Transparent;
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
