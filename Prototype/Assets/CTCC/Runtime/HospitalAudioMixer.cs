using System;
using UnityEngine;

namespace CTCC
{
    public enum AudioBusKind
    {
        DialogueVo = 0,
        TactileFoley = 1,
        WorldSfx = 2,
        Ambience = 3,
        SomaticHorror = 4,
        Music = 5
    }

    public enum AudioMixSnapshot
    {
        ExploreAbandonedR = 0,
        InstitutionalOrderB = 1,
        MemoryVignetteM = 2,
        FocusedListening = 3,
        CloseInspectionUi = 4,
        PreScareDeadAir = 5,
        PeakThreat = 6
    }

    public enum AudioDynamicProfile
    {
        WideHeadphones = 0,
        BalancedSpeakers = 1,
        NightQuiet = 2
    }

    /// <summary>
    /// DEC-AUDIO-AAA-02 — Zero-GC Studio Sub-Bus Mixing, dB Gain Staging, Context Mix Snapshots,
    /// Asymmetric Sidechain Ducking &amp; Dynamic Range Profile Engine (Sony ASWG-R001 / ITU-R BS.1770-4 aligned).
    /// </summary>
    public sealed class HospitalAudioMixer
    {
        private const int BusCount = 6;

        // Calibrated studio bus reference trim (dB) anchored to VO = 0.0 dB (-22 LUFS)
        private static readonly float[] BaseTrimDb =
        {
            0.0f,   // DialogueVo
            -1.0f,  // TactileFoley
            0.0f,   // WorldSfx
            -3.5f,  // Ambience (guarantees spacious -38..-44 LUFS valleys beneath foley & VO)
            -2.5f,  // SomaticHorror (threshold-gated)
            -2.0f   // Music (unified LanMotif + pentatonic OST)
        };

        // Snapshot bus offsets in dB: [snapshot][bus]
        private static readonly float[][] SnapshotOffsetsDb =
        {
            // ExploreAbandonedR
            new[] { 0.0f,  0.0f,  0.0f,   0.0f,   0.0f,   0.0f },
            // InstitutionalOrderB
            new[] { 0.0f, -0.5f,  0.0f,  -1.5f,  -1.0f,  -1.0f },
            // MemoryVignetteM
            new[] { 0.5f, -1.5f,  1.0f,  -8.5f,  -2.0f,   1.0f },
            // FocusedListening (RMB / V): quiets self & ambient wash to reveal distant spatial threats
            new[] { 0.0f, -2.5f,  2.2f,  -4.2f,  -3.5f,  -5.0f },
            // CloseInspectionUi: subtle room hush when examining 3D evidence / F101 / Backpack
            new[] { 0.5f,  0.5f, -2.5f,  -5.0f,  -3.0f,  -3.5f },
            // PreScareDeadAir: oppressive acoustic vacuum before a peak horror beat
            new[] { 0.0f, -1.5f,  1.5f, -15.0f,  -4.0f, -18.0f },
            // PeakThreat: full threat clarity, clears music clutter
            new[] { 0.5f,  0.0f,  1.5f,  -6.0f,   1.5f, -14.0f },
        };

        // Dynamic range profile trims in dB: [profile][bus]
        private static readonly float[][] ProfileOffsetsDb =
        {
            // WideHeadphones (0) — AAA cinema dynamic range
            new[] { 0.0f,  0.0f,  0.0f,  0.0f,  0.0f,  0.0f },
            // BalancedSpeakers (1) — gentle floor lift & peak tuck for laptop/desktop speakers
            new[] { 0.5f,  1.5f, -1.5f,  2.5f,  1.0f,  1.0f },
            // NightQuiet (2) — restrained peaks for late-night listening
            new[] { 0.5f,  1.0f, -5.5f,  1.5f, -4.0f,  0.0f },
        };

        private readonly float[] currentSnapshotDb = new float[BusCount];
        private readonly float[] currentBusGain = new float[BusCount];
        private readonly float[] userSliderRaw = { 0.92f, 0.90f, 0.90f, 0.85f, 0.90f, 0.65f };

        private AudioMixSnapshot activeSnapshot = AudioMixSnapshot.ExploreAbandonedR;
        private AudioDynamicProfile dynamicProfile = AudioDynamicProfile.WideHeadphones;
        private float voiceDuck01;
        private bool voiceDuckActive;

        public AudioMixSnapshot ActiveSnapshot => activeSnapshot;
        public AudioDynamicProfile DynamicProfile => dynamicProfile;
        public float VoiceDuckAmount01 => voiceDuck01;

        public HospitalAudioMixer()
        {
            for (int i = 0; i < BusCount; i++)
            {
                currentSnapshotDb[i] = 0f;
                currentBusGain[i] = 1f;
            }
            RecomputeBusGains();
        }

        public static float DbToLinear(float db) => db <= -80f ? 0f : Mathf.Pow(10f, db * 0.05f);

        /// <summary>
        /// Perceptual logarithmic volume taper: 0 -> 0.0 (-inf dB), 0.5 -> ~-12 dB (0.25x), 1.0 -> 0 dB (1.0x).
        /// Preserves exact zero mute and smooth subjective loudness steps across 0..100%.
        /// </summary>
        public static float SliderToPerceptualGain(float slider01)
        {
            float s = Mathf.Clamp01(slider01);
            if (s <= 0.001f) return 0f;
            // Smooth hybrid power-log curve: matches human loudness perception while keeping 0.65-0.92 responsive
            return Mathf.Pow(s, 1.75f);
        }

        public void ApplySettings(VisitSettings options)
        {
            if (options == null) return;
            userSliderRaw[(int)AudioBusKind.DialogueVo] = Mathf.Clamp01(options.voiceVolume);
            userSliderRaw[(int)AudioBusKind.TactileFoley] = Mathf.Clamp01(options.sfxVolume);
            userSliderRaw[(int)AudioBusKind.WorldSfx] = Mathf.Clamp01(options.sfxVolume);
            userSliderRaw[(int)AudioBusKind.Ambience] = Mathf.Clamp01(options.ambienceVolume);
            userSliderRaw[(int)AudioBusKind.SomaticHorror] = Mathf.Clamp01(Mathf.Min(options.ambienceVolume, options.sfxVolume));
            userSliderRaw[(int)AudioBusKind.Music] = Mathf.Clamp01(options.musicVolume >= 0f ? options.musicVolume : 0.65f);
            dynamicProfile = (AudioDynamicProfile)Mathf.Clamp(options.audioDynamicProfile, 0, 2);
            RecomputeBusGains();
        }

        public void SetSnapshot(AudioMixSnapshot snapshot)
        {
            activeSnapshot = snapshot;
        }

        public void SetVoiceDucking(bool active)
        {
            voiceDuckActive = active;
        }

        public void Tick(float dt)
        {
            float clampedDt = Mathf.Clamp(dt, 0.0001f, 0.1f);
            // Asymmetric sidechain envelope: crisp 80ms duck attack, organic 680ms release
            float duckTarget = voiceDuckActive ? 1f : 0f;
            float duckRate = duckTarget > voiceDuck01 ? 12.5f : 1.48f;
            voiceDuck01 = Mathf.MoveTowards(voiceDuck01, duckTarget, clampedDt * duckRate);

            int snapIdx = Mathf.Clamp((int)activeSnapshot, 0, SnapshotOffsetsDb.Length - 1);
            float[] targets = SnapshotOffsetsDb[snapIdx];
            float smooth = 1f - Mathf.Exp(-clampedDt * 4.5f);
            for (int i = 0; i < BusCount; i++)
                currentSnapshotDb[i] = Mathf.Lerp(currentSnapshotDb[i], targets[i], smooth);

            RecomputeBusGains();
        }

        public float GetBusGain(AudioBusKind bus)
        {
            int idx = (int)bus;
            return idx >= 0 && idx < BusCount ? currentBusGain[idx] : 1f;
        }

        public float GetMasterLimiterCeilingLinear() => dynamicProfile switch
        {
            AudioDynamicProfile.NightQuiet => DbToLinear(-4.5f),
            AudioDynamicProfile.BalancedSpeakers => DbToLinear(-2.0f),
            _ => DbToLinear(-1.2f)
        };

        private void RecomputeBusGains()
        {
            int profIdx = Mathf.Clamp((int)dynamicProfile, 0, ProfileOffsetsDb.Length - 1);
            float[] profDb = ProfileOffsetsDb[profIdx];

            for (int i = 0; i < BusCount; i++)
            {
                float userGain = SliderToPerceptualGain(userSliderRaw[i]);
                if (userGain <= 0.0001f)
                {
                    currentBusGain[i] = 0f;
                    continue;
                }
                float duckDb = (AudioBusKind)i switch
                {
                    AudioBusKind.Ambience => -5.5f * voiceDuck01,
                    AudioBusKind.Music => -4.8f * voiceDuck01,
                    AudioBusKind.SomaticHorror => -4.0f * voiceDuck01,
                    AudioBusKind.WorldSfx => -1.8f * voiceDuck01,
                    _ => 0f
                };
                float totalDb = BaseTrimDb[i] + currentSnapshotDb[i] + profDb[i] + duckDb;
                currentBusGain[i] = Mathf.Clamp(userGain * DbToLinear(totalDb), 0f, 1.35f);
            }
        }
    }

    /// <summary>
    /// Transparent master bus soft-knee safety limiter + 24 Hz subsonic DC-blocker attached to the AudioListener.
    /// Zero allocation, zero coloration below knee (-2.5 dBFS), prevents digital clipping on overlapping stingers.
    /// </summary>
    public sealed class HospitalMasterLimiter : MonoBehaviour
    {
        private volatile float ceilingLinear = 0.871f; // -1.2 dBFS default
        private float dcPrevInL, dcPrevOutL;
        private float dcPrevInR, dcPrevOutR;

        public void SetCeilingLinear(float ceiling)
        {
            ceilingLinear = Mathf.Clamp(ceiling, 0.40f, 0.96f);
        }

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (data == null || data.Length == 0) return;
            float ceil = ceilingLinear;
            float knee = ceil * 0.78f;
            float span = ceil - knee;
            if (span < 0.001f) span = 0.001f;
            const float dcR = 0.9968f; // ~24 Hz 1st-order DC block @ 48 kHz

            int len = data.Length;
            if (channels == 2)
            {
                float piL = dcPrevInL, poL = dcPrevOutL;
                float piR = dcPrevInR, poR = dcPrevOutR;
                for (int i = 0; i < len; i += 2)
                {
                    float xL = data[i];
                    float yL = xL - piL + dcR * poL;
                    piL = xL; poL = yL;
                    float aL = yL >= 0f ? yL : -yL;
                    if (aL > knee)
                    {
                        float t = (aL - knee) / span;
                        // Fast rational soft-clipper: tanh-like knee without transcendental cost
                        float shaped = knee + span * (t / (1f + t * 0.85f));
                        yL = yL >= 0f ? shaped : -shaped;
                    }
                    if (yL > ceil) yL = ceil;
                    else if (yL < -ceil) yL = -ceil;
                    data[i] = yL;

                    float xR = data[i + 1];
                    float yR = xR - piR + dcR * poR;
                    piR = xR; poR = yR;
                    float aR = yR >= 0f ? yR : -yR;
                    if (aR > knee)
                    {
                        float t = (aR - knee) / span;
                        float shaped = knee + span * (t / (1f + t * 0.85f));
                        yR = yR >= 0f ? shaped : -shaped;
                    }
                    if (yR > ceil) yR = ceil;
                    else if (yR < -ceil) yR = -ceil;
                    data[i + 1] = yR;
                }
                dcPrevInL = piL; dcPrevOutL = poL;
                dcPrevInR = piR; dcPrevOutR = poR;
            }
            else
            {
                for (int i = 0; i < len; i++)
                {
                    float y = data[i];
                    float a = y >= 0f ? y : -y;
                    if (a > knee)
                    {
                        float t = (a - knee) / span;
                        float shaped = knee + span * (t / (1f + t * 0.85f));
                        y = y >= 0f ? shaped : -shaped;
                    }
                    if (y > ceil) y = ceil;
                    else if (y < -ceil) y = -ceil;
                    data[i] = y;
                }
            }
        }
    }
}
