using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    [Serializable]
    public sealed class RoomLoop
    {
        public AudioSource source;
        [Range(0, 1)] public float level;
        public bool report;
        public bool exteriorOccluded;
        [NonSerialized] public AudioLowPassFilter filter;
        [NonSerialized] public float currentCutoff;
        [NonSerialized] public float mixLevel;
        [NonSerialized] public float obstruction;
    }

    public sealed class EnvironmentalAudio : MonoBehaviour
    {
        public RoomLoop[] loops = Array.Empty<RoomLoop>();
        public AudioSource propCue;
        public AudioClip paper, stamp, slippers, step, stepWet, stepCorridor, switchLayer;
        public AudioClip switchToB, switchToR, doorCreak, doorLatch, curtainSlide, cabinetRoll;
        public AudioClip keyJingle, trolleyRoll, phoneBuzz, paStatic, breakerCut, emergencyHum, distantThunder;
        public AudioClip drawerSlide, paperFlip, clockTick, distantSteps, chairScrape, partitionKnock;
        public VoiceClipEntry[] voiceClips = Array.Empty<VoiceClipEntry>();
        public AudioClip lanMotif;

        public bool ReportLayer { get; set; }
        public bool MemoryEvacuationLayer { get; set; }
        internal FormStatus F101Report { get; set; }

        private sealed class CueVoice
        {
            public AudioSource source;
            public AudioLowPassFilter filter;
            public float level;
            public float obstruction;
            public bool checkWalls;
            public float reverbSend;
            public int importance;
            public double startedAt;
            public double endsAt;
            public float? fixedCutoffHz;
        }

        private const int CueVoiceCount = 16;
        private readonly List<RoomLoop> activeLoops = new();
        private readonly List<CueVoice> cueVoices = new(CueVoiceCount);
        private bool mono;
        private float footstepPitch;
        private readonly AudioClip[] waterSteps = new AudioClip[3];
        private readonly AudioClip[] asphaltWetSteps = new AudioClip[4];
        private readonly AudioClip[] concreteDrySteps = new AudioClip[4];
        private readonly AudioClip[] terrazzoSteps = new AudioClip[4];
        private readonly AudioClip[] corridorTileSteps = new AudioClip[4];
        private readonly AudioClip[] metalGrateSteps = new AudioClip[4];
        private readonly AudioClip[] leavesWetSteps = new AudioClip[4];
        private readonly AudioClip[] clothRustles = new AudioClip[3];
        private readonly AudioClip[] buildingCreaks = new AudioClip[3];
        private readonly AudioClip[] thunderRolls = new AudioClip[2];
        private int nextWaterStep;
        private int stepVariantCursor;
        private int clothVariantCursor;
        private int thunderVariantCursor;
        private float ambienceScale = 0.85f;
        private float sfxScale = 0.90f;
        private float duckGain = 1.0f;
        private float duckTarget = 1.0f;
        private Transform listener;
        private float nextWallCheck;
        private float nextBuildingCreakAt = 34f;
        private float signatureQuietUntil;
        private float signatureGain = 1f;
        private AudioClip signaturePen;
        private AudioClip cradleClick, enamelPedal, ceramicContact, drawerStop;
        private AudioClip pencilTap, gauzeFold, clipTouch;
        private AudioClip signKnock, keyTurn, latchClick, gateSlam, bagZip, clipSnap;
        private AudioClip mailboxLatch, mailboxLidCreak, mailboxPackagePickup, phoneSmsChime, phoneRingNoAnswer, clockEegHum, b08EchoWhisper;
        private AudioClip flashlightClick, bakeliteSwitch, switchDeadBuzz, faucetSputter, lockedRattle, glassKnock, fanPullChain, motorbikeSwitch;
        private AudioClip doorCreakLoopClip, drawerSlideLoopClip;
        private AudioSource dragLoopSource;
        private AudioLowPassFilter dragLoopFilter;
        private float dragLoopTargetGain;
        private float dragLoopCurrentGain;
        private float dragLoopTargetPitch = 1f;
        private float dragLoopUntil;
        internal AudioClip an01VacuumR2B, an01TubeIgnition, an01BreakerCascade, an01EchoDissolve;
        internal AudioClip an01DreadRiser, an01PhoneRing, an01ClockSnap, an01GlassHandprint;
        internal AudioClip an01CorridorSurge, an01BreakerHorror, an01Ch02Overture;
        internal AudioClip an01PenDrop, an01GateSlamLock, an01PhantomNib;
        internal AudioClip b02SilhouetteNotice, b02SilhouetteVanish;
        // DEC-V41-HORROR-EXP-01: 14 mastered 48 kHz psychological horror & atmospheric stems
        private AudioClip horrorInfrasoundClip, horrorFluorStrainClip, horrorHeartPulseClip;
        private AudioClip horrorBreathSlowClip, horrorBreathTenseClip, horrorEegDecisionClip;
        private AudioClip horrorDeadAirClip, horrorGlassReplyClip, horrorDistantLatchClip;
        private AudioClip horrorPipeDropClip, horrorShadowWhisperClip, horrorSorrowClip;
        private AudioClip horrorThresholdCreakClip, horrorSwitchGhostClip;
        private AudioSource horrorInfrasoundSrc, horrorFluorStrainSrc, horrorHeartPulseSrc;
        private AudioSource horrorBreathSlowSrc, horrorBreathTenseSrc, horrorEegDecisionSrc;
        private HorrorAudioMixState horrorMixTarget;
        private float horrorInfrasoundGain, horrorFluorStrainGain, horrorHeartGain;
        private float horrorBreathSlowGain, horrorBreathTenseGain, horrorEegGain;
        private float horrorRoomCompression;
        internal float ActiveHorrorInfrasoundGain => horrorInfrasoundGain;
        internal float ActiveHorrorHeartGain => horrorHeartGain;
        internal float ActiveHorrorEegGain => horrorEegGain;
        internal float ActiveHorrorRoomCompression => horrorRoomCompression;

        // DEC-V43-AUDIO-UX-ID-01: Adaptive Vietnamese Minimal OST & Off-Screen Adjacent-Room Acoustics
        public enum AcousticSpaceKind { Exterior = 0, WardCorridor = 1, UpperArchive = 2, BasementB1 = 3 }
        private AudioClip ostSolitudeClip, ostFirewallClip, ostMemoryRepriseClip;
        private AudioClip nextRoomChairClip, nextRoomTapClip, distantWheelRollClip, ceilingFootstepClip, pipeResonanceB1Clip;
        private AudioSource ostSolitudeSrc, ostFirewallSrc, ostMemoryRepriseSrc, uiClickSrc;
        private float musicScale = 0.65f;
        private float ostSolitudeTarget, ostFirewallTarget, ostMemoryTarget;
        private float ostSolitudeGain, ostFirewallGain, ostMemoryGain;
        private bool finaleRepriseOverride;
        private bool acousticSpaceInit;
        public AcousticSpaceKind CurrentAcousticSpace { get; private set; } = AcousticSpaceKind.Exterior;
        public int AcousticSpaceTransitionCount { get; private set; }
        internal float MusicScale => musicScale;
        internal float ActiveOstSolitudeGain => ostSolitudeGain;
        internal float ActiveOstFirewallGain => ostFirewallGain;
        internal float ActiveOstMemoryGain => ostMemoryGain;
        internal bool HasOstAndAcousticClipsLoaded =>
            ostSolitudeClip != null && ostFirewallClip != null && ostMemoryRepriseClip != null &&
            nextRoomChairClip != null && nextRoomTapClip != null && distantWheelRollClip != null &&
            ceilingFootstepClip != null && pipeResonanceB1Clip != null;
        internal Action<string, string, Vector3, float> OnCuePlayedForCapture;
        private float? exteriorRainCutoffOverride;
        private float exteriorRainGainOverride = 1f;
        private AudioSource handset;
        private AudioSource penWriteLoop;
        private AudioLowPassFilter penWriteFilter;
        private bool penWriteActive;
        private float penWriteGain;
        private float penWriteStrokeActivity = 1f;
        private float penWriteCutoffTarget = 2200f;
        private float penWriteOcclusionGain = 0.55f;
        internal float PenWriteCutoffHz => penWriteFilter != null ? penWriteFilter.cutoffFrequency : 0f;
        internal float PenWriteVolume => penWriteLoop != null ? penWriteLoop.volume : 0f;
        private AudioSource exitBoundaryHumLoop;
        private bool exitBoundaryHumActive;
        private float exitBoundaryHumGain;
        private AudioSource fireBellLoop;
        private float fireBellGain;
        private float tensionDipUntil;
        private float tensionDipFloor = 1f;
        private float tensionGain = 1f;
        private float returnWalkRainScale = 1f;
        internal Transform Listener => listener;
        internal float ExitBoundaryHumGain => exitBoundaryHumGain;

        public string DirectionTo(Vector3 position)
        {
            if (listener == null) return "gần đây";
            Vector3 offset = position - listener.position;
            offset.y = 0f;
            if (offset.sqrMagnitude < 0.25f) return "gần đây";
            Vector3 forward = Vector3.Cross(listener.right, Vector3.up);
            float front = Vector3.Dot(forward, offset);
            float side = Vector3.Dot(listener.right, offset);
            if (Mathf.Abs(side) > Mathf.Abs(front)) return side > 0f ? "bên phải" : "bên trái";
            return front >= 0f ? "phía trước" : "phía sau";
        }

        private void Start()
        {
            for (int i = 0; i < waterSteps.Length; i++)
                waterSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_SoleWater_" + (i + 1));
            for (int i = 0; i < 4; i++)
            {
                asphaltWetSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_AsphaltWet_" + (i + 1));
                concreteDrySteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_ConcreteDry_" + (i + 1));
                terrazzoSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_Terrazzo_" + (i + 1));
                corridorTileSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_CorridorTile_" + (i + 1));
                metalGrateSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_MetalGrate_" + (i + 1));
                leavesWetSteps[i] = Resources.Load<AudioClip>("CTCC/CH01_Step_LeavesWet_" + (i + 1));
            }
            for (int i = 0; i < clothRustles.Length; i++)
                clothRustles[i] = Resources.Load<AudioClip>("CTCC/CH01_ClothRustle_" + (i + 1));
            for (int i = 0; i < buildingCreaks.Length; i++)
                buildingCreaks[i] = Resources.Load<AudioClip>("CTCC/CH01_BuildingCreak_" + (i + 1));
            for (int i = 0; i < thunderRolls.Length; i++)
                thunderRolls[i] = Resources.Load<AudioClip>("CTCC/CH01_ThunderRoll_" + (i + 1));
            flashlightClick ??= Resources.Load<AudioClip>("CTCC/CH01_FlashlightClick");
            bakeliteSwitch ??= Resources.Load<AudioClip>("CTCC/CH01_BakeliteSwitch");
            switchDeadBuzz ??= Resources.Load<AudioClip>("CTCC/CH01_SwitchDeadBuzz");
            faucetSputter ??= Resources.Load<AudioClip>("CTCC/CH01_FaucetSputter");
            lockedRattle ??= Resources.Load<AudioClip>("CTCC/CH01_LockedRattle");
            glassKnock ??= Resources.Load<AudioClip>("CTCC/CH01_GlassKnock");
            fanPullChain ??= Resources.Load<AudioClip>("CTCC/CH01_FanPullChain");
            motorbikeSwitch ??= Resources.Load<AudioClip>("CTCC/CH01_MotorbikeSwitch");
            doorCreakLoopClip ??= Resources.Load<AudioClip>("CTCC/CH01_DoorCreakLoop");
            drawerSlideLoopClip ??= Resources.Load<AudioClip>("CTCC/CH01_DrawerSlideLoop");

            var cam = Camera.main;
            if (cam != null) listener = cam.transform;
            if (loops != null)
            {
                foreach (var loop in loops)
                    AttachLoop(loop);
            }
            // Preload 48 kHz AN01 anchor cues (v1 + v2.0 + AAA v3.0) at startup for zero disk I/O hitch.
            an01VacuumR2B ??= Resources.Load<AudioClip>("CTCC/AN01_AirVacuumR2B");
            an01TubeIgnition ??= Resources.Load<AudioClip>("CTCC/AN01_TubeIgnitionB");
            an01BreakerCascade ??= Resources.Load<AudioClip>("CTCC/AN01_BreakerCascadeB2R");
            an01EchoDissolve ??= Resources.Load<AudioClip>("CTCC/AN01_EchoDissolveT10");
            an01DreadRiser ??= Resources.Load<AudioClip>("CTCC/AN01_HorrorDreadRiser");
            an01PhoneRing ??= Resources.Load<AudioClip>("CTCC/AN01_ImpossiblePhoneRing");
            an01ClockSnap ??= Resources.Load<AudioClip>("CTCC/AN01_ClockReverseSnap");
            an01GlassHandprint ??= Resources.Load<AudioClip>("CTCC/AN01_GlassFrostHandprint");
            an01CorridorSurge ??= Resources.Load<AudioClip>("CTCC/AN01_CorridorSurgeReveal");
            an01BreakerHorror ??= Resources.Load<AudioClip>("CTCC/AN01_BreakerBlackoutHorror");
            an01Ch02Overture ??= Resources.Load<AudioClip>("CTCC/AN01_Ch02OvertureResonance");
            an01PenDrop ??= Resources.Load<AudioClip>("CTCC/AN01_PenDropDesk");
            an01GateSlamLock ??= Resources.Load<AudioClip>("CTCC/AN01_OuterGateSlamLock");
            an01PhantomNib ??= Resources.Load<AudioClip>("CTCC/AN01_PhantomNibScratch");
            b02SilhouetteNotice ??= Resources.Load<AudioClip>("CTCC/CH01_B02_SilhouetteNotice");
            b02SilhouetteVanish ??= Resources.Load<AudioClip>("CTCC/CH01_B02_SilhouetteVanish");
            // DEC-V41-HORROR-EXP-01: Preload all 14 48 kHz horror experience stems (0 disk hitch in gameplay)
            horrorInfrasoundClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_InfrasoundBed");
            horrorFluorStrainClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_FluorescentStrain");
            horrorHeartPulseClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_HeartPulse");
            horrorBreathSlowClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_BreathSlow");
            horrorBreathTenseClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_BreathTense");
            horrorEegDecisionClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_EegDecisionHum");
            horrorDeadAirClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_DeadAirVacuum");
            horrorGlassReplyClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_GlassReplyKnock");
            horrorDistantLatchClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_DistantDoorLatch");
            horrorPipeDropClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_CeilingPipeDrop");
            horrorShadowWhisperClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_ShadowWhisperRoom");
            horrorSorrowClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_SorrowResonance");
            horrorThresholdCreakClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_ThresholdCreak");
            horrorSwitchGhostClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Horror_SwitchClickGhost");
            // DEC-V43-AUDIO-UX-ID-01: Preload 3 Vietnamese minimal OST loops + 5 adjacent-room acoustic one-shots
            ostSolitudeClip ??= Resources.Load<AudioClip>("CTCC/CTCC_OST_AnSinhSolitude");
            ostFirewallClip ??= Resources.Load<AudioClip>("CTCC/CTCC_OST_FirewallDissonance");
            ostMemoryRepriseClip ??= Resources.Load<AudioClip>("CTCC/CTCC_OST_MemoryReprise");
            nextRoomChairClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_NextRoomChair");
            nextRoomTapClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_NextRoomTap");
            distantWheelRollClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_DistantWheelRoll");
            ceilingFootstepClip ??= Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_CeilingFootstep");
            pipeResonanceB1Clip ??= Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_PipeResonanceB1");
        }

        public float ListeningFocus01 { get; set; }

        internal void SetOstMix(float solitude01, float firewall01, float memoryReprise01)
        {
            ostSolitudeTarget = Mathf.Clamp01(solitude01);
            ostFirewallTarget = Mathf.Clamp01(firewall01);
            ostMemoryTarget = Mathf.Clamp01(memoryReprise01);
        }

        internal void SetFinaleRepriseOverride(bool active)
        {
            finaleRepriseOverride = active;
        }

        internal void PlayUiClick(float gain = 0.22f)
        {
            if (sfxScale <= 0.01f || AudioListener.volume <= 0.01f) return;
            var clip = clipTouch != null ? clipTouch : clipTouch = Resources.Load<AudioClip>("CTCC/CH01_ClipTouch");
            if (clip == null) clip = paper;
            if (clip == null) return;
            if (uiClickSrc == null)
            {
                var go = new GameObject("UI Tactile Feedback");
                go.transform.SetParent(transform, false);
                uiClickSrc = go.AddComponent<AudioSource>();
                uiClickSrc.playOnAwake = false;
                uiClickSrc.loop = false;
                uiClickSrc.spatialBlend = 0f;
                uiClickSrc.reverbZoneMix = 0f;
                uiClickSrc.ignoreListenerPause = true;
                uiClickSrc.priority = 96;
            }
            uiClickSrc.pitch = UnityEngine.Random.Range(0.97f, 1.04f);
            uiClickSrc.PlayOneShot(clip, Mathf.Clamp01(gain) * sfxScale);
        }

        internal void ResetAcousticTracking()
        {
            acousticSpaceInit = false;
            AcousticSpaceTransitionCount = 0;
            finaleRepriseOverride = false;
        }

        private static AcousticSpaceKind ClassifyAcousticSpace(Vector3 p)
        {
            if (p.y < -1.0f) return AcousticSpaceKind.BasementB1;
            if (p.y > 3.2f) return AcousticSpaceKind.UpperArchive;
            // Exterior courtyard / street / open inner light court
            bool inMainFootprint = p.x >= -1.05f && p.x <= 17.15f && p.z >= -8.02f && p.z <= 22.05f;
            bool inLightCourt = p.x >= 5.58f && p.x <= 14.22f && p.z >= 8.08f && p.z <= 14.12f;
            if (!inMainFootprint || inLightCourt) return AcousticSpaceKind.Exterior;
            return AcousticSpaceKind.WardCorridor;
        }

        private void DriveOstLoop(
            ref AudioSource slot,
            string label,
            AudioClip clip,
            ref float currentGain,
            float target01,
            float ceilingVol,
            float silenceSuppress,
            float dt)
        {
            if (musicScale <= 0.005f)
            {
                currentGain = 0f;
                if (slot != null)
                {
                    slot.volume = 0f;
                    if (slot.isPlaying) slot.Stop();
                }
                return;
            }
            float clamped = Mathf.Clamp01(target01) * silenceSuppress;
            float rate = clamped > currentGain ? 0.42f : 0.72f;
            currentGain = Mathf.MoveTowards(currentGain, clamped, dt * rate);
            if (currentGain <= 0.002f)
            {
                if (slot != null)
                {
                    slot.volume = 0f;
                    if (slot.isPlaying) slot.Stop();
                }
                return;
            }
            var src = EnsureHorrorLoop(ref slot, label, clip);
            if (src == null) return;
            float voiceDuck = duckGain < 0.90f ? 0.56f : 1f;
            src.priority = 120;
            src.volume = currentGain * ceilingVol * musicScale * voiceDuck * signatureGain;
            if (!src.isPlaying) src.Play();
        }

        internal void SetHorrorMix(HorrorAudioMixState mix)
        {
            horrorMixTarget = mix;
        }

        internal void ClearHorrorMix()
        {
            horrorMixTarget = default;
            horrorInfrasoundGain = 0f;
            horrorFluorStrainGain = 0f;
            horrorHeartGain = 0f;
            horrorBreathSlowGain = 0f;
            horrorBreathTenseGain = 0f;
            horrorEegGain = 0f;
            horrorRoomCompression = 0f;
            StopHorrorLoop(horrorInfrasoundSrc);
            StopHorrorLoop(horrorFluorStrainSrc);
            StopHorrorLoop(horrorHeartPulseSrc);
            StopHorrorLoop(horrorBreathSlowSrc);
            StopHorrorLoop(horrorBreathTenseSrc);
            StopHorrorLoop(horrorEegDecisionSrc);
            ostSolitudeTarget = 0f;
            ostFirewallTarget = 0f;
            ostMemoryTarget = 0f;
            ostSolitudeGain = 0f;
            ostFirewallGain = 0f;
            ostMemoryGain = 0f;
            finaleRepriseOverride = false;
            StopHorrorLoop(ostSolitudeSrc);
            StopHorrorLoop(ostFirewallSrc);
            StopHorrorLoop(ostMemoryRepriseSrc);
        }

        private static void StopHorrorLoop(AudioSource src)
        {
            if (src == null) return;
            src.volume = 0f;
            if (src.isPlaying) src.Stop();
        }

        private AudioSource EnsureHorrorLoop(ref AudioSource slot, string label, AudioClip clip)
        {
            if (slot != null) return slot;
            if (clip == null) return null;
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            slot = go.AddComponent<AudioSource>();
            slot.clip = clip;
            slot.loop = true;
            slot.playOnAwake = false;
            slot.spatialBlend = 0f;
            slot.reverbZoneMix = 0f;
            slot.dopplerLevel = 0f;
            slot.priority = 112;
            slot.volume = 0f;
            if (propCue != null) slot.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
            return slot;
        }

        private void DriveHorrorLoop(
            ref AudioSource slot,
            string label,
            AudioClip clip,
            ref float currentGain,
            float target01,
            float ceilingVol,
            float busScale,
            float dt,
            float pitch = 1f)
        {
            float clamped = Mathf.Clamp01(target01);
            float rate = clamped > currentGain ? 1.4f : 0.95f;
            currentGain = Mathf.MoveTowards(currentGain, clamped, dt * rate);
            if (currentGain <= 0.002f)
            {
                if (slot != null)
                {
                    slot.volume = 0f;
                    if (slot.isPlaying) slot.Stop();
                }
                return;
            }
            var src = EnsureHorrorLoop(ref slot, label, clip);
            if (src == null) return;
            src.pitch = pitch;
            src.volume = currentGain * ceilingVol * busScale * duckGain;
            if (!src.isPlaying) src.Play();
        }

        internal void StopActiveTransitionCues()
        {
            for (int i = 0; i < cueVoices.Count; i++)
            {
                var v = cueVoices[i];
                if (v != null && v.importance == 1 && v.source != null && v.source.isPlaying)
                    v.source.Stop();
            }
        }

        public void RegisterZoneLoops(RoomLoop[] extra)
        {
            if (extra == null) return;
            foreach (var loop in extra)
                AttachLoop(loop);
        }

        public void UnregisterZoneLoops(RoomLoop[] extra)
        {
            if (extra == null) return;
            foreach (var loop in extra)
                if (loop != null && activeLoops.Remove(loop) && loop.source != null)
                    loop.source.Stop();
        }

        private void AttachLoop(RoomLoop loop)
        {
            if (loop == null || loop.source == null || activeLoops.Contains(loop)) return;
            activeLoops.Add(loop);
            loop.mixLevel = 0f;
            loop.obstruction = 0f;
            loop.source.volume = 0f;
            loop.source.spatialBlend = mono ? 0f : 1f;
            loop.source.reverbZoneMix = mono ? 0f : 0.40f;
            if (loop.exteriorOccluded)
            {
                loop.filter = loop.source.gameObject.GetComponent<AudioLowPassFilter>();
                if (loop.filter == null)
                    loop.filter = loop.source.gameObject.AddComponent<AudioLowPassFilter>();
                loop.currentCutoff = 3200f;
                loop.filter.cutoffFrequency = 3200f;
            }
            if (Application.isPlaying && loop.source.clip != null)
                loop.source.Play();
        }

        public void SetVoiceDucking(bool ducking)
        {
            duckTarget = ducking ? 0.56f : 1.0f;
        }

        internal void LeaveSilenceAfterStamp(float seconds) => signatureQuietUntil = Time.unscaledTime + seconds;

        /// <summary>
        /// Walkthrough III mix discipline: brief tension ambience dip that never cuts master/footsteps to 0 dBFS.
        /// </summary>
        internal void PulseAmbienceDip(float seconds, float floor = 0.18f)
        {
            tensionDipUntil = Mathf.Max(tensionDipUntil, Time.unscaledTime + Mathf.Clamp(seconds, 0.2f, 4.5f));
            tensionDipFloor = Mathf.Clamp(floor, 0.12f, 0.85f);
        }

        internal void SetReturnWalkRainScale(float scale) =>
            returnWalkRainScale = Mathf.Clamp(scale, 0.42f, 1f);

        /// <summary>
        /// AnchorCinematicDirector acoustic pressure hook: smoothly sweeps exterior rain Low-Pass cutoff
        /// (e.g., 8500 -> 480 Hz pre-threshold vacuum on T03, or 600 -> 8500 Hz J-cut burst on T08).
        /// </summary>
        internal void SetExteriorRainLowPassOverride(float? cutoffHz, float gainScale = 1f)
        {
            exteriorRainCutoffOverride = cutoffHz.HasValue ? Mathf.Clamp(cutoffHz.Value, 180f, 12000f) : null;
            exteriorRainGainOverride = Mathf.Clamp(gainScale, 0.04f, 1.25f);
        }

        internal void ClearExteriorRainOverride()
        {
            exteriorRainCutoffOverride = null;
            exteriorRainGainOverride = 1f;
        }

        internal bool HasExteriorRainOverride => exteriorRainCutoffOverride.HasValue;

        internal void SetPenWriting(bool active, Vector3 worldPos, float strokeActivity = 1f, float animNormalizedTime = -1f)
        {
            penWriteActive = active;
            penWriteStrokeActivity = Mathf.Clamp01(strokeActivity);
            if (active && penWriteLoop == null)
            {
                var clip = Resources.Load<AudioClip>("CTCC/CH01_PenWrite");
                if (clip == null) return;
                var go = new GameObject("Lan Desk Pen Loop");
                go.transform.SetParent(transform, false);
                go.transform.position = worldPos;
                penWriteLoop = go.AddComponent<AudioSource>();
                penWriteLoop.clip = clip;
                penWriteLoop.loop = true;
                penWriteLoop.playOnAwake = false;
                penWriteLoop.dopplerLevel = 0f;
                penWriteLoop.rolloffMode = AudioRolloffMode.Logarithmic;
                penWriteLoop.minDistance = 0.65f;
                penWriteLoop.maxDistance = 4.6f;
                penWriteLoop.reverbZoneMix = 0.20f;
                penWriteLoop.volume = 0f;
                penWriteFilter = go.AddComponent<AudioLowPassFilter>();
                penWriteFilter.cutoffFrequency = 2200f;
                if (propCue != null) penWriteLoop.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
                penWriteLoop.Play();
            }
            if (penWriteLoop != null)
            {
                penWriteLoop.transform.position = worldPos;
                if (active)
                {
                    if (!penWriteLoop.isPlaying)
                    {
                        if (animNormalizedTime >= 0f && penWriteLoop.clip != null)
                            penWriteLoop.time = Mathf.Repeat(animNormalizedTime, 0.99f) * penWriteLoop.clip.length;
                        penWriteLoop.Play();
                    }
                    else if (animNormalizedTime >= 0f && penWriteLoop.clip != null && penWriteLoop.clip.length > 0.5f)
                    {
                        // Gently lock loop phase to Lan's 4.5s writing clip so pen-down & pen-lift stays synced!
                        float targetSec = Mathf.Repeat(animNormalizedTime, 0.99f) * penWriteLoop.clip.length;
                        float drift = Mathf.Abs(penWriteLoop.time - targetSec);
                        if (drift > 0.35f && drift < penWriteLoop.clip.length - 0.35f)
                            penWriteLoop.time = targetSec;
                    }
                }
            }
        }

        /// <summary>
        /// Phase 3 B07 WR05: Smoothly fades in/out the low atmospheric gate threshold dread hum while
        /// Minh pushes outward against WR05. Stops cleanly when released or muted.
        /// </summary>
        internal void SetExitBoundaryHum(bool active, Vector3 gateWorldPos)
        {
            exitBoundaryHumActive = active;
            if (active && exitBoundaryHumLoop == null)
            {
                var clip = Resources.Load<AudioClip>("CTCC/CH01_ExitBoundaryHum");
                if (clip == null) return;
                var go = new GameObject("WR05 Exit Boundary Hum Loop");
                go.transform.SetParent(transform, false);
                go.transform.position = gateWorldPos;
                exitBoundaryHumLoop = go.AddComponent<AudioSource>();
                exitBoundaryHumLoop.clip = clip;
                exitBoundaryHumLoop.loop = true;
                exitBoundaryHumLoop.playOnAwake = false;
                exitBoundaryHumLoop.dopplerLevel = 0f;
                exitBoundaryHumLoop.rolloffMode = AudioRolloffMode.Linear;
                exitBoundaryHumLoop.minDistance = 1.4f;
                exitBoundaryHumLoop.maxDistance = 10.0f;
                exitBoundaryHumLoop.volume = 0f;
                if (propCue != null) exitBoundaryHumLoop.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
                exitBoundaryHumLoop.Play();
            }
            if (exitBoundaryHumLoop != null)
            {
                exitBoundaryHumLoop.transform.position = gateWorldPos;
                if (active && !exitBoundaryHumLoop.isPlaying) exitBoundaryHumLoop.Play();
            }
        }

        internal static float DistanceGain(AudioSource source, Transform ear)
        {
            if (ear == null) return 1f;
            float distance = Vector3.Distance(ear.position, source.transform.position);
            return 1f - Mathf.InverseLerp(source.minDistance, source.maxDistance, distance);
        }

        /// <summary>
        /// Multi-ray acoustic occlusion & doorway diffraction (0 = clear LOS, ~0.5 = diffracted around corner/doorway, 1 = deep behind solid wall).
        /// For short distances (<= 1.8m) uses strict direct ray so tight test walls & glass panes preserve sharp acoustic separation.
        /// </summary>
        private float ComputeOcclusion(Vector3 target)
        {
            if (listener == null) return 0f;
            Vector3 origin = listener.position;
            Vector3 offset = target - origin;
            float distance = offset.magnitude;
            if (distance <= 0.55f) return 0f;
            Vector3 dir = offset / distance;
            bool directBlocked = Physics.Raycast(origin, dir, distance - 0.32f,
                HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
            if (!directBlocked) return 0f;
            if (distance <= 1.85f) return 1f;

            // Acoustic diffraction probes around doorway jambs & transoms (3 lightweight rays at 10 Hz cadence!)
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            if (right.sqrMagnitude < 0.001f) right = Vector3.right;
            else right.Normalize();
            float spread = Mathf.Clamp(distance * 0.14f, 0.35f, 0.65f);
            int blockedProbes = 1; // direct ray already blocked
            Vector3[] offsets = { right * spread, -right * spread, Vector3.up * (spread * 0.72f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 probeTarget = target + offsets[i];
                Vector3 probeDelta = probeTarget - origin;
                float probeDist = probeDelta.magnitude;
                if (probeDist > 0.4f && Physics.Raycast(origin, probeDelta / probeDist, probeDist - 0.30f,
                    HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                {
                    blockedProbes++;
                }
            }
            // 1/4 blocked -> 0.48 (gentle doorway bleed), 2/4 -> 0.68, 3/4 -> 0.84, 4/4 -> 1.0 (full solid wall)
            return blockedProbes switch
            {
                1 => 0.48f,
                2 => 0.68f,
                3 => 0.84f,
                _ => 1.0f
            };
        }

        private float CutoffForOcclusion(float occlusion, float distance)
        {
            // Air absorption softly attenuates ultra-highs beyond 8m even on clear outdoor paths
            float airCeiling = Mathf.Lerp(22000f, 10500f, Mathf.InverseLerp(7f, 34f, distance));
            if (occlusion <= 0.01f) return airCeiling;
            // Exponential perceptual frequency scale: 1.0 -> 1850 Hz (strictly < 3000 Hz QA check!), 0.48 -> ~5800 Hz
            float occludedHz = Mathf.Lerp(airCeiling, 1850f, Mathf.Pow(occlusion, 0.72f));
            return Mathf.Min(airCeiling, occludedHz);
        }

        /// <summary>
        /// Continuous velocity-mapped analog drag foley for doors, gates & drawers (pitch & volume follow live hand movement!).
        /// </summary>
        internal void UpdateDragFoley(bool isDrawer, Vector3 worldPos, float normalizedSpeed, float gain = 1f)
        {
            AudioClip clip = isDrawer ? drawerSlideLoopClip : doorCreakLoopClip;
            if (clip == null) return;
            if (dragLoopSource == null)
            {
                var go = new GameObject("Physical Drag Foley Loop");
                go.transform.SetParent(transform, false);
                dragLoopSource = go.AddComponent<AudioSource>();
                dragLoopSource.loop = true;
                dragLoopSource.playOnAwake = false;
                dragLoopSource.dopplerLevel = 0f;
                dragLoopSource.rolloffMode = AudioRolloffMode.Linear;
                dragLoopSource.minDistance = 0.8f;
                dragLoopSource.maxDistance = 8.5f;
                dragLoopSource.volume = 0f;
                if (propCue != null) dragLoopSource.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
                dragLoopFilter = go.AddComponent<AudioLowPassFilter>();
                dragLoopFilter.cutoffFrequency = 6800f;
            }
            if (dragLoopSource.clip != clip)
            {
                dragLoopSource.Stop();
                dragLoopSource.clip = clip;
            }
            dragLoopSource.transform.position = worldPos;
            float speed = Mathf.Clamp01(normalizedSpeed);
            dragLoopTargetGain = speed > 0.02f ? Mathf.Lerp(0.035f, 0.48f, speed) * gain : 0f;
            dragLoopTargetPitch = Mathf.Lerp(0.84f, 1.18f, speed);
            dragLoopUntil = Time.unscaledTime + .09f;
            if (dragLoopTargetGain > 0.01f && !dragLoopSource.isPlaying)
                dragLoopSource.Play();
        }

        internal void StopDragFoley()
        {
            dragLoopTargetGain = 0f;
        }

        private void Update()
        {
            if (listener == null && Camera.main != null) listener = Camera.main.transform;
            float dt = Time.unscaledDeltaTime;
            duckGain = Mathf.MoveTowards(duckGain, duckTarget, dt * (duckTarget < duckGain ? 4f : 0.95f));
            float signatureTarget = Time.unscaledTime < signatureQuietUntil ? 0.14f : 1f;
            signatureGain = Mathf.MoveTowards(signatureGain, signatureTarget, dt * (signatureTarget < signatureGain ? 9f : 1.8f));
            float tensionTarget = Time.unscaledTime < tensionDipUntil ? tensionDipFloor : 1f;
            tensionGain = Mathf.MoveTowards(tensionGain, tensionTarget, dt * (tensionTarget < tensionGain ? 6.5f : 1.3f));
            bool checkOcclusion = Time.unscaledTime >= nextWallCheck;
            if (checkOcclusion) nextWallCheck = Time.unscaledTime + 0.1f;

            for (int i = activeLoops.Count - 1; i >= 0; i--)
            {
                var loop = activeLoops[i];
                var source = loop?.source;
                if (source == null)
                {
                    activeLoops.RemoveAt(i);
                    continue;
                }
                bool loopActive = MemoryEvacuationLayer
                    ? false
                    : ReportLayer == loop.report;
                loop.mixLevel = Mathf.MoveTowards(loop.mixLevel, loopActive ? 1f : 0f, dt / 0.75f);

                if (loop.exteriorOccluded && loop.filter != null && listener != null)
                {
                    if (exteriorRainCutoffOverride.HasValue)
                    {
                        loop.currentCutoff = exteriorRainCutoffOverride.Value;
                        loop.filter.cutoffFrequency = Mathf.MoveTowards(loop.filter.cutoffFrequency, loop.currentCutoff, dt * 14000f);
                    }
                    else
                    {
                        if (checkOcclusion && loop.mixLevel > 0f && DistanceGain(source, listener) > 0f)
                        {
                            float occ = ComputeOcclusion(source.transform.position);
                            loop.currentCutoff = Mathf.Lerp(8800f, 1180f, occ);
                        }
                        loop.filter.cutoffFrequency = Mathf.MoveTowards(loop.filter.cutoffFrequency, loop.currentCutoff, dt * 3800f);
                    }
                    loop.obstruction = Mathf.MoveTowards(loop.obstruction, Mathf.InverseLerp(8800f, 1180f, loop.currentCutoff), dt * 4f);
                }

                float distance = mono ? DistanceGain(source, listener) : 1f;
                float envelope = Mathf.Sin(loop.mixLevel * Mathf.PI * 0.5f);
                if (source.clip != null && source.clip.name == "Fan" && source.transform.position.x > 6f)
                {
                    float pitch = F101Report switch
                    {
                        FormStatus.Affirmed => 1.10f,
                        FormStatus.Unverified => 0.69f,
                        FormStatus.Refuted => 0.85f,
                        _ => 1f
                    };
                    source.pitch = Mathf.MoveTowards(source.pitch, pitch, dt * 0.6f);
                }
                float rainFactor = !loop.report && loop.exteriorOccluded ? returnWalkRainScale * exteriorRainGainOverride : 1f;
                float compressionFactor = 1f - horrorRoomCompression * 0.48f;
                source.volume = loop.level * envelope * ambienceScale * duckGain * signatureGain * tensionGain * compressionFactor * rainFactor * distance * (1f - 0.36f * loop.obstruction);
            }

            // DEC-V41-HORROR-EXP-01: Dynamic room-tone compression & 6 sub-perceptual 48 kHz psychological horror beds
            horrorRoomCompression = Mathf.MoveTowards(horrorRoomCompression, Mathf.Clamp01(horrorMixTarget.RoomToneCompression), dt * 2.2f);
            DriveHorrorLoop(ref horrorInfrasoundSrc, "Horror Infrasound Bed", horrorInfrasoundClip,
                ref horrorInfrasoundGain, horrorMixTarget.Infrasound, 0.26f, ambienceScale, dt);
            DriveHorrorLoop(ref horrorFluorStrainSrc, "Horror Fluorescent Strain", horrorFluorStrainClip,
                ref horrorFluorStrainGain, horrorMixTarget.FluorescentStrain, 0.16f, ambienceScale, dt);
            DriveHorrorLoop(ref horrorHeartPulseSrc, "Horror Heart Pulse", horrorHeartPulseClip,
                ref horrorHeartGain, horrorMixTarget.HeartPulse, 0.24f, sfxScale, dt,
                Mathf.Clamp(horrorMixTarget.HeartPitch > 0.1f ? horrorMixTarget.HeartPitch : 1f, 0.84f, 1.44f));
            DriveHorrorLoop(ref horrorBreathSlowSrc, "Horror Breath Slow", horrorBreathSlowClip,
                ref horrorBreathSlowGain, horrorMixTarget.BreathSlow, 0.15f, sfxScale, dt);
            DriveHorrorLoop(ref horrorBreathTenseSrc, "Horror Breath Tense", horrorBreathTenseClip,
                ref horrorBreathTenseGain, horrorMixTarget.BreathTense, 0.20f, sfxScale, dt);
            DriveHorrorLoop(ref horrorEegDecisionSrc, "Horror EEG Decision Hum", horrorEegDecisionClip,
                ref horrorEegGain, horrorMixTarget.EegDecisionHum, 0.18f, ambienceScale, dt);

            // DEC-V43-AUDIO-UX-ID-01: Adaptive Vietnamese Minimal OST (strictly respects musicVolume & yields to Dead-Air silence)
            float ostSilenceSuppress = finaleRepriseOverride
                ? 1f
                : Mathf.Clamp01(1f - horrorRoomCompression * 0.85f) * Mathf.Clamp01(tensionGain);
            float effectiveSolitude = finaleRepriseOverride ? 0f : ostSolitudeTarget;
            float effectiveFirewall = finaleRepriseOverride ? 0f : ostFirewallTarget;
            float effectiveMemory = finaleRepriseOverride ? 0.88f : ostMemoryTarget;
            DriveOstLoop(ref ostSolitudeSrc, "OST An Sinh Solitude", ostSolitudeClip,
                ref ostSolitudeGain, effectiveSolitude, 0.24f, ostSilenceSuppress, dt);
            DriveOstLoop(ref ostFirewallSrc, "OST Firewall Dissonance", ostFirewallClip,
                ref ostFirewallGain, effectiveFirewall, 0.20f, ostSilenceSuppress, dt);
            DriveOstLoop(ref ostMemoryRepriseSrc, "OST Memory Reprise", ostMemoryRepriseClip,
                ref ostMemoryGain, effectiveMemory, 0.30f, finaleRepriseOverride ? 1f : ostSilenceSuppress, dt);

            // Track physical acoustic-space transitions (Exterior <-> WardCorridor <-> UpperArchive <-> BasementB1)
            if (listener != null)
            {
                var nextSpace = ClassifyAcousticSpace(listener.position);
                if (!acousticSpaceInit)
                {
                    CurrentAcousticSpace = nextSpace;
                    acousticSpaceInit = true;
                }
                else if (nextSpace != CurrentAcousticSpace)
                {
                    CurrentAcousticSpace = nextSpace;
                    AcousticSpaceTransitionCount++;
                    // Brief subtle room-tone pressure breath on crossing exterior/basement thresholds
                    PulseAmbienceDip(0.55f, 0.78f);
                }
            }

            if (penWriteLoop != null)
            {
                float distToEar = listener != null ? Vector3.Distance(listener.position, penWriteLoop.transform.position) : 99f;
                bool withinHearRange = distToEar <= 5.2f;
                float targetPen = penWriteActive && ReportLayer && withinHearRange ? 1f : 0f;
                penWriteGain = Mathf.MoveTowards(penWriteGain, targetPen, dt * (targetPen < penWriteGain ? 5.5f : 2.2f));
                penWriteLoop.spatialBlend = mono ? 0f : 1f;

                if (checkOcclusion && listener != null && penWriteGain > 0.005f)
                {
                    Vector3 penPos = penWriteLoop.transform.position;
                    Vector3 toEar = listener.position - penPos;
                    float len = toEar.magnitude;
                    if (len > 0.35f && Physics.Raycast(penPos, toEar / len, out var hit, len - 0.15f,
                        HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                    {
                        string hitName = hit.collider != null ? hit.collider.name : "";
                        bool isReceptionGlass =
                            (hit.point.x > 1.72f && hit.point.x < 2.28f && hit.point.z > -4.65f && hit.point.z < -1.85f) ||
                            hitName.IndexOf("Glass", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            hitName.IndexOf("Partition", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (isReceptionGlass)
                        {
                            penWriteCutoffTarget = 2100f;
                            penWriteOcclusionGain = 0.52f;
                        }
                        else
                        {
                            penWriteCutoffTarget = 680f;
                            penWriteOcclusionGain = 0.16f;
                        }
                    }
                    else
                    {
                        penWriteCutoffTarget = 8800f;
                        penWriteOcclusionGain = 1.0f;
                    }
                }
                if (penWriteFilter != null)
                    penWriteFilter.cutoffFrequency = Mathf.MoveTowards(penWriteFilter.cutoffFrequency, penWriteCutoffTarget, dt * 6500f);

                // Smoothly gate by stroke activity while keeping delicate paper-palm rustle audible during rest
                float strokeGate = Mathf.Lerp(0.24f, 1.0f, penWriteStrokeActivity);
                float distAtten = mono
                    ? (1f - Mathf.SmoothStep(0.65f, 4.6f, distToEar))
                    : Mathf.Clamp01(1f - Mathf.InverseLerp(3.6f, 5.0f, distToEar));
                penWriteLoop.volume = 0.24f * penWriteGain * strokeGate * penWriteOcclusionGain * sfxScale * duckGain * signatureGain * tensionGain * distAtten;
                if (penWriteGain <= 0.001f && penWriteLoop.isPlaying) penWriteLoop.Stop();
            }

            if (exitBoundaryHumLoop != null)
            {
                float targetHum = exitBoundaryHumActive ? 1f : 0f;
                exitBoundaryHumGain = Mathf.MoveTowards(exitBoundaryHumGain, targetHum, dt * (targetHum < exitBoundaryHumGain ? 4.8f : 2.6f));
                exitBoundaryHumLoop.spatialBlend = mono ? 0f : 0.65f;
                float humDist = mono ? DistanceGain(exitBoundaryHumLoop, listener) : 1f;
                exitBoundaryHumLoop.volume = 0.46f * exitBoundaryHumGain * sfxScale * duckGain * humDist;
                if (exitBoundaryHumGain <= 0.001f && exitBoundaryHumLoop.isPlaying) exitBoundaryHumLoop.Stop();
            }

            if (MemoryEvacuationLayer && fireBellLoop == null)
            {
                var clip = Resources.Load<AudioClip>("CTCC/CH05_FireBell");
                if (clip != null)
                {
                    var go = new GameObject("CH05 Evacuation Fire Bell Loop");
                    go.transform.SetParent(transform, false);
                    fireBellLoop = go.AddComponent<AudioSource>();
                    fireBellLoop.clip = clip;
                    fireBellLoop.loop = true;
                    fireBellLoop.playOnAwake = false;
                    fireBellLoop.spatialBlend = 0f;
                    fireBellLoop.reverbZoneMix = 0f;
                    fireBellLoop.volume = 0f;
                    if (propCue != null) fireBellLoop.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
                    fireBellLoop.Play();
                }
            }
            if (fireBellLoop != null)
            {
                float targetBell = MemoryEvacuationLayer ? 1f : 0f;
                fireBellGain = Mathf.MoveTowards(fireBellGain, targetBell, dt * (targetBell < fireBellGain ? 4.5f : 1.2f));
                if (MemoryEvacuationLayer && !fireBellLoop.isPlaying) fireBellLoop.Play();
                fireBellLoop.volume = 0.24f * fireBellGain * ambienceScale * duckGain;
                if (fireBellGain <= 0.001f && fireBellLoop.isPlaying) fireBellLoop.Stop();
            }

            if (dragLoopSource != null)
            {
                if (Time.unscaledTime >= dragLoopUntil) StopDragFoley();
                dragLoopCurrentGain = Mathf.MoveTowards(dragLoopCurrentGain, dragLoopTargetGain, dt * (dragLoopTargetGain > dragLoopCurrentGain ? 9.5f : 6.5f));
                dragLoopSource.spatialBlend = mono ? 0f : 1f;
                dragLoopSource.reverbZoneMix = mono ? 0f : 0.45f;
                if (checkOcclusion && dragLoopSource.isPlaying)
                    dragLoopFilter.cutoffFrequency = CutoffForOcclusion(ComputeOcclusion(dragLoopSource.transform.position),
                        listener != null ? Vector3.Distance(listener.position, dragLoopSource.transform.position) : 0f);
                dragLoopSource.pitch = Mathf.Lerp(dragLoopSource.pitch, dragLoopTargetPitch, 1f - Mathf.Exp(-dt * 12f));
                dragLoopSource.volume = dragLoopCurrentGain * sfxScale * duckGain;
                if (dragLoopCurrentGain <= 0.002f && dragLoopSource.isPlaying)
                    dragLoopSource.Stop();
            }

            // Subtle nocturnal building timber/pipe settling creaks strictly indoors in lonely R (2012)
            if (!ReportLayer && !MemoryEvacuationLayer && listener != null && Time.unscaledTime >= nextBuildingCreakAt && AudioListener.volume > 0.01f)
            {
                nextBuildingCreakAt = Time.unscaledTime + UnityEngine.Random.Range(34f, 58f);
                Vector3 ear = listener.position;
                if (ear.z > -7.5f && ear.z < 18.0f && ear.x > -1.5f && ear.x < 16.5f)
                {
                    Vector3 creakPos = ear + new Vector3(UnityEngine.Random.Range(-4.5f, 4.5f), UnityEngine.Random.Range(1.4f, 2.2f), UnityEngine.Random.Range(-4.0f, 4.5f));
                    From("buildingCreak", creakPos, UnityEngine.Random.Range(0.28f, 0.46f));
                }
            }

            double now = AudioSettings.dspTime;
            foreach (var cue in cueVoices)
            {
                if (cue.endsAt <= now) continue;
                if (checkOcclusion && cue.checkWalls)
                    cue.obstruction = ComputeOcclusion(cue.source.transform.position);
                float dist = listener != null ? Vector3.Distance(listener.position, cue.source.transform.position) : 1f;
                float cutoff = cue.fixedCutoffHz ?? CutoffForOcclusion(cue.obstruction, dist);
                cue.filter.cutoffFrequency = cue.fixedCutoffHz.HasValue
                    ? cutoff
                    : Mathf.Lerp(cue.filter.cutoffFrequency, cutoff, 1f - Mathf.Exp(-dt * 16f));
                UpdateCueMix(cue);
            }
        }

        public void Apply(VisitSettings options)
        {
            AudioListener.volume = Mathf.Clamp01(options.volume);
            ambienceScale = Mathf.Clamp01(options.ambienceVolume);
            sfxScale = Mathf.Clamp01(options.sfxVolume);
            musicScale = Mathf.Clamp01(options.musicVolume >= 0f ? options.musicVolume : 0.65f);
            mono = options.monoAudio;
            foreach (var loop in activeLoops)
                if (loop?.source != null)
                {
                    loop.source.spatialBlend = mono ? 0f : 1f;
                    loop.source.reverbZoneMix = mono ? 0f : 0.40f;
                }
            foreach (var cue in cueVoices)
                if (cue.endsAt > AudioSettings.dspTime)
                    UpdateCueMix(cue);
            if (handset != null)
                handset.volume = .62f * sfxScale;
        }

        private void UpdateCueMix(CueVoice cue)
        {
            float distance = mono ? DistanceGain(cue.source, listener) : 1f;
            cue.source.spatialBlend = mono ? 0f : 1f;
            cue.source.reverbZoneMix = mono ? 0f : cue.reverbSend;
            float wallGain = Mathf.Lerp(0.64f, 1f, Mathf.InverseLerp(2300f, 22000f, cue.filter.cutoffFrequency));
            // DEC-V42-DESIGN-NARR-01: Focused Listening (RMB / V) lifts distant spatial clarity up to +24%
            float listenBoost = 1f + Mathf.Clamp01(ListeningFocus01) * 0.24f;
            cue.source.volume = Mathf.Clamp01(cue.level * sfxScale * distance * wallGain * listenBoost);
        }

        private CueVoice AcquireCue(int importance, double now)
        {
            CueVoice replace = null;
            foreach (var voice in cueVoices)
            {
                if (voice.endsAt <= now) return voice;
                if (voice.importance <= importance && (replace == null || voice.importance < replace.importance ||
                    (voice.importance == replace.importance && voice.startedAt < replace.startedAt)))
                    replace = voice;
            }

            if (cueVoices.Count == CueVoiceCount) return replace;
            var emitter = new GameObject("World cue voice");
            emitter.transform.SetParent(propCue.transform.parent, false);
            var source = emitter.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
            var filter = emitter.AddComponent<AudioLowPassFilter>();
            var created = new CueVoice { source = source, filter = filter };
            cueVoices.Add(created);
            return created;
        }

        public void From(string cue, Vector3 at, float gainScale = 1f) => FromInternal(cue, at, gainScale, null);

        internal void FromFiltered(string cue, Vector3 at, float gainScale, float lowPassHz) =>
            FromInternal(cue, at, gainScale, Mathf.Clamp(lowPassHz, 180f, 22000f));

        private void FromInternal(string cue, Vector3 at, float gainScale, float? lowPassOverrideHz)
        {
            var sound = cue switch
            {
                "paper" => paper,
                "signaturePen" => signaturePen != null ? signaturePen : signaturePen = Resources.Load<AudioClip>("CTCC/F101Pen"),
                "stamp" => stamp,
                "slippers" => slippers,
                "switch" => switchLayer,
                "switchToB" => switchToB != null ? switchToB : switchLayer,
                "switchToR" => switchToR != null ? switchToR : switchLayer,
                "doorCreak" => doorCreak,
                "doorLatch" => doorLatch,
                "curtainSlide" => curtainSlide,
                "cabinetRoll" => cabinetRoll,
                "keyJingle" => keyJingle,
                "trolleyRoll" => trolleyRoll,
                "phoneBuzz" or "phonePocketBuzz" => phoneBuzz,
                "handsetCradle" => cradleClick != null ? cradleClick : cradleClick = Resources.Load<AudioClip>("CTCC/CH01_Plastic_Cradle"),
                "enamelPedal" => enamelPedal != null ? enamelPedal : enamelPedal = Resources.Load<AudioClip>("CTCC/CH01_Enamel_Pedal"),
                "ceramicContact" => ceramicContact != null ? ceramicContact : ceramicContact = Resources.Load<AudioClip>("CTCC/CH01_Ceramic_Contact"),
                "paStatic" => paStatic,
                "breakerCut" => breakerCut,
                "emergencyHum" => emergencyHum,
                "distantThunder" => PickThunderRoll(),
                "flashlightClick" => flashlightClick != null ? flashlightClick : doorLatch,
                "bakeliteSwitch" => bakeliteSwitch != null ? bakeliteSwitch : doorLatch,
                "switchDeadBuzz" => switchDeadBuzz != null ? switchDeadBuzz : breakerCut,
                "faucetSputter" => faucetSputter != null ? faucetSputter : ceramicContact,
                "lockedRattle" => lockedRattle != null ? lockedRattle : doorLatch,
                "glassKnock" => glassKnock != null ? glassKnock : partitionKnock,
                "fanPullChain" => fanPullChain != null ? fanPullChain : latchClick,
                "motorbikeSwitch" => motorbikeSwitch != null ? motorbikeSwitch : doorLatch,
                "buildingCreak" => PickVariant(buildingCreaks, ref stepVariantCursor, doorCreak),
                "drawerSlide" => drawerSlide != null ? drawerSlide : cabinetRoll,
                "drawerStop" or "doorBump" => drawerStop != null ? drawerStop : drawerStop = Resources.Load<AudioClip>("CTCC/CH01_DrawerStop"),
                "pencilTap" => pencilTap != null ? pencilTap : pencilTap = Resources.Load<AudioClip>("CTCC/CH01_PencilTap"),
                "gauzeFold" => gauzeFold != null ? gauzeFold : gauzeFold = Resources.Load<AudioClip>("CTCC/CH01_GauzeFold"),
                "clipTouch" => clipTouch != null ? clipTouch : clipTouch = Resources.Load<AudioClip>("CTCC/CH01_ClipTouch"),
                "paperFlip" => paperFlip != null ? paperFlip : paper,
                "clockTick" => clockTick != null ? clockTick : doorLatch,
                "distantSteps" => distantSteps != null ? distantSteps : stepCorridor,
                "chairScrape" => chairScrape != null ? chairScrape : cabinetRoll,
                "partitionKnock" => partitionKnock != null ? partitionKnock : doorLatch,
                "signKnock" => signKnock != null ? signKnock : signKnock = Resources.Load<AudioClip>("CTCC/CH01_SignKnock"),
                "keyTurn" => keyTurn != null ? keyTurn : keyTurn = Resources.Load<AudioClip>("CTCC/CH01_KeyTurn"),
                "latchClick" => latchClick != null ? latchClick : latchClick = Resources.Load<AudioClip>("CTCC/CH01_LatchClick"),
                "gateSlam" => gateSlam != null ? gateSlam : gateSlam = Resources.Load<AudioClip>("CTCC/CH01_GateSlam"),
                "bagZip" => bagZip != null ? bagZip : bagZip = Resources.Load<AudioClip>("CTCC/CH01_BagZip"),
                "clipSnap" => clipSnap != null ? clipSnap : clipSnap = Resources.Load<AudioClip>("CTCC/CH01_ClipSnap"),
                "mailboxLatch" => mailboxLatch != null ? mailboxLatch : mailboxLatch = Resources.Load<AudioClip>("CTCC/CH01_MailboxLatch"),
                "mailboxLidCreak" => mailboxLidCreak != null ? mailboxLidCreak : mailboxLidCreak = Resources.Load<AudioClip>("CTCC/CH01_MailboxLidCreak"),
                "mailboxPackagePickup" => mailboxPackagePickup != null ? mailboxPackagePickup : mailboxPackagePickup = Resources.Load<AudioClip>("CTCC/CH01_MailboxPackagePickup"),
                "phoneSmsChime" => phoneSmsChime != null ? phoneSmsChime : phoneSmsChime = Resources.Load<AudioClip>("CTCC/CH01_PhoneSmsChime"),
                "phoneRingNoAnswer" => phoneRingNoAnswer != null ? phoneRingNoAnswer : phoneRingNoAnswer = Resources.Load<AudioClip>("CTCC/CH01_PhoneRingNoAnswer"),
                "clockEegHum" => clockEegHum != null ? clockEegHum : clockEegHum = Resources.Load<AudioClip>("CTCC/CH01_Clock0317_EEGHum"),
                "b08EchoWhisper" => b08EchoWhisper != null ? b08EchoWhisper : b08EchoWhisper = Resources.Load<AudioClip>("CTCC/CH01_B08EchoWhisper"),
                "an01VacuumR2B" => an01VacuumR2B != null ? an01VacuumR2B : an01VacuumR2B = Resources.Load<AudioClip>("CTCC/AN01_AirVacuumR2B"),
                "an01TubeIgnition" => an01TubeIgnition != null ? an01TubeIgnition : an01TubeIgnition = Resources.Load<AudioClip>("CTCC/AN01_TubeIgnitionB"),
                "an01BreakerCascade" => an01BreakerCascade != null ? an01BreakerCascade : an01BreakerCascade = Resources.Load<AudioClip>("CTCC/AN01_BreakerCascadeB2R"),
                "an01EchoDissolve" => an01EchoDissolve != null ? an01EchoDissolve : an01EchoDissolve = Resources.Load<AudioClip>("CTCC/AN01_EchoDissolveT10"),
                "an01DreadRiser" => an01DreadRiser != null ? an01DreadRiser : an01DreadRiser = Resources.Load<AudioClip>("CTCC/AN01_HorrorDreadRiser"),
                "an01PhoneRing" => an01PhoneRing != null ? an01PhoneRing : an01PhoneRing = Resources.Load<AudioClip>("CTCC/AN01_ImpossiblePhoneRing"),
                "an01ClockSnap" => an01ClockSnap != null ? an01ClockSnap : an01ClockSnap = Resources.Load<AudioClip>("CTCC/AN01_ClockReverseSnap"),
                "an01GlassHandprint" => an01GlassHandprint != null ? an01GlassHandprint : an01GlassHandprint = Resources.Load<AudioClip>("CTCC/AN01_GlassFrostHandprint"),
                "an01CorridorSurge" => an01CorridorSurge != null ? an01CorridorSurge : an01CorridorSurge = Resources.Load<AudioClip>("CTCC/AN01_CorridorSurgeReveal"),
                "an01BreakerHorror" => an01BreakerHorror != null ? an01BreakerHorror : an01BreakerHorror = Resources.Load<AudioClip>("CTCC/AN01_BreakerBlackoutHorror"),
                "an01Ch02Overture" => an01Ch02Overture != null ? an01Ch02Overture : an01Ch02Overture = Resources.Load<AudioClip>("CTCC/AN01_Ch02OvertureResonance"),
                "an01PenDrop" => an01PenDrop != null ? an01PenDrop : an01PenDrop = Resources.Load<AudioClip>("CTCC/AN01_PenDropDesk"),
                "an01GateSlamLock" => an01GateSlamLock != null ? an01GateSlamLock : an01GateSlamLock = Resources.Load<AudioClip>("CTCC/AN01_OuterGateSlamLock"),
                "an01PhantomNib" => an01PhantomNib != null ? an01PhantomNib : an01PhantomNib = Resources.Load<AudioClip>("CTCC/AN01_PhantomNibScratch"),
                "b02SilhouetteNotice" => b02SilhouetteNotice != null ? b02SilhouetteNotice : b02SilhouetteNotice = Resources.Load<AudioClip>("CTCC/CH01_B02_SilhouetteNotice"),
                "b02SilhouetteVanish" => b02SilhouetteVanish != null ? b02SilhouetteVanish : b02SilhouetteVanish = Resources.Load<AudioClip>("CTCC/CH01_B02_SilhouetteVanish"),
                "deadAirVacuum" => horrorDeadAirClip != null ? horrorDeadAirClip : horrorDeadAirClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_DeadAirVacuum"),
                "glassReplyKnock" => horrorGlassReplyClip != null ? horrorGlassReplyClip : horrorGlassReplyClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_GlassReplyKnock"),
                "distantDoorLatch" => horrorDistantLatchClip != null ? horrorDistantLatchClip : horrorDistantLatchClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_DistantDoorLatch"),
                "ceilingPipeDrop" => horrorPipeDropClip != null ? horrorPipeDropClip : horrorPipeDropClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_CeilingPipeDrop"),
                "shadowWhisperRoom" => horrorShadowWhisperClip != null ? horrorShadowWhisperClip : horrorShadowWhisperClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_ShadowWhisperRoom"),
                "sorrowResonance" => horrorSorrowClip != null ? horrorSorrowClip : horrorSorrowClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_SorrowResonance"),
                "thresholdCreak" => horrorThresholdCreakClip != null ? horrorThresholdCreakClip : horrorThresholdCreakClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_ThresholdCreak"),
                "switchClickGhost" => horrorSwitchGhostClip != null ? horrorSwitchGhostClip : horrorSwitchGhostClip = Resources.Load<AudioClip>("CTCC/CTCC_Horror_SwitchClickGhost"),
                "nextRoomChair" => nextRoomChairClip != null ? nextRoomChairClip : nextRoomChairClip = Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_NextRoomChair"),
                "nextRoomTap" => nextRoomTapClip != null ? nextRoomTapClip : nextRoomTapClip = Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_NextRoomTap"),
                "distantWheelRoll" => distantWheelRollClip != null ? distantWheelRollClip : distantWheelRollClip = Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_DistantWheelRoll"),
                "ceilingFootstep" => ceilingFootstepClip != null ? ceilingFootstepClip : ceilingFootstepClip = Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_CeilingFootstep"),
                "pipeResonanceB1" => pipeResonanceB1Clip != null ? pipeResonanceB1Clip : pipeResonanceB1Clip = Resources.Load<AudioClip>("CTCC/CTCC_Acoustic_PipeResonanceB1"),
                _ => null
            };
            if (sound == null || propCue == null) return;
            bool directionCue = cue is "keyJingle" or "slippers" or "trolleyRoll" or "distantSteps" or "chairScrape" or "partitionKnock" or "signKnock" or "gateSlam" or "an01GateSlamLock" or "b02SilhouetteVanish"
                or "glassReplyKnock" or "distantDoorLatch" or "ceilingPipeDrop" or "shadowWhisperRoom" or "thresholdCreak" or "switchClickGhost"
                or "nextRoomChair" or "nextRoomTap" or "distantWheelRoll" or "ceilingFootstep" or "pipeResonanceB1";
            bool transition = cue is "switch" or "switchToB" or "switchToR" or "an01VacuumR2B" or "an01TubeIgnition"
                or "an01BreakerCascade" or "an01EchoDissolve" or "an01DreadRiser" or "an01PhoneRing"
                or "an01ClockSnap" or "an01GlassHandprint" or "an01CorridorSurge" or "an01BreakerHorror" or "an01Ch02Overture"
                or "an01PenDrop" or "an01GateSlamLock" or "an01PhantomNib";
            double now = AudioSettings.dspTime;
            var voice = AcquireCue(directionCue ? 2 : transition ? 1 : 0, now);
            if (voice == null) return;
            voice.source.Stop();
            voice.source.transform.position = at;
            voice.source.minDistance = transition ? 3.5f : propCue.minDistance;
            voice.source.maxDistance = cue switch
            {
                "distantThunder" => 36f,
                "gateSlam" or "an01GateSlamLock" => 32f,
                "trolleyRoll" or "keyJingle" or "distantSteps" => 23f,
                "an01VacuumR2B" or "an01TubeIgnition" or "an01BreakerCascade" or "an01EchoDissolve"
                    or "an01DreadRiser" or "an01PhoneRing" or "an01ClockSnap" or "an01GlassHandprint"
                    or "an01CorridorSurge" or "an01BreakerHorror" or "an01Ch02Overture"
                    or "an01PenDrop" or "an01PhantomNib" => 28f,
                "chairScrape" or "partitionKnock" or "signKnock" or "b02SilhouetteNotice" or "b02SilhouetteVanish"
                    or "glassReplyKnock" or "distantDoorLatch" or "ceilingPipeDrop" or "shadowWhisperRoom"
                    or "thresholdCreak" or "switchClickGhost"
                    or "nextRoomChair" or "nextRoomTap" or "distantWheelRoll" or "ceilingFootstep" or "pipeResonanceB1" => 20f,
                "deadAirVacuum" or "sorrowResonance" => 26f,
                "slippers" or "clockTick" => 11f,
                _ => propCue.maxDistance
            };
            voice.source.priority = directionCue ? 110 : transition ? 115 : 135;
            voice.reverbSend = transition || cue is "paperFlip" or "bagZip" or "clipSnap" ? 0f : 0.62f;
            voice.importance = directionCue ? 2 : transition ? 1 : 0;
            voice.checkWalls = !lowPassOverrideHz.HasValue && (directionCue || cue is "distantThunder" or "paStatic" or "clockTick" or "buildingCreak" or "faucetSputter" or "lockedRattle");
            voice.obstruction = voice.checkWalls ? ComputeOcclusion(at) : 0f;
            voice.fixedCutoffHz = lowPassOverrideHz;
            float initialDist = listener != null ? Vector3.Distance(listener.position, at) : 1f;
            voice.filter.cutoffFrequency = lowPassOverrideHz ?? CutoffForOcclusion(voice.obstruction, initialDist);
            voice.source.pitch = cue == "doorBump" ? .78f : cue is "distantThunder" or "buildingCreak" or "glassKnock" or "lockedRattle"
                ? UnityEngine.Random.Range(0.94f, 1.06f) : 1.0f;
            float baseVol = cue switch
            {
                "switch" or "switchToB" or "switchToR" => 0.44f,
                "an01VacuumR2B" => 0.66f,
                "an01TubeIgnition" => 0.72f,
                "an01BreakerCascade" => 0.76f,
                "an01EchoDissolve" => 0.64f,
                "an01DreadRiser" => 0.68f,
                "an01PhoneRing" => 0.86f,
                "an01ClockSnap" => 0.82f,
                "an01GlassHandprint" => 0.84f,
                "an01CorridorSurge" => 0.84f,
                "an01BreakerHorror" => 0.94f,
                "an01Ch02Overture" => 0.56f,
                "an01PenDrop" => 0.80f,
                "an01GateSlamLock" => 0.94f,
                "an01PhantomNib" => 0.50f,
                "b02SilhouetteNotice" => 0.56f,
                "b02SilhouetteVanish" => 0.68f,
                "deadAirVacuum" => 0.56f,
                "glassReplyKnock" => 0.72f,
                "distantDoorLatch" => 0.64f,
                "ceilingPipeDrop" => 0.62f,
                "shadowWhisperRoom" => 0.68f,
                "sorrowResonance" => 0.44f,
                "thresholdCreak" => 0.62f,
                "switchClickGhost" => 0.64f,
                "nextRoomChair" => 0.44f,
                "nextRoomTap" => 0.48f,
                "distantWheelRoll" => 0.46f,
                "ceilingFootstep" => 0.50f,
                "pipeResonanceB1" => 0.52f,
                "cabinetRoll" => 0.66f,
                "doorCreak" => 0.56f,
                "drawerSlide" => 0.56f,
                "paperFlip" => 0.48f,
                "clockTick" => 0.60f,
                "distantSteps" => 0.50f,
                "chairScrape" => 0.54f,
                "partitionKnock" => 0.66f,
                "signKnock" => 0.56f,
                "keyTurn" => 0.64f,
                "latchClick" => 0.52f,
                "gateSlam" => 0.80f,
                "bagZip" => 0.46f,
                "clipSnap" => 0.56f,
                "curtainSlide" => 0.52f,
                "keyJingle" => 0.72f,
                "trolleyRoll" => 0.62f,
                "breakerCut" => 0.74f,
                "distantThunder" => 0.48f,
                "phoneBuzz" or "phonePocketBuzz" => 0.55f,
                _ => 0.58f
            };
            voice.level = baseVol * gainScale;
            voice.startedAt = now;
            // Use the first motor pulse of PhoneBuzz, before its second pulse and the alert tones.
            double duration = cue == "phonePocketBuzz" ? .34 : sound.length;
            voice.endsAt = now + duration + 0.05;
            voice.source.clip = sound;
            UpdateCueMix(voice);
            voice.source.Play();
            if (cue == "phonePocketBuzz") voice.source.SetScheduledEndTime(now + duration);
            OnCuePlayedForCapture?.Invoke(cue, sound.name, at, voice.level);
        }

        internal void ListenToHandset()
        {
            if (handset == null)
            {
                handset = gameObject.AddComponent<AudioSource>();
                handset.playOnAwake = false;
                handset.spatialBlend = 0;
                handset.reverbZoneMix = 0f;
                handset.priority = 98;
                if (propCue != null) handset.outputAudioMixerGroup = propCue.outputAudioMixerGroup;
                handset.clip = Resources.Load<AudioClip>("CTCC/CH01_Handset_Line");
            }
            handset.volume = .62f * sfxScale;
            handset.PlayDelayed(.15f);
        }

        internal void PutHandsetDown() => handset?.Stop();

        private AudioClip PickThunderRoll()
        {
            thunderVariantCursor = (thunderVariantCursor + 1) % 3;
            if (thunderVariantCursor == 1 && thunderRolls[0] != null) return thunderRolls[0];
            if (thunderVariantCursor == 2 && thunderRolls[1] != null) return thunderRolls[1];
            return distantThunder;
        }

        private static AudioClip PickVariant(AudioClip[] pool, ref int cursor, AudioClip fallback)
        {
            if (pool != null && pool.Length > 0)
            {
                cursor = (cursor + 1) % pool.Length;
                if (pool[cursor] != null) return pool[cursor];
                for (int i = 0; i < pool.Length; i++)
                    if (pool[i] != null) return pool[i];
            }
            return fallback;
        }

        public void Step(AudioSource source, bool running, bool crouched, Vector3 worldPos, bool reportLayer)
        {
            AudioClip clip = step;
            bool outsideKA = worldPos.y < 2.8f && worldPos.y > -0.8f && (worldPos.z < -8.2f || worldPos.x < -15.2f || worldPos.x > 18.2f || worldPos.z > 50.2f);
            bool b1OpenPit = worldPos.y < -1.0f && worldPos.x > 34.6f;
            bool wetZone = !reportLayer && (
                outsideKA || b1OpenPit ||
                (worldPos.x > 7.4f && worldPos.x < 11.4f && worldPos.z > 6.3f && worldPos.z < 8.1f) ||
                (worldPos.x > 3.8f && worldPos.x < 5.5f && worldPos.z > 4.6f && worldPos.z < 9.2f)
            );
            bool corridorZone =
                (worldPos.x > 2.3f && worldPos.x < 5.6f && worldPos.z > 0f && worldPos.z < 16f) ||
                (worldPos.x > -1.2f && worldPos.x < 1.5f && worldPos.z > 0f && worldPos.z < 16f) ||
                (worldPos.x > 5.5f && worldPos.x < 14.0f && worldPos.z > 1.8f && worldPos.z < 8.2f) ||
                worldPos.y < -0.8f ||
                (worldPos.y >= 2.8f && (worldPos.x < -3.4f || (worldPos.x > 2.4f && worldPos.x < 5.6f && worldPos.z > 38.0f)));
            bool receptionLobby = worldPos.y < 2.8f && worldPos.y > -0.5f && worldPos.x > -1.2f && worldPos.x < 9.2f && worldPos.z >= -8.1f && worldPos.z <= 0.1f;
            bool onMetalSillOrGrate =
                (Mathf.Abs(worldPos.z + 20.0f) < 0.34f && worldPos.x > 2.4f && worldPos.x < 5.6f) ||
                (Mathf.Abs(worldPos.z + 8.0f) < 0.28f && worldPos.x > 2.4f && worldPos.x < 5.6f) ||
                (Mathf.Abs(worldPos.x - 5.5f) < 0.25f && Mathf.Abs(worldPos.z - 4.75f) < 0.72f) ||
                (outsideKA && (Mathf.Abs(worldPos.x - 1.75f) < 0.36f || Mathf.Abs(worldPos.x - 6.25f) < 0.36f) && worldPos.z > -18.5f && worldPos.z < -9.5f);
            bool onWetLeaves = !reportLayer && outsideKA &&
                ((worldPos.x < 2.35f || worldPos.x > 5.65f) && worldPos.z > -22.5f && worldPos.z < -12.0f);
            bool standingWater = !reportLayer && !MemoryEvacuationLayer &&
                ShallowWaterPatch.Disturb(worldPos, crouched ? .42f : running ? 1f : .72f);
            bool underPortico = worldPos.x > 1.75f && worldPos.x < 6.25f &&
                worldPos.z >= -10.95f && worldPos.z < -8.2f;

            if (standingWater)
            {
                clip = waterSteps[nextWaterStep] ?? stepWet ?? step;
                nextWaterStep = (nextWaterStep + 1) % waterSteps.Length;
            }
            else if (onMetalSillOrGrate) clip = PickVariant(metalGrateSteps, ref stepVariantCursor, stepCorridor ?? step);
            else if (onWetLeaves) clip = PickVariant(leavesWetSteps, ref stepVariantCursor, stepWet ?? step);
            else if (underPortico || (reportLayer && outsideKA)) clip = PickVariant(concreteDrySteps, ref stepVariantCursor, step);
            else if (wetZone) clip = PickVariant(asphaltWetSteps, ref stepVariantCursor, stepWet ?? step);
            else if (receptionLobby) clip = PickVariant(terrazzoSteps, ref stepVariantCursor, step);
            else if (corridorZone) clip = PickVariant(corridorTileSteps, ref stepVariantCursor, stepCorridor ?? step);
            else clip = PickVariant(terrazzoSteps, ref stepVariantCursor, step);
            if (clip == null) return;

            footstepPitch = Mathf.Repeat(footstepPitch + 0.618f, 1f);
            float gaitPitch = crouched ? 0.88f : running ? 1.04f : 0.94f;
            source.pitch = gaitPitch + footstepPitch * 0.14f;
            source.reverbZoneMix = mono ? 0f : (outsideKA ? 0.24f : 0.42f);
            float gain = (crouched ? 0.16f : running ? 0.50f : 0.33f) * sfxScale;
            source.PlayOneShot(clip, gain);

            // Subtle raincoat / clothing fabric gait rustle layered organically onto movement!
            var cloth = PickVariant(clothRustles, ref clothVariantCursor, null);
            if (cloth != null)
                source.PlayOneShot(cloth, (crouched ? 0.05f : running ? 0.18f : 0.09f) * sfxScale);

            OnCuePlayedForCapture?.Invoke("footstep", clip.name, worldPos, gain);
        }
    }
}
