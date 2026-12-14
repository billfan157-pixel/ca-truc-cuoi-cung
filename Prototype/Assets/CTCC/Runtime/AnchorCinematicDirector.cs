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
                "AN01", kind, 29.8f, 12.5f, 0.28f,
                new Color(0.022f, 0.040f, 0.038f, 1f),
                useTurningPage: false, useGlassDissolve: true, useTubeCascade: true, useEchoDissolve: false),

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
        private static readonly int IdEyelidClose = Shader.PropertyToID("_CtccEyelidClose");
        private static readonly int IdFirewallWarp = Shader.PropertyToID("_CtccFirewallWarp");

        // Key LOC02, LOC01 & North Corridor world anchors
        private static readonly Vector3 An01LedgerPos = new(1.61f, 1.16f, -3.40f);
        private static readonly Vector3 PhoneFallbackPos = new(1.59f, 1.21f, -2.96f);
        private static readonly Vector3 WallClockCenter = new(-0.99f, 2.74f, -3.26f);
        private static readonly Vector3 ReceptionTubePos = new(1.28f, 3.50f, -3.21f);
        private static readonly Vector3 NorthCorridorPos = new(4.02f, 2.20f, 12.50f);
        private static readonly Vector3 LanDeskAudioPos = new(0.83f, 1.15f, -3.24f);
        private static readonly Vector3 BackDoorAudioPos = new(-1.04f, 1.18f, -3.42f);
        private static readonly Vector3 BoardFallbackPos = new(2.12f, 1.133f, -2.90f);
        private static readonly Vector3 OuterGatePos = new(4.00f, 1.25f, -20.00f);

        // DEC-V48-AN01-AAA-01 Embodied One-Take Act 1 World Coordinates (verified 1080p pixel-audited framing!)
        private static readonly Vector3 Act1CounterFeet = new(2.66f, 0.015f, -3.26f);
        private static readonly Vector3 Act1LedgerHoldPos = new(2.33f, 1.335f, -3.26f);
        private static readonly Vector3 Act1LedgerDropPos = new(1.90f, 1.204f, -3.26f);
        private static readonly Vector3 Act1LeftBracePalm = new(2.14f, 1.152f, -3.49f);
        private static readonly Vector3 Act1RightBracePalm = new(2.14f, 1.152f, -3.03f);
        private static readonly Vector3 Act1ReadEye = new(2.68f, 1.60f, -3.26f);
        private static readonly Vector3 Act1BowedEye = new(2.58f, 1.46f, -3.26f);
        private static readonly Vector3 Act1BowedLook = new(2.04f, 1.155f, -3.26f);
        private static readonly Vector3 Act1BracedUpEye = new(2.58f, 1.60f, -3.14f);
        private static readonly Vector3 Act1BracedUpLook = new(0.41f, 1.62f, -3.32f);
        private static readonly Vector3 Act1BoardPanEye = new(2.56f, 1.46f, -3.02f);
        private static readonly Vector3 Act1DoorTwistEye = new(2.58f, 1.61f, -3.14f);
        private static readonly Vector3 Act1DoorTwistLook = new(0.10f, 1.56f, -3.34f);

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

        // DEC-V48-AN01-AAA-01 Embodied Act 1 Dual-Hand Rig, DutyLedger, DutyChair & S1 Back Door state
        private MinhCutsceneHandsController cutsceneHands;
        private bool ledgerSaved;
        private Vector3 savedLedgerPos;
        private Quaternion savedLedgerRot;
        private bool chairCanonicalCached;
        private Vector3 chairCanonicalPos;
        private Quaternion chairCanonicalRot;
        private bool chairRollbackPending;
        private bool backDoorSaved;
        private Quaternion savedBackDoorRot;
        private float backDoorSwingSign = 1f;

        // Cached LOC02 lights (restored atomically on end/rollback)
        private bool lightsCached;
        private Light deskLampR;
        private Light deskLampB;
        private Light entrySpillR;
        private Light receptionBounceB;
        private Light receptionFrontFillB;
        private Light glassSilBacklight;
        private float baseDeskLampR, baseDeskLampB, baseEntrySpillR, baseReceptionBounceB, baseReceptionFrontFillB, baseGlassSilBacklight;
        private Color baseDeskLampRColor = new(1f, 0.86f, 0.68f);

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
        public bool LastAct1UsedDualHands { get; private set; }
        public bool LastAct1SpokeAllFourLines { get; private set; }
        public bool LastAct1BackDoorClosed { get; private set; }
        public string LastCompletedKind { get; private set; } = "";

        public bool HasAnyActiveOverrides =>
            cinematicActive || cameraOwned || torchOwned || shaderOverridesActive || dofOwned || turningPageOwned ||
            deskPenSaved || glassHandSaved || outerGateAnimOwned ||
            ledgerSaved || chairRollbackPending || backDoorSaved ||
            (cutsceneHands != null && cutsceneHands.IsVisible) ||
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
            if (kind == AnchorTransitionKind.An01EnterB_T03)
            {
                LastAct1UsedDualHands = false;
                LastAct1SpokeAllFourLines = false;
                LastAct1BackDoorClosed = false;
            }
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
        // ACT 1: CH01-T03 — "ĐÊM 18 · CHẠM VẬT NEO" (DEC-V48-AN01-AAA-01)
        //   7-Phase Embodied First-Person One-Take (0 teleport, 0 fake black screen, 0 cheap jumpscares):
        //   Pha 1: Smooth step-in + dual 3D hands lift 2012 moldy DutyLedger under cold 6800K lamp
        //   Pha 2: AS-05 Firewall Onset (DoF blur, rain LPF vacuum, SFX-EEG, ink warp, 03:17 clock snap + transient mist handprint)
        //   Pha 3: Vertigo ledger drop + dual 3D CounterBrace on ceramic lip + 0.36s natural parabolic eyelid blink wrapping R->B CommitAsync
        //   Pha 4: Eyes flutter open -> rack-focus onto freshly overwritten 2005 wet-ink pages between braced palms under 3200K Chiaroscuro
        //   Pha 5: Raise head facing Lan across misty glass -> CH01-D03 -> CH01-D04 (Minh) -> 0.80s chilling unreactive silence w/ 03:17 clock -> CH01-D05 -> CH01-D07
        //   Pha 6: Smooth pan down to F101 BOARD + spatialized pen/chair/slippers/creak off-screen departure -> raise eyes to empty angled chair & S1 back door closing shut + latch!
        //   Pha 7: Seamless 0.65s Cinemachine FPS handoff facing empty booth & BOARD (0 idle cost)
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
            ResetDutyChairCanonical();
            SaveBackDoorState();
            SetBackDoorAngle(0f);

            // Mount embodied dual 3D hands (Right + true anatomically mirrored Left)
            EnsureCutsceneHands();
            LastAct1UsedDualHands = cutsceneHands != null && cutsceneHands.IsMounted;

            // Zero-teleport smooth step-in to counter edge stance if player triggered AN01 from AP02 / farther back
            Vector3 counterFeet = ResolveSafeCounterFeet(Act1CounterFeet);
            Vector3 startFeet = player != null ? player.Feet : counterFeet;
            Vector3 startEye = savedCameraPose.WorldPosition;
            Quaternion startRot = savedCameraPose.WorldRotation;
            float startFov = savedCameraPose.Fov > 20f ? savedCameraPose.Fov : baseFov;
            float stepDist = Vector2.Distance(new Vector2(startFeet.x, startFeet.z), new Vector2(counterFeet.x, counterFeet.z));

            // Update saved handoff pose to this exact counter-edge stance looking across empty counter & BOARD (ZERO teleport snap!)
            Vector3 handoffEyePos = counterFeet + Vector3.up * 1.62f;
            Quaternion handoffRot = LookRot(handoffEyePos, new Vector3(1.12f, 1.40f, -3.12f));
            Vector3 handoffEuler = handoffRot.eulerAngles;
            savedCameraPose = new FirstPerson.CameraPoseSnapshot
            {
                WorldPosition = handoffEyePos,
                WorldRotation = handoffRot,
                LocalPosition = Vector3.up * 1.62f,
                BodyRotation = Quaternion.Euler(0f, handoffEuler.y, 0f),
                Pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, handoffEuler.x), -86f, 86f),
                Fov = baseFov
            };

            SetActiveVcam(vcamA, startEye, startRot, startFov, blendSec: 0f, noiseAmp: 0.18f, noiseFreq: 0.36f);
            if (stepDist > 0.12f && !skipRequested)
            {
                float stepDur = Mathf.Clamp(stepDist / 2.35f, 0.28f, 0.62f);
                bool stepSfx1 = false, stepSfx2 = false;
                Quaternion readStartRot = LookRot(Act1ReadEye, An01LedgerPos);
                for (float t = 0f; t < stepDur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / stepDur);
                    Vector3 curFeet = Vector3.Lerp(startFeet, counterFeet, k);
                    MovePlayerFeetDirect(curFeet);
                    float bob = Mathf.Sin(k * Mathf.PI * 2f) * 0.016f * (1f - k * 0.35f);
                    Vector3 curEye = Vector3.Lerp(startEye, Act1ReadEye, k) + Vector3.up * bob;
                    Quaternion curRot = Quaternion.Slerp(startRot, readStartRot, k);
                    UpdateVcamPose(vcamA, curEye, curRot, Mathf.Lerp(startFov, 50f, k));
                    if (!stepSfx1 && k >= 0.25f)
                    {
                        stepSfx1 = true;
                        scene?.atmosphere?.From("slippers", curFeet, 0.22f);
                    }
                    if (!stepSfx2 && k >= 0.72f)
                    {
                        stepSfx2 = true;
                        scene?.atmosphere?.From("slippers", curFeet, 0.20f);
                    }
                    yield return null;
                }
                MovePlayerFeetDirect(counterFeet);
            }

            // ---------------------------------------------------------------------
            // PHA 1 (0.00 -> 3.20s, R · 2012): DUAL 3D HANDS LIFT MOLDY 2012 LEDGER UNDER COLD 6800K LAMP
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T03_P1_LEDGER_PICKUP");
            SaveDutyLedgerPose(out Vector3 restLedgerCenter, out Quaternion restLedgerWorldRot, out Vector3 ledgerPivotOffsetLocal, out float halfBookWidthZ);
            SaveDeskPenPose();

            // Cold 2012 abandoned night desk lamp wash (6800K pale fluorescent spill preserving weathered moldy paper patina!)
            if (deskLampR != null)
            {
                deskLampR.color = Color.Lerp(baseDeskLampRColor, new Color(0.66f, 0.84f, 0.96f), 0.72f);
                deskLampR.intensity = Mathf.Max(baseDeskLampR, 0.85f) * 1.18f;
            }
            EnsureCinemaKeyLight(LightType.Spot, new Vector3(2.42f, 2.02f, -3.52f), Act1LedgerHoldPos,
                new Color(0.68f, 0.85f, 0.96f), intensity: 1.38f, range: 3.4f, spotAngle: 48f, castSoftShadows: false);

            scene?.atmosphere?.From("an01LedgerPickup", restLedgerCenter, 0.88f);
            SetAnchorVignette(0.08f, 0f, new Color(0.018f, 0.032f, 0.038f, 1f));
            ApplyBokehDof(true, 0.42f, scene?.realGrade, focalLength: 42f, aperture: 2.8f);

            Vector3 p1CamStartEye = vcamA.transform.position;
            Quaternion p1CamStartRot = vcamA.transform.rotation;
            float p1CamStartFov = vcamA.Lens.FieldOfView;
            Vector3 pullThroughMid = new(2.06f, 1.24f, -3.32f);

            const float p1Dur = 3.15f;
            for (float t = 0f; t < p1Dur && !skipRequested; t += CinemaDt())
            {
                // 0.00 -> 1.15s: pull ledger forward through pass-through gap & tilt -42 deg up into reading pose
                float liftK = Smooth(Mathf.Clamp01(t / 1.15f));
                Vector3 ledgerCenter = liftK < 0.45f
                    ? Vector3.Lerp(restLedgerCenter, pullThroughMid, Smooth(liftK / 0.45f))
                    : Vector3.Lerp(pullThroughMid, Act1LedgerHoldPos, Smooth((liftK - 0.45f) / 0.55f));
                float tiltDeg = Mathf.Lerp(0f, -42f, liftK);
                Quaternion tiltWorldDelta = Quaternion.AngleAxis(tiltDeg, Vector3.forward);
                SetDutyLedgerWorldPose(ledgerCenter, tiltWorldDelta * restLedgerWorldRot, ledgerPivotOffsetLocal);

                // Gently drop DeskPen onto countertop as ledger leaves its rest spot so pen never floats in mid-air!
                if (scene?.ReceptionDeskPen != null && deskPenSaved)
                {
                    float penDrop = Smooth(Mathf.Clamp01(t / 0.35f));
                    scene.ReceptionDeskPen.localPosition = savedDeskPenPos + new Vector3(0.02f * penDrop, -0.024f * penDrop, 0.01f * penDrop);
                }

                float reachBlend = Mathf.Clamp01(t / 0.55f);
                cutsceneHands?.SetLedgerGrip(ledgerCenter, tiltWorldDelta, halfBookWidthZ, reachBlend, tremor01: 0.02f, time: t, reducedMotion: false);

                float camK = Smooth(Mathf.Clamp01(t / 1.10f));
                float readDrift = t > 1.15f ? Smooth((t - 1.15f) / 2.00f) : 0f;
                Vector3 curEye = Vector3.Lerp(p1CamStartEye, Act1ReadEye, camK) + new Vector3(-0.020f * readDrift, -0.008f * readDrift, 0f);
                Vector3 lookTarget = Vector3.Lerp(restLedgerCenter, Act1LedgerHoldPos + new Vector3(0.01f, -0.015f, 0f), camK);
                Quaternion curRot = Quaternion.Slerp(p1CamStartRot, LookRot(curEye, lookTarget), camK);
                float curFov = Mathf.Lerp(p1CamStartFov, 47.5f, camK) - readDrift * 1.8f;
                UpdateVcamPose(vcamA, curEye, curRot, curFov);
                ApplyBokehDof(true, Vector3.Distance(curEye, ledgerCenter), scene?.realGrade, focalLength: 42f, aperture: 2.8f);
                SetVcamNoise(perlinA, 0.22f, 0.38f);
                yield return null;
            }

            // ---------------------------------------------------------------------
            // PHA 2 (3.20 -> 7.40s): AS-05 FIREWALL ONSET (ORGANIC BLUR + LPF VACUUM + SFX-EEG + PERIPHERAL 03:17 & MIST HANDPRINT)
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P2_AS05_FIREWALL");
                SaveClockHandsState();
                scene?.atmosphere?.From("an01As05Firewall", Act1ReadEye, 0.94f);
                SfxCaption(options, "[Tiếng ù trầm · Mưa xa dần]", 2.4f);

                bool clockSnapped = false;
                const float p2Dur = 4.15f;
                Quaternion holdTiltDelta = Quaternion.AngleAxis(-42f, Vector3.forward);
                Vector3 baseReadEye = vcamA.transform.position;

                for (float t = 0f; t < p2Dur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / p2Dur);

                    // Rain sucked into low-pass vacuum (8500 -> 185 Hz, gain 1.0 -> 0.14)
                    scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(8500f, 185f, k), Mathf.Lerp(1f, 0.14f, k));

                    // Organic vision blur (DoF drifts out of focus from 0.42m -> 4.2m + subtle periphery darkening)
                    float blurK = Smooth(Mathf.Clamp01((t - 0.15f) / 3.20f));
                    ApplyBokehDof(true, Mathf.Lerp(0.42f, 4.20f, blurK), scene?.realGrade,
                        focalLength: Mathf.Lerp(42f, 64f, blurK), aperture: Mathf.Lerp(2.8f, 1.4f, blurK), blurAllStrength: blurK * 0.85f);
                    SetAnchorVignette(Mathf.Lerp(0.10f, 0.46f, blurK), blurK * 0.12f, new Color(0.016f, 0.028f, 0.034f, 1f));

                    // Organic slow non-strobe AS-05 ink warp on 2012 ledger pages + subtle hypotensive edge distortion
                    SetFirewallWarp(Mathf.Lerp(0f, 1.0f, Smooth(Mathf.Clamp01((t - 0.30f) / 2.80f))));

                    // Subtle involuntary peripheral glance upward past the top rim of the ledger (t = 1.40 -> 3.45s)
                    // NEVER teleports camera or hard-cuts away from Minh's embodied stance!
                    float glanceEnv = 0f;
                    if (t >= 1.40f && t <= 3.45f)
                        glanceEnv = Mathf.Sin(((t - 1.40f) / 2.05f) * Mathf.PI);

                    if (!clockSnapped && t >= 1.65f)
                    {
                        clockSnapped = true;
                        scene?.atmosphere?.From("an01ClockSnap", WallClockCenter, 0.78f);
                        if (scene?.clockHandsR != null) scene.clockHandsR.SetActive(false);
                        if (scene?.clockHandsB != null) scene.clockHandsB.SetActive(true);
                        TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Bump, new Vector3(0f, -0.04f, 0.04f), 0.18f);
                    }

                    // Fleeting canon-grounded condensation mist + translucent 5-finger palm print on frosted glass (no loud slam!)
                    float glassEnv = t >= 1.55f && t <= 3.75f ? Mathf.Sin(((t - 1.55f) / 2.20f) * Mathf.PI) : 0f;
                    SetGlassFrostAndHand(frost: glassEnv * 0.76f, handprint: glassEnv * 0.78f, slide: 0f, mist: glassEnv * 0.56f, refractionOn: 1f);

                    // Subtle dizzy sway + trembling hands holding the ledger
                    float swayX = Mathf.Sin(t * 2.2f) * 0.012f * k;
                    float swayY = Mathf.Cos(t * 1.8f) * 0.010f * k;
                    Vector3 curEye = baseReadEye + new Vector3(swayX, swayY + glanceEnv * 0.04f, 0f);
                    Vector3 ledgerSway = Act1LedgerHoldPos + new Vector3(0f, -0.018f * k + Mathf.Sin(t * 14f) * 0.0014f * k, 0f);
                    SetDutyLedgerWorldPose(ledgerSway, holdTiltDelta * restLedgerWorldRot, ledgerPivotOffsetLocal);
                    cutsceneHands?.SetLedgerGrip(ledgerSway, holdTiltDelta, halfBookWidthZ, 1f, tremor01: k * 0.78f, time: p1Dur + t, reducedMotion: false);

                    Vector3 ledgerLook = ledgerSway + new Vector3(0f, 0.015f, 0f);
                    Vector3 peripheralLook = new(1.96f, 1.94f, -3.26f);
                    Vector3 aim = Vector3.Lerp(ledgerLook, peripheralLook, glanceEnv * 0.68f);
                    UpdateVcamPose(vcamA, curEye, LookRot(curEye, aim), Mathf.Lerp(45.5f, 48.0f, k));
                    SetVcamNoise(perlinA, Mathf.Lerp(0.24f, 0.52f, k), Mathf.Lerp(0.40f, 0.72f, k));
                    yield return null;
                }
            }

            // ---------------------------------------------------------------------
            // PHA 3 (7.40 -> 9.60s): DIZZY DROP + DUAL COUNTER BRACE + 0.36s NATURAL EYELID BLINK WRAPPING R->B COMMIT!
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T03_P3_BRACE_BLINK_COMMIT");
            if (!skipRequested)
            {
                scene?.atmosphere?.From("an01LedgerDropBrace", Act1LedgerDropPos, 0.94f);
                TriggerImpulse(CinemachineImpulseDefinition.ImpulseShapes.Recoil, new Vector3(-0.04f, -0.14f, 0.05f), 0.26f);
                SfxCaption(options, "[Tiếng sổ rơi xuống quầy · Tiếng thở gấp]", 1.6f);

                Vector3 dropStartLedger = Act1LedgerHoldPos;
                Quaternion dropStartTilt = Quaternion.AngleAxis(-42f, Vector3.forward);
                Vector3 bowStartEye = vcamA.transform.position;
                Quaternion bowStartRot = vcamA.transform.rotation;
                float bowStartFov = vcamA.Lens.FieldOfView;

                const float dropBraceDur = 1.48f;
                for (float t = 0f; t < dropBraceDur && !skipRequested; t += CinemaDt())
                {
                    // 0.00 -> 0.40s: heavy ledger falls flat onto the stainless steel pass-through tray
                    float fallK = Mathf.Clamp01(t / 0.38f);
                    float fallEase = fallK * fallK;
                    float settleBounce = t > 0.38f && t < 0.56f ? Mathf.Sin(((t - 0.38f) / 0.18f) * Mathf.PI) * 0.004f : 0f;
                    Vector3 lPos = Vector3.Lerp(dropStartLedger, Act1LedgerDropPos, fallEase) + Vector3.up * settleBounce;
                    Quaternion lTilt = Quaternion.Slerp(dropStartTilt, Quaternion.identity, fallEase);
                    SetDutyLedgerWorldPose(lPos, lTilt * restLedgerWorldRot, ledgerPivotOffsetLocal);

                    // 0.08 -> 0.52s: BOTH 3D hands slap & brace tightly onto the front ceramic counter lip!
                    float braceK = Mathf.Clamp01((t - 0.06f) / 0.44f);
                    cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, braceK,
                        tension01: Mathf.Lerp(0.45f, 0.95f, braceK), tremor01: 0.55f, time: 7.4f + t, reducedMotion: false);

                    // Head bows steadily down close to the open pages directly between Minh's braced palms (Lan stays hidden above crossbar!)
                    float bowK = Smooth(Mathf.Clamp01(t / 1.18f));
                    Vector3 curEye = Vector3.Lerp(bowStartEye, Act1BowedEye, bowK);
                    Quaternion targetBowRot = LookRot(Act1BowedEye, Act1BowedLook);
                    Quaternion curRot = Quaternion.Slerp(bowStartRot, targetBowRot, bowK);
                    UpdateVcamPose(vcamA, curEye, curRot, Mathf.Lerp(bowStartFov, 55f, bowK));

                    // Natural anatomical eyelids droop heavily (0.72 -> 1.24s) then seal shut cleanly (1.24 -> 1.46s)!
                    float eyelid = t < 0.72f ? 0f
                        : t < 1.24f ? Mathf.Lerp(0f, 0.36f, Smooth((t - 0.72f) / 0.52f))
                        : Mathf.Lerp(0.36f, 1.0f, Smooth((t - 1.24f) / 0.22f));
                    SetEyelidClose(eyelid);
                    SetAnchorVignette(Mathf.Lerp(0.44f, 0.62f, bowK), 0.06f, new Color(0.012f, 0.018f, 0.022f, 1f));
                    SetGlassFrostAndHand(Mathf.Lerp(0.24f, 0.08f, bowK), 0f, 0f, mist: 0.34f, refractionOn: 1f);
                    yield return null;
                }
            }

            // Seal anatomical eyelids completely shut (ZERO fake UI black cut!) during 0.36s natural blink & atomic R->B CommitAsync!
            SetEyelidClose(1.0f);
            SetDutyLedgerWorldPose(Act1LedgerDropPos, restLedgerWorldRot, ledgerPivotOffsetLocal);
            if (!skipRequested)
                yield return WaitCinema(0.14f);

            // Cut 2012 SFX-EEG + rain LPF + cold lamp cleanly inside closed eyelids BEFORE CommitAsync!
            scene?.atmosphere?.StopActiveTransitionCues();
            scene?.atmosphere?.ClearExteriorRainOverride();
            RestoreClockHandsState();
            ClearCinemaKeyLight();
            ApplyBokehDof(false, 2f, scene?.realGrade);
            if (deskLampR != null)
            {
                deskLampR.color = baseDeskLampRColor;
                deskLampR.intensity = baseDeskLampR;
            }

            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);

            if (outcome != CommitResult.Applied)
            {
                SetEyelidClose(0f);
                SetFirewallWarp(0f);
                yield break;
            }
            if (skipRequested)
            {
                if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
                SetEyelidClose(0f);
                SetFirewallWarp(0f);
                yield break;
            }

            // Stage Layer B (2005) reality behind closed eyelids:
            //   - DutyLedger already swapped AN01_TurnPage_R -> AN01_TurnPage_B (fresh cream + glossy wet blue ink!)
            //   - Warm 3200K tungsten Chiaroscuro illuminates both the overwritten pages & Lan behind the glass!
            //   - Steady ceiling fan & ballpoint pen scratching replace the vanished rain & SFX-EEG!
            ui?.ClearTransientMessages();
            SetFirewallWarp(0f);
            StageLanWritingAtDesk();
            SetBackDoorAngle(0f);
            scene?.motion?.SetAnchorCorridorMultipliers(0.05f, 0.16f, 0.32f, 0.32f, 0.32f);
            scene?.motion?.SetAnchorFanOverride(0.84f);

            if (deskLampB != null) deskLampB.intensity = baseDeskLampB * 1.40f;
            if (glassSilBacklight != null) glassSilBacklight.intensity = baseGlassSilBacklight * 0.05f;
            if (receptionBounceB != null) receptionBounceB.intensity = baseReceptionBounceB * 0.04f;
            if (receptionFrontFillB != null) receptionFrontFillB.intensity = 0f;
            SetReportAtmosphereMood(ambientScale: 0.11f, exposureDelta: -0.62f);

            // Balanced warm 3200K grazing spill so freshly overwritten 2005 wet blue ink & braced palms read razor-sharp (zero highlight clipping!)
            EnsureCinemaKeyLight(LightType.Spot, new Vector3(1.68f, 1.92f, -3.78f), Act1LedgerDropPos + new Vector3(0.08f, 0f, 0f),
                new Color(1.0f, 0.72f, 0.36f), intensity: 1.48f, range: 3.4f, spotAngle: 56f, castSoftShadows: false);
            SetGlassOverride(0.32f, 0.18f, 0.24f);
            SetGlassFrostAndHand(0.12f, 0f, 0f, mist: 0.32f, refractionOn: 1f);
            scene?.atmosphere?.SetPenWriting(true, LanDeskAudioPos, 1f, 0.12f);

            // Finish the 0.36s natural closed-eyelid hold (0.14s pre + CommitAsync + 0.22s post)
            yield return WaitCinema(0.22f);

            // ---------------------------------------------------------------------
            // PHA 4 (9.60 -> 12.60s, B · 2005): EYES FLUTTER OPEN -> REALITY OVERWRITTEN UNDER BRACED PALMS!
            // ---------------------------------------------------------------------
            onBeatMarker?.Invoke("T03_P4_REALITY_OVERWRITE");
            Transform lanPenTr = scene?.LanActor?.receptionPen != null ? scene.LanActor.receptionPen.transform : null;
            Vector3 lanPenBaseLocalPos = lanPenTr != null ? lanPenTr.localPosition : Vector3.zero;
            Quaternion lanPenBaseLocalRot = lanPenTr != null ? lanPenTr.localRotation : Quaternion.identity;

            Vector3 p4Eye = Act1BowedEye;
            Quaternion p4Rot = LookRot(p4Eye, Act1LedgerDropPos + new Vector3(0.03f, 0.01f, 0f));
            const float p4Dur = 3.00f;
            for (float t = 0f; t < p4Dur && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / p4Dur);
                // Natural 2-beat waking eyelid flutter: 1.0 -> 0.22 -> 0.40 -> 0.0
                float eyelid;
                if (t < 0.42f)
                    eyelid = Mathf.Lerp(1.0f, 0.22f, Smooth(t / 0.42f));
                else if (t < 0.66f)
                    eyelid = Mathf.Lerp(0.22f, 0.40f, Smooth((t - 0.42f) / 0.24f));
                else if (t < 1.15f)
                    eyelid = Mathf.Lerp(0.40f, 0.0f, Smooth((t - 0.66f) / 0.49f));
                else
                    eyelid = 0f;
                SetEyelidClose(eyelid);

                // DoF rack-focuses crisp onto the freshly overwritten 2005 ledger pages right between Minh's braced palms!
                float rackK = Smooth(Mathf.Clamp01((t - 0.25f) / 1.35f));
                float pageDist = Vector3.Distance(p4Eye, Act1LedgerDropPos);
                ApplyBokehDof(true, Mathf.Lerp(2.35f, pageDist, rackK), scene?.reportGrade,
                    focalLength: 44f, aperture: Mathf.Lerp(1.8f, 2.8f, rackK), blurAllStrength: (1f - rackK) * 0.40f);

                // Subtle living breathing heave as Minh stares down at the fresh 2005 pages framed directly between BOTH braced palms!
                Vector3 breathEye = p4Eye + new Vector3(0f, Mathf.Sin(t * 2.4f) * 0.005f + k * 0.012f, 0f);
                UpdateVcamPose(vcamA, breathEye, LookRot(breathEye, Act1BowedLook), Mathf.Lerp(55f, 52.5f, k));
                cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f,
                    tension01: Mathf.Lerp(0.85f, 0.55f, k), tremor01: Mathf.Lerp(0.42f, 0.14f, k), time: 9.6f + t, reducedMotion: false);

                // Lan keeps writing steadily behind the glass until Minh looks up!
                if (lanPenTr != null)
                {
                    float strokeX = Mathf.Sin(t * 14.5f) * 0.0055f;
                    float strokeZ = Mathf.Cos(t * 9.2f) * 0.0040f;
                    float tilt = Mathf.Sin(t * 11.8f) * 4.2f;
                    lanPenTr.localPosition = lanPenBaseLocalPos + new Vector3(strokeX, 0f, strokeZ);
                    lanPenTr.localRotation = lanPenBaseLocalRot * Quaternion.Euler(tilt, 0f, tilt * 0.65f);
                }

                SetAnchorVignette(Mathf.Lerp(0.46f, 0.16f, rackK), 0f, new Color(0.020f, 0.028f, 0.022f, 1f));
                SetVcamNoise(perlinA, Mathf.Lerp(0.32f, 0.22f, k), 0.36f);
                yield return null;
            }
            SetEyelidClose(0f);

            // ---------------------------------------------------------------------
            // PHA 5 (12.60 -> 25.80s): RAISE HEAD FACING LAN + CH01-D03 -> CH01-D04 -> 0.80s SILENCE -> CH01-D05 -> CH01-D07
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P5A_LAN_D03");

                // Switch cinema key light smoothly to balanced Rembrandt 3200K Chiaroscuro on Lan behind the glass!
                if (deskLampB != null) deskLampB.intensity = baseDeskLampB * 1.32f;
                SetReportAtmosphereMood(ambientScale: 0.10f, exposureDelta: -0.58f);
                EnsureCinemaKeyLight(LightType.Spot, new Vector3(1.38f, 2.06f, -4.10f), new Vector3(0.48f, 1.43f, -3.22f),
                    new Color(1.0f, 0.79f, 0.58f), intensity: 3.35f, range: 3.8f, spotAngle: 43f, castSoftShadows: true);

                Vector3 liftStartEye = vcamA.transform.position;
                Quaternion liftStartRot = vcamA.transform.rotation;
                float liftStartFov = vcamA.Lens.FieldOfView;
                Quaternion upRot = LookRot(Act1BracedUpEye, Act1BracedUpLook);
                float lanDist = Vector3.Distance(Act1BracedUpEye, new Vector3(0.50f, 1.44f, -3.23f));

                // 0.00 -> 1.45s: Minh takes a shaky breath and slowly lifts his head straight up from the counter!
                const float raiseDur = 1.45f;
                for (float t = 0f; t < raiseDur && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / raiseDur);
                    Vector3 curEye = Vector3.Lerp(liftStartEye, Act1BracedUpEye, k);
                    Quaternion curRot = Quaternion.Slerp(liftStartRot, upRot, k);
                    UpdateVcamPose(vcamA, curEye, curRot, Mathf.Lerp(liftStartFov, 48f, k));
                    ApplyBokehDof(true, Mathf.Lerp(0.62f, lanDist, k), scene?.reportGrade, focalLength: 44f, aperture: 2.4f);
                    cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f,
                        tension01: 0.62f, tremor01: 0.18f, time: 12.6f + t, reducedMotion: false);

                    if (lanPenTr != null)
                    {
                        float writeAmp = 1f - Smooth(Mathf.Clamp01((t - 0.85f) / 0.50f));
                        lanPenTr.localPosition = lanPenBaseLocalPos + new Vector3(Mathf.Sin(t * 14.5f) * 0.0055f * writeAmp, 0f, Mathf.Cos(t * 9.2f) * 0.0040f * writeAmp);
                        lanPenTr.localRotation = lanPenBaseLocalRot * Quaternion.Euler(Mathf.Sin(t * 11.8f) * 4.2f * writeAmp, 0f, 0f);
                    }
                    yield return null;
                }
                if (lanPenTr != null)
                {
                    lanPenTr.localPosition = lanPenBaseLocalPos;
                    lanPenTr.localRotation = lanPenBaseLocalRot;
                }

                // Pen stops -> Lan looks up calmly through the misty glass -> CH01-D03 ("Anh đến trễ rồi.")
                scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
                if (scene?.LanActor != null)
                {
                    scene.LanActor.PlayAction("Lan_ReceptionListen", 0.40f, restart: false);
                    scene.LanActor.LookTarget = player.Eye.transform;
                    scene.LanActor.GazeYawBias = -2.0f;
                    scene.LanActor.GazePitchBias = 0.0f;
                    scene.LanActor.SetExpression(0.26f, 0.14f, 0.06f);
                    scene.LanActor.SetMicroExpression(browDown: 0.04f, eyeWide: 0.08f, eyeSquint: 0.16f);
                    scene.LanActor.TriggerMicroBlink();
                }
                voice?.SetLanMotif(true, 0.20f);

                bool spokeD03 = false, spokeD04 = false, spokeD05 = false, spokeD07 = false;
                yield return SpeakLanCutsceneLineOnVcam(vcamA, "CH01-D03", options, Act1BracedUpEye, Act1BracedUpLook, 48f, 47f, 2.8f,
                    onTick: (el, _) => cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f, 0.68f, 0.22f, 14.1f + el, false),
                    onDelivered: ok => spokeD03 = ok);

                // PHA 5B: CH01-D04 (Minh, intimate non-spatial VO: "Lan…? Không thể nào. Anh đã đến đám tang em.")
                //         + 0.80s CHILLING UNREACTIVE SILENCE (Lan never flinches; 03:17 wall clock sharpens behind her shoulder!)
                if (!skipRequested)
                {
                    onBeatMarker?.Invoke("T03_P5B_MINH_D04_SILENCE");
                    SetVcamNoise(perlinA, 0.28f, 0.48f);
                    yield return SpeakMinhCutsceneLine(vcamA, "CH01-D04", options, Act1BracedUpEye, Act1BracedUpLook, 47f, 43.5f, 4.4f,
                        onTick: (el, k) =>
                        {
                            cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f,
                                tension01: Mathf.Lerp(0.72f, 0.96f, k), tremor01: Mathf.Lerp(0.28f, 0.65f, k), 16.0f + el, false);
                        },
                        onDelivered: ok => spokeD04 = ok);

                    // 0.80s dead silence — Lan does NOT flinch at "đám tang"; calm weary blink while 03:17 clock sharpens behind her!
                    if (!skipRequested)
                    {
                        if (scene?.LanActor != null)
                        {
                            scene.LanActor.TriggerMicroBlink();
                            scene.LanActor.GazeYawBias = -1.0f;
                            scene.LanActor.GazePitchBias = 0.0f;
                            scene.LanActor.SetExpression(0.06f, 0.24f, 0.10f);
                            scene.LanActor.SetMicroExpression(browDown: 0.14f, eyeWide: 0.0f, eyeSquint: 0.14f);
                        }
                        const float silenceDur = 0.82f;
                        for (float t = 0f; t < silenceDur && !skipRequested; t += CinemaDt())
                        {
                            float k = Smooth(t / silenceDur);
                            ApplyBokehDof(true, Mathf.Lerp(lanDist, lanDist + 0.65f, k), scene?.reportGrade,
                                focalLength: 44f, aperture: Mathf.Lerp(2.4f, 4.4f, k));
                            cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f, 0.84f, 0.34f, 19.6f + t, false);
                            SetVcamNoise(perlinA, 0.18f, 0.28f);
                            yield return null;
                        }
                    }
                }

                // PHA 5C: CH01-D05 (eye-lead -> Lan_ReceptionBoard gesture to F101) + CH01-D07 (direct eye lock)
                if (!skipRequested)
                {
                    onBeatMarker?.Invoke("T03_P5C_LAN_D05_D07");
                    if (scene?.LanActor != null)
                    {
                        scene.LanActor.TriggerMicroBlink();
                        scene.LanActor.GazeYawBias = 14.5f;
                        scene.LanActor.GazePitchBias = 7.5f;
                        scene.LanActor.SetExpression(0.12f, 0.18f, 0.08f);
                        scene.LanActor.SetMicroExpression(browDown: 0.10f, eyeWide: 0.02f, eyeSquint: 0.12f);
                    }
                    yield return WaitCinema(0.22f);

                    if (scene?.LanActor != null)
                        scene.LanActor.PlayAction("Lan_ReceptionBoard", 0.34f, restart: true);

                    ApplyBokehDof(true, lanDist, scene?.reportGrade, focalLength: 44f, aperture: 2.8f);
                    yield return SpeakLanCutsceneLineOnVcam(vcamA, "CH01-D05", options, Act1BracedUpEye, Act1BracedUpLook, 43.5f, 42.5f, 4.8f,
                        onMidlineReturnEyeLock: true,
                        onTick: (el, _) => cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f, 0.62f, 0.18f, 20.6f + el, false),
                        onDelivered: ok => spokeD05 = ok);

                    if (!skipRequested)
                    {
                        if (scene?.LanActor != null)
                        {
                            scene.LanActor.TriggerMicroBlink();
                            scene.LanActor.GazeYawBias = 0f;
                            scene.LanActor.GazePitchBias = 0f;
                            scene.LanActor.SetExpression(0.05f, 0.22f, 0.16f);
                            scene.LanActor.SetMicroExpression(browDown: 0.14f, eyeWide: 0.02f, eyeSquint: 0.14f);
                            // Continue the settled portion of the take through D07.
                        }
                        yield return WaitCinema(0.20f);
                        yield return SpeakLanCutsceneLineOnVcam(vcamA, "CH01-D07", options, Act1BracedUpEye, Act1BracedUpLook, 42.5f, 41.5f, 3.8f,
                            onTick: (el, _) => cutsceneHands?.SetCounterBrace(Act1LeftBracePalm, Act1RightBracePalm, 1f, 0.56f, 0.14f, 24.4f + el, false),
                            onDelivered: ok => spokeD07 = ok);
                    }
                }
                LastAct1SpokeAllFourLines = spokeD03 && spokeD04 && spokeD05 && spokeD07;
                voice?.SetLanMotif(false);
                ui?.ClearTransientMessages();
            }

            // ---------------------------------------------------------------------
            // PHA 6 (25.80 -> 29.20s): SMOOTH PAN DOWN TO F101 BOARD + OFF-SCREEN DEPARTURE + BACK DOOR CLOSING TWIST!
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P6_BOARD_DOOR_TWIST");
                Vector3 panStartEye = vcamA.transform.position;
                Quaternion panStartRot = vcamA.transform.rotation;
                float panStartFov = vcamA.Lens.FieldOfView;
                Vector3 boardAim = boardTarget + new Vector3(-0.04f, 0.01f, 0f);
                Quaternion boardRot = LookRot(Act1BoardPanEye, boardAim);

                bool penSetFired = false;
                bool chairScrapeFired = false;
                bool step1Fired = false, step2Fired = false, step3Fired = false, step4Fired = false;
                bool doorCreakFired = false;
                bool ledgerRestoredOffscreen = false;

                const float boardPanDur = 2.05f;
                for (float t = 0f; t < boardPanDur && !skipRequested; t += CinemaDt())
                {
                    float panK = Smooth(Mathf.Clamp01(t / 0.65f));
                    Vector3 curEye = Vector3.Lerp(panStartEye, Act1BoardPanEye, panK);
                    Quaternion curRot = Quaternion.Slerp(panStartRot, boardRot, panK);
                    UpdateVcamPose(vcamA, curEye, curRot, Mathf.Lerp(panStartFov, 35.5f, panK));
                    ApplyBokehDof(true, Vector3.Distance(curEye, boardAim), scene?.reportGrade, focalLength: 48f, aperture: 2.6f);

                    // Minh lowers braced hands cleanly off bottom edge of frame
                    cutsceneHands?.SetLoweredFromBrace(Act1LeftBracePalm, Act1RightBracePalm, Mathf.Clamp01(t / 0.55f));

                    // Spatialized 3D physical off-screen departure behind the counter:
                    //   0.16s: quiet pen set down onto ledger
                    if (!penSetFired && t >= 0.16f)
                    {
                        penSetFired = true;
                        scene?.atmosphere?.From("an01PenSetQuiet", LanDeskAudioPos, 0.82f);
                    }
                    //   0.48s: chair gently pushed back (-0.18m, +16 deg)
                    if (!chairScrapeFired && t >= 0.48f)
                    {
                        chairScrapeFired = true;
                        scene?.atmosphere?.From("chairScrape", LanDeskAudioPos, 0.56f);
                        SfxCaption(options, "[Tiếng bút đặt xuống · Ghế kéo nhẹ · Bước dép khuất sau quầy]", 2.0f);
                    }
                    if (t >= 0.48f && t <= 0.96f)
                        SetDutyChairPushed(Smooth((t - 0.48f) / 0.48f));
                    else if (t > 0.96f)
                        SetDutyChairPushed(1f);

                    //   0.88..1.72s: 4 receding rubber-slipper steps moving from chair -> S1 back door
                    if (!step1Fired && t >= 0.88f) { step1Fired = true; scene?.atmosphere?.From("slippers", new Vector3(0.28f, 0.05f, -3.32f), 0.64f); }
                    if (!step2Fired && t >= 1.16f) { step2Fired = true; scene?.atmosphere?.From("slippers", new Vector3(-0.14f, 0.05f, -3.50f), 0.58f); }
                    if (!step3Fired && t >= 1.44f) { step3Fired = true; scene?.atmosphere?.From("slippers", new Vector3(-0.56f, 0.05f, -3.70f), 0.52f); }
                    if (!step4Fired && t >= 1.72f) { step4Fired = true; scene?.atmosphere?.From("slippers", new Vector3(-0.92f, 0.05f, -3.88f), 0.44f); }

                    //   1.40s: while tight on BOARD (ledger is off left edge), restore DutyLedger & DeskPen cleanly to desk!
                    if (!ledgerRestoredOffscreen && t >= 1.40f)
                    {
                        ledgerRestoredOffscreen = true;
                        RestoreDutyLedgerPose();
                        RestoreDeskPenPose();
                    }

                    //   1.62s: soft back door creak -> Lan hides off-screen & S1 north door leaf staged 22 deg ajar!
                    if (!doorCreakFired && t >= 1.62f)
                    {
                        doorCreakFired = true;
                        scene?.atmosphere?.From("doorCreak", BackDoorAudioPos, 0.66f);
                        if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                        SetBackDoorAngle(22.0f);
                    }
                    yield return null;
                }
                if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
                cutsceneHands?.SetVisible(false);

                // Raise eyes back up -> EMPTY PUSHED-BACK CHAIR + S1 BACK DOOR LEAF SWINGING FINAL 22° -> 0° SHUT + LATCH!
                onBeatMarker?.Invoke("T03_P6B_DOOR_CLOSING_TWIST");
                ClearCinemaKeyLight();
                RestoreReportBlackoutExposure();
                scene?.motion?.ClearAnchorOverrides();
                RestoreLoc02LightBaselines();
                ResetGlobalShaders();
                ApplyBokehDof(false, 2f, scene?.reportGrade);

                Vector3 twistStartEye = vcamA.transform.position;
                Quaternion twistStartRot = vcamA.transform.rotation;
                float twistStartFov = vcamA.Lens.FieldOfView;
                Quaternion twistRot = LookRot(Act1DoorTwistEye, Act1DoorTwistLook);

                bool latchFired = false;
                const float twistDur = 1.75f;
                for (float t = 0f; t < twistDur && !skipRequested; t += CinemaDt())
                {
                    float tiltUpK = Smooth(Mathf.Clamp01(t / 0.50f));
                    Vector3 curEye = Vector3.Lerp(twistStartEye, Act1DoorTwistEye, tiltUpK);
                    Quaternion curRot = Quaternion.Slerp(twistStartRot, twistRot, tiltUpK);
                    UpdateVcamPose(vcamA, curEye, curRot, Mathf.Lerp(twistStartFov, 48.5f, tiltUpK));

                    // Back door leaf smoothly swings the final 22° -> 0° shut as Minh raises his eyes!
                    float closeK = Smooth(Mathf.Clamp01((t - 0.22f) / 0.96f));
                    float doorDeg = Mathf.Lerp(22.0f, 0f, closeK);
                    SetBackDoorAngle(doorDeg);

                    if (!latchFired && t >= 1.18f)
                    {
                        latchFired = true;
                        SetBackDoorAngle(0f);
                        scene?.atmosphere?.From("doorLatch", BackDoorAudioPos, 0.78f);
                        scene?.atmosphere?.From("clockTick", WallClockCenter, 0.48f);
                        LastAct1BackDoorClosed = true;
                    }
                    yield return null;
                }
                SetBackDoorAngle(0f);
                LastAct1BackDoorClosed = true;
                // Keep pushed chair during post-cutscene gameplay (no rollback needed after successful commit)
                chairRollbackPending = false;
            }

            // ---------------------------------------------------------------------
            // PHA 7 (29.20 -> 29.85s): SEAMLESS FPS HANDOFF FACING EMPTY COUNTER & BOARD
            // ---------------------------------------------------------------------
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P7_FPS_HANDOFF");
                SoftenSavedPitchForHorizon(-12f, 10f);
                yield return BlendBackToPlayerViaCinemachine(0.65f, baseFov);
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
            ResetDutyChairCanonical();
            SaveBackDoorState();
            SetBackDoorAngle(0f);

            onBeatMarker?.Invoke("T03_P1_LEDGER_PICKUP");
            scene?.atmosphere?.From("an01LedgerPickup", An01LedgerPos, 0.80f);
            yield return WaitCinema(0.75f);

            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P2_AS05_FIREWALL");
                SaveClockHandsState();
                scene?.atmosphere?.From("an01As05Firewall", An01LedgerPos, 0.85f);
                for (float t = 0f; t < 1.35f && !skipRequested; t += CinemaDt())
                {
                    float k = Smooth(t / 1.35f);
                    SetGlassFrostAndHand(k * 0.48f, k > 0.45f ? Smooth((k - 0.45f) / 0.45f) * 0.40f : 0f, 0f, mist: k * 0.42f, refractionOn: 1f);
                    scene?.atmosphere?.SetExteriorRainLowPassOverride(Mathf.Lerp(8500f, 220f, k), Mathf.Lerp(1f, 0.18f, k));
                    yield return null;
                }
                scene?.atmosphere?.From("an01ClockSnap", WallClockCenter, 0.72f);
                if (scene?.clockHandsR != null) scene.clockHandsR.SetActive(false);
                if (scene?.clockHandsB != null) scene.clockHandsB.SetActive(true);
            }

            onBeatMarker?.Invoke("T03_P3_BRACE_BLINK_COMMIT");
            scene?.atmosphere?.From("an01LedgerDropBrace", An01LedgerPos, 0.82f);
            SetEyelidClose(1.0f);
            yield return WaitCinema(0.18f);

            scene?.atmosphere?.StopActiveTransitionCues();
            scene?.atmosphere?.ClearExteriorRainOverride();
            RestoreClockHandsState();
            CommitResult outcome = CommitResult.SaveUnavailable;
            yield return ExecuteAtomicCommit(applyAsync, r => outcome = r);
            setOutcome(outcome);
            if (outcome != CommitResult.Applied) { SetEyelidClose(0f); yield break; }

            onBeatMarker?.Invoke("T03_P4_REALITY_OVERWRITE");
            scene?.motion?.SetAnchorFanOverride(0.84f);
            scene?.atmosphere?.SetPenWriting(true, LanDeskAudioPos, 1f, 0.10f);
            for (float t = 0f; t < 0.75f && !skipRequested; t += CinemaDt())
            {
                float k = Smooth(t / 0.75f);
                SetEyelidClose(1f - k);
                SetGlassFrostAndHand(0.12f * (1f - k), 0f, 0f, mist: 0.22f * (1f - k), refractionOn: 1f);
                yield return null;
            }
            SetEyelidClose(0f);

            // Live world dialogue without camera takeover (D03 -> D04 -> 0.8s pause -> D05 -> D07)
            if (!skipRequested)
            {
                onBeatMarker?.Invoke("T03_P5A_LAN_D03");
                StageLanWritingAtDesk();
                scene?.atmosphere?.SetPenWriting(false, Vector3.zero);
                var seatedLan = scene?.LanActor;
                if (seatedLan != null)
                {
                    seatedLan.LookTarget = player.Eye.transform;
                    seatedLan.SetExpression(.26f, .14f, .06f);
                    seatedLan.PlayAction("Lan_ReceptionListen", .35f);
                }
                yield return SpeakNoCamLine("CH01-D03", options, isMinh: false);
                if (!skipRequested)
                {
                    onBeatMarker?.Invoke("T03_P5B_MINH_D04_SILENCE");
                    yield return SpeakNoCamLine("CH01-D04", options, isMinh: true);
                    yield return WaitCinema(0.80f);
                }
                if (!skipRequested)
                {
                    onBeatMarker?.Invoke("T03_P5C_LAN_D05_D07");
                    if (seatedLan != null)
                    {
                        seatedLan.GazeYawBias = 14.5f;
                        seatedLan.GazePitchBias = 7.5f;
                        seatedLan.PlayAction("Lan_ReceptionBoard", .30f, restart: true);
                    }
                    yield return SpeakNoCamLine("CH01-D05", options, isMinh: false);
                    if (seatedLan != null)
                    {
                        seatedLan.GazeYawBias = seatedLan.GazePitchBias = 0f;
                        seatedLan.SetExpression(.05f, .22f, .16f);
                    }
                    yield return SpeakNoCamLine("CH01-D07", options, isMinh: false);
                }
                ui?.ClearTransientMessages();
            }

            onBeatMarker?.Invoke("T03_P6_BOARD_DOOR_TWIST");
            scene?.atmosphere?.From("an01PenSetQuiet", LanDeskAudioPos, 0.78f);
            scene?.atmosphere?.From("chairScrape", LanDeskAudioPos, 0.54f);
            SetDutyChairPushed(1f);
            if (scene?.LanActor != null) scene.LanActor.gameObject.SetActive(false);
            SetBackDoorAngle(14f);
            scene?.atmosphere?.From("doorCreak", BackDoorAudioPos, 0.60f);
            for (float t = 0f; t < 0.72f && !skipRequested; t += CinemaDt())
            {
                SetBackDoorAngle(Mathf.Lerp(14f, 0f, Smooth(t / 0.72f)));
                yield return null;
            }
            SetBackDoorAngle(0f);
            scene?.atmosphere?.From("doorLatch", BackDoorAudioPos, 0.75f);
            LastAct1BackDoorClosed = true;
            chairRollbackPending = false;
            onBeatMarker?.Invoke("T03_P7_FPS_HANDOFF");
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
        // DEC-V48-AN01-AAA-01 EMBODIED ACT 1 RIG, LEDGER, CHAIR & BACK DOOR HELPERS
        // =========================================================================
        private void EnsureCutsceneHands()
        {
            if (cutsceneHands == null)
            {
                var go = new GameObject("AN01_MinhCutsceneHands");
                go.transform.SetParent(transform, false);
                cutsceneHands = go.AddComponent<MinhCutsceneHandsController>();
            }
            if (!cutsceneHands.IsMounted && scene != null)
            {
                var rightTpl = scene.InspectTemplate("MINH_HAND");
                var leftTpl = scene.InspectTemplate("MINH_HAND_LEFT");
                cutsceneHands.Initialize(rightTpl, leftTpl);
            }
        }

        private void ReleaseCutsceneHands()
        {
            if (cutsceneHands != null)
            {
                cutsceneHands.Release();
                Destroy(cutsceneHands.gameObject);
                cutsceneHands = null;
            }
        }

        private Vector3 ResolveSafeCounterFeet(Vector3 preferred)
        {
            float baseY = player != null ? player.Feet.y : preferred.y;
            for (int i = 0; i < 6; i++)
            {
                Vector3 candidate = new(preferred.x + i * 0.05f, baseY, preferred.z);
                if (!HospitalScene.Occupied(candidate))
                    return candidate;
            }
            return player != null ? player.Feet : preferred;
        }

        private void MovePlayerFeetDirect(Vector3 feet)
        {
            if (player == null) return;
            var cc = player.BodyCapsule;
            bool wasEnabled = cc != null && cc.enabled;
            if (wasEnabled) cc.enabled = false;
            player.transform.position = feet;
            if (wasEnabled) cc.enabled = true;
        }

        private void SaveDutyLedgerPose(
            out Vector3 visualCenter, out Quaternion restWorldRot, out Vector3 pivotToCenterLocal, out float halfWidthZ)
        {
            var tf = scene?.ReceptionDutyLedger;
            if (tf == null)
            {
                visualCenter = An01LedgerPos;
                restWorldRot = Quaternion.identity;
                pivotToCenterLocal = Vector3.zero;
                halfWidthZ = 0.17f;
                return;
            }
            if (!ledgerSaved)
            {
                ledgerSaved = true;
                savedLedgerPos = tf.localPosition;
                savedLedgerRot = tf.localRotation;
            }
            restWorldRot = tf.rotation;
            var rend = tf.GetComponent<Renderer>();
            if (rend != null)
            {
                Bounds b = rend.bounds;
                visualCenter = b.center;
                pivotToCenterLocal = tf.InverseTransformPoint(b.center);
                halfWidthZ = Mathf.Clamp(b.size.z * 0.5f, 0.14f, 0.20f);
            }
            else
            {
                visualCenter = tf.position;
                pivotToCenterLocal = Vector3.zero;
                halfWidthZ = 0.17f;
            }
        }

        private void SetDutyLedgerWorldPose(Vector3 targetVisualCenter, Quaternion targetWorldRot, Vector3 pivotToCenterLocal)
        {
            var tf = scene?.ReceptionDutyLedger;
            if (tf == null) return;
            tf.rotation = targetWorldRot;
            Vector3 scaledOffset = Vector3.Scale(pivotToCenterLocal, tf.lossyScale);
            tf.position = targetVisualCenter - targetWorldRot * scaledOffset;
        }

        private void RestoreDutyLedgerPose()
        {
            if (!ledgerSaved) return;
            ledgerSaved = false;
            if (scene?.ReceptionDutyLedger != null)
            {
                scene.ReceptionDutyLedger.localPosition = savedLedgerPos;
                scene.ReceptionDutyLedger.localRotation = savedLedgerRot;
            }
        }

        private void ResetDutyChairCanonical()
        {
            var chair = scene?.ReceptionDutyChair;
            if (chair == null) return;
            if (!chairCanonicalCached)
            {
                chairCanonicalCached = true;
                chairCanonicalPos = chair.localPosition;
                chairCanonicalRot = chair.localRotation;
            }
            chair.localPosition = chairCanonicalPos;
            chair.localRotation = chairCanonicalRot;
            chairRollbackPending = true;
        }

        private void SetDutyChairPushed(float push01)
        {
            var chair = scene?.ReceptionDutyChair;
            if (chair == null || !chairCanonicalCached) return;
            float k = Mathf.Clamp01(push01);
            // Smoothly slide chair slightly back-south & rotate +16 deg strictly around world +Y (immune to FBX -90 X bake)!
            Vector3 worldDelta = new(-0.16f * k, 0f, -0.09f * k);
            Vector3 localDelta = chair.parent != null ? chair.parent.InverseTransformVector(worldDelta) : worldDelta;
            Vector3 localUp = chair.parent != null ? chair.parent.InverseTransformDirection(Vector3.up).normalized : Vector3.up;
            chair.localPosition = chairCanonicalPos + localDelta;
            chair.localRotation = Quaternion.AngleAxis(16f * k, localUp) * chairCanonicalRot;
        }

        private void SaveBackDoorState()
        {
            var leaf = scene?.ReceptionBackDoorLeaf;
            if (leaf == null || backDoorSaved) return;
            backDoorSaved = true;
            savedBackDoorRot = leaf.localRotation;

            // Runtime geometric sign invariant: positive openDeg ALWAYS swings S1Door_NorthLeaf into the -X stairwell (away from Lan)!
            var rend = leaf.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                Vector3 hingeToCenter = rend.bounds.center - leaf.position;
                Vector3 testPlus = Quaternion.AngleAxis(14f, Vector3.up) * hingeToCenter;
                Vector3 testMinus = Quaternion.AngleAxis(-14f, Vector3.up) * hingeToCenter;
                backDoorSwingSign = testPlus.x < testMinus.x ? 1f : -1f;
            }
            else
            {
                backDoorSwingSign = 1f;
            }
        }

        private void SetBackDoorAngle(float openDeg)
        {
            var leaf = scene?.ReceptionBackDoorLeaf;
            if (leaf == null || !backDoorSaved) return;
            // Pre-multiply around parent-space world +Y hinge axis (100% immune to FBX -90 X rotation!)
            Vector3 localHingeUp = leaf.parent != null ? leaf.parent.InverseTransformDirection(Vector3.up).normalized : Vector3.up;
            Quaternion delta = Quaternion.AngleAxis(Mathf.Clamp(openDeg, 0f, 80f) * backDoorSwingSign, localHingeUp);
            leaf.localRotation = delta * savedBackDoorRot;
        }

        private void RestoreBackDoorState()
        {
            if (!backDoorSaved) return;
            backDoorSaved = false;
            if (scene?.ReceptionBackDoorLeaf != null)
                scene.ReceptionBackDoorLeaf.localRotation = savedBackDoorRot;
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

        private IEnumerator SpeakLanCutsceneLineOnVcam(
            CinemachineCamera vcam, string lineId, VisitSettings options, Vector3 eyePos, Vector3 lookTarget,
            float fovStart, float fovEnd, float maxWaitSeconds, bool onMidlineReturnEyeLock = false,
            Action<float, float> onTick = null, Action<bool> onDelivered = null)
        {
            if (lineLookup == null || voice == null || scene?.LanActor == null || scene?.LanVoiceAnchor == null)
            {
                onDelivered?.Invoke(false);
                yield break;
            }
            var (speaker, text) = lineLookup(lineId);
            if (string.IsNullOrWhiteSpace(text))
            {
                onDelivered?.Invoke(false);
                yield break;
            }

            // Lock exact wait window & subtitle duration to the real VO AudioClip length (prevents early cutoff & capture desync!)
            float clipLen = voice.GetClipLength(lineId);
            float waitCap = clipLen > 0.1f ? Mathf.Max(clipLen + 0.42f, 1.45f) : maxWaitSeconds;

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
                // calmly back onto Minh before delivering CH01-D07!
                if (onMidlineReturnEyeLock && !returnedEyeLock && elapsed >= 1.87f)
                {
                    returnedEyeLock = true;
                    if (scene?.LanActor != null)
                    {
                        scene.LanActor.TriggerMicroBlink();
                        scene.LanActor.GazeYawBias = -1.0f;
                        scene.LanActor.GazePitchBias = 0.0f;
                        scene.LanActor.SetExpression(0.06f, 0.24f, 0.14f);
                        scene.LanActor.SetMicroExpression(browDown: 0.14f, eyeWide: 0.02f, eyeSquint: 0.14f);
                    }
                }
                float k = Smooth(Mathf.Clamp01(elapsed / Mathf.Max(0.4f, waitCap)));
                UpdateVcamPose(vcam, eyePos, rot, Mathf.Lerp(fovStart, fovEnd, k));
                onTick?.Invoke(elapsed, k);
                yield return null;
            }
            if (skipRequested) voice.StopCurrent();
            ui?.ClearCaption(displayLine);
            onDelivered?.Invoke(!skipRequested);
        }

        private IEnumerator SpeakMinhCutsceneLine(
            CinemachineCamera vcam, string lineId, VisitSettings options, Vector3 eyePos, Vector3 lookTarget,
            float fovStart, float fovEnd, float maxWaitSeconds,
            Action<float, float> onTick = null, Action<bool> onDelivered = null)
        {
            if (lineLookup == null || voice == null)
            {
                onDelivered?.Invoke(false);
                yield break;
            }
            var (speaker, text) = lineLookup(lineId);
            if (string.IsNullOrWhiteSpace(text))
            {
                onDelivered?.Invoke(false);
                yield break;
            }

            float clipLen = voice.GetClipLength(lineId);
            float waitCap = clipLen > 0.1f ? Mathf.Max(clipLen + 0.35f, 1.85f) : maxWaitSeconds;

            bool finished = false;
            // Minh's live voice plays intimately non-spatial (spatialAnchor: null -> zero glass low-pass occlusion!)
            voice.Speak(lineId, speaker, text, spatialAnchor: null, speakerActor: null, onComplete: _ => finished = true,
                suppressHudCaption: true);
            string displayLine = string.IsNullOrWhiteSpace(speaker) ? text : $"{speaker}: {text}";
            if (options == null || options.captions)
                ui?.Caption(displayLine, waitCap + 1.2f, essential: true, aboveModal: true);

            Quaternion rot = LookRot(eyePos, lookTarget);
            float elapsed = 0f;
            while (!finished && !skipRequested && elapsed < waitCap)
            {
                elapsed += CinemaDt();
                float k = Smooth(Mathf.Clamp01(elapsed / Mathf.Max(0.4f, waitCap)));
                UpdateVcamPose(vcam, eyePos, rot, Mathf.Lerp(fovStart, fovEnd, k));
                onTick?.Invoke(elapsed, k);
                yield return null;
            }
            if (skipRequested) voice.StopCurrent();
            ui?.ClearCaption(displayLine);
            onDelivered?.Invoke(!skipRequested);
        }

        private IEnumerator SpeakNoCamLine(string lineId, VisitSettings options, bool isMinh)
        {
            if (lineLookup == null || voice == null) yield break;
            var (speaker, text) = lineLookup(lineId);
            if (string.IsNullOrWhiteSpace(text)) yield break;

            float clipLen = voice.GetClipLength(lineId);
            float waitCap = clipLen > 0.1f ? Mathf.Max(clipLen + 0.35f, 1.4f) : 2.6f;

            bool finished = false;
            voice.Speak(lineId, speaker, text,
                spatialAnchor: isMinh ? null : scene?.LanVoiceAnchor,
                speakerActor: isMinh ? null : scene?.LanActor,
                onComplete: _ => finished = true,
                suppressHudCaption: true);
            string displayLine = string.IsNullOrWhiteSpace(speaker) ? text : $"{speaker}: {text}";
            if (options == null || options.captions)
                ui?.Caption(displayLine, waitCap + 1.0f, essential: true, aboveModal: true);

            float elapsed = 0f;
            while (!finished && !skipRequested && elapsed < waitCap)
            {
                elapsed += CinemaDt();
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
            ReleaseCutsceneHands();
            ResetGlobalShaders();
            RestoreDutyLedgerPose();
            RestoreBackDoorState();
            if (chairRollbackPending)
            {
                chairRollbackPending = false;
                if (chairCanonicalCached && scene?.ReceptionDutyChair != null)
                {
                    scene.ReceptionDutyChair.localPosition = chairCanonicalPos;
                    scene.ReceptionDutyChair.localRotation = chairCanonicalRot;
                }
            }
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

        private void SetEyelidClose(float close01)
        {
            float c = Mathf.Clamp01(close01);
            if (c > 0.001f) shaderOverridesActive = true;
            Shader.SetGlobalFloat(IdEyelidClose, c);
        }

        private void SetFirewallWarp(float warp01)
        {
            float w = Mathf.Clamp01(warp01);
            if (w > 0.001f) shaderOverridesActive = true;
            Shader.SetGlobalFloat(IdFirewallWarp, w);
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
            Shader.SetGlobalFloat(IdEyelidClose, 0f);
            Shader.SetGlobalFloat(IdFirewallWarp, 0f);
        }

        private void ApplyBokehDof(bool active, float focusDist, Volume vol, float focalLength = 48f, float aperture = 2.4f, float blurAllStrength = 0f)
        {
            if (vol == null || vol.sharedProfile == null) return;
            if (!vol.sharedProfile.TryGet<DepthOfField>(out var dof)) return;
            if (!active)
            {
                dof.active = false;
                dofOwned = false;
                return;
            }
            dof.active = true;
            dofOwned = true;
            bool isHigh = QualitySettings.names[QualitySettings.GetQualityLevel()] == "High";
            if (isHigh)
            {
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(Mathf.Clamp(focusDist, 0.34f, 12.0f));
                dof.focalLength.Override(focalLength);
                dof.aperture.Override(Mathf.Clamp(aperture, 1.4f, 8.0f));
            }
            else
            {
                // Medium quality uses lightweight Gaussian DoF so AS-05 vision blur & 2005 rack-focus remain readable!
                dof.mode.Override(DepthOfFieldMode.Gaussian);
                if (blurAllStrength > 0.05f)
                {
                    dof.gaussianStart.Override(Mathf.Lerp(0.45f, 0.08f, blurAllStrength));
                    dof.gaussianEnd.Override(Mathf.Lerp(2.40f, 0.72f, blurAllStrength));
                    dof.gaussianMaxRadius.Override(Mathf.Lerp(0.6f, 1.45f, blurAllStrength));
                }
                else
                {
                    dof.gaussianStart.Override(Mathf.Clamp(focusDist * 0.75f, 0.35f, 4.0f));
                    dof.gaussianEnd.Override(Mathf.Clamp(focusDist * 2.10f + 0.6f, 1.1f, 12.0f));
                    dof.gaussianMaxRadius.Override(Mathf.Clamp(2.8f / Mathf.Max(1.4f, aperture), 0.5f, 1.35f));
                }
            }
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
            if (deskLampR != null)
            {
                baseDeskLampR = deskLampR.intensity;
                baseDeskLampRColor = deskLampR.color;
            }
            if (deskLampB != null) baseDeskLampB = deskLampB.intensity;
            if (entrySpillR != null) baseEntrySpillR = entrySpillR.intensity;
            if (receptionBounceB != null) baseReceptionBounceB = receptionBounceB.intensity;
            if (receptionFrontFillB != null) baseReceptionFrontFillB = receptionFrontFillB.intensity;
            if (glassSilBacklight != null) baseGlassSilBacklight = glassSilBacklight.intensity;
        }

        private void RestoreLoc02LightBaselines()
        {
            if (deskLampR != null)
            {
                deskLampR.intensity = baseDeskLampR;
                deskLampR.color = baseDeskLampRColor;
            }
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
