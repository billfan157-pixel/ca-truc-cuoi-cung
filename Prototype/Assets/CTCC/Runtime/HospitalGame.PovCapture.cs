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
        /// Dedicated 5-Pillar Per-POV Visual Evidence Suite (DEC-V39-POV-FIDELITY-01):
        ///   -ctcc-pov-capture &lt;dir&gt; [-ctcc-quality High]
        /// Captures 22 crisp 1920x1080 D3D12 frames verifying every player POV across all 5 pillars:
        ///   P1 (01..08): Eye-guiding lighting hierarchy (Gate, Courtyard, Reception R/B, Hallway, STAFF, Ward 101, Bed 4 Torch)
        ///   P2 (09..11): Dark-environment evidence legibility (E10a letter, AS-05B raking 03:17, Wing-C key in pitch-dark R)
        ///   P3 (12..15): Minh's articulated FP hand, signing &amp; pen holding (F101 hover pen, mid cursive N.H.Minh, stamp press, held Gate key)
        ///   P4 (16..18): Close-interaction materials &lt; 1.0m (Mailbox &amp; stucco, Reception counter/desk props, Turning Page normal)
        ///   P5 (19..22): Lan's expressions, eye gaze &amp; gestures (S08 tripod write, D03 lifted warm eye-contact, D05 board gesture, close eye portrait)
        /// </summary>
        private IEnumerator PovFidelityCaptureRun(string directory)
        {
            Directory.CreateDirectory(directory);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            live = true;

            var report = new List<string>
            {
                "suite=DEC-V39-POV-FIDELITY-01",
                "quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()],
                "api=" + SystemInfo.graphicsDeviceType,
                "gpu=" + SystemInfo.graphicsDeviceName,
                "resolution=" + Screen.width + "x" + Screen.height
            };
            var shots = new List<string>();
            string failure = null;

            IEnumerator Snap(string fileName, int settleFrames = 4)
            {
                for (int i = 0; i < settleFrames; i++) yield return null;
                yield return new WaitForEndOfFrame();
                string full = Path.Combine(directory, fileName);
                try
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    if (tex != null)
                    {
                        File.WriteAllBytes(full, tex.EncodeToPNG());
                        Destroy(tex);
                        shots.Add(fileName);
                        Debug.Log("CTCC_POV_SHOT " + fileName);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }

            IEnumerator Pose(Vector3 eyePos, Vector3 lookTarget, float fov = 66f, bool torch = false)
            {
                player.ExternalCameraControl = true;
                player.CanPlay = false;
                player.SetTorchEnabled(torch);
                player.Eye.fieldOfView = fov;
                player.Eye.transform.SetPositionAndRotation(eyePos, Quaternion.LookRotation((lookTarget - eyePos).normalized, Vector3.up));
                yield return null;
                yield return null;
            }

            var stdSettings = new VisitSettings
            {
                volume = 0f, sfxVolume = 0f, ambienceVolume = 0f,
                reduceMotion = false, disableCameraAssist = false,
                captions = true, sfxCaptions = false, textScale = 1.0f, fov = 66f
            };

            // =========================================================================
            // PILLAR 1 (01..08): EYE-GUIDING LIGHTING COMPOSITION ACROSS ALL ZONES
            // =========================================================================
            Apply(casework.Begin(scene.Pad("AP00").position, stdSettings), "POV begin");
            scene.interactables?.ResetSessionProps();
            yield return null;

            // 01: LOC01 Gate Arrival POV (Mailbox warm accent vs suppressed kiosk vs warm entry beacon)
            yield return Pose(new Vector3(4.00f, 1.62f, -22.20f), new Vector3(4.20f, 1.48f, -12.00f), 66f, torch: false);
            yield return Snap("01_P1_GateArrival_R.png", 6);

            // 02: LOC01 Courtyard Canopy Approach (wet specular sodium trail straight into ENTRY!)
            Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "POV take mailbox");
            Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "POV open gate");
            // Keep courtyard & B02 silhouette discovery shots 100% clean without transient quick-slot flash!
            ui?.QuietQuickHud();
            yield return Pose(new Vector3(4.00f, 1.62f, -15.80f), new Vector3(4.00f, 1.68f, -7.80f), 66f, torch: false);
            yield return Snap("02_P1_CourtyardCanopy_R.png", 5);

            // 03: LOC02 Reception R (warm desk lamp pool & glass focal contrast vs cold lobby — WITH B02 SILHOUETTE!)
            Vector3 shot03Eye = new Vector3(4.20f, 1.60f, -6.20f);
            lanDirector?.SetCaptureDemoState("Still", shot03Eye);
            yield return Pose(shot03Eye, new Vector3(1.55f, 1.24f, -3.10f), 66f, torch: false);
            yield return Snap("03_P1_Reception_R.png", 5);

            // Dedicated 6-Shot B02 Reception Silhouette Choreography Gallery (DEC-V40-B02-SIL-01):
            //   B02_01: Crossing ENTRY doorway (first eerie sighting behind dusty reception glass)
            //   B02_02: Lobby discovery (oblique motionless backlit shadow behind center glass pane)
            //   B02_03: AwareGaze (uncanny head-only slow turn directly toward Minh while shoulders freeze)
            //   B02_04: Flashlight direct beam glare on dusty glass (0 face/uniform exposure, glass scatter)
            //   B02_05: Mid-approach vanish (half-shoulder turn, gliding into booth shadows + 3D shadow-mist dissolve)
            //   B02_06: Counter reached (100% empty booth, empty chair, lonely lamp & 2012 ledger waiting!)
            Vector3 b02EntryEye = new Vector3(4.00f, 1.62f, -7.45f);
            lanDirector?.SetCaptureDemoState("Still", b02EntryEye);
            yield return Pose(b02EntryEye, new Vector3(1.45f, 1.50f, -2.95f), 60f, torch: false);
            yield return Snap("B02_01_EntryArrival_R.png", 5);

            Vector3 b02MidEye = new Vector3(4.10f, 1.60f, -5.85f);
            lanDirector?.SetCaptureDemoState("Still", b02MidEye);
            yield return Pose(b02MidEye, new Vector3(1.50f, 1.54f, -2.95f), 54f, torch: false);
            yield return Snap("B02_02_LobbyDiscovery_R.png", 5);

            Vector3 b02AwareEye = new Vector3(3.92f, 1.60f, -5.30f);
            lanDirector?.SetCaptureDemoState("AwareGaze", b02AwareEye);
            yield return Pose(b02AwareEye, new Vector3(1.48f, 1.56f, -2.90f), 50f, torch: false);
            yield return Snap("B02_03_AwareHeadTurn_R.png", 5);

            lanDirector?.SetCaptureDemoState("TorchGlare", b02AwareEye);
            yield return Pose(b02AwareEye, new Vector3(1.48f, 1.56f, -2.90f), 50f, torch: true);
            yield return Snap("B02_04_TorchGlare_R.png", 5);

            Vector3 b02VanishEye = new Vector3(3.55f, 1.60f, -4.45f);
            lanDirector?.SetCaptureDemoState("MidVanish", b02VanishEye);
            yield return Pose(b02VanishEye, new Vector3(1.38f, 1.54f, -2.80f), 52f, torch: false);
            yield return Snap("B02_05_MidVanishDissolve_R.png", 5);

            Vector3 b02EmptyEye = new Vector3(2.95f, 1.58f, -3.55f);
            lanDirector?.SetCaptureDemoState("Vanished", b02EmptyEye);
            yield return Pose(b02EmptyEye, new Vector3(0.95f, 1.38f, -2.85f), 56f, torch: false);
            yield return Snap("B02_06_EmptyBoothAfterVanish_R.png", 5);

            lanDirector?.SetCaptureDemoState("Release", shot03Eye);

            // 05: HALL Corridor R (crisp moonlit slash outside ajar DOOR-101 contrasting distant crimson ER!)
            yield return Pose(new Vector3(3.95f, 1.60f, 1.15f), new Vector3(4.25f, 1.32f, 10.50f), 66f, torch: false);
            yield return Snap("05_P1_HallwayDoorSlash_R.png", 5);

            // 06: STAFF Nursing Workstation R (focused moonlight spot on desk logbook & drawer)
            yield return Pose(new Vector3(-0.35f, 1.56f, 2.25f), new Vector3(0.90f, 0.96f, 3.72f), 62f, torch: false);
            yield return Snap("06_P1_StaffDesk_R.png", 5);

            // 07: LOC03 Room 101 Wide R (3 gobo beams: West F101 wall, Mid Bed-4 floor slash, East backlit curtain!)
            yield return Pose(new Vector3(6.60f, 1.62f, 4.95f), new Vector3(11.30f, 1.22f, 4.10f), 66f, torch: false);
            yield return Snap("07_P1_Ward101Wide_R.png", 5);

            // 08: LOC03 Bed 4 Torch R (refined torch cookie + HospitalCurtain anti-blowout highlight knee!)
            yield return Pose(new Vector3(9.40f, 1.56f, 4.35f), new Vector3(12.20f, 0.95f, 3.30f), 62f, torch: true);
            yield return Snap("08_P1_Bed4Torch_R.png", 5);

            // =========================================================================
            // PILLAR 2 (09..11): DARK-ENVIRONMENT EVIDENCE LEGIBILITY (PITCH-DARK R)
            // =========================================================================
            // Stand in dark Room 101 R with torch OFF to test worst-case scotopic readability!
            yield return Pose(new Vector3(8.40f, 1.58f, 4.80f), new Vector3(10.80f, 1.30f, 3.80f), 64f, torch: false);

            // 09: Dark-R PhysicalInspector E10a letter
            inspector.SetReducedMotion(true);
            inspector.Open(null, Image("Doc_BayLetter"), 0.72f, ActiveVolume(),
                backTexture: Image("Doc_BayLetter_Back"), standaloneCenter: true, observationId: "E10a");
            yield return Snap("09_P2_DarkInspect_E10a_R.png", 6);
            inspector.Close();

            // 10: Dark-R PhysicalInspector AS-05B reverse raking light (03:17 impression relief!)
            inspector.Open(null, Image("ObsCard"), 0.75f, ActiveVolume(),
                backTexture: Image("ObsCard_Back"),
                backIndentNormal: Image("ObsCard_Back_Indent_Normal"),
                backIndentMask: Image("ObsCard_Back_Indent_Mask"),
                standaloneCenter: true, observationId: ObservationRegistry.Bed4Card);
            yield return null;
            inspector.TiltForRakingLight();
            yield return Snap("10_P2_DarkInspect_AS05B_Raking0317_R.png", 6);
            inspector.Close();

            // 11: Dark-R PhysicalInspector 3D Wing-C Key prop
            inspector.Open(scene.InspectTemplate("WINGC_KEY"), null, 1f, ActiveVolume(), standaloneCenter: true, observationId: "KEY_WING_C");
            yield return Snap("11_P2_DarkInspect_WingCKey_R.png", 6);
            inspector.Close();
            inspector.SetReducedMotion(false);

            // =========================================================================
            // PILLAR 3 (15) & PILLAR 4 (16): FP HAND + EQUIPPED GATE KEY & MAILBOX CLOSE-UP
            // =========================================================================
            // 15: FP Equipped Brass Gate Key held cleanly in Minh's articulated 19-bone hand!
            yield return WaitForApplied(casework.EquipItemAsync(BackpackCatalog.GateKey), "POV equip gate key");
            player.ExternalCameraControl = false;
            player.Teleport(new Vector3(4.00f, 0f, -18.80f), Quaternion.LookRotation(new Vector3(4.00f, 0f, -9.00f) - new Vector3(4.00f, 0f, -18.80f)));
            player.Eye.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            player.SetTorchEnabled(true);
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            yield return Snap("15_P3_FP_EquippedGateKeyHand.png", 12);

            // 16: Close-up <0.65m Mailbox & Stucco Gate Pillar (CloseUpHeroPBR Profile 2 Enamel + Profile 1 Stucco!)
            handPresenter?.SyncState(State, scene, hideViewModel: true);
            yield return Pose(new Vector3(5.38f, 1.38f, -20.68f), new Vector3(5.88f, 1.24f, -20.06f), 50f, torch: false);
            yield return Snap("16_P4_Closeup_MailboxStucco_R.png", 5);

            // =========================================================================
            // TRANSITION TO 2005 LAYER B FOR P1(04), P3(12..14), P4(17..18), P5(19..22)
            // =========================================================================
            player.ExternalCameraControl = false;
            player.SetTorchEnabled(false);
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "POV enter B");
            Apply(casework.Board(player.Feet), "POV board");
            yield return null;

            // 04: LOC02 Reception B (warm desk lamp pool vs calmer clinical cool lobby)
            yield return Pose(new Vector3(4.20f, 1.60f, -6.20f), new Vector3(1.55f, 1.24f, -3.10f), 66f, torch: false);
            yield return Snap("04_P1_Reception_B.png", 5);

            // 17: Close-up <0.55m Reception Counter & Desk Props B (CloseUpHeroPBR Terrazzo/Wood/Bakelite/Paper!)
            yield return Pose(new Vector3(2.38f, 1.34f, -3.62f), new Vector3(1.76f, 1.15f, -3.18f), 48f, torch: false);
            yield return Snap("17_P4_Closeup_ReceptionDesk_B.png", 5);

            // 18: Close-up AN01 Turning Page Fixed Normal (verifying zero alligator-skin bump!)
            if (scene.An01TurningPage != null)
            {
                scene.An01TurningPage.gameObject.SetActive(true);
                yield return Pose(new Vector3(2.14f, 1.35f, -3.60f), new Vector3(1.86f, 1.16f, -3.32f), 42f, torch: false);
                yield return Snap("18_P4_Closeup_An01TurnPage_FixedNormal.png", 5);
                scene.An01TurningPage.gameObject.SetActive(false);
            }

            // =========================================================================
            // PILLAR 3 (12..14): MINH ARTICULATED HAND + PEN + CURSIVE SIGNING + STAMP ON F101 V2.0
            // =========================================================================
            player.ExternalCameraControl = false;
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.EnterRoom(player.Feet), "POV enter room 101");
            Apply(casework.Observe(ObservationRegistry.F101Sheet, player.Feet, "LOC03"), "POV obs F101");
            Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "POV obs AS-05B");
            an02ClippedObsId = ObservationRegistry.Bed4Card;
            reportDraft = new F101Draft { Decision = FormStatus.Unverified };
            an02LargePrint = false;
            an02Mode = An02PresentationMode.Ward101Handheld;
            an02View = An02View.Preview;
            EnterAn02Clipboard3DImmediate();
            player.Eye.transform.SetPositionAndRotation(an02CamTargetPos, an02CamTargetRot);
            an02Surface.UpdateAnchorForCamera(an02CamTargetPos, an02CamTargetRot);
            player.Eye.fieldOfView = 62f;

            // 12: Hover pen over 3/4 live-ward F101 clipboard + clipped AS-05B + wooden tool tray!
            an02Surface.SetCaptureDemoPose(MinhSigningHandController.ActionMode.HoverPen, 0.5f);
            ui.Hide3DHotspotMarkers();
            yield return Snap("12_P3_An02_F101_HoverPen.png", 6);

            // 13: Mid cursive signature "N. H. Minh" (live calligraphic ink stroke + nib right on ink tip!)
            an02SignProgress = 0.72f;
            RenderAn02Clipboard3D();
            an02Surface.SetCaptureDemoPose(MinhSigningHandController.ActionMode.CursiveSign, 0.72f);
            ui.Hide3DHotspotMarkers();
            yield return Snap("13_P3_An02_F101_MidCursiveSign.png", 6);

            // 14: Wooden hospital rubber stamp pressing firmly onto stamp box!
            an02SignProgress = 1f;
            an02SignComplete = true;
            an02View = An02View.Confirm;
            RenderAn02Clipboard3D();
            an02Surface.SetCaptureDemoPose(MinhSigningHandController.ActionMode.StampPress, 0.42f);
            ui.Hide3DHotspotMarkers();
            yield return Snap("14_P3_An02_F101_RubberStampPress.png", 6);

            an02Surface.SigningHand?.ReleaseCaptureLock();
            ExitAn02Clipboard3D(clearDraft: true);

            // =========================================================================
            // PILLAR 5 (19..22): LAN EXPRESSIONS, EYE GAZE, 30-BONE PEN GRIP & GESTURES
            // =========================================================================
            player.ExternalCameraControl = false;
            player.Teleport(scene.Pad("AP02"));
            var lan = scene.LanActor;
            if (lan != null)
            {
                if (lanDirector != null) lanDirector.ExternalCutsceneOverride = true;
                var mark = scene.LanDeskPoint;
                if (mark != null) lan.transform.SetPositionAndRotation(mark.position, mark.rotation);
                lan.gameObject.SetActive(true);
                lan.SetHeldClipboardVisible(false);
                if (lan.receptionPen != null) lan.receptionPen.SetActive(true);

                // 19: Beat 0 (S08) — Writing with sculpted ballpoint pen in 30-bone tripod grip + downward eyelid follow!
                lan.LookTarget = null;
                lan.GazeYawBias = lan.GazePitchBias = 0f;
                lan.SetExpression(0.06f, 0.14f, 0.04f);
                lan.SetMicroExpression(browDown: 0.22f, eyeWide: 0f, eyeSquint: 0.08f);
                lan.PlayAction("Lan_ReceptionWrite", 0.01f, restart: true);
                lan.SetActionTime(0.85f);
                yield return Pose(new Vector3(2.38f, 1.56f, -2.92f), new Vector3(0.62f, 1.38f, -3.26f), 36f, torch: false);
                yield return Snap("19_P5_Lan_WriteTripod_S08.png", 10);

                // 20: Beat 1 (CH01-D03) — Pen set down, Lan_ReceptionListen, lifted head/eyes + warm-weary Duchenne eye contact!
                lan.PlayAction("Lan_ReceptionListen", 0.01f, restart: true);
                lan.SetActionTime(1.0f);
                lan.LookTarget = player.Eye.transform;
                lan.GazeYawBias = -2.5f;
                lan.GazePitchBias = 0f;
                lan.SetExpression(0.28f, 0.14f, 0.06f);
                lan.SetMicroExpression(browDown: 0.04f, eyeWide: 0.10f, eyeSquint: 0.18f);
                lan.ForceOpenEyes();
                yield return Pose(new Vector3(2.26f, 1.54f, -2.96f), new Vector3(0.56f, 1.44f, -3.24f), 34f, torch: false);
                for (int i = 0; i < 24; i++) yield return null; // Let smooth eye/head look-at settle cleanly!
                yield return Snap("20_P5_Lan_ListenEyeContact_D03.png", 4);

                // 21: Beat 2 (CH01-D05) — Eye-lead glance toward BOARD + graceful open-palm Lan_ReceptionBoard gesture peak!
                lan.PlayAction("Lan_ReceptionBoard", 0.01f, restart: true);
                lan.GazeYawBias = 14.5f;
                lan.GazePitchBias = 7.5f;
                lan.SetExpression(0.14f, 0.22f, 0.10f);
                lan.SetMicroExpression(browDown: 0.12f, eyeWide: 0.04f, eyeSquint: 0.14f);
                lan.ForceOpenEyes();
                for (int i = 0; i < 20; i++) yield return null;
                // Sample the held gesture before Lan begins to return the right hand to the desk.
                lan.SetActionTime(1.12f);
                yield return Snap("21_P5_Lan_BoardGesture_D05.png", 1);

                // 22: Close unobstructed inside-booth portrait inspecting eyes, vergence, hairline & collar poplin weave!
                lan.PlayAction("Lan_ReceptionListen", 0.01f, restart: true);
                lan.SetActionTime(0.6f);
                lan.GazeYawBias = -1.5f;
                lan.GazePitchBias = 0f;
                lan.SetExpression(0.24f, 0.16f, 0.08f);
                lan.SetMicroExpression(browDown: 0.08f, eyeWide: 0.06f, eyeSquint: 0.16f);
                lan.ForceOpenEyes();
                yield return Pose(new Vector3(1.32f, 1.50f, -3.02f), new Vector3(0.56f, 1.48f, -3.24f), 30f, torch: false);
                for (int i = 0; i < 24; i++) yield return null;
                yield return Snap("22_P5_Lan_ClosePortrait_Eyes.png", 4);

                lan.gameObject.SetActive(false);
                if (lanDirector != null) lanDirector.ExternalCutsceneOverride = false;
            }
            else
            {
                failure = "LanActor missing during POV capture";
            }

            report.Add("shots_count=" + shots.Count);
            report.Add("shots=" + string.Join(",", shots));
            report.Add("status=" + (failure == null ? "PASS" : "FAIL: " + failure));
            File.WriteAllLines(Path.Combine(directory, "pov-capture-report.txt"), report);
            Debug.Log("CTCC_POV_CAPTURE_DONE count=" + shots.Count + " status=" + (failure ?? "PASS"));
            Application.Quit(failure == null ? 0 : 1);
        }
    }
}
#endif
