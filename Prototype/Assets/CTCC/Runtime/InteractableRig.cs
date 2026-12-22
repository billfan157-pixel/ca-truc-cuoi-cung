using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum WorldGripKind
    {
        DoorLever = 0,
        GatePicket = 1,
        DrawerPull = 2,
        CurtainCloth = 3,
        ChairRail = 4
    }

    internal struct WorldGripInfo
    {
        public string PropId;
        public WorldGripKind Kind;
        public Vector3 Point;
        public Vector3 Axis;       // Along the bar / lever / pull / fabric fold
        public Vector3 FaceNormal; // Outward normal toward Minh's side
        public float Openness01;
        public bool FromDrag;
    }

    /// <summary>
    /// Responsive physical interaction driver for hinged doors (DOOR-101, DOOR-STAFF),
    /// sliding hospital drawers (DRAWER-BED3, DRAWER-DESK, DRAWER-NURSE), track-anchored privacy curtains,
    /// and the rolling steel cabinet blocking Room 101 Store.
    /// Supports both accessible click/toggle AND optional hold-and-drag manual manipulation with
    /// believable resistance, smooth easing, and spatial foley cues.
    /// </summary>
    public sealed class InteractableRig : MonoBehaviour
    {
        public Transform curtainCloth;
        public Vector3 curtainClosedScale = Vector3.one;
        public Vector3 curtainOpenScale = new Vector3(0.28f, 1f, 1.26f);
        public Vector3 curtainClosedPos;
        public Vector3 curtainOpenPos;
        public bool curtainHasPosTrack;
        public bool curtainPulled;

        private sealed class DoorChannel
        {
            public Transform pivot;
            public Transform grip;
            public BoxCollider body;
            public PropTravel travel;
            public float currentAngle;
            public float targetAngle;
            public float maxOpenAngle;
            public float angularVelocity;
            public float rattleTime;
            public float rattleAmp;
            public bool moving;
            public EnvironmentalAudio latchOnContact;
        }

        private sealed class DrawerChannel
        {
            public Transform transform;
            public PropTravel travel;
            public Vector3 closedLocalPos;
            public Vector3 openLocalOffset;
            public Quaternion restRotation;
            public float openYaw;
            public float currentOpen;
            public float targetOpen;
            public float velocity;
            public bool moving;
            public EnvironmentalAudio stopOnContact;
            public float stopGain;
        }

        private readonly Dictionary<string, DoorChannel> doors = new(System.StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DrawerChannel> drawers = new(System.StringComparer.OrdinalIgnoreCase);

        private float curtainBlend;
        private float curtainTargetBlend;
        private float curtainVelocity;
        private float curtainDraftImpulse;
        private Quaternion curtainBaseRot = Quaternion.identity;
        private bool curtainBaseRotCaptured;
        private Transform cabinet;
        private Vector3 cabinetTarget;
        private Vector3 cabinetVelocity;
        private bool cabinetMoving;
        private bool reducedMotion;
        private static readonly int IdClothDraftImpulse = Shader.PropertyToID("_CtccClothDraftImpulse");

        // Active hold-and-drag state
        private string draggingId;
        private Transform dragFrame;
        private Vector3 dragContact;
        private Vector3 dragAxisLocal;
        private Vector3 dragNormalLocal;

        // Visual-only single-press [E] prop motion hand tracking (strictly separate from IsDragging!).
        private string drivenVisualId;
        private Transform drivenVisualFrame;
        private Vector3 drivenVisualContact;
        private Vector3 drivenVisualAxisLocal;
        private Vector3 drivenVisualNormalLocal;

        // Preserve the actual point selected by the player, even on moving leaves
        // and cloth whose scale changes during a pull. No effect on drag physics.
        internal bool TryGetDragContact(out Vector3 point)
        {
            point = default;
            if (!IsDragging || !dragFrame) return false;
            point = dragFrame.TransformPoint(dragContact);
            return true;
        }

        internal bool TryGetActivePropGrip(out WorldGripInfo info)
        {
            info = default;
            if (IsDragging && dragFrame)
            {
                info = new WorldGripInfo
                {
                    PropId = draggingId,
                    Kind = ClassifyGrip(draggingId),
                    Point = dragFrame.TransformPoint(dragContact),
                    Axis = dragFrame.TransformDirection(dragAxisLocal).normalized,
                    FaceNormal = dragFrame.TransformDirection(dragNormalLocal).normalized,
                    Openness01 = GetDragOpenness01(draggingId),
                    FromDrag = true
                };
                return true;
            }
            if (!string.IsNullOrEmpty(drivenVisualId) && drivenVisualFrame)
            {
                info = new WorldGripInfo
                {
                    PropId = drivenVisualId,
                    Kind = ClassifyGrip(drivenVisualId),
                    Point = drivenVisualFrame.TransformPoint(drivenVisualContact),
                    Axis = drivenVisualFrame.TransformDirection(drivenVisualAxisLocal).normalized,
                    FaceNormal = drivenVisualFrame.TransformDirection(drivenVisualNormalLocal).normalized,
                    Openness01 = GetDragOpenness01(drivenVisualId),
                    FromDrag = false
                };
                return true;
            }
            return false;
        }

        internal void SetDrivenVisual(string id, Transform view)
        {
            if (string.IsNullOrEmpty(id) || view == null)
            {
                ClearDrivenVisual();
                return;
            }
            Transform frame = id == "CURTAIN-101" ? curtainCloth :
                doors.TryGetValue(id, out var leaf) ? leaf.pivot :
                drawers.TryGetValue(id, out var dr) ? dr.transform : null;
            if (!frame) { ClearDrivenVisual(); return; }
            drivenVisualId = id;
            drivenVisualFrame = frame;
            ResolveVisualGripFrame(id, frame, view.position, frame.position, out Vector3 worldPt, out Vector3 worldAxis, out Vector3 worldNorm);
            drivenVisualContact = frame.InverseTransformPoint(worldPt);
            drivenVisualAxisLocal = frame.InverseTransformDirection(worldAxis).normalized;
            drivenVisualNormalLocal = frame.InverseTransformDirection(worldNorm).normalized;
        }

        internal void ClearDrivenVisual()
        {
            drivenVisualId = null;
            drivenVisualFrame = null;
        }

        private static WorldGripKind ClassifyGrip(string id) => id switch
        {
            "DOOR-101" or "DOOR-STAFF" => WorldGripKind.DoorLever,
            "GATE-CONG" => WorldGripKind.GatePicket,
            "CURTAIN-101" => WorldGripKind.CurtainCloth,
            "CHAIR-STAFF" => WorldGripKind.ChairRail,
            _ => WorldGripKind.DrawerPull
        };
        private Vector2 dragAxis;
        private float dragLimit;
        private float nextDragSound;
        private float dragTravelAccum;
        private bool motionObstructed;

        public bool IsDragging => !string.IsNullOrEmpty(draggingId);
        public string DraggingId => draggingId ?? "";
        public float CurtainOpenness => curtainBlend;
        internal bool MotionObstructed => motionObstructed;

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        public void ResetSessionProps()
        {
            draggingId = null;
            dragFrame = null;
            ClearDrivenVisual();
            ResetCurtainPose();
            foreach (var kv in drawers)
            {
                var dr = kv.Value;
                if (dr.transform == null) continue;
                dr.currentOpen = 0f;
                dr.targetOpen = 0f;
                dr.velocity = 0f;
                dr.moving = false;
                dr.stopOnContact = null;
                PlaceSlide(dr, 0f);
            }
            if (doors.TryGetValue("DOOR-STAFF", out var staff) && staff.pivot != null)
            {
                staff.currentAngle = 0f;
                staff.targetAngle = 0f;
                staff.angularVelocity = staff.rattleTime = 0f;
                staff.moving = false;
                staff.latchOnContact = null;
                staff.pivot.localRotation = Quaternion.identity;
            }
            Physics.SyncTransforms();
        }

        public void ConfigureCabinet(Transform cab, Vector3 initialPos)
        {
            cabinet = cab;
            cabinetTarget = initialPos;
            cabinetMoving = false;
            if (cabinet != null) cabinet.localPosition = initialPos;
        }

        public void ConfigureCurtain(Transform cloth, Vector3 closedScale, Vector3 openScale, Vector3 closedPos, Vector3 openPos, bool hasPosTrack = true)
        {
            if (curtainCloth != cloth) curtainBaseRotCaptured = false;
            curtainCloth = cloth;
            curtainClosedScale = closedScale;
            curtainOpenScale = openScale;
            curtainClosedPos = closedPos;
            curtainOpenPos = openPos;
            curtainHasPosTrack = hasPosTrack;
            ResetCurtainPose();
        }

        internal void ResetCurtainPose()
        {
            if (draggingId == "CURTAIN-101") { draggingId = null; dragFrame = null; }
            curtainDraftImpulse = 0f;
            SetCurtainPulled(false, instant: true);
        }

        public void ConfigureDoor(Transform pivot, float initialAngle) =>
            ConfigureDoor("DOOR-101", pivot, initialAngle, initialAngle != 0f ? initialAngle : 102f);

        public void ConfigureDoor(string id, Transform pivot, float initialAngle, float maxOpenAngle)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (pivot == null) { doors.Remove(id); return; }
            var grip = FindGrip(pivot, id);
            var body = FindSolidBox(pivot);
            doors[id] = new DoorChannel
            {
                pivot = pivot,
                body = body,
                grip = grip != null ? grip.handhold ?? grip.transform : null,
                travel = new PropTravel(pivot, body, pivot.localPosition,
                    Quaternion.identity, Vector3.zero, maxOpenAngle),
                currentAngle = initialAngle,
                targetAngle = initialAngle,
                maxOpenAngle = maxOpenAngle,
                moving = false
            };
            pivot.localRotation = Quaternion.Euler(0f, initialAngle, 0f);
        }

        public void ConfigureDrawer(string id, Transform drawer, Vector3 closedLocalPos, Vector3 openLocalOffset, float openYaw = 0f)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (drawer == null) { drawers.Remove(id); return; }
            // These two scenes also ship in older Players with the pull facing
            // into the cabinet. Orient just the rendered holder like DRAWER-NURSE.
            Transform visual = id == "DRAWER-DESK" ? drawer.Find("CTCC_LOC02_DeskDrawer") :
                id == "DRAWER-BED3" ? drawer.Find("CTCC_LOC03_Bed3Drawer") : null;
            if (visual) visual.localRotation = Quaternion.Euler(0, 180f, 0);
            BoxCollider body = FindSolidBox(drawer);
            if (body == null && FindGrip(drawer, id) is SceneTarget grip)
                body = grip.GetComponent<BoxCollider>();
            drawers[id] = new DrawerChannel
            {
                transform = drawer,
                travel = new PropTravel(drawer, body, closedLocalPos, drawer.localRotation, openLocalOffset, openYaw),
                closedLocalPos = closedLocalPos,
                openLocalOffset = openLocalOffset,
                restRotation = drawer.localRotation,
                openYaw = openYaw,
                currentOpen = 0f,
                targetOpen = 0f,
                moving = false
            };
            drawer.localPosition = closedLocalPos;
        }

        private static SceneTarget FindGrip(Transform root, string id)
        {
            foreach (var target in root.GetComponentsInChildren<SceneTarget>(true))
                if (target.id == id) return target;
            return null;
        }

        private static BoxCollider FindSolidBox(Transform root)
        {
            foreach (var box in root.GetComponentsInChildren<BoxCollider>(true))
                if (!box.isTrigger && box.gameObject.layer == HospitalScene.SolidLayer) return box;
            return null;
        }

        public bool IsDrawerOpen(string id) =>
            !string.IsNullOrEmpty(id) && drawers.TryGetValue(id, out var ch) &&
                ch.targetOpen > 0.5f && ch.currentOpen > 0.54f;

        public bool IsDoorOpen(string id) =>
            !string.IsNullOrEmpty(id) && doors.TryGetValue(id, out var ch) && Mathf.Abs(ch.targetAngle) > 12f;

        public bool ToggleDrawer(string id, EnvironmentalAudio audioBus, bool instant = false, bool quiet = false)
        {
            if (string.IsNullOrEmpty(id) || !drawers.TryGetValue(id, out var ch) || ch.transform == null)
                return false;
            ch.targetOpen = ch.targetOpen > 0.5f ? 0f : 1f;
            ch.stopOnContact = !instant && id != "CHAIR-STAFF" ? audioBus : null;
            ch.stopGain = quiet ? .20f : ch.targetOpen > .5f ? .42f : .62f;
            if (instant || reducedMotion)
            {
                ch.currentOpen = ch.targetOpen;
                PlaceSlide(ch, ch.currentOpen);
                ch.moving = false;
                Physics.SyncTransforms();
            }
            else
            {
                ch.moving = true;
            }
            if (quiet && id == "DRAWER-NURSE")
            {
                audioBus?.From("latchClick", ch.transform.position, 0.58f);
                audioBus?.From("drawerSlide", ch.transform.position, 0.34f);
            }
            else
            {
                audioBus?.From(id == "CHAIR-STAFF" ? "chairScrape" : "drawerSlide", ch.transform.position,
                    ch.targetOpen > 0.5f ? (id == "DRAWER-NURSE" ? 0.94f : 0.82f) : 0.64f);
            }
            if (!ch.moving) SoundDrawerStop(ch);
            return ch.targetOpen > 0.5f;
        }

        /// <summary>
        /// Tactile locked-door handle jiggle &amp; recoil animation (honors ReducedMotion by playing crisp rattle SFX without visual shake).
        /// </summary>
        public void RattleDoor(string id, EnvironmentalAudio audioBus, Vector3 fallbackSoundPos)
        {
            Vector3 soundPos = fallbackSoundPos;
            if (!string.IsNullOrEmpty(id) && doors.TryGetValue(id, out var ch) && ch.pivot != null)
            {
                soundPos = ch.pivot.position + Vector3.up * 1.12f;
                if (!reducedMotion && Mathf.Abs(ch.currentAngle) < 2.5f)
                {
                    ch.rattleTime = 0.42f;
                    ch.rattleAmp = 2.1f;
                }
            }
            audioBus?.From("lockedRattle", soundPos, 0.88f);
        }

        public bool ToggleDoor(string id, EnvironmentalAudio audioBus, bool instant = false)
        {
            if (string.IsNullOrEmpty(id) || !doors.TryGetValue(id, out var ch) || ch.pivot == null)
                return false;
            float ratio = Mathf.Abs(ch.targetAngle) / Mathf.Max(1f, Mathf.Abs(ch.maxOpenAngle));
            bool open = ratio < 0.35f;
            MoveDoor(id, ch.pivot, open ? ch.maxOpenAngle : 0f, instant, audioBus);
            return open;
        }

        /// <summary>
        /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-3): Finds the nearest closed interior swing door within range
        /// so the Hunter AI can physically creak doors open to inspect behind them (excludes locked outer gate).
        /// </summary>
        public bool TryFindNearestClosedDoor(Vector3 worldPos, float maxDist, out string doorId, out Vector3 doorPos)
        {
            doorId = null;
            doorPos = default;
            float bestSqr = maxDist * maxDist;
            foreach (var kv in doors)
            {
                if (string.Equals(kv.Key, "GATE-CONG", System.StringComparison.OrdinalIgnoreCase)) continue;
                var ch = kv.Value;
                if (ch?.pivot == null || !ch.pivot.gameObject.activeInHierarchy) continue;
                float ratio = Mathf.Abs(ch.currentAngle) / Mathf.Max(1f, Mathf.Abs(ch.maxOpenAngle));
                if (ratio >= 0.35f) continue;
                Vector3 p = ch.pivot.position;
                if (Mathf.Abs(p.y - worldPos.y) > 1.85f) continue;
                float d2 = (p - worldPos).sqrMagnitude;
                if (d2 <= bestSqr)
                {
                    bestSqr = d2;
                    doorId = kv.Key;
                    doorPos = p;
                }
            }
            return doorId != null;
        }

        public bool OpenDoorFromAi(string doorId, float normalizedTarget, EnvironmentalAudio audioBus)
        {
            if (string.IsNullOrEmpty(doorId) || !doors.TryGetValue(doorId, out var ch) || ch?.pivot == null)
                return false;
            float clamped = Mathf.Clamp01(normalizedTarget);
            MoveDoor(doorId, ch.pivot, ch.maxOpenAngle * clamped, instant: false, audioBus);
            return true;
        }

        public bool SetDoorCrackForGaze(string doorId, float normalizedTarget)
        {
            if (string.IsNullOrEmpty(doorId) || !doors.TryGetValue(doorId, out var ch) || ch?.pivot == null)
                return false;
            float curRatio = Mathf.Abs(ch.currentAngle) / Mathf.Max(1f, Mathf.Abs(ch.maxOpenAngle));
            if (curRatio > 0.12f) return false;
            float target = ch.maxOpenAngle * Mathf.Clamp(normalizedTarget, 0.12f, 0.35f);
            ch.currentAngle = target;
            ch.targetAngle = target;
            ch.angularVelocity = 0f;
            ch.moving = false;
            ch.pivot.localRotation = Quaternion.Euler(0f, target, 0f);
            Physics.SyncTransforms();
            return true;
        }

        public void MoveCabinet(Vector3 target, bool instant, EnvironmentalAudio audioBus)
        {
            cabinetTarget = target;
            if (cabinet == null) return;
            if (instant || reducedMotion)
            {
                cabinet.localPosition = target;
                cabinetMoving = false;
                Physics.SyncTransforms();
                return;
            }
            if ((cabinet.localPosition - target).sqrMagnitude > 0.01f)
            {
                cabinetMoving = true;
                audioBus?.From("cabinetRoll", cabinet.position + Vector3.up * 0.8f);
            }
        }

        public void MoveDoor(Transform pivot, float targetAngle, bool instant, EnvironmentalAudio audioBus) =>
            MoveDoor("DOOR-101", pivot, targetAngle, instant, audioBus);

        public void MoveDoor(string id, Transform pivot, float targetAngle, bool instant, EnvironmentalAudio audioBus)
        {
            if (pivot == null || string.IsNullOrEmpty(id)) return;
            if (!doors.TryGetValue(id, out var ch))
            {
                ConfigureDoor(id, pivot, 0f, Mathf.Abs(targetAngle) > 1f ? targetAngle : 102f);
                ch = doors[id];
            }
            ch.pivot = pivot;
            float travel = Mathf.Abs(Mathf.DeltaAngle(ch.currentAngle, targetAngle));
            ch.targetAngle = targetAngle;
            ch.latchOnContact = !instant && Mathf.Abs(targetAngle) < .25f && travel > .25f ? audioBus : null;
            if (instant || reducedMotion)
            {
                ch.currentAngle = targetAngle;
                ch.angularVelocity = ch.rattleTime = 0f;
                ch.pivot.localRotation = Quaternion.Euler(0f, targetAngle, 0f);
                ch.moving = false;
                Physics.SyncTransforms();
                SoundDoorLatch(ch);
                return;
            }
            if (travel > .25f)
            {
                ch.moving = true;
                if (travel > 4.5f)
                    audioBus?.From("doorCreak", ch.pivot.position + Vector3.up * 1.1f, Mathf.Abs(targetAngle) > 10f ? 1f : .52f);
            }
        }

        private static void SoundDoorLatch(DoorChannel door, float closingSpeed = -1f)
        {
            float velScale = closingSpeed >= 0f
                ? Mathf.Lerp(0.46f, 0.92f, Mathf.InverseLerp(8f, 150f, closingSpeed))
                : 0.74f;
            door.latchOnContact?.From("doorLatch", door.pivot.position + Vector3.up * 1.1f, velScale);
            door.latchOnContact = null;
        }

        private static void SoundDrawerStop(DrawerChannel drawer, float impactSpeed = -1f)
        {
            float velScale = impactSpeed >= 0f
                ? Mathf.Lerp(0.55f, 1.05f, Mathf.InverseLerp(0.15f, 2.4f, impactSpeed))
                : 1.0f;
            drawer.stopOnContact?.From("drawerStop", drawer.transform.position, drawer.stopGain * velScale);
            drawer.stopOnContact = null;
        }

        public bool ToggleCurtain(EnvironmentalAudio audioBus)
        {
            SetCurtainAmount(curtainPulled ? 0f : 1f, audioBus);
            return curtainPulled;
        }

        internal void SetCurtainAmount(float amount, EnvironmentalAudio audioBus)
        {
            curtainTargetBlend = Mathf.Clamp01(amount);
            curtainPulled = curtainTargetBlend > .5f;
            if (curtainCloth != null)
                audioBus?.From("curtainSlide", curtainCloth.position);
            if (reducedMotion)
            {
                curtainBlend = curtainTargetBlend;
                ApplyCurtainPose();
            }
        }

        public void SetCurtainPulled(bool pulled, bool instant = false)
        {
            curtainPulled = pulled;
            curtainTargetBlend = pulled ? 1f : 0f;
            if (instant || reducedMotion)
            {
                curtainBlend = curtainTargetBlend;
                ApplyCurtainPose();
            }
        }

        /// <summary>
        /// Deferred dread micro-shift (Upgrade #2): subtly draws an opened Bed-4 curtain partially shut
        /// right as the player lowers an inspected document.
        /// </summary>
        public bool NudgeCurtainClosed(float delta, EnvironmentalAudio audioBus)
        {
            if (curtainCloth == null || draggingId == "CURTAIN-101") return false;
            float next = Mathf.Clamp01(curtainTargetBlend - Mathf.Clamp(delta, 0.12f, 0.50f));
            if (Mathf.Abs(next - curtainTargetBlend) < 0.04f) return false;
            curtainTargetBlend = next;
            curtainPulled = curtainTargetBlend > 0.5f;
            if (reducedMotion)
            {
                curtainBlend = curtainTargetBlend;
                ApplyCurtainPose();
            }
            else
            {
                curtainDraftImpulse = Mathf.Max(curtainDraftImpulse, 0.65f);
            }
            audioBus?.From("curtainSlide", curtainCloth.position, 0.42f);
            return true;
        }

        public void PulseCurtainDraft()
        {
            if (reducedMotion || curtainCloth == null) return;
            curtainDraftImpulse = 1f;
        }

        public float GetDoorAngle(string id) =>
            !string.IsNullOrEmpty(id) && doors.TryGetValue(id, out var ch) ? ch.currentAngle : 0f;

        public float GetDragOpenness01(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0f;
            if (id == "CURTAIN-101") return Mathf.Clamp01(curtainBlend);
            if (drawers.TryGetValue(id, out var dr)) return Mathf.Clamp01(dr.currentOpen);
            if (doors.TryGetValue(id, out var door))
            {
                float maxMag = Mathf.Max(1f, Mathf.Abs(door.maxOpenAngle));
                return Mathf.Clamp01(Mathf.Abs(door.currentAngle) / maxMag);
            }
            return 0f;
        }

        internal float IntendedOpenness(string id)
        {
            if (id == "CURTAIN-101") return curtainTargetBlend;
            if (drawers.TryGetValue(id, out var drawer)) return drawer.targetOpen;
            if (doors.TryGetValue(id, out var door))
                return Mathf.Clamp01(Mathf.Abs(door.targetAngle) / Mathf.Max(1f, Mathf.Abs(door.maxOpenAngle)));
            return 0f;
        }

        internal void RestorePose(string id, float openness)
        {
            if (id == "CURTAIN-101")
            {
                curtainTargetBlend = curtainBlend = openness;
                curtainPulled = openness > 0.5f;
                curtainDraftImpulse = 0f;
                ApplyCurtainPose();
            }
            else if (drawers.TryGetValue(id, out var drawer) && drawer.transform != null)
            {
                drawer.targetOpen = drawer.currentOpen = openness;
                drawer.velocity = 0f;
                drawer.stopOnContact = null;
                drawer.moving = false;
                PlaceSlide(drawer, openness);
            }
            else if (doors.TryGetValue(id, out var door))
            {
                MoveDoor(id, door.pivot, door.maxOpenAngle * openness, true, null);
            }
            Physics.SyncTransforms();
        }

        internal List<(string Id, float Openness)> CapturePoses()
        {
            var poses = new List<(string, float)>(doors.Count + drawers.Count + 1);
            foreach (var item in doors)
                if (item.Value.pivot != null) poses.Add((item.Key, GetDragOpenness01(item.Key)));
            foreach (var item in drawers)
                if (item.Value.transform != null) poses.Add((item.Key, item.Value.currentOpen));
            if (curtainCloth != null) poses.Add(("CURTAIN-101", curtainBlend));
            return poses;
        }

        internal void RestorePoses(List<(string Id, float Openness)> poses)
        {
            foreach (var pose in poses) RestorePose(pose.Id, pose.Openness);
        }

        private static void PlaceSlide(DrawerChannel drawer, float openness)
        {
            drawer.transform.localPosition = drawer.closedLocalPos + drawer.openLocalOffset * openness;
            drawer.transform.localRotation = drawer.restRotation * Quaternion.Euler(0f, drawer.openYaw * openness, 0f);
        }

        internal bool BeginManualMotion(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            bool available = id == "CURTAIN-101" ? curtainCloth != null :
                doors.TryGetValue(id, out var door) ? door.pivot != null :
                drawers.TryGetValue(id, out var drawer) && drawer.transform != null;
            if (!available) return false;

            // Take ownership from any scripted motor at its live pose.
            RestorePose(id, GetDragOpenness01(id));
            dragTravelAccum = 0f;
            nextDragSound = 0f;
            motionObstructed = false;
            return true;
        }

        // Focus volumes are deliberately easier to hit than the sculpted pulls.
        // Resolve the nearest side once, then carry its local anchor, bar axis & face normal with the prop.
        private void ResolveVisualGripFrame(string id, Transform frame, Vector3 eye, Vector3 fallback,
            out Vector3 worldPoint, out Vector3 worldAxis, out Vector3 worldNormal)
        {
            worldPoint = fallback;
            worldAxis = Vector3.right;
            worldNormal = (eye - fallback);
            worldNormal.y = 0f;
            worldNormal = worldNormal.sqrMagnitude > 1e-4f ? worldNormal.normalized : Vector3.forward;

            if (doors.TryGetValue(id, out var leaf) && leaf.body)
            {
                Vector3 center = leaf.body.transform.TransformPoint(leaf.body.center);
                Vector3 along = Vector3.ProjectOnPlane(center - leaf.pivot.position, Vector3.up).normalized;
                Vector3 normal = Vector3.Cross(along, Vector3.up).normalized;
                if (Vector3.Dot(eye - center, normal) < 0f) normal = -normal;
                worldNormal = normal;
                if (id == "GATE-CONG")
                {
                    worldPoint = center - along * .02f + Vector3.up * .020f;
                    worldAxis = Vector3.up;
                    return;
                }
                if (id == "DOOR-101" || id == "DOOR-STAFF")
                {
                    bool ward = id == "DOOR-101";
                    // Blender measured lever bar center: y = ±0.083m from door center, z = 1.020m, length ~142mm along door width.
                    worldPoint = leaf.pivot.position + along * (ward ? .995f : .768f)
                        + Vector3.up * 1.020f + normal * (ward ? .084f : .083f);
                    worldAxis = along;
                    return;
                }
            }
            if (id == "DRAWER-NURSE" || id == "DRAWER-DESK" || id == "DRAWER-BED3")
            {
                var slide = drawers[id];
                var direction = slide.openLocalOffset;
                if (slide.transform.parent) direction = slide.transform.parent.TransformVector(direction);
                Vector3 pullOut = direction.sqrMagnitude > 1e-5f ? direction.normalized : worldNormal;
                worldNormal = pullOut;
                worldAxis = Vector3.Cross(Vector3.up, pullOut).normalized;
                if (id == "DRAWER-BED3")
                {
                    worldPoint = slide.transform.position + pullOut * (.188f * .88f) + Vector3.up * (.004f * 1.04f);
                    return;
                }
                bool nurse = id == "DRAWER-NURSE";
                worldPoint = slide.transform.position + pullOut * (nurse ? .1945f : .17112f)
                    - Vector3.up * (nurse ? .012f : .01104f);
                return;
            }
            if (id == "CHAIR-STAFF" && frame)
            {
                worldPoint = frame.TransformPoint(0, .818f, .218f);
                worldAxis = frame.right;
                worldNormal = (eye - worldPoint);
                worldNormal.y = 0f;
                worldNormal = worldNormal.sqrMagnitude > 1e-4f ? worldNormal.normalized : frame.forward;
                return;
            }
            if (id == "CURTAIN-101")
            {
                worldPoint = fallback;
                worldAxis = Vector3.up;
                return;
            }
        }

        public bool BeginDrag(string id, Transform view = null, Vector3 contact = default, float limit = 1f)
        {
            if (IsDragging || !BeginManualMotion(id)) return false;
            ClearDrivenVisual();
            draggingId = id;
            dragLimit = Mathf.Clamp01(limit);
            dragAxis = new Vector2(1f, -.55f).normalized;
            dragFrame = null;
            if (view == null) return true;
            dragFrame = id == "CURTAIN-101" ? curtainCloth :
                doors.TryGetValue(id, out var leaf) ? leaf.pivot : drawers[id].transform;
            if (dragFrame)
            {
                ResolveVisualGripFrame(id, dragFrame, view.position, contact, out Vector3 worldPt, out Vector3 worldAxis, out Vector3 worldNorm);
                dragContact = dragFrame.InverseTransformPoint(worldPt);
                dragAxisLocal = dragFrame.InverseTransformDirection(worldAxis).normalized;
                dragNormalLocal = dragFrame.InverseTransformDirection(worldNorm).normalized;
            }

            Vector3 direction;
            if (id == "CURTAIN-101")
            {
                Vector3 slide = curtainOpenPos - curtainClosedPos;
                direction = curtainCloth.parent != null ? curtainCloth.parent.TransformVector(slide) : slide;
            }
            else
            {
                var travel = doors.TryGetValue(id, out var door) ? door.travel : drawers[id].travel;
                direction = travel.OpeningDirection(contact, GetDragOpenness01(id));
            }
            Vector3 viewDirection = view.InverseTransformDirection(direction.normalized);
            // Vertical mouse motion supplies depth when the grip moves toward or away from the eye.
            float vertical = Mathf.Abs(viewDirection.y) > .55f
                ? viewDirection.y : viewDirection.z + viewDirection.y * .25f;
            Vector2 projected = new(viewDirection.x, vertical);
            if (projected.sqrMagnitude > .01f) dragAxis = projected.normalized;
            return true;
        }

        public void UpdateDrag(Vector2 mouseDelta, EnvironmentalAudio audioBus, CharacterController player = null)
        {
            if (!IsDragging) return;
            float stroke = Vector2.Dot(mouseDelta, dragAxis);
            if (Mathf.Abs(stroke) < .1f)
            {
                audioBus?.StopDragFoley();
                return;
            }

            float before = GetDragOpenness01(draggingId);
            float friction = draggingId switch
            {
                "CURTAIN-101" => 1.12f,
                "CHAIR-STAFF" => .69f,
                "GATE-CONG" => .66f,
                "DOOR-101" or "DOOR-STAFF" => Mathf.Lerp(.60f, .93f, Mathf.InverseLerp(0f, .12f, before)),
                _ => Mathf.Lerp(.75f, 1.04f, Mathf.InverseLerp(0f, .16f, before))
            };
            bool gate = draggingId == "GATE-CONG";
            float maxStep = gate ? .027f : .065f;
            float change = Mathf.Clamp(stroke * (gate ? .0013f : .004f), -maxStep, maxStep) * friction;
            MoveManually(draggingId, Mathf.Clamp(before + change, 0f, dragLimit), player, audioBus,
                Time.unscaledDeltaTime, quiet: false);
        }

        internal float MoveManually(string id, float requested, CharacterController player,
            EnvironmentalAudio audioBus, float dt, bool quiet)
        {
            bool door = doors.TryGetValue(id, out var hinge);
            bool drawer = drawers.TryGetValue(id, out var slide);
            var travel = door ? hinge.travel : drawer ? slide.travel : null;
            float before = GetDragOpenness01(id);
            requested = Mathf.Clamp01(requested);
            float after = travel?.Limit(before, requested, player) ?? requested;
            bool hit = Mathf.Abs(after - requested) > .0001f;
            if (Mathf.Abs(after - before) > .00001f)
            {
                if (id == "CURTAIN-101")
                {
                    curtainTargetBlend = curtainBlend = after;
                    curtainPulled = after > .5f;
                    if (!reducedMotion)
                        curtainDraftImpulse = Mathf.Min(.70f, curtainDraftImpulse + Mathf.Abs(after - before) * 1.85f);
                    ApplyCurtainPose();
                }
                else
                {
                    RestorePose(id, after);
                }
            }

            Vector3 contact = door
                ? (hinge.grip != null ? hinge.grip.position : hinge.pivot.position + Vector3.up * 1.1f)
                : drawer ? slide.transform.position : curtainCloth.position;
            float delta = Mathf.Abs(after - before);
            bool cloth = id == "CURTAIN-101";
            bool chair = id == "CHAIR-STAFF";
            float speed = door ? delta * Mathf.Abs(hinge.maxOpenAngle) / 70f :
                delta * (travel?.SlideMeters ?? .6f) / .48f;
            speed = Mathf.Clamp01(speed / Mathf.Max(dt, .008f));
            float gain = Mathf.Lerp(.18f, .70f, speed) * (quiet ? .47f : 1f);

            if (delta > .0003f && door && before <= .012f && after > .012f)
                audioBus?.From(id == "GATE-CONG" ? "lockedRattle" : "latchClick", contact, gain);
            else if (delta > .0003f && id == "DRAWER-NURSE" && before <= .025f && after > .025f)
                audioBus?.From("latchClick", contact, quiet ? .24f : gain);

            if (hit || delta <= .0003f || cloth || chair)
                audioBus?.StopDragFoley();
            else
                audioBus?.UpdateDragFoley(isDrawer: drawer, contact, speed, quiet ? .45f : 1f);

            if (hit && !motionObstructed)
            {
                if (door) audioBus?.FromFiltered("doorBump", contact, gain * .65f, 1450f);
                else audioBus?.From(chair ? "chairScrape" : "drawerStop", contact, gain * .65f);
            }
            else if (!hit && delta > .0003f)
            {
                if (door && after == 0f)
                    audioBus?.From("doorLatch", contact, gain);
                else if (drawer && !chair && (after == 0f || after == 1f))
                    audioBus?.From("drawerStop", contact, gain);
                else if (chair || cloth)
                {
                    dragTravelAccum += delta;
                    if (dragTravelAccum >= .06f && Time.unscaledTime >= nextDragSound)
                    {
                        audioBus?.From(chair ? "chairScrape" : "curtainSlide", contact, gain);
                        dragTravelAccum = 0f;
                        nextDragSound = Time.unscaledTime + .28f;
                    }
                }
            }
            motionObstructed = hit;
            return after;
        }

        public void EndDrag(EnvironmentalAudio audioBus)
        {
            audioBus?.StopDragFoley();
            draggingId = null;
            dragFrame = null;
            motionObstructed = false;
        }

        private float lastSyncedCurtainBlend = -1f;

        private void ApplyCurtainPose()
        {
            if (curtainCloth == null) return;
            if (!curtainBaseRotCaptured)
            {
                curtainBaseRot = curtainCloth.localRotation;
                curtainBaseRotCaptured = true;
            }
            float ease = curtainBlend * curtainBlend * (3f - 2f * curtainBlend);
            curtainCloth.localScale = Vector3.Lerp(curtainClosedScale, curtainOpenScale, ease);
            if (curtainHasPosTrack)
                curtainCloth.localPosition = Vector3.Lerp(curtainClosedPos, curtainOpenPos, ease);
            if (curtainDraftImpulse > 0.001f)
            {
                float sway = Mathf.Sin(Time.time * 5.2f) * curtainDraftImpulse * 3.8f;
                curtainCloth.localRotation = curtainBaseRot * Quaternion.Euler(sway, 0f, sway * 0.4f);
            }
            else
            {
                curtainCloth.localRotation = curtainBaseRot;
            }
            // Only flush full physics transform tree when curtain openness actually moves (not during visual idle breeze sway!).
            if (Mathf.Abs(curtainBlend - lastSyncedCurtainBlend) > 0.002f)
            {
                lastSyncedCurtainBlend = curtainBlend;
                Physics.SyncTransforms();
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool syncPhysics = false;

            if (curtainDraftImpulse > 0f)
                curtainDraftImpulse = Mathf.MoveTowards(curtainDraftImpulse, 0f, dt * 0.42f);
            Shader.SetGlobalFloat(IdClothDraftImpulse, reducedMotion ? 0f : curtainDraftImpulse);

            if (curtainCloth != null && draggingId != "CURTAIN-101")
            {
                float target = curtainTargetBlend;
                if (Mathf.Abs(curtainBlend - target) > 0.001f || Mathf.Abs(curtainVelocity) > 0.01f || curtainDraftImpulse > 0.001f)
                {
                    if (reducedMotion)
                    {
                        curtainBlend = target;
                        curtainVelocity = 0f;
                    }
                    else
                    {
                        // DEC-WORLD-20 P2-8: Track-ring inertia & billowing fabric follow-through wave
                        float prevBlend = curtainBlend;
                        curtainBlend = Mathf.SmoothDamp(curtainBlend, target, ref curtainVelocity, 0.24f, 2.2f, dt);
                        curtainDraftImpulse = Mathf.Clamp01(Mathf.Max(curtainDraftImpulse, Mathf.Abs(curtainBlend - prevBlend) * 6.5f));
                        if (Mathf.Abs(curtainBlend - target) < 0.0015f && Mathf.Abs(curtainVelocity) < 0.02f)
                        {
                            curtainBlend = target;
                            curtainVelocity = 0f;
                        }
                    }
                    ApplyCurtainPose();
                }
            }

            if (cabinetMoving && cabinet != null)
            {
                // DEC-WORLD-20 P2-8: Heavy rolling steel medical cabinet caster inertia & damped stop
                cabinet.localPosition = Vector3.SmoothDamp(cabinet.localPosition, cabinetTarget, ref cabinetVelocity,
                    reducedMotion ? 0.04f : 0.36f, 1.35f, dt);
                if ((cabinet.localPosition - cabinetTarget).sqrMagnitude < 0.0004f && cabinetVelocity.sqrMagnitude < 0.001f)
                {
                    cabinet.localPosition = cabinetTarget;
                    cabinetVelocity = Vector3.zero;
                    cabinetMoving = false;
                }
                syncPhysics = true;
            }

            foreach (var kv in doors)
            {
                var d = kv.Value;
                if (d.pivot == null || draggingId == kv.Key) continue;
                if (d.rattleTime > 0f)
                {
                    d.rattleTime = Mathf.Max(0f, d.rattleTime - dt);
                    float decay = d.rattleTime / 0.42f;
                    float jiggle = Mathf.Sin((0.42f - d.rattleTime) * 44f) * d.rattleAmp * decay;
                    d.pivot.localRotation = Quaternion.Euler(0f, d.currentAngle + jiggle, 0f);
                    if (d.rattleTime <= 0.001f)
                        d.pivot.localRotation = Quaternion.Euler(0f, d.currentAngle, 0f);
                    continue;
                }
                if (!d.moving) continue;
                // DEC-WORLD-20 P2-8: Mass-aware physical hinge dynamics (heavy iron gate vs solid ironwood ward door!)
                bool isHeavyGate = string.Equals(kv.Key, "GATE-CONG", System.StringComparison.OrdinalIgnoreCase);
                float smoothTime = reducedMotion ? 0.04f : (isHeavyGate ? 0.34f : 0.24f);
                float maxSpeed = isHeavyGate ? 155f : 230f;
                float prevAngVel = Mathf.Abs(d.angularVelocity);
                d.currentAngle = Mathf.SmoothDampAngle(d.currentAngle, d.targetAngle, ref d.angularVelocity, smoothTime, maxSpeed, dt);
                d.pivot.localRotation = Quaternion.Euler(0f, d.currentAngle, 0f);
                if (Mathf.Abs(Mathf.DeltaAngle(d.currentAngle, d.targetAngle)) < 0.25f && Mathf.Abs(d.angularVelocity) < 8f)
                {
                    d.currentAngle = d.targetAngle;
                    d.angularVelocity = 0f;
                    d.pivot.localRotation = Quaternion.Euler(0f, d.targetAngle, 0f);
                    d.moving = false;
                    // Subtle damped latch recoil shudder when a heavy door closes into its frame
                    if (!reducedMotion && Mathf.Abs(d.targetAngle) < 0.5f && prevAngVel > 28f)
                    {
                        d.rattleTime = 0.16f;
                        d.rattleAmp = Mathf.Lerp(0.35f, 0.85f, Mathf.InverseLerp(28f, 140f, prevAngVel));
                    }
                    SoundDoorLatch(d, prevAngVel);
                }
                syncPhysics = true;
            }

            foreach (var kv in drawers)
            {
                var dr = kv.Value;
                if (!dr.moving || dr.transform == null || draggingId == kv.Key) continue;
                bool isChair = string.Equals(kv.Key, "CHAIR-STAFF", System.StringComparison.OrdinalIgnoreCase);
                float smoothTime = reducedMotion ? 0.04f : (isChair ? 0.26f : 0.19f);
                float prevVel = Mathf.Abs(dr.velocity);
                dr.currentOpen = Mathf.SmoothDamp(dr.currentOpen, dr.targetOpen, ref dr.velocity, smoothTime, isChair ? 2.8f : 4.2f, dt);
                PlaceSlide(dr, dr.currentOpen);
                if (Mathf.Abs(dr.currentOpen - dr.targetOpen) < 0.0025f && Mathf.Abs(dr.velocity) < 0.08f)
                {
                    dr.currentOpen = dr.targetOpen;
                    dr.velocity = 0f;
                    PlaceSlide(dr, dr.targetOpen);
                    dr.moving = false;
                    SoundDrawerStop(dr, prevVel);
                }
                syncPhysics = true;
            }

            if (syncPhysics)
                Physics.SyncTransforms();
        }
    }
}
