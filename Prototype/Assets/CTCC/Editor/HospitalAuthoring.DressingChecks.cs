using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private static string ProjectorRoom(string zone, Vector3 p)
        {
            if (zone == "LOC02") return p.x >= 9.16f ? "P102" : "LOC02";
            if (zone == "LOC03") return p.x < 1.8f ? "STAFF" : p.x < 5.62f ? "HALL" :
                p.x >= 13.70f ? "WC" : "P101";
            return zone;
        }

        // DEC-WORLD-18: AAA multi-layer horror decal budget (84 combined B+R across rooms,
        // ~45-55 active in R, drawDistance clamped 18..25 m). Only trim lowest-priority ambient
        // stamps if a room ever exceeds 84.
        private const int MaxRoomProjectors = 84;

        private static int RedundantStamp(DecalProjector d)
        {
            string n = d.name;
            if (n.StartsWith("TubeHalo_")) return 1;
            if (n.StartsWith("TerrazzoSeep_")) return 2;
            if (n.StartsWith("BenchAO_") || n.StartsWith("CabContact_") || n.Contains(" · Contact")) return 3;
            if (n.EndsWith("AO") || n.EndsWith("_AO")) return 4;
            if (n.StartsWith("BaseGrime_") || n.StartsWith("BedContact_")) return 5;
            if (n.StartsWith("RustWindow_") || n is "PaintLoss_East" or "PaintLoss_South") return 6;
            if (n.StartsWith("Ward101 MedCab caster") || n.StartsWith("P101 · Công tắc")) return 7;
            if (n.Contains("WindDrift") || n.Contains("KickGrime") || n.Contains("Crumb") || n.Contains("DragScuff")) return 8;
            return 0;
        }

        private static void BudgetProjectors(ZoneRegion region)
        {
            // Size-dependent culling must use the fitted instance, including
            // any final shrink to the wall band, after the scene has reloaded.
            foreach (var t in region.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("CTCC_REAL_Dressing", StringComparison.Ordinal))
                    ConfigureDressingProp(t.parent.gameObject);
            foreach (var group in region.GetComponentsInChildren<DecalProjector>(true)
                .GroupBy(p => ProjectorRoom(region.zoneId, p.transform.position)))
            {
                int excess = Mathf.Max(0, group.Count() - MaxRoomProjectors);
                var trim = group.Where(d => RedundantStamp(d) != 0).OrderBy(RedundantStamp)
                    .ThenBy(d => d.name, StringComparer.Ordinal).Take(excess).ToArray();
                if (trim.Length != excess)
                    throw new InvalidOperationException($"Decal budget {group.Key}: need {excess}, eligible {trim.Length}");
                foreach (var d in group.Except(trim))
                    d.drawDistance = Mathf.Clamp(d.drawDistance, 18, 25);
                foreach (var d in trim) Object.DestroyImmediate(d.gameObject);
                Debug.Log($"CTCC_DRESSING_PROJECTORS {group.Key} total={group.Count() - excess} stripped={excess}");
            }
        }

        private static void FinalizeDressing()
        {
            RefreshDressingContacts();
            foreach (string scene in new[] { "LOC02_Reception", "LOC03_Ward101", "LOC05_ArchiveWing" })
                UpdateRegion(scene, BudgetProjectors);
            AssetDatabase.SaveAssets();
        }

        public static void BakeDressing()
        {
            FinalizeDressing();
            VerifyDressing();
            OptimizeDressing();
            VerifyHospitalInteriorDetails();
            BakeSurfaceLighting();
            VerifyDressing();
        }

        public static void OptimizeDressing()
        {
            UpdateRegion("LOC03_Ward101", BuildPhase3ArchitecturalTrim);
            ApplyPropLODGroupsAllZones(promptSave: false);
            VerifyDressing();
        }

        // Partial rebuild for non-baked items. The original shadows, probes,
        // occlusion, mesh GUIDs and interaction roots stay in the saved scenes.
        public static void BuildDressedWindows()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ctcc-rebuild-library") >= 0)
                HospitalPropLibraryBuilder.RebuildAndVerifyLibrary();
            RefreshDressingContacts();
            VerifyDressing();
            Windows();
        }

        private static string DressingWard(string zone, Vector3 at)
        {
            if (zone == "LOC02") return at.x >= 9.16f ? "P102" : null;
            if (zone == "LOC03") return at.x > 5.62f && at.x < 13.71f && at.z >= 2 && at.z <= 8 ? "P101" : null;
            if (zone != "CAMPUS_WINGS") return null;
            if (at.z > 46.38f && at.z < 51.65f && at.x > 22.3f)
                return $"KC-F{1 + Mathf.FloorToInt(at.y / 4f)}-W{1 + Mathf.FloorToInt((at.x - 22.3f) / 5.62f)}";
            if (at.z < -2.60f) return at.x < 5.4f ? "P201" : at.x < 11.6f ? "P202" : "P203";
            if (at.x < -2) return at.z < 8f ? "P204" : "P206";
            return at.z < 23f ? "P205" : "P207";
        }

        public static void VerifyDressing()
        {
            int n = 0, pairs = 0, effects = 0, wearEffects = 0, totalProjectors = 0;
            var maps = new HashSet<Texture>();
            var density = new Dictionary<string, int>();
            foreach (string scene in new[] { "LOC02_Reception", "LOC03_Ward101", "LOC05_ArchiveWing", "Campus_Interiors" })
            {
                EditorSceneManager.OpenScene(Root + "/Scenes/" + scene + ".unity");
                var region = Object.FindFirstObjectByType<ZoneRegion>();
                var projectors = region.GetComponentsInChildren<DecalProjector>(true);
                totalProjectors += projectors.Length;
                if (region.zoneId != "CAMPUS_WINGS")
                {
                    foreach (var room in projectors.GroupBy(d => ProjectorRoom(region.zoneId, d.transform.position)))
                    {
                        if (room.Count() > MaxRoomProjectors || room.Any(d => d.drawDistance < 18 || d.drawDistance > 25))
                            throw new InvalidOperationException($"Decal budget {room.Key} count={room.Count()}");
                    }
                }
                foreach (var d in projectors)
                {
                    if (d.material && d.material.shader.name == "CTCC/Layered Wear")
                    {
                        wearEffects++;
                        continue;
                    }
                    if (!d.material || d.material.shader.name != "CTCC/Dressing Decal") continue;
                    if (d.material.FindPass("DBufferProjector") < 0 || d.drawDistance < 18 || d.drawDistance > 25 ||
                        !d.transform.IsChildOf(region.realProps.transform))
                        throw new InvalidOperationException("Bad dressing projector " + d.name);
                    effects++;
                    maps.Add(d.material.GetTexture("_Atlas"));
                }
                if (region.zoneId == "LOC03")
                {
                    var mark = projectors.Single(d => d.name == "FourthBedWheelMarks_R");
                    if (!mark.transform.IsChildOf(region.realProps.transform) ||
                        region.reportProps.GetComponentsInChildren<Transform>(true).Any(t => t.name.Contains("FourthBedWheel")))
                        throw new InvalidOperationException("Fourth bed marks must be exclusive to R");
                }
                foreach (var t in region.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("CTCC_REAL_Dressing", StringComparison.Ordinal)) continue;
                    var root = t.parent;
                    if (!root || !root.name.StartsWith("LIB-") || root.GetComponentInChildren<Collider>(true))
                        throw new InvalidOperationException("Invalid kit mount " + t.name);
                    var lod = root.GetComponent<LODGroup>();
                    var bounds = RenderBounds(root.gameObject);
                    var extent = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    if (!lod || lod.fadeMode != LODFadeMode.CrossFade || !lod.animateCrossFading ||
                        (extent < .45f && lod.GetLODs()[0].screenRelativeTransitionHeight < .0359f))
                        throw new InvalidOperationException("Dressing LOD: " + root.name);
                    bool real = root.IsChildOf(region.realProps.transform);
                    if (real == root.IsChildOf(region.reportProps.transform))
                        throw new InvalidOperationException("Missing dressing layer: " + root.name);
                    foreach (var mr in t.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        if (mr.shadowCastingMode != ShadowCastingMode.Off ||
                            (GameObjectUtility.GetStaticEditorFlags(mr.gameObject) & StaticEditorFlags.ContributeGI) != 0)
                            throw new InvalidOperationException("Dressing GI/shadow: " + root.name);
                        foreach (var mat in mr.sharedMaterials)
                        {
                            var map = mat.GetTexture("_BaseMap");
                            if (!map || map.name != "CAMPUS2_Dressing_" + (real ? "R" : "B") ||
                                map.width != 2048 || map.height != 2048)
                                throw new InvalidOperationException("Dressing atlas: " + root.name + " " + mat.name);
                            maps.Add(map);
                        }
                    }
                    string ward = DressingWard(region.zoneId, bounds.center);
                    if (ward != null && extent < .45f)
                    {
                        var key = ward + (real ? "-R" : "-B");
                        density.TryGetValue(key, out int count);
                        density[key] = count + 1;
                    }
                    if (real) pairs++;
                    n++;
                }
            }
            Debug.Log("CTCC_WARD_DENSITY " + string.Join(" ", density.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}")));
            if (density.Count != 42 || density.Values.Min() < 12)
                throw new InvalidOperationException("Expected at least 12 small props in each of 21 wards in B and R.");
            if (n < 480 || pairs < 240 || effects < 12 || maps.Count != 2)
                throw new InvalidOperationException($"Incomplete dressing: {n}/{pairs}/{effects}/{maps.Count}");
            Debug.Log($"CTCC_DRESSING_PASS meshes={n} B={n - pairs} R={pairs} projectors={effects} wearProjectors={wearEffects} totalProjectors={totalProjectors} atlases={maps.Count}");
            EditorSceneManager.OpenScene(BootstrapSceneFile);
        }
    }
}
