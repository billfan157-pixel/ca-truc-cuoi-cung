using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private float dragStartPose;
        private SceneTarget grabbedProp;
        private const float GateAttemptLimit = .045f;
        private float observeWardAgainAt;
        private float wardVisibleSeconds;
        private int wardSightRevision;
        private int lastWardSightFrame;
        private bool b07GateAttemptRunning;
        private float departureCueUntil;
        private bool wasWr05Engaged;
        private float wr05PressureBlend;
        private const string BlanketTrace = "BED4_BLANKET", SlipperTrace = "BED4_SLIPPERS";

        private bool CanSpatialLinkBed4() =>
            State.layer == Reality.B &&
            casework.CanRevise &&
            Casework.IsNearBed4Alcove(player.Feet) &&
            State.f101Annotations.MarkedHotspot(ObservationRegistry.Bed4Card) == F101Annotations.Receiver &&
            HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces) &&
            !State.f101Annotations.HasLink;

        private string WorldPrompt(SceneTarget target)
        {
            if (target == null) return null;

            if (Ch01InteractiveFixtures.IsFixture(target.id) && scene.Fixtures != null)
                return scene.Fixtures.PromptFor(target.id, UseKey, State);

            if (WorldStorytellingSystem.GetTrace(target.id) is StorytellingTraceSpec traceSpec)
                return "[" + UseKey + "]  " + traceSpec.PromptLabel;
            if (WorldStorytellingSystem.IsRiskRewardBattery(target.id))
                return "★ [" + UseKey + "]  Lấy đôi pin khô dự phòng";
            if (WorldStorytellingSystem.IsTacticalPipeLure(target.id))
                return scene.Storytelling != null && !scene.Storytelling.IsPipeLureReady
                    ? $"[{UseKey}]  Ống hơi đang vang âm ({Mathf.CeilToInt(scene.Storytelling.PipeLureCooldownRemaining)}s)"
                    : "[" + UseKey + "]  Gõ ống hơi sắt đánh lạc hướng B1";

            if (target.id == "MAILBOX")
            {
                bool picked = State.Happened(E10aParts.MailboxPickedUp) &&
                              InventoryService.HasPhysical(State, BackpackCatalog.GateKey) &&
                              InventoryService.HasPhysical(State, BackpackCatalog.E10aEnvelope);
                if (picked)
                    return "[" + UseKey + "]  Kiểm tra hộp thư sắt (trống)";
                return State.Happened(E10aParts.MailboxOpened)
                    ? "★ [" + UseKey + "]  Lấy chìa cổng và phong bì   ·   [Q] Đọc giấy nhắn ngoài bì"
                    : "★ [" + UseKey + "]  Mở nắp hộp thư sắt ngoài trụ cổng";
            }

            if (target.id == "GATE-CONG")
            {
                var eq = InventoryService.GetEquipped(State);
                if (eq?.itemDefId == BackpackCatalog.GateKey)
                    return "★ [" + UseKey + "]  Mở khóa cổng phụ bằng chìa đồng";
                if (eq?.itemDefId == BackpackCatalog.WingCKey)
                    return "[" + UseKey + "]  Thử chìa khu C trên ổ khóa cổng phụ";
                if (InventoryService.HasPhysical(State, BackpackCatalog.GateKey))
                    return "[" + UseKey + "]  Mở khóa cổng phụ (dùng chìa cổng phụ)";
                return "[" + UseKey + "]  Kiểm tra ổ khóa cổng phụ";
            }

            if (target.id == "SEAM")
            {
                if (CanPullB07Gate)
                    return "[" + UseKey + "]  Thử kéo cổng phụ   ·   Giữ chuột trái để kéo";
                return "[" + UseKey + "]  Kiểm tra cổng đã chốt";
            }

            if (target.id is ("COMPARE_CLIP_AN02" or "COMPARE_DESK_STAFF" or "COMPARE_DESK_RECEPTION" or "COMPARE_DESK_101"))
            {
                var eq = InventoryService.GetEquipped(State);
                var eqDef = eq != null ? BackpackCatalog.Get(eq.itemDefId) : null;
                if (eqDef != null && WorldUseResolver.Resolve(State, eqDef.Id, target.id).Outcome == WorldUseOutcome.PlacePaperOnAnchor)
                {
                    string verb = target.id == "COMPARE_CLIP_AN02" ? "Kẹp" : "Đặt";
                    return $"★ [{UseKey}]  {verb} {eqDef.ShortLabel} lên {target.title.ToLowerInvariant()}";
                }
                string[] slots = WorldAnchors.SlotsForSurface(target.id);
                int count = 0;
                string firstLabel = null;
                for (int i = 0; i < slots.Length; i++)
                {
                    var p = InventoryService.GetPlacedAt(State, slots[i]);
                    if (p != null)
                    {
                        count++;
                        firstLabel ??= BackpackCatalog.Get(p.itemDefId)?.ShortLabel;
                    }
                }
                if (target.id == "COMPARE_DESK_101" && InventoryService.CanAssembleCh02Drawing(State))
                    return $"★ [{UseKey}]  Bàn Phòng 101 · Ghép 3 mảnh tranh";
                if (target.id == "COMPARE_CLIP_AN02")
                {
                    return count > 0
                        ? $"[{UseKey}]  Xem / rút {firstLabel ?? "tài liệu"} cạnh F101"
                        : $"[{UseKey}]  Kẹp đối chiếu cạnh F101";
                }
                return count > 0
                    ? $"[{UseKey}]  {target.title} ({count}/{slots.Length} đang đặt)"
                    : $"[{UseKey}]  {target.title}";
            }

            if (target.id == "AN04" && State.chapter == "CH04")
            {
                var eq = InventoryService.GetEquipped(State);
                if (eq?.itemDefId == BackpackCatalog.Ch04Tape)
                    return $"★ [{UseKey}]  Đặt cuộn băng họp vào máy phát tại bàn trực";
            }

            string label = target.id switch
            {
                "AN01" when State.chapter == "CH01" && NeedsHub() =>
                    GateService.G01(State) && !State.Happened("CH01-T08") ? "Bàn giao phiếu tại sổ trực" : "Giở sổ trên quầy",
                "AN01" when State.chapter == "CH01" => "Sổ trực quầy tiếp nhận",
                "AN01" => "Mở sổ trực",
                "BOARD" => State.Happened("CH01-T04") ? "Xem & nhận bảng kẹp Phòng 101" : "Xem bảng kẹp trên quầy",
                "F101" when State.chapter == "CH02" => "Bảng kẹp 101   ·   Q Chuyển lớp",
                "F101" => "Xem phiếu F101 trên bảng kẹp",
                "LAN_TALK" => !State.Happened("CH01-T04") ? "Nói chuyện với Lan" : "Hỏi thêm Lan",
                "LAN_EMPTY_DESK" => "Nhìn quầy trực trống",
                "OBS_CLOCK_0317" => "Xem kim đồng hồ",
                "OBS101B" => "Cầm thẻ đầu giường",
                "OBS101C" => "Xem tờ kẹp ở giường 02",
                "OBS101D" => "Lấy phiếu trong ngăn",
                "PZ04_SCHEDULE" => "Xem lịch đẩy xe thuốc",
                "PZ04_ROOM_SLIP" => "Đọc phiếu tình trạng buồng Khu B",
                "PZ04_STATUS_BOARD" => "Đối chiếu bảng tình trạng buồng Khu B",
                "AN05" when State.chapter == "CH05" && State.Happened(ChapterFive.EvReturnR) => "Xe bệnh nhân Khu B · Đã ghi nhận ký ức",
                "AN05" => "Xe bệnh nhân sảnh Khu B",
                "AN05_HANDOFF_NOTE" => "Đọc ghi chú cạnh xe bệnh nhân",
                "CH05_M_PAIR1" => "Mở lối Khu B & đưa nhóm đầu ra hành lang S1",
                "CH05_M_PAIR2" => "Điểm hẹn A · Vượt vật cản hành lang S1",
                "CH05_M_PAIR3_ASSEMBLY" => "Bảng tập kết sân ngoài S1",
                "CH05_M_EXIT" => "Xe bệnh nhân Khu B",
                "CH05_BLUEPRINTS" => "Tủ bản vẽ tầng hầm B1",
                "LOC09_VALVE" => "Kiểm tra van bồn dung môi & tấm chắn gió",
                "E05B_SEALED_DOOR" => "Quan sát mảng tường gạch xây bít năm 2004",
                "LOC08_GATE" => "Cửa Phòng Hành chính",
                "CH05_HANDOFF" => "Ngưỡng cửa Phòng Hành chính",
                "LOC08_RECOVERY_DESK" => "Bàn kiểm lại phong bì & điện thoại",
                "AN06_BAY_BOX" => "Hộp kiểm kê niêm phong của ông Bảy (AN06)",
                "AN07_DOOR" => State.chapter == "CH06" ? "Cửa kính Khu C · Kiểm tra cổng G06" : "Ô kính Khu C · Điểm neo AN07",
                "CH07_MIRROR" => "Gương ố hành lang Khu C · Đối chất",
                "CH07_SYMBOLIC_KEY" => "Nhặt chiếc chìa khóa biểu tượng (mở Khu C)",
                "CH08_WARD_WALK" => "Nhìn dọc 12 giường cách ly Khu C",
                "CH08_BAY_BAG" => "Mở túi niêm phong của ông Bảy cạnh Giường 12",
                "CH08_LAN_FINAL" => "Nói chuyện lần cuối với Lan",
                "AN08_DESK" => "Bàn Bàn Giao Cuối AN08",
                "RADIO_LOC07" => "Bật đài cassette đánh lạc hướng",
                Ch01FieldObjects.BinPedal when scene.PedalBin?.HeldOpen == true => "Nhả bàn đạp",
                _ => target.title
            };

            if (target.id is ("OBS101A" or "OBS101A_BLANKET" or "OBS101A_SLIPPERS") && CanSpatialLinkBed4())
                return "[" + UseKey + "]  " + label + "   ·   [Q] Liên hệ AS-05B với dấu hiện trường";

            if (IsDraggablePhysicalRig(target.id) && scene.interactables != null)
            {
                bool open = ToggleDestination(target.id, scene.interactables.GetDragOpenness01(target.id)) == 0f;
                if (target.id == "DRAWER-NURSE" && !open)
                    return "[" + UseKey + "]  Kéo mạnh ngăn tủ   ·   [Q] Mở êm chốt   ·   Giữ chuột trái để kéo";
                string action = target.id == "CHAIR-STAFF" ? (open ? "Đẩy ghế vào" : "Kéo ghế ra") :
                    (open ? "Khép " : "Mở ") + label.ToLowerInvariant();
                return "[" + UseKey + "]  " + action + (target.id == "CURTAIN-101"
                    ? "   ·   Q Hé rèm   ·   Kéo chuột" : "   ·   Giữ chuột trái để kéo");
            }
            return "[" + UseKey + "]  " + label;
        }

        // A door can hit the capsule after passing the usual toggle threshold.
        // Preserve the intended motion only while the same leaf is still at that stop.
        private string interruptedDoor;
        private float doorStop, doorDestination;
        private Reality doorLayer;

        private float ToggleDestination(string id, float openness)
        {
            if (id == interruptedDoor && State.layer == doorLayer && Mathf.Abs(openness - doorStop) < .001f)
                return doorDestination;
            return openness > (id is "DOOR-101" or "DOOR-STAFF" ? .35f : .5f) ? 0f : 1f;
        }

        private void ToggleWorldProp(string id, bool quietNurseDrawer = false)
        {
            var rig = scene.interactables;
            if (busy || rig == null) return;
            float destination = ToggleDestination(id, rig.GetDragOpenness01(id));
            StartCoroutine(RunWorldPropMotion(id, destination, quietNurseDrawer));
        }

        private IEnumerator RunWorldPropMotion(string id, float destination, bool quiet)
        {
            var rig = scene.interactables;
            if (rig == null || !rig.BeginManualMotion(id)) yield break;
            float before = rig.GetDragOpenness01(id);
            busy = true;
            player.PropMovementLocked = true;
            try
            {
                yield return DriveWorldProp(id, destination, quiet);
                if (id is "DOOR-101" or "DOOR-STAFF")
                {
                    interruptedDoor = rig.MotionObstructed ? id : null;
                    doorStop = rig.GetDragOpenness01(id);
                    doorLayer = State.layer;
                    doorDestination = destination;
                }
                if (rig.MotionObstructed) ui.Caption(PropObstruction(id), 2.6f, true);
            }
            finally
            {
                scene.atmosphere?.StopDragFoley();
                player.PropMovementLocked = false;
                busy = false;
            }
            FinishWorldProp(id, before, quiet, fromDrag: false);
        }

        private IEnumerator DriveWorldProp(string id, float destination, bool quiet)
        {
            var rig = scene.interactables;
            float position = rig.GetDragOpenness01(id);
            if (Options.reduceMotion)
            {
                rig.MoveManually(id, destination, player.BodyCapsule, scene.atmosphere, .25f, quiet);
                yield break;
            }

            float velocity = 0f;
            float response = id switch
            {
                "GATE-CONG" => .20f,
                "DOOR-101" or "DOOR-STAFF" or "CHAIR-STAFF" => .16f,
                _ => .12f
            };
            while (Mathf.Abs(destination - position) > .0001f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .045f);
                if (dt > 0f)
                {
                    float step = Mathf.SmoothDamp(position, destination, ref velocity, response, 7f, dt);
                    if (Mathf.Abs(destination - step) < .003f) step = destination;
                    position = rig.MoveManually(id, step, player.BodyCapsule, scene.atmosphere, dt, quiet);
                    if (rig.MotionObstructed) yield break;
                }
                if (position != destination) yield return null;
            }
        }

        private string PropObstruction(string id) => id switch
        {
            "DOOR-101" or "DOOR-STAFF" => $"Cửa vướng. Lùi khỏi tầm xoay rồi nhấn [{UseKey}] để thử tiếp.",
            "GATE-CONG" => "Cánh cổng đang vướng.",
            "CHAIR-STAFF" => "Chân ghế đang vướng.",
            _ => "Ngăn kéo đang vướng."
        };

        private void FinishWorldProp(string id, float before, bool quiet, bool fromDrag)
        {
            if (fromDrag && interruptedDoor == id) interruptedDoor = null;
            float after = scene.interactables.GetDragOpenness01(id);
            SaveWorldPose(id, before, () =>
            {
                if (id is "DOOR-101" or "DOOR-STAFF")
                    orderlyAi?.NotifyDoorNoise(player.Feet);
                if (id == "CHAIR-STAFF" && Options.sfxCaptions)
                    ui.Caption("[Chân ghế cọ nhẹ trên nền gạch]", 2f);

                if (after <= .54f || before > .54f) return;
                if (id == "DRAWER-DESK") TryTriggerLanDrawerLook();
                else if (id == "DRAWER-NURSE")
                {
                    if (quiet && Options.sfxCaptions) ui.Caption("[Chốt ngăn tủ bật nhẹ]", 2.2f);
                    else if (!quiet && (!fromDrag || after - before > .14f)) dreadDirector?.NotifyStaffDrawerForcePull();
                }
            });
        }

        private void TryTriggerLanDrawerLook()
        {
            if (State == null || State.chapter != "CH01" || State.layer != Reality.B ||
                !State.Happened("CH01-T03") || GateService.G01(State) || State.Happened("CH01-T08"))
                return;
            if (State.HasDreadEvent(DreadCatalog.B03LanDrawerLook)) return;
            if (lanDirector == null || lanDirector.IsCinematicActive || lanDirector.IsEncounterRunning) return;

            lanDirector.ReactToReceptionDrawer();
            SaveCheckpoint(() => casework.RecordDreadEventAsync(DreadCatalog.B03LanDrawerLook));
        }

        private static bool WorldPointerReady(Mouse mouse) => mouse != null && Cursor.lockState == CursorLockMode.Locked &&
            (Application.isFocused || InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus);

        private bool ReadWorldPointer(SceneTarget target, Mouse mouse, out bool tap)
        {
            tap = false;
            if (!WorldPointerReady(mouse))
            {
                cursorWasLocked = false;
                lmbPendingDragTarget = null;
                return false;
            }
            if (!cursorWasLocked)
            {
                cursorWasLocked = true;
                waitForLmbRelease = true;
            }
            if (waitForLmbRelease)
            {
                if (!mouse.leftButton.isPressed) waitForLmbRelease = false;
                return false;
            }

            if (lmbPendingDragTarget != null)
            {
                var pending = lmbPendingDragTarget;
                if (!mouse.leftButton.isPressed)
                {
                    lmbPendingDragTarget = null;
                    tap = target == pending;
                    return false;
                }
                var movement = mouse.delta.ReadValue();
                lmbHoldMotion += movement;
                lmbHoldDeltaPx += movement.magnitude;
                if (Time.unscaledTime - lmbHoldStartTime < LmbDragHoldSeconds && lmbHoldDeltaPx < LmbDragMovePixels)
                    return false;

                lmbPendingDragTarget = null;
                if (target != pending || !CanKeepGrip(pending)) return false;
                bool gate = pending.id == "SEAM" && CanPullB07Gate;
                string id = gate ? "GATE-CONG" : pending.id;
                var rig = scene.interactables;
                if (rig == null || !rig.BeginDrag(id, player.Eye.transform, pending.Contact, gate ? GateAttemptLimit : 1f))
                    return false;

                grabbedProp = pending;
                draggingSeamGate = gate;
                dragStartPose = rig.GetDragOpenness01(id);
                player.LookSuppressed = true;
                player.TorchTemporarilyLowered = true;
                // Retain the motion that crossed the drag threshold in this input update.
                AdvanceWorldDrag(lmbHoldMotion);
                dreadDirector?.NotifyInteraction(.28f);
                return true;
            }

            if (target == null || !mouse.leftButton.wasPressedThisFrame) return false;
            if (scene.interactables != null && (IsDraggablePhysicalRig(target.id) || target.id == "SEAM" && CanPullB07Gate))
            {
                lmbPendingDragTarget = target;
                lmbHoldStartTime = Time.unscaledTime;
                lmbHoldDeltaPx = 0f;
                lmbHoldMotion = Vector2.zero;
            }
            else tap = true;
            return false;
        }

        private bool CanKeepGrip(SceneTarget target)
        {
            if (target == null || !target.isActiveAndEnabled || !Available(target)) return false;
            Vector3 eye = player.Eye.transform.position;
            float reach = target.EffectiveReach + .30f;
            return (target.Contact - eye).sqrMagnitude <= reach * reach && target.VisibleFrom(eye, target.Contact);
        }

        private void TickWorldDrag(Mouse mouse)
        {
            if (!WorldPointerReady(mouse) || !CanKeepGrip(grabbedProp))
            {
                CancelWorldDrag();
                return;
            }
            if (mouse.leftButton.isPressed)
            {
                AdvanceWorldDrag(mouse.delta.ReadValue());
                return;
            }

            string id = scene.interactables.DraggingId;
            bool gate = draggingSeamGate;
            ReleaseWorldDrag();
            if (gate) StartCoroutine(ReturnB07Gate());
            else FinishWorldProp(id, dragStartPose, quiet: false, fromDrag: true);
        }

        private void AdvanceWorldDrag(Vector2 motion)
        {
            var rig = scene.interactables;
            rig.UpdateDrag(motion, scene.atmosphere, player.BodyCapsule);
            if (draggingSeamGate && rig.GetDragOpenness01("GATE-CONG") >= GateAttemptLimit - .00001f)
            {
                ReleaseWorldDrag();
                waitForLmbRelease = true;
                ExecuteB07GateAttempt();
                return;
            }
            string prompt = rig.MotionObstructed ? "Đang vướng · Thử kéo theo hướng ngược lại" :
                draggingSeamGate ? "Kéo thử cánh cổng · Thả tay để buông" : "Thả tay để giữ vị trí · Esc để hủy";
            ui.UpdateWorldMarker(player.Eye, grabbedProp, null, WorldMarkerKind.Drag, prompt);
        }

        private void CancelWorldDrag()
        {
            var rig = scene.interactables;
            if (rig == null || !rig.IsDragging) return;
            string id = rig.DraggingId;
            ReleaseWorldDrag();
            rig.RestorePose(id, dragStartPose);
            waitForLmbRelease = true;
        }

        private void ReleaseWorldDrag()
        {
            scene.interactables.EndDrag(scene.atmosphere);
            draggingSeamGate = false;
            grabbedProp = null;
            player.LookSuppressed = false;
            player.TorchTemporarilyLowered = false;
        }

        private void SaveWorldPose(string id, float previous, Action committed = null)
        {
            var rig = scene.interactables;
            float destination = rig.IntendedOpenness(id);
            SetDoorState(destination);
            if (Mathf.Abs(destination - previous) < .00005f) return;
            SaveCheckpoint(() => casework.StorePropPoseAsync(id, destination), committed, onFailure: () =>
            {
                rig.RestorePose(id, previous);
                SetDoorState(previous);
            });

            void SetDoorState(float pose)
            {
                if (id == "DOOR-101" && scene.roomDoor != null) scene.roomDoor.isOpen = pose > 0.15f;
                if (id == "DOOR-STAFF" && scene.staffCrossDoor != null) scene.staffCrossDoor.isOpen = pose > 0.15f;
            }
        }

        private void SpeakAtReception()
        {
            // Director's Cut v2.0 (DEC-V37-AN01-02): The 4-shot RPG Lan conversation is retired.
            // Interacting with the abandoned reception window shows a chilling empty-desk observation in free FPS.
            ui.Caption("Ghế trực trống, cây bút đặt ngang mép sổ. Không còn tiếng viết hay bóng dáng Lan.", 4.4f, true);
        }

        private static readonly string[] LanReflections = { "CH01-D08", "CH01-D09", "CH01-D16" };

        private string NextLanReflection()
        {
            if (lanDirector == null || lanDirector.IsEncounterRunning || lanDirector.IsCinematicActive || voice == null || voice.IsSpeaking)
                return null;
            var transcript = voice.Transcript;
            foreach (string id in LanReflections)
            {
                int i = 0;
                while (i < transcript.Count && transcript[i].LineId != id) i++;
                if (i == transcript.Count) return id;
            }
            return null;
        }

        private void TriggerSpatialBed4Link()
        {
            if (!CanSpatialLinkBed4()) return;
            var from = new EvidenceAnnotation(ObservationRegistry.Bed4Card, F101Annotations.Receiver);
            var to = new EvidenceAnnotation(ObservationRegistry.Bed4Traces, F101Annotations.TraceGroup);
            SaveCheckpoint(() => casework.SetF101LinkSpatialAsync(from, to, player.Feet), () =>
            {
                scene.atmosphere?.From("paper", player.Feet + Vector3.up, 0.52f);
                ui.Toast("ĐÃ ĐỐI CHỨNG TẠI HIỆN TRƯỜNG GIƯỜNG 4",
                    "Ô chữ ký trống trên thẻ AS-05B khớp với dấu chăn và dép quanh hốc Giường 4. Có thể quay lại bảng kẹp Phòng 101 để xử lý phiếu F101.", 5.8f);
            });
        }

        private void TryUnlockOuterGate()
        {
            var equipped = InventoryService.GetEquipped(State);
            string eqId = equipped?.itemDefId ?? "";
            var res = WorldUseResolver.Resolve(State, eqId, "GATE-CONG");

            switch (res.Outcome)
            {
                case WorldUseOutcome.UnlockOuterGate:
                    SaveCheckpoint(() => casework.OpenGateAsync(player.Feet, eqId), () =>
                    {
                        handPresenter?.TriggerUseAnimation();
                        scene.atmosphere?.From("keyTurn", new Vector3(4f, 1.24f, -20.0f), 0.85f);
                        scene.atmosphere?.From("doorCreak", new Vector3(4f, 1.2f, -20.0f), 0.78f);
                        scene.atmosphere?.From("distantThunder", new Vector3(4f, 6f, -15f), 0.65f);
                        scene.TriggerMonsoonLightningPulse(0.62f, Options.reduceMotion);
                        ui.Caption("Ổ khóa bật chốt, cánh cổng sắt nặng nề mở ra. [Tiếng mưa nặng hạt trên sân xi măng]", 4.2f);
                        // Schedule restrained demolition-sign wind knock a few seconds after entering courtyard
                        b01SignKnockAt = Time.unscaledTime + 3.4f;
                    });
                    break;

                case WorldUseOutcome.WrongKeyForOuterGate:
                    scene.interactables?.RattleDoor("GATE-CONG", scene.atmosphere, new Vector3(4f, 1.24f, -20.0f));
                    ui.Caption(res.Feedback, 4.4f, true);
                    break;

                case WorldUseOutcome.NeedSmsBeforeGate:
                    scene.interactables?.RattleDoor("GATE-CONG", scene.atmosphere, new Vector3(4f, 1.24f, -20.0f));
                    ui.Caption(res.Feedback, 4.2f, true);
                    break;

                default:
                    scene.interactables?.RattleDoor("GATE-CONG", scene.atmosphere, new Vector3(4f, 1.24f, -20.0f));
                    ui.Caption("Ổ khóa cổng phụ đang cài chặt. Kiểm tra hộp thư sắt gắn ở trụ cổng bên phải.", 3.8f, true);
                    break;
            }
        }

        private void ExecuteB07GateAttempt()
        {
            if (b07GateAttemptRunning || busy) return;
            if (State.Happened("CH01-T09"))
            {
                RespondToDeparture();
                return;
            }

            if (CanPullB07Gate) StartCoroutine(RunB07PeakGateSeam());
        }

        private bool CanPullB07Gate => State.chapter == "CH01" && State.layer == Reality.R && State.Happened("CH01-T08") &&
            !State.Happened("CH01-T09") && !GateService.G08(State);

        private bool IsDepartureDeferred() => Wr05ExitBoundaryFilter.IsActive(State);

        private void TickWr05GatePerception()
        {
            bool wr05Active = Wr05ExitBoundaryFilter.IsActive(State);
            bool engaged = wr05Active && player != null && player.Wr05EngagedThisFrame && !ui.IsModal && !busy;
            scene.atmosphere?.SetExitBoundaryHum(engaged, new Vector3(4f, 1.35f, -20.0f));

            if (engaged && !wasWr05Engaged)
                RespondToDeparture();
            wasWr05Engaged = engaged;

            // Subtle psychological atmosphere shift while pushing outward against WR05 (zero motion sickness; strictly static under Reduced Motion).
            float targetBlend = engaged && !Options.reduceMotion ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;
            float nextBlend = Mathf.MoveTowards(wr05PressureBlend, targetBlend, dt * (targetBlend > wr05PressureBlend ? 2.4f : 4.2f));
            if (Mathf.Abs(nextBlend - wr05PressureBlend) > 0.0005f || (wr05PressureBlend > 0f && targetBlend == 0f))
            {
                wr05PressureBlend = nextBlend;
                ApplyWr05PostPressure(wr05PressureBlend);
            }
        }

        private void ApplyWr05PostPressure(float amount)
        {
            Volume activeVol = State != null && State.layer == Reality.B ? scene.reportGrade : scene.realGrade;
            if (activeVol == null || activeVol.sharedProfile == null) return;
            if (activeVol.sharedProfile.TryGet<Vignette>(out var vig))
            {
                float baseVig = State != null && State.layer == Reality.B ? 0.14f : 0.24f;
                vig.intensity.value = Mathf.Lerp(baseVig, baseVig + 0.11f, amount);
            }
            if (activeVol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
            {
                float baseSat = State != null && State.layer == Reality.B ? -6f : -14f;
                ca.saturation.value = Mathf.Lerp(baseSat, baseSat - 14f, amount);
            }
        }

        private void RespondToDeparture()
        {
            if (route == Route.Return) reminderPending = true;
            if (!IsDepartureDeferred() || Time.unscaledTime < departureCueUntil) return;

            departureCueUntil = Time.unscaledTime + 4.2f;
            scene.atmosphere?.PulseAmbienceDip(1.6f, 0.36f);
            ui.Caption("[Tiếng mưa ngoài cổng nghẹn lại] Tìm lối ra.", 3.8f, true);
        }

        private IEnumerator RunB07PeakGateSeam()
        {
            b07GateAttemptRunning = true;
            player.PropMovementLocked = true;
            var rig = scene.interactables;
            try
            {
                if (rig == null || !rig.BeginManualMotion("GATE-CONG")) yield break;
                yield return DriveWorldProp("GATE-CONG", GateAttemptLimit, quiet: false);
                if (rig.MotionObstructed)
                {
                    rig.RestorePose("GATE-CONG", 0f);
                    ui.Caption(PropObstruction("GATE-CONG"), 2.6f, true);
                    yield break;
                }

                // The B07 pull is a temporary exception to the T08 latch, not an unlock.
                horrorDirector?.TriggerPreScareDeadAir(1.1f);
                dreadDirector?.PlayPeakGateSlam(Options.reduceMotion);
                scene.atmosphere?.PulseAmbienceDip(1.8f, 0.24f);
                rig.MoveDoor("GATE-CONG", scene.outerGate.pivot, 0f, Options.reduceMotion, null);
                yield return new WaitForSecondsRealtime(Options.reduceMotion ? 0.12f : 0.38f);
                while (busy) yield return null;
                TransitionAsync(() => casework.OutsideAttemptAsync(player.Feet), true, () =>
                {
                    scene.atmosphere?.SetReturnWalkRainScale(0.68f);
                    PresentLine("CH01-D14", 1, "B07");
                });
            }
            finally
            {
                scene.atmosphere?.StopDragFoley();
                player.PropMovementLocked = false;
                b07GateAttemptRunning = false;
            }
        }

        private IEnumerator ReturnB07Gate()
        {
            b07GateAttemptRunning = true;
            player.PropMovementLocked = true;
            try
            {
                if (scene.interactables.BeginManualMotion("GATE-CONG"))
                    yield return DriveWorldProp("GATE-CONG", 0f, quiet: true);
            }
            finally
            {
                scene.interactables.RestorePose("GATE-CONG", 0f);
                scene.atmosphere?.StopDragFoley();
                player.PropMovementLocked = false;
                b07GateAttemptRunning = false;
            }
        }

        private void WorldF101(Transform source)
        {
            if (!transaction.AtRequiredPlace(player.Feet, RealityTransaction.WardClipboard))
            {
                ui.Caption("Lại gần mặt bảng kẹp trong phòng.", 2.7f, true);
                return;
            }
            if (State.chapter is ("CH01" or "CH02"))
            {
                OpenAn02Clipboard3D();
                return;
            }
            InspectRegisteredObservation(ObservationRegistry.F101Sheet, "LOC03", source: source, afterRead: Form);
        }

        private void ExamineFieldObject(SceneTarget target)
        {
            var item = target.fieldObject;
            var spec = item.Observation;
            string location = spec.AllowedLocations[0];
            if (spec.Id == Ch01FieldObjects.BinPedal && scene.PedalBin != null)
            {
                if (scene.PedalBin.HeldOpen) SetPedalBin(false);
                else SaveCheckpoint(() => casework.ObserveAsync(spec.Id, location), () => SetPedalBin(true));
                return;
            }
            if (spec.IsDocument)
            {
                InspectRegisteredObservation(spec.Id, location, source: target.transform);
                return;
            }

            SaveCheckpoint(() => casework.ObserveAsync(spec.Id, location), () =>
            {
                if (item.Cue != null) scene.atmosphere?.From(item.Cue, target.transform.position, .38f);
                if (target.inspectModel != null && inspector != null)
                {
                    bool handset = spec.Id == Ch01FieldObjects.Handset;
                    string contact = spec.Id switch
                    {
                        Ch01FieldObjects.Handset => "handsetCradle",
                        Ch01FieldObjects.Thermos => "ceramicContact",
                        "CH01_DRAWER_PENCIL" => "pencilTap",
                        "CH01_DRAWER_GAUZE" => "gauzeFold",
                        "CH01_DRAWER_CLIP" => "clipTouch",
                        _ => "drawerSlide"
                    };
                    var position = target.Contact;
                    scene.atmosphere?.From(contact, position, .65f);
                    inspector.Open(target.inspectModel, null, 1f, ActiveVolume(), observationId: spec.Id,
                        source: position, liftModel: true, pickupSeconds: handset ? .29f : .24f, standaloneCenter: true);
                    if (handset)
                    {
                        scene.atmosphere?.ListenToHandset();
                        ui.Caption("[Tín hiệu ngắt quãng, rồi nhiễu trong ống nghe]", 2.8f, aboveModal: true);
                    }
                    else if (!string.IsNullOrEmpty(spec.FactSummary))
                    {
                        ui.Caption(spec.FactSummary, 3.8f, aboveModal: true);
                    }
                    void PutDown() => StartCoroutine(ReturnHeldProp(position, contact));
                    void ShowPropLarge()
                    {
                        scene.atmosphere?.PutHandsetDown();
                        inspector.Close();
                        ui.Show(PlaceName(location), spec.Title, spec.FactSummary,
                            new[] { new ActionChoice("Đặt lại chỗ cũ", CloseModal) }, CloseModal, largePrint: true);
                    }
                    ui.ShowStandaloneOverlay(
                        "Kéo xoay · Cuộn thu phóng · L chữ lớn · Esc đặt lại",
                        PutDown,
                        onClose: () =>
                        {
                            scene.atmosphere?.PutHandsetDown();
                            inspector.Close();
                        },
                        microChips: new[]
                        {
                            new ActionChoice("Chữ lớn [L]", ShowPropLarge),
                            new ActionChoice("Đặt lại [Esc]", PutDown)
                        },
                        onLargePrintKey: ShowPropLarge);
                }
                else
                {
                    string summary = spec.FactSummary;
                    // B01 Flashlight glare / oblique light response on exterior enamel plaque & demolition notice (always readable!)
                    if (spec.Id == "CH01_GATE_PLAQUE")
                    {
                        summary += player.IsTorchOn
                            ? " Dưới ánh đèn pin chiếu thẳng, lớp men ướt loá nhẹ nhưng vẫn rõ từng chữ «BỆNH VIỆN AN SINH»."
                            : " Dưới ánh đèn đường ngoài cổng, mặt men cũ vẫn đọc rõ tên viện.";
                    }
                    else if (spec.Id == "CH01_DEMOLITION")
                    {
                        summary += player.IsTorchOn
                            ? " Ánh đèn rọi nghiêng làm nổi rõ dòng ngày bàn giao 18/11/2012 trên mặt giấy mới."
                            : " Mép giấy ẩm mưa khẽ phập phồng theo từng đợt gió ngoài đường.";
                    }
                    ui.Caption(summary, 4.4f, essential: true);
                }
            });
        }

        private IEnumerator ReturnHeldProp(Vector3 position, string contact)
        {
            if (busy || !inspector.IsInspecting) yield break;
            busy = true;
            ui.ModalInputBlocked = true;
            scene.atmosphere?.PutHandsetDown();
            yield return inspector.PutBack();
            scene.atmosphere?.From(contact, position, .72f);
            ui.ModalInputBlocked = false;
            busy = false;
            CloseModal();
        }

        private void SetPedalBin(bool open)
        {
            var bin = scene.PedalBin;
            if (bin == null || bin.HeldOpen == open) return;
            bin.SetOpen(open);
            scene.atmosphere?.From("enamelPedal", bin.transform.position, open ? .9f : .7f);
            if (open) ui.Caption("[Lò xo kéo nắp men]", 1.8f);
        }

        private static string TraceDescription(string detail) => detail switch
        {
            BlanketTrace => "Tấm chăn bông gấp vội cạnh góc rèm cùng đôi dép cỡ nhỏ đặt lệch bên mép sàn — chỗ giường này từng được sử dụng.",
            SlipperTrace => "Hai chiếc dép cao su cỡ nhỏ nằm lệch hướng bên mép sàn, cạnh góc chăn gấp vội.",
            _ => "Dấu chăn gấp vội và đôi dép nhỏ sau rèm cho thấy vị trí giường thứ tư từng được dùng."
        };

        private void ObserveBed4Trace(string detail, string label)
        {
            bool firstTime = !HypothesisService.HasExaminedInLayerB(State, ObservationRegistry.Bed4Traces);
            SaveCheckpoint(() => casework.ObserveAsync(ObservationRegistry.Bed4Traces, "LOC03", detail: detail), () =>
            {
                if (firstTime)
                    horrorDirector?.TriggerEmotionalStillness("EMPATHY_BED4_AN_TRACES", 7.5f, playSorrowResonance: true);
                ui.Toast(label, TraceDescription(detail), 4.8f);
            });
        }

        private bool TryRecordWardChange()
        {
            int revision = State.f101.revision;
            if (State.layer != Reality.B || revision <= 0 || revision > State.f101History.Count ||
                State.f101History[revision - 1].consequenceObserved || player.ExternalCameraControl ||
                IsAn02Clipboard3DActive || !Application.isFocused ||
                Time.unscaledTime < observeWardAgainAt ||
                !scene.CanSeeWardChange(State.f101.current, player.Eye.transform))
            {
                wardVisibleSeconds = 0;
                return false;
            }
            if (revision != wardSightRevision || lastWardSightFrame != Time.frameCount - 1)
                wardVisibleSeconds = 0f;
            wardSightRevision = revision;
            lastWardSightFrame = Time.frameCount;
            wardVisibleSeconds += Mathf.Min(Time.unscaledDeltaTime, .06f);
            if (wardVisibleSeconds < .42f) return false;
            wardVisibleSeconds = 0;
            observeWardAgainAt = Time.unscaledTime + 2f;
            SaveCheckpoint(() => casework.ObserveF101ConsequenceAsync(revision), () =>
                ui.Caption(State.f101.current switch
                {
                    FormStatus.Affirmed => "Vách che đã khép, hàng giường trước mặt thẳng tắp.",
                    FormStatus.Unverified => "Rèm vẫn còn đó. Phía sau còn một khoảng trống.",
                _ => "Rèm dạt hẳn sang bên. Hốc giường 4 lộ ra."
                }, 4f));
            return true;
        }
    }
}
