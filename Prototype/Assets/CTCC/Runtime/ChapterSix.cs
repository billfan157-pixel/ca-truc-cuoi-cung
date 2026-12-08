using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Canonical CH06 state-transition & deduction service (Core v3.6.2 — DEC-V46-P3-CH06-CH08-FINALE-01).
    /// Covers LOC08 (AN06 Bay's sealed inventory box) -> LOC11 (G06 Wing C vestibule):
    /// - Entry strictly via G05 + CH05-T08.
    /// - Bay's box yields E06 (PAPER lock order — NEVER cassette per LOCK-V22-01), E01 (2-sided: E01-A front 0/03:17/07:40
    ///   & E01-B AS-05B consent annex with Minh's 07:40 signature), optional PROP-HD03 (2003 sponsor contract with FS24 watermark),
    ///   and E10b (Bay provenance manifest + 7-year demolition deadline 18/11/2012 + tail car note).
    /// - PZ08 Deduction: pairs E01+E03 (H01), E01+E04 (H02), separates 03:17 (fake completion/lost contact, NOT time of death)
    ///   from 07:40 (signing time) -> PT03_present. Fairly mirrors F101 and allows immediate revision without altering firstDecision!
    /// - H08 Provenance: verifies 4/4 E10a parts + E10b -> PT05_present.
    /// - B06 Alert: once H01 + H02 + H08 (PT03 + PT05) complete, broadcasts AS-05-00 PA alert and triggers Gatekeeper chase to LOC11.
    /// - G06 Exit: checks complete core physical R evidence + H01 + H02 + H08 + PT03 + PT05 (NEVER requires E08 or PROP-HD03).
    /// </summary>
    internal static class ChapterSix
    {
        internal const string PuzzleDeduction = "CH06-PU01";

        internal const string CheckpointEntry = "CH06-CP01";
        internal const string CheckpointAlertB06 = "CH06-CP02";
        internal const string CheckpointLoc11Safe = "CH06-CP03";

        internal const string EvEntry = "CH06-T01";
        internal const string EvE06PaperTaken = "CH06-T02";
        internal const string EvE01Taken = "CH06-T03";
        internal const string EvE01BFlipped = "E01B.flipped";
        internal const string EvHd03Taken = "CH06-T04";
        internal const string EvE10bTaken = "CH06-T05";
        internal const string EvH01Verified = "H01.verified";
        internal const string EvH02Verified = "H02.verified";
        internal const string EvPt03Presented = "PT03.presented";
        internal const string EvH08Verified = "H08.verified";
        internal const string EvPt05Presented = "PT05.presented";
        internal const string EvF101Reviewed = "CH06.F101Reviewed";
        internal const string EvAlertB06 = "CH06.AlertB06";
        internal const string EvG06Opened = "G06.opened";

        internal static bool CanEnter(Investigation state) =>
            state != null && state.layer == Reality.R &&
            state.chapter is ("CH05" or "CH06") &&
            GateService.G05(state) && state.Happened(ChapterFive.EvHandoff);

        internal static Task<CommitResult> EnterChapterSixAsync(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (!CanEnter(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.chapter == "CH06" && state.Happened(EvEntry))
                return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.chapter = "CH06";
            next.layer = Reality.R;
            next.checkpoint = CheckpointEntry;
            next.Remember(EvEntry);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }

        internal static Task<CommitResult> TakeBoxEvidenceAsync(RealityTransaction transaction, string evidenceId)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH06" || state.layer != Reality.R)
                return Task.FromResult(CommitResult.PadRequired);
            if (evidenceId is not (EvidenceRegistry.LockOrderPaperE06 or EvidenceRegistry.EvacFormE01 or
                EvidenceRegistry.BayInventoryE10b or EvidenceRegistry.SponsorContractHd03))
                return Task.FromResult(CommitResult.PadRequired);

            if (state.Has(evidenceId)) return Task.FromResult(CommitResult.Applied);
            var next = state.Copy();
            if (!EvidenceRegistry.Grant(next, evidenceId, Reality.R, "LOC08"))
                return Task.FromResult(CommitResult.PadRequired);

            if (evidenceId == EvidenceRegistry.LockOrderPaperE06) next.Remember(EvE06PaperTaken);
            else if (evidenceId == EvidenceRegistry.EvacFormE01) next.Remember(EvE01Taken);
            else if (evidenceId == EvidenceRegistry.SponsorContractHd03) { next.Remember(EvHd03Taken); next.Remember("FS24"); }
            else if (evidenceId == EvidenceRegistry.BayInventoryE10b) next.Remember(EvE10bTaken);

            return transaction.CommitEvidenceAsync(next);
        }

        /// <summary>
        /// Flips physical 2-sided E01 sheet to reveal back side E01-B (AS-05B consent annex signed 07:40 by Minh).
        /// </summary>
        internal static Task<CommitResult> FlipE01BackAsync(RealityTransaction transaction)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH06" || state.layer != Reality.R || !state.Has(EvidenceRegistry.EvacFormE01))
                return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvE01BFlipped)) return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.Remember(EvE01BFlipped);
            return transaction.CommitEvidenceAsync(next);
        }

        internal static bool CanAttemptPz08(Investigation state) =>
            state != null && state.chapter == "CH06" && state.layer == Reality.R &&
            state.Has(EvidenceRegistry.EvacFormE01) && state.Happened(EvE01BFlipped) &&
            state.Has(EvidenceRegistry.PatientRegister) && state.Has(EvidenceRegistry.MorgueRegister);

        /// <summary>
        /// Validates PZ08 deduction at AN06:
        /// - H01 pair: E01 + E03 (0-patient report vs 12 Wing C patient codes)
        /// - H02 pair: E01 + E04 (0-patient report vs 13 morgue bodies)
        /// - Time distinction: 03:17 is fake completion / lost contact (NOT time of death!), 07:40 is signing time of AS-05B.
        /// </summary>
        internal static Task<CommitResult> SubmitPz08Async(RealityTransaction transaction, bool pairedE01E03, bool pairedE01E04,
            bool separated0317FromDeath, out bool solved)
        {
            solved = false;
            var state = transaction.Current;
            if (!CanAttemptPz08(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvPt03Presented) && state.Happened(EvH01Verified) && state.Happened(EvH02Verified))
            {
                solved = true;
                return Task.FromResult(CommitResult.Applied);
            }

            bool ok = pairedE01E03 && pairedE01E04 && separated0317FromDeath;
            var next = state.Copy();
            PuzzleService.RecordAttempt(next, PuzzleDeduction, ok);
            if (ok)
            {
                solved = true;
                next.Remember(EvH01Verified);
                next.Remember(EvH02Verified);
                next.Remember(EvPt03Presented);
                TryArmB06Alert(next);
            }
            return transaction.CommitEvidenceAsync(next);
        }

        /// <summary>
        /// Allows fair, non-punitive F101 revision directly at AN06 without ever altering f101.firstDecision.
        /// If player signed A in CH01 and lacked Bed 4 observations, safely moves current to Unverified (valid under Save v7);
        /// if Bed 4 observations exist, allows Refuted as well.
        /// </summary>
        internal static Task<CommitResult> ReviseF101AtAn06Async(RealityTransaction transaction, FormStatus targetDecision)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH06" || state.layer != Reality.R)
                return Task.FromResult(CommitResult.PadRequired);

            var next = state.Copy();
            next.Remember(EvF101Reviewed);

            if (targetDecision != state.f101.current && targetDecision != FormStatus.Pending)
            {
                FormStatus effective = targetDecision == FormStatus.Refuted && !FormService.RefutationAvailable(next)
                    ? FormStatus.Unverified
                    : targetDecision;
                DeductionSubmission sub = effective == FormStatus.Refuted
                    ? new DeductionSubmission
                    {
                        formId = "F101",
                        claimId = HypothesisService.ClaimUnreliableZero,
                        selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                        annotationVersion = next.f101Annotations != null ? F101Annotations.Version : 0,
                        annotations = next.f101Annotations?.Clone()
                    }
                    : null;
                if (!FormService.ApplyWithReasoning(next, effective, sub, out _))
                    FormService.Apply(next, FormStatus.Unverified);
            }

            return transaction.CommitEvidenceAsync(next);
        }

        internal static bool CanVerifyH08(Investigation state) =>
            state != null && state.chapter == "CH06" && state.layer == Reality.R &&
            state.Has("E10a") && E10aParts.AllCoreFourRead(state) &&
            state.Has(EvidenceRegistry.BayInventoryE10b);

        internal static Task<CommitResult> VerifyH08ProvenanceAsync(RealityTransaction transaction)
        {
            var state = transaction.Current;
            if (!CanVerifyH08(state)) return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvH08Verified) && state.Happened(EvPt05Presented))
                return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.Remember(EvH08Verified);
            next.Remember(EvPt05Presented);
            TryArmB06Alert(next);
            return transaction.CommitEvidenceAsync(next);
        }

        private static void TryArmB06Alert(Investigation next)
        {
            if (next.Happened(EvH01Verified) && next.Happened(EvH02Verified) && next.Happened(EvH08Verified) &&
                next.Happened(EvPt03Presented) && next.Happened(EvPt05Presented))
            {
                next.Remember(EvAlertB06);
                next.checkpoint = CheckpointAlertB06;
            }
        }

        internal static List<string> MissingForG06(Investigation state)
        {
            var missing = new List<string>();
            if (state == null) return missing;
            if (!state.Has(EvidenceRegistry.LockOrderPaperE06))
                missing.Add("E06 · Giấy ghi lệnh giữ khóa 03:05 (trong hộp kiểm kê của ông Bảy tại AN06 — Phòng Hành chính tầng 3)");
            if (!state.Has(EvidenceRegistry.EvacFormE01))
                missing.Add("E01-A · Phiếu sơ tán 0 bệnh nhân (trong hộp kiểm kê ông Bảy tại AN06)");
            else if (!state.Happened(EvE01BFlipped))
                missing.Add("E01-B (AS-05B) · Cần lật mặt sau tờ E01 để đọc phụ lục đồng thuận 07:40");
            if (!state.Has(EvidenceRegistry.BayInventoryE10b))
                missing.Add("E10b · Danh mục kiểm kê nguồn của ông Bảy (tại hộp AN06)");
            if (!E10aParts.AllCoreFourRead(state))
                missing.Add("E10a (4/4 phần) · Cần đọc đủ thư Lan, giấy hẹn, SMS & báo chí tại Bàn kiểm lại Phòng Hành chính (LOC08)");
            if (!state.Has(EvidenceRegistry.DutyOrders))
                missing.Add("E02 · Sổ bàn giao chìa khóa trực → quay lại Phòng trực tầng 2 (LOC06)");
            if (!state.Has(EvidenceRegistry.DutyLog))
                missing.Add("E09 · Sổ trực ca đêm 17/11/2005 → quay lại Phòng trực tầng 2 (LOC06)");
            if (!state.Has(EvidenceRegistry.PatientRegister))
                missing.Add("E03 · Sổ 12 mã bệnh nhân Khu C → Kho hồ sơ tầng 3 (LOC07)");
            if (!state.Has(EvidenceRegistry.MorgueRegister) || !state.Has(EvidenceRegistry.LanRecovery))
                missing.Add("E04 / E07 · Biên bản 13 thi thể & phiếu L-13 → Nhà xác tầng hầm B1 (LOC10)");
            if (!state.Has(EvidenceRegistry.AsBuilt2004) || !state.Has(EvidenceRegistry.SealedWallPhoto))
                missing.Add("E05 / E05b · Bản vẽ hoàn công 06/2004 & mảng tường xây bít → Tầng hầm B1 (LOC09/LOC11)");
            if (!state.Happened(EvH01Verified) || !state.Happened(EvH02Verified) || !state.Happened(EvPt03Presented))
                missing.Add("PZ08 (H01 & H02) · Đối chiếu E01 + E03, E01 + E04 và phân tách 03:17 / 07:40 tại bàn AN06");
            if (!state.Happened(EvH08Verified) || !state.Happened(EvPt05Presented))
                missing.Add("H08 · Xác minh nguồn gốc E10a (4/4) + E10b tại bàn AN06");
            return missing;
        }

        /// <summary>
        /// Opens Gate G06 at LOC11 safe zone (AP12) and commits CH06-CP03 so player can immediately engage AN07 (CH07).
        /// Strictly verifies core R bundle + H01 + H02 + H08 + PT03 + PT05, NEVER requiring E08 or PROP-HD03.
        /// </summary>
        internal static Task<CommitResult> OpenG06AtLoc11Async(RealityTransaction transaction, Vector3 feet)
        {
            var state = transaction.Current;
            if (state == null || state.chapter != "CH06" || state.layer != Reality.R || !GateService.G06(state))
                return Task.FromResult(CommitResult.PadRequired);
            if (state.Happened(EvG06Opened) && state.checkpoint == CheckpointLoc11Safe)
                return Task.FromResult(CommitResult.Applied);

            var next = state.Copy();
            next.layer = Reality.R;
            next.checkpoint = CheckpointLoc11Safe;
            next.Remember(EvG06Opened);
            return transaction.CommitAsync(next, feet, requiredPad: null, warp: false, geometryChanges: true);
        }
    }
}
