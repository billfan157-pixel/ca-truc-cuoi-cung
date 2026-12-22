#!/usr/bin/env python3
"""Generate 2048x2048 photogrammetry-inspired botanical RGBA + Normal + Mask atlases
for Ca truc cuoi cung (DEC-WORLD-20 · P1-5 Tropical Foliage & Exterior Overhaul).

Outputs into Prototype/Assets/CTCC/Art/Textures/:
  - TropicalLeaf_Color.png / _Normal.png / _Mask.png   (2x2 quadrant Vietnamese cay bang / xa cu boughs)
  - TropicalShrub_Color.png / _Normal.png / _Mask.png  (Alocasia elephant-ear cay ray ribbed frond)
  - TropicalVine_Color.png / _Normal.png / _Mask.png   (Cascading trau ba / than lan hanging vines)
  - TropicalMoss_Color.png / _Normal.png / _Mask.png   (Velvet tropical bryophyte moss & lichen tuft)
  - TropicalPalm_Color.png / _Normal.png / _Mask.png   (Left half: Areca cau canh frond; Right half: tropical sword fern)

Channel layout for _Mask.png (linear data):
  R = Metallic (0.0)
  G = Ambient Occlusion (0.35..1.0)
  B = Subsurface Translucency Thickness (0.25..0.95 — veins thicker/opaque, blades translucent)
  A = Smoothness (waxy rain-slicked leaf cuticle 0.45..0.82; velvety moss 0.16..0.34)
"""
from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
TEX_DIR.mkdir(parents=True, exist_ok=True)


def _fbm(x: np.ndarray, y: np.ndarray, seed: int = 1, octaves: int = 4) -> np.ndarray:
    """Fast vectorized deterministic value-noise fBM in [0, 1]."""
    out = np.zeros_like(x, dtype=np.float32)
    amp = 0.5
    freq = 1.0
    norm = 0.0
    for o in range(octaves):
        fx = x * freq + seed * 17.31 + o * 5.73
        fy = y * freq + seed * 29.17 + o * 11.41
        ix = np.floor(fx).astype(np.int32)
        iy = np.floor(fy).astype(np.int32)
        tx = fx - ix
        ty = fy - iy
        tx = tx * tx * (3.0 - 2.0 * tx)
        ty = ty * ty * (3.0 - 2.0 * ty)

        def h(a, b):
            aa = a.astype(np.int64)
            bb = b.astype(np.int64)
            n = (aa * 374761393 + bb * 668265263 + np.int64(seed + o) * 1442695041) & 0xFFFFFFFF
            n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
            return ((n ^ (n >> 16)) & 0xFFFFFF).astype(np.float32) / 16777216.0

        v00 = h(ix, iy)
        v10 = h(ix + 1, iy)
        v01 = h(ix, iy + 1)
        v11 = h(ix + 1, iy + 1)
        v0 = v00 + (v10 - v00) * tx
        v1 = v01 + (v11 - v01) * tx
        out += (v0 + (v1 - v0) * ty) * amp
        norm += amp
        amp *= 0.5
        freq *= 2.07
    return out / max(norm, 1e-6)


def _height_to_normal(height: np.ndarray, alpha: np.ndarray, strength: float = 3.2) -> np.ndarray:
    """Convert scalar heightfield to OpenGL/Unity tangent-space RGB normal map."""
    gx = np.zeros_like(height, dtype=np.float32)
    gy = np.zeros_like(height, dtype=np.float32)
    gx[:, 1:-1] = (height[:, 2:] - height[:, :-2]) * 0.5 * strength
    gy[1:-1, :] = (height[2:, :] - height[:-2, :]) * 0.5 * strength
    # Mask gradients softly outside alpha so borders don't spike
    m = np.clip(alpha * 1.4, 0.0, 1.0)
    nx = -gx * m
    ny = gy * m
    nz = np.ones_like(height, dtype=np.float32)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    rgb = np.stack([
        (nx * inv * 0.5 + 0.5),
        (ny * inv * 0.5 + 0.5),
        (nz * inv * 0.5 + 0.5),
    ], axis=-1)
    return np.clip(rgb * 255.0 + 0.5, 0, 255).astype(np.uint8)


def _bleed_rgb(rgb: np.ndarray, alpha: np.ndarray, passes: int = 8) -> np.ndarray:
    """Dilate RGB into transparent pixels so mipmaps never bleed dark black fringe halos."""
    out = rgb.copy()
    mask = alpha > 0.08
    for _ in range(passes):
        if np.all(mask):
            break
        padded_rgb = np.pad(out, ((1, 1), (1, 1), (0, 0)), mode="edge")
        padded_m = np.pad(mask.astype(np.float32), ((1, 1), (1, 1)), mode="edge")
        acc = np.zeros_like(out)
        wsum = np.zeros(mask.shape, dtype=np.float32)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx == 0 and dy == 0:
                    continue
                sl_y = slice(1 + dy, 1 + dy + mask.shape[0])
                sl_x = slice(1 + dx, 1 + dx + mask.shape[1])
                wm = padded_m[sl_y, sl_x]
                acc += padded_rgb[sl_y, sl_x] * wm[..., None]
                wsum += wm
        fill = (~mask) & (wsum > 0.0)
        out[fill] = acc[fill] / wsum[fill, None]
        mask = mask | fill
    return out


def _save_trio(stem: str, rgb: np.ndarray, alpha: np.ndarray, height: np.ndarray,
               ao: np.ndarray, sss: np.ndarray, smooth: np.ndarray, normal_strength: float = 3.2):
    rgb_clean = _bleed_rgb(np.clip(rgb, 0.0, 1.0), alpha, passes=10)
    rgba = np.concatenate([
        np.clip(rgb_clean * 255.0 + 0.5, 0, 255).astype(np.uint8),
        np.clip(alpha * 255.0 + 0.5, 0, 255).astype(np.uint8)[..., None],
    ], axis=-1)
    normal_u8 = _height_to_normal(height, alpha, strength=normal_strength)
    mask_u8 = np.stack([
        np.zeros_like(alpha, dtype=np.uint8),
        np.clip(ao * 255.0 + 0.5, 0, 255).astype(np.uint8),
        np.clip(sss * 255.0 + 0.5, 0, 255).astype(np.uint8),
        np.clip(smooth * 255.0 + 0.5, 0, 255).astype(np.uint8),
    ], axis=-1)

    Image.fromarray(rgba, "RGBA").save(TEX_DIR / f"{stem}_Color.png", optimize=True)
    Image.fromarray(normal_u8, "RGB").save(TEX_DIR / f"{stem}_Normal.png", optimize=True)
    Image.fromarray(mask_u8, "RGBA").save(TEX_DIR / f"{stem}_Mask.png", optimize=True)
    cov = float((alpha > 0.4).mean() * 100.0)
    print(f"  [FOLIAGE ATLAS] {stem} ({rgba.shape[1]}x{rgba.shape[0]}) coverage={cov:.1f}%", flush=True)


def _stamp_leaf(canvas_rgb, canvas_a, canvas_h, canvas_ao, canvas_sss, canvas_sm,
                cx, cy, length, width, angle, shape="obovate",
                base_col=(0.13, 0.27, 0.11), tip_col=(0.24, 0.38, 0.15),
                vein_col=(0.28, 0.40, 0.17), serrate=0.0, seed=1, z_order=0.0):
    """Stamp a single high-detail botanical leaf with central midrib, pinnate veins & water sheen."""
    H, W = canvas_a.shape
    pad = int(max(length, width) * 0.72) + 8
    x0, x1 = max(0, int(cx - pad)), min(W, int(cx + pad))
    y0, y1 = max(0, int(cy - pad)), min(H, int(cy + pad))
    if x1 <= x0 or y1 <= y0:
        return

    yy, xx = np.mgrid[y0:y1, x0:x1].astype(np.float32)
    dx = xx - cx
    dy = yy - cy
    ca, sa = math.cos(-angle), math.sin(-angle)
    # Local coordinates: u along leaf length [0..1] (base=0, tip=1), v across [-1..1]
    u = (dx * ca - dy * sa) / max(length, 1.0)
    v = (dx * sa + dy * ca) / max(width * 0.5, 1.0)

    # Natural organic curved midrib bend
    bend = 0.08 * math.sin(seed * 3.7) * (u * u)
    v_bent = v - bend

    u_c = np.clip(u, 0.0, 1.0)
    if shape == "obovate":  # Cay bang (Terminalia catappa) broad tropical leaf
        profile = np.sin(np.power(u_c, 0.72) * math.pi) * (0.68 + 0.42 * np.power(u_c, 0.6))
    elif shape == "heart":  # Trau ba / Alocasia heart-shaped tropical leaf
        lobe = np.where(u < 0.22, np.sqrt(np.clip(1.0 - np.square((u - 0.22) / 0.26), 0.0, 1.0)), 1.0)
        taper = np.power(np.clip(1.0 - np.maximum(0.0, u - 0.18) / 0.84, 0.0, 1.0), 0.72)
        profile = np.where(u < 0.22, lobe * 0.96, taper * (0.95 + 0.12 * np.sin(u_c * math.pi)))
        # Basal sinus notch near stem
        notch = np.exp(-np.square(u / 0.14)) * np.exp(-np.square(v_bent / 0.22))
        profile = np.maximum(0.0, profile - notch * 0.55)
    elif shape == "lance":  # Narrow Areca palm / sword fern leaflet
        profile = np.sin(np.power(u_c, 0.85) * math.pi) * (1.0 - 0.25 * u_c)
    else:
        profile = np.sin(u_c * math.pi)

    if serrate > 0.0:
        profile = profile * (1.0 + serrate * np.sin(u_c * 38.0 + seed))

    valid_u = (u >= -0.06 if shape == "heart" else u >= 0.0) & (u <= 1.0)
    dist_edge = profile - np.abs(v_bent)
    edge_soft = np.clip(dist_edge * 14.0, 0.0, 1.0) * valid_u.astype(np.float32)

    # Short woody petiole stem at base
    stem_mask = ((u >= -0.14) & (u <= 0.08) & (np.abs(v_bent) < 0.065)).astype(np.float32)
    mask = np.maximum(edge_soft, stem_mask)
    if not np.any(mask > 0.02):
        return

    # Midrib + arched pinnate lateral veins
    midrib = np.exp(-np.square(v_bent / (0.045 * (1.0 - 0.55 * u_c) + 0.012))) * valid_u
    n_veins = 11.0 if shape != "lance" else 5.0
    vein_phase = (u_c * n_veins - np.abs(v_bent) * 1.45) * math.pi * 2.0
    lat_veins = np.power(np.clip(0.5 + 0.5 * np.cos(vein_phase), 0.0, 1.0), 14.0) * (1.0 - np.abs(v_bent) * 0.55) * valid_u
    vein_tot = np.clip(midrib * 1.0 + lat_veins * 0.58, 0.0, 1.0)

    # Micro organic color variation + slight tropical rain-spot / aged leaf-margin patina
    n_var = _fbm(xx * 0.018, yy * 0.018, seed=seed + 31, octaves=3)
    margin_age = np.clip((0.14 - dist_edge) / 0.14, 0.0, 1.0) * np.clip((n_var - 0.42) * 2.2, 0.0, 1.0)

    bc = np.array(base_col, dtype=np.float32)
    tc = np.array(tip_col, dtype=np.float32)
    vc = np.array(vein_col, dtype=np.float32)
    stem_c = np.array([0.16, 0.14, 0.08], dtype=np.float32)

    col = bc * (1.0 - u_c[..., None]) + tc * u_c[..., None]
    col = col * (0.86 + 0.28 * n_var[..., None])
    col = col * (1.0 - vein_tot[..., None] * 0.48) + vc * (vein_tot[..., None] * 0.48)
    col = col * (1.0 - margin_age[..., None] * 0.42) + np.array([0.24, 0.20, 0.09], dtype=np.float32) * (margin_age[..., None] * 0.42)
    is_stem = (stem_mask > edge_soft).astype(np.float32)[..., None]
    col = col * (1.0 - is_stem) + stem_c * is_stem

    # Sculpted 3D V-trough heightfield + raised veins + scalloped inter-vein pillowing
    cup_h = 0.35 + 0.30 * (1.0 - np.exp(-np.abs(v_bent) * 3.5)) * (1.0 - np.abs(v_bent) * 0.45)
    pillow = 0.09 * np.sin(vein_phase * 0.5) ** 2
    leaf_h = np.clip(cup_h + pillow + midrib * 0.30 + lat_veins * 0.14 + z_order * 0.06, 0.0, 1.2)

    leaf_ao = np.clip(0.68 + 0.30 * u_c - 0.12 * midrib + 0.08 * z_order, 0.35, 1.0)
    leaf_sss = np.clip(0.86 - 0.48 * vein_tot - 0.45 * is_stem[..., 0], 0.18, 0.96)
    leaf_sm = np.clip(0.56 + 0.20 * n_var - 0.18 * margin_age - 0.22 * is_stem[..., 0], 0.24, 0.84)

    # Alpha-over compositing with soft anti-aliased edge
    prev_a = canvas_a[y0:y1, x0:x1]
    out_a = mask + prev_a * (1.0 - mask)
    w = mask / np.maximum(out_a, 1e-5)
    # Stronger overwrite where leaf is opaque so top leaves replace underneath leaves cleanly
    blend = np.where(mask > 0.65, mask, w)

    canvas_rgb[y0:y1, x0:x1] = canvas_rgb[y0:y1, x0:x1] * (1.0 - blend[..., None]) + col * blend[..., None]
    canvas_h[y0:y1, x0:x1] = canvas_h[y0:y1, x0:x1] * (1.0 - blend) + leaf_h * blend
    canvas_ao[y0:y1, x0:x1] = canvas_ao[y0:y1, x0:x1] * (1.0 - blend) + leaf_ao * blend
    canvas_sss[y0:y1, x0:x1] = canvas_sss[y0:y1, x0:x1] * (1.0 - blend) + leaf_sss * blend
    canvas_sm[y0:y1, x0:x1] = canvas_sm[y0:y1, x0:x1] * (1.0 - blend) + leaf_sm * blend
    canvas_a[y0:y1, x0:x1] = np.clip(out_a, 0.0, 1.0)


def _draw_stem(canvas_rgb, canvas_a, canvas_h, canvas_ao, canvas_sss, canvas_sm,
               pts, r0, r1, col=(0.15, 0.12, 0.08)):
    """Rasterize a smooth tapered woody branch/vine stem onto the atlas."""
    H, W = canvas_a.shape
    c_arr = np.array(col, dtype=np.float32)
    for seg in range(len(pts) - 1):
        x0, y0 = pts[seg]
        x1, y1 = pts[seg + 1]
        t0 = seg / max(len(pts) - 1, 1)
        t1 = (seg + 1) / max(len(pts) - 1, 1)
        rr = max(r0, r1) + 4
        bx0 = max(0, int(min(x0, x1) - rr))
        bx1 = min(W, int(max(x0, x1) + rr))
        by0 = max(0, int(min(y0, y1) - rr))
        by1 = min(H, int(max(y0, y1) + rr))
        if bx1 <= bx0 or by1 <= by0:
            continue
        yy, xx = np.mgrid[by0:by1, bx0:bx1].astype(np.float32)
        vx, vy = x1 - x0, y1 - y0
        l2 = max(vx * vx + vy * vy, 1e-4)
        proj = np.clip(((xx - x0) * vx + (yy - y0) * vy) / l2, 0.0, 1.0)
        px = x0 + proj * vx
        py = y0 + proj * vy
        dist = np.sqrt((xx - px) ** 2 + (yy - py) ** 2)
        rad = r0 * (1.0 - (t0 + (t1 - t0) * proj)) + r1 * (t0 + (t1 - t0) * proj)
        m = np.clip((rad - dist) * 1.4 + 0.5, 0.0, 1.0)
        if not np.any(m > 0.02):
            continue
        cyl_h = 0.55 + 0.35 * np.sqrt(np.clip(1.0 - np.square(dist / np.maximum(rad, 1.0)), 0.0, 1.0))
        canvas_rgb[by0:by1, bx0:bx1] = canvas_rgb[by0:by1, bx0:bx1] * (1.0 - m[..., None]) + c_arr * m[..., None]
        canvas_h[by0:by1, bx0:bx1] = np.maximum(canvas_h[by0:by1, bx0:bx1], cyl_h * m)
        canvas_ao[by0:by1, bx0:bx1] = canvas_ao[by0:by1, bx0:bx1] * (1.0 - m) + 0.62 * m
        canvas_sss[by0:by1, bx0:bx1] = canvas_sss[by0:by1, bx0:bx1] * (1.0 - m) + 0.10 * m
        canvas_sm[by0:by1, bx0:bx1] = canvas_sm[by0:by1, bx0:bx1] * (1.0 - m) + 0.32 * m
        canvas_a[by0:by1, bx0:bx1] = np.maximum(canvas_a[by0:by1, bx0:bx1], m)


def bake_tropical_leaf_atlas(size: int = 2048):
    """2x2 Quadrant Vietnamese Cay Bang / Xa Cu tropical tree foliage bough atlas (2048^2)."""
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    a = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)
    ao = np.ones((size, size), dtype=np.float32)
    sss = np.full((size, size), 0.7, dtype=np.float32)
    sm = np.full((size, size), 0.55, dtype=np.float32)

    q = size // 2
    palettes = [
        ((0.10, 0.24, 0.10), (0.21, 0.37, 0.14), (0.28, 0.42, 0.16)),  # Deep monsoon green
        ((0.12, 0.26, 0.11), (0.25, 0.39, 0.15), (0.31, 0.44, 0.18)),  # Fresh crown shoot
        ((0.11, 0.22, 0.09), (0.26, 0.32, 0.13), (0.30, 0.36, 0.15)),  # Sun-kissed cay bang amber-green
        ((0.09, 0.21, 0.11), (0.18, 0.34, 0.15), (0.24, 0.39, 0.18)),  # Shaded interior bough
    ]
    for qi in range(4):
        qx = (qi % 2) * q
        qy = (qi // 2) * q
        rng = np.random.default_rng(700 + qi * 37)
        bc, tc, vc = palettes[qi]

        # Main central twig running bottom -> top (image Y=qy+q -> qy+80)
        twig = [
            (qx + q * 0.50, qy + q * 0.96),
            (qx + q * (0.48 + rng.uniform(-0.04, 0.04)), qy + q * 0.68),
            (qx + q * (0.52 + rng.uniform(-0.04, 0.04)), qy + q * 0.40),
            (qx + q * (0.50 + rng.uniform(-0.03, 0.03)), qy + q * 0.18),
        ]
        _draw_stem(rgb, a, h, ao, sss, sm, twig, r0=q * 0.015, r1=q * 0.005)

        # Forked lateral sub-twigs
        for side in (-1, 1):
            for fi, ty in enumerate((0.72, 0.48)):
                sx0 = qx + q * 0.50
                sy0 = qy + q * ty
                sx1 = sx0 + side * q * (0.26 - fi * 0.04)
                sy1 = sy0 - q * (0.18 + rng.uniform(0.0, 0.05))
                _draw_stem(rgb, a, h, ao, sss, sm, [(sx0, sy0), ((sx0 + sx1) * 0.5, (sy0 + sy1) * 0.52), (sx1, sy1)],
                           r0=q * 0.008, r1=q * 0.003)

        # Rosette clusters of broad obovate Cay Bang leaves along twigs (dense silhouette with crisp negative-space sky gaps!)
        leaf_nodes = [
            (0.50, 0.80, -math.pi * 0.72, 0.28, 0.16),
            (0.50, 0.80, -math.pi * 0.28, 0.28, 0.16),
            (0.32, 0.60, -math.pi * 0.82, 0.30, 0.18),
            (0.30, 0.56, -math.pi * 0.58, 0.28, 0.16),
            (0.68, 0.60, -math.pi * 0.18, 0.30, 0.18),
            (0.70, 0.56, -math.pi * 0.42, 0.28, 0.16),
            (0.49, 0.54, -math.pi * 0.66, 0.31, 0.18),
            (0.51, 0.54, -math.pi * 0.34, 0.31, 0.18),
            (0.35, 0.36, -math.pi * 0.76, 0.29, 0.17),
            (0.65, 0.36, -math.pi * 0.24, 0.29, 0.17),
            (0.46, 0.32, -math.pi * 0.60, 0.27, 0.16),
            (0.54, 0.32, -math.pi * 0.40, 0.27, 0.16),
            (0.50, 0.24, -math.pi * 0.50, 0.28, 0.16),
            (0.44, 0.24, -math.pi * 0.68, 0.24, 0.14),
            (0.56, 0.24, -math.pi * 0.32, 0.24, 0.14),
        ]
        for li, (nx, ny, ang, l_f, w_f) in enumerate(leaf_nodes):
            lx = qx + q * (nx + rng.uniform(-0.025, 0.025))
            ly = qy + q * (ny + rng.uniform(-0.025, 0.025))
            a_j = ang + rng.uniform(-0.18, 0.18)
            _stamp_leaf(
                rgb, a, h, ao, sss, sm,
                lx, ly, q * l_f * rng.uniform(0.90, 1.12), q * w_f * rng.uniform(0.90, 1.12),
                a_j, shape="obovate", base_col=bc, tip_col=tc, vein_col=vc,
                serrate=0.02, seed=qi * 100 + li, z_order=li / len(leaf_nodes),
            )

    _save_trio("TropicalLeaf", rgb, a, h, ao, sss, sm, normal_strength=4.2)


def bake_tropical_shrub_atlas(size: int = 2048):
    """High-detail Vietnamese Alocasia elephant-ear (cay ray) deeply veined heart-shaped frond (2048^2).
    Guarantees opaque green texel at UV (0.4375, 0.3438) -> image (0.4375, 1-0.3438=0.6562) for solid stems!"""
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    a = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)
    ao = np.ones((size, size), dtype=np.float32)
    sss = np.full((size, size), 0.75, dtype=np.float32)
    sm = np.full((size, size), 0.62, dtype=np.float32)

    # Primary tall Alocasia leaf centered cleanly + two flanking lower understory leaves for rich clump silhouette
    _draw_stem(rgb, a, h, ao, sss, sm,
               [(size * 0.50, size * 0.99), (size * 0.50, size * 0.72), (size * 0.50, size * 0.45)],
               r0=size * 0.022, r1=size * 0.008, col=(0.14, 0.24, 0.10))
    _stamp_leaf(
        rgb, a, h, ao, sss, sm,
        size * 0.34, size * 0.78, size * 0.44, size * 0.32, -math.pi * 0.68,
        shape="heart", base_col=(0.08, 0.20, 0.09), tip_col=(0.16, 0.32, 0.13), vein_col=(0.24, 0.39, 0.16),
        serrate=0.035, seed=11, z_order=0.1,
    )
    _stamp_leaf(
        rgb, a, h, ao, sss, sm,
        size * 0.66, size * 0.78, size * 0.44, size * 0.32, -math.pi * 0.32,
        shape="heart", base_col=(0.08, 0.20, 0.09), tip_col=(0.16, 0.32, 0.13), vein_col=(0.24, 0.39, 0.16),
        serrate=0.035, seed=12, z_order=0.2,
    )
    # Hero central elephant-ear blade covering center & (0.4375, 0.6562) cleanly!
    _stamp_leaf(
        rgb, a, h, ao, sss, sm,
        size * 0.50, size * 0.74, size * 0.68, size * 0.56, -math.pi * 0.50,
        shape="heart", base_col=(0.10, 0.24, 0.10), tip_col=(0.20, 0.38, 0.15), vein_col=(0.30, 0.46, 0.20),
        serrate=0.03, seed=13, z_order=0.8,
    )
    _save_trio("TropicalShrub", rgb, a, h, ao, sss, sm, normal_strength=5.0)


def bake_tropical_vine_atlas(size: int = 2048):
    """Cascading Vietnamese trau ba / than lan hanging facade vine sheet (top-rooted, draping downward!)."""
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    a = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)
    ao = np.ones((size, size), dtype=np.float32)
    sss = np.full((size, size), 0.72, dtype=np.float32)
    sm = np.full((size, size), 0.64, dtype=np.float32)

    rng = np.random.default_rng(904)
    # 7 wavy vertical cascading vine runners hanging from top (y=0) to varied lengths (0.55..0.96)
    runners = [0.10, 0.24, 0.38, 0.51, 0.65, 0.79, 0.91]
    for ri, rx in enumerate(runners):
        drop = rng.uniform(0.62, 0.95)
        steps = 12
        pts = []
        for s in range(steps):
            t = s / float(steps - 1)
            px = (rx + 0.032 * math.sin(t * 7.5 + ri * 1.4)) * size
            py = t * drop * size
            pts.append((px, py))
        _draw_stem(rgb, a, h, ao, sss, sm, pts, r0=size * 0.0085, r1=size * 0.0032, col=(0.14, 0.17, 0.08))

        # Alternating heart-shaped climbing pothos/creeping-fig leaves hanging down each runner
        n_leaves = int(14 + drop * 10)
        for li in range(n_leaves):
            t = 0.04 + (li / float(n_leaves)) * 0.94
            idx_f = t * (steps - 1)
            i0 = min(steps - 2, int(idx_f))
            frac = idx_f - i0
            px = pts[i0][0] * (1.0 - frac) + pts[i0 + 1][0] * frac
            py = pts[i0][1] * (1.0 - frac) + pts[i0 + 1][1] * frac
            side = -1.0 if (li + ri) % 2 == 0 else 1.0
            # Point mostly downward (+pi/2) splayed left/right
            ang = math.pi * 0.5 + side * rng.uniform(0.32, 0.95)
            scale_t = (1.08 - 0.45 * t) * rng.uniform(0.82, 1.18)
            _stamp_leaf(
                rgb, a, h, ao, sss, sm,
                px + side * size * 0.008, py,
                size * 0.095 * scale_t, size * 0.072 * scale_t, ang,
                shape="heart",
                base_col=(0.08, 0.20, 0.08),
                tip_col=(0.18 + rng.uniform(0.0, 0.06), 0.34 + rng.uniform(0.0, 0.05), 0.12),
                vein_col=(0.28, 0.42, 0.17),
                serrate=0.015, seed=ri * 100 + li, z_order=(li % 4) * 0.25,
            )

    _save_trio("TropicalVine", rgb, a, h, ao, sss, sm, normal_strength=4.4)


def bake_tropical_moss_atlas(size: int = 1024):
    """Velvety damp tropical moss & lichen cushion sheet (opaque interior + feathery organic fringe border)."""
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32) / float(size)
    dx = (xx - 0.5) * 2.0
    dy = (yy - 0.5) * 2.0
    rad = np.sqrt(dx * dx + dy * dy)

    n_macro = _fbm(xx * 5.0, yy * 5.0, seed=51, octaves=4)
    n_tuft = _fbm(xx * 24.0, yy * 24.0, seed=73, octaves=4)
    n_micro = _fbm(xx * 96.0, yy * 96.0, seed=97, octaves=3)

    # Organic lobed moss cushion silhouette with feathery bryophyte edge filaments
    edge = 0.84 - rad + (n_macro - 0.5) * 0.42 + (n_tuft - 0.5) * 0.22
    a = np.clip(edge * 6.5, 0.0, 1.0)

    # Rich wet Vietnamese tropical moss palette: deep velvet forest moss, bright yellow-green spore tips, pale lichen flecks
    c_deep = np.array([0.055, 0.115, 0.045], dtype=np.float32)
    c_mid = np.array([0.115, 0.215, 0.075], dtype=np.float32)
    c_tip = np.array([0.215, 0.310, 0.110], dtype=np.float32)
    c_lichen = np.array([0.24, 0.27, 0.18], dtype=np.float32)

    t1 = np.clip(n_tuft * 1.15, 0.0, 1.0)[..., None]
    t2 = np.clip((n_micro - 0.35) * 1.8, 0.0, 1.0)[..., None]
    lichen_m = np.clip((n_macro - 0.68) * 3.5, 0.0, 1.0)[..., None]

    rgb = c_deep * (1.0 - t1) + c_mid * t1
    rgb = rgb * (1.0 - t2 * 0.65) + c_tip * (t2 * 0.65)
    rgb = rgb * (1.0 - lichen_m * 0.45) + c_lichen * (lichen_m * 0.45)

    h = np.clip(n_macro * 0.35 + n_tuft * 0.40 + n_micro * 0.25, 0.0, 1.0) * a
    ao = np.clip(0.42 + 0.56 * (n_tuft * 0.6 + n_micro * 0.4), 0.30, 0.98)
    sss = np.clip(0.32 + 0.35 * n_micro, 0.20, 0.72)
    sm = np.clip(0.18 + 0.18 * n_macro, 0.14, 0.38)  # Matte-damp velvet moss (never plastic!)
    _save_trio("TropicalMoss", rgb, a, h, ao, sss, sm, normal_strength=6.5)


def bake_tropical_palm_fern_atlas(size: int = 2048):
    """Split 2048^2 botanical atlas:
      Left half  (u in [0.0..0.5]): Vietnamese Areca palm (cau canh) pinnate arching frond
      Right half (u in [0.5..1.0]): Tropical monsoon sword fern (duong xi) frond."""
    rgb = np.zeros((size, size, 3), dtype=np.float32)
    a = np.zeros((size, size), dtype=np.float32)
    h = np.zeros((size, size), dtype=np.float32)
    ao = np.ones((size, size), dtype=np.float32)
    sss = np.full((size, size), 0.78, dtype=np.float32)
    sm = np.full((size, size), 0.58, dtype=np.float32)

    half = size // 2
    # --- LEFT HALF: Areca Palm Pinnate Frond (rachis runs bottom->top along x = 0.25*size) ---
    rx = size * 0.25
    _draw_stem(rgb, a, h, ao, sss, sm,
               [(rx, size * 0.99), (rx + size * 0.004, size * 0.52), (rx, size * 0.05)],
               r0=size * 0.011, r1=size * 0.0025, col=(0.20, 0.30, 0.12))
    n_pairs = 26
    for i in range(n_pairs):
        t = 0.06 + (i / float(n_pairs - 1)) * 0.88  # 0=top, 1=bottom
        y_pos = size * (0.94 - t * 0.88)
        env = math.sin(math.pow(t, 0.78) * math.pi)
        leaf_len = half * (0.14 + 0.34 * env)
        leaf_w = size * (0.014 + 0.014 * env)
        for side in (-1.0, 1.0):
            # Angled forward toward tip (-pi/2)
            ang = -math.pi * 0.5 + side * (0.85 - 0.42 * t)
            _stamp_leaf(
                rgb, a, h, ao, sss, sm,
                rx + side * size * 0.004, y_pos, leaf_len, leaf_w, ang,
                shape="lance",
                base_col=(0.12, 0.28, 0.11), tip_col=(0.22, 0.41, 0.15), vein_col=(0.30, 0.46, 0.18),
                serrate=0.0, seed=300 + i * 2 + (0 if side < 0 else 1), z_order=(i % 3) * 0.2,
            )

    # --- RIGHT HALF: Tropical Sword Fern (duong xi) Frond (rachis runs bottom->top along x = 0.75*size) ---
    fx = size * 0.75
    _draw_stem(rgb, a, h, ao, sss, sm,
               [(fx, size * 0.99), (fx - size * 0.003, size * 0.50), (fx, size * 0.04)],
               r0=size * 0.009, r1=size * 0.0022, col=(0.15, 0.22, 0.09))
    n_pinnae = 34
    for i in range(n_pinnae):
        t = i / float(n_pinnae - 1)
        y_pos = size * (0.94 - t * 0.89)
        env = math.sin(math.pow(max(t, 0.02), 0.70) * math.pi)
        pin_len = half * (0.08 + 0.36 * env)
        pin_w = size * (0.018 + 0.016 * env)
        for side in (-1.0, 1.0):
            ang = -math.pi * 0.5 + side * (1.28 - 0.48 * t)
            _stamp_leaf(
                rgb, a, h, ao, sss, sm,
                fx + side * size * 0.003, y_pos, pin_len, pin_w, ang,
                shape="lance",
                base_col=(0.09, 0.23, 0.09), tip_col=(0.18, 0.36, 0.13), vein_col=(0.25, 0.42, 0.16),
                serrate=0.14, seed=500 + i * 2 + (0 if side < 0 else 1), z_order=(i % 2) * 0.2,
            )

    _save_trio("TropicalPalm", rgb, a, h, ao, sss, sm, normal_strength=4.5)


def main():
    print("[DEC-WORLD-20 P1-5] Baking 2K botanical foliage atlases...", flush=True)
    bake_tropical_leaf_atlas(2048)
    bake_tropical_shrub_atlas(2048)
    bake_tropical_vine_atlas(2048)
    bake_tropical_moss_atlas(1024)
    bake_tropical_palm_fern_atlas(2048)
    print("[DEC-WORLD-20 P1-5] Foliage atlas bake complete.", flush=True)


if __name__ == "__main__":
    main()
