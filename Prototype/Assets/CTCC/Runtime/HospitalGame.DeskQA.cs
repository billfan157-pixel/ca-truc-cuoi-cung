#if !CTCC_SHIPPING_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        // Module tests inject the standing point, leaving the spectator by the ward to measure its response.
        private static readonly Vector3 Ward101Bed4LookTarget = new(11.65f, 1.18f, 3.92f);
        private Vector3 DeskTestFeet => new(scene.SigningDesk.Contact.x + 1.08f, .015f, scene.SigningDesk.Contact.z);
        private void StandAtDesk()
        {
            player.Teleport(DeskTestFeet, Quaternion.LookRotation(Vector3.left));
            Physics.SyncTransforms();
        }

        private IEnumerator WaitForDesk() => Until(() => !busy && !HandMoving, "hand settled on desk", 8f);

        private IEnumerator PickDeskPen()
        {
            yield return WaitForDesk();
            if (an02Surface.SigningHand.HeldTool != SigningTool.BluePen)
                Require(an02Surface.TriggerZoneById("TOOL_PEN"), "pick loose blue ballpoint");
            else MoveToDeskTool(SigningTool.BluePen);
            yield return WaitForDesk();
            Require(an02Surface.SigningHand.ReadyToWrite, "pen ready on line");
        }

        private IEnumerator PickDeskSeal()
        {
            yield return WaitForDesk();
            if (an02Surface.SigningHand.HeldTool != StampToolForDecision(reportDraft.Decision))
            {
                string id = reportDraft.Decision switch
                {
                    FormStatus.Affirmed => "TOOL_STAMP_A",
                    FormStatus.Unverified => "TOOL_STAMP_B",
                    FormStatus.Refuted => "TOOL_STAMP_C",
                    _ => null
                };
                Require(an02Surface.TriggerZoneById(id), "pick physical seal");
                yield return WaitForDesk();
            }
        }

        private IEnumerator PressDeskStamp()
        {
            yield return WaitForDesk();
            if (!DeskInkReady)
            {
                yield return PickDeskSeal();
                Require(an02Surface.TriggerZoneById("INK_PAD"), "ink pad target");
                yield return WaitForDesk();
            }
            Require(DeskInkReady, "red ink transfer");
            AdvanceManualStampHold(true, 1f);
        }

        private IEnumerator CaptureCounter(string name)
        {
            yield return new WaitForEndOfFrame();
            CaptureCounterNow(name);
        }

        private void CaptureCounterNow(string name)
        {
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            try { SaveFrame(player.Eye, target, name); }
            finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); }
        }

        private IEnumerator UseDeskPointer(Mouse mouse, string zone, float seconds = 0)
        {
            an02Surface.ProjectHotspots(projectedHotspotsBuf);
            var point = projectedHotspotsBuf.First(z => z.Id == zone).ScreenPos;
            var state = new MouseState { position=point };
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse, state);
            yield return null;
            InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, true));
            yield return Until(() => mouse.leftButton.isPressed, "mouse down");
            yield return null;
            if (seconds > 0) yield return new WaitForSecondsRealtime(seconds);
            InputSystem.QueueStateEvent(mouse, new MouseState { position=point });
            yield return Until(() => !mouse.leftButton.isPressed, "mouse up");
            yield return null;
        }

        private IEnumerator VerifyDesk()
        {
            var oldBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var pointer = InputSystem.AddDevice<Mouse>();
            qaKeys = InputSystem.AddDevice<Keyboard>();
            try { yield return VerifyDeskInteraction(pointer); }
            finally
            {
                InputSystem.RemoveDevice(qaKeys);
                InputSystem.RemoveDevice(pointer);
                InputSystem.settings.backgroundBehavior = oldBehavior;
            }
        }

        // Capture consecutive URP eye frames without the HUD, one fixed simulation step per frame.
        private IEnumerator CaptureDeskMotion()
        {
            int previousRate = Time.captureFramerate;
            var previous = RenderTexture.active;
            var target = RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            var frame = new Texture2D(1440,900,TextureFormat.RGB24,false);
            var request = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination=target };
            var rect = new Rect(0,0,1440,900);
            var eof = new WaitForEndOfFrame();
            void KeyState(params Key[] keys)
            {
                qaKeys.MakeCurrent();
                InputSystem.QueueStateEvent(qaKeys, new KeyboardState(keys));
            }
            try
            {
                Time.captureFramerate = 30;
                int step=0, pause=9, index=0;
                bool finished=false;
                while (index<470 && !finished)
                {
                    if (--pause <= 0 && !busy && !HandMoving)
                    {
                        switch (step)
                        {
                            case 0: OpenAn02Clipboard3D(); step++; pause=30; break;
                            case 1: Require(an02Surface.TriggerZoneById("TOOL_RED_PENCIL"), "motion pencil"); step++; pause=37; break;
                            case 2: Require(an02Surface.TriggerZoneById("TOOL_PEN"), "motion pen"); step++; break;
                            case 3: KeyState(Key.Space); step++; break;
                            case 4: if (an02SignProgress > .39f) { KeyState(); step++; pause=12; } break;
                            case 5: KeyState(Key.Space); step++; break;
                            case 6: if (an02SignComplete) { KeyState(); step++; pause=8; } break;
                            case 7: Require(an02Surface.TriggerZoneById("TOOL_STAMP_B"), "motion wood"); step++; break;
                            case 8: Require(an02Surface.TriggerZoneById("INK_PAD"), "motion ink"); step++; pause=10; break;
                            case 9: if (DeskInkReady) { KeyState(Key.Space); step++; } break;
                            case 10: if (State.f101.revision==1) { KeyState(); step++; pause=12; } break;
                            case 11: finished=true; break;
                        }
                    }
                    yield return eof;
                    UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(player.Eye,request);
                    RenderTexture.active = target;
                    frame.ReadPixels(rect,0,0,false);
                    RenderTexture.active = previous;
                    File.WriteAllBytes(Path.Combine(qaFolder, $"frame-{index:D4}.jpg"), frame.EncodeToJPG(94));
                    if (index%30 == 0) Debug.Log($"DESK frame={index} action={step} dt={an02Surface.DeskDelta:F4}");
                    ++index;
                }
                Require(finished && State.f101.revision==1 && GateService.G01(State), "single signature motion");
                verification.Add($"F101 motion · {index} camera frames, single B with pen pause, dip and impression.");
            }
            finally
            {
                Time.captureFramerate = previousRate;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Destroy(frame);
            }
        }

        // Deterministic simulation on the mounted rig. Keep the real pointer test below independent.
        private void VerifyCounterGrips(MinhSigningHandController hand)
        {
            float previous = 0, worst = 0, peakSpeed = 0;
            for (int i = 0; i <= 100; ++i)
            {
                float t = HandKinematics.Reach(i * .01f);
                Require(t >= previous && t <= 1.00001f, "monotone approach");
                previous = t;
            }
            Require(previous == 1 && HandKinematics.Aperture(0) == 0 &&
                HandKinematics.Aperture(1) < .0001f, "reach endpoints");
            var line = new Rect(.45f, .17f, .21f, .05f);
            var seal = new Rect(.33f, .24f, .1f, .1f);
            foreach (int hz in new[] { 30, 60, 120 })
            {
                Vector2 x = Vector2.zero, v = Vector2.zero;
                for (int i = 0; i < hz / 2; ++i) HandKinematics.Track(ref x, ref v, Vector2.one, 1f / hz);
                Require(Mathf.Abs(x.x - (1 - 7.5f * Mathf.Exp(-6.5f))) < .00001f, "damped response");
                hand.SetReducedMotion(hz == 30);
                hand.SetDeskMode(true, true);
                for (int slot = 0; slot < 6; slot++)
                {
                    var tool = (SigningTool)slot;
                    hand.RequestTool(tool, true, line, 0, seal);
                    int steps = 0;
                    while (hand.InTransit && steps++ < 4 * hz)
                    {
                        var wrist = hand.CounterWrist;
                        hand.Tick(1f / hz);
                        float speed = Vector3.Distance(wrist, hand.CounterWrist) * hz;
                        if (hz != 30) peakSpeed = Mathf.Max(peakSpeed, speed);
                        Require(speed < (hz == 30 ? 12 : 4.2f), "finite wrist, no teleport");
                        if (!hand.HeldTool.HasValue) Require(hand.DockError(slot) < .0001f, "grasp before pickup");
                    }
                    Require(!hand.InTransit && hand.HeldTool == tool, "tool settled");
                    if (hz == 60)
                    {
                        string profile = slot >= 3 ? "stamp" : slot == 0 ? "pen" : "pencil";
                        float surface = InspectGrip(profile, tool.ToString(), hand.CounterRig, hand.CounterTool,
                            slot < 3 ? 7 : 15);
                        Require(surface < 3f, "tool skin contact " + tool);
                    }
                    for (int finger = 0; finger < 2; ++finger)
                    {
                        var pad = hand.CounterPad(finger);
                        float radius = slot < 3 ? new Vector2(pad.x, pad.y).magnitude : new Vector2(pad.x, pad.z).magnitude;
                        float error = Mathf.Abs(radius - (slot < 3 ? .0101f : .021f));
                        worst = Mathf.Max(worst, error);
                        Require(error < .002f, "opposed finger pads on barrel or knob");
                    }
                    if (slot > 0) Require(hand.DockError(slot - 1) < .0001f, "return to original dock");
                }
            }
            hand.SetReducedMotion(false);
            hand.SetDeskMode(true, true);
            hand.RequestTool(SigningTool.BluePen, false, line, 0, seal);
            hand.Tick(.04f);
            hand.RequestTool(SigningTool.GraphitePencil, false, line, 0, seal);
            for (int i = 0; i < 300 && hand.InTransit; ++i) hand.Tick(1f / 60);
            Require(!hand.InTransit && hand.HeldTool == SigningTool.GraphitePencil &&
                hand.DockError(0) < .0001f, "switch during reach");
            hand.SetDeskMode(false, false);
            Require(!hand.HeldTool.HasValue && !hand.InTransit, "close clears grip");
            hand.SetDeskMode(true, true);
            hand.Tick(.55f);
            verification.Add($"Hands · 6 tools × 30 (reduced), 60, 120 Hz · max pad radius error {worst * 1000:F3} mm · peak wrist speed {peakSpeed:F2} m/s · queued switch and reset.");
        }

        private IEnumerator VerifyDeskInteraction(Mouse pointer)
        {
            var settings = new VisitSettings { volume=0, reduceMotion=false, fov=62, textScale=1 };
            player.Eye.enabled = true;
            CloseModal();
            ui.Fade(0);
            Apply(casework.Begin(scene.Pad("AP00").position, settings), "begin");
            scene.interactables?.ResetSessionProps();
            Apply(casework.TakeMailboxPackage(player.Feet, equipGateKey:true), "mailbox");
            Apply(casework.OpenGate(player.Feet, BackpackCatalog.GateKey), "gate");
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "B");
            Apply(casework.Board(player.Feet), "take board");
            Require(scene.SigningDesk != null, "counter collider mounted");
            Require(!casework.CanSignAtDesk, "T05 cannot skip ward");
            player.Teleport(scene.Pad("AP04"));
            Apply(casework.EnterRoom(player.Feet), "ward");
            Require(casework.SubmitF101(FormStatus.Affirmed, null, player.Feet, out _) == CommitResult.PadRequired, "no signing at ward");
            StandAtDesk();
            yield return null;
            var eye = player.Eye.transform;
            Vector3 plane = scene.SigningDesk.Contact;
            Debug.Log($"DESK plane {plane:F4} feet {player.Feet} active {scene.SigningDesk.isActiveAndEnabled} reach {transaction.AtRequiredPlace(player.Feet, RealityTransaction.SigningDesk)}");
            player.SetViewRotation(Quaternion.LookRotation(plane - eye.position));
            ui.ClearTransientMessages();
            yield return new WaitForSecondsRealtime(.45f);
            yield return CaptureCounter("00-counter");
            Require(player.Focus(availableTarget) == scene.SigningDesk, "actual desk focus");
            Require(Available(scene.SigningDesk) && transaction.AtRequiredPlace(player.Feet, RealityTransaction.SigningDesk), "reach desk");
            if (Argument("-ctcc-qa-probe") == "f101-motion")
            {
                yield return CaptureDeskMotion();
                yield break;
            }
            OpenAn02Clipboard3D();
            yield return Until(() => !busy && IsAn02DirectSurfaceActive, "counter surface");
            yield return new WaitForSecondsRealtime(.82f);
            var hand = an02Surface.SigningHand;
            Require(hand.IsMounted, "Minh mounted");
            VerifyCounterGrips(hand);
            yield return CaptureCounter("01-empty");
            Require(an02Surface.LooseTools && !hand.HeldTool.HasValue && !an02Surface.CanPointAt("SIGN_LINE_HOLD"), "empty hands, no tray");
            foreach (string id in new[] { "TOOL_PEN","TOOL_RED_PENCIL","TOOL_GRAPHITE","TOOL_STAMP_A","TOOL_STAMP_B","TOOL_STAMP_C" })
                Require(an02Surface.CanPointAt(id), "real object ray " + id);
            yield return Tap(Key.Space);
            Require(!hand.HeldTool.HasValue && an02SignProgress==0, "cannot sign empty handed");
            an02Surface.SetReadingClose(true);
            yield return new WaitForSecondsRealtime(.5f);
            yield return CaptureCounter("02-read");
            Require((an02Surface.CounterPlane.position - plane).sqrMagnitude < .000001f &&
                Vector3.Dot(-an02Surface.CounterPlane.forward, Vector3.up) > .9999f, "fixed world plane");
            an02Surface.SetReadingClose(false);
            yield return new WaitForSecondsRealtime(.55f);
            yield return UseDeskPointer(pointer,"TOOL_GRAPHITE");
            yield return WaitForDesk();
            Require(hand.HeldTool == SigningTool.GraphitePencil, "pick graphite with mouse");
            yield return Tap(Key.Digit1);
            Require(ex01Digits[0] == 1 && !CorroborationService.IsCorroborated(State), "graphite digit via keyboard");
            yield return CaptureCounter("02-pencil");
            yield return Tap(Key.LeftArrow);
            yield return Tap(Key.Backspace);
            yield return UseDeskPointer(pointer, "TOOL_RED_PENCIL");
            yield return Until(() => hand.CounterPhase == "Grasp", "red pencil reach");
            yield return CaptureCounter("03-grip");
            yield return WaitForDesk();
            yield return CaptureCounter("04-red");
            Require(hand.HeldTool == SigningTool.RedAuditPencil, "hold pencil");
            yield return UseDeskPointer(pointer,"TOOL_PEN");
            yield return WaitForDesk();
            yield return CaptureCounter("05-pen");
            Require(an02Surface.CanPointAt("SIGN_LINE_HOLD"), "sign ray");
            Require(hand.ReadyToWrite && !hand.Inked, "pen seated");
            yield return UseDeskPointer(pointer, "SIGN_LINE_HOLD", .28f);
            Require(an02SignProgress > .02f && !an02SignComplete, "mouse partial");
            float remaining = 1f-an02SignProgress;
            for (int i=0;i<36;i++)
            {
                AdvanceManualSignature(remaining/36, true);
                yield return null;
                if (i==19)
                {
                    yield return CaptureCounter("06-sign");
                    AdvanceManualSignature(0,false);
                    float progress = an02SignProgress;
                    yield return new WaitForSecondsRealtime(.18f);
                    Require(an02SignProgress == progress && State.f101.revision==0, "pen lifted");
                }
            }
            yield return WaitForDesk();
            Require(!hand.HeldTool.HasValue && !an02Surface.CanPointAt("INK_PAD") && State.f101.revision==0,
                "finishing ink does not choose the stamp");
            yield return CaptureCounter("06-signed");
            yield return UseDeskPointer(pointer, "TOOL_STAMP_B");
            yield return WaitForDesk();
            yield return CaptureCounter("07-dry");
            AdvanceManualStampHold(true,1);
            Require(an02SignComplete && hand.ReadyToDip && !GateService.G01(State) && !busy, "dry seal blocked");
            Require(an02Surface.CanPointAt("INK_PAD"), "pad ray");
            yield return UseDeskPointer(pointer, "INK_PAD");
            yield return Until(() => hand.Inked, "touch ink");
            yield return CaptureCounter("08-ink");
            yield return WaitForDesk();
            yield return Until(() => lastDrawnInk, "stamp ready on paper");
            yield return CaptureCounter("09-ready");
            Require(an02Surface.CanPointAt("STAMP_BOX_HOLD"), "seal ray");
            yield return UseDeskPointer(pointer, "STAMP_BOX_HOLD", .14f);
            Require(!GateService.G01(State) && hand.Compression==0 && !an02Surface.VisibleImprint, "released early");
            string path = saves.SlotPath(SaveSlot.Auto);
            byte[] before = File.ReadAllBytes(path);
            using (new FileStream(path + ".lock", FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                yield return Hold(Key.Space, .64f);
                yield return Until(() => !busy && formFeedback != null && formFeedback.Contains("Chưa ghi được"), "save lock");
                Require(State.f101.revision == 0 && !GateService.G01(State) && an02SignComplete && hand.Inked &&
                    !an02Surface.VisibleImprint && before.SequenceEqual(File.ReadAllBytes(path)), "failed save intact");
            }
            yield return null;
            yield return new WaitForEndOfFrame();
            AdvanceManualStampHold(true,.51f);
            CaptureCounterNow("10-press");
            AdvanceManualStampHold(true,.045f);
            yield return Until(() => State.f101.revision==1 && !HandMoving, "seal saved");
            Require(an02Surface.VisibleImprint, "ink remains on paper after release");
            yield return CaptureCounter("11-imprint");
            yield return Until(() => !busy && !an02Active, "back on feet");
            Require(State.f101.firstDecision==FormStatus.Unverified && GateService.G01(State) && !GateService.G02(State), "B G01");
            Require(saves.Read(SaveSlot.Auto, out var saved)==SaveRead.Valid && saved.f101.revision==1 &&
                saved.f101.firstDecision == FormStatus.Unverified && !File.Exists(path + ".tmp"), "single durable revision");
            verification.Add("F101-DESK PASS · T06, ward blocked, LOC02 focus, world plane, read zoom. Six real object rays, no tray, empty hand rejected. Synthetic mouse and keyboard: graphite, red pencil, blue ballpoint, partial signature, separate pickup B, dry stamp blocked, ink and early release. Locked autosave unchanged, retry saved one B, G01 without G02.");
        }
    }
}
#endif
