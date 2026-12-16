using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CTCC
{
    public enum PhoneScreenMode
    {
        Inbox = 0,
        ReadPostponeSms = 1,
        ReadAppointmentSms = 2,
        CallingBay = 3
    }

    public enum PhoneButtonKind
    {
        None = 0,
        Up = 1,
        Down = 2,
        Ok = 3,
        SoftLeft = 4,
        Call = 5,
        End = 6,
        Back = 7
    }

    /// <summary>
    /// DEC-V49-DIEGETIC-INTERACT-01 — Minh's 2012 Vietnamese bar-phone as a HELD physical device:
    ///  * Self-calibrates FBX orientation so physical 3D keys, silver bezel, speaker slot & 4x3 T9 pad ALWAYS face -Z
    ///    toward the camera (fixing the legacy 180-deg Y template rotation mismatch).
    ///  * Raise / lower choreography (arc from hip with subtle overshoot & cloth sleeve foley) instead of pop-in.
    ///  * Minh's articulated right hand cradles the lower-right/left edge (0% LCD obstruction); damped CCD thumb
    ///    reaches whichever physical button is hovered or pressed.
    ///  * Authentic 2012 backlit keypad legends (nav arrows, OK, green Call, red End, softkeys, 4x3 T9) glow softly
    ///    in dark rooms and brighten per-key on hover/press with physical inward travel + spring recoil.
    ///  * Live 640x800 on-demand RenderTexture LCD with drawn signal/battery gauges, micro-scanline matrix, glass
    ///    specular smudge overlay, cold-start backlight wake, viewing-angle contrast falloff & real screen spill light.
    /// Gameplay contract is unchanged (Open / PressButton / SyncFlags / Close, Inbox never auto-marks read).
    /// </summary>
    public sealed class DiegeticPhone3D : MonoBehaviour
    {
        private const int OffscreenLayer = 31;

        private enum Phase { Idle, Raising, Held, Lowering }
        private const float RaiseSeconds = 0.48f;
        private const float LowerSeconds = 0.28f;
        private const float ReducedMotionSeconds = 0.10f;

        // Camera-local reading pose (phone centre) and hip raise origin.
        private const float ReadDistanceDefault = 0.205f, ReadDistanceMin = 0.155f, ReadDistanceMax = 0.285f;
        private static readonly Vector3 ReadOffset = new(0.008f, -0.014f, 0f);
        private static readonly Vector3 ReadEuler = new(11f, -4f, 0f);
        private static readonly Vector3 LowPos = new(0.110f, -0.210f, 0.305f);
        private static readonly Vector3 LowEuler = new(52f, 18f, -18f);

        // Hand mount in PHONE local space (+Y up, +X right, -Z front toward camera, +Z back).
        // Palm cradles lower-right rear chassis (+Z), fingers span horizontally leftward (-X) across the rear face
        // and curl cleanly around the OUTER left edge (0mm LCD/bezel overlap!), thumb rests on the right keypad bezel.
        public static Vector3 PalmTarget = new(0.044f, -0.039f, 0.031f);
        public static Vector3 PalmTilt = new(-4f, 14f, 62f);
        public static float HandMountScale = .84f;
        public static Vector3 ThumbRestLocal = new(.019f, -.025f, -.019f);

        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Transform stageRoot;
        private Transform holder;
        private Transform handMount;
        private Light keyLight;
        private Light rimLight;
        private Light screenLight;
        private Light screenSpill;

        private GameObject phoneInst;
        private GameObject handTemplate;
        private GameObject handInst;
        private MinhHandRig handRig;
        private Material screenMat;
        private Material glassMat;
        private readonly List<Material> ownedMats = new(24);
        private readonly List<Texture2D> ownedTexs = new(16);
        private readonly List<(Material mat, Color tint, float baseGlow)> numericKeyMats = new(12);
        private Renderer screenRenderer;
        private RenderTexture lcdRt;
        private GameObject lcdStageRoot;
        private Camera lcdCam;
        private Font uiFont, uiBold;
        private static Texture2D smudgeTexture;
        private static Sprite cachedVignette;
        private static Sprite cachedScanlineGrid;

        // Live LCD uGUI widgets (rendered on demand into lcdRt)
        private Text lcdClock, lcdHeader, lcdCounter, lcdSoftL, lcdSoftMid, lcdSoftR;
        private GameObject lcdInboxGroup, lcdReaderGroup, lcdCallGroup;
        private Image lcdRow0Bg, lcdRow1Bg, lcdRow0Bar, lcdRow1Bar;
        private Text lcdRow0Title, lcdRow0Sub, lcdRow1Title, lcdRow1Sub;
        private Text lcdReaderSender, lcdReaderTime, lcdReaderBody;
        private Text lcdCallStatus, lcdCallName, lcdCallSub, lcdCallRings;

        // Clickable physical 3D keypad buttons
        private struct KeyInfo
        {
            public PhoneButtonKind Kind;
            public Transform Tf;
            public Vector3 RestPos;
            public Vector3 InwardDir;
            public string Label;
            public Material Mat;
            public Material LegendMat;
            public Color GlowTint;
            public float Glow;
        }
        private readonly Dictionary<Collider, KeyInfo> keyButtons = new();
        private readonly List<Collider> keyOrder = new(8);
        private readonly Dictionary<PhoneButtonKind, float> pressTimers = new();
        private readonly List<PhoneButtonKind> pressedKeysBuf = new(8);
        private PhoneButtonKind lastPressed = PhoneButtonKind.None;

        private bool active;
        private bool reducedMotion;
        private bool sharpnessAcquired;
        private bool nearClipAdjusted;
        private float savedNearClip = 0.1f;
        private int openedFrame = -1;
        private float zoom = ReadDistanceDefault, zoomTarget = ReadDistanceDefault;
        private bool lmbDown, lmbDragging;
        private Vector2 lmbStart;
        private PhoneButtonKind hoveredKey;

        // Choreography + feel state
        private Phase phase = Phase.Idle;
        private float phaseT;
        private float clock;
        private float wake;
        private float refreshDip;
        private float roomComp = 1f, roomTimer;
        private float dragYaw, dragPitch;
        private Vector2 pointerNorm, pointerNormVel;
        private float nudgeZ, nudgeZVel, nudgePitch, nudgePitchVel;
        private Vector3 thumbTargetLocal = ThumbRestLocal, thumbTargetVel;
        private Vector3 neutralHandPosition;
        private Quaternion neutralHandRotation;
        private float thumbWeight;
        private float lowerFromPose = 1f;

        private PhoneScreenMode screenMode = PhoneScreenMode.Inbox;
        private int inboxCursor;
        private bool readPostponeFlag;
        private bool readApptFlag;
        private bool calledBayFlag;
        private float callAnimTimer;
        private bool callFinishedNoAnswer;
        private string smsPostponeText = "";
        private string smsApptText = "";
        private Action<PhoneScreenMode> onScreenEntered;
        private Action onDialBay;
        private Action onCloseRequested;

        public bool IsOpen => active;
        public bool IsRaised => active && phase == Phase.Held;
        public PhoneScreenMode CurrentScreen => screenMode;
        public int InboxCursor => inboxCursor;
        public PhoneButtonKind HoveredKey => hoveredKey;
        public bool IsDragging => lmbDragging;
        public bool InputBlocked { get; set; }
        /// <summary>0..1 effective LCD backlight (wake x viewing angle x refresh dip). Exposed for QA.</summary>
        public float ScreenBrightness { get; private set; }

        public void Initialize(Camera camera, EnvironmentalAudio audio)
        {
            eye = camera;
            audioBus = audio;
            uiFont = Resources.Load<Font>("CTCC/BeVietnamPro-Regular");
            uiBold = Resources.Load<Font>("CTCC/BeVietnamPro-SemiBold");

            if (eye != null) eye.cullingMask &= ~(1 << OffscreenLayer);

            stageRoot = new GameObject("CTCC_DiegeticPhone3D").transform;
            stageRoot.SetParent(eye.transform, false);
            stageRoot.localPosition = new Vector3(ReadOffset.x, ReadOffset.y, ReadDistanceDefault);

            holder = new GameObject("PhoneHolder").transform;
            holder.SetParent(stageRoot, false);

            handMount = new GameObject("PhoneHandMount").transform;
            handMount.SetParent(holder, false);
            ApplyHandMount();

            var kGo = new GameObject("PhoneKeyLight");
            kGo.transform.SetParent(eye.transform, false);
            kGo.transform.localPosition = new Vector3(0.22f, 0.24f, 0.02f);
            keyLight = kGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 1.4f;
            keyLight.intensity = 0.34f;
            keyLight.color = new Color(0.92f, 0.96f, 0.94f);
            keyLight.shadows = LightShadows.None;

            var rGo = new GameObject("PhoneRimLight");
            rGo.transform.SetParent(eye.transform, false);
            rGo.transform.localPosition = new Vector3(-0.24f, -0.04f, 0.28f);
            rimLight = rGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.range = 1.3f;
            rimLight.intensity = 0.20f;
            rimLight.color = new Color(0.66f, 0.86f, 0.90f);
            rimLight.shadows = LightShadows.None;

            // Tight teal screen light offset toward the thumb/fingers (avoids specular glare hotspot on flat bezel)
            var sGo = new GameObject("PhoneScreenGlow");
            sGo.transform.SetParent(holder, false);
            sGo.transform.localPosition = new Vector3(0.016f, 0.018f, -0.068f);
            screenLight = sGo.AddComponent<Light>();
            screenLight.type = LightType.Point;
            screenLight.range = 0.36f;
            screenLight.intensity = 0f;
            screenLight.color = new Color(0.48f, 0.96f, 0.82f);
            screenLight.shadows = LightShadows.None;

            // Soft teal environmental spill lighting Minh's sleeve & nearby hospital surfaces in pitch-black R rooms
            var spGo = new GameObject("PhoneScreenSpill");
            spGo.transform.SetParent(stageRoot, false);
            spGo.transform.localPosition = new Vector3(0f, 0.01f, -0.105f);
            screenSpill = spGo.AddComponent<Light>();
            screenSpill.type = LightType.Point;
            screenSpill.range = 1.45f;
            screenSpill.intensity = 0f;
            screenSpill.color = new Color(0.42f, 0.90f, 0.78f);
            screenSpill.shadows = LightShadows.None;

            BuildOffscreenLcdCanvas();
            stageRoot.gameObject.SetActive(false);
            keyLight.enabled = false;
            rimLight.enabled = false;
            screenLight.enabled = false;
            screenSpill.enabled = false;
        }

        public void ApplyHandMount()
        {
            if (handMount == null) return;
            handMount.localPosition = PalmTarget;
            handMount.localRotation = Quaternion.Euler(PalmTilt);
            handMount.localScale = Vector3.one * HandMountScale;
        }

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        /// <summary>Minh's articulated first-person right hand (InspectTemplate "MINH_HAND").</summary>
        public void SetHandTemplate(GameObject template) => handTemplate = template;

        public void Open(
            GameObject template,
            Volume activeGrade,
            string postponeCopy,
            string apptCopy,
            bool readPostpone,
            bool readAppt,
            bool calledBay,
            PhoneScreenMode startScreen,
            Action<PhoneScreenMode> onEnterScreen,
            Action onDial,
            Action onClose)
        {
            Close(immediate: true);
            active = true;
            openedFrame = Time.frameCount;
            smsPostponeText = postponeCopy ?? "";
            smsApptText = apptCopy ?? "";
            readPostponeFlag = readPostpone;
            readApptFlag = readAppt;
            calledBayFlag = calledBay;
            screenMode = startScreen;
            inboxCursor = startScreen == PhoneScreenMode.ReadAppointmentSms ? 1 : 0;
            callAnimTimer = 0f;
            callFinishedNoAnswer = false;
            zoom = zoomTarget = ReadDistanceDefault;
            dragYaw = dragPitch = 0f;
            pointerNorm = pointerNormVel = Vector2.zero;
            nudgeZ = nudgeZVel = nudgePitch = nudgePitchVel = 0f;
            thumbTargetLocal = ThumbRestLocal;
            thumbTargetVel = Vector3.zero;
            thumbWeight = 0f;
            lmbDown = lmbDragging = false;
            hoveredKey = PhoneButtonKind.None;
            lastPressed = PhoneButtonKind.None;
            onScreenEntered = onEnterScreen;
            onDialBay = onDial;
            onCloseRequested = onClose;
            ApplyHandMount();

            BuildPhoneModel(template);
            BuildHand();

            // Hand-held devices live inside ~0.45 m: early, deep bokeh for the world behind, zero blur on phone + hand.
            InspectionSharpnessGuard.Acquire(activeGrade, !reducedMotion, 0.85f, 2.75f, 0.88f);
            sharpnessAcquired = true;

            if (eye != null && !nearClipAdjusted)
            {
                savedNearClip = eye.nearClipPlane;
                eye.nearClipPlane = Mathf.Min(savedNearClip, 0.025f);
                nearClipAdjusted = true;
            }

            phase = Phase.Raising;
            phaseT = 0f;
            wake = 0f;
            refreshDip = 0f;
            roomTimer = 0f;
            lowerFromPose = 1f;

            stageRoot.gameObject.SetActive(true);
            keyLight.enabled = true;
            rimLight.enabled = true;
            screenLight.enabled = true;
            screenSpill.enabled = true;
            PlayFoley("clothRustle", 0.34f, 0.18f);

            RefreshLcd(silent: true);
            ApplyTransforms(0f);
        }

        public void SyncFlags(bool readPostpone, bool readAppt, bool calledBay)
        {
            readPostponeFlag = readPostpone;
            readApptFlag = readAppt;
            calledBayFlag = calledBay;
            if (active) RefreshLcd();
        }

        public void PressButton(PhoneButtonKind kind)
        {
            if (!active || InputBlocked || kind == PhoneButtonKind.None) return;
            // Responsive input: pressing a button mid-raise wakes the LCD & snaps settle smoothly (also keeps QA shots crisp).
            if (phase == Phase.Raising)
            {
                phase = Phase.Held;
                phaseT = 0f;
                wake = 1f;
                ApplyTransforms(0.016f);
            }

            pressTimers[kind] = 0.14f;
            lastPressed = kind;
            KickPhone(kind);
            PlayKeyFoley(kind);

            switch (kind)
            {
                case PhoneButtonKind.Up:
                    if (screenMode == PhoneScreenMode.Inbox)
                    {
                        inboxCursor = (inboxCursor + 1) % 2;
                        RefreshLcd();
                    }
                    break;
                case PhoneButtonKind.Down:
                    if (screenMode == PhoneScreenMode.Inbox)
                    {
                        inboxCursor = (inboxCursor + 1) % 2;
                        RefreshLcd();
                    }
                    break;
                case PhoneButtonKind.Ok:
                case PhoneButtonKind.SoftLeft:
                    if (screenMode == PhoneScreenMode.Inbox)
                    {
                        screenMode = inboxCursor == 0 ? PhoneScreenMode.ReadPostponeSms : PhoneScreenMode.ReadAppointmentSms;
                        RefreshLcd();
                        onScreenEntered?.Invoke(screenMode);
                    }
                    else if (screenMode is (PhoneScreenMode.ReadPostponeSms or PhoneScreenMode.ReadAppointmentSms))
                    {
                        StartCallOnPhone();
                    }
                    else if (screenMode == PhoneScreenMode.CallingBay && callFinishedNoAnswer)
                    {
                        StartCallOnPhone();
                    }
                    break;
                case PhoneButtonKind.Call:
                    StartCallOnPhone();
                    break;
                case PhoneButtonKind.Back:
                    if (screenMode != PhoneScreenMode.Inbox)
                    {
                        screenMode = PhoneScreenMode.Inbox;
                        callAnimTimer = 0f;
                        RefreshLcd();
                    }
                    else
                    {
                        onCloseRequested?.Invoke();
                    }
                    break;
                case PhoneButtonKind.End:
                    if (screenMode == PhoneScreenMode.CallingBay)
                    {
                        screenMode = PhoneScreenMode.Inbox;
                        callAnimTimer = 0f;
                        RefreshLcd();
                    }
                    else
                    {
                        onCloseRequested?.Invoke();
                    }
                    break;
            }
        }

        private void StartCallOnPhone()
        {
            screenMode = PhoneScreenMode.CallingBay;
            callAnimTimer = 0.01f;
            callFinishedNoAnswer = false;
            RefreshLcd();
            onDialBay?.Invoke();
        }

        public void Close(bool immediate = false)
        {
            bool wasActive = active;
            active = false;
            keyButtons.Clear();
            keyOrder.Clear();
            pressTimers.Clear();
            numericKeyMats.Clear();
            onScreenEntered = null;
            onDialBay = null;
            onCloseRequested = null;
            hoveredKey = PhoneButtonKind.None;
            lmbDown = lmbDragging = false;
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
            if (nearClipAdjusted)
            {
                if (eye != null) eye.nearClipPlane = savedNearClip;
                nearClipAdjusted = false;
            }

            if (!immediate && wasActive && !reducedMotion && phoneInst != null && stageRoot != null && stageRoot.gameObject.activeSelf)
            {
                lowerFromPose = CurrentPoseBlend();
                phase = Phase.Lowering;
                phaseT = 0f;
                PlayFoley("clothRustle", 0.26f, 0.16f);
                return;
            }
            TeardownVisuals();
        }

        private void TeardownVisuals()
        {
            phase = Phase.Idle;
            phaseT = 0f;
            if (handInst != null) { Destroy(handInst); handInst = null; handRig = null; }
            if (phoneInst != null) { Destroy(phoneInst); phoneInst = null; }
            if (screenMat != null) { Destroy(screenMat); screenMat = null; }
            if (glassMat != null) { Destroy(glassMat); glassMat = null; }
            for (int i = 0; i < ownedMats.Count; i++)
                if (ownedMats[i] != null) Destroy(ownedMats[i]);
            ownedMats.Clear();
            for (int i = 0; i < ownedTexs.Count; i++)
                if (ownedTexs[i] != null) Destroy(ownedTexs[i]);
            ownedTexs.Clear();
            numericKeyMats.Clear();
            screenRenderer = null;
            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (rimLight != null) rimLight.enabled = false;
            if (screenLight != null) { screenLight.intensity = 0f; screenLight.enabled = false; }
            if (screenSpill != null) { screenSpill.intensity = 0f; screenSpill.enabled = false; }
            ScreenBrightness = 0f;
        }

        public void ProjectHotspots(List<ProjectedHotspot3D> output)
        {
            output.Clear();
            if (!active || eye == null || hoveredKey == PhoneButtonKind.None) return;
            foreach (var kv in keyButtons)
            {
                var col = kv.Key;
                if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) continue;
                var info = kv.Value;
                if (info.Kind != hoveredKey) continue;
                Vector3 sp = eye.WorldToScreenPoint(col.bounds.center);
                if (sp.z <= 0.05f) continue;
                string lbl = info.Kind switch
                {
                    PhoneButtonKind.Up => "Lên",
                    PhoneButtonKind.Down => "Xuống",
                    PhoneButtonKind.Ok => screenMode == PhoneScreenMode.Inbox ? "Đọc tin nhắn" : "Gọi chú Bảy",
                    PhoneButtonKind.SoftLeft => screenMode == PhoneScreenMode.Inbox ? "Đọc tin nhắn" : "Gọi chú Bảy",
                    PhoneButtonKind.Call => "Gọi chú Bảy",
                    PhoneButtonKind.Back => screenMode == PhoneScreenMode.Inbox ? "Cất máy" : "Quay lại",
                    PhoneButtonKind.End => screenMode == PhoneScreenMode.CallingBay ? "Ngắt gọi" : "Cất máy",
                    _ => info.Label
                };
                output.Add(new ProjectedHotspot3D("PHONE_" + info.Kind, lbl, sp, true, false));
                break;
            }
        }

        // ------------------------------------------------------------------------------------------------
        // Model / backlit keypad / hand construction
        // ------------------------------------------------------------------------------------------------

        private void BuildPhoneModel(GameObject template)
        {
            keyButtons.Clear();
            keyOrder.Clear();
            numericKeyMats.Clear();
            if (template == null) return;

            phoneInst = Instantiate(template, holder, false);
            phoneInst.name = "DiegeticPhone3DInstance";
            phoneInst.SetActive(true);
            phoneInst.transform.localPosition = Vector3.zero;
            phoneInst.transform.localRotation = Quaternion.identity;
            phoneInst.transform.localScale = Vector3.one;
            foreach (var c in phoneInst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in phoneInst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            // Self-calibrate FBX front orientation!
            // PlaceBlenderModel templates store a 180-deg Y rotation on the root wrapper while the FBX child's keys face +Z.
            // Resetting phoneInst.localRotation to identity previously flipped the entire keypad onto the BACK (+Z) of the phone!
            // Measure PhoneKeyOk's actual Z in holder space and flip ONLY the FBX mesh child if keys face +Z.
            Transform keyOkProbe = FindPart(phoneInst.transform, "PhoneKeyOk") ?? FindPart(phoneInst.transform, "PhoneKeyUp");
            if (keyOkProbe != null)
            {
                var probeRend = keyOkProbe.GetComponentInChildren<Renderer>(true);
                Vector3 probeCenterWorld = probeRend != null ? probeRend.bounds.center : keyOkProbe.position;
                float probeZ = holder.InverseTransformPoint(probeCenterWorld).z;
                if (probeZ > 0.0005f)
                {
                    // Find the direct child of phoneInst that owns keyOkProbe (the FBX mesh root) and rotate it 180° Y;
                    // if keyOkProbe IS a direct child (raw FBX template), rotate phoneInst itself.
                    Transform meshRoot = keyOkProbe;
                    while (meshRoot.parent != null && meshRoot.parent != phoneInst.transform)
                        meshRoot = meshRoot.parent;

                    if (meshRoot == keyOkProbe)
                    {
                        // Raw FBX root: rotate phoneInst itself, then detach/re-orient any PhoneScreenFace if present
                        phoneInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                    else
                    {
                        meshRoot.localRotation = Quaternion.Euler(0f, 180f, 0f) * meshRoot.localRotation;
                    }
                }
            }

            // Ensure PhoneScreenFace lives directly under holder's upright phone frame (-Z facing camera, 0.6mm clear of backing)
            Transform oldScreen = FindPart(phoneInst.transform, "PhoneScreenFace");
            if (oldScreen != null) oldScreen.gameObject.SetActive(false);

            var screenGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screenGo.name = "PhoneScreenFaceLive";
            var qc = screenGo.GetComponent<Collider>();
            if (qc != null) Destroy(qc);
            screenGo.transform.SetParent(holder, false);
            screenGo.transform.localPosition = new Vector3(0f, 0.023f, -0.0086f);
            screenGo.transform.localRotation = Quaternion.identity; // Unity Quad front faces -Z (toward camera)
            screenGo.transform.localScale = new Vector3(0.0415f, 0.0512f, 1f);
            // Attach to phoneInst wrapper cleanly by creating an unrotated face container parented to phoneInst?
            // Keeping screenGo parented to phoneInst at upright local coordinates requires compensating phoneInst rotation:
            screenGo.transform.SetParent(phoneInst.transform, true);

            screenRenderer = screenGo.GetComponent<Renderer>();
            if (screenRenderer != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Universal Render Pipeline/Unlit")
                             ?? Shader.Find("Sprites/Default");
                screenMat = new Material(shader) { name = "DiegeticPhoneLiveLcdMat" };
                screenMat.SetTexture("_BaseMap", lcdRt);
                screenMat.SetColor("_BaseColor", new Color(0.28f, 0.34f, 0.32f, 1f));
                screenMat.SetFloat("_Metallic", 0f);
                screenMat.SetFloat("_Smoothness", 0.24f);
                screenMat.SetTexture("_EmissionMap", lcdRt);
                screenMat.SetColor("_EmissionColor", Color.black);
                screenMat.EnableKeyword("_EMISSION");
                screenMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                screenRenderer.sharedMaterial = screenMat;
                screenRenderer.shadowCastingMode = ShadowCastingMode.Off;
                BuildGlass(screenGo.transform);
            }

            // Bind physically clickable 3D control buttons with color-coded backlit tint + crisp diegetic keycap glyphs!
            BindKey(phoneInst.transform, "PhoneKeyUp", PhoneButtonKind.Up, "Lên", new Color(0.45f, 0.96f, 0.84f), KeyGlyphKind.Up);
            BindKey(phoneInst.transform, "PhoneKeyDown", PhoneButtonKind.Down, "Xuống", new Color(0.45f, 0.96f, 0.84f), KeyGlyphKind.Down);
            BindKey(phoneInst.transform, "PhoneKeyOk", PhoneButtonKind.Ok, "Chọn / Đọc", new Color(0.68f, 1.00f, 0.86f), KeyGlyphKind.Ok);
            BindKey(phoneInst.transform, "PhoneKeySoftL", PhoneButtonKind.SoftLeft, "Đọc", new Color(0.48f, 0.95f, 0.84f), KeyGlyphKind.Dash);
            BindKey(phoneInst.transform, "PhoneKeyCall", PhoneButtonKind.Call, "Gọi chú Bảy", new Color(0.26f, 0.98f, 0.46f), KeyGlyphKind.Call);
            BindKey(phoneInst.transform, "PhoneKeyEnd", PhoneButtonKind.End, "Kết thúc / Cất máy", new Color(0.98f, 0.28f, 0.24f), KeyGlyphKind.End);
            BindKey(phoneInst.transform, "PhoneKeyBack", PhoneButtonKind.Back, "Quay lại", new Color(0.48f, 0.95f, 0.84f), KeyGlyphKind.Back);

            // Subtle backlit numeric T9 keypad glow (authentic 2012 Nokia/feature phone backlit keys in dark rooms!)
            BuildT9BacklightStrip(phoneInst.transform);
        }

        private static Material CreateBacklitOverlayMat(string matName, Texture2D tex, Color initialColor, int queue)
        {
            // Sprites/Default is guaranteed included in standalone URP builds with straight-alpha transparency
            // (unlike URP/Unlit which can be stripped -> silent Sprites/Default fallback ignoring _BaseMap/_BaseColor!).
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            var m = new Material(shader) { name = matName };
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            SetOverlayColor(m, initialColor);
            m.renderQueue = queue;
            return m;
        }

        private static void SetOverlayColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }

        private void BuildT9BacklightStrip(Transform root)
        {
            // Single high-res 512x384 authentic 2012 Nokia backlit 4x3 T9 keypad (digits + ABC..WXYZ + tactile key pads)
            // rendered via guaranteed alpha-blended Sprites/Default (zero solid-white fallback rectangle!).
            var tex = BuildT9OverlayTexture();
            ownedTexs.Add(tex);
            var m = CreateBacklitOverlayMat("DiegeticPhoneT9LegendsMat", tex, Color.clear, 3005);
            ownedMats.Add(m);
            numericKeyMats.Add((m, new Color(0.68f, 0.98f, 0.90f, 0.95f), 0.88f));

            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "PhoneT9BacklightLegends";
            var qc = q.GetComponent<Collider>();
            if (qc != null) Destroy(qc);
            q.transform.SetParent(holder, false);
            // T9 grid in Blender: col x in [-0.0145, +0.0145] (span 0.0405m), row z in [-0.027, -0.0522] (center -0.0396, span 0.0314m), front face at z = -0.0087
            q.transform.localPosition = new Vector3(0f, -0.0396f, -0.0091f);
            q.transform.localRotation = Quaternion.identity;
            q.transform.localScale = new Vector3(0.0412f, 0.0324f, 1f);
            q.transform.SetParent(root, true);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildGlass(Transform screenFace)
        {
            var glassGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glassGo.name = "PhoneScreenGlass";
            var gc = glassGo.GetComponent<Collider>();
            if (gc != null) Destroy(gc);
            glassGo.transform.SetParent(holder, false);
            glassGo.transform.localPosition = new Vector3(0f, 0.023f, -0.0091f);
            glassGo.transform.localRotation = Quaternion.identity;
            glassGo.transform.localScale = new Vector3(0.0430f, 0.0525f, 1f);
            glassGo.transform.SetParent(phoneInst.transform, true);

            var gr = glassGo.GetComponent<Renderer>();
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (gr == null || lit == null) { Destroy(glassGo); return; }

            glassMat = new Material(lit) { name = "DiegeticPhoneGlassMat" };
            glassMat.SetFloat("_Surface", 1f);
            glassMat.SetFloat("_Blend", 0f);
            glassMat.SetFloat("_ZWrite", 0f);
            glassMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glassMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glassMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glassMat.SetOverrideTag("RenderType", "Transparent");
            glassMat.renderQueue = 3002;
            glassMat.SetTexture("_BaseMap", GetSmudgeTexture());
            glassMat.SetColor("_BaseColor", new Color(0.92f, 0.96f, 1f, 0.72f));
            glassMat.SetFloat("_Metallic", 0f);
            glassMat.SetFloat("_Smoothness", 0.90f);
            glassMat.SetFloat("_SpecularHighlights", 1f);
            glassMat.SetFloat("_EnvironmentReflections", 1f);
            gr.sharedMaterial = glassMat;
            gr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Texture2D GetSmudgeTexture()
        {
            if (smudgeTexture != null) return smudgeTexture;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, false)
            {
                name = "CTCC_PhoneGlassSmudge",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    float broad = Mathf.PerlinNoise(u * 2.6f + 3.1f, v * 2.6f + 7.4f);
                    float fine = Mathf.PerlinNoise(u * 9f + 1.7f, v * 9f + 5.3f);
                    float streak = Mathf.PerlinNoise(u * 1.4f + v * 3.2f, v * 1.1f + 9.2f);
                    float a = 0.014f + 0.090f * Mathf.Pow(Mathf.Clamp01(broad * 0.75f + fine * 0.25f - 0.40f) * 2.3f, 1.8f) * (0.55f + 0.45f * streak);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            smudgeTexture = tex;
            return tex;
        }

        private void BuildHand()
        {
            if (handInst != null) { Destroy(handInst); handInst = null; handRig = null; }
            if (handTemplate == null || handMount == null) return;
            handInst = Instantiate(handTemplate, handMount, false);
            handInst.name = "PhoneHeldHand_FP";
            handInst.SetActive(true);
            handInst.transform.localPosition = Vector3.zero;
            handInst.transform.localRotation = Quaternion.identity;
            handInst.transform.localScale = Vector3.one;
            foreach (var c in handInst.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in handInst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            handRig = MinhHandRig.Bind(handInst.transform);
            if (handRig == null || !handRig.IsValid) { handRig = null; return; }
            handRig.ApplyPose(MinhHandPose.PhoneHold, 0f);
            CalibrateHandToPhone();
        }

        private void CalibrateHandToPhone()
        {
            var r = handRig;
            if (r == null || r.Hand == null || r.Middle[0] == null || r.Index[0] == null || r.Pinky[0] == null || r.Ring[0] == null) return;
            Transform root = handInst.transform;
            Vector3 L(Transform t) => root.InverseTransformPoint(t.position);
            Vector3 wrist = L(r.Hand);
            Vector3 fingers = (L(r.Middle[0]) - wrist).normalized;
            Vector3 radial = (L(r.Index[0]) - L(r.Pinky[0])).normalized;
            Vector3 normal = Vector3.Cross(fingers, radial).normalized;
            if (normal.sqrMagnitude < 0.5f) return;
            Quaternion frameLocal = Quaternion.LookRotation(fingers, normal);
            Quaternion frameTarget = Quaternion.LookRotation(Vector3.up, Vector3.back);
            Quaternion q = frameTarget * Quaternion.Inverse(frameLocal);
            Vector3 palmCentre = (wrist + (L(r.Index[0]) + L(r.Middle[0]) + L(r.Ring[0]) + L(r.Pinky[0])) * 0.25f) * 0.5f;
            neutralHandRotation = handInst.transform.localRotation = q;
            neutralHandPosition = handInst.transform.localPosition = -(q * palmCentre);
        }

        private enum KeyGlyphKind { Up, Down, Ok, Dash, Call, End, Back }

        private void BindKey(Transform root, string partName, PhoneButtonKind kind, string label, Color glowTint, KeyGlyphKind glyph)
        {
            var tf = FindPart(root, partName);
            if (tf == null) return;
            var mf = tf.GetComponentInChildren<MeshFilter>(true);
            var host = mf != null ? mf.gameObject : tf.gameObject;
            var col = host.GetComponent<BoxCollider>();
            if (col == null) col = host.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.enabled = true;
            col.size = new Vector3(
                Mathf.Max(col.size.x, 0.0115f),
                Mathf.Max(col.size.y, 0.0055f),
                Mathf.Max(col.size.z, 0.0065f));

            Material keyMat = null;
            var rend = host.GetComponent<Renderer>();
            if (rend != null)
            {
                keyMat = rend.material;
                // Keep non-colored navigation/softkey caps sleek dark gunmetal so glowing cyan backlit glyphs pop cleanly
                if (kind is (PhoneButtonKind.SoftLeft or PhoneButtonKind.Up or PhoneButtonKind.Down or PhoneButtonKind.Back))
                {
                    if (keyMat.HasProperty("_BaseColor")) keyMat.SetColor("_BaseColor", new Color(0.14f, 0.18f, 0.19f, 1f));
                    if (keyMat.HasProperty("_Color")) keyMat.SetColor("_Color", new Color(0.14f, 0.18f, 0.19f, 1f));
                    if (keyMat.HasProperty("_Smoothness")) keyMat.SetFloat("_Smoothness", 0.34f);
                }
                keyMat.EnableKeyword("_EMISSION");
                keyMat.SetColor("_EmissionColor", Color.black);
                ownedMats.Add(keyMat);
            }

            // Mount a crisp diegetic backlit icon right on the front face of this physical 3D keycap (moves WITH key travel!)
            Material legendMat = null;
            if (rend != null)
            {
                var b = rend.bounds;
                Vector3 centerH = holder.InverseTransformPoint(b.center);
                Vector3 minH = holder.InverseTransformPoint(b.min);
                Vector3 maxH = holder.InverseTransformPoint(b.max);
                float frontZ = Mathf.Min(minH.z, maxH.z) - 0.00035f;
                float w = Mathf.Clamp(Mathf.Abs(maxH.x - minH.x) * 0.78f, 0.0055f, 0.0115f);
                float h = Mathf.Clamp(Mathf.Abs(maxH.y - minH.y) * 0.78f, 0.0036f, 0.0068f);

                var tex = BuildKeyGlyphTexture(glyph);
                ownedTexs.Add(tex);
                legendMat = CreateBacklitOverlayMat("DiegeticPhoneKeyGlyph_" + kind, tex, glowTint, 3006);
                ownedMats.Add(legendMat);

                var lg = GameObject.CreatePrimitive(PrimitiveType.Quad);
                lg.name = "KeyGlyph_" + kind;
                var lcol = lg.GetComponent<Collider>();
                if (lcol != null) Destroy(lcol);
                lg.transform.SetParent(holder, false);
                lg.transform.localPosition = new Vector3(centerH.x, centerH.y, frontZ);
                lg.transform.localRotation = Quaternion.identity;
                lg.transform.localScale = new Vector3(w, h, 1f);
                lg.transform.SetParent(tf, true); // Follows key inward travel automatically!
                var lmr = lg.GetComponent<MeshRenderer>();
                lmr.sharedMaterial = legendMat;
                lmr.shadowCastingMode = ShadowCastingMode.Off;
            }

            Vector3 inwardDir = tf.parent != null ? tf.parent.InverseTransformDirection(holder.forward).normalized : Vector3.forward;
            keyButtons[col] = new KeyInfo
            {
                Kind = kind,
                Tf = tf,
                RestPos = tf.localPosition,
                InwardDir = inwardDir,
                Label = label,
                Mat = keyMat,
                LegendMat = legendMat,
                GlowTint = glowTint
            };
            keyOrder.Add(col);
        }

        private static Texture2D BuildKeyGlyphTexture(KeyGlyphKind glyph)
        {
            const int w = 64, h = 40;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "KeyGlyph_" + glyph,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[w * h];

            void Plot(int x, int y, float a = 1f)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                byte ba = (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255);
                if (ba > px[y * w + x].a) px[y * w + x] = new Color32(255, 255, 255, ba);
            }
            void Line(float x0, float y0, float x1, float y1, float r = 2.2f)
            {
                Vector2 a = new(x0, y0), b = new(x1, y1), ab = b - a;
                float len2 = Mathf.Max(0.01f, ab.sqrMagnitude);
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Vector2 p = new(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        float d = (p - (a + ab * t)).magnitude;
                        if (d <= r + 1f) Plot(x, y, Mathf.Clamp01(r + 0.6f - d));
                    }
            }
            void Circle(float cx, float cy, float rOuter, float rInner = 0f)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        if (d <= rOuter + 1f && d >= rInner - 1f)
                        {
                            float aOut = Mathf.Clamp01(rOuter + 0.5f - d);
                            float aIn = rInner > 0f ? Mathf.Clamp01(d - rInner + 0.5f) : 1f;
                            Plot(x, y, aOut * aIn);
                        }
                    }
            }

            switch (glyph)
            {
                case KeyGlyphKind.Up:
                    Line(20f, 13f, 32f, 28f, 2.6f);
                    Line(32f, 28f, 44f, 13f, 2.6f);
                    break;
                case KeyGlyphKind.Down:
                    Line(20f, 27f, 32f, 12f, 2.6f);
                    Line(32f, 12f, 44f, 27f, 2.6f);
                    break;
                case KeyGlyphKind.Ok:
                    Circle(32f, 20f, 10.5f, 7.2f);
                    Circle(32f, 20f, 4.2f, 0f);
                    break;
                case KeyGlyphKind.Dash:
                    Line(18f, 20f, 46f, 20f, 2.8f);
                    break;
                case KeyGlyphKind.Call:
                    // Classic upward-curved phone receiver icon
                    Line(15f, 13f, 24f, 25f, 2.8f);
                    Line(24f, 25f, 40f, 25f, 2.6f);
                    Line(40f, 25f, 49f, 13f, 2.8f);
                    Circle(15f, 13f, 3.8f);
                    Circle(49f, 13f, 3.8f);
                    break;
                case KeyGlyphKind.End:
                    // Classic downward-curved hang-up receiver + crisp center cross
                    Line(15f, 22f, 24f, 26f, 2.6f);
                    Line(24f, 26f, 40f, 26f, 2.6f);
                    Line(40f, 26f, 49f, 22f, 2.6f);
                    Line(27f, 10f, 37f, 18f, 2.1f);
                    Line(37f, 10f, 27f, 18f, 2.1f);
                    break;
                case KeyGlyphKind.Back:
                    // Crisp left-return arrow
                    Line(44f, 16f, 20f, 16f, 2.4f);
                    Line(20f, 16f, 28f, 25f, 2.4f);
                    Line(20f, 16f, 28f, 8f, 2.4f);
                    Line(44f, 16f, 44f, 27f, 2.4f);
                    break;
            }

            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>Draws high-res 512x384 authentic 2012 Nokia backlit 3x4 T9 digits + sub-letters (1..9, *, 0, #) onto a crisp alpha overlay.</summary>
        private static Texture2D BuildT9OverlayTexture()
        {
            const int w = 512, h = 384;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true, false)
            {
                name = "CTCC_PhoneT9Overlay",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[w * h];

            // 3x5 crisp bitmap glyphs for digits & T9 sub-letters
            var glyphs = new Dictionary<char, string[]>
            {
                ['1'] = new[] { ".#.", "##.", ".#.", ".#.", "###" },
                ['2'] = new[] { "###", "..#", "###", "#..", "###" },
                ['3'] = new[] { "###", "..#", ".##", "..#", "###" },
                ['4'] = new[] { "#.#", "#.#", "###", "..#", "..#" },
                ['5'] = new[] { "###", "#..", "###", "..#", "###" },
                ['6'] = new[] { "###", "#..", "###", "#.#", "###" },
                ['7'] = new[] { "###", "..#", ".#.", ".#.", ".#." },
                ['8'] = new[] { "###", "#.#", "###", "#.#", "###" },
                ['9'] = new[] { "###", "#.#", "###", "..#", "###" },
                ['0'] = new[] { "###", "#.#", "#.#", "#.#", "###" },
                ['*'] = new[] { "#.#", ".#.", "###", ".#.", "#.#" },
                ['#'] = new[] { "#.#", "###", "#.#", "###", "#.#" },
                ['A'] = new[] { ".#.", "#.#", "###", "#.#", "#.#" },
                ['B'] = new[] { "##.", "#.#", "##.", "#.#", "##." },
                ['C'] = new[] { ".##", "#..", "#..", "#..", ".##" },
                ['D'] = new[] { "##.", "#.#", "#.#", "#.#", "##." },
                ['E'] = new[] { "###", "#..", "##.", "#..", "###" },
                ['F'] = new[] { "###", "#..", "##.", "#..", "#.." },
                ['G'] = new[] { ".##", "#..", "#.#", "#.#", ".##" },
                ['H'] = new[] { "#.#", "#.#", "###", "#.#", "#.#" },
                ['I'] = new[] { "###", ".#.", ".#.", ".#.", "###" },
                ['J'] = new[] { "..#", "..#", "..#", "#.#", ".#." },
                ['K'] = new[] { "#.#", "#.#", "##.", "#.#", "#.#" },
                ['L'] = new[] { "#..", "#..", "#..", "#..", "###" },
                ['M'] = new[] { "#.#", "###", "###", "#.#", "#.#" },
                ['N'] = new[] { "##.", "#.#", "#.#", "#.#", "#.#" },
                ['O'] = new[] { ".#.", "#.#", "#.#", "#.#", ".#." },
                ['P'] = new[] { "##.", "#.#", "##.", "#..", "#.." },
                ['Q'] = new[] { ".#.", "#.#", "#.#", ".##", "..#" },
                ['R'] = new[] { "##.", "#.#", "##.", "#.#", "#.#" },
                ['S'] = new[] { ".##", "#..", ".#.", "..#", "##." },
                ['T'] = new[] { "###", ".#.", ".#.", ".#.", ".#." },
                ['U'] = new[] { "#.#", "#.#", "#.#", "#.#", "###" },
                ['V'] = new[] { "#.#", "#.#", "#.#", ".#.", ".#." },
                ['W'] = new[] { "#.#", "#.#", "###", "###", "#.#" },
                ['X'] = new[] { "#.#", "#.#", ".#.", "#.#", "#.#" },
                ['Y'] = new[] { "#.#", "#.#", ".#.", ".#.", ".#." },
                ['Z'] = new[] { "###", "..#", ".#.", "#..", "###" },
                ['+'] = new[] { "...", ".#.", "###", ".#.", "..." },
                ['_'] = new[] { "...", "...", "...", "...", "###" },
                ['^'] = new[] { ".#.", "#.#", "...", "...", "..." },
                ['.'] = new[] { "...", "...", "...", "...", ".#." },
            };
            char[,] digits =
            {
                { '1', '2', '3' },
                { '4', '5', '6' },
                { '7', '8', '9' },
                { '*', '0', '#' }
            };
            string[,] subs =
            {
                { "...", "ABC", "DEF" },
                { "GHI", "JKL", "MNO" },
                { "PQRS", "TUV", "WXYZ" },
                { "+", "_", "^" }
            };

            void StampChar(char ch, int leftX, int topY, int sc, byte alpha)
            {
                if (!glyphs.TryGetValue(ch, out var mask)) return;
                for (int gy = 0; gy < 5; gy++)
                {
                    for (int gx = 0; gx < 3; gx++)
                    {
                        if (mask[gy][gx] != '#') continue;
                        for (int sy = 0; sy < sc; sy++)
                        {
                            for (int sx = 0; sx < sc; sx++)
                            {
                                int x = leftX + gx * sc + sx;
                                int y = topY - gy * sc - sy;
                                if (x >= 0 && x < w && y >= 0 && y < h)
                                {
                                    int idx = y * w + x;
                                    if (alpha > px[idx].a)
                                        px[idx] = new Color32(255, 255, 255, alpha);
                                }
                            }
                        }
                    }
                }
            }

            for (int r = 0; r < 4; r++)
            {
                for (int c = 0; c < 3; c++)
                {
                    int cx = Mathf.RoundToInt((c + 0.5f) / 3f * w);
                    int cy = Mathf.RoundToInt((3.5f - r) / 4f * h);

                    // Sleek 2012 backlit membrane keypad capsule outline (rounded corner seam glow + subtle dark rubber fill)
                    int bw = 72, bh = 36, rad = 8;
                    for (int dy = -bh; dy <= bh; dy++)
                    {
                        for (int dx = -bw; dx <= bw; dx++)
                        {
                            int x = cx + dx, y = cy + dy;
                            if (x < 0 || x >= w || y < 0 || y >= h) continue;
                            float qx = Mathf.Max(0f, Mathf.Abs(dx) - (bw - rad));
                            float qy = Mathf.Max(0f, Mathf.Abs(dy) - (bh - rad));
                            float sd = Mathf.Sqrt(qx * qx + qy * qy) - rad;
                            if (sd <= 0.5f && sd >= -2.4f)
                            {
                                // Soft backlit perimeter rim between rubber keycap and chassis
                                byte rimA = (byte)(dy > 0 ? 112 : 76);
                                px[y * w + x] = new Color32(210, 255, 245, rimA);
                            }
                            else if (sd < -2.4f)
                            {
                                // Subtle matte dark-charcoal rubber keycap backing (keeps contrast crisp!)
                                px[y * w + x] = new Color32(22, 32, 30, 120);
                            }
                        }
                    }

                    // Primary digit (left-aligned inside keycap like authentic Nokia 1110 / 1280 Vietnamese keypad!)
                    const int dScale = 7;
                    StampChar(digits[r, c], cx - 50, cy + (5 * dScale) / 2, dScale, 245);

                    // Secondary T9 letter legend (right side of keycap, slightly softer backlit brightness)
                    string sub = subs[r, c];
                    const int sScale = 4;
                    int sStartX = cx - 10;
                    int sTopY = cy + (5 * sScale) / 2 - 2;
                    for (int k = 0; k < sub.Length; k++)
                        StampChar(sub[k], sStartX + k * (3 * sScale + 4), sTopY, sScale, 195);
                }
            }

            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        private static Transform FindPart(Transform root, string prefix)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, prefix, StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }

        // ------------------------------------------------------------------------------------------------
        // Authentic 2012 Vietnamese Backlit LCD
        // ------------------------------------------------------------------------------------------------

        private void BuildOffscreenLcdCanvas()
        {
            lcdRt = new RenderTexture(640, 800, 16, RenderTextureFormat.ARGB32)
            {
                name = "DiegeticPhoneLcdRT",
                filterMode = FilterMode.Trilinear,
                anisoLevel = 16,
                useMipMap = true,
                autoGenerateMips = true,
                antiAliasing = 2
            };
            lcdRt.Create();

            lcdStageRoot = new GameObject("CTCC_PhoneLcdOffscreen");
            lcdStageRoot.transform.position = new Vector3(0f, -600f, 0f);
            SetLayerRecursive(lcdStageRoot, OffscreenLayer);

            var camGo = new GameObject("PhoneLcdCam");
            camGo.transform.SetParent(lcdStageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            lcdCam = camGo.AddComponent<Camera>();
            lcdCam.orthographic = true;
            lcdCam.orthographicSize = 5f;
            lcdCam.clearFlags = CameraClearFlags.SolidColor;
            lcdCam.backgroundColor = new Color(0.09f, 0.22f, 0.21f, 1f);
            lcdCam.cullingMask = 1 << OffscreenLayer;
            lcdCam.targetTexture = lcdRt;
            lcdCam.enabled = false;

            var canvasGo = new GameObject("PhoneLcdCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(lcdStageRoot.transform, false);
            canvasGo.layer = OffscreenLayer;
            var cv = canvasGo.GetComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceCamera;
            cv.worldCamera = lcdCam;
            cv.planeDistance = 5f;
            var sc = canvasGo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(512, 640);
            var root = canvasGo.GetComponent<RectTransform>();

            // Backlit 2012 monochrome-teal STN LCD chassis
            LcdImg(root, "Bg", Vector2.zero, Vector2.one, new Color(0.095f, 0.225f, 0.215f, 1f));
            LcdImg(root, "TopBar", new Vector2(0, 0.895f), Vector2.one, new Color(0.055f, 0.140f, 0.138f, 1f));

            // Crisp drawn 4-bar cellular signal icon (3/4 bars lit -> rural hospital night reception)
            Color sigLit = new(0.76f, 0.96f, 0.86f, 0.96f);
            Color sigDim = new(0.28f, 0.48f, 0.44f, 0.55f);
            for (int b = 0; b < 4; b++)
            {
                float x0 = 0.035f + b * 0.020f;
                float top = 0.930f + b * 0.015f;
                LcdImg(root, "Sig_" + b, new Vector2(x0, 0.916f), new Vector2(x0 + 0.013f, top), b < 3 ? sigLit : sigDim);
            }
            LcdText(root, "Carrier", new Vector2(0.13f, 0.90f), new Vector2(0.48f, 0.99f), "VN-MOBI", 20, true, TextAnchor.MiddleLeft, new Color(0.78f, 0.95f, 0.88f));

            // Drawn battery icon (65% charge) beside clock
            LcdImg(root, "BatBorder", new Vector2(0.625f, 0.922f), new Vector2(0.725f, 0.968f), new Color(0.62f, 0.86f, 0.78f, 0.85f));
            LcdImg(root, "BatInner", new Vector2(0.631f, 0.927f), new Vector2(0.719f, 0.963f), new Color(0.055f, 0.140f, 0.138f, 1f));
            LcdImg(root, "BatFill", new Vector2(0.635f, 0.931f), new Vector2(0.695f, 0.959f), new Color(0.78f, 0.96f, 0.86f, 0.95f));
            LcdImg(root, "BatNub", new Vector2(0.725f, 0.935f), new Vector2(0.735f, 0.955f), new Color(0.62f, 0.86f, 0.78f, 0.85f));
            lcdClock = LcdText(root, "Clock", new Vector2(0.74f, 0.90f), new Vector2(0.965f, 0.99f), "22:50", 22, true, TextAnchor.MiddleRight, new Color(0.94f, 0.99f, 0.94f));

            // Header + counter strip
            lcdHeader = LcdText(root, "Header", new Vector2(0.05f, 0.805f), new Vector2(0.78f, 0.885f), "HỘP THƯ ĐẾN", 22, true, TextAnchor.MiddleLeft, new Color(0.92f, 0.98f, 0.92f));
            lcdCounter = LcdText(root, "Counter", new Vector2(0.76f, 0.805f), new Vector2(0.95f, 0.885f), "1/2", 20, true, TextAnchor.MiddleRight, new Color(0.74f, 0.90f, 0.84f));
            LcdImg(root, "RuleTop", new Vector2(0.04f, 0.798f), new Vector2(0.96f, 0.803f), new Color(0.42f, 0.68f, 0.60f, 0.90f));

            // 1) Inbox list screen
            lcdInboxGroup = LcdRect(root, "InboxGroup", new Vector2(0.04f, 0.125f), new Vector2(0.96f, 0.785f)).gameObject;
            var r0 = LcdRect(lcdInboxGroup.transform, "Row0", new Vector2(0, 0.515f), new Vector2(1, 0.965f));
            lcdRow0Bg = LcdImg(r0, "Bg", Vector2.zero, Vector2.one, new Color(0.16f, 0.39f, 0.35f, 1f));
            lcdRow0Bar = LcdImg(r0, "SelBar", new Vector2(0, 0), new Vector2(0.022f, 1), new Color(0.96f, 0.94f, 0.68f, 1f));
            lcdRow0Title = LcdText(r0, "T", new Vector2(0.055f, 0.54f), new Vector2(0.96f, 0.94f), "", 23, true, TextAnchor.MiddleLeft, new Color(0.99f, 0.96f, 0.74f));
            lcdRow0Sub = LcdText(r0, "S", new Vector2(0.055f, 0.08f), new Vector2(0.96f, 0.55f), "", 21, false, TextAnchor.UpperLeft, new Color(0.92f, 0.98f, 0.94f));

            var r1 = LcdRect(lcdInboxGroup.transform, "Row1", new Vector2(0, 0.035f), new Vector2(1, 0.485f));
            lcdRow1Bg = LcdImg(r1, "Bg", Vector2.zero, Vector2.one, new Color(0.08f, 0.19f, 0.18f, 1f));
            lcdRow1Bar = LcdImg(r1, "SelBar", new Vector2(0, 0), new Vector2(0.022f, 1), new Color(0.32f, 0.54f, 0.48f, 0.45f));
            lcdRow1Title = LcdText(r1, "T", new Vector2(0.055f, 0.54f), new Vector2(0.96f, 0.94f), "", 23, true, TextAnchor.MiddleLeft, new Color(0.82f, 0.94f, 0.88f));
            lcdRow1Sub = LcdText(r1, "S", new Vector2(0.055f, 0.08f), new Vector2(0.96f, 0.55f), "", 21, false, TextAnchor.UpperLeft, new Color(0.82f, 0.91f, 0.86f));

            // 2) SMS Reader screen
            lcdReaderGroup = LcdRect(root, "ReaderGroup", new Vector2(0.05f, 0.125f), new Vector2(0.95f, 0.785f)).gameObject;
            lcdReaderSender = LcdText(lcdReaderGroup.transform, "Sender", new Vector2(0, 0.84f), new Vector2(1, 0.98f), "", 24, true, TextAnchor.MiddleLeft, new Color(0.99f, 0.96f, 0.74f));
            lcdReaderTime = LcdText(lcdReaderGroup.transform, "Time", new Vector2(0, 0.73f), new Vector2(1, 0.85f), "", 19, false, TextAnchor.MiddleLeft, new Color(0.72f, 0.90f, 0.84f));
            LcdImg(lcdReaderGroup.transform, "ReaderRule", new Vector2(0, 0.715f), new Vector2(1, 0.722f), new Color(0.38f, 0.62f, 0.56f, 0.55f));
            lcdReaderBody = LcdText(lcdReaderGroup.transform, "Body", new Vector2(0, 0.02f), new Vector2(1, 0.695f), "", 22, false, TextAnchor.UpperLeft, new Color(0.95f, 0.99f, 0.95f));
            lcdReaderBody.lineSpacing = 1.16f;
            lcdReaderGroup.SetActive(false);

            // 3) Calling screen
            lcdCallGroup = LcdRect(root, "CallGroup", new Vector2(0.05f, 0.125f), new Vector2(0.95f, 0.785f)).gameObject;
            lcdCallRings = LcdText(lcdCallGroup.transform, "Rings", new Vector2(0, 0.74f), new Vector2(1, 0.92f), "((  •  ))", 26, true, TextAnchor.MiddleCenter, new Color(0.68f, 0.98f, 0.84f));
            lcdCallStatus = LcdText(lcdCallGroup.transform, "Status", new Vector2(0, 0.56f), new Vector2(1, 0.74f), "ĐANG GỌI...", 25, true, TextAnchor.MiddleCenter, new Color(0.99f, 0.96f, 0.74f));
            lcdCallName = LcdText(lcdCallGroup.transform, "Name", new Vector2(0, 0.36f), new Vector2(1, 0.56f), "Chú Bảy", 33, true, TextAnchor.MiddleCenter, new Color(0.96f, 0.99f, 0.96f));
            lcdCallSub = LcdText(lcdCallGroup.transform, "Sub", new Vector2(0, 0.16f), new Vector2(1, 0.34f), "0913 ••• 407", 21, false, TextAnchor.MiddleCenter, new Color(0.74f, 0.92f, 0.86f));
            lcdCallGroup.SetActive(false);

            // Bottom 2012 Vietnamese softkey strip (aligns 1:1 above SoftL / OK / Back physical keys!)
            LcdImg(root, "SoftBar", Vector2.zero, new Vector2(1, 0.112f), new Color(0.055f, 0.135f, 0.135f, 1f));
            LcdImg(root, "RuleBot", new Vector2(0, 0.112f), new Vector2(1, 0.118f), new Color(0.38f, 0.64f, 0.56f, 0.75f));
            lcdSoftL = LcdText(root, "SoftL", new Vector2(0.04f, 0.008f), new Vector2(0.36f, 0.108f), "Đọc", 22, true, TextAnchor.MiddleLeft, new Color(0.86f, 0.97f, 0.90f));
            lcdSoftMid = LcdText(root, "SoftM", new Vector2(0.34f, 0.008f), new Vector2(0.66f, 0.108f), "Gọi", 22, true, TextAnchor.MiddleCenter, new Color(0.99f, 0.96f, 0.74f));
            lcdSoftR = LcdText(root, "SoftR", new Vector2(0.64f, 0.008f), new Vector2(0.96f, 0.108f), "Thoát", 22, true, TextAnchor.MiddleRight, new Color(0.86f, 0.97f, 0.90f));

            // Ultra-subtle LCD horizontal micro-scanline matrix (3.5% opacity: material realism with 0% legibility loss!)
            var scan = LcdImg(root, "LcdScanlines", Vector2.zero, Vector2.one, new Color(0f, 0.06f, 0.05f, 0.11f));
            scan.sprite = BuildScanlineSprite();
            scan.type = Image.Type.Tiled;

            // Backlight corner falloff
            var vig = LcdImg(root, "BacklightVignette", Vector2.zero, Vector2.one, new Color(0f, 0.04f, 0.03f, 0.48f));
            vig.sprite = BuildVignetteSprite();

            SetLayerRecursive(lcdStageRoot, OffscreenLayer);
        }

        private static Sprite BuildScanlineSprite()
        {
            if (cachedScanlineGrid != null) return cachedScanlineGrid;
            const int w = 4, h = 4;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point,
                name = "CTCC_LcdScanlines"
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = y == 0 ? new Color32(255, 255, 255, 210) : new Color32(255, 255, 255, 0);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedScanlineGrid = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 4f);
            return cachedScanlineGrid;
        }

        private static Sprite BuildVignetteSprite()
        {
            if (cachedVignette != null) return cachedVignette;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "CTCC_LcdVignette" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy) * 0.92f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.15f, d));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            cachedVignette = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return cachedVignette;
        }

        private void RefreshLcd(bool silent = false)
        {
            if (lcdCam == null) return;
            if (!silent) refreshDip = 1f;
            lcdInboxGroup.SetActive(screenMode == PhoneScreenMode.Inbox);
            lcdReaderGroup.SetActive(screenMode is (PhoneScreenMode.ReadPostponeSms or PhoneScreenMode.ReadAppointmentSms));
            lcdCallGroup.SetActive(screenMode == PhoneScreenMode.CallingBay);

            if (screenMode == PhoneScreenMode.Inbox)
            {
                lcdHeader.text = "HỘP THƯ ĐẾN";
                lcdCounter.text = (inboxCursor + 1) + "/2";
                Color selBg = new(0.17f, 0.42f, 0.37f, 1f);
                Color idleBg = new(0.08f, 0.19f, 0.18f, 1f);
                Color selBar = new(0.98f, 0.95f, 0.66f, 1f);
                Color idleBar = new(0.28f, 0.48f, 0.44f, 0.35f);
                lcdRow0Bg.color = inboxCursor == 0 ? selBg : idleBg;
                lcdRow1Bg.color = inboxCursor == 1 ? selBg : idleBg;
                lcdRow0Bar.color = inboxCursor == 0 ? selBar : idleBar;
                lcdRow1Bar.color = inboxCursor == 1 ? selBar : idleBar;
                lcdRow0Title.text = (inboxCursor == 0 ? "▸ " : "  ") + (readPostponeFlag ? "" : "● ") + "Chú Bảy · 22:48";
                lcdRow0Sub.text = "Tôi đang ở viện. Hoãn nhé...";
                lcdRow1Title.text = (inboxCursor == 1 ? "▸ " : "  ") + (readApptFlag ? "" : "● ") + "Chú Bảy · 16/11";
                lcdRow1Sub.text = "Minh à, dọn kho thanh lý...";
                lcdSoftL.text = "Đọc";
                lcdSoftMid.text = "Gọi";
                lcdSoftR.text = "Thoát";
            }
            else if (screenMode == PhoneScreenMode.ReadPostponeSms)
            {
                lcdHeader.text = "TIN NHẮN ĐẾN";
                lcdCounter.text = "1/2";
                lcdReaderSender.text = "Chú Bảy";
                lcdReaderTime.text = "17/11/2012 · 22:48";
                lcdReaderBody.text = smsPostponeText;
                lcdSoftL.text = "Gọi Bảy";
                lcdSoftMid.text = "";
                lcdSoftR.text = "Trở về";
            }
            else if (screenMode == PhoneScreenMode.ReadAppointmentSms)
            {
                lcdHeader.text = "TIN NHẮN ĐẾN";
                lcdCounter.text = "2/2";
                lcdReaderSender.text = "Chú Bảy";
                lcdReaderTime.text = "16/11/2012 · 19:15";
                lcdReaderBody.text = smsApptText;
                lcdSoftL.text = "Gọi Bảy";
                lcdSoftMid.text = "";
                lcdSoftR.text = "Trở về";
            }
            else if (screenMode == PhoneScreenMode.CallingBay)
            {
                lcdHeader.text = "CUỘC GỌI ĐI";
                lcdCounter.text = "";
                if (!callFinishedNoAnswer)
                {
                    int tick = Mathf.FloorToInt(callAnimTimer * 2.2f);
                    int dots = tick % 4;
                    lcdCallRings.text = (tick % 3) switch
                    {
                        0 => "(  •  )",
                        1 => "((  •  ))",
                        _ => "(((  •  )))"
                    };
                    lcdCallRings.color = new Color(0.64f, 0.98f, 0.84f);
                    lcdCallStatus.text = "ĐANG GỌI" + new string('.', dots);
                    lcdCallSub.text = "Đang đổ chuông...";
                    lcdSoftL.text = "";
                    lcdSoftMid.text = "";
                    lcdSoftR.text = "Ngắt";
                }
                else
                {
                    lcdCallRings.text = "✕";
                    lcdCallRings.color = new Color(0.96f, 0.56f, 0.48f);
                    lcdCallStatus.text = "KHÔNG TRẢ LỜI";
                    lcdCallSub.text = "Chuông đổ rồi tự ngắt";
                    lcdSoftL.text = "Gọi lại";
                    lcdSoftMid.text = "";
                    lcdSoftR.text = "Trở về";
                }
            }

            Canvas.ForceUpdateCanvases();
            lcdCam.Render();
        }

        // ------------------------------------------------------------------------------------------------
        // Per-frame
        // ------------------------------------------------------------------------------------------------

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            Tick(dt);
            if (!active || InputBlocked || Time.frameCount == openedFrame) return;
            HandleInput(dt);
        }

        public void Tick(float dt)
        {
            if (stageRoot == null || dt <= 0f) return;
            if (!active && phase != Phase.Lowering) return;

            clock += dt;
            phaseT += dt;
            float riseLen = reducedMotion ? ReducedMotionSeconds : RaiseSeconds;
            if (phase == Phase.Raising && phaseT >= riseLen) { phase = Phase.Held; phaseT = 0f; }
            else if (phase == Phase.Lowering && phaseT >= LowerSeconds) { TeardownVisuals(); return; }

            zoom = Mathf.Lerp(zoom, zoomTarget, 1f - Mathf.Exp(-(reducedMotion ? 32f : 12f) * dt));

            // ---- key travel + backlit glow ---------------------------------------------------------
            if (pressTimers.Count > 0)
            {
                pressedKeysBuf.Clear();
                foreach (var k in pressTimers.Keys) pressedKeysBuf.Add(k);
                for (int i = 0; i < pressedKeysBuf.Count; i++)
                {
                    var k = pressedKeysBuf[i];
                    float t = pressTimers[k] - dt;
                    if (t <= 0f) pressTimers.Remove(k);
                    else pressTimers[k] = t;
                }
            }
            for (int i = 0; i < keyOrder.Count; i++)
            {
                var col = keyOrder[i];
                if (col == null || !keyButtons.TryGetValue(col, out var info)) continue;
                float depressed = pressTimers.TryGetValue(info.Kind, out float t) ? KeyTravel(t) : 0;
                // Push inward along local key press axis (toward phone interior)
                if (info.Tf != null) info.Tf.localPosition = info.RestPos + info.InwardDir * (depressed * 0.0014f);
                float glowTarget = depressed > 0f ? 1f : (hoveredKey == info.Kind ? 0.65f : 0.16f);
                info.Glow = Mathf.MoveTowards(info.Glow, glowTarget, dt * (glowTarget > info.Glow ? 10f : 4.2f));
                if (info.Mat != null)
                    info.Mat.SetColor("_EmissionColor", info.GlowTint * (info.Glow * 0.42f * wake));
                if (info.LegendMat != null)
                {
                    float legAlpha = Mathf.Clamp01((0.68f + info.Glow * 0.32f) * wake);
                    Color lc = Color.Lerp(info.GlowTint, Color.white, depressed > 0f ? 0.55f : (hoveredKey == info.Kind ? 0.30f : 0.08f));
                    lc.a = legAlpha;
                    SetOverlayColor(info.LegendMat, lc);
                }
                keyButtons[col] = info;
            }
            for (int i = 0; i < numericKeyMats.Count; i++)
            {
                var (mat, tint, baseGlow) = numericKeyMats[i];
                if (mat == null) continue;
                Color c = tint;
                c.a = tint.a * baseGlow * wake;
                SetOverlayColor(mat, c);
            }

            // ---- live dialing status on the LCD ----------------------------------------------------
            if (screenMode == PhoneScreenMode.CallingBay && !callFinishedNoAnswer && callAnimTimer > 0f)
            {
                int prevTick = Mathf.FloorToInt(callAnimTimer * 2.2f);
                callAnimTimer += dt;
                int nowTick = Mathf.FloorToInt(callAnimTimer * 2.2f);
                if (callAnimTimer >= 3.2f)
                {
                    callFinishedNoAnswer = true;
                    RefreshLcd();
                }
                else if (nowTick != prevTick)
                {
                    RefreshLcd(silent: true);
                }
            }

            // ---- feel springs ------------------------------------------------------------------------
            StepSpring(ref nudgeZ, ref nudgeZVel, dt, 900f, 36f);
            StepSpring(ref nudgePitch, ref nudgePitchVel, dt, 700f, 30f);
            if (!lmbDragging)
            {
                float k = 1f - Mathf.Exp(-3.6f * dt);
                dragYaw = Mathf.Lerp(dragYaw, 0f, k);
                dragPitch = Mathf.Lerp(dragPitch, 0f, k);
            }
            refreshDip = Mathf.MoveTowards(refreshDip, 0f, dt / 0.11f);

            ApplyTransforms(dt);
        }

        private float CurrentPoseBlend()
        {
            switch (phase)
            {
                case Phase.Raising:
                {
                    float len = reducedMotion ? ReducedMotionSeconds : RaiseSeconds;
                    float u = Mathf.Clamp01(phaseT / len);
                    return reducedMotion ? u : EaseOutBack(u, 0.85f);
                }
                case Phase.Lowering:
                {
                    float u = Mathf.Clamp01(phaseT / LowerSeconds);
                    return lowerFromPose * (1f - u * u * u);
                }
                default:
                    return 1f;
            }
        }

        private static float EaseOutBack(float u, float overshoot)
        {
            float c3 = overshoot + 1f;
            float x = u - 1f;
            return 1f + c3 * x * x * x + overshoot * x * x;
        }

        private static void StepSpring(ref float x, ref float v, float dt, float k, float c)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 8);
            float h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                v += (-k * x - c * v) * h;
                x += v * h;
            }
        }

        private void ApplyTransforms(float dt)
        {
            if (stageRoot == null) return;
            float pose = CurrentPoseBlend();
            float breath = reducedMotion ? 0f : 1f;

            Vector3 readPos = new(ReadOffset.x, ReadOffset.y, zoom);
            Vector3 pos = Vector3.LerpUnclamped(LowPos, readPos, pose);
            pos.x += reducedMotion ? 0f : Mathf.Sin(Mathf.Clamp01(pose) * Mathf.PI) * 0.014f;
            pos += breath * new Vector3(
                Mathf.Sin(clock * 0.62f + 1.3f) * 0.0007f,
                Mathf.Sin(clock * 0.91f) * 0.0010f,
                Mathf.Sin(clock * 0.47f) * 0.0004f);
            float tremor = breath * 0.055f * (Mathf.Sin(clock * 47f) + Mathf.Sin(clock * 61f + 2f));
            Quaternion rot = Quaternion.SlerpUnclamped(Quaternion.Euler(LowEuler), Quaternion.Euler(ReadEuler), pose)
                             * Quaternion.Euler(breath * Mathf.Sin(clock * 0.8f) * 0.30f + tremor, breath * Mathf.Sin(clock * 0.55f + 0.7f) * 0.40f, tremor * 0.55f);
            stageRoot.localPosition = pos;
            stageRoot.localRotation = rot;

            float yaw = -pointerNorm.x * 5.8f + dragYaw;
            float pitch = pointerNorm.y * 4.0f + dragPitch + nudgePitch;
            holder.localPosition = new Vector3(0f, 0f, nudgeZ);
            holder.localRotation = Quaternion.Euler(pitch, yaw, 0f);

            // ---- LCD backlight + glow ---------------------------------------------------------------
            bool lowering = phase == Phase.Lowering;
            float lowerU = lowering ? Mathf.Clamp01(phaseT / LowerSeconds) : 0f;
            float wakeTarget;
            if (lowering) wakeTarget = Mathf.Clamp01(1f - lowerU * 2.2f);
            else
            {
                float delay = reducedMotion ? 0.01f : 0.12f;
                float span = reducedMotion ? 0.05f : 0.26f;
                float u = phase == Phase.Raising ? Mathf.Clamp01((phaseT - delay) / span) : 1f;
                wakeTarget = Mathf.SmoothStep(0f, 1f, u);
                if (!reducedMotion && phase == Phase.Raising && u > 0f && u < 1f)
                    wakeTarget *= 0.76f + 0.24f * Mathf.PerlinNoise(clock * 38f, 0.4f);
            }
            wake = wakeTarget;

            float viewFactor = 1f;
            if (eye != null && screenRenderer != null)
            {
                Vector3 front = -screenRenderer.transform.forward;
                Vector3 toEye = (eye.transform.position - screenRenderer.transform.position).normalized;
                float ang = Mathf.Acos(Mathf.Clamp01(Vector3.Dot(front, toEye))) * Mathf.Rad2Deg;
                viewFactor = Mathf.Lerp(1f, 0.58f, Mathf.InverseLerp(12f, 70f, ang));
            }
            float brightness = wake * viewFactor * (1f - 0.38f * refreshDip);
            ScreenBrightness = brightness;
            if (screenMat != null) screenMat.SetColor("_EmissionColor", new Color(0.76f, 0.88f, 0.83f) * (brightness * 1.08f));

            roomTimer -= dt;
            if (roomTimer <= 0f)
            {
                roomComp = InspectionLightingRig.AmbientCompensation(stageRoot.position, keyLight, rimLight);
                roomTimer = 0.12f;
            }
            float darkness = Mathf.InverseLerp(0.3f, 1.2f, roomComp);
            if (screenLight != null) screenLight.intensity = Mathf.Lerp(0.0012f, 0.0036f, darkness) * brightness;
            if (screenSpill != null) screenSpill.intensity = Mathf.Lerp(0.004f, 0.055f, darkness) * brightness;
            InspectionLightingRig.ApplyPointRig(keyLight, rimLight, stageRoot.position, 0.34f, 0.20f, Mathf.Clamp(zoom / 0.255f, 0.72f, 1.20f));

            UpdateHand(dt);
        }

        private static float KeyTravel(float remaining)
        {
            float u = 1f - remaining / .14f;
            return HandKinematics.Reach(u / .44f) * (1f - HandKinematics.Reach((u - .64f) / .36f));
        }

        private void UpdateHand(float dt)
        {
            if (handRig == null) return;
            bool pressing = pressTimers.TryGetValue(lastPressed, out float remaining);
            float press = pressing ? KeyTravel(remaining) : 0f;


            Vector3 desired = ThumbRestLocal;
            PhoneButtonKind focus = pressing ? lastPressed : hoveredKey;
            if (focus != PhoneButtonKind.None)
            {
                foreach (var kv in keyButtons)
                {
                    if (kv.Value.Kind != focus || kv.Key is not BoxCollider key || phoneInst == null) continue;
                    // The current key transform already contains its travel. Physics bounds
                    // can still refer to the previous pose until the next simulation tick.
                    var c = holder.InverseTransformPoint(key.transform.TransformPoint(key.center));
                    desired = c + Vector3.back * Mathf.Lerp(.016f, .0108f, press);
                    break;
                }
            }
            float h = Mathf.Max(dt, .0001f);
            thumbTargetLocal = Vector3.SmoothDamp(thumbTargetLocal, desired, ref thumbTargetVel,
                pressing ? .019f : .060f, Mathf.Infinity, h);
            thumbWeight = Mathf.MoveTowards(thumbWeight, 1, h * 8f);
            // Shift the cradle slightly for the far column instead of stretching the thumb.
            // The thumb base sweeps around the corner for the left column. Roll
            // the palm first, then solve the pads so the middle joint clears the keys.
            float far = HandKinematics.Reach(Mathf.InverseLerp(0, -.016f, thumbTargetLocal.x));
            handInst.transform.SetLocalPositionAndRotation(neutralHandPosition, neutralHandRotation);
            handInst.transform.rotation = Quaternion.AngleAxis(20 + 6 * far, holder.up) * handInst.transform.rotation;
            handRig.ApplyPose(MinhHandPose.PhoneHold, press, 0, 0);
            var basePoint = holder.TransformPoint(.055f + .0032f * far, -.013f, .009f - .010f * far);
            handInst.transform.position += basePoint - handRig.Thumb[0].position;
            // Roll around the back and left edge. Keep the weight on the same
            // three contacts while the thumb travels between columns.
            var back = holder.forward;
            var side = -holder.right;
            handRig.SeatFinger(1, holder.TransformPoint(-.020f, .011f, .012f), back, 1);
            handRig.SeatFinger(2, holder.TransformPoint(-.036f, -.012f, .004f), side, 1, 8);
            handRig.SeatFinger(3, holder.TransformPoint(-.036f - .0018f * far, -.035f, .004f), side, 1, 6);
            handRig.SeatFinger(4, holder.TransformPoint(-.013f, -.065f, .005f), -holder.up, 1);
            handRig.SeatThumb(holder.TransformPoint(thumbTargetLocal), -back, holder.right * .55f - back, thumbWeight, -7);
        }

#if !CTCC_SHIPPING_BUILD
        internal MinhHandRig PhoneRig => handRig;
        internal Transform PhoneHolder => holder;
        internal float ButtonPadError(PhoneButtonKind button)
        {
            foreach (var pair in keyButtons)
                if (pair.Value.Kind == button && pair.Key is BoxCollider key && handRig != null)
                    return Vector3.Distance(handRig.Pad(0),
                        key.transform.TransformPoint(key.center) - holder.forward * .0108f);
            return float.PositiveInfinity;
        }
#endif

        private void KickPhone(PhoneButtonKind kind)
        {
            if (reducedMotion) return;
            nudgeZVel += 0.048f;
            float side = kind is PhoneButtonKind.Up or PhoneButtonKind.SoftLeft or PhoneButtonKind.Back ? 1f : -1f;
            nudgePitchVel += side * 6.5f;
        }

        private void PlayKeyFoley(PhoneButtonKind kind)
        {
            string cue = kind switch
            {
                PhoneButtonKind.Ok or PhoneButtonKind.Call => "flashlightClick",
                PhoneButtonKind.End or PhoneButtonKind.Back => "handsetCradle",
                _ => "latchClick"
            };
            float gain = kind is PhoneButtonKind.Ok or PhoneButtonKind.Call ? 0.20f : 0.17f;
            PlayFoley(cue, gain * UnityEngine.Random.Range(0.88f, 1.10f), 0.24f);
        }

        private void PlayFoley(string cue, float gain, float forward)
        {
            if (eye == null || audioBus == null) return;
            audioBus.From(cue, eye.transform.position + eye.transform.forward * forward + Vector3.down * 0.08f, gain);
        }

        private void HandleInput(float dt)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                hoveredKey = overUi || phase == Phase.Lowering ? PhoneButtonKind.None : RaycastKey(pos);

                Vector2 norm = new(
                    Mathf.Clamp(pos.x / Mathf.Max(1f, Screen.width) * 2f - 1f, -1f, 1f),
                    Mathf.Clamp(pos.y / Mathf.Max(1f, Screen.height) * 2f - 1f, -1f, 1f));
                if (reducedMotion) norm = Vector2.zero;
                pointerNorm = Vector2.SmoothDamp(pointerNorm, norm, ref pointerNormVel, 0.16f, Mathf.Infinity, Mathf.Max(dt, 0.0001f));

                if (mouse.leftButton.wasPressedThisFrame && !overUi)
                {
                    lmbDown = true;
                    lmbDragging = false;
                    lmbStart = pos;
                }
                if (lmbDown && mouse.leftButton.isPressed)
                {
                    if (!lmbDragging && (pos - lmbStart).sqrMagnitude > 36f)
                        lmbDragging = true;
                    if (lmbDragging)
                    {
                        Vector2 d = mouse.delta.ReadValue();
                        dragYaw = Mathf.Clamp(dragYaw - d.x * 0.22f, -34f, 34f);
                        dragPitch = Mathf.Clamp(dragPitch + d.y * 0.18f, -24f, 24f);
                    }
                }
                if (lmbDown && mouse.leftButton.wasReleasedThisFrame)
                {
                    bool click = !lmbDragging;
                    lmbDown = lmbDragging = false;
                    if (click && !overUi)
                    {
                        var hit = RaycastKey(pos);
                        if (hit != PhoneButtonKind.None) PressButton(hit);
                    }
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (!overUi && Mathf.Abs(scroll) > 0.01f)
                    zoomTarget = Mathf.Clamp(zoomTarget - Mathf.Sign(scroll) * 0.014f, ReadDistanceMin, ReadDistanceMax);
            }

            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) PressButton(PhoneButtonKind.Up);
                else if (keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) PressButton(PhoneButtonKind.Down);
                else if (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) PressButton(PhoneButtonKind.Ok);
                else if (keys.cKey.wasPressedThisFrame) PressButton(PhoneButtonKind.Call);
                else if (keys.backspaceKey.wasPressedThisFrame) PressButton(PhoneButtonKind.Back);
            }
        }

        private PhoneButtonKind RaycastKey(Vector2 pointer)
        {
            if (eye == null) return PhoneButtonKind.None;
            Ray ray = eye.ScreenPointToRay(pointer);
            float bestDist = float.MaxValue;
            PhoneButtonKind best = PhoneButtonKind.None;
            foreach (var kv in keyButtons)
            {
                if (kv.Key == null || !kv.Key.enabled || !kv.Key.gameObject.activeInHierarchy) continue;
                if (kv.Key.Raycast(ray, out var hit, 2.0f) && hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    best = kv.Value.Kind;
                }
            }
            return best;
        }

        public void SetHoveredKeyForPreview(PhoneButtonKind kind) => hoveredKey = kind;

        private static RectTransform LcdRect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static Image LcdImg(Transform parent, string name, Vector2 min, Vector2 max, Color col)
        {
            var rt = LcdRect(parent, name, min, max);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private Text LcdText(Transform parent, string name, Vector2 min, Vector2 max, string copy, int size, bool bold, TextAnchor align, Color col)
        {
            var rt = LcdRect(parent, name, min, max);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = bold && uiBold != null ? uiBold : (uiFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            t.fontSize = size;
            t.alignment = align;
            t.color = col;
            t.text = copy;
            t.raycastTarget = false;
            return t;
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        private void OnDestroy()
        {
            Close(immediate: true);
            if (stageRoot != null) Destroy(stageRoot.gameObject);
            if (keyLight != null) Destroy(keyLight.gameObject);
            if (rimLight != null) Destroy(rimLight.gameObject);
            if (lcdStageRoot != null) Destroy(lcdStageRoot);
            if (lcdRt != null)
            {
                lcdRt.Release();
                Destroy(lcdRt);
            }
        }
    }
}
