using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CTCC
{
    public enum EnvelopePartKind
    {
        None = 0,
        Flap = 1,
        BayNote = 2,
        LanLetter = 3,
        Newspaper = 4,
        WingCKey = 5,
        StringClasp = 6
    }

    /// <summary>
    /// Real-life Physical Envelope 3D Interactive Controller (Phase 2.5 / E10a):
    /// - Front face (-Z): Plain Vietnamese C5 kraft envelope with Uncle Bảy's handwritten address and his folded lined note
    ///   clamped physically beneath a bent steel wire paperclip (hover nudges corner; click slides it free from the clip).
    /// - Back face (+Z): Glued trapezoid seams, tapered kraft flap with dried gum underside, burgundy fiberboard clasp buttons
    ///   with brass eyelets, and a 3D figure-8 cotton clasp string.
    /// - True physical causality:
    ///   1) Flip Front <-> Back by dragging, RMB short-click, or [R] — you cannot click back parts through front paper.
    ///   2) On Back, click the figure-8 string to unwind it first; clicking the flap while tied produces visible string-tension
    ///      resistance instead of clipping through the twine. Untying releases the flap slightly ajar (~9 deg) and lets the loose
    ///      cotton cord dangle from the upper flap button with real gravity pendulum sway.
    ///   3) Click OR drag the untied trapezoidal flap upward to hinge it open smoothly (9..168 deg). Once open, the loose string
    ///      folds cleanly over the back of the flap out of the way, and the 3 folded/sculpted inner objects (quarter-folded Lan
    ///      2005 letter, torn 19/11/2005 newspaper clipping, oxidized iron Wing-C key + manila tag) rise gently inside the hollow
    ///      mouth for tactile hover-peek and smooth pull-out extraction.
    ///   4) Closing tucks inner objects back down inside the hollow pocket BEFORE lowering the flap (zero clipping).
    /// - Strictly preserves the E10a epistemic contract (P25-ENV-Q01): opening the flap NEVER auto-reads any part (0/4).
    /// - Full keyboard & QA parity ([Space]/[O] auto-flips, unties & opens; [1]–[4] select parts; 0 leaked objects/materials).
    /// </summary>
    public sealed class DiegeticEnvelope3D : MonoBehaviour
    {
        // Harness-only fault-injection hook for v36-p25-envelope-autoread negative probe (false in all production runs!)
        internal static bool QaInjectEnvelopeAutoReadForTesting;

        private enum Phase
        {
            Idle,
            Raising,
            Held,
            PullingItem
        }

        private const float FlapAjarAngle = 9f;
        private const float FlapOpenAngle = 166f;
        private const float DefaultZoom = 0.34f;
        private const float RaiseDuration = 0.28f;
        private const float PullDuration = 0.24f;

        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Func<string, Texture> textureLookup;

        private Transform stageRoot;
        private Transform holder;
        private Light keyLight;
        private Light rimLight;

        private GameObject envelopeInst;
        private Transform flapPivot;
        private Transform tiedStringTf;
        private Transform looseStringPivot;
        private Transform looseStringTf;
        private Transform noteSlot;
        private Transform letterSlot;
        private Transform newspaperSlot;
        private Transform keySlot;

        private float noteFreeDirX = 1f;
        private Vector3 noteBasePos, letterBasePos, newspaperBasePos, keyBasePos;
        private Quaternion noteBaseRot, letterBaseRot, newspaperBaseRot, keyBaseRot;
        private Vector3 tiedStringBaseScale = Vector3.one;
        private Vector3 tiedStringPivotLocal;

        private readonly List<PartHitZone> hitZones = new(8);
        private readonly List<Material> ownedMaterials = new();

        private struct PartHitZone
        {
            public BoxCollider Collider;
            public EnvelopePartKind Kind;
            public string Label;
            public int Priority;
        }

        private bool active;
        private Phase phase = Phase.Idle;
        private float phaseT;
        private bool stringUntied;
        private float stringUntie01;
        private bool flapOpen;
        private float flapAngle;
        private float contentsPeek;
        private float flapTugTimer;
        private bool facingBack;

        // Smooth hover peek offsets per item (0..1)
        private float noteHover01, letterHover01, newsHover01, keyHover01;
        private float looseSwayAngle, looseSwayVel, lastRotY, lastRotX;

        // Pull-out extraction choreography
        private EnvelopePartKind pullPart;
        private float pullT;

        // Rotation & zoom state (smoothly supports full front <-> back inspection!)
        private float rotX = 5f, rotY = -6f;
        private float targetRotX = 5f, targetRotY = -6f;
        private bool autoTurning;
        private float zoom = DefaultZoom, zoomTarget = DefaultZoom;

        // Pointer interaction state
        private bool lmbDown, lmbDragging, flapDragging;
        private bool rmbDown, rmbDragging;
        private Vector2 lmbStart, rmbStart;
        private EnvelopePartKind lmbPressPart;
        private EnvelopePartKind hoveredPart;
        private EnvelopePartKind lastFoleyHover;

        private bool reducedMotion;
        private bool sharpnessAcquired;
        private bool nearClipAdjusted;
        private float savedNearClip = 0.05f;
        private int openedFrame = -1;

        private Action<EnvelopePartKind> onPartSelected;
        private Action onFlapOpened;
        private Action onStateChanged;

        public bool IsOpen => active;
        public bool IsFlapOpen => flapOpen;
        public bool IsStringUntied => stringUntied;
        public bool IsFacingBack => facingBack;
        public EnvelopePartKind HoveredPart => hoveredPart;
        public bool IsDragging => lmbDragging || flapDragging || rmbDragging;
        public bool InputBlocked { get; set; }

        public void Initialize(Camera camera, EnvironmentalAudio audio, Func<string, Texture> resolveTexture)
        {
            eye = camera;
            audioBus = audio;
            textureLookup = resolveTexture;

            stageRoot = new GameObject("CTCC_DiegeticEnvelope3D").transform;
            stageRoot.SetParent(eye.transform, false);
            stageRoot.localPosition = new Vector3(0f, -0.008f, DefaultZoom);

            holder = new GameObject("EnvelopeHolder").transform;
            holder.SetParent(stageRoot, false);

            var kGo = new GameObject("EnvelopeKeyLight");
            kGo.transform.SetParent(eye.transform, false);
            kGo.transform.localPosition = new Vector3(0.24f, 0.24f, 0.04f);
            keyLight = kGo.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 1.55f;
            keyLight.intensity = 0.36f;
            keyLight.color = new Color(1.0f, 0.95f, 0.87f);
            keyLight.shadows = LightShadows.None;

            var rGo = new GameObject("EnvelopeRimLight");
            rGo.transform.SetParent(eye.transform, false);
            rGo.transform.localPosition = new Vector3(-0.26f, -0.08f, 0.34f);
            rimLight = rGo.AddComponent<Light>();
            rimLight.type = LightType.Point;
            rimLight.range = 1.40f;
            rimLight.intensity = 0.14f;
            rimLight.color = new Color(0.76f, 0.86f, 0.92f);
            rimLight.shadows = LightShadows.None;

            stageRoot.gameObject.SetActive(false);
            keyLight.enabled = false;
            rimLight.enabled = false;
        }

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        public void Open(
            GameObject template,
            Volume activeGrade,
            bool startOpen,
            Action<EnvelopePartKind> onSelectPart,
            Action onOpenedFlap = null,
            bool startOnBack = false,
            Action onStateChangedCallback = null)
        {
            Close();
            active = true;
            openedFrame = Time.frameCount;

            bool showBack = startOpen || startOnBack;
            stringUntied = startOpen;
            stringUntie01 = startOpen ? 1f : 0f;
            flapOpen = startOpen;
            flapAngle = startOpen ? FlapOpenAngle : 0f;
            contentsPeek = startOpen ? 1f : 0f;
            flapTugTimer = 0f;

            rotX = targetRotX = startOpen ? 9f : 5f;
            rotY = targetRotY = showBack ? 180f : -6f;
            lastRotX = rotX;
            lastRotY = rotY;
            autoTurning = false;
            facingBack = showBack;
            zoom = zoomTarget = startOpen ? 0.355f : DefaultZoom;

            noteHover01 = letterHover01 = newsHover01 = keyHover01 = 0f;
            looseSwayAngle = looseSwayVel = 0f;
            lmbDown = lmbDragging = flapDragging = rmbDown = rmbDragging = false;
            lmbPressPart = hoveredPart = lastFoleyHover = EnvelopePartKind.None;
            pullPart = EnvelopePartKind.None;
            pullT = 0f;

            onPartSelected = onSelectPart;
            onFlapOpened = onOpenedFlap;
            onStateChanged = onStateChangedCallback;

            BuildEnvelopeModel(template);

            // Far-only bokeh behind the handheld envelope with 1.0x native renderScale (zero near blur!)
            InspectionSharpnessGuard.Acquire(activeGrade, allowBackgroundSoften: !reducedMotion, 0.85f, 2.75f, 0.88f);
            sharpnessAcquired = true;

            if (eye != null && !nearClipAdjusted)
            {
                savedNearClip = eye.nearClipPlane;
                eye.nearClipPlane = Mathf.Min(savedNearClip, 0.025f);
                nearClipAdjusted = true;
            }

            phase = reducedMotion ? Phase.Held : Phase.Raising;
            phaseT = reducedMotion ? 1f : 0f;

            stageRoot.gameObject.SetActive(true);
            keyLight.enabled = true;
            rimLight.enabled = true;

            ApplyTransforms(0f);
            UpdateZoneInteractivity();
        }

        public void FlipSide()
        {
            if (!active || InputBlocked || phase == Phase.PullingItem) return;
            SettleRaiseIfNeeded();
            float normalized = Mathf.Repeat(rotY + 180f, 360f) - 180f;
            rotY = normalized;
            bool goBack = !facingBack;
            targetRotY = goBack ? 180f : -5f;
            targetRotX = goBack ? (flapOpen ? 9f : 5f) : 5f;
            autoTurning = true;
            if (reducedMotion)
            {
                rotY = targetRotY;
                rotX = targetRotX;
                autoTurning = false;
            }
            PlayFoley("paperFlip", 0.52f);
            ApplyTransforms(0f);
        }

        public void UntieOrTieString()
        {
            if (!active || InputBlocked || phase == Phase.PullingItem) return;
            SettleRaiseIfNeeded();
            if (flapOpen)
            {
                SetFlapOpen(false);
                return;
            }
            if (!facingBack)
            {
                targetRotY = 180f;
                targetRotX = 5f;
                autoTurning = true;
                if (reducedMotion) { rotY = targetRotY; rotX = targetRotX; autoTurning = false; }
            }
            stringUntied = !stringUntied;
            if (reducedMotion)
            {
                stringUntie01 = stringUntied ? 1f : 0f;
                flapAngle = stringUntied ? FlapAjarAngle : 0f;
            }
            PlayFoley("clothRustle", 0.56f);
            if (stringUntied)
                PlayFoley("paper", 0.34f);
            UpdateZoneInteractivity();
            ApplyTransforms(0f);
            onStateChanged?.Invoke();
        }

        public void ToggleFlap()
        {
            if (!active || InputBlocked || phase == Phase.PullingItem) return;
            SetFlapOpen(!flapOpen);
        }

        internal void TriggerPart(EnvelopePartKind kind)
        {
            if (!active || InputBlocked) return;
            if (kind == EnvelopePartKind.StringClasp)
            {
                UntieOrTieString();
                return;
            }
            if (kind == EnvelopePartKind.Flap)
            {
                ToggleFlap();
                return;
            }
            if (kind == EnvelopePartKind.BayNote || (flapOpen && kind != EnvelopePartKind.None))
            {
                // Programmatic QA / keyboard trigger commits immediately with exact audio feedback
                onPartSelected?.Invoke(kind);
            }
        }

        public void SetFlapOpen(bool open)
        {
            if (!active) return;
            SettleRaiseIfNeeded();
            if (flapOpen == open) return;

            if (open)
            {
                // Real-life causal chain: flip to Back -> untie cotton clasp string -> open trapezoidal flap!
                stringUntied = true;
                flapOpen = true;
                targetRotY = 180f;
                targetRotX = 9f;
                zoomTarget = Mathf.Clamp(zoomTarget, 0.31f, 0.37f);
                autoTurning = !reducedMotion;
                if (reducedMotion)
                {
                    rotY = targetRotY;
                    rotX = targetRotX;
                    zoom = zoomTarget;
                    stringUntie01 = 1f;
                    flapAngle = FlapOpenAngle;
                    contentsPeek = 1f;
                    facingBack = true;
                }
                PlayFoley("clothRustle", 0.44f);
                PlayFoley("paperFlip", 0.72f);
                UpdateZoneInteractivity();
                ApplyTransforms(0f);
                onFlapOpened?.Invoke();
                onStateChanged?.Invoke();
            }
            else
            {
                flapOpen = false;
                if (reducedMotion)
                {
                    contentsPeek = 0f;
                    flapAngle = stringUntied ? FlapAjarAngle : 0f;
                }
                PlayFoley("paper", 0.64f);
                UpdateZoneInteractivity();
                ApplyTransforms(0f);
                onStateChanged?.Invoke();
            }
        }

        /// <summary>QA helper to inspect any exact pose (front, back tied, back untied, back open) crisply.</summary>
        internal void SetInspectPoseForQA(float yawDeg, float pitchDeg, float dist, bool untied, bool open)
        {
            if (!active) return;
            phase = Phase.Held;
            phaseT = 1f;
            autoTurning = false;
            rotY = targetRotY = yawDeg;
            rotX = targetRotX = pitchDeg;
            zoom = zoomTarget = Mathf.Clamp(dist, 0.24f, 0.50f);
            stringUntied = untied || open;
            stringUntie01 = stringUntied ? 1f : 0f;
            flapOpen = open;
            flapAngle = open ? FlapOpenAngle : (stringUntied ? FlapAjarAngle : 0f);
            contentsPeek = open ? 1f : 0f;
            ApplyTransforms(0f);
            UpdateZoneInteractivity();
        }

        public void Close()
        {
            active = false;
            phase = Phase.Idle;
            hitZones.Clear();
            if (envelopeInst != null)
            {
                Destroy(envelopeInst);
                envelopeInst = null;
            }
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
            ownedMaterials.Clear();

            flapPivot = tiedStringTf = looseStringPivot = looseStringTf = null;
            noteSlot = letterSlot = newspaperSlot = keySlot = null;
            onPartSelected = null;
            onFlapOpened = null;
            onStateChanged = null;
            hoveredPart = lastFoleyHover = EnvelopePartKind.None;
            pullPart = EnvelopePartKind.None;

            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (rimLight != null) rimLight.enabled = false;

            if (nearClipAdjusted && eye != null)
            {
                eye.nearClipPlane = savedNearClip;
                nearClipAdjusted = false;
            }
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
        }

        public void ProjectHotspots(List<ProjectedHotspot3D> output, Func<EnvelopePartKind, bool> isRead = null)
        {
            output.Clear();
            if (!active || eye == null || phase == Phase.PullingItem) return;
            for (int i = 0; i < hitZones.Count; i++)
            {
                var z = hitZones[i];
                if (z.Collider == null || !z.Collider.enabled || !z.Collider.gameObject.activeInHierarchy) continue;
                Vector3 sp = eye.WorldToScreenPoint(z.Collider.bounds.center);
                if (sp.z <= 0.04f) continue;

                string label = z.Kind switch
                {
                    EnvelopePartKind.StringClasp => stringUntied ? "Quấn lại dây buộc" : "Tháo dây buộc nắp",
                    EnvelopePartKind.Flap => !stringUntied
                        ? "Tháo dây buộc trước"
                        : (flapOpen ? "Gấp nắp phong bì" : "Mở nắp · kéo lên hoặc bấm"),
                    _ => z.Label
                };
                bool marked = isRead != null && isRead(z.Kind);
                output.Add(new ProjectedHotspot3D(z.Kind.ToString(), label, sp, hoveredPart == z.Kind, marked));
            }
        }

        private void BuildEnvelopeModel(GameObject template)
        {
            hitZones.Clear();
            if (template == null) return;

            envelopeInst = Instantiate(template, holder, false);
            envelopeInst.name = "Envelope3DInstance";
            envelopeInst.SetActive(true);
            envelopeInst.transform.localPosition = Vector3.zero;
            envelopeInst.transform.localRotation = Quaternion.identity;
            envelopeInst.transform.localScale = Vector3.one;

            foreach (var c in envelopeInst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in envelopeInst.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            // Self-calibrate FBX orientation inside holder space so:
            // - Front address face + paperclipped BayNote ALWAYS face -Z (toward camera at rotY = 0)
            // - Back seams + Trapezoidal Flap + Clasp Buttons + Cotton String ALWAYS live on +Z (rotY = 180)
            Transform rawNote = FindPart(envelopeInst.transform, "EnvSlot_BayNote");
            Transform rawFlap = FindPart(envelopeInst.transform, "EnvelopeFlap");
            Transform rawTied = FindPart(envelopeInst.transform, "EnvClaspStringTied");
            Transform rawLoose = FindPart(envelopeInst.transform, "EnvClaspStringLoose");

            holder.localRotation = Quaternion.identity;
            holder.localPosition = Vector3.zero;
            holder.localScale = Vector3.one;

            float noteZ = MeasureCenterInHolder(rawNote).z;
            float backRefZ = rawTied != null ? MeasureCenterInHolder(rawTied).z : MeasureCenterInHolder(rawFlap).z;
            if (rawNote != null && (rawTied != null || rawFlap != null) && noteZ > backRefZ)
            {
                envelopeInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // Cache calibrated slots
            noteSlot = rawNote;
            letterSlot = FindPart(envelopeInst.transform, "EnvSlot_LanLetter");
            newspaperSlot = FindPart(envelopeInst.transform, "EnvSlot_Newspaper");
            keySlot = FindPart(envelopeInst.transform, "EnvSlot_WingCKey");
            tiedStringTf = rawTied;
            looseStringTf = rawLoose;

            // Ensure clean holder-aligned wrapper pivots for every movable part so translation/hinge math
            // is 100% invariant to Blender FBX child -90X rotations!
            noteSlot = WrapInHolderPivot(noteSlot, "Pivot_BayNote");
            letterSlot = WrapInHolderPivot(letterSlot, "Pivot_LanLetter");
            newspaperSlot = WrapInHolderPivot(newspaperSlot, "Pivot_Newspaper");
            keySlot = WrapInHolderPivot(keySlot, "Pivot_WingCKey");

            if (noteSlot != null) { noteBasePos = noteSlot.localPosition; noteBaseRot = noteSlot.localRotation; }
            if (letterSlot != null) { letterBasePos = letterSlot.localPosition; letterBaseRot = letterSlot.localRotation; }
            if (newspaperSlot != null) { newspaperBasePos = newspaperSlot.localPosition; newspaperBaseRot = newspaperSlot.localRotation; }
            if (keySlot != null) { keyBasePos = keySlot.localPosition; keyBaseRot = keySlot.localRotation; }

            Bounds noteB = MeasureBoundsInHolder(noteSlot);
            Bounds flapB = MeasureBoundsInHolder(rawFlap);
            Bounds tiedB = MeasureBoundsInHolder(tiedStringTf);
            Bounds looseB = MeasureBoundsInHolder(looseStringTf);
            Bounds letterB = MeasureBoundsInHolder(letterSlot);
            Bounds newsB = MeasureBoundsInHolder(newspaperSlot);
            Bounds keyB = MeasureBoundsInHolder(keySlot);

            // Paperclip clamps the outer side edge of BayNote; pulling the note slides it INWARD/FREE from the clip!
            noteFreeDirX = noteSlot != null && Mathf.Abs(noteB.center.x) > 0.005f ? -Mathf.Sign(noteB.center.x) : 1f;

            // Wire real top-crease FlapHingePivot at measured top fold of the trapezoidal flap
            if (rawFlap != null)
            {
                flapPivot = new GameObject("FlapHingePivot").transform;
                flapPivot.SetParent(holder, false);
                flapPivot.localPosition = new Vector3(0f, Mathf.Max(0.076f, flapB.max.y - 0.002f), -0.0024f);
                flapPivot.localRotation = Quaternion.identity;
                rawFlap.SetParent(flapPivot, true);
            }

            // Wire Tied String pivot centered on the clasp center for smooth unwinding animation
            if (tiedStringTf != null)
            {
                var tiedPivot = new GameObject("TiedStringPivot").transform;
                tiedPivot.SetParent(holder, false);
                tiedStringPivotLocal = new Vector3(tiedB.center.x, tiedB.min.y + tiedB.size.y * 0.25f, tiedB.center.z);
                tiedPivot.localPosition = tiedStringPivotLocal;
                tiedPivot.localRotation = Quaternion.identity;
                tiedStringTf.SetParent(tiedPivot, true);
                tiedStringTf = tiedPivot;
                tiedStringBaseScale = tiedStringTf.localScale;
            }

            // Wire Loose String Pivot directly at the measured top anchor (upper flap button) inside flapPivot!
            if (looseStringTf != null && flapPivot != null)
            {
                looseStringPivot = new GameObject("LooseStringPivot").transform;
                looseStringPivot.SetParent(flapPivot, false);
                Vector3 anchorHolder = new Vector3(looseB.center.x, looseB.max.y - 0.001f, looseB.center.z);
                looseStringPivot.localPosition = anchorHolder - flapPivot.localPosition;
                looseStringPivot.localRotation = Quaternion.identity;
                looseStringTf.SetParent(looseStringPivot, true);
            }

            // Register auto-calibrated precision side-aware physical hit zones (100% aligned to rendered FBX bounds!)
            if (noteSlot != null)
                AddHitZone(noteSlot, "Hit_BayNote", noteB.center,
                    new Vector3(Mathf.Max(0.088f, noteB.size.x + 0.010f), Mathf.Max(0.056f, noteB.size.y + 0.008f), 0.016f),
                    EnvelopePartKind.BayNote, "Giấy nhắn ngoài bì", priority: 20);

            if (flapPivot != null)
                AddHitZone(flapPivot, "Hit_Flap", flapB.center - flapPivot.localPosition,
                    new Vector3(Mathf.Max(0.20f, flapB.size.x), Mathf.Max(0.062f, flapB.size.y), 0.018f),
                    EnvelopePartKind.Flap, "Mở nắp phong bì", priority: 10);

            Vector3 claspCenter = tiedStringTf != null ? tiedB.center : new Vector3(0f, 0.012f, 0.0125f);
            AddHitZone(holder, "Hit_StringClasp", claspCenter, new Vector3(0.052f, 0.072f, 0.022f),
                EnvelopePartKind.StringClasp, "Tháo dây buộc nắp", priority: 30);

            // Inner folded items: trigger colliders sit STRICTLY over the exposed upper peeking halves inside the open mouth
            // so hovering solid lower back kraft paper never triggers hidden items through cardboard!
            if (letterSlot != null)
                AddUpperPeekHitZone(letterSlot, "Hit_LanLetter", letterB, EnvelopePartKind.LanLetter, "Thư cũ của Lan (2005)", priority: 25);
            if (newspaperSlot != null)
                AddUpperPeekHitZone(newspaperSlot, "Hit_Newspaper", newsB, EnvelopePartKind.Newspaper, "Mẩu báo 19/11/2005", priority: 26);
            if (keySlot != null)
                AddUpperPeekHitZone(keySlot, "Hit_WingCKey", keyB, EnvelopePartKind.WingCKey, "Chìa sắt cũ & thẻ giấy", priority: 28);
        }

        private void AddUpperPeekHitZone(Transform slot, string zoneName, Bounds b, EnvelopePartKind kind, string label, int priority)
        {
            float peekH = Mathf.Clamp(b.size.y * 0.48f, 0.048f, 0.068f);
            Vector3 center = new Vector3(b.center.x, b.max.y - peekH * 0.45f, b.center.z);
            Vector3 size = new Vector3(Mathf.Max(0.054f, b.size.x), peekH, 0.022f);
            AddHitZone(slot, zoneName, center, size, kind, label, priority);
        }

        private Transform WrapInHolderPivot(Transform child, string pivotName)
        {
            if (child == null) return null;
            var piv = new GameObject(pivotName).transform;
            piv.SetParent(holder, false);
            piv.localPosition = Vector3.zero;
            piv.localRotation = Quaternion.identity;
            piv.localScale = Vector3.one;
            child.SetParent(piv, true);
            return piv;
        }

        private void AddHitZone(Transform parent, string zoneName, Vector3 localCenter, Vector3 localSize,
            EnvelopePartKind kind, string label, int priority)
        {
            var go = new GameObject(zoneName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = localCenter;
            box.size = localSize;
            hitZones.Add(new PartHitZone { Collider = box, Kind = kind, Label = label, Priority = priority });
        }

        private Bounds MeasureBoundsInHolder(Transform t)
        {
            if (t == null) return new Bounds(Vector3.zero, Vector3.one * 0.04f);
            var filters = t.GetComponentsInChildren<MeshFilter>(true);
            bool init = false;
            Bounds combined = default;
            Matrix4x4 invHolder = holder.worldToLocalMatrix;
            foreach (var mf in filters)
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                Matrix4x4 m = invHolder * mf.transform.localToWorldMatrix;
                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 pt = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(ix, iy, iz)));
                    if (!init) { combined = new Bounds(pt, Vector3.zero); init = true; }
                    else combined.Encapsulate(pt);
                }
            }
            return init ? combined : new Bounds(holder.InverseTransformPoint(t.position), Vector3.one * 0.04f);
        }

        private Vector3 MeasureCenterInHolder(Transform t) => MeasureBoundsInHolder(t).center;

        private void UpdateZoneInteractivity()
        {
            for (int i = 0; i < hitZones.Count; i++)
            {
                var z = hitZones[i];
                if (z.Collider == null) continue;
                bool enable = z.Kind switch
                {
                    EnvelopePartKind.BayNote => !facingBack,
                    EnvelopePartKind.StringClasp => facingBack && !flapOpen && flapAngle < 28f,
                    EnvelopePartKind.Flap => facingBack,
                    EnvelopePartKind.LanLetter or EnvelopePartKind.Newspaper or EnvelopePartKind.WingCKey =>
                        facingBack && flapOpen && contentsPeek > 0.35f,
                    _ => false
                };
                z.Collider.enabled = enable;

                // When untied & closed, shrink StringClasp collider down to the lower button / dangling cord
                // so the upper trapezoidal flap is effortless to grab or drag!
                if (z.Kind == EnvelopePartKind.StringClasp)
                {
                    if (stringUntied)
                    {
                        z.Collider.center = new Vector3(0f, -0.012f, 0.0125f);
                        z.Collider.size = new Vector3(0.036f, 0.042f, 0.020f);
                    }
                    else
                    {
                        z.Collider.center = new Vector3(0f, 0.012f, 0.0125f);
                        z.Collider.size = new Vector3(0.052f, 0.072f, 0.020f);
                    }
                }
            }
        }

        private void SettleRaiseIfNeeded()
        {
            if (phase == Phase.Raising)
            {
                phase = Phase.Held;
                phaseT = 1f;
            }
        }

        private void BeginPullOut(EnvelopePartKind kind)
        {
            if (kind is not (EnvelopePartKind.BayNote or EnvelopePartKind.LanLetter or EnvelopePartKind.Newspaper or EnvelopePartKind.WingCKey))
                return;

            if (reducedMotion)
            {
                onPartSelected?.Invoke(kind);
                return;
            }

            SettleRaiseIfNeeded();
            phase = Phase.PullingItem;
            pullPart = kind;
            pullT = 0f;
            hoveredPart = EnvelopePartKind.None;

            switch (kind)
            {
                case EnvelopePartKind.BayNote:
                    PlayFoley("clipSnap", 0.54f);
                    PlayFoley("paperFlip", 0.48f);
                    break;
                case EnvelopePartKind.WingCKey:
                    PlayFoley("keyJingle", 0.56f);
                    break;
                default:
                    PlayFoley("paperFlip", 0.68f);
                    break;
            }
        }

        private void Update()
        {
            if (!active || stageRoot == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            // 1. Phase state machine (Raising / Held / PullingItem)
            if (phase == Phase.Raising)
            {
                phaseT = Mathf.MoveTowards(phaseT, 1f, dt / RaiseDuration);
                if (phaseT >= 1f) phase = Phase.Held;
            }
            else if (phase == Phase.PullingItem)
            {
                pullT = Mathf.MoveTowards(pullT, 1f, dt / PullDuration);
                ApplyTransforms(dt);
                if (pullT >= 1f)
                {
                    var selected = pullPart;
                    phase = Phase.Held;
                    pullPart = EnvelopePartKind.None;
                    onPartSelected?.Invoke(selected);
                }
                return;
            }

            // 2. Smooth physical animations (string untie, causal flap/pouch choreography, hover peeks, pendulum sway)
            float targetUntie = stringUntied ? 1f : 0f;
            stringUntie01 = Mathf.MoveTowards(stringUntie01, targetUntie, dt * (reducedMotion ? 20f : 4.2f));

            if (flapTugTimer > 0f)
                flapTugTimer = Mathf.Max(0f, flapTugTimer - dt);

            if (!flapDragging)
            {
                if (flapOpen)
                {
                    // Open flap smoothly once string is mostly unwound; then ease contents upward inside open mouth!
                    float desiredFlap = stringUntie01 > 0.45f ? FlapOpenAngle : FlapAjarAngle;
                    flapAngle = Mathf.MoveTowards(flapAngle, desiredFlap, dt * (reducedMotion ? 1200f : 360f));
                    if (flapAngle > 72f)
                        contentsPeek = Mathf.MoveTowards(contentsPeek, 1f, dt * (reducedMotion ? 14f : 3.6f));
                }
                else
                {
                    // Real-life non-clipping close: FIRST tuck contents back inside the hollow pouch, THEN lower flap!
                    contentsPeek = Mathf.MoveTowards(contentsPeek, 0f, dt * (reducedMotion ? 14f : 4.8f));
                    if (contentsPeek < 0.08f)
                    {
                        float closedAngle = stringUntied ? FlapAjarAngle : 0f;
                        flapAngle = Mathf.MoveTowards(flapAngle, closedAngle, dt * (reducedMotion ? 1200f : 380f));
                    }
                }
            }
            else
            {
                // Live vertical drag on flap: contents gently peek as flap crosses past 78 deg!
                float dragPeek = Mathf.InverseLerp(78f, 148f, flapAngle);
                contentsPeek = Mathf.MoveTowards(contentsPeek, dragPeek, dt * 5.2f);
            }

            // Smooth auto-turn animation (FlipSide / Space)
            if (autoTurning)
            {
                float speed = reducedMotion ? 1800f : 560f;
                rotY = Mathf.MoveTowardsAngle(rotY, targetRotY, dt * speed);
                rotX = Mathf.MoveTowards(rotX, targetRotX, dt * 160f);
                if (Mathf.Abs(Mathf.DeltaAngle(rotY, targetRotY)) < 0.25f && Mathf.Abs(rotX - targetRotX) < 0.25f)
                {
                    rotY = targetRotY;
                    rotX = targetRotX;
                    autoTurning = false;
                }
            }

            zoom = Mathf.MoveTowards(zoom, zoomTarget, dt * (reducedMotion ? 6f : 1.15f));

            // Tactile fingertip hover peek interpolation
            float hoverSpeed = reducedMotion ? 20f : 8.5f;
            noteHover01 = Mathf.MoveTowards(noteHover01, hoveredPart == EnvelopePartKind.BayNote ? 1f : 0f, dt * hoverSpeed);
            letterHover01 = Mathf.MoveTowards(letterHover01, hoveredPart == EnvelopePartKind.LanLetter ? 1f : 0f, dt * hoverSpeed);
            newsHover01 = Mathf.MoveTowards(newsHover01, hoveredPart == EnvelopePartKind.Newspaper ? 1f : 0f, dt * hoverSpeed);
            keyHover01 = Mathf.MoveTowards(keyHover01, hoveredPart == EnvelopePartKind.WingCKey ? 1f : 0f, dt * hoverSpeed);

            // Real gravity pendulum sway for the loose cotton twine
            float dRotY = Mathf.DeltaAngle(lastRotY, rotY) / Mathf.Max(0.004f, dt);
            lastRotY = rotY;
            lastRotX = rotX;
            if (stringUntied && !reducedMotion)
            {
                float accel = -28f * looseSwayAngle - 5.2f * looseSwayVel + Mathf.Clamp(dRotY * 0.14f, -35f, 35f);
                looseSwayVel += accel * dt;
                looseSwayAngle = Mathf.Clamp(looseSwayAngle + looseSwayVel * dt, -34f, 34f);
            }
            else
            {
                looseSwayAngle = 0f;
                looseSwayVel = 0f;
            }

            ApplyTransforms(dt);

            bool nowBack = eye != null && Vector3.Dot(holder.forward, (eye.transform.position - holder.position).normalized) > 0.14f;
            if (nowBack != facingBack)
            {
                facingBack = nowBack;
                UpdateZoneInteractivity();
                onStateChanged?.Invoke();
            }
            else
            {
                UpdateZoneInteractivity();
            }

            if (InputBlocked || Time.frameCount == openedFrame) return;

            HandlePointerInput(dt);
            HandleKeyboardInput(dt);
        }

        private void HandlePointerInput(float dt)
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!lmbDragging && !flapDragging && !rmbDragging)
            {
                var nextHover = overUi ? EnvelopePartKind.None : RaycastPart(pos);
                if (nextHover != hoveredPart)
                {
                    hoveredPart = nextHover;
                    if (hoveredPart != EnvelopePartKind.None && hoveredPart != lastFoleyHover && !reducedMotion)
                    {
                        lastFoleyHover = hoveredPart;
                        if (hoveredPart == EnvelopePartKind.WingCKey) PlayFoley("clipTouch", 0.22f);
                        else if (hoveredPart is EnvelopePartKind.BayNote or EnvelopePartKind.LanLetter or EnvelopePartKind.Newspaper)
                            PlayFoley("paper", 0.20f);
                    }
                    else if (hoveredPart == EnvelopePartKind.None)
                    {
                        lastFoleyHover = EnvelopePartKind.None;
                    }
                }
            }

            // Left Mouse Button: click interactive physical parts, vertical-drag untied flap, or drag anywhere to inspect 360°!
            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                SettleRaiseIfNeeded();
                lmbDown = true;
                lmbDragging = false;
                flapDragging = false;
                lmbStart = pos;
                lmbPressPart = RaycastPart(pos);
            }

            if (lmbDown && mouse.leftButton.isPressed)
            {
                Vector2 totalDelta = pos - lmbStart;
                if (!lmbDragging && !flapDragging && totalDelta.sqrMagnitude > 36f)
                {
                    // Direct tactile flap peeling: dragging vertically on an untied flap opens/closes it directly!
                    if (lmbPressPart == EnvelopePartKind.Flap && stringUntied && facingBack &&
                        Mathf.Abs(totalDelta.y) > Mathf.Abs(totalDelta.x) * 1.15f)
                    {
                        flapDragging = true;
                        autoTurning = false;
                        PlayFoley("paper", 0.36f);
                    }
                    else
                    {
                        lmbDragging = true;
                        autoTurning = false;
                    }
                }

                if (flapDragging)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    flapAngle = Mathf.Clamp(flapAngle + d.y * 0.62f, FlapAjarAngle, FlapOpenAngle);
                }
                else if (lmbDragging)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    rotY -= d.x * 0.38f;
                    rotX = Mathf.Clamp(rotX + d.y * 0.28f, -48f, 48f);
                }
            }

            if (lmbDown && mouse.leftButton.wasReleasedThisFrame)
            {
                bool wasClick = !lmbDragging && !flapDragging;
                bool wasFlapDrag = flapDragging;
                lmbDown = lmbDragging = flapDragging = false;

                if (wasFlapDrag)
                {
                    bool commitOpen = flapAngle >= 64f;
                    if (commitOpen != flapOpen)
                        SetFlapOpen(commitOpen);
                    else
                        PlayFoley("paper", 0.36f);
                }
                else if (wasClick && !overUi)
                {
                    var hit = RaycastPart(pos);
                    HandlePartClick(hit);
                }
            }

            // Right Mouse Button: short click flips Front <-> Back cleanly; drag also rotates smoothly!
            if (mouse.rightButton.wasPressedThisFrame && !overUi)
            {
                SettleRaiseIfNeeded();
                rmbDown = true;
                rmbDragging = false;
                rmbStart = pos;
            }
            if (rmbDown && mouse.rightButton.isPressed)
            {
                if (!rmbDragging && (pos - rmbStart).sqrMagnitude > 64f)
                {
                    rmbDragging = true;
                    autoTurning = false;
                }
                if (rmbDragging)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    rotY -= d.x * 0.38f;
                    rotX = Mathf.Clamp(rotX + d.y * 0.28f, -48f, 48f);
                }
            }
            if (rmbDown && mouse.rightButton.wasReleasedThisFrame)
            {
                bool shortRmb = !rmbDragging;
                rmbDown = rmbDragging = false;
                if (shortRmb && !overUi)
                    FlipSide();
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scroll) > 0.01f)
                zoomTarget = Mathf.Clamp(zoomTarget - Mathf.Sign(scroll) * 0.024f, 0.23f, 0.48f);
        }

        private void HandlePartClick(EnvelopePartKind hit)
        {
            switch (hit)
            {
                case EnvelopePartKind.StringClasp:
                    UntieOrTieString();
                    break;
                case EnvelopePartKind.Flap:
                    if (!stringUntied)
                    {
                        // Real-life physical resistance: flap strains ~4.5 deg against the tied cotton string & snaps back!
                        flapTugTimer = 0.26f;
                        PlayFoley("paper", 0.46f);
                    }
                    else
                    {
                        SetFlapOpen(!flapOpen);
                    }
                    break;
                case EnvelopePartKind.BayNote:
                case EnvelopePartKind.LanLetter:
                case EnvelopePartKind.Newspaper:
                case EnvelopePartKind.WingCKey:
                    BeginPullOut(hit);
                    break;
            }
        }

        private void HandleKeyboardInput(float dt)
        {
            var keys = Keyboard.current;
            if (keys == null) return;

            if (keys.aKey.isPressed) { autoTurning = false; rotY += 105f * dt; }
            if (keys.dKey.isPressed) { autoTurning = false; rotY -= 105f * dt; }
            if (keys.wKey.isPressed) { autoTurning = false; rotX = Mathf.Clamp(rotX + 72f * dt, -48f, 48f); }
            if (keys.sKey.isPressed) { autoTurning = false; rotX = Mathf.Clamp(rotX - 72f * dt, -48f, 48f); }
            if (keys.rKey.wasPressedThisFrame) FlipSide();
            if (keys.spaceKey.wasPressedThisFrame || keys.oKey.wasPressedThisFrame) ToggleFlap();
            if (keys.digit1Key.wasPressedThisFrame) onPartSelected?.Invoke(EnvelopePartKind.BayNote);
            if (flapOpen && keys.digit2Key.wasPressedThisFrame) onPartSelected?.Invoke(EnvelopePartKind.LanLetter);
            if (flapOpen && keys.digit3Key.wasPressedThisFrame) onPartSelected?.Invoke(EnvelopePartKind.Newspaper);
            if (flapOpen && keys.digit4Key.wasPressedThisFrame) onPartSelected?.Invoke(EnvelopePartKind.WingCKey);
        }

        private EnvelopePartKind RaycastPart(Vector2 pointer)
        {
            if (eye == null) return EnvelopePartKind.None;
            Ray ray = eye.ScreenPointToRay(pointer);
            int bestPriority = int.MinValue;
            float bestDist = float.MaxValue;
            EnvelopePartKind best = EnvelopePartKind.None;

            for (int i = 0; i < hitZones.Count; i++)
            {
                var z = hitZones[i];
                if (z.Collider == null || !z.Collider.enabled || !z.Collider.gameObject.activeInHierarchy) continue;
                if (!z.Collider.Raycast(ray, out var hit, 2.5f)) continue;
                // Prefer higher priority when within 2.5cm depth, otherwise closest hit
                bool closer = (hit.distance < bestDist - 0.025f) ||
                              (Mathf.Abs(hit.distance - bestDist) <= 0.025f && z.Priority > bestPriority);
                if (closer)
                {
                    bestDist = hit.distance;
                    bestPriority = z.Priority;
                    best = z.Kind;
                }
            }
            return best;
        }

        private void ApplyTransforms(float dt)
        {
            if (stageRoot == null || holder == null) return;

            float raiseEase = 1f - Mathf.Pow(1f - Mathf.Clamp01(phaseT), 3f);
            float pullEase = phase == Phase.PullingItem ? (1f - Mathf.Pow(1f - Mathf.Clamp01(pullT), 3f)) : 0f;

            // Slight upward framing shift when flap is wide open so tall opened flap & peeking items stay dead-center!
            float openFrameY = Mathf.Lerp(-0.004f, -0.024f, Mathf.Clamp01(flapAngle / FlapOpenAngle));
            Vector3 restLocal = new Vector3(0f, openFrameY, zoom);
            Vector3 raiseFrom = new Vector3(-0.02f, -0.22f, zoom + 0.12f);
            Vector3 desiredLocal = Vector3.Lerp(raiseFrom, restLocal, raiseEase);

            // Perspective-invariant wall/pillar clearance pull-in (zero geometry clipping when standing close to gate pillar!)
            float scale = 1f;
            if (eye != null && desiredLocal.z > 0.14f)
            {
                Vector3 origin = eye.transform.position;
                Vector3 fwd = eye.transform.forward;
                float probeDist = desiredLocal.z + 0.10f;
                if (Physics.SphereCast(origin, 0.045f, fwd, out var hit, probeDist, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                {
                    float safeZ = Mathf.Clamp(hit.distance - 0.095f, 0.13f, desiredLocal.z);
                    scale = safeZ / desiredLocal.z;
                }
            }

            stageRoot.localPosition = desiredLocal * scale;
            holder.localScale = Vector3.one * scale;

            if (keyLight != null)
                keyLight.transform.localPosition = new Vector3(0.24f, 0.24f, 0.04f) * scale;
            if (rimLight != null)
                rimLight.transform.localPosition = new Vector3(-0.26f, -0.08f, 0.34f) * scale;
            InspectionLightingRig.ApplyPointRig(keyLight, rimLight, stageRoot.position, 0.36f, 0.14f, scale);

            float sway = reducedMotion ? 0f : Mathf.Sin(Time.unscaledTime * 1.05f) * 0.85f;
            float raisePitch = (1f - raiseEase) * 22f;
            float pullTilt = phase == Phase.PullingItem ? pullEase * -5f : 0f;
            holder.localRotation = Quaternion.Euler(rotX + raisePitch + pullTilt + sway * 0.3f, rotY + sway, 0f);

            // 1. Hinged trapezoidal flap rotation (-X swings flap OUTWARD away from +Z back face and UP over top crease!)
            float tugOffset = 0f;
            if (flapTugTimer > 0f)
                tugOffset = Mathf.Sin((flapTugTimer / 0.26f) * Mathf.PI) * 5.2f;

            if (flapPivot != null)
                flapPivot.localRotation = Quaternion.Euler(-(flapAngle + tugOffset), 0f, 0f);

            // 2. Tied figure-8 cotton clasp string unwind animation & loose hanging twine gravity physics!
            if (tiedStringTf != null)
            {
                bool showTied = stringUntie01 < 0.96f;
                if (tiedStringTf.gameObject.activeSelf != showTied)
                    tiedStringTf.gameObject.SetActive(showTied);
                if (showTied)
                {
                    float u = stringUntie01;
                    float spin = u * 165f;
                    float shrink = Mathf.Lerp(1f, 0.18f, u * u);
                    tiedStringTf.localRotation = Quaternion.Euler(0f, 0f, spin);
                    tiedStringTf.localScale = tiedStringBaseScale * shrink;
                }
            }
            if (looseStringPivot != null)
            {
                bool showLoose = stringUntie01 > 0.22f;
                if (looseStringPivot.gameObject.activeSelf != showLoose)
                    looseStringPivot.gameObject.SetActive(showLoose);
                if (showLoose)
                {
                    // Counter-rotate around X so the loose cotton cord hangs straight down with gravity from the upper flap button!
                    // As the flap folds past ~95 deg over the top, the button moves to the far (-Z) side and the cord drapes neatly behind!
                    float gravityCounterX = flapAngle + tugOffset;
                    float drapeBack = Mathf.SmoothStep(0f, 16f, Mathf.InverseLerp(80f, 166f, flapAngle));
                    looseStringPivot.localRotation = Quaternion.Euler(gravityCounterX + drapeBack, 0f, looseSwayAngle);
                }
            }

            // 3. External paperclipped BayNote (hover gently lifts free corner; pull slides it FREE out of the steel paperclip!)
            if (noteSlot != null)
            {
                float h = noteHover01;
                Vector3 pos = noteBasePos + new Vector3(0.0055f * noteFreeDirX * h, 0.0015f * h, -0.0040f * h);
                Quaternion rot = noteBaseRot * Quaternion.Euler(1.6f * h, 2.4f * noteFreeDirX * h, -1.2f * noteFreeDirX * h);
                if (phase == Phase.PullingItem && pullPart == EnvelopePartKind.BayNote)
                {
                    pos += new Vector3(0.056f * noteFreeDirX * pullEase, 0.006f * pullEase, -0.064f * pullEase);
                    rot = rot * Quaternion.Euler(-7f * pullEase, 14f * noteFreeDirX * pullEase, -4f * noteFreeDirX * pullEase);
                }
                noteSlot.localPosition = pos;
                noteSlot.localRotation = rot;
            }

            // 4. Inner folded/sculpted objects emerging inside hollow kraft pouch when open
            float peekEase = 1f - Mathf.Pow(1f - Mathf.Clamp01(contentsPeek), 3f);

            if (letterSlot != null)
            {
                float lift = 0.043f * peekEase + 0.017f * letterHover01;
                float tilt = 2.4f * letterHover01;
                Vector3 pos = letterBasePos + new Vector3(-0.003f * peekEase, lift, 0.0015f * letterHover01);
                Quaternion rot = letterBaseRot * Quaternion.Euler(-tilt, 0f, 1.4f * letterHover01);
                if (phase == Phase.PullingItem && pullPart == EnvelopePartKind.LanLetter)
                {
                    pos += new Vector3(0.015f * pullEase, 0.105f * pullEase, 0.042f * pullEase);
                    rot = rot * Quaternion.Euler(-12f * pullEase, 0f, -4f * pullEase);
                }
                letterSlot.localPosition = pos;
                letterSlot.localRotation = rot;
            }

            if (newspaperSlot != null)
            {
                float lift = 0.040f * peekEase + 0.017f * newsHover01;
                float tilt = 2.2f * newsHover01;
                Vector3 pos = newspaperBasePos + new Vector3(0f, lift, 0.0020f * newsHover01);
                Quaternion rot = newspaperBaseRot * Quaternion.Euler(-tilt, 0f, -1.2f * newsHover01);
                if (phase == Phase.PullingItem && pullPart == EnvelopePartKind.Newspaper)
                {
                    pos += new Vector3(-0.006f * pullEase, 0.105f * pullEase, 0.044f * pullEase);
                    rot = rot * Quaternion.Euler(-11f * pullEase, 0f, 3f * pullEase);
                }
                newspaperSlot.localPosition = pos;
                newspaperSlot.localRotation = rot;
            }

            if (keySlot != null)
            {
                float lift = 0.046f * peekEase + 0.018f * keyHover01;
                Vector3 pos = keyBasePos + new Vector3(0.003f * peekEase, lift, 0.0015f * keyHover01);
                Quaternion rot = keyBaseRot * Quaternion.Euler(-2.6f * keyHover01, 4.5f * keyHover01, -2.5f * keyHover01);
                if (phase == Phase.PullingItem && pullPart == EnvelopePartKind.WingCKey)
                {
                    pos += new Vector3(-0.022f * pullEase, 0.112f * pullEase, 0.046f * pullEase);
                    rot = rot * Quaternion.Euler(-14f * pullEase, 18f * pullEase, -8f * pullEase);
                }
                keySlot.localPosition = pos;
                keySlot.localRotation = rot;
            }
        }

        private void PlayFoley(string cue, float gain)
        {
            if (eye == null || audioBus == null) return;
            audioBus.From(cue, eye.transform.position + eye.transform.forward * 0.30f, gain);
        }

        private static Transform FindPart(Transform root, string prefix)
        {
            if (root == null) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, prefix, StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }

        private void OnDestroy()
        {
            Close();
            if (stageRoot != null) Destroy(stageRoot.gameObject);
            if (keyLight != null) Destroy(keyLight.gameObject);
            if (rimLight != null) Destroy(rimLight.gameObject);
        }
    }
}
