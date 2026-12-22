using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// CH08, 4 Endings (END01-END04) & Exclusive END04 Post-Credit Runtime Flow
    /// (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01):
    /// - B01 LOC12 quiet 12-bed walk (zero chase, zero jumpscare; C01-C11 verified names or "Chưa xác định", C12 always anonymous).
    /// - B02 Bay's sealed bag beside Bed 12 (PT06 + auto-collect PROP-XK12 into physical R manifest; optional 3D inspect).
    /// - B03 Final Lan dialogue at AN08 -> commits durable CH08-CP02 replay checkpoint BEFORE terminal choice.
    /// - B04-B05 AN08 2-step Preview & Confirm (0 vs 13 = 12 fire + 1 N-04 substitute, C12 outside 13; 6 Khu B separate;
    ///   no Good/Bad labels; cancellable; strict Export Manifest excluding E08/B/M and showing Bay's independent outside copy).
    /// - B06-B07 Terminal presentations for END01-END04 + Credits + Replay from CH08-CP02 without locking save.
    /// - B08 Exclusive END04 Post-Credit (Cơ sở 02 / POST-D01..09) with 3 scenes, full Mute/ReducedMotion captions & Skip parity.
    /// </summary>
    public sealed partial class HospitalGame
    {
        private Coroutine finaleRoutine;
        private GameObject postCreditBlack;
        private int finaleSession;
        private bool postCreditCommitting;

        private enum FinaleLineResult { Completed, Rejected, Interrupted, Unavailable }

        private void Ch08EnterOrWalk()
        {
            if (State.chapter == "CH07" && GateService.G07(State))
            {
                SaveCheckpoint(() => ChapterEight.EnterChapterEightAsync(transaction, player.Feet), Ch08WardWalkB01);
                return;
            }
            if (State.chapter == "CH08")
            {
                Ch08WardWalkB01();
                return;
            }
            ui.Caption("Khu C (LOC12) chỉ mở sau khi hoàn tất đối chất Chương 07 (G07).", 4.5f, true);
        }

        private void Ch08WardWalkB01()
        {
            if (State.chapter == "CH07" && GateService.G07(State))
            {
                Ch08EnterOrWalk();
                return;
            }
            if (State.chapter != "CH08") return;

            SaveCheckpoint(() => ChapterEight.RecordWardWalkAsync(transaction), () =>
            {
                var sb = new StringBuilder();
                sb.AppendLine("Giường 01 · An: «" + Line("CH08-D01") + "»");
                sb.AppendLine();
                sb.AppendLine($"Danh sách 12 giường (đã xác minh danh tính: {ChapterEight.CountVerifiedWingCPatients(State)}/11 bệnh nhân tử vong · C12 luôn khuyết danh):");
                for (int i = 1; i <= 12; i++)
                {
                    string code = $"C{i:00}";
                    sb.AppendLine("• " + ChapterEight.DisplayBedLabel(State, code));
                }
                sb.AppendLine();
                sb.AppendLine("Cạnh Giường 12 ở cuối khoang Đông là chiếc hộp cá nhân trống hằn vết gỉ hình chìa khóa nhà — và chiếc túi niêm phong của ông Bảy.");

                ui.Show("DÃY 12 GIƯỜNG KHU C", "Những người ở lại sau cánh cửa khóa ngoài",
                    sb.ToString().TrimEnd(),
                    new[]
                    {
                        new ActionChoice("Mở túi niêm phong của ông Bảy", Ch08BayBagPt06),
                        new ActionChoice("Tiếp tục tự đi dọc khoang giường", CloseModal)
                    }, CloseModal);
            });
        }

        private void Ch08BayBagPt06()
        {
            if (State.chapter == "CH07" && GateService.G07(State))
            {
                SaveCheckpoint(() => ChapterEight.EnterChapterEightAsync(transaction, player.Feet), Ch08BayBagPt06);
                return;
            }
            if (State.chapter != "CH08") return;

            SaveCheckpoint(() => ChapterEight.DiscoverBayBagPt06Async(transaction, inspectedIn3D: false), () =>
            {
                PresentLine("CH08-D02");
                ui.Show("TÚI NIÊM PHONG ÔNG BẢY · PT06 (B02)", "Bàn làm việc dở AN08 — Liên bàn giao 02:50 (PROP-XK12) đã gộp hồ sơ R",
                    "Mối nối chứng minh trực tiếp: Mã N-04 trên PROP-XK12 ↔ Nhãn N-04 mục #12 trên E04 (kèm E09 xác nhận chuyến xe; vị trí giường 12 chỉ cho ngữ cảnh):\n\n" +
                    "• Mốc bàn giao 02:50 trên PROP-XK12 (xe rời 02:56 trên E09, trước báo cháy 02:58): đối tượng C12 (chưa rõ tên) được bàn giao CÒN SỐNG theo mã S-12.\n" +
                    "• Cùng mốc xuất ngăn 02:50: tử thi nam vô danh nhập lưu lạnh ngày 14/11/2005 (ngăn N-04) trùng trực tiếp với nhãn N-04 đính kèm mục #12 trên biên bản E04.\n\n" +
                    "★ ĐỐI CHIẾU TOÁN HỌC CUỐI CÙNG:\n" +
                    "  – 13 thi thể thu hồi = 12 người chết cháy (C01–C11 + điều dưỡng Lan) + 01 thi thể vô danh tử vong trước cháy (N-04).\n" +
                    "  – Mã C12 KHÔNG nằm trong 13 người chết và vẫn không có danh tính.\n" +
                    "  – 06 bệnh nhân Khu B đã sơ tán an toàn qua cầu thang S1 là nhóm hoàn toàn tách biệt.",
                    new[]
                    {
                        new ActionChoice("Soi 3D tờ liên giao nhận 02:50 (PROP-XK12 · Tùy chọn)", Ch08InspectXk12Optional3D),
                        new ActionChoice("★ Đến nói chuyện lần cuối với Lan cạnh bàn AN08 (B03)", Ch08LanFinalDialogue),
                        new ActionChoice("Đóng để tự đi tới bàn AN08", CloseModal)
                    }, CloseModal);
            });
        }

        private void Ch08InspectXk12Optional3D()
        {
            SaveCheckpoint(() => ChapterEight.DiscoverBayBagPt06Async(transaction, inspectedIn3D: true), () =>
            {
                var tex = Image("Doc_Ch08_XK12_TransferSlip");
                inspector.Open(null, tex, 1024f / 1448f, ActiveVolume(),
                    observationId: EvidenceRegistry.TransferSlipXk12, standaloneCenter: false);
                ui.ShowInspectSidebar("PROP-XK12 · LIÊN GIAO NHẬN 02:50", "Chứng cứ vật lý lớp R (bàn làm việc dở AN08)",
                    "• Phần I: Bàn giao C12 (chưa xác định tên) → S-12 trong tình trạng còn sống lúc 02:50 (xe rời 02:56 trên E09).\n" +
                    "• Phần II: Xuất ngăn lạnh N-04 (nhập lưu 14/11/2005) — nối trực tiếp mã N-04 với nhãn N-04 mục #12 trên biên bản tiếp nhận E04.\n" +
                    "• Chưa có bản sao mới của liên này được chuyển ra ngoài — chỉ có trong túi đặt dở trên bàn AN08.",
                    new[]
                    {
                        new ActionChoice("Đóng & nói chuyện với Lan tại AN08", () => { inspector.Close(); Ch08LanFinalDialogue(); }),
                        new ActionChoice("Đóng", () => { inspector.Close(); CloseModal(); })
                    }, () => { inspector.Close(); CloseModal(); });
            });
        }

        private void Ch08LanFinalDialogue()
        {
            if (State.chapter == "CH07" && GateService.G07(State))
            {
                SaveCheckpoint(() => ChapterEight.EnterChapterEightAsync(transaction, player.Feet), Ch08LanFinalDialogue);
                return;
            }
            if (State.chapter != "CH08") return;

            voice?.SetLanMotif(true, 0.16f);
            PresentLine("CH08-D03");

            SaveCheckpoint(() => ChapterEight.CompleteLanDialogueAsync(transaction, player.Feet), () =>
            {
                ui.Toast("Đã lưu tại bàn bàn giao", "Bạn có thể quay lại để thử một lựa chọn khác.", 5.0f);
                ui.Show("LỜI CUỐI CỦA LAN", "Bàn bàn giao khu C",
                    FinaleTranscript("CH08-D13", "CH08-D14", "CH08-D15", "CH08-D03", "CH08-D16"),
                    new[]
                    {
                        new ActionChoice("★ Bước tới Bàn Bàn Giao Cuối AN08", Ch08An08FinalDesk),
                        new ActionChoice("Đứng lặng thêm một lúc", () => { voice?.SetLanMotif(false); CloseModal(); })
                    }, () => { voice?.SetLanMotif(false); CloseModal(); });
            });
        }

        private void Ch08An08FinalDesk()
        {
            if (State.chapter == "CH07" && GateService.G07(State))
            {
                SaveCheckpoint(() => ChapterEight.EnterChapterEightAsync(transaction, player.Feet), Ch08An08FinalDesk);
                return;
            }
            if (State.chapter != "CH08") return;

            if (!State.Happened(ChapterEight.EvLanDialogueDone))
            {
                // Enforce AN08 fallback: offer Lan dialogue first or auto-sync CP02 & PROP-XK12 directly.
                SaveCheckpoint(() => ChapterEight.CompleteLanDialogueAsync(transaction, player.Feet), Ch08An08FinalDesk);
                return;
            }

            if (GateService.G08(State))
            {
                var committed = ChapterEight.CurrentEnding(State);
                ui.Show("BÀN BÀN GIAO AN08 · ĐÃ CHỐT KẾT CỤC", ChapterEight.EndingTitle(committed),
                    "Hồ sơ ca trực đã được chốt. Bạn có thể xem lại kết cục vừa chọn, bước qua cổng ngoài An Sinh (G08), hoặc quay lại mốc CH08-CP02 để thử lựa chọn khác.",
                    new[]
                    {
                        new ActionChoice("Xem lại phần kết " + ChapterEight.EndingTitle(committed), () => PresentCh08Ending(committed)),
                        new ActionChoice("Chơi lại từ bàn AN08 (CH08-CP02 — giữ nguyên toàn bộ chứng cứ)", Ch08ReplayFromCheckpoint),
                        new ActionChoice("Đóng", CloseModal)
                    }, CloseModal);
                return;
            }

            voice?.SetLanMotif(false);
            ui.Show("BÀN BÀN GIAO CUỐI · AN08 (B04)", "Bước 1/2 — Xác nhận con số trên hồ sơ cuối cùng",
                "Trên bàn là toàn bộ tập chứng cứ vật lý lớp R đã thu thập trong đêm 17/11/2012 (bao gồm mặt sau E01-B AS-05B và liên giao nhận PROP-XK12).\n\n" +
                "Trước hết, Minh chọn ghi con số nạn nhân nào lên bản tổng hợp cuối cùng?\n" +
                "• Con số 0: Giữ nguyên báo cáo sơ tán năm 2005.\n" +
                "• Con số 13: 12 nạn nhân chết cháy (C01–C11 + Lan) + 01 thi thể thế thân ngăn lạnh N-04 (mã C12 sống chuyển đi lúc 02:50 ngoài tổng; 06 bệnh nhân Khu B sơ tán riêng).\n\n" +
                "(Mọi lựa chọn đều có màn hình Xem Trước Danh Mục Xuất và cho phép quay lại trước khi chốt cuối.)",
                new[]
                {
                    new ActionChoice("Ghi con số 0 (giữ nguyên phiếu báo cáo năm 2005)", () => Ch08PreviewManifest(EndingId.END01, 0)),
                    new ActionChoice("Ghi con số 13 (12 cháy + 1 thế thân N-04; C12 ngoài tổng) → Chọn cách xử lý hồ sơ", Ch08SelectPost13Handling),
                    new ActionChoice("Rời khỏi bàn AN08", CloseModal)
                }, CloseModal);
        }

        private void Ch08SelectPost13Handling()
        {
            ui.Show("BÀN BÀN GIAO CUỐI · AN08 (B04)", "Bước 1B — Chọn cách xử lý tập hồ sơ vật lý (13 nạn nhân)",
                "Con số đã chọn: 13 thi thể thu hồi (12 người chết cháy + 1 thi thể thế thân N-04; C12 sống chuyển S-12 nằm ngoài tổng; 6 bệnh nhân Khu B riêng).\n\n" +
                "Minh quyết định xử lý gói chứng cứ vật lý lớp R như thế nào?",
                new[]
                {
                    new ActionChoice("Giữ riêng gói hồ sơ vật lý cho bản thân (không nộp ra ngoài)", () => Ch08PreviewManifest(EndingId.END02, 13)),
                    new ActionChoice("Nộp trọn gói chứng cứ vật lý — KHÔNG ký bản tự khai cá nhân", () => Ch08PreviewManifest(EndingId.END03, 13)),
                    new ActionChoice("Nộp trọn gói chứng cứ vật lý + KÝ bản tự khai đầy đủ", () => Ch08PreviewManifest(EndingId.END04, 13)),
                    new ActionChoice("Quay lại chọn lại con số", Ch08An08FinalDesk)
                }, Ch08An08FinalDesk);
        }

        private void Ch08PreviewManifest(EndingId ending, int victimCount)
        {
            var manifest = ChapterEight.BuildExportManifest(State, ending, victimCount);
            var sb = new StringBuilder();
            sb.AppendLine($"Phương án đang xem trước: {ChapterEight.EndingTitle(ending)}");
            sb.AppendLine($"Con số nạn nhân ghi nhận: {victimCount}");
            sb.AppendLine($"Danh tính bệnh nhân Khu C đã xác minh: {manifest.VerifiedPatientIdentities}/11 (C12: Chưa xác định — ngoài tổng 13)");
            sb.AppendLine();

            if (manifest.PlayerSubmittedPhysicalItems.Count > 0)
            {
                sb.AppendLine($"I. TẬP HỒ SƠ VẬT LÝ LỚP R SẼ NỘP ({manifest.PlayerSubmittedPhysicalItems.Count} mục):");
                for (int i = 0; i < manifest.PlayerSubmittedPhysicalItems.Count; i++)
                    sb.AppendLine("  ✓ " + manifest.PlayerSubmittedPhysicalItems[i]);
            }
            else
            {
                sb.AppendLine("I. TẬP HỒ SƠ DO MINH NỘP: Không nộp gói chứng cứ vật lý ra ngoài.");
            }
            sb.AppendLine();
            sb.AppendLine("II. PHẦN BỊ LOẠI TRỪ KHỎI DANH MỤC XUẤT:");
            for (int i = 0; i < manifest.ExcludedNonExportableTraces.Count; i++)
                sb.AppendLine("  ✕ " + manifest.ExcludedNonExportableTraces[i]);
            sb.AppendLine();
            sb.AppendLine("III. BỘ BẢN SAO ĐỘC LẬP CỦA ÔNG BẢY (tự gửi ngoài ở cả 4 kết cục):");
            for (int i = 0; i < manifest.BayIndependentOutsideItems.Count; i++)
                sb.AppendLine("  • " + manifest.BayIndependentOutsideItems[i]);

            ui.Show("XEM TRƯỚC DANH MỤC HỒ SƠ · BƯỚC 2/2 (AN08)", "Kiểm tra kỹ trước khi chốt — có thể quay lại thay đổi",
                sb.ToString().TrimEnd(),
                new[]
                {
                    new ActionChoice("★ XÁC NHẬN CHỐT HỒ SƠ & KHÉP CA TRỰC", () =>
                    {
                        SaveCheckpoint(() => ChapterEight.CommitEndingAsync(transaction, player.Feet, ending, victimCount), () =>
                        {
                            PresentCh08Ending(ending);
                        });
                    }),
                    new ActionChoice("Quay lại đổi lựa chọn", ending == EndingId.END01 ? (Action)Ch08An08FinalDesk : Ch08SelectPost13Handling)
                }, Ch08An08FinalDesk);
        }

        private void PresentCh08Ending(EndingId ending)
        {
            int verifiedNames = ChapterEight.CountVerifiedWingCPatients(State);
            string bayCoda = "CH08-D08 (Coda ông Bảy): Sáng 18/11/2012, trước khi máy ủi vào sân An Sinh, ông Bảy chuyển bộ bản sao 2005–2006 cùng bản danh mục gốc E10b bên ngoài tới cơ quan tiếp nhận (chưa có bản sao mới của E01-B, PROP-XK12 hay ghi chú bổ sung 17/11 tại LOC08).";

            if (ending == EndingId.END01)
            {
                // Single controlled Layer-B reception loop -> R handover coda -> Credits (NEVER infinite loop!)
                PresentLine("CH08-D07");
                ui.Show("END01 · CA TRỰC BẤT TẬN", "Một vòng khép lại ở quầy tiếp nhận → Thực tại lớp R",
                    "• (CH08-D07 · Nhịp lặp đơn lớp B): Đèn huỳnh quang quầy lễ tân bật sáng tinh tươm. Con số 0 lại đứng yên trên tờ giấy bàn giao như thể bảy năm chưa từng trôi qua.\n\n" +
                    "• (CH08-D17 · Thực tại lớp R): Bình minh xám loang ngoài sân An Sinh. Minh bước ra ngoài với tờ phiếu số 0 gấp trong túi áo — còn sau lưng, còi xe công trường tháo dỡ đã bắt đầu hú.\n\n" +
                    "• " + bayCoda + "\n\n" +
                    "(Cảnh sau credit Cơ sở 02 KHÔNG phát ở kết cục này.)",
                    new[]
                    {
                        new ActionChoice("Xem danh đề & Tùy chọn chơi lại từ AN08 (CH08-CP02)", () => ShowCh08Credits(ending))
                    }, () => ShowCh08Credits(ending));
                return;
            }

            if (ending == EndingId.END02)
            {
                PresentLine("CH08-D18");
                ui.Show("END02 · NHỮNG NGƯỜI KHÔNG ĐƯỢC NHỚ ĐẾN", "Giữ riêng gói hồ sơ vật lý — Không nộp ra ngoài",
                    "• (CH08-D18): Minh cất toàn bộ xấp giấy gốc cùng phụ lục E01-B và liên 02:50 vào cặp da rồi bước qua cổng sắt An Sinh (G08).\n" +
                    "• (CH08-D19): Tại phòng khám tư năm 2013, một vị khách mới bước vào khám; tay áo vén lên để lộ miếng băng y tế trắng chỉ in gọn mã «AS-06».\n\n" +
                    "• " + bayCoda + "\n\n" +
                    "(Cảnh sau credit Cơ sở 02 KHÔNG phát ở kết cục này.)",
                    new[]
                    {
                        new ActionChoice("Xem danh đề & Tùy chọn chơi lại từ AN08 (CH08-CP02)", () => ShowCh08Credits(ending))
                    }, () => ShowCh08Credits(ending));
                return;
            }

            if (ending == EndingId.END03)
            {
                PresentLine("CH08-D20");
                ui.Show("END03 · BẢN TƯỜNG TRÌNH KHUYẾT", "Nộp đủ hồ sơ vật lý (kèm E01-B & PROP-XK12) — Không ký tự khai",
                    "• (CH08-D20): Gói chứng cứ vật lý đầy đủ đã mở lại cuộc điều tra về vụ cháy An Sinh và thi thể thế thân N-04.\n" +
                    $"• (CH08-D21 · Bia tưởng niệm): Tấm bia nhỏ dựng cạnh khu đất cũ khắc tên điều dưỡng Trần Ngọc Lan cùng {verifiedNames}/11 bệnh nhân đã xác minh danh tính (các ca còn lại ghi «Chưa xác định»; mã C12 không nằm trong danh sách tử vong).\n" +
                    "• Phần lý do cánh cửa Khu C không được mở lúc 03:25 vẫn bị bỏ trống vì thiếu bản tự khai.\n\n" +
                    "• " + bayCoda + "\n\n" +
                    "(Cảnh sau credit Cơ sở 02 KHÔNG phát ở kết cục này.)",
                    new[]
                    {
                        new ActionChoice("Xem danh đề & Tùy chọn chơi lại từ AN08 (CH08-CP02)", () => ShowCh08Credits(ending))
                    }, () => ShowCh08Credits(ending));
                return;
            }

            voice?.SetLanMotif(true, 0.28f);
            scene?.atmosphere?.SetFinaleRepriseOverride(true);
            string[] farewell = { "CH08-D04", "CH08-D05", "CH08-D06" };
            Action credits = () => BeginEnd04Credits(verifiedNames);
            ui.Show("BÌNH MINH", "An Sinh", "", Array.Empty<ActionChoice>(), null);
            StartFinaleLines(farewell, 0.45f, credits, _ =>
            {
                ui.Show("BÌNH MINH", "Lời tạm biệt", FinaleTranscript(farewell),
                    new[] { new ActionChoice("Tiếp tục đến danh đề", credits) }, credits);
            });
        }

        private string FinaleTranscript(params string[] ids)
        {
            var lines = new List<string>();
            foreach (string id in ids)
            {
                if (!MayDeliver(id, null)) continue;
                string copy = Line(id);
                if (string.IsNullOrWhiteSpace(copy) || copy.StartsWith("[", StringComparison.Ordinal)) continue;
                string speaker = dialogue[id].displaySpeaker;
                lines.Add(string.IsNullOrEmpty(speaker) ? copy : speaker + " · " + copy);
            }
            return string.Join("\n\n", lines);
        }

        private void BeginEnd04Credits(int verifiedNames)
        {
            if (!ChapterEight.CanPlayPostCredit(State) || finaleRoutine != null) return;
            string creditsBody = "Ca trực cuối cùng\n\n" + Line("CH08-D22") + "\n\n" +
                $"Điều dưỡng Trần Ngọc Lan và {verifiedNames}/11 bệnh nhân đã xác minh được ghi tên trên bia tưởng niệm.\n\n" +
                Line("CH08-D08");
            ui.Show("DANH ĐỀ", "Bình minh", creditsBody, Array.Empty<ActionChoice>(), null);
            finaleRoutine = StartCoroutine(HoldEnd04Credits(finaleSession, creditsBody));
        }

        private IEnumerator HoldEnd04Credits(int session, string creditsBody)
        {
            // Give the score one complete pass before enabling the post-credit scene.
            yield return new WaitForSecondsRealtime(Mathf.Max(1f, voice?.LanMotifDuration ?? 0f));
            if (session != finaleSession) yield break;
            finaleRoutine = null;
            ShowCh08Credits(EndingId.END04, offerPostCredit: true, creditsBody: creditsBody);
        }

        private void PlayEnd04PostCredit(int index)
        {
            if (!ChapterEight.CanPlayPostCredit(State) || finaleRoutine != null || postCreditCommitting) return;
            voice?.SetLanMotif(false);
            scene?.atmosphere?.SetFinaleRepriseOverride(false);
            inspector?.Close();
            Action skip = () => CompletePostCredit(skipped: true);
            Action leave = () => ShowCh08Credits(EndingId.END04, offerPostCredit: true);

            if (index == 0)
            {
                var notice = Image("Doc_Post_SuspensionNotice");
                if (notice == null)
                {
                    ShowFinaleRecovery(index, FinaleLineResult.Unavailable);
                    return;
                }
                inspector.Open(null, notice, 1024f / 1448f, ActiveVolume(),
                    observationId: "POST_SUSPENSION_NOTICE", standaloneCenter: false);
                PresentLine("POST-D01");
                PresentLine("POST-D02");
                string copy = Line("POST-D01") +
                    "\n\n(Công văn tiếp nhận hoàn toàn bình thường. Kẹp bên cạnh là tờ giấy hẹn định kỳ của đầu mối y tế liên kết từng theo dõi Minh bảy năm qua.)";
                if (State.Has(EvidenceRegistry.SponsorContractHd03))
                    copy += "\n\nTrên tờ giấy của đầu mối y tế ấy có dấu ba vòng khuyết trùng với hợp đồng tài trợ năm 2003 (chỉ gợi liên hệ, không chứng minh đầu mối y tế là người trì hoãn công văn).";
                ui.ShowInspectSidebar("THÔNG BÁO XỬ LÝ HỒ SƠ", "18/11/2013", copy,
                    new[]
                    {
                        new ActionChoice("Tiếp tục", () => PlayEnd04PostCredit(1)),
                        new ActionChoice("Bỏ qua hậu đề", skip)
                    }, leave);
                return;
            }

            string[] lines = index == 1
                ? new[] { "POST-D03", "POST-D04", "POST-D05", "POST-D06" }
                : new[] { "POST-D07", "POST-D08" };
            string title = index == 1 ? "BĂNG LƯU TRỮ" : "S-12";
            ui.Show(title, "", "", new[] { new ActionChoice("Bỏ qua hậu đề", skip) }, leave);
            StartFinaleLines(lines, index == 1 ? 0.35f : 0.15f, () =>
            {
                if (index == 2)
                {
                    finaleRoutine = StartCoroutine(PostCreditCutToBlackCoroutine(finaleSession));
                    return;
                }
                ui.Show("BĂNG LƯU TRỮ", "Bác sĩ Phạm Đức Vĩnh", FinaleTranscript(lines),
                    new[]
                    {
                        new ActionChoice("Tiếp tục", () => PlayEnd04PostCredit(2)),
                        new ActionChoice("Bỏ qua hậu đề", skip)
                    }, leave);
            }, result => ShowFinaleRecovery(index, result));
        }

        private void ShowFinaleRecovery(int index, FinaleLineResult result)
        {
            string copy = result switch
            {
                FinaleLineResult.Rejected => "Cảnh chưa sẵn sàng.",
                FinaleLineResult.Interrupted => "Cảnh đã bị gián đoạn.",
                _ => "Không phát được cảnh này."
            };
            if (index == 1) copy += "\n\n" + FinaleTranscript("POST-D04", "POST-D05", "POST-D06");
            Action leave = () => ShowCh08Credits(EndingId.END04, offerPostCredit: true);
            ui.Show("HẬU ĐỀ", "Có thể thử lại", copy, new[]
            {
                new ActionChoice("Thử lại", () => PlayEnd04PostCredit(index)),
                new ActionChoice("Bỏ qua hậu đề", () => CompletePostCredit(skipped: true)),
                new ActionChoice("Về danh đề", leave)
            }, leave);
        }

        private void StartFinaleLines(string[] lines, float pause, Action finished, Action<FinaleLineResult> failed)
        {
            if (finaleRoutine == null)
                finaleRoutine = StartCoroutine(PlayCh08LineSequenceCoroutine(finaleSession, lines, pause, finished, failed));
        }

        private IEnumerator PlayCh08LineSequenceCoroutine(int session, string[] lineIds, float pause,
            Action finished, Action<FinaleLineResult> failed)
        {
            yield return null;
            for (int i = 0; i < lineIds.Length; i++)
            {
                string id = lineIds[i];
                FinaleLineResult result;
                if (!MayDeliver(id, null) || (id.StartsWith("POST-", StringComparison.Ordinal) && !ChapterEight.CanPlayPostCredit(State)))
                {
                    result = FinaleLineResult.Rejected;
                }
                else if (voice == null || (dialogue[id].needsVO && !voice.HasClip(id)))
                {
                    result = FinaleLineResult.Unavailable;
                }
                else
                {
                    if (id == "POST-D08")
                    {
                        float silenceDeadline = Time.realtimeSinceStartup + 3f;
                        while (voice != null && voice.LanMotifAudible && Time.realtimeSinceStartup < silenceDeadline)
                            yield return null;
                    }
                    if (voice == null || (id == "POST-D08" && voice.LanMotifAudible))
                    {
                        result = FinaleLineResult.Unavailable;
                    }
                    else
                    {
                        bool? completed = null;
                        PresentLine(id, onComplete: ok => completed = ok,
                            suppressHudCaption: id == "POST-D08" && !Options.sfxCaptions);
                        float deadline = Time.realtimeSinceStartup + 45f;
                        while (!completed.HasValue && voice != null && Time.realtimeSinceStartup < deadline)
                            yield return null;
                        result = completed == true ? FinaleLineResult.Completed
                            : completed == false ? FinaleLineResult.Interrupted : FinaleLineResult.Unavailable;
                    }
                }
                if (session != finaleSession) yield break;
                if (result != FinaleLineResult.Completed)
                {
                    finaleRoutine = null;
                    if (result == FinaleLineResult.Unavailable) voice?.StopCurrent();
                    failed(result);
                    yield break;
                }
                if (i + 1 < lineIds.Length)
                    yield return new WaitForSecondsRealtime(Options.reduceMotion ? Mathf.Min(0.15f, pause) : pause);
            }
            finaleRoutine = null;
            finished();
        }

        private IEnumerator PostCreditCutToBlackCoroutine(int session)
        {
            postCreditBlack = new GameObject("PostCreditCutToBlack", typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
            postCreditBlack.transform.SetParent(transform, false);
            var canvas = postCreditBlack.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32760;
            var panel = new GameObject("Black", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            var rect = panel.GetComponent<RectTransform>();
            rect.SetParent(postCreditBlack.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = Color.black;
            ui.Show("", "", "", Array.Empty<ActionChoice>(), null);
            yield return new WaitForSecondsRealtime(Options.reduceMotion ? 0.35f : 1.15f);
            if (session != finaleSession) yield break;
            finaleRoutine = null;
            CompletePostCredit(skipped: false);
        }

        private void CancelFinalePresentation()
        {
            finaleSession++;
            if (finaleRoutine != null) StopCoroutine(finaleRoutine);
            finaleRoutine = null;
            if (postCreditBlack != null)
            {
                postCreditBlack.SetActive(false);
                Destroy(postCreditBlack);
                postCreditBlack = null;
            }
            postCreditCommitting = false;
            voice?.StopCurrent();
        }

        private void CompletePostCredit(bool skipped)
        {
            if (busy || postCreditCommitting || !ChapterEight.CanPlayPostCredit(State)) return;
            CancelFinalePresentation();
            inspector?.Close();
            int session = finaleSession;
            postCreditCommitting = true;
            void ReturnToCredits()
            {
                if (session != finaleSession) return;
                postCreditCommitting = false;
                ShowCh08Credits(EndingId.END04);
            }
            SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped), ReturnToCredits,
                onFailure: () =>
                {
                    if (session != finaleSession) return;
                    postCreditCommitting = false;
                    Action leave = () => ShowCh08Credits(EndingId.END04, offerPostCredit: true);
                    ui.Show("HẬU ĐỀ", "Chưa lưu được kết quả", "", new[]
                    {
                        new ActionChoice("Thử lưu lại", () => CompletePostCredit(skipped)),
                        new ActionChoice("Về danh đề", leave)
                    }, leave);
                });
        }

        private void ShowCh08Credits(EndingId ending, bool offerPostCredit = false, string creditsBody = null)
        {
            CancelFinalePresentation();
            inspector?.Close();
            bool available = ChapterEight.CanPlayPostCredit(State);
            if (!offerPostCredit || !available)
            {
                voice?.SetLanMotif(false);
                scene?.atmosphere?.SetFinaleRepriseOverride(false);
            }
            var choices = new List<ActionChoice>();
            if (available)
            {
                choices.Add(new ActionChoice(offerPostCredit ? "Xem hậu đề" : "Phát lại hậu đề", () => PlayEnd04PostCredit(0)));
                if (offerPostCredit)
                    choices.Add(new ActionChoice("Bỏ qua hậu đề", () => CompletePostCredit(skipped: true)));
            }
            choices.Add(new ActionChoice("Chơi lại từ bàn bàn giao", Ch08ReplayFromCheckpoint));
            choices.Add(new ActionChoice("Về màn hình đầu", MainMenu));
            ui.Show("DANH ĐỀ", ChapterEight.EndingTitle(ending), creditsBody ?? Line("CH08-D08"),
                choices.ToArray(), CloseModal);
        }

        private void Ch08ReplayFromCheckpoint()
        {
            CancelFinalePresentation();
            voice?.SetLanMotif(false);
            scene?.atmosphere?.SetFinaleRepriseOverride(false);
            var pad = scene.Pad("AP13");
            Vector3 an08Feet = pad != null ? pad.position : new Vector3(31.8f, -3.4f, 42.0f);
            SaveCheckpoint(() => ChapterEight.ReplayFromAn08CheckpointAsync(transaction, an08Feet), () =>
            {
                player.Teleport(pad);
                ui.Toast("ĐÃ QUAY LẠI BÀN AN08 (CH08-CP02)",
                    "Toàn bộ vật chứng, danh tính bệnh nhân và lịch sử F101 được giữ nguyên.", 5.0f);
                Ch08An08FinalDesk();
            });
        }
    }
}
