using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Phase 2.5 Physical Envelope & Contained Objects Controller (Requirement E):
    /// - Direct real-life 3D manipulation of Uncle Bảy's waterproof kraft envelope (CTCC_PROP_EnvelopeInteractive):
    ///   Front address & paperclipped external note <-> Back glued seams, burgundy clasp buttons, figure-8 cotton string,
    ///   hinged trapezoidal flap, and hollow pouch holding 3 realistic folded/sculpted objects.
    /// - Pulling any paper object smoothly unfolds it in 3D Physical Inspector 2.0 (true hinged quarter-fold for Lan's 2005
    ///   letter, torn-edge half-fold for the 19/11/2005 newspaper clipping, torn notepad slip for Uncle Bảy's note, all dual-sided
    ///   with crease normal maps).
    /// - Pulling the oxidized Wing-C key opens the sculpted 3D iron key + split steel ring + hemp twine + double-sided readable
    ///   manila tag (CTCC_PROP_WingCKey) with direct tag close-up zoom.
    /// - Completely decoupled from Minh's mobile phone; preserves 100% of E10a epistemic contracts (0/4 auto-read).
    /// </summary>
    public sealed partial class HospitalGame
    {
        private DiegeticEnvelope3D envelope3D;
        private bool envelopeReturnToBag;
        private Action envelopeOnClose;
        private bool envelopeFlapKeptOpen;
        private bool envelopeReturnOnBack;
        private readonly List<ProjectedHotspot3D> projectedHotspotsBuf = new(16);

        internal bool IsDiegeticEnvelopeActive => envelope3D != null && envelope3D.IsOpen;

        private void OpenPhysicalEnvelope3D(Action onClose = null, bool returnToBackpack = false,
            bool startFlapOpen = false, bool startOnBack = false)
        {
            if (State == null || busy) return;
            if (!InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope))
            {
                ui.Caption("Chưa lấy phong bì ngoài hộp thư trụ cổng.", 3.2f);
                return;
            }
            envelopeReturnToBag = returnToBackpack;
            envelopeOnClose = onClose;
            envelopeFlapKeptOpen = startFlapOpen;
            envelopeReturnOnBack = startFlapOpen || startOnBack;

            var envTmpl = scene.InspectTemplate("ENVELOPE_3D") ?? scene.InspectTemplate("E10a");
            if (qaFolder != null || envelope3D == null || envTmpl == null)
            {
                ShowEnvelopeLargePrintAccessible();
                return;
            }

            inspector?.Close();
            backpackStage?.Close();
            scene.atmosphere?.From("paper", player.Eye.transform.position + player.Eye.transform.forward * 0.34f, 0.56f);

            envelope3D.Open(
                envTmpl,
                ActiveVolume(),
                startOpen: envelopeFlapKeptOpen,
                onSelectPart: OnEnvelopePartClicked,
                onOpenedFlap: OnEnvelopeFlapOpened,
                startOnBack: envelopeReturnOnBack,
                onStateChangedCallback: ShowEnvelopeStandaloneOverlay);

            ShowEnvelopeStandaloneOverlay();
        }

        private void OnEnvelopeFlapOpened()
        {
            envelopeFlapKeptOpen = true;
            envelopeReturnOnBack = true;
            // Real fault-injection probe hook (v36-p25-envelope-autoread): NEVER runs in production!
            if (DiegeticEnvelope3D.QaInjectEnvelopeAutoReadForTesting)
                SaveCheckpoint(() => casework.RecordE10aPartReadAsync(E10aParts.Letter, "LAN_LETTER"));
            ShowEnvelopeStandaloneOverlay();
        }

        private void ShowEnvelopeStandaloneOverlay()
        {
            if (envelope3D == null || !envelope3D.IsOpen) return;
            bool open = envelope3D.IsFlapOpen;
            bool back = envelope3D.IsFacingBack;
            bool untied = envelope3D.IsStringUntied;

            var chips = new List<ActionChoice>
            {
                new(back ? "Lật mặt trước [R]" : "Lật mặt sau [R]", () => envelope3D.FlipSide()),
                new(open ? "Gấp nắp [Space]" : (back && !untied ? "Tháo dây & mở [Space]" : "Mở nắp [Space]"), () => envelope3D.ToggleFlap()),
                new("Chữ lớn [L]", ShowEnvelopeLargePrintAccessible),
                new("Cất phong bì [Esc]", ClosePhysicalEnvelope3D)
            };

            string whisper;
            if (open)
            {
                whisper = "Bấm thư, mẩu báo hoặc chìa trong phong bì để rút ra xem · Kéo nắp xuống để gấp · Chuột phải [R] lật mặt · Esc cất";
            }
            else if (back && untied)
            {
                whisper = "Kéo nắp phong bì lên hoặc bấm để mở · Bấm nút dưới để quấn lại dây · Chuột phải [R] lật mặt · Esc cất";
            }
            else if (back)
            {
                whisper = "Bấm dây buộc ở giữa để tháo · Kéo xoay · Chuột phải [R] lật mặt trước · Space mở nhanh · Esc cất";
            }
            else
            {
                whisper = "Bấm mảnh giấy nhắn kẹp bên ngoài để rút đọc · Kéo xoay hoặc Chuột phải [R] lật mặt sau · Space mở nắp · Esc cất";
            }

            ui.ShowStandaloneOverlay(
                whisper,
                ClosePhysicalEnvelope3D,
                onClose: () => envelope3D?.Close(),
                microChips: chips.ToArray(),
                onLargePrintKey: ShowEnvelopeLargePrintAccessible);
        }

        private void OnEnvelopePartClicked(EnvelopePartKind kind)
        {
            if (State == null || busy) return;
            bool wasBack = envelope3D != null && envelope3D.IsFacingBack;
            envelopeReturnOnBack = envelopeFlapKeptOpen || wasBack;
            envelope3D?.Close();

            void ReturnToOpenEnvelope()
            {
                inspector?.Close();
                OpenPhysicalEnvelope3D(envelopeOnClose, envelopeReturnToBag,
                    startFlapOpen: envelopeFlapKeptOpen, startOnBack: envelopeReturnOnBack);
            }

            switch (kind)
            {
                case EnvelopePartKind.BayNote:
                    SaveCheckpoint(() => casework.RecordMailboxNoteViewedAsync(), () =>
                    {
                        var front = Image("Doc_BayNote") ?? Image("Doc_BayEnvelopeFront");
                        var back = Image("Doc_BayNote_Back");
                        var norm = Image("Doc_BayNote_Normal");
                        OpenPulledEnvelopeDocument(
                            "Giấy nhắn của chú Bảy",
                            front, back, norm,
                            PaperFoldStyle.HalfHorizontal,
                            PaperEdgeStyle.TornTopPad,
                            "E10A_NOTE",
                            "«Nếu chưa thấy tôi, vào quầy trực chờ. Chìa cổng phụ tôi buộc sẵn bên ngoài bì chống ẩm. — Bảy»",
                            ReturnToOpenEnvelope);
                    });
                    break;

                case EnvelopePartKind.LanLetter:
                    SaveCheckpoint(() => casework.RecordE10aPartReadAsync(E10aParts.Letter, "LAN_LETTER"), () =>
                    {
                        var front = Image("Doc_LanLetter2005") ?? Image("Doc_BayLetter");
                        var back = Image("Doc_LanLetter2005_Back");
                        var norm = Image("Doc_LanLetter2005_Normal");
                        OpenPulledEnvelopeDocument(
                            "Thư cũ của Lan (2005)",
                            front, back, norm,
                            PaperFoldStyle.QuarterFold,
                            PaperEdgeStyle.Clean,
                            "E10A_LETTER",
                            "«Anh Minh,\n\nEm cần nói với anh một chuyện ở bệnh viện.\nAnh có thể đến gặp em sau ca trực không?\nEm không muốn để chuyện này qua thêm một ngày nữa.\n\n— Lan»\n\nMặt sau (bút chì):\n«Tìm thấy kẹp sau ngăn kéo tủ lưu trữ khi dọn kho. 16/11/2012 — Bảy»",
                            ReturnToOpenEnvelope);
                    });
                    break;

                case EnvelopePartKind.Newspaper:
                    SaveCheckpoint(() => casework.RecordE10aPartReadAsync(E10aParts.PublicReportSummary, "NEWSPAPER"), () =>
                    {
                        var front = Image("Doc_Newspaper2005");
                        var back = Image("Doc_Newspaper2005_Back");
                        var norm = Image("Doc_Newspaper2005_Normal");
                        OpenPulledEnvelopeDocument(
                            "Mẩu báo địa phương (19/11/2005)",
                            front, back, norm,
                            PaperFoldStyle.HalfHorizontal,
                            PaperEdgeStyle.TornNewsprint,
                            "E10A_NEWS",
                            "Hỏa hoạn rạng sáng 18/11/2005 tại Bệnh viện từ thiện An Sinh: 13 người tử vong, trong đó có 01 nữ điều dưỡng trực ca đêm. Nguyên nhân sơ bộ được công bố là chập điện khu kỹ thuật lan sang khu lưu bệnh tạm thời thuộc diện bảo trợ nhân đạo. Cơ sở tạm đình chỉ tiếp nhận để phong tỏa, khám nghiệm hiện trường.",
                            ReturnToOpenEnvelope);
                    });
                    break;

                case EnvelopePartKind.WingCKey:
                    SaveCheckpoint(() => casework.InspectE10aLayerAsync(3, "KEYS", markSmsRead: false), () =>
                    {
                        OpenPulledWingCKey3D(ReturnToOpenEnvelope);
                    });
                    break;
            }
        }

        private void OpenPulledEnvelopeDocument(
            string title,
            Texture front,
            Texture back,
            Texture creaseNormal,
            PaperFoldStyle foldStyle,
            PaperEdgeStyle edgeStyle,
            string obsId,
            string largePrintCopy,
            Action onReturn)
        {
            scene.atmosphere?.From("paperFlip", player.Eye.transform.position + player.Eye.transform.forward * 0.34f, 0.65f);
            void ShowLarge()
            {
                inspector?.Close();
                ui.Show(title.ToUpperInvariant(), title, largePrintCopy, new[]
                {
                    new ActionChoice("Quay lại xem tờ giấy 3D", () => OpenPulledEnvelopeDocument(
                        title, front, back, creaseNormal, foldStyle, edgeStyle, obsId, largePrintCopy, onReturn)),
                    new ActionChoice("Cất lại vào phong bì", onReturn)
                }, onReturn, front, largePrint: true);
            }

            if (front != null && inspector != null && qaFolder == null)
            {
                inspector.Open(
                    null,
                    front,
                    (float)front.width / Mathf.Max(1, front.height),
                    ActiveVolume(),
                    backTexture: back,
                    observationId: obsId,
                    standaloneCenter: true,
                    animateUnfold: true,
                    foldStyle: foldStyle,
                    edgeStyle: edgeStyle,
                    frontCreaseNormal: creaseNormal,
                    backCreaseNormal: creaseNormal);

                var chips = new List<ActionChoice>();
                if (back != null)
                    chips.Add(new ActionChoice("Lật mặt sau [Space]", () => inspector?.Flip()));
                chips.Add(new ActionChoice("Chữ lớn [L]", ShowLarge));
                chips.Add(new ActionChoice("Trả vào phong bì [Esc]", onReturn));

                string hint = back != null
                    ? "Kéo xoay · Cuộn thu phóng · Chuột phải / Space lật mặt sau · L chữ lớn · Esc trả vào phong bì"
                    : "Kéo xoay · Cuộn thu phóng · L chữ lớn · Esc trả vào phong bì";
                ui.ShowStandaloneOverlay(hint, onReturn, onClose: () => inspector?.Close(),
                    microChips: chips.ToArray(), onLargePrintKey: ShowLarge);
            }
            else
            {
                ShowLarge();
            }
        }

        private void OpenPulledWingCKey3D(Action onReturn)
        {
            const string title = "Chìa sắt cũ & thẻ giấy (Khu C)";
            const string largePrintCopy =
                "Thẻ giấy buộc trên chìa sắt cũ:\n«KHU C — CỬA SAU CŨ\nĐã thay khóa (2006)\nThu hồi từ kho lưu trữ, không dùng cho cổng phụ. — Bảy»";
            var tagTex = Image("Doc_KeyCTag");
            var keyTmpl = scene.InspectTemplate("WINGC_KEY");

            scene.atmosphere?.From("keyJingle", player.Eye.transform.position + player.Eye.transform.forward * 0.34f, 0.56f);

            void ShowLarge()
            {
                inspector?.Close();
                ui.Show(title.ToUpperInvariant(), title, largePrintCopy, new[]
                {
                    new ActionChoice("Quay lại xem chìa 3D", () => OpenPulledWingCKey3D(onReturn)),
                    new ActionChoice("Cất lại vào phong bì", onReturn)
                }, onReturn, tagTex, largePrint: true);
            }

            if (keyTmpl != null && inspector != null && qaFolder == null)
            {
                bool focusedTag = false;
                void ToggleTagFocus()
                {
                    if (inspector == null || !inspector.IsInspecting) return;
                    focusedTag = !focusedTag;
                    if (focusedTag)
                    {
                        scene.atmosphere?.From("paper", player.Eye.transform.position + player.Eye.transform.forward * 0.32f, 0.42f);
                        // Zoom & center smoothly onto the hanging clipped-corner manila tag so every word reads razor-sharp!
                        inspector.FocusModelPose(yawDeg: 10f, pitchDeg: -4f, pan: new Vector2(-0.048f, -0.020f), zoomDist: 0.22f);
                    }
                    else
                    {
                        inspector.ResetView();
                    }
                }

                var hotspots = new[]
                {
                    new InspectPartHotspot("WINGC_TAG", "WingCTagCard", "Đọc cận cảnh thẻ giấy", ToggleTagFocus)
                };

                inspector.Open(
                    keyTmpl,
                    null,
                    1f,
                    ActiveVolume(),
                    observationId: "E10A_KEYC",
                    standaloneCenter: true,
                    modelHotspots: hotspots,
                    initialModelEuler: new Vector3(-4f, -8f, 0f));

                var chips = new[]
                {
                    new ActionChoice("Cận cảnh thẻ giấy", ToggleTagFocus),
                    new ActionChoice("Đặt lại góc [0]", () => { focusedTag = false; inspector?.ResetView(); }),
                    new ActionChoice("Chữ lớn [L]", ShowLarge),
                    new ActionChoice("Trả vào phong bì [Esc]", onReturn)
                };
                ui.ShowStandaloneOverlay(
                    "Kéo xoay chìa khóa 360° · Bấm vào thẻ giấy để đọc cận cảnh · Cuộn thu phóng · L chữ lớn · Esc trả vào phong bì",
                    onReturn,
                    onClose: () => inspector?.Close(),
                    microChips: chips,
                    onLargePrintKey: ShowLarge);
            }
            else if (tagTex != null)
            {
                OpenPulledEnvelopeDocument(title, tagTex, Image("Doc_KeyCTag_Back"), Image("Doc_KeyCTag_Normal"),
                    PaperFoldStyle.None, PaperEdgeStyle.Clean, "E10A_KEYC", largePrintCopy, onReturn);
            }
            else
            {
                ShowLarge();
            }
        }

        private void ShowEnvelopeLargePrintAccessible()
        {
            envelope3D?.Close();
            inspector?.Close();
            var choices = new List<ActionChoice>
            {
                new("Đọc giấy nhắn ngoài bì", () => OnEnvelopePartClicked(EnvelopePartKind.BayNote)),
                new("Mở đọc thư cũ của Lan (2005)", () => OnEnvelopePartClicked(EnvelopePartKind.LanLetter)),
                new("Đọc mẩu báo ngày 19/11/2005", () => OnEnvelopePartClicked(EnvelopePartKind.Newspaper)),
                new("Xem thẻ chìa khóa cũ", () => OnEnvelopePartClicked(EnvelopePartKind.WingCKey)),
            };
            if (qaFolder == null && envelope3D != null)
                choices.Add(new ActionChoice("Quay lại phong bì 3D", () => OpenPhysicalEnvelope3D(
                    envelopeOnClose, envelopeReturnToBag, envelopeFlapKeptOpen, envelopeReturnOnBack)));
            choices.Add(new ActionChoice("Cất phong bì", ClosePhysicalEnvelope3D));

            ui.Show("PHONG BÌ CHỐNG ẨM", "Phong bì chú Bảy gửi lại",
                "Bên ngoài kẹp mảnh giấy nhắn viết tay bằng ghim sắt. Lật mặt sau tháo dây buộc và mở nắp phong bì có lá thư cũ của Lan, mẩu báo ngày 19/11/2005 và chiếc chìa sắt cũ buộc thẻ giấy.",
                choices.ToArray(), ClosePhysicalEnvelope3D, Image("Doc_BayEnvelopeFront"), largePrint: true);
        }

        private void ClosePhysicalEnvelope3D()
        {
            envelope3D?.Close();
            inspector?.Close();
            var cb = envelopeOnClose;
            bool backToBag = envelopeReturnToBag;
            envelopeOnClose = null;
            envelopeReturnToBag = false;
            if (cb != null) cb();
            else if (backToBag) OpenBackpack(BackpackCompartment.Papers);
            else CloseModal();
        }

        private void TickDiegeticEnvelope3D()
        {
            if (envelope3D == null || !envelope3D.IsOpen || !ui.IsStandaloneOverlay) return;
            envelope3D.ProjectHotspots(projectedHotspotsBuf, kind => kind switch
            {
                EnvelopePartKind.BayNote => State != null && State.Happened(E10aParts.MailboxNoteViewed),
                EnvelopePartKind.LanLetter => State != null && State.Happened(E10aParts.Letter),
                EnvelopePartKind.Newspaper => State != null && State.Happened(E10aParts.PublicReportSummary),
                _ => false
            });
            // Hover-only diegetic tooltips: zero idle floating white circles cluttering the 3D kraft envelope!
            ui.Update3DHotspotMarkers(projectedHotspotsBuf, showIdleMarkers: false);
        }
    }
}
