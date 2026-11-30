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
        }

        private const int CueVoiceCount = 8;
        private readonly List<RoomLoop> activeLoops = new();
        private readonly List<CueVoice> cueVoices = new(CueVoiceCount);
        private bool mono;
        private float footstepPitch;
        private float ambienceScale = 0.85f;
        private float sfxScale = 0.90f;
        private float duckGain = 1.0f;
        private float duckTarget = 1.0f;
        private Transform listener;
        private float nextWallCheck;
        private float signatureQuietUntil;
        private float signatureGain = 1f;
        private AudioClip signaturePen;
        private AudioClip cradleClick, enamelPedal, ceramicContact;
        private AudioClip signKnock, keyTurn, latchClick, gateSlam, bagZip, clipSnap;
        private AudioClip mailboxLatch, mailboxLidCreak, mailboxPackagePickup, phoneSmsChime, phoneRingNoAnswer, clockEegHum, b08EchoWhisper;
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
            var cam = Camera.main;
            if (cam != null) listener = cam.transform;
            if (loops != null)
            {
                foreach (var loop in loops)
                    AttachLoop(loop);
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

        private bool IsObstructed(Vector3 target)
        {
            if (listener == null) return false;
            Vector3 offset = target - listener.position;
            float distance = offset.magnitude;
            return distance > 0.6f && Physics.Raycast(listener.position, offset / distance, distance - 0.35f,
                HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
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
                    if (checkOcclusion && loop.mixLevel > 0f && DistanceGain(source, listener) > 0f)
                        loop.currentCutoff = IsObstructed(source.transform.position) ? 1350f : 8500f;
                    loop.filter.cutoffFrequency = Mathf.MoveTowards(loop.filter.cutoffFrequency, loop.currentCutoff, dt * 3600f);
                    loop.obstruction = Mathf.MoveTowards(loop.obstruction, loop.currentCutoff < 2000f ? 1f : 0f, dt * 4f);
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
                float rainFactor = !loop.report && loop.exteriorOccluded ? returnWalkRainScale : 1f;
                source.volume = loop.level * envelope * ambienceScale * duckGain * signatureGain * tensionGain * rainFactor * distance * (1f - 0.36f * loop.obstruction);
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

            double now = AudioSettings.dspTime;
            foreach (var cue in cueVoices)
            {
                if (cue.endsAt <= now) continue;
                if (checkOcclusion && cue.checkWalls)
                    cue.obstruction = IsObstructed(cue.source.transform.position) ? 1f : 0f;
                float cutoff = cue.obstruction > 0f ? 2300f : 22000f;
                cue.filter.cutoffFrequency = Mathf.Lerp(cue.filter.cutoffFrequency, cutoff, 1f - Mathf.Exp(-dt * 16f));
                UpdateCueMix(cue);
            }
        }

        public void Apply(VisitSettings options)
        {
            AudioListener.volume = Mathf.Clamp01(options.volume);
            ambienceScale = Mathf.Clamp01(options.ambienceVolume);
            sfxScale = Mathf.Clamp01(options.sfxVolume);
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
            cue.source.volume = Mathf.Clamp01(cue.level * sfxScale * distance * wallGain);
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

        public void From(string cue, Vector3 at, float gainScale = 1f)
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
                "phoneBuzz" => phoneBuzz,
                "handsetCradle" => cradleClick != null ? cradleClick : cradleClick = Resources.Load<AudioClip>("CTCC/CH01_Plastic_Cradle"),
                "enamelPedal" => enamelPedal != null ? enamelPedal : enamelPedal = Resources.Load<AudioClip>("CTCC/CH01_Enamel_Pedal"),
                "ceramicContact" => ceramicContact != null ? ceramicContact : ceramicContact = Resources.Load<AudioClip>("CTCC/CH01_Ceramic_Contact"),
                "paStatic" => paStatic,
                "breakerCut" => breakerCut,
                "emergencyHum" => emergencyHum,
                "distantThunder" => distantThunder,
                "drawerSlide" => drawerSlide != null ? drawerSlide : cabinetRoll,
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
                _ => null
            };
            if (sound == null || propCue == null) return;
            bool directionCue = cue is "keyJingle" or "slippers" or "trolleyRoll" or "distantSteps" or "chairScrape" or "partitionKnock" or "signKnock" or "gateSlam";
            bool transition = cue is "switch" or "switchToB" or "switchToR";
            double now = AudioSettings.dspTime;
            var voice = AcquireCue(directionCue ? 2 : transition ? 1 : 0, now);
            if (voice == null) return;
            voice.source.Stop();
            voice.source.transform.position = at;
            voice.source.minDistance = propCue.minDistance;
            voice.source.maxDistance = cue switch
            {
                "distantThunder" => 36f,
                "gateSlam" => 26f,
                "trolleyRoll" or "keyJingle" or "distantSteps" => 23f,
                "chairScrape" or "partitionKnock" or "signKnock" => 15f,
                "slippers" or "clockTick" => 11f,
                _ => propCue.maxDistance
            };
            voice.source.priority = directionCue ? 110 : 135;
            voice.reverbSend = transition || cue is "paperFlip" or "bagZip" or "clipSnap" ? 0f : 0.62f;
            voice.importance = directionCue ? 2 : transition ? 1 : 0;
            voice.checkWalls = directionCue || cue is "distantThunder" or "paStatic" or "clockTick";
            voice.obstruction = voice.checkWalls && IsObstructed(at) ? 1f : 0f;
            voice.filter.cutoffFrequency = voice.obstruction > 0f ? 2300f : 22000f;
            float baseVol = cue switch
            {
                "switch" or "switchToB" or "switchToR" => 0.44f,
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
                "phoneBuzz" => 0.55f,
                _ => 0.58f
            };
            voice.level = baseVol * gainScale;
            voice.startedAt = now;
            voice.endsAt = now + sound.length + 0.05;
            voice.source.clip = sound;
            UpdateCueMix(voice);
            voice.source.Play();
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

        public void Step(AudioSource source, bool running, bool crouched, Vector3 worldPos, bool reportLayer)
        {
            AudioClip clip = step;
            // Exterior wet courtyard/roads (z < -8 or outside K-A footprint) + damp window puddle + E05b open pit in R (2012)
            bool outsideKA = worldPos.y < 2.8f && worldPos.y > -0.8f && (worldPos.z < -8.2f || worldPos.x < -15.2f || worldPos.x > 18.2f || worldPos.z > 50.2f);
            bool b1OpenPit = worldPos.y < -1.0f && worldPos.x > 34.6f;
            bool wetZone = !reportLayer && (
                outsideKA || b1OpenPit ||
                (worldPos.x > 7.4f && worldPos.x < 11.4f && worldPos.z > 6.3f && worldPos.z < 8.1f) ||
                (worldPos.x > 3.8f && worldPos.x < 5.5f && worldPos.z > 4.6f && worldPos.z < 9.2f)
            );
            // Hard tiled/concrete reverberant corridors, stairwells (S1/S2/S3), and B1 mechanical/morgue passages
            bool corridorZone =
                (worldPos.x > 2.3f && worldPos.x < 5.6f && worldPos.z > 0f && worldPos.z < 16f) ||
                worldPos.y < -0.8f ||
                (worldPos.y >= 2.8f && (worldPos.x < -3.4f || (worldPos.x > 2.4f && worldPos.x < 5.6f && worldPos.z > 38.0f)));
            if (wetZone && stepWet != null) clip = stepWet;
            else if (corridorZone && stepCorridor != null) clip = stepCorridor;
            if (clip == null) return;

            footstepPitch = Mathf.Repeat(footstepPitch + 0.618f, 1f);
            source.pitch = 0.90f + footstepPitch * 0.20f;
            source.reverbZoneMix = mono ? 0f : 0.35f;
            source.PlayOneShot(clip, (crouched ? 0.16f : running ? 0.50f : 0.32f) * sfxScale);
        }
    }
}
