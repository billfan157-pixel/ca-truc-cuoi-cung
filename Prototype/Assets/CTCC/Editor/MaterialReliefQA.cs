using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    // WORLD-PBR-Q02. Isolate direct response on the real meshes. No scene writes,
    // game saves, temporal effects, baked GI or adjustments between comparison runs.
    public static class MaterialReliefQA
    {
        const string Root = HospitalAuthoring.Root;
        const int Width = 1536, Height = 960;

        public static void UpgradeAndCapture()
        {
            HospitalAuthoring.UpgradeMaterialRelief();
            HospitalAuthoring.CenterWearProjectors();
            Capture();
        }

        public static void Capture()
        {
            if (!Application.isBatchMode || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Use batch mode with a graphics device.");
            string[] args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, "-ctcc-relief");
            if (arg < 0) throw new ArgumentException("Expected -ctcc-relief <folder>");
            string output = args[arg + 1];
            Directory.CreateDirectory(output);
            int quality = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "High"), true);
            bool streaming = QualitySettings.streamingMipmapsActive;
            bool asyncCompile = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                QualitySettings.streamingMipmapsActive = false;
                CaptureViews(output);
            }
            finally
            {
                QualitySettings.streamingMipmapsActive = streaming;
                ShaderUtil.allowAsyncCompilation = asyncCompile;
                QualitySettings.SetQualityLevel(quality, true);
            }
        }

        static void CaptureViews(string output)
        {
            Debug.Log($"CTCC_RELIEF_DEVICE {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {GraphicsSettings.currentRenderPipeline}");
            foreach (string key in new[] { "CAMPUS2_RealArchKit", "CAMPUS2_RealMainInfra",
                                           "CAMPUS2_RealVN2005Ward", "LOC03_WardBed", "LOC03_WardBedLived",
                                           "LOC03_WardBedCaregiver", "LOC03_Ward102Bed" })
            {
                foreach (string layer in new[] { "B", "R" })
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Generated/Materials/Reference_{key}{layer}.mat");
                    var map = mat.GetTexture("_BumpMap") as Texture2D;
                    if (!map || map.name != key + "_Normal" || !mat.GetTexture("_MetallicGlossMap") ||
                        map.mipmapCount != 13 || map.width != 4096 || map.format != TextureFormat.BC5 ||
                        !mat.GetTexture("_ReliefTex") || mat.GetVector("_ReliefParams").z != 1)
                        throw new InvalidOperationException("Missing PBR set: " + mat);
                    Debug.Log($"CTCC_RELIEF_MAP {mat.name} {mat.shader.name} {map.width} {map.format} mips={map.mipmapCount}");
                }
            }
            bool props = Array.IndexOf(Environment.GetCommandLineArgs(), "-ctcc-prop-views") >= 0;
            foreach (string region in props ? new[] { "LOC03_Ward101", "LOC02_Reception" }
                                            : new[] { "LOC03_Ward101", "LOC09_ServiceWing", "LOC02_Reception" })
            {
                var scene = EditorSceneManager.OpenScene($"{Root}/Scenes/{region}.unity");
                var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                target.Create();
                var pixels = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                var zone = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ZoneRegion>(true)).Single();
                if (props)
                {
                    File.WriteAllLines(Path.Combine(output, region + ".tsv"),
                        zone.GetComponentsInChildren<MeshRenderer>(true).Select(m =>
                            $"{m.name}\t{m.transform.parent.name}\t{m.bounds.min:F4}\t{m.bounds.max:F4}\t{m.sharedMaterial?.name}"));
                }
                LightmapSettings.lightmaps = Array.Empty<LightmapData>();
                RenderSettings.skybox = null;
                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(.18f, .21f, .24f);
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)) l.enabled = false;
                var cam = new GameObject("Inspection").AddComponent<Camera>();
                cam.enabled = false;
                cam.targetTexture = target;
                cam.nearClipPlane = .025f;
                cam.farClipPlane = 30f;
                cam.useOcclusionCulling = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                var lamp = new GameObject("Inspection lamp").AddComponent<Light>();
                lamp.type = LightType.Spot;
                lamp.range = 6;
                lamp.spotAngle = 85;
                lamp.innerSpotAngle = 46;
                lamp.color = new Color(1, .94f, .84f);
                lamp.shadows = LightShadows.Soft;
                lamp.shadowBias = .015f;
                lamp.shadowNormalBias = .06f;
                foreach (bool report in new[] {false, true})
                {
                    zone.ApplyLayerVisuals(report);
                    Shader.SetGlobalFloat("_CTCCLayerB", report ? 1 : 0);
                    void Frame(string label, Vector3 eye, Vector3 focus, Vector3 source, float intensity, float fov = 48)
                    {
                        cam.fieldOfView = fov;
                        cam.transform.position = eye;
                        cam.transform.LookAt(focus);
                        lamp.transform.position = source;
                        lamp.transform.LookAt(focus);
                        lamp.intensity = intensity;
                        cam.Render();
                        RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                        RenderTexture.active = target;
                        pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                        pixels.Apply();
                        RenderTexture.active = null;
                        string file = label + (report ? "-B" : "-R");
                        File.WriteAllBytes(Path.Combine(output, file + ".png"), pixels.EncodeToPNG());
                        if (!report && label is "switch" or "flaking" or "tracks" or "drain" or "corridor" or "wall")
                        {
                            var wear = Object.FindObjectsByType<DecalProjector>(FindObjectsSortMode.None)
                                .Where(p => p.enabled && p.material && p.material.shader.name == "CTCC/Layered Wear").ToArray();
                            foreach (var p in wear) p.enabled = false;
                            cam.Render();
                            RenderPipeline.SubmitRenderRequest(cam, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                            RenderTexture.active = target;
                            pixels.ReadPixels(new Rect(0,0,Width,Height), 0, 0);
                            pixels.Apply();
                            RenderTexture.active = null;
                            File.WriteAllBytes(Path.Combine(output, file + "-no-wear.png"), pixels.EncodeToPNG());
                            foreach (var p in wear) p.enabled = true;
                        }
                        Debug.Log($"CTCC_RELIEF_VIEW {file} {eye} {focus} {source}");
                    }

                    if (props)
                    {
                        void Detail(string id, Vector3 pos, Vector3 at, float energy, float angle = 54)
                            => Frame(id, pos, at, pos + new Vector3(.18f, .15f, -.08f), energy, angle);
                        if (zone.zoneId == "LOC03")
                        {
                            Detail("linen", new(8.01f,1.32f,5.83f),new(7.24f,.76f,6.43f),2.8f);
                            Detail("bay", new(8.73f,1.38f,6.26f),new(8.03f,.56f,7.53f),3.7f);
                            Detail("treatment", new(11.6f,1.22f,5.95f),new(11.73f,.35f,7.35f),4.8f);
                            Detail("hall", new(3.90f,1.55f,8.68f),new(5.43f,.85f,10.76f),9,62);
                            Detail("staff", new(.63f,1.43f,12.96f),new(-.68f,.54f,14.36f),6);
                            Detail("family", new(8.3f,1.51f,5.21f),new(7.46f,.54f,2.73f),8,62);
                            Detail("recess", new(10.32f,1.46f,5.53f),new(11.5f,1.15f,2.9f),9,66);
                            Detail("wash", new(12.15f,1.42f,5.04f),new(13.5f,.57f,6.23f),6);
                        }
                        else
                        {
                            Detail("cooler", new(1.11f,1.47f,-6.93f),new(-.53f,.53f,-6.13f),6,63);
                            Detail("wing", new(2.87f,1.45f,-5.94f),new(1.22f,.62f,-4.96f),6,60);
                            Detail("queue", new(6.61f,1.51f,-4.35f),new(8.23f,.39f,-5.37f),6,59);
                            Detail("entry", new(4.1f,1.53f,-5.32f),new(3.79f,.09f,-7.45f),8,65);
                            Detail("desk-wing", new(2.38f,1.51f,-2.17f),new(1.36f,1.24f,-1.68f),2.8f);
                            Detail("ward102", new(12.89f,1.50f,-2.3f),new(13.7f,.66f,-5.1f),9,66);
                        }
                        continue;
                    }
                    if (zone.zoneId == "LOC03")
                    {
                        Frame("bed", new(7.96f,1.28f,5.24f), new(7.23f,.72f,6.62f), new(6.01f,1.04f,6.34f), 2.4f, 41);
                        Frame("sheet", new(7.72f,1.05f,6.19f), new(7.28f,.68f,6.75f), new(6.26f,.94f,6.85f), 1.6f, 37);
                        Frame("blanket", new(9.39f,1.18f,5.63f), new(10.16f,.72f,6.59f), new(11.48f,1.10f,6.48f), 2.7f, 44);
                        Frame("wall", new(12.37f,1.58f,5.21f), new(13.7f,1.55f,6.21f), new(13.24f,1.93f,4.95f), 3.7f);
                        Frame("corridor", new(3.56f,1.53f,3.46f), new(2.5f,1.48f,4.39f), new(2.90f,1.29f,5.86f), 4.8f);
                        Frame("ward", new(8.49f,1.58f,4.53f), new(10.14f,.91f,6.84f), new(8.6f,1.48f,4.48f), 6.5f, 60);
                        Frame("frame", new(9.87f,.97f,5.12f), new(10.16f,.61f,5.96f), new(11.10f,.83f,5.44f), 2.5f, 37);
                        Frame("bedside", new(8.77f,1.20f,6.12f), new(8.01f,.72f,7.53f), new(7.1f,1.24f,7.11f), 3.05f);
                        Frame("flaking", new(4.07f,1.56f,6.09f), new(5.49f,1.63f,6.59f), new(5.12f,1.87f,7.64f), 3.60f);
                        Frame("tracks", new(4.4f,1.28f,6.43f), new(4.01f,.02f,7.75f), new(3.52f,.62f,8.71f), 2.8f);
                    }
                    if (zone.zoneId == "LOC09")
                    {
                        Frame("drain", new(1.08f,-2.27f,39.68f), new(2.06f,-3.38f,40.60f), new(1.10f,-3.01f,40.38f), 1.9f);
                        Frame("bank", new(1.44f,-2.03f,38.91f), new(1.75f,-2.24f,37.48f), new(.46f,-2.34f,38.04f), 2.4f);
                        Frame("steel", new(2.03f,-2.01f,38.78f), new(2.15f,-2.20f,37.5f), new(3.10f,-2.31f,38.38f), 6.2f);
                    }
                    if (zone.zoneId == "LOC02")
                    {
                        Frame("desk", new(2.51f,1.52f,-3.12f), new(1.52f,.92f,-3.13f), new(1.74f,1.30f,-4.26f), 2.7f);
                        Frame("reception", new(3.83f,1.60f,-3.82f), new(1.73f,.92f,-3.46f), new(3.15f,1.45f,-4.4f), 4.3f);
                        Frame("switch", new(10.67f,1.34f,1.06f), new(10.83f,1.33f,1.47f), new(11.29f,1.47f,1.23f), .47f);
                        Frame("timber", new(2.84f,.98f,-4.17f), new(2.14f,.73f,-4.37f), new(2.62f,.86f,-3.58f), 1.3f);
                    }
                }
                cam.targetTexture = null;
                Object.DestroyImmediate(pixels);
                target.Release();
                Object.DestroyImmediate(target);
            }
            foreach (string name in new[] {"CTCC/HospitalSurface", "CTCC/CloseUpHeroPBR", "CTCC/HospitalPropPBR", "CTCC/Layered Wear"})
                if (!Shader.Find(name) || ShaderUtil.ShaderHasError(Shader.Find(name)))
                    throw new InvalidOperationException("Shader failed: " + name);
            Debug.Log("CTCC_RELIEF_COMPLETE");
        }
    }
}
