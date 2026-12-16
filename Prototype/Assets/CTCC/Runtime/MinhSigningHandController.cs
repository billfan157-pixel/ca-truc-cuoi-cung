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
        PhoneHold,
        PaperBrace,
        // Biomechanical grasp extensions for held tools & close-range world interactions
        CassetteCradle,
        DoorLeverWrap,
        IndexPoint,
        KnuckleKnock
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

        private readonly Vector3[] distal = new Vector3[5];
        private readonly Vector3[] palmarLocal = new Vector3[5];
        private static readonly float[] BasePadRadius = { 0.0102f, 0.0062f, 0.0066f, 0.0058f, 0.0052f };

        // Live post-wrist chirality-invariant anatomical palm basis (updated every ApplyBlendedPose, 0 allocs).
        internal Vector3 PalmFwd { get; private set; }
        internal Vector3 PalmUp { get; private set; }
        internal Vector3 RadialDir { get; private set; }
        internal Vector3 FlexAxis { get; private set; }
        internal Vector3 SplayAxis { get; private set; }
        internal Vector3 ThumbPronateAxis { get; private set; }

        public bool IsValid => Hand && Complete(Thumb) && Complete(Index) && Complete(Middle) && Complete(Ring) && Complete(Pinky);
        private static bool Complete(Transform[] chain) => chain[0] && chain[1] && chain[2];

        // MPFB hand, metres at unit scale. Sampled centres of the five distal pads
        // in the bind pose, stored in bone space so the DIP rotation is not lost.
        private void BindPad(int digit, Vector3 offset, Vector3 palmarRootDir)
        {
            if (IsLeftHand)
            {
                offset.x = -offset.x;
                palmarRootDir.x = -palmarRootDir.x;
            }
            var end = Chain(digit)[2];
            distal[digit] = end.InverseTransformVector(Root.TransformVector(offset));
            palmarLocal[digit] = end.InverseTransformDirection(Root.TransformDirection(palmarRootDir.normalized)).normalized;
        }

        internal Transform[] Chain(int digit) => digit switch
        {
            0 => Thumb, 1 => Index, 2 => Middle, 3 => Ring, _ => Pinky
        };

        internal Quaternion[] Rest(int digit) => digit switch
        {
            0 => ThumbRest, 1 => IndexRest, 2 => MiddleRest, 3 => RingRest, _ => PinkyRest
        };

        internal Vector3 Pad(int digit) => Chain(digit)[2].TransformPoint(distal[digit]);

        internal Vector3 PalmarDir(int digit) => Chain(digit)[2].TransformDirection(palmarLocal[digit]).normalized;

        internal float PadRadius(int digit) =>
            BasePadRadius[Mathf.Clamp(digit, 0, 4)] * (Root != null ? Root.lossyScale.x : 1f);

        internal Vector3 PurlicueWorld =>
            Vector3.Lerp(Thumb[1].position, Index[0].position, 0.48f) - PalmUp * (0.006f * (Root != null ? Root.lossyScale.x : 1f));

        internal Vector3 PalmCenterWorld =>
            Vector3.Lerp(Hand.position, (Index[0].position + Middle[0].position + Ring[0].position + Pinky[0].position) * 0.25f, 0.58f)
            - PalmUp * (0.012f * (Root != null ? Root.lossyScale.x : 1f));

        internal void Contact(int digit, Vector3 target, Vector3 hint, float weight = 1, float limit = 65)
        {
            var chain = Chain(digit);
            HandKinematics.Pad(chain[0], chain[1], Pad(digit), target, hint, weight, limit);
        }

        internal void Wrap(int digit, Vector3 targetPad, Vector3 surfaceOutwardNormal,
            float weight = 1f, float maxSplayDeg = 16f, float padPitchBiasDeg = 0f)
        {
            HandKinematics.WrapFinger(this, digit, targetPad, surfaceOutwardNormal, weight, maxSplayDeg, padPitchBiasDeg);
        }

        // The planar wrap respects the finger hinges. Correct its remaining lateral
        // error about the existing knuckle arch, keeping the authored distal curl.
        internal void SeatFinger(int digit, Vector3 target, Vector3 outward, float weight, float pitch = 0)
        {
            if (weight <= .0001f) return;
            Wrap(digit, target, outward, weight, 17f, pitch);
            var chain = Chain(digit);
            if ((Pad(digit) - target).sqrMagnitude < .00035f * .00035f) return;
            Vector3 ray = target - chain[0].position;
            Vector3 arch = Vector3.ProjectOnPlane(chain[1].position - chain[0].position, ray);
            Contact(digit, target, arch.sqrMagnitude > .000001f ? arch : outward, weight, 30);
        }

        // Thumb opposition can exhaust the CMC rotation budget in a strongly
        // curled starting pose. Finish on the same side of the arch, without
        // changing link lengths or snapping a partially open thumb into place.
        internal void SeatThumb(Vector3 goal, Vector3 outward, Vector3 pole, float weight, float curl)
        {
            if (weight <= 0) return;
            WrapThumb(goal, outward, pole, weight, curl, 104);
            if ((Pad(0) - goal).sqrMagnitude > .0003f * .0003f)
                Contact(0, goal, pole, weight, 54);
        }

        internal void WrapThumb(Vector3 targetPad, Vector3 surfaceOutwardNormal, Vector3 archPoleHint,
            float weight = 1f, float ipCurlDeg = 22f, float limitDeg = 92f)
        {
            HandKinematics.WrapThumb(this, targetPad, surfaceOutwardNormal, archPoleHint, weight, ipCurlDeg, limitDeg);
        }

        internal void Plant(Vector3 plane, Vector3 normal, float weight)
        {
            if (weight <= 0f) return;
            for (int i = 0; i < 5; ++i)
            {
                Vector3 pad = Pad(i);
                float clearance = (i == 0 ? .0110f : i == 4 ? .0076f : .0092f) * Root.lossyScale.x;
                float lift = clearance - Vector3.Dot(pad - plane, normal);
                Vector3 target = pad + normal * lift;
                if (i == 0)
                    WrapThumb(target, normal, normal + (Thumb[0].position - Index[0].position).normalized * 0.6f, weight, ipCurlDeg: 14f, limitDeg: 58f);
                else
                    Wrap(i, target, normal, weight, maxSplayDeg: 14f, padPitchBiasDeg: -10f);
            }
        }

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
            if (rig.IsValid)
            {
                rig.BindPad(0, new Vector3(.010f, -.011f, -.020f), new Vector3(-.60f, -.78f, -.16f));
                rig.BindPad(1, new Vector3(.002f, -.010f, -.018f), new Vector3(0f, -.94f, -.34f));
                rig.BindPad(2, new Vector3(-.001f, -.007f, -.015f), new Vector3(0f, -.94f, -.34f));
                rig.BindPad(3, new Vector3(-.005f, -.009f, -.016f), new Vector3(0f, -.94f, -.34f));
                rig.BindPad(4, new Vector3(-.005f, -.009f, -.014f), new Vector3(0f, -.94f, -.34f));
                rig.RefreshLivePalmFrame();
            }
            return rig;
        }

        internal void RefreshLivePalmFrame()
        {
            if (!IsValid) return;
            Vector3 fwd = (Middle[0].position - Hand.position).normalized;
            if (fwd.sqrMagnitude < 0.25f) fwd = -Root.forward;
            Vector3 rad = (Index[0].position - Pinky[0].position).normalized;
            if (rad.sqrMagnitude < 0.25f) rad = IsLeftHand ? -Root.right : Root.right;
            Vector3 up = Vector3.Cross(fwd, -rad).normalized;
            if (Vector3.Dot(up, Root.up) < 0f) up = -up;
            rad = Vector3.Cross(up, fwd).normalized;
            if (Vector3.Dot(rad, Index[0].position - Pinky[0].position) < 0f) rad = -rad;
            PalmFwd = fwd;
            PalmUp = up;
            RadialDir = rad;
            FlexAxis = Vector3.Cross(fwd, -up).normalized;
            SplayAxis = Vector3.Cross(rad, fwd).normalized;
            ThumbPronateAxis = Vector3.Cross(up, rad).normalized;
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
                    // Authentic dynamic tripod grasp: thumb & index arch around barrel, middle cradles beneath,
                    // ring & pinky tuck naturally as the ulnar glide base on paper!
                    return new PoseAngles
                    {
                        WristPitch = -6f + flexPulse * 3.8f, WristYaw = -4f,
                        ThFlex1 = 22f + flexPulse * 3.5f, ThAdd1 = 34f, ThPro1 = 44f, ThFlex2 = 16f + flexPulse * 2.5f, ThFlex3 = 18f,
                        IdxMcp = 38f + flexPulse * 7f, IdxPip = 48f + flexPulse * 6f, IdxDip = 28f, IdxSplay = -5f,
                        MidMcp = 52f + flexPulse * 4f, MidPip = 60f, MidDip = 36f, MidSplay = 1f,
                        RngMcp = 66f, RngPip = 76f, RngDip = 46f, RngSplay = 4f,
                        PnkMcp = 74f, PnkPip = 82f, PnkDip = 50f, PnkSplay = 6f
                    };
                case MinhHandPose.RubberStamp:
                    // 5-finger spherical/bulb envelopment around the turned wooden hospital stamp knob & narrow waist!
                    return new PoseAngles
                    {
                        WristPitch = -10f - flexPulse * 3f, WristYaw = 3f,
                        ThFlex1 = 26f + flexPulse * 3f, ThAdd1 = 36f, ThPro1 = 46f, ThFlex2 = 20f, ThFlex3 = 22f,
                        IdxMcp = 44f + flexPulse * 6f, IdxPip = 58f + flexPulse * 4f, IdxDip = 42f, IdxSplay = -8f,
                        MidMcp = 48f + flexPulse * 5f, MidPip = 64f + flexPulse * 4f, MidDip = 44f, MidSplay = 0f,
                        RngMcp = 58f + flexPulse * 4f, RngPip = 74f, RngDip = 50f, RngSplay = 4f,
                        PnkMcp = 66f + flexPulse * 4f, PnkPip = 80f, PnkDip = 54f, PnkSplay = 6f
                    };
                case MinhHandPose.KeyPinch:
                    // True Feix #16 lateral key pinch: thumb pad clamps bow down onto curled radial side of index finger,
                    // while middle/ring/pinky close solidly into a compact supporting fist beneath!
                    return new PoseAngles
                    {
                        WristPitch = -4f + flexPulse * 2.5f, WristYaw = -2f,
                        ThFlex1 = 22f + flexPulse * 4f, ThAdd1 = 38f + flexPulse * 4f, ThPro1 = 44f, ThFlex2 = 16f + flexPulse * 4f, ThFlex3 = 22f + flexPulse * 4f,
                        IdxMcp = 58f + flexPulse * 5f, IdxPip = 82f + flexPulse * 5f, IdxDip = 52f, IdxSplay = -3f,
                        MidMcp = 70f + flexPulse * 4f, MidPip = 88f, MidDip = 56f, MidSplay = 1f,
                        RngMcp = 76f + flexPulse * 3f, RngPip = 92f, RngDip = 58f, RngSplay = 3f,
                        PnkMcp = 80f + flexPulse * 3f, PnkPip = 94f, PnkDip = 60f, PnkSplay = 5f
                    };
                case MinhHandPose.CassetteCradle:
                    // 5-finger precision-edge cradle for 100x64x14mm cassette: thumb front-right, index wraps top edge,
                    // middle/ring brace rear shell, pinky cups lower-right corner!
                    return new PoseAngles
                    {
                        WristPitch = -6f + flexPulse * 2f, WristYaw = -2f,
                        ThFlex1 = 18f + flexPulse * 3f, ThAdd1 = 26f, ThPro1 = 34f, ThFlex2 = 12f, ThFlex3 = 16f,
                        IdxMcp = 36f + flexPulse * 4f, IdxPip = 72f, IdxDip = 48f, IdxSplay = -10f,
                        MidMcp = 32f + flexPulse * 3f, MidPip = 46f, MidDip = 30f, MidSplay = -1f,
                        RngMcp = 38f, RngPip = 52f, RngDip = 34f, RngSplay = 3f,
                        PnkMcp = 46f, PnkPip = 68f, PnkDip = 44f, PnkSplay = 8f
                    };
                case MinhHandPose.DoorLeverWrap:
                    // Full cylindrical power-hook wrap around a 20mm hospital door lever / rail bar!
                    return new PoseAngles
                    {
                        WristPitch = -8f + flexPulse * 5f, WristYaw = 0f,
                        ThFlex1 = 24f + flexPulse * 4f, ThAdd1 = 36f, ThPro1 = 44f, ThFlex2 = 18f, ThFlex3 = 24f,
                        IdxMcp = 48f + flexPulse * 6f, IdxPip = 84f + flexPulse * 4f, IdxDip = 52f, IdxSplay = -4f,
                        MidMcp = 52f + flexPulse * 6f, MidPip = 88f + flexPulse * 4f, MidDip = 54f, MidSplay = 0f,
                        RngMcp = 56f + flexPulse * 5f, RngPip = 90f, RngDip = 56f, RngSplay = 3f,
                        PnkMcp = 60f + flexPulse * 5f, PnkPip = 92f, PnkDip = 56f, PnkSplay = 6f
                    };
                case MinhHandPose.IndexPoint:
                    // Crisp tactile index finger press for 1987 Bakelite light switches & fan regulators!
                    return new PoseAngles
                    {
                        WristPitch = -6f + flexPulse * 4f, WristYaw = 0f,
                        ThFlex1 = 24f, ThAdd1 = 34f, ThPro1 = 40f, ThFlex2 = 18f, ThFlex3 = 18f,
                        IdxMcp = 8f + flexPulse * 8f, IdxPip = 14f + flexPulse * 6f, IdxDip = 10f, IdxSplay = -2f,
                        MidMcp = 68f, MidPip = 86f, MidDip = 54f, MidSplay = 2f,
                        RngMcp = 74f, RngPip = 90f, RngDip = 56f, RngSplay = 4f,
                        PnkMcp = 78f, PnkPip = 92f, PnkDip = 58f, PnkSplay = 6f
                    };
                case MinhHandPose.KnuckleKnock:
                    // Natural relaxed fist with prominent dorsal index/middle PIP knuckles for knocking on reception glass!
                    return new PoseAngles
                    {
                        WristPitch = -14f + flexPulse * 12f, WristYaw = 4f,
                        ThFlex1 = 22f, ThAdd1 = 32f, ThPro1 = 38f, ThFlex2 = 22f, ThFlex3 = 24f,
                        IdxMcp = 74f, IdxPip = 94f, IdxDip = 60f, IdxSplay = -2f,
                        MidMcp = 78f, MidPip = 96f, MidDip = 62f, MidSplay = 0f,
                        RngMcp = 80f, RngPip = 96f, RngDip = 62f, RngSplay = 2f,
                        PnkMcp = 82f, PnkPip = 96f, PnkDip = 62f, PnkSplay = 4f
                    };
                case MinhHandPose.LedgerGrip:
                    // Thumb pad anchors smoothly over the open ledger paper margin; 4 fingers curl solidly underneath cover!
                    return new PoseAngles
                    {
                        WristPitch = -8f + flexPulse * 3.0f, WristYaw = -3f,
                        ThFlex1 = 12f + flexPulse * 3.5f, ThAdd1 = 22f + flexPulse * 2.5f, ThPro1 = 28f, ThFlex2 = 12f + flexPulse * 2.5f, ThFlex3 = 16f,
                        IdxMcp = 38f + flexPulse * 6f, IdxPip = 52f + flexPulse * 5f, IdxDip = 32f, IdxSplay = -5f,
                        MidMcp = 44f + flexPulse * 5f, MidPip = 58f + flexPulse * 4f, MidDip = 36f, MidSplay = -1f,
                        RngMcp = 48f + flexPulse * 5f, RngPip = 62f + flexPulse * 4f, RngDip = 38f, RngSplay = 3f,
                        PnkMcp = 52f + flexPulse * 4f, PnkPip = 66f + flexPulse * 3f, PnkDip = 40f, PnkSplay = 6f
                    };
                case MinhHandPose.PaperBrace:
                    // Natural relaxed arched hand steadying clipboard margin (zero stiff mannequin splay!)
                    return new PoseAngles
                    {
                        WristPitch = -14f, WristYaw = 3f,
                        ThFlex1 = 4f, ThAdd1 = 4f, ThPro1 = 16f, ThFlex2 = 10f, ThFlex3 = 14f,
                        IdxMcp = 22f, IdxPip = 26f + 4f * flexPulse, IdxDip = 16f, IdxSplay = -5f,
                        MidMcp = 26f, MidPip = 30f + 4f * flexPulse, MidDip = 18f, MidSplay = -1f,
                        RngMcp = 30f, RngPip = 34f + 3f * flexPulse, RngDip = 20f, RngSplay = 3f,
                        PnkMcp = 34f, PnkPip = 38f + 3f * flexPulse, PnkDip = 22f, PnkSplay = 6f
                    };
                case MinhHandPose.CounterBrace:
                    // Weight-bearing palm-heel brace on glazed ceramic counter lip:
                    // NEGATIVE WristPitch = true anatomical DORSIFLEXION (back of hand angled UP, palm flat on counter, fingers gripping edge)!
                    return new PoseAngles
                    {
                        WristPitch = -34f - flexPulse * 4.5f, WristYaw = 5f,
                        ThFlex1 = 8f + flexPulse * 4.0f, ThAdd1 = 6f, ThPro1 = 14f, ThFlex2 = 12f + flexPulse * 3.5f, ThFlex3 = 12f,
                        IdxMcp = 4f, IdxPip = 10f + flexPulse * 4f, IdxDip = 8f, IdxSplay = -7f,
                        MidMcp = 6f, MidPip = 12f + flexPulse * 4f, MidDip = 9f, MidSplay = -1f,
                        RngMcp = 8f, RngPip = 14f + flexPulse * 4f, RngDip = 10f, RngSplay = 4f,
                        PnkMcp = 10f, PnkPip = 16f + flexPulse * 4f, PnkDip = 11f, PnkSplay = 8f
                    };
                case MinhHandPose.RelaxedLower:
                    return new PoseAngles
                    {
                        WristPitch = -6f, WristYaw = 0f,
                        ThFlex1 = 10f, ThAdd1 = 12f, ThPro1 = 14f, ThFlex2 = 10f, ThFlex3 = 10f,
                        IdxMcp = 22f, IdxPip = 26f, IdxDip = 14f, IdxSplay = -3f,
                        MidMcp = 28f, MidPip = 32f, MidDip = 18f, MidSplay = 0f,
                        RngMcp = 34f, RngPip = 38f, RngDip = 22f, RngSplay = 3f,
                        PnkMcp = 40f, PnkPip = 44f, PnkDip = 24f, PnkSplay = 6f
                    };
                case MinhHandPose.PhoneHold:
                    // True one-handed bar-phone wrap: palm cradles right rear chassis, 3 fingers span back & wrap snugly
                    // around left bezel (PIP ~76-84 deg, DIP ~40-46 deg), pinky cups bottom chin, thumb arches freely over keypad!
                    return new PoseAngles
                    {
                        WristPitch = -6f, WristYaw = 3f,
                        ThFlex1 = 22f + flexPulse * 4f, ThAdd1 = 30f, ThPro1 = 42f, ThFlex2 = 16f + flexPulse * 6f, ThFlex3 = 24f + flexPulse * 8f,
                        IdxMcp = 14f, IdxPip = 74f, IdxDip = 42f, IdxSplay = -6f,
                        MidMcp = 16f, MidPip = 80f, MidDip = 44f, MidSplay = 0f,
                        RngMcp = 20f, RngPip = 82f, RngDip = 46f, RngSplay = 3f,
                        PnkMcp = 34f, PnkPip = 82f, PnkDip = 46f, PnkSplay = 9f
                    };
                default: // PaperHold
                    return new PoseAngles
                    {
                        WristPitch = -6f, WristYaw = -3f,
                        ThFlex1 = 14f + flexPulse * 3f, ThAdd1 = 26f, ThPro1 = 34f, ThFlex2 = 12f + flexPulse * 2f, ThFlex3 = 12f,
                        IdxMcp = 30f + flexPulse * 4f, IdxPip = 36f, IdxDip = 22f, IdxSplay = -5f,
                        MidMcp = 36f + flexPulse * 3f, MidPip = 42f, MidDip = 26f, MidSplay = 0f,
                        RngMcp = 48f, RngPip = 56f, RngDip = 34f, RngSplay = 4f,
                        PnkMcp = 58f, PnkPip = 66f, PnkDip = 40f, PnkSplay = 7f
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
            var restPalm = Hand.rotation;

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

            // Rotate the finger axes with the wrist. Splay at the MCP also rotates
            // the hinge of the following joints, especially when the palm is planted.
            Quaternion wristDelta = Hand.rotation * Quaternion.Inverse(restPalm);
            PalmFwd = (wristDelta * palmFwd).normalized;
            PalmUp = (wristDelta * palmUp).normalized;
            RadialDir = (wristDelta * radialDir).normalized;
            flexAxis = (wristDelta * flexAxis).normalized;
            pinkySplayAxis = (wristDelta * pinkySplayAxis).normalized;
            thumbPronateAxis = (wristDelta * thumbPronateAxis).normalized;
            FlexAxis = flexAxis;
            SplayAxis = pinkySplayAxis;
            ThumbPronateAxis = thumbPronateAxis;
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
        /// Oppose the thumb after posing the palm. Returns the actual residual in metres.
        /// </summary>
        public float ReachThumb(Vector3 worldTarget, float weight)
        {
            Transform t1 = Thumb[0], t2 = Thumb[1], t3 = Thumb[2];
            if (!IsValid || t1 == null || t2 == null || t3 == null) return float.MaxValue;
            weight = Mathf.Clamp01(weight);
            if (weight <= 0.001f) return float.MaxValue;

            // Use a stable bend plane on the thumb side, including near full extension.
            Vector3 pole = (t1.position - Hand.position).normalized +
                (Index[0].position - Pinky[0].position).normalized * .45f;
            WrapThumb(worldTarget, Vector3.zero, pole, weight, ipCurlDeg: 22f, limitDeg: 84f);
            return Vector3.Distance(Pad(0), worldTarget);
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
            flexAxis = Quaternion.AngleAxis(splayYaw, pinkySplayAxis) * flexAxis;
            if (chain[1] != null)
                ApplyWorldDelta(chain[1], rest[1], Quaternion.AngleAxis(pipFlex, flexAxis));
            if (chain[2] != null)
                ApplyWorldDelta(chain[2], rest[2], Quaternion.AngleAxis(dipFlex, flexAxis));
        }

        internal static void ApplyWorldDeltaDirect(Transform bone, Quaternion restLocal, Quaternion worldDelta) =>
            ApplyWorldDelta(bone, restLocal, worldDelta);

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
    public sealed partial class MinhSigningHandController : MonoBehaviour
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

            // Initial pose for the CH06 comparison. SetDeskMode positions both hands at reception.
            currentContactLocal = new Vector3(0.185f, -0.025f, -0.002f);
            targetContactLocal = currentContactLocal;
            ApplyToolAppearance(SigningTool.BluePen);
            ApplyRigPoseNow(flexPulse: 0f);
            ContinueJacketToElbow(handInstance, handRig, surfaceRoot.TransformDirection(.30f, -.46f, -.84f), ref jacketExtension);
            if (leftHandInstance != null && leftHandRig != null && leftHandRig.IsValid)
                ContinueJacketToElbow(leftHandInstance, leftHandRig, surfaceRoot.TransformDirection(-.30f, -.46f, -.84f), ref leftJacketExtension);
        }

        // The imported FP mesh ends at the elbow. When the pen follows the top
        // of a page the cut edge can enter the frame. Match its actual cloth
        // ring once, then turn the upper sleeve back towards the shoulder.
        internal static void ContinueJacketToElbow(GameObject instance, MinhHandRig rig, Vector3 shoulderWorld, ref Mesh outMesh,
            float length = .62f)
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
                Vector3 shoulder = root.InverseTransformDirection(shoulderWorld).normalized;
                for (int row = 0; row <= bands; ++row)
                {
                    float s = row / (float)bands;
                    Vector3 tangent = Vector3.Lerp(axis, shoulder, s).normalized;
                    Vector3 mid = center + length * (axis * s + .5f * s * s * (shoulder - axis));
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
            if (atDesk || activeTool == tool) return;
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
            if (mode != ActionMode.ManualSign)
            {
                DiegeticInkGraphic.SampleSignatureAt(progress01, out var first, out _);
                prevContactLocal = UvToSurfaceLocal(signZoneUv.min + Vector2.Scale(first, signZoneUv.size), false);
                smoothedStrokePronation = 0f;
            }
            manualSignProgress = Mathf.Clamp01(progress01);
            manualSignPressing = pressing;
            mode = ActionMode.ManualSign;
            stampSwapBlend = 0f;
            if (!atDesk && activeTool != SigningTool.BluePen)
            {
                activeTool = SigningTool.BluePen;
                ApplyToolAppearance(activeTool);
            }
            if (!Mathf.Approximately(signatureInkProgress, manualSignProgress))
            {
                signatureInkProgress = manualSignProgress;
                signatureInkDirty = true;
            }
            if (atDesk) TickCounter(0);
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
            if (atDesk) { TickCounter(dt); return; }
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
                    var oval = OvalPath;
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
                    Vector2 uvLocal = DiegeticInkGraphic.SamplePolyline(BoxPath, prog);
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
            Vector3 worldPt = q.TransformPoint(new Vector3(uv.x - .5f, uv.y - .5f, atDesk ? 0f : -.0015f));
            return surfaceRoot.InverseTransformPoint(worldPt);
        }

        private void UpdateToolVisibility()
        {
            if (atDesk) return;
            bool useStamp = stampSwapBlend > 0.5f;
            if (penInstance != null && penInstance.activeSelf == useStamp)
                penInstance.SetActive(!useStamp);
            if (stampInstance != null && stampInstance.activeSelf != useStamp)
                stampInstance.SetActive(useStamp);
        }

        private void ApplyRigPoseNow(float flexPulse)
        {
            if (!IsMounted || surfaceRoot == null) return;

            if (atDesk) { PoseDeskTool(currentContactLocal + Vector3.back * currentLift, PenRotation, flexPulse); return; }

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
            float targetPron = reducedMotion || captureLocked ? 0f : Mathf.Clamp(-delta.x * 27.5f / Mathf.Max(Time.deltaTime, .001f), -13f, 13f);
            smoothedStrokePronation = reducedMotion || captureLocked ? 0f :
                Mathf.Lerp(smoothedStrokePronation, targetPron, 1f - Mathf.Exp(-19.7f * Time.deltaTime));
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
                SeatWritingGrip(gripPt, barrelDir);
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
                leftHandRig.ApplyPose(MinhHandPose.LedgerGrip, leftPulse, -8f - somaticTremor01 * 4f, reducedMotion || captureLocked ? 0 : stagger + 0.35f);
            }
        }

        // Pose first, then locate the barrel between the moving finger pads. A fixed
        // wrist offset let the nib part company with the grip during pronation.
        private void SeatWritingGrip(Vector3 gripLocal, Vector3 barrelDir)
        {
            if (!handRig.IsValid) return;
            var center = surfaceRoot.TransformPoint(gripLocal);
            var shaft = surfaceRoot.TransformDirection(barrelDir);
            var across = Vector3.ProjectOnPlane(surfaceRoot.TransformDirection(.50f, -.79f, -.34f), shaft).normalized;
            var support = Vector3.Cross(shaft, across).normalized;
            if (Vector3.Dot(support, handRig.Middle[0].position - center) < 0) support = -support;
            Vector3 indexGoal = center - across * .0095f;
            handRig.Root.position += indexGoal - handRig.Pad(1);
            handRig.Wrap(1, indexGoal, -across, 1f, 16f, padPitchBiasDeg: 8f);
            handRig.WrapThumb(center + across * .0095f + shaft * .006f, across, -surfaceRoot.up + across * 0.4f, 1f, ipCurlDeg: 22f, limitDeg: 92f);
            handRig.Wrap(2, center + support * .011f + shaft * .010f, support, 1f, 14f, padPitchBiasDeg: 6f);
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
