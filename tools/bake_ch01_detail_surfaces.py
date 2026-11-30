"""Bake the original An Sinh cement-tile pair for the Chapter 1 ground floor.

The 1.60 m repeat contains eight 20 cm tiles. The pressed pigment is part of
the albedo only. Mortar joints, chipped corners and mineral grit provide relief.
Run from the repo with `python tools/bake_ch01_detail_surfaces.py` after staging
the existing CC0 PaintedPlaster017 scans used by bake_surfaces.py.
"""

import numpy as np

from bake_surfaces import SIZE, ao_from_height, center, fbm, luma, map_set, normal_from_height, rng, save, source


def bake_floor() -> None:
    tile_count = 8
    resolution = SIZE // tile_count
    row, column = np.indices((SIZE, SIZE), dtype=np.int32)
    u = ((column % resolution).astype(np.float32) + 0.5) / resolution
    v = ((row % resolution).astype(np.float32) + 0.5) / resolution
    tile_row, tile_column = row // resolution, column // resolution
    distribution = rng(1705)

    def per_tile(low: float, high: float):
        return distribution.uniform(low, high, (tile_count, tile_count)).astype(np.float32)[tile_row, tile_column]

    tone = per_tile(-0.036, 0.036)
    polish = per_tile(-0.085, 0.073)
    pressure = per_tile(0.72, 1.15)
    tilt = (u - 0.5) * per_tile(-0.027, 0.027) + (v - 0.5) * per_tile(-0.023, 0.023)

    scan_height = center(luma(source("PaintedPlaster017", "Displacement")))
    scan_roughness = center(luma(source("PaintedPlaster017", "Roughness")))
    mortar_noise = center(fbm(SIZE, [29, 58, 116, 232], seed=208))
    abrasion = fbm(SIZE, [7, 14, 28, 56], seed=226)
    grain = center(fbm(SIZE, [96, 192, 384], seed=203))

    edge = np.minimum.reduce([u, v, 1 - u, 1 - v])
    edge += mortar_noise * 0.010
    grout = np.clip(1 - edge / 0.0085, 0, 1)
    bevel = np.clip(1 - edge / 0.020, 0, 1)
    chips = np.clip((abrasion + mortar_noise * 0.30 - 0.63) * 6.5, 0, 1) * bevel

    # A hand-pressed octagonal border and four corner accents. There is no
    # normal or roughness discontinuity at the coloured cement inlay.
    du, dv = np.abs(u - 0.5), np.abs(v - 0.5)
    octagon = np.maximum(np.maximum(du, dv), (du + dv) * 0.69)
    border = np.clip(1 - np.abs(octagon - 0.354) / 0.014, 0, 1)
    corners = np.clip(1 - ((0.5 - du) ** 2 + (0.5 - dv) ** 2) / 0.016, 0, 1)
    inlay = np.clip((border * 0.83 + corners * 0.58) * pressure, 0, 1)

    for suffix, base, pigment, mortar, age, smoothness in (
        ("B", (0.58, 0.58, 0.52), (0.43, 0.49, 0.42), (0.38, 0.39, 0.35), 0.20, 0.39),
        ("R", (0.49, 0.50, 0.46), (0.34, 0.39, 0.35), (0.28, 0.29, 0.26), 1.00, 0.29),
    ):
        paste = tone + scan_height * 0.056 + grain * 0.042
        wear = np.clip((abrasion - 0.31) * 1.8, 0, 1) * age
        colour = np.array(base, dtype=np.float32) + paste[..., None]
        print_amount = inlay * (0.73 - wear * 0.41)
        colour += (np.array(pigment, dtype=np.float32) - colour) * print_amount[..., None]
        joint = np.maximum(grout * 0.93, chips * age * 0.57)
        colour += (np.array(mortar, dtype=np.float32) - colour) * joint[..., None]
        colour -= (wear * 0.047)[..., None]

        height = 0.76 + tilt + scan_height * 0.058 + grain * 0.035 - bevel * 0.12 - grout * 0.28 - chips * age * 0.19
        normal = normal_from_height(height, 3.4)
        matte = smoothness + polish - scan_roughness * 0.15 - wear * 0.095
        matte = np.clip(matte * (1 - joint) + joint * 0.09, 0.05, 0.64)
        occlusion = ao_from_height(height, radius=5, strength=0.48)
        map_set("CH01_CementTile" + suffix, colour, normal, matte, occlusion)


def bake_repair_decals() -> None:
    size = 512
    axis = np.linspace(-1, 1, size, dtype=np.float32)
    x, y = np.meshgrid(axis, axis)
    grains = center(fbm(size, [42, 84, 168, 256], seed=62))
    rough_edge = center(fbm(size, [7, 15, 30, 60], seed=2604))

    # Two pours show the rough hand-cut edge and the repair compound inside
    # it. Soft outer coverage retains the authored road normal beneath it.
    reach = np.maximum(np.abs((x + 0.17 * y) / 0.83) ** 3, np.abs(y / 0.48) ** 2)
    reach += rough_edge * 0.56
    patch_alpha = np.clip((1.02 - reach) * 8.0, 0, 1)
    seam = np.clip(1 - np.abs(reach - 0.85) / 0.10, 0, 1) * patch_alpha
    surface = 0.21 + grains * 0.13 - seam * 0.049
    save("CH01_PavementRepair", np.stack((surface, surface * 0.96, surface * 0.91, patch_alpha * 0.72), axis=-1))
    save("CH01_PavementRepair_Normal", normal_from_height(grains * 0.16 - seam * 0.14, 1.65))

    # Mineral build-up starts below the waste arm, fans out, and diminishes
    # before the floor. It is local to the plumbing leak in Reality R.
    down = (y + 1) * 0.5
    vein = np.abs(x - 0.15 * np.sin(7 * down) - rough_edge * 0.35)
    spread = 0.055 + down * 0.39
    wet = np.clip(1 - vein / spread, 0, 1)
    fade = np.clip((down - 0.05) * 9, 0, 1) * np.clip((0.94 - down) * 3, 0, 1)
    deposit = np.clip((rough_edge + grains * 0.52 + 0.20) * 2.8, 0, 1) * wet * fade
    value = 0.24 + deposit * 0.14 + grains * 0.06
    save("CH01_BasinRunoff", np.stack((value * 1.07, value * 1.05, value * 0.80,
                                       wet * fade * (0.34 + deposit * 0.53)), axis=-1))
    save("CH01_BasinRunoff_Normal", normal_from_height(deposit * 0.23, 1.4))


if __name__ == "__main__":
    bake_floor()
    bake_repair_decals()
