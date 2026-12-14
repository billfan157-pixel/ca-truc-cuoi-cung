using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC.Editor
{
    /// <summary>
    /// DEC-V49-DIEGETIC-INTERACT-01 — headless contact-sheet renderer for the held-phone interaction.
    /// Renders the REAL DiegeticPhone3D (hand rig, thumb IK, LCD RT, glass, lights) in a bare dark room so the choreography
    /// can be reviewed frame by frame without a full player build:
    ///   Unity.exe -batchmode -projectPath &lt;Prototype&gt; -executeMethod CTCC.Editor.InteractionPreview.RunPhone
    ///             -ctcc-preview-out &lt;dir&gt; [-ctcc-hand-pos x,y,z] [-ctcc-hand-euler x,y,z] [-ctcc-hand-scale s]
    /// (no -quit: the run exits by itself after the last frame.)
    /// </summary>
    public static class InteractionPreview
    {
        private const string OutKey = "ctcc.preview.out";
        private const string Template = "Assets/CTCC/Art/Meshes/";

        [InitializeOnLoadMethod]
        private static void Hook()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(SessionState.GetString(OutKey, "")))
                    PhoneRun.Begin(SessionState.GetString(OutKey, ""));
            };
        }

        public static void RunPhone()
        {
            string dir = Arg("-ctcc-preview-out") ?? Path.Combine(Directory.GetCurrentDirectory(), "output", "phone-preview");
            Directory.CreateDirectory(dir);
            SessionState.SetString(OutKey, Path.GetFullPath(dir));
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        internal static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        internal static Vector3? Vec(string name)
        {
            string s = Arg(name);
            if (string.IsNullOrEmpty(s)) return null;
            var p = s.Split(',');
            if (p.Length != 3) return null;
            return new Vector3(
                float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture),
                float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture));
        }

        private static class PhoneRun
        {
            private static string outDir;
            private static Camera cam;
            private static RenderTexture rt;
            private static DiegeticPhone3D phone;
            private static readonly List<(double at, Action act)> script = new();
            private static int idx;
            private static double t0;
            private static Material wallMat;

            public static void Begin(string dir)
            {
                SessionState.EraseString(OutKey);
                outDir = dir;
                Application.targetFrameRate = 60;
                QualitySettings.vSyncCount = 0;
                try { Setup(); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    Debug.Log("CTCC_PREVIEW_FAIL " + ex.Message);
                    EditorApplication.Exit(2);
                    return;
                }
                t0 = EditorApplication.timeSinceStartup;
                EditorApplication.update += Tick;
            }

            private static Material Lit(string name, Color c, float metal, float smooth)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Metallic", metal);
                m.SetFloat("_Smoothness", smooth);
                return m;
            }

            private static void Setup()
            {
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.020f, 0.030f, 0.030f);
                RenderSettings.fog = false;

                var camGo = new GameObject("PreviewCam") { tag = "MainCamera" };
                cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 66f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 50f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.01f, 0.012f, 0.012f);
                var ud = camGo.AddComponent<UniversalAdditionalCameraData>();
                ud.renderPostProcessing = false;
                rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                camGo.transform.position = new Vector3(0f, 1.6f, 0f);
                camGo.transform.rotation = Quaternion.identity;

                // Back wall 1.6 m ahead (the "corridor" the glow should reach) + floor so the hip pose has context.
                wallMat = Lit("PreviewWall", new Color(0.36f, 0.39f, 0.37f), 0f, 0.15f);
                var wall = GameObject.CreatePrimitive(PrimitiveType.Quad);
                wall.transform.position = new Vector3(0f, 1.6f, 1.6f);
                wall.transform.localScale = new Vector3(6f, 3f, 1f);
                wall.GetComponent<Renderer>().sharedMaterial = wallMat;
                var floor = GameObject.CreatePrimitive(PrimitiveType.Quad);
                floor.transform.position = new Vector3(0f, 0f, 1.5f);
                floor.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                floor.transform.localScale = new Vector3(6f, 6f, 1f);
                floor.GetComponent<Renderer>().sharedMaterial = Lit("PreviewFloor", new Color(0.2f, 0.2f, 0.19f), 0f, 0.35f);

                var phoneTpl = LoadTemplate("CTCC_PROP_MinhPhone.fbx", Remap.Phone);
                var handTpl = LoadTemplate("CTCC_CHR_MinhHand_FP.fbx", Remap.Hand);

                var go = new GameObject("PhoneRig");
                phone = go.AddComponent<DiegeticPhone3D>();
                phone.Initialize(cam, null);
                phone.SetHandTemplate(handTpl);
                var hp = Vec("-ctcc-hand-pos"); if (hp.HasValue) DiegeticPhone3D.PalmTarget = hp.Value;
                var he = Vec("-ctcc-hand-euler"); if (he.HasValue) DiegeticPhone3D.PalmTilt = he.Value;
                string hs = Arg("-ctcc-hand-scale"); if (hs != null) DiegeticPhone3D.HandMountScale = float.Parse(hs, System.Globalization.CultureInfo.InvariantCulture);
                var tr = Vec("-ctcc-thumb-rest"); if (tr.HasValue) DiegeticPhone3D.ThumbRestLocal = tr.Value;

                const string sms1 = "Tôi đang ở viện. Hoãn nhé, cậu đừng vào trong.";
                const string sms2 = "Minh à, dọn kho thanh lý tôi tìm thấy lá thư cũ cô Lan viết cho cậu hồi 2005. 11 giờ tối mai cậu ghé cổng phụ An Sinh lấy trước khi họ san phẳng.";

                // ---- shot script (seconds from start) --------------------------------------------------
                double t = 0.8;
                script.Add((t, () => phone.Open(phoneTpl, null, sms1, sms2, false, false, false, PhoneScreenMode.Inbox, null, null, null)));
                script.Add((t + 0.20, () => Shot("01_raise_mid")));
                script.Add((t + 0.55, () => Shot("02_raise_settle")));
                script.Add((t + 1.60, () => Shot("03_held_idle_dark")));
                script.Add((t + 1.70, () => phone.SetHoveredKeyForPreview(PhoneButtonKind.Ok)));
                script.Add((t + 2.50, () => Shot("04_hover_ok")));
                script.Add((t + 2.55, () => phone.SetHoveredKeyForPreview(PhoneButtonKind.Call)));
                script.Add((t + 3.30, () => Shot("05_hover_call")));
                script.Add((t + 3.35, () => phone.SetHoveredKeyForPreview(PhoneButtonKind.Down)));
                script.Add((t + 4.00, () => Shot("06_hover_down")));
                script.Add((t + 4.05, () => { phone.SetHoveredKeyForPreview(PhoneButtonKind.Ok); phone.PressButton(PhoneButtonKind.Ok); }));
                script.Add((t + 4.10, () => Shot("07_press_ok")));
                script.Add((t + 5.00, () => { phone.SetHoveredKeyForPreview(PhoneButtonKind.None); Shot("08_sms_read"); }));
                script.Add((t + 5.10, () => { RenderSettings.ambientLight = new Color(0.30f, 0.32f, 0.31f); wallMat.SetColor("_BaseColor", new Color(0.55f, 0.57f, 0.54f)); }));
                script.Add((t + 5.80, () => Shot("09_held_bright_room")));
                script.Add((t + 5.90, () => { RenderSettings.ambientLight = new Color(0.020f, 0.030f, 0.030f); phone.Close(); }));
                script.Add((t + 6.05, () => Shot("10_lower_mid")));
                // optional palm-placement sweep: -ctcc-variants "px,py,pz,ex,ey,ez,scale;..." (held pose, then hover Ok)
                string variants = Arg("-ctcc-variants");
                double end = t + 7.00;
                if (!string.IsNullOrEmpty(variants))
                {
                    double vt = t + 7.2;
                    int n = 0;
                    foreach (var v in variants.Split(';'))
                    {
                        var f = v.Split(',');
                        if (f.Length != 7) continue;
                        var ci = System.Globalization.CultureInfo.InvariantCulture;
                        var pos = new Vector3(float.Parse(f[0], ci), float.Parse(f[1], ci), float.Parse(f[2], ci));
                        var eul = new Vector3(float.Parse(f[3], ci), float.Parse(f[4], ci), float.Parse(f[5], ci));
                        float sc = float.Parse(f[6], ci);
                        string tag = "var" + (n++).ToString("00");
                        script.Add((vt, () =>
                        {
                            DiegeticPhone3D.PalmTarget = pos; DiegeticPhone3D.PalmTilt = eul; DiegeticPhone3D.HandMountScale = sc;
                            phone.Open(phoneTpl, null, sms1, sms2, false, false, false, PhoneScreenMode.Inbox, null, null, null);
                        }));
                        script.Add((vt + 1.3, () => Shot(tag)));
                        script.Add((vt + 1.35, () => phone.SetHoveredKeyForPreview(PhoneButtonKind.Ok)));
                        script.Add((vt + 2.2, () => Shot(tag + "_hoverOk")));
                        script.Add((vt + 2.25, () => phone.SetHoveredKeyForPreview(PhoneButtonKind.None)));
                        vt += 2.5;
                    }
                    end = vt + 0.5;
                }
                script.Add((end, () => { Debug.Log("CTCC_PREVIEW_DONE " + outDir); EditorApplication.Exit(0); }));
            }

            private static void Tick()
            {
                double now = EditorApplication.timeSinceStartup - t0;
                while (idx < script.Count && script[idx].at <= now)
                {
                    try { script[idx].act(); }
                    catch (Exception ex) { Debug.LogException(ex); }
                    idx++;
                }
            }

            private static void Shot(string name)
            {
                cam.Render();   // batch-mode play has no Game view; render the target explicitly
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
                RenderTexture.active = prev;
                Debug.Log("CTCC_PREVIEW_SHOT " + name);
            }

            private enum Remap { Phone, Hand }

            private static GameObject LoadTemplate(string file, Remap kind)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Template + file);
                if (asset == null) throw new Exception("Missing asset " + Template + file);
                var inst = UnityEngine.Object.Instantiate(asset);
                inst.name = file;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    var src = r.sharedMaterials;
                    var dst = new Material[src.Length];
                    for (int i = 0; i < src.Length; i++)
                    {
                        string n = (src[i] != null ? src[i].name : "").ToLowerInvariant();
                        if (kind == Remap.Hand)
                            dst[i] = n.Contains("jacket") || n.Contains("sleeve") || n.Contains("cloth") || n.Contains("shirt")
                                ? Lit("PV_Jacket", new Color(0.07f, 0.08f, 0.09f), 0f, 0.25f)
                                : Lit("PV_Skin", new Color(0.55f, 0.37f, 0.28f), 0f, 0.38f);
                        else if (n.Contains("red")) dst[i] = Lit("PV_Red", new Color(0.55f, 0.07f, 0.05f), 0f, 0.5f);
                        else if (n.Contains("metalpaint")) dst[i] = Lit("PV_Green", new Color(0.12f, 0.40f, 0.18f), 0.2f, 0.5f);
                        else if (n.Contains("steel")) dst[i] = Lit("PV_Steel", new Color(0.62f, 0.64f, 0.65f), 0.25f, 0.55f);
                        else if (n.Contains("metalold")) dst[i] = Lit("PV_Old", new Color(0.34f, 0.34f, 0.35f), 0.2f, 0.4f);
                        else if (n.Contains("monitor")) dst[i] = Lit("PV_Screen", new Color(0.02f, 0.03f, 0.03f), 0f, 0.8f);
                        else dst[i] = Lit("PV_Black", new Color(0.035f, 0.035f, 0.04f), 0.1f, 0.5f);
                    }
                    r.sharedMaterials = dst;
                }
                inst.SetActive(false);
                return inst;
            }
        }
    }
}
