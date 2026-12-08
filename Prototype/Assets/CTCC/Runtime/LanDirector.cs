using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Directs the CH01 B02 Reception Counter Silhouette — an uncanny, backlit, faceless human shadow
    /// behind the dusty 2012 reception glass (Core 04 CH01 B02: Minh sees an unidentifiable shadow
    /// standing in the counter on entry, NEVER solid lit Lan before AN01 Layer B!).
    ///
    /// Five-stage psychological choreography (zero jumpscares, zero face/uniform reveal, 0 B/frame GC):
    ///   Absent -> PresentStill -> AwareGaze (head-only slow turn) -> Vanishing (retreat + shadow-mist
    ///   dissolve + backlight dim + tungsten desk-lamp micro-sag + booth cloth/step foley) -> Vanished.
    ///
    /// Hard proximity guarantee ensures even at full sprint the silhouette dissolves completely before
    /// the player reaches close range (1.78 m from the glass), leaving the counter eerily empty so the
    /// AN01 Act 1 cutscene (T03_S08_UNCANNY_LAN_REVEAL + Empty Chair Twist) lands at full impact.
    /// </summary>
    public sealed class LanDirector : MonoBehaviour
    {
        public enum SilhouettePhase
        {
            Absent = 0,
            PresentStill = 1,
            AwareGaze = 2,
            Vanishing = 3,
            Vanished = 4
        }

        private static readonly string[] CanonicalReceptionTranscriptIds =
        {
            "CH01-D03", "CH01-D03b", "CH01-D03c", "CH01-D04", "CH01-D04c",
            "CH01-D05", "CH01-D05b", "CH01-D05c", "CH01-D07", "CH01-D07b",
        };

        // Authored LOC02 reception geometry anchors (verified ray-clear dead-center behind hero glass pane from lobby)
        private static readonly Vector3 DefaultStandingPos = new(0.56f, 0.06f, -1.54f);
        private static readonly Vector3 RetreatOffset = new(-0.52f, 0f, 0.42f);
        private static readonly Vector3 GlassFocalPoint = new(2.02f, 1.56f, -3.12f);
        private static readonly Vector3 BacklightWorldPos = new(-0.32f, 2.02f, -0.58f);
        private const float GlassPlaneX = 2.02f;
        private const float InitialYawDeg = 122f;   // 3/4 oblique posture toward ledger/entrance (not staring immediately)
        private const float RetreatYawDeg = 152f;   // Slow half-shoulder turn deeper into dark north-west booth shadows
        private const float BaseWarmRim = 0.24f;
        private const float BaseCoolRim = 0.14f;
        private const float SilhouetteHeadHeightOffset = 1.70f;
        private const float SilhouetteChestHeightOffset = 1.60f;

        // Approach, scrutiny & disappearance thresholds
        private const float ApproachTriggerDist = 3.18f;
        private const float HardVanishStartDist = 2.65f;
        private const float HardVanishCompleteDist = 1.78f;
        private const float StandardVanishSeconds = 1.08f;
        private const float FastVanishSeconds = 0.50f;
        private const float ReducedMotionVanishSeconds = 0.38f;
        private const float GazeStudyThresholdSeconds = 0.52f;
        private const float TorchScrutinyThresholdSeconds = 1.15f;

        private static readonly int IdB02Mist = Shader.PropertyToID("_CtccB02SilhouetteMist");
        private static readonly int IdB02GlassPos = Shader.PropertyToID("_CtccB02SilhouetteGlassPos");

        private HospitalScene scene;
        private VoiceDirector voice;
        private FirstPerson player;
        private HospitalUI ui;
        private HorrorExperienceDirector horrorDirector;

        public void SetHorrorDirector(HorrorExperienceDirector director) => horrorDirector = director;
        private Func<Investigation> stateGetter;
        private Func<bool> suppressionCheck;
        private Action onGlassStudied;
        private Action onRecognizedMinh;
        private Action onSilhouetteVanished;
        private Func<string, (string speaker, string text)> defaultLineLookup;

        private ReceptionSilhouetteActor stagedSilhouette;
        private SilhouettePhase phase = SilhouettePhase.Absent;
        private Coroutine legacyEchoRoutine;

        private bool glassStudiedFired;
        private bool silhouetteVanishedPersisted;
        private float gazeStudyTimer;
        private float awareElapsed;
        private float lookedAwayTimer;
        private float torchHoldTimer;
        private float currentTorchGlare;
        private float vanishElapsed;
        private float vanishDuration = StandardVanishSeconds;
        private float currentDissolve;
        private float currentPresence;
        private bool captureDemoActive;

        private Vector3 standingPos = DefaultStandingPos;
        private Vector3 retreatEndPos = DefaultStandingPos + RetreatOffset;
        private Vector3 vanishStartPos = DefaultStandingPos;
        private float vanishStartYaw = InitialYawDeg;

        private Light glassSilhouetteLight;
        private float glassSilhouetteBaseIntensity = 1.85f;
        private Light deskLampR;
        private float deskLampRBaseIntensity;
        private bool deskLampCached;

        internal static IEnumerable<string> EncounterLineIds() => CanonicalReceptionTranscriptIds;

        public bool IsEncounterRunning => legacyEchoRoutine != null;
        public bool IsCinematicActive => false;
        public bool SuppressAmbientPenLoop { get; set; }
        public bool ExternalCutsceneOverride { get; set; }

        public SilhouettePhase CurrentPhase => phase;
        public string CurrentSilhouettePhaseName => phase.ToString();
        public float CurrentSilhouetteDissolve => currentDissolve;
        public bool IsB02SilhouetteVisible =>
            stagedSilhouette != null && stagedSilhouette.gameObject.activeSelf &&
            phase is SilhouettePhase.PresentStill or SilhouettePhase.AwareGaze or SilhouettePhase.Vanishing;

        public void Initialize(
            HospitalScene world,
            VoiceDirector voiceDirector,
            FirstPerson fps,
            HospitalUI interfaceUi = null,
            Func<Investigation> getState = null,
            Func<bool> isSuppressed = null,
            Action glassStudiedCallback = null,
            Action recognizedCallback = null,
            Func<string, (string speaker, string text)> lineLookup = null,
            Action silhouetteVanishedCallback = null)
        {
            scene = world;
            voice = voiceDirector;
            player = fps;
            ui = interfaceUi;
            stateGetter = getState;
            suppressionCheck = isSuppressed;
            onGlassStudied = glassStudiedCallback;
            onRecognizedMinh = recognizedCallback;
            defaultLineLookup = lineLookup;
            onSilhouetteVanished = silhouetteVanishedCallback;
            ResetB02GlassGlobals();
        }

        private void OnDisable()
        {
            RestoreDeskLampBaseline();
            ResetB02GlassGlobals();
        }

        public void ForceHideB02SilhouetteForCutscene()
        {
            captureDemoActive = false;
            RestoreDeskLampBaseline();
            ResetB02GlassGlobals();
            if (scene?.B02Silhouette != null)
                scene.B02Silhouette.gameObject.SetActive(false);
            if (scene?.ReceptionGlassSilhouette != null)
                scene.ReceptionGlassSilhouette.SetActive(false);
            if (phase is SilhouettePhase.PresentStill or SilhouettePhase.AwareGaze or SilhouettePhase.Vanishing)
                phase = SilhouettePhase.Absent;
            currentDissolve = 1f;
            currentPresence = 0f;
        }

        public void SyncState(Investigation state)
        {
            if (scene == null || state == null) return;
            if (ExternalCutsceneOverride || captureDemoActive) return;

            // Core 04 CH01 B02 + DEC-V37-AN01-03:
            // Solid lit LanActor NEVER appears in 2012 Layer R or outside AN01 Act 1!
            var lan = scene.LanActor;
            if (lan != null)
            {
                lan.ReducedMotion = state.settings.reduceMotion;
                lan.SetHeldClipboardVisible(false);
                if (lan.receptionPen != null) lan.receptionPen.SetActive(false);
                if (lan.gameObject.activeSelf) lan.gameObject.SetActive(false);
            }
            scene.atmosphere?.SetPenWriting(false, Vector3.zero);

            bool eligibleB02 = state.chapter == "CH01" && state.layer == Reality.R &&
                               state.Happened("CH01-T02") && !state.Happened("CH01-T03");
            bool alreadyVanished = state.HasDreadEvent(DreadCatalog.B02SilhouetteVanished);

            var sil = scene.B02Silhouette;
            var glassLightObj = scene.ReceptionGlassSilhouette;

            if (!eligibleB02)
            {
                DeactivateSilhouette(SilhouettePhase.Absent, sil, glassLightObj);
                return;
            }

            if (alreadyVanished)
            {
                silhouetteVanishedPersisted = true;
                DeactivateSilhouette(SilhouettePhase.Vanished, sil, glassLightObj);
                return;
            }

            if (sil == null)
            {
                DeactivateSilhouette(SilhouettePhase.Absent, null, glassLightObj);
                return;
            }

            // If we are already actively staging this exact silhouette instance in B02, preserve live phase!
            if (sil == stagedSilhouette && phase is SilhouettePhase.PresentStill or SilhouettePhase.AwareGaze or SilhouettePhase.Vanishing)
                return;

            // Initialize fresh B02 PresentStill state behind the dusty reception glass
            stagedSilhouette = sil;
            phase = SilhouettePhase.PresentStill;
            glassStudiedFired = state.HasDreadEvent(DreadCatalog.B02GlassStudied);
            silhouetteVanishedPersisted = false;
            gazeStudyTimer = 0f;
            awareElapsed = 0f;
            lookedAwayTimer = 0f;
            torchHoldTimer = 0f;
            currentTorchGlare = 0f;
            vanishElapsed = 0f;
            vanishDuration = StandardVanishSeconds;
            currentDissolve = 0f;
            currentPresence = 1f;

            standingPos = scene.LanSilhouettePoint != null ? scene.LanSilhouettePoint.position : DefaultStandingPos;
            retreatEndPos = standingPos + RetreatOffset;
            vanishStartPos = standingPos;
            vanishStartYaw = InitialYawDeg;

            CacheBoothLights(glassLightObj);
            if (glassLightObj != null)
            {
                glassLightObj.SetActive(true);
                glassLightObj.transform.position = BacklightWorldPos;
                if (glassSilhouetteLight != null)
                    glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity;
            }

            sil.transform.SetPositionAndRotation(standingPos, Quaternion.Euler(0f, InitialYawDeg, 0f));
            sil.gameObject.SetActive(true);
            sil.ResetPose(state.settings.reduceMotion);
            sil.SetHeadTurnTarget(0f, state.settings.reduceMotion ? 0f : 6.5f, instant: true);
            sil.SetVisualState(1f, 0f, BacklightWorldPos, warmRimStrength: BaseWarmRim, coolRimStrength: BaseCoolRim,
                isReducedMotion: state.settings.reduceMotion);
            sil.EvaluatePoseImmediate();

            Vector3 camRef = player?.Eye != null ? player.Eye.transform.position : new Vector3(4.2f, 1.60f, -6.2f);
            UpdateGlassCoupling(camRef, standingPos, mistStrength: 0.65f, torchGlare: 0f);
        }

        private void DeactivateSilhouette(SilhouettePhase targetPhase, ReceptionSilhouetteActor sil, GameObject glassLightObj)
        {
            phase = targetPhase;
            stagedSilhouette = sil;
            currentDissolve = 1f;
            currentPresence = 0f;
            currentTorchGlare = 0f;
            RestoreDeskLampBaseline();
            ResetB02GlassGlobals();
            if (sil != null && sil.gameObject.activeSelf)
                sil.gameObject.SetActive(false);
            if (glassLightObj != null && glassLightObj.activeSelf)
                glassLightObj.SetActive(false);
        }

        private void CacheBoothLights(GameObject glassLightObj)
        {
            if (glassLightObj != null && glassSilhouetteLight == null)
            {
                glassSilhouetteLight = glassLightObj.GetComponent<Light>();
                if (glassSilhouetteLight != null)
                    glassSilhouetteBaseIntensity = Mathf.Max(1.35f, glassSilhouetteLight.intensity);
            }
            if (deskLampCached && deskLampR != null) return;
            deskLampR = null;
            if (glassLightObj != null && glassLightObj.transform.root != null)
            {
                foreach (var l in glassLightObj.transform.root.GetComponentsInChildren<Light>(true))
                {
                    if (l != null && string.Equals(l.gameObject.name, "Reception desk lamp warm glow", StringComparison.Ordinal))
                    {
                        deskLampR = l;
                        deskLampRBaseIntensity = l.intensity;
                        deskLampCached = true;
                        break;
                    }
                }
            }
        }

        private void RestoreDeskLampBaseline()
        {
            if (deskLampCached && deskLampR != null)
                deskLampR.intensity = deskLampRBaseIntensity;
        }

        private static void ResetB02GlassGlobals()
        {
            Shader.SetGlobalFloat(IdB02Mist, 0f);
            Shader.SetGlobalVector(IdB02GlassPos, Vector4.zero);
        }

        private void Update()
        {
            if (ExternalCutsceneOverride || captureDemoActive || stagedSilhouette == null || player == null) return;
            if (phase is SilhouettePhase.Absent or SilhouettePhase.Vanished) return;

            var state = stateGetter?.Invoke();
            if (state == null || state.chapter != "CH01" || state.layer != Reality.R || state.Happened("CH01-T03"))
            {
                DeactivateSilhouette(SilhouettePhase.Absent, stagedSilhouette, scene?.ReceptionGlassSilhouette);
                return;
            }

            if (phase == SilhouettePhase.Vanishing)
            {
                TickVanishing(state);
                return;
            }

            TickObservationAndTriggers(state);
        }

        private void TickObservationAndTriggers(Investigation state)
        {
            if (player.Eye == null) return;
            bool reduced = state.settings.reduceMotion;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            Vector3 eyePos = player.Eye.transform.position;
            Vector3 eyeFwd = player.Eye.transform.forward;
            Vector3 feet = player.Feet;

            // Keep glass backlight & silhouette projection updated even if input is temporarily paused
            Vector3 silHeadPos = standingPos + new Vector3(0f, SilhouetteHeadHeightOffset, 0f);
            Vector3 toSil = silHeadPos - eyePos;
            float distToSil = toSil.magnitude;
            float alignSil = distToSil > 0.05f ? Vector3.Dot(eyeFwd, toSil / distToSil) : 0f;

            Vector2 feet2 = new(feet.x, feet.z);
            Vector2 glass2 = new(GlassFocalPoint.x, GlassFocalPoint.z);
            float horizDistToGlass = Vector2.Distance(feet2, glass2);

            bool hasSightToGlass = distToSil < 13.5f && alignSil > 0.45f && HasClearViewToBooth(eyePos, silHeadPos);
            bool torchAimed = player.CanPlay && player.IsTorchOn && hasSightToGlass && alignSil > 0.78f && distToSil < 9.5f;

            // Flashlight glare on dusty 2012 glass + subtle backstage backlight recoil under direct beam
            float targetGlare = torchAimed ? Mathf.InverseLerp(9.5f, 3.6f, distToSil) : 0f;
            currentTorchGlare = Mathf.Lerp(currentTorchGlare, targetGlare, 1f - Mathf.Exp(-dt * 5.2f));

            float proxDim = Mathf.Lerp(1.0f, 0.84f, Mathf.InverseLerp(5.4f, ApproachTriggerDist, horizDistToGlass));
            float breath = reduced ? 1f : (0.96f + 0.04f * Mathf.Sin(Time.time * 1.15f));
            float torchRecoil = Mathf.Lerp(1.0f, 0.52f, currentTorchGlare);

            if (glassSilhouetteLight != null)
            {
                float targetInt = glassSilhouetteBaseIntensity * proxDim * breath * torchRecoil;
                glassSilhouetteLight.intensity = Mathf.Lerp(glassSilhouetteLight.intensity, targetInt, 1f - Mathf.Exp(-dt * 4.5f));
            }

            float warmRim = Mathf.Lerp(BaseWarmRim, BaseWarmRim * 0.55f, currentTorchGlare) * proxDim;
            float coolRim = Mathf.Lerp(BaseCoolRim, BaseCoolRim * 0.65f, currentTorchGlare) * proxDim;
            stagedSilhouette.SetVisualState(1f, 0f, BacklightWorldPos, warmRim, coolRim, reduced);
            UpdateGlassCoupling(eyePos, standingPos, mistStrength: Mathf.Lerp(0.65f, 0.88f, currentTorchGlare), torchGlare: currentTorchGlare);

            // Evaluate gameplay triggers only when player has live FPS control (never vanish behind a modal or during static POV shots)
            if (!player.CanPlay || (suppressionCheck != null && suppressionCheck()))
                return;

            // 1. Flank / counter-end peek guard (immediate fast vanish so player can never flank behind the counter!)
            bool flankingCounter =
                feet.z > -7.4f && (
                    feet.x < 2.38f ||
                    (feet.x < 2.82f && feet.z < -4.10f) ||
                    (feet.x < 2.82f && feet.z > -1.95f) ||
                    (feet.z > -1.05f && feet.x < 4.75f));
            if (flankingCounter)
            {
                BeginVanishing(state, FastVanishSeconds);
                return;
            }

            // 2. Primary Approach Trigger (stepping toward the reception counter from mid-lobby)
            bool inApproachZone =
                horizDistToGlass <= ApproachTriggerDist ||
                (feet.x < 3.62f && feet.z > -5.30f && feet.z < -0.60f);
            if (inApproachZone)
            {
                BeginVanishing(state, reduced ? ReducedMotionVanishSeconds : StandardVanishSeconds);
                return;
            }

            // 3. Direct Flashlight Scrutiny at medium range -> refuses scrutiny and vanishes
            if (torchAimed && horizDistToGlass < 5.6f)
            {
                torchHoldTimer += dt;
                if (torchHoldTimer >= TorchScrutinyThresholdSeconds)
                {
                    BeginVanishing(state, reduced ? ReducedMotionVanishSeconds : 0.86f);
                    return;
                }
            }
            else
            {
                torchHoldTimer = Mathf.Max(0f, torchHoldTimer - dt * 1.4f);
            }

            // 4. PresentStill -> AwareGaze (uncanny head-only turn when player locks gaze inside/entering lobby!)
            if (phase == SilhouettePhase.PresentStill)
            {
                if (feet.z > -12.8f && hasSightToGlass && alignSil > 0.62f)
                {
                    gazeStudyTimer += dt;
                    if (gazeStudyTimer >= GazeStudyThresholdSeconds)
                        EnterAwareGaze(state, eyePos);
                }
                else
                {
                    gazeStudyTimer = Mathf.Max(0f, gazeStudyTimer - dt * 0.7f);
                }
            }
            else if (phase == SilhouettePhase.AwareGaze)
            {
                awareElapsed += dt;
                if (!reduced)
                    AimSilhouetteHeadToward(eyePos);

                // 5. "P.T. Blink": after locking eyes inside lobby, looking clearly away lets it slip away right out of view
                if (awareElapsed >= 0.75f && feet.z > -7.5f && alignSil < 0.22f)
                {
                    lookedAwayTimer += dt;
                    if (lookedAwayTimer >= 0.22f)
                    {
                        BeginVanishing(state, reduced ? ReducedMotionVanishSeconds : 0.46f);
                        return;
                    }
                }
                else
                {
                    lookedAwayTimer = Mathf.Max(0f, lookedAwayTimer - dt * 2.0f);
                }
            }
        }

        private void EnterAwareGaze(Investigation state, Vector3 eyePos)
        {
            phase = SilhouettePhase.AwareGaze;
            awareElapsed = 0f;
            lookedAwayTimer = 0f;

            if (!state.settings.reduceMotion)
                AimSilhouetteHeadToward(eyePos);

            scene.atmosphere?.PulseAmbienceDip(0.95f, 0.76f);
            scene.atmosphere?.From("b02SilhouetteNotice", standingPos + new Vector3(0f, 1.42f, 0f), 0.78f);
            horrorDirector?.NotifyParanoiaPulse(0.55f);
            horrorDirector?.TriggerFlashlightEmiSag(0.30f, 0.55f);

            if (!glassStudiedFired)
            {
                glassStudiedFired = true;
                onGlassStudied?.Invoke();
            }
        }

        private void AimSilhouetteHeadToward(Vector3 worldEyePos)
        {
            if (stagedSilhouette == null) return;
            Vector3 headOrigin = stagedSilhouette.transform.position + new Vector3(0f, SilhouetteHeadHeightOffset, 0f);
            Vector3 localDir = stagedSilhouette.transform.InverseTransformDirection((worldEyePos - headOrigin).normalized);
            float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -38f, 38f);
            float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.8f, 0.8f)) * Mathf.Rad2Deg, -10f, 10f);
            stagedSilhouette.SetHeadTurnTarget(yaw, pitch, instant: false);
        }

        private void BeginVanishing(Investigation state, float durationSeconds)
        {
            if (phase == SilhouettePhase.Vanishing || phase == SilhouettePhase.Vanished) return;
            bool reduced = state.settings.reduceMotion;

            phase = SilhouettePhase.Vanishing;
            vanishElapsed = 0f;
            vanishDuration = Mathf.Max(0.24f, reduced ? ReducedMotionVanishSeconds : durationSeconds);
            vanishStartPos = stagedSilhouette.transform.position;
            vanishStartYaw = stagedSilhouette.transform.eulerAngles.y;

            if (!reduced)
            {
                stagedSilhouette.SetHeadTurnTarget(22f, 4f, instant: false);
                stagedSilhouette.SetRetreatMotion(0.32f, restartStep: true);
            }

            // Whisper-subtle booth-interior foley + brief ambient hush + lingering aftermath into AN01 (zero jumpscare!)
            scene.atmosphere?.PulseAmbienceDip(1.30f, 0.44f);
            scene.atmosphere?.From("b02SilhouetteVanish", standingPos + new Vector3(-0.18f, 0.85f, 0.10f), 0.86f);
            horrorDirector?.NotifyPeakEvent(DreadCatalog.B02SilhouetteVanished, 0.74f, aftermathSeconds: 26f, triggerDeadAir: false, emiSag: true);
            if (state.settings.sfxCaptions)
                ui?.Caption("[Sau ô kính quầy tiếp nhận có tiếng vải khẽ lướt rồi lặng bặt.]", 3.4f);

            if (!silhouetteVanishedPersisted)
            {
                silhouetteVanishedPersisted = true;
                onSilhouetteVanished?.Invoke();
            }

            // Immediate hard proximity guarantee: if player is already <= 1.78m from glass on vanish trigger,
            // dissolve completely with zero 1-frame close-up flash!
            if (player != null)
            {
                Vector2 feet2 = new(player.Feet.x, player.Feet.z);
                Vector2 glass2 = new(GlassFocalPoint.x, GlassFocalPoint.z);
                if (Vector2.Distance(feet2, glass2) <= HardVanishCompleteDist)
                    DeactivateSilhouette(SilhouettePhase.Vanished, stagedSilhouette, scene?.ReceptionGlassSilhouette);
            }
        }

        private void TickVanishing(Investigation state)
        {
            bool reduced = state.settings.reduceMotion;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            vanishElapsed += dt;

            float u = Mathf.Clamp01(vanishElapsed / vanishDuration);
            float eased = Mathf.SmoothStep(0f, 1f, u);

            // Hard proximity floor: physically guarantees complete vanish BEFORE player reaches 1.78m from glass even at full sprint!
            Vector2 feet2 = new(player.Feet.x, player.Feet.z);
            Vector2 glass2 = new(GlassFocalPoint.x, GlassFocalPoint.z);
            float horizDistToGlass = Vector2.Distance(feet2, glass2);
            float proximityFloor = Mathf.InverseLerp(HardVanishStartDist, HardVanishCompleteDist, horizDistToGlass);

            float timeDissolve = reduced ? eased : Mathf.SmoothStep(0.06f, 0.96f, u);
            currentDissolve = Mathf.Clamp01(Mathf.Max(timeDissolve, proximityFloor));
            currentPresence = 1f - Mathf.SmoothStep(0.62f, 1.0f, currentDissolve);

            if (!reduced)
            {
                float moveK = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 1.15f));
                Vector3 pos = Vector3.Lerp(vanishStartPos, retreatEndPos, moveK);
                float yaw = Mathf.LerpAngle(vanishStartYaw, RetreatYawDeg, moveK);
                stagedSilhouette.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
                stagedSilhouette.SetRetreatMotion(Mathf.Lerp(0.32f, 0.62f, moveK));
            }

            float warmRim = BaseWarmRim * (1f - Mathf.SmoothStep(0f, 0.72f, currentDissolve));
            float coolRim = BaseCoolRim * (1f - Mathf.SmoothStep(0f, 0.72f, currentDissolve));
            stagedSilhouette.SetVisualState(currentPresence, currentDissolve, BacklightWorldPos, warmRim, coolRim, reduced);

            // Backstage spill smoothly dies down to zero as the presence evaporates
            if (glassSilhouetteLight != null)
                glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity * Mathf.Pow(1f - currentDissolve, 1.55f);

            // One subtle non-strobe tungsten filament micro-sag on the green desk lamp (disabled in ReducedMotion!)
            if (!reduced && deskLampCached && deskLampR != null)
            {
                float sagU = Mathf.Clamp01(vanishElapsed / 0.48f);
                float sag = sagU < 1f ? Mathf.Sin(sagU * Mathf.PI) : 0f;
                deskLampR.intensity = deskLampRBaseIntensity * (1f - 0.24f * sag);
            }

            // Glass mist swells faintly for a heartbeat as shadow dissolves, then clears completely!
            float mistBell = currentDissolve < 0.35f
                ? Mathf.Lerp(0.72f, 0.88f, currentDissolve / 0.35f)
                : Mathf.Lerp(0.88f, 0f, (currentDissolve - 0.35f) / 0.65f);
            Vector3 eyePos = player.Eye != null ? player.Eye.transform.position : new Vector3(4.2f, 1.60f, -6.2f);
            UpdateGlassCoupling(eyePos, stagedSilhouette.transform.position, mistBell, currentTorchGlare * (1f - currentDissolve));

            if (currentDissolve >= 0.995f || u >= 1f)
            {
                DeactivateSilhouette(SilhouettePhase.Vanished, stagedSilhouette, scene?.ReceptionGlassSilhouette);
            }
        }

        private static bool HasClearViewToBooth(Vector3 eyePos, Vector3 targetPos)
        {
            Vector3 delta = targetPos - eyePos;
            float dist = delta.magnitude;
            if (dist < 0.05f) return true;
            if (Physics.Raycast(eyePos, delta / dist, out var hit, dist - 0.15f,
                HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
            {
                // Allow hits at/behind the reception glass plane itself (x <= 2.18), block exterior brick walls/jambs!
                return hit.point.x <= 2.18f && hit.point.z >= -4.8f && hit.point.z <= -1.2f;
            }
            return true;
        }

        private static void UpdateGlassCoupling(Vector3 camPos, Vector3 silPos, float mistStrength, float torchGlare)
        {
            Vector3 chest = silPos + new Vector3(0f, SilhouetteChestHeightOffset, 0f);
            float denom = chest.x - camPos.x;
            float paneZ = -3.24f;
            float paneY = 1.64f;
            if (Mathf.Abs(denom) > 0.05f)
            {
                float t = Mathf.Clamp01((GlassPlaneX - camPos.x) / denom);
                paneZ = Mathf.Clamp(Mathf.Lerp(camPos.z, chest.z, t), -4.42f, -2.06f);
                paneY = Mathf.Clamp(Mathf.Lerp(camPos.y, chest.y, t), 1.24f, 2.16f);
            }
            Shader.SetGlobalFloat(IdB02Mist, Mathf.Clamp01(mistStrength));
            Shader.SetGlobalVector(IdB02GlassPos, new Vector4(paneZ, paneY, Mathf.Clamp01(torchGlare), 0f));
        }

        /// <summary>
        /// Deterministic visual capture &amp; QA preview hook (zero mutation of save data).
        /// stage: "Still" | "AwareGaze" | "TorchGlare" | "MidVanish" | "Vanished" | "Release"
        /// </summary>
        internal void SetCaptureDemoState(string stage, Vector3 cameraPos, bool reducedMotion = false)
        {
            if (scene == null) return;
            var sil = scene.B02Silhouette;
            var glassLightObj = scene.ReceptionGlassSilhouette;

            if (stage == "Release")
            {
                captureDemoActive = false;
                RestoreDeskLampBaseline();
                ResetB02GlassGlobals();
                var st = stateGetter?.Invoke();
                if (st != null) SyncState(st);
                return;
            }

            captureDemoActive = true;
            if (scene.LanActor != null) scene.LanActor.gameObject.SetActive(false);
            CacheBoothLights(glassLightObj);
            standingPos = scene.LanSilhouettePoint != null ? scene.LanSilhouettePoint.position : DefaultStandingPos;
            retreatEndPos = standingPos + RetreatOffset;

            if (sil == null || stage == "Vanished")
            {
                DeactivateSilhouette(SilhouettePhase.Vanished, sil, glassLightObj);
                return;
            }

            stagedSilhouette = sil;
            sil.gameObject.SetActive(true);
            if (glassLightObj != null)
            {
                glassLightObj.SetActive(true);
                glassLightObj.transform.position = BacklightWorldPos;
            }
            sil.ResetPose(reducedMotion);

            switch (stage)
            {
                case "Still":
                    phase = SilhouettePhase.PresentStill;
                    currentDissolve = 0f;
                    currentPresence = 1f;
                    sil.transform.SetPositionAndRotation(standingPos, Quaternion.Euler(0f, InitialYawDeg, 0f));
                    sil.SetHeadTurnTarget(0f, 6.5f, instant: true);
                    sil.SetVisualState(1f, 0f, BacklightWorldPos, BaseWarmRim, BaseCoolRim, reducedMotion);
                    if (glassSilhouetteLight != null) glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity;
                    UpdateGlassCoupling(cameraPos, standingPos, 0.65f, 0f);
                    break;

                case "AwareGaze":
                    phase = SilhouettePhase.AwareGaze;
                    currentDissolve = 0f;
                    currentPresence = 1f;
                    sil.transform.SetPositionAndRotation(standingPos, Quaternion.Euler(0f, InitialYawDeg, 0f));
                    Vector3 headOrigin = standingPos + new Vector3(0f, SilhouetteHeadHeightOffset, 0f);
                    Vector3 localDir = sil.transform.InverseTransformDirection((cameraPos - headOrigin).normalized);
                    float yaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg, -38f, 38f);
                    float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.8f, 0.8f)) * Mathf.Rad2Deg, -10f, 10f);
                    sil.SetHeadTurnTarget(yaw, pitch, instant: true);
                    sil.SetVisualState(1f, 0f, BacklightWorldPos, BaseWarmRim * 1.05f, BaseCoolRim * 1.08f, reducedMotion);
                    if (glassSilhouetteLight != null) glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity * 0.96f;
                    UpdateGlassCoupling(cameraPos, standingPos, 0.68f, 0f);
                    break;

                case "TorchGlare":
                    phase = SilhouettePhase.AwareGaze;
                    currentDissolve = 0f;
                    currentPresence = 1f;
                    sil.transform.SetPositionAndRotation(standingPos, Quaternion.Euler(0f, InitialYawDeg, 0f));
                    sil.SetHeadTurnTarget(-18f, 2f, instant: true);
                    sil.SetVisualState(1f, 0f, BacklightWorldPos, BaseWarmRim * 0.55f, BaseCoolRim * 0.65f, reducedMotion);
                    if (glassSilhouetteLight != null) glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity * 0.56f;
                    UpdateGlassCoupling(cameraPos, standingPos, 0.88f, 0.88f);
                    break;

                case "MidVanish":
                    phase = SilhouettePhase.Vanishing;
                    currentDissolve = 0.42f;
                    currentPresence = 0.94f;
                    Vector3 midPos = Vector3.Lerp(standingPos, retreatEndPos, 0.46f);
                    sil.transform.SetPositionAndRotation(midPos, Quaternion.Euler(0f, Mathf.LerpAngle(InitialYawDeg, RetreatYawDeg, 0.46f), 0f));
                    sil.SetHeadTurnTarget(18f, 4f, instant: true);
                    sil.SetRetreatMotion(0.46f, restartStep: false);
                    sil.SetVisualState(currentPresence, currentDissolve, BacklightWorldPos, BaseWarmRim * 0.48f, BaseCoolRim * 0.52f, reducedMotion);
                    if (glassSilhouetteLight != null) glassSilhouetteLight.intensity = glassSilhouetteBaseIntensity * 0.46f;
                    UpdateGlassCoupling(cameraPos, midPos, 0.58f, 0f);
                    break;
            }
            sil.EvaluatePoseImmediate();
        }

        /// <summary>
        /// Deterministic QA probe: triggers the genuine approach/vanish transition immediately and lets Update advance it.
        /// </summary>
        internal bool TriggerApproachVanishForQA(Investigation state)
        {
            if (state == null || stagedSilhouette == null ||
                phase is not (SilhouettePhase.PresentStill or SilhouettePhase.AwareGaze))
                return false;
            BeginVanishing(state, state.settings.reduceMotion ? ReducedMotionVanishSeconds : StandardVanishSeconds);
            return true;
        }

        public void ReactToReceptionDrawer()
        {
            // Chair is empty after Act 1 Empty Chair Twist; opening the drawer emits only an eerie distant pen click.
            if (scene?.atmosphere != null)
                scene.atmosphere.From("clockTick", new Vector3(0.41f, 1.15f, -3.23f), 0.45f);
        }

        public void AcknowledgeBoard()
        {
            // Chair is empty after Act 1 Empty Chair Twist.
        }

        public void PlayOptionalLine(string lineId, string speaker, string text, float warm, float concern, float sorrow)
        {
            // Optional memory echo line delivered cleanly in free FPS with zero camera hijack.
            if (!string.IsNullOrWhiteSpace(text))
                voice?.Speak(lineId, speaker, text, scene?.LanVoiceAnchor, null);
        }

        public void StartEncounter(Func<string, (string speaker, string text)> lineLookup)
        {
            // Non-cinematic audio-only echo fallback retained strictly for legacy QA/Benchmark callers (0 camera takeover).
            StopEncounter(false);
            legacyEchoRoutine = StartCoroutine(PlayAudioEchoFallback(lineLookup));
        }

        private IEnumerator PlayAudioEchoFallback(Func<string, (string speaker, string text)> lineLookup)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            if (lineLookup != null && voice != null)
            {
                var (sp, tx) = lineLookup("CH01-D03");
                if (!string.IsNullOrWhiteSpace(tx))
                {
                    bool done = false;
                    voice.Speak("CH01-D03", sp, tx, scene?.LanVoiceAnchor, null, onComplete: _ => done = true);
                    while (!done) yield return null;
                }
            }
            legacyEchoRoutine = null;
        }

        public void StopEncounter(bool keepMotifQuietly)
        {
            if (legacyEchoRoutine != null) { StopCoroutine(legacyEchoRoutine); legacyEchoRoutine = null; }
            if (!keepMotifQuietly) voice?.SetLanMotif(false);
        }

        internal void RecordReceptionMemoryTranscript(Func<string, (string speaker, string text)> lineLookup)
        {
            if (voice == null || lineLookup == null) return;
            foreach (string id in CanonicalReceptionTranscriptIds)
            {
                var (speaker, text) = lineLookup(id);
                if (!string.IsNullOrWhiteSpace(text))
                    voice.RecordTranscriptOnly(id, speaker, text);
            }
        }
    }
}
