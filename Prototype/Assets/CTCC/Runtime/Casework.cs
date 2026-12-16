using System;
using System.Threading.Tasks;
using UnityEngine;

namespace CTCC
{
    public sealed class Casework
    {
        private readonly RealityTransaction reality;
        public Investigation State => reality.Current;
        public Casework(RealityTransaction reality) { this.reality = reality; }

        public CommitResult Begin(Vector3 feet, VisitSettings options)
        {
            var proposed = Investigation.New();
            proposed.settings = options;
            return reality.Commit(proposed, feet, warp: true, geometryChanges: true, newVisit: true);
        }

        public Task<CommitResult> OpenMailboxAsync()
        {
            if (State.chapter != "CH01" || State.layer != Reality.R)
                return Task.FromResult(CommitResult.PadRequired);
            if (State.Happened(E10aParts.MailboxOpened))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.Remember(E10aParts.MailboxOpened);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        /// <summary>
        /// Core v3.6.2 (DEC-V36-CH01-01 / DEC-V361-CH01-01) atomic mailbox pickup:
        /// Grants "E10a" + E10A_ENVELOPE + KEY_WING_C into bag and equips KEY_GATE directly in hand,
        /// with ZERO parts marked read (Acquisition != Inspect != Read). Also safely completes partial legacy saves without duplication.
        /// </summary>
        public CommitResult TakeMailboxPackage(Vector3 feet, bool equipGateKey = true)
        {
            if (!PrepareTakeMailboxPackage(equipGateKey, out var next))
                return State.Happened(E10aParts.MailboxPickedUp) ? CommitResult.Applied : CommitResult.PadRequired;
            return reality.Commit(next, feet);
        }

        public Task<CommitResult> TakeMailboxPackageAsync(bool equipGateKey = true)
        {
            if (!PrepareTakeMailboxPackage(equipGateKey, out var next))
                return Task.FromResult(State.Happened(E10aParts.MailboxPickedUp) ? CommitResult.Applied : CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        private bool PrepareTakeMailboxPackage(bool equipGateKey, out Investigation next)
        {
            next = null;
            if (State.chapter != "CH01" || State.layer != Reality.R) return false;
            bool alreadyAll = State.Happened(E10aParts.MailboxPickedUp) &&
                              State.Has("E10a") &&
                              InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope) &&
                              InventoryService.HasPhysical(State, BackpackCatalog.GateKey) &&
                              InventoryService.HasPhysical(State, BackpackCatalog.WingCKey);
            if (alreadyAll) return false;

            next = State.Copy();
            next.Remember(E10aParts.MailboxOpened);
            next.Remember(E10aParts.MailboxPickedUp);
            if (!next.Has("E10a"))
                EvidenceRegistry.Grant(next, "E10a", Reality.R, "LOC01");
            InventoryService.TryAcquire(next, BackpackCatalog.E10aEnvelope, Reality.R, "LOC01", out _);
            InventoryService.TryAcquire(next, BackpackCatalog.GateKey, Reality.R, "LOC01", out _);
            InventoryService.TryAcquire(next, BackpackCatalog.WingCKey, Reality.R, "LOC01", out _);
            if (equipGateKey)
                InventoryService.TryEquip(next, BackpackCatalog.GateKey);
            return true;
        }

        /// <summary>
        /// Explicit epistemic read commit for an individual E10a part (letter, signedAppointment, postponementSMS, publicReportSummary).
        /// Never auto-grants E10a or keys and never marks any other part as read.
        /// </summary>
        public Task<CommitResult> RecordE10aPartReadAsync(string partEvent, string viewedFlag = null)
        {
            if (string.IsNullOrEmpty(partEvent)) return Task.FromResult(CommitResult.PadRequired);
            var env = InventoryService.FindByDef(State, BackpackCatalog.E10aEnvelope);
            bool alreadyEvent = State.Happened(partEvent);
            bool alreadySmsAlias = partEvent != E10aParts.PostponementSms || State.Happened("E10a.SMSRead");
            bool alreadyFlag = string.IsNullOrEmpty(viewedFlag) || env == null || env.HasViewed(viewedFlag);
            if (alreadyEvent && alreadySmsAlias && alreadyFlag)
                return Task.FromResult(CommitResult.Applied);

            var next = State.Copy();
            next.Remember(partEvent);
            if (partEvent == E10aParts.PostponementSms)
                next.Remember("E10a.SMSRead");
            var nextEnv = InventoryService.FindByDef(next, BackpackCatalog.E10aEnvelope);
            if (nextEnv != null && !string.IsNullOrEmpty(viewedFlag))
                nextEnv.MarkViewed(viewedFlag);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        public Task<CommitResult> RecordSmsAppointmentViewedAsync()
        {
            bool already = State.Happened(E10aParts.SmsAppointmentViewed) &&
                           (!State.Happened(E10aParts.MailboxNoteViewed) || State.Happened(E10aParts.SignedAppointment));
            if (already)
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.Remember(E10aParts.SmsAppointmentViewed);
            E10aParts.TryCompleteSignedAppointment(next);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        public Task<CommitResult> RecordMailboxNoteViewedAsync()
        {
            var env = InventoryService.FindByDef(State, BackpackCatalog.E10aEnvelope);
            bool alreadyNote = State.Happened(E10aParts.MailboxNoteViewed);
            bool alreadyPair = !State.Happened(E10aParts.SmsAppointmentViewed) || State.Happened(E10aParts.SignedAppointment);
            bool alreadyFlag = env == null || env.HasViewed("SIGNED_APPT");
            if (alreadyNote && alreadyPair && alreadyFlag)
                return Task.FromResult(CommitResult.Applied);

            var next = State.Copy();
            next.Remember(E10aParts.MailboxNoteViewed);
            var nextEnv = InventoryService.FindByDef(next, BackpackCatalog.E10aEnvelope);
            nextEnv?.MarkViewed("SIGNED_APPT");
            E10aParts.TryCompleteSignedAppointment(next);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        public Task<CommitResult> RecordPhoneCallBayAsync()
        {
            if (State.Happened(E10aParts.PhoneCalledBay))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.Remember(E10aParts.PhoneCalledBay);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        /// <summary>
        /// Read-only epistemic inspection of an already-acquired E10a document layer.
        /// Core v3.6.2 (4.2): Reading documents can NEVER grant E10a, envelope, keys, or MailboxPickedUp.
        /// </summary>
        public Task<CommitResult> InspectE10aLayerAsync(int tabIndex, string pageKey, bool markSmsRead = false)
        {
            if (!InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope))
                return Task.FromResult(CommitResult.PadRequired);

            var next = State.Copy();
            bool changed = false;
            int clamped = Mathf.Clamp(tabIndex, 0, 3);
            if (next.e10aLastTab != clamped) { next.e10aLastTab = clamped; changed = true; }

            var env = InventoryService.FindByDef(next, BackpackCatalog.E10aEnvelope);
            if (env != null && !string.IsNullOrEmpty(pageKey) && env.MarkViewed(pageKey))
                changed = true;

            // Map explicit physical document inspection to its single corresponding epistemic source (zero cross-part auto-read!).
            if (pageKey == "SIGNED_APPT")
            {
                if (!next.Happened(E10aParts.MailboxNoteViewed)) { next.Remember(E10aParts.MailboxNoteViewed); changed = true; }
                if (E10aParts.TryCompleteSignedAppointment(next)) changed = true;
            }
            else if (pageKey == "LAN_LETTER" && !next.Happened(E10aParts.Letter))
            {
                next.Remember(E10aParts.Letter);
                changed = true;
            }
            else if (pageKey == "NEWSPAPER" && !next.Happened(E10aParts.PublicReportSummary))
            {
                next.Remember(E10aParts.PublicReportSummary);
                changed = true;
            }

            if (markSmsRead)
            {
                if (!next.Happened("E10a.SMSRead")) { next.Remember("E10a.SMSRead"); changed = true; }
                if (!next.Happened(E10aParts.PostponementSms)) { next.Remember(E10aParts.PostponementSms); changed = true; }
                if (env != null && env.MarkViewed("BAY_SMS")) changed = true;
            }
            return changed ? reality.CommitEvidenceAsync(next) : Task.FromResult(CommitResult.Applied);
        }

        public Task<CommitResult> AcquireItemAsync(string itemDefId, string location)
        {
            if (string.IsNullOrEmpty(itemDefId)) return Task.FromResult(CommitResult.PadRequired);
            // Core v3.6.2 (4.2): In CH01, the E10a package & outer keys can ONLY enter inventory atomically via TakeMailboxPackage.
            if (State.chapter == "CH01" &&
                itemDefId is (BackpackCatalog.E10aEnvelope or BackpackCatalog.GateKey or BackpackCatalog.WingCKey))
                return Task.FromResult(CommitResult.PadRequired);
            var existing = InventoryService.FindByDef(State, itemDefId);
            if (existing != null && existing.status != BackpackItemStatus.MemoryRef)
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            if (!InventoryService.TryAcquire(next, itemDefId, State.layer, location, out _))
                return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> EquipItemAsync(string itemDefId)
        {
            var currentEq = InventoryService.GetEquipped(State);
            if (string.IsNullOrEmpty(itemDefId) && currentEq == null)
                return Task.FromResult(CommitResult.Applied);
            if (!string.IsNullOrEmpty(itemDefId) && currentEq != null && currentEq.itemDefId == itemDefId)
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            if (!InventoryService.TryEquip(next, itemDefId))
                return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> PlaceItemAtAnchorAsync(string itemDefId, string anchorId)
        {
            var next = State.Copy();
            if (!InventoryService.TryPlaceAtAnchor(next, itemDefId, anchorId))
                return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> RetrieveItemFromAnchorAsync(string anchorId, bool equip = false)
        {
            var next = State.Copy();
            if (!InventoryService.TryRetrieveFromAnchor(next, anchorId, equip))
                return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> ReturnPaperToFixtureAsync(string itemDefId)
        {
            var next = State.Copy();
            if (!InventoryService.TryReturnToWorldFixture(next, itemDefId))
                return Task.FromResult(CommitResult.Applied);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> ToggleQuickSlotAsync(string itemDefId)
        {
            var next = State.Copy();
            if (!InventoryService.ToggleQuickSlot(next, itemDefId))
                return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> RecordLanNoticedAsync()
        {
            if (State.layer != Reality.B || !State.Happened("CH01-T03") || State.Happened("CH01-LAN-NOTICED"))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.Remember("CH01-LAN-NOTICED");
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        public Task<CommitResult> CompleteLanCinematicAsync()
        {
            if (State.layer != Reality.B || !State.Happened("CH01-T03"))
                return Task.FromResult(CommitResult.PadRequired);
            if (State.Happened("CH01-T04") && State.Happened("CH01-LAN-NOTICED"))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.Remember("CH01-LAN-NOTICED");
            next.Remember("CH01-T04");
            return reality.CommitEvidenceAsync(next);
        }

        private bool ValidateOuterGateUse(string presentedItemId)
        {
            if (State.chapter != "CH01" || State.layer != Reality.R)
                return false;
            if (!InventoryService.HasPhysical(State, BackpackCatalog.GateKey))
                return false;
            // Core v3.6.2 (4.3): Validate the ACTUAL presented/equipped item through WorldUseResolver at the service boundary,
            // rejecting KEY_WING_C or any unrelated item even when KEY_GATE sits in the bag!
            string effectiveItem = presentedItemId ?? InventoryService.GetEquipped(State)?.itemDefId ?? "";
            return WorldUseResolver.Resolve(State, effectiveItem, "GATE-CONG").Outcome == WorldUseOutcome.UnlockOuterGate;
        }

        public CommitResult OpenGate(Vector3 feet, string presentedItemId = null)
        {
            if (State.Happened("CH01-T02")) return CommitResult.Applied;
            if (!ValidateOuterGateUse(presentedItemId))
                return CommitResult.PadRequired;
            var next = PrepareOpenGate();
            return next == null ? CommitResult.Applied : reality.Commit(next, feet, geometryChanges: true);
        }

        public Task<CommitResult> OpenGateAsync(Vector3 feet, string presentedItemId = null)
        {
            if (State.Happened("CH01-T02")) return Task.FromResult(CommitResult.Applied);
            if (!ValidateOuterGateUse(presentedItemId))
                return Task.FromResult(CommitResult.PadRequired);
            var next = PrepareOpenGate();
            return next == null ? Task.FromResult(CommitResult.Applied) : reality.CommitAsync(next, feet, geometryChanges: true);
        }

        private Investigation PrepareOpenGate()
        {
            if (State.Happened("CH01-T02")) return null;
            var next = State.Copy();
            next.Remember("CH01-T02");
            next.checkpoint = "CH01-S1";
            // Stow gate key cleanly into bag after unlocking (never conjures a missing key).
            if (InventoryService.GetEquipped(next)?.itemDefId == BackpackCatalog.GateKey)
                InventoryService.UnequipAll(next);
            return next;
        }

        public CommitResult AtHub(Vector3 feet, out bool warp)
        {
            warp = false;
            if (!PrepareHub(out var next)) return CommitResult.Applied;
            return reality.Commit(next, feet, RealityTransaction.ReceptionDesk, geometryChanges: true);
        }

        public Task<CommitResult> AtHubAsync(Vector3 feet)
        {
            if (!PrepareHub(out var next)) return Task.FromResult(CommitResult.Applied);
            return reality.CommitAsync(next, feet, RealityTransaction.ReceptionDesk, geometryChanges: true);
        }

        private bool PrepareHub(out Investigation next)
        {
            next = null;
            if (State.chapter == "CH02") return false;
            var candidate = State.Copy();
            if (State.Happened("CH01-T02") && !State.Happened("CH01-T03"))
            {
                candidate.layer = Reality.B;
                candidate.checkpoint = "CH01-CP01";
                candidate.Remember("CH01-T03");
                // Director's Cut v2.0 (DEC-V37-AN01-02): Lan's multi-shot RPG talk scene is retired;
                // her single haunting encounter & Empty Chair Twist resolve atomically inside AN01 Act 1!
                // Minh places both hands on the 2012 reception ledger, stowing any held 2012 item before entering 2005 Layer B.
                InventoryService.UnequipAll(candidate);
                candidate.Remember("CH01-LAN-NOTICED");
                candidate.Remember("CH01-T04");
                next = candidate;
                return true;
            }
            if (GateService.G01(State) && !State.Happened("CH01-T08"))
            {
                candidate.layer = Reality.R;
                candidate.checkpoint = "CH01-CP03";
                candidate.Remember("CH01-T08");
                InventoryService.ReconcileLayerBoundToMemory(candidate);
                next = candidate;
                return true;
            }
            if (State.Happened("CH01-T09") && !State.Happened("CH01-T10"))
            {
                candidate.layer = Reality.R;
                candidate.chapter = "CH02";
                candidate.checkpoint = "CH01-CP04";
                candidate.Remember("CH01-T10");
                InventoryService.ReconcileLayerBoundToMemory(candidate);
                next = candidate;
                return true;
            }
            return false;
        }

        public CommitResult Board(Vector3 feet)
        {
            if (!MayTakeBoard) return CommitResult.PadRequired;
            return State.Happened("CH01-T05") ? CommitResult.Applied :
                reality.Commit(PrepareBoard(), feet, geometryChanges: true);
        }

        private bool MayTakeBoard => State.layer == Reality.B && State.chapter == "CH01" && State.Happened("CH01-T03");

        public Task<CommitResult> BoardAsync(Vector3 feet)
        {
            if (!MayTakeBoard) return Task.FromResult(CommitResult.PadRequired);
            return State.Happened("CH01-T05") ? Task.FromResult(CommitResult.Applied) :
                reality.CommitAsync(PrepareBoard(), feet, geometryChanges: true);
        }

        private Investigation PrepareBoard()
        {
            var next = State.Copy();
            next.Remember("CH01-T04");
            next.Remember("CH01-LAN-NOTICED");
            next.Remember("CH01-T05");
            next.checkpoint = "CH01-CP01";
            next.RecordObservation(ObservationRegistry.F101Sheet, Reality.B, "LOC02", ObservationStage.Discovered);
            InventoryService.TryAcquire(next, BackpackCatalog.BoardAssignment, Reality.B, "LOC02", out _);
            return next;
        }

        public CommitResult EnterRoom(Vector3 feet) =>
            MayEnterRoom
                ? Record("CH01-T06", feet, "CH01-CP02") : CommitResult.Applied;

        private bool MayEnterRoom => State.chapter == "CH01" && State.Happened("CH01-T05");

        public Task<CommitResult> EnterRoomAsync(Vector3 feet) => MayEnterRoom
            ? RecordAsync("CH01-T06", feet, "CH01-CP02") : Task.FromResult(CommitResult.Applied);

        public CommitResult OutsideAttempt(Vector3 feet)
        {
            if (!PrepareOutsideAttempt(out var next)) return CommitResult.PadRequired;
            return reality.Commit(next, feet, warp: true, geometryChanges: true);
        }

        public Task<CommitResult> OutsideAttemptAsync(Vector3 feet)
        {
            if (!PrepareOutsideAttempt(out var next)) return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitAsync(next, feet, warp: true, geometryChanges: true);
        }

        private bool PrepareOutsideAttempt(out Investigation next)
        {
            next = null;
            if (State.chapter != "CH01" || !State.Happened("CH01-T08") || State.Happened("CH01-T09"))
                return false;
            next = State.Copy();
            next.checkpoint = "CH01-S7";
            next.Remember("CH01-T09");
            return true;
        }

        public CommitResult SwitchIn101(Vector3 feet)
        {
            if (!PrepareSwitch101(out var next)) return CommitResult.PadRequired;
            return reality.Commit(next, feet, RealityTransaction.WardClipboard, geometryChanges: true);
        }

        public Task<CommitResult> SwitchIn101Async(Vector3 feet)
        {
            if (!PrepareSwitch101(out var next)) return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitAsync(next, feet, RealityTransaction.WardClipboard, geometryChanges: true);
        }

        private bool PrepareSwitch101(out Investigation next)
        {
            next = null;
            if (State.chapter != "CH02") return false;
            next = State.Copy();
            next.layer = State.layer == Reality.R ? Reality.B : Reality.R;
            next.checkpoint = GateService.G02(State) ? "CH02-CP03" : "CH02-CP02";
            if (next.layer != Reality.B)
                InventoryService.ReconcileLayerBoundToMemory(next);
            return true;
        }

        internal bool CanSignAtDesk => CanRevise && (State.chapter == "CH02" ||
            State.Happened("CH01-T06") || State.f101.revision > 0);

        public bool CanRevise => State.Happened("CH01-T05") &&
            (State.chapter == "CH02" || State.layer == Reality.B && !State.Happened("CH01-T08"));

        internal Task<CommitResult> CompareHandoverAsync(string source, int index)
        {
            if (!HandoverReview.InWard(State) || !HandoverReview.CanRead(State, source))
                return Task.FromResult(CommitResult.PadRequired);
            var fields = HandoverReview.Fields(source);
            if (index < 0 || index >= fields.Length || !fields[index].Answers)
                return Task.FromResult(CommitResult.PadRequired);
            string id = HandoverReview.Compared(source);
            var proposed = PrepareRecord(id, null);
            return proposed == null ? Task.FromResult(CommitResult.Applied) : reality.CommitEvidenceAsync(proposed);
        }

        internal Task<CommitResult> KeepHandoverQuestionAsync(string topic, int revision, Vector3 feet)
        {
            if (!HandoverReview.InWard(State) || !GateService.G01(State) || revision != State.f101.revision ||
                !HandoverReview.Available(State, topic) || !reality.AtRequiredPlace(feet, RealityTransaction.ReceptionDesk))
                return Task.FromResult(CommitResult.PadRequired);
            if (HandoverReview.Choice(State) == topic) return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            // Only the selected reminder is replaceable. Preserve older revisions and once events.
            string key = HandoverReview.ChoiceKey(next);
            next.events.RemoveAll(e => e.StartsWith(key, StringComparison.Ordinal));
            next.Remember(key + topic);
            return reality.CommitEvidenceAsync(next);
        }

        public CommitResult Observe(string id, Vector3 feet, string location = null, ObservationStage stage = ObservationStage.Examined)
        {
            var result = PrepareObservation(id, location, stage, out var next);
            return next == null ? result : reality.Commit(next, feet);
        }

        public Task<CommitResult> ObserveAsync(string id, string location = null, ObservationStage stage = ObservationStage.Examined,
            string detail = null)
        {
            var result = PrepareObservation(id, location, stage, out var next);
            if (next == null)
                return result == CommitResult.Applied && detail != null
                    ? MarkObservationDetailAsync(id, detail) : Task.FromResult(result);
            if (detail != null) next.MarkObservationDetail(id, detail, false);
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> MarkObservationDetailAsync(string id, string detailId, bool flippedBack = false)
        {
            if (string.IsNullOrEmpty(id) || !State.Observed(id))
                return Task.FromResult(CommitResult.PadRequired);
            var existing = State.FindObservation(id);
            if (existing == null)
                return Task.FromResult(CommitResult.Applied);
            if ((!flippedBack || existing.flippedBack) && (string.IsNullOrEmpty(detailId) || existing.HasDetail(detailId)))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            if (!next.MarkObservationDetail(id, detailId, flippedBack))
                return Task.FromResult(CommitResult.Applied);
            if (CorroborationService.QaInjectEx01AutoSolveForTesting && CorroborationService.CanCorroborate0317(next))
                next.Remember(CorroborationService.Exception0317Event);
            return reality.CommitEvidenceAsync(next);
        }

        internal Task<CommitResult> WriteJournalNoteAsync(int index, JournalNote note)
        {
            if (index < -1 || index >= State.journalNotes.Count ||
                index == -1 && (note == null || State.journalNotes.Count >= JournalNote.MaxNotes))
                return Task.FromResult(CommitResult.PadRequired);
            if (note != null && !note.ValidFor(State))
                return Task.FromResult(CommitResult.PadRequired);
            var next = State.Copy();
            if (note == null) next.journalNotes.RemoveAt(index);
            else if (index == -1) next.journalNotes.Add(note);
            else next.journalNotes[index] = note;
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        internal Task<CommitResult> StorePropPoseAsync(string id, float openness)
        {
            if (!ScenePropPose.Known(id) || State.layer == Reality.M || !float.IsFinite(openness))
                return Task.FromResult(CommitResult.PadRequired);
            var next = State.Copy();
            var pose = next.FindPropPose(id, next.layer);
            if (pose == null)
            {
                pose = new ScenePropPose { id = id, layer = next.layer };
                next.sceneProps.Add(pose);
            }
            pose.openness = Mathf.Clamp01(openness);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        internal Task<CommitResult> ObserveF101ConsequenceAsync(int revision)
        {
            if (State.layer != Reality.B || revision < 1 || revision != State.f101.revision)
                return Task.FromResult(CommitResult.PadRequired);
            if (State.f101History[revision - 1].consequenceObserved)
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            next.f101History[revision - 1].consequenceObserved = true;
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        private CommitResult PrepareObservation(string id, string location, ObservationStage stage, out Investigation next)
        {
            next = null;
            var spec = ObservationRegistry.Get(id);
            if (spec == null) return CommitResult.PadRequired;
            string loc = !string.IsNullOrEmpty(location)
                ? location
                : (spec.AllowedLocations != null && spec.AllowedLocations.Length > 0 ? spec.AllowedLocations[0] : "LOC03");
            if (!ObservationRegistry.ValidProvenance(id, State.layer, loc, State.chapter))
                return CommitResult.PadRequired;
            var existing = State.FindObservation(id);
            if (State.Observed(id) && existing != null && existing.stage >= stage)
                return CommitResult.Applied;
            next = State.Copy();
            next.RecordObservation(id, State.layer, loc, stage);
            if (id == ObservationRegistry.StoppedClock0317)
                next.Remember("FS01");
            if (CorroborationService.QaInjectEx01AutoSolveForTesting && CorroborationService.CanCorroborate0317(next))
                next.Remember(CorroborationService.Exception0317Event);
            return CommitResult.Applied;
        }

        public static bool IsNearBed4Alcove(Vector3 feet) =>
            feet.x >= 8.2f && feet.x <= 13.7f && feet.z >= 1.8f && feet.z <= 6.2f && Mathf.Abs(feet.y) < 1.2f;

        private bool PrepareToggleF101Mark(string id, string hotspot, out Investigation next)
        {
            next = null;
            if (!CanRevise || !F101Annotations.IsHotspot(id, hotspot) || !HypothesisService.HasExaminedInLayerB(State, id))
                return false;
            next = State.Copy();
            var notes = next.f101Annotations;
            bool removing = notes.MarkedHotspot(id) == hotspot;
            notes.marks.RemoveAll(mark => mark.observationId == id);
            if (!removing) notes.marks.Add(new EvidenceAnnotation(id, hotspot));
            if (notes.linkFrom.observationId == id)
            {
                notes.linkFrom = default;
                notes.linkTo = default;
                next.events.Remove(F101Annotations.SpatialLinkEvent);
                next.events.Remove(F101Annotations.LegacyUiLinkEvent);
            }
            return true;
        }

        internal CommitResult ToggleF101Mark(string id, string hotspot, Vector3 feet) =>
            PrepareToggleF101Mark(id, hotspot, out var next)
                ? reality.Commit(next, feet)
                : CommitResult.PadRequired;

        internal Task<CommitResult> ToggleF101MarkAsync(string id, string hotspot) =>
            PrepareToggleF101Mark(id, hotspot, out var next)
                ? reality.CommitEvidenceAsync(next, publishGameplay: false)
                : Task.FromResult(CommitResult.PadRequired);

        private bool PrepareSpatialF101Link(EvidenceAnnotation first, EvidenceAnnotation second, Vector3 playerFeet, out Investigation next)
        {
            next = null;
            if (!CanRevise || State.layer != Reality.B || !IsNearBed4Alcove(playerFeet))
                return false;
            if (first.observationId == ObservationRegistry.Bed4Traces)
                (first, second) = (second, first);
            if (first.observationId != ObservationRegistry.Bed4Card || first.hotspotId != F101Annotations.Receiver ||
                second.observationId != ObservationRegistry.Bed4Traces || second.hotspotId != F101Annotations.TraceGroup)
                return false;
            if (!HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces) ||
                !HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card))
                return false;
            if (State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) != F101Annotations.Receiver)
                return false;
            bool carriesCard = InventoryService.HasPhysical(State, BackpackCatalog.PaperObs101B);
            bool besideHolder = Vector2.Distance(new Vector2(playerFeet.x, playerFeet.z), new Vector2(11.35f, 4.48f)) <= 2.85f;
            if (!carriesCard && !besideHolder)
                return false;

            var candidate = State.Copy();
            var notes = candidate.f101Annotations;
            notes.linkFrom = first;
            notes.linkTo = second;
            if (!notes.ValidFor(candidate))
                return false;
            candidate.Remember(F101Annotations.SpatialLinkEvent);
            candidate.events.Remove(F101Annotations.LegacyUiLinkEvent);
            next = candidate;
            return true;
        }

        internal CommitResult SetF101LinkSpatial(EvidenceAnnotation first, EvidenceAnnotation second, Vector3 playerFeet) =>
            PrepareSpatialF101Link(first, second, playerFeet, out var next)
                ? reality.Commit(next, playerFeet)
                : CommitResult.PadRequired;

        internal Task<CommitResult> SetF101LinkSpatialAsync(EvidenceAnnotation first, EvidenceAnnotation second, Vector3 playerFeet) =>
            PrepareSpatialF101Link(first, second, playerFeet, out var next)
                ? reality.CommitEvidenceAsync(next, publishGameplay: false)
                : Task.FromResult(CommitResult.PadRequired);

        internal Task<CommitResult> ClearF101LinkAsync()
        {
            if (!CanRevise) return Task.FromResult(CommitResult.PadRequired);
            var next = State.Copy();
            next.f101Annotations.linkFrom = default;
            next.f101Annotations.linkTo = default;
            next.events.Remove(F101Annotations.SpatialLinkEvent);
            next.events.Remove(F101Annotations.LegacyUiLinkEvent);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        internal Task<CommitResult> SetF101LinkFromUiAsync(EvidenceAnnotation first, EvidenceAnnotation second)
        {
            if (!CanRevise) return Task.FromResult(CommitResult.PadRequired);
            if (string.IsNullOrEmpty(first.observationId) && string.IsNullOrEmpty(second.observationId))
                return ClearF101LinkAsync();
            // Core v3.6.2 (Plan 4.5 / GAP-R3-06): In CH01, UI-only linking is strictly rejected at the backend.
            // Only CH02 F101 revision permits UI linking after Layer B was collapsed and revisited.
            if (string.Equals(State.chapter, "CH01", StringComparison.Ordinal))
                return Task.FromResult(CommitResult.PadRequired);
            if (first.observationId == ObservationRegistry.Bed4Traces)
                (first, second) = (second, first);
            var next = State.Copy();
            var notes = next.f101Annotations;
            notes.linkFrom = first;
            notes.linkTo = second;
            if (!notes.ValidFor(next)) return Task.FromResult(CommitResult.PadRequired);
            next.Remember(F101Annotations.LegacyUiLinkEvent);
            return reality.CommitEvidenceAsync(next, publishGameplay: false);
        }

        internal Task<CommitResult> SetF101LinkAsync(EvidenceAnnotation first, EvidenceAnnotation second) =>
            SetF101LinkFromUiAsync(first, second);

        public CommitResult SubmitF101(FormStatus decision, DeductionSubmission submission, Vector3 feet, out HypothesisEvaluation evaluation)
        {
            var status = PrepareSubmitF101(decision, submission, feet, out var next, out evaluation, out bool geometryChanged);
            if (next == null) return status;
            if (!evaluation.Accepted)
            {
                // Persist failed reasoning attempt for progressive hints, while still returning rejection status!
                reality.Commit(next, feet);
                return CommitResult.PadRequired;
            }
            return geometryChanged
                ? reality.Commit(next, feet, RealityTransaction.SigningDesk, geometryChanges: true)
                : reality.Commit(next, feet);
        }

        public async Task<(CommitResult Result, HypothesisEvaluation Evaluation)> SubmitF101DetailedAsync(
            FormStatus decision,
            DeductionSubmission submission,
            Vector3 feet)
        {
            var status = PrepareSubmitF101(decision, submission, feet, out var next, out var evaluation, out bool geometryChanged);
            if (next == null) return (status, evaluation);
            if (!evaluation.Accepted)
            {
                await reality.CommitEvidenceAsync(next);
                return (CommitResult.PadRequired, evaluation);
            }
            var result = geometryChanged
                ? await reality.CommitAsync(next, feet, RealityTransaction.SigningDesk, geometryChanges: true)
                : await reality.CommitEvidenceAsync(next);
            return (result, evaluation);
        }

        public async Task<CommitResult> SubmitF101Async(FormStatus decision, DeductionSubmission submission, Vector3 feet)
        {
            var pair = await SubmitF101DetailedAsync(decision, submission, feet);
            return pair.Result;
        }

        private CommitResult PrepareSubmitF101(
            FormStatus decision,
            DeductionSubmission submission,
            Vector3 feet,
            out Investigation next,
            out HypothesisEvaluation evaluation,
            out bool geometryChanged)
        {
            next = null;
            geometryChanged = false;
            evaluation = HypothesisEvaluation.Reject(HypothesisOutcome.ContradictsDecision, "Chưa thể ký phiếu", "Đặt phiếu lên quầy trực, bên phải ô kính.");
            if (!CanSignAtDesk || !reality.AtRequiredPlace(feet, RealityTransaction.SigningDesk))
                return CommitResult.PadRequired;

            var candidate = State.Copy();
            if (!FormService.ApplyWithReasoning(candidate, decision, submission, out evaluation))
            {
                // Persist failed F101 refutation attempt cleanly so contextual hints escalate after 2 failed tries!
                if (decision == FormStatus.Refuted)
                {
                    PuzzleService.RecordAttempt(candidate, HypothesisService.F101PuzzleId, false);
                    next = candidate;
                    geometryChanged = false;
                }
                return CommitResult.PadRequired;
            }

            if (candidate.f101.revision == State.f101.revision)
                return CommitResult.Applied;

            candidate.Remember("CH01-T07");
            if (candidate.chapter == "CH01")
                candidate.checkpoint = "CH01-CP02";
            next = candidate;
            geometryChanged = true;
            return CommitResult.Applied;
        }

        public Task<CommitResult> RecordDreadEventAsync(string dreadId)
        {
            if (string.IsNullOrEmpty(dreadId) || State.HasDreadEvent(dreadId))
                return Task.FromResult(CommitResult.Applied);
            var next = State.Copy();
            if (!next.MarkDreadEvent(dreadId))
                return Task.FromResult(CommitResult.Applied);
            return reality.CommitEvidenceAsync(next);
        }

        public CommitResult RecordDreadEvent(string dreadId, Vector3 feet)
        {
            if (string.IsNullOrEmpty(dreadId) || State.HasDreadEvent(dreadId))
                return CommitResult.Applied;
            var next = State.Copy();
            if (!next.MarkDreadEvent(dreadId))
                return CommitResult.Applied;
            return reality.Commit(next, feet);
        }

        public CommitResult SubmitEx01Timecode(Vector3 feet, string hhmm, string preferredContextId = null)
        {
            if (CorroborationService.IsCorroborated(State))
                return CommitResult.Applied;
            if (!CorroborationService.IsValidEx01Submission(State, hhmm, out var link, preferredContextId))
                return CommitResult.PadRequired;
            return CrossCheck0317Exception(feet, link);
        }

        public Task<CommitResult> SubmitEx01TimecodeAsync(string hhmm, string preferredContextId = null)
        {
            if (CorroborationService.IsCorroborated(State))
                return Task.FromResult(CommitResult.Applied);
            if (!CorroborationService.IsValidEx01Submission(State, hhmm, out var link, preferredContextId))
                return Task.FromResult(CommitResult.PadRequired);
            return CrossCheck0317ExceptionAsync(link);
        }

        public CommitResult CrossCheck0317Exception(Vector3 feet, TimelineConnection link)
        {
            var result = PrepareCrossCheck0317(link, out var next);
            return next == null ? result : reality.Commit(next, feet);
        }

        public Task<CommitResult> CrossCheck0317ExceptionAsync(TimelineConnection link)
        {
            var result = PrepareCrossCheck0317(link, out var next);
            return next == null ? Task.FromResult(result) : reality.CommitEvidenceAsync(next);
        }

        private CommitResult PrepareCrossCheck0317(TimelineConnection link, out Investigation next)
        {
            next = null;
            if (CorroborationService.IsCorroborated(State))
                return CommitResult.Applied;
            if (!CorroborationService.CanCorroborate0317(State) || !CorroborationService.Supported0317(State, link))
                return CommitResult.PadRequired;
            next = State.Copy();
            next.Remember(CorroborationService.Exception0317Event);
            next.exception0317Link = link;
            foreach (string ctxId in new[] { link.left, link.right, link.context })
            {
                var rec = next.FindObservation(ctxId);
                if (rec != null && rec.stage < ObservationStage.Corroborated)
                    rec.stage = ObservationStage.Corroborated;
            }
            return CommitResult.Applied;
        }

        public string MissingPhysicalObservations()
        {
            if (!State.Observed("LIST")) return "Đọc bản kê cạnh giường 3.";
            if (!State.Observed("SOCKETS")) return "Đếm các vị trí ổ cắm ở cuối phòng.";
            if (!State.Observed("WHEELS")) return "Xem dấu bánh trên sàn bên tủ kho.";
            return null;
        }

        public CommitResult SolvePz01(Vector3 feet)
        {
            var result = PreparePz01(out var next);
            return next == null ? result : reality.Commit(next, feet, geometryChanges: true);
        }

        public Task<CommitResult> SolvePz01Async(Vector3 feet)
        {
            var result = PreparePz01(out var next);
            return next == null ? Task.FromResult(result) : reality.CommitAsync(next, feet, geometryChanges: true);
        }

        private CommitResult PreparePz01(out Investigation next)
        {
            next = null;
            if (State.layer != Reality.R || State.chapter != "CH02" || MissingPhysicalObservations() != null)
                return CommitResult.PadRequired;
            if (State.Has("E12")) return CommitResult.Applied;
            next = State.Copy();
            EvidenceRegistry.Grant(next, "E12", Reality.R, "LOC03");
            next.checkpoint = "CH02-CP02";
            next.Remember("CH02-T03");
            return CommitResult.Applied;
        }

        public CommitResult Take(string id, Vector3 feet)
        {
            var result = PrepareEvidence(id, out var next);
            return next == null ? result : reality.Commit(next, feet);
        }

        public Task<CommitResult> TakeAsync(string id)
        {
            var result = PrepareEvidence(id, out var next);
            return next == null ? Task.FromResult(result) : reality.CommitEvidenceAsync(next);
        }

        private CommitResult PrepareEvidence(string id, out Investigation next)
        {
            next = null;
            if (!State.Has("E12") || State.layer != Reality.R || State.chapter != "CH02") return CommitResult.PadRequired;
            if (State.Has(id)) return CommitResult.Applied;
            var proposal = State.Copy();
            if (!EvidenceRegistry.Grant(proposal, id, Reality.R, "LOC03")) return CommitResult.PadRequired;
            InventoryService.SyncFromEvidence(proposal, id, "LOC03");
            next = proposal;
            return CommitResult.Applied;
        }

        public CommitResult VerifyAn(Vector3 feet)
        {
            var result = PrepareVerifyAn(out var next);
            return next == null ? result : reality.Commit(next, feet, RealityTransaction.WardClipboard, geometryChanges: true);
        }

        public Task<CommitResult> VerifyAnAsync(Vector3 feet)
        {
            var result = PrepareVerifyAn(out var next);
            return next == null ? Task.FromResult(result) :
                reality.CommitAsync(next, feet, RealityTransaction.WardClipboard, geometryChanges: true);
        }

        private CommitResult PrepareVerifyAn(out Investigation next)
        {
            next = null;
            if (!State.Has("E12") || !EvidenceRegistry.BundleComplete(State) || State.layer != Reality.R)
                return CommitResult.PadRequired;
            if (GateService.G02(State)) return CommitResult.Applied;
            next = State.Copy();
            next.VerifyPatientIdentity("C01", "Bé An");
            next.Remember("CH02-T05");
            next.Remember("G02.opened");
            next.checkpoint = "CH02-CP03";
            return CommitResult.Applied;
        }

        // ------------------------------------------------------------------
        // M3.0 REPRESENTATIVE CH03 ('NHỮNG CÁI TÊN BỊ XÓA') CASEWORK
        // ------------------------------------------------------------------

        public Task<CommitResult> BeginCh03Async(Vector3 feet)
        {
            if (!PrepareBeginCh03(out var next)) return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitAsync(next, feet, geometryChanges: true);
        }

        private bool PrepareBeginCh03(out Investigation next)
        {
            next = null;
            if (!GateService.G02(State)) return false;
            if (State.chapter != "CH02") return false;
            next = State.Copy();
            next.chapter = "CH03";
            next.layer = Reality.R;
            next.checkpoint = "CH03-CP01";
            return true;
        }

        public CommitResult TakeCh03Evidence(string id, string location, Vector3 feet)
        {
            var result = PrepareCh03Evidence(id, location, out var next);
            return next == null ? result : reality.Commit(next, feet);
        }

        public Task<CommitResult> TakeCh03EvidenceAsync(string id, string location)
        {
            var result = PrepareCh03Evidence(id, location, out var next);
            return next == null ? Task.FromResult(result) : reality.CommitEvidenceAsync(next);
        }

        private CommitResult PrepareCh03Evidence(string id, string location, out Investigation next)
        {
            next = null;
            if (State.chapter is not ("CH03" or "CH04") || State.layer != Reality.R) return CommitResult.PadRequired;
            if (State.Has(id)) return CommitResult.Applied;
            var proposal = State.Copy();
            if (!EvidenceRegistry.Grant(proposal, id, Reality.R, location))
                return CommitResult.PadRequired;
            InventoryService.SyncFromEvidence(proposal, id, location);
            if (id == EvidenceRegistry.PatientRegister)
                proposal.Remember("CH03-T02");
            else if (id == EvidenceRegistry.C12UnnamedBox)
            {
                // Canon CH03-Q03: Confirm C12 existence without ever fabricating a name.
                proposal.ConfirmPatientExistence("C12");
                proposal.Remember("CH03-T05");
                proposal.Remember("FS19");
            }
            next = proposal;
            return CommitResult.Applied;
        }

        public CommitResult AttemptCh03Pu01(string selectedCode, bool pairedNoteAndBag, Vector3 feet)
        {
            var result = PrepareCh03Pu01(selectedCode, pairedNoteAndBag, out var next, out bool solved);
            return next == null ? result : reality.Commit(next, feet, "AN03", false, solved);
        }

        public Task<CommitResult> AttemptCh03Pu01Async(string selectedCode, bool pairedNoteAndBag, Vector3 feet)
        {
            if (!reality.OnPad(feet, "AN03")) return Task.FromResult(CommitResult.PadRequired);
            var result = PrepareCh03Pu01(selectedCode, pairedNoteAndBag, out var next, out bool solved);
            if (next == null) return Task.FromResult(result);
            return solved
                ? reality.CommitAsync(next, feet, "AN03", false, true)
                : reality.CommitEvidenceAsync(next);
        }

        private CommitResult PrepareCh03Pu01(string selectedCode, bool pairedNoteAndBag, out Investigation next, out bool solved)
        {
            next = null;
            solved = false;
            if (State.chapter != "CH03" || State.layer != Reality.R ||
                !State.Has(EvidenceRegistry.PatientRegister) ||
                !State.Has(EvidenceRegistry.C02CareNote) ||
                !State.Has(EvidenceRegistry.C02YarnBag))
                return CommitResult.PadRequired;
            if (GateService.G03(State)) return CommitResult.Applied;

            next = State.Copy();
            bool correct = string.Equals(selectedCode, "C02", StringComparison.OrdinalIgnoreCase) && pairedNoteAndBag;
            PuzzleService.RecordAttempt(next, "CH03-PU01", correct);
            if (correct)
            {
                solved = true;
                next.ConfirmPatientExistence("C02");
                next.Remember("CH03-T03");
                next.Remember("G03.opened");
                next.checkpoint = "CH03-CP02";
            }
            return CommitResult.Applied;
        }

        public CommitResult SolveCh03Pu02OptionalIdentity(Vector3 feet) =>
            AttemptCh03Pu02OptionalIdentity("C02", feet);

        public Task<CommitResult> SolveCh03Pu02OptionalIdentityAsync() =>
            AttemptCh03Pu02OptionalIdentityAsync("C02");

        public CommitResult AttemptCh03Pu02OptionalIdentity(string selectedCode, Vector3 feet)
        {
            var result = PrepareCh03Pu02(selectedCode, out var next, out _);
            return next == null ? result : reality.Commit(next, feet);
        }

        public Task<CommitResult> AttemptCh03Pu02OptionalIdentityAsync(string selectedCode)
        {
            var result = PrepareCh03Pu02(selectedCode, out var next, out _);
            return next == null ? Task.FromResult(result) : reality.CommitEvidenceAsync(next);
        }

        private CommitResult PrepareCh03Pu02(string selectedCode, out Investigation next, out bool solved)
        {
            next = null;
            solved = false;
            if (State.chapter is not ("CH03" or "CH04") || State.layer != Reality.R || !State.PatientConfirmed("C02") ||
                !State.Has(EvidenceRegistry.C02DaughterLetter) || !State.Has(EvidenceRegistry.C02YarnBag) ||
                !State.Has(EvidenceRegistry.C02CareNote))
                return CommitResult.PadRequired;
            if (State.PatientIdentityVerified("C02")) return CommitResult.Applied;
            next = State.Copy();
            bool correct = string.Equals(selectedCode, "C02", StringComparison.OrdinalIgnoreCase);
            PuzzleService.RecordAttempt(next, "CH03-PU02", correct);
            if (correct)
            {
                solved = true;
                next.VerifyPatientIdentity("C02", "Bà Lành");
            }
            return CommitResult.Applied;
        }

        public CommitResult SwitchMemoryVignetteAn03(Vector3 feet)
        {
            if (!PrepareMemoryVignetteAn03(out var next)) return CommitResult.PadRequired;
            return reality.Commit(next, feet, "AN03", true, true);
        }

        public Task<CommitResult> SwitchMemoryVignetteAn03Async(Vector3 feet)
        {
            if (!PrepareMemoryVignetteAn03(out var next)) return Task.FromResult(CommitResult.PadRequired);
            return reality.CommitAsync(next, feet, "AN03", true, true);
        }

        private bool PrepareMemoryVignetteAn03(out Investigation next)
        {
            next = null;
            if (State.chapter != "CH03" || !GateService.G03(State)) return false;
            next = State.Copy();
            string cp = State.Happened("CH03-T06") ? "CH03-CP03" : "CH03-CP02";
            if (State.layer == Reality.R)
            {
                next.layer = Reality.M;
                next.checkpoint = cp;
                next.Remember("CH03-T04");
                InventoryService.RecordMemoryRef(next, BackpackCatalog.MemVignetteC02, "LOC07");
            }
            else if (State.layer == Reality.M)
            {
                next.layer = Reality.R;
                next.checkpoint = cp;
            }
            else return false;
            return true;
        }

        public CommitResult CompleteCh03(Vector3 feet)
        {
            if (!GateService.G03(State) || State.layer != Reality.R || !reality.OnPad(feet, "AP07"))
                return CommitResult.PadRequired;
            return Record("CH03-T07", feet, "CH03-CP04");
        }

        public Task<CommitResult> CompleteCh03Async(Vector3 feet)
        {
            if (!GateService.G03(State) || State.layer != Reality.R || !reality.OnPad(feet, "AP07"))
                return Task.FromResult(CommitResult.PadRequired);
            return RecordAsync("CH03-T07", feet, "CH03-CP04");
        }

        public Task<CommitResult> BeginCh04Async()
        {
            if (State.chapter != "CH03" || !GateService.G03(State) || !State.Happened("CH03-T07") ||
                !State.Happened("FS19"))
                return Task.FromResult(CommitResult.PadRequired);
            var next = State.Copy();
            next.chapter = "CH04";
            next.checkpoint = "CH04-CP01";
            next.Remember("CH04-T01");
            return reality.CommitEvidenceAsync(next);
        }

        public Task<CommitResult> SaveEmergencyAsync(Vector3 feet, bool finish, bool encounterActive,
            Action afterFlush = null)
        {
            if (!GateService.G02(State) || State.layer != Reality.R || !GatekeeperCameo.InEmergency(feet))
                return Task.FromResult(CommitResult.PadRequired);
            bool escaped = State.Happened("CH02-T06");
            if (!escaped && !encounterActive)
                return Task.FromResult(CommitResult.PadRequired);
            if (escaped && (!finish || State.Happened("M1-complete")))
                return Task.FromResult(CommitResult.Applied);

            var next = State.Copy();
            next.Remember("CH02-T06");
            if (finish)
            {
                next.Remember("M1-complete");
                next.checkpoint = "CH02-CP04";
            }
            return reality.CommitEvidenceAsync(next, afterFlush);
        }

        public CommitResult TakeSpareBattery(Vector3 feet) =>
            Record("CH01-BATTERY", feet);

        public CommitResult Complete(Vector3 feet) =>
            GateService.G02(State) ? Record("M1-complete", feet, "CH02-CP04") : CommitResult.PadRequired;

        public CommitResult UpdateSettings(VisitSettings options, Vector3 feet)
        {
            var proposed = State.Copy();
            proposed.settings = options;
            return reality.Commit(proposed, feet);
        }

        public CommitResult Record(string id, Vector3 feet, string checkpoint = null, bool geometryChanges = false)
        {
            var proposed = PrepareRecord(id, checkpoint);
            return proposed == null ? CommitResult.Applied : reality.Commit(proposed, feet, geometryChanges: geometryChanges);
        }

        public Task<CommitResult> RecordAsync(string id, Vector3 feet, string checkpoint = null, bool geometryChanges = false)
        {
            var proposed = PrepareRecord(id, checkpoint);
            if (proposed == null) return Task.FromResult(CommitResult.Applied);
            return geometryChanges
                ? reality.CommitAsync(proposed, feet, geometryChanges: true)
                : reality.CommitEvidenceAsync(proposed);
        }

        private Investigation PrepareRecord(string id, string checkpoint)
        {
            if (State.Happened(id)) return null;
            var proposed = State.Copy();
            proposed.Remember(id);
            if (checkpoint != null) proposed.checkpoint = checkpoint;
            return proposed;
        }
    }
}
