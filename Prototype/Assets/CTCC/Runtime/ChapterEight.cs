using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CTCC
{
    internal enum EndingId
    {
        None = 0,
        END01 = 1,
        END02 = 2,
        END03 = 3,
        END04 = 4
    }

    internal sealed class ExportManifest
    {
        public EndingId Ending;
        public int ChosenVictimCount;
        public bool IncludesSignedStatement;
        public List<string> PlayerSubmittedPhysicalItems = new();
        public List<string> ExcludedNonExportableTraces = new();
        public List<string> BayIndependentOutsideItems = new();
        public int VerifiedPatientIdentities;
        public bool C12RemainsAnonymous = true;
    }

    /// <summary>
    /// Canonical CH08, 4-Ending & Exclusive END04 Post-Credit domain service
    /// (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01).
    /// Enforces:
    /// - Entry strictly via G07 (LOC12 Wing C physical open).
    /// - B02 PT06: auto-collects PROP-XK12 into physical R evidence (with AN08 fallback if skipped),
    ///   without falsely marking optional 3D inspection flags.
    /// - Exact casualty invariant: 13 recovered bodies = 12 fire deaths (C01-C11 + Lan) + 1 unidentified substitute dead prior (N-04);
    ///   C12 transferred alive and permanently anonymous outside the 13; 6 Khu B patients saved separately.
    /// - B03 Lan dialogue commits durable CH08-CP02 replay checkpoint BEFORE terminal choice.
    /// - Export Manifest guarantees E01-B + PROP-XK12 in END03/END04, ZERO E08/B/M traces, and Bay's independent outside copy
    ///   across ALL 4 endings (strictly without E01-B or PROP-XK12).
    /// - B08 Post-Credit (Cơ sở 02 / POST-D01..09) plays EXCLUSIVELY for END04.
    /// </summary>
    internal static class ChapterEight
    {
        internal const string CheckpointEntry = "CH08-CP01";
        internal const string CheckpointBeforeChoice = "CH08-CP02";
        internal const string CheckpointTerminal = "CH08-CP03";

        internal const string EvEntry = "CH08-T01";
        internal const string EvWardWalkDone = "CH08.WardWalkSeen";
        internal const string EvBayBagOpened = "CH08.BayBagOpened";
        internal const string EvXk12Inspected3D = "CH08.XK12Inspected3D";
        internal const string EvPt06Presented = "PT06.presented";
        internal const string EvLanDialogueDone = "CH08.LanDialogueDone";
        internal const string EvG08Opened = "G08.opened";
        internal const string EvTerminalCommitted = "CH08.TerminalCommitted";
        internal const string EvPostCreditWatched = "CH08.PostCreditWatched";
        internal const string EvPostCreditSkipped = "CH08.PostCreditSkipped";

        internal const int CanonicalRecoveredBodyCount = 13;
        internal const int CanonicalFireDeathCount = 12;
        internal const int CanonicalSubstituteBodyCount = 1;
        internal const int CanonicalWingBRescuedCount = 6;

        internal static string EndingEvent(EndingId id) => id switch
        {
            EndingId.END01 => "CH08.Ending.END01",
            EndingId.END02 => "CH08.Ending.END02",
            EndingId.END03 => "CH08.Ending.END03",
            EndingId.END04 => "CH08.Ending.END04",
            _ => ""
        };

        internal static EndingId CurrentEnding(Investigation state)
        {
            if (state == null) return EndingId.None;
            if (state.Happened("CH08.Ending.END04")) return EndingId.END04;
            if (state.Happened("CH08.Ending.END03")) return EndingId.END03;
            if (state.Happened("CH08.Ending.END02")) return EndingId.END02;
            if (state.Happened("CH08.Ending.END01")) return EndingId.END01;
            return EndingId.None;
        }

        internal static string EndingTitle(EndingId id) => id switch
        {
            EndingId.END01 => "END01 · Ca Trực Bất Tận",
            EndingId.END02 => "END02 · Những Người Không Được Nhớ Đến",
            EndingId.END03 => "END03 · Bản Tường Trình Khuyết",
            EndingId.END04 => "END04 · Bình Minh",
            _ => "Chưa chốt kết cục"
        };

        internal static bool CanEnter(Investigation state) =>
            state != null && GateService.G07(state);

        internal static bool CanPlayPostCredit(Investigation state) =>
            state != null && CurrentEnding(state) == EndingId.END04 && GateService.G08(state);

        internal static int CountVerifiedWingCPatients(Investigation state)
        {
            if (state?.patients == null) return 0;
            int count = 0;
            for (int i = 0; i < state.patients.Count; i++)
            {
                var p = state.patients[i];
                if (p != null && !string.Equals(p.code, "C12", StringComparison.OrdinalIgnoreCase) && p.identityVerified)
                    count++;
            }
            return count;
        }

        internal static string DisplayBedLabel(Investigation state, string code, string fallbackKnownName = null)
        {
            if (string.Equals(code, "C12", StringComparison.OrdinalIgnoreCase))
            {
                if (state != null && state.Happened(EvPt06Presented))
                    return "C12 · Chưa xác định (người sống bị chuyển đi 02:50 — ngoài tổng 13 thi thể)";
                return "C12 · Chưa xác định";
            }
            if (state?.patients != null)
            {
                for (int i = 0; i < state.patients.Count; i++)
                {
                    var p = state.patients[i];
                    if (p != null && string.Equals(p.code, code, StringComparison.OrdinalIgnoreCase) && p.identityVerified && !string.IsNullOrWhiteSpace(p.displayName))
                        return $"{code} · {p.displayName}";
                }
            }
            return $"{code} · Chưa xác định";
        }

        internal static Task<CommitResult> EnterChapterEightAsync(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (!CanEnter(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.chapter == "CH08" && state.Happened(EvEntry))
                return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.chapter = "CH08";
            next.layer = Reality.R;
            next.checkpoint = CheckpointEntry;
            next.Remember(EvEntry);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        internal static Task<CommitResult> RecordWardWalkAsync(RealityTransaction transaction)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH08") return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvWardWalkDone)) return Task.FromResult(CommitResult.Applied);
            var next = state.Copy();
            next.Remember(EvWardWalkDone);
            return transaction.CommitEvidenceAsync(next, publishGameplay: false);
        }

        /// <summary>
        /// B02 PT06: Opens Bay's sealed bag beside Bed 12 and automatically adds PROP-XK12 into physical R evidence manifest.
        /// 3D inspection is strictly optional (inspectedIn3D records CH08.XK12Inspected3D without faking it when skipped).
        /// </summary>
        internal static Task<CommitResult> DiscoverBayBagPt06Async(RealityTransaction transaction, bool inspectedIn3D = false)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH08" || state.layer != Reality.R)
                return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.Remember(EvBayBagOpened);
            next.Remember(EvPt06Presented);
            if (!next.Has(EvidenceRegistry.TransferSlipXk12))
                EvidenceRegistry.Grant(next, EvidenceRegistry.TransferSlipXk12, Reality.R, "LOC12");
            if (inspectedIn3D)
                next.Remember(EvXk12Inspected3D);
            return transaction.CommitEvidenceAsync(next);
        }

        /// <summary>
        /// B03 Lan Final Dialogue at AN08: commits durable replay checkpoint CH08-CP02 (AP13) BEFORE terminal ending selection.
        /// Also enforces the AN08 fallback so PROP-XK12 is guaranteed present in R even if B02 was bypassed.
        /// </summary>
        internal static Task<CommitResult> CompleteLanDialogueAsync(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH08" || state.layer != Reality.R)
                return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointBeforeChoice;
            next.Remember(EvBayBagOpened);
            next.Remember(EvPt06Presented);
            next.Remember(EvLanDialogueDone);
            if (!next.Has(EvidenceRegistry.TransferSlipXk12))
                EvidenceRegistry.Grant(next, EvidenceRegistry.TransferSlipXk12, Reality.R, "LOC12");
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: false);
        }

        /// <summary>
        /// Builds the exact legal & canon export manifest for preview and verification (CH08-Q02 / Q04 / LOG11-Q01).
        /// - END03 & END04 include all core physical R documents including E01-B (AS-05B) and PROP-XK12,
        ///   plus any collected optional physical R evidence (E06a, E11, E12, PROP-HD03).
        /// - STRICTLY excludes E08 and all B/M memory traces.
        /// - Bay's independent outside submission runs across ALL 4 endings with ONLY 2005-2006 copies + E10b
        ///   (NEVER E01-B and NEVER PROP-XK12).
        /// </summary>
        internal static ExportManifest BuildExportManifest(Investigation state, EndingId ending, int chosenVictimCount)
        {
            var manifest = new ExportManifest
            {
                Ending = ending,
                ChosenVictimCount = chosenVictimCount,
                IncludesSignedStatement = ending == EndingId.END04,
                VerifiedPatientIdentities = CountVerifiedWingCPatients(state),
                C12RemainsAnonymous = state == null || !state.PatientIdentityVerified("C12")
            };

            // Independent outside copy held by ông Bảy (ALL 4 endings — strictly 2005-2006 copies + E10b, NEVER E01-B / PROP-XK12).
            manifest.BayIndependentOutsideItems.Add("Bản sao sổ trực & giấy tờ 2005–2006 của ông Bảy (không có phụ lục E01-B, không có liên PROP-XK12)");
            manifest.BayIndependentOutsideItems.Add("E10b · Danh mục kiểm kê nguồn & mốc hết hạn 7 năm (18/11/2012)");

            // Non-exportable traces explicitly excluded from every physical handover.
            manifest.ExcludedNonExportableTraces.Add("E08 · Ký ức nội tâm ~03:25 (lớp M — KHÔNG thể xuất thành tài liệu vật lý)");
            manifest.ExcludedNonExportableTraces.Add("Các dấu vết lớp B (F101 bảng kẹp ảo, lời tường lửa, cảnh hồi tưởng)");

            if (ending is (EndingId.END03 or EndingId.END04))
            {
                // Core physical R packet guaranteed for END03 / END04.
                if (state != null && state.Has(EvidenceRegistry.EvacFormE01))
                    manifest.PlayerSubmittedPhysicalItems.Add("E01-A & E01-B (AS-05B) · Phiếu sơ tán 0 bệnh nhân & phụ lục đồng thuận 07:40");
                if (state != null && state.Has(EvidenceRegistry.DutyOrders))
                    manifest.PlayerSubmittedPhysicalItems.Add("E02 · Sổ bàn giao chìa khóa trực");
                if (state != null && state.Has(EvidenceRegistry.PatientRegister))
                    manifest.PlayerSubmittedPhysicalItems.Add("E03 · Sổ 12 mã bệnh nhân Khu C của Lan");
                if (state != null && state.Has(EvidenceRegistry.MorgueRegister))
                    manifest.PlayerSubmittedPhysicalItems.Add("E04 · Biên bản nhà xác 13 thi thể (#12 ngăn lạnh N-04)");
                if (state != null && state.Has(EvidenceRegistry.AsBuilt2004))
                    manifest.PlayerSubmittedPhysicalItems.Add("E05 · Bản vẽ hoàn công 06/2004");
                if (state != null && state.Has(EvidenceRegistry.SealedWallPhoto))
                    manifest.PlayerSubmittedPhysicalItems.Add("E05b · Bằng chứng tường gạch xây bít cửa Đông");
                if (state != null && state.Has(EvidenceRegistry.LockOrderPaperE06))
                    manifest.PlayerSubmittedPhysicalItems.Add("E06 · Phiếu giấy ghi lệnh giữ khóa 03:05");
                if (state != null && state.Has(EvidenceRegistry.LanRecovery))
                    manifest.PlayerSubmittedPhysicalItems.Add("E07 · Phiếu thu hồi thi thể L-13 (Lan)");
                if (state != null && state.Has(EvidenceRegistry.DutyLog))
                    manifest.PlayerSubmittedPhysicalItems.Add("E09 · Sổ trực ca đêm 17/11/2005");
                if (state != null && state.Has("E10a"))
                    manifest.PlayerSubmittedPhysicalItems.Add("E10a · Phong bì 4 phần gửi Minh (thư Lan, giấy hẹn, SMS, tóm tắt báo chí)");
                if (state != null && state.Has(EvidenceRegistry.BayInventoryE10b))
                    manifest.PlayerSubmittedPhysicalItems.Add("E10b · Danh mục kiểm kê nguồn của ông Bảy");
                if (state != null && state.Has(EvidenceRegistry.TransferSlipXk12))
                    manifest.PlayerSubmittedPhysicalItems.Add("PROP-XK12 · Liên giao nhận 02:50 (C12 → S-12 còn sống & xuất ngăn lạnh N-04)");

                // Optional physical R items included ONLY if collected by player.
                if (state != null && state.Has(EvidenceRegistry.MeetingTape))
                    manifest.PlayerSubmittedPhysicalItems.Add("E06a · Cuộn băng họp 08/2003 (bản Lan giữ)");
                if (state != null && EvidenceRegistry.BundleComplete(state))
                    manifest.PlayerSubmittedPhysicalItems.Add("E11 · Tranh vẽ, vòng tay & phiếu chuyển Bé An (C01)");
                if (state != null && state.Has("E12"))
                    manifest.PlayerSubmittedPhysicalItems.Add("E12 · Hồ sơ Phòng 101 (Giường 4 · Bé An C01)");
                if (state != null && state.Has(EvidenceRegistry.SponsorContractHd03))
                    manifest.PlayerSubmittedPhysicalItems.Add("PROP-HD03 · Hợp đồng tài trợ 2003 (dấu chìm 3 vòng tròn khuyết FS24)");
                if (ending == EndingId.END04)
                    manifest.PlayerSubmittedPhysicalItems.Add("Tự khai có chữ ký của Nguyễn Hoàng Minh (nhận rõ trách nhiệm 03:25 & 07:40)");
            }

            return manifest;
        }

        internal static Task<CommitResult> CommitEndingAsync(RealityTransaction transaction, Vector3 feet, EndingId ending, int chosenVictimCount)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH08" || state.layer != Reality.R || !state.Happened(EvLanDialogueDone))
                return Task.FromResult(CommitResult.PadRequired);

            bool validCount = (ending == EndingId.END01 && chosenVictimCount == 0) ||
                              (ending is (EndingId.END02 or EndingId.END03 or EndingId.END04) &&
                               chosenVictimCount == CanonicalRecoveredBodyCount);
            if (!validCount) return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointTerminal;
            if (!next.Has(EvidenceRegistry.TransferSlipXk12))
                EvidenceRegistry.Grant(next, EvidenceRegistry.TransferSlipXk12, Reality.R, "LOC12");

            // Clear any prior ending tag before committing the chosen terminal outcome.
            next.events.Remove("CH08.Ending.END01");
            next.events.Remove("CH08.Ending.END02");
            next.events.Remove("CH08.Ending.END03");
            next.events.Remove("CH08.Ending.END04");

            next.Remember(EndingEvent(ending));
            next.Remember(EvTerminalCommitted);
            next.Remember(EvG08Opened);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        internal static Task<CommitResult> RecordPostCreditAsync(RealityTransaction transaction, bool skipped)
        {
            var state = transaction.Current;
            if (!CanPlayPostCredit(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvPostCreditWatched) && (skipped || !state.Happened(EvPostCreditSkipped)))
                return Task.FromResult(CommitResult.Applied);
            var next = state.Copy();
            next.Remember(EvPostCreditWatched);
            if (skipped) next.Remember(EvPostCreditSkipped);
            else next.events.Remove(EvPostCreditSkipped);
            return transaction.CommitEvidenceAsync(next, publishGameplay: false);
        }

        /// <summary>
        /// Restores cleanly to durable CH08-CP02 (AP13) right before the AN08 terminal choice so players can
        /// experience all 4 endings from one playthrough without losing any evidence, patients, or F101 history.
        /// </summary>
        internal static Task<CommitResult> ReplayFromAn08CheckpointAsync(RealityTransaction transaction, Vector3 an08Feet)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH08" || !state.Happened(EvLanDialogueDone))
                return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointBeforeChoice;
            next.events.Remove("CH08.Ending.END01");
            next.events.Remove("CH08.Ending.END02");
            next.events.Remove("CH08.Ending.END03");
            next.events.Remove("CH08.Ending.END04");
            next.events.Remove(EvTerminalCommitted);
            next.events.Remove(EvG08Opened);
            return transaction.CommitAsync(next, an08Feet, requiredPad: null, warp: true, geometryChanges: true);
        }
    }
}
