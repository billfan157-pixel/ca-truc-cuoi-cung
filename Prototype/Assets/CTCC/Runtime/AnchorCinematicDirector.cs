using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public enum AnchorTransitionKind
    {
        An01EnterB_T03 = 0,
        An01CollapseR_T08 = 1,
        An01HandoffCh02_T10 = 2,
        GenericSwap = 10
    }

    public readonly struct AnchorTransitionProfile
    {
        public readonly string AnchorId;
        public readonly AnchorTransitionKind Kind;
        public readonly float StandardDuration;
        public readonly float NoCameraAssistDuration;
        public readonly float ReducedFadeSeconds;
        public readonly Color VeilColor;
        public readonly bool UseTurningPage;
        public readonly bool UseGlassDissolve;
        public readonly bool UseTubeCascade;
        public readonly bool UseEchoDissolve;

        public AnchorTransitionProfile(
            string anchorId,
            AnchorTransitionKind kind,
            float standardDuration,
            float noCameraAssistDuration,
            float reducedFadeSeconds,
            Color veilColor,
            bool useTurningPage,
            bool useGlassDissolve,
            bool useTubeCascade,
            bool useEchoDissolve)
        {
            AnchorId = anchorId;
            Kind = kind;
            StandardDuration = standardDuration;
            NoCameraAssistDuration = noCameraAssistDuration;
            ReducedFadeSeconds = reducedFadeSeconds;
            VeilColor = veilColor;
            UseTurningPage = useTurningPage;
            UseGlassDissolve = useGlassDissolve;
            UseTubeCascade = useTubeCascade;
            UseEchoDissolve = useEchoDissolve;
        }

        public static AnchorTransitionProfile For(AnchorTransitionKind kind) => kind switch
        {
            AnchorTransitionKind.An01EnterB_T03 => new AnchorTransitionProfile(
                "AN01", kind, 26.8f, 6.2f, 0.28f,
                new Color(0.022f, 0.040f, 0.038f, 1f),
                useTurningPage: true, useGlassDissolve: true, useTubeCascade: true, useEchoDissolve: false),

            AnchorTransitionKind.An01CollapseR_T08 => new AnchorTransitionProfile(
                "AN01", kind, 15.2f, 5.2f, 0.28f,
                new Color(0.018f, 0.028f, 0.042f, 1f),
                useTurningPage: true, useGlassDissolve: true, useTubeCascade: true, useEchoDissolve: false),

            AnchorTransitionKind.An01HandoffCh02_T10 => new AnchorTransitionProfile(
                "AN01", kind, 8.6f, 3.8f, 0.22f,
                new Color(0.022f, 0.032f, 0.036f, 1f),
                useTurningPage: false, useGlassDissolve: false, useTubeCascade: false, useEchoDissolve: true),

            _ => new AnchorTransitionProfile(
                "ANCHOR", AnchorTransitionKind.GenericSwap, 0.84f, 0.42f, 0.21f,
                new Color(0.024f, 0.035f, 0.038f, 1f),
                useTurningPage: false, useGlassDissolve: false, useTubeCascade: false, useEchoDissolve: false)
        };
    }

    /// <summary>
    /// AAA Cutscene Director v3.0 (DEC-V37-AN01-03) powered by Unity Cinemachine 3.1:
    /// - Eliminates hard-cut slideshow feel with continuous one-take camera paths, EaseInOut 0.80s
    ///   CinemachineBrain blends, procedural Handheld_normal_mild Perlin noise (Amp 0.35 / Freq 0.45),
    ///   and CinemachineImpulseSource/Listener micro-impacts.
    /// - Act 1 (CH01-T03, 3 Seamless Shots): Physical DeskPen roll + 5-bone SkinnedMesh S-curve turning page ->
    ///   continuous pan to rattling phone -> continuous tilt-up to wall clock 03:17 snap -> corridor flash &amp;
    ///   whip-pan Bokeh rack-focus onto 3D hand + silhouette pressing &amp; sliding behind refractive frosted glass ->
    ///   3/4 medium angle behind misty glass with 3200K chiaroscuro lighting &amp; eye catchlight on Lan ->
    ///   pen drop &amp; smooth tilt to BOARD -> Empty Chair Twist -> seamless Cinemachine FPS handoff.
    /// - Act 2 (CH01-T08, 4 Seamless Shots): Seamless POV -> branch anomaly -> North Corridor 4-fixture cascading
    ///   HDR electrical arc explosions, floor-bouncing sparks &amp; smoke -> 0.15s HDR blue-white arc flash masking
    ///   atomic B->R commit (ZERO 1-second black screen!) + Tungsten lamp decay -> 2.5s moody dark-matched LOC01
    ///   outer iron gate violent slam &amp; latch (DEC-V37-AN01-03) -> FPS handoff.
    /// - Act 3 (CH01-T10, 2 Seamless Shots): Keeps Minh's real volumetric flashlight ON -> POV tilt-down onto
    ///   open DutyLedger with 100% diegetic wet crimson ink-bleed (0% Sci-Fi hologram!) synced with phantom nib
    ///   scratch -> zero-fade CP04/CH02 commit -> continuous tilt-up &amp; pan right into dark North Corridor with
    ///   3 red Emergency pulses -> direct corridor-facing FPS handoff.
    /// - Zero narrator subtitles (VO captions always on; brief SFX closed captions off by default via sfxCaptions).
    /// - Preserves 4 modes (Standard, DisableCameraAssist, ReducedMotion, QA Fast-Path), auto-hiding Safe Skip,
    ///   atomic rollback (0 leaked overrides), and zero idle CinemachineBrain cost.
    /// </summary>
    public sealed class AnchorCinematicDirector : MonoBehaviour
    {
        private static readonly int IdGlassOverrideWeight = Shader.PropertyToID("_CtccGlassOverrideWeight");
        private static readonly int IdGlassSoilTarget = Shader.PropertyToID("_CtccGlassSoilTarget");
        private static readonly int IdGlassDustTarget = Shader.PropertyToID("_CtccGlassDustTarget");
        private static readonly int IdGlassFrost = Shader.PropertyToID("_CtccGlassFrost");
        private static readonly int IdGlassHandprint = Shader.PropertyToID("_CtccGlassHandprint");
        private static readonly int IdGlassHandSlide = Shader.PropertyToID("_CtccGlassHandSlide");
        private static readonly int IdGlassMist = Shader.PropertyToID("_CtccGlassMist");
        private static readonly int IdGlassRefractionOn = Shader.PropertyToID("_CtccGlassRefractionOn");
        private static readonly int IdGlassHandprintTex = Shader.PropertyToID("_CtccGlassHandprintTex");
        private static readonly int IdAnchorVignette = Shader.PropertyToID("_CtccAnchorVignette");
        private static readonly int IdAnchorPulse = Shader.PropertyToID("_CtccAnchorPulse");
        private static readonly int IdAnchorTint = Shader.PropertyToID("_CtccAnchorTint");
        private static readonly int IdB02Mist = Shader.PropertyToID("_CtccB02SilhouetteMist");
        private static readonly int IdB02GlassPos = Shader.PropertyToID("_CtccB02SilhouetteGlassPos");

        // Key LOC02, LOC01 & North Corridor world anchors
        private static readonly Vector3 An01LedgerPos = new(1.61f, 1.16f, -3.40f);
        private static readonly Vector3 PhoneFallbackPos = new(1.59f, 1.21f, -2.96f);
        private static readonly Vector3 WallClockCenter = new(-0.99f, 2.74f, -3.26f);
        private static readonly Vector3 ReceptionTubePos = new(1.28f, 3.50f, -3.21f);
        private static readonly Vector3 NorthCorridorPos = new(4.02f, 2.20f, 12.50f);
        private static readonly Vector3 LanDeskAudioPos = new(0.83f, 1.15f, -3.24f);
        private static readonly Vector3 BoardFallbackPos = new(2.12f, 1.133f, -2.90f);
        private static readonly Vector3 OuterGatePos = new(4.00f, 1.25f, -20.00f);

        // Authored AAA v3.0 Camera Coordinates (verified collision-free, pillar-clear & crossbar-clear!)
        private static readonly Vector3 ShotLedgerEye = new(2.14f, 1.335f, -3.42f);
        private static readonly Vector3 ShotLedgerLook = new(1.65f, 1.152f, -3.38f);
        private static readonly Vector3 ShotPhoneEye = new(2.14f, 1.335f, -3.08f);
        private static readonly Vector3 ShotClockEye = new(1.86f, 2.22f, -3.26f);

        private static readonly Vector3 ShotCorridorStart = new(4.02f, 1.56f, -1.10f);
        private static readonly Vector3 ShotCorridorEnd = new(4.02f, 1.54f, -1.78f);
        private static readonly Vector3 ShotCorridorLook = new(4.02f, 1.52f, 13.50f);
        private static readonly Vector3 ShotT08CorridorLook = new(4.02f, 2.04f, 13.50f);

        // Act 1 Shot 2: Close refractive frosted glass framing 3D pressing hand & looming silhouette (img_2.png)
        private static readonly Vector3 ShotGlassStart = new(2.68f, 1.74f, -3.20f);
        private static readonly Vector3 ShotGlassEnd = new(2.52f, 1.66f, -3.24f);
        private static readonly Vector3 ShotGlassLook = new(1.98f, 1.70f, -3.24f);

        // Act 1 Shot 3: Rule-of-Thirds 3/4 Medium Angle through misty glass:
        //   Green desk lamp (1.56,1.38,-3.94) framed in LEFT third (17cm clear of Z=-3.66 mullion),
        //   Lan (0.52,1.44,-3.23) framed in RIGHT third (16cm clear of Z=-2.82 mullion) cleanly over window sill!
        private static readonly Vector3 ShotLan34Eye = new(2.64f, 1.64f, -2.88f);
        private static readonly Vector3 ShotLan34PushEye = new(2.56f, 1.63f, -2.92f);
        private static readonly Vector3 ShotLan34Look = new(0.72f, 1.44f, -3.76f);
        private static readonly Vector3 ShotBoardTiltEye = new(2.54f, 1.48f, -2.96f);
        private static readonly Vector3 ShotEmptyChairEye = new(2.58f, 1.58f, -3.14f);
        private static readonly Vector3 ShotEmptyChairLook = new(0.56f, 1.46f, -3.24f);

        // Act 2 Shot 2 & Shot 4
        private static readonly Vector3 ShotT08FanEye = new(3.26f, 1.60f, -3.32f);
        private static readonly Vector3 ShotT08FanLook = new(4.30f, 3.55f, -3.94f);
        private static readonly Vector3 ShotT08DoorSilEye = new(2.64f, 1.58f, -3.26f);
        private static readonly Vector3 ShotT08DoorSilLook = new(-1.24f, 1.44f, -3.24f);
        private static readonly Vector3 ShotT08GateSlamEye = new(3.96f, 1.48f, -14.20f);
        private static readonly Vector3 ShotT08GateSlamLook = new(4.00f, 1.24f, -20.00f);

        // Act 3 Shot 1 & Shot 2 (Direct corridor-facing continuous pan)
        private static readonly Vector3 ShotT10LedgerEye = new(2.12f, 1.36f, -3.40f);
        private static readonly Vector3 ShotT10CorridorLook = new(4.02f, 1.48f, 16.00f);

        private HospitalScene scene;
        private FirstPerson player;
        private HospitalUI ui;
        private LanDirector lanDirector;
        private VoiceDirector voice;
        private Func<string, (string speaker, string text)> lineLookup;
        private Texture2D glassHandprintTex;

        // Unity Cinemachine 3.1 rig (created on demand, CinemachineBrain disabled at rest for 0 idle cost!)
        private CinemachineBrain cmBrain;
        private GameObject cmRigRoot;
        private CinemachineCamera vcamPlayerAnchor;
        private CinemachineCamera vcamA;
        private CinemachineCamera vcamB;
        private CinemachineBasicMultiChannelPerlin perlinA;
        private CinemachineBasicMultiChannelPerlin perlinB;
        private CinemachineImpulseSource impulseSource;
        private NoiseSettings handheldNoiseProfile;
        private CorridorArcVfx corridorArcVfx;

        private bool cinematicActive;
        private bool skipRequested;
        private float cinematicStartedAt;
        private bool cameraOwned;
        private bool torchOwned;
        private bool savedTorchSuppressed;
        private bool savedTorchOn;
        private bool overrideHandoffLook;
        private Vector3 handoffLookTarget;
        private float handoffFov = 66f;
        private bool hasSavedCameraPose;
        private FirstPerson.CameraPoseSnapshot savedCameraPose;
        private bool shaderOverridesActive;
        private bool dofOwned;
        private bool turningPageOwned;

        // Cached 5-bone turning page rest poses & verified upward lift axis
        private bool pageBonesRestCached;
        private Quaternion[] savedPageBoneRots;
        private Vector3[] pageBoneLocalLiftAxes;

        // DeskPen physical roll save/restore
        private bool deskPenSaved;
        private Vector3 savedDeskPenPos;
        private Quaternion savedDeskPenRot;

        // 3D GlassHand save/restore
        private bool glassHandSaved;
        private Vector3 savedGlassHandPos;
        private Quaternion savedGlassHandRot;
        private bool savedGlassHandActive;

        // OuterGate Act 2 slam animation state
        private bool outerGateAnimOwned;

        // Cached LOC02 lights (restored atomically on end/rollback)
        private bool lightsCached;
        private Light deskLampR;
        private Light deskLampB;
        private Light entrySpillR;
        private Light receptionBounceB;
        private Light receptionFrontFillB;
        private Light glassSilBacklight;
        private float baseDeskLampR, baseDeskLampB, baseEntrySpillR, baseReceptionBounceB, baseReceptionFrontFillB, baseGlassSilBacklight;

        // Temporary cutscene lighting & corridor blackout cache
        private readonly Light[] corridorWaveLights = new Light[3];
        private Light backstageShadowLight;
        private Light cinemaKeyLight;
        private readonly List<(Light light, float baseIntensity, int band)> cachedCorridorLights = new();

        private bool handsetSaved;
        private Vector3 savedHandsetPos;
        private Quaternion savedHandsetRot;

        private bool clockHandsSaved;
        private Vector3 savedClockRPos;
        private Quaternion savedClockRRot;
        private bool savedClockRActive;
        private bool savedClockBActive;

        private bool anSilhouetteSaved;
        private Vector3 savedAnPos;
        private Quaternion savedAnRot;
        private bool savedAnActive;
        private float savedAnAlpha;

        private bool gkSilhouetteSaved;
        private Vector3 savedGkPos;
        private Quaternion savedGkRot;
        private bool savedGkActive;
        private Collider[] disabledGkColliders;

        private float[] savedEmergencyRedIntensities;
        private bool ambientSaved;
        private float savedAmbientIntensity;
        private bool reportExposureSaved;
        private float savedReportExposure;
        private bool realExposureSaved;
        private float savedRealExposure;

        public bool IsCinematicActive => cinematicActive;
        public bool IsCinemachineBrainActive => cmBrain != null && cmBrain.enabled;
        public AnchorTransitionKind ActiveKind { get; private set; } = AnchorTransitionKind.GenericSwap;
        public bool LastWasSkipped { get; private set; }
        public bool LastWasRolledBack { get; private set; }
        public bool LastUsedCameraTakeover { get; private set; }
        public bool LastUsedCinemachine { get; private set; }
        public bool LastUsedReducedMotion { get; private set; }
        public bool LastUsedNoCameraAssist { get; private set; }
        public bool LastUsedNarratorCaptions { get; private set; }
        public string LastCompletedKind { get; private set; } = "";

        public bool HasAnyActiveOverrides =>
            cinematicActive || cameraOwned || torchOwned || shaderOverridesActive || dofOwned || turningPageOwned ||
            deskPenSaved || glassHandSaved || outerGateAnimOwned ||
            handsetSaved || clockHandsSaved || anSilhouetteSaved || gkSilhouetteSaved ||
            ambientSaved || reportExposureSaved || realExposureSaved ||
            cinemaKeyLight != null || cachedCorridorLights.Count > 0 ||
            (cmBrain != null && cmBrain.enabled) ||
            (corridorArcVfx != null && corridorArcVfx.HasActiveEffects) ||
            (scene?.motion != null && scene.motion.HasAnchorOverrides) ||
            (scene?.atmosphere != null && scene.atmosphere.HasExteriorRainOverride) ||
            (scene?.B08Echo != null && scene.B08Echo.ExternalDissolveActive) ||
            (lanDirector != null && (lanDirector.SuppressAmbientPenLoop || lanDirector.ExternalCutsceneOverride));

        public void Initialize(
            HospitalScene world,
            FirstPerson fps,
            HospitalUI interfaceUi,
            LanDirector lan,
            VoiceDirector voiceDirector = null,
            Func<string, (string speaker, string text)> lookup = null)
        {
            scene = world;
            player = fps;
            ui = interfaceUi;
            lanDirector = lan;
            voice = voiceDirector;
            lineLookup = lookup;
            glassHandprintTex = Resources.Load<Texture2D>("CTCC/AN01_GlassHandprintMask");
            if (glassHandprintTex != null)
                Shader.SetGlobalTexture(IdGlassHandprintTex, glassHandprintTex);
            ResetGlobalShaders();
        }

        public void InvalidateZoneLightCache()
        {
            lightsCached = false;
            deskLampR = deskLampB = entrySpillR = receptionBounceB = receptionFrontFillB = glassSilBacklight = null;
            pageBonesRestCached = false;
        }

        public void RequestSkip()
        {
            if (cinematicActive)
            {
                skipRequested = true;
                voice?.StopCurrent();
            }
        }

        private void Update()
        {
            if (!cinematicActive) return;
            var kb = Keyboard.current;
            if (kb == null) return;
            float elapsed = Time.unscaledTime - cinematicStartedAt;
            if (elapsed > 0.35f && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                RequestSkip();
            }
            else if (elapsed > 0.25f && kb.anyKey.wasPressedThisFrame)
            {
                // Auto-hide skip prompt stays at alpha=0 until the user presses a key!
                ui?.RevealCinematicSkipHint(2.6f);
            }
        }

        private void OnDisable() => ForceReleaseAllOverrides();
        private void OnDestroy()
        {
            ForceReleaseAllOverrides();
            if (handheldNoiseProfile != null)
            {
                Destroy(handheldNoiseProfile);
                handheldNoiseProfile = null;
            }
        }

        public IEnumerator PlayAn01Transition(
            AnchorTransitionKind kind,
            Investigation preState,
            VisitSettings options,
            bool qaFastPath,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> onFinished,
            Action<string> onBeatMarker = null)
        {
            var profile = AnchorTransitionProfile.For(kind);
            ActiveKind = kind;
            cinematicActive = true;
            skipRequested = false;
            cinematicStartedAt = Time.unscaledTime;
            LastWasSkipped = false;
            LastWasRolledBack = false;
            LastUsedReducedMotion = options.reduceMotion;
            LastUsedNoCameraAssist = !options.reduceMotion && options.disableCameraAssist;
            LastUsedCameraTakeover = false;
            LastUsedCinemachine = false;
            LastUsedNarratorCaptions = false;
            overrideHandoffLook = false;

            if (glassHandprintTex == null)
            {
                glassHandprintTex = Resources.Load<Texture2D>("CTCC/AN01_GlassHandprintMask");
                if (glassHandprintTex != null) Shader.SetGlobalTexture(IdGlassHandprintTex, glassHandprintTex);
            }

            EnsureLoc02LightsCached();
            CaptureLightBaselines();

            CommitResult outcome = CommitResult.SaveUnavailable;
            FormStatus f101Branch = preState != null ? preState.f101.current : FormStatus.Pending;

            try
            {
                if (kind == AnchorTransitionKind.An01EnterB_T03)
                    lanDirector?.ForceHideB02SilhouetteForCutscene();
                if (qaFastPath)
                {
                    yield return RunFastPath(profile, applyAsync, r => outcome = r);
                }
                else if (options.reduceMotion)
                {
                    yield return RunReducedMotion(profile, options, applyAsync, r => outcome = r, onBeatMarker);
                }
                else
                {
                    bool takeCamera = !options.disableCameraAssist && player != null && player.Eye != null;
                    LastUsedCameraTakeover = takeCamera;
                    if (takeCamera)
                    {
                        savedCameraPose = player.CaptureCameraPose();
                        hasSavedCameraPose = true;
                        player.ExternalCameraControl = true;
                        cameraOwned = true;

                        savedTorchSuppressed = player.TorchSuppressed;
                        savedTorchOn = player.IsTorchOn;
                        torchOwned = true;
                        if (kind == AnchorTransitionKind.An01HandoffCh02_T10)
                        {
                            // Act 3 keeps Minh's real volumetric flashlight ON over the diegetic ink ledger & dark corridor!
                            player.TorchSuppressed = false;
                            if (!player.IsTorchOn && player.BatterySeconds > 0)
                                player.SetTorchEnabled(true);
                        }
                        else
                        {
                            player.TorchSuppressed = true;
                        }

                        EngageCinemachineRig(savedCameraPose.WorldPosition, savedCameraPose.WorldRotation,
                            Mathf.Clamp(options.fov, 55f, 82f));
                        LastUsedCinemachine = true;
                    }
                    ui?.ClearTransientMessages();
                    ui?.Prompt(null);
                    ui?.SetCinematicOverlay(true, reducedMotion: !takeCamera);

                    switch (kind)
                    {
                        case AnchorTransitionKind.An01EnterB_T03:
                            yield return RunAct1HorrorEnterB(profile, options, takeCamera, applyAsync, r => outcome = r, onBeatMarker);
                            break;
                        case AnchorTransitionKind.An01CollapseR_T08:
                            yield return RunAct2HorrorCollapseR(profile, options, f101Branch, takeCamera, applyAsync, r => outcome = r, onBeatMarker);
                            break;
                        case AnchorTransitionKind.An01HandoffCh02_T10:
                            yield return RunAct3HorrorHandoffCh02(profile, options, f101Branch, takeCamera, applyAsync, r => outcome = r, onBeatMarker);
                            break;
                        default:
                            yield return RunFastPath(profile, applyAsync, r => outcome = r);
                            break;
                    }
                }

                if (kind == AnchorTransitionKind.An01EnterB_T03 && outcome == CommitResult.Applied)
                    lanDirector?.RecordReceptionMemoryTranscript(lineLookup);

                LastWasSkipped = skipRequested;
                LastWasRolledBack = outcome != CommitResult.Applied;
                LastCompletedKind = kind.ToString();
            }
            finally
            {
                ForceReleaseAllOverrides();
                if (outcome != CommitResult.Applied && preState != null)
                    lanDirector?.SyncState(preState);
                cinematicActive = false;
                skipRequested = false;
                ActiveKind = AnchorTransitionKind.GenericSwap;
            }

            onFinished?.Invoke(outcome);
        }

        // =========================================================================
        // ACT 1: CH01-T03 — "ĐÊM 18 · GIỜ THỨ BA" (3 Seamless Cinemachine Shots)
        // =========================================================================
        private IEnumerator RunAct1HorrorEnterB(
            AnchorTransitionProfile profile,
            VisitSettings options,
            bool takeCamera,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome,
            Action<string> onBeatMarker)
        {
            float baseFov = Mathf.Clamp(options.fov, 55f, 82f);
            Vector3 phoneTarget = PhoneFallbackPos;
            if (scene?.ReceptionHandset != null)
            {
                var handsetRenderer = scene.ReceptionHandset.GetComponent<Renderer>();
                phoneTarget = handsetRenderer != null ? handsetRenderer.bounds.center : scene.ReceptionHandset.position;
            }
            Vector3 boardTarget = scene?.ReceptionBoard != null ? scene.ReceptionBoard.transform.position : BoardFallbackPos;

            if (!takeCamera)
            {
                yield return RunAct1NoCameraAssist(profile, options, applyAsync, setOutcome, onBeatMarker);
                yield break;
            }

            if (lanDirector != null)
            {
                lanDirector.ExternalCutsceneOverride = true;
                lanDirector.SuppressAmbientPenLoop = true;
                lanDirector.ForceHideB02SilhouetteForCutscene();
            }
            if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
            if (scene?.ReceptionGlassSilhouette != null) scene.ReceptionGlassSilhouette.SetActive(false);
            Hide3DGlassHand();

            // ---------------------------------------------------------------------
            // SHOT 1 (0.0 -> 9.2s) ONE-TAKE CONTINUOUS POV:
            //   EaseInOut 0.8s POV -> DeskPen rolls off page -> 5-bone S-curve Page Turn ->
            //   continuous pan to rattling Phone (mid-ring cut) -> continuous tilt-up to Wall Clock 03:17 snap!
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T03_S01_LEDGER_MACRO");
            scene?.atmosphere?.From("an01DreadRiser", An01LedgerPos, 0.82f);
            SetAnchorVignette(0.08f, 0.03f, new Color(0.022f, 0.038f, 0.036f, 1f));
            ApplyBokehDof(true, 0.62f, scene?.realGrade, focalLength: 48f, aperture: 2.8f);

            // Smooth 0.80s EaseInOut Cinemachine blend from Minh's live FPS eye down onto the 2012 ledger!
            Quaternion ledgerRot = LookRot(ShotLedgerEye, ShotLedgerLook);
            SetActiveVcam(vcamA, ShotLedgerEye, ledgerRot, 36f, blendSec: 0.80f, noiseAmp: 0.35f, noiseFreq: 0.45f);
            for (float t = 0f; t < 0.85f && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / 0.85f);
                scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(8500f, 420f, k), Mathf.Lerp(1f, 0.38f, k));
                SetAnchorVignette(Mathf.Lerp(0.08f, 0.22f, k), 0.05f, new Color(0.022f, 0.040f, 0.038f, 1f));
                yield return null;
            }

            // Phase 1B (0.85 -> 3.55s): DeskPen rolls off page onto wood BEFORE 5-bone SkinnedMesh page lifts!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S02_PAGE_AND_FROST");
                SaveDeskPenPose();
                scene?.atmosphere?.From("an01PenDrop", An01LedgerPos + new Vector3(0.18f, 0f, -0.04f), 0.56f);
                SfxCaption(options, "[Tiếng bút lăn]", 1.1f);

                bool flipAudioFired = false;
                for (float t = 0f; t < 2.65f && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / 2.65f);
                    // 0.00 -> 0.55s: Physical DeskPen smoothly rolls off the right page onto the timber counter!
                    UpdateDeskPenRoll(Mathf.Clamp01(t / 0.58f));

                    // 0.18 -> 2.48s: 5-bone SkinnedMesh page lifts & curls in a smooth physical S-curve (0 -> 176 deg)!
                    if (t >= 0.18f)
                    {
                        if (!flipAudioFired)
                        {
                            flipAudioFired = true;
                            scene?.atmosphere?.From("paperFlip", An01LedgerPos, 0.88f);
                        }
                        float pageP = Smooth((t - 0.18f) / 2.24f);
                        SetTurningPageBent(true, pageP * 176f, reverse: false, flutterTime: t);
                    }

                    // Gentle continuous micro-orbit closer as the page arcs over
                    Vector3 orbitEye = Vector3.Lerp(ShotLedgerEye, new Vector3(2.10f, 1.335f, -3.28f), k);
                    UpdateVcamPose(vcamA, orbitEye, LookRot(orbitEye, An01LedgerPos + Vector3.up * 0.02f), Mathf.Lerp(36f, 33f, k));
                    if (deskLampR != null) deskLampR.intensity = Mathf.Lerp(baseDeskLampR, baseDeskLampR * 0.55f, k);
                    SetGlassFrostAndHand(Mathf.Lerp(0f, 0.34f, k), 0f, 0f, mist: k * 0.35f, refractionOn: 1f);
                    scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(420f, 200f, k), Mathf.Lerp(0.38f, 0.14f, k));
                    yield return null;
                }
                SetTurningPageBent(false, 176f);
            }

            // Phase 1C (3.55 -> 6.30s): CONTINUOUS PAN (Zero cut!) to rattling vintage landline phone!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S03_IMPOSSIBLE_PHONE");
                SaveHandsetPose();
                scene?.atmosphere?.From("an01PhoneRing", phoneTarget, 1.0f);
                SfxCaption(options, "[Chuông điện thoại]", 1.8f);

                Vector3 startEye = vcamA.transform.position;
                Quaternion startRot = vcamA.transform.rotation;
                Vector3 phoneLook = phoneTarget + new Vector3(0f, -0.01f, 0f);
                Quaternion phoneRot = LookRot(ShotPhoneEye, phoneLook);
                bool impulseFired = false;

                for (float t = 0f; t < 2.65f && !skipRequested; t += CinemaDt())
                {
                    // Smooth 0.52s continuous pan right to the phone (no cut!)
                    float panK = Smooth(Mathf.Clamp01(t / 0.52f));
                    Vector3 curEye = Vector3.Lerp(startEye, ShotPhoneEye, panK);
                    Quaternion curRot = Quaternion.Slerp(startRot, phoneRot, panK);
                    float fov = Mathf.Lerp(33f, 29f, Smooth(t / 2.2f));
                    UpdateVcamPose(vcamA, curEye, curRot, fov);
                    ApplyBokehDof(true, Vector3.Distance(curEye, phoneLook), scene?.realGrade, focalLength: 52f, aperture: 2.6f);

                    bool ringing = (t >= 0.08f && t <= 1.12f) || (t >= 1.66f && t <= 1.98f);
                    if (scene?.ReceptionHandset != null && handsetSaved)
                    {
                        if (ringing)
                        {
                            float vib = Mathf.Sin(t * 118f);
                            scene.ReceptionHandset.localPosition = savedHandsetPos + new Vector3(vib * 0.0018f, Mathf.Abs(vib) * 0.0056f, Mathf.Sin(t * 91f) * 0.0024f);
                            scene.ReceptionHandset.localRotation = savedHandsetRot;
                        }
                        else
                        {
                            scene.ReceptionHandset.localPosition = savedHandsetPos;
                            scene.ReceptionHandset.localRotation = savedHandsetRot;
                        }
                    }

                    if (!impulseFired && t >= 1.98f)
                    {
                        impulseFired = true;
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Recoil, new Vector3(0.03f, -0.06f, 0.05f), 0.18f);
                    }
                    SetVcamNoise(perlinA, ringing ? 0.52f : 0.35f, ringing ? 0.85f : 0.45f);
                    SetAnchorVignette(ringing ? 0.30f : 0.22f, ringing ? 0.12f : 0.04f, new Color(0.020f, 0.034f, 0.034f, 1f));
                    yield return null;
                }
                RestoreHandsetPose();
            }

            // Phase 1D (6.30 -> 9.20s): CONTINUOUS TILT-UP (Zero cut!) to 3D Wall Clock rewinding -> 03:17 SNAP!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S04_CLOCK_REWIND");
                SaveClockHandsState();
                EnsureCinemaKeyLight(LightType.Spot, new Vector3(0.32f, 3.06f, -1.92f), WallClockCenter,
                    new Color(0.62f, 0.80f, 0.92f), intensity: 3.4f, range: 6.5f, spotAngle: 64f);
                scene?.atmosphere?.From("an01ClockSnap", WallClockCenter, 0.96f);

                Vector3 startEye = vcamA.transform.position;
                Quaternion startRot = vcamA.transform.rotation;
                Quaternion clockRot = LookRot(ShotClockEye, WallClockCenter);
                bool snapped0317 = false;
                float prevAngle = 0f;

                for (float t = 0f; t < 2.85f && !skipRequested; t += CinemaDt())
                {
                    // Smooth 0.65s continuous tilt-up from phone to wall clock!
                    float tiltK = Smooth(Mathf.Clamp01(t / 0.65f));
                    Vector3 curEye = Vector3.Lerp(startEye, ShotClockEye, tiltK);
                    Quaternion curRot = Quaternion.Slerp(startRot, clockRot, tiltK);
                    float fov = Mathf.Lerp(29f, 20.5f, Smooth(t / 2.05f));
                    UpdateVcamPose(vcamA, curEye, curRot, fov);
                    ApplyBokehDof(true, Vector3.Distance(curEye, WallClockCenter), scene?.realGrade, focalLength: 58f, aperture: 2.8f);

                    if (t < 2.02f)
                    {
                        float p = t / 2.02f;
                        float targetAngle = -(p * p * 720f) - Mathf.Sin(t * 30f) * 10f * p;
                        float delta = targetAngle - prevAngle;
                        prevAngle = targetAngle;
                        if (scene?.clockHandsR != null)
                            scene.clockHandsR.transform.RotateAround(WallClockCenter, Vector3.right, delta);
                    }
                    else if (!snapped0317)
                    {
                        snapped0317 = true;
                        if (scene?.clockHandsR != null) scene.clockHandsR.SetActive(false);
                        if (scene?.clockHandsB != null) scene.clockHandsB.SetActive(true);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Bump, new Vector3(0f, -0.10f, 0.08f), 0.24f);
                    }

                    SetVcamNoise(perlinA, 0.35f, 0.45f);
                    SetAnchorVignette(Mathf.Lerp(0.24f, 0.40f, Smooth(t / 2.2f)), snapped0317 ? 0.16f : 0.06f,
                        new Color(0.018f, 0.034f, 0.040f, 1f));
                    yield return null;
                }
                ClearCinemaKeyLight();
            }

            // ---------------------------------------------------------------------
            // SHOT 2 (9.2 -> 16.5s): CORRIDOR FLASH -> WHIP-PAN & BOKEH RACK-FOCUS ONTO 3D HAND BEHIND FROSTED GLASS (img_2.png!)
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S05_CORRIDOR_SILHOUETTE");
                EnsureCorridorWaveLights();
                StageAnCorridorSilhouette(false, 0f);
                scene?.atmosphere?.From("an01CorridorSurge", NorthCorridorPos, 0.96f);

                Quaternion corrRot = LookRot(ShotCorridorStart, ShotCorridorLook);
                // Crisp 0.32s Cinemachine blend whipping attention toward the dark North Corridor!
                SetActiveVcam(vcamB, ShotCorridorStart, corrRot, 54f, blendSec: 0.32f, noiseAmp: 0.40f, noiseFreq: 0.52f);
                ApplyBokehDof(true, 10.5f, scene?.realGrade, focalLength: 42f, aperture: 2.8f);

                Vector3 anFarPos = new(4.24f, 0.015f, 8.85f);
                Vector3 anNearPos = new(3.88f, 0.015f, 5.45f);
                bool anImpulse = false;

                for (float t = 0f; t < 2.65f && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / 2.65f);
                    Vector3 eye = Vector3.Lerp(ShotCorridorStart, ShotCorridorEnd, k);
                    UpdateVcamPose(vcamB, eye, corrRot, Mathf.Lerp(54f, 41f, k));

                    bool blackout1 = t >= 1.48f && t < 1.66f;
                    bool blackoutEnd = t >= 2.30f;
                    float farInt = (!blackout1 && !blackoutEnd && t >= 0.14f) ? Smooth((t - 0.14f) / 0.16f) * 4.4f : 0.04f;
                    float midInt = (!blackout1 && !blackoutEnd && t >= 0.65f && t < 1.48f) ? Smooth((t - 0.65f) / 0.14f) * 5.6f : 0.03f;
                    float nearInt = (!blackout1 && !blackoutEnd && t >= 1.66f) ? Smooth((t - 1.66f) / 0.12f) * 4.8f : 0.03f;
                    SetCorridorWaveLightIntensities(farInt, midInt, nearInt);

                    if (t >= 0.65f && t < 1.48f)
                        StageAnCorridorSilhouette(true, Mathf.Lerp(0.28f, 0.46f, Smooth((t - 0.65f) / 0.30f)), anFarPos);
                    else if (t >= 1.66f && t < 2.30f)
                    {
                        StageAnCorridorSilhouette(true, Mathf.Lerp(0.46f, 0.56f, Smooth((t - 1.66f) / 0.15f)), anNearPos);
                        if (!anImpulse)
                        {
                            anImpulse = true;
                            TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Bump, new Vector3(0.05f, -0.05f, -0.10f), 0.22f);
                        }
                    }
                    else
                        StageAnCorridorSilhouette(false, 0f);

                    yield return null;
                }
                ClearCorridorWaveLights();
                RestoreAnCorridorSilhouette();
            }

            // Phase 2B (11.85 -> 16.5s): WHIP-PAN & BOKEH RACK-FOCUS (10.5m -> 0.58m, f/2.0) ONTO 3D GLASS HAND!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S06_GLASS_HANDPRINT");
                if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                if (scene?.ReceptionGlassSilhouette != null) scene.ReceptionGlassSilhouette.SetActive(false);

                scene?.atmosphere?.From("an01GlassHandprint", new Vector3(1.92f, 1.72f, -3.24f), 0.98f);
                SfxCaption(options, "[Tiếng bàn tay áp mạnh lên kính]", 1.8f);

                Quaternion glassRot = LookRot(ShotGlassStart, ShotGlassLook);
                // Crisp 0.38s whip-pan back to the frosted reception glass!
                SetActiveVcam(vcamA, ShotGlassStart, glassRot, 40f, blendSec: 0.38f, noiseAmp: 0.42f, noiseFreq: 0.55f);

                // Moody cool moonlight rim grazing frosted glass & damp 3D palm + eerie booth backlight outlining blurred silhouette (img_2.png!)
                EnsureBackstageShadowLight(new Vector3(1.18f, 1.84f, -3.24f), new Color(0.48f, 0.70f, 0.78f), 3.1f);
                EnsureCinemaKeyLight(LightType.Spot, new Vector3(2.44f, 1.98f, -2.88f), new Vector3(1.98f, 1.70f, -3.24f),
                    new Color(0.70f, 0.84f, 0.92f), intensity: 1.15f, range: 3.8f, spotAngle: 58f);

                Save3DGlassHandState();
                bool handSlammed = false;
                bool penStarted = false;

                for (float t = 0f; t < 4.20f && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / 4.20f);
                    // Rack-focus from distant corridor (8.5m) straight onto inner glass plane (0.66m) in 0.72s!
                    float focusDist = Mathf.Lerp(8.50f, 0.66f, Smooth(Mathf.Clamp01(t / 0.72f)));
                    ApplyBokehDof(true, focusDist, scene?.realGrade, focalLength: 50f, aperture: 2.2f);

                    Vector3 eye = Vector3.Lerp(ShotGlassStart, ShotGlassEnd, k);
                    float frost = Mathf.Lerp(0.45f, 0.96f, Smooth(t / 0.95f));
                    // 3D Hand SLAMS flat onto inner glass at t = 0.76s, then slides 13cm down (t = 1.25 -> 3.85s) leaving 5 wet drip streaks!
                    float slam = t < 0.76f ? 0f : Smooth((t - 0.76f) / 0.14f);
                    float slide = t < 1.25f ? 0f : Smooth((t - 1.25f) / 2.55f);

                    if (t >= 0.76f)
                    {
                        if (!handSlammed)
                        {
                            handSlammed = true;
                            TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Bump, new Vector3(-0.14f, -0.08f, 0.04f), 0.28f);
                        }
                        Stage3DGlassHand(visible: true, pressProgress: slam, slideProgress: slide);
                    }
                    else
                    {
                        Stage3DGlassHand(visible: false, pressProgress: 0f, slideProgress: 0f);
                    }

                    Vector3 trackLook = ShotGlassLook + Vector3.down * (slide * 0.10f);
                    UpdateVcamPose(vcamA, eye, LookRot(eye, trackLook), Mathf.Lerp(42f, 36f, k));
                    SetGlassFrostAndHand(frost, slam, slide, mist: 0.60f, refractionOn: 1f);

                    if (backstageShadowLight != null)
                        backstageShadowLight.intensity = t < 0.76f ? 1.2f : Mathf.Lerp(3.6f, 2.2f, slide);

                    if (!penStarted && t >= 2.20f)
                    {
                        penStarted = true;
                        scene?.atmosphere?.SetPenWriting(true, LanDeskAudioPos, 1f, 0.08f);
                    }
                    SetAnchorVignette(Mathf.Lerp(0.24f, 0.48f, k), (t >= 0.76f && t <= 1.05f) ? 0.28f : 0.08f,
                        new Color(0.018f, 0.032f, 0.034f, 1f));
                    yield return null;
                }
                ClearBackstageShadowLight();
                ClearCinemaKeyLight();
            }

            // ---------------------------------------------------------------------
            // ATOMIC R -> B SWAP (0.16s fast threshold veil — ZERO 1-second black screen!)
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T03_S07_ATOMIC_SWAP");
            float veilIn = skipRequested ? 0.04f : 0.14f;
            for (float t = 0f; t < veilIn; t += CinemaDt())
            {
                ui?.Fade(Smooth(t / veilIn) * 0.96f, profile.VeilColor);
                yield return null;
            }
            ui?.Fade(0.96f, profile.VeilColor);

            RestoreClockHandsState();
            RestoreHandsetPose();
            RestoreDeskPenPose();
            Restore3DGlassHandState();
            ClearCorridorWaveLights();
            RestoreAnCorridorSilhouette();
            ApplyBokehDof(false, 2f, scene?.realGrade);
            SetTurningPageBent(false, 176f);

            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);

            if (outcome != CommitResult.Applied)
            {
                ui?.Fade(0f);
                yield break;
            }
            if (skipRequested)
            {
                if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
                ui?.Fade(0f);
                yield break;
            }

            // ---------------------------------------------------------------------
            // SHOT 3 (16.5 -> 26.8s): RULE-OF-THIRDS 3/4 MEDIUM ANGLE THROUGH MISTY GLASS
            //   Green desk lamp anchored in LEFT third + Lan in RIGHT third under soft-shadowed 3200K Rembrandt chiaroscuro ->
            //   Exact frame-synced subtitles for CH01-D03 & CH01-D05 -> Dead Silence -> Pen Drop & Tilt to BOARD ->
            //   Empty Chair Twist -> Seamless EaseInOut 0.8s Cinemachine FPS Handoff!
            // ---------------------------------------------------------------------
            ui?.ClearTransientMessages();
            StageLanWritingAtDesk();
            scene?.motion?.SetAnchorCorridorMultipliers(0.04f, 0.14f, 0.30f, 0.30f, 0.30f);
            scene?.motion?.SetAnchorFanOverride(0.20f);

            // True Chiaroscuro 3200K Rembrandt half-face lighting: kill flat overhead/front/backlight fills so the glowing
            // green desk lamp side rakes warm golden tungsten sharply across Lan's right cheek while her opposite cheek
            // falls into deep moody night shadow!
            if (deskLampB != null) deskLampB.intensity = baseDeskLampB * 2.15f;
            if (glassSilBacklight != null) glassSilBacklight.intensity = baseGlassSilBacklight * 0.05f;
            if (receptionBounceB != null) receptionBounceB.intensity = baseReceptionBounceB * 0.02f;
            if (receptionFrontFillB != null) receptionFrontFillB.intensity = 0f;
            SetReportAtmosphereMood(ambientScale: 0.08f, exposureDelta: -0.68f);
            EnsureCinemaKeyLight(LightType.Spot, new Vector3(1.12f, 1.48f, -4.38f), new Vector3(0.50f, 1.44f, -3.22f),
                new Color(1.0f, 0.70f, 0.30f), intensity: 9.2f, range: 3.6f, spotAngle: 34f, castSoftShadows: true);

            // Preserve subtle vertical condensation streaks across reception glass for depth & realism
            SetGlassOverride(0.36f, 0.22f, 0.28f);
            SetGlassFrostAndHand(0.46f, 0f, 0f, mist: 0.44f, refractionOn: 1f);
            scene?.atmosphere?.ClearExteriorRainOverride();
            scene?.atmosphere?.From("an01TubeIgnition", ReceptionTubePos, 0.84f);

            Quaternion lan34Rot = LookRot(ShotLan34Eye, ShotLan34Look);
            SetActiveVcam(vcamB, ShotLan34Eye, lan34Rot, 43.5f, blendSec: 0f, noiseAmp: 0.26f, noiseFreq: 0.38f);
            ApplyBokehDof(true, 0.72f, scene?.reportGrade, focalLength: 45f, aperture: 2.4f);
            scene?.atmosphere?.SetPenWriting(true, LanDeskAudioPos, 1f, 0.10f);

            Transform lanPenTr = scene?.LanActor?.receptionPen != null ? scene.LanActor.receptionPen.transform : null;
            Vector3 lanPenBaseLocalPos = lanPenTr != null ? lanPenTr.localPosition : Vector3.zero;
            Quaternion lanPenBaseLocalRot = lanPenTr != null ? lanPenTr.localRotation : Quaternion.identity;

            onBeatMarker?.Invoke("T03_S08_UNCANNY_LAN_REVEAL");
            for (float t = 0f; t < 2.45f && !skipRequested; t += CinemaDt())
            {
                float veil = t < 0.24f ? (1f - Smooth(t / 0.24f)) * 0.96f : 0f;
                ui?.Fade(veil, profile.VeilColor);

                float k = Smooth(t / 2.45f);
                // Keep overhead reception tube ultra-low (0.04 -> 0.07) so 3200K green desk lamp owns Lan's half-lit face!
                scene?.motion?.SetAnchorCorridorMultipliers(Mathf.Lerp(0.04f, 0.07f, k), 0.14f, 0.32f, 0.32f, 0.32f);
                scene?.motion?.SetAnchorFanOverride(Mathf.Lerp(0.20f, 0.82f, k));

                // Subtle organic hand-writing pen strokes across ledger before Lan pauses to look up!
                if (lanPenTr != null)
                {
                    float writeAmp = 1f - Smooth((t - 1.95f) / 0.45f);
                    float strokeX = Mathf.Sin(t * 14.5f) * 0.0055f * writeAmp;
                    float strokeZ = Mathf.Cos(t * 9.2f) * 0.0040f * writeAmp;
                    float tilt = Mathf.Sin(t * 11.8f) * 4.2f * writeAmp;
                    lanPenTr.localPosition = lanPenBaseLocalPos + new Vector3(strokeX, 0f, strokeZ);
                    lanPenTr.localRotation = lanPenBaseLocalRot * Quaternion.Euler(tilt, 0f, tilt * 0.65f);
                }

                // Frost clears smoothly into light misty glass while rack-focusing onto Lan (~2.15m)
                float frost = Mathf.Lerp(0.46f, 0.08f, Smooth(t / 1.40f));
                SetGlassFrostAndHand(frost, 0f, 0f, mist: 0.38f, refractionOn: 1f);
                SetAnchorVignette(Mathf.Lerp(0.28f, 0.16f, k), 0f, new Color(0.018f, 0.032f, 0.030f, 1f));

                Vector3 curEye = Vector3.Lerp(ShotLan34Eye, ShotLan34PushEye, k * 0.65f);
                UpdateVcamPose(vcamB, curEye, LookRot(curEye, ShotLan34Look), Mathf.Lerp(43.5f, 40.5f, k));
                ApplyBokehDof(true, Mathf.Lerp(0.72f, Vector3.Distance(curEye, new Vector3(0.52f, 1.44f, -3.23f)), Smooth((t - 0.25f) / 1.40f)),
                    scene?.reportGrade, focalLength: 46f, aperture: 2.4f);
                yield return null;
            }
            if (lanPenTr != null)
            {
                lanPenTr.localPosition = lanPenBaseLocalPos;
                lanPenTr.localRotation = lanPenBaseLocalRot;
            }
            ui?.Fade(0f);

            // Phase 3B: 3-Beat Act 1 Master Performance (DEC-V39):
            //   Beat 1 (CH01-D03): Pen pauses -> micro-blink -> crossfades cleanly to Lan_ReceptionListen
            //                      -> head & eyes lift to warm-weary 3/4 eye contact with Minh (Duchenne AU6/AU7 eye-scrunch!)
            //   Beat 2 (CH01-D05): Eye-lead glance down-right toward BOARD 0.22s BEFORE arm gestures with Lan_ReceptionBoard ->
            //                      mid-line eyes return to direct haunted eye contact for the eerie 0.85s silent hold!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S09_LAN_HAUNTING_LINE");
                scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
                if (scene?.LanActor != null)
                {
                    scene.LanActor.PlayAction("Lan_ReceptionListen", 0.42f, restart: false);
                    scene.LanActor.LookTarget = player.Eye.transform;
                    scene.LanActor.GazeYawBias = -2.5f;
                    scene.LanActor.GazePitchBias = 0.0f;
                    scene.LanActor.SetExpression(0.28f, 0.14f, 0.06f);
                    scene.LanActor.SetMicroExpression(browDown: 0.04f, eyeWide: 0.10f, eyeSquint: 0.18f);
                    scene.LanActor.TriggerMicroBlink();
                }
                voice?.SetLanMotif(true, 0.22f);

                yield return SpeakLanCutsceneLine34("CH01-D03", options, ShotLan34PushEye, ShotLan34Look, 40.5f, 39.4f, 3.6f);
                if (!skipRequested)
                {
                    // Eye-lead beat: eyes glance down-right toward BOARD 0.22s BEFORE hand gestures!
                    if (scene?.LanActor != null)
                    {
                        scene.LanActor.TriggerMicroBlink();
                        scene.LanActor.GazeYawBias = 14.5f;
                        scene.LanActor.GazePitchBias = 7.5f;
                        scene.LanActor.SetExpression(0.14f, 0.18f, 0.08f);
                        scene.LanActor.SetMicroExpression(browDown: 0.10f, eyeWide: 0.04f, eyeSquint: 0.12f);
                    }
                    yield return WaitCinema(0.22f);

                    onBeatMarker?.Invoke("T03_S09B_LAN_BOARD_GESTURE");
                    if (scene?.LanActor != null)
                        scene.LanActor.PlayAction("Lan_ReceptionBoard", 0.36f, restart: true);

                    yield return SpeakLanCutsceneLine34("CH01-D05", options, ShotLan34PushEye, ShotLan34Look, 39.4f, 38.2f, 5.2f,
                        onMidlineReturnEyeLock: true);
                }
                voice?.SetLanMotif(false);
                ui?.ClearTransientMessages();
            }

            // Phase 3C: Eerie Dead Silence -> Pen Drop -> CONTINUOUS Smooth Tilt Down to BOARD (Lan vanishes off-screen!)
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S10_BOARD_PEN_DROP");
                // 0.85s eerie silent beat holding on Lan before the pen drops!
                for (float t = 0f; t < 0.85f && !skipRequested; t += CinemaDt())
                {
                    SetVcamNoise(perlinB, 0.22f, 0.32f);
                    yield return null;
                }

                // Pen drops onto desk behind glass -> camera smoothly tilts down toward BOARD (ZERO jarring cut!)
                scene?.atmosphere?.From("an01PenDrop", LanDeskAudioPos, 0.88f);
                scene?.atmosphere?.From("chairScrape", LanDeskAudioPos, 0.30f);
                SfxCaption(options, "[Tiếng bút rơi]", 1.2f);

                Vector3 startEye = vcamB.transform.position;
                Quaternion startRot = vcamB.transform.rotation;
                Vector3 boardAim = boardTarget + new Vector3(-0.04f, 0.01f, 0f);
                Quaternion boardRot = LookRot(ShotBoardTiltEye, boardAim);
                bool lanHidden = false;

                for (float t = 0f; t < 1.55f && !skipRequested; t += CinemaDt())
                {
                    float tiltK = Smooth(Mathf.Clamp01(t / 0.62f));
                    Vector3 curEye = Vector3.Lerp(startEye, ShotBoardTiltEye, tiltK);
                    Quaternion curRot = Quaternion.Slerp(startRot, boardRot, tiltK);
                    UpdateVcamPose(vcamB, curEye, curRot, Mathf.Lerp(29.5f, 30.5f, tiltK));
                    ApplyBokehDof(true, Vector3.Distance(curEye, boardAim), scene?.reportGrade, focalLength: 50f, aperture: 2.6f);

                    // Once camera has tilted cleanly down onto BOARD (t >= 0.72s), Lan vanishes from her chair!
                    if (!lanHidden && t >= 0.72f)
                    {
                        lanHidden = true;
                        if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                    }
                    yield return null;
                }
                if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
            }

            // Phase 3D: CONTINUOUS Smooth Tilt-Up to EMPTY CHAIR TWIST -> Seamless EaseInOut 0.80s Cinemachine FPS Handoff!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S11_EMPTY_CHAIR_TWIST");
                ui?.ClearTransientMessages();
                ClearCinemaKeyLight();
                RestoreReportBlackoutExposure();
                scene?.motion?.ClearAnchorOverrides();
                RestoreLoc02LightBaselines();
                ResetGlobalShaders();
                ApplyBokehDof(false, 2f, scene?.reportGrade);

                Vector3 fromEye = vcamB.transform.position;
                Quaternion fromRot = vcamB.transform.rotation;
                Quaternion emptyRot = LookRot(ShotEmptyChairEye, ShotEmptyChairLook);

                for (float t = 0f; t < 0.52f && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / 0.52f);
                    UpdateVcamPose(vcamB, Vector3.Lerp(fromEye, ShotEmptyChairEye, k),
                        Quaternion.Slerp(fromRot, emptyRot, k), Mathf.Lerp(30.5f, 44f, k));
                    yield return null;
                }
                scene?.atmosphere?.From("clockTick", WallClockCenter, 0.55f);
                for (float t = 0f; t < 1.15f && !skipRequested; t += CinemaDt())
                {
                    UpdateVcamPose(vcamB, ShotEmptyChairEye, emptyRot, Mathf.Lerp(44f, 48f, Smooth(t / 1.15f)));
                    yield return null;
                }

                if (!skipRequested)
                {
                    onBeatMarker?.Invoke("T03_P6_HANDOFF");
                    SoftenSavedPitchForHorizon(-10f, 12f);
                    yield return BlendBackToPlayerViaCinemachine(0.80f, baseFov);
                }
            }
        }

        private IEnumerator RunAct1NoCameraAssist(
            AnchorTransitionProfile profile,
            VisitSettings options,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome,
            Action<string> onBeatMarker)
        {
            if (lanDirector != null)
            {
                lanDirector.ExternalCutsceneOverride = true;
                lanDirector.SuppressAmbientPenLoop = true;
                lanDirector.ForceHideB02SilhouetteForCutscene();
            }
            onBeatMarker?.Invoke("T03_S01_LEDGER_MACRO");
            scene?.atmosphere?.From("an01DreadRiser", An01LedgerPos, 0.80f);
            scene?.atmosphere?.From("paperFlip", An01LedgerPos, 0.80f);
            SetTurningPageBent(true, 0f);
            for (float t = 0f; t < 1.45f && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / 1.45f);
                SetTurningPageBent(true, k * 148f, reverse: false, flutterTime: t);
                SetGlassFrostAndHand(k * 0.85f, k > 0.45f ? Smooth((k - 0.45f) / 0.45f) : 0f, 0f, mist: k * 0.5f, refractionOn: 1f);
                scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(8500f, 260f, k), Mathf.Lerp(1f, 0.22f, k));
                yield return null;
            }

            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_S03_IMPOSSIBLE_PHONE");
                scene?.atmosphere?.From("an01PhoneRing", PhoneFallbackPos, 0.85f);
                SfxCaption(options, "[Chuông điện thoại]", 1.5f);
                yield return WaitCinema(1.10f);
            }

            ui?.Fade(0.96f, profile.VeilColor);
            SetTurningPageBent(false, 176f);
            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);
            if (outcome != CommitResult.Applied) { ui?.Fade(0f); yield break; }

            onBeatMarker?.Invoke("T03_S08_UNCANNY_LAN_REVEAL");
            scene?.atmosphere?.ClearExteriorRainOverride();
            scene?.atmosphere?.From("an01TubeIgnition", ReceptionTubePos, 0.90f);
            scene?.motion?.SetAnchorCorridorMultipliers(0f, 0f, 0f, 0f, 0f);
            if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);

            for (float t = 0f; t < 1.50f && !skipRequested; t += CinemaDt())
            {
                ui?.Fade(t < 0.28f ? (1f - Smooth(t / 0.28f)) * 0.96f : 0f, profile.VeilColor);
                float k = Smooth(t / 1.25f);
                scene?.motion?.SetAnchorCorridorMultipliers(k, k, k, k, k);
                SetGlassFrostAndHand(1f - k, 1f - k, 0f, mist: 0.25f * (1f - k), refractionOn: 1f);
                yield return null;
            }
            onBeatMarker?.Invoke("T03_S11_EMPTY_CHAIR_TWIST");
        }

        // =========================================================================
        // ACT 2: CH01-T08 (HE05 Collapse) — "CA TRỰC ĐỨT MẠCH" (4 Seamless Shots)
        //   Cascading HDR Electrical Arc Blowouts + 0.15s Arc-Flash Swap (0s Blackout) + Physical Gate Slam!
        // =========================================================================
        private IEnumerator RunAct2HorrorCollapseR(
            AnchorTransitionProfile profile,
            VisitSettings options,
            FormStatus f101Branch,
            bool takeCamera,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome,
            Action<string> onBeatMarker)
        {
            float baseFov = Mathf.Clamp(options.fov, 55f, 82f);

            // ---------------------------------------------------------------------
            // SHOT 1 (0.0 -> 3.4s): Seamless POV Blend -> Counter Visual Rhyme + F101 Branch Anomaly
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T08_S01_EMPTY_RHYME_" + f101Branch);
            scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
            scene?.atmosphere?.From("paperFlip", An01LedgerPos, 0.85f);
            SetTurningPageBent(true, 176f, reverse: true);

            Quaternion rhymeRot = LookRot(ShotEmptyChairEye, ShotEmptyChairLook);
            if (takeCamera)
                SetActiveVcam(vcamA, ShotEmptyChairEye, rhymeRot, 44f, blendSec: 0.80f, noiseAmp: 0.35f, noiseFreq: 0.45f);

            float s1Dur = takeCamera ? 1.55f : 0.90f;
            for (float t = 0f; t < s1Dur && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / s1Dur);
                SetTurningPageBent(true, Mathf.Lerp(176f, 8f, k), reverse: true, flutterTime: t);
                SetAnchorVignette(k * 0.16f, k * 0.05f, new Color(0.022f, 0.040f, 0.042f, 1f));
                yield return null;
            }
            SetTurningPageBent(false, 0f);

            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T08_S02_BRANCH_ANOMALY_" + f101Branch);
                if (f101Branch == FormStatus.Affirmed)
                    scene?.atmosphere?.FromFiltered("stamp", LanDeskAudioPos, 0.65f, 900f);
                else if (f101Branch == FormStatus.Unverified)
                    scene?.atmosphere?.From("an01DreadRiser", ShotT08FanLook, 0.58f);
                else
                    scene?.atmosphere?.From("clockEegHum", WallClockCenter, 0.58f);

                Vector3 insertEye = f101Branch == FormStatus.Unverified ? ShotT08FanEye
                    : f101Branch == FormStatus.Refuted ? ShotGlassStart : ShotLedgerEye;
                Vector3 insertLook = f101Branch == FormStatus.Unverified ? ShotT08FanLook
                    : f101Branch == FormStatus.Refuted ? ShotGlassLook : ShotLedgerLook;
                if (takeCamera)
                    SetActiveVcam(vcamB, insertEye, LookRot(insertEye, insertLook), 38f, blendSec: 0.48f, noiseAmp: 0.42f, noiseFreq: 0.52f);

                if (f101Branch == FormStatus.Refuted) Save3DGlassHandState();
                float s2Dur = takeCamera ? 1.80f : 0.85f;
                for (float t = 0f; t < s2Dur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / s2Dur);
                    if (takeCamera)
                        UpdateVcamPose(vcamB, insertEye, LookRot(insertEye, insertLook), Mathf.Lerp(38f, 34f, k));
                    if (f101Branch == FormStatus.Affirmed)
                        SetAnchorVignette(Mathf.Lerp(0.16f, 0.38f, k), 0.14f, new Color(0.038f, 0.024f, 0.028f, 1f));
                    else if (f101Branch == FormStatus.Unverified)
                        scene?.motion?.SetAnchorFanOverride(Mathf.Lerp(0.55f, 0f, k));
                    else
                    {
                        float pulse = Mathf.Sin(k * Mathf.PI);
                        SetGlassFrostAndHand(Mathf.Lerp(0.32f, 0.94f, pulse), pulse * 0.92f, k * 0.55f, mist: 0.55f, refractionOn: 1f);
                        Stage3DGlassHand(pulse > 0.25f, pulse, k * 0.45f);
                        SetAnchorVignette(Mathf.Lerp(0.16f, 0.34f, k), 0.14f, new Color(0.018f, 0.034f, 0.046f, 1f));
                    }
                    yield return null;
                }
                if (f101Branch == FormStatus.Refuted) Restore3DGlassHandState();
                SetGlassFrostAndHand(0f, 0f, 0f);
            }

            // ---------------------------------------------------------------------
            // SHOT 2 (3.4 -> 8.8s): NORTH CORRIDOR 4-FIXTURE CASCADING HDR ELECTRICAL ARC EXPLOSIONS (img_3.png!)
            //   HDR Arc Bolts + Floor-Bouncing Molten Sparks + Volumetric Smoke + Red CẤP CỨU Reflection!
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T08_S03_CORRIDOR_BLACKOUT_WAVE");
                CacheCorridorBandLights();
                SaveEmergencyRedLights();
                EnsureCorridorArcVfx();
                scene?.atmosphere?.From("an01BreakerHorror", NorthCorridorPos, 1.0f);
                scene?.atmosphere?.PulseAmbienceDip(3.2f, 0.16f);
                SfxCaption(options, "[Cầu dao nổ]", 2.0f);

                Quaternion corrRot = LookRot(ShotCorridorEnd, ShotT08CorridorLook);
                if (takeCamera)
                    SetActiveVcam(vcamA, ShotCorridorEnd, corrRot, 54f, blendSec: 0.40f, noiseAmp: 0.42f, noiseFreq: 0.58f);

                bool exp1 = false, exp2 = false, exp3 = false, exp4 = false;
                float s3Dur = takeCamera ? 3.85f : 1.35f;
                for (float t = 0f; t < s3Dur && !skipRequested; t += CinemaDt())
                {
                    float el = (t / s3Dur) * 3.85f;

                    // 4 escalating ceiling ballast explosions emitted DIRECTLY from exposed ceiling fluorescent tubes (y=3.22m)!
                    if (!exp1 && el >= 0.30f)
                    {
                        exp1 = true;
                        corridorArcVfx?.TriggerFixtureExplosion(new Vector3(4.00f, 3.22f, 13.80f), 0.95f, false);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(0.04f, -0.06f, -0.05f), 0.22f);
                    }
                    if (!exp2 && el >= 1.30f)
                    {
                        exp2 = true;
                        corridorArcVfx?.TriggerFixtureExplosion(new Vector3(4.00f, 3.22f, 10.60f), 1.15f, false);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(-0.07f, -0.09f, -0.08f), 0.26f);
                    }
                    if (!exp3 && el >= 2.38f)
                    {
                        exp3 = true;
                        corridorArcVfx?.TriggerFixtureExplosion(new Vector3(4.00f, 3.22f, 4.75f), 1.35f, false);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(0.10f, -0.13f, -0.11f), 0.30f);
                    }
                    if (!exp4 && el >= 3.28f)
                    {
                        exp4 = true;
                        corridorArcVfx?.TriggerFixtureExplosion(new Vector3(4.00f, 3.22f, 1.85f), 1.50f, heavyFinalArc: true);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(-0.14f, -0.18f, -0.15f), 0.34f);
                    }

                    float farM = exp1 ? 0f : 1f;
                    float midM = exp2 ? 0f : 1f;
                    float nearM = exp3 ? 0f : 1f;
                    float waitM = exp4 ? 0f : 1f;
                    scene?.motion?.SetAnchorCorridorMultipliers(1f, waitM, nearM, midM, farM);
                    ApplyCorridorBandLightMultipliers(farM, midM, nearM);

                    // Keep distant red CẤP CỨU glowing intensely so wet floor casts crimson reflections like img_3.png!
                    ScaleEmergencyRedLights(exp2 ? 2.55f : 1.65f);

                    // Crisp 0.09-0.12s HDR arc-flash exposure punch paired with the 135-210 ice-blue wall-strobe PointLight!
                    float arcFlash =
                        (exp1 && el < 0.41f) ? 0.95f :
                        (exp2 && el < 1.42f) ? 1.25f :
                        (exp3 && el < 2.51f) ? 1.55f :
                        (exp4 && el < 3.42f) ? 1.90f : 0f;
                    float darkStep = (exp1 ? 0.28f : 0f) + (exp2 ? 0.28f : 0f) + (exp3 ? 0.26f : 0f) + (exp4 ? 0.18f : 0f);
                    SetReportBlackoutExposure(darkStep, arcFlash);

                    if (takeCamera)
                        UpdateVcamPose(vcamA, ShotCorridorEnd, corrRot, Mathf.Lerp(54f, 57f, Smooth(el / 3.85f)));
                    SetAnchorVignette(Mathf.Lerp(0.18f, 0.52f, Smooth(el / 3.85f)), arcFlash > 0f ? 0.32f : 0.06f,
                        new Color(0.012f, 0.022f, 0.032f, 1f));
                    yield return null;
                }
            }

            // Brief chilling Gatekeeper silhouette flash behind frosted door just before final overhead reception arc blows!
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T08_S04_DOOR_SILHOUETTE_CLICK");
                SetReportBlackoutExposure(0.50f, 0f);
                StageGatekeeperDoorSilhouette(true, 0f);
                EnsureCinemaKeyLight(LightType.Point, new Vector3(-1.82f, 1.92f, -3.24f), new Vector3(-1.00f, 1.68f, -3.24f),
                    new Color(0.36f, 0.84f, 0.56f), intensity: 4.6f, range: 4.5f, spotAngle: 60f);
                EnsureBackstageShadowLight(new Vector3(-1.28f, 1.78f, -3.24f), new Color(0.42f, 0.74f, 0.58f), 1.35f);

                Quaternion doorRot = LookRot(ShotT08DoorSilEye, ShotT08DoorSilLook);
                if (takeCamera)
                    SetActiveVcam(vcamB, ShotT08DoorSilEye, doorRot, 35f, blendSec: 0.34f, noiseAmp: 0.40f, noiseFreq: 0.50f);

                float s4Dur = takeCamera ? 1.45f : 0.65f;
                for (float t = 0f; t < s4Dur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / s4Dur);
                    scene?.motion?.SetAnchorCorridorMultipliers(1f - k, 0f, 0f, 0f, 0f);
                    if (receptionFrontFillB != null) receptionFrontFillB.intensity = baseReceptionFrontFillB * (1f - k) * 0.18f;
                    if (receptionBounceB != null) receptionBounceB.intensity = baseReceptionBounceB * (1f - k) * 0.10f;
                    StageGatekeeperDoorSilhouette(true, k);
                    if (takeCamera)
                        UpdateVcamPose(vcamB, ShotT08DoorSilEye, doorRot, Mathf.Lerp(35f, 31.5f, k));
                    yield return null;
                }
                RestoreGatekeeperDoorSilhouette();
                ClearCinemaKeyLight();
                ClearBackstageShadowLight();
            }

            // ---------------------------------------------------------------------
            // SHOT 3 (8.8 -> 11.8s): 0.15s HDR BLUE-WHITE ELECTRICAL ARC FLASH MASKS ATOMIC B->R COMMIT!
            //   (ZERO 1-second black screen!) -> Tungsten Desk Lamp Filament Decay into Cold 2012 Moonlight!
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T08_S05_ATOMIC_COLLAPSE");
            Color arcFlashColor = new(0.84f, 0.94f, 1.0f, 1f);
            corridorArcVfx?.TriggerFixtureExplosion(ReceptionTubePos, 1.45f, heavyFinalArc: true);
            TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(0.12f, -0.16f, -0.14f), 0.32f);

            float flashIn = skipRequested ? 0.03f : 0.08f;
            for (float t = 0f; t < flashIn; t += CinemaDt())
            {
                ui?.Fade(Smooth(t / flashIn) * 0.94f, arcFlashColor);
                yield return null;
            }
            ui?.Fade(0.96f, arcFlashColor);

            RestoreReportBlackoutExposure();
            RestoreCorridorBandLights();
            RestoreEmergencyRedLights();
            scene?.motion?.ClearAnchorOverrides();
            RestoreLoc02LightBaselines();

            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);
            if (outcome != CommitResult.Applied) { ui?.Fade(0f); yield break; }
            if (skipRequested) { ui?.Fade(0f); yield break; }

            // Post-commit in 2012 R: warm desk lamp filament glows briefly then decays out into cold monsoon moonlight!
            if (entrySpillR != null) entrySpillR.intensity = baseEntrySpillR * 0.45f;
            if (deskLampR != null) deskLampR.intensity = Mathf.Max(baseDeskLampR, 1.2f) * 2.1f;
            SetGlassOverride(0.65f, 0.36f, 0.42f);
            scene?.atmosphere?.SetReturnWalkRainScale(0.94f);
            scene?.atmosphere?.SetExteriorRainLowPassOverride(520f, 0.88f);

            onBeatMarker?.Invoke("T08_S06_MOONLIGHT_REVEAL");
            float s6Dur = takeCamera ? 2.25f : 1.05f;
            Vector3 s6Start = ShotT08DoorSilEye;
            Quaternion s6Rot = LookRot(ShotEmptyChairEye, ShotEmptyChairLook);
            if (takeCamera)
                SetActiveVcam(vcamA, s6Start, s6Rot, 43f, blendSec: 0f, noiseAmp: 0.35f, noiseFreq: 0.45f);

            for (float t = 0f; t < s6Dur && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / s6Dur);
                // Crisp 0.18s flash decay (NO 1s black screen!)
                float flashAlpha = t < 0.18f ? (1f - Smooth(t / 0.18f)) * 0.96f : 0f;
                ui?.Fade(flashAlpha, arcFlashColor);

                // Warm 3200K Tungsten filament decay -> settles to cold 2012 moonlight baseline!
                float tungstenDecay = Mathf.Pow(1f - Mathf.Clamp01(t / 1.45f), 2.1f);
                if (deskLampR != null) deskLampR.intensity = Mathf.Lerp(baseDeskLampR, Mathf.Max(baseDeskLampR, 1.2f) * 2.1f, tungstenDecay);
                if (entrySpillR != null) entrySpillR.intensity = Mathf.Lerp(baseEntrySpillR * 0.45f, baseEntrySpillR, k);

                scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(520f, 8500f, k), Mathf.Lerp(0.88f, 1f, k));
                SetGlassOverride(Mathf.Lerp(0.65f, 0f, k), 0.45f, 0.55f);
                SetAnchorVignette(Mathf.Lerp(0.32f, 0.08f, k), 0f, new Color(0.018f, 0.030f, 0.044f, 1f));
                if (takeCamera)
                    UpdateVcamPose(vcamA, Vector3.Lerp(s6Start, ShotEmptyChairEye, k), s6Rot, Mathf.Lerp(43f, 52f, k));
                yield return null;
            }
            ui?.Fade(0f);
            scene?.atmosphere?.ClearExteriorRainOverride();
            RestoreLoc02LightBaselines();
            ResetGlobalShaders();

            // ---------------------------------------------------------------------
            // SHOT 4 (11.8 -> 14.9s): 2.5s MOODY DARK-MATCHED LOC01 IRON GATE VIOLENT SLAM & LATCH (DEC-V37-AN01-03!)
            // ---------------------------------------------------------------------
            if (takeCamera && !skipRequested)
            {
                onBeatMarker?.Invoke("T08_S07_GATE_SLAM_LOCK");
                // Match moody night exposure cleanly so courtyard cut NEVER looks over-bright vs Reception!
                SetRealExposureDelta(-0.42f);

                Quaternion gateRot = LookRot(ShotT08GateSlamEye, ShotT08GateSlamLook);
                SetActiveVcam(vcamB, ShotT08GateSlamEye, gateRot, 46f, blendSec: 0f, noiseAmp: 0.35f, noiseFreq: 0.45f);
                ApplyBokehDof(true, 5.8f, scene?.realGrade, focalLength: 42f, aperture: 3.2f);

                // Stage the iron gate swinging violently from open (-101 deg) to shut & latched (0 deg)!
                Transform gatePivot = scene?.outerGate?.pivot;
                outerGateAnimOwned = gatePivot != null;
                float openAngle = scene?.outerGate != null ? scene.outerGate.openAngle : -101f;
                const float closedAngle = 0f;
                if (gatePivot != null)
                    gatePivot.localRotation = Quaternion.Euler(0f, openAngle, 0f);

                bool slamAudioFired = false;
                bool impactFired = false;
                // Hold +0.75s longer after latch recoil so the iron ring decays completely in the monsoon rain!
                const float slamDur = 3.25f;
                for (float t = 0f; t < slamDur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / slamDur);
                    // t = 0.00 -> 0.45s: ominous breeze pushes gate slightly; t = 0.45 -> 0.78s: VIOLENT SLAM SHUT!
                    // t = 0.78 -> 1.08s: crisp heavy iron recoil bounce + latch bolt snap!
                    if (!slamAudioFired && t >= 0.40f)
                    {
                        slamAudioFired = true;
                        scene?.atmosphere?.From("an01GateSlamLock", OuterGatePos, 1.0f);
                        SfxCaption(options, "[Cổng sắt đóng sầm]", 1.8f);
                    }

                    float yaw;
                    if (t < 0.45f)
                    {
                        yaw = Mathf.Lerp(openAngle, openAngle * 0.88f, Smooth(t / 0.45f));
                    }
                    else if (t < 0.78f)
                    {
                        // Accelerating gravity/force swing
                        float p = (t - 0.45f) / 0.33f;
                        yaw = Mathf.Lerp(openAngle * 0.88f, closedAngle, p * p * p);
                    }
                    else
                    {
                        if (!impactFired)
                        {
                            impactFired = true;
                            TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Explosion, new Vector3(0.08f, -0.18f, -0.22f), 0.34f);
                        }
                        float bt = t - 0.78f;
                        float bounce = Mathf.Exp(-bt * 9.5f) * Mathf.Sin(bt * 24f) * (openAngle * 0.055f);
                        yaw = closedAngle + bounce;
                    }
                    if (gatePivot != null)
                        gatePivot.localRotation = Quaternion.Euler(0f, yaw, 0f);

                    UpdateVcamPose(vcamB, ShotT08GateSlamEye, gateRot, Mathf.Lerp(46f, 41.5f, k));
                    SetAnchorVignette(Mathf.Lerp(0.18f, 0.36f, k), (t >= 0.78f && t <= 1.05f) ? 0.30f : 0.04f,
                        new Color(0.014f, 0.022f, 0.032f, 1f));
                    yield return null;
                }
                if (gatePivot != null)
                    gatePivot.localRotation = Quaternion.Euler(0f, closedAngle, 0f);
                outerGateAnimOwned = false;
                RestoreRealExposureDelta();
                ApplyBokehDof(false, 2f, scene?.realGrade);

                // Clean short blink-cut back to Minh's standing POV at the Reception Desk!
                onBeatMarker?.Invoke("T08_S08_HANDOFF");
                SoftenSavedPitchForHorizon(-10f, 12f);
                yield return BlinkCutToPlayerViaCinemachine(profile.VeilColor, 0.14f, 0.48f, baseFov);
            }
        }

        // =========================================================================
        // ACT 3: CH01-T10 — "KHÉP SỔ · BÓNG HÀNH LANG" (2 Seamless Shots)
        //   Flashlight ON + 100% Diegetic Paper Ink-Bleed (0% Hologram!) + Direct Corridor-Facing Handoff!
        // =========================================================================
        private IEnumerator RunAct3HorrorHandoffCh02(
            AnchorTransitionProfile profile,
            VisitSettings options,
            FormStatus f101Branch,
            bool takeCamera,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome,
            Action<string> onBeatMarker)
        {
            float baseFov = Mathf.Clamp(options.fov, 55f, 82f);

            // ---------------------------------------------------------------------
            // SHOT 1 (0.0 -> 4.1s): Seamless POV Tilt-Down onto Ledger -> 100% Diegetic Sequential Asymmetric Ink Cross-Out!
            //   Minh's real volumetric flashlight illuminates paper fibers while Stroke 1 -> pause -> Stroke 2 cross out '0'
            //   and DeskPen physically trembles & rolls 3.5cm sideways in sync with the phantom nib scratch!
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T10_S01_INK_BLEED");
            SaveDeskPenPose();
            Vector3 penStartLocalPos = savedDeskPenPos + new Vector3(0.068f, -0.010f, -0.028f);
            Quaternion penStartLocalRot = savedDeskPenRot * Quaternion.Euler(0f, 14f, 0f);
            if (scene?.ReceptionDeskPen != null && deskPenSaved)
            {
                scene.ReceptionDeskPen.localPosition = penStartLocalPos;
                scene.ReceptionDeskPen.localRotation = penStartLocalRot;
            }
            scene?.atmosphere?.From("an01PhantomNib", An01LedgerPos, 0.56f);
            scene?.atmosphere?.PulseAmbienceDip(3.4f, 0.24f);
            SfxCaption(options, "[Tiếng ngòi bút cào giấy]", 2.0f);

            Quaternion ledgerRot = LookRot(ShotT10LedgerEye, An01LedgerPos);
            if (takeCamera)
            {
                SetActiveVcam(vcamA, ShotT10LedgerEye, ledgerRot, 35f, blendSec: 0.80f, noiseAmp: 0.35f, noiseFreq: 0.45f);
                ApplyBokehDof(true, Vector3.Distance(ShotT10LedgerEye, An01LedgerPos), scene?.realGrade, focalLength: 50f, aperture: 2.2f);
            }

            float s1Dur = takeCamera ? 3.45f : 1.45f;
            for (float t = 0f; t < s1Dur && !skipRequested; t += CinemaDt())
            {
                float dt = CinemaDt();
                float k = Smooth(t / s1Dur);
                // Sequential 2-stroke cross-out timing driven cleanly into PerceptualEcho _OrderMap:
                //   0.00..0.38s: base printed '0' + box darkens on paper
                //   0.38..1.25s: Stroke 1 (asymmetric diagonal top-left -> bottom-right) draws across '0' (bleed 0.16 -> 0.56)
                //   1.25..1.52s: brief eerie tension pause (bleed holds ~0.56)
                //   1.52..2.58s: Stroke 2 (steeper raw slash + angry scratch across KÝ NHẬN) draws & soaks (bleed 0.56 -> 1.00)
                float bleed;
                if (t < 0.38f)
                    bleed = Mathf.Lerp(0.04f, 0.16f, Smooth(t / 0.38f));
                else if (t < 1.25f)
                    bleed = Mathf.Lerp(0.16f, 0.56f, Smooth((t - 0.38f) / 0.87f));
                else if (t < 1.52f)
                    bleed = 0.56f;
                else
                    bleed = Mathf.Lerp(0.56f, 1.00f, Smooth((t - 1.52f) / 1.06f));

                if (scene?.B08Echo != null)
                    scene.B08Echo.SetExternalInkBleed(f101Branch, alpha: Mathf.Lerp(0.28f, 0.98f, Mathf.Clamp01(bleed * 1.55f)),
                        bleed01: bleed, reducedMotion: false);

                // Physical DeskPen shudders during BOTH phantom scratches and rolls 3.6cm sideways across the margin!
                if (scene?.ReceptionDeskPen != null && deskPenSaved)
                {
                    bool stroke1Active = t >= 0.40f && t <= 1.24f;
                    bool stroke2Active = t >= 1.54f && t <= 2.48f;
                    float shakeEnv = stroke1Active ? Mathf.Sin(((t - 0.40f) / 0.84f) * Mathf.PI) * 0.80f
                                   : stroke2Active ? Mathf.Sin(((t - 1.54f) / 0.94f) * Mathf.PI) * 1.15f : 0f;
                    float rollP = Smooth(Mathf.Clamp01((t - 1.58f) / 0.98f));
                    float vibX = Mathf.Sin(t * 78f) * 0.0024f * shakeEnv;
                    float vibZ = Mathf.Cos(t * 94f) * 0.0020f * shakeEnv;
                    float vibY = Mathf.Abs(Mathf.Sin(t * 62f)) * 0.0014f * shakeEnv;
                    Vector3 rollShift = new(rollP * 0.036f, -rollP * 0.004f, -rollP * 0.016f);
                    scene.ReceptionDeskPen.localPosition = penStartLocalPos + rollShift + new Vector3(vibX, vibY, vibZ);
                    float rollSpin = rollP * 205f;
                    float shakeYaw = Mathf.Sin(t * 68f) * 4.8f * shakeEnv;
                    scene.ReceptionDeskPen.localRotation = penStartLocalRot * Quaternion.Euler(rollSpin, shakeYaw + rollP * 9f, -rollP * 4f);
                }

                if (takeCamera)
                {
                    UpdateVcamPose(vcamA, ShotT10LedgerEye, ledgerRot, Mathf.Lerp(35f, 30.5f, k));
                    player?.RefreshTorchForExternalCamera(dt);
                }
                SetAnchorVignette(Mathf.Lerp(0.08f, 0.24f, k), 0.04f, new Color(0.024f, 0.020f, 0.022f, 1f));
                yield return null;
            }

            // Atomic zero-fade CP04 / CH02 commit right as ink settles!
            onBeatMarker?.Invoke("T10_S02_LEDGER_COMMIT");
            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);
            scene?.B08Echo?.ClearExternalDissolve();
            if (outcome != CommitResult.Applied) yield break;

            // ---------------------------------------------------------------------
            // SHOT 2 (4.1 -> 8.6s): CONTINUOUS TILT-UP & PAN RIGHT INTO DARK NORTH CORRIDOR!
            //   3 Red CẤP CỨU Emergency Pulses -> Direct Seamless Corridor-Facing FPS Handoff (NEVER snaps back to desk!)
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T10_S03_CORRIDOR_OVERTURE");
                scene?.atmosphere?.From("an01Ch02Overture", NorthCorridorPos, 0.62f);
                SaveEmergencyRedLights();

                // Compute Minh's exact standing eye position at AP02 facing straight down the dark North Corridor!
                Vector3 handoffEyePos = player != null ? player.Feet + Vector3.up * 1.62f : new Vector3(3.16f, 1.62f, -3.24f);
                Quaternion handoffCorridorRot = LookRot(handoffEyePos, ShotT10CorridorLook);
                handoffLookTarget = ShotT10CorridorLook;
                handoffFov = baseFov;
                overrideHandoffLook = true;

                // Continuous sweeping pan from ledger up & right toward corridor mouth -> settling directly at player's standing POV!
                Vector3 panStartPos = takeCamera ? vcamA.transform.position : handoffEyePos;
                Quaternion panStartRot = takeCamera ? vcamA.transform.rotation : handoffCorridorRot;
                Vector3 panMidPos = new(3.35f, 1.56f, -2.55f);
                Quaternion panMidRot = LookRot(panMidPos, ShotT10CorridorLook);

                float s2Dur = takeCamera ? 4.20f : 1.40f;
                for (float t = 0f; t < s2Dur && !skipRequested; t += CinemaDt())
                {
                    float dt = CinemaDt();
                    float k = Smooth(t / s2Dur);

                    // 3 eerie Emergency red light pulses along the dark corridor (t = 0.55s, 1.75s, 2.95s)
                    float pulse = 0f;
                    foreach (float pt in new[] { 0.55f, 1.75f, 2.95f })
                    {
                        float d = Mathf.Abs(t - pt);
                        if (d < 0.45f)
                            pulse = Mathf.Max(pulse, Mathf.Cos((d / 0.45f) * Mathf.PI * 0.5f));
                    }
                    ScaleEmergencyRedLights(1.0f + pulse * 2.40f);

                    if (takeCamera)
                    {
                        Vector3 pos;
                        Quaternion rot;
                        float fov;
                        if (t < 1.35f)
                        {
                            // Continuous sweep up from ledger and turning right toward corridor!
                            float p1 = Smooth(t / 1.35f);
                            pos = Vector3.Lerp(panStartPos, panMidPos, p1);
                            rot = Quaternion.Slerp(panStartRot, panMidRot, p1);
                            fov = Mathf.Lerp(30.5f, 44f, p1);
                            ApplyBokehDof(true, Mathf.Lerp(0.65f, 11.5f, p1), scene?.realGrade, focalLength: 42f, aperture: 2.8f);
                        }
                        else if (t < 3.30f)
                        {
                            // Hold tension staring into the pulsing red corridor while pushing gently toward POV
                            float p2 = Smooth((t - 1.35f) / 1.95f);
                            pos = Vector3.Lerp(panMidPos, handoffEyePos, p2 * 0.55f);
                            rot = Quaternion.Slerp(panMidRot, handoffCorridorRot, p2 * 0.55f);
                            fov = Mathf.Lerp(44f, 48f, p2);
                            ApplyBokehDof(false, 2f, scene?.realGrade);
                        }
                        else
                        {
                            // Final 0.90s EaseInOut direct settle into Minh's standing POV facing North Corridor!
                            float p3 = Smooth((t - 3.30f) / 0.90f);
                            Vector3 pMid = Vector3.Lerp(panMidPos, handoffEyePos, 0.55f);
                            Quaternion rMid = Quaternion.Slerp(panMidRot, handoffCorridorRot, 0.55f);
                            pos = Vector3.Lerp(pMid, handoffEyePos, p3);
                            rot = Quaternion.Slerp(rMid, handoffCorridorRot, p3);
                            fov = Mathf.Lerp(48f, baseFov, p3);
                        }
                        UpdateVcamPose(vcamA, pos, rot, fov);
                        player?.RefreshTorchForExternalCamera(dt);
                    }
                    SetAnchorVignette(Mathf.Lerp(0.24f, 0f, k), pulse * 0.14f, new Color(0.055f, 0.014f, 0.014f, 1f));
                    yield return null;
                }
                RestoreEmergencyRedLights();
            }

            if (takeCamera && !skipRequested)
            {
                onBeatMarker?.Invoke("T10_S04_LIVE_HANDOFF");
                ui?.ClearTransientMessages();
                // Ensure player's FPS camera pose is already facing straight down the North Corridor at release!
                Vector3 handoffEyePos = player != null ? player.Feet + Vector3.up * 1.62f : ShotCorridorEnd;
                UpdateVcamPose(vcamPlayerAnchor, handoffEyePos, LookRot(handoffEyePos, ShotT10CorridorLook), baseFov);
                SetActiveVcam(vcamPlayerAnchor, handoffEyePos, LookRot(handoffEyePos, ShotT10CorridorLook), baseFov,
                    blendSec: 0.25f, noiseAmp: 0f, noiseFreq: 0f);
                for (float t = 0f; t < 0.26f && !skipRequested; t += CinemaDt())
                {
                    player?.RefreshTorchForExternalCamera(CinemaDt());
                    yield return null;
                }
            }
        }

        // =========================================================================
        // REDUCED MOTION & QA FAST-PATH MODES
        // =========================================================================
        private IEnumerator RunReducedMotion(
            AnchorTransitionProfile profile,
            VisitSettings options,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome,
            Action<string> onBeatMarker)
        {
            onBeatMarker?.Invoke(profile.Kind + "_RM_FADE_IN");
            scene?.atmosphere?.From("paperFlip", An01LedgerPos, 0.65f);
            if (profile.Kind == AnchorTransitionKind.An01CollapseR_T08)
                scene?.atmosphere?.From("breakerCut", ReceptionTubePos, 0.70f);

            float fadeSec = profile.ReducedFadeSeconds;
            for (float t = 0f; t < fadeSec && !skipRequested; t += CinemaDt())
            {
                ui?.Fade(Smooth(t / fadeSec), profile.VeilColor);
                yield return null;
            }
            ui?.Fade(1f, profile.VeilColor);

            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);

            if (outcome == CommitResult.Applied)
            {
                string cue = profile.Kind switch
                {
                    AnchorTransitionKind.An01EnterB_T03 => "an01TubeIgnition",
                    AnchorTransitionKind.An01CollapseR_T08 => "an01GateSlamLock",
                    _ => "an01Ch02Overture"
                };
                scene?.atmosphere?.From(cue, An01LedgerPos, 0.65f);
            }

            onBeatMarker?.Invoke(profile.Kind + "_RM_FADE_OUT");
            for (float t = 0f; t < fadeSec && !skipRequested; t += CinemaDt())
            {
                ui?.Fade(1f - Smooth(t / fadeSec), profile.VeilColor);
                yield return null;
            }
            ui?.Fade(0f);

            if (outcome == CommitResult.Applied && options.sfxCaptions)
            {
                if (profile.Kind == AnchorTransitionKind.An01EnterB_T03)
                    SfxCaption(options, "[Đèn huỳnh quang bật sáng]", 2.2f);
                else if (profile.Kind == AnchorTransitionKind.An01CollapseR_T08)
                    SfxCaption(options, "[Cầu dao nổ · Cổng sắt đóng sầm]", 2.4f);
            }
        }

        private IEnumerator RunFastPath(
            AnchorTransitionProfile profile,
            Func<Task<CommitResult>> applyAsync,
            Action<CommitResult> setOutcome)
        {
            ui?.Fade(1f, profile.VeilColor);
            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);
            ui?.Fade(0f);
        }

        // =========================================================================
        // UNITY CINEMACHINE 3.1 RIG & IMPULSE MANAGEMENT
        // =========================================================================
        private void EngageCinemachineRig(Vector3 startEyePos, Quaternion startEyeRot, float startFov)
        {
            if (player == null || player.Eye == null) return;

            if (handheldNoiseProfile == null)
                handheldNoiseProfile = CreateHandheldNoiseProfile();

            cmBrain = player.Eye.GetComponent<CinemachineBrain>();
            if (cmBrain == null)
                cmBrain = player.Eye.gameObject.AddComponent<CinemachineBrain>();
            cmBrain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            cmBrain.IgnoreTimeScale = Time.captureFramerate == 0;
            cmBrain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.80f);
            cmBrain.enabled = true;

            if (cmRigRoot != null) Destroy(cmRigRoot);
            cmRigRoot = new GameObject("AN01_CinemachineRig");
            cmRigRoot.transform.SetParent(transform, false);

            vcamPlayerAnchor = CreateVcam("Vcam_PlayerAnchor", startEyePos, startEyeRot, startFov, 25, out _);
            vcamA = CreateVcam("Vcam_CinemaA", startEyePos, startEyeRot, startFov, 10, out perlinA);
            vcamB = CreateVcam("Vcam_CinemaB", startEyePos, startEyeRot, startFov, 10, out perlinB);

            var impGo = new GameObject("AN01_ImpulseSource");
            impGo.transform.SetParent(cmRigRoot.transform, false);
            impulseSource = impGo.AddComponent<CinemachineImpulseSource>();
            impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulseSource.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            impulseSource.ImpulseDefinition.ImpulseDuration = 0.24f;
        }

        private CinemachineCamera CreateVcam(
            string name, Vector3 pos, Quaternion rot, float fov, int priority, out CinemachineBasicMultiChannelPerlin perlin)
        {
            var go = new GameObject(name);
            go.transform.SetParent(cmRigRoot.transform, false);
            go.transform.SetPositionAndRotation(pos, rot);

            var vcam = go.AddComponent<CinemachineCamera>();
            vcam.Priority = priority;
            vcam.Lens = LensSettings.Default;
            vcam.Lens.FieldOfView = Mathf.Clamp(fov, 18f, 82f);
            vcam.Lens.NearClipPlane = player?.Eye != null ? player.Eye.nearClipPlane : 0.08f;
            vcam.Lens.FarClipPlane = player?.Eye != null ? player.Eye.farClipPlane : 240f;

            perlin = go.AddComponent<CinemachineBasicMultiChannelPerlin>();
            perlin.NoiseProfile = handheldNoiseProfile;
            perlin.AmplitudeGain = 0f;
            perlin.FrequencyGain = 0.45f;

            var listener = go.AddComponent<CinemachineImpulseListener>();
            listener.Gain = 1.0f;

            return vcam;
        }

        private void SetActiveVcam(
            CinemachineCamera target, Vector3 pos, Quaternion rot, float fov,
            float blendSec, float noiseAmp, float noiseFreq)
        {
            if (target == null || cmBrain == null) return;
            UpdateVcamPose(target, pos, rot, fov);
            cmBrain.DefaultBlend = blendSec <= 0.001f
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                : new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSec);

            if (vcamPlayerAnchor != null) vcamPlayerAnchor.Priority = target == vcamPlayerAnchor ? 30 : 10;
            if (vcamA != null) vcamA.Priority = target == vcamA ? 30 : 10;
            if (vcamB != null) vcamB.Priority = target == vcamB ? 30 : 10;

            if (target == vcamA) SetVcamNoise(perlinA, noiseAmp, noiseFreq);
            else if (target == vcamB) SetVcamNoise(perlinB, noiseAmp, noiseFreq);
        }

        private static void UpdateVcamPose(CinemachineCamera vcam, Vector3 pos, Quaternion rot, float fov)
        {
            if (vcam == null) return;
            Vector3 euler = rot.eulerAngles;
            vcam.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler.x, euler.y, 0f));
            var lens = vcam.Lens;
            lens.FieldOfView = Mathf.Clamp(fov, 18f, 82f);
            vcam.Lens = lens;
        }

        private static void SetVcamNoise(CinemachineBasicMultiChannelPerlin perlin, float amp, float freq)
        {
            if (perlin == null) return;
            perlin.AmplitudeGain = amp;
            perlin.FrequencyGain = freq;
        }

        private void TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes shape, Vector3 velocity, float duration)
        {
            if (impulseSource == null) return;
            impulseSource.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            impulseSource.ImpulseDefinition.ImpulseShape = shape;
            impulseSource.ImpulseDefinition.ImpulseDuration = duration;
            impulseSource.GenerateImpulseWithVelocity(velocity);
        }

        private static NoiseSettings CreateHandheldNoiseProfile()
        {
            // Calibrated Handheld_normal_mild cinema breathing profile (OrientationNoise + gentle Position drift)
            var noise = ScriptableObject.CreateInstance<NoiseSettings>();
            noise.name = "CTCC_HandheldNormalMild";
            noise.PositionNoise = new[]
            {
                new NoiseSettings.TransformNoiseParams
                {
                    X = new NoiseSettings.NoiseParams { Frequency = 0.55f, Amplitude = 0.0055f },
                    Y = new NoiseSettings.NoiseParams { Frequency = 0.72f, Amplitude = 0.0065f },
                    Z = new NoiseSettings.NoiseParams { Frequency = 0.42f, Amplitude = 0.0035f }
                }
            };
            noise.OrientationNoise = new[]
            {
                new NoiseSettings.TransformNoiseParams
                {
                    X = new NoiseSettings.NoiseParams { Frequency = 0.65f, Amplitude = 0.52f },
                    Y = new NoiseSettings.NoiseParams { Frequency = 0.52f, Amplitude = 0.44f },
                    Z = new NoiseSettings.NoiseParams { Frequency = 0.38f, Amplitude = 0.24f }
                },
                new NoiseSettings.TransformNoiseParams
                {
                    X = new NoiseSettings.NoiseParams { Frequency = 1.85f, Amplitude = 0.16f },
                    Y = new NoiseSettings.NoiseParams { Frequency = 1.62f, Amplitude = 0.14f },
                    Z = new NoiseSettings.NoiseParams { Frequency = 1.40f, Amplitude = 0.08f }
                }
            };
            return noise;
        }

        private void ReleaseCinemachineRig()
        {
            if (cmBrain != null)
                cmBrain.enabled = false;
            if (cmRigRoot != null)
            {
                Destroy(cmRigRoot);
                cmRigRoot = null;
            }
            vcamPlayerAnchor = vcamA = vcamB = null;
            perlinA = perlinB = null;
            impulseSource = null;
        }

        private void EnsureCorridorArcVfx()
        {
            if (corridorArcVfx != null) return;
            var go = new GameObject("AN01_CorridorArcVfx");
            go.transform.SetParent(transform, false);
            corridorArcVfx = go.AddComponent<CorridorArcVfx>();
        }

        private void ReleaseCorridorArcVfx()
        {
            if (corridorArcVfx != null)
            {
                corridorArcVfx.StopAndClear();
                Destroy(corridorArcVfx.gameObject);
                corridorArcVfx = null;
            }
        }

        // =========================================================================
        // 5-BONE SKINNED TURNING PAGE, PHYSICAL DESK PEN & 3D GLASS HAND
        // =========================================================================
        private void CachePageBoneRestPoses()
        {
            if (pageBonesRestCached) return;
            var bones = scene?.An01TurningPageBones;
            if (bones == null || bones.Length < 2) return;

            Transform pagePivot = scene.An01TurningPage;
            bool wasActive = pagePivot != null && pagePivot.gameObject.activeSelf;
            if (pagePivot != null && !wasActive) pagePivot.gameObject.SetActive(true);

            savedPageBoneRots = new Quaternion[bones.Length];
            pageBoneLocalLiftAxes = new Vector3[bones.Length];

            Vector3 pageDir = (bones[bones.Length - 1].position - bones[0].position).normalized;
            if (pageDir.sqrMagnitude < 0.001f) pageDir = Vector3.right;
            Vector3 liftAxisWorld = Vector3.Cross(pageDir, Vector3.up).normalized;
            if (liftAxisWorld.sqrMagnitude < 0.001f) liftAxisWorld = Vector3.forward;
            // Runtime geometric sign invariant: positive angle ALWAYS lifts the page UPWARD (+Y) over the spine!
            if (Vector3.Dot(Quaternion.AngleAxis(15f, liftAxisWorld) * pageDir, Vector3.up) < 0f)
                liftAxisWorld = -liftAxisWorld;

            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == null) continue;
                savedPageBoneRots[i] = bones[i].localRotation;
                Transform parentSpace = bones[i].parent != null ? bones[i].parent : pagePivot;
                pageBoneLocalLiftAxes[i] = parentSpace != null
                    ? parentSpace.InverseTransformDirection(liftAxisWorld).normalized
                    : Vector3.forward;
            }
            if (pagePivot != null && !wasActive) pagePivot.gameObject.SetActive(false);
            pageBonesRestCached = true;
        }

        private void SetTurningPageBent(bool visible, float angleDeg, bool reverse = false, float flutterTime = 0f)
        {
            Transform page = scene?.An01TurningPage;
            if (page == null)
            {
                turningPageOwned = false;
                return;
            }
            turningPageOwned = visible;
            if (page.gameObject.activeSelf != visible)
                page.gameObject.SetActive(visible);

            var bones = scene.An01TurningPageBones;
            if (bones != null && bones.Length >= 5)
            {
                CachePageBoneRestPoses();
                if (!visible)
                {
                    for (int i = 0; i < bones.Length && savedPageBoneRots != null && i < savedPageBoneRots.Length; i++)
                        if (bones[i] != null) bones[i].localRotation = savedPageBoneRots[i];
                    return;
                }

                float clamped = Mathf.Clamp(angleDeg, 0f, 176f);
                float p = clamped / 176f;
                float env = Mathf.Sin(p * Mathf.PI); // 0 at rest & flat, peaks mid-air
                float sWave = Mathf.Sin(p * Mathf.PI * 2f) * (reverse ? -1f : 1f);
                float dragSign = reverse ? 1f : -1f;
                float flutter = Mathf.Sin(flutterTime * 11.5f) * 3.8f * env;

                // Physical S-curve distribution across the 5 paper segments:
                // Spine leads smoothly while outer paper curls backward against air resistance then unfurls flat!
                float[] segAngles =
                {
                    clamped,
                    dragSign * 13.5f * env + 4.0f * sWave,
                    dragSign * 17.0f * env + 6.5f * sWave,
                    dragSign * 11.0f * env - 5.5f * sWave,
                    dragSign * 5.5f * env - 7.5f * sWave + flutter
                };

                for (int i = 0; i < 5; i++)
                {
                    if (bones[i] == null || savedPageBoneRots == null || i >= savedPageBoneRots.Length) continue;
                    bones[i].localRotation = Quaternion.AngleAxis(segAngles[i], pageBoneLocalLiftAxes[i]) * savedPageBoneRots[i];
                }
            }
            else if (visible)
            {
                page.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp(angleDeg, 0f, 176f));
            }
        }

        private void SaveDeskPenPose()
        {
            if (deskPenSaved || scene?.ReceptionDeskPen == null) return;
            deskPenSaved = true;
            savedDeskPenPos = scene.ReceptionDeskPen.localPosition;
            savedDeskPenRot = scene.ReceptionDeskPen.localRotation;
        }

        private void UpdateDeskPenRoll(float progress01)
        {
            var pen = scene?.ReceptionDeskPen;
            if (pen == null || !deskPenSaved) return;
            float p = Smooth(progress01);
            // Roll the ballpoint pen smoothly off the arched right page (+X toward visitor edge, -Y onto tabletop!)
            float dropY = Mathf.Pow(p, 1.55f) * -0.022f;
            float bounce = progress01 > 0.72f
                ? Mathf.Abs(Mathf.Sin((progress01 - 0.72f) * 28f)) * 0.0032f * (1f - progress01)
                : 0f;
            Vector3 offset = new(p * 0.145f, dropY + bounce, -p * 0.055f);
            pen.localPosition = savedDeskPenPos + offset;
            // Spin naturally around the pen barrel axis as it rolls off!
            pen.localRotation = savedDeskPenRot * Quaternion.Euler(p * 340f, p * 14f, -p * 8f);
        }

        private void RestoreDeskPenPose()
        {
            if (!deskPenSaved) return;
            deskPenSaved = false;
            if (scene?.ReceptionDeskPen != null)
            {
                scene.ReceptionDeskPen.localPosition = savedDeskPenPos;
                scene.ReceptionDeskPen.localRotation = savedDeskPenRot;
            }
        }

        private void Save3DGlassHandState()
        {
            if (glassHandSaved || scene?.An01GlassHand == null) return;
            glassHandSaved = true;
            savedGlassHandPos = scene.An01GlassHand.localPosition;
            savedGlassHandRot = scene.An01GlassHand.localRotation;
            savedGlassHandActive = scene.An01GlassHand.gameObject.activeSelf;
        }

        private void Stage3DGlassHand(bool visible, float pressProgress, float slideProgress)
        {
            var hand = scene?.An01GlassHand;
            if (hand == null) return;
            if (!glassHandSaved) Save3DGlassHandState();
            if (hand.gameObject.activeSelf != visible)
                hand.gameObject.SetActive(visible);
            if (!visible) return;
            // Slam 6cm forward onto inner glass face, then slide 13cm downward leaving 5 wet condensation trails!
            float depthOffset = Mathf.Lerp(-0.07f, 0.0f, Smooth(pressProgress));
            float slideDown = -0.13f * Smooth(slideProgress);
            hand.localPosition = savedGlassHandPos + new Vector3(depthOffset, slideDown, 0f);
            hand.localRotation = savedGlassHandRot * Quaternion.Euler(0f, 0f, Mathf.Lerp(2.5f, -3.5f, slideProgress));
        }

        private void Hide3DGlassHand()
        {
            if (scene?.An01GlassHand != null && scene.An01GlassHand.gameObject.activeSelf)
                scene.An01GlassHand.gameObject.SetActive(false);
        }

        private void Restore3DGlassHandState()
        {
            if (!glassHandSaved) return;
            glassHandSaved = false;
            if (scene?.An01GlassHand != null)
            {
                scene.An01GlassHand.localPosition = savedGlassHandPos;
                scene.An01GlassHand.localRotation = savedGlassHandRot;
                scene.An01GlassHand.gameObject.SetActive(savedGlassHandActive);
            }
        }

        // =========================================================================
        // DIALOGUE, SFX CLOSED CAPTIONS, CHARACTERS & LIGHTING HELPERS
        // =========================================================================
        private void SfxCaption(VisitSettings options, string shortSfxTag, float duration)
        {
            // A3 Policy: ZERO narrator spoilers; brief pure-sound captions shown ONLY when Accessibility sfxCaptions == true!
            if (options != null && options.sfxCaptions)
                ui?.Caption(shortSfxTag, duration, essential: false, aboveModal: true);
        }

        private IEnumerator SpeakLanCutsceneLine34(
            string lineId, VisitSettings options, Vector3 eyePos, Vector3 lookTarget,
            float fovStart, float fovEnd, float maxWaitSeconds, bool onMidlineReturnEyeLock = false)
        {
            if (lineLookup == null || voice == null || scene?.LanActor == null || scene?.LanVoiceAnchor == null) yield break;
            var (speaker, text) = lineLookup(lineId);
            if (string.IsNullOrWhiteSpace(text)) yield break;

            // Lock exact wait window & subtitle duration to the real VO AudioClip length (prevents early cutoff & capture desync!)
            float clipLen = voice.GetClipLength(lineId);
            float waitCap = clipLen > 0.1f ? Mathf.Max(clipLen + 0.50f, 1.85f) : maxWaitSeconds;

            bool finished = false;
            voice.Speak(lineId, speaker, text, scene.LanVoiceAnchor, scene.LanActor, onComplete: _ => finished = true,
                suppressHudCaption: true);
            string displayLine = string.IsNullOrWhiteSpace(speaker) ? text : $"{speaker}: {text}";
            if (options == null || options.captions)
                ui?.Caption(displayLine, waitCap + 1.2f, essential: true, aboveModal: true);

            Quaternion rot = LookRot(eyePos, lookTarget);
            float elapsed = 0f;
            bool returnedEyeLock = false;
            while (!finished && !skipRequested && elapsed < waitCap)
            {
                elapsed += CinemaDt();
                // Mid-line eye-contact return on CH01-D05: after gesturing toward BOARD, Lan brings her gaze
                // calmly back onto Minh with quiet sorrow/concern for the haunting silent beat before she vanishes!
                if (onMidlineReturnEyeLock && !returnedEyeLock && elapsed >= 1.48f)
                {
                    returnedEyeLock = true;
                    if (scene?.LanActor != null)
                    {
                        scene.LanActor.TriggerMicroBlink();
                        scene.LanActor.GazeYawBias = -1.0f;
                        scene.LanActor.GazePitchBias = 0.0f;
                        scene.LanActor.SetExpression(0.06f, 0.28f, 0.18f);
                        scene.LanActor.SetMicroExpression(browDown: 0.16f, eyeWide: 0.02f, eyeSquint: 0.14f);
                        scene.LanActor.PlayAction("Lan_ReceptionListen", 0.48f, restart: false);
                    }
                }
                float k = Smooth(Mathf.Clamp01(elapsed / Mathf.Max(0.4f, waitCap)));
                UpdateVcamPose(vcamB, eyePos, rot, Mathf.Lerp(fovStart, fovEnd, k));
                yield return null;
            }
            if (skipRequested) voice.StopCurrent();
            ui?.ClearCaption(displayLine);
        }

        private void StageLanWritingAtDesk()
        {
            var lan = scene?.LanActor;
            if (lan == null) return;
            var mark = scene.LanDeskPoint;
            if (mark != null)
                lan.transform.SetPositionAndRotation(mark.position, mark.rotation);
            lan.gameObject.SetActive(true);
            lan.SetHeldClipboardVisible(false);
            if (lan.receptionPen != null) lan.receptionPen.SetActive(true);
            lan.LookTarget = null;
            lan.GazeYawBias = lan.GazePitchBias = 0f;
            lan.SetExpression(0.06f, 0.14f, 0.04f);
            lan.SetMicroExpression(browDown: 0.20f, eyeWide: 0.0f, eyeSquint: 0.08f);
            lan.PlayAction("Lan_ReceptionWrite", 0.05f, restart: true);
        }

        private void StageAnCorridorSilhouette(bool visible, float alpha, Vector3? customPos = null)
        {
            var an = scene?.AnActor;
            if (an == null) return;
            if (!anSilhouetteSaved)
            {
                anSilhouetteSaved = true;
                savedAnPos = an.transform.position;
                savedAnRot = an.transform.rotation;
                savedAnActive = an.gameObject.activeSelf;
                savedAnAlpha = an.ApparitionAlpha;
            }
            if (!visible)
            {
                an.SetApparitionAlpha(0f);
                an.gameObject.SetActive(false);
                return;
            }
            Vector3 pos = customPos ?? new Vector3(4.24f, 0.015f, 8.85f);
            an.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
            if (!an.gameObject.activeSelf)
            {
                an.gameObject.SetActive(true);
                an.PlayAction("An_IdleLook", 0.02f, restart: true);
            }
            an.LookTarget = player?.Eye != null ? player.Eye.transform : null;
            an.SetApparitionAlpha(alpha);
        }

        private void RestoreAnCorridorSilhouette()
        {
            if (!anSilhouetteSaved) return;
            anSilhouetteSaved = false;
            var an = scene?.AnActor;
            if (an == null) return;
            an.LookTarget = null;
            an.SetApparitionAlpha(savedAnAlpha);
            an.transform.SetPositionAndRotation(savedAnPos, savedAnRot);
            an.gameObject.SetActive(savedAnActive);
        }

        private void StageGatekeeperDoorSilhouette(bool visible, float leanProgress = 0f)
        {
            var gk = scene?.GatekeeperActor;
            if (gk == null) return;
            if (!gkSilhouetteSaved)
            {
                gkSilhouetteSaved = true;
                savedGkPos = gk.transform.position;
                savedGkRot = gk.transform.rotation;
                savedGkActive = gk.gameObject.activeSelf;
                disabledGkColliders = gk.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < disabledGkColliders.Length; i++)
                    if (disabledGkColliders[i] != null) disabledGkColliders[i].enabled = false;
            }
            if (!visible)
            {
                gk.gameObject.SetActive(false);
                return;
            }
            float x = Mathf.Lerp(-1.58f, -1.44f, Mathf.Clamp01(leanProgress));
            gk.transform.SetPositionAndRotation(new Vector3(x, 0.015f, -3.24f), Quaternion.Euler(0f, 90f, 0f));
            if (!gk.gameObject.activeSelf)
            {
                gk.gameObject.SetActive(true);
                gk.PlayAction("GK_IdleStill", 0.02f, restart: true);
            }
        }

        private void RestoreGatekeeperDoorSilhouette()
        {
            if (!gkSilhouetteSaved) return;
            gkSilhouetteSaved = false;
            var gk = scene?.GatekeeperActor;
            if (gk == null) return;
            gk.transform.SetPositionAndRotation(savedGkPos, savedGkRot);
            gk.gameObject.SetActive(savedGkActive);
            if (disabledGkColliders != null)
            {
                for (int i = 0; i < disabledGkColliders.Length; i++)
                    if (disabledGkColliders[i] != null) disabledGkColliders[i].enabled = true;
                disabledGkColliders = null;
            }
        }

        private void EnsureCorridorWaveLights()
        {
            Vector3[] spots =
            {
                new(4.02f, 3.25f, 13.80f),
                new(4.02f, 3.25f, 10.60f),
                new(4.02f, 3.25f, 6.35f),
            };
            for (int i = 0; i < corridorWaveLights.Length; i++)
            {
                if (corridorWaveLights[i] != null) continue;
                var go = new GameObject("AN01_CorridorWaveLight_" + i);
                go.transform.position = spots[i];
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.70f, 0.90f, 0.85f);
                l.range = 6.2f;
                l.intensity = 0f;
                l.shadows = LightShadows.None;
                corridorWaveLights[i] = l;
            }
        }

        private void SetCorridorWaveLightIntensities(float farInt, float midInt, float nearInt)
        {
            if (corridorWaveLights[0] != null) corridorWaveLights[0].intensity = farInt;
            if (corridorWaveLights[1] != null) corridorWaveLights[1].intensity = midInt;
            if (corridorWaveLights[2] != null) corridorWaveLights[2].intensity = nearInt;
        }

        private void ClearCorridorWaveLights()
        {
            for (int i = 0; i < corridorWaveLights.Length; i++)
            {
                if (corridorWaveLights[i] != null)
                {
                    Destroy(corridorWaveLights[i].gameObject);
                    corridorWaveLights[i] = null;
                }
            }
        }

        private void EnsureCinemaKeyLight(LightType type, Vector3 pos, Vector3 aimTarget, Color color, float intensity, float range, float spotAngle, bool castSoftShadows = false)
        {
            if (cinemaKeyLight == null)
            {
                var go = new GameObject("AN01_CinemaKeyLight");
                cinemaKeyLight = go.AddComponent<Light>();
            }
            cinemaKeyLight.shadows = castSoftShadows ? LightShadows.Soft : LightShadows.None;
            if (castSoftShadows)
            {
                cinemaKeyLight.shadowStrength = 0.86f;
                cinemaKeyLight.shadowBias = 0.015f;
                cinemaKeyLight.shadowNormalBias = 0.12f;
            }
            cinemaKeyLight.type = type;
            cinemaKeyLight.transform.position = pos;
            if (type == LightType.Spot)
            {
                cinemaKeyLight.transform.rotation = LookRot(pos, aimTarget);
                cinemaKeyLight.spotAngle = spotAngle;
                cinemaKeyLight.innerSpotAngle = spotAngle * 0.42f;
            }
            cinemaKeyLight.color = color;
            cinemaKeyLight.intensity = intensity;
            cinemaKeyLight.range = range;
        }

        private void ClearCinemaKeyLight()
        {
            if (cinemaKeyLight != null)
            {
                Destroy(cinemaKeyLight.gameObject);
                cinemaKeyLight = null;
            }
        }

        private void CacheCorridorBandLights()
        {
            if (cachedCorridorLights.Count > 0) return;
            var reds = scene?.EmergencyRedLights;
            var all = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var l = all[i];
                if (l == null || l.type == LightType.Directional) continue;
                if (l == cinemaKeyLight || l == backstageShadowLight) continue;
                bool isRed = false;
                if (reds != null)
                {
                    for (int r = 0; r < reds.Length; r++)
                        if (reds[r] == l) { isRed = true; break; }
                }
                if (isRed) continue;
                Vector3 p = l.transform.position;
                if (p.x >= -1.5f && p.x <= 6.8f && p.z >= -0.6f && p.z <= 18.5f && p.y >= 1.2f)
                {
                    int band = p.z >= 11.5f ? 0 : p.z >= 4.5f ? 1 : 2;
                    cachedCorridorLights.Add((l, l.intensity, band));
                }
            }
        }

        private void ApplyCorridorBandLightMultipliers(float farM, float midM, float nearM)
        {
            for (int i = 0; i < cachedCorridorLights.Count; i++)
            {
                var entry = cachedCorridorLights[i];
                if (entry.light == null) continue;
                float m = entry.band == 0 ? farM : entry.band == 1 ? midM : nearM;
                entry.light.intensity = entry.baseIntensity * m;
            }
        }

        private void RestoreCorridorBandLights()
        {
            for (int i = 0; i < cachedCorridorLights.Count; i++)
            {
                var entry = cachedCorridorLights[i];
                if (entry.light != null) entry.light.intensity = entry.baseIntensity;
            }
            cachedCorridorLights.Clear();
        }

        private void SetReportAtmosphereMood(float ambientScale, float exposureDelta)
        {
            if (!ambientSaved)
            {
                ambientSaved = true;
                savedAmbientIntensity = RenderSettings.ambientIntensity;
            }
            RenderSettings.ambientIntensity = savedAmbientIntensity * ambientScale;

            var vol = scene?.reportGrade;
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
            {
                if (!reportExposureSaved)
                {
                    reportExposureSaved = true;
                    savedReportExposure = ca.postExposure.value;
                }
                ca.postExposure.Override(savedReportExposure + exposureDelta);
            }
        }

        private void SetReportBlackoutExposure(float darkness01, float arcFlashBoost = 0f)
        {
            float d = Mathf.Clamp01(darkness01);
            if (!ambientSaved)
            {
                ambientSaved = true;
                savedAmbientIntensity = RenderSettings.ambientIntensity;
            }
            RenderSettings.ambientIntensity = Mathf.Lerp(savedAmbientIntensity, savedAmbientIntensity * 0.14f, d);

            var vol = scene?.reportGrade;
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
            {
                if (!reportExposureSaved)
                {
                    reportExposureSaved = true;
                    savedReportExposure = ca.postExposure.value;
                }
                ca.postExposure.Override(Mathf.Lerp(savedReportExposure, savedReportExposure - 2.25f, d) + arcFlashBoost);
            }
        }

        private void RestoreReportBlackoutExposure()
        {
            if (ambientSaved)
            {
                ambientSaved = false;
                RenderSettings.ambientIntensity = savedAmbientIntensity;
            }
            if (reportExposureSaved)
            {
                reportExposureSaved = false;
                var vol = scene?.reportGrade;
                if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
                    ca.postExposure.Override(savedReportExposure);
            }
        }

        private void SetRealExposureDelta(float deltaEv)
        {
            var vol = scene?.realGrade;
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
            {
                if (!realExposureSaved)
                {
                    realExposureSaved = true;
                    savedRealExposure = ca.postExposure.value;
                }
                ca.postExposure.Override(savedRealExposure + deltaEv);
            }
        }

        private void RestoreRealExposureDelta()
        {
            if (!realExposureSaved) return;
            realExposureSaved = false;
            var vol = scene?.realGrade;
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ColorAdjustments>(out var ca))
                ca.postExposure.Override(savedRealExposure);
        }

        private void EnsureBackstageShadowLight(Vector3 pos, Color color, float intensity)
        {
            if (backstageShadowLight == null)
            {
                var go = new GameObject("AN01_BackstageShadowLight");
                backstageShadowLight = go.AddComponent<Light>();
                backstageShadowLight.type = LightType.Point;
                backstageShadowLight.range = 6.0f;
                backstageShadowLight.shadows = LightShadows.None;
            }
            backstageShadowLight.transform.position = pos;
            backstageShadowLight.color = color;
            backstageShadowLight.intensity = intensity;
        }

        private void ClearBackstageShadowLight()
        {
            if (backstageShadowLight != null)
            {
                Destroy(backstageShadowLight.gameObject);
                backstageShadowLight = null;
            }
        }

        private void SaveHandsetPose()
        {
            if (handsetSaved || scene?.ReceptionHandset == null) return;
            handsetSaved = true;
            savedHandsetPos = scene.ReceptionHandset.localPosition;
            savedHandsetRot = scene.ReceptionHandset.localRotation;
        }

        private void RestoreHandsetPose()
        {
            if (!handsetSaved) return;
            handsetSaved = false;
            if (scene?.ReceptionHandset != null)
            {
                scene.ReceptionHandset.localPosition = savedHandsetPos;
                scene.ReceptionHandset.localRotation = savedHandsetRot;
            }
        }

        private void SaveClockHandsState()
        {
            if (clockHandsSaved || scene?.clockHandsR == null) return;
            clockHandsSaved = true;
            savedClockRPos = scene.clockHandsR.transform.localPosition;
            savedClockRRot = scene.clockHandsR.transform.localRotation;
            savedClockRActive = scene.clockHandsR.activeSelf;
            savedClockBActive = scene.clockHandsB != null && scene.clockHandsB.activeSelf;
        }

        private void RestoreClockHandsState()
        {
            if (!clockHandsSaved) return;
            clockHandsSaved = false;
            if (scene?.clockHandsR != null)
            {
                scene.clockHandsR.transform.localPosition = savedClockRPos;
                scene.clockHandsR.transform.localRotation = savedClockRRot;
                scene.clockHandsR.SetActive(savedClockRActive);
            }
            if (scene?.clockHandsB != null)
                scene.clockHandsB.SetActive(savedClockBActive);
        }

        private void SaveEmergencyRedLights()
        {
            var reds = scene?.EmergencyRedLights;
            if (reds == null || reds.Length == 0) return;
            savedEmergencyRedIntensities = new float[reds.Length];
            for (int i = 0; i < reds.Length; i++)
                savedEmergencyRedIntensities[i] = reds[i] != null ? reds[i].intensity : 0f;
        }

        private void ScaleEmergencyRedLights(float scale)
        {
            var reds = scene?.EmergencyRedLights;
            if (reds == null || savedEmergencyRedIntensities == null) return;
            for (int i = 0; i < reds.Length && i < savedEmergencyRedIntensities.Length; i++)
                if (reds[i] != null) reds[i].intensity = savedEmergencyRedIntensities[i] * scale;
        }

        private void RestoreEmergencyRedLights()
        {
            var reds = scene?.EmergencyRedLights;
            if (reds != null && savedEmergencyRedIntensities != null)
            {
                for (int i = 0; i < reds.Length && i < savedEmergencyRedIntensities.Length; i++)
                    if (reds[i] != null) reds[i].intensity = savedEmergencyRedIntensities[i];
            }
            savedEmergencyRedIntensities = null;
        }

        private IEnumerator ExecuteAtomicCommit(Func<Task<CommitResult>> applyAsync, Action<CommitResult> setOutcome)
        {
            bool prevSmooth = scene != null && scene.smoothPresentation;
            if (scene != null) scene.smoothPresentation = false;
            Task<CommitResult> task = applyAsync();
            while (!task.IsCompleted) yield return null;
            CommitResult outcome = task.IsFaulted ? CommitResult.SaveUnavailable : task.GetAwaiter().GetResult();
            if (task.IsFaulted) Debug.LogException(task.Exception);
            if (scene != null) scene.smoothPresentation = prevSmooth;
            setOutcome(outcome);
        }

        private void SoftenSavedPitchForHorizon(float minPitch, float maxPitch)
        {
            if (!hasSavedCameraPose) return;
            float clampedPitch = Mathf.Clamp(savedCameraPose.Pitch, minPitch, maxPitch);
            savedCameraPose.Pitch = clampedPitch;
            savedCameraPose.WorldRotation = savedCameraPose.BodyRotation * Quaternion.Euler(clampedPitch, 0f, 0f);
        }

        private IEnumerator BlendBackToPlayerViaCinemachine(float duration, float baseFov)
        {
            if (player == null || player.Eye == null || !hasSavedCameraPose || vcamPlayerAnchor == null) yield break;
            SetActiveVcam(vcamPlayerAnchor, savedCameraPose.WorldPosition, savedCameraPose.WorldRotation, baseFov,
                blendSec: duration, noiseAmp: 0f, noiseFreq: 0f);
            for (float t = 0f; t < duration && !skipRequested; t += CinemaDt())
                yield return null;
        }

        private IEnumerator BlinkCutToPlayerViaCinemachine(Color veilColor, float blinkDur, float settleDur, float baseFov)
        {
            if (player == null || player.Eye == null || !hasSavedCameraPose || vcamPlayerAnchor == null) yield break;
            for (float t = 0f; t < blinkDur && !skipRequested; t += CinemaDt())
            {
                ui?.Fade(Smooth(t / blinkDur) * 0.94f, veilColor);
                yield return null;
            }
            Vector3 toPos = savedCameraPose.WorldPosition;
            Quaternion toRot = savedCameraPose.WorldRotation;
            Vector3 startPos = toPos + (toRot * Vector3.forward) * 0.12f;
            SetActiveVcam(vcamPlayerAnchor, startPos, toRot, baseFov - 3.5f, blendSec: 0f, noiseAmp: 0f, noiseFreq: 0f);
            for (float t = 0f; t < settleDur && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / settleDur);
                float veil = t < blinkDur * 1.4f ? (1f - Smooth(t / (blinkDur * 1.4f))) * 0.94f : 0f;
                ui?.Fade(veil, veilColor);
                UpdateVcamPose(vcamPlayerAnchor, Vector3.Lerp(startPos, toPos, k), toRot, Mathf.Lerp(baseFov - 3.5f, baseFov, k));
                yield return null;
            }
            ui?.Fade(0f);
        }

        private void ForceReleaseAllOverrides()
        {
            ReleaseCinemachineRig();
            ReleaseCorridorArcVfx();
            ResetGlobalShaders();
            RestoreDeskPenPose();
            Restore3DGlassHandState();
            RestoreHandsetPose();
            RestoreClockHandsState();
            RestoreAnCorridorSilhouette();
            RestoreGatekeeperDoorSilhouette();
            RestoreEmergencyRedLights();
            RestoreReportBlackoutExposure();
            RestoreRealExposureDelta();
            RestoreCorridorBandLights();
            ClearCorridorWaveLights();
            ClearBackstageShadowLight();
            ClearCinemaKeyLight();
            if (outerGateAnimOwned && scene?.outerGate != null)
            {
                scene.outerGate.Set(scene.outerGate.isOpen);
                outerGateAnimOwned = false;
            }
            scene?.motion?.ClearAnchorOverrides();
            scene?.atmosphere?.ClearExteriorRainOverride();
            scene?.atmosphere?.StopActiveTransitionCues();
            scene?.B08Echo?.ClearExternalDissolve();
            if (lanDirector != null)
            {
                lanDirector.SuppressAmbientPenLoop = false;
                lanDirector.ExternalCutsceneOverride = false;
            }
            voice?.SetLanMotif(false);
            SetTurningPageBent(false, 0f);
            ApplyBokehDof(false, 2f, scene?.realGrade);
            ApplyBokehDof(false, 2f, scene?.reportGrade);
            var caR = GetVolumeCA(scene?.realGrade);
            if (caR != null) caR.intensity.value = 0.06f;
            var caB = GetVolumeCA(scene?.reportGrade);
            if (caB != null) caB.intensity.value = 0.03f;
            RestoreLoc02LightBaselines();
            ui?.Fade(0f);
            ui?.SetCinematicOverlay(false, false);

            if (torchOwned)
            {
                if (player != null)
                {
                    player.TorchSuppressed = savedTorchSuppressed;
                    // For Act 3 corridor handoff in dark R, keep player's torch ON if it was engaged for dark corridor;
                    // for Act 1/2 restore exact prior toggle.
                    if (ActiveKind != AnchorTransitionKind.An01HandoffCh02_T10)
                        player.SetTorchEnabled(savedTorchOn);
                }
                torchOwned = false;
            }

            if (cameraOwned)
            {
                if (overrideHandoffLook && player != null)
                {
                    player.ApplyHandoffLook(handoffLookTarget, handoffFov);
                    overrideHandoffLook = false;
                    hasSavedCameraPose = false;
                }
                else if (hasSavedCameraPose && player != null)
                {
                    player.RestoreCameraPose(savedCameraPose);
                    hasSavedCameraPose = false;
                }
                else if (player != null)
                {
                    player.ExternalCameraControl = false;
                }
                cameraOwned = false;
            }
        }

        private void SetGlassOverride(float weight, float soil, float dust)
        {
            if (weight > 0.001f) shaderOverridesActive = true;
            Shader.SetGlobalFloat(IdGlassOverrideWeight, Mathf.Clamp01(weight));
            Shader.SetGlobalFloat(IdGlassSoilTarget, Mathf.Clamp01(soil));
            Shader.SetGlobalFloat(IdGlassDustTarget, Mathf.Clamp01(dust));
        }

        private void SetGlassFrostAndHand(float frost, float handprint, float slide = 0f, float mist = 0f, float refractionOn = 1f)
        {
            if (frost > 0.001f || handprint > 0.001f || slide > 0.001f || mist > 0.001f) shaderOverridesActive = true;
            Shader.SetGlobalFloat(IdGlassFrost, Mathf.Clamp01(frost));
            Shader.SetGlobalFloat(IdGlassHandprint, Mathf.Clamp01(handprint));
            Shader.SetGlobalFloat(IdGlassHandSlide, Mathf.Clamp01(slide));
            Shader.SetGlobalFloat(IdGlassMist, Mathf.Clamp01(mist));
            Shader.SetGlobalFloat(IdGlassRefractionOn, Mathf.Clamp01(refractionOn));
        }

        private void SetAnchorVignette(float vignette, float pulse, Color tint)
        {
            if (vignette > 0.001f || pulse > 0.001f) shaderOverridesActive = true;
            Shader.SetGlobalFloat(IdAnchorVignette, Mathf.Clamp01(vignette));
            Shader.SetGlobalFloat(IdAnchorPulse, Mathf.Clamp01(pulse));
            Shader.SetGlobalVector(IdAnchorTint, new Vector4(tint.r, tint.g, tint.b, 1f));
        }

        private void ResetGlobalShaders()
        {
            shaderOverridesActive = false;
            Shader.SetGlobalFloat(IdGlassOverrideWeight, 0f);
            Shader.SetGlobalFloat(IdGlassSoilTarget, 0f);
            Shader.SetGlobalFloat(IdGlassDustTarget, 0f);
            Shader.SetGlobalFloat(IdGlassFrost, 0f);
            Shader.SetGlobalFloat(IdGlassHandprint, 0f);
            Shader.SetGlobalFloat(IdGlassHandSlide, 0f);
            Shader.SetGlobalFloat(IdGlassMist, 0f);
            Shader.SetGlobalFloat(IdGlassRefractionOn, 0f);
            Shader.SetGlobalFloat(IdAnchorVignette, 0f);
            Shader.SetGlobalFloat(IdAnchorPulse, 0f);
            Shader.SetGlobalVector(IdAnchorTint, Vector4.zero);
            Shader.SetGlobalFloat(IdB02Mist, 0f);
            Shader.SetGlobalVector(IdB02GlassPos, Vector4.zero);
        }

        private void ApplyBokehDof(bool active, float focusDist, Volume vol, float focalLength = 48f, float aperture = 2.4f)
        {
            if (vol == null || vol.sharedProfile == null) return;
            if (!vol.sharedProfile.TryGet<DepthOfField>(out var dof)) return;
            if (!active || QualitySettings.names[QualitySettings.GetQualityLevel()] != "High")
            {
                dof.active = false;
                dofOwned = false;
                return;
            }
            dof.active = true;
            dofOwned = true;
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(Mathf.Clamp(focusDist, 0.42f, 12.0f));
            dof.focalLength.Override(focalLength);
            dof.aperture.Override(aperture);
        }

        private static ChromaticAberration GetVolumeCA(Volume vol)
        {
            if (vol != null && vol.sharedProfile != null && vol.sharedProfile.TryGet<ChromaticAberration>(out var ca))
                return ca;
            return null;
        }

        private void EnsureLoc02LightsCached()
        {
            if (lightsCached && (deskLampR != null || deskLampB != null || entrySpillR != null)) return;
            lightsCached = true;
            var allLights = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allLights.Length; i++)
            {
                var l = allLights[i];
                if (l == null) continue;
                switch (l.name)
                {
                    case "Reception desk lamp warm glow": deskLampR = l; break;
                    case "Reception desk lamp active B": deskLampB = l; break;
                    case "Reception entry monsoon spill R": entrySpillR = l; break;
                    case "Reception GI bounce B": receptionBounceB = l; break;
                    case "Reception counter front fill B": receptionFrontFillB = l; break;
                    case "Reception glass silhouette backlight": glassSilBacklight = l; break;
                }
            }
        }

        private void CaptureLightBaselines()
        {
            if (deskLampR != null) baseDeskLampR = deskLampR.intensity;
            if (deskLampB != null) baseDeskLampB = deskLampB.intensity;
            if (entrySpillR != null) baseEntrySpillR = entrySpillR.intensity;
            if (receptionBounceB != null) baseReceptionBounceB = receptionBounceB.intensity;
            if (receptionFrontFillB != null) baseReceptionFrontFillB = receptionFrontFillB.intensity;
            if (glassSilBacklight != null) baseGlassSilBacklight = glassSilBacklight.intensity;
        }

        private void RestoreLoc02LightBaselines()
        {
            if (deskLampR != null) deskLampR.intensity = baseDeskLampR;
            if (deskLampB != null) deskLampB.intensity = baseDeskLampB;
            if (entrySpillR != null) entrySpillR.intensity = baseEntrySpillR;
            if (receptionBounceB != null) receptionBounceB.intensity = baseReceptionBounceB;
            if (receptionFrontFillB != null) receptionFrontFillB.intensity = baseReceptionFrontFillB;
            if (glassSilBacklight != null) glassSilBacklight.intensity = baseGlassSilBacklight;
        }

        private IEnumerator WaitCinema(float seconds)
        {
            for (float t = 0f; t < seconds && !skipRequested; t += CinemaDt())
                yield return null;
        }

        private static float CinemaDt() => Time.captureFramerate > 0 ? Time.deltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(x));
        private static Quaternion LookRot(Vector3 from, Vector3 to) => Quaternion.LookRotation((to - from).normalized, Vector3.up);
    }
}
