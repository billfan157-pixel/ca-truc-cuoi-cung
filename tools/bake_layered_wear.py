"""Final An Sinh pass after the legacy surface generators. No external imagery.
Produces AAA 2048x2048 layered URP projector sets (5-layer fractured paint/plaster/brick spall,
directional gravity water/rust runoff with mineral salt bloom, mold/damp & rubber drag tracks)
and seamless, linear UV detail textures.
"""
from pathlib import Path
import argparse
from zlib import crc32

import numpy as np

from bake_material_relief import TEX, field, low, normal_rgb, resize, sat, save_png, smooth

DECALS = ("WaterRun", "RustRun", "MossDamp", "WallBaseGrime", "PaintLoss", "PlasterPeel",
          "DrainStain", "DampFloor", "StretcherDragTrack", "Interior_HandPolish",
          "CH01_CeilingLeakStain",
          "PuddleMirror", "PovidineSpill", "PlasterCrumbScatter", "CornerWindDrift",
          "StretcherWallGouge", "BedDragScuff", "DoorKickGrime", "MattressTideStain")


def pack(*channels):
    return np.rint(255 * sat(np.stack(np.broadcast_arrays(*channels), axis=-1))).astype(np.uint8)


def tile(name, out):
    # A 2-knot apron allows bicubic interpolation through the repeat boundary.
    n = 512
    rng = np.random.default_rng(crc32(name.encode()))

    def band(x, y=None):
        y = y or x
        a = rng.standard_normal((n // y, n // x), dtype=np.float32)
        extended = resize(np.pad(a, 2, mode="wrap"), n + 4 * x, n + 4 * y)
        return extended[2 * y:-2 * y, 2 * x:-2 * x]

    a, b, c = band(4), band(16), band(64)
    u = np.arange(n, dtype=np.float32)[None, :] * (2 * np.pi / n)
    if name == "Mineral":
        h = .26 * a + .47 * b + .12 * band(2) - .76 * smooth(.67, 1.52, a + .36 * b + .29 * c)
    elif name == "Fibre":
        h = .18 * np.sin(u * 96 + .45 * b) * np.sin(u.T * 110 + .3 * c) + .15 * band(2, 16) + .32 * b
    elif name == "Timber":
        h = .20 * band(4, 64) + .28 * np.sin(u * 33 + 1.52 * c + .24 * b) - .28 * smooth(.93, 1.81, band(2, 32))
    else:
        h = .14 * a + .12 * band(2) + .43 * b - .40 * smooth(.87, 1.69, band(32, 2) + .35 * c)
    dx = .5 * (np.roll(h, 1, axis=1) - np.roll(h, -1, axis=1))
    dy = .5 * (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0))
    # RG slopes (0.5 ± 0.5), B height and A signed curvature.
    lap = sum(np.roll(h, step, axis=axis) for step in (-2, 2) for axis in (0, 1)) * .25 - h
    save_png(out / ("Relief" + name + "_Mask.png"), pack(.5 + dx, .5 + dy, .5 + .24 * h, .5 - lap))


def _brick_masonry_pattern(x, y, fbm, d, f, rng):
    """Vietnamese hand-laid red clay brick masonry & rough lime-mortar courses exposed inside deep spalls."""
    # Brick pitch in decal UV space (~6 courses vertically, ~3.5 stretchers horizontally)
    rows = 11.0
    cols = 4.6
    # Subtle irregular masonry wobble
    uy = y * rows + 0.06 * fbm
    row_i = np.floor(uy)
    fy = uy - row_i
    ux = x * cols + (row_i % 2.0) * 0.5 + 0.05 * fbm
    col_i = np.floor(ux)
    fx = ux - col_i

    # Mortar beds (recessed joints between bricks)
    mh = smooth(0.11, 0.045, np.minimum(fy, 1.0 - fy))
    mv = smooth(0.065, 0.025, np.minimum(fx, 1.0 - fx))
    mortar = np.maximum(mh, mv)

    # Per-brick terracotta kiln shade variation
    bhash = np.sin(row_i * 41.7 + col_i * 113.1) * 43758.5453
    bvar = (bhash - np.floor(bhash)) - 0.5

    brick_r = sat(0.39 + 0.06 * bvar + 0.045 * d + 0.025 * f)
    brick_g = sat(0.22 + 0.038 * bvar + 0.030 * d)
    brick_b = sat(0.165 + 0.028 * bvar + 0.020 * f)

    mort_r = sat(0.37 + 0.06 * d + 0.04 * f)
    mort_g = sat(0.36 + 0.06 * d + 0.04 * f)
    mort_b = sat(0.32 + 0.05 * d + 0.03 * f)

    r_ch = brick_r * (1.0 - mortar) + mort_r * mortar
    g_ch = brick_g * (1.0 - mortar) + mort_g * mortar
    b_ch = brick_b * (1.0 - mortar) + mort_b * mortar
    # Brick faces stand proud of recessed mortar beds + pitted clay surface
    brick_h = (1.0 - mortar) * (0.28 + 0.14 * d + 0.08 * f) - mortar * 0.42
    return r_ch, g_ch, b_ch, brick_h, mortar


def generate(name, out):
    n = 2048
    rng = np.random.default_rng(crc32(name.encode()))
    x = (np.arange(n, dtype=np.float32)[None, :] + .5) / n
    y = x.T
    a, b, c, d, f = (field(rng, n, s) for s in (240, 84, 28, 10, 3.2))
    fbm = .48 * a + .26 * b + .15 * c + .075 * d + .035 * f
    rim = smooth(.008, .072, np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)))
    speck = smooth(.54, 1.38, .54 * c + .36 * d + .56 * f)
    radius = np.hypot((x - .48) * 2.35, (y - .51) * 2.45)

    # Full RGB channels allow multi-material decals (e.g. paint -> primer -> grey mortar -> red brick!)
    col_r = np.zeros_like(f)
    col_g = np.zeros_like(f)
    col_b = np.zeros_like(f)
    use_rgb = False

    body = np.zeros_like(f)
    tone = .055 * f + .055 * d + .065 * c

    if name in ("WaterRun", "RustRun"):
        rust = name == "RustRun"
        # Sharp directional gravity seepage plumes, branching fine rivulets & chalky mineral salt crusts.
        stain = np.zeros_like(f)
        streak = np.zeros_like(f)
        rivulet = np.zeros_like(f)
        count = 15 if rust else 26
        for i in range(count):
            u = rng.uniform(.26, .74) if rust else rng.uniform(.10, .90)
            w = rng.uniform(.0018, .013)
            bend = rng.uniform(-.038, .038)
            start = rng.uniform(.015, .14)
            end = rng.uniform(.30, .96)
            wobble = .011 * np.sin(y * rng.uniform(5.5, 11.5) + u * 42.0) + .008 * fbm + .003 * c
            dist = np.abs(x - u - bend * y - wobble)
            gravity = smooth(end + .018, end - .090, y + .022 * c) * smooth(start, start + rng.uniform(.03, .14), y)
            # Teardrop pooling bead at the bottom tip of each drip
            tip_bead = np.exp(-((y - (end - 0.04)) / 0.045) ** 2) * smooth(w * 2.2, w * 0.25, dist)
            gravity *= sat(.88 + .18 * b + .10 * c - .26 * y)
            stain = np.maximum(stain, gravity * sat(1 - dist / (w * 3.8 + .016)) ** 2)
            streak = np.maximum(streak, gravity * smooth(w, w * .18, dist) * (.76 + .24 * c))
            rivulet = np.maximum(rivulet, tip_bead * 0.65)
        residue = smooth(.08, .66, field(rng, n, 14, 240) + .42 * b + .24 * a) * smooth(.88, .18, y)
        stain += residue * .22 * smooth(.50, .20, np.abs(x - .50) + .10 * fbm)
        film = sat(.52 * stain + .58 * streak + .25 * rivulet + .10 * fbm)
        # Chalky white-ochre efflorescence crust framing outer edge of damp runs
        salt = smooth(.24, .58, stain + .16 * d + .14 * f) * (1.0 - sat(streak * 1.15)) * smooth(.10, .42, y)
        body = sat(stain * .54 + streak * .58 + rivulet * .35 + salt * .26) * smooth(.035, .14, y + .04 * b)
        use_rgb = True
        if rust:
            core_rgb = (0.31, 0.14, 0.065)
            halo_rgb = (0.44, 0.24, 0.115)
            salt_rgb = (0.58, 0.45, 0.30)
        else:
            core_rgb = (0.17, 0.20, 0.15)
            halo_rgb = (0.29, 0.31, 0.23)
            salt_rgb = (0.58, 0.56, 0.46)
        dark_w = sat(streak * 0.85 + rivulet * 0.65)
        salt_w = sat(salt * 0.72)
        col_r = halo_rgb[0] * (1 - dark_w) + core_rgb[0] * dark_w
        col_g = halo_rgb[1] * (1 - dark_w) + core_rgb[1] * dark_w
        col_b = halo_rgb[2] * (1 - dark_w) + core_rgb[2] * dark_w
        col_r = col_r * (1 - salt_w) + salt_rgb[0] * salt_w + tone * 0.16
        col_g = col_g * (1 - salt_w) + salt_rgb[1] * salt_w + tone * 0.15
        col_b = col_b * (1 - salt_w) + salt_rgb[2] * salt_w + tone * 0.13
        h = .82 * salt + (streak * .42 + speck * .46 if rust else -.58 * streak) + .22 * rivulet + d * .10 + f * .05
        gloss = sat(.20 + .54 * film - .28 * salt)

    elif name in ("WallBaseGrime", "MossDamp"):
        moss = name == "MossDamp"
        tide = y - .46 - .22 * fbm - .085 * field(rng, n, 44, 240)
        damp = smooth(-.18, .30, tide)
        # Rising capillary tide mark + efflorescence salt line
        bloom = smooth(-.070, .018, tide) * (1 - smooth(.020, .095, tide))
        clumps = smooth(.04, .56, fbm * .38 + .25 * c + .20 * d + .17 * f + tide * .92) * damp
        spores = smooth(.42, .82, .45 * c + .35 * d + .35 * f) * damp
        body = sat(.30 * damp + .52 * clumps + .44 * bloom + .18 * spores)
        body *= smooth(.49, .22, np.abs(x - .50) + fbm * .095)
        use_rgb = True
        if moss:
            base_c = (0.20, 0.25, 0.12)
            dark_c = (0.11, 0.15, 0.08)
            salt_c = (0.50, 0.51, 0.42)
        else:
            base_c = (0.27, 0.28, 0.22)
            dark_c = (0.14, 0.16, 0.13)
            salt_c = (0.56, 0.54, 0.46)
        w_dark = sat(clumps * 0.72 + spores * 0.35)
        w_salt = sat(bloom * 0.78)
        col_r = (base_c[0] * (1 - w_dark) + dark_c[0] * w_dark) * (1 - w_salt) + salt_c[0] * w_salt + tone * 0.14
        col_g = (base_c[1] * (1 - w_dark) + dark_c[1] * w_dark) * (1 - w_salt) + salt_c[1] * w_salt + tone * 0.14
        col_b = (base_c[2] * (1 - w_dark) + dark_c[2] * w_dark) * (1 - w_salt) + salt_c[2] * w_salt + tone * 0.12
        h = (1.45 if moss else .88) * clumps + .48 * bloom + .36 * spores + .18 * c + .08 * f
        gloss = sat(.16 + .44 * damp - .38 * clumps - .15 * bloom)

    elif name in ("PaintLoss", "PlasterPeel"):
        # AAA 5-layer fractured delamination (replaces flat radial oval!):
        # Multi-lobe jagged peel cluster -> curled paint lip -> 1987 ochre primer ->
        # sandy grey mortar bed -> exposed Vietnamese red clay bricks in deepest spall core!
        is_plaster = name == "PlasterPeel"
        # Domain-warped jagged multi-island signed distance field (asymmetric & natural!)
        wx = x + 0.062 * a + 0.032 * b + 0.014 * c
        wy = y + 0.070 * field(rng, n, 220) + 0.036 * field(rng, n, 76) + 0.014 * d

        lobes = [
            (0.46, 0.48, 0.17, 0.22),
            (0.58, 0.42, 0.14, 0.16),
            (0.40, 0.60, 0.13, 0.15),
            (0.60, 0.57, 0.12, 0.17),
            (0.51, 0.34, 0.10, 0.13),
            (0.36, 0.45, 0.08, 0.10),
        ]
        field_val = np.full_like(f, -2.0)
        for cx, cy, rx, ry in lobes:
            dist_lobe = np.hypot((wx - cx) / rx, (wy - cy) / ry)
            field_val = np.maximum(field_val, 1.0 - dist_lobe)

        # Add fractured secondary flaking chips & jagged crack edge detail
        jagged = 0.32 * b + 0.22 * c + 0.14 * d + 0.06 * f
        delta = field_val + jagged - 0.12

        # Sharp fracture crack lines radiating slightly beyond the peel edge
        crack_noise = np.abs(c * 0.65 + d * 0.35)
        hair_cracks = smooth(0.075, 0.012, crack_noise) * smooth(-0.34, 0.05, delta) * (1.0 - smooth(0.06, 0.18, delta))

        # 5 distinct physical delamination tiers:
        # 1) Blistered outer halo & lifted curled paint lip right around the torn edge
        blister = smooth(-0.24, -0.02, delta) * (1.0 - smooth(0.0, 0.06, delta))
        lip = smooth(-0.075, -0.012, delta) * (1.0 - smooth(-0.008, 0.048, delta))
        # 2) Exposed 1987 ochre primer coat (first peel tier)
        primer = smooth(-0.015, 0.032, delta)
        # 3) Recessed coarse grey cement mortar render (second tier)
        mortar_tier = smooth(0.18, 0.28, delta + 0.09 * c + 0.05 * d)
        # 4) Deepest core exposing Vietnamese red clay brick courses!
        brick_thresh = 0.36 if is_plaster else 0.56
        brick_tier = smooth(brick_thresh, brick_thresh + 0.12, delta + 0.09 * c + 0.05 * d)

        # Build authentic brick masonry inside deep core
        br_r, br_g, br_b, br_h, br_m = _brick_masonry_pattern(x, y, fbm, d, f, rng)

        # Colors per tier (calibrated for An Sinh 1987-2012 palette, never cartoonish ochre!)
        paint_edge = (0.64, 0.65, 0.58)
        primer_col = (0.56, 0.51, 0.39)
        mortar_col = (0.37, 0.38, 0.35)

        grit = 0.06 * d + 0.05 * f + 0.04 * c
        cr = paint_edge[0] * (1 - primer) + (primer_col[0] + grit) * primer
        cg = paint_edge[1] * (1 - primer) + (primer_col[1] + grit) * primer
        cb = paint_edge[2] * (1 - primer) + (primer_col[2] + grit * 0.85) * primer

        cr = cr * (1 - mortar_tier) + (mortar_col[0] + grit * 1.1) * mortar_tier
        cg = cg * (1 - mortar_tier) + (mortar_col[1] + grit * 1.1) * mortar_tier
        cb = cb * (1 - mortar_tier) + (mortar_col[2] + grit * 1.0) * mortar_tier

        cr = cr * (1 - brick_tier) + br_r * brick_tier
        cg = cg * (1 - brick_tier) + br_g * brick_tier
        cb = cb * (1 - brick_tier) + br_b * brick_tier

        # Crisp contact shadow tucked right inside the curled lip + dark hairline cracks
        inner_lip_ao = smooth(-0.01, 0.04, delta) * (1.0 - smooth(0.05, 0.14, delta)) * 0.24
        brick_edge_ao = mortar_tier * (1.0 - brick_tier) * smooth(brick_thresh - 0.07, brick_thresh + 0.02, delta + 0.10 * c) * 0.20
        shade = 1.0 - inner_lip_ao - brick_edge_ao - hair_cracks * 0.34 + lip * 0.08
        col_r = sat(cr * shade)
        col_g = sat(cg * shade)
        col_b = sat(cb * shade)
        use_rgb = True

        # Alpha stays razor-crisp on the fractured chips, zero soft oval fade!
        sat_flakes = smooth(0.58, 0.72, c * 0.55 + d * 0.45) * smooth(-0.32, -0.04, delta) * 0.65
        body = sat(primer * 0.96 + lip * 0.92 + blister * 0.34 + hair_cracks * 0.62 + sat_flakes)

        # True multi-tier sculpted height (curled paint lip proud, primer stepped down, mortar recessed, bricks deepest)
        h = (
            0.78 * lip
            + 0.22 * blister
            - 0.55 * primer
            - 0.62 * mortar_tier
            - 0.48 * brick_tier
            + br_h * brick_tier * 0.85
            - 0.42 * hair_cracks
            - 0.22 * speck * mortar_tier
            + 0.16 * d + 0.09 * f
        )
        # Rough dusty mortar & clay bricks stay strictly matte (0.06..0.15), curled paint retains slight satin edge
        gloss = sat(0.24 + 0.10 * lip - 0.11 * primer - 0.07 * mortar_tier - 0.04 * brick_tier)

    elif name in ("DampFloor", "DrainStain", "CH01_CeilingLeakStain"):
        floor = name == "DampFloor"
        ceiling = name == "CH01_CeilingLeakStain"
        r = radius + .22 * fbm + .035 * c
        if not floor and not ceiling:
            r = np.hypot((x - .44) * 2.36, (y - .45) * 2.96) + .13 * fbm + .022 * c
        tide = smooth(.85, .68, r)
        pool = smooth(.665, .615, r + .045 * b) if floor else smooth(.58, .36, r)
        ring = smooth(.89, .78, r) * (1 - smooth(.77, .82, r))
        deposit = smooth(.30, .82, .54 * c + .36 * d + .32 * f + .38 * b) * tide
        if not floor:
            ring += .56 * smooth(.058, .002, np.abs(r - .54))
            ring += .34 * smooth(.042, .002, np.abs(r - .38))
        body = sat(.24 * tide + .28 * ring + .22 * deposit + .17 * pool)
        if not floor and not ceiling:
            trail = smooth(.107, .012, np.abs(x - .41 - .39 * y + .028 * fbm)) * smooth(.28, .75, y)
            body = sat(.16 * tide + .40 * ring + .30 * deposit + .24 * trail - .12 * pool)
            body *= sat(.68 + .29 * b + .18 * c)
        elif ceiling:
            body *= sat(.70 + .16 * c + .26 * a)
        base = (.35, .295, .205) if ceiling else ((.24, .28, .26) if floor else (.28, .225, .160))
        tone += .15 * deposit - .15 * ring - .075 * pool
        h = .48 * ring + .62 * deposit + .18 * d + .075 * f - .40 * pool
        if floor:
            h = h * (1 - pool) + .08 * pool
        gloss = sat(.32 + .58 * pool - .22 * deposit if not ceiling else .14 + .12 * tide)

    elif name == "StretcherDragTrack":
        lane = .021 * np.sin(y * 6.7) + .010 * np.sin(y * 12.6) + .0027 * fbm
        rubber = np.zeros_like(f)
        drag = np.zeros_like(f)
        for sign in (-1, 1):
            centre = .5 + sign * .21 + lane
            grain = field(rng, n, 4, 96)
            track = np.abs(x - centre)
            rubber += smooth(.020, .011, track) * (1 - .8 * smooth(.008, .003, track))
            drag += smooth(.084, .008, track) * sat(.68 + .28 * grain)
            for start in (.14, .49, .69):
                v = y - start
                skid = track - .057 * sat(v * 7.5) ** 2
                drag += smooth(.012, .003, np.abs(skid)) * smooth(.145, .014, v) * smooth(-.03, .015, v)
        contact = sat(.64 + .23 * b + .21 * c + .17 * d + .11 * f)
        body = sat(.60 * rubber + .41 * drag) * contact * smooth(.032, .16, y) * smooth(.98, .79, y)
        base = (.145, .138, .125)
        h = -.49 * rubber - .32 * drag - .24 * speck + .08 * d
        gloss = sat(.16 + .38 * sat(drag) - .12 * rubber)

    elif name == "PuddleMirror":
        # Mirror-wet standing monsoon/condensate puddle: multi-lobe dark damp halo + high-gloss flat water core
        # with ultra-subtle micro-ripple normal & silty outer capillary ring so flashlight & neon tubes reflect sharply.
        wx = x + 0.048 * a + 0.022 * b + 0.008 * c
        wy = y + 0.052 * field(rng, n, 210) + 0.024 * field(rng, n, 72) + 0.008 * d
        lobes = [
            (0.49, 0.50, 0.25, 0.22),
            (0.62, 0.44, 0.16, 0.14),
            (0.35, 0.57, 0.15, 0.13),
            (0.55, 0.63, 0.13, 0.11),
            (0.41, 0.37, 0.12, 0.10),
        ]
        dist_f = np.full_like(f, -2.0)
        for cx, cy, rx, ry in lobes:
            dist_f = np.maximum(dist_f, 1.0 - np.hypot((wx - cx) / rx, (wy - cy) / ry))
        edge_n = 0.18 * b + 0.10 * c + 0.05 * d
        sdf = dist_f + edge_n - 0.10
        damp_halo = smooth(-0.24, 0.06, sdf)
        meniscus = smooth(-0.04, 0.04, sdf) * (1.0 - smooth(0.05, 0.15, sdf))
        water_core = smooth(0.02, 0.10, sdf)
        silt = smooth(0.35, 0.85, 0.5 * c + 0.35 * d + 0.25 * f) * meniscus
        body = sat(0.40 * damp_halo + 0.32 * meniscus + 0.82 * water_core + 0.18 * silt)
        use_rgb = True
        col_r = sat(0.20 * damp_halo * (1 - water_core) + 0.10 * water_core + 0.10 * silt + 0.02 * tone)
        col_g = sat(0.22 * damp_halo * (1 - water_core) + 0.13 * water_core + 0.10 * silt + 0.02 * tone)
        col_b = sat(0.21 * damp_halo * (1 - water_core) + 0.135 * water_core + 0.08 * silt + 0.02 * tone)
        # Water surface is nearly flat (mirror reflection!) with faint concentric ripple & raised silty rim
        ripple = 0.018 * np.sin(np.hypot(x - 0.50, y - 0.49) * 160.0 + 1.5 * b) * water_core
        h = 0.28 * meniscus + 0.22 * silt + 0.06 * d * (1 - water_core) + ripple
        gloss = sat(0.26 + 0.34 * damp_halo + 0.38 * water_core - 0.18 * silt)

    elif name == "PovidineSpill":
        # Dried/semi-tacky amber-mahogany hospital antiseptic (povidone-iodine) spill with meniscus ring & satellite drops.
        wx = x + 0.040 * a + 0.024 * b + 0.010 * c
        wy = y + 0.042 * field(rng, n, 195) + 0.024 * field(rng, n, 64) + 0.010 * d
        blobs = [
            (0.48, 0.50, 0.18, 0.15),
            (0.58, 0.44, 0.12, 0.10),
            (0.39, 0.58, 0.11, 0.09),
            (0.55, 0.62, 0.08, 0.10),
        ]
        # 10 splatter droplets radiating out from spill impact
        for _ in range(10):
            ang = rng.uniform(0, 2 * np.pi)
            rad = rng.uniform(0.18, 0.36)
            dr = rng.uniform(0.014, 0.042)
            blobs.append((0.49 + rad * np.cos(ang), 0.50 + rad * np.sin(ang), dr, dr * rng.uniform(0.7, 1.4)))
        sdf = np.full_like(f, -2.0)
        for cx, cy, rx, ry in blobs:
            sdf = np.maximum(sdf, 1.0 - np.hypot((wx - cx) / rx, (wy - cy) / ry))
        sdf += 0.16 * b + 0.10 * c + 0.04 * d - 0.06
        stain_halo = smooth(-0.14, 0.04, sdf)
        crust_ring = smooth(-0.02, 0.04, sdf) * (1.0 - smooth(0.06, 0.18, sdf))
        resin_core = smooth(0.05, 0.22, sdf)
        crack_dry = smooth(0.05, 0.01, np.abs(c * 0.6 + d * 0.4)) * crust_ring
        body = sat(0.45 * stain_halo + 0.85 * crust_ring + 0.90 * resin_core)
        use_rgb = True
        # Warm golden-iodine outer stain -> deep mahogany-amber tacky centre
        halo_c = (0.48, 0.24, 0.065)
        ring_c = (0.31, 0.11, 0.032)
        core_c = (0.20, 0.065, 0.022)
        col_r = halo_c[0] * (1 - resin_core) + core_c[0] * resin_core
        col_g = halo_c[1] * (1 - resin_core) + core_c[1] * resin_core
        col_b = halo_c[2] * (1 - resin_core) + core_c[2] * resin_core
        col_r = sat(col_r * (1 - 0.55 * crust_ring) + ring_c[0] * 0.55 * crust_ring - 0.08 * crack_dry + 0.04 * tone)
        col_g = sat(col_g * (1 - 0.55 * crust_ring) + ring_c[1] * 0.55 * crust_ring - 0.05 * crack_dry + 0.03 * tone)
        col_b = sat(col_b * (1 - 0.55 * crust_ring) + ring_c[2] * 0.55 * crust_ring - 0.03 * crack_dry + 0.02 * tone)
        h = 0.42 * crust_ring + 0.16 * resin_core - 0.28 * crack_dry + 0.08 * d * crust_ring
        gloss = sat(0.22 + 0.58 * resin_core - 0.10 * crust_ring + 0.08 * stain_halo)

    elif name == "PlasterCrumbScatter":
        # Floor-level fallen lime plaster flakes, terracotta brick crumbs & chalky dust fan beneath wall spalls.
        # Thickest along wall edge (y ~ 0.22) fanning down toward room interior (y ~ 0.85).
        dust_fan = smooth(0.48, 0.14, np.hypot((x - 0.50) * 1.15, (y - 0.34) * 1.45) + 0.14 * fbm)
        dust_fan *= smooth(0.06, 0.22, y)
        chips = np.zeros_like(f)
        chip_h = np.zeros_like(f)
        chip_r = np.full_like(f, 0.62)
        chip_g = np.full_like(f, 0.61)
        chip_b = np.full_like(f, 0.55)
        # 64 sharp angular plaster/mortar/brick rubble fragments
        for idx in range(64):
            cx = rng.uniform(0.14, 0.86)
            cy = rng.uniform(0.14, 0.78) ** 1.15
            rad = rng.uniform(0.010, 0.044) * (1.15 - 0.55 * cy)
            ang = rng.uniform(0, 2 * np.pi)
            asp = rng.uniform(0.55, 1.65)
            dx0 = (x - cx) * np.cos(ang) + (y - cy) * np.sin(ang)
            dy0 = -(x - cx) * np.sin(ang) + (y - cy) * np.cos(ang)
            # Angular diamond/hex facet feel via L1/L2 blend
            pdist = 0.62 * np.hypot(dx0 / rad, dy0 / (rad * asp)) + 0.38 * (np.abs(dx0) / rad + np.abs(dy0) / (rad * asp))
            pdist += 0.14 * d + 0.08 * f
            m = smooth(1.02, 0.72, pdist)
            peak = sat(1.0 - pdist) ** 0.65 * rng.uniform(0.65, 1.25)
            # Material class: 55% lime plaster, 25% grey cement mortar, 20% red clay brick crumb
            kind = idx % 10
            if kind < 2:
                cr_k, cg_k, cb_k = 0.42, 0.22, 0.16
            elif kind < 5:
                cr_k, cg_k, cb_k = 0.44, 0.44, 0.40
            else:
                cr_k, cg_k, cb_k = 0.68, 0.67, 0.60
            upd = m > chips
            chip_r = np.where(upd, cr_k + 0.05 * d, chip_r)
            chip_g = np.where(upd, cg_k + 0.05 * d, chip_g)
            chip_b = np.where(upd, cb_k + 0.04 * d, chip_b)
            chips = np.maximum(chips, m)
            chip_h = np.maximum(chip_h, peak * m)
        grit = smooth(0.45, 0.92, 0.55 * d + 0.45 * f) * dust_fan
        body = sat(0.42 * dust_fan + 0.94 * chips + 0.32 * grit)
        use_rgb = True
        dust_c = (0.60, 0.59, 0.52)
        col_r = sat(dust_c[0] * (1 - chips) + chip_r * chips + 0.06 * grit + 0.04 * tone)
        col_g = sat(dust_c[1] * (1 - chips) + chip_g * chips + 0.06 * grit + 0.04 * tone)
        col_b = sat(dust_c[2] * (1 - chips) + chip_b * chips + 0.05 * grit + 0.03 * tone)
        h = 1.15 * chip_h + 0.28 * grit + 0.10 * dust_fan + 0.08 * f
        gloss = sat(0.10 + 0.08 * chips + 0.04 * d)

    elif name == "CornerWindDrift":
        # Monsoon wind-blown corner silt, dark leaf debris & 5 torn faded paper scraps banked along wall/door edges.
        corner_d = np.hypot(np.maximum(0.0, x - 0.12) * 1.15, np.maximum(0.0, y - 0.12) * 1.15)
        band_x = smooth(0.42, 0.05, x + 0.12 * fbm) * smooth(0.86, 0.16, y)
        band_y = smooth(0.42, 0.05, y + 0.12 * fbm) * smooth(0.86, 0.16, x)
        silt = sat(0.70 * smooth(0.68, 0.18, corner_d + 0.15 * fbm) + 0.45 * np.maximum(band_x, band_y))
        clumps = smooth(0.28, 0.78, 0.45 * b + 0.35 * c + 0.25 * d + 0.20 * f) * silt
        # 5 torn/damp hospital paper slips caught in the corner draft
        papers = np.zeros_like(f)
        paper_h = np.zeros_like(f)
        for px, py, pw, ph, ang in (
            (0.26, 0.24, 0.070, 0.046, 0.42),
            (0.42, 0.20, 0.058, 0.038, -0.58),
            (0.21, 0.44, 0.064, 0.042, 1.12),
            (0.35, 0.36, 0.048, 0.035, 0.18),
            (0.54, 0.26, 0.044, 0.032, -0.95),
        ):
            u = (x - px) * np.cos(ang) + (y - py) * np.sin(ang)
            v = -(x - px) * np.sin(ang) + (y - py) * np.cos(ang)
            edge = np.maximum(np.abs(u) / pw, np.abs(v) / ph) + 0.12 * c + 0.05 * d
            pm = smooth(1.04, 0.86, edge)
            curl = (0.35 + 0.65 * sat(np.abs(u) / pw)) * pm
            papers = np.maximum(papers, pm)
            paper_h = np.maximum(paper_h, curl * 0.45)
        body = sat(0.52 * silt + 0.46 * clumps + 0.92 * papers)
        use_rgb = True
        silt_r, silt_g, silt_b = 0.20, 0.21, 0.16
        clump_r, clump_g, clump_b = 0.14, 0.13, 0.09
        pap_r, pap_g, pap_b = 0.62, 0.59, 0.49
        cr = silt_r * (1 - clumps) + clump_r * clumps
        cg = silt_g * (1 - clumps) + clump_g * clumps
        cb = silt_b * (1 - clumps) + clump_b * clumps
        col_r = sat(cr * (1 - papers) + pap_r * papers + 0.05 * tone)
        col_g = sat(cg * (1 - papers) + pap_g * papers + 0.05 * tone)
        col_b = sat(cb * (1 - papers) + pap_b * papers + 0.04 * tone)
        h = 0.65 * clumps + 0.22 * silt + paper_h + 0.12 * d
        gloss = sat(0.14 + 0.26 * silt * (1 - clumps) * (1 - papers) + 0.06 * papers)

    elif name == "StretcherWallGouge":
        # Horizontal black-rubber stretcher bumper skids + chipped green dado enamel gouges at y=0.85 m.
        rubber = np.zeros_like(f)
        gouge = np.zeros_like(f)
        for band_y, bw, x0, x1, slope_y in (
            (0.42, 0.042, 0.08, 0.92, 0.025),
            (0.52, 0.028, 0.14, 0.84, -0.018),
            (0.61, 0.036, 0.10, 0.88, 0.012),
            (0.35, 0.018, 0.24, 0.78, -0.010),
        ):
            yc = band_y + slope_y * (x - 0.5) + 0.012 * b + 0.004 * c
            dist = np.abs(y - yc)
            span = smooth(x0, x0 + 0.09, x) * smooth(x1, x1 - 0.09, x)
            streak_n = sat(0.55 + 0.45 * field(rng, n, 120, 8) + 0.25 * c)
            rubber = np.maximum(rubber, smooth(bw, bw * 0.22, dist) * span * streak_n)
            # Deep bright plaster/primer gouge along upper/lower metal corner impact edge
            g_dist = np.abs(y - (yc + bw * 0.62))
            gouge_burst = smooth(0.35, 0.78, field(rng, n, 48, 12) + 0.35 * d)
            gouge = np.maximum(gouge, smooth(bw * 0.42, bw * 0.10, g_dist) * span * gouge_burst)
        body = sat(0.84 * rubber + 0.92 * gouge)
        use_rgb = True
        # Dark vulcanized bumper rubber vs pale scratched lime plaster gouge
        col_r = sat(0.14 * rubber * (1 - gouge) + 0.64 * gouge + 0.05 * tone)
        col_g = sat(0.14 * rubber * (1 - gouge) + 0.62 * gouge + 0.05 * tone)
        col_b = sat(0.13 * rubber * (1 - gouge) + 0.54 * gouge + 0.04 * tone)
        h = 0.24 * rubber - 0.68 * gouge + 0.10 * d * body
        gloss = sat(0.18 + 0.16 * rubber - 0.08 * gouge + 0.04 * c)

    elif name == "BedDragScuff":
        # Swept curved metal-caster & bench-leg drag arcs across terrazzo floors (evacuation/liquidation marks).
        arcs = np.zeros_like(f)
        powder = np.zeros_like(f)
        for cx, cy, rad, a0, a1, w in (
            (0.15, 0.85, 0.56, -1.25, -0.32, 0.013),
            (0.18, 0.82, 0.42, -1.22, -0.28, 0.010),
            (0.82, 0.18, 0.50, 1.85, 2.75, 0.012),
            (0.32, 0.95, 0.62, -1.45, -0.62, 0.015),
            (0.66, 0.92, 0.46, -2.35, -1.55, 0.011),
        ):
            dx0, dy0 = x - cx, y - cy
            rr = np.hypot(dx0, dy0) + 0.008 * b + 0.003 * c
            ang = np.arctan2(dy0, dx0)
            span = smooth(a0, a0 + 0.14, ang) * smooth(a1, a1 - 0.14, ang)
            chatter = sat(0.55 + 0.35 * np.sin(ang * 48.0 + 2.0 * b) + 0.25 * d)
            core = smooth(w, w * 0.20, np.abs(rr - rad)) * span * chatter
            edge_p = smooth(w * 2.8, w * 0.55, np.abs(rr - rad)) * (1.0 - core * 0.6) * span
            arcs = np.maximum(arcs, core)
            powder = np.maximum(powder, edge_p)
        body = sat(0.84 * arcs + 0.44 * powder)
        use_rgb = True
        # Oxidized rubber/iron drag groove flanked by pale scratched terrazzo cement powder
        col_r = sat(0.16 * arcs + 0.56 * powder * (1 - arcs) + 0.04 * tone)
        col_g = sat(0.15 * arcs + 0.55 * powder * (1 - arcs) + 0.04 * tone)
        col_b = sat(0.13 * arcs + 0.50 * powder * (1 - arcs) + 0.04 * tone)
        h = -0.58 * arcs + 0.14 * powder + 0.08 * d * body
        gloss = sat(0.16 + 0.32 * arcs - 0.08 * powder + 0.05 * c)

    elif name == "DoorKickGrime":
        # Muddy rubber boot scuffs & damp mop-splash band across lower door leaves & jambs.
        bottom_band = smooth(0.38, 0.92, y + 0.12 * fbm) * smooth(0.48, 0.16, np.abs(x - 0.50) + 0.08 * b)
        scuffs = np.zeros_like(f)
        for _ in range(11):
            sx = rng.uniform(0.16, 0.84)
            sy = rng.uniform(0.42, 0.88)
            ang = rng.uniform(-0.65, 0.65)
            sw = rng.uniform(0.055, 0.13)
            sh = rng.uniform(0.012, 0.026)
            u = (x - sx) * np.cos(ang) + (y - sy) * np.sin(ang)
            v = -(x - sx) * np.sin(ang) + (y - sy) * np.cos(ang)
            m = smooth(1.0, 0.30, np.hypot(u / sw, v / sh) + 0.16 * d) * sat(0.65 + 0.35 * c)
            scuffs = np.maximum(scuffs, m)
        splashes = smooth(0.62, 0.92, 0.50 * c + 0.40 * d + 0.35 * f) * smooth(0.28, 0.78, y)
        body = sat(0.46 * bottom_band + 0.72 * scuffs + 0.34 * splashes)
        use_rgb = True
        col_r = sat(0.22 * (1 - scuffs) + 0.11 * scuffs + 0.04 * tone)
        col_g = sat(0.22 * (1 - scuffs) + 0.11 * scuffs + 0.04 * tone)
        col_b = sat(0.18 * (1 - scuffs) + 0.10 * scuffs + 0.03 * tone)
        h = 0.24 * scuffs + 0.18 * splashes + 0.14 * bottom_band * d
        gloss = sat(0.18 + 0.26 * bottom_band - 0.10 * scuffs + 0.12 * splashes)

    elif name == "MattressTideStain":
        # Organic moisture tide rings & faint mildew freckles on weathered ward mattresses (fabric-matte!).
        r1 = np.hypot((x - 0.48) * 2.15, (y - 0.50) * 2.55) + 0.19 * fbm + 0.035 * c
        r2 = np.hypot((x - 0.57) * 2.75, (y - 0.44) * 3.10) + 0.15 * fbm + 0.025 * d
        outer = smooth(0.86, 0.62, r1)
        inner = smooth(0.62, 0.38, r2)
        ring1 = smooth(0.065, 0.008, np.abs(r1 - 0.72)) * sat(0.65 + 0.35 * b)
        ring2 = smooth(0.055, 0.008, np.abs(r2 - 0.52)) * sat(0.60 + 0.40 * c)
        mildew = smooth(0.64, 0.92, 0.45 * c + 0.40 * d + 0.40 * f) * outer
        body = sat(0.36 * outer + 0.26 * inner + 0.52 * ring1 + 0.40 * ring2 + 0.38 * mildew)
        use_rgb = True
        fill_c = (0.46, 0.39, 0.26)
        ring_c = (0.31, 0.24, 0.14)
        mold_c = (0.19, 0.20, 0.14)
        rw = sat(ring1 + ring2)
        col_r = (fill_c[0] * (1 - rw) + ring_c[0] * rw) * (1 - 0.65 * mildew) + mold_c[0] * 0.65 * mildew + 0.03 * tone
        col_g = (fill_c[1] * (1 - rw) + ring_c[1] * rw) * (1 - 0.65 * mildew) + mold_c[1] * 0.65 * mildew + 0.03 * tone
        col_b = (fill_c[2] * (1 - rw) + ring_c[2] * rw) * (1 - 0.65 * mildew) + mold_c[2] * 0.65 * mildew + 0.02 * tone
        # Subtle woven-fabric bump so it merges organically into mattress ticking
        weave = 0.05 * np.sin(x * 420.0) * np.sin(y * 420.0)
        h = 0.18 * (ring1 + ring2) + 0.14 * mildew + weave + 0.06 * d
        gloss = sat(0.08 + 0.08 * outer - 0.04 * mildew + 0.04 * d)

    else:
        # Interior_HandPolish: finger pads near a light switch. Broken oil ridges, subtle wiped palm.
        ridges = np.zeros_like(f)
        oil = np.zeros_like(f)
        for cx, cy, w, t, angle in ((.31, .38, .031, .063, .32), (.39, .285, .036, .068, .20),
                                    (.48, .25, .037, .067, .16), (.57, .303, .031, .06, .08), (.675, .575, .044, .068, -.69)):
            u = ((x - cx) + (y - cy) * angle) / w
            v = ((y - cy) - (x - cx) * angle) / t
            patch = smooth(1.05, .50, np.hypot(u, v) + .12 * c)
            arch = np.hypot(u * .85 + .16, v + .36) * 48 + 1.11 * np.sin(v * 7 + u) + .45 * d
            ridges += patch * (.5 + .5 * np.sin(arch)) * sat(.83 + .32 * b + .22 * d)
            oil += patch
        palm = smooth(1.12, .38, np.hypot((x - .467) * 5.5, (y - .625) * 7) + .34 * fbm)
        body = sat((.53 * ridges + .16 * oil + .33 * palm) * sat(.75 + .19 * c + .12 * f))
        base = (.41, .352, .252)
        h = .145 * ridges + .043 * d
        gloss = sat(.42 + .34 * ridges + .16 * palm)

    alpha = sat(body * rim)
    # Guarantee clean zero border (no clamping smear in Unity)
    alpha[0, :] = 0.0
    alpha[-1, :] = 0.0
    alpha[:, 0] = 0.0
    alpha[:, -1] = 0.0
    h *= smooth(.0, .18, alpha)

    # Strong physical slopes at 2048px resolution
    dy, dx = np.gradient(h)
    slope_gain = 1.65 if name in ("PaintLoss", "PlasterPeel", "PlasterCrumbScatter") else (
        1.40 if name in ("StretcherWallGouge", "CornerWindDrift") else 1.25)
    dx *= slope_gain
    dy *= slope_gain

    if use_rgb:
        color = pack(col_r, col_g, col_b, alpha)
    else:
        tone_fac = sat(1 + tone) * .62 + (1 + tone) * .38
        color = pack(*(channel * tone_fac for channel in base), alpha)

    shadow = sat((low(h, 9) - h) * .56)
    mask = pack(0., 1 - shadow * .65, .5 + h * .24, gloss)
    save_png(out / (name + ".png"), color)
    save_png(out / (name + "_Normal.png"), normal_rgb(-dx, dy))
    save_png(out / (name + "_Mask.png"), mask)
    assert np.isfinite(h).all() and alpha.max() > .2 and alpha[0].max() == alpha[-1].max() == 0


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=TEX)
    parser.add_argument("--only", nargs="*", help="Optional subset of decal keys to generate")
    parser.add_argument("--skip-tiles", action="store_true", help="Skip regenerating the 4 Relief*_Mask tiles")
    args = parser.parse_args()
    output = args.output
    output.mkdir(exist_ok=True, parents=True)
    if not args.skip_tiles:
        for material in ("Timber", "Mineral", "Fibre", "Enamel"):
            tile(material, output)
    keys = [k for k in DECALS if not args.only or k in args.only]
    for key in keys:
        generate(key, output)
        print(key, flush=True)
