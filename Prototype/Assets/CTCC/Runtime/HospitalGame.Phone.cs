using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Core v3.6.2 + Phase 2.5 Diegetic 2012 Mobile Phone, Zero-Modal Gate Mailbox,
    /// CH01-D01 Lit-Lobby Two-Way Sight Guard, and Ch01JournalPolicy controller.
    /// - Mobile Phone is Minh's independent personal device owned from game start (0 coupling to Envelope).
    /// - Uses DiegeticPhone3D (live RenderTexture LCD + physically clickable 3D keypad, 0 sidebar by default).
    /// - Passive inbox NEVER auto-marks SMS read; opening each SMS on the physical LCD commits its exact flag.
    /// </summary>
    public sealed partial class HospitalGame
    {
        private DiegeticPhone3D phone3D;
        private bool phoneReturnToBackpack;
        private const string Ch01SmsReminderEvent = "CH01.B01.SmsReminderPlayed";
        private const string Ch01LitLobbyEvent = "CH01.B01.LitReceptionSeen";
        private const string Ch01SmsReminderHint = "[P] Xem điện thoại";
        private const string Ch01GateThought = "CH01-D01";
        private static readonly Vector3[] LitReceptionSamples =
        {
            // Counter face and the warm spill beneath the desk lamp in LOC02 R.
            new(2.12f, 1.44f, -4.05f),
            new(2.15f, 1.22f, -4.28f),
            new(2.85f, 1.31f, -3.86f)
        };
        private readonly RaycastHit[] ch01ReceptionSightHits = new RaycastHit[12];

        internal bool IsJournalAllowedOnAn01 => State != null && State.chapter != "CH01";
        internal bool IsJournalAllowedInBackpack => State != null && State.chapter != "CH01";
        internal bool IsDiegeticPhoneActive => phone3D != null && phone3D.IsOpen;

        private bool InCh01Opening =>
            State.chapter == "CH01" && State.layer == Reality.R && !State.Happened("CH01-T03");

        private bool Ch01OpeningInFreeView =>
            InCh01Opening && ActiveInputContext == InputContext.Exploration && !player.ExternalCameraControl;

        private void TickCh01GateSmsReminder()
        {
            if (!Ch01OpeningInFreeView || !player.IsMoving || State.Happened("CH01-T02") ||
                State.Happened(E10aParts.PostponementSms) || transaction.HasVisitEvent(Ch01SmsReminderEvent))
                return;

            // AP00 is 2.2 m out. Include the approach to the mailbox on the east pillar.
            Vector3 feet = player.Feet;
            if (Mathf.Abs(feet.x - 4f) > 2f || Mathf.Abs(feet.y) > .5f || feet.z < -21.65f || feet.z >= -20f)
                return;

            transaction.RecordVisitEvent(Ch01SmsReminderEvent);
            dialogueSaveAt = Time.unscaledTime;
            Vector3 pocket = feet + Vector3.up * .95f + player.transform.right * .20f;
            scene.atmosphere?.FromFiltered("phonePocketBuzz", pocket, .8f, 475f);
            ui.Caption(Ch01SmsReminderHint, 3.4f, essential: true);
        }

        internal bool IsLookingTowardLitLobby()
        {
            if (!InCh01Opening || player.Eye == null || (scene.IsAdditiveMode && !scene.HasZone("LOC02"))) return false;
            Vector3 feet = player.Feet;
            if (feet.x < -2.5f || feet.x > 10.5f || Mathf.Abs(feet.y) > .5f || feet.z < -26.5f || feet.z > -2.5f)
                return false;

            Camera eye = player.Eye;
            foreach (Vector3 sample in LitReceptionSamples)
            {
                Vector3 frame = eye.WorldToViewportPoint(sample);
                if (frame.z <= eye.nearClipPlane || frame.z >= eye.farClipPlane ||
                    frame.x < 0f || frame.x > 1f || frame.y < 0f || frame.y > 1f)
                    continue;
                if (HasClearViewOfLitReception(eye.transform.position, sample)) return true;
            }
            return false;
        }

        private bool HasClearViewOfLitReception(Vector3 origin, Vector3 sample)
        {
            Vector3 offset = sample - origin;
            float distance = offset.magnitude;
            int hitCount = Physics.RaycastNonAlloc(origin, offset / distance, ch01ReceptionSightHits,
                distance - .015f, HospitalScene.SightMask, QueryTriggerInteraction.Collide);
            if (hitCount == ch01ReceptionSightHits.Length) return false;
            for (int i = 0; i < hitCount; i++)
                if (!PassesThroughGateIronwork(ch01ReceptionSightHits[i], origin, sample)) return false;
            return true;
        }

        private bool PassesThroughGateIronwork(RaycastHit hit, Vector3 origin, Vector3 sample)
        {
            Transform hinge = scene.outerGate?.pivot;
            if (hinge == null || hit.collider.transform.parent != hinge || hit.collider.name != "Gate collider" ||
                !hit.collider.TryGetComponent<Renderer>(out var proxy) || proxy.enabled)
                return false;

            // The hero gate has a solid movement proxy over the openings between its iron bars.
            Vector3 from = hinge.InverseTransformPoint(origin);
            Vector3 to = hinge.InverseTransformPoint(sample);
            if (from.z * to.z >= 0f) return false;
            Vector3 atGate = Vector3.Lerp(from, to, from.z / (from.z - to.z));
            const float picketSpacing = 2.36f / 16f;
            float nearestPicket = Mathf.Round(atGate.x / picketSpacing) * picketSpacing;
            return atGate.y > .91f && atGate.y < 1.63f && atGate.x > .065f && atGate.x < 2.29f &&
                   Mathf.Abs(atGate.x - nearestPicket) > .017f;
        }

        internal void TickCh01LitLobbySight()
        {
            if (!Ch01OpeningInFreeView) return;
            if (!transaction.HasVisitEvent(Ch01LitLobbyEvent) && IsLookingTowardLitLobby())
            {
                transaction.RecordVisitEvent(Ch01LitLobbyEvent);
                dialogueSaveAt = Time.unscaledTime;
            }
            TryPresentCh01D01();
        }

        private bool Ch01GateThoughtDelivered =>
            State.transcript.Exists(entry => entry.LineId == Ch01GateThought) ||
            voice.Transcript.Any(entry => entry.LineId == Ch01GateThought);

        internal bool TryPresentCh01D01()
        {
            if (!Ch01OpeningInFreeView || !State.Happened(E10aParts.PostponementSms) ||
                !transaction.HasVisitEvent(Ch01LitLobbyEvent) || Ch01GateThoughtDelivered)
                return false;

            PresentLine(Ch01GateThought);
            dialogueSaveAt = Time.unscaledTime;
            return true;
        }

        private void OpenAn01ReadOnlyInCh01()
        {
            if (State == null || busy) return;
            if (!transaction.AtRequiredPlace(player.Feet, RealityTransaction.ReceptionDesk))
            {
                ui.Caption("Lại gần mặt sổ trực trên quầy tiếp nhận.", 2.8f, essential: true);
                return;
            }
            if (transaction.KeepManual())
            {
                scene.atmosphere?.From("signaturePen", player.Eye.transform.position + player.Eye.transform.forward * 0.35f, 0.58f);
                ui.Caption("Đã ghi mốc lưu tay tại sổ trực quầy. (Nhấn [N] xem sổ tay nhỏ)", 3.8f, essential: true);
            }
        }

        private void OpenPhone(int? tabOverride = null, bool returnToBackpack = false)
        {
            if (State == null || busy) return;
            ui.ClearCaption(Ch01SmsReminderHint);
            phoneReturnToBackpack = returnToBackpack;
            backpackStage?.Close();
            inspector?.Close();

            string smsApptCopy = !string.IsNullOrWhiteSpace(ch01WorldFirst?.smsAppointmentPropCopy)
                ? ch01WorldFirst.smsAppointmentPropCopy
                : "Minh à, dọn kho thanh lý tôi tìm thấy lá thư cũ cô Lan viết cho cậu hồi 2005. 11 giờ tối mai cậu ghé cổng phụ An Sinh lấy trước khi họ san phẳng. Nếu tôi chưa ra kịp thì chìa cổng và phong bì tôi để trong hộp thư cũ cạnh trụ cổng.";
            string smsPostponeCopy = !string.IsNullOrWhiteSpace(ch01WorldFirst?.smsPostponementPropCopy)
                ? ch01WorldFirst.smsPostponementPropCopy
                : Line("CH01-D15");
            if (string.IsNullOrWhiteSpace(smsPostponeCopy))
                smsPostponeCopy = "Tôi đang ở viện. Hoãn nhé, cậu đừng vào trong.";

            var phoneModel = scene.InspectTemplate("PHONE");
            if (qaFolder != null || phone3D == null || phoneModel == null)
            {
                OpenPhoneLargePrintAccessible(smsPostponeCopy, smsApptCopy);
                return;
            }

            // Start on Inbox by default so passive opening NEVER auto-marks SMS read!
            PhoneScreenMode startMode = PhoneScreenMode.Inbox;
            if (tabOverride == 1) startMode = PhoneScreenMode.ReadAppointmentSms;
            else if (tabOverride == 2) startMode = PhoneScreenMode.CallingBay;

            scene.atmosphere?.From("latchClick", player.Eye.transform.position + player.Eye.transform.forward * 0.28f, 0.34f);

            phone3D.Open(
                phoneModel,
                ActiveVolume(),
                smsPostponeCopy,
                smsApptCopy,
                State.Happened(E10aParts.PostponementSms),
                State.Happened(E10aParts.SmsAppointmentViewed),
                State.Happened(E10aParts.PhoneCalledBay),
                startMode,
                onEnterScreen: mode => OnDiegeticPhoneScreenEntered(mode, smsPostponeCopy),
                onDial: OnDiegeticPhoneDialBay,
                onClose: FinishPhone);

            // If explicitly opened directly to a specific SMS screen (tabOverride == 1), commit that exact read
            if (startMode == PhoneScreenMode.ReadAppointmentSms && !State.Happened(E10aParts.SmsAppointmentViewed))
                OnDiegeticPhoneScreenEntered(startMode, smsPostponeCopy);

            var chips = new[]
            {
                new ActionChoice("Chữ lớn [L]", () => OpenPhoneLargePrintAccessible(smsPostponeCopy, smsApptCopy)),
                new ActionChoice("Cất máy [Esc]", FinishPhone)
            };
            ui.ShowStandaloneOverlay(
                "Bấm phím trên máy hoặc ↑↓ chọn · Enter đọc · C gọi · Backspace quay lại · Cuộn chuột: lại gần / ra xa",
                FinishPhone,
                onClose: () => phone3D?.Close(),
                microChips: chips,
                onLargePrintKey: () => OpenPhoneLargePrintAccessible(smsPostponeCopy, smsApptCopy));
        }

        private void OnDiegeticPhoneScreenEntered(PhoneScreenMode mode, string smsPostponeCopy)
        {
            if (State == null) return;
            if (mode == PhoneScreenMode.ReadPostponeSms)
            {
                SaveCheckpoint(() => casework.RecordE10aPartReadAsync(E10aParts.PostponementSms, "BAY_SMS"), () =>
                {
                    voice?.RecordTranscriptOnly("CH01-D15", "Bảy (SMS · 22:48)", smsPostponeCopy);
                    phone3D?.SyncFlags(
                        State.Happened(E10aParts.PostponementSms),
                        State.Happened(E10aParts.SmsAppointmentViewed),
                        State.Happened(E10aParts.PhoneCalledBay));
                });
            }
            else if (mode == PhoneScreenMode.ReadAppointmentSms)
            {
                SaveCheckpoint(() => casework.RecordSmsAppointmentViewedAsync(), () =>
                {
                    phone3D?.SyncFlags(
                        State.Happened(E10aParts.PostponementSms),
                        State.Happened(E10aParts.SmsAppointmentViewed),
                        State.Happened(E10aParts.PhoneCalledBay));
                });
            }
        }

        private void OnDiegeticPhoneDialBay()
        {
            if (State == null) return;
            scene.atmosphere?.From("phoneRingNoAnswer", player.Eye.transform.position + player.Eye.transform.forward * 0.26f, 0.72f);
            SaveCheckpoint(() => casework.RecordPhoneCallBayAsync(), () =>
            {
                phone3D?.SyncFlags(
                    State.Happened(E10aParts.PostponementSms),
                    State.Happened(E10aParts.SmsAppointmentViewed),
                    State.Happened(E10aParts.PhoneCalledBay));
            });
        }

        private void OpenPhoneLargePrintAccessible(string smsPostponeCopy, string smsApptCopy)
        {
            phone3D?.Close();
            var choices = new List<ActionChoice>
            {
                new("Đọc tin nhắn báo hoãn (22:48)", () =>
                    SaveCheckpoint(() => casework.RecordE10aPartReadAsync(E10aParts.PostponementSms, "BAY_SMS"), () =>
                    {
                        voice?.RecordTranscriptOnly("CH01-D15", "Bảy (SMS · 22:48)", smsPostponeCopy);
                        ui.Show("TIN NHẮN ĐẾN · 22:48", "Chú Bảy (17/11/2012 · 22:48)",
                            "«" + smsPostponeCopy + "»",
                            new[]
                            {
                                new ActionChoice("Gọi chú Bảy", OnDiegeticPhoneDialBay),
                                new ActionChoice("Quay lại hộp thư", () => OpenPhoneLargePrintAccessible(smsPostponeCopy, smsApptCopy)),
                                new ActionChoice("Cất điện thoại", FinishPhone)
                            }, FinishPhone, largePrint: true);
                    })),
                new("Đọc tin nhắn hẹn (16/11)", () =>
                    SaveCheckpoint(() => casework.RecordSmsAppointmentViewedAsync(), () =>
                    {
                        ui.Show("TIN NHẮN ĐẾN · 16/11", "Chú Bảy (16/11/2012 · 19:15)",
                            "«" + smsApptCopy + "»",
                            new[]
                            {
                                new ActionChoice("Gọi chú Bảy", OnDiegeticPhoneDialBay),
                                new ActionChoice("Quay lại hộp thư", () => OpenPhoneLargePrintAccessible(smsPostponeCopy, smsApptCopy)),
                                new ActionChoice("Cất điện thoại", FinishPhone)
                            }, FinishPhone, largePrint: true);
                    })),
                new("Gọi chú Bảy", OnDiegeticPhoneDialBay),
            };
            if (qaFolder == null && phone3D != null)
                choices.Add(new ActionChoice("Quay lại điện thoại 3D", () => OpenPhone(null, phoneReturnToBackpack)));
            choices.Add(new ActionChoice("Cất điện thoại", FinishPhone));

            ui.Show("ĐIỆN THOẠI DI ĐỘNG", "Hộp thư đến (2 tin nhắn)",
                "• Chú Bảy · 22:48 — Tôi đang ở viện. Hoãn nhé...\n• Chú Bảy · 16/11 — Minh à, dọn kho thanh lý...",
                choices.ToArray(), FinishPhone, Image("Doc_PhoneScreen"), largePrint: true);
        }

        private void FinishPhone()
        {
            phone3D?.Close();
            inspector?.Close();
            bool backToBag = phoneReturnToBackpack;
            phoneReturnToBackpack = false;
            if (backToBag) OpenBackpack(BackpackCompartment.Tools);
            else CloseModal();
        }

        private void TickDiegeticPhone3D()
        {
            if (phone3D == null || !phone3D.IsOpen || !ui.IsStandaloneOverlay) return;
            phone3D.ProjectHotspots(projectedHotspotsBuf);
            // DEC-V49-DIEGETIC-INTERACT-01: no idle rings over the keypad; only the hovered key gets a quiet label.
            ui.Update3DHotspotMarkers(projectedHotspotsBuf, showIdleMarkers: false);
        }

        private void InteractGateMailbox(Transform source)
        {
            if (State == null || busy) return;
            Vector3 boxPos = source != null ? source.position : new Vector3(5.36f, 1.18f, -20.29f);

            bool pickedUp = State.Happened(E10aParts.MailboxPickedUp) &&
                            InventoryService.HasPhysical(State, BackpackCatalog.GateKey) &&
                            InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope) &&
                            InventoryService.HasPhysical(State, BackpackCatalog.WingCKey);
            if (pickedUp)
            {
                scene.atmosphere?.From("mailboxLatch", boxPos, 0.50f);
                ui.Caption("Hộp thư sắt đã trống.", 3.0f, true);
                return;
            }

            if (!State.Happened(E10aParts.MailboxOpened))
            {
                scene.atmosphere?.From("mailboxLatch", boxPos, 0.78f);
                scene.atmosphere?.From("mailboxLidCreak", boxPos, 0.72f);
                SaveCheckpoint(() => casework.OpenMailboxAsync(), () =>
                {
                    scene.PresentCasework(State);
                    ui.Caption("Nắp hộp thư sắt bật mở — bên trong có chìa cổng đồng treo ngoài phong bì và mảnh giấy nhắn gấp.", 4.0f, true);
                });
                return;
            }

            SaveCheckpoint(() => casework.TakeMailboxPackageAsync(equipGateKey: true), () =>
            {
                scene.atmosphere?.From("mailboxPackagePickup", boxPos, 0.85f);
                scene.PresentCasework(State);
                handPresenter?.SyncState(State, scene, hideViewModel: false);
                ui.Caption("Đã lấy chìa cổng phụ trên tay và cất phong bì cùng chìa cũ vào ba lô.", 4.2f, true);
            });
        }

        private string MailboxNoteCopy() => !string.IsNullOrWhiteSpace(ch01WorldFirst?.mailboxNotePropCopy)
            ? ch01WorldFirst.mailboxNotePropCopy
            : "Minh, tôi tìm được bản lưu bàn giao đêm ấy. Có một dòng về ca trực của cậu không khớp với sổ trực. Cậu nên tự xem tận mắt. Nếu chưa thấy tôi, vào quầy trực chờ. — Bảy";

        private void InspectMailboxExternalNote(Transform source)
        {
            if (State == null || busy || !State.Happened(E10aParts.MailboxOpened)) return;
            string noteCopy = MailboxNoteCopy();

            SaveCheckpoint(() => casework.RecordMailboxNoteViewedAsync(), () =>
            {
                var noteTex = Image("Doc_BayNote") ?? Image("Doc_BayEnvelopeFront");
                void CloseNote()
                {
                    inspector?.Close();
                    CloseModal();
                }
                void ShowLarge()
                {
                    inspector?.Close();
                    ui.Show("GIẤY NHẮN NGOÀI BÌ", "Giấy nhắn của chú Bảy", $"«{noteCopy}»",
                        new[] { new ActionChoice("Đặt lại", CloseNote) }, CloseNote, noteTex, largePrint: true);
                }

                if (qaFolder == null && inspector != null && noteTex != null)
                {
                    scene.atmosphere?.From("paper", player.Feet + Vector3.up, 0.55f);
                    inspector.Open(null, noteTex, (float)noteTex.width / Mathf.Max(1, noteTex.height), ActiveVolume(),
                        observationId: "E10a_MAILBOX_NOTE", source: source != null ? source.position : (Vector3?)null,
                        standaloneCenter: true, animateUnfold: true);
                    ui.ShowStandaloneOverlay("Kéo xoay · Cuộn thu phóng · L chữ lớn · Esc đặt lại", CloseNote,
                        onClose: () => inspector?.Close(),
                        microChips: new[] { new ActionChoice("Chữ lớn [L]", ShowLarge), new ActionChoice("Đặt lại [Esc]", CloseNote) },
                        onLargePrintKey: ShowLarge);
                }
                else
                {
                    ShowLarge();
                }
            });
        }
    }
}
