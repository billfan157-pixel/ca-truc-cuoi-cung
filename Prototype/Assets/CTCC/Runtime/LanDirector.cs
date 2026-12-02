using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Stages Lan's CH01 reception glass presence in B02 (parallax silhouette + voluntary study shift).
    /// Director's Cut v2.0 (DEC-V37-AN01-02): The 4-shot RPG dialogue cutscene (PlayCinematicSequence)
    /// is completely retired. Lan's haunting appearance, single chilling line, and Empty Chair Twist
    /// are directed inside AnchorCinematicDirector's 11-shot AN01 Act 1 cutscene, leaving the 2005
    /// reception chair eerily vacant once control returns to Minh.
    /// </summary>
    public sealed class LanDirector : MonoBehaviour
    {
        private enum ReceptionPose { Absent, BehindGlass }

        private static readonly string[] CanonicalReceptionTranscriptIds =
        {
            "CH01-D03", "CH01-D03b", "CH01-D03c", "CH01-D04", "CH01-D04c",
            "CH01-D05", "CH01-D05b", "CH01-D05c", "CH01-D07", "CH01-D07b",
        };

        private HospitalScene scene;
        private VoiceDirector voice;
        private FirstPerson player;
        private HospitalUI ui;
        private Func<Investigation> stateGetter;
        private Func<bool> suppressionCheck;
        private Action onGlassStudied;
        private Action onRecognizedMinh;
        private Func<string, (string speaker, string text)> defaultLineLookup;

        private CharacterActor stagedActor;
        private ReceptionPose pose;
        private Coroutine glassPass;
        private Coroutine legacyEchoRoutine;

        private bool glassPassPlayed;
        private bool glassStudiedFired;
        private bool lookedAtGlassOnce;
        private bool glancedAwayFromGlass;
        private float glassStudyTimer;
        private Vector3 silhouetteBasePos;
        private Light glassSilhouetteLight;
        private float glassSilhouetteBaseIntensity;

        internal static IEnumerable<string> EncounterLineIds() => CanonicalReceptionTranscriptIds;

        public bool IsEncounterRunning => legacyEchoRoutine != null;
        public bool IsCinematicActive => false;
        public bool SuppressAmbientPenLoop { get; set; }
        public bool ExternalCutsceneOverride { get; set; }

        private Transform MinhEye => player?.Eye != null ? player.Eye.transform : null;

        public void Initialize(
            HospitalScene world,
            VoiceDirector voiceDirector,
            FirstPerson fps,
            HospitalUI interfaceUi = null,
            Func<Investigation> getState = null,
            Func<bool> isSuppressed = null,
            Action glassStudiedCallback = null,
            Action recognizedCallback = null,
            Func<string, (string speaker, string text)> lineLookup = null)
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
        }

        public void SyncState(Investigation state)
        {
            if (scene == null || state == null) return;
            if (ExternalCutsceneOverride) return;

            var lan = scene.LanActor;
            var glassLight = scene.ReceptionGlassSilhouette;

            // Director's Cut v2.0 (Empty Chair Twist):
            // Lan's shadowy profile shifts behind the dark 2012 glass before AN01 (B02).
            // Once CH01-T03/T04 finishes, her chair in 2005 Layer B is eerily EMPTY (Absent)!
            var next = ReceptionPose.Absent;
            if (state.chapter == "CH01" && state.layer == Reality.R &&
                state.Happened("CH01-T02") && !state.Happened("CH01-T03"))
            {
                next = ReceptionPose.BehindGlass;
            }

            if (glassLight != null)
            {
                glassLight.SetActive(next == ReceptionPose.BehindGlass);
                if (glassSilhouetteLight == null)
                {
                    glassSilhouetteLight = glassLight.GetComponent<Light>();
                    if (glassSilhouetteLight != null) glassSilhouetteBaseIntensity = glassSilhouetteLight.intensity;
                }
            }
            if (lan == null)
            {
                scene.atmosphere?.SetPenWriting(false, Vector3.zero);
                return;
            }
            lan.ReducedMotion = state.settings.reduceMotion;

            // Outside active AN01 cutscene, no ambient pen writing loop plays at an empty chair.
            scene.atmosphere?.SetPenWriting(false, Vector3.zero);

            if (lan == stagedActor && next == pose) return;

            StopSecondaryRoutines();
            glassPassPlayed = false;
            glassStudiedFired = state.HasDreadEvent(DreadCatalog.B02GlassStudied);
            lookedAtGlassOnce = false;
            glancedAwayFromGlass = false;
            glassStudyTimer = 0f;
            stagedActor = lan;
            pose = next;
            lan.gameObject.SetActive(pose != ReceptionPose.Absent);
            lan.SetHeldClipboardVisible(false);
            if (lan.receptionPen != null) lan.receptionPen.SetActive(false);
            if (pose == ReceptionPose.Absent) return;

            var mark = scene.LanSilhouettePoint != null ? scene.LanSilhouettePoint : scene.LanDeskPoint;
            if (mark != null)
            {
                lan.transform.SetPositionAndRotation(mark.position, mark.rotation);
                silhouetteBasePos = mark.position;
            }
            lan.EnableCloseUpAversion = false;
            lan.SetExpression(0.12f, 0.18f, 0.08f);
            lan.LookTarget = null;
            lan.GazeYawBias = lan.GazePitchBias = 0f;
            lan.PlayAction("Lan_IdleDesk", 0.20f);
        }

        private void StopSecondaryRoutines()
        {
            if (glassPass != null) { StopCoroutine(glassPass); glassPass = null; }
        }

        private void Update()
        {
            if (ExternalCutsceneOverride || stagedActor == null || player == null) return;
            if (pose == ReceptionPose.BehindGlass)
                TickBehindGlassAnomaly();
        }

        private void TickBehindGlassAnomaly()
        {
            if (!player.CanPlay || player.Eye == null) return;
            Vector3 feet = player.Feet;
            Vector3 glassFocus = new Vector3(0.55f, 1.50f, -2.75f);
            Vector3 toGlass = glassFocus - player.Eye.transform.position;
            float dist = toGlass.magnitude;
            float align = dist > 0.05f ? Vector3.Dot(player.Eye.transform.forward, toGlass / dist) : 0f;

            if (glassSilhouetteLight != null)
            {
                bool torchAimed = player.IsTorchOn && align > 0.78f && dist < 12.5f;
                float targetIntensity = torchAimed ? glassSilhouetteBaseIntensity * 0.62f : glassSilhouetteBaseIntensity;
                glassSilhouetteLight.intensity = Mathf.Lerp(glassSilhouetteLight.intensity, targetIntensity, Time.deltaTime * 4.5f);
            }

            if (!glassPassPlayed && !stagedActor.ReducedMotion && feet.z > -15.5f && feet.z < -4.2f)
            {
                float lagZ = Mathf.Clamp((feet.x - 4.0f) * -0.028f, -0.14f, 0.14f);
                Vector3 desired = silhouetteBasePos + new Vector3(0f, 0f, lagZ);
                stagedActor.transform.position = Vector3.Lerp(stagedActor.transform.position, desired, Time.deltaTime * 1.8f);
            }

            if (feet.z > -12.2f && feet.z < -4.6f && align > 0.70f)
            {
                lookedAtGlassOnce = true;
                glassStudyTimer += Time.deltaTime;
                if (!glassStudiedFired && glassStudyTimer >= 0.95f)
                {
                    glassStudiedFired = true;
                    onGlassStudied?.Invoke();
                }
            }
            else if (lookedAtGlassOnce && align < 0.44f)
            {
                glancedAwayFromGlass = true;
            }

            if (glassPassPlayed) return;
            bool inApproach = feet.z >= -8.1f && feet.z <= -4.0f && feet.x >= 2.4f && feet.x <= 6.0f;
            bool glancedBack = glancedAwayFromGlass && align > 0.72f && feet.z > -12.5f && feet.z < -4.2f;
            if (!inApproach && !glancedBack) return;

            glassPassPlayed = true;
            scene.atmosphere?.From("distantSteps", new Vector3(0.6f, 0.8f, -2.9f), 0.34f);
            if (!stagedActor.ReducedMotion)
                glassPass = StartCoroutine(CrossBehindGlass(stagedActor));
        }

        private IEnumerator CrossBehindGlass(CharacterActor lan)
        {
            Vector3 start = lan.transform.position;
            Vector3 end = start + lan.transform.forward * 0.82f;
            lan.PlayAction("Lan_StepOut", 0.14f, restart: true);
            const float seconds = 0.68f;
            for (float elapsed = 0f; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                lan.transform.position = Vector3.Lerp(start, end, elapsed / seconds);
                yield return null;
            }
            lan.transform.position = end;
            lan.PlayAction("Lan_IdleDesk", 0.22f);
            glassPass = null;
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
            StopSecondaryRoutines();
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
