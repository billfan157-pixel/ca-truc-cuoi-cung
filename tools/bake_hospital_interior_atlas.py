"""Bake An Sinh's original interior finishes and Vietnamese equipment labels."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parents[1] / "Prototype/Assets/CTCC/Art"
S = 512
GRID = 4
Y, X = np.mgrid[:S, :S]

# Order is shared with build_hospital_interior_details.py. Colors are sRGB.
FINISHES = (
    ((117, 147, 131), (81, 104, 91), .06, .48, .32),   # Enamel
    ((176, 183, 178), (134, 140, 132), .83, .52, .38), # Brushed inox
    ((224, 224, 204), (185, 185, 162), .00, .68, .45), # Vitreous china
    ((59, 68, 65), (64, 69, 62), .00, .28, .20),      # Rubber
    ((177, 149, 103), (130, 112, 79), .00, .37, .27),  # Laminate
    ((95, 134, 143), (91, 105, 102), .00, .17, .14),  # Cotton
    ((224, 216, 183), (172, 160, 115), .00, .45, .34), # Ivory ABS
    ((176, 146, 103), (133, 109, 78), .00, .20, .16), # Kraft
    ((155, 99, 55), (110, 75, 43), .00, .42, .27),     # Brown phenolic
    ((211, 224, 207), (174, 185, 168), .00, .58, .39), # Glazed tiles
)

LABELS = (
    ("BỒN RỬA TAY", "AN SINH · KHU ĐIỀU TRỊ", "#e6e3cd", "#274940"),
    ("NƯỚC UỐNG", "ĐẶT CA LẠI KHAY", "#e9e4ca", "#254542"),
    ("VẬT TƯ SẠCH", "TỦ CẤP PHÁT", "#224944", "#f0ebd0"),
    ("ĐỒ VẢI BẨN", "CHUYỂN VỀ KHU GIẶT", "#d6c398", "#513c2d"),
    ("VẬT TƯ", "KHO NỘI BỘ", "#e1d9c0", "#3c483e"),
    ("BỆNH VIỆN AN SINH", "TRANG THIẾT BỊ", "#d0d2bd", "#3b4c49"),
)


def noise(rng, width, height=None):
    height = width if height is None else height
    low = rng.integers(0, 256, (height, width), dtype=np.uint8)
    return np.asarray(Image.fromarray(low).resize((S, S), Image.Resampling.BICUBIC),
                      dtype=np.float32) / 255 - .5


def texture_tile(index, r):
    clean, worn, metal, gloss, dull = FINISHES[index]
    rng = np.random.default_rng(4790 + index)
    clouds = .64 * noise(rng, 9) + .21 * noise(rng, 32) + .15 * noise(rng, 133)
    grain = noise(rng, S)
    height = grain * .065
    tone = clouds * (17 if r else 9) + grain * 2
    if index == 1:
        brush = noise(rng, 280, 3)
        height += brush * .18
        tone += 9 * brush
    elif index == 5:
        warp = np.cos(X * 2.13)
        weft = np.cos(Y * 2.63)
        height += .10 * warp + .09 * weft
        tone += 1.9 * warp + 2.1 * weft
    elif index == 4 or index == 7:
        fibre = noise(rng, 15, 350)
        height += fibre * .07
        tone += fibre * (9 if index == 4 else 4)

    edge_color = np.zeros_like(tone)
    if index == 9:
        # Four courses of square glaze. Grout recedes, the rounded edge catches light.
        d = np.minimum(np.minimum(X % 128, 127 - X % 128), np.minimum(Y % 128, 127 - Y % 128))
        grout = np.clip((5 - d) / 5, 0, 1)
        tone += -66 * grout + 6 * rng.uniform(-1, 1, (4, 4))[Y // 128, X // 128]
        height -= .74 * grout
        edge_color = grout

    # Fine abrasion has direction and clustered wear, with different responses in R and B.
    scratches = Image.new("L", (S, S))
    draw = ImageDraw.Draw(scratches)
    for _ in range(150 if r and index in (0, 1, 2, 4, 6, 8) else 36):
        sx, sy = map(int, rng.integers(5, S - 6, 2))
        if rng.random() < .68:
            sy = S - 1 - int((sy / S) ** 2.6 * S)
        length = int(rng.integers(3, 31))
        draw.line((sx, sy, sx + length, sy + int(rng.integers(-3, 4))), fill=int(rng.integers(28, 104)))
    scratch = np.asarray(scratches, dtype=np.float32) / 255
    height -= scratch * .16
    tone += scratch * (51 if r else 21)
    dirt = np.clip((clouds - .06) * (2.7 if r else .62), 0, .66)
    tone -= dirt * (37 if r else 16)
    rgb = np.asarray(worn if r else clean) + tone[..., None]
    if index == 0 and r:
        oxidation = np.clip((noise(rng, 52) + clouds - .34) * 1.9, 0, .62)
        rgb = rgb * (1 - oxidation[..., None]) + np.asarray((106, 65, 39)) * oxidation[..., None]
    mask = np.zeros((S, S, 4), dtype=np.uint8)
    mask[:, :, 0] = np.clip((metal * (1 - dirt * .6)) * 255, 0, 255)
    mask[:, :, 3] = np.clip(((dull if r else gloss) - .3 * dirt - .42 * edge_color - .16 * scratch)
                             * 255, 12, 248)
    return Image.fromarray(np.uint8(np.clip(rgb, 0, 255))), Image.fromarray(mask), height


def draw_label(index, r):
    title, subtitle, background, ink = LABELS[index]
    image = Image.new("RGB", (840, 320), background)
    draw = ImageDraw.Draw(image)
    fonts = ART / "Resources/CTCC"
    draw.rounded_rectangle((24, 13, 815, 306), radius=16, outline=ink, width=7)
    draw.line((67, 194, 773, 194), fill=ink, width=4)
    heading = ImageFont.truetype(str(fonts / "BeVietnamPro-SemiBold.ttf"), 74)
    if draw.textlength(title, font=heading) > 703:
        heading = ImageFont.truetype(str(fonts / "BeVietnamPro-SemiBold.ttf"), 56)
    secondary = ImageFont.truetype(str(fonts / "BeVietnamPro-Regular.ttf"), 37)
    draw.text((420, 122), title, font=heading, anchor="mm", fill=ink, stroke_width=1)
    draw.text((420, 242), subtitle, font=secondary, anchor="mm", fill=ink)
    image = image.resize((S, S), Image.Resampling.LANCZOS)
    rng = np.random.default_rng(4804 + index)
    rgb = np.asarray(image, dtype=np.float32)
    wear = np.maximum(noise(rng, 44) + noise(rng, 11) - .23, 0)
    edges = np.minimum.reduce((X, Y, 511 - X, 511 - Y)) < 26
    if r:
        rgb = rgb * .75 + np.asarray((117, 107, 80)) * .22 - 62 * (wear * (edges + .25))[..., None]
    else:
        rgb = rgb - 28 * (wear * (edges + .12))[..., None]
    return Image.fromarray(np.uint8(np.clip(rgb, 0, 255)))


def normal_tile(height):
    dy, dx = np.gradient(height)
    n = np.dstack((-dx * 1.85, dy * 1.85, np.ones_like(height)))
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(np.uint8(np.floor((n * .5 + .5) * 255 + .5)))


def bake():
    for layer in ("B", "R"):
        size = (S * GRID, S * GRID)
        color_atlas = Image.new("RGB", size)
        mask_atlas = Image.new("RGBA", size)
        normal_atlas = Image.new("RGB", size)
        for index in range(GRID * GRID):
            xy = (index % GRID * S, index // GRID * S)
            if index < len(FINISHES):
                color, mask, height = texture_tile(index, layer == "R")
            else:
                color = draw_label(index - len(FINISHES), layer == "R")
                mask = Image.new("RGBA", (S, S), (0, 0, 0, 90 if layer == "B" else 55))
                height = np.zeros((S, S), dtype=np.float32)
            color_atlas.paste(color, xy)
            mask_atlas.paste(mask, xy)
            normal_atlas.paste(normal_tile(height), xy)
        for channel, atlas in (("Color", color_atlas), ("Mask", mask_atlas), ("Normal", normal_atlas)):
            atlas.save(ART / "Textures" / f"InteriorDetails_{layer}_{channel}.png", optimize=True)


if __name__ == "__main__":
    bake()
