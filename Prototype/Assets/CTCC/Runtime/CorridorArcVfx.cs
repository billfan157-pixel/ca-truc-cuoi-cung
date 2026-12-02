using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// AAA Procedural Electrical Arc Sparks, Volumetric Smoke Plume, Jagged HDR Arc Bolt &amp; Flash Light VFX
    /// for Act 2 (CH01-T08) Cascading Corridor Fluorescent Blowouts (DEC-V37-AN01-03).
    ///
    /// Self-contained with zero external texture dependencies (bakes clean procedural soft-glow &amp; smoke textures
    /// once on demand), floor-colliding bouncing incandescent sparks, and guaranteed atomic StopAndClear() cleanup.
    /// </summary>
    public sealed class CorridorArcVfx : MonoBehaviour
    {
        private sealed class ActiveBolt
        {
            public GameObject root;
            public LineRenderer line;
            public Light flashLight;
            public Vector3 origin;
            public float elapsed;
            public float duration;
            public float peakIntensity;
        }

        private readonly List<ActiveBolt> activeBolts = new();
        private readonly List<ParticleSystem> activeSystems = new();
        private Material sparkMat;
        private Material smokeMat;
        private Material boltMat;
        private Texture2D sparkTex;
        private Texture2D smokeTex;
        private GameObject floorPlaneCollider;

        public bool HasActiveEffects => activeBolts.Count > 0 || activeSystems.Count > 0;

        private void EnsureResources()
        {
            if (sparkTex == null)
                sparkTex = BuildSoftRadialTexture(64, power: 2.4f, noiseStrength: 0f);
            if (smokeTex == null)
                smokeTex = BuildSoftRadialTexture(128, power: 1.45f, noiseStrength: 0.34f);

            var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            if (sparkMat == null)
            {
                sparkMat = new Material(particleShader) { name = "AN01_ArcSparkMat" };
                sparkMat.SetTexture("_BaseMap", sparkTex);
                sparkMat.SetColor("_BaseColor", new Color(2.6f, 2.0f, 1.15f, 1f));
                ConfigureAdditive(sparkMat);
            }
            if (smokeMat == null)
            {
                smokeMat = new Material(particleShader) { name = "AN01_ArcSmokeMat" };
                smokeMat.SetTexture("_BaseMap", smokeTex);
                smokeMat.SetColor("_BaseColor", new Color(0.56f, 0.66f, 0.72f, 0.42f));
                ConfigureAlphaBlend(smokeMat);
            }
            if (boltMat == null)
            {
                boltMat = new Material(particleShader) { name = "AN01_ArcBoltMat" };
                boltMat.SetColor("_BaseColor", new Color(3.2f, 4.4f, 6.2f, 1f));
                ConfigureAdditive(boltMat);
            }
            if (floorPlaneCollider == null)
            {
                // Lightweight virtual floor plane for realistic incandescent sparks bouncing across wet corridor tiles!
                floorPlaneCollider = new GameObject("AN01_SparkBouncePlane");
                floorPlaneCollider.transform.SetParent(transform, false);
                floorPlaneCollider.transform.position = new Vector3(4.02f, 0.025f, 4.0f);
                floorPlaneCollider.transform.rotation = Quaternion.identity;
            }
        }

        public void TriggerFixtureExplosion(Vector3 ceilingPos, float intensityScale = 1f, bool heavyFinalArc = false)
        {
            EnsureResources();

            // 1) HDR Blue-White Jagged Electrical Arc Bolt + Intense Flash Point Light
            var boltGo = new GameObject("AN01_ArcBolt");
            boltGo.transform.SetParent(transform, false);
            boltGo.transform.position = ceilingPos;

            var lr = boltGo.AddComponent<LineRenderer>();
            lr.sharedMaterial = boltMat;
            lr.useWorldSpace = true;
            lr.positionCount = heavyFinalArc ? 14 : 10;
            lr.startWidth = heavyFinalArc ? 0.042f : 0.026f;
            lr.endWidth = heavyFinalArc ? 0.014f : 0.008f;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            var colGrad = new Gradient();
            colGrad.SetKeys(
                new[] { new GradientColorKey(new Color(0.82f, 0.96f, 1f), 0f), new GradientColorKey(new Color(0.45f, 0.80f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 1f) });
            lr.colorGradient = colGrad;

            var light = boltGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = heavyFinalArc ? new Color(0.76f, 0.93f, 1.0f) : new Color(0.68f, 0.88f, 1.0f);
            light.range = heavyFinalArc ? 16.0f : 11.5f;
            light.intensity = (heavyFinalArc ? 48f : 28f) * intensityScale;
            light.shadows = LightShadows.None;

            var bolt = new ActiveBolt
            {
                root = boltGo,
                line = lr,
                flashLight = light,
                origin = ceilingPos,
                elapsed = 0f,
                duration = heavyFinalArc ? 0.24f : 0.17f,
                peakIntensity = light.intensity
            };
            UpdateBoltVertices(bolt, heavyFinalArc ? 0.72f : 0.48f);
            activeBolts.Add(bolt);

            // 2) Molten Incandescent Spark Shower (Stretched Billboards bouncing off the wet tile floor!)
            var sparkGo = new GameObject("AN01_ArcSparks");
            sparkGo.transform.SetParent(transform, false);
            sparkGo.transform.position = ceilingPos + Vector3.down * 0.08f;
            var ps = sparkGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.25f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.95f, 1.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.6f, heavyFinalArc ? 7.4f : 5.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.014f, 0.036f);
            main.gravityModifier = 1.60f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1.0f, 0.95f, 0.76f, 1f),
                new Color(1.0f, 0.60f, 0.20f, 1f));

            var em = ps.emission;
            em.rateOverTime = 0f;
            int count = Mathf.RoundToInt((heavyFinalArc ? 175 : 120) * intensityScale);
            em.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)count),
                new ParticleSystem.Burst(0.06f, (short)(count / 3))
            });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = heavyFinalArc ? 56f : 42f;
            shape.radius = 0.18f;
            shape.rotation = new Vector3(90f, 0f, 0f); // downward shower toward corridor floor

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.88f, 0.96f, 1.0f), 0f),
                    new GradientColorKey(new Color(1.0f, 0.84f, 0.42f), 0.18f),
                    new GradientColorKey(new Color(1.0f, 0.46f, 0.12f), 0.72f),
                    new GradientColorKey(new Color(0.45f, 0.12f, 0.02f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.95f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = g;

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.SetPlane(0, floorPlaneCollider.transform);
            collision.bounce = new ParticleSystem.MinMaxCurve(0.42f, 0.68f);
            collision.dampen = new ParticleSystem.MinMaxCurve(0.28f, 0.48f);

            var rend = sparkGo.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = sparkMat;
            rend.renderMode = ParticleSystemRenderMode.Stretch;
            rend.velocityScale = 0.058f;
            rend.lengthScale = 3.8f;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            ps.Play();
            activeSystems.Add(ps);

            // 3) Volumetric Electrical Smoke Plume billowing out from blown ballast!
            var smokeGo = new GameObject("AN01_ArcSmoke");
            smokeGo.transform.SetParent(transform, false);
            smokeGo.transform.position = ceilingPos + Vector3.down * 0.12f;
            var sps = smokeGo.AddComponent<ParticleSystem>();
            var smain = sps.main;
            smain.loop = false;
            smain.playOnAwake = false;
            smain.duration = 0.35f;
            smain.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            smain.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.85f);
            smain.startSize = new ParticleSystem.MinMaxCurve(0.65f, heavyFinalArc ? 1.55f : 1.15f);
            smain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            smain.gravityModifier = -0.04f; // slow warm drift
            smain.simulationSpace = ParticleSystemSimulationSpace.World;
            smain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.68f, 0.78f, 0.84f, 0.36f),
                new Color(0.42f, 0.50f, 0.54f, 0.24f));

            var sem = sps.emission;
            sem.rateOverTime = 0f;
            sem.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(heavyFinalArc ? 22 : 14)) });

            var sshape = sps.shape;
            sshape.shapeType = ParticleSystemShapeType.Sphere;
            sshape.radius = 0.28f;

            var ssize = sps.sizeOverLifetime;
            ssize.enabled = true;
            ssize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(1f, 1.95f)));

            var scol = sps.colorOverLifetime;
            scol.enabled = true;
            var sg = new Gradient();
            sg.SetKeys(
                new[] { new GradientColorKey(new Color(0.76f, 0.88f, 0.96f), 0f), new GradientColorKey(new Color(0.26f, 0.32f, 0.36f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.42f, 0.14f), new GradientAlphaKey(0f, 1f) });
            scol.color = sg;

            var srend = smokeGo.GetComponent<ParticleSystemRenderer>();
            srend.sharedMaterial = smokeMat;
            srend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            srend.receiveShadows = false;
            sps.Play();
            activeSystems.Add(sps);
        }

        private void Update()
        {
            float dt = Time.captureFramerate > 0 ? Time.deltaTime : Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = activeBolts.Count - 1; i >= 0; i--)
            {
                var b = activeBolts[i];
                b.elapsed += dt;
                if (b.elapsed >= b.duration || b.root == null)
                {
                    if (b.root != null) Destroy(b.root);
                    activeBolts.RemoveAt(i);
                    continue;
                }
                float k = 1f - (b.elapsed / b.duration);
                float flicker = (Mathf.Sin(b.elapsed * 145f) > -0.35f) ? 1f : 0.25f;
                if (b.flashLight != null)
                    b.flashLight.intensity = b.peakIntensity * k * k * flicker;
                if (b.line != null)
                {
                    b.line.widthMultiplier = k * flicker;
                    UpdateBoltVertices(b, 0.55f);
                }
            }

            for (int i = activeSystems.Count - 1; i >= 0; i--)
            {
                var ps = activeSystems[i];
                if (ps == null || !ps.IsAlive(true))
                {
                    if (ps != null) Destroy(ps.gameObject);
                    activeSystems.RemoveAt(i);
                }
            }
        }

        private static void UpdateBoltVertices(ActiveBolt b, float span)
        {
            if (b.line == null) return;
            int count = b.line.positionCount;
            Vector3 p0 = b.origin + new Vector3(-span * 0.5f, 0f, Random.Range(-0.18f, 0.18f));
            Vector3 p1 = b.origin + new Vector3(span * 0.5f, Random.Range(-0.35f, -0.05f), Random.Range(-0.22f, 0.22f));
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)(count - 1);
                Vector3 pt = Vector3.Lerp(p0, p1, u);
                if (i > 0 && i < count - 1)
                {
                    float jag = Mathf.Sin(u * Mathf.PI) * 0.18f;
                    pt += new Vector3(Random.Range(-jag, jag), Random.Range(-jag * 1.4f, jag * 0.5f), Random.Range(-jag, jag));
                }
                b.line.SetPosition(i, pt);
            }
        }

        public void StopAndClear()
        {
            for (int i = 0; i < activeBolts.Count; i++)
                if (activeBolts[i].root != null) Destroy(activeBolts[i].root);
            activeBolts.Clear();

            for (int i = 0; i < activeSystems.Count; i++)
                if (activeSystems[i] != null) Destroy(activeSystems[i].gameObject);
            activeSystems.Clear();
        }

        private void OnDestroy()
        {
            StopAndClear();
            if (sparkMat != null) Destroy(sparkMat);
            if (smokeMat != null) Destroy(smokeMat);
            if (boltMat != null) Destroy(boltMat);
            if (sparkTex != null) Destroy(sparkTex);
            if (smokeTex != null) Destroy(smokeTex);
        }

        private static void ConfigureAdditive(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // Additive
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3100;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        private static void ConfigureAlphaBlend(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f); // Alpha
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3050;
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        private static Texture2D BuildSoftRadialTexture(int size, float power, float noiseStrength)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Pow(Mathf.Clamp01(1f - r), power);
                    if (noiseStrength > 0f)
                    {
                        float n = Mathf.PerlinNoise(x * 0.085f + 3.1f, y * 0.085f + 7.4f);
                        a *= Mathf.Lerp(1f - noiseStrength, 1f + noiseStrength * 0.35f, n);
                    }
                    byte ab = (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
