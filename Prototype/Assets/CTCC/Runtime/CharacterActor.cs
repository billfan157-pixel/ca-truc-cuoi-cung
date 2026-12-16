using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CTCC
{
    [Serializable]
    public sealed class LipSyncFrame
    {
        public float t;
        public float pp, ff, th, ch, aa, ee, ih, oh, oo, uh, mm;
        public float jaw, brow, nod, breath;
    }

    [Serializable]
    public sealed class LipSyncTrack
    {
        public string lineId;
        public string speaker;
        public string text;
        public float duration;
        public float fps;
        public LipSyncFrame[] frames;
    }

    /// <summary>
    /// High-fidelity runtime controller for Blender 4.5 Digital Human characters (Lan, Bé An, Gatekeeper).
    /// Drives PlayableGraph clip crossfades, eye-lead head/neck look-at with natural micro-saccades,
    /// blink-on-gaze-shift, LOD-synced 29-blendshape facial expressions, offline 30 Hz Vietnamese phonetic
    /// lip-sync (with jaw articulation & phrase accents), held props, and soft memory apparition alpha.
    /// </summary>
    public sealed class CharacterActor : MonoBehaviour
    {
        public string characterId;
        public AnimationClip[] clips = Array.Empty<AnimationClip>();
        public AudioSource voiceSource;
        public GameObject heldClipboard;
        public GameObject receptionPen;
        public bool enableLookAt = true;
        public bool enableBlink = true;
        public bool enableLipSync = true;
        public bool isApparition;

        [NonSerialized] public Transform LookTarget;
        [NonSerialized] public bool ReducedMotion;
        [NonSerialized] public float GazeYawBias;
        [NonSerialized] public float GazePitchBias;
        [NonSerialized] public bool EnableCloseUpAversion;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private readonly Dictionary<string, int> clipIndex = new(StringComparer.OrdinalIgnoreCase);
        private AnimationClipPlayable[] clipPlayables;
        private int activeSlot = -1;
        private int previousSlot = -1;
        private float fadeTimer;
        private float fadeDuration = 0.25f;
        private bool mixerWeightsDirty;

        private Transform neckBone;
        private Transform headBone;
        private Transform eyeLeft;
        private Transform eyeRight;
        private readonly List<(SkinnedMeshRenderer mesh, Transform pivot)> portraitEyes = new();
        private MaterialPropertyBlock eyeProperties;
        private Material portraitEyeMaterial;
        private static Texture2D runtimeVietnameseEyeTex;
        private Vector3 headUpLocal;
        private bool receptionPenBarrelFacesBack;
        private bool receptionPenAxisChecked;
        private readonly Quaternion[,] deskTipRest = new Quaternion[2, 5];
#if !CTCC_SHIPPING_BUILD
        internal Vector3 WritingGripErrors { get; private set; }
#endif
        private static readonly int LidPlaneId = Shader.PropertyToID("_LidPlane");
        private static readonly int LidOcclusionId = Shader.PropertyToID("_LidOcclusion");
        private static readonly int CausticTintId = Shader.PropertyToID("_CausticTint");
        private static readonly int CausticStrengthId = Shader.PropertyToID("_CausticStrength");
        private static readonly int CorneaSpecId = Shader.PropertyToID("_CorneaSpecIntensity");
        private static readonly int CorneaRoughId = Shader.PropertyToID("_CorneaRoughness");
        private static readonly int LimbalDarkId = Shader.PropertyToID("_LimbalDarkening");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int SheenId = Shader.PropertyToID("_SheenIntensity");
        private static readonly int CreaseOcclusionId = Shader.PropertyToID("_CreaseOcclusion");
        private Transform jawBone;
        private Transform rightArm, rightForeArm, rightHand, clipboardSocket;
        private Transform leftArm, leftForeArm, leftHand;
        private readonly Transform[,] leftHandChains = new Transform[5, 3];
        private readonly Transform[,] rightHandChains = new Transform[5, 3];
        private Transform leftFoot, rightFoot, leftToe, rightToe;
        private float propIkWeight;
        private Quaternion unmodifiedNeckRotation, appliedNeckRotation;
        private Quaternion unmodifiedHeadRotation, appliedHeadRotation;
        private Quaternion unmodifiedJawRotation, appliedJawRotation;
        private bool hasLookRotation;
        private bool hasJawRotation;
        private Quaternion eyeLeftRestLocal;
        private Quaternion eyeRightRestLocal;
        private float headYaw, headPitch;
        private float eyeYaw, eyePitch;
        private float saccadeYaw, saccadePitch, saccadeTimer = 1.2f;
        private float currentJawRad;
        private float currentNodDeg;

        private sealed class FaceBinding
        {
            public SkinnedMeshRenderer smr;
            public int blinkL = -1, blinkR = -1;
            public int eyeWideL = -1, eyeWideR = -1;
            public int eyeSquintL = -1, eyeSquintR = -1;
            public int vPP = -1, vFF = -1, vTH = -1, vCH = -1;
            public int vAA = -1, vEE = -1, vIH = -1, vOH = -1, vOO = -1, vUH = -1, vMM = -1;
            public int jawOpen = -1;
            public int warm = -1, concern = -1, sorrow = -1;
            public int browInnerUp = -1, browOuterUpL = -1, browOuterUpR = -1;
            public int browDownL = -1, browDownR = -1;
            public int smileL = -1, smileR = -1;
            public int noseWrinkle = -1;
            public bool wasVisible;
        }

        private readonly List<FaceBinding> faceBindings = new();
        private static readonly Dictionary<string, LipSyncTrack> TrackCache = new(StringComparer.OrdinalIgnoreCase);

        private LipSyncTrack activeTrack;
        private string activeLineId;
        private float forcedSpeechTime = -1f;
        private bool speechPaused;

        private float blinkCooldown = 2.6f;
        private float blinkPhase = -1f;
        private float targetWarm, targetConcern, targetSorrow;
        private float curWarm, curConcern, curSorrow;
        private float targetBrowDown, targetEyeWide, targetEyeSquint, targetNoseWrinkle;
        private float curBrowDown, curEyeWide, curEyeSquint, curNoseWrinkle;
        private float currentLidFollow;
        private float currentEyeWideFollow;
        private readonly float[] curVisemes = new float[12]; // PP,FF,TH,CH,AA,EE,IH,OH,OO,UH,MM,JawOpen
        private readonly float[] visemeTargets = new float[12];
        private bool poseDirty = true;
        private float currentAsymmetry;
        private float speechTilt, speechTurn;
        private float currentBlink;
        private static readonly ProfilerMarker FaceMarker = new("CTCC.Character.Face");
        private static readonly ProfilerMarker GazeMarker = new("CTCC.Character.Gaze");
        internal bool MeasureAnimationAllocations;
        internal long AnimationAllocationBytes { get; private set; }
        internal int MeasuredAnimationFrames { get; private set; }
        private float curBrowAccent;
        private readonly float[] sampleBuffer = new float[256];

        private Renderer[] allRenderers = Array.Empty<Renderer>();
        private Material[] apparitionMaterials = Array.Empty<Material>();
        private Animator rigAnimator;
        private float apparitionAlpha = 1f;
        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        private bool fadingFromWriting;
        public string ActiveActionName { get; private set; } = "";
        public float ApparitionAlpha => apparitionAlpha;
        internal string ActiveLineId => activeLineId;

        /// <summary>
        /// Returns normalized [0..1) playback phase of the currently active clip, or -1 if invalid.
        /// </summary>
        public float GetActiveClipNormalizedTime()
        {
            if (!graph.IsValid() || activeSlot < 0 || activeSlot >= clips.Length || clipPlayables == null)
                return -1f;
            var clip = clips[activeSlot];
            if (clip == null || clip.length <= 0.01f) return -1f;
            double t = clipPlayables[activeSlot].GetTime();
            return Mathf.Repeat((float)(t / clip.length), 1f);
        }

        /// <summary>
        /// Real-time pen-on-paper contact activity [0..1] synced 1:1 with Lan_ReceptionWrite phrases
        /// ([0.05..0.38] and [0.52..0.80]); drops smoothly to 0 during pen lifts, pauses, or other clips.
        /// </summary>
        public float WritingStrokeActivity
        {
            get
            {
                if (string.IsNullOrEmpty(ActiveActionName) ||
                    ActiveActionName.IndexOf("ReceptionWrite", StringComparison.OrdinalIgnoreCase) < 0)
                    return 0f;
                float p = GetActiveClipNormalizedTime();
                if (p < 0f) return 0f;
                if (p >= 0.04f && p <= 0.39f)
                {
                    float eIn = Mathf.InverseLerp(0.04f, 0.07f, p);
                    float eOut = 1f - Mathf.InverseLerp(0.36f, 0.39f, p);
                    return Mathf.Clamp01(Mathf.Min(eIn, eOut));
                }
                if (p >= 0.51f && p <= 0.81f)
                {
                    float eIn = Mathf.InverseLerp(0.51f, 0.54f, p);
                    float eOut = 1f - Mathf.InverseLerp(0.78f, 0.81f, p);
                    return Mathf.Clamp01(Mathf.Min(eIn, eOut));
                }
                return 0f;
            }
        }

        private void Awake()
        {
            CacheBonesAndShapes();
            BuildPlayableGraph();
            if (heldClipboard != null)
                heldClipboard.SetActive(false);
            if (isApparition)
            {
                BindApparitionMaterials();
                SetApparitionAlpha(0f);
            }
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
            if (portraitEyeMaterial != null) Destroy(portraitEyeMaterial);
            foreach (var material in apparitionMaterials)
                Destroy(material);
        }

        private void OnEnable()
        {
            poseDirty = true;
            if (graph.IsValid()) graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid()) graph.Stop();
            if (hasLookRotation)
            {
                if (headBone != null && Quaternion.Angle(headBone.localRotation, appliedHeadRotation) < 0.1f)
                    headBone.localRotation = unmodifiedHeadRotation;
                if (neckBone != null && Quaternion.Angle(neckBone.localRotation, appliedNeckRotation) < 0.1f)
                    neckBone.localRotation = unmodifiedNeckRotation;
                if (eyeLeft != null) eyeLeft.localRotation = eyeLeftRestLocal;
                if (eyeRight != null) eyeRight.localRotation = eyeRightRestLocal;
            }
            if (hasJawRotation && jawBone != null && Quaternion.Angle(jawBone.localRotation, appliedJawRotation) < 0.1f)
                jawBone.localRotation = unmodifiedJawRotation;
            hasLookRotation = hasJawRotation = false;
            EndSpeech();
            Array.Clear(curVisemes, 0, curVisemes.Length);
            currentJawRad = currentNodDeg = currentAsymmetry = 0f;
            speechTilt = speechTurn = 0f;
        }

        private void CacheBonesAndShapes()
        {
            allRenderers = GetComponentsInChildren<Renderer>(true);

            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n == "mixamorig:Head" || n == "Head") headBone = t;
                else if (n == "mixamorig:Neck" || n == "Neck") neckBone = t;
                else if (n == "mixamorig:LeftEye" || n == "Eye_L") { eyeLeft = t; eyeLeftRestLocal = t.localRotation; }
                else if (n == "mixamorig:RightEye" || n == "Eye_R") { eyeRight = t; eyeRightRestLocal = t.localRotation; }
                else if (n == "mixamorig:Jaw" || n == "Jaw") jawBone = t;
                else if (n == "mixamorig:RightArm") rightArm = t;
                else if (n == "mixamorig:RightForeArm") rightForeArm = t;
                else if (n == "mixamorig:RightHand") rightHand = t;
                else if (n == "ClipboardSocket_R") clipboardSocket = t;
                else if (n == "mixamorig:LeftArm") leftArm = t;
                else if (n == "mixamorig:LeftForeArm") leftForeArm = t;
                else if (n == "mixamorig:LeftHand") leftHand = t;
                else if (n == "mixamorig:LeftFoot") leftFoot = t;
                else if (n == "mixamorig:RightFoot") rightFoot = t;
                else if (n == "mixamorig:LeftToeBase") leftToe = t;
                else if (n == "mixamorig:RightToeBase") rightToe = t;

                TryBindFingerJoint(n, "mixamorig:LeftHand", leftHandChains, t);
                TryBindFingerJoint(n, "mixamorig:RightHand", rightHandChains, t);
            }

            faceBindings.Clear();
            if (receptionPen != null && headBone != null)
            {
                for (int f = 0; f < 5; f++)
                {
                    if (leftHandChains[f, 2]) deskTipRest[0, f] = leftHandChains[f, 2].localRotation;
                    if (rightHandChains[f, 2]) deskTipRest[1, f] = rightHandChains[f, 2].localRotation;
                }
                headUpLocal = headBone.InverseTransformDirection(transform.up);
                eyeProperties = new MaterialPropertyBlock();
            }
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                // The imported animation bounds remain active even when Unity skips skinning.
                smr.updateWhenOffscreen = false;
                var mesh = smr.sharedMesh;
                if (eyeProperties != null && smr.name.StartsWith("Lan_Eye_", StringComparison.Ordinal))
                {
                    var pivot = smr.name.StartsWith("Lan_Eye_L_", StringComparison.Ordinal) ? eyeLeft : eyeRight;
                    if (pivot != null) portraitEyes.Add((smr, pivot));
                    ApplyVietnameseIrisCalibration(smr);
                }
                if (eyeProperties != null && smr.name.StartsWith("Lan_Uniform_", StringComparison.Ordinal))
                {
                    var slots = smr.sharedMaterials;
                    for (int slot = 0; slot < slots.Length; slot++)
                    {
                        if (slots[slot] == null || slots[slot].name != "NurseBlouse") continue;
                        smr.GetPropertyBlock(eyeProperties, slot);
                        eyeProperties.SetColor(BaseColorId, new Color(.86f, .855f, .84f));
                        eyeProperties.SetFloat(SheenId, .095f);
                        eyeProperties.SetFloat(CreaseOcclusionId, 1f);
                        smr.SetPropertyBlock(eyeProperties, slot);
                    }
                }
                if (mesh == null || mesh.GetBlendShapeIndex("Blink_L") < 0) continue;
                var b = new FaceBinding
                {
                    smr = smr,
                    blinkL = mesh.GetBlendShapeIndex("Blink_L"),
                    blinkR = mesh.GetBlendShapeIndex("Blink_R"),
                    eyeWideL = mesh.GetBlendShapeIndex("Eye_Wide_L"),
                    eyeWideR = mesh.GetBlendShapeIndex("Eye_Wide_R"),
                    eyeSquintL = mesh.GetBlendShapeIndex("Eye_Squint_L"),
                    eyeSquintR = mesh.GetBlendShapeIndex("Eye_Squint_R"),
                    vPP = mesh.GetBlendShapeIndex("Viseme_PP"),
                    vFF = mesh.GetBlendShapeIndex("Viseme_FF"),
                    vTH = mesh.GetBlendShapeIndex("Viseme_TH"),
                    vCH = mesh.GetBlendShapeIndex("Viseme_CH"),
                    vAA = mesh.GetBlendShapeIndex("Viseme_AA"),
                    vEE = mesh.GetBlendShapeIndex("Viseme_EE"),
                    vIH = mesh.GetBlendShapeIndex("Viseme_IH"),
                    vOH = mesh.GetBlendShapeIndex("Viseme_OH"),
                    vOO = mesh.GetBlendShapeIndex("Viseme_OO"),
                    vUH = mesh.GetBlendShapeIndex("Viseme_UH"),
                    vMM = mesh.GetBlendShapeIndex("Viseme_MM"),
                    jawOpen = mesh.GetBlendShapeIndex("Jaw_Open"),
                    warm = mesh.GetBlendShapeIndex("Mouth_Warm"),
                    concern = mesh.GetBlendShapeIndex("Brow_Concern"),
                    sorrow = mesh.GetBlendShapeIndex("Mouth_Sorrow"),
                    browInnerUp = mesh.GetBlendShapeIndex("Brow_InnerUp"),
                    browOuterUpL = mesh.GetBlendShapeIndex("Brow_OuterUp_L"),
                    browOuterUpR = mesh.GetBlendShapeIndex("Brow_OuterUp_R"),
                    browDownL = mesh.GetBlendShapeIndex("Brow_Down_L"),
                    browDownR = mesh.GetBlendShapeIndex("Brow_Down_R"),
                    smileL = mesh.GetBlendShapeIndex("Mouth_Smile_L"),
                    smileR = mesh.GetBlendShapeIndex("Mouth_Smile_R"),
                    noseWrinkle = mesh.GetBlendShapeIndex("Nose_Wrinkle"),
                };
                faceBindings.Add(b);
            }
        }

        private void BuildPlayableGraph()
        {
            // Generic FBX rigs imported with avatarSetup=0 carry no Animator on the FBX root,
            // and their AnimationClip paths (e.g. "Lan_Armature/mixamorig:Root/...") are relative
            // to the FBX root child rather than the outer CharacterActor holder.
            Transform animRoot = transform;
            for (int c = 0; c < transform.childCount; c++)
            {
                var child = transform.GetChild(c);
                for (int g = 0; g < child.childCount; g++)
                {
                    if (child.GetChild(g).name.IndexOf("Armature", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        animRoot = child;
                        break;
                    }
                }
                if (animRoot != transform) break;
            }
            var animator = animRoot.GetComponent<Animator>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator == null) animator = animRoot.gameObject.AddComponent<Animator>();
            rigAnimator = animator;
            animator.applyRootMotion = false;
            // The desk actor is disabled outside the scene. While active, the wrists
            // still need fresh clip poses when the camera points down at the paper.
            animator.cullingMode = receptionPen ? AnimatorCullingMode.AlwaysAnimate : AnimatorCullingMode.CullUpdateTransforms;

            if (clips == null || clips.Length == 0) return;

            graph = PlayableGraph.Create("CTCC_Actor_" + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            clipPlayables = new AnimationClipPlayable[clips.Length];
            var output = AnimationPlayableOutput.Create(graph, "Anim", animator);
            output.SetSourcePlayable(mixer);

            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                if (c == null) continue;
                var p = AnimationClipPlayable.Create(graph, c);
                p.SetApplyFootIK(false);
                p.SetApplyPlayableIK(false);
                graph.Connect(p, 0, mixer, i);
                mixer.SetInputWeight(i, i == 0 ? 1f : 0f);
                clipPlayables[i] = p;
                clipIndex[c.name] = i;
                int bar = c.name.LastIndexOf('|');
                if (bar >= 0 && bar + 1 < c.name.Length)
                    clipIndex[c.name.Substring(bar + 1)] = i;
            }

            if (clips.Length > 0 && clips[0] != null)
            {
                activeSlot = 0;
                ActiveActionName = clips[0].name;
            }
            graph.Play();
        }

        public void BeginSpeech(string lineId, AudioSource source)
        {
            voiceSource = source;
            activeLineId = lineId;
            forcedSpeechTime = -1f;
            speechPaused = false;
            activeTrack = LoadLipSyncTrack(lineId);
            if (activeTrack != null && source != null && source.clip != null &&
                Mathf.Abs(source.clip.length - activeTrack.duration) > 1f / activeTrack.fps)
                activeTrack = null;
        }

        public void ForceSpeechTime(string lineId, float timeSec)
        {
            if (activeLineId != lineId)
            {
                activeLineId = lineId;
                activeTrack = LoadLipSyncTrack(lineId);
            }
            forcedSpeechTime = timeSec;
        }

        public void EndSpeech()
        {
            voiceSource = null;
            activeLineId = null;
            activeTrack = null;
            forcedSpeechTime = -1f;
            speechPaused = false;
        }

        internal void SetSpeechPaused(bool paused) => speechPaused = paused;

        internal static LipSyncTrack LoadLipSyncTrack(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return null;
            if (TrackCache.TryGetValue(lineId, out var cached)) return cached;
            var ta = Resources.Load<TextAsset>("CTCC/LipSync/" + lineId);
            LipSyncTrack parsed = null;
            if (ta != null && !string.IsNullOrEmpty(ta.text))
            {
                try
                {
                    parsed = JsonUtility.FromJson<LipSyncTrack>(ta.text);
                    if (!ValidLipSyncTrack(parsed, lineId)) parsed = null;
                }
                catch (ArgumentException) { parsed = null; }
            }
            TrackCache[lineId] = parsed;
            return parsed;
        }

        internal static bool ValidLipSyncTrack(LipSyncTrack track, string lineId)
        {
            if (track == null || track.lineId != lineId || string.IsNullOrWhiteSpace(track.text) ||
                track.fps != 30f || !float.IsFinite(track.duration) || track.duration <= 0f ||
                track.frames == null || track.frames.Length < 2 ||
                Mathf.Abs((track.frames.Length - 1) / track.fps - track.duration) > 1f / track.fps)
                return false;
            for (int i = 0; i < track.frames.Length; i++)
            {
                var f = track.frames[i];
                if (f == null || !float.IsFinite(f.t) || Mathf.Abs(f.t - i / track.fps) > 0.001f ||
                    !Unit(f.pp) || !Unit(f.ff) || !Unit(f.th) || !Unit(f.ch) || !Unit(f.aa) ||
                    !Unit(f.ee) || !Unit(f.ih) || !Unit(f.oh) || !Unit(f.oo) || !Unit(f.uh) ||
                    !Unit(f.mm) || !Unit(f.jaw) || !Unit(f.brow) || !Unit(f.nod) || !Unit(f.breath))
                    return false;
            }
            return true;
        }

        private static bool Unit(float x) => x >= 0f && x <= 1f;

        public void SetHeldClipboardVisible(bool visible)
        {
            if (heldClipboard != null)
            {
                if (visible)
                {
                    // Orient the printed F101 paper face upward toward Minh with metal clip at top
                    heldClipboard.transform.localPosition = new Vector3(0.02f, 0.07f, -0.02f);
                    heldClipboard.transform.localRotation = Quaternion.Euler(52f, 0f, -12f) * Quaternion.Euler(0f, 0f, 180f);
                }
                heldClipboard.SetActive(visible);
            }
        }

        public void SetActionTime(float seconds)
        {
            if (!graph.IsValid() || activeSlot < 0 || activeSlot >= clipPlayables.Length) return;
            previousSlot = -1;
            for (int i = 0; i < clips.Length; i++)
                mixer.SetInputWeight(i, i == activeSlot ? 1f : 0f);
            mixerWeightsDirty = false;
            var prevCull = rigAnimator != null ? rigAnimator.cullingMode : AnimatorCullingMode.CullUpdateTransforms;
            if (rigAnimator != null) rigAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            clipPlayables[activeSlot].SetTime(seconds);
            graph.Evaluate(0f);
            if (rigAnimator != null) rigAnimator.cullingMode = prevCull;
        }

        public void ForceOpenEyes()
        {
            blinkPhase = -1f;
            blinkCooldown = 3.5f;
            currentBlink = 0f;
            poseDirty = true;
            ApplyFaceWeights();
        }

        public void TriggerMicroBlink()
        {
            if (enableBlink && blinkPhase < 0f)
                blinkPhase = 0f;
        }

        public void PlayAction(string actionName, float crossfade = 0.28f, bool restart = false)
        {
            if (!graph.IsValid() || string.IsNullOrEmpty(actionName)) return;
            int found = -1;
            if (!clipIndex.TryGetValue(actionName, out found))
            {
                found = -1;
                foreach (var kv in clipIndex)
                {
                    if (kv.Key.IndexOf(actionName, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        found = kv.Value;
                        break;
                    }
                }
            }
            if (found < 0) return;
            if (found == activeSlot && !restart) return;

            fadingFromWriting = ActiveActionName.IndexOf("ReceptionWrite", StringComparison.OrdinalIgnoreCase) >= 0;
            previousSlot = activeSlot;
            activeSlot = found;
            ActiveActionName = actionName;
            fadeDuration = Mathf.Max(0.02f, ReducedMotion ? 0.04f : crossfade);
            fadeTimer = 0f;
            poseDirty = true;
            mixerWeightsDirty = true;
            if (restart)
                clipPlayables[found].SetTime(0d);
        }

        public void SetExpression(float warm, float concern, float sorrow)
        {
            targetWarm = Mathf.Clamp01(warm) * 100f;
            targetConcern = Mathf.Clamp01(concern) * 100f;
            targetSorrow = Mathf.Clamp01(sorrow) * 100f;
        }

        /// <summary>
        /// Sculpted FACS micro-expression controls (DEC-V39): drives Brow_Down, Eye_Wide, Eye_Squint & Nose_Wrinkle smoothly (0 B/frame).
        /// </summary>
        public void SetMicroExpression(float browDown, float eyeWide, float eyeSquint, float noseWrinkle = 0f)
        {
            targetBrowDown = Mathf.Clamp01(browDown) * 100f;
            targetEyeWide = Mathf.Clamp01(eyeWide) * 100f;
            targetEyeSquint = Mathf.Clamp01(eyeSquint) * 100f;
            targetNoseWrinkle = Mathf.Clamp01(noseWrinkle) * 100f;
        }

        public void SetApparitionAlpha(float alpha)
        {
            float next = Mathf.Clamp01(alpha);
            if (next == apparitionAlpha) return;
            if (apparitionAlpha <= 0.01f && next > 0.01f) poseDirty = true;
            apparitionAlpha = next;
            if (!isApparition) return;
            foreach (var material in apparitionMaterials)
                material.SetFloat(AlphaId, apparitionAlpha);
            for (int i = 0; i < allRenderers.Length; i++)
            {
                if (allRenderers[i] == null) continue;
                bool visible = apparitionAlpha > 0.01f;
                if (allRenderers[i].enabled != visible) allRenderers[i].enabled = visible;
            }
        }

        private void BindApparitionMaterials()
        {
            // One owned material per surface across all LODs keeps the fade actor-local and batchable.
            var instances = new Dictionary<Material, Material>();
            foreach (var renderer in allRenderers)
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    var source = slots[i];
                    if (source == null || !source.HasProperty(AlphaId)) continue;
                    if (!instances.TryGetValue(source, out var instance))
                    {
                        instance = new Material(source);
                        // Front-to-back apparition queues pair with ApparitionDepthPrepass (ZWrite On) +
                        // ApparitionHumanForward (ZTest Equal) so outer dress/hair/skin occlude inner limbs & mouth!
                        string mn = source.name;
                        if (mn.IndexOf("Cotton", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mn.IndexOf("Clothes", StringComparison.OrdinalIgnoreCase) >= 0)
                            instance.renderQueue = 3001;
                        else if (mn.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0)
                            instance.renderQueue = 3002;
                        else if (mn.IndexOf("Skin", StringComparison.OrdinalIgnoreCase) >= 0)
                            instance.renderQueue = 3003;
                        else if (mn.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0)
                            instance.renderQueue = 3004;
                        else if (mn.IndexOf("Teeth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 mn.IndexOf("Tongue", StringComparison.OrdinalIgnoreCase) >= 0)
                            instance.renderQueue = 3005;
                        else
                            instance.renderQueue = 3006;
                        instances.Add(source, instance);
                    }
                    slots[i] = instance;
                }
                renderer.sharedMaterials = slots;
            }
            apparitionMaterials = new Material[instances.Count];
            instances.Values.CopyTo(apparitionMaterials, 0);
        }

        private void Update()
        {
            long before = MeasureAnimationAllocations ? GC.GetAllocatedBytesForCurrentThread() : 0;
            float dt = AnimationDelta;
            UpdateMixerFade(dt);
            using (FaceMarker.Auto()) UpdateFacialAnimation(dt);
            if (MeasureAnimationAllocations)
            {
                AnimationAllocationBytes += GC.GetAllocatedBytesForCurrentThread() - before;
                MeasuredAnimationFrames++;
            }
        }

        private void LateUpdate()
        {
            long before = MeasureAnimationAllocations ? GC.GetAllocatedBytesForCurrentThread() : 0;
            using (FaceMarker.Auto()) ApplyFaceWeights();
            bool reception = receptionPen && !string.IsNullOrEmpty(ActiveActionName) &&
                ActiveActionName.StartsWith("Lan_Reception", StringComparison.Ordinal);
            bool faceVisible = HasVisibleSkin();
            if (faceVisible || reception)
            {
                using (GazeMarker.Auto())
                {
                    if (faceVisible)
                    {
                        ApplyGazeAndJaw();
                        UpdateLidShadow();
                    }
                    // The camera can frame the book and wrists while the face is culled.
                    if (reception) ApplyReceptionDeskHandRefinement();
                    ApplyCharacterPropIK(AnimationDelta);
                }
            }
            if (MeasureAnimationAllocations)
                AnimationAllocationBytes += GC.GetAllocatedBytesForCurrentThread() - before;
        }

        private static float AnimationDelta => Mathf.Min(Time.captureFramerate > 0 ? Time.deltaTime : Time.unscaledDeltaTime, .05f);

        private static void TryBindFingerJoint(string boneName, string prefix, Transform[,] table, Transform joint)
        {
            if (!boneName.StartsWith(prefix, StringComparison.Ordinal) || boneName.Length <= prefix.Length + 1) return;
            int seg = boneName[boneName.Length - 1] - '1';
            if (seg < 0 || seg > 2) return;
            string finger = boneName.Substring(prefix.Length, boneName.Length - prefix.Length - 1);
            int fIdx = finger switch
            {
                "Thumb" => 0,
                "Index" => 1,
                "Middle" => 2,
                "Ring" => 3,
                "Pinky" => 4,
                _ => -1
            };
            if (fIdx >= 0) table[fIdx, seg] = joint;
        }

        private void ApplyVietnameseIrisCalibration(SkinnedMeshRenderer eyeMesh)
        {
            if (eyeMesh == null) return;
            EnsurePortraitEyeMaterial(eyeMesh.sharedMaterial);
            if (portraitEyeMaterial != null)
                eyeMesh.sharedMaterial = portraitEyeMaterial;
        }

        private void EnsurePortraitEyeMaterial(Material sourceMat)
        {
            if (portraitEyeMaterial != null) return;
            // The precompiled DigitalHumanEye shader adds an un-damped GlossyEnvironmentReflection cubemap wash
            // over dark irises inside bright Layer B reception. Use URP/Lit with crisp corneal specular & dark Vietnamese iris atlas!
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            portraitEyeMaterial = lit != null
                ? new Material(lit) { name = "Lan_VietnameseBrownEye_Runtime" }
                : (sourceMat != null ? new Material(sourceMat) { name = "Lan_VietnameseBrownEye_Runtime" } : null);
            if (portraitEyeMaterial == null) return;
            portraitEyeMaterial.SetTexture("_BaseMap", GetOrBuildVietnameseEyeAtlas());
            portraitEyeMaterial.SetColor(BaseColorId, new Color(0.92f, 0.88f, 0.85f, 1f));
            portraitEyeMaterial.SetFloat("_Metallic", 0f);
            portraitEyeMaterial.SetFloat("_Smoothness", 0.88f);
            portraitEyeMaterial.SetFloat("_EnvironmentReflections", 0f);
            portraitEyeMaterial.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        }

        private static Texture2D GetOrBuildVietnameseEyeAtlas()
        {
            if (runtimeVietnameseEyeTex != null) return runtimeVietnameseEyeTex;
            const int n = 512;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, true, false)
            {
                name = "CTCC_Lan_VietnameseDarkBrownEyeAtlas",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            var px = new Color32[n * n];
            Vector2 cLeft = new(0.704f, 0.704f);
            Vector2 cRight = new(0.290f, 0.292f);
            const float pupilR = 0.043f;
            const float irisR = 0.118f;

            for (int y = 0; y < n; y++)
            {
                float v = (y + 0.5f) / n;
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n;
                    Vector2 uv = new(u, v);
                    Vector2 center = (u + v > 1.0f) ? cLeft : cRight;
                    Vector2 rel = uv - center;
                    float r = rel.magnitude;

                    Color col;
                    if (r < irisR + 0.012f)
                    {
                        float angle = Mathf.Atan2(rel.y, rel.x);
                        float fiber1 = Mathf.Sin(angle * 46f + Mathf.PerlinNoise(u * 18f, v * 18f) * 3.4f) * 0.5f + 0.5f;
                        float fiber2 = Mathf.Sin(angle * 94f - Mathf.PerlinNoise(u * 32f + 4f, v * 32f + 2f) * 2.6f) * 0.5f + 0.5f;
                        float fibers = fiber1 * 0.65f + fiber2 * 0.35f;

                        // Warm Vietnamese dark-espresso & chestnut-amber collarette around pupil
                        float radialT = Mathf.InverseLerp(pupilR, irisR, r);
                        float collarette = Mathf.Exp(-Mathf.Pow((radialT - 0.30f) / 0.20f, 2f));
                        Color deepEspresso = new(0.115f, 0.052f, 0.022f, 1f);
                        Color warmChestnut = new(0.355f, 0.168f, 0.066f, 1f);
                        Color irisCol = Color.Lerp(deepEspresso, warmChestnut, fibers * (0.48f + 0.52f * collarette));

                        // Dark limbal ring at outer iris boundary
                        float limbal = Mathf.SmoothStep(0.74f, 0.98f, radialT);
                        irisCol = Color.Lerp(irisCol, new Color(0.022f, 0.012f, 0.008f, 1f), limbal * 0.88f);

                        // Crisp velvet-black pupil
                        float pupilMask = 1f - Mathf.SmoothStep(pupilR * 0.86f, pupilR * 1.06f, r);
                        irisCol = Color.Lerp(irisCol, new Color(0.008f, 0.006f, 0.006f, 1f), pupilMask);

                        // Soft anatomical transition into warm off-white sclera
                        float scleraBlend = Mathf.SmoothStep(irisR - 0.003f, irisR + 0.010f, r);
                        Color scleraNear = new(0.82f, 0.78f, 0.75f, 1f);
                        col = Color.Lerp(irisCol, scleraNear, scleraBlend);
                    }
                    else
                    {
                        float nBroad = Mathf.PerlinNoise(u * 7.5f + 1.3f, v * 7.5f + 4.7f);
                        float vein = Mathf.PerlinNoise(u * 36f + nBroad * 2.5f, v * 18f);
                        float outerTint = Mathf.SmoothStep(irisR + 0.02f, 0.28f, r);
                        float veinMask = Mathf.Max(0f, 1f - Mathf.Abs(vein - 0.5f) * 18f) * outerTint * 0.35f;
                        col = Color.Lerp(new Color(0.85f, 0.81f, 0.78f, 1f), new Color(0.74f, 0.58f, 0.55f, 1f), outerTint * 0.28f + veinMask);
                    }
                    px[y * n + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            runtimeVietnameseEyeTex = tex;
            return tex;
        }

        private void UpdateLidShadow()
        {
            if (portraitEyes.Count == 0) return;
            Vector3 up = headBone.TransformDirection(headUpLocal);
            float lidDrop = Mathf.Max(currentBlink, currentLidFollow) * .00010f;
            foreach (var (mesh, pivot) in portraitEyes)
            {
                if (!mesh.isVisible && !poseDirty) continue;
                if (portraitEyeMaterial != null && mesh.sharedMaterial != portraitEyeMaterial)
                    mesh.sharedMaterial = portraitEyeMaterial;
                float height = Vector3.Dot(up, pivot.position) + .0045f - lidDrop;
                if (portraitEyeMaterial != null)
                    portraitEyeMaterial.SetVector(LidPlaneId, new Vector4(up.x, up.y, up.z, -height));
            }
        }

        /// <summary>
        /// Biomechanical desk-hand posture refinement for Lan_ReceptionWrite / Listen / Board (0 B/frame GC):
        /// Grounds floating wrists directly onto the open ledger surface and aligns finger chains along natural
        /// shallow desk-resting arcs (eliminating vertical 90-degree spider-claw fingers) while seating the pen nib.
        /// </summary>
        private void ApplyReceptionDeskHandRefinement()
        {
            if (receptionPen == null || string.IsNullOrEmpty(ActiveActionName) ||
                ActiveActionName.IndexOf("Lan_Reception", StringComparison.OrdinalIgnoreCase) < 0)
                return;

            if (!receptionPenAxisChecked)
            {
                receptionPenAxisChecked = true;
                float farthestZ = 0f;
                foreach (var r in receptionPen.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    float lz = receptionPen.transform.InverseTransformPoint(r.transform.TransformPoint(r.localBounds.center)).z;
                    if (Mathf.Abs(lz) > Mathf.Abs(farthestZ)) farthestZ = lz;
                }
                receptionPenBarrelFacesBack = farthestZ < 0f;
            }

            bool isWrite = ActiveActionName.IndexOf("Write", StringComparison.OrdinalIgnoreCase) >= 0;
#if !CTCC_SHIPPING_BUILD
            WritingGripErrors = Vector3.positiveInfinity;
#endif
            bool isBoard = ActiveActionName.IndexOf("Board", StringComparison.OrdinalIgnoreCase) >= 0;
            Transform rigRoot = rigAnimator != null ? rigAnimator.transform : transform;
            Vector3 up = transform.up;
            Vector3 right = transform.right;
            Vector3 fwd = transform.forward;
            // LOC02 B book base at 1.129 m, arched pages up to 25 mm higher.
            const float paper = 1.154f;
            Vector3 page = rigRoot.TransformPoint(0f, paper, 0f);
            Vector3 AtHeight(Vector3 p, float h) => p + up * (h - Vector3.Dot(p - page, up));
            // The clip also curls the terminal joints. Mixing that curl into an
            // already solved finger can fold the tip back under the page.
            for (int f = 0; f < 5; f++)
            {
                if (leftHandChains[f, 2]) leftHandChains[f, 2].localRotation = deskTipRest[0, f];
                if (rightHandChains[f, 2]) rightHandChains[f, 2].localRotation = deskTipRest[1, f];
            }

            // The supporting hand keeps the authored shoulder and chest movement.
            // Align the pads to the page, never force the wrist down to paper height.
            if (leftArm && leftForeArm && leftHand && leftHandChains[2, 0])
            {
                var goal = AtHeight(leftHand.position, .028f);
                HandKinematics.Arm(leftArm, leftForeArm, leftHand, goal,
                    leftArm.position - up * .125f - right * .23f - fwd * .105f, 1f);
                var direction = (fwd - right * .14f - up * .04f).normalized;
                OrientHandWorld(leftHand, leftHandChains, false, direction, up);
                PoseDeskFingersWorld(leftHandChains, false, direction, up, false, .95f);
                DeskPads(leftHandChains, page, up, fwd, -right, 1);
            }
            if (!rightArm || !rightForeArm || !rightHand || !rightHandChains[2, 0]) return;

            // Use the same mixer weight as the body so the pen settles during the
            // Write -> Listen transition. Its FBX pivot is the nib, not the grip.
            float writing = isWrite ? 1 : 0;
            if (previousSlot >= 0 && previousSlot != activeSlot)
            {
                if (isWrite) writing = mixer.GetInputWeight(activeSlot);
                else if (fadingFromWriting)
                    writing = mixer.GetInputWeight(previousSlot);
            }
            float lift = isBoard ? HandKinematics.Reach(Mathf.InverseLerp(1.207f, 1.272f,
                rigRoot.InverseTransformPoint(rightHand.position).y)) : 0;
            float contact = 1 - lift;
            float stroke = WritingStrokeActivity;
            float raise = .013f * (1 - HandKinematics.Reach(stroke));
            var wrist = rightHand.position;
            var point = AtHeight(wrist - right * .052f + fwd * .126f, raise);
            // Match the arched page profile from build_workstation.build_duty_book.
            Vector3 sample = rigRoot.InverseTransformPoint(point);
            float across = Mathf.Clamp01(Mathf.Abs(.99027f * sample.x + .13917f * (sample.z - .435f)) / .155f);
            float arch = .007f * Mathf.Sin(Mathf.PI * across) + .003f * (1 - Mathf.Exp(-7 * across));
            point += up * (arch - .010f);
            var parked = rigRoot.TransformPoint(.112f, paper + .0046f, .446f);
            Vector3 nib = Vector3.Lerp(parked, point, writing);
            Vector3 shaft = Vector3.Slerp((right * .90f - fwd * .44f).normalized,
                (up * .83f - fwd * .48f + right * .24f).normalized, writing);
            if (receptionPen.activeSelf)
            {
                var axis = receptionPenBarrelFacesBack ? -shaft : shaft;
                receptionPen.transform.SetPositionAndRotation(nib, Quaternion.LookRotation(axis, up));
            }
            if (contact > 0f)
            {
                var goal = AtHeight(wrist - fwd * (.007f * writing), Mathf.Lerp(.028f, .046f + raise, writing));
                HandKinematics.Arm(rightArm, rightForeArm, rightHand, goal,
                    rightArm.position - up * .12f + right * .25f - fwd * .105f, contact);
                var direction = (fwd - right * (.07f + .13f * writing) - up * (.035f + .045f * writing)).normalized;
                var dorsal = (up + right * (.06f + .20f * writing)).normalized;
                Quaternion original = rightHand.rotation;
                OrientHandWorld(rightHand, rightHandChains, true, direction, dorsal);
                rightHand.rotation = Quaternion.Slerp(original, rightHand.rotation, contact);
                PoseDeskFingersWorld(rightHandChains, true, direction, dorsal, true, .94f * contact, writing);
                DeskPads(rightHandChains, page, up, fwd, right, contact, writing);
                var grip = nib + shaft * .037f;
                var side = Vector3.Cross(shaft, fwd).normalized;
                var near = Vector3.Cross(side, shaft).normalized;
                float pinch = contact * HandKinematics.Reach((writing - .28f) / .72f);
                var thumb = grip - side * .010f - near * .010f + shaft * .012f;
                var index = grip + near * .011f - side * .008f;
                var middle = grip + side * .012f - shaft * .014f;
                SeatDigit(rightHandChains, 0, thumb, -right + up * .4f, pinch);
                SeatDigit(rightHandChains, 1, index, fwd + up * .62f - right * .20f, pinch);
                SeatDigit(rightHandChains, 2, middle, fwd + up * .55f + right * .18f, pinch);
#if !CTCC_SHIPPING_BUILD
                if (pinch > .999f)
                    WritingGripErrors = new Vector3(Vector3.Distance(DigitPad(rightHandChains, 0), thumb),
                        Vector3.Distance(DigitPad(rightHandChains, 1), index),
                        Vector3.Distance(DigitPad(rightHandChains, 2), middle));
#endif
            }
            if (lift > 0)
            {
                var aim = (fwd * .72f + right * .64f - up * .16f).normalized;
                Vector3 current = rightHandChains[2, 0].position - rightHand.position;
                if (current.sqrMagnitude > 1e-5f) aim = Vector3.Slerp(current.normalized, aim, .55f).normalized;
                var dorsal = (-up * .28f + right * .86f + fwd * .42f).normalized;
                var before = rightHand.rotation;
                OrientHandWorld(rightHand, rightHandChains, true, aim, dorsal);
                rightHand.rotation = Quaternion.Slerp(before, rightHand.rotation, lift * .88f);
                PoseOpenBoardHandWorld(rightHandChains, true, aim, dorsal, lift);
            }
        }

        private static Vector3 DigitPad(Transform[,] bones, int digit)
        {
            Vector3 end = bones[digit, 2].position;
            return end + (end - bones[digit, 1].position).normalized * (digit == 0 ? .017f : .012f);
        }

        private static void SeatDigit(Transform[,] bones, int digit, Vector3 goal, Vector3 pole, float weight)
        {
            Transform baseJoint = bones[digit,0], pip = bones[digit,1], dip = bones[digit,2];
            if (!baseJoint || !pip || !dip || weight <= 0) return;
            HandKinematics.Pad(baseJoint, pip, DigitPad(bones, digit), goal, pole, weight, 84f);
        }

        private static void DeskPads(Transform[,] bones, Vector3 plane, Vector3 up,
            Vector3 forward, Vector3 outside, float weight, float writing = 0)
        {
            for (int i = 0; i <= 4; ++i)
            {
                var origin = bones[i, 0];
                if (!origin || !bones[i,1] || !bones[i,2]) continue;
                if (i < 3 && writing >= .999f) continue;
                float length = Vector3.Distance(origin.position, bones[i,1].position)
                    + Vector3.Distance(bones[i,1].position, bones[i,2].position) + .012f;
                float clearance = i == 0 ? .011f : .010f;
                float height = Vector3.Dot(origin.position - plane, up) - clearance;
                float run = Mathf.Sqrt(Mathf.Max(.00015f, .95f * length * length - height * height));
                var along = i == 0 ? forward * .054f - outside * .027f :
                    forward * run + outside * ((i - 2) * .003f);
                var goal = origin.position + along;
                goal += up * (clearance - Vector3.Dot(goal - plane, up));
                SeatDigit(bones, i, goal, i == 0 ? up - outside : up, i < 3 ? weight * (1 - writing) : weight);
            }
        }

        private static void OrientHandWorld(Transform hand, Transform[,] chains, bool isRightHand, Vector3 wantFwd, Vector3 wantUp)
        {
            Transform mid1 = chains[2, 0];
            Transform idx1 = chains[1, 0];
            Transform pnk1 = chains[4, 0];
            if (mid1 == null || idx1 == null || pnk1 == null) return;

            Vector3 curFwd = (mid1.position - hand.position).normalized;
            if (curFwd.sqrMagnitude > 1e-5f)
                hand.rotation = Quaternion.FromToRotation(curFwd, wantFwd) * hand.rotation;

            // Align knuckle span (Index1 -> Pinky1): for Right hand facing +fwd, Pinky is toward -wantRight (viewer's left = +right of character)
            Vector3 wantOutward = Vector3.Cross(wantUp, wantFwd).normalized * (isRightHand ? 1f : -1f);
            Vector3 curSpan = Vector3.ProjectOnPlane(pnk1.position - idx1.position, wantFwd);
            Vector3 desSpan = Vector3.ProjectOnPlane(wantOutward, wantFwd);
            if (curSpan.sqrMagnitude > 1e-5f && desSpan.sqrMagnitude > 1e-5f)
            {
                float roll = Vector3.SignedAngle(curSpan.normalized, desSpan.normalized, wantFwd);
                hand.rotation = Quaternion.AngleAxis(roll, wantFwd) * hand.rotation;
            }
        }

        private static void PoseDeskFingersWorld(Transform[,] chains, bool isRightHand, Vector3 palmFwd, Vector3 palmUp,
            bool tripodGrip, float blend, float writing = 0)
        {
            if (blend <= 0.001f) return;
            // outward points from Index toward Pinky
            Vector3 outward = Vector3.Cross(palmUp, palmFwd).normalized * (isRightHand ? 1f : -1f);

            // Thumb (f = 0): angled inward (-outward) and slightly down onto page / pen barrel
            AimChainSegment(chains[0, 0], chains[0, 1],
                (palmFwd * 0.80f - outward * (tripodGrip ? 0.34f : 0.46f) - palmUp * (tripodGrip ? 0.32f : 0.16f)).normalized, blend);
            AimChainSegment(chains[0, 1], chains[0, 2],
                (palmFwd * 0.84f - outward * (tripodGrip ? 0.10f : 0.24f) - palmUp * (tripodGrip ? 0.38f : 0.18f)).normalized, blend);

            // Fingers 1..4 (Index, Middle, Ring, Pinky): shallow horizontal drape so pads rest flat on paper, never 90-deg spider claws!
            for (int f = 1; f <= 4; f++)
            {
                float splay = (f - 2.1f) * 0.065f;
                float d1, d2;
                if (tripodGrip)
                {
                    // Index extends gently onto pen barrel; Middle/Ring/Pinky tuck softly in increasing cascade
                    d1 = f == 1 ? 0.24f : (0.32f + (f - 2) * 0.10f);
                    d2 = f == 1 ? 0.44f : (0.58f + (f - 2) * 0.12f);
                    // Pre-flex the middle finger below the barrel before seating
                    // it, so the final solve stays inside the PIP correction limit.
                    if (f == 2) d2 = Mathf.Lerp(d2, 1.36f, writing);
                }
                else
                {
                    d1 = 0.13f + (f - 1) * 0.025f;
                    d2 = 0.24f + (f - 1) * 0.035f;
                }
                Vector3 dir1 = (palmFwd + outward * splay - palmUp * d1).normalized;
                Vector3 dir2 = (palmFwd + outward * (splay * 0.7f) - palmUp * d2).normalized;
                AimChainSegment(chains[f, 0], chains[f, 1], dir1, blend);
                AimChainSegment(chains[f, 1], chains[f, 2], dir2, blend);
            }
        }

        private static void PoseOpenBoardHandWorld(Transform[,] chains, bool isRightHand, Vector3 palmFwd, Vector3 palmUp, float blend)
        {
            if (blend <= 0.001f) return;
            Vector3 outward = Vector3.Cross(palmUp, palmFwd).normalized * (isRightHand ? 1f : -1f);

            // Relaxed open thumb resting gently alongside palm edge
            AimChainSegment(chains[0, 0], chains[0, 1], (palmFwd * 0.78f - outward * 0.42f + palmUp * 0.08f).normalized, blend);
            AimChainSegment(chains[0, 1], chains[0, 2], (palmFwd * 0.88f - outward * 0.24f + palmUp * 0.04f).normalized, blend);

            // Restrained, graceful extended fingers with soft organic cascade (zero clenched fist or limp wrist!)
            for (int f = 1; f <= 4; f++)
            {
                float splay = (f - 2.0f) * 0.045f;
                float d1 = 0.04f + (f - 1) * 0.025f;
                float d2 = 0.08f + (f - 1) * 0.038f;
                Vector3 dir1 = (palmFwd + outward * splay - palmUp * d1).normalized;
                Vector3 dir2 = (palmFwd + outward * (splay * 0.65f) - palmUp * d2).normalized;
                AimChainSegment(chains[f, 0], chains[f, 1], dir1, blend);
                AimChainSegment(chains[f, 1], chains[f, 2], dir2, blend);
            }
        }

        private static void AimChainSegment(Transform joint, Transform child, Vector3 desiredWorldDir, float blend)
        {
            if (joint == null || child == null) return;
            Vector3 cur = child.position - joint.position;
            if (cur.sqrMagnitude < 1e-7f) return;
            Quaternion full = Quaternion.FromToRotation(cur.normalized, desiredWorldDir) * joint.rotation;
            joint.rotation = blend >= 0.999f ? full : Quaternion.Slerp(joint.rotation, full, blend);
        }

        private void ApplyCharacterPropIK(float dt)
        {
            bool handoverActive = heldClipboard != null && heldClipboard.activeSelf &&
                !string.IsNullOrEmpty(ActiveActionName) && ActiveActionName.IndexOf("Handover", StringComparison.OrdinalIgnoreCase) >= 0;
            float targetIk = handoverActive ? 1f : 0f;
            propIkWeight = Mathf.MoveTowards(propIkWeight, targetIk, dt * 4.5f);
            if (propIkWeight <= 0.001f || rightArm == null || rightForeArm == null || rightHand == null)
                return;

            // Present F101 clipboard naturally at counter / chest height with relaxed downward elbows
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 up = transform.up;
            Vector3 rGoal = transform.position + up * 1.11f + fwd * 0.37f + right * 0.09f;
            Vector3 rElbowHint = transform.position + up * 0.92f - fwd * 0.06f + right * 0.28f;
            HandKinematics.Arm(rightArm, rightForeArm, rightHand, rGoal, rElbowHint, propIkWeight * 0.60f);

            if (leftArm != null && leftForeArm != null && leftHand != null)
            {
                Vector3 lGoal = transform.position + up * 1.095f + fwd * 0.37f - right * 0.085f;
                Vector3 lElbowHint = transform.position + up * 0.92f - fwd * 0.04f - right * 0.28f;
                HandKinematics.Arm(leftArm, leftForeArm, leftHand, lGoal, lElbowHint, propIkWeight * 0.52f);
            }
        }

        internal void MeasureStanceSlip(string clipName, float worldSpeedMps,
            out float medianSlipMps, out float p95SlipMps, out float shoeSoleMedianSlipMps)
        {
            bool wasActive = gameObject.activeSelf;
            if (!wasActive) gameObject.SetActive(true);
            AnimatorCullingMode prevCull = AnimatorCullingMode.CullUpdateTransforms;
            bool wasPlaying = false;
            try
            {
                if (!graph.IsValid())
                {
                    CacheBonesAndShapes();
                    BuildPlayableGraph();
                }
                if (rigAnimator != null)
                {
                    prevCull = rigAnimator.cullingMode;
                    rigAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
                PlayAction(clipName, 0.001f, restart: true);
                wasPlaying = graph.IsValid() && graph.IsPlaying();
                AnimationClip clip = (activeSlot >= 0 && activeSlot < clips.Length) ? clips[activeSlot] : null;
                const float fps = 30f;
                const int frames = 61;
                var slips = new List<float>(64);
                var soleSlips = new List<float>(64);
                Vector3 prevL = Vector3.zero, prevR = Vector3.zero;
                Vector3 prevSoleL = Vector3.zero, prevSoleR = Vector3.zero;
                bool hasPrev = false;

                Transform tL = leftToe != null ? leftToe : leftFoot;
                Transform tR = rightToe != null ? rightToe : rightFoot;
                Transform fL = leftFoot != null ? leftFoot : tL;
                Transform fR = rightFoot != null ? rightFoot : tR;

                for (int f = 0; f < frames; f++)
                {
                    SetActionTime(f / fps);
                    Vector3 pL = transform.InverseTransformPoint(tL.position);
                    Vector3 pR = transform.InverseTransformPoint(tR.position);
                    // Shoe sole contact point right below mid-foot/toe (y = 0 in character local space)
                    Vector3 sL = Vector3.Lerp(transform.InverseTransformPoint(fL.position), pL, 0.65f);
                    Vector3 sR = Vector3.Lerp(transform.InverseTransformPoint(fR.position), pR, 0.65f);

                    if (hasPrev)
                    {
                        float minCurY = Mathf.Min(pL.y, pR.y);
                        float minPrevY = Mathf.Min(prevL.y, prevR.y);
                        // In Unity local space, character faces +Z, so planted foot sweeps backward along -Z at -worldSpeedMps!
                        if (pL.y <= minCurY + 0.005f && prevL.y <= minPrevY + 0.005f && Mathf.Abs(pL.y - prevL.y) * fps <= 0.08f)
                        {
                            float backSpeed = -(pL.z - prevL.z) * fps;
                            slips.Add(Mathf.Abs(backSpeed - worldSpeedMps));
                            float soleBackSpeed = -(sL.z - prevSoleL.z) * fps;
                            soleSlips.Add(Mathf.Abs(soleBackSpeed - worldSpeedMps));
                        }
                        if (pR.y <= minCurY + 0.005f && prevR.y <= minPrevY + 0.005f && Mathf.Abs(pR.y - prevR.y) * fps <= 0.08f)
                        {
                            float backSpeed = -(pR.z - prevR.z) * fps;
                            slips.Add(Mathf.Abs(backSpeed - worldSpeedMps));
                            float soleBackSpeed = -(sR.z - prevSoleR.z) * fps;
                            soleSlips.Add(Mathf.Abs(soleBackSpeed - worldSpeedMps));
                        }
                    }
                    prevL = pL;
                    prevR = pR;
                    prevSoleL = sL;
                    prevSoleR = sR;
                    hasPrev = true;
                }
                slips.Sort();
                soleSlips.Sort();
                medianSlipMps = slips.Count > 0 ? slips[slips.Count / 2] : 99f;
                p95SlipMps = slips.Count > 0 ? slips[Mathf.Clamp(Mathf.RoundToInt((slips.Count - 1) * 0.95f), 0, slips.Count - 1)] : 99f;
                shoeSoleMedianSlipMps = soleSlips.Count > 0 ? soleSlips[soleSlips.Count / 2] : medianSlipMps;
                Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "CTCC_STRIDE_CHECK {0} animRoot={1} clip={2} samples={3} med={4:F4} p95={5:F4} sole={6:F4}",
                    characterId, rigAnimator != null ? rigAnimator.name : "null",
                    clip != null ? clip.name : "null", slips.Count, medianSlipMps, p95SlipMps, shoeSoleMedianSlipMps));
            }
            finally
            {
                if (wasPlaying && graph.IsValid()) graph.Play();
                if (rigAnimator != null) rigAnimator.cullingMode = prevCull;
                if (!wasActive) gameObject.SetActive(false);
            }
        }

        private bool HasVisibleSkin()
        {
            for (int i = 0; i < faceBindings.Count; i++)
                if (faceBindings[i].smr != null && faceBindings[i].smr.isVisible)
                    return true;
            return false;
        }

        private void ApplyGazeAndJaw()
        {
            float dt = AnimationDelta;

            // 1. Eye-lead Head/Neck Gaze with organic micro-saccades (prevents static mannequin stare!)
            if (enableLookAt && headBone != null)
            {
                Vector3 toTarget = LookTarget == null ? Vector3.zero : LookTarget.position - headBone.position;
                Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
                float goalYaw = 0f;
                float goalPitch = 0f;
                bool hasValidTarget = toTarget.sqrMagnitude >= 0.04f && toTarget.sqrMagnitude <= 225f && localDir.z >= 0.12f;

                if (hasValidTarget)
                {
                    goalYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg + GazeYawBias, -36f, 36f);
                    goalPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.95f, 0.95f)) * Mathf.Rad2Deg + GazePitchBias, -14f, 16f);

                    // Anti-uncanny close-up guard (Upgrade #8): at very close range (<1.35 m), gently soften into
                    // a natural three-quarter downward glance instead of locking an intense frontal mannequin stare.
                    if (EnableCloseUpAversion && toTarget.sqrMagnitude < 1.35f * 1.35f)
                    {
                        float proximity = 1f - Mathf.InverseLerp(0.65f, 1.35f, toTarget.magnitude);
                        goalYaw = Mathf.Clamp(goalYaw + proximity * 12f, -36f, 36f);
                        goalPitch = Mathf.Clamp(goalPitch + proximity * 7.5f, -14f, 16f);
                    }

                    // Subtle living human micro-saccades between left eye / right eye / desk edge
                    saccadeTimer -= dt;
                    if (saccadeTimer <= 0f)
                    {
                        float seed = Time.unscaledTime * 3.17f + transform.position.x;
                        saccadeYaw = ReducedMotion ? 0f : Mathf.Sin(seed * 2.3f) * 2.1f + Mathf.Cos(seed * 0.71f) * 0.9f;
                        saccadePitch = ReducedMotion ? 0f : Mathf.Cos(seed * 1.9f) * 1.35f;
                        saccadeTimer = 0.72f + (Mathf.Sin(seed * 1.13f) * 0.5f + 0.5f) * 1.55f;
                    }
                    // Natural blink triggered when making a large sudden gaze shift (>15 deg)
                    if (Mathf.Abs(goalYaw - headYaw) > 15f && blinkPhase < 0f && enableBlink)
                        blinkPhase = 0f;
                }
                else
                {
                    saccadeYaw = 0f;
                    saccadePitch = 0f;
                }

                // Eyes lead swiftly (220 deg/s); neck + head follow smoothly (68 deg/s)
                float eyeSpeed = ReducedMotion ? 260f : 220f;
                float headSpeed = ReducedMotion ? 150f : 68f;
                eyeYaw = Mathf.MoveTowards(eyeYaw, goalYaw + saccadeYaw, dt * eyeSpeed);
                eyePitch = Mathf.MoveTowards(eyePitch, goalPitch + saccadePitch, dt * eyeSpeed);
                if (receptionPen != null && !ReducedMotion)
                {
                    float follow = 1f - Mathf.Exp(-dt * 6.8f);
                    headYaw = Mathf.Lerp(headYaw, goalYaw + speechTurn, follow);
                    headPitch = Mathf.Lerp(headPitch, goalPitch + currentNodDeg, follow);
                }
                else
                {
                    headYaw = Mathf.MoveTowards(headYaw, goalYaw, dt * headSpeed);
                    headPitch = Mathf.MoveTowards(headPitch, goalPitch + currentNodDeg, dt * headSpeed);
                }

                // Distribute gaze across Neck (32%) + Head (68%) for natural cervical posture!
                if (neckBone != null && neckBone.parent != null)
                {
                    Quaternion curN = neckBone.localRotation;
                    if (!hasLookRotation || Mathf.Abs(Quaternion.Dot(curN, appliedNeckRotation)) < 0.999999f)
                        unmodifiedNeckRotation = curN;
                    Quaternion offN = Quaternion.AngleAxis(headYaw * 0.24f, transform.up) *
                        Quaternion.AngleAxis(headPitch * 0.20f, transform.right);
                    Quaternion pN = neckBone.parent.rotation;
                    appliedNeckRotation = Quaternion.Inverse(pN) * offN * pN * unmodifiedNeckRotation;
                    neckBone.localRotation = appliedNeckRotation;
                }

                if (headBone.parent != null)
                {
                    Quaternion curH = headBone.localRotation;
                    if (!hasLookRotation || Mathf.Abs(Quaternion.Dot(curH, appliedHeadRotation)) < 0.999999f)
                        unmodifiedHeadRotation = curH;
                    Quaternion offH = Quaternion.AngleAxis(headYaw * 0.48f, transform.up) *
                        Quaternion.AngleAxis(headPitch * 0.42f, transform.right) *
                        Quaternion.AngleAxis(speechTilt, transform.forward);
                    Quaternion pH = headBone.parent.rotation;
                    appliedHeadRotation = Quaternion.Inverse(pH) * offH * pH * unmodifiedHeadRotation;
                    headBone.localRotation = appliedHeadRotation;
                }
                hasLookRotation = true;

                // Eyes take the remaining difference + micro-saccade lead + binocular vergence using world-axis conjugation!
                // (Fixes MakeHuman/Mixamo mirrored & tilted LeftEye/RightEye local bone axes that rolled eyes on raw Euler!)
                float remYaw = Mathf.Clamp(eyeYaw - headYaw * 0.68f, -18f, 18f);
                float remPitch = Mathf.Clamp(eyePitch - headPitch * 0.60f, -11f, 11f);
                float distToTarget = hasValidTarget ? toTarget.magnitude : 4.0f;
                float vergenceDeg = hasValidTarget ? Mathf.Clamp(Mathf.Rad2Deg * Mathf.Atan(0.0315f / Mathf.Max(0.45f, distToTarget)), 0f, 4.2f) : 0f;

                Quaternion headFrame = Quaternion.AngleAxis(headYaw * 0.72f, transform.up) *
                                       Quaternion.AngleAxis(headPitch * 0.62f, transform.right);
                Vector3 eyeUpAxis = headFrame * transform.up;
                Vector3 eyeRightAxis = headFrame * transform.right;

                if (eyeLeft != null && eyeLeft.parent != null)
                {
                    Quaternion deltaL = Quaternion.AngleAxis(remYaw + vergenceDeg, eyeUpAxis) *
                                        Quaternion.AngleAxis(remPitch, eyeRightAxis);
                    Quaternion pL = eyeLeft.parent.rotation;
                    eyeLeft.localRotation = Quaternion.Inverse(pL) * deltaL * pL * eyeLeftRestLocal;
                }
                if (eyeRight != null && eyeRight.parent != null)
                {
                    Quaternion deltaR = Quaternion.AngleAxis(remYaw - vergenceDeg, eyeUpAxis) *
                                        Quaternion.AngleAxis(remPitch, eyeRightAxis);
                    Quaternion pR = eyeRight.parent.rotation;
                    eyeRight.localRotation = Quaternion.Inverse(pR) * deltaR * pR * eyeRightRestLocal;
                }
            }

            // 2. Subtle articulated lower-jaw pitch coupled to phonetic lip-sync (moves lower teeth & tongue!)
            if (jawBone != null && jawBone.parent != null && enableLipSync)
            {
                Quaternion curJ = jawBone.localRotation;
                if (!hasJawRotation || Mathf.Abs(Quaternion.Dot(curJ, appliedJawRotation)) < 0.999999f)
                    unmodifiedJawRotation = curJ;
                Quaternion jawOff = Quaternion.AngleAxis(currentJawRad * Mathf.Rad2Deg, transform.right);
                Quaternion pJ = jawBone.parent.rotation;
                appliedJawRotation = Quaternion.Inverse(pJ) * jawOff * pJ * unmodifiedJawRotation;
                jawBone.localRotation = appliedJawRotation;
                hasJawRotation = true;
            }
        }

        private void UpdateMixerFade(float dt)
        {
            if (!graph.IsValid() || activeSlot < 0) return;
            if (previousSlot >= 0 && previousSlot != activeSlot)
            {
                fadeTimer += dt;
                float t = Mathf.Clamp01(fadeTimer / fadeDuration);
                t = t * t * (3f - 2f * t);
                for (int i = 0; i < clips.Length; i++)
                {
                    if (i == activeSlot) mixer.SetInputWeight(i, t);
                    else if (i == previousSlot) mixer.SetInputWeight(i, 1f - t);
                    else mixer.SetInputWeight(i, 0f);
                }
                if (fadeTimer >= fadeDuration)
                {
                    previousSlot = -1;
                    mixerWeightsDirty = false;
                }
            }
            else if (mixerWeightsDirty)
            {
                for (int i = 0; i < clips.Length; i++)
                    mixer.SetInputWeight(i, i == activeSlot ? 1f : 0f);
                mixerWeightsDirty = false;
            }
        }

        private void UpdateFacialAnimation(float dt)
        {
            if (faceBindings.Count == 0) return;

            // Smooth the expression & micro-expression base independently of the speaker's visibility (0 managed allocs!).
            curWarm = Mathf.MoveTowards(curWarm, targetWarm, dt * 115f);
            curConcern = Mathf.MoveTowards(curConcern, targetConcern, dt * 115f);
            curSorrow = Mathf.MoveTowards(curSorrow, targetSorrow, dt * 115f);
            curBrowDown = Mathf.MoveTowards(curBrowDown, targetBrowDown, dt * 110f);
            curEyeWide = Mathf.MoveTowards(curEyeWide, targetEyeWide, dt * 140f);
            curEyeSquint = Mathf.MoveTowards(curEyeSquint, targetEyeSquint, dt * 115f);
            curNoseWrinkle = Mathf.MoveTowards(curNoseWrinkle, targetNoseWrinkle, dt * 100f);

            // Biologically coupled vertical eyelid follow: upper lids gently lower when gazing down / writing at ledger!
            bool isWritingClip = !string.IsNullOrEmpty(ActiveActionName) &&
                                 ActiveActionName.IndexOf("ReceptionWrite", StringComparison.OrdinalIgnoreCase) >= 0;
            float gazeDownPitch = isWritingClip && LookTarget == null ? 16f : eyePitch;
            float wantLidFollow = Mathf.Clamp01((gazeDownPitch - 1.5f) / 20f) * 30f;
            float wantEyeWideFollow = Mathf.Clamp01((-gazeDownPitch - 1.5f) / 14f) * 18f;
            currentLidFollow = Mathf.MoveTowards(currentLidFollow, wantLidFollow, dt * 165f);
            currentEyeWideFollow = Mathf.MoveTowards(currentEyeWideFollow, wantEyeWideFollow, dt * 145f);

            // 2. Natural non-rhythmic blinking (3.0 - 5.6 s cadence; quick close, softer open!)
            float blinkWeight = 0f;
            if (enableBlink)
            {
                if (blinkPhase >= 0f)
                {
                    blinkPhase += dt * (blinkPhase < 0.42f ? 9.5f : 6.0f);
                    blinkWeight = blinkPhase < 1f ? Mathf.Sin(blinkPhase * Mathf.PI) * 100f : 0f;
                    if (blinkPhase >= 1f)
                    {
                        blinkPhase = -1f;
                        blinkCooldown = 2.9f + (Mathf.Sin(Time.unscaledTime * 1.73f + transform.position.z) * 0.5f + 0.5f) * 2.7f;
                    }
                }
                else
                {
                    blinkCooldown -= dt;
                    if (blinkCooldown <= 0f) blinkPhase = 0f;
                }
            }

            // 3. Offline 30 Hz Vietnamese Phonetic Lip-Sync (with graceful acoustic fallback if track absent)
            float tPP = 0f, tFF = 0f, tTH = 0f, tCH = 0f;
            float tAA = 0f, tEE = 0f, tIH = 0f, tOH = 0f, tOO = 0f, tUH = 0f, tMM = 0f, tJaw = 0f;
            float tBrow = 0f, tNod = 0f, asymmetry = 0f;
            float tilt = 0f, turn = 0f;

            bool forced = enableLipSync && forcedSpeechTime >= 0f && activeTrack != null && activeTrack.frames != null && activeTrack.frames.Length > 0;
            bool speaking = forced || (enableLipSync && voiceSource != null &&
                (voiceSource.isPlaying || (speechPaused && activeTrack != null)));
            if (speaking && activeTrack != null && activeTrack.frames != null && activeTrack.frames.Length > 0)
            {
                AudioClip clip = forced ? null : voiceSource.clip;
                float playT = forced ? forcedSpeechTime :
                    clip != null ? voiceSource.timeSamples / (float)clip.frequency : 0f;

                float fps = activeTrack.fps > 1f ? activeTrack.fps : 30f;
                float fPos = Mathf.Clamp(playT * fps, 0f, activeTrack.frames.Length - 1);
                int i0 = Mathf.FloorToInt(fPos);
                int i1 = Mathf.Min(i0 + 1, activeTrack.frames.Length - 1);
                float a = fPos - i0;
                var f0 = activeTrack.frames[i0];
                var f1 = activeTrack.frames[i1];

                // Calm, natural conversational speech articulation (gentle realistic Vietnamese lip aperture, never shouting!)
                tPP = Mathf.Lerp(f0.pp, f1.pp, a) * 66f;
                tFF = Mathf.Lerp(f0.ff, f1.ff, a) * 58f;
                tTH = Mathf.Lerp(f0.th, f1.th, a) * 52f;
                tCH = Mathf.Lerp(f0.ch, f1.ch, a) * 52f;
                tAA = Mathf.Lerp(f0.aa, f1.aa, a) * 44f;
                tEE = Mathf.Lerp(f0.ee, f1.ee, a) * 52f;
                tIH = Mathf.Lerp(f0.ih, f1.ih, a) * 48f;
                tOH = Mathf.Lerp(f0.oh, f1.oh, a) * 45f;
                tOO = Mathf.Lerp(f0.oo, f1.oo, a) * 48f;
                tUH = Mathf.Lerp(f0.uh, f1.uh, a) * 44f;
                tMM = Mathf.Lerp(f0.mm, f1.mm, a) * 54f;
                tJaw = Mathf.Lerp(f0.jaw, f1.jaw, a) * 38f;
                tBrow = Mathf.Lerp(f0.brow, f1.brow, a) * 42f;
                tNod = ReducedMotion ? 0f : Mathf.Lerp(f0.nod, f1.nod, a) * 3.2f;
                ApplyReceptionAccent(activeLineId, playT, ref tBrow, ref tNod, out asymmetry);
                // A bilabial closure overrides the jaw aperture left by adjacent vowels.
                tJaw *= 1f - Mathf.Max(tPP / 68f, tMM / 55f) * 0.86f;
                if (receptionPen != null && (activeLineId == "CH01-D03" || activeLineId == "CH01-D05" || activeLineId == "CH01-D07"))
                {
                    // Closed lips dominate neighbouring open vowels while the jaw and lower teeth settle.
                    float seal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(10f, 54f, Mathf.Max(tPP,tMM)));
                    tPP *= 1.30f;
                    tAA *= 1.18f * (1f - seal);
                    tOH *= 1.13f * (1f - seal);
                    tOO *= 1.20f * (1f - seal);
                    tEE *= 1.13f * (1f - seal);
                    tIH *= 1f - seal;
                    tUH *= 1f - seal;
                    tJaw *= 1.25f * (1f - seal);
                    tBrow *= .65f;
                    if (!ReducedMotion)
                    {
                        if (activeLineId == "CH01-D03")
                        {
                            float recognition = Accent(playT, .03f, .49f, 1.06f);
                            tilt = -3.0f * recognition;
                            turn = 3.2f * recognition;
                            tBrow += 16f * recognition;
                        }
                        else if (activeLineId == "CH01-D05")
                        {
                            float indicate = Accent(playT, .18f, .95f, 1.88f);
                            float confide = Accent(playT, 2.53f, 2.92f, 3.52f);
                            tilt = 2.5f * indicate - 1.8f * confide;
                            turn = 4.2f * indicate - 2.6f * confide;
                            tNod += 2.5f * confide;
                            tBrow += 14f * indicate - 5f * confide;
                        }
                        else
                        {
                            float caution = Accent(playT, .32f, .99f, 1.47f);
                            float soften = Accent(playT, 1.50f, 1.96f, 2.54f);
                            tilt = -2.6f * soften;
                            turn = -3f * caution;
                            tBrow += 15f * caution;
                            asymmetry += 4f * soften;
                        }
                    }
                }
            }
            else if (speaking)
            {
                // Smooth RMS/ZCR fallback only when an unmapped clip plays without a JSON alignment track
                voiceSource.GetOutputData(sampleBuffer, 0);
                float sumSq = 0f;
                int zcr = 0;
                for (int i = 1; i < sampleBuffer.Length; i++)
                {
                    float s = sampleBuffer[i];
                    sumSq += s * s;
                    if ((s >= 0f) != (sampleBuffer[i - 1] >= 0f)) zcr++;
                }
                float rms = Mathf.Sqrt(sumSq / sampleBuffer.Length);
                float env = Mathf.Clamp01((rms - 0.008f) * 7.5f);
                float bright = Mathf.Clamp01((zcr / (float)sampleBuffer.Length - 0.04f) * 4.2f);
                if (env > 0.06f)
                {
                    tAA = env * (1f - bright * 0.45f) * 78f;
                    tEE = env * bright * 64f;
                    tOH = env * (1f - bright) * 50f;
                    tJaw = env * 62f;
                }
                else
                {
                    tMM = 18f;
                }
            }

            float vRate = dt * 780f;
            visemeTargets[0] = tPP;
            visemeTargets[1] = tFF;
            visemeTargets[2] = tTH;
            visemeTargets[3] = tCH;
            visemeTargets[4] = tAA;
            visemeTargets[5] = tEE;
            visemeTargets[6] = tIH;
            visemeTargets[7] = tOH;
            visemeTargets[8] = tOO;
            visemeTargets[9] = tUH;
            visemeTargets[10] = tMM;
            visemeTargets[11] = tJaw;
            for (int i = 0; i < curVisemes.Length; i++)
                curVisemes[i] = Mathf.MoveTowards(curVisemes[i], visemeTargets[i], vRate);

            curBrowAccent = Mathf.MoveTowards(curBrowAccent, tBrow, dt * 160f);
            currentAsymmetry = Mathf.MoveTowards(currentAsymmetry, asymmetry, dt * 55f);
            currentNodDeg = Mathf.MoveTowards(currentNodDeg, tNod, dt * 22f);
            float tissueFollow = 1f - Mathf.Exp(-dt * 13f);
            speechTilt = Mathf.Lerp(speechTilt, tilt, tissueFollow);
            speechTurn = Mathf.Lerp(speechTurn, turn, tissueFollow);
            currentJawRad = Mathf.MoveTowards(currentJawRad, (curVisemes[11] / 100f) * 0.065f, dt * 2.0f);
            currentBlink = blinkWeight;
        }

        private void ApplyFaceWeights()
        {
            // Synchronize each LOD as soon as Unity reports it visible. Prime all tiers on activation.
            for (int i = 0; i < faceBindings.Count; i++)
            {
                var b = faceBindings[i];
                if (b.smr == null) continue;
                bool visible = b.smr.isVisible;
                bool write = visible || b.wasVisible || poseDirty;
                b.wasVisible = visible;
                if (!write) continue;
                SetShape(b.smr, b.warm, curWarm);
                SetShape(b.smr, b.smileL, Mathf.Max(0f, currentAsymmetry));
                SetShape(b.smr, b.smileR, Mathf.Max(0f, -currentAsymmetry));
                SetShape(b.smr, b.concern, curConcern);
                SetShape(b.smr, b.sorrow, curSorrow);
                SetShape(b.smr, b.browInnerUp, Mathf.Clamp(curBrowAccent + curSorrow * 0.35f, 0f, 100f));
                SetShape(b.smr, b.browOuterUpL, Mathf.Max(0f, curBrowAccent * .56f - speechTilt * 1.8f));
                SetShape(b.smr, b.browOuterUpR, Mathf.Max(0f, curBrowAccent * .44f + speechTilt * 1.8f));

                // All 7 newly active FACS micro-expression channels (0 B/frame GC):
                // Brow_Down (concentration / tension), Eye_Squint (Duchenne AU6/AU7 warmth & concern), Eye_Wide (recognition/up-gaze), Nose_Wrinkle!
                float browDownBase = Mathf.Clamp(curBrowDown + curConcern * 0.32f, 0f, 85f);
                SetShape(b.smr, b.browDownL, browDownBase * 1.03f);
                SetShape(b.smr, b.browDownR, browDownBase * 0.96f);

                float blinkEff = Mathf.Clamp(Mathf.Max(currentBlink, currentLidFollow), 0f, 100f);
                SetShape(b.smr, b.blinkL, blinkEff);
                SetShape(b.smr, b.blinkR, blinkEff);

                // Suppress Eye_Wide during active blinks so lids never fight!
                float blinkGate = 1f - Mathf.Clamp01(currentBlink / 45f);
                float eyeWideEff = Mathf.Clamp((curEyeWide + currentEyeWideFollow) * blinkGate, 0f, 70f);
                SetShape(b.smr, b.eyeWideL, eyeWideEff);
                SetShape(b.smr, b.eyeWideR, eyeWideEff * 0.96f);

                float squintBase = Mathf.Clamp((curEyeSquint + curWarm * 0.36f + curConcern * 0.22f) * blinkGate, 0f, 75f);
                SetShape(b.smr, b.eyeSquintL, squintBase * 1.04f);
                SetShape(b.smr, b.eyeSquintR, squintBase * 0.95f);

                SetShape(b.smr, b.noseWrinkle, Mathf.Clamp(curNoseWrinkle + curSorrow * 0.08f, 0f, 45f));

                SetShape(b.smr, b.vPP, curVisemes[0]);
                SetShape(b.smr, b.vFF, curVisemes[1]);
                SetShape(b.smr, b.vTH, curVisemes[2]);
                SetShape(b.smr, b.vCH, curVisemes[3]);
                SetShape(b.smr, b.vAA, curVisemes[4]);
                SetShape(b.smr, b.vEE, curVisemes[5]);
                SetShape(b.smr, b.vIH, curVisemes[6]);
                SetShape(b.smr, b.vOH, curVisemes[7]);
                SetShape(b.smr, b.vOO, curVisemes[8]);
                SetShape(b.smr, b.vUH, curVisemes[9]);
                SetShape(b.smr, b.vMM, curVisemes[10]);
                SetShape(b.smr, b.jawOpen, curVisemes[11] * 0.55f);
            }
            poseDirty = false;
        }

        private void ApplyReceptionAccent(string line, float time, ref float brow, ref float nod, out float asymmetry)
        {
            asymmetry = 0f;
            // Authored emotional beats aligned to VieNeu v3 Turbo voice timestamps.
            switch (line)
            {
                case "CH01-D03":
                    float chide = Accent(time, 0.14f, 0.62f, 1.45f);
                    brow += 9f * chide;
                    asymmetry = 6f * chide;
                    break;
                case "CH01-D05":
                    float redirect = Accent(time, 0.85f, 1.85f, 3.10f);
                    brow += 13f * redirect;
                    if (!ReducedMotion) nod -= 1.6f * redirect;
                    asymmetry = -5f * redirect;
                    break;
                case "CH01-D07":
                    float reluctance = Accent(time, 0.45f, 1.40f, 2.85f);
                    brow *= 1f - 0.35f * reluctance;
                    if (!ReducedMotion) nod += 2.4f * reluctance;
                    break;
                case "CH01-D08":
                    float gentleExplain = Accent(time, 0.35f, 1.25f, 2.60f);
                    brow += 8f * gentleExplain;
                    if (!ReducedMotion) nod += 1.4f * gentleExplain;
                    break;
                case "CH01-D09":
                    float quietCare = Accent(time, 0.30f, 1.10f, 2.20f);
                    brow += 7f * quietCare;
                    asymmetry = 4f * quietCare;
                    break;
                case "CH01-D16":
                    float urgency = Accent(time, 0.25f, 1.05f, 2.30f);
                    brow += 14f * urgency;
                    if (!ReducedMotion) nod -= 1.8f * urgency;
                    break;
                case "CH02-D03":
                    float childQuestion = Accent(time, 0.40f, 1.20f, 2.10f);
                    brow += 12f * childQuestion;
                    if (!ReducedMotion) nod -= 1.5f * childQuestion;
                    break;
                case "CH02-D05":
                case "CH03-D05":
                    float sternWarning = Accent(time, 0.15f, 0.75f, 1.60f);
                    brow += 11f * sternWarning;
                    if (!ReducedMotion) nod += 1.8f * sternWarning;
                    break;
            }
        }

        private static float Accent(float time, float start, float peak, float end) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, peak, time)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(peak, end, time)));

        private static void SetShape(SkinnedMeshRenderer smr, int idx, float weight)
        {
            if (idx >= 0 && Mathf.Abs(smr.GetBlendShapeWeight(idx) - weight) > 0.05f)
                smr.SetBlendShapeWeight(idx, weight);
        }
    }
}
