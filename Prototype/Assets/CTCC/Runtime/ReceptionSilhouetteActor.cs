using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// Dedicated 3D humanoid silhouette actor for CH01 B02 behind the reception glass.
    /// Completely decoupled from CHAR002 LanActor (which remains strictly inactive in 2012 Layer R):
    /// uses only the outer body/hair/garment silhouette envelope (0 eyes, 0 teeth, 0 tongue, 0 colliders),
    /// renders strictly before ReceptionGlazing with CTCC/ReceptionSilhouette, and drives subtle
    /// living breath + uncanny head-only turn + smooth shadow-mist dissolution at 0 B/frame GC.
    /// </summary>
    public sealed class ReceptionSilhouetteActor : MonoBehaviour
    {
        public AnimationClip idleClip;
        public AnimationClip stepClip;
        public Material silhouetteMaterialAsset;
        public Material silhouetteHairMaterialAsset;

        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private AnimationClipPlayable idlePlayable;
        private AnimationClipPlayable stepPlayable;
        private Animator rigAnimator;

        private Transform neckBone;
        private Transform headBone;
        private Quaternion neckAppliedRot;
        private Quaternion headAppliedRot;
        private Quaternion neckBaseRot;
        private Quaternion headBaseRot;
        private bool hasHeadOverride;

        private Material runtimeMat;
        private Material runtimeHairMat;
        private Renderer[] renderers = Array.Empty<Renderer>();

        private float currentYawDeg;
        private float currentPitchDeg;
        private float targetYawDeg;
        private float targetPitchDeg;
        private float retreatWeight;
        private bool reducedMotion;

        private static readonly int IdPresence = Shader.PropertyToID("_Presence");
        private static readonly int IdDissolve = Shader.PropertyToID("_Dissolve");
        private static readonly int IdBacklightPosWS = Shader.PropertyToID("_BacklightPosWS");
        private static readonly int IdWarmRimStrength = Shader.PropertyToID("_WarmRimStrength");
        private static readonly int IdCoolRimStrength = Shader.PropertyToID("_CoolRimStrength");
        private static readonly int IdReducedMotion = Shader.PropertyToID("_ReducedMotion");

        public Material RuntimeMaterial => runtimeMat;
        public bool HasValidMaterial => runtimeMat != null && runtimeMat.shader != null &&
                                        runtimeMat.shader.name == "CTCC/ReceptionSilhouette";
        public float CurrentHeadYawDeg => currentYawDeg;

        private void Awake()
        {
            BindRenderersAndMaterial();
            CacheBones();
            BuildGraph();
        }

        private void OnEnable()
        {
            if (graph.IsValid())
                graph.Play();
        }

        private void OnDisable()
        {
            if (graph.IsValid())
                graph.Stop();
            ClearHeadOverride();
        }

        private void OnDestroy()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (runtimeMat != null)
            {
                Destroy(runtimeMat);
                runtimeMat = null;
            }
            if (runtimeHairMat != null)
            {
                Destroy(runtimeHairMat);
                runtimeHairMat = null;
            }
        }

        private void BindRenderersAndMaterial()
        {
            var sourceMat = silhouetteMaterialAsset;
            if (sourceMat != null)
            {
                runtimeMat = new Material(sourceMat) { name = "CTCC_B02_ReceptionSilhouette_Runtime" };
            }
            else
            {
                var shader = Shader.Find("CTCC/ReceptionSilhouette") ?? Shader.Find("CTCC/ApparitionSoft");
                if (shader != null)
                    runtimeMat = new Material(shader) { name = "CTCC_B02_ReceptionSilhouette_Runtime" };
            }

            if (silhouetteHairMaterialAsset != null)
                runtimeHairMat = new Material(silhouetteHairMaterialAsset) { name = "CTCC_B02_ReceptionSilhouetteHair_Runtime" };

            renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer smr)
                    smr.updateWhenOffscreen = true;
                bool isHair = r.name.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0;
                var targetMat = (isHair && runtimeHairMat != null) ? runtimeHairMat : runtimeMat;
                if (targetMat != null)
                {
                    int slotCount = Mathf.Max(1, r.sharedMaterials != null ? r.sharedMaterials.Length : 1);
                    var slots = new Material[slotCount];
                    for (int s = 0; s < slotCount; s++) slots[s] = targetMat;
                    r.sharedMaterials = slots;
                }
            }
        }

        private void CacheBones()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "mixamorig:Neck" || t.name == "Neck") neckBone = t;
                else if (t.name == "mixamorig:Head" || t.name == "Head") headBone = t;
            }
        }

        private void BuildGraph()
        {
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

            rigAnimator = animRoot.GetComponent<Animator>();
            if (rigAnimator == null) rigAnimator = GetComponentInChildren<Animator>(true);
            if (rigAnimator == null) rigAnimator = animRoot.gameObject.AddComponent<Animator>();
            rigAnimator.applyRootMotion = false;
            rigAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            if (idleClip == null) return;

            graph = PlayableGraph.Create("CTCC_B02_Silhouette");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            var output = AnimationPlayableOutput.Create(graph, "Anim", rigAnimator);
            output.SetSourcePlayable(mixer);

            idlePlayable = AnimationClipPlayable.Create(graph, idleClip);
            idlePlayable.SetApplyFootIK(false);
            idlePlayable.SetApplyPlayableIK(false);
            idlePlayable.SetSpeed(0.58);
            graph.Connect(idlePlayable, 0, mixer, 0);
            mixer.SetInputWeight(0, 1f);

            var secondClip = stepClip != null ? stepClip : idleClip;
            stepPlayable = AnimationClipPlayable.Create(graph, secondClip);
            stepPlayable.SetApplyFootIK(false);
            stepPlayable.SetApplyPlayableIK(false);
            stepPlayable.SetSpeed(0.68);
            graph.Connect(stepPlayable, 0, mixer, 1);
            mixer.SetInputWeight(1, 0f);

            if (isActiveAndEnabled) graph.Play();
        }

        public void ResetPose(bool isReducedMotion)
        {
            reducedMotion = isReducedMotion;
            currentYawDeg = 0f;
            currentPitchDeg = isReducedMotion ? 0f : 6.5f;
            targetYawDeg = 0f;
            targetPitchDeg = currentPitchDeg;
            retreatWeight = 0f;

            if (graph.IsValid())
            {
                idlePlayable.SetTime(0d);
                idlePlayable.SetSpeed(isReducedMotion ? 0.0 : 0.58);
                stepPlayable.SetTime(0d);
                mixer.SetInputWeight(0, 1f);
                mixer.SetInputWeight(1, 0f);
                graph.Evaluate(0f);
            }
            ClearHeadOverride();
        }

        public void SetHeadTurnTarget(float yawDeg, float pitchDeg, bool instant = false)
        {
            targetYawDeg = Mathf.Clamp(yawDeg, -42f, 42f);
            targetPitchDeg = Mathf.Clamp(pitchDeg, -14f, 16f);
            if (instant)
            {
                currentYawDeg = targetYawDeg;
                currentPitchDeg = targetPitchDeg;
            }
        }

        public void SetRetreatMotion(float weight01, bool restartStep = false)
        {
            retreatWeight = Mathf.Clamp01(weight01);
            if (!graph.IsValid()) return;
            if (restartStep)
                stepPlayable.SetTime(0d);
            float w = reducedMotion ? 0f : retreatWeight;
            mixer.SetInputWeight(0, 1f - w);
            mixer.SetInputWeight(1, w);
        }

        public void SetVisualState(float presence, float dissolve, Vector3 backlightPosWS,
            float warmRimStrength, float coolRimStrength, bool isReducedMotion)
        {
            reducedMotion = isReducedMotion;
            if (graph.IsValid())
                idlePlayable.SetSpeed(isReducedMotion ? 0.0 : 0.58);
            ApplyToMat(runtimeMat, presence, dissolve, backlightPosWS, warmRimStrength, coolRimStrength, isReducedMotion);
            ApplyToMat(runtimeHairMat, presence, dissolve, backlightPosWS, warmRimStrength * 0.72f, coolRimStrength * 0.85f, isReducedMotion);
        }

        private static void ApplyToMat(Material mat, float presence, float dissolve, Vector3 backlightPosWS,
            float warmRimStrength, float coolRimStrength, bool isReducedMotion)
        {
            if (mat == null) return;
            mat.SetFloat(IdPresence, Mathf.Clamp01(presence));
            mat.SetFloat(IdDissolve, Mathf.Clamp01(dissolve));
            mat.SetVector(IdBacklightPosWS, new Vector4(backlightPosWS.x, backlightPosWS.y, backlightPosWS.z, 0f));
            mat.SetFloat(IdWarmRimStrength, Mathf.Max(0f, warmRimStrength));
            mat.SetFloat(IdCoolRimStrength, Mathf.Max(0f, coolRimStrength));
            mat.SetFloat(IdReducedMotion, isReducedMotion ? 1f : 0f);
        }

        public void EvaluatePoseImmediate()
        {
            if (graph.IsValid())
                graph.Evaluate(0f);
            ApplyHeadTurnPose();
        }

        private void LateUpdate()
        {
            if (headBone == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (reducedMotion)
            {
                currentYawDeg = 0f;
                currentPitchDeg = 0f;
            }
            else
            {
                // Uncannily slow, smooth head-only turn (~1.05s settling) while shoulders remain frozen
                float k = 1f - Mathf.Exp(-dt * 2.65f);
                currentYawDeg = Mathf.Lerp(currentYawDeg, targetYawDeg, k);
                currentPitchDeg = Mathf.Lerp(currentPitchDeg, targetPitchDeg, k);
            }
            ApplyHeadTurnPose();
        }

        private void ApplyHeadTurnPose()
        {
            if (headBone == null) return;
            if (hasHeadOverride)
            {
                if (neckBone != null && Quaternion.Angle(neckBone.localRotation, neckAppliedRot) < 0.25f)
                    neckBone.localRotation = neckBaseRot;
                if (Quaternion.Angle(headBone.localRotation, headAppliedRot) < 0.25f)
                    headBone.localRotation = headBaseRot;
            }

            if (Mathf.Abs(currentYawDeg) < 0.05f && Mathf.Abs(currentPitchDeg) < 0.05f)
            {
                hasHeadOverride = false;
                return;
            }

            if (neckBone != null)
            {
                neckBaseRot = neckBone.localRotation;
                Quaternion worldTurn = Quaternion.AngleAxis(currentYawDeg * 0.36f, transform.up) *
                                       Quaternion.AngleAxis(currentPitchDeg * 0.36f, transform.right);
                neckBone.rotation = worldTurn * neckBone.rotation;
                neckAppliedRot = neckBone.localRotation;
            }

            headBaseRot = headBone.localRotation;
            Quaternion headWorldTurn = Quaternion.AngleAxis(currentYawDeg * 0.64f, transform.up) *
                                       Quaternion.AngleAxis(currentPitchDeg * 0.64f, transform.right);
            headBone.rotation = headWorldTurn * headBone.rotation;
            headAppliedRot = headBone.localRotation;
            hasHeadOverride = true;
        }

        private void ClearHeadOverride()
        {
            if (!hasHeadOverride) return;
            if (neckBone != null && Quaternion.Angle(neckBone.localRotation, neckAppliedRot) < 0.25f)
                neckBone.localRotation = neckBaseRot;
            if (headBone != null && Quaternion.Angle(headBone.localRotation, headAppliedRot) < 0.25f)
                headBone.localRotation = headBaseRot;
            hasHeadOverride = false;
        }
    }
}
