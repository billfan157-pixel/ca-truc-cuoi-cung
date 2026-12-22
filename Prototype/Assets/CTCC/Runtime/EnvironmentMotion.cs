using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public sealed class EnvironmentMotion : MonoBehaviour
    {
        public Transform[] blades;
        public Light[] tubes;
        public MeshFilter[] curtains;
        public Light moonlight;
        public EnvironmentalAudio stormAudio;
        public bool reducedMotion;
        public bool reportLayer;
        public bool suppressStormLightning;
        public float fanSpeedScale = 1f;
        private float fanSlowUntil;
        private float tubeBlackoutUntil;
        private float? anchorFanSpeedOverride;
        private float? anchorReceptionTubeScale;
        private float? anchorWaitingTubeScale;
        private float? anchorCorridorNearScale;
        private float? anchorCorridorMidScale;
        private float? anchorCorridorFarScale;
        private float moonlightBaseIntensity = -1f;
        private float nextStormFlashAt = 24f;
        private float stormFlashStart = -99f;
        private float pendingThunderAt = -1f;
        private Vector3 pendingThunderOrigin;
        private float smoothedFanSpeed = 1f;
        private Vector3 lastClothCamPos;
        private bool hasClothCamPos;
        private float clothPlayerSpeed;
        private static readonly int IdStormLightning = Shader.PropertyToID("_CTCCStormLightning");
        private static readonly int IdClothPlayerPos = Shader.PropertyToID("_CtccPlayerClothPos");
        private static readonly int IdClothReduced = Shader.PropertyToID("_CtccClothReduced");

        internal float EffectiveFanSpeed =>
            anchorFanSpeedOverride.HasValue
                ? Mathf.Max(0f, anchorFanSpeedOverride.Value)
                : (reportLayer && Time.unscaledTime < fanSlowUntil ? 0.22f : fanSpeedScale);
        internal bool TubesBlackedOut => Time.unscaledTime < tubeBlackoutUntil;
        internal bool HasAnchorOverrides =>
            anchorFanSpeedOverride.HasValue || anchorReceptionTubeScale.HasValue ||
            anchorWaitingTubeScale.HasValue || anchorCorridorNearScale.HasValue ||
            anchorCorridorMidScale.HasValue || anchorCorridorFarScale.HasValue;

        internal void SlowFans(float seconds) =>
            fanSlowUntil = Mathf.Max(fanSlowUntil, Time.unscaledTime + seconds);

        internal void ClearFanSlowdown() => fanSlowUntil = 0f;

        internal void BlackoutTubes(float seconds) =>
            tubeBlackoutUntil = Mathf.Max(tubeBlackoutUntil, Time.unscaledTime + Mathf.Clamp(seconds, 0.1f, 1.5f));

        internal void ClearTubeBlackout() => tubeBlackoutUntil = 0f;

        internal void SetAnchorFanOverride(float? speedMultiplier) => anchorFanSpeedOverride = speedMultiplier;

        internal void SetAnchorTubeMultipliers(float? receptionScale, float? waitingScale, float? corridorScale)
        {
            SetAnchorCorridorMultipliers(receptionScale, waitingScale, corridorScale, corridorScale, corridorScale);
        }

        internal void SetAnchorCorridorMultipliers(
            float? receptionScale,
            float? waitingScale,
            float? corridorNearScale,
            float? corridorMidScale,
            float? corridorFarScale)
        {
            anchorReceptionTubeScale = receptionScale;
            anchorWaitingTubeScale = waitingScale;
            anchorCorridorNearScale = corridorNearScale;
            anchorCorridorMidScale = corridorMidScale;
            anchorCorridorFarScale = corridorFarScale;
            ApplyTubeIntensitiesNow();
        }

        internal void ClearAnchorOverrides()
        {
            anchorFanSpeedOverride = null;
            anchorReceptionTubeScale = null;
            anchorWaitingTubeScale = null;
            anchorCorridorNearScale = null;
            anchorCorridorMidScale = null;
            anchorCorridorFarScale = null;
            ApplyTubeIntensitiesNow();
        }

        private float ResolveAnchorTubeScale(Light light)
        {
            if (light == null) return 1f;
            Vector3 p = light.transform.position;
            // LOC02 reception counter T8: (1.28, 3.59, -3.21)
            if (p.z < -0.5f && p.x < 3.6f)
                return anchorReceptionTubeScale ?? 1f;
            // LOC02 waiting hall T8: (6.32, 3.59, -4.58)
            if (p.z < -0.5f)
                return anchorWaitingTubeScale ?? 1f;
            // North corridor / Ward 101 / Emergency depth bands (far -> mid -> near for horror wave!)
            if (p.z >= 11.5f)
                return anchorCorridorFarScale ?? 1f;
            if (p.z >= 4.5f)
                return anchorCorridorMidScale ?? 1f;
            return anchorCorridorNearScale ?? 1f;
        }

        private void ApplyTubeIntensitiesNow()
        {
            float t = Time.unscaledTime;
            bool blackout = t < tubeBlackoutUntil;
            for (int i = dynamicTubes.Count - 1; i >= 0; i--)
            {
                var entry = dynamicTubes[i];
                if (entry.light == null) { dynamicTubes.RemoveAt(i); continue; }
                float anchorScale = ResolveAnchorTubeScale(entry.light);
                if (blackout)
                {
                    entry.light.intensity = (reducedMotion ? entry.power * 0.72f : 0f) * anchorScale;
                    continue;
                }
                float pulse = Mathf.PerlinNoise(t * .38f, i * .86f);
                entry.light.intensity = entry.power * (reducedMotion ? 1f : .92f + pulse * .14f) * anchorScale;
            }
        }

        private readonly List<Transform> dynamicBlades = new();
        private readonly List<(Light light, float power)> dynamicTubes = new();
        private readonly List<Curtain> dynamicCloth = new();

        private sealed class Curtain
        {
            public MeshFilter filter;
            public Quaternion restRotation;
            public bool atRest = true;
        }

        private void Awake()
        {
            Register(blades, tubes, curtains);
        }

        public void Register(Transform[] extraBlades, Light[] extraTubes, MeshFilter[] extraCurtains)
        {
            if (extraBlades != null)
            {
                foreach (var b in extraBlades)
                    if (b != null && !dynamicBlades.Contains(b)) dynamicBlades.Add(b);
            }
            if (extraTubes != null)
            {
                foreach (var l in extraTubes)
                {
                    if (l == null) continue;
                    bool exists = false;
                    for (int i = 0; i < dynamicTubes.Count; i++)
                        if (dynamicTubes[i].light == l) { exists = true; break; }
                    if (!exists) dynamicTubes.Add((l, l.intensity));
                }
            }
            if (extraCurtains != null)
            {
                foreach (var mf in extraCurtains)
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    bool exists = false;
                    for (int i = 0; i < dynamicCloth.Count; i++)
                        if (dynamicCloth[i].filter == mf) { exists = true; break; }
                    if (exists) continue;
                    dynamicCloth.Add(new Curtain
                    {
                        filter = mf,
                        restRotation = mf.transform.localRotation,
                        atRest = true
                    });
                }
            }
        }

        public void Unregister(Transform[] extraBlades, Light[] extraTubes, MeshFilter[] extraCurtains)
        {
            if (extraBlades != null)
                foreach (var b in extraBlades) dynamicBlades.Remove(b);
            if (extraTubes != null)
                dynamicTubes.RemoveAll(t => t.light == null || System.Array.IndexOf(extraTubes, t.light) >= 0);
            if (extraCurtains != null)
                dynamicCloth.RemoveAll(c => c.filter == null || System.Array.IndexOf(extraCurtains, c.filter) >= 0);
        }

        internal void SetTubeBaseline(Light light, float intensity)
        {
            // The ambient pulse modulates the branch's baseline rather than overwriting it.
            for (int i = 0; i < dynamicTubes.Count; i++)
            {
                if (dynamicTubes[i].light != light) continue;
                if (dynamicTubes[i].power == intensity) return;
                dynamicTubes[i] = (light, intensity);
                break;
            }
            light.intensity = intensity;
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float targetFanSpeed = reportLayer ? EffectiveFanSpeed : 0f;
            // DEC-WORLD-20 P2-8: Physical inertial ceiling-fan spin-up / spin-down lag + subtle rotor weight
            smoothedFanSpeed = reducedMotion
                ? targetFanSpeed
                : Mathf.MoveTowards(smoothedFanSpeed, targetFanSpeed, dt * (targetFanSpeed > smoothedFanSpeed ? 0.62f : 0.42f));
            for (int i = dynamicBlades.Count - 1; i >= 0; i--)
            {
                var blade = dynamicBlades[i];
                if (blade == null) { dynamicBlades.RemoveAt(i); continue; }
                if (blade.gameObject.activeInHierarchy && !reducedMotion && smoothedFanSpeed > 0.01f)
                    blade.Rotate(Vector3.up, dt * (119 + i * 11) * smoothedFanSpeed, Space.World);
            }

            // Broadcast zero-alloc player shoulder position + speed to GPU soft-cloth shaders (HospitalCurtain & HospitalTulle)
            Shader.SetGlobalFloat(IdClothReduced, reducedMotion ? 1f : 0f);
            var cam = Camera.main;
            if (!reducedMotion && cam != null)
            {
                Vector3 p = cam.transform.position - Vector3.up * 0.45f;
                float instSpeed = hasClothCamPos && dt > 0.0005f ? Vector3.Distance(p, lastClothCamPos) / dt : 0f;
                clothPlayerSpeed = Mathf.Lerp(clothPlayerSpeed, Mathf.Clamp(instSpeed, 0f, 4.5f), 1f - Mathf.Exp(-10f * dt));
                lastClothCamPos = p;
                hasClothCamPos = true;
                Shader.SetGlobalVector(IdClothPlayerPos, new Vector4(p.x, p.y, p.z, clothPlayerSpeed));
            }
            else
            {
                Shader.SetGlobalVector(IdClothPlayerPos, new Vector4(0f, -999f, 0f, 0f));
            }

            ApplyTubeIntensitiesNow();
            UpdateStormLightning(t);

            // Smooth transform-level breeze sway on cloth-simulated curtains (zero CPU vertex re-upload / GPU Resident Drawer stutter!).
            float swayDeg = reportLayer ? 0.42f : 1.05f;
            for (int k = dynamicCloth.Count - 1; k >= 0; k--)
            {
                var c = dynamicCloth[k];
                if (c.filter == null) { dynamicCloth.RemoveAt(k); continue; }
                if (!c.filter.gameObject.activeInHierarchy) continue;
                if (reducedMotion)
                {
                    if (!c.atRest)
                    {
                        c.filter.transform.localRotation = c.restRotation;
                        c.atRest = true;
                    }
                    continue;
                }
                float angle = Mathf.Sin(t * 1.42f + k * 1.37f) * swayDeg
                            + Mathf.Sin(t * 0.63f + k * 2.11f) * (swayDeg * 0.45f);
                c.filter.transform.localRotation = c.restRotation * Quaternion.Euler(angle, 0f, angle * 0.25f);
                c.atRest = false;
            }
        }

        private void UpdateStormLightning(float t)
        {
            if (moonlight != null && moonlightBaseIntensity < 0f)
                moonlightBaseIntensity = moonlight.intensity;

            bool allowStorm = !reportLayer && !reducedMotion && !suppressStormLightning && !HasAnchorOverrides;
            if (!allowStorm)
            {
                Shader.SetGlobalFloat(IdStormLightning, 0f);
                if (moonlight != null && moonlightBaseIntensity >= 0f)
                    moonlight.intensity = moonlightBaseIntensity;
                pendingThunderAt = -1f;
                return;
            }

            if (t >= nextStormFlashAt)
            {
                stormFlashStart = t;
                // Calm atmospheric spacing (28-44s) — slow non-strobe monsoon cloud-sheet swell, never flashing!
                nextStormFlashAt = t + Random.Range(28f, 44f);
                pendingThunderAt = t + Random.Range(1.8f, 3.1f);
                pendingThunderOrigin = new Vector3(Random.Range(-18f, 26f), 14f, Random.Range(-32f, 24f));
            }

            float elapsed = t - stormFlashStart;
            float flash = 0f;
            if (elapsed >= 0f && elapsed < 1.35f)
            {
                // Smooth double-bell non-strobe sheet lightning swell (gentle rise & decay, comfortable for all players!)
                float p1 = Mathf.Exp(-Mathf.Pow((elapsed - 0.26f) / 0.16f, 2f)) * 0.85f;
                float p2 = Mathf.Exp(-Mathf.Pow((elapsed - 0.68f) / 0.24f, 2f)) * 0.52f;
                flash = Mathf.Clamp01(p1 + p2);
            }
            Shader.SetGlobalFloat(IdStormLightning, flash);
            if (moonlight != null && moonlightBaseIntensity >= 0f)
                moonlight.intensity = moonlightBaseIntensity + flash * 0.62f;

            if (pendingThunderAt > 0f && t >= pendingThunderAt)
            {
                pendingThunderAt = -1f;
                stormAudio?.From("distantThunder", pendingThunderOrigin, Random.Range(0.46f, 0.72f));
            }
        }
    }
}
