using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private readonly Dictionary<string, Mesh> closeupMeshes = new();
        private const string CloseupMeshPrefix = "Hospital detail · ";

        [MenuItem("Ca Trực Cuối Cùng/Cập nhật lưới chi tiết nội thất")]
        public static void UpdateCloseupGeometry()
        {
            int count = 0;
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(GeometryFile))
            {
                if (!(asset is Mesh mesh) || !mesh.name.StartsWith(CloseupMeshPrefix, StringComparison.Ordinal)) continue;
                string name = mesh.name;
                var updated = name.Substring(CloseupMeshPrefix.Length) switch
                {
                    "Wall control" => WallControl(false),
                    "Conduit control" => WallControl(true),
                    "Slotted drain" => DrainMesh(),
                    "Ward textiles open" => WardTextiles(true),
                    "Ward textiles folded" => WardTextiles(false),
                    "Stretcher linen 0" => StretcherLinen(0),
                    "Stretcher linen 1" => StretcherLinen(1),
                    _ => throw new InvalidOperationException("Unknown hospital detail mesh: " + name)
                };
                updated.name = name;
                EditorUtility.CopySerialized(updated, mesh);
                EditorUtility.SetDirty(mesh);
                UnityEngine.Object.DestroyImmediate(updated);
                count++;
            }
            if (count == 0) throw new InvalidOperationException("Generate the hospital scenes before refreshing close-up meshes.");
            AssetDatabase.SaveAssets();
            Debug.Log($"CTCC_CLOSEUP_GEOMETRY PASS meshes={count}");
        }

        private void PrepareCloseupMaterials()
        {
            Lit("CloseupIvoryB", .83f, .78f, .66f, maps: "Ceramic", tint: true, bump: .19f);
            Lit("CloseupIvoryR", .60f, .52f, .38f, maps: "Ceramic", tint: true, bump: .32f);
            Lit("CloseupGalvanized", .69f, .72f, .70f, maps: "Steel", tint: true, bump: .33f);
            Lit("CloseupOxidized", .48f, .40f, .32f, maps: "PaintedMetalR", tint: true, bump: .48f);
            Lit("CloseupRecess", .050f, .039f, .031f, smooth: .13f);
            Lit("CloseupHem", .72f, .79f, .76f, maps: "Cotton", tint: true, twoSided: true, bump: .30f);
            Lit("CloseupCoverGreen", .51f, .68f, .60f, maps: "Cotton", tint: true, twoSided: true, bump: .54f);
            Lit("CloseupCoverBlue", .49f, .65f, .73f, maps: "Cotton", tint: true, twoSided: true, bump: .54f);
            Lit("CloseupDrawSheet", .89f, .86f, .75f, maps: "Cotton", tint: true, twoSided: true, bump: .48f);
        }

        private void DressHospitalCloseups()
        {
            const string ward = "LOC02";
            const string hall = "LOC03";
            const string er = "LOC04";
            const string upper = "LOC05";
            const string lower = "LOC09";
            const string campus = "CAMPUS_WINGS";

            // Each assembly starts at the wall face rather than the centre of the partition.
            MountWallControl(ward, "P.102 · Công tắc khu rửa tay", new Vector3(10.83f, 1.35f, 1.468f), 180f);
            MountWallControl(er, "Cấp cứu · Hộp điện phụ", new Vector3(8.90f, 1.38f, 20.48f), -90f);
            MountWallControl(upper, "Kho hồ sơ · Công tắc nổi", new Vector3(-.76f, 9.29f, 29.582f), 0f);
            MountWallControl(lower, "B1 · Hộp đèn khu kỹ thuật", new Vector3(10.419f, BasementLevel + 1.34f, 40.28f), -90f, conduit: true);
            MountWallControl(campus, "K-B · Công tắc xét nghiệm", new Vector3(-31.31f, 1.63f, 20.082f), 0f);
            MountWallControl(campus, "K-D · Hộp điện tiểu phẫu", new Vector3(31.23f, 1.54f, 27.482f), 0f, conduit: true);
            MountWallControl(campus, "K-E · Công tắc hành lang", new Vector3(-34.418f, 1.62f, 50.86f), 90f);
            MountWallControl(campus, "K-F · Hộp nổi khu giặt", new Vector3(-7.118f, 1.47f, 66.34f), 90f, conduit: true);

            PlaceWear(hall, "Vết xe sát chân tường HALL", "Interior_SkirtingScars", new Vector3(5.493f, .17f, 9.05f), Vector3.left, 1.55f, .23f, .76f);
            PlaceWear(ward, "Vết xoay bánh tại cửa P.102", "Interior_CasterTurn", new Vector3(9.92f, .006f, -1.90f), Vector3.up, 1.22f, 1.89f, .80f, 86f, workingOpacity: .28f);
            PlaceWear(er, "Vệt bánh băng ca qua cửa", "Interior_CasterTurn", new Vector3(5.17f, .006f, 17.03f), Vector3.up, 1.77f, 2.11f, .73f, -14f, workingOpacity: .31f);
            PlaceWear(upper, "Dấu đẩy xe tại tầng hai", "Interior_CasterTurn", new Vector3(1.85f, 4.006f, 33.32f), Vector3.up, 1.48f, 1.65f, .58f, 33f);
            PlaceWear(campus, "K-D · Vết xe cấp cứu", "Interior_CasterTurn", new Vector3(29.8f, .206f, 19.7f), Vector3.up, 1.74f, 2.31f, .70f, 14f, workingOpacity: .25f);
            PlaceWear(campus, "K-B · Trầy men góc hành lang", "Interior_SkirtingScars", new Vector3(-31.519f, .53f, 10.55f), Vector3.right, 1.19f, .25f, .76f);
            PlaceWear("LOC01", "Sân · Cặn khoáng dưới ống mưa", "Interior_DrainDeposit", new Vector3(6.43f, .009f, -10.87f), Vector3.up, .86f, 1.46f, .84f, -16f);

            AddEquipmentDrain(lower, "B1 · Phễu sàn khu đại thể", new Vector3(2.91f, BasementLevel + .003f, 40.14f));
            AddEquipmentDrain(campus, "K-F · Rãnh thu máy giặt", new Vector3(-4.10f, .173f, 67.40f));

            var erReport = zones[er].report;
            var wingReport = zones[campus].report;
            AddStretcherLinen(erReport, new Vector3(7.20f, 0f, 18.95f), 14f, 0);
            AddStretcherLinen(wingReport, new Vector3(26.40f, .20f, 17.80f), 0f, 1);
            AddStretcherLinen(wingReport, new Vector3(32.80f, .20f, 17.80f), 0f, 0);
        }

        private void PlaceWear(string zone, string label, string map, Vector3 at, Vector3 normal,
            float width, float height, float opacity, float angle = 0f, float workingOpacity = 0f)
        {
            var slot = zones[zone];
            Decal(label + " (R)", map, at, normal, width, height, .05f, slot.real, opacity, angle, drawDistance: 13f);
            if (workingOpacity > 0f)
                Decal(label + " (B)", map, at, normal, width, height, .05f, slot.report, workingOpacity, angle, drawDistance: 13f);
        }

        private void MountWallControl(string zone, string label, Vector3 at, float yaw, bool conduit = false)
        {
            MountCloseupMesh(zones[zone].permanent, label, at, yaw, conduit ? "Conduit control" : "Wall control",
                () => WallControl(conduit), new[] { "CloseupIvoryR", "CloseupOxidized", "CloseupRecess" },
                new[] { "CloseupIvoryB", "CloseupGalvanized", "CloseupRecess" });
            Vector3 face = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            PlaceWear(zone, label + " · Dấu ngón tay", "Interior_HandPolish", at - Vector3.up * .036f,
                face, .31f, .33f, .76f, workingOpacity: .48f);
            if (conduit)
                PlaceWear(zone, label + " · Đọng nước dưới hộp", "Interior_ConduitRunoff", at - Vector3.up * .30f,
                    face, .36f, .68f, .78f);
        }

        private void AddEquipmentDrain(string zone, string label, Vector3 at)
        {
            AddSlottedDrain(zones[zone].permanent, label, at);
            PlaceWear(zone, label + " · Cặn mép", "Interior_DrainDeposit", at, Vector3.up, .66f, .80f, .78f, -18f, workingOpacity: .26f);
        }

        private void AddSlottedDrain(Transform parent, string label, Vector3 at)
        {
            MountCloseupMesh(parent, label, at, 0f, "Slotted drain",
                DrainMesh, new[] { "CloseupOxidized", "CloseupRecess" }, new[] { "CloseupGalvanized", "CloseupRecess" });
        }

        private void AddWardTextiles(Transform parent, Vector3 at, float yaw, bool tucked)
        {
            MountCloseupMesh(parent, tucked ? "Ga, gối và chăn vén" : "Ga, gối và chăn gấp chân giường", at, yaw,
                tucked ? "Ward textiles open" : "Ward textiles folded", () => WardTextiles(tucked),
                new[] { "CloseupDrawSheet", tucked ? "CloseupCoverGreen" : "CloseupCoverBlue", "CloseupHem" },
                shadows: true);
        }

        private void AddStretcherLinen(Transform parent, Vector3 at, float yaw, int arrangement)
        {
            MountCloseupMesh(parent, "Ga cáng đã soạn", at, yaw, "Stretcher linen " + arrangement,
                () => StretcherLinen(arrangement), new[] { "CloseupDrawSheet", "CloseupHem" }, shadows: true);
        }

        private void MountCloseupMesh(Transform parent, string label, Vector3 at, float yaw, string meshKey,
            Func<Mesh> create, string[] surface, string[] reportedSurface = null, bool shadows = false)
        {
            if (!closeupMeshes.TryGetValue(meshKey, out var mesh))
            {
                mesh = create();
                mesh.name = CloseupMeshPrefix + meshKey;
                StoreMesh(mesh);
                closeupMeshes.Add(meshKey, mesh);
            }
            var root = Group(label, parent, at);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            var real = Array.ConvertAll(surface, Mat);
            renderer.sharedMaterials = real;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (reportedSurface != null)
                AddFinish(new LayerFinish { renderer = renderer, realMaterials = real, reportMaterials = Array.ConvertAll(reportedSurface, Mat) });
        }

        private static Mesh WallControl(bool conduit)
        {
            var mesh = new FinishMesh(3);
            float width = conduit ? .152f : .115f;
            float depth = conduit ? .052f : .028f;
            mesh.Plate(0, new Vector3(0, 0, depth * .5f), width, .136f, depth, .011f);
            mesh.Plate(0, new Vector3(0, 0, depth + .004f), width - .014f, .122f, .015f, .009f);
            mesh.Plate(2, new Vector3(0, -.002f, depth + .010f), .044f, .065f, .005f, .006f);
            mesh.Plate(0, new Vector3(0, -.004f, depth + .015f), .036f, .055f, .014f, .005f,
                Quaternion.Euler(9f, 0f, 0f));
            foreach (float screwY in new[] { -.046f, .047f })
            {
                mesh.Pin(1, new Vector3(0, screwY, depth + .012f), Vector3.forward, .0047f, .0018f);
                mesh.Plate(2, new Vector3(0, screwY, depth + .0142f), .006f, .0014f, .0007f, .0004f,
                    Quaternion.Euler(0, 0, screwY < 0f ? -21f : 19f));
            }
            float pipeZ = conduit ? .029f : .013f;
            float pipeR = conduit ? .011f : .007f;
            float rise = conduit ? 1.24f : .73f;
            // The social spaces use a shallower painted conduit. Service rooms use a mechanical gland and a sweep bend.
            mesh.Pin(1, new Vector3(0, .065f, pipeZ), Vector3.up, pipeR * 1.48f, .026f);
            mesh.Pin(conduit ? 1 : 0, new Vector3(0, .084f, pipeZ), Vector3.up, pipeR, rise - .084f);
            foreach (float clampY in new[] { .25f, rise - .16f })
            {
                mesh.Plate(1, new Vector3(0, clampY, pipeZ * .72f), pipeR * 4.7f, .024f, pipeR, .005f);
                mesh.Pin(1, new Vector3(0, clampY - .008f, pipeZ), Vector3.up, pipeR * 1.23f, .016f);
                mesh.Pin(1, new Vector3(-pipeR * 1.7f, clampY, pipeZ + .002f), Vector3.forward, .0031f, .002f);
                mesh.Pin(1, new Vector3(pipeR * 1.7f, clampY, pipeZ + .002f), Vector3.forward, .0031f, .002f);
            }
            if (conduit)
            {
                const float bend = .055f;
                Vector3 last = new Vector3(0f, rise, pipeZ);
                for (int i = 1; i <= 5; i++)
                {
                    float angle = i * Mathf.PI / 10f;
                    var next = new Vector3(bend * (1f - Mathf.Cos(angle)), rise + bend * Mathf.Sin(angle), pipeZ);
                    Vector3 run = next - last;
                    mesh.Pin(1, last, run.normalized, pipeR, run.magnitude + .0025f);
                    last = next;
                }
                mesh.Pin(1, last, Vector3.right, pipeR, .285f);
                mesh.Plate(1, last + Vector3.right * .29f, .026f, .054f, .042f, .007f);
            }
            else
                mesh.Plate(0, new Vector3(0f, rise + .016f, .012f), .048f, .052f, .023f, .007f);
            return mesh.Build();
        }

        private static Mesh DrainMesh()
        {
            var mesh = new FinishMesh(2);
            var ceilingFace = Quaternion.Euler(-90f, 0f, 0f);
            mesh.Plate(1, new Vector3(0, .002f, 0), .124f, .124f, .0035f, .006f, ceilingFace);
            foreach (float side in new[] { -.065f, .065f })
            {
                mesh.Plate(0, new Vector3(side, .005f, 0), .013f, .143f, .0075f, .0035f, ceilingFace);
                mesh.Plate(0, new Vector3(0, .005f, side), .117f, .013f, .0075f, .0035f, ceilingFace);
                mesh.Pin(1, new Vector3(side, .009f, .054f), Vector3.up, .0023f, .0008f);
            }
            for (int i = -4; i <= 4; i++)
                mesh.Plate(0, new Vector3(i * .0117f, .0055f, 0), .0053f, .112f, .0065f, .0018f, ceilingFace);
            return mesh.Build();
        }

        private static Mesh WardTextiles(bool tucked)
        {
            var mesh = new FinishMesh(3);
            mesh.Cloth(0, 24, 36, (u, v) =>
            {
                float x = (u - .50f) * .818f;
                float z = (v - .50f) * 1.86f;
                float edge = Mathf.Pow(Mathf.Max(Mathf.Abs(u - .5f) * 2f, Mathf.Abs(v - .5f) * 2f), 14f);
                float wrinkle = .005f * Mathf.Sin(u * 25f + v * 10f) * Mathf.Pow(Mathf.Abs(u - .5f) * 2f, 4f);
                return new Vector3(x, .706f - edge * .041f + wrinkle, z);
            });
            mesh.Cloth(0, 25, 17, (u, v) =>
            {
                float x = (u - .5f) * .54f + (tucked ? -.039f : .036f);
                float z = .655f + (v - .5f) * .355f + (u - .5f) * .039f;
                float cushion = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
                float stuffing = Mathf.Pow(Mathf.Max(0f, cushion), .52f);
                float dent = .021f * Mathf.Exp(-Mathf.Pow((u - .56f) * 6f, 2f) - Mathf.Pow((v - .56f) * 5f, 2f));
                return new Vector3(x, .713f + stuffing * .090f - dent + .0035f * Mathf.Sin(u * 38f + v * 11f), z);
            });

            Vector3 Cover(float u, float v)
            {
                float x = (u - .50f) * (tucked ? .907f : .762f) + (tucked ? -.024f : .034f);
                float z = -0.842f + v * (tucked ? 1.16f : .46f);
                z += .043f * Mathf.Sin(u * Mathf.PI) * v - (tucked ? .17f : .025f) * v * Mathf.Pow(u, 4f);
                float down = Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - .364f) * 17f), 1.65f);
                float fold = .010f * Mathf.Sin(u * 26f + v * 5f) + .006f * Mathf.Sin(u * 49f - v * 11f);
                float tuck = .014f * Mathf.Exp(-Mathf.Pow((v - .90f) * 9f, 2f));
                return new Vector3(x, (tucked ? .735f : .762f) - down * .21f + fold + tuck, z);
            }

            mesh.Cloth(1, 36, 38, Cover);
            mesh.Hem(2, Cover);
            if (!tucked)
                mesh.Cloth(1, 28, 12, (u, v) => Cover(u, v * .94f + .022f) - new Vector3(0, .027f, .017f));
            return mesh.Build();
        }

        private static Mesh StretcherLinen(int arrangement)
        {
            var mesh = new FinishMesh(2);
            Vector3 Sheet(float u, float v)
            {
                float x = (u - .5f) * .733f + .009f * Mathf.Sin(v * 4.8f + arrangement);
                float z = -.405f + v * .874f + .029f * Mathf.Sin(u * Mathf.PI + arrangement);
                float side = Mathf.Pow(Mathf.Clamp01((Mathf.Abs(x) - .317f) * 28f), 1.72f);
                float ruck = Mathf.Exp(-Mathf.Pow((v - .32f - arrangement * .16f) * 6.8f, 2f));
                float crease = .014f * ruck * Mathf.Sin(v * 42f + u * 12f) + .006f * Mathf.Sin(u * 30f + v * 13f);
                return new Vector3(x, .874f - side * .074f + crease, z);
            }

            mesh.Cloth(0, 29, 41, Sheet);
            mesh.Hem(1, Sheet);
            return mesh.Build();
        }

        private sealed class FinishMesh
        {
            private readonly List<Vector3> vertices = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int>[] triangles;

            public FinishMesh(int slots)
            {
                triangles = new List<int>[slots];
                for (int i = 0; i < slots; i++) triangles[i] = new List<int>();
            }

            public void Plate(int slot, Vector3 center, float width, float height, float depth, float round,
                Quaternion? rotation = null)
            {
                const int steps = 4;
                const int sides = steps * 4;
                float bevel = Mathf.Min(depth * .37f, round * .52f);
                var pose = rotation ?? Quaternion.identity;
                int first = vertices.Count;
                for (int ring = 0; ring < 4; ring++)
                {
                    float inset = ring is 0 or 3 ? bevel : 0f;
                    float z = ring switch { 0 => -depth * .5f, 1 => -depth * .5f + bevel, 2 => depth * .5f - bevel, _ => depth * .5f };
                    for (int corner = 0; corner < 4; corner++)
                    {
                        float signX = corner is 0 or 3 ? 1f : -1f;
                        float signY = corner < 2 ? 1f : -1f;
                        for (int step = 0; step < steps; step++)
                        {
                            float a = (corner + step / (steps - 1f)) * Mathf.PI * .5f;
                            float x = signX * (width * .5f - round) + (round - inset) * Mathf.Cos(a);
                            float y = signY * (height * .5f - round) + (round - inset) * Mathf.Sin(a);
                            Add(center + pose * new Vector3(x, y, z), new Vector2(x / .20f, y / .20f));
                        }
                    }
                }
                var face = triangles[slot];
                for (int ring = 0; ring < 3; ring++)
                    for (int side = 0; side < sides; side++)
                    {
                        int a = first + ring * sides + side;
                        int b = first + ring * sides + (side + 1) % sides;
                        Quad(face, a, b, b + sides, a + sides);
                    }
                int top = vertices.Count;
                Add(center + pose * (Vector3.forward * (depth * .5f)), Vector2.zero);
                for (int i = 0; i < sides; i++)
                    Tri(face, top, first + 3 * sides + i, first + 3 * sides + (i + 1) % sides);
            }

            public void Pin(int slot, Vector3 start, Vector3 axis, float radius, float length)
            {
                const int sides = 12;
                int first = vertices.Count;
                Quaternion pose = Quaternion.FromToRotation(Vector3.forward, axis);
                float bevel = Mathf.Min(radius * .22f, length * .24f);
                for (int ring = 0; ring < 4; ring++)
                {
                    float r = ring is 0 or 3 ? radius - bevel : radius;
                    float z = ring switch { 0 => 0f, 1 => bevel, 2 => length - bevel, _ => length };
                    for (int side = 0; side < sides; side++)
                    {
                        float angle = side * Mathf.PI * 2f / sides;
                        Add(start + pose * new Vector3(r * Mathf.Cos(angle), r * Mathf.Sin(angle), z),
                            new Vector2(side / (float)sides, z * 4f));
                    }
                }
                var face = triangles[slot];
                for (int ring = 0; ring < 3; ring++)
                    for (int side = 0; side < sides; side++)
                    {
                        int a = first + ring * sides + side;
                        int b = first + ring * sides + (side + 1) % sides;
                        Quad(face, a, b, b + sides, a + sides);
                    }
                int cap = vertices.Count;
                Add(start + axis * length, new Vector2(.5f, .5f));
                for (int side = 0; side < sides; side++)
                    Tri(face, cap, first + 3 * sides + side, first + 3 * sides + (side + 1) % sides);
            }

            public void Cloth(int slot, int across, int along, Func<float, float, Vector3> drape)
            {
                int first = vertices.Count;
                for (int row = 0; row <= along; row++)
                {
                    for (int column = 0; column <= across; column++)
                    {
                        Vector3 point = drape(column / (float)across, row / (float)along);
                        Add(point, new Vector2(point.x, point.z) * 3.8f);
                        if (row >= along || column >= across) continue;
                        int a = first + row * (across + 1) + column;
                        int next = a + across + 1;
                        Quad(triangles[slot], a, next, next + 1, a + 1);
                    }
                }
            }

            public void Hem(int slot, Func<float, float, Vector3> drape)
            {
                // A folded, double-row hem remains visible at a grazing angle.
                Cloth(slot, 3, 42, (u, v) => drape(.013f + u * .011f, v) + Vector3.up * .0024f);
                Cloth(slot, 3, 42, (u, v) => drape(.976f + u * .011f, v) + Vector3.up * .0024f);
                Cloth(slot, 40, 3, (u, v) => drape(u, .021f + v * .010f) + Vector3.up * .0024f);
                Cloth(slot, 40, 3, (u, v) => drape(u, .963f + v * .013f) + Vector3.up * .0024f);
            }

            public Mesh Build()
            {
                var mesh = new Mesh();
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.subMeshCount = triangles.Length;
                for (int slot = 0; slot < triangles.Length; slot++) mesh.SetTriangles(triangles[slot], slot, false);
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                return mesh;
            }

            private void Add(Vector3 position, Vector2 coord)
            {
                if (!float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z))
                    throw new InvalidOperationException("Non-finite hospital detail vertex.");
                vertices.Add(position);
                uv.Add(coord);
            }

            private static void Quad(List<int> indices, int a, int b, int c, int d)
            {
                Tri(indices, a, b, c);
                Tri(indices, a, c, d);
            }

            private static void Tri(List<int> indices, int a, int b, int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }
        }
    }
}
