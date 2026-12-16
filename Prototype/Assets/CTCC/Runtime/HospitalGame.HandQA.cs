#if !CTCC_SHIPPING_BUILD
using System.Collections;
using UnityEngine;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        // Test posed meshes on an inventory copy in a non-shipping Player.
        // Signed distances in millimetres to the main contact surfaces, independent
        // of IK targets. These are not full collision meshes (tags and bevels excluded).
        private static float GripSurface(string id, Vector3 p)
        {
            static float Box(Vector3 v, float x, float y, float z) =>
                Mathf.Max(Mathf.Abs(v.x) - x, Mathf.Max(Mathf.Abs(v.y) - y, Mathf.Abs(v.z) - z));
            if (id == "phone") return Box(p, 28, 60, 6.5f);
            if (id == "stamp")
            {
                float radius = p.y < 60 ? Mathf.Lerp(8.2f, 13.2f, (p.y - 48) / 12)
                    : p.y < 72 ? Mathf.Lerp(13.2f, 15.6f, (p.y - 60) / 12) : Mathf.Lerp(15.6f, 14.4f, (p.y - 72) / 8);
                return Mathf.Max(new Vector2(p.x, p.z).magnitude - radius, Mathf.Abs(p.y - 64) - 16);
            }
            if (id == "pen" || id == "pencil")
                return Mathf.Max(new Vector2(p.x, p.y).magnitude - (id == "pen" ? 4.6f : 4f), Mathf.Abs(p.z - 55) - 38);
            if (id == BackpackCatalog.Ch04Tape)
                return Mathf.Min(Box(p, 50, 32, 7), Box(p - new Vector3(0, 6, -7.5f), 41, 17, 1));
            if (id == BackpackCatalog.Ch02Wristband)
            {
                float r = (new Vector2(p.x / 34, p.z / 24).magnitude - 1) * 27;
                return Mathf.Min(Mathf.Max(r, Mathf.Abs(p.y) - 12), Box(p + Vector3.forward * 25, 19, 9, 2));
            }
            if (id == BackpackCatalog.GateKey || id == BackpackCatalog.WingCKey)
            {
                bool gate = id == BackpackCatalog.GateKey;
                p /= .92f;
                if (gate) p.z += 2.5f;
                float shaft = Mathf.Max(new Vector2(p.x, p.z).magnitude - (gate ? 3.4f : 2.8f), Mathf.Abs(p.y + 14.5f) - 29.5f);
                float ellipse = (new Vector2(p.x / 15.66f, (p.y - 32) / 12.4f).magnitude - 1) * 14;
                float bow = gate ? Mathf.Max(Mathf.Abs(p.z) - 2.5f, new Vector2(p.x, p.y - 32).magnitude - 17)
                    : new Vector2(ellipse, p.z).magnitude - 2;
                return Mathf.Min(shaft, bow) * .92f;
            }
            float dx = Mathf.Max(.43f - p.x / 180, 0), dy = Mathf.Max(.16f + p.y / 240, 0);
            float lip = Mathf.Max(-.22f - p.y / 240, 0);
            p.z += dx * dx * 8.5f + dy * dy * 9.5f + dx * dy * 7.5f - lip * lip * 4;
            return Box(p, 90, 120, 0);
        }

        private float InspectGrip(string id, string phase, MinhHandRig rig, Transform prop, int requiredDigits)
        {
            var tips = new Vector3[5];
            var gap = new float[5];
            int count = 0;
            float deepest = 100;
            for (int i = 0; i < 5; ++i)
            {
                tips[i] = prop.InverseTransformDirection(rig.Pad(i) - prop.position) * 1000;
                gap[i] = 100;
            }
            var mesh = new Mesh();
            try
            {
                foreach (var skin in rig.Root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    // For these FP rigs the parent scale is already included in the
                    // baked positions. Transform the orientation exactly once.
                    skin.BakeMesh(mesh);
                    var origin = prop.InverseTransformDirection(skin.transform.position - prop.position);
                    var orientation = Quaternion.Inverse(prop.rotation) * skin.transform.rotation;
                    foreach (var vertex in mesh.vertices)
                    {
                        ++count;
                        var p = (origin + orientation * vertex) * 1000;
                        float distance = GripSurface(id, p);
                        deepest = Mathf.Min(deepest, distance);
                        float best = 13 * 13;
                        int nearest = -1;
                        for (int i = 0; i < 5; i++)
                        {
                            float d = (p - tips[i]).sqrMagnitude;
                            if (d < best) { best = d; nearest = i; }
                        }
                        if (nearest >= 0) gap[nearest] = Mathf.Min(gap[nearest], distance);
                    }
                }
            }
            finally { Destroy(mesh); }
            Require(count > 500, "missing posed hand skin " + id);
            if (requiredDigits != 0 && id == BackpackCatalog.PaperObs101B)
            {
                // Paper is a single, curved, two-sided sheet. Unsigned proximity alone
                // can pass even if the two fingertips are on the same side.
                float dx = Mathf.Max(.43f - tips[1].x / 180, 0);
                float plane = -8.5f * dx * dx;
                Require(tips[0].z < plane && tips[1].z > plane, "paper opposition");
            }
            if (requiredDigits != 0 && (id == BackpackCatalog.GateKey || id == BackpackCatalog.WingCKey))
            {
                float plane = id == BackpackCatalog.GateKey ? -2.3f : 0;
                Require((tips[0].z - plane) * (tips[1].z - plane) < 0, "key opposition");
            }
            float worst = Mathf.Max(0, -deepest);
            for (int i = 0; i < 5; ++i)
                if ((requiredDigits & (1 << i)) != 0) worst = Mathf.Max(worst, Mathf.Abs(gap[i]));
            if (requiredDigits != 0) verification.Add($"{id} {phase} · skin mm T {gap[0]:F2} I {gap[1]:F2} M {gap[2]:F2} R {gap[3]:F2} P {gap[4]:F2} · min {deepest:F2} · required {requiredDigits} · worst {worst:F2}");
            return worst;
        }

        private void GripProfile(string id)
        {
            var view = player.Eye.transform;
            var mount = handPresenter.CarryRig.Root.parent;
            var pos = view.position;
            var rot = view.rotation;
            var localPos = mount.localPosition;
            var localRot = mount.localRotation;
            var target = (handPresenter.CarryRig.Pad(0) + handPresenter.CarryRig.Pad(1)) * .5f;
            try
            {
                // Inspect the normally hidden supporting digits without moving the player.
                view.position = target + rot * new Vector3(-.16f, .055f, .14f);
                view.rotation = Quaternion.LookRotation(target - view.position, rot * Vector3.up);
                mount.SetPositionAndRotation(pos + rot * localPos, rot * localRot);
                CaptureCounterNow("profile-" + id);
            }
            finally
            {
                view.SetPositionAndRotation(pos, rot);
                mount.SetLocalPositionAndRotation(localPos, localRot);
            }
        }

        private IEnumerator VerifyTransfers(Investigation sample)
        {
            int previousRate = Time.captureFramerate;
            bool film = Argument("-ctcc-grip-video") == "1";
            int index = 0, swept = 0;
            float worst = 0, surface = 0, penetration = 0;
            var frame = new WaitForEndOfFrame();
            void Record()
            {
                if (film) CaptureCounterNow($"frame-{index:D4}");
                ++index;
            }
            try
            {
                Time.captureFramerate = 30;
                foreach (var id in new[] { BackpackCatalog.WingCKey, BackpackCatalog.Ch04Tape,
                             BackpackCatalog.Ch02Wristband, BackpackCatalog.PaperObs101B, BackpackCatalog.GateKey })
                {
                    sample.layer = id == BackpackCatalog.PaperObs101B ? Reality.B : Reality.R;
                    Require(InventoryService.TryAcquire(sample, id, sample.layer, "LOC01", out _) &&
                        InventoryService.TryEquip(sample, id), "hands fixture " + id);
                    handPresenter.SyncState(sample, scene, false);
                    bool offered = false, shared = false;
                    int steps = 0;
                    float separation = 0;
                    do
                    {
                        yield return frame;
                        Require(++steps < 75 && handPresenter.EquippedItemDefId == id, "switch stalled " + id);
                        Record();
                        float time = handPresenter.EquipProgress;
                        string visibleId = handPresenter.VisibleId;
                        var item = handPresenter.CarryProp;
                        var hand = handPresenter.CarryRig;
                        if (Mathf.Abs(time) >= .30f && Mathf.Abs(time) <= .88f)
                        {
                            var a = InspectGrip(visibleId, "path", hand, item, 0);
                            var b = InspectGrip(visibleId, "path", handPresenter.SupportRig, item, 0);
                            penetration = Mathf.Max(penetration, Mathf.Max(a, b));
                            ++swept;
                        }
                        if (!offered && time >= .33f)
                        {
                            offered = true;
                            Require(handPresenter.SupportVisible && time < .46f, "left presents " + id);
                            separation = Vector3.Distance(hand.Pad(1), hand.Pad(0));
                            surface = Mathf.Max(surface, InspectGrip(id, "offer", handPresenter.SupportRig, item, 3));
                            CaptureCounterNow("open-" + id);
                        }
                        if (!shared && time >= .59f)
                        {
                            shared = true;
                            Require(handPresenter.SupportVisible && time < .64f, "overlap " + id);
                            surface = Mathf.Max(surface, InspectGrip(id, "receive", hand, item, 3));
                            Require(handPresenter.GripError() < .004f, "secure before letting go " + id);
                            CaptureCounterNow("take-" + id);
                        }
                    } while (!handPresenter.EquipSettled);
                    Require(shared && offered && handPresenter.ToolVisible && !handPresenter.SupportVisible, "one carrier " + id);
                    var right = handPresenter.CarryRig;
                    float close = Vector3.Distance(right.Pad(1), right.Pad(0));
                    Require(separation - close > .010f, "hand opened before grasp " + id);
                    float residual = handPresenter.GripError();
                    worst = Mathf.Max(worst, residual);
                    int digits = id == BackpackCatalog.Ch04Tape ? 31 : id == BackpackCatalog.PaperObs101B ? 15 :
                        id == BackpackCatalog.Ch02Wristband ? 7 : 3;
                    surface = Mathf.Max(surface, InspectGrip(id, "hold", right, handPresenter.CarryProp, digits));
                    verification.Add($"{id} · aperture {separation*1000:F1} to {close*1000:F1} mm · max pad error {residual*1000:F2} mm");
                    CaptureCounterNow("held-" + id);
                    GripProfile(id);
                    for (int i=0; i<14; ++i) { yield return frame; Record(); }
                }
                TryUnlockOuterGate();
                yield return Until(() => !busy && State.Happened("CH01-T02"), "T02 checkpoint with gate key");
                int count = 0;
                while (handPresenter.ToolVisible && ++count <= 26)
                {
                    yield return frame;
                    Record();
                    if (count != 7) continue;
                    Require(!handPresenter.PullVisible && handPresenter.ToolVisible && !handPresenter.SupportVisible &&
                        handPresenter.EquippedItemDefId == "" && InventoryService.GetEquipped(State) == null, "key turn after stow");
                    worst = Mathf.Max(worst, handPresenter.GripError());
                    surface = Mathf.Max(surface, InspectGrip(BackpackCatalog.GateKey, "turn", handPresenter.CarryRig, handPresenter.CarryProp, 3));
                    CaptureCounterNow("turn");
                }
                Require(count >= 7 && !handPresenter.ToolVisible, "key put away");
            }
            finally { Time.captureFramerate = previousRate; }
            verification.Add($"Transfers · {index} steps at 30 Hz · recorded {film} · max surface discrepancy {surface:F2} mm");
            handPresenter.SyncState(sample, scene, false);
            yield return Until(() => handPresenter.SupportVisible, "interrupted handoff");
            handPresenter.SyncState(State, scene, true);
            Require(!handPresenter.ToolVisible && !handPresenter.SupportVisible, "hide both hands on modal");
            handPresenter.SetReducedMotion(true);
            handPresenter.SyncState(sample, scene, false);
            yield return frame;
            Require(handPresenter.ToolVisible && !handPresenter.SupportVisible && handPresenter.EquipSettled &&
                handPresenter.GripError() < .004f, "reduced motion direct grip");
            handPresenter.SyncState(State, scene, true);
            handPresenter.PlayCommittedGateTurn();
            Require(!handPresenter.ToolVisible, "reduced motion key stowed");
            handPresenter.SetReducedMotion(false);
            verification.Add($"T02 · stow, turn, reduced motion · max grip error {worst * 1000:F2} mm");
            verification.Add($"Transfer and return · sampled both hands on {swept} frames · peak overlap with reference shapes {penetration:F2} mm");
            Require(swept >= 85 && penetration < 3, "swept approach and release");
            Require(worst < .004f, "pinch and support");
            Require(surface < 3f, "out of contact or penetrating prop");
        }


        private IEnumerator VerifyHandContact()
        {
            var camera = player.Eye;
            camera.enabled = true;
            CloseModal();
            ui.Fade(0);
            Apply(casework.Begin(scene.Pad("AP00").position, new VisitSettings { volume = 0, fov = 60 }), "hands begin");
            scene.interactables.ResetSessionProps();
            Apply(casework.TakeMailboxPackage(player.Feet, equipGateKey: true), "hands mailbox");
            player.Teleport(new Vector3(4, .01f, -18.8f), Quaternion.identity);
            player.ExternalCameraControl = true;
            player.SetTorchEnabled(true);
            var frame = new WaitForEndOfFrame();
            var sample = State.Copy();
            yield return VerifyTransfers(sample);
            float phoneSkin = 0;

            phone3D.Open(scene.InspectTemplate("PHONE"), ActiveVolume(), Line("CH01-D15"), "",
                false, false, false, PhoneScreenMode.Inbox, null, null, null);
            phone3D.enabled = false;
            float keyError = 0;
            try
            {
                phone3D.InputBlocked = false;
                for (int i = 0; i < 45; ++i) phone3D.Tick(1f / 60);
                yield return frame;
                CaptureCounterNow("phone-rest");
                phoneSkin = InspectGrip("phone", "rest", phone3D.PhoneRig, phone3D.PhoneHolder, 30);
                foreach (var button in new[] { PhoneButtonKind.Down, PhoneButtonKind.Ok, PhoneButtonKind.Back,
                             PhoneButtonKind.SoftLeft, PhoneButtonKind.Up, PhoneButtonKind.Call, PhoneButtonKind.End })
                {
                    phone3D.PressButton(button);
                    for (int i = 0; i < 5; ++i) phone3D.Tick(1f / 60);
                    phoneSkin = Mathf.Max(phoneSkin, InspectGrip("phone", button.ToString(), phone3D.PhoneRig, phone3D.PhoneHolder, 30));
                    float miss = phone3D.ButtonPadError(button);
                    verification.Add($"{button} · thumb error at 83 ms {miss * 1000:F2} mm");
                    keyError = Mathf.Max(keyError, miss);
                    if (button == PhoneButtonKind.SoftLeft || button == PhoneButtonKind.Ok)
                    {
                        yield return frame;
                        CaptureCounterNow("phone-" + button);
                    }
                    for (int i = 0; i < 15; ++i) phone3D.Tick(1f / 60);
                }
            }
            finally
            {
                phone3D.Close(true);
                phone3D.enabled = true;
            }

            var rig = scene.interactables;
            var eye = camera.transform;
            const string door = "DOOR-STAFF";
            var pivot = scene.staffCrossDoor.pivot;
            var box = System.Array.Find(pivot.GetComponentsInChildren<BoxCollider>(), c => !c.isTrigger);
            var radius = Vector3.ProjectOnPlane(box.transform.TransformPoint(box.center) - pivot.position, Vector3.up).normalized;
            var normal = Vector3.Cross(radius, Vector3.up);
            var aim = pivot.position + radius * .75f + Vector3.up * 1.02f;
            eye.SetPositionAndRotation(aim + normal * .53f + Vector3.up * .32f,
                Quaternion.LookRotation(-normal - Vector3.up * .6f));
            handPresenter.SyncState(sample, scene, false);
            Require(rig.BeginDrag(door, eye, aim), "start staff door drag");
            yield return new WaitForSecondsRealtime(.42f);
            yield return frame;
            Require(handPresenter.PullVisible && !handPresenter.ToolVisible, "one right hand");
            Vector3 before = handPresenter.PullPad;
            Require(rig.TryGetDragContact(out Vector3 anchor), "first anchor");
            CaptureCounterNow("door");
            rig.RestorePose(door, .04f);
            yield return frame;
            Require(rig.TryGetDragContact(out Vector3 moved), "second anchor");
            float drift = Vector3.Distance(handPresenter.PullPad - before, moved - anchor);
            verification.Add($"STAFF · travel {1000 * (moved - anchor).magnitude:F1} mm, relative pad drift {1000 * drift:F2} mm");
            rig.EndDrag(scene.atmosphere);
            rig.RestorePose(door, 0);
            yield return Until(() => !handPresenter.PullVisible && handPresenter.ToolVisible, "release and restore");
            rig.SetDrivenVisual(door, eye);
            Require(handPresenter.CanReachDrivenGrip() && !rig.IsDragging, "close door via single press");
            yield return new WaitForSecondsRealtime(.34f);
            yield return frame;
            Require(handPresenter.PullVisible && !handPresenter.ToolVisible, "single press grip");
            rig.ClearDrivenVisual();
            yield return Until(() => !handPresenter.PullVisible, "single press release");
            foreach (var gesture in new[] { WorldTouchKind.PressSwitch, WorldTouchKind.DoubleKnock,
                         WorldTouchKind.TurnFaucet, WorldTouchKind.PickupScoop })
            {
                handPresenter.TriggerWorldTouch(gesture, aim, normal);
                yield return new WaitForSecondsRealtime(.18f);
                yield return frame;
                Require(handPresenter.PullVisible && !handPresenter.ToolVisible, "fixture " + gesture);
                CaptureCounterNow("touch-" + gesture);
                yield return Until(() => !handPresenter.PullVisible, "release fixture");
            }
            handPresenter.TriggerWorldTouch(WorldTouchKind.PressSwitch, eye.position + eye.forward * 1.3f);
            yield return frame;
            Require(!handPresenter.PullVisible, "no overreach");
            verification.Add("Single press and four synthetic close targets · one right hand, release, distant target skipped.");
            handPresenter.SyncState(State, scene, true);
            Require(!rig.TryGetDragContact(out _) && !handPresenter.ToolVisible && !handPresenter.PullVisible, "modal cleanup");

            player.ExternalCameraControl = false;
            player.SetTorchEnabled(false);
            player.Teleport(scene.Pad("AP02"));
            Apply(casework.AtHub(player.Feet, out _), "hub");
            var lan = scene.LanActor;
            var book = scene.ReceptionDutyLedger.GetComponentInChildren<Renderer>(true);
            if (book) verification.Add($"ledger {book.bounds.center:F4} extents {book.bounds.extents:F4}");
            lanDirector.ExternalCutsceneOverride = true;
            lan.transform.SetPositionAndRotation(scene.LanDeskPoint.position, scene.LanDeskPoint.rotation);
            lan.gameObject.SetActive(true);
            lan.SetHeldClipboardVisible(false);
            lan.receptionPen.SetActive(true);
            player.ExternalCameraControl = true;
            camera.fieldOfView = 40f;
            eye.position = new Vector3(1.30f, 1.45f, -3.01f);
            eye.LookAt(new Vector3(.85f, 1.19f, -3.26f));
            Vector3 written = default, parked = default;
            float gripError = 0;
            foreach (string action in new[] { "Write", "Lift", "Listen", "Board" })
            {
                if (action != "Lift") lan.PlayAction("Lan_Reception" + action, .01f, restart: true);
                yield return null;
                lan.SetActionTime(action == "Board" ? 1.12f : action == "Lift" ? 1.97f : .85f);
                // Cross the animation / skinning boundary after changing clips.
                yield return null;
                yield return frame;
                Vector3 nib = lan.transform.InverseTransformPoint(lan.receptionPen.transform.position);
                verification.Add($"Lan {action} · pen {nib:F4}, stroke {lan.WritingStrokeActivity:F2}");
                if (action == "Write" || action == "Lift")
                {
                    Vector3 errors = lan.WritingGripErrors;
                    gripError = Mathf.Max(gripError, Mathf.Max(errors.x, Mathf.Max(errors.y, errors.z)));
                    verification.Add($"Lan {action} · tripod residual {errors * 1000:F2} mm");
                }
                CaptureCounterNow("lan-" + action);
                if (action == "Write")
                {
                    written = nib;
                    Require(lan.WritingStrokeActivity > .99f && Mathf.Abs(written.y - 1.154f) < .004f,
                        "writing on arched paper");
                    eye.position = new Vector3(1.03f, 1.41f, -3.68f);
                    eye.LookAt(new Vector3(.81f, 1.19f, -3.30f));
                    yield return null;
                    yield return frame;
                    CaptureCounterNow("reverse");
                    eye.position = new Vector3(1.30f, 1.45f, -3.01f);
                    eye.LookAt(new Vector3(.85f, 1.19f, -3.26f));
                }
                else if (action == "Lift")
                {
                    Require(nib.y > written.y + .008f && lan.WritingStrokeActivity < .01f, "pen lift");
                    for (int pose = 0; pose < 45; pose++)
                    {
                        lan.SetActionTime(pose * .1f);
                        yield return null;
                        yield return frame;
                        Vector3 e = lan.WritingGripErrors;
                        gripError = Mathf.Max(gripError, Mathf.Max(e.x, Mathf.Max(e.y, e.z)));
                    }
                    verification.Add($"Lan Write · 45 poses over 4.5 s · worst residual {gripError * 1000:F2} mm");
                }
                else if (action == "Listen") parked = nib;
                else Require(Vector3.Distance(parked, nib) < .0005f, "pen stays on book during board gesture");
            }
            lanDirector.ExternalCutsceneOverride = false;
            player.ExternalCameraControl = false;
            Require((moved - anchor).magnitude > .01f && drift < .008f, "moving handle contact");
            Require(phoneSkin < 3f, "phone cradle");
            Require(keyError < .004f, "button contact");
            Require(gripError < .004f, "Lan tripod contact");
        }
    }
}
#endif
