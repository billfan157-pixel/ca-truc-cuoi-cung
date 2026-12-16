"""CH01-R High-Craft Vietnamese Hospital Paperwork & Diegetic Document Generator (1997-2005).

Grounded in Vietnam Ministry of Health hospital record conventions (QĐ 1895/1997/QĐ-BYT &
QĐ 4069/2001/QĐ-BYT) while strictly preserving fictional Bệnh viện Đa khoa An Sinh branding (AR03)
and SIL OFL 1.1 typography (Be Vietnam Pro) + original procedural ballpoint handwriting/stamps.

Generates front/back 1024x1360 document textures, signed F101 board variants, contextual
comparison documents (Bed 2 completed transfer, Bed 3 routine medication log), nursing alcove
records, readable Bảy envelope/letter faces, and subtle CH01-PR01 corner foreshadowing.
"""

from __future__ import annotations

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FONTS_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
DEST = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"

W, H = 1024, 1360
INK_PRINT = (22, 34, 28)
INK_SUB = (46, 56, 48)
INK_RULE = (100, 102, 86)
INK_RULE_FAINT = (138, 134, 114)
INK_PEN = (18, 44, 104)       # Classic Vietnamese blue ballpoint (Thiên Long)
INK_PENCIL = (54, 56, 50)     # Graphite pencil margin notes
INK_STAMP_RED = (142, 34, 28) # Institutional red rubber stamp
INK_STAMP_PUR = (76, 44, 108) # Secondary clerk stamp


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    name = "BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf"
    return ImageFont.truetype(str(FONTS_DIR / name), size)


def fbm_2d(w: int, h: int, octaves: tuple[int, ...], seed: int, persistence: float = 0.54) -> np.ndarray:
    r = np.random.default_rng(seed)
    acc = np.zeros((h, w), dtype=np.float32)
    amp = 1.0
    norm = 0.0
    for freq in octaves:
        gh = max(2, int(round(freq * h / max(w, h))))
        gw = max(2, int(round(freq * w / max(w, h))))
        grid = r.random((gh, gw), dtype=np.float32)
        up = np.asarray(
            Image.fromarray(grid, mode="F").resize((w, h), Image.Resampling.BICUBIC),
            dtype=np.float32,
        )
        acc += up * amp
        norm += amp
        amp *= persistence
    return np.clip(acc / max(norm, 1e-6), 0.0, 1.0)


def make_paper_base(
    w: int = W,
    h: int = H,
    base_rgb: tuple[int, int, int] = (224, 214, 186),
    seed: int = 7001,
    age: float = 0.48,
    punch_holes: bool = True,
    fold_y: float = 0.50,
    damp_corner: bool = False,
) -> Image.Image:
    """Create tactile Vietnamese wood-pulp hospital record paper with fibers, foxing, crease & punch holes."""
    macro = fbm_2d(w, h, (4, 8, 16, 32), seed=seed)
    fine = fbm_2d(w, h, (64, 128, 256), seed=seed + 17)
    fibers = fbm_2d(w, h, (16, 48, 160), seed=seed + 31)

    arr = np.empty((h, w, 3), dtype=np.float32)
    arr[..., 0] = base_rgb[0] / 255.0
    arr[..., 1] = base_rgb[1] / 255.0
    arr[..., 2] = base_rgb[2] / 255.0

    # Cellulose fiber grain + subtle blotchiness
    arr *= 0.93 + 0.09 * macro[..., None] + 0.05 * (fine[..., None] - 0.5)
    arr -= np.clip(fibers - 0.78, 0.0, 1.0)[..., None] * 0.08

    # Edge foxing / yellowing
    ex = np.linspace(-1.0, 1.0, w, dtype=np.float32)[None, :]
    ey = np.linspace(-1.0, 1.0, h, dtype=np.float32)[:, None]
    edge = np.clip((ex**2 * 0.55 + ey**2 * 0.55 - 0.25) * 1.15, 0.0, 1.0)
    fox = np.array([0.52, 0.42, 0.26], dtype=np.float32)
    arr = arr * (1.0 - edge[..., None] * age * 0.32) + fox * (edge[..., None] * age * 0.32)

    # Optional monsoon corner damp stain (bottom-right)
    if damp_corner:
        dist = np.sqrt(((ex - 0.78) * 1.2) ** 2 + ((ey - 0.82) * 1.2) ** 2)
        ring = np.clip(1.0 - dist * 1.65, 0.0, 1.0)
        rim = np.exp(-((dist - 0.52) * 18.0) ** 2) * (0.6 + 0.4 * macro)
        stain = np.array([0.46, 0.39, 0.28], dtype=np.float32)
        arr = arr * (1.0 - ring[..., None] * 0.22) + stain * (ring[..., None] * 0.22)
        arr -= rim[..., None] * 0.10

    # Realistic horizontal fold crease
    if 0.1 < fold_y < 0.9:
        yy = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
        crease_dark = np.exp(-((yy - fold_y) * 145.0) ** 2)
        crease_hi = np.exp(-((yy - (fold_y + 0.0045)) * 180.0) ** 2)
        arr -= crease_dark[..., None] * 0.065
        arr += crease_hi[..., None] * 0.025

    img = Image.fromarray(np.uint8(np.clip(arr, 0.0, 1.0) * 255.0), mode="RGB")

    # Left margin two-hole hospital chart binder punches
    if punch_holes:
        d = ImageDraw.Draw(img)
        for py in (int(h * 0.34), int(h * 0.66)):
            px = 42
            d.ellipse((px - 17, py - 17, px + 17, py + 17), fill=(150, 132, 102))
            d.ellipse((px - 12, py - 12, px + 12, py + 12), fill=(58, 54, 46))
            d.arc((px - 14, py - 14, px + 14, py + 14), 200, 350, fill=(104, 86, 62), width=2)
    return img


def handwriting_font(size: int, style: str = "lan") -> ImageFont.FreeTypeFont:
    """Authentic Vietnamese-capable handwritten fonts differentiated per character (verified 0 .notdef tofu glyphs)."""
    candidates = (
        (
            r"C:\Windows\Fonts\cambriai.ttf",
            r"C:\Windows\Fonts\SitkaVF-Italic.ttf",
            r"C:\Windows\Fonts\timesi.ttf",
        )
        if style == "bay"
        else (
            r"C:\Windows\Fonts\palai.ttf",
            r"C:\Windows\Fonts\SitkaVF-Italic.ttf",
            r"C:\Windows\Fonts\cambriai.ttf",
            r"C:\Windows\Fonts\timesi.ttf",
        )
    )
    for candidate in candidates:
        if Path(candidate).exists():
            return ImageFont.truetype(candidate, size)
    return font(size, bold=False)


def serif_font(size: int, bold: bool = False, italic: bool = False) -> ImageFont.FreeTypeFont:
    """Authentic 2005 Vietnamese newspaper serif typography (Times New Roman / Georgia)."""
    if bold and italic:
        cands = (r"C:\Windows\Fonts\timesbi.ttf", r"C:\Windows\Fonts\georgiaz.ttf")
    elif bold:
        cands = (r"C:\Windows\Fonts\timesbd.ttf", r"C:\Windows\Fonts\georgiab.ttf")
    elif italic:
        cands = (r"C:\Windows\Fonts\timesi.ttf", r"C:\Windows\Fonts\georgiai.ttf")
    else:
        cands = (r"C:\Windows\Fonts\times.ttf", r"C:\Windows\Fonts\georgia.ttf")
    for c in cands:
        if Path(c).exists():
            return ImageFont.truetype(c, size)
    return font(size, bold=bold)


def draw_vietnamese_handwriting(
    img: Image.Image,
    pos: tuple[int, int],
    text: str,
    size: int = 34,
    color: tuple[int, int, int] = (34, 52, 92),
    slant: float = -0.14,
    base_angle: float = -0.45,
    alpha: int = 224,
    seed: int = 7700,
    centered: bool = False,
    style: str = "lan",
) -> None:
    """Render authentic late-20th-century Vietnamese fountain/ballpoint pen handwriting
    with word-level organic baseline/angle variation, paper fiber ink absorption, and gentle ink bleed."""
    if not text or not text.strip():
        return
    f = handwriting_font(size, style=style)
    rng = np.random.default_rng(seed)
    words = text.split(" ")

    # Measure total width if centered
    probe = ImageDraw.Draw(Image.new("L", (4, 4), 0))
    space_w = max(8, int(probe.textlength(" ", font=f) * 1.08))
    word_widths = [int(math.ceil(probe.textlength(w, font=f))) for w in words]
    total_w = sum(word_widths) + space_w * max(0, len(words) - 1)

    cur_x = pos[0] - total_w // 2 if centered else pos[0]
    base_y = pos[1]
    pad = int(size * 0.65)

    for idx, word in enumerate(words):
        ww = word_widths[idx]
        if ww <= 0:
            cur_x += space_w
            continue
        cw = ww + pad * 2
        ch = int(size * 2.5)
        tmp = Image.new("RGBA", (cw, ch), (0, 0, 0, 0))
        dt = ImageDraw.Draw(tmp)
        # Subtle ink saturation variation per word (ballpoint / fountain pen pressure)
        word_alpha = int(np.clip(alpha + rng.integers(-18, 14), 130, 245))
        dt.text((pad, int(size * 0.45)), word, font=f, fill=(*color, word_alpha))
        w_slant = slant + float(rng.uniform(-0.03, 0.03))
        sheared = tmp.transform(
            tmp.size,
            Image.Transform.AFFINE,
            (1.0, w_slant, -w_slant * size * 0.85, 0.0, 1.0, 0.0),
            resample=Image.Resampling.BICUBIC,
        )
        ang = base_angle + float(rng.uniform(-0.75, 0.75))
        if abs(ang) > 0.05:
            sheared = sheared.rotate(ang, resample=Image.Resampling.BICUBIC, expand=False)
        # Paper-grain modulation on ink alpha (keep strokes razor-crisp — zero Gaussian pre-blur!)
        s_arr = np.asarray(sheared, dtype=np.float32)
        grain = fbm_2d(cw, ch, (8, 22), seed=seed + idx * 31)
        s_arr[..., 3] *= np.clip(0.84 + 0.24 * grain, 0.65, 1.0)
        sheared = Image.fromarray(np.uint8(np.clip(s_arr, 0, 255)), mode="RGBA")

        dy = int(round(rng.uniform(-1.8, 1.8) + math.sin(idx * 0.55) * 1.1))
        img.paste(sheared, (cur_x - pad, base_y + dy - int(size * 0.45)), sheared)
        cur_x += ww + space_w + int(rng.integers(-1, 3))


def draw_circular_postmark(
    img: Image.Image,
    center: tuple[int, int],
    radius: int,
    top_label: str,
    date_label: str,
    color: tuple[int, int, int] = (78, 74, 68),
    seed: int = 7810,
) -> None:
    """Authentic faded late-20th-century Vietnamese circular archival/postal ink stamp (radius-scaled)."""
    scale = max(0.6, radius / 80.0)
    sz = radius * 2 + int(round(32 * scale))
    st = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    ds = ImageDraw.Draw(st)
    c = (*color, 184)
    cx = cy = sz // 2
    ds.ellipse((cx - radius, cy - radius, cx + radius, cy + radius), outline=c, width=max(2, int(round(3.5 * scale))))
    inner_off = int(round(12 * scale))
    ds.ellipse((cx - radius + inner_off, cy - radius + inner_off, cx + radius - inner_off, cy + radius - inner_off), outline=c, width=max(1, int(round(1.6 * scale))))
    bar_in = int(round(16 * scale))
    bar_y1 = int(round(17 * scale))
    bar_y2 = int(round(19 * scale))
    ds.line((cx - radius + bar_in, cy - bar_y1, cx + radius - bar_in, cy - bar_y1), fill=c, width=max(2, int(round(2.2 * scale))))
    ds.line((cx - radius + bar_in, cy + bar_y2, cx + radius - bar_in, cy + bar_y2), fill=c, width=max(2, int(round(2.2 * scale))))
    ds.text((cx, cy - int(round(37 * scale))), top_label, font=font(int(round(14 * scale)), True), fill=c, anchor="mm")
    ds.text((cx, cy + int(round(1 * scale))), date_label, font=font(int(round(18 * scale)), True), fill=c, anchor="mm")
    ds.text((cx, cy + int(round(37 * scale))), "VIỆT NAM", font=font(int(round(13 * scale)), True), fill=c, anchor="mm")
    arr = np.asarray(st, dtype=np.float32)
    noise = fbm_2d(sz, sz, (10, 28, 64), seed=seed)
    arr[..., 3] *= np.clip((noise - 0.18) * 1.75, 0.18, 0.92)
    st = Image.fromarray(np.uint8(np.clip(arr, 0, 255)), mode="RGBA")
    rot = st.rotate(-14.0, resample=Image.Resampling.BICUBIC, expand=True)
    img.paste(rot, (center[0] - rot.width // 2, center[1] - rot.height // 2), rot)


def draw_vintage_envelope_sprig(img: Image.Image, ox: int, oy: int, seed: int = 7820) -> None:
    """Subtle faded vintage late-20th-century Vietnamese printed envelope botanical sprig (bottom-left)."""
    sz = 340
    sp = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    ds = ImageDraw.Draw(sp)
    stem_c = (78, 94, 72, 165)
    leaf_c = (72, 96, 70, 150)
    petal_dark = (146, 52, 46, 175)
    petal_mid = (168, 68, 58, 165)
    center_c = (94, 42, 34, 185)
    # Delicate curving stems
    ds.line([(125, 295), (145, 230), (168, 155), (195, 108)], fill=stem_c, width=4, joint="curve")
    ds.line([(145, 230), (112, 188), (94, 152)], fill=stem_c, width=3, joint="curve")
    ds.line([(162, 185), (218, 148), (244, 118)], fill=stem_c, width=3, joint="curve")
    # Small muted leaves
    for lx, ly, rx, ry in [(118, 248, 22, 11), (186, 226, 24, 11), (96, 206, 20, 10), (206, 194, 22, 11), (154, 260, 18, 9)]:
        ds.ellipse((lx - rx, ly - ry, lx + rx, ly + ry), fill=leaf_c)
    # 3 muted vintage crimson-terracotta blossoms (echoing classic late-20th-century Vietnamese floral envelopes)
    for bx, by, br in [(142, 148, 30), (228, 112, 24), (108, 198, 20)]:
        for k in range(5):
            ang = k * (2.0 * math.pi / 5.0) - 0.35
            px = bx + int(math.cos(ang) * br * 0.68)
            py = by + int(math.sin(ang) * br * 0.68)
            pr = int(br * 0.56)
            ds.ellipse((px - pr, py - pr, px + pr, py + pr), fill=petal_dark if k % 2 == 0 else petal_mid)
        ds.ellipse((bx - br // 3, by - br // 3, bx + br // 3, by + br // 3), fill=center_c)
    # Soft vintage litho fade + paper grain wear
    arr = np.asarray(sp, dtype=np.float32)
    wear = fbm_2d(sz, sz, (10, 32), seed=seed)
    arr[..., 3] *= np.clip(0.38 + 0.58 * wear, 0.15, 0.82)
    sp = Image.fromarray(np.uint8(np.clip(arr, 0, 255)), mode="RGBA").filter(ImageFilter.GaussianBlur(0.8))
    img.paste(sp, (ox, oy), sp)


def draw_handwritten(
    img: Image.Image,
    pos: tuple[int, int],
    text: str,
    size: int = 28,
    color: tuple[int, int, int] = INK_PEN,
    slant: float = -0.18,
    angle_deg: float = -0.8,
    alpha: int = 232,
) -> None:
    """Render natural slanted ballpoint/pencil Vietnamese handwritten text onto the document."""
    f = font(size, bold=False)
    tmp = Image.new("RGBA", (W, int(size * 2.4)), (0, 0, 0, 0))
    dt = ImageDraw.Draw(tmp)
    dt.text((24, int(size * 0.45)), text, font=f, fill=(*color, alpha))
    # Shear slightly to mimic cursive hand slant
    sheared = tmp.transform(
        tmp.size,
        Image.Transform.AFFINE,
        (1.0, slant, -slant * size, 0.0, 1.0, 0.0),
        resample=Image.Resampling.BICUBIC,
    )
    if abs(angle_deg) > 0.05:
        sheared = sheared.rotate(angle_deg, resample=Image.Resampling.BICUBIC, expand=False)
    img.paste(sheared, (pos[0] - 24, pos[1] - int(size * 0.45)), sheared)


def draw_checkmark(draw: ImageDraw.ImageDraw, x: int, y: int, size: int = 16, color: tuple[int, int, int] = INK_PEN) -> None:
    """Draw a hand-written blue ballpoint checkmark (since BeVietnamPro omits U+2713)."""
    pts = [
        (x, y + int(size * 0.52)),
        (x + int(size * 0.36), y + int(size * 0.88)),
        (x + size, y + int(size * 0.08)),
    ]
    draw.line(pts, fill=color, width=max(2, size // 5), joint="curve")


def draw_signature_flourish(
    draw: ImageDraw.ImageDraw,
    x: int,
    y: int,
    seed: int,
    color: tuple[int, int, int] = INK_PEN,
    scale: float = 1.0,
) -> None:
    """Draw a smooth, natural Vietnamese cursive ink signature stroke."""
    r = np.random.default_rng(seed)
    anchors = []
    cur_x, cur_y = float(x), float(y)
    for k in range(8):
        t = k / 7.0
        cur_x += (16.5 + r.uniform(-3.0, 5.0)) * scale
        wave = math.sin(t * math.pi * 3.0 + seed * 0.7) * 11.0 * scale + r.uniform(-2.5, 2.5) * scale
        if k in (2, 5):
            wave -= 12.0 * scale
        anchors.append((cur_x, cur_y + wave))
    # Smooth quadratic/Catmull-like oversampling between anchor points
    pts = []
    for i in range(len(anchors) - 1):
        p0 = anchors[max(0, i - 1)]
        p1 = anchors[i]
        p2 = anchors[i + 1]
        p3 = anchors[min(len(anchors) - 1, i + 2)]
        for s in range(6):
            u = s / 6.0
            u2, u3 = u * u, u * u * u
            px = 0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * u + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * u2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * u3)
            py = 0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * u + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * u2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * u3)
            pts.append((px, py))
    pts.append(anchors[-1])
    draw.line(pts, fill=color, width=max(2, int(round(2.8 * scale))), joint="curve")
    draw.line(
        [(x + 12 * scale, y + 18 * scale), (cur_x - 6 * scale, y + 12 * scale)],
        fill=color,
        width=max(2, int(round(2.1 * scale))),
    )


def draw_rubber_stamp(
    img: Image.Image,
    center: tuple[int, int],
    top_line: str,
    main_line: str,
    sub_line: str = "",
    color: tuple[int, int, int] = INK_STAMP_RED,
    angle_deg: float = -6.5,
    seed: int = 8001,
) -> None:
    """Apply a realistic slightly-tilted Vietnamese hospital rectangular rubber stamp with dry-ink texture."""
    sw, sh = 350, 142
    stamp = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    d = ImageDraw.Draw(stamp)
    c = (*color, 212)
    d.rectangle((6, 6, sw - 6, sh - 6), outline=c, width=5)
    d.rectangle((14, 14, sw - 14, sh - 14), outline=c, width=2)
    d.text((sw // 2, 36), top_line, font=font(18, True), fill=c, anchor="mm")
    d.text((sw // 2, 76 if sub_line else 82), main_line, font=font(27, True), fill=c, anchor="mm")
    if sub_line:
        d.text((sw // 2, 111), sub_line, font=font(17, False), fill=c, anchor="mm")

    # Dry-ink micro dropouts so stamp looks hand-pressed on paper
    arr = np.asarray(stamp, dtype=np.float32)
    noise = fbm_2d(sw, sh, (16, 48, 128), seed=seed)
    keep = np.clip((noise - 0.22) * 1.9, 0.28, 1.0)
    arr[..., 3] *= keep
    stamp = Image.fromarray(np.uint8(np.clip(arr, 0, 255)), mode="RGBA")
    rot = stamp.rotate(angle_deg, resample=Image.Resampling.BICUBIC, expand=True)
    img.paste(rot, (center[0] - rot.width // 2, center[1] - rot.height // 2), rot)


def draw_ink_smudge(img: Image.Image, center: tuple[int, int], radius: int = 44, color: tuple[int, int, int] = INK_PEN, seed: int = 8100) -> None:
    """Subtle smeared thumb/ballpoint ink blotch (Core 04 OBS101B: dấu tay mực nhòe)."""
    sz = radius * 3
    yy, xx = np.mgrid[0:sz, 0:sz].astype(np.float32)
    cx, cy = sz * 0.5, sz * 0.5
    # Slight directional shear like a thumb brushing rightward across damp ballpoint ink
    dx = ((xx - cx) * 0.85 + (yy - cy) * 0.18) / max(radius * 1.15, 1)
    dy = ((yy - cy) * 0.95 - (xx - cx) * 0.12) / max(radius * 0.58, 1)
    dist = np.sqrt(dx * dx + dy * dy)
    n = fbm_2d(sz, sz, (5, 14, 32), seed=seed)
    fine = fbm_2d(sz, sz, (24, 52), seed=seed + 19)
    # Very gentle asymmetric thumb-grain modulation (no synthetic bullseye rings)
    grain = 0.78 + 0.22 * np.sin((yy * 0.34 + xx * 0.08 + n * 7.5))
    alpha = np.clip((1.0 - dist * 0.95) * (0.35 + 0.65 * n) * (0.65 + 0.35 * fine) * grain, 0.0, 1.0) * 86.0
    arr = np.zeros((sz, sz, 4), dtype=np.uint8)
    arr[..., 0], arr[..., 1], arr[..., 2] = color
    arr[..., 3] = np.uint8(np.clip(alpha, 0, 255))
    blot = Image.fromarray(arr, mode="RGBA").filter(ImageFilter.GaussianBlur(1.4))
    img.paste(blot, (center[0] - sz // 2, center[1] - sz // 2), blot)


def draw_hospital_header(
    d: ImageDraw.ImageDraw,
    doc_code: str,
    save_ref: str,
    title: str,
    subtitle: str,
) -> int:
    """Standard An Sinh 1997-2005 administrative header returning Y coordinate below header."""
    # Outer thin border
    d.rectangle((84, 42, W - 46, H - 46), outline=INK_RULE, width=2)
    # Left hospital identity
    d.text((108, 66), "BỆNH VIỆN ĐA KHOA AN SINH", font=font(22, True), fill=INK_PRINT)
    d.text((108, 96), "KHOA NỘI TRÚ  ·  TẦNG TRỆT", font=font(18, False), fill=INK_SUB)
    d.line((108, 126, 428, 126), fill=INK_RULE, width=2)
    # Right form metadata
    d.text((W - 68, 66), f"Mẫu nội bộ: {doc_code}", font=font(19, True), fill=INK_SUB, anchor="ra")
    d.text((W - 68, 96), f"Số lưu: {save_ref}", font=font(18, False), fill=INK_SUB, anchor="ra")
    # Document title
    d.text((536, 178), title, font=font(42, True), fill=INK_PRINT, anchor="mm")
    d.text((536, 224), subtitle, font=font(22, False), fill=INK_SUB, anchor="mm")
    d.line((108, 252, W - 68, 252), fill=INK_PRINT, width=3)
    d.line((108, 259, W - 68, 259), fill=INK_RULE, width=1)
    return 282


def make_back_sheet(front_img: Image.Image, seed: int, title_note: str, lines: list[str], extra_fn=None) -> Image.Image:
    """Create reverse page with realistic faint mirrored front bleed-through & penciled/ballpoint notes."""
    back = make_paper_base(seed=seed, age=0.52, punch_holes=False, fold_y=0.50, damp_corner=False)
    # Mirror front at subtle 7% bleed-through so paper feels genuinely thin & physical
    mirrored = front_img.transpose(Image.Transpose.FLIP_LEFT_RIGHT).filter(ImageFilter.GaussianBlur(1.4))
    b_arr = np.asarray(back, dtype=np.float32)
    m_arr = np.asarray(mirrored, dtype=np.float32)
    # Dark ink bleeds slightly onto reverse face
    ink_bleed = np.clip((215.0 - m_arr) / 215.0, 0.0, 1.0)
    b_arr = np.clip(b_arr - ink_bleed * 16.0, 0.0, 255.0)
    back = Image.fromarray(np.uint8(b_arr), mode="RGB")

    # Right-side binder punches (mirror of left-margin punches!)
    d = ImageDraw.Draw(back)
    for py in (int(H * 0.34), int(H * 0.66)):
        px = W - 42
        d.ellipse((px - 17, py - 17, px + 17, py + 17), fill=(150, 132, 102))
        d.ellipse((px - 12, py - 12, px + 12, py + 12), fill=(58, 54, 46))

    d.text((88, 76), "MẶT SAU  ·  GHI CHÚ LƯU TRỮ", font=font(20, True), fill=(128, 124, 106))
    d.line((88, 108, W - 96, 108), fill=(165, 158, 134), width=1)

    if title_note:
        draw_handwritten(back, (108, 185), title_note, size=29, color=INK_PENCIL, slant=-0.16, angle_deg=-0.7)
    for idx, ln in enumerate(lines):
        draw_handwritten(back, (112, 265 + idx * 66), ln, size=26, color=INK_PENCIL, slant=-0.19, angle_deg=-0.4 + (idx % 3) * 0.25)

    if extra_fn:
        extra_fn(back, d)
    return back


def build_f101_suite() -> None:
    """Build F101 front, back, and signed A/B/C wall-clipboard overlay variants (clean diegetic — no AS-05 leak!)."""
    img = make_paper_base(seed=7101, age=0.40, punch_holes=True, fold_y=0.50)
    d = ImageDraw.Draw(img)
    y = draw_hospital_header(d, "BC-101", "101-181105", "PHIẾU BÀN GIAO CA ĐÊM", "Ngày 18/11/2005   ·   Phòng bệnh 101   ·   Mã phiếu: F101")

    # Metadata block
    d.text((110, y), "Ca bàn giao:", font=font(23, True), fill=INK_PRINT)
    draw_handwritten(img, (280, y - 2), "Đêm 17–18/11/2005 (Nội trú tầng trệt)", size=24, color=INK_PEN)
    d.text((110, y + 46), "Người trực nhận kiểm:", font=font(23, True), fill=INK_PRINT)
    draw_handwritten(img, (382, y + 44), "N. H. Minh", size=26, color=INK_PEN)
    d.text((610, y + 46), "Bàn trực:", font=font(23, True), fill=INK_PRINT)
    draw_handwritten(img, (728, y + 44), "ĐD. T. N. Lan", size=24, color=INK_PEN)

    # Structured bed handover table (Beds 1, 2, 3 ONLY — Bed 4 conspicuously absent!)
    ty = y + 112
    cols = (110, 215, 455, 725, W - 70)
    row_h = 64
    d.rectangle((cols[0], ty, cols[-1], ty + row_h * 4), outline=INK_PRINT, width=2)
    # Header fill tint
    d.rectangle((cols[0] + 2, ty + 2, cols[-1] - 2, ty + row_h), fill=(208, 200, 174))
    for cx in cols[1:-1]:
        d.line((cx, ty, cx, ty + row_h * 4), fill=INK_RULE, width=2)
    for r_idx in range(1, 4):
        d.line((cols[0], ty + r_idx * row_h, cols[-1], ty + r_idx * row_h), fill=INK_RULE, width=1)

    headers = ("Giường", "Trạng thái hồ sơ", "Ghi chú bàn giao", "Đối chiếu")
    for idx, h_txt in enumerate(headers):
        cx = (cols[idx] + cols[idx + 1]) // 2
        d.text((cx, ty + 32), h_txt, font=font(20, True), fill=INK_PRINT, anchor="mm")

    rows = (
        ("01", "Trống (đã xuất viện)", "Đã dọn giường ngày 16/11", "Đã khớp"),
        ("02", "Đã chuyển Nội B", "Phiếu 19g20 · đủ 2 chữ ký", "Đã khớp"),
        ("03", "Đã xuất viện 10g15", "Đã khóa phiếu thuốc 17/11", "Đã khớp"),
    )
    for r_i, (bed, st, note, chk) in enumerate(rows, start=1):
        ry = ty + r_i * row_h + 18
        d.text(((cols[0] + cols[1]) // 2, ry + 12), bed, font=font(23, True), fill=INK_PRINT, anchor="mm")
        draw_handwritten(img, (cols[1] + 12, ry), st, size=20, color=INK_PEN, angle_deg=-0.4)
        draw_handwritten(img, (cols[2] + 12, ry), note, size=18, color=INK_PEN, angle_deg=0.3)
        draw_checkmark(d, cols[3] + 22, ry + 2, size=18, color=INK_PEN)
        draw_handwritten(img, (cols[3] + 46, ry), chk, size=20, color=INK_PEN, angle_deg=-0.8)

    # Highlighted summary box (THE CENTRAL CLAIM BEING TESTED!)
    sy = ty + row_h * 4 + 34
    d.rectangle((110, sy, W - 70, sy + 132), outline=INK_PRINT, width=3)
    d.rectangle((116, sy + 6, W - 76, sy + 126), outline=INK_RULE, width=1)
    d.text((136, sy + 24), "TỔNG HỢP THEO BẢNG BÀN GIAO PHÒNG 101:", font=font(22, True), fill=INK_PRINT)
    d.text((136, sy + 68), "Số bệnh nhân chưa bàn giao:", font=font(25, False), fill=INK_SUB)
    draw_handwritten(img, (515, sy + 62), "0  (Không còn tồn đọng)", size=32, color=INK_PEN, angle_deg=-0.6)

    # Verification instruction & signature section
    vy = sy + 162
    d.text((110, vy), "Yêu cầu chuyên môn: Kiểm tra thực tế buồng bệnh và đối chiếu thẻ giường trước khi ký.", font=font(20, False), fill=INK_SUB)
    d.line((110, vy + 46, W - 70, vy + 46), fill=INK_RULE_FAINT, width=1)

    d.text((130, vy + 72), "XÁC NHẬN CỦA NGƯỜI TRỰC CA", font=font(21, True), fill=INK_PRINT)
    d.text((130, vy + 106), "(Ghi rõ tình trạng & ký tên)", font=font(18, False), fill=INK_SUB)
    d.line((130, vy + 225, 470, vy + 225), fill=INK_RULE, width=2)
    d.text((300, vy + 242), "N. H. Minh", font=font(22, True), fill=INK_SUB, anchor="mm")

    draw_rubber_stamp(img, (752, vy + 165), "BỆNH VIỆN AN SINH", "BÀN TRỰC NỘI TRÚ", "CA ĐÊM · 18/11/2005", INK_STAMP_RED, -5.5, seed=7102)
    d.text((110, H - 82), "Bản lưu tại bàn trực · Quy chế bàn giao buồng bệnh · Không tự hủy phiếu đã phát hành", font=font(17, False), fill=INK_SUB)

    img.save(DEST / "F101.png")

    # Back side of F101 (subtle procedural clue rewarding flip inspection!)
    back = make_back_sheet(
        img,
        seed=7103,
        title_note="Ghi chú biên lề (bút chì):",
        lines=[
            "— Kiểm đủ 3 giường cố định theo bản kê phòng 101.",
            "— Mục giường tạm cuối phòng chưa thấy phiếu chốt ở quầy.",
        ],
    )
    back.save(DEST / "F101_Back.png")

    # Dynamic signed wall-board variants (A: Affirmed, B: Unverified, C: Refuted)
    for suffix, label, stamp_main, stamp_col, note in (
        ("F101_SignedA", "Đã xác nhận: 0 tồn đọng", "ĐÃ BÀN GIAO · 0", INK_STAMP_RED, "Ký nhận theo bảng — không tồn đọng."),
        ("F101_SignedB", "Để ngỏ: Chờ kiểm tra lại", "CHỜ KIỂM TRA", INK_STAMP_PUR, "Chưa đủ căn cứ để chốt số 0."),
        ("F101_SignedC", "Bất nhất: Không xác nhận 0", "CÓ SAI LỆCH", INK_STAMP_RED, "Đối chiếu: dấu giường 4 & thẻ chưa khép."),
    ):
        v = img.copy()
        dv = ImageDraw.Draw(v)
        draw_handwritten(v, (132, vy + 144), label, size=22, color=INK_PEN, angle_deg=-0.5)
        draw_signature_flourish(dv, 185, vy + 195, seed=7110 + len(suffix), color=INK_PEN, scale=1.05)
        draw_handwritten(v, (132, vy + 266), note, size=18, color=INK_PENCIL, angle_deg=0.2)
        draw_rubber_stamp(v, (752, vy + 38), "KẾT QUẢ ĐỐI CHIẾU", stamp_main, "N. H. MINH", stamp_col, 4.5, seed=7120 + len(suffix))
        v.save(DEST / f"{suffix}.png")


def build_obs101b_bed4_card() -> None:
    """Incomplete Bed-4 handover card (OBS101B) — NO patient name, NO C01, NO Area C!"""
    img = make_paper_base(seed=7201, base_rgb=(220, 208, 176), age=0.56, punch_holes=True, fold_y=0.48, damp_corner=True)
    d = ImageDraw.Draw(img)
    y = draw_hospital_header(d, "AS-05B", "101/04-1105", "THẺ BÀN GIAO GIƯỜNG", "Thẻ treo đầu giường / hốc kê tạm   ·   Khoa Nội trú")

    # Form grid (authentic blank fields — ZERO bracketed developer stage directions!)
    fields = [
        ("Ngày lập thẻ:", "17/11/2005 (Chuyển sang ca đêm 18/11/2005)"),
        ("Phòng / Vị trí giường:", "Phòng 101   —   Giường số 4 (vị trí kê tạm cuối phòng)"),
        ("Lý do lưu tạm:", "Khám sốt tạm, theo dõi ngắn trong tối 17/11"),
        ("Tên / Mã bệnh nhân:", ""),
    ]
    cy = y + 8
    for idx, (lbl, val) in enumerate(fields):
        d.text((112, cy), lbl, font=font(22, True), fill=INK_PRINT)
        d.line((112, cy + 56, W - 72, cy + 56), fill=INK_RULE_FAINT, width=1)
        if val:
            draw_handwritten(img, (375, cy - 2), val, size=23, color=INK_PEN, angle_deg=-0.5 + idx * 0.2)
        else:
            # Subtle dotted line on genuinely unfilled patient field
            for dx in range(382, W - 92, 18):
                d.ellipse((dx, cy + 28, dx + 3, cy + 31), fill=INK_RULE)
        cy += 78

    # Status checkboxes — CHƯA BÀN GIAO circled in blue ballpoint!
    by = cy + 20
    d.rectangle((112, by, W - 72, by + 162), outline=INK_PRINT, width=2)
    d.text((134, by + 20), "TÌNH TRẠNG BÀN GIAO CA:", font=font(22, True), fill=INK_PRINT)
    d.text((150, by + 72), "[   ] Đã bàn giao xong", font=font(24, False), fill=INK_SUB)
    d.text((515, by + 72), "[   ] CHƯA BÀN GIAO", font=font(26, True), fill=INK_PRINT)
    draw_checkmark(d, 524, by + 73, size=21, color=INK_PEN)
    # Hand-drawn blue pen oval encircling CHƯA BÀN GIAO
    d.arc((494, by + 54, 888, by + 122), 0, 355, fill=INK_PEN, width=4)
    d.arc((498, by + 58, 884, by + 118), 15, 340, fill=INK_PEN, width=2)
    draw_handwritten(img, (150, by + 118), "Ghi chú trực: Kiểm tra lại vị trí chuyển trước khi chốt sổ.", size=22, color=INK_PEN, angle_deg=-0.4)

    # Signature comparison block: Sender faint rushed initials + thumb smudge; Receiver genuinely EMPTY!
    sy = by + 194
    d.rectangle((112, sy, 520, sy + 215), outline=INK_RULE, width=2)
    d.rectangle((536, sy, W - 72, sy + 215), outline=INK_RULE, width=2)
    d.text((316, sy + 26), "NGƯỜI GIAO CA", font=font(20, True), fill=INK_PRINT, anchor="mm")
    d.text((744, sy + 26), "NGƯỜI NHẬN BÀN GIAO", font=font(20, True), fill=INK_PRINT, anchor="mm")
    draw_handwritten(img, (218, sy + 96), "T. N. L.", size=28, color=INK_PEN, alpha=165)
    # Dotted blank signature guide line on receiver box (physically unsigned!)
    for dx in range(586, W - 122, 16):
        d.ellipse((dx, sy + 148, dx + 3, sy + 151), fill=INK_RULE)
    # Ink thumb smudge across lower receiver/sender divider (Core 04 OBS101B: dấu tay mực nhòe)
    draw_ink_smudge(img, (515, sy + 162), radius=52, color=INK_PEN, seed=7205)

    draw_rubber_stamp(img, (756, sy + 286), "BỆNH VIỆN AN SINH", "CHỜ XÁC NHẬN", "CHƯA KHÉP THẺ", INK_STAMP_RED, -8.0, seed=7202)
    d.text((112, H - 82), "Thẻ lưu nội bộ · Chỉ dùng đối chiếu tại buồng bệnh, không thay hồ sơ ra viện", font=font(17, False), fill=INK_SUB)
    img.save(DEST / "ObsCard.png")

    # Back of OBS101B: Clean physical pencil note with genuinely smudged water-washed second line (ZERO stage directions!)
    def draw_water_smudged_line(b_img: Image.Image, _: ImageDraw.ImageDraw) -> None:
        draw_handwritten(b_img, (112, 331), "— Đã chuyển sang khu...", size=25, color=(112, 106, 92), slant=-0.18, angle_deg=-0.3, alpha=110)
        draw_ink_smudge(b_img, (430, 345), radius=76, color=(118, 110, 88), seed=7209)
        draw_ink_smudge(b_img, (585, 355), radius=68, color=(102, 94, 76), seed=7213)

    back = make_back_sheet(
        img,
        seed=7203,
        title_note="17/11 — Giường 4 (tạm):",
        lines=[
            "— Kê tạm tối 17/11 cho ca khám sốt, chờ ký nhận ca sau.",
        ],
        extra_fn=draw_water_smudged_line,
    )
    back.save(DEST / "ObsCard_Back.png")


def build_bed2_completed_transfer() -> None:
    """Comparison Document 1 (OBS101C): Completed Bed-2 transfer record — authentic standard baseline."""
    img = make_paper_base(seed=7301, base_rgb=(226, 219, 194), age=0.35, punch_holes=True, fold_y=0.50)
    d = ImageDraw.Draw(img)
    y = draw_hospital_header(d, "AS-05B", "101/02-1105", "PHIẾU CHUYỂN GIƯỜNG", "Hồ sơ chuyển khoa nội trú   ·   Đã hoàn tất bàn giao")

    fields = [
        ("Ngày lập phiếu:", "17/11/2005   ·   Giờ chuyển: 19g20"),
        ("Phòng / Giường cũ:", "Phòng 101   —   Giường số 2"),
        ("Bệnh nhân (viết tắt):", "N. V. T.   (Khoa Nội tổng hợp — theo dõi huyết áp)"),
        ("Chuyển đến:", "Khu Nội B   —   Tầng 2, Phòng B-04"),
        ("Tình trạng bàn giao:", "ĐÃ BÀN GIAO ĐẦY ĐỦ (đồ dùng & sổ thuốc đã chuyển)"),
    ]
    cy = y + 10
    for lbl, val in fields:
        d.text((112, cy), lbl, font=font(22, True), fill=INK_PRINT)
        d.line((112, cy + 56, W - 72, cy + 56), fill=INK_RULE_FAINT, width=1)
        draw_handwritten(img, (370, cy - 2), val, size=22, color=INK_PEN, angle_deg=-0.3)
        cy += 78

    # Both signatures cleanly filled & stamped!
    sy = cy + 28
    d.rectangle((112, sy, 520, sy + 230), outline=INK_PRINT, width=2)
    d.rectangle((536, sy, W - 72, sy + 230), outline=INK_PRINT, width=2)
    d.text((316, sy + 28), "NGƯỜI GIAO (PHÒNG 101)", font=font(19, True), fill=INK_PRINT, anchor="mm")
    d.text((744, sy + 28), "NGƯỜI NHẬN (KHU B)", font=font(19, True), fill=INK_PRINT, anchor="mm")
    draw_signature_flourish(d, 200, sy + 115, seed=7310, color=INK_PEN, scale=1.05)
    draw_signature_flourish(d, 635, sy + 118, seed=7311, color=INK_PEN, scale=1.02)
    draw_handwritten(img, (210, sy + 178), "ĐD. T. N. Lan · 19g20", size=21, color=INK_PEN)
    draw_handwritten(img, (630, sy + 178), "ĐD. P. T. H. · 19g25", size=21, color=INK_PEN)

    draw_rubber_stamp(img, (750, sy + 300), "BỆNH VIỆN AN SINH", "ĐÃ BÀN GIAO", "HOÀN TẤT 17/11/2005", INK_STAMP_RED, 5.2, seed=7302)
    d.text((112, H - 82), "Mẫu chuẩn bàn giao đầy đủ: bắt buộc đủ chữ ký cả hai đầu giao – nhận và giờ tiếp nhận.", font=font(17, False), fill=INK_SUB)
    img.save(DEST / "Doc_Bed2Transfer.png")

    back = make_back_sheet(
        img,
        seed=7303,
        title_note="Ghi nhận đối chiếu sổ bàn giao (giường 2):",
        lines=[
            "— Đã đối chiếu sổ trực tầng 2 lúc 19g30 ngày 17/11.",
            "— Giường 2 đã thay ga sạch, đưa vào trạng thái sẵn sàng.",
            "— Thủ tục khép đủ chữ ký hai bên — không còn tồn đọng.",
        ],
    )
    back.save(DEST / "Doc_Bed2Transfer_Back.png")


def build_bed3_medication_log() -> None:
    """Comparison Document 2 (OBS101D): Routine Bed-3 medication & temperature chart (discharged)."""
    img = make_paper_base(seed=7401, base_rgb=(224, 217, 192), age=0.42, punch_holes=True, fold_y=0.52)
    d = ImageDraw.Draw(img)
    y = draw_hospital_header(d, "AS-09", "101/03-1105", "PHIẾU CÔNG KHAI THUỐC", "Theo dõi điều trị & nhiệt độ   ·   Phòng 101 — Giường 03")

    d.text((112, y), "Bệnh nhân:", font=font(22, True), fill=INK_PRINT)
    draw_handwritten(img, (265, y - 2), "L. T. M. (Viêm phế quản nhẹ)", size=23, color=INK_PEN)
    d.text((640, y), "Vào phòng:", font=font(22, True), fill=INK_PRINT)
    draw_handwritten(img, (780, y - 2), "15/11/2005", size=23, color=INK_PEN)

    ty = y + 66
    cols = (112, 240, 560, 745, W - 70)
    row_h = 62
    d.rectangle((cols[0], ty, cols[-1], ty + row_h * 5), outline=INK_PRINT, width=2)
    d.rectangle((cols[0] + 2, ty + 2, cols[-1] - 2, ty + row_h), fill=(210, 204, 180))
    for cx in cols[1:-1]:
        d.line((cx, ty, cx, ty + row_h * 5), fill=INK_RULE, width=1)
    for r_i in range(1, 5):
        d.line((cols[0], ty + r_i * row_h, cols[-1], ty + r_i * row_h), fill=INK_RULE, width=1)

    for idx, h_txt in enumerate(("Giờ / Ngày", "Thuốc & y lệnh", "Nhiệt độ", "Điều dưỡng")):
        d.text(((cols[idx] + cols[idx + 1]) // 2, ty + 31), h_txt, font=font(19, True), fill=INK_PRINT, anchor="mm")

    med_rows = (
        ("16/11 · 08g", "Hạ sốt + dịch truyền NaCl", "37,6 °C", "T. N. Lan"),
        ("16/11 · 20g", "Kháng sinh đường uống", "37,1 °C", "T. N. Lan"),
        ("17/11 · 08g", "Kiểm tra phổi ổn định", "36,8 °C", "P. T. H."),
        ("17/11 · 10g15", "Ký giấy xuất viện", "Ổn định", "BS. trực"),
    )
    for r_i, (tm, med, tmp, nur) in enumerate(med_rows, start=1):
        ry = ty + r_i * row_h + 18
        draw_handwritten(img, (cols[0] + 10, ry), tm, size=19, color=INK_PEN)
        draw_handwritten(img, (cols[1] + 12, ry), med, size=20, color=INK_PEN)
        draw_handwritten(img, (cols[2] + 28, ry), tmp, size=20, color=INK_PEN)
        draw_handwritten(img, (cols[3] + 16, ry), nur, size=20, color=INK_PEN)

    fy = ty + row_h * 5 + 36
    d.text((112, fy), "Trạng thái hồ sơ giường 03:", font=font(22, True), fill=INK_PRINT)
    draw_handwritten(img, (440, fy - 2), "Đã xuất viện sáng 17/11 — khóa hồ sơ thường lệ.", size=23, color=INK_PEN)
    draw_rubber_stamp(img, (750, fy + 160), "BỆNH VIỆN AN SINH", "ĐÃ KHÓA HỒ SƠ", "XUẤT VIỆN 17/11", INK_STAMP_PUR, -4.0, seed=7402)
    d.text((112, H - 82), "Phiếu công khai thuốc lưu hồ sơ điều trị nội trú · Bệnh viện Đa khoa An Sinh", font=font(17, False), fill=INK_SUB)
    img.save(DEST / "Doc_Bed3Meds.png")

    back = make_back_sheet(
        img,
        seed=7403,
        title_note="Ghi chú dọn buồng giường 03:",
        lines=[
            "— Bệnh nhân xuất viện lúc 10g15 ngày 17/11/2005.",
            "— Đã thu hồi chăn, ga và nộp lại tủ đồ vải tầng trệt.",
            "— Tủ đầu giường trống, không còn vật dụng cá nhân.",
        ],
    )
    back.save(DEST / "Doc_Bed3Meds_Back.png")


def build_nursing_alcove_and_reception_docs() -> None:
    """Optional contextual exploration documents in Staff Nursing Alcove & Reception Drawer."""
    # 1. OBS_SHIFT_LOG: Handover verification guideline + Lan's handwritten sticky note on back
    img = make_paper_base(seed=7501, base_rgb=(221, 214, 189), age=0.45, punch_holes=True, fold_y=0.50)
    d = ImageDraw.Draw(img)
    y = draw_hospital_header(d, "QC-1997", "NOI-TRU-04", "QUY CHẾ BÀN GIAO CA", "Trích hướng dẫn bàn giao buồng bệnh   ·   Khoa Nội trú")

    rules = [
        "1. Trước khi ký xác nhận số 0 (không còn tồn đọng), người trực phải",
        "   đối chiếu đồng thời thực địa buồng bệnh và thẻ theo dõi từng giường.",
        "",
        "2. Phiếu chuyển hoàn tất bắt buộc có đủ hai chữ ký (giao & nhận) và",
        "   dấu 'ĐÃ BÀN GIAO'. Thiếu một bên chữ ký được xếp loại 'CHƯA KHÉP'.",
        "",
        "3. Khi phát hiện thẻ chưa khép nhưng chưa xác minh rõ bệnh nhân đi đâu,",
        "   không được tự suy đoán nguyên nhân; ghi nhận 'CHƯA ĐỦ CĂN CỨ' hoặc",
        "   'CÓ SAI LỆCH — CẦN ĐỐI CHIẾU' và giữ lại dấu vết gốc.",
        "",
        "4. Không gạch xóa chữ ký cũ trên phiếu đã lưu; mọi điều chỉnh phải",
        "   ghi rõ lần sửa và giữ bản chụp xác nhận ban đầu.",
    ]
    for idx, line in enumerate(rules):
        d.text((112, y + 18 + idx * 44), line, font=font(22, idx in (0, 3, 6, 10)), fill=INK_PRINT)

    draw_rubber_stamp(img, (746, H - 220), "PHÒNG KẾ HOẠCH TỔNG HỢP", "LƯU HÀNH NỘI BỘ", "AN SINH · 1997–2005", INK_STAMP_RED, -3.5, seed=7502)
    img.save(DEST / "Doc_ShiftGuide.png")

    back = make_back_sheet(
        img,
        seed=7503,
        title_note="Ghi chú bàn trực (bút chì):",
        lines=[
            "Phòng 101 cuối ca nhớ kiểm lại đủ các thẻ đầu giường",
            "trước khi chốt bản tổng hợp bàn giao.",
            "                                                      — T. N. Lan",
        ],
    )
    back.save(DEST / "Doc_ShiftGuide_Back.png")

    # 2. OBS_CORRIDOR_NOTICE: Ward 101 temporary 4th bed overflow memo (DEC-V361-CH01-01: no wall-socket #4 leak in B!)
    ov = make_paper_base(seed=7511, base_rgb=(225, 216, 186), age=0.50, punch_holes=False, fold_y=0.0)
    do = ImageDraw.Draw(ov)
    yo = draw_hospital_header(do, "TB-101", "NV-11/05", "THÔNG BÁO BỐ TRÍ GIƯỜNG", "Khoa Nội trú tầng trệt   ·   Áp dụng đợt trực tháng 11/2005")
    body_ov = [
        "• Phòng 101 bố trí cố định 03 giường điều trị (vị trí 1, 2, 3).",
        "",
        "• Vị trí số 4 (hốc cuối phòng sau thanh rèm ngăn)",
        "  chỉ dùng kê giường tạm cho ca khám sốt ngắn khi phòng trên đông.",
        "",
        "• Khi thu gọn giường tạm vào kho 101, điều dưỡng phải tháo thẻ treo",
        "  và đối chiếu ký nhận đầy đủ tại bàn trực tầng trệt.",
    ]
    for idx, ln in enumerate(body_ov):
        do.text((112, yo + 36 + idx * 54), ln, font=font(24, False), fill=INK_PRINT)
    draw_handwritten(ov, (124, yo + 470), "Ghi chú thêm: Tối 17/11 có kê tạm giường 4 — sáng 18/11 đã đẩy vào kho?", size=24, color=INK_PEN, angle_deg=-0.6)
    draw_rubber_stamp(ov, (748, H - 230), "KHOA NỘI TRÚ", "BẢNG THÔNG BÁO", "TẦNG TRỆT", INK_STAMP_RED, 3.8, seed=7512)
    ov.save(DEST / "Doc_WardOverflow.png")

    # 3. OBS_RECEPTION_DRAWER: November 2005 Night Duty Roster (canon BS.TT N. H. Minh, real red strike, ZERO stage text!)
    dr = make_paper_base(seed=7521, base_rgb=(222, 213, 185), age=0.55, punch_holes=True, fold_y=0.50)
    ddr = ImageDraw.Draw(dr)
    ydr = draw_hospital_header(ddr, "PC-1105", "LT-2005", "LỊCH PHÂN CÔNG CA ĐÊM", "Tháng 11 năm 2005   ·   Tầng trệt & Khu Nội trú")
    rows_dr = (
        ("15/11/2005", "ĐD. T. N. Lan", "BS.TT N. H. Minh", "Bình thường"),
        ("16/11/2005", "ĐD. P. T. H.", "BS.TT N. H. Minh", "Bình thường"),
        ("17/11/2005", "ĐD. T. N. Lan", "BS.TT N. H. Minh", "Tăng cường ca sốt"),
        ("18/11/2005", "ĐD. T. N. Lan", "BS.TT N. H. Minh", "Tạm đình chỉ"),
    )
    cols = (110, 275, 485, 705, W - 70)
    ty = ydr + 20
    rh = 68
    ddr.rectangle((cols[0], ty, cols[-1], ty + rh * 5), outline=INK_PRINT, width=2)
    ddr.rectangle((cols[0] + 2, ty + 2, cols[-1] - 2, ty + rh), fill=(208, 200, 174))
    for cx in cols[1:-1]:
        ddr.line((cx, ty, cx, ty + rh * 5), fill=INK_RULE, width=1)
    for r_i in range(1, 5):
        ddr.line((cols[0], ty + r_i * rh, cols[-1], ty + r_i * rh), fill=INK_RULE, width=1)
    for idx, h_txt in enumerate(("Ngày trực", "Điều dưỡng trực", "Hành chính / Khóa", "Ghi chú")):
        ddr.text(((cols[idx] + cols[idx + 1]) // 2, ty + 34), h_txt, font=font(19, True), fill=INK_PRINT, anchor="mm")
    for r_i, (dt, lan, minh, note) in enumerate(rows_dr, start=1):
        ry = ty + r_i * rh + 20
        draw_handwritten(dr, (cols[0] + 10, ry), dt, size=20, color=INK_PRINT)
        draw_handwritten(dr, (cols[1] + 14, ry), lan, size=20, color=INK_PEN)
        draw_handwritten(dr, (cols[2] + 14, ry), minh, size=20, color=INK_PEN)
        draw_handwritten(dr, (cols[3] + 10, ry), note, size=18, color=INK_STAMP_RED if r_i == 4 else INK_SUB)
    # Red strike line across 18/11/2005 row
    ddr.line((cols[0] + 8, ty + 4 * rh + 34, cols[-1] - 8, ty + 4 * rh + 38), fill=INK_STAMP_RED, width=3)
    draw_handwritten(dr, (118, ty + rh * 5 + 48), "Ghi chú cũ: Mọi ca sau 18/11/2005 đã tạm đình chỉ hoạt động.", size=23, color=INK_PENCIL)
    dr.save(DEST / "Doc_DutyRoster.png")


def make_kraft_surface(
    w: int,
    h: int,
    base_rgb: tuple[int, int, int] = (176, 146, 108),
    seed: int = 7601,
    age: float = 0.65,
    damp_corner_side: str = "br",
    rib_strength: float = 0.022,
) -> tuple[np.ndarray, np.ndarray, np.ndarray, np.ndarray]:
    """Generate authentic Vietnamese waxed/waterproof recycled kraft envelope pulp:
    returns (rgb_float01, height_float01, ao_float01, smoothness_float01)."""
    macro = fbm_2d(w, h, (4, 9, 20), seed=seed)
    mid = fbm_2d(w, h, (28, 64, 128), seed=seed + 11)
    fine = fbm_2d(w, h, (96, 220), seed=seed + 23)
    # Directional recycled cellulose fiber streaks (fine smooth horizontal kraft paper machine grain)
    streak_raw = fbm_2d(max(24, w // 4), h, (24, 72, 180), seed=seed + 37)
    streaks = np.asarray(
        Image.fromarray(streak_raw, mode="F").resize((w, h), Image.Resampling.BICUBIC),
        dtype=np.float32,
    )
    # Fine isotropic recycled kraft cellulose pulp fibers & subtle aged mottling (zero blocky streaks!)
    pulp_fine = fbm_2d(w, h, (40, 110, 260), seed=seed + 53)
    flecks = np.clip((pulp_fine - 0.66) * 2.4, 0.0, 1.0)
    # Subtle fine ribbed laid kraft lines
    yy_n = np.linspace(0.0, 1.0, h, dtype=np.float32)[:, None]
    ribs = np.sin(yy_n * math.tau * 78.0) * (rib_strength * 0.35)

    arr = np.empty((h, w, 3), dtype=np.float32)
    arr[..., 0] = base_rgb[0] / 255.0
    arr[..., 1] = base_rgb[1] / 255.0
    arr[..., 2] = base_rgb[2] / 255.0

    grain_mod = 0.91 + 0.11 * macro + 0.065 * (mid - 0.5) + 0.038 * (streaks - 0.5) + 0.045 * (fine - 0.5) + ribs
    arr *= grain_mod[..., None]
    # Delicate natural unbleached wood-pulp mottling
    arr *= (1.0 - flecks[..., None] * 0.10)

    # Perimeter edge wear, handling oils & soft crease darkening
    yy_e, xx_e = np.mgrid[0:h, 0:w].astype(np.float32)
    ex = xx_e / max(1, w - 1) * 2.0 - 1.0
    ey = yy_e / max(1, h - 1) * 2.0 - 1.0
    edge_px = np.minimum(np.minimum(xx_e, w - 1 - xx_e), np.minimum(yy_e, h - 1 - yy_e))
    edge_band = np.clip(1.0 - edge_px / (min(w, h) * 0.055), 0.0, 1.0)
    corner_wear = np.clip((ex**2 * 0.52 + ey**2 * 0.52 - 0.28) * 1.15, 0.0, 1.0)
    fox = np.array([0.42, 0.31, 0.19], dtype=np.float32)
    arr = arr * (1.0 - corner_wear[..., None] * age * 0.24) + fox * (corner_wear[..., None] * age * 0.24)
    arr -= edge_band[..., None] * np.array([0.11, 0.095, 0.08], dtype=np.float32)

    height = 0.50 + (macro - 0.5) * 0.18 + (mid - 0.5) * 0.16 + (streaks - 0.5) * 0.12 + (fine - 0.5) * 0.08 + ribs * 1.2 - flecks * 0.08
    ao = np.clip(0.95 - edge_band * 0.18 - flecks * 0.10 - (0.5 - mid) * 0.08, 0.45, 1.0)
    # Dry waxed kraft has low matte roughness (~0.13-0.19 smoothness) with slight wax sheen variation
    smooth = np.clip(0.14 + macro * 0.06 + streaks * 0.04, 0.08, 0.32)

    # Consistent monsoon damp water-seepage stain (bottom-right on front, mirrored bottom-left on back!)
    if damp_corner_side in ("br", "bl"):
        cx = 0.80 if damp_corner_side == "br" else -0.80
        cy = 0.80
        dist = np.sqrt(((ex - cx) * 1.12) ** 2 + ((ey - cy) * 1.18) ** 2) + (macro - 0.5) * 0.14
        wet_zone = np.clip(1.0 - dist * 1.55, 0.0, 1.0)
        tide_ring = np.exp(-((dist - 0.56) * 20.0) ** 2) * (0.55 + 0.45 * mid)
        stain = np.array([0.36, 0.28, 0.19], dtype=np.float32)
        arr = arr * (1.0 - wet_zone[..., None] * 0.26) + stain * (wet_zone[..., None] * 0.26)
        arr -= tide_ring[..., None] * 0.11
        # Damp paper buckles subtly and gains faint humid sheen
        height += np.sin(dist * 24.0 + macro * 5.0) * wet_zone * 0.045
        smooth = np.clip(smooth + wet_zone * 0.14 + tide_ring * 0.05, 0.08, 0.46)
        ao = np.clip(ao - tide_ring * 0.08, 0.42, 1.0)

    return np.clip(arr, 0.0, 1.0), np.clip(height, 0.0, 1.0), np.clip(ao, 0.0, 1.0), np.clip(smooth, 0.0, 1.0)


def save_pbr_mask_and_normal(prefix: str, height: np.ndarray, ao: np.ndarray, smooth: np.ndarray,
                             normal_strength: float = 4.2, downscale: int = 2) -> None:
    """Save Unity CloseUpHeroPBR Mask (R=Metal, G=AO, B=0, A=Smoothness) and OpenGL tangent-space Normal."""
    nh, nw = height.shape
    tw, th = max(256, nw // downscale), max(256, nh // downscale)
    h_small = np.asarray(Image.fromarray(height, mode="F").resize((tw, th), Image.Resampling.BICUBIC), dtype=np.float32)
    ao_small = np.asarray(Image.fromarray(ao, mode="F").resize((tw, th), Image.Resampling.BICUBIC), dtype=np.float32)
    sm_small = np.asarray(Image.fromarray(smooth, mode="F").resize((tw, th), Image.Resampling.BICUBIC), dtype=np.float32)

    normal_from_height_doc(h_small, strength=normal_strength).save(DEST / f"{prefix}_Normal.png")
    mask = np.zeros((th, tw, 4), dtype=np.uint8)
    mask[..., 0] = 0
    mask[..., 1] = np.uint8(np.clip(ao_small * 255.0, 0, 255))
    mask[..., 2] = 0
    mask[..., 3] = np.uint8(np.clip(sm_small * 255.0, 0, 255))
    Image.fromarray(mask, mode="RGBA").save(DEST / f"{prefix}_Mask.png")


def draw_perforated_archive_stamp(img: Image.Image, box: tuple[int, int, int, int], seed: int = 7604) -> None:
    """Authentic perforated Vietnamese archival gummed label/stamp with scalloped teeth and contact shadow."""
    x0, y0, x1, y1 = box
    sw, sh = x1 - x0, y1 - y0
    pad = 24
    canvas = Image.new("RGBA", (sw + pad * 2, sh + pad * 2), (0, 0, 0, 0))
    mask = Image.new("L", (sw + pad * 2, sh + pad * 2), 0)
    dm = ImageDraw.Draw(mask)
    dm.rectangle((pad, pad, pad + sw, pad + sh), fill=255)
    # Scalloped postage perforations around all 4 edges
    pitch = 18
    r = 6
    for px in range(pad + 9, pad + sw - 5, pitch):
        dm.ellipse((px - r, pad - r, px + r, pad + r), fill=0)
        dm.ellipse((px - r, pad + sh - r, px + r, pad + sh + r), fill=0)
    for py in range(pad + 9, pad + sh - 5, pitch):
        dm.ellipse((pad - r, py - r, pad + r, py + r), fill=0)
        dm.ellipse((pad + sw - r, py - r, pad + sw + r, py + r), fill=0)

    # Soft paper thickness shadow on kraft envelope beneath stamp
    shadow = Image.new("RGBA", canvas.size, (32, 22, 14, 0))
    shadow.putalpha(mask.point(lambda v: int(v * 0.36)).filter(ImageFilter.GaussianBlur(4.0)))
    img.paste(shadow, (x0 - pad + 4, y0 - pad + 5), shadow)

    # Cream paper body + vintage green archival engraving inside stamp
    stamp_rgb = make_paper_base(sw + pad * 2, sh + pad * 2, base_rgb=(218, 210, 186), seed=seed, age=0.45, punch_holes=False, fold_y=0.0)
    ds = ImageDraw.Draw(stamp_rgb)
    ix0, iy0, ix1, iy1 = pad + 14, pad + 14, pad + sw - 14, pad + sh - 14
    ds.rectangle((ix0, iy0, ix1, iy1), fill=(58, 86, 62), outline=(42, 62, 46), width=3)
    ds.rectangle((ix0 + 8, iy0 + 8, ix1 - 8, iy1 - 8), outline=(212, 204, 174), width=2)
    cx = (ix0 + ix1) // 2
    ds.text((cx, iy0 + 36), "BỆNH VIỆN", font=font(17, True), fill=(214, 208, 178), anchor="mm")
    ds.text((cx, iy0 + 70), "AN SINH", font=font(28, True), fill=(236, 228, 198), anchor="mm")
    ds.line((ix0 + 20, iy0 + 102, ix1 - 20, iy0 + 102), fill=(196, 190, 162), width=2)
    ds.text((cx, iy0 + 136), "LƯU KHO", font=font(25, True), fill=(234, 226, 194), anchor="mm")
    ds.text((cx, iy0 + 174), "HỒ SƠ · 2012", font=font(18, True), fill=(216, 208, 176), anchor="mm")
    # Gentle aged ink wear across stamp engraving
    s_arr = np.asarray(stamp_rgb, dtype=np.float32)
    wear = fbm_2d(stamp_rgb.width, stamp_rgb.height, (12, 36), seed=seed + 9)
    s_arr = np.clip(s_arr * (0.88 + 0.20 * wear[..., None]), 0, 255)
    stamp_rgba = Image.fromarray(np.uint8(s_arr), mode="RGB").convert("RGBA")
    stamp_rgba.putalpha(mask)
    rot = stamp_rgba.rotate(-1.6, resample=Image.Resampling.BICUBIC, expand=False)
    img.paste(rot, (x0 - pad, y0 - pad), rot)


def draw_halftone_gate_photo(img: Image.Image, box: tuple[int, int, int, int], seed: int = 7658) -> None:
    """Authentic grainy 2005 Vietnamese B&W halftone newsprint photo of rain-soaked An Sinh gate behind tape."""
    x0, y0, x1, y1 = box
    pw, ph = x1 - x0, y1 - y0
    yy, xx = np.mgrid[0:ph, 0:pw].astype(np.float32)
    u = xx / max(1, pw - 1)
    v = yy / max(1, ph - 1)

    # Stormy overcast dawn sky gradient + distant hospital silhouette + wet iron gate bars
    n_sky = fbm_2d(pw, ph, (4, 12, 32), seed=seed)
    luma = np.clip(0.56 - v * 0.24 + (n_sky - 0.5) * 0.22, 0.08, 0.85)
    # Hospital facade silhouette in background (middle band)
    bldg = (v > 0.30) & (v < 0.72) & (u > 0.14) & (u < 0.86)
    luma = np.where(bldg, luma * 0.44 + 0.10, luma)
    # Faint lit lobby glow behind gate
    lobby_glow = np.exp(-(((u - 0.48) / 0.14) ** 2 + ((v - 0.56) / 0.12) ** 2))
    luma = np.clip(luma + lobby_glow * 0.36, 0.05, 0.92)
    # Wet courtyard reflection below
    ground = v >= 0.70
    luma = np.where(ground, 0.18 + lobby_glow * 0.28 + (n_sky - 0.5) * 0.12, luma)
    # Gate pillars left/right + iron vertical bars + top crossbar
    pillars = (u < 0.13) | (u > 0.87)
    bars = ((np.mod(u * 14.0, 1.0) < 0.18) & (v > 0.20) & (v < 0.84)) | ((np.abs(v - 0.24) < 0.025) | (np.abs(v - 0.76) < 0.025))
    luma = np.where(pillars, 0.14 + (n_sky - 0.5) * 0.08, luma)
    luma = np.where(bars & (~pillars), luma * 0.22, luma)
    # Diagonal police cordon tape across lower third
    tape = np.abs(v - (0.64 + (u - 0.5) * 0.16)) < 0.024
    tape_stripe = np.mod(u * 16.0 + v * 6.0, 1.0) > 0.48
    luma = np.where(tape, np.where(tape_stripe, 0.82, 0.24), luma)

    # Classic angled 45-deg halftone dot screen (newsprint ink on aged newsprint paper)
    ang = math.radians(38.0)
    rx = xx * math.cos(ang) - yy * math.sin(ang)
    ry = xx * math.sin(ang) + yy * math.cos(ang)
    screen = 0.5 + 0.5 * np.sin(rx * 1.12) * np.sin(ry * 1.12)
    ink = np.clip((screen - luma) * 3.2 + 0.5, 0.0, 1.0)
    grain = fbm_2d(pw, ph, (32, 96), seed=seed + 7)
    ink = np.clip(ink * (0.86 + 0.24 * grain), 0.0, 1.0)

    paper_col = np.array([194.0, 184.0, 160.0], dtype=np.float32)
    ink_col = np.array([34.0, 32.0, 28.0], dtype=np.float32)
    photo = paper_col * (1.0 - ink[..., None]) + ink_col * ink[..., None]
    photo_img = Image.fromarray(np.uint8(np.clip(photo, 0, 255)), mode="RGB")
    img.paste(photo_img, (x0, y0))
    d = ImageDraw.Draw(img)
    d.rectangle((x0, y0, x1, y1), outline=(58, 54, 46), width=3)


def draw_brass_grommet(img: Image.Image, center: tuple[int, int], outer_r: int, hole_r: int) -> None:
    """4x supersampled anti-aliased reinforced fiber ring + metallic aged brass eyelet grommet for archival key tag."""
    cx, cy = center
    wr = int(outer_r * 1.50)
    ss = 4
    sz = (wr + 8) * 2
    hi = Image.new("RGBA", (sz * ss, sz * ss), (0, 0, 0, 0))
    dh = ImageDraw.Draw(hi)
    mc = (sz * ss) // 2
    # Soft contact shadow beneath reinforcement ring
    dh.ellipse((mc - (wr + 3) * ss, mc - (wr + 1) * ss, mc + (wr + 5) * ss, mc + (wr + 6) * ss), fill=(36, 26, 16, 72))
    # Dark brown pressed-fiber reinforcing washer
    dh.ellipse((mc - wr * ss, mc - wr * ss, mc + wr * ss, mc + wr * ss), fill=(116, 86, 54, 255), outline=(70, 50, 32, 255), width=3 * ss)
    # Aged brass metal grommet collar with realistic upper-left metallic catchlight & lower-right bevel shadow
    dh.ellipse((mc - outer_r * ss, mc - outer_r * ss, mc + outer_r * ss, mc + outer_r * ss), fill=(154, 124, 66, 255), outline=(74, 56, 28, 255), width=3 * ss)
    in_r = outer_r - 5
    dh.arc((mc - in_r * ss, mc - in_r * ss, mc + in_r * ss, mc + in_r * ss), 205, 345, fill=(224, 198, 128, 255), width=5 * ss)
    dh.arc((mc - in_r * ss, mc - in_r * ss, mc + in_r * ss, mc + in_r * ss), 20, 165, fill=(88, 68, 34, 255), width=4 * ss)
    # Inner punched shadow hole
    dh.ellipse((mc - hole_r * ss, mc - hole_r * ss, mc + hole_r * ss, mc + hole_r * ss), fill=(26, 22, 18, 255), outline=(54, 42, 24, 255), width=3 * ss)
    lo = hi.resize((sz, sz), Image.Resampling.LANCZOS)
    img.paste(lo, (cx - sz // 2, cy - sz // 2), lo)


def build_bay_envelope_and_letter() -> None:
    """AAA Real-Life 2012 Vietnamese Waterproof Archival Kraft Envelope (Front, Back, Flap Outer/Inner + PBR Normal/Mask)."""
    # ------------------------------------------------------------------
    # 1A. ENVELOPE FRONT FACE (2048 x 1320) + _Normal + _Mask
    #     Authentic real-world Vietnamese brown kraft document envelope (túi đựng hồ sơ giấy xi măng chống ẩm)
    #     hand-delivered by Uncle Bảy into the gate mailbox — ZERO postage stamps, ZERO fake postmarks!
    #     Only subtle commercial kraft dotted guide lines + Uncle Bảy's hurried dark ballpoint handwriting,
    #     handling creases, and monsoon damp tide-marks!
    # ------------------------------------------------------------------
    ew, eh = 2048, 1320
    e_rgb, e_h, e_ao, e_sm = make_kraft_surface(ew, eh, base_rgb=(174, 143, 105), seed=7601, age=0.70, damp_corner_side="br")
    # Subtle soft internal bulge shading + gentle diagonal handling creases (envelope has been carried in rain!)
    yy_e, xx_e = np.mgrid[0:eh, 0:ew].astype(np.float32)
    u = xx_e / max(1, ew - 1)
    v = yy_e / max(1, eh - 1)
    bulge = np.exp(-(((u - 0.52) / 0.42) ** 2 + ((v - 0.50) / 0.38) ** 2))
    # Faint diagonal thumb-handling crease across upper-right & lower-left corner wear
    crease_ur = np.exp(-((((u - 0.78) * 0.72 + (v - 0.18) * 0.69) * 32.0) ** 2)) * np.clip(1.0 - np.hypot(u - 0.80, v - 0.18) * 3.8, 0.0, 1.0)
    e_rgb -= crease_ur[..., None] * 0.055
    e_h = np.clip(e_h + bulge * 0.08 - crease_ur * 0.12, 0.0, 1.0)
    # Subtle wear & faint dark pressure impression near bottom-left where the steel paperclip clamps Uncle Bảy's note
    clip_shade = np.exp(-(((u - 0.23) / 0.16) ** 2 + ((v - 0.73) / 0.15) ** 2))
    e_rgb *= (1.0 - clip_shade[..., None] * 0.045)
    e_ao = np.clip(e_ao - clip_shade * 0.08 - crease_ur * 0.10, 0.40, 1.0)

    env = Image.fromarray(np.uint8(np.clip(e_rgb * 255.0, 0, 255)), mode="RGB")
    de = ImageDraw.Draw(env)

    # Minimal authentic commercial Vietnamese kraft document envelope pre-print:
    # just faint thin dotted writing lines in dark sepia-gray (no postage stamp, no post office cancellation!)
    dot_col = (104, 88, 68)
    ink_bay = (22, 34, 62)

    def draw_dotted_line(x0: int, x1: int, y_line: int) -> None:
        for dx in range(x0, x1, 14):
            de.ellipse((dx, y_line - 1, dx + 4, y_line + 2), fill=dot_col)

    # Top-left: hurried handwritten sender by Uncle Bảy (ordinary blue-black Thiên Long ballpoint pen)
    de.text((134, 186), "Người gửi:", font=font(24, False), fill=(86, 72, 54))
    draw_dotted_line(268, 860, 218)
    draw_dotted_line(134, 860, 294)
    draw_dotted_line(134, 860, 370)
    draw_vietnamese_handwriting(env, (278, 162), "Ông Bảy (Bảo vệ)", size=46, color=ink_bay, slant=-0.10, base_angle=-0.35, alpha=228, seed=7610, style="bay")
    draw_vietnamese_handwriting(env, (152, 238), "Chốt cổng phụ — BV An Sinh", size=42, color=ink_bay, slant=-0.09, base_angle=-0.2, alpha=216, seed=7611, style="bay")
    draw_vietnamese_handwriting(env, (154, 314), "Đêm 17/11/2012", size=40, color=(36, 48, 74), slant=-0.09, base_angle=0.15, alpha=208, seed=7612, style="bay")

    # Center-right: clear deliberate handwritten recipient address (positioned right of x=900 so clipped note at bottom-left never overlaps!)
    de.text((906, 610), "Kính gửi:", font=font(28, False), fill=(82, 68, 50))
    draw_dotted_line(1044, 1900, 648)
    draw_dotted_line(906, 1900, 760)
    draw_dotted_line(906, 1900, 872)
    draw_vietnamese_handwriting(env, (1062, 580), "Anh Nguyễn Hoàng Minh", size=58, color=(18, 32, 64), slant=-0.11, base_angle=-0.4, alpha=236, seed=7615, style="bay")
    draw_vietnamese_handwriting(env, (928, 694), "Để lại tại hộp thư cổng phụ", size=45, color=(26, 40, 72), slant=-0.10, base_angle=-0.15, alpha=222, seed=7616, style="bay")
    draw_vietnamese_handwriting(env, (932, 808), "(Giấy tờ cũ năm 2005 — giữ khô)", size=42, color=(34, 46, 72), slant=-0.09, base_angle=0.1, alpha=212, seed=7617, style="bay")

    # Subtle small commercial envelope size spec in very faint gray ink near bottom-right corner
    de.text((1896, 1214), "C5 · 162×229 mm", font=font(19, False), fill=(112, 96, 74), anchor="ra")

    env.save(DEST / "Doc_BayEnvelopeFront.png")
    save_pbr_mask_and_normal("Doc_BayEnvelopeFront", e_h, e_ao, e_sm, normal_strength=4.6, downscale=2)

    # ------------------------------------------------------------------
    # 1B. ENVELOPE BACK FACE (2048 x 1320) + _Normal + _Mask
    #     True real-world back construction: diagonal folded side-wings + overlapping bottom trapezoid
    #     with glued seam shadows, subtle amber animal-glue sheen along seam, & string-clasp wear ring!
    # ------------------------------------------------------------------
    b_rgb, b_h, b_ao, b_sm = make_kraft_surface(ew, eh, base_rgb=(172, 142, 104), seed=7671, age=0.70, damp_corner_side="bl")

    # Construct authentic overlapping envelope back panel seam geometry in pixel space!
    # In image coords: y=0 is TOP (mouth opening), y=eh is BOTTOM fold.
    # Side wings fold inward to x=0.14..0.86; bottom trapezoid panel folds UP from y=eh to y=0.22*eh, tapering inward!
    # Bottom panel boundary: top horizontal edge at v=0.23 for u in [0.16, 0.84], diagonal side edges down to (0.02, 0.96) and (0.98, 0.96)
    diag_l = 0.23 + np.maximum(0.0, (0.16 - u) / 0.14) * 0.74
    diag_r = 0.23 + np.maximum(0.0, (u - 0.84) / 0.14) * 0.74
    bot_edge_v = np.maximum(0.23, np.maximum(diag_l, diag_r))
    in_bottom_flap = v >= bot_edge_v

    # Side wing seams visible in upper corners above bottom flap
    left_wing_edge = u <= (0.155 - np.clip(v, 0.0, 0.30) * 0.08)
    right_wing_edge = u >= (0.845 + np.clip(v, 0.0, 0.30) * 0.08)

    # Signed distance to bottom flap overlap seam (for crisp paper step shadow + glue sheen + normal ridge!)
    dist_seam = v - bot_edge_v
    seam_shadow = np.exp(-((dist_seam + 0.006) * 95.0) ** 2) * (dist_seam < 0.004)
    seam_highlight = np.exp(-((dist_seam - 0.003) * 160.0) ** 2) * (dist_seam >= 0.0)
    glue_sheen = np.exp(-((dist_seam + 0.004) * 55.0) ** 2) * (dist_seam < 0.002)

    # Slight tone difference between side flaps and bottom overlapping panel (realistic multi-layer kraft!)
    b_rgb = np.where(in_bottom_flap[..., None], b_rgb * 1.015, b_rgb * 0.955)
    b_rgb = np.where((left_wing_edge | right_wing_edge)[..., None] & (~in_bottom_flap[..., None]), b_rgb * 0.985, b_rgb)
    # Dark contact shadow along overlap seam + tiny sunlit bevel lip
    b_rgb -= seam_shadow[..., None] * np.array([0.16, 0.14, 0.12], dtype=np.float32)
    b_rgb += seam_highlight[..., None] * np.array([0.045, 0.040, 0.030], dtype=np.float32)
    # Subtle glossy dried glue trace along glued overlap
    b_rgb -= glue_sheen[..., None] * np.array([0.04, 0.045, 0.055], dtype=np.float32)
    b_h += in_bottom_flap.astype(np.float32) * 0.14 + seam_highlight * 0.04
    b_ao = np.clip(b_ao - seam_shadow * 0.34, 0.32, 1.0)
    b_sm = np.clip(b_sm + glue_sheen * 0.24, 0.08, 0.56)

    # Darkened string-rub ring around lower red clasp button at (u=0.50, v=0.53)
    btn_dist = np.sqrt(((u - 0.50) * (ew / eh)) ** 2 + (v - 0.53) ** 2)
    rub_ring = np.exp(-((btn_dist - 0.072) * 26.0) ** 2)
    btn_shadow = np.exp(-((btn_dist) * 18.0) ** 2)
    b_rgb -= (rub_ring * 0.065 + btn_shadow * 0.09)[..., None]
    b_ao = np.clip(b_ao - btn_shadow * 0.28 - rub_ring * 0.10, 0.30, 1.0)
    # Subtle darkened crease shadow right along top mouth edge (v < 0.05) where flap folds over
    top_mouth = np.clip(1.0 - v / 0.045, 0.0, 1.0)
    b_rgb -= top_mouth[..., None] * 0.09
    b_ao = np.clip(b_ao - top_mouth * 0.20, 0.30, 1.0)

    back_env = Image.fromarray(np.uint8(np.clip(b_rgb * 255.0, 0, 255)), mode="RGB")
    db = ImageDraw.Draw(back_env)
    # Subtle understated commercial kraft envelope factory spec near very bottom fold (like real Vietnamese VPP envelopes)
    db.text((ew // 2, eh - 68), "Giấy Kraft chống ẩm · C5 (162 × 229 mm)", font=font(18, False), fill=(110, 92, 70), anchor="mm")
    back_env.save(DEST / "Doc_BayEnvelopeBack.png")
    save_pbr_mask_and_normal("Doc_BayEnvelopeBack", b_h, b_ao, b_sm, normal_strength=5.0, downscale=2)

    # ------------------------------------------------------------------
    # 1C. ENVELOPE FLAP OUTER & INNER (2048 x 768) + _Normal + _Mask
    #     Outer flap: creased hinge line + red-button wear ring.
    #     Inner flap: lighter unbleached kraft + translucent glossy dried mucilage adhesive strip!
    # ------------------------------------------------------------------
    fw, fh = 2048, 768
    fo_rgb, fo_h, fo_ao, fo_sm = make_kraft_surface(fw, fh, base_rgb=(174, 144, 106), seed=7681, age=0.66, damp_corner_side="none")
    yy_f, xx_f = np.mgrid[0:fh, 0:fw].astype(np.float32)
    uf = xx_f / max(1, fw - 1)
    vf = yy_f / max(1, fh - 1)  # 0=hinge top, 1=flap tip bottom
    hinge_crease = np.exp(-((vf - 0.05) * 42.0) ** 2)
    fo_rgb -= hinge_crease[..., None] * 0.085
    fo_h -= hinge_crease * 0.14
    fo_ao = np.clip(fo_ao - hinge_crease * 0.20, 0.35, 1.0)
    # Button wear halo near flap tip (u=0.50, v=0.72)
    fbtn_d = np.sqrt(((uf - 0.50) * (fw / fh)) ** 2 + (vf - 0.72) ** 2)
    fbtn_sh = np.exp(-(fbtn_d * 11.5) ** 2)
    fo_rgb -= fbtn_sh[..., None] * 0.085
    fo_ao = np.clip(fo_ao - fbtn_sh * 0.24, 0.35, 1.0)
    Image.fromarray(np.uint8(np.clip(fo_rgb * 255.0, 0, 255)), mode="RGB").save(DEST / "Doc_BayEnvelopeFlap.png")
    save_pbr_mask_and_normal("Doc_BayEnvelopeFlap", fo_h, fo_ao, fo_sm, normal_strength=4.5, downscale=2)

    # Inner flap underside: slightly paler dry raw kraft + dried amber mucilage gum band near tip edge (v in 0.72..0.93)
    fi_rgb, fi_h, fi_ao, fi_sm = make_kraft_surface(fw, fh, base_rgb=(194, 168, 130), seed=7685, age=0.48, damp_corner_side="none", rib_strength=0.012)
    gum_noise = fbm_2d(fw, fh, (16, 48), seed=7689)
    gum_band = np.clip(1.0 - np.abs(vf - 0.82) / 0.12, 0.0, 1.0) * np.clip(1.0 - np.abs(uf - 0.5) / 0.42, 0.0, 1.0)
    gum_band = np.clip(gum_band * 2.6 * (0.75 + 0.5 * gum_noise), 0.0, 1.0)
    gum_tint = np.array([0.66, 0.52, 0.30], dtype=np.float32)
    fi_rgb = fi_rgb * (1.0 - gum_band[..., None] * 0.36) + gum_tint * (gum_band[..., None] * 0.36)
    # Dried envelope mucilage catches subtle glossy specular sheen under raking light!
    fi_sm = np.clip(fi_sm + gum_band * 0.48, 0.10, 0.68)
    fi_h += gum_band * 0.045 - hinge_crease * 0.12
    Image.fromarray(np.uint8(np.clip(fi_rgb * 255.0, 0, 255)), mode="RGB").save(DEST / "Doc_BayEnvelopeFlapInner.png")
    save_pbr_mask_and_normal("Doc_BayEnvelopeFlapInner", fi_h, fi_ao, fi_sm, normal_strength=4.0, downscale=2)

    # 2. Legacy combined sheet (cleaned to 100% canon dates — preserved for backwards references)
    lt = make_paper_base(seed=7611, base_rgb=(218, 206, 174), age=0.68, punch_holes=False, fold_y=0.52, damp_corner=True)
    dl = ImageDraw.Draw(lt)
    dl.rectangle((54, 48, W - 54, 620), outline=(136, 122, 92), width=2)
    dl.text((84, 72), "THƯ GỬI NGUYỄN HOÀNG MINH", font=font(20, True), fill=INK_SUB)
    lan_lines = [
        "Anh Minh,",
        "",
        "Em cần nói với anh một chuyện ở bệnh viện.",
        "Anh có thể đến gặp em sau ca trực không?",
        "Em không muốn để chuyện này qua thêm một ngày nữa.",
        "",
        "                                                              — Lan",
    ]
    for i, ln in enumerate(lan_lines):
        draw_handwritten(lt, (104, 148 + i * 58), ln, size=29, color=(38, 62, 108), slant=-0.20, angle_deg=-0.6, alpha=210)

    dl.rectangle((54, 668, W - 54, H - 56), outline=INK_PRINT, width=3)
    dl.text((84, 696), "GIẤY NHẮN · ĐÊM 17/11/2012", font=font(22, True), fill=INK_PRINT)
    draw_handwritten(lt, (96, 756), "Nếu chưa thấy tôi, vào quầy trực chờ. — Bảy", size=28, color=(26, 28, 30), slant=-0.10, angle_deg=0.4)
    draw_handwritten(lt, (96, 816), "Chìa cổng phụ buộc ngoài bì; chìa cũ khu C đã thay khóa.", size=24, color=(38, 40, 42), slant=-0.10)
    dl.line((84, 892, W - 84, 892), fill=INK_RULE, width=2)
    dl.text((84, 916), "TIN BÁO 19/11/2005:", font=font(21, True), fill=INK_SUB)
    dl.text((96, 962), "Vụ cháy rạng sáng 18/11/2005 tại Bệnh viện từ thiện An Sinh", font=font(22, False), fill=INK_SUB)
    dl.text((96, 1002), "xuất phát từ chập điện khu kỹ thuật lan sang khu lưu bệnh tạm thời,", font=font(22, False), fill=INK_SUB)
    dl.text((96, 1042), "làm 13 người tử vong, trong đó có một nữ điều dưỡng trực đêm.", font=font(22, False), fill=INK_SUB)
    draw_ink_smudge(lt, (780, 1185), radius=76, color=(94, 82, 62), seed=7619)
    lt.save(DEST / "Doc_BayLetter.png")

    back = make_back_sheet(
        lt,
        seed=7613,
        title_note="Ghi chú kiểm kê (Bảy):",
        lines=[
            "• Chìa đồng sáng: cổng phụ chốt gác đêm.",
            "• Chìa sắt cũ: cửa sau khu C (ổ khóa đã thay từ 2006).",
        ],
    )
    back.save(DEST / "Doc_BayLetter_Back.png")


def build_ch01_rebirth3_e10a_parts() -> None:
    """Core v3.6.2 (DEC-V36-CH01-01) High-Craft E10a Physical Artifacts (Front + Back + Crease Normal Maps):
    1) Uncle Bảy's folded ruled notepad slip (Doc_BayNote + _Back + _Normal)
    2) Lan's quarter-folded 2005 letter (Doc_LanLetter2005 + _Back + _Normal)
    3) 19/11/2005 2-column torn newsprint clipping with halftone photo (Doc_Newspaper2005 + _Back + _Normal)
    4) Wing-C oxidized key manila warehouse tag with brass grommet (Doc_KeyCTag + _Back + _Normal)
    100% verbatim canon — ZERO spoilers, ZERO artist notes, ZERO PC keybinds!"""

    # ==================================================================
    # 1. EXTERNAL NOTE FROM UNCLE BẢY (1536 x 1140 — Front + Back + Normal)
    #    Authentic Vietnamese ruled tear-off pad paper (pale cyan lines + crimson left margin + center fold!)
    # ==================================================================
    nw, nh = 1536, 1140
    note = make_paper_base(nw, nh, base_rgb=(232, 224, 202), seed=7631, age=0.42, punch_holes=False, fold_y=0.50, damp_corner=True)
    n_arr = np.asarray(note, dtype=np.float32) / 255.0
    yy_n, xx_n = np.mgrid[0:nh, 0:nw].astype(np.float32)
    # Subtle fibrous tear-off deckle darkening along the top edge (torn from a pad!)
    top_tear_wave = 18.0 + 9.0 * np.sin(xx_n * 0.028) + 5.0 * np.cos(xx_n * 0.087)
    top_edge_fade = np.clip(1.0 - np.maximum(0.0, yy_n - top_tear_wave * 0.35) / 38.0, 0.0, 1.0)
    n_arr -= top_edge_fade[..., None] * 0.075
    note = Image.fromarray(np.uint8(np.clip(n_arr * 255.0, 0, 255)), mode="RGB")

    dn = ImageDraw.Draw(note)
    # Authentic Vietnamese notebook pale-cyan ruling & faint pink left vertical margin line
    dn.line((118, 42, 118, nh - 36), fill=(198, 146, 146), width=2)
    dn.line((124, 42, 124, nh - 36), fill=(214, 174, 172), width=1)
    for gy in range(202, nh - 84, 92):
        dn.line((54, gy, nw - 54, gy), fill=(168, 184, 194), width=2)

    ink_bay_note = (22, 34, 62)
    draw_vietnamese_handwriting(note, (nw // 2 + 24, 94), "Cổng phụ An Sinh, đêm 17-11-2012", size=40, color=(48, 54, 66), slant=-0.08, base_angle=-0.25, alpha=216, seed=7630, centered=True, style="bay")
    draw_vietnamese_handwriting(note, (154, 214), "Minh à,", size=54, color=ink_bay_note, slant=-0.10, base_angle=-0.35, alpha=232, seed=7631, style="bay")
    draw_vietnamese_handwriting(note, (154, 316), "Nếu chưa thấy tôi, vào quầy trực chờ.", size=56, color=(18, 28, 54), slant=-0.10, base_angle=-0.2, alpha=238, seed=7632, style="bay")
    draw_vietnamese_handwriting(note, (154, 474), "Chìa cổng phụ tôi buộc sẵn bên ngoài bì chống ẩm.", size=42, color=(28, 38, 62), slant=-0.09, base_angle=0.1, alpha=224, seed=7633, style="bay")
    draw_vietnamese_handwriting(note, (154, 576), "Thư cũ của cô Lan và giấy tờ liên quan nằm bên trong.", size=42, color=(28, 38, 62), slant=-0.09, base_angle=-0.15, alpha=224, seed=7634, style="bay")
    draw_vietnamese_handwriting(note, (1086, 774), "Chú Bảy", size=56, color=ink_bay_note, slant=-0.12, base_angle=-0.7, alpha=232, seed=7635, centered=True, style="bay")
    draw_signature_flourish(dn, 1004, 868, seed=7632, color=(28, 40, 68), scale=1.28)
    note.save(DEST / "Doc_BayNote.png")

    # Back of Uncle Bảy's note: real thin notepad reverse with mirrored margin rule & subtle ink bleed-through!
    note_back = make_paper_base(nw, nh, base_rgb=(228, 220, 198), seed=7636, age=0.44, punch_holes=False, fold_y=0.50, damp_corner=False)
    mirrored_note = note.transpose(Image.Transpose.FLIP_LEFT_RIGHT).filter(ImageFilter.GaussianBlur(1.8))
    nb_arr = np.asarray(note_back, dtype=np.float32)
    mn_arr = np.asarray(mirrored_note, dtype=np.float32)
    nb_arr = np.clip(nb_arr - np.clip((214.0 - mn_arr) / 214.0, 0.0, 1.0) * 16.0, 0.0, 255.0)
    # Mirror the damp raindrop stain on bottom-left of reverse side for physical continuity!
    ex_n = np.linspace(-1.0, 1.0, nw, dtype=np.float32)[None, :]
    ey_n = np.linspace(-1.0, 1.0, nh, dtype=np.float32)[:, None]
    d_n = np.sqrt(((ex_n + 0.78) * 1.2) ** 2 + ((ey_n - 0.82) * 1.2) ** 2)
    ring_n = np.clip(1.0 - d_n * 1.65, 0.0, 1.0)
    nb_arr = nb_arr * (1.0 - ring_n[..., None] * 0.20) + np.array([116.0, 100.0, 74.0], dtype=np.float32) * (ring_n[..., None] * 0.20)
    note_back = Image.fromarray(np.uint8(np.clip(nb_arr, 0, 255)), mode="RGB")
    dnb = ImageDraw.Draw(note_back)
    dnb.line((nw - 118, 42, nw - 118, nh - 36), fill=(214, 184, 180), width=1)
    for gy in range(202, nh - 84, 92):
        dnb.line((54, gy, nw - 54, gy), fill=(196, 202, 200), width=1)
    note_back.save(DEST / "Doc_BayNote_Back.png")

    # Crease & cellulose fiber normal map for BayNote (horizontal center fold at v=0.50!)
    nf_h = 0.50 + (fbm_2d(nw // 2, nh // 2, (24, 64, 160), seed=7638) - 0.5) * 0.14
    yv_n = np.linspace(0.0, 1.0, nh // 2, dtype=np.float32)[:, None]
    nf_h -= np.exp(-((yv_n - 0.50) * 90.0) ** 2) * 0.28
    nf_h += np.exp(-((yv_n - 0.508) * 115.0) ** 2) * 0.10
    normal_from_height_doc(np.clip(nf_h, 0.0, 1.0), strength=5.8).save(DEST / "Doc_BayNote_Normal.png")

    # ==================================================================
    # 2. LAN'S 2005 HANDWRITTEN LETTER (1536 x 2048 — Front + Back + Quarter-Fold Normal)
    #    100% verbatim Core 07 Evidence Specs!14 text — quarter-folded cream stationery aged 7 years!
    # ==================================================================
    lw, lh = 1536, 2048
    lan = make_paper_base(lw, lh, base_rgb=(224, 214, 190), seed=7641, age=0.68, punch_holes=False, fold_y=0.50, damp_corner=True)
    l_arr = np.asarray(lan, dtype=np.float32) / 255.0
    xx_l = np.linspace(0.0, 1.0, lw, dtype=np.float32)[None, :]
    yy_l = np.linspace(0.0, 1.0, lh, dtype=np.float32)[:, None]
    # Pronounced authentic quarter-fold creases (vertical at x=0.50, horizontal at y=0.50) matching 3D unfold hinges!
    v_dark = np.exp(-((xx_l - 0.50) * 125.0) ** 2)
    v_hi = np.exp(-((xx_l - 0.505) * 165.0) ** 2)
    h_dark = np.exp(-((yy_l - 0.50) * 125.0) ** 2)
    h_hi = np.exp(-((yy_l - 0.505) * 165.0) ** 2)
    l_arr -= (v_dark * 0.062 + h_dark * 0.036)[..., None]
    l_arr += (v_hi * 0.024 + h_hi * 0.018)[..., None]
    # Subtle 7-year storage foxing slightly stronger along outer folded quadrant edges
    edge_fox = np.clip((np.abs(xx_l - 0.5) * 2.0) ** 3 * 0.06 + (np.abs(yy_l - 0.5) * 2.0) ** 3 * 0.06, 0.0, 0.12)
    l_arr -= edge_fox[..., None] * np.array([0.45, 0.62, 0.92], dtype=np.float32)
    lan = Image.fromarray(np.uint8(np.clip(l_arr * 255.0, 0, 255)), mode="RGB")

    dl = ImageDraw.Draw(lan)
    for gy in range(324, lh - 220, 102):
        dl.line((112, gy, lw - 112, gy), fill=(192, 186, 168), width=2)

    ink_lan = (30, 50, 96)
    draw_vietnamese_handwriting(lan, (lw // 2, 178), "An Sinh, ngày 17 tháng 11 năm 2005", size=50, color=ink_lan, slant=-0.16, base_angle=-0.4, alpha=216, seed=7640, centered=True, style="lan")
    dl.line((682, 242, 732, 240), fill=ink_lan, width=3)
    dl.line((878, 240, 924, 239), fill=ink_lan, width=3)
    draw_vietnamese_handwriting(lan, (lw // 2, 294), "Anh Minh,", size=60, color=(24, 44, 92), slant=-0.17, base_angle=-0.5, alpha=228, seed=7641, centered=True, style="lan")

    lan_paragraphs = [
        (244, 462, "Em cần nói với anh một chuyện ở bệnh viện."),
        (174, 594, "Anh có thể đến gặp em sau ca trực không?"),
        (174, 726, "Em không muốn để chuyện này qua thêm một ngày nữa."),
    ]
    for idx, (lx, ly, line_txt) in enumerate(lan_paragraphs):
        draw_vietnamese_handwriting(
            lan,
            (lx, ly),
            line_txt,
            size=56,
            color=ink_lan,
            slant=-0.17,
            base_angle=-0.35 + (idx % 2) * 0.25,
            alpha=222,
            seed=7642 + idx * 17,
            centered=False,
            style="lan",
        )

    draw_vietnamese_handwriting(lan, (972, 1044), "Em", size=56, color=ink_lan, slant=-0.18, base_angle=-0.6, alpha=218, seed=7650, centered=True, style="lan")
    draw_vietnamese_handwriting(lan, (982, 1152), "Lan", size=76, color=(22, 42, 88), slant=-0.19, base_angle=-1.0, alpha=232, seed=7651, centered=True, style="lan")
    draw_ink_smudge(lan, (1186, 1388), radius=54, color=(52, 70, 106), seed=7644)
    lan.save(DEST / "Doc_LanLetter2005.png")

    # Back of Lan's letter: subtle ink bleed-through + matching quarter folds + Uncle Bảy's graphite pencil note
    lan_back = make_paper_base(lw, lh, base_rgb=(222, 212, 188), seed=7645, age=0.68, punch_holes=False, fold_y=0.50, damp_corner=False)
    mirrored_lan = lan.transpose(Image.Transpose.FLIP_LEFT_RIGHT).filter(ImageFilter.GaussianBlur(2.0))
    lb_arr = np.asarray(lan_back, dtype=np.float32)
    ml_arr = np.asarray(mirrored_lan, dtype=np.float32)
    lb_arr = np.clip(lb_arr - np.clip((210.0 - ml_arr) / 210.0, 0.0, 1.0) * 16.0, 0.0, 255.0)
    # Matching vertical fold + mirrored damp corner on bottom-left
    lb_arr -= (v_dark * 12.0)[..., None]
    ex_l = np.linspace(-1.0, 1.0, lw, dtype=np.float32)[None, :]
    ey_l = np.linspace(-1.0, 1.0, lh, dtype=np.float32)[:, None]
    d_l = np.sqrt(((ex_l + 0.78) * 1.2) ** 2 + ((ey_l - 0.82) * 1.2) ** 2)
    ring_l = np.clip(1.0 - d_l * 1.65, 0.0, 1.0)
    lb_arr = lb_arr * (1.0 - ring_l[..., None] * 0.22) + np.array([116.0, 98.0, 70.0], dtype=np.float32) * (ring_l[..., None] * 0.22)
    lan_back = Image.fromarray(np.uint8(np.clip(lb_arr, 0, 255)), mode="RGB")
    draw_vietnamese_handwriting(lan_back, (196, 1480), "Tìm thấy kẹp sau ngăn kéo tủ lưu trữ khi dọn kho.", size=40, color=INK_PENCIL, slant=-0.10, base_angle=-0.4, alpha=192, seed=7646, style="bay")
    draw_vietnamese_handwriting(lan_back, (1014, 1582), "16-11-2012 — Bảy", size=39, color=INK_PENCIL, slant=-0.10, base_angle=-0.25, alpha=186, seed=7647, centered=True, style="bay")
    lan_back.save(DEST / "Doc_LanLetter2005_Back.png")

    # Quarter-fold & rag-fiber normal map for Lan's letter (aligned with 3D unfold hinges!)
    lf_h = 0.50 + (fbm_2d(lw // 2, lh // 2, (20, 56, 150), seed=7648) - 0.5) * 0.14
    xv_l = np.linspace(0.0, 1.0, lw // 2, dtype=np.float32)[None, :]
    yv_l = np.linspace(0.0, 1.0, lh // 2, dtype=np.float32)[:, None]
    lf_h -= np.exp(-((xv_l - 0.50) * 95.0) ** 2) * 0.26
    lf_h += np.exp(-((xv_l - 0.508) * 120.0) ** 2) * 0.10
    lf_h -= np.exp(-((yv_l - 0.50) * 95.0) ** 2) * 0.28
    lf_h += np.exp(-((yv_l - 0.508) * 120.0) ** 2) * 0.11
    normal_from_height_doc(np.clip(lf_h, 0.0, 1.0), strength=6.2).save(DEST / "Doc_LanLetter2005_Normal.png")

    # ==================================================================
    # 3. TORN 19/11/2005 LOCAL NEWSPAPER CLIPPING (1536 x 1770 — Front + Back + Normal)
    #    Authentic 2005 Vietnamese 2-column serif newsprint + B&W halftone gate photo + real reverse columns!
    #    100% strictly 19/11/2005 canon facts — ZERO spoilers!
    # ==================================================================
    pw, ph = 1536, 1770
    news = make_paper_base(pw, ph, base_rgb=(194, 184, 158), seed=7651, age=0.84, punch_holes=False, fold_y=0.50, damp_corner=True)
    # Organic coarse recycled newsprint pulp grain & yellowed aged perimeter
    nw_arr = np.asarray(news, dtype=np.float32) / 255.0
    pulp_n = fbm_2d(pw, ph, (48, 128, 256), seed=7652)
    nw_arr *= (0.94 + 0.11 * pulp_n[..., None])
    # Subtle fibrous tear edge shading along top & bottom edges (pairs with torn 3D silhouette!)
    yy_p, xx_p = np.mgrid[0:ph, 0:pw].astype(np.float32)
    tear_edge = np.clip(1.0 - np.minimum(yy_p, ph - 1 - yy_p) / 48.0, 0.0, 1.0)
    nw_arr -= tear_edge[..., None] * np.array([0.07, 0.065, 0.055], dtype=np.float32)
    news = Image.fromarray(np.uint8(np.clip(nw_arr * 255.0, 0, 255)), mode="RGB")

    dnw = ImageDraw.Draw(news)
    # Authentic 2005 Vietnamese newspaper top running header
    dnw.line((76, 80, pw - 76, 80), fill=(46, 44, 38), width=5)
    dnw.text((82, 96), "BÁO ĐỊA PHƯƠNG", font=serif_font(30, bold=True), fill=(36, 34, 28))
    dnw.text((pw // 2, 112), "SỐ 323  ·  THỨ BẢY, 19/11/2005", font=serif_font(25, bold=True), fill=(62, 58, 48), anchor="mm")
    dnw.text((pw - 82, 98), "TIN THỜI SỰ · TRANG 1", font=serif_font(24, bold=True), fill=(62, 58, 48), anchor="ra")
    dnw.line((76, 144, pw - 76, 144), fill=(46, 44, 38), width=4)
    dnw.line((76, 154, pw - 76, 154), fill=(82, 78, 66), width=2)

    # Classic bold serif Vietnamese newspaper banner headline
    dnw.text((pw // 2, 232), "HỎA HOẠN RẠNG SÁNG TẠI", font=serif_font(62, bold=True), fill=(28, 26, 22), anchor="mm")
    dnw.text((pw // 2, 308), "BỆNH VIỆN TỪ THIỆN AN SINH:", font=serif_font(64, bold=True), fill=(28, 26, 22), anchor="mm")
    dnw.text((pw // 2, 392), "13 NGƯỜI TỬ VONG", font=serif_font(74, bold=True), fill=(112, 32, 26), anchor="mm")
    dnw.line((108, 448, pw - 108, 448), fill=(76, 72, 62), width=3)
    dnw.text((pw // 2, 476), "Sơ bộ xác định chập điện khu kỹ thuật lan sang khu lưu bệnh tạm thời trong cơn mưa lớn",
             font=serif_font(26, italic=True), fill=(60, 56, 46), anchor="mm")
    dnw.line((76, 506, pw - 76, 506), fill=(104, 98, 84), width=2)

    # Authentic 2-column layout with vertical column rule & grainy B&W halftone photo inset at top-right!
    mid_x = pw // 2
    dnw.line((mid_x, 530, mid_x, 1408), fill=(116, 110, 94), width=2)

    left_col = [
        ("TP. — Rạng sáng ngày 18/11/2005,", True),
        ("một vụ hỏa hoạn nghiêm trọng bùng", False),
        ("phát tại Bệnh viện từ thiện An Sinh", False),
        ("trong cơn mưa lớn kéo dài.", False),
        ("", False),
        ("Ngọn lửa bùng lên từ khu kỹ thuật", False),
        ("rồi lan nhanh sang khu lưu bệnh tạm", False),
        ("thời thuộc diện bảo trợ nhân đạo,", False),
        ("khiến công tác tiếp cận hiện trường", False),
        ("gặp nhiều trở ngại.", False),
        ("", False),
        ("Theo thông cáo sơ bộ của cơ quan", False),
        ("chức năng trong sáng cùng ngày, vụ", False),
        ("cháy đã cướp đi sinh mạng của 13", False),
        ("người, trong đó có 01 nữ điều dưỡng", False),
        ("đang làm nhiệm vụ trực ca đêm.", False),
    ]
    y_l = 542
    for txt, is_lead in left_col:
        if txt:
            dnw.text((88, y_l), txt, font=serif_font(33, bold=is_lead), fill=(36, 34, 28))
        y_l += 50 if txt else 26

    # Top-right B&W Halftone Press Photo + italic caption
    draw_halftone_gate_photo(news, (mid_x + 34, 544, pw - 86, 926), seed=7658)
    dnw.text(((mid_x + 34 + pw - 86) // 2, 950), "Cổng Bệnh viện An Sinh được phong tỏa sáng 18/11/2005.",
             font=serif_font(23, italic=True), fill=(62, 58, 48), anchor="mm")
    dnw.line((mid_x + 34, 976, pw - 86, 976), fill=(120, 114, 98), width=1)

    right_col = [
        "Nguyên nhân ban đầu được xác định",
        "là sự cố chập điện hệ thống dây dẫn",
        "khu kỹ thuật trong điều kiện mưa ẩm.",
        "",
        "Cơ sở đã tạm đình chỉ tiếp nhận bệnh",
        "nhân để cơ quan công an phong tỏa,",
        "khám nghiệm hiện trường và tiếp tục",
        "xác minh danh tính đầy đủ các nạn",
        "nhân theo quy định.",
    ]
    y_r = 998
    for txt in right_col:
        if txt:
            dnw.text((mid_x + 36, y_r), txt, font=serif_font(33, bold=False), fill=(36, 34, 28))
        y_r += 48 if txt else 22

    # Bottom continuation strip (faded & rain-smudged near torn lower-right edge)
    dnw.line((76, 1432, pw - 76, 1432), fill=(78, 74, 62), width=3)
    dnw.text((88, 1456), "THÔNG TIN TIẾP THEO (TRANG 4):", font=serif_font(28, bold=True), fill=(52, 48, 40))
    dnw.text((88, 1506), "Danh sách sơ bộ các nạn nhân và hướng dẫn thân nhân liên hệ bàn tiếp nhận...", font=serif_font(28, False), fill=(72, 68, 56))
    dnw.text((88, 1554), "1. Nữ điều dưỡng trực đêm khoa Nội trú  ·  2. Bệnh nhân lưu bệnh tạm...", font=serif_font(27, False), fill=(112, 104, 88))
    draw_ink_smudge(news, (960, 1544), radius=150, color=(132, 120, 98), seed=7655)
    draw_ink_smudge(news, (1188, 1570), radius=165, color=(94, 84, 66), seed=7659)
    news.save(DEST / "Doc_Newspaper2005.png")

    # Back of Newspaper Clipping: Real reverse-printed cropped 2005 local newsprint + front headline bleed-through!
    news_back = make_paper_base(pw, ph, base_rgb=(190, 180, 154), seed=7654, age=0.84, punch_holes=False, fold_y=0.50, damp_corner=False)
    mirrored_news = news.transpose(Image.Transpose.FLIP_LEFT_RIGHT).filter(ImageFilter.GaussianBlur(1.7))
    nwb_arr = np.asarray(news_back, dtype=np.float32)
    mnw_arr = np.asarray(mirrored_news, dtype=np.float32)
    # Thin newsprint shows noticeable dark ink bleed-through from the front page!
    nwb_arr = np.clip(nwb_arr - np.clip((188.0 - mnw_arr) / 188.0, 0.0, 1.0) * 24.0, 0.0, 255.0)
    # Mirror damp stain on bottom-left
    ex_p = np.linspace(-1.0, 1.0, pw, dtype=np.float32)[None, :]
    ey_p = np.linspace(-1.0, 1.0, ph, dtype=np.float32)[:, None]
    d_p = np.sqrt(((ex_p + 0.78) * 1.2) ** 2 + ((ey_p - 0.82) * 1.2) ** 2)
    ring_p = np.clip(1.0 - d_p * 1.65, 0.0, 1.0)
    nwb_arr = nwb_arr * (1.0 - ring_p[..., None] * 0.24) + np.array([106.0, 94.0, 68.0], dtype=np.float32) * (ring_p[..., None] * 0.24)
    news_back = Image.fromarray(np.uint8(np.clip(nwb_arr, 0, 255)), mode="RGB")
    dnbw = ImageDraw.Draw(news_back)
    dnbw.line((76, 86, pw - 76, 86), fill=(72, 68, 56), width=3)
    dnbw.text((82, 102), "TRANG 2  ·  ĐỜI SỐNG & THÔNG BÁO ĐỊA PHƯƠNG", font=serif_font(24, bold=True), fill=(68, 64, 52))
    dnbw.line((76, 144, pw - 76, 144), fill=(92, 86, 72), width=2)
    dnbw.line((mid_x, 168, mid_x, ph - 120), fill=(116, 110, 94), width=2)
    dnbw.text((88, 190), "DỰ BÁO THỜI TIẾT ĐÊM 19/11", font=serif_font(34, bold=True), fill=(52, 48, 40))
    back_l = [
        "Do ảnh hưởng của không khí lạnh kết",
        "hợp nhiễu động gió đông, khu vực tiếp",
        "tục có mưa vừa đến mưa to rải rác về",
        "đêm và sáng sớm. Nhiệt độ thấp nhất",
        "từ 18 đến 20 độ C, độ ẩm trên 90%.",
        "",
        "Cảnh báo ngập úng cục bộ tại các tuyến",
        "đường trũng thấp ven nội ô và khu vực",
        "chợ đầu mối cũ...",
    ]
    yl_b = 256
    for ln in back_l:
        if ln:
            dnbw.text((88, yl_b), ln, font=serif_font(30, False), fill=(64, 60, 48))
        yl_b += 46 if ln else 24
    dnbw.rectangle((88, 820, mid_x - 36, 1180), outline=(78, 74, 62), width=3)
    dnbw.text(((88 + mid_x - 36) // 2, 872), "THÔNG BÁO ĐIỆN LỰC", font=serif_font(28, bold=True), fill=(54, 50, 42), anchor="mm")
    dnbw.text((114, 926), "Kiểm tra, bảo trì trạm biến áp khu", font=serif_font(27, False), fill=(66, 62, 50))
    dnbw.text((114, 972), "phố 4 từ 08g00 đến 11g30 ngày", font=serif_font(27, False), fill=(66, 62, 50))
    dnbw.text((114, 1018), "21/11/2005 để khắc phục sau mưa", font=serif_font(27, False), fill=(66, 62, 50))
    dnbw.text((114, 1064), "lớn kéo dài cuối tuần qua.", font=serif_font(27, False), fill=(66, 62, 50))

    dnbw.text((mid_x + 36, 190), "RAO VẶT — NHẮN TIN", font=serif_font(34, bold=True), fill=(52, 48, 40))
    back_r = [
        "• Cần sang lại quầy tạp hóa nhỏ gần",
        "  ngã tư bến xe cũ, giá thỏa thuận.",
        "",
        "• Sửa chữa máy bơm, tủ lạnh, quạt",
        "  điện tận nhà. Liên hệ tổ dân phố 2.",
        "",
        "• Tìm giấy tờ xe máy mang tên N. V.",
        "  Hùng đánh rơi tối 17/11 gần đường",
        "  quốc lộ cũ...",
    ]
    yr_b = 256
    for ln in back_r:
        if ln:
            dnbw.text((mid_x + 36, yr_b), ln, font=serif_font(29, False), fill=(68, 64, 52))
        yr_b += 46 if ln else 22
    news_back.save(DEST / "Doc_Newspaper2005_Back.png")

    # Coarse newsprint pulp + deep center fold normal map
    nwf_h = 0.50 + (fbm_2d(pw // 2, ph // 2, (28, 72, 180), seed=7657) - 0.5) * 0.22
    yv_p = np.linspace(0.0, 1.0, ph // 2, dtype=np.float32)[:, None]
    nwf_h -= np.exp(-((yv_p - 0.50) * 85.0) ** 2) * 0.30
    nwf_h += np.exp(-((yv_p - 0.508) * 115.0) ** 2) * 0.11
    normal_from_height_doc(np.clip(nwf_h, 0.0, 1.0), strength=6.6).save(DEST / "Doc_Newspaper2005_Normal.png")

    # ==================================================================
    # 4. WING-C KEY MANILA ARCHIVAL TAG (1280 x 768 — Front + Back + Normal)
    #    Authentic plain heavy buff cardstock key tag with brass grommet & REAL HANDWRITING ONLY!
    #    (NO unrealistic custom rubber stamps on a 5cm key tag: original dark marker/pen label from 2005,
    #     2006 red ballpoint pen annotation + underline, and Uncle Bảy's 2012 pencil/pen note!)
    # ==================================================================
    tw, th = 1280, 768
    t_rgb, t_h, t_ao, t_sm = make_kraft_surface(tw, th, base_rgb=(210, 190, 144), seed=7661, age=0.62, damp_corner_side="none", rib_strength=0.008)
    # Authentic finger-oil handling smudges along right end of key tag (where guards pinch the tag!)
    yy_t, xx_t = np.mgrid[0:th, 0:tw].astype(np.float32)
    pinch_wear = np.exp(-(((xx_t / tw - 0.86) / 0.16) ** 2 + ((yy_t / th - 0.52) / 0.34) ** 2))
    t_rgb *= (1.0 - pinch_wear[..., None] * 0.08)
    tag = Image.fromarray(np.uint8(np.clip(t_rgb * 255.0, 0, 255)), mode="RGB")
    dt = ImageDraw.Draw(tag)
    # Minimal utilitarian single-line tag frame & simple pre-printed label lines (real Vietnamese warehouse key tag!)
    dt.rectangle((36, 36, tw - 36, th - 36), outline=(112, 96, 68), width=3)
    draw_brass_grommet(tag, (146, th // 2), outer_r=44, hole_r=22)

    dt.text((254, 114), "THẺ CHÌA KHÓA", font=font(26, True), fill=(78, 68, 52))
    dt.line((254, 158, tw - 84, 158), fill=(122, 106, 78), width=2)
    # Faint utility writing lines on tag
    for ly in (306, 444, 598):
        dt.line((254, ly, tw - 84, ly), fill=(154, 138, 108), width=1)

    # Layer 1: Original dark felt-tip / black ballpoint warehouse label ("KHU C — CỬA SAU CŨ")
    draw_vietnamese_handwriting(tag, (268, 226), "KHU C  —  CỬA SAU CŨ", size=58, color=(28, 30, 32), slant=-0.08, base_angle=-0.45, alpha=232, seed=7662, style="bay")
    # Layer 2: Handwritten red ballpoint pen update when lock was replaced in 2006 (NO fake custom rubber stamp!)
    draw_vietnamese_handwriting(tag, (274, 362), "Đã thay khóa (2006)", size=54, color=(136, 30, 26), slant=-0.12, base_angle=-1.4, alpha=224, seed=7663, style="bay")
    # Hand-drawn quick red pen underline beneath "Đã thay khóa (2006)"
    dt.line([(274, 434), (540, 428), (824, 424)], fill=(136, 30, 26), width=4, joint="curve")
    # Layer 3: Uncle Bảy's hurried dark-blue ballpoint note from Nov 2012
    draw_vietnamese_handwriting(tag, (264, 536), "Thu hồi từ kho lưu trữ · không dùng cho cổng phụ. — Bảy", size=31, color=(34, 46, 72), slant=-0.09, base_angle=0.2, alpha=214, seed=7664, style="bay")
    tag.save(DEST / "Doc_KeyCTag.png")

    # Back of Manila Key Tag: plain worn buff cardboard reverse + mirrored grommet + tiny faint penciled storage code (ZERO fake stamps!)
    tb_rgb, tb_h, tb_ao, tb_sm = make_kraft_surface(tw, th, base_rgb=(204, 184, 138), seed=7665, age=0.66, damp_corner_side="none", rib_strength=0.008)
    pinch_b = np.exp(-(((xx_t / tw - 0.14) / 0.16) ** 2 + ((yy_t / th - 0.52) / 0.34) ** 2))
    tb_rgb *= (1.0 - pinch_b[..., None] * 0.08)
    tag_back = Image.fromarray(np.uint8(np.clip(tb_rgb * 255.0, 0, 255)), mode="RGB")
    dtb = ImageDraw.Draw(tag_back)
    draw_brass_grommet(tag_back, (tw - 146, th // 2), outer_r=44, hole_r=22)
    draw_vietnamese_handwriting(tag_back, (132, 236), "Kho lưu trữ — kệ C", size=36, color=(86, 80, 68), slant=-0.10, base_angle=-0.6, alpha=158, seed=7666, style="bay")
    draw_vietnamese_handwriting(tag_back, (136, 488), "Đã gỡ khỏi chùm trực đêm — Bảy", size=35, color=INK_PENCIL, slant=-0.10, base_angle=-0.3, alpha=172, seed=7667, style="bay")
    tag_back.save(DEST / "Doc_KeyCTag_Back.png")

    # Embossed grommet + heavy cardstock fiber normal map for Key C Tag
    gd = np.sqrt((xx_t - 146.0) ** 2 + (yy_t - th * 0.5) ** 2)
    grommet_bump = np.exp(-((gd - 34.0) / 14.0) ** 2) * 0.38 - (gd < 22.0).astype(np.float32) * 0.25
    t_h = np.clip(t_h + grommet_bump, 0.0, 1.0)
    save_pbr_mask_and_normal("Doc_KeyCTag", t_h, t_ao, t_sm, normal_strength=5.2, downscale=2)

    # 5. Minh's 2012 Mobile Phone LCD Screen (Doc_PhoneScreen.png — 512 x 680 — authentic 2012 softkeys, ZERO PC keybinds!)
    sw, sh = 512, 680
    scr = Image.new("RGB", (sw, sh), (18, 34, 36))
    arr = np.asarray(scr, dtype=np.float32)
    yy = np.linspace(0.0, 1.0, sh, dtype=np.float32)[:, None]
    arr[..., 0] += 18.0 + 16.0 * (1.0 - yy)
    arr[..., 1] += 48.0 + 28.0 * (1.0 - yy)
    arr[..., 2] += 42.0 + 22.0 * (1.0 - yy)
    scr = Image.fromarray(np.uint8(np.clip(arr, 0, 255)), mode="RGB")
    ds = ImageDraw.Draw(scr)
    ds.rectangle((14, 14, sw - 14, sh - 14), outline=(140, 188, 176), width=3)
    ds.rectangle((14, 14, sw - 14, 72), fill=(26, 56, 56))
    ds.text((34, 30), "VN-MOBI", font=font(22, True), fill=(182, 232, 214))
    ds.text((sw - 34, 30), "22:50", font=font(24, True), fill=(224, 244, 232), anchor="ra")
    ds.text((sw // 2, 126), "HỘP THƯ ĐẾN (2)", font=font(24, True), fill=(216, 240, 224), anchor="mm")
    ds.line((32, 162, sw - 32, 162), fill=(104, 152, 140), width=2)
    ds.rounded_rectangle((28, 190, sw - 28, 390), 10, fill=(24, 52, 52), outline=(136, 192, 174), width=2)
    ds.text((48, 208), "Chú Bảy · 22:48", font=font(22, True), fill=(244, 236, 178))
    ds.text((48, 252), "Tôi đang ở viện.", font=font(26, True), fill=(238, 246, 238))
    ds.text((48, 292), "Hoãn nhé, cậu đừng", font=font(26, True), fill=(238, 246, 238))
    ds.text((48, 332), "vào trong.", font=font(26, True), fill=(238, 246, 238))
    ds.rounded_rectangle((28, 414, sw - 28, 560), 10, fill=(20, 44, 44), outline=(92, 134, 124), width=2)
    ds.text((48, 432), "Chú Bảy · 16/11 19:15", font=font(20, True), fill=(176, 212, 198))
    ds.text((48, 468), "Minh à, dọn kho thanh lý", font=font(20, False), fill=(204, 224, 214))
    ds.text((48, 500), "tôi tìm thấy lá thư cũ...", font=font(20, False), fill=(204, 224, 214))
    ds.rectangle((14, sh - 68, sw - 14, sh - 14), fill=(22, 48, 48))
    ds.text((38, sh - 52), "Tùy chọn", font=font(22, True), fill=(192, 236, 218))
    ds.text((sw // 2, sh - 52), "Đọc", font=font(22, True), fill=(244, 238, 186), anchor="ma")
    ds.text((sw - 38, sh - 52), "Trở về", font=font(22, True), fill=(192, 236, 218), anchor="ra")
    scr.save(DEST / "Doc_PhoneScreen.png")


def build_phone_hardware_atlas() -> None:
    """AAA 2012 Vietnamese Feature-Phone Front Faceplate & Keycap Atlas (1024x2048).
    Maps cleanly across Blender x in [-0.028, +0.028], z in [-0.060, +0.060] so sculpted
    3D buttons, recessed screen frame, earpiece speaker mesh, and backlit T9 legends align sub-mm.
    """
    tw, th = 1024, 2048
    hw, hh = 0.028, 0.060

    def puv(x: float, z: float) -> tuple[float, float]:
        u = (x + hw) / (2.0 * hw)
        v = (z + hh) / (2.0 * hh)
        return u * tw, (1.0 - v) * th

    def box_px(cx: float, cz: float, sx: float, sz: float) -> tuple[int, int, int, int]:
        x0, y1 = puv(cx - sx * 0.5, cz - sz * 0.5)
        x1, y0 = puv(cx + sx * 0.5, cz + sz * 0.5)
        return int(round(x0)), int(round(y0)), int(round(x1)), int(round(y1))

    # Brushed dark-graphite polycarbonate base (lifted from crushed 0 black so rim & chamfer read cleanly)
    grain = fbm_2d(tw, th, (12, 48, 180), seed=7901)
    # Fine horizontal brush streaks across housing
    brush = fbm_2d(tw // 4, th, (16, 64), seed=7907)
    brush_up = np.asarray(Image.fromarray(brush, mode="F").resize((tw, th), Image.Resampling.BICUBIC), dtype=np.float32)

    base = np.empty((th, tw, 3), dtype=np.float32)
    base[..., 0] = (34.0 + grain * 10.0 + brush_up * 7.0) / 255.0
    base[..., 1] = (40.0 + grain * 11.0 + brush_up * 7.0) / 255.0
    base[..., 2] = (42.0 + grain * 11.0 + brush_up * 7.0) / 255.0

    # Subtle outer metallic perimeter vignette frame (gunmetal accent)
    xx = np.linspace(-1.0, 1.0, tw, dtype=np.float32)[None, :]
    yy = np.linspace(-1.0, 1.0, th, dtype=np.float32)[:, None]
    edge_band = np.clip((np.maximum(np.abs(xx), np.abs(yy)) - 0.89) / 0.11, 0.0, 1.0)
    base = base * (1.0 - edge_band[..., None] * 0.35) + np.array([0.24, 0.27, 0.28], dtype=np.float32) * (edge_band[..., None] * 0.35)

    albedo = Image.fromarray(np.uint8(np.clip(base * 255.0, 0, 255)), mode="RGB")
    emissive = Image.new("RGB", (tw, th), (0, 0, 0))
    da = ImageDraw.Draw(albedo)
    de = ImageDraw.Draw(emissive)

    # Outer bezel groove & dark piano-glass LCD surround window
    bezel_rect = box_px(0.0, 0.002, 0.0505, 0.1105)
    da.rounded_rectangle(bezel_rect, radius=32, outline=(96, 108, 110), width=4)

    glass_rect = box_px(0.0, 0.0245, 0.0468, 0.0528)
    da.rounded_rectangle(glass_rect, radius=20, fill=(14, 19, 21), outline=(88, 104, 106), width=3)
    scr_inner = box_px(0.0, 0.0245, 0.0422, 0.0482)
    da.rounded_rectangle(scr_inner, radius=6, fill=(12, 26, 26), outline=(56, 86, 84), width=2)

    # Acoustic earpiece grille + subtle status LED + VN-MOBI silkscreen above screen
    sp_rect = box_px(0.0, 0.0542, 0.0155, 0.0026)
    da.rounded_rectangle(sp_rect, radius=10, fill=(18, 22, 24), outline=(112, 124, 126), width=2)
    for gx in np.linspace(-0.006, 0.006, 9):
        px0, py0 = puv(float(gx), 0.0542)
        da.ellipse((px0 - 3, py0 - 3, px0 + 3, py0 + 3), fill=(8, 10, 11))

    # Faint emerald notification LED at upper right of earpiece
    led_x, led_y = puv(0.0155, 0.0542)
    da.ellipse((led_x - 8, led_y - 8, led_x + 8, led_y + 8), fill=(26, 76, 56), outline=(92, 118, 108), width=2)
    de.ellipse((led_x - 6, led_y - 6, led_x + 6, led_y + 6), fill=(72, 232, 160))

    wm_x, wm_y = puv(0.0, 0.0498)
    da.text((wm_x, wm_y), "VN-MOBI", font=font(20, True), fill=(176, 192, 190), anchor="mm")

    # Helper to paint padded keycap skirt + top bevel + backlit symbol so chamfered 3D edges never bleed seams
    def paint_key(cx: float, cz: float, sx: float, sz: float, fill_rgb, border_rgb, pad: float = 0.0007, radius: int = 14):
        r_pad = box_px(cx, cz, sx + pad * 2.0, sz + pad * 2.0)
        da.rounded_rectangle(r_pad, radius=radius + 4, fill=fill_rgb)
        r_cap = box_px(cx, cz, sx, sz)
        da.rounded_rectangle(r_cap, radius=radius, fill=fill_rgb, outline=border_rgb, width=3)
        return puv(cx, cz)

    # Control cluster above T9 keypad: SoftL / Back / Up / OK / Down / Call / End (strictly non-overlapping!)
    sl_x, sl_y = paint_key(-0.0182, -0.0052, 0.0124, 0.0044, (44, 52, 55), (124, 138, 140), radius=10)
    da.line((sl_x - 24, sl_y, sl_x + 24, sl_y), fill=(214, 236, 226), width=5)
    de.line((sl_x - 22, sl_y, sl_x + 22, sl_y), fill=(140, 210, 192), width=4)

    bk_x, bk_y = paint_key(0.0182, -0.0052, 0.0124, 0.0044, (44, 52, 55), (124, 138, 140), radius=10)
    for draw_tgt, col in ((da, (214, 236, 226)), (de, (140, 210, 192))):
        draw_tgt.line((bk_x - 22, bk_y, bk_x + 22, bk_y), fill=col, width=5)

    ok_x, ok_y = paint_key(0.0, -0.0114, 0.0112, 0.0064, (28, 34, 36), (168, 184, 184), pad=0.0006, radius=16)
    da.text((ok_x, ok_y), "OK", font=font(24, True), fill=(232, 244, 236), anchor="mm")
    de.text((ok_x, ok_y), "OK", font=font(24, True), fill=(168, 232, 214), anchor="mm")

    up_x, up_y = paint_key(0.0, -0.0045, 0.0150, 0.0042, (62, 72, 74), (156, 170, 172), pad=0.0006, radius=11)
    da.polygon([(up_x, up_y - 10), (up_x - 16, up_y + 8), (up_x + 16, up_y + 8)], fill=(224, 240, 234))
    de.polygon([(up_x, up_y - 9), (up_x - 15, up_y + 7), (up_x + 15, up_y + 7)], fill=(150, 224, 206))

    dn_x, dn_y = paint_key(0.0, -0.0183, 0.0150, 0.0042, (62, 72, 74), (156, 170, 172), pad=0.0006, radius=11)
    da.polygon([(dn_x, dn_y + 10), (dn_x - 16, dn_y - 8), (dn_x + 16, dn_y - 8)], fill=(224, 240, 234))
    de.polygon([(dn_x, dn_y + 9), (dn_x - 15, dn_y - 7), (dn_x + 15, dn_y - 7)], fill=(150, 224, 206))

    # Iconic Green Call handset (left) & Red End handset (right)
    cl_x, cl_y = paint_key(-0.0182, -0.0144, 0.0124, 0.0078, (26, 86, 56), (92, 186, 128), pad=0.0010, radius=14)
    for draw_tgt, col in ((da, (148, 255, 188)), (de, (112, 246, 160))):
        pts = [(cl_x - 24, cl_y + 10), (cl_x - 14, cl_y - 6), (cl_x + 14, cl_y - 6), (cl_x + 24, cl_y + 10)]
        draw_tgt.line(pts, fill=col, width=7, joint="curve")
        draw_tgt.rounded_rectangle((cl_x - 29, cl_y + 4, cl_x - 16, cl_y + 16), 4, fill=col)
        draw_tgt.rounded_rectangle((cl_x + 16, cl_y + 4, cl_x + 29, cl_y + 16), 4, fill=col)

    ed_x, ed_y = paint_key(0.0182, -0.0144, 0.0124, 0.0078, (104, 34, 36), (204, 102, 98), pad=0.0010, radius=14)
    for draw_tgt, col in ((da, (255, 168, 160)), (de, (238, 106, 98))):
        pts = [(ed_x - 24, ed_y + 8), (ed_x - 12, ed_y - 3), (ed_x + 12, ed_y - 3), (ed_x + 24, ed_y + 8)]
        draw_tgt.line(pts, fill=col, width=7, joint="curve")
        draw_tgt.rounded_rectangle((ed_x - 29, ed_y + 2, ed_x - 16, ed_y + 13), 4, fill=col)
        draw_tgt.rounded_rectangle((ed_x + 16, ed_y + 2, ed_x + 29, ed_y + 13), 4, fill=col)

    # 4x3 T9 Numeric Keypad Grid (digits + sub-legends)
    t9_rows = [
        [("1", ".,!"), ("2", "ABC"), ("3", "DEF")],
        [("4", "GHI"), ("5", "JKL"), ("6", "MNO")],
        [("7", "PQRS"), ("8", "TUV"), ("9", "WXYZ")],
        [("*", "+"), ("0", "SPACE_ICON"), ("#", "SHIFT_ICON")],
    ]
    row_z = (-0.0268, -0.0348, -0.0428, -0.0508)
    col_x = (-0.0155, 0.0, 0.0155)
    for r_idx, kz in enumerate(row_z):
        for c_idx, kx in enumerate(col_x):
            digit, sub = t9_rows[r_idx][c_idx]
            px, py = paint_key(kx, kz, 0.0132, 0.0062, (40, 47, 50), (108, 120, 122), pad=0.0008, radius=12)
            # Gloss subtle top chamfer glint line inside keycap
            tx0, ty0, tx1, _ = box_px(kx, kz, 0.0110, 0.0046)
            da.line((tx0 + 8, ty0 + 4, tx1 - 8, ty0 + 4), fill=(92, 104, 108), width=2)
            # Large main digit on left + crisp sub-legend/vector icon on right
            da.text((px - 34, py), digit, font=font(34, True), fill=(232, 240, 236), anchor="mm")
            de.text((px - 34, py), digit, font=font(34, True), fill=(116, 178, 166), anchor="mm")
            if sub == "SPACE_ICON":
                for draw_tgt, col in ((da, (176, 198, 192)), (de, (86, 138, 128))):
                    draw_tgt.line([(px + 12, py - 2), (px + 12, py + 7), (px + 42, py + 7), (px + 42, py - 2)], fill=col, width=3)
            elif sub == "SHIFT_ICON":
                for draw_tgt, col in ((da, (176, 198, 192)), (de, (86, 138, 128))):
                    draw_tgt.polygon([(px + 26, py - 10), (px + 16, py + 2), (px + 22, py + 2), (px + 22, py + 10),
                                      (px + 30, py + 10), (px + 30, py + 2), (px + 36, py + 2)], fill=col)
            else:
                da.text((px + 26, py + 2), sub, font=font(17, True), fill=(176, 198, 192), anchor="mm")
                de.text((px + 26, py + 2), sub, font=font(17, True), fill=(86, 138, 128), anchor="mm")

    albedo.save(DEST / "Doc_PhoneFaceplate.png")
    emissive.save(DEST / "Doc_PhoneFaceplate_Emission.png")


def build_signs_and_pr01() -> None:
    """Enamel plaque for the Nursing Alcove + subtle non-exportable CH01-PR01 crayon corner."""
    # Nursing Alcove Plaque
    w, h = 1024, 390
    s = make_paper_base(w, h, base_rgb=(228, 220, 192), seed=7701, age=0.45, punch_holes=False, fold_y=0.0)
    ds = ImageDraw.Draw(s)
    ink = (36, 58, 50)
    ds.rounded_rectangle((14, 14, w - 14, h - 14), 6, outline=ink, width=8)
    ds.rounded_rectangle((28, 28, w - 28, h - 28), 4, outline=ink, width=2)
    ds.text((w // 2, 165), "HỒ SƠ TRỰC", font=font(112, True), fill=ink, anchor="mm")
    ds.text((w // 2, 298), "KHU HÀNH CHÍNH  ·  NỘI TRÚ TẦNG TRỆT", font=font(34, True), fill=ink, anchor="mm")
    for sx in (44, w - 44):
        for sy in (44, h - 44):
            ds.ellipse((sx - 11, sy - 11, sx + 11, sy + 11), fill=(109, 71, 45))
            ds.ellipse((sx - 7, sy - 7, sx + 7, sy + 7), fill=(61, 58, 51))
    s.save(DEST / "Sign_NursingAlcove.png")

    # CH01-PR01: Subtle torn crayon paper corner revealed in B ONLY after Refuted (NO name, NO C01, NO door!)
    pw, ph = 512, 512
    pr = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
    # Torn triangular/irregular corner sheet
    poly = [(48, 62), (436, 92), (398, 424), (112, 448), (64, 240)]
    mask = Image.new("L", (pw, ph), 0)
    ImageDraw.Draw(mask).polygon(poly, fill=255)
    paper = make_paper_base(pw, ph, base_rgb=(212, 198, 164), seed=7710, age=0.65, punch_holes=False, fold_y=0.0)
    dp = ImageDraw.Draw(paper)
    # Just a fragment of red crayon roof edge & warm yellow sun ray — pure visual continuity for CH02!
    dp.line([(85, 290), (225, 162), (390, 238)], fill=(156, 72, 56), width=14)
    dp.line([(92, 298), (226, 174), (382, 244)], fill=(176, 88, 68), width=6)
    dp.arc((275, 108, 345, 178), 20, 260, fill=(168, 134, 62), width=8)
    pr.paste(paper, (0, 0), mask)
    pr.save(DEST / "CH01_PR01_Corner.png")


def normal_from_height_doc(height: np.ndarray, strength: float = 6.5) -> Image.Image:
    """Sobel tangent-space OpenGL normal map (Y-up for Unity) from a normalized 0..1 height field."""
    h = height.astype(np.float32)
    l = np.roll(h, 1, axis=1)
    r = np.roll(h, -1, axis=1)
    u = np.roll(h, 1, axis=0)
    d = np.roll(h, -1, axis=0)
    ul = np.roll(u, 1, axis=1)
    ur = np.roll(u, -1, axis=1)
    dl = np.roll(d, 1, axis=1)
    dr = np.roll(d, -1, axis=1)
    dx = ((ul + 2.0 * l + dl) - (ur + 2.0 * r + dr)) * (strength * 0.25)
    dy = ((dl + 2.0 * d + dr) - (ul + 2.0 * u + ur)) * (strength * 0.25)
    v = np.stack((dx, dy, np.ones_like(dx)), axis=-1)
    v /= np.maximum(1e-5, np.linalg.norm(v, axis=-1, keepdims=True))
    return Image.fromarray(np.uint8(np.clip(v * 0.5 + 0.5, 0.0, 1.0) * 255.0), mode="RGB")


def build_raking_indentation_maps() -> None:
    """Generate tangent-space ballpoint indentation normal maps & reveal masks for raking-light 3D inspection.

    When viewed straight-on in PhysicalInspector, these impressions stay barely perceptible on paper fibers.
    Tilting the reverse page 25-40 deg into keyLight catches raking specular highlights along the pen grooves:
    - ObsCard_Back (AS-05B): impressed shift note '03g17 · CHƯA CHỐT SỔ'.
    - F101_Back: erased ballpoint line 'GIƯỜNG 04 — CHƯA CHỐT [GẠCH BỎ] → 0'
    """
    specs = (
        (
            "ObsCard_Back",
            7811,
            (
                (140, 680, "03g17 · CHƯA CHỐT SỔ", 42, -0.16, -1.2),
                (148, 764, "CHƯA CÓ NGƯỜI NHẬN — ĐỂ LẠI THẺ", 31, -0.14, -0.6),
                (152, 838, "GIƯỜNG 04 · PHÒNG 101", 27, -0.12, 0.4),
            ),
            # Strike-through scratch lines over the first row to simulate frantic erasure
            ((135, 704, 835, 696), (140, 718, 820, 710)),
        ),
        (
            "F101_Back",
            7821,
            (
                (128, 660, "GIƯỜNG 04 — CHƯA CHỐT SỔ", 40, -0.15, -1.0),
                (136, 744, "GẠCH BỎ MỤC TẠM → GHI TRÒN: 0", 33, -0.16, -0.5),
                (142, 822, "03g17 · CHƯA CHỐT BÀN GIAO", 28, -0.12, 0.3),
            ),
            ((120, 684, 820, 678), (128, 766, 840, 756)),
        ),
    )

    for prefix, seed, lines, scratches in specs:
        fiber = fbm_2d(W, H, (24, 64, 160), seed=seed) * 0.08
        indent_img = Image.new("L", (W, H), 0)
        d = ImageDraw.Draw(indent_img)

        for x, y, txt, sz, slant, ang in lines:
            f = font(sz, bold=True)
            tmp = Image.new("L", (W, int(sz * 2.4)), 0)
            dt = ImageDraw.Draw(tmp)
            dt.text((24, int(sz * 0.45)), txt, font=f, fill=240)
            sheared = tmp.transform(
                tmp.size,
                Image.Transform.AFFINE,
                (1.0, slant, -slant * sz, 0.0, 1.0, 0.0),
                resample=Image.Resampling.BICUBIC,
            )
            if abs(ang) > 0.05:
                sheared = sheared.rotate(ang, resample=Image.Resampling.BICUBIC, expand=False)
            indent_img.paste(sheared, (x - 24, y - int(sz * 0.45)), sheared)

        for x0, y0, x1, y1 in scratches:
            d.line([(x0, y0), (x1, y1)], fill=165, width=4)

        # Soft bevel profile around ballpoint pressure grooves so raking light catches crisp ridge + trough
        groove_sharp = np.asarray(indent_img.filter(ImageFilter.GaussianBlur(1.1)), dtype=np.float32) / 255.0
        groove_wide = np.asarray(indent_img.filter(ImageFilter.GaussianBlur(3.4)), dtype=np.float32) / 255.0
        ridge = np.clip(groove_wide - groove_sharp * 0.55, 0.0, 1.0)
        height = np.clip(0.55 + fiber - groove_sharp * 0.42 + ridge * 0.24, 0.0, 1.0)

        normal_img = normal_from_height_doc(height, strength=9.5)
        normal_img.save(DEST / f"{prefix}_Indent_Normal.png")

        mask_arr = np.clip(groove_sharp * 1.15 + ridge * 0.45, 0.0, 1.0)
        Image.fromarray(np.uint8(mask_arr * 255.0), mode="L").save(DEST / f"{prefix}_Indent_Mask.png")


def main() -> None:
    import sys

    DEST.mkdir(parents=True, exist_ok=True)
    if "--only-phone" in sys.argv:
        build_phone_hardware_atlas()
        print(f"Phone hardware atlas generated cleanly in {DEST}")
        return
    if "--only-envelope" in sys.argv:
        build_bay_envelope_and_letter()
        build_ch01_rebirth3_e10a_parts()
        print(f"Envelope + E10a physical artifacts + PBR maps generated cleanly in {DEST}")
        return
    build_f101_suite()
    build_obs101b_bed4_card()
    build_bed2_completed_transfer()
    build_bed3_medication_log()
    build_nursing_alcove_and_reception_docs()
    build_bay_envelope_and_letter()
    build_ch01_rebirth3_e10a_parts()
    build_signs_and_pr01()
    build_phone_hardware_atlas()
    build_raking_indentation_maps()
    print(f"CH01-R documents + raking indentation maps generated cleanly in {DEST}")


if __name__ == "__main__":
    main()
