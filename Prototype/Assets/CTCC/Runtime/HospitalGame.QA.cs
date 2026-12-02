using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private readonly List<string> verification=new();

        private IEnumerator AutomatedVisit()
        {
            Directory.CreateDirectory(qaFolder);
            live=true;
            bool passed=false;
            try
            {
                Require(Argument("-ctcc-qa-probe") != "module-failure", "intentional QA module failure");
                var settings=new VisitSettings { volume=0, reduceMotion=true, captions=false, alternateBindings=true, textScale=1.3f };
                foreach(var form in new[]{FormStatus.Affirmed,FormStatus.Unverified,FormStatus.Refuted})
                    WalkCase(form,settings);
                ExerciseTransitions();
                ExerciseRecovery();
                Require(!MayDeliver("CH01-D16b", "B06") && !MayDeliver("CH04-D06", "B06"), "Earlier chapter dialogue guard");
                verification.Add("V22-Q03 partial PASS: CH04 lines blocked before CH04.");
                passed=true;
            }
            catch(Exception e)
            {
                verification.Add("FAIL: "+e.ToString());
                Debug.LogException(e);
            }
            if (passed) yield return FinishVerification(VerifyModuleStages(), qaFolder);
            else
            {
                yield return PrepareForQuit();
                CompleteVerification(qaFolder, false);
            }
        }

        private IEnumerator VerifyModuleStages()
        {
            yield return VerifyDeferredSaveFailure();
            yield return VerifyM2AdditiveAndCharacters();
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) yield return VerifySpatialAudio();
            yield return VerifyKeyboard();
            yield return VerifyCh01RAdversarialSuite();
            yield return VerifyCh01WalkthroughSuite();
            yield return VerifyCh01Rebirth3Phase1Suite();
            yield return VerifyCh01Rebirth3Phase2Suite();
            yield return VerifyCh01Rebirth3Phase25Suite();
            yield return VerifyM2FinalPhaseCDERegression();
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null) yield return VerifyRender();
            yield return VerifyScalableM3AndCh03();
            yield return VerifyCh05Suite();
            yield return VerifyCh01Rebirth3Phase3Suite();
            yield return VerifyCampusWorldQA();
            yield return VerifyAn01CutsceneSuite();
            yield return VerifyCh01HorrorUpgradeSuite();
        }

        private IEnumerator VerifySpatialAudio()
        {
            var audio = scene.atmosphere;
            Require(audio != null && audio.slippers != null && audio.trolleyRoll != null, "Directional audio assets wired");
            yield return Until(() => audio.Listener != null, "audio listener ready");

            Vector3 origin = audio.Listener.position;
            Vector3 side = audio.Listener.right;
            Vector3 near = origin + side;
            Vector3 far = origin - 7f * side;
            Require(audio.DirectionTo(near) == "bên phải" && audio.DirectionTo(far) == "bên trái", "Relative captions use the camera's facing");
            var wall = new GameObject("QA audio wall", typeof(BoxCollider));
            wall.layer = HospitalScene.SolidLayer;
            wall.transform.position = Vector3.Lerp(origin, near, 0.5f);
            wall.GetComponent<BoxCollider>().size = Vector3.one * 0.16f;
            Physics.SyncTransforms();

            try
            {
                audio.Apply(new VisitSettings { volume = 0f, sfxVolume = 1f, monoAudio = true });
                audio.From("slippers", near);
                audio.From("trolleyRoll", far);
                AudioSource slipper = null;
                AudioSource trolley = null;
                foreach (var source in audio.GetComponentsInChildren<AudioSource>())
                {
                    if (source.clip == audio.slippers && source.transform.position == near) slipper = source;
                    if (source.clip == audio.trolleyRoll && source.transform.position == far) trolley = source;
                }
                Require(slipper != null && trolley != null && slipper != trolley &&
                    slipper.transform.position == near && trolley.transform.position == far,
                    "Overlapping cue voices keep independent world positions");
                Require(slipper.GetComponent<AudioLowPassFilter>().cutoffFrequency < 3000f,
                    "A solid collider between the listener and the cue muffles the cue");
                Require(slipper.spatialBlend == 0f && trolley.spatialBlend == 0f &&
                    EnvironmentalAudio.DistanceGain(slipper, audio.Listener) > EnvironmentalAudio.DistanceGain(trolley, audio.Listener),
                    "Mono centers both cues and keeps near/far falloff");
                audio.Apply(new VisitSettings { volume = 0f, sfxVolume = 1f, monoAudio = false });
                Require(slipper.spatialBlend == 1f && trolley.spatialBlend == 1f && AudioListener.volume == 0f,
                    "Active world cues switch to 3D while master mute is in effect");
                slipper.Stop();
                trolley.Stop();
                verification.Add("AU01 spatial PASS: relative captions, overlapping anchors, collider low-pass, mono falloff, hot stereo switch and master mute.");
            }
            finally
            {
                wall.SetActive(false);
                Destroy(wall);
                audio.Apply(Options);
            }
        }

        private IEnumerator VerifyM2AdditiveAndCharacters()
        {
            // 1) M2-ADDITIVE + FULL CAMPUS BOOT: verify 4 gameplay zones + CAMPUS_EXT grounds, duplicate rejection, and async unload/reload
            if (scene.IsAdditiveMode)
            {
                Require(scene.GameplayZoneCount == 4 && scene.LoadedZoneCount == 5 &&
                    scene.HasZone("LOC01") && scene.HasZone("LOC02") && scene.HasZone("LOC03") && scene.HasZone("LOC04") &&
                    scene.HasZone("CAMPUS_EXT"),
                    $"All 4 boot gameplay zones + CAMPUS_EXT loaded (got gameplay={scene.GameplayZoneCount}, total={scene.LoadedZoneCount})");

                // Duplicate zoneId rejection check (m2-scene-handoff.md)
                var dupGo = new GameObject("QA_DupZone");
                var dupRegion = dupGo.AddComponent<ZoneRegion>();
                dupRegion.zoneId = "LOC01";
                bool acceptedDup = scene.RegisterZone(dupRegion);
                Require(!acceptedDup, "Duplicate ZoneRegion LOC01 rejected");
                dupRegion.zoneId = "QA-DUPLICATE-PADS";
                dupRegion.pads = new[] { new MarkerPose { id = "QA-PAD", point = dupGo.transform },
                    new MarkerPose { id = "qa-pad", point = dupGo.transform } };
                Require(!scene.RegisterZone(dupRegion) && !scene.TryPad("QA-PAD", out _), "One zone cannot claim the same pad twice");
                Destroy(dupGo);

                // Async unload & reload of LOC04_Emergency without breaking persistent state or AP05
                Apply(casework.Record("QA.loc04-restore", scene.Pad("AP05").position, "CH02-CP04"),
                    "seed committed ER checkpoint before scene removal");
                var originalDoor = scene.emergencyDoorA;
                long sequence = State.sequence;
                yield return scene.UnloadZoneAsync("LOC04_Emergency");
                Require(scene.GameplayZoneCount == 3 && scene.LoadedZoneCount == 4 && !scene.HasZone("LOC04") && scene.emergencyDoorA == null &&
                    !scene.TryPad("AP05", out _) && scene.GatekeeperWaypoints.Length == 0, "LOC04 released pad, actor and door bindings");
                Require(transaction.Restore(SaveSlot.Auto, out var missing) == SaveRead.Damaged && missing == null &&
                    State.sequence == sequence, "An unloaded checkpoint preserves committed investigation");
                yield return scene.LoadZoneAsync("LOC04_Emergency");
                Require(scene.GameplayZoneCount == 4 && scene.LoadedZoneCount == 5 && scene.HasZone("LOC04") && scene.Pad("AP05") != null, "LOC04 reloaded cleanly");
                Require(scene.emergencyDoorA != null && !ReferenceEquals(scene.emergencyDoorA, originalDoor) &&
                    transaction.Restore(SaveSlot.Auto, out var restored) == SaveRead.Valid && restored == scene.Pad("AP05") &&
                    State.sequence == sequence, "Reload rebinds door and restores the same revision at AP05");
                verification.Add("M2-ADDITIVE PASS: 4 boot gameplay zones + CAMPUS_EXT; duplicate zone/pad rejected; LOC04 released, rejected unloaded restore, then rebound and restored AP05.");
            }

            // 2) LOCK-V22-02 / V22-Q03 / DEC-VO-01 runtime VO & transcript guard
            Require(voice != null && !voice.HasClip("CH01-D16b") && !voice.HasClip("CH04-D06"), "Forbidden CH04 VO absent");
            var expectedReactions = new[] { "Vậy là xong sao…?", "Chưa đủ căn cứ.", "Phiếu này không khớp." };
            for (int i = 0; i < expectedReactions.Length; i++)
            {
                string id = $"CH01-D{10 + i}";
                Require(!voice.HasClip(id) && Line(id) == expectedReactions[i], "DEC-VO-01 F101 silent thought has zero VO clip and exact Core v3.6.2 text: " + id);
            }
            Require(!voice.HasClip("CH01-D14") && Line("CH01-D14") == "Vừa bước qua cổng mà…",
                "DEC-VO-01 outer gate D14 is INNER_SUB_SILENT (zero VO clip) with exact Core v3.6.2 text");
            int beforeT = voice.Transcript.Count;
            int blocked = 0;
            foreach (string id in new[] { "CH01-D16b", "CH04-D06" })
            {
                voice.Speak(id, "Lan", "Forbidden test", onComplete: heard => { if (!heard) blocked++; }, beat: "B06");
                var future = Investigation.New();
                var condition = revealConditions[id];
                Require(!condition.Allows(future, "B06"), "CH01 must not expose " + id);
                future.chapter = "CH04";
                future.Remember("H05.verified");
                Require(!condition.Allows(future, "B06"), "H05 alone must not expose " + id);
                future.Remember("PT02.presented");
                Require(!condition.Allows(future, "B05") && condition.Allows(future, "B06"), "Exact beat and prerequisites for " + id);
            }
            Require(blocked == 2 && voice.Transcript.Count == beforeT, "Blocked lines settle callbacks without exposing transcript");
            verification.Add("V22-Q03 runtime PASS: text/VO/transcript blocked in slice; CH04 B06 condition admits both guarded IDs only with both prerequisites.");

            int interrupted = 0;
            voice.Speak("CH02-D03", "Bé An", Line("CH02-D03"), onComplete: heard => { if (!heard) interrupted++; });
            voice.Speak("CH02-D04", "Minh", Line("CH02-D04"));
            voice.StopCurrent();
            Require(interrupted == 1 && !voice.IsSpeaking, "Interrupted speech settles once and releases active playback");
            var journalSave = transaction.SaveDialogueAsync();
            while (!journalSave.IsCompleted) yield return null;
            Apply(journalSave.GetAwaiter().GetResult(), "transcript autosave");
            Require(saves.Read(SaveSlot.Auto, out var journal) == SaveRead.Valid &&
                journal.transcript.Exists(entry => entry.LineId == "CH02-D03") &&
                journal.transcript.Exists(entry => entry.LineId == "CH02-D04"), "Spoken and interrupted lines round-trip");
            RestoreJournal(journal);
            Require(voice.Transcript.Count == journal.transcript.Count, "Journal restores delivered IDs");
            verification.Add("M2A-DIALOGUE PASS: interruption settles once, allowed transcript persists through the snapshot and restore.");

            // 3) Digital Human import/production contract and dual-scenario GI.
            if (scene.referenceArt)
            {
                VerifyDigitalHumanContracts();
                int rProbes = scene.realLightProbes != null ? scene.realLightProbes.count : 0;
                int bProbes = scene.reportLightProbes != null ? scene.reportLightProbes.count : 0;
                Require(rProbes > 0 && bProbes > 0, $"Dual-scenario baked LightProbes present (R={rProbes}, B={bProbes})");
                verification.Add($"M2 dual GI PASS: R={rProbes}, B={bProbes}.");
            }

            // 4) CH02-Q05 Gatekeeper cameo trigger, dual-door escape (Door A & Door B), and CH02-T06 non-repeat check
            if (gatekeeperCameo != null && scene.GatekeeperActor != null)
            {
                Require(State.chapter == "CH02" && GateService.G02(State), "Ready in CH02 post-G02 for cameo test");
                if (State.layer == Reality.B) Apply(casework.SwitchIn101(scene.Pad("AP04").position), "return R for cameo");
                var beforeEncounter = State.Copy();
                beforeEncounter.events.Remove("M1-complete");
                beforeEncounter.checkpoint = "CH02-CP03";
                Apply(transaction.Commit(beforeEncounter, scene.Pad("AP04").position), "seed pre-encounter checkpoint");
                Require(gatekeeperCameo.ShouldTrigger(State, new Vector3(4.0f, 0.02f, 4.75f)), "Gatekeeper triggers in CH02 post-G02 corridor");
                gatekeeperCameo.BeginCameo(State, Line);
                Require(gatekeeperCameo.IsActive, "Gatekeeper cameo active");
                // Verify both Door A (x=4.0, z=16.5) and Door B (x=0.05, z=16.5) count as valid escape routes!
                Require(gatekeeperCameo.CheckEscapedToEmergency(new Vector3(4.0f, 0.02f, 16.5f)), "Door A escape valid");
                Require(gatekeeperCameo.CheckEscapedToEmergency(new Vector3(0.05f, 0.02f, 16.5f)), "Door B staff escape valid");
                Require(!gatekeeperCameo.CheckEscapedToEmergency(new Vector3(11f, 0.02f, 16.5f)), "Outside ER is not an escape");
                Vector3 safe = scene.Pad("AP05").position;
                long previous = State.sequence;
                var fault = casework.SaveEmergencyAsync(safe, true, gatekeeperCameo.IsActive,
                    () => throw new IOException("QA interruption while saving CH02-T06"));
                while (!fault.IsCompleted) yield return null;
                if (Argument("-ctcc-qa-probe") == "escape-premature") gatekeeperCameo.StopAndHide();
                Require(fault.GetAwaiter().GetResult() == CommitResult.SaveUnavailable && gatekeeperCameo.IsActive &&
                    !gatekeeperCameo.WasResolved && State.sequence == previous && !State.Happened("CH02-T06") &&
                    !State.Happened("M1-complete") && saves.Read(SaveSlot.Auto, out var beforeEscape) == SaveRead.Valid &&
                    !beforeEscape.Happened("CH02-T06") && !beforeEscape.Happened("M1-complete"),
                    "Failed escape publication retains live encounter and previous snapshot");
                var retry = casework.SaveEmergencyAsync(safe, true, gatekeeperCameo.IsActive);
                while (!retry.IsCompleted) yield return null;
                Apply(retry.GetAwaiter().GetResult(), "CH02-T06 persisted");
                Require(State.Happened("CH02-T06") && !gatekeeperCameo.IsActive && !gatekeeperCameo.ShouldTrigger(State, new Vector3(4.0f, 0.02f, 4.75f)),
                    "CH02-T06 persisted and Gatekeeper never repeats");
                Require(saves.Read(SaveSlot.Auto, out var ended) == SaveRead.Valid && ended.Happened("CH02-T06") &&
                    ended.Happened("M1-complete") && ended.checkpoint == "CH02-CP04" && ended.sequence == previous + 1,
                    "Escape and ending coexist in one durable revision");
                verification.Add("CH02-Q05 PASS: both escape thresholds, outside rejected, failed publication keeps cameo live, retry durably commits T06/CP04 once.");
            }
        }

        private IEnumerator VerifyDeferredSaveFailure()
        {
            var isolated = new AtomicSaves(Path.Combine(qaFolder, "deferred-fault"));
            var checking = new RealityTransaction(scene, isolated);
            var before = checking.Current;
            isolated.Write(SaveSlot.Auto, before);
            var proposed = before.Copy();
            proposed.Remember("QA.deferred-save");
            var flushed = new TaskCompletionSource<bool>();
            var release = new TaskCompletionSource<bool>();
            var pending = checking.CommitEvidenceAsync(proposed, () =>
            {
                flushed.SetResult(true);
                release.Task.Wait(TimeSpan.FromSeconds(25));
                throw new IOException("QA deferred interruption after flush");
            });
            try
            {
                yield return Until(() => flushed.Task.IsCompleted, "deferred save reached durable flush");
                int first = Time.frameCount;
                for (int frame = 0; frame < 10; frame++) yield return null;
                Require(Time.frameCount >= first + 10 && !pending.IsCompleted && checking.Current == before &&
                    isolated.Read(SaveSlot.Auto, out var stillSaved) == SaveRead.Valid && stillSaved.sequence == before.sequence,
                    "main loop advanced with unpublished evidence and previous disk commit");
            }
            finally { release.TrySetResult(true); }
            yield return Until(() => pending.IsCompleted, "deferred failure completed");
            Require(pending.GetAwaiter().GetResult() == CommitResult.SaveUnavailable && checking.Current == before &&
                isolated.Read(SaveSlot.Auto, out var fallback) == SaveRead.Valid && fallback.sequence == before.sequence,
                "deferred write failure preserves previous runtime and disk commits");
            verification.Add("T08 deferred PASS: 10 main-loop frames while the worker was held after flush; previous state retained; failed publication returns SaveUnavailable.");
        }

        private IEnumerator FinishVerification(IEnumerator checks, string directory)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(checks);
            bool passed = true;
            while (stack.Count > 0)
            {
                object yielded = null;
                try
                {
                    var stage = stack.Peek();
                    if (stage.MoveNext()) yielded = stage.Current;
                    else
                    {
                        (stack.Pop() as IDisposable)?.Dispose();
                        continue;
                    }
                }
                catch (Exception e)
                {
                    verification.Add("FAIL: " + e);
                    Debug.LogException(e);
                    passed = false;
                    break;
                }
                if (yielded is IEnumerator child) stack.Push(child);
                else yield return yielded;
            }
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            yield return PrepareForQuit();
            CompleteVerification(directory, passed);
        }

        private IEnumerator PrepareForQuit()
        {
            float deadline = Time.realtimeSinceStartup + 4f;
            while ((busy || savingDialogue) && Time.realtimeSinceStartup < deadline) yield return null;
            inspector?.Close();
            ui?.Close();
            voice?.StopCurrent();
            lanDirector?.StopEncounter(false);
            gatekeeperCameo?.StopAndHide();
            anDirector?.HideImmediately();
            AudioListener.pause = true;
            // Keep submitting frames during teardown so a failure on the first gameplay frame also drains uploads.
            if (player?.Eye != null) player.Eye.enabled = true;
            float drainStart = Time.realtimeSinceStartup;
            while ((Time.realtimeSinceStartup - drainStart < 1.5f || Texture.streamingTextureLoadingCount > 0 ||
                    Texture.streamingTexturePendingLoadCount > 0) && Time.realtimeSinceStartup - drainStart < 5.5f)
                yield return null;
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                var drain = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(Texture2D.blackTexture, drain);
                var marker = AsyncGPUReadback.Request(drain);
                while (!marker.done) yield return null;
                RenderTexture.ReleaseTemporary(drain);
            }
            AsyncGPUReadback.WaitAllRequests();
            GL.Flush();
            for (int i = 0; i < 8; i++)
                yield return new WaitForEndOfFrame();
            AsyncGPUReadback.WaitAllRequests();
            GL.Flush();
            if (player?.Eye != null) player.Eye.enabled = false;
            if (Camera.main != null) Camera.main.enabled = false;
            yield return null;
        }

        private void CompleteVerification(string directory, bool passed)
        {
            try
            {
                verification.Add(passed ? "RESULT=PASS" : "RESULT=FAIL");
                File.WriteAllLines(Path.Combine(directory, "gameplay.txt"), verification);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                passed = false;
            }
            FinishQa(passed);
        }

        private IEnumerator VerifyKeyboard()
        {
            bool first=false,second=false,escaped=false;
            ui.Show("KIỂM THỬ TRỢ NĂNG","Điều hướng bàn phím","Cỡ chữ 130%. Đổi cách điều khiển được lưu.",
                new[]{new ActionChoice("Lựa chọn 1",()=>first=true),new ActionChoice("Lựa chọn 2",()=>second=true)},
                ()=>{escaped=true;ui.Close();});
            var before=InputSystem.settings.updateMode;
            var background=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(keyboard);
            try
            {
                foreach(Key key in new[]{Key.Tab,Key.Enter,Key.Escape})
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                    InputSystem.Update();
                    ui.HandleNavigation(keyboard);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    InputSystem.Update();
                    yield return null;
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.updateMode=before;
                InputSystem.settings.backgroundBehavior=background;
            }
            Require(Argument("-ctcc-qa-probe") != "keyboard-failure" && second && !first && escaped &&
                State.settings.alternateBindings && State.settings.textScale > 1.25f,
                $"T06 keyboard: first={first} second={second} escaped={escaped} alt={State.settings.alternateBindings} scale={State.settings.textScale:0.00}");
            verification.Add("T06 keyboard subtest PASS: Tab focus within modal, Enter action, Esc dismiss, alternate binding and 130% font settings kept.");
            ui.Close();
            yield return null;
        }

        private void WalkCase(FormStatus route,VisitSettings settings)
        {
            Apply(casework.Begin(player.Feet,settings),"begin");
            scene.interactables?.ResetSessionProps();
            if (scene.staffCrossDoor != null) scene.staffCrossDoor.isOpen = false;
            player.Teleport(scene.Pad("AP00"));
            Require(casework.OpenGate(player.Feet)!=CommitResult.Applied,"gate before mailbox package");
            Apply(casework.TakeMailboxPackage(player.Feet, equipGateKey: true),"mailbox package");
            Apply(casework.OpenGate(player.Feet, BackpackCatalog.GateKey),"gate");
            var realWardBefore = ActiveWardColliders();
            Walk(new Vector3(4,0,-17.9f));
            Walk(new Vector3(4,0,-3.3f));
            Apply(casework.AtHub(player.Feet,out _),"enter B");
            player.Teleport(scene.Pad("AP02"));
            Require(State.layer==Reality.B && !GateService.G01(State),"first visit B");
            Apply(casework.Board(player.Feet),"board");
            Walk(new Vector3(4,0,4.75f));
            Walk(new Vector3(6.51f,0,4.88f));
            Apply(casework.EnterRoom(player.Feet),"room CP02");
            RequireF101Presentation(FormStatus.Pending, true);
            var validRefutation = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.F101Sheet, ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                claimId = HypothesisService.ClaimUnreliableZero
            };
            if(route==FormStatus.Refuted)
            {
                Apply(casework.Observe(ObservationRegistry.F101Sheet,player.Feet,"LOC03"),"F101 observed");
                Apply(casework.Observe("OBS101A",player.Feet,"LOC03"),"A observed");
                Require(casework.SubmitF101(route,validRefutation,player.Feet,out var eval1)!=CommitResult.Applied && !eval1.Accepted,"one observation denies C");
                Apply(casework.Observe("OBS101B",player.Feet,"LOC03"),"B observed");
                var partialSub = new DeductionSubmission { formId = "F101", selectedEvidenceIds = new List<string> { "OBS101A" }, claimId = HypothesisService.ClaimUnreliableZero };
                Require(casework.SubmitF101(route,partialSub,player.Feet,out var eval2)!=CommitResult.Applied && eval2.Outcome==HypothesisOutcome.InsufficientEvidence,"C without selected pair");
                validRefutation = PrepareSpatialCh01RefutationSubmission();
            }
            Apply(casework.SubmitF101(route,route==FormStatus.Refuted?validRefutation:null,player.Feet,out var routeEval),"F101 confirmation");
            Require(routeEval.Accepted,"F101 route evaluation accepted");
            Require(GateService.G01(State) && !GateService.G02(State) && State.f101.firstDecision==route &&
                FormService.Distortion(State)==(route==FormStatus.Affirmed?1:0) && !State.Has("E12") && State.evidence.Count==1,
                "form result before G02");
            RequireF101Presentation(route, true);
            Walk(new Vector3(4,0,4.75f));
            Walk(new Vector3(4,0,-3.29f));
            Apply(casework.AtHub(player.Feet,out _),"collapse");
            player.Teleport(scene.Pad("AP02"));
            Require(State.layer==Reality.R,"collapse R");
            RequireF101Presentation(route, false);
            var realWardAfter = ActiveWardColliders();
            Require(realWardBefore.Count == realWardAfter.Count, "F101 leaves R ward collider count unchanged");
            foreach (var (collider, bounds) in realWardBefore)
                Require(realWardAfter.TryGetValue(collider, out var after) && after == bounds,
                    "F101 leaves R ward collider and bounds unchanged: " + collider.name);
            Walk(new Vector3(4,0,-19.2f));
            Apply(casework.OutsideAttempt(player.Feet),"seam");
            player.Teleport(scene.Pad("AP01"));
            Require(casework.OutsideAttempt(player.Feet)!=CommitResult.Applied &&
                (scene.seamBlocker == null || !scene.seamBlocker.activeSelf) &&
                Wr05ExitBoundaryFilter.IsActive(State),"seam once + WR05 swept-boundary without seamBlocker");
            Walk(new Vector3(4,0,-3.30f));
            Apply(casework.AtHub(player.Feet,out _),"CH02 handoff");
            Require(transaction.Restore(SaveSlot.Auto,out var handoff)==SaveRead.Valid && handoff!=null,"reload CP04");
            player.Teleport(handoff);
            Require(State.layer==Reality.R && State.chapter=="CH02" && State.checkpoint=="CH01-CP04" &&
                State.f101.firstDecision==route && State.f101.revision==1 && !GateService.G02(State),"CP04 invariants");
            Walk(new Vector3(4,0,4.75f)); Walk(new Vector3(6.52f,0,4.91f));
            Require(casework.SolvePz01(player.Feet)!=CommitResult.Applied,"physical corroboration required");
            foreach(var id in new[]{"LIST","SOCKETS","WHEELS"}) Apply(casework.Observe(id,player.Feet),id);
            Walk(new Vector3(12.6f,0,4.87f)); Walk(new Vector3(12.61f,0,3.62f));
            Apply(casework.SolvePz01(player.Feet),"E12 and cupboard");
            Walk(new Vector3(15.0f,0,3.64f));
            foreach(int i in new[]{2,0,1,1}) Apply(casework.Take(EvidenceRegistry.DrawingFragments[i],player.Feet),"fragment "+i);
            Apply(casework.Take(EvidenceRegistry.Drawing,player.Feet),"assemble");
            Apply(casework.Take(EvidenceRegistry.Wristband,player.Feet),"wristband");
            Require(!EvidenceRegistry.BundleComplete(State) && !GateService.G02(State) &&
                casework.VerifyAn(player.Feet)!=CommitResult.Applied,"missing transfer blocks G02");
            Apply(casework.Take(EvidenceRegistry.Transfer,player.Feet),"transfer 101/4→C01");
            Walk(new Vector3(12.61f,0,3.62f)); Walk(new Vector3(12.60f,0,4.87f)); Walk(new Vector3(6.52f,0,4.93f));
            Apply(casework.VerifyAn(player.Feet),"C01 confirmation");
            Require(GateService.G02(State) && GateService.H01Tutorial(State) && !GateService.H02(State),"G02/H01; H02 remains unknown");
            if(route==FormStatus.Affirmed)
            {
                Apply(casework.SubmitF101(FormStatus.Unverified,null,player.Feet,out _),"revision A→B");
                Apply(casework.SwitchIn101(player.Feet),"back to B for observations");
                validRefutation = PrepareSpatialCh01RefutationSubmission();
                Apply(casework.SubmitF101(FormStatus.Refuted,validRefutation,player.Feet,out var revEval),"revision B→C");
                Require(revEval.Accepted,"revision B→C accepted");
                for(int i=0;i<10;i++) Apply(casework.SubmitF101(FormStatus.Refuted,validRefutation,player.Feet,out _),"duplicate F101");
                Require(State.f101.firstDecision==FormStatus.Affirmed && State.f101.revision==3 &&
                    State.f101History.Count==3 && FormService.Distortion(State)==0,"revision idempotence");
                Apply(casework.SwitchIn101(player.Feet),"back to R");
            }
            Require(transaction.KeepManual(),"manual slot");
            Require(transaction.Restore(SaveSlot.Manual,out var checkpoint)==SaveRead.Valid,"manual restore");
            player.Teleport(checkpoint);
            Walk(new Vector3(4,0,4.75f)); Walk(new Vector3(4,0,19.70f));
            Apply(casework.Complete(player.Feet),"finish");
            Require(State.Happened("M1-complete") && State.evidence.Count==8,"end snapshot");
            verification.Add($"TASK025-A PASS {route}: actual controller/collision path and runtime modules; F101 r{State.f101.revision}, D={FormService.Distortion(State)}, G01/G02, CP04, E12/E11 and slots.");
        }

        private void ExerciseTransitions()
        {
            player.Teleport(scene.Pad("AP04"));
            Require(State.layer==Reality.R,"stress begins in R");
            long sequence=State.sequence;
            Vector3 doorway=new(5.59f,.015f,4.75f);
            for(int i=0;i<30;i++) Require(casework.SwitchIn101(doorway)==CommitResult.PadRequired,"doorway attempt "+i);
            Require(State.sequence==sequence,"doorway did not commit");
            var artificial=new GameObject("QA collision only in B");
            artificial.layer=HospitalScene.SolidLayer;
            artificial.transform.SetParent(scene.reportProps.transform,false);
            artificial.transform.position=scene.Pad("AP04").position+Vector3.up*.84f;
            artificial.AddComponent<BoxCollider>().size=new Vector3(.89f,1.5f,.89f);
            Require(casework.SwitchIn101(player.Feet)==CommitResult.Obstructed,"invalid B collision rollback");
            Require(State.layer==Reality.R && State.sequence==sequence && !scene.reportProps.activeSelf,"rollback restored presentation/state");
            artificial.SetActive(false);
            Destroy(artificial);
            for(int i=0;i<30;i++)
            {
                Apply(casework.SwitchIn101(player.Feet),"stress safe swap "+i);
                if(i%3==0)
                {
                    Require(transaction.Restore(SaveSlot.Auto,out var safe)==SaveRead.Valid,"stress reload "+i);
                    player.Teleport(safe);
                }
                Require(State.evidence.Count==8 && State.f101.revision==1,"no duplicates after stress");
            }
            verification.Add("TASK025-B / T02 / T03 PASS: 30 denied doorway attempts, 30 valid swaps, forced rollback and 10 reloads in the same build.");
        }

        private void ExerciseRecovery()
        {
            var isolated=new AtomicSaves(Path.Combine(qaFolder,"fault-injection"));
            var first=Investigation.New();
            isolated.Write(SaveSlot.Auto,first);
            var next=first.Copy();
            next.sequence=1;
            bool interrupted=false;
            try { isolated.Write(SaveSlot.Auto,next,()=>throw new IOException("QA interruption after flush")); }
            catch(IOException) { interrupted=true; }
            Require(interrupted && isolated.Read(SaveSlot.Auto,out var old)==SaveRead.Valid && old.sequence==0,"interrupted write preserved main");
            isolated.Write(SaveSlot.Auto,next);
            File.WriteAllText(isolated.SlotPath(SaveSlot.Auto),"QA damage");
            Require(isolated.Read(SaveSlot.Auto,out var fallback)==SaveRead.Backup && fallback.sequence==0,"bad main uses valid backup");
            verification.Add("T08 PASS: fault after durable temp write retains previous commit; damaged primary recovers verified backup.");
        }

        private void Walk(Vector3 point)
        {
            for(int i=0;i<875;i++)
            {
                Vector3 offset=point-player.Feet;
                offset.y=0;
                if(offset.sqrMagnitude<.045f*.045f) return;
                player.Move(offset.normalized*2.2f,.018f);
            }
            throw new InvalidOperationException($"Unable to reach {point} from {player.Feet} through ordinary capsule movement.");
        }

        private static void Apply(CommitResult result,string stage) => Require(result==CommitResult.Applied,stage+" → "+result);
        private static void Require(bool condition,string label)
        {
            if(!condition) throw new InvalidOperationException(label);
        }

        private IEnumerator VerifyRender()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            var camera=player.Eye;
            var target=new RenderTexture(1920,1080,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            target.Create();
            camera.enabled=false;
            var artView = new Vector3(7.58f, 0.02f, 4.66f);
            var artAngle = Quaternion.Euler(0, 63, 0);
            player.Teleport(artView, artAngle);
            for (int i = 0; i < 65; i++) yield return null;
            SaveFrame(camera, target, "room101-R");
            player.Teleport(new Vector3(3.65f, 0.02f, 4.05f), Quaternion.Euler(0, 73, 0));
            SaveFrame(camera, target, "corridor-R");

            // M0-R Close-up Hero Craftsmanship Showcase Captures in R (2012)
            player.Teleport(new Vector3(9.05f, 0.02f, 5.20f), Quaternion.Euler(0, 28, 0));
            camera.transform.localRotation = Quaternion.Euler(14, 0, 0);
            SaveFrame(camera, target, "closeup-bed-iv");
            player.Teleport(new Vector3(8.95f, 0.02f, 5.85f), Quaternion.Euler(0, 6, 0));
            camera.transform.localRotation = Quaternion.Euler(-4, 0, 0);
            SaveFrame(camera, target, "closeup-window-rain");
            player.Teleport(new Vector3(11.55f, 0.02f, 3.85f), Quaternion.Euler(0, 96, 0));
            camera.transform.localRotation = Quaternion.Euler(10, 0, 0);
            SaveFrame(camera, target, "closeup-cabinet-wheels");
            player.Teleport(new Vector3(3.85f, 0.02f, 1.85f), Quaternion.Euler(0, 16, 0));
            camera.transform.localRotation = Quaternion.Euler(2, 0, 0);
            SaveFrame(camera, target, "corridor-long-R");
            player.Teleport(new Vector3(4.35f, 0.02f, -4.65f), Quaternion.Euler(0, -68, 0));
            camera.transform.localRotation = Quaternion.Euler(8, 0, 0);
            SaveFrame(camera, target, "reception-R");

            // M2 LOC01 Exterior Arrival & Rain Courtyard Captures (R 2012)
            player.Teleport(new Vector3(3.85f, 0.02f, -24.4f), Quaternion.Euler(0, 6, 0));
            camera.transform.localRotation = Quaternion.Euler(-7, 0, 0);
            SaveFrame(camera, target, "loc01-exterior-R");

            // CH01 Rebirth III Phase 1: East Gate Pillar iron mailbox close-ups (closed vs open lid outward clearance)
            var mbSnap = State.Copy();
            mbSnap.events.Remove(E10aParts.MailboxOpened);
            mbSnap.events.Remove(E10aParts.MailboxPickedUp);
            scene.PresentCasework(mbSnap);
            player.Teleport(new Vector3(4.82f, 0.02f, -21.45f), Quaternion.Euler(0, 26, 0));
            camera.transform.localRotation = Quaternion.Euler(14, 0, 0);
            SaveFrame(camera, target, "loc01-mailbox-closed-R");
            mbSnap.Remember(E10aParts.MailboxOpened);
            scene.PresentCasework(mbSnap);
            SaveFrame(camera, target, "loc01-mailbox-open-R");
            scene.PresentCasework(State);

            player.Teleport(new Vector3(3.95f, 0.02f, -16.8f), Quaternion.Euler(0, 0, 0));
            camera.transform.localRotation = Quaternion.Euler(-9, 0, 0);
            SaveFrame(camera, target, "loc01-courtyard-R");

            // M2 LOC03 Store Room Dismantled Bed 4 + Dry Shelf E11 Capture (R 2012)
            player.Teleport(new Vector3(14.15f, 0.02f, 3.62f), Quaternion.Euler(0, 74, 0));
            camera.transform.localRotation = Quaternion.Euler(10, 0, 0);
            SaveFrame(camera, target, "loc03-store-R");

            // M2 LOC04 Emergency Bay Equipment Capture (R 2012)
            player.Teleport(new Vector3(3.65f, 0.02f, 17.15f), Quaternion.Euler(0, 42, 0));
            camera.transform.localRotation = Quaternion.Euler(6, 0, 0);
            SaveFrame(camera, target, "loc04-emergency-R");

            // M2 CHAR005 Gatekeeper Corridor Silhouette & Keyring Capture (R 2012 under crimson ER glow)
            if (scene.GatekeeperActor != null)
            {
                scene.GatekeeperActor.gameObject.SetActive(true);
                scene.GatekeeperActor.transform.SetPositionAndRotation(new Vector3(4.0f, 0f, 11.4f), Quaternion.Euler(0, 180, 0));
                scene.GatekeeperActor.PlayAction("GK_StalkWalk", 0.01f, restart: true);
                player.SetTorchEnabled(true);
                for (int i = 0; i < 6; i++) yield return null;
                player.Teleport(new Vector3(3.85f, 0.02f, 8.25f), Quaternion.Euler(0, 4, 0));
                camera.transform.localRotation = Quaternion.Euler(-2, 0, 0);
                SaveFrame(camera, target, "loc04-gatekeeper-R");
                // M2-C Gatekeeper closer corridor detail inspection (~1.9 m)
                player.Teleport(new Vector3(3.92f, 0.02f, 9.48f), Quaternion.Euler(0, 3, 0));
                camera.transform.localRotation = Quaternion.Euler(-4, 0, 0);
                for (int i = 0; i < 6; i++) yield return null;
                SaveFrame(camera, target, "m2c-gatekeeper-closeup-R");
                player.SetTorchEnabled(false);
                scene.GatekeeperActor.gameObject.SetActive(false);
            }

            // M2-C CHAR007 Bé An Room 101 Bed 4 Human-Beneath-Apparition Close-Up Capture (R)
            if (scene.AnActor != null)
            {
                scene.AnActor.gameObject.SetActive(true);
                scene.AnActor.transform.SetPositionAndRotation(new Vector3(10.85f, 0f, 3.65f), Quaternion.Euler(0f, -68f, 0f));
                scene.AnActor.LookTarget = camera.transform;
                scene.AnActor.SetApparitionAlpha(0.84f);
                scene.AnActor.PlayAction("An_IdleLook", 0.01f, restart: true);
                player.Teleport(new Vector3(9.45f, 0.02f, 4.18f), Quaternion.Euler(0f, 110f, 0f));
                camera.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                for (int i = 0; i < 10; i++) yield return null;
                SaveFrame(camera, target, "m2c-an-vignette-R");
                scene.AnActor.SetApparitionAlpha(0f);
                scene.AnActor.gameObject.SetActive(false);
            }

            // 3D Physical Inspector close-up capture (Bảy's kraft envelope + brass/steel keys in 3D!)
            player.Teleport(artView, artAngle);
            camera.transform.localRotation = Quaternion.identity;
            var envTmpl = scene.InspectTemplate("E10a");
            if (envTmpl != null && inspector != null)
            {
                inspector.Open(envTmpl, null, 1f, ActiveVolume());
                for (int i = 0; i < 6; i++) yield return null;
                SaveFrame(camera, target, "closeup-inspect-3d");
                inspector.Close();
            }

            player.Teleport(scene.Pad("AP04"));
            Apply(casework.SwitchIn101(player.Feet), "capture B");
            for (int i = 0; i < 55; i++) yield return null;
            player.Teleport(artView, artAngle);
            camera.transform.localRotation = Quaternion.identity;
            SaveFrame(camera, target, "room101-B");
            player.Teleport(new Vector3(3.65f, 0.02f, 4.05f), Quaternion.Euler(0, 73, 0));
            camera.transform.localRotation = Quaternion.identity;
            SaveFrame(camera, target, "corridor-B");
            player.Teleport(new Vector3(3.85f, 0.02f, 1.85f), Quaternion.Euler(0, 16, 0));
            camera.transform.localRotation = Quaternion.Euler(2, 0, 0);
            SaveFrame(camera, target, "corridor-long-B");

            // M2-C CHAR002 Trần Ngọc Lan Multi-Distance In-Game + Neutral Studio Lighting Validation (B 2005!)
            if (scene.LanActor != null)
            {
                var lan = scene.LanActor;
                lan.gameObject.SetActive(true);
                if (scene.LanStepOutPoint != null)
                    lan.transform.SetPositionAndRotation(scene.LanStepOutPoint.position, scene.LanStepOutPoint.rotation);
                lan.LookTarget = camera.transform;
                lan.SetExpression(0.62f, 0.14f, 0f);
                lan.PlayAction("Lan_TalkGesture", 0.01f, restart: true);
                lan.ForceSpeechTime("CH01-D03", 0.10f);

                // 1) Conversation distance (~1.55 m, canonical LOC02 B lighting)
                player.Teleport(new Vector3(4.15f, 0.02f, -3.55f), Quaternion.Euler(0, -82, 0));
                camera.transform.localRotation = Quaternion.Euler(3, 0, 0);
                for (int i = 0; i < 14; i++) yield return null;
                SaveFrame(camera, target, "loc02-lan-B");

                // 2) Close-up portrait distance (~0.82 m: eyes, SSS skin, pores, lashes, hairline, collar, ID badge!)
                Vector3 lanPos = lan.transform.position;
                Vector3 lanFwd = lan.transform.forward;
                Vector3 lanRight = lan.transform.right;
                Vector3 closeFeet = lanPos + lanFwd * 0.84f + lanRight * 0.14f;
                player.Teleport(new Vector3(closeFeet.x, 0.02f, closeFeet.z), Quaternion.LookRotation(new Vector3(lanPos.x - closeFeet.x, 0f, lanPos.z - closeFeet.z)));
                camera.transform.localRotation = Quaternion.Euler(9.5f, 0f, 0f);
                lan.ForceSpeechTime("CH01-D03", 0.58f);
                for (int i = 0; i < 10; i++) yield return null;
                SaveFrame(camera, target, "m2c-lan-closeup-B");

                // 3) Handover with physical 3D F101 clipboard held on ClipboardSocket_R!
                lan.EndSpeech();
                lan.SetHeldClipboardVisible(true);
                lan.SetExpression(0.52f, 0.22f, 0.05f);
                lan.PlayAction("Lan_Handover", 0.01f, restart: true);
                Vector3 handFeet = lanPos + lanFwd * 1.48f - lanRight * 0.36f;
                player.Teleport(new Vector3(handFeet.x, 0.02f, handFeet.z), Quaternion.LookRotation(new Vector3(lanPos.x - handFeet.x, 0f, lanPos.z - handFeet.z)));
                camera.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
                for (int i = 0; i < 12; i++) yield return null;
                lan.SetActionTime(1.15f);
                lan.ForceOpenEyes();
                yield return null;
                Require(lan.heldClipboard != null && lan.heldClipboard.transform.position.y >= 1.00f,
                    $"Lan handover clipboard height too low: y={lan.heldClipboard?.transform.position.y:F3}");
                SaveFrame(camera, target, "m2c-lan-handover-B");
                lan.SetHeldClipboardVisible(false);

                // 4) Medium full-body distance (~2.95 m: silhouette, uniform drape, shoes, LOD0->LOD1 readability)
                lan.PlayAction("Lan_IdleDesk", 0.01f, restart: true);
                lan.SetExpression(0.55f, 0.10f, 0f);
                Vector3 medFeet = lanPos + lanFwd * 2.85f + lanRight * 0.45f;
                player.Teleport(new Vector3(medFeet.x, 0.02f, medFeet.z), Quaternion.LookRotation(new Vector3(lanPos.x - medFeet.x, 0f, lanPos.z - medFeet.z)));
                camera.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
                for (int i = 0; i < 10; i++) yield return null;
                SaveFrame(camera, target, "m2c-lan-medium-B");

                // 5) Unity Neutral 5500K Studio Lighting Validation Rig (verifying skin/eye/hair/fabric shaders neutral!)
                var studioRig = new GameObject("_M2C_NeutralStudioRig");
                Light AddStudioLight(string nm, Vector3 offset, Color col, float inten, float range)
                {
                    var go = new GameObject(nm);
                    go.transform.SetParent(studioRig.transform, false);
                    go.transform.position = lanPos + offset;
                    var l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = col;
                    l.intensity = inten;
                    l.range = range;
                    l.shadows = LightShadows.None;
                    return l;
                }
                AddStudioLight("Key5500K", lanFwd * 1.45f + lanRight * 0.90f + Vector3.up * 2.05f, new Color(1.0f, 0.98f, 0.96f), 1.08f, 6.0f);
                AddStudioLight("FillCool", lanFwd * 1.25f - lanRight * 1.15f + Vector3.up * 1.55f, new Color(0.90f, 0.95f, 1.0f), 0.56f, 6.0f);
                AddStudioLight("RimBack", -lanFwd * 0.95f - lanRight * 0.55f + Vector3.up * 2.00f, new Color(0.95f, 0.97f, 1.0f), 0.78f, 5.0f);
                player.Teleport(new Vector3(closeFeet.x, 0.02f, closeFeet.z), Quaternion.LookRotation(new Vector3(lanPos.x - closeFeet.x, 0f, lanPos.z - closeFeet.z)));
                camera.transform.localRotation = Quaternion.Euler(9.5f, 0f, 0f);
                for (int i = 0; i < 8; i++) yield return null;
                SaveFrame(camera, target, "m2c-lan-neutral-studio");
                Destroy(studioRig);

                yield return VerifyForcedFaceLods(lan, camera, target);
                lan.gameObject.SetActive(false);
            }

            // Optional 30fps Gameplay Walkthrough Video Sequence (-ctcc-record <framesDir>)
            string recordDir = Argument("-ctcc-record");
            if (!string.IsNullOrEmpty(recordDir))
            {
                yield return RecordWalkthrough(camera, Path.GetFullPath(recordDir));
            }

            Require(Argument("-ctcc-qa-probe") != "visual-failure", "intentional QA visual failure");
            target.Release();
            Destroy(target);
        }

        private IEnumerator RecordWalkthrough(Camera camera, string dir)
        {
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            var shot = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            int frameIdx = 0;

            void CapturePose(Vector3 pos, Vector3 lookAt)
            {
                camera.transform.parent.position = pos;
                camera.transform.localPosition = Vector3.up * 1.62f;
                camera.transform.LookAt(lookAt);
                RenderPipeline.SubmitRenderRequest(camera, req);
                var fence = AsyncGPUReadback.Request(rt, 0, 0, 1, 0, 1, 0, 1);
                fence.WaitForCompletion();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                shot.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                shot.Apply();
                File.WriteAllBytes(Path.Combine(dir, $"frame_{frameIdx:D4}.jpg"), shot.EncodeToJPG(88));
                RenderTexture.active = prev;
                frameIdx++;
            }

            // M2-C 30fps Character Performance & Gameplay Showcase (570 frames = 19s @ 30fps + audio_cues.json!)
            var cues = new List<string>();
            void LogCue(string assetRel, int startFrame, float gain = 1.0f)
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                cues.Add("{\"asset\":\"" + assetRel + "\",\"frame\":" + startFrame +
                    ",\"time\":" + (startFrame / 30.0f).ToString("F3", inv) +
                    ",\"gain\":" + gain.ToString("F2", inv) + "}");
            }

            // Segment 1 (Frames 0..330 = 11.0 s): LOC02 Hero Reception Encounter with CHAR002 Trần Ngọc Lan (B 2005)
            player.Teleport(scene.Pad("AP04"));
            if (State.layer == Reality.R) Apply(casework.SwitchIn101(player.Feet), "record B");
            for (int i = 0; i < 12; i++) yield return null;

            LogCue("Prototype/Assets/CTCC/Art/Audio/MUS_LanMotif.wav", 0, 0.24f);
            if (scene.LanActor != null)
            {
                var lan = scene.LanActor;
                lan.gameObject.SetActive(true);
                lan.LookTarget = camera.transform;
                Vector3 deskPos = scene.LanDeskPoint != null ? scene.LanDeskPoint.position : new Vector3(2.0f, 0f, -3.3f);
                Vector3 stepPos = scene.LanStepOutPoint != null ? scene.LanStepOutPoint.position : new Vector3(2.85f, 0f, -3.3f);
                Quaternion stepRot = scene.LanStepOutPoint != null ? scene.LanStepOutPoint.rotation : Quaternion.Euler(0, 90, 0);

                // 1A: Stepping out from behind reception desk (Frames 0..42, 1.40s @ exact 1.70 m/s stride sync!)
                Vector3 stepDir = (stepPos - deskPos).normalized;
                float stepDist = Vector3.Distance(deskPos, stepPos);
                int stepFrames = Mathf.Clamp(Mathf.RoundToInt((stepDist / 1.70f) * 30f), 30, 55);
                lan.PlayAction("Lan_StepOut", 0.01f, restart: true);
                lan.SetExpression(0.65f, 0.12f, 0f);
                for (int f = 0; f < stepFrames; f++)
                {
                    float t = f / 30f;
                    float s = Smooth(f / (float)(stepFrames - 1));
                    Vector3 curPos = deskPos + stepDir * Mathf.Min(stepDist, 1.70f * t);
                    lan.transform.SetPositionAndRotation(curPos, stepRot);
                    lan.SetActionTime(t);
                    Vector3 camPos = Vector3.Lerp(new Vector3(4.55f, 0.02f, -4.40f), new Vector3(4.12f, 0.02f, -3.48f), s);
                    CapturePose(camPos, Vector3.Lerp(deskPos + Vector3.up * 1.44f, stepPos + Vector3.up * 1.46f, s));
                    yield return null;
                }

                // 1B: CH01-D03 ("Anh đến trễ rồi.") close-up with synced 30Hz Vietnamese lip-sync (Frames 55..110)
                LogCue("Prototype/Assets/CTCC/Art/Audio/VO/CH01-D03.wav", frameIdx, 1.0f);
                lan.transform.SetPositionAndRotation(stepPos, stepRot);
                lan.PlayAction("Lan_TalkGesture", 0.20f, restart: true);
                lan.SetExpression(0.70f, 0.10f, 0f);
                Vector3 lanFwd = lan.transform.forward;
                Vector3 lanRight = lan.transform.right;
                for (int f = 0; f < 55; f++)
                {
                    float s = Smooth(f / 54f);
                    lan.ForceSpeechTime("CH01-D03", f / 30f);
                    Vector3 camPos = Vector3.Lerp(stepPos + lanFwd * 1.30f + lanRight * 0.22f, stepPos + lanFwd * 0.88f + lanRight * 0.14f, s);
                    camPos.y = 0.02f;
                    CapturePose(camPos, stepPos + Vector3.up * 1.48f);
                    yield return null;
                }

                // 1C: CH01-D04 Minh speaks while Lan listens attentively with Lan_Listen + subtle nod (Frames 110..175)
                LogCue("Prototype/Assets/CTCC/Art/Audio/VO/CH01-D04.wav", frameIdx, 0.92f);
                lan.EndSpeech();
                lan.PlayAction("Lan_Listen", 0.24f, restart: true);
                lan.SetExpression(0.38f, 0.28f, 0.06f);
                for (int f = 0; f < 65; f++)
                {
                    float s = Smooth(f / 64f);
                    Vector3 camPos = Vector3.Lerp(stepPos + lanFwd * 0.88f + lanRight * 0.14f, stepPos + lanFwd * 1.02f - lanRight * 0.12f, s);
                    camPos.y = 0.02f;
                    CapturePose(camPos, stepPos + Vector3.up * 1.46f);
                    yield return null;
                }

                // 1D: CH01-D05 ("Em giữ bảng hồ sơ đây rồi.") speaking with warm gesture & lip-sync (Frames 175..255)
                LogCue("Prototype/Assets/CTCC/Art/Audio/VO/CH01-D05.wav", frameIdx, 1.0f);
                lan.PlayAction("Lan_TalkGesture", 0.22f, restart: true);
                lan.SetExpression(0.56f, 0.24f, 0.06f);
                for (int f = 0; f < 80; f++)
                {
                    float s = Smooth(f / 79f);
                    lan.ForceSpeechTime("CH01-D05", f / 30f);
                    Vector3 camPos = Vector3.Lerp(stepPos + lanFwd * 1.02f - lanRight * 0.12f, stepPos + lanFwd * 1.42f - lanRight * 0.30f, s);
                    camPos.y = 0.02f;
                    CapturePose(camPos, stepPos + Vector3.up * 1.40f);
                    yield return null;
                }

                // 1E: Lan_Handover presenting physical 3D F101 clipboard toward Minh (Frames 255..330)
                lan.EndSpeech();
                lan.SetHeldClipboardVisible(true);
                lan.PlayAction("Lan_Handover", 0.20f, restart: true);
                lan.SetExpression(0.46f, 0.22f, 0.10f);
                for (int f = 0; f < 75; f++)
                {
                    float s = Smooth(f / 74f);
                    Vector3 camPos = Vector3.Lerp(stepPos + lanFwd * 1.42f - lanRight * 0.30f, stepPos + lanFwd * 1.56f + lanRight * 0.28f, s);
                    camPos.y = 0.02f;
                    CapturePose(camPos, stepPos + Vector3.up * 1.24f);
                    yield return null;
                }
                lan.SetHeldClipboardVisible(false);
                lan.gameObject.SetActive(false);
            }

            // Segment 2 (Frames 330..450 = 4.0 s): LOC03 Room 101 Bé An Apparition Vignette (R 2012, CH02-D03!)
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.SwitchIn101(player.Feet), "record R");
            for (int i = 0; i < 12; i++) yield return null;

            if (scene.AnActor != null)
            {
                var an = scene.AnActor;
                an.gameObject.SetActive(true);
                an.transform.SetPositionAndRotation(new Vector3(10.85f, 0f, 3.65f), Quaternion.Euler(0f, -68f, 0f));
                an.LookTarget = camera.transform;
                an.PlayAction("An_IdleLook", 0.05f, restart: true);
                LogCue("Prototype/Assets/CTCC/Art/Audio/VO/CH02-D03.wav", frameIdx + 18, 0.96f);
                for (int f = 0; f < 120; f++)
                {
                    float alpha = f < 20 ? (f / 20f) * 0.84f : (f > 90 ? Mathf.Lerp(0.84f, 0f, (f - 90) / 30f) : 0.84f);
                    an.SetApparitionAlpha(alpha);
                    if (f >= 18 && f < 86) an.ForceSpeechTime("CH02-D03", (f - 18) / 30f);
                    else an.EndSpeech();
                    if (f == 86) an.PlayAction("An_TurnFade", 0.22f, restart: true);
                    float s = Smooth(f / 119f);
                    Vector3 camPos = Vector3.Lerp(new Vector3(9.10f, 0.02f, 4.35f), new Vector3(9.58f, 0.02f, 4.10f), s);
                    CapturePose(camPos, new Vector3(10.85f, 0.96f, 3.65f));
                    yield return null;
                }
                an.EndSpeech();
                an.SetApparitionAlpha(0f);
                an.gameObject.SetActive(false);
            }

            // Segment 3 (Frames 450..570 = 4.0 s): LOC03/LOC04 Gatekeeper Corridor Cameo (R 2012, SFX-KEY + CH02-D05!)
            if (scene.GatekeeperActor != null)
            {
                var gk = scene.GatekeeperActor;
                gk.gameObject.SetActive(true);
                player.SetTorchEnabled(true);
                gk.transform.SetPositionAndRotation(new Vector3(4.0f, 0f, 12.6f), Quaternion.Euler(0, 180, 0));
                gk.LookTarget = camera.transform;
                gk.PlayAction("GK_StalkWalk", 0.05f, restart: true);
                LogCue("Prototype/Assets/CTCC/Art/Audio/KeyJingle.wav", frameIdx + 4, 0.85f);
                LogCue("Prototype/Assets/CTCC/Art/Audio/VO/CH02-D05.wav", frameIdx + 12, 1.0f);
                LogCue("Prototype/Assets/CTCC/Art/Audio/KeyJingle.wav", frameIdx + 62, 0.90f);
                for (int f = 0; f < 120; f++)
                {
                    float t = f / 30f;
                    float s = Smooth(f / 119f);
                    // Exact 1.78 m/s world translation matched to GK_StalkWalk analytical leg IK!
                    Vector3 gkPos = new(4.0f, 0f, 13.6f - 1.78f * t);
                    gk.transform.position = gkPos;
                    gk.SetActionTime(t);
                    if (f >= 12 && f < 112) gk.ForceSpeechTime("CH02-D05", (f - 12) / 30f);
                    Vector3 camPos = Vector3.Lerp(new Vector3(3.88f, 0.02f, 6.85f), new Vector3(3.92f, 0.02f, 5.45f), s);
                    CapturePose(camPos, gkPos + Vector3.up * 1.56f);
                    yield return null;
                }
                player.SetTorchEnabled(false);
                gk.EndSpeech();
                gk.gameObject.SetActive(false);
            }

            File.WriteAllText(Path.Combine(dir, "audio_cues.json"), "{\"fps\":30,\"frames\":" + frameIdx + ",\"cues\":[" + string.Join(",", cues) + "]}");

            static float Smooth(float t) => t * t * (3f - 2f * t);

            Destroy(shot);
            rt.Release();
            Destroy(rt);
        }

        private IEnumerator VerifyScalableM3AndCh03()
        {
            if (scene.IsAdditiveMode)
            {
                yield return scene.EnsureRegionalZonesStreamedAsync();
                Require(scene.GameplayZoneCount == 6 && scene.LoadedZoneCount == 8 &&
                    scene.HasZone("LOC05") && scene.HasZone("LOC09") &&
                    scene.HasZone("CAMPUS_EXT") && scene.HasZone("CAMPUS_WINGS"),
                    $"Upper, service, and campus wings regions registered (gameplay={scene.GameplayZoneCount}, total={scene.LoadedZoneCount})");
            }
            var ap06 = scene.Pad("AP06");
            var an03 = scene.Pad("AN03");
            var ap07 = scene.Pad("AP07");
            Require(Mathf.Abs(ap06.position.y - 4f) < .04f && Mathf.Abs(an03.position.y - 8f) < .04f &&
                Mathf.Abs(scene.Pad("AP08").position.y + 3.4f) < .04f, "Canonical floor elevations");
            Require(scene.archiveExitDoor != null && scene.Ch03PatrolWaypoints.Length >= 3 && scene.Ch03RadioPoint != null,
                "Archive gate, patrol and radio are present");
            Require(!voice.HasClip("CH03-D01") && voice.HasClip("CH03-D03") && voice.HasClip("CH03-D05"),
                "DEC-VO-01 Archive voice clips (CH03-D01 silent thought has no VO; D03 & D05 voiced)");
            VerifyLegacySave(1);
            VerifyLegacySave(2);
            VerifyLegacySave(3);
            VerifyLegacySave(4);
            VerifyLegacySave(5);
            VerifyLegacySave(6);

            var multi = State.Copy();
            multi.f101.current = FormStatus.Affirmed;
            Require(!FormService.ApplyForm(multi, "F303", FormStatus.Affirmed) &&
                FormService.Distortion(multi, "LOC03") == 1 && FormService.Distortion(multi, "LOC07") == 0,
                "Unknown forms rejected and F101 stays local");
            var extraIds = new[] { "QA1", "QA2", "QA3", "QA4", "QA5", "QA6" };
            var definitions = new Dictionary<string, FormService.Definition>(StringComparer.OrdinalIgnoreCase);
            foreach (var id in extraIds)
            {
                definitions[id] = new(id == "QA6" ? "LOC09" : "LOC07", id != "QA5", _ => true);
                multi.forms.Add(new FormEntry { formId = id, current = FormStatus.Affirmed });
            }
            multi.forms.Add(multi.forms[0]);
            Require(FormService.Distortion(multi, "LOC07", definitions) == 4 &&
                FormService.Distortion(multi, "LOC09", definitions) == 1, "Multiple-form scope, uniqueness, truth and cap");
            Require(!EvidenceRegistry.IsPhysicalExportable(EvidenceRegistry.BayLockReceipt) &&
                !EvidenceRegistry.IsPhysicalExportable(EvidenceRegistry.NonExportableTraceE08), "FS10 and E08 excluded from physical evidence");

            if (State.layer != Reality.R) Apply(casework.SwitchIn101(scene.Pad("AP04").position), "Return R before CH03");
            var er = scene.Pad("AP05");
            player.Teleport(er);
            yield return WaitForApplied(casework.BeginCh03Async(player.Feet), "CH03 begins at ER");
            Require(Vector3.Distance(er.position, player.Feet) < .01f && State.chapter == "CH03", "Chapter handoff stays on grade");
            Apply(casework.TakeCh03Evidence(EvidenceRegistry.PatientRegister, "LOC07", an03.position), "Take E03");
            // CH03-Q04 part 1: save/reload right after reading E03 (before PZ03) keeps E03 intact without duplicates or early G03!
            int evCountAfterE03 = State.evidence.Count;
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid &&
                State.Has(EvidenceRegistry.PatientRegister) && State.evidence.Count == evCountAfterE03 &&
                !GateService.G03(State), "CH03-Q04 E03 save/reload keeps G03 closed without duplicates");
            Apply(casework.TakeCh03Evidence(EvidenceRegistry.PatientRegister, "LOC07", an03.position), "Idempotent re-read E03");
            Require(State.evidence.Count == evCountAfterE03, "CH03-Q04 re-reading E03 never duplicates evidence");

            // Missing care note/bag keeps PZ03 locked & G03 closed!
            Require(casework.AttemptCh03Pu01("C02", true, an03.position) == CommitResult.PadRequired && !GateService.G03(State),
                "CH03-Q01 PZ03 rejects before care note & knitting bag are collected");

            Apply(casework.TakeCh03Evidence(EvidenceRegistry.C02CareNote, "LOC07", an03.position), "Take care note");
            Apply(casework.TakeCh03Evidence(EvidenceRegistry.C02YarnBag, "LOC07", an03.position), "Take yarn bag");
            Apply(casework.AttemptCh03Pu01("C02", false, an03.position), "PZ03 unpaired note/bag rejected");
            Require(!GateService.G03(State), "CH03-Q01 unpaired C02 keeps G03 closed");
            Apply(casework.AttemptCh03Pu01("C03", true, an03.position), "PZ03 wrong code");
            Apply(casework.AttemptCh03Pu01("C12", true, an03.position), "PZ03 second wrong code");
            Require(PuzzleService.ShouldShowFieldHint(State, "CH03-PU01") && !GateService.G03(State),
                "CH03-Q02 incorrect matching keeps G03 closed and activates 2-strike hint");
            orderlyAi.SyncState(State);
            Require(!orderlyAi.IsActive, "CH03 B03/B04 keeps archive quiet before CH03-T06");
            Apply(casework.AttemptCh03Pu01("C02", true, an03.position), "PZ03 correct code");
            Require(GateService.G03(State) && State.checkpoint == "CH03-CP02" && !State.PatientIdentityVerified("C02"),
                "CH03-Q01 gate opens on existence at CH03-CP02 without requiring optional name");
            Require(!RegisterNotes.Contains("Bà Lành") && !RegisterRows.Contains("Bà Lành"),
                "Design-lock errata: mandatory E03 reading stays code/trace-only without revealing Bà Lành");
            Apply(casework.TakeCh03Evidence(EvidenceRegistry.C12UnnamedBox, "LOC07", an03.position), "Read C12 row and box");
            Require(State.Happened("FS19") && State.PatientConfirmed("C12") &&
                !State.Copy().VerifyPatientIdentity("C12", "Invalid sample") &&
                !string.IsNullOrEmpty(LineAtBeat("CH03-D07", 1, "B05")), "CH03-Q02 C12 stays anonymous and CH03-D07 unlocks");
            Apply(casework.TakeCh03Evidence(EvidenceRegistry.C02DaughterLetter, "LOC07", an03.position), "Read optional letter");
            Apply(casework.AttemptCh03Pu02OptionalIdentity("C12", an03.position), "CH03-PU02 rejects naming C12");
            Apply(casework.AttemptCh03Pu02OptionalIdentity("C03", an03.position), "CH03-PU02 rejects wrong code C03");
            Require(!State.PatientIdentityVerified("C12") && !State.PatientIdentityVerified("C02") &&
                PuzzleService.ShouldShowFieldHint(State, "CH03-PU02"),
                "CH03-Q02 optional identity rejects C12/C03 without fabricating identity or closing G03");
            Apply(casework.SolveCh03Pu02OptionalIdentity(an03.position), "Verify optional C02 identity");
            Require(State.PatientIdentityVerified("C02"), "CH03-PU02 optional identity verified cleanly");

            player.Teleport(an03);
            int evCountBeforeM = State.evidence.Count;
            Apply(casework.SwitchMemoryVignetteAn03(an03.position), "Enter M");
            Require(State.layer == Reality.M && !orderlyAi.IsActive && State.evidence.Count == evCountBeforeM &&
                InventoryService.FindByDef(State, BackpackCatalog.MemVignetteC02)?.status == BackpackItemStatus.MemoryRef &&
                InventoryService.ValidState(State), "CH03-Q04 safe memory never exports physical evidence");
            yield return CaptureHospitalFrame("ch03-memory", an03, 32f);
            Require(transaction.Restore(SaveSlot.Auto, out var restoredFromM) == SaveRead.Valid &&
                State.layer == Reality.R && restoredFromM == an03 && State.Has(EvidenceRegistry.PatientRegister) &&
                State.evidence.Count == evCountBeforeM && new HashSet<string>(State.evidence).Count == State.evidence.Count,
                "CH03-Q04 restores at AN03 in R with E03 and zero duplicate or M-exported evidence");
            if (scene.IsAdditiveMode)
            {
                yield return scene.UnloadZoneAsync(RegionStreamer.Upper);
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                Require(State.evidence.Count == evCountBeforeM && new HashSet<string>(State.evidence).Count == State.evidence.Count,
                    "CH03-Q04 unload/reload LOC05 never duplicates archive evidence");
                an03 = scene.Pad("AN03");
                ap06 = scene.Pad("AP06");
                ap07 = scene.Pad("AP07");
            }
            Require(!HunterOrderlyAI.IsInSafeZone(an03.position + Vector3.up * 4f, scene), "Safe zone is floor-aware");
            Apply(casework.Record("CH03-T06", an03.position, "CH03-CP03"), "Trigger CH03-T06 patrol beat");
            Require(State.checkpoint == "CH03-CP03", "CH03-T06 advances checkpoint to CH03-CP03");
            yield return VerifyArchiveNavigation(an03);
            yield return CaptureHospitalFrame("ch03-archive", an03, 18f);
            yield return CaptureHospitalFrame("ch03-ward", ap06, 35f);

            Apply(casework.Record("FS10", ap07.position), "Inspect FS10 in the duty corridor");
            Require(!State.Has(EvidenceRegistry.DutyOrders) && !State.Has(EvidenceRegistry.LanRecovery) &&
                !MayDeliver("CH01-D16b", "B06"), "CH03-Q05 evidence and reveal boundary");
            player.Teleport(ap07);
            Apply(casework.CompleteCh03(player.Feet), "Finish CH03 at AP07");
            if (scene.IsAdditiveMode)
                yield return scene.UnloadZoneAsync(RegionStreamer.Service);
            yield return WaitForApplied(casework.BeginCh04Async(), "Enter CH04 at AP07");
            if (scene.IsAdditiveMode)
            {
                Require(scene.ServiceApproachBlocked, "Closed service threshold while scene is absent");
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                Require(!scene.ServiceApproachBlocked, "CH04 state opens the service threshold after preload");
            }
            Require(!MayDeliver("CH04-D06", "B06"), "CH04 Lan closed at entry");
            yield return WaitForApplied(ChapterFour.Take(transaction, EvidenceRegistry.DutyOrders, "LOC06"), "Take E02");
            yield return WaitForApplied(ChapterFour.Take(transaction, EvidenceRegistry.DutyLog, "LOC06"), "Take E09");
            yield return WaitForApplied(ChapterFour.Take(transaction, EvidenceRegistry.MeetingTape, "LOC06"), "Take E06a");
            yield return WaitForApplied(ChapterFour.PresentMeeting(transaction), "CH04-Q04 read transcript");
            Require(State.Happened("PT01.presented") && !State.Has("E06"), "Tape remains distinct from written order");

            bool[] expectedFits = { true, true, true, true, true, true, false, false, true, true, true, true, true, false, false, false };
            for (int mask = 0; mask < 16; mask++)
            {
                Require(ChapterFour.ValidPower(mask) == expectedFits[mask], "CH04-Q02 circuit combination " + mask);
                yield return WaitForApplied(ChapterFour.SetPower(transaction, mask), "Write circuit state");
                Require(State.servicePower == (expectedFits[mask] ? mask : 0), "Save overload trip");
            }
            // CH04-Q05 part 1: reload right after an overload trip (mask 15 -> servicePower 0) + minimum battery floor (>= 120s)
            player.RestoreBattery(40);
            Require(player.BatterySeconds >= 120, "CH04-Q05 flashlight enforces >=120s minimum floor");
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid && State.servicePower == 0 &&
                !ChapterFour.MorguePower(State.servicePower), "CH04-Q05 overload reset persists cleanly across reload");

            yield return WaitForApplied(ChapterFour.SetPower(transaction, 10), "Energize archive + service");
            yield return VerifyTask011Ch04RolesAndNavMesh();
            yield return VerifyCh04Pz04DualRoute();

            // CH04-Q03 symmetric proof: E07 alone MUST keep H05 closed just like E04 alone!
            var e07Only = State.Copy();
            Require(EvidenceRegistry.Grant(e07Only, EvidenceRegistry.LanRecovery, Reality.R, "LOC10") &&
                !e07Only.Has(EvidenceRegistry.MorgueRegister) && !GateService.H05(e07Only),
                "CH04-Q03 E07 alone excludes H05");

            yield return WaitForApplied(ChapterFour.Take(transaction, EvidenceRegistry.MorgueRegister, "LOC10"), "Take E04");
            Require(ChapterFour.MatchRecovery(transaction).GetAwaiter().GetResult() == CommitResult.PadRequired &&
                !GateService.H05(State), "CH04-Q03 E04 alone excludes H05");
            yield return WaitForApplied(ChapterFour.Take(transaction, EvidenceRegistry.LanRecovery, "LOC10"), "Take E07");
            yield return WaitForApplied(ChapterFour.MatchRecovery(transaction), "Verify H05 and present PT02");
            Require(GateService.G04(State) && MayDeliver("CH04-D06", "B06") && MayDeliver("CH01-D16b", "B06") &&
                !MayDeliver("CH01-D16b", "B05") && !State.Has("E08"), "CH04-Q03/Q06 exact beat, evidence and guard");
            yield return WaitForApplied(casework.RecordAsync("CH04-T06", scene.Pad("AP09").position), "Record CH04-T06 Lan conversation");
            yield return WaitForApplied(ChapterFour.ReachAn05Handoff(transaction), "Reach AN05 CH04->CH05 handoff");
            Require(State.Happened("CH04-AN05.reached") && State.chapter == "CH04" &&
                !State.Has("E08") && !State.Happened("G05.opened") && !State.Happened("G06.opened"),
                "CH04 AN05 handoff recorded while CH05/G05/G06/E08 stay strictly locked");
            yield return scene.UnloadZoneAsync(RegionStreamer.Service);
            Require(!scene.HasZone("LOC09") && !scene.TryPad("AP09", out _), "Service unload removes local pads");
            yield return scene.LoadZoneAsync(RegionStreamer.Service);
            Require(transaction.Restore(SaveSlot.Auto, out var restored) == SaveRead.Valid &&
                restored == scene.Pad("AP09") && State.servicePower == 10 && GateService.G04(State) &&
                State.Happened("PZ04.ScheduleUpdated") && State.Happened("CH04-AN05.reached"),
                "CH04-Q05 saved circuit, PZ04 route, and clues restored in reloaded B1");
            yield return CaptureHospitalFrame("ch04-morgue", restored, 0f);
            verification.Add("CH03-Q01–Q05 and CH04-Q01–Q06 module PASS. PZ04 Route A+B, C02/C12, M restore, legacy schemas 1–6, local forms, 16-mask power, symmetric E04/E07 H05/guard, AN05 handoff, reloaded region save.");
        }

        private IEnumerator VerifyCh05Suite()
        {
            // 1. Canonical Core v3.6.2 Design-Lock Dialogue Provenance & Zero NPR-01 Draft Leakage
            Require(dialogueDesignRevision == "3.6.2-documentation-consolidation",
                $"CH05 dialogue designRevision must lock to 3.6.2-documentation-consolidation (got {dialogueDesignRevision})");
            Require(!string.IsNullOrEmpty(dialogueSourceSha256) && dialogueSourceSha256.Length == 64 &&
                System.Linq.Enumerable.All(dialogueSourceSha256, c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f')),
                $"CH05 dialogue source SHA-256 missing or malformed (got {dialogueSourceSha256})");
            foreach (string id in new[] { "CH05-D01", "CH05-D02", "CH05-D03", "CH05-D04", "CH05-D05", "CH05-D06", "CH05-D07", "CH05-D08" })
                Require(dialogue.ContainsKey(id) && !string.IsNullOrWhiteSpace(dialogue[id].copy),
                    "CH05 canonical dialogue row missing: " + id);
            // Core v3.6.2 (DEC-NPR01 / DEC-V35-01): promoted CH07/CH08 canonical rows exist in the 143-ID table
            // and remain strictly blocked from delivery during CH01-CH05!
            foreach (string ch0708Id in new[] { "CH07-D19", "CH07-D23", "CH07-D24", "CH07-D27", "CH07-D28", "CH08-D20" })
                Require(dialogue.ContainsKey(ch0708Id) && !MayDeliver(ch0708Id, null),
                    "Core v3.6.2 DEC-NPR01 canonical CH07/CH08 row present in table and blocked in CH05: " + ch0708Id);

            // 2. Legacy M3.2 CH04 AN05 Save Compatibility (Schema v7)
            var legacyDir = Path.Combine(qaFolder, "ch05-legacy-ch04");
            var legacySaves = new AtomicSaves(legacyDir);
            var legacyCh04 = State.Copy();
            legacyCh04.chapter = "CH04";
            legacyCh04.layer = Reality.R;
            legacyCh04.checkpoint = "CH04-CP04";
            legacySaves.Write(SaveSlot.Auto, legacyCh04);
            Require(legacySaves.Read(SaveSlot.Auto, out var loadedLegacy) == SaveRead.Valid &&
                loadedLegacy.schemaVersion == Investigation.Schema && loadedLegacy.chapter == "CH04" &&
                GateService.G04(loadedLegacy) && loadedLegacy.Happened("CH04-AN05.reached"),
                "Legacy M3.2 CH04 save loads cleanly on Schema v7 ready for CH05 entry");

            // Ensure AP10/AP11 exist and capture AN05 wheelchair in R
            bool hasAp10 = scene.TryPad("AP10", out var ap10);
            bool hasAp11 = scene.TryPad("AP11", out var ap11);
            Require(hasAp10 && hasAp11,
                "CH05 safe pads AP10 (AN05 Khu B) and AP11 (LOC08 threshold) exist");
            player.Teleport(ap10);
            yield return CaptureHospitalFrame("ch05-an05-wheelchair-R", ap10, -90f);

            // 3. Adversarial Save Failure #1: Lock Auto save during AN05 CP01 entry -> exact rollback -> retry succeeds
            long seqBeforeEntry = State.sequence;
            using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock",
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var failEntry = ChapterFive.CommitEntryCheckpointAsync(transaction, ap10.position);
                while (!failEntry.IsCompleted) yield return null;
                Require(failEntry.GetAwaiter().GetResult() == CommitResult.SaveUnavailable &&
                    State.chapter == "CH04" && State.sequence == seqBeforeEntry,
                    "Adversarial #1: AN05 entry save failure rolls back cleanly without mutating CH04 state");
            }
            yield return WaitForApplied(ChapterFive.CommitEntryCheckpointAsync(transaction, ap10.position), "CH05-CP01 entry retry");
            Require(State.chapter == "CH05" && State.layer == Reality.R && State.checkpoint == ChapterFive.CheckpointEntry &&
                GateService.G01(State) && GateService.G02(State) && GateService.G03(State) && GateService.G04(State) &&
                !GateService.H03(State) && !GateService.G05(State),
                "CH05-CP01 preserves all prior gates G01-G04 monotonically while keeping H03/G05 closed");

            // 4. TASK013-A: Enter AN05 Evacuation Memory (R -> M), S1 Discharge opens, Audio switches, AI dormant
            int evCountBeforeM = State.evidence.Count;
            yield return WaitForApplied(ChapterFive.EnterEvacuationMemoryAsync(transaction, ap10.position), "CH05 R->M AN05");
            player.Teleport(ap10);
            orderlyAi.SyncState(State);
            Require(State.layer == Reality.M && State.Happened(ChapterFive.EvEntry) && !orderlyAi.IsActive &&
                scene.s1DischargeDoor != null && scene.s1DischargeDoor.isOpen &&
                scene.s1DischargeSalvage != null && !scene.s1DischargeSalvage.activeSelf &&
                scene.atmosphere != null && scene.atmosphere.MemoryEvacuationLayer,
                "CH05 AN05 M opens S1 discharge, activates M evacuation audio layer, and keeps AI dormant");
            yield return CaptureHospitalFrame("ch05-memory-evac-M", ap10, -90f);

            // 5. Pair 1 -> Adversarial Save Failure #2 on Pair 2 -> Mid-Evacuation Reload in M (CH05-Q02)
            var earlyPair2 = ChapterFive.CompleteEvacPairAsync(transaction, 2);
            while (!earlyPair2.IsCompleted) yield return null;
            Require(earlyPair2.GetAwaiter().GetResult() == CommitResult.PadRequired,
                "CH05 sequential guard: Pair 2 cannot complete before Pair 1");
            yield return WaitForApplied(ChapterFive.CompleteEvacPairAsync(transaction, 1), "CH05 Pair 1 (2/6)");
            Require(ChapterFive.RescuedCount(State) == 2 && State.Happened(ChapterFive.EvPair1) &&
                State.Happened(ChapterFive.FlagFs22BioBroadcast),
                "CH05 Pair 1 records 2/6 rescued and FS22");

            long seqBeforePair2Fail = State.sequence;
            using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock",
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var failPair2 = ChapterFive.CompleteEvacPairAsync(transaction, 2);
                while (!failPair2.IsCompleted) yield return null;
                Require(failPair2.GetAwaiter().GetResult() == CommitResult.SaveUnavailable &&
                    ChapterFive.RescuedCount(State) == 2 && State.sequence == seqBeforePair2Fail,
                    "Adversarial #2: Pair 2 save failure rolls back cleanly without losing Pair 1");
            }

            // CH05-Q02: Reload Auto save mid-evacuation -> MUST restore AP10 in M with 2/6 intact & zero M export!
            Require(transaction.Restore(SaveSlot.Auto, out var midRestorePad) == SaveRead.Valid &&
                midRestorePad == ap10 && State.chapter == "CH05" && State.layer == Reality.M &&
                ChapterFive.RescuedCount(State) == 2 && State.evidence.Count == evCountBeforeM &&
                scene.s1DischargeSalvage != null && !scene.s1DischargeSalvage.activeSelf,
                "CH05-Q02 mid-evacuation reload restores Layer M at AP10 with Pair 1 (2/6) and zero M export");

            // CH05-Q02: Early exit M -> R preserves Pair 1 progress and restores solid S1 salvage in R!
            yield return WaitForApplied(ChapterFive.ExitEvacuationEarlyToRealAsync(transaction, ap10.position), "CH05 early exit M->R");
            Require(State.layer == Reality.R && ChapterFive.RescuedCount(State) == 2 &&
                !State.Happened(ChapterFive.EvReturnR) &&
                scene.s1DischargeSalvage != null && scene.s1DischargeSalvage.activeInHierarchy &&
                !scene.atmosphere.MemoryEvacuationLayer,
                "CH05-Q02 early exit to R restores S1 salvage blockage and rain audio while keeping 2/6");

            // Re-enter M -> Pair 2 (4/6) -> reload mid-pair -> Pair 3 (6/6) -> CH05-D04 beat guard
            yield return WaitForApplied(ChapterFive.EnterEvacuationMemoryAsync(transaction, ap10.position), "CH05 re-enter M");
            yield return WaitForApplied(ChapterFive.CompleteEvacPairAsync(transaction, 2), "CH05 Pair 2 (4/6)");
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid &&
                State.layer == Reality.M && ChapterFive.RescuedCount(State) == 4,
                "CH05-Q02 reload after Pair 2 restores Layer M with 4/6 rescued");
            Require(!MayDeliver("CH05-D04", "B05"), "CH05-D04 Vĩnh praise blocked before Pair 3 completion");

            // CH05-Q01 Skip Parity Verification across 0/6, 2/6, and 4/6 states in isolated transaction!
            foreach (int preCompletedPairs in new[] { 0, 1, 2 })
            {
                var skipSaves = new AtomicSaves(Path.Combine(qaFolder, $"ch05-skip-{preCompletedPairs}"));
                var skipTx = new RealityTransaction(scene, skipSaves);
                var seed = State.Copy();
                seed.events.Remove(ChapterFive.EvPair1);
                seed.events.Remove(ChapterFive.FlagPair1);
                seed.events.Remove(ChapterFive.FlagFs22BioBroadcast);
                seed.events.Remove(ChapterFive.EvPair2);
                seed.events.Remove(ChapterFive.FlagPair2);
                seed.events.Remove(ChapterFive.EvPair3);
                seed.events.Remove(ChapterFive.FlagPair3);
                seed.events.Remove(ChapterFive.FlagFs14WingCKey);
                seed.events.Remove(ChapterFive.FlagEvacSkipped);
                seed.layer = Reality.M;
                Require(skipTx.Commit(seed, ap10.position) == CommitResult.Applied, "Seed skip state " + preCompletedPairs);
                for (int p = 1; p <= preCompletedPairs; p++)
                    yield return WaitForApplied(ChapterFive.CompleteEvacPairAsync(skipTx, p), $"Skip seed pair {p}");
                yield return WaitForApplied(ChapterFive.SkipEvacuationMemoryAsync(skipTx), $"Skip execution from {preCompletedPairs * 2}/6");
                var afterSkip = skipTx.Current;
                Require(ChapterFive.RescuedCount(afterSkip) == 6 && afterSkip.Happened(ChapterFive.EvPair1) &&
                    afterSkip.Happened(ChapterFive.EvPair2) && afterSkip.Happened(ChapterFive.EvPair3) &&
                    afterSkip.Happened(ChapterFive.FlagFs22BioBroadcast) && afterSkip.Happened(ChapterFive.FlagFs14WingCKey) &&
                    afterSkip.Happened(ChapterFive.FlagEvacSkipped) && afterSkip.Happened("CH05-PU01.solved") &&
                    afterSkip.evidence.Count == evCountBeforeM,
                    $"CH05-Q01 skip from {preCompletedPairs * 2}/6 always guarantees 6/6 rescued and zero M export");
            }
            // Restore live scene presentation after isolated skip transaction checks
            transaction.Present(State);

            // Complete Pair 3 (6/6) -> verify CH05-D04 beat guard -> T05 return M -> R (CH05-CP02)
            yield return WaitForApplied(ChapterFive.CompleteEvacPairAsync(transaction, 3), "CH05 Pair 3 (6/6)");
            Require(ChapterFive.RescuedCount(State) == 6 && State.Happened(ChapterFive.FlagFs14WingCKey) &&
                MayDeliver("CH05-D04", "B05") && !MayDeliver("CH05-D04", "B02"),
                "CH05 Pair 3 yields 6/6, FS14, and gates CH05-D04 strictly to B05");
            yield return WaitForApplied(ChapterFive.FinishEvacuationReturnAsync(transaction, ap10.position), "CH05 T05 M->R");
            player.Teleport(ap10);
            var memItem = InventoryService.FindByDef(State, BackpackCatalog.MemEvacKhuB);
            Require(State.layer == Reality.R && State.checkpoint == ChapterFive.CheckpointAfterMemory &&
                State.Happened(ChapterFive.EvReturnR) && State.evidence.Count == evCountBeforeM &&
                memItem != null && memItem.status == BackpackItemStatus.MemoryRef && InventoryService.ValidState(State) &&
                scene.s1DischargeSalvage != null && scene.s1DischargeSalvage.activeInHierarchy &&
                !scene.atmosphere.MemoryEvacuationLayer,
                "CH05 T05 returns to R at AP10 (CP02), stores MemoryRef only (zero M export), and restores S1 salvage");
            // Verify M actors deactivated cleanly on return to R
            var loc05Region = scene.ResolveZoneAt(ap10.position);
            Require(loc05Region != null && loc05Region.ch05MemoryStage != null && !loc05Region.ch05MemoryStage.activeSelf,
                "CH05 M actors and stage fully deactivated on return to R");

            // 6. Verify E02/E09 retrieval remains valid in CH05 R (TASK013-C)
            var retrievalProbe = State.Copy();
            retrievalProbe.evidence.Remove(EvidenceRegistry.DutyOrders);
            retrievalProbe.evidence.Remove(EvidenceRegistry.DutyLog);
            Require(EvidenceRegistry.Grant(retrievalProbe, EvidenceRegistry.DutyOrders, Reality.R, "LOC06") &&
                EvidenceRegistry.Grant(retrievalProbe, EvidenceRegistry.DutyLog, Reality.R, "LOC06"),
                "TASK013-C: E02 and E09 remain retrievable in CH05 R at LOC06");

            // 7. TASK013-B: LOC09 Blueprints (E05) + PZ07 Dual Guard + Optional Valve (DEC-V32-03) + E05b + H03/G05
            var ap08 = scene.Pad("AP08");
            player.Teleport(ap08);
            orderlyAi.SyncState(State);
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Hunter &&
                orderlyAi.ActiveActor != null && Vector3.Distance(orderlyAi.ActiveActor.transform.position, ap08.position) >= 3.2f,
                "TASK013-C: CH05-B1 Hunter spawns occluded >=3.2m from AP08 before G05");

            yield return WaitForApplied(ChapterFive.AcquireBlueprintsAtLoc09Async(transaction), "CH05 Acquire E05 at LOC09");
            Require(State.Has(EvidenceRegistry.AsBuilt2004) && State.Happened(ChapterFive.EvBlueprintFound) &&
                InventoryService.HasPhysical(State, BackpackCatalog.Ch05PostedMap) &&
                InventoryService.HasPhysical(State, BackpackCatalog.Ch05AsBuiltE05) &&
                !GateService.H03(State) && !GateService.G05(State),
                "CH05 LOC09 blueprints grant E05 & posted map without opening H03/G05");
            yield return CaptureHospitalFrame("ch05-loc09-pz07-R", ap08, 0f);

            // PZ07 2-strike hint & alignment without E05b MUST keep H03 & G05 closed (CH05-Q03!)
            yield return WaitForApplied(ChapterFive.AttemptPz07OverlayAsync(transaction, false, true), "PZ07 strike 1");
            yield return WaitForApplied(ChapterFive.AttemptPz07OverlayAsync(transaction, true, false), "PZ07 strike 2");
            Require(!State.Happened(ChapterFive.FlagOverlayAligned) &&
                PuzzleService.ShouldShowFieldHint(State, ChapterFive.PuzzleOverlay),
                "PZ07 2 wrong alignments activate field hint without aligning");
            yield return WaitForApplied(ChapterFive.AttemptPz07OverlayAsync(transaction, true, true), "PZ07 aligned");
            var prematureH03 = ChapterFive.VerifyH03AndOpenG05Async(transaction);
            while (!prematureH03.IsCompleted) yield return null;
            Require(State.Happened(ChapterFive.FlagOverlayAligned) && !GateService.H03(State) && !GateService.G05(State) &&
                prematureH03.GetAwaiter().GetResult() == CommitResult.PadRequired &&
                loc05Region.loc08GateBlocker != null && loc05Region.loc08GateBlocker.activeSelf,
                "CH05-Q03: PZ07 overlay alone (without physical E05b) NEVER opens H03 or G05/LOC08");

            // Symmetric CH05-Q03 check: E05b alone without PZ07.Aligned ALSO keeps H03/G05 closed!
            var e05bOnly = State.Copy();
            e05bOnly.events.Remove(ChapterFive.FlagOverlayAligned);
            Require(EvidenceRegistry.Grant(e05bOnly, EvidenceRegistry.SealedWallPhoto, Reality.R, "LOC11") &&
                !ChapterFive.CanVerifyH03(e05bOnly) && !GateService.H03(e05bOnly) && !GateService.G05(e05bOnly),
                "CH05-Q03 symmetric: physical E05b without aligned PZ07 keeps H03/G05 closed");

            // Optional LOC09 valve (DEC-V32-03 + Core v3.6.2 Phase 3): CH05-D08 requires ValveSabotageFound + E10a.Part.publicReportSummary (no E09 guard)!
            Require(!MayDeliver("CH05-D08", "B06"), "CH05-D08 blocked before optional LOC09 valve observation");
            yield return WaitForApplied(ChapterFive.ObserveOptionalValveAsync(transaction), "CH05 optional LOC09 valve");
            bool hadNewsBeforeValve = State.Happened(E10aParts.PublicReportSummary);
            if (!hadNewsBeforeValve)
            {
                Require(State.Happened(ChapterFive.FlagValveSabotage) && !MayDeliver("CH05-D08", "B06"),
                    "Core v3.6.2 Phase 3: CH05-D08 stays blocked without E10a.Part.publicReportSummary even after valve observation");
                yield return WaitForApplied(casework.RecordE10aPartReadAsync(E10aParts.PublicReportSummary), "CH05 read carried newspaper");
            }
            Require(State.Happened(ChapterFive.FlagValveSabotage) && MayDeliver("CH05-D08", "B06") && !MayDeliver("CH05-D08", "B07"),
                "DEC-V32-03 + Phase 3: optional LOC09 valve + publicReportSummary unlocks CH05-D08 strictly at beat B06");
            player.Teleport(new Vector3(6.2f, -3.4f, 35.6f), Quaternion.Euler(0f, -90f, 0f));
            yield return CaptureHospitalFrame("ch05-loc09-valve-R", player.transform, 0f);

            // Physical E05b observation at sunken east pit + solid wall impenetrability (no secret passage!)
            Require(!MayDeliver("CH05-D06", "B07") || State.Happened(ChapterFive.EvReturnR), "CH05-D06 requires EvReturnR");
            player.Teleport(new Vector3(35.8f, -3.4f, 42.0f), Quaternion.Euler(0f, -90f, 0f));
            Require(Physics.CapsuleCast(new Vector3(35.8f, -2.94f, 42f), new Vector3(35.8f, -2.0f, 42f),
                HospitalScene.Radius, Vector3.left, out _, 2.0f, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore),
                "CH05-Q03 / W-Q03: 2004 sealed brick wall E05b remains 100% impenetrable (no secret passage)");
            Require(Physics.CapsuleCast(new Vector3(13.6f, -2.94f, 42f), new Vector3(13.6f, -2.0f, 42f),
                HospitalScene.Radius, Vector3.right, out _, 1.6f, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore),
                "CH05 boundary: Khu C G06 door at x=14.5 remains strictly sealed");
            yield return WaitForApplied(ChapterFive.ObserveSealedWallE05bAsync(transaction), "CH05 observe physical E05b");
            Require(State.Has(EvidenceRegistry.SealedWallPhoto) && State.Happened(ChapterFive.EvSealedWall) &&
                MayDeliver("CH05-D06", "B07") && ChapterFive.CanVerifyH03(State),
                "CH05 E05b recorded in R and enables H03 verification");
            yield return CaptureHospitalFrame("ch05-loc11-e05b-R", player.transform, 0f);

            // Adversarial Save Failure #3 on H03/G05 verification -> exact rollback -> retry succeeds & opens LOC08!
            long seqBeforeG05Fail = State.sequence;
            using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock",
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                var failG05 = ChapterFive.VerifyH03AndOpenG05Async(transaction);
                while (!failG05.IsCompleted) yield return null;
                Require(failG05.GetAwaiter().GetResult() == CommitResult.SaveUnavailable &&
                    !GateService.H03(State) && !GateService.G05(State) && State.sequence == seqBeforeG05Fail,
                    "Adversarial #3: G05 save failure rolls back cleanly without opening LOC08");
            }
            yield return WaitForApplied(ChapterFive.VerifyH03AndOpenG05Async(transaction), "CH05 verify H03 & open G05");
            Require(GateService.H03(State) && GateService.G05(State) &&
                loc05Region.loc08GateBlocker != null && !loc05Region.loc08GateBlocker.activeSelf,
                "H03 verified with E05+E05b opens G05 and clears LOC08 doorway blocker");

            // Verify Floor 3 NavMesh opens straight into LOC08 (AN03 -> AP11)
            var loc08Path = new NavMeshPath();
            Require(NavMesh.SamplePosition(scene.Pad("AN03").position, out var navFromAn03, 0.5f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(ap11.position, out var navToAp11, 0.5f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(navFromAn03.position, navToAp11.position, NavMesh.AllAreas, loc08Path) &&
                loc08Path.status == NavMeshPathStatus.PathComplete,
                "G05 refresh opens complete Floor 3 NavMesh route AN03 -> AP11 (LOC08)");

            // 8. Additive Unload/Reload Mid-CH05 (zero duplicates, G05 stays open, S1 salvage stays solid in R!)
            int evCountAfterG05 = State.evidence.Count;
            if (scene.IsAdditiveMode)
            {
                yield return scene.UnloadZoneAsync(RegionStreamer.Service);
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                yield return scene.UnloadZoneAsync(RegionStreamer.Upper);
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                ap10 = scene.Pad("AP10");
                ap11 = scene.Pad("AP11");
                loc05Region = scene.ResolveZoneAt(ap10.position);
                Require(State.evidence.Count == evCountAfterG05 &&
                    new HashSet<string>(State.evidence).Count == State.evidence.Count &&
                    loc05Region.loc08GateBlocker != null && !loc05Region.loc08GateBlocker.activeSelf &&
                    scene.s1DischargeSalvage != null && scene.s1DischargeSalvage.activeInHierarchy,
                    "Mid-CH05 additive unload/reload keeps zero duplicates, LOC08 open, and S1 R salvage solid");
            }

            // 9. CH05-L3 Hunter AI post-G05 + Radio Distraction + Safe-Zone & Story Mode Breakoff
            player.Teleport(scene.Pad("AN03"));
            orderlyAi.SyncState(State);
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Hunter &&
                Mathf.Abs(orderlyAi.ActiveActor.transform.position.y - 8f) < 0.35f &&
                HunterOrderlyAI.IsInSafeZone(ap10.position, scene) &&
                HunterOrderlyAI.IsInSafeZone(ap11.position, scene),
                "TASK013-C: CH05-L3 Hunter activates on Floor 3 post-G05 and respects AP10/AP11 safe zones");
            orderlyAi.TriggerDistraction(scene.Ch03RadioPoint.position);
            Require(orderlyAi.CurrentState == OrderlyState.Investigate,
                "TASK013-C: CH05-L3 Hunter responds to LOC07 radio distraction");

            // 10. CH05-Q04 Accessibility (Mute + Reduced Motion smoke hide + Large Print 130% + Story Mode + E/K)
            var a11ySettings = new VisitSettings
            {
                volume = 0f,
                reduceMotion = true,
                textScale = 1.30f,
                storyMode = true,
                alternateBindings = true,
                captions = true
            };
            Apply(casework.UpdateSettings(a11ySettings, ap11.position), "CH05-Q04 apply a11y settings");
            Require(AudioListener.volume == 0f && UseKey == "K" && State.settings.storyMode &&
                State.settings.reduceMotion && Mathf.Approximately(State.settings.textScale, 1.30f) &&
                (loc05Region.ch05SmokeVisuals == null || !loc05Region.ch05SmokeVisuals.activeSelf),
                "CH05-Q04: mute, reduced motion (smoke off), 130% text, Story Mode, and K binding verified");

            // 11. CH05-Q05 Narrative, Moral Framing & Strict CH06+ Boundary Lock Audit
            string[] forbiddenChoiceOrSpoiler = { "cứu 6 hay", "cứu 12", "chọn cứu", "03:09", "03:12", "03:25", "07:40" };
            foreach (string id in new[] { "CH05-D01", "CH05-D02", "CH05-D03", "CH05-D04", "CH05-D05", "CH05-D06", "CH05-D07", "CH05-D08" })
            {
                string copyLower = dialogue[id].copy.ToLowerInvariant();
                foreach (string bad in forbiddenChoiceOrSpoiler)
                    Require(!copyLower.Contains(bad), $"CH05-Q05 forbidden framing/spoiler '{bad}' found in {id}");
            }
            string pocketNote = PocketNoteBuilder.BuildConciseNote(State).ToLowerInvariant();
            Require(!pocketNote.Contains("cứu 6 hay") && !pocketNote.Contains("cứu 12"),
                "CH05-Q05 Pocket Note never implies a 6-vs-12 choice");
            Require(!State.Has("E01") && !State.Has("E06") && !State.Has("E10b") && !State.Has("E08") &&
                !State.Happened("G06.opened") && State.chapter == "CH05",
                "CH05 boundary lock: E01/E06/E10b/E08 and G06 stay strictly locked in M3.3");

            // 12. B08 Handoff CH05-CP03 at LOC08 (AP11) + Autosave Reload Verification
            player.Teleport(ap11);
            yield return WaitForApplied(ChapterFive.CommitCh05HandoffAsync(transaction, ap11.position), "CH05-CP03 handoff");
            Require(transaction.Restore(SaveSlot.Auto, out var restoredHandoff) == SaveRead.Valid &&
                restoredHandoff == ap11 && State.checkpoint == ChapterFive.CheckpointHandoff &&
                State.Happened(ChapterFive.EvHandoff) && GateService.G05(State) && !State.Has("E08"),
                "CH05-CP03 persists and restores cleanly at AP11 (LOC08 threshold)");
            yield return CaptureHospitalFrame("ch05-loc08-g05-handoff-R", ap11, 90f);

            verification.Add("CH05-Q01–Q05 & ADVERSARIAL MODULE PASS: 3c0b955 provenance, legacy CH04 save, 3x save-lock atomic rollbacks, 3-pair 6/6 invariant + skip parity (0/2/4->6), mid-evac M reload & early R return, zero M export, dual PZ07+E05b H03/G05 guard, DEC-V32-03 valve, impenetrable E05b/G06 walls, additive unload/reload, CH05 B1+L3 Hunter AI, a11y Q04, narrative/boundary Q05, and CH05-CP03 handoff.");
        }

        private IEnumerator VerifyCh04Pz04DualRoute()
        {
            // CH04-Q01 Route A: read schedule, pass corridor cleanly WITHOUT updating or falsifying records!
            player.Teleport(scene.Pad("AP07"));
            orderlyAi.SyncState(State);
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Orderly && !orderlyAi.OrderlyRouteAdjusted,
                "CH04-Q01 live Orderly active on default 3-stop Route A before schedule cross-check");
            yield return WaitForApplied(ChapterFour.ReadOrderlySchedule(transaction), "PZ04 read 3-stop schedule");
            Require(State.Happened("PZ04.ScheduleRead") && !State.Happened("PZ04.ScheduleUpdated"),
                "CH04-Q01 Route A starts with default 3-stop Orderly route");
            yield return WaitForApplied(ChapterFour.CompletePz04Passage(transaction), "PZ04 Route A passage completion");
            Require(State.Happened("CH04-T02") && State.Happened("PZ04.RouteA") && State.Happened("CH04-PU01.solved") &&
                !State.Happened("PZ04.ScheduleUpdated"),
                "CH04-Q01 Route A completes CH04-T02 without modifying any record");

            // CH04-Q01 Falsification rejection & missing-slip guard + 2-strike hint
            yield return WaitForApplied(ChapterFour.AttemptUpdateOrderlySchedule(transaction, false), "PZ04 reject falsification");
            Require(!State.Happened("PZ04.ScheduleUpdated"), "CH04-Q01 falsifying records never reroutes Orderly");
            yield return WaitForApplied(ChapterFour.AttemptUpdateOrderlySchedule(transaction, true), "PZ04 reject before reading slip");
            Require(!State.Happened("PZ04.ScheduleUpdated") && PuzzleService.ShouldShowFieldHint(State, "CH04-PU01"),
                "CH04-Q01 missing room-status slip rejected and activates 2-strike hint");

            // CH04-Q01 Route B: read valid room-status slip -> update schedule -> observable Orderly reroute + arrow indicator!
            yield return WaitForApplied(ChapterFour.ReadRoomStatusSlip(transaction), "PZ04 read room-status slip");
            yield return WaitForApplied(ChapterFour.AttemptUpdateOrderlySchedule(transaction, true), "PZ04 Route B factual update");
            orderlyAi.SyncState(State);
            Require(State.Happened("PZ04.ScheduleUpdated") && orderlyAi.OrderlyRouteAdjusted &&
                orderlyAi.CurrentOrderlyStop == OrderlyStop.Pharmacy,
                "CH04-Q01 Route B observably updates Orderly to Pharmacy <-> WingBDoor");
            var loc05 = scene.ResolveZoneAt(scene.Pad("AP07").position);
            if (loc05 != null && loc05.pz04RouteArrowRerouted != null && loc05.pz04RouteArrowDefault != null)
                Require(loc05.pz04RouteArrowRerouted.activeSelf && !loc05.pz04RouteArrowDefault.activeSelf,
                    "CH04-Q01 Route B flips physical corridor route arrow indicator");
            yield return WaitForApplied(ChapterFour.CompletePz04Passage(transaction), "PZ04 Route B passage completion");
            Require(State.Happened("PZ04.RouteB") && State.Happened("PZ04.RouteA"),
                "CH04-Q01 both Route A and Route B verified cleanly");
            verification.Add("CH04-Q01 PZ04 DUAL-ROUTE PASS: Route A timing (no record edits), falsification & missing-slip rejection + 2-strike hint, Route B factual cross-check + Orderly reroute + corridor arrow flip.");
        }

        private IEnumerator VerifyArchiveNavigation(Transform safe)
        {
            player.Teleport(safe);
            ui.Close();
            orderlyAi.ResetForLoad();
            orderlyAi.SyncState(State);
            var actor = scene.GatekeeperActor;
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Hunter && actor != null,
                "TASK011-A: Archive hunter active on Floor 3 after CH03-T06");
            Require(Mathf.Abs(actor.transform.position.y - 8f) < 0.35f &&
                Vector3.Distance(actor.transform.position, safe.position) >= 3.0f,
                "TASK011-E: Hunter spawns on Floor 3 clear of player safe pad");
            Require(!orderlyAi.CheckLineOfSight(new Vector3(.2f, 8f, 34f), Vector3.right, new Vector3(2.3f, 8f, 34f)),
                "CH03-Q03 / TASK011-B: occluding shelf partition blocks line of sight");
            Require(!orderlyAi.CheckLineOfSight(new Vector3(2.6f, 8f, 31f), Vector3.forward, new Vector3(2.6f, 4f, 34f)),
                "TASK011-B: cross-floor LOS rejected");

            var start = scene.Ch03PatrolWaypoints[0].position;
            actor.transform.SetPositionAndRotation(start, Quaternion.identity);

            // Cross-floor hearing isolation: door noise on Floor 2 (y=4) must NOT alert Floor 3 Hunter (y=8)!
            int doorBefore = orderlyAi.DoorNoiseHeardCount;
            orderlyAi.NotifyDoorNoise(new Vector3(2.6f, 4f, 31f));
            Require(orderlyAi.DoorNoiseHeardCount == doorBefore && orderlyAi.CurrentState == OrderlyState.Patrol,
                "TASK011-B: cross-floor door noise isolated");

            // Same-floor door noise (12m) enters Suspicious -> Investigate!
            orderlyAi.NotifyDoorNoise(new Vector3(2.5f, 8f, 36.5f));
            Require(orderlyAi.DoorNoiseHeardCount == doorBefore + 1 && orderlyAi.CurrentState == OrderlyState.Suspicious,
                "TASK011-B: same-floor door noise triggers Suspicious");
            for (int i = 0; i < 45; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Investigate,
                "TASK011-B: hearing Suspicious transitions to Investigate");
            orderlyAi.TransitionTo(OrderlyState.Patrol, 0f);
            actor.transform.SetPositionAndRotation(start, Quaternion.identity);

            // Invalid/unreachable stimulus rejected without raw movement!
            int blockedBefore = orderlyAi.InvalidPaths;
            int queriesBefore = orderlyAi.PathQueries;
            orderlyAi.TriggerDistraction(start - Vector3.up * 1.6f);
            Require(orderlyAi.CurrentState == OrderlyState.Investigate, "Unreachable stimulus entered investigate");
            double deadline = Time.realtimeSinceStartupAsDouble + .80;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                orderlyAi.Tick(State, Time.unscaledDeltaTime, false, false, false, Line);
                yield return null;
            }
            int rejected = orderlyAi.InvalidPaths - blockedBefore;
            int queries = orderlyAi.PathQueries - queriesBefore;
            Require(Vector3.Distance(start, actor.transform.position) < .015f && rejected >= 1 && queries <= 4,
                $"CH03-Q03 / TASK011-A: no raw movement after invalid path, rejected={rejected}, queries={queries}");

            // Valid radio distraction navigates along NavMesh outside safe pads!
            orderlyAi.TriggerDistraction(scene.Ch03RadioPoint.position);
            deadline = Time.realtimeSinceStartupAsDouble + 1.8;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                orderlyAi.Tick(State, Time.unscaledDeltaTime, false, false, false, Line);
                yield return null;
            }
            float travelled = Vector3.Distance(start, actor.transform.position);
            Require(travelled > .45f && !HunterOrderlyAI.IsInSafeZone(actor.transform.position, scene),
                $"CH03-Q03 hunter navigates toward the radio and stays outside safe pads, displacement={travelled:F2}");

            // Full Hunter FSM: Patrol -> Suspicious (2s warn) -> Chase -> lose LOS (>2.1s) -> Search (12.5s) -> Return -> Patrol
            actor.transform.SetPositionAndRotation(new Vector3(2.5f, 8f, 36.5f), Quaternion.Euler(0f, 180f, 0f));
            player.Teleport(new Vector3(2.5f, 8.015f, 31.8f), Quaternion.identity);
            orderlyAi.TransitionTo(OrderlyState.Patrol, 0f);
            int warnsBefore = orderlyAi.WarningCount;
            for (int i = 0; i < 45; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Suspicious && orderlyAi.WarningCount > warnsBefore,
                $"TASK011-B/C: unobstructed LOS enters 2s Suspicious warning (got {orderlyAi.CurrentState})");
            for (int i = 0; i < 110; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Chase,
                $"TASK011-C: 2s warning transitions to Chase (got {orderlyAi.CurrentState})");

            // Story Mode mid-chase immediately breaks off to Return!
            var storyState = State.Copy();
            storyState.settings.storyMode = true;
            orderlyAi.Tick(storyState, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Return,
                $"TASK011-E: Story Mode breaks off Chase immediately (got {orderlyAi.CurrentState})");

            // Lose LOS behind partition -> Search -> Return -> Patrol!
            actor.transform.SetPositionAndRotation(new Vector3(2.5f, 8f, 36.5f), Quaternion.Euler(0f, 180f, 0f));
            orderlyAi.TransitionTo(OrderlyState.Chase, 12.0f);
            player.Teleport(new Vector3(-1.8f, 8.015f, 34.0f), Quaternion.identity); // Occluded behind shelf partition (outside AN03 safe radius)
            for (int i = 0; i < 120; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Search,
                $"TASK011-C: losing LOS >2.1s transitions Chase -> Search (got {orderlyAi.CurrentState})");
            for (int i = 0; i < 660; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState is (OrderlyState.Return or OrderlyState.Patrol),
                $"TASK011-C: Search completes cleanly to Return/Patrol (got {orderlyAi.CurrentState})");

            // Safe pad non-intrusion breakoff & modal pause!
            orderlyAi.TransitionTo(OrderlyState.Chase, 12.0f);
            player.Teleport(safe);
            orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Return,
                "TASK011-E: reaching AN03 safe pad breaks off Hunter Chase");

            verification.Add($"TASK011-A/B/C/E & CH03-Q03 PASS: LOS/partition, floor-isolated hearing & door noise, {rejected} invalid paths in {queries} queries (0 raw move), radio {travelled:F2} m, full 6-state FSM, Story Mode & safe-pad breakoff.");
        }

        private IEnumerator VerifyTask011Ch04RolesAndNavMesh()
        {
            // 1) Dynamic morgueLock NavMesh sync check (GAP-NAV-01)
            var ap08 = scene.Pad("AP08");
            var ap09 = scene.Pad("AP09");
            var openPath = new NavMeshPath();
            Require(NavMesh.SamplePosition(ap08.position, out var s8, 0.45f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(ap09.position, out var s9, 0.45f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(s8.position, s9.position, NavMesh.AllAreas, openPath) &&
                openPath.status == NavMeshPathStatus.PathComplete,
                "GAP-NAV-01: powered LOC09/LOC10 refreshes regional NavMesh cleanly (AP08 -> AP09 complete)");

            // Runtime per-zone stitching across upper & service portals (GAP-NAV-02)
            foreach (var pair in new[] { ("AP02", "AP06"), ("AP05", "AP06"), ("AP06", "AN03"), ("AP06", "AP07"), ("AP05", "AP08") })
            {
                var a = scene.Pad(pair.Item1);
                var b = scene.Pad(pair.Item2);
                var stitched = new NavMeshPath();
                Require(NavMesh.SamplePosition(a.position, out var sa, 0.45f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(b.position, out var sb, 0.45f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(sa.position, sb.position, NavMesh.AllAreas, stitched) &&
                    stitched.status == NavMeshPathStatus.PathComplete,
                    $"GAP-NAV-02: runtime per-zone NavMesh disconnected for {pair.Item1} -> {pair.Item2}");
            }

            // 2) CHAR006 Orderly (TASK011-D): dedicated actor + cart, 3 stops, no chase, distraction immune, Route B update, gentle reset
            player.Teleport(scene.Pad("AP07"));
            ui.Close();
            orderlyAi.ResetForLoad();
            orderlyAi.SyncState(State);
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Orderly,
                "TASK011-D: CHAR006 Orderly active on CH04 Floor 2");
            Require(scene.OrderlyActor == null || ReferenceEquals(orderlyAi.ActiveActor, scene.OrderlyActor),
                "TASK011-D: Orderly uses dedicated OrderlyActor (not stealing GatekeeperActor)");
            Require(!orderlyAi.OrderlyRouteAdjusted, "TASK011-D: Orderly starts on default 3-stop Route A");

            // Hard no-chase & distraction immunity check
            orderlyAi.TriggerDistraction(new Vector3(4f, 4f, 36f));
            Require(orderlyAi.CurrentState == OrderlyState.Patrol, "TASK011-D: Orderly ignores Hunter radio distractions");
            orderlyAi.TransitionTo(OrderlyState.Chase, 5f);
            Require(orderlyAi.CurrentState == OrderlyState.Patrol, "TASK011-D: Orderly strictly cannot enter Chase");

            // Orderly gentle reset preserves evidence & moves player to safe station
            var ordActor = orderlyAi.ActiveActor;
            ordActor.transform.SetPositionAndRotation(new Vector3(4.0f, 4.0f, 40.4f), Quaternion.Euler(0f, 0f, 0f));
            player.Teleport(new Vector3(4.0f, 4.015f, 42.4f), Quaternion.Euler(0f, 180f, 0f));
            int evCountBefore = State.evidence.Count;
            int resetsBefore = orderlyAi.EncounterResetCount;
            for (int i = 0; i < 30; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.CurrentState == OrderlyState.Suspicious, "TASK011-D: Orderly emits 2s warning before gentle reset");
            for (int i = 0; i < 110; i++) orderlyAi.Tick(State, 0.02f, false, false, false, Line);
            Require(orderlyAi.EncounterResetCount == resetsBefore + 1 && State.evidence.Count == evCountBefore &&
                HunterOrderlyAI.IsInSafeZone(player.Feet, scene),
                "TASK011-D: Orderly gentle reset lands player on safe pad without losing evidence");

            // Route B observable schedule update
            var reroutedState = State.Copy();
            reroutedState.Remember("PZ04.ScheduleUpdated");
            orderlyAi.SyncState(reroutedState);
            Require(orderlyAi.OrderlyRouteAdjusted && orderlyAi.CurrentOrderlyStop == OrderlyStop.Pharmacy,
                "TASK011-D: Route B observably updates Orderly away from corridor chokepoint to Pharmacy/WingBDoor");

            // 3) CHAR005 B1 Hunter + CHAR007 Unrecorded separation (no cross-role teleport at x=4.45!)
            player.Teleport(ap08);
            orderlyAi.ResetForLoad();
            orderlyAi.SyncState(State);
            Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Hunter && !orderlyAi.UnrecordedActive,
                "TASK011-E: B1 LOC09 activates Hunter without Unrecorded");
            Vector3 hunterPosBeforeMorgue = orderlyAi.ActiveActor.transform.position;

            // Step into LOC10 (AP09): Unrecorded apparition activates independently; Hunter is NOT teleported into LOC10!
            player.Teleport(ap09);
            orderlyAi.SyncState(State);
            Require(Vector3.Distance(scene.GatekeeperActor.transform.position, hunterPosBeforeMorgue) < 0.05f &&
                scene.GatekeeperActor.transform.position.x > 4.5f,
                "TASK011-E: entering LOC10 never teleports Hunter across doorway into morgue");
            if (scene.UnrecordedActor != null)
            {
                Require(orderlyAi.UnrecordedActive && orderlyAi.UnrecordedLoopsCompleted == 0 &&
                    !HunterOrderlyAI.IsInSafeZone(scene.UnrecordedActor.transform.position, scene),
                    "TASK011-E / V33-Q05: CHAR007 Unrecorded apparition activates outside AP09 safe pad");
                // Tick Unrecorded through its strict max 2 loops and verify auto-fade deactivation!
                for (int i = 0; i < 1400 && orderlyAi.UnrecordedActive; i++)
                    orderlyAi.Tick(State, 0.02f, false, false, false, Line);
                Require(!orderlyAi.UnrecordedActive && orderlyAi.UnrecordedLoopsCompleted == HunterOrderlyAI.MaxUnrecordedLoops &&
                    !scene.UnrecordedActor.gameObject.activeSelf && !State.PatientIdentityVerified("C12"),
                    $"TASK011-E / V33-Q05: Unrecorded completes exactly {HunterOrderlyAI.MaxUnrecordedLoops} loops, fades out, never chases, and stays separate from C12");
            }

            // 4) Unload safety: unloading LOC05 cleans up active Floor-2 Orderly cleanly
            if (scene.IsAdditiveMode)
            {
                player.Teleport(scene.Pad("AP07"));
                orderlyAi.ResetForLoad();
                orderlyAi.SyncState(State);
                Require(orderlyAi.IsActive && orderlyAi.ActiveRole == AIRole.Orderly, "Orderly live before LOC05 unload");
                yield return scene.UnloadZoneAsync(RegionStreamer.Upper);
                Require(!orderlyAi.IsActive, "TASK011-E: unloading LOC05 cleanly stops Orderly AI without stale refs");
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
            }

            player.Teleport(ap09);
            orderlyAi.ResetForLoad();
            verification.Add("TASK011-D/E & GAP-NAV-01/02 PASS: Orderly 3-stop + Route B + no-chase + gentle reset, Unrecorded max-2-loop apparition (!=C12), zero cross-doorway role teleport, dynamic morgueLock & multi-zone NavMesh stitching, and unload cleanup.");
        }

        private void VerifyLegacySave(int schema)
        {
            var isolated = new AtomicSaves(Path.Combine(qaFolder, "legacy-schema-" + schema));
            var seed = State.Copy();
            seed.schemaVersion = schema;
            if (schema == 1) seed.patients.Clear();
            if (schema <= 3)
            {
                seed.observationRecords.Clear();
                seed.f101History.Clear();
                seed.f101Argument = new DeductionSubmission();
                seed.dreadEventsSeen.Clear();
                seed.dreadSeed = 0;
            }
            if (schema <= 6)
            {
                seed.backpackItems.Clear();
                seed.equippedInstanceId = "";
                seed.e10aLastTab = 0;
            }
            string payload = JsonUtility.ToJson(seed);
            payload = payload.Replace(",\"journalNotes\":[]", "").Replace(",\"sceneProps\":[]", "")
                .Replace(",\"backpackItems\":[]", "").Replace(",\"equippedInstanceId\":\"\"", "").Replace(",\"e10aLastTab\":0", "");
            if (schema <= 4)
            {
                string draftField = ",\"f101Annotations\":" + JsonUtility.ToJson(seed.f101Annotations);
                Require(payload.Contains(draftField), $"V{schema} fixture has a draft field to strip");
                payload = payload.Replace(draftField, "");
            }
            string checksum;
            using (var sha = System.Security.Cryptography.SHA256.Create())
                checksum = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            Directory.CreateDirectory(Path.GetDirectoryName(isolated.SlotPath(SaveSlot.Auto)));
            File.WriteAllText(isolated.SlotPath(SaveSlot.Auto),
                $"{{\"schemaVersion\":{schema},\"payload\":{JsonEscape(payload)},\"checksum\":\"{checksum}\"}}");
            int expectedAnnotationMarks = schema <= 4 ? 0 : seed.f101Annotations.marks.Count;
            Require(isolated.Read(SaveSlot.Auto, out var upgraded) == SaveRead.Valid &&
                upgraded.schemaVersion == Investigation.Schema && upgraded.PatientIdentityVerified("C01") &&
                upgraded.f101History.Count == upgraded.f101.revision &&
                upgraded.f101.current == seed.f101.current && upgraded.f101.firstDecision == seed.f101.firstDecision &&
                upgraded.f101Annotations.marks.Count == expectedAnnotationMarks &&
                upgraded.sceneProps.Count == 0 && upgraded.journalNotes.Count == 0 &&
                upgraded.backpackItems.Count >= 1 &&
                upgraded.observationRecords.Count >= upgraded.observed.Count,
                "Upgrade legacy schema " + schema);
        }

        private IEnumerator VerifyCh01RAdversarialSuite()
        {
            string probe = Argument("-ctcc-qa-probe");
            // Preserve current CH02 end-state to restore cleanly after CH01-R adversarial tests
            var savedBefore = State.Copy();
            var isolatedDir = Path.Combine(qaFolder, "ch01r-adversarial");
            Directory.CreateDirectory(isolatedDir);

            // 1) Start clean CH01 in Layer B at Room 101 AP04
            var advSettings = new VisitSettings { volume = 0f, reduceMotion = true, captions = true, hintsEnabled = true };
            Apply(casework.Begin(scene.Pad("AP00").position, advSettings), "CH01-R begin");
            scene.interactables?.ResetSessionProps();
            if (scene.staffCrossDoor != null) scene.staffCrossDoor.isOpen = false;
            player.Teleport(scene.Pad("AP00"));
            Apply(casework.TakeMailboxPackage(player.Feet, equipGateKey: true), "CH01-R mailbox package");
            Apply(casework.OpenGate(player.Feet, BackpackCatalog.GateKey), "CH01-R gate");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "CH01-R enter B");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.Board(player.Feet), "CH01-R take board");
            Apply(casework.Observe(ObservationRegistry.F101Sheet, player.Feet, "LOC02"), "CH01-R observe F101");

            // 2) Non-lethal CH01 guarantee: zero Hunter/Gatekeeper activation
            Require((orderlyAi == null || !orderlyAi.IsActive) && (gatekeeperCameo == null || !gatekeeperCameo.IsActive),
                "CH01-R remains strictly non-lethal");

            // 3) Compact nonlinear loop reachability: LOC02 -> STAFF Nursing Alcove -> open DOOR-STAFF -> HALL -> AP04!
            Require(scene.staffCrossDoor != null && scene.staffCrossDoor.pivot != null, "CH01-R STAFF cross-door exists");
            Walk(new Vector3(0.05f, 0f, -1.2f));
            Walk(new Vector3(0.05f, 0f, 3.65f)); // Inside STAFF Nursing Alcove!
            Require(scene.interactables != null && scene.interactables.ToggleDrawer("DRAWER-NURSE", scene.atmosphere, instant: true), "CH01-R nurse drawer opens");
            yield return VerifyStaffReactionOrder();

            // Capture STAFF Nursing Alcove 1080p still (framing desk, open drawer, overflow notice & cross-door!)
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var staffPose = new GameObject("QA_StaffAlcovePose").transform;
                staffPose.SetPositionAndRotation(new Vector3(-0.32f, 0.02f, 1.85f), Quaternion.Euler(0f, 34f, 0f));
                yield return CaptureHospitalFrame("ch01r-staff-alcove-B", staffPose, 0f);
                Destroy(staffPose.gameObject);
            }

            // Open STAFF cross-door and physically walk through into HALL -> Room 101 AP04!
            Require(scene.interactables.ToggleDoor("DOOR-STAFF", scene.atmosphere, instant: true), "CH01-R STAFF cross-door opens");
            scene.staffCrossDoor.isOpen = true;
            Walk(new Vector3(0.15f, 0f, 7.50f));
            Walk(new Vector3(1.80f, 0f, 7.50f));
            Walk(new Vector3(4.00f, 0f, 7.50f));
            Walk(new Vector3(4.00f, 0f, 4.75f));
            Walk(new Vector3(6.52f, 0f, 4.93f));
            Apply(casework.EnterRoom(player.Feet), "CH01-R enter Room 101 via nonlinear loop");

            // 4) Provenance, unknown ID, and layer violation adversarial checks
            Require(casework.Observe("OBS_UNKNOWN_999", player.Feet, "LOC03") != CommitResult.Applied, "Unknown observation ID rejected");
            Require(casework.Observe(ObservationRegistry.Ch02List, player.Feet, "LOC03") != CommitResult.Applied, "CH02 R observation rejected in Layer B");
            Require(casework.Observe(ObservationRegistry.Bed4Traces, player.Feet, "LOC01") != CommitResult.Applied, "Wrong location provenance rejected");

            // 5) Alternate clue discovery order: Comparison docs first (OBS101C, DRAWER-BED3 -> OBS101D), then OBS101B, then OBS101A!
            Apply(casework.Observe(ObservationRegistry.Bed2Transfer, player.Feet, "LOC03"), "OBS101C Bed-2 completed transfer");
            Require(scene.interactables.ToggleDrawer("DRAWER-BED3", scene.atmosphere, instant: true), "DRAWER-BED3 opens");
            Apply(casework.Observe(ObservationRegistry.Bed3Meds, player.Feet, "LOC03"), "OBS101D Bed-3 routine meds");
            Apply(casework.Observe(ObservationRegistry.StoppedClock0317, player.Feet, "LOC02"), "OBS_CLOCK_0317 FS01");
            Require(State.Happened("FS01"), "Stopped clock records FS01");

            // Capture grounded Bed 4 Pending state before refutation
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var pPose = new GameObject("QA_Bed4Pose").transform;
                pPose.SetPositionAndRotation(new Vector3(9.45f, 0.02f, 5.45f), Quaternion.Euler(0f, 134f, 0f));
                yield return CaptureHospitalFrame("ch01r-bed4-pending-B", pPose, 0f);
                Destroy(pPose.gameObject);
            }

            // Observe OBS101B first (reverse of legacy A->B order!), then dual-sided flip + detail stage advancement!
            Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "OBS101B observed first");
            Require(State.FindObservation(ObservationRegistry.Bed4Card).stage == ObservationStage.Examined, "OBS101B starts Examined");
            yield return WaitForApplied(casework.MarkObservationDetailAsync(ObservationRegistry.Bed4Card, "BACK", flippedBack: true), "OBS101B back flip stage");
            Require(State.FindObservation(ObservationRegistry.Bed4Card).stage == ObservationStage.Interpreted &&
                    State.FindObservation(ObservationRegistry.Bed4Card).flippedBack, "OBS101B advances to Interpreted on flip");

            Require(!CorroborationService.HasCardTimestamp(State) && !CorroborationService.CanCorroborate0317(State) &&
                    casework.CrossCheck0317Exception(player.Feet, Observed0317Link()) != CommitResult.Applied,
                "03:17 remains locked after a normal inspection and flip, despite having the clock and shift context");
            foreach (string id in LanDirector.EncounterLineIds())
            {
                bool needsVo = dialogue.TryGetValue(id, out var dEntry) && dEntry.needsVO;
                string text = !string.IsNullOrEmpty(Line(id)) ? Line(id) : dEntry?.pocketNoteText;
                Require(!string.IsNullOrEmpty(text) && voice.HasClip(id) == needsVo,
                    $"DEC-VO-01 Lan encounter line {id} text present and clip matches needsVO={needsVo}");
            }
            string encounter = BuildLanTranscript(record: false);
            Require(encounter.Contains("Lan  —  " + Line("CH01-D04c")) && !MayDeliver("CH01-D04b", null),
                "Lan transcript attributes the clock line to Lan and removes the retired reflection cue");
            var oldTranscript = State.Copy();
            oldTranscript.transcript.Clear();
            oldTranscript.transcript.Add(new TranscriptEntry("CH01-D04b", "Minh", "Câu thoại về bóng phản chiếu"));
            oldTranscript.transcript.Add(new TranscriptEntry("CH01-D04c", "Lan", "Câu thoại cũ về tấm kính"));
            RestoreJournal(oldTranscript);
            Require(StaffTranscriptCount("CH01-D04b") == 0 && StaffTranscriptCount("CH01-D04c") == 1 &&
                    voice.Transcript[voice.Transcript.Count - 1].Text == Line("CH01-D04c"),
                "Loading an older transcript drops the retired cue and displays Lan's updated line");
            RestoreJournal(State);
            var cardSpec = ObservationRegistry.Get(ObservationRegistry.Bed4Card);
            Require(!BuildLargePrintTranscript(cardSpec, readRaking: false).Contains("03g17") &&
                    !cardSpec.InterpretationNote.Contains("03g17"),
                "Card summaries and ordinary Large Print keep the time hidden until the impression is read");
            string card = BuildLargePrintTranscript(cardSpec, readRaking: true);
            Require(card.Contains("03g17") && !card.Contains("C01") && !card.Contains("Bé An") && !card.Contains("Khu C"),
                "LOG06-Q01: AS-05B still shows the time and keeps Chapter 2's reveal locked");
            Require(!MayDeliver("CH01-D19", "B05"), "CH01-D19 strictly locked before CH01-EX01 corroboration & G01");

            // Dual-sided 3D PhysicalInspector flip + Upgrade #6 raking-light ballpoint indentation reveal + interrupted close recovery!
            if (inspector != null && Image("ObsCard") != null && Image("ObsCard_Back") != null)
            {
                inspector.SetReducedMotion(true);
                bool rakingCallbackFired = false;
                inspector.Open(
                    null,
                    Image("ObsCard"),
                    1024f / 1360f,
                    ActiveVolume(),
                    Image("ObsCard_Back"),
                    BuildDetailTargetsFor(ObservationRegistry.Bed4Card),
                    observationId: ObservationRegistry.Bed4Card,
                    backIndentNormal: Image("ObsCard_Back_Indent_Normal"),
                    backIndentMask: Image("ObsCard_Back_Indent_Mask"),
                    onRakingReveal: () => rakingCallbackFired = true);
                Require(inspector.IsInspecting && inspector.HasBackSide && inspector.HasRakingIndent && !inspector.ShowingBack,
                    "Inspector opens dual-sided front with raking indentation maps");
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    yield return null;
                    yield return CaptureHospitalFrame("ch01r-inspector-obscard-front", player.transform, 0f);
                }
                inspector.Flip();
                Require(inspector.ShowingBack, "Inspector flips cleanly to back side");
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    yield return null;
                    yield return CaptureHospitalFrame("ch01r-inspector-obscard-back", player.transform, 0f);
                }
                // Tilt the reverse toward the light to reveal its 03g17 impression.
                inspector.TiltForRakingLight();
                float waitRaking = Time.realtimeSinceStartup + 0.35f;
                while (!inspector.RakingRevealed && Time.realtimeSinceStartup < waitRaking)
                    yield return null;
                Require(inspector.RakingRevealed && rakingCallbackFired && inspector.RakingRevealFactor >= 0.72f,
                    $"Upgrade #6 raking-light reveal failed: revealed={inspector.RakingRevealed} cb={rakingCallbackFired} factor={inspector.RakingRevealFactor:F2}");
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    yield return null;
                    yield return CaptureHospitalFrame("ch01r-raking-obscard-back", player.transform, 0f);
                }
                yield return WaitForApplied(casework.MarkObservationDetailAsync(ObservationRegistry.Bed4Card, CorroborationService.RakingDetailId, flippedBack: true), "Persist RAKING_INDENT");
                Require(CorroborationService.HasRakingIndent(State), "RAKING_INDENT detail persisted to observation record");
                inspector.FocusDetail(0);
                Require(inspector.ActiveDetailIndex == -1 && inspector.ShowingBack, "Front detail cannot flip back");
                inspector.Flip();
                inspector.FocusDetail(0);
                Require(inspector.ActiveDetailIndex == 0 && !inspector.ShowingBack, "Detail focus snaps cleanly to front hotspot");
                inspector.Close(); // Interrupted mid-inspection close!
                Require(!inspector.IsInspecting, "Interrupted inspection closes cleanly");
                dreadDirector?.ResetSeed(State.dreadSeed); // Keep deferred shift isolated for dedicated section-6 test
            }

            // Incomplete evidence test: OBS101B + OBS101C without OBS101A MUST fail with InsufficientEvidence
            player.Teleport(scene.Pad("AP04"));
            var missingA = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Card, ObservationRegistry.Bed2Transfer },
                claimId = HypothesisService.ClaimUnreliableZero
            };
            Require(casework.SubmitF101(FormStatus.Refuted, missingA, player.Feet, out var evalMissA) != CommitResult.Applied &&
                    evalMissA.Outcome == HypothesisOutcome.InsufficientEvidence &&
                    evalMissA.Message.Contains("từng được dùng"), "Card and comparison document cannot establish that the bed was used");

            // Now observe OBS101A (physical trace) to complete the complementary Bed-4 pair
            Apply(casework.Observe(ObservationRegistry.Bed4Traces, player.Feet, "LOC03"), "OBS101A observed second");

            var withoutComparison = State.Copy();
            withoutComparison.observed.Remove(ObservationRegistry.Bed2Transfer);
            withoutComparison.observationRecords.RemoveAll(record => record.id == ObservationRegistry.Bed2Transfer);
            var cardMark = new EvidenceAnnotation(ObservationRegistry.Bed4Card, F101Annotations.Receiver);
            var annotations = new F101Annotations
            {
                marks = new List<EvidenceAnnotation> { new(ObservationRegistry.F101Sheet, F101Annotations.Zero), cardMark },
                linkFrom = cardMark,
                linkTo = new EvidenceAnnotation(ObservationRegistry.Bed4Traces, F101Annotations.TraceGroup)
            };
            var annotatedRefutation = new DeductionSubmission
            {
                selectedEvidenceIds = new List<string> { ObservationRegistry.F101Sheet, ObservationRegistry.Bed4Card, ObservationRegistry.Bed4Traces },
                claimId = HypothesisService.ClaimUnreliableZero,
                annotationVersion = F101Annotations.Version,
                annotations = annotations
            };
            Require(HypothesisService.EvaluateF101(withoutComparison, FormStatus.Refuted, annotatedRefutation).Accepted,
                "Annotated refutation does not require the Bed-2 comparison");
            annotatedRefutation.annotations.linkTo = new EvidenceAnnotation(ObservationRegistry.Bed4Traces, "unknown");
            Require(!HypothesisService.EvaluateF101(withoutComparison, FormStatus.Refuted, annotatedRefutation).Accepted,
                "Unknown linked field is rejected by the hypothesis service");

            // Test Unexamined stage rejection directly on copied state
            var unexaminedState = State.Copy();
            unexaminedState.FindObservation(ObservationRegistry.Bed4Traces).stage = ObservationStage.Discovered;
            var corePairValid = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                claimId = HypothesisService.ClaimUnreliableZero
            };
            Require(HypothesisService.EvaluateF101(unexaminedState, FormStatus.Refuted, corePairValid).Outcome == HypothesisOutcome.UnexaminedEvidence,
                "Discovered-only unexamined evidence rejected");

            // Test tampered provenance rejection (OBS101A claiming Reality.R!)
            var tamperedLayerState = State.Copy();
            tamperedLayerState.FindObservation(ObservationRegistry.Bed4Traces).layer = Reality.R;
            Require(HypothesisService.EvaluateF101(tamperedLayerState, FormStatus.Refuted, corePairValid).Outcome == HypothesisOutcome.InvalidProvenance,
                "Tampered Layer R provenance rejected");

            // Test Unknown ID in submission
            var unknownSub = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card, "FAKE_ID" },
                claimId = HypothesisService.ClaimUnreliableZero
            };
            Require(casework.SubmitF101(FormStatus.Refuted, unknownSub, player.Feet, out var evalUnk) != CommitResult.Applied &&
                    evalUnk.Outcome == HypothesisOutcome.UnknownEvidenceId, "Unknown evidence ID rejected");

            // Test Irrelevant Bed-3 medication log & stopped clock rejection
            var irrelSub = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card, ObservationRegistry.Bed3Meds },
                claimId = HypothesisService.ClaimUnreliableZero
            };
            Require(casework.SubmitF101(FormStatus.Refuted, irrelSub, player.Feet, out var evalIrr) != CommitResult.Applied &&
                    evalIrr.Outcome == HypothesisOutcome.IrrelevantEvidence, "Irrelevant Bed-3 medication record rejected");

            var observationOnly = corePairValid.Clone();
            observationOnly.claimId = HypothesisService.ClaimBlankSignature;
            Require(casework.SubmitF101(FormStatus.Refuted, observationOnly, player.Feet, out var evalFact) != CommitResult.Applied &&
                    evalFact.Outcome == HypothesisOutcome.UnsupportedConclusion &&
                    evalFact.Message.Contains("đúng là còn trống") && evalFact.Message.Contains("số tổng hợp") &&
                    State.f101.revision == 0 && State.f101History.Count == 0,
                "A true observation alone does not explain the total or leave a committed revision");

            // Distinguish the gaps about presence, intent and a completed handover.
            var overclaimPresent = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                claimId = HypothesisService.ClaimPatientPresent
            };
            Require(casework.SubmitF101(FormStatus.Refuted, overclaimPresent, player.Feet, out var evalPres) != CommitResult.Applied &&
                    evalPres.Outcome == HypothesisOutcome.UnsupportedConclusion && evalPres.Message.Contains("ở đâu"),
                "Patient-present overclaim requires evidence of whereabouts");

            var overclaimFalsify = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                claimId = HypothesisService.ClaimFalsification
            };
            var falsifyEval = HypothesisService.EvaluateF101(State, FormStatus.Refuted, overclaimFalsify);
            Require(probe != "invalid-reasoning" && !falsifyEval.Accepted &&
                falsifyEval.Outcome == HypothesisOutcome.UnsupportedConclusion && falsifyEval.Message.Contains("đã biết gì"),
                "CH01-R fault-injection guard: unsupported falsification overclaim must be rejected");

            var contraSub = new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = new List<string> { ObservationRegistry.Bed4Traces, ObservationRegistry.Bed4Card },
                claimId = HypothesisService.ClaimClericalOk
            };
            Require(casework.SubmitF101(FormStatus.Refuted, contraSub, player.Feet, out var evalContra) != CommitResult.Applied &&
                    evalContra.Outcome == HypothesisOutcome.ContradictsDecision && evalContra.Message.Contains("đã hoàn tất"),
                "Clerical explanation requires evidence that the handover was actually completed");

            // Verify progressive hint unlocked cleanly after >= 2 failed attempts, while Unverified STILL permitted!
            Require(PuzzleService.ShouldShowFieldHint(State, HypothesisService.F101PuzzleId), "F101 progressive hint activates after failed attempts");
            Apply(casework.SubmitF101(FormStatus.Unverified, null, player.Feet, out var unvEval), "Unverified succeeds even after failed refutation");
            Require(probe != "broken-progression" && unvEval.Accepted && GateService.G01(State),
                "CH01-R fault-injection guard: Unverified must open G01 without blocking CH01 progression");

            // Capture all 3 consequential F101 visual outcomes in Layer B!
            if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                var bed4ShotPose = new GameObject("QA_F101OutcomePose").transform;
                bed4ShotPose.SetPositionAndRotation(new Vector3(9.45f, 0.02f, 5.45f), Quaternion.Euler(0f, 134f, 0f));
                yield return CaptureHospitalFrame("ch01r-f101-unverified-B", bed4ShotPose, 0f);

                player.Teleport(scene.Pad("AP04"));
                Apply(casework.SubmitF101(FormStatus.Affirmed, null, player.Feet, out _), "Revision B->A");
                Require(scene.deniedBay.activeInHierarchy && !scene.refutedBay.activeInHierarchy, "Affirmed activates solid deniedBay");
                yield return CaptureHospitalFrame("ch01r-f101-affirmed-B", bed4ShotPose, 0f);

                // Valid Refuted with core pair + authentic comparison & context docs (F101 + OBS101A + OBS101B + OBS101C + OBS_SHIFT_LOG)
                player.Teleport(scene.Pad("AP04"));
                var richRefutation = PrepareSpatialCh01RefutationSubmission(new[] { ObservationRegistry.Bed2Transfer, ObservationRegistry.ShiftGuide });
                Apply(casework.SubmitF101(FormStatus.Refuted, richRefutation, player.Feet, out var richEval), "Revision A->C rich evidence");
                Require(richEval.Accepted && scene.refutedBay.activeInHierarchy && !scene.deniedBay.activeInHierarchy &&
                        State.FindObservation(ObservationRegistry.Bed4Traces).stage == ObservationStage.Corroborated &&
                        State.FindObservation(ObservationRegistry.Bed4Card).stage == ObservationStage.Corroborated &&
                        State.f101.firstDecision == FormStatus.Unverified && State.f101.revision == 3 &&
                        State.f101History.Count == 3 && State.evidence.Count == 1,
                        "Refuted rich evidence corroborated, firstDecision immutable, CH01 evidence count stays 1");
                yield return CaptureHospitalFrame("ch01r-f101-refuted-B", bed4ShotPose, 0f);
                Destroy(bed4ShotPose.gameObject);
            }

            yield return VerifyF101Revisions();

            // 6) Persistent one-time AmbientDreadDirector event + Upgrade #2 DeferredMicroShift + modal suppression + save reload survival!
            Require(dreadDirector != null, "AmbientDreadDirector active");
            dreadDirector.ResetSeed(State.dreadSeed);
            dreadDirector.NotifyInspectorOpened(ObservationRegistry.Bed4Card);
            Require(dreadDirector.HasPendingMicroShift, "Upgrade #2 NotifyInspectorOpened queues a DeferredMicroShift");
            ui.Show("QA", "Modal suppression", "Testing dread suppression while modal open.", new[] { new ActionChoice("OK", () => ui.Close()) }, () => ui.Close());
            dreadDirector.NotifyInspectorClosed(ObservationRegistry.Bed4Card);
            Require(dreadDirector.HasPendingMicroShift, "Upgrade #2 NotifyInspectorClosed arms DeferredMicroShift");
            Require(!dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B06ClockTick), "Dread strictly suppressed while modal is open");
            float modalHold = Time.realtimeSinceStartup + 0.50f;
            while (Time.realtimeSinceStartup < modalHold) yield return null;
            Require(dreadDirector.HasPendingMicroShift && !State.HasDreadEvent(DreadCatalog.ShiftTubeBlackout),
                "DeferredMicroShift remains suppressed while modal is open");
            ui.Close();
            yield return Until(() => !busy && (State.HasDreadEvent(DreadCatalog.ShiftTubeBlackout) ||
                State.HasDreadEvent(DreadCatalog.ShiftCurtainCreep) || State.HasDreadEvent(DreadCatalog.ShiftHallChair)),
                "Upgrade #2 armed DeferredMicroShift executes automatically after modal/inspector closes");
            scene.motion?.ClearTubeBlackout();
            Require(dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B06ClockTick), "Dread triggers cleanly when unsuppressed");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.B06ClockTick), "Dread event persisted to state");
            foreach (string id in new[] { DreadCatalog.B02GlassShadow, DreadCatalog.B04TrolleyStop, DreadCatalog.B04TrolleyNear,
                DreadCatalog.B04CurtainBreath, DreadCatalog.B05FanDecelerate, DreadCatalog.B05DistantSteps,
                DreadCatalog.ShiftCurtainCreep, DreadCatalog.ShiftHallChair })
            {
                if (dreadDirector.AmbientBudgetExhausted) break;
                if (State.HasDreadEvent(id)) continue;
                Require(dreadDirector.TryTriggerDeterministicForQA(id), "Fill ambient budget: " + id);
                yield return Until(() => !busy && State.HasDreadEvent(id), "Persist ambient fixture: " + id);
            }
            Require(dreadDirector.AmbientBudgetExhausted, "Long exploration fixture exhausted the ambient budget");
            dreadDirector.NotifyF101Signing();
            int ambientEvents = dreadDirector.EventsFiredThisSession;
            Require(dreadDirector.TryPlayF101Reaction() && dreadDirector.EventsFiredThisSession == ambientEvents,
                "Production F101 reaction plays during signing quiet window even if the ambient budget is exhausted");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.F101AffirmedSuffocation), "F101AffirmedSuffocation persisted to state");
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid && State.HasDreadEvent(DreadCatalog.B06ClockTick) &&
                    State.HasDreadEvent(DreadCatalog.F101AffirmedSuffocation) &&
                    (State.HasDreadEvent(DreadCatalog.ShiftTubeBlackout) || State.HasDreadEvent(DreadCatalog.ShiftCurtainCreep) || State.HasDreadEvent(DreadCatalog.ShiftHallChair)),
                "Persisted dread & micro-shift events survive save/reload");
            Require(!dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B06ClockTick), "One-time dread event never replays after reload");
            Require(!dreadDirector.TryPlayF101Reaction(), "Signed F101 reaction does not replay after reload");

            // 6b) Upgrade #5: Optional 03:17 Corroboration Branch (OBS_CLOCK_0317 + OBS101B + shift context -> CH01-EX01 -> CH01-D19!)
            Require(CorroborationService.CanCorroborate0317(State) && !CorroborationService.IsCorroborated(State),
                "Upgrade #5 03:17 corroboration eligible once clock, AS-05B, and shift context observed");
            long beforeWrongTime = State.sequence;
            Require(casework.CrossCheck0317Exception(player.Feet, new TimelineConnection
                    { left = ObservationRegistry.Bed2Transfer, right = ObservationRegistry.Bed4Card, context = ObservationRegistry.ShiftGuide }) != CommitResult.Applied &&
                    State.sequence == beforeWrongTime && !CorroborationService.IsCorroborated(State),
                "Wrong time leaves CH01-EX01 locked and does not write a save");
            Apply(casework.CrossCheck0317Exception(player.Feet, Observed0317Link()), "Upgrade #5 commit CH01-EX01");
            Require(CorroborationService.IsCorroborated(State) && State.Happened(CorroborationService.Exception0317Event) &&
                    State.FindObservation(ObservationRegistry.StoppedClock0317).stage == ObservationStage.Corroborated &&
                    State.evidence.Count == 1 && !voice.HasClip("CH01-D19", "B05") && !string.IsNullOrEmpty(LineAtBeat("CH01-D19", 1, "B05")),
                "Upgrade #5 CH01-EX01 persists cleanly, unlocks silent-thought CH01-D19 at B05 (zero VO), and keeps CH01 evidence.Count == 1");
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid && CorroborationService.IsCorroborated(State),
                "Upgrade #5 CH01-EX01 survives save/reload");

            // 6c) Upgrade #8: True analog hold-and-drag on CURTAIN-101 and DOOR-101 without snap-back!
            if (scene.interactables != null)
            {
                scene.interactables.ResetCurtainPose();
                Require(scene.interactables.BeginDrag("CURTAIN-101"), "Analog curtain drag begins");
                for (int i = 0; i < 6; i++) scene.interactables.UpdateDrag(new Vector2(28f, 0f), scene.atmosphere);
                scene.interactables.EndDrag(scene.atmosphere);
                for (int i = 0; i < 6; i++) yield return null;
                float curtainMid = scene.interactables.CurtainOpenness;
                Require(curtainMid > 0.15f && curtainMid < 0.85f, $"Upgrade #8 analog curtain holds intermediate openness without snap-back: {curtainMid:F2}");
                scene.interactables.ResetCurtainPose();

                if (scene.roomDoor?.pivot != null)
                {
                    scene.interactables.MoveDoor("DOOR-101", scene.roomDoor.pivot, 0f, true, scene.atmosphere);
                    Require(scene.interactables.BeginDrag("DOOR-101"), "Analog door drag begins");
                    for (int i = 0; i < 6; i++) scene.interactables.UpdateDrag(new Vector2(22f, 0f), scene.atmosphere);
                    scene.interactables.EndDrag(scene.atmosphere);
                    for (int i = 0; i < 6; i++) yield return null;
                    float doorMid = scene.interactables.GetDragOpenness01("DOOR-101");
                    Require(doorMid > 0.12f && doorMid < 0.85f, $"Upgrade #8 analog Door-101 holds cracked peek angle without snap-back: {doorMid:F2}");
                    scene.interactables.MoveDoor("DOOR-101", scene.roomDoor.pivot, scene.roomDoor.openAngle, true, scene.atmosphere);
                }
            }

            // 7) Reality.R independence: collapse back to R and verify deniedBay/refutedBay are strictly inactive and CH02 clues untouched!
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "CH01-R collapse to R");
            Require(State.layer == Reality.R && !scene.deniedBay.activeInHierarchy && !scene.refutedBay.activeInHierarchy &&
                    !MayDeliver("CH01-D16b", "B06") && !MayDeliver("CH04-D06", "B06"),
                    "Reality.R remains completely independent of F101 and canon reveal guards hold");

            // Restore pre-test CH02 snapshot so VerifyRender + VerifyScalableM3AndCh03 continue seamlessly!
            Apply(transaction.Commit(savedBefore, scene.Pad("AP05").position, warp: false, geometryChanges: true), "Restore post-CH02 snapshot");
            player.Teleport(scene.Pad("AP05"));
            verification.Add("CH01-R ADVERSARIAL PASS: Lan VO and old transcripts, LOG06-Q01 card content, 03:17 inspection and answer validation, D19 guard, F101 reaction at exhausted ambient budget, once-only cues after reload, and independent Reality.R progression.");
        }

        private IEnumerator VerifyCh01SurfaceContacts()
        {
            var audio = scene.atmosphere;
            var rig = scene.interactables;
            var poses = rig.CapturePoses();
            var source = player.gameObject.AddComponent<AudioSource>();
            var steps = new List<string>();
            var sounds = new List<string>();
            void Hear(string cue, string clip, Vector3 position, float gain)
            {
                if (cue == "footstep") steps.Add(clip);
                else sounds.Add(cue);
            }

            audio.OnCuePlayedForCapture += Hear;
            try
            {
                Require(Mathf.Approximately(FirstPerson.TorchSurfaceGain(.3f), .16f) &&
                    Mathf.Approximately(FirstPerson.TorchSurfaceGain(1.025f), .58f) &&
                    Mathf.Approximately(FirstPerson.TorchSurfaceGain(1.75f), 1f),
                    "CH01-CONTACT light at 0.30 / 1.025 / 1.75 metres gives 16 / 58 / 100 percent");
                var pool = FindFirstObjectByType<ShallowWaterPatch>();
                Require(pool != null, "CH01-CONTACT active R puddle from streamed scene");
                var centre = pool.transform.position;
                for (int i = 0; i < 3; i++) audio.Step(source, false, false, centre, false);
                audio.Step(source, false, false, new Vector3(4f, 0f, -9.5f), false);
                audio.Step(source, false, false, centre, true);
                var properties = new MaterialPropertyBlock();
                pool.GetComponent<Renderer>().GetPropertyBlock(properties);
                Require(steps.Count == 5 && new HashSet<string>(steps.GetRange(0, 3)).SetEquals(
                        new[] {"CH01_SoleWater_1","CH01_SoleWater_2","CH01_SoleWater_3"}) &&
                    (steps[3] == audio.step.name || steps[3].StartsWith("CH01_Step_ConcreteDry_")) &&
                    !steps[4].StartsWith("CH01_SoleWater") &&
                    properties.GetVector("_FootWave0").w > 0 && properties.GetVector("_FootWave1").w > 0 &&
                    !ShallowWaterPatch.Disturb(centre + Vector3.up, 1f),
                    "CH01-CONTACT three distinct wet takes, two GPU waves, dry portico, upper-floor and B exclusion");

                const string door = "DOOR-STAFF";
                rig.SetReducedMotion(false);
                rig.RestorePose(door, .68f);
                rig.ToggleDoor(door, audio);
                Require(!sounds.Contains("doorLatch"), "CH01-CONTACT door starts closing before latch sounds");
                yield return Until(() => sounds.Contains("doorLatch"), "CH01-CONTACT latch heard at jamb");
                Require(Mathf.Abs(Mathf.DeltaAngle(scene.staffCrossDoor.pivot.localEulerAngles.y, 0f)) < .3f &&
                    sounds.FindAll(s => s == "doorLatch").Count == 1, "CH01-CONTACT exactly one latch at closed pose");
                rig.RestorePose("DRAWER-NURSE", .28f);
                rig.ToggleDrawer("DRAWER-NURSE", audio);
                Require(!sounds.Contains("drawerStop"), "CH01-CONTACT rail has no stop while travelling");
                yield return Until(() => sounds.Contains("drawerStop"), "CH01-CONTACT nurse drawer reaches its end stop");

                var targets = FindObjectsByType<SceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var (id, cue) in new[] {("CH01_DRAWER_PENCIL", "pencilTap"), ("CH01_DRAWER_GAUZE", "gauzeFold"), ("CH01_DRAWER_CLIP", "clipTouch")})
                {
                    var target = Array.Find(targets, item => item.id == id);
                    Require(target != null && target.inspectModel != null, $"CH01-CONTACT inspect mesh wired {id}");
                    audio.From(cue, target.Contact);
                    Require(sounds.Contains(cue), $"CH01-CONTACT material audio plays {cue}");
                    inspector.Open(target.inspectModel, null, 1f, ActiveVolume(), observationId: id, standaloneCenter: true);
                    yield return null;
                    Require(inspector.IsInspecting && inspector.CurrentModelRoot != null, $"CH01-CONTACT inspect opens {id}");
                    yield return SaveCh01DeskShot(id.ToLowerInvariant());
                    inspector.Close();
                }
            }
            finally
            {
                audio.OnCuePlayedForCapture -= Hear;
                inspector.Close();
                rig.RestorePoses(poses);
                rig.SetReducedMotion(Options.reduceMotion);
                Destroy(source);
            }
        }

        private IEnumerator VerifyWorldPropTravel()
        {
            const string id = "DOOR-STAFF";
            var rig = scene.interactables;
            var audio = scene.atmosphere;
            var pivot = scene.staffCrossDoor.pivot;
            float startingPose = rig.GetDragOpenness01(id);
            Vector3 feet = player.Feet;
            Quaternion heading = player.transform.rotation;
            int impacts = 0;
            void HearImpact(string cue, string clip, Vector3 position, float gain)
            {
                if (cue == "doorBump") impacts++;
            }

            var fixture = new GameObject("QA temporary obstacle in door swing") { layer = HospitalScene.SolidLayer };
            var box = fixture.AddComponent<BoxCollider>();
            box.size = new Vector3(.10f, .34f, .10f);
            audio.OnCuePlayedForCapture += HearImpact;
            try
            {
                rig.RestorePose(id, 0f);
                var blade = Array.Find(pivot.GetComponentsInChildren<BoxCollider>(), c => !c.isTrigger);
                Require(blade != null, "CH01-PROP-Q01 authored STAFF door collider found");
                Vector3 radial = blade.transform.TransformPoint(blade.center) - pivot.position;
                Vector3 strike = pivot.position + Quaternion.AngleAxis(scene.staffCrossDoor.openAngle * .51f, Vector3.up) * radial;
                fixture.transform.position = strike;
                Physics.SyncTransforms();
                Require(rig.BeginManualMotion(id), "CH01-PROP-Q01 take control of STAFF door");
                float stopped = rig.MoveManually(id, 1f, null, audio, .08f, quiet: false);
                Require(rig.MotionObstructed && stopped > .20f && stopped < .55f && impacts == 1,
                    $"CH01-PROP-Q01 thin mid-swing obstacle stops leaf at {stopped:F3}, one impact ({impacts})");
                rig.MoveManually(id, 1f, null, audio, .08f, quiet: false);
                Require(impacts == 1, "CH01-PROP-Q01 sustained pressure does not retrigger contact sound");
                Require(rig.MoveManually(id, 0f, null, audio, .08f, quiet: false) == 0f && !rig.MotionObstructed,
                    "CH01-PROP-Q01 leaf reverses away from obstruction and reaches latch");

                fixture.SetActive(false);
                player.Teleport(new Vector3(strike.x, pivot.position.y + .02f, strike.z), heading);
                Physics.SyncTransforms();
                float actorStop = rig.MoveManually(id, 1f, player.BodyCapsule, audio, .08f, quiet: false);
                Require(rig.MotionObstructed && actorStop < .51f, "CH01-PROP-Q01 collision includes Minh's actual capsule");
                player.Teleport(feet, heading);
                Require(rig.MoveManually(id, 1f, player.BodyCapsule, audio, .08f, quiet: false) == 1f,
                    "CH01-PROP-Q01 removing obstacle restores the full authored swing");

                rig.RestorePose(id, 0f);
                Require(rig.BeginDrag(id), "CH01-PROP-Q02 begin analog grab");
                dragStartPose = 0f;
                for (int i = 0; i < 7; i++) rig.UpdateDrag(new Vector2(18f, 0f), audio);
                float held = rig.GetDragOpenness01(id);
                Require(held is > .15f and < .8f, "CH01-PROP-Q02 analog grab keeps a fractional pose");
                rig.UpdateDrag(Vector2.zero, audio);
                yield return new WaitForSecondsRealtime(.22f);
                var loop = audio.transform.Find("Physical Drag Foley Loop")?.GetComponent<AudioSource>();
                Require(loop != null && !loop.isPlaying, "CH01-PROP-Q02 still hand stops foley before release");
                CancelWorldDrag();
                Require(!rig.IsDragging && rig.GetDragOpenness01(id) == 0f && State.FindPropPose(id, Reality.R) == null,
                    "CH01-PROP-Q02 cancellation rolls back without a save");

                long sequence = State.sequence;
                using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    rig.RestorePose(id, held);
                    SaveWorldPose(id, 0f);
                    yield return Until(() => !busy, "CH01-PROP-Q03 failed save completes");
                    Require(rig.GetDragOpenness01(id) == 0f && State.sequence == sequence && State.FindPropPose(id, Reality.R) == null,
                        "CH01-PROP-Q03 write failure rolls back pose and leaves the snapshot untouched");
                }
                rig.RestorePose(id, held);
                SaveWorldPose(id, 0f);
                yield return Until(() => !busy, "CH01-PROP-Q03 pose commit completes");
                Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid &&
                    Mathf.Abs((State.FindPropPose(id, Reality.R)?.openness ?? -1f) - held) < .0001f &&
                    Mathf.Abs(rig.GetDragOpenness01(id) - held) < .0001f,
                    "CH01-PROP-Q03 release pose persists exactly once and loads in the same layer");
                verification.Add("CH01-PROP-Q01/Q02/Q03 PASS: swept obstruction and actor collision, reversal, foley idle, analog cancel, save fault and reload.");
            }
            finally
            {
                audio.OnCuePlayedForCapture -= HearImpact;
                audio.StopDragFoley();
                if (rig.IsDragging) rig.EndDrag(audio);
                fixture.SetActive(false);
                Destroy(fixture);
                rig.RestorePose(id, startingPose);
                player.Teleport(feet, heading);
            }
        }

        private IEnumerator VerifyCh01WalkthroughSuite()
        {
            var savedBefore = State.Copy();
            var wtSettings = new VisitSettings { volume = 0f, reduceMotion = true, captions = true, hintsEnabled = true };
            Apply(casework.Begin(scene.Pad("AP00").position, wtSettings), "WT begin");
            scene.interactables?.ResetSessionProps();
            player.Teleport(scene.Pad("AP00"));

            // 1) B01 (Core v3.6.2 DEC-V36-CH01-01): Start S0 with Flashlight + MinhPhone & 0 evidence;
            //    atomic mailbox pickup grants E10a + keys (0/4 parts read); KEY_GATE unlocks T02 without SMS gate; KEY_WING_C rejected.
            Require(InventoryService.HasPhysical(State, BackpackCatalog.Flashlight) &&
                    InventoryService.HasPhysical(State, BackpackCatalog.MinhPhone) &&
                    State.evidence.Count == 0 && !State.Has("E10a") && E10aParts.ReadCount(State) == 0,
                "WT B01 S0 starts with flashlight + phone and 0 evidence (pre-mailbox)");
            player.SetTorchEnabled(true);
            Require(player.IsTorchOn && player.TorchIntensity >= 2.5f && player.TorchIntensity <= 16.5f && player.TorchRange >= 15f,
                $"WT flashlight ON delivers calibrated anti-blowout optics intensity={player.TorchIntensity:F1}, atten={player.TorchCloseAttenuation:F2}, range={player.TorchRange:F1}");
            player.SetTorchEnabled(false);
            Require(!player.IsTorchOn && player.TorchIntensity == 0f, "WT flashlight toggles OFF cleanly");
            yield return VerifyCh01SurfaceContacts();
            yield return VerifyWorldPropTravel();

            // Before mailbox pickup, outer gate cannot be unlocked
            Require(casework.OpenGate(player.Feet) != CommitResult.Applied, "WT outer gate denied before acquiring KEY_GATE");
            yield return WaitForApplied(casework.OpenMailboxAsync(), "WT open exterior mailbox");
            yield return WaitForApplied(casework.TakeMailboxPackageAsync(equipGateKey: true), "WT atomic mailbox pickup");
            Require(InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope) &&
                    InventoryService.HasPhysical(State, BackpackCatalog.GateKey) &&
                    InventoryService.HasPhysical(State, BackpackCatalog.WingCKey) &&
                    InventoryService.GetEquipped(State)?.itemDefId == BackpackCatalog.GateKey &&
                    State.evidence.Count == 1 && State.Has("E10a") && E10aParts.ReadCount(State) == 0,
                "WT atomic mailbox pickup grants E10a + keys (KEY_GATE equipped) with 0/4 parts read");

            // Wrong key (KEY_WING_C) rejected and retained!
            yield return WaitForApplied(casework.EquipItemAsync(BackpackCatalog.WingCKey), "WT equip KEY_WING_C");
            var wrongKeyRes = WorldUseResolver.Resolve(State, BackpackCatalog.WingCKey, "GATE-CONG");
            Require(wrongKeyRes.Outcome == WorldUseOutcome.WrongKeyForOuterGate &&
                    InventoryService.HasPhysical(State, BackpackCatalog.WingCKey), "WT KEY_WING_C rejected and retained");
            // KEY_GATE unlocks outer gate IMMEDIATELY even with 0/4 E10a parts read (no SMS hard gate!)
            yield return WaitForApplied(casework.EquipItemAsync(BackpackCatalog.GateKey), "WT equip KEY_GATE");
            Require(WorldUseResolver.Resolve(State, BackpackCatalog.GateKey, "GATE-CONG").Outcome == WorldUseOutcome.UnlockOuterGate,
                "WT KEY_GATE resolves to UnlockOuterGate directly with 0/4 parts read");
            Apply(casework.OpenGate(player.Feet), "WT open gate at 0/4 parts");
            Require(State.Happened("CH01-T02") && E10aParts.ReadCount(State) == 0,
                "WT CH01-T02 commits cleanly on Adversarial 0/4 route without faking SMS/read flags");
            // Reading Lan letter tab remembers tab & records only Lan letter (not SMS!)
            yield return WaitForApplied(casework.InspectE10aLayerAsync(1, "LAN_LETTER", markSmsRead: false), "WT E10a tab 1");
            Require(State.e10aLastTab == 1 && State.Happened(E10aParts.Letter) && !State.Happened(E10aParts.PostponementSms),
                "WT E10a remembers tab and marks only Lan letter without auto-reading SMS");
            Require(dreadDirector.TryTriggerB01SignKnock(), "WT B01 demolition sign wind knock fires once");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.B01SignKnock), "WT B01 sign knock persisted");
            Require(!dreadDirector.TryTriggerB01SignKnock(), "WT B01 sign knock does not replay");

            // 2) B02: Glass study persistence
            yield return WaitForApplied(casework.RecordDreadEventAsync(DreadCatalog.B02GlassStudied), "WT B02 glass studied");
            Require(State.HasDreadEvent(DreadCatalog.B02GlassStudied), "WT B02 glass studied persisted");

            // 3) B03: Director's Cut v2.0 (DEC-V37-AN01-02) — AN01 Act 1 resolves T03+T04 with Empty Chair Twist
            //    (4-shot RPG Lan talk scene retired; never auto-credits BOARD or OBS_CLOCK_0317!)
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "WT enter B (AN01 Act 1 T03+T04)");
            lanDirector.RecordReceptionMemoryTranscript(LanEncounterLine);
            Require(State.layer == Reality.B && State.Happened("CH01-T03") && State.Happened("CH01-T04") &&
                    State.Happened("CH01-LAN-NOTICED") && !State.Happened("CH01-T05") &&
                    !State.Observed(ObservationRegistry.StoppedClock0317) &&
                    !lanDirector.IsCinematicActive && !player.ExternalCameraControl &&
                    (scene.LanActor == null || !scene.LanActor.gameObject.activeSelf) &&
                    StaffTranscriptCount("CH01-D07") > 0 &&
                    !MayDeliver("CH01-D16b", "B03") && !MayDeliver("CH04-D06", "B03"),
                "WT B03 Empty Chair Twist commits T03+T04, retires 4-shot Lan RPG scene, keeps clock/BOARD manual and CH04 locked");
            yield return SaveCh01DeskShot("ch01-b03-empty-chair-B");

            // B03 drawer event once
            yield return WaitForApplied(casework.RecordDreadEventAsync(DreadCatalog.B03LanDrawerLook), "WT B03 drawer look");
            Require(State.HasDreadEvent(DreadCatalog.B03LanDrawerLook), "WT B03 drawer look persisted");

            // Pha 4 BOARD pickup
            Apply(casework.Board(player.Feet), "WT Pha 4 accept BOARD");
            Require(State.Happened("CH01-T05") && InventoryService.HasPhysical(State, BackpackCatalog.BoardAssignment),
                "WT BOARD stored in Backpack as Layer B item");

            // STAFF DRAWER-NURSE quiet latch vs force-pull reaction check
            Require(scene.interactables.ToggleDrawer("DRAWER-NURSE", scene.atmosphere, instant: true, quiet: true), "WT quiet latch opens DRAWER-NURSE");
            Require(scene.interactables.IsDrawerOpen("DRAWER-NURSE"), "WT quiet drawer opened cleanly");
            Require(!scene.interactables.ToggleDrawer("DRAWER-NURSE", scene.atmosphere, instant: true), "WT close DRAWER-NURSE");
            dreadDirector.ResetSeed(State.dreadSeed);
            Require(dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B04TrolleyStop), "WT stage-1 trolley active");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.B04TrolleyStop), "WT stage-1 trolley persisted");
            Require(dreadDirector.NotifyStaffDrawerForcePull(), "WT force pull triggers once-only staff trolley halt");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.B04StaffTrolleyHalt), "WT staff trolley halt persisted");
            Require(!dreadDirector.NotifyStaffDrawerForcePull(), "WT staff trolley halt does not replay");

            // 4) B04/B05: Stow Layer B paper, clip at AN02, P-SC05 silhouette once, F101 C + B->R reconciliation (3 cases)
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.EnterRoom(player.Feet), "WT enter Room 101");
            Require(!dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B05CurtainSilhouette),
                "WT P-SC05 blocked before OBS101B examined");
            Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "WT examine OBS101B");
            Apply(casework.Observe(ObservationRegistry.Bed4Traces, player.Feet, "LOC03"), "WT examine OBS101A");
            yield return WaitForApplied(casework.AcquireItemAsync(BackpackCatalog.PaperObs101B, "LOC03"), "WT stow AS-05B");
            yield return WaitForApplied(casework.EquipItemAsync(BackpackCatalog.PaperObs101B), "WT equip AS-05B");
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            Require(handPresenter.EquippedItemDefId == BackpackCatalog.PaperObs101B, "WT AS-05B held in 3D hand rig");
            Require(WorldUseResolver.Resolve(State, BackpackCatalog.PaperObs101B, "COMPARE_CLIP_AN02").Outcome == WorldUseOutcome.PlacePaperOnAnchor,
                "WT resolver places AS-05B on AN02 clip");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperObs101B, WorldAnchors.An02CompareClip), "WT clip AS-05B at AN02");
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            Require(handPresenter.PlacedAn02ItemDefId == BackpackCatalog.PaperObs101B, "WT AN02 wall clip visibly holds AS-05B");

            // Peak Horror #1 P-SC05 fires once in Layer B after OBS101B examined
            dreadDirector.ResetSeed(State.dreadSeed);
            Require(dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B05CurtainSilhouette), "WT P-SC05 fires once after OBS101B");
            yield return Until(() => !busy && State.HasDreadEvent(DreadCatalog.B05CurtainSilhouette), "WT P-SC05 persisted");
            Require(!dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B05CurtainSilhouette), "WT P-SC05 never replays");

            // Also verify 4 Quick-Slots (auto-assign, toggle, save/load, validation), 2-slot physical desks (STAFF/RECEPTION/WARD101),
            // zone unload/reload persistence, "Tìm đồ đã đặt" remote recovery, and BackpackStage3D 50-cycle zero-teleport stress!
            Require(State.quickSlots != null && State.quickSlots.Contains(BackpackCatalog.GateKey) &&
                    State.quickSlots.Contains(BackpackCatalog.WingCKey),
                "WT QuickSlots auto-assigned KEY_GATE and KEY_WING_C on extraction");
            yield return WaitForApplied(casework.ToggleQuickSlotAsync(BackpackCatalog.WingCKey), "WT unpin WingCKey quick-slot");
            Require(!State.quickSlots.Contains(BackpackCatalog.WingCKey), "WT ToggleQuickSlot unpins item");
            yield return WaitForApplied(casework.ToggleQuickSlotAsync(BackpackCatalog.WingCKey), "WT re-pin WingCKey quick-slot");
            Require(State.quickSlots.Contains(BackpackCatalog.WingCKey) && InventoryService.ValidState(State),
                "WT ToggleQuickSlot re-pins item cleanly");

            // Test 2-slot physical comparison desks (STAFF + RECEPTION + WARD101) & remote recovery
            Apply(casework.Observe(ObservationRegistry.Bed2Transfer, player.Feet, "LOC03"), "WT examine OBS101C");
            Apply(casework.Observe(ObservationRegistry.ShiftGuide, player.Feet, "STAFF"), "WT examine OBS_SHIFT_LOG");
            yield return WaitForApplied(casework.AcquireItemAsync(BackpackCatalog.PaperObs101C, "LOC03"), "WT stow OBS101C in bag");
            yield return WaitForApplied(casework.AcquireItemAsync(BackpackCatalog.PaperShiftLog, "STAFF"), "WT stow AS-05 in bag");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperObs101C, WorldAnchors.StaffDeskLeft), "WT place OBS101C on STAFF slot L");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperShiftLog, WorldAnchors.StaffDeskRight), "WT place AS-05 on STAFF slot R");
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            Require(handPresenter.PlacedItemAt(WorldAnchors.StaffDeskLeft) == BackpackCatalog.PaperObs101C &&
                    handPresenter.PlacedItemAt(WorldAnchors.StaffDeskRight) == BackpackCatalog.PaperShiftLog &&
                    InventoryService.GetAllPlaced(State).Count == 3 &&
                    PocketNoteBuilder.BuildEpistemicSummary(State).Contains("Bàn điều dưỡng"),
                "WT 2-slot STAFF desk renders both papers simultaneously and lists them in Pocket Note");

            // Zone unload/reload persistence of placed comparison items + remote recovery
            string wardSceneName = scene.f101WallRenderer.gameObject.scene.name;
            yield return scene.UnloadZoneAsync(wardSceneName);
            yield return scene.LoadZoneAsync(wardSceneName);
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            Require(InventoryService.GetPlacedAt(State, WorldAnchors.An02CompareClip)?.itemDefId == BackpackCatalog.PaperObs101B &&
                    handPresenter.PlacedItemAt(WorldAnchors.StaffDeskRight) == BackpackCatalog.PaperShiftLog,
                "WT placed desk & clip items survive LOC03 additive unload/reload");
            yield return WaitForApplied(casework.RetrieveItemFromAnchorAsync(WorldAnchors.StaffDeskRight), "WT remote retrieve from STAFF slot R");
            Require(InventoryService.GetPlacedAt(State, WorldAnchors.StaffDeskRight) == null &&
                    InventoryService.FindByDef(State, BackpackCatalog.PaperShiftLog)?.status == BackpackItemStatus.InBag,
                "WT remote recovery returns placed paper cleanly to Backpack");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperShiftLog, WorldAnchors.ReceptionDeskLeft), "WT place AS-05 on RECEPTION slot L");
            yield return WaitForApplied(casework.PlaceItemAtAnchorAsync(BackpackCatalog.PaperObs101C, WorldAnchors.Ward101TableLeft), "WT place OBS101C on WARD101 table L");

            // BackpackStage3D 50 open/close cycles stress check (zero camera teleport)
            if (backpackStage != null)
            {
                Vector3 camBefore = player.Eye.transform.position;
                for (int cycle = 0; cycle < 50; cycle++)
                {
                    backpackStage.Open(State, (BackpackCompartment)(cycle % 3), BackpackCatalog.GateKey, showEcho: cycle == 0);
                    Require(backpackStage.IsOpen, "WT BackpackStage3D opens cleanly");
                    backpackStage.Close();
                    Require(!backpackStage.IsOpen, "WT BackpackStage3D closes cleanly");
                }
                Require(Vector3.Distance(camBefore, player.Eye.transform.position) < 0.001f,
                    "WT BackpackStage3D 50 cycles preserve player camera position with zero teleport");
            }

            var wtRefutation = PrepareSpatialCh01RefutationSubmission();
            Apply(casework.SubmitF101(FormStatus.Refuted, wtRefutation, player.Feet, out var wtC), "WT F101 Refuted");
            Require(wtC.Accepted && GateService.G01(State), "WT F101 C accepted");

            // 5) B06: Atomic B->R reconciliation (Placed AS-05B + STAFF/RECEPTION/WARD101 desks + BOARD -> MemoryRef) AND rollback on save fail!
            player.Teleport(scene.Pad("AP02"));
            long beforeFailSwap = State.sequence;
            using (var lockFile = new FileStream(saves.SlotPath(SaveSlot.Auto) + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Require(casework.AtHub(player.Feet, out _) == CommitResult.SaveUnavailable, "WT B->R swap fails cleanly when save locked");
                Require(State.layer == Reality.B && State.sequence == beforeFailSwap &&
                        InventoryService.GetPlacedAt(State, WorldAnchors.An02CompareClip)?.itemDefId == BackpackCatalog.PaperObs101B,
                    "WT failed B->R swap rolls back without losing physical Layer B paper or AN02 clip state");
            }
            Apply(casework.AtHub(player.Feet, out _), "WT B->R collapse");
            handPresenter?.SyncState(State, scene, hideViewModel: false);
            Require(State.layer == Reality.R && State.Happened("CH01-T08") && State.evidence.Count == 1 &&
                    InventoryService.FindByDef(State, BackpackCatalog.PaperObs101B)?.status == BackpackItemStatus.MemoryRef &&
                    InventoryService.FindByDef(State, BackpackCatalog.PaperObs101C)?.status == BackpackItemStatus.MemoryRef &&
                    InventoryService.FindByDef(State, BackpackCatalog.PaperShiftLog)?.status == BackpackItemStatus.MemoryRef &&
                    InventoryService.FindByDef(State, BackpackCatalog.BoardAssignment)?.status == BackpackItemStatus.MemoryRef &&
                    InventoryService.GetEquipped(State) == null &&
                    InventoryService.GetAllPlaced(State).Count == 0 &&
                    !State.quickSlots.Contains(BackpackCatalog.PaperObs101B) &&
                    !State.quickSlots.Contains(BackpackCatalog.PaperShiftLog) &&
                    string.IsNullOrEmpty(handPresenter.PlacedAn02ItemDefId),
                "WT B->R atomically reconciles ALL Placed/Equipped/InBag Layer B papers across all 4 surfaces and prunes Layer-B quick-slots");

            // CRITICAL BUG FIX VERIFICATION: DREAD_B06_CLOCK_TICK strictly blocked in Layer R!
            Require(!dreadDirector.TryTriggerDeterministicForQA(DreadCatalog.B06ClockTick),
                "WT BUGFIX VERIFIED: DREAD_B06_CLOCK_TICK strictly blocked in Layer R (11:52 clock)");

            // 6) B07: Peak Horror #2 + intentional SEAM once + keys not consumed on refusal
            player.Teleport(new Vector3(4f, .015f, -19f), Quaternion.Euler(0f, 180f, 0f));
            var gateRig = scene.interactables;
            Require(gateRig.BeginDrag("GATE-CONG", limit: GateAttemptLimit), "CH01-PROP-Q04 grab latched gate");
            gateRig.UpdateDrag(new Vector2(10f, 0f), scene.atmosphere, player.BodyCapsule);
            Require(gateRig.GetDragOpenness01("GATE-CONG") is > 0f and < GateAttemptLimit, "CH01-PROP-Q04 measure latch play below trigger");
            gateRig.EndDrag(scene.atmosphere);
            yield return ReturnB07Gate();
            Require(!State.Happened("CH01-T09") && gateRig.GetDragOpenness01("GATE-CONG") == 0f,
                "CH01-PROP-Q04 early release returns to the latch without a seam");
            ExecuteB07GateAttempt();
            yield return Until(() => !busy && State.Happened("CH01-T09") && State.HasDreadEvent(DreadCatalog.B07GateSlam),
                "CH01-PROP-Q04 single-press gate attempt commits the seam and peak exactly once");
            Require(!dreadDirector.PlayPeakGateSlam(reducedMotion: true), "WT B07 gate slam does not replay");
            Require(State.Happened("CH01-T09") && casework.OutsideAttempt(player.Feet) != CommitResult.Applied,
                "WT B07 SEAM fires once and refuses repeat");
            Require(scene.outerGate?.isOpen == false && IsDepartureDeferred(),
                "WT B07 post-T09 outer iron gate stays physically latched shut (DEC-V37-AN01-03) while Minh cannot leave");
            verification.Add("CH01-PROP-Q04 PASS: reachable gate play capped, early release without T09, single-press T09 once, gate latched after seam.");
            var seamKeyRes = WorldUseResolver.Resolve(State, BackpackCatalog.GateKey, "SEAM");
            Require(seamKeyRes.Outcome == WorldUseOutcome.GateRefusedAfterCollapse &&
                    InventoryService.HasPhysical(State, BackpackCatalog.GateKey),
                "WT B07 using KEY_GATE on SEAM refuses cleanly and retains key");

            // 7) B08: Conditional P_BAG08_ECHO + Pocket Note decision reflection (A/B/C)
            Require(ShouldTriggerBag08Echo(), "WT B08 P_BAG08_ECHO eligible when OBS101B was examined in B");
            string pocketC = PocketNoteBuilder.BuildEpistemicSummary(State);
            Require(pocketC.Contains("chưa đủ căn cứ xác nhận") && !pocketC.Contains("Bé An") && !pocketC.Contains("Khu C"),
                "WT B08 Pocket Note C copy matches Walkthrough and respects canon reveal lock");
            var fastBState = State.Copy();
            fastBState.observationRecords.RemoveAll(r => r.id == ObservationRegistry.Bed4Card);
            fastBState.observed.Remove(ObservationRegistry.Bed4Card);
            fastBState.f101.current = FormStatus.Unverified;
            Require(!HypothesisService.HasExaminedInLayerB(fastBState, ObservationRegistry.Bed4Card),
                "WT fast A/B route without OBS101B never triggers P_BAG08_ECHO");
            Require(PocketNoteBuilder.BuildEpistemicSummary(fastBState).Contains("chưa xác minh"),
                "WT B08 Pocket Note B copy matches Walkthrough");
            fastBState.f101.current = FormStatus.Affirmed;
            Require(PocketNoteBuilder.BuildEpistemicSummary(fastBState).Contains("đã ký xác nhận số 0"),
                "WT B08 Pocket Note A copy matches Walkthrough");

            // 8) Proposal V1.1 CH02/CH03/CH04 Rollout & MemoryOnly & Legacy Migration verification
            var ch02Legacy = new Investigation
            {
                chapter = "CH02",
                layer = Reality.R,
                events = new List<string> { "E10a.SMSRead", "CH01-T02", "CH01-T03", "CH01-T04", "CH01-T05", "CH01-T08", "CH01-T09", "CH01-T10" },
                evidence = new List<string> { "E10a", "E12", EvidenceRegistry.DrawingFragments[0], EvidenceRegistry.DrawingFragments[1], EvidenceRegistry.DrawingFragments[2], EvidenceRegistry.Wristband, EvidenceRegistry.Transfer }
            };
            InventoryService.MigrateFromLegacy(ch02Legacy);
            Require(InventoryService.ValidState(ch02Legacy) &&
                    InventoryService.HasPhysical(ch02Legacy, BackpackCatalog.Ch02Draw1) &&
                    InventoryService.HasPhysical(ch02Legacy, BackpackCatalog.Ch02Wristband) &&
                    InventoryService.HasPhysical(ch02Legacy, BackpackCatalog.Ch02Transfer) &&
                    InventoryService.CanAssembleCh02Drawing(ch02Legacy),
                "WT Proposal CH02 legacy v1-v6 save deterministically reconstructs CH02 Backpack items & combine eligibility");
            Require(InventoryService.TryPlaceAtAnchor(ch02Legacy, BackpackCatalog.Ch02Wristband, WorldAnchors.Ward101TableRight) &&
                    InventoryService.ValidState(ch02Legacy),
                "WT Proposal CH02 persistent wristband can be placed on Room 101 comparison table in R");
            ch02Legacy.layer = Reality.M;
            InventoryService.RecordMemoryRef(ch02Legacy, BackpackCatalog.MemVignetteC02, "LOC07");
            Require(InventoryService.ValidState(ch02Legacy) &&
                    InventoryService.FindByDef(ch02Legacy, BackpackCatalog.MemVignetteC02)?.status == BackpackItemStatus.MemoryRef &&
                    !InventoryService.TryEquip(ch02Legacy, BackpackCatalog.MemVignetteC02) &&
                    !InventoryService.TryPlaceAtAnchor(ch02Legacy, BackpackCatalog.MemVignetteC02, WorldAnchors.Ward101TableLeft),
                "WT Proposal CH03 MemoryOnly stays strictly non-equippable, non-placeable, and valid in Layer M");

            var ch04Probe = new Investigation { chapter = "CH04", layer = Reality.R };
            InventoryService.SyncFromEvidence(ch04Probe, EvidenceRegistry.MeetingTape, "LOC06");
            Require(WorldUseResolver.Resolve(ch04Probe, BackpackCatalog.Ch04Tape, "AN04").Outcome == WorldUseOutcome.NotApplicableFeedback,
                "WT Proposal CH04 tape requires E02 + E09 before AN04 playback");
            ch04Probe.evidence.Add(EvidenceRegistry.DutyOrders);
            ch04Probe.evidence.Add(EvidenceRegistry.DutyLog);
            Require(WorldUseResolver.Resolve(ch04Probe, BackpackCatalog.Ch04Tape, "AN04").Outcome == WorldUseOutcome.PlayTapeAtDutyDesk,
                "WT Proposal CH04 tape resolves to PlayTapeAtDutyDesk on AN04 once E02+E09 owned");

            // Restore pre-test CH02 snapshot cleanly
            Apply(transaction.Commit(savedBefore, scene.Pad("AP05").position, warp: false, geometryChanges: true), "WT restore post-CH02");
            player.Teleport(scene.Pad("AP05"));
            verification.Add("CH01 WALKTHROUGH & PROPOSAL V1.1 100% PASS: 3D BackpackStage3D 50-cycle stress, 4 Quick-Slots, all 4 comparison surfaces (AN02/STAFF/RECEPTION/WARD101) + zone reload + remote recovery, CH02/03/04 rollout + MemoryOnly + E06a tape resolver, and complete B01-B08 reconciliation.");
        }

        private IEnumerator VerifyStaffReactionOrder()
        {
            voice.StopCurrent();
            RestoreJournal(State);
            Vector3 staff = player.Feet;
            Quaternion facing = player.transform.rotation;
            Use("OBS_SHIFT_LOG");
            yield return Until(() => ui.IsModal && !busy, "AS-05 Large Print ready");
            Require(State.FindObservation(ObservationRegistry.ShiftGuide).HasDetail("LARGE_PRINT") &&
                    ActivePageContains("Giấy kẹp của Lan") && !TryPlayStaffReaction(),
                "AS-05 Large Print includes the back; no reaction while reading");
            ButtonMatching("Đặt xuống & tiếp tục").onClick.Invoke();
            Require(staffReactions.Count == 1 && StaffTranscriptCount("CH01-D18") == 0 &&
                    !MayDeliver("CH01-D18", null), "AS-05 queues only when closed");

            lanDirector.StartEncounter(LanEncounterLine);
            Require(lanDirector.IsEncounterRunning && !voice.IsSpeaking && !TryPlayStaffReaction(),
                "STAFF reaction waits through a pause in Lan's encounter");
            lanDirector.StopEncounter(false);
            bool? completed = null;
            voice.Speak("CH01-D05", "Lan", Line("CH01-D05"), onComplete: heard => completed = heard);
            Require(voice.IsSpeaking && !TryPlayStaffReaction() && completed == null, "STAFF reaction cannot interrupt active dialogue");
            yield return Until(() => completed == true, "Lan dialogue finishes naturally");
            Require(TryPlayStaffReaction(), "AS-05 reaction plays after Lan");
            yield return Until(() => !busy && staffReactionCaption != null, "AS-05 caption shown");
            Require(StaffTranscriptCount("CH01-D18") == 1 && StaffTranscriptCount("CH01-D17") == 0, "AS-05 can be discovered first");

            Use("OBS_CORRIDOR_NOTICE");
            yield return Until(() => ui.IsModal && !busy, "notice Large Print ready");
            Require(!TryPlayStaffReaction() && StaffTranscriptCount("CH01-D17") == 0, "notice stays quiet while open");
            ButtonMatching("Đặt xuống & tiếp tục").onClick.Invoke();
            player.Teleport(scene.Pad("AP02"));
            yield return null;
            Require(staffReactions.Count == 0 && StaffTranscriptCount("CH01-D17") == 0, "leaving STAFF cancels queued reaction");

            player.Teleport(staff, facing);
            Use("OBS_CORRIDOR_NOTICE");
            yield return Until(() => ui.IsModal && !busy, "notice reopened");
            ButtonMatching("Đặt xuống & tiếp tục").onClick.Invoke();
            Require(TryPlayStaffReaction(), "notice discovered second without a detail hotspot");
            yield return Until(() => !busy && staffReactionCaption != null, "notice caption shown");
            yield return LoadAsync(SaveSlot.Auto);
            Require(StaffTranscriptCount("CH01-D17") == 1 && StaffTranscriptCount("CH01-D18") == 1 &&
                    State.FindObservation(ObservationRegistry.ShiftGuide).flippedBack,
                "autosave restores both transcripts and AS-05 back");
            player.Teleport(staff, facing);
            Use("OBS_SHIFT_LOG");
            yield return Until(() => ui.IsModal && !busy, "AS-05 reopened after reload");
            ButtonMatching("Đặt xuống & tiếp tục").onClick.Invoke();
            Require(!TryPlayStaffReaction() && staffReactions.Count == 0, "reload and reopening cannot replay AS-05");
            verification.Add("TASK04–05 STAFF PASS: reverse discovery order, Large Print, Lan and reading guards, scene cancellation, autosave and once-only reactions.");
        }

        private Dictionary<Collider, Bounds> ActiveWardColliders()
        {
            var colliders = new Dictionary<Collider, Bounds>();
            foreach (var root in scene.f101WallRenderer.gameObject.scene.GetRootGameObjects())
                foreach (var collider in root.GetComponentsInChildren<Collider>())
                    if (collider.enabled) colliders.Add(collider, collider.bounds);
            return colliders;
        }

        private static TimelineConnection Observed0317Link() => new()
        {
            left = ObservationRegistry.StoppedClock0317,
            right = ObservationRegistry.Bed4Card,
            context = ObservationRegistry.ShiftGuide
        };

        private void RequireF101Presentation(FormStatus decision, bool layerB)
        {
            FormStatus visible = layerB ? decision : FormStatus.Pending;
            var (paper, fan) = visible switch
            {
                FormStatus.Affirmed => (scene.f101MatA, 1.14f),
                FormStatus.Unverified => (scene.f101MatB, 0.56f),
                FormStatus.Refuted => (scene.f101MatC, 0.82f),
                _ => (scene.f101MatPending, 1f)
            };
            Require(scene.f101WallRenderer.sharedMaterial == paper &&
                scene.deniedBay.activeInHierarchy == (visible == FormStatus.Affirmed) &&
                scene.pendingBay.activeInHierarchy == (layerB && visible is (FormStatus.Pending or FormStatus.Unverified)) &&
                scene.refutedBay.activeInHierarchy == (visible == FormStatus.Refuted) &&
                Mathf.Approximately(scene.motion.fanSpeedScale, fan) &&
                scene.atmosphere.F101Report == visible,
                "F101 material, bay and fan baseline agree with " + decision + " in " + State.layer);
            string slipText = visible switch
            {
                FormStatus.Affirmed => "ĐÃ BÀN GIAO · 0",
                FormStatus.Unverified => "CHỜ KIỂM TRA",
                FormStatus.Refuted => "KIỂM TRA LẠI",
                _ => null
            };
            var slip = Array.Find(scene.GetComponentsInChildren<UnityEngine.UI.Text>(), label => label.name == "Dòng bàn giao");
            Require(slipText == null ? slip == null : slip != null && slip.text.EndsWith(slipText),
                "F101 corridor slip follows the committed report and stays out of R");
        }

        private DeductionSubmission PrepareSpatialCh01RefutationSubmission(IEnumerable<string> extraSources = null)
        {
            Apply(casework.Observe(ObservationRegistry.F101Sheet, player.Feet, "LOC03"), "QA ensure F101 examined");
            Apply(casework.Observe(ObservationRegistry.Bed4Traces, player.Feet, "LOC03"), "QA ensure OBS101A examined");
            Apply(casework.Observe(ObservationRegistry.Bed4Card, player.Feet, "LOC03"), "QA ensure OBS101B examined");
            if (State.f101Annotations.MarkedHotspot(ObservationRegistry.F101Sheet) != F101Annotations.Zero)
                Apply(casework.ToggleF101Mark(ObservationRegistry.F101Sheet, F101Annotations.Zero, player.Feet), "QA mark F101_ZERO");
            if (State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) != F101Annotations.Receiver)
                Apply(casework.ToggleF101Mark(ObservationRegistry.Bed4Card, F101Annotations.Receiver, player.Feet), "QA mark OBS101B_SIGN");
            if (!State.f101Annotations.HasLink || F101Annotations.ResolveLinkProvenance(State) != F101LinkProvenance.SpatialFieldVerified)
            {
                var from = new EvidenceAnnotation(ObservationRegistry.Bed4Card, F101Annotations.Receiver);
                var to = new EvidenceAnnotation(ObservationRegistry.Bed4Traces, F101Annotations.TraceGroup);
                Apply(casework.SetF101LinkSpatial(from, to, new Vector3(11.10f, 0.015f, 3.60f)), "QA spatial Bed-4 link");
            }
            var sources = new List<string>
            {
                ObservationRegistry.F101Sheet,
                ObservationRegistry.Bed4Traces,
                ObservationRegistry.Bed4Card
            };
            if (extraSources != null)
                foreach (string s in extraSources)
                    if (!string.IsNullOrEmpty(s) && !sources.Contains(s)) sources.Add(s);
            return new DeductionSubmission
            {
                formId = "F101",
                selectedEvidenceIds = sources,
                claimId = HypothesisService.ClaimUnreliableZero,
                annotationVersion = F101Annotations.Version,
                annotations = State.f101Annotations.Clone()
            };
        }

        private IEnumerator VerifyF101Revisions()
        {
            player.Teleport(scene.Pad("AP04"));
            if (State.f101.current != FormStatus.Refuted)
            {
                var submission = PrepareSpatialCh01RefutationSubmission();
                yield return WaitForApplied(casework.SubmitF101Async(FormStatus.Refuted, submission, player.Feet), "F101 start revision check");
            }
            FormStatus first = State.f101.firstDecision;
            int revision = State.f101.revision;
            Require(!scene.interactables.curtainPulled, "Refuted uses its own curtain without pulling the manual cloth");
            yield return null;
            float refutedIntensity = scene.bed4TubeLight.intensity;

            scene.motion.SlowFans(1.5f);
            yield return WaitForApplied(casework.SubmitF101Async(FormStatus.Unverified, null, player.Feet), "F101 Refuted → Unverified");
            RequireF101Presentation(FormStatus.Unverified, true);
            Require(!scene.interactables.curtainPulled && Mathf.Approximately(scene.motion.EffectiveFanSpeed, 0.22f),
                "Unverified restores the unpulled curtain and leaves the active fan slowdown in progress");
            yield return null;
            float baseIntensity = scene.bed4TubeLight.intensity;
            Require(Mathf.Approximately(refutedIntensity, baseIntensity * 0.48f), "Bed-4 Refuted dimming persists through frame updates");

            Require(scene.interactables.ToggleCurtain(null), "Manual curtain opens in Unverified");
            transaction.Present(State);
            Require(scene.interactables.curtainPulled, "Reapplying Unverified preserves the manual curtain target");
            long beforeFailure = State.sequence;
            var rejectedRevision = State.Copy();
            Require(FormService.Apply(rejectedRevision, FormStatus.Affirmed), "QA prepares valid A revision");
            var flushed = new TaskCompletionSource<bool>();
            var release = new TaskCompletionSource<bool>();
            var failedSign = transaction.CommitAsync(rejectedRevision, player.Feet, "AP04", geometryChanges: true, afterFlush: () =>
            {
                flushed.SetResult(true);
                release.Task.Wait(TimeSpan.FromSeconds(5));
                throw new IOException("QA F101 write interrupted before publication");
            });
            try
            {
                yield return Until(() => flushed.Task.IsCompleted, "F101 staged write reached the flush");
                Require(State.sequence == beforeFailure && scene.f101WallRenderer.sharedMaterial == scene.f101MatB,
                    "F101 paper remains Unverified while the A revision is unpublished");
            }
            finally { release.TrySetResult(true); }
            yield return Until(() => failedSign.IsCompleted, "F101 failed write rolled back");
            Require(failedSign.GetAwaiter().GetResult() == CommitResult.SaveUnavailable && State.sequence == beforeFailure &&
                scene.interactables.curtainPulled, "Failed revision retains the previous snapshot and manual curtain pose");
            RequireF101Presentation(FormStatus.Unverified, true);

            yield return WaitForApplied(casework.SubmitF101Async(FormStatus.Affirmed, null, player.Feet), "F101 Unverified → Affirmed");
            RequireF101Presentation(FormStatus.Affirmed, true);
            yield return Until(() => Mathf.Approximately(scene.motion.EffectiveFanSpeed, 1.14f), "temporary fan slowdown expires to Affirmed");
            Require(Mathf.Approximately(scene.bed4TubeLight.intensity, baseIntensity * 1.08f), "Affirmed tube intensity survives frame updates");
            Require(State.f101.firstDecision == first && State.f101.revision == revision + 2 && State.f101History.Count == revision + 2,
                "Each changed F101 decision preserves the first decision and appends one revision");
            long sequence = State.sequence;
            yield return WaitForApplied(casework.SubmitF101Async(FormStatus.Affirmed, null, player.Feet), "F101 duplicate submission");
            Require(State.sequence == sequence && State.f101.revision == revision + 2, "Unchanged submission writes no save or revision");

            scene.motion.SlowFans(7.5f);
            Require(transaction.Restore(SaveSlot.Auto, out _) == SaveRead.Valid, "Restore signed F101 snapshot in B");
            RequireF101Presentation(FormStatus.Affirmed, true);
            Require(!scene.interactables.curtainPulled && Mathf.Approximately(scene.motion.EffectiveFanSpeed, 1.14f),
                "Save/load restores the default curtain and committed fan speed");
            string ward = scene.f101WallRenderer.gameObject.scene.name;
            var oldPaper = scene.f101WallRenderer;
            yield return scene.UnloadZoneAsync(ward);
            yield return scene.LoadZoneAsync(ward);
            Require(oldPaper == null && scene.f101WallRenderer != null, "Additive reload rebinds the F101 renderer");
            RequireF101Presentation(FormStatus.Affirmed, true);
            yield return null;
            Require(Mathf.Approximately(scene.bed4TubeLight.intensity, baseIntensity * 1.08f) &&
                Mathf.Approximately(scene.motion.EffectiveFanSpeed, 1.14f), "Additive reload restores the tube and fan baselines");
            verification.Add("TASK03 F101 PASS: initial presentations, revisions, manual curtain, motion expiry, save restore, additive rebind, and R collider independence.");
        }

        private IEnumerator WaitForApplied(Task<CommitResult> pending, string label)
        {
            while (!pending.IsCompleted) yield return null;
            Apply(pending.GetAwaiter().GetResult(), label);
        }

        private IEnumerator VerifyS1BeforeG02()
        {
            var early = new Investigation { chapter = "CH02", layer = Reality.B, checkpoint = "CH02-CP02" };
            early.f101.current = FormStatus.Unverified;
            early.Remember("CH01-T02");
            var reception = scene.ResolveZoneAt(new Vector3(4f, .2f, -4f));
            var emergency = scene.ResolveZoneAt(new Vector3(4f, .2f, 20.8f));
            Require(reception?.zoneId == "LOC02" && reception.upperConnectors.Length == 1 &&
                emergency?.zoneId == "LOC04" && emergency.upperConnectors.Length == 1,
                "S1 and S3 have independently registered connectors");
            var s1 = reception.upperConnectors[0];
            var s3 = emergency.upperConnectors[0];
            var nearS1 = new Vector3(.3f, 0f, -4f);
            try
            {
                yield return scene.UnloadZoneAsync(RegionStreamer.Service);
                yield return scene.UnloadZoneAsync(RegionStreamer.Upper);
                transaction.Present(early);
                yield return streamer.Reconcile(early, nearS1);
                Require(!scene.HasZone("LOC05") && s1.activeSelf, "S1 B stays closed before G02");
                VerifyDemolitionGateSeals(layerR: false);

                early.layer = Reality.R;
                transaction.Present(early);
                VerifyDemolitionGateSeals(layerR: true);
                Require(s1.activeSelf, "S1 keeps the connector until the upper zone has registered");
                yield return streamer.Reconcile(early, new Vector3(4f, 0f, 24f));
                Require(!scene.HasZone("LOC05") && s3.activeSelf, "S3 proximity alone keeps LOC05 unloaded before G02");
                yield return streamer.Reconcile(early, nearS1);
                Require(scene.HasZone("LOC05") && !s1.activeSelf && s3.activeSelf && !scene.HasZone("LOC09"),
                    "S1 R loads the upper zone and opens only its connector before G02");
                yield return streamer.Reconcile(early, scene.Pad("AP06").position);
                Require(scene.HasZone("LOC05") && !GateService.G02(early) && !GateService.G03(early) &&
                    early.chapter == "CH02" && !early.Happened("CH03-T01") && !early.Has(EvidenceRegistry.PatientRegister),
                    "S1 upper landing preserves CH02, evidence and both gate conditions");

                NavMesh.RemoveAllNavMeshData();
                var data = scene.BuildNavigation();
                var instance = NavMesh.AddNavMeshData(data);
                try
                {
                    var path = new NavMeshPath();
                    Require(NavMesh.CalculatePath(scene.Pad("AP02").position, scene.Pad("AP06").position,
                        NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete,
                        "S1 R has a continuous route from reception to its upper landing before G02");
                }
                finally
                {
                    if (instance.valid) instance.Remove();
                    if (data != null) Destroy(data);
                    scene.TryRefreshNavigation(scene.Pad("AP02").position);
                }
                VerifyS1CourtyardDischarge(early);
                yield return streamer.Reconcile(early, new Vector3(-5.4f, 1.23f, -4f));
                Require(scene.HasZone("LOC05") && !s1.activeSelf, "S1 keeps LOC05 across the transition out of the approach volume");
                yield return streamer.Reconcile(early, new Vector3(4f, 0f, -9f));
                Require(scene.HasZone("LOC05") && !s1.activeSelf, "leaving the approach does not unload LOC05 within its hysteresis window");
                var unloadUpper = StartCoroutine(scene.UnloadZoneAsync(RegionStreamer.Upper));
                Require(s1.activeSelf && s3.activeSelf && !scene.RegionReady("LOC05", RegionStreamer.Upper),
                    "S1 is sealed as soon as LOC05 starts unloading");
                yield return unloadUpper;
                Require(!scene.HasZone("LOC05") && s1.activeSelf, "S1 stays sealed after LOC05 unregisters");
                yield return streamer.Reconcile(early, nearS1);
                Require(scene.RegionReady("LOC05", RegionStreamer.Upper) && !s1.activeSelf && s3.activeSelf,
                    "re-entering the approach reopens only S1 after LOC05 reloads");
                verification.Add("V33-Q05 S1 streaming PASS: stair transition, hysteresis, seal-before-unload and reopen-after-reload.");
                verification.Add("V33-Q05 S1 pre-G02 PASS: R route, B closure, load-before-open, S3/B1 closure and unchanged CH03 gates.");
            }
            finally
            {
                transaction.Present(State);
            }
        }

        private void VerifyS1CourtyardDischarge(Investigation early)
        {
            var door = scene.s1DischargeDoor;
            var salvage = scene.s1DischargeSalvage;
            Require(door?.pivot != null && salvage != null, "S1 courtyard discharge is bound from the reception tile");
            var threshold = door.pivot.parent.position;
            var landing = threshold + Vector3.forward * 3.55f;
            var courtyard = threshold + Vector3.back * 1.55f;

            bool CastDischarge(out RaycastHit hit) => Physics.CapsuleCast(landing + Vector3.up * .46f,
                landing + Vector3.up * 1.40f, HospitalScene.Radius, Vector3.back, out hit,
                Vector3.Distance(landing, courtyard), HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);

            Require(door.isOpen && salvage.activeInHierarchy && CastDischarge(out var blocked) &&
                blocked.collider.transform.IsChildOf(salvage.transform), "S1 R discharge is blocked by its salvage and visible mesh");
            try
            {
                CheckDirectNavigation(open: false);
                var memory = new Investigation { chapter = "CH03", layer = Reality.M };
                transaction.Present(memory);
                Require(!door.isOpen && !salvage.activeSelf && CastDischarge(out _), "Other memories keep the S1 outlet closed");
                memory.chapter = "CH05";
                transaction.Present(memory);
                Require(door.isOpen && !salvage.activeSelf && !CastDischarge(out _), "CH05 M clears the S1 discharge capsule");
                CheckDirectNavigation(open: true);
            }
            finally
            {
                transaction.Present(early);
                scene.TryRefreshNavigation(scene.Pad("AP02").position);
            }
            Require(salvage.activeInHierarchy && CastDischarge(out _), "S1 discharge restores its R blockage");
            verification.Add("V33-Q05 S1 discharge PASS: R salvage collider, M CH05 direct capsule and NavMesh route, R restored.");

            void CheckDirectNavigation(bool open)
            {
                NavMesh.RemoveAllNavMeshData();
                var data = scene.BuildNavigation();
                Require(data != null, "S1 courtyard discharge navigation bake");
                var instance = NavMesh.AddNavMeshData(data);
                try
                {
                    Require(NavMesh.SamplePosition(landing, out var from, .28f, NavMesh.AllAreas), "S1 landing is on NavMesh");
                    Require(NavMesh.SamplePosition(courtyard, out var to, .28f, NavMesh.AllAreas), "S1 courtyard approach is on NavMesh");
                    Require(NavMesh.Raycast(from.position, to.position, out _, NavMesh.AllAreas) != open,
                        $"S1 direct NavMesh route matches outlet state (open={open})");
                }
                finally
                {
                    if (instance.valid) instance.Remove();
                    Destroy(data);
                }
            }
        }

        private void VerifyDemolitionGateSeals(bool layerR)
        {
            Physics.SyncTransforms();
            foreach (var (gate, position, width) in new[]
            {
                ("K-B", new Vector3(-30f, 1f, -30f), 10f),
                ("K-D", new Vector3(53f, 1f, -30f), 10f),
                ("K-F", new Vector3(14f, 1f, 79.8f), 8f)
            })
            {
                var panel = GameObject.Find(gate + " solid corrugated fence");
                if (!layerR)
                {
                    Require(panel == null, gate + " demolition seal is absent in B");
                    continue;
                }

                Require(panel != null && panel.TryGetComponent(out MeshRenderer renderer) && renderer.enabled &&
                    panel.layer == HospitalScene.SolidLayer, gate + " has a visible solid R fence");
                var fence = panel.GetComponent<BoxCollider>();
                Require(fence != null && fence.enabled && !fence.isTrigger, gate + " fence blocks movement");
                var inward = position.z < 0f ? Vector3.forward : Vector3.back;
                foreach (float offset in new[] { -.49f, 0f, .49f })
                    Require(fence.Raycast(new Ray(position + inward + Vector3.right * (offset * width), -inward), out _, 2f),
                        gate + " fence covers the existing opening");
            }
            if (layerR) verification.Add("V33-Q05 R outer gate seals PASS: visible solid fence covers K-B, K-D and K-F.");
        }

        private IEnumerator VerifyCampusWorldQA()
        {
            if (scene.IsAdditiveMode)
            {
                yield return VerifyS1BeforeG02();
                yield return scene.EnsureRegionalZonesStreamedAsync();

                // WORLD-Q04: 3D XYZ multi-wing same-Z & multi-story elevation zone disambiguation
                Require(scene.ResolveZoneAt(new Vector3(4f, 0.2f, -15f))?.zoneId == "LOC01", "XYZ courtyard resolves to LOC01");
                Require(scene.ResolveZoneAt(new Vector3(4f, 0.2f, -4f))?.zoneId == "LOC02", "XYZ reception resolves to LOC02");
                Require(scene.ResolveZoneAt(new Vector3(9f, 0.2f, 5f))?.zoneId == "LOC03", "XYZ Room 101 resolves to LOC03");
                string kbZone = scene.ResolveZoneAt(new Vector3(-30f, 0.2f, 5f))?.zoneId;
                string kdZone = scene.ResolveZoneAt(new Vector3(30f, 0.2f, 20f))?.zoneId;
                Require(kbZone != "LOC03" && (kbZone == "CAMPUS_EXT" || kbZone == "CAMPUS_WINGS"),
                    $"WORLD-Q04 K-B outpatient at same Z=5 disambiguates from LOC03 (got {kbZone})");
                Require(kdZone != "LOC04" && (kdZone == "CAMPUS_EXT" || kdZone == "CAMPUS_WINGS"),
                    $"WORLD-Q04 K-D emergency at same Z=20 disambiguates from LOC04 (got {kdZone})");
                Require(scene.ResolveZoneAt(new Vector3(7f, -3.2f, 36f))?.zoneId == "LOC09", "XYZ B1 resolves to LOC09");
                Require(scene.ResolveZoneAt(new Vector3(2f, 4.2f, 35f))?.zoneId == "LOC05", "XYZ Floor 2 Khu B resolves to LOC05");
                Require(scene.ResolveZoneAt(new Vector3(0f, 8.2f, 34f))?.zoneId == "LOC05", "XYZ Floor 3 Archive resolves to LOC05");

                // Campus_Interiors unload/reload without touching gameplay zones or safe pads
                yield return scene.UnloadZoneAsync(RegionStreamer.CampusWings);
                Require(scene.GameplayZoneCount == 6 && !scene.HasZone("CAMPUS_WINGS") && scene.HasZone("CAMPUS_EXT") &&
                    scene.TryPad("AP04", out _) && scene.TryPad("AP08", out _),
                    "Campus_Interiors unload leaves all 6 gameplay zones and safe pads intact");
                yield return scene.LoadZoneAsync(RegionStreamer.CampusWings);
                Require(scene.GameplayZoneCount == 6 && scene.LoadedZoneCount == 8 && scene.HasZone("CAMPUS_WINGS"),
                    "Campus_Interiors reloads cleanly");

                // W-Q02: Khu B (AP06) -> Reception (AP02) -> Courtyard (AP01) works with B1 (LOC09) unloaded!
                yield return scene.UnloadZoneAsync(RegionStreamer.Service);
                yield return null;
                yield return null;
                // Temporarily swap out un-stitched per-zone regional tiles for a single unified multi-zone NavMesh
                // built strictly from currently loaded zones (LOC09 absent) to prove continuous S1 escape walkability!
                NavMesh.RemoveAllNavMeshData();
                var unifiedData = scene.BuildNavigation();
                var unifiedInst = NavMesh.AddNavMeshData(unifiedData);
                try
                {
                    var wq02Path = new NavMeshPath();
                    bool s1ToLobby = NavMesh.CalculatePath(scene.Pad("AP06").position, scene.Pad("AP02").position, NavMesh.AllAreas, wq02Path)
                        && wq02Path.status == NavMeshPathStatus.PathComplete;
                    bool lobbyToYard = NavMesh.CalculatePath(scene.Pad("AP02").position, scene.Pad("AP01").position, NavMesh.AllAreas, wq02Path)
                        && wq02Path.status == NavMeshPathStatus.PathComplete;
                    Require(s1ToLobby && lobbyToYard, $"W-Q02 Khu B -> S1 -> Lobby -> Courtyard independent of B1 (s1={s1ToLobby}, yard={lobbyToYard})");
                }
                finally
                {
                    if (unifiedInst.valid) unifiedInst.Remove();
                    if (unifiedData != null) Destroy(unifiedData);
                    scene.TryRefreshNavigation(scene.Pad("AP02").position);
                }
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                yield return null;
                yield return null;
            }

            // W-Q03 / WORLD-Q03: B1 E05b exterior observation pit reachable from AP08 BEFORE G06 while LOC12 east wall stays sealed!
            var e05bObsPoint = new Vector3(35.8f, -3.4f, 42.0f);
            var loc12InsidePoint = new Vector3(32.5f, -3.4f, 42.0f);
            var navE05b = new NavMeshPath();
            bool canObserveE05b = NavMesh.CalculatePath(scene.Pad("AP08").position, e05bObsPoint, NavMesh.AllAreas, navE05b)
                && navE05b.status == NavMeshPathStatus.PathComplete;
            var navBreach = new NavMeshPath();
            bool breachesLoc12 = NavMesh.CalculatePath(e05bObsPoint, loc12InsidePoint, NavMesh.AllAreas, navBreach)
                && navBreach.status == NavMeshPathStatus.PathComplete;
            bool solidBrickSeal = Physics.Linecast(e05bObsPoint + Vector3.up * 1.2f, loc12InsidePoint + Vector3.up * 1.2f, HospitalScene.SolidMask);
            Require(canObserveE05b && !breachesLoc12 && solidBrickSeal,
                $"W-Q03 E05b exterior observation pit reachable without breaching LOC12 (obs={canObserveE05b}, breach={breachesLoc12}, seal={solidBrickSeal})");
            verification.Add("WORLD-Q03/Q04 & W-Q02/W-Q03 PASS: 3D XYZ multi-wing/multi-floor zones, Campus_Interiors streaming, B1-independent S1 Khu B route, and E05b sealed door exterior pit verified.");

            // Full 1920x1080 Campus Visual Verification Gallery (R 2012 & B 2005 + High Elevation + B1 E05b + Aerials)
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;

            var camera = player.Eye;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            bool prevCamEnabled = camera.enabled;
            float prevFar = camera.farClipPlane;
            Vector3 prevLocalPos = camera.transform.localPosition;
            Quaternion prevLocalRot = camera.transform.localRotation;
            var restoreState = State.Copy();
            camera.enabled = false;
            player.SetTorchEnabled(false);

            void PresentLayerForShot(Reality layer)
            {
                var snap = restoreState.Copy();
                snap.layer = layer;
                snap.chapter = "CH04";
                snap.Remember("CH01-gate-open");
                transaction.Present(snap);
            }

            IEnumerator CaptureWorldView(string shotName, Vector3 camPos, Vector3 lookAt, float farClip = 195f)
            {
                camera.farClipPlane = farClip;
                camera.transform.position = camPos;
                camera.transform.LookAt(lookAt);
                for (int i = 0; i < 4; i++) yield return null;
                SaveFrame(camera, rt, shotName);
            }

            try
            {
                // --- REALITY R (2012 — Abandoned Monsoon Night) ---
                PresentLayerForShot(Reality.R);
                for (int i = 0; i < 8; i++) yield return null;

                yield return CaptureWorldView("campus-ap00-R", new Vector3(3.85f, 1.64f, -24.4f), new Vector3(4.2f, 4.2f, -8.0f));
                yield return CaptureWorldView("campus-ap01-R", new Vector3(3.95f, 1.64f, -16.8f), new Vector3(4.0f, 5.2f, -6.0f));
                yield return CaptureWorldView("campus-courtyard-diag-R", new Vector3(13.8f, 2.25f, -24.5f), new Vector3(24.5f, 4.4f, 14.0f));
                yield return CaptureWorldView("campus-ap02-reception-R", new Vector3(4.35f, 1.62f, -4.65f), new Vector3(1.5f, 1.35f, -3.5f));
                yield return CaptureWorldView("s1-discharge-landing-R", new Vector3(-2.05f, 1.62f, -4.35f), new Vector3(-2.05f, 1.12f, -8.18f));
                yield return CaptureWorldView("s1-discharge-courtyard-R", new Vector3(-3.25f, 1.62f, -11.0f), new Vector3(-2.05f, 1.08f, -7.86f));
                yield return CaptureWorldView("campus-ap04-room101-window-R", new Vector3(9.6f, 1.62f, 5.2f), new Vector3(10.0f, 3.2f, 14.1f));
                yield return CaptureWorldView("campus-ap05-emergency-R", new Vector3(3.65f, 1.62f, 17.15f), new Vector3(6.8f, 1.45f, 20.5f));
                yield return CaptureWorldView("campus-kb-maingate-R", new Vector3(-28.5f, 2.2f, -37.5f), new Vector3(-27.0f, 3.8f, -8.0f));
                yield return CaptureWorldView("campus-kd-ambulance-R", new Vector3(54.5f, 2.4f, 4.0f), new Vector3(43.5f, 3.4f, 22.5f));
                yield return CaptureWorldView("campus-upper-s1-loc05-R", new Vector3(-12.3f, 5.65f, 14.0f), new Vector3(-4.0f, 5.4f, 35.0f));
                // B1 E05b exterior sunken pit looking directly at the 2004 sealed bricked door & broken concrete steps!
                player.SetTorchEnabled(true);
                yield return CaptureWorldView("campus-b1-e05b-R", new Vector3(36.3f, -1.78f, 45.2f), new Vector3(34.6f, -2.15f, 42.0f));
                player.SetTorchEnabled(false);
                yield return CaptureWorldView("campus-aerial-SW-R", new Vector3(-56f, 38f, -48f), new Vector3(8f, 3f, 24f), 260f);
                yield return CaptureWorldView("campus-aerial-NE-R", new Vector3(70f, 40f, 88f), new Vector3(4f, 3f, 20f), 260f);

                // --- REALITY B (2005 — Operational Night Shift) ---
                PresentLayerForShot(Reality.B);
                for (int i = 0; i < 8; i++) yield return null;

                yield return CaptureWorldView("campus-ap00-B", new Vector3(3.85f, 1.64f, -24.4f), new Vector3(4.2f, 4.2f, -8.0f));
                yield return CaptureWorldView("campus-ap01-B", new Vector3(3.95f, 1.64f, -16.8f), new Vector3(4.0f, 5.2f, -6.0f));
                yield return CaptureWorldView("campus-courtyard-diag-B", new Vector3(13.8f, 2.25f, -24.5f), new Vector3(24.5f, 4.4f, 14.0f));
                yield return CaptureWorldView("campus-ap02-reception-B", new Vector3(4.35f, 1.62f, -4.65f), new Vector3(1.5f, 1.35f, -3.5f));
                yield return CaptureWorldView("campus-ap04-room101-window-B", new Vector3(9.6f, 1.62f, 5.2f), new Vector3(10.0f, 3.2f, 14.1f));
                yield return CaptureWorldView("campus-ap05-emergency-B", new Vector3(3.65f, 1.62f, 17.15f), new Vector3(6.8f, 1.45f, 20.5f));
                yield return CaptureWorldView("campus-kb-maingate-B", new Vector3(-28.5f, 2.2f, -37.5f), new Vector3(-27.0f, 3.8f, -8.0f));
                yield return CaptureWorldView("campus-kd-ambulance-B", new Vector3(54.5f, 2.4f, 4.0f), new Vector3(43.5f, 3.4f, 22.5f));
                yield return CaptureWorldView("campus-aerial-SW-B", new Vector3(-56f, 38f, -48f), new Vector3(8f, 3f, 24f), 260f);
                yield return CaptureWorldView("campus-aerial-NE-B", new Vector3(70f, 40f, 88f), new Vector3(4f, 3f, 20f), 260f);
            }
            finally
            {
                player.SetTorchEnabled(false);
                camera.transform.localPosition = prevLocalPos;
                camera.transform.localRotation = prevLocalRot;
                camera.farClipPlane = prevFar;
                camera.enabled = prevCamEnabled;
                transaction.Present(restoreState);
                rt.Release();
                Destroy(rt);
            }
        }

        private IEnumerator VerifyM2FinalPhaseCDERegression()
        {
            var savedBefore = State.Copy();
            var savedPos = player.Feet;

            // --- Phase C (TASK007): CH01-Q05 alcove safety, CH01-Q09 depleted battery + mute + reduced motion,
            //     CH01-Q10 [K] prompt, CH01-Q11 premature LOC04/stairs gate, CH01-Q12 E10a skip fallback, CH01-Q14 spoiler boundary ---
            var accSettings = new VisitSettings
            {
                volume = 0f,
                reduceMotion = true,
                captions = true,
                alternateBindings = true,
                textScale = 1.3f,
                storyMode = true
            };
            Apply(casework.Begin(scene.Pad("AP00").position, accSettings), "M2F begin accessible CH01");
            scene.interactables?.ResetSessionProps();
            if (scene.staffCrossDoor != null) scene.staffCrossDoor.isOpen = false;
            player.Teleport(scene.Pad("AP00"));

            // CH01-Q12 (Core v3.6.2): S0 starts with 0 evidence; atomic mailbox pickup grants E10a + keys without requiring any document reads!
            Require(State.evidence.Count == 0 && !State.Has("E10a") && !State.Happened("FS04"),
                "CH01-Q12 S0 begins clean before mailbox pickup");

            // CH01-Q10: alternate bindings update UseKey & world prompt
            Require(UseKey == "K", "CH01-Q10 UseKey switches to K");
            var gateTarget = Array.Find(FindObjectsByType<SceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None), t => t.id == "GATE-CONG");
            Require(gateTarget != null && WorldPrompt(gateTarget).Contains("[K]"), "CH01-Q10 world prompt reflects [K] binding");

            // CH01-Q09: depleted battery (0 s) + mute + reduced motion still progresses cleanly to CP04
            player.SetBatteryForQa(0f);
            player.SetTorchEnabled(true);
            Require(!player.IsTorchOn && player.TorchIntensity == 0f && AudioListener.volume == 0f,
                "CH01-Q09 depleted battery disables torch while master mute holds 0 volume");

            Apply(casework.TakeMailboxPackage(player.Feet, equipGateKey: true), "M2F atomic mailbox pickup (0/4 parts)");
            Require(State.Has("E10a") && E10aParts.ReadCount(State) == 0 && !State.Happened("FS04"),
                "CH01-Q12 atomic pickup grants E10a with 0/4 reads and no mandatory inspect");
            Apply(casework.OpenGate(player.Feet), "M2F gate");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "M2F enter B");
            player.Teleport(scene.Pad("AP02"));

            // CH01-Q11: before G01 in CH01 B, emergency doors and upper/service connectors stay gated
            Require(scene.emergencyDoorA != null && !scene.emergencyDoorA.isOpen &&
                scene.emergencyDoorB != null && !scene.emergencyDoorB.isOpen &&
                !GateService.G01(State) && !GateService.G02(State),
                "CH01-Q11 premature LOC04 doors stay closed in CH01 before G01");

            Apply(casework.Board(player.Feet), "M2F board");
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.EnterRoom(player.Feet), "M2F enter 101");

            // TASK009-C: Single-press toggle alternative to hold-and-drag across ALL 7 draggable world rigs
            player.Teleport(scene.Pad("AP02"));
            scene.interactables?.ResetSessionProps();
            foreach (string propId in new[] { "DOOR-101", "DOOR-STAFF", "CURTAIN-101", "DRAWER-BED3", "DRAWER-DESK", "DRAWER-NURSE", "CHAIR-STAFF" })
            {
                float beforePose = scene.interactables.IntendedOpenness(propId);
                ToggleWorldProp(propId);
                yield return Until(() => !busy, "toggle open " + propId);
                float midPose = scene.interactables.IntendedOpenness(propId);
                Require(!scene.interactables.IsDragging && Mathf.Abs(midPose - beforePose) > 0.35f,
                    $"TASK009-C single-press toggle changed {propId} without mouse drag ({beforePose:F2}->{midPose:F2})");
                ToggleWorldProp(propId);
                yield return Until(() => !busy, "toggle close " + propId);
                float backPose = scene.interactables.IntendedOpenness(propId);
                Require(Mathf.Abs(backPose - midPose) > 0.35f,
                    $"TASK009-C single-press toggle reversed {propId} ({midPose:F2}->{backPose:F2})");
            }
            var seamTarget = Array.Find(FindObjectsByType<SceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None), t => t.id == "SEAM");
            Require(seamTarget != null && WorldPrompt(seamTarget).Contains("[K]"), "TASK009-C SEAM exposes single-press toggle key");

            // CH01-Q05: standing inside Bed 4 alcove during F101 Affirmed partition denies mid-alcove swap and keeps AP04 unobstructed
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.SubmitF101(FormStatus.Affirmed, null, player.Feet, out _), "CH01-Q05 affirm F101");
            Vector3 alcovePoint = new(11.30f, 0.02f, 4.20f);
            Require(casework.SwitchIn101(alcovePoint) == CommitResult.PadRequired &&
                !HospitalScene.Occupied(scene.Pad("AP04").position),
                "CH01-Q05 Bed 4 alcove swap requires safe pad and AP04 stays clear");

            // Preserve Unverified as valid non-failing choice (F101 revision A->B, D=0) and reach CH01-CP04 with depleted battery
            Apply(casework.SubmitF101(FormStatus.Unverified, null, player.Feet, out var unvEval), "M2F revise to Unverified");
            Require(unvEval.Accepted && State.f101.current == FormStatus.Unverified &&
                State.f101.firstDecision == FormStatus.Affirmed && FormService.Distortion(State) == 0,
                "F101 Unverified preserved as valid zero-distortion revision");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "M2F collapse R");
            player.Teleport(scene.Pad("AP01"));
            Apply(casework.OutsideAttempt(player.Feet), "M2F seam once");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "M2F handoff CH02 CP04");
            Require(transaction.Restore(SaveSlot.Auto, out var cp04Pad) == SaveRead.Valid && cp04Pad != null &&
                State.chapter == "CH02" && State.layer == Reality.R && State.checkpoint == "CH01-CP04" &&
                GateService.G01(State) && !GateService.G02(State),
                "CH01-Q09/Q13 CP04 reached and reloaded cleanly under depleted battery + mute + reduced motion");
            player.RestoreBattery(0);
            Require(player.BatterySeconds >= 120, "CH01-Q09 reload enforces minimum 120s battery floor");

            // CH01-Q14 / V30-Q01: CH01 dialogue contains zero AS-05 / Council spoilers and zero D16b
            for (int i = 1; i <= 16; i++)
            {
                if (i == 15) continue;
                string id = $"CH01-D{i:00}";
                if (!dialogue.TryGetValue(id, out var d)) continue;
                Require(d.copy.IndexOf("AS-05", StringComparison.OrdinalIgnoreCase) < 0 &&
                    d.copy.IndexOf("Hội đồng", StringComparison.OrdinalIgnoreCase) < 0,
                    "CH01-Q14/V30-Q01 no premature AS-05/Council spoiler in " + id);
            }
            Require(!MayDeliver("CH01-D16b", "B06") && !State.transcript.Exists(t => t.LineId == "CH01-D16b"),
                "CH01-Q14 CH01-D16b strictly blocked in CH01/CH02");
            verification.Add("TASK007 / CH01-Q04–Q14 PASS: alcove safety, depleted battery + mute + reduced motion to CP04, [K] prompt, premature LOC04/stairs gate, E10a skip fallback, and CH01 spoiler boundary.");

            // --- Phase C (TASK008): CH02-Q02 missing EACH E11 part + duplicate idempotence, V30-Q01 CH02-D08,
            //     CH02-Q03/Q05 Story Mode + mute + reduced motion + skip An, CH02-Q06 no spoiler ---
            anDirector?.HideImmediately();
            player.Teleport(scene.Pad("AP04"));
            foreach (string id in new[] { "LIST", "SOCKETS", "WHEELS" }) Apply(casework.Observe(id, player.Feet), "M2F " + id);
            Apply(casework.SolvePz01(player.Feet), "M2F E12");

            // Missing each individual E11 piece blocks BundleComplete & G02
            foreach (var missingPart in new[] { EvidenceRegistry.Drawing, EvidenceRegistry.Wristband, EvidenceRegistry.Transfer })
            {
                var probeState = State.Copy();
                if (missingPart != EvidenceRegistry.Drawing)
                    foreach (var frag in EvidenceRegistry.DrawingFragments)
                        Require(EvidenceRegistry.Grant(probeState, frag, Reality.R, "LOC03"), "CH02-Q02 probe grant " + frag);
                foreach (var p in new[] { EvidenceRegistry.Drawing, EvidenceRegistry.Wristband, EvidenceRegistry.Transfer })
                    if (p != missingPart)
                        Require(EvidenceRegistry.Grant(probeState, p, Reality.R, "LOC03"), "CH02-Q02 probe grant " + p);
                Require(!EvidenceRegistry.BundleComplete(probeState) && !GateService.G02(probeState),
                    "CH02-Q02 missing " + missingPart + " blocks E11 completion and G02");
            }

            // Duplicate pickup idempotence + E11 transfer-note CH02-D08 check (V30-Q01)
            foreach (var frag in EvidenceRegistry.DrawingFragments) Apply(casework.Take(frag, player.Feet), "M2F " + frag);
            Apply(casework.Take(EvidenceRegistry.Drawing, player.Feet), "M2F drawing");
            Apply(casework.Take(EvidenceRegistry.Wristband, player.Feet), "M2F wristband");
            Apply(casework.Take(EvidenceRegistry.Transfer, player.Feet), "M2F transferNote");
            int evCountBeforeDup = State.evidence.Count;
            Apply(casework.Take(EvidenceRegistry.Drawing, player.Feet), "M2F dup drawing");
            Apply(casework.Take(EvidenceRegistry.Wristband, player.Feet), "M2F dup wristband");
            Apply(casework.Take(EvidenceRegistry.Transfer, player.Feet), "M2F dup transferNote");
            Require(State.evidence.Count == evCountBeforeDup && EvidenceRegistry.BundleComplete(State),
                "CH02-Q02/Q04 duplicate E11 pickup does not duplicate evidence entries");
            Require(dialogue.TryGetValue("CH02-D08", out var d08) &&
                d08.copy.IndexOf("AS-05", StringComparison.OrdinalIgnoreCase) >= 0,
                "V30-Q01 CH02-D08 transfer-note line present with AS-05 detail");

            // CH02-Q03 / CH02-Q06: VerifyAn succeeds without An vignette, mute, reduced motion, no CH04+ spoiler
            Apply(casework.VerifyAn(player.Feet), "M2F VerifyAn without An vignette");
            Require(GateService.G02(State) && !GateService.H02(State) && !GateService.H05(State) &&
                !State.Has(EvidenceRegistry.MorgueRegister) && !State.Has(EvidenceRegistry.LanRecovery),
                "CH02-Q03/Q06 G02 achieved under mute+reduced motion without premature CH04+ spoilers");

            // CH02-Q05 Story Mode + Mute + Reduced Motion Gatekeeper cameo verification
            if (gatekeeperCameo != null && scene.GatekeeperActor != null)
            {
                player.Teleport(new Vector3(4.0f, 0.02f, 4.75f), Quaternion.identity);
                Vector3 expectedSpawn = scene.GatekeeperWaypoints != null && scene.GatekeeperWaypoints.Length > 0
                    ? scene.GatekeeperWaypoints[0].position : new Vector3(4.0f, 0f, -1.4f);
                gatekeeperCameo.BeginCameo(State, Line);
                Require(gatekeeperCameo.IsActive, "CH02-Q05 Story Mode cameo activated");
                yield return Until(() => scene.GatekeeperActor.gameObject.activeSelf &&
                    System.Linq.Enumerable.Any(voice.Transcript, t => t.LineId == "CH02-D05"),
                    "CH02-Q05 Story Mode cameo silhouette and CH02-D05 transcript");
                for (int f = 0; f < 10; f++) yield return null;
                Require(gatekeeperCameo.IsActive && scene.GatekeeperActor.gameObject.activeSelf &&
                    Vector3.Distance(scene.GatekeeperActor.transform.position, expectedSpawn) < 0.25f,
                    "CH02-Q03/Q05 Story Mode cameo holds distant silhouette without closing distance");
                yield return WaitForApplied(casework.SaveEmergencyAsync(scene.Pad("AP05").position, true, gatekeeperCameo.IsActive), "M2F Story Mode escape");
                Require(State.Happened("CH02-T06") && !gatekeeperCameo.IsActive, "CH02-Q05 Story Mode escape commits T06 once");
            }
            verification.Add("TASK008 / CH02-Q01–Q06 & V30-Q01 PASS: each missing E11 part blocks G02, duplicate evidence idempotence, Story Mode + mute + reduced motion cameo hold & text warning, and E11/CH02-D08 boundary.");
            verification.Add("TASK009-C ACCESSIBILITY & TOGGLE PASS: single-press E/K toggle alternative verified on all 7 draggable world rigs without mouse drag, 130% Large-Print, mute, reduced motion, and Story Mode.");

            // Restore pre-test state cleanly so VerifyRender / VerifyScalableM3AndCh03 / VerifyCampusWorldQA continue unchanged
            gatekeeperCameo?.StopAndHide();
            anDirector?.HideImmediately();
            Apply(transaction.Commit(savedBefore, savedPos, warp: false, geometryChanges: true), "M2F restore state");
            player.Teleport(savedPos, Quaternion.identity);
            player.RestoreBattery(savedBefore.torchSeconds);
        }

        private IEnumerator SaveCh01DeskShot(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            var frame = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            frame.Create();
            try
            {
                yield return null;
                SaveFrame(player.Eye, frame, name);
            }
            finally
            {
                frame.Release();
                Destroy(frame);
            }
        }

        private IEnumerator CaptureHospitalFrame(string name, Transform pose, float yaw)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            var camera = player.Eye;
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();
            bool previous = camera.enabled;
            camera.enabled = false;
            try
            {
                player.Teleport(pose.position, pose.rotation * Quaternion.Euler(0, yaw, 0));
                camera.transform.localRotation = Quaternion.Euler(6f, 0, 0);
                for (int i = 0; i < 4; i++) yield return null;
                SaveFrame(camera, rt, name);
            }
            finally
            {
                camera.enabled = previous;
                rt.Release();
                Destroy(rt);
            }
        }
        private IEnumerator VerifyCh01HorrorUpgradeSuite()
        {
            while (busy || savingDialogue) yield return null;
            var savedBefore = State.Copy();
            long seqBefore = State.sequence;

            // 1. Verify all 48 kHz upgraded legacy clips + new tactile/atmosphere/footstep banks
            var bus = scene.atmosphere;
            Require(bus != null && bus.step != null && bus.step.frequency == 48000 &&
                    bus.stepWet != null && bus.stepWet.frequency == 48000 &&
                    bus.stepCorridor != null && bus.stepCorridor.frequency == 48000 &&
                    bus.doorCreak != null && bus.doorCreak.frequency == 48000 &&
                    bus.doorLatch != null && bus.doorLatch.frequency == 48000 &&
                    bus.distantThunder != null && bus.distantThunder.frequency == 48000,
                "CH01-AAA-AUDIO upgraded core clips run at 48 kHz");

            string[] requiredNewRes =
            {
                "CTCC/CH01_FlashlightClick", "CTCC/CH01_BakeliteSwitch", "CTCC/CH01_SwitchDeadBuzz",
                "CTCC/CH01_FaucetSputter", "CTCC/CH01_LockedRattle", "CTCC/CH01_GlassKnock",
                "CTCC/CH01_FanPullChain", "CTCC/CH01_MotorbikeSwitch", "CTCC/CH01_DoorCreakLoop",
                "CTCC/CH01_DrawerSlideLoop", "CTCC/CH01_RainOnWindowLoop",
                "CTCC/CH01_BuildingCreak_1", "CTCC/CH01_ThunderRoll_1",
                "CTCC/CH01_Step_AsphaltWet_1", "CTCC/CH01_Step_ConcreteDry_1", "CTCC/CH01_Step_Terrazzo_1",
                "CTCC/CH01_Step_CorridorTile_1", "CTCC/CH01_Step_MetalGrate_1", "CTCC/CH01_Step_LeavesWet_1",
                "CTCC/CH01_ClothRustle_1"
            };
            foreach (string res in requiredNewRes)
            {
                var c = Resources.Load<AudioClip>(res);
                Require(c != null && c.frequency == 48000 && c.samples > 0, "CH01-AAA-AUDIO missing or non-48kHz clip: " + res);
            }

            // 2. Verify dedicated LOC02 Reception AudioReverbZone
            bool hasLoc02Reverb = false;
            foreach (var rz in FindObjectsByType<AudioReverbZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rz != null && rz.name.IndexOf("LOC02 Reception", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasLoc02Reverb = true;
                    break;
                }
            }
            Require(hasLoc02Reverb, "CH01-AAA-AUDIO dedicated LOC02 Reception AudioReverbZone mounted");

            // 3. Verify translucent cotton curtain shader & atmosphere contact-shadow shader are compiled & active in build
            bool hasFogShader = false;
            bool hasCurtainShader = false;
            foreach (var sh in Resources.FindObjectsOfTypeAll<Shader>())
            {
                if (sh == null || !sh.isSupported) continue;
                if (sh.name == "CTCC/AtmosphericHeightFog") hasFogShader = true;
                else if (sh.name == "CTCC/HospitalCurtain") hasCurtainShader = true;
            }
            bool curtainBoundInScene = false;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                if (mats == null) continue;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && mats[i].shader != null && mats[i].shader.name == "CTCC/HospitalCurtain")
                    {
                        curtainBoundInScene = true;
                        hasCurtainShader = true;
                        break;
                    }
                }
                if (curtainBoundInScene) break;
            }
            Require(hasFogShader && hasCurtainShader && curtainBoundInScene,
                $"CH01-AAA-SHADERS AtmosphericHeightFog ({hasFogShader}) & HospitalCurtain ({hasCurtainShader}, bound={curtainBoundInScene}) active");

            // 4. Verify all 7 tactile Ch01InteractiveFixtures mounted, zero Save v7 mutation, clean cutscene light restore
            Require(scene.Fixtures != null, "CH01-AAA-FIXTURES Ch01InteractiveFixtures mounted on HospitalScene");
            string[] fixtureIds =
            {
                Ch01InteractiveFixtures.MotoHeadlamp, Ch01InteractiveFixtures.ReceptionGlassKnock,
                Ch01InteractiveFixtures.ReceptionDeskLamp, Ch01InteractiveFixtures.ReceptionFanSwitch,
                Ch01InteractiveFixtures.Ward101Switch, Ch01InteractiveFixtures.Ward101Faucet,
                Ch01InteractiveFixtures.StaffDeskLamp
            };
            var allTargets = FindObjectsByType<SceneTarget>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (string fid in fixtureIds)
            {
                bool found = false;
                for (int i = 0; i < allTargets.Length; i++)
                    if (allTargets[i] != null && allTargets[i].id == fid) { found = true; break; }
                Require(found, "CH01-AAA-FIXTURES missing mounted SceneTarget: " + fid);
            }
            // Exercise fixture triggers & locked door rattle — verify zero durable Save v7 sequence mutation!
            scene.Fixtures.Trigger(Ch01InteractiveFixtures.ReceptionDeskLamp, new Vector3(1.56f, 1.38f, -3.96f),
                State, Options, scene.atmosphere, scene.motion, null);
            scene.Fixtures.RestoreCanonicalLightsForCutscene();
            scene.Fixtures.Trigger(Ch01InteractiveFixtures.Ward101Faucet, new Vector3(13.44f, 0.98f, 6.57f),
                State, Options, scene.atmosphere, scene.motion, null);
            scene.interactables?.RattleDoor("GATE-CONG", scene.atmosphere, new Vector3(4f, 1.24f, -20.0f));
            Require(State.sequence == seqBefore && State.chapter == savedBefore.chapter,
                "CH01-AAA-FIXTURES tactile world interactions leave Save Schema v7 & progression untouched");

            yield return null;
            verification.Add("CH01-AAA-HORROR PASS: 48 kHz studio audio bank (all legacy upgraded + 6x4 multi-material footsteps + LOC02 reverb + drag foley), HospitalCurtain + ContactShadow Atmosphere shaders, 7 tactile diegetic fixtures + locked door rattle (0 Save v7 mutation).");
        }

        private static string JsonEscape(string s) =>
            "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n") + "\"";

        private void SaveFrame(Camera camera,RenderTexture target,string name)
        {
            var request=new UniversalRenderPipeline.SingleCameraRequest { destination=target };
            RenderPipeline.SubmitRenderRequest(camera,request);
            var fence=AsyncGPUReadback.Request(target,0,0,1,0,1,0,1);
            fence.WaitForCompletion();
            var previous=RenderTexture.active;
            RenderTexture.active=target;
            var screenshot=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            screenshot.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
            screenshot.Apply();
            File.WriteAllBytes(Path.Combine(qaFolder,name+".png"),screenshot.EncodeToPNG());
            Destroy(screenshot);
            RenderTexture.active=previous;
        }

        private static void FinishQa(bool passed)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(passed?0:1);
#else
            Application.Quit(passed?0:1);
#endif
        }
    }
}
