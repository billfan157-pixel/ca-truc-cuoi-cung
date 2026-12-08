using System;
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
        private int postCreditSceneIndex;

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
                sb.AppendLine("Không gian phòng cách ly 12 giường (LOC12) tĩnh lặng hoàn toàn — chỉ còn mùi tro nguội và tiếng mưa xa.");
                sb.AppendLine();
                sb.AppendLine("Hồi niệm tại Giường 01 (CH08-D01): Trên khung sắt đầu giường vẫn buộc sợi chỉ màu xanh mờ của Bé An (C01).");
                sb.AppendLine();
                sb.AppendLine($"Danh sách 12 giường (đã xác minh danh tính: {ChapterEight.CountVerifiedWingCPatients(State)}/11 bệnh nhân tử vong · C12 luôn khuyết danh):");
                for (int i = 1; i <= 12; i++)
                {
                    string code = $"C{i:00}";
                    sb.AppendLine("• " + ChapterEight.DisplayBedLabel(State, code));
                }
                sb.AppendLine();
                sb.AppendLine("Cạnh Giường 12 ở cuối khoang Đông là chiếc hộp cá nhân trống hằn vết gỉ hình chìa khóa nhà — và chiếc túi niêm phong của ông Bảy.");

                ui.Show("DÃY 12 GIƯỜNG KHU C · LOC12 (CH08 · B01)", "Những người ở lại sau cánh cửa khóa ngoài",
                    sb.ToString().TrimEnd(),
                    new[]
                    {
                        new ActionChoice("Mở túi niêm phong của ông Bảy cạnh Giường 12 (B02 / PT06)", Ch08BayBagPt06),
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
                voice?.Speak("CH08-D02", "Minh",
                    "Liên giao nhận lúc 02:50 — tám phút trước khi báo cháy. Bệnh nhân mã C12 đã được chuyển đi còn sống với mã S-12, còn thi thể vô danh từ ngăn lạnh N-04 được đưa vào thế chỗ.");
                ui.Caption("CH08-D12 (PT06): Liên PROP-XK12 đã tự động gộp vào danh mục chứng cứ vật lý lớp R.", 5.8f, true);
                ui.Show("TÚI NIÊM PHONG ÔNG BẢY · PT06 (B02)", "Liên giao nhận 02:50 — PROP-XK12 đã gộp vào hồ sơ R",
                    "Đối chiếu PROP-XK12 + Sổ trực E09 + Biên bản nhà xác E04 (#12 ngăn lạnh N-04):\n\n" +
                    "• 02:50 (trước báo cháy 02:58): đối tượng C12 (chưa rõ tên) bị chuyển đi CÒN SỐNG theo tuyến ngoài dưới mã mới S-12.\n" +
                    "• Cùng lúc 02:50: thi thể nam vô danh nhập lưu ngày 14/11/2005 từ ngăn lạnh N-04 được đưa vào phòng để chốt đủ sĩ số.\n\n" +
                    "★ ĐỐI CHIẾU TOÁN HỌC CUỐI CÙNG:\n" +
                    "  – 13 thi thể thu hồi = 12 người chết cháy (C01–C11 + điều dưỡng Lan) + 01 thi thể thế thân tử vong trước cháy (N-04).\n" +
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
                ui.ShowInspectSidebar("PROP-XK12 · LIÊN GIAO NHẬN 02:50", "Chứng cứ vật lý lớp R (đã gộp danh mục nộp)",
                    "• Phần I: Điều chuyển C12 (chưa xác định tên) → S-12 trong tình trạng còn sống lúc 02:50.\n" +
                    "• Phần II: Xuất ngăn lạnh N-04 (nhập lưu 14/11/2005) vào vị trí #12 biên bản nhà xác E04.\n" +
                    "• Liên gốc này chỉ nằm trong Khu C — không có trong bản sao ông Bảy gửi ngoài.",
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
            voice?.Speak("CH08-D03", "Lan",
                "Em chỉ nhớ ánh lửa sau ô kính, tờ bảng theo dõi AS-05 em kịp ép vào mặt kính và xấp hồ sơ em gửi ông Bảy. Còn việc anh làm với hồ sơ sáng nay… là phần của người còn sống.");

            SaveCheckpoint(() => ChapterEight.CompleteLanDialogueAsync(transaction, player.Feet), () =>
            {
                ui.Toast("CH08-CP02 ĐÃ LƯU", "Điểm lưu vĩnh viễn trước lựa chọn kết cục AN08 đã được ghi nhận.", 5.0f);
                ui.Show("LỜI CUỐI CỦA LAN · KHU C (B03)", "Bên cạnh Bàn Bàn Giao AN08",
                    "• Lan (CH08-D13): “Em gửi hết sổ 12 mã cho ông Bảy từ trước đêm cháy vì biết khu này không còn lối ra.”\n" +
                    "• Lan (CH08-D14): “Lúc anh quay lại sau kính… em thấy anh cầm chìa. Em không biết chuyện gì xảy ra sau khi em ngã xuống, cũng không biết họ đã đưa giường 12 đi đâu.”\n" +
                    "• Lan (CH08-D15 / D03): “Em không có quyền tha thứ thay cho mười một bệnh nhân kia, Minh ạ. Em chỉ mong những gì đã xảy ra không bị gọi bằng con số 0 nữa.”\n" +
                    "• Minh (CH08-D16): “Anh hiểu rồi, Lan.”\n\n" +
                    "(Điểm hồi phục CH08-CP02 đã lưu — bạn luôn có thể quay lại bàn AN08 để trải nghiệm toàn bộ 4 kết cục.)",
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
            string bayCoda = "CH08-D08 (Coda ông Bảy): Sáng 18/11/2012, trước khi máy ủi vào sân An Sinh, ông Bảy gửi bộ bản sao 2005–2006 cùng danh mục E10b tới cơ quan chức năng (bộ bản sao này không có mặt sau E01-B và không có liên PROP-XK12).";

            if (ending == EndingId.END01)
            {
                // Single controlled Layer-B reception loop -> R handover coda -> Credits (NEVER infinite loop!)
                voice?.Speak("CH08-D07", "Quầy Tiếp Nhận (Vòng lặp đơn Lớp B)",
                    "Bác sĩ trực ca? Phiếu bàn giao số 0 đã ký xong — ca trực khép lại như chưa từng có chuyện gì.");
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
                voice?.Speak("CH08-D18", "Minh",
                    "Tôi biết đủ mười ba con người ở dưới đó… nhưng sáng nay tôi không đủ can đảm đưa xấp hồ sơ này ra ánh sáng.");
                ui.Show("END02 · NHỮNG NGƯỜI KHÔNG ĐƯỢC NHỚ ĐẾN", "Giữ riêng gói hồ sơ vật lý — Không nộp ra ngoài",
                    "• (CH08-D18): Minh cất toàn bộ xấp giấy gốc cùng phụ lục E01-B và liên 02:50 vào cặp da rồi bước qua cổng sắt An Sinh (G08).\n" +
                    "• (CH08-D19): Tại phòng khám tư nhiều tháng sau, Minh nhận ra chiếc vòng tay nhựa in mã «AS-06» kẹp quên trong ngăn hồ sơ — lời nhắc lặng lẽ về những cái tên chưa từng được gọi lên trước công luận.\n\n" +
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
                voice?.Speak("CH08-D20", "Minh",
                    "Toàn bộ giấy tờ gốc đã nằm trên bàn tiếp nhận — cả mặt sau AS-05B và liên 02:50. Chỉ thiếu một chữ ký nhận lỗi của riêng tôi.");
                ui.Show("END03 · BẢN TƯỜNG TRÌNH KHUYẾT", "Nộp đủ hồ sơ vật lý (kèm E01-B & PROP-XK12) — Không ký tự khai",
                    "• (CH08-D20): Gói chứng cứ vật lý đầy đủ đã mở lại cuộc điều tra về vụ cháy An Sinh và thi thể thế thân N-04.\n" +
                    $"• (CH08-D21 · Bia tưởng niệm): Tấm bia nhỏ dựng cạnh khu đất cũ khắc tên điều dưỡng Trần Thị Lan cùng {verifiedNames}/11 bệnh nhân đã xác minh danh tính (các ca còn lại ghi «Chưa xác định»; mã C12 không nằm trong danh sách tử vong).\n" +
                    "• Phần lý do cánh cửa Khu C không được mở lúc 03:25 vẫn bị bỏ trống vì thiếu bản tự khai.\n\n" +
                    "• " + bayCoda + "\n\n" +
                    "(Cảnh sau credit Cơ sở 02 KHÔNG phát ở kết cục này.)",
                    new[]
                    {
                        new ActionChoice("Xem danh đề & Tùy chọn chơi lại từ AN08 (CH08-CP02)", () => ShowCh08Credits(ending))
                    }, () => ShowCh08Credits(ending));
                return;
            }

            // END04 — Bình Minh (ONLY ending unlocking B08 Post-Credit!)
            voice?.SetLanMotif(true, 0.28f);
            scene?.atmosphere?.SetFinaleRepriseOverride(true);
            voice?.Speak("CH08-D04", "Lan",
                "Em không tha thứ thay cho mười ba người dưới đó đâu, Minh. Nhưng sáng nay, anh đã gọi đúng tên những gì mình làm.");
            ui.Show("END04 · BÌNH MINH", "Nộp trọn gói chứng cứ vật lý + Ký bản tự khai đầy đủ",
                "• (CH08-D04 / D05 / D06): Trước cổng sắt An Sinh mở rộng (G08), ánh bình minh nhạt chiếu qua màn mưa tan. Lan đứng lặng — không nói lời tha thứ thay cho 13 con người — rồi hòa vào ánh sáng đầu ngày khi trọn vẹn 5 nốt giai điệu của cô ngân lên.\n" +
                $"• (CH08-D22 · Biên nhận & Bia tưởng niệm): Cơ quan điều tra cấp biên nhận tiếp nhận đủ bộ chứng cứ vật lý (gồm E01-B AS-05B, PROP-XK12) cùng bản tự khai có chữ ký Nguyễn Hoàng Minh. Bia tưởng niệm ghi nhận Lan cùng {verifiedNames}/11 danh tính đã xác minh (C12 nằm ngoài tổng 13 và mở hồ sơ tìm kiếm người sống S-12).\n" +
                "• " + bayCoda,
                new[]
                {
                    new ActionChoice("★ Tiếp tục → Cảnh Sau Credit Độc Quyền (B08 · CƠ SỞ 02)", () => PlayEnd04PostCredit(0)),
                    new ActionChoice("Bỏ qua cảnh sau credit → Danh đề", () =>
                    {
                        SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: true), () => ShowCh08Credits(EndingId.END04));
                    })
                }, () => ShowCh08Credits(EndingId.END04));
        }

        private void PlayEnd04PostCredit(int sceneIdx)
        {
            if (!ChapterEight.CanPlayPostCredit(State))
            {
                ShowCh08Credits(ChapterEight.CurrentEnding(State));
                return;
            }
            postCreditSceneIndex = Mathf.Clamp(sceneIdx, 0, 2);

            if (postCreditSceneIndex == 0)
            {
                bool sawHd03 = State.Has(EvidenceRegistry.SponsorContractHd03);
                var tex = Image("Doc_Post_SuspensionNotice");
                inspector.Open(null, tex, 1024f / 1448f, ActiveVolume(),
                    observationId: "POST_SUSPENSION_NOTICE", standaloneCenter: false);
                voice?.SetLanMotif(false);
                voice?.Speak("POST-D01", "Dẫn chuyện · 18/11/2013",
                    "Một năm sau ngày nộp hồ sơ. Công văn số 114/TB-ĐC thông báo tạm đình chỉ nhánh truy tìm đơn vị tài trợ và mã điều chuyển S-12.");
                string fs24Note = sawHd03
                    ? "★ Đối chiếu FS24: Góc giấy công văn mang đúng dấu dập chìm BA VÒNG TRÒN ĐỒNG TÂM BỊ KHUYẾT trùng khớp Hợp đồng tài trợ 2003 (PROP-HD03)!"
                    : "Góc giấy công văn mang dấu dập chìm lạ hình ba vòng tròn đồng tâm bị khuyết.";

                ui.ShowInspectSidebar("CẢNH SAU CREDIT 1/3 · 18/11/2013", "Thông báo tạm đình chỉ điều tra mở rộng",
                    "• (POST-D01 / D02): Toàn bộ vụ cháy An Sinh và trách nhiệm ca trực đã kết luận, nhưng nhánh truy tìm đơn vị tài trợ và người mang mã S-12 bị tạm đình chỉ.\n\n" +
                    fs24Note,
                    new[]
                    {
                        new ActionChoice("Tiếp cảnh 2/3 · Cuộn băng lưu trữ của BS. Vĩnh", () => { inspector.Close(); PlayEnd04PostCredit(1); }),
                        new ActionChoice("Bỏ qua Post-Credit → Danh đề", () =>
                        {
                            inspector.Close();
                            SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: true), () => ShowCh08Credits(EndingId.END04));
                        })
                    }, () =>
                    {
                        inspector.Close();
                        SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: true), () => ShowCh08Credits(EndingId.END04));
                    });
                return;
            }

            if (postCreditSceneIndex == 1)
            {
                voice?.Speak("POST-D03", "Băng ghi âm BS. Vĩnh (lưu trữ)",
                    "An Sinh chỉ là bước thử nghiệm đầu tiên. Một mẫu đáp ứng đủ sạch đã được chuyển đi trước khi lửa bén hành lang — mã tiếp nhận S-12.");
                ui.Show("CẢNH SAU CREDIT 2/3 · BĂNG LƯU TRỮ", "Giọng BS. Hoàng Quang Vĩnh (ghi âm trước khi An Sinh đóng cửa)",
                    "• (POST-D03): “An Sinh chỉ là điểm thử ban đầu. Trước 02:58, mẫu đáp ứng sạch nhất đã rời khỏi tầng hầm.”\n" +
                    "• (POST-D04): “Ghi nhận tiếp nhận tuyến trên dưới mã S-12 — không mang theo hồ sơ dân sự.”\n" +
                    "• (POST-D05 / D06): “Đừng lo chuyện bàn giao. Ở nơi mới, không ai còn giữ chùm chìa khóa cũ nữa.”\n\n" +
                    "[Phụ đề trợ năng đầy đủ cho chế độ Tắt tiếng / Giảm chuyển động]",
                    new[]
                    {
                        new ActionChoice("Tiếp cảnh 3/3 · Hành lang trắng lạnh (S-12)", () => PlayEnd04PostCredit(2)),
                        new ActionChoice("Bỏ qua Post-Credit → Danh đề", () =>
                        {
                            SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: true), () => ShowCh08Credits(EndingId.END04));
                        })
                    }, () => SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: true), () => ShowCh08Credits(EndingId.END04)));
                return;
            }

            // Scene 3: Cơ sở 02 — S-12 frosted window, rusty house key pressed to glass, 5-note Lan melody!
            voice?.SetLanMotif(true, 0.30f);
            voice?.Speak("POST-D07", "CƠ SỞ 02 · Ô KÍNH S-12",
                "Một hành lang trắng lạnh xa lạ. Phía sau ô kính dán thẻ S-12, một bàn tay thiếu niên áp nhẹ chiếc chìa khóa nhà rỉ sét lên mặt kính.");
            ui.Caption("[Âm thanh · POST-D08] Năm nốt giai điệu của Lan khe khẽ vang lên từ phía sau ô kính S-12.", 6.0f, true);
            SaveCheckpoint(() => ChapterEight.RecordPostCreditAsync(transaction, skipped: false), () =>
            {
                ui.Show("CƠ SỞ 02", "Cảnh Sau Credit 3/3 · POST-D07 — POST-D09",
                    "Ánh đèn trắng lạnh dọc một hành lang mới tinh — không có mùi tro hay vết nước cũ của An Sinh.\n\n" +
                    "• (POST-D07) Trên khung cửa kính khép kín gắn tấm biển thép nhỏ khắc mã:   S-12.\n" +
                    "• Từ phía bên trong, một bàn tay áp nhẹ chiếc chìa khóa nhà đã rỉ sét lên mặt kính — trùng khớp vết gỉ dưới đáy hộp trống Giường 12.\n" +
                    "• (POST-D08) Khe khẽ vang lên trọn vẹn 5 nốt giai điệu quen thuộc của Lan.\n\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━\n" +
                    "          C Ơ   S Ở   0 2\n" +
                    "━━━━━━━━━━━━━━━━━━━━━━",
                    new[]
                    {
                        new ActionChoice("Kết thúc & Xem Danh Đề", () => ShowCh08Credits(EndingId.END04))
                    }, () => ShowCh08Credits(EndingId.END04));
            });
        }

        private void ShowCh08Credits(EndingId ending)
        {
            voice?.SetLanMotif(false);
            scene?.atmosphere?.SetFinaleRepriseOverride(false);
            string postNote = ending == EndingId.END04
                ? "Đã mở khóa & ghi nhận Cảnh Sau Credit Độc Quyền (Cơ sở 02)."
                : "Kết cục này không phát Cảnh Sau Credit Cơ sở 02 — bạn có thể chơi lại từ bàn AN08 để khám phá các kết cục còn lại.";

            ui.Show("CA TRỰC CUỐI CÙNG · HOÀN THÀNH", ChapterEight.EndingTitle(ending),
                "Cảm ơn bạn đã đi trọn đêm trực cuối cùng tại Bệnh viện Đa khoa An Sinh (CH01 → CH08).\n\n" +
                "• Kết cục vừa hoàn tất: " + ChapterEight.EndingTitle(ending) + "\n" +
                "• " + postNote + "\n" +
                "• Điểm lưu vĩnh viễn CH08-CP02 tại bàn AN08 vẫn được bảo toàn nguyên vẹn (không khóa save).",
                new[]
                {
                    new ActionChoice("★ Chơi lại từ bàn AN08 (CH08-CP02) để thử kết cục khác", Ch08ReplayFromCheckpoint),
                    new ActionChoice("Tiếp tục tự do dạo quanh Bệnh viện (cổng G08 đã mở)", CloseModal),
                    new ActionChoice("Về màn hình đầu", MainMenu)
                }, CloseModal);
        }

        private void Ch08ReplayFromCheckpoint()
        {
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
