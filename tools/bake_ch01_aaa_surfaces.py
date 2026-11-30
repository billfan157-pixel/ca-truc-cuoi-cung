"""CTCC Chapter 1 AAA Graphics Upgrade — Procedural PBR Exterior, Decal & Light Cookie Generator.

Generates 100% original procedural PBR textures into Prototype/Assets/CTCC/Art/Textures/:
1. CampusLawn_{Color,Normal,Mask}.png (2048x2048) — rich wet tropical hospital grass, clover, damp earth & moss
2. FallenLeaves.png + FallenLeaves_Normal.png (1024x1024 RGBA) — wet fallen Vietnamese tropical almond leaves decal
3. MossDamp.png + MossDamp_Normal.png (1024x1024 RGBA) — wet masonry moss, algae streaks & lichen decal
4. WindowGrateCookie_R.png (512x512 grayscale) — authentic 1987 Ward 101 louver + wrought-iron grille moonlight cookie
5. RainSplashParticle.png (256x256 RGBA) — soft monsoon ground/canopy splash mist sprite
Also re-bakes Sign_MainArch.png (and banner signs) via bake_campus_surfaces.build_campus_signs() with zero text clipping.
"""

import math
import sys
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bake_surfaces as BS
import bake_campus_surfaces as BCS

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"


def build_campus_lawn():
    """2048x2048 seamless wet tropical Vietnamese hospital courtyard grass + damp loam + moss."""
    sz = 2048
    macro = BS.fbm(sz, [4, 8, 16, 32], seed=9401)
    mid = BS.fbm(sz, [12, 24, 48, 96], seed=9402)
    fine = BS.fbm(sz, [48, 96, 192, 384], seed=9403)
    # Multi-angle organic grass blade scatter (zero orthogonal woven grid artifacts!)
    rng = Random(9406)
    blade_img = Image.new("L", (sz, sz), 118)
    draw_b = ImageDraw.Draw(blade_img)
    for _ in range(28000):
        x = rng.randrange(sz)
        y = rng.randrange(sz)
        ang = rng.uniform(0.0, math.tau)
        ln = rng.uniform(6.0, 19.0)
        dx = math.cos(ang) * ln
        dy = math.sin(ang) * ln
        val = rng.randint(60, 235)
        w = 1 if rng.random() < 0.72 else 2
        for ox in (-sz, 0, sz):
            for oy in (-sz, 0, sz):
                x0, y0 = x + ox, y + oy
                x1, y1 = x0 + dx, y0 + dy
                if (-24 <= x0 <= sz + 24 and -24 <= y0 <= sz + 24) or (-24 <= x1 <= sz + 24 and -24 <= y1 <= sz + 24):
                    draw_b.line((x0, y0, x1, y1), fill=val, width=w)
    blade_tex = np.asarray(blade_img.filter(ImageFilter.GaussianBlur(0.6)), dtype=np.float32) / 255.0

    # Patchy damp earth / worn footpaths vs lush wet grass & dark clover moss
    soil_mask = np.clip((0.46 - macro * 0.65 - mid * 0.35) * 4.2, 0.0, 1.0)
    clover_mask = np.clip((macro * 0.55 + mid * 0.45 - 0.54) * 3.4, 0.0, 1.0)
    dry_fleck = np.clip((fine * 0.55 + blade_tex * 0.45 - 0.70) * 5.0, 0.0, 1.0) * (1.0 - soil_mask)
    wet_low = np.clip((0.44 - macro) * 4.5, 0.0, 1.0)

    # Core 05 monsoon desaturated botanical palette (authentic wet tropical night grass, zero neon green)
    grass_base = np.full((sz, sz, 3), (0.145, 0.215, 0.128), dtype=np.float32)
    grass_var = grass_base + BS.center(blade_tex)[..., None] * np.array([0.075, 0.105, 0.052], dtype=np.float32)
    clover_col = np.array([0.102, 0.172, 0.106], dtype=np.float32) + BS.center(fine)[..., None] * 0.035
    soil_col = np.array([0.145, 0.125, 0.098], dtype=np.float32) + BS.center(fine)[..., None] * 0.045
    straw_col = np.array([0.295, 0.255, 0.155], dtype=np.float32)

    col = grass_var * (1.0 - clover_mask[..., None] * 0.55) + clover_col * (clover_mask[..., None] * 0.55)
    col = col * (1.0 - soil_mask[..., None] * 0.82) + soil_col * (soil_mask[..., None] * 0.82)
    col = col * (1.0 - dry_fleck[..., None] * 0.42) + straw_col * (dry_fleck[..., None] * 0.42)
    # Wet monsoon darkening in drainage depressions
    col = col * (1.0 - wet_low[..., None] * 0.28)

    # Tactile grass tuft & soil pebble heightfield
    height = (
        0.50
        + BS.center(macro) * 0.14
        + BS.center(mid) * 0.16
        + BS.center(blade_tex) * 0.30 * (1.0 - soil_mask * 0.65)
        + BS.center(fine) * 0.16
        - soil_mask * 0.18
    )
    norm = BS.normal_from_height(height, 6.2)
    ao = np.clip(BS.ao_from_height(height, 10, 0.68) * (0.78 + 0.22 * (1.0 - wet_low)), 0.34, 1.0)
    # Wet blades catch moon glint softly, soil depressions hold a dark damp sheen
    smooth = np.clip(0.22 + blade_tex * 0.18 + wet_low * 0.24 - soil_mask * 0.06, 0.12, 0.58)
    BS.map_set("CampusLawn", col, norm, smooth, ao, metal=0.0)
    print("[AAA] Generated 2048x2048 CampusLawn PBR set")


def build_fallen_leaves_decal():
    """1024x1024 RGBA wet fallen Vietnamese tropical almond (lá bàng) leaves decal + normal."""
    sz = 1024
    rng = Random(9411)
    col_img = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    h_img = Image.new("L", (sz, sz), 0)
    draw_c = ImageDraw.Draw(col_img)
    draw_h = ImageDraw.Draw(h_img)

    cx0, cy0 = sz * 0.5, sz * 0.5
    palettes = [
        (78, 54, 34),   # soggy dark brown
        (96, 62, 34),   # wet russet lá bàng
        (114, 78, 38),  # wet ochre amber
        (62, 68, 38),   # decaying olive-green
        (56, 42, 28),   # deep soaked bark-brown
        (124, 60, 36),  # autumn red-brown tropical almond
    ]

    # Scatter organic cluster denser near center, feathered to zero at edges
    for i in range(135):
        ang = rng.uniform(0, math.tau)
        rad = (rng.random() ** 0.72) * (sz * 0.40)
        x = cx0 + math.cos(ang) * rad
        y = cy0 + math.sin(ang) * rad
        # Elongated obovate lá bàng silhouette
        length = rng.uniform(28, 72)
        width = length * rng.uniform(0.46, 0.66)
        rot = rng.uniform(0, math.tau)
        c, s = math.cos(rot), math.sin(rot)

        pts = []
        steps = 16
        for k in range(steps):
            t = k / float(steps) * math.tau
            # Obovate: wider toward tip (+u), tapered toward stem (-u)
            u = math.cos(t)
            v = math.sin(t) * (0.72 + 0.32 * u)
            px = u * length * 0.5
            py = v * width * 0.5
            wx = x + px * c - py * s
            wy = y + px * s + py * c
            pts.append((wx, wy))

        base = palettes[rng.randrange(len(palettes))]
        jitter = rng.randint(-10, 10)
        r = max(20, min(200, base[0] + jitter))
        g = max(18, min(180, base[1] + jitter))
        b = max(14, min(150, base[2] + jitter))
        # Subtle fade near outer cluster rim
        edge_a = int(max(135, min(245, 250 - (rad / (sz * 0.42)) * 90)))
        draw_c.polygon(pts, fill=(r, g, b, edge_a), outline=(max(12, r - 24), max(12, g - 20), max(10, b - 16), edge_a))

        # Midrib vein + stem
        sx0 = x - (length * 0.52) * c
        sy0 = y - (length * 0.52) * s
        sx1 = x + (length * 0.42) * c
        sy1 = y + (length * 0.42) * s
        draw_c.line((sx0, sy0, sx1, sy1), fill=(max(16, r - 22), max(14, g - 18), max(10, b - 14), edge_a), width=2)

        # Height for normal map (higher along midrib, cupped silhouette)
        lv = rng.randint(155, 235)
        draw_h.polygon(pts, fill=lv)
        draw_h.line((sx0, sy0, sx1, sy1), fill=min(255, lv + 30), width=3)

    # Soften height slightly for smooth bevel normal
    h_blur = h_img.filter(ImageFilter.GaussianBlur(1.6))
    h_arr = np.asarray(h_blur, dtype=np.float32) / 255.0
    norm = BS.normal_from_height(h_arr, 5.5)

    col_img.save(DEST / "FallenLeaves.png", optimize=True)
    BS.save("FallenLeaves_Normal", norm)
    print("[AAA] Generated 1024x1024 FallenLeaves RGBA decal + Normal")


def build_moss_damp_decal():
    """1024x1024 RGBA wet tropical masonry moss, algae drips & damp plinth stain."""
    sz = 1024
    yy, xx = np.mgrid[:sz, :sz]
    u = xx / float(sz)
    v = yy / float(sz)

    # Feathered elliptical mask stronger toward bottom-center for plinth/curb moss
    dx = (u - 0.5) * 2.0
    dy = (v - 0.52) * 2.0
    radial = np.clip(1.0 - (dx * dx * 0.95 + dy * dy * 1.05), 0.0, 1.0)
    radial = radial ** 1.35

    n_macro = BS.fbm(sz, [4, 8, 16, 32], seed=9421)
    n_streak = BS.fbm_aniso(sz, [24, 48, 96], [4, 8, 16], seed=9422)
    n_fine = BS.fbm(sz, [32, 64, 128, 256], seed=9423)

    field = n_macro * 0.45 + n_streak * 0.35 + n_fine * 0.20
    alpha = np.clip((field * radial - 0.14) * 2.9, 0.0, 0.92)
    # Zero border guarantee so DecalProjector never draws a hard box line
    edge_x = np.minimum(u, 1.0 - u) * 14.0
    edge_y = np.minimum(v, 1.0 - v) * 14.0
    border = np.clip(np.minimum(edge_x, edge_y), 0.0, 1.0)
    alpha *= border

    moss_velvet = np.clip((n_fine * 0.65 + n_macro * 0.35 - 0.42) * 3.2, 0.0, 1.0)
    algae_dark = np.array([0.085, 0.115, 0.082], dtype=np.float32)
    moss_green = np.array([0.135, 0.195, 0.105], dtype=np.float32)
    col = algae_dark * (1.0 - moss_velvet[..., None]) + moss_green * moss_velvet[..., None]
    col += BS.center(n_fine)[..., None] * 0.025

    rgba = np.zeros((sz, sz, 4), dtype=np.uint8)
    rgba[..., :3] = np.clip(col * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(DEST / "MossDamp.png", optimize=True)

    h = alpha * (0.45 + 0.55 * n_fine)
    norm = BS.normal_from_height(h, 4.8)
    BS.save("MossDamp_Normal", norm)
    print("[AAA] Generated 1024x1024 MossDamp RGBA decal + Normal")


def build_window_grate_cookie():
    """512x512 grayscale spotlight cookie for Room 101 1987 Vietnamese hospital windows.

    Features:
    - Outer feathered wooden window sash frame (black border guarantees zero URP cookie clamp leak!)
    - Upper horizontal ventilation louver slats (top 26%)
    - Lower steel security grille bars + vertical center mullion + subtle monsoon rain bokeh
    """
    sz = 512
    img = Image.new("L", (sz, sz), 0)
    draw = ImageDraw.Draw(img)

    # Lit glass aperture inset cleanly inside circular spotlight cone
    m_x, m_y = 66, 54
    x0, y0, x1, y1 = m_x, m_y, sz - m_x, sz - m_y
    draw.rectangle((x0, y0, x1, y1), fill=232)

    # Subtle rain-streaked water modulation inside glass panes
    rain_streak = BS.fbm_aniso(sz, [32, 64], [6, 12], seed=9431)
    rain_blotch = BS.fbm(sz, [6, 12, 24], seed=9432)
    glass_arr = np.asarray(img, dtype=np.float32)
    mod = 0.78 + 0.22 * (0.6 * rain_streak + 0.4 * rain_blotch)
    glass_arr *= mod
    img = Image.fromarray(np.clip(glass_arr, 0, 255).astype(np.uint8), mode="L")
    draw = ImageDraw.Draw(img)

    # Outer timber sash frame
    draw.rectangle((x0, y0, x1, y1), outline=0, width=14)

    # Horizontal transom separating upper louvers from main casement panes
    transom_y = y0 + int((y1 - y0) * 0.27)
    draw.rectangle((x0, transom_y - 10, x1, transom_y + 10), fill=0)

    # Upper ventilation louver slats (iconic 1987 Vietnamese hospital casement top!)
    slat_count = 4
    for i in range(1, slat_count):
        sy = int(y0 + (transom_y - y0) * (i / float(slat_count)))
        draw.rectangle((x0, sy - 6, x1, sy + 6), fill=16)

    # Center vertical wooden mullion
    mid_x = sz // 2
    draw.rectangle((mid_x - 10, y0, mid_x + 10, y1), fill=0)

    # Lower horizontal mid-sash bar
    mid_y = transom_y + int((y1 - transom_y) * 0.50)
    draw.rectangle((x0, mid_y - 6, x1, mid_y + 6), fill=0)

    # Authentic 1987 vertical steel security bars inside both lower casement halves
    for side_x0, side_x1 in ((x0 + 14, mid_x - 10), (mid_x + 10, x1 - 14)):
        bars = 3
        for bi in range(1, bars + 1):
            bx = int(side_x0 + (side_x1 - side_x0) * (bi / float(bars + 1)))
            draw.rectangle((bx - 4, transom_y, bx + 4, y1), fill=10)
        # Fine secondary horizontal tie-rods through steel bars
        for frac in (0.25, 0.75):
            hy = int(transom_y + (y1 - transom_y) * frac)
            draw.rectangle((side_x0, hy - 3, side_x1, hy + 3), fill=14)

    # Soft optical penumbra blur (realistic moonlight through rain-wet glass)
    img = img.filter(ImageFilter.GaussianBlur(2.6))

    # Circular spotlight soft vignette mask so cookie always decays smoothly to 0 before texture border
    yy, xx = np.mgrid[:sz, :sz]
    nx = (xx - sz * 0.5) / (sz * 0.47)
    ny = (yy - sz * 0.5) / (sz * 0.47)
    r = np.sqrt(nx * nx + ny * ny)
    circ = np.clip((1.0 - r) / 0.16, 0.0, 1.0)
    arr = np.asarray(img, dtype=np.float32) * circ
    # Hard 0 on outermost 4px border for URP cookie atlas safety
    arr[:4, :] = 0
    arr[-4:, :] = 0
    arr[:, :4] = 0
    arr[:, -4:] = 0

    out = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), mode="L")
    out.save(DEST / "WindowGrateCookie_R.png", optimize=True)
    print("[AAA] Generated 512x512 WindowGrateCookie_R.png")


def build_rain_splash_particle():
    """256x256 RGBA soft monsoon ground-impact splash crown + organic micro-droplet spray."""
    sz = 256
    yy, xx = np.mgrid[:sz, :sz]
    u = (xx - sz * 0.5) / (sz * 0.44)
    v = (yy - sz * 0.64) / (sz * 0.34)
    r = np.sqrt(u * u + v * v)

    # Soft ground-hugging splash mist puff (brighter near impact base, softly fading upward)
    mist = np.exp(-r * r * 3.4) * 0.58 * np.clip(1.0 - v * 0.35, 0.2, 1.0)
    # Asymmetric tiny mist droplets kicked upward
    rng = Random(9441)
    drops = np.zeros((sz, sz), dtype=np.float32)
    for _ in range(18):
        dx = rng.uniform(-0.55, 0.55)
        dy = rng.uniform(-0.75, 0.25)
        rad = rng.uniform(0.055, 0.145)
        amp = rng.uniform(0.28, 0.65)
        d2 = ((u - dx) ** 2 + (v - dy) ** 2) / (rad * rad)
        drops = np.maximum(drops, np.exp(-d2 * 1.6) * amp)
    alpha = np.clip(mist + drops * 0.72, 0.0, 1.0)
    rad_outer = np.sqrt(((xx - sz * 0.5) / (sz * 0.47)) ** 2 + ((yy - sz * 0.5) / (sz * 0.47)) ** 2)
    alpha *= np.clip((1.0 - rad_outer) / 0.22, 0.0, 1.0)

    rgba = np.zeros((sz, sz, 4), dtype=np.uint8)
    rgba[..., 0] = 212
    rgba[..., 1] = 228
    rgba[..., 2] = 238
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(DEST / "RainSplashParticle.png", optimize=True)
    print("[AAA] Generated 256x256 RainSplashParticle.png")


if __name__ == "__main__":
    build_campus_lawn()
    build_fallen_leaves_decal()
    build_moss_damp_decal()
    build_window_grate_cookie()
    build_rain_splash_particle()
    # Regenerate campus signs with auto-fit title width so Sign_MainArch never clips!
    BCS.build_campus_signs()
