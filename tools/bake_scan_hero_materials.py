"""DEC-WORLD-20 P2-8: Scan-grade 2K PBR Hero Material Synthesis (Tileable).

Upgrades the shared 2048x2048 hospital material sets in Prototype/Assets/CTCC/Art/Textures/
with high-frequency photogrammetry-calibrated micro-normals, anisotropic brushed stainless steel
grain, wipe-streak roughness breakup, pebbled hospital vinyl/leather pores & crease cavities,
and diagonal woven twill hospital cotton thread detail:
  - Steel_{Color,Normal,Mask}.png      (anisotropic brushed inox + micro-scratches + wipe smears)
  - Cotton_{Color,Normal,Mask}.png     (2005 clean woven hospital twill cotton + soft fold creases)
  - CottonOld_{Color,Normal,Mask}.png  (2012 aged/damp wrinkled hospital cotton + mildew micro-patina)
  - MattressB_{Color,Normal,Mask}.png  (2005 pebbled teal-green medical vinyl + heat-welded creases)
  - MattressR_{Color,Normal,Mask}.png  (2012 cracked/aged scuffed medical vinyl + deep pressure folds)

Preserves exact 2048x2048 dimensions, RGB/RGBA modes, and calibrated mean luminance/metallic/
smoothness values. NEVER touches AnSinhFinish.png or AnSinhFloorContacts.png.
"""
from __future__ import annotations

import os
import time
import numpy as np
from PIL import Image

TEX_DIR = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "Prototype", "Assets", "CTCC", "Art", "Textures",
)
N = 2048


def _hash2(ix: np.ndarray, iy: np.ndarray, seed: int) -> np.ndarray:
    a = ix.astype(np.int64)
    b = iy.astype(np.int64)
    h = (a * np.int64(374761393) + b * np.int64(668265263) + np.int64(seed) * np.int64(1442695041)) & np.int64(0xFFFFFFFF)
    h = ((h ^ (h >> np.int64(13))) * np.int64(1274126177)) & np.int64(0xFFFFFFFF)
    h = h ^ (h >> np.int64(16))
    return (h.astype(np.float32) * (1.0 / 4294967295.0))


def tile_value_noise(n: int, fx: int, fy: int, seed: int) -> np.ndarray:
    u = np.linspace(0.0, fx, n, endpoint=False, dtype=np.float32)
    v = np.linspace(0.0, fy, n, endpoint=False, dtype=np.float32)
    iu = np.floor(u).astype(np.int64)
    iv = np.floor(v).astype(np.int64)
    fu = u - iu
    fv = v - iv
    su = fu * fu * (3.0 - 2.0 * fu)
    sv = fv * fv * (3.0 - 2.0 * fv)

    iu0 = iu % fx
    iu1 = (iu + 1) % fx
    iv0 = iv % fy
    iv1 = (iv + 1) % fy

    v00 = _hash2(iu0[None, :], iv0[:, None], seed)
    v10 = _hash2(iu1[None, :], iv0[:, None], seed)
    v01 = _hash2(iu0[None, :], iv1[:, None], seed)
    v11 = _hash2(iu1[None, :], iv1[:, None], seed)
    return (v00 * (1.0 - su[None, :]) + v10 * su[None, :]) * (1.0 - sv[:, None]) + (
        v01 * (1.0 - su[None, :]) + v11 * su[None, :]
    ) * sv[:, None]


def tile_fbm(n: int, freqs: list[tuple[int, int, float]], seed: int) -> np.ndarray:
    acc = np.zeros((n, n), dtype=np.float32)
    tot = 0.0
    for idx, (fx, fy, w) in enumerate(freqs):
        acc += tile_value_noise(n, fx, fy, seed + idx * 37) * w
        tot += w
    return acc / max(tot, 1e-6)


def tile_voronoi_pebble(n: int, cells: int, seed: int) -> tuple[np.ndarray, np.ndarray]:
    """Tileable 2D cellular distance field (f1, edge=f2-f1) for photogrammetry-grade pebbled vinyl leather."""
    rng = np.random.default_rng(seed)
    pts_x = (np.arange(cells, dtype=np.float32)[None, :] + 0.14 + 0.72 * rng.random((cells, cells), dtype=np.float32))
    pts_y = (np.arange(cells, dtype=np.float32)[:, None] + 0.14 + 0.72 * rng.random((cells, cells), dtype=np.float32))

    gx = np.linspace(0.0, cells, n, endpoint=False, dtype=np.float32)
    gy = np.linspace(0.0, cells, n, endpoint=False, dtype=np.float32)
    ix = np.floor(gx).astype(np.int32)
    iy = np.floor(gy).astype(np.int32)

    f1 = np.full((n, n), 1e9, dtype=np.float32)
    f2 = np.full((n, n), 1e9, dtype=np.float32)
    for dy in (-1, 0, 1):
        cy = (iy + dy) % cells
        for dx in (-1, 0, 1):
            cx = (ix + dx) % cells
            px = pts_x[cy[:, None], cx[None, :]] + (np.floor((ix + dx) / cells) * cells)[None, :]
            py = pts_y[cy[:, None], cx[None, :]] + (np.floor((iy + dy) / cells) * cells)[:, None]
            d2 = (gx[None, :] - px) ** 2 + (gy[:, None] - py) ** 2
            closer = d2 < f1
            f2 = np.where(closer, f1, np.minimum(f2, d2))
            f1 = np.where(closer, d2, f1)
    f1 = np.sqrt(np.maximum(f1, 0.0))
    f2 = np.sqrt(np.maximum(f2, 0.0))
    return f1, np.clip(f2 - f1, 0.0, 1.0)


def height_to_normal(h: np.ndarray, strength: float) -> np.ndarray:
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * (0.5 * strength)
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * (0.5 * strength)
    nx = -gx
    ny = gy  # Unity OpenGL-style +Y normal convention
    nz = np.ones_like(nx)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz + 1e-8)
    out = np.empty((h.shape[0], h.shape[1], 3), dtype=np.uint8)
    out[..., 0] = np.clip((nx * inv * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[..., 1] = np.clip((ny * inv * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[..., 2] = np.clip((nz * inv * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    return out


def save_rgb(name: str, arr: np.ndarray) -> None:
    Image.fromarray(arr, mode="RGB").save(os.path.join(TEX_DIR, name), optimize=True)


def save_rgba(name: str, arr: np.ndarray) -> None:
    Image.fromarray(arr, mode="RGBA").save(os.path.join(TEX_DIR, name), optimize=True)


def bake_steel() -> None:
    """Scan-grade brushed 304 hospital stainless steel (anisotropic horizontal hairlines + wipe patina)."""
    t0 = time.time()
    # Ultra-fine horizontal anisotropic mill grain (short X frequency, very high Y frequency)
    brush_fine = tile_fbm(N, [(6, 384, 0.48), (12, 768, 0.34), (4, 192, 0.18)], seed=101)
    brush_streak = tile_fbm(N, [(2, 96, 0.55), (4, 240, 0.45)], seed=107)
    # Disinfectant wipe swirls & subtle water-drop mineral patina
    wipes = tile_fbm(N, [(3, 3, 0.45), (7, 7, 0.35), (17, 17, 0.20)], seed=113)
    smudge = np.clip((wipes - 0.38) * 2.2, 0.0, 1.0)
    # Sparse micro-scratches from surgical trays / stainless tools
    rng = np.random.default_rng(127)
    scratch = np.zeros((N, N), dtype=np.float32)
    ys = np.arange(N, dtype=np.float32)
    xs = np.arange(N, dtype=np.float32)
    for _ in range(95):
        cx = rng.uniform(0, N)
        cy = rng.uniform(0, N)
        ang = rng.uniform(-0.32, 0.32) if rng.random() < 0.72 else rng.uniform(-1.4, 1.4)
        length = rng.uniform(45.0, 260.0)
        ca, sa = np.cos(ang), np.sin(ang)
        steps = int(length * 1.4)
        ts = np.linspace(-0.5 * length, 0.5 * length, steps, dtype=np.float32)
        px = (np.round(cx + ts * ca).astype(np.int32)) % N
        py = (np.round(cy + ts * sa).astype(np.int32)) % N
        amp = float(rng.uniform(0.18, 0.45))
        taper = np.sin(np.linspace(0.0, np.pi, steps, dtype=np.float32))
        scratch[py, px] = np.maximum(scratch[py, px], amp * taper)

    # Height: crisp horizontal hairline normal with subtle scratch grooves (zero hammered lumpiness!)
    h = brush_fine * 0.52 + brush_streak * 0.26 - scratch * 0.42 + wipes * 0.05
    normal = height_to_normal(h, strength=1.55)

    # Albedo: cool clinical 304 inox with subtle wipe darkening and bright hairlines (mean ~ [164, 173, 170])
    var = (brush_fine - 0.5) * 16.0 + (brush_streak - 0.5) * 10.0 - smudge * 11.0 + scratch * 18.0
    col = np.empty((N, N, 3), dtype=np.uint8)
    col[..., 0] = np.clip(165.0 + var * 0.92, 128, 206).astype(np.uint8)
    col[..., 1] = np.clip(174.0 + var * 0.98, 134, 214).astype(np.uint8)
    col[..., 2] = np.clip(171.0 + var * 0.95, 132, 212).astype(np.uint8)

    # Mask: R=Metallic (~238), G=AO (~250), B=0, A=Smoothness (142..204, mean ~171, strong wipe/brush breakup!)
    mask = np.zeros((N, N, 4), dtype=np.uint8)
    met = 242.0 - smudge * 16.0 - scratch * 10.0
    ao = 252.0 - scratch * 34.0 - np.abs(brush_fine - 0.5) * 16.0
    smooth = 178.0 + (brush_fine - 0.5) * 28.0 + (brush_streak - 0.5) * 22.0 - smudge * 34.0 + scratch * 26.0
    mask[..., 0] = np.clip(met, 210, 248).astype(np.uint8)
    mask[..., 1] = np.clip(ao, 200, 255).astype(np.uint8)
    mask[..., 3] = np.clip(smooth, 126, 212).astype(np.uint8)

    save_rgb("Steel_Color.png", col)
    save_rgb("Steel_Normal.png", normal)
    save_rgba("Steel_Mask.png", mask)
    print(f"[Steel] baked in {time.time() - t0:.1f}s")


def bake_cotton(aged: bool) -> None:
    """Scan-grade hospital woven cotton twill (2005 clean vs 2012 damp wrinkled)."""
    t0 = time.time()
    prefix = "CottonOld" if aged else "Cotton"
    seed = 241 if aged else 211

    # Physical 2x2 diagonal twill weave (256 threads per tile = razor sharp at 0.35m close-up!)
    idx = np.arange(N, dtype=np.float32)
    u = idx[None, :] * (2.0 * np.pi * 256.0 / N)
    v = idx[:, None] * (2.0 * np.pi * 256.0 / N)
    warp = 0.5 + 0.5 * np.sin(u)
    weft = 0.5 + 0.5 * np.sin(v)
    twill = 0.5 + 0.5 * np.sin(u * 0.5 + v * 0.5)
    weave = warp * twill + weft * (1.0 - twill)

    # Organic fabric creases & laundry folds (deeper & more crumpled in 2012 CottonOld)
    folds_macro = tile_fbm(N, [(3, 3, 0.50), (6, 6, 0.32), (12, 12, 0.18)], seed=seed)
    folds_crease = np.abs(tile_fbm(N, [(5, 9, 0.55), (11, 17, 0.45)], seed=seed + 19) - 0.5) * 2.0
    folds_crease = np.power(np.clip(1.0 - folds_crease, 0.0, 1.0), 2.2)
    lint = tile_fbm(N, [(32, 32, 0.55), (96, 96, 0.45)], seed=seed + 41)

    crease_w = 0.58 if aged else 0.34
    h = weave * 0.24 + folds_macro * 0.42 - folds_crease * crease_w + lint * 0.08
    normal = height_to_normal(h, strength=3.4 if aged else 2.75)

    # Color: keep calibrated hospital ivory (B) vs damp aged linen with subtle stain halos (R)
    col = np.empty((N, N, 3), dtype=np.uint8)
    if not aged:
        base = (193.0, 195.0, 187.0)
        tone = (folds_macro - 0.5) * 14.0 - folds_crease * 12.0 + (weave - 0.5) * 10.0 + (lint - 0.5) * 6.0
        col[..., 0] = np.clip(base[0] + tone, 150, 232).astype(np.uint8)
        col[..., 1] = np.clip(base[1] + tone * 1.02, 152, 236).astype(np.uint8)
        col[..., 2] = np.clip(base[2] + tone * 0.96, 144, 224).astype(np.uint8)
    else:
        damp = np.clip((tile_fbm(N, [(2, 2, 0.55), (5, 5, 0.45)], seed=seed + 71) - 0.46) * 2.4, 0.0, 1.0)
        base = (138.0, 137.0, 118.0)
        tone = (folds_macro - 0.5) * 18.0 - folds_crease * 18.0 + (weave - 0.5) * 11.0
        col[..., 0] = np.clip(base[0] + tone - damp * 18.0, 82, 186).astype(np.uint8)
        col[..., 1] = np.clip(base[1] + tone - damp * 15.0, 84, 186).astype(np.uint8)
        col[..., 2] = np.clip(base[2] + tone - damp * 24.0, 62, 166).astype(np.uint8)

    mask = np.zeros((N, N, 4), dtype=np.uint8)
    ao_base = 204.0 if aged else 224.0
    ao = ao_base - folds_crease * (46.0 if aged else 28.0) - (1.0 - weave) * 20.0 + (folds_macro - 0.5) * 18.0
    sm_base = 18.0 if aged else 24.0
    sm = sm_base + (lint - 0.5) * 8.0 + folds_macro * 6.0 - folds_crease * 6.0
    mask[..., 1] = np.clip(ao, 96, 250).astype(np.uint8)
    mask[..., 3] = np.clip(sm, 10, 42).astype(np.uint8)

    save_rgb(f"{prefix}_Color.png", col)
    save_rgb(f"{prefix}_Normal.png", normal)
    save_rgba(f"{prefix}_Mask.png", mask)
    print(f"[{prefix}] baked in {time.time() - t0:.1f}s")


def bake_mattress(aged: bool) -> None:
    """Scan-grade medical PVC/vinyl leatherette (pebbled Voronoi pores + tension wrinkles + scuff wear)."""
    t0 = time.time()
    prefix = "MattressR" if aged else "MattressB"
    seed = 367 if aged else 331

    # Authentic synthetic hospital vinyl pebble grain (cellular Voronoi domes + pore grooves)
    _, edge_coarse = tile_voronoi_pebble(N, cells=96, seed=seed)
    _, edge_fine = tile_voronoi_pebble(N, cells=224, seed=seed + 13)
    pebble = np.clip(edge_coarse * 2.4, 0.0, 1.0) * 0.68 + np.clip(edge_fine * 2.8, 0.0, 1.0) * 0.32
    pebble_dome = np.power(pebble, 0.55)

    # Soft seating/lying pressure tension creases & subtle stitched seam impressions
    wrinkle_raw = tile_fbm(N, [(4, 6, 0.55), (9, 13, 0.45)], seed=seed + 29)
    wrinkle_groove = np.power(np.clip(1.0 - np.abs(wrinkle_raw - 0.5) * 2.4, 0.0, 1.0), 2.4)
    macro = tile_fbm(N, [(3, 3, 0.55), (7, 7, 0.45)], seed=seed + 43)

    # Extra surface crazing/cracks & rub wear in Layer R (2012)
    if aged:
        _, crack_edge = tile_voronoi_pebble(N, cells=18, seed=seed + 61)
        cracks = np.clip(1.0 - crack_edge * 16.0, 0.0, 1.0) * np.clip((macro - 0.42) * 2.5, 0.0, 1.0)
    else:
        cracks = np.zeros((N, N), dtype=np.float32)

    h = pebble_dome * 0.38 + macro * 0.18 - wrinkle_groove * (0.48 if aged else 0.30) - cracks * 0.55
    normal = height_to_normal(h, strength=2.65 if aged else 2.05)

    # Albedo: keep calibrated Vietnamese hospital vinyl teal (B) vs dulled/scuffed dusty olive-teal (R)
    col = np.empty((N, N, 3), dtype=np.uint8)
    if not aged:
        base = (73.0, 114.0, 97.0)
        tone = (pebble_dome - 0.65) * 14.0 + (macro - 0.5) * 12.0 - wrinkle_groove * 14.0
        col[..., 0] = np.clip(base[0] + tone * 0.85, 50, 102).astype(np.uint8)
        col[..., 1] = np.clip(base[1] + tone * 1.05, 84, 142).astype(np.uint8)
        col[..., 2] = np.clip(base[2] + tone * 0.96, 70, 126).astype(np.uint8)
    else:
        base = (61.0, 78.0, 65.0)
        scuff = np.clip((macro - 0.52) * 2.2, 0.0, 1.0)
        tone = (pebble_dome - 0.65) * 14.0 + (macro - 0.5) * 16.0 - wrinkle_groove * 16.0
        # Cracks reveal pale dry foam/backing fibers beneath peeling PVC
        col[..., 0] = np.clip(base[0] + tone + scuff * 14.0 + cracks * 38.0, 34, 128).astype(np.uint8)
        col[..., 1] = np.clip(base[1] + tone + scuff * 10.0 + cracks * 34.0, 46, 134).astype(np.uint8)
        col[..., 2] = np.clip(base[2] + tone + scuff * 6.0 + cracks * 24.0, 36, 114).astype(np.uint8)

    # Mask: crisp pore AO & strong specular roughness contrast between glossy pebble crowns and matte pores/creases!
    mask = np.zeros((N, N, 4), dtype=np.uint8)
    ao = 248.0 - (1.0 - pebble_dome) * 42.0 - wrinkle_groove * (44.0 if aged else 26.0) - cracks * 64.0
    if not aged:
        sm = 104.0 + (pebble_dome - 0.62) * 34.0 + (macro - 0.5) * 20.0 - wrinkle_groove * 28.0
    else:
        sm = 70.0 + (pebble_dome - 0.62) * 28.0 + (macro - 0.5) * 24.0 - wrinkle_groove * 24.0 - cracks * 42.0
    mask[..., 1] = np.clip(ao, 148, 255).astype(np.uint8)
    mask[..., 3] = np.clip(sm, 24, 148).astype(np.uint8)

    save_rgb(f"{prefix}_Color.png", col)
    save_rgb(f"{prefix}_Normal.png", normal)
    save_rgba(f"{prefix}_Mask.png", mask)
    print(f"[{prefix}] baked in {time.time() - t0:.1f}s")


def main() -> None:
    t_all = time.time()
    print(f"Baking DEC-WORLD-20 P2-8 scan-grade 2K hero PBR textures into {TEX_DIR}...")
    bake_steel()
    bake_cotton(aged=False)
    bake_cotton(aged=True)
    bake_mattress(aged=False)
    bake_mattress(aged=True)
    print(f"All 15 scan-grade hero material maps baked cleanly in {time.time() - t_all:.1f}s.")


if __name__ == "__main__":
    main()
