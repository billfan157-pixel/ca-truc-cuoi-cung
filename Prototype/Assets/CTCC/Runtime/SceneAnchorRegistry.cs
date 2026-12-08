using System;
using UnityEngine;

namespace CTCC
{
    [Serializable]
    public struct SceneAnchorEntry
    {
        public string id;
        public Transform point;
    }

    /// <summary>
    /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-1): Canonical Scene Anchor Registry IDs.
    /// Replaces scattered hardcoded Vector3 coordinates across HorrorExperienceDirector,
    /// HunterOrderlyAI, and WorldStorytellingSystem with editable Transform anchors owned by each ZoneRegion.
    /// </summary>
    public static class SceneAnchorIds
    {
        // HorrorExperienceDirector 6 Threshold Hesitation zones
        public const string ThreshLoc02Entry = "THRESH_LOC02_ENTRY";
        public const string ThreshRoom101 = "THRESH_ROOM101";
        public const string ThreshStaffCorridor = "THRESH_STAFF_CORRIDOR";
        public const string ThreshEmergency = "THRESH_EMERGENCY";
        public const string ThreshBasementB1 = "THRESH_BASEMENT_B1";
        public const string ThreshMorgue = "THRESH_MORGUE";

        // HunterOrderlyAI Floor 2 Orderly scheduled stops (LOC05)
        public const string AiOrdCorridor = "AI_ORD_CORRIDOR";
        public const string AiOrdPharmacy = "AI_ORD_PHARMACY";
        public const string AiOrdWingBDoor = "AI_ORD_WINGB_DOOR";

        // HunterOrderlyAI B1 Service / CH04 & CH05 patrol waypoints (LOC09)
        public const string AiB1Serv0 = "AI_B1_SERV_0";
        public const string AiB1Serv1 = "AI_B1_SERV_1";
        public const string AiB1Serv2 = "AI_B1_SERV_2";
        public const string AiB1Serv3 = "AI_B1_SERV_3";

        public const string AiB1Ch05_0 = "AI_B1_CH05_0";
        public const string AiB1Ch05_1 = "AI_B1_CH05_1";
        public const string AiB1Ch05_2 = "AI_B1_CH05_2";
        public const string AiB1Ch05_3 = "AI_B1_CH05_3";
        public const string AiB1Ch05_4 = "AI_B1_CH05_4";
        public const string AiB1Ch05_5 = "AI_B1_CH05_5";
        public const string AiB1Ch05_6 = "AI_B1_CH05_6";
        public const string AiB1Ch05_7 = "AI_B1_CH05_7";

        // HunterOrderlyAI Unrecorded Morgue apparition trace (LOC09/LOC10)
        public const string AiMorgueTrace0 = "AI_MORGUE_TRACE_0";
        public const string AiMorgueTrace1 = "AI_MORGUE_TRACE_1";

        // Diegetic 3D CH04/CH05 Interaction Anchors (LOC09)
        public const string BreakerPanelPz05 = "DIEGETIC_PZ05_BREAKER";
        public const string BlueprintTablePz07 = "DIEGETIC_PZ07_TABLE";

        // DEC-V46-P3-CH06-CH08-FINALE-01 (P3): CH06/CH07/CH08 Anchors (LOC08, LOC11, LOC12)
        public const string An06BayBox = "AN06_BAY_BOX";
        public const string An07WingCDoor = "AN07_WINGC_DOOR";
        public const string Ch07Mirror = "CH07_TARNISHED_MIRROR";
        public const string Ch07MemoryWindow = "CH07_MEMORY_WINDOW";
        public const string An08FinalDesk = "AN08_FINAL_DESK";
        public const string Ch08BayBag = "CH08_BAY_BAG";
        public const string Ch08LanEcho = "CH08_LAN_ECHO";
        public const string AiCh06ChaseL3 = "AI_CH06_CHASE_L3";
        public const string AiCh06ChaseB1 = "AI_CH06_CHASE_B1";

        // WorldStorytellingSystem 12 traces + 2 risk/reward batteries + 1 tactical pipe lure reuse their exact IDs
        // ("ENV_*", "BATTERY_CH03", "BATTERY_CH04", "LOC09_PIPE_LURE").
    }
}
