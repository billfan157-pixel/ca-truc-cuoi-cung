using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-3): Gaze-Gated Spatial Subversion Director.
    /// Orchestrates restrained, zero-stinger, zero-caption, collision/NavMesh-safe background anomalies
    /// ONLY after the player first observed the baseline AND then turned &gt;110 degrees away
    /// (dot &lt; -0.35, outside camera frustum, distance &gt; 2.2 m, never during modals/cutscenes).
    /// Respects ReducedMotion (disables gaze shifts when reduceMotion == true).
    /// Zero Save Schema v7 mutation; zero per-frame allocations.
    /// </summary>
    public sealed class GazeSubversionDirector : MonoBehaviour
    {
        public const string Loc02ChairTurnId = "GAZE_LOC02_CHAIR_TURN";
        public const string Loc03StoolFaceId = "GAZE_LOC03_STOOL_FACE";
        public const string Loc03DoorAjarId = "GAZE_LOC03_DOOR_AJAR";
        public const string Loc09LampSwayId = "GAZE_LOC09_LAMP_SWAY";

        private HospitalScene scene;
        private FirstPerson player;
        private Func<Investigation> stateGetter;
        private Func<bool> suppressionCheck;

        private readonly HashSet<string> observedBaselines = new(StringComparer.Ordinal);
        private readonly HashSet<string> triggeredShifts = new(StringComparer.Ordinal);
        private float nextEvaluateAt;

        public int GazeShiftCount => triggeredShifts.Count;
        public string LastGazeShiftId { get; private set; } = "";
        public bool HasTriggered(string id) => !string.IsNullOrEmpty(id) && triggeredShifts.Contains(id);
        public bool HasObservedBaseline(string id) => !string.IsNullOrEmpty(id) && observedBaselines.Contains(id);

        public void Initialize(
            HospitalScene world,
            FirstPerson fps,
            Func<Investigation> getState,
            Func<bool> isSuppressed)
        {
            scene = world;
            player = fps;
            stateGetter = getState;
            suppressionCheck = isSuppressed;
            ResetSession();
        }

        public void ResetSession()
        {
            observedBaselines.Clear();
            triggeredShifts.Clear();
            LastGazeShiftId = "";
            nextEvaluateAt = Time.unscaledTime + 2.5f;
        }

        private void Update()
        {
            if (scene == null || player == null || player.Eye == null || stateGetter == null) return;
            if (Time.unscaledTime < nextEvaluateAt) return;
            nextEvaluateAt = Time.unscaledTime + 0.35f;

            var state = stateGetter();
            if (state == null || state.settings.reduceMotion || state.layer == Reality.M) return;
            if (suppressionCheck != null && suppressionCheck()) return;

            Transform eyeTf = player.Eye.transform;
            Vector3 eyePos = eyeTf.position;
            Vector3 eyeFwd = eyeTf.forward;

            // 1. LOC02 Reception Chair Turn (after observing reception desk/chair in LOC02, turning away >110 deg)
            EvaluatePropTurn(Loc02ChairTurnId, "LOC02", new Vector3(1.18f, 1.0f, -4.45f), eyePos, eyeFwd,
                () => RotateNamedPropInZone("LOC02", "Chair", 19f));

            // 2. LOC03 Staff Chair / Stool Face-Turn (strictly in-place yaw, safe while closed)
            EvaluatePropTurn(Loc03StoolFaceId, "LOC03", new Vector3(0.87f, 0.85f, 4.95f), eyePos, eyeFwd,
                () => RotateStaffChairInLoc03(24f));

            // 3. LOC03 Staff Cross Door silently left slightly ajar (~22 deg) when player turned back
            EvaluatePropTurn(Loc03DoorAjarId, "LOC03", new Vector3(2.36f, 1.15f, 7.03f), eyePos, eyeFwd,
                () => scene.interactables != null && scene.interactables.SetDoorCrackForGaze("DOOR-STAFF", 0.24f));

            // 4. LOC09 B1 Hanging Lamp subtle tilt/shift behind player in dark service corridor
            EvaluatePropTurn(Loc09LampSwayId, "LOC09", new Vector3(7.4f, -1.35f, 38.5f), eyePos, eyeFwd,
                () => ShiftLoc09LampSubtle());
        }

        private void EvaluatePropTurn(string id, string zoneId, Vector3 worldAnchor, Vector3 eyePos, Vector3 eyeFwd, Func<bool> applyShift)
        {
            if (triggeredShifts.Contains(id)) return;
            if (!scene.HasZone(zoneId)) return;

            Vector3 toTarget = worldAnchor - eyePos;
            float dist = toTarget.magnitude;
            if (dist > 11.5f || dist < 0.4f) return;

            Vector3 dir = toTarget / dist;
            float dot = Vector3.Dot(eyeFwd, dir);

            if (!observedBaselines.Contains(id))
            {
                // Player must visibly see the baseline first (within front 45-degree cone & unobstructed)
                if (dot >= 0.72f && dist <= 7.5f &&
                    !Physics.Linecast(eyePos, worldAnchor, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                {
                    observedBaselines.Add(id);
                }
                return;
            }

            // Trigger ONLY when player turned > 110 degrees away (dot < -0.35) AND > 2.2m away (zero pop-in!)
            if (dot < -0.35f && dist > 2.2f)
            {
                if (applyShift())
                {
                    triggeredShifts.Add(id);
                    LastGazeShiftId = id;
                }
            }
        }

        internal bool TryTriggerForQA(string id, bool ignoreLookHistory = false)
        {
            if (scene == null) return false;
            var state = stateGetter?.Invoke();
            if (state != null && state.settings.reduceMotion) return false;
            if (!ignoreLookHistory && !observedBaselines.Contains(id)) return false;

            bool applied = id switch
            {
                Loc02ChairTurnId => RotateNamedPropInZone("LOC02", "Chair", 19f),
                Loc03StoolFaceId => RotateStaffChairInLoc03(24f),
                Loc03DoorAjarId => scene.interactables != null && scene.interactables.SetDoorCrackForGaze("DOOR-STAFF", 0.24f),
                Loc09LampSwayId => ShiftLoc09LampSubtle(),
                _ => false
            };
            if (applied)
            {
                triggeredShifts.Add(id);
                LastGazeShiftId = id;
            }
            return applied;
        }

        private bool RotateNamedPropInZone(string zoneId, string nameContains, float yawDegrees)
        {
            if (!scene.TryGetZone(zoneId, out var zone) || zone == null) return false;
            foreach (var tf in zone.GetComponentsInChildren<Transform>(false))
            {
                if (tf == null || tf == zone.transform) continue;
                if (tf.name.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tf.Rotate(0f, yawDegrees, 0f, Space.Self);
                    Physics.SyncTransforms();
                    return true;
                }
            }
            return false;
        }

        private bool RotateStaffChairInLoc03(float yawDegrees)
        {
            if (!scene.TryGetZone("LOC03", out var zone) || zone == null || zone.staffChair == null) return false;
            if (scene.interactables != null && scene.interactables.IsDragging) return false;
            zone.staffChair.Rotate(0f, yawDegrees, 0f, Space.Self);
            Physics.SyncTransforms();
            return true;
        }

        private bool ShiftLoc09LampSubtle()
        {
            if (!scene.TryGetZone("LOC09", out var zone) || zone == null) return false;
            if (zone.livingTubes != null && zone.livingTubes.Length > 0)
            {
                var tube = zone.livingTubes[0];
                if (tube != null)
                {
                    tube.transform.Rotate(0f, 0f, 11f, Space.Self);
                    tube.intensity *= 0.82f;
                    return true;
                }
            }
            return false;
        }
    }
}
