using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPerson : MonoBehaviour
    {
        internal const float WalkSpeed = 2.2f;
        internal const float WalkStrideMeters = 1.16f;   // ~1.90 steps/s natural investigative human walk (DEC-AUDIO-AAA-03)
        internal const float RunStrideMeters = 1.52f;    // ~2.76 steps/s realistic urgent sprint
        internal const float CrouchStrideMeters = 0.90f; // ~1.33 steps/s quiet deliberate stealth
        internal static float MovementDeltaTime => Mathf.Min(Time.deltaTime, 0.045f);

        private CharacterController capsule;
        private Camera eye;
        private Transform torchPivot;
        private Light torch;
        private Light torchFlood;
        private Light torchSpill;
        private Light torchBounceProxy;
        private Transform torchBouncePivot;
        private Vector3 torchBounceSmoothedPos;
        private Color torchBounceSmoothedColor = new Color(1.0f, 0.90f, 0.72f);
        private float torchBounceSmoothedIntensity;
        private float torchBounceSmoothedRange = 3.2f;
        private bool torchBounceInitialized;
        private Texture2D torchCookie;
        private Texture2D torchFloodCookie;
        private Texture2D proceduralLensDirt;
        private MeshRenderer torchBeamRenderer;
        private Material torchBeamMat;
        private Mesh torchBeamMesh;
        private static readonly int IdConeTop = Shader.PropertyToID("_ConeTop");
        private static readonly int IdConeBottom = Shader.PropertyToID("_ConeBottom");
        private static readonly int IdBeamTint = Shader.PropertyToID("_Tint");
        private static readonly int IdGlobalTorchPos = Shader.PropertyToID("_CtccTorchPos");
        private static readonly int IdGlobalTorchDir = Shader.PropertyToID("_CtccTorchDir");
        private static readonly int IdGlobalTorchInt = Shader.PropertyToID("_CtccTorchIntensity");
        private static readonly int IdBaseColorProp = Shader.PropertyToID("_BaseColor");
        private static readonly int IdLegacyColorProp = Shader.PropertyToID("_Color");
        private float torchWallPullback;
        private AudioSource footfalls;
        private EnvironmentalAudio audioBus;
        private VisitSettings settings;
        private Vector3 currentVelocity;
        private float verticalSpeed, pitch, breathAfter, stepTravel, bobPhase;
        private float torchLagX, torchLagY;
        private float torchCloseAtten = 1f;
        private float torchEquipBlend;
        private float stamina = 7f;
        private float staminaExhaustedUntil;
        private bool warnedBattery60, warnedBattery25;
        private bool focusToggleActive;
        private float focusBlend;
        private bool torchOn;
        private bool leftFoot;
        private bool wasMovingFast;
        public bool ReportLayer { get; set; }
        public HorrorExperienceDirector HorrorDirector { get; set; }
        public int BatterySeconds => Mathf.CeilToInt(battery);
        public float StaminaRatio => Mathf.Clamp01(stamina / 7f);
        public bool IsStaminaExhausted => Time.unscaledTime < staminaExhaustedUntil;
        public bool IsFocusedObserving => focusBlend > 0.25f;
        public float FocusBlend01 => focusBlend;
        public Vector3 Velocity => currentVelocity;
        public System.Action<int> OnLowBatteryWarning { get; set; }
        public System.Action OnStaminaExhausted { get; set; }
        private float battery = 360f;
        public Vector3 Feet => transform.position;
        public Camera Eye => eye;
        public bool IsTorchOn => torchOn && battery > 0f;
        public const float MaxBreathHoldSeconds = 5.5f;
        private bool breathHoldToggle;
        private float breathHoldTimer;
        private float breathHoldCooldown;
        private bool qaBreathHoldOverride;
        private bool qaBreathHoldValue;

        public bool IsHoldingBreath { get; private set; }
        public bool IsCatchingBreath => breathHoldCooldown > 0f;
        public float BreathHoldRatio => Mathf.Clamp01(breathHoldTimer / MaxBreathHoldSeconds);
        public bool IsBreathingAudibly => !IsHoldingBreath && (StaminaRatio < 0.55f || IsCatchingBreath);

        internal void SetBreathHoldForQA(bool active, bool enableOverride = true)
        {
            qaBreathHoldOverride = enableOverride;
            qaBreathHoldValue = active;
            IsHoldingBreath = enableOverride && active;
            if (!enableOverride)
            {
                breathHoldToggle = false;
                breathHoldTimer = 0f;
                breathHoldCooldown = 0f;
            }
        }

        internal void SetStaminaForQA(float value)
        {
            stamina = Mathf.Clamp(value, 0f, 7f);
            breathAfter = Time.unscaledTime + 1.5f;
        }

        /// <summary>
        /// DEC-V42-DESIGN-NARR-01: Tactical Shadow Concealment — crouching motionless in darkness
        /// beside solid cover (shelf, desk, pillar, wall &lt;= 0.95 m) lowers visual silhouette cleanly.
        /// </summary>
        public bool IsShadowConcealed => !ReportLayer && IsCrouching && !IsTorchOn && !IsMoving && HasNearbySolidCover();

        public bool HasNearbySolidCover()
        {
            Vector3 origin = Feet + Vector3.up * 0.65f;
            const float coverDist = 0.95f;
            return Physics.Raycast(origin, Vector3.forward, coverDist, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(origin, Vector3.back, coverDist, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(origin, Vector3.left, coverDist, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(origin, Vector3.right, coverDist, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
        }

        internal void SetFocusToggleForQA(bool active)
        {
            focusToggleActive = active;
            focusBlend = active ? 1f : 0f;
            if (audioBus != null) audioBus.ListeningFocus01 = focusBlend;
            if (eye != null && settings != null)
            {
                float baseFov = Mathf.Clamp(settings.fov, 55f, 82f);
                eye.fieldOfView = active ? Mathf.Max(48f, baseFov - 9f) : baseFov;
            }
        }
        public bool IsShiningTorchAt(Vector3 worldPos, float maxDist = 16.5f)
        {
            if (!IsTorchOn || torchSuppressed || torchTemporarilyLowered || torchPivot == null) return false;
            Vector3 origin = torchPivot.position;
            Vector3 delta = worldPos - origin;
            float dist = delta.magnitude;
            if (dist < 0.25f || dist > maxDist) return false;
            if (Vector3.Angle(torchPivot.forward, delta / dist) > 28f) return false;
            return !Physics.Linecast(origin, worldPos, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
        }
        public float TorchIntensity => torch != null && torch.enabled ? torch.intensity : 0f;
        public float TorchBaseIntensity => Mathf.Min(11.6f, 10.4f + (settings != null ? settings.visibility : 0f) * 1.2f);
        public float TorchCloseAttenuation => torchCloseAtten;
        public float TorchRange => torch != null ? torch.range : 0f;
        public System.Func<bool, bool> OnTorchToggleRequested { get; set; }
        public bool CanPlay { get; set; }
        public bool LookSuppressed { get; set; }
        internal bool PropMovementLocked { get; set; }
        internal CharacterController BodyCapsule => capsule;
        public bool ExternalCameraControl { get; set; }
        public System.Func<Vector3, Vector3, Wr05FilterResult> BoundaryFilter { get; set; }
        public bool Wr05EngagedThisFrame { get; private set; }
        public bool IsCrouching => capsule != null && capsule.height < 1.35f;
        public bool IsRunning => currentVelocity.sqrMagnitude > 9.0f;
        public bool IsMoving => currentVelocity.sqrMagnitude > 0.05f;
        private readonly Collider[] nearby = new Collider[64];
        private SceneTarget focusedTarget;
        internal SceneTarget BeyondReach { get; private set; }

        public struct CameraPoseSnapshot
        {
            public Vector3 WorldPosition;
            public Quaternion WorldRotation;
            public Vector3 LocalPosition;
            public Quaternion BodyRotation;
            public float Pitch;
            public float Fov;
        }

        public CameraPoseSnapshot CaptureCameraPose() => new()
        {
            WorldPosition = eye != null ? eye.transform.position : transform.position + Vector3.up * 1.62f,
            WorldRotation = eye != null ? eye.transform.rotation : transform.rotation,
            LocalPosition = eye != null ? eye.transform.localPosition : Vector3.up * 1.62f,
            BodyRotation = transform.rotation,
            Pitch = pitch,
            Fov = eye != null ? eye.fieldOfView : 68f
        };

        public void RestoreCameraPose(CameraPoseSnapshot snap)
        {
            ExternalCameraControl = false;
            transform.rotation = snap.BodyRotation;
            pitch = Mathf.Clamp(snap.Pitch, -86f, 86f);
            if (eye != null)
            {
                eye.transform.localPosition = snap.LocalPosition;
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                eye.fieldOfView = Mathf.Clamp(settings != null ? settings.fov : snap.Fov, 55f, 82f);
            }
        }

        /// <summary>
        /// Seamlessly aligns player body yaw &amp; eye pitch toward a world look target on cutscene handoff
        /// (e.g., Act 3 CH01-T10 direct handoff facing straight down the dark North Corridor).
        /// </summary>
        public void ApplyHandoffLook(Vector3 worldLookTarget, float fov)
        {
            ExternalCameraControl = false;
            Vector3 eyePos = transform.position + Vector3.up * 1.62f;
            Vector3 dir = worldLookTarget - eyePos;
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                Vector3 euler = look.eulerAngles;
                transform.rotation = Quaternion.Euler(0f, euler.y, 0f);
                pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), -86f, 86f);
            }
            if (eye != null)
            {
                eye.transform.localPosition = Vector3.up * 1.62f;
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                eye.fieldOfView = Mathf.Clamp(settings != null ? settings.fov : fov, 55f, 82f);
            }
        }

        public void Initialize(Camera camera, EnvironmentalAudio bus)
        {
            capsule = GetComponent<CharacterController>();
            capsule.radius = HospitalScene.Radius;
            capsule.height = HospitalScene.Height;
            capsule.center = Vector3.up * (capsule.height * 0.5f);
            capsule.slopeLimit = 43f;
            capsule.stepOffset = 0.23f;
            capsule.skinWidth = 0.041f;
            capsule.minMoveDistance = 0f;

            eye = camera;
            camera.transform.SetParent(transform, false);
            camera.transform.localPosition = Vector3.up * 1.62f;
            camera.transform.localRotation = Quaternion.identity;

            // Left off-hand flashlight rig positioned slightly forward of the held key/hand zone so close cuffs & skin never blow out!
            torchPivot = new GameObject("Flashlight Hand Rig").transform;
            torchPivot.SetParent(eye.transform, false);
            torchPivot.localPosition = new Vector3(-0.18f, -0.15f, 0.30f);

            torchCookie = BuildFlashlightCookie();
            torchFloodCookie = BuildFlashlightSpillCookie();

            torch = torchPivot.gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            // Primary shadow-casting parabolic halogen core beam (DEC-WORLD-20 P1-7: crisp throw, zero white blowout!)
            torch.spotAngle = 48f;
            torch.innerSpotAngle = 16f;
            torch.color = new Color(1.0f, 0.935f, 0.815f);
            torch.range = 24.0f;
            torch.intensity = 10.4f;
            torch.cookie = torchCookie;
            torch.shadows = LightShadows.Soft;
            torch.shadowStrength = 0.86f;
            torch.shadowBias = 0.025f;
            torch.shadowNormalBias = 0.22f;
            torch.shadowNearPlane = 0.12f;
            torch.enabled = false;
            var torchUrp = torch.GetUniversalAdditionalLightData();
            if (torchUrp != null)
                torchUrp.softShadowQuality = SoftShadowQuality.Low;

            // Coaxial shadowless wide halogen reflector spill corona (dedicated hollow-center spill cookie prevents center double-stacking!)
            var floodGo = new GameObject("Flashlight Wide Flood");
            floodGo.transform.SetParent(torchPivot, false);
            floodGo.transform.localPosition = Vector3.zero;
            torchFlood = floodGo.AddComponent<Light>();
            torchFlood.type = LightType.Spot;
            torchFlood.spotAngle = 88f;
            torchFlood.innerSpotAngle = 40f;
            torchFlood.color = new Color(1.0f, 0.910f, 0.760f);
            torchFlood.range = 17.5f;
            torchFlood.intensity = 0f;
            torchFlood.cookie = torchFloodCookie;
            torchFlood.shadows = LightShadows.None;
            torchFlood.enabled = false;

            // Close-range handheld reflector spill around the player's immediate reach
            var spillGo = new GameObject("Flashlight Bounce Spill");
            spillGo.transform.SetParent(torchPivot, false);
            spillGo.transform.localPosition = new Vector3(0f, 0.03f, 0.24f);
            torchSpill = spillGo.AddComponent<Light>();
            torchSpill.type = LightType.Point;
            torchSpill.color = new Color(1.0f, 0.91f, 0.74f);
            torchSpill.range = 3.3f;
            torchSpill.intensity = 0.36f;
            torchSpill.shadows = LightShadows.None;
            torchSpill.enabled = false;

            // AAA Dynamic Indirect Bounce Proxy: tracks the raycast hit surface in world space and samples surface albedo
            // to simulate realistic single-bounce halogen GI in dark hospital rooms at zero shadow cost!
            var bounceGo = new GameObject("Flashlight Dynamic Bounce Proxy");
            torchBouncePivot = bounceGo.transform;
            torchBounceProxy = bounceGo.AddComponent<Light>();
            torchBounceProxy.type = LightType.Point;
            torchBounceProxy.color = new Color(1.0f, 0.90f, 0.72f);
            torchBounceProxy.range = 3.4f;
            torchBounceProxy.intensity = 0f;
            torchBounceProxy.shadows = LightShadows.None;
            torchBounceProxy.enabled = false;

            BuildFlashlightVolumetricCone();
            ApplyProceduralLensDirtToGlobalVolumes();

            var footEmitter = new GameObject("FootstepEmitter");
            footEmitter.transform.SetParent(transform, false);
            footEmitter.transform.localPosition = Vector3.zero;
            footfalls = footEmitter.AddComponent<AudioSource>();
            footfalls.playOnAwake = false;
            footfalls.spatialBlend = 0f;
            footfalls.priority = 118;
            var footLow = footEmitter.AddComponent<AudioLowPassFilter>();
            footLow.cutoffFrequency = 4800f;
            audioBus = bus;
            settings = new VisitSettings();
        }

        public void Apply(VisitSettings options)
        {
            settings = options;
            if (eye != null)
                eye.fieldOfView = Mathf.Clamp(options.fov, 55f, 82f);
        }

        public void RestoreBattery(int charge)
        {
            battery = Mathf.Max(120, charge);
            if (battery > 60f) warnedBattery60 = false;
            if (battery > 25f) warnedBattery25 = false;
        }
        internal void SetBatteryForQa(float seconds)
        {
            battery = Mathf.Max(0f, seconds);
            warnedBattery60 = battery <= 60f;
            warnedBattery25 = battery <= 25f;
        }

        /// <summary>
        /// Adapts flashlight ranges & shadow atlas tier cleanly for enclosed indoor rooms (Ward 101 / Corridor / Store)
        /// vs wide exterior courtyard so SpotLight shadows never pull distant exterior campus geometry indoors!
        /// </summary>
        internal void SetIndoorBudget(bool indoor)
        {
            if (torch != null)
            {
                torch.range = indoor ? 16.0f : 26.0f;
                var urp = torch.GetUniversalAdditionalLightData();
                if (urp != null)
                {
                    // URP 17 native PCF shadow filter quality: 4-tap Low on Medium/Low saves 4x per-pixel shadow bandwidth on iGPU!
                    urp.softShadowQuality = QualitySettings.GetQualityLevel() <= 1
                        ? SoftShadowQuality.Low
                        : SoftShadowQuality.High;
                }
            }
            if (torchFlood != null) torchFlood.range = indoor ? 15.5f : 23.0f;
            if (torchSpill != null) torchSpill.range = indoor ? 3.2f : 4.2f;
        }

        public void SetTorchEnabled(bool on)
        {
            SetIndoorBudget(HospitalScene.IsEnclosedIndoorBudget(transform.position));
            torchOn = on;
            bool active = !torchSuppressed && on && battery > 0f;
            torchEquipBlend = active ? 1f : 0f;
            if (active && torchPivot != null)
            {
                torchPivot.localPosition = new Vector3(-0.18f, -0.15f, 0.30f);
                torchPivot.localRotation = Quaternion.identity;
            }
            if (active)
                torchCloseAtten = SampleCloseRangeAttenuation();
            ApplyTorchOutput(active, flicker: 1f);
        }

        private float SampleCloseRangeAttenuation()
        {
            if (torchPivot == null) return 1f;
            float dist = 2.60f;
            if (Physics.SphereCast(torchPivot.position, 0.055f, torchPivot.forward, out var hit, 2.60f,
                HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
            {
                dist = hit.distance;
            }
            // Physically-grounded inverse-square close-surface pullback + automatic eye-exposure accommodation:
            // at 0.30-0.95m (reading signs/notices/walls up close), pulls beam intensity smoothly down to 0.16..0.52x
            // so paper ink, wood grain, and tiled walls stay crisp and natural with ZERO white blowout,
            // while restoring full dramatic throw beyond 1.75m in dark R rooms!
            return TorchSurfaceGain(dist);
        }

        internal static float TorchSurfaceGain(float metres) =>
            Mathf.SmoothStep(0.16f, 1f, Mathf.InverseLerp(0.30f, 1.75f, metres));

        private void ApplyTorchOutput(bool active, float flicker)
        {
            float vis = settings != null ? settings.visibility : 0f;
            // DEC-WORLD-20 P1-7: Separated parabolic core (10.4) + wide hollow-center spill (5.6) + dynamic albedo bounce GI.
            // Keeps TorchIntensity cleanly in [2.5..11.6], eliminates 28x double-stacking white blowout on walls/morgue steel!
            float baseInt = Mathf.Min(11.6f, 10.4f + vis * 1.2f);
            // In bright Layer B fluorescent rooms, pull beam output gently down so it blends naturally instead of clipping
            float layerScale = ReportLayer ? 0.50f : 1.0f;
            float atten = torchCloseAtten * layerScale * Mathf.Clamp01(torchEquipBlend);

            if (torch != null)
            {
                torch.enabled = active && torchEquipBlend > 0.02f;
                if (torch.enabled)
                {
                    torch.intensity = baseInt * atten * flicker;
                    torch.spotAngle = Mathf.Lerp(58f, 48f, torchCloseAtten);
                    torch.innerSpotAngle = Mathf.Lerp(24f, 16f, torchCloseAtten);
                }
            }
            if (torchFlood != null)
            {
                torchFlood.enabled = active && torchEquipBlend > 0.02f;
                if (torchFlood.enabled)
                {
                    torchFlood.intensity = (5.6f + vis * 0.85f) * atten * flicker;
                    torchFlood.spotAngle = Mathf.Lerp(92f, 84f, torchCloseAtten);
                    torchFlood.innerSpotAngle = Mathf.Lerp(44f, 38f, torchCloseAtten);
                }
            }
            if (torchSpill != null)
            {
                torchSpill.enabled = active && torchEquipBlend > 0.02f;
                if (torchSpill.enabled)
                    torchSpill.intensity = (0.38f + vis * 0.06f) * Mathf.Lerp(0.55f, 1.0f, torchCloseAtten) * layerScale * Mathf.Clamp01(torchEquipBlend) * flicker;
            }
            if (torchBounceProxy != null && (!active || torchEquipBlend <= 0.02f))
            {
                torchBounceProxy.enabled = false;
                torchBounceSmoothedIntensity = 0f;
                torchBounceInitialized = false;
            }
            if (torchBeamRenderer != null && torchBeamMat != null)
            {
                float closeFade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, .92f, torchCloseAtten));
                float beamAlpha = (active ? 0.044f : 0f) * closeFade * (ReportLayer ? 0.16f : 1.0f) * Mathf.Clamp01(torchEquipBlend) * flicker;
                bool showBeam = beamAlpha > 0.002f && QualitySettings.GetQualityLevel() >= 1;
                torchBeamRenderer.enabled = showBeam;
                if (showBeam)
                {
                    torchBeamMat.SetColor(IdBeamTint, new Color(1.0f, 0.92f, 0.76f, beamAlpha));
                    SyncFlashlightBeamAxis();
                }
            }

            if (torch != null && torch.enabled && torchPivot != null)
            {
                Shader.SetGlobalVector(IdGlobalTorchPos, new Vector4(torchPivot.position.x, torchPivot.position.y, torchPivot.position.z, 1f));
                Shader.SetGlobalVector(IdGlobalTorchDir, new Vector4(torchPivot.forward.x, torchPivot.forward.y, torchPivot.forward.z, 0f));
                Shader.SetGlobalFloat(IdGlobalTorchInt, Mathf.Clamp01((torch.intensity / 10.4f) * flicker));
            }
            else
            {
                Shader.SetGlobalFloat(IdGlobalTorchInt, 0f);
            }
        }

        private void BuildFlashlightVolumetricCone()
        {
            var shader = Shader.Find("CTCC/Window Light");
            if (shader == null || torchPivot == null) return;

            const int segs = 16;
            const float zNear = 0.28f;
            const float zFar = 4.25f;
            const float rNear = 0.048f;
            const float rFar = 1.08f;

            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            int ti = 0;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float a = u * Mathf.PI * 2f;
                float cx = Mathf.Cos(a);
                float sy = Mathf.Sin(a);
                verts[i * 2] = new Vector3(cx * rNear, sy * rNear, zNear);
                verts[i * 2 + 1] = new Vector3(cx * rFar, sy * rFar, zFar);
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                if (i < segs)
                {
                    int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                    // Unity left-handed outward clockwise winding (matches _Cull = Back!)
                    tris[ti++] = a0; tris[ti++] = a1; tris[ti++] = b0;
                    tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = b1;
                }
            }

            torchBeamMesh = new Mesh { name = "CTCC_FlashlightVolumetricCone", vertices = verts, uv = uvs, triangles = tris };
            torchBeamMesh.RecalculateNormals();
            torchBeamMesh.RecalculateBounds();

            torchBeamMat = new Material(shader) { name = "CTCC_FlashlightVolumetricMat" };
            torchBeamMat.SetColor(IdBeamTint, new Color(1.0f, 0.94f, 0.80f, 0.028f));
            torchBeamMat.SetFloat("_MoteStrength", 0.42f);
            torchBeamMat.SetFloat("_Cull", (float)CullMode.Back);
            torchBeamMat.EnableKeyword("_CTCC_ROUND_BEAM");

            var beamGo = new GameObject("Flashlight Volumetric Dust Cone");
            beamGo.transform.SetParent(torchPivot, false);
            beamGo.transform.localPosition = Vector3.zero;
            beamGo.transform.localRotation = Quaternion.identity;
            beamGo.AddComponent<MeshFilter>().sharedMesh = torchBeamMesh;
            torchBeamRenderer = beamGo.AddComponent<MeshRenderer>();
            torchBeamRenderer.sharedMaterial = torchBeamMat;
            torchBeamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            torchBeamRenderer.receiveShadows = false;
            torchBeamRenderer.enabled = false;
        }

        private void SyncFlashlightBeamAxis()
        {
            if (torchBeamMat == null || torchPivot == null) return;
            Vector3 top = torchPivot.TransformPoint(0f, 0f, 0.28f);
            Vector3 bot = torchPivot.TransformPoint(0f, 0f, 4.25f);
            torchBeamMat.SetVector(IdConeTop, new Vector4(top.x, top.y, top.z, 0f));
            torchBeamMat.SetVector(IdConeBottom, new Vector4(bot.x, bot.y, bot.z, 0f));
        }

        private void LateUpdate()
        {
            if (torchBeamRenderer != null && torchBeamRenderer.enabled)
                SyncFlashlightBeamAxis();
            if (torch != null && torch.enabled && torchPivot != null)
            {
                Shader.SetGlobalVector(IdGlobalTorchPos, new Vector4(torchPivot.position.x, torchPivot.position.y, torchPivot.position.z, 1f));
                Shader.SetGlobalVector(IdGlobalTorchDir, new Vector4(torchPivot.forward.x, torchPivot.forward.y, torchPivot.forward.z, 0f));
                Shader.SetGlobalFloat(IdGlobalTorchInt, Mathf.Clamp01(torch.intensity / 10.4f));
            }
        }

        private static Texture2D BuildFlashlightCookie()
        {
            const int sz = 512;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false, linear: true)
            {
                name = "CTCC_FlashlightReflectorCookie_512",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    if (x < 6 || x >= sz - 6 || y < 6 || y >= sz - 6)
                    {
                        px[y * sz + x] = Color.clear;
                        continue;
                    }
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    // Authentic 1990s-2005 parabolic halogen flashlight optics:
                    // tight filament hotspot + smooth readable mid-spill + dual fresnel caustic rings + micro radial reflector flutes
                    float hotspot = Mathf.Exp(-r * r * 6.4f) * 0.62f;
                    float midSpill = Mathf.Pow(Mathf.Clamp01(1f - r * 1.01f), 1.32f) * 0.60f;
                    float innerRing = Mathf.Exp(-Mathf.Pow((r - 0.34f) * 14.5f, 2f)) * 0.085f;
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.69f) * 11.5f, 2f)) * 0.072f;
                    float bezelHalo = Mathf.Exp(-Mathf.Pow((r - 0.84f) * 18.0f, 2f)) * 0.032f;

                    // Subtle parabolic reflector fluting & glass dust imperfections (gives real physical lens feel when sweeping walls)
                    float flutes = 1.0f + (0.028f * Mathf.Cos(angle * 12f + r * 3.5f) + 0.016f * Mathf.Sin(angle * 7f - r * 5.2f)) * Mathf.SmoothStep(0.15f, 0.78f, r);
                    float glassNoise = Mathf.PerlinNoise(dx * 5.2f + 11.3f, dy * 5.2f + 4.7f);
                    float lensImperfection = Mathf.Lerp(0.955f, 1.035f, glassNoise);

                    float edgeMask = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.84f, 0.975f, r));
                    float v = Mathf.Clamp01((hotspot + midSpill + innerRing + outerRing + bezelHalo) * flutes * lensImperfection * edgeMask);

                    // Chromatic edge dispersion: clean tungsten-white core transitioning to warm amber-yellow outer corona
                    float warmShift = Mathf.Clamp01(Mathf.InverseLerp(0.28f, 0.92f, r));
                    float rCh = v * (1.0f + warmShift * 0.04f);
                    float gCh = v * (1.0f - warmShift * 0.09f);
                    float bCh = v * (1.0f - warmShift * 0.26f);
                    px[y * sz + x] = new Color(Mathf.Clamp01(rCh), Mathf.Clamp01(gCh), Mathf.Clamp01(bCh), v);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// DEC-WORLD-20 P1-7: Dedicated wide reflector spill corona cookie for torchFlood.
        /// Keeps the center softly dipped (0.26) so it never double-peaks the primary hotspot,
        /// while casting a rich, even warm peripheral spill across hospital corridors and room corners!
        /// </summary>
        private static Texture2D BuildFlashlightSpillCookie()
        {
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false, linear: true)
            {
                name = "CTCC_FlashlightSpillCoronaCookie_256",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    if (x < 4 || x >= sz - 4 || y < 4 || y >= sz - 4)
                    {
                        px[y * sz + x] = Color.clear;
                        continue;
                    }
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Smooth center attenuation prevents double-stacking on top of primary hotspot
                    float centerDip = Mathf.Lerp(0.24f, 1.0f, Mathf.SmoothStep(0.06f, 0.42f, r));
                    float broadEnvelope = Mathf.Pow(Mathf.Clamp01(1f - r * 1.02f), 1.45f);
                    float edgeMask = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.82f, 0.975f, r));
                    float v = Mathf.Clamp01(broadEnvelope * centerDip * edgeMask * 0.92f);
                    float warmShift = Mathf.Clamp01(Mathf.InverseLerp(0.20f, 0.88f, r));
                    px[y * sz + x] = new Color(
                        Mathf.Clamp01(v * (1.0f + warmShift * 0.05f)),
                        Mathf.Clamp01(v * (1.0f - warmShift * 0.11f)),
                        Mathf.Clamp01(v * (1.0f - warmShift * 0.28f)),
                        v);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private void UpdateFlashlightBounceProxy(bool active, float flicker, float dt)
        {
            if (torchBounceProxy == null || torchBouncePivot == null || torchPivot == null)
                return;
            if (!active || torchEquipBlend <= 0.02f)
            {
                torchBounceProxy.enabled = false;
                return;
            }

            const float maxBounceDist = 13.5f;
            Vector3 origin = torchPivot.position;
            Vector3 dir = torchPivot.forward;
            bool hitSurface = Physics.SphereCast(origin, 0.08f, dir, out var hit, maxBounceDist,
                HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);

            float targetInt = 0f;
            float targetRange = 3.2f;
            Vector3 targetPos = origin + dir * 2.5f;
            Color targetCol = new Color(1.0f, 0.90f, 0.72f);

            if (hitSurface)
            {
                float d = hit.distance;
                targetPos = hit.point + hit.normal * 0.42f;
                // Inverse-distance energy: strong localized warm bounce on close/mid walls, fading cleanly down long corridors
                float distFalloff = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(1.2f, maxBounceDist, d));
                float closeGuard = Mathf.SmoothStep(0.38f, 1f, Mathf.InverseLerp(0.24f, 0.98f, d));
                float layerMul = ReportLayer ? 0.30f : 1.0f;
                targetInt = 1.85f * distFalloff * closeGuard * layerMul * Mathf.Clamp01(torchEquipBlend) * flicker;
                targetRange = Mathf.Lerp(3.20f, 5.10f, Mathf.Clamp01(d / 9.5f));

                // Sample hit surface albedo tint so green hospital tiles bounce subtle sage-warm light & plaster bounces warm ivory
                Color surfaceTint = new Color(0.78f, 0.76f, 0.70f);
                if (hit.collider != null && hit.collider.TryGetComponent<Renderer>(out var rend) && rend.sharedMaterial != null)
                {
                    var mat = rend.sharedMaterial;
                    if (mat.HasProperty(IdBaseColorProp))
                        surfaceTint = mat.GetColor(IdBaseColorProp);
                    else if (mat.HasProperty(IdLegacyColorProp))
                        surfaceTint = mat.GetColor(IdLegacyColorProp);
                }
                // Clamp surface reflectance to physically plausible diffuse bounce range (0.28..0.88)
                surfaceTint.r = Mathf.Clamp(surfaceTint.r, 0.28f, 0.88f);
                surfaceTint.g = Mathf.Clamp(surfaceTint.g, 0.28f, 0.88f);
                surfaceTint.b = Mathf.Clamp(surfaceTint.b, 0.28f, 0.88f);
                Color halogen = new Color(1.0f, 0.91f, 0.74f);
                targetCol = Color.Lerp(halogen, new Color(halogen.r * surfaceTint.r, halogen.g * surfaceTint.g, halogen.b * surfaceTint.b) * 1.42f, 0.64f);
            }

            float smooth = 1f - Mathf.Exp(-14f * Mathf.Max(dt, 0.001f));
            if (!torchBounceInitialized)
            {
                torchBounceSmoothedPos = targetPos;
                torchBounceSmoothedColor = targetCol;
                torchBounceSmoothedIntensity = targetInt;
                torchBounceSmoothedRange = targetRange;
                torchBounceInitialized = true;
            }
            else
            {
                torchBounceSmoothedPos = Vector3.Lerp(torchBounceSmoothedPos, targetPos, smooth);
                torchBounceSmoothedColor = Color.Lerp(torchBounceSmoothedColor, targetCol, smooth * 0.65f);
                torchBounceSmoothedIntensity = Mathf.Lerp(torchBounceSmoothedIntensity, targetInt, smooth);
                torchBounceSmoothedRange = Mathf.Lerp(torchBounceSmoothedRange, targetRange, smooth);
            }

            bool enableBounce = torchBounceSmoothedIntensity > 0.015f;
            torchBounceProxy.enabled = enableBounce;
            if (enableBounce)
            {
                torchBouncePivot.position = torchBounceSmoothedPos;
                torchBounceProxy.color = torchBounceSmoothedColor;
                torchBounceProxy.intensity = torchBounceSmoothedIntensity;
                torchBounceProxy.range = torchBounceSmoothedRange;
            }
        }

        private void ApplyProceduralLensDirtToGlobalVolumes()
        {
            if (proceduralLensDirt == null)
                proceduralLensDirt = BuildProceduralLensDirt();
            var volumes = FindObjectsByType<Volume>(FindObjectsSortMode.None);
            for (int i = 0; i < volumes.Length; i++)
            {
                var v = volumes[i];
                if (v == null || !v.isGlobal || v.sharedProfile == null) continue;
                if (v.sharedProfile.TryGet<Bloom>(out var bloom) && bloom.dirtTexture.value == null)
                {
                    bool is2005 = v.sharedProfile.name != null && v.sharedProfile.name.Contains("2005");
                    bloom.dirtTexture.Override(proceduralLensDirt);
                    bloom.dirtIntensity.Override(is2005 ? 0.95f : 1.75f);
                }
            }
        }

        private static Texture2D BuildProceduralLensDirt()
        {
            const int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false, linear: false)
            {
                name = "CTCC_ProceduralHospitalLensDirt",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            // Soft peripheral dust smudges & subtle micro-bokeh specks (center stays clean for document/clue clarity)
            Vector3[] specks = {
                new(0.18f, 0.22f, 0.065f), new(0.84f, 0.19f, 0.072f), new(0.14f, 0.78f, 0.080f),
                new(0.86f, 0.82f, 0.068f), new(0.27f, 0.88f, 0.055f), new(0.74f, 0.12f, 0.052f),
                new(0.08f, 0.52f, 0.060f), new(0.92f, 0.46f, 0.064f), new(0.36f, 0.16f, 0.044f),
                new(0.66f, 0.86f, 0.048f), new(0.22f, 0.36f, 0.036f), new(0.79f, 0.66f, 0.040f)
            };
            for (int y = 0; y < sz; y++)
            {
                float v = y / (float)(sz - 1);
                for (int x = 0; x < sz; x++)
                {
                    float u = x / (float)(sz - 1);
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float rad = Mathf.Sqrt(dx * dx + dy * dy);
                    float periph = Mathf.SmoothStep(0.32f, 1.05f, rad);
                    float smudge = Mathf.PerlinNoise(u * 4.5f + 3.1f, v * 4.5f + 7.4f) * 0.65f
                                 + Mathf.PerlinNoise(u * 11.0f + 1.9f, v * 11.0f + 5.2f) * 0.35f;
                    float dirt = Mathf.Clamp01((smudge - 0.42f) * 0.85f) * periph * 0.42f;
                    for (int s = 0; s < specks.Length; s++)
                    {
                        float du = u - specks[s].x;
                        float dv = v - specks[s].y;
                        float sr = specks[s].z;
                        float d2 = (du * du + dv * dv) / (sr * sr);
                        if (d2 < 1f)
                            dirt += Mathf.Pow(1f - d2, 2.2f) * 0.22f;
                    }
                    dirt = Mathf.Clamp01(dirt);
                    // Slightly warm-tinted humid hospital glass dust
                    px[y * sz + x] = new Color(dirt * 1.0f, dirt * 0.96f, dirt * 0.88f, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            if (torchCookie != null) Destroy(torchCookie);
            if (torchFloodCookie != null) Destroy(torchFloodCookie);
            if (proceduralLensDirt != null) Destroy(proceduralLensDirt);
            if (torchBeamMat != null) Destroy(torchBeamMat);
            if (torchBeamMesh != null) Destroy(torchBeamMesh);
            if (torchBouncePivot != null) Destroy(torchBouncePivot.gameObject);
        }

        public void Teleport(Transform target) => Teleport(target.position, target.rotation);

        public void Teleport(Vector3 point, Quaternion rotation)
        {
            ClearFocus();
            capsule.enabled = false;
            transform.SetPositionAndRotation(point, rotation);
            pitch = 0f;
            stepTravel = 0f;
            currentVelocity = Vector3.zero;
            eye.transform.localRotation = Quaternion.identity;
            capsule.enabled = true;
            verticalSpeed = 0f;
            stamina = Mathf.Max(stamina, 3f);
            staminaExhaustedUntil = 0f;
            breathHoldToggle = false;
            breathHoldTimer = 0f;
            breathHoldCooldown = 0f;
            IsHoldingBreath = qaBreathHoldOverride && qaBreathHoldValue;
            focusToggleActive = false;
            focusBlend = 0f;
            if (audioBus != null) audioBus.ListeningFocus01 = 0f;
            if (eye != null && settings != null)
                eye.fieldOfView = Mathf.Clamp(settings.fov, 55f, 82f);
            Physics.SyncTransforms();
            SetIndoorBudget(HospitalScene.IsEnclosedIndoorBudget(point));
        }

        private void Update()
        {
            bool focusedOrIgnored = Application.isFocused ||
                InputSystem.settings.backgroundBehavior == InputSettings.BackgroundBehavior.IgnoreFocus;
            if (!CanPlay || ExternalCameraControl || eye == null || !focusedOrIgnored)
            {
                Wr05EngagedThisFrame = false;
                if (focusBlend > 0f)
                {
                    focusBlend = 0f;
                    focusToggleActive = false;
                    if (audioBus != null) audioBus.ListeningFocus01 = 0f;
                    if (!ExternalCameraControl && eye != null && settings != null)
                        eye.fieldOfView = Mathf.Clamp(settings.fov, 55f, 82f);
                }
                return;
            }
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k == null)
            {
                Wr05EngagedThisFrame = false;
                return;
            }
            if (LookSuppressed)
            {
                Wr05EngagedThisFrame = false;
                currentVelocity = Vector3.zero;
                Vector3 rest = Vector3.up * (capsule.height - .16f);
                eye.transform.localPosition = Vector3.Lerp(eye.transform.localPosition, rest,
                    1f - Mathf.Exp(-9f * Time.unscaledDeltaTime));
                return;
            }

            float dt = MovementDeltaTime;
            float sens = settings.mouseSensitivity > 0.05f ? settings.mouseSensitivity : 1f;
            Vector2 lookDelta = Vector2.zero;
            if (!LookSuppressed && m != null && Cursor.lockState == CursorLockMode.Locked)
            {
                lookDelta = m.delta.ReadValue() * (0.079f * sens);
                transform.Rotate(Vector3.up, lookDelta.x);
                pitch = Mathf.Clamp(pitch - lookDelta.y, -86f, 86f);
                eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            if (PropMovementLocked)
            {
                Wr05EngagedThisFrame = false;
                currentVelocity = Vector3.zero;
                return;
            }

            bool alternate = settings.alternateBindings;
            float x = Axis(k, alternate ? Key.LeftArrow : Key.A, alternate ? Key.RightArrow : Key.D);
            float z = Axis(k, alternate ? Key.DownArrow : Key.S, alternate ? Key.UpArrow : Key.W);
            bool crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            if (k.vKey.wasPressedThisFrame) focusToggleActive = !focusToggleActive;
            if (k.bKey.wasPressedThisFrame) breathHoldToggle = !breathHoldToggle;
            bool rmbFocus = m != null && Cursor.lockState == CursorLockMode.Locked && m.rightButton.isPressed;
            bool wantFocus = (rmbFocus || focusToggleActive) && !PropMovementLocked;
            bool shiftHeld = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            bool running = shiftHeld && z > 0f && !crouch && !wantFocus &&
                stamina > 0.01f && Time.unscaledTime >= staminaExhaustedUntil;

            // DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-3): Breath-Hold in Darkness (Shift while crouched OR [B] toggle)
            if (breathHoldCooldown > 0f)
                breathHoldCooldown = Mathf.Max(0f, breathHoldCooldown - dt);
            bool wantHoldBreath = qaBreathHoldOverride
                ? qaBreathHoldValue
                : (!running && breathHoldCooldown <= 0f && ((crouch && shiftHeld) || breathHoldToggle));
            if (wantHoldBreath)
            {
                IsHoldingBreath = true;
                breathHoldTimer = Mathf.Min(MaxBreathHoldSeconds, breathHoldTimer + dt);
                if (!qaBreathHoldOverride && breathHoldTimer >= MaxBreathHoldSeconds)
                {
                    IsHoldingBreath = false;
                    breathHoldToggle = false;
                    breathHoldTimer = 0f;
                    breathHoldCooldown = 2.2f;
                }
            }
            else
            {
                IsHoldingBreath = false;
                if (running) breathHoldToggle = false;
                breathHoldTimer = Mathf.Max(0f, breathHoldTimer - dt * 2.2f);
            }
            if (running)
            {
                stamina = Mathf.Max(0f, stamina - dt);
                breathAfter = Time.unscaledTime + 2f;
                if (stamina <= 0.01f)
                {
                    staminaExhaustedUntil = Time.unscaledTime + 0.85f;
                    OnStaminaExhausted?.Invoke();
                }
            }
            else if (Time.unscaledTime > breathAfter)
                stamina = Mathf.Min(7f, stamina + dt * (7f / 6f));

            float targetFocus = wantFocus && !running ? 1f : 0f;
            focusBlend = settings.reduceMotion
                ? targetFocus
                : Mathf.MoveTowards(focusBlend, targetFocus, dt * (targetFocus > focusBlend ? 5.5f : 7.0f));
            if (audioBus != null) audioBus.ListeningFocus01 = focusBlend;
            float baseFov = Mathf.Clamp(settings.fov, 55f, 82f);
            float desiredFov = Mathf.Lerp(baseFov, Mathf.Max(48f, baseFov - 9f), focusBlend);
            if (Mathf.Abs(eye.fieldOfView - desiredFov) > 0.02f)
                eye.fieldOfView = desiredFov;

            float height = crouch ? 1.10f : HospitalScene.Height;
            if (!crouch && capsule.height < height && HospitalScene.Occupied(Feet))
                height = capsule.height;
            capsule.height = Mathf.MoveTowards(capsule.height, height, dt * 3.6f);
            capsule.center = Vector3.up * (capsule.height * 0.5f);

            float speed = crouch ? 1.2f : running ? 4.2f : WalkSpeed;
            if (focusBlend > 0.2f && !running) speed *= Mathf.Lerp(1f, 0.62f, focusBlend);
            Vector3 desired = transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f) * speed);
            // Weighty grounded acceleration & deceleration for realistic first-person horror feel
            float accel = desired.sqrMagnitude > 0.01f ? 14f : 11f;
            currentVelocity = Vector3.MoveTowards(currentVelocity, desired, accel * dt);

            Vector3 start = Feet;
            Move(currentVelocity, dt);
            float moved = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(Feet.x, Feet.z));
            float stride = running ? RunStrideMeters : crouch ? CrouchStrideMeters : WalkStrideMeters;
            stepTravel += moved;
            if (stepTravel >= stride)
            {
                leftFoot = !leftFoot;
                Vector3 contact = Feet + transform.right * (leftFoot ? -.09f : .09f);
                audioBus?.Step(footfalls, running, crouch, contact, ReportLayer);
                stepTravel -= stride;
                if (stepTravel > stride * 0.45f) stepTravel = 0f;
            }
            else if (wasMovingFast && moved < 0.0015f && stepTravel > 0.36f)
            {
                // DEC-AUDIO-AAA-03: Gentle weight-settle step when halting from brisk walk/sprint
                leftFoot = !leftFoot;
                Vector3 contact = Feet + transform.right * (leftFoot ? -.08f : .08f);
                audioBus?.Step(footfalls, false, true, contact, ReportLayer);
                stepTravel = 0f;
            }
            wasMovingFast = currentVelocity.sqrMagnitude > 4.0f;

            float y = capsule.height - 0.13f;
            float bobX = 0f;
            if (!settings.reduceMotion)
            {
                if (moved > 0.002f)
                {
                    // Lock head-bob 1:1 to physical stride progress so each footstep lands at the exact nadir of Sin(bobPhase)!
                    float stepRatio = Mathf.Clamp01(stepTravel / stride);
                    bobPhase = stepRatio * Mathf.PI * 2f - Mathf.PI * 0.5f;
                    y += Mathf.Sin(bobPhase) * (running ? 0.020f : crouch ? 0.008f : 0.012f);
                    float sideSign = leftFoot ? -1f : 1f;
                    bobX = Mathf.Sin(stepRatio * Mathf.PI) * sideSign * (running ? 0.011f : crouch ? 0.004f : 0.006f);
                }
                else
                {
                    // Gentle somatic idle breathing sway scaling organically with horror tension
                    float breathScale = HorrorDirector != null ? HorrorDirector.BreathRateScale : 1f;
                    float breathAmp = HorrorDirector != null ? Mathf.Lerp(0.004f, 0.0068f, HorrorDirector.Tension01) : 0.004f;
                    y += Mathf.Sin(Time.unscaledTime * 1.45f * breathScale) * breathAmp;
                }
            }
            Vector3 targetEyePos = new Vector3(bobX, y, 0f);
            eye.transform.localPosition = Vector3.Lerp(eye.transform.localPosition, targetEyePos,
                1f - Mathf.Exp(-16f * dt));

            // Physical hand-state & flashlight toggle + real-time close-range anti-blowout attenuation
            if (k[alternate ? Key.L : Key.F].wasPressedThisFrame)
            {
                bool wantOn = !torchOn;
                bool allowed = OnTorchToggleRequested == null || OnTorchToggleRequested(wantOn);
                if (allowed)
                {
                    SetTorchEnabled(wantOn);
                    audioBus?.From("flashlightClick", eye.transform.position, 0.72f);
                }
            }
            if (torchOn && !torchSuppressed && !torchTemporarilyLowered && battery > 0f)
            {
                battery = Mathf.Max(0f, battery - dt);
                if (!warnedBattery60 && battery <= 60f)
                {
                    warnedBattery60 = true;
                    OnLowBatteryWarning?.Invoke(60);
                }
                else if (!warnedBattery25 && battery <= 25f)
                {
                    warnedBattery25 = true;
                    OnLowBatteryWarning?.Invoke(25);
                }
            }
            bool activeTorch = !torchSuppressed && !torchTemporarilyLowered && torchOn && battery > 0f;
            float targetEquip = activeTorch ? 1f : 0f;
            torchEquipBlend = settings.reduceMotion
                ? targetEquip
                : Mathf.MoveTowards(torchEquipBlend, targetEquip, dt * 7.5f);

            if (activeTorch || torchEquipBlend > 0.02f)
            {
                float targetAtten = SampleCloseRangeAttenuation();
                torchCloseAtten = Mathf.Lerp(torchCloseAtten, targetAtten, 1f - Mathf.Exp(-14f * dt));
            }
            float flicker = (!settings.reduceMotion && battery < 45f)
                ? 0.72f + 0.28f * Mathf.PerlinNoise(Time.unscaledTime * 14f, 2.3f)
                : 1.0f;
            if (!settings.reduceMotion && HorrorDirector != null && HorrorDirector.FlashlightEmiSag01 > 0.005f)
            {
                // Smooth non-strobe electromagnetic filament sag during major horror/AI presence (floor >= 0.58x)
                flicker *= Mathf.Clamp(1f - HorrorDirector.FlashlightEmiSag01 * 0.42f, 0.58f, 1f);
            }
            ApplyTorchOutput(activeTorch || torchEquipBlend > 0.02f, flicker);
            UpdateFlashlightBounceProxy(activeTorch || torchEquipBlend > 0.02f, flicker, dt);

            float loweredPitch = (1f - torchEquipBlend) * 26f;
            if (!settings.reduceMotion)
            {
                torchLagX = Mathf.Lerp(torchLagX, Mathf.Clamp(-lookDelta.x * 1.6f, -5.5f, 5.5f), dt * 8f);
                torchLagY = Mathf.Lerp(torchLagY, Mathf.Clamp(lookDelta.y * 1.4f, -4.5f, 4.5f), dt * 8f);
                float targetPullback = (1f - torchCloseAtten) * 0.065f;
                torchWallPullback = Mathf.Lerp(torchWallPullback, targetPullback, 1f - Mathf.Exp(-12f * dt));
                float tremor = (HorrorDirector != null ? HorrorDirector.HandTremor01 : 0f) * Mathf.Lerp(1f, 0.32f, focusBlend);
                float tremorX = tremor > 0.01f ? (Mathf.PerlinNoise(Time.unscaledTime * 4.4f, 1.7f) - 0.5f) * 0.92f * tremor : 0f;
                float tremorY = tremor > 0.01f ? (Mathf.PerlinNoise(Time.unscaledTime * 3.9f, 8.3f) - 0.5f) * 0.78f * tremor : 0f;
                float stepHandBobY = moved > 0.002f ? Mathf.Sin(bobPhase - 0.35f) * (running ? 0.011f : 0.0055f) : Mathf.Sin(Time.unscaledTime * 1.45f) * 0.0025f;
                float stepHandBobX = moved > 0.002f ? Mathf.Cos(bobPhase * 0.5f - 0.25f) * (running ? 0.008f : 0.004f) : 0f;
                torchPivot.localPosition = new Vector3(-0.18f + stepHandBobX, -0.15f - (1f - torchEquipBlend) * 0.07f + stepHandBobY, 0.30f - torchWallPullback);
                torchPivot.localRotation = Quaternion.Euler(torchLagY + loweredPitch + tremorY, torchLagX + tremorX, 0f);
            }
            else
            {
                torchPivot.localPosition = new Vector3(-0.18f, -0.15f, 0.30f);
                torchPivot.localRotation = Quaternion.identity;
            }
        }

        private static float Axis(Keyboard keyboard, Key left, Key right) =>
            (keyboard[right].isPressed ? 1 : 0) - (keyboard[left].isPressed ? 1 : 0);

        public void Move(Vector3 planarMetresPerSecond, float seconds)
        {
            verticalSpeed = capsule.isGrounded ? -1.15f : Mathf.Max(-15f, verticalSpeed - 18f * seconds);
            Vector3 displacement = (planarMetresPerSecond + Vector3.up * verticalSpeed) * seconds;
            Wr05EngagedThisFrame = false;
            if (BoundaryFilter != null)
            {
                var filtered = BoundaryFilter(Feet, displacement);
                displacement = filtered.AdjustedDelta;
                if (filtered.Blocked)
                {
                    Wr05EngagedThisFrame = true;
                    if (filtered.ClampVelocityZ && currentVelocity.z < 0f)
                        currentVelocity.z = 0f;
                }
            }
            capsule.Move(displacement);
        }

        public SceneTarget Focus(FuncTarget allowed)
        {
            if (eye == null || ExternalCameraControl || LookSuppressed)
            {
                ClearFocus();
                return null;
            }
            var camera = eye.transform;
            Vector3 origin = camera.position;
            Vector3 forward = camera.forward;
            int count = Physics.OverlapSphereNonAlloc(origin + forward * 1.55f, 2.15f, nearby,
                HospitalScene.InteractMask, QueryTriggerInteraction.Collide);
            var aim = new Ray(origin, forward);
            SceneTarget best = null;
            BeyondReach = null;
            float farDistance = 3.65f;
            float bestWeight = float.NegativeInfinity;
            float heldWeight = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var candidate = nearby[i];
                var target = candidate.GetComponent<SceneTarget>();
                if (target == null || !allowed(target)) continue;
                Vector3 focusPoint = target.handhold != null ? target.Contact : candidate.bounds.center;
                Vector3 closestPoint = target.handhold != null ? target.Contact : candidate.ClosestPoint(origin);
                Vector3 offset = focusPoint - origin;
                float centerDist = offset.magnitude;
                if (centerDist < 0.01f || centerDist > 3.8f) continue;

                float maxReach = target.EffectiveReach;
                float surfaceDist = Vector3.Distance(origin, closestPoint);
                float horizDist = Vector2.Distance(new Vector2(origin.x, origin.z), new Vector2(closestPoint.x, closestPoint.z));
                float alignment = Vector3.Dot(forward, offset / centerDist);
                bool direct = candidate.Raycast(aim, out var hit, maxReach + 0.85f);
                float effectiveDist = direct ? hit.distance : (target.handhold != null ? centerDist : surfaceDist);
                Vector3 sightPoint = direct ? hit.point : (target.handhold != null ? focusPoint : closestPoint);

                bool reachable = effectiveDist <= maxReach
                    && horizDist <= maxReach + 0.10f
                    && (target.handhold == null || centerDist <= maxReach + 0.06f);
                if (!reachable)
                {
                    if (direct && hit.distance <= maxReach + 0.72f && hit.distance < farDistance &&
                        target.VisibleFrom(origin, sightPoint))
                    {
                        farDistance = hit.distance;
                        BeyondReach = target;
                    }
                    continue;
                }
                if (!direct && alignment < (target == focusedTarget ? 0.945f : 0.965f))
                    continue;

                if (!target.VisibleFrom(origin, sightPoint)) continue;
                float weight = alignment - effectiveDist * 0.032f +
                    (direct ? 0.08f : 0f) + target.focusPriority * 0.025f;
                if (target == focusedTarget) heldWeight = weight;
                if (weight <= bestWeight) continue;
                best = target;
                bestWeight = weight;
            }
            // Hold only while the previous target still passes reach and visibility.
            if (heldWeight > float.NegativeInfinity && heldWeight + 0.025f >= bestWeight)
                return focusedTarget;
            return focusedTarget = best;
        }

        private bool torchSuppressed;
        private bool torchTemporarilyLowered;
        public bool TorchSuppressed
        {
            get => torchSuppressed;
            set
            {
                if (torchSuppressed == value) return;
                torchSuppressed = value;
                SyncTorchVisuals();
            }
        }

        public bool TorchTemporarilyLowered
        {
            get => torchTemporarilyLowered;
            set => torchTemporarilyLowered = value;
        }

        private void SyncTorchVisuals()
        {
            bool activeTorch = !torchSuppressed && !torchTemporarilyLowered && torchOn && battery > 0f;
            if (activeTorch)
            {
                torchCloseAtten = SampleCloseRangeAttenuation();
                torchEquipBlend = 1f;
            }
            else
            {
                torchEquipBlend = 0f;
            }
            ApplyTorchOutput(activeTorch, flicker: 1f);
        }

        /// <summary>
        /// Keeps close-range anti-blowout attenuation and volumetric dust cone synchronized while an
        /// external cutscene camera (e.g., Act 3 CH01-T10) drives player.Eye with Minh's flashlight ON.
        /// </summary>
        internal void RefreshTorchForExternalCamera(float dt)
        {
            bool activeTorch = !torchSuppressed && !torchTemporarilyLowered && torchOn && battery > 0f;
            torchEquipBlend = activeTorch ? 1f : 0f;
            if (activeTorch)
            {
                float targetAtten = SampleCloseRangeAttenuation();
                torchCloseAtten = Mathf.Lerp(torchCloseAtten, targetAtten, 1f - Mathf.Exp(-14f * Mathf.Max(dt, 0.016f)));
            }
            ApplyTorchOutput(activeTorch, flicker: 1f);
            if (torchPivot != null)
            {
                torchPivot.localPosition = new Vector3(-0.18f, -0.15f, 0.30f);
                torchPivot.localRotation = Quaternion.identity;
            }
        }

        public void ClearFocus()
        {
            focusedTarget = null;
            BeyondReach = null;
        }

        internal void SetViewRotation(Quaternion rotation)
        {
            var angles = rotation.eulerAngles;
            transform.rotation = Quaternion.Euler(0f, angles.y, 0f);
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -86f, 86f);
            eye.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public delegate bool FuncTarget(SceneTarget target);
    }
}
