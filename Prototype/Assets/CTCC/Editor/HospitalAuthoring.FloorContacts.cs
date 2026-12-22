using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        // Offline, bottom-up rasterization. Never modify scene objects on disk.
        // The .rg pair follows the same R/B swap as the lightmaps, including fallen furniture.
        private const string ContactPath = Root + "/Art/Resources/AnSinhFloorContacts.png";

        public static void BakeFloorContacts()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run from batch mode with saved scenes.");
            var zones = new List<ZoneRegion>();
            foreach (var spec in ZoneSpecs)
            {
                var scene = EditorSceneManager.OpenScene(Root + "/Scenes/" + spec.name + ".unity",
                    zones.Count == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
                zones.Add(scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<ZoneRegion>(true)).Single());
            }
            WriteFloorContacts(zones);
        }

        private static void WriteFloorContacts(List<ZoneRegion> zones)
        {
            var data = new Color32[4096 * 2048];
            foreach (bool report in new[] { true, false })
            {
                // Keep the page layout in sync with FloorContact() in HospitalFinish.hlsl.
                var pages = new[] {
                    new ContactPage(0, 0, 2048, -16, -12, 32, 0),
                    new ContactPage(2048, 0, 1024, -56, -36, 128, 0),
                    new ContactPage(3072, 0, 1024, -56, -36, 128, 4),
                    new ContactPage(2048, 1024, 1024, -56, -36, 128, 8),
                    new ContactPage(3072, 1024, 1024, -56, -36, 128, -3.4f)
                };
                int count = 0;
                var vertices = new List<Vector3>();
                var indices = new List<int>();
                foreach (var zone in zones)
                {
                    zone.ApplyLayerVisuals(report);
                    var skip = new HashSet<Renderer>();
                    foreach (var group in zone.GetComponentsInChildren<LODGroup>())
                        foreach (var lod in group.GetLODs().Skip(1))
                            foreach (var r in lod.renderers) skip.Add(r);
                    foreach (var r in zone.GetComponentsInChildren<MeshRenderer>())
                    {
                        var bounds = r.bounds;
                        // Shell volumes, raised slabs and entire prefab blocks are receivers,
                        // never a solid occluder across the rooms contained inside them.
                        if (Math.Min(bounds.size.x, bounds.size.z) > 2.35f ||
                            !r.enabled || skip.Contains(r) || !r.sharedMaterial || r.sharedMaterial.renderQueue > 2500 ||
                            !r.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh ||
                            !pages.Any(p => p.Intersects(bounds)) || VariableContact(r.transform, zone)) continue;
                        var mesh = filter.sharedMesh;
                        mesh.GetVertices(vertices);
                        var m = r.localToWorldMatrix;
                        for (int i = 0; i < vertices.Count; i++) vertices[i] = m.MultiplyPoint3x4(vertices[i]);
                        for (int s = 0; s < mesh.subMeshCount; s++)
                        {
                            if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                            mesh.GetTriangles(indices, s);
                            foreach (var page in pages)
                                if (page.Intersects(bounds)) page.Draw(vertices, indices);
                        }
                        count++;
                    }
                }
                foreach (var page in pages) page.Resolve(data, report);
                Debug.Log($"CTCC_CONTACT layer={(report ? "B" : "R")} sources={count}");
            }
            var texture = new Texture2D(4096, 2048, TextureFormat.RGB24, false, true);
            texture.SetPixels32(data);
            File.WriteAllBytes(ContactPath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(ContactPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(ContactPath);
            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.streamingMipmaps = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.maxTextureSize = 4096;
            importer.isReadable = false;
            var pc = importer.GetPlatformTextureSettings("Standalone");
            pc.overridden = true;
            pc.maxTextureSize = 4096;
            pc.format = TextureImporterFormat.BC5;
            importer.SetPlatformTextureSettings(pc);
            importer.SaveAndReimport();
            Debug.Log("CTCC_CONTACT_COMPLETE " + ContactPath);
        }

        private static bool VariableContact(Transform t, ZoneRegion zone)
        {
            // Doors, actors and decision-dependent bays must never leave a fixed imprint.
            for (; t && t != zone.transform; t = t.parent)
            {
                if (t.gameObject == zone.pendingBay || t.gameObject == zone.deniedBay ||
                    t.gameObject == zone.refutedBay || t.gameObject == zone.seamBlocker ||
                    t.gameObject == zone.bed4ChartHolder || t.TryGetComponent<Animator>(out _)) return true;
                string name = t.name.ToLowerInvariant();
                if (name.Contains("hinge") || name.Contains("doorleaf") || name.Contains("door-") ||
                    name.Contains("swing") || name.Contains("wheelmark") || name.Contains("track mark") ||
                    name.Contains("actor") || name.Contains("bed4") || name.Contains("bed 4") ||
                    name.Contains("gate leaf") || name.Contains("gate pivot")) return true;
            }
            return false;
        }

        private sealed class ContactPage
        {
            private readonly int u, v, size;
            private readonly float x, z, y, width, scale;
            private readonly float[] heights;

            public ContactPage(int u, int v, int size, float x, float z, float width, float y)
            {
                this.u = u; this.v = v; this.size = size;
                this.x = x; this.z = z; this.width = width; this.y = y;
                scale = size / width;
                heights = new float[size * size];
                Array.Fill(heights, 2f);
            }

            public bool Intersects(Bounds b) => b.max.x > x && b.min.x < x + width &&
                b.max.z > z && b.min.z < z + width && b.min.y < y + 1.18f &&
                b.max.y > y + .032f && b.min.y >= y - .35f;

            private Vector3 Project(Vector3 p) => new((p.x-x)*scale-.5f, (p.z-z)*scale-.5f, p.y-y);

            public void Draw(List<Vector3> verts, List<int> tris)
            {
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = Project(verts[tris[i]]), b = Project(verts[tris[i+1]]), c = Project(verts[tris[i+2]]);
                    if (a.z > 1.18f && b.z > 1.18f && c.z > 1.18f) continue;
                    Vector3 lo = Vector3.Min(a, Vector3.Min(b, c)), hi = Vector3.Max(a, Vector3.Max(b, c));
                    int left = Math.Max(0, Mathf.CeilToInt(lo.x)), right = Math.Min(size-1, Mathf.FloorToInt(hi.x));
                    int bottom = Math.Max(0, Mathf.CeilToInt(lo.y)), top = Math.Min(size-1, Mathf.FloorToInt(hi.y));
                    if (left > right || bottom > top) continue;
                    b -= a; c -= a;
                    float area = b.x*c.y - c.x*b.y;
                    if (Math.Abs(area) < 1e-6f) continue;
                    float inv = 1f/area;
                    for (int j = bottom; j <= top; j++)
                    for (int k = left; k <= right; k++)
                    {
                        float s = ((k-a.x)*c.y - (j-a.y)*c.x)*inv;
                        float t = ((j-a.y)*b.x - (k-a.x)*b.y)*inv;
                        if (s < 0 || t < 0 || s+t > 1) continue;
                        int index = j*size + k;
                        heights[index] = Math.Min(heights[index], Math.Max(0, a.z + b.z*s + c.z*t));
                    }
                }
            }

            // Three penumbra widths. The mattress cannot make the sharp shadow of a wheel.
            public void Resolve(Color32[] pixels, bool report)
            {
                var sum = new float[heights.Length];
                var field = new float[heights.Length];
                var tmp = new float[heights.Length];
                foreach (var (height, spread, weight) in new[] {
                    (.13f,.022f,.48f), (.48f,.085f,.32f), (1.18f,.245f,.46f) })
                {
                    for (int i = 0; i < field.Length; i++) field[i] = Math.Max(0, 1 - heights[i]/height);
                    int r = Mathf.RoundToInt(spread * scale);
                    if (r != 0)
                        for (int pass = 0; pass < 2; pass++)
                        {
                            BlurTranspose(field, tmp, r);
                            BlurTranspose(tmp, field, r);
                        }
                    for (int i = 0; i < sum.Length; i++) sum[i] += field[i] * weight;
                }
                int occupied = 0;
                for (int j = 0; j < size; j++)
                for (int k = 0; k < size; k++)
                {
                    int index = (j+v)*4096 + k+u;
                    byte shade = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(sum[j*size+k]));
                    if (shade > 18) occupied++;
                    if (report) pixels[index].g = shade;
                    else pixels[index].r = shade;
                }
                Debug.Log($"CTCC_CONTACT_PAGE B={report} y={y} size={size} occupied={occupied}");
                if (occupied < 32 || occupied > size*size*.85f)
                    throw new InvalidOperationException("Missing or saturated floor contact page");
            }

            private void BlurTranspose(float[] input, float[] output, int radius)
            {
                float gain = 1f / (radius * 2 + 1);
                for (int j = 0; j < size; j++)
                {
                    int row = j*size;
                    float sum = 0;
                    for (int i = -radius; i < size; i++)
                    {
                        if (i+radius < size) sum += input[row+i+radius];
                        if (i > radius) sum -= input[row+i-radius-1];
                        if (i >= 0) output[i*size+j] = sum*gain;
                    }
                }
            }
        }
    }
}
