"""Bake original RGBA decals for maintenance and vacancy at An Sinh."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


DEST = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC/Art/Textures"
SIZE = 512
Y, X = np.mgrid[-1:1:complex(0, SIZE), -1:1:complex(0, SIZE)]


def noise(seed, frequency):
    values = np.random.default_rng(seed).integers(0, 256, (frequency, frequency), dtype=np.uint8)
    return np.asarray(Image.fromarray(values).resize((SIZE, SIZE), Image.Resampling.BICUBIC)) / 255.0 - .5


def save(name, color, alpha):
    channels = np.dstack((color, alpha * 255))
    Image.fromarray(np.uint8(np.clip(channels, 0, 255))).save(DEST / f"Weathering_{name}.png")


def plaster():
    low, mid, high = noise(31, 9), noise(32, 29), noise(33, 160)
    field = .34 * low + .27 * mid + .12 * high
    coverage = np.zeros_like(X)
    for px, py, width, height in ((-.18, -.23, .72, .43), (.38, -.05, .39, .48),
                                  (.02, .19, .45, .30), (-.38, .39, .17, .27), (.32, .62, .16, .16)):
        distance = np.sqrt(((X-px)/width)**2 + ((Y-py)/height)**2)
        coverage = np.maximum(coverage, 1 - distance + field * 2.4)
    band = (coverage > .06) & (coverage < .12)
    plaster = np.array([112, 104, 89]) + np.array([55, 53, 48]) * (coverage > .32)[..., None]
    plaster += np.array([38, 48, 48]) * band[..., None]
    plaster = plaster + (low * 44 + mid * 34 + high * 38)[..., None]
    pale_grit = (high > .34) & (mid > -.08)
    plaster += pale_grit[..., None] * 25
    save("LimeSpall", plaster, np.clip(coverage * 15, 0, .97))


def inventory_ghost():
    coarse, grain = noise(41, 24), noise(42, 151)
    panel = np.maximum(abs(X) / .71, abs(Y) / .68) + coarse * .025
    bright = np.clip((1.02 - panel) * 45, 0, 1)
    apron = np.clip((1.24 - panel) * 5, 0, 1)
    edge = np.exp(-((panel - 1.015) * 28)**2) * (.60 + coarse * .35)
    pins = sum(np.exp(-(((X-x)*115)**2 + ((Y-y)*88)**2)) for x in (-.66, .66) for y in (-.62, .62))
    color = np.zeros(X.shape + (3,)) + (141, 135, 114)
    color += (bright * 55 - edge * 70 - pins * 116 + coarse * 10 + grain * 9)[..., None]
    save("InventoryGhost", color, np.clip(.51 * bright + .12 * apron + .32 * edge + .74 * pins, 0, .91))


def mattress():
    coarse, grain = noise(51, 10), noise(52, 120)
    ring = np.sqrt(((X+.13)*1.17)**2 + ((Y+.20)*1.42)**2) + coarse * .21
    seam = np.exp(-((ring - .67) * 16)**2) * (.65 + grain * .33)
    inner = np.clip((.69-ring) * 5, 0, .5)
    fiber = np.clip(.72 + np.sin(X * 920 + grain) * .14 + grain * .38, 0, 1)
    color = np.zeros(X.shape + (3,)) + (132, 106, 62)
    color += (coarse * 28 + grain * 17 - seam * 22)[..., None]
    save("MattressTide", color, np.clip((seam + inner * .50) * fiber, 0, .73))


def pavement():
    crack = Image.new("L", (SIZE, SIZE))
    draw = ImageDraw.Draw(crack)
    points = [(26, 393), (61, 369), (108, 355), (138, 334), (171, 339), (205, 299), (240, 286),
              (268, 249), (312, 239), (349, 222), (372, 229), (408, 192), (459, 164), (492, 119)]
    draw.line(points, fill=245, width=6, joint="curve")
    draw.line([points[4], (145, 299), (121, 286), (103, 250), (75, 233)], fill=196, width=3)
    draw.line([points[7], (283, 207), (317, 185), (320, 158), (351, 132), (351, 91)], fill=194, width=4)
    draw.line([points[9], (386, 266), (392, 303), (428, 324), (438, 363)], fill=187, width=4)
    seam = np.asarray(crack) / 255.0
    stain = np.asarray(crack.filter(ImageFilter.MaxFilter(17)).filter(ImageFilter.GaussianBlur(5))) / 255.0
    grains = noise(64, 105) + .65 * noise(65, 37)
    moss = np.minimum(stain * 1.8, 1) * (grains > -.13) * (1-seam)
    color = np.zeros(X.shape + (3,)) + (51, 61, 37)
    color += (grains * 24 - seam * 29)[..., None]
    save("PavementJoint", color, np.clip(seam * .96 + moss * .66 + stain * .28, 0, .98))


if __name__ == "__main__":
    for bake in (plaster, inventory_ghost, mattress, pavement):
        bake()
