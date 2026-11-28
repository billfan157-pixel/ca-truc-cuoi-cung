using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum FreeCursorKind
    {
        Hidden = 0,
        Pointer = 1,
        InteractiveHand = 2,
        GrabRotate = 3,
        PenNib = 4
    }

    /// <summary>
    /// Commercial FPS horror cursor system (Issue 11):
    /// - Generates crisp, high-contrast dark-outlined hardware cursors (32/40/52px via Accessibility cursorSize)
    ///   for free-cursor interactions (Inventory, Physical Inspector, Phone 3D, Envelope 3D, F101/AN02, Pause/Settings).
    /// - Warm-ivory (#FAF6E8) or high-contrast amber-yellow (#FFE866) core inside a bold charcoal outline (#080B0A)
    ///   guarantees instant legibility over both dark 2012 shadows and bright 2005 white paper surfaces.
    /// - Zero per-frame allocations; caches generated textures and updates OS hardware cursor only on state changes.
    /// </summary>
    public sealed class HospitalCursorSystem : MonoBehaviour
    {
        private readonly Dictionary<int, (Texture2D tex, Vector2 hotspot)> cache = new();
        private FreeCursorKind currentKind = FreeCursorKind.Hidden;
        private int currentSizeTier = 1;
        private bool currentHighContrast;
        private bool appliedOnce;

        public FreeCursorKind ActiveKind => currentKind;

        public void SetHidden()
        {
            Apply(FreeCursorKind.Hidden, currentSizeTier, currentHighContrast);
        }

        public void Apply(FreeCursorKind kind, int sizeTier, bool highContrast)
        {
            int clampedSize = Mathf.Clamp(sizeTier, 0, 2);
            if (appliedOnce && kind == currentKind && clampedSize == currentSizeTier && highContrast == currentHighContrast)
                return;

            currentKind = kind;
            currentSizeTier = clampedSize;
            currentHighContrast = highContrast;
            appliedOnce = true;

            if (kind == FreeCursorKind.Hidden || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                return;
            }

            int key = ((int)kind << 4) | (clampedSize << 1) | (highContrast ? 1 : 0);
            if (!cache.TryGetValue(key, out var entry) || entry.tex == null)
            {
                entry = BuildCursorTexture(kind, clampedSize, highContrast);
                cache[key] = entry;
            }
            Cursor.SetCursor(entry.tex, entry.hotspot, CursorMode.Auto);
        }

        private static (Texture2D tex, Vector2 hotspot) BuildCursorTexture(FreeCursorKind kind, int sizeTier, bool highContrast)
        {
            int sz = sizeTier switch
            {
                0 => 32,
                2 => 52,
                _ => 40
            };

            Color32 fill = highContrast
                ? new Color32(255, 234, 102, 255)  // High-contrast bright amber-yellow
                : new Color32(250, 246, 232, 255); // Commercial warm-ivory
            Color32 outline = new Color32(8, 11, 10, 255);
            Color32 accent = highContrast
                ? new Color32(255, 198, 56, 255)
                : new Color32(198, 212, 168, 255);

            var mask = new byte[sz * sz]; // 0 = empty, 1 = fill, 2 = accent
            Vector2 hotspot = new(sz * 0.5f, sz * 0.5f);

            // Rasterize shape in top-down pixel coordinates (px=0..sz-1, py=0..sz-1 where py=0 is TOP of cursor!)
            switch (kind)
            {
                case FreeCursorKind.Pointer:
                    hotspot = new Vector2(Mathf.Round(sz * 0.14f), Mathf.Round(sz * 0.10f));
                    DrawPointerShape(mask, sz);
                    break;
                case FreeCursorKind.InteractiveHand:
                    hotspot = new Vector2(Mathf.Round(sz * 0.42f), Mathf.Round(sz * 0.14f));
                    DrawHandShape(mask, sz);
                    break;
                case FreeCursorKind.GrabRotate:
                    hotspot = new Vector2(sz * 0.5f, sz * 0.5f);
                    DrawGrabRotateShape(mask, sz);
                    break;
                case FreeCursorKind.PenNib:
                    hotspot = new Vector2(Mathf.Round(sz * 0.16f), Mathf.Round(sz * 0.84f));
                    DrawPenNibShape(mask, sz);
                    break;
            }

            int borderR = sizeTier == 2 ? 3 : 2;
            var pixels = new Color32[sz * sz];
            for (int py = 0; py < sz; py++)
            {
                for (int px = 0; px < sz; px++)
                {
                    byte m = mask[py * sz + px];
                    Color32 c = new Color32(0, 0, 0, 0);
                    if (m == 1) c = fill;
                    else if (m == 2) c = accent;
                    else
                    {
                        bool nearShape = false;
                        for (int dy = -borderR; dy <= borderR && !nearShape; dy++)
                        {
                            int ny = py + dy;
                            if (ny < 0 || ny >= sz) continue;
                            for (int dx = -borderR; dx <= borderR; dx++)
                            {
                                if (dx * dx + dy * dy > borderR * borderR + 1) continue;
                                int nx = px + dx;
                                if (nx >= 0 && nx < sz && mask[ny * sz + nx] != 0)
                                {
                                    nearShape = true;
                                    break;
                                }
                            }
                        }
                        if (nearShape) c = outline;
                    }
                    // Unity Texture2D y=0 is bottom, while Cursor hotspot y=0 is top -> flip Y when writing texture pixels.
                    int texY = sz - 1 - py;
                    pixels[texY * sz + px] = c;
                }
            }

            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                name = $"CTCC_Cursor_{kind}_{sz}_{(highContrast ? "HC" : "Std")}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return (tex, hotspot);
        }

        private static void DrawPointerShape(byte[] mask, int sz)
        {
            Vector2 p0 = new(sz * 0.14f, sz * 0.10f);
            Vector2 p1 = new(sz * 0.14f, sz * 0.80f);
            Vector2 p2 = new(sz * 0.34f, sz * 0.62f);
            Vector2 p3 = new(sz * 0.50f, sz * 0.88f);
            Vector2 p4 = new(sz * 0.62f, sz * 0.82f);
            Vector2 p5 = new(sz * 0.46f, sz * 0.56f);
            Vector2 p6 = new(sz * 0.72f, sz * 0.54f);
            FillTriangle(mask, sz, p0, p1, p2, 1);
            FillTriangle(mask, sz, p0, p2, p6, 1);
            FillTriangle(mask, sz, p2, p3, p4, 1);
            FillTriangle(mask, sz, p2, p4, p5, 1);
        }

        private static void DrawHandShape(byte[] mask, int sz)
        {
            // Clean legible pointing index finger + palm silhouette
            FillCapsule(mask, sz, new Vector2(sz * 0.42f, sz * 0.17f), new Vector2(sz * 0.42f, sz * 0.52f), sz * 0.085f, 1);
            // Curled middle/ring/pinky fingers
            FillCapsule(mask, sz, new Vector2(sz * 0.56f, sz * 0.38f), new Vector2(sz * 0.56f, sz * 0.56f), sz * 0.072f, 1);
            FillCapsule(mask, sz, new Vector2(sz * 0.68f, sz * 0.43f), new Vector2(sz * 0.68f, sz * 0.60f), sz * 0.068f, 1);
            FillCapsule(mask, sz, new Vector2(sz * 0.78f, sz * 0.49f), new Vector2(sz * 0.78f, sz * 0.65f), sz * 0.060f, 1);
            // Thumb + palm body
            FillCapsule(mask, sz, new Vector2(sz * 0.25f, sz * 0.50f), new Vector2(sz * 0.40f, sz * 0.66f), sz * 0.076f, 1);
            FillCircle(mask, sz, new Vector2(sz * 0.55f, sz * 0.64f), sz * 0.22f, 1);
            FillRect(mask, sz, sz * 0.38f, sz * 0.72f, sz * 0.72f, sz * 0.88f, 2);
        }

        private static void DrawGrabRotateShape(byte[] mask, int sz)
        {
            Vector2 c = new(sz * 0.5f, sz * 0.5f);
            float rOuter = sz * 0.36f;
            float rInner = sz * 0.25f;
            for (int py = 0; py < sz; py++)
            {
                for (int px = 0; px < sz; px++)
                {
                    float dx = px - c.x;
                    float dy = py - c.y;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= rInner && r <= rOuter)
                    {
                        float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        // Two clean opposing circular arc arrows
                        if ((ang > -150f && ang < -25f) || (ang > 30f && ang < 155f))
                            mask[py * sz + px] = 1;
                    }
                }
            }
            // Center grip dot + two arrowheads
            FillCircle(mask, sz, c, sz * 0.085f, 2);
            FillTriangle(mask, sz,
                new Vector2(sz * 0.78f, sz * 0.38f),
                new Vector2(sz * 0.87f, sz * 0.22f),
                new Vector2(sz * 0.66f, sz * 0.24f), 1);
            FillTriangle(mask, sz,
                new Vector2(sz * 0.22f, sz * 0.62f),
                new Vector2(sz * 0.13f, sz * 0.78f),
                new Vector2(sz * 0.34f, sz * 0.76f), 1);
        }

        private static void DrawPenNibShape(byte[] mask, int sz)
        {
            // Ballpoint/fountain pen nib pointing cleanly to bottom-left tip (0.16, 0.84)
            Vector2 tip = new(sz * 0.16f, sz * 0.84f);
            Vector2 shoulderA = new(sz * 0.34f, sz * 0.54f);
            Vector2 shoulderB = new(sz * 0.46f, sz * 0.66f);
            Vector2 barrelEndA = new(sz * 0.74f, sz * 0.14f);
            Vector2 barrelEndB = new(sz * 0.86f, sz * 0.26f);
            FillTriangle(mask, sz, tip, shoulderA, shoulderB, 1);
            FillTriangle(mask, sz, shoulderA, barrelEndA, barrelEndB, 2);
            FillTriangle(mask, sz, shoulderA, barrelEndB, shoulderB, 2);
            FillCircle(mask, sz, tip, sz * 0.045f, 1);
        }

        private static void FillCircle(byte[] mask, int sz, Vector2 c, float r, byte val)
        {
            float r2 = r * r;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(c.x - r));
            int x1 = Mathf.Min(sz - 1, Mathf.CeilToInt(c.x + r));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(c.y - r));
            int y1 = Mathf.Min(sz - 1, Mathf.CeilToInt(c.y + r));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if ((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y) <= r2)
                        mask[y * sz + x] = val;
        }

        private static void FillRect(byte[] mask, int sz, float xMin, float yMin, float xMax, float yMax, byte val)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(xMin));
            int x1 = Mathf.Min(sz - 1, Mathf.CeilToInt(xMax));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(yMin));
            int y1 = Mathf.Min(sz - 1, Mathf.CeilToInt(yMax));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    mask[y * sz + x] = val;
        }

        private static void FillCapsule(byte[] mask, int sz, Vector2 a, Vector2 b, float r, byte val)
        {
            Vector2 ab = b - a;
            float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);
            float r2 = r * r;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - r));
            int x1 = Mathf.Min(sz - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + r));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - r));
            int y1 = Mathf.Min(sz - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + r));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    Vector2 closest = a + ab * t;
                    if ((p - closest).sqrMagnitude <= r2)
                        mask[y * sz + x] = val;
                }
            }
        }

        private static void FillTriangle(byte[] mask, int sz, Vector2 a, Vector2 b, Vector2 c, byte val)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int x1 = Mathf.Min(sz - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int y1 = Mathf.Min(sz - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    Vector2 p = new(x + 0.5f, y + 0.5f);
                    float d1 = Cross2(p - a, b - a);
                    float d2 = Cross2(p - b, c - b);
                    float d3 = Cross2(p - c, a - c);
                    bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
                    bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
                    if (!(hasNeg && hasPos))
                        mask[y * sz + x] = val;
                }
            }
        }

        private static float Cross2(Vector2 u, Vector2 v) => u.x * v.y - u.y * v.x;

        private void OnDestroy()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            foreach (var kv in cache)
                if (kv.Value.tex != null) Destroy(kv.Value.tex);
            cache.Clear();
        }
    }
}
