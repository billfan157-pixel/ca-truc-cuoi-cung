using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum MinhHandPose
    {
        TripodPen,
        RubberStamp,
        KeyPinch,
        PaperHold,
        LedgerGrip,
        CounterBrace,
        RelaxedLower,
        // DEC-V49-DIEGETIC-INTERACT-01: bar-phone held in the right palm, fingers wrapped round the left edge, thumb free over the keypad.
        PhoneHold
    }

    /// <summary>
    /// DEC-V48-MINH-HANDS-AAA-01 — Cached 20-bone anatomical rig handle for Minh's MPFB2 hm08 first-person
    /// hands (CTCC_CHR_MinhHand_FP.fbx & CTCC_CHR_MinhHand_Left_FP.fbx).
    /// Features true radius-ulna ForearmTwist roll splitting (58%/42%), self-calibrating chirality-invariant
    /// joint axes (zero mirror sign flips on Right/Left), organic per-finger cascade stagger, and smooth
    /// continuous pose blending (0 managed bytes/frame).
    /// </summary>
    public sealed class MinhHandRig
    {
        public Transform Root;
        public bool IsLeftHand;
        public Transform Forearm;
        public Transform ForearmTwist;
        public Transform Hand;
        public readonly Transform[] Thumb = new Transform[3];
        public readonly Transform[] Index = new Transform[3];
        public readonly Transform[] Middle = new Transform[3];
        public readonly Transform[] Ring = new Transform[3];
        public readonly Transform[] Pinky = new Transform[3];
        public Transform PenSocket;
        public Transform StampSocket;

        public Quaternion ForearmRest, ForearmTwistRest, HandRest;
        public readonly Quaternion[] ThumbRest = new Quaternion[3];
        public readonly Quaternion[] IndexRest = new Quaternion[3];
        public readonly Quaternion[] MiddleRest = new Quaternion[3];
        public readonly Quaternion[] RingRest = new Quaternion[3];
        public readonly Quaternion[] PinkyRest = new Quaternion[3];

        public bool IsValid => Hand != null && Index[0] != null && Thumb[0] != null;

        public static MinhHandRig Bind(Transform root, bool isLeftHand = false)
        {
            if (root == null) return null;
            var rig = new MinhHandRig { Root = root, IsLeftHand = isLeftHand };
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Minh_Forearm": rig.Forearm = t; rig.ForearmRest = t.localRotation; break;
                    case "Minh_ForearmTwist": rig.ForearmTwist = t; rig.ForearmTwistRest = t.localRotation; break;
                    case "Minh_Hand": rig.Hand = t; rig.HandRest = t.localRotation; break;
                    case "Minh_Thumb1": rig.Thumb[0] = t; rig.ThumbRest[0] = t.localRotation; break;
                    case "Minh_Thumb2": rig.Thumb[1] = t; rig.ThumbRest[1] = t.localRotation; break;
                    case "Minh_Thumb3": rig.Thumb[2] = t; rig.ThumbRest[2] = t.localRotation; break;
                    case "Minh_Index1": rig.Index[0] = t; rig.IndexRest[0] = t.localRotation; break;
                    case "Minh_Index2": rig.Index[1] = t; rig.IndexRest[1] = t.localRotation; break;
                    case "Minh_Index3": rig.Index[2] = t; rig.IndexRest[2] = t.localRotation; break;
                    case "Minh_Middle1": rig.Middle[0] = t; rig.MiddleRest[0] = t.localRotation; break;
                    case "Minh_Middle2": rig.Middle[1] = t; rig.MiddleRest[1] = t.localRotation; break;
                    case "Minh_Middle3": rig.Middle[2] = t; rig.MiddleRest[2] = t.localRotation; break;
                    case "Minh_Ring1": rig.Ring[0] = t; rig.RingRest[0] = t.localRotation; break;
                    case "Minh_Ring2": rig.Ring[1] = t; rig.RingRest[1] = t.localRotation; break;
                    case "Minh_Ring3": rig.Ring[2] = t; rig.RingRest[2] = t.localRotation; break;
                    case "Minh_Pinky1": rig.Pinky[0] = t; rig.PinkyRest[0] = t.localRotation; break;
                    case "Minh_Pinky2": rig.Pinky[1] = t; rig.PinkyRest[1] = t.localRotation; break;
                    case "Minh_Pinky3": rig.Pinky[2] = t; rig.PinkyRest[2] = t.localRotation; break;
                    case "Minh_PenSocket": rig.PenSocket = t; break;
                    case "Minh_StampSocket": rig.StampSocket = t; break;
                }
            }
            return rig;
        }

        private struct PoseAngles
        {
            public float WristPitch, WristYaw;
            public float ThFlex1, ThAdd1, ThPro1, ThFlex2, ThFlex3;
            public float IdxMcp, IdxPip, IdxDip, IdxSplay;
            public float MidMcp, MidPip, MidDip, MidSplay;
            public float RngMcp, RngPip, RngDip, RngSplay;
            public float PnkMcp, PnkPip, PnkDip, PnkSplay;
        }

        private static PoseAngles GetPoseAngles(MinhHandPose pose, float flexPulse)
        {
            switch (pose)
            {
                case MinhHandPose.TripodPen:
                    // Natural dynamic tripod pen grip: thumb opposes gently into the pen barrel (using rotated thumb IP axis!)
                    return new PoseAngles
                    {
                        WristPitch = -8f + flexPulse * 4.5f, WristYaw = -5f,
                        ThFlex1 = 18f + flexPulse * 3.5f, ThAdd1 = 28f, ThPro1 = 36f, ThFlex2 = 12f + flexPulse * 2.5f, ThFlex3 = 10f,
                        IdxMcp = 42f + flexPulse * 9f, IdxPip = 46f + flexPulse * 7f, IdxDip = 26f, IdxSplay = -6f,
                        MidMcp = 54f + flexPulse * 5f, MidPip = 56f, MidDip = 30f, MidSplay = 1f,
                        RngMcp = 66f, RngPip = 70f, RngDip = 42f, RngSplay = 5f,
                        PnkMcp = 74f, PnkPip = 76f, PnkDip = 46f, PnkSplay = 8f
                    };
                case MinhHandPose.RubberStamp:
                    // Thumb & 4 fingers firmly wrapped around the turned wooden hospital stamp knob!
                    return new PoseAngles
                    {
                        WristPitch = -11f, WristYaw = 4f,
                        ThFlex1 = 22f, ThAdd1 = 34f, ThPro1 = 40f, ThFlex2 = 16f, ThFlex3 = 14f,
                        IdxMcp = 48f + flexPulse * 8f, IdxPip = 54f, IdxDip = 34f, IdxSplay = -7f,
                        MidMcp = 52f + flexPulse * 6f, MidPip = 58f, MidDip = 36f, MidSplay = 0f,
                        RngMcp = 58f, RngPip = 62f, RngDip = 38f, RngSplay = 6f,
                        PnkMcp = 64f, PnkPip = 66f, PnkDip = 40f, PnkSplay = 10f
                    };
                case MinhHandPose.KeyPinch:
                    // Firm lateral key-pinch: thumb pad pressing brass key bow solidly against curled index side!
                    return new PoseAngles
                    {
                        WristPitch = -6f + flexPulse * 3f, WristYaw = -3f,
                        ThFlex1 = 18f + flexPulse * 4f, ThAdd1 = 32f + flexPulse * 3f, ThPro1 = 36f, ThFlex2 = 12f + flexPulse * 3f, ThFlex3 = 10f,
                        IdxMcp = 56f + flexPulse * 7f, IdxPip = 68f + flexPulse * 5f, IdxDip = 40f, IdxSplay = -4f,
                        MidMcp = 66f + flexPulse * 4f, MidPip = 72f, MidDip = 44f, MidSplay = 2f,
                        RngMcp = 72f, RngPip = 76f, RngDip = 46f, RngSplay = 5f,
                        PnkMcp = 76f, PnkPip = 78f, PnkDip = 48f, PnkSplay = 8f
                    };
                case MinhHandPose.LedgerGrip:
                    // Thumb pad rests smoothly over the open ledger paper margin; 4 fingers curl underneath cradling the rigid cover!
                    return new PoseAngles
                    {
                        WristPitch = -9f + flexPulse * 3.0f, WristYaw = -4f,
                        ThFlex1 = 8f + flexPulse * 3.5f, ThAdd1 = 16f + flexPulse * 2.5f, ThPro1 = 16f, ThFlex2 = 8f + flexPulse * 2.5f, ThFlex3 = 6f,
                        IdxMcp = 34f + flexPulse * 6f, IdxPip = 40f + flexPulse * 5f, IdxDip = 24f, IdxSplay = -5f,
                        MidMcp = 39f + flexPulse * 5f, MidPip = 45f + flexPulse * 4f, MidDip = 26f, MidSplay = -1f,
                        RngMcp = 43f + flexPulse * 5f, RngPip = 48f + flexPulse * 4f, RngDip = 28f, RngSplay = 4f,
                        PnkMcp = 48f + flexPulse * 4f, PnkPip = 52f + flexPulse * 3f, PnkDip = 30f, PnkSplay = 8f
                    };
                case MinhHandPose.CounterBrace:
                    // Weight-bearing palm-heel brace on glazed ceramic counter lip:
                    // NEGATIVE WristPitch = true anatomical DORSIFLEXION (back of hand angled UP, palm flat on counter, fingers gripping edge)!
                    return new PoseAngles
                    {
                        WristPitch = -34f - flexPulse * 4.5f, WristYaw = 5f,
                        ThFlex1 = 8f + flexPulse * 4.0f, ThAdd1 = 6f, ThPro1 = 12f, ThFlex2 = 12f + flexPulse * 3.5f, ThFlex3 = 10f,
                        IdxMcp = 14f + flexPulse * 6f, IdxPip = 20f + flexPulse * 5f, IdxDip = 14f, IdxSplay = -11f,
                        MidMcp = 16f + flexPulse * 6f, MidPip = 22f + flexPulse * 5f, MidDip = 16f, MidSplay = -2f,
                        RngMcp = 18f + flexPulse * 5f, RngPip = 24f + flexPulse * 4f, RngDip = 16f, RngSplay = 6f,
                        PnkMcp = 21f + flexPulse * 5f, PnkPip = 26f + flexPulse * 4f, PnkDip = 18f, PnkSplay = 13f
                    };
                case MinhHandPose.RelaxedLower:
                    return new PoseAngles
                    {
                        WristPitch = -6f, WristYaw = 0f,
                        ThFlex1 = 8f, ThAdd1 = 8f, ThPro1 = 8f, ThFlex2 = 8f, ThFlex3 = 6f,
                        IdxMcp = 20f, IdxPip = 22f, IdxDip = 12f, IdxSplay = -3f,
                        MidMcp = 25f, MidPip = 27f, MidDip = 15f, MidSplay = 0f,
                        RngMcp = 30f, RngPip = 32f, RngDip = 18f, RngSplay = 3f,
                        PnkMcp = 35f, PnkPip = 37f, PnkDip = 20f, PnkSplay = 6f
                    };
                case MinhHandPose.PhoneHold:
                    // Natural one-handed grip for a 52x116mm bar phone held horizontally across the rear chassis:
                    // Proximal phalanges stay flat behind the phone back (+Z) until clearing the outer left bezel,
                    // then distal tips wrap softly around the left edge (0% LCD/keypad piercing!).
                    // Thumb naturally opposes inward/forward over the front right bezel ready for ReachThumb() CCD.
                    return new PoseAngles
                    {
                        WristPitch = -4f, WristYaw = 4f,
                        ThFlex1 = 22f + flexPulse * 5f, ThAdd1 = 26f, ThPro1 = 36f, ThFlex2 = 14f + flexPulse * 7f, ThFlex3 = 10f + flexPulse * 6f,
                        IdxMcp = 2f, IdxPip = 16f, IdxDip = 12f, IdxSplay = -3f,
                        MidMcp = 10f, MidPip = 34f, MidDip = 26f, MidSplay = 0f,
                        RngMcp = 14f, RngPip = 38f, RngDip = 28f, RngSplay = 3f,
                        PnkMcp = 18f, PnkPip = 40f, PnkDip = 28f, PnkSplay = 7f
                    };
                default: // PaperHold
                    return new PoseAngles
                    {
                        WristPitch = -4f, WristYaw = -2f,
                        ThFlex1 = 8f + flexPulse * 3f, ThAdd1 = 18f, ThPro1 = 16f, ThFlex2 = 10f + flexPulse * 2f, ThFlex3 = 6f,
                        IdxMcp = 24f + flexPulse * 4f, IdxPip = 28f, IdxDip = 18f, IdxSplay = -5f,
                        MidMcp = 32f, MidPip = 36f, MidDip = 22f, MidSplay = 0f,
                        RngMcp = 44f, RngPip = 48f, RngDip = 28f, RngSplay = 4f,
                        PnkMcp = 52f, PnkPip = 54f, PnkDip = 32f, PnkSplay = 7f
                    };
            }
        }

        private static PoseAngles LerpAngles(in PoseAngles a, in PoseAngles b, float t)
        {
            return new PoseAngles
            {
                WristPitch = Mathf.Lerp(a.WristPitch, b.WristPitch, t),
                WristYaw = Mathf.Lerp(a.WristYaw, b.WristYaw, t),
                ThFlex1 = Mathf.Lerp(a.ThFlex1, b.ThFlex1, t),
                ThAdd1 = Mathf.Lerp(a.ThAdd1, b.ThAdd1, t),
                ThPro1 = Mathf.Lerp(a.ThPro1, b.ThPro1, t),
                ThFlex2 = Mathf.Lerp(a.ThFlex2, b.ThFlex2, t),
                ThFlex3 = Mathf.Lerp(a.ThFlex3, b.ThFlex3, t),
                IdxMcp = Mathf.Lerp(a.IdxMcp, b.IdxMcp, t),
                IdxPip = Mathf.Lerp(a.IdxPip, b.IdxPip, t),
                IdxDip = Mathf.Lerp(a.IdxDip, b.IdxDip, t),
                IdxSplay = Mathf.Lerp(a.IdxSplay, b.IdxSplay, t),
                MidMcp = Mathf.Lerp(a.MidMcp, b.MidMcp, t),
                MidPip = Mathf.Lerp(a.MidPip, b.MidPip, t),
                MidDip = Mathf.Lerp(a.MidDip, b.MidDip, t),
                MidSplay = Mathf.Lerp(a.MidSplay, b.MidSplay, t),
                RngMcp = Mathf.Lerp(a.RngMcp, b.RngMcp, t),
                RngPip = Mathf.Lerp(a.RngPip, b.RngPip, t),
                RngDip = Mathf.Lerp(a.RngDip, b.RngDip, t),
                RngSplay = Mathf.Lerp(a.RngSplay, b.RngSplay, t),
                PnkMcp = Mathf.Lerp(a.PnkMcp, b.PnkMcp, t),
                PnkPip = Mathf.Lerp(a.PnkPip, b.PnkPip, t),
                PnkDip = Mathf.Lerp(a.PnkDip, b.PnkDip, t),
                PnkSplay = Mathf.Lerp(a.PnkSplay, b.PnkSplay, t)
            };
        }

        /// <summary>
        /// Applies an anatomical pose across all 20 forearm/wrist/finger bones using chirality-invariant live bone axes.
        /// Supports continuous wrist pronation split onto Minh_ForearmTwist and organic per-finger micro-cascade!
        /// </summary>
        public void ApplyPose(MinhHandPose pose, float flexPulse = 0f, float wristRollDeg = 0f, float fingerStaggerPhase = 0f)
        {
            ApplyBlendedPose(pose, pose, 0f, flexPulse, wristRollDeg, fingerStaggerPhase);
        }

        /// <summary>
        /// Smoothly blends between two anatomical hand poses with zero single-frame snapping!
        /// </summary>
        public void ApplyBlendedPose(MinhHandPose poseA, MinhHandPose poseB, float blend01,
            float flexPulse = 0f, float wristRollDeg = 0f, float fingerStaggerPhase = 0f, float splayBoostDeg = 0f)
        {
            if (!IsValid) return;

            // Reset forearm, twist & wrist to rest first so live bone vectors measure cleanly!
            if (Forearm != null) Forearm.localRotation = ForearmRest;
            if (ForearmTwist != null) ForearmTwist.localRotation = ForearmTwistRest;
            Hand.localRotation = HandRest;

            // Self-calibrating chirality-invariant anatomical axes measured directly from live MPFB2 bones:
            //   palmFwd:           wrist -> middle MCP (points along fingers!)
            //   radialDir:         pinky MCP -> index MCP (ALWAYS points toward thumb side on BOTH Right & Left!)
            //   palmUp:            dorsal surface normal aligned with Root.up
            //   flexAxis:          +angle ALWAYS curls fingers/thumb cleanly INTO palm!
            //   pinkySplayAxis:    +angle ALWAYS swings digits toward pinky (outward for fingers, INWARD adduction for thumb!)
            //   thumbPronateAxis:  +angle ALWAYS rolls thumb palmar pad INWARD to oppose fingers!
            Vector3 palmFwd = (Middle[0] != null ? (Middle[0].position - Hand.position) : -Root.forward).normalized;
            Vector3 radialDir = (Pinky[0] != null && Index[0] != null) ? (Index[0].position - Pinky[0].position).normalized : Root.right;
            Vector3 palmUp = Vector3.Cross(palmFwd, -radialDir).normalized;
            if (Vector3.Dot(palmUp, Root.up) < 0f) palmUp = -palmUp;
            Vector3 flexAxis = Vector3.Cross(palmFwd, -palmUp).normalized;
            Vector3 pinkySplayAxis = Vector3.Cross(radialDir, palmFwd).normalized;
            Vector3 thumbPronateAxis = Vector3.Cross(palmUp, radialDir).normalized;
            Vector3 rollAxis = palmFwd;

            float b = Mathf.Clamp01(blend01);
            PoseAngles p = b <= 0.0001f
                ? GetPoseAngles(poseA, flexPulse)
                : (b >= 0.9999f ? GetPoseAngles(poseB, flexPulse) : LerpAngles(GetPoseAngles(poseA, flexPulse), GetPoseAngles(poseB, flexPulse), b));

            // Distribute forearm pronation/supination anatomically across radius-ulna (58% ForearmTwist, 42% Hand)
            if (ForearmTwist != null && Mathf.Abs(wristRollDeg) > 0.01f)
                ApplyWorldDelta(ForearmTwist, ForearmTwistRest, Quaternion.AngleAxis(wristRollDeg * 0.58f, rollAxis));

            float handRoll = ForearmTwist != null ? wristRollDeg * 0.42f : wristRollDeg;
            ApplyWorldDelta(Hand, HandRest,
                Quaternion.AngleAxis(handRoll, rollAxis) *
                Quaternion.AngleAxis(p.WristPitch, flexAxis) *
                Quaternion.AngleAxis(p.WristYaw, pinkySplayAxis));

            // Subtle living per-finger physiological cascade (zero lockstep robotic fingers!)
            float stgAmp = fingerStaggerPhase > 0.0001f ? 1.85f : 0f;
            float stgTh = stgAmp * 0.65f * Mathf.Sin(fingerStaggerPhase * 1.35f);
            float stgId = stgAmp * Mathf.Sin(fingerStaggerPhase * 1.70f);
            float stgMi = stgAmp * Mathf.Sin(fingerStaggerPhase * 1.70f - 0.55f);
            float stgRn = stgAmp * Mathf.Sin(fingerStaggerPhase * 1.70f - 1.15f);
            float stgPk = stgAmp * Mathf.Sin(fingerStaggerPhase * 1.70f - 1.75f);

            PoseThumb(flexAxis, pinkySplayAxis, thumbPronateAxis,
                p.ThFlex1 + stgTh, p.ThAdd1 - splayBoostDeg * 0.8f, p.ThPro1, p.ThFlex2 + stgTh * 0.8f, p.ThFlex3);
            PoseFinger(Index, IndexRest, flexAxis, pinkySplayAxis, p.IdxMcp + stgId, p.IdxPip + stgId * 0.8f, p.IdxDip, p.IdxSplay - splayBoostDeg * 0.9f);
            PoseFinger(Middle, MiddleRest, flexAxis, pinkySplayAxis, p.MidMcp + stgMi, p.MidPip + stgMi * 0.8f, p.MidDip, p.MidSplay - splayBoostDeg * 0.2f);
            PoseFinger(Ring, RingRest, flexAxis, pinkySplayAxis, p.RngMcp + stgRn, p.RngPip + stgRn * 0.8f, p.RngDip, p.RngSplay + splayBoostDeg * 0.5f);
            PoseFinger(Pinky, PinkyRest, flexAxis, pinkySplayAxis, p.PnkMcp + stgPk, p.PnkPip + stgPk * 0.8f, p.PnkDip, p.PnkSplay + splayBoostDeg * 1.1f);
        }

        /// <summary>
        /// DEC-V49-DIEGETIC-INTERACT-01 — damped CCD thumb reach. Call AFTER ApplyPose/ApplyBlendedPose each frame.
        /// Bends Thumb1..3 so the thumb pad lands on <paramref name="worldTarget"/>; every joint is clamped to an
        /// anatomical swing budget around the pose it was in, then blended with <paramref name="weight"/>.
        /// Returns the achieved pad-to-target distance in metres (world space) so callers can gate press feedback.
        /// </summary>
        public float ReachThumb(Vector3 worldTarget, float weight, int iterations = 7)
        {
            Transform t1 = Thumb[0], t2 = Thumb[1], t3 = Thumb[2];
            if (!IsValid || t1 == null || t2 == null || t3 == null) return float.MaxValue;
            weight = Mathf.Clamp01(weight);
            if (weight <= 0.001f) return float.MaxValue;

            Quaternion pre1 = t1.localRotation, pre2 = t2.localRotation, pre3 = t3.localRotation;
            Vector3 seg = t3.position - t2.position;
            Vector3 tipLocal = t3.InverseTransformPoint(t3.position + seg * 0.78f);
            Vector3 Tip() => t3.TransformPoint(tipLocal);

            // Max swing (deg) each joint may deviate from its posed rotation: CMC, MCP, IP.
            const float limit1 = 38f, limit2 = 52f, limit3 = 46f;
            for (int it = 0; it < iterations; it++)
            {
                RotateTowardTarget(t3, pre3, limit3, Tip(), worldTarget);
                RotateTowardTarget(t2, pre2, limit2, Tip(), worldTarget);
                RotateTowardTarget(t1, pre1, limit1, Tip(), worldTarget);
            }

            float residual = Vector3.Distance(Tip(), worldTarget);
            if (weight < 0.999f)
            {
                t1.localRotation = Quaternion.Slerp(pre1, t1.localRotation, weight);
                t2.localRotation = Quaternion.Slerp(pre2, t2.localRotation, weight);
                t3.localRotation = Quaternion.Slerp(pre3, t3.localRotation, weight);
            }
            return residual;
        }

        private static void RotateTowardTarget(Transform bone, Quaternion posedLocal, float limitDeg, Vector3 tip, Vector3 target)
        {
            Vector3 toTip = tip - bone.position;
            Vector3 toTarget = target - bone.position;
            if (toTip.sqrMagnitude < 1e-8f || toTarget.sqrMagnitude < 1e-8f) return;
            Quaternion delta = Quaternion.FromToRotation(toTip, toTarget);
            // soften each CCD step (stable, no popping) before the anatomical clamp
            delta = Quaternion.Slerp(Quaternion.identity, delta, 0.65f);
            Quaternion p = bone.parent != null ? bone.parent.rotation : Quaternion.identity;
            Quaternion desiredLocal = Quaternion.Inverse(p) * delta * p * bone.localRotation;
            bone.localRotation = Quaternion.RotateTowards(posedLocal, desiredLocal, limitDeg);
        }

        private void PoseThumb(Vector3 flexAxis, Vector3 pinkySplayAxis, Vector3 thumbPronateAxis,
            float flex1, float adduct1, float pronate1, float flex2, float flex3)
        {
            Quaternion q1 = Quaternion.AngleAxis(adduct1, pinkySplayAxis) *
                            Quaternion.AngleAxis(flex1, flexAxis) *
                            Quaternion.AngleAxis(pronate1, thumbPronateAxis);
            if (Thumb[0] != null)
                ApplyWorldDelta(Thumb[0], ThumbRest[0], q1);
            // Anatomical Thumb2/Thumb3 IP flexion follows the thumb's pronated flexion axis (opposing inward into the index/pen pad!)
            Vector3 thumbIpAxis = (q1 * flexAxis).normalized;
            if (Thumb[1] != null)
                ApplyWorldDelta(Thumb[1], ThumbRest[1], Quaternion.AngleAxis(flex2, thumbIpAxis) * Quaternion.AngleAxis(8f, pinkySplayAxis));
            if (Thumb[2] != null)
                ApplyWorldDelta(Thumb[2], ThumbRest[2], Quaternion.AngleAxis(flex3, thumbIpAxis));
        }

        private static void PoseFinger(Transform[] chain, Quaternion[] rest, Vector3 flexAxis, Vector3 pinkySplayAxis,
            float mcpFlex, float pipFlex, float dipFlex, float splayYaw)
        {
            if (chain[0] != null)
                ApplyWorldDelta(chain[0], rest[0], Quaternion.AngleAxis(splayYaw, pinkySplayAxis) * Quaternion.AngleAxis(mcpFlex, flexAxis));
            if (chain[1] != null)
                ApplyWorldDelta(chain[1], rest[1], Quaternion.AngleAxis(pipFlex, flexAxis));
            if (chain[2] != null)
                ApplyWorldDelta(chain[2], rest[2], Quaternion.AngleAxis(dipFlex, flexAxis));
        }

        private static void ApplyWorldDelta(Transform bone, Quaternion restLocal, Quaternion worldDelta)
        {
            if (bone == null || bone.parent == null) return;
            Quaternion p = bone.parent.rotation;
            bone.localRotation = Quaternion.Inverse(p) * worldDelta * p * restLocal;
        }
    }

    public enum SigningTool
    {
        BluePen = 0,
        RedAuditPencil = 1,
        GraphitePencil = 2,
        StampAffirmed = 3,
        StampUnverified = 4,
        StampRefuted = 5
    }

    /// <summary>
    /// DEC-V47-F101-REBIRTH-01 — Choreographs Minh's physical 3D right hand, 2005 Vietnamese writing tools
    /// (blue ballpoint pen, red audit pencil, wooden graphite pencil), and wooden hospital rubber stamps
    /// directly over DiegeticAn02Surface's F101 clipboard and clipped evidence sheet:
    /// - Interactive drag/hold cursive signature ("N. H. Minh") that pauses mid-stroke when player lets go
    /// - Interactive 0.55s hold-to-stamp wooden compression with paper weight & recoil
    /// - Somatic AS-05 firewall hand tremor when refuting "0" (100% zeroed in ReducedMotion)
    /// - Smooth peek lowering during [RMB]/[V] live Room 101 glance & post-stamp consequence witnessing
    /// </summary>
    public sealed class MinhSigningHandController : MonoBehaviour
    {
        public enum ActionMode
        {
            HoverPen,
            CircleZero,
            CheckMark,
            CursiveSign,
            HoverStamp,
            StampPress,
            ManualSign,
            ManualStamp,
            StrikeThrough,
            BoxMark
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Transform surfaceRoot;
        private Transform f101Quad;
        private Transform slipQuad;

        private GameObject handInstance;
        private MinhHandRig handRig;
        private GameObject leftHandInstance;
        private MinhHandRig leftHandRig;
        private Mesh leftJacketExtension;
        private GameObject penInstance;
        private GameObject stampInstance;
        private Renderer[] penRenderers;
        private Renderer[] stampRenderers;
        private MaterialPropertyBlock toolMpb;
        private SigningTool activeTool = SigningTool.BluePen;

        private ActionMode mode = ActionMode.HoverPen;
        private float actionTimer;
        private float actionDuration = 0.001f;
        private Rect activeZoneUv;
        private bool activeOnSlip;
        private bool reducedMotion;
        private bool captureLocked;
        private float captureProgress;

        private Vector3 currentContactLocal;
        private Vector3 targetContactLocal;
        private Vector3 prevContactLocal;
        private float smoothedStrokePronation;
        private bool penBodyFacesBack;
        private float currentLift = 0.018f;
        private float targetLift = 0.018f;
        private float stampSwapBlend; // 0 = pen/pencil, 1 = rubber stamp
        private float idlePhase;
        private float somaticTremor01;
        private float peekBlend01;
        private float manualSignProgress;
        private bool manualSignPressing;
        private float manualStampCompression;
        private bool signatureInkDirty;
        private Mesh jacketExtension;
        private float signatureInkProgress;

        public ActionMode CurrentMode => mode;
        public SigningTool ActiveTool => activeTool;
        public bool IsMounted => handRig != null && handRig.IsValid && penInstance != null && stampInstance != null;
        public float SignatureProgress => signatureInkProgress;
        public float SomaticTremor01 => reducedMotion ? 0f : somaticTremor01;
        public bool ConsumeInkDirty()
        {
            if (!signatureInkDirty) return false;
            signatureInkDirty = false;
            return true;
        }

        public void Initialize(Transform an02WorldRoot, Transform f101QuadTf, Transform slipQuadTf,
            GameObject handTemplate, GameObject penTemplate, GameObject stampTemplate, GameObject leftHandTemplate = null)
        {
            surfaceRoot = an02WorldRoot;
            f101Quad = f101QuadTf;
            slipQuad = slipQuadTf;
            toolMpb ??= new MaterialPropertyBlock();

            if (surfaceRoot == null || handTemplate == null || penTemplate == null || stampTemplate == null) return;

            handInstance = Instantiate(handTemplate, surfaceRoot, false);
            handInstance.name = "MinhSigningHand_3D";
            handInstance.SetActive(true);
            foreach (var col in handInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            handRig = MinhHandRig.Bind(handInstance.transform);

            var resolvedLeftTpl = leftHandTemplate != null
                ? leftHandTemplate
                : HospitalScene.Instance?.InspectTemplate("MINH_HAND_LEFT");
            if (resolvedLeftTpl != null)
            {
                leftHandInstance = Instantiate(resolvedLeftTpl, surfaceRoot, false);
                leftHandInstance.name = "MinhClipboardLeftHand_3D";
                leftHandInstance.SetActive(true);
                foreach (var col in leftHandInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
                foreach (var rend in leftHandInstance.GetComponentsInChildren<Renderer>(true))
                    if (rend is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                leftHandRig = MinhHandRig.Bind(leftHandInstance.transform, isLeftHand: true);
            }

            penInstance = Instantiate(penTemplate, surfaceRoot, false);
            penInstance.name = "MinhSigningPen_3D";
            penInstance.SetActive(true);
            foreach (var col in penInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            penRenderers = penInstance.GetComponentsInChildren<Renderer>(true);
            // The imported FBX has its pivot at the nib. Determine which side holds
            // the long barrel after import, independent of Blender's forward axis.
            float farthest = 0f;
            foreach (var part in penRenderers)
            {
                float z = penInstance.transform.InverseTransformPoint(part.bounds.center).z;
                if (Mathf.Abs(z) > Mathf.Abs(farthest)) farthest = z;
            }
            penBodyFacesBack = farthest < 0f;

            stampInstance = Instantiate(stampTemplate, surfaceRoot, false);
            stampInstance.name = "MinhRubberStamp_3D";
            stampInstance.SetActive(false);
            foreach (var col in stampInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            stampRenderers = stampInstance.GetComponentsInChildren<Renderer>(true);

            // Default calm standby near lower-right edge of clipped sheet (keeps ALL 5 wooden tool tray slots 100% clear!)
            currentContactLocal = new Vector3(0.185f, -0.025f, -0.002f);
            targetContactLocal = currentContactLocal;
            ApplyToolAppearance(SigningTool.BluePen);
            ApplyRigPoseNow(flexPulse: 0f);
            ContinueJacketToElbow(handInstance, handRig, new Vector3(.30f, -.46f, -.84f), ref jacketExtension);
            if (leftHandInstance != null && leftHandRig != null && leftHandRig.IsValid)
                ContinueJacketToElbow(leftHandInstance, leftHandRig, new Vector3(-.30f, -.46f, -.84f), ref leftJacketExtension);
        }

        // The imported FP mesh ends at the elbow. When the pen follows the top
        // of a page the cut edge can enter the frame. Match its actual cloth
        // ring once, then turn the upper sleeve back towards the shoulder.
        private void ContinueJacketToElbow(GameObject instance, MinhHandRig rig, Vector3 shoulderDirLocal, ref Mesh outMesh)
        {
            if (instance == null || rig?.Forearm == null || rig.Hand == null || outMesh != null) return;
            Transform root = instance.transform;
            Vector3 axis = root.InverseTransformDirection(rig.Forearm.position - rig.Hand.position).normalized;
            if (axis.sqrMagnitude < .9f) return;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials = skin.sharedMaterials;
                int slot = Array.FindIndex(materials, m => m != null && m.name.IndexOf("sleeve", StringComparison.OrdinalIgnoreCase) >= 0);
                if (slot < 0 && skin.name.IndexOf("sleeve", StringComparison.OrdinalIgnoreCase) >= 0 && materials.Length > 0) slot = 0;
                if (slot < 0 || skin.sharedMesh == null || slot >= skin.sharedMesh.subMeshCount) continue;
                var sample = new Mesh();
                // Bake in the arm's native units before mounting it at FP scale.
                var fpScale = root.localScale;
                root.localScale = Vector3.one;
                try { skin.BakeMesh(sample); }
                finally { root.localScale = fpScale; }
                var vertices = sample.vertices;
                var indices = sample.GetTriangles(slot);
                Destroy(sample);
                var toLocal = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                float far = float.MinValue;
                for (int i = 0; i < vertices.Length; i++) vertices[i] = toLocal.MultiplyPoint3x4(vertices[i]);
                foreach (int i in indices) far = Mathf.Max(far, Vector3.Dot(vertices[i], axis));
                var rim = new List<Vector3>(40);
                foreach (int i in indices)
                {
                    Vector3 v = vertices[i];
                    if (far - Vector3.Dot(v, axis) > .006f || rim.Contains(v)) continue;
                    rim.Add(v);
                }
                if (rim.Count < 8) continue;
                Vector3 center = Vector3.zero;
                foreach (Vector3 v in rim) center += v;
                center /= rim.Count;
                Vector3 u = (rim[0] - center).normalized;
                Vector3 vAxis = Vector3.Cross(axis, u).normalized;
                float Angle(Vector3 p) => Mathf.Atan2(Vector3.Dot(p - center, vAxis), Vector3.Dot(p - center, u));
                rim.Sort((a,b) => Angle(a).CompareTo(Angle(b)));

                const int bands = 16;
                int stride = rim.Count + 1;
                var points = new Vector3[(bands + 1) * stride];
                var uv = new Vector2[points.Length];
                var triangles = new int[bands * rim.Count * 6];
                int t = 0;
                Vector3 shoulder = root.InverseTransformDirection(surfaceRoot.TransformDirection(shoulderDirLocal)).normalized;
                for (int row = 0; row <= bands; ++row)
                {
                    float s = row / (float)bands;
                    Vector3 tangent = Vector3.Lerp(axis, shoulder, s).normalized;
                    Vector3 mid = center + .62f * (axis * s + .5f * s * s * (shoulder - axis));
                    Quaternion bend = Quaternion.FromToRotation(axis, tangent);
                    float bulge = 1f + .17f * Mathf.SmoothStep(0f, 1f, s * 3f) + .045f * Mathf.Sin(row * 2.4f);
                    for (int j = 0; j < stride; ++j)
                    {
                        int k = row * stride + j;
                        points[k] = mid + bend * (rim[j % rim.Count] - center) * bulge;
                        uv[k] = new Vector2(j / (float)rim.Count, .02f + Mathf.PingPong(s * 1.8f, .50f));
                        if (j == rim.Count || row == bands) continue;
                        triangles[t++] = k; triangles[t++] = k + 1; triangles[t++] = k + stride;
                        triangles[t++] = k + 1; triangles[t++] = k + 1 + stride; triangles[t++] = k + stride;
                    }
                }
                outMesh = new Mesh { name = "Minh · Upper sleeve", vertices = points, uv = uv, triangles = triangles };
                outMesh.RecalculateNormals();
                outMesh.RecalculateTangents();
                var sleeve = new GameObject("Minh · Jacket continuation") { layer = skin.gameObject.layer };
                sleeve.transform.SetParent(root, false);
                sleeve.AddComponent<MeshFilter>().sharedMesh = outMesh;
                var renderer = sleeve.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[slot];
                renderer.shadowCastingMode = skin.shadowCastingMode;
                renderer.receiveShadows = skin.receiveShadows;
                return;
            }
        }

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        public void SetSomaticTremor(float tremor01) =>
            somaticTremor01 = Mathf.Clamp01(tremor01);

        public void SetPeekBlend(float blend01) =>
            peekBlend01 = Mathf.Clamp01(blend01);

        public void SetTool(SigningTool tool)
        {
            if (activeTool == tool) return;
            activeTool = tool;
            ApplyToolAppearance(tool);
            if (!captureLocked && mode is (ActionMode.HoverPen or ActionMode.HoverStamp))
                mode = IsStampTool(tool) ? ActionMode.HoverStamp : ActionMode.HoverPen;
        }

        public static bool IsStampTool(SigningTool tool) =>
            tool is (SigningTool.StampAffirmed or SigningTool.StampUnverified or SigningTool.StampRefuted);

        private void ApplyToolAppearance(SigningTool tool)
        {
            if (toolMpb == null) return;
            if (!IsStampTool(tool) && penRenderers != null)
            {
                Color tint = tool switch
                {
                    SigningTool.RedAuditPencil => new Color(0.68f, 0.17f, 0.15f, 1f),
                    SigningTool.GraphitePencil => new Color(0.74f, 0.56f, 0.24f, 1f),
                    _ => new Color(0.14f, 0.22f, 0.42f, 1f)
                };
                for (int i = 0; i < penRenderers.Length; i++)
                {
                    var r = penRenderers[i];
                    if (r == null) continue;
                    // Keep brass tip/metal parts untinted if named ferrule/nib/tip
                    string n = r.gameObject.name;
                    if (n.IndexOf("Nib", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Tip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        n.IndexOf("Brass", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;
                    r.GetPropertyBlock(toolMpb);
                    toolMpb.SetColor(BaseColorId, tint);
                    r.SetPropertyBlock(toolMpb);
                }
            }
            else if (IsStampTool(tool) && stampRenderers != null)
            {
                Color woodTint = tool switch
                {
                    SigningTool.StampAffirmed => new Color(0.46f, 0.18f, 0.14f, 1f),
                    SigningTool.StampUnverified => new Color(0.22f, 0.27f, 0.34f, 1f),
                    _ => new Color(0.36f, 0.24f, 0.16f, 1f)
                };
                for (int i = 0; i < stampRenderers.Length; i++)
                {
                    var r = stampRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(toolMpb);
                    toolMpb.SetColor(BaseColorId, woodTint);
                    r.SetPropertyBlock(toolMpb);
                }
            }
        }

        public void ResetForOpen(bool startWithStamp)
        {
            captureLocked = false;
            signatureInkProgress = 0f;
            signatureInkDirty = false;
            somaticTremor01 = 0f;
            peekBlend01 = 0f;
            manualSignProgress = 0f;
            manualSignPressing = false;
            manualStampCompression = 0f;
            activeTool = startWithStamp ? SigningTool.StampUnverified : SigningTool.BluePen;
            ApplyToolAppearance(activeTool);
            mode = startWithStamp ? ActionMode.HoverStamp : ActionMode.HoverPen;
            stampSwapBlend = startWithStamp ? 1f : 0f;
            actionTimer = 0f;
            currentContactLocal = startWithStamp ? new Vector3(0.175f, -0.035f, -0.002f) : new Vector3(0.185f, -0.025f, -0.002f);
            targetContactLocal = currentContactLocal;
            currentLift = startWithStamp ? 0.036f : 0.018f;
            targetLift = currentLift;
            UpdateToolVisibility();
            ApplyRigPoseNow(0f);
        }

        public void SetSignStep(int signStep)
        {
            if (captureLocked) return;
            if (mode is (ActionMode.ManualSign or ActionMode.ManualStamp)) return;
            if (signStep >= 2 && mode != ActionMode.CursiveSign && mode != ActionMode.StampPress)
            {
                mode = ActionMode.HoverStamp;
            }
            else if (signStep < 2 && mode == ActionMode.HoverStamp && !IsStampTool(activeTool))
            {
                mode = ActionMode.HoverPen;
            }
        }

        public void SetManualSignState(Rect signZoneUv, float progress01, bool pressing)
        {
            if (!IsMounted || captureLocked) return;
            activeZoneUv = signZoneUv;
            activeOnSlip = false;
            manualSignProgress = Mathf.Clamp01(progress01);
            manualSignPressing = pressing;
            mode = ActionMode.ManualSign;
            stampSwapBlend = 0f;
            if (activeTool != SigningTool.BluePen)
            {
                activeTool = SigningTool.BluePen;
                ApplyToolAppearance(activeTool);
            }
            if (!Mathf.Approximately(signatureInkProgress, manualSignProgress))
            {
                signatureInkProgress = manualSignProgress;
                signatureInkDirty = true;
            }
            UpdateToolVisibility();
        }

        public void EndManualSign(bool completed)
        {
            if (captureLocked) return;
            manualSignPressing = false;
            if (completed)
            {
                signatureInkProgress = 1f;
                signatureInkDirty = true;
                mode = ActionMode.HoverStamp;
            }
            else
            {
                signatureInkProgress = 0f;
                signatureInkDirty = false;
                if (mode == ActionMode.ManualSign) mode = ActionMode.HoverPen;
            }
        }

        public void SetManualStampState(Rect stampZoneUv, float compression01)
        {
            if (!IsMounted || captureLocked) return;
            activeZoneUv = stampZoneUv;
            activeOnSlip = false;
            manualStampCompression = Mathf.Clamp01(compression01);
            mode = ActionMode.ManualStamp;
            stampSwapBlend = 1f;
            UpdateToolVisibility();
        }

        public void EndManualStamp()
        {
            if (captureLocked) return;
            manualStampCompression = 0f;
            if (mode == ActionMode.ManualStamp)
                mode = ActionMode.HoverStamp;
        }

        public void PlayStrikeThrough(Rect zoneUv, bool onSlip, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = zoneUv;
            activeOnSlip = onSlip;
            mode = ActionMode.StrikeThrough;
            actionDuration = instant || reducedMotion ? 0.05f : 0.44f;
            actionTimer = 0f;
            stampSwapBlend = 0f;
            UpdateToolVisibility();
        }

        public void PlayBoxMark(Rect zoneUv, bool onSlip, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = zoneUv;
            activeOnSlip = onSlip;
            mode = ActionMode.BoxMark;
            actionDuration = instant || reducedMotion ? 0.05f : 0.46f;
            actionTimer = 0f;
            stampSwapBlend = 0f;
            UpdateToolVisibility();
        }

        public void SetHoverTarget(Vector3 localPointOnSurfaceRoot)
        {
            if (captureLocked) return;
            if (mode is ActionMode.HoverPen or ActionMode.HoverStamp)
                targetContactLocal = localPointOnSurfaceRoot;
        }

        public void PlayCircleZero(Rect zoneUv, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = zoneUv;
            activeOnSlip = false;
            mode = ActionMode.CircleZero;
            actionDuration = instant || reducedMotion ? 0.05f : 0.42f;
            actionTimer = 0f;
            stampSwapBlend = 0f;
            UpdateToolVisibility();
        }

        public void PlayCheckMark(Rect zoneUv, bool onSlip, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = zoneUv;
            activeOnSlip = onSlip;
            mode = ActionMode.CheckMark;
            actionDuration = instant || reducedMotion ? 0.05f : 0.28f;
            actionTimer = 0f;
            stampSwapBlend = 0f;
            UpdateToolVisibility();
        }

        public void PlayCursiveSignature(Rect signZoneUv, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = signZoneUv;
            activeOnSlip = false;
            mode = ActionMode.CursiveSign;
            actionDuration = instant || reducedMotion ? 0.05f : 0.88f;
            actionTimer = 0f;
            signatureInkProgress = instant || reducedMotion ? 1f : 0.02f;
            signatureInkDirty = true;
            stampSwapBlend = 0f;
            UpdateToolVisibility();
        }

        public void PlayStampPress(Rect stampZoneUv, bool instant = false)
        {
            if (!IsMounted) return;
            activeZoneUv = stampZoneUv;
            activeOnSlip = false;
            mode = ActionMode.StampPress;
            actionDuration = instant || reducedMotion ? 0.06f : 0.48f;
            actionTimer = 0f;
            stampSwapBlend = 1f;
            UpdateToolVisibility();
        }

        /// <summary>
        /// Deterministic pose freeze for automated 1080p POV capture verification!
        /// </summary>
        public void SetCaptureDemoPose(ActionMode demoMode, Rect zoneUv, float normalizedProgress)
        {
            if (!IsMounted) return;
            captureLocked = true;
            mode = demoMode;
            activeZoneUv = demoMode == ActionMode.HoverPen ? new Rect(0.74f, 0.30f, 0.12f, 0.12f) : zoneUv;
            activeOnSlip = demoMode == ActionMode.HoverPen;
            captureProgress = Mathf.Clamp01(normalizedProgress);
            stampSwapBlend = (demoMode is ActionMode.HoverStamp or ActionMode.StampPress) ? 1f : 0f;
            if (demoMode == ActionMode.CursiveSign)
            {
                signatureInkProgress = captureProgress;
                signatureInkDirty = true;
            }
            UpdateToolVisibility();
            EvaluateActionFrame(captureProgress, immediate: true);
        }

        public void ReleaseCaptureLock() => captureLocked = false;

        public void Tick(float dt)
        {
            if (!IsMounted || surfaceRoot == null || !surfaceRoot.gameObject.activeInHierarchy) return;
            if (captureLocked)
            {
                EvaluateActionFrame(captureProgress, immediate: true);
                return;
            }

            idlePhase += dt;
            float wantStamp = (mode is (ActionMode.HoverStamp or ActionMode.StampPress or ActionMode.ManualStamp)) ? 1f : 0f;
            stampSwapBlend = Mathf.MoveTowards(stampSwapBlend, wantStamp, dt * (reducedMotion ? 12f : 5.2f));
            UpdateToolVisibility();

            if (mode is ActionMode.HoverPen or ActionMode.HoverStamp)
            {
                float breathX = reducedMotion ? 0f : Mathf.Sin(idlePhase * 1.45f) * 0.0022f;
                float breathY = reducedMotion ? 0f : Mathf.Cos(idlePhase * 1.15f) * 0.0018f;
                Vector3 desired = targetContactLocal + new Vector3(breathX, breathY, 0f);
                float follow = reducedMotion ? 1f : 1f - Mathf.Exp(-14f * dt);
                currentContactLocal = Vector3.Lerp(currentContactLocal, desired, follow);
                targetLift = mode == ActionMode.HoverStamp ? 0.038f : 0.017f;
                currentLift = Mathf.Lerp(currentLift, targetLift, follow);
                ApplyRigPoseNow(flexPulse: reducedMotion ? 0f : Mathf.Sin(idlePhase * 2.1f) * 0.08f);
                return;
            }

            if (mode == ActionMode.ManualSign)
            {
                DiegeticInkGraphic.SampleSignatureAt(manualSignProgress, out Vector2 sigPt, out bool penDown);
                Vector2 uv = new(activeZoneUv.x + sigPt.x * activeZoneUv.width, activeZoneUv.y + sigPt.y * activeZoneUv.height);
                Vector3 targetPt = UvToSurfaceLocal(uv, onSlip: false);
                float follow = reducedMotion ? 1f : 1f - Mathf.Exp(-22f * dt);
                currentContactLocal = Vector3.Lerp(currentContactLocal, targetPt, follow);
                float wantLift = manualSignPressing ? (penDown ? 0.0008f : 0.009f) : 0.017f;
                currentLift = Mathf.Lerp(currentLift, wantLift, follow);
                float flex = manualSignPressing && penDown ? (0.30f + Mathf.Sin(idlePhase * 22f) * 0.20f) : -0.10f;
                ApplyRigPoseNow(flex);
                return;
            }

            if (mode == ActionMode.ManualStamp)
            {
                Vector2 uv = activeZoneUv.center;
                Vector3 targetPt = UvToSurfaceLocal(uv, onSlip: false);
                float follow = reducedMotion ? 1f : 1f - Mathf.Exp(-18f * dt);
                currentContactLocal = Vector3.Lerp(currentContactLocal, targetPt, follow);
                // Smooth heavy downward press as player holds (0.042m hover -> 0.0004m compressed onto paper)
                float eased = Mathf.SmoothStep(0f, 1f, manualStampCompression);
                currentLift = Mathf.Lerp(0.042f, 0.0004f, eased);
                ApplyRigPoseNow(Mathf.Lerp(0.10f, 0.68f, eased));
                return;
            }

            actionTimer += dt;
            float prog = Mathf.Clamp01(actionTimer / Mathf.Max(0.01f, actionDuration));
            EvaluateActionFrame(prog, immediate: false);

            if (prog >= 1f)
            {
                if (mode == ActionMode.CursiveSign)
                {
                    signatureInkProgress = 1f;
                    signatureInkDirty = true;
                    mode = ActionMode.HoverStamp;
                }
                else if (mode == ActionMode.StampPress)
                {
                    mode = ActionMode.HoverStamp;
                }
                else
                {
                    mode = IsStampTool(activeTool) ? ActionMode.HoverStamp : ActionMode.HoverPen;
                }
            }
        }

        private void EvaluateActionFrame(float prog, bool immediate)
        {
            float flexPulse = 0f;
            switch (mode)
            {
                case ActionMode.CircleZero:
                {
                    var oval = DiegeticInkGraphic.BuildHandDrawnOval(28);
                    Vector2 uvLocal = DiegeticInkGraphic.SamplePolyline(oval, prog);
                    Vector2 uv = new(activeZoneUv.x + uvLocal.x * activeZoneUv.width, activeZoneUv.y + uvLocal.y * activeZoneUv.height);
                    currentContactLocal = UvToSurfaceLocal(uv, onSlip: false);
                    float edgeLift = prog < 0.08f ? (1f - prog / 0.08f) : (prog > 0.90f ? (prog - 0.90f) / 0.10f : 0f);
                    currentLift = Mathf.Lerp(0.0008f, 0.018f, edgeLift);
                    flexPulse = Mathf.Sin(prog * Mathf.PI * 4f) * 0.35f;
                    break;
                }
                case ActionMode.StrikeThrough:
                {
                    var strokes = DiegeticInkGraphic.DoubleStrikeThrough;
                    bool first = prog < 0.50f;
                    float localU = first ? Mathf.Clamp01(prog / 0.48f) : Mathf.Clamp01((prog - 0.52f) / 0.48f);
                    bool lifted = prog >= 0.48f && prog <= 0.52f;
                    Vector2 uvLocal = DiegeticInkGraphic.SamplePolyline(first ? strokes[0].pts : strokes[1].pts, localU);
                    Vector2 uv = new(activeZoneUv.x + uvLocal.x * activeZoneUv.width, activeZoneUv.y + uvLocal.y * activeZoneUv.height);
                    currentContactLocal = UvToSurfaceLocal(uv, activeOnSlip);
                    currentLift = lifted ? 0.014f : 0.0008f;
                    flexPulse = lifted ? -0.10f : 0.40f;
                    break;
                }
                case ActionMode.BoxMark:
                {
                    Vector2 uvLocal = DiegeticInkGraphic.SamplePolyline(DiegeticInkGraphic.BuildHandDrawnBox(), prog);
                    Vector2 uv = new(activeZoneUv.x + uvLocal.x * activeZoneUv.width, activeZoneUv.y + uvLocal.y * activeZoneUv.height);
                    currentContactLocal = UvToSurfaceLocal(uv, activeOnSlip);
                    float edgeLift = prog < 0.08f ? (1f - prog / 0.08f) : (prog > 0.92f ? (prog - 0.92f) / 0.08f : 0f);
                    currentLift = Mathf.Lerp(0.0008f, 0.016f, edgeLift);
                    flexPulse = Mathf.Sin(prog * Mathf.PI * 4f) * 0.32f;
                    break;
                }
                case ActionMode.CheckMark:
                {
                    Vector2 uvLocal = DiegeticInkGraphic.SamplePolyline(DiegeticInkGraphic.HandDrawnCheckmark, prog);
                    Vector2 uv = new(activeZoneUv.x + uvLocal.x * activeZoneUv.width * 0.12f, activeZoneUv.y + uvLocal.y * activeZoneUv.height);
                    currentContactLocal = UvToSurfaceLocal(uv, activeOnSlip);
                    float edgeLift = prog < 0.12f ? (1f - prog / 0.12f) : (prog > 0.88f ? (prog - 0.88f) / 0.12f : 0f);
                    currentLift = Mathf.Lerp(0.0008f, 0.016f, edgeLift);
                    flexPulse = Mathf.Sin(prog * Mathf.PI * 2f) * 0.42f;
                    break;
                }
                case ActionMode.CursiveSign:
                {
                    DiegeticInkGraphic.SampleSignatureAt(prog, out Vector2 sigPt, out bool penDown);
                    Vector2 uv = new(activeZoneUv.x + sigPt.x * activeZoneUv.width, activeZoneUv.y + sigPt.y * activeZoneUv.height);
                    Vector3 targetPt = UvToSurfaceLocal(uv, onSlip: false);
                    currentContactLocal = immediate ? targetPt : Vector3.Lerp(currentContactLocal, targetPt, 0.65f);
                    currentLift = penDown ? 0.0008f : 0.011f;
                    flexPulse = penDown ? (0.28f + Mathf.Sin(prog * 26f) * 0.24f) : -0.15f;
                    if (!Mathf.Approximately(signatureInkProgress, prog))
                    {
                        signatureInkProgress = prog;
                        signatureInkDirty = true;
                    }
                    break;
                }
                case ActionMode.StampPress:
                {
                    Vector2 uv = activeZoneUv.center;
                    currentContactLocal = UvToSurfaceLocal(uv, onSlip: false);
                    // 0..0.28: firm press down; 0.28..0.68: hold firmly on paper; 0.68..1.0: crisp lift off
                    float liftNorm = prog < 0.28f
                        ? 1f - Mathf.SmoothStep(0f, 1f, prog / 0.28f)
                        : (prog < 0.68f ? 0f : Mathf.SmoothStep(0f, 1f, (prog - 0.68f) / 0.32f));
                    currentLift = Mathf.Lerp(0.0005f, 0.044f, liftNorm);
                    flexPulse = prog >= 0.26f && prog <= 0.68f ? 0.55f : 0.1f;
                    break;
                }
                default:
                {
                    Vector2 uv = activeZoneUv.width > 0.001f ? activeZoneUv.center : new Vector2(0.55f, 0.20f);
                    currentContactLocal = UvToSurfaceLocal(uv, activeOnSlip);
                    currentLift = mode == ActionMode.HoverStamp ? 0.036f : 0.018f;
                    break;
                }
            }

            ApplyRigPoseNow(flexPulse);
        }

        private Vector3 UvToSurfaceLocal(Vector2 uv, bool onSlip)
        {
            Transform q = onSlip && slipQuad != null ? slipQuad : f101Quad;
            if (q == null || surfaceRoot == null) return Vector3.zero;
            Vector3 worldPt = q.TransformPoint(new Vector3(uv.x - 0.5f, uv.y - 0.5f, -0.0015f));
            return surfaceRoot.InverseTransformPoint(worldPt);
        }

        private void UpdateToolVisibility()
        {
            bool useStamp = stampSwapBlend > 0.5f;
            if (penInstance != null && penInstance.activeSelf == useStamp)
                penInstance.SetActive(!useStamp);
            if (stampInstance != null && stampInstance.activeSelf != useStamp)
                stampInstance.SetActive(useStamp);
        }

        private void ApplyRigPoseNow(float flexPulse)
        {
            if (!IsMounted || surfaceRoot == null) return;

            // Paper outward normal toward Minh's eyes is -surfaceRoot.forward (-Z local on worldRoot!).
            Vector3 localOut = Vector3.back; // -Z local points toward Minh's eyes
            Vector3 contactPt = currentContactLocal + localOut * currentLift;

            // Somatic AS-05 firewall hand tremor (subtle physiological tension on Branch C; strictly 0 in ReducedMotion!)
            if (!reducedMotion && !captureLocked && somaticTremor01 > 0.01f)
            {
                float amp = Mathf.Lerp(0.0004f, 0.0022f, somaticTremor01);
                float tx = (Mathf.Sin(idlePhase * 29.3f) * 0.6f + Mathf.Sin(idlePhase * 47.1f) * 0.4f) * amp;
                float ty = (Mathf.Cos(idlePhase * 34.7f) * 0.6f + Mathf.Cos(idlePhase * 53.9f) * 0.4f) * amp;
                contactPt += new Vector3(tx, ty, 0f);
            }

            // Smooth dip during pen <-> stamp tool swap (0.5 = lowest point off bottom edge)
            float swapDip = Mathf.Sin(stampSwapBlend * Mathf.PI) * 0.10f;
            contactPt += new Vector3(swapDip * 0.45f, -swapDip, 0f);

            // Smooth drop down-right when player lowers the clipboard to glance at Room 101 ([RMB]/[V])
            if (peekBlend01 > 0.001f)
                contactPt += new Vector3(0.06f * peekBlend01, -0.22f * peekBlend01, -0.04f * peekBlend01);

            // Velocity-coupled forearm pronation during cursive strokes / circling / stamping!
            Vector3 delta = currentContactLocal - prevContactLocal;
            prevContactLocal = currentContactLocal;
            float targetPron = reducedMotion || captureLocked ? 0f : Mathf.Clamp(-delta.x * 1650f, -13f, 13f);
            smoothedStrokePronation = Mathf.Lerp(smoothedStrokePronation, targetPron, 0.28f);
            float stagger = reducedMotion || captureLocked ? 0f : idlePhase;

            bool useStamp = stampSwapBlend > 0.5f;
            if (!useStamp)
            {
                Vector3 barrelDir = (localOut * .67f + Vector3.right * .67f + Vector3.up * .32f).normalized;
                penInstance.transform.localPosition = contactPt;
                penInstance.transform.localRotation = Quaternion.LookRotation(penBodyFacesBack ? -barrelDir : barrelDir, Vector3.up);

                // 2) Minh's MPFB2 Right Hand cradling the pen barrel cleanly in the anatomical thumb-index web!
                Vector3 gripPt = contactPt + barrelDir * 0.030f;
                Vector3 handForward = (-localOut * 0.24f + Vector3.left * 0.64f + Vector3.up * 0.73f).normalized;
                Vector3 handUp = (localOut * 0.70f + Vector3.right * 0.50f + Vector3.up * 0.51f).normalized;
                Quaternion handBasis = Quaternion.LookRotation(handForward, handUp);
                float handScale = 0.72f;
                Vector3 tripodPocketLocal = new Vector3(-0.022f, -0.016f, 0.080f) * handScale;
                Vector3 wristLocal = gripPt - handBasis * tripodPocketLocal;

                handInstance.transform.localScale = Vector3.one * handScale;
                handInstance.transform.localPosition = wristLocal;
                handInstance.transform.localRotation = handBasis * Quaternion.Euler(0f, 180f, 0f);
                handRig.ApplyPose(MinhHandPose.TripodPen, flexPulse, smoothedStrokePronation, stagger);
                SeatWritingGrip(gripPt);
            }
            else
            {
                // 1) Rubber Stamp: origin = center of red rubber face, wooden handle rises along local +Y!
                Quaternion stampRot = Quaternion.FromToRotation(Vector3.up, localOut) * Quaternion.Euler(0f, 8f, 0f);
                stampInstance.transform.localPosition = contactPt;
                stampInstance.transform.localRotation = stampRot;

                // 2) Minh's MPFB2 Right Hand gripping the bulbous turned wooden knob from lower-right!
                Vector3 knobPt = contactPt + localOut * 0.066f;
                Vector3 handForward = (-localOut * 0.34f + Vector3.left * 0.68f + Vector3.up * 0.65f).normalized;
                Vector3 handUp = (localOut * 0.66f + Vector3.right * 0.44f + Vector3.up * 0.61f).normalized;
                Quaternion handBasis = Quaternion.LookRotation(handForward, handUp);
                float handScale = 0.74f;
                Vector3 knobPocketLocal = new Vector3(-0.014f, -0.024f, 0.092f) * handScale;

                handInstance.transform.localScale = Vector3.one * handScale;
                handInstance.transform.localPosition = knobPt - handBasis * knobPocketLocal;
                handInstance.transform.localRotation = handBasis * Quaternion.Euler(0f, 180f, 0f);
                handRig.ApplyPose(MinhHandPose.RubberStamp, flexPulse, smoothedStrokePronation * 0.5f, stagger);
            }

            // 3) Minh's MPFB2 Left Hand (with 03:14 steel wristwatch) gripping the lower-left wooden edge of the F101 clipboard!
            if (leftHandInstance != null && leftHandRig != null && leftHandRig.IsValid)
            {
                const float leftScale = 0.72f;
                float breathY = reducedMotion || captureLocked ? 0f : Mathf.Sin(idlePhase * 1.95f) * 0.0014f;
                float tremAmp = (!reducedMotion && !captureLocked) ? somaticTremor01 * 0.0016f : 0f;
                Vector3 leftTrem = new(
                    Mathf.Sin(idlePhase * 31.7f) * tremAmp,
                    Mathf.Cos(idlePhase * 27.4f) * tremAmp + breathY,
                    0f);

                // Left edge of An02_WoodenClipboardBack sits at x = -0.267; thumb rests cleanly on outer wooden/margin rim
                Vector3 leftWrist = new Vector3(-0.304f, -0.052f, 0.020f) + leftTrem;
                Vector3 leftFwd = (Vector3.up * 0.78f + Vector3.right * 0.48f + localOut * 0.16f).normalized;
                Vector3 leftUp = (localOut * 0.64f + Vector3.left * 0.74f - Vector3.up * 0.14f).normalized;
                Quaternion leftRot = Quaternion.LookRotation(leftFwd, leftUp) * Quaternion.Euler(0f, 180f, 0f);

                leftHandInstance.transform.localScale = Vector3.one * leftScale;
                leftHandInstance.transform.localPosition = leftWrist;
                leftHandInstance.transform.localRotation = leftRot;
                float leftPulse = (reducedMotion || captureLocked ? 0f : Mathf.Sin(idlePhase * 2.1f + 0.7f) * 0.08f) + somaticTremor01 * 0.35f;
                leftHandRig.ApplyPose(MinhHandPose.LedgerGrip, leftPulse, -8f - somaticTremor01 * 4f, stagger + 0.35f);
            }
        }

        // Pose first, then locate the barrel between the moving finger pads. A fixed
        // wrist offset let the nib part company with the grip during pronation.
        private void SeatWritingGrip(Vector3 gripLocal)
        {
            var index = handRig.Index;
            var thumb = handRig.Thumb;
            if (!index[1] || !index[2] || !thumb[0] || !thumb[2]) return;
            Vector3 pad = index[2].position + (index[2].position - index[1].position) * .48f;
            Vector3 across = surfaceRoot.TransformDirection(new Vector3(.50f, -.79f, -.34f).normalized);
            Vector3 pinch = pad + across * .0095f;
            Vector3 desired = pinch + across * .0105f;
            Vector3 thumbAxis = thumb[2].position - thumb[0].position;
            Vector3 delta = desired - thumb[0].position;
            if (thumbAxis.sqrMagnitude > .00001f && delta.sqrMagnitude > .00001f)
            {
                var opposition = Quaternion.FromToRotation(thumbAxis, delta);
                thumb[0].rotation = Quaternion.RotateTowards(Quaternion.identity, opposition, 42f) * thumb[0].rotation;
            }
            handInstance.transform.position += surfaceRoot.TransformPoint(gripLocal) - pinch;
        }

        private void OnDestroy()
        {
            if (jacketExtension != null) Destroy(jacketExtension);
            if (leftJacketExtension != null) Destroy(leftJacketExtension);
            if (handInstance != null) Destroy(handInstance);
            if (leftHandInstance != null) Destroy(leftHandInstance);
            if (penInstance != null) Destroy(penInstance);
            if (stampInstance != null) Destroy(stampInstance);
        }
    }
}
