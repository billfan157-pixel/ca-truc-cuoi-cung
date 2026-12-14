using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private enum LanDeskAction { Write, Listen, IndicateBoard }

        // Derive three authored clips from the approved rig. The FBX and its standing library are reusable unchanged.
        private void AddLanReceptionClips(CharacterActor lan)
        {
            var rig = lan.transform.GetChild(0);
            var pen = Group("Lan working pen", rig, new Vector3(.15f, 1.16f, .54f));
            var penPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_PROP_BallpointPen.fbx");
            if (penPrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(penPrefab, pen);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.transform.localPosition = Vector3.zero;
                // Keep native FBX -90X conversion on child so pen origin=(0,0,0) is nib tip & barrel extends along +Z!
                inst.transform.localScale = Vector3.one;
                foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
                foreach (var rend in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var orig = rend.sharedMaterials;
                    var mapped = new Material[orig.Length];
                    for (int i = 0; i < orig.Length; i++)
                    {
                        string raw = orig[i] != null ? CleanMatName(orig[i].name) : "";
                        mapped[i] = materials.TryGetValue(raw, out var found) ? found : Mat(ReportKey(raw));
                    }
                    rend.sharedMaterials = mapped;
                }
            }
            else
            {
                PenPart("Lacquered barrel", .072f, .108f, .0042f, Mat("Black"));
                PenPart("Brushed nib", .010f, .020f, .0022f, Mat("Steel"));
            }
            lan.receptionPen = pen.gameObject;
            lan.receptionPen.SetActive(false);

            BakeLanReceptionClips(lan);

            void PenPart(string label, float zCenter, float length, float radius, Material material)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                part.name = label;
                part.transform.SetParent(pen, false);
                part.transform.localPosition = new Vector3(0, 0, zCenter);
                part.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                part.transform.localScale = new Vector3(radius * 2, length * .5f, radius * 2);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public static void RefreshLanReceptionPerformance()
        {
            var scene = EditorSceneManager.OpenScene(Root + "/Scenes/LOC02_Reception.unity");
            var lan = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<CharacterActor>(true))
                .Single(actor => actor.receptionPen != null);
            BakeLanReceptionClips(lan);
            Material MaterialFor(string key) => AssetDatabase.LoadAssetAtPath<Material>(
                Root + "/Generated/Materials/Reference_" + key + ".mat");
            SetLanPortraitMaterials(MaterialFor("LanSkin"), MaterialFor("LanEye"), MaterialFor("LanEyelash"));
            AssetDatabase.SaveAssets();
            Debug.Log("CTCC_LAN_RECEPTION_REFRESHED");
        }

        private static float Ease(float start, float end, float seconds)
        {
            float t = Mathf.InverseLerp(start, end, seconds);
            return t * t * t * (10f + t * (-15f + 6f * t));
        }

        private static void BakeLanReceptionClips(CharacterActor lan)
        {
            var imported = lan.clips.Where(c => c != null && !c.name.StartsWith("Lan_Reception", StringComparison.Ordinal)).ToArray();
            var idle = imported.Single(c => c.name.EndsWith("Lan_IdleDesk", StringComparison.Ordinal));
            var listen = imported.Single(c => c.name.EndsWith("Lan_Listen", StringComparison.Ordinal));
            var sample = Object.Instantiate(lan.transform.GetChild(0).gameObject);
            sample.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            try
            {
                var clips = new[]
                {
                    BakeLanDeskClip(sample, idle, "Lan_ReceptionWrite", LanDeskAction.Write, 4.5f),
                    BakeLanDeskClip(sample, listen, "Lan_ReceptionListen", LanDeskAction.Listen, 4f),
                    BakeLanDeskClip(sample, listen, "Lan_ReceptionBoard", LanDeskAction.IndicateBoard, 7.4f)
                };
                lan.clips = imported.Concat(clips).ToArray();
            }
            finally
            {
                Object.DestroyImmediate(sample);
            }
        }

        private static AnimationClip BakeLanDeskClip(GameObject rig, AnimationClip source, string name, LanDeskAction action, float duration)
        {
            var bones = rig.GetComponentsInChildren<Transform>(true)
                .Where(b => b.name.StartsWith("mixamorig:", StringComparison.Ordinal) || b.name == "ClipboardSocket_R")
                .ToDictionary(b => b.name);
            Transform Bone(string key) => bones["mixamorig:" + key];
            var hips = Bone("Hips");
            var head = Bone("Head");
            var spine = Bone("Spine");
            var chest = Bone("Spine2");
            var leftShoulder = Bone("LeftShoulder");
            var rightShoulder = Bone("RightShoulder");
            var fingerBindRotations = bones.Values.Where(b => b.name.Contains("Hand", StringComparison.Ordinal)
                && char.IsDigit(b.name[b.name.Length-1])).ToDictionary(b => b, b => b.localRotation);
            bool board = action == LanDeskAction.IndicateBoard;
            bool writing = action == LanDeskAction.Write;

            var rotations = new Dictionary<Transform, List<Keyframe>[]>();
            foreach (var bone in bones.Values)
                rotations.Add(bone, new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() });
            var pen = rig.transform.Find("Lan working pen");
            var positions = new Dictionary<Transform, List<Keyframe>[]>();
            foreach (var item in new[] { hips, pen })
                positions.Add(item, new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() });
            rotations.Add(pen, new[] { new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>(), new List<Keyframe>() });
            int samples = Mathf.RoundToInt(duration * 30f);
            var sleeveTension = new List<Keyframe>(samples + 1);
            for (int frame = 0; frame <= samples; frame++)
            {
                float phase = !board && frame == samples ? 0f : frame / (float)samples;
                source.SampleAnimation(rig, phase * source.length);
                foreach (var pair in fingerBindRotations) pair.Key.localRotation = pair.Value;
                float seconds = duration * frame / samples;
                float cycle = (board ? seconds / 3.86f : phase) * 2f * Mathf.PI;
                float breath = .78f * Mathf.Sin(cycle) + .22f * Mathf.Sin(2f * cycle - .38f);
                // Shift the seated load first. The elbow lifts before the palm extends;
                // on return the fingers close before the wrist lands beside the ledger.
                float prepare = board ? Ease(.02f, .42f, seconds) * (1f - Ease(.48f, .93f, seconds)) : 0f;
                float away = board ? Ease(.30f, 1.13f, seconds) : 0f;
                float back = board ? Ease(1.56f, 2.83f, seconds) : 0f;
                float reach = away * (1f - back);
                float lift = board ? Ease(.16f, .82f, seconds) * (1f - Ease(1.94f, 2.88f, seconds)) : 0f;
                float palmOpen = board ? Ease(.42f, 1.20f, seconds) * (1f - Ease(1.67f, 2.65f, seconds)) : 0f;
                float support = board ? Ease(.02f, .65f, seconds) * (1f - .70f * Ease(1.71f, 3.08f, seconds)) : 0f;
                sleeveTension.Add(new Keyframe(seconds, 100f * (.68f * lift + .32f * reach)));
                hips.position = new Vector3(-.006f - .017f * support + breath * .003f,
                    .758f - .005f * support + breath * .002f, -.012f + .011f * support);
                foreach (string side in new[] { "Left", "Right" })
                {
                    float sign = side == "Left" ? -1f : 1f;
                    Transform thigh = Bone(side + "UpLeg");
                    Transform knee = Bone(side + "Leg");
                    Transform foot = Bone(side + "Foot");
                    var toe = Bone(side + "ToeBase");
                    AimAlong(thigh, knee, new Vector3(.12f * sign, -.11f, 1));
                    AimAlong(knee, foot, new Vector3(.035f * sign, -1f, -.18f));
                    AimAlong(foot, toe, new Vector3(.09f * sign, -.07f, 1));
                }

                // Authentic 4.5s two-phrase handwriting cadence synced 1:1 with CH01_PenWrite.wav:
                //   [0.05..0.38]: write line 1 across ledger column
                //   [0.38..0.52]: lift pen slightly & glance/pause
                //   [0.52..0.80]: write line 2 remark
                //   [0.80..1.00]: lift pen, settle wrist & return smoothly
                bool inPhrase1 = phase >= 0.05f && phase <= 0.38f;
                bool inPhrase2 = phase >= 0.52f && phase <= 0.80f;
                float strokeEnv = 0f;
                float across = -0.6f;
                float lineZ = 0f;
                float penLift = 0.018f;
                if (inPhrase1)
                {
                    float u = (phase - 0.05f) / 0.33f;
                    strokeEnv = Mathf.Sin(u * Mathf.PI);
                    across = Mathf.Lerp(-0.95f, 0.90f, u);
                    lineZ = 0.008f;
                    penLift = (1f - Mathf.Clamp01(strokeEnv * 3.5f)) * 0.016f;
                }
                else if (phase > 0.38f && phase < 0.52f)
                {
                    float u = (phase - 0.38f) / 0.14f;
                    across = Mathf.Lerp(0.90f, -0.75f, Mathf.SmoothStep(0f, 1f, u));
                    lineZ = Mathf.Lerp(0.008f, -0.010f, u);
                    penLift = 0.022f * Mathf.Sin(u * Mathf.PI) + 0.006f;
                }
                else if (inPhrase2)
                {
                    float u = (phase - 0.52f) / 0.28f;
                    strokeEnv = Mathf.Sin(u * Mathf.PI);
                    across = Mathf.Lerp(-0.75f, 0.72f, u);
                    lineZ = -0.010f;
                    penLift = (1f - Mathf.Clamp01(strokeEnv * 3.5f)) * 0.015f;
                }
                else
                {
                    float u = phase >= 0.80f ? (phase - 0.80f) / 0.25f : (phase + 0.20f) / 0.25f;
                    across = Mathf.Lerp(0.72f, -0.95f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u)));
                    lineZ = Mathf.Lerp(-0.010f, 0.008f, Mathf.Clamp01(u));
                    penLift = 0.018f;
                }
                float microStroke = strokeEnv > 0.05f ? Mathf.Sin(phase * 2 * Mathf.PI * 11f) * strokeEnv : 0f;

                float glanceLift = writing && !inPhrase1 && !inPhrase2 ? -2.4f : 0f;
                // Natural posture shift: bowed & focused while writing; upright & warmly oriented toward Minh when listening/gesturing!
                float spinePitch = (writing ? 5.2f : 1.6f) + 2.6f * support + .95f * breath;
                float spineYaw = (writing ? -1.6f : -4.2f) + 5.3f * reach + 1.8f * back;
                spine.rotation = Quaternion.Euler(spinePitch, spineYaw, 2.8f * support - .65f * breath) * spine.rotation;
                chest.rotation = Quaternion.Euler(-1.15f * breath + 1.8f * reach,
                    5.8f * reach - 1.6f * prepare, 1.15f * support) * chest.rotation;
                leftShoulder.rotation = Quaternion.Euler(.8f * breath, -.9f * support, -3.5f * support) * leftShoulder.rotation;
                rightShoulder.rotation = Quaternion.Euler(-3f * lift, 3.4f * lift, 2.8f * prepare) * rightShoulder.rotation;
                float headPitchDeg = writing ? (12.2f + glanceLift + breath * 0.7f) : (-0.6f + breath * 0.9f + reach * 2.2f);
                float headRollDeg = writing ? (-3.2f + across * 1.5f) : (-1.6f + reach * 2.8f);
                head.rotation = Quaternion.AngleAxis(headPitchDeg, Vector3.right)
                    * Quaternion.AngleAxis(headRollDeg, Vector3.forward) * head.rotation;

                // Lift desk wrists cleanly (+2.2cm) above open duty book surface (~1.166m) so fingers & knuckles stay 100% ABOVE paper!
                SetDeskArm("Left", -.17f, new Vector3(-.116f, 1.184f, .344f), wristTiltDeg: 3f - 2.5f * support);
                Vector3 rightWrist = writing
                    ? new Vector3(.112f + across * .026f, 1.202f + penLift * 0.65f + Mathf.Abs(microStroke) * .004f, .322f + lineZ + microStroke * .007f)
                    : new Vector3(.136f - .012f * prepare + .142f * reach + .043f * back,
                        1.184f + .092f * lift + .024f * reach, .318f - .014f * prepare + .134f * reach + .042f * back);
                float rightWristTilt = writing ? 36f : 8f + 46f * palmOpen + 5f * back;
                SetDeskArm("Right", .17f, rightWrist, wristTiltDeg: rightWristTilt, indicated: reach, penGrip: writing);

                // Pose ALL 30 finger bones anatomically (eliminates splayed flat claw hands!)
                PoseLanHandFingers("Left", 0, support + .14f * breath);
                if (writing)
                    PoseLanHandFingers("Right", 2, microStroke); // Dynamic tripod pen grip!
                else if (action == LanDeskAction.IndicateBoard)
                    PoseLanHandFingers("Right", 3, palmOpen);
                else
                    PoseLanHandFingers("Right", 1, breath * 0.25f); // Soft relaxed listening hand beside ledger!

                LandFingerPads("Left", -.17f, 1f);
                if (!writing) LandFingerPads("Right", .17f, 1f - lift);

                // Lock ballpoint pen nib right under posed RightHandIndex3 fingertip, rising cleanly ~54 deg above her index-thumb web
                // so the gleaming navy barrel & brass clip are clearly visible from across the reception glass!
                if (writing)
                {
                    if (bones.TryGetValue("mixamorig:RightHandIndex3", out var rIdx3) &&
                        bones.TryGetValue("mixamorig:RightHandIndex1", out var rIdx1) &&
                        bones.TryGetValue("mixamorig:RightHandThumb1", out var rThm1))
                    {
                        Vector3 nibPoint = rIdx3.position + new Vector3(-0.004f, -0.014f, 0.008f);
                        nibPoint.y = Mathf.Max(1.167f + penLift, nibPoint.y);
                        Vector3 webPoint = Vector3.Lerp(rIdx1.position, rThm1.position, 0.45f) + new Vector3(0.036f, 0.062f, -0.012f);
                        Vector3 penAxis = (webPoint - nibPoint).normalized;
                        pen.SetPositionAndRotation(nibPoint, Quaternion.LookRotation(penAxis, Vector3.up));
                    }
                    else
                    {
                        Vector3 nibPoint = new Vector3(.086f + across * .026f, 1.167f + penLift, .404f + lineZ + microStroke * .008f);
                        Vector3 penAxis = new Vector3(.22f, .80f, -.56f).normalized;
                        pen.SetPositionAndRotation(nibPoint, Quaternion.LookRotation(penAxis, Vector3.up));
                    }
                }
                else
                {
                    // Resting cleanly flat on the reception ledger beside her right hand while listening / gesturing!
                    Vector3 restNib = new Vector3(.112f, 1.169f, .446f);
                    Vector3 restAxis = new Vector3(.90f, .02f, -.44f).normalized;
                    pen.SetPositionAndRotation(restNib, Quaternion.LookRotation(restAxis, Vector3.up));
                }

                foreach (var entry in positions)
                {
                    Vector3 translation = entry.Key.localPosition;
                    for (int axis = 0; axis < 3; axis++)
                        entry.Value[axis].Add(new Keyframe(seconds, translation[axis]));
                }
                foreach (var entry in rotations)
                {
                    Quaternion rotation = entry.Key.localRotation;
                    entry.Value[0].Add(new Keyframe(seconds, rotation.x));
                    entry.Value[1].Add(new Keyframe(seconds, rotation.y));
                    entry.Value[2].Add(new Keyframe(seconds, rotation.z));
                    entry.Value[3].Add(new Keyframe(seconds, rotation.w));
                }
            }

            var clip = new AnimationClip { name = name, frameRate = 30 };
            foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null || skin.sharedMesh.GetBlendShapeIndex("Desk_ReachFold") < 0) continue;
                var binding = EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(skin.transform, rig.transform),
                    typeof(SkinnedMeshRenderer), "blendShape.Desk_ReachFold");
                AnimationUtility.SetEditorCurve(clip, binding, board ? new AnimationCurve(sleeveTension.ToArray())
                    : AnimationCurve.Constant(0f, duration, 0f));
            }
            foreach (var entry in positions)
            {
                string path = AnimationUtility.CalculateTransformPath(entry.Key, rig.transform);
                for (int axis = 0; axis < 3; axis++)
                    AddCurve(path, "m_LocalPosition." + "xyz"[axis], entry.Value[axis]);
            }
            foreach (var entry in rotations)
            {
                string path = AnimationUtility.CalculateTransformPath(entry.Key, rig.transform);
                for (int axis = 0; axis < 4; axis++)
                    AddCurve(path, "m_LocalRotation." + "xyzw"[axis], entry.Value[axis]);
            }
            clip.EnsureQuaternionContinuity();
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = action != LanDeskAction.IndicateBoard;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            string asset = Root + "/Generated/" + name + ".anim";
            var stored = AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);
            if (stored == null)
            {
                AssetDatabase.CreateAsset(clip, asset);
                return clip;
            }
            EditorUtility.CopySerialized(clip, stored);
            EditorUtility.SetDirty(stored);
            Object.DestroyImmediate(clip);
            return stored;

            void SetDeskArm(string side, float outward, Vector3 end, float wristTiltDeg, float indicated = 0f, bool penGrip = false)
            {
                PositionWrist(side, outward, end);
                var hand = Bone(side + "Hand");
                var palmDirection = new Vector3(outward * -.26f + .40f * indicated, penGrip ? -.22f : -.065f + .075f * indicated, 1f);
                if (indicated > 0f)
                {
                    var forearmDirection = (hand.position - Bone(side + "ForeArm").position).normalized;
                    palmDirection = Vector3.Slerp(palmDirection.normalized, forearmDirection, .52f * indicated);
                }
                OrientPalm(side, outward, wristTiltDeg, hand, palmDirection.normalized);
            }

            void LandFingerPads(string side, float outward, float contact)
            {
                if (contact <= 0f) return;
                var hand = Bone(side + "Hand");
                float lowest = float.PositiveInfinity;
                foreach (string finger in new[] { "Index", "Middle", "Ring", "Pinky" })
                {
                    var dip = Bone(side + "Hand" + finger + "3");
                    var pad = dip.position + (dip.position - dip.parent.position) * .66f;
                    lowest = Mathf.Min(lowest, pad.y - .0032f);
                }
                var orientation = hand.rotation;
                // Move by the support correction measured at rest, fading out on lift.
                float correction = Mathf.Clamp(1.168f - lowest, -.032f, .032f);
                PositionWrist(side, outward, hand.position + Vector3.up * (correction * contact));
                hand.rotation = orientation;
            }

            void PositionWrist(string side, float outward, Vector3 end)
            {
                Transform arm = Bone(side + "Arm");
                Transform elbow = Bone(side + "ForeArm");
                Transform hand = Bone(side + "Hand");
                float upper = Vector3.Distance(arm.position, elbow.position);
                float lower = Vector3.Distance(elbow.position, hand.position);
                Vector3 direction = (end - arm.position).normalized;
                float reach = Mathf.Clamp(Vector3.Distance(arm.position, end), Mathf.Abs(upper - lower) + .003f, upper + lower - .003f);
                float projection = (upper * upper + reach * reach - lower * lower) / (2f * reach);
                Vector3 bend = Vector3.ProjectOnPlane(new Vector3(outward, -.7f, -.02f), direction).normalized;
                Vector3 joint = arm.position + direction * projection + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - projection * projection));
                AimAlong(arm, elbow, joint - arm.position);
                AimAlong(elbow, hand, end - elbow.position);
            }

            void OrientPalm(string side, float outward, float wristTiltDeg, Transform hand, Vector3 aimDir)
            {
                if (bones.TryGetValue("mixamorig:" + side + "HandMiddle1", out var palm))
                {
                    AimAlong(hand, palm, aimDir);
                    // Pronate wrist gently palm-down toward desk ledger using Index1 -> Pinky1 span, then apply natural radial/supination tilt!
                    if (bones.TryGetValue("mixamorig:" + side + "HandIndex1", out var idx) &&
                        bones.TryGetValue("mixamorig:" + side + "HandPinky1", out var pnk))
                    {
                        Vector3 knuckleSpan = Vector3.ProjectOnPlane(pnk.position - idx.position, aimDir);
                        Vector3 wantSpan = Vector3.ProjectOnPlane(new Vector3(Mathf.Sign(outward), 0f, 0f), aimDir);
                        if (knuckleSpan.sqrMagnitude > 0.00001f && wantSpan.sqrMagnitude > 0.00001f)
                        {
                            float roll = Vector3.SignedAngle(knuckleSpan.normalized, wantSpan.normalized, aimDir);
                            // Positive wristTiltDeg rolls thumb UP (radial tilt) for right hand (+outward) or left hand (-outward)
                            float tiltSign = outward >= 0f ? -1f : 1f;
                            hand.rotation = Quaternion.AngleAxis(roll + tiltSign * wristTiltDeg, aimDir) * hand.rotation;
                        }
                    }
                }
            }

            // World-axis finger curling helper: derives exact curl axis from live Index1 -> Pinky1 span so flexion ALWAYS curls into palm!
            // mode: 0 = left anchor paper, 1 = relaxed listen, 2 = right tripod pen grip, 3 = right open-palm gesture (param = reach)
            void PoseLanHandFingers(string side, int mode, float param)
            {
                if (!bones.TryGetValue("mixamorig:" + side + "Hand", out var hand) ||
                    !bones.TryGetValue("mixamorig:" + side + "HandIndex1", out var idx1) ||
                    !bones.TryGetValue("mixamorig:" + side + "HandMiddle1", out var mid1) ||
                    !bones.TryGetValue("mixamorig:" + side + "HandPinky1", out var pnk1))
                    return;

                Vector3 palmFwd = (mid1.position - hand.position).normalized;
                Vector3 span = (pnk1.position - idx1.position).normalized;
                Vector3 palmUp = Vector3.Cross(palmFwd, span).normalized;
                // Ensure palmUp points toward the dorsal (back) side of the hand (roughly +Y on desk)
                if (Vector3.Dot(palmUp, Vector3.up) < 0f) palmUp = -palmUp;
                // Curl axis: rotating +angle around curlAxis moves palmFwd DOWN toward -palmUp (curling cleanly into palm!)
                Vector3 curlAxis = Vector3.Cross(palmFwd, -palmUp).normalized;

                void CurlChain(string finger, float mcp, float pip, float dip, float splay = 0f)
                {
                    for (int seg = 1; seg <= 3; seg++)
                    {
                        if (!bones.TryGetValue($"mixamorig:{side}Hand{finger}{seg}", out var b)) continue;
                        float ang = seg == 1 ? mcp : (seg == 2 ? pip : dip);
                        Quaternion rot = Quaternion.AngleAxis(ang, curlAxis);
                        if (seg == 1 && Mathf.Abs(splay) > 0.01f)
                            rot = Quaternion.AngleAxis(splay, palmUp) * rot;
                        b.rotation = rot * b.rotation;
                    }
                }

                void CurlThumb(float adduct, float flex1, float flex2, float flex3)
                {
                    float sideSign = side == "Right" ? 1f : -1f;
                    if (bones.TryGetValue($"mixamorig:{side}HandThumb1", out var t1))
                        t1.rotation = Quaternion.AngleAxis(adduct * sideSign, palmUp) *
                                      Quaternion.AngleAxis(flex1, curlAxis) * t1.rotation;
                    if (bones.TryGetValue($"mixamorig:{side}HandThumb2", out var t2))
                        t2.rotation = Quaternion.AngleAxis(flex2, curlAxis) * t2.rotation;
                    if (bones.TryGetValue($"mixamorig:{side}HandThumb3", out var t3))
                        t3.rotation = Quaternion.AngleAxis(flex3, curlAxis) * t3.rotation;
                }

                if (mode == 2)
                {
                    // Dynamic tripod pen grip (micro-stroke flexes index/thumb subtly during writing!)
                    float f = param * 6.5f;
                    CurlThumb(adduct: -24f, flex1: 24f + f * 0.4f, flex2: 20f + f * 0.5f, flex3: 14f);
                    CurlChain("Index", 38f + f, 46f + f * 0.6f, 26f, -4f);
                    CurlChain("Middle", 52f + f * 0.4f, 56f, 32f, 2f);
                    CurlChain("Ring", 66f, 70f, 44f, 5f);
                    CurlChain("Pinky", 74f, 76f, 48f, 8f);
                }
                else if (mode == 3)
                {
                    // Graceful restrained open-palm gesture toward BOARD (opens smoothly as reach -> 1)
                    float open = Mathf.Clamp01(param);
                    CurlThumb(adduct: Mathf.Lerp(-7f, -4f, open), flex1: Mathf.Lerp(8f, 6f, open), flex2: 8f, flex3: 5f);
                    CurlChain("Index", Mathf.Lerp(8f, 2f, open), Mathf.Lerp(8f, 4f, open), 5f, -2f - 2f * open);
                    CurlChain("Middle", Mathf.Lerp(11f, 6f, open), Mathf.Lerp(11f, 7f, open), 6f);
                    CurlChain("Ring", 14f, Mathf.Lerp(15f, 12f, open), 7f, 2f + open);
                    CurlChain("Pinky", 18f, Mathf.Lerp(18f, 17f, open), 10f, 4f + open);
                }
                else if (mode == 0)
                {
                    // Left hand calmly resting flat-arched above left ledger page (zero clipping into book!)
                    CurlThumb(adduct: -8f, flex1: 8f, flex2: 8f, flex3: 5f);
                    CurlChain("Index", 10f - 4f * param, 12f - 5f * param, 6f, -2f);
                    CurlChain("Middle", 13f - 3f * param, 14f - 3f * param, 8f, 0f);
                    CurlChain("Ring", 16f, 18f, 10f, 2f);
                    CurlChain("Pinky", 20f, 22f, 12f, 4f);
                }
                else
                {
                    // Relaxed natural listening hand resting cleanly above ledger edge
                    float b = param * 2.5f;
                    CurlThumb(adduct: -7f, flex1: 8f, flex2: 8f, flex3: 5f);
                    CurlChain("Index", 8f + b, 8f, 5f, -2f);
                    CurlChain("Middle", 11f + b, 11f, 6f, 0f);
                    CurlChain("Ring", 14f + b, 15f, 7f, 2f);
                    CurlChain("Pinky", 18f + b, 18f, 10f, 4f);
                }
            }

            void AddCurve(string path, string attribute, List<Keyframe> keys)
            {
                bool constant = keys.All(k => Mathf.Abs(k.value - keys[0].value) < .00002f);
                var curve = constant ? AnimationCurve.Constant(0f, duration, keys[0].value)
                    : new AnimationCurve(ReduceCurve(keys, attribute.Contains("Position", StringComparison.Ordinal)
                        ? .00021f : .00037f).ToArray());
                for (int k = 0; k < curve.length; k++)
                    curve.SmoothTangents(k, 0f);
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), attribute), curve);
            }
        }

        private static List<Keyframe> ReduceCurve(List<Keyframe> keys, float tolerance)
        {
            var result = new List<Keyframe> { keys[0] };
            AddSegment(0, keys.Count - 1);
            return result;

            void AddSegment(int first, int last)
            {
                var a = keys[first];
                var b = keys[last];
                int split = -1;
                float error = tolerance;
                for (int i = first + 1; i < last; i++)
                {
                    var k = keys[i];
                    float residual = Mathf.Abs(k.value - Mathf.LerpUnclamped(a.value, b.value, (k.time-a.time)/(b.time-a.time)));
                    if (residual <= error) continue;
                    error = residual;
                    split = i;
                }
                if (split < 0)
                {
                    result.Add(b);
                    return;
                }
                AddSegment(first, split);
                AddSegment(split, last);
            }
        }

        private static void AimAlong(Transform joint, Transform child, Vector3 direction)
        {
            Vector3 from = child.position - joint.position;
            if (from.sqrMagnitude > .00001f)
                joint.rotation = Quaternion.FromToRotation(from, direction) * joint.rotation;
        }
    }
}
