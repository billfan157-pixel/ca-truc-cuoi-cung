using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Canonical CH07 state-transition & puzzle service (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01).
    /// Covers LOC11 (AN07):
    /// - PZ09: 6-card chronological timeline starting at 02:58 (excludes 02:50 transfer, zero circular dependency on E08).
    /// - B03 Memory M: 3-segment Minh POV (03:09-03:12 glass / ~03:25 erased key-freeze + 04:15 / 07:40 Vinh signing)
    ///   producing non-exportable E08 transcript in events[] + transcript[] (NEVER physical R evidence[]), with full Skip parity.
    /// - B04 PT04 Tarnished Mirror revelation (Gatekeeper = 2005 Minh).
    /// - B05-B07 PZ10: 5-round direct mirror confrontation (5-bit persistent bitset, per-round autosave, zero reset on wrong pair,
    ///   2-strike hint, 4-strike link helper, zero timer, zero Hunter lethality, separate from Hypothesis Board).
    /// - B08 Symbolic Key -> G07 -> unlocks physical LOC12 Wing C door for CH08.
    /// </summary>
    internal static class ChapterSeven
    {
        internal const string PuzzleTimeline = "CH07-PU01";
        internal const string PuzzleMirror = "CH07-PU02";

        internal const string CheckpointEntry = "CH07-CP01";
        internal const string CheckpointAfterMemory = "CH07-CP02";
        internal const string CheckpointAfterMirror = "CH07-CP03";

        internal const string EvEntry = "CH07-T01";
        internal const string EvPz09Solved = "CH07-PU01.solved";
        internal const string EvMemoryMComplete = "E08.complete";
        internal const string EvMemoryMSkipped = "CH07.MemoryMSkipped";
        internal const string EvPt04Presented = "PT04.presented";
        internal const string EvPz10Solved = "CH07-PU02.solved";
        internal const string EvSymbolicKey = "CH07.SymbolicKey";
        internal const string EvG07Opened = "G07.opened";

        internal readonly struct TimelineCard
        {
            public readonly int CanonicalIndex;
            public readonly string TimeLabel;
            public readonly string Title;
            public readonly string Detail;
            public readonly string SourceTag;

            public TimelineCard(int idx, string time, string title, string detail, string sourceTag)
            {
                CanonicalIndex = idx;
                TimeLabel = time;
                Title = title;
                Detail = detail;
                SourceTag = sourceTag;
            }
        }

        // Core 04 CH07 B02: 6 chronological anchors starting at 02:58 fire alarm (excludes 02:50; zero dependency on E08).
        internal static readonly TimelineCard[] Pz09Cards =
        {
            new(0, "02:58", "Báo cháy từ phòng kỹ thuật B1", "Sổ trực ghi nhận chuông báo cháy phát ra từ cụm kỹ thuật LOC09 tầng hầm B1.", "E09"),
            new(1, "03:05", "Lệnh giữ khóa Khu C (bản giấy)", "Giấy ghi chép trực nhận lệnh Vĩnh phong tỏa Khu C với lý do rò rỉ sinh học.", "E06"),
            new(2, "03:09", "Tín hiệu xin mở cửa từ Khu C", "Ghi nhận tiếng đập kính và yêu cầu mở cửa Khu C từ hành lang tầng hầm.", "E09 / E02"),
            new(3, "03:12", "Minh rời B1 dẫn 6 bệnh nhân Khu B", "Rời hành lang tầng hầm lên tầng 2 đưa 6 bệnh nhân Khu B sơ tán qua cầu thang S1.", "AN05 / CH05"),
            new(4, "03:17", "Mất liên lạc Khu C (không phải giờ chết)", "Mốc đứt liên lạc bị điền thành giờ hoàn tất sơ tán — không phải thời điểm tử vong.", "E01-A / E09"),
            new(5, "07:40", "Ký phiếu số 0 & phụ lục AS-05B", "Minh đặt bút ký phiếu sơ tán 0 bệnh nhân kèm phụ lục đồng thuận mã AS-05-00.", "E01-A / E01-B")
        };

        // Initial scrambled order presented to player at AN07 so it always requires deliberate sorting.
        internal static readonly int[] Pz09InitialOrder = { 4, 1, 5, 0, 3, 2 };

        internal readonly struct MirrorRound
        {
            public readonly int Index;
            public readonly string RoundEvent;
            public readonly string ClaimLineId;
            public readonly string ClaimText;
            public readonly string RequiredA;
            public readonly string RequiredB;
            public readonly string BreakLineId;
            public readonly string BreakText;
            public readonly string HintAtTwo;
            public readonly string LinkHelperAtFour;

            public MirrorRound(int index, string roundEvent, string claimId, string claimText,
                string reqA, string reqB, string breakId, string breakText, string hint2, string link4)
            {
                Index = index;
                RoundEvent = roundEvent;
                ClaimLineId = claimId;
                ClaimText = claimText;
                RequiredA = reqA;
                RequiredB = reqB;
                BreakLineId = breakId;
                BreakText = breakText;
                HintAtTwo = hint2;
                LinkHelperAtFour = link4;
            }
        }

        // Core 04 CH07 B05-B07: Exact 5 confrontation pairs.
        internal static readonly MirrorRound[] Pz10Rounds =
        {
            new(0, "PZ10.R1.solved", "CH07-D23",
                "Phiếu ghi bán hầm là kho. Chuyện trong Khu C đâu thuộc ca bàn giao.",
                EvidenceRegistry.PatientRegister, EvidenceRegistry.EvacFormE01,
                "CH07-D24",
                "Không phải kho trống. Có mười hai mã bệnh nhân ở dưới đó, và tôi đã ký đè con số 0 lên họ.",
                "Gợi ý vòng 1: Đối chiếu tờ phiếu khẳng định 0 bệnh nhân (E01) với sổ bệnh nhân 12 mã Khu C (E03).",
                "Liên kết trực tiếp vòng 1: Ghép E03 (Sổ 12 mã Khu C) + E01 (Phiếu sơ tán 0 bệnh nhân)."),

            new(1, "PZ10.R2.solved", "CH07-D25",
                "Họ vẫn còn đường ra ở cửa sau.",
                EvidenceRegistry.AsBuilt2004, EvidenceRegistry.SealedWallPhoto,
                "CH07-D26",
                "Cửa sau đã bị xây gạch bít từ tháng Sáu năm 2004. Họ không còn đường nào khác ngoài cánh cửa tôi giữ chìa.",
                "Gợi ý vòng 2: Dùng cặp chứng cứ kiến trúc từ Chương 05 — bản vẽ hoàn công 06/2004 và mảng tường xây bít ngoài Khu C.",
                "Liên kết trực tiếp vòng 2: Ghép E05 (Bản vẽ hoàn công 06/2004) + E05b (Bức tường gạch bít cửa Đông)."),

            new(2, "PZ10.R3.solved", "CH07-D27",
                "Anh giữ chìa theo ca thôi. Sổ trực có ghi yêu cầu mở cửa nào đâu.",
                EvidenceRegistry.DutyOrders, EvidenceRegistry.DutyLog,
                "CH07-D28",
                "Chùm chìa nằm trong tay tôi suốt ca, và sổ trực đêm 17/11 ghi rõ tiếng gọi mở cửa từ Khu C.",
                "Gợi ý vòng 3: So sánh sổ giao nhận chùm chìa khóa trực (E02) với nhật ký ca đêm (E09).",
                "Liên kết trực tiếp vòng 3: Ghép E02 (Sổ giao chìa khóa trực) + E09 (Sổ trực đêm 17/11)."),

            new(3, "PZ10.R4.solved", "CH07-D06",
                "Anh giữ chìa theo lệnh. Sau khi quay lại, anh cũng đâu thấy gì đáng để báo.",
                EvidenceRegistry.DutyOrders, EvidenceRegistry.NonExportableTraceE08,
                "CH07-D07",
                "Không. Khi tôi quay lại vào khoảng ba giờ hai mươi lăm, Lan vẫn đứng ngay sau lớp kính. Chìa nằm trong tay tôi, nhưng tôi đã không tra vào ổ.",
                "Gợi ý vòng 4: Ghép quyền giữ chìa trong sổ giao ca (E02) với ký ức vừa phục hồi về khoảnh khắc ~03:25 (E08).",
                "Liên kết trực tiếp vòng 4: Ghép E02 (Sổ giao chìa) + E08 (Ký ức ~03:25 tại cửa kính Khu C — chỉ dùng nội tâm, không xuất ra ngoài)."),

            new(4, "PZ10.R5.solved", "CH07-D29",
                "Phiếu số 0 đã khép được ca trực.",
                EvidenceRegistry.EvacFormE01, EvidenceRegistry.MorgueRegister,
                "CH07-D08",
                "Mười ba thi thể nằm ở nhà xác, không phải số 0. Tờ phiếu đó chưa bao giờ khép được ca trực — nó chỉ che mắt tôi suốt bảy năm.",
                "Gợi ý vòng 5: Đặt tờ phiếu ghi số 0 (E01) cạnh biên bản 13 thi thể ở nhà xác (E04).",
                "Liên kết trực tiếp vòng 5: Ghép E01 (Phiếu 0 bệnh nhân & phụ lục AS-05B) + E04 (Biên bản nhà xác 13 thi thể).")
        };

        internal readonly struct ConfrontationCard
        {
            public readonly string Id;
            public readonly string Label;
            public readonly bool IsMemoryOnly;
            public ConfrontationCard(string id, string label, bool memoryOnly = false)
            {
                Id = id;
                Label = label;
                IsMemoryOnly = memoryOnly;
            }
        }

        internal static readonly ConfrontationCard[] Pz10Deck =
        {
            new(EvidenceRegistry.EvacFormE01, "E01 · Phiếu số 0 & Phụ lục AS-05B"),
            new(EvidenceRegistry.DutyOrders, "E02 · Sổ bàn giao chìa khóa trực"),
            new(EvidenceRegistry.PatientRegister, "E03 · Sổ 12 mã bệnh nhân Khu C"),
            new(EvidenceRegistry.MorgueRegister, "E04 · Biên bản nhà xác (13 thi thể)"),
            new(EvidenceRegistry.AsBuilt2004, "E05 · Bản vẽ hoàn công 06/2004"),
            new(EvidenceRegistry.SealedWallPhoto, "E05b · Bức tường gạch xây bít cửa Đông"),
            new(EvidenceRegistry.LockOrderPaperE06, "E06 · Giấy ghi lệnh giữ khóa 03:05"),
            new(EvidenceRegistry.DutyLog, "E09 · Sổ trực ca đêm 17/11/2005"),
            new(EvidenceRegistry.NonExportableTraceE08, "E08 · Ký ức ~03:25 sau cửa kính (Nội tâm · Không xuất)", memoryOnly: true)
        };

        internal static bool CanEnter(Investigation state) =>
            state != null && GateService.G06(state) && state.Happened(ChapterSix.EvG06Opened);

        internal static int Pz10SolvedMask(Investigation state)
        {
            if (state == null) return 0;
            int mask = 0;
            for (int i = 0; i < Pz10Rounds.Length; i++)
                if (state.Happened(Pz10Rounds[i].RoundEvent))
                    mask |= (1 << i);
            return mask;
        }

        internal static int Pz10SolvedCount(Investigation state)
        {
            int mask = Pz10SolvedMask(state);
            int count = 0;
            for (int i = 0; i < Pz10Rounds.Length; i++)
                if ((mask & (1 << i)) != 0) count++;
            return count;
        }

        internal static int ActivePz10RoundIndex(Investigation state)
        {
            int mask = Pz10SolvedMask(state);
            for (int i = 0; i < Pz10Rounds.Length; i++)
                if ((mask & (1 << i)) == 0) return i;
            return Pz10Rounds.Length;
        }

        internal static int RoundFailCount(Investigation state, int roundIndex)
        {
            if (state == null || roundIndex < 0 || roundIndex >= Pz10Rounds.Length) return 0;
            int fails = 0;
            for (int k = 1; k <= 6; k++)
                if (state.Happened($"PZ10.R{roundIndex + 1}.fail{k}")) fails = k;
            return fails;
        }

        internal static bool ValidatePz09Order(int[] order, out int firstMismatchSlot)
        {
            firstMismatchSlot = -1;
            if (order == null || order.Length != Pz09Cards.Length)
            {
                firstMismatchSlot = 0;
                return false;
            }
            var seen = new HashSet<int>();
            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] < 0 || order[i] >= Pz09Cards.Length || !seen.Add(order[i]))
                {
                    firstMismatchSlot = i;
                    return false;
                }
                if (order[i] != i && firstMismatchSlot < 0)
                    firstMismatchSlot = i;
            }
            return firstMismatchSlot < 0;
        }

        internal static Task<CommitResult> EnterChapterSevenAsync(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (!CanEnter(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.chapter == "CH07" && state.Happened(EvEntry))
                return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.chapter = "CH07";
            next.layer = Reality.R;
            next.checkpoint = CheckpointEntry;
            next.Remember(EvEntry);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        internal static Task<CommitResult> SubmitPz09Async(RealityTransaction transaction, int[] order)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07") return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvPz09Solved)) return Task.FromResult(CommitResult.Applied);

            bool ok = ValidatePz09Order(order, out _);
            var next = state.Copy();
            PuzzleService.RecordAttempt(next, PuzzleTimeline, ok);
            return transaction.CommitEvidenceAsync(next);
        }

        internal static Task<CommitResult> EnterMemoryMAsync(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07" || !state.Happened(EvPz09Solved))
                return Task.FromResult(CommitResult.PadRequired);
            if (state.layer == Reality.M) return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.layer = Reality.M;
            next.checkpoint = CheckpointEntry;
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        /// <summary>
        /// Completes CH07 B03 Memory M (either full playback or Skip) and commits durable E08 transcript in events[]/transcript[],
        /// NEVER inserting "E08" into physical R evidence[]. Returns safely to Layer R at CH07-CP02 (AP12).
        /// </summary>
        internal static Task<CommitResult> CompleteMemoryMAsync(RealityTransaction transaction, Vector3 feet, bool skipped)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07" || !state.Happened(EvPz09Solved))
                return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointAfterMemory;
            next.Remember(EvMemoryMComplete);
            next.Remember("E08.seg1_0309");
            next.Remember("E08.seg2_0325_freeze");
            next.Remember("E08.seg3_0740_vinh");
            if (skipped) next.Remember(EvMemoryMSkipped);

            // Persist full canonical E08 transcript for journal/confrontation review even when skipped.
            RecordTranscriptIfMissing(next, "CH07-D01", "Lan", "Minh! Mở cửa! Khói vào trong này rồi!");
            RecordTranscriptIfMissing(next, "CH07-D02", "Minh (2005)", "Có lệnh rò rỉ sinh học! Tôi phải đưa sáu người Khu B ra trước, đợi tôi quay lại!");
            RecordTranscriptIfMissing(next, "CH07-D03", "Lan", "Không có rò rỉ nào cả! Cửa sau bị xây gạch rồi — đừng bỏ mười hai người ở đây!");
            RecordTranscriptIfMissing(next, "CH07-D13", "Ký ức ~03:25", "Minh quay lại hành lang B1 sau khi sơ tán Khu B; Lan áp tờ Bảng theo dõi liều AS-05 cháy sém lên ô kính rồi khuỵu xuống.");
            RecordTranscriptIfMissing(next, "CH07-D14", "Minh (2005)", "Tay cầm chùm chìa khóa đứng khựng trước ổ khóa — không phải cửa kẹt. Anh rút tay lại, quay lưng bước về bàn chỉ huy lúc 04:15.");
            RecordTranscriptIfMissing(next, "CH07-D18", "BS. Vĩnh (07:40)", "Ký đi. Cậu giữ chìa suốt ca, rời cửa hai lần. Đứng cùng tôi thì sáu mạng cậu cứu không bị vạ lây.");
            RecordTranscriptIfMissing(next, "CH07-D20", "Minh (2005 · 07:40)", "Tôi đặt bút ký phiếu số 0 và phụ lục đồng thuận AS-05-00.");

            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        private static void RecordTranscriptIfMissing(Investigation next, string lineId, string speaker, string text)
        {
            next.transcript ??= new List<TranscriptEntry>();
            for (int i = 0; i < next.transcript.Count; i++)
                if (string.Equals(next.transcript[i].LineId, lineId, StringComparison.OrdinalIgnoreCase))
                    return;
            next.transcript.Add(new TranscriptEntry(lineId, speaker, text));
        }

        internal static Task<CommitResult> PresentMirrorPt04Async(RealityTransaction transaction)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07" || !state.Happened(EvMemoryMComplete))
                return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvPt04Presented)) return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointAfterMemory;
            next.Remember(EvPt04Presented);
            return transaction.CommitEvidenceAsync(next);
        }

        internal static bool MatchesRoundPair(int roundIndex, string cardA, string cardB)
        {
            if (roundIndex < 0 || roundIndex >= Pz10Rounds.Length) return false;
            if (string.IsNullOrEmpty(cardA) || string.IsNullOrEmpty(cardB) || cardA == cardB) return false;
            var r = Pz10Rounds[roundIndex];
            return (string.Equals(cardA, r.RequiredA, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(cardB, r.RequiredB, StringComparison.OrdinalIgnoreCase)) ||
                   (string.Equals(cardA, r.RequiredB, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(cardB, r.RequiredA, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Submits one pair for a PZ10 confrontation round.
        /// Autosaves solved bitset per round; wrong attempts NEVER reset already solved rounds.
        /// </summary>
        internal static Task<CommitResult> SubmitPz10RoundAsync(RealityTransaction transaction, int roundIndex, string cardA, string cardB, out bool roundCorrect)
        {
            roundCorrect = false;
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07" || !state.Happened(EvPt04Presented) ||
                roundIndex < 0 || roundIndex >= Pz10Rounds.Length)
                return Task.FromResult(CommitResult.PadRequired);

            var round = Pz10Rounds[roundIndex];
            if (state.Happened(round.RoundEvent))
            {
                roundCorrect = true;
                return Task.FromResult(CommitResult.Applied);
            }

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointAfterMemory;

            if (MatchesRoundPair(roundIndex, cardA, cardB))
            {
                roundCorrect = true;
                next.Remember(round.RoundEvent);
                RecordTranscriptIfMissing(next, round.BreakLineId, "Minh", round.BreakText);

                if (Pz10SolvedCount(next) >= Pz10Rounds.Length)
                {
                    PuzzleService.RecordAttempt(next, PuzzleMirror, true);
                    next.Remember("PZ10.AllSolved");
                    next.Remember("PT04.resolved");
                }
            }
            else
            {
                int fails = RoundFailCount(next, roundIndex) + 1;
                if (fails <= 6) next.Remember($"PZ10.R{roundIndex + 1}.fail{fails}");
                PuzzleService.RecordAttempt(next, PuzzleMirror, false);
            }

            return transaction.CommitEvidenceAsync(next);
        }

        internal static Task<CommitResult> PickupSymbolicKeyAndOpenG07Async(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH07" || !state.Happened(EvPz10Solved))
                return Task.FromResult(CommitResult.PadRequired);
            if (GateService.G07(state)) return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointAfterMirror;
            next.Remember(EvSymbolicKey);
            next.Remember(EvG07Opened);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }
    }
}
