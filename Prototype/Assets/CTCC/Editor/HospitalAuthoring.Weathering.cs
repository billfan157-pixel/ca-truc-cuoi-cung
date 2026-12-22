using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        public static void UpdateWeathering()
        {
            UpdateRegion("LOC01_Exterior", DressWeatheredCourtyard);
            UpdateRegion("LOC02_Reception", DressWeatheredReception);
            UpdateRegion("LOC03_Ward101", DressWeatheredCorridor);
            UpdateRegion("Campus_Grounds", DressWeatheredFacade);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
            Debug.Log("CTCC_WEATHERING Applied surface wear to the court, facade, reception, corridor and P102.");
        }

        private static void DressWeatheredCourtyard(ZoneRegion region)
        {
            var detail = ReplaceWeatheringDetail(region, "LOC01 R · Cỏ rêu trong khe cạnh rãnh",
                "LOC01 R · Khe nứt mặt đường ngoài cổng");
            WeatheringSurface(detail, "Khe rêu cạnh bồn cây", "Weathering_PavementJoint",
                new(5.77f, .008f, -15.09f), Vector3.up, 1.55f, 2.63f, 28f);
            WeatheringSurface(detail, "Khe nứt ngoài cổng", "Weathering_PavementJoint",
                new(2.22f, .013f, -21.62f), Vector3.up, 2.19f, 1.55f, -64f);

            var roots = new[] { new Vector3(6.17f, .017f, -14.45f), new Vector3(6.11f, .017f, -14.98f), new Vector3(6.14f, .017f, -15.66f) };
            for (int i = 0; i < roots.Length; i++)
            {
                var sprout = Group("Cây mọc trong mạch gạch", detail, roots[i]);
                sprout.localRotation = Quaternion.Euler(0, 70f + 110f * i, 0);
                sprout.localScale = new Vector3(.18f, .12f + .025f * i, .18f);
                AddWorkingModel(region, sprout, "CTCC_ENV_TropicalShrub", pair: false);
            }
        }

        private static void DressWeatheredReception(ZoneRegion region)
        {
            var detail = ReplaceWeatheringDetail(region, "LOC02 R · Vữa nở phía sau ghế chờ",
                "LOC02 R · Mép trần đầu sảnh có vết dột", "P102 · Sơn tróc từ góc dột",
                "P102 · Nước xuống chân tường đông", "P102 · Mốc ở chân tường ẩm", "P102 · Sàn thấm quanh bánh giường",
                "P102 · Vết dột lan trên trần", "P102 · Dấu tủ tháo lúc thanh lý",
                "P102 · Bo sàn sứt và bụi giữ dưới tủ", "P102 · Vòng ố trên áo nệm");
            WeatheringSurface(detail, "Vữa nở phía sau ghế chờ", "Weathering_LimeSpall",
                new(8.992f, 1.49f, -5.70f), Vector3.left, 1.80f, 1.69f);
            WeatheringSurface(detail, "Vữa vụn rơi sau ghế chờ", "PlasterCrumbScatter",
                new(8.62f, .008f, -5.70f), Vector3.up, 1.55f, .95f, -90f);
            WeatheringSurface(detail, "Mép trần đầu sảnh bị dột", "CH01_CeilingLeakStain",
                new(7.43f, 3.592f, -6.93f), Vector3.down, 2.44f, 1.79f, -23f);

            WeatheringSurface(detail, "P102 · Sơn tróc từ góc dột", "Weathering_LimeSpall",
                new(17.711f, 2.36f, -4.06f), Vector3.left, 1.44f, 2.47f);
            WeatheringSurface(detail, "P102 · Vữa vụn chân tường đông", "PlasterCrumbScatter",
                new(17.36f, .008f, -4.08f), Vector3.up, 1.48f, .92f, -90f);
            WeatheringSurface(detail, "P102 · Nước xuống chân tường đông", "CH01_LimeRunoff",
                new(17.706f, .76f, -4.13f), Vector3.left, 1.21f, 1.44f);
            WeatheringSurface(detail, "P102 · Mốc ở chân tường ẩm", "MossDamp",
                new(17.701f, .32f, -4.91f), Vector3.left, 2.65f, .67f);
            WeatheringSurface(detail, "P102 · Sàn thấm quanh bánh giường", "DampFloor",
                new(16.62f, .006f, -5.30f), Vector3.up, 2.07f, 2.63f, 13f);
            WeatheringSurface(detail, "P102 · Vết dột lan trên trần", "CH01_CeilingLeakStain",
                new(16.64f, 3.595f, -5.68f), Vector3.down, 2.63f, 1.93f, 11f);
            WeatheringSurface(detail, "P102 · Dấu tủ tháo lúc thanh lý", "Weathering_InventoryGhost",
                new(15.64f, 1.69f, Ward102North - .086f), Vector3.back, 1.37f, 1.46f);
            WeatheringSurface(detail, "P102 · Bụi giữ dưới tủ tháo", "FloorScuffGrime",
                new(15.65f, .007f, .87f), Vector3.up, 1.85f, .86f, 4f);

            foreach (int position in new[] { 2, 3, 4, 5 })
            {
                var frame = Named(region.transform, "P102 · Vị trí " + position);
                WeatheringSurface(detail, "P102 · Vòng ố trên áo nệm", "Weathering_MattressTide",
                    frame.position + new Vector3(position % 2 == 0 ? -.16f : .18f, .687f, .01f),
                    Vector3.up, .99f, .59f, position % 2 == 0 ? 10f : -9f);
            }
        }

        private static void DressWeatheredCorridor(ZoneRegion region)
        {
            var detail = ReplaceWeatheringDetail(region, "HALL R · Vữa bong theo đường ẩm sát dầm",
                "HALL R · Bảng treo rút đi sau kiểm kê", "P101 R · Sơn bong dưới bậu xa hốc giường 4");
            WeatheringSurface(detail, "Hành lang · Vữa bong theo đường ẩm sát dầm", "Weathering_LimeSpall",
                new(5.492f, 2.60f, 10.78f), Vector3.left, 2.03f, 1.52f);
            WeatheringSurface(detail, "Hành lang · Vữa vụn rơi sát tường đông", "PlasterCrumbScatter",
                new(5.16f, .008f, 10.78f), Vector3.up, 1.52f, .72f, -90f);
            WeatheringSurface(detail, "Hành lang · Dấu bảng đã tháo", "Weathering_InventoryGhost",
                new(2.507f, 1.70f, 11.49f), Vector3.right, .74f, .90f);
            WeatheringSurface(detail, "P101 · Sơn bong dưới bậu", "Weathering_LimeSpall",
                new(7.54f, .69f, 7.993f), Vector3.back, 1.45f, .99f);
            WeatheringSurface(detail, "P101 · Vữa vụn dưới bậu bắc", "PlasterCrumbScatter",
                new(7.54f, .008f, 7.64f), Vector3.up, 1.48f, .82f, 0f);
        }

        private static void DressWeatheredFacade(ZoneRegion region)
        {
            var detail = ReplaceWeatheringDetail(region, "K-A R · Gạch chân mặt đông bị thấm",
                "K-A R · Nước mưa tập trung ở chân cửa sổ");
            WeatheringSurface(detail, "Rêu ở chân mặt đông K-A", "MossDamp",
                new(18.020f, .34f, -4.4f), Vector3.right, 3.35f, .82f);
            WeatheringSurface(detail, "Vệt mưa dưới bậu đông", "CH01_LimeRunoff",
                new(18.026f, .81f, -5.18f), Vector3.right, 1.48f, 1.59f);
        }

        private static Transform ReplaceWeatheringDetail(ZoneRegion region, params string[] previous)
        {
            const string name = "Weathering detail · R";
            var realRoot = region.realProps.transform;
            var old = realRoot.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            foreach (var child in realRoot.GetComponentsInChildren<Transform>(true))
                if (Array.IndexOf(previous, child.name) >= 0) Object.DestroyImmediate(child.gameObject);
            return Group(name, realRoot);
        }

        private static void WeatheringSurface(Transform parent, string name, string texture, Vector3 at,
            Vector3 normal, float width, float height, float roll = 0f)
        {
            // DEC-WORLD-18: Zero legacy flat weathering Quads — ALL weathering surfaces use real URP DBuffer DecalProjectors
            // with 2048² PBR height/normal/gloss maps so walls, floors and mattresses react genuinely to the flashlight!
            string decalKey = texture switch
            {
                "DampFloor" => "PuddleMirror",
                "Weathering_LimeSpall" => "PlasterPeel",
                "CH01_LimeRunoff" => "WaterRun",
                "MossDamp" => "MossDamp",
                "CH01_CeilingLeakStain" => "CH01_CeilingLeakStain",
                "FloorScuffGrime" => "BedDragScuff",
                "Weathering_MattressTide" => "MattressTideStain",
                "PlasterCrumbScatter" => "PlasterCrumbScatter",
                _ => texture
            };
            string matPath = Root + "/Generated/Materials/Decal_" + decalKey + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var template = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Decal.mat");
                var shader = template != null ? template.shader : Shader.Find("Shader Graphs/Decal");
                mat = template != null ? new Material(template) : new Material(shader);
                mat.name = "Decal_" + decalKey;
                var baseTex = Tex(texture);
                mat.SetTexture("Base_Map", baseTex);
                mat.SetTexture("_BaseMap", baseTex);
                mat.SetFloat("Normal_Blend", 0f);
                AssetDatabase.CreateAsset(mat, matPath);
                EditorUtility.SetDirty(mat);
            }
            var go = Group(name, parent, at).gameObject;
            Vector3 up = Mathf.Abs(normal.y) > .92f ? Vector3.forward : Vector3.up;
            go.transform.localRotation = Quaternion.LookRotation(-normal, up) * Quaternion.Euler(0, 0, roll);
            var projector = go.AddComponent<UnityEngine.Rendering.Universal.DecalProjector>();
            projector.material = mat;
            float depth = decalKey is "PuddleMirror" or "BedDragScuff" or "PlasterCrumbScatter" ? .10f
                : decalKey == "MattressTideStain" ? .18f : .14f;
            projector.size = new Vector3(width, height, depth);
            projector.pivot = Vector3.zero;
            projector.drawDistance = 22f;
            projector.fadeScale = .90f;
            projector.startAngleFade = 150f;
            projector.endAngleFade = 180f;
            projector.fadeFactor = decalKey switch
            {
                "PuddleMirror" => .88f,
                "PlasterPeel" => .90f,
                "PlasterCrumbScatter" => .92f,
                "MattressTideStain" => .86f,
                "WaterRun" => .82f,
                _ => .86f
            };
        }
    }
}
