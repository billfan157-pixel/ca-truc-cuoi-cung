#!/usr/bin/env python3
"""Project An Sinh Campus V2.0 — PBR Tileable Surfaces, Decals & Authentic Vietnamese Hospital Signage/Prints.

Generates 100% original procedural PBR maps (1024^2 Color/Normal/Mask) and crisp Vietnamese 1987-2012
hospital signage & print atlases using Be Vietnam Pro (SIL OFL 1.1) and AR03 fictional An Sinh branding.
"""
from __future__ import annotations

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
PRINT_DIR = ROOT / "ArtSource" / "CampusV2" / "prints"
TEX_DIR.mkdir(parents=True, exist_ok=True)
PRINT_DIR.mkdir(parents=True, exist_ok=True)

FONT_BOLD = next(
    (str(p) for p in [
        ROOT / "Prototype" / "Assets" / "CTCC" / "Resources" / "CTCC" / "BeVietnamPro-SemiBold.ttf",
        Path(r"C:\Windows\Fonts\segoeuib.ttf"),
        Path(r"C:\Windows\Fonts\arialbd.ttf"),
    ] if p.exists()),
    None,
)
FONT_REG = next(
    (str(p) for p in [
        ROOT / "Prototype" / "Assets" / "CTCC" / "Resources" / "CTCC" / "BeVietnamPro-Regular.ttf",
        ROOT / "Prototype" / "Assets" / "CTCC" / "Resources" / "CTCC" / "BeVietnamPro-SemiBold.ttf",
        Path(r"C:\Windows\Fonts\segoeui.ttf"),
    ] if p.exists()),
    None,
)


def fnt(size: int, bold: bool = True):
    path = FONT_BOLD if bold else FONT_REG
    return ImageFont.truetype(path, size) if path else ImageFont.load_default()


def tileable_fbm(size: int, octaves: int = 5, base_freq: int = 4, seed: int = 42) -> np.ndarray:
    rng = np.random.default_rng(seed)
    acc = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    total = 0.0
    for o in range(octaves):
        freq = base_freq * (2 ** o)
        grid = rng.random((freq, freq), dtype=np.float32)
        y = np.linspace(0, freq, size, endpoint=False)
        x = np.linspace(0, freq, size, endpoint=False)
        xi = np.floor(x).astype(int) % freq
        yi = np.floor(y).astype(int) % freq
        xf = x - np.floor(x)
        yf = y - np.floor(y)
        u = xf * xf * (3.0 - 2.0 * xf)
        v = yf * yf * (3.0 - 2.0 * yf)
        xi1 = (xi + 1) % freq
        yi1 = (yi + 1) % freq
        g00 = grid[np.ix_(yi, xi)]
        g10 = grid[np.ix_(yi, xi1)]
        g01 = grid[np.ix_(yi1, xi)]
        g11 = grid[np.ix_(yi1, xi1)]
        nx0 = g00 * (1.0 - u[None, :]) + g10 * u[None, :]
        nx1 = g01 * (1.0 - u[None, :]) + g11 * u[None, :]
        val = nx0 * (1.0 - v[:, None]) + nx1 * v[:, None]
        acc += val * amp
        total += amp
        amp *= 0.52
    return (acc / total).astype(np.float32)


def height_to_normal(h: np.ndarray, strength: float = 3.0) -> Image.Image:
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5 * strength
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5 * strength
    nx = -dx
    ny = dy  # OpenGL +Y normal
    nz = np.ones_like(h)
    ln = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-8
    rgb = np.stack([
        np.clip((nx / ln) * 0.5 + 0.5, 0, 1),
        np.clip((ny / ln) * 0.5 + 0.5, 0, 1),
        np.clip((nz / ln) * 0.5 + 0.5, 0, 1),
    ], axis=-1)
    return Image.fromarray((rgb * 255).astype(np.uint8), "RGB")


def save_pbr(name: str, color_rgb: np.ndarray, height: np.ndarray, metallic: np.ndarray, ao: np.ndarray, smooth: np.ndarray, n_str: float = 3.2):
    col = Image.fromarray(np.clip(color_rgb * 255, 0, 255).astype(np.uint8), "RGB")
    norm = height_to_normal(height, n_str)
    mask = np.stack([
        np.clip(metallic * 255, 0, 255),
        np.clip(ao * 255, 0, 255),
        np.zeros_like(ao),
        np.clip(smooth * 255, 0, 255),
    ], axis=-1).astype(np.uint8)
    col.save(TEX_DIR / f"{name}_Color.png")
    norm.save(TEX_DIR / f"{name}_Normal.png")
    Image.fromarray(mask, "RGBA").save(TEX_DIR / f"{name}_Mask.png")
    print(f"  [PBR] {name}")


def bake_b1_concrete_pit():
    """Weathered outdoor poured concrete slab for E05b pit, rear sunken court & B1 service trenches."""
    N = 1024
    fbm1 = tileable_fbm(N, 5, 4, seed=2101)
    fbm2 = tileable_fbm(N, 4, 16, seed=2102)
    fine = tileable_fbm(N, 3, 64, seed=2103)

    # 2x2 poured expansion joint grooves
    yy, xx = np.mgrid[0:N, 0:N]
    gx = np.minimum(xx % (N // 2), (N // 2) - (xx % (N // 2)))
    gy = np.minimum(yy % (N // 2), (N // 2) - (yy % (N // 2)))
    joint = np.clip(1.0 - np.minimum(gx, gy) / 6.0, 0.0, 1.0)
    # Subtle broom-finish directional micro-scoring
    broom = np.sin(yy * 0.45 + fbm2 * 2.5) * 0.5 + 0.5
    h = 0.58 * fbm1 + 0.24 * fbm2 + 0.12 * fine + 0.06 * broom - 0.32 * joint

    # Moss & damp pooling near expansion joints (Layer R 2012)
    moss = np.clip((fbm1 * 0.7 + fbm2 * 0.3 - 0.54) * 3.8 + joint * 0.55, 0.0, 1.0)
    puddle = np.clip((0.46 - fbm1) * 3.2, 0.0, 1.0)

    # Layer R (2012 damp abandoned outdoor concrete)
    base_r = np.stack([
        0.34 + 0.14 * fbm1 + 0.05 * fine,
        0.36 + 0.13 * fbm1 + 0.05 * fine,
        0.34 + 0.12 * fbm1 + 0.04 * fine,
    ], axis=-1)
    moss_col = np.array([0.16, 0.22, 0.13], dtype=np.float32)
    col_r = base_r * (1.0 - moss[..., None] * 0.58) + moss_col * (moss[..., None] * 0.58)
    col_r *= (1.0 - joint[..., None] * 0.42) * (1.0 - puddle[..., None] * 0.28)
    ao_r = np.clip(0.88 - joint * 0.45 - (1.0 - fbm2) * 0.18, 0.25, 1.0)
    sm_r = np.clip(0.24 + puddle * 0.58 - moss * 0.12 - joint * 0.12, 0.08, 0.88)
    save_pbr("B1ConcretePitR", col_r, h, np.zeros((N, N), np.float32), ao_r, sm_r, n_str=4.0)

    # Layer B (2005 cleaner swept hospital utility concrete)
    base_b = np.stack([
        0.48 + 0.11 * fbm1 + 0.04 * fine,
        0.49 + 0.10 * fbm1 + 0.04 * fine,
        0.46 + 0.09 * fbm1 + 0.04 * fine,
    ], axis=-1)
    col_b = base_b * (1.0 - joint[..., None] * 0.34)
    ao_b = np.clip(0.92 - joint * 0.35 - (1.0 - fbm2) * 0.12, 0.38, 1.0)
    sm_b = np.clip(0.28 + 0.08 * fbm2 - joint * 0.10, 0.12, 0.45)
    save_pbr("B1ConcretePitB", col_b, h, np.zeros((N, N), np.float32), ao_b, sm_b, n_str=3.2)


def bake_lab_ceramic_tile():
    """Authentic 1990s Vietnamese 15x15cm glazed pale hospital ceramic wall tiles (Lab, Morgue, WC, Kitchen)."""
    N = 1024
    tiles = 8  # 8x8 per tile repeat (~1.2m)
    yy, xx = np.mgrid[0:N, 0:N]
    step = N // tiles
    gx = np.minimum(xx % step, step - (xx % step))
    gy = np.minimum(yy % step, step - (yy % step))
    grout = np.clip(1.0 - np.minimum(gx, gy) / 4.2, 0.0, 1.0)
    bevel = np.clip((np.minimum(gx, gy) - 3.0) / 8.0, 0.0, 1.0)

    # Per-tile subtle shade variation
    tx = (xx // step).astype(np.int32)
    ty = (yy // step).astype(np.int32)
    rng = np.random.default_rng(2205)
    tvar = rng.uniform(-0.025, 0.025, (tiles, tiles)).astype(np.float32)[ty, tx]
    fbm = tileable_fbm(N, 4, 4, seed=2206)
    grime = tileable_fbm(N, 4, 8, seed=2207)

    h = 0.72 * bevel - 0.35 * grout + 0.04 * fbm

    # Layer B (clean glossy white-mint hospital ceramic)
    col_b = np.stack([
        0.79 + tvar - 0.04 * fbm,
        0.85 + tvar - 0.03 * fbm,
        0.83 + tvar - 0.03 * fbm,
    ], axis=-1)
    grout_b = np.array([0.52, 0.56, 0.54], dtype=np.float32)
    col_b = col_b * (1.0 - grout[..., None]) + grout_b * grout[..., None]
    ao_b = np.clip(0.96 - grout * 0.34, 0.52, 1.0)
    sm_b = np.clip(0.76 * (1.0 - grout) + 0.16 * grout - 0.06 * fbm, 0.12, 0.84)
    save_pbr("LabCeramicTileB", col_b, h, np.zeros((N, N), np.float32), ao_b, sm_b, n_str=3.0)

    # Layer R (aged 2012 damp yellowed grout & water film)
    stain = np.clip((grime - 0.42) * 2.2, 0.0, 1.0)
    col_r = np.stack([
        0.60 + tvar - 0.14 * stain,
        0.65 + tvar - 0.13 * stain,
        0.62 + tvar - 0.15 * stain,
    ], axis=-1)
    grout_r = np.array([0.24, 0.27, 0.23], dtype=np.float32)
    col_r = col_r * (1.0 - grout[..., None]) + grout_r * grout[..., None]
    ao_r = np.clip(0.90 - grout * 0.48 - stain * 0.16, 0.32, 1.0)
    sm_r = np.clip(0.58 * (1.0 - grout) + 0.12 * grout - stain * 0.22, 0.10, 0.72)
    save_pbr("LabCeramicTileR", col_r, h, np.zeros((N, N), np.float32), ao_r, sm_r, n_str=3.4)


def bake_b1_soot_plaster():
    """Subtle post-2005 fire smoke-stratified damp basement plaster for B1 LOC09/11/12."""
    N = 1024
    fbm1 = tileable_fbm(N, 5, 4, seed=2301)
    fbm2 = tileable_fbm(N, 4, 16, seed=2302)
    streak = tileable_fbm(N, 4, 6, seed=2303)
    h = 0.55 * fbm1 + 0.35 * fbm2 + 0.10 * streak
    soot = np.clip((fbm1 * 0.65 + streak * 0.35 - 0.44) * 2.5, 0.0, 1.0)
    col = np.stack([
        0.46 - 0.22 * soot + 0.05 * fbm2,
        0.48 - 0.23 * soot + 0.05 * fbm2,
        0.45 - 0.21 * soot + 0.05 * fbm2,
    ], axis=-1)
    ao = np.clip(0.86 - soot * 0.28, 0.36, 1.0)
    sm = np.clip(0.22 - soot * 0.12 + 0.08 * fbm2, 0.06, 0.34)
    save_pbr("B1SootPlasterR", col, h, np.zeros((N, N), np.float32), ao, sm, n_str=2.8)


def bake_decals():
    """Bake 2 new 1024^2 RGBA+Normal DBuffer decals: B1FireSoot & DrainStain."""
    N = 1024
    yy, xx = np.mgrid[0:N, 0:N]
    u = xx / (N - 1.0)
    v = yy / (N - 1.0)

    # 1) B1FireSoot: upward billowing smoke plume stain (darkest at bottom-center/top-plume, feathered edges)
    n1 = tileable_fbm(N, 5, 4, seed=2401)
    n2 = tileable_fbm(N, 4, 12, seed=2402)
    rad = np.sqrt(((u - 0.5) * 2.15) ** 2 + ((v - 0.38) * 1.95) ** 2)
    plume = np.clip(1.0 - rad + (n1 - 0.5) * 0.52 + (n2 - 0.5) * 0.24, 0.0, 1.0)
    alpha = np.clip((plume ** 1.35) * 0.86, 0.0, 1.0)
    rgb = np.stack([
        0.07 + 0.05 * n2,
        0.065 + 0.045 * n2,
        0.06 + 0.04 * n2,
    ], axis=-1)
    rgba = np.concatenate([rgb, alpha[..., None]], axis=-1)
    Image.fromarray(np.clip(rgba * 255, 0, 255).astype(np.uint8), "RGBA").save(TEX_DIR / "B1FireSoot.png")
    height_to_normal(n2 * alpha, 1.8).save(TEX_DIR / "B1FireSoot_Normal.png")
    print("  [DECAL] B1FireSoot")

    # 2) DrainStain: damp mineral/oil ring & runoff around outdoor storm drains and B1 sumps
    n3 = tileable_fbm(N, 5, 6, seed=2403)
    n4 = tileable_fbm(N, 4, 16, seed=2404)
    r2 = np.sqrt(((u - 0.5) * 2.05) ** 2 + ((v - 0.5) * 2.05) ** 2)
    ring = np.clip(1.0 - r2 + (n3 - 0.5) * 0.45, 0.0, 1.0)
    a2 = np.clip((ring ** 1.2) * 0.84, 0.0, 1.0)
    rgb2 = np.stack([
        0.10 + 0.07 * n4,
        0.12 + 0.08 * n4,
        0.09 + 0.06 * n4,
    ], axis=-1)
    rgba2 = np.concatenate([rgb2, a2[..., None]], axis=-1)
    Image.fromarray(np.clip(rgba2 * 255, 0, 255).astype(np.uint8), "RGBA").save(TEX_DIR / "DrainStain.png")
    height_to_normal(n4 * a2, 2.2).save(TEX_DIR / "DrainStain_Normal.png")
    print("  [DECAL] DrainStain")


def draw_centered(draw: ImageDraw.ImageDraw, box, text: str, font, fill, line_gap: int = 6):
    x0, y0, x1, y1 = box
    lines = text.split("\n")
    sizes = [draw.textbbox((0, 0), ln, font=font) for ln in lines]
    hs = [b[3] - b[1] for b in sizes]
    th = sum(hs) + line_gap * (len(lines) - 1)
    y = (y0 + y1) / 2 - th / 2
    for ln, b, h in zip(lines, sizes, hs):
        w = b[2] - b[0]
        draw.text(((x0 + x1) / 2 - w / 2, y - b[1]), ln, font=font, fill=fill)
        y += h + line_gap


def make_plaque(path: Path, w: int, h: int, bg, border, title: str, sub: str = "", title_col=(246, 248, 244), sub_col=(216, 228, 222), red_cross: bool = False):
    img = Image.new("RGB", (w, h), bg)
    d = ImageDraw.Draw(img)
    pad = max(8, min(w, h) // 18)
    d.rectangle([pad, pad, w - pad, h - pad], outline=border, width=max(3, pad // 2))
    x_left = pad + 18
    if red_cross:
        cx, cy = pad + h // 2 - 4, h // 2
        arm = int(h * 0.25)
        thk = max(10, arm // 2)
        d.rectangle([cx - arm, cy - thk, cx + arm, cy + thk], fill=(196, 36, 32))
        d.rectangle([cx - thk, cy - arm, cx + thk, cy + arm], fill=(196, 36, 32))
        x_left = cx + arm + 18
    if sub:
        draw_centered(d, (x_left, pad + 8, w - pad - 14, int(h * 0.62)), title, fnt(max(24, int(h * 0.28)), True), title_col)
        draw_centered(d, (x_left, int(h * 0.58), w - pad - 14, h - pad - 8), sub, fnt(max(16, int(h * 0.16)), False), sub_col)
    else:
        draw_centered(d, (x_left, pad + 8, w - pad - 14, h - pad - 8), title, fnt(max(26, int(h * 0.34)), True), title_col)
    # Subtle enamel wear
    arr = np.asarray(img, dtype=np.float32)
    rng = np.random.default_rng(abs(hash(path.name)) % 100000)
    noise = rng.normal(0, 2.2, arr.shape)
    out = Image.fromarray(np.clip(arr + noise, 0, 255).astype(np.uint8), "RGB")
    out.save(path)


def bake_signage_and_prints():
    """Generate authentic Vietnamese 1987-2012 An Sinh hospital room plaques, boards & print sheets."""
    # Standalone Unity Sign textures (loaded directly by HospitalAuthoring.Sign / Flat)
    ENAMEL_BLUE = (24, 62, 108)
    ENAMEL_GREEN = (22, 78, 56)
    CRIMSON = (146, 26, 24)
    CREAM = (232, 228, 212)
    WARN_YEL = (218, 174, 34)
    INK = (24, 30, 34)

    signs = [
        ("Sign_KB_Registration", 1024, 256, ENAMEL_BLUE, CREAM, "TIẾP ĐÓN · THU NGÂN · BẢO HIỂM Y TẾ", "PHÁT SỐ THỨ TỰ KHÁM BỆNH · GIỜ LÀM VIỆC 07:00 – 16:30", (246, 248, 246), (200, 222, 242), True),
        ("Sign_KB_Lab", 768, 224, ENAMEL_BLUE, CREAM, "KHOA XÉT NGHIỆM · LẤY MẪU", "HUYẾT HỌC · SINH HÓA · NƯỚC TIỂU (TẦNG 2)", (246, 248, 246), (200, 222, 242), False),
        ("Sign_KB_Clinics", 768, 224, ENAMEL_GREEN, CREAM, "PHÒNG KHÁM CHUYÊN KHOA", "NỘI · NGOẠI · NHI · TAI MŨI HỌNG · SẢN", (246, 248, 246), (206, 232, 218), False),
        ("Sign_KD_Trauma", 768, 224, CRIMSON, CREAM, "PHÒNG CẤP CỨU HỒI SỨC", "TIẾP NHẬN CẤP CỨU 24/24 · KHÔNG PHẬN SỰ MIỄN VÀO", (252, 246, 244), (244, 214, 210), True),
        ("Sign_KD_XRayWarn", 768, 256, WARN_YEL, (26, 24, 20), "PHÒNG CHỤP X-QUANG · CẢNH BÁO TIA X", "PHỤ NỮ CÓ THAI BÁO BÁC SĨ · ĐÈN ĐỎ SÁNG KHÔNG MỞ CỬA", (24, 22, 18), (64, 36, 18), False),
        ("Sign_KE_BriefingHall", 1024, 256, (124, 28, 26), (226, 194, 96), "BỆNH VIỆN ĐA KHOA AN SINH · HỘI TRƯỜNG GIAO BAN", "ĐOÀN KẾT · Y ĐỨC · VÌ SỨC KHỎE CỘNG ĐỒNG", (246, 224, 134), (242, 236, 216), False),
        ("Sign_KF_OxygenWarn", 768, 256, WARN_YEL, CRIMSON, "TRẠM OXY TRUNG TÂM · CẤM LỬA", "KHU VỰC KHÍ ÁP LỰC CAO · CẤM HÚT THUỐC & TIA LỬA", (156, 22, 20), (32, 28, 22), False),
        ("Sign_KF_Transformer", 768, 256, WARN_YEL, CRIMSON, "TRẠM BIẾN ÁP 250kVA · ĐIỆN CAO THẾ", "NGUY HIỂM CHẾT NGƯỜI · CẤM ĐẾN GẦN", (156, 22, 20), (24, 22, 18), False),
        ("Sign_KF_Waste", 768, 224, (44, 98, 52), WARN_YEL, "KHU LƯU GIỮ CHẤT THẢI Y TẾ", "PHÂN LOẠI TÚI VÀNG (LÂY NHIỄM) · TÚI XANH (SINH HOẠT)", (246, 248, 240), (242, 222, 124), False),
        ("Sign_CourtyardCanteen", 768, 224, (32, 86, 108), CREAM, "QUẦY NƯỚC SÔI · CĂNG-TIN BỆNH VIỆN", "PHỤC VỤ BỆNH NHÂN & NGƯỜI NHÀ 05:30 – 21:00", (248, 246, 238), (208, 232, 238), False),
        ("Sign_B1_WingC_Warn", 768, 256, (112, 32, 28), (226, 214, 184), "KHU C · KHU LƯU BỆNH TẠM THỜI (B1)", "CỬA KHÓA NGOÀI · CHỈ MỞ KHI CÓ LỆNH TRỰC BAN", (246, 240, 228), (232, 200, 192), False),
        ("Sign_B1_Morgue", 768, 224, (44, 54, 62), (210, 216, 212), "NHÀ ĐẠI THỂ · KHU BẢO QUẢN TỬ THI", "LỐI DỊCH VỤ PHÍA TÂY · PHẬN SỰ HẬU CẦN", (238, 242, 238), (190, 204, 208), False),
        ("Sign_LOC08_Director", 768, 224, (64, 42, 24), (214, 184, 110), "PHÒNG GIÁM ĐỐC BỆNH VIỆN", "BAN GIÁM ĐỐC · TIẾP KHÁCH & HÀNH CHÍNH TẦNG 3", (246, 226, 152), (226, 214, 188), False),
        ("Sign_LOC07_Archive", 768, 224, ENAMEL_GREEN, CREAM, "KHO LƯU TRỮ HỒ SƠ BỆNH ÁN · TẦNG 3", "CHỈ CÁN BỘ KẾ HOẠCH TỔNG HỢP & TRỰC BAN ĐƯỢC VÀO", (246, 248, 242), (206, 226, 214), False),
    ]
    for name, w, h, bg, bd, t, s, tc, sc, rc in signs:
        make_plaque(TEX_DIR / f"{name}.png", w, h, bg, bd, t, s, tc, sc, rc)
        make_plaque(PRINT_DIR / f"{name}.png", w, h, bg, bd, t, s, tc, sc, rc)
    print(f"  [SIGNS] {len(signs)} Vietnamese hospital plaques baked")

    # Readable PZ04 Schedule Board (replaces blank Paper cube in LOC06!)
    def make_pz04_schedule(path: Path):
        img = Image.new("RGB", (1024, 768), (236, 230, 212))
        d = ImageDraw.Draw(img)
        d.rectangle([16, 16, 1008, 752], outline=(36, 74, 58), width=6)
        d.rectangle([28, 28, 996, 118], fill=(28, 76, 58))
        draw_centered(d, (28, 28, 996, 118), "LỊCH ĐẨY XE THUỐC CA ĐÊM · KHU B (TẦNG 2)\nBỆNH VIỆN ĐA KHOA AN SINH · ÁP DỤNG THÁNG 11/2005", fnt(28, True), (246, 248, 242))
        rows = [
            ("ĐIỂM DỪNG", "VỊ TRÍ HÀNH LANG", "GIỜ CẤP PHÁT", "GHI CHÚ ĐIỀU DƯỠNG"),
            ("Điểm 1", "Trạm Điều dưỡng Khu B (LOC05)", "21:30 · 01:30", "Đối chiếu sổ y lệnh ca trực"),
            ("Điểm 2", "Buồng P.207 – P.208 (Cánh Đông)", "22:00 · 02:00", "Kiểm tra dây truyền dịch & sốt"),
            ("Điểm 3", "Buồng P.201 – P.206 (Cánh Nam)", "22:30 · 02:30", "Khóa xe về Phòng trực LOC06"),
            ("LƯU Ý", "Khi cửa G03 đóng / có ca chuyển tuyến:", "Đổi tuyến B→A", "Báo Trạm trực trước khi đẩy xe"),
        ]
        y = 148
        cols = [36, 200, 560, 740, 988]
        for idx, r in enumerate(rows):
            rh = 84 if idx == 0 else 108
            bg = (212, 224, 216) if idx == 0 else ((244, 238, 224) if idx % 2 else (234, 230, 218))
            if idx == 4:
                bg = (246, 226, 218)
            d.rectangle([cols[0], y, cols[-1], y + rh], fill=bg, outline=(72, 86, 78), width=2)
            for ci in range(4):
                d.line([(cols[ci], y), (cols[ci], y + rh)], fill=(72, 86, 78), width=2)
                draw_centered(d, (cols[ci] + 6, y + 6, cols[ci + 1] - 6, y + rh - 6), r[ci], fnt(22 if idx == 0 else 20, idx == 0 or ci == 0), (140, 28, 24) if idx == 4 and ci == 0 else INK)
            y += rh
        img.save(path)

    make_pz04_schedule(TEX_DIR / "Sign_PZ04_ScheduleBoard.png")
    make_pz04_schedule(PRINT_DIR / "Sign_PZ04_ScheduleBoard.png")

    # Readable PZ04 Ward Status Board (replaces blank Paper cube in LOC05!)
    def make_pz04_wardboard(path: Path):
        img = Image.new("RGB", (1024, 768), (236, 238, 232))
        d = ImageDraw.Draw(img)
        d.rectangle([16, 16, 1008, 752], outline=(28, 74, 92), width=6)
        d.rectangle([28, 28, 996, 114], fill=(26, 72, 90))
        draw_centered(d, (28, 28, 996, 114), "BẢNG TÌNH TRẠNG BUỒNG BỆNH · KHU B (TẦNG 2)\nTỔNG SỐ: 08 BUỒNG CHUẨN · CẬP NHẬT CA TRỰC 18/11/2005", fnt(26, True), (246, 248, 246))
        wards = [
            ("P.201 (Nam)", "4/4 G · Ổn định"), ("P.202 (Nam)", "3/4 G · 1 xuất viện"),
            ("P.203 (Nam)", "4/4 G · Theo dõi"), ("P.204 (Nam)", "2/4 G · Trống 2"),
            ("P.205 (Giữa)", "3/4 G · Hậu phẫu"), ("P.206 (Giữa)", "4/4 G · Sốt siêu vi"),
            ("P.207 (Đông)", "3/4 G · Truyền dịch"), ("P.208 (Đông)", "2/4 G · Chờ vệ sinh"),
        ]
        for idx, (wn, ws) in enumerate(wards):
            col = idx % 2
            row = idx // 2
            x0 = 42 + col * 480
            y0 = 142 + row * 142
            d.rectangle([x0, y0, x0 + 460, y0 + 124], fill=(246, 246, 240), outline=(66, 84, 88), width=3)
            d.rectangle([x0, y0, x0 + 175, y0 + 124], fill=(214, 228, 224), outline=(66, 84, 88), width=2)
            draw_centered(d, (x0 + 6, y0 + 8, x0 + 170, y0 + 116), wn, fnt(26, True), (20, 62, 74))
            draw_centered(d, (x0 + 184, y0 + 8, x0 + 452, y0 + 116), ws, fnt(24, False), INK)
        img.save(path)

    make_pz04_wardboard(TEX_DIR / "Sign_PZ04_WardStatusBoard.png")
    make_pz04_wardboard(PRINT_DIR / "Sign_PZ04_WardStatusBoard.png")

    # Hospital Union & Public Rules Bulletin Board (for Courtyard K-B/K-A Plaza!)
    def make_bulletin(path: Path):
        img = Image.new("RGB", (1024, 768), (38, 72, 54))
        d = ImageDraw.Draw(img)
        d.rectangle([18, 18, 1006, 750], outline=(196, 168, 108), width=8)
        d.rectangle([34, 34, 990, 126], fill=(142, 30, 26))
        draw_centered(d, (34, 34, 990, 126), "BẢNG TIN BỆNH VIỆN ĐA KHOA AN SINH\nNỘI QUY KHÁM CHỮA BỆNH · LỊCH TRỰC & THÔNG BÁO CÔNG ĐOÀN", fnt(27, True), (248, 232, 152))
        sheets = [
            (54, 156, 354, 444, "NỘI QUY THĂM BỆNH", "1. Giờ thăm:\nSáng 11:00–13:00\nChiều 16:30–20:30\n2. Giữ yên lặng,\nkhông hút thuốc.\n3. Mỗi giường tối đa\n01 người nhà."),
            (378, 156, 678, 444, "QUY TRÌNH KHÁM BỆNH", "Bước 1: Lấy số tại\nSảnh Khối K-B.\nBước 2: Đóng viện phí\nhoặc xuất trình BHYT.\nBước 3: Khám & XN.\nBước 4: Lĩnh thuốc."),
            (702, 156, 970, 444, "ĐƯỜNG DÂY NÓNG", "Cấp cứu 24/24:\nCổng Đông (Khối K-D)\n\nTrực đêm 21h–06h:\nCổng Phụ (Khối K-A)\n\nBan Giám đốc:\nTầng 3 Khối K-A"),
            (54, 468, 502, 722, "THÔNG BÁO TIÊM CHỦNG & VỆ SINH", "• Lịch tiêm chủng mở rộng: Thứ 4 hàng tuần (07:30–11:00) tại Phòng Tiêm Khối K-A.\n• Giữ gìn vệ sinh khuôn viên, phân loại rác thải y tế đúng nơi quy định."),
            (526, 468, 970, 722, "THÔNG BÁO CẤP NƯỚC SÔI", "• Bệnh nhân và người nhà lấy nước sôi miễn phí tại Quầy Nước sôi sân trước Khối K-B.\n• Không tự đun nấu bằng bếp dầu/điện trong buồng bệnh nội trú."),
        ]
        for x0, y0, x1, y1, head, body in sheets:
            d.rectangle([x0, y0, x1, y1], fill=(238, 234, 218), outline=(92, 86, 74), width=3)
            d.rectangle([x0, y0, x1, y0 + 46], fill=(28, 70, 102))
            draw_centered(d, (x0 + 6, y0 + 4, x1 - 6, y0 + 44), head, fnt(18, True), (248, 248, 244))
            d.text((x0 + 16, y0 + 58), body, font=fnt(19, False), fill=INK, spacing=6)
        img.save(path)

    make_bulletin(TEX_DIR / "Sign_HospitalBulletin.png")
    make_bulletin(PRINT_DIR / "Sign_HospitalBulletin.png")

    # Upgrade Sign_CampusMap.png (Campus V2.0 directory graphic on LOC01 directory kiosk!)
    def make_campus_map(path: Path):
        img = Image.new("RGB", (1024, 768), (242, 240, 232))
        d = ImageDraw.Draw(img)
        d.rectangle([12, 12, 1012, 756], outline=(26, 62, 82), width=6)
        d.rectangle([20, 20, 1004, 104], fill=(24, 68, 86))
        draw_centered(d, (20, 20, 1004, 104), "SƠ ĐỒ CHỈ DẪN KHUÔN VIÊN · BỆNH VIỆN ĐA KHOA AN SINH\nTHÀNH LẬP 1987 · 06 KHỐI CHỨC NĂNG & 04 LUỒNG TIẾP CẬN", fnt(26, True), (246, 248, 244))
        # Draw schematic blocks cleanly
        blocks = [
            (72, 340, 248, 600, (198, 222, 242), "KHỐI K-B (2F)\nKHÁM NGOẠI TRÚ\nThu ngân · Nhà thuốc\nXét nghiệm CLS"),
            (288, 286, 560, 564, (192, 222, 198), "KHỐI K-A (3F + B1)\nNHÀ CHÍNH 1987\nTrực đêm · P.101–102\nNội trú Khu B · Ban GĐ"),
            (590, 380, 868, 536, (244, 206, 204), "KHỐI K-D (1F)\nKHOA CẤP CỨU\nHồi sức · Tiểu phẫu\nX-Quang · Mái đón xe"),
            (630, 140, 910, 316, (198, 230, 220), "KHỐI K-C (3F)\nĐIỀU TRỊ NỘI TRÚ\nKhoa Nội · Ngoại · Sản"),
            (60, 148, 224, 304, (234, 224, 196), "KHỐI K-E (2F)\nHÀNH CHÍNH\nKHTH · Kế toán\nHội trường"),
            (288, 134, 548, 240, (218, 214, 208), "KHỐI K-F · HẬU CẦN\nBếp · Giặt · Nồi hơi · Đài nước"),
        ]
        for x0, y0, x1, y1, col, lbl in blocks:
            d.rectangle([x0, y0, x1, y1], fill=col, outline=(36, 44, 48), width=3)
            draw_centered(d, (x0 + 6, y0 + 6, x1 - 6, y1 - 6), lbl, fnt(18, True), INK)
        # Covered bridges & markers
        d.rectangle([248, 444, 288, 474], fill=(216, 222, 228), outline=INK, width=2)
        d.rectangle([560, 250, 630, 280], fill=(216, 222, 228), outline=INK, width=2)
        # Red "BẠN ĐANG Ở ĐÂY" dot at LOC01 Courtyard
        d.ellipse([412, 604, 438, 630], fill=(202, 34, 30), outline=(255, 255, 255), width=3)
        d.text((448, 604), "BẠN ĐANG Ở ĐÂY (CỔNG PHỤ TRỰC ĐÊM)", font=fnt(18, True), fill=(176, 28, 24))
        # Bottom gate strip
        gates = [
            (72, 668, 280, 730, (36, 98, 168), "CỔNG CHÍNH (G1)\nKhám Ngoại trú"),
            (310, 668, 540, 730, (36, 108, 62), "CỔNG PHỤ (G2)\nTrực đêm 21h–06h"),
            (570, 668, 790, 730, (176, 36, 32), "CỔNG CẤP CỨU (G3)\nXe Cứu thương 24/24"),
            (814, 668, 988, 730, (132, 88, 32), "CỔNG BẮC (G4)\nHậu cần & Đại thể"),
        ]
        for x0, y0, x1, y1, col, lbl in gates:
            d.rounded_rectangle([x0, y0, x1, y1], radius=6, fill=col)
            draw_centered(d, (x0 + 4, y0 + 4, x1 - 4, y1 - 4), lbl, fnt(16, True), (250, 250, 248))
        img.save(path)

    make_campus_map(TEX_DIR / "Sign_CampusMap.png")
    make_campus_map(PRINT_DIR / "Sign_CampusMap.png")
    print("  [PRINTS] PZ04 boards, Hospital Bulletin & upgraded CampusMap baked")


if __name__ == "__main__":
    print("=== Baking Campus V2.0 PBR Surfaces, Decals & Signage ===")
    bake_b1_concrete_pit()
    bake_lab_ceramic_tile()
    bake_b1_soot_plaster()
    bake_decals()
    bake_signage_and_prints()
    print("=== Campus V2.0 Surfaces & Signage Complete ===")
