using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private bool ch05Pair2CalledColleague;
        private int pz07MarkerS2Offset = -1;     // -1 = lệch Bắc, 0 = khớp trục cầu thang S2, +1 = lệch Nam
        private int pz07MarkerColumnOffset = 1;  // -1 = lệch Tây, 0 = khớp trục cột Đông X=34.5, +1 = lệch Đông
        private string pz07Feedback = "";

        private void Ch05An05DirectionNote()
        {
            if (!GateService.G04(State) || !State.Happened("CH04-T06"))
            {
                ui.Caption("Cần hoàn tất đối chiếu H05 (E04 + E07) và nói chuyện với Lan tại nhà xác B1 trước.", 4.8f, true);
                return;
            }
            SaveCheckpoint(() => State.chapter == "CH04"
                ? ChapterFour.ReachAn05Handoff(transaction)
                : System.Threading.Tasks.Task.FromResult(CommitResult.Applied), () =>
            {
                ui.Show("GHI CHÚ BÀN GIAO · PHÒNG TRỰC KHU B", "Chiếc xe đẩy ở sảnh Khu B",
                    "Ngoài hành lang sảnh Khu B (tầng 2, đi qua cửa nam phòng trực sang phía tây) vẫn còn chiếc xe đẩy bệnh nhân dừng chéo từ đêm 18/11/2005.\n\n" +
                    "• Sổ bàn giao chìa khóa (E02), sổ trực ca đêm (E09) và cuộn băng họp 2003 của Lan (E06a) vẫn để nguyên tại phòng trực nếu cần đối chiếu lại.",
                    new[] { new ActionChoice("Ra sảnh Khu B tới xe bệnh nhân", CloseModal) }, CloseModal);
            });
        }

        private void Ch05An05Anchor()
        {
            if (!GateService.G04(State) || !State.Happened("CH04-T06"))
            {
                ui.Caption("Cần hoàn tất đối chiếu phiếu L-13 (E04 + E07) và lắng nghe Lan ở nhà xác B1 trước.", 5f, true);
                return;
            }

            if (State.chapter == "CH05" && State.Happened(ChapterFive.EvReturnR))
            {
                string nextHint = !State.Happened(ChapterFive.FlagOverlayAligned)
                    ? "Bước tiếp theo: xuống khu kỹ thuật tầng hầm B1 mở tủ bản vẽ, đối chiếu sơ đồ niêm yết 2005 với bản hoàn công tháng 06/2004 (E05)."
                    : !State.Has(EvidenceRegistry.SealedWallPhoto)
                        ? "Hai bản vẽ mâu thuẫn tại cửa thoát hiểm phía Đông Khu C. Hãy theo hành lang kỹ thuật ngoài dưới tầng hầm B1 kiểm chứng trực tiếp bức tường gạch năm 2004."
                        : !GateService.G05(State)
                            ? "Đã đủ cả bản vẽ hoàn công (E05) và quan sát thực địa bức tường gạch — mở tủ bản vẽ hoặc quay lại mảng tường để xác nhận mâu thuẫn và mở khóa Phòng Hành chính."
                            : "Cửa Phòng Hành chính trên tầng 3 đã mở.";
                ui.Show("XE ĐẨY BỆNH NHÂN · SẢNH KHU B", "Ký ức sơ tán đã lắng lại (6/6 bệnh nhân)",
                    "Minh đã trở về hiện trường lạnh ẩm năm 2012 bên chiếc xe đẩy cũ.\n" +
                    "• Sáu bệnh nhân Khu B đêm 18/11/2005 đều đã qua cầu thang S1 an toàn ra sân.\n\n" + nextHint,
                    new[] { new ActionChoice("Tiếp tục điều tra hiện trường", CloseModal) }, CloseModal);
                return;
            }

            SaveCheckpoint(() => ChapterFive.CommitEntryCheckpointAsync(transaction, player.Feet), () =>
            {
                int rescued = ChapterFive.RescuedCount(State);
                int nextPair = ChapterFive.ActivePairIndex(State);
                string resumeNote = rescued > 0
                    ? $"\n• Tiến độ đang giữ: đã đưa {rescued}/6 bệnh nhân qua lối sơ tán (tiếp tục từ Lượt {Mathf.Min(nextPair, 3)})."
                    : "";
                ui.Show("XE ĐẨY BỆNH NHÂN · SẢNH KHU B", "Đêm sơ tán 18/11/2005",
                    "Chiếc xe đẩy bệnh nhân dừng chéo giữa sảnh Khu B. Tay nắm lạnh ẩm, bánh cao su vẫn còn vệt tro mờ từ đêm cháy.\n" +
                    resumeNote + "\n" +
                    "Chạm vào thanh đẩy, mùi khói cũ và tiếng chuông báo cháy đêm sơ tán ba lượt bệnh nhân qua cầu thang S1 ùa về nguyên vẹn.",
                    new[]
                    {
                        new ActionChoice(rescued > 0 ? $"Tiếp tục ký ức sơ tán (Lượt {Mathf.Min(nextPair, 3)})" : "Bước vào ký ức sơ tán Khu B", Ch05EnterMemoryFromAn05),
                        new ActionChoice("Ở lại hiện trường 2012", CloseModal)
                    }, CloseModal);
            });
        }

        private void Ch05EnterMemoryFromAn05()
        {
            CloseModal();
            ch05Pair2CalledColleague = false;
            bool firstTime = !State.Happened(ChapterFive.EvEntry);
            TransitionAsync(() => ChapterFive.EnterEvacuationMemoryAsync(transaction, player.Feet), warp: true, after: () =>
            {
                orderlyAi?.SyncState(State);
                if (firstTime)
                    ui.ShowChapterCard("CHƯƠNG 05  ·  KÝ ỨC", "ĐÊM SƠ TÁN · 18/11/2005", 4.6f);
                scene.atmosphere?.From("paStatic", player.Feet + Vector3.up * 1.4f, 0.55f);
                if (Options.sfxCaptions)
                    ui.Caption("[Tiếng mưa tắt hẳn — chuông báo cháy vang đều dọc hành lang Khu B.]", 4.6f, false);
                if (!State.Happened(ChapterFive.EvPair1))
                    voice?.Speak("CH05-D01", "Đồng nghiệp", Line("CH05-D01"),
                        directionalPrefix: "[Chuông báo cháy]");
            });
        }

        private void Ch05MemoryControlModal()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M)
            {
                Ch05An05Anchor();
                return;
            }
            int rescued = ChapterFive.RescuedCount(State);
            int pair = ChapterFive.ActivePairIndex(State);
            string status = pair switch
            {
                1 => "Lượt 1/3 (0/6 bệnh nhân): tiến lại cửa hành lang Tây Khu B để mở chốt lối đi, đỡ bệnh nhân và phối hợp đồng nghiệp đẩy xe.",
                2 => "Lượt 2/3 (2/6 bệnh nhân): đi dọc hành lang Tây sang S1, gọi đồng nghiệp tại điểm hẹn A giữ cửa chắn khói rồi đẩy xe lăn qua xe vải chắn lối.",
                3 => "Lượt 3/3 (4/6 bệnh nhân): đưa hai bệnh nhân cuối xuống cầu thang S1 ra cửa xả sân ngoài và điểm danh đủ 6/6.",
                _ => "Đã đưa đủ 6/6 bệnh nhân Khu B tới điểm tập kết sân ngoài S1."
            };
            var choices = new List<ActionChoice>();
            if (pair >= 4)
                choices.Add(new ActionChoice("Gặp Giám đốc Vĩnh ngoài sân & trở về 2012", Ch05ShowVinhPraiseAndReturn));
            else
            {
                choices.Add(new ActionChoice("Tiếp tục dẫn sơ tán dọc hành lang", CloseModal));
                choices.Add(new ActionChoice("Chiếu gọn phần sơ tán còn lại (giữ trọn lời thoại)", Ch05SkipEvacuation));
            }
            choices.Add(new ActionChoice("Tạm quay về hiện trường 2012 (giữ tiến độ)", Ch05ExitMemoryEarly));
            ui.Show("KÝ ỨC SƠ TÁN KHU B · 18/11/2005", $"Đã đưa ra sân: {rescued}/6 bệnh nhân",
                status + "\n\n(Tiến độ được giữ theo từng lượt. Chọn chiếu gọn sẽ tái hiện nhanh phần còn lại mà vẫn giữ trọn lời thoại.)",
                choices.ToArray(), CloseModal);
        }

        private void Ch05MemoryPair1()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M) return;
            if (State.Happened(ChapterFive.EvPair1))
            {
                ui.Caption("Nhóm 1 (2/6 bệnh nhân) đã qua lối Khu B. Đi tiếp dọc hành lang Tây S1 tới điểm Nhóm 2.", 4.2f, true);
                return;
            }

            void ExecutePair1()
            {
                CloseModal();
                SaveCheckpoint(() => ChapterFive.CompleteEvacPairAsync(transaction, 1), () =>
                {
                    scene.atmosphere?.From("doorCreak", player.Feet + Vector3.up, 0.65f);
                    scene.atmosphere?.From("trolleyRoll", player.Feet + Vector3.up * 0.5f, 0.72f);
                    scene.atmosphere?.From("paStatic", player.Feet + Vector3.up * 2.2f, 0.58f);
                    // Record canonical Pair 1 lines + Vĩnh's PA warning (explicitly framed as a broadcast in M, NOT objective proof of a bio-leak!)
                    voice?.RecordTranscriptOnly("CH05-D01", "Đồng nghiệp", Line("CH05-D01"));
                    voice?.RecordTranscriptOnly("CH05-D02", "Bệnh nhân", Line("CH05-D02"));
                    voice?.RecordTranscriptOnly("CH05-D03", "Minh", Line("CH05-D03"));
                    voice?.Speak("CH05-D07", "Loa hành lang · Giọng Vĩnh (M)", Line("CH05-D07"),
                        directionalPrefix: "[Loa hành lang Khu B · Cảnh báo trong ký ức M]");
                    ui.Toast("NHÓM 1 HOÀN TẤT · 2/6 BỆNH NHÂN",
                        "Minh đã mở lối và phối hợp đồng nghiệp đưa 2 bệnh nhân đầu sang hành lang S1. Tiếp tục tới điểm Nhóm 2 phía nam hành lang Tây.", 6.2f);
                });
            }

            void ResetPair1Segment()
            {
                scene.atmosphere?.From("doorLatch", player.Feet + Vector3.up, 0.65f);
                ui.Caption("Cánh cửa Khu B chưa mở chốt — bánh xe khựng lại trước bậu cửa. Mở chốt trước rồi hãy đẩy.", 4.5f, true, aboveModal: true);
                Ch05MemoryPair1();
            }

            ui.Show("KÝ ỨC SƠ TÁN · LƯỢT 1/3", "Mở lối Khu B & đỡ hai bệnh nhân đầu",
                $"Đồng nghiệp: “{Line("CH05-D01")}”\n" +
                $"Bệnh nhân: “{Line("CH05-D02")}”\n" +
                $"Minh: “{Line("CH05-D03")}”\n\n" +
                "Khói loãng lùa dọc trần Khu B. Phía trên hành lang, loa thông báo vừa rè lên một nhịp trước khi giọng Giám đốc Vĩnh vang xuống.",
                new[]
                {
                    new ActionChoice("Mở chốt cửa Khu B, đỡ bệnh nhân & phối hợp đẩy xe (2/6)", ExecutePair1),
                    new ActionChoice("Đẩy xe qua cửa khi chốt vẫn đóng", ResetPair1Segment),
                    new ActionChoice("Chiếu gọn phần sơ tán còn lại (6/6)", Ch05SkipEvacuation),
                    new ActionChoice("Tạm quay về hiện trường 2012", Ch05ExitMemoryEarly),
                    new ActionChoice("Đóng", CloseModal)
                }, CloseModal);
        }

        private void Ch05MemoryPair2()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M) return;
            if (!State.Happened(ChapterFive.EvPair1))
            {
                ui.Caption("Hãy mở lối và đưa Nhóm 1 (2 bệnh nhân đầu) ra khỏi cửa Khu B trước.", 4.2f, true);
                return;
            }
            if (State.Happened(ChapterFive.EvPair2))
            {
                ui.Caption("Nhóm 2 (4/6 bệnh nhân) đã qua vật cản an toàn. Đi xuống cầu thang S1 tới cửa xả sân ngoài cho Nhóm 3.", 4.4f, true);
                return;
            }

            void CallColleaguePointA()
            {
                ch05Pair2CalledColleague = true;
                scene.atmosphere?.From("doorCreak", player.Feet + Vector3.up, 0.58f);
                ui.Caption("Điểm hẹn A: đồng nghiệp chạy tới giữ cánh cửa thông hành lang S1 — lối lách qua xe vải đã rộng mở.", 4.2f, true, aboveModal: true);
                Ch05MemoryPair2();
            }

            void PushWheelchairPair2()
            {
                if (!ch05Pair2CalledColleague)
                {
                    scene.atmosphere?.From("chairScrape", player.Feet + Vector3.up * 0.6f, 0.72f);
                    ui.Caption("Xe lăn vướng xe vải chắn hành lang vì chưa có người giữ cửa — gọi đồng nghiệp tại điểm hẹn A trước.", 4.8f, true, aboveModal: true);
                    Ch05MemoryPair2();
                    return;
                }
                CloseModal();
                SaveCheckpoint(() => ChapterFive.CompleteEvacPairAsync(transaction, 2), () =>
                {
                    ch05Pair2CalledColleague = false;
                    scene.atmosphere?.From("trolleyRoll", player.Feet + Vector3.up * 0.5f, 0.74f);
                    ui.Caption("Bệnh nhân: “Cảm ơn chú Minh... người nhà tôi đang đứng chờ ngoài sân.”", 4.6f, true);
                    ui.Toast("LƯỢT 2 HOÀN TẤT · 4/6 BỆNH NHÂN",
                        "Đã đưa thêm 2 bệnh nhân qua vật cản hành lang S1 an toàn. Tiếp tục đi hết hành lang Tây và xuống cầu thang S1 ra cửa xả sân ngoài.", 6.4f);
                });
            }

            string obstacleState = ch05Pair2CalledColleague
                ? "✓ Đồng nghiệp đang giữ cánh cửa chắn khói tại điểm hẹn A. Lối đẩy xe lăn qua xe vải đã thông."
                : "Phía trước có xe vải chắn nửa hành lang giữa dải khói dày. Cần gọi đồng nghiệp tại điểm hẹn A tới giữ cánh cửa chắn khói trước khi đẩy xe lăn qua.";

            ui.Show("KÝ ỨC SƠ TÁN · LƯỢT 2/3", "Vượt vật cản hành lang S1 & phối hợp điểm hẹn A",
                obstacleState,
                new[]
                {
                    new ActionChoice(ch05Pair2CalledColleague ? "✓ Đồng nghiệp đang giữ cửa tại điểm hẹn A" : "1. Gọi đồng nghiệp tại điểm hẹn A giữ cửa", CallColleaguePointA, !ch05Pair2CalledColleague),
                    new ActionChoice("2. Dẫn Nhóm 2 qua vật cản & đẩy xe lăn qua cửa (4/6)", PushWheelchairPair2),
                    new ActionChoice("Chiếu gọn phần sơ tán còn lại (6/6)", Ch05SkipEvacuation),
                    new ActionChoice("Tạm quay về hiện trường 2012", Ch05ExitMemoryEarly),
                    new ActionChoice("Đóng", CloseModal)
                }, CloseModal);
        }

        private void Ch05MemoryPair3Assembly()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M) return;
            if (!State.Happened(ChapterFive.EvPair2))
            {
                ui.Caption("Cần đưa Nhóm 1 và Nhóm 2 dọc hành lang Khu B — S1 trước khi chốt danh sách 6/6 ở sân ngoài.", 4.5f, true);
                return;
            }
            if (State.Happened(ChapterFive.EvPair3))
            {
                Ch05ShowVinhPraiseAndReturn();
                return;
            }

            void CompletePair3()
            {
                CloseModal();
                SaveCheckpoint(() => ChapterFive.CompleteEvacPairAsync(transaction, 3), () =>
                {
                    scene.atmosphere?.From("trolleyRoll", player.Feet + Vector3.up * 0.5f, 0.65f);
                    scene.atmosphere?.From("keyJingle", player.Feet + Vector3.up * 0.9f, 0.36f);
                    Ch05ShowVinhPraiseAndReturn();
                });
            }

            ui.Show("ĐIỂM TẬP KẾT SÂN NGOÀI S1 · LƯỢT 3/3", "Đưa hai bệnh nhân cuối ra sân & kiểm đếm 6/6",
                "Cửa xả sân ngoài của cầu thang đầu hồi S1 đang mở thông thẳng ra sân trước — tách biệt hoàn toàn với lối xuống tầng hầm B1.\n\n" +
                "• Khi xoay tay nắm mở lối cho hai bệnh nhân cuối, trong lòng bàn tay Minh vẫn siết chặt chùm chìa khóa Khu C.\n" +
                "• Bảng điểm danh Khu B chờ xác nhận đủ 6/6 bệnh nhân tại điểm tập kết.",
                new[]
                {
                    new ActionChoice("Đưa Nhóm 3 ra điểm tập kết & xác nhận bảng 6/6", CompletePair3),
                    new ActionChoice("Tạm quay về hiện trường 2012", Ch05ExitMemoryEarly),
                    new ActionChoice("Đóng", CloseModal)
                }, CloseModal);
        }

        private void Ch05SkipEvacuation()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M) return;
            CloseModal();
            SaveCheckpoint(() => ChapterFive.SkipEvacuationMemoryAsync(transaction), () =>
            {
                voice?.RecordTranscriptOnly("CH05-D01", "Đồng nghiệp", Line("CH05-D01"));
                voice?.RecordTranscriptOnly("CH05-D02", "Bệnh nhân", Line("CH05-D02"));
                voice?.RecordTranscriptOnly("CH05-D03", "Minh", Line("CH05-D03"));
                voice?.RecordTranscriptOnly("CH05-D07", "Loa hành lang · Giọng Vĩnh (M)", Line("CH05-D07"));
                Ch05ShowVinhPraiseAndReturn();
            });
        }

        private void Ch05ShowVinhPraiseAndReturn()
        {
            if (State.chapter != "CH05" || State.layer != Reality.M || !State.Happened(ChapterFive.EvPair3)) return;
            string vinhLine = LineAtBeat("CH05-D04", 1, "B05");
            voice?.Speak("CH05-D04", "Giám đốc Vĩnh", vinhLine, directionalPrefix: "[Điểm tập kết sân ngoài]", beat: "B05");

            ui.Show("ĐIỂM TẬP KẾT SÂN NGOÀI · ĐÊM 18/11/2005", "6/6 bệnh nhân Khu B đã ra tới sân",
                "• Cả sáu bệnh nhân thuộc Khu B đều đã qua cầu thang S1 an toàn ra sân trước.\n" +
                $"• Giám đốc Vĩnh bước tới, đặt tay lên vai Minh: “{vinhLine}”\n\n" +
                "Minh cúi nhìn chùm chìa khóa Khu C còn lạnh ngắt trong lòng bàn tay. Đưa đủ sáu người ở Khu B ra ngoài là việc anh đã làm thật — nhưng ngoài sân sáng đèn cứu hỏa không một ai nhắc đến cánh cửa đóng kín dưới tầng hầm.",
                new[]
                {
                    new ActionChoice("Trở về xe bệnh nhân ở hiện trường 2012", Ch05FinishReturnToReal)
                }, Ch05FinishReturnToReal);
        }

        private void Ch05FinishReturnToReal()
        {
            voice?.StopCurrent();
            CloseModal();
            TransitionAsync(() => ChapterFive.FinishEvacuationReturnAsync(transaction, player.Feet), warp: true, after: () =>
            {
                orderlyAi?.SyncState(State);
                ui.Toast("TRỞ VỀ HIỆN TRƯỜNG · 2012",
                    "Tiếng chuông báo cháy tắt lịm, mưa đêm trở lại. Cửa xả S1 khép sau tấm lưới sắt cũ. Hãy xuống khu kỹ thuật tầng hầm B1 tìm tủ bản vẽ hoàn công.", 6.8f);
            });
        }

        private void Ch05ExitMemoryEarly()
        {
            voice?.StopCurrent();
            CloseModal();
            TransitionAsync(() => ChapterFive.ExitEvacuationEarlyToRealAsync(transaction, player.Feet), warp: true, after: () =>
            {
                orderlyAi?.SyncState(State);
                ui.Caption($"Đã quay lại hiện trường 2012 ({ChapterFive.RescuedCount(State)}/6 đã lưu). Chạm lại chiếc xe đẩy để tiếp tục.", 4.8f, true);
            });
        }

        // ==================== PHASE D: TASK013-B — PZ07 ARCHITECTURAL INVESTIGATION ====================

        private void Ch05BlueprintsLoc09()
        {
            if (State.chapter != "CH05" || State.layer != Reality.R)
            {
                ui.Caption("Tủ bản vẽ kỹ thuật B1 thuộc mạch điều tra kiến trúc của Chương 05 (hiện trường R).", 4.2f, true);
                return;
            }
            if (!State.Happened(ChapterFive.EvReturnR))
            {
                ui.Caption("Cần hoàn tất ký ức sơ tán tại xe bệnh nhân AN05 (Khu B, tầng 2) trước khi đối chiếu bản vẽ B1.", 4.6f, true);
                return;
            }

            bool firstAcquire = !State.Has(EvidenceRegistry.AsBuilt2004);
            SaveCheckpoint(() => ChapterFive.AcquireBlueprintsAtLoc09Async(transaction), () =>
            {
                if (firstAcquire)
                    PresentLine("CH05-D05");
                ShowCh05BlueprintCabinetModal();
            });
        }

        private void ShowCh05BlueprintCabinetModal()
        {
            blueprintTable3D?.Close();
            bool aligned = State.Happened(ChapterFive.FlagOverlayAligned);
            bool hasE05b = State.Has(EvidenceRegistry.SealedWallPhoto);
            bool g05 = GateService.G05(State);

            var body = new StringBuilder();
            body.AppendLine("Trên bàn kỹ thuật tầng hầm B1 có hai bản vẽ khác niên đại của cùng khu bán hầm:");
            body.AppendLine("1. Sơ đồ thoát hiểm niêm yết bảng trực năm 2005: vẫn vẽ cửa thoát hiểm phía Đông Khu C mở thẳng ra sân trũng.");
            body.AppendLine("2. Bản vẽ hoàn công cải tạo B1 tháng 06/2004 (E05 · ký duyệt Giám đốc Phạm Đức Vĩnh): xây gạch đặc 220 mm, trát vữa hai mặt bít vĩnh viễn cửa Đông, tháo khung và tay nắm theo yêu cầu cô lập của đơn vị tài trợ Chương trình B1.");
            body.AppendLine();
            body.AppendLine($"• Đối chiếu chồng bản vẽ: {(aligned ? "✓ ĐÃ CĂN KHỚP HAI MỐC KIẾN TRÚC" : "Chưa căn khớp (cần chồng theo mốc cầu thang S2 & trục cột Đông)")}");
            body.AppendLine($"• Kiểm chứng thực địa mảng tường 2004: {(hasE05b ? "✓ ĐÃ XÁC NHẬN TƯỜNG XÂY BÍT NĂM 2004" : "Chưa kiểm chứng trực tiếp ngoài hào kỹ thuật")}");
            if (aligned && !hasE05b)
                body.AppendLine("\nLƯU Ý: Chỉ chồng bản vẽ trên giấy chưa đủ để khẳng định tình trạng thực tế. Hãy theo lối Đông tầng hầm ra hành lang kỹ thuật ngoài để kiểm chứng trực tiếp mảng tường gạch.");
            else if (g05)
                body.AppendLine("\n✓ Đã đối chiếu đủ bản hoàn công 2004 và dấu tường xây bít thực địa. Cửa Phòng Hành chính trên tầng 3 đã mở.");

            var choices = new List<ActionChoice>
            {
                new("Xem Sơ đồ niêm yết 2005", () =>
                    InspectCh05Document("Doc_Ch05_PostedMap2005", "SƠ ĐỒ NIÊM YẾT 2005",
                        "Bản sơ đồ lưu hành năm 2005 vẫn vẽ cửa thoát hiểm phía Đông Khu C dẫn ra sân trũng -1,90 m.\nHai mốc chuẩn: Mốc 1 (Trục cầu thang S2) và Mốc 2 (Trục cột Đông).",
                        ShowCh05BlueprintCabinetModal)),
                new("Xem Bản vẽ hoàn công 06/2004", () =>
                    InspectCh05Document("Doc_Ch05_AsBuilt2004_E05", "BẢN HOÀN CÔNG 06/2004",
                        "Hồ sơ hoàn công ngày 14/06/2004 do Giám đốc Phạm Đức Vĩnh phê duyệt:\n• Xây gạch đặc 220 mm, trát vữa hai mặt bít vĩnh viễn lối thoát Đông, tháo bỏ tay nắm và khung.\n• Lý do ghi trong khung tên: Theo yêu cầu của đơn vị tài trợ Chương trình B1 — đảm bảo cô lập tuyệt đối, ngăn đối tượng điều trị rời khỏi buồng thực nghiệm trong trạng thái mất định hướng.",
                        ShowCh05BlueprintCabinetModal)),
                new(aligned ? "Xem lại bàn căn chồng bản vẽ ✓" : "Căn chồng hai bản vẽ theo 2 mốc kiến trúc", OpenCh05Pz07Overlay)
            };
            if (ChapterFive.CanVerifyH03(State) && !g05)
                choices.Add(new ActionChoice("★ Xác nhận mâu thuẫn & mở khóa Phòng Hành chính", Ch05ConfirmH03AndG05));
            choices.Add(new ActionChoice("Rời tủ bản vẽ", CloseModal));

            ui.Show("TỦ BẢN VẼ TẦNG HẦM B1", "Bản vẽ hoàn công & Sơ đồ 2005",
                body.ToString().TrimEnd(), choices.ToArray(), CloseModal, Image("Doc_Ch05_AsBuilt2004_E05"));
        }

        private void InspectCh05Document(string imageId, string title, string copy, Action onBack)
        {
            var tex = Image(imageId);
            scene.atmosphere?.From("paper", player.Feet + Vector3.up, 0.55f);
            void ShowLargeDoc()
            {
                inspector?.Close();
                ui.Show("BẢN VẼ KỸ THUẬT B1 · CHỮ LỚN", title, copy,
                    new[] { new ActionChoice("Quay lại tủ bản vẽ", onBack) }, onBack, tex, largePrint: true);
            }
            if (tex != null && inspector != null && qaFolder == null)
            {
                inspector.Open(null, tex, (float)tex.width / Mathf.Max(1, tex.height), ActiveVolume(), observationId: imageId, standaloneCenter: true);
                ui.ShowStandaloneOverlay(
                    "Kéo xoay · Cuộn thu phóng · L chữ lớn · Esc quay lại",
                    () => { inspector.Close(); onBack(); },
                    onClose: () => inspector.Close(),
                    microChips: new[]
                    {
                        new ActionChoice("Chữ lớn [L]", ShowLargeDoc),
                        new ActionChoice("Quay lại [Esc]", () => { inspector.Close(); onBack(); })
                    },
                    onLargePrintKey: ShowLargeDoc);
                return;
            }
            ShowLargeDoc();
        }

        private void OpenCh05Pz07Overlay()
        {
            if (State.Happened(ChapterFive.FlagOverlayAligned))
            {
                pz07MarkerS2Offset = 0;
                pz07MarkerColumnOffset = 0;
            }
            DrawPz07OverlayModal();
        }

        private void DrawPz07OverlayModal()
        {
            bool aligned = State.Happened(ChapterFive.FlagOverlayAligned);
            bool s2Ok = pz07MarkerS2Offset == 0;
            bool colOk = pz07MarkerColumnOffset == 0;
            string s2Label = pz07MarkerS2Offset < 0 ? "Lệch Bắc (+1,8 m)" : pz07MarkerS2Offset > 0 ? "Lệch Nam (-1,8 m)" : "✓ KHỚP TRỤC CẦU THANG S2";
            string colLabel = pz07MarkerColumnOffset < 0 ? "Lệch Tây (-1,5 m)" : pz07MarkerColumnOffset > 0 ? "Lệch Đông (+1,5 m)" : "✓ KHỚP TRỤC CỘT ĐÔNG";

            var sb = new StringBuilder();
            sb.AppendLine("Đặt Sơ đồ niêm yết 2005 chồng lên Bản vẽ hoàn công tháng 06/2004 (E05) theo hai mốc kết cấu cố định:");
            sb.AppendLine($"• Mốc 1 (Trục cầu thang S2): {s2Label}");
            sb.AppendLine($"• Mốc 2 (Hệ cột trục Đông): {colLabel}");
            if (!string.IsNullOrEmpty(pz07Feedback))
                sb.AppendLine("\n" + pz07Feedback);
            if (!aligned && PuzzleService.ShouldShowFieldHint(State, ChapterFive.PuzzleOverlay))
                sb.AppendLine("\nGợi ý: Chỉnh đồng thời Mốc 1 về đúng Trục cầu thang S2 và Mốc 2 về đúng Trục cột Đông, rồi bấm Kiểm tra chồng bản vẽ.");
            if (aligned)
            {
                sb.AppendLine("\n✓ KẾT QUẢ CHỒNG BẢN VẼ · CỬA THOÁT HIỂM ĐÔNG KHU C:");
                sb.AppendLine("Sơ đồ niêm yết năm 2005 vẫn vẽ lối thoát hiểm phía Đông mở ra sân trũng — nhưng Bản hoàn công 06/2004 (E05) ghi rõ lối này đã bị xây gạch đặc 220 mm bít vĩnh viễn theo lệnh Giám đốc Vĩnh.");
                sb.AppendLine(State.Has(EvidenceRegistry.SealedWallPhoto)
                    ? "\n✓ Đã đối chiếu đủ cả bản vẽ hoàn công 2004 và mảng tường xây bít thực địa."
                    : "\n• Cần ra hiện trường xác minh: đi theo cửa Đông tầng hầm qua tiền sảnh Khu C ra hành lang kỹ thuật ngoài để kiểm chứng trực tiếp bức tường gạch.");
            }

            void AdjustS2()
            {
                if (State.Happened(ChapterFive.FlagOverlayAligned)) return;
                pz07MarkerS2Offset = pz07MarkerS2Offset < 0 ? 0 : pz07MarkerS2Offset == 0 ? 1 : -1;
                pz07Feedback = "";
                scene.atmosphere?.From("paperFlip", player.Feet + Vector3.up, 0.45f);
                DrawPz07OverlayModal();
            }

            void AdjustCol()
            {
                if (State.Happened(ChapterFive.FlagOverlayAligned)) return;
                pz07MarkerColumnOffset = pz07MarkerColumnOffset > 0 ? 0 : pz07MarkerColumnOffset == 0 ? -1 : 1;
                pz07Feedback = "";
                scene.atmosphere?.From("paperFlip", player.Feet + Vector3.up, 0.45f);
                DrawPz07OverlayModal();
            }

            var choices = new List<ActionChoice>();
            if (!aligned)
            {
                choices.Add(new ActionChoice("Điều chỉnh Mốc 1 · Trục cầu thang S2", AdjustS2));
                choices.Add(new ActionChoice("Điều chỉnh Mốc 2 · Trục cột Đông", AdjustCol));
                choices.Add(new ActionChoice("Kiểm tra chồng bản vẽ", () =>
                {
                    SaveCheckpoint(() => ChapterFive.AttemptPz07OverlayAsync(transaction, s2Ok, colOk), () =>
                    {
                        if (State.Happened(ChapterFive.FlagOverlayAligned))
                        {
                            pz07Feedback = "Hai mốc kết cấu đã ăn khớp tuyệt đối. Điểm mâu thuẫn hiện rõ tại ô cửa thoát hiểm phía Đông Khu C.";
                            scene.atmosphere?.From("clipSnap", player.Feet + Vector3.up, 0.65f);
                            ui.Toast("BẢN VẼ ĐÃ CĂN KHỚP · CẦN KIỂM CHỨNG THỰC ĐỊA",
                                "Bản hoàn công 2004 cho thấy cửa Đông Khu C đã bị xây bít — ra hành lang kỹ thuật ngoài kiểm chứng bức tường gạch.", 6.5f);
                        }
                        else
                        {
                            string err = !s2Ok && !colOk
                                ? "Cả Mốc 1 (Trục cầu thang S2) và Mốc 2 (Trục cột Đông) đều đang lệch khỏi lưới bản hoàn công."
                                : !s2Ok
                                    ? "Mốc 1 (Trục cầu thang S2) chưa trùng khớp với bản hoàn công."
                                    : "Mốc 2 (Hệ cột trục Đông) chưa trùng khớp với bản hoàn công.";
                            pz07Feedback = "Chưa khớp mốc: " + err;
                            scene.atmosphere?.From("doorLatch", player.Feet + Vector3.up, 0.50f);
                        }
                        DrawPz07OverlayModal();
                    });
                }));
            }
            else if (ChapterFive.CanVerifyH03(State) && !GateService.G05(State))
            {
                choices.Add(new ActionChoice("★ Xác nhận tường xây bít & mở khóa Phòng Hành chính", Ch05ConfirmH03AndG05));
            }
            choices.Add(new ActionChoice("Quay lại tủ bản vẽ", ShowCh05BlueprintCabinetModal));
            choices.Add(new ActionChoice("Đóng", CloseModal));

            if (blueprintTable3D != null)
            {
                blueprintTable3D.Open(
                    Image("Doc_Ch05_AsBuilt2004_E05"),
                    Image("Doc_Ch05_PostedMap2005"),
                    pz07MarkerS2Offset,
                    pz07MarkerColumnOffset,
                    aligned,
                    ActiveVolume(),
                    AdjustS2,
                    AdjustCol);
                ui.ShowInspectSidebar("BÀN ĐỐI CHIẾU BẢN VẼ · TẦNG HẦM B1", "Chồng Sơ đồ 2005 lên Bản hoàn công 2004",
                    sb.ToString().TrimEnd(), choices.ToArray(), ShowCh05BlueprintCabinetModal,
                    onClose: () => blueprintTable3D?.Close(),
                    inspectHint: "Nhấp trực tiếp vào 2 chốt mốc 3D trên bàn bản vẽ để trượt giấy can 2005 hoặc dùng bảng phải");
                return;
            }

            ui.Show("BÀN ĐỐI CHIẾU BẢN VẼ · TẦNG HẦM B1", "Chồng Sơ đồ 2005 lên Bản hoàn công 2004",
                sb.ToString().TrimEnd(), choices.ToArray(), ShowCh05BlueprintCabinetModal,
                Image(aligned ? "Doc_Ch05_AsBuilt2004_E05" : "Doc_Ch05_PostedMap2005"));
        }

        private void Ch05OptionalValveLoc09()
        {
            if (State.chapter != "CH05" || State.layer != Reality.R)
            {
                ui.Caption("Cụm van bồn chứa dung môi kỹ thuật thuộc khoang LOC09.", 3.6f, true);
                return;
            }
            if (!State.Happened(ChapterFive.EvReturnR))
            {
                ui.Caption("Kiểm tra xe bệnh nhân AN05 ở Khu B trước khi điều tra hiện trường kỹ thuật B1.", 4.2f, true);
                return;
            }

            SaveCheckpoint(() => ChapterFive.ObserveOptionalValveAsync(transaction), () =>
            {
                bool hasNewspaper = State.Happened(E10aParts.PublicReportSummary);
                bool hasE09 = State.Has(EvidenceRegistry.DutyLog);
                string e09Note = hasE09
                    ? "• Đối chiếu Sổ trực ca đêm E09 (02:58 báo cháy khu kỹ thuật B1, ghi nhận mùi dung môi lạ): vết cạy cơ học này khiến kết luận chập điện càng khó đứng vững."
                    : "• Có thể quay lại Phòng trực tầng 2 đối chiếu thêm mục 02:58 ghi mùi dung môi lạ trong Sổ trực E09.";

                var choices = new List<ActionChoice>();
                string closingBlock;
                if (hasNewspaper)
                {
                    // Core v3.6.2 (DEC-V36-CH01-01 / Phase 3): CH05-D08 requires ValveSabotageFound + E10a.Part.publicReportSummary (no E09 guard, INNER_SUB_SILENT, 0 VO).
                    string line = LineAtBeat("CH05-D08", 1, "B06");
                    PresentLine("CH05-D08", 1, "B06");
                    closingBlock = $"Minh · “{line}”";
                }
                else
                {
                    closingBlock = "• Minh chưa đọc lại mẩu báo công khai 19/11/2005 trong phong bì mang theo, nên chưa có mốc đối chiếu với kết luận vụ cháy ban đầu.";
                    if (InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope))
                    {
                        choices.Add(new ActionChoice("Mở phong bì xem lại mẩu báo 2005", () =>
                        {
                            CloseModal();
                            OpenPhysicalEnvelope3D(returnToBackpack: false);
                        }));
                    }
                }
                choices.Add(new ActionChoice("Ghi nhận nghi vấn & quay lại hầm kỹ thuật", CloseModal));

                ui.Show("BUỒNG BƠM & KHO KỸ THUẬT · TẦNG HẦM B1", "Van bồn chứa dung môi AS-05 & tấm chắn gió",
                    "Trên ổ khóa đồng thau rỉ sẫm của van xả bồn dung môi có vết cắt/cạy cơ học đã cũ và ám muội lâu năm. Ngay phía trên, một chốt kim loại gỉ đang chèn mở tấm chắn gió hướng về ống thông khí sang Khu C.\n\n" +
                    e09Note + "\n" +
                    "Dấu vết đủ dấy lên nghi vấn về nguồn phát cháy đêm ấy, nhưng chỉ từ ổ khóa gỉ này vẫn chưa thể kết luận ai đã chạm vào van hay ngọn lửa khởi phát từ đâu.\n\n" +
                    closingBlock,
                    choices.ToArray(), CloseModal);
            });
        }

        private void Ch05SealedWallE05b()
        {
            if (State.chapter != "CH05" || State.layer != Reality.R)
            {
                ui.Caption("Mảng tường gạch xây kín phía ngoài vách Đông Khu C — hoàn toàn đặc, không có lối mở.", 4.2f, true);
                return;
            }
            if (!State.Happened(ChapterFive.EvReturnR))
            {
                ui.Caption("Mảng gạch xây bít cũ trên tường Đông Khu C. Cần kiểm tra điểm neo AN05 ở Khu B trước.", 4.4f, true);
                return;
            }

            SaveCheckpoint(() => ChapterFive.ObserveSealedWallE05bAsync(transaction), () =>
            {
                horrorDirector?.TriggerEmotionalStillness("EMPATHY_CH05_SEALED_WALL_E05B", 9.0f, playSorrowResonance: true);
                string line = LineAtBeat("CH05-D06", 1, "B07");
                PresentLine("CH05-D06", 1, "B07");
                bool aligned = State.Happened(ChapterFive.FlagOverlayAligned);
                bool g05 = GateService.G05(State);
                var choices = new List<ActionChoice>();
                if (ChapterFive.CanVerifyH03(State) && !g05)
                    choices.Add(new ActionChoice("★ Xác nhận tường xây bít & mở khóa Phòng Hành chính", Ch05ConfirmH03AndG05));
                choices.Add(new ActionChoice("Quay lại hành lang kỹ thuật", CloseModal));

                string verdict = g05
                    ? "✓ Đã xác nhận mâu thuẫn giữa bản vẽ hoàn công 2004 và sơ đồ 2005. Cửa Phòng Hành chính trên tầng 3 đã mở."
                    : aligned
                        ? "✓ Đã có đủ cả Bản hoàn công 06/2004 (E05) lẫn dấu tường xây bít thực địa. Có thể xác nhận ngay để mở khóa Phòng Hành chính."
                        : "• Đã ghi nhận mảng tường xây bít thực địa — cần quay lại tủ bản vẽ kỹ thuật B1 căn chồng Sơ đồ 2005 với Bản hoàn công 06/2004 (E05) để đủ cơ sở mở Phòng Hành chính.";

                ui.Show("HÀNH LANG KỸ THUẬT NGOÀI · TẦNG HẦM B1", "Cửa thoát hiểm Đông bị xây bít từ năm 2004",
                    "Ô cửa thoát hiểm phía Đông Khu C bị xây kín hoàn toàn bằng gạch đặc 220 mm và lớp vữa xi măng đã phong hóa; khung sắt và tay nắm bị tháo bỏ từ trước vụ cháy. Bậc bê tông cũ dẫn cụt vào tường đặc — không hề có khe hở hay lối thoát nào phía sau.\n\n" +
                    $"Minh · “{line}”\n\n" + verdict,
                    choices.ToArray(), CloseModal);
            });
        }

        private void Ch05ConfirmH03AndG05()
        {
            if (!ChapterFive.CanVerifyH03(State))
            {
                ui.Caption("Cần đối chiếu đủ cả bản hoàn công 06/2004 (E05) tại tủ bản vẽ B1 lẫn mảng tường xây bít thực địa phía ngoài Khu C.", 5f, true, aboveModal: true);
                return;
            }
            CloseModal();
            SaveCheckpoint(() => ChapterFive.VerifyH03AndOpenG05Async(transaction), () =>
            {
                scene.atmosphere?.From("doorCreak", player.Feet + Vector3.up, 0.72f);
                orderlyAi?.SyncState(State);
                ui.Toast("ĐỐI CHIẾU HOÀN TẤT · PHÒNG HÀNH CHÍNH ĐÃ MỞ",
                    "Lối thoát hiểm phía Đông Khu C đã bị xây bít từ 06/2004. Quay lên cầu thang S2 → tầng 3 tới Phòng Hành chính.", 7.2f);
            });
        }

        // ==================== PHASE E: TASK013-C — LOC08 THRESHOLD & CH05 -> CH06 HANDOFF ====================

        private void Ch05Loc08GatePrompt()
        {
            if (GateService.G05(State))
            {
                ui.Caption("Cửa Phòng Hành chính / Giám đốc đã mở.", 3.5f, true);
                return;
            }
            ui.Caption("Cửa Phòng Hành chính đang khóa. Cần hoàn tất đối chiếu bản vẽ hoàn công 06/2004 ở tầng hầm B1 và kiểm chứng bức tường xây bít ngoài Khu C.", 5.2f, true);
        }

        internal string BuildCaseReflectionDossier()
        {
            var sb = new StringBuilder();
            string initialBranch = State.f101.firstDecision switch
            {
                FormStatus.Affirmed => "Xác nhận báo cáo 0 người",
                FormStatus.Unverified => "Ghi chưa đủ cơ sở xác minh",
                FormStatus.Refuted => "Phản bác phiếu bàn giao",
                _ => "Chưa ký"
            };
            string finalBranch = State.f101.current switch
            {
                FormStatus.Affirmed => "Xác nhận báo cáo 0 người",
                FormStatus.Unverified => "Ghi chưa đủ cơ sở xác minh",
                FormStatus.Refuted => "Phản bác phiếu bàn giao",
                _ => "Chưa ký"
            };
            string f101Mirror = State.f101.revision > 1
                ? $"Lần đầu Minh ký: {initialBranch}. Sau đó anh đã quay lại sửa tờ phiếu ({State.f101.revision} lần) thành: {finalBranch}. Tờ giấy hành chính có thể gạch đi viết lại, nhưng ký ức về lần ký đầu tiên vẫn còn đó."
                : $"Minh giữ nguyên chữ ký ban đầu trên phiếu F101: {finalBranch}. Một dòng mực đủ để biến một buồng bệnh đang có người thành con số không trên sổ sách.";

            // Canonical Core v3.6.2 evidence check (E03 Lan's 12-code ledger, E11 Bé An C01 keepsakes/transfer, E02/E09 duty logs, E06a 2003 meeting tape, E04/E07 morgue recovery L-13)
            int coreFileCount = 0;
            if (State.Has(EvidenceRegistry.PatientRegister)) coreFileCount++;
            if (State.Has(EvidenceRegistry.Wristband) || State.Has(EvidenceRegistry.Transfer)) coreFileCount++;
            if (State.Has(EvidenceRegistry.DutyOrders) || State.Has(EvidenceRegistry.DutyLog)) coreFileCount++;
            if (State.Has(EvidenceRegistry.MeetingTape)) coreFileCount++;
            if (State.Has(EvidenceRegistry.MorgueRegister) && State.Has(EvidenceRegistry.LanRecovery)) coreFileCount++;

            int traceTotal = WorldStorytellingSystem.Traces.Length;
            int traceFound = 0;
            bool sawWatch = false, sawCoatHook = false, sawChalk = false, sawSlippers = false, sawSeeds = false;
            foreach (var tr in WorldStorytellingSystem.Traces)
            {
                if (!State.Happened(tr.Id)) continue;
                traceFound++;
                if (tr.Id == "ENV_LOC06_C07_FAST_WATCH") sawWatch = true;
                else if (tr.Id == "ENV_LOC06_MINH_COAT_HOOK") sawCoatHook = true;
                else if (tr.Id == "ENV_LOC10_MORGUE_DRAWER_N04") sawChalk = true;
                else if (tr.Id == "ENV_LOC07_C05_SLIPPER_TAG") sawSlippers = true;
                else if (tr.Id == "ENV_LOC05_C09_SEEDS") sawSeeds = true;
            }

            sb.AppendLine("Đêm 17/11/2012 — Đứng trước ngưỡng cửa Phòng Hành chính tầng 3, tiếng mưa ngoài sân An Sinh như lùi lại sau một lớp kính dày.");
            sb.AppendLine();
            sb.AppendLine("I. CHỮ KÝ CỦA MINH TRÊN PHIẾU F101");
            sb.AppendLine("• " + f101Mirror);
            sb.AppendLine();
            sb.AppendLine("II. NHỮNG CON NGƯỜI PHÍA SAU CON SỐ HỒ SƠ");
            sb.AppendLine($"• Hồ sơ đã đối chiếu trong sổ trực: {coreFileCount}/5 nhóm chứng cứ cốt lõi (Sổ 12 mã E03 · Di vật & phiếu chuyển Bé An C01 tại Giường 4 Phòng 101 · Sổ trực & giao chìa E02/E09 · Băng họp 2003 của Lan E06a · Biên bản 13 thi thể & phiếu L-13 E04/E07).");
            sb.AppendLine("• Mã bệnh nhân C12 (ngăn đồ trống · tầng 3): Chiếc hộp cá nhân mã C12 trong kho hồ sơ trống trơn, đáy hộp chỉ hằn vết gỉ hình chìa khóa và tờ giấy để trắng tên. Khác với Giường 4 Phòng 101 đã lần ra Bé An (C01), Minh chưa thể — và không được phép — điền hộ tên cho một thiếu niên mà sổ sách đã cố xóa.");
            sb.AppendLine();
            sb.AppendLine($"III. NHỮNG DẤU VẾT THẦM LẶNG MINH ĐÃ DỪNG LẠI NHÌN ({traceFound}/{traceTotal})");
            if (sawCoatHook) sb.AppendLine("• Chiếc móc áo trực mang nhãn «BS.TT N.H.M» vẫn còn treo nửa khoen chìa khóa đồng bị bẻ gãy trong phòng trực tầng 2 — nhắc rằng chính anh từng đứng ca đêm năm ấy.");
            if (sawWatch) sb.AppendLine("• Chiếc đồng hồ đeo tay vỡ mặt của Ông Sơn (C07) dừng ở 03:22 với mảnh giấy «Chỉnh nhanh 5 phút» — lệch hẳn mốc 03:17 tròn trĩnh trên biên bản.");
            if (sawChalk) sb.AppendLine("• Dòng phấn mờ «Nhập lưu: 14/11/05» trên mặt thép ngăn lạnh N-04 nhà xác — sớm hơn đêm hỏa hoạn bốn ngày, trùng nhãn mục #12 chưa rõ danh tính.");
            if (sawSlippers) sb.AppendLine("• Đôi dép trẻ em buộc sợi chỉ xanh của Mẹ Hạnh (C05) vẫn xếp ngay ngắn quay mũi về cùng một phía trong kho tầng 3.");
            if (sawSeeds) sb.AppendLine("• Hai gói hạt cải giấy báo của Bà Sáu (C09) chia đều bên bậu cửa sổ Khu B — một nửa gửi lại cho người ngoài mang về gieo.");
            if (traceFound == 0) sb.AppendLine("• Minh đã đi thẳng qua các hành lang tìm câu trả lời lớn — vẫn còn những kỷ vật lặng lẽ nằm lại quanh các buồng bệnh chờ anh quay lại nhìn kỹ hơn.");
            sb.AppendLine(State.Happened(ChapterFive.FlagValveSabotage)
                ? "• Cụm van dung môi AS-05 & tấm chắn gió bị chèn mở dưới tầng hầm B1: dấu vết cơ học đã được ghi nhận cùng sổ trực 02:58 — nhưng chứng cứ mới dừng ở nghi vấn, chưa kết luận thủ phạm."
                : "• Cụm van bồn dung môi kỹ thuật dưới tầng hầm B1: vẫn còn nguyên dấu vết cơ học có thể kiểm tra lại nếu Minh quay xuống.");
            sb.AppendLine();
            sb.AppendLine("IV. NGƯỠNG CỬA PHÒNG HÀNH CHÍNH");
            sb.AppendLine("• Sáu bệnh nhân Khu B đã qua cầu thang S1 an toàn nhờ bàn tay Minh đêm năm 2005 — nhưng bức tường gạch đặc 220 mm bịt kín cửa Đông Khu C từ tháng 06/2004 (E05 / E05b) đã dồn câu hỏi nặng nhất về cánh cửa Phòng Hành chính ngay trước mắt.");
            sb.AppendLine("• Trong lòng bàn tay Minh vẫn còn nguyên cảm giác lạnh của chùm chìa khóa Khu C. Phía sau cánh cửa này là những trang báo cáo cuối cùng của bệnh viện An Sinh đang chờ được mở.");
            return sb.ToString().TrimEnd();
        }

        private void ShowCaseReflectionScreen(Action onBack)
        {
            scene?.atmosphere?.SetFinaleRepriseOverride(true);
            ui.Show("HỒ SƠ CA TRỰC  ·  DƯ ÂM ĐÊM AN SINH", "Những gì còn ở lại sau cánh cửa Phòng 101",
                BuildCaseReflectionDossier(),
                new[]
                {
                    new ActionChoice("Quay lại ngưỡng cửa Phòng Hành chính", onBack),
                    new ActionChoice("Ở lại kiểm tra tầng 3", () => { scene?.atmosphere?.SetFinaleRepriseOverride(false); CloseModal(); }),
                    new ActionChoice("Về màn hình đầu", () => { scene?.atmosphere?.SetFinaleRepriseOverride(false); MainMenu(); })
                }, onBack);
        }

        private void Ch05HandoffLoc08()
        {
            if (State.chapter != "CH05" || !GateService.G05(State))
            {
                Ch05Loc08GatePrompt();
                return;
            }
            SaveCheckpoint(() => ChapterFive.CommitCh05HandoffAsync(transaction, player.Feet), () =>
            {
                scene?.atmosphere?.SetFinaleRepriseOverride(true);
                string valveStatus = State.Happened(ChapterFive.FlagValveSabotage)
                    ? "Đã ghi nhận dấu cạy trên van bồn dung môi AS-05 & tấm chắn gió tầng hầm B1 (còn bỏ ngỏ thủ phạm)."
                    : "Cụm van dung môi dưới tầng hầm B1 chưa kiểm tra (có thể quay lại bất cứ lúc nào).";
                void LeaveHandoff(Action next)
                {
                    scene?.atmosphere?.SetFinaleRepriseOverride(false);
                    next?.Invoke();
                }
                ui.Show("PHÒNG HÀNH CHÍNH · TẦNG 3", "Ngưỡng cửa những trang hồ sơ cuối",
                    "Chốt khóa cánh cửa Phòng Hành chính vừa mở ra sau khi Minh đối chiếu xong bản vẽ hoàn công tháng 06/2004 và mảng tường xây bít ngoài Khu C.\n\n" +
                    "• Ký ức đêm 18/11/2005: 6/6 bệnh nhân Khu B đã qua cầu thang S1 an toàn ra sân trước.\n" +
                    "• Đối chiếu kiến trúc tầng hầm B1: lối thoát hiểm phía Đông Khu C bị xây gạch đặc 220 mm bít kín từ năm 2004 (E05 / E05b).\n" +
                    $"• {valveStatus}\n\n" +
                    "Trên bàn Giám đốc lúc này đã lộ ra chiếc hộp giấy niêm phong của ông Bảy (AN06) — bước sang Chương 06 để đối chiếu phần báo cáo cuối cùng của đêm 18/11/2005.",
                    new[]
                    {
                        new ActionChoice("★ Bước vào Chương 06 · Mở hộp kiểm kê của ông Bảy (AN06)", () => LeaveHandoff(EnterChapterSixFromLoc08)),
                        new ActionChoice("Đọc Hồ sơ Dư âm Ca trực (Dấu vết của Minh)", () => ShowCaseReflectionScreen(Ch05HandoffLoc08)),
                        new ActionChoice("Kiểm lại phong bì & điện thoại trên bàn", () => LeaveHandoff(InteractLoc08RecoveryDesk)),
                        new ActionChoice("Ở lại kiểm tra tầng 3", () => LeaveHandoff(CloseModal)),
                        new ActionChoice("Về màn hình đầu", () => LeaveHandoff(MainMenu))
                    }, () => LeaveHandoff(CloseModal));
            });
        }
    }
}
