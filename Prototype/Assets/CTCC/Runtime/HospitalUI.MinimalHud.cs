using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CTCC
{
    public enum WorldMarkerKind
    {
        None = 0,
        Interact = 1,
        Drag = 2,
        Clue = 3,
        FarApproach = 4,
        Pickup = 5,
        OpenClose = 6,
        ReadInspect = 7,
        Talk = 8,
        UseItem = 9
    }

    public readonly struct ProjectedHotspot3D
    {
        public readonly string Id;
        public readonly string Label;
        public readonly Vector2 ScreenPos;
        public readonly bool Hovered;
        public readonly bool Marked;
        public readonly bool Interactive;

        public ProjectedHotspot3D(string id, string label, Vector2 screenPos, bool hovered, bool marked, bool interactive = true)
        {
            Id = id;
            Label = label;
            ScreenPos = screenPos;
            Hovered = hovered;
            Marked = marked;
            Interactive = interactive;
        }
    }

    /// <summary>
    /// Phase 2.5 Minimal Contextual HUD & Standalone 0-Sidebar 3D Inspect Overlay:
    /// - Replaces the giant near-center 760x54 prompt box & permanent controls/objective banners with a crisp world-projected
    ///   diegetic dot/ring/question-mark marker (100% LOS-occluded via SceneTarget.VisibleFrom, never spoily from afar).
    /// - Provides a clean full-screen 0-sidebar overlay for Physical Inspector 2.0, Diegetic Phone 3D, Envelope 3D & AN02 Clipboard,
    ///   with reusable pooled 3D-projected hotspot markers and ultra-minimal opt-in accessibility micro-chips.
    /// </summary>
    public sealed partial class HospitalUI
    {
        private Sprite circleDotSprite;
        private Sprite ringSprite;
        private CanvasGroup objectiveGroup;
        private float objectivePulseUntil;
        private string lastObjectiveKey;

        // Dual-layer outlined center exploration crosshair (commercial FPS horror UX, Issue 11)
        private int cursorSizeTier = 1;
        private bool highContrastCursor;
        private RectTransform reticleOutlineRect;
        private Image reticleOutlineImg;
        private RectTransform reticleRingOutlineRect;
        private Image reticleRingOutlineImg;
        private RectTransform reticleRingRect;
        private Image reticleRingImg;
        private Text reticleContextGlyph;

        // World-projected diegetic marker
        private RectTransform worldMarkerRoot;
        private Image worldMarkerRingOutline;
        private Image worldMarkerRing;
        private Image worldMarkerDotOutline;
        private Image worldMarkerDot;
        private Text worldMarkerGlyph;

        // Minimal contextual bottom whisper (only when genuinely needed: locked/wrong key/drag/secondary Q/Large Print)
        private Image whisperBacking;
        private Text whisperText;

        // DEC-V43-AUDIO-UX-ID-01: Ultra-subtle bottom-left diegetic status micro-pip (ONLY visible during active focus/stealth/sanctuary/low-battery)
        private RectTransform statusMicroRoot;
        private CanvasGroup statusMicroGroup;
        private Image statusMicroBacking;
        private Image statusMicroBar;
        private Text statusMicroText;
        private string activeStatusMicroText = "";
        private float statusMicroTargetAlpha;

        // Standalone 0-sidebar 3D overlay container (for Physical Inspector 2.0, Phone 3D, Envelope 3D, AN02 3D)
        private RectTransform standaloneRoot;
        private Text standaloneHintText;
        private Image standaloneHoverPill;
        // DEC-V49-DIEGETIC-INTERACT-01: focus-economy vignette that replaces the flat dim backdrop behind held objects.
        private Image standaloneVignette;
        private static Sprite vignetteSprite;
        private Text standaloneHoverText;
        private RectTransform standaloneChipBar;
        private readonly List<GameObject> standaloneChips = new();
        private readonly List<(RectTransform root, Image ring, Image dot)> hotspotPool = new();
        private bool standaloneOverlayActive;
        private Action onStandaloneLargePrint;
        private Action onStandaloneSecondary;

        public bool IsStandaloneOverlay => standaloneOverlayActive && IsModal;
        internal bool WorldMarkerVisible => worldMarkerRoot != null && worldMarkerRoot.gameObject.activeSelf;
        internal WorldMarkerKind ActiveWorldMarkerKind { get; private set; }
        internal bool LegacyCenterPromptVisible => promptBacking != null && promptBacking.gameObject.activeSelf;
        internal string ActiveStatusMicroText => activeStatusMicroText;
        internal bool StatusMicroVisible => statusMicroRoot != null && statusMicroRoot.gameObject.activeSelf && statusMicroTargetAlpha > 0.05f;

        private void InitMinimalHudElements()
        {
            circleDotSprite = BuildCircleSprite(48, filled: true);
            ringSprite = BuildCircleSprite(64, filled: false);

            // Commercial FPS horror center exploration crosshair: dark outer halo + bright warm-ivory/high-contrast core
            // + contextual morphing ring & icon ONLY when aiming at a reach+LOS-verified interactable target!
            if (reticleRect != null && reticleImg != null)
            {
                int aimIdx = reticleRect.GetSiblingIndex();

                reticleRingOutlineRect = Fixed("AimRingOutline", hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
                reticleRingOutlineRect.pivot = new Vector2(0.5f, 0.5f);
                reticleRingOutlineRect.SetSiblingIndex(aimIdx);
                reticleRingOutlineImg = Graphic(reticleRingOutlineRect, new Color(0.03f, 0.045f, 0.04f, 0.72f), false);
                reticleRingOutlineImg.sprite = ringSprite;
                reticleRingOutlineRect.gameObject.SetActive(false);

                reticleRingRect = Fixed("AimRing", hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
                reticleRingRect.pivot = new Vector2(0.5f, 0.5f);
                reticleRingRect.SetSiblingIndex(aimIdx + 1);
                reticleRingImg = Graphic(reticleRingRect, new Color(0.98f, 0.96f, 0.86f, 0.92f), false);
                reticleRingImg.sprite = ringSprite;
                reticleRingRect.gameObject.SetActive(false);

                reticleOutlineRect = Fixed("AimOutline", hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f));
                reticleOutlineRect.pivot = new Vector2(0.5f, 0.5f);
                reticleOutlineRect.SetSiblingIndex(aimIdx + 2);
                reticleOutlineImg = Graphic(reticleOutlineRect, new Color(0.03f, 0.045f, 0.04f, 0.86f), false);
                reticleOutlineImg.sprite = circleDotSprite;

                reticleRect.SetSiblingIndex(aimIdx + 3);
                reticleImg.sprite = circleDotSprite;
                reticleRect.sizeDelta = new Vector2(8f, 8f);
                reticleImg.color = new Color(0.98f, 0.96f, 0.88f, 0.88f);

                var glyphRect = Fixed("AimContextGlyph", hud, new Vector2(0.5f, 0.5f), new Vector2(0f, -24f), new Vector2(44f, 24f));
                glyphRect.pivot = new Vector2(0.5f, 0.5f);
                reticleContextGlyph = MakeText(glyphRect, 15, new Color(0.98f, 0.96f, 0.86f, 0.96f), TextAnchor.MiddleCenter, bold: true);
                var gShadow = reticleContextGlyph.gameObject.AddComponent<Shadow>();
                gShadow.effectColor = new Color(0f, 0f, 0f, 0.92f);
                gShadow.effectDistance = new Vector2(1.2f, -1.2f);
                reticleContextGlyph.gameObject.SetActive(false);
            }

            // Hide legacy giant 760x54 central prompt box & permanent controls legend by default!
            if (promptBacking != null) promptBacking.gameObject.SetActive(false);
            if (help != null) help.gameObject.SetActive(false);

            // Convert top-left objective into a brief subtle fade-out pulse (never permanently cluttering exploration!)
            if (place != null && place.transform.parent != null)
            {
                var objBg = hud.Find("ObjectiveBacking");
                if (objBg != null)
                {
                    objectiveGroup = objBg.gameObject.AddComponent<CanvasGroup>();
                    objectiveGroup.alpha = 0f;
                    // Reparent place & task inside ObjectiveBacking so they fade cleanly together
                    place.transform.SetParent(objBg, true);
                    task.transform.SetParent(objBg, true);
                }
            }

            // World-projected diegetic marker (dark-outlined for guaranteed visibility on bright & dark surfaces)
            worldMarkerRoot = new GameObject("WorldDiegeticMarker", typeof(RectTransform)).GetComponent<RectTransform>();
            worldMarkerRoot.SetParent(hud, false);
            worldMarkerRoot.anchorMin = worldMarkerRoot.anchorMax = Vector2.zero;
            worldMarkerRoot.pivot = new Vector2(0.5f, 0.5f);
            worldMarkerRoot.sizeDelta = new Vector2(28f, 28f);

            var ringOutGo = new GameObject("RingOutline", typeof(RectTransform), typeof(Image));
            ringOutGo.transform.SetParent(worldMarkerRoot, false);
            var ringOutRt = ringOutGo.GetComponent<RectTransform>();
            ringOutRt.anchorMin = Vector2.zero; ringOutRt.anchorMax = Vector2.one;
            ringOutRt.offsetMin = new Vector2(-2f, -2f); ringOutRt.offsetMax = new Vector2(2f, 2f);
            worldMarkerRingOutline = ringOutGo.GetComponent<Image>();
            worldMarkerRingOutline.sprite = ringSprite;
            worldMarkerRingOutline.raycastTarget = false;
            worldMarkerRingOutline.color = new Color(0.03f, 0.045f, 0.04f, 0.78f);

            var ringGo = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            ringGo.transform.SetParent(worldMarkerRoot, false);
            var ringRt = ringGo.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero; ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = Vector2.zero; ringRt.offsetMax = Vector2.zero;
            worldMarkerRing = ringGo.GetComponent<Image>();
            worldMarkerRing.sprite = ringSprite;
            worldMarkerRing.raycastTarget = false;
            worldMarkerRing.color = new Color(0.96f, 0.94f, 0.82f, 0.92f);

            var dotOutGo = new GameObject("DotOutline", typeof(RectTransform), typeof(Image));
            dotOutGo.transform.SetParent(worldMarkerRoot, false);
            var dotOutRt = dotOutGo.GetComponent<RectTransform>();
            dotOutRt.anchorMin = dotOutRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotOutRt.sizeDelta = new Vector2(10f, 10f);
            worldMarkerDotOutline = dotOutGo.GetComponent<Image>();
            worldMarkerDotOutline.sprite = circleDotSprite;
            worldMarkerDotOutline.raycastTarget = false;
            worldMarkerDotOutline.color = new Color(0.03f, 0.045f, 0.04f, 0.80f);

            var dotGo = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            dotGo.transform.SetParent(worldMarkerRoot, false);
            var dotRt = dotGo.GetComponent<RectTransform>();
            dotRt.anchorMin = dotRt.anchorMax = new Vector2(0.5f, 0.5f);
            dotRt.sizeDelta = new Vector2(6.5f, 6.5f);
            worldMarkerDot = dotGo.GetComponent<Image>();
            worldMarkerDot.sprite = circleDotSprite;
            worldMarkerDot.raycastTarget = false;
            worldMarkerDot.color = new Color(0.98f, 0.96f, 0.88f, 0.96f);

            worldMarkerGlyph = MakeText(Rect("Glyph", worldMarkerRoot, Vector2.zero, Vector2.one),
                15, new Color(0.98f, 0.96f, 0.86f, 0.98f), TextAnchor.MiddleCenter, bold: true);
            var wShadow = worldMarkerGlyph.gameObject.AddComponent<Shadow>();
            wShadow.effectColor = new Color(0f, 0f, 0f, 0.90f);
            wShadow.effectDistance = new Vector2(1f, -1f);
            worldMarkerGlyph.gameObject.SetActive(false);
            worldMarkerRoot.gameObject.SetActive(false);

            // Minimal bottom contextual whisper (ONLY shown when genuinely needed: locked/wrong key/drag/Q-action/LargePrint)
            // Leave the bottom 58 units free for the inventory shortcuts, including at large print.
            var wRect = Fixed("MinimalWhisper", hud, new Vector2(0.5f, 0), new Vector2(0, 85), new Vector2(680f, 44f));
            wRect.pivot = new Vector2(0.5f, 0.5f);
            whisperBacking = Graphic(wRect, new Color(0.032f, 0.048f, 0.044f, 0.64f), false);
            whisperText = FillText("WhisperText", Rect("WhisperInset", wRect, Vector2.zero, Vector2.one, new Vector2(14, 2), new Vector2(-14, -2)),
                17, new Color(0.92f, 0.92f, 0.86f, 0.95f), TextAnchor.MiddleCenter, false);
            whisperBacking.gameObject.SetActive(false);

            // DEC-V43-AUDIO-UX-ID-01: Quiet bottom-left tactical/sensory micro-indicator (alpha=0 & inactive during normal exploration!)
            statusMicroRoot = Fixed("StatusMicroCue", hud, new Vector2(0f, 0f), new Vector2(36f, 38f), new Vector2(280f, 34f));
            statusMicroBacking = Graphic(statusMicroRoot, new Color(0.030f, 0.048f, 0.044f, 0.72f), false);
            statusMicroBar = Graphic(Rect("StatusBar", statusMicroRoot, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(3f, 0f)),
                Accent, false);
            statusMicroText = FillText("StatusLabel", Rect("StatusInset", statusMicroRoot, Vector2.zero, Vector2.one, new Vector2(12, 1), new Vector2(-10, -1)),
                16, Ink, TextAnchor.MiddleLeft, true);
            statusMicroGroup = statusMicroRoot.gameObject.AddComponent<CanvasGroup>();
            statusMicroGroup.alpha = 0f;
            statusMicroGroup.blocksRaycasts = false;
            statusMicroGroup.interactable = false;
            statusMicroRoot.gameObject.SetActive(false);

            // Standalone 0-sidebar 3D inspection overlay (inside modal, leaves 100% viewport unobstructed!)
            standaloneRoot = Rect("Standalone3DOverlay", modal, Vector2.zero, Vector2.one);
            standaloneVignette = Graphic(Rect("FocusVignette", standaloneRoot, Vector2.zero, Vector2.one),
                new Color(0.004f, 0.010f, 0.009f, 0f), false);
            standaloneVignette.sprite = BuildVignetteSprite();
            standaloneVignette.transform.SetAsFirstSibling();
            standaloneHintText = MakeText(Rect("BottomWhisper", standaloneRoot, new Vector2(0.10f, 0.014f), new Vector2(0.90f, 0.056f)),
                15, new Color(0.86f, 0.88f, 0.82f, 0.78f), TextAnchor.MiddleCenter, false);
            var hShadow = standaloneHintText.gameObject.AddComponent<Shadow>();
            hShadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            hShadow.effectDistance = new Vector2(1f, -1f);

            var hoverBox = Fixed("HotspotHoverPill", standaloneRoot, Vector2.zero, Vector2.zero, new Vector2(260f, 32f));
            hoverBox.pivot = new Vector2(0.5f, 0f);
            standaloneHoverPill = Graphic(hoverBox, new Color(0.038f, 0.054f, 0.050f, 0.84f), false);
            standaloneHoverText = FillText("HoverLabel", Rect("Inset", hoverBox, Vector2.zero, Vector2.one, new Vector2(10, 2), new Vector2(-10, -2)),
                15, Ink, TextAnchor.MiddleCenter, true);
            standaloneHoverPill.gameObject.SetActive(false);

            standaloneChipBar = Rect("MicroChipBar", standaloneRoot, new Vector2(0.56f, 0.925f), new Vector2(0.975f, 0.978f));
            var chipLayout = standaloneChipBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            chipLayout.childAlignment = TextAnchor.MiddleRight;
            chipLayout.spacing = 8f;
            chipLayout.childControlWidth = false;
            chipLayout.childControlHeight = false;
            chipLayout.childForceExpandWidth = false;
            chipLayout.childForceExpandHeight = false;
            standaloneRoot.gameObject.SetActive(false);
        }

        private void TickMinimalHud()
        {
            if (standaloneVignette != null)
            {
                // Ease the periphery down as a held object comes up (and back out after it is put away).
                float want = standaloneOverlayActive ? 0.84f : 0f;
                var vc = standaloneVignette.color;
                vc.a = Mathf.MoveTowards(vc.a, want, UiDt * (want > vc.a ? 2.4f : 3.2f));
                standaloneVignette.color = vc;
            }
            if (objectiveGroup != null)
            {
                float targetAlpha = routeActive ? RoutePulse() : UiNow < objectivePulseUntil ? 0.88f : 0f;
                objectiveGroup.alpha = Mathf.MoveTowards(objectiveGroup.alpha, targetAlpha, UiDt * 1.4f);
            }
            if (statusMicroGroup != null && statusMicroRoot != null)
            {
                if (statusMicroTargetAlpha > 0.01f && !statusMicroRoot.gameObject.activeSelf)
                    statusMicroRoot.gameObject.SetActive(true);
                if (statusMicroRoot.gameObject.activeSelf)
                {
                    float spd = statusMicroTargetAlpha > statusMicroGroup.alpha ? 4.2f : 2.8f;
                    statusMicroGroup.alpha = Mathf.MoveTowards(statusMicroGroup.alpha, statusMicroTargetAlpha, UiDt * spd);
                    if (statusMicroTargetAlpha <= 0.01f && statusMicroGroup.alpha <= 0.01f)
                        statusMicroRoot.gameObject.SetActive(false);
                }
            }
            if (standaloneOverlayActive && IsModal && !ModalInputBlocked && modalOpenedFrame != Time.frameCount)
            {
                var keys = UnityEngine.InputSystem.Keyboard.current;
                if (keys != null)
                {
                    if (keys.lKey.wasPressedThisFrame && onStandaloneLargePrint != null)
                        onStandaloneLargePrint.Invoke();
                    else if (keys.gKey.wasPressedThisFrame && onStandaloneSecondary != null)
                        onStandaloneSecondary.Invoke();
                }
            }
        }

        internal void PulseObjectiveMinimal(string reality, string objective)
        {
            if (place != null) place.text = reality ?? "";
            if (task != null) task.text = objective ?? "";
            string key = (reality ?? "") + "|" + (objective ?? "");
            if (key != lastObjectiveKey && !string.IsNullOrEmpty(objective))
            {
                lastObjectiveKey = key;
                objectivePulseUntil = UiNow + 4.5f;
            }
        }

        internal void UpdateStatusMicroCue(string text, int tone = 0)
        {
            if (statusMicroRoot == null || statusMicroText == null) return;
            string next = text ?? "";
            if (next.Length == 0)
            {
                activeStatusMicroText = "";
                statusMicroTargetAlpha = 0f;
                return;
            }
            statusMicroTargetAlpha = 0.86f;
            if (!string.Equals(activeStatusMicroText, next, StringComparison.Ordinal))
            {
                activeStatusMicroText = next;
                statusMicroText.fontSize = Scaled(16);
                statusMicroText.text = next;
                if (statusMicroBar != null)
                {
                    statusMicroBar.color = tone switch
                    {
                        1 => new Color(0.95f, 0.78f, 0.42f, 0.94f), // Warm sanctuary / amber battery
                        2 => new Color(0.58f, 0.78f, 0.72f, 0.92f), // Shadow concealment cool sage
                        _ => new Color(0.92f, 0.92f, 0.84f, 0.90f), // Focused listening ivory
                    };
                }
                if (statusMicroRoot != null)
                    statusMicroRoot.sizeDelta = new Vector2(Mathf.Clamp(next.Length * 9.6f + 34f, 175f, 340f), Scaled(32));
            }
        }

        internal void ApplyCursorSettings(int sizeTier, bool highContrast)
        {
            cursorSizeTier = Mathf.Clamp(sizeTier, 0, 2);
            highContrastCursor = highContrast;
        }

        private float CrosshairScale => cursorSizeTier switch
        {
            0 => 0.82f,
            2 => 1.38f,
            _ => 1.0f
        };

        /// <summary>
        /// Commercial FPS horror contextual crosshair & world marker (Issue 11):
        /// - High-contrast dark-outlined center crosshair visible on both dark shadows & bright surfaces.
        /// - Morphs contextually ONLY when target != null (verified in reach + LOS); stays strictly idle neutral dot
        ///   when out of reach or occluded!
        /// </summary>
        public void UpdateWorldMarker(Camera cam, SceneTarget target, SceneTarget beyondReach,
            WorldMarkerKind kind, string minimalWhisper = null)
        {
            if (promptBacking != null && promptBacking.gameObject.activeSelf)
                promptBacking.gameObject.SetActive(false);

            ActiveWorldMarkerKind = kind;
            bool inReachInteractive = target != null && kind != WorldMarkerKind.None && kind != WorldMarkerKind.FarApproach;
            float s = CrosshairScale;
            float dotSz = (inReachInteractive ? 7.5f : 8.0f) * s;
            float outlinePad = (highContrastCursor ? 5.2f : 4.0f) * s;

            Color coreCol = highContrastCursor
                ? new Color(1.0f, 0.92f, 0.36f, inReachInteractive ? 0.98f : 0.94f)
                : new Color(0.98f, 0.96f, 0.88f, inReachInteractive ? 0.96f : 0.84f);
            Color ringCol = kind switch
            {
                WorldMarkerKind.UseItem => new Color(1.0f, 0.88f, 0.42f, 0.98f),
                WorldMarkerKind.Drag => new Color(0.98f, 0.88f, 0.56f, 0.96f),
                WorldMarkerKind.Pickup => new Color(0.92f, 0.98f, 0.82f, 0.96f),
                WorldMarkerKind.Talk => new Color(0.84f, 0.96f, 0.90f, 0.94f),
                WorldMarkerKind.ReadInspect or WorldMarkerKind.Clue => highContrastCursor
                    ? new Color(1.0f, 0.92f, 0.36f, 0.98f)
                    : new Color(0.98f, 0.95f, 0.78f, 0.96f),
                _ => coreCol
            };
            Color darkHalo = new Color(0.03f, 0.045f, 0.04f, highContrastCursor ? 0.94f : 0.82f);

            if (reticleRect != null && reticleImg != null)
            {
                reticleRect.sizeDelta = new Vector2(dotSz, dotSz);
                reticleRect.localRotation = Quaternion.identity;
                reticleImg.color = coreCol;
            }
            if (reticleOutlineRect != null && reticleOutlineImg != null)
            {
                reticleOutlineRect.sizeDelta = new Vector2(dotSz + outlinePad, dotSz + outlinePad);
                reticleOutlineImg.color = darkHalo;
            }
            if (reticleRingRect != null && reticleRingImg != null && reticleRingOutlineRect != null && reticleRingOutlineImg != null)
            {
                reticleRingRect.gameObject.SetActive(inReachInteractive);
                reticleRingOutlineRect.gameObject.SetActive(inReachInteractive);
                if (inReachInteractive)
                {
                    float ringSz = (kind is WorldMarkerKind.Drag or WorldMarkerKind.UseItem ? 30f : 26f) * s;
                    reticleRingRect.sizeDelta = new Vector2(ringSz, ringSz);
                    reticleRingImg.color = ringCol;
                    reticleRingOutlineRect.sizeDelta = new Vector2(ringSz + 4.5f * s, ringSz + 4.5f * s);
                    reticleRingOutlineImg.color = darkHalo;
                }
            }
            if (reticleContextGlyph != null)
            {
                string ctxGlyph = inReachInteractive ? kind switch
                {
                    WorldMarkerKind.Pickup => "+",
                    WorldMarkerKind.Drag => "↔",
                    WorldMarkerKind.ReadInspect or WorldMarkerKind.Clue => "◎",
                    WorldMarkerKind.Talk => "…",
                    WorldMarkerKind.UseItem => "★",
                    WorldMarkerKind.OpenClose => "◇",
                    _ => ""
                } : "";
                bool showGlyph = !string.IsNullOrEmpty(ctxGlyph);
                reticleContextGlyph.gameObject.SetActive(showGlyph);
                if (showGlyph)
                {
                    reticleContextGlyph.text = ctxGlyph;
                    reticleContextGlyph.color = ringCol;
                    reticleContextGlyph.fontSize = Mathf.RoundToInt(Scaled(15) * s);
                    reticleContextGlyph.rectTransform.anchoredPosition = new Vector2(0f, -24f * s);
                }
            }

            if (worldMarkerRoot != null)
            {
                // World-space pin ONLY for in-reach interactive targets (never show interactive pin for out-of-reach targets!)
                if (inReachInteractive && cam != null)
                {
                    Vector3 worldPt = target.handhold != null ? target.Contact : target.transform.position;
                    Vector3 sp = cam.WorldToScreenPoint(worldPt);
                    if (sp.z > 0.05f && sp.x >= 24f && sp.x <= Screen.width - 24f && sp.y >= 24f && sp.y <= Screen.height - 24f)
                    {
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, sp, null, out Vector2 localPt);
                        worldMarkerRoot.anchoredPosition = localPt + new Vector2(hud.rect.width * 0.5f, hud.rect.height * 0.5f);
                        float sz = (kind is WorldMarkerKind.ReadInspect or WorldMarkerKind.Clue ? 26f : 22f) * s;
                        worldMarkerRoot.sizeDelta = new Vector2(sz, sz);
                        worldMarkerRing.enabled = true;
                        worldMarkerRingOutline.enabled = true;
                        worldMarkerRing.color = ringCol;
                        worldMarkerRingOutline.color = darkHalo;
                        bool showPinDot = kind is WorldMarkerKind.Interact or WorldMarkerKind.OpenClose;
                        worldMarkerDot.enabled = showPinDot;
                        worldMarkerDotOutline.enabled = showPinDot;
                        worldMarkerDot.color = coreCol;
                        worldMarkerDotOutline.color = darkHalo;

                        string wGlyph = kind switch
                        {
                            WorldMarkerKind.ReadInspect or WorldMarkerKind.Clue => "?",
                            WorldMarkerKind.Drag => "↔",
                            WorldMarkerKind.Pickup => "+",
                            WorldMarkerKind.Talk => "…",
                            WorldMarkerKind.UseItem => "★",
                            _ => ""
                        };
                        if (!string.IsNullOrEmpty(wGlyph))
                        {
                            worldMarkerGlyph.text = wGlyph;
                            worldMarkerGlyph.color = ringCol;
                            worldMarkerGlyph.fontSize = Mathf.RoundToInt(Scaled(14) * s);
                            worldMarkerGlyph.gameObject.SetActive(true);
                        }
                        else
                        {
                            worldMarkerGlyph.gameObject.SetActive(false);
                        }
                        worldMarkerRoot.gameObject.SetActive(true);
                    }
                    else
                    {
                        worldMarkerRoot.gameObject.SetActive(false);
                    }
                }
                else
                {
                    worldMarkerRoot.gameObject.SetActive(false);
                }
            }

            // Minimal bottom contextual whisper ONLY when genuinely needed (drag / secondary Q / Large-Print accessibility)
            if (whisperBacking != null)
            {
                bool showWhisper = !string.IsNullOrEmpty(minimalWhisper);
                whisperBacking.gameObject.SetActive(showWhisper);
                if (showWhisper)
                {
                    whisperText.fontSize = Scaled(17);
                    whisperText.text = minimalWhisper;
                }
            }
        }

        /// <summary>
        /// Opens a 100% standalone 0-sidebar 3D inspection/device overlay (Physical Inspector 2.0, Diegetic Phone 3D,
        /// Physical Envelope 3D, Diegetic AN02 Clipboard). Hides the 2D modal panel completely!
        /// </summary>
        public void ShowStandaloneOverlay(
            string bottomWhisper,
            Action close,
            Action onClose = null,
            ActionChoice[] microChips = null,
            Action onLargePrintKey = null,
            Action onSecondaryKey = null,
            float backdropAlpha = 0.14f)
        {
            ClearModalPanel();
            standaloneOverlayActive = true;
            dismiss = close;
            onCloseExtra = onClose;
            onStandaloneLargePrint = onLargePrintKey;
            onStandaloneSecondary = onSecondaryKey;
            focus.Clear();
            selected = -1;

            modalBackdrop.color = new Color(0.010f, 0.015f, 0.014f, backdropAlpha);
            modalBackdrop.raycastTarget = false;
            panel.gameObject.SetActive(false);

            standaloneHintText.fontSize = Scaled(15);
            standaloneHintText.text = bottomWhisper ?? "";
            standaloneHoverPill.gameObject.SetActive(false);
            Hide3DHotspotMarkers();
            RebuildStandaloneChips(microChips);

            standaloneRoot.gameObject.SetActive(true);
            bool wasModal = IsModal;
            modal.gameObject.SetActive(true);
            modalOpenedFrame = Time.frameCount;
            hud.gameObject.SetActive(false);
            if (!wasModal) OpenChanged?.Invoke();
        }

        public void SetStandaloneBottomWhisper(string text)
        {
            if (standaloneHintText != null)
                standaloneHintText.text = text ?? "";
        }

        public void Update3DHotspotMarkers(IReadOnlyList<ProjectedHotspot3D> hotspots, bool showIdleMarkers = true,
            bool paperReading = false)
        {
            if (standaloneRoot == null || !standaloneRoot.gameObject.activeSelf)
                return;
            int count = hotspots != null ? hotspots.Count : 0;
            while (showIdleMarkers && hotspotPool.Count < count)
            {
                var rt = new GameObject("Hotspot3D_" + hotspotPool.Count, typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(standaloneRoot, false);
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(24f, 24f);
                var rGo = new GameObject("Ring", typeof(RectTransform), typeof(Image));
                rGo.transform.SetParent(rt, false);
                var rRt = rGo.GetComponent<RectTransform>();
                rRt.anchorMin = Vector2.zero; rRt.anchorMax = Vector2.one;
                rRt.offsetMin = Vector2.zero; rRt.offsetMax = Vector2.zero;
                var ring = rGo.GetComponent<Image>();
                ring.sprite = ringSprite;
                ring.raycastTarget = false;
                var dGo = new GameObject("Dot", typeof(RectTransform), typeof(Image));
                dGo.transform.SetParent(rt, false);
                var dRt = dGo.GetComponent<RectTransform>();
                dRt.anchorMin = dRt.anchorMax = new Vector2(0.5f, 0.5f);
                dRt.sizeDelta = new Vector2(7f, 7f);
                var dot = dGo.GetComponent<Image>();
                dot.sprite = circleDotSprite;
                dot.raycastTarget = false;
                rt.gameObject.SetActive(false);
                hotspotPool.Add((rt, ring, dot));
            }

            ProjectedHotspot3D? hovered = null;
            if (!showIdleMarkers)
            {
                for (int i = 0; i < hotspotPool.Count; i++)
                    hotspotPool[i].root.gameObject.SetActive(false);
                for (int i = 0; i < count; i++)
                {
                    if (hotspots[i].Hovered && !string.IsNullOrEmpty(hotspots[i].Label))
                    {
                        hovered = hotspots[i];
                        break;
                    }
                }
            }
            else
            {
                for (int i = 0; i < hotspotPool.Count; i++)
                {
                    var slot = hotspotPool[i];
                    if (i >= count)
                    {
                        slot.root.gameObject.SetActive(false);
                        continue;
                    }
                    var hs = hotspots[i];
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(standaloneRoot, hs.ScreenPos, null, out Vector2 lp);
                    slot.root.anchoredPosition = lp + new Vector2(standaloneRoot.rect.width * 0.5f, standaloneRoot.rect.height * 0.5f);
                    float size = hs.Hovered ? 28f : 19f;
                    slot.root.sizeDelta = new Vector2(size, size);
                    slot.ring.color = hs.Marked
                        ? new Color(0.86f, 0.34f, 0.28f, hs.Hovered ? 0.96f : 0.78f)
                        : hs.Hovered
                            ? new Color(0.98f, 0.94f, 0.72f, 0.96f)
                            : new Color(0.92f, 0.90f, 0.78f, 0.62f);
                    slot.dot.color = hs.Marked
                        ? new Color(0.94f, 0.42f, 0.36f, 0.95f)
                        : new Color(0.98f, 0.96f, 0.84f, hs.Hovered ? 0.96f : 0.70f);
                    slot.root.gameObject.SetActive(true);
                    if (hs.Hovered && !string.IsNullOrEmpty(hs.Label)) hovered = hs;
                }
            }

            if (hovered.HasValue)
            {
                var h = hovered.Value;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(standaloneRoot, h.ScreenPos, null, out Vector2 lp);
                var pillRt = standaloneHoverPill.rectTransform;
                standaloneHoverText.fontSize = Scaled(15);
                standaloneHoverText.text = h.Label;
                // At the normal clipboard pose the receiver line was hidden behind its
                // own tooltip. Reserve the left margin opposite the top-right controls.
                var size = standaloneRoot.rect.size;
                float width = Mathf.Clamp(standaloneHoverText.preferredWidth + 30f, 120f, size.x * .50f);
                float height = Mathf.Max(32f, standaloneHoverText.fontSize * 1.65f + 8f);
                if (standaloneHoverText.preferredWidth + 20f > width) height *= 2f;
                pillRt.sizeDelta = new Vector2(width, height);
                float px = Mathf.Clamp(lp.x + size.x * .5f, width * .5f + 12f, size.x - width * .5f - 12f);
                float py = Mathf.Clamp(lp.y + size.y * .5f + 22f, 70f, size.y - height - 32f);
                pillRt.anchoredPosition = paperReading
                    ? new Vector2(size.x * .025f + width * .5f, size.y * .97f - height)
                    : new Vector2(px, py);
                standaloneHoverPill.gameObject.SetActive(true);
            }
            else
            {
                standaloneHoverPill.gameObject.SetActive(false);
            }
        }

        internal void Hide3DHotspotMarkers()
        {
            for (int i = 0; i < hotspotPool.Count; i++)
                hotspotPool[i].root.gameObject.SetActive(false);
            if (standaloneHoverPill != null) standaloneHoverPill.gameObject.SetActive(false);
        }

        private void RebuildStandaloneChips(ActionChoice[] microChips)
        {
            for (int i = 0; i < standaloneChips.Count; i++)
                if (standaloneChips[i] != null) Destroy(standaloneChips[i]);
            standaloneChips.Clear();
            if (microChips == null || microChips.Length == 0) return;
            for (int i = 0; i < microChips.Length; i++)
            {
                var spec = microChips[i];
                // "Label [Key]" -> a physical keycap glyph + a quiet label (AAA prompt language) instead of a boxed button caption.
                string chipLabel = spec.Label ?? "";
                string capText = null;
                int lb = chipLabel.LastIndexOf('[');
                if (lb > 0 && chipLabel.EndsWith("]"))
                {
                    capText = chipLabel.Substring(lb + 1, chipLabel.Length - lb - 2);
                    chipLabel = chipLabel.Substring(0, lb).TrimEnd();
                }
                float capW = capText != null ? Mathf.Max(26f, capText.Length * 10f + 14f) : 0f;
                var go = new GameObject("MicroChip_" + i, typeof(RectTransform));
                go.transform.SetParent(standaloneChipBar, false);
                var rt = go.GetComponent<RectTransform>();
                float width = Mathf.Clamp(chipLabel.Length * 9.5f + 28f + (capText != null ? capW + 8f : 0f), 82f, 300f);
                rt.sizeDelta = new Vector2(width, 34f);
                var bg = Graphic(rt, new Color(0.032f, 0.048f, 0.044f, 0.62f), true);
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                var cols = btn.colors;
                cols.normalColor = new Color(0.90f, 0.94f, 0.88f);
                cols.highlightedColor = new Color(1f, 1f, 0.92f);
                cols.pressedColor = new Color(0.72f, 0.84f, 0.72f);
                btn.colors = cols;
                var nav = btn.navigation;
                nav.mode = Navigation.Mode.None;
                btn.navigation = nav;
                btn.interactable = spec.Enabled;
                if (spec.Enabled)
                {
                    btn.onClick.AddListener(() => { if (!ModalInputBlocked) spec.Press?.Invoke(); });
                    focus.Add(btn);
                }
                float textInset = 10f;
                if (capText != null)
                {
                    var cap = Rect("KeyCap", rt, new Vector2(0f, 0.14f), new Vector2(0f, 0.86f), new Vector2(7f, 0f), new Vector2(7f + capW, 0f));
                    Graphic(cap, new Color(0.86f, 0.88f, 0.80f, 0.92f), false);
                    Graphic(Rect("CapShade", cap, Vector2.zero, new Vector2(1f, 0.16f)), new Color(0.46f, 0.50f, 0.44f, 0.9f), false);
                    FillText("CapGlyph", Rect("CapInset", cap, Vector2.zero, Vector2.one, new Vector2(2, 2), new Vector2(-2, -1)),
                        13, new Color(0.07f, 0.10f, 0.09f), TextAnchor.MiddleCenter, true).text = capText;
                    textInset = 7f + capW + 8f;
                }
                FillText("ChipLabel", Rect("Inset", rt, Vector2.zero, Vector2.one, new Vector2(textInset, 0), new Vector2(-10, 0)),
                    15, spec.Enabled ? Ink : Secondary, capText != null ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, true).text = chipLabel;
                standaloneChips.Add(go);
            }
        }

        private void ClearStandaloneOverlayState()
        {
            standaloneOverlayActive = false;
            if (standaloneVignette != null) { var vc = standaloneVignette.color; vc.a = 0f; standaloneVignette.color = vc; }
            onStandaloneLargePrint = null;
            onStandaloneSecondary = null;
            Hide3DHotspotMarkers();
            if (standaloneRoot != null) standaloneRoot.gameObject.SetActive(false);
            if (panel != null) panel.gameObject.SetActive(true);
        }

        /// <summary>Radial falloff: clear in the middle ~45 %, darkening smoothly to the screen corners.</summary>
        private static Sprite BuildVignetteSprite()
        {
            if (vignetteSprite != null) return vignetteSprite;
            const int w = 96, h = 54;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "CTCC_FocusVignette",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = ((x + 0.5f) / w * 2f - 1f) * 0.92f;
                    float dy = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1.30f, d));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            vignetteSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return vignetteSprite;
        }

        private static Sprite BuildCircleSprite(int size, bool filled)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = filled ? "MinimalHudDot" : "MinimalHudRing",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            float outer = half - 1.5f;
            float inner = outer - Mathf.Max(2.8f, size * 0.085f);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;
                    if (filled)
                    {
                        alpha = Mathf.Clamp01((outer - r) * 0.9f + 0.5f);
                    }
                    else
                    {
                        float aOut = Mathf.Clamp01((outer - r) * 0.9f + 0.5f);
                        float aIn = Mathf.Clamp01((r - inner) * 0.9f + 0.5f);
                        alpha = aOut * aIn;
                    }
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
