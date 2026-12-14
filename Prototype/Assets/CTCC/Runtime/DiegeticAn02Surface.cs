using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CTCC
{
    public enum An02PresentationMode
    {
        Ward101Handheld = 0,
        Ch06DirectorDesk = 1
    }

    public readonly struct An02ClipDocItem
    {
        public readonly string ObservationId;
        public readonly string ShortTabLabel;
        public readonly Texture DocumentTexture;

        public An02ClipDocItem(string observationId, string shortTabLabel, Texture documentTexture)
        {
            ObservationId = observationId;
            ShortTabLabel = shortTabLabel;
            DocumentTexture = documentTexture;
        }
    }

    public readonly struct An02SurfaceState
    {
        public readonly An02PresentationMode Mode;
        public readonly SigningTool ActiveTool;
        public readonly FormStatus DraftDecision;
        public readonly FormStatus FirstCommittedDecision;
        public readonly FormStatus CommittedStatus;
        public readonly int CommittedRevision;
        public readonly bool ZeroMarked;
        public readonly bool HasObsA;
        public readonly bool HasObsB;
        public readonly bool CardMarked;
        public readonly bool SpatialLinked;
        public readonly bool ContradictionBridged;
        public readonly string ClippedObsId;
        public readonly Texture ClippedDocTexture;
        public readonly string ClippedDocLabel;
        public readonly bool Ch06ShowingE01Front;
        public readonly int NoteScopeIndex;   // 0=none, 1=factual, 2=patientPresent, 3=clericalOk
        public readonly int NoteVerdictIndex; // 0=none, 1=unreliableZero, 2=falsification, 3=blankSig
        public readonly string NoteScopeText;
        public readonly string NoteVerdictText;
        public readonly bool Ex01Editing;
        public readonly bool Ex01Solved;
        public readonly int[] Ex01Digits;
        public readonly int Ex01Cursor;
        public readonly float SignProgress;      // 0..1 manual drag/hold cursive ink progress
        public readonly bool SignComplete;
        public readonly float StampHoldProgress; // 0..1 manual 0.55s wooden stamp compression
        public readonly float Phantom0740Alpha;  // 0..1 fleeting 0.4s 07:40/AS-05-00 ink bleed on Branch A
        public readonly bool RefuteAvailableInCh06;
        public readonly List<An02ClipDocItem> AvailableClipDocs;

        public An02SurfaceState(
            An02PresentationMode mode,
            SigningTool activeTool,
            FormStatus draftDecision,
            FormStatus firstCommittedDecision,
            FormStatus committedStatus,
            int committedRevision,
            bool zeroMarked,
            bool hasObsA,
            bool hasObsB,
            bool cardMarked,
            bool spatialLinked,
            bool contradictionBridged,
            string clippedObsId,
            Texture clippedDocTexture,
            string clippedDocLabel,
            bool ch06ShowingE01Front,
            int noteScopeIndex,
            int noteVerdictIndex,
            string noteScopeText,
            string noteVerdictText,
            bool ex01Editing,
            bool ex01Solved,
            int[] ex01Digits,
            int ex01Cursor,
            float signProgress,
            bool signComplete,
            float stampHoldProgress,
            float phantom0740Alpha,
            bool refuteAvailableInCh06,
            List<An02ClipDocItem> availableClipDocs)
        {
            Mode = mode;
            ActiveTool = activeTool;
            DraftDecision = draftDecision;
            FirstCommittedDecision = firstCommittedDecision;
            CommittedStatus = committedStatus;
            CommittedRevision = committedRevision;
            ZeroMarked = zeroMarked;
            HasObsA = hasObsA;
            HasObsB = hasObsB;
            CardMarked = cardMarked;
            SpatialLinked = spatialLinked;
            ContradictionBridged = contradictionBridged;
            ClippedObsId = clippedObsId;
            ClippedDocTexture = clippedDocTexture;
            ClippedDocLabel = clippedDocLabel;
            Ch06ShowingE01Front = ch06ShowingE01Front;
            NoteScopeIndex = noteScopeIndex;
            NoteVerdictIndex = noteVerdictIndex;
            NoteScopeText = noteScopeText;
            NoteVerdictText = noteVerdictText;
            Ex01Editing = ex01Editing;
            Ex01Solved = ex01Solved;
            Ex01Digits = ex01Digits;
            Ex01Cursor = ex01Cursor;
            SignProgress = signProgress;
            SignComplete = signComplete;
            StampHoldProgress = stampHoldProgress;
            Phantom0740Alpha = phantom0740Alpha;
            RefuteAvailableInCh06 = refuteAvailableInCh06;
            AvailableClipDocs = availableClipDocs;
        }
    }

    /// <summary>
    /// DEC-V47-F101-REBIRTH-01 ("Nghi lễ Bàn giao / The Complicity Clipboard"):
    /// - Eliminates 100% of multiple-choice A/B/C boxes, web tabs, 9-checkbox source lists, and 5-option claim quizzes.
    /// - Mounts an authentic 2005 Vietnamese wooden clipboard holding the full original F101 sheet + real clipped 2005
    ///   evidence document beside it + a physical wooden tool tray (Blue Pen, Red Audit Pencil, Wooden Stamps A/B/C)
    ///   in the left 66% of Minh's live Room 101 view — leaving Beds 1–3 & Bed 4's curtain alive in the right 34%!
    /// - Supports [RMB]/[V] smooth clipboard lowering (Shoulder Peek), manual drag/hold cursive signing ("N. H. Minh"),
    ///   0.55s hold-to-stamp wooden compression, 0.4s phantom "07:40 / AS-05-00" watermark bleed on Branch A,
    ///   handwritten graphite EX01 margin digits, CH02 ink-scar revision history, and CH06 side-by-side E01-B mirror!
    /// </summary>
    public sealed class DiegeticAn02Surface : MonoBehaviour
    {
        private const int OffscreenLayer = 31;
        private const float F101Width = 0.252f;
        private const float F101Height = 0.340f;
        private const float ClipWidth = 0.222f;
        private const float ClipHeight = 0.300f;
        private const float TrayWidth = 0.475f;
        private const float TrayHeight = 0.064f;

        private struct ClickZone
        {
            public string Id;
            public string Label;
            public Rect Uv;
            public int SurfaceKind; // 0 = F101, 1 = ClippedDoc, 2 = ToolTray
            public bool Marked;
        }

        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Font uiFont, uiBold;

        // World 3D rig (positioned naturally in front of camera so right ~34% stays live Room 101!)
        private Transform worldRoot;
        private Vector3 baseAnchorPos;
        private Quaternion baseAnchorRot;
        private float currentPeekBlend;
        private float targetPeekBlend;

        private MeshRenderer f101QuadRenderer;
        private MeshCollider f101QuadCollider;
        private Material f101SurfaceMat;

        private MeshRenderer slipQuadRenderer;
        private MeshCollider slipQuadCollider;
        private Material slipSurfaceMat;
        private GameObject paperclipBridge3D;

        private MeshRenderer trayQuadRenderer;
        private MeshCollider trayQuadCollider;
        private Material traySurfaceMat;

        private Material boardBackMat;
        private Material clipBarMat;
        private Material trayWoodMat;
        private Light localReadLight;
        private float baseReadLightIntensity = 0.26f;
        private Shader closeUpHeroShader;
        private MinhSigningHandController signingHand;
        private bool reducedMotionMode;

        // Offscreen RT #1: Authentic F101 Sheet (1024 x 1360) — NO DecisionBox covering lower half!
        private RenderTexture f101Rt;
        private GameObject f101Overlays;
        internal const string LanMargin = "Em chừa một dòng cho anh.";
        private bool readingClose;
        private float readingBlend;
        internal bool ReadingClose => readingClose;
        private GameObject f101OffscreenRoot;
        private Camera f101Cam;
        private RawImage f101BaseImage;
        private GameObject f101ZeroInkRoot;
        private DiegeticInkGraphic f101ZeroOvalInk;
        private DiegeticInkGraphic f101ZeroStrikeInk;
        private DiegeticInkGraphic f101BridgeStartInk;
        // Authentic EX01 margin graphite line (blank lower-right margin below stamp)
        private GameObject f101Ex01Root;
        private GameObject f101Ex01Highlight;
        private readonly DiegeticInkGraphic[] f101Ex01DigitInks = new DiegeticInkGraphic[4];
        private DiegeticInkGraphic f101Ex01UnderlineInk;
        // Authentic lower half overlays: 2-slot handwritten clinical note + live cursive signature + phantom 07:40 + scar + stamp
        private Text f101LedgerLine;
        private GameObject f101NoteRow;
        private Image f101ScopeBg, f101VerdictBg;
        private Text f101ScopeText, f101VerdictText;
        private GameObject f101SignGuideBg;
        private Text f101SignPromptText;
        private DiegeticInkGraphic f101SignInk;
        internal bool HasVisibleSignature => f101SignInk != null && f101SignInk.gameObject.activeInHierarchy &&
            f101SignInk.RevealProgress > .005f;
        private Text f101Phantom0740Text;
        private GameObject f101ScarBadge;
        private Text f101ScarText;
        private DiegeticInkGraphic f101ScarCrossInk;
        private GameObject f101StampTargetFrame;
        private Image f101StampProgressFill;
        private Text f101StampTargetHint;
        private GameObject f101CommittedSeal;
        private Image f101CommittedSealOutline;
        private Text f101CommittedSealText;

        // Offscreen RT #2: Real Clipped 2005 Document Sheet (768 x 1040)
        private RenderTexture slipRt;
        private GameObject slipOffscreenRoot;
        private Camera slipCam;
        private RawImage clipDocImage;
        private GameObject clipEmptyPlaceholder;
        private Text clipEmptyText;
        private GameObject clipCardBoxRoot;
        private DiegeticInkGraphic clipCardBoxInk;
        private DiegeticInkGraphic clipBridgeEndInk;
        private GameObject clipFieldNotePanel;
        private Text clipFieldNoteText;
        private GameObject clipCh06Banner;
        private Text clipCh06BannerText;
        private readonly List<(GameObject go, Image bg, Text lbl)> clipDocTabSlots = new();

        // Offscreen RT #3: Physical Wooden Ward Tool Tray (1024 x 160)
        private RenderTexture trayRt;
        private GameObject trayOffscreenRoot;
        private Camera trayCam;
        private readonly Image[] traySlotBgs = new Image[5];
        private readonly Image[] traySlotAccent = new Image[5];
        private readonly Text[] traySlotTitles = new Text[5];
        private readonly Text[] traySlotSubs = new Text[5];
        private readonly GameObject[] trayPhysicalTools = new GameObject[5];
        private MaterialPropertyBlock trayToolMpb;

        private readonly List<ClickZone> activeZones = new(24);
        private bool active;
        private bool sharpnessAcquired;
        private int openedFrame = -1;
        private string hoveredZoneId;
        private Vector2 hoveredZoneUv;
        private int hoveredSurfaceKind = -1;
        private Action<string> onZoneClicked;
        private bool pointerHeldOnSign;
        private bool pointerHeldOnStamp;
        private float lastMouseScreenX;

        public bool IsActive => active;
        public string HoveredZoneId => hoveredZoneId;
        public bool InputBlocked { get; set; }
        public float CurrentPeekBlend => currentPeekBlend;
        public bool IsHoldingSignPointer => pointerHeldOnSign;
        public bool IsHoldingStampPointer => pointerHeldOnStamp;
        internal MinhSigningHandController SigningHand => signingHand;
        internal Rect SignZoneUv => new(0.105f, 0.214f, 0.420f, 0.059f);
        internal Rect StampZoneUv => new(0.555f, 0.160f, 0.365f, 0.160f);

        public Action<float, bool> OnSignDragSample; // (deltaProgress, isHeld)
        public Action<bool> OnStampHoldSample;       // (isHeld)

        public void Initialize(Camera camera, EnvironmentalAudio audio, Shader closeUpShader = null,
            GameObject handTemplate = null, GameObject penTemplate = null, GameObject stampTemplate = null)
        {
            eye = camera;
            audioBus = audio;
            closeUpHeroShader = closeUpShader;
            uiFont = Resources.Load<Font>("CTCC/BeVietnamPro-Regular");
            uiBold = Resources.Load<Font>("CTCC/BeVietnamPro-SemiBold");

            if (eye != null) eye.cullingMask &= ~(1 << OffscreenLayer);

            BuildWorldSurfaceQuads();
            BuildPhysicalTrayTools(penTemplate, stampTemplate);
            BuildOffscreenF101Canvas();
            BuildOffscreenSlipCanvas();
            BuildOffscreenTrayCanvas();

            signingHand = gameObject.AddComponent<MinhSigningHandController>();
            signingHand.Initialize(worldRoot, f101QuadRenderer.transform, slipQuadRenderer.transform,
                handTemplate, penTemplate, stampTemplate);

            worldRoot.gameObject.SetActive(false);
            if (localReadLight != null) localReadLight.enabled = false;
        }

        /// <summary>
        /// Opens the live 3/4 handheld F101 clipboard anchored naturally in front of the player camera
        /// so the left 66% holds F101 + real clipped evidence + wooden tool tray while the right 34% stays live Room 101!
        /// </summary>
        public void Open(Vector3 cameraPos, Quaternion cameraRot, Texture baseF101Texture, Volume activeGrade,
            bool reducedMotion, Action<string> onClickZone)
        {
            onZoneClicked = onClickZone;
            openedFrame = Time.frameCount;
            hoveredZoneId = null;
            hoveredSurfaceKind = -1;
            pointerHeldOnSign = false;
            pointerHeldOnStamp = false;
            reducedMotionMode = reducedMotion;
            currentPeekBlend = 0f;
            targetPeekBlend = 0f;

            // Anchor clipboard in left-center of camera frustum (0.545m out, -0.148m left, -0.010m down)
            // angled gently inward so left ~64% holds clipboard+evidence+tray while right ~36% breathes live Room 101!
            Vector3 fwd = cameraRot * Vector3.forward;
            Vector3 right = cameraRot * Vector3.right;
            Vector3 up = cameraRot * Vector3.up;
            baseAnchorPos = cameraPos + fwd * 0.545f - right * 0.148f - up * 0.010f;
            // Quad front (-Z local) faces camera! So local +Z points away from camera along fwd.
            baseAnchorRot = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(2.5f, -6.5f, 0f);
            worldRoot.SetPositionAndRotation(baseAnchorPos, baseAnchorRot);

            if (f101BaseImage != null && baseF101Texture != null)
                f101BaseImage.texture = baseF101Texture;

            if (!active)
            {
                active = true;
                InspectionSharpnessGuard.Acquire(activeGrade, allowBackgroundSoften: !reducedMotion);
                sharpnessAcquired = true;
            }

            worldRoot.gameObject.SetActive(true);
            float comp = InspectionLightingRig.AmbientCompensation(baseAnchorPos);
            baseReadLightIntensity = 0.25f * comp;
            if (localReadLight != null)
            {
                localReadLight.enabled = true;
                localReadLight.intensity = baseReadLightIntensity;
                localReadLight.color = new Color(0.90f, 0.96f, 0.92f);
            }
            if (signingHand != null)
            {
                signingHand.SetReducedMotion(reducedMotion);
                signingHand.ResetForOpen(startWithStamp: false);
            }
        }

        /// <summary>
        /// Backward-compatible overload for stress/legacy callers passing only a world center.
        /// </summary>
        public void Open(Vector3 clipboardCenter, Texture baseF101Texture, Volume activeGrade, bool reducedMotion,
            Action<string> onClickZone)
        {
            Vector3 camPos = eye != null ? eye.transform.position : clipboardCenter + new Vector3(0.55f, 0f, 0f);
            Quaternion camRot = eye != null ? eye.transform.rotation : Quaternion.LookRotation(Vector3.left, Vector3.up);
            Open(camPos, camRot, baseF101Texture, activeGrade, reducedMotion, onClickZone);
        }

        public void UpdateAnchorForCamera(Vector3 cameraPos, Quaternion cameraRot)
        {
            if (!active || worldRoot == null) return;
            Vector3 fwd = cameraRot * Vector3.forward;
            Vector3 right = cameraRot * Vector3.right;
            Vector3 up = cameraRot * Vector3.up;
            // Move the actual pair of sheets, clips, tool tray and hands together. Projection,
            // signing and hit tests continue to use the same real surfaces at either distance.
            float focus = Mathf.SmoothStep(0f, 1f, readingBlend) * (1f - currentPeekBlend);
            float tan = Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * .5f);
            float near = Mathf.Max(.325f, Mathf.Max(.243f, .30f / eye.aspect) / tan);
            float far = Mathf.Max(.545f, .44f / (eye.aspect * tan));
            baseAnchorPos = cameraPos + fwd * Mathf.Lerp(far, near, focus)
                - right * Mathf.Lerp(.148f, .008f, focus) - up * Mathf.Lerp(.010f, -.004f, focus);
            baseAnchorRot = Quaternion.LookRotation(fwd, up) * Quaternion.Euler(2.5f, -6.5f, 0f);
            if (focus > 0f) baseAnchorRot = Quaternion.Slerp(baseAnchorRot, cameraRot, focus);
            ApplyPeekTransform();
        }

        internal void SetReadingClose(bool value)
        {
            if (!active || InputBlocked || pointerHeldOnSign || pointerHeldOnStamp) return;
            readingClose = value;
            if (reducedMotionMode) readingBlend = value ? 1f : 0f;
        }

        public void SetPeekTarget(float blend01)
        {
            targetPeekBlend = Mathf.Clamp01(blend01);
            if (reducedMotionMode)
            {
                currentPeekBlend = targetPeekBlend;
                ApplyPeekTransform();
            }
        }

        public void SetAmbientTubeLighting(float multiplier, Color tint)
        {
            if (localReadLight == null || !active) return;
            localReadLight.intensity = baseReadLightIntensity * Mathf.Clamp(multiplier, 0.12f, 1.35f);
            localReadLight.color = tint;
        }

        private void ApplyPeekTransform()
        {
            if (worldRoot == null) return;
            float p = Mathf.SmoothStep(0f, 1f, currentPeekBlend);
            Vector3 dropOffset = baseAnchorRot * new Vector3(-0.04f * p, -0.31f * p, -0.05f * p);
            Quaternion tilt = Quaternion.Euler(34f * p, -8f * p, 4f * p);
            worldRoot.SetPositionAndRotation(baseAnchorPos + dropOffset, baseAnchorRot * tilt);
            signingHand?.SetPeekBlend(p);
        }

        public void Close()
        {
            readingClose = false;
            readingBlend = 0f;
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
            active = false;
            hoveredZoneId = null;
            hoveredSurfaceKind = -1;
            pointerHeldOnSign = false;
            pointerHeldOnStamp = false;
            onZoneClicked = null;
            OnSignDragSample = null;
            OnStampHoldSample = null;
            activeZones.Clear();
            signingHand?.ReleaseCaptureLock();
            if (worldRoot != null) worldRoot.gameObject.SetActive(false);
            if (localReadLight != null) localReadLight.enabled = false;
        }

        public void PlayStampPressNow(bool instant = false)
        {
            if (signingHand == null || !active) return;
            signingHand.PlayStampPress(StampZoneUv, instant);
        }

        public void SetSomaticTremor(float tremor01) => signingHand?.SetSomaticTremor(tremor01);

        internal void SetCaptureDemoPose(MinhSigningHandController.ActionMode demoMode, float progress)
        {
            if (signingHand == null || !active) return;
            Rect uv = demoMode switch
            {
                MinhSigningHandController.ActionMode.CircleZero => new Rect(0.10f, 0.405f, 0.82f, 0.095f),
                MinhSigningHandController.ActionMode.StampPress or MinhSigningHandController.ActionMode.HoverStamp => StampZoneUv,
                _ => SignZoneUv
            };
            signingHand.SetCaptureDemoPose(demoMode, uv, progress);
            if (f101SignInk != null && demoMode == MinhSigningHandController.ActionMode.CursiveSign)
            {
                f101SignInk.gameObject.SetActive(true);
                f101SignInk.RevealProgress = progress;
                if (f101SignPromptText != null) f101SignPromptText.text = "";
                RenderOffscreenNow();
            }
        }

        public void Redraw(in An02SurfaceState state)
        {
            if (!active) return;
            activeZones.Clear();
            signingHand?.SetTool(state.ActiveTool);
            RedrawF101Sheet(state);
            RedrawClippedDocument(state);
            RedrawToolTray(state);
            if (paperclipBridge3D != null)
                paperclipBridge3D.SetActive(state.ContradictionBridged && !string.IsNullOrEmpty(state.ClippedObsId));
            RenderOffscreenNow();
        }

        /// <summary>
        /// Deterministic click hook for QA / InputQA verification (routes through exact same zone click pipeline).
        /// </summary>
        internal bool TriggerZoneById(string zoneId)
        {
            if (!active || InputBlocked || string.IsNullOrEmpty(zoneId)) return false;
            for (int i = 0; i < activeZones.Count; i++)
            {
                if (activeZones[i].Id == zoneId)
                {
                    InvokeZone(zoneId);
                    return true;
                }
            }
            return false;
        }

        internal int ActiveZoneCount => activeZones.Count;

        public void ProjectHotspots(List<ProjectedHotspot3D> output)
        {
            output.Clear();
            if (!active || eye == null || currentPeekBlend > 0.35f) return;
            for (int i = 0; i < activeZones.Count; i++)
            {
                var z = activeZones[i];
                Vector3 worldPt = ZoneWorldPoint(z);
                Vector3 sp = eye.WorldToScreenPoint(worldPt);
                if (sp.z <= 0.05f) continue;
                output.Add(new ProjectedHotspot3D(z.Id, z.Label, sp, hoveredZoneId == z.Id, z.Marked));
            }
        }

        private Vector3 ZoneWorldPoint(in ClickZone z)
        {
            Transform quadTf = z.SurfaceKind == 1 ? slipQuadRenderer.transform
                : z.SurfaceKind == 2 ? trayQuadRenderer.transform
                : f101QuadRenderer.transform;
            float u = z.Uv.center.x - 0.5f;
            float v = z.Uv.center.y - 0.5f;
            return quadTf.TransformPoint(new Vector3(u, v, -0.002f));
        }

        private void Update()
        {
            if (!active || eye == null) return;

            float dt = Time.unscaledDeltaTime;
            readingBlend = Mathf.MoveTowards(readingBlend, readingClose ? 1f : 0f, dt * 4.5f);
            float peekSpeed = reducedMotionMode ? 30f : 9.5f;
            if (!Mathf.Approximately(currentPeekBlend, targetPeekBlend))
            {
                currentPeekBlend = Mathf.MoveTowards(currentPeekBlend, targetPeekBlend, dt * peekSpeed);
                ApplyPeekTransform();
            }

            if (signingHand != null)
            {
                signingHand.Tick(dt);
                if (signingHand.ConsumeInkDirty() && f101SignInk != null)
                {
                    f101SignInk.gameObject.SetActive(true);
                    f101SignInk.RevealProgress = signingHand.SignatureProgress;
                    RenderOffscreenNow();
                }
            }

            if (InputBlocked || Time.frameCount == openedFrame || currentPeekBlend > 0.35f)
            {
                if (pointerHeldOnSign) { pointerHeldOnSign = false; OnSignDragSample?.Invoke(0f, false); }
                if (pointerHeldOnStamp) { pointerHeldOnStamp = false; OnStampHoldSample?.Invoke(false); }
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pointer = mouse.position.ReadValue();
            bool overUiChip = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector3 hoverWorld = Vector3.zero;
            hoveredZoneId = overUiChip ? null : RaycastZone(pointer, out hoverWorld, out hoveredSurfaceKind, out hoveredZoneUv);
            if (signingHand != null && !overUiChip && hoverWorld.sqrMagnitude > 0.0001f && hoveredSurfaceKind != 2)
                signingHand.SetHoverTarget(worldRoot.InverseTransformPoint(hoverWorld));

            // Tactile manual drag/hold signing on the real N. H. Minh signature line
            if (pointerHeldOnSign)
            {
                if (!mouse.leftButton.isPressed)
                {
                    pointerHeldOnSign = false;
                    OnSignDragSample?.Invoke(0f, false);
                }
                else
                {
                    // Combine forward mouse drag + gentle hold progress so both drag-writing and hold-writing feel organic!
                    float dx = Mathf.Max(0f, pointer.x - lastMouseScreenX);
                    lastMouseScreenX = pointer.x;
                    float dragStep = dx / Mathf.Max(140f, Screen.width * 0.145f);
                    float holdStep = dt * 0.62f;
                    OnSignDragSample?.Invoke(Mathf.Max(dragStep, holdStep), true);
                }
                return;
            }

            // Tactile 0.55s hold-to-stamp compression on the wooden hospital stamp box
            if (pointerHeldOnStamp)
            {
                if (!mouse.leftButton.isPressed)
                {
                    pointerHeldOnStamp = false;
                    OnStampHoldSample?.Invoke(false);
                }
                else
                {
                    OnStampHoldSample?.Invoke(true);
                }
                return;
            }

            if (!overUiChip && mouse.leftButton.wasPressedThisFrame && !string.IsNullOrEmpty(hoveredZoneId))
            {
                if (hoveredZoneId == "SIGN_LINE_HOLD")
                {
                    pointerHeldOnSign = true;
                    lastMouseScreenX = pointer.x;
                    OnSignDragSample?.Invoke(0.02f, true);
                    return;
                }
                if (hoveredZoneId == "STAMP_BOX_HOLD")
                {
                    pointerHeldOnStamp = true;
                    OnStampHoldSample?.Invoke(true);
                    return;
                }
                InvokeZone(hoveredZoneId);
            }
        }

        private void InvokeZone(string zoneId)
        {
            if (signingHand != null && FindZoneUv(zoneId, out int kind, out Rect uv))
            {
                if (zoneId == "MARK_ZERO")
                    signingHand.PlayCircleZero(uv, reducedMotionMode);
                else if (zoneId == "MARK_CARD")
                    signingHand.PlayBoxMark(uv, onSlip: true, reducedMotionMode);
                else if (zoneId == "LINK_CONTRADICTION")
                    signingHand.PlayStrikeThrough(new Rect(0.10f, 0.405f, 0.82f, 0.095f), onSlip: false, reducedMotionMode);
                else if (zoneId == "SIGN_NAME")
                    signingHand.PlayCursiveSignature(SignZoneUv, reducedMotionMode);
                else if (zoneId == "SIGN_STAMP")
                    signingHand.PlayStampPress(StampZoneUv, reducedMotionMode);
                else if (zoneId is ("NOTE_SCOPE" or "NOTE_VERDICT" or "EX01_MARGIN") ||
                         zoneId.StartsWith("EX01_D", StringComparison.Ordinal))
                    signingHand.PlayCheckMark(uv, onSlip: kind == 1, reducedMotionMode);
            }

            if (audioBus != null && worldRoot != null && zoneId != "SIGN_STAMP" && zoneId != "STAMP_BOX_HOLD")
            {
                string sfx = zoneId switch
                {
                    "MARK_ZERO" or "MARK_CARD" or "LINK_CONTRADICTION" or "NOTE_SCOPE" or "NOTE_VERDICT" or "SIGN_NAME" => "signaturePen",
                    "EX01_MARGIN" or "EX01_SUBMIT" => "pencilTap",
                    var z when z.StartsWith("TOOL_", StringComparison.Ordinal) => "clipTouch",
                    _ => "paperFlip"
                };
                audioBus.From(sfx, worldRoot.position, 0.56f);
            }
            onZoneClicked?.Invoke(zoneId);
        }

        private bool FindZoneUv(string zoneId, out int surfaceKind, out Rect uv)
        {
            for (int i = 0; i < activeZones.Count; i++)
            {
                if (activeZones[i].Id == zoneId)
                {
                    surfaceKind = activeZones[i].SurfaceKind;
                    uv = activeZones[i].Uv;
                    return true;
                }
            }
            surfaceKind = 0;
            uv = new Rect(0.4f, 0.2f, 0.2f, 0.1f);
            return false;
        }

        private string RaycastZone(Vector2 screenPos, out Vector3 hitWorldPoint, out int surfaceKind, out Vector2 hitUv)
        {
            hitWorldPoint = Vector3.zero;
            surfaceKind = -1;
            hitUv = Vector2.zero;
            Ray ray = eye.ScreenPointToRay(screenPos);
            if (trayQuadCollider != null && trayQuadCollider.Raycast(ray, out var hitT, 3.0f))
            {
                hitWorldPoint = hitT.point;
                surfaceKind = 2;
                hitUv = hitT.textureCoord;
                for (int i = activeZones.Count - 1; i >= 0; i--)
                    if (activeZones[i].SurfaceKind == 2 && activeZones[i].Uv.Contains(hitUv))
                        return activeZones[i].Id;
            }
            if (f101QuadCollider != null && f101QuadCollider.Raycast(ray, out var hitF, 3.0f))
            {
                hitWorldPoint = hitF.point;
                surfaceKind = 0;
                hitUv = hitF.textureCoord;
                for (int i = activeZones.Count - 1; i >= 0; i--)
                    if (activeZones[i].SurfaceKind == 0 && activeZones[i].Uv.Contains(hitUv))
                        return activeZones[i].Id;
            }
            if (slipQuadCollider != null && slipQuadCollider.Raycast(ray, out var hitS, 3.0f))
            {
                hitWorldPoint = hitS.point;
                surfaceKind = 1;
                hitUv = hitS.textureCoord;
                for (int i = activeZones.Count - 1; i >= 0; i--)
                    if (activeZones[i].SurfaceKind == 1 && activeZones[i].Uv.Contains(hitUv))
                        return activeZones[i].Id;
            }
            return null;
        }

        private void BuildWorldSurfaceQuads()
        {
            worldRoot = new GameObject("CTCC_DiegeticAn02Surface").transform;
            worldRoot.SetParent(transform, false);

            var lit = closeUpHeroShader
                      ?? Shader.Find("CTCC/CloseUpHeroPBR")
                      ?? Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("Universal Render Pipeline/Unlit")
                      ?? Shader.Find("Sprites/Default");
            bool isCloseUp = lit != null && lit.name == "CTCC/CloseUpHeroPBR";
            var paperNormal = Resources.Load<Texture2D>("CTCC/PaperFiber_Normal");

            // 1. Live Authentic F101 Sheet Quad (left side of handheld clipboard pair)
            f101Rt = CreatePaperRt("CTCC_An02F101LiveRT", 1024, 1360);
            f101SurfaceMat = CreatePaperMat(lit, "CTCC_An02F101LiveMat", f101Rt, paperNormal, isCloseUp, 0.28f);

            var f101Go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            f101Go.name = "An02_F101_InteractiveSheet";
            f101Go.transform.SetParent(worldRoot, false);
            f101Go.transform.localPosition = new Vector3(-0.128f, 0.028f, 0f);
            f101Go.transform.localRotation = Quaternion.identity;
            f101Go.transform.localScale = new Vector3(F101Width, F101Height, 1f);
            f101QuadRenderer = f101Go.GetComponent<MeshRenderer>();
            f101QuadRenderer.sharedMaterial = f101SurfaceMat;
            f101QuadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            f101QuadCollider = f101Go.GetComponent<MeshCollider>();

            // Dark-wood hospital clipboard backing + brushed steel spring clip behind F101
            boardBackMat = MakeSolidMat(lit, "An02BoardWoodMat", new Color(0.22f, 0.14f, 0.09f, 1f), 0f, 0.22f, isCloseUp, 0f, 0.44f, 74f);
            clipBarMat = MakeSolidMat(lit, "An02MetalClipMat", new Color(0.60f, 0.58f, 0.54f, 1f), 0.80f, 0.52f, isCloseUp, 3f, 0.38f, 108f);
            trayWoodMat = MakeSolidMat(lit, "An02TrayWoodMat", new Color(0.16f, 0.11f, 0.08f, 1f), 0f, 0.28f, isCloseUp, 0f, 0.36f, 68f);

            AddDecorCube(worldRoot, "An02_WoodenClipboardBack", new Vector3(-0.128f, 0.033f, 0.0045f),
                new Vector3(F101Width + 0.026f, F101Height + 0.036f, 0.007f), boardBackMat);
            AddDecorCube(worldRoot, "An02_MetalSpringClip", new Vector3(-0.128f, 0.028f + F101Height * 0.5f + 0.006f, -0.003f),
                new Vector3(0.092f, 0.024f, 0.008f), clipBarMat);

            // 2. Real Clipped 2005 Document Sheet Quad (immediately right of F101, leaving far-right 34% open to live Room 101!)
            slipRt = CreatePaperRt("CTCC_An02ClipDocLiveRT", 768, 1040);
            slipSurfaceMat = CreatePaperMat(lit, "CTCC_An02ClipDocLiveMat", slipRt, paperNormal, isCloseUp, 0.24f);

            var slipGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            slipGo.name = "An02_ClippedDocument_Sheet";
            slipGo.transform.SetParent(worldRoot, false);
            slipGo.transform.localPosition = new Vector3(0.124f, 0.022f, -0.005f);
            slipGo.transform.localRotation = Quaternion.Euler(0f, -3.5f, -0.9f);
            slipGo.transform.localScale = new Vector3(ClipWidth, ClipHeight, 1f);
            slipQuadRenderer = slipGo.GetComponent<MeshRenderer>();
            slipQuadRenderer.sharedMaterial = slipSurfaceMat;
            slipQuadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            slipQuadCollider = slipGo.GetComponent<MeshCollider>();

            AddDecorCube(slipGo.transform, "An02_ClipDocBack", new Vector3(0f, 0.01f, 0.005f),
                new Vector3(1.07f, 1.07f, 0.005f), boardBackMat);
            AddDecorCube(slipGo.transform, "An02_ClipDocSpring", new Vector3(0f, 0.515f, -0.003f),
                new Vector3(0.32f, 0.068f, 0.008f), clipBarMat);

            // Physical 3D metal paperclip snapping both documents together once contradiction is bridged!
            paperclipBridge3D = new GameObject("An02_PaperclipBridge3D");
            paperclipBridge3D.transform.SetParent(worldRoot, false);
            paperclipBridge3D.transform.localPosition = new Vector3(0.004f, 0.015f, -0.009f);
            paperclipBridge3D.transform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            AddDecorCube(paperclipBridge3D.transform, "ClipWireTop", new Vector3(0f, 0.008f, 0f), new Vector3(0.044f, 0.003f, 0.003f), clipBarMat);
            AddDecorCube(paperclipBridge3D.transform, "ClipWireBot", new Vector3(0f, -0.008f, 0f), new Vector3(0.044f, 0.003f, 0.003f), clipBarMat);
            AddDecorCube(paperclipBridge3D.transform, "ClipWireEndL", new Vector3(-0.021f, 0f, 0f), new Vector3(0.003f, 0.018f, 0.003f), clipBarMat);
            AddDecorCube(paperclipBridge3D.transform, "ClipWireEndR", new Vector3(0.021f, 0f, 0f), new Vector3(0.003f, 0.018f, 0.003f), clipBarMat);
            paperclipBridge3D.SetActive(false);

            // 3. Physical Wooden Ward Tool Tray along bottom edge (5 physical tools: Blue Pen, Red Pencil, Stamps A/B/C)
            trayRt = CreatePaperRt("CTCC_An02ToolTrayLiveRT", 1536, 240);
            traySurfaceMat = CreatePaperMat(lit, "CTCC_An02ToolTrayLiveMat", trayRt, null, isCloseUp: false, 0.10f);
            traySurfaceMat.SetColor("_BaseColor", new Color(0.95f, 0.93f, 0.89f, 1f));
            traySurfaceMat.SetColor("_EmissionColor", new Color(0.20f, 0.19f, 0.17f, 1f));

            var trayGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            trayGo.name = "An02_WoodenToolTray_Interactive";
            trayGo.transform.SetParent(worldRoot, false);
            trayGo.transform.localPosition = new Vector3(-0.024f, -0.184f, -0.015f);
            trayGo.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            trayGo.transform.localScale = new Vector3(TrayWidth, TrayHeight, 1f);
            trayQuadRenderer = trayGo.GetComponent<MeshRenderer>();
            trayQuadRenderer.sharedMaterial = traySurfaceMat;
            trayQuadRenderer.shadowCastingMode = ShadowCastingMode.Off;
            trayQuadCollider = trayGo.GetComponent<MeshCollider>();

            AddDecorCube(trayGo.transform, "An02_TrayWoodBase", new Vector3(0f, -0.02f, 0.008f),
                new Vector3(1.03f, 1.16f, 0.014f), trayWoodMat);
            // 3D Recessed wooden tray outer molding & 4 brushed metal compartment dividers (colliders stripped in AddDecorCube)
            AddDecorCube(trayGo.transform, "An02_TrayRimTop", new Vector3(0f, 0.53f, -0.0045f),
                new Vector3(1.03f, 0.09f, 0.011f), trayWoodMat);
            AddDecorCube(trayGo.transform, "An02_TrayRimBot", new Vector3(0f, -0.55f, -0.0055f),
                new Vector3(1.03f, 0.11f, 0.013f), trayWoodMat);
            AddDecorCube(trayGo.transform, "An02_TrayRimL", new Vector3(-0.505f, -0.01f, -0.0045f),
                new Vector3(0.024f, 1.16f, 0.011f), trayWoodMat);
            AddDecorCube(trayGo.transform, "An02_TrayRimR", new Vector3(0.505f, -0.01f, -0.0045f),
                new Vector3(0.024f, 1.16f, 0.011f), trayWoodMat);
            for (int d = 0; d < 4; d++)
            {
                float divU = -0.298f + d * 0.195f;
                AddDecorCube(trayGo.transform, "An02_TrayDivider_" + d, new Vector3(divU, -0.01f, -0.0038f),
                    new Vector3(0.007f, 0.96f, 0.009f), clipBarMat);
            }

            // Subtle ward-fluorescent-matched reading light (dynamically modulated by Room 101 tube sag/flicker!)
            var lGo = new GameObject("An02WardTubeBounce");
            lGo.transform.SetParent(worldRoot, false);
            lGo.transform.localPosition = new Vector3(-0.04f, 0.24f, -0.44f);
            localReadLight = lGo.AddComponent<Light>();
            localReadLight.type = LightType.Point;
            localReadLight.range = 1.45f;
            localReadLight.intensity = 0.25f;
            localReadLight.color = new Color(0.90f, 0.96f, 0.92f);
            localReadLight.shadows = LightShadows.None;
        }

        private static RenderTexture CreatePaperRt(string name, int w, int h)
        {
            var rt = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32)
            {
                name = name,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 16,
                useMipMap = true,
                autoGenerateMips = true,
                mipMapBias = -0.5f
            };
            rt.Create();
            return rt;
        }

        private static Material CreatePaperMat(Shader shader, string name, RenderTexture rt, Texture2D paperNormal,
            bool isCloseUp, float inkSpec)
        {
            var m = new Material(shader) { name = name };
            m.SetTexture("_BaseMap", rt);
            m.SetColor("_BaseColor", new Color(0.88f, 0.87f, 0.83f, 1f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.05f);
            if (paperNormal != null)
            {
                m.SetTexture("_BumpMap", paperNormal);
                m.SetFloat("_BumpScale", 0.16f);
                m.EnableKeyword("_NORMALMAP");
            }
            if (isCloseUp)
            {
                m.SetFloat("_MicroProfile", 4f);
                m.SetFloat("_MicroStrength", 0.34f);
                m.SetFloat("_MicroScale", 96f);
                m.SetFloat("_MicroFadeStart", 0.7f);
                m.SetFloat("_MicroFadeEnd", 1.9f);
                m.SetFloat("_CavityStrength", 0.08f);
                m.SetFloat("_InkSpecBoost", inkSpec);
                m.SetFloat("_OcclusionStrength", 0.55f);
            }
            m.SetTexture("_EmissionMap", rt);
            m.SetColor("_EmissionColor", new Color(0.075f, 0.080f, 0.074f, 1f));
            m.EnableKeyword("_EMISSION");
            return m;
        }

        private static Material MakeSolidMat(Shader shader, string name, Color col, float met, float sm,
            bool isCloseUp, float profile, float microStr, float microScale)
        {
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", col);
            m.SetFloat("_Metallic", met);
            m.SetFloat("_Smoothness", sm);
            if (isCloseUp)
            {
                m.SetFloat("_MicroProfile", profile);
                m.SetFloat("_MicroStrength", microStr);
                m.SetFloat("_MicroScale", microScale);
                m.SetFloat("_MicroFadeStart", 0.7f);
                m.SetFloat("_MicroFadeEnd", 1.9f);
                m.SetFloat("_BumpScale", 0f);
            }
            return m;
        }

        private static void AddDecorCube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private void BuildOffscreenF101Canvas()
        {
            f101OffscreenRoot = BuildOffscreenRoot("CTCC_An02F101_Offscreen", new Vector3(0f, -640f, 0f),
                f101Rt, new Vector2(1024f, 1360f), new Color(0.91f, 0.89f, 0.83f, 1f), out f101Cam, out var root);

            // 1. Original unmodified scanned 2005 F101 hospital handover form (ZERO opaque quiz box covering it!)
            var baseGo = new GameObject("BaseF101", typeof(RectTransform), typeof(RawImage));
            baseGo.transform.SetParent(root, false);
            var baseRt = baseGo.GetComponent<RectTransform>();
            baseRt.anchorMin = Vector2.zero; baseRt.anchorMax = Vector2.one;
            baseRt.offsetMin = Vector2.zero; baseRt.offsetMax = Vector2.zero;
            f101BaseImage = baseGo.GetComponent<RawImage>();
            f101BaseImage.color = Color.white;

            // DEC-V48-NARRATIVE-POLISH-01. Between the nurse's name and the header
            // rule (y=354..392 on the 1360 px form). Ink is part of the page, never evidence.
            var margin = RectOf(root, "LanMargin", new Vector2(.481f, .711f), new Vector2(.933f, .741f));
            margin.localRotation = Quaternion.Euler(0f, 0f, 1.05f);
            var note = MakeText(margin, LanMargin, 26, new Color32(74, 31, 111, 248), TextAnchor.MiddleRight, false);
            note.fontStyle = FontStyle.Italic;
            note.horizontalOverflow = HorizontalWrapMode.Overflow;
            note.verticalOverflow = VerticalWrapMode.Overflow;
            root = RectOf(root, "WorkingMarks", Vector2.zero, Vector2.one);
            f101Overlays = root.gameObject;

            // 2. Authentic EX01 graphite margin line tucked cleanly in the 100% blank lower-right margin below the hospital stamp
            var exBox = RectOf(root, "Ex01Margin", new Vector2(0.555f, 0.068f), new Vector2(0.922f, 0.144f));
            f101Ex01Root = exBox.gameObject;
            f101Ex01Highlight = MakePanel(exBox, "Ex01Focus", Vector2.zero, Vector2.one, new Color(0.86f, 0.82f, 0.68f, 0.38f)).gameObject;
            var exOut = f101Ex01Highlight.AddComponent<Outline>();
            exOut.effectColor = new Color(0.24f, 0.23f, 0.20f, 0.50f);
            exOut.effectDistance = new Vector2(1.5f, -1.5f);
            MakeText(RectOf(exBox, "ExLbl", new Vector2(0.03f, 0.60f), new Vector2(0.97f, 0.96f)),
                "Giờ kiểm đối chiếu (chì):", 16, new Color(0.24f, 0.23f, 0.20f, 0.88f), TextAnchor.MiddleLeft, bold: false);
            MakeText(RectOf(exBox, "ExBaseLine", new Vector2(0.03f, 0.04f), new Vector2(0.97f, 0.56f)),
                "____  g  ____", 28, new Color(0.32f, 0.30f, 0.26f, 0.55f), TextAnchor.MiddleCenter, bold: false);

            float[] dx = { 0.14f, 0.30f, 0.56f, 0.72f };
            for (int i = 0; i < 4; i++)
            {
                var dRt = RectOf(exBox, "ExDigit_" + i, new Vector2(dx[i], 0.10f), new Vector2(dx[i] + 0.15f, 0.68f));
                f101Ex01DigitInks[i] = dRt.gameObject.AddComponent<DiegeticInkGraphic>();
                f101Ex01DigitInks[i].raycastTarget = false;
            }
            var ulRt = RectOf(exBox, "ExUnderline", new Vector2(0.10f, 0.02f), new Vector2(0.90f, 0.24f));
            f101Ex01UnderlineInk = ulRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101Ex01UnderlineInk.raycastTarget = false;
            foreach (var st in DiegeticInkGraphic.GraphiteDoubleUnderline)
                f101Ex01UnderlineInk.AddPath(st.pts, 3.2f, new Color32(48, 48, 46, 225), st.sT, st.eT);
            f101Ex01UnderlineInk.gameObject.SetActive(false);

            // 3. Hand-drawn circle & double-strike directly over the "0 (Khong con ton dong)" box (y=[0.40..0.50])
            f101ZeroInkRoot = RectOf(root, "ZeroInkOverlay", new Vector2(0.455f, 0.402f), new Vector2(0.915f, 0.496f)).gameObject;
            var ovalRt = RectOf((RectTransform)f101ZeroInkRoot.transform, "ZeroOval", Vector2.zero, Vector2.one);
            f101ZeroOvalInk = ovalRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101ZeroOvalInk.raycastTarget = false;
            f101ZeroOvalInk.AddPath(DiegeticInkGraphic.BuildHandDrawnOval(30), 6.2f, new Color32(18, 56, 158, 240));

            var strikeRt = RectOf((RectTransform)f101ZeroInkRoot.transform, "ZeroStrike", new Vector2(0.02f, 0.08f), new Vector2(0.24f, 0.92f));
            f101ZeroStrikeInk = strikeRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101ZeroStrikeInk.raycastTarget = false;
            foreach (var st in DiegeticInkGraphic.DoubleStrikeThrough)
                f101ZeroStrikeInk.AddPath(st.pts, 6.8f, new Color32(174, 30, 26, 240), st.sT, st.eT);
            f101ZeroStrikeInk.gameObject.SetActive(false);

            var bridgeRt = RectOf(root, "F101BridgeOut", new Vector2(0.86f, 0.415f), new Vector2(1.00f, 0.485f));
            f101BridgeStartInk = bridgeRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101BridgeStartInk.raycastTarget = false;
            f101BridgeStartInk.AddPath(new[] { new Vector2(0.05f, 0.48f), new Vector2(0.55f, 0.56f), new Vector2(0.98f, 0.52f) },
                6.0f, new Color32(178, 32, 28, 235));
            f101BridgeStartInk.gameObject.SetActive(false);
            f101ZeroInkRoot.SetActive(false);

            // 4. Handwritten Clinical Ledger Line / 2-Slot Branch C Note cleanly BELOW printed "N. H. Minh" (ZERO text overlap!)
            f101LedgerLine = MakeText(RectOf(root, "LedgerInkLine", new Vector2(0.102f, 0.100f), new Vector2(0.542f, 0.178f)),
                "", 18, new Color(0.09f, 0.22f, 0.56f, 0.95f), TextAnchor.MiddleLeft, bold: false);
            f101LedgerLine.fontStyle = FontStyle.Italic;

            f101NoteRow = RectOf(root, "BranchCNoteRow", new Vector2(0.098f, 0.098f), new Vector2(0.544f, 0.182f)).gameObject;
            f101ScopeBg = MakePanel((RectTransform)f101NoteRow.transform, "ScopeInkSlot",
                new Vector2(0f, 0.52f), new Vector2(1f, 0.98f), new Color(0.88f, 0.85f, 0.76f, 0.88f));
            var scOut = f101ScopeBg.gameObject.AddComponent<Outline>();
            scOut.effectColor = new Color(0.14f, 0.28f, 0.58f, 0.68f);
            scOut.effectDistance = new Vector2(1.5f, -1.5f);
            f101ScopeText = MakeText(f101ScopeBg.rectTransform, "", 15, new Color(0.09f, 0.22f, 0.56f, 1f), TextAnchor.MiddleLeft, bold: true);
            f101ScopeText.fontStyle = FontStyle.Italic;

            f101VerdictBg = MakePanel((RectTransform)f101NoteRow.transform, "VerdictInkSlot",
                new Vector2(0f, 0.02f), new Vector2(1f, 0.48f), new Color(0.88f, 0.85f, 0.76f, 0.88f));
            var vdOut = f101VerdictBg.gameObject.AddComponent<Outline>();
            vdOut.effectColor = new Color(0.64f, 0.16f, 0.14f, 0.68f);
            vdOut.effectDistance = new Vector2(1.5f, -1.5f);
            f101VerdictText = MakeText(f101VerdictBg.rectTransform, "", 15, new Color(0.58f, 0.14f, 0.12f, 1f), TextAnchor.MiddleLeft, bold: true);
            f101VerdictText.fontStyle = FontStyle.Italic;
            f101NoteRow.SetActive(false);

            // 5. Real Signature Line Overlay cleanly ABOVE printed "_________ / N. H. Minh" and BELOW "(Ghi ro tinh trang & ky ten)"!
            var signGuide = MakePanel(root, "SignGuide", new Vector2(0.105f, 0.214f), new Vector2(0.525f, 0.273f), new Color(0.82f, 0.86f, 0.92f, 0.26f));
            var sgOut = signGuide.gameObject.AddComponent<Outline>();
            sgOut.effectColor = new Color(0.12f, 0.26f, 0.58f, 0.55f);
            sgOut.effectDistance = new Vector2(2f, -2f);
            f101SignGuideBg = signGuide.gameObject;
            f101SignPromptText = MakeText(signGuide.rectTransform, "", 18, new Color(0.12f, 0.24f, 0.54f, 0.90f), TextAnchor.MiddleCenter, bold: true);

            // Fleeting 0.4s Phantom "07:40 · AS-05-00" watermark bleed inside paper grain on Branch A!
            f101Phantom0740Text = MakeText(RectOf(root, "Phantom0740", new Vector2(0.105f, 0.212f), new Vector2(0.535f, 0.276f)),
                "07:40  ·  AS-05-00", 28, new Color(0.26f, 0.12f, 0.10f, 0f), TextAnchor.MiddleCenter, bold: true);
            f101Phantom0740Text.fontStyle = FontStyle.Italic;

            var signInkRt = RectOf(root, "LiveCursiveMinh", new Vector2(0.105f, 0.214f), new Vector2(0.525f, 0.274f));
            f101SignInk = signInkRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101SignInk.raycastTarget = false;
            foreach (var st in DiegeticInkGraphic.CursiveMinhSignature)
                f101SignInk.AddPath(st.pts, 5.2f, new Color32(16, 48, 146, 245), st.sT, st.eT);
            f101SignInk.RevealProgress = 0f;
            f101SignInk.gameObject.SetActive(false);

            // 6. First-Decision Ink Scar cleanly between LedgerInkLine and bottom archival footer (shows crossed-out Revision 1!)
            var scarPanel = MakePanel(root, "FirstDecisionScar", new Vector2(0.100f, 0.066f), new Vector2(0.542f, 0.103f), new Color(0.86f, 0.80f, 0.72f, 0.82f));
            var scarOut = scarPanel.gameObject.AddComponent<Outline>();
            scarOut.effectColor = new Color(0.56f, 0.18f, 0.16f, 0.65f);
            scarOut.effectDistance = new Vector2(2f, -2f);
            f101ScarBadge = scarPanel.gameObject;
            f101ScarText = MakeText(scarPanel.rectTransform, "", 14, new Color(0.46f, 0.16f, 0.14f, 0.94f), TextAnchor.MiddleCenter, bold: true);
            var scarCrossRt = RectOf(scarPanel.rectTransform, "ScarCross", Vector2.zero, Vector2.one);
            f101ScarCrossInk = scarCrossRt.gameObject.AddComponent<DiegeticInkGraphic>();
            f101ScarCrossInk.raycastTarget = false;
            foreach (var st in DiegeticInkGraphic.DoubleStrikeThrough)
                f101ScarCrossInk.AddPath(st.pts, 4.4f, new Color32(142, 28, 24, 210), st.sT, st.eT);
            f101ScarBadge.SetActive(false);

            // 7. Stamp Target & Distressed Hospital Rubber Seal directly over lower-right of F101.png (above EX01 margin)!
            var stFrame = MakePanel(root, "StampTarget", new Vector2(0.555f, 0.160f), new Vector2(0.920f, 0.320f), new Color(0.86f, 0.80f, 0.72f, 0.25f));
            var stOut = stFrame.gameObject.AddComponent<Outline>();
            stOut.effectColor = new Color(0.64f, 0.18f, 0.16f, 0.72f);
            stOut.effectDistance = new Vector2(3f, -3f);
            f101StampTargetFrame = stFrame.gameObject;
            f101StampProgressFill = MakePanel(stFrame.rectTransform, "StampFill", Vector2.zero, new Vector2(0f, 1f), new Color(0.68f, 0.16f, 0.14f, 0.28f));
            f101StampTargetHint = MakeText(stFrame.rectTransform, "", 20, new Color(0.58f, 0.14f, 0.12f, 0.92f), TextAnchor.MiddleCenter, bold: true);
            f101StampTargetFrame.SetActive(false);

            var seal = MakePanel(root, "CommittedSeal", new Vector2(0.558f, 0.172f), new Vector2(0.916f, 0.308f), new Color(0.92f, 0.87f, 0.78f, 0.18f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4.5f);
            var sealOut = seal.gameObject.AddComponent<Outline>();
            sealOut.effectColor = new Color(0.70f, 0.14f, 0.12f, 0.92f);
            sealOut.effectDistance = new Vector2(4.5f, -4.5f);
            f101CommittedSealOutline = seal;
            f101CommittedSeal = seal.gameObject;
            f101CommittedSealText = MakeText(seal.rectTransform, "", 23, new Color(0.70f, 0.14f, 0.12f, 0.95f), TextAnchor.MiddleCenter, bold: true);
            f101CommittedSeal.SetActive(false);

            SetLayerRecursive(f101OffscreenRoot, OffscreenLayer);
        }

        private void BuildOffscreenSlipCanvas()
        {
            slipOffscreenRoot = BuildOffscreenRoot("CTCC_An02ClipDoc_Offscreen", new Vector3(0f, -720f, 0f),
                slipRt, new Vector2(768f, 1040f), new Color(0.24f, 0.17f, 0.12f, 1f), out slipCam, out var root);

            // Real scanned 2005 document image (occupies top 90% — zero tab bar at top!)
            var docGo = new GameObject("ClippedDocScan", typeof(RectTransform), typeof(RawImage));
            docGo.transform.SetParent(root, false);
            var docRt = docGo.GetComponent<RectTransform>();
            docRt.anchorMin = new Vector2(0.02f, 0.095f);
            docRt.anchorMax = new Vector2(0.98f, 0.985f);
            docRt.offsetMin = Vector2.zero; docRt.offsetMax = Vector2.zero;
            clipDocImage = docGo.GetComponent<RawImage>();
            clipDocImage.color = Color.white;

            // Warm vintage walnut-wood comparison board hint when no paper is clipped yet
            var emptyBg = MakePanel(root, "EmptyClipBoard", new Vector2(0.04f, 0.11f), new Vector2(0.96f, 0.97f), new Color(0.28f, 0.21f, 0.15f, 0.96f));
            var eOut = emptyBg.gameObject.AddComponent<Outline>();
            eOut.effectColor = new Color(0.56f, 0.45f, 0.31f, 0.60f);
            eOut.effectDistance = new Vector2(2f, -2f);
            clipEmptyPlaceholder = emptyBg.gameObject;
            clipEmptyText = MakeText(emptyBg.rectTransform,
                "KẸP ĐỐI CHIẾU PHÒNG 101\n\nChọn một mép giấy bên dưới\nđể kẹp tờ hồ sơ thật lên so với F101.",
                24, new Color(0.89f, 0.84f, 0.74f, 0.92f), TextAnchor.MiddleCenter, bold: false);

            // Red-pencil box over AS-05B's blank "NGUOI NHAN BAN GIAO" slot (exact coords on ObsCard.png!)
            clipCardBoxRoot = RectOf(docRt, "CardReceiverRedBox", new Vector2(0.485f, 0.250f), new Vector2(0.945f, 0.420f)).gameObject;
            var boxInkRt = RectOf((RectTransform)clipCardBoxRoot.transform, "BoxInk", Vector2.zero, Vector2.one);
            clipCardBoxInk = boxInkRt.gameObject.AddComponent<DiegeticInkGraphic>();
            clipCardBoxInk.raycastTarget = false;
            clipCardBoxInk.AddPath(DiegeticInkGraphic.BuildHandDrawnBox(), 6.0f, new Color32(178, 30, 26, 240));
            clipCardBoxRoot.SetActive(false);

            // Left-edge red discrepancy arrow arriving from F101's "0" directly into AS-05B's blank receiver box!
            var arrRt = RectOf(docRt, "BridgeInArrow", new Vector2(0.00f, 0.315f), new Vector2(0.50f, 0.455f));
            clipBridgeEndInk = arrRt.gameObject.AddComponent<DiegeticInkGraphic>();
            clipBridgeEndInk.raycastTarget = false;
            foreach (var st in DiegeticInkGraphic.DiscrepancyBridgeArrow)
                clipBridgeEndInk.AddPath(st.pts, 6.2f, new Color32(178, 30, 26, 240), st.sT, st.eT);
            clipBridgeEndInk.gameObject.SetActive(false);

            // Minh's handwritten graphite field note in lower-left margin of AS-05B (replaces SpatialLink checkbox!)
            var fnPanel = MakePanel(docRt, "FieldNoteMargin", new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.145f), new Color(0.91f, 0.88f, 0.78f, 0.86f));
            clipFieldNotePanel = fnPanel.gameObject;
            clipFieldNoteText = MakeText(fnPanel.rectTransform, "", 18, new Color(0.16f, 0.18f, 0.22f, 0.94f), TextAnchor.MiddleLeft, bold: false);
            clipFieldNoteText.fontStyle = FontStyle.Italic;
            clipFieldNotePanel.SetActive(false);

            // CH06 Director Desk E01-B/E01-A header ribbon (shown only in CH06 side-by-side mirror!)
            var ch06Bar = MakePanel(root, "Ch06E01Banner", new Vector2(0.02f, 0.925f), new Vector2(0.98f, 0.985f), new Color(0.14f, 0.12f, 0.11f, 0.88f));
            clipCh06Banner = ch06Bar.gameObject;
            clipCh06BannerText = MakeText(ch06Bar.rectTransform, "", 19, new Color(0.94f, 0.88f, 0.74f, 1f), TextAnchor.MiddleCenter, bold: true);
            clipCh06Banner.SetActive(false);

            // Bottom fanned physical paper corner tabs (up to 6 real examined Layer B documents)
            for (int i = 0; i < 6; i++)
            {
                float w = 1f / 6f;
                var tabBg = MakePanel(root, "DocCorner_" + i,
                    new Vector2(0.015f + i * w * 0.97f, 0.008f),
                    new Vector2(0.015f + (i + 1) * w * 0.97f - 0.008f, 0.088f),
                    new Color(0.84f, 0.80f, 0.70f, 1f));
                var tOut = tabBg.gameObject.AddComponent<Outline>();
                tOut.effectColor = new Color(0.24f, 0.20f, 0.15f, 0.85f);
                tOut.effectDistance = new Vector2(2f, -2f);
                var lbl = MakeText(tabBg.rectTransform, "", 15, new Color(0.16f, 0.14f, 0.12f, 1f), TextAnchor.MiddleCenter, bold: true);
                tabBg.gameObject.SetActive(false);
                clipDocTabSlots.Add((tabBg.gameObject, tabBg, lbl));
            }

            SetLayerRecursive(slipOffscreenRoot, OffscreenLayer);
        }

        private void BuildOffscreenTrayCanvas()
        {
            trayOffscreenRoot = BuildOffscreenRoot("CTCC_An02ToolTray_Offscreen", new Vector3(0f, -800f, 0f),
                trayRt, new Vector2(1024f, 160f), new Color(0.17f, 0.12f, 0.08f, 1f), out trayCam, out var root);

            var woodBg = MakePanel(root, "WoodTray", Vector2.zero, Vector2.one, new Color(0.18f, 0.13f, 0.09f, 1f));
            var rim = woodBg.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.38f, 0.28f, 0.18f, 0.85f);
            rim.effectDistance = new Vector2(4f, -4f);

            for (int i = 0; i < 5; i++)
            {
                float x0 = 0.014f + i * 0.195f;
                float x1 = x0 + 0.186f;
                bool isStampSlot = i >= 2;
                var slot = MakePanel(root, "ToolSlot_" + i, new Vector2(x0, 0.10f), new Vector2(x1, 0.90f), new Color(0.24f, 0.18f, 0.13f, 1f));
                var sOut = slot.gameObject.AddComponent<Outline>();
                sOut.effectColor = new Color(0.50f, 0.42f, 0.30f, 0.65f);
                sOut.effectDistance = new Vector2(2f, -2f);
                var accent = MakePanel(slot.rectTransform, "Accent", new Vector2(0f, 0.84f), new Vector2(1f, 1f), new Color(0.20f, 0.34f, 0.62f, 1f));
                // Keep stamp labels cleanly left-aligned inside 74% width so resting 3D wooden stamps sit proudly on the right with 0% text overlap!
                float textMaxX = isStampSlot ? 0.76f : 0.96f;
                TextAnchor align = isStampSlot ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                var title = MakeText(RectOf(slot.rectTransform, "Title", new Vector2(0.04f, isStampSlot ? 0.44f : 0.46f), new Vector2(textMaxX, 0.84f)),
                    "", isStampSlot ? 18 : 20, new Color(0.95f, 0.92f, 0.85f, 1f), align, bold: true);
                var sub = MakeText(RectOf(slot.rectTransform, "Sub", new Vector2(0.04f, isStampSlot ? 0.10f : 0.18f), new Vector2(textMaxX, isStampSlot ? 0.44f : 0.46f)),
                    "", 14, new Color(0.82f, 0.78f, 0.70f, 0.90f), align, bold: false);

                traySlotBgs[i] = slot;
                traySlotAccent[i] = accent;
                traySlotTitles[i] = title;
                traySlotSubs[i] = sub;
            }

            SetLayerRecursive(trayOffscreenRoot, OffscreenLayer);
        }

        private static GameObject BuildOffscreenRoot(string name, Vector3 pos, RenderTexture rt, Vector2 refRes,
            Color clearCol, out Camera cam, out RectTransform canvasRoot)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.position = pos;

            var camGo = new GameObject(name + "_Cam");
            camGo.transform.SetParent(rootGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 1f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = clearCol;
            cam.cullingMask = 1 << OffscreenLayer;
            cam.targetTexture = rt;
            cam.enabled = false;

            var cGo = new GameObject(name + "_Canvas", typeof(Canvas), typeof(CanvasScaler));
            cGo.transform.SetParent(rootGo.transform, false);
            var canvas = cGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            var scaler = cGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = refRes;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot = cGo.GetComponent<RectTransform>();
            return rootGo;
        }

        private void RedrawF101Sheet(in An02SurfaceState s)
        {
            bool ch06 = s.Mode == An02PresentationMode.Ch06DirectorDesk;
            AddZone("LAN_MARGIN", "Mực tím  ·  “" + LanMargin + "”", new Rect(.525f, .710f, .409f, .032f), 0, false);

            // 1. Authentic EX01 graphite margin line (blank lower-right margin below hospital stamp; hidden completely in CH06 mirror)
            if (f101Ex01Root != null) f101Ex01Root.SetActive(!ch06);
            f101Ex01Highlight.SetActive(!ch06 && (s.Ex01Editing || s.Ex01Solved));
            if (!ch06)
            {
                AddZone("EX01_MARGIN", s.Ex01Solved ? "Mốc giờ 03:17 đã ghi" : "Ghi bút chì giờ đối chiếu (EX01)",
                    new Rect(0.555f, 0.066f, 0.367f, 0.076f), 0, s.Ex01Solved || s.Ex01Editing);

                for (int i = 0; i < 4; i++)
                {
                    var ink = f101Ex01DigitInks[i];
                    ink.ClearPaths();
                    int d = s.Ex01Solved ? ("0317"[i] - '0') : (s.Ex01Digits != null && i < s.Ex01Digits.Length ? s.Ex01Digits[i] : -1);
                    if (d >= 0)
                    {
                        Color32 graphite = s.Ex01Solved ? new Color32(36, 40, 38, 240) : new Color32(52, 52, 50, 225);
                        foreach (var st in DiegeticInkGraphic.BuildHandwrittenDigit(d))
                            ink.AddPath(st.pts, 4.4f, graphite, st.sT, st.eT);
                    }
                    if (!s.Ex01Solved && s.Ex01Editing)
                    {
                        float[] dx = { 0.14f, 0.30f, 0.56f, 0.72f };
                        AddZone("EX01_D" + i, $"Chỉnh chữ số #{i + 1}",
                            SubUv(0.555f, 0.066f, 0.367f, 0.076f, dx[i], 0.05f, 0.15f, 0.65f), 0, d >= 0);
                    }
                }
                f101Ex01UnderlineInk.gameObject.SetActive(s.Ex01Solved);
            }
            else
            {
                for (int i = 0; i < 4; i++) f101Ex01DigitInks[i].ClearPaths();
                f101Ex01UnderlineInk.gameObject.SetActive(false);
            }

            // 2. Hand-drawn circle & red double-strike over "0 (Khong con ton dong)"
            bool showZeroInk = s.ZeroMarked || s.ContradictionBridged;
            f101ZeroInkRoot.SetActive(showZeroInk);
            f101ZeroOvalInk.gameObject.SetActive(s.ZeroMarked);
            f101ZeroStrikeInk.gameObject.SetActive(s.ContradictionBridged || s.DraftDecision == FormStatus.Refuted);
            f101BridgeStartInk.gameObject.SetActive(s.ContradictionBridged);
            if (!ch06)
            {
                AddZone("MARK_ZERO", s.ZeroMarked ? "Bỏ khoanh dòng số 0" : "Khoanh tròn dòng số 0",
                    new Rect(0.10f, 0.400f, 0.82f, 0.100f), 0, s.ZeroMarked);
            }

            // 3. First-Decision Ink Scar (whenever F101 already has a committed revision — CH01 revise, CH02, CH06!)
            if (s.CommittedRevision > 0)
            {
                f101ScarBadge.SetActive(true);
                string firstText = StampShortLabel(s.FirstCommittedDecision);
                bool revised = s.CommittedRevision > 1;
                f101ScarText.text = revised
                    ? $"Lần 1: {firstText} (đã gạch sửa · Lần {s.CommittedRevision})"
                    : $"Bản đã đóng dấu lần {s.CommittedRevision}: {firstText}";
                f101ScarCrossInk.gameObject.SetActive(revised);
            }
            else
            {
                f101ScarBadge.SetActive(false);
            }

            // 4. Lower half: 2-slot handwritten clinical note (Branch C) OR formal ledger ink line (A/B)
            bool showBranchCNote = !ch06 && (s.DraftDecision == FormStatus.Refuted || s.ActiveTool == SigningTool.RedAuditPencil || s.ContradictionBridged);
            f101NoteRow.SetActive(showBranchCNote);
            if (showBranchCNote)
            {
                f101LedgerLine.text = "";
                f101ScopeText.text = string.IsNullOrEmpty(s.NoteScopeText)
                    ? "✎ Thực tế ghi nhận: [Chạm để viết vào dòng này…]"
                    : "✎ " + s.NoteScopeText;
                f101VerdictText.text = string.IsNullOrEmpty(s.NoteVerdictText)
                    ? "→ Kết luận số 0: [Chạm để chốt mức độ khẳng định…]"
                    : "→ " + s.NoteVerdictText;
                AddZone("NOTE_SCOPE", "Ghi nhận thực tế tại chỗ (Ô 1)", new Rect(0.098f, 0.141f, 0.446f, 0.041f), 0, s.NoteScopeIndex > 0);
                AddZone("NOTE_VERDICT", "Mức độ kết luận về số 0 (Ô 2)", new Rect(0.098f, 0.098f, 0.446f, 0.041f), 0, s.NoteVerdictIndex > 0);
            }
            else
            {
                f101LedgerLine.text = s.DraftDecision switch
                {
                    FormStatus.Affirmed => "Xác nhận theo bản kê: 0 bệnh nhân chưa bàn giao.",
                    FormStatus.Unverified => "Chưa đủ căn cứ. Giữ phiếu chờ kiểm tra.",
                    FormStatus.Refuted => "Ghi nhận sai lệch — chưa đủ căn cứ xác nhận số 0.",
                    _ => ch06
                        ? $"Bản lưu CH01 · {StampShortLabel(s.CommittedStatus)}"
                        : "Chọn dụng cụ trên khay gỗ bên dưới để xử lý phiếu."
                };
            }

            // 5. Real Signature Line ("N. H. Minh") + Fleeting 0.4s Phantom "07:40 · AS-05-00" Bleed
            bool canSign = s.DraftDecision != FormStatus.Pending && !s.SignComplete;
            f101SignGuideBg.SetActive(canSign);
            if (canSign)
            {
                f101SignPromptText.text = s.SignProgress > 0.04f
                    ? ""
                    : "Kéo bút để ký hoặc giữ [Space]";
                AddZone("SIGN_LINE_HOLD", "Kéo bút ký N. H. Minh", SignZoneUv, 0, false);
            }
            else
            {
                f101SignPromptText.text = "";
            }

            bool showInk = s.SignProgress > 0.005f || s.SignComplete || (ch06 && s.CommittedRevision > 0);
            f101SignInk.gameObject.SetActive(showInk);
            if (showInk)
                f101SignInk.RevealProgress = (s.SignComplete || (ch06 && s.DraftDecision == FormStatus.Pending)) ? 1f : s.SignProgress;

            if (f101Phantom0740Text != null)
            {
                float pa = reducedMotionMode ? 0f : Mathf.Clamp01(s.Phantom0740Alpha);
                f101Phantom0740Text.color = new Color(0.32f, 0.10f, 0.08f, pa * 0.48f);
            }

            // 6. Stamp Target & Distressed Rubber Stamp Seal
            bool stampArmed = s.DraftDecision != FormStatus.Pending && s.SignComplete;
            f101StampTargetFrame.SetActive(stampArmed);
            if (stampArmed)
            {
                Color stampInkCol = s.DraftDecision == FormStatus.Unverified
                    ? new Color(0.14f, 0.22f, 0.36f, 0.92f)
                    : new Color(0.68f, 0.14f, 0.12f, 0.92f);
                f101StampTargetHint.color = stampInkCol;
                f101StampTargetHint.text = $"GIỮ ĐỂ ĐÓNG DẤU\n{StampShortLabel(s.DraftDecision)}";
                f101StampProgressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(s.StampHoldProgress), 1f);
                f101StampProgressFill.color = new Color(stampInkCol.r, stampInkCol.g, stampInkCol.b, 0.30f);
                AddZone("STAMP_BOX_HOLD", "Giữ ấn con dấu gỗ lên phiếu", StampZoneUv, 0, true);
            }

            bool showCommittedStamp = !stampArmed && s.CommittedRevision > 0 && s.DraftDecision == FormStatus.Pending;
            f101CommittedSeal.SetActive(showCommittedStamp);
            if (showCommittedStamp)
            {
                Color c = s.CommittedStatus == FormStatus.Unverified
                    ? new Color(0.14f, 0.24f, 0.42f, 0.90f)
                    : new Color(0.70f, 0.14f, 0.12f, 0.92f);
                f101CommittedSealText.color = c;
                f101CommittedSealText.text = $"{StampShortLabel(s.CommittedStatus)}\nN. H. MINH";
                var outl = f101CommittedSealOutline.GetComponent<Outline>();
                if (outl != null) outl.effectColor = c;
            }
        }

        private void RedrawClippedDocument(in An02SurfaceState s)
        {
            bool ch06 = s.Mode == An02PresentationMode.Ch06DirectorDesk;
            bool hasDoc = s.ClippedDocTexture != null;
            clipDocImage.gameObject.SetActive(hasDoc);
            clipEmptyPlaceholder.SetActive(!hasDoc);
            clipCh06Banner.SetActive(ch06);

            if (hasDoc)
                clipDocImage.texture = s.ClippedDocTexture;

            if (ch06)
            {
                clipCh06BannerText.text = s.Ch06ShowingE01Front
                    ? "BẢN GỐC 2005 · E01-A (Bấm để lật sang AS-05B 07:40)"
                    : "BẢN GỐC 2005 · E01-B / AS-05B · KÝ LÚC 07:40 (Bấm để lật)";
                AddZone("CH06_FLIP_E01", "Lật 2 mặt tờ E01 (2005)", new Rect(0.02f, 0.10f, 0.96f, 0.88f), 1, !s.Ch06ShowingE01Front);
                clipCardBoxRoot.SetActive(false);
                clipBridgeEndInk.gameObject.SetActive(false);
                clipFieldNotePanel.SetActive(false);
                for (int i = 0; i < clipDocTabSlots.Count; i++) clipDocTabSlots[i].go.SetActive(false);
                return;
            }

            bool isBed4Card = hasDoc && string.Equals(s.ClippedObsId, ObservationRegistry.Bed4Card, StringComparison.Ordinal);
            clipCardBoxRoot.SetActive(isBed4Card && s.CardMarked);
            clipBridgeEndInk.gameObject.SetActive(isBed4Card && s.ContradictionBridged);
            clipFieldNotePanel.SetActive(isBed4Card);

            if (isBed4Card)
            {
                // Clickable real blank "NGUOI NHAN BAN GIAO" slot directly on ObsCard.png
                AddZone("MARK_CARD", s.CardMarked ? "Bỏ khoanh ô người nhận AS-05B" : "Đánh dấu ô người nhận trống trên AS-05B",
                    SubUv(0.02f, 0.095f, 0.96f, 0.89f, 0.485f, 0.250f, 0.460f, 0.170f), 1, s.CardMarked);

                // Clickable red discrepancy bridge zone along left edge of AS-05B when both marks are ready
                if (s.ZeroMarked && s.CardMarked)
                {
                    AddZone("LINK_CONTRADICTION",
                        s.ContradictionBridged ? "Đã nối vạch đối chiếu F101 ↔ AS-05B" : "Kéo vạch chì đỏ nối số 0 ↔ ô trống AS-05B",
                        SubUv(0.02f, 0.095f, 0.96f, 0.89f, 0.01f, 0.30f, 0.46f, 0.18f), 1, s.ContradictionBridged);
                }

                clipFieldNoteText.text = s.SpatialLinked
                    ? "Đã đối chiếu với chăn và đôi dép sau rèm."
                    : s.HasObsA ? "Đã thấy dấu sử dụng. Chưa đối chiếu tại chỗ."
                    : "Chưa kiểm tại chỗ.";
                clipFieldNoteText.color = s.SpatialLinked
                    ? new Color(0.10f, 0.24f, 0.46f, 0.95f)
                    : new Color(0.42f, 0.30f, 0.20f, 0.88f);
            }
            else if (hasDoc && !string.IsNullOrEmpty(s.ClippedObsId))
            {
                // Allow player to test red-pencil contradiction on any clipped paper -> Minh gives natural SilentThought!
                AddZone("TEST_CLIP_CONTRADICTION", "Đối chiếu tờ này với số 0 trên F101",
                    new Rect(0.05f, 0.14f, 0.90f, 0.80f), 1, false);
            }

            // Bottom fanned peeking corners of examined Layer B papers
            int count = s.AvailableClipDocs != null ? Mathf.Min(s.AvailableClipDocs.Count, clipDocTabSlots.Count) : 0;
            for (int i = 0; i < clipDocTabSlots.Count; i++)
            {
                var slot = clipDocTabSlots[i];
                if (i < count)
                {
                    var doc = s.AvailableClipDocs[i];
                    bool selected = string.Equals(doc.ObservationId, s.ClippedObsId, StringComparison.Ordinal);
                    slot.go.SetActive(true);
                    slot.bg.color = selected ? new Color(0.95f, 0.91f, 0.78f, 1f) : new Color(0.76f, 0.72f, 0.62f, 0.96f);
                    slot.lbl.text = doc.ShortTabLabel;
                    float w = 1f / 6f;
                    AddZone("CLIP_" + doc.ObservationId, "Kẹp tờ: " + doc.ShortTabLabel,
                        new Rect(0.015f + i * w * 0.97f, 0.008f, w * 0.97f - 0.008f, 0.082f), 1, selected);
                }
                else
                {
                    slot.go.SetActive(false);
                }
            }
        }

        private void BuildPhysicalTrayTools(GameObject penTemplate, GameObject stampTemplate)
        {
            if (trayQuadRenderer == null) return;
            trayToolMpb ??= new MaterialPropertyBlock();
            int baseColorId = Shader.PropertyToID("_BaseColor");
            Transform trayParent = trayQuadRenderer.transform.parent; // worldRoot (uniform scale = 1, zero non-uniform shear!)
            Vector3 trayCenter = trayQuadRenderer.transform.localPosition;
            Quaternion trayRot = trayQuadRenderer.transform.localRotation;

            // Mount resting 3D tools along the lower front cradle of each wooden slot so labels remain 100% legible
            // and picking up any tool physically removes it from the tray into Minh's right hand!
            Color[] slotTints =
            {
                new(0.14f, 0.24f, 0.48f, 1f), // [1] Blue ballpoint pen
                new(0.72f, 0.17f, 0.15f, 1f), // [2] Red audit pencil
                new(0.48f, 0.18f, 0.14f, 1f), // [3] Stamp A (Affirmed)
                new(0.22f, 0.28f, 0.38f, 1f), // [4] Stamp B (Unverified)
                new(0.38f, 0.24f, 0.15f, 1f), // [5] Stamp C (Refuted)
            };

            for (int i = 0; i < 5; i++)
            {
                bool isStamp = i >= 2;
                GameObject tpl = isStamp ? stampTemplate : penTemplate;
                if (tpl == null) continue;

                float slotCenterU = (0.014f + i * 0.195f + 0.093f) - 0.5f;
                Vector3 localOnTray = new(slotCenterU * TrayWidth, -TrayHeight * 0.36f, -0.0085f);
                var inst = Instantiate(tpl, trayParent, false);
                inst.name = "An02_TrayRestingTool_" + i;
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rends.Length; r++)
                {
                    var rend = rends[r];
                    if (rend == null) continue;
                    rend.shadowCastingMode = ShadowCastingMode.Off;
                    string rn = rend.gameObject.name;
                    if (!isStamp && (rn.IndexOf("Nib", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     rn.IndexOf("Tip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     rn.IndexOf("Brass", StringComparison.OrdinalIgnoreCase) >= 0))
                        continue;
                    rend.GetPropertyBlock(trayToolMpb);
                    trayToolMpb.SetColor(baseColorId, slotTints[i]);
                    rend.SetPropertyBlock(trayToolMpb);
                }

                if (!isStamp)
                {
                    // Rest pen/pencil horizontally along its recessed wooden groove (auto-detecting FBX barrel axis)
                    float farthestZ = 0f;
                    for (int r = 0; r < rends.Length; r++)
                    {
                        if (rends[r] == null) continue;
                        float lz = inst.transform.InverseTransformPoint(rends[r].bounds.center).z;
                        if (Mathf.Abs(lz) > Mathf.Abs(farthestZ)) farthestZ = lz;
                    }
                    Vector3 aim = farthestZ < 0f ? Vector3.left : Vector3.right;
                    inst.transform.localScale = Vector3.one * 0.54f;
                    inst.transform.localPosition = trayCenter + trayRot * new Vector3(slotCenterU * TrayWidth - 0.032f, -TrayHeight * 0.37f, -0.011f);
                    inst.transform.localRotation = trayRot * Quaternion.LookRotation(aim, Vector3.back);
                }
                else
                {
                    // Rest turned wooden hospital stamp cleanly on the right pedestal of its compartment (zero overlap with Vietnamese slot label!)
                    inst.transform.localScale = Vector3.one * 0.36f;
                    inst.transform.localPosition = trayCenter + trayRot * new Vector3(slotCenterU * TrayWidth + 0.031f, -TrayHeight * 0.14f, -0.013f);
                    inst.transform.localRotation = trayRot * Quaternion.Euler(-52f, (i - 3) * 6f - 8f, 0f);
                }
                trayPhysicalTools[i] = inst;
            }
        }

        private void RedrawToolTray(in An02SurfaceState s)
        {
            bool ch06 = s.Mode == An02PresentationMode.Ch06DirectorDesk;
            if (ch06)
            {
                for (int i = 0; i < 5; i++)
                    if (trayPhysicalTools[i] != null) trayPhysicalTools[i].SetActive(false);
                ConfigureTraySlot(0, "CH06_CLOSE", "Đóng đối chiếu", "[Esc]", false, new Color(0.32f, 0.30f, 0.26f), true);
                ConfigureTraySlot(1, "CH06_FLIP_E01", "Lật E01-A / B", "Soi 07:40", false, new Color(0.62f, 0.44f, 0.22f), true);
                ConfigureTraySlot(2, "", "Bản gốc 07:40", "Đã lưu kho", false, new Color(0.45f, 0.22f, 0.20f), false);
                bool canReviseCh06 = s.CommittedStatus == FormStatus.Affirmed;
                ConfigureTraySlot(3, canReviseCh06 ? "TOOL_STAMP_B" : "", "[4] Dấu CHỜ KIỂM",
                    canReviseCh06 ? "Sửa F101 → Chờ" : "Đã thận trọng", s.DraftDecision == FormStatus.Unverified,
                    new Color(0.20f, 0.34f, 0.56f), canReviseCh06);
                bool canRefCh06 = canReviseCh06 && s.RefuteAvailableInCh06;
                ConfigureTraySlot(4, canRefCh06 ? "TOOL_STAMP_C" : "", "[5] Dấu SAI LỆCH",
                    canRefCh06 ? "Sửa F101 → Bác 0" : "Cần chứng cứ 101", s.DraftDecision == FormStatus.Refuted,
                    new Color(0.68f, 0.20f, 0.18f), canRefCh06);
                return;
            }

            ConfigureTraySlot(0, "TOOL_PEN", "[1] Bút bi", "Khoanh và ký",
                s.ActiveTool == SigningTool.BluePen && s.DraftDecision == FormStatus.Pending,
                new Color(0.16f, 0.34f, 0.68f), true);
            ConfigureTraySlot(1, "TOOL_RED_PENCIL", "[2] Chì đỏ", "Đối chiếu",
                s.ActiveTool == SigningTool.RedAuditPencil && s.DraftDecision == FormStatus.Pending,
                new Color(0.72f, 0.18f, 0.16f), true);
            ConfigureTraySlot(2, "TOOL_STAMP_A", "[3] ĐÃ BÀN GIAO", "Xác nhận 0",
                s.DraftDecision == FormStatus.Affirmed,
                new Color(0.66f, 0.20f, 0.18f), true);
            ConfigureTraySlot(3, "TOOL_STAMP_B", "[4] CHỜ KIỂM TRA", "Để ngỏ",
                s.DraftDecision == FormStatus.Unverified,
                new Color(0.22f, 0.34f, 0.50f), true);
            ConfigureTraySlot(4, "TOOL_STAMP_C", "[5] SAI LỆCH", "Bác số 0",
                s.DraftDecision == FormStatus.Refuted,
                new Color(0.58f, 0.24f, 0.18f), true);

            // Show resting 3D tool models in compartments EXCEPT the one currently held in Minh's right hand!
            bool holdPen = s.ActiveTool == SigningTool.BluePen && s.DraftDecision == FormStatus.Pending;
            bool holdRed = s.ActiveTool == SigningTool.RedAuditPencil && s.DraftDecision == FormStatus.Pending;
            if (trayPhysicalTools[0] != null) trayPhysicalTools[0].SetActive(!holdPen);
            if (trayPhysicalTools[1] != null) trayPhysicalTools[1].SetActive(!holdRed);
            if (trayPhysicalTools[2] != null) trayPhysicalTools[2].SetActive(s.DraftDecision != FormStatus.Affirmed);
            if (trayPhysicalTools[3] != null) trayPhysicalTools[3].SetActive(s.DraftDecision != FormStatus.Unverified);
            if (trayPhysicalTools[4] != null) trayPhysicalTools[4].SetActive(s.DraftDecision != FormStatus.Refuted);
        }

        private void ConfigureTraySlot(int idx, string zoneId, string title, string sub, bool selected, Color accent, bool enabled)
        {
            traySlotTitles[idx].text = title;
            traySlotSubs[idx].text = sub;
            traySlotAccent[idx].color = enabled ? accent : new Color(0.32f, 0.30f, 0.28f, 0.55f);
            // Manila labels set into the wooden tray. The chosen tool has a visible
            // pencil stroke as well as reversed contrast, independent of stamp colour.
            traySlotBgs[idx].color = selected ? new Color32(45, 53, 46, 255)
                : enabled ? new Color32(231, 218, 187, 255) : new Color32(152, 145, 126, 255);
            traySlotTitles[idx].color = selected ? new Color32(255, 248, 218, 255) : new Color32(26, 32, 27, 255);
            traySlotSubs[idx].color = selected ? new Color32(252, 233, 187, 255) : new Color32(45, 41, 33, 255);
            traySlotSubs[idx].fontSize = 18;
            traySlotSubs[idx].text = selected ? "— " + sub + " —" : sub;
            if (enabled && !string.IsNullOrEmpty(zoneId))
            {
                float x0 = 0.014f + idx * 0.195f;
                AddZone(zoneId, title, new Rect(x0, 0.08f, 0.186f, 0.84f), 2, selected);
            }
        }

        private static string StampShortLabel(FormStatus status) => status switch
        {
            FormStatus.Affirmed => "ĐÃ BÀN GIAO · 0",
            FormStatus.Unverified => "CHỜ KIỂM TRA",
            FormStatus.Refuted => "GHI NHẬN SAI LỆCH",
            _ => "CHƯA KÝ"
        };

        // The inspection view borrows the idle sheet target. Render only the signed/unsigned
        // scan and Lan's ink. Never transfer a pending signature or a player's pencil marks.
        internal Texture InspectionFront(Texture scan)
        {
            if (active || scan == null || f101Cam == null || f101Overlays == null ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return scan;
            var previous = f101BaseImage.texture;
            try
            {
                f101Overlays.SetActive(false);
                f101BaseImage.texture = scan;
                Canvas.ForceUpdateCanvases();
                f101Cam.Render();
                return f101Rt;
            }
            finally
            {
                f101BaseImage.texture = previous;
                f101Overlays.SetActive(true);
            }
        }

        private void RenderOffscreenNow()
        {
            Canvas.ForceUpdateCanvases();
            if (f101Cam != null) f101Cam.Render();
            if (slipCam != null) slipCam.Render();
            if (trayCam != null) trayCam.Render();
        }

        private void AddZone(string id, string label, Rect uv, int surfaceKind, bool marked) =>
            activeZones.Add(new ClickZone { Id = id, Label = label, Uv = uv, SurfaceKind = surfaceKind, Marked = marked });

        private static Rect SubUv(float px, float py, float pw, float ph, float lx, float ly, float lw, float lh) =>
            new(px + lx * pw, py + ly * ph, lw * pw, lh * ph);

        private Image MakePanel(RectTransform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var rt = RectOf(parent, name, min, max);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform RectOf(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private Text MakeText(RectTransform parent, string content, int size, Color color, TextAnchor align, bool bold)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6, 2); rt.offsetMax = new Vector2(-6, -2);
            var t = go.GetComponent<Text>();
            t.font = bold && uiBold != null ? uiBold : uiFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = content;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 1.12f;
            t.raycastTarget = false;
            return t;
        }

        private static void SetLayerRecursive(GameObject obj, int layer)
        {
            obj.layer = layer;
            foreach (Transform child in obj.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        private void OnDestroy()
        {
            Close();
            if (f101Rt != null) { f101Rt.Release(); Destroy(f101Rt); }
            if (slipRt != null) { slipRt.Release(); Destroy(slipRt); }
            if (trayRt != null) { trayRt.Release(); Destroy(trayRt); }
            if (f101SurfaceMat != null) Destroy(f101SurfaceMat);
            if (slipSurfaceMat != null) Destroy(slipSurfaceMat);
            if (traySurfaceMat != null) Destroy(traySurfaceMat);
            if (boardBackMat != null) Destroy(boardBackMat);
            if (clipBarMat != null) Destroy(clipBarMat);
            if (trayWoodMat != null) Destroy(trayWoodMat);
            if (worldRoot != null) Destroy(worldRoot.gameObject);
            if (f101OffscreenRoot != null) Destroy(f101OffscreenRoot);
            if (slipOffscreenRoot != null) Destroy(slipOffscreenRoot);
            if (trayOffscreenRoot != null) Destroy(trayOffscreenRoot);
        }
    }
}
