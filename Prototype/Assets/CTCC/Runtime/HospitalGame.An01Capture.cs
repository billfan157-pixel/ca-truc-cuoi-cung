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
        /// Visual evidence, deterministic 1080p@60fps video capture &amp; stereo audio-timeline exporter
        /// for AN01 AAA Cutscene Upgrade v3.0 (DEC-V37-AN01-03):
        ///   -ctcc-an01-capture &lt;dir&gt; [-ctcc-an01-video-fps 60]
        /// Captures 1920x1080 composited D3D12 hero PNG frames across EVERY milestone of Act 1, Act 2, and Act 3,
        /// AND when -ctcc-an01-video-fps &gt; 0 uses deterministic Time.captureFramerate to dump crisp 1080p frames +
        /// exact audio-timeline.tsv (SFX + VO clip names &amp; timestamps) for sample-accurate 48 kHz stereo muxing!
        /// </summary>
        private IEnumerator An01CutsceneCaptureRun(string directory)
        {
            Directory.CreateDirectory(directory);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            live = true;

            var report = new List<string>
            {
                "quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()],
                "api=" + SystemInfo.graphicsDeviceType,
                "gpu=" + SystemInfo.graphicsDeviceName,
                "resolution=" + Screen.width + "x" + Screen.height,
            };

            string failure = null;
            var shots = new List<string>();
            bool captureBusy = false;

            int videoFps = 0;
            string videoFpsArg = Argument("-ctcc-an01-video-fps");
            if (!string.IsNullOrEmpty(videoFpsArg) && int.TryParse(videoFpsArg, out int parsedFps))
                videoFps = Mathf.Clamp(parsedFps, 10, 60);
            bool testTorchOn = Argument("-ctcc-an01-torch") == "1";
            bool cameraOnly = Argument("-ctcc-qa-probe") == "hands";
            report.Add("source=" + (cameraOnly ? "URP camera without screen overlays" : "screen"));

            // A hidden Windows Player can return an all-black swap chain. For pose inspection,
            // explicitly request the current eye from URP, independently of desktop visibility.
            Texture2D ReadFrame()
            {
                if (!cameraOnly) return ScreenCapture.CaptureScreenshotAsTexture();
                var previous = RenderTexture.active;
                var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                try
                {
                    var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest
                        { destination = target };
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(player.Eye, request);
                    RenderTexture.active = target;
                    var frame = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                    frame.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                    return frame;
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                }
            }

            string videoActiveAct = null;
            string videoActiveDir = null;
            int videoFrameIndex = 0;
            string videoActiveMarker = "INIT";
            float actCaptureElapsed = 0f;
            var videoTrace = new List<string>();
            var performance = new List<string> { "frame\ttime\taction\tline\twristX\twristY\twristZ\tleftX\tleftY\tleftZ\thipsX\theadRoll\tbrow\tlipSeal\tjaw\tsleeve" };
            var audioTimeline = new List<string> { "act\ttime_sec\tkind\tcue\tclip_name\tgain\tduration" };

            void LogSfxCue(string cue, string clipName, Vector3 at, float gain)
            {
                if (string.IsNullOrEmpty(videoActiveAct)) return;
                audioTimeline.Add($"{videoActiveAct}\t{actCaptureElapsed:F4}\tsfx\t{cue}\t{clipName}\t{gain:F3}\t0");
            }

            void LogVoiceCue(string lineId, string clipName, float length)
            {
                if (string.IsNullOrEmpty(videoActiveAct)) return;
                audioTimeline.Add($"{videoActiveAct}\t{actCaptureElapsed:F4}\tvo\t{lineId}\t{clipName}\t0.920\t{length:F3}");
            }

            if (scene?.atmosphere != null) scene.atmosphere.OnCuePlayedForCapture += LogSfxCue;
            if (voice != null) voice.OnVoicePlayedForCapture += LogVoiceCue;

            IEnumerator CaptureVideoLoop(string actName)
            {
                if (videoFps <= 0) yield break;
                videoActiveAct = actName;
                videoActiveDir = Path.Combine(directory, "video_" + actName);
                Directory.CreateDirectory(videoActiveDir);
                videoFrameIndex = 0;
                actCaptureElapsed = 0f;
                Time.captureFramerate = videoFps;
                var lan = actName == "act1" ? scene?.LanActor : null;
                var bones = lan != null ? lan.GetComponentsInChildren<Transform>(true)
                    .Where(b => b.name.StartsWith("mixamorig:", StringComparison.Ordinal)).ToDictionary(b => b.name) : null;
                var meshes = lan != null ? lan.GetComponentsInChildren<SkinnedMeshRenderer>(true) : null;
                var faces = meshes?.Where(m => m.name.StartsWith("Lan_Body_LOD", StringComparison.Ordinal)).ToArray();
                var shirts = meshes?.Where(m => m.name.StartsWith("Lan_Uniform_LOD", StringComparison.Ordinal)).ToArray();
                float Weight(SkinnedMeshRenderer skin, string shape) =>
                    skin.GetBlendShapeWeight(skin.sharedMesh.GetBlendShapeIndex(shape));

                while (videoActiveAct == actName)
                {
                    yield return new WaitForEndOfFrame();
                    try
                    {
                        Texture2D tex = ReadFrame();
                        if (tex != null)
                        {
                            byte[] jpg = tex.EncodeToJPG(90);
                            Destroy(tex);
                            string fname = $"f_{videoFrameIndex:D5}.jpg";
                            File.WriteAllBytes(Path.Combine(videoActiveDir, fname), jpg);
                            if (lan != null && lan.isActiveAndEnabled)
                            {
                                var face = Array.Find(faces, m => m.isVisible) ?? faces[0];
                                var shirt = Array.Find(shirts, m => m.isVisible) ?? shirts[0];
                                Vector3 Local(string bone) => lan.transform.InverseTransformPoint(bones["mixamorig:" + bone].position);
                                var r = Local("RightHand");
                                var l = Local("LeftHand");
                                float roll = (Quaternion.Inverse(lan.transform.rotation) * bones["mixamorig:Head"].rotation).eulerAngles.z;
                                performance.Add(FormattableString.Invariant($"{videoFrameIndex}\t{actCaptureElapsed:F4}\t{lan.ActiveActionName}\t{lan.ActiveLineId}\t{r.x:F5}\t{r.y:F5}\t{r.z:F5}\t{l.x:F5}\t{l.y:F5}\t{l.z:F5}\t{Local("Hips").x:F5}\t{roll:F3}\t{Weight(face,"Brow_InnerUp"):F2}\t{Weight(face,"Viseme_PP"):F2}\t{Weight(face,"Jaw_Open"):F2}\t{Weight(shirt,"Desk_ReachFold"):F2}"));
                            }
                            if (videoFrameIndex % 10 == 0)
                            {
                                var cam = player?.Eye;
                                Vector3 cPos = cam != null ? cam.transform.position : Vector3.zero;
                                Vector3 cRot = cam != null ? cam.transform.eulerAngles : Vector3.zero;
                                float cFov = cam != null ? cam.fieldOfView : 0f;
                                videoTrace.Add($"{actName}|{fname}|t={actCaptureElapsed:F2}|m={videoActiveMarker}|cam=({cPos.x:F2},{cPos.y:F2},{cPos.z:F2})|rot=({cRot.x:F1},{cRot.y:F1})|fov={cFov:F1}|torch={player?.IsTorchOn}");
                            }
                            videoFrameIndex++;
                        }
                    }
                    finally
                    {
                        actCaptureElapsed += 1f / videoFps;
                    }
                }
                Time.captureFramerate = 0;
            }

            IEnumerator CaptureScreenAfter(string filename, float delaySec)
            {
                if (delaySec > 0f)
                {
                    float elapsed = 0f;
                    while (elapsed < delaySec)
                    {
                        yield return null;
                        // Match the director's clock even on the frame after a synchronous PNG readback.
                        elapsed += Time.captureFramerate > 0 ? Time.deltaTime :
                            cameraOnly ? Mathf.Min(Time.unscaledDeltaTime, .05f) : Time.unscaledDeltaTime;
                    }
                }
                while (captureBusy) yield return null;
                captureBusy = true;
                yield return new WaitForEndOfFrame();
                try
                {
                    Texture2D tex = ReadFrame();
                    if (tex != null)
                    {
                        byte[] png = tex.EncodeToPNG();
                        Destroy(tex);
                        File.WriteAllBytes(Path.Combine(directory, filename), png);
                        shots.Add(filename);
                    }
                }
                finally
                {
                    captureBusy = false;
                }
            }

            void ScheduleShot(string filename, float delaySec) => StartCoroutine(CaptureScreenAfter(filename, delaySec));

            var settings = new VisitSettings
            {
                volume = 0f, sfxVolume = 1f, ambienceVolume = 0.85f,
                reduceMotion = false, disableCameraAssist = false, captions = true, sfxCaptions = false,
                textScale = 1.0f, fov = 66f
            };

            try
            {
                Apply(casework.Begin(scene.Pad("AP00").position, settings), "Capture T03 begin");
                scene.interactables?.ResetSessionProps();
                Apply(casework.TakeMailboxPackage(scene.Pad("AP00").position, equipGateKey: true), "Capture T03 mailbox");
                Apply(casework.OpenGate(scene.Pad("AP00").position, BackpackCatalog.GateKey), "Capture T03 T02");
                player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));
                player.SetTorchEnabled(testTorchOn);
                ui.ClearTransientMessages();
            }
            catch (Exception ex) { failure = ex.ToString(); }

            if (failure == null)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                var act1FrameMs = new List<float>(1200);
                var act1Markers = new List<string>();
                float t0 = Time.unscaledTime;
                videoActiveMarker = "T03_PRE";
                if (videoFps > 0) StartCoroutine(CaptureVideoLoop("act1"));

                StartAn01Transition(
                    AnchorTransitionKind.An01EnterB_T03,
                    () => casework.AtHubAsync(player.Feet),
                    () => dreadDirector?.NotifyMajorBeatQuietWindow(12f),
                    overrideFastPath: false,
                    onBeatMarker: m =>
                    {
                        act1Markers.Add(m);
                        videoActiveMarker = m;
                        if (m == "T03_P1_LEDGER_PICKUP")
                        {
                            if (cameraOnly)
                            {
                                ScheduleShot("00-reach.png", .33f);
                                ScheduleShot("00-grasp.png", .55f);
                                ScheduleShot("00-load.png", .82f);
                            }
                            ScheduleShot("01-T03-P1-hands-ledger-2012.png", 1.85f);
                        }
                        else if (m == "T03_P2_AS05_FIREWALL") ScheduleShot("02-T03-P2-as05-blur-glass-0317.png", 2.45f);
                        else if (m == "T03_P3_BRACE_BLINK_COMMIT") ScheduleShot("03-T03-P3-counter-brace-drop.png", 0.95f);
                        else if (m == "T03_P4_REALITY_OVERWRITE") ScheduleShot("04-T03-P4-overwrite-2005-3200k.png", 1.95f);
                        else if (m == "T03_P5A_LAN_D03") ScheduleShot("05-T03-P5A-lan-d03-clock0317.png", 1.95f);
                        else if (m == "T03_P5B_MINH_D04_SILENCE") ScheduleShot("06-T03-P5B-minh-d04-silence.png", 1.50f);
                        else if (m == "T03_P5C_LAN_D05_D07") ScheduleShot("07-T03-P5C-lan-d05-d07-gesture.png", 1.15f);
                        else if (m == "T03_P6_BOARD_DOOR_TWIST") ScheduleShot("08-T03-P6-board-pan.png", 1.05f);
                        else if (m == "T03_P6B_DOOR_CLOSING_TWIST") ScheduleShot("09-T03-P6-empty-chair-door-closing.png", 0.62f);
                    });

                while (busy || anchorDirector.IsCinematicActive)
                {
                    if (!captureBusy) act1FrameMs.Add(Time.unscaledDeltaTime * 1000f);
                    yield return null;
                }
                if (videoFps > 0)
                {
                    float tail = 0f;
                    while (tail < 0.45f) { tail += Time.deltaTime; yield return null; }
                }
                videoActiveAct = null;
                yield return null;
                while (captureBusy) yield return null;
                report.Add($"act1_wall_s={Time.unscaledTime - t0:F2} frames={act1FrameMs.Count} avg_ms={Avg(act1FrameMs):F2} p99_ms={P99(act1FrameMs):F2} markers={string.Join(",", act1Markers)}");

                // ---- ACT 2: CH01-T08 (4 Seamless Shots + HDR Electrical Arcs + Physical Gate Slam) ----
                voice?.StopCurrent();
                Apply(casework.Board(player.Feet), "Capture T08 T05");
                player.Teleport(scene.Pad("AP04"));
                Apply(casework.EnterRoom(player.Feet), "Capture T08 T06");
                Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "Capture T08 obs 101B");
                Apply(casework.Observe(ObservationRegistry.Bed2Transfer, player.Feet, "LOC03"), "Capture T08 obs 101C");
                Apply(casework.Observe(ObservationRegistry.Bed3Meds, player.Feet, "LOC03"), "Capture T08 obs 101D");
                Apply(casework.Observe(ObservationRegistry.ShiftGuide, player.Feet, "STAFF"), "Capture T08 obs shift");
                var refSub = PrepareSpatialCh01RefutationSubmission();
                Apply(casework.SubmitF101(FormStatus.Refuted, refSub, DeskTestFeet, out _), "Capture T08 F101");
                player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));
                player.SetTorchEnabled(testTorchOn);
                ui.ClearTransientMessages();
                yield return new WaitForSecondsRealtime(0.25f);

                var act2FrameMs = new List<float>(900);
                var act2Markers = new List<string>();
                t0 = Time.unscaledTime;
                videoActiveMarker = "T08_PRE";
                if (videoFps > 0) StartCoroutine(CaptureVideoLoop("act2"));

                StartAn01Transition(
                    AnchorTransitionKind.An01CollapseR_T08,
                    () => casework.AtHubAsync(player.Feet),
                    () =>
                    {
                        lanDirector?.StopEncounter(false);
                        scene.atmosphere?.SetPenWriting(false, Vector3.zero);
                        if (player.BatterySeconds < 120) player.RestoreBattery(120);
                        scene.atmosphere?.SetReturnWalkRainScale(0.94f);
                        PresentLine("CH01-D13", 1, "B06");
                    },
                    overrideFastPath: false,
                    onBeatMarker: m =>
                    {
                        act2Markers.Add(m);
                        videoActiveMarker = m;
                        if (m.StartsWith("T08_S02_BRANCH_ANOMALY")) ScheduleShot("10-T08-S02-branch-anomaly.png", 0.90f);
                        else if (m == "T08_S03_CORRIDOR_BLACKOUT_WAVE") ScheduleShot("11-T08-S03-corridor-arc-sparks.png", 2.48f);
                        else if (m == "T08_S04_DOOR_SILHOUETTE_CLICK") ScheduleShot("12-T08-S04-door-silhouette.png", 0.85f);
                        else if (m == "T08_S06_MOONLIGHT_REVEAL") ScheduleShot("13-T08-S06-tungsten-moonlight.png", 0.85f);
                        else if (m == "T08_S07_GATE_SLAM_LOCK") ScheduleShot("14-T08-S07-gate-slam-locked.png", 1.15f);
                    });

                while (busy || anchorDirector.IsCinematicActive)
                {
                    if (!captureBusy) act2FrameMs.Add(Time.unscaledDeltaTime * 1000f);
                    yield return null;
                }
                if (videoFps > 0)
                {
                    float tail = 0f;
                    while (tail < 0.50f) { tail += Time.deltaTime; yield return null; }
                }
                else yield return new WaitForSecondsRealtime(0.45f);
                videoActiveAct = null;
                yield return null;
                while (captureBusy) yield return null;
                yield return CaptureScreenAfter("15-T08-post-handoff-D13.png", 0f);
                report.Add($"act2_wall_s={Time.unscaledTime - t0:F2} frames={act2FrameMs.Count} avg_ms={Avg(act2FrameMs):F2} p99_ms={P99(act2FrameMs):F2} markers={string.Join(",", act2Markers)}");

                // ---- ACT 3: CH01-T10 (2 Seamless Shots + Flashlight ON + Diegetic Ink-Bleed + Corridor Handoff) ----
                voice?.StopCurrent();
                player.Teleport(new Vector3(4.0f, 0.015f, -19.2f), Quaternion.Euler(0f, 180f, 0f));
                Apply(casework.OutsideAttempt(player.Feet), "Capture T10 T09");
                player.Teleport(scene.Pad("AP02").position, Quaternion.LookRotation(new Vector3(1.61f, 0f, -3.40f) - scene.Pad("AP02").position));
                player.SetTorchEnabled(true);
                ui.ClearTransientMessages();
                scene.B08Echo?.Sync(State, player.Eye.transform, scene.atmosphere, reducedMotion: false, instantForQa: true);
                yield return new WaitForSecondsRealtime(0.25f);

                var act3FrameMs = new List<float>(600);
                var act3Markers = new List<string>();
                t0 = Time.unscaledTime;
                videoActiveMarker = "T10_PRE";
                if (videoFps > 0) StartCoroutine(CaptureVideoLoop("act3"));

                StartAn01Transition(
                    AnchorTransitionKind.An01HandoffCh02_T10,
                    () => casework.AtHubAsync(player.Feet),
                    () =>
                    {
                        scene.atmosphere?.SetReturnWalkRainScale(1f);
                        ui.ShowChapterCard("CHƯƠNG 02  ·  17.11.2012", "PHÒNG BỆNH TRỐNG", 4.6f);
                        PresentLine("CH02-D01");
                    },
                    overrideFastPath: false,
                    onBeatMarker: m =>
                    {
                        act3Markers.Add(m);
                        videoActiveMarker = m;
                        if (m == "T10_S01_INK_BLEED") ScheduleShot("16-T10-S01-diegetic-ink-bleed.png", 2.35f);
                        else if (m == "T10_S03_CORRIDOR_OVERTURE") ScheduleShot("17-T10-S03-corridor-red-overture.png", 1.75f);
                    });

                while (busy || anchorDirector.IsCinematicActive)
                {
                    if (!captureBusy) act3FrameMs.Add(Time.unscaledDeltaTime * 1000f);
                    yield return null;
                }
                if (videoFps > 0)
                {
                    float tail = 0f;
                    while (tail < 0.70f) { tail += Time.deltaTime; yield return null; }
                }
                else yield return new WaitForSecondsRealtime(0.65f);
                videoActiveAct = null;
                yield return null;
                while (captureBusy) yield return null;
                yield return CaptureScreenAfter("18-T10-post-handoff-CH02-corridor.png", 0f);
                report.Add($"act3_wall_s={Time.unscaledTime - t0:F2} frames={act3FrameMs.Count} avg_ms={Avg(act3FrameMs):F2} p99_ms={P99(act3FrameMs):F2} markers={string.Join(",", act3Markers)}");

                if (videoTrace.Count > 0)
                    File.WriteAllLines(Path.Combine(directory, "video-trace.txt"), videoTrace);
                if (audioTimeline.Count > 1)
                    File.WriteAllLines(Path.Combine(directory, "audio-timeline.tsv"), audioTimeline);
                if (performance.Count > 1)
                    File.WriteAllLines(Path.Combine(directory, "lan-performance.tsv"), performance);

                while (captureBusy) yield return null;
            }

            if (scene?.atmosphere != null) scene.atmosphere.OnCuePlayedForCapture -= LogSfxCue;
            if (voice != null) voice.OnVoicePlayedForCapture -= LogVoiceCue;
            Time.captureFramerate = 0;

            bool passed = failure == null && shots.Count >= (cameraOnly ? 21 : 17) && !anchorDirector.HasAnyActiveOverrides;
            report.Add("overrides_clean=" + (!anchorDirector.HasAnyActiveOverrides));
            report.Add("shots_count=" + shots.Count);
            report.Add("shots=" + string.Join(",", shots));
            report.Add("result=" + (passed ? "PASS" : "FAIL"));
            if (failure != null) report.Add(failure);

            File.WriteAllLines(Path.Combine(directory, "an01-capture-report.txt"), report);
            Debug.Log("CTCC_AN01_CAPTURE " + (passed ? "PASS " : "FAIL ") + shots.Count);
            FinishQa(passed);
        }

        private static float Avg(List<float> vals)
        {
            if (vals == null || vals.Count == 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < vals.Count; i++) sum += vals[i];
            return sum / vals.Count;
        }

        private static float P99(List<float> vals)
        {
            if (vals == null || vals.Count == 0) return 0f;
            var sorted = vals.OrderBy(v => v).ToArray();
            int idx = Mathf.Clamp(Mathf.CeilToInt(sorted.Length * 0.99f) - 1, 0, sorted.Length - 1);
            return sorted[idx];
        }
    }
}
#endif
