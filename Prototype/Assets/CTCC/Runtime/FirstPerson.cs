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
        internal static float MovementDeltaTime => Mathf.Min(Time.deltaTime, 0.045f);

        private CharacterController capsule;
        private Camera eye;
        private Transform torchPivot;
        private Light torch;
        private Light torchFlood;
        private Light torchSpill;
        private Texture2D torchCookie;
        private MeshRenderer torchBeamRenderer;
        private Material torchBeamMat;
        private Mesh torchBeamMesh;
        private static readonly int IdConeTop = Shader.PropertyToID("_ConeTop");
        private static readonly int IdConeBottom = Shader.PropertyToID("_ConeBottom");
        private static readonly int IdBeamTint = Shader.PropertyToID("_Tint");
        private AudioSource footfalls;
        private EnvironmentalAudio audioBus;
        private VisitSettings settings;
        private Vector3 currentVelocity;
        private float verticalSpeed, pitch, breathAfter, stepTravel, bobPhase;
        private float torchLagX, torchLagY;
        private float torchCloseAtten = 1f;
        private float torchEquipBlend;
        private float stamina = 7f;
        private bool torchOn;
        public bool ReportLayer { get; set; }
        public int BatterySeconds => Mathf.CeilToInt(battery);
        private float battery = 360f;
        public Vector3 Feet => transform.position;
        public Camera Eye => eye;
        public bool IsTorchOn => torchOn && battery > 0f;
        public float TorchIntensity => torch != null && torch.enabled ? torch.intensity : 0f;
        public float TorchBaseIntensity => (13.8f + (settings != null ? settings.visibility : 0f) * 3.0f);
        public float TorchCloseAttenuation => torchCloseAtten;
        public float TorchRange => torch != null ? torch.range : 0f;
        public System.Func<bool, bool> OnTorchToggleRequested { get; set; }
        public bool CanPlay { get; set; }
        public bool LookSuppressed { get; set; }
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

            // Left off-hand flashlight rig so right-hand tools/keys never collide physically with the flashlight.
            torchPivot = new GameObject("Flashlight Hand Rig").transform;
            torchPivot.SetParent(eye.transform, false);
            torchPivot.localPosition = new Vector3(-0.15f, -0.14f, 0.14f);

            torchCookie = BuildFlashlightCookie();

            torch = torchPivot.gameObject.AddComponent<Light>();
            torch.type = LightType.Spot;
            // Realistic parabolic incandescent/halogen Vietnamese hospital flashlight optics (soft hotspot + smooth spill halo)
            torch.spotAngle = 68f;
            torch.innerSpotAngle = 24f;
            torch.color = new Color(1.0f, 0.955f, 0.865f);
            torch.range = 24.0f;
            torch.intensity = 11.2f;
            torch.cookie = torchCookie;
            torch.shadows = LightShadows.Soft;
            torch.shadowStrength = 0.84f;
            torch.shadowBias = 0.025f;
            torch.shadowNormalBias = 0.22f;
            torch.shadowNearPlane = 0.12f;
            torch.enabled = false;
            var torchUrp = torch.GetUniversalAdditionalLightData();
            if (torchUrp != null)
                torchUrp.softShadowQuality = SoftShadowQuality.Low;

            // Legacy secondary flood object retained (permanently disabled) to preserve rig hierarchy with zero GPU cost
            var floodGo = new GameObject("Flashlight Wide Flood");
            floodGo.transform.SetParent(torchPivot, false);
            floodGo.transform.localPosition = Vector3.zero;
            torchFlood = floodGo.AddComponent<Light>();
            torchFlood.type = LightType.Spot;
            torchFlood.spotAngle = 92f;
            torchFlood.innerSpotAngle = 48f;
            torchFlood.color = new Color(1.0f, 0.95f, 0.86f);
            torchFlood.range = 8.0f;
            torchFlood.intensity = 0f;
            torchFlood.shadows = LightShadows.None;
            torchFlood.enabled = false;

            // Subtle close-range indirect bounce spill (calibrated low & short range so nearby paper/walls NEVER blow out white and Forward+ tile cost stays minimal!)
            var spillGo = new GameObject("Flashlight Bounce Spill");
            spillGo.transform.SetParent(torchPivot, false);
            spillGo.transform.localPosition = new Vector3(0f, 0.02f, 0.18f);
            torchSpill = spillGo.AddComponent<Light>();
            torchSpill.type = LightType.Point;
            torchSpill.color = new Color(1.0f, 0.95f, 0.85f);
            torchSpill.range = 1.65f;
            torchSpill.intensity = 0.22f;
            torchSpill.shadows = LightShadows.None;
            torchSpill.enabled = false;

            BuildFlashlightVolumetricCone();

            footfalls = gameObject.AddComponent<AudioSource>();
            footfalls.playOnAwake = false;
            audioBus = bus;
            settings = new VisitSettings();
        }

        public void Apply(VisitSettings options)
        {
            settings = options;
            if (eye != null)
                eye.fieldOfView = Mathf.Clamp(options.fov, 55f, 82f);
        }

        public void RestoreBattery(int charge) => battery = Mathf.Max(120, charge);
        internal void SetBatteryForQa(float seconds) => battery = Mathf.Max(0f, seconds);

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
            if (torchFlood != null) torchFlood.enabled = false;
            if (torchSpill != null) torchSpill.range = indoor ? 2.6f : 3.6f;
        }

        public void SetTorchEnabled(bool on)
        {
            SetIndoorBudget(HospitalScene.IsEnclosedIndoorBudget(transform.position));
            torchOn = on;
            bool active = !torchSuppressed && on && battery > 0f;
            if (active)
                torchCloseAtten = SampleCloseRangeAttenuation();
            torchEquipBlend = active ? 1f : 0f;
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
            float t = Mathf.SmoothStep(0.30f, 1.75f, dist);
            return Mathf.Lerp(0.16f, 1.0f, t);
        }

        private void ApplyTorchOutput(bool active, float flicker)
        {
            float vis = settings != null ? settings.visibility : 0f;
            float baseInt = 13.8f + vis * 3.0f;
            // In bright Layer B fluorescent rooms, pull beam output gently down so it blends naturally instead of clipping
            float layerScale = ReportLayer ? 0.58f : 1.0f;
            float atten = torchCloseAtten * layerScale * Mathf.Clamp01(torchEquipBlend);

            if (torch != null)
            {
                torch.enabled = active && torchEquipBlend > 0.02f;
                if (torch.enabled)
                {
                    torch.intensity = baseInt * atten * flicker;
                    torch.spotAngle = Mathf.Lerp(78f, 68f, torchCloseAtten);
                    torch.innerSpotAngle = Mathf.Lerp(32f, 24f, torchCloseAtten);
                }
            }
            if (torchFlood != null)
                torchFlood.enabled = false;
            if (torchSpill != null)
            {
                torchSpill.enabled = active && torchEquipBlend > 0.02f;
                if (torchSpill.enabled)
                    torchSpill.intensity = (0.28f + vis * 0.07f) * atten * flicker;
            }
            if (torchBeamRenderer != null && torchBeamMat != null)
            {
                float closeFade = Mathf.SmoothStep(0.38f, 0.92f, torchCloseAtten);
                float beamAlpha = (active ? 0.030f : 0f) * closeFade * (ReportLayer ? 0.20f : 1.0f) * Mathf.Clamp01(torchEquipBlend) * flicker;
                bool showBeam = beamAlpha > 0.002f && QualitySettings.GetQualityLevel() >= 1;
                torchBeamRenderer.enabled = showBeam;
                if (showBeam)
                {
                    torchBeamMat.SetColor(IdBeamTint, new Color(1.0f, 0.94f, 0.80f, beamAlpha));
                    SyncFlashlightBeamAxis();
                }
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
        }

        private static Texture2D BuildFlashlightCookie()
        {
            const int sz = 128;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false, linear: true)
            {
                name = "CTCC_FlashlightReflectorCookie",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Realistic smooth parabolic tungsten reflector profile:
                    // gentle warm core (never a harsh razor-edged circle) + smooth mid halo + soft edge falloff to 0 at r=1
                    float hotspot = Mathf.Exp(-r * r * 5.2f) * 0.62f;
                    float halo = Mathf.Pow(Mathf.Clamp01(1f - r), 1.65f) * 0.44f;
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.56f) * 7.5f, 2f)) * 0.06f;
                    float edgeMask = 1f - Mathf.SmoothStep(0.84f, 1.0f, r);
                    float v = Mathf.Clamp01((hotspot + halo + ring) * edgeMask);
                    px[y * sz + x] = new Color(v, v, v, v);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            if (torchCookie != null) Destroy(torchCookie);
            if (torchBeamMat != null) Destroy(torchBeamMat);
            if (torchBeamMesh != null) Destroy(torchBeamMesh);
        }

        public void Teleport(Transform target) => Teleport(target.position, target.rotation);

        public void Teleport(Vector3 point, Quaternion rotation)
        {
            ClearFocus();
            capsule.enabled = false;
            transform.SetPositionAndRotation(point, rotation);
            pitch = 0f;
            currentVelocity = Vector3.zero;
            eye.transform.localRotation = Quaternion.identity;
            capsule.enabled = true;
            verticalSpeed = 0f;
            stamina = Mathf.Max(stamina, 3f);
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

            bool alternate = settings.alternateBindings;
            float x = Axis(k, alternate ? Key.LeftArrow : Key.A, alternate ? Key.RightArrow : Key.D);
            float z = Axis(k, alternate ? Key.DownArrow : Key.S, alternate ? Key.UpArrow : Key.W);
            bool crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            bool running = (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed) && z > 0f && !crouch && stamina > 0.01f;
            if (running)
            {
                stamina = Mathf.Max(0f, stamina - dt);
                breathAfter = Time.unscaledTime + 2f;
            }
            else if (Time.unscaledTime > breathAfter)
                stamina = Mathf.Min(7f, stamina + dt * (7f / 6f));

            float height = crouch ? 1.10f : HospitalScene.Height;
            if (!crouch && capsule.height < height && HospitalScene.Occupied(Feet))
                height = capsule.height;
            capsule.height = Mathf.MoveTowards(capsule.height, height, dt * 3.6f);
            capsule.center = Vector3.up * (capsule.height * 0.5f);

            float speed = crouch ? 1.2f : running ? 4.2f : WalkSpeed;
            Vector3 desired = transform.TransformDirection(Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f) * speed);
            // Weighty grounded acceleration & deceleration for realistic first-person horror feel
            float accel = desired.sqrMagnitude > 0.01f ? 14f : 11f;
            currentVelocity = Vector3.MoveTowards(currentVelocity, desired, accel * dt);

            Vector3 start = Feet;
            Move(currentVelocity, dt);
            float moved = Vector2.Distance(new Vector2(start.x, start.z), new Vector2(Feet.x, Feet.z));
            stepTravel += moved;
            if (stepTravel > (running ? 1.08f : 0.72f))
            {
                audioBus?.Step(footfalls, running, crouch, Feet, ReportLayer);
                stepTravel = 0f;
            }

            float y = capsule.height - 0.13f;
            float bobX = 0f;
            if (!settings.reduceMotion)
            {
                if (moved > 0.002f)
                {
                    bobPhase += dt * (running ? 13.5f : crouch ? 6.5f : 9.2f);
                    y += Mathf.Sin(bobPhase) * (running ? 0.022f : 0.013f);
                    bobX = Mathf.Cos(bobPhase * 0.5f) * (running ? 0.012f : 0.007f);
                }
                else
                {
                    // Gentle idle breathing sway
                    y += Mathf.Sin(Time.unscaledTime * 1.45f) * 0.004f;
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
                    audioBus?.From("doorLatch", eye.transform.position, 0.55f);
                }
            }
            if (torchOn && !torchSuppressed && !torchTemporarilyLowered && battery > 0f) battery = Mathf.Max(0f, battery - dt);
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
            ApplyTorchOutput(activeTorch || torchEquipBlend > 0.02f, flicker);

            float loweredPitch = (1f - torchEquipBlend) * 26f;
            if (!settings.reduceMotion)
            {
                torchLagX = Mathf.Lerp(torchLagX, Mathf.Clamp(-lookDelta.x * 1.6f, -5.5f, 5.5f), dt * 8f);
                torchLagY = Mathf.Lerp(torchLagY, Mathf.Clamp(lookDelta.y * 1.4f, -4.5f, 4.5f), dt * 8f);
                torchPivot.localPosition = new Vector3(-0.15f, -0.14f - (1f - torchEquipBlend) * 0.07f, 0.14f);
                torchPivot.localRotation = Quaternion.Euler(torchLagY + loweredPitch, torchLagX, 0f);
            }
            else
            {
                torchPivot.localPosition = new Vector3(-0.15f, -0.14f, 0.14f);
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
