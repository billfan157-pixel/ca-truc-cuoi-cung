using UnityEngine;

namespace CTCC
{
    // All targets are world-space points. Work from the authored pose each frame.
    internal static class HandKinematics
    {
        // Minimum-jerk transport with zero velocity and acceleration at both contacts.
        internal static float Reach(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (10f + t * (-15f + 6f * t));
        }

        internal static float Aperture(float t) =>
            Reach(t / .62f) * (1f - Reach((t - .62f) / .38f));

        // Exact critically damped response to a constant target over dt.
        internal static void Track(ref Vector2 pos, ref Vector2 velocity, Vector2 target, float dt)
        {
            const float rate = 13f;
            float decay = Mathf.Exp(-rate * dt);
            Vector2 x = pos - target, c = velocity + rate * x;
            pos = target + (x + c * dt) * decay;
            velocity = (velocity - rate * dt * c) * decay;
        }

        private static Vector3 Pole(Vector3 axis, Vector3 hint, Vector3 fallback)
        {
            var projected = Vector3.ProjectOnPlane(hint, axis);
            if (projected.sqrMagnitude < 1e-8f)
                projected = Vector3.ProjectOnPlane(fallback, axis);
            if (projected.sqrMagnitude < 1e-8f)
                projected = Vector3.Cross(axis, Mathf.Abs(axis.y) < .85f ? Vector3.up : Vector3.right);
            return projected.normalized;
        }

        // Solve the elbow on the circle at the intersection of two fixed-length links.
        // Clamp the *target* as well as the elbow so an unreachable goal cannot invert the hinge.
        private static Vector3 Joint(Vector3 start, ref Vector3 target, float a, float b,
            Vector3 hint, Vector3 reference)
        {
            Vector3 ray = target - start;
            float d = ray.magnitude;
            Vector3 dir = d > .00001f ? ray / d : reference.normalized;
            d = Mathf.Clamp(d, Mathf.Abs(a - b) + .0002f, (a + b) * .998f);
            target = start + dir * d;
            float along = (a * a - b * b + d * d) / (2f * d);
            return start + dir * along + Pole(dir, hint, reference) * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        }

        internal static void Arm(Transform upper, Transform lower, Transform hand,
            Vector3 target, Vector3 pole, float weight)
        {
            if (weight <= .0001f || !upper || !lower || !hand) return;
            Vector3 a = lower.position - upper.position, b = hand.position - lower.position;
            if (a.sqrMagnitude < .0001f || b.sqrMagnitude < .0001f) return;
            Quaternion u = upper.localRotation, l = lower.localRotation, palm = hand.rotation;
            Vector3 elbow = Joint(upper.position, ref target, a.magnitude, b.magnitude, pole - upper.position, a);
            upper.rotation = Quaternion.FromToRotation(a, elbow - upper.position) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, target - lower.position) * lower.rotation;
            lower.localRotation = Quaternion.Slerp(l, lower.localRotation, weight);
            upper.localRotation = Quaternion.Slerp(u, upper.localRotation, weight);
            hand.rotation = palm;
        }

        // FP meshes end at the elbow. Steer the sleeve toward a virtual upper arm while
        // retaining the solved wrist point, finger contacts and anatomical wrist limits.
        internal static void Forearm(MinhHandRig rig, Vector3 shoulder, Vector3 hint, float limit)
        {
            if (rig.Forearm == null || limit <= 0f) return;
            Vector3 wrist = rig.Hand.position;
            Vector3 axis = rig.Forearm.position - wrist;
            float length = axis.magnitude;
            if (length < .01f) return;
            Vector3 elbow = Joint(wrist, ref shoulder, length, length * 1.22f, hint, axis);
            GuideSleeve(rig, elbow - wrist, limit);
        }

        internal static void GuideSleeve(MinhHandRig rig, Vector3 direction, float limit)
        {
            if (!rig.Forearm || direction.sqrMagnitude < .00001f) return;
            Vector3 wrist = rig.Hand.position;
            Vector3 axis = rig.Forearm.position - wrist;
            Quaternion delta = Quaternion.RotateTowards(Quaternion.identity,
                Quaternion.FromToRotation(axis, direction), limit);
            Quaternion palm = rig.Hand.rotation;
            rig.Root.rotation = delta * rig.Root.rotation;
            rig.Root.position += wrist - rig.Hand.position;
            rig.Hand.rotation = palm;
        }

        // Keep the authored distal curl. The second link runs from the PIP to the
        // centre of the finger pad, including the rotated terminal phalanx.
        // Preserved for CharacterActor (Lan) tripod desk solver.
        internal static void Pad(Transform root, Transform middle, Vector3 pad, Vector3 target,
            Vector3 pole, float weight, float limit = 65f)
        {
            if (weight <= .0001f || !root || !middle) return;
            Vector3 first = middle.position - root.position;
            Vector3 last = pad - middle.position;
            if (first.sqrMagnitude < 1e-7f || last.sqrMagnitude < 1e-7f) return;
            Vector3 bend = Joint(root.position, ref target, first.magnitude, last.magnitude, pole, first);
            Quaternion turn = Quaternion.FromToRotation(first, bend - root.position);
            turn = Quaternion.RotateTowards(Quaternion.identity, turn, limit);
            Quaternion curl = Quaternion.FromToRotation(turn * last, target - root.position - turn * first);
            curl = Quaternion.RotateTowards(Quaternion.identity, curl, limit);
            Quaternion before = root.localRotation, original = middle.localRotation;
            root.rotation = turn * root.rotation;
            middle.rotation = curl * middle.rotation;
            middle.localRotation = Quaternion.Slerp(original, middle.localRotation, weight);
            root.localRotation = Quaternion.Slerp(before, root.localRotation, weight);
        }

        // Exact 2-link planar solver in (planeFwd, planeDown) where +angle flexes inward into the palm.
        // Always chooses the dorsal-knuckle (convex outward, bend2 >= 0) branch so PIP never hyperextends backward.
        private static void SolvePlanarTwoLink(float dx, float dy, float l1, float l2, out float t1, out float t2)
        {
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float minD = Mathf.Abs(l1 - l2) + 0.0004f;
            float maxD = (l1 + l2) * 0.9992f;
            float dc = Mathf.Clamp(d, minD, maxD);
            float phi = Mathf.Atan2(dy, dx);
            float cosAlpha = Mathf.Clamp((l1 * l1 + dc * dc - l2 * l2) / Mathf.Max(2f * l1 * dc, 1e-6f), -1f, 1f);
            float cosBeta = Mathf.Clamp((l1 * l1 + l2 * l2 - dc * dc) / Mathf.Max(2f * l1 * l2, 1e-6f), -1f, 1f);
            float alpha = Mathf.Acos(cosAlpha);
            float bend = Mathf.PI - Mathf.Acos(cosBeta);
            t1 = phi - alpha;
            t2 = t1 + bend;
        }

        /// <summary>
        /// Twist-free biomechanical 3-joint (MCP + PIP + DIP) finger wrap solver for digits 1..4 (Index..Pinky).
        /// Restricts PIP &amp; DIP strictly to pure hinge flexion (0 sideways bending, 0 quaternion roll twist,
        /// 0 backward hyperextension) and aligns the fleshy palmar pad flush against <paramref name="surfaceOutwardNormal"/>
        /// when provided, or couples DIP = 0.62 * PIP naturally (FDP tendon linkage) when zero.
        /// </summary>
        internal static void WrapFinger(
            MinhHandRig rig,
            int digit,
            Vector3 targetPad,
            Vector3 surfaceOutwardNormal,
            float weight = 1f,
            float maxSplayDeg = 16f,
            float padPitchBiasDeg = 0f)
        {
            if (rig == null || !rig.IsValid || digit < 1 || digit > 4 || weight <= 0.0001f) return;
            weight = Mathf.Clamp01(weight);
            var chain = rig.Chain(digit);
            var rest = rig.Rest(digit);
            Quaternion orig0 = chain[0].localRotation;
            Quaternion orig1 = chain[1].localRotation;
            Quaternion orig2 = chain[2].localRotation;

            // Measure exact rest bone segments in live hand frame (scale-invariant, zero accumulated drift).
            chain[0].localRotation = rest[0];
            chain[1].localRotation = rest[1];
            chain[2].localRotation = rest[2];

            Vector3 p0 = chain[0].position;
            Vector3 p1 = chain[1].position;
            Vector3 p2 = chain[2].position;
            Vector3 p3 = rig.Pad(digit);
            Vector3 v0 = p1 - p0;
            Vector3 v1 = p2 - p1;
            Vector3 v2 = p3 - p2;
            if (v0.sqrMagnitude < 1e-7f || v1.sqrMagnitude < 1e-7f || v2.sqrMagnitude < 1e-7f)
            {
                chain[0].localRotation = orig0;
                chain[1].localRotation = orig1;
                chain[2].localRotation = orig2;
                return;
            }

            Vector3 palmFwd = rig.PalmFwd;
            Vector3 palmUp = rig.PalmUp;
            Vector3 flexAxis = rig.FlexAxis;
            Vector3 splayAxis = rig.SplayAxis;

            // Step A: Anatomical MCP abduction/adduction so the finger's flexion plane contains targetPad.
            Vector3 toTarget = targetPad - p0;
            float splayDeg = 0f;
            Vector3 v0Planar = Vector3.ProjectOnPlane(v0, palmUp);
            Vector3 tPlanar = Vector3.ProjectOnPlane(toTarget, palmUp);
            if (v0Planar.sqrMagnitude > 1e-6f && tPlanar.sqrMagnitude > 1e-6f)
            {
                // Avoid wild splay flips when target curls deep behind MCP into the palm.
                float fwdDot = Vector3.Dot(tPlanar.normalized, palmFwd);
                float splayScale = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.25f, fwdDot));
                float rawSplay = Vector3.SignedAngle(v0Planar, tPlanar, splayAxis);
                splayDeg = Mathf.Clamp(rawSplay * splayScale, -maxSplayDeg, maxSplayDeg);
            }

            Quaternion qSplay = Quaternion.AngleAxis(splayDeg, splayAxis);
            Vector3 hingeAxis = (qSplay * flexAxis).normalized;
            Vector3 planeFwd = (qSplay * palmFwd).normalized;
            Vector3 planeDown = Vector3.Cross(hingeAxis, planeFwd).normalized;

            // Step B: Exact 2D rest angles & segment lengths in the twist-free flexion plane.
            Vector3 sv0 = qSplay * v0;
            Vector3 sv1 = qSplay * v1;
            Vector3 sv2 = qSplay * v2;
            float x0 = Vector3.Dot(sv0, planeFwd), y0 = Vector3.Dot(sv0, planeDown);
            float x1 = Vector3.Dot(sv1, planeFwd), y1 = Vector3.Dot(sv1, planeDown);
            float x2 = Vector3.Dot(sv2, planeFwd), y2 = Vector3.Dot(sv2, planeDown);
            float l1 = Mathf.Sqrt(x0 * x0 + y0 * y0);
            float l2 = Mathf.Sqrt(x1 * x1 + y1 * y1);
            float l3 = Mathf.Sqrt(x2 * x2 + y2 * y2);
            if (l1 < 1e-4f || l2 < 1e-4f || l3 < 1e-4f)
            {
                chain[0].localRotation = orig0;
                chain[1].localRotation = orig1;
                chain[2].localRotation = orig2;
                return;
            }
            float a0 = Mathf.Atan2(y0, x0);
            float a1 = Mathf.Atan2(y1, x1);
            float a2 = Mathf.Atan2(y2, x2);

            float tx = Vector3.Dot(toTarget, planeFwd);
            float ty = Vector3.Dot(toTarget, planeDown);

            const float minMcp = -14f * Mathf.Deg2Rad;
            const float maxMcp = 98f * Mathf.Deg2Rad;
            const float minPip = 4f * Mathf.Deg2Rad;
            const float maxPip = 114f * Mathf.Deg2Rad;
            const float minDip = 3f * Mathf.Deg2Rad;
            const float maxDip = 84f * Mathf.Deg2Rad;

            float t1, t2, t3;
            bool hasNormal = surfaceOutwardNormal.sqrMagnitude > 0.001f;
            if (hasNormal)
            {
                // Palmar face of distal phalanx at angle t3 points toward angle (t3 + pi/2).
                // Align palmar face into the object (-surfaceOutwardNormal) so the fleshy pad seats flush!
                Vector3 pressDir = -surfaceOutwardNormal.normalized;
                float nX = Vector3.Dot(pressDir, planeFwd);
                float nY = Vector3.Dot(pressDir, planeDown);
                float targetDirAngle = Mathf.Atan2(ty, tx);
                float desiredT3;
                if (nX * nX + nY * nY > 0.01f)
                {
                    desiredT3 = Mathf.Atan2(nY, nX) - Mathf.PI * 0.5f + padPitchBiasDeg * Mathf.Deg2Rad;
                    // Unwrap desiredT3 to the branch closest to natural curled approach (never flip 360 deg backward).
                    float refT3 = Mathf.Clamp(targetDirAngle + 0.55f, 0.1f, 3.6f);
                    while (desiredT3 < refT3 - Mathf.PI) desiredT3 += Mathf.PI * 2f;
                    while (desiredT3 > refT3 + Mathf.PI) desiredT3 -= Mathf.PI * 2f;
                    desiredT3 = Mathf.Clamp(desiredT3, -0.15f, 3.95f);
                }
                else
                {
                    desiredT3 = Mathf.Clamp(targetDirAngle + 0.65f, 0.15f, 3.6f);
                }

                // Ensure DIP wrist-point (dx, dy) is reachable by (l1, l2); relax t3 slightly toward target if stretched.
                float chosenT3 = desiredT3;
                float dx = tx - l3 * Mathf.Cos(chosenT3);
                float dy = ty - l3 * Mathf.Sin(chosenT3);
                float reachLimit = (l1 + l2) * 0.992f;
                if (dx * dx + dy * dy > reachLimit * reachLimit)
                {
                    for (int iter = 1; iter <= 6; iter++)
                    {
                        float candT3 = Mathf.Lerp(desiredT3, targetDirAngle, iter / 6f);
                        float cdx = tx - l3 * Mathf.Cos(candT3);
                        float cdy = ty - l3 * Mathf.Sin(candT3);
                        chosenT3 = candT3;
                        dx = cdx;
                        dy = cdy;
                        if (cdx * cdx + cdy * cdy <= reachLimit * reachLimit) break;
                    }
                }

                SolvePlanarTwoLink(dx, dy, l1, l2, out t1, out t2);
                t1 = Mathf.Clamp(t1, minMcp, maxMcp);
                float bend2 = Mathf.Clamp(t2 - t1, minPip, maxPip);
                t2 = t1 + bend2;
                float bend3 = Mathf.Clamp(chosenT3 - t2, minDip, maxDip);
                t3 = t2 + bend3;

                // One refinement pass if DIP clamping shifted t3, preserving exact pad contact!
                if (Mathf.Abs(t3 - chosenT3) > 0.04f)
                {
                    float rdx = tx - l3 * Mathf.Cos(t3);
                    float rdy = ty - l3 * Mathf.Sin(t3);
                    SolvePlanarTwoLink(rdx, rdy, l1, l2, out float rt1, out float rt2);
                    t1 = Mathf.Clamp(rt1, minMcp, maxMcp);
                    bend2 = Mathf.Clamp(rt2 - t1, minPip, maxPip);
                    t2 = t1 + bend2;
                    bend3 = Mathf.Clamp(t3 - t2, minDip, maxDip);
                    t3 = t2 + bend3;
                }
            }
            else
            {
                // Biomechanical FDP tendon coupling: DIP flexes smoothly at ~0.62x PIP!
                float bend3 = 0.35f;
                t1 = a0;
                t2 = a1;
                for (int iter = 0; iter < 3; iter++)
                {
                    float le = Mathf.Sqrt(l2 * l2 + l3 * l3 + 2f * l2 * l3 * Mathf.Cos(bend3));
                    float gamma = Mathf.Atan2(l3 * Mathf.Sin(bend3), l2 + l3 * Mathf.Cos(bend3));
                    SolvePlanarTwoLink(tx, ty, l1, le, out float rt1, out float rt2Eff);
                    t1 = Mathf.Clamp(rt1, minMcp, maxMcp);
                    float bend2 = Mathf.Clamp((rt2Eff - gamma) - t1, minPip, maxPip);
                    t2 = t1 + bend2;
                    bend3 = Mathf.Clamp(bend2 * 0.62f, minDip, maxDip);
                }
                t3 = t2 + bend3;
            }

            // Step D: Convert solved planar angles to exact twist-free joint deltas around hingeAxis!
            float dMcp = (t1 - a0) * Mathf.Rad2Deg;
            float dPip = ((t2 - t1) - (a1 - a0)) * Mathf.Rad2Deg;
            float dDip = ((t3 - t2) - (a2 - a1)) * Mathf.Rad2Deg;

            Quaternion qMcp = qSplay * Quaternion.AngleAxis(dMcp, flexAxis);
            Quaternion qPip = Quaternion.AngleAxis(dPip, hingeAxis);
            Quaternion qDip = Quaternion.AngleAxis(dDip, hingeAxis);

            MinhHandRig.ApplyWorldDeltaDirect(chain[0], rest[0], qMcp);
            MinhHandRig.ApplyWorldDeltaDirect(chain[1], rest[1], qPip);
            MinhHandRig.ApplyWorldDeltaDirect(chain[2], rest[2], qDip);

            if (weight < 0.9999f)
            {
                chain[0].localRotation = Quaternion.Slerp(orig0, chain[0].localRotation, weight);
                chain[1].localRotation = Quaternion.Slerp(orig1, chain[1].localRotation, weight);
                chain[2].localRotation = Quaternion.Slerp(orig2, chain[2].localRotation, weight);
            }
        }

        /// <summary>
        /// Anatomical 3-joint thumb opposition solver (CMC saddle + MCP + IP).
        /// Applies ergonomic IP distal curl so the thumb presses with its broad fleshy pad (never a flat board),
        /// rolls CMC pronation toward <paramref name="surfaceOutwardNormal"/> without skin-pinch over-twist,
        /// and seats Pad(0) precisely onto <paramref name="targetPad"/>.
        /// </summary>
        internal static void WrapThumb(
            MinhHandRig rig,
            Vector3 targetPad,
            Vector3 surfaceOutwardNormal,
            Vector3 archPoleHint,
            float weight = 1f,
            float ipCurlDeg = 22f,
            float limitDeg = 90f)
        {
            if (rig == null || !rig.IsValid || weight <= 0.0001f) return;
            weight = Mathf.Clamp01(weight);
            var th = rig.Thumb;
            Quaternion orig0 = th[0].localRotation;
            Quaternion orig1 = th[1].localRotation;
            Quaternion orig2 = th[2].localRotation;

            // 1. Apply natural IP flexion at Thumb[2] around the thumb's live flexion axis (so the pad arches cleanly).
            Vector3 thumbAxis = (th[2].position - th[1].position).normalized;
            if (thumbAxis.sqrMagnitude > 0.5f && Mathf.Abs(ipCurlDeg) > 0.05f)
            {
                Vector3 palmar = rig.PalmarDir(0);
                Vector3 ipAxis = Vector3.Cross(thumbAxis, palmar);
                if (ipAxis.sqrMagnitude > 1e-4f)
                {
                    ipAxis.Normalize();
                    // Check Unity LH curl sign: positive angle rotates thumbAxis toward palmar!
                    if (Vector3.Dot(Quaternion.AngleAxis(10f, ipAxis) * thumbAxis, palmar) < 0f)
                        ipAxis = -ipAxis;
                    th[2].rotation = Quaternion.AngleAxis(Mathf.Clamp(ipCurlDeg, -8f, 65f), ipAxis) * th[2].rotation;
                }
            }

            // 2. Align CMC axial pronation gently so the broad thumb pad faces into the object (-surfaceOutwardNormal).
            if (surfaceOutwardNormal.sqrMagnitude > 0.001f)
            {
                Vector3 wantPalmar = -surfaceOutwardNormal.normalized;
                Vector3 boneDir = (rig.Pad(0) - th[0].position).normalized;
                if (boneDir.sqrMagnitude > 0.5f)
                {
                    Vector3 curP = Vector3.ProjectOnPlane(rig.PalmarDir(0), boneDir);
                    Vector3 dstP = Vector3.ProjectOnPlane(wantPalmar, boneDir);
                    if (curP.sqrMagnitude > 0.02f && dstP.sqrMagnitude > 0.02f)
                    {
                        float rollDeg = Vector3.SignedAngle(curP.normalized, dstP.normalized, boneDir);
                        rollDeg = Mathf.Clamp(rollDeg, -34f, 42f);
                        th[0].rotation = Quaternion.AngleAxis(rollDeg, boneDir) * th[0].rotation;
                    }
                }
            }

            // 3. Solve CMC -> MCP -> Pad(0) analytically with dorsal-radial arch pole so thumb never collapses inward.
            Vector3 pole = archPoleHint.sqrMagnitude > 0.001f
                ? archPoleHint
                : (rig.RadialDir * 0.65f + rig.PalmUp * 0.75f);
            Pad(th[0], th[1], rig.Pad(0), targetPad, pole, 1f, limitDeg);

            // 4. Gentle post-solve axial pad alignment around the solved CMC->Pad chord (keeps Pad(0) invariant!).
            if (surfaceOutwardNormal.sqrMagnitude > 0.001f)
            {
                Vector3 chord = rig.Pad(0) - th[0].position;
                if (chord.sqrMagnitude > 1e-5f)
                {
                    Vector3 chordDir = chord.normalized;
                    Vector3 curP = Vector3.ProjectOnPlane(rig.PalmarDir(0), chordDir);
                    Vector3 dstP = Vector3.ProjectOnPlane(-surfaceOutwardNormal.normalized, chordDir);
                    if (curP.sqrMagnitude > 0.04f && dstP.sqrMagnitude > 0.04f)
                    {
                        float fineRoll = Mathf.Clamp(Vector3.SignedAngle(curP.normalized, dstP.normalized, chordDir) * 0.45f, -20f, 20f);
                        th[0].rotation = Quaternion.AngleAxis(fineRoll, chordDir) * th[0].rotation;
                    }
                }
            }

            if (weight < 0.9999f)
            {
                th[0].localRotation = Quaternion.Slerp(orig0, th[0].localRotation, weight);
                th[1].localRotation = Quaternion.Slerp(orig1, th[1].localRotation, weight);
                th[2].localRotation = Quaternion.Slerp(orig2, th[2].localRotation, weight);
            }
        }
    }
}
