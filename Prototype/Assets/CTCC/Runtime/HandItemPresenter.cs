using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC
{
    public enum WorldTouchKind
    {
        None = 0,
        PressSwitch = 1,
        DoubleKnock = 2,
        TurnFaucet = 3,
        PickupScoop = 4
    }

    /// <summary>
    /// Renders Minh's currently equipped 3D physical item in first-person (brass gate key,
    /// oxidized Wing-C key, C01 wristband, CH04 cassette tape, or held curved paper/drawing sheets),
    /// provides 3D inspect templates for tools, manages ALL physical world comparison anchors
    /// (AN02 wall clip beside F101 + 2-slot comparison surfaces at Reception, STAFF desk, and Room 101),
    /// drives anatomical world-prop dragging/toggle grasping and close-range tactile fixture reaches,
    /// and syncs stowed Layer B world-sheet visibility.
    /// </summary>
    public sealed class HandItemPresenter : MonoBehaviour
    {
        private enum HeldArchetype
        {
            None = 0,
            GateKey = 1,
            WingCKey = 2,
            Cassette = 3,
            Wristband = 4,
            Paper = 5
        }
        private sealed class AnchorSlotVisual
        {
            public string AnchorId;
            public MeshRenderer SheetRenderer;
            public Material SheetMaterial;
            public GameObject PropFallbackVisual;
            public string CurrentItemId = "";
        }

        private Camera eye;
        private Func<string, Texture> textureLookup;
        private Transform handRoot;
        private GameObject activeHeldModel;
        private GameObject fpHandTemplate;
        private GameObject fpHandInstance;
        private MinhHandRig fpHandRig;
        private MinhHandRig supportRig;
        private Mesh supportSleeve, carrySleeve, bandMesh;
        private bool returningFromTouch;
        private bool CanTransfer => !returningFromTouch && !reducedMotion && !stowingKey &&
            fpHandRig != null && fpHandRig.IsValid && supportRig != null && supportRig.IsValid;
        private string currentItemDefId = "";
        // null means no change queued. The inventory is authoritative immediately,
        // even while the old model is still passing back to the left hand.
        private string pendingVisual;
        private HeldArchetype heldKind;
        private bool reducedMotion, importedGate, importedWing, keyGrip;
        private Vector3 itemGrip, gripAxis, useAxis, usePivot;
        private Vector3 lastThumbGoal, lastIndexGoal;
        private bool stowingKey;
        private float itemHalfDepth;
        private float equipBlend = 1f;
        private float usePulse;
        private float swayPhase;
        private float walkBobPhase;
        private float wallPullback;
        private float gateAnticipate;
        private string focusedTargetId = "";
        private Vector3 lastEyeWorldPos;
        private bool hasEyeWorldPos;
        // DEC-V48-MINH-HANDS-AAA-01: 2nd-order critically damped viewmodel inertia lag spring!
        private Quaternion lastEyeRot = Quaternion.identity;
        private bool hasEyeRot;
        private Vector2 lagOffset;
        private Vector2 lagVelocity;

        // Cached 3D tool templates for PhysicalInspector
        private GameObject gateKeyTemplate;
        private GameObject wingCKeyTemplate;
        private GameObject cassetteTapeTemplate;
        private GameObject wristbandTemplate;
        private Mesh heldPaperMesh;
        private Material brassMat, ironMat, tagPaperMat, heldPaperMat, boardMat, traySteelMat, tapeMat, wristMat;

        // World comparison surfaces (parented to this Bootstrap component so zone reloads restore cleanly without mutating baked scene colliders)
        private GameObject compareClipAn02Root;
        private SceneTarget compareClipAn02Target;
        private GameObject compareDeskStaffRoot;
        private GameObject compareDeskReceptionRoot;
        private GameObject compareDeskWard101Root;
        private GameObject loc08RecoveryDeskRoot;
        private readonly Dictionary<string, AnchorSlotVisual> anchorSlots = new(StringComparer.Ordinal);
        private bool surfacesBuilt;

        // Optional world-sheet visibility tracking when Minh stows a Layer B paper
        private Renderer obs101CSheet;
        private Renderer obs101DSheet;
        private Renderer obsShiftSheet;
        private Renderer obs101BSheet;
        private bool worldSheetsBound;
        private InteractableRig worldProps;
        private GameObject pullHand;
        private MinhHandRig pullRig;
        private Mesh pullSleeve;
        private WorldGripInfo lastWorldGrip;
        private float reach;
        private WorldTouchKind touchKind;
        private Vector3 touchPoint;
        private Vector3 touchNormal;
        private float touchTimer;
        private float touchDuration;

        public string EquippedItemDefId => stowingKey ? "" : pendingVisual ?? currentItemDefId;
        internal bool EquipSettled => pendingVisual == null && equipBlend >= .995f;
#if !CTCC_SHIPPING_BUILD
        internal bool PullVisible => pullHand && pullHand.activeInHierarchy;
        internal string VisibleId => currentItemDefId;
        internal MinhHandRig CarryRig => fpHandRig;
        internal MinhHandRig SupportRig => supportRig;
        internal float EquipProgress => pendingVisual == null ? equipBlend : -equipBlend;
        internal bool SupportVisible => supportRig != null && supportRig.Root.gameObject.activeInHierarchy;
        internal Transform CarryProp => activeHeldModel.transform;
        internal bool ToolVisible => activeHeldModel && activeHeldModel.activeInHierarchy;
        internal Vector3 PullPad => pullRig.Pad(1);
        internal float GripError()
        {
            if (fpHandRig == null || !fpHandRig.IsValid) return float.PositiveInfinity;
            return Mathf.Max(
                Vector3.Distance(fpHandRig.Pad(0), lastThumbGoal),
                Vector3.Distance(fpHandRig.Pad(1), lastIndexGoal));
        }
#endif
        public string PlacedAn02ItemDefId =>
            anchorSlots.TryGetValue(WorldAnchors.An02CompareClip, out var v) ? v.CurrentItemId : "";

        public string PlacedItemAt(string anchorId) =>
            !string.IsNullOrEmpty(anchorId) && anchorSlots.TryGetValue(anchorId, out var v) ? v.CurrentItemId : "";

        public void Initialize(Camera camera, Func<string, Texture> resolveTexture)
        {
            eye = camera;
            textureLookup = resolveTexture;

            handRoot = new GameObject("Minh Held Item Rig").transform;
            handRoot.SetParent(eye.transform, false);
            handRoot.localPosition = new Vector3(0.24f, -0.20f, 0.44f);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            brassMat = MakeMat(lit, "CTCC_HandKeyBrass", new Color(0.64f, 0.50f, 0.26f, 1f), 0.78f, 0.44f);
            ironMat = MakeMat(lit, "CTCC_HandKeyIron", new Color(0.38f, 0.40f, 0.42f, 1f), 0.82f, 0.34f);
            tagPaperMat = MakeMat(lit, "CTCC_HandKeyTag", new Color(0.84f, 0.79f, 0.65f, 1f), 0f, 0.08f);
            heldPaperMat = MakeMat(lit, "CTCC_HeldPaperMat", new Color(0.86f, 0.85f, 0.82f, 1f), 0f, 0.06f);
            heldPaperMat.SetFloat("_Cull", 0f);
            boardMat = MakeMat(lit, "CTCC_CompareBoardMat", new Color(0.24f, 0.19f, 0.15f, 1f), 0f, 0.20f);
            traySteelMat = MakeMat(lit, "CTCC_CompareTraySteel", new Color(0.24f, 0.28f, 0.26f, 1f), 0.55f, 0.36f);
            tapeMat = MakeMat(lit, "CTCC_HandCassetteMat", new Color(0.15f, 0.15f, 0.17f, 1f), 0.12f, 0.28f);
            wristMat = MakeMat(lit, "CTCC_HandWristMat", new Color(0.86f, 0.88f, 0.85f, 1f), 0f, 0.30f);

            gateKeyTemplate = BuildKeyModel("KeyTemplate_Gate", brassMat, includeTag: false);
            gateKeyTemplate.SetActive(false);
            wingCKeyTemplate = BuildKeyModel("KeyTemplate_WingC", ironMat, includeTag: true);
            wingCKeyTemplate.SetActive(false);
            cassetteTapeTemplate = BuildCassetteModel("TapeTemplate_E06a");
            cassetteTapeTemplate.SetActive(false);
            wristbandTemplate = BuildWristbandModel("WristTemplate_C01");
            wristbandTemplate.SetActive(false);
        }

        public void SetReducedMotion(bool reduced)
        {
            reducedMotion = reduced;
            if (reduced)
            {
                usePulse = 0;
                if (pendingVisual != null) SwapVisual(pendingVisual);
                if (supportRig != null && supportRig.Root) supportRig.Root.gameObject.SetActive(false);
                if (touchKind != WorldTouchKind.None) HidePull();
                equipBlend = 1;
                touchKind = WorldTouchKind.None;
                FinishKeyTurn();
            }
        }

        internal void SetFocusedWorldTarget(SceneTarget target) =>
            focusedTargetId = target != null ? (target.id ?? "") : "";

        /// <summary>
        /// Triggers a non-blocking, close-range procedural right-hand reach for single-press world interactions
        /// (light switches, glass knock, faucet twist, battery/mailbox pickup). Pure presentation: never gates input
        /// or moves colliders, skipped in ReducedMotion or beyond 0.90m arm reach.
        /// </summary>
        internal void TriggerWorldTouch(WorldTouchKind kind, Vector3 worldPoint, Vector3 surfaceNormal = default)
        {
            if (reducedMotion || kind == WorldTouchKind.None || eye == null || pullRig == null || !pullRig.IsValid) return;
            if (worldProps != null && worldProps.IsDragging) return;
            Vector3 shoulder = eye.transform.TransformPoint(.18f, -.19f, -.08f);
            Vector3 local = eye.transform.InverseTransformPoint(worldPoint);
            if (local.z < 0.16f || (worldPoint - shoulder).sqrMagnitude > 0.90f * 0.90f) return;

            touchKind = kind;
            touchPoint = worldPoint;
            touchNormal = surfaceNormal.sqrMagnitude > 0.01f
                ? surfaceNormal.normalized
                : (eye.transform.position - worldPoint).normalized;
            touchTimer = 0f;
            touchDuration = kind switch
            {
                WorldTouchKind.DoubleKnock => 0.54f,
                WorldTouchKind.TurnFaucet => 0.46f,
                WorldTouchKind.PickupScoop => 0.40f,
                _ => 0.34f
            };
        }

        /// <summary>
        /// Phase 2.5: Upgrades first-person held keys & Physical Inspector key templates to the sculpted Blender 4.5 FBX meshes!
        /// </summary>
        public void SetBlenderKeyTemplates(GameObject gateKeyAsset, GameObject wingCKeyAsset)
        {
            if (gateKeyAsset != null)
            {
                if (gateKeyTemplate != null) Destroy(gateKeyTemplate);
                gateKeyTemplate = Instantiate(gateKeyAsset, transform, false);
                gateKeyTemplate.name = "KeyTemplate_Gate_Blender";
                importedGate = true;
                foreach (var col in gateKeyTemplate.GetComponentsInChildren<Collider>(true)) Destroy(col);
                gateKeyTemplate.SetActive(false);
            }
            if (wingCKeyAsset != null)
            {
                if (wingCKeyTemplate != null) Destroy(wingCKeyTemplate);
                wingCKeyTemplate = Instantiate(wingCKeyAsset, transform, false);
                wingCKeyTemplate.name = "KeyTemplate_WingC_Blender";
                importedWing = true;
                foreach (var col in wingCKeyTemplate.GetComponentsInChildren<Collider>(true)) Destroy(col);
                wingCKeyTemplate.SetActive(false);
            }
            if (!string.IsNullOrEmpty(currentItemDefId) &&
                (currentItemDefId == BackpackCatalog.GateKey || currentItemDefId == BackpackCatalog.WingCKey))
            {
                RebuildHeldVisual();
            }
        }

        /// <summary>
        /// DEC-V39: Mounts Minh's articulated 19-bone first-person right hand gripping equipped keys, tools & evidence sheets!
        /// </summary>
        public void SetMinhHandTemplate(GameObject handAsset, GameObject leftAsset = null)
        {
            ReleasePullRig();
            if (supportRig != null && supportRig.Root) Destroy(supportRig.Root.gameObject);
            if (supportSleeve) Destroy(supportSleeve);
            supportRig = null;
            fpHandTemplate = handAsset;
            if (fpHandInstance != null)
            {
                Destroy(fpHandInstance);
                fpHandInstance = null;
                fpHandRig = null;
            }
            if (fpHandTemplate == null || handRoot == null) return;
            fpHandInstance = Instantiate(fpHandTemplate, handRoot, false);
            fpHandInstance.name = "MinhEquippedHand_FP";
            foreach (var col in fpHandInstance.GetComponentsInChildren<Collider>(true)) Destroy(col);
            fpHandInstance.SetActive(true);
            fpHandRig = MinhHandRig.Bind(fpHandInstance.transform);
            if (carrySleeve) Destroy(carrySleeve);
            carrySleeve = null;
            MinhSigningHandController.ContinueJacketToElbow(fpHandInstance, fpHandRig,
                fpHandInstance.transform.TransformDirection(.10f, -.25f, 1), ref carrySleeve);
            if (leftAsset != null)
            {
                var support = Instantiate(leftAsset, handRoot, false);
                support.name = "Minh · Present from left";
                foreach (var col in support.GetComponentsInChildren<Collider>(true)) Destroy(col);
                supportRig = MinhHandRig.Bind(support.transform, isLeftHand: true);
                if (supportRig.IsValid)
                    MinhSigningHandController.ContinueJacketToElbow(support, supportRig,
                        support.transform.TransformDirection(-.20f, -.35f, 1), ref supportSleeve);
                support.SetActive(false);
            }
            pullHand = Instantiate(fpHandTemplate, eye.transform, false);
            pullHand.name = "Minh · World grip";
            foreach (var col in pullHand.GetComponentsInChildren<Collider>(true)) Destroy(col);
            pullRig = MinhHandRig.Bind(pullHand.transform);
            MinhSigningHandController.ContinueJacketToElbow(pullHand, pullRig,
                pullHand.transform.TransformDirection(.23f, -.36f, 1), ref pullSleeve);
            pullHand.SetActive(false);
            PositionFpHandForCurrentItem();
        }

        private void PositionFpHandForCurrentItem()
        {
            if (fpHandInstance == null || fpHandRig == null || !fpHandRig.IsValid) return;
            if (!activeHeldModel) return;
            var item = activeHeldModel.transform;
            bool wing = currentItemDefId == BackpackCatalog.WingCKey;
            keyGrip = wing || currentItemDefId == BackpackCatalog.GateKey;
            bool imported = wing ? importedWing : importedGate;
            Vector3 grip;
            useAxis = Vector3.right;

            if (keyGrip)
            {
                heldKind = wing ? HeldArchetype.WingCKey : HeldArchetype.GateKey;
                // Natural mid-pronated lateral key orientation: shaft + bit extend forward-left toward lock,
                // flat bow faces up-left for the thumb pad while curled index supports from below!
                Vector3 shaftDir = new Vector3(-0.46f, 0.22f, 0.86f).normalized;
                Vector3 bowNormal = Vector3.ProjectOnPlane(new Vector3(-0.34f, 0.88f, -0.34f), shaftDir).normalized;
                if (imported)
                {
                    // The two imports have different bow faces and the wing key also carries a tag.
                    item.localRotation = Quaternion.LookRotation(wing ? -bowNormal : bowNormal, -shaftDir);
                    item.localPosition = new Vector3(-0.010f, 0.012f, 0.018f);
                    grip = new Vector3(wing ? -.013f : .0105f, .033f, wing ? 0 : -.0025f);
                }
                else
                {
                    item.localRotation = Quaternion.LookRotation(shaftDir, bowNormal);
                    item.localPosition = new Vector3(-0.010f, 0.012f, 0.018f);
                    grip = new Vector3(.016f, 0f, -.040f);
                }
                useAxis = shaftDir;
                gripAxis = bowNormal;
                itemHalfDepth = imported ? (wing ? .002f : .0025f) * item.localScale.z : .0025f;
            }
            else if (currentItemDefId == BackpackCatalog.Ch04Tape)
            {
                heldKind = HeldArchetype.Cassette;
                item.localPosition = new Vector3(-0.012f, 0.004f, 0.014f);
                item.localRotation = Quaternion.Euler(14f, -22f, 6f);
                grip = new Vector3(0.036f, -0.006f, 0f);
                gripAxis = item.localRotation * Vector3.forward;
                if (gripAxis.z < 0f) gripAxis = -gripAxis;
                itemHalfDepth = 0.007f;
            }
            else if (currentItemDefId == BackpackCatalog.Ch02Wristband)
            {
                heldKind = HeldArchetype.Wristband;
                item.localPosition = new Vector3(-0.008f, 0.006f, 0.012f);
                item.localRotation = Quaternion.Euler(32f, -18f, 10f);
                grip = new Vector3(.021f, .003f, 0);
                gripAxis = item.localRotation * Vector3.forward;
                if (gripAxis.z < 0f) gripAxis = -gripAxis;
                itemHalfDepth = .0188f;
            }
            else
            {
                heldKind = HeldArchetype.Paper;
                item.localPosition = new Vector3(-0.022f, 0.012f, 0.024f);
                item.localRotation = Quaternion.Euler(15f, -18f, 5f);
                // Held paper mesh is built directly in metres (18 x 24 cm). Grip right margin 36% up from bottom!
                grip = new Vector3(0.078f, -0.032f, 0f);
                gripAxis = item.localRotation * Vector3.forward;
                if (gripAxis.z < 0f) gripAxis = -gripAxis;
                itemHalfDepth = 0;
            }

            itemGrip = handRoot.InverseTransformPoint(item.TransformPoint(grip));
            usePivot = keyGrip
                ? item.localPosition + (imported && !wing ? item.localRotation * Vector3.back * (0.0025f * item.localScale.z) : Vector3.zero)
                : itemGrip;
            // SyncState can run after Update. Never show one frame of a closed fist at the old mount.
            if (equipBlend < 1f) handRoot.localPosition = new Vector3(0, -.50f, .32f);
            else PoseHeldHand(0, 0, 1);
            if (supportRig != null) supportRig.Root.gameObject.SetActive(false);
        }

        // Timing refers to the same item-relative event on both sides. The carrier
        // never releases until the receiving index AND opposing thumb have closed.
        private void PoseHeldHand(float pressure, float roll, float t)
        {
            var rig = fpHandRig;
            var root = rig.Root;
            var item = activeHeldModel.transform;
            root.localScale = Vector3.one * .84f;
            float approach = HandKinematics.Reach((t - .10f) / .40f);
            float shape = HandKinematics.Reach((t - .16f) / .38f);
            float index = HandKinematics.Reach((t - .35f) / .18f);
            float middle = HandKinematics.Reach((t - .36f) / .19f);
            float thumb = HandKinematics.Reach((t - .39f) / .20f);
            float ring = HandKinematics.Reach((t - .40f) / .20f);
            float little = HandKinematics.Reach((t - .42f) / .20f);
            float aim = HandKinematics.Reach((t - .14f) / .20f);
            float gap = .012f * (1 - index);
            float oppose = .016f * (1 - thumb) - .00055f * pressure;
            float life = reducedMotion ? 0 : swayPhase * .55f;
            Vector3 center = handRoot.TransformPoint(itemGrip);
            Vector3 normal = handRoot.TransformDirection(gripAxis).normalized;
            Vector3 rear = keyGrip ? -normal : normal;
            Vector3 pole = handRoot.right * .55f - rear * .65f + handRoot.up * .35f;

            if (keyGrip)
            {
                root.localRotation = Quaternion.LookRotation(new Vector3(.62f, -.28f, -.73f), new Vector3(.64f, .66f, .39f));
                rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.KeyPinch,
                    .92f, pressure, roll, life);
                lastIndexGoal = center + rear * (itemHalfDepth + (heldKind == HeldArchetype.GateKey ? .0085f : .0068f));
                lastThumbGoal = center - rear * (itemHalfDepth + (heldKind == HeldArchetype.GateKey ? .0112f : .0096f) + oppose)
                    - handRoot.TransformDirection(useAxis) * .001f;
                root.position += lastIndexGoal - rig.Pad(1) + rear * .0024f;
                if (shape < 1) rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.KeyPinch,
                    .92f * shape, pressure, roll, life, (1 - shape) * 8);
                rig.SeatFinger(1, lastIndexGoal + rear * gap, rear, aim, 12);
                rig.SeatThumb(lastThumbGoal, normal, pole, aim, 12 + pressure * 3);
            }
            else if (heldKind == HeldArchetype.Cassette)
            {
                root.localRotation = Quaternion.LookRotation(new Vector3(.84f, -.22f, -.50f), new Vector3(.46f, .42f, .78f));
                rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.CassetteCradle, .90f, pressure, roll, life);
                Vector3 back = item.TransformPoint(.017f, .004f, .0154f);
                root.position += back - rig.Pad(2) - item.right * .004f - item.up * .003f;
                if (shape < 1) rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.CassetteCradle,
                    .90f * shape, pressure, roll, life, (1 - shape) * 7);
                lastIndexGoal = item.TransformPoint(.026f, .0382f, .001f);
                lastThumbGoal = item.TransformPoint(.034f, -.006f, -.014f - oppose);
                rig.SeatFinger(1, lastIndexGoal + item.up * gap, item.up, aim, 9);
                rig.SeatFinger(2, back + rear * (.012f * (1 - middle)), rear, aim, 4);
                rig.SeatFinger(3, item.TransformPoint(.024f, -.016f, .0145f + .012f * (1 - ring)), rear, aim, 3);
                rig.SeatFinger(4, item.TransformPoint(.042f, -.037f - .009f * (1 - little), .009f + gap), -item.up, aim, 8);
                rig.SeatThumb(lastThumbGoal, -rear, pole, aim, 16);
            }
            else
            {
                bool band = heldKind == HeldArchetype.Wristband;
                root.localRotation = Quaternion.LookRotation(new Vector3(.84f, -.32f, -.44f), new Vector3(.38f, .34f, .86f));
                rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.PaperHold, .87f, pressure, roll, life);
                lastIndexGoal = center + rear * (itemHalfDepth + (band ? .0041f : .0055f));
                lastThumbGoal = center - rear * (itemHalfDepth + (band ? .014f : .0072f) + oppose) - item.right * (band ? .001f : .004f);
                root.position += lastIndexGoal - rig.Pad(1) - item.right * (band ? .024f : .015f) - item.forward * .006f + item.up * .004f;
                if (shape < 1) rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.PaperHold,
                    .87f * shape, pressure, roll, life, (1 - shape) * 6);
                rig.SeatFinger(1, lastIndexGoal + rear * gap, rear, aim, -5);
                if (band)
                {
                    rig.SeatFinger(2, item.TransformPoint(.013f, -.016f, .026f + gap), rear, middle);
                    rig.SeatFinger(3, item.TransformPoint(.025f, -.027f, .009f + gap), -item.up, ring);
                }
                else
                {
                    rig.SeatFinger(2, item.TransformPoint(.063f, -.055f, .0087f + gap), rear, middle, -4);
                    rig.SeatFinger(3, item.TransformPoint(.073f, -.079f, .008f + gap), rear, ring);
                    rig.SeatFinger(4, item.TransformPoint(.084f, -.101f, .006f + gap), rear, little, 5);
                }
                rig.SeatThumb(lastThumbGoal, -rear, pole, aim, 11);
            }

            // The receiving wrist travels independently of the prop. Back the fingers
            // away from the edge first, then rotate the palm into opposition.
            float outwards = 1 - approach;
            Vector3 entry = handRoot.TransformDirection(.215f, -.255f * outwards, -.043f);
            if (heldKind == HeldArchetype.Cassette)
                entry = item.right * .215f - handRoot.up * (.255f * outwards);
            root.position += entry * outwards;
            HandKinematics.Forearm(rig, eye.transform.TransformPoint(.19f, -.22f, -.08f),
                eye.transform.right - eye.transform.up, 25f);
        }

        private void PoseSupport(float t)
        {
            var rig = supportRig;
            var root = rig.Root;
            var item = activeHeldModel.transform;
            root.localScale = Vector3.one * .84f;
            float release = HandKinematics.Reach((t - .635f) / .155f);
            float retract = HandKinematics.Reach((t - .68f) / .29f);
            float hold = 1 - HandKinematics.Reach((t - .765f) / .15f);
            Vector3 rear = handRoot.TransformDirection(gripAxis) * (keyGrip ? -1 : 1);
            bool imported = heldKind == HeldArchetype.GateKey ? importedGate : importedWing;
            Vector3 anchor = heldKind switch
            {
                HeldArchetype.Paper => item.TransformPoint(-.074f, -.057f, -.0064f),
                HeldArchetype.Cassette => item.TransformPoint(-.037f, -.006f, 0),
                HeldArchetype.Wristband => item.TransformPoint(-.021f, .002f, 0),
                _ => imported ? item.TransformPoint(0, -.015f, heldKind == HeldArchetype.GateKey ? -.0025f : 0)
                              : item.TransformPoint(0, 0, .025f)
            };
            float depth = keyGrip ? .003f : itemHalfDepth;
            bool band = heldKind == HeldArchetype.Wristband;
            Vector3 index = anchor + rear * (depth + (keyGrip ? .007f : band ? .0041f : .0055f));
            Vector3 thumb = anchor - rear * (depth + (band ? .014f : keyGrip ? .0048f : .0072f) + .015f * release);
            if (keyGrip)
                root.localRotation = Quaternion.LookRotation(new Vector3(-.83f, -.25f, -.48f), new Vector3(-.52f, .74f, .4f));
            // Mirror in the plane of the prop. A tilted
            // card otherwise moves the left CMC behind the card, out of reach.
            else
            {
                root.rotation = Quaternion.LookRotation(
                    Vector3.Reflect(handRoot.TransformDirection(.84f, -.32f, -.44f), item.right),
                    Vector3.Reflect(handRoot.TransformDirection(.38f, .34f, .86f), item.right));
            }
            var pose = keyGrip ? MinhHandPose.KeyPinch : MinhHandPose.PaperHold;
            rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, pose, .87f);
            root.position += index - rig.Pad(1);
            if (!keyGrip) root.position += item.right * (band ? .024f : .015f) - rear * .006f + item.up * .004f;
            if (hold < 1) rig.ApplyBlendedPose(MinhHandPose.RelaxedLower, pose, .87f * hold, 0, 0, 0, (1 - hold) * 6);
            rig.SeatFinger(1, index + rear * (.013f * release), rear, hold);
            if (!keyGrip)
                rig.SeatFinger(2, index + item.right * .008f - item.up * .022f + rear * .002f, rear, hold);
            rig.SeatThumb(thumb, -rear, -handRoot.right * .55f - rear * .65f + handRoot.up * .35f, hold, 12);
            root.position += handRoot.TransformDirection(-.28f * retract, -.31f * retract, -.10f * retract);
            HandKinematics.Forearm(rig, eye.transform.TransformPoint(-.19f, -.22f, -.08f),
                -eye.transform.right - eye.transform.up, 31);
        }

        public GameObject GetInspectTemplate(string itemDefId) => itemDefId switch
        {
            BackpackCatalog.GateKey => gateKeyTemplate,
            BackpackCatalog.WingCKey => wingCKeyTemplate,
            BackpackCatalog.Ch04Tape => cassetteTapeTemplate,
            BackpackCatalog.Ch02Wristband => wristbandTemplate,
            _ => null
        };

        public void TriggerUseAnimation()
        {
            if (!reducedMotion && !stowingKey && pendingVisual == null) usePulse = 1f;
        }

        // T02 has already committed and stowed the key. The visible follow-through
        // lives only here, never in the backpack, slot badges, or the save.
        internal void PlayCommittedGateTurn()
        {
            if (reducedMotion || !handRoot || !gateKeyTemplate || reach > 0 || currentItemDefId != "") return;
            stowingKey = true;
            currentItemDefId = BackpackCatalog.GateKey;
            RebuildHeldVisual();
            handRoot.gameObject.SetActive(true);
            equipBlend = usePulse = 1;
        }

        private void FinishKeyTurn()
        {
            if (!stowingKey) return;
            stowingKey = false;
            currentItemDefId = "";
            RebuildHeldVisual();
            if (handRoot) handRoot.gameObject.SetActive(false);
        }

        public void SyncState(Investigation state, HospitalScene scene, bool hideViewModel)
        {
            worldProps = hideViewModel || scene == null ? null : scene.interactables;
            if (!worldProps) HidePull();
            var equipped = InventoryService.GetEquipped(state);
            string targetId = hideViewModel || equipped == null ? "" : equipped.itemDefId;
            if (stowingKey)
            {
                if (hideViewModel || equipped != null || state == null || !state.Happened("CH01-T02")) FinishKeyTurn();
                else targetId = BackpackCatalog.GateKey;
            }
            if (string.Equals(targetId, currentItemDefId, StringComparison.Ordinal))
                pendingVisual = null;
            else if (!hideViewModel && targetId != "" && CanTransfer && activeHeldModel &&
                     activeHeldModel.activeInHierarchy && equipBlend > .05f)
            {
                pendingVisual = targetId;
                usePulse = 0;
            }
            else
                SwapVisual(targetId);
            if (handRoot != null)
                handRoot.gameObject.SetActive(!hideViewModel && reach <= 0 && touchKind == WorldTouchKind.None && activeHeldModel != null);

            EnsureComparisonSurfaces(scene);
            SyncComparisonSurfaces(state, scene);
            SyncWorldStowedSheets(state, scene);
        }

        public void ResetWorldBindings()
        {
            FinishKeyTurn();
            worldProps = null;
            HidePull();
            worldSheetsBound = false;
            obs101BSheet = obs101CSheet = obs101DSheet = obsShiftSheet = null;
        }

        private void SwapVisual(string itemId)
        {
            pendingVisual = null;
            currentItemDefId = itemId;
            RebuildHeldVisual();
        }

        private void RebuildHeldVisual()
        {
            if (activeHeldModel != null)
            {
                activeHeldModel.SetActive(false);
                Destroy(activeHeldModel);
                activeHeldModel = null;
            }
            returningFromTouch = false;
            usePulse = 0f;
            hasEyeWorldPos = hasEyeRot = false;
            lagOffset = lagVelocity = Vector2.zero;
            if (supportRig != null) supportRig.Root.gameObject.SetActive(false);
            if (string.IsNullOrEmpty(currentItemDefId) || handRoot == null) return;

            if (currentItemDefId == BackpackCatalog.GateKey)
            {
                activeHeldModel = Instantiate(gateKeyTemplate, handRoot, false);
                activeHeldModel.name = "Held_GateKey";
                activeHeldModel.SetActive(true);
                activeHeldModel.transform.localPosition = Vector3.zero;
                activeHeldModel.transform.localRotation = Quaternion.Euler(14f, -28f, 18f);
                activeHeldModel.transform.localScale = Vector3.one * 0.92f;
            }
            else if (currentItemDefId == BackpackCatalog.WingCKey)
            {
                activeHeldModel = Instantiate(wingCKeyTemplate, handRoot, false);
                activeHeldModel.name = "Held_WingCKey";
                activeHeldModel.SetActive(true);
                activeHeldModel.transform.localPosition = Vector3.zero;
                activeHeldModel.transform.localRotation = Quaternion.Euler(16f, -32f, 14f);
                activeHeldModel.transform.localScale = Vector3.one * 0.92f;
            }
            else if (currentItemDefId == BackpackCatalog.Ch04Tape)
            {
                activeHeldModel = Instantiate(cassetteTapeTemplate, handRoot, false);
                activeHeldModel.name = "Held_CassetteTape";
                activeHeldModel.SetActive(true);
                activeHeldModel.transform.localPosition = new Vector3(-0.01f, -0.01f, 0.02f);
                activeHeldModel.transform.localRotation = Quaternion.Euler(18f, -22f, 8f);
            }
            else if (currentItemDefId == BackpackCatalog.Ch02Wristband)
            {
                activeHeldModel = Instantiate(wristbandTemplate, handRoot, false);
                activeHeldModel.name = "Held_WristbandC01";
                activeHeldModel.SetActive(true);
                activeHeldModel.transform.localPosition = Vector3.zero;
                activeHeldModel.transform.localRotation = Quaternion.Euler(20f, -18f, 10f);
            }
            else
            {
                var def = BackpackCatalog.Get(currentItemDefId);
                if (def != null)
                {
                    var tex = !string.IsNullOrEmpty(def.FrontTexture) ? textureLookup?.Invoke(def.FrontTexture) : null;
                    activeHeldModel = BuildHeldPaperVisual(def.ShortLabel, tex);
                    activeHeldModel.transform.SetParent(handRoot, false);
                    activeHeldModel.transform.localPosition = new Vector3(-0.02f, -0.02f, 0.04f);
                    activeHeldModel.transform.localRotation = Quaternion.Euler(22f, -18f, 8f);
                }
            }
            equipBlend = reducedMotion || stowingKey ? 1f : 0f;
            PositionFpHandForCurrentItem();
        }

        private GameObject BuildHeldPaperVisual(string label, Texture tex)
        {
            if (heldPaperMesh == null)
                heldPaperMesh = BuildCurvedHeldPaperMesh(0.18f, 0.24f);
            var go = new GameObject("HeldPaper_" + label);
            go.AddComponent<MeshFilter>().sharedMesh = heldPaperMesh;
            var mr = go.AddComponent<MeshRenderer>();
            heldPaperMat.SetTexture("_BaseMap", tex != null ? tex : Texture2D.whiteTexture);
            mr.sharedMaterial = heldPaperMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // Subdivided 8x10 paper mesh in real metres (18x24 cm): flat at Minh's right-margin thumb/index pinch,
        // subtly draped forward under gravity toward the unsupported top-left corner so it reads as real paper!
        private static Mesh BuildCurvedHeldPaperMesh(float width, float height)
        {
            const int cols = 8, rows = 10;
            var verts = new Vector3[(cols + 1) * (rows + 1)];
            var uvs = new Vector2[verts.Length];
            var tris = new int[cols * rows * 6];
            int vi = 0;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = (v - 0.5f) * height;
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float x = (u - 0.5f) * width;
                    // Distance from right-margin pinch anchor (u=0.93, v=0.36)
                    float du = Mathf.Max(0f, 0.93f - u);
                    float dv = Mathf.Max(0f, v - 0.34f);
                    float lowerCurl = Mathf.Max(0f, 0.28f - v);
                    // Gentle natural paper sag forward (-Z toward camera) at free top-left & soft camber along right edge
                    float zBow = -(du * du * 0.0085f + dv * dv * 0.0095f + du * dv * 0.0075f) + lowerCurl * lowerCurl * 0.004f;
                    verts[vi] = new Vector3(x, y, zBow);
                    uvs[vi] = new Vector2(u, v);
                    vi++;
                }
            }
            int ti = 0;
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int i0 = r * stride + c;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    // Front face (-Z normal toward camera, matching Unity Quad winding!)
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }
            var mesh = new Mesh { name = "CTCC_CurvedHeldPaper", vertices = verts, uv = uvs, triangles = tris };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private GameObject BuildKeyModel(string name, Material metal, bool includeTag)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);

            AddPart(root, "BowTop", PrimitiveType.Cube, new Vector3(0, 0, -0.056f), new Vector3(0.036f, 0.005f, 0.007f), metal);
            AddPart(root, "BowBottom", PrimitiveType.Cube, new Vector3(0, 0, -0.024f), new Vector3(0.036f, 0.005f, 0.007f), metal);
            AddPart(root, "BowLeft", PrimitiveType.Cube, new Vector3(-0.016f, 0, -0.040f), new Vector3(0.007f, 0.005f, 0.036f), metal);
            AddPart(root, "BowRight", PrimitiveType.Cube, new Vector3(0.016f, 0, -0.040f), new Vector3(0.007f, 0.005f, 0.036f), metal);

            var collar = AddPart(root, "Collar", PrimitiveType.Cylinder, new Vector3(0, 0, -0.015f), new Vector3(0.012f, 0.005f, 0.012f), metal);
            collar.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var shaft = AddPart(root, "Shaft", PrimitiveType.Cylinder, new Vector3(0, 0, 0.028f), new Vector3(0.0075f, 0.044f, 0.0075f), metal);
            shaft.transform.localRotation = Quaternion.Euler(90f, 0, 0);

            AddPart(root, "BitMain", PrimitiveType.Cube, new Vector3(0.011f, 0, 0.052f), new Vector3(0.018f, 0.0042f, 0.024f), metal);
            AddPart(root, "BitNotch", PrimitiveType.Cube, new Vector3(0.015f, 0, 0.044f), new Vector3(0.008f, 0.0044f, 0.006f), metal);
            AddPart(root, "BitTip", PrimitiveType.Cube, new Vector3(0.013f, 0, 0.064f), new Vector3(0.013f, 0.0042f, 0.007f), metal);

            if (includeTag)
            {
                var wire = AddPart(root, "TagRing", PrimitiveType.Cube, new Vector3(-0.022f, 0, -0.050f), new Vector3(0.016f, 0.002f, 0.003f), ironMat);
                wire.transform.localRotation = Quaternion.Euler(0, 26f, 0);
                var tag = AddPart(root, "TagCard", PrimitiveType.Cube, new Vector3(-0.040f, -0.002f, -0.062f), new Vector3(0.030f, 0.002f, 0.020f), tagPaperMat);
                tag.transform.localRotation = Quaternion.Euler(8f, 22f, -6f);
            }

            return root;
        }

        private GameObject BuildCassetteModel(string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            AddPart(root, "Shell", PrimitiveType.Cube, Vector3.zero, new Vector3(0.10f, 0.064f, 0.014f), tapeMat);
            AddPart(root, "Label", PrimitiveType.Cube, new Vector3(0f, 0.006f, -0.0075f), new Vector3(0.082f, 0.034f, 0.002f), tagPaperMat);
            var reelL = AddPart(root, "ReelL", PrimitiveType.Cylinder, new Vector3(-0.022f, -0.004f, -0.008f), new Vector3(0.016f, 0.002f, 0.016f), ironMat);
            reelL.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var reelR = AddPart(root, "ReelR", PrimitiveType.Cylinder, new Vector3(0.022f, -0.004f, -0.008f), new Vector3(0.016f, 0.002f, 0.016f), ironMat);
            reelR.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            return root;
        }

        private GameObject BuildWristbandModel(string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            // Closed 1.4 mm wall with independent inside and outside faces. The
            // two lips and the open centre remain visible as the wrist rolls.
            const int segments = 48;
            var vertices = new Vector3[segments * 4];
            var triangles = new int[segments * 24];
            int at = 0;
            for (int i = 0; i < segments; ++i)
            {
                float a = i * (2 * Mathf.PI / segments);
                int start = i * 4, next = ((i + 1) % segments) * 4;
                for (int j = 0; j < 4; ++j)
                {
                    float inset = j >= 2 ? .0014f : 0;
                    vertices[start + j] = new Vector3((.034f - inset) * Mathf.Cos(a),
                        j == 1 || j == 2 ? .012f : -.012f, (.024f - inset) * Mathf.Sin(a));
                    int k = (j + 1) % 4;
                    triangles[at++] = start + j; triangles[at++] = start + k; triangles[at++] = next + j;
                    triangles[at++] = next + j; triangles[at++] = start + k; triangles[at++] = next + k;
                }
            }
            bandMesh = new Mesh { name = "Minh · Wristband", vertices = vertices, triangles = triangles };
            bandMesh.RecalculateNormals();
            bandMesh.RecalculateBounds();
            var loop = new GameObject("BandOuter");
            loop.transform.SetParent(root.transform, false);
            loop.AddComponent<MeshFilter>().sharedMesh = bandMesh;
            loop.AddComponent<MeshRenderer>().sharedMaterial = wristMat;
            AddPart(root, "InsertCard", PrimitiveType.Cube, new Vector3(0f, 0f, -0.025f), new Vector3(0.038f, 0.018f, 0.004f), tagPaperMat);
            AddPart(root, "SnapClasp", PrimitiveType.Cube, new Vector3(0f, 0f, 0.024f), new Vector3(0.012f, 0.014f, 0.008f), ironMat);
            return root;
        }

        private void EnsureComparisonSurfaces(HospitalScene scene)
        {
            if (surfacesBuilt || scene == null) return;
            surfacesBuilt = true;
            var lit = Shader.Find("Universal Render Pipeline/Lit");

            // 1) AN02 Physical Comparison Clip tightly beside F101 in Room 101 (z = 5.79, right next to F101 at z = 5.50)
            compareClipAn02Root = new GameObject("AN02_ComparisonClipAnchor");
            compareClipAn02Root.transform.SetParent(transform, false);
            compareClipAn02Root.transform.position = new Vector3(5.724f, 1.365f, 5.79f);
            compareClipAn02Root.transform.rotation = Quaternion.LookRotation(Vector3.right);
            AddPart(compareClipAn02Root, "ClipBacking", PrimitiveType.Cube, new Vector3(0, 0, 0.004f), new Vector3(0.236f, 0.324f, 0.010f), boardMat);
            AddPart(compareClipAn02Root, "MetalSpringClip", PrimitiveType.Cube, new Vector3(0, 0.145f, 0.014f), new Vector3(0.088f, 0.032f, 0.014f), ironMat);
            RegisterVerticalSlot(compareClipAn02Root.transform, WorldAnchors.An02CompareClip, new Vector3(0, -0.008f, 0.014f), new Vector2(0.214f, 0.285f), lit);
            compareClipAn02Target = AddSurfaceTarget(compareClipAn02Root.transform, "COMPARE_CLIP_AN02", "Kẹp đối chiếu cạnh F101",
                new Vector3(0, 0, 0.035f), new Vector3(0.30f, 0.38f, 0.14f), frontOnly: true);

            // 2) STAFF Nursing Desk 2-slot physical comparison surface (x = 0.88, y = 0.926, z = 3.55 & 3.85; player stands west at x ~ -0.15 looking +X)
            compareDeskStaffRoot = new GameObject("STAFF_ComparisonDeskAnchor");
            compareDeskStaffRoot.transform.SetParent(transform, false);
            compareDeskStaffRoot.transform.position = new Vector3(0.88f, 0.926f, 3.70f);
            compareDeskStaffRoot.transform.rotation = Quaternion.LookRotation(Vector3.right);
            AddPart(compareDeskStaffRoot, "StaffMatBase", PrimitiveType.Cube, new Vector3(0f, 0.002f, 0f), new Vector3(0.62f, 0.005f, 0.30f), boardMat);
            RegisterFlatSlot(compareDeskStaffRoot.transform, WorldAnchors.StaffDeskLeft, new Vector3(-0.15f, 0.008f, 0f), new Vector2(0.21f, 0.27f), lit);
            RegisterFlatSlot(compareDeskStaffRoot.transform, WorldAnchors.StaffDeskRight, new Vector3(0.15f, 0.008f, 0f), new Vector2(0.21f, 0.27f), lit);
            AddSurfaceTarget(compareDeskStaffRoot.transform, "COMPARE_DESK_STAFF", "Bàn đối chiếu điều dưỡng (2 ô)",
                new Vector3(0f, 0.08f, 0f), new Vector3(0.64f, 0.18f, 0.34f), frontOnly: false);

            // 3) Reception Counter 2-slot physical comparison surface (far half of the open north end, clear of F101 and the glass)
            compareDeskReceptionRoot = new GameObject("RECEPTION_ComparisonDeskAnchor");
            compareDeskReceptionRoot.transform.SetParent(transform, false);
            compareDeskReceptionRoot.transform.position = new Vector3(1.47f, 1.128f, -1.62f);
            compareDeskReceptionRoot.transform.rotation = Quaternion.LookRotation(Vector3.left);
            AddPart(compareDeskReceptionRoot, "ReceptionMatBase", PrimitiveType.Cube, new Vector3(0f, 0.002f, 0f), new Vector3(0.62f, 0.005f, 0.30f), boardMat);
            RegisterFlatSlot(compareDeskReceptionRoot.transform, WorldAnchors.ReceptionDeskLeft, new Vector3(-0.15f, 0.008f, 0f), new Vector2(0.21f, 0.27f), lit);
            RegisterFlatSlot(compareDeskReceptionRoot.transform, WorldAnchors.ReceptionDeskRight, new Vector3(0.15f, 0.008f, 0f), new Vector2(0.21f, 0.27f), lit);
            AddSurfaceTarget(compareDeskReceptionRoot.transform, "COMPARE_DESK_RECEPTION", "Mặt quầy đối chiếu (2 ô)",
                new Vector3(0f, 0.08f, 0f), new Vector3(0.64f, 0.18f, 0.34f), frontOnly: false);

            // 4) Room 101 2-slot physical examination & CH02 drawing assembly tray table (south wall clear space: 7.08, 0, 2.26)
            compareDeskWard101Root = new GameObject("WARD101_ComparisonTableAnchor");
            compareDeskWard101Root.transform.SetParent(transform, false);
            compareDeskWard101Root.transform.position = new Vector3(7.08f, 0f, 2.26f);
            compareDeskWard101Root.transform.rotation = Quaternion.LookRotation(Vector3.back);
            // Vintage steel tray table legs + rimmed top (pure visual, zero solid collider so NavMesh & ActiveWardColliders stay untouched)
            AddPart(compareDeskWard101Root, "TableTop", PrimitiveType.Cube, new Vector3(0f, 0.78f, 0f), new Vector3(0.68f, 0.022f, 0.36f), traySteelMat);
            AddPart(compareDeskWard101Root, "TableMat", PrimitiveType.Cube, new Vector3(0f, 0.793f, 0f), new Vector3(0.62f, 0.006f, 0.31f), boardMat);
            AddPart(compareDeskWard101Root, "LegFL", PrimitiveType.Cylinder, new Vector3(-0.30f, 0.39f, -0.14f), new Vector3(0.022f, 0.39f, 0.022f), ironMat);
            AddPart(compareDeskWard101Root, "LegFR", PrimitiveType.Cylinder, new Vector3(0.30f, 0.39f, -0.14f), new Vector3(0.022f, 0.39f, 0.022f), ironMat);
            AddPart(compareDeskWard101Root, "LegBL", PrimitiveType.Cylinder, new Vector3(-0.30f, 0.39f, 0.14f), new Vector3(0.022f, 0.39f, 0.022f), ironMat);
            AddPart(compareDeskWard101Root, "LegBR", PrimitiveType.Cylinder, new Vector3(0.30f, 0.39f, 0.14f), new Vector3(0.022f, 0.39f, 0.022f), ironMat);
            AddPart(compareDeskWard101Root, "LowerShelf", PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.62f, 0.014f, 0.30f), traySteelMat);
            RegisterFlatSlot(compareDeskWard101Root.transform, WorldAnchors.Ward101TableLeft, new Vector3(-0.155f, 0.800f, 0f), new Vector2(0.22f, 0.27f), lit);
            RegisterFlatSlot(compareDeskWard101Root.transform, WorldAnchors.Ward101TableRight, new Vector3(0.155f, 0.800f, 0f), new Vector2(0.22f, 0.27f), lit);
            AddSurfaceTarget(compareDeskWard101Root.transform, "COMPARE_DESK_101", "Bàn đối chiếu & ghép hồ sơ (2 ô)",
                new Vector3(0f, 0.86f, 0f), new Vector3(0.68f, 0.22f, 0.38f), frontOnly: false);

            // 5) LOC08 R H08 Recovery Surface (seated flush atop CTCC_PROP_Loc08RecoveryBlotter at 6.81, 8.898, 31.78)
            // Allows placing & inspecting E10A_ENVELOPE and MINH_PHONE independently in LOC08 Reality R.
            loc08RecoveryDeskRoot = new GameObject("LOC08_RecoveryDeskAnchor");
            loc08RecoveryDeskRoot.transform.SetParent(transform, false);
            loc08RecoveryDeskRoot.transform.position = new Vector3(6.81f, 8.898f, 31.78f);
            loc08RecoveryDeskRoot.transform.rotation = Quaternion.LookRotation(Vector3.left);
            RegisterRecoveryPropSlot(loc08RecoveryDeskRoot.transform, WorldAnchors.Loc08DeskEnvelope,
                new Vector3(-0.13f, 0.012f, 0.01f), scene.InspectTemplate("ENVELOPE_3D"), isPhone: false);
            RegisterRecoveryPropSlot(loc08RecoveryDeskRoot.transform, WorldAnchors.Loc08DeskPhone,
                new Vector3(0.14f, 0.014f, 0.02f), scene.InspectTemplate("PHONE"), isPhone: true);
            AddSurfaceTarget(loc08RecoveryDeskRoot.transform, WorldAnchors.SurfaceLoc08Recovery,
                "Bàn kiểm lại phong bì & điện thoại", new Vector3(0f, 0.09f, 0f), new Vector3(0.64f, 0.22f, 0.44f), frontOnly: false);
        }

        private void RegisterRecoveryPropSlot(Transform parent, string anchorId, Vector3 localPos, GameObject template, bool isPhone)
        {
            GameObject visual;
            if (template != null)
            {
                visual = Instantiate(template, parent, false);
                visual.name = "SlotRecovery_" + anchorId;
                foreach (var col in visual.GetComponentsInChildren<Collider>(true)) Destroy(col);
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
                visual.transform.localPosition = localPos;
                visual.transform.localRotation = isPhone ? Quaternion.Euler(90f, 12f, 0f) : Quaternion.Euler(90f, -8f, 0f);
                visual.transform.localScale = isPhone ? Vector3.one * 0.95f : Vector3.one * 0.90f;
            }
            else
            {
                visual = new GameObject("SlotRecovery_" + anchorId);
                visual.transform.SetParent(parent, false);
                visual.transform.localPosition = localPos;
                if (isPhone)
                    AddPart(visual, "FallbackPhone", PrimitiveType.Cube, Vector3.zero, new Vector3(0.055f, 0.016f, 0.115f), tapeMat);
                else
                    AddPart(visual, "FallbackEnvelope", PrimitiveType.Cube, Vector3.zero, new Vector3(0.22f, 0.010f, 0.15f), tagPaperMat);
            }
            visual.SetActive(false);
            anchorSlots[anchorId] = new AnchorSlotVisual
            {
                AnchorId = anchorId,
                PropFallbackVisual = visual
            };
        }

        private void RegisterVerticalSlot(Transform parent, string anchorId, Vector3 localPos, Vector2 size, Shader lit)
        {
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "SlotSheet_" + anchorId;
            var col = sheet.GetComponent<Collider>();
            if (col != null) Destroy(col);
            sheet.transform.SetParent(parent, false);
            sheet.transform.localPosition = localPos;
            sheet.transform.localRotation = Quaternion.Euler(0, 180f, 0);
            sheet.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mat = MakeMat(lit, "CTCC_AnchorSheet_" + anchorId, new Color(0.86f, 0.85f, 0.82f, 1f), 0f, 0.06f);
            var mr = sheet.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.enabled = false;
            anchorSlots[anchorId] = new AnchorSlotVisual { AnchorId = anchorId, SheetRenderer = mr, SheetMaterial = mat };
        }

        private void RegisterFlatSlot(Transform parent, string anchorId, Vector3 localPos, Vector2 size, Shader lit)
        {
            var sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = "SlotSheet_" + anchorId;
            var col = sheet.GetComponent<Collider>();
            if (col != null) Destroy(col);
            sheet.transform.SetParent(parent, false);
            sheet.transform.localPosition = localPos;
            sheet.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sheet.transform.localScale = new Vector3(size.x, size.y, 1f);
            var mat = MakeMat(lit, "CTCC_AnchorSheet_" + anchorId, new Color(0.87f, 0.86f, 0.83f, 1f), 0f, 0.06f);
            var mr = sheet.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.enabled = false;

            var propVisual = Instantiate(wristbandTemplate, parent, false);
            propVisual.name = "SlotProp_" + anchorId;
            propVisual.transform.localPosition = localPos + Vector3.up * 0.018f;
            propVisual.transform.localScale = Vector3.one * 1.1f;
            propVisual.SetActive(false);

            anchorSlots[anchorId] = new AnchorSlotVisual
            {
                AnchorId = anchorId,
                SheetRenderer = mr,
                SheetMaterial = mat,
                PropFallbackVisual = propVisual
            };
        }

        private static SceneTarget AddSurfaceTarget(Transform parent, string id, string title, Vector3 localPos, Vector3 size, bool frontOnly)
        {
            var hit = new GameObject(id) { layer = HospitalScene.InteractLayer };
            hit.transform.SetParent(parent, false);
            hit.transform.localPosition = localPos;
            var box = hit.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var st = hit.AddComponent<SceneTarget>();
            st.id = id;
            st.title = title;
            st.focusPriority = 0;
            st.handhold = hit.transform;
            st.frontOnly = frontOnly;
            return st;
        }

        private bool an02CompareClipSuppressed;
        private bool lastAn02CompareClipAllowed;

        internal void SetAn02CompareClipSuppressed(bool suppressed)
        {
            an02CompareClipSuppressed = suppressed;
            if (compareClipAn02Root != null)
                compareClipAn02Root.SetActive(!an02CompareClipSuppressed && lastAn02CompareClipAllowed);
        }

        private void SyncComparisonSurfaces(Investigation state, HospitalScene scene)
        {
            if (state == null || scene == null) return;
            bool hasLoc02 = scene.HasZone("LOC02") || !scene.IsAdditiveMode;
            bool hasLoc03 = scene.HasZone("LOC03") || !scene.IsAdditiveMode;
            bool ch01Or02 = state.chapter is ("CH01" or "CH02");
            bool inLayerB = state.layer == Reality.B;

            lastAn02CompareClipAllowed = hasLoc03 && ch01Or02 && inLayerB;
            if (compareClipAn02Root != null)
                compareClipAn02Root.SetActive(!an02CompareClipSuppressed && lastAn02CompareClipAllowed);
            if (compareDeskStaffRoot != null)
                compareDeskStaffRoot.SetActive(hasLoc03 && ch01Or02 && inLayerB);
            if (compareDeskReceptionRoot != null)
                compareDeskReceptionRoot.SetActive(hasLoc02 && ch01Or02 && state.Happened("CH01-T02"));
            if (compareDeskWard101Root != null)
                compareDeskWard101Root.SetActive(hasLoc03 && ch01Or02);
            bool hasLoc05 = scene.HasZone("LOC05") || !scene.IsAdditiveMode;
            if (loc08RecoveryDeskRoot != null)
                loc08RecoveryDeskRoot.SetActive(hasLoc05 && state.chapter is ("CH05" or "CH06") &&
                    state.layer == Reality.R && GateService.G05(state));

            foreach (var kv in anchorSlots)
            {
                var slot = kv.Value;
                bool allowed = WorldAnchors.AllowedInLayer(slot.AnchorId, state.layer);
                var placed = allowed ? InventoryService.GetPlacedAt(state, slot.AnchorId) : null;
                string nextId = placed?.itemDefId ?? "";
                if (nextId == slot.CurrentItemId) continue;

                slot.CurrentItemId = nextId;
                if (string.IsNullOrEmpty(nextId))
                {
                    if (slot.SheetRenderer != null) slot.SheetRenderer.enabled = false;
                    if (slot.PropFallbackVisual != null) slot.PropFallbackVisual.SetActive(false);
                    if (slot.AnchorId == WorldAnchors.An02CompareClip && compareClipAn02Target != null)
                        compareClipAn02Target.title = "Kẹp đối chiếu cạnh F101";
                }
                else
                {
                    var def = BackpackCatalog.Get(nextId);
                    bool is3DProp = slot.PropFallbackVisual != null &&
                        (WorldAnchors.IsLoc08RecoveryAnchor(slot.AnchorId) || (def != null && string.IsNullOrEmpty(def.FrontTexture)));
                    if (is3DProp)
                    {
                        if (slot.SheetRenderer != null) slot.SheetRenderer.enabled = false;
                        slot.PropFallbackVisual.SetActive(true);
                    }
                    else
                    {
                        if (slot.PropFallbackVisual != null) slot.PropFallbackVisual.SetActive(false);
                        var tex = def != null ? textureLookup?.Invoke(def.FrontTexture) : null;
                        if (slot.SheetMaterial != null)
                            slot.SheetMaterial.SetTexture("_BaseMap", tex != null ? tex : Texture2D.whiteTexture);
                        if (slot.SheetRenderer != null) slot.SheetRenderer.enabled = true;
                    }
                    if (slot.AnchorId == WorldAnchors.An02CompareClip && compareClipAn02Target != null && def != null)
                        compareClipAn02Target.title = $"Tài liệu đang kẹp · {def.ShortLabel}";
                }
            }
        }

        private void SyncWorldStowedSheets(Investigation state, HospitalScene scene)
        {
            if (state == null || scene == null || scene.f101WallRenderer == null) return;
            if (!worldSheetsBound)
            {
                var wardScene = scene.f101WallRenderer.gameObject.scene;
                if (!wardScene.IsValid() || !wardScene.isLoaded) return;
                foreach (var root in wardScene.GetRootGameObjects())
                {
                    foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        string n = r.gameObject.name;
                        if (n == "OBS101C_Bed2Chart") obs101CSheet = r;
                        else if (n == "Bed3MedsSheet") obs101DSheet = r;
                        else if (n == "ShiftGuideDrawerSheet") obsShiftSheet = r;
                        else if (n.Contains("Bed4ChartCard") || n.Contains("CardSheet") ||
                                 (r.sharedMaterial != null && r.sharedMaterial.name.Contains("ObsCard")))
                            obs101BSheet = r;
                    }
                }
                worldSheetsBound = true;
            }

            bool layerB = state.layer == Reality.B;
            SetSheetVisible(obs101BSheet, !layerB || !IsTakenFromFixture(state, BackpackCatalog.PaperObs101B));
            SetSheetVisible(obs101CSheet, !layerB || !IsTakenFromFixture(state, BackpackCatalog.PaperObs101C));
            SetSheetVisible(obs101DSheet, !layerB || !IsTakenFromFixture(state, BackpackCatalog.PaperObs101D));
            SetSheetVisible(obsShiftSheet, !layerB || !IsTakenFromFixture(state, BackpackCatalog.PaperShiftLog));
        }

        private static bool IsTakenFromFixture(Investigation state, string itemDefId)
        {
            var e = InventoryService.FindByDef(state, itemDefId);
            return e != null && e.status is (BackpackItemStatus.InBag or BackpackItemStatus.Equipped or BackpackItemStatus.Placed);
        }

        private static void SetSheetVisible(Renderer r, bool visible)
        {
            if (r != null && r.enabled != visible) r.enabled = visible;
        }

        private static GameObject AddPart(GameObject parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static Material MakeMat(Shader shader, string name, Color color, float metallic, float smoothness)
        {
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private void Update()
        {
            if (handRoot == null || !handRoot.gameObject.activeSelf || activeHeldModel == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
#if !CTCC_SHIPPING_BUILD
            if (Time.captureFramerate > 0) dt = Time.captureDeltaTime;
#endif
            float duration = CanTransfer ? (keyGrip ? .82f : .92f) : .24f;
            if (pendingVisual != null)
            {
                equipBlend = Mathf.MoveTowards(equipBlend, 0, dt / .60f);
                if (!CanTransfer || equipBlend <= 0)
                {
                    SwapVisual(pendingVisual);
                    return;
                }
            }
            else equipBlend = reducedMotion ? 1f : Mathf.MoveTowards(equipBlend, 1f, dt / duration);
            if (stowingKey || equipBlend >= .99f) usePulse = Mathf.MoveTowards(usePulse, 0f, dt / (stowingKey ? .64f : .40f));
            if (stowingKey && usePulse == 0) { FinishKeyTurn(); return; }
            bool passing = CanTransfer && equipBlend < 1;
            float ease = HandKinematics.Reach(passing ? equipBlend / .45f : equipBlend);

            float swayX = 0f, swayY = 0f, swayZ = 0f;
            float bankRoll = 0f;
            if (!reducedMotion)
            {
                swayPhase += dt * 1.75f;
                float moveSpeed = 0f;
                if (eye != null)
                {
                    Vector3 cur = eye.transform.position;
                    if (hasEyeWorldPos && dt > 0.0001f)
                    {
                        Vector3 d = cur - lastEyeWorldPos;
                        d.y = 0f;
                        moveSpeed = Mathf.Clamp(d.magnitude / dt, 0f, 4.5f);
                    }
                    lastEyeWorldPos = cur;
                    hasEyeWorldPos = true;

                    // 2nd-order critically damped camera angular-velocity inertia lag (weighty AAA forearm feel!)
                    Quaternion curRot = eye.transform.rotation;
                    if (hasEyeRot && dt > 0.0001f)
                    {
                        Quaternion dq = Quaternion.Inverse(lastEyeRot) * curRot;
                        Vector3 eul = dq.eulerAngles;
                        float dyaw = Mathf.DeltaAngle(0f, eul.y) / (60f * dt);
                        float dpitch = Mathf.DeltaAngle(0f, eul.x) / (60f * dt);
                        Vector2 targetLag = new(
                            Mathf.Clamp(-dyaw * 0.0042f, -0.026f, 0.026f),
                            Mathf.Clamp(dpitch * 0.0036f, -0.020f, 0.020f));
                        HandKinematics.Track(ref lagOffset, ref lagVelocity, targetLag, dt);
                    }
                    lastEyeRot = curRot;
                    hasEyeRot = true;
                }

                float moveBlend = Mathf.Clamp01(moveSpeed / 2.6f);
                walkBobPhase += dt * Mathf.Lerp(1.5f, 8.0f, moveBlend);
                // Asymmetric Lissajous figure-8 gait + subtle heel-strike downward dip!
                float heelDip = Mathf.Pow(Mathf.Max(0f, -Mathf.Sin(walkBobPhase * 0.5f)), 2f);
                float bobX = Mathf.Cos(walkBobPhase * 0.5f) * 0.0062f * moveBlend;
                float bobY = (Mathf.Sin(walkBobPhase) * 0.0042f - heelDip * 0.0058f) * moveBlend;
                float bobZ = Mathf.Sin(walkBobPhase * 0.5f) * 0.0038f * moveBlend;

                swayX = Mathf.Sin(swayPhase) * 0.0028f + bobX + lagOffset.x;
                swayY = Mathf.Cos(swayPhase * 1.65f) * 0.0022f + bobY + lagOffset.y;
                swayZ = bobZ;
                bankRoll = -lagOffset.x * 260f - bobX * 140f;
            }
            else
            {
                hasEyeWorldPos = false;
                hasEyeRot = false;
                lagOffset = Vector2.zero;
                lagVelocity = Vector2.zero;
            }

            float u = stowingKey ? Mathf.Clamp01((1 - usePulse) / .76f) : 1f - usePulse;
            if (stowingKey) ease *= HandKinematics.Reach(usePulse / .31f);
            float advance = HandKinematics.Reach(u / .34f) * (1f - HandKinematics.Reach((u - .70f) / .30f));
            float turn = HandKinematics.Reach((u - .24f) / .32f) * (1f - HandKinematics.Reach((u - .62f) / .28f));

            // Close-wall/door pullback so held hand & tool never clip into hospital walls or closed doors!
            float targetPullback = 0f;
            if (!reducedMotion && eye != null && usePulse <= 0.01f)
            {
                if (Physics.SphereCast(eye.transform.position, 0.07f, eye.transform.forward, out var hit, 0.48f,
                    HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                    targetPullback = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.48f, 0.24f, hit.distance));
            }
            wallPullback = Mathf.Lerp(wallPullback, targetPullback, 1f - Mathf.Exp(-14f * dt));

            // Anticipatory alignment when holding GateKey aimed at GATE-CONG!
            float targetAntic = (!reducedMotion && heldKind == HeldArchetype.GateKey && focusedTargetId == "GATE-CONG" && usePulse <= 0.01f) ? 1f : 0f;
            gateAnticipate = Mathf.Lerp(gateAnticipate, targetAntic, 1f - Mathf.Exp(-9f * dt));

            Vector3 baseRest = heldKind switch
            {
                HeldArchetype.Paper => new Vector3(0.158f, -0.118f, 0.415f),
                HeldArchetype.Cassette => new Vector3(0.172f, -0.124f, 0.405f),
                HeldArchetype.Wristband => new Vector3(0.176f, -0.122f, 0.400f),
                _ => new Vector3(0.184f, -0.126f, 0.422f)
            };
            Vector3 rest = baseRest + new Vector3(
                swayX - wallPullback * 0.022f - gateAnticipate * 0.028f,
                swayY - wallPullback * 0.018f + gateAnticipate * 0.022f,
                swayZ - wallPullback * 0.072f + gateAnticipate * 0.036f + advance * (keyGrip ? 0.072f : 0.045f));
            Vector3 lowered = new Vector3(0.25f, -0.36f, 0.35f);
            var rotation = Quaternion.Euler(
                swayY * 165f + (1f - ease) * 18f + wallPullback * 14f - gateAnticipate * 6f,
                swayX * -130f + wallPullback * 16f - gateAnticipate * 10f,
                bankRoll - wallPullback * 10f);
            // The axis passes through the key shaft. The bow and pinched fingers orbit it together with forearm torque!
            var action = Quaternion.AngleAxis((keyGrip ? -64f : 10f) * turn, useAxis);
            if (passing)
            {
                // A short double-support interval separates loading the right hand and unloading the left.
                float take = HandKinematics.Reach((equipBlend - .64f) / .36f);
                float load = HandKinematics.Reach((equipBlend - .53f) / .13f) * (1 - take);
                lowered = new Vector3(.015f, -.48f, .32f);
                var offer = new Vector3(.070f, -.048f, .365f - wallPullback * .044f);
                rest = Vector3.Lerp(offer, rest, take) - Vector3.up * (load * (keyGrip ? .003f : .006f));
                rotation *= Quaternion.Euler(-5 * (1 - take), 12 * (1 - take), 9 * (1 - take) - 3 * load);
            }
            handRoot.SetLocalPositionAndRotation(Vector3.Lerp(lowered, rest, ease) +
                rotation * (usePivot - action * usePivot), rotation * action);
            if (fpHandRig != null && fpHandRig.IsValid)
                PoseHeldHand(advance * 0.28f + turn * 0.52f + gateAnticipate * 0.14f,
                    bankRoll * .35f - (keyGrip ? 2.5f * turn : 0f), passing ? equipBlend : 1);
            if (supportRig != null)
            {
                bool visible = passing && equipBlend < .97f;
                if (supportRig.Root.gameObject.activeSelf != visible) supportRig.Root.gameObject.SetActive(visible);
                if (visible) PoseSupport(equipBlend);
            }
        }

        internal bool CanReachDrivenGrip()
        {
            if (reducedMotion || !eye || !pullHand || pullRig == null || !pullRig.IsValid ||
                worldProps == null || !worldProps.TryGetActivePropGrip(out var info)) return false;
            return InReach(eye.transform, info.Point, .84f);
        }

        private static bool InReach(Transform view, Vector3 point, float range) =>
            view.InverseTransformPoint(point).z > .17f &&
            (point - view.TransformPoint(.18f, -.19f, -.08f)).sqrMagnitude <= range * range;

        private void HidePull()
        {
            reach = 0;
            touchKind = WorldTouchKind.None;
            if (pullHand && pullHand.activeSelf) pullHand.SetActive(false);
        }

        private void ReleasePullRig()
        {
            HidePull();
            if (pullHand) Destroy(pullHand);
            if (pullSleeve) Destroy(pullSleeve);
            pullHand = null;
            pullSleeve = null;
            pullRig = null;
        }

        // Read the moving point after the prop's Update. Never move a collider,
        // gate input or extend the player's interaction range from presentation.
        private void LateUpdate()
        {
            if (!eye || !pullHand || pullRig == null || !pullRig.IsValid)
            {
                if (reach > 0 || touchKind != WorldTouchKind.None) HidePull();
                return;
            }
            var view = eye.transform;
            var shoulder = view.TransformPoint(.18f, -.19f, -.08f);
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);

            WorldGripInfo gripInfo = default;
            bool contact = worldProps != null && worldProps.TryGetActivePropGrip(out gripInfo);
            if (contact)
            {
                // Long-range assisted interactions should not stretch the FP mesh.
                contact = InReach(view, gripInfo.Point, reach > 0 ? .92f : .84f);
                if (contact)
                {
                    lastWorldGrip = gripInfo;
                    touchKind = WorldTouchKind.None;
                }
            }

            // Priority 1: World Drag or Single-Press Door / Drawer / Curtain / Chair Grasp
            if (contact || reach > 0f)
            {
                float duration = reducedMotion ? .09f : contact ? .26f : .22f;
                reach = Mathf.MoveTowards(reach, contact ? 1f : 0f, dt / duration);
                if (reach <= 0f)
                {
                    HidePull();
                    lagOffset = lagVelocity = Vector2.zero;
                    if (pendingVisual != null) SwapVisual(pendingVisual);
                    returningFromTouch = true;
                    equipBlend = reducedMotion ? 1f : 0f;
                    if (!reducedMotion) handRoot.localPosition = new Vector3(.25f, -.40f, .35f);
                    hasEyeWorldPos = hasEyeRot = false;
                    handRoot.gameObject.SetActive(activeHeldModel != null);
                    return;
                }
                FinishKeyTurn();
                if (handRoot.gameObject.activeSelf) handRoot.gameObject.SetActive(false);
                if (!pullHand.activeSelf) pullHand.SetActive(true);
                PoseWorldPropGrip(view, shoulder, lastWorldGrip, reach);
                return;
            }

            // Priority 2: Close-range one-shot tactile fixture / pickup touch reach!
            if (touchKind != WorldTouchKind.None)
            {
                touchTimer += dt;
                float norm = Mathf.Clamp01(touchTimer / Mathf.Max(0.12f, touchDuration));
                if (norm >= 1f || reducedMotion)
                {
                    HidePull();
                    lagOffset = lagVelocity = Vector2.zero;
                    if (pendingVisual != null) SwapVisual(pendingVisual);
                    returningFromTouch = true;
                    equipBlend = reducedMotion ? 1f : 0f;
                    if (!reducedMotion) handRoot.localPosition = new Vector3(.25f, -.40f, .35f);
                    hasEyeWorldPos = hasEyeRot = false;
                    handRoot.gameObject.SetActive(activeHeldModel != null);
                    return;
                }
                FinishKeyTurn();
                if (handRoot.gameObject.activeSelf) handRoot.gameObject.SetActive(false);
                if (!pullHand.activeSelf) pullHand.SetActive(true);
                PoseWorldTouchAction(view, shoulder, norm);
            }
        }

        private void PoseWorldPropGrip(Transform view, Vector3 shoulder, in WorldGripInfo info, float reach01)
        {
            float u = HandKinematics.Reach(reach01);
            float grip = HandKinematics.Reach((reach01 - 0.56f) / 0.44f);
            float aperture = reducedMotion ? 0f : HandKinematics.Aperture(reach01);

            Vector3 right = view.right;
            Vector3 up = view.up;
            Vector3 start = view.TransformPoint(0.24f, -0.39f, 0.31f);
            Vector3 anchor = Vector3.Lerp(start, info.Point, u);
            if (!reducedMotion) anchor += (up + right * 0.6f) * (0.075f * u * (1f - u));

            Vector3 ray = (info.Point - shoulder).normalized;
            Vector3 faceOut = info.FaceNormal.sqrMagnitude > 0.01f ? info.FaceNormal.normalized : -ray;
            Vector3 barAxis = info.Axis.sqrMagnitude > 0.01f ? info.Axis.normalized : right;
            // Align barAxis to point roughly rightward from viewer so fingers cascade naturally Index -> Pinky!
            if (info.Kind is (WorldGripKind.DoorLever or WorldGripKind.DrawerPull or WorldGripKind.ChairRail))
            {
                if (Vector3.Dot(barAxis, right) < 0f) barAxis = -barAxis;
            }

            var root = pullRig.Root;
            root.localScale = Vector3.one * 0.90f;

            switch (info.Kind)
            {
                case WorldGripKind.DoorLever:
                {
                    // Full cylindrical power wrap around horizontal 20mm hospital door lever:
                    // Palm arches over top-near side, 4 fingers wrap tightly UNDER the bar, thumb presses ON TOP,
                    // subtle latch-depress wrist dip when first engaging a closed door!
                    float latchDip = grip * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.02f, 0.14f, info.Openness01));
                    Vector3 intoDoor = (-faceOut - up * (0.28f + 0.14f * latchDip)).normalized;
                    Vector3 dorsum = (up * 0.84f + faceOut * 0.48f + right * 0.16f).normalized;
                    root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-intoDoor, dorsum));
                    pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.DoorLeverWrap,
                        grip, grip * 0.25f + latchDip * 0.35f, -8f * grip - 12f * latchDip, 0f, aperture * 9f);

                    Vector3 indexGoal = anchor - barAxis * 0.022f - up * 0.012f - faceOut * 0.008f;
                    root.position += indexGoal - pullRig.Pad(1);
                    for (int f = 1; f <= 4; ++f)
                    {
                        Vector3 alongBar = barAxis * ((f - 1) * 0.018f - 0.022f);
                        Vector3 wrapPt = anchor + alongBar - up * 0.013f - faceOut * 0.006f;
                        Vector3 wrapNorm = (-up * 0.78f - faceOut * 0.62f).normalized;
                        pullRig.SeatFinger(f, wrapPt, wrapNorm, HandKinematics.Reach((grip - f * .04f) / (1 - f * .04f)), 14);
                    }
                    Vector3 thumbGoal = anchor - barAxis * 0.016f + up * 0.015f + faceOut * 0.008f;
                    pullRig.SeatThumb(thumbGoal, (up * .75f + faceOut * .65f).normalized,
                        up + faceOut - barAxis * .4f, grip, 16);
                    break;
                }
                case WorldGripKind.GatePicket:
                {
                    // Vertical cylindrical power wrap around iron gate picket bar (thumb pointing UP!)
                    Vector3 intoGate = (-faceOut - right * 0.20f).normalized;
                    Vector3 dorsum = (right * 0.86f + faceOut * 0.44f + up * 0.12f).normalized;
                    root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-intoGate, dorsum));
                    pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.DoorLeverWrap,
                        grip, grip * 0.30f, -4f * grip, 0f, aperture * 9f);

                    Vector3 indexGoal = anchor + up * 0.022f - right * 0.014f - faceOut * 0.006f;
                    root.position += indexGoal - pullRig.Pad(1);
                    for (int f = 1; f <= 4; ++f)
                    {
                        Vector3 wrapPt = anchor + up * (0.022f - (f - 1) * 0.018f) - right * 0.014f - faceOut * 0.005f;
                        pullRig.Wrap(f, wrapPt, (-right * 0.75f - faceOut * 0.65f).normalized, grip, 12f, padPitchBiasDeg: 14f);
                    }
                    Vector3 thumbGoal = anchor + up * 0.026f + right * 0.014f + faceOut * 0.010f;
                    pullRig.WrapThumb(thumbGoal, (right * 0.65f + faceOut * 0.75f).normalized,
                        up * 0.6f + right + faceOut, grip, ipCurlDeg: 22f, limitDeg: 94f);
                    break;
                }
                case WorldGripKind.CurtainCloth:
                {
                    // Vertical lateral cloth pinch-bunch: thumb & curled index/middle firmly clamp hanging fabric fold!
                    Vector3 intoCloth = (-faceOut - right * 0.18f + up * 0.06f).normalized;
                    Vector3 dorsum = (right * 0.82f + up * 0.44f + faceOut * 0.34f).normalized;
                    root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-intoCloth, dorsum));
                    pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.KeyPinch,
                        grip * 0.88f, grip * 0.32f, -6f * grip, 0f, aperture * 8f);

                    Vector3 indexGoal = anchor + up * 0.012f - right * 0.009f - faceOut * 0.005f;
                    root.position += indexGoal - pullRig.Pad(1);
                    pullRig.Wrap(1, indexGoal, -right, grip, 14f, padPitchBiasDeg: 12f);
                    pullRig.Wrap(2, indexGoal - up * 0.018f, -right, grip, 14f, padPitchBiasDeg: 12f);
                    pullRig.Wrap(3, indexGoal - up * 0.036f + right * 0.004f, -right, grip * 0.85f, 14f, padPitchBiasDeg: 10f);
                    pullRig.WrapThumb(anchor + up * 0.010f + right * 0.010f + faceOut * 0.006f, right,
                        up * 0.5f + right + faceOut, grip, ipCurlDeg: 24f, limitDeg: 94f);
                    break;
                }
                case WorldGripKind.ChairRail:
                {
                    // Overhand top-rail hook: palm arches over top wooden rail, 4 fingers wrap behind, thumb braces front!
                    Vector3 overRail = (-faceOut * 0.72f - up * 0.68f).normalized;
                    Vector3 dorsum = (up * 0.74f + faceOut * 0.66f).normalized;
                    root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-overRail, dorsum));
                    pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.DoorLeverWrap,
                        grip * 0.90f, grip * 0.25f, -5f * grip, 0f, aperture * 8f);

                    Vector3 indexGoal = anchor - barAxis * 0.020f - faceOut * 0.016f - up * 0.012f;
                    root.position += indexGoal - pullRig.Pad(1);
                    for (int f = 1; f <= 4; ++f)
                    {
                        Vector3 pt = anchor + barAxis * ((f - 1) * 0.018f - 0.020f) - faceOut * 0.016f - up * 0.012f;
                        pullRig.Wrap(f, pt, -faceOut, grip, 12f, padPitchBiasDeg: 12f);
                    }
                    pullRig.WrapThumb(anchor - barAxis * 0.014f + faceOut * 0.016f + up * 0.006f, faceOut,
                        up + faceOut, grip, ipCurlDeg: 20f, limitDeg: 92f);
                    break;
                }
                default: // DrawerPull
                {
                    // Crisp horizontal drawer-handle hook pinch: fingers curl behind drawer pull bar, thumb braces top bevel!
                    Vector3 intoDrawer = (-faceOut - up * 0.22f).normalized;
                    Vector3 dorsum = (up * 0.88f + faceOut * 0.42f + right * 0.16f).normalized;
                    root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-intoDrawer, dorsum));
                    pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.DoorLeverWrap,
                        grip * 0.86f, grip * 0.22f, -4f * grip, 0f, aperture * 8f);

                    Vector3 indexGoal = anchor - barAxis * 0.018f - up * 0.008f - faceOut * 0.009f;
                    root.position += indexGoal - pullRig.Pad(1);
                    for (int f = 1; f <= 4; ++f)
                    {
                        Vector3 pt = anchor + barAxis * ((f - 1) * 0.017f - 0.018f) - up * 0.010f - faceOut * 0.008f;
                        pullRig.Wrap(f, pt, (-up * 0.65f - faceOut * 0.75f).normalized, grip, 12f, padPitchBiasDeg: 12f);
                    }
                    pullRig.WrapThumb(anchor - barAxis * 0.012f + up * 0.014f + faceOut * 0.008f,
                        (up * 0.70f + faceOut * 0.70f).normalized, up + faceOut, grip, ipCurlDeg: 20f, limitDeg: 92f);
                    break;
                }
            }

            HandKinematics.Forearm(pullRig, shoulder, right - up, 25f);
        }

        private void PoseWorldTouchAction(Transform view, Vector3 shoulder, float norm01)
        {
            Vector3 right = view.right;
            Vector3 up = view.up;
            Vector3 start = view.TransformPoint(0.24f, -0.38f, 0.30f);
            Vector3 faceOut = touchNormal.sqrMagnitude > 0.01f ? touchNormal.normalized : -view.forward;
            var root = pullRig.Root;
            root.localScale = Vector3.one * 0.88f;

            // Smooth symmetric out-contact-retract curve
            float outT = HandKinematics.Reach(norm01 / 0.38f);
            float backT = HandKinematics.Reach((norm01 - 0.62f) / 0.38f);
            float ext = outT * (1f - backT);

            if (touchKind == WorldTouchKind.DoubleKnock)
            {
                // Two crisp dorsal-knuckle taps against reception glass!
                float tap1 = Mathf.Sin(Mathf.Clamp01((norm01 - 0.24f) / 0.20f) * Mathf.PI);
                float tap2 = Mathf.Sin(Mathf.Clamp01((norm01 - 0.50f) / 0.20f) * Mathf.PI);
                float strike = Mathf.Max(tap1, tap2);
                Vector3 hoverPt = touchPoint + faceOut * (0.048f - 0.036f * strike);
                Vector3 anchor = Vector3.Lerp(start, hoverPt, ext);
                Vector3 fDir = (up * 0.74f - faceOut * 0.62f - right * 0.22f).normalized;
                Vector3 dDir = (-faceOut * 0.78f - up * 0.54f + right * 0.30f).normalized;
                root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-fDir, dDir));
                pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.KnuckleKnock,
                    ext, strike * 0.65f, -6f * ext, 0f);
                root.position += anchor - pullRig.Middle[1].position;
            }
            else if (touchKind == WorldTouchKind.TurnFaucet)
            {
                float twist = Mathf.Sin(Mathf.Clamp01((norm01 - 0.30f) / 0.42f) * Mathf.PI);
                Vector3 anchor = Vector3.Lerp(start, touchPoint + faceOut * 0.012f, ext) + up * (0.04f * ext * (1f - ext));
                Vector3 fDir = (-faceOut * 0.80f - up * 0.50f - right * 0.30f).normalized;
                Vector3 dDir = (up * 0.78f + faceOut * 0.42f + right * 0.46f).normalized;
                root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-fDir, dDir));
                pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.KeyPinch,
                    ext * 0.88f, twist * 0.5f, -42f * twist, 0f, (1f - ext) * 7f);
                root.position += anchor - pullRig.Pad(1);
                pullRig.WrapThumb(anchor + faceOut * 0.014f + right * 0.012f, faceOut, up + right, ext, 22f, 90f);
            }
            else if (touchKind == WorldTouchKind.PickupScoop)
            {
                float close = HandKinematics.Reach((norm01 - 0.36f) / 0.24f);
                Vector3 anchor = Vector3.Lerp(start, touchPoint + up * .008f, ext) + up * (.10f * ext * (1 - ext));
                Vector3 fDir = (-faceOut * 0.76f - up * 0.58f - right * 0.24f).normalized;
                Vector3 dDir = (up * 0.80f + faceOut * 0.56f + right * 0.20f).normalized;
                root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-fDir, dDir));
                pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.RubberStamp,
                    close * 0.82f, close * 0.35f, -8f * close, 0f, HandKinematics.Aperture(norm01 * 0.65f) * 9f);
                root.position += anchor - pullRig.Pad(1);
            }
            else // PressSwitch
            {
                float press = Mathf.Sin(Mathf.Clamp01((norm01 - 0.30f) / 0.36f) * Mathf.PI);
                Vector3 pressPt = touchPoint + faceOut * (0.022f - 0.015f * press);
                Vector3 anchor = Vector3.Lerp(start, pressPt, ext);
                Vector3 fDir = (-faceOut * 0.90f - right * 0.34f + up * 0.18f).normalized;
                Vector3 dDir = (up * 0.86f + right * 0.42f + faceOut * 0.22f).normalized;
                root.SetPositionAndRotation(anchor, Quaternion.LookRotation(-fDir, dDir));
                pullRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.IndexPoint,
                    ext, press * 0.6f, -6f * ext, 0f);
                root.position += anchor - pullRig.Pad(1);
                pullRig.SeatFinger(1, anchor, faceOut, ext, -10);
            }

            HandKinematics.Forearm(pullRig, shoulder, right - up, 25f);
        }

        private void OnDestroy()
        {
            ReleasePullRig();
            if (fpHandInstance != null) Destroy(fpHandInstance);
            if (activeHeldModel != null) Destroy(activeHeldModel);
            if (gateKeyTemplate != null) Destroy(gateKeyTemplate);
            if (wingCKeyTemplate != null) Destroy(wingCKeyTemplate);
            if (cassetteTapeTemplate != null) Destroy(cassetteTapeTemplate);
            if (wristbandTemplate != null) Destroy(wristbandTemplate);
            if (heldPaperMesh != null) Destroy(heldPaperMesh);
            if (carrySleeve) Destroy(carrySleeve);
            if (bandMesh) Destroy(bandMesh);
            if (supportSleeve) Destroy(supportSleeve);
            if (handRoot != null) Destroy(handRoot.gameObject);
            if (compareClipAn02Root != null) Destroy(compareClipAn02Root);
            if (compareDeskStaffRoot != null) Destroy(compareDeskStaffRoot);
            if (compareDeskReceptionRoot != null) Destroy(compareDeskReceptionRoot);
            if (compareDeskWard101Root != null) Destroy(compareDeskWard101Root);
            if (loc08RecoveryDeskRoot != null) Destroy(loc08RecoveryDeskRoot);
            foreach (var kv in anchorSlots)
                if (kv.Value.SheetMaterial != null) Destroy(kv.Value.SheetMaterial);
            DestroyMat(brassMat);
            DestroyMat(ironMat);
            DestroyMat(tagPaperMat);
            DestroyMat(heldPaperMat);
            DestroyMat(boardMat);
            DestroyMat(traySteelMat);
            DestroyMat(tapeMat);
            DestroyMat(wristMat);
        }

        private static void DestroyMat(Material m) { if (m != null) Destroy(m); }
    }
}
