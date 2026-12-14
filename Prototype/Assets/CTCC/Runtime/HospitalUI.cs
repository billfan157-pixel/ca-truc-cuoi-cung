using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CTCC
{
    public enum SubtitleStyle
    {
        Standard,
        Reaction,
        SilentThought,
    }

    internal readonly struct DocumentHotspot
    {
        public readonly Rect Uv;
        public readonly bool Marked;
        public readonly string Label;
        public readonly Action Press;

        public DocumentHotspot(Rect uv, bool marked, string label, Action press)
        {
            Uv = uv;
            Marked = marked;
            Label = label;
            Press = press;
        }
    }

    public readonly struct ActionChoice
    {
        public readonly string Label;
        public readonly Action Press;
        public readonly bool Enabled;
        public ActionChoice(string label, Action press, bool enabled = true)
        {
            Label = label;
            Press = press;
            Enabled = enabled;
        }
    }

    public sealed partial class HospitalUI : MonoBehaviour
    {
        private static readonly Color Ink = new(0.91f, 0.91f, 0.84f);
        private static readonly Color Secondary = new(0.70f, 0.77f, 0.72f);
        private static readonly Color Accent = new(0.80f, 0.85f, 0.64f);
        private static readonly Color Frame = new(0.42f, 0.52f, 0.44f, 0.75f);
        private static readonly Color ScreenDark = new(0.052f, 0.078f, 0.072f, 0.94f);
        private static readonly Color InspectDark = new(0.045f, 0.068f, 0.064f, 0.88f);

        private readonly List<Button> focus = new();
        private Font standard, heading;
        private RectTransform canvas, hud, modal, panel, reticleRect, cueRoot;
        private Image fade, cueBacking, promptBacking, modalBackdrop, panelBg, reticleImg, toastBacking, chapterBacking;
        private Text place, task, prompt, cue, help, toastTitle, toastBody, chapterEyebrow, chapterTitle;
        private CanvasGroup cueGroup;
        private CanvasGroup trailingThought;
        private float thoughtFadeInEnd, thoughtFadeOutEnd;
        private SubtitleStyle cueStyle;
        private Action dismiss;
        private Action onCloseExtra;
        private ScrollRect readingScroll;
        private float cueUntil, cueFadeInEnd, cueHideAt, toastUntil, chapterUntil;
        private float scale = 1f;
        private bool captions = true;
        private bool highContrastThoughtBox;
        private float thoughtReadDurationScale = 1f;
        private int selected;
        private int modalOpenedFrame = -1;

        public bool IsModal => modal != null && modal.gameObject.activeSelf;
        public bool ModalInputBlocked { get; set; }
        public event Action OpenChanged;
        public Action OnUiClick;
        internal Color ActiveCueTextColor => cue != null ? cue.color : Color.clear;
        internal Color ActiveCueBackingColor => cueBacking != null ? cueBacking.color : Color.clear;
        internal bool ActiveCueBackingEnabled => cueBacking != null && cueBacking.enabled;
        internal SubtitleStyle ActiveCueStyle => cueStyle;
        internal float EffectiveThoughtDurationScale =>
            thoughtReadDurationScale > 1.05f ? Mathf.Clamp(thoughtReadDurationScale, 1f, 1.6f)
            : scale >= 1.25f ? 1.35f : 1f;

        public void Initialize()
        {
            standard = Resources.Load<Font>("CTCC/BeVietnamPro-Regular");
            heading = Resources.Load<Font>("CTCC/BeVietnamPro-SemiBold");
            if (standard == null || heading == null)
                throw new InvalidOperationException("Vietnamese UI typefaces are missing.");

            var root = new GameObject("CTCC · Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var c = root.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 12;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.65f;
            canvas = root.GetComponent<RectTransform>();

            var events = new GameObject("Interface navigation", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
            var module = events.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            module.move = null;
            module.submit = null;
            module.cancel = null;

            hud = Rect("Play controls", canvas, Vector2.zero, Vector2.one);
            // Subtle dark vignette header bar top-left for razor-sharp contrast over bright B or dark R
            var objBg = Fixed("ObjectiveBacking", hud, new Vector2(0, 1), new Vector2(40, -80), new Vector2(620, 114));
            Graphic(objBg, new Color(0.035f, 0.052f, 0.048f, 0.52f), false);
            Graphic(Rect("ObjAccentBar", objBg, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(3, 0)), Accent, false);

            place = FloatText("Current reality", hud, new Vector2(0, 1), new Vector2(56, -48), new Vector2(590, 38), 19,
                Accent, TextAnchor.UpperLeft, true);
            task = FloatText("Objective", hud, new Vector2(0, 1), new Vector2(56, -98), new Vector2(590, 68), 22,
                Ink, TextAnchor.MiddleLeft, true);
            help = FloatText("Controls", hud, new Vector2(0, 0), new Vector2(44, 24), new Vector2(1100, 34), 17,
                new Color(0.72f, 0.78f, 0.73f, 0.72f), TextAnchor.MiddleLeft);

            // Morphing atmospheric crosshair dot
            reticleRect = Fixed("Aim", hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5, 5));
            reticleRect.pivot = new Vector2(0.5f, 0.5f);
            reticleImg = Graphic(reticleRect, new Color(0.95f, 0.92f, 0.78f, 0.62f), false);

            // Compact diegetic prompt pill (wide enough for dual-action prompts at 130% text scale)
            var tag = Fixed("Interaction", hud, new Vector2(0.5f, 0.5f), new Vector2(0, -72), new Vector2(760, 54));
            tag.pivot = new Vector2(0.5f, 0.5f);
            promptBacking = Graphic(tag, new Color(0.042f, 0.065f, 0.058f, 0.84f), false);
            Graphic(Rect("PromptBorder", tag, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 2)), Accent, false);
            prompt = FillText("Prompt", Rect("PromptInset", tag, Vector2.zero, Vector2.one, new Vector2(18, 2), new Vector2(-18, -2)),
                20, Ink, TextAnchor.MiddleCenter, true);

            // Directional audio caption / subtitle strip.
            // StandardSubtitle uses a soft box; SilentThoughtSubtitle is italic, boxless and lower.
            var subtitle = Fixed("Caption", hud, new Vector2(0.5f, 0.115f), Vector2.zero, new Vector2(1080, 70));
            subtitle.pivot = new Vector2(0.5f, 0.5f);
            cueRoot = subtitle;
            cueBacking = Graphic(subtitle, new Color(0.038f, 0.058f, 0.054f, 0.72f), false);
            cueGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
            cue = FillText("Subtitle", Rect("SubtitleInset", subtitle, Vector2.zero, Vector2.one, new Vector2(16, 2), new Vector2(-16, -2)),
                21, Ink, TextAnchor.MiddleCenter);
            var cueShadow = cue.gameObject.AddComponent<Shadow>();
            cueShadow.effectColor = new Color(0f, 0f, 0f, 0.82f);
            cueShadow.effectDistance = new Vector2(1.2f, -1.2f);
            cueBacking.gameObject.SetActive(false);

            // Non-blocking diegetic environmental observation toast (bottom-right, cleanly above Caption & QuickSlotBar!)
            var toastBox = Fixed("ObservationToast", hud, new Vector2(1, 0), new Vector2(-604, 256), new Vector2(564, 158));
            toastBacking = Graphic(toastBox, new Color(0.042f, 0.066f, 0.060f, 0.90f), false);
            Graphic(Rect("ToastRule", toastBox, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(4, 0)), Accent, false);
            toastTitle = MakeText(Rect("ToastTitle", toastBox, new Vector2(0, 0.64f), new Vector2(1, 1), new Vector2(20, 0), new Vector2(-16, -8)),
                20, Accent, TextAnchor.MiddleLeft, true);
            toastBody = MakeText(Rect("ToastBody", toastBox, new Vector2(0, 0), new Vector2(1, 0.66f), new Vector2(20, 10), new Vector2(-16, -2)),
                19, Ink, TextAnchor.UpperLeft, false);
            toastBacking.gameObject.SetActive(false);

            // Filmic Chapter Title Banner (non-blocking top-center overlay)
            var chapBox = Fixed("ChapterBanner", hud, new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(720, 108));
            chapBox.pivot = new Vector2(0.5f, 0.5f);
            chapterBacking = Graphic(chapBox, new Color(0.032f, 0.050f, 0.046f, 0.84f), false);
            Graphic(Rect("ChapterRule", chapBox, new Vector2(0.18f, 0), new Vector2(0.82f, 0), Vector2.zero, new Vector2(0, 2)), Accent, false);
            chapterEyebrow = MakeText(Rect("ChapterEyebrow", chapBox, new Vector2(0, 0.56f), new Vector2(1, 1), new Vector2(16, 0), new Vector2(-16, -10)),
                18, Accent, TextAnchor.MiddleCenter, true);
            chapterTitle = MakeText(Rect("ChapterTitle", chapBox, new Vector2(0, 0.06f), new Vector2(1, 0.60f), new Vector2(16, 6), new Vector2(-16, 0)),
                34, Ink, TextAnchor.MiddleCenter, true);
            chapterBacking.gameObject.SetActive(false);

            // Modal / Side Inspect Container
            modal = Rect("Reading", canvas, Vector2.zero, Vector2.one);
            modalBackdrop = Graphic(modal, new Color(0.012f, 0.020f, 0.017f, 0.72f), true);
            panel = Rect("Reading page", modal, new Vector2(0.195f, 0.092f), new Vector2(0.805f, 0.908f));
            panelBg = Graphic(panel, ScreenDark, true);
            modal.gameObject.SetActive(false);

            fade = Graphic(Rect("Reality transition", canvas, Vector2.zero, Vector2.one), Color.clear, true);
            fade.gameObject.SetActive(false);

            InitMinimalHudElements();
        }

        public void Apply(VisitSettings options)
        {
            scale = Mathf.Clamp(options.textScale, 0.85f, 1.35f);
            captions = options.captions;
            highContrastThoughtBox = options.highContrastThoughtBox;
            thoughtReadDurationScale = options.thoughtReadDurationScale > 0.1f
                ? Mathf.Clamp(options.thoughtReadDurationScale, 1f, 1.6f) : 1f;
            ApplyCursorSettings(options.cursorSize, options.highContrastCursor);
            place.fontSize = Scaled(19);
            task.fontSize = Scaled(22);
            help.fontSize = Scaled(17);
            prompt.fontSize = Scaled(20);
            cue.fontSize = Scaled(21);
            toastTitle.fontSize = Scaled(20);
            toastBody.fontSize = Scaled(19);
            help.text = options.alternateBindings
                ? "Mũi tên Đi  ·  K Tương tác  ·  L Đèn pin  ·  Chuột phải/V Lắng nghe  ·  Ctrl/C Cúi  ·  P Điện thoại  ·  J Ba lô  ·  Esc Menu"
                : "WASD Đi  ·  E Tương tác  ·  F Đèn pin  ·  Chuột phải/V Lắng nghe  ·  Ctrl/C Cúi  ·  P Điện thoại  ·  Tab Ba lô  ·  Esc Menu";
        }

        public void Hud(string reality, string objective)
        {
            PulseObjectiveMinimal(reality, objective);
        }

        public void Prompt(string text)
        {
            // Minimal HUD (Phase 2.5): never re-show the giant 760x54 center prompt banner; route essential strings to bottom whisper.
            if (promptBacking != null) promptBacking.gameObject.SetActive(false);
            if (prompt != null) prompt.text = text ?? "";
            if (whisperBacking != null)
            {
                bool has = !string.IsNullOrEmpty(text);
                whisperBacking.gameObject.SetActive(has);
                if (has)
                {
                    whisperText.fontSize = Scaled(17);
                    whisperText.text = text;
                }
            }
        }

        private static float UiNow => Time.captureFramerate > 0 ? Time.time : Time.unscaledTime;
        private static float UiDt => Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime;

        public void Caption(string text, float seconds = 4f, bool essential = false, bool aboveModal = false) =>
            CaptionStyled(text, seconds, essential, aboveModal, SubtitleStyle.Standard);

        public void CaptionStyled(string text, float seconds, bool essential, bool aboveModal, SubtitleStyle style)
        {
            if (!captions && !essential) return;
            var parent = aboveModal ? canvas : hud;
            if (cueBacking.transform.parent != parent)
                cueBacking.transform.SetParent(parent, false);
            if (aboveModal) cueBacking.transform.SetAsLastSibling();
            cueStyle = style;
            cue.text = text;
            cue.fontStyle = style == SubtitleStyle.Standard ? FontStyle.Normal : FontStyle.Italic;
            cue.color = style switch
            {
                SubtitleStyle.Reaction => new Color(0.902f, 0.914f, 0.894f, 1f),       // #E6E9E4
                SubtitleStyle.SilentThought => new Color(0.957f, 0.945f, 0.910f, 1f),  // #F4F1E8 (DEC-VO-01 WCAG AA)
                _ => new Color(0.949f, 0.957f, 0.949f, 1f),                            // #F2F4F2
            };
            // DEC-VO-01 / AU05: SilentThoughtSubtitle uses a soft WCAG AA scrim (#101414 @ 0.56, or 0.80 HighContrastThoughtBox).
            cueBacking.enabled = true;
            cueBacking.color = style switch
            {
                SubtitleStyle.SilentThought => new Color(0.063f, 0.078f, 0.078f, highContrastThoughtBox ? 0.80f : 0.56f),
                SubtitleStyle.Reaction => new Color(0.038f, 0.058f, 0.054f, 0.55f),
                _ => new Color(0.038f, 0.058f, 0.054f, 0.72f),
            };
            cueGroup.alpha = style == SubtitleStyle.SilentThought ? 0f : 1f;
            SyncCueLayoutForModal(aboveModal);
            float effectiveSeconds = style == SubtitleStyle.SilentThought
                ? Mathf.Clamp(seconds * EffectiveThoughtDurationScale, 2.8f, 7.2f)
                : seconds;
            float now = UiNow;
            cueUntil = now + effectiveSeconds;
            cueFadeInEnd = now + (style == SubtitleStyle.SilentThought ? 0.35f : 0f);
            cueHideAt = cueUntil + (style == SubtitleStyle.SilentThought ? 0.6f : 0f);
            cueBacking.gameObject.SetActive(true);
        }

        private void SyncCueLayoutForModal(bool aboveModal)
        {
            if (cueRoot == null) return;
            // P0-3: Keep subtitles inside the left 3D viewport when Inventory 2.0 right panel (x=0.555..0.972) is open,
            // and immediately re-center whenever Inventory 2.0 closes.
            if (inventory2Open && aboveModal)
            {
                cueRoot.sizeDelta = new Vector2(860f, 70f);
                cueRoot.anchoredPosition = new Vector2(-415f, cueStyle == SubtitleStyle.SilentThought ? -22f : -12f);
            }
            else
            {
                cueRoot.sizeDelta = new Vector2(1080f, 70f);
                cueRoot.anchoredPosition = cueStyle == SubtitleStyle.SilentThought ? new Vector2(0f, -22f) :
                    trailingThought != null && trailingThought.gameObject.activeSelf ? new Vector2(0f, 58f) : Vector2.zero;
            }
        }

        /// <summary>Core v3.6.2 DEC-VO-01 SilentThoughtSubtitle: italic #F4F1E8, soft WCAG AA scrim #101414 (0.56 / 0.80), duration scale.</summary>
        public void SilentThought(string text, float seconds) =>
            CaptionStyled(text, seconds, true, false, SubtitleStyle.SilentThought);

        // A fast return from 101 can reach the PA trigger during the EX01 reading time.
        // Keep the existing line in place, with its original clock, below the PA caption.
        internal void PreserveThoughtForPa()
        {
            if (!IsReadingThought) return;
            if (trailingThought == null)
            {
                trailingThought = Instantiate(cueGroup, hud, false);
                trailingThought.name = "CH01 · Remaining thought";
            }
            Text copy = trailingThought.GetComponentInChildren<Text>(true);
            copy.text = cue.text;
            copy.fontSize = cue.fontSize;
            copy.color = cue.color;
            trailingThought.GetComponent<Image>().color = cueBacking.color;
            trailingThought.alpha = cueGroup.alpha;
            thoughtFadeInEnd = cueFadeInEnd;
            thoughtFadeOutEnd = cueHideAt;
            trailingThought.gameObject.SetActive(true);
            cueBacking.gameObject.SetActive(false);
        }

        internal void ClearCaption(string text)
        {
            if (cue.text == text) cueBacking.gameObject.SetActive(false);
        }

        internal void ClearTransientMessages()
        {
            if (trailingThought != null) trailingThought.gameObject.SetActive(false);
            cueUntil = 0f;
            cueHideAt = 0f;
            toastUntil = 0f;
            chapterUntil = 0f;
            if (cueBacking != null) cueBacking.gameObject.SetActive(false);
            if (toastBacking != null) toastBacking.gameObject.SetActive(false);
            if (chapterBacking != null) chapterBacking.gameObject.SetActive(false);
        }

        internal bool IsReadingThought => cueStyle == SubtitleStyle.SilentThought && cueBacking != null &&
            cueBacking.gameObject.activeInHierarchy && UiNow < cueHideAt;

        internal bool IsShowingCaption(string text) =>
            cueBacking != null && cueBacking.gameObject.activeSelf && cue != null && cue.text == text;

        public void Toast(string title, string body, float seconds = 6f)
        {
            toastTitle.text = title;
            toastBody.text = body;
            toastUntil = UiNow + seconds;
            toastBacking.gameObject.SetActive(true);
        }

        public void ShowChapterCard(string eyebrow, string title, float seconds = 4.2f)
        {
            if (chapterBacking == null) return;
            chapterEyebrow.text = eyebrow;
            chapterTitle.text = title;
            chapterUntil = UiNow + seconds;
            chapterBacking.gameObject.SetActive(true);
        }

        public void Show(string section, string title, string body, ActionChoice[] buttons, Action close,
            Texture splitImage = null, int initialFocus = 0, bool largePrint = false)
        {
            ShowLayout(section, title, body, buttons, close, splitImage, sideInspectMode: false, onClose: null, inspectHint: null,
                initialFocus: initialFocus, largePrint: largePrint);
        }

        public void ShowInspectSidebar(string section, string title, string body, ActionChoice[] buttons, Action close, Action onClose = null, string inspectHint = null)
        {
            ShowLayout(section, title, body, buttons, close, splitImage: null, sideInspectMode: true, onClose: onClose, inspectHint: inspectHint);
        }

        private void ShowLayout(string section, string title, string body, ActionChoice[] buttons, Action close,
            Texture splitImage, bool sideInspectMode, Action onClose, string inspectHint, int initialFocus = 0,
            bool largePrint = false)
        {
            ClearStandaloneOverlayState();
            ClearModalPanel();
            dismiss = close;
            onCloseExtra = onClose;
            focus.Clear();
            selected = -1;

            if (sideInspectMode)
            {
                // Leave left 62% completely clear for the live lit 3D Physical Inspector!
                modalBackdrop.color = new Color(0.01f, 0.018f, 0.016f, 0.16f);
                modalBackdrop.raycastTarget = false;
                panel.anchorMin = new Vector2(0.625f, 0.065f);
                panel.anchorMax = new Vector2(0.968f, 0.935f);
                panelBg.color = InspectDark;
            }
            else
            {
                modalBackdrop.color = new Color(0.012f, 0.020f, 0.017f, 0.72f);
                modalBackdrop.raycastTarget = true;
                panel.anchorMin = new Vector2(0.175f, 0.072f);
                panel.anchorMax = new Vector2(0.825f, 0.928f);
                panelBg.color = ScreenDark;
            }

            // Subtle frame edge border
            Graphic(Rect("BorderTop", panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -2), Vector2.zero), Frame, false);
            Graphic(Rect("BorderLeft", panel, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(2, 0)), Frame, false);

            int padX = sideInspectMode ? 28 : 44;
            int titleSize = sideInspectMode ? 32 : 42;
            var h = Rect("Document header", panel, new Vector2(0, 0.80f), new Vector2(1, 1), new Vector2(padX, 2), new Vector2(-padX, -22));
            FloatText("Section", h, new Vector2(0, 1), new Vector2(0, -18), new Vector2(720, 32), sideInspectMode ? 17 : 20,
                Accent, TextAnchor.MiddleLeft, true).text = section;
            var name = Rect("Title", h, new Vector2(0, 0.10f), new Vector2(1, 0.68f));
            FillText("Title text", name, titleSize, Ink, TextAnchor.MiddleLeft, true).text = title;
            Graphic(Rect("Header rule", panel, new Vector2(0, 0.796f), new Vector2(1, 0.797f), new Vector2(padX, 0), new Vector2(-padX, 0)), Frame, false);

            float maxShelf = buttons.Length > 7 ? 0.56f : 0.49f;
            float perBtn = buttons.Length > 8 ? 0.049f : (sideInspectMode ? 0.068f : 0.064f);
            float shelf = Mathf.Min(maxShelf, 0.05f + buttons.Length * perBtn);
            float split = splitImage != null ? 0.63f : 1f;
            var bodyArea = Rect("Scrollable content", panel, new Vector2(0, shelf), new Vector2(split, 0.784f),
                new Vector2(padX, 10), new Vector2(-padX + 4, -10));
            var scroll = bodyArea.gameObject.AddComponent<ScrollRect>();
            readingScroll = scroll;
            Graphic(bodyArea, Color.clear, true);
            bodyArea.gameObject.AddComponent<RectMask2D>();
            var bodyRect = Rect("Page text", bodyArea, new Vector2(0, 1), new Vector2(1, 1));
            bodyRect.pivot = new Vector2(0.5f, 1);
            bodyRect.sizeDelta = new Vector2(0, 1);
            var layout = bodyRect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            var fit = bodyRect.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            int readingSize = largePrint ? 29 : (sideInspectMode ? 20 : 22);
            var article = FillText("Readable copy", bodyRect, readingSize, Ink, TextAnchor.UpperLeft);
            string footerHint = sideInspectMode
                ? "\n\n<color=#a6b6a8>" + (string.IsNullOrEmpty(inspectHint)
                    ? "Kéo chuột hoặc WASD để xoay vật · Lăn chuột / Q-Z để thu phóng"
                    : inspectHint) + "</color>"
                : "";
            article.text = body + footerHint;
            article.supportRichText = true;
            article.lineSpacing = 1.16f;
            scroll.viewport = bodyArea;
            scroll.content = bodyRect;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            if (splitImage != null)
            {
                var media = Rect("Evidence photograph", panel, new Vector2(0.64f, shelf + 0.018f), new Vector2(1, 0.780f),
                    new Vector2(4, 0), new Vector2(-42, -8));
                var frame = Rect("Image within column", media, Vector2.zero, Vector2.one);
                var image = frame.gameObject.AddComponent<RawImage>();
                image.texture = splitImage;
                image.raycastTarget = false;
                var keep = frame.gameObject.AddComponent<AspectRatioFitter>();
                keep.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                keep.aspectRatio = (float)splitImage.width / splitImage.height;
            }

            BuildActionShelf(buttons, padX, shelf, sideInspectMode, largePrint);

            modal.gameObject.SetActive(true);
            modalOpenedFrame = Time.frameCount;
            hud.gameObject.SetActive(false);
            OpenChanged?.Invoke();
            MoveFocus(initialFocus + 1);
        }

        private void BuildActionShelf(ActionChoice[] buttons, int padX, float shelf, bool sideInspectMode, bool largePrint = false)
        {
            var footer = Rect("Actions", panel, new Vector2(0, 0), new Vector2(1, shelf), new Vector2(padX, 18), new Vector2(-padX, -4));
            int fontSz = largePrint ? 25 : (buttons.Length > 8 ? 18 : (sideInspectMode ? 19 : 21));
            for (int i = 0; i < buttons.Length; i++)
            {
                float h0 = 1f - (i + 1f) / buttons.Length;
                float h1 = 1f - i / (float)buttons.Length;
                var row = Rect("Action " + i, footer, new Vector2(0, h0), new Vector2(1, h1), new Vector2(0, 2), new Vector2(0, -2));
                var spec = buttons[i];
                var btnBg = Graphic(row, new Color(0.145f, 0.205f, 0.175f), true);
                var button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = btnBg;
                var colors = button.colors;
                colors.normalColor = new Color(0.76f, 0.83f, 0.73f);
                colors.selectedColor = new Color(0.94f, 0.99f, 0.78f);
                colors.highlightedColor = new Color(0.97f, 0.99f, 0.88f);
                colors.pressedColor = new Color(0.68f, 0.86f, 0.70f);
                colors.disabledColor = new Color(0.32f, 0.41f, 0.39f);
                button.colors = colors;
                var nav = button.navigation;
                nav.mode = Navigation.Mode.None;
                button.navigation = nav;
                button.interactable = spec.Enabled;
                if (spec.Enabled)
                {
                    button.onClick.AddListener(() =>
                    {
                        if (ModalInputBlocked) return;
                        OnUiClick?.Invoke();
                        spec.Press?.Invoke();
                    });
                    focus.Add(button);
                }
                var label = Rect("Inset", row, Vector2.zero, Vector2.one, new Vector2(16, 1), new Vector2(-12, -1));
                FillText("Label", label, fontSz, spec.Enabled ? Ink : Secondary, TextAnchor.MiddleLeft, true).text = spec.Label;
            }
        }

        public void Close()
        {
            if (!IsModal) return;
            var extra = onCloseExtra;
            onCloseExtra = null;
            extra?.Invoke();
            ClearStandaloneOverlayState();
            ResetNotebookInput();
            modal.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            SyncCueLayoutForModal(cueBacking != null && cueBacking.transform.parent == canvas);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            dismiss = null;
            OpenChanged?.Invoke();
        }

        public void Fade(float opacity, Color? tint = null)
        {
            fade.gameObject.SetActive(opacity > 0.001f);
            Color baseCol = tint ?? new Color(0.025f, 0.04f, 0.037f, 1f);
            fade.color = new Color(baseCol.r, baseCol.g, baseCol.b, opacity);
        }

        private void Update()
        {
            float now = UiNow;
            if (trailingThought != null && trailingThought.gameObject.activeSelf)
            {
                if (now >= thoughtFadeOutEnd) trailingThought.gameObject.SetActive(false);
                else trailingThought.alpha = Mathf.Clamp01(Mathf.Min(1f - (thoughtFadeInEnd - now) / .35f,
                    (thoughtFadeOutEnd - now) / .6f));
            }
            if (cueBacking != null && cueBacking.gameObject.activeSelf)
            {
                if (cueStyle == SubtitleStyle.SilentThought && cueGroup != null)
                {
                    float alpha = 1f;
                    if (now < cueFadeInEnd)
                        alpha = Mathf.Clamp01(1f - (cueFadeInEnd - now) / 0.35f);
                    else if (now > cueUntil)
                        alpha = Mathf.Clamp01(1f - (now - cueUntil) / 0.6f);
                    cueGroup.alpha = alpha;
                    if (now >= cueHideAt) cueBacking.gameObject.SetActive(false);
                }
                else if (now > cueUntil) cueBacking.gameObject.SetActive(false);
            }
            if (toastBacking != null && now > toastUntil) toastBacking.gameObject.SetActive(false);
            if (chapterBacking != null && now > chapterUntil) chapterBacking.gameObject.SetActive(false);
            TickMinimalHud();
            TickQuickHudFade();
            if (modal == null || !IsModal || ModalInputBlocked || modalOpenedFrame == Time.frameCount) return;
            HandleNavigation(Keyboard.current);
        }

        internal void HandleNavigation(Keyboard k)
        {
            if (k == null) return;
            if (NavigateReview(k)) return;
            if (HandleNotebookInput(k)) return;
            if (k.escapeKey.wasPressedThisFrame)
            {
                dismiss?.Invoke();
                return;
            }
            bool reverse = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed || k.upArrowKey.wasPressedThisFrame;
            bool move = k.tabKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame;
            bool submit = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if (notebookOpen && (move || submit) && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject is GameObject current &&
                current.TryGetComponent<Button>(out var pointed))
            {
                int index = focus.IndexOf(pointed);
                if (index >= 0) selected = index;
            }
            if (move) MoveFocus(reverse ? -1 : 1);
            if (readingScroll != null && (k.pageDownKey.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame))
                readingScroll.verticalNormalizedPosition = Mathf.Clamp01(readingScroll.verticalNormalizedPosition +
                    (k.pageUpKey.wasPressedThisFrame ? 0.28f : -0.28f));
            if (submit && selected >= 0 && selected < focus.Count)
                focus[selected].onClick.Invoke();
        }

        private void ClearModalPanel()
        {
            ResetNotebookInput();
            for (int i = panel.childCount - 1; i >= 0; i--)
            {
                var child = panel.GetChild(i);
                if (child == notebookRoot) continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private void MoveFocus(int offset)
        {
            if (focus.Count == 0) return;
            selected = (selected + offset + focus.Count) % focus.Count;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(focus[selected].gameObject);
            RevealNotebookEntry(focus[selected].transform);
        }

        private void FocusButton(Button button)
        {
            int index = focus.IndexOf(button);
            if (index >= 0) MoveFocus(index - selected);
        }

        private int Scaled(int size) => Mathf.RoundToInt(size * scale);

        private Text FillText(string label, RectTransform parent, int size, Color color, TextAnchor aligning, bool bold = false)
            => MakeText(Rect(label, parent, Vector2.zero, Vector2.one), size, color, aligning, bold);

        private Text FloatText(string label, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size,
            int fontSize, Color color, TextAnchor aligning, bool bold = false)
            => MakeText(Fixed(label, parent, anchor, offset, size), fontSize, color, aligning, bold);

        private Text MakeText(RectTransform rect, int size, Color color, TextAnchor aligning, bool bold)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = bold ? heading : standard;
            text.fontSize = Scaled(size);
            text.color = color;
            text.alignment = aligning;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Fixed(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = Rect(name, parent, anchor, anchor);
            rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 low, Vector2 high,
            Vector2 insetMin = default, Vector2 insetMax = default)
        {
            var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            child.anchorMin = low;
            child.anchorMax = high;
            child.offsetMin = insetMin;
            child.offsetMax = insetMax;
            return child;
        }

        private static Image Graphic(RectTransform rect, Color color, bool hit)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = hit;
            return image;
        }
    }
}
