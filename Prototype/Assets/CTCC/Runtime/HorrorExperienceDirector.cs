using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum HorrorPacingPhase
    {
        Calm = 0,
        Build = 1,
        Peak = 2,
        Aftermath = 3,
        Relief = 4
    }

    public readonly struct HorrorAudioMixState
    {
        public readonly float Infrasound;
        public readonly float FluorescentStrain;
        public readonly float HeartPulse;
        public readonly float HeartPitch;
        public readonly float BreathSlow;
        public readonly float BreathTense;
        public readonly float EegDecisionHum;
        public readonly float RoomToneCompression;

        public HorrorAudioMixState(
            float infrasound,
            float fluorescentStrain,
            float heartPulse,
            float heartPitch,
            float breathSlow,
            float breathTense,
            float eegDecisionHum,
            float roomToneCompression)
        {
            Infrasound = infrasound;
            FluorescentStrain = fluorescentStrain;
            HeartPulse = heartPulse;
            HeartPitch = heartPitch;
            BreathSlow = breathSlow;
            BreathTense = breathTense;
            EegDecisionHum = eegDecisionHum;
            RoomToneCompression = roomToneCompression;
        }
    }

    /// <summary>
    /// DEC-V41-HORROR-EXP-01 — Unified 5-Pillar Psychological Horror Experience Director.
    /// Orchestrates continuous horror pacing (Calm -> Build -> Peak -> Aftermath -> Relief),
    /// atmospheric darkness/isolation pressure, threshold hesitation before entering new dark areas,
    /// lingering post-scare aftermath across subsequent rooms, AS-05 firewall D_zone uncanny strain,
    /// F101 decision anxiety, emotional stillness/empathy beats, somatic camera/flashlight tremor,
    /// and canonical PA-AMB-01..06 institutional broadcasts (strictly zero Minh monologue VO per DEC-VO-01,
    /// zero Save Schema v7 mutation, 0 B/frame GC, full ReducedMotion / Mute / StoryMode parity).
    /// </summary>
    public sealed class HorrorExperienceDirector : MonoBehaviour
    {
        private readonly struct ThresholdZone
        {
            public readonly string Id;
            public readonly Vector3 Center;
            public readonly Vector3 InwardDir;
            public readonly float Radius;
            public readonly string AudioCue;
            public readonly Vector3 SoundOffset;
            public readonly string Caption;
            public readonly bool RequireLayerR;
            public readonly bool RequireLayerB;

            public ThresholdZone(
                string id,
                Vector3 center,
                Vector3 inwardDir,
                float radius,
                string audioCue,
                Vector3 soundOffset,
                string caption,
                bool requireLayerR = false,
                bool requireLayerB = false)
            {
                Id = id;
                Center = center;
                InwardDir = inwardDir.normalized;
                Radius = radius;
                AudioCue = audioCue;
                SoundOffset = soundOffset;
                Caption = caption;
                RequireLayerR = requireLayerR;
                RequireLayerB = requireLayerB;
            }
        }

        private static readonly ThresholdZone[] Thresholds =
        {
            new(
                "THRESH_LOC02_ENTRY",
                new Vector3(4.0f, 0f, -8.25f),
                Vector3.forward,
                2.25f,
                "thresholdCreak",
                new Vector3(0f, 1.8f, 3.2f),
                "[Từ phía trong sảnh tối khẽ vang lên tiếng khung cửa rên nhẹ rồi lặng bặt.]",
                requireLayerR: true),
            new(
                "THRESH_ROOM101",
                new Vector3(5.35f, 0f, 4.75f),
                Vector3.right,
                1.95f,
                "thresholdCreak",
                new Vector3(3.4f, 1.4f, -0.4f),
                "[Phía sau khe cửa Phòng 101 chợt im ắng hẳn lại khi bước chân dừng trước ngưỡng.]"),
            new(
                "THRESH_STAFF_CORRIDOR",
                new Vector3(0.05f, 0f, 1.35f),
                Vector3.forward,
                1.90f,
                "distantDoorLatch",
                new Vector3(0.2f, 1.2f, 8.6f),
                "[Từ sâu cuối hành lang nhân viên khẽ có tiếng chốt cửa khép lại.]"),
            new(
                "THRESH_EMERGENCY",
                new Vector3(4.0f, 0f, 15.10f),
                Vector3.forward,
                2.05f,
                "distantDoorLatch",
                new Vector3(0.3f, 1.3f, 4.2f),
                "[Sau đôi cánh cửa kính đỏ Cấp cứu vang lên một tiếng chốt kim loại khô gọn.]"),
            new(
                "THRESH_BASEMENT_B1",
                new Vector3(7.0f, -3.4f, 30.8f),
                Vector3.forward,
                2.60f,
                "ceilingPipeDrop",
                new Vector3(2.2f, 2.2f, 5.5f),
                "[Đường ống trần tầng hầm B1 rên trầm một nhịp, vài giọt nước rơi vang rỗng phía trước.]",
                requireLayerR: true),
            new(
                "THRESH_MORGUE",
                new Vector3(4.25f, -3.4f, 39.4f),
                Vector3.left,
                2.30f,
                "ceilingPipeDrop",
                new Vector3(-3.2f, 1.9f, 1.4f),
                "[Không khí lạnh từ cửa nhà xác phả ra; tiếng nhỏ giọt trong phòng chợt ngưng bặt.]",
                requireLayerR: true),
        };

        private static readonly int IdTensionVignette = Shader.PropertyToID("_CtccTensionVignette");
        private static readonly int IdTensionDesat = Shader.PropertyToID("_CtccTensionDesat");
        private static readonly int IdDarknessCreep = Shader.PropertyToID("_CtccDarknessCreep");
        private static readonly int IdTensionPulse = Shader.PropertyToID("_CtccTensionPulse");
        private static readonly int IdSanctuaryWarmth = Shader.PropertyToID("_CtccSanctuaryWarmth");
        private static readonly int IdListeningFocus = Shader.PropertyToID("_CtccListeningFocus");
        private static readonly int IdBeatLightWarmth = Shader.PropertyToID("_CtccBeatLightWarmth");
        private static readonly int IdBeatVolumetricScale = Shader.PropertyToID("_CtccBeatVolumetricScale");
        private static readonly int IdBeatShadowDepth = Shader.PropertyToID("_CtccBeatShadowDepth");

        private HospitalScene scene;
        private EnvironmentalAudio audioBus;
        private FirstPerson player;
        private Func<Investigation> stateGetter;
        private Func<bool> suppressionCheck;
        private Func<string, string> barkTextLookup;
        private Action<string, float, bool> captionCallback;

        public HorrorPacingPhase PacingPhase { get; private set; } = HorrorPacingPhase.Calm;
        public float Tension01 { get; private set; }
        public float Aftermath01 { get; private set; }
        public float Unreality01 { get; private set; }
        public float DarknessExposure01 { get; private set; }
        public float DecisionAnxiety01 { get; private set; }
        public float EmotionalStillness01 { get; private set; }
        public float HandTremor01 { get; private set; }
        public float FlashlightEmiSag01 { get; private set; }
        public float BreathRateScale => Mathf.Lerp(1.0f, 1.72f, Mathf.Max(Tension01 * 0.75f, Aftermath01 * 0.65f));
        public bool SuppressVisualShaderGlobals { get; set; }
        public string LastPeakSourceId { get; private set; } = "";
        public string ActiveThresholdId { get; private set; } = "";
        public int ThresholdsTriggeredCount => triggeredThresholds.Count;
        public int AmbientPaBroadcastCount { get; private set; }
        public string LastAmbientPaBarkId { get; private set; } = "";
        public int EmotionalStillnessCount { get; private set; }
        public int DecisionAnxietyTriggerCount { get; private set; }
        public HorrorAudioMixState CurrentAudioMix { get; private set; }

        /// <summary>
        /// Anti-fatigue pacing guard: blocks back-to-back major scares during Peak, heavy Aftermath,
        /// Relief sanctuary valleys, or Emotional Stillness beats so fear never desensitizes.
        /// </summary>
        public bool CanTriggerMajorScare =>
            PacingPhase is (HorrorPacingPhase.Calm or HorrorPacingPhase.Build) &&
            Aftermath01 < 0.22f &&
            reliefTimer <= 0f &&
            emotionalStillnessTimer <= 0f;

        private readonly HashSet<string> triggeredThresholds = new(StringComparer.Ordinal);
        private readonly HashSet<string> playedPaBarks = new(StringComparer.Ordinal);

        private float peakTimer;
        private float aftermathTimer;
        private float aftermathDuration = 34f;
        private float reliefTimer;
        private float deadAirTimer;
        private float emotionalStillnessTimer;
        private float emotionalStillnessDuration = 8f;
        private float paranoiaPulse;
        private float aiThreatLevel;
        private float aiThreatDecayTimer;
        private float emiSagTimer;
        private float emiSagDuration = 0.85f;
        private float emiSagStrength;
        private float nextPaBarkAt = 46f;
        private float nextAftermathEchoAt = -1f;
        private bool aftermathEchoArmed;
        private float heartBeatPhase;
        private float stillnessInDarkSeconds;
        private Vector3 lastFeetPos;
        private bool hasLastFeetPos;

        private bool wasInSafeSanctuary;
        private readonly HashSet<string> announcedSanctuaryFloors = new(StringComparer.Ordinal);
        public bool IsInSafeSanctuary { get; private set; }
        public int CognitiveResonanceCount { get; private set; }
        // DEC-V43-AUDIO-UX-ID-01: Off-screen / adjacent-room subtle acoustic scheduler
        public int AdjacentRoomEventCount { get; private set; }
        public string LastAdjacentRoomCue { get; private set; } = "";
        public Vector3 LastAdjacentRoomPos { get; private set; }
        private float nextAdjacentRoomAt = 28f;
        private int adjacentRoomCycle;
        private float sanctuaryWarmth01;

        public void TriggerCognitiveResonance(string traceId, float strength = 0.42f)
        {
            CognitiveResonanceCount++;
            NotifyParanoiaPulse(Mathf.Clamp(strength, 0.25f, 0.65f));
            if (player != null)
                audioBus?.From("clockEegHum", player.Feet + Vector3.up * 1.4f, 0.38f);
        }

        private FormStatus? pendingDecisionBranch;
        private bool pendingDecisionAtConfirm;

        public void Initialize(
            HospitalScene world,
            EnvironmentalAudio audio,
            FirstPerson fps,
            Func<Investigation> getState,
            Func<bool> isSuppressed,
            Func<string, string> lookupBarkCopy,
            Action<string, float, bool> onCaption)
        {
            scene = world;
            audioBus = audio;
            player = fps;
            stateGetter = getState;
            suppressionCheck = isSuppressed;
            barkTextLookup = lookupBarkCopy;
            captionCallback = onCaption;
            ResetSession();
        }

        public void ResetSession()
        {
            PacingPhase = HorrorPacingPhase.Calm;
            Tension01 = 0f;
            Aftermath01 = 0f;
            Unreality01 = 0f;
            DarknessExposure01 = 0f;
            DecisionAnxiety01 = 0f;
            EmotionalStillness01 = 0f;
            HandTremor01 = 0f;
            FlashlightEmiSag01 = 0f;
            LastPeakSourceId = "";
            ActiveThresholdId = "";
            AmbientPaBroadcastCount = 0;
            LastAmbientPaBarkId = "";
            EmotionalStillnessCount = 0;
            DecisionAnxietyTriggerCount = 0;
            triggeredThresholds.Clear();
            playedPaBarks.Clear();
            announcedSanctuaryFloors.Clear();
            wasInSafeSanctuary = false;
            IsInSafeSanctuary = false;
            CognitiveResonanceCount = 0;
            AdjacentRoomEventCount = 0;
            LastAdjacentRoomCue = "";
            LastAdjacentRoomPos = Vector3.zero;
            nextAdjacentRoomAt = Time.unscaledTime + 28f;
            adjacentRoomCycle = 0;
            sanctuaryWarmth01 = 0f;
            audioBus?.ResetAcousticTracking();
            peakTimer = 0f;
            aftermathTimer = 0f;
            reliefTimer = 0f;
            deadAirTimer = 0f;
            emotionalStillnessTimer = 0f;
            paranoiaPulse = 0f;
            aiThreatLevel = 0f;
            aiThreatDecayTimer = 0f;
            emiSagTimer = 0f;
            emiSagStrength = 0f;
            nextPaBarkAt = Time.unscaledTime + 42f;
            nextAftermathEchoAt = -1f;
            aftermathEchoArmed = false;
            stillnessInDarkSeconds = 0f;
            hasLastFeetPos = false;
            pendingDecisionBranch = null;
            pendingDecisionAtConfirm = false;
            ClearVisualShaderGlobals();
            audioBus?.ClearHorrorMix();
        }

        private void OnDisable()
        {
            ClearVisualShaderGlobals();
            audioBus?.ClearHorrorMix();
        }

        private void OnDestroy()
        {
            ClearVisualShaderGlobals();
        }

        public static void ClearVisualShaderGlobals()
        {
            Shader.SetGlobalFloat(IdTensionVignette, 0f);
            Shader.SetGlobalFloat(IdTensionDesat, 0f);
            Shader.SetGlobalFloat(IdDarknessCreep, 0f);
            Shader.SetGlobalFloat(IdTensionPulse, 0f);
            Shader.SetGlobalFloat(IdSanctuaryWarmth, 0f);
            Shader.SetGlobalFloat(IdListeningFocus, 0f);
            Shader.SetGlobalFloat(IdBeatLightWarmth, 0f);
            Shader.SetGlobalFloat(IdBeatVolumetricScale, 0f);
            Shader.SetGlobalFloat(IdBeatShadowDepth, 0f);
        }

        /// <summary>
        /// Pillar 4: Acoustic silence drop immediately before a major scare event —
        /// relies on silence-to-sound contrast instead of loud audio spikes.
        /// </summary>
        public void TriggerPreScareDeadAir(float seconds = 1.45f)
        {
            float clamped = Mathf.Clamp(seconds, 0.4f, 3.2f);
            deadAirTimer = Mathf.Max(deadAirTimer, clamped);
            audioBus?.PulseAmbienceDip(clamped + 0.35f, 0.14f);
            if (player != null)
                audioBus?.From("deadAirVacuum", player.Feet + Vector3.up * 1.55f, 0.56f);
        }

        /// <summary>
        /// Pillar 3 &amp; 4: Registers a Peak scare event and transitions into prolonged Lingering Aftermath
        /// so the next 1-2 rooms remain taut and eerie, while preventing scare spam.
        /// </summary>
        public void NotifyPeakEvent(
            string sourceId,
            float intensity = 0.85f,
            float aftermathSeconds = 34f,
            bool triggerDeadAir = false,
            bool emiSag = true)
        {
            LastPeakSourceId = sourceId ?? "";
            float clampedInt = Mathf.Clamp01(intensity);
            Tension01 = Mathf.Max(Tension01, clampedInt);
            peakTimer = Mathf.Max(peakTimer, 2.4f);
            aftermathDuration = Mathf.Clamp(aftermathSeconds, 18f, 48f);
            aftermathTimer = aftermathDuration;
            Aftermath01 = Mathf.Max(Aftermath01, Mathf.Lerp(0.65f, 1.0f, clampedInt));
            reliefTimer = 0f;
            PacingPhase = HorrorPacingPhase.Peak;

            // Arm ONE restrained follow-up environmental micro-echo ~14..22s later inside the next room!
            aftermathEchoArmed = true;
            nextAftermathEchoAt = Time.unscaledTime + 15.5f;

            if (triggerDeadAir)
                TriggerPreScareDeadAir(1.25f);
            if (emiSag)
                TriggerFlashlightEmiSag(Mathf.Lerp(0.38f, 0.72f, clampedInt), 0.90f);
        }

        public void TriggerFlashlightEmiSag(float strength = 0.55f, float duration = 0.85f)
        {
            var state = stateGetter?.Invoke();
            if (state != null && state.settings.reduceMotion) return;
            emiSagStrength = Mathf.Max(emiSagStrength, Mathf.Clamp(strength, 0.15f, 0.80f));
            emiSagDuration = Mathf.Clamp(duration, 0.35f, 2.2f);
            emiSagTimer = emiSagDuration;
        }

        public void NotifyParanoiaPulse(float amount = 0.48f)
        {
            paranoiaPulse = Mathf.Clamp01(Mathf.Max(paranoiaPulse, amount));
            Unreality01 = Mathf.Clamp01(Mathf.Max(Unreality01, amount * 0.85f));
            if (PacingPhase == HorrorPacingPhase.Calm)
                PacingPhase = HorrorPacingPhase.Build;
        }

        /// <summary>
        /// Pillar 5: Psychological weight during critical administrative decisions (F101 A/B/C preview &amp; confirm).
        /// Preserves 100% UI moral neutrality while conveying subconscious AS-05 firewall anxiety.
        /// </summary>
        public void SetDecisionTension(FormStatus? branch, bool atConfirmStep)
        {
            bool newlyArmed = branch.HasValue && (!pendingDecisionBranch.HasValue || pendingDecisionBranch != branch || atConfirmStep != pendingDecisionAtConfirm);
            pendingDecisionBranch = branch;
            pendingDecisionAtConfirm = atConfirmStep;
            if (newlyArmed && branch.HasValue && branch.Value != FormStatus.Pending)
            {
                DecisionAnxietyTriggerCount++;
                if (atConfirmStep && branch.Value == FormStatus.Affirmed)
                {
                    // Subtle room-air compression right before committing a false "0" signature
                    audioBus?.PulseAmbienceDip(2.2f, 0.42f);
                }
            }
        }

        /// <summary>
        /// Pillar 5: Empathy, grief &amp; melancholy stillness beat (An's slippers, C01 verification,
        /// C12 empty box, Lan's L-13 morgue recovery, E05b 2004 sealed exit wall).
        /// Releases jump tension so emotional resonance lands deeply.
        /// </summary>
        public void TriggerEmotionalStillness(string beatId, float durationSeconds = 8.5f, bool playSorrowResonance = true)
        {
            EmotionalStillnessCount++;
            emotionalStillnessDuration = Mathf.Clamp(durationSeconds, 3.5f, 14f);
            emotionalStillnessTimer = emotionalStillnessDuration;
            EmotionalStillness01 = 1f;
            peakTimer = 0f;
            aftermathTimer = Mathf.Min(aftermathTimer, 4f);
            reliefTimer = Mathf.Max(reliefTimer, 14f);
            PacingPhase = HorrorPacingPhase.Relief;

            audioBus?.PulseAmbienceDip(3.4f, 0.34f);
            if (playSorrowResonance && player != null)
                audioBus?.From("sorrowResonance", player.Feet + Vector3.up * 1.6f, 0.44f);
        }

        public void TriggerReliefSanctuary(float durationSeconds = 18f)
        {
            reliefTimer = Mathf.Max(reliefTimer, Mathf.Clamp(durationSeconds, 6f, 32f));
            if (PacingPhase != HorrorPacingPhase.Peak)
                PacingPhase = HorrorPacingPhase.Relief;
        }

        public void NotifyAiThreat(float proximity01, OrderlyState aiState, AIRole role, bool cameoActive)
        {
            float threat = 0f;
            if (cameoActive)
            {
                threat = Mathf.Lerp(0.58f, 0.96f, Mathf.Clamp01(proximity01));
            }
            else if (role == AIRole.Hunter)
            {
                threat = aiState switch
                {
                    OrderlyState.Chase => Mathf.Lerp(0.84f, 1.0f, proximity01),
                    OrderlyState.Suspicious => Mathf.Lerp(0.56f, 0.82f, proximity01),
                    OrderlyState.Investigate => Mathf.Lerp(0.42f, 0.72f, proximity01),
                    OrderlyState.Search => Mathf.Lerp(0.46f, 0.76f, proximity01),
                    OrderlyState.Patrol => Mathf.Lerp(0.16f, 0.50f, proximity01),
                    _ => Mathf.Lerp(0.10f, 0.28f, proximity01)
                };
            }
            else if (role == AIRole.Orderly)
            {
                threat = aiState == OrderlyState.Suspicious
                    ? Mathf.Lerp(0.44f, 0.68f, proximity01)
                    : Mathf.Lerp(0.10f, 0.30f, proximity01);
            }

            if (threat > aiThreatLevel)
                aiThreatLevel = threat;
            aiThreatDecayTimer = 0.65f;

            if (aiState == OrderlyState.Chase || (cameoActive && proximity01 > 0.45f))
            {
                if (aftermathTimer < 20f)
                {
                    aftermathDuration = 30f;
                    aftermathTimer = 30f;
                    Aftermath01 = Mathf.Max(Aftermath01, 0.75f);
                }
                PacingPhase = HorrorPacingPhase.Peak;
            }
        }

        /// <summary>
        /// Deterministic QA probe to exercise Threshold Hesitation, Pacing Phases, Ambient PA Barks,
        /// and Shader/Audio outputs cleanly without waiting real-time minutes.
        /// </summary>
        public bool TryTriggerAmbientPaBarkForQA(Investigation state)
        {
            return TryBroadcastContextualPaBark(state, ignoreCooldown: true);
        }

        public bool TryEvaluateThresholdForQA(Vector3 feet, Vector3 lookForward, Investigation state)
        {
            return EvaluateThresholds(feet, lookForward, state, allowTrigger: true);
        }

        public void StepDeterministicForQA(float dt)
        {
            TickDirector(Mathf.Clamp(dt, 0.01f, 0.25f), forceTick: true);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.06f);
            if (dt <= 0f) return;
            TickDirector(dt, forceTick: false);
        }

        private static float SmoothThreshold(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private void TickDirector(float dt, bool forceTick)
        {
            var state = stateGetter?.Invoke();
            if (state == null || scene == null || player == null)
            {
                ClearVisualShaderGlobals();
                return;
            }

            bool reduced = state.settings.reduceMotion;
            bool story = state.settings.storyMode;
            bool suppressed = !forceTick && suppressionCheck != null && suppressionCheck();
            bool inDecisionModal = pendingDecisionBranch.HasValue && pendingDecisionBranch.Value != FormStatus.Pending;

            // 1. Decay timers smoothly
            if (deadAirTimer > 0f) deadAirTimer = Mathf.Max(0f, deadAirTimer - dt);
            if (peakTimer > 0f) peakTimer = Mathf.Max(0f, peakTimer - dt);
            if (reliefTimer > 0f) reliefTimer = Mathf.Max(0f, reliefTimer - dt);
            if (paranoiaPulse > 0f) paranoiaPulse = Mathf.Max(0f, paranoiaPulse - dt * 0.085f);

            if (aiThreatDecayTimer > 0f) aiThreatDecayTimer -= dt;
            else aiThreatLevel = Mathf.MoveTowards(aiThreatLevel, 0f, dt * 0.28f);

            if (aftermathTimer > 0f)
            {
                aftermathTimer = Mathf.Max(0f, aftermathTimer - dt);
                float targetAfter = aftermathDuration > 0.1f ? Mathf.Clamp01(aftermathTimer / aftermathDuration) : 0f;
                Aftermath01 = Mathf.MoveTowards(Aftermath01, targetAfter, dt * 0.65f);
                if (aftermathTimer <= 0.01f && PacingPhase == HorrorPacingPhase.Aftermath)
                {
                    // Guarantee a genuine Relief Valley after prolonged Aftermath so fear resets!
                    reliefTimer = Mathf.Max(reliefTimer, 18f);
                    PacingPhase = HorrorPacingPhase.Relief;
                }
            }
            else
            {
                Aftermath01 = Mathf.MoveTowards(Aftermath01, 0f, dt * 0.45f);
            }

            if (emotionalStillnessTimer > 0f)
            {
                emotionalStillnessTimer = Mathf.Max(0f, emotionalStillnessTimer - dt);
                EmotionalStillness01 = Mathf.Clamp01(emotionalStillnessTimer / Mathf.Max(1f, emotionalStillnessDuration));
            }
            else
            {
                EmotionalStillness01 = Mathf.MoveTowards(EmotionalStillness01, 0f, dt * 0.55f);
            }

            // 2. Flashlight EMI sag curve (single smooth non-strobe dip)
            if (emiSagTimer > 0f && !reduced)
            {
                emiSagTimer = Mathf.Max(0f, emiSagTimer - dt);
                float u = 1f - Mathf.Clamp01(emiSagTimer / Mathf.Max(0.05f, emiSagDuration));
                FlashlightEmiSag01 = Mathf.Sin(u * Mathf.PI) * emiSagStrength;
                if (emiSagTimer <= 0f) emiSagStrength = 0f;
            }
            else
            {
                FlashlightEmiSag01 = 0f;
            }

            // 3. Evaluate spatial atmosphere: darkness, isolation, stillness & AS-05 firewall distortion
            Vector3 feet = player.Feet;
            Vector3 eyeFwd = player.Eye != null ? player.Eye.transform.forward : player.transform.forward;
            if (!hasLastFeetPos) { lastFeetPos = feet; hasLastFeetPos = true; }
            float moveSpeed = Vector3.Distance(feet, lastFeetPos) / Mathf.Max(dt, 0.001f);
            lastFeetPos = feet;

            bool layerR = state.layer == Reality.R;
            bool layerB = state.layer == Reality.B;
            bool indoors = feet.z > -7.8f || feet.y < -0.5f || feet.y > 3.2f;
            bool inBasement = feet.y < -1.2f;
            bool inSafePad = HunterOrderlyAI.IsInSafeZone(feet, scene);
            IsInSafeSanctuary = inSafePad;
            if (inSafePad && !wasInSafeSanctuary && !suppressed && aiThreatLevel > 0.20f)
            {
                string floorTag = feet.y < -1.5f ? "B1" : feet.y > 6.0f ? "L3" : feet.y > 2.5f ? "L2" : "L1";
                if (announcedSanctuaryFloors.Add(floorTag) && state.settings.sfxCaptions)
                    captionCallback?.Invoke("[Hơi thở chậm lại tại điểm tựa ánh sáng — hành lang ngoài kia vẫn rình rập.]", 3.6f, false);
            }
            wasInSafeSanctuary = inSafePad;
            bool torchOff = !player.IsTorchOn;
            bool lowBattery = player.BatterySeconds < 45;

            float targetDarkness = 0f;
            if (layerR && indoors)
            {
                targetDarkness = torchOff ? 0.72f : (lowBattery ? 0.48f : 0.20f);
                if (inBasement) targetDarkness = Mathf.Clamp01(targetDarkness + 0.24f);
                if (feet.x < 1.8f && feet.z > 0.5f && feet.z < 16f) targetDarkness = Mathf.Clamp01(targetDarkness + 0.14f); // claustrophobic STAFF
            }
            else if (layerR && state.Happened("CH01-T08") && !state.Happened("CH01-T10"))
            {
                // Post-collapse courtyard isolation (B07/B08) — heightened entrapment weight after the gate slams shut
                targetDarkness = state.Happened("CH01-T09") ? 0.42f : 0.34f;
            }
            DarknessExposure01 = Mathf.MoveTowards(DarknessExposure01, targetDarkness, dt * 0.42f);

            if (DarknessExposure01 > 0.50f && moveSpeed < 0.22f && !suppressed)
                stillnessInDarkSeconds = Mathf.Min(18f, stillnessInDarkSeconds + dt);
            else
                stillnessInDarkSeconds = Mathf.Max(0f, stillnessInDarkSeconds - dt * 1.5f);

            // AS-05 Firewall Unreality (Pillar 1, 2 & 12: Minh's cognitive denial/confrontation directly shapes world dread)
            int distortion = FormService.Distortion(state);
            float targetUnreality = paranoiaPulse * 0.75f;
            if (layerB)
            {
                // Confronting F101 (Refuted -> D_zone == 0) noticeably eases institutional AS-05 oppression;
                // affirming false "0" amplifies cold fluorescent dissonance across the hospital.
                float baseLayerB = state.f101.current == FormStatus.Refuted ? 0.10f : 0.20f;
                targetUnreality = Mathf.Max(targetUnreality, baseLayerB + Mathf.Min(4, distortion) * 0.18f);
                // Near the stopped 03:17 wall clock or sealed denied bed-4 wall amplifies uncanny unease
                if (Vector3.Distance(feet, new Vector3(1.5f, 0f, -3.2f)) < 3.4f && state.Happened("CH01-T05"))
                    targetUnreality = Mathf.Max(targetUnreality, 0.36f);
                if (distortion >= 1 && feet.x > 6.2f && feet.z > 1.5f && feet.z < 8.5f)
                    targetUnreality = Mathf.Max(targetUnreality, 0.58f);
                else if (state.chapter == "CH01" && state.f101.current == FormStatus.Pending &&
                         feet.x > 6.2f && feet.z > 1.5f && feet.z < 8.5f)
                {
                    // Subtle escalating clinical unease inside Room 101 as Minh uncovers Bed 4's contradiction before signing F101
                    bool hasObsA = state.Observed(ObservationRegistry.Bed4Traces);
                    bool hasObsB = state.Observed(ObservationRegistry.Bed4Card);
                    if (hasObsA && hasObsB) targetUnreality = Mathf.Max(targetUnreality, 0.36f);
                    else if (hasObsA || hasObsB) targetUnreality = Mathf.Max(targetUnreality, 0.26f);
                }
            }
            else if (state.layer == Reality.M)
            {
                targetUnreality = Mathf.Max(targetUnreality, 0.42f);
            }
            else if (Wr05ExitBoundaryFilter.IsActive(state) && feet.z < -13.5f)
            {
                // Existential entrapment near outer gate post-T09
                targetUnreality = Mathf.Max(targetUnreality, 0.54f);
            }
            Unreality01 = Mathf.MoveTowards(Unreality01, Mathf.Clamp01(targetUnreality), dt * 0.35f);

            // 4. Decision Anxiety (Pillar 5)
            float targetDecision = 0f;
            if (inDecisionModal && pendingDecisionBranch.HasValue)
            {
                targetDecision = pendingDecisionBranch.Value switch
                {
                    FormStatus.Affirmed => pendingDecisionAtConfirm ? 0.88f : 0.52f,
                    FormStatus.Refuted => pendingDecisionAtConfirm ? 0.72f : 0.38f,
                    FormStatus.Unverified => pendingDecisionAtConfirm ? 0.48f : 0.26f,
                    _ => 0f
                };
            }
            DecisionAnxiety01 = Mathf.MoveTowards(DecisionAnxiety01, targetDecision, dt * 1.15f);

            // 5. Evaluate Threshold Hesitation, Lingering Aftermath room echo, Off-Screen Adjacent-Room Acoustics & PA-AMB broadcasts
            if (!suppressed)
            {
                EvaluateThresholds(feet, eyeFwd, state, allowTrigger: true);
                TickAftermathRoomEcho(feet, state);
                TickAdjacentRoomAcoustics(feet, eyeFwd, state);
                if (Time.unscaledTime >= nextPaBarkAt)
                    TryBroadcastContextualPaBark(state, ignoreCooldown: false);
            }

            // 6. Compute Unified Tension Curve & 5-Phase Pacing State Machine
            float baselineAmbientTension =
                DarknessExposure01 * 0.28f +
                (stillnessInDarkSeconds / 18f) * 0.14f +
                Unreality01 * 0.26f +
                paranoiaPulse * 0.32f;

            float activeTensionTarget = Mathf.Max(
                baselineAmbientTension,
                aiThreatLevel,
                Aftermath01 * 0.58f,
                DecisionAnxiety01 * 0.62f);

            if (deadAirTimer > 0f)
                activeTensionTarget = Mathf.Max(activeTensionTarget, 0.68f);

            // Story Mode softens extreme threat intensity gently while preserving atmosphere
            if (story)
                activeTensionTarget = Mathf.Min(activeTensionTarget, 0.72f);

            // Emotional stillness / sanctuary gently relieves raw panic
            if (EmotionalStillness01 > 0.05f)
                activeTensionTarget *= Mathf.Lerp(1f, 0.22f, EmotionalStillness01);
            else if (inSafePad && aiThreatLevel < 0.15f && peakTimer <= 0f && !inDecisionModal)
                activeTensionTarget *= 0.68f;

            float rate = activeTensionTarget > Tension01 ? 0.65f : 0.22f;
            Tension01 = Mathf.MoveTowards(Tension01, Mathf.Clamp01(activeTensionTarget), dt * rate);

            // Update 5-phase pacing machine
            if (peakTimer > 0f || aiThreatLevel >= 0.72f)
                PacingPhase = HorrorPacingPhase.Peak;
            else if (EmotionalStillness01 > 0.15f || (reliefTimer > 0f && Aftermath01 < 0.15f))
                PacingPhase = HorrorPacingPhase.Relief;
            else if (Aftermath01 >= 0.18f)
                PacingPhase = HorrorPacingPhase.Aftermath;
            else if (Tension01 >= 0.26f || Unreality01 >= 0.34f || DecisionAnxiety01 >= 0.25f)
                PacingPhase = HorrorPacingPhase.Build;
            else
                PacingPhase = HorrorPacingPhase.Calm;

            // 7. Somatic hand tremor & cardiac phase (zero motion in ReducedMotion!)
            float staminaExertion = 1f - player.StaminaRatio;
            float somaticDrive = Mathf.Clamp01(Mathf.Max(Tension01 * 0.85f, Aftermath01 * 0.72f, aiThreatLevel) * (1f - EmotionalStillness01 * 0.8f));
            HandTremor01 = reduced ? 0f : SmoothThreshold(0.32f, 0.92f, somaticDrive);

            float heartHz = Mathf.Lerp(0.95f, 1.52f, somaticDrive);
            heartBeatPhase = (heartBeatPhase + dt * heartHz * Mathf.PI * 2f) % (Mathf.PI * 2f);
            float pulseWave = reduced ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(heartBeatPhase)), 4f) * somaticDrive;

            // 8. Drive 48 kHz layered horror audio beds with DEC-AUDIO-AAA-02 A.L.I.V.E. anti-fatigue threshold gating:
            //    Uses true SmoothThreshold(edge0, edge1, x) (fixing legacy Unity Mathf.SmoothStep output-range bug that kept
            //    HeartPulse/BreathTense/BreathSlow/Infrasound permanently droning at 16%-52% even during calm exploration!).
            float audioPresence = (suppressed && !inDecisionModal) ? 0.14f : 1f;
            // Infrasound stays 0 during calm torch-lit/exterior exploration; gently enters in pitch darkness (torch OFF) or real tension/aftermath.
            float infraDrive = Mathf.Max(Tension01, DarknessExposure01 * 0.65f, Aftermath01 * 0.72f);
            float infrasound = SmoothThreshold(0.20f, 0.82f, infraDrive) * (1f - EmotionalStillness01 * 0.82f) * audioPresence;
            // Fluorescent strain in Layer B only manifests near uncanny anomalies or AS-05 distortion (D_zone >= 1), never in clean B rooms.
            float fluorStrain = (layerB && (distortion >= 1 || Unreality01 >= 0.34f))
                ? SmoothThreshold(0.32f, 0.90f, Unreality01 + (distortion >= 1 ? 0.14f : 0f)) * audioPresence
                : 0f;
            // Heart pulse only enters under genuine somatic arousal (> 0.45) or breath-holding stealth.
            float heartGain = SmoothThreshold(0.45f, 0.92f, somaticDrive) * (1f - EmotionalStillness01) * audioPresence;
            float heartPitch = Mathf.Lerp(0.88f, 1.38f, somaticDrive);
            bool holdingBreath = player != null && player.IsHoldingBreath;
            bool catchingBreath = player != null && player.IsCatchingBreath;
            // Slow breath NEVER fires merely from walking in a dark room; strictly gated on real tension, decision anxiety, or post-scare aftermath!
            float calmBreathDrive = Mathf.Max(Tension01, DecisionAnxiety01, Aftermath01 * 0.85f);
            float breathSlow = holdingBreath
                ? 0f
                : SmoothThreshold(0.42f, 0.84f, calmBreathDrive)
                  * (1f - SmoothThreshold(0.58f, 0.88f, Mathf.Max(somaticDrive, staminaExertion))) * audioPresence;
            float breathTense = holdingBreath
                ? 0f
                : Mathf.Max(
                    SmoothThreshold(0.54f, 0.94f, Mathf.Max(somaticDrive, staminaExertion * 0.94f)) * (1f - EmotionalStillness01 * 0.88f),
                    catchingBreath ? 0.68f : 0f) * audioPresence;
            if (holdingBreath)
                heartGain = Mathf.Clamp01(heartGain + 0.16f * audioPresence);
            float eegHum = Mathf.Clamp01(
                (pendingDecisionBranch == FormStatus.Affirmed ? DecisionAnxiety01 * 0.82f : 0f) +
                (layerB && distortion >= 1 ? Mathf.Clamp01(0.14f + distortion * 0.12f) * SmoothThreshold(0.35f, 0.90f, Unreality01) : 0f)) * audioPresence;
            float roomCompression = Mathf.Clamp01(
                (deadAirTimer > 0f ? 0.78f : 0f) +
                (holdingBreath ? 0.22f : 0f) +
                Tension01 * 0.28f +
                DecisionAnxiety01 * 0.34f +
                (player != null ? player.FocusBlend01 * 0.24f : 0f));

            CurrentAudioMix = new HorrorAudioMixState(
                infrasound,
                fluorStrain,
                heartGain,
                heartPitch,
                breathSlow,
                breathTense,
                eegHum,
                roomCompression);
            audioBus?.SetHorrorMix(CurrentAudioMix);

            // DEC-AUDIO-AAA-02: Continuous context-driven studio Mix Snapshot selection
            AudioMixSnapshot targetSnapshot;
            if (deadAirTimer > 0f) targetSnapshot = AudioMixSnapshot.PreScareDeadAir;
            else if (PacingPhase == HorrorPacingPhase.Peak || aiThreatLevel >= 0.70f) targetSnapshot = AudioMixSnapshot.PeakThreat;
            else if (state.layer == Reality.M) targetSnapshot = AudioMixSnapshot.MemoryVignetteM;
            else if (suppressed && !inDecisionModal) targetSnapshot = AudioMixSnapshot.CloseInspectionUi;
            else if (player != null && player.FocusBlend01 > 0.35f) targetSnapshot = AudioMixSnapshot.FocusedListening;
            else if (layerB) targetSnapshot = AudioMixSnapshot.InstitutionalOrderB;
            else targetSnapshot = AudioMixSnapshot.ExploreAbandonedR;
            audioBus?.SetMixSnapshot(targetSnapshot);

            // DEC-V43-AUDIO-UX-ID-01: Adaptive Vietnamese Minimal OST Conductor (Silence-first!)
            // Solitude breathes gently in lonely R valleys; Firewall weaves subtly under Layer B / archive tension;
            // MemoryReprise blooms tenderly during EmotionalStillness beats; ALL drop cleanly to silence during DeadAir or raw Peak panic.
            bool inMemoryLayer = state.layer == Reality.M;
            float deadAirGate = deadAirTimer > 0f ? 0f : 1f;
            float peakSilenceGate = PacingPhase == HorrorPacingPhase.Peak ? 0.12f : 1f;
            float ostSolitude = (!layerB && !inMemoryLayer && EmotionalStillness01 < 0.25f)
                ? Mathf.Lerp(0.46f, 0.14f, Tension01) * (inSafePad ? 1.12f : 1f) * peakSilenceGate * deadAirGate * audioPresence
                : 0f;
            float ostFirewall = (layerB || (!inMemoryLayer && (Unreality01 > 0.25f || PacingPhase is (HorrorPacingPhase.Build or HorrorPacingPhase.Aftermath))))
                ? Mathf.Clamp01(0.20f + Unreality01 * 0.45f + DecisionAnxiety01 * 0.35f + (layerB && distortion >= 1 ? 0.22f : 0f))
                  * (1f - EmotionalStillness01 * 0.85f) * peakSilenceGate * deadAirGate * audioPresence
                : 0f;
            float ostMemory = Mathf.Clamp01(
                EmotionalStillness01 * 0.82f +
                (inMemoryLayer && !state.Happened(ChapterFive.EvPair3) ? 0.26f : 0f)) * deadAirGate;
            audioBus?.SetOstMix(ostSolitude, ostFirewall, ostMemory);

            // 9. Drive zero-copy AtmosphericHeightFog.shader psychological vignette, darkness creep, sanctuary warmth & listening rim
            float targetWarmth = (inSafePad && !layerB && aiThreatLevel < 0.2f && PacingPhase != HorrorPacingPhase.Peak) ? 1f : 0f;
            sanctuaryWarmth01 = Mathf.MoveTowards(sanctuaryWarmth01, targetWarmth, dt * 1.2f);
            if (SuppressVisualShaderGlobals)
            {
                ClearVisualShaderGlobals();
                return;
            }
            float vig = Mathf.Clamp01(
                SmoothThreshold(0.22f, 0.95f, Tension01) * 0.62f +
                Aftermath01 * 0.24f +
                DecisionAnxiety01 * 0.22f);
            float desat = Mathf.Clamp01(
                SmoothThreshold(0.30f, 0.95f, Mathf.Max(Tension01, Unreality01 * 0.85f)) * 0.72f);
            float creep = Mathf.Clamp01(
                DarknessExposure01 * 0.58f +
                Aftermath01 * 0.38f) * (1f - EmotionalStillness01 * 0.7f);
            float listenFocus = player != null ? player.FocusBlend01 : 0f;
            if (reduced)
            {
                vig *= 0.65f;
                pulseWave = 0f;
            }

            Shader.SetGlobalFloat(IdTensionVignette, vig);
            Shader.SetGlobalFloat(IdTensionDesat, desat);
            Shader.SetGlobalFloat(IdDarknessCreep, creep);
            Shader.SetGlobalFloat(IdTensionPulse, pulseWave);
            Shader.SetGlobalFloat(IdSanctuaryWarmth, sanctuaryWarmth01);
            Shader.SetGlobalFloat(IdListeningFocus, listenFocus);

            // DEC-WORLD-20 P1-7: Beat-by-beat lighting warmth, volumetric density & chiaroscuro shadow modulation
            // (zeroed cleanly whenever SuppressVisualShaderGlobals is active or during QA captures!)
            float beatWarmth = sanctuaryWarmth01 * 0.16f
                + EmotionalStillness01 * 0.18f
                - Tension01 * 0.14f
                - Aftermath01 * 0.10f
                - (state.chapter is ("CH04" or "CH05") && !layerB ? 0.08f : 0f);
            float beatVol = 1.0f
                + (PacingPhase is (HorrorPacingPhase.Build or HorrorPacingPhase.Aftermath) ? 0.20f : 0f)
                + (player != null && player.Feet.y < -1.0f ? 0.18f : 0f)
                - (layerB ? 0.16f : 0f)
                - listenFocus * 0.12f;
            float beatShadow = Mathf.Clamp01(Tension01 * 0.24f + DarknessExposure01 * 0.16f + Aftermath01 * 0.12f)
                * (1f - sanctuaryWarmth01 * 0.85f) * (1f - EmotionalStillness01 * 0.75f);
            if (reduced)
            {
                beatWarmth *= 0.65f;
                beatShadow *= 0.65f;
            }
            Shader.SetGlobalFloat(IdBeatLightWarmth, Mathf.Clamp(beatWarmth, -0.25f, 0.25f));
            Shader.SetGlobalFloat(IdBeatVolumetricScale, Mathf.Clamp(beatVol, 0.72f, 1.42f));
            Shader.SetGlobalFloat(IdBeatShadowDepth, Mathf.Clamp(beatShadow, 0f, 0.35f));
        }

        private bool EvaluateThresholds(Vector3 feet, Vector3 lookForward, Investigation state, bool allowTrigger)
        {
            ActiveThresholdId = "";
            for (int i = 0; i < Thresholds.Length; i++)
            {
                var tz = Thresholds[i];
                if (triggeredThresholds.Contains(tz.Id)) continue;
                if (tz.RequireLayerR && state.layer != Reality.R) continue;
                if (tz.RequireLayerB && state.layer != Reality.B) continue;

                Vector3 center = tz.Center;
                Vector3 inwardDir = tz.InwardDir;
                if (scene != null && scene.TryGetAnchor(tz.Id, out var anchorPos, out var anchorFwd))
                {
                    center = anchorPos;
                    if (anchorFwd.sqrMagnitude > 0.01f) inwardDir = anchorFwd.normalized;
                }
                if (Mathf.Abs(feet.y - center.y) > 1.25f) continue;

                float dist = Vector2.Distance(new Vector2(feet.x, feet.z), new Vector2(center.x, center.z));
                if (dist > tz.Radius) continue;

                // Ensure player is looking toward the new unentered space
                Vector3 fwdFlat = new Vector3(lookForward.x, 0f, lookForward.z);
                if (fwdFlat.sqrMagnitude > 0.01f && Vector3.Dot(fwdFlat.normalized, inwardDir) < 0.35f)
                    continue;

                ActiveThresholdId = tz.Id;
                if (!allowTrigger) return true;

                triggeredThresholds.Add(tz.Id);
                audioBus?.PulseAmbienceDip(1.65f, 0.44f);
                Vector3 soundPos = center + tz.SoundOffset;
                audioBus?.From(tz.AudioCue, soundPos, 0.62f);
                paranoiaPulse = Mathf.Max(paranoiaPulse, 0.34f);
                if (state.settings.sfxCaptions)
                    captionCallback?.Invoke(tz.Caption, 3.8f, false);
                return true;
            }
            return false;
        }

        private void TickAftermathRoomEcho(Vector3 feet, Investigation state)
        {
            if (!aftermathEchoArmed || aftermathTimer <= 2f || Time.unscaledTime < nextAftermathEchoAt)
                return;
            aftermathEchoArmed = false;

            // One restrained ambient micro-echo in the next room so the previous Peak scare lingers mentally
            Vector3 backDir = player.Eye != null ? -player.Eye.transform.forward : -player.transform.forward;
            backDir.y = 0f;
            if (backDir.sqrMagnitude < 0.01f) backDir = Vector3.back;
            backDir.Normalize();
            Vector3 echoPos = feet + backDir * 4.4f + Vector3.up * 1.4f;
            string cue = state.layer == Reality.B ? "distantDoorLatch" : "shadowWhisperRoom";
            audioBus?.From(cue, echoPos, 0.48f);
            if (state.settings.sfxCaptions)
            {
                string dir = audioBus?.DirectionTo(echoPos) ?? "phía sau";
                captionCallback?.Invoke($"[Từ {dir} thoáng có tiếng động rất khẽ rồi im bặt.]", 3.2f, false);
            }
        }

        private void TickAdjacentRoomAcoustics(Vector3 feet, Vector3 eyeFwd, Investigation state)
        {
            if (state == null || state.layer == Reality.M || audioBus == null) return;
            if (feet.z < -7.8f && feet.y > -0.5f) return; // Indoors / basement only
            if (PacingPhase == HorrorPacingPhase.Peak || EmotionalStillness01 > 0.15f || deadAirTimer > 0f) return;
            if (Time.unscaledTime < nextAdjacentRoomAt) return;
            TriggerAdjacentRoomAcousticInternal(feet, eyeFwd, state, preferredCue: null);
            nextAdjacentRoomAt = Time.unscaledTime + UnityEngine.Random.Range(34f, 54f);
        }

        internal bool TriggerAdjacentRoomCueForTesting(string preferredCue = null)
        {
            var state = stateGetter?.Invoke();
            if (state == null || player == null || audioBus == null) return false;
            Vector3 fwd = player.Eye != null ? player.Eye.transform.forward : player.transform.forward;
            return TriggerAdjacentRoomAcousticInternal(player.Feet, fwd, state, preferredCue);
        }

        private bool TriggerAdjacentRoomAcousticInternal(Vector3 feet, Vector3 eyeFwd, Investigation state, string preferredCue)
        {
            Vector3 flatFwd = new Vector3(eyeFwd.x, 0f, eyeFwd.z);
            if (flatFwd.sqrMagnitude < 0.01f) flatFwd = Vector3.forward;
            flatFwd.Normalize();
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;
            float sideSign = (adjacentRoomCycle % 2 == 0) ? 1f : -1f;

            string cue;
            if (!string.IsNullOrEmpty(preferredCue))
            {
                cue = preferredCue;
            }
            else if (feet.y < -1.0f)
            {
                cue = (adjacentRoomCycle % 3) switch
                {
                    0 => "pipeResonanceB1",
                    1 => "ceilingFootstep",
                    _ => "distantWheelRoll"
                };
            }
            else if (feet.y > 3.2f)
            {
                cue = (adjacentRoomCycle % 4) switch
                {
                    0 => "nextRoomChair",
                    1 => "distantWheelRoll",
                    2 => "nextRoomTap",
                    _ => "ceilingFootstep"
                };
            }
            else
            {
                cue = (adjacentRoomCycle % 4) switch
                {
                    0 => "nextRoomChair",
                    1 => "nextRoomTap",
                    2 => "ceilingFootstep",
                    _ => "distantWheelRoll"
                };
            }
            adjacentRoomCycle++;

            // Strictly place emitter off-screen (behind adjoining wall, above ceiling slab, or down unseen corridor)
            Vector3 emitterPos = cue switch
            {
                "ceilingFootstep" => feet + flatRight * (sideSign * 1.8f) - flatFwd * 1.4f + Vector3.up * 3.55f,
                "pipeResonanceB1" => feet + flatRight * (sideSign * 5.2f) + flatFwd * 3.8f + Vector3.up * 2.15f,
                "distantWheelRoll" => feet - flatFwd * 8.5f + flatRight * (sideSign * 5.8f) + Vector3.up * 0.65f,
                "nextRoomTap" => feet + flatRight * (sideSign * 5.4f) - flatFwd * 1.2f + Vector3.up * 1.38f,
                _ => feet + flatRight * (sideSign * 6.2f) - flatFwd * 1.6f + Vector3.up * 0.45f
            };

            audioBus.From(cue, emitterPos, 0.72f);
            AdjacentRoomEventCount++;
            LastAdjacentRoomCue = cue;
            LastAdjacentRoomPos = emitterPos;
            paranoiaPulse = Mathf.Max(paranoiaPulse, 0.22f);

            if (state.settings != null && state.settings.sfxCaptions)
            {
                string dir = cue == "ceilingFootstep" ? "tầng trên" : (audioBus.DirectionTo(emitterPos) ?? "phòng bên");
                string desc = cue switch
                {
                    "nextRoomChair" => $"[Từ phòng bên ({dir}) khẽ vang lên tiếng chân ghế gỗ kéo chậm trên nền gạch.]",
                    "nextRoomTap" => $"[Từ vách ngăn ({dir}) có ba tiếng gõ rất nhẹ rồi im bặt.]",
                    "distantWheelRoll" => $"[Từ hành lang khuất ({dir}) thoáng tiếng bánh xe đẩy rỉ sắt lăn rồi dừng hẳn.]",
                    "ceilingFootstep" => "[Trên trần bê tông phía trên khẽ vang ba bước chân chậm rồi tắt lịm.]",
                    "pipeResonanceB1" => $"[Trong đường ống gang B1 ({dir}) dội lên một nhịp vang rỗng kéo dài.]",
                    _ => $"[Từ {dir} có tiếng động khẽ từ không gian khuất.]"
                };
                captionCallback?.Invoke(desc, 3.6f, false);
            }
            return true;
        }

        private bool TryBroadcastContextualPaBark(Investigation state, bool ignoreCooldown)
        {
            if (state == null || state.layer != Reality.B) return false;
            if (!ignoreCooldown && (PacingPhase == HorrorPacingPhase.Peak || EmotionalStillness01 > 0.2f))
            {
                nextPaBarkAt = Time.unscaledTime + 14f;
                return false;
            }

            int distortion = FormService.Distortion(state);
            string barkId = PickPaBarkId(state, distortion);
            if (string.IsNullOrEmpty(barkId))
            {
                nextPaBarkAt = Time.unscaledTime + 35f;
                return false;
            }

            string copy = barkTextLookup?.Invoke(barkId);
            if (string.IsNullOrWhiteSpace(copy))
            {
                nextPaBarkAt = Time.unscaledTime + 35f;
                return false;
            }

            playedPaBarks.Add(barkId);
            LastAmbientPaBarkId = barkId;
            AmbientPaBroadcastCount++;
            nextPaBarkAt = Time.unscaledTime + 54f;

            Vector3 paPos = scene.PaSpeakerAnchor != null
                ? scene.PaSpeakerAnchor.transform.position
                : new Vector3(4.0f, 2.75f, 3.2f);
            audioBus?.PulseAmbienceDip(2.2f, 0.56f);
            audioBus?.From("paStatic", paPos, 0.42f);
            captionCallback?.Invoke($"Loa hành lang · “{copy}”", 5.2f, false);
            NotifyParanoiaPulse(0.32f);
            return true;
        }

        private string PickPaBarkId(Investigation state, int distortion)
        {
            // Canonical PA-AMB-01..06 triggers from Core 07/Voice Bible & Barks
            if (state.chapter is ("CH01" or "CH02") && distortion >= 1 && !playedPaBarks.Contains("PA-AMB-01"))
                return "PA-AMB-01";
            if (state.chapter == "CH03" && !playedPaBarks.Contains("PA-AMB-02"))
                return "PA-AMB-02";
            if (state.chapter is ("CH04" or "CH05") && !playedPaBarks.Contains("PA-AMB-03"))
                return "PA-AMB-03";
            if (state.chapter == "CH06" && distortion >= 2 && !playedPaBarks.Contains("PA-AMB-04"))
                return "PA-AMB-04";
            if (state.chapter == "CH06" && !playedPaBarks.Contains("PA-AMB-05"))
                return "PA-AMB-05";
            if (state.chapter == "CH06" && state.Has("E01") && !playedPaBarks.Contains("PA-AMB-06"))
                return "PA-AMB-06";
            // In CH01/CH02 Layer B with D_zone >= 1 after PA-AMB-01, PA-AMB-04 reinforces 03:17 cognitive dissonance
            if (state.chapter is ("CH01" or "CH02") && distortion >= 1 && state.Happened("CH01-T05") && !playedPaBarks.Contains("PA-AMB-04"))
                return "PA-AMB-04";
            return "";
        }
    }
}
