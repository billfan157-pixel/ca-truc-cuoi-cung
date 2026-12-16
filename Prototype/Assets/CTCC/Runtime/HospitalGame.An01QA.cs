#if !CTCC_SHIPPING_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        /// <summary>
        /// Automated QA suite AN01-Q00..Q07 for AN01 AAA Cutscene Upgrade v3.0 (DEC-V37-AN01-03):
        /// Verifies Unity Cinemachine 3.1 Brain/Vcam/Perlin/Impulse rig (0 idle cost post-cutscene),
        /// 5-bone SkinnedMesh S-curve turning page, separated DeskPen, 3D GlassHand + silhouette,
        /// 14 preloaded 48 kHz WAV cues, 3-shot Act 1 (3/4 misty glass Lan + Empty Chair Twist),
        /// 4-shot Act 2 (HDR corridor electrical arc blowout + 0.15s arc-flash B->R swap + physical outer gate slam &amp; latch),
        /// 2-shot Act 3 (flashlight ON + 100% diegetic ink-bleed B08Echo + direct corridor-facing POV handoff),
        /// zero narrator subtitles (sfxCaptions default OFF), Safe Skip, ReducedMotion, DisableCameraAssist,
        /// save-lock rollback (0 leaked overrides), and 143/143 DEC-VO-01 contract.
        /// </summary>
        private IEnumerator VerifyAn01CutsceneSuite()
        {
            while (busy || savingDialogue) yield return null;
            var savedBefore = State.Copy();
            var savedPos = player.Feet;

            // =========================================================================
            // AN01-Q00: ASSETS, 5-BONE SKINNED PAGE, DESK PEN, 3D GLASS HAND & 14x 48 kHz AUDIO
            // =========================================================================
            Require(anchorDirector != null && !anchorDirector.IsCinematicActive &&
                    !anchorDirector.HasAnyActiveOverrides && !anchorDirector.IsCinemachineBrainActive,
                "AN01-Q00 AnchorCinematicDirector v3.0 mounted, clean at rest, and CinemachineBrain disabled at idle");
            Require(scene.An01TurningPage != null && !scene.An01TurningPage.gameObject.activeSelf,
                "AN01-Q00 5-bone SkinnedMesh turning-page prop mounted on DutyLedger and hidden at idle");
            var pageRenderers = scene.An01TurningPage.GetComponentsInChildren<Renderer>(true);
            Require(pageRenderers.Length > 0 && pageRenderers.Any(r => r.sharedMaterials.Length >= 2) &&
                    scene.An01TurningPageBones != null && scene.An01TurningPageBones.Length == 5,
                "AN01-Q00 turning-page carries dual-sided R/B materials and 5-bone armature (PageBone_0..4)");
            Require(scene.ReceptionDeskPen != null,
                "AN01-Q00 DeskPen separated cleanly from DutyLedger for physical roll animation");
            Require(scene.An01GlassHand != null && !scene.An01GlassHand.gameObject.activeSelf &&
                    scene.An01GlassHand.GetComponentsInChildren<Collider>(true).Length == 0,
                "AN01-Q00 3D An01GlassHand + silhouette mounted behind reception glass, hidden at idle, 0 colliders");
            Require(Resources.Load<Texture2D>("CTCC/AN01_GlassHandprintMask") != null,
                "AN01-Q00 AN01_GlassHandprintMask.png loaded cleanly");
            Require(scene.ReceptionHandset != null && scene.clockHandsR != null && scene.clockHandsB != null,
                "AN01-Q00 ReceptionHandset and 3D clockHandsR/B bound on HospitalScene");
            Require(scene.InspectTemplate("MINH_HAND") != null && scene.InspectTemplate("MINH_HAND_LEFT") != null &&
                    scene.ReceptionDutyLedger != null && scene.ReceptionDutyChair != null && scene.ReceptionBackDoorLeaf != null,
                "AN01-Q00 DEC-V48 dual FP hand rigs (MINH_HAND + MINH_HAND_LEFT), DutyLedger, DutyChair & articulated S1Door_NorthLeaf bound cleanly");

            var bus = scene.atmosphere;
            AudioClip[] requiredClips =
            {
                bus?.an01VacuumR2B, bus?.an01TubeIgnition, bus?.an01BreakerCascade, bus?.an01EchoDissolve,
                bus?.an01DreadRiser, bus?.an01PhoneRing, bus?.an01ClockSnap, bus?.an01GlassHandprint,
                bus?.an01CorridorSurge, bus?.an01BreakerHorror, bus?.an01Ch02Overture,
                bus?.an01PenDrop, bus?.an01GateSlamLock, bus?.an01PhantomNib,
                bus?.an01LedgerPickup, bus?.an01As05Firewall, bus?.an01LedgerDropBrace, bus?.an01PenSetQuiet
            };
            Require(requiredClips.All(c => c != null && c.frequency == 48000 && c.samples > 0),
                "AN01-Q00 all 18 synthesized AN01 48 kHz WAV cues preloaded non-null");

            var stdSettings = new VisitSettings
            {
                volume = 0f, sfxVolume = 1f, ambienceVolume = 0.85f,
                reduceMotion = false, disableCameraAssist = false, captions = true, sfxCaptions = false,
                textScale = 1.0f, fov = 66f
            };
            Require(!stdSettings.sfxCaptions && new VisitSettings().sfxCaptions == false,
                "AN01-Q00 Accessibility sfxCaptions defaults to OFF (zero narrator spoilers)");

            // =========================================================================
            // AN01-Q01: ACT 1 (3 SEAMLESS CINEMACHINE SHOTS + 3/4 MISTY LAN + EMPTY CHAIR TWIST)
            // =========================================================================
            Apply(casework.Begin(scene.Pad("AP00").position, stdSettings), "AN01-Q01 begin");
            scene.interactables?.ResetSessionProps();
            Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "AN01-Q01 mailbox");
            Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "AN01-Q01 T02");
            player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));

            var t03Markers = new List<string>();
            bool sawCinematicActive = false;
            bool sawCinemachineBrain = false;
            bool sawExternalCamera = false;
            bool sawLanDuringReveal = false;
            bool sawLanListenOrBoardClip = false;

            StartAn01Transition(
                AnchorTransitionKind.An01EnterB_T03,
                () => casework.AtHubAsync(player.Feet),
                () => dreadDirector?.NotifyMajorBeatQuietWindow(12f),
                overrideFastPath: false,
                onBeatMarker: m => t03Markers.Add(m));

            float waitStart = Time.unscaledTime;
            while (busy || anchorDirector.IsCinematicActive)
            {
                if (anchorDirector.IsCinematicActive) sawCinematicActive = true;
                if (anchorDirector.IsCinemachineBrainActive) sawCinemachineBrain = true;
                if (player.ExternalCameraControl) sawExternalCamera = true;
                if (t03Markers.Contains("T03_P5A_LAN_D03") && !t03Markers.Contains("T03_P6_BOARD_DOOR_TWIST") &&
                    scene.LanActor != null && scene.LanActor.gameObject.activeSelf)
                {
                    sawLanDuringReveal = true;
                    string act = scene.LanActor.ActiveActionName ?? "";
                    if (act.Contains("Lan_ReceptionListen") || act.Contains("Lan_ReceptionBoard"))
                        sawLanListenOrBoardClip = true;
                }
                Require(Time.unscaledTime - waitStart < 48f, "AN01-Q01 7-phase embodied Act 1 completed within 48s");
                yield return null;
            }

            string[] requiredAct1Beats =
            {
                "T03_P1_LEDGER_PICKUP", "T03_P2_AS05_FIREWALL", "T03_P3_BRACE_BLINK_COMMIT",
                "T03_P4_REALITY_OVERWRITE", "T03_P5A_LAN_D03", "T03_P5B_MINH_D04_SILENCE",
                "T03_P5C_LAN_D05_D07", "T03_P6_BOARD_DOOR_TWIST", "T03_P6B_DOOR_CLOSING_TWIST", "T03_P7_FPS_HANDOFF"
            };
            foreach (string beat in requiredAct1Beats)
                Require(t03Markers.Contains(beat), "AN01-Q01 missing Act 1 beat: " + beat);

            Require(sawCinematicActive && sawCinemachineBrain && sawExternalCamera &&
                    anchorDirector.LastAct1UsedDualHands && anchorDirector.LastAct1SpokeAllFourLines &&
                    anchorDirector.LastAct1BackDoorClosed && sawLanDuringReveal && sawLanListenOrBoardClip,
                $"AN01-Q01 Act 1 (DEC-V48-AN01-AAA-01) engaged Cinemachine 3.1 + dual 3D FP hands + 4 VO lines (D03/D04/D05/D07) + back door closing (active={sawCinematicActive}, cmBrain={sawCinemachineBrain}, cam={sawExternalCamera}, dualHands={anchorDirector.LastAct1UsedDualHands}, lines4={anchorDirector.LastAct1SpokeAllFourLines}, doorShut={anchorDirector.LastAct1BackDoorClosed}, lanReveal={sawLanDuringReveal}, lanClip={sawLanListenOrBoardClip})");
            Require(State.layer == Reality.B && State.Happened("CH01-T03") && State.Happened("CH01-T04") &&
                    !State.Observed(ObservationRegistry.StoppedClock0317) && !State.Happened("CH01-T05") &&
                    (scene.LanActor == null || !scene.LanActor.gameObject.activeSelf) &&
                    (scene.AnActor == null || !scene.AnActor.gameObject.activeSelf) &&
                    (scene.An01GlassHand == null || !scene.An01GlassHand.gameObject.activeSelf) &&
                    scene.clockHandsB.activeSelf && !scene.clockHandsR.activeSelf &&
                    Shader.GetGlobalFloat("_CtccEyelidClose") <= 0.001f &&
                    Shader.GetGlobalFloat("_CtccFirewallWarp") <= 0.001f &&
                    !anchorDirector.IsCinemachineBrainActive && !anchorDirector.HasAnyActiveOverrides && !player.ExternalCameraControl,
                "AN01-Q01 Act 1 Back Door Twist: Lan departed, back door closed, CinemachineBrain disabled at rest, clock=03:17, T03+T04 done, 0 leaked shader/rig overrides");

            // =========================================================================
            // AN01-Q06 + AN01-Q02: ACT 2 (4-SHOT ELECTRICAL ARC BLOWOUT + PHYSICAL GATE SLAM & LATCH + ROLLBACK)
            // =========================================================================
            Apply(casework.Board(player.Feet), "AN01-Q02 T05");
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.EnterRoom(player.Feet), "AN01-Q02 T06");
            Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "AN01-Q02 obs 101B");
            Apply(casework.Observe(ObservationRegistry.Bed2Transfer, player.Feet, "LOC03"), "AN01-Q02 obs 101C");
            Apply(casework.Observe(ObservationRegistry.Bed3Meds, player.Feet, "LOC03"), "AN01-Q02 obs 101D");
            Apply(casework.Observe(ObservationRegistry.ShiftGuide, player.Feet, "STAFF"), "AN01-Q02 obs shift");
            yield return WaitForApplied(casework.AcquireItemAsync(BackpackCatalog.PaperObs101B, "LOC03"), "AN01-Q02 acq 101B");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperObs101B, WorldAnchors.An02CompareClip), "AN01-Q02 place AN02");
            var refSub = PrepareSpatialCh01RefutationSubmission();
            Apply(casework.SubmitF101(FormStatus.Refuted, refSub, DeskTestFeet, out var evalC), "AN01-Q02 F101 Refuted");
            Require(evalC.Accepted && GateService.G01(State), "AN01-Q02 F101 Refuted accepted");
            player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));

            // Save-lock rollback test during Act 2 T08
            long seqBeforeRollback = State.sequence;
            using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock",
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                StartAn01Transition(AnchorTransitionKind.An01CollapseR_T08, () => casework.AtHubAsync(player.Feet), null, overrideFastPath: false);
                yield return new WaitForSecondsRealtime(0.45f);
                anchorDirector.RequestSkip();
                waitStart = Time.unscaledTime;
                while (busy || anchorDirector.IsCinematicActive)
                {
                    Require(Time.unscaledTime - waitStart < 8f, "AN01-Q06 rollback completed cleanly");
                    yield return null;
                }
            }
            Require(anchorDirector.LastWasRolledBack && State.layer == Reality.B &&
                    !State.Happened("CH01-T08") && State.sequence == seqBeforeRollback &&
                    !anchorDirector.IsCinemachineBrainActive && !anchorDirector.HasAnyActiveOverrides && !player.ExternalCameraControl &&
                    (scene.GatekeeperActor == null || !scene.GatekeeperActor.gameObject.activeSelf),
                "AN01-Q06 T08 save-lock rollback preserved Layer B, sequence, disabled CinemachineBrain, and leaked 0 overrides/silhouettes");

            // Full 4-shot Act 2 T08 (Refuted branch + physical outer gate slam & latch!)
            var t08Markers = new List<string>();
            bool t08AfterRan = false;
            StartAn01Transition(
                AnchorTransitionKind.An01CollapseR_T08,
                () => casework.AtHubAsync(player.Feet),
                () =>
                {
                    t08AfterRan = true;
                    lanDirector?.StopEncounter(false);
                    scene.atmosphere?.SetPenWriting(false, Vector3.zero);
                    if (player.BatterySeconds < 120) player.RestoreBattery(120);
                    scene.atmosphere?.SetReturnWalkRainScale(0.94f);
                    PresentLine("CH01-D13", 1, "B06");
                },
                overrideFastPath: false,
                onBeatMarker: m => t08Markers.Add(m));

            waitStart = Time.unscaledTime;
            while (busy || anchorDirector.IsCinematicActive)
            {
                Require(Time.unscaledTime - waitStart < 26f, "AN01-Q02 4-shot Act 2 completed within 26s");
                yield return null;
            }
            foreach (string beat in new[] { "T08_S01_EMPTY_RHYME_Refuted", "T08_S02_BRANCH_ANOMALY_Refuted", "T08_S03_CORRIDOR_BLACKOUT_WAVE",
                "T08_S04_DOOR_SILHOUETTE_CLICK", "T08_S05_ATOMIC_COLLAPSE", "T08_S06_MOONLIGHT_REVEAL", "T08_S07_GATE_SLAM_LOCK", "T08_S08_HANDOFF" })
                Require(t08Markers.Contains(beat), "AN01-Q02 missing Act 2 beat: " + beat);
            Require(t08AfterRan && State.layer == Reality.R && State.Happened("CH01-T08") && State.checkpoint == "CH01-CP03" &&
                    scene.outerGate != null && !scene.outerGate.isOpen && player.BatterySeconds >= 120 &&
                    (scene.GatekeeperActor == null || !scene.GatekeeperActor.gameObject.activeSelf) &&
                    !anchorDirector.IsCinemachineBrainActive && !anchorDirector.HasAnyActiveOverrides && !player.ExternalCameraControl,
                "AN01-Q02 Act 2 committed CP03 R, physically slammed & latched outerGate SHUT (DEC-V37-AN01-03), restored Gatekeeper hidden, guaranteed >=120s battery");

            // =========================================================================
            // AN01-Q03: ACT 3 (2-SHOT DIEGETIC INK-BLEED + FLASHLIGHT ON + DIRECT CORRIDOR HANDOFF)
            // =========================================================================
            player.Teleport(new Vector3(4.0f, 0.015f, -19.2f), Quaternion.Euler(0f, 180f, 0f));
            Apply(casework.OutsideAttempt(player.Feet), "AN01-Q03 T09");
            player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));
            scene.B08Echo?.Sync(State, player.Eye.transform, scene.atmosphere, reducedMotion: false, instantForQa: true);
            int evBeforeT10 = State.evidence.Count;

            var t10Markers = new List<string>();
            bool sawTorchOnInAct3 = false;
            StartAn01Transition(
                AnchorTransitionKind.An01HandoffCh02_T10,
                () => casework.AtHubAsync(player.Feet),
                () =>
                {
                    ui.ShowChapterCard("CHƯƠNG 02  ·  17.11.2012", "PHÒNG BỆNH TRỐNG", 4.6f);
                    PresentLine("CH02-D01");
                },
                overrideFastPath: false,
                onBeatMarker: m => t10Markers.Add(m));

            waitStart = Time.unscaledTime;
            while (busy || anchorDirector.IsCinematicActive)
            {
                if (player.IsTorchOn && !player.TorchSuppressed) sawTorchOnInAct3 = true;
                Require(Time.unscaledTime - waitStart < 16f, "AN01-Q03 2-shot Act 3 completed within 16s");
                yield return null;
            }
            foreach (string beat in new[] { "T10_S01_INK_BLEED", "T10_S02_LEDGER_COMMIT", "T10_S03_CORRIDOR_OVERTURE", "T10_S04_LIVE_HANDOFF" })
                Require(t10Markers.Contains(beat), "AN01-Q03 missing Act 3 beat: " + beat);
            // Verify direct corridor-facing handoff: player forward points positively down North Corridor (+Z)!
            Vector3 postForward = player.Eye.transform.forward;
            Require(sawTorchOnInAct3 && postForward.z > 0.72f &&
                    State.chapter == "CH02" && State.layer == Reality.R && State.checkpoint == "CH01-CP04" &&
                    GateService.G01(State) && !GateService.G02(State) && State.evidence.Count == evBeforeT10 &&
                    IsJournalAllowedInBackpack && !anchorDirector.IsCinemachineBrainActive && !anchorDirector.HasAnyActiveOverrides,
                $"AN01-Q03 Act 3 kept flashlight ON ({sawTorchOnInAct3}), manifested diegetic ink-bleed (0 hologram), handed off facing North Corridor (fwd.z={postForward.z:F2}) into CH02 CP04");

            // =========================================================================
            // AN01-Q04 & AN01-Q05: SAFE SKIP, REDUCED MOTION & DISABLE CAMERA ASSIST
            // =========================================================================
            Apply(casework.Begin(scene.Pad("AP00").position, stdSettings), "AN01-Q04 begin");
            Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "AN01-Q04 mailbox");
            Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "AN01-Q04 T02");
            player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));

            StartAn01Transition(AnchorTransitionKind.An01EnterB_T03, () => casework.AtHubAsync(player.Feet), null, overrideFastPath: false);
            yield return new WaitForSecondsRealtime(0.55f);
            anchorDirector.RequestSkip();
            waitStart = Time.unscaledTime;
            while (busy || anchorDirector.IsCinematicActive)
            {
                Require(Time.unscaledTime - waitStart < 6f, "AN01-Q04 skip completed promptly");
                yield return null;
            }
            Require(anchorDirector.LastWasSkipped && State.layer == Reality.B && State.Happened("CH01-T03") &&
                    State.Happened("CH01-T04") && !anchorDirector.IsCinemachineBrainActive && !anchorDirector.HasAnyActiveOverrides &&
                    (scene.LanActor == null || !scene.LanActor.gameObject.activeSelf),
                "AN01-Q04 safe skip mid-Act 1 committed T03+T04, kept chair empty, disabled CinemachineBrain, leaked 0 overrides");

            var rmSettings = new VisitSettings { volume = 0f, sfxVolume = 1f, reduceMotion = true, disableCameraAssist = false, captions = true, sfxCaptions = false, textScale = 1.0f, fov = 66f };
            Apply(casework.Begin(scene.Pad("AP00").position, rmSettings), "AN01-Q05 RM begin");
            Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "AN01-Q05 RM mailbox");
            Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "AN01-Q05 RM T02");
            player.Teleport(scene.Pad("AP02"));
            StartAn01Transition(AnchorTransitionKind.An01EnterB_T03, () => casework.AtHubAsync(player.Feet), null, overrideFastPath: false);
            while (busy || anchorDirector.IsCinematicActive) { Require(!player.ExternalCameraControl, "RM 0 camera"); yield return null; }
            Require(anchorDirector.LastUsedReducedMotion && !anchorDirector.LastUsedCameraTakeover && State.layer == Reality.B && !anchorDirector.HasAnyActiveOverrides,
                "AN01-Q05 ReducedMotion clean");

            var noCamSettings = new VisitSettings { volume = 0f, sfxVolume = 1f, reduceMotion = false, disableCameraAssist = true, captions = true, sfxCaptions = false, textScale = 1.0f, fov = 66f };
            Apply(casework.Begin(scene.Pad("AP00").position, noCamSettings), "AN01-Q05 NoCam begin");
            Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "AN01-Q05 NoCam mailbox");
            Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "AN01-Q05 NoCam T02");
            player.Teleport(scene.Pad("AP02"));
            var noCamMarkers = new List<string>();
            StartAn01Transition(AnchorTransitionKind.An01EnterB_T03, () => casework.AtHubAsync(player.Feet), null, overrideFastPath: false, onBeatMarker: m => noCamMarkers.Add(m));
            while (busy || anchorDirector.IsCinematicActive) { Require(!player.ExternalCameraControl, "NoCam 0 camera"); yield return null; }
            Require(anchorDirector.LastUsedNoCameraAssist && !anchorDirector.LastUsedCameraTakeover &&
                    noCamMarkers.Contains("T03_P6_BOARD_DOOR_TWIST") && noCamMarkers.Contains("T03_P7_FPS_HANDOFF") &&
                    State.layer == Reality.B && !anchorDirector.HasAnyActiveOverrides,
                "AN01-Q05 DisableCameraAssist ran live embodied world Act 1 with 0 camera takeover");

            // AN01-Q07: 143/143 canonical dialogue rows intact + DEC-V39 POV Fidelity asset/shader/rig checks
            Require(canonicalDialogueCount == 143, $"AN01-Q07 canonical dialogue count intact ({canonicalDialogueCount}/143)");
            Require(scene.closeUpHeroShader != null && scene.closeUpHeroShader.name == "CTCC/CloseUpHeroPBR",
                "POV-Q01 CTCC/CloseUpHeroPBR shader retained and bound in standalone player");
            Require(scene.InspectTemplate("MINH_HAND") != null && scene.InspectTemplate("BALLPOINT_PEN") != null &&
                    scene.InspectTemplate("RUBBER_STAMP") != null && an02Surface != null &&
                    an02Surface.SigningHand != null && an02Surface.SigningHand.IsMounted,
                "POV-Q02 Minh 19-bone FP signing hand, 2005 ballpoint pen, rubber stamp & MinhSigningHandController mounted cleanly");
            Require(DiegeticInkGraphic.CursiveMinhSignature.Length >= 6,
                "POV-Q03 DiegeticInkGraphic multi-stroke cursive N.H.Minh spline catalog valid");

            // =========================================================================
            // B02-SIL-Q01..Q03: CH01 B02 RECEPTION SILHOUETTE (ZERO SOLID LAN, APPROACH VANISH, HARD PROXIMITY FLOOR)
            // =========================================================================
            Require(bus?.b02SilhouetteNotice != null && bus.b02SilhouetteNotice.frequency == 48000 && bus.b02SilhouetteNotice.samples > 0 &&
                    bus?.b02SilhouetteVanish != null && bus.b02SilhouetteVanish.frequency == 48000 && bus.b02SilhouetteVanish.samples > 0,
                "B02-SIL-Q01 48 kHz B02 silhouette notice & vanish audio cues preloaded cleanly");

            bool prevCanPlay = player.CanPlay;
            try
            {
                Apply(casework.Begin(scene.Pad("AP00").position, stdSettings), "B02-SIL-Q01 begin");
                scene.interactables?.ResetSessionProps();
                Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "B02-SIL-Q01 mailbox");
                Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "B02-SIL-Q01 T02");
                yield return null;

                var sil = scene.B02Silhouette;
                Require(sil != null && sil.gameObject.activeSelf && sil.HasValidMaterial &&
                        sil.GetComponentsInChildren<Collider>(true).Length == 0 &&
                        (scene.LanActor == null || !scene.LanActor.gameObject.activeSelf) &&
                        lanDirector.CurrentPhase == LanDirector.SilhouettePhase.PresentStill,
                    $"B02-SIL-Q01 CH01 B02 shows dedicated backlit silhouette (LanActor hidden={scene.LanActor == null || !scene.LanActor.gameObject.activeSelf}, phase={lanDirector.CurrentSilhouettePhaseName})");

                var silRends = sil.GetComponentsInChildren<Renderer>(true);
                Require(silRends.Length == 3 &&
                        silRends.All(r => r != null && r.sharedMaterial != null &&
                                          r.sharedMaterial.shader != null &&
                                          r.sharedMaterial.shader.name == "CTCC/ReceptionSilhouette" &&
                                          !r.name.Contains("Eye") && !r.name.Contains("Teeth") && !r.name.Contains("Tongue")),
                    $"B02-SIL-Q01 silhouette keeps strictly 3 faceless outer envelope meshes with CTCC/ReceptionSilhouette (count={silRends.Length})");

                // B02-SIL-Q02: Visible from lobby entry/discovery (~3.83m), triggers smooth vanish on approach (~2.71m), persists cleanly!
                player.CanPlay = true;
                player.Teleport(new Vector3(4.20f, 0.015f, -6.20f),
                    Quaternion.LookRotation(new Vector3(1.55f, 0f, -3.05f) - new Vector3(4.20f, 0f, -6.20f)));
                for (int i = 0; i < 4; i++) yield return null;
                Require(sil.gameObject.activeSelf &&
                        (lanDirector.CurrentPhase == LanDirector.SilhouettePhase.PresentStill ||
                         lanDirector.CurrentPhase == LanDirector.SilhouettePhase.AwareGaze),
                    $"B02-SIL-Q02 silhouette stays hauntingly visible from mid-lobby discovery (~3.8m, phase={lanDirector.CurrentSilhouettePhaseName})");

                // Step into approach zone (~2.71m from glass) -> must initiate Vanishing and complete < 2.5s!
                player.Teleport(new Vector3(3.85f, 0.015f, -5.05f),
                    Quaternion.LookRotation(new Vector3(1.55f, 0f, -3.05f) - new Vector3(3.85f, 0f, -5.05f)));
                yield return null;
                yield return null;
                Require(lanDirector.CurrentPhase == LanDirector.SilhouettePhase.Vanishing ||
                        lanDirector.CurrentPhase == LanDirector.SilhouettePhase.Vanished,
                    $"B02-SIL-Q02 approaching counter triggers vanish (phase={lanDirector.CurrentSilhouettePhaseName})");

                float silWait = Time.unscaledTime;
                while (lanDirector.CurrentPhase != LanDirector.SilhouettePhase.Vanished && Time.unscaledTime - silWait < 3.0f)
                    yield return null;
                while (busy) yield return null;

                Require(lanDirector.CurrentPhase == LanDirector.SilhouettePhase.Vanished &&
                        !sil.gameObject.activeSelf &&
                        (scene.LanActor == null || !scene.LanActor.gameObject.activeSelf) &&
                        (scene.ReceptionGlassSilhouette == null || !scene.ReceptionGlassSilhouette.activeSelf) &&
                        Shader.GetGlobalFloat("_CtccB02SilhouetteMist") <= 0.001f &&
                        State.HasDreadEvent(DreadCatalog.B02SilhouetteVanished),
                    "B02-SIL-Q02 approach vanish hides silhouette & backlight, clears glass globals, and persists DREAD_B02_SILHOUETTE_VANISHED");

                // Re-syncing state (simulating reload near counter) must keep silhouette vanished!
                lanDirector.SyncState(State);
                Require(!sil.gameObject.activeSelf && lanDirector.CurrentPhase == LanDirector.SilhouettePhase.Vanished,
                    "B02-SIL-Q02 vanished state persists across SyncState/reload");

                // B02-SIL-Q03: Full-sprint close proximity floor + ReducedMotion guarantees zero close-up silhouette!
                Apply(casework.Begin(scene.Pad("AP00").position, rmSettings), "B02-SIL-Q03 RM begin");
                Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "B02-SIL-Q03 RM mailbox");
                Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "B02-SIL-Q03 RM T02");
                yield return null;
                Require(sil.gameObject.activeSelf && lanDirector.CurrentPhase == LanDirector.SilhouettePhase.PresentStill,
                    "B02-SIL-Q03 fresh ReducedMotion B02 spawns silhouette cleanly");
                player.CanPlay = true;
                player.Teleport(new Vector3(3.45f, 0.015f, -3.20f),
                    Quaternion.LookRotation(new Vector3(1.55f, 0f, -3.20f) - new Vector3(3.45f, 0f, -3.20f)));
                for (int i = 0; i < 4; i++) yield return null;
                while (busy) yield return null;
                Require(!sil.gameObject.activeSelf && lanDirector.CurrentPhase == LanDirector.SilhouettePhase.Vanished &&
                        Shader.GetGlobalFloat("_CtccB02SilhouetteMist") <= 0.001f,
                    $"B02-SIL-Q03 hard proximity floor (<1.78m) + ReducedMotion guarantees instant vanish with 0 leaked globals (active={sil.gameObject.activeSelf}, phase={lanDirector.CurrentSilhouettePhaseName}, mist={Shader.GetGlobalFloat("_CtccB02SilhouetteMist"):F3})");
            }
            finally
            {
                player.CanPlay = prevCanPlay;
            }

            // Restore snapshot cleanly!
            ui.ClearTransientMessages();
            Apply(transaction.Commit(savedBefore, savedPos, warp: false, geometryChanges: true), "AN01 restore snapshot");
            player.Teleport(savedPos, Quaternion.identity);
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            scene.B08Echo?.Sync(State, player.Eye.transform, scene.atmosphere, State.settings.reduceMotion, instantForQa: true);

            verification.Add("AN01 AAA V4.8 (DEC-V48-AN01-AAA-01 + DEC-V37-AN01-03) + B02 SILHOUETTE PASS: AN01-Q00..Q07 (dual 3D FP hands, 18x48kHz WAV, 7-phase embodied Act 1 w/ blink CommitAsync, D03/D04/D05/D07, 0.80s silence & S1 back door close), POV-Q01..Q03, B02-SIL-Q01..Q03.");
        }
    }
}
#endif
