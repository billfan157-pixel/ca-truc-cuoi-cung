using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private const string InteriorDetailsGroup = "Nội thất · Thiết bị và vật dụng";

        [MenuItem("Ca Trực Cuối Cùng/Cập nhật nội thất bệnh viện")]
        public static void UpdateHospitalInteriorDetails()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            foreach (var spec in ZoneSpecs.Where(spec => HasInteriorDetails(spec.id)))
                UpdateRegion(spec.name, BuildInteriorDetails);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
        }

        private static bool HasInteriorDetails(string zone) =>
            zone is "LOC02" or "LOC03" or "LOC04" or "LOC05" or "CAMPUS_WINGS";

        private static void BuildInteriorDetails(ZoneRegion region)
        {
            if (!HasInteriorDetails(region.zoneId)) return;
            var permanentRoot = region.transform.Find("Physical continuity");
            var solid = ReplaceInteriorGroup(region, permanentRoot);
            var working = ReplaceInteriorGroup(region, region.reportProps.transform);
            var closed = region.realProps.transform.Find(InteriorDetailsGroup);
            if (closed != null) Object.DestroyImmediate(closed.gameObject);

            void Mount(Transform parent, string asset, string label, Vector3 at, float frontYaw = 0f,
                Vector3 collisionSize = default, Vector3 collisionAt = default)
            {
                var rack = Group(label, parent, at);
                rack.localRotation = Quaternion.Euler(0f, frontYaw, 0f);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_INTERIOR_" + asset + ".fbx");
                if (model == null) throw new InvalidOperationException("Missing interior FBX: " + asset);
                var item = (GameObject)PrefabUtility.InstantiatePrefab(model, rack);
                var surfaces = item.GetComponentsInChildren<MeshRenderer>(true);
                if (surfaces.Length == 0 || surfaces.Length > 4)
                    throw new InvalidOperationException("Interior FBX must have 1..4 renderers: " + asset);

                var inUse = InteriorFinish(asset, "B");
                var aged = InteriorFinish(asset, "R");
                bool paired = parent == solid;
                for (int rIdx = 0; rIdx < surfaces.Length; rIdx++)
                {
                    var surface = surfaces[rIdx];
                    int slotCount = Mathf.Max(1, surface.sharedMaterials.Length);
                    if (slotCount > 3)
                        throw new InvalidOperationException("Interior FBX renderer exceeds 3-material Hero cap: " + asset);

                    if (slotCount == 1 && rIdx == 0)
                    {
                        surface.sharedMaterial = paired ? aged : inUse;
                        if (paired) region.finishes.Add(new LayerFinish { renderer = surface, real = aged, report = inUse });
                    }
                    else
                    {
                        var origMats = surface.sharedMaterials;
                        var realArr = new Material[slotCount];
                        var repArr = new Material[slotCount];
                        for (int s = 0; s < slotCount; s++)
                        {
                            string slotName = origMats[s] != null ? origMats[s].name : string.Empty;
                            ResolveHeroInteriorSlot(slotName, aged, inUse, out realArr[s], out repArr[s]);
                        }
                        surface.sharedMaterials = paired ? realArr : repArr;
                        if (paired) region.finishes.Add(new LayerFinish { renderer = surface, realMaterials = realArr, reportMaterials = repArr });
                    }
                    surface.lightProbeUsage = LightProbeUsage.BlendProbes;
                    surface.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                    surface.shadowCastingMode = collisionSize == Vector3.zero ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(surface);
                }
                if (collisionSize != Vector3.zero)
                {
                    rack.gameObject.layer = HospitalScene.SolidLayer;
                    var hit = rack.gameObject.AddComponent<BoxCollider>();
                    hit.size = collisionSize;
                    hit.center = collisionAt;
                }
            }

            void Wash(string room, Vector3 at, float yaw)
            {
                Mount(solid, "WashSink", room + " · Bồn rửa tay", at, yaw,
                    new Vector3(.62f, .20f, .36f), new Vector3(0f, .819f, .246f));
                var side = Quaternion.Euler(0f, yaw, 0f) * new Vector3(-.39f, .973f, .03f);
                Mount(working, "SoapAndTowel", room + " · Xà phòng và khăn", at + side, yaw);
            }

            void Bin(string room, Vector3 at, float yaw) =>
                Mount(solid, "PedalBin", room + " · Thùng đạp chân", at, yaw,
                    new Vector3(.31f, .45f, .30f), new Vector3(0f, .227f, 0f));

            void Drinking(string room, Vector3 at, float yaw)
            {
                Mount(solid, "WaterStation", room + " · Bình nước và khay hứng", at, yaw,
                    new Vector3(.56f, 1.21f, .43f), new Vector3(0f, .604f, .220f));
            }

            void Prep(string room, Vector3 at, float yaw)
            {
                Mount(solid, "PrepCabinet", room + " · Tủ soạn khay", at, yaw,
                    new Vector3(1.16f, .88f, .51f), new Vector3(0f, .441f, .27f));
                var workingTop = Quaternion.Euler(0f, yaw, 0f) * new Vector3(.08f, .888f, .30f);
                Mount(working, "ClinicalSupplies", room + " · Khay băng gói và hộp inox", at + workingTop, yaw - 8f);
            }

            void Stock(string room, Vector3 at, float yaw)
            {
                Mount(solid, "StockShelf", room + " · Kệ kho", at, yaw,
                    new Vector3(.93f, 1.72f, .42f), new Vector3(0f, .86f, .21f));
                Mount(working, "StockCartons", room + " · Kiện vật tư", at, yaw);
            }

            void DressToilet(Transform wc)
            {
                var placeholder = wc.Find("Tay vịn vệ sinh");
                if (placeholder == null)
                    throw new InvalidOperationException("Missing WC mounting location: " + wc.name);
                placeholder.gameObject.SetActive(false);
                var wall = placeholder.localPosition + Vector3.right * .078f;
                var tissue = wc.TransformPoint(wall + new Vector3(0f, .242f, -.27f));
                float yaw = wc.eulerAngles.y - 90f;
                Mount(solid, "GrabRail", wc.name + " · Tay vịn inox", wc.TransformPoint(wall), yaw);
                Mount(solid, "ToiletFittings", wc.name + " · Giá cuộn giấy", tissue, yaw);
                Mount(working, "ToiletPaper", wc.name + " · Cuộn giấy đang dùng", tissue, yaw);
            }

            switch (region.zoneId)
            {
                case "LOC02":
                    Named(permanentRoot, "CTCC_PROP_ReceptionDetails").position = new Vector3(8.66f, 0f, -7.68f);
                    Drinking("Sảnh chờ", new Vector3(8.06f, 0f, -7.892f), 0f);
                    Wash("Phòng 102", new Vector3(11.31f, 0f, 1.463f), 180f);
                    Bin("Phòng 102", new Vector3(11.88f, .004f, 1.29f), 162f);
                    Mount(solid, "OverbedTable", "Phòng 102 · Bàn ăn qua giường", new Vector3(16.08f, 0f, -2.53f), 14f,
                        new Vector3(.73f, .073f, .404f), new Vector3(0f, .827f, 0f));
                    Mount(working, "BedsideThings", "Phòng 102 · Phích, ca và khăn", new Vector3(16.12f, .863f, -2.50f), -16f);
                    closed = Group(InteriorDetailsGroup, region.realProps.transform);
                    WeatheringSurface(closed, "Vệt khoáng dưới ống xả", "CH01_LimeRunoff",
                        new Vector3(11.30f, .324f, 1.458f), Vector3.back, .57f, .58f);
                    break;
                case "LOC03":
                    DressToilet(Named(region.transform, "P101 · Vệ sinh liền phòng"));
                    break;
                case "LOC04":
                    Prep("Cấp cứu · LOC04", new Vector3(-.836f, 0f, 17.98f), 90f);
                    break;
                case "LOC05":
                    var overflow = region.reportProps.transform.Find("LOC05 · Giường kê hành lang và đồ người nhà (B)");
                    var cup = Named(overflow, "CTCC_PROP_WardEnamelCup");
                    cup.gameObject.SetActive(false);
                    Mount(working, "BedsideThings", "Khu B · Phích và ca người nhà", cup.position, -30f);
                    break;
                case "CAMPUS_WINGS":
                    Drinking("K-B · Sảnh chờ", new Vector3(-37.65f, .323f, -3.90f), 90f);
                    Stock("K-B · Quầy phát thuốc", new Vector3(-22.32f, .323f, -5.75f), -90f);
                    Wash("K-B · Phòng khám", new Vector3(-36.75f, .323f, 9.105f), 180f);
                    Wash("K-B · Khám chuyên khoa", new Vector3(-23.54f, 4.052f, 12.092f), 0f);
                    foreach (var wc in permanentRoot.GetComponentsInChildren<Transform>(true)
                                 .Where(t => t.Find("Tay vịn vệ sinh") != null))
                        DressToilet(wc);
                    for (int f = 0; f < 3; f++)
                    {
                        float floor = new[] { .312f, 4.052f, 8.052f }[f];
                        var variant = new RoomVariation($"KC-F{f + 1}-W{f + 1}");
                        float x = 22.30f + f * 5.62f + .39f;
                        Prep($"K-C {f + 1} · Trạm điều dưỡng", new Vector3(36.69f + variant.Shift(6).x, floor, 67.76f), 180f);
                        Mount(working, "BedsideThings", $"K-C {f + 1} · Vật dụng cạnh tủ",
                            new Vector3(x, floor + .773f, 48.42f), variant.Yaw(7));
                    }
                    Wash("K-D · Phòng tiểu phẫu", new Vector3(35.22f, .212f, 30.63f), -90f);
                    Prep("K-D · Phòng tiểu phẫu", new Vector3(32.87f, .212f, 31.535f), 180f);
                    Bin("K-D · Phòng tiểu phẫu", new Vector3(34.16f, .212f, 31.30f), 180f);
                    var cart = new Vector3(-6.58f, .172f, 67.03f);
                    Mount(solid, "LinenCart", "K-F · Xe vải bẩn", cart, 84f,
                        new Vector3(.56f, .96f, .46f), new Vector3(0f, .49f, 0f));
                    Mount(working, "LinenBag", "K-F · Túi vải và ga", cart, 84f);
                    Stock("K-F · Kho vật tư", new Vector3(8.26f, .172f, 72.65f), 180f);
                    break;
            }

            Debug.Log($"CTCC_INTERIOR_DETAILS {region.zoneId} installed={solid.childCount + working.childCount} " +
                      $"fixed={solid.childCount} B={working.childCount}");
        }

        private static Transform ReplaceInteriorGroup(ZoneRegion region, Transform parent)
        {
            var old = parent.Find(InteriorDetailsGroup);
            if (old != null)
            {
                region.finishes.RemoveAll(finish => finish.renderer != null && finish.renderer.transform.IsChildOf(old));
                Object.DestroyImmediate(old.gameObject);
            }
            return Group(InteriorDetailsGroup, parent);
        }

        private static Material InteriorFinish(string asset, string layer)
        {
            string atlas = "CAMPUS2_Int" + asset;
            string key = atlas + layer;
            string folder = Root + "/Art/";
            var normal = InteriorTexture(atlas + "_Normal.png", TextureImporterType.NormalMap, false);
            var mask = InteriorTexture(key + "_Mask.png", TextureImporterType.Default, false);
            var color = InteriorTexture(key + "_Color.png", TextureImporterType.Default, true);
            string path = folder + "Materials/" + key + ".mat";
            var shader = Shader.Find("CTCC/CloseUpHeroPBR") ?? Shader.Find("Universal Render Pipeline/Lit");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (shader != null && material.shader != shader)
            {
                material.shader = shader;
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", color);
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetFloat("_Metallic", 1f);
            // Smoothness = 1.0 preserves calibrated Cycles PBR roughness baked into _Mask alpha (no plastic glare!).
            material.SetFloat("_Smoothness", 1.0f);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 0.82f);
            material.SetFloat("_OcclusionStrength", 0.92f);
            if (shader != null && shader.name == "CTCC/CloseUpHeroPBR")
            {
                material.SetFloat("_MicroProfile", 2f);
                material.SetFloat("_MicroStrength", 0.30f);
                material.SetFloat("_MicroScale", 74f);
                material.SetFloat("_MicroFadeStart", 1.35f);
                material.SetFloat("_MicroFadeEnd", 2.65f);
                material.SetFloat("_CavityStrength", 0.16f);
                material.SetFloat("_InkSpecBoost", 0.14f);
            }
            else
            {
                material.SetTexture("_OcclusionMap", mask);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.EnableKeyword("_OCCLUSIONMAP");
            }
            EditorUtility.SetDirty(material);
            return material;

            Texture2D InteriorTexture(string fileName, TextureImporterType type, bool srgb)
            {
                string assetPath = folder + "Textures/" + fileName;
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                    throw new InvalidOperationException("Missing Cycles interior texture: " + assetPath);
                bool isText = srgb;
                var filter = FilterMode.Trilinear;
                int aniso = 16;
                float mipBias = isText ? -0.45f : -0.20f;
                const int maxHeroAtlasSize = 4096;
                if (importer.textureType != type || importer.sRGBTexture != srgb || !importer.mipmapEnabled ||
                    importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != maxHeroAtlasSize ||
                    importer.textureCompression != TextureImporterCompression.CompressedHQ ||
                    importer.filterMode != filter || importer.anisoLevel != aniso ||
                    !Mathf.Approximately(importer.mipMapBias, mipBias))
                {
                    importer.textureType = type;
                    importer.sRGBTexture = srgb;
                    importer.mipmapEnabled = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.maxTextureSize = maxHeroAtlasSize;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.filterMode = filter;
                    importer.anisoLevel = aniso;
                    importer.mipMapBias = mipBias;
                    importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            }
        }
    }
}
