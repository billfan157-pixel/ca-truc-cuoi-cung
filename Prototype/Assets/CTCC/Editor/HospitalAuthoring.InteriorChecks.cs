using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        [MenuItem("Ca Trực Cuối Cùng/Kiểm tra kích thước nội thất")]
        public static void VerifyHospitalInteriorDetails()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene(BootstrapSceneFile);
                foreach (var spec in ZoneSpecs)
                    EditorSceneManager.OpenScene(Root + "/Scenes/" + spec.name + ".unity", OpenSceneMode.Additive);
                CheckMountedInteriorDetails();
            }
            finally
            {
                if (previous.Length > 0 && previous.All(scene => !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previous);
                else
                    EditorSceneManager.OpenScene(BootstrapSceneFile);
            }
        }

        private static void CheckMountedInteriorDetails()
        {
            var regions = Object.FindObjectsByType<ZoneRegion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var props = new HashSet<Mesh>();
            var fixtures = new List<BoxCollider>();
            var issues = new List<string>();
            int reportProps = 0;
            int commonProps = 0;
            foreach (var region in regions.Where(region => HasInteriorDetails(region.zoneId)))
            {
                var root = region.transform.Find("Physical continuity").Find(InteriorDetailsGroup);
                var report = region.reportProps.transform.Find(InteriorDetailsGroup);
                fixtures.AddRange(root.GetComponentsInChildren<BoxCollider>(true));
                commonProps += root.childCount;
                reportProps += report.childCount;
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    int slots = renderer.sharedMaterials.Length;
                    bool Complete(Material[] layer) => layer != null && layer.Length == slots && layer.All(m => m != null);
                    if (region.finishes.Count(f => f.renderer == renderer &&
                            ((slots == 1 && f.real != null && f.report != null) ||
                             (Complete(f.realMaterials) && Complete(f.reportMaterials)))) != 1)
                        issues.Add("R/B material binding: " + renderer.transform.parent.name);
                }
                foreach (var group in new[] { root, report })
                foreach (var filter in group.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    if (filter.sharedMesh == null || !renderer || filter.sharedMesh.subMeshCount is < 1 or > 3 ||
                        filter.sharedMesh.subMeshCount != renderer.sharedMaterials.Length ||
                        renderer.sharedMaterials.Any(m => !m))
                        issues.Add("Missing mesh or invalid 1–3 slot binding: " + filter.name);
                    else
                        props.Add(filter.sharedMesh);
                }
            }

            var ward = Named(regions.Single(region => region.zoneId == "LOC02").transform, Ward102Id + " · Nội trú");
            foreach (bool useReport in new[] { false, true })
            {
                string layer = useReport ? "B" : "R";
                foreach (var region in regions)
                {
                    region.realProps.SetActive(!useReport);
                    region.reportProps.SetActive(useReport);
                }
                Physics.SyncTransforms();
                int beds = ward.GetComponentsInChildren<BoxCollider>().Count(collider => collider.name == "P102 bed collider");
                if (beds != Ward102BedCount) issues.Add(layer + " P.102 expected six beds, got " + beds);
                CheckClearance(layer, "P102 lối tới giữa buồng, 1.20 m", new Vector3(10.87f, .73f, Ward102DoorZ),
                    new Vector3(3.11f, .49f, .60f));
                CheckClearance(layer, "P102 lối giữa hai dãy, 2.80 m", new Vector3(13.55f, .73f, -3.04f),
                    new Vector3(1.40f, .49f, 4.45f));
                int supported = 0;
                for (int i = 0; i < 18; i++)
                {
                    var start = new Vector3(Ward102DoorX - .20f + i * .02f, .15f, Ward102DoorZ);
                    if (Physics.Raycast(start, Vector3.down, .18f, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                        supported++;
                }
                if (supported != 18) issues.Add($"{layer} unsupported P.102 threshold samples {18 - supported}/18");
                Debug.Log($"CTCC_INTERIOR_ROUTE {layer} P102 beds={beds} thresholdSupport={supported}/18");

                foreach (var hit in fixtures)
                {
                    if (hit.gameObject.layer != HospitalScene.SolidLayer)
                        issues.Add("Fixture missing SolidLayer: " + hit.name);
                    var intersecting = Physics.OverlapBox(hit.transform.TransformPoint(hit.center), hit.size * .5f,
                        hit.transform.rotation, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                    foreach (var other in intersecting)
                    {
                        if (other == hit) continue;
                        if (Physics.ComputePenetration(hit, hit.transform.position, hit.transform.rotation,
                                other, other.transform.position, other.transform.rotation, out _, out float depth)
                            && depth > .025f)
                            issues.Add($"{layer} {hit.name} intersects {other.name} by {depth:F3} m");
                    }
                }
            }

            foreach (string issue in issues) Debug.LogError("CTCC_INTERIOR_CHECK " + issue);
            if (issues.Count > 0)
                throw new InvalidOperationException($"Interior check failed with {issues.Count} issues.");
            Debug.Log($"CTCC_INTERIOR_CHECK PASS assets={props.Count} fixed={commonProps} B={reportProps} solidColliders={fixtures.Count}");

            void CheckClearance(string layer, string label, Vector3 center, Vector3 halfExtents)
            {
                var hits = Physics.OverlapBox(center, halfExtents, Quaternion.identity,
                    HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                if (hits.Length == 0)
                    Debug.Log($"CTCC_INTERIOR_ROUTE {layer} PASS {label}");
                else
                    issues.Add($"{layer} {label} blocked by {string.Join(", ", hits.Select(hit => hit.name))}");
            }
        }
    }
}
