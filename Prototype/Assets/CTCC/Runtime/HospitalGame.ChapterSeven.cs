using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// CH07 Runtime Flow (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01):
    /// - AN07 PZ09: 6-card chronological timeline starting at 02:58 (excludes 02:50; zero dependency on E08).
    /// - B03 Memory M: 3-segment Minh POV at LOC11 glass window (03:09-03:12 / ~03:25 erased key-freeze + 04:15 / 07:40 Vinh),
    ///   with full Skip parity saving complete non-exportable E08 transcript in events[]/transcript[] (NEVER R evidence[]).
    /// - B04 PT04: Tarnished Mirror reflection reveals Gatekeeper = 2005 Minh.
    /// - B05-B07 PZ10: Hero 3D DiegeticMirrorConfrontation3D + separate Confrontation Sidebar (5 rounds R1..R5, 5-bit autosave,
    ///   zero timer, zero Hunter lethality, 2-strike hint, 4-strike link helper).
    /// - B08 Symbolic Key -> opens G07 & physically unlocks LOC12 Wing C door for CH08.
    /// </summary>
    public sealed partial class HospitalGame
    {
        private int[] pz09DraftOrder;
        private string pz10SelectedA;
        private string pz10SelectedB;
        private int ch07MemorySegment;

        private void EnsurePz09Draft()
        {
            if (pz09DraftOrder == null || pz09DraftOrder.Length != ChapterSeven.Pz09Cards.Length)
                pz09DraftOrder = (int[])ChapterSeven.Pz09InitialOrder.Clone();
        }

        private void Ch07An07Door()
        {
            if (State.chapter == "CH06" && GateService.G06(State))
            {
                if (!State.Happened(ChapterSix.EvG06Opened))
                {
                    Ch06GateG06AtLoc11();
                    return;
                }
                SaveCheckpoint(() => ChapterSeven.EnterChapterSevenAsync(transaction, player.Feet), Ch07An07Door);
                return;
            }
            if (State.chapter == "CH08" || GateService.G07(State))
            {
                ui.Show("CỬA KHU C ĐÃ MỞ (G07)", "Lối vào phòng 12 giường LOC12 đã thông",
                    "Chiếc chốt cuối cùng đã mở. Bạn có thể đi thẳng qua khung cửa phía Đông vào Khu C (LOC12) để bước vào Chương 08.",
                    new[]
                    {
                        new ActionChoice("Bước vào Khu C · Chương 08 (LOC12)", Ch08EnterOrWalk),
                        new ActionChoice("Đóng", CloseModal)
                    }, CloseModal);
                return;
            }
            if (State.chapter != "CH07")
            {
                Ch06GateG06AtLoc11();
                return;
            }

            if (!State.Happened(ChapterSeven.EvPz09Solved))
            {
                Ch07OpenPz09Timeline();
                return;
            }
            if (!State.Happened(ChapterSeven.EvMemoryMComplete))
            {
                Ch07StartMemoryM(segment: 0);
                return;
            }
            if (!State.Happened(ChapterSeven.EvPz10Solved))
            {
                ui.Show("CỬA KÍNH KHU C · AN07 (CH07)", "Ký ức E08 đã khôi phục — Quay sang chiếc gương ố",
                    "Dòng thời gian 02:58–07:40 và đoạn ký ức ~03:25 (E08 — nội tâm, không thể xuất) đã hiện rõ.\n\n" +
                    "Cánh cửa Khu C vẫn còn 5 chốt tường lửa khóa chặt. Hãy quay sang chiếc gương ố trên tường Nam tiền sảnh LOC11 để đối mặt trực diện.",
                    new[]
                    {
                        new ActionChoice("★ Quay sang chiếc gương ố đối chất (PT04 / PZ10)", Ch07MirrorInteract),
                        new ActionChoice("Đóng", CloseModal)
                    }, CloseModal);
                return;
            }

            ui.Show("CỬA KÍNH KHU C · AN07", "5/5 chốt đã vỡ — Nhặt chìa khóa biểu tượng",
                "Tường lửa lớp B đã sụp đổ. Hãy nhặt chiếc chìa khóa biểu tượng đặt trên gờ dưới gương ố để mở cửa Khu C (G07).",
                new[]
                {
                    new ActionChoice("★ Nhặt chìa khóa biểu tượng & Mở cửa Khu C (G07)", Ch07PickupSymbolicKey),
                    new ActionChoice("Đóng", CloseModal)
                }, CloseModal);
        }

        private void Ch07OpenPz09Timeline(string feedback = null)
        {
            EnsurePz09Draft();
            var sb = new StringBuilder();
            sb.AppendLine("Sắp xếp đúng thứ tự thời gian 6 sự kiện đêm 17–18/11/2005 (bắt đầu từ báo cháy 02:58, KHÔNG dùng ký ức E08):");
            sb.AppendLine();
            for (int i = 0; i < pz09DraftOrder.Length; i++)
            {
                var card = ChapterSeven.Pz09Cards[pz09DraftOrder[i]];
                sb.AppendLine($"Vị trí {i + 1}: [{card.TimeLabel}] {card.Title}  ({card.SourceTag})");
            }
            if (!string.IsNullOrEmpty(feedback))
            {
                sb.AppendLine();
                sb.AppendLine("⚠ " + feedback);
            }
            int fails = PuzzleService.FailedAttempts(State, ChapterSeven.PuzzleTimeline);
            if (fails >= 2)
            {
                sb.AppendLine();
                sb.AppendLine("Gợi ý (sau 2 lần thử): Trình tự khớp sổ trực E09 → giấy E06 → sơ tán Khu B → mất liên lạc 03:17 → ký E01 lúc 07:40.");
            }

            var choices = new List<ActionChoice>();
            for (int i = 0; i < pz09DraftOrder.Length - 1; i++)
            {
                int slot = i;
                var a = ChapterSeven.Pz09Cards[pz09DraftOrder[slot]];
                var b = ChapterSeven.Pz09Cards[pz09DraftOrder[slot + 1]];
                choices.Add(new ActionChoice($"Đổi chỗ #{slot + 1} ({a.TimeLabel}) ↔ #{slot + 2} ({b.TimeLabel})", () =>
                {
                    (pz09DraftOrder[slot], pz09DraftOrder[slot + 1]) = (pz09DraftOrder[slot + 1], pz09DraftOrder[slot]);
                    Ch07OpenPz09Timeline();
                }));
            }
            choices.Add(new ActionChoice("★ Xác nhận trình tự 6 mốc thời gian (PZ09)", () =>
            {
                bool ok = ChapterSeven.ValidatePz09Order(pz09DraftOrder, out int badSlot);
                SaveCheckpoint(() => ChapterSeven.SubmitPz09Async(transaction, pz09DraftOrder), () =>
                {
                    if (!ok)
                    {
                        Ch07OpenPz09Timeline($"Mốc ở vị trí #{badSlot + 1} đang lệch trình tự thời gian. Hãy kiểm tra lại.");
                        return;
                    }
                    voice?.Speak("CH07-D10", "Minh",
                        "02:58 báo cháy, 03:05 lệnh giữ khóa, 03:09 tiếng gọi sau kính, 03:12 rời B1, 03:17 mất liên lạc, 07:40 ký phiếu… Nhưng khoảng trống giữa 03:12 và 07:40 đã xảy ra chuyện gì?");
                    ui.Toast("PZ09 HOÀN TẤT", "Khung thời gian đã khớp — Ký ức lớp M sau ô kính Khu C đang mở ra.", 5.8f);
                    Ch07StartMemoryM(segment: 0);
                });
            }));
            choices.Add(new ActionChoice("Tạm đóng", CloseModal));
            ui.Show("SẮP XẾP DÒNG THỜI GIAN · PZ09 (AN07)", "6 mốc sự kiện từ 02:58 đến 07:40", sb.ToString().TrimEnd(), choices.ToArray(), CloseModal);
        }

        private void Ch07StartMemoryM(int segment)
        {
            ch07MemorySegment = Mathf.Clamp(segment, 0, 2);
            void ShowSegment()
            {
                string title;
                string subtitle;
                string body;
                string nextBtn;
                Action onNext;

                if (ch07MemorySegment == 0)
                {
                    title = "KÝ ỨC M · ĐOẠN 1/3 (03:09 – 03:12)";
                    subtitle = "Ô kính cửa Khu C — Đêm 18/11/2005";
                    body =
                        "Ánh lửa hổ phách và khói đặc cuộn sau ô kính lưới thép. Lan áp hai tay vào mặt kính bên trong.\n\n" +
                        "• Lan (CH07-D01): “Minh! Mở cửa! Khói vào trong này rồi!”\n" +
                        "• Minh 2005 (CH07-D02): “Có lệnh rò rỉ sinh học! Tôi phải đưa sáu người Khu B ra trước, đợi tôi quay lại!”\n" +
                        "• Lan (CH07-D03): “Không có rò rỉ nào cả! Cửa sau bị xây gạch rồi — đừng bỏ mười hai người ở đây!”\n" +
                        "• Minh 2005 (CH07-D04): “Tôi sẽ quay lại ngay!”\n\n" +
                        "(Minh quay người chạy lên cầu thang về phía Khu B.)";
                    voice?.Speak("CH07-D01", "Lan", "Minh! Mở cửa! Khói vào trong này rồi!");
                    nextBtn = "Tiếp đoạn 2/3 · Mảnh ký ức bị xóa (~03:25)";
                    onNext = () => Ch07StartMemoryM(1);
                }
                else if (ch07MemorySegment == 1)
                {
                    title = "KÝ ỨC M · ĐOẠN 2/3 (~03:25 → 04:15 · EVT026)";
                    subtitle = "Khoảnh khắc Minh đã chôn suốt bảy năm";
                    body =
                        "Sau khi đưa xong 6 bệnh nhân Khu B ra sân S1, Minh thở dốc quay lại hành lang tầng hầm B1 vào khoảng 03:25.\n\n" +
                        "• (CH07-D13) Bên kia ô kính mù khói, Lan gắng sức áp tờ «Bảng theo dõi liều AS-05» cháy sém lên mặt kính rồi khuỵu xuống.\n" +
                        "• (CH07-D14) Chùm chìa khóa nằm gọn trong bàn tay Minh. Ổ khóa không kẹt, cánh cửa không hỏng.\n" +
                        "• (CH07-D15) Ngón tay Minh khựng lại trước ổ khóa — sợ hãi, tê cứng, rồi từ từ rút tay về.\n\n" +
                        "— Màn hình chuyển sang 04:15: Minh lặng lẽ đặt chùm chìa khóa trả về bàn chỉ huy ngoài sân trong mưa.";
                    voice?.Speak("CH07-D14", "Minh (Ký ức ~03:25)", "Chìa khóa nằm ngay trong tay tôi… ổ khóa không hề kẹt. Tôi đã rút tay lại.");
                    nextBtn = "Tiếp đoạn 3/3 · Phòng Giám đốc (07:40)";
                    onNext = () => Ch07StartMemoryM(2);
                }
                else
                {
                    title = "KÝ ỨC M · ĐOẠN 3/3 (07:40 SÁNG 18/11/2005)";
                    subtitle = "Phòng Giám đốc — Bản ký AS-05-00";
                    body =
                        "Ánh đèn huỳnh quang lạnh trên bàn Giám đốc. BS. Hoàng Quang Vĩnh đẩy tờ phiếu E01 và phụ lục AS-05B sang phía Minh.\n\n" +
                        "• BS. Vĩnh (CH07-D18): “Ký đi. Sổ giao chìa ghi tên cậu, cậu rời cửa hai lần. Nếu cậu làm ầm lên, sáu bệnh nhân cậu cứu cũng không đủ giữ cậu khỏi vành móng ngựa.”\n" +
                        "• BS. Vĩnh (CH07-D19): “Phác đồ AS-05 sẽ giúp cậu ngủ yên. Mọi chuyện khép lại bằng con số 0.”\n" +
                        "• Minh 2005 (CH07-D20): Bàn tay run đặt bút ký vào cả hai mặt tờ giấy lúc 07:40.\n\n" +
                        "(Ký ức E08 hoàn tất — đây là ký ức nội tâm, KHÔNG thể xuất ra thành chứng cứ vật lý ngoài đời.)";
                    voice?.Speak("CH07-D18", "BS. Vĩnh (07:40)", "Ký đi. Cậu giữ chìa suốt ca, rời cửa hai lần. Phác đồ AS-05 sẽ khép ca trực này lại.");
                    nextBtn = "★ Kết thúc hồi tưởng & Trở về lớp R (Lưu E08 nội tâm)";
                    onNext = () => FinishCh07MemoryM(skipped: false);
                }

                ui.Show(title, subtitle, body,
                    new[]
                    {
                        new ActionChoice(nextBtn, onNext),
                        new ActionChoice("Bỏ qua hồi tưởng (vẫn lưu đủ bản chép E08)", () => FinishCh07MemoryM(skipped: true))
                    }, () => FinishCh07MemoryM(skipped: true));
            }

            if (State.layer != Reality.M)
                SaveCheckpoint(() => ChapterSeven.EnterMemoryMAsync(transaction, player.Feet), ShowSegment);
            else
                ShowSegment();
        }

        private void FinishCh07MemoryM(bool skipped)
        {
            SaveCheckpoint(() => ChapterSeven.CompleteMemoryMAsync(transaction, player.Feet, skipped), () =>
            {
                ui.Toast("KÝ ỨC E08 ĐÃ KHÔI PHỤC (CH07-CP02)",
                    "Bản chép ký ức ~03:25 đã lưu trong sổ tay nội tâm (không xuất vật lý). Hãy nhìn vào chiếc gương ố tại LOC11.", 6.2f);
                CloseModal();
            });
        }

        private void Ch07MirrorInteract()
        {
            if (State.chapter != "CH07")
            {
                ui.Caption("Chiếc gương ố hành lang Khu C lạnh buốt — mặt gương chỉ phản chiếu ánh đèn tầng hầm.", 4.5f, false);
                return;
            }
            if (!State.Happened(ChapterSeven.EvMemoryMComplete))
            {
                ui.Caption("Mặt gương phủ sương đục. Cần đối chiếu mốc thời gian AN07 (PZ09) và mở lại ký ức M trước.", 4.8f, true);
                return;
            }
            if (State.Happened(ChapterSeven.EvPz10Solved))
            {
                if (!GateService.G07(State))
                    Ch07PickupSymbolicKey();
                else
                    ui.Caption("Mặt gương đã vỡ sạch lớp sương tường lửa. Cửa Khu C (LOC12) phía Đông đã mở.", 4.5f, false);
                return;
            }

            if (!State.Happened(ChapterSeven.EvPt04Presented))
            {
                mirrorConfront3D?.Open(0, pt04Presented: true, ActiveVolume());
                SaveCheckpoint(() => ChapterSeven.PresentMirrorPt04Async(transaction), () =>
                {
                    voice?.Speak("CH07-D05", "Minh",
                        "Người đứng sau lớp kính suốt từ đầu đêm… Kẻ Giữ Cửa mang gương mặt chính tôi năm 2005.");
                    ui.ShowInspectSidebar("PT04 · CHIẾC GƯƠNG Ố KHU C", "Bức tường lửa tự vệ AS-05-00",
                        "Trong tấm gương bạc ố mốc, bóng áo blouse và chùm chìa khóa không thuộc về ai khác.\n\n" +
                        "Đó là chính Nguyễn Hoàng Minh của sáng 18/11/2005 — phần ký ức bám vào con số 0 để tự bảo vệ suốt bảy năm.\n\n" +
                        "Không có rượt đuổi hay giới hạn thời gian. Hãy dùng chính hồ sơ thật để bẻ gãy từng lời tự biện minh (5 chốt tường lửa · PZ10).",
                        new[]
                        {
                            new ActionChoice("★ Bắt đầu đối chất 5 vòng (PZ10)", () => OpenCh07Pz10Confrontation()),
                            new ActionChoice("Rời khỏi gương", CloseCh07Mirror)
                        }, CloseCh07Mirror);
                });
                return;
            }

            OpenCh07Pz10Confrontation();
        }

        private void CloseCh07Mirror()
        {
            mirrorConfront3D?.Close();
            pz10SelectedA = null;
            pz10SelectedB = null;
            CloseModal();
        }

        private void OpenCh07Pz10Confrontation(string feedback = null)
        {
            int mask = ChapterSeven.Pz10SolvedMask(State);
            int activeIdx = ChapterSeven.ActivePz10RoundIndex(State);
            mirrorConfront3D?.Open(mask, pt04Presented: true, ActiveVolume());

            if (activeIdx >= ChapterSeven.Pz10Rounds.Length)
            {
                voice?.Speak("CH07-D30", "Bóng Gương (Minh 2005)",
                    "…Không còn tờ phiếu nào che được nữa. Cánh cửa phía sau là của anh.");
                ui.ShowInspectSidebar("PZ10 HOÀN TẤT · 5/5 CHỐT ĐÃ VỠ", "Tường lửa Lớp B sụp đổ hoàn toàn",
                    "Mặt gương ố nứt vỡ toàn khung. Bóng người mặc áo blouse tan biến vào lớp tro lạnh.\n\n" +
                    "Trên gờ dưới khung gương lộ ra chiếc chìa khóa biểu tượng bằng đồng để mở chốt cánh cửa Khu C (G07).",
                    new[]
                    {
                        new ActionChoice("★ Nhặt chìa khóa biểu tượng & Mở cửa Khu C (G07)", () =>
                        {
                            mirrorConfront3D?.Close();
                            Ch07PickupSymbolicKey();
                        }),
                        new ActionChoice("Đóng để tự đi nhặt chìa", CloseCh07Mirror)
                    }, CloseCh07Mirror);
                return;
            }

            var round = ChapterSeven.Pz10Rounds[activeIdx];
            int fails = ChapterSeven.RoundFailCount(State, activeIdx);

            var sb = new StringBuilder();
            sb.AppendLine($"VÒNG {activeIdx + 1}/5  |  Chốt đã vỡ: {ChapterSeven.Pz10SolvedCount(State)}/5  (Tự lưu sau từng vòng · Không giới hạn thời gian)");
            sb.AppendLine();
            sb.AppendLine($"Lời tự biện minh ({round.ClaimLineId}):");
            sb.AppendLine($"“{round.ClaimText}”");
            sb.AppendLine();
            sb.AppendLine($"Lá chứng cứ 1: {(string.IsNullOrEmpty(pz10SelectedA) ? "[Chưa chọn]" : pz10SelectedA)}");
            sb.AppendLine($"Lá chứng cứ 2: {(string.IsNullOrEmpty(pz10SelectedB) ? "[Chưa chọn]" : pz10SelectedB)}");

            if (!string.IsNullOrEmpty(feedback))
            {
                sb.AppendLine();
                sb.AppendLine("• " + feedback);
            }
            if (fails >= 4)
            {
                sb.AppendLine();
                sb.AppendLine("★ " + round.LinkHelperAtFour);
            }
            else if (fails >= 2)
            {
                sb.AppendLine();
                sb.AppendLine("Gợi ý: " + round.HintAtTwo);
            }

            var choices = new List<ActionChoice>();
            if (!string.IsNullOrEmpty(pz10SelectedA) && !string.IsNullOrEmpty(pz10SelectedB))
            {
                choices.Add(new ActionChoice($"★ Đưa cặp [{pz10SelectedA} + {pz10SelectedB}] phản bác Vòng {activeIdx + 1}", () =>
                {
                    string a = pz10SelectedA;
                    string b = pz10SelectedB;
                    bool correct = false;
                    SaveCheckpoint(() => ChapterSeven.SubmitPz10RoundAsync(transaction, activeIdx, a, b, out correct), () =>
                    {
                        pz10SelectedA = null;
                        pz10SelectedB = null;
                        int newMask = ChapterSeven.Pz10SolvedMask(State);
                        if (correct)
                        {
                            mirrorConfront3D?.SyncState(newMask, pt04Presented: true, triggerCrackPulse: true);
                            voice?.Speak(round.BreakLineId, "Minh", round.BreakText);
                            ui.Toast($"CHỐT TƯỜNG LỬA #{activeIdx + 1} ĐÃ VỠ", round.BreakText, 5.4f);
                            OpenCh07Pz10Confrontation();
                        }
                        else
                        {
                            OpenCh07Pz10Confrontation($"Cặp [{a} + {b}] chưa đánh trúng điểm tựa của lời biện minh vòng {activeIdx + 1} (các vòng đã vỡ vẫn được giữ nguyên).");
                        }
                    });
                }));
                choices.Add(new ActionChoice("Xóa 2 lá đang chọn", () =>
                {
                    pz10SelectedA = null;
                    pz10SelectedB = null;
                    OpenCh07Pz10Confrontation();
                }));
            }

            for (int i = 0; i < ChapterSeven.Pz10Deck.Length; i++)
            {
                var card = ChapterSeven.Pz10Deck[i];
                bool selected = card.Id == pz10SelectedA || card.Id == pz10SelectedB;
                string prefix = selected ? "[✓] " : "[ ] ";
                choices.Add(new ActionChoice(prefix + card.Label, () =>
                {
                    if (pz10SelectedA == card.Id) pz10SelectedA = null;
                    else if (pz10SelectedB == card.Id) pz10SelectedB = null;
                    else if (string.IsNullOrEmpty(pz10SelectedA)) pz10SelectedA = card.Id;
                    else pz10SelectedB = card.Id;
                    OpenCh07Pz10Confrontation();
                }));
            }
            choices.Add(new ActionChoice("Tạm rời khỏi gương (tiến độ đã lưu)", CloseCh07Mirror));

            ui.ShowInspectSidebar($"ĐỐI CHẤT GƯƠNG Ố · PZ10 (VÒNG {activeIdx + 1}/5)",
                "Bảng Đối Chất Trực Diện (Tách khỏi Bảng Giả Thuyết)",
                sb.ToString().TrimEnd(), choices.ToArray(), CloseCh07Mirror);
        }

        private void Ch07PickupSymbolicKey()
        {
            if (!State.Happened(ChapterSeven.EvPz10Solved))
            {
                ui.Caption("Cần phá đủ 5 chốt tường lửa trên gương ố (PZ10) trước khi mở cửa Khu C.", 4.5f, true);
                return;
            }
            SaveCheckpoint(() => ChapterSeven.PickupSymbolicKeyAndOpenG07Async(transaction, player.Feet), () =>
            {
                scene?.atmosphere?.From("doorLatch", new Vector3(14.5f, -2.1f, 42.0f), 0.95f);
                ui.Caption("CH07-D31 (im lặng): Chốt sắt cánh cửa Khu C hạ xuống. Lối vào phòng 12 giường LOC12 đã mở rộng.", 6.0f, true);
                ui.Toast("CỔNG G07 ĐÃ MỞ · KHU C (LOC12)",
                    "Cánh cửa cách ly Khu C đã mở vật lý. Bước vào bên trong để bắt đầu Chương 08.", 6.5f);
                CloseModal();
            });
        }
    }
}
