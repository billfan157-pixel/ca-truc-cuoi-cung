using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// CH06 Runtime Flow (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01):
    /// - LOC08 AN06 Bay's sealed box: E06 (PAPER lock order — NEVER cassette), E01-A / E01-B (AS-05B 2-sided 3D flip
    ///   with 1.5s B/R interference flash + EEG hum), optional PROP-HD03 (FS24 watermark), and E10b (Bay manifest).
    /// - PZ08 Deduction (H01, H02, 03:17 vs 07:40 -> PT03) + fair F101 mirror & immediate revision (preserving firstDecision).
    /// - H08 Provenance (E10a 4/4 + E10b -> PT05).
    /// - B06 PA-01 AS-05-00 alert + Gatekeeper Floor 3 -> B1 pursuit stopping cleanly outside LOC11 safe zone (AP12).
    /// - G06 Exit at LOC11 (never requiring E08 or PROP-HD03) unlocking CH07 AN07.
    /// </summary>
    public sealed partial class HospitalGame
    {
        private bool pz08PairE01E03;
        private bool pz08PairE01E04;
        private bool pz08Time0317Separated;
        private Coroutine e01bInterferenceRoutine;

        private void EnterChapterSixFromLoc08()
        {
            if (!ChapterSix.CanEnter(State))
            {
                Ch05Loc08GatePrompt();
                return;
            }
            scene?.atmosphere?.SetFinaleRepriseOverride(false);
            SaveCheckpoint(() => ChapterSix.EnterChapterSixAsync(transaction, player.Feet), () =>
            {
                ui.Toast("CHƯƠNG 06 · HỒ SƠ PHÒNG HÀNH CHÍNH",
                    "Hộp kiểm kê niêm phong của ông Bảy đã bày sẵn trên bàn Giám đốc (AN06).", 6.2f);
                Ch06BayBoxAn06();
            });
        }

        private void Ch06BayBoxAn06()
        {
            if (State.chapter == "CH05" && ChapterSix.CanEnter(State))
            {
                EnterChapterSixFromLoc08();
                return;
            }
            if (State.chapter is not ("CH06" or "CH07" or "CH08"))
            {
                ui.Caption("Hộp kiểm kê của ông Bảy chỉ có thể mở sau khi vượt cổng G05.", 4f, true);
                return;
            }

            bool hasE06 = State.Has(EvidenceRegistry.LockOrderPaperE06);
            bool hasE01 = State.Has(EvidenceRegistry.EvacFormE01);
            bool flippedE01B = State.Happened(ChapterSix.EvE01BFlipped);
            bool hasHd03 = State.Has(EvidenceRegistry.SponsorContractHd03);
            bool hasE10b = State.Has(EvidenceRegistry.BayInventoryE10b);
            bool pt03 = State.Happened(ChapterSix.EvPt03Presented);
            bool pt05 = State.Happened(ChapterSix.EvPt05Presented);
            bool e10aFull = E10aParts.AllCoreFourRead(State);

            var sb = new StringBuilder();
            sb.AppendLine("Trên bàn Giám đốc (LOC08), chiếc hộp giấy niêm phong của ông Bảy chứa những tờ giấy gốc từ đêm 17/11/2005:");
            sb.AppendLine($"• E06 (Giấy lệnh giữ khóa 03:05 — không phải băng): {(hasE06 ? "Đã thu thập" : "Chưa mở")}");
            sb.AppendLine($"• E01-A & E01-B (Phiếu số 0 & Phụ lục AS-05B 07:40): {(hasE01 ? (flippedE01B ? "Đã lật đọc cả 2 mặt" : "Đã lấy mặt trước — CHƯA lật mặt sau!") : "Chưa mở")}");
            sb.AppendLine($"• E10b (Danh mục kiểm kê nguồn ông Bảy · hạn 18/11/2012): {(hasE10b ? "Đã thu thập" : "Chưa mở")}");
            sb.AppendLine($"• PROP-HD03 (Hợp đồng tài trợ 2003 · tùy chọn FS24): {(hasHd03 ? "Đã xem dấu 3 vòng tròn khuyết" : "Chưa xem (tùy chọn)")}");
            sb.AppendLine();
            sb.AppendLine($"• Đối chiếu PZ08 (H01 + H02 + phân tách 03:17 / 07:40): {(pt03 ? "HOÀN TẤT (PT03)" : "Chưa hoàn tất")}");
            sb.AppendLine($"• Xác minh nguồn H08 (E10a 4/4 + E10b): {(pt05 ? "HOÀN TẤT (PT05)" : (e10aFull ? "Sẵn sàng xác minh" : "Cần đọc đủ 4 phần E10a ở bàn kiểm lại"))}");

            var choices = new List<ActionChoice>
            {
                new(hasE06 ? "Soi lại E06 · Giấy ghi lệnh giữ khóa 03:05" : "Lấy & soi E06 · Giấy ghi lệnh giữ khóa 03:05", Ch06InspectE06Paper),
                new(hasE01 ? (flippedE01B ? "Soi lại E01 (2 mặt: E01-A / AS-05B)" : "★ Lật mặt sau tờ E01 (E01-B / AS-05B)") : "Lấy & soi 2 mặt E01 (Phiếu 0 bệnh nhân / AS-05B)", Ch06InspectE01DualSided),
                new(hasE10b ? "Soi lại E10b · Danh mục kiểm kê nguồn ông Bảy" : "Lấy & soi E10b · Danh mục kiểm kê ông Bảy", Ch06InspectE10b),
                new(hasHd03 ? "Soi lại PROP-HD03 · Hợp đồng tài trợ 2003 (FS24)" : "Xem PROP-HD03 · Hợp đồng tài trợ 2003 (Tùy chọn)", Ch06InspectHd03)
            };

            if (State.chapter == "CH06")
            {
                if (ChapterSix.CanAttemptPz08(State))
                    choices.Add(new ActionChoice(pt03 ? "Xem lại đối chiếu PZ08 & Phiếu F101" : "★ Mở đối chiếu PZ08 (H01 / H02 / 03:17 vs 07:40)", Ch06OpenPz08Modal));
                if (!e10aFull)
                    choices.Add(new ActionChoice("Đọc nốt 4 phần E10a tại Bàn kiểm lại LOC08", InteractLoc08RecoveryDesk));
                else if (hasE10b && !pt05)
                    choices.Add(new ActionChoice("★ Xác minh nguồn gốc H08 (E10a 4/4 + E10b)", Ch06VerifyH08));
                choices.Add(new ActionChoice("★ Soi 3D song song chữ ký F101 cạnh E01-B (07:40)", () =>
                {
                    if (!an02LargePrint && an02Surface != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                        OpenCh06F101Mirror3D();
                    else
                        Ch06ReviewF101Modal();
                }));
            }

            choices.Add(new ActionChoice("Đóng hộp kiểm kê", CloseModal));
            ui.Show("HỘP KIỂM KÊ ÔNG BẢY · AN06 (CH06)", "Phòng Hành chính / Giám đốc — Tầng 3", sb.ToString().TrimEnd(), choices.ToArray(), CloseModal);
        }

        private void Ch06InspectE06Paper()
        {
            void OpenSheet()
            {
                var tex = Image("Doc_Ch06_E06_PaperOrder");
                inspector.Open(null, tex, 1024f / 1448f, ActiveVolume(),
                    observationId: EvidenceRegistry.LockOrderPaperE06, standaloneCenter: false);
                PresentLine("CH06-D01");
                ui.Caption("Ghi nhận nội tâm (CH06-D09): Lệnh giữ khóa 03:05 nằm trên giấy trực — tách biệt hoàn toàn với cuộn băng họp 2003 (E06a).", 5.5f, false);
                ui.ShowInspectSidebar("E06 · GIẤY LỆNH GIỮ KHÓA 03:05", "Chứng cứ giấy gốc (lớp R)",
                    "• 02:58: Báo cháy tầng hầm B1 (LOC09).\n" +
                    "• 03:05: BS. Vĩnh truyền lệnh giữ khóa ngoài Khu C với lý do rò rỉ sinh học.\n" +
                    "• KHÔNG có văn bản xác nhận rò rỉ nào từ tổ kỹ thuật.\n" +
                    "• Tờ giấy này là chứng cứ vật lý tách biệt với cuộn băng họp 08/2003 (E06a).",
                    new[] { new ActionChoice("Quay lại hộp AN06", () => { inspector.Close(); Ch06BayBoxAn06(); }) },
                    () => { inspector.Close(); Ch06BayBoxAn06(); });
            }

            if (State.chapter == "CH06" && !State.Has(EvidenceRegistry.LockOrderPaperE06))
                SaveCheckpoint(() => ChapterSix.TakeBoxEvidenceAsync(transaction, EvidenceRegistry.LockOrderPaperE06), OpenSheet);
            else
                OpenSheet();
        }

        private void Ch06InspectE01DualSided()
        {
            void OpenDualSheet()
            {
                var front = Image("Doc_Ch06_E01A_Front");
                var back = Image("Doc_Ch06_E01B_Back");
                void HandleFlip(bool showingBack)
                {
                    if (!showingBack) return;
                    if (State.chapter == "CH06" && !State.Happened(ChapterSix.EvE01BFlipped))
                    {
                        SaveCheckpoint(() => ChapterSix.FlipE01BackAsync(transaction), () =>
                        {
                            TriggerE01BInterferencePulse();
                            RefreshE01Sidebar(showingBack: true);
                        });
                    }
                    else
                    {
                        RefreshE01Sidebar(showingBack: true);
                    }
                }

                inspector.Open(null, front, 1024f / 1448f, ActiveVolume(),
                    backTexture: back,
                    onFlip: HandleFlip,
                    observationId: EvidenceRegistry.EvacFormE01,
                    standaloneCenter: false);

                voice?.Present("CH06-D02", "Minh",
                    "Ghi xong 03:17, ký 07:40. Phía sau còn ghim thêm một trang.",
                    DialoguePresentationMode.INNER_SUB_SILENT, showSpeakerPrefix: false, italic: true);
                RefreshE01Sidebar(showingBack: false);

                void RefreshE01Sidebar(bool showingBack)
                {
                    bool flipped = State.Happened(ChapterSix.EvE01BFlipped);
                    string subtitle = showingBack ? "MẶT SAU · PHỤ LỤC AS-05B (AS-05-00)" : "MẶT TRƯỚC · E01-A (Nhấn RMB / Space hoặc nút dưới để lật)";
                    string body = showingBack
                        ? "• MÃ ĐỐI TƯỢNG NỘI BỘ: AS-05-00.\n" +
                          "• Điều khoản đồng thuận điều trị ổn định ký ức AS-05 và giữ im lặng về Khu C.\n" +
                          "• CHÍNH BÚT TÍCH NGUYỄN HOÀNG MINH — ký lúc 07:40 sáng 18/11/2005.\n\n" +
                          "“Mình đã ký tên vào tờ này lúc bảy giờ bốn mươi… bảo sao suốt bảy năm chỉ nhớ mỗi con số 0.” (CH06-D11)"
                        : "• Báo cáo sơ tán nội bộ: ghi 00 bệnh nhân chưa bàn giao tại tầng hầm.\n" +
                          "• Mốc 03:17 ghi là giờ hoàn tất — thực chất là giờ mất liên lạc đường dây tầng hầm, KHÔNG phải giờ tử vong.\n" +
                          "• Giờ ký thực tế: 07:40 sáng 18/11/2005.\n\n" +
                          (flipped ? "Đã lật đọc mặt sau E01-B (AS-05B)." : "★ Hãy lật mặt sau tờ giấy để kiểm tra phụ lục AS-05B!");

                    ui.ShowInspectSidebar("E01 · PHIẾU SƠ TÁN & PHỤ LỤC AS-05B", subtitle, body,
                        new[]
                        {
                            new ActionChoice(showingBack ? "Lật về mặt trước (E01-A)" : "★ Lật mặt sau (E01-B / AS-05B)", () =>
                            {
                                inspector.Flip();
                                HandleFlip(inspector.ShowingBack);
                            }),
                            new ActionChoice("Quay lại hộp AN06", () => { inspector.Close(); Ch06BayBoxAn06(); })
                        },
                        () => { inspector.Close(); Ch06BayBoxAn06(); });
                }
            }

            if (State.chapter == "CH06" && !State.Has(EvidenceRegistry.EvacFormE01))
                SaveCheckpoint(() => ChapterSix.TakeBoxEvidenceAsync(transaction, EvidenceRegistry.EvacFormE01), OpenDualSheet);
            else
                OpenDualSheet();
        }

        private void TriggerE01BInterferencePulse()
        {
            scene?.atmosphere?.From("shadowWhisperRoom", player.Feet + Vector3.up * 1.6f, 0.72f);
            if (e01bInterferenceRoutine != null) StopCoroutine(e01bInterferenceRoutine);
            e01bInterferenceRoutine = StartCoroutine(PlayE01BInterferenceRoutine());
        }

        private IEnumerator PlayE01BInterferenceRoutine()
        {
            // Core 04 CH06 B03: 1.5s B/R firewall interference flash (graceful calm fade when ReduceMotion is enabled!)
            float dur = Options.reduceMotion ? 0.65f : 1.50f;
            void SetVis(bool layerB)
            {
                if (scene != null && scene.TryGetZone("LOC05", out var z05))
                    z05.ApplyLayerVisuals(layerB, false);
            }
            SetVis(true);
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                if (!Options.reduceMotion && elapsed > 0.45f && elapsed < 0.72f)
                    SetVis(false);
                else if (!Options.reduceMotion && elapsed >= 0.72f && elapsed < 1.05f)
                    SetVis(true);
                yield return null;
            }
            SetVis(State.layer == Reality.B);
            e01bInterferenceRoutine = null;
        }

        private void Ch06InspectE10b()
        {
            void OpenSheet()
            {
                var tex = Image("Doc_Ch06_E10b_BayManifest");
                inspector.Open(null, tex, 1024f / 1448f, ActiveVolume(),
                    observationId: EvidenceRegistry.BayInventoryE10b, standaloneCenter: false);
                voice?.Present("CH06-D05", "Bảy (Ghi chú)",
                    Line("CH06-D05"),
                    DialoguePresentationMode.UI_NON_VO, showSpeakerPrefix: false);
                ui.Caption("CH06-D16: Bộ bản sao 2005–2006 và danh mục gốc E10b đã cất ngoài; chưa có bản sao mới của E01-B hay PROP-XK12 được chuyển ra ngoài.", 5.5f, false);
                ui.ShowInspectSidebar("E10b · DANH MỤC KIỂM KÊ ÔNG BẢY", "Bản gốc 15–16/11 (gửi ngoài) & Ghi chú bổ sung 17/11 (chỉ tại LOC08)",
                    "• Bản danh mục gốc (đã gửi kèm bộ bản sao 2005–2006 ngoài): ghi tủ quyết toán LOC08 có tem niêm phong bàn giao 2006 và danh sách tổ kiểm kê cuối 2012 không còn tên Vĩnh.\n" +
                    "• Mốc 18/11/2012: hạn bàn giao tháo dỡ trùng khít hạn theo dõi 7 năm.\n" +
                    "• Ghi chú bổ sung tại chỗ (17/11 · chỉ có trên bản tại LOC08): gặp xe biển lạ bám theo hai đoạn đường nên dừng chuyến giao — chưa có bản sao mới của E01-B hay PROP-XK12 được chuyển ra ngoài.\n" +
                    "• Bàn làm việc dở AN08 (LOC12): nơi Bảy đặt túi niêm phong chứa PROP-XK12 để đối chiếu mã N-04 với E04 #12.",
                    new[] { new ActionChoice("Quay lại hộp AN06", () => { inspector.Close(); Ch06BayBoxAn06(); }) },
                    () => { inspector.Close(); Ch06BayBoxAn06(); });
            }

            if (State.chapter == "CH06" && !State.Has(EvidenceRegistry.BayInventoryE10b))
                SaveCheckpoint(() => ChapterSix.TakeBoxEvidenceAsync(transaction, EvidenceRegistry.BayInventoryE10b), OpenSheet);
            else
                OpenSheet();
        }

        private void Ch06InspectHd03()
        {
            void OpenSheet()
            {
                var tex = Image("Doc_Ch06_HD03_Contract");
                inspector.Open(null, tex, 1024f / 1448f, ActiveVolume(),
                    observationId: EvidenceRegistry.SponsorContractHd03, standaloneCenter: false);
                ui.Caption("CH06-D13 (Tùy chọn · FS24): Bản lưu thanh toán hợp đồng tài trợ năm 2003 mang dấu dập chìm 3 vòng tròn đồng tâm bị khuyết.", 5.5f, false);
                ui.ShowInspectSidebar("PROP-HD03 · HỢP ĐỒNG TÀI TRỢ 2003", "Bản lưu thanh toán tách khỏi bộ nghiên cứu · Dấu chìm FS24",
                    "• Bên tài trợ: Hội đồng Bảo trợ Tĩnh Tâm — Văn phòng Điều phối Đề án Bạch Hóa (dấu chìm ba vòng tròn khuyết FS24).\n" +
                    "• Phạm vi: tài trợ 88 giường công khai gắn kèm Cơ sở Thực nghiệm Đáy Số 01 tại B1 (12 vị trí mã hóa, phác đồ AS-05) và ghi chú tay tiền thuốc quý IV của BS. Vĩnh.\n" +
                    "• Điều khoản thu hồi: đình chỉ hạng mục và thu hồi hồ sơ nghiên cứu khi phát sinh rò rỉ hoặc chấm dứt hoạt động.\n" +
                    "• Tờ hợp đồng này hoàn toàn tùy chọn — không khóa cổng G06.",
                    new[] { new ActionChoice("Quay lại hộp AN06", () => { inspector.Close(); Ch06BayBoxAn06(); }) },
                    () => { inspector.Close(); Ch06BayBoxAn06(); });
            }

            if (State.chapter == "CH06" && !State.Has(EvidenceRegistry.SponsorContractHd03))
                SaveCheckpoint(() => ChapterSix.TakeBoxEvidenceAsync(transaction, EvidenceRegistry.SponsorContractHd03), OpenSheet);
            else
                OpenSheet();
        }

        private void Ch06OpenPz08Modal()
        {
            if (State.Happened(ChapterSix.EvPt03Presented))
            {
                pz08PairE01E03 = true;
                pz08PairE01E04 = true;
                pz08Time0317Separated = true;
            }
            string status =
                $"1. Ghép H01 (E01 số 0 ↔ E03 sổ 12 mã Khu C): {(pz08PairE01E03 ? "✓ ĐÃ CHỌN" : "○ Chưa chọn")}\n" +
                $"2. Ghép H02 (E01 số 0 ↔ E04 biên bản 13 thi thể nhà xác): {(pz08PairE01E04 ? "✓ ĐÃ CHỌN" : "○ Chưa chọn")}\n" +
                $"3. Tách mốc 03:17 (giờ mất liên lạc / không phải giờ tử vong) với 07:40 (giờ ký AS-05B): {(pz08Time0317Separated ? "✓ ĐÃ XÁC NHẬN" : "○ Chưa xác nhận")}\n\n" +
                "Xác nhận đủ 3 mệnh đề đối chiếu để lập biên bản PT03.";

            ui.Show("ĐỐI CHIẾU HỒ SƠ PZ08 · BÀN AN06", "Xác thực H01, H02 và lệch mốc 03:17 / 07:40", status,
                new[]
                {
                    new ActionChoice(pz08PairE01E03 ? "[✓] H01: E01 (0 người) mâu thuẫn E03 (12 mã Khu C)" : "[ ] Chọn H01: Ghép E01 + E03", () => { pz08PairE01E03 = !pz08PairE01E03; Ch06OpenPz08Modal(); }),
                    new ActionChoice(pz08PairE01E04 ? "[✓] H02: E01 (0 người) mâu thuẫn E04 (13 thi thể)" : "[ ] Chọn H02: Ghép E01 + E04", () => { pz08PairE01E04 = !pz08PairE01E04; Ch06OpenPz08Modal(); }),
                    new ActionChoice(pz08Time0317Separated ? "[✓] 03:17 là giờ mất liên lạc (KHÔNG phải giờ chết), ký lúc 07:40" : "[ ] Xác nhận tách mốc 03:17 ≠ giờ tử vong vs ký 07:40", () => { pz08Time0317Separated = !pz08Time0317Separated; Ch06OpenPz08Modal(); }),
                    new ActionChoice("★ Xác nhận đối chiếu PZ08", () =>
                    {
                        bool solved = false;
                        SaveCheckpoint(() => ChapterSix.SubmitPz08Async(transaction, pz08PairE01E03, pz08PairE01E04, pz08Time0317Separated, out solved), () =>
                        {
                            if (!solved)
                            {
                                ui.Caption("Cần chọn đủ cả H01 (E01+E03), H02 (E01+E04) và phân tách mốc 03:17 với giờ ký 07:40.", 5f, true);
                                Ch06OpenPz08Modal();
                                return;
                            }
                            ui.Toast("PT03 · XÁC THỰC H01 & H02", "Con số 0 trên phiếu E01 đã bị bóc trần trước sổ 12 mã và biên bản 13 thi thể.", 5.8f);
                            CheckCh06AlertB06();
                            Ch06ReviewF101Modal();
                        });
                    }),
                    new ActionChoice("Quay lại hộp AN06", Ch06BayBoxAn06)
                }, Ch06BayBoxAn06);
        }

        private void Ch06ReviewF101Modal()
        {
            bool signedA = State.f101.current == FormStatus.Affirmed;
            string firstStr = State.f101.firstDecision switch
            {
                FormStatus.Affirmed => "A — Xác nhận số 0",
                FormStatus.Unverified => "B — Chưa đủ cơ sở xác minh",
                FormStatus.Refuted => "C — Phản bác con số 0",
                _ => "Chưa ký"
            };
            string currStr = State.f101.current switch
            {
                FormStatus.Affirmed => "A — Xác nhận số 0",
                FormStatus.Unverified => "B — Chưa đủ cơ sở xác minh",
                FormStatus.Refuted => "C — Phản bác con số 0",
                _ => "Chưa ký"
            };

            string msg = signedA
                ? $"Lần ký đầu tại CH01: {firstStr} | Hiện tại: {currStr}.\n\n" +
                  "CH06-D03 / CH06-D14: “Ở Phòng 101 mình cũng vừa đặt bút xác nhận con số 0 thêm một lần nữa… y hệt sáng 18/11 năm ấy.”\n\n" +
                  "Bạn có quyền chỉnh sửa phiếu F101 ngay bây giờ. Việc sửa không xóa lịch sử lần ký đầu và KHÔNG khóa bất kỳ kết cục nào."
                : $"Lần ký đầu tại CH01: {firstStr} | Hiện tại: {currStr}.\n\n" +
                  "CH06-D04 / CH06-D15: “Ít nhất tối nay ở Phòng 101, mình đã không dễ dàng đặt bút xác nhận thêm một con số 0 nữa.”";

            var choices = new List<ActionChoice>();
            if (signedA)
            {
                choices.Add(new ActionChoice("Sửa phiếu F101 ngay → Ghi Chưa đủ cơ sở xác minh (B)", () =>
                {
                    SaveCheckpoint(() => ChapterSix.ReviseF101AtAn06Async(transaction, FormStatus.Unverified), () =>
                    {
                        ui.Toast("ĐÃ CẬP NHẬT PHIẾU F101", "Phiếu F101 chuyển sang Chưa đủ cơ sở xác minh (lịch sử lần ký đầu vẫn được giữ nguyên).", 5.2f);
                        Ch06BayBoxAn06();
                    });
                }));
                if (FormService.RefutationAvailable(State))
                {
                    choices.Add(new ActionChoice("Sửa phiếu F101 ngay → Phản bác con số 0 (C)", () =>
                    {
                        SaveCheckpoint(() => ChapterSix.ReviseF101AtAn06Async(transaction, FormStatus.Refuted), () =>
                        {
                            ui.Toast("ĐÃ CẬP NHẬT PHIẾU F101", "Phiếu F101 đã được gạch phản bác (lịch sử lần ký đầu vẫn được giữ nguyên).", 5.2f);
                            Ch06BayBoxAn06();
                        });
                    }));
                }
            }
            if (an02Surface != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                choices.Add(new ActionChoice("★ Đặt 3D song song F101 cạnh E01-B trên bàn Giám đốc", () => { an02LargePrint = false; OpenCh06F101Mirror3D(); }));
            choices.Add(new ActionChoice("Quay lại hộp AN06", Ch06BayBoxAn06));
            ui.Show("ĐỐI CHIẾU CHỮ KÝ F101 · AN06", "Soi lại quyết định Chương 01 cạnh phụ lục AS-05B", msg, choices.ToArray(), Ch06BayBoxAn06);
        }

        private void Ch06VerifyH08()
        {
            SaveCheckpoint(() => ChapterSix.VerifyH08ProvenanceAsync(transaction), () =>
            {
                ui.Toast("PT05 · XÁC MINH NGUỒN H08", "4 phần E10a khớp hoàn toàn danh mục kiểm kê E10b của ông Bảy.", 5.8f);
                CheckCh06AlertB06();
                Ch06BayBoxAn06();
            });
        }

        private void CheckCh06AlertB06()
        {
            if (!State.Happened(ChapterSix.EvAlertB06) || State.Happened("CH06.PA01.Played")) return;
            SaveCheckpoint(() => casework.RecordAsync("CH06.PA01.Played", player.Feet), () =>
            {
                scene?.atmosphere?.From("paClick", player.Feet + Vector3.up * 2.4f, 0.85f);
                PresentLine("CH06-PA01");
                ui.Caption("Chạy xuống tiền sảnh Khu C tầng hầm B1!", 5.5f, true);
                orderlyAi?.SyncState(State);
            });
        }

        private void Ch06GateG06AtLoc11()
        {
            if (State.chapter == "CH06" && !GateService.G06(State))
            {
                var missing = ChapterSix.MissingForG06(State);
                var sb = new StringBuilder();
                sb.AppendLine("Cửa tiền sảnh Khu C (G06) chưa thể mở chốt vì bộ hồ sơ đối chiếu cốt lõi còn thiếu:");
                sb.AppendLine();
                for (int i = 0; i < missing.Count; i++)
                    sb.AppendLine($"• {missing[i]}");
                sb.AppendLine();
                sb.AppendLine("(Lưu ý: G06 không yêu cầu ký ức E08 hay hợp đồng tùy chọn PROP-HD03.)");
                ui.Show("CỔNG G06 · TIỀN SẢNH KHU C (LOC11)", "Danh mục cần bổ sung trước khi đối chiếu AN07",
                    sb.ToString().TrimEnd(), new[] { new ActionChoice("Đã rõ — đi bổ sung hồ sơ", CloseModal) }, CloseModal);
                return;
            }

            if (State.chapter == "CH06" && GateService.G06(State))
            {
                SaveCheckpoint(() => ChapterSix.OpenG06AtLoc11Async(transaction, player.Feet), () =>
                {
                    voice?.Present("CH06-D07", "Minh",
                        "Mình đã ký để quên sau 03:17. Phải quay lại ô kính đó.",
                        DialoguePresentationMode.INNER_SUB_SILENT, showSpeakerPrefix: false, italic: true);
                    ui.Toast("CỔNG G06 ĐÃ MỞ · VÙNG AN TOÀN LOC11 (AP12)",
                        "Toàn bộ chứng cứ cốt lõi đã hội tụ. Tiến vào Chương 07 để sắp xếp mốc thời gian tại AN07.", 6.5f);
                    ui.Show("CHƯƠNG 06 HOÀN TẤT · CỬA KÍNH KHU C (LOC11)", "Cổng G06 đã mở — Chuyển tiếp Chương 07",
                        "Minh đã thoát khỏi cuộc truy đuổi và đứng an toàn trong tiền sảnh Khu C (AP12).\n\n" +
                        "Phía trước là ô kính cửa Khu C (AN07) và chiếc gương ố treo sát tường Nam hành lang.\n" +
                        "Hồ sơ H01, H02 và H08 đã đủ để bắt đầu khôi phục dòng thời gian đêm 17/11/2005.",
                        new[]
                        {
                            new ActionChoice("★ Bước vào Chương 07 · Mở mốc thời gian AN07 (PZ09)", Ch07An07Door),
                            new ActionChoice("Đứng lại quan sát tiền sảnh LOC11", CloseModal)
                        }, CloseModal);
                });
                return;
            }

            // Already in CH07 or CH08
            Ch07An07Door();
        }
    }
}
