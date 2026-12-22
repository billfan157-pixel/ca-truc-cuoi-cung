using UnityEngine;

namespace CTCC
{
    public sealed class Ch01PedalBin : MonoBehaviour
    {
        public Transform lid;
        public Transform pedal;
        public float lidAngle;
        public float pedalAngle;
        private float openness;
        private float angularVel;
        private float lidBounceEnergy;
        public bool HeldOpen { get; private set; }
        public bool CanSeeInside => openness > .62f && HeldOpen;
        public bool ReducedMotion { get; set; }

        public void SetOpen(bool open, bool immediate = false)
        {
            HeldOpen = open;
            if (!immediate && !ReducedMotion)
            {
                // Initial upward pedal kick impulse when stepping on the mechanical linkage
                if (open && openness < 0.25f) angularVel = Mathf.Max(angularVel, 2.4f);
                return;
            }
            openness = open ? 1f : 0f;
            angularVel = 0f;
            lidBounceEnergy = 0f;
            ApplyPose();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.04f);
            if (ReducedMotion)
            {
                float target = HeldOpen ? 1f : 0f;
                if (Mathf.Approximately(openness, target)) return;
                openness = target;
                angularVel = 0f;
                ApplyPose();
                return;
            }

            // DEC-WORLD-20 P2-8: Second-order physical mass/gravity kinematics for weighted steel pedal bin lid:
            // crisp pedal-driven inertial lift w/ subtle top-stop settle; gravity-accelerated drop w/ damped rubber-rim bounce!
            if (HeldOpen)
            {
                float error = 1f - openness;
                if (Mathf.Abs(error) < 0.001f && Mathf.Abs(angularVel) < 0.01f) return;
                angularVel += (error * 48f - angularVel * 11.5f) * dt;
                openness += angularVel * dt;
                if (openness > 1.04f)
                {
                    openness = 1.04f;
                    angularVel = -Mathf.Abs(angularVel) * 0.22f;
                }
                ApplyPose();
            }
            else
            {
                if (openness <= 0.0005f && Mathf.Abs(angularVel) < 0.02f)
                {
                    if (openness != 0f) { openness = 0f; angularVel = 0f; ApplyPose(); }
                    return;
                }
                // Gravity accelerates the hinged steel lid downward into the rubber rim collar
                angularVel -= 22.0f * dt;
                angularVel *= Mathf.Exp(-1.6f * dt);
                openness += angularVel * dt;
                if (openness <= 0f)
                {
                    openness = 0f;
                    float impact = Mathf.Abs(angularVel);
                    angularVel = impact > 0.65f ? impact * 0.22f : 0f;
                    lidBounceEnergy = impact;
                }
                ApplyPose();
            }
        }

        private float lidRest;
        public void SetRestPose(bool abandoned)
        {
            lidRest = abandoned ? .13f : 0f;
            ApplyPose();
        }

        private void ApplyPose()
        {
            float clamped = Mathf.Clamp(openness, 0f, 1.04f);
            float eased = clamped <= 1f ? Mathf.SmoothStep(0f, 1f, clamped) : clamped;
            if (lid != null) lid.localRotation = Quaternion.Euler(lidAngle * Mathf.Lerp(lidRest, 1f, eased), 0, 0);
            if (pedal != null) pedal.localRotation = Quaternion.Euler(pedalAngle * Mathf.Clamp01(eased), 0, 0);
        }
    }
}
