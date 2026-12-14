using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CTCC
{
    public sealed partial class HospitalUI
    {
        private Text routeDetail, routeKey;
        private RectTransform routeBacking;
        private bool routeActive;
        private float routeReadTime;
        private int routeFrame;
        internal bool RouteObscured => IsModal || cinematicOverlayActive || !hud.gameObject.activeInHierarchy ||
            chapterBacking.gameObject.activeSelf || fade.gameObject.activeSelf;
        internal string RouteDetail => routeDetail != null && routeActive ? routeDetail.text : "";

        internal void PrepareRouteReminder()
        {
            routeActive = true;
            routeReadTime = 0f;
            if (objectiveGroup != null) objectiveGroup.alpha = 0f;
        }

        internal void ShowRouteReminder(string detail, bool requested)
        {
            if (objectiveGroup == null) return;
            if (routeBacking == null)
            {
                routeBacking = (RectTransform)objectiveGroup.transform;
                routeDetail = FloatText("Next action", routeBacking, new Vector2(0, 1), Vector2.zero,
                    new Vector2(580, 88), 19, Ink, TextAnchor.UpperLeft);
                routeKey = FloatText("Recall goal", routeBacking, new Vector2(1, 1), Vector2.zero,
                    new Vector2(185, 36), 16, Accent, TextAnchor.MiddleRight, true);
            }
            routeActive = true;
            routeKey.gameObject.SetActive(true);
            routeKey.fontSize = Scaled(16);
            routeKey.text = "[G]  Nhắc việc";
            routeKey.rectTransform.anchoredPosition = new Vector2(-205, 0f - Scaled(24));
            routeDetail.gameObject.SetActive(detail.Length > 0);
            routeDetail.fontSize = Scaled(19);
            routeDetail.text = detail;
            routeDetail.lineSpacing = 1.06f;
            float width = Mathf.Min(756, 636 * Mathf.Max(1, scale));
            float textWidth = width - 44;
            void Fit(Text label, float top, float height, float available)
            {
                var rect = label.rectTransform;
                rect.sizeDelta = new Vector2(available, height);
                rect.anchoredPosition = new Vector2(22, -top - height / 2f);
            }
            place.fontSize = Scaled(16);
            place.alignment = TextAnchor.MiddleLeft;
            Fit(place, Scaled(6), Scaled(36), textWidth - 155);
            Fit(task, Scaled(41), Scaled(34), textWidth);
            float titleHeight = Mathf.Max(Scaled(34), task.preferredHeight + 4);
            Fit(task, Scaled(41), titleHeight, textWidth);
            float y = Scaled(43) + titleHeight;
            Fit(routeDetail, y, 88, textWidth);
            float depth = detail.Length > 0 ? Mathf.Ceil(routeDetail.preferredHeight) + 5 : 0;
            Fit(routeDetail, y, depth, textWidth);
            float height = y + depth + 15;
            routeBacking.sizeDelta = new Vector2(width, height);
            routeBacking.anchoredPosition = new Vector2(40, -23 - height / 2);
            routeBacking.GetComponent<Image>().color = new Color(.026f, .047f, .042f, .91f);
            routeReadTime = (requested ? 11f : 8f) * EffectiveThoughtDurationScale;
            routeFrame = Time.frameCount;
        }

        internal void EndRouteReminder()
        {
            routeActive = false;
            if (routeBacking == null) return;
            routeKey.gameObject.SetActive(false);
            routeDetail.gameObject.SetActive(false);
            routeBacking.sizeDelta = new Vector2(620, 114);
            routeBacking.anchoredPosition = new Vector2(40, -80);
            routeBacking.GetComponent<Image>().color = new Color(.035f, .052f, .048f, .52f);
            place.fontSize = Scaled(19);
            place.alignment = TextAnchor.UpperLeft;
            place.rectTransform.sizeDelta = new Vector2(590, 38);
            place.rectTransform.anchoredPosition = new Vector2(16, -25);
            task.rectTransform.sizeDelta = new Vector2(590, 68);
            task.rectTransform.anchoredPosition = new Vector2(16, -75);
            objectivePulseUntil = UiNow + 4.5f;
        }

        private float RoutePulse()
        {
            if (RouteObscured || !Application.isFocused) return 0f;
            if (routeFrame != Time.frameCount) routeReadTime -= Mathf.Min(UiDt, .1f);
            return routeReadTime > 0 ? 1 : 0;
        }

        // Use only the real ledger sightline. It can be just outside the camera frustum
        // as the player crosses the lobby, with the EXIT sign straight ahead.
        private RectTransform ledgerTag, ledgerStem;
        private Text ledgerName;
        private int ledgerFrame = -1;
        internal bool CanPointToLedger => routeActive && routeReadTime > 0 && !RouteObscured &&
            routeDetail != null && routeDetail.gameObject.activeSelf;
        internal string LedgerDirection => ledgerTag != null && ledgerTag.gameObject.activeInHierarchy ? ledgerName.text : "";

        internal void PointToLedger(Camera eye, SceneTarget ledger)
        {
            if (ledger == null || !ledger.isActiveAndEnabled || !ledger.VisibleFrom(eye.transform.position, ledger.Contact)) return;
            if (ledgerTag == null)
            {
                ledgerTag = Fixed("Sổ trực", hud, Vector2.zero, Vector2.zero, Vector2.zero);
                ledgerTag.pivot = new Vector2(.5f, .5f);
                Graphic(ledgerTag, new Color(.025f, .05f, .041f, .935f), false);
                ledgerName = FillText("Quầy", ledgerTag, 18, Ink, TextAnchor.MiddleCenter, true);
                ledgerStem = Fixed("Điểm chạm", ledgerTag, new Vector2(.5f, 0), Vector2.zero, new Vector2(2, 41));
                ledgerStem.pivot = new Vector2(.5f, 1);
                Graphic(ledgerStem, Accent, false);
            }
            var p = eye.WorldToViewportPoint(ledger.Contact);
            float w = hud.rect.width, h = hud.rect.height;
            float edge = Scaled(115);
            bool onScreen = p.z > 0 && p.x * w > edge && p.x * w < w - edge && p.y > .075f && p.y < .8f;
            var delta = eye.transform.InverseTransformPoint(ledger.Contact);
            bool left = delta.x < 0;
            bool vertical = Mathf.Abs(delta.x) < Mathf.Abs(delta.y) && p.z > 0 && (p.y < .075f || p.y >= .8f);
            bool behind = p.z <= 0 && Mathf.Abs(delta.x) < -p.z * .42f;
            ledgerName.fontSize = Scaled(18);
            ledgerName.text = onScreen ? "Sổ trực" : behind ? "Sổ trực phía sau" :
                vertical ? (delta.y > 0 ? "Sổ trực phía trên" : "Sổ trực phía dưới") :
                left ? "Sổ trực bên trái" : "Sổ trực bên phải";
            ledgerTag.sizeDelta = new Vector2(Scaled(onScreen ? 114 : 194), Scaled(40));
            ledgerTag.anchoredPosition = onScreen
                ? new Vector2(p.x * w, p.y * h + 60 + ledgerTag.sizeDelta.y * .5f)
                : vertical || behind ? new Vector2(.5f * w, h * (vertical && delta.y > 0 ? .76f : .24f))
                : new Vector2(left ? edge : w - edge, h * .40f);
            ledgerStem.gameObject.SetActive(onScreen);
            ledgerTag.gameObject.SetActive(true);
            ledgerFrame = Time.frameCount;
        }

        private void LateUpdate()
        {
            if (ledgerTag != null && ledgerTag.gameObject.activeSelf && (ledgerFrame != Time.frameCount || !CanPointToLedger))
                ledgerTag.gameObject.SetActive(false);
        }

        // Fragments are cut from the original front textures. No new document is created.
        internal readonly struct Strip
        {
            internal readonly Texture Paper;
            internal readonly string Label, Reading;
            internal readonly Rect Uv;
            internal Strip(Texture paper, string label, string reading, float top, float height,
                float x = .072f, float width = .875f)
            {
                Paper = paper; Label = label; Reading = reading;
                Uv = new Rect(x, 1f - top - height, width, height);
            }
        }

        private RectTransform reviewRoot;
        private Text reviewTitle, reviewEyebrow, reviewReply, reviewPosition;
        private readonly RawImage[] fragments = new RawImage[2];
        private readonly Text[] fragmentHeads = new Text[2], fragmentReads = new Text[2];
        private Action<int> shiftReview;
        private Action checkReview, changePaper;
        internal bool Reviewing => reviewRoot != null && reviewRoot.gameObject.activeInHierarchy;
        internal string ReviewReply => Reviewing ? reviewReply.text : "";
        internal bool ReviewHasImages => Reviewing && fragments[0].texture != null && fragments[1].texture != null;

        internal void OpenReview(Action<int> shift, Action check, Action nextPaper, Action close,
            string confirm, bool memory)
        {
            void ClearReview()
            {
                shiftReview = null;
                checkReview = changePaper = null;
                if (reviewRoot != null)
                {
                    reviewRoot.gameObject.SetActive(false);
                    Destroy(reviewRoot.gameObject);
                    reviewRoot = null;
                }
            }
            ShowStandaloneOverlay((shift != null ? "Trái / phải hoặc cuộn để xem   ·   " : "") + "Space " + confirm.ToLowerInvariant() +
                (nextPaper != null ? "   ·   Tab đổi tờ" : "") + "   ·   Esc đặt xuống",
                close, onClose: ClearReview, backdropAlpha: .46f);
            shiftReview = shift; checkReview = check; changePaper = nextPaper;
            var root = reviewRoot = Fixed("Đối chiếu tại chỗ", standaloneRoot, new Vector2(.5f, .5f),
                new Vector2(0, 20), new Vector2(1290, 754));
            root.pivot = new Vector2(.5f, .5f);
            root.localScale = Vector3.one * Mathf.Min(1, (canvas.rect.width - 58f) / 1290f, (canvas.rect.height - 156f) / 754f);
            Graphic(root, new Color(.024f, .045f, .040f, .961f), true);
            var gold = new Color(.92f, .79f, .55f);
            var corner = new Vector2(0,1);
            void Rule(float x, float y, float w, float h, Color color) =>
                Graphic(Fixed("Rule", root, corner, new Vector2(x, -y), new Vector2(w, h)), color, false);
            Text Label(string id, int x, int y, int w, int h, int size, Color color, bool bold = false,
                TextAnchor align = TextAnchor.MiddleLeft) =>
                FloatText(id, root, corner, new Vector2(x, -y), new Vector2(w, h), size, color, align, bold);
            Rule(0, 2, 1290, 4, memory ? Secondary : gold);
            reviewEyebrow = Label("Room", 47, 44, 980, 42, 18, memory ? Secondary : gold, true);
            reviewTitle = Label("Question", 47, 102, 1200, 78, 29, Ink, true);
            Rule(47, 147, 1196, 1, Frame);
            for (int i = 0; i < 2; i++)
            {
                int x = 47 + i * 610;
                fragmentHeads[i] = Label("From", x, 186, 584, 52, 19, Accent, true);
                Rule(x, 312, 584, 182, new Color(.095f, .12f, .103f));
                var fragment = Fixed("Front", root, corner, new Vector2(x + 292, -312), new Vector2(584, 182));
                fragment.pivot = new Vector2(.5f,.5f);
                fragments[i] = fragment.gameObject.AddComponent<RawImage>();
                fragments[i].raycastTarget = false;
                if (memory) fragments[i].color = new Color(.78f,.88f,.85f,.86f);
                fragmentReads[i] = Label("Reading", x, 461, 584, 108, 20, Ink);
            }
            Rule(47, 520, 1196, 1, Frame);
            reviewReply = Label("Response", 47, 585, 1196, 122, 21, gold);
            reviewPosition = Label("Position", 1033, 44, 206, 42, 18, Secondary, false, TextAnchor.MiddleRight);
            void ButtonAt(int x, int width, string label, Action click, bool primary = false)
            {
                var row = Fixed("Choice", root, corner, new Vector2(x, -689), new Vector2(width, 66));
                var bg = Graphic(row, primary ? new Color(.22f, .32f, .235f) : new Color(.086f,.139f,.125f), true);
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => { if (!ModalInputBlocked && Reviewing) click(); });
                FillText("Label", row, 19, Ink, TextAnchor.MiddleCenter, true).text = label;
            }
            if (shift != null)
            {
                ButtonAt(47, 160, "Trước", () => shift(-1));
                ButtonAt(219, 160, "Sau", () => shift(1));
            }
            if (nextPaper != null) ButtonAt(391, 194, "Đổi tờ", nextPaper);
            ButtonAt(675, 378, confirm, check, true);
            ButtonAt(1065, 176, "Đặt xuống", close);
        }

        internal void DrawReview(string eyebrow, string question, int index, int count, Strip a, Strip b, string reply)
        {
            if (!Reviewing) return;
            reviewEyebrow.text = eyebrow;
            reviewTitle.text = question;
            reviewPosition.text = $"{index + 1:00}   /   {count:00}";
            reviewReply.text = reply;
            void Put(int i, Strip strip)
            {
                var pic = fragments[i];
                pic.texture = strip.Paper;
                pic.enabled = pic.texture != null;
                pic.uvRect = strip.Uv;
                if (pic.enabled)
                {
                    float aspect = (strip.Uv.width * pic.texture.width) / (strip.Uv.height * pic.texture.height);
                    pic.rectTransform.sizeDelta = new Vector2(Mathf.Min(584, 182 * aspect), Mathf.Min(182, 584 / aspect));
                }
                fragmentHeads[i].text = strip.Label;
                fragmentReads[i].text = strip.Reading;
            }
            Put(0,a); Put(1,b);
        }

        private bool NavigateReview(Keyboard k)
        {
            if (!Reviewing) return false;
            float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (k.escapeKey.wasPressedThisFrame) dismiss?.Invoke();
            else if (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                checkReview?.Invoke();
            else if (k.tabKey.wasPressedThisFrame) changePaper?.Invoke();
            else if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame || wheel > 0)
                shiftReview?.Invoke(-1);
            else if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame || wheel < 0)
                shiftReview?.Invoke(1);
            return true;
        }
    }
}
