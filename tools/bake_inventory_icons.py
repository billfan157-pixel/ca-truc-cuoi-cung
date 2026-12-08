"""Generate 256x256 transparent minimalist dark-palette inventory icons (AR03 100% original).

Outputs crisp RGBA PNG icons directly into Prototype/Assets/CTCC/Art/Resources/CTCC/
so Inventory 2.0 displays authentic visual item icons instead of grey placeholder text pills.
"""
from __future__ import annotations

import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SS = 4  # 4x supersampling (1024 -> 256) for razor-sharp anti-aliased edges
SIZE = 256
W = SIZE * SS


def _canvas() -> tuple[Image.Image, ImageDraw.ImageDraw]:
    img = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def _finish(img: Image.Image, name: str) -> None:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    # Soft dark drop-shadow behind silhouette for legibility on dark hospital slate tiles
    alpha = img.split()[3]
    shadow = Image.new("RGBA", img.size, (6, 10, 9, 0))
    shadow.putalpha(alpha.point(lambda a: int(a * 0.55)))
    shadow = shadow.filter(ImageFilter.GaussianBlur(14))
    comp = Image.new("RGBA", img.size, (0, 0, 0, 0))
    comp.alpha_composite(shadow, (0, 14))
    comp.alpha_composite(img)
    out = comp.resize((SIZE, SIZE), Image.Resampling.LANCZOS)
    out.save(OUT_DIR / f"{name}.png", optimize=True)


def icon_flashlight() -> None:
    img, d = _canvas()
    # Vintage 2000s chrome/enamel Vietnamese hospital flashlight angled -34 deg
    tmp = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    td = ImageDraw.Draw(tmp)
    cx, cy = W // 2, W // 2
    # Tail cap
    td.rounded_rectangle((cx - 330, cy - 68, cx - 240, cy + 68), radius=24, fill=(46, 54, 52, 255), outline=(140, 152, 144, 255), width=8)
    # Main fluted metal barrel
    td.rounded_rectangle((cx - 260, cy - 64, cx + 110, cy + 64), radius=14, fill=(68, 82, 78, 255), outline=(176, 188, 178, 255), width=8)
    # Highlight stripe & knurling ridges
    td.rectangle((cx - 248, cy - 42, cx + 100, cy - 18), fill=(122, 140, 134, 210))
    for rx in range(cx - 210, cx + 20, 26):
        td.line((rx, cy - 52, rx, cy + 52), fill=(42, 52, 48, 170), width=6)
    # Slide switch
    td.rounded_rectangle((cx - 20, cy - 82, cx + 62, cy - 54), radius=10, fill=(182, 154, 92, 255), outline=(232, 216, 166, 255), width=5)
    # Flared bezel head
    td.polygon([(cx + 105, cy - 66), (cx + 215, cy - 118), (cx + 258, cy - 118), (cx + 258, cy + 118), (cx + 215, cy + 118), (cx + 105, cy + 66)],
               fill=(82, 96, 90, 255), outline=(192, 204, 192, 255))
    td.line([(cx + 105, cy - 66), (cx + 215, cy - 118), (cx + 258, cy - 118), (cx + 258, cy + 118), (cx + 215, cy + 118), (cx + 105, cy + 66), (cx + 105, cy - 66)],
            fill=(198, 208, 196, 255), width=8)
    # Warm halogen glass lens face + subtle beam glow
    td.ellipse((cx + 236, cy - 112, cx + 292, cy + 112), fill=(238, 224, 164, 255), outline=(210, 198, 156, 255), width=7)
    td.ellipse((cx + 248, cy - 84, cx + 280, cy + 84), fill=(255, 248, 212, 255))
    rot = tmp.rotate(32, resample=Image.Resampling.BICUBIC)
    img.alpha_composite(rot)
    _finish(img, "Icon_Flashlight")


def icon_key(name: str, brass: bool) -> None:
    img, d = _canvas()
    tmp = Image.new("RGBA", (W, W), (0, 0, 0, 0))
    td = ImageDraw.Draw(tmp)
    cx, cy = W // 2, W // 2
    if brass:
        body = (198, 162, 82, 255)
        hi = (242, 218, 148, 255)
        dark = (118, 90, 38, 255)
        tag_fill = (224, 214, 186, 255)
        tag_ink = (56, 48, 38, 255)
    else:
        body = (128, 122, 114, 255)
        hi = (176, 170, 158, 255)
        dark = (68, 56, 48, 255)
        tag_fill = (164, 72, 62, 255)
        tag_ink = (238, 228, 212, 255)

    # Split keyring + hospital tag on left
    td.ellipse((cx - 360, cy - 78, cx - 224, cy + 58), outline=(176, 178, 170, 240), width=14)
    # Tag hanging slightly angled
    td.rounded_rectangle((cx - 388, cy + 28, cx - 218, cy + 150), radius=18, fill=tag_fill, outline=dark, width=8)
    td.ellipse((cx - 322, cy + 44, cx - 284, cy + 82), fill=(32, 38, 36, 255), outline=dark, width=5)
    td.line((cx - 356, cy + 106, cx - 250, cy + 106), fill=tag_ink, width=10)
    td.line((cx - 340, cy + 128, cx - 270, cy + 128), fill=tag_ink, width=8)

    # Key bow (ornate oval head)
    td.ellipse((cx - 250, cy - 118, cx - 32, cy + 100), fill=body, outline=hi, width=10)
    td.ellipse((cx - 196, cy - 64, cx - 86, cy + 46), fill=(0, 0, 0, 0), outline=dark, width=10)
    # Collar ridges
    td.rounded_rectangle((cx - 42, cy - 42, cx + 6, cy + 24), radius=10, fill=hi, outline=dark, width=6)
    # Key shaft
    td.rounded_rectangle((cx - 2, cy - 26, cx + 318, cy + 8), radius=12, fill=body, outline=hi, width=7)
    td.line((cx + 12, cy - 14, cx + 300, cy - 14), fill=hi, width=7)
    # Key bit teeth (ward lock profile)
    if brass:
        td.polygon([(cx + 178, cy + 6), (cx + 178, cy + 102), (cx + 218, cy + 102), (cx + 218, cy + 64),
                    (cx + 248, cy + 64), (cx + 248, cy + 108), (cx + 302, cy + 108), (cx + 302, cy + 6)],
                   fill=body, outline=hi)
        td.line([(cx + 178, cy + 6), (cx + 178, cy + 102), (cx + 218, cy + 102), (cx + 218, cy + 64),
                 (cx + 248, cy + 64), (cx + 248, cy + 108), (cx + 302, cy + 108), (cx + 302, cy + 6)],
                fill=hi, width=7)
    else:
        # Heavy old Wing C master ward bit with notch
        td.polygon([(cx + 150, cy + 6), (cx + 150, cy + 124), (cx + 196, cy + 124), (cx + 196, cy + 78),
                    (cx + 224, cy + 78), (cx + 224, cy + 124), (cx + 266, cy + 124), (cx + 266, cy + 56),
                    (cx + 306, cy + 56), (cx + 306, cy + 6)],
                   fill=body, outline=hi)
        td.line([(cx + 150, cy + 6), (cx + 150, cy + 124), (cx + 196, cy + 124), (cx + 196, cy + 78),
                 (cx + 224, cy + 78), (cx + 224, cy + 124), (cx + 266, cy + 124), (cx + 266, cy + 56),
                 (cx + 306, cy + 56), (cx + 306, cy + 6)],
                fill=hi, width=7)

    rot = tmp.rotate(-26, resample=Image.Resampling.BICUBIC)
    img.alpha_composite(rot)
    _finish(img, name)


def icon_phone() -> None:
    img, d = _canvas()
    cx, cy = W // 2, W // 2
    # 2012 candybar mobile phone
    d.rounded_rectangle((cx - 172, cy - 356, cx + 172, cy + 356), radius=54, fill=(44, 52, 54, 255), outline=(146, 160, 156, 255), width=10)
    # Earpiece slot
    d.rounded_rectangle((cx - 52, cy - 314, cx + 52, cy - 294), radius=8, fill=(22, 26, 28, 255))
    # Soft teal backlit LCD screen
    d.rounded_rectangle((cx - 132, cy - 266, cx + 132, cy + 12), radius=18, fill=(94, 146, 132, 255), outline=(192, 218, 206, 255), width=8)
    # SMS lines inside LCD
    d.rectangle((cx - 104, cy - 234, cx + 48, cy - 214), fill=(24, 48, 42, 220))
    d.rectangle((cx - 104, cy - 186, cx + 104, cy - 166), fill=(24, 48, 42, 185))
    d.rectangle((cx - 104, cy - 144, cx + 82, cy - 124), fill=(24, 48, 42, 185))
    d.rectangle((cx - 104, cy - 102, cx + 62, cy - 82), fill=(24, 48, 42, 165))
    # D-pad navigation ring
    d.rounded_rectangle((cx - 56, cy + 44, cx + 56, cy + 126), radius=24, fill=(76, 88, 86, 255), outline=(176, 190, 184, 255), width=7)
    # Numeric keypad 3x4
    for r in range(4):
        for c in range(3):
            bx = cx - 118 + c * 84
            by = cy + 150 + r * 44
            d.rounded_rectangle((bx, by, bx + 68, by + 30), radius=8, fill=(72, 84, 82, 255), outline=(142, 156, 150, 220), width=4)
    _finish(img, "Icon_Phone")


def icon_cassette() -> None:
    img, d = _canvas()
    cx, cy = W // 2, W // 2
    d.rounded_rectangle((cx - 332, cy - 210, cx + 332, cy + 210), radius=30, fill=(50, 54, 52, 255), outline=(168, 174, 164, 255), width=10)
    # Paper label
    d.rounded_rectangle((cx - 284, cy - 166, cx + 284, cy + 92), radius=14, fill=(216, 206, 176, 255), outline=(92, 84, 68, 255), width=6)
    d.rectangle((cx - 284, cy - 166, cx + 284, cy - 112), fill=(156, 62, 52, 255))
    # Center tape window & two spools
    d.rounded_rectangle((cx - 196, cy - 72, cx + 196, cy + 48), radius=24, fill=(32, 36, 36, 255), outline=(112, 114, 108, 255), width=6)
    for sx in (cx - 102, cx + 102):
        d.ellipse((sx - 44, cy - 56, sx + 44, cy + 32), fill=(216, 212, 198, 255), outline=(72, 74, 70, 255), width=6)
        d.ellipse((sx - 20, cy - 32, sx + 20, cy + 8), fill=(32, 36, 36, 255))
    # Bottom trapezoid head deck
    d.polygon([(cx - 216, cy + 210), (cx - 184, cy + 124), (cx + 184, cy + 124), (cx + 216, cy + 210)],
              fill=(38, 42, 42, 255), outline=(136, 144, 138, 255))
    _finish(img, "Icon_Cassette")


def icon_wristband() -> None:
    img, d = _canvas()
    cx, cy = W // 2, W // 2
    # Soft curved pediatric plastic hospital wristband (C01)
    d.ellipse((cx - 280, cy - 160, cx + 280, cy + 160), outline=(186, 212, 204, 255), width=48)
    d.ellipse((cx - 280, cy - 160, cx + 280, cy + 160), outline=(232, 242, 236, 255), width=6)
    # White paper label slip inside band
    d.rounded_rectangle((cx - 134, cy + 82, cx + 134, cy + 184), radius=14, fill=(236, 232, 216, 255), outline=(88, 104, 98, 255), width=7)
    d.line((cx - 96, cy + 118, cx + 96, cy + 118), fill=(48, 66, 62, 230), width=10)
    d.line((cx - 72, cy + 150, cx + 52, cy + 150), fill=(122, 62, 54, 220), width=9)
    _finish(img, "Icon_Wristband")


def icon_envelope() -> None:
    img, d = _canvas()
    cx, cy = W // 2, W // 2
    # Kraft moisture-sealed archival envelope with red string tie
    d.rounded_rectangle((cx - 326, cy - 224, cx + 326, cy + 224), radius=18, fill=(184, 152, 104, 255), outline=(228, 204, 156, 255), width=10)
    # Envelope flap V
    d.polygon([(cx - 318, cy - 216), (cx, cy + 24), (cx + 318, cy - 216)], fill=(164, 132, 88, 255))
    d.line([(cx - 318, cy - 216), (cx, cy + 24), (cx + 318, cy - 216)], fill=(104, 80, 50, 255), width=10)
    # Button & red string seal
    d.ellipse((cx - 36, cy - 12, cx + 36, cy + 60), fill=(158, 52, 44, 255), outline=(228, 198, 146, 255), width=7)
    d.line((cx, cy + 60, cx, cy + 184), fill=(168, 56, 48, 255), width=9)
    _finish(img, "Icon_Envelope")


def main() -> None:
    icon_flashlight()
    icon_key("Icon_GateKey", brass=True)
    icon_key("Icon_WingCKey", brass=False)
    icon_phone()
    icon_cassette()
    icon_wristband()
    icon_envelope()
    print("[ICONS] Generated 7 crisp 256x256 Inventory 2.0 icons in", OUT_DIR)


if __name__ == "__main__":
    main()
