#if !CTCC_SHIPPING_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    // LOC02 Reception visual evidence tool (docs/graphics/loc02-reception-hero.md).
    // Renders a fixed gallery of same-angle stills in both layers and an optional 30 fps fly-through,
    // so before/after comparisons use identical cameras. It never mutates durable save data.
    //   -ctcc-loc02-shots <dir>            stills (R and B) into <dir>
    //   -ctcc-loc02-shots-file <json>      optional replacement shot list (see Loc02ShotFile)
    //   -ctcc-loc02-video <fps>            additionally record frames_R / frames_B (default off)
    public sealed partial class HospitalGame
    {
        [Serializable]
        private sealed class Loc02Shot
        {
            public string name;
            public Vector3 eye;
            public Vector3 look;
            public float fov = 0f;      // 0 = keep the gameplay camera FOV
            public string layers = "RB";
            public bool torch;
        }

        [Serializable]
        private sealed class Loc02ShotFile
        {
            public Loc02Shot[] shots;
            public Loc02Shot[] path;
            public bool streamAll;
            public string videoLayers = "RB";
        }

        private static Loc02Shot S(string name, float ex, float ey, float ez, float lx, float ly, float lz, string layers = "RB", bool torch = false, float fov = 0f) =>
            new Loc02Shot { name = name, eye = new Vector3(ex, ey, ez), look = new Vector3(lx, ly, lz), layers = layers, torch = torch, fov = fov };

        private static Loc02Shot[] DefaultLoc02Shots() => new[]
        {
            S("L02-01-arrival",        4.00f, 1.62f, -7.10f,  1.60f, 1.30f, -3.30f),
            S("L02-02-hero-wide",      4.35f, 1.62f, -4.65f,  1.50f, 1.35f, -3.50f),
            S("L02-03-counter-front",  3.60f, 1.62f, -3.24f,  1.10f, 1.25f, -3.24f),
            S("L02-04-counter-north",  3.40f, 1.62f, -1.50f,  1.00f, 1.20f, -4.20f),
            S("L02-05-ledger-close",   2.62f, 1.56f, -3.60f,  1.95f, 1.13f, -3.42f),
            S("L02-06-slot-tray",      2.70f, 1.45f, -3.30f,  2.02f, 1.20f, -3.24f),
            S("L02-07-glass-upper",    3.10f, 1.64f, -2.75f,  1.90f, 1.62f, -3.30f),
            S("L02-08-lan-station",    3.05f, 1.60f, -3.40f,  0.55f, 1.15f, -3.25f),
            S("L02-09-behind-desk",   -0.55f, 1.62f, -1.40f,  0.80f, 1.05f, -3.55f),
            S("L02-10-file-rack",      0.20f, 1.55f, -3.10f, -0.95f, 1.35f, -1.92f),
            S("L02-11-wall-clock",     2.40f, 1.60f, -3.24f, -0.99f, 2.62f, -3.26f),
            S("L02-12-waiting-bench",  7.30f, 1.62f, -1.30f,  2.40f, 1.25f, -5.00f),
            S("L02-13-ceiling-fan",    3.80f, 1.60f, -4.40f,  3.80f, 3.00f, -4.40f),
            S("L02-14-floor-wear",     3.50f, 1.62f, -6.20f,  2.40f, 0.05f, -4.30f),
            S("L02-15-torch-counter",  4.60f, 1.62f, -4.60f,  1.60f, 1.20f, -3.40f, "R", true),
            S("L02-16-bench-east",     4.65f, 1.48f, -3.45f,  7.24f, 0.65f, -5.12f),
        };

        private IEnumerator Loc02ShotRun(string directory)
        {
            Directory.CreateDirectory(directory);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var camera = player.Eye;
            bool prevEnabled = camera.enabled;
            float prevFov = camera.fieldOfView;
            Vector3 prevLocalPos = camera.transform.localPosition;
            Quaternion prevLocalRot = camera.transform.localRotation;
            var restore = State.Copy();
            var done = new List<string>();
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            string failure = null;
            yield return null;

            var body = Loc02ShotBody(directory, camera, target, prevFov, done);
            while (true)
            {
                object yielded;
                try
                {
                    if (!body.MoveNext()) break;
                    yielded = body.Current;
                }
                catch (Exception e)
                {
                    failure = e.ToString();
                    Debug.LogException(e);
                    break;
                }
                yield return yielded;
            }
            bool passed = failure == null;

            camera.fieldOfView = prevFov;
            camera.transform.localPosition = prevLocalPos;
            camera.transform.localRotation = prevLocalRot;
            camera.enabled = prevEnabled;
            player.SetTorchEnabled(false);
            target.Release();
            Destroy(target);

            var report = new List<string>
            {
                "quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()],
                "api=" + SystemInfo.graphicsDeviceType,
                "gpu=" + SystemInfo.graphicsDeviceName,
                "result=" + (passed ? "PASS" : "FAIL"),
            };
            report.AddRange(done);
            if (failure != null) report.Add(failure);
            File.WriteAllLines(Path.Combine(directory, "loc02-shots.txt"), report);
            Debug.Log("CTCC_LOC02_SHOTS " + (passed ? "PASS " : "FAIL ") + done.Count);
            transaction.Present(restore);
            yield return null;
            FinishQa(passed);
        }

        private IEnumerator Loc02ShotBody(string directory, Camera camera, RenderTexture target, float baseFov, List<string> done)
        {
            ApplyBenchmarkAblation(Argument("-ctcc-ablation") ?? "none");
            Loc02Shot[] shots = DefaultLoc02Shots();
            Loc02Shot[] path = null;
            bool streamAll = false;
            string videoLayers = "RB";
            string shotFile = Argument("-ctcc-loc02-shots-file");
            if (!string.IsNullOrEmpty(shotFile) && File.Exists(shotFile))
            {
                var parsed = JsonUtility.FromJson<Loc02ShotFile>(File.ReadAllText(shotFile));
                if (parsed?.shots != null && parsed.shots.Length > 0) shots = parsed.shots;
                if (parsed?.path != null && parsed.path.Length > 1) path = parsed.path;
                if (parsed != null)
                {
                    streamAll = parsed.streamAll;
                    if (!string.IsNullOrEmpty(parsed.videoLayers)) videoLayers = parsed.videoLayers;
                }
            }

            bool needsExpansion = streamAll;
            if (!needsExpansion)
            {
                foreach (var s in shots)
                {
                    if (s.eye.y > 2.9f || s.eye.y < -0.5f || s.eye.x < -5f || s.eye.x > 18f || s.eye.z > 22f || s.layers.Contains("N"))
                    {
                        needsExpansion = true;
                        break;
                    }
                }
            }

            target.Create();
            camera.enabled = false;
            bool prevSuppressed = player.TorchSuppressed;
            player.TorchSuppressed = false;
            player.SetTorchEnabled(false);
            player.Teleport(scene.Pad("AP02"));
            for (int i = 0; i < 20; i++) yield return null;

            if (needsExpansion)
            {
                yield return scene.EnsureRegionalZonesStreamedAsync();
                for (int i = 0; i < 15; i++) yield return null;
            }

            foreach (var layer in new[] { Reality.R, Reality.B })
            {
                string tag = layer == Reality.R ? "R" : "B";
                bool anyForLayer = false;
                foreach (var s in shots) if (s.layers != null && s.layers.Contains(tag)) { anyForLayer = true; break; }
                if (!anyForLayer) continue;

                PresentLoc02Layer(layer, needsExpansion);
                for (int i = 0; i < 60; i++) yield return null;
                foreach (var shot in shots)
                {
                    if (shot.layers == null || !shot.layers.Contains(tag)) continue;
                    PlaceLoc02Camera(camera, shot.eye, shot.look, shot.fov > 1f ? shot.fov : baseFov);
                    player.SetTorchEnabled(shot.torch);
                    for (int i = 0; i < 6; i++) yield return null;
                    string name = shot.name + "-" + tag;
                    SaveFrame(camera, target, name);
                    done.Add(name);
                }
                player.SetTorchEnabled(false);
            }

            // Neutral Architectural Light Inspection Mode ("N"):
            // Disables horror darkness, post-processing grades, fog & atmosphere so every block, facade, room,
            // proportion, UV, and material is verified honestly under bright neutral overcast architectural light!
            bool anyNeutral = false;
            foreach (var s in shots) if (s.layers != null && s.layers.Contains("N")) { anyNeutral = true; break; }
            if (anyNeutral)
            {
                PresentLoc02Layer(Reality.B, needsExpansion);
                for (int i = 0; i < 40; i++) yield return null;
                var neutralRig = EnterNeutralInspectionMode(camera);
                try
                {
                    for (int i = 0; i < 8; i++) yield return null;
                    foreach (var shot in shots)
                    {
                        if (shot.layers == null || !shot.layers.Contains("N")) continue;
                        PlaceLoc02Camera(camera, shot.eye, shot.look, shot.fov > 1f ? shot.fov : baseFov);
                        UpdateNeutralFillForCamera(neutralRig, shot.eye);
                        for (int i = 0; i < 5; i++) yield return null;
                        string name = shot.name + "-N";
                        SaveFrame(camera, target, name);
                        done.Add(name);
                    }
                }
                finally
                {
                    ExitNeutralInspectionMode(camera, neutralRig);
                }
            }
            player.TorchSuppressed = prevSuppressed;

            string video = Argument("-ctcc-loc02-video");
            if (string.IsNullOrEmpty(video)) yield break;
            int fps = Mathf.Clamp(int.Parse(video), 10, 60);
            var route = path ?? DefaultLoc02Path();
            foreach (char layerChar in videoLayers)
            {
                string layerName = layerChar.ToString();
                bool isNeutral = layerChar == 'N';
                Reality targetReality = layerChar == 'R' ? Reality.R : Reality.B;
                PresentLoc02Layer(targetReality, needsExpansion);
                for (int i = 0; i < 50; i++) yield return null;
                NeutralRig neutralRig = isNeutral ? EnterNeutralInspectionMode(camera) : null;
                string frames = Path.Combine(directory, "frames_" + layerName);
                Directory.CreateDirectory(frames);
                var previousFolder = qaFolder;
                qaFolder = frames;
                int frame = 0;
                try
                {
                    for (int leg = 0; leg < route.Length - 1; leg++)
                    {
                        float speed = needsExpansion ? 3.4f : 0.85f;
                        float seconds = Mathf.Max(0.6f, Vector3.Distance(route[leg].eye, route[leg + 1].eye) / speed);
                        int count = Mathf.CeilToInt(seconds * fps);
                        float legFovA = route[leg].fov > 1f ? route[leg].fov : baseFov;
                        float legFovB = route[leg + 1].fov > 1f ? route[leg + 1].fov : baseFov;
                        for (int k = 0; k < count; k++)
                        {
                            float t = Mathf.SmoothStep(0f, 1f, k / (float)count);
                            var eye = Vector3.Lerp(route[leg].eye, route[leg + 1].eye, t);
                            var look = Vector3.Lerp(route[leg].look, route[leg + 1].look, t);
                            PlaceLoc02Camera(camera, eye, look, Mathf.Lerp(legFovA, legFovB, t));
                            if (neutralRig != null) UpdateNeutralFillForCamera(neutralRig, eye);
                            yield return null;
                            SaveFrame(camera, target, "f" + frame.ToString("D5"));
                            frame++;
                        }
                    }
                }
                finally
                {
                    qaFolder = previousFolder;
                    if (neutralRig != null) ExitNeutralInspectionMode(camera, neutralRig);
                }
                done.Add("video-" + layerName + "-" + frame + "f@" + fps);
            }
        }

        private sealed class NeutralRig
        {
            public bool prevFog;
            public bool prevOcc;
            public AmbientMode prevAmbientMode;
            public Color prevSky, prevEquator, prevGround;
            public Material prevSkybox;
            public DefaultReflectionMode prevReflMode;
            public Texture prevCustomRefl;
            public float prevReflIntensity;
            public float prevAtmosQuality;
            public CameraClearFlags prevClearFlags;
            public Color prevBg;
            public readonly List<(Volume vol, bool enabled)> volumes = new();
            public readonly List<(Light light, bool enabled)> disabledDirLights = new();
            public readonly List<(ParticleSystemRenderer psr, bool enabled)> particles = new();
            public readonly List<(ReflectionProbe probe, bool enabled)> probes = new();
            public GameObject horizonRing;
            public bool prevHorizonActive;
            public Cubemap neutralEnvCube;
            public GameObject sunObj;
            public GameObject fillObj;
            public Light fillLight;
        }

        private NeutralRig EnterNeutralInspectionMode(Camera camera)
        {
            var rig = new NeutralRig
            {
                prevFog = RenderSettings.fog,
                prevOcc = camera.useOcclusionCulling,
                prevAmbientMode = RenderSettings.ambientMode,
                prevSky = RenderSettings.ambientSkyColor,
                prevEquator = RenderSettings.ambientEquatorColor,
                prevGround = RenderSettings.ambientGroundColor,
                prevSkybox = RenderSettings.skybox,
                prevReflMode = RenderSettings.defaultReflectionMode,
                prevCustomRefl = RenderSettings.customReflectionTexture,
                prevReflIntensity = RenderSettings.reflectionIntensity,
                prevAtmosQuality = Shader.GetGlobalFloat("_CtccAtmosQuality"),
                prevClearFlags = camera.clearFlags,
                prevBg = camera.backgroundColor,
            };

            scene.neutralInspectionMode = true;
            camera.useOcclusionCulling = false;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.76f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.62f, 0.63f);
            RenderSettings.ambientGroundColor = new Color(0.46f, 0.48f, 0.49f);

            // Provide a bright neutral studio-overcast environment reflection cubemap so metallic 304 inox
            // (Morgue cold bank, autopsy table, steam kettles, wheelchairs) gleams accurately instead of reflecting black!
            var cube = new Cubemap(16, TextureFormat.RGBA32, false);
            foreach (CubemapFace face in (CubemapFace[])Enum.GetValues(typeof(CubemapFace)))
            {
                if ((int)face < 0 || (int)face > 5) continue;
                Color c = face == CubemapFace.PositiveY ? new Color(0.84f, 0.88f, 0.92f, 1f)
                        : face == CubemapFace.NegativeY ? new Color(0.48f, 0.50f, 0.50f, 1f)
                        : new Color(0.68f, 0.71f, 0.73f, 1f);
                var cols = new Color[16 * 16];
                for (int i = 0; i < cols.Length; i++) cols[i] = c;
                cube.SetPixels(cols, face);
            }
            cube.Apply(false, false);
            rig.neutralEnvCube = cube;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = cube;
            RenderSettings.reflectionIntensity = 1.25f;

            Shader.SetGlobalFloat("_CtccAtmosQuality", 0f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.76f, 0.81f, 0.86f);

            foreach (var v in FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                rig.volumes.Add((v, v.enabled));
                v.enabled = false;
            }
            foreach (var rp in FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                rig.probes.Add((rp, rp.enabled));
                rp.enabled = false;
            }
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    rig.disabledDirLights.Add((l, l.enabled));
                    l.enabled = false;
                }
            }
            foreach (var psr in FindObjectsByType<ParticleSystemRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                rig.particles.Add((psr, psr.enabled));
                psr.enabled = false;
            }
            var ring = GameObject.Find("Organic Horizon Ring 360") ?? GameObject.Find("CTCC_OrganicHorizonRing");
            if (ring != null)
            {
                rig.horizonRing = ring;
                rig.prevHorizonActive = ring.activeSelf;
                ring.SetActive(false);
            }

            rig.sunObj = new GameObject("NeutralInspectionSun");
            var sun = rig.sunObj.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.99f, 0.97f);
            sun.intensity = 1.75f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.52f;
            rig.sunObj.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            rig.fillObj = new GameObject("NeutralInspectionInteriorFill");
            rig.fillLight = rig.fillObj.AddComponent<Light>();
            rig.fillLight.type = LightType.Point;
            rig.fillLight.color = new Color(0.98f, 0.99f, 1.0f);
            rig.fillLight.intensity = 0f;
            rig.fillLight.range = 28f;
            rig.fillLight.shadows = LightShadows.None;
            return rig;
        }

        private static void UpdateNeutralFillForCamera(NeutralRig rig, Vector3 eye)
        {
            if (rig?.fillLight == null) return;
            bool inBasement = eye.y < -0.5f;
            bool inInteriorBox =
                (eye.x > -15f && eye.x < 18f && eye.z > -8f && eye.z < 50f && eye.y < 11.6f) ||
                (eye.x > -38f && eye.x < -22f && eye.z > -8f && eye.z < 28f && eye.y < 7.8f) ||
                (eye.x > 18f && eye.x < 43f && eye.z > 14f && eye.z < 32f && eye.y < 4.2f) ||
                (eye.x > 22f && eye.x < 48f && eye.z > 46f && eye.z < 68f && eye.y < 11.8f) ||
                (eye.x > -40f && eye.x < -26f && eye.z > 41f && eye.z < 63f && eye.y < 7.8f) ||
                (eye.x > -14f && eye.x < 10f && eye.z > 59f && eye.z < 73f && eye.y < 4.0f);
            rig.fillObj.transform.position = eye + Vector3.up * 0.55f;
            rig.fillLight.intensity = inBasement ? 5.6f : (inInteriorBox ? 5.2f : 0f);
            rig.fillLight.range = inBasement ? 24f : 26f;
        }

        private void ExitNeutralInspectionMode(Camera camera, NeutralRig rig)
        {
            if (rig == null) return;
            scene.neutralInspectionMode = false;
            camera.useOcclusionCulling = rig.prevOcc;
            RenderSettings.fog = rig.prevFog;
            RenderSettings.ambientMode = rig.prevAmbientMode;
            RenderSettings.ambientSkyColor = rig.prevSky;
            RenderSettings.ambientEquatorColor = rig.prevEquator;
            RenderSettings.ambientGroundColor = rig.prevGround;
            RenderSettings.skybox = rig.prevSkybox;
            RenderSettings.defaultReflectionMode = rig.prevReflMode;
            RenderSettings.customReflectionTexture = rig.prevCustomRefl;
            RenderSettings.reflectionIntensity = rig.prevReflIntensity;
            Shader.SetGlobalFloat("_CtccAtmosQuality", rig.prevAtmosQuality);
            camera.clearFlags = rig.prevClearFlags;
            camera.backgroundColor = rig.prevBg;
            foreach (var (v, en) in rig.volumes) if (v != null) v.enabled = en;
            foreach (var (rp, en) in rig.probes) if (rp != null) rp.enabled = en;
            foreach (var (l, en) in rig.disabledDirLights) if (l != null) l.enabled = en;
            foreach (var (p, en) in rig.particles) if (p != null) p.enabled = en;
            if (rig.horizonRing != null) rig.horizonRing.SetActive(rig.prevHorizonActive);
            RenderSettings.customReflectionTexture = null;
            if (rig.neutralEnvCube != null) { Destroy(rig.neutralEnvCube); rig.neutralEnvCube = null; }
            if (rig.sunObj != null) { Destroy(rig.sunObj); rig.sunObj = null; }
            if (rig.fillObj != null) { Destroy(rig.fillObj); rig.fillObj = null; }
        }

        private void PresentLoc02Layer(Reality layer, bool fullHospital = false)
        {
            var snap = State.Copy();
            snap.layer = layer;
            snap.chapter = fullHospital ? "CH05" : "CH01";
            snap.Remember("CH01-gate-open");
            snap.Remember("CH01-T02");
            if (layer == Reality.B) snap.Remember("CH01-T03");
            if (fullHospital)
            {
                snap.Remember("CH02-G02");
                snap.Remember("CH03-G03");
                snap.Remember("CH04-G04");
            }
            transaction.Present(snap);
            scene.PresentCasework(snap);
            lanDirector?.SyncState(snap);
        }

        private static void PlaceLoc02Camera(Camera camera, Vector3 eye, Vector3 look, float fov)
        {
            camera.fieldOfView = fov;
            camera.farClipPlane = Mathf.Max(camera.farClipPlane, 360f);
            camera.transform.position = eye;
            camera.transform.LookAt(look);
        }

        private static Loc02Shot[] DefaultLoc02Path() => new[]
        {
            S("p0", 4.20f, 1.62f, -7.20f, 1.60f, 1.30f, -3.40f),
            S("p1", 4.10f, 1.62f, -5.10f, 1.50f, 1.25f, -3.30f),
            S("p2", 3.40f, 1.62f, -3.60f, 1.30f, 1.20f, -3.20f),
            S("p3", 3.20f, 1.60f, -2.40f, 1.40f, 1.40f, -3.60f),
            S("p4", 3.60f, 1.62f, -4.80f, 0.90f, 1.45f, -3.00f),
        };
    }
}

#endif
