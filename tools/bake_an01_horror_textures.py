"""Generate photorealistic procedural 1024x1024 cold-glass condensation & inner handprint mask (AR03 clean).

Output: Prototype/Assets/CTCC/Art/Resources/CTCC/AN01_GlassHandprintMask.png
  - R channel: organic cold-breath radial condensation fog + fine frost micro-beads
  - G channel: realistic anatomical left hand pressed against freezing glass (continuous tapered fingers,
               subtle knuckle creases, full fleshy palm with natural shallow arch, damp skin-oil breakup,
               faint downward slip smear)
  - B channel: meandering gravity condensation drips with droplet beads
"""
from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT_PATH = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC" / "AN01_GlassHandprintMask.png"


def fbm_2d(h: int, w: int, seed: int = 101, freqs=(4, 8, 16, 32, 64, 128)) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 0.5
    for freq in freqs:
        grid = rng.random((freq, freq), dtype=np.float32)
        img = Image.fromarray((grid * 255).astype(np.uint8), mode="L").resize((w, h), Image.Resampling.BICUBIC)
        acc += (np.asarray(img, dtype=np.float32) / 255.0) * amp
        amp *= 0.52
    acc -= acc.min()
    return acc / (acc.max() + 1e-6)


def draw_oval(draw: ImageDraw.ImageDraw, cx: float, cy: float, rx: float, ry: float, angle_deg: float, val: int) -> None:
    """Draw a rotated smooth ellipse."""
    pts = []
    rad = math.radians(angle_deg)
    ca, sa = math.cos(rad), math.sin(rad)
    for i in range(40):
        th = 2.0 * math.pi * i / 40.0
        lx = rx * math.cos(th)
        ly = ry * math.sin(th)
        pts.append((cx + lx * ca - ly * sa, cy + lx * sa + ly * ca))
    draw.polygon(pts, fill=val)


def draw_tapered_segment(
    draw: ImageDraw.ImageDraw,
    p0: tuple[float, float],
    p1: tuple[float, float],
    r0: float,
    r1: float,
    val: int,
) -> None:
    """Draw a smooth continuous tapered capsule (anatomical finger / phalanx body)."""
    dx = p1[0] - p0[0]
    dy = p1[1] - p0[1]
    dist = math.hypot(dx, dy) + 1e-6
    nx = -dy / dist
    ny = dx / dist
    quad = [
        (p0[0] + nx * r0, p0[1] + ny * r0),
        (p1[0] + nx * r1, p1[1] + ny * r1),
        (p1[0] - nx * r1, p1[1] - ny * r1),
        (p0[0] - nx * r0, p0[1] - ny * r0),
    ]
    draw.polygon(quad, fill=val)
    draw.ellipse((p0[0] - r0, p0[1] - r0, p0[0] + r0, p0[1] + r0), fill=val)
    draw.ellipse((p1[0] - r1, p1[1] - r1, p1[0] + r1, p1[1] + r1), fill=val)


def main() -> None:
    size = 1024
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / float(size)

    # --- R CHANNEL: Organic cold-breath condensation fog ---
    n_frost = fbm_2d(size, size, seed=205)
    n_micro = fbm_2d(size, size, seed=307, freqs=(16, 32, 64, 128))
    dx = (xx - 0.50) * 1.15
    dy = (yy - 0.52) * 1.08
    rad = np.sqrt(dx * dx + dy * dy)
    breath = np.clip(1.0 - (rad / (0.42 + 0.16 * n_frost)) ** 1.85, 0.0, 1.0)
    bottom_mist = np.clip((yy - 0.62) / 0.38, 0.0, 1.0) * (0.36 + 0.64 * n_frost) * 0.42
    r_chan = np.clip(breath * (0.62 + 0.46 * n_micro) + bottom_mist, 0.0, 1.0)

    # --- G CHANNEL: Realistic anatomical hand pressed against cold glass ---
    def render_hand_layer(ox: float, oy: float, tilt_deg: float, scale: float, blur_r: float) -> np.ndarray:
        canvas = Image.new("L", (size, size), 0)
        d = ImageDraw.Draw(canvas)
        tr = math.radians(tilt_deg)
        ct, st = math.cos(tr), math.sin(tr)

        def pt(lx: float, ly: float) -> tuple[float, float]:
            lx *= scale
            ly *= scale
            return (ox + lx * ct - ly * st, oy + lx * st + ly * ct)

        def pad(lx: float, ly: float, rx: float, ry: float, ang: float, val: int) -> None:
            px, py = pt(lx, ly)
            draw_oval(d, px, py, rx * scale, ry * scale, ang + tilt_deg, val)

        def finger(
            joints: list[tuple[float, float, float]],
            base_val: int = 212,
            tip_val: int = 252,
        ) -> None:
            """Draw continuous anatomically sculpted finger from knuckle to tip with realistic fingertip pad."""
            for i in range(len(joints) - 1):
                x0, y0, r0 = joints[i]
                x1, y1, r1 = joints[i + 1]
                v = int(base_val + (tip_val - base_val) * ((i + 1) / max(len(joints) - 1, 1)))
                draw_tapered_segment(d, pt(x0, y0), pt(x1, y1), r0 * scale, r1 * scale, v)
            # Subtle emphasized oval fingertip press pad
            tx, ty, tr_r = joints[-1]
            px, py = pt(tx, ty)
            draw_oval(d, px, py, tr_r * 1.15 * scale, tr_r * 1.38 * scale, tilt_deg, tip_val)

        # 1) Full anatomical palm silhouette (continuous natural skin contact, NO hollow donut hole!)
        palm_poly = [
            pt(-86, -34),   # index MCP outer
            pt(-28, -56),   # middle MCP
            pt(32, -52),    # ring MCP
            pt(82, -32),    # pinky MCP outer
            pt(94, 48),     # outer hypothenar
            pt(68, 128),    # outer wrist heel
            pt(4, 148),     # center wrist base
            pt(-66, 134),   # inner thumb heel
            pt(-108, 62),   # thenar curve
        ]
        d.polygon(palm_poly, fill=198)

        # Fleshy higher-pressure palm pads (thenar, hypothenar, metacarpal ridge, heel)
        pad(-56, 60, 52, 68, -22, 236)   # thenar eminence (thumb ball)
        pad(64, 44, 34, 78, 10, 228)     # hypothenar edge
        pad(6, 118, 68, 34, -3, 212)     # wrist heel
        pad(-68, -36, 26, 28, -10, 238)  # index sub-knuckle
        pad(-22, -48, 28, 30, -3, 244)   # middle sub-knuckle
        pad(26, -44, 26, 28, 6, 236)     # ring sub-knuckle
        pad(70, -28, 22, 25, 14, 226)    # pinky sub-knuckle

        # 2) Continuous anatomical 5 fingers (realistic human proportions: middle ~0.82x palm, pinky ~0.64x middle)
        # Thumb (shorter, thicker, splayed out-left with organic inward curve)
        finger([(-86, 48, 28), (-124, 18, 22), (-150, -14, 18.5)], base_val=215, tip_val=252)
        # Index finger (slightly curved inward)
        finger([(-70, -40, 21), (-80, -96, 18.5), (-87, -144, 16.5), (-91, -182, 15)], base_val=212, tip_val=254)
        # Middle finger (longest, subtle organic curve)
        finger([(-20, -50, 22), (-22, -110, 19.5), (-23, -162, 17.5), (-22, -204, 15.5)], base_val=216, tip_val=255)
        # Ring finger (slightly shorter than middle, gently leans right)
        finger([(28, -46, 21), (35, -102, 18.5), (41, -150, 16.5), (44, -186, 14.5)], base_val=212, tip_val=252)
        # Pinky finger (distinctly shorter, ~64% of middle, natural splay)
        finger([(72, -30, 18.5), (88, -74, 16), (100, -112, 14), (108, -142, 12.5)], base_val=206, tip_val=248)

        # Convert to float and carve a subtle, realistic shallow palm-cup & natural palmar/knuckle crease lines!
        arr = np.asarray(canvas, dtype=np.float32) / 255.0
        creases = Image.new("L", (size, size), 0)
        cd = ImageDraw.Draw(creases)
        # Gentle shallow mid-palm arch (only reduces pressure ~26%, NEVER a hollow hole!)
        px, py = pt(4, 24)
        draw_oval(cd, px, py, 44 * scale, 40 * scale, tilt_deg - 8, 86)
        # Subtle palmar heart/head crease lines
        cd.line([pt(-58, -8), pt(8, 2), pt(74, -12)], fill=72, width=max(2, int(6 * scale)))
        cd.line([pt(-74, 28), pt(-14, 34), pt(36, 72)], fill=64, width=max(2, int(5 * scale)))
        # Subtle finger joint crease breaks matched to realistic phalanges
        for jx0, jy0, jx1, jy1 in (
            (-96, -92, -64, -100), (-102, -140, -72, -148),
            (-38, -108, -6, -112), (-38, -160, -8, -164),
            (20, -104, 50, -98), (26, -152, 56, -146),
            (74, -76, 102, -68), (86, -114, 114, -106),
        ):
            cd.line([pt(jx0, jy0), pt(jx1, jy1)], fill=74, width=max(2, int(5.0 * scale)))
        creases = creases.filter(ImageFilter.GaussianBlur(radius=max(3.5, blur_r * 0.75)))
        crease_arr = np.asarray(creases, dtype=np.float32) / 255.0

        hand_img = Image.fromarray(np.clip(arr * (1.0 - crease_arr * 0.72) * 255.0, 0, 255).astype(np.uint8), mode="L")
        if blur_r > 0:
            hand_img = hand_img.filter(ImageFilter.GaussianBlur(radius=blur_r))
        return np.asarray(hand_img, dtype=np.float32) / 255.0

    # Centered cleanly at scale=0.92 with realistic human hand proportions & subtle eerie damp-skin smear
    hand_main = render_hand_layer(518.0, 580.0, tilt_deg=-10.0, scale=0.92, blur_r=7.0)
    hand_drag1 = render_hand_layer(516.0, 558.0, tilt_deg=-10.5, scale=0.91, blur_r=15.0) * 0.34
    hand_drag2 = render_hand_layer(514.0, 538.0, tilt_deg=-11.0, scale=0.90, blur_r=24.0) * 0.16
    hand_raw = np.maximum.reduce([hand_main, hand_drag1, hand_drag2])

    # Organic damp-skin oil micro-mottling so edges feel wet & real on freezing glass
    n_skin = fbm_2d(size, size, seed=419, freqs=(8, 16, 32, 64, 128))
    g_chan = np.clip(hand_raw * (0.64 + 0.46 * n_skin) - 0.04 * (1.0 - n_skin) * hand_raw, 0.0, 1.0)
    # Soft outer safety vignette so zero rectangular boundary can ever appear
    edge_mask = np.clip(1.0 - np.maximum(np.abs(xx - 0.5), np.abs(yy - 0.5)) * 2.12, 0.0, 1.0)
    g_chan *= np.clip(edge_mask * 3.5, 0.0, 1.0)

    # --- B CHANNEL: Organic meandering condensation drip trails ---
    rng = np.random.default_rng(88)
    drip = Image.new("L", (size, size), 0)
    dd = ImageDraw.Draw(drip)
    for _ in range(34):
        x = rng.uniform(170, 850)
        y = rng.uniform(180, 560)
        length = rng.uniform(85, 320)
        steps = int(length / 8)
        prev = (x, y)
        alpha = rng.uniform(85, 195)
        for s in range(steps):
            x += rng.uniform(-1.7, 1.7) + 0.45 * math.sin(y * 0.03)
            y += 8.0
            if y > size - 24:
                break
            t_prog = s / max(steps - 1, 1)
            w = max(1, int(round(1.5 + 2.2 * t_prog)))
            dd.line((prev, (x, y)), fill=int(alpha * (0.35 + 0.65 * t_prog)), width=w)
            prev = (x, y)
        dd.ellipse((x - 4, y - 4, x + 4, y + 6), fill=int(min(235, alpha * 1.2)))
    drip = drip.filter(ImageFilter.GaussianBlur(radius=2.2))
    b_chan = np.asarray(drip, dtype=np.float32) / 255.0

    rgba = np.stack(
        [
            np.clip(r_chan * 255.0, 0, 255).astype(np.uint8),
            np.clip(g_chan * 255.0, 0, 255).astype(np.uint8),
            np.clip(b_chan * 255.0, 0, 255).astype(np.uint8),
            np.full((size, size), 255, dtype=np.uint8),
        ],
        axis=-1,
    )
    OUT_PATH.parent.mkdir(parents=True, exist_ok=True)
    Image.fromarray(rgba, mode="RGBA").save(OUT_PATH, optimize=True)
    print(f"Generated photorealistic glass frost/handprint mask (Pass 2): {OUT_PATH}")


if __name__ == "__main__":
    main()
