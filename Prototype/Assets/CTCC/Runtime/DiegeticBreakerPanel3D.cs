using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-2A): Diegetic 3D Industrial Electrical Breaker Panel for CH04 PZ05.
    /// Stages a physically interactive steel breaker enclosure in front of the player's camera (left 62% viewport)
    /// paired with HospitalUI.ShowInspectSidebar so mouse clicks flip real 3D hinged breaker levers directly while
    /// keeping 100% keyboard/Large Print/InputQA parity.
    /// Features:
    /// - 4 animated Bakelite toggle levers (Hành lang · 1, Kho · 2, Thang · 3, Kỹ thuật · 1)
    /// - Live physical 3D analog ammeter needle (0..4/4 safe arc + >4 red overload slam + spark flash)
    /// - Glowing 3D pilot jewel LEDs per circuit + Morgue/Dry-Cabinet Interlock lamp
    /// </summary>
    public sealed class DiegeticBreakerPanel3D : MonoBehaviour
    {
        private sealed class LeverRig
        {
            public int Bit;
            public string Label;
            public Transform Pivot;
            public Collider HitBox;
            public Renderer LedRenderer;
            public Renderer HandleRenderer;
            public float CurrentAngle;
            public float TargetAngle;
        }

        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Transform stageRoot;
        private Light keyLight;
        private Light sparkLight;
        private Transform ammeterNeedle;
        private Renderer interlockLampRenderer;

        private readonly List<LeverRig> levers = new(4);
        private readonly List<UnityEngine.Object> ownedAssets = new();
        private readonly List<RaycastResult> uiHitsBuf = new(8);

        private Material ledOffMat, ledOnMat, ledOverloadMat, handleNormalMat, handleHoverMat;
        private bool active;
        private bool reducedMotion;
        private bool sharpnessAcquired;
        private int currentMask;
        private int hoveredBit;
        private float needleAngle = -52f;
        private float overloadFlashTimer;
        private Action<int> onToggleBit;

        public bool IsOpen => active;
        public int CurrentMask => currentMask;
        public int HoveredBit => hoveredBit;
        public int LeverCount => levers.Count;
        public float NeedleAngleDegrees => needleAngle;
        public bool InputBlocked { get; set; }

        public void Initialize(Camera camera, EnvironmentalAudio audio)
        {
            eye = camera;
            audioBus = audio;
            BuildRig();
            stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (sparkLight != null) sparkLight.enabled = false;
        }

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        public void Open(int servicePowerMask, Volume activeGrade, Action<int> onToggle)
        {
            if (stageRoot == null) return;
            onToggleBit = onToggle;
            if (!active)
            {
                active = true;
                stageRoot.gameObject.SetActive(true);
                if (keyLight != null) keyLight.enabled = true;
                InspectionSharpnessGuard.Acquire(activeGrade, allowBackgroundSoften: !reducedMotion);
                sharpnessAcquired = true;
            }
            SyncMask(servicePowerMask, instant: false);
        }

        public void SyncMask(int servicePowerMask, bool instant = false)
        {
            currentMask = servicePowerMask;
            bool morgueOn = ChapterFour.MorguePower(currentMask);
            for (int i = 0; i < levers.Count; i++)
            {
                var l = levers[i];
                bool isOn = (currentMask & l.Bit) != 0;
                l.TargetAngle = isOn ? 32f : -32f;
                if (instant)
                {
                    l.CurrentAngle = l.TargetAngle;
                    l.Pivot.localRotation = Quaternion.Euler(l.CurrentAngle, 0f, 0f);
                }
                if (l.LedRenderer != null)
                    l.LedRenderer.sharedMaterial = overloadFlashTimer > 0f ? ledOverloadMat : (isOn ? ledOnMat : ledOffMat);
            }
            if (interlockLampRenderer != null)
                interlockLampRenderer.sharedMaterial = overloadFlashTimer > 0f ? ledOverloadMat : (morgueOn ? ledOnMat : ledOffMat);
            if (instant)
            {
                int load = ChapterFour.TotalLoad(currentMask);
                needleAngle = Mathf.Lerp(-52f, 34f, Mathf.Clamp01(load / 4f));
                if (ammeterNeedle != null)
                    ammeterNeedle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle);
            }
        }

        public void TriggerOverloadFlash()
        {
            overloadFlashTimer = reducedMotion ? 0.25f : 0.78f;
            needleAngle = 56f;
            if (ammeterNeedle != null)
                ammeterNeedle.localRotation = Quaternion.Euler(0f, 0f, -needleAngle);
            SyncMask(0, instant: false);
        }

        public void Close()
        {
            if (!active) return;
            active = false;
            hoveredBit = 0;
            overloadFlashTimer = 0f;
            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (sparkLight != null) sparkLight.enabled = false;
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
        }

        private void OnDestroy()
        {
            Close();
            for (int i = 0; i < ownedAssets.Count; i++)
                if (ownedAssets[i] != null) Destroy(ownedAssets[i]);
            ownedAssets.Clear();
        }

        private void Update()
        {
            if (!active) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // Animate physical hinged breaker levers smoothly
            float leverSpeed = reducedMotion ? 900f : 380f;
            for (int i = 0; i < levers.Count; i++)
            {
                var l = levers[i];
                l.CurrentAngle = Mathf.MoveTowards(l.CurrentAngle, l.TargetAngle, leverSpeed * dt);
                l.Pivot.localRotation = Quaternion.Euler(l.CurrentAngle, 0f, 0f);
            }

            // Animate analog ammeter needle (-52 deg at 0/4 -> +34 deg at 4/4; spikes to +56 on overload)
            int load = ChapterFour.TotalLoad(currentMask);
            float targetNeedle = overloadFlashTimer > 0.35f
                ? 56f
                : Mathf.Lerp(-52f, 34f, Mathf.Clamp01(load / 4f));
            needleAngle = Mathf.Lerp(needleAngle, targetNeedle, reducedMotion ? 1f : Mathf.Clamp01(dt * 12f));
            if (ammeterNeedle != null)
            {
                float jitter = overloadFlashTimer > 0f && !reducedMotion ? Mathf.Sin(Time.unscaledTime * 48f) * 3.5f : 0f;
                ammeterNeedle.localRotation = Quaternion.Euler(0f, 0f, -(needleAngle + jitter));
            }

            if (overloadFlashTimer > 0f)
            {
                overloadFlashTimer = Mathf.Max(0f, overloadFlashTimer - dt);
                if (sparkLight != null)
                {
                    sparkLight.enabled = !reducedMotion && overloadFlashTimer > 0.05f;
                    sparkLight.intensity = 1.6f * (overloadFlashTimer / 0.78f);
                }
                if (overloadFlashTimer <= 0f)
                    SyncMask(currentMask, instant: false);
            }
            else if (sparkLight != null && sparkLight.enabled)
            {
                sparkLight.enabled = false;
            }

            if (InputBlocked || eye == null) return;
            TickMouseInteraction();
        }

        private void TickMouseInteraction()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();

            bool overUi = IsPointerOverUi(pos);
            int nextHover = 0;
            if (!overUi)
            {
                Ray ray = eye.ScreenPointToRay(pos);
                float bestDist = 4.0f;
                for (int i = 0; i < levers.Count; i++)
                {
                    var col = levers[i].HitBox;
                    if (col != null && col.Raycast(ray, out var hit, bestDist))
                    {
                        bestDist = hit.distance;
                        nextHover = levers[i].Bit;
                    }
                }
            }

            if (nextHover != hoveredBit)
            {
                hoveredBit = nextHover;
                for (int i = 0; i < levers.Count; i++)
                {
                    if (levers[i].HandleRenderer != null)
                        levers[i].HandleRenderer.sharedMaterial = levers[i].Bit == hoveredBit ? handleHoverMat : handleNormalMat;
                }
            }

            if (hoveredBit != 0 && mouse.leftButton.wasPressedThisFrame)
            {
                audioBus?.From("latchClick", stageRoot.position, 0.55f);
                onToggleBit?.Invoke(hoveredBit);
            }
        }

        private bool IsPointerOverUi(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es) { position = screenPos };
            uiHitsBuf.Clear();
            es.RaycastAll(ped, uiHitsBuf);
            for (int i = 0; i < uiHitsBuf.Count; i++)
                if (uiHitsBuf[i].gameObject != null && uiHitsBuf[i].gameObject.activeInHierarchy)
                    return true;
            return false;
        }

        private void BuildRig()
        {
            stageRoot = new GameObject("CTCC_DiegeticBreakerPanel3D").transform;
            stageRoot.SetParent(eye.transform, false);
            // Positioned left-of-center to sit cleanly in the unobstructed left 62% viewport next to ShowInspectSidebar
            stageRoot.localPosition = new Vector3(-0.115f, -0.010f, 0.50f);
            stageRoot.localRotation = Quaternion.Euler(4f, 8f, 0f);

            var keyGo = new GameObject("BreakerWorkLamp");
            keyGo.transform.SetParent(eye.transform, false);
            keyGo.transform.localPosition = new Vector3(-0.12f, 0.24f, 0.22f);
            keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 1.65f;
            keyLight.intensity = 0.85f;
            keyLight.color = new Color(1.0f, 0.90f, 0.72f);
            keyLight.shadows = LightShadows.None;

            var sparkGo = new GameObject("BreakerSparkLight");
            sparkGo.transform.SetParent(stageRoot, false);
            sparkGo.transform.localPosition = new Vector3(0f, 0.04f, -0.08f);
            sparkLight = sparkGo.AddComponent<Light>();
            sparkLight.type = LightType.Point;
            sparkLight.range = 1.4f;
            sparkLight.intensity = 0f;
            sparkLight.color = new Color(1.0f, 0.52f, 0.18f);
            sparkLight.shadows = LightShadows.None;

            Material bodyMat = MakeLitMat("PZ05_SteelBody", new Color(0.18f, 0.21f, 0.19f), 0.45f, 0.35f);
            Material recessMat = MakeLitMat("PZ05_InnerChassis", new Color(0.09f, 0.105f, 0.10f), 0.35f, 0.25f);
            Material brassMat = MakeLitMat("PZ05_BrassTrim", new Color(0.56f, 0.46f, 0.26f), 0.72f, 0.55f);
            Material darkIronMat = MakeLitMat("PZ05_CastIron", new Color(0.12f, 0.12f, 0.13f), 0.65f, 0.42f);
            Material hazardMat = MakeLitMat("PZ05_HazardStripe", new Color(0.76f, 0.56f, 0.10f), 0.15f, 0.30f);
            Material needleMat = MakeLitMat("PZ05_NeedleRed", new Color(0.86f, 0.16f, 0.12f), 0.1f, 0.5f, new Color(0.42f, 0.06f, 0.04f));
            handleNormalMat = MakeLitMat("PZ05_BakeliteHandle", new Color(0.14f, 0.11f, 0.10f), 0.15f, 0.52f);
            handleHoverMat = MakeLitMat("PZ05_BakeliteHover", new Color(0.42f, 0.34f, 0.16f), 0.25f, 0.62f, new Color(0.32f, 0.24f, 0.06f));
            ledOffMat = MakeLitMat("PZ05_LedOff", new Color(0.12f, 0.15f, 0.13f), 0.1f, 0.72f);
            ledOnMat = MakeLitMat("PZ05_LedOn", new Color(0.18f, 0.88f, 0.44f), 0.1f, 0.85f, new Color(0.28f, 1.35f, 0.56f));
            ledOverloadMat = MakeLitMat("PZ05_LedOverload", new Color(0.95f, 0.18f, 0.12f), 0.1f, 0.85f, new Color(1.55f, 0.24f, 0.14f));

            // Main riveted industrial cabinet shell
            AddPart("CabinetBack", stageRoot, new Vector3(0f, 0f, 0.025f), new Vector3(0.44f, 0.32f, 0.045f), bodyMat);
            AddPart("InnerBackplate", stageRoot, new Vector3(0f, 0f, 0.002f), new Vector3(0.39f, 0.275f, 0.010f), recessMat);
            AddPart("FrameTop", stageRoot, new Vector3(0f, 0.152f, -0.004f), new Vector3(0.44f, 0.020f, 0.022f), bodyMat);
            AddPart("FrameBot", stageRoot, new Vector3(0f, -0.152f, -0.004f), new Vector3(0.44f, 0.020f, 0.022f), bodyMat);
            AddPart("FrameLeft", stageRoot, new Vector3(-0.210f, 0f, -0.004f), new Vector3(0.022f, 0.305f, 0.022f), bodyMat);
            AddPart("FrameRight", stageRoot, new Vector3(0.210f, 0f, -0.004f), new Vector3(0.022f, 0.305f, 0.022f), bodyMat);
            AddPart("HazardSkirt", stageRoot, new Vector3(0f, -0.130f, -0.004f), new Vector3(0.388f, 0.016f, 0.008f), hazardMat);
            AddPart("DividerRail", stageRoot, new Vector3(0f, 0.022f, -0.006f), new Vector3(0.388f, 0.012f, 0.014f), brassMat);

            // Corner bolts
            foreach (float sx in new[] { -0.195f, 0.195f })
            foreach (float sy in new[] { -0.138f, 0.138f })
                AddPart("Bolt", stageRoot, new Vector3(sx, sy, -0.015f), new Vector3(0.011f, 0.011f, 0.008f), darkIronMat);

            // Top Left: Physical Analog Ammeter Gauge (0..4/4 + red overload zone)
            var meterFrame = AddPart("AmmeterBezel", stageRoot, new Vector3(-0.085f, 0.084f, -0.008f), new Vector3(0.165f, 0.095f, 0.018f), darkIronMat);
            var dialTex = CreateAmmeterDialTexture();
            var dialMat = MakeLitMat("PZ05_DialFace", Color.white, 0.05f, 0.25f, new Color(0.12f, 0.11f, 0.09f));
            dialMat.SetTexture("_BaseMap", dialTex);
            var dialQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            dialQuad.name = "AmmeterDialFace";
            Destroy(dialQuad.GetComponent<Collider>());
            dialQuad.transform.SetParent(meterFrame.transform.parent, false);
            dialQuad.transform.localPosition = new Vector3(-0.085f, 0.084f, -0.0185f);
            dialQuad.transform.localScale = new Vector3(0.148f, 0.078f, 1f);
            dialQuad.GetComponent<Renderer>().sharedMaterial = dialMat;

            var needlePivotGo = new GameObject("AmmeterNeedlePivot");
            needlePivotGo.transform.SetParent(stageRoot, false);
            needlePivotGo.transform.localPosition = new Vector3(-0.085f, 0.056f, -0.021f);
            ammeterNeedle = needlePivotGo.transform;
            AddPart("NeedleBlade", ammeterNeedle, new Vector3(0f, 0.026f, 0f), new Vector3(0.0038f, 0.054f, 0.0022f), needleMat);
            AddPart("NeedleHub", ammeterNeedle, Vector3.zero, new Vector3(0.012f, 0.012f, 0.006f), brassMat);

            // Top Right: Morgue Interlock Indicator Plate & Lamp
            AddPart("InterlockPlate", stageRoot, new Vector3(0.102f, 0.084f, -0.006f), new Vector3(0.145f, 0.084f, 0.010f), darkIronMat);
            var lampOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lampOrb.name = "MorgueInterlockLamp";
            Destroy(lampOrb.GetComponent<Collider>());
            lampOrb.transform.SetParent(stageRoot, false);
            lampOrb.transform.localPosition = new Vector3(0.102f, 0.095f, -0.016f);
            lampOrb.transform.localScale = new Vector3(0.024f, 0.024f, 0.016f);
            interlockLampRenderer = lampOrb.GetComponent<Renderer>();
            interlockLampRenderer.sharedMaterial = ledOffMat;
            AddPart("InterlockBrassBar", stageRoot, new Vector3(0.102f, 0.062f, -0.013f), new Vector3(0.115f, 0.016f, 0.004f), brassMat);

            // Bottom Bay: 4 Physical Hinged Industrial Toggle Breakers
            var specs = new (int bit, string name, float x, int load)[]
            {
                (ChapterFour.Hall, "Hành lang", -0.138f, 1),
                (ChapterFour.Archive, "Kho", -0.046f, 2),
                (ChapterFour.Lift, "Thang", 0.046f, 3),
                (ChapterFour.Service, "Kỹ thuật", 0.138f, 1),
            };

            foreach (var sp in specs)
            {
                AddPart($"BreakerBase_{sp.bit}", stageRoot, new Vector3(sp.x, -0.056f, -0.008f), new Vector3(0.068f, 0.108f, 0.014f), darkIronMat);
                AddPart($"BreakerSlot_{sp.bit}", stageRoot, new Vector3(sp.x, -0.058f, -0.0155f), new Vector3(0.016f, 0.056f, 0.004f), recessMat);
                // Load rating dots engraved on brass tag above each breaker (1, 2, 3, 1 pips!)
                for (int d = 0; d < sp.load; d++)
                {
                    float dx = (d - (sp.load - 1) * 0.5f) * 0.012f;
                    AddPart($"LoadPip_{sp.bit}_{d}", stageRoot, new Vector3(sp.x + dx, -0.100f, -0.017f),
                        new Vector3(0.007f, 0.007f, 0.004f), brassMat);
                }

                // Pilot jewel LED above lever
                var led = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                led.name = $"BreakerLed_{sp.bit}";
                Destroy(led.GetComponent<Collider>());
                led.transform.SetParent(stageRoot, false);
                led.transform.localPosition = new Vector3(sp.x, -0.014f, -0.017f);
                led.transform.localScale = new Vector3(0.013f, 0.013f, 0.010f);
                var ledRend = led.GetComponent<Renderer>();
                ledRend.sharedMaterial = ledOffMat;

                // Hinged lever arm + Bakelite grip handle
                var pivot = new GameObject($"BreakerPivot_{sp.bit}").transform;
                pivot.SetParent(stageRoot, false);
                pivot.localPosition = new Vector3(sp.x, -0.058f, -0.016f);
                AddPart("LeverStem", pivot, new Vector3(0f, 0f, -0.016f), new Vector3(0.008f, 0.010f, 0.032f), brassMat);
                var grip = AddPart("LeverGrip", pivot, new Vector3(0f, 0f, -0.034f), new Vector3(0.032f, 0.014f, 0.016f), handleNormalMat);

                // Generous clickable 3D collider centered on the breaker module
                var hitGo = new GameObject($"BreakerHit_{sp.bit}");
                hitGo.transform.SetParent(stageRoot, false);
                hitGo.transform.localPosition = new Vector3(sp.x, -0.056f, -0.025f);
                var boxCol = hitGo.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(0.072f, 0.115f, 0.055f);

                levers.Add(new LeverRig
                {
                    Bit = sp.bit,
                    Label = sp.name,
                    Pivot = pivot,
                    HitBox = boxCol,
                    LedRenderer = ledRend,
                    HandleRenderer = grip.GetComponent<Renderer>(),
                    CurrentAngle = -32f,
                    TargetAngle = -32f
                });
            }
        }

        private GameObject AddPart(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private Material MakeLitMat(string name, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            ownedAssets.Add(m);
            return m;
        }

        private Texture2D CreateAmmeterDialTexture()
        {
            const int W = 256, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "PZ05_AmmeterDialTex" };
            var px = new Color32[W * H];
            var bg = new Color32(226, 218, 194, 255);
            var safeArc = new Color32(42, 118, 66, 255);
            var warnArc = new Color32(198, 134, 26, 255);
            var redArc = new Color32(188, 34, 28, 255);
            var ink = new Color32(28, 30, 28, 255);

            for (int i = 0; i < px.Length; i++) px[i] = bg;

            float cx = W * 0.5f;
            float cy = 18f;
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 68f || r > 94f) continue;
                    float ang = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; // -60..+60 deg
                    if (ang < -58f || ang > 58f) continue;
                    if (r >= 78f && r <= 89f)
                    {
                        if (ang > 35f) px[y * W + x] = redArc;
                        else if (ang > 14f) px[y * W + x] = warnArc;
                        else px[y * W + x] = safeArc;
                    }
                    // Major ticks for 0, 1, 2, 3, 4, 5(overload)
                    for (int t = 0; t <= 5; t++)
                    {
                        float tickAng = Mathf.Lerp(-52f, 55f, t / 5f);
                        if (Mathf.Abs(ang - tickAng) < 1.35f && r >= 69f && r <= 93f)
                            px[y * W + x] = t == 5 ? redArc : ink;
                    }
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            ownedAssets.Add(tex);
            return tex;
        }
    }
}
