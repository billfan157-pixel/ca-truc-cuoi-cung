using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// DEC-V48-AN01-AAA-01 & DEC-V48-MINH-HANDS-AAA-01 — Biomechanical embodied first-person dual-hand rig
    /// for AN01 Act 1 (CH01-T03) mounting Minh's 20-bone MPFB2 hm08 arms (Right + Left w/ vintage wristwatch):
    ///   - Pha 1–2: Asymmetric dominant-hand-lead reach onto the 2012 DutyLedger, natural lifting weight dip,
    ///              forearm supination twist, subtle thumb margin pressure shifts & multi-harmonic AS-05 tremor.
    ///   - Pha 3–5: Vertigo finger-splay release -> staggered asymmetric palm slap onto the 1987 glazed ceramic
    ///              counter lip (Right 55ms ahead of Left!) -> critically damped 13mm wrist compression recoil
    ///              -> chest-coupled ragged breathing heave & white-knuckle D04 tension.
    ///   - Pha 6:   Staggered organic peel-off withdrawal into RelaxedLower as camera pans to F101 BOARD.
    /// Zero GC allocations per frame; strictly 0 tremor/sway in ReducedMotion; atomic Release() on end/rollback.
    /// </summary>
    public sealed class MinhCutsceneHandsController : MonoBehaviour
    {
        private const float HandWorldScale = 0.90f;

        private GameObject rightGo;
        private GameObject leftGo;
        private MinhHandRig rightRig;
        private MinhHandRig leftRig;

        private Vector3 lastLeftWrist;
        private Quaternion lastLeftRot = Quaternion.identity;
        private Vector3 lastRightWrist;
        private Quaternion lastRightRot = Quaternion.identity;
        private bool hasPose;

        public bool IsMounted => rightRig != null && rightRig.IsValid && leftRig != null && leftRig.IsValid;
        public bool IsVisible => (rightGo != null && rightGo.activeSelf) || (leftGo != null && leftGo.activeSelf);

        public void Initialize(GameObject rightTemplate, GameObject leftTemplate)
        {
            Release();
            if (rightTemplate == null || leftTemplate == null) return;

            rightGo = SpawnHand(rightTemplate, "AN01_MinhRightHand_3D", isLeft: false, out rightRig);
            leftGo = SpawnHand(leftTemplate, "AN01_MinhLeftHand_3D", isLeft: true, out leftRig);
            SetVisible(false);
        }

        private GameObject SpawnHand(GameObject template, string name, bool isLeft, out MinhHandRig rig)
        {
            var go = Instantiate(template, transform, false);
            go.name = name;
            go.transform.localScale = Vector3.one * HandWorldScale;
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            foreach (var rend in go.GetComponentsInChildren<Renderer>(true))
            {
                rend.shadowCastingMode = ShadowCastingMode.On;
                rend.receiveShadows = true;
                if (rend is SkinnedMeshRenderer smr)
                    smr.updateWhenOffscreen = true;
            }
            go.SetActive(true);
            rig = MinhHandRig.Bind(go.transform, isLeftHand: isLeft);
            return go;
        }

        public void SetVisible(bool visible)
        {
            if (rightGo != null && rightGo.activeSelf != visible) rightGo.SetActive(visible);
            if (leftGo != null && leftGo.activeSelf != visible) leftGo.SetActive(visible);
        }

        /// <summary>
        /// Positions both MPFB2 3D hands gripping the left (-Z) and right (+Z) outer edges of the lifted DutyLedger
        /// with realistic dominant-hand reach lead, forearm twist, weight settle, and living thumb micro-shifts.
        /// </summary>
        public void SetLedgerGrip(
            Vector3 ledgerCenter,
            Quaternion ledgerWorldRot,
            float halfBookWidthZ,
            float reachBlend01,
            float tremor01,
            float time,
            bool reducedMotion)
        {
            if (!IsMounted) return;
            SetVisible(true);

            Vector3 bookUp = (ledgerWorldRot * Vector3.up).normalized;
            Vector3 bookTop = (ledgerWorldRot * Vector3.left).normalized;
            Vector3 bookRight = (ledgerWorldRot * Vector3.forward).normalized;
            Vector3 bookLeft = -bookRight;

            // Asymmetric human reach timing: dominant Right hand leads Left hand by ~90ms!
            float rRaw = Mathf.Clamp01(reachBlend01 * 1.16f);
            float lRaw = Mathf.Clamp01((reachBlend01 - 0.14f) / 0.86f);
            float reachR = Mathf.SmoothStep(0f, 1f, rRaw);
            float reachL = Mathf.SmoothStep(0f, 1f, lRaw);

            // Subtle organic lift-settle arc + chest breathing + subtle reading thumb pressure micro-shift
            float breath = reducedMotion ? 0f : Mathf.Sin(time * 2.05f) * 0.0024f;
            float readMicroL = reducedMotion ? 0f : Mathf.Sin(time * 1.18f + 0.6f) * 0.0022f * reachL;
            float readMicroR = reducedMotion ? 0f : Mathf.Cos(time * 1.32f) * 0.0022f * reachR;

            // Multi-harmonic physiological hand tremor during AS-05 firewall (11 Hz + 17.5 Hz, 0 in ReducedMotion!)
            float tremAmp = reducedMotion ? 0f : Mathf.Clamp01(tremor01) * 0.0036f;
            Vector3 leftTrem = new(
                (Mathf.Sin(time * 34.6f) * 0.65f + Mathf.Sin(time * 54.9f) * 0.35f) * tremAmp,
                (Mathf.Cos(time * 29.4f) * 0.65f + Mathf.Cos(time * 47.2f) * 0.35f) * tremAmp + breath,
                Mathf.Sin(time * 24.8f) * tremAmp * 0.6f);
            Vector3 rightTrem = new(
                (Mathf.Cos(time * 32.1f) * 0.65f + Mathf.Cos(time * 52.3f) * 0.35f) * tremAmp,
                (Mathf.Sin(time * 36.2f) * 0.65f + Mathf.Sin(time * 49.8f) * 0.35f) * tremAmp + breath * 0.92f,
                Mathf.Cos(time * 26.5f) * tremAmp * 0.6f);

            // Natural forearm sweep-in arc from lower-outer sides (with slight scoop underneath book edge!)
            float scoopL = Mathf.Sin(reachL * Mathf.PI) * 0.022f;
            float scoopR = Mathf.Sin(reachR * Mathf.PI) * 0.020f;
            float outL = (1f - reachL) * 0.145f;
            float downL = (1f - reachL) * 0.175f;
            float outR = (1f - reachR) * 0.140f;
            float downR = (1f - reachR) * 0.168f;

            // Left hand (with vintage wristwatch clearly readable along the lower-left edge!) cradles left (-Z) cover
            Vector3 leftWrist = ledgerCenter
                + bookLeft * (halfBookWidthZ + 0.056f + outL)
                - bookTop * (0.090f + downL * 0.44f - readMicroL)
                - bookUp * (0.026f + downL * 0.56f + scoopL)
                + leftTrem;
            Vector3 leftFwd = (bookTop * 0.78f + bookRight * 0.48f + bookUp * (0.16f - (1f - reachL) * 0.10f)).normalized;
            Vector3 leftUp = (bookUp * 0.64f + bookLeft * 0.74f - bookTop * 0.14f).normalized;
            Quaternion leftRot = Quaternion.LookRotation(leftFwd, leftUp) * Quaternion.Euler(0f, 180f, 0f);

            // Right hand cradles right (+Z) outer cover edge
            Vector3 rightWrist = ledgerCenter
                + bookRight * (halfBookWidthZ + 0.056f + outR)
                - bookTop * (0.090f + downR * 0.44f - readMicroR)
                - bookUp * (0.026f + downR * 0.56f + scoopR)
                + rightTrem;
            Vector3 rightFwd = (bookTop * 0.78f + bookLeft * 0.48f + bookUp * (0.16f - (1f - reachR) * 0.10f)).normalized;
            Vector3 rightUp = (bookUp * 0.64f + bookRight * 0.74f - bookTop * 0.14f).normalized;
            Quaternion rightRot = Quaternion.LookRotation(rightFwd, rightUp) * Quaternion.Euler(0f, 180f, 0f);

            ApplyTransforms(leftWrist, leftRot, rightWrist, rightRot);

            // Smooth finger pre-shape blend: RelaxedLower -> LedgerGrip as hands close around the rigid cover!
            float pulseL = Mathf.Clamp01(tremor01) * 0.48f + (reducedMotion ? 0f : Mathf.Sin(time * 2.9f + 0.8f) * 0.10f);
            float pulseR = Mathf.Clamp01(tremor01) * 0.52f + (reducedMotion ? 0f : Mathf.Sin(time * 3.3f) * 0.10f);
            float twistL = Mathf.Lerp(14f, -8f, reachL) - tremor01 * 5f;
            float twistR = Mathf.Lerp(-14f, 8f, reachR) + tremor01 * 5f;
            float stag = reducedMotion ? 0f : time;

            leftRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.LedgerGrip, reachL, pulseL, twistL, stag);
            rightRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.LedgerGrip, reachR, pulseR, twistR, stag + 0.45f);
        }

        /// <summary>
        /// Plants both MPFB2 palms tightly onto the glazed ceramic counter lip with staggered impact timing
        /// (Right 55ms ahead of Left), critically damped 13mm palm-heel compression recoil, chest-coupled ragged
        /// breathing heave, and white-knuckle finger splay/clench during AS-05 shock & CH01-D04!
        /// </summary>
        public void SetCounterBrace(
            Vector3 leftPalmWorld,
            Vector3 rightPalmWorld,
            float transitionFromPrevious01,
            float tension01,
            float tremor01,
            float time,
            bool reducedMotion)
        {
            if (!IsMounted) return;
            SetVisible(true);

            float tRaw = Mathf.Clamp01(transitionFromPrevious01);
            // Asymmetric lunge & palm slap: Right hand hits ceramic ~55ms BEFORE Left hand!
            float tR = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tRaw / 0.78f));
            float tL = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tRaw - 0.10f) / 0.84f));

            // Critically damped palm-heel compression & rebound right at counter contact!
            float RecoilOffset(float u)
            {
                if (u < 0.72f || u >= 0.999f) return 0f;
                float s = (u - 0.72f) / 0.28f;
                // -13mm sharp compression dip decaying smoothly to 0
                return -0.013f * Mathf.Exp(-5.2f * s) * Mathf.Sin(s * Mathf.PI * 1.45f);
            }

            // Parabolic lift arc mid-flight before slapping down onto ceramic lip
            float arcL = tL < 0.99f ? Mathf.Sin(tL * Mathf.PI) * 0.042f : 0f;
            float arcR = tR < 0.99f ? Mathf.Sin(tR * Mathf.PI) * 0.046f : 0f;
            float compL = reducedMotion ? 0f : RecoilOffset(tRaw);
            float compR = reducedMotion ? 0f : RecoilOffset(Mathf.Clamp01(tRaw + 0.09f));

            float tremAmp = reducedMotion ? 0f : Mathf.Clamp01(tremor01) * 0.0030f;
            // Ragged chest-coupled breathing heave (asymmetric subtle phase shift between arms!)
            float breathFreq = Mathf.Lerp(2.3f, 3.6f, tension01);
            float heaveL = reducedMotion ? 0f : Mathf.Sin(time * breathFreq) * 0.0022f * (0.35f + tension01 * 0.65f);
            float heaveR = reducedMotion ? 0f : Mathf.Sin(time * breathFreq - 0.22f) * 0.0020f * (0.35f + tension01 * 0.65f);

            // Forearm descends naturally at ~-33 deg from Minh's shoulders onto the glazed counter lip while
            // CounterBrace dorsiflexes the wrist -34 deg upward so BOTH palms & all 10 splayed fingers rest solidly ON TOP!
            Vector3 leftTargetWrist = leftPalmWorld + new Vector3(
                0.056f + (Mathf.Sin(time * 33.1f) * 0.65f + Mathf.Sin(time * 51.2f) * 0.35f) * tremAmp,
                0.040f + arcL + compL + heaveL,
                -0.014f + Mathf.Cos(time * 27.5f) * tremAmp);
            Vector3 leftFwd = new Vector3(-0.82f, -0.54f - compL * 3.5f, 0.19f).normalized;
            Vector3 leftUp = new Vector3(0.48f, 0.85f, -0.18f).normalized;
            Quaternion leftTargetRot = Quaternion.LookRotation(leftFwd, leftUp) * Quaternion.Euler(0f, 180f, 0f);

            Vector3 rightTargetWrist = rightPalmWorld + new Vector3(
                0.052f + (Mathf.Cos(time * 31.7f) * 0.65f + Mathf.Cos(time * 49.6f) * 0.35f) * tremAmp,
                0.041f + arcR + compR + heaveR,
                0.016f + Mathf.Sin(time * 29.3f) * tremAmp);
            Vector3 rightFwd = new Vector3(-0.83f, -0.53f - compR * 3.5f, -0.17f).normalized;
            Vector3 rightUp = new Vector3(0.48f, 0.85f, 0.18f).normalized;
            Quaternion rightTargetRot = Quaternion.LookRotation(rightFwd, rightUp) * Quaternion.Euler(0f, 180f, 0f);

            Vector3 lw = hasPose && tL < 0.999f ? Vector3.Lerp(lastLeftWrist, leftTargetWrist, tL) : leftTargetWrist;
            Quaternion lr = hasPose && tL < 0.999f ? Quaternion.Slerp(lastLeftRot, leftTargetRot, tL) : leftTargetRot;
            Vector3 rw = hasPose && tR < 0.999f ? Vector3.Lerp(lastRightWrist, rightTargetWrist, tR) : rightTargetWrist;
            Quaternion rr = hasPose && tR < 0.999f ? Quaternion.Slerp(lastRightRot, rightTargetRot, tR) : rightTargetRot;

            if (tRaw >= 0.999f)
                ApplyTransforms(lw, lr, rw, rr);
            else
                ApplyTransformsNoRecord(lw, lr, rw, rr);

            // Mid-air vertigo release finger splay (peaks at t ~ 0.35 as Minh lets go of the falling ledger!)
            float releaseSplayL = tL < 0.85f ? Mathf.Sin(Mathf.Clamp01(tL / 0.85f) * Mathf.PI) * 6.5f : 0f;
            float releaseSplayR = tR < 0.85f ? Mathf.Sin(Mathf.Clamp01(tR / 0.85f) * Mathf.PI) * 7.2f : 0f;

            float flexL = Mathf.Clamp01(tension01) * 0.78f + (reducedMotion ? 0f : Mathf.Sin(time * 4.2f + 0.5f) * 0.09f * tension01);
            float flexR = Mathf.Clamp01(tension01) * 0.84f + (reducedMotion ? 0f : Mathf.Sin(time * 4.7f) * 0.09f * tension01);
            float twistL = Mathf.Lerp(-6f, 11f, tL);
            float twistR = Mathf.Lerp(6f, -11f, tR);
            float stag = reducedMotion ? 0f : time;

            leftRig.ApplyBlendedPose(MinhHandPose.LedgerGrip, MinhHandPose.CounterBrace, tL, flexL, twistL, stag, releaseSplayL);
            rightRig.ApplyBlendedPose(MinhHandPose.LedgerGrip, MinhHandPose.CounterBrace, tR, flexR, twistR, stag + 0.35f, releaseSplayR);
        }

        /// <summary>
        /// Smoothly peels both hands off the counter lip (Right 80ms ahead of Left) into RelaxedLower
        /// as the camera pans down to F101 BOARD during Pha 6.
        /// </summary>
        public void SetLoweredFromBrace(Vector3 leftPalmWorld, Vector3 rightPalmWorld, float lower01)
        {
            if (!IsMounted) return;
            float raw = Mathf.Clamp01(lower01);
            if (raw >= 0.995f)
            {
                SetVisible(false);
                return;
            }
            SetVisible(true);

            float kR = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(raw * 1.15f));
            float kL = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((raw - 0.12f) / 0.88f));

            // Natural palm-heel lift slightly (+14mm) before pulling back-down off frame
            float peelL = Mathf.Sin(kL * Mathf.PI) * 0.014f;
            float peelR = Mathf.Sin(kR * Mathf.PI) * 0.016f;

            Vector3 lw = leftPalmWorld + new Vector3(0.056f + 0.16f * kL, 0.040f + peelL - 0.34f * kL, -0.014f - 0.055f * kL);
            Vector3 rw = rightPalmWorld + new Vector3(0.052f + 0.16f * kR, 0.041f + peelR - 0.34f * kR, 0.016f + 0.055f * kR);

            Vector3 leftFwd = Vector3.Lerp(new Vector3(-0.82f, -0.54f, 0.19f), new Vector3(-0.45f, -0.88f, 0.14f), kL).normalized;
            Vector3 leftUp = new Vector3(0.48f, 0.85f, -0.18f).normalized;
            Quaternion lr = Quaternion.LookRotation(leftFwd, leftUp) * Quaternion.Euler(0f, 180f, 0f);

            Vector3 rightFwd = Vector3.Lerp(new Vector3(-0.83f, -0.53f, -0.17f), new Vector3(-0.45f, -0.88f, -0.14f), kR).normalized;
            Vector3 rightUp = new Vector3(0.48f, 0.85f, 0.18f).normalized;
            Quaternion rr = Quaternion.LookRotation(rightFwd, rightUp) * Quaternion.Euler(0f, 180f, 0f);

            ApplyTransforms(lw, lr, rw, rr);
            leftRig.ApplyBlendedPose(MinhHandPose.CounterBrace, MinhHandPose.RelaxedLower, kL, 0f, Mathf.Lerp(11f, -4f, kL), 0f);
            rightRig.ApplyBlendedPose(MinhHandPose.CounterBrace, MinhHandPose.RelaxedLower, kR, 0f, Mathf.Lerp(-11f, 4f, kR), 0f);
        }

        private void ApplyTransforms(Vector3 lw, Quaternion lr, Vector3 rw, Quaternion rr)
        {
            ApplyTransformsNoRecord(lw, lr, rw, rr);
            lastLeftWrist = lw;
            lastLeftRot = lr;
            lastRightWrist = rw;
            lastRightRot = rr;
            hasPose = true;
        }

        private void ApplyTransformsNoRecord(Vector3 lw, Quaternion lr, Vector3 rw, Quaternion rr)
        {
            if (leftGo != null) leftGo.transform.SetPositionAndRotation(lw, lr);
            if (rightGo != null) rightGo.transform.SetPositionAndRotation(rw, rr);
        }

        public void Release()
        {
            if (rightGo != null) { Destroy(rightGo); rightGo = null; }
            if (leftGo != null) { Destroy(leftGo); leftGo = null; }
            rightRig = null;
            leftRig = null;
            hasPose = false;
        }

        private void OnDestroy() => Release();
    }
}
