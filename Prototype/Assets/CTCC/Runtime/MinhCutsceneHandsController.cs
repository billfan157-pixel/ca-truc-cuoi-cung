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
        private Mesh leftSleeve, rightSleeve;

        private Pose lastLeft, lastRight;
        private bool hasPose;
        private readonly Quaternion[] leftGrip = new Quaternion[17], rightGrip = new Quaternion[17];

        private static void GripJoints(MinhHandRig rig, Quaternion[] pose, float release, bool capture)
        {
            for (int i = 0; i < pose.Length; i++)
            {
                Transform joint = i == 0 ? rig.ForearmTwist : i == 1 ? rig.Hand : rig.Chain((i-2)/3)[(i-2)%3];
                if (joint == null) continue;
                if (capture) pose[i] = joint.localRotation;
                else joint.localRotation = Quaternion.Slerp(pose[i], joint.localRotation, release);
            }
        }

        public bool IsMounted => rightRig != null && rightRig.IsValid && leftRig != null && leftRig.IsValid;
        public bool IsVisible => (rightGo != null && rightGo.activeSelf) || (leftGo != null && leftGo.activeSelf);

        public void Initialize(GameObject rightTemplate, GameObject leftTemplate)
        {
            Release();
            if (rightTemplate == null || leftTemplate == null) return;

            rightGo = SpawnHand(rightTemplate, "AN01_MinhRightHand_3D", isLeft: false, out rightRig);
            leftGo = SpawnHand(leftTemplate, "AN01_MinhLeftHand_3D", isLeft: true, out leftRig);
            MinhSigningHandController.ContinueJacketToElbow(leftGo, leftRig, leftGo.transform.forward, ref leftSleeve, .96f);
            MinhSigningHandController.ContinueJacketToElbow(rightGo, rightRig, rightGo.transform.forward, ref rightSleeve, .96f);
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

            float timeR = Mathf.Clamp01(reachBlend01 * 1.16f);
            float timeL = Mathf.Clamp01((reachBlend01 - .14f) / .86f);
            Place(leftRig, -1, timeL, leftGrip, out lastLeft);
            Place(rightRig, 1, timeR, rightGrip, out lastRight);
            hasPose = true;

            void Place(MinhHandRig rig, int side, float phase, Quaternion[] joints, out Pose saved)
            {
                Vector3 outward = ledgerWorldRot * Vector3.forward * side;
                Vector3 up = ledgerWorldRot * Vector3.up;
                Vector3 top = ledgerWorldRot * Vector3.left;
                float reach = HandKinematics.Reach(phase);
                float close = HandKinematics.Reach((phase - .60f) / .4f);
                float open = HandKinematics.Aperture(phase);
                float tuck = HandKinematics.Reach(Mathf.InverseLerp(1.165f, 1.214f, ledgerCenter.y));
                float stress = reducedMotion ? 0 : tremor01 * Mathf.Sin(time * 31.4f + side);
                var edge = ledgerCenter + outward * halfBookWidthZ - top * .174f;
                var root = rig.Root;
                // The ribbon edge sits close to the left mullion. Bring the wrist
                // inside it until the book is on the player's side of the window.
                float inside = side < 0 ? 1f - HandKinematics.Reach((ledgerCenter.x - 1.94f) / .27f) : 0;
                var forward = (top + outward * (.73f * inside - .24f) - up * .27f).normalized;
                root.SetPositionAndRotation(edge, Quaternion.LookRotation(-forward, outward + up * .12f));
                rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.LedgerGrip, close,
                    stress * .24f, side * (reach * 11f - 5f), 0, 7f * open);
                // Grip the side first, slip fingers under once the book leaves the stone.
                var load = edge + top * .042f + outward * Mathf.Lerp(.008f, -.015f, tuck)
                    - up * Mathf.Lerp(.003f, .028f, tuck);
                var approach = (outward * (.025f - inside * .115f) - top * .54f + up * .036f) * (1f - reach) + up * (.040f * open);
                root.position += load + approach - rig.Pad(1) + (up * .013f + outward * .003f) * close;
                rig.Contact(1, load, top - up * .32f, close, 72f);
                var thumbTarget = edge - outward * .016f + up * (.029f - .001f * stress);
                rig.Contact(0, thumbTarget, up - top * .42f, close, 92f);
                for (int f = 2; f < 5; ++f)
                {
                    var goal = load - top * ((f - 1) * .019f) + outward * ((f - 1) * .003f);
                    rig.Contact(f, goal, -up + top * .40f, close, 56);
                }
                // Forearms share the narrow tray opening. Keep both elbows on the
                // player's side, below the crossbar and away from the eyeline.
                var wrist = rig.Hand.position;
                var guide = new Vector3(wrist.x + .30f, 1.222f, -3.26f + side * .238f);
                HandKinematics.GuideSleeve(rig, guide - wrist, 52f);
                saved = new Pose(root.position, root.rotation);
                GripJoints(rig, joints, 0, true);
            }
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
            float tR = HandKinematics.Reach(tRaw / 0.78f);
            float tL = HandKinematics.Reach((tRaw - 0.10f) / 0.84f);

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

            ApplyTransformsNoRecord(
                hasPose ? Vector3.Lerp(lastLeft.position, leftTargetWrist, tL) : leftTargetWrist,
                hasPose ? Quaternion.Slerp(lastLeft.rotation, leftTargetRot, tL) : leftTargetRot,
                hasPose ? Vector3.Lerp(lastRight.position, rightTargetWrist, tR) : rightTargetWrist,
                hasPose ? Quaternion.Slerp(lastRight.rotation, rightTargetRot, tR) : rightTargetRot);

            // Mid-air vertigo release finger splay (peaks at t ~ 0.35 as Minh lets go of the falling ledger!)
            float releaseSplayL = tL < 0.85f ? Mathf.Sin(Mathf.Clamp01(tL / 0.85f) * Mathf.PI) * 6.5f : 0f;
            float releaseSplayR = tR < 0.85f ? Mathf.Sin(Mathf.Clamp01(tR / 0.85f) * Mathf.PI) * 7.2f : 0f;

            float flexL = Mathf.Clamp01(tension01) * 0.78f + (reducedMotion ? 0f : Mathf.Sin(time * 4.2f + 0.5f) * 0.09f * tension01);
            float flexR = Mathf.Clamp01(tension01) * 0.84f + (reducedMotion ? 0f : Mathf.Sin(time * 4.7f) * 0.09f * tension01);
            float twistL = Mathf.Lerp(-6f, 11f, tL);
            float twistR = Mathf.Lerp(6f, -11f, tR);
            float stag = reducedMotion ? 0f : time;

            leftRig.ApplyBlendedPose(MinhHandPose.LedgerGrip, MinhHandPose.CounterBrace, tL, flexL, twistL, stag, releaseSplayL);
            rightRig.ApplyBlendedPose(MinhHandPose.LedgerGrip, MinhHandPose.CounterBrace, tR, flexR, twistR, reducedMotion ? 0 : stag + 0.35f, releaseSplayR);
            if (hasPose)
            {
                GripJoints(leftRig, leftGrip, tL, false);
                GripJoints(rightRig, rightGrip, tR, false);
            }
            Brace(leftRig, leftPalmWorld, tL);
            Brace(rightRig, rightPalmWorld, tR);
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

            Vector3 lw = leftPalmWorld + new Vector3(.056f + .31f * kL, .040f + peelL - .34f * HandKinematics.Reach((kL - .62f) / .38f), -.014f - .055f * kL);
            Vector3 rw = rightPalmWorld + new Vector3(.052f + .31f * kR, .041f + peelR - .34f * HandKinematics.Reach((kR - .62f) / .38f), .016f + .055f * kR);

            Vector3 leftFwd = Vector3.Lerp(new Vector3(-0.82f, -0.54f, 0.19f), new Vector3(-0.45f, -0.88f, 0.14f), kL).normalized;
            Vector3 leftUp = new Vector3(0.48f, 0.85f, -0.18f).normalized;
            Quaternion lr = Quaternion.LookRotation(leftFwd, leftUp) * Quaternion.Euler(0f, 180f, 0f);

            Vector3 rightFwd = Vector3.Lerp(new Vector3(-0.83f, -0.53f, -0.17f), new Vector3(-0.45f, -0.88f, -0.14f), kR).normalized;
            Vector3 rightUp = new Vector3(0.48f, 0.85f, 0.18f).normalized;
            Quaternion rr = Quaternion.LookRotation(rightFwd, rightUp) * Quaternion.Euler(0f, 180f, 0f);

            ApplyTransformsNoRecord(lw, lr, rw, rr);
            leftRig.ApplyBlendedPose(MinhHandPose.CounterBrace, MinhHandPose.RelaxedLower, kL, 0f, Mathf.Lerp(11f, -4f, kL), 0f);
            rightRig.ApplyBlendedPose(MinhHandPose.CounterBrace, MinhHandPose.RelaxedLower, kR, 0f, Mathf.Lerp(-11f, 4f, kR), 0f);
            Brace(leftRig, leftPalmWorld, 1 - kL);
            Brace(rightRig, rightPalmWorld, 1 - kR);
        }

        private static void Brace(MinhHandRig rig, Vector3 palm, float blend)
        {
            float settle = HandKinematics.Reach((blend - .64f) / .36f);
            if (settle <= 0) return;
            rig.Root.position -= Vector3.up * (.005f * settle);
            rig.Plant(palm + Vector3.up * .0018f, Vector3.up, settle);
            var side = rig.IsLeftHand ? Vector3.back : Vector3.forward;
            HandKinematics.Forearm(rig, palm + new Vector3(.39f, .27f, 0), side - Vector3.up, 14f * settle);
        }

        private void ApplyTransformsNoRecord(Vector3 lw, Quaternion lr, Vector3 rw, Quaternion rr)
        {
            if (leftGo != null) leftGo.transform.SetPositionAndRotation(lw, lr);
            if (rightGo != null) rightGo.transform.SetPositionAndRotation(rw, rr);
        }

        public void Release()
        {
            if (leftSleeve) Destroy(leftSleeve);
            if (rightSleeve) Destroy(rightSleeve);
            leftSleeve = rightSleeve = null;
            if (rightGo != null) { Destroy(rightGo); rightGo = null; }
            if (leftGo != null) { Destroy(leftGo); leftGo = null; }
            rightRig = null;
            leftRig = null;
            hasPose = false;
        }

        private void OnDestroy() => Release();
    }
}
