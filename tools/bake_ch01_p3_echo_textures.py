"""CH01 AAA Upgrade (DEC-V37-AN01-03) — B08 Diegetic Physical Ink-Bleed Texture Baker.

Replaces the legacy glowing Sci-Fi hologram textures with 100% physical, dark wet fountain-pen &
crimson-iron ink stains seeping organically into the open hospital Duty Ledger paper fibers:
  - EchoB08_Affirmed.png   : Heavy dark-iron ink ring sealing '0' + smudged red hospital closure stamp
  - EchoB08_Unverified.png : Trembling smeared sepia-iron ink blots & hesitation slashes around '0' + torn margin
  - EchoB08_Refuted.png    : Visceral wet crimson-iron ink seeping & slashing an X through '0' + torn/smeared blank
                             signature box 'KÝ NHẬN' (ZERO glowing cyan neon, ZERO Sci-Fi HUD brackets!)

Alpha channel encodes BOTH final ink density AND smooth bleed-front progression (high values = stroke core that
bleeds first; medium values = capillary paper soak feather; low values = faint damp halo that spreads last)
so PerceptualEcho.shader can animate the crimson ink bleeding LIVE through paper fibers under flashlight!

Strict canon boundary (Core 02 / Core 04 B08):
  - Reflects Minh's F101 decision ONLY.
  - Zero spoilers: NEVER prints Bé An, C01, Khu C, AS-05, or 03:17 death time.
"""
from __future__ import annotations

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT_DIRS = [
    ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC",
    ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures",
]
FONT_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SIZE = 1024


def load_font(bold: bool, size: int) -> ImageFont.FreeTypeFont:
    for cand in (["timesbd.ttf" if bold else "timesi.ttf", "georgia.ttf"]):
        p = Path("C:/Windows/Fonts") / cand
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except OSError:
                pass
    p = FONT_DIR / ("BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf")
    return ImageFont.truetype(str(p), size)


def fbm_paper(seed: int, size: int = SIZE) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 0.52
    for freq in (8, 16, 32, 64, 128):
        g = rng.random((freq, freq), dtype=np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8), mode="L").resize((size, size), Image.Resampling.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0) * amp
        amp *= 0.52
    acc -= acc.min()
    return acc / (acc.max() + 1e-6)


def draw_centered(draw: ImageDraw.ImageDraw, text: str, cx: float, cy: float, font, fill) -> None:
    bbox = draw.textbbox((0, 0), text, font=font)
    tw = bbox[2] - bbox[0]
    th = bbox[3] - bbox[1]
    draw.text((cx - tw * 0.5 - bbox[0], cy - th * 0.5 - bbox[1]), text, font=font, fill=fill)


def add_ink_splatter(draw: ImageDraw.ImageDraw, cx: float, cy: float, radius: float, count: int, seed: int, val: int) -> None:
    rng = np.random.default_rng(seed)
    for _ in range(count):
        ang = rng.uniform(0, math.tau)
        dist = radius * (rng.random() ** 0.65)
        r = rng.uniform(2.5, 13.0) * (1.0 - 0.55 * (dist / max(radius, 1.0)))
        x = cx + math.cos(ang) * dist
        y = cy + math.sin(ang) * dist
        draw.ellipse((x - r, y - r * rng.uniform(0.7, 1.3), x + r, y + r * rng.uniform(0.7, 1.3)), fill=val)


def draw_rough_stroke(draw: ImageDraw.ImageDraw, p0: tuple[float, float], p1: tuple[float, float],
                      width: float, seed: int, val: int, jitter: float = 9.0) -> None:
    """Organic steel-nib scratch / bleeding ink slash with ragged pressure variation."""
    rng = np.random.default_rng(seed)
    steps = 48
    pts = []
    for i in range(steps + 1):
        t = i / float(steps)
        x = p0[0] + (p1[0] - p0[0]) * t + rng.normal(0.0, jitter * math.sin(t * math.pi))
        y = p0[1] + (p1[1] - p0[1]) * t + rng.normal(0.0, jitter * math.sin(t * math.pi))
        pts.append((x, y))
    for i in range(steps):
        t = i / float(steps)
        w = max(3, int(width * (0.45 + 0.75 * math.sin(t * math.pi) + rng.uniform(-0.15, 0.2))))
        draw.line([pts[i], pts[i + 1]], fill=val, width=w)
        if rng.random() < 0.25:
            r = rng.uniform(w * 0.35, w * 0.85)
            mx, my = pts[i]
            draw.ellipse((mx - r, my - r, mx + r, my + r), fill=int(val * 0.85))


def draw_ordered_nib_stroke(
    ink_arr: np.ndarray,
    order_arr: np.ndarray,
    p0: tuple[float, float],
    p1: tuple[float, float],
    w_start: float,
    w_mid: float,
    w_end: float,
    o_start: float,
    o_end: float,
    seed: int,
    val: float,
    jitter: float = 5.5,
    bow: float = 0.0,
    flicks: int = 4,
) -> None:
    """Silky continuous calligraphic steel-nib stroke stamped with smooth anti-aliased ellipses
    (ZERO sawtooth PIL line segments!) + exact earliest-arrival stroke-order mask."""
    rng = np.random.default_rng(seed)
    dx = p1[0] - p0[0]
    dy = p1[1] - p0[1]
    length = max(1.0, math.hypot(dx, dy))
    nx, ny = -dy / length, dx / length
    tx, ty = dx / length, dy / length

    # Dense 1.8px sub-sampling along smooth low-frequency hand trajectory
    n_ctrl = 22
    ctrl_wob = np.cumsum(rng.normal(0.0, 0.45, n_ctrl))
    ctrl_wob -= np.linspace(ctrl_wob[0], ctrl_wob[-1], n_ctrl)
    steps = max(120, int(length / 1.8))
    us = np.linspace(0.0, 1.0, steps)
    wob = np.interp(us, np.linspace(0.0, 1.0, n_ctrl), ctrl_wob)

    # Smooth low-frequency nib pressure modulation
    ctrl_press = 1.0 + rng.normal(0.0, 0.14, n_ctrl)
    press = np.interp(us, np.linspace(0.0, 1.0, n_ctrl), ctrl_press)

    tmp_ink = Image.new("L", (SIZE, SIZE), 0)
    tmp_ord = Image.new("L", (SIZE, SIZE), 255)
    di = ImageDraw.Draw(tmp_ink)
    do = ImageDraw.Draw(tmp_ord)

    pts = []
    for i, u in enumerate(us):
        arc = math.sin(u * math.pi)
        px = p0[0] + dx * u + nx * (bow * arc + wob[i] * jitter * arc)
        py = p0[1] + dy * u + ny * (bow * arc + wob[i] * jitter * arc)
        pts.append((px, py))

        # Taper cleanly at start & razor-sharp pointed dry tail at end!
        taper_in = min(1.0, u / 0.06) if u < 0.06 else 1.0
        taper_out = min(1.0, (1.0 - u) / 0.14) if u > 0.86 else 1.0
        if u < 0.5:
            base_w = w_start + (w_mid - w_start) * (u * 2.0)
        else:
            base_w = w_mid + (w_end - w_mid) * ((u - 0.5) * 2.0)
        r = max(1.1, 0.5 * base_w * press[i] * (0.28 + 0.72 * taper_in) * (0.18 + 0.82 * taper_out))
        oval = int(np.clip(round((o_start + (o_end - o_start) * u) * 255.0), 14, 250))

        # Slight dry-nib split on trailing end (u > 0.78)
        alpha_i = int(np.clip(round(val * (0.72 + 0.28 * taper_out)), 0, 255))
        di.ellipse((px - r, py - r, px + r, py + r), fill=alpha_i)
        ro = r + 14.0
        do.ellipse((px - ro, py - ro, px + ro, py + ro), fill=oval)

        if u > 0.74 and (i % 3 == 0):
            sp = r * 0.92
            sr = max(1.0, r * 0.36)
            di.ellipse((px + nx * sp - sr, py + ny * sp - sr, px + nx * sp + sr, py + ny * sp + sr), fill=int(alpha_i * 0.68))

    # Tiny directional ink-flick micro-drops strictly trailing along stroke velocity
    for _ in range(flicks):
        u = rng.uniform(0.22, 0.92)
        idx = min(steps - 1, int(u * steps))
        bx, by = pts[idx]
        dist_f = rng.uniform(11.0, 30.0)
        lat = rng.normal(0.0, 7.5)
        fx = bx + tx * dist_f + nx * lat
        fy = by + ty * dist_f + ny * lat
        r = rng.uniform(1.8, 4.4)
        oval = int(np.clip(round((o_start + (o_end - o_start) * u + 0.025) * 255.0), 14, 252))
        di.ellipse((fx - r, fy - r * 0.85, fx + r, fy + r * 0.85), fill=int(val * 0.80))
        do.ellipse((fx - r - 9, fy - r - 9, fx + r + 9, fy + r + 9), fill=oval)

    # Anti-alias edges slightly and merge cleanly (ink = max, order = EARLIEST arrival min so crossings never cut holes!)
    ink_s = np.asarray(tmp_ink.filter(ImageFilter.GaussianBlur(radius=0.85)), dtype=np.float32)
    ord_s = np.asarray(tmp_ord, dtype=np.float32)
    np.maximum(ink_arr, ink_s, out=ink_arr)
    np.minimum(order_arr, ord_s, out=order_arr)


def finalize_order_map(order_arr: np.ndarray) -> Image.Image:
    """Smooth order corridors gently while preserving earliest-arrival ordering at stroke intersections."""
    im = Image.fromarray(np.clip(np.round(order_arr), 0, 255).astype(np.uint8), mode="L")
    blurred = np.asarray(im.filter(ImageFilter.GaussianBlur(radius=3.5)), dtype=np.float32)
    painted = order_arr < 252.0
    out = np.where(painted, order_arr * 0.82 + blurred * 0.18, np.minimum(blurred, 255.0))
    return Image.fromarray(np.clip(np.round(out), 0, 255).astype(np.uint8), mode="L")


def compose_physical_ink(core_mask: Image.Image, accent_mask: Image.Image,
                         core_rgb: tuple[float, float, float],
                         accent_rgb: tuple[float, float, float],
                         stain_rgb: tuple[float, float, float],
                         seed: int) -> Image.Image:
    """Turn core + accent stroke masks into capillary-bleeding dark wet ink on paper (ZERO neon glow!)."""
    paper = fbm_paper(seed)
    c_arr = np.asarray(core_mask, dtype=np.float32) / 255.0
    a_arr = np.asarray(accent_mask, dtype=np.float32) / 255.0

    # Tight organic capillary soak halo bleeding strictly around real nib strokes (no giant muddy puddle!)
    c_soak = np.asarray(core_mask.filter(ImageFilter.GaussianBlur(radius=7.5)), dtype=np.float32) / 255.0
    a_soak = np.asarray(accent_mask.filter(ImageFilter.GaussianBlur(radius=10.0)), dtype=np.float32) / 255.0
    soak = np.clip((c_soak * 0.44 + a_soak * 0.68) * (0.45 + 0.90 * paper), 0.0, 1.0)

    c_wet = np.clip(c_arr * (0.80 + 0.32 * paper), 0.0, 1.0)
    a_wet = np.clip(a_arr * (0.78 + 0.36 * paper), 0.0, 1.0)

    yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / float(SIZE - 1)
    edge = np.minimum(np.minimum(xx, 1.0 - xx), np.minimum(yy, 1.0 - yy))
    border = np.clip((edge - 0.03) / 0.08, 0.0, 1.0)

    rgb = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    for ch in range(3):
        base_col = stain_rgb[ch] * (0.82 + 0.30 * paper)
        col = base_col * (1.0 - c_wet) + core_rgb[ch] * c_wet
        col = col * (1.0 - a_wet * 0.94) + accent_rgb[ch] * (a_wet * 0.94)
        rgb[..., ch] = np.clip(col, 0.0, 1.0)

    alpha = np.clip(np.maximum.reduce([c_wet * 0.92, a_wet * 0.96, soak * 0.44]) * border, 0.0, 1.0)
    out = np.concatenate([rgb, alpha[..., None]], axis=-1)
    return Image.fromarray(np.round(out * 255.0).astype(np.uint8), mode="RGBA")


def stamp_base_order(order_arr: np.ndarray, mask_img: Image.Image, order_val: float) -> None:
    dil = np.asarray(mask_img.filter(ImageFilter.MaxFilter(size=15)), dtype=np.float32)
    order_arr[:] = np.where(dil > 24.0, np.minimum(order_arr, order_val), order_arr)


def bake_tray_refuted() -> tuple[Image.Image, Image.Image]:
    """2 raw asymmetric diagonal steel-nib slashes drawn sequentially across '0' + angry scratch across KÝ NHẬN!
    Zero symmetrical star/asterisk splatter!"""
    core = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    accent_arr = np.zeros((SIZE, SIZE), dtype=np.float32)
    order_arr = np.full((SIZE, SIZE), 255.0, dtype=np.float32)

    # Base printed ledger '0' & blank signature box appear first (order ~0.09..0.13)
    draw_centered(dc, "0", SIZE * 0.50, 388, load_font(True, 308), 232)
    bx0, by0, bx1, by1 = 188, 636, SIZE - 188, 846
    dc.rectangle([bx0, by0, bx1, by1], outline=208, width=5)
    draw_centered(dc, "KÝ NHẬN NGƯỜI TIẾP NHẬN:", SIZE * 0.50, 672, load_font(True, 30), 218)
    draw_rough_stroke(dc, (232, 792), (SIZE - 232, 792), width=5, seed=31, val=182, jitter=2.0)
    stamp_base_order(order_arr, core, 26.0)

    # STROKE 1 (order 0.18 -> 0.52): Raw asymmetric diagonal down-right slash (-31 deg) across '0',
    # heavy wet jab start tapering smoothly to a razor-sharp dry tail!
    draw_ordered_nib_stroke(
        accent_arr, order_arr,
        p0=(252, 224), p1=(774, 534),
        w_start=26, w_mid=21, w_end=6,
        o_start=0.18, o_end=0.52,
        seed=401, val=254, jitter=5.2, bow=28.0, flicks=4,
    )

    # STROKE 2 (order 0.58 -> 0.86): Deliberately steeper, offset second slash (+47 deg) top-right -> bottom-left!
    draw_ordered_nib_stroke(
        accent_arr, order_arr,
        p0=(688, 178), p1=(316, 582),
        w_start=20, w_mid=23, w_end=5,
        o_start=0.58, o_end=0.86,
        seed=402, val=246, jitter=5.8, bow=-22.0, flicks=4,
    )

    # STROKE 3 (order 0.80 -> 0.96): Angry raw nib cross-out scribble slashing through the empty KÝ NHẬN line!
    draw_ordered_nib_stroke(
        accent_arr, order_arr,
        p0=(268, 768), p1=(716, 738),
        w_start=13, w_mid=11, w_end=5,
        o_start=0.80, o_end=0.91,
        seed=403, val=228, jitter=4.2, bow=-11.0, flicks=3,
    )
    draw_ordered_nib_stroke(
        accent_arr, order_arr,
        p0=(708, 740), p1=(396, 784),
        w_start=9, w_mid=8, w_end=4,
        o_start=0.90, o_end=0.97,
        seed=404, val=204, jitter=3.8, bow=10.0, flicks=2,
    )

    accent = Image.fromarray(np.clip(np.round(accent_arr), 0, 255).astype(np.uint8), mode="L")
    rgba = compose_physical_ink(
        core, accent,
        core_rgb=(0.11, 0.10, 0.11),
        accent_rgb=(0.44, 0.042, 0.036),
        stain_rgb=(0.26, 0.075, 0.060),
        seed=303,
    )
    return rgba, finalize_order_map(order_arr)


def bake_tray_affirmed() -> tuple[Image.Image, Image.Image]:
    """Cold sealed iron-black ink ring choking '0' + heavy smeared dark-crimson closure stamp."""
    core = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    accent_arr = np.zeros((SIZE, SIZE), dtype=np.float32)
    order_arr = np.full((SIZE, SIZE), 255.0, dtype=np.float32)

    draw_centered(dc, "0", SIZE * 0.50, 415, load_font(True, 320), 240)
    stamp_base_order(order_arr, core, 26.0)

    # Hand-drawn dark ink circle closing the '0' drawn sequentially (0.18 -> 0.62)
    rng = np.random.default_rng(11)
    tmp_i = Image.new("L", (SIZE, SIZE), 0)
    tmp_o = Image.new("L", (SIZE, SIZE), 255)
    di, do = ImageDraw.Draw(tmp_i), ImageDraw.Draw(tmp_o)
    for i in range(220):
        u = i / 219.0
        ang = u * math.tau * 1.04 - 0.35
        rj = 1.0 + 0.04 * math.sin(ang * 3.0) + rng.normal(0.0, 0.005)
        px = SIZE * 0.50 + math.cos(ang) * 185 * rj
        py = 420 + math.sin(ang) * 200 * rj
        r = 10.5 * (0.75 + 0.35 * math.sin(u * math.pi))
        oval = int(round((0.18 + 0.44 * u) * 255.0))
        di.ellipse((px - r, py - r, px + r, py + r), fill=248)
        do.ellipse((px - r - 14, py - r - 14, px + r + 14, py + r + 14), fill=oval)
    np.maximum(accent_arr, np.asarray(tmp_i.filter(ImageFilter.GaussianBlur(0.8)), dtype=np.float32), out=accent_arr)
    np.minimum(order_arr, np.asarray(tmp_o, dtype=np.float32), out=order_arr)

    draw_ordered_nib_stroke(accent_arr, order_arr, (210, 680), (SIZE - 210, 680), 13, 12, 8, 0.64, 0.80, seed=13, val=235, jitter=2.6, bow=2.0, flicks=2)
    draw_ordered_nib_stroke(accent_arr, order_arr, (250, 704), (SIZE - 250, 704), 8, 8, 5, 0.72, 0.86, seed=14, val=210, jitter=2.0, bow=-1.5, flicks=0)
    stamp_im = Image.new("L", (SIZE, SIZE), 0)
    ds = ImageDraw.Draw(stamp_im)
    ds.rectangle([265, 748, SIZE - 265, 845], outline=228, width=9)
    draw_centered(ds, "ĐÃ KHÓA SỔ · 0", SIZE * 0.50, 796, load_font(True, 44), 235)
    np.maximum(accent_arr, np.asarray(stamp_im, dtype=np.float32), out=accent_arr)
    stamp_base_order(order_arr, stamp_im, 228.0)

    accent = Image.fromarray(np.clip(np.round(accent_arr), 0, 255).astype(np.uint8), mode="L")
    rgba = compose_physical_ink(
        core, accent,
        core_rgb=(0.09, 0.11, 0.13),
        accent_rgb=(0.42, 0.06, 0.05),
        stain_rgb=(0.20, 0.14, 0.12),
        seed=101,
    )
    return rgba, finalize_order_map(order_arr)


def bake_tray_unverified() -> tuple[Image.Image, Image.Image]:
    """Trembling dark sepia ink blot & unfinished scratches around '0' + unfilled margin."""
    core = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    accent_arr = np.zeros((SIZE, SIZE), dtype=np.float32)
    order_arr = np.full((SIZE, SIZE), 255.0, dtype=np.float32)

    draw_centered(dc, "0", SIZE * 0.45, 420, load_font(True, 290), 215)
    stamp_base_order(order_arr, core, 26.0)

    q_im = Image.new("L", (SIZE, SIZE), 0)
    draw_centered(ImageDraw.Draw(q_im), "?", SIZE * 0.66, 410, load_font(True, 220), 235)
    np.maximum(accent_arr, np.asarray(q_im, dtype=np.float32), out=accent_arr)
    stamp_base_order(order_arr, q_im, 118.0)

    draw_ordered_nib_stroke(accent_arr, order_arr, (230, 675), (480, 675), 11, 10, 6, 0.55, 0.74, seed=22, val=220, jitter=4.0, bow=4.0, flicks=2)
    draw_ordered_nib_stroke(accent_arr, order_arr, (540, 678), (780, 672), 9, 8, 5, 0.76, 0.90, seed=23, val=190, jitter=4.5, bow=-4.0, flicks=2)
    lbl = Image.new("L", (SIZE, SIZE), 0)
    draw_centered(ImageDraw.Draw(lbl), "CHỜ ĐỐI CHIẾU", SIZE * 0.50, 770, load_font(True, 42), 215)
    np.maximum(accent_arr, np.asarray(lbl, dtype=np.float32), out=accent_arr)
    stamp_base_order(order_arr, lbl, 226.0)

    accent = Image.fromarray(np.clip(np.round(accent_arr), 0, 255).astype(np.uint8), mode="L")
    rgba = compose_physical_ink(
        core, accent,
        core_rgb=(0.14, 0.11, 0.08),
        accent_rgb=(0.36, 0.14, 0.06),
        stain_rgb=(0.24, 0.17, 0.11),
        seed=202,
    )
    return rgba, finalize_order_map(order_arr)


def bake_transparent_empty() -> Image.Image:
    """100% clean transparent PNG so legacy glass slots NEVER display any Sci-Fi glowing symbols."""
    return Image.new("RGBA", (64, 64), (0, 0, 0, 0))


def save_all(name: str, image: Image.Image) -> None:
    for d in OUT_DIRS:
        d.mkdir(parents=True, exist_ok=True)
        image.save(d / name, format="PNG", optimize=True)
    print(f"Wrote diegetic ink texture {name} ({image.size[0]}x{image.size[1]} {image.mode})")


def main() -> None:
    for branch, fn in (("Affirmed", bake_tray_affirmed), ("Unverified", bake_tray_unverified), ("Refuted", bake_tray_refuted)):
        rgba, order = fn()
        save_all(f"EchoB08_{branch}.png", rgba)
        save_all(f"EchoB08_Order_{branch}.png", order)
    empty = bake_transparent_empty()
    for branch in ("Affirmed", "Unverified", "Refuted"):
        save_all(f"EchoB08_Glass_{branch}.png", empty)


if __name__ == "__main__":
    main()
