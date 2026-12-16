using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CTCC
{
    // DEC-F101-DESK-01. The ward keeps its evidence fixture. The signing kit lives on LOC02's counter.
    public sealed partial class HospitalGame
    {
        private enum An02View { Clipboard, RefuteBuilder, Ex01Timecode, Preview, Confirm }

        private static readonly string[] NoteScopeOptions =
        {
            "",
            "Giường 4 có dấu sử dụng, thẻ trống chữ ký nhận",
            "Giường 4 vẫn còn người lúc chốt ca",
            "Giường 4 đã chuyển, chỉ sót chữ ký thủ tục"
        };

        private static readonly string[] NoteVerdictOptions =
        {
            "",
            "chưa đủ căn cứ xác nhận số 0.",
            "người lập phiếu cố ý bỏ sót.",
            "ghi nhận riêng, không ảnh hưởng số 0."
        };

        private DiegeticAn02Surface an02Surface;
        private bool largePadInked, lastDrawnInk, leavingDesk;
        private int presentedRevision = -1;
        private SceneTarget presentedDesk;
        private bool AtCounterForm => an02Mode == An02PresentationMode.ReceptionCounter;
        private bool DeskInkReady => an02LargePrint || an02Surface?.IsActive != true
            ? largePadInked : an02Surface.PadInked && !an02Surface.CounterBusy;
        private bool HandMoving => AtCounterForm && !an02LargePrint && an02Surface?.CounterBusy == true;
        private bool an02Active;
        private bool an02LargePrint;
        private An02PresentationMode an02Mode = An02PresentationMode.ReceptionCounter;
        private An02View an02View;
        private FirstPerson.CameraPoseSnapshot an02SavedPose;
        private Vector3 an02CamTargetPos;
        private Quaternion an02CamTargetRot;
        private Quaternion an02PeekCamRot;
        private bool an02PeekToggled;
        private bool an02PeekHeld;
        private SigningTool an02ActiveTool = SigningTool.BluePen;
        private string an02ClippedObsId = "";
        private bool an02ContradictionBridged;
        private bool an02Ch06ShowingE01Front;
        private int an02NoteScopeIndex;
        private int an02NoteVerdictIndex;
        private bool an02Ex01Editing;
        private readonly int[] ex01Digits = { -1, -1, -1, -1 }; // H1, H2, M1, M2 (-1 = empty)
        private int ex01DigitCursor;
        private string ex01Feedback;
        private float an02SignProgress;
        private bool an02SignComplete;
        private bool an02AwaitKeyRelease;
        private float an02StampHoldProgress;
        private float an02Phantom0740Timer;
        private bool an02Phantom0740Triggered;
        private float an02NextNibSoundAt;
        private float an02ResistanceBurstTimer;
        private float an02OriginalFov = 62f;

        /// <summary>
        /// Core v3.6.2 D1: Task 02 (Bed 2 transfer comparison OBS101C) stays non-blocking by default
        /// while DEC-V36-CH01-02 remains pending approval.
        /// </summary>
        internal bool Task02HardGateEnabled => false;
        internal bool IsAn02Clipboard3DActive => an02Active;
        internal bool IsAn02DirectSurfaceActive => an02Active && an02Surface != null && an02Surface.IsActive;
        internal bool IsAn02ShoulderPeekActive => an02Active && (an02PeekHeld || an02PeekToggled);
        internal float An02ManualSignProgress => an02SignProgress;
        internal float An02ManualStampHold => an02StampHoldProgress;
        internal string An02ClippedDocumentId => an02ClippedObsId;
        internal bool An02ContradictionBridged => an02ContradictionBridged;
        internal bool An02Phantom0740Triggered => an02Phantom0740Triggered;
        internal An02PresentationMode An02CurrentMode => an02Mode;

        private void SyncCounterPresentation()
        {
            if (an02Surface == null || an02Surface.IsActive) return;
            var desk = scene.SigningDesk;
            bool show = live && casework != null && State != null && casework.CanSignAtDesk &&
                desk != null && desk.isActiveAndEnabled && !an02Active &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            if (scene.ReceptionBoard != null)
            {
                bool firstOffer = !live || casework == null || State == null || !State.Happened("CH01-T05");
                if (scene.ReceptionBoard.activeSelf != firstOffer) scene.ReceptionBoard.SetActive(firstOffer);
            }
            if (!show) { an02Surface.HideCounter(); return; }
            if (an02Surface.DeskPresented && presentedDesk == desk && presentedRevision == State.f101.revision) return;
            presentedDesk = desk;
            presentedRevision = State.f101.revision;
            an02Surface.PresentCounter(desk, Image("F101"), BuildCurrentAn02SurfaceState());
        }

        private void MoveToDeskTool(SigningTool tool)
        {
            if (!AtCounterForm || an02LargePrint || an02Surface?.IsActive != true) return;
            bool ready = tool == SigningTool.BluePen && !an02SignComplete;
            an02Surface.SigningHand.RequestTool(tool, ready, an02Surface.SignZoneUv, an02SignProgress, an02Surface.StampZoneUv);
        }

        private void InkDeskStamp()
        {
            if (!AtCounterForm || !an02SignComplete || reportDraft.Decision == FormStatus.Pending || busy || HandMoving || DeskInkReady) return;
            if (an02LargePrint || an02Surface?.IsActive != true) largePadInked = true;
            else if (!an02Surface.SigningHand.Dip()) return;
            an02AwaitKeyRelease = true;
            RenderAn02Clipboard3D();
        }

        private void ResetAn02ClipboardState()
        {
            leavingDesk = false;
            an02AwaitKeyRelease = false;
            horrorDirector?.SetDecisionTension(null, false);
            dreadDirector?.SetF101RitualActive(false);
            an02Surface?.Close();
            if (an02Active && player != null)
                player.RestoreCameraPose(an02SavedPose);
            an02Active = false;
            an02LargePrint = false;
            an02Mode = An02PresentationMode.ReceptionCounter;
            an02View = An02View.Clipboard;
            an02PeekToggled = false;
            an02PeekHeld = false;
            an02ActiveTool = SigningTool.BluePen;
            an02ClippedObsId = "";
            an02ContradictionBridged = false;
            an02Ch06ShowingE01Front = false;
            an02NoteScopeIndex = 0;
            an02NoteVerdictIndex = 0;
            an02Ex01Editing = false;
            ex01Digits[0] = ex01Digits[1] = ex01Digits[2] = ex01Digits[3] = -1;
            ex01DigitCursor = 0;
            ex01Feedback = null;
            an02SignProgress = 0f;
            an02SignComplete = false;
            an02StampHoldProgress = 0f;
            an02Phantom0740Timer = 0f;
            an02Phantom0740Triggered = false;
            an02ResistanceBurstTimer = 0f;
        }

        private void OpenAn02Clipboard3D()
        {
            if (State == null || !casework.CanSignAtDesk ||
                !transaction.AtRequiredPlace(player.Feet, RealityTransaction.SigningDesk))
            {
                ui.Toast("Phiếu bàn giao", "Đến đầu quầy bên phải ô kính để ký.", 3f);
                return;
            }
            inspector?.Close();
            an02Mode = An02PresentationMode.ReceptionCounter;

            // Record F101 sheet as Examined cleanly before marking/drafting (so zero-line hotspot is immediately markable).
            if (State.layer == Reality.B && !HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.F101Sheet))
            {
                SaveCheckpoint(() => casework.ObserveAsync(ObservationRegistry.F101Sheet, "LOC02", ObservationStage.Examined),
                    EnterAn02Clipboard3DImmediate);
                return;
            }
            EnterAn02Clipboard3DImmediate();
        }

        /// <summary>
        /// DEC-V47-F101-REBIRTH-01 Pillar 6: Opens the 3D Side-by-Side Director's Desk Mirror in CH06 (LOC08 AN06),
        /// placing the original 2005 E01-B (07:40 signature) beside Minh's actual CH01 F101 sheet (with firstDecision scar!).
        /// </summary>
        private void OpenCh06F101Mirror3D()
        {
            if (State == null || State.chapter != "CH06") { Ch06ReviewF101Modal(); return; }
            inspector?.Close();
            an02Mode = An02PresentationMode.Ch06DirectorDesk;
            an02Ch06ShowingE01Front = false;
            reportDraft = new F101Draft();
            an02SignProgress = 0f;
            an02SignComplete = false;
            an02StampHoldProgress = 0f;
            an02ActiveTool = SigningTool.BluePen;
            EnterAn02Clipboard3DImmediate();
        }

        private void EnterAn02Clipboard3DImmediate()
        {
            if (State == null) return;
            if (AtCounterForm && (!casework.CanSignAtDesk || scene.SigningDesk == null ||
                !transaction.AtRequiredPlace(player.Feet, RealityTransaction.SigningDesk))) return;

            if (!an02Active && player != null && player.Eye != null)
            {
                an02SavedPose = player.CaptureCameraPose();
                an02OriginalFov = Mathf.Clamp(Options.fov, 55f, 82f);
                an02Active = true;
                player.ExternalCameraControl = true;
                player.CanPlay = false;

                if (an02Mode == An02PresentationMode.ReceptionCounter)
                {
                    Vector3 origin = scene.SigningDesk.Contact;
                    an02CamTargetPos = origin + new Vector3(.244f, .534f, .022f);
                    an02CamTargetRot = Quaternion.LookRotation(origin + new Vector3(.044f, 0, .022f) - an02CamTargetPos, Vector3.up);
                    an02PeekCamRot = Quaternion.LookRotation(new Vector3(-.82f, .10f, -.64f), Vector3.up);
                }
                else
                {
                    // CH06 Director's Desk LOC08 framing (keeps room atmosphere alive in background)
                    an02CamTargetPos = player.Eye.transform.position;
                    an02CamTargetRot = player.Eye.transform.rotation;
                    an02PeekCamRot = an02CamTargetRot * Quaternion.Euler(-4f, 12f, 0f);
                }

                if (Options.reduceMotion || (qaFolder != null && Argument("-ctcc-qa-probe") != "f101-motion"))
                    player.Eye.transform.SetPositionAndRotation(an02CamTargetPos, an02CamTargetRot);
            }

            // Auto-sync any paper Minh physically clipped onto COMPARE_CLIP_AN02 before opening F101!
            if (an02Mode == An02PresentationMode.ReceptionCounter && string.IsNullOrEmpty(an02ClippedObsId))
            {
                var placed = InventoryService.GetPlacedAt(State, WorldAnchors.An02CompareClip);
                if (placed != null)
                {
                    string mapped = MapBackpackPaperToObservationId(placed.itemDefId);
                    if (!string.IsNullOrEmpty(mapped) && HypothesisService.HasExaminedInLayerB(State, mapped))
                        an02ClippedObsId = mapped;
                }
            }

            an02View = an02SignComplete ? An02View.Confirm : reportDraft.Decision != FormStatus.Pending
                ? An02View.Preview : An02View.Clipboard;
            if (AtCounterForm && !an02Ex01Editing) an02ActiveTool = SigningTool.BluePen;
            largePadInked = lastDrawnInk = false;
            an02PeekHeld = false;
            an02PeekToggled = false;
            an02StampHoldProgress = 0f;
            formFeedback = null;
            ex01Feedback = null;
            dreadDirector?.SetF101RitualActive(an02Mode == An02PresentationMode.ReceptionCounter);
            RenderAn02Clipboard3D();
        }

        private static string MapBackpackPaperToObservationId(string itemDefId) => itemDefId switch
        {
            BackpackCatalog.PaperObs101B => ObservationRegistry.Bed4Card,
            BackpackCatalog.PaperObs101C => ObservationRegistry.Bed2Transfer,
            BackpackCatalog.PaperObs101D => ObservationRegistry.Bed3Meds,
            BackpackCatalog.PaperShiftLog => ObservationRegistry.ShiftGuide,
            _ => ""
        };

        private void ExitAn02Clipboard3D(bool clearDraft)
        {
            bool wasCh06 = an02Mode == An02PresentationMode.Ch06DirectorDesk;
            horrorDirector?.SetDecisionTension(null, false);
            dreadDirector?.SetF101RitualActive(false);
            an02Surface?.Close();
            an02View = An02View.Clipboard;
            an02PeekHeld = false;
            an02PeekToggled = false;
            an02Ex01Editing = false;
            an02StampHoldProgress = 0f;
            an02Phantom0740Timer = 0f;
            an02ResistanceBurstTimer = 0f;
            formFeedback = null;
            ex01Feedback = null;
            if (clearDraft)
            {
                reportDraft = new F101Draft();
                an02LargePrint = false;
                an02ActiveTool = SigningTool.BluePen;
                an02ContradictionBridged = false;
                an02NoteScopeIndex = 0;
                an02NoteVerdictIndex = 0;
                an02SignProgress = 0f;
                an02SignComplete = false;
            }
            if (an02Active && player != null)
            {
                player.RestoreCameraPose(an02SavedPose);
                an02Active = false;
            }
            an02Mode = An02PresentationMode.ReceptionCounter;
            CloseModal();
            if (wasCh06 && State != null && State.chapter == "CH06")
                Ch06BayBoxAn06();
        }

        internal void TickAn02Clipboard3D()
        {
            if (leavingDesk) return;
            if (!an02Active) { SyncCounterPresentation(); return; }
            if (player?.Eye == null) return;
            if (AtCounterForm && scene.SigningDesk == null) { ExitAn02Clipboard3D(false); return; }
            if (!ui.IsModal)
            {
                dreadDirector?.SetF101RitualActive(false);
                an02Surface?.Close();
                player.RestoreCameraPose(an02SavedPose);
                an02Active = false;
                return;
            }

            float dt = an02Surface != null ? an02Surface.DeskDelta : Time.unscaledDeltaTime;
            var k = Keyboard.current;
            var mouse = Mouse.current;
            if (k == null || (!k.spaceKey.isPressed && !k.enterKey.isPressed))
                an02AwaitKeyRelease = false;

            if (!busy && !ui.ModalInputBlocked && !an02LargePrint)
            {
                an02PeekHeld = mouse != null && mouse.rightButton.isPressed;
                if (k != null && k.vKey.wasPressedThisFrame)
                    an02PeekToggled = !an02PeekToggled;
            }
            else
            {
                an02PeekHeld = false;
            }

            bool peeking = !an02LargePrint && (an02PeekHeld || an02PeekToggled);
            an02Surface?.SetPeekTarget(peeking ? 1f : 0f);
            float focus = AtCounterForm && !peeking && an02Surface != null ? an02Surface.ReadingAmount : 0;
            Vector3 target = an02CamTargetPos;
            if (AtCounterForm) target += peeking ? new Vector3(.29f, .021f, 0) : new Vector3(-.045f, -.063f, -.144f)*focus;
            Quaternion wantRot = peeking ? an02PeekCamRot : an02CamTargetRot;
            float camEase = Options.reduceMotion ? 1f : 1f - Mathf.Exp(-10f * dt);
            var eye = player.Eye;
            eye.transform.position = Vector3.Lerp(eye.transform.position, target, camEase);
            eye.transform.rotation = Quaternion.Slerp(eye.transform.rotation, wantRot, camEase);
            float full = Mathf.Max(56f, 2*Mathf.Rad2Deg*Mathf.Atan(.43f / (.485f * eye.aspect)));
            float wantFov = AtCounterForm && !peeking ? Mathf.Lerp(full, 47f, focus) : an02OriginalFov;
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, wantFov, camEase);

            if (an02Surface != null && an02Surface.IsActive)
            {
                if (!AtCounterForm) an02Surface.UpdateAnchorForCamera(player.Eye.transform.position, an02CamTargetRot);
                if (AtCounterForm && lastDrawnInk != DeskInkReady) RenderAn02Clipboard3D();
                an02Surface.InputBlocked = busy || ui.ModalInputBlocked;
                TickAn02AtmosphericEffects(dt);

                if (ui.IsStandaloneOverlay)
                {
                    bool handBusy = F101SignaturePlaying || peeking || HandMoving ||
                                    (an02Surface.SigningHand != null &&
                                     an02Surface.SigningHand.CurrentMode != MinhSigningHandController.ActionMode.HoverPen &&
                                     an02Surface.SigningHand.CurrentMode != MinhSigningHandController.ActionMode.HoverStamp);
                    if (handBusy)
                    {
                        ui.Hide3DHotspotMarkers();
                    }
                    else
                    {
                        an02Surface.ProjectHotspots(projectedHotspotsBuf);
                        ui.Update3DHotspotMarkers(projectedHotspotsBuf, showIdleMarkers: false, paperReading: true);
                    }
                }
            }

            // Keyboard tool shortcuts (1..5), EX01 graphite digits, [Space]/[Enter] hold-sign & hold-stamp, [F] lift 2-sided!
            if (!busy && !ui.ModalInputBlocked && !peeking && k != null)
            {
                if (!an02LargePrint)
                {
                    if (an02Surface == null || !an02Surface.IsActive || HandMoving) return;
                    if (k.zKey.wasPressedThisFrame && !an02Ex01Editing)
                        an02Surface.SetReadingClose(!an02Surface.ReadingClose);
                    if (an02Ex01Editing && !CorroborationService.IsCorroborated(State))
                    {
                        HandleEx01KeyboardDigits(k);
                        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                        {
                            an02AwaitKeyRelease = true;
                            SubmitAn02Ex01Timecode();
                        }
                        return;
                    }
                    else
                    {
                        // Tool tray quick keys 1..5
                        if (k.digit1Key.wasPressedThisFrame) HandleAn02SurfaceZoneClick("TOOL_PEN");
                        else if (k.digit2Key.wasPressedThisFrame) HandleAn02SurfaceZoneClick("TOOL_RED_PENCIL");
                        else if (k.digit3Key.wasPressedThisFrame) HandleAn02SurfaceZoneClick("TOOL_STAMP_A");
                        else if (k.digit4Key.wasPressedThisFrame) HandleAn02SurfaceZoneClick("TOOL_STAMP_B");
                        else if (k.digit5Key.wasPressedThisFrame) HandleAn02SurfaceZoneClick("TOOL_STAMP_C");
                    }

                    if (an02Mode == An02PresentationMode.ReceptionCounter && k.fKey.wasPressedThisFrame)
                    {
                        LiftF101SheetToInspector();
                        return;
                    }

                    // Accessible keyboard signing & stamping ([Space] or [Enter] when not editing EX01)
                    if (!an02Ex01Editing && !an02AwaitKeyRelease && (AtCounterForm || reportDraft.Decision != FormStatus.Pending))
                    {
                        bool holdKey = k.spaceKey.isPressed || k.enterKey.isPressed;
                        bool tapKey = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame;
                        bool easyTap = Options.alternateBindings || Options.reduceMotion;

                        if (!an02SignComplete)
                        {
                            if (easyTap && tapKey)
                                AdvanceManualSignature(1.0f, true);
                            else if (holdKey)
                                AdvanceManualSignature(dt * 0.85f, true);
                            else if (!an02Surface.IsHoldingSignPointer && an02Surface.SigningHand?.CurrentMode == MinhSigningHandController.ActionMode.ManualSign)
                                AdvanceManualSignature(0f, false);
                        }
                        else
                        {
                            if (AtCounterForm && !DeskInkReady)
                            {
                                if (tapKey) InkDeskStamp();
                            }
                            else if (easyTap && tapKey)
                                AdvanceManualStampHold(true, 1f);
                            else if (holdKey)
                                AdvanceManualStampHold(true, dt);
                            else if (!an02Surface.IsHoldingStampPointer && an02StampHoldProgress > 0f)
                                AdvanceManualStampHold(false, dt);
                        }
                    }
                }
                else if (an02View == An02View.Ex01Timecode)
                {
                    HandleEx01KeyboardDigits(k);
                }
            }
        }

        private void TickAn02AtmosphericEffects(float dt)
        {
            if (an02Surface == null || !an02Surface.IsActive) return;

            bool dirty = false;

            // Fleeting 0.40s Phantom "07:40 · AS-05-00" watermark decay on Branch A
            if (an02Phantom0740Timer > 0f)
            {
                an02Phantom0740Timer = Mathf.Max(0f, an02Phantom0740Timer - dt);
                dirty = true;
            }

            // Branch C AS-05 firewall resistance burst (18% fluorescent sag + cool 2012 rain-blue micro-bleed)
            if (an02ResistanceBurstTimer > 0f)
                an02ResistanceBurstTimer = Mathf.Max(0f, an02ResistanceBurstTimer - dt);

            float tremor = 0f;
            if (!Options.reduceMotion && reportDraft.Decision == FormStatus.Refuted && !an02SignComplete && an02SignProgress > 0.01f)
                tremor = Mathf.Lerp(0.45f, 0.85f, an02SignProgress);
            else if (!Options.reduceMotion && horrorDirector != null)
                tremor = horrorDirector.HandTremor01 * 0.45f;
            an02Surface.SetSomaticTremor(tremor);

            // Live tube-synced lighting on the clipboard paper!
            float tubeMul = 1f;
            Color tubeTint = an02Mode == An02PresentationMode.Ch06DirectorDesk
                ? new Color(0.95f, 0.90f, 0.80f)
                : new Color(0.90f, 0.96f, 0.92f);
            if (!Options.reduceMotion && an02ResistanceBurstTimer > 0f)
            {
                float u = Mathf.Clamp01(an02ResistanceBurstTimer / 0.45f);
                tubeMul = Mathf.Lerp(1f, 0.76f, u);
                tubeTint = Color.Lerp(tubeTint, new Color(0.68f, 0.80f, 0.96f), u * 0.65f);
            }
            an02Surface.SetAmbientTubeLighting(tubeMul, tubeTint);

            if (dirty)
                an02Surface.Redraw(BuildCurrentAn02SurfaceState());
        }

        private void HandleSignDragSample(float deltaProgress, bool pressing) =>
            AdvanceManualSignature(deltaProgress, pressing);

        private void HandleStampHoldSample(bool holding) =>
            AdvanceManualStampHold(holding, Time.unscaledDeltaTime);

        internal void AdvanceManualSignature(float deltaProgress, bool pressing)
        {
            if (busy || (!AtCounterForm && reportDraft.Decision == FormStatus.Pending) || an02SignComplete) return;
            if (AtCounterForm && (an02Surface?.IsActive != true || !an02Surface.SigningHand.ReadyToWrite))
            {
                if (pressing && !HandMoving && an02Surface?.SigningHand.HeldTool == SigningTool.BluePen)
                    MoveToDeskTool(SigningTool.BluePen);
                return;
            }

            if (!pressing)
            {
                an02Surface?.SigningHand?.SetManualSignState(an02Surface.SignZoneUv, an02SignProgress, pressing: false);
                return;
            }

            float prev = an02SignProgress;
            an02SignProgress = Mathf.Clamp01(an02SignProgress + Mathf.Max(0f, deltaProgress));
            if (an02SignProgress >= .98f) an02SignProgress = 1f;

            // Throttled tactile nib-on-paper sound while dragging/holding
            if (an02SignProgress > prev + 0.005f && Time.unscaledTime >= an02NextNibSoundAt)
            {
                an02NextNibSoundAt = Time.unscaledTime + 0.26f;
                Vector3 pos = AtCounterForm ? an02Surface.SigningHand.Tip : player.Eye.transform.position;
                string nibCue = reportDraft.Decision == FormStatus.Refuted ? "an01PhantomNib" : "signaturePen";
                scene.atmosphere?.From(nibCue, pos, reportDraft.Decision == FormStatus.Refuted ? 0.48f : 0.60f);
            }

            // Branch-specific psychological horror beats mid-signature!
            if (an02Mode == An02PresentationMode.ReceptionCounter)
            {
                if (reportDraft.Decision == FormStatus.Affirmed && !an02Phantom0740Triggered && an02SignProgress >= 0.46f)
                {
                    // Pillar 4 (Branch A): 0.40s fleeting "07:40 · AS-05-00" watermark bleed beneath Minh's ink + faint curtain rustle behind Bed 4!
                    an02Phantom0740Triggered = true;
                    an02Phantom0740Timer = Options.reduceMotion ? 0f : 0.42f;
                    scene.atmosphere?.From("curtainSlide", new Vector3(11.65f, 1.38f, 3.85f), 0.22f);
                    horrorDirector?.SetDecisionTension(FormStatus.Affirmed, atConfirmStep: true);
                }
                else if (reportDraft.Decision == FormStatus.Unverified && prev < 0.25f && an02SignProgress >= 0.25f)
                {
                    // Pillar 4 (Branch B): Liminal stasis — ceiling fan slows overhead
                    scene.motion?.SlowFans(5.0f);
                }
                else if (reportDraft.Decision == FormStatus.Refuted && prev < 0.35f && an02SignProgress >= 0.35f)
                {
                    // Pillar 4 (Branch C): AS-05 firewall resistance — tube ballast sag + 0.35s cool 2012 rain bleed!
                    an02ResistanceBurstTimer = Options.reduceMotion ? 0f : 0.45f;
                    scene.atmosphere?.From("switchDeadBuzz", player.Feet + Vector3.up * 2.2f, 0.22f);
                    if (!Options.reduceMotion) scene.atmosphere?.From("distantThunder", new Vector3(11.5f, 2.8f, 6.2f), 0.20f);
                    horrorDirector?.SetDecisionTension(FormStatus.Refuted, atConfirmStep: true);
                }
            }

            an02Surface?.SigningHand?.SetManualSignState(an02Surface.SignZoneUv, an02SignProgress, pressing: true);

            if (an02SignProgress >= 0.98f)
            {
                an02SignProgress = 1f;
                an02SignComplete = true;
                // A sustained press may finish the pen stroke, never also authorize the seal.
                an02AwaitKeyRelease = Keyboard.current is { } keyboard &&
                    (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed);
                an02View = An02View.Confirm;
                an02Surface?.SigningHand?.EndManualSign(completed: true);
                if (AtCounterForm)
                {
                    // A signature on its own is a draft. The player must reach for the wood separately.
                    an02Surface.SigningHand.ReturnToCounter();
                }
                else
                {
                    an02ActiveTool = StampToolForDecision(reportDraft.Decision);
                    an02Surface?.SigningHand?.SetTool(an02ActiveTool);
                }
                horrorDirector?.SetDecisionTension(reportDraft.Decision, atConfirmStep: true);
            }

            RenderAn02Clipboard3D();
        }

        private void AdvanceManualStampHold(bool holding, float dt)
        {
            if (busy || !an02SignComplete || reportDraft.Decision == FormStatus.Pending) return;

            if (AtCounterForm && (!DeskInkReady || HandMoving)) return;
            if (!holding)
            {
                if (an02StampHoldProgress > 0f)
                {
                    an02StampHoldProgress = 0f;
                    an02Surface?.SigningHand?.EndManualStamp();
                    if (AtCounterForm && IsAn02DirectSurfaceActive) an02Surface.SigningHand.ShowPressure(0);
                    RenderAn02Clipboard3D();
                }
                return;
            }

            // 0.55s heavy wooden compression before rubber seal slams down!
            float holdDuration = Options.reduceMotion ? 0.08f : 0.55f;
            an02StampHoldProgress = Mathf.Clamp01(an02StampHoldProgress + dt / holdDuration);
            if (AtCounterForm) an02Surface.SigningHand.ShowPressure(an02StampHoldProgress);
            else an02Surface?.SigningHand?.SetManualStampState(an02Surface.StampZoneUv, an02StampHoldProgress);
            RenderAn02Clipboard3D();

            if (an02StampHoldProgress >= 1f)
                CompleteManualStampNow();
        }

        private void CompleteManualStampNow()
        {
            if (busy || !an02SignComplete || reportDraft.Decision == FormStatus.Pending) return;
            if (AtCounterForm && (!DeskInkReady || an02StampHoldProgress < 1f)) return;
            an02StampHoldProgress = 1f;
            an02View = An02View.Confirm;
            if (an02Mode == An02PresentationMode.Ch06DirectorDesk)
            {
                StartCoroutine(CommitCh06MirrorRevision(reportDraft.Decision));
            }
            else
            {
                SyncBranchCDraftSourcesAndClaim();
                var submission = reportDraft.Submission(State.f101Annotations);
                StartCoroutine(SignAn02F101(reportDraft.Decision, submission));
            }
        }

        private static SigningTool StampToolForDecision(FormStatus decision) => decision switch
        {
            FormStatus.Affirmed => SigningTool.StampAffirmed,
            FormStatus.Unverified => SigningTool.StampUnverified,
            FormStatus.Refuted => SigningTool.StampRefuted,
            _ => SigningTool.BluePen
        };

        private void HandleEx01KeyboardDigits(Keyboard k)
        {
            if (CorroborationService.IsCorroborated(State)) return;
            int typed = ReadTypedDigit(k);
            if (typed >= 0)
            {
                int max = Ex01MaxDigitForSlot(ex01DigitCursor);
                ex01Digits[ex01DigitCursor] = Mathf.Clamp(typed, 0, max);
                if (IsAn02DirectSurfaceActive) an02Surface.SigningHand.WriteGraphite(ex01DigitCursor, ex01Digits[ex01DigitCursor]);
                if (ex01DigitCursor == 0 && ex01Digits[0] == 2 && ex01Digits[1] > 3)
                    ex01Digits[1] = 3;
                ex01DigitCursor = (ex01DigitCursor + 1) % 4;
                ex01Feedback = null;
                scene.atmosphere?.From("pencilTap", player.Feet + Vector3.up * 1.4f, 0.45f);
                // Auto-check submission naturally once all 4 handwritten graphite digits are entered on the margin!
                if (!an02LargePrint && ex01Digits[0] >= 0 && ex01Digits[1] >= 0 && ex01Digits[2] >= 0 && ex01Digits[3] >= 0)
                    SubmitAn02Ex01Timecode();
                else
                    RenderAn02Clipboard3D();
                return;
            }
            if (k.backspaceKey.wasPressedThisFrame)
            {
                ex01Digits[ex01DigitCursor] = -1;
                ex01DigitCursor = (ex01DigitCursor + 3) % 4;
                ex01Feedback = null;
                RenderAn02Clipboard3D();
                return;
            }
            if (k.leftArrowKey.wasPressedThisFrame)
            {
                ex01DigitCursor = (ex01DigitCursor + 3) % 4;
                RenderAn02Clipboard3D();
            }
            else if (k.rightArrowKey.wasPressedThisFrame)
            {
                ex01DigitCursor = (ex01DigitCursor + 1) % 4;
                RenderAn02Clipboard3D();
            }
        }

        private static int ReadTypedDigit(Keyboard k)
        {
            if (k.digit0Key.wasPressedThisFrame || k.numpad0Key.wasPressedThisFrame) return 0;
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame) return 1;
            if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) return 2;
            if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) return 3;
            if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) return 4;
            if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame) return 5;
            if (k.digit6Key.wasPressedThisFrame || k.numpad6Key.wasPressedThisFrame) return 6;
            if (k.digit7Key.wasPressedThisFrame || k.numpad7Key.wasPressedThisFrame) return 7;
            if (k.digit8Key.wasPressedThisFrame || k.numpad8Key.wasPressedThisFrame) return 8;
            if (k.digit9Key.wasPressedThisFrame || k.numpad9Key.wasPressedThisFrame) return 9;
            return -1;
        }

        private int Ex01MaxDigitForSlot(int slot) => slot switch
        {
            0 => 2,
            1 => ex01Digits[0] == 2 ? 3 : 9,
            2 => 5,
            _ => 9
        };

        private string FormatEx01Digits()
        {
            char D(int idx) => ex01Digits[idx] >= 0 ? (char)('0' + ex01Digits[idx]) : '-';
            return $"{D(0)}{D(1)}:{D(2)}{D(3)}";
        }

        private void StepEx01Digit(int slot, int delta)
        {
            int max = Ex01MaxDigitForSlot(slot);
            int cur = ex01Digits[slot];
            if (cur < 0) cur = delta >= 0 ? 0 : max;
            else cur = (cur + delta + (max + 1)) % (max + 1);
            ex01Digits[slot] = cur;
            if (IsAn02DirectSurfaceActive) an02Surface.SigningHand.WriteGraphite(slot, cur);
            if (slot == 0 && ex01Digits[0] == 2 && ex01Digits[1] > 3)
                ex01Digits[1] = 3;
            ex01DigitCursor = slot;
            ex01Feedback = null;
            RenderAn02Clipboard3D();
        }

        private void LiftF101SheetToInspector()
        {
            an02Surface?.Close();
            var spec = ObservationRegistry.Get(ObservationRegistry.F101Sheet);
            if (spec != null)
                OpenObservationInspector(spec, onReturn: EnterAn02Clipboard3DImmediate, returnLabel: "Quay lại bảng kẹp");
        }

        private void RenderAn02Clipboard3D()
        {
            if (State == null) { ExitAn02Clipboard3D(false); return; }
            if (an02Mode == An02PresentationMode.ReceptionCounter && !casework.CanRevise) { ExitAn02Clipboard3D(false); return; }

            bool atConfirm = an02SignComplete || an02View is (An02View.Preview or An02View.Confirm);
            horrorDirector?.SetDecisionTension(
                reportDraft.Decision != FormStatus.Pending ? reportDraft.Decision : null,
                atConfirm);

            // The reception desk and the CH06 mirror share the document renderer.
            bool useDirectSurface = !an02LargePrint && an02Surface != null && an02Surface.SigningHand?.IsMounted == true &&
                                    SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            if (useDirectSurface)
            {
                RenderAn02DirectSurface3D();
                return;
            }

            // Opt-in Accessible Large Print 130% (and headless fallback) sharing 100% identical state!
            an02Surface?.Close();
            if (an02Mode == An02PresentationMode.Ch06DirectorDesk) { Ch06ReviewF101Modal(); return; }
            if (an02View == An02View.Ex01Timecode) { RenderAn02Ex01MarginLarge(); return; }
            if (an02View == An02View.RefuteBuilder) { RenderAn02RefuteBuilderLarge(); return; }
            if (reportDraft.Decision != FormStatus.Pending && an02View is (An02View.Preview or An02View.Confirm)) { RenderAn02PreviewAndConfirmLarge(); return; }
            RenderAn02MainLarge();
        }

        private void RenderAn02DirectSurface3D()
        {
            bool openedNow = !an02Surface.IsActive;
            if (openedNow)
            {
                Vector3 camP = player?.Eye != null ? player.Eye.transform.position : an02CamTargetPos;
                if (AtCounterForm)
                    an02Surface.PresentCounter(scene.SigningDesk, Image("F101"), BuildCurrentAn02SurfaceState());
                else an02Surface.HideCounter();
                an02Surface.Open(camP, an02CamTargetRot, Image("F101"), ActiveVolume(), Options.reduceMotion, HandleAn02SurfaceZoneClick);
                an02Surface.OnSignDragSample = HandleSignDragSample;
                an02Surface.OnStampHoldSample = HandleStampHoldSample;
                if (AtCounterForm) an02Surface.OnDeskSettled = RenderAn02Clipboard3D;
            }
            var surfaceState = BuildCurrentAn02SurfaceState();
            an02Surface.InputBlocked = busy || ui.ModalInputBlocked;
            lastDrawnInk = DeskInkReady;
            an02Surface.Redraw(surfaceState);

            ActionChoice[] chips = an02Mode == An02PresentationMode.Ch06DirectorDesk
                ? new[]
                {
                    new ActionChoice("Lật E01-A/B", () => HandleAn02SurfaceZoneClick("CH06_FLIP_E01")),
                    new ActionChoice("Chữ lớn [L]", ToggleAn02LargePrint),
                    new ActionChoice("Đóng đối chiếu [Esc]", () => ExitAn02Clipboard3D(clearDraft: true))
                }
                : new[]
                {
                    new ActionChoice("Liếc [V]", () => { an02PeekToggled = !an02PeekToggled; }),
                    new ActionChoice("Đọc gần [Z]", () => an02Surface.SetReadingClose(!an02Surface.ReadingClose)),
                    new ActionChoice("Lật [F]", LiftF101SheetToInspector),
                    new ActionChoice("Chữ lớn [L]", ToggleAn02LargePrint),
                    new ActionChoice("Đặt xuống [Esc]", () => ExitAn02Clipboard3D(clearDraft: false))
                };

            string whisper;
            if (an02Mode == An02PresentationMode.Ch06DirectorDesk)
            {
                whisper = an02SignComplete
                    ? "Giữ chuột hoặc [Space] trên ô dấu (0,55s) để đóng dấu sửa F101 · Esc đóng"
                    : reportDraft.Decision != FormStatus.Pending
                        ? "Kéo bút qua dòng chữ ký (hoặc giữ Space) để ký sửa N. H. Minh · Esc hủy"
                        : "Soi bản gốc E01-B (07:40) cạnh tờ F101 CH01 · Chọn dấu dưới khay nếu muốn gạch sửa · Esc đóng";
            }
            else if (an02Ex01Editing)
            {
                whisper = "Ghi giờ bằng bốn chữ số   ·   [Enter] Đối chiếu   ·   [Esc] Đặt xuống";
            }
            else if (an02SignComplete && (reportDraft.Decision == FormStatus.Pending ||
                an02Surface.SigningHand.HeldTool != StampToolForDecision(reportDraft.Decision)))
            {
                whisper = "Lấy con dấu cạnh hộp mực   ·   [3] Đã bàn giao   [4] Chờ kiểm tra   [5] Sai lệch";
            }
            else if (an02SignComplete && !DeskInkReady)
            {
                whisper = "Chấm dấu vào hộp mực đỏ bên phải   ·   [Space] Chấm mực   ·   [Esc] Giữ nháp";
            }
            else if (an02SignComplete)
            {
                whisper = Options.reduceMotion || Options.alternateBindings
                    ? "Đã ký   ·   Nhấn [Space] lần nữa để đóng dấu   ·   [Esc] Giữ bản nháp"
                    : "Đã ký   ·   Thả rồi giữ [Space] hoặc ấn chuột trên ô dấu   ·   [Esc] Giữ bản nháp";
            }
            else if (an02Surface.CanSignHere)
            {
                whisper = Options.reduceMotion || Options.alternateBindings
                    ? "[Space] Ký tên   ·   [V] Nhìn lên   ·   [Esc] Giữ bản nháp"
                    : "Kéo bút qua dòng ký tên hoặc giữ [Space]   ·   [V] Nhìn lên";
            }
            else
            {
                whisper = "Lấy bút bi xanh cạnh phiếu để ký   ·   [1] Bút bi   [2] Chì đỏ   [Z] Đọc gần";
            }

            if (openedNow || !ui.IsStandaloneOverlay)
            {
                ui.ShowStandaloneOverlay(
                    whisper,
                    () => ExitAn02Clipboard3D(clearDraft: an02Mode == An02PresentationMode.Ch06DirectorDesk),
                    onClose: () =>
                    {
                        dreadDirector?.SetF101RitualActive(false);
                        an02Surface?.Close();
                    },
                    microChips: chips,
                    onLargePrintKey: ToggleAn02LargePrint,
                    backdropAlpha: 0.02f);
            }
            else
            {
                ui.SetStandaloneBottomWhisper(whisper);
            }
        }

        private void ToggleAn02LargePrint()
        {
            an02LargePrint = !an02LargePrint;
            largePadInked = false;
            an02StampHoldProgress = 0;
            RenderAn02Clipboard3D();
        }

        private An02SurfaceState BuildCurrentAn02SurfaceState()
        {
            bool zeroMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) == F101Annotations.Zero;
            bool hasObsA = HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces);
            bool hasObsB = HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card);
            bool cardMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) == F101Annotations.Receiver;
            var linkProv = F101Annotations.ResolveLinkProvenance(State);
            bool spatialLinked = State.f101Annotations.HasLink &&
                                 (linkProv == F101LinkProvenance.SpatialFieldVerified ||
                                  (State.chapter == "CH02" && linkProv != F101LinkProvenance.Unverified));
            bool ex01Solved = CorroborationService.IsCorroborated(State);

            var clipDocs = new List<An02ClipDocItem>(6);
            Texture clippedTex = null;
            string clippedLabel = "";

            if (an02Mode == An02PresentationMode.Ch06DirectorDesk)
            {
                clippedTex = Image(an02Ch06ShowingE01Front ? "Doc_Ch06_E01A_Front" : "Doc_Ch06_E01B_Back");
                clippedLabel = an02Ch06ShowingE01Front ? "E01-A (2005)" : "E01-B · AS-05B (07:40)";
            }
            else
            {
                string[] orderedClipIds =
                {
                    ObservationRegistry.Bed4Card,
                    ObservationRegistry.Bed2Transfer,
                    ObservationRegistry.Bed3Meds,
                    ObservationRegistry.ShiftGuide,
                    ObservationRegistry.WardOverflowNotice,
                    ObservationRegistry.ReceptionDrawerLog
                };
                for (int i = 0; i < orderedClipIds.Length; i++)
                {
                    string oid = orderedClipIds[i];
                    if (!HypothesisService.HasExaminedInLayerB(State, oid)) continue;
                    var spec = ObservationRegistry.Get(oid);
                    if (spec == null || string.IsNullOrEmpty(spec.FrontTexture)) continue;
                    var tex = Image(spec.FrontTexture);
                    if (tex == null) continue;
                    string tab = ShortClipTabName(oid);
                    clipDocs.Add(new An02ClipDocItem(oid, tab, tex));
                    if (string.Equals(oid, an02ClippedObsId, StringComparison.Ordinal))
                    {
                        clippedTex = tex;
                        clippedLabel = spec.Title;
                    }
                }
            }

            float phantomAlpha = an02Phantom0740Timer > 0f
                ? Mathf.Sin(Mathf.Clamp01(an02Phantom0740Timer / 0.42f) * Mathf.PI)
                : 0f;

            string scopeTxt = an02NoteScopeIndex >= 0 && an02NoteScopeIndex < NoteScopeOptions.Length ? NoteScopeOptions[an02NoteScopeIndex] : "";
            string verdictTxt = an02NoteVerdictIndex >= 0 && an02NoteVerdictIndex < NoteVerdictOptions.Length ? NoteVerdictOptions[an02NoteVerdictIndex] : "";

            return new An02SurfaceState(
                an02Mode,
                an02ActiveTool,
                reportDraft.Decision,
                State.f101.firstDecision,
                State.f101.current,
                State.f101.revision,
                zeroMarked,
                hasObsA,
                hasObsB,
                cardMarked,
                spatialLinked,
                an02ContradictionBridged,
                an02ClippedObsId,
                clippedTex,
                clippedLabel,
                an02Ch06ShowingE01Front,
                an02NoteScopeIndex,
                an02NoteVerdictIndex,
                scopeTxt,
                verdictTxt,
                an02Ex01Editing,
                ex01Solved,
                ex01Digits,
                ex01DigitCursor,
                an02SignProgress,
                an02SignComplete,
                an02StampHoldProgress,
                phantomAlpha,
                FormService.RefutationAvailable(State),
                clipDocs);
        }

        private static string ShortClipTabName(string obsId) => obsId switch
        {
            ObservationRegistry.Bed4Card => "AS-05B",
            ObservationRegistry.Bed2Transfer => "Giường 02",
            ObservationRegistry.Bed3Meds => "Giường 03",
            ObservationRegistry.ShiftGuide => "Quy chế",
            ObservationRegistry.WardOverflowNotice => "TB-101",
            ObservationRegistry.ReceptionDrawerLog => "Sổ ca",
            _ => obsId
        };

        /// <summary>
        /// Deterministic 1-to-1 mapping from the 2-slot handwritten clinical margin note (Scope x Verdict)
        /// onto the exact 5 canonical HypothesisService.F101Claims IDs (100% Save v7 backward compatible!).
        /// </summary>
        internal static string ResolveClaimFromClinicalNote(int scopeIdx, int verdictIdx)
        {
            if (scopeIdx == 0 && verdictIdx == 0) return "";
            if (scopeIdx == 2) return HypothesisService.ClaimPatientPresent;
            if (scopeIdx == 3) return HypothesisService.ClaimClericalOk;
            if (scopeIdx == 1)
            {
                return verdictIdx switch
                {
                    1 => HypothesisService.ClaimUnreliableZero,
                    2 => HypothesisService.ClaimFalsification,
                    3 => HypothesisService.ClaimBlankSignature,
                    _ => ""
                };
            }
            return verdictIdx switch
            {
                2 => HypothesisService.ClaimFalsification,
                3 => HypothesisService.ClaimBlankSignature,
                _ => ""
            };
        }

        private void SyncBranchCDraftSourcesAndClaim()
        {
            reportDraft.ClaimId = ResolveClaimFromClinicalNote(an02NoteScopeIndex, an02NoteVerdictIndex);
            if (State == null) return;
            if (HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.F101Sheet))
                reportDraft.Attach(ObservationRegistry.F101Sheet);
            if (an02ContradictionBridged || string.Equals(an02ClippedObsId, ObservationRegistry.Bed4Card, StringComparison.Ordinal))
            {
                if (HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card))
                    reportDraft.Attach(ObservationRegistry.Bed4Card);
            }
            var prov = F101Annotations.ResolveLinkProvenance(State);
            bool hasField = prov == F101LinkProvenance.SpatialFieldVerified ||
                            (State.chapter == "CH02" && prov != F101LinkProvenance.Unverified);
            if (hasField && HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces))
                reportDraft.Attach(ObservationRegistry.Bed4Traces);
        }

        private void HandleAn02SurfaceZoneClick(string zoneId)
        {
            if (State == null || busy || string.IsNullOrEmpty(zoneId)) return;

            if (zoneId == "INK_PAD") { InkDeskStamp(); return; }
            if (zoneId == "TOOL_GRAPHITE") zoneId = "EX01_MARGIN";
            if (AtCounterForm && HandMoving) return;
            if (AtCounterForm && zoneId is ("MARK_ZERO" or "MARK_CARD" or "LINK_CONTRADICTION" or "NOTE_SCOPE" or "NOTE_VERDICT"))
            {
                an02ActiveTool = an02Surface.SigningHand.HeldTool ?? SigningTool.BluePen;
                if (an02SignProgress > 0) ResetPartialSignatureForEdit();
            }
            if (AtCounterForm && an02SignComplete && (zoneId.StartsWith("MARK_", StringComparison.Ordinal) ||
                zoneId.StartsWith("EX01_", StringComparison.Ordinal) || zoneId is "TOOL_PEN" or "TOOL_RED_PENCIL"))
                ResetPartialSignatureForEdit();
            if (zoneId == "CH06_CLOSE") { ExitAn02Clipboard3D(clearDraft: true); return; }
            if (zoneId == "CH06_FLIP_E01")
            {
                an02Ch06ShowingE01Front = !an02Ch06ShowingE01Front;
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId == "LIFT_F101") { LiftF101SheetToInspector(); return; }
            if (zoneId == "LAN_MARGIN")
            {
                an02Surface?.SetReadingClose(!an02Surface.ReadingClose);
                return;
            }

            // Pick up a tool on the counter, or select it in the separate CH06 comparison.
            if (zoneId == "TOOL_PEN")
            {
                an02Ex01Editing = false;
                an02ActiveTool = SigningTool.BluePen;
                MoveToDeskTool(an02ActiveTool);
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId == "TOOL_RED_PENCIL")
            {
                an02Ex01Editing = false;
                an02ActiveTool = SigningTool.RedAuditPencil;
                MoveToDeskTool(an02ActiveTool);
                if (string.IsNullOrEmpty(an02ClippedObsId) && HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card))
                    an02ClippedObsId = ObservationRegistry.Bed4Card;
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId is ("TOOL_STAMP_A" or "OPT_A"))
            {
                ArmStampDecision(FormStatus.Affirmed, SigningTool.StampAffirmed);
                return;
            }
            if (zoneId is ("TOOL_STAMP_B" or "OPT_B"))
            {
                ArmStampDecision(FormStatus.Unverified, SigningTool.StampUnverified);
                return;
            }
            if (zoneId is ("TOOL_STAMP_C" or "OPT_C"))
            {
                if (an02Mode == An02PresentationMode.Ch06DirectorDesk)
                {
                    ArmStampDecision(FormStatus.Refuted, SigningTool.StampRefuted);
                    return;
                }
                TryArmBranchCRefutation();
                return;
            }

            // --- REAL PAPER-TO-PAPER CLIPPING & CONTRADICTION STRIKE ---
            if (zoneId.StartsWith("CLIP_", StringComparison.Ordinal))
            {
                an02Ex01Editing = false;
                an02ClippedObsId = zoneId.Substring(5);
                if (!string.Equals(an02ClippedObsId, ObservationRegistry.Bed4Card, StringComparison.Ordinal))
                    an02ContradictionBridged = false;
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId == "TEST_CLIP_CONTRADICTION")
            {
                DeliverIrrelevantClipSilentThought(an02ClippedObsId);
                return;
            }
            if (zoneId == "MARK_ZERO")
            {
                an02Ex01Editing = false;
                SaveCheckpoint(() => casework.ToggleF101MarkAsync(ObservationRegistry.F101Sheet, F101Annotations.Zero), () =>
                {
                    if (State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) != F101Annotations.Zero)
                        an02ContradictionBridged = false;
                    RenderAn02Clipboard3D();
                });
                return;
            }
            if (zoneId == "MARK_CARD")
            {
                an02Ex01Editing = false;
                SaveCheckpoint(() => casework.ToggleF101MarkAsync(ObservationRegistry.Bed4Card, F101Annotations.Receiver), () =>
                {
                    if (State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) != F101Annotations.Receiver)
                        an02ContradictionBridged = false;
                    RenderAn02Clipboard3D();
                });
                return;
            }
            if (zoneId == "LINK_CONTRADICTION")
            {
                HandleContradictionBridgeClick();
                return;
            }

            // --- 2-SLOT HANDWRITTEN CLINICAL MARGIN NOTE (REPLACES 5-CHOICE QUIZ!) ---
            if (zoneId == "NOTE_SCOPE")
            {
                an02Ex01Editing = false;
                an02NoteScopeIndex = (an02NoteScopeIndex % 3) + 1;
                ResetPartialSignatureForEdit();
                SyncBranchCDraftSourcesAndClaim();
                CheckAndWhisperClinicalNotePushback();
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId == "NOTE_VERDICT")
            {
                an02Ex01Editing = false;
                an02NoteVerdictIndex = (an02NoteVerdictIndex % 3) + 1;
                ResetPartialSignatureForEdit();
                SyncBranchCDraftSourcesAndClaim();
                CheckAndWhisperClinicalNotePushback();
                RenderAn02Clipboard3D();
                return;
            }

            // --- EX01 AUTHENTIC MARGIN GRAPHITE PENCIL ---
            if (zoneId == "EX01_MARGIN")
            {
                if (CorroborationService.IsCorroborated(State))
                {
                    ui.SilentThought("03:17 — trùng kim đồng hồ ngoài quầy và vết hằn mặt sau thẻ giường 4.", 4.2f);
                    return;
                }
                an02Ex01Editing = !an02Ex01Editing;
                an02ActiveTool = an02Ex01Editing ? SigningTool.GraphitePencil : SigningTool.BluePen;
                MoveToDeskTool(an02ActiveTool);
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId.StartsWith("EX01_D", StringComparison.Ordinal) && zoneId.Length == 7 &&
                int.TryParse(zoneId.Substring(6, 1), out int slot) && slot >= 0 && slot < 4)
            {
                an02Ex01Editing = true;
                an02ActiveTool = SigningTool.GraphitePencil;
                StepEx01Digit(slot, +1);
                return;
            }
            if (zoneId == "EX01_RESET")
            {
                ex01Digits[0] = ex01Digits[1] = ex01Digits[2] = ex01Digits[3] = -1;
                ex01DigitCursor = 0;
                ex01Feedback = null;
                RenderAn02Clipboard3D();
                return;
            }
            if (zoneId == "EX01_SUBMIT")
            {
                SubmitAn02Ex01Timecode();
                return;
            }

            // --- DETERMINISTIC QA / ACCESSIBILITY DIRECT SIGN & STAMP HOOKS ---
            if (zoneId == "SIGN_NAME")
            {
                AdvanceManualSignature(1.0f, true);
                return;
            }
            if (zoneId == "SIGN_STAMP")
            {
                CompleteManualStampNow();
                return;
            }
            if (zoneId == "SIGN_CANCEL")
            {
                ResetPartialSignatureForEdit();
                an02View = An02View.Clipboard;
                RenderAn02Clipboard3D();
            }
        }

        private void ArmStampDecision(FormStatus decision, SigningTool stampTool)
        {
            an02Ex01Editing = false;
            if (reportDraft.Decision != decision)
            {
                reportDraft.Decision = decision;
                if (!AtCounterForm || !an02SignComplete) ResetPartialSignatureForEdit();
                an02Phantom0740Triggered = false;
            }
            an02ActiveTool = AtCounterForm || an02SignComplete ? stampTool : SigningTool.BluePen;
            if (AtCounterForm)
            {
                MoveToDeskTool(stampTool);
                if (an02SignComplete && decision == FormStatus.Affirmed && !an02Phantom0740Triggered)
                {
                    an02Phantom0740Triggered = true;
                    an02Phantom0740Timer = Options.reduceMotion ? 0 : .42f;
                }
                if (an02SignComplete && decision == FormStatus.Unverified) scene.motion?.SlowFans(5f);
            }
            an02View = an02SignComplete ? An02View.Confirm : An02View.Preview;
            formFeedback = null;
            RenderAn02Clipboard3D();
        }

        private void TryArmBranchCRefutation()
        {
            an02Ex01Editing = false;
            if (string.IsNullOrEmpty(an02ClippedObsId) && HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card))
                an02ClippedObsId = ObservationRegistry.Bed4Card;

            // Rebuild clean authoritative source list strictly from physical clipped document + field verification
            reportDraft = new F101Draft { Decision = FormStatus.Refuted };
            SyncBranchCDraftSourcesAndClaim();
            var submission = reportDraft.Submission(State.f101Annotations);
            var eval = HypothesisService.EvaluateF101LiveCommit(State, FormStatus.Refuted, submission);
            if (!eval.Accepted)
            {
                reportDraft.Decision = FormStatus.Pending;
                an02ActiveTool = SigningTool.RedAuditPencil;
                an02View = An02View.Clipboard;
                formFeedback = eval.Message;
                string thought = !string.IsNullOrEmpty(eval.ProgressiveHint)
                    ? $"{eval.Message} — {eval.ProgressiveHint}"
                    : eval.Message;
                ui.SilentThought(thought, 5.4f);
                RenderAn02Clipboard3D();
                return;
            }

            if (!an02ContradictionBridged)
            {
                an02ContradictionBridged = true;
                scene.atmosphere?.From("clipTouch", player.Feet + Vector3.up * 1.4f, 0.52f);
            }
            if (!an02SignComplete) ResetPartialSignatureForEdit();
            else if (!Options.reduceMotion) an02ResistanceBurstTimer = .45f;
            an02ActiveTool = SigningTool.StampRefuted;
            MoveToDeskTool(an02ActiveTool);
            an02View = an02SignComplete ? An02View.Confirm : An02View.Preview;
            formFeedback = null;
            RenderAn02Clipboard3D();
        }

        private void HandleContradictionBridgeClick()
        {
            bool zeroMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) == F101Annotations.Zero;
            bool cardMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) == F101Annotations.Receiver;
            if (!zeroMarked || !cardMarked)
            {
                ui.SilentThought("Cần khoanh tròn số 0 trên F101 và ô người nhận trống trên thẻ AS-05B trước khi nối.", 4.6f);
                return;
            }

            var prov = F101Annotations.ResolveLinkProvenance(State);
            if (State.chapter == "CH01" && prov != F101LinkProvenance.SpatialFieldVerified)
            {
                ui.SilentThought("Chỉ mỗi tờ thẻ rời chưa nói được giường đó có thật sự được dùng đêm qua hay không — phải mang thẻ AS-05B ra sau rèm giường 4 đối chiếu tận mắt.", 5.8f);
                return;
            }

            if (State.chapter == "CH02" && !State.f101Annotations.HasLink)
            {
                var from = new EvidenceAnnotation(ObservationRegistry.Bed4Card, F101Annotations.Receiver);
                var to = new EvidenceAnnotation(ObservationRegistry.Bed4Traces, F101Annotations.TraceGroup);
                SaveCheckpoint(() => casework.SetF101LinkFromUiAsync(from, to), () =>
                {
                    an02ContradictionBridged = State.f101Annotations.HasLink;
                    if (an02ContradictionBridged)
                    {
                        an02ActiveTool = SigningTool.RedAuditPencil;
                        scene.atmosphere?.From("clipTouch", player.Feet + Vector3.up * 1.4f, 0.62f);
                        SyncBranchCDraftSourcesAndClaim();
                    }
                    RenderAn02Clipboard3D();
                });
                return;
            }

            an02ContradictionBridged = true;
            an02ActiveTool = SigningTool.RedAuditPencil;
            scene.atmosphere?.From("clipTouch", player.Feet + Vector3.up * 1.4f, 0.62f);
            SyncBranchCDraftSourcesAndClaim();
            RenderAn02Clipboard3D();
        }

        private void DeliverIrrelevantClipSilentThought(string obsId)
        {
            string msg = obsId switch
            {
                ObservationRegistry.Bed3Meds => "Phiếu thuốc giường 03 đã khóa xuất viện khớp với bản kê. Không phải chỗ vênh với con số 0.",
                ObservationRegistry.ReceptionDrawerLog => "Sổ phân ca chỉ ghi đêm đó thiếu người chạy buồng, không ghi giường nào còn dở bàn giao.",
                ObservationRegistry.Bed2Transfer => "Phiếu giường 02 có đủ hai chữ ký giao–nhận. Đây là mẫu chuẩn để so xem giường 4 đang thiếu gì.",
                ObservationRegistry.ShiftGuide => "Quy chế nhắc không được xác nhận số 0 khi giường tạm còn thiếu chữ ký nhận — mình cần kẹp chính tờ thẻ thiếu chữ ký lên.",
                ObservationRegistry.WardOverflowNotice => "Thông báo giải thích vì sao giường 4 không in sẵn trên F101 — mình vẫn cần kẹp thẻ rời AS-05B của giường 4.",
                _ => "Chi tiết trên tờ này chưa đụng tới chỗ vênh thật sự của con số 0 trên F101."
            };
            scene.atmosphere?.From("pencilTap", player.Feet + Vector3.up * 1.4f, 0.42f);
            ui.SilentThought(msg, 5.0f);
        }

        private void CheckAndWhisperClinicalNotePushback()
        {
            string claimId = ResolveClaimFromClinicalNote(an02NoteScopeIndex, an02NoteVerdictIndex);
            var spec = HypothesisService.GetClaim(claimId);
            if (spec != null && spec.FailureOutcome != HypothesisOutcome.Valid && !string.IsNullOrEmpty(spec.FailureDiagnostic))
                ui.SilentThought(spec.FailureDiagnostic, 5.2f);
        }

        private void ResetPartialSignatureForEdit()
        {
            an02SignProgress = 0f;
            an02SignComplete = false;
            an02StampHoldProgress = 0f;
            largePadInked = false;
            an02Surface?.SigningHand?.EndManualSign(completed: false);
            if (AtCounterForm && an02Surface?.IsActive == true) an02Surface.SigningHand.CancelImpression();
            an02Surface?.SigningHand?.EndManualStamp();
        }

        // ==================== OPT-IN ACCESSIBLE LARGE PRINT 130% VIEWS ====================

        private void RenderAn02MainLarge()
        {
            bool zeroMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) == F101Annotations.Zero;
            bool hasObsA = HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces);
            bool hasObsB = HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card);
            bool hasObsC = HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed2Transfer);
            bool cardMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) == F101Annotations.Receiver;
            var prov = F101Annotations.ResolveLinkProvenance(State);
            bool spatialLinked = State.f101Annotations.HasLink &&
                                 (prov == F101LinkProvenance.SpatialFieldVerified || (State.chapter == "CH02" && prov != F101LinkProvenance.Unverified));
            bool ex01Solved = CorroborationService.IsCorroborated(State);

            string revLine = State.f101.revision == 0
                ? "Trạng thái: Phiếu chưa đóng dấu"
                : $"Bản hiện hành: Lần {State.f101.revision} · {Status(State.f101.current)} (Vết dấu đầu tiên: {Status(State.f101.firstDecision)})";

            var sb = new StringBuilder();
            sb.AppendLine("Bệnh viện An Sinh · Phòng 101 · Ca đêm 18/11/2005");
            sb.AppendLine("Mực tím bên lề   “" + DiegeticAn02Surface.LanMargin + "”");
            sb.AppendLine(revLine);
            sb.AppendLine();
            sb.AppendLine("TỔNG HỢP BẢN KÊ: Bệnh nhân chưa bàn giao: 0" + (zeroMarked ? "   [✓ ĐÃ KHOANH SỐ 0]" : ""));
            sb.AppendLine("• 01 và 03 đã xuất viện. 02 chuyển Nội B, phiếu 19g20 đủ hai chữ ký.");
            if (hasObsC)
                sb.AppendLine("• Phiếu chuyển Giường 02: chuyển Nội B có đủ 2 chữ ký giao–nhận.");
            sb.AppendLine();
            sb.AppendLine("GHI NHẬN THỰC ĐỊA & ĐỐI CHIẾU:");
            if (!hasObsA && !hasObsB)
                sb.AppendLine("• Chưa có ghi nhận tại chỗ. Có thể ký theo bản kê hoặc để ngỏ.");
            else
            {
                if (hasObsA) sb.AppendLine("• Sau rèm giường 4: chăn bông gấp vội & đôi dép nhỏ.");
                if (hasObsB) sb.AppendLine("• Thẻ AS-05B giường 4 còn trống ô ký nhận" + (cardMarked ? " [✓ ĐÃ KHOANH Ô NHẬN]." : "."));
                if (hasObsA && hasObsB)
                    sb.AppendLine(spatialLinked ? "• Đã đối chiếu thẻ với dấu sử dụng tại chỗ."
                        : "• Chưa đối chiếu thẻ với dấu sử dụng tại chỗ.");
            }
            if (ex01Solved)
                sb.AppendLine("• Ghi bút chì lề giờ đối chiếu: ✓ 03:17.");
            if (!string.IsNullOrEmpty(formFeedback))
                sb.AppendLine().AppendLine("⚠ " + formFeedback);

            var choices = new List<ActionChoice>
            {
                new(Check(zeroMarked) + "Bút bi · Khoanh tròn dòng số 0 trên phiếu F101", () =>
                    SaveCheckpoint(() => casework.ToggleF101MarkAsync(ObservationRegistry.F101Sheet, F101Annotations.Zero), RenderAn02Clipboard3D)),
            };
            if (hasObsB)
            {
                choices.Add(new ActionChoice(Check(cardMarked) + "Chì đỏ · Khoanh ô người nhận trống trên thẻ AS-05B", () =>
                    SaveCheckpoint(() => casework.ToggleF101MarkAsync(ObservationRegistry.Bed4Card, F101Annotations.Receiver), RenderAn02Clipboard3D)));
            }

            choices.Add(new ActionChoice(Check(reportDraft.Decision == FormStatus.Affirmed) + "Dấu ĐÃ BÀN GIAO · 0 (Xác nhận 0 theo bảng kê)", () =>
            {
                ResetPartialSignatureForEdit();
                reportDraft.Decision = FormStatus.Affirmed;
                formFeedback = null;
                an02View = An02View.Preview;
                RenderAn02Clipboard3D();
            }));
            choices.Add(new ActionChoice(Check(reportDraft.Decision == FormStatus.Unverified) + "Dấu CHỜ KIỂM TRA (Chưa đủ căn cứ · giữ phiếu chờ)", () =>
            {
                ResetPartialSignatureForEdit();
                reportDraft.Decision = FormStatus.Unverified;
                formFeedback = null;
                an02View = An02View.Preview;
                RenderAn02Clipboard3D();
            }));
            choices.Add(new ActionChoice(Check(reportDraft.Decision == FormStatus.Refuted) + "Bút chì đỏ & Dấu SAI LỆCH (Kẹp giấy & viết Lời phê 2 ô)", () =>
            {
                ResetPartialSignatureForEdit();
                reportDraft.Decision = FormStatus.Refuted;
                formFeedback = null;
                an02View = An02View.RefuteBuilder;
                RenderAn02Clipboard3D();
            }));

            choices.Add(new ActionChoice(ex01Solved
                ? "Bút chì lề giờ đối chiếu (Đã ghi 03:17)"
                : "Bút chì lề giờ đối chiếu · Tự ghi HH:MM", () =>
            {
                an02View = An02View.Ex01Timecode;
                ex01Feedback = null;
                RenderAn02Clipboard3D();
            }));
            choices.Add(new ActionChoice("Nhấc tờ F101 soi 3D hai mặt", LiftF101SheetToInspector));
            if (qaFolder == null && an02Surface != null)
                choices.Add(new ActionChoice("Quay lại bảng kẹp 3D trực tiếp", ToggleAn02LargePrint));
            choices.Add(new ActionChoice("Đặt bảng xuống (giữ bản nháp)", () => ExitAn02Clipboard3D(clearDraft: false)));

            ui.Show("BẢNG KẸP PHÒNG 101  ·  CHỮ LỚN", "Phiếu bàn giao ca đêm F101", sb.ToString().TrimEnd(),
                choices.ToArray(), () => ExitAn02Clipboard3D(clearDraft: false), Image("F101"), largePrint: true);
        }

        private void RenderAn02RefuteBuilderLarge()
        {
            bool zeroMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) == F101Annotations.Zero;
            bool cardMarked = State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) == F101Annotations.Receiver;
            var prov = F101Annotations.ResolveLinkProvenance(State);
            bool spatialLinked = State.f101Annotations.HasLink &&
                                 (prov == F101LinkProvenance.SpatialFieldVerified || (State.chapter == "CH02" && prov != F101LinkProvenance.Unverified));

            var sb = new StringBuilder();
            sb.AppendLine("BIÊN BẢN ĐỐI CHIẾU SAI LỆCH · LỜI PHÊ 2 Ô");
            sb.AppendLine($"• Khoanh dòng số 0 trên F101: {(zeroMarked ? "✓ Đã khoanh" : "Chưa khoanh")}");
            if (Examined101(ObservationRegistry.Bed4Card))
                sb.AppendLine(cardMarked ? "• Đã khoanh ô người nhận trên AS-05B." : "• Xem lại ô ký nhận trên AS-05B.");
            sb.AppendLine(spatialLinked ? "• Đã đối chiếu tại chỗ." : "• Chưa có đối chiếu tại chỗ.");
            sb.AppendLine($"• Giấy đang kẹp đối chiếu: {(string.IsNullOrEmpty(an02ClippedObsId) ? "Chưa kẹp" : ShortClipTabName(an02ClippedObsId))}");
            sb.AppendLine();
            sb.AppendLine("LỜI PHÊ CỦA NGƯỜI TRỰC:");
            sb.AppendLine("  Ô 1 (Thực tế): " + (an02NoteScopeIndex > 0 ? NoteScopeOptions[an02NoteScopeIndex] : "[Chưa ghi]"));
            sb.AppendLine("  Ô 2 (Kết luận số 0): " + (an02NoteVerdictIndex > 0 ? NoteVerdictOptions[an02NoteVerdictIndex] : "[Chưa chốt]"));
            if (!string.IsNullOrEmpty(formFeedback))
                sb.AppendLine().AppendLine("⚠ " + formFeedback);

            var choices = new List<ActionChoice>();
            if (HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Card))
            {
                choices.Add(new ActionChoice(
                    (an02ClippedObsId == ObservationRegistry.Bed4Card ? "✓ " : "") + "Kẹp thẻ AS-05B (Giường 4) lên cạnh F101", () =>
                    {
                        an02ClippedObsId = ObservationRegistry.Bed4Card;
                        an02ContradictionBridged = zeroMarked && cardMarked && spatialLinked;
                        SyncBranchCDraftSourcesAndClaim();
                        RenderAn02Clipboard3D();
                    }));
            }
            choices.Add(new ActionChoice("Đổi Ô 1 (Thực tế ghi nhận)", () =>
            {
                an02NoteScopeIndex = (an02NoteScopeIndex % 3) + 1;
                SyncBranchCDraftSourcesAndClaim();
                formFeedback = null;
                RenderAn02Clipboard3D();
            }));
            choices.Add(new ActionChoice("Đổi Ô 2 (Kết luận về con số 0)", () =>
            {
                an02NoteVerdictIndex = (an02NoteVerdictIndex % 3) + 1;
                SyncBranchCDraftSourcesAndClaim();
                formFeedback = null;
                RenderAn02Clipboard3D();
            }));
            choices.Add(new ActionChoice("Chốt lời phê & chuyển sang ký N. H. Minh", ValidateAndPreviewAn02));
            choices.Add(new ActionChoice("Quay lại mặt phiếu", () =>
            {
                an02View = An02View.Clipboard;
                formFeedback = null;
                RenderAn02Clipboard3D();
            }));

            ui.Show("BẢNG KẸP PHÒNG 101  ·  ĐỐI CHIẾU SAI LỆCH", "Kẹp AS-05B & Lời phê 2 ô", sb.ToString().TrimEnd(),
                choices.ToArray(), () => { an02View = An02View.Clipboard; RenderAn02Clipboard3D(); }, Image("F101"), largePrint: true);
        }

        private void RenderAn02Ex01MarginLarge()
        {
            bool hasClock = CorroborationService.HasClock(State);
            bool hasCardTime = CorroborationService.HasCardTimestamp(State);
            bool hasShift = CorroborationService.TryResolveShiftContext(State, out string ctxId);
            bool solved = CorroborationService.IsCorroborated(State);
            string formatted = FormatEx01Digits();

            var sb = new StringBuilder();
            sb.AppendLine("BÚT CHÌ LỀ GIỜ ĐỐI CHIẾU (TÙY CHỌN)");
            sb.AppendLine("Ghi mốc giờ lặp lại giữa hiện trường và giấy tờ ca trực — không suy đoán thời điểm tử vong.");
            sb.AppendLine();
            sb.AppendLine($"• Đồng hồ quầy tiếp nhận: {(hasClock ? "✓ Đã quan sát" : "Chưa kiểm")}");
            sb.AppendLine($"• Vết hằn mặt sau thẻ AS-05B (soi nghiêng): {(hasCardTime ? "✓ Đã đọc vết hằn" : "Chưa soi mặt sau")}");
            sb.AppendLine($"• Tài liệu bối cảnh ca trực: {(hasShift ? "✓ " + (ObservationRegistry.Get(ctxId)?.Title ?? ctxId) : "Chưa kiểm")}");
            sb.AppendLine();

            var choices = new List<ActionChoice>();
            if (solved)
            {
                sb.AppendLine("✓ ĐÃ GHI BÚT CHÌ MỐC TRÙNG: 03:17");
                sb.AppendLine("Đồng hồ quầy và vết hằn mặt sau thẻ AS-05B trùng cùng một mốc giờ — chưa xác định sự kiện hay số phận người bệnh.");
            }
            else
            {
                sb.AppendLine($"MỐC GIỜ ĐANG VIẾT (HH:MM):   [ {formatted} ]   (ô đang chọn: #{ex01DigitCursor + 1})");
                if (!string.IsNullOrEmpty(ex01Feedback))
                    sb.AppendLine().AppendLine("⚠ " + ex01Feedback);

                string[] slotLabels = { "Giờ (chục)", "Giờ (đơn vị)", "Phút (chục)", "Phút (đơn vị)" };
                for (int i = 0; i < 4; i++)
                {
                    int slot = i;
                    string val = ex01Digits[slot] >= 0 ? ex01Digits[slot].ToString() : "-";
                    string curMark = ex01DigitCursor == slot ? "▸ " : "  ";
                    choices.Add(new ActionChoice($"{curMark}{slotLabels[slot]}: [{val}]  (+1)", () => StepEx01Digit(slot, +1)));
                }
                choices.Add(new ActionChoice("Xóa (--:--)", () =>
                {
                    ex01Digits[0] = ex01Digits[1] = ex01Digits[2] = ex01Digits[3] = -1;
                    ex01DigitCursor = 0;
                    ex01Feedback = null;
                    RenderAn02Clipboard3D();
                }));
                choices.Add(new ActionChoice($"Ghi bút chì mốc [{formatted}]", SubmitAn02Ex01Timecode));
            }
            choices.Add(new ActionChoice("Quay lại mặt phiếu F101", () =>
            {
                an02View = An02View.Clipboard;
                ex01Feedback = null;
                RenderAn02Clipboard3D();
            }));

            ui.Show("BẢNG KẸP PHÒNG 101  ·  MỐC GIỜ", "Ghi bút chì lề (HH:MM)", sb.ToString().TrimEnd(),
                choices.ToArray(), () => { an02View = An02View.Clipboard; RenderAn02Clipboard3D(); }, Image("F101"), largePrint: true);
        }

        private void SubmitAn02Ex01Timecode()
        {
            if (CorroborationService.IsCorroborated(State)) return;
            if (!CorroborationService.CanCorroborate0317(State))
            {
                ex01Feedback = !CorroborationService.HasClock(State)
                    ? "Cần kiểm trực tiếp chiếc đồng hồ treo sau quầy tiếp nhận trước."
                    : !CorroborationService.HasCardTimestamp(State)
                        ? "Cần soi nghiêng (hoặc mở bản chữ lớn) mặt sau thẻ AS-05B để đọc vết hằn giờ trước."
                        : "Cần xem thêm một tài liệu bối cảnh ca trực (sổ ngăn kéo quầy hoặc quy chế/thông báo phòng nhân viên) trước khi ghi mốc ngoại lệ.";
                if (!an02LargePrint) ui.SilentThought(ex01Feedback, 5.2f);
                RenderAn02Clipboard3D();
                return;
            }
            string raw = FormatEx01Digits();
            if (string.IsNullOrEmpty(CorroborationService.NormalizeTimecode(raw)))
            {
                ex01Feedback = "Cần ghi đủ 4 chữ số giờ và phút hợp lệ (00:00–23:59).";
                if (!an02LargePrint) ui.SilentThought(ex01Feedback, 4.2f);
                RenderAn02Clipboard3D();
                return;
            }
            SaveCheckpoint(() => casework.SubmitEx01TimecodeAsync(raw), () =>
            {
                if (CorroborationService.IsCorroborated(State))
                {
                    Vector3 pos = player != null ? player.Feet + Vector3.up * 1.4f : Vector3.zero;
                    scene.atmosphere?.From("signaturePen", pos, 0.70f);
                    scene.atmosphere?.From("clockEegHum", pos, 0.42f);
                    an02Ex01Editing = false;
                    an02ActiveTool = SigningTool.BluePen;
                    ex01Feedback = null;
                    ui.Toast("ĐÃ GHI BÚT CHÌ LỀ · 03:17",
                        "Mốc 03:17 trùng giữa đồng hồ quầy và vết hằn mặt sau thẻ AS-05B (chưa xác định sự kiện hay giờ tử vong).", 5.5f);
                }
                else
                {
                    ex01Feedback = $"Mốc [{raw}] chưa khớp với giờ trên đồng hồ quầy và vết hằn mặt sau thẻ AS-05B.";
                    if (!an02LargePrint) ui.SilentThought(ex01Feedback, 4.8f);
                }
                RenderAn02Clipboard3D();
            });
        }

        private void ValidateAndPreviewAn02()
        {
            if (reportDraft.Decision == FormStatus.Refuted)
                SyncBranchCDraftSourcesAndClaim();
            var submission = reportDraft.Submission(State.f101Annotations);
            var eval = HypothesisService.EvaluateF101LiveCommit(State, reportDraft.Decision, submission);
            if (!eval.Accepted)
            {
                formFeedback = eval.Message;
                if (!string.IsNullOrEmpty(eval.ProgressiveHint))
                    formFeedback += "\nGợi ý: " + eval.ProgressiveHint;
                RenderAn02Clipboard3D();
                return;
            }
            formFeedback = null;
            an02View = An02View.Preview;
            RenderAn02Clipboard3D();
        }

        private void RenderAn02PreviewAndConfirmLarge()
        {
            bool confirmStep = an02View == An02View.Confirm;
            if (reportDraft.Decision == FormStatus.Refuted)
                SyncBranchCDraftSourcesAndClaim();
            var submission = reportDraft.Submission(State.f101Annotations);
            var sb = new StringBuilder();
            sb.AppendLine(confirmStep ? "BƯỚC 2/2 · ĐÓNG DẤU GỖ CA TRỰC" : "BƯỚC 1/2 · KÝ TÊN N. H. MINH");
            sb.AppendLine();
            sb.AppendLine(FormNotation(reportDraft.Decision));
            sb.AppendLine("Mực tím bên lề   “" + DiegeticAn02Surface.LanMargin + "”");
            if (reportDraft.Decision == FormStatus.Refuted && submission != null)
            {
                sb.AppendLine();
                sb.AppendLine("Lời phê: " + (HypothesisService.GetClaim(submission.claimId)?.Label ?? ""));
                sb.AppendLine("Hồ sơ kẹp kèm:");
                foreach (string id in submission.selectedEvidenceIds)
                    if (ObservationRegistry.Get(id) is ObservationSpec spec)
                        sb.Append("• ").AppendLine(ShortSourceName(spec));
            }
            sb.AppendLine();
            sb.AppendLine(confirmStep
                ? "Chữ ký đã đặt nét: N. H. Minh\nCó thể kiểm tra và gạch sửa phiếu sau (vết dấu lần đầu sẽ luôn được lưu lại)."
                : "Đặt bút ký tên N. H. Minh dưới nội dung trên.");
            if (!string.IsNullOrEmpty(formFeedback))
                sb.AppendLine().AppendLine("⚠ " + formFeedback);

            var choices = new List<ActionChoice>();
            if (!confirmStep)
            {
                choices.Add(new ActionChoice("Ký tên: N. H. Minh", () =>
                {
                    scene.atmosphere?.From("signaturePen", player.Feet + Vector3.up * 1.4f, 0.78f);
                    an02SignProgress = 1f;
                    an02SignComplete = true;
                    an02View = An02View.Confirm;
                    formFeedback = null;
                    RenderAn02Clipboard3D();
                }));
                choices.Add(new ActionChoice("Sửa lại phần ghi", () =>
                {
                    an02View = reportDraft.Decision == FormStatus.Refuted ? An02View.RefuteBuilder : An02View.Clipboard;
                    formFeedback = null;
                    RenderAn02Clipboard3D();
                }));
            }
            else
            {
                if (!largePadInked) choices.Add(new ActionChoice("Chấm dấu vào hộp mực đỏ", InkDeskStamp));
                else choices.Add(new ActionChoice("Ấn dấu lên phiếu bàn giao", () =>
                    StartCoroutine(SignAn02F101(reportDraft.Decision, submission))));
                choices.Add(new ActionChoice("Quay lại chỉnh sửa (chưa đóng dấu)", () =>
                {
                    an02View = An02View.Clipboard;
                    ResetPartialSignatureForEdit();
                    formFeedback = null;
                    RenderAn02Clipboard3D();
                }));
            }

            ui.Show(confirmStep ? "BẢNG KẸP PHÒNG 101  ·  ĐÓNG DẤU" : "BẢNG KẸP PHÒNG 101  ·  KÝ TÊN",
                confirmStep ? "Xác nhận chữ ký N. H. Minh" : "Đọc lại trước khi ký", sb.ToString().TrimEnd(),
                choices.ToArray(), () => { an02View = An02View.Clipboard; RenderAn02Clipboard3D(); }, Image("F101"), largePrint: true);
        }

        private IEnumerator StepBackFromCounter()
        {
            leavingDesk = true;
            var eye = player.Eye;
            var start = player.CaptureCameraPose();
            try
            {
                float t = 0;
                while (t < 1 && an02Active)
                {
                    t = Mathf.Min(1, t + an02Surface.DeskDelta / .46f);
                    an02Surface.SigningHand.WithdrawHands(Mathf.SmoothStep(0,1,t/.82f));
                    float rise = Mathf.SmoothStep(0,1,t);
                    eye.transform.SetPositionAndRotation(Vector3.Lerp(start.WorldPosition, an02SavedPose.WorldPosition, rise),
                        Quaternion.Slerp(start.WorldRotation, an02SavedPose.WorldRotation, rise));
                    eye.fieldOfView = Mathf.Lerp(start.Fov, an02SavedPose.Fov, rise);
                    yield return null;
                }
            }
            finally { leavingDesk = false; }
        }

        private IEnumerator SignAn02F101(FormStatus choice, DeductionSubmission submission)
        {
            if (busy || an02View != An02View.Confirm) yield break;
            if (!casework.CanSignAtDesk || !DeskInkReady || !transaction.AtRequiredPlace(player.Feet, RealityTransaction.SigningDesk))
            {
                formFeedback = "Cần đứng sát quầy trực và chấm mực trước khi đóng dấu.";
                ui.SilentThought(formFeedback, 4.4f);
                RenderAn02Clipboard3D();
                yield break;
            }

            int previousRevision = State.f101.revision;
            Vector3 paperPos = scene.SigningDesk.Contact;
            bool committed = false;
            bool revisionChanged = false;
            busy = true;
            ui.ModalInputBlocked = true;
            RefreshControls();
            try
            {
                while (savingDialogue || streaming) yield return null;
                var task = casework.SubmitF101DetailedAsync(choice, submission, player.Feet);
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted) Debug.LogException(task.Exception);
                var result = task.IsFaulted || task.IsCanceled ? CommitResult.SaveUnavailable : task.Result.Result;
                if (result != CommitResult.Applied)
                {
                    formFeedback = result switch
                    {
                        CommitResult.PadRequired => task.Result.Evaluation.Message,
                        CommitResult.Obstructed => "Chưa thể nhận bàn giao. Thử lại tại quầy trực.",
                        _ => "Chưa ghi được bản lưu. Bản nháp và chữ ký vẫn được giữ nguyên."
                    };
                    ui.SilentThought(formFeedback, 5.0f);
                }
                else
                {
                    committed = true;
                    revisionChanged = State.f101.revision != previousRevision;
                    if (revisionChanged)
                    {
                        dreadDirector?.NotifyF101Signing();
                        voice?.StopCurrent();
                        if (IsAn02DirectSurfaceActive)
                        {
                            an02Surface.DrawImprint(choice);
                            an02Surface.SigningHand.LiftImpression();
                        }
                        scene.atmosphere?.From("stamp", paperPos);
                        scene.atmosphere?.LeaveSilenceAfterStamp(1.25f);

                        if (IsAn02DirectSurfaceActive)
                        {
                            while (an02Surface.CounterBusy) yield return null;
                            yield return new WaitForSecondsRealtime(Options.reduceMotion ? .12f : .52f);
                            if (!Options.reduceMotion) yield return StepBackFromCounter();
                        }
                        StartCoroutine(PlayF101Signature(State.f101.current, State.f101.revision));
                    }
                }
            }
            finally
            {
                ui.ModalInputBlocked = false;
                busy = false;
                RefreshControls();
            }

            if (committed)
                ExitAn02Clipboard3D(clearDraft: true);
            else
            {
                an02StampHoldProgress = 0;
                an02AwaitKeyRelease = true;
                if (IsAn02DirectSurfaceActive) an02Surface.SigningHand.ShowPressure(0);
                RenderAn02Clipboard3D();
            }
        }

        private IEnumerator CommitCh06MirrorRevision(FormStatus targetDecision)
        {
            if (busy || State == null || State.chapter != "CH06") yield break;
            Vector3 paperPos = player != null ? player.Feet + Vector3.up * 1.35f : Vector3.zero;
            busy = true;
            ui.ModalInputBlocked = true;
            RefreshControls();
            try
            {
                while (savingDialogue || streaming) yield return null;
                var task = ChapterSix.ReviseF101AtAn06Async(transaction, targetDecision);
                while (!task.IsCompleted) yield return null;
                if (!task.IsFaulted && task.Result == CommitResult.Applied)
                {
                    an02Surface?.PlayStampPressNow(instant: Options.reduceMotion || qaFolder != null);
                    scene.atmosphere?.From("stamp", paperPos);
                    scene.atmosphere?.LeaveSilenceAfterStamp(1.05f);
                    yield return new WaitForSecondsRealtime(Options.reduceMotion || qaFolder != null ? 0.08f : 0.65f);
                    ui.Toast("ĐÃ GẠCH SỬA PHIẾU F101",
                        $"Phiếu F101 đã chuyển sang {Status(State.f101.current)} (lịch sử lần ký đầu tại CH01 vẫn được giữ nguyên).", 5.2f);
                }
            }
            finally
            {
                ui.ModalInputBlocked = false;
                busy = false;
                RefreshControls();
            }
            ExitAn02Clipboard3D(clearDraft: true);
        }
    }
}
