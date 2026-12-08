using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CTCC
{
    /// <summary>
    /// Lightweight Unity UI MaskableGraphic drawing organic, variable-width hand-drawn ballpoint ink strokes
    /// (cursive "N. H. Minh" signature, freehand "0" oval loop, diagonal checkmarks, and circular red stamp rings)
    /// directly onto the offscreen F101 RenderTexture with zero runtime texture allocations.
    /// </summary>
    public sealed class DiegeticInkGraphic : MaskableGraphic
    {
        public struct StrokePath
        {
            public Vector2[] Points; // normalized [0..1] inside this RectTransform
            public float WidthPx;
            public Color32 Color;
            public float StartT; // normalized reveal window [0..1]
            public float EndT;
        }

        private readonly List<StrokePath> paths = new(16);
        private float revealProgress = 1f;
        private float alphaMultiplier = 1f;

        public float RevealProgress
        {
            get => revealProgress;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(clamped, revealProgress)) return;
                revealProgress = clamped;
                SetVerticesDirty();
            }
        }

        public float AlphaMultiplier
        {
            get => alphaMultiplier;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(clamped, alphaMultiplier)) return;
                alphaMultiplier = clamped;
                SetVerticesDirty();
            }
        }

        public void ClearPaths()
        {
            paths.Clear();
            SetVerticesDirty();
        }

        public void AddPath(Vector2[] normalizedPoints, float widthPx, Color32 strokeColor, float startT = 0f, float endT = 1f)
        {
            if (normalizedPoints == null || normalizedPoints.Length < 2) return;
            paths.Add(new StrokePath
            {
                Points = normalizedPoints,
                WidthPx = Mathf.Max(1.5f, widthPx),
                Color = strokeColor,
                StartT = Mathf.Clamp01(startT),
                EndT = Mathf.Clamp(endT, startT + 0.001f, 1f)
            });
            SetVerticesDirty();
        }

        public void CommitDirty() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (paths.Count == 0 || revealProgress <= 0.0001f || alphaMultiplier <= 0.001f) return;

            Rect r = rectTransform.rect;
            for (int p = 0; p < paths.Count; p++)
            {
                var path = paths[p];
                if (revealProgress <= path.StartT) continue;
                float localProg = Mathf.Clamp01((revealProgress - path.StartT) / Mathf.Max(0.001f, path.EndT - path.StartT));
                Color32 col = path.Color;
                if (alphaMultiplier < 0.999f)
                    col.a = (byte)Mathf.Clamp(Mathf.RoundToInt(col.a * alphaMultiplier), 0, 255);
                EmitPolyline(vh, r, path.Points, path.WidthPx, col, localProg);
            }
        }

        private static void EmitPolyline(VertexHelper vh, Rect rect, Vector2[] pts, float baseWidth, Color32 col, float progress)
        {
            int segCount = pts.Length - 1;
            if (segCount <= 0 || progress <= 0.001f) return;

            float fLimit = progress * segCount;
            int fullSegs = Mathf.FloorToInt(fLimit);
            float partial = fLimit - fullSegs;

            int pointCount = Mathf.Min(pts.Length, fullSegs + (partial > 0.001f ? 2 : 1));
            if (pointCount < 2) return;

            for (int i = 0; i < pointCount - 1; i++)
            {
                Vector2 aNorm = pts[i];
                Vector2 bNorm = (i == fullSegs && partial > 0.001f && i + 1 < pts.Length)
                    ? Vector2.Lerp(pts[i], pts[i + 1], partial)
                    : pts[i + 1];

                Vector2 a = new(rect.xMin + aNorm.x * rect.width, rect.yMin + aNorm.y * rect.height);
                Vector2 b = new(rect.xMin + bNorm.x * rect.width, rect.yMin + bNorm.y * rect.height);
                Vector2 dir = b - a;
                float len = dir.magnitude;
                if (len < 0.05f) continue;

                Vector2 n = new(-dir.y / len, dir.x / len);
                // Organic ballpoint pressure taper at stroke start & end
                float tA = i / (float)segCount;
                float tB = Mathf.Min(1f, (i + (i == fullSegs ? partial : 1f)) / (float)segCount);
                float wA = baseWidth * (0.62f + 0.38f * Mathf.Sin(Mathf.Clamp01(tA) * Mathf.PI * 0.85f + 0.15f)) * 0.5f;
                float wB = baseWidth * (0.62f + 0.38f * Mathf.Sin(Mathf.Clamp01(tB) * Mathf.PI * 0.85f + 0.15f)) * 0.5f;

                int baseIdx = vh.currentVertCount;
                vh.AddVert(a - n * wA, col, Vector2.zero);
                vh.AddVert(a + n * wA, col, Vector2.up);
                vh.AddVert(b + n * wB, col, Vector2.one);
                vh.AddVert(b - n * wB, col, Vector2.right);
                vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
                vh.AddTriangle(baseIdx, baseIdx + 2, baseIdx + 3);
            }
        }

        // ==================== CANONICAL HAND-DRAWN SPLINE PATHS ====================

        /// <summary>
        /// Authentic calligraphic multi-stroke cursive signature "N. H. Minh" normalized in [0..1] inside SignLineBtn.
        /// Each entry is (points, startT, endT) so the 3D ballpoint nib tracks the exact stroke with pen lifts!
        /// </summary>
        public static readonly (Vector2[] pts, float sT, float eT)[] CursiveMinhSignature =
        {
            // Stroke 1: Cursive "N"
            (new[] {
                new Vector2(0.08f, 0.28f), new Vector2(0.11f, 0.56f), new Vector2(0.14f, 0.80f),
                new Vector2(0.16f, 0.55f), new Vector2(0.19f, 0.32f), new Vector2(0.21f, 0.25f),
                new Vector2(0.24f, 0.56f), new Vector2(0.27f, 0.78f)
            }, 0.00f, 0.18f),
            // Stroke 2: Dot after N
            (new[] { new Vector2(0.29f, 0.27f), new Vector2(0.305f, 0.29f), new Vector2(0.295f, 0.25f) }, 0.20f, 0.23f),
            // Stroke 3: Cursive "H" left stem + bridge + right stem
            (new[] {
                new Vector2(0.35f, 0.78f), new Vector2(0.34f, 0.52f), new Vector2(0.33f, 0.26f),
                new Vector2(0.36f, 0.48f), new Vector2(0.41f, 0.53f), new Vector2(0.44f, 0.76f),
                new Vector2(0.43f, 0.50f), new Vector2(0.425f, 0.27f), new Vector2(0.45f, 0.31f)
            }, 0.26f, 0.44f),
            // Stroke 4: Dot after H
            (new[] { new Vector2(0.475f, 0.27f), new Vector2(0.488f, 0.285f), new Vector2(0.478f, 0.25f) }, 0.46f, 0.49f),
            // Stroke 5: Continuous cursive "Minh" (M -> i -> n -> tall loop h -> trailing underline flourish!)
            (new[] {
                // M
                new Vector2(0.53f, 0.28f), new Vector2(0.55f, 0.64f), new Vector2(0.575f, 0.80f),
                new Vector2(0.595f, 0.52f), new Vector2(0.615f, 0.42f),
                new Vector2(0.640f, 0.68f), new Vector2(0.658f, 0.76f),
                new Vector2(0.665f, 0.45f), new Vector2(0.672f, 0.27f),
                // i
                new Vector2(0.695f, 0.38f), new Vector2(0.708f, 0.52f), new Vector2(0.705f, 0.30f),
                // n
                new Vector2(0.730f, 0.46f), new Vector2(0.742f, 0.52f), new Vector2(0.750f, 0.30f),
                new Vector2(0.768f, 0.48f), new Vector2(0.782f, 0.52f), new Vector2(0.788f, 0.29f),
                // tall cursive h + trailing flourish
                new Vector2(0.818f, 0.52f), new Vector2(0.842f, 0.82f), new Vector2(0.830f, 0.84f),
                new Vector2(0.815f, 0.56f), new Vector2(0.812f, 0.28f),
                new Vector2(0.836f, 0.48f), new Vector2(0.858f, 0.50f), new Vector2(0.868f, 0.30f),
                new Vector2(0.905f, 0.34f), new Vector2(0.935f, 0.36f)
            }, 0.52f, 0.90f),
            // Stroke 6: Dot over "i" + confident quick underline stroke!
            (new[] { new Vector2(0.704f, 0.66f), new Vector2(0.716f, 0.67f), new Vector2(0.708f, 0.64f) }, 0.92f, 0.95f),
            (new[] { new Vector2(0.54f, 0.16f), new Vector2(0.72f, 0.18f), new Vector2(0.91f, 0.21f) }, 0.95f, 1.00f),
        };

        /// <summary>
        /// Evaluates the cursive signature point and whether the pen nib is currently touching the paper at normalized t in [0..1].
        /// </summary>
        public static bool SampleSignatureAt(float t, out Vector2 normPt, out bool penDown)
        {
            t = Mathf.Clamp01(t);
            for (int i = 0; i < CursiveMinhSignature.Length; i++)
            {
                var st = CursiveMinhSignature[i];
                if (t >= st.sT && t <= st.eT)
                {
                    float u = Mathf.Clamp01((t - st.sT) / Mathf.Max(0.0001f, st.eT - st.sT));
                    normPt = SamplePolyline(st.pts, u);
                    penDown = true;
                    return true;
                }
                if (i + 1 < CursiveMinhSignature.Length && t > st.eT && t < CursiveMinhSignature[i + 1].sT)
                {
                    float u = Mathf.Clamp01((t - st.eT) / Mathf.Max(0.0001f, CursiveMinhSignature[i + 1].sT - st.eT));
                    normPt = Vector2.Lerp(st.pts[st.pts.Length - 1], CursiveMinhSignature[i + 1].pts[0], u);
                    penDown = false;
                    return true;
                }
            }
            var last = CursiveMinhSignature[CursiveMinhSignature.Length - 1].pts;
            normPt = last[last.Length - 1];
            penDown = false;
            return true;
        }

        public static Vector2[] BuildHandDrawnOval(int steps = 28)
        {
            var pts = new Vector2[steps + 2];
            for (int i = 0; i <= steps + 1; i++)
            {
                float frac = i / (float)steps;
                // Slightly overlapping hand-drawn ballpoint ellipse around the "0" row
                float ang = -0.35f + frac * Mathf.PI * 2.08f;
                float rx = 0.455f + Mathf.Sin(ang * 3f) * 0.014f;
                float ry = 0.39f + Mathf.Cos(ang * 2f) * 0.020f;
                float cx = 0.50f + frac * 0.012f;
                float cy = 0.49f + Mathf.Sin(frac * Mathf.PI) * 0.018f;
                pts[i] = new Vector2(Mathf.Clamp01(cx + Mathf.Cos(ang) * rx), Mathf.Clamp01(cy + Mathf.Sin(ang) * ry));
            }
            return pts;
        }

        public static readonly Vector2[] HandDrawnCheckmark =
        {
            new Vector2(0.18f, 0.50f),
            new Vector2(0.32f, 0.34f),
            new Vector2(0.44f, 0.22f),
            new Vector2(0.58f, 0.46f),
            new Vector2(0.74f, 0.70f),
            new Vector2(0.88f, 0.86f)
        };

        /// <summary>
        /// Two assertive hand-drawn diagonal slashes (used for striking through "0" on Branch C
        /// and scarring a previous revision's stamp/signature on CH01/CH02/CH06 revisions).
        /// </summary>
        public static readonly (Vector2[] pts, float sT, float eT)[] DoubleStrikeThrough =
        {
            (new[] {
                new Vector2(0.06f, 0.16f), new Vector2(0.28f, 0.34f), new Vector2(0.52f, 0.53f),
                new Vector2(0.74f, 0.70f), new Vector2(0.94f, 0.85f)
            }, 0.00f, 0.48f),
            (new[] {
                new Vector2(0.08f, 0.84f), new Vector2(0.30f, 0.66f), new Vector2(0.51f, 0.49f),
                new Vector2(0.73f, 0.32f), new Vector2(0.92f, 0.16f)
            }, 0.52f, 1.00f)
        };

        /// <summary>
        /// Slightly imperfect red-pencil rectangle boxing the blank receiver signature slot on AS-05B.
        /// </summary>
        public static Vector2[] BuildHandDrawnBox()
        {
            return new[]
            {
                new Vector2(0.05f, 0.89f), new Vector2(0.35f, 0.91f), new Vector2(0.68f, 0.90f), new Vector2(0.95f, 0.88f),
                new Vector2(0.96f, 0.52f), new Vector2(0.94f, 0.12f),
                new Vector2(0.66f, 0.10f), new Vector2(0.34f, 0.11f), new Vector2(0.05f, 0.13f),
                new Vector2(0.04f, 0.50f), new Vector2(0.06f, 0.91f), new Vector2(0.14f, 0.92f)
            };
        }

        /// <summary>
        /// Organic red audit arrow bridging F101's circled "0" to AS-05B's blank receiver slot.
        /// </summary>
        public static readonly (Vector2[] pts, float sT, float eT)[] DiscrepancyBridgeArrow =
        {
            (new[] {
                new Vector2(0.03f, 0.50f), new Vector2(0.22f, 0.56f), new Vector2(0.46f, 0.58f),
                new Vector2(0.72f, 0.54f), new Vector2(0.95f, 0.48f)
            }, 0.00f, 0.78f),
            (new[] {
                new Vector2(0.84f, 0.72f), new Vector2(0.96f, 0.48f), new Vector2(0.83f, 0.26f)
            }, 0.80f, 1.00f)
        };

        public static readonly (Vector2[] pts, float sT, float eT)[] GraphiteDoubleUnderline =
        {
            (new[] { new Vector2(0.04f, 0.24f), new Vector2(0.50f, 0.27f), new Vector2(0.96f, 0.29f) }, 0.00f, 0.50f),
            (new[] { new Vector2(0.08f, 0.10f), new Vector2(0.52f, 0.13f), new Vector2(0.94f, 0.15f) }, 0.55f, 1.00f)
        };

        /// <summary>
        /// Authentic Vietnamese handwritten graphite digit strokes (including European/Vietnamese crossbar on '7').
        /// </summary>
        public static (Vector2[] pts, float sT, float eT)[] BuildHandwrittenDigit(int digit)
        {
            return digit switch
            {
                0 => new[] {
                    (new[] {
                        new Vector2(0.54f, 0.86f), new Vector2(0.32f, 0.78f), new Vector2(0.20f, 0.52f),
                        new Vector2(0.26f, 0.22f), new Vector2(0.50f, 0.14f), new Vector2(0.74f, 0.26f),
                        new Vector2(0.80f, 0.54f), new Vector2(0.70f, 0.80f), new Vector2(0.48f, 0.87f)
                    }, 0f, 1f)
                },
                1 => new[] {
                    (new[] {
                        new Vector2(0.32f, 0.66f), new Vector2(0.54f, 0.86f), new Vector2(0.51f, 0.50f), new Vector2(0.49f, 0.14f)
                    }, 0f, 0.82f),
                    (new[] { new Vector2(0.30f, 0.15f), new Vector2(0.70f, 0.15f) }, 0.84f, 1f)
                },
                2 => new[] {
                    (new[] {
                        new Vector2(0.24f, 0.72f), new Vector2(0.46f, 0.86f), new Vector2(0.72f, 0.76f),
                        new Vector2(0.70f, 0.54f), new Vector2(0.42f, 0.34f), new Vector2(0.20f, 0.16f),
                        new Vector2(0.52f, 0.15f), new Vector2(0.82f, 0.17f)
                    }, 0f, 1f)
                },
                3 => new[] {
                    (new[] {
                        new Vector2(0.26f, 0.78f), new Vector2(0.54f, 0.86f), new Vector2(0.74f, 0.72f),
                        new Vector2(0.64f, 0.55f), new Vector2(0.44f, 0.51f), new Vector2(0.70f, 0.44f),
                        new Vector2(0.76f, 0.26f), new Vector2(0.54f, 0.14f), new Vector2(0.24f, 0.22f)
                    }, 0f, 1f)
                },
                4 => new[] {
                    (new[] {
                        new Vector2(0.60f, 0.86f), new Vector2(0.22f, 0.38f), new Vector2(0.82f, 0.38f)
                    }, 0f, 0.65f),
                    (new[] { new Vector2(0.62f, 0.82f), new Vector2(0.59f, 0.14f) }, 0.68f, 1f)
                },
                5 => new[] {
                    (new[] {
                        new Vector2(0.74f, 0.84f), new Vector2(0.32f, 0.83f), new Vector2(0.28f, 0.54f),
                        new Vector2(0.56f, 0.56f), new Vector2(0.76f, 0.40f), new Vector2(0.68f, 0.20f),
                        new Vector2(0.44f, 0.14f), new Vector2(0.22f, 0.22f)
                    }, 0f, 1f)
                },
                6 => new[] {
                    (new[] {
                        new Vector2(0.68f, 0.84f), new Vector2(0.40f, 0.74f), new Vector2(0.22f, 0.46f),
                        new Vector2(0.26f, 0.20f), new Vector2(0.54f, 0.14f), new Vector2(0.76f, 0.28f),
                        new Vector2(0.72f, 0.48f), new Vector2(0.46f, 0.52f), new Vector2(0.24f, 0.40f)
                    }, 0f, 1f)
                },
                7 => new[] {
                    (new[] {
                        new Vector2(0.22f, 0.82f), new Vector2(0.78f, 0.84f), new Vector2(0.54f, 0.48f), new Vector2(0.36f, 0.14f)
                    }, 0f, 0.76f),
                    (new[] { new Vector2(0.34f, 0.50f), new Vector2(0.70f, 0.52f) }, 0.80f, 1f)
                },
                8 => new[] {
                    (new[] {
                        new Vector2(0.52f, 0.86f), new Vector2(0.28f, 0.76f), new Vector2(0.32f, 0.58f),
                        new Vector2(0.68f, 0.42f), new Vector2(0.74f, 0.22f), new Vector2(0.48f, 0.14f),
                        new Vector2(0.24f, 0.24f), new Vector2(0.30f, 0.44f), new Vector2(0.68f, 0.62f),
                        new Vector2(0.72f, 0.78f), new Vector2(0.50f, 0.86f)
                    }, 0f, 1f)
                },
                9 => new[] {
                    (new[] {
                        new Vector2(0.74f, 0.64f), new Vector2(0.54f, 0.84f), new Vector2(0.28f, 0.76f),
                        new Vector2(0.26f, 0.56f), new Vector2(0.52f, 0.48f), new Vector2(0.74f, 0.62f),
                        new Vector2(0.64f, 0.34f), new Vector2(0.40f, 0.14f)
                    }, 0f, 1f)
                },
                _ => new[] {
                    (new[] { new Vector2(0.22f, 0.50f), new Vector2(0.78f, 0.50f) }, 0f, 1f)
                }
            };
        }

        public static Vector2 SamplePolyline(Vector2[] pts, float u)
        {
            if (pts == null || pts.Length == 0) return new Vector2(0.5f, 0.5f);
            if (pts.Length == 1) return pts[0];
            float f = Mathf.Clamp01(u) * (pts.Length - 1);
            int idx = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(f));
            return Vector2.Lerp(pts[idx], pts[idx + 1], f - idx);
        }
    }
}
