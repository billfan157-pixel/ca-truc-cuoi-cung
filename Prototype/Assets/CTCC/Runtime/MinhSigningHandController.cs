using System;
using UnityEngine;

namespace CTCC
{
    public enum MinhHandPose
    {
        TripodPen,
        RubberStamp,
        KeyPinch,
        PaperHold
    }

    /// <summary>
    /// Cached 19-bone rig handle for Minh's sculpted first-person right hand (CTCC_CHR_MinhHand_FP.fbx).
    /// Poses all 15 finger phalanges using hand-space axis conjugation so curls always fold naturally into
    /// the palm regardless of FBX bone roll (0 managed bytes/frame).
    /// </summary>
    public sealed class MinhHandRig
    {
        public Transform Root;
        public Transform Forearm;
        public Transform Hand;
        public readonly Transform[] Thumb = new Transform[3];
        public readonly Transform[] Index = new Transform[3];
        public readonly Transform[] Middle = new Transform[3];
        public readonly Transform[] Ring = new Transform[3];
        public readonly Transform[] Pinky = new Transform[3];
        public Transform PenSocket;
        public Transform StampSocket;

        public Quaternion ForearmRest, HandRest;
        public readonly Quaternion[] ThumbRest = new Quaternion[3];
        public readonly Quaternion[] IndexRest = new Quaternion[3];
        public readonly Quaternion[] MiddleRest = new Quaternion[3];
        public readonly Quaternion[] RingRest = new Quaternion[3];
        public readonly Quaternion[] PinkyRest = new Quaternion[3];

        public bool IsValid => Hand != null && Index[0] != null && Thumb[0] != null;

        public static MinhHandRig Bind(Transform root)
        {
            if (root == null) return null;
            var rig = new MinhHandRig { Root = root };
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Minh_Forearm": rig.Forearm = t; rig.ForearmRest = t.localRotation; break;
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

        /// <summary>
        /// Applies an anatomical pose across all 15 finger phalanges using Hand-local world axes.
        /// Unity native coordinate for CTCC_CHR_MinhHand_FP: +Z along fingers, +Y dorsum, -Y palm, -X thumb, +X pinky.
        /// </summary>
        public void ApplyPose(MinhHandPose pose, float flexPulse = 0f)
        {
            if (!IsValid) return;

            // Reset wrist & forearm to rest first so live bone vectors measure cleanly!
            if (Forearm != null) Forearm.localRotation = ForearmRest;
            Hand.localRotation = HandRest;

            // Self-calibrating anatomical axes measured directly from live imported bones (zero FBX axis guesswork!):
            //   palmFwd: wrist -> middle knuckle (always points along fingers!)
            //   knuckleSpan: index knuckle -> pinky knuckle
            //   palmUp: dorsal (back of hand) normal aligned with Root.up
            //   flexAxis: rotating +angle around flexAxis moves palmFwd DOWN toward -palmUp (curling cleanly INTO palm!)
            Vector3 palmFwd = (Middle[0] != null ? (Middle[0].position - Hand.position) : -Root.forward).normalized;
            Vector3 knuckleSpan = (Pinky[0] != null && Index[0] != null) ? (Pinky[0].position - Index[0].position).normalized : -Root.right;
            Vector3 palmUp = Vector3.Cross(palmFwd, knuckleSpan).normalized;
            if (Vector3.Dot(palmUp, Root.up) < 0f) palmUp = -palmUp;
            Vector3 flexAxis = Vector3.Cross(palmFwd, -palmUp).normalized;
            Vector3 splayAxis = palmUp;
            Vector3 rollAxis = palmFwd;

            // Slight natural wrist extension/deviation per grip
            float wristPitch = pose switch
            {
                MinhHandPose.TripodPen => -8f + flexPulse * 4f,
                MinhHandPose.RubberStamp => -12f,
                MinhHandPose.KeyPinch => -6f,
                _ => -4f
            };
            float wristYaw = pose switch
            {
                MinhHandPose.TripodPen => -6f,
                MinhHandPose.RubberStamp => 4f,
                _ => 0f
            };
            ApplyWorldDelta(Hand, HandRest, Quaternion.AngleAxis(wristPitch, flexAxis) * Quaternion.AngleAxis(wristYaw, splayAxis));

            switch (pose)
            {
                case MinhHandPose.TripodPen:
                    // Authentic dynamic tripod ballpoint pen grip!
                    // Thumb opposes inward (+X / -Y) cradling left side of pen grip
                    PoseThumb(flexAxis, splayAxis, rollAxis, 26f + flexPulse * 5f, 36f, 52f, 22f + flexPulse * 4f, 16f);
                    // Index arches cleanly over top-front of pen grip (flexPulse gives living cursive finger stroke!)
                    PoseFinger(Index, IndexRest, flexAxis, splayAxis, 40f + flexPulse * 10f, 44f + flexPulse * 7f, 28f, -5f);
                    // Middle finger curls underneath supporting pen barrel
                    PoseFinger(Middle, MiddleRest, flexAxis, splayAxis, 54f + flexPulse * 5f, 56f, 32f, 2f);
                    // Ring & Pinky gracefully tucked into palm resting lightly near paper edge
                    PoseFinger(Ring, RingRest, flexAxis, splayAxis, 66f, 70f, 44f, 5f);
                    PoseFinger(Pinky, PinkyRest, flexAxis, splayAxis, 74f, 76f, 48f, 8f);
                    break;

                case MinhHandPose.RubberStamp:
                    // Thumb & fingers firmly enclosing turned wooden hospital stamp knob
                    PoseThumb(flexAxis, splayAxis, rollAxis, 30f, 40f, 58f, 26f, 22f);
                    PoseFinger(Index, IndexRest, flexAxis, splayAxis, 48f + flexPulse * 8f, 54f, 34f, -8f);
                    PoseFinger(Middle, MiddleRest, flexAxis, splayAxis, 52f + flexPulse * 6f, 58f, 36f, 0f);
                    PoseFinger(Ring, RingRest, flexAxis, splayAxis, 58f, 62f, 38f, 6f);
                    PoseFinger(Pinky, PinkyRest, flexAxis, splayAxis, 64f, 66f, 40f, 10f);
                    break;

                case MinhHandPose.KeyPinch:
                    // Lateral key-pinch: thumb pad pressing key bow against side of curled index finger!
                    PoseThumb(flexAxis, splayAxis, rollAxis, 22f, 32f, 44f, 18f, 10f);
                    PoseFinger(Index, IndexRest, flexAxis, splayAxis, 56f + flexPulse * 6f, 68f, 40f, -4f);
                    PoseFinger(Middle, MiddleRest, flexAxis, splayAxis, 66f, 72f, 44f, 2f);
                    PoseFinger(Ring, RingRest, flexAxis, splayAxis, 72f, 76f, 46f, 5f);
                    PoseFinger(Pinky, PinkyRest, flexAxis, splayAxis, 76f, 78f, 48f, 8f);
                    break;

                case MinhHandPose.PaperHold:
                    // Gentle margin pinch holding an evidence sheet (thumb on front right margin, fingers behind)
                    PoseThumb(flexAxis, splayAxis, rollAxis, 14f, 22f, 36f, 12f, 8f);
                    PoseFinger(Index, IndexRest, flexAxis, splayAxis, 24f, 26f, 18f, -6f);
                    PoseFinger(Middle, MiddleRest, flexAxis, splayAxis, 32f, 34f, 22f, 0f);
                    PoseFinger(Ring, RingRest, flexAxis, splayAxis, 44f, 46f, 28f, 4f);
                    PoseFinger(Pinky, PinkyRest, flexAxis, splayAxis, 52f, 54f, 32f, 7f);
                    break;
            }
        }

        private void PoseThumb(Vector3 flexAxis, Vector3 splayAxis, Vector3 rollAxis,
            float flex1, float adduct1, float pronate1, float flex2, float flex3)
        {
            if (Thumb[0] != null)
            {
                // Negative adduct1 swings thumb cleanly INWARD toward index finger to cradle pen/stamp/key!
                Quaternion q1 = Quaternion.AngleAxis(-adduct1, splayAxis) *
                                Quaternion.AngleAxis(flex1, flexAxis) *
                                Quaternion.AngleAxis(pronate1, rollAxis);
                ApplyWorldDelta(Thumb[0], ThumbRest[0], q1);
            }
            if (Thumb[1] != null)
                ApplyWorldDelta(Thumb[1], ThumbRest[1], Quaternion.AngleAxis(flex2, flexAxis) * Quaternion.AngleAxis(-8f, splayAxis));
            if (Thumb[2] != null)
                ApplyWorldDelta(Thumb[2], ThumbRest[2], Quaternion.AngleAxis(flex3, flexAxis));
        }

        private static void PoseFinger(Transform[] chain, Quaternion[] rest, Vector3 flexAxis, Vector3 splayAxis,
            float mcpFlex, float pipFlex, float dipFlex, float splayYaw)
        {
            if (chain[0] != null)
                ApplyWorldDelta(chain[0], rest[0], Quaternion.AngleAxis(splayYaw, splayAxis) * Quaternion.AngleAxis(mcpFlex, flexAxis));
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
            GameObject handTemplate, GameObject penTemplate, GameObject stampTemplate)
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

            penInstance = Instantiate(penTemplate, surfaceRoot, false);
            penInstance.name = "MinhSigningPen_3D";
            penInstance.SetActive(true);
            foreach (var col in penInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            penRenderers = penInstance.GetComponentsInChildren<Renderer>(true);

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
            else if (mode == ActionMode.ManualSign)
            {
                mode = ActionMode.HoverPen;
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

            bool useStamp = stampSwapBlend > 0.5f;
            if (!useStamp)
            {
                // 1) Ballpoint Pen: origin = EXACT steel nib tip, barrel along local +Z!
                // Tilted ergonomically back-right-up so the gleaming navy barrel, brass nose cone & nib read clearly between thumb & index!
                Vector3 barrelDir = (localOut * 0.54f + Vector3.right * 0.64f + Vector3.up * 0.54f).normalized;
                penInstance.transform.localPosition = contactPt;
                penInstance.transform.localRotation = Quaternion.LookRotation(barrelDir, Vector3.up);

                // 2) Minh's Right Hand (shifted slightly back-right so 3.5cm of brass ferrule + navy barrel remain cleanly visible!)
                Vector3 gripPt = contactPt + barrelDir * 0.044f;
                Vector3 handForward = (-localOut * 0.24f + Vector3.left * 0.64f + Vector3.up * 0.73f).normalized;
                Vector3 handUp = (localOut * 0.70f + Vector3.right * 0.50f + Vector3.up * 0.51f).normalized;
                Quaternion handBasis = Quaternion.LookRotation(handForward, handUp);
                float handScale = 0.70f;
                Vector3 tripodPocketLocal = new Vector3(-0.012f, -0.022f, 0.096f) * handScale;
                Vector3 wristLocal = gripPt - handBasis * tripodPocketLocal;

                handInstance.transform.localScale = Vector3.one * handScale;
                handInstance.transform.localPosition = wristLocal;
                handInstance.transform.localRotation = handBasis * Quaternion.Euler(0f, 180f, 0f);
                handRig.ApplyPose(MinhHandPose.TripodPen, flexPulse);
            }
            else
            {
                // 1) Rubber Stamp: origin = center of red rubber face, wooden handle rises along local +Y!
                Quaternion stampRot = Quaternion.FromToRotation(Vector3.up, localOut) * Quaternion.Euler(0f, 8f, 0f);
                stampInstance.transform.localPosition = contactPt;
                stampInstance.transform.localRotation = stampRot;

                // 2) Minh's Right Hand gripping the bulbous turned wooden knob from lower-right (forearm exits bottom-right!)
                Vector3 knobPt = contactPt + localOut * 0.068f;
                Vector3 handForward = (-localOut * 0.34f + Vector3.left * 0.68f + Vector3.up * 0.65f).normalized;
                Vector3 handUp = (localOut * 0.66f + Vector3.right * 0.44f + Vector3.up * 0.61f).normalized;
                Quaternion handBasis = Quaternion.LookRotation(handForward, handUp);
                float handScale = 0.72f;
                Vector3 knobPocketLocal = new Vector3(-0.010f, -0.026f, 0.110f) * handScale;

                handInstance.transform.localScale = Vector3.one * handScale;
                handInstance.transform.localPosition = knobPt - handBasis * knobPocketLocal;
                handInstance.transform.localRotation = handBasis * Quaternion.Euler(0f, 180f, 0f);
                handRig.ApplyPose(MinhHandPose.RubberStamp, flexPulse);
            }
        }

        private void OnDestroy()
        {
            if (handInstance != null) Destroy(handInstance);
            if (penInstance != null) Destroy(penInstance);
            if (stampInstance != null) Destroy(stampInstance);
        }
    }
}
