using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Core v3.6.2 / AAA v3.0 (DEC-V37-AN01-03) Diegetic Physical Ink-Bleed Echo Controller at LOC02 Reality R.
    ///
    /// Replaces legacy floating cyan Sci-Fi holograms with a 100% diegetic dark crimson/iron-gall wet ink
    /// bleed manifesting directly on the paper fibers of the open AN01 Duty Ledger right page
    /// strictly between CH01-T09 and CH01-T10 in Reality R.
    ///
    /// Hard canon &amp; UX guarantees:
    /// - Pure perceptual manifestation: ZERO solid colliders, ZERO physical evidence grants,
    ///   ZERO observation grants, ZERO floating Sci-Fi glass/halo holograms, ZERO out-of-canon spoilers.
    /// - Lit organically by Minh's real flashlight &amp; ambient moonlight with subtle wet-ink sheen.
    /// - Full Reduced Motion support: displays calm static ink bleed with zero capillary motion.
    /// - Zero per-frame material allocation (uses reusable MaterialPropertyBlock) and zero shadow cost.
    /// </summary>
    public sealed class B08EchoController : MonoBehaviour
    {
        public Renderer trayRenderer;
        public Renderer glassRenderer;
        public Renderer haloRenderer;
        public Light echoFillLight;

        public Material trayAffirmedMat;
        public Material trayUnverifiedMat;
        public Material trayRefutedMat;
        public Material glassAffirmedMat;
        public Material glassUnverifiedMat;
        public Material glassRefutedMat;
        public Material haloMat;

        private static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        private static readonly int InkBleedId = Shader.PropertyToID("_InkBleed");
        private static readonly int ReduceMotionId = Shader.PropertyToID("_ReduceMotion");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private MaterialPropertyBlock trayBlock;

        private FormStatus boundBranch = FormStatus.Pending;
        private float currentAlpha;
        private float currentBleed = 1f;
        private bool whisperPlayed;
        private bool reducedMotionMode;
        private bool externalDissolveActive;
        private Vector3 baseLocalPos;
        private bool hasBaseLocalPos;

        public bool IsManifesting => gameObject.activeSelf && currentAlpha > 0.02f;
        public FormStatus ActiveBranch => boundBranch;
        public float CurrentAlpha => currentAlpha;
        public float CurrentInkBleed => currentBleed;
        public bool HasAnyCollider => GetComponentsInChildren<Collider>(true).Length > 0;
        public bool ReducedMotionApplied => reducedMotionMode;
        public bool ExternalDissolveActive => externalDissolveActive;

        public static bool ShouldManifest(Investigation state) =>
            state != null &&
            state.chapter == "CH01" &&
            state.layer == Reality.R &&
            state.Happened("CH01-T09") &&
            !state.Happened("CH01-T10");

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            hasBaseLocalPos = true;
            trayBlock = new MaterialPropertyBlock();
            // Guarantee zero colliders even if asset reimport ever attaches one.
            foreach (var col in GetComponentsInChildren<Collider>(true))
                Destroy(col);
            DisableLegacyHologramElements();
        }

        private void DisableLegacyHologramElements()
        {
            // AAA v3.0 (DEC-V37-AN01-03): ZERO floating cyan glass icon, ZERO counter halo, ZERO neon fill light!
            if (glassRenderer != null) glassRenderer.enabled = false;
            if (haloRenderer != null) haloRenderer.enabled = false;
            if (echoFillLight != null)
            {
                echoFillLight.shadows = LightShadows.None;
                echoFillLight.intensity = 0f;
                echoFillLight.enabled = false;
            }
        }

        /// <summary>
        /// AnchorCinematicDirector Act 3 (CH01-T10) diegetic ink-bleed animation hook:
        /// progressively bleeds wet dark crimson/iron ink through the ledger paper fibers as phantom pen scratches!
        /// </summary>
        public void SetExternalInkBleed(FormStatus branch, float alpha, float bleed01, bool reducedMotion)
        {
            if (!hasBaseLocalPos)
            {
                baseLocalPos = transform.localPosition;
                hasBaseLocalPos = true;
            }
            externalDissolveActive = true;
            reducedMotionMode = reducedMotion;
            DisableLegacyHologramElements();
            if (!gameObject.activeSelf && alpha > 0.005f)
                gameObject.SetActive(true);
            FormStatus resolved = branch == FormStatus.Pending ? FormStatus.Unverified : branch;
            if (resolved != boundBranch) ApplyBranch(resolved);
            currentAlpha = Mathf.Clamp(alpha, 0f, 1.0f);
            currentBleed = Mathf.Clamp01(bleed01);
            transform.localPosition = baseLocalPos;
            ApplyPropertyBlocks(currentAlpha, currentBleed, reducedMotion);
            if (currentAlpha <= 0.004f && gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        /// <summary>Back-compat wrapper delegating to diegetic paper ink-bleed (zero floating lift/sink).</summary>
        public void SetExternalDissolve(FormStatus branch, float alpha, float sinkMeters, bool reducedMotion)
        {
            float bleed = Mathf.Clamp01(1f - sinkMeters * 4.5f);
            SetExternalInkBleed(branch, alpha, bleed, reducedMotion);
        }

        public void ClearExternalDissolve()
        {
            externalDissolveActive = false;
            if (hasBaseLocalPos)
                transform.localPosition = baseLocalPos;
        }

        public void Sync(Investigation state, Transform viewerEye, EnvironmentalAudio audioBus, bool reducedMotion, bool instantForQa = false)
        {
            if (externalDissolveActive) return;
            reducedMotionMode = reducedMotion;
            DisableLegacyHologramElements();
            bool shouldShow = ShouldManifest(state);
            if (!shouldShow)
            {
                currentAlpha = 0f;
                currentBleed = 0f;
                whisperPlayed = false;
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            FormStatus branch = state.f101.current == FormStatus.Pending ? FormStatus.Unverified : state.f101.current;
            if (branch != boundBranch)
                ApplyBranch(branch);

            Vector3 anchor = transform.position + new Vector3(-0.32f, 0.06f, -0.16f);
            float dist = viewerEye != null ? Vector3.Distance(viewerEye.position, anchor) : 2.2f;
            float proximity = 1f - Mathf.InverseLerp(2.4f, 8.5f, dist);

            // Organic dark wet iron-gall ink resting physically on the 2012 ledger paper surface (legible at counter distance!)
            float targetAlpha = Mathf.Clamp(Mathf.Lerp(0.68f, 1.00f, proximity), 0.62f, 1.00f);
            if (instantForQa)
            {
                currentAlpha = 1.00f;
                currentBleed = 1.0f;
            }
            else
            {
                currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, Time.unscaledDeltaTime * (reducedMotion ? 3.5f : 1.4f));
                currentBleed = Mathf.MoveTowards(currentBleed, 1.0f, Time.unscaledDeltaTime * (reducedMotion ? 4.0f : 0.85f));
            }

            ApplyPropertyBlocks(currentAlpha, currentBleed, reducedMotion);

            if (!whisperPlayed && audioBus != null && dist <= 5.2f)
            {
                whisperPlayed = true;
                audioBus.From("b08EchoWhisper", anchor, 0.82f);
            }
        }

        private void ApplyBranch(FormStatus branch)
        {
            boundBranch = branch;
            if (trayRenderer != null)
            {
                Material m = branch switch
                {
                    FormStatus.Affirmed => trayAffirmedMat,
                    FormStatus.Refuted => trayRefutedMat,
                    _ => trayUnverifiedMat
                };
                if (m != null) trayRenderer.sharedMaterial = m;
                trayRenderer.enabled = true;
            }
            DisableLegacyHologramElements();
        }

        private void ApplyPropertyBlocks(float alpha, float bleed, bool reducedMotion)
        {
            trayBlock ??= new MaterialPropertyBlock();
            float rm = reducedMotion ? 1f : 0f;

            if (trayRenderer != null)
            {
                trayRenderer.enabled = alpha > 0.004f;
                trayRenderer.GetPropertyBlock(trayBlock);
                trayBlock.SetFloat(AlphaId, alpha);
                trayBlock.SetFloat(InkBleedId, bleed);
                trayBlock.SetFloat(ReduceMotionId, rm);
                // Branch-distinct deep wet iron-gall pigment contrast so the ink bleed reads hauntingly under the desk lamp
                Color pigment = boundBranch switch
                {
                    FormStatus.Affirmed => new Color(0.24f, 0.30f, 0.38f, 1f),
                    FormStatus.Refuted => new Color(0.54f, 0.12f, 0.10f, 1f),
                    _ => new Color(0.42f, 0.28f, 0.14f, 1f)
                };
                Color wetSheen = boundBranch switch
                {
                    FormStatus.Affirmed => new Color(0.32f, 0.42f, 0.56f, 1f),
                    FormStatus.Refuted => new Color(0.72f, 0.16f, 0.13f, 1f),
                    _ => new Color(0.58f, 0.42f, 0.22f, 1f)
                };
                trayBlock.SetColor(BaseColorId, pigment);
                trayBlock.SetColor(RimColorId, wetSheen);
                trayRenderer.SetPropertyBlock(trayBlock);
            }
        }
    }
}
