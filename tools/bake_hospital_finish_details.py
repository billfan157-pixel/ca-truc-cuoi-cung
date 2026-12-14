"""Bake original, localized wear for the rooms and approaches of An Sinh."""

import numpy as np

from bake_surfaces import center, fbm, normal_from_height, save


SIZE = 512
axis = (np.arange(SIZE, dtype=np.float32) + 0.5) * (2 / SIZE) - 1
x, y = np.meshgrid(axis, axis)
broken = center(fbm(SIZE, [9, 18, 36, 72], seed=2807))
grain = center(fbm(SIZE, [45, 90, 180], seed=2831))


def clamp(value):
    return np.clip(value, 0, 1)


def edge_fade(px, py):
    return clamp((0.995 - np.maximum(np.abs(px), np.abs(py))) * 14)


def decal(name, colour, alpha, height=None):
    value = np.stack([np.broadcast_to(channel, x.shape) for channel in colour], axis=-1)
    save(name, np.dstack((value, clamp(alpha) * edge_fade(x, y))))
    if height is not None:
        save(name + "_Normal", normal_from_height(height * edge_fade(x, y), 1.9))


def hand_polish():
    contact = np.exp(-((x + .13 * y - .12) / .53) ** 2 - ((y - .08) / .70) ** 2)
    film = clamp(contact * (.72 + 1.7 * broken) - .12)
    skims = clamp((grain + broken * .13 - .11) * 7) * contact
    value = .30 + 0.23 * skims + .1 * grain
    decal("Interior_HandPolish", (value * 1.07, value, value * .84), film * .55 + skims * .16)


def caster_turn():
    # Passenger and ward wheels share a turn near the jamb, with broken contacts across grout.
    stem = .16 * y + .27 * y * y
    arc = np.full_like(x, 0)
    for offset, width, weight in ((-.46, .028, .82), (.30, .047, .91), (.40, .022, .36)):
        distance = np.abs(x - stem - offset + .028 * broken)
        line = np.exp(-(distance / width) ** 2)
        arc = np.maximum(arc, line * weight * clamp(.61 + broken * 1.38 + grain * .9))
    ends = clamp((.90 - np.abs(y + .04)) * 2.7)
    grit = clamp((grain - .12) * 6) * ends * np.exp(-((x - stem) / .76) ** 4)
    value = .18 + .28 * grain + .095 * broken
    decal("Interior_CasterTurn", (value * 1.02, value, value * .89), arc * ends * .87 + grit * .13)


def drain_deposit():
    # Broken chalk and iron-oxide bands gather outside the grate and spread with the fall of the slab.
    r = np.hypot(x + .11 * y, (y + .08) * 1.15) + .18 * broken
    angle = np.arctan2(y + .08, x)
    silt = clamp((.80 - r) * 2.4) * clamp(.44 + broken * 2.0 + .18 * np.sin(angle * 5))
    scale = np.exp(-((r - .40) / .10) ** 2) * clamp(.45 + broken * 2.7 + grain)
    value = .29 + .31 * scale + grain * .16
    decal("Interior_DrainDeposit", (value * 1.06, value, value * .82), .57 * silt + .52 * scale,
          scale * .095 + grain * silt * .16)


def conduit_runoff():
    down = (y + 1) * .5
    ridge = np.abs(x + .12 * down + broken * .21)
    reach = clamp(1 - ridge / (.13 + .45 * down)) * clamp((.94 - down) * 2.4)
    deposit = reach * clamp(.62 + broken * 2.6 + grain * 1.28)
    edge = clamp((deposit - .58) * 3)
    value = .29 + edge * .29 + grain * .21
    decal("Interior_ConduitRunoff", (value * 1.09, value, value * .75), .79 * deposit,
          edge * .12 + grain * reach * .115)


def skirting_scars():
    scuffs = np.zeros_like(x)
    for dx, dy, sx, sy in ((-.44, -.29, .29, .06), (.12, -.12, .39, .035), (.32, .19, .19, .028),
                           (-.11, .22, .22, .032), (.64, -.35, .11, .045)):
        line = np.exp(-((x - dx) / sx) ** 2 - ((y - dy - x * .11 + broken * .13) / sy) ** 2)
        scuffs = np.maximum(scuffs, line * clamp(.58 + broken * 2 + grain * 2))
    value = .60 + broken * .22 - grain * .24
    decal("Interior_SkirtingScars", (value, value * .94, value * .80), scuffs * .86, -scuffs * .14)


if __name__ == "__main__":
    hand_polish()
    caster_turn()
    drain_deposit()
    conduit_runoff()
    skirting_scars()
