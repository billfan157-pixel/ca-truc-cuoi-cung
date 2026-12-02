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


def compose_physical_ink(core_mask: Image.Image, accent_mask: Image.Image,
                         core_rgb: tuple[float, float, float],
                         accent_rgb: tuple[float, float, float],
                         stain_rgb: tuple[float, float, float],
                         seed: int) -> Image.Image:
    """Turn core + accent stroke masks into capillary-bleeding dark wet ink on paper (ZERO neon glow!)."""
    paper = fbm_paper(seed)
    c_arr = np.asarray(core_mask, dtype=np.float32) / 255.0
    a_arr = np.asarray(accent_mask, dtype=np.float32) / 255.0

    # Capillary soak halo bleeding organically along paper fibers around the wet ink strokes!
    c_soak = np.asarray(core_mask.filter(ImageFilter.GaussianBlur(radius=14.0)), dtype=np.float32) / 255.0
    a_soak = np.asarray(accent_mask.filter(ImageFilter.GaussianBlur(radius=18.0)), dtype=np.float32) / 255.0
    soak = np.clip((c_soak * 0.65 + a_soak * 0.92) * (0.52 + 0.85 * paper), 0.0, 1.0)

    # Fine nib ragged edge modulation
    c_wet = np.clip(c_arr * (0.76 + 0.38 * paper), 0.0, 1.0)
    a_wet = np.clip(a_arr * (0.72 + 0.42 * paper), 0.0, 1.0)

    # Edge safety margin so nothing ever touches texture border
    yy, xx = np.mgrid[0:SIZE, 0:SIZE].astype(np.float32) / float(SIZE - 1)
    edge = np.minimum(np.minimum(xx, 1.0 - xx), np.minimum(yy, 1.0 - yy))
    border = np.clip((edge - 0.03) / 0.08, 0.0, 1.0)

    # Dark physical RGB pigments (paper-soak brown-crimson edge -> deep wet crimson/iron core)
    rgb = np.zeros((SIZE, SIZE, 3), dtype=np.float32)
    for ch in range(3):
        base_col = stain_rgb[ch] * (0.82 + 0.30 * paper)
        col = base_col * (1.0 - c_wet) + core_rgb[ch] * c_wet
        col = col * (1.0 - a_wet * 0.92) + accent_rgb[ch] * (a_wet * 0.92)
        rgb[..., ch] = np.clip(col, 0.0, 1.0)

    # Alpha combines crisp core strokes (0.75..1.0) + spreading capillary paper soak (0.15..0.55)
    alpha = np.clip(np.maximum.reduce([c_wet * 0.92, a_wet * 0.96, soak * 0.62]) * border, 0.0, 1.0)
    out = np.concatenate([rgb, alpha[..., None]], axis=-1)
    return Image.fromarray(np.round(out * 255.0).astype(np.uint8), mode="RGBA")


def bake_tray_refuted() -> Image.Image:
    """Visceral crimson-iron ink bleeding & slashing through '0' + torn/scratched blank signature box!"""
    core = Image.new("L", (SIZE, SIZE), 0)
    accent = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    da = ImageDraw.Draw(accent)

    # Printed dark-ink '0' from ledger line & blank signature box lines
    draw_centered(dc, "0", SIZE * 0.50, 390, load_font(True, 310), 235)
    # Scratchy jagged torn/frayed blank signature box at bottom half ("KÝ NHẬN:")
    bx0, by0, bx1, by1 = 188, 635, SIZE - 188, 845
    dc.rectangle([bx0, by0, bx1, by1], outline=210, width=5)
    draw_centered(dc, "KÝ NHẬN NGƯỜI TIẾP NHẬN:", SIZE * 0.50, 672, load_font(True, 30), 220)
    # Torn / scratched empty horizontal signature line with ragged ink gouges
    draw_rough_stroke(dc, (235, 792), (SIZE - 235, 792), width=6, seed=31, val=185, jitter=3.0)
    # Ragged paper tear / pen gouge marks right inside the empty signature area (NO Sci-Fi "[TRỐNG]" text!)
    draw_rough_stroke(da, (340, 742), (430, 785), width=11, seed=32, val=195, jitter=6.0)
    draw_rough_stroke(da, (480, 768), (645, 738), width=9, seed=33, val=175, jitter=7.0)
    add_ink_splatter(da, 515, 760, 115, 36, seed=34, val=180)

    # VISCERAL BLEEDING CRIMSON INK X-SLASHES crossing out '0' (gạch chéo số 0 trên giấy!)
    draw_rough_stroke(da, (275, 535), (755, 235), width=34, seed=41, val=255, jitter=11.0)
    draw_rough_stroke(da, (295, 255), (730, 520), width=26, seed=42, val=242, jitter=10.0)
    # Heavy ink blot bleeding down from the center intersection into the empty signature box!
    add_ink_splatter(da, 512, 392, 175, 75, seed=43, val=235)
    draw_rough_stroke(da, (515, 420), (506, 635), width=13, seed=44, val=215, jitter=5.5)

    return compose_physical_ink(
        core, accent,
        core_rgb=(0.11, 0.10, 0.11),       # dark aged iron-gall black ink
        accent_rgb=(0.46, 0.045, 0.038),   # deep visceral wet crimson-blood ink!
        stain_rgb=(0.28, 0.08, 0.065),     # capillary damp reddish-brown paper soak
        seed=303,
    )


def bake_tray_affirmed() -> Image.Image:
    """Cold sealed iron-black ink ring choking '0' + heavy smeared dark-crimson closure stamp."""
    core = Image.new("L", (SIZE, SIZE), 0)
    accent = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    da = ImageDraw.Draw(accent)

    draw_centered(dc, "0", SIZE * 0.50, 415, load_font(True, 320), 240)
    # Heavy hand-drawn dark ink circle closing the '0'
    rng = np.random.default_rng(11)
    pts = []
    for i in range(76):
        ang = (i / 72.0) * math.tau - 0.35
        rj = 1.0 + 0.04 * math.sin(ang * 3.0) + rng.normal(0.0, 0.012)
        pts.append((SIZE * 0.50 + math.cos(ang) * 185 * rj, 420 + math.sin(ang) * 200 * rj))
    da.line(pts, fill=248, width=24, joint="curve")
    add_ink_splatter(da, SIZE * 0.50, 420, 220, 48, seed=12, val=195)

    # Heavy double-ruled administrative closing line & smudged red rubber stamp
    draw_rough_stroke(da, (210, 680), (SIZE - 210, 680), width=14, seed=13, val=235, jitter=3.5)
    draw_rough_stroke(dc, (250, 704), (SIZE - 250, 704), width=8, seed=14, val=210, jitter=2.5)
    da.rectangle([265, 748, SIZE - 265, 845], outline=228, width=9)
    draw_centered(da, "ĐÃ KHÓA SỔ · 0", SIZE * 0.50, 796, load_font(True, 44), 235)

    return compose_physical_ink(
        core, accent,
        core_rgb=(0.09, 0.11, 0.13),       # cold blue-black iron ink
        accent_rgb=(0.42, 0.06, 0.05),     # smudged administrative crimson stamp ink
        stain_rgb=(0.20, 0.14, 0.12),
        seed=101,
    )


def bake_tray_unverified() -> Image.Image:
    """Trembling dark sepia ink blot & unfinished scratches around '0' + unfilled margin."""
    core = Image.new("L", (SIZE, SIZE), 0)
    accent = Image.new("L", (SIZE, SIZE), 0)
    dc = ImageDraw.Draw(core)
    da = ImageDraw.Draw(accent)

    draw_centered(dc, "0", SIZE * 0.45, 420, load_font(True, 290), 215)
    draw_centered(da, "?", SIZE * 0.64, 410, load_font(True, 220), 235)
    add_ink_splatter(da, SIZE * 0.52, 435, 190, 58, seed=21, val=205)
    draw_rough_stroke(da, (230, 675), (480, 675), width=12, seed=22, val=220, jitter=5.0)
    draw_rough_stroke(da, (540, 678), (780, 672), width=10, seed=23, val=190, jitter=6.0)
    draw_centered(dc, "CHỜ ĐỐI CHIẾU", SIZE * 0.50, 770, load_font(True, 42), 215)

    return compose_physical_ink(
        core, accent,
        core_rgb=(0.14, 0.11, 0.08),       # dried dark sepia ink
        accent_rgb=(0.36, 0.14, 0.06),     # rust-brown smeared ink
        stain_rgb=(0.24, 0.17, 0.11),
        seed=202,
    )


def bake_transparent_empty() -> Image.Image:
    """100% clean transparent PNG so legacy glass slots NEVER display any Sci-Fi glowing symbols."""
    return Image.new("RGBA", (64, 64), (0, 0, 0, 0))


def save_all(name: str, image: Image.Image) -> None:
    for d in OUT_DIRS:
        d.mkdir(parents=True, exist_ok=True)
        image.save(d / name, format="PNG", optimize=True)
    print(f"Wrote diegetic ink texture {name} ({image.size[0]}x{image.size[1]} RGBA)")


def main() -> None:
    save_all("EchoB08_Affirmed.png", bake_tray_affirmed())
    save_all("EchoB08_Unverified.png", bake_tray_unverified())
    save_all("EchoB08_Refuted.png", bake_tray_refuted())
    empty = bake_transparent_empty()
    for branch in ("Affirmed", "Unverified", "Refuted"):
        save_all(f"EchoB08_Glass_{branch}.png", empty)


if __name__ == "__main__":
    main()
