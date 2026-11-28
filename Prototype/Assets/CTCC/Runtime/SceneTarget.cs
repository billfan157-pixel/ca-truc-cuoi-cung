using UnityEngine;

namespace CTCC
{
    public enum InteractionReachKind
    {
        Auto = 0,
        PhysicalClose = 1,
        PhysicalStandard = 2,
        Dialogue = 3,
        Observation = 4
    }

    public sealed class SceneTarget : MonoBehaviour
    {
        public string id;
        public string title;
        public int focusPriority;
        public Collider visibilitySurface;
        public Transform handhold;
        public bool frontOnly;
        public InteractionReachKind reachKind = InteractionReachKind.Auto;
        public float reachOverride;
        internal Ch01FieldObject fieldObject;
        internal GameObject inspectModel;

        internal const float ReachPhysicalClose = 1.78f;
        internal const float ReachPhysicalStandard = 2.05f;
        internal const float ReachDialogue = 2.45f;
        internal const float ReachObservation = 2.95f;
        internal const float Reach = ReachPhysicalStandard;
        internal const float SightTolerance = .085f;
        internal Vector3 Contact => handhold != null ? handhold.position : transform.position;

        internal InteractionReachKind ResolvedReachKind =>
            reachKind != InteractionReachKind.Auto ? reachKind : InferReachKind(id, fieldObject);

        internal float EffectiveReach
        {
            get
            {
                if (reachOverride > 0.05f) return reachOverride;
                // Wide 0.90m reception counter overhang requires 2.22m eye reach from authored safe pad AP02 for ledger & handset.
                if (id is "AN01" or "CH01_TELEPHONE") return 2.22f;
                return ReachForKind(ResolvedReachKind);
            }
        }

        internal static float ReachForKind(InteractionReachKind kind) => kind switch
        {
            InteractionReachKind.PhysicalClose => ReachPhysicalClose,
            InteractionReachKind.Dialogue => ReachDialogue,
            InteractionReachKind.Observation => ReachObservation,
            _ => ReachPhysicalStandard
        };

        internal static InteractionReachKind InferReachKind(string targetId, Ch01FieldObject field)
        {
            if (string.IsNullOrEmpty(targetId))
                return InteractionReachKind.PhysicalStandard;

            switch (targetId)
            {
                case "LAN_TALK":
                case "LAN_EMPTY_DESK":
                    return InteractionReachKind.Dialogue;

                case "OBS_CLOCK_0317":
                case "OBS_CORRIDOR_NOTICE":
                case "OBS101A":
                case "OBS101A_BLANKET":
                case "OBS101A_SLIPPERS":
                case "CH01_PA_BOX":
                case "CH01_GATE_PLAQUE":
                case "CH01_DEMOLITION":
                case "SOCKETS":
                case "WHEELS":
                case "E05B_SEALED_DOOR":
                case "FS10_LOCK":
                case "AN05_HANDOFF_NOTE":
                    return InteractionReachKind.Observation;

                case "MAILBOX":
                case "F101":
                case "BOARD":
                case "BATTERY":
                case "OBS101B":
                case "OBS101C":
                case "OBS101D":
                case "OBS_SHIFT_LOG":
                case "OBS_RECEPTION_DRAWER":
                case "DRAWER-BED3":
                case "DRAWER-NURSE":
                case "DRAWER-DESK":
                case "COMPARE_CLIP_AN02":
                case "COMPARE_DESK_STAFF":
                case "COMPARE_DESK_RECEPTION":
                case "COMPARE_DESK_101":
                case "LOC08_RECOVERY_DESK":
                case "LIST":
                case "DRAW1":
                case "DRAW2":
                case "DRAW3":
                case "WRIST":
                case "TRANSFER":
                case "E03":
                case "C02_NOTE":
                case "C02_BAG":
                case "C02_LETTER":
                case "C12_BOX":
                case "PZ04_SCHEDULE":
                case "PZ04_ROOM_SLIP":
                case "PZ04_STATUS_BOARD":
                case "CH01_CALENDAR":
                case "CH01_THERMOS":
                case "CH01_PEDAL_BIN":
                case "CH01_BIN_INTERIOR":
                case "CH01_NURSE_DESK":
                case "CH01_DRAWER_PENCIL":
                case "CH01_DRAWER_GAUZE":
                case "CH01_DRAWER_CLIP":
                    return InteractionReachKind.PhysicalClose;

                default:
                    if (field != null)
                        return field.InspectAsCloseProp ? InteractionReachKind.PhysicalClose : InteractionReachKind.PhysicalStandard;
                    return InteractionReachKind.PhysicalStandard;
            }
        }

        internal bool VisibleFrom(Vector3 origin, Vector3 contact)
        {
            if (frontOnly && handhold != null && Vector3.Dot(origin - Contact, handhold.forward) <= SightTolerance)
                return false;
            Vector3 offset = contact - origin;
            float distance = offset.magnitude;
            return distance <= SightTolerance ||
                !Physics.Raycast(origin, offset / distance, out var hit, distance - SightTolerance,
                    HospitalScene.SightMask, QueryTriggerInteraction.Collide) ||
                hit.collider == visibilitySurface;
        }
    }
}
