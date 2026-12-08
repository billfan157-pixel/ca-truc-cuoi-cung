using System;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-2B): Smooth guided smoke-corridor motion,
    /// soft warm emergency beacons, and smooth wheelchair/silhouette transitions for CH05 Layer M.
    /// Strictly respects ReducedMotion (CH05-Q04): disables smoke drift &amp; beacon pulsing and
    /// snaps wheelchair cleanly when reducedMotion == true.
    /// </summary>
    public sealed class Ch05EvacuationStageMotion : MonoBehaviour
    {
        public Transform[] smokeRibbons = Array.Empty<Transform>();
        public Light[] guideBeacons = Array.Empty<Light>();
        public Transform evacWheelchair;
        public CharacterActor colleagueActor;

        private Vector3[] smokeBasePos = Array.Empty<Vector3>();
        private float[] beaconBaseIntensity = Array.Empty<float>();
        private bool initialized;
        private bool reducedMotion;
        private bool hasTargetPose;
        private Vector3 targetChairPos;
        private Vector3 targetColleaguePos;
        private int lastPairIndex = -1;

        public bool ReducedMotion => reducedMotion;
        public int ActivePair => lastPairIndex;

        private void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            smokeBasePos = new Vector3[smokeRibbons != null ? smokeRibbons.Length : 0];
            for (int i = 0; i < smokeBasePos.Length; i++)
                if (smokeRibbons[i] != null) smokeBasePos[i] = smokeRibbons[i].localPosition;

            beaconBaseIntensity = new float[guideBeacons != null ? guideBeacons.Length : 0];
            for (int i = 0; i < beaconBaseIntensity.Length; i++)
                if (guideBeacons[i] != null) beaconBaseIntensity[i] = guideBeacons[i].intensity;
        }

        public void SetStageTargets(int pairIndex, Vector3 chairWorldPos, Vector3 colleagueWorldPos, bool reduceMotion, bool snapNow)
        {
            EnsureInit();
            reducedMotion = reduceMotion;
            bool firstOrJump = snapNow || reduceMotion || !hasTargetPose || lastPairIndex < 0 || Math.Abs(pairIndex - lastPairIndex) > 1;
            lastPairIndex = pairIndex;
            hasTargetPose = true;
            targetChairPos = chairWorldPos;
            targetColleaguePos = colleagueWorldPos;

            if (firstOrJump)
            {
                if (evacWheelchair != null) evacWheelchair.position = targetChairPos;
                if (colleagueActor != null) colleagueActor.transform.position = targetColleaguePos;
            }
            if (reduceMotion)
            {
                for (int i = 0; i < beaconBaseIntensity.Length; i++)
                    if (guideBeacons[i] != null) guideBeacons[i].intensity = beaconBaseIntensity[i];
            }
        }

        private void Update()
        {
            EnsureInit();
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float t = Time.time;

            if (hasTargetPose && !reducedMotion)
            {
                if (evacWheelchair != null)
                {
                    Vector3 cur = evacWheelchair.position;
                    Vector3 next = Vector3.MoveTowards(cur, targetChairPos, dt * 3.8f);
                    Vector3 d = targetChairPos - cur;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.04f)
                        evacWheelchair.rotation = Quaternion.Slerp(evacWheelchair.rotation, Quaternion.LookRotation(d.normalized), dt * 6f);
                    evacWheelchair.position = next;
                }
                if (colleagueActor != null && colleagueActor.gameObject.activeInHierarchy)
                {
                    Vector3 cur = colleagueActor.transform.position;
                    Vector3 next = Vector3.MoveTowards(cur, targetColleaguePos, dt * 4.2f);
                    colleagueActor.transform.position = next;
                }
            }

            if (reducedMotion) return;

            for (int i = 0; i < smokeBasePos.Length; i++)
            {
                var rib = smokeRibbons[i];
                if (rib == null || !rib.gameObject.activeInHierarchy) continue;
                float phase = t * (0.42f + (i % 3) * 0.14f) + i * 1.15f;
                float driftX = Mathf.Sin(phase) * 0.24f;
                float driftY = Mathf.Cos(phase * 0.72f) * 0.07f;
                float driftZ = Mathf.Sin(phase * 0.58f + 0.8f) * 0.32f;
                rib.localPosition = smokeBasePos[i] + new Vector3(driftX, driftY, driftZ);
            }

            // Gentle, non-strobe warm breathing emergency guide lights (0.85..1.15x, strictly <= 0.75 Hz)
            for (int i = 0; i < beaconBaseIntensity.Length; i++)
            {
                var l = guideBeacons[i];
                if (l == null || !l.gameObject.activeInHierarchy) continue;
                float wave = 0.88f + 0.16f * Mathf.Sin(t * 2.1f + i * 1.4f);
                l.intensity = beaconBaseIntensity[i] * wave;
            }
        }
    }
}
