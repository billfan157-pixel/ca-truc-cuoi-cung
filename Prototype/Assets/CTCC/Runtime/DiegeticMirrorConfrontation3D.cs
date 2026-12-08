using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// DEC-V46-P3-CH06-CH08-FINALE-01: Hero 3D Diegetic Centerpiece for CH07 PZ10 Mirror Confrontation.
    /// Stages a physically framed Tarnished Mirror (CTCC/TarnishedMirror) with 5 metallic firewall bolts
    /// in the left 62% of the viewport alongside HospitalUI.ShowInspectSidebar (zero timer, zero Hunter lethality).
    /// Each solved round (R1..R5) retracts a physical bolt, triggers a fracture flash, advances _CrackLevel (0..5),
    /// and upon Round 5 shatters the Layer-B firewall reflection and reveals the Symbolic Key on the mirror ledge.
    /// </summary>
    public sealed class DiegeticMirrorConfrontation3D : MonoBehaviour
    {
        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Transform stageRoot;
        private Light keyLight;
        private Light fractureFlashLight;
        private Renderer mirrorGlassRenderer;
        private Material mirrorMat;
        private Material boltLockedMat;
        private Material boltBrokenMat;
        private Transform symbolicKeyPivot;

        private readonly Transform[] bolts = new Transform[5];
        private readonly Renderer[] boltRenderers = new Renderer[5];
        private readonly Vector3[] boltBasePos = new Vector3[5];
        private readonly List<UnityEngine.Object> ownedAssets = new();

        private bool active;
        private bool reducedMotion;
        private bool sharpnessAcquired;
        private int solvedMask;
        private int solvedCount;
        private float flashTimer;
        private float shakeTimer;

        public bool IsOpen => active;
        public int SolvedMask => solvedMask;
        public int SolvedCount => solvedCount;
        public float CurrentCrackLevel => mirrorMat != null ? mirrorMat.GetFloat("_CrackLevel") : solvedCount;
        public bool InputBlocked { get; set; }

        public void Initialize(Camera camera, EnvironmentalAudio audio)
        {
            eye = camera;
            audioBus = audio;
            BuildRig();
            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (fractureFlashLight != null) fractureFlashLight.enabled = false;
        }

        public void SetReducedMotion(bool reduced)
        {
            reducedMotion = reduced;
            if (mirrorMat != null) mirrorMat.SetFloat("_ReducedMotion", reduced ? 1f : 0f);
        }

        public void Open(int pz10Mask, bool pt04Presented, Volume activeGrade)
        {
            if (stageRoot == null) return;
            if (!active)
            {
                active = true;
                stageRoot.gameObject.SetActive(true);
                if (keyLight != null) keyLight.enabled = true;
                InspectionSharpnessGuard.Acquire(activeGrade, allowBackgroundSoften: !reducedMotion);
                sharpnessAcquired = true;
            }
            SyncState(pz10Mask, pt04Presented, triggerCrackPulse: false);
        }

        public void SyncState(int pz10Mask, bool pt04Presented, bool triggerCrackPulse)
        {
            solvedMask = pz10Mask;
            int count = 0;
            for (int i = 0; i < 5; i++)
            {
                bool solved = (pz10Mask & (1 << i)) != 0;
                if (solved) count++;
                if (boltRenderers[i] != null)
                    boltRenderers[i].sharedMaterial = solved ? boltBrokenMat : boltLockedMat;
            }
            solvedCount = count;

            if (mirrorMat != null)
            {
                mirrorMat.SetFloat("_CrackLevel", count);
                mirrorMat.SetFloat("_ReducedMotion", reducedMotion ? 1f : 0f);
                bool reflectionActive = pt04Presented && count < 5;
                mirrorMat.SetFloat("_ReflectionEcho", reflectionActive ? 0.85f : (count >= 5 ? 0f : 0.35f));
                mirrorMat.SetFloat("_Distortion", reflectionActive ? (0.34f + count * 0.08f) : 0.08f);
            }

            if (symbolicKeyPivot != null)
                symbolicKeyPivot.gameObject.SetActive(count >= 5);

            if (triggerCrackPulse)
            {
                flashTimer = reducedMotion ? 0.25f : 0.65f;
                shakeTimer = reducedMotion ? 0f : 0.38f;
                if (fractureFlashLight != null)
                {
                    fractureFlashLight.enabled = true;
                    fractureFlashLight.intensity = count >= 5 ? 4.2f : 2.6f;
                    fractureFlashLight.color = count >= 5
                        ? new Color(0.84f, 0.94f, 1.0f)
                        : new Color(1.0f, 0.68f, 0.32f);
                }
                if (eye != null)
                    audioBus?.From(count >= 5 ? "doorLatch" : "doorRattle", eye.transform.position + eye.transform.forward * 0.6f, count >= 5 ? 0.95f : 0.80f);
            }
        }

        public void Close()
        {
            if (!active) return;
            active = false;
            flashTimer = 0f;
            shakeTimer = 0f;
            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (keyLight != null) keyLight.enabled = false;
            if (fractureFlashLight != null) fractureFlashLight.enabled = false;
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
        }

        private void LateUpdate()
        {
            if (!active || eye == null || stageRoot == null) return;
            float dt = Time.unscaledDeltaTime;

            Vector3 shake = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - dt);
                if (!reducedMotion)
                {
                    float amp = shakeTimer * 0.022f;
                    shake = new Vector3(Mathf.Sin(Time.unscaledTime * 68f) * amp, Mathf.Cos(Time.unscaledTime * 54f) * amp, 0f);
                }
            }

            // Stage in left 62% of viewport so HospitalUI.ShowInspectSidebar sits cleanly on right 38%
            Transform camT = eye.transform;
            stageRoot.position = camT.TransformPoint(new Vector3(-0.145f, -0.01f, 0.56f) + shake);
            stageRoot.rotation = camT.rotation;

            // Animate firewall bolts sliding outward cleanly when broken
            for (int i = 0; i < 5; i++)
            {
                if (bolts[i] == null) continue;
                bool broken = (solvedMask & (1 << i)) != 0;
                float dir = i < 3 ? -1f : 1f;
                Vector3 target = boltBasePos[i] + new Vector3(broken ? dir * 0.048f : 0f, 0f, broken ? -0.018f : 0f);
                bolts[i].localPosition = reducedMotion
                    ? target
                    : Vector3.Lerp(bolts[i].localPosition, target, Mathf.Clamp01(dt * 12f));
            }

            if (symbolicKeyPivot != null && symbolicKeyPivot.gameObject.activeSelf && !reducedMotion)
                symbolicKeyPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 1.4f) * 16f, 0f);

            if (flashTimer > 0f && fractureFlashLight != null)
            {
                flashTimer = Mathf.Max(0f, flashTimer - dt);
                fractureFlashLight.intensity = Mathf.Lerp(0f, solvedCount >= 5 ? 4.2f : 2.6f, flashTimer / 0.65f);
                if (flashTimer <= 0.001f) fractureFlashLight.enabled = false;
            }
        }

        private void BuildRig()
        {
            stageRoot = new GameObject("DiegeticMirrorConfrontation3D_Stage").transform;
            stageRoot.SetParent(transform, false);

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader mirrorShader = Shader.Find("CTCC/TarnishedMirror") ?? lit;

            var frameMat = Track(new Material(lit) { color = new Color(0.16f, 0.14f, 0.12f) });
            frameMat.SetFloat("_Smoothness", 0.25f);
            var brassMat = Track(new Material(lit) { color = new Color(0.68f, 0.54f, 0.26f) });
            brassMat.SetFloat("_Metallic", 0.72f);
            brassMat.SetFloat("_Smoothness", 0.55f);

            boltLockedMat = Track(new Material(lit) { color = new Color(0.92f, 0.56f, 0.20f) });
            boltLockedMat.EnableKeyword("_EMISSION");
            boltLockedMat.SetColor("_EmissionColor", new Color(0.95f, 0.50f, 0.16f) * 1.5f);

            boltBrokenMat = Track(new Material(lit) { color = new Color(0.18f, 0.20f, 0.22f) });
            boltBrokenMat.SetFloat("_Smoothness", 0.18f);

            mirrorMat = Track(new Material(mirrorShader));
            if (mirrorMat.HasProperty("_CrackLevel")) mirrorMat.SetFloat("_CrackLevel", 0f);
            if (mirrorMat.HasProperty("_ReflectionEcho")) mirrorMat.SetFloat("_ReflectionEcho", 0.75f);

            // Frame surround (portrait mirror facing camera along -Z)
            MakeBox("FrameBack", stageRoot, new Vector3(0f, 0f, 0.016f), new Vector3(0.32f, 0.40f, 0.018f), frameMat);
            MakeBox("FrameTop", stageRoot, new Vector3(0f, 0.195f, 0f), new Vector3(0.335f, 0.018f, 0.026f), frameMat);
            MakeBox("FrameBottom", stageRoot, new Vector3(0f, -0.195f, 0.008f), new Vector3(0.34f, 0.020f, 0.045f), frameMat);
            MakeBox("FrameLeft", stageRoot, new Vector3(-0.158f, 0f, 0f), new Vector3(0.018f, 0.39f, 0.026f), frameMat);
            MakeBox("FrameRight", stageRoot, new Vector3(0.158f, 0f, 0f), new Vector3(0.018f, 0.39f, 0.026f), frameMat);

            // Tarnished mirror glass plane facing camera (-Z)
            var glass = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glass.name = "MirrorGlass";
            glass.transform.SetParent(stageRoot, false);
            glass.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            glass.transform.localRotation = Quaternion.identity;
            glass.transform.localScale = new Vector3(0.295f, 0.365f, 1f);
            Destroy(glass.GetComponent<Collider>());
            mirrorGlassRenderer = glass.GetComponent<Renderer>();
            mirrorGlassRenderer.sharedMaterial = mirrorMat;
            mirrorGlassRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // 5 physical firewall bolts flanking mirror frame (R1..R3 left, R4..R5 right)
            Vector3[] positions =
            {
                new(-0.184f, 0.115f, -0.006f),
                new(-0.184f, 0.000f, -0.006f),
                new(-0.184f, -0.115f, -0.006f),
                new(0.184f, 0.068f, -0.006f),
                new(0.184f, -0.068f, -0.006f)
            };
            for (int i = 0; i < 5; i++)
            {
                var boltObj = MakeBox($"Bolt_{i + 1}", stageRoot, positions[i], new Vector3(0.036f, 0.016f, 0.018f), boltLockedMat);
                bolts[i] = boltObj.transform;
                boltRenderers[i] = boltObj.GetComponent<Renderer>();
                boltBasePos[i] = positions[i];
            }

            // Symbolic Key on bottom ledge (appears once 5/5 bolts break)
            symbolicKeyPivot = new GameObject("SymbolicKeyPivot").transform;
            symbolicKeyPivot.SetParent(stageRoot, false);
            symbolicKeyPivot.localPosition = new Vector3(0f, -0.175f, -0.022f);
            MakeBox("KeyBow", symbolicKeyPivot, new Vector3(-0.022f, 0f, 0f), new Vector3(0.028f, 0.008f, 0.028f), brassMat);
            MakeBox("KeyShaft", symbolicKeyPivot, new Vector3(0.016f, 0f, 0f), new Vector3(0.052f, 0.006f, 0.009f), brassMat);
            MakeBox("KeyBit", symbolicKeyPivot, new Vector3(0.036f, 0f, -0.008f), new Vector3(0.012f, 0.006f, 0.014f), brassMat);
            symbolicKeyPivot.gameObject.SetActive(false);

            var keyLightObj = new GameObject("MirrorKeyLight");
            keyLightObj.transform.SetParent(stageRoot, false);
            keyLightObj.transform.localPosition = new Vector3(0.06f, 0.14f, -0.34f);
            keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Point;
            keyLight.range = 1.6f;
            keyLight.intensity = 1.15f;
            keyLight.color = new Color(0.76f, 0.88f, 0.94f);
            keyLight.shadows = LightShadows.None;

            var flashObj = new GameObject("MirrorFractureFlash");
            flashObj.transform.SetParent(stageRoot, false);
            flashObj.transform.localPosition = new Vector3(0f, 0.02f, -0.26f);
            fractureFlashLight = flashObj.AddComponent<Light>();
            fractureFlashLight.type = LightType.Point;
            fractureFlashLight.range = 1.8f;
            fractureFlashLight.intensity = 0f;
            fractureFlashLight.shadows = LightShadows.None;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private T Track<T>(T asset) where T : UnityEngine.Object
        {
            if (asset != null) ownedAssets.Add(asset);
            return asset;
        }

        private void OnDestroy()
        {
            Close();
            for (int i = 0; i < ownedAssets.Count; i++)
                if (ownedAssets[i] != null) Destroy(ownedAssets[i]);
            ownedAssets.Clear();
        }
    }
}
