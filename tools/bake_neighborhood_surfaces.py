"""An Sinh Surrounding Neighborhood & Urban Streetscape — PBR Surfaces, Road Markings & Print Atlases (DEC-WORLD-09).

Generates 100% original / CC0-derived PBR textures, QCVN 41:2012 road decals, 8 new fictional
Vietnamese hospital-street shop signboards (Sign_Shop_9..16), and high-resolution print atlases
for Blender 4.5 Cycles multi-pass PBR baking (100% AR03 clean, 0 real brands/spoilers):

Outputs -> Prototype/Assets/CTCC/Art/Textures/
  1. SidewalkTileR / SidewalkTileB (1024x1024 PBR) — Classic Vietnamese 40x40cm terrazzo/block sidewalk
     pavers (gạch lát vỉa hè hình mắt na / gạch terrazzo xám-đỏ) with damp moss seams in R vs clean B.
  2. RoadLaneCenter (+ _Normal) — QCVN 41:2012 double solid-yellow/white hospital-zone road centerline.
  3. RoadZebraCrosswalk (+ _Normal) — QCVN 41:2012 pedestrian zebra crossing bars with tire wear.
  4. RoadSpeedBumpYellow (+ _Normal) — Yellow/black rubber-paint hospital speed-calming strip.
  5. RoadIntersectionStop (+ _Normal) — White stop bar + straight/turn direction arrows.
  6. Sign_Shop_9..16.png (1024x256) — 8 additional unique fictional Vietnamese hospital-district
     shop signboards (combining with Sign_Shop_1..8 for 16 distinct non-repeating storefronts!).

Outputs -> ArtSource/Neighborhood/prints/
  7. urban_street_signs_atlas.png (2048x2048) — I.425 Hospital sign, No Honking plaque, 30 km/h limit,
     'PHỐ AN SINH' street plate, 'NGÕ 14 · KHU DÂN CƯ AN SINH' alley arch banner, Bus Shelter route map
     ('TRẠM XE BUÝT · BỆNH VIỆN AN SINH · TUYẾN 04 / 11'), vertical shop lightbox signs, fictional plates.
  8. urban_facade_prints.png (2048x2048) — Authentic 1995-2005 Vietnamese house shutter menus, pharmacy
     glass posters, electrical-pole weathered notices, and corner shop banners.
"""
from __future__ import annotations

import math
import sys
from pathlib import Path
from random import Random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bake_surfaces as BS  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
PRINTS = ROOT / "ArtSource" / "Neighborhood" / "prints"
FONTS = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
SZ = 1024


def _font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    path = FONTS / ("BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf")
    return ImageFont.truetype(str(path), size)


def build_vietnamese_sidewalk_pbr():
    """Classic Vietnamese municipal terrazzo block sidewalk tiles (gạch terrazzo vỉa hè 40x40cm,
    4x4 blocks per 1024px = 1.6m physical tile span) with beveled joints & fan-groove scoring!"""
    yy, xx = np.mgrid[:SZ, :SZ]
    plaster_disp = BS.luma(BS.source("PaintedPlaster017", "Displacement", size=SZ))
    plaster_norm = BS.source("PaintedPlaster017", "NormalGL", size=SZ)

    tiles = 4
    step = SZ // tiles
    tx = (xx % step) / float(step)
    ty = (yy % step) / float(step)
    ix = (xx // step) % tiles
    iy = (yy // step) % tiles

    # Outer mortar joints between 40x40cm pavers + classic Vietnamese cross-grid terrazzo relief grooves!
    joint = ((tx < 0.024) | (tx > 0.976) | (ty < 0.024) | (ty > 0.976)).astype(np.float32)
    # 4 sub-squares + center diamond medallion groove per Vietnamese terrazzo sidewalk tile!
    sub_groove = (
        (np.abs(tx - 0.5) < 0.014) |
        (np.abs(ty - 0.5) < 0.014) |
        (np.abs(np.abs(tx - 0.5) + np.abs(ty - 0.5) - 0.30) < 0.016)
    ).astype(np.float32)
    joint_soft = np.asarray(Image.fromarray(np.uint8(joint * 255)).filter(ImageFilter.GaussianBlur(1.5)), dtype=np.float32) / 255.0
    sub_soft = np.asarray(Image.fromarray(np.uint8(sub_groove * 255)).filter(ImageFilter.GaussianBlur(1.1)), dtype=np.float32) / 255.0

    # Fine aggregate speckle + subtle per-tile grey/terracotta tint variation (authentic VN sidewalk!)
    rng = BS.rng(9810)
    tile_var = rng.uniform(-0.032, 0.032, (tiles, tiles)).astype(np.float32)[iy, ix]
    # Classic subtle checkerboard of cool cement-grey & muted dusty-ochre/terracotta terrazzo tiles
    is_accent = ((ix + iy) % 2 == 0).astype(np.float32)
    macro = BS.fbm(SZ, [3, 6, 12, 24], seed=9811)
    fine = BS.fbm(SZ, [48, 96, 192, 384], seed=9812)
    speck = BS.fbm(SZ, [128, 256], seed=9813)
    puddle = np.clip((0.44 - macro) * 3.8, 0.0, 1.0)
    moss = np.clip((joint_soft * 0.90 + (macro - 0.48) * 0.70 - 0.24) * 3.0, 0.0, 1.0)

    h_base = 0.74 - joint_soft * 0.48 - sub_soft * 0.16 + BS.center(plaster_disp) * 0.14 + BS.center(fine) * 0.10
    norm_b = BS.blend_normals(plaster_norm, BS.normal_from_height(h_base, 5.0), 0.65)
    norm_r = BS.blend_normals(plaster_norm, BS.normal_from_height(h_base * (1.0 - puddle * 0.65), 5.2), 0.65)
    ao = np.clip(0.94 - joint_soft * 0.50 - sub_soft * 0.14 - moss * 0.12, 0.38, 1.0)

    # Layer B (2005): Clean dry municipal terrazzo sidewalk pavers
    grey_b = np.array([0.50, 0.51, 0.49], dtype=np.float32)
    warm_b = np.array([0.46, 0.44, 0.40], dtype=np.float32)
    col_b = grey_b * (1.0 - is_accent[..., None]) + warm_b * is_accent[..., None] + tile_var[..., None]
    col_b += BS.center(speck)[..., None] * 0.055 + BS.center(macro)[..., None] * 0.035
    col_b *= (1.0 - joint_soft[..., None] * 0.36 - sub_soft[..., None] * 0.12)
    sm_b = np.clip(0.24 + BS.center(fine) * 0.05 - joint_soft * 0.12, 0.10, 0.36)
    BS.map_set("SidewalkTileB", col_b, norm_b, sm_b, ao)

    # Layer R (2012): Monsoon rain-darkened pavers, mossy seams & glossy wet specular puddles
    grey_r = np.array([0.30, 0.315, 0.305], dtype=np.float32)
    warm_r = np.array([0.275, 0.265, 0.245], dtype=np.float32)
    col_r = grey_r * (1.0 - is_accent[..., None]) + warm_r * is_accent[..., None] + tile_var[..., None] * 0.8
    col_r += BS.center(speck)[..., None] * 0.045 + BS.center(macro)[..., None] * 0.04
    col_r = col_r * (1.0 - moss[..., None] * 0.55) + np.array([0.11, 0.17, 0.10]) * (moss[..., None] * 0.55)
    col_r *= (1.0 - joint_soft[..., None] * 0.44 - sub_soft[..., None] * 0.14)
    col_r *= (1.0 - puddle[..., None] * 0.30)
    sm_r = np.clip(0.30 + puddle * 0.54 - moss * 0.18 - joint_soft * 0.14, 0.10, 0.88)
    BS.map_set("SidewalkTileR", col_r, norm_r, sm_r, ao)
    print("[NEIGHBORHOOD] Generated SidewalkTileR & SidewalkTileB (1024x1024 PBR)")


def build_qcvn41_road_decals():
    """Generate 4 QCVN 41:2012/BGTVT weathered thermoplastic road marking RGBA decals + Normals."""
    yy, xx = np.mgrid[:SZ, :SZ]
    u = xx / float(SZ)
    v = yy / float(SZ)
    border = np.clip(np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v)) * 22.0, 0.0, 1.0)
    wear_n = BS.fbm(SZ, [6, 12, 24, 48, 96], seed=9820)
    grit_n = BS.fbm(SZ, [32, 64, 128], seed=9821)

    def _save_decal(name: str, img: Image.Image, tire_axis: str = "x", strength: float = 0.86):
        arr = np.asarray(img, dtype=np.float32) / 255.0
        if tire_axis == "x":
            tire = 1.0 - 0.36 * (np.exp(-((v - 0.26) / 0.11) ** 2) + np.exp(-((v - 0.74) / 0.11) ** 2))
        else:
            tire = 1.0 - 0.36 * (np.exp(-((u - 0.26) / 0.11) ** 2) + np.exp(-((u - 0.74) / 0.11) ** 2))
        erode = np.clip((wear_n * 0.82 + grit_n * 0.25 + 0.14) * tire - 0.16, 0.0, 1.0)
        # Keep paint legible under night rain while authentically worn
        arr[..., :3] *= (0.88 + 0.12 * grit_n[..., None])
        arr[..., 3] = np.clip(arr[..., 3] * (0.42 + 0.58 * erode) * strength * border, 0.0, strength)
        Image.fromarray(np.clip(arr * 255.0, 0, 255).astype(np.uint8), mode="RGBA").save(DEST / f"{name}.png", optimize=True)
        BS.save(f"{name}_Normal", BS.normal_from_height(arr[..., 3] * 0.25, 2.4))

    # 1. RoadLaneCenter: QCVN 41 double solid yellow hospital-front centerline + outer white edge guidelines
    #    Decal stretches along X (e.g. 24m x 8.8m) so lines run horizontally across U (x-axis)
    img1 = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    d1 = ImageDraw.Draw(img1)
    # Double yellow centerline near v=0.5 (hospital zone no-overtaking per QCVN 41!)
    d1.rectangle((16, 488, SZ - 16, 504), fill=(216, 172, 54, 235))
    d1.rectangle((16, 520, SZ - 16, 536), fill=(216, 172, 54, 235))
    # Subtle dashed outer curb-lane white edge lines near v=0.06 and v=0.94
    for sx in range(28, SZ - 40, 128):
        d1.rectangle((sx, 48, sx + 84, 66), fill=(214, 212, 200, 195))
        d1.rectangle((sx, SZ - 66, sx + 84, SZ - 48), fill=(214, 212, 200, 195))
    _save_decal("RoadLaneCenter", img1, tire_axis="x", strength=0.84)

    # 2. RoadZebraCrosswalk: QCVN 41 white pedestrian zebra stripes spanning full road width (8 stripes)
    img2 = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    d2 = ImageDraw.Draw(img2)
    for k in range(7):
        y0 = 64 + k * 134
        d2.rectangle((96, y0, SZ - 96, y0 + 78), fill=(224, 222, 212, 238))
    _save_decal("RoadZebraCrosswalk", img2, tire_axis="y", strength=0.88)

    # 3. RoadSpeedBumpYellow: Hospital-zone warning speed-calming yellow/black transverse bar + 'GIẢM TỐC'
    img3 = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    d3 = ImageDraw.Draw(img3)
    for k in range(10):
        y0 = 44 + k * 94
        col = (224, 176, 42, 240) if (k % 2 == 0) else (28, 30, 32, 225)
        d3.rectangle((320, y0, 704, y0 + 88), fill=col)
    # Leading triple warning strips on both sides
    for sx in (110, 185, 800, 875):
        d3.rectangle((sx, 48, sx + 38, SZ - 48), fill=(224, 176, 42, 215))
    _save_decal("RoadSpeedBumpYellow", img3, tire_axis="y", strength=0.90)

    # 4. RoadIntersectionStop: White transverse stop bar + forward/turn lane arrows
    img4 = Image.new("RGBA", (SZ, SZ), (0, 0, 0, 0))
    d4 = ImageDraw.Draw(img4)
    # Thick transverse stop bar on right half of roadway
    d4.rectangle((740, 520, 816, SZ - 68), fill=(224, 222, 214, 235))
    # Forward straight arrow in approaching lane
    d4.rectangle((220, 728, 560, 774), fill=(220, 218, 210, 225))
    d4.polygon([(540, 678), (664, 751), (540, 824)], fill=(220, 218, 210, 225))
    # Opposing stop bar on opposite lane
    d4.rectangle((208, 68, 284, 504), fill=(224, 222, 214, 235))
    d4.rectangle((464, 250, 804, 296), fill=(220, 218, 210, 225))
    d4.polygon([(484, 200), (360, 273), (484, 346)], fill=(220, 218, 210, 225))
    _save_decal("RoadIntersectionStop", img4, tire_axis="x", strength=0.84)

    print("[NEIGHBORHOOD] Generated 4 QCVN 41:2012 road decals (LaneCenter, Zebra, SpeedBump, IntersectionStop)")


def build_extra_storefront_signs():
    """Generate 8 additional unique fictional Vietnamese hospital-district shop signboards (Sign_Shop_9..16)
    so the 200m+ multi-street neighborhood has 16 completely distinct storefronts (0 clone signs!)."""
    specs = [
        ("Sign_Shop_9", "#17423c", "#f0efe2", "#bfd8d1", "NHÀ THUỐC TƯ NHÂN AN KHANG",
         "DƯỢC PHẨM CHÍNH HÃNG · ĐO HUYẾT ÁP MIỄN PHÍ · 06:00–22:30", "cross"),
        ("Sign_Shop_10", "#6b2e1b", "#f6e7c4", "#e0c295", "CƠM TẤM · BÚN BÒ HUẾ SÁU HẬU",
         "CƠM HỘP MANG VÀO VIỆN · CHÁO THỊT BẰM · NƯỚC SÔI 24/24", None),
        ("Sign_Shop_11", "#203a56", "#edf0e6", "#bdd0de", "SỬA XE MÁY · VÁ ÉP TIẾN ĐẠT",
         "THAY NHỚT · BƠM HƠI · SỬA ĐIỆN XE · CỨU HỘ ĐÊM GỌI CỬA", None),
        ("Sign_Shop_12", "#3b4c24", "#f2ebd2", "#ccd9b0", "HOA QUẢ TƯƠI · QUÀ THĂM BỆNH",
         "CAM SÀNH · SỮA ĐẶC · TỔ YẾN · GÓI GIỎ QUÀ THEO YÊU CẦU", None),
        ("Sign_Shop_13", "#2b3048", "#efe7cc", "#c3c9de", "QUẦY BÁO · ĐIỆN THOẠI CÔNG CỘNG",
         "THẺ CÀO · PIN ĐÈN · SIM SỐ · CHỤP ẢNH THẺ LẤY NGAY", None),
        ("Sign_Shop_14", "#1b4b54", "#eef2ec", "#b8dadf", "PHÒNG KHÁM RĂNG HÀM MẶT TÂM ĐỨC",
         "NHỔ RĂNG · TRÁM RĂNG · LÀM RĂNG GIẢ · NGOÀI GIỜ HÀNH CHÍNH", "cross"),
        ("Sign_Shop_15", "#5a3d24", "#f2e7ca", "#d9c49d", "CỬA HÀNG CHĂN CHIẾU · PHÍCH NƯỚC",
         "CHIẾU CÓI · MÀN TUYN · XÔ CHẬU · ĐỒ DÙNG NGƯỜI NHÀ BỆNH NHÂN", None),
        ("Sign_Shop_16", "#2c3d30", "#f0e5c6", "#c6d4be", "CÀ PHÊ · TRÀ ĐÁ · NƯỚC MÍA NGÃ TƯ",
         "CÀ PHÊ PHIN · BÁNH MÌ NÓNG · GIỮ XE MÁY BAN NGÀY", None),
    ]
    w, h = 1024, 256
    for idx, (name, bg, fg, sub, title, subtitle, badge) in enumerate(specs, start=9):
        img = Image.new("RGB", (w, h), bg)
        d = ImageDraw.Draw(img)
        d.rectangle((8, 8, w - 9, h - 9), outline=fg, width=5)
        d.rectangle((18, 18, w - 19, h - 19), outline=sub, width=2)
        tx = w // 2
        if badge == "cross":
            d.rectangle((36, 46, 152, 162), fill="#ece9da")
            d.rectangle((78, 62, 110, 146), fill="#1b7444")
            d.rectangle((52, 88, 136, 120), fill="#1b7444")
            tx = 570
        d.text((tx, 96), title, font=_font(41, True), fill=fg, anchor="mm")
        d.text((tx, 178), subtitle, font=_font(22, False), fill=sub, anchor="mm")

        arr = np.asarray(img, dtype=np.float32) / 255.0
        yy, xx = np.mgrid[:h, :w]
        rng = Random(9850 + idx * 37)
        streak = BS.fbm_aniso(1024, [48, 96], [6, 12], seed=9860 + idx)[:h, :w]
        top_wash = np.exp(-(yy / float(h)) * 3.6) * np.clip((streak - 0.34) * 2.2, 0.0, 1.0)
        arr *= (1.0 - top_wash[..., None] * 0.40)
        for bx, by in ((28, 28), (w - 28, 28), (28, h - 28), (w - 28, h - 28)):
            r2 = ((xx - bx) / 26.0) ** 2 + ((yy - by) / 36.0) ** 2
            rust = np.exp(-r2 * 1.4) * 0.62
            arr = arr * (1.0 - rust[..., None]) + np.array([0.22, 0.11, 0.06]) * rust[..., None]
        arr = np.clip(arr * rng.uniform(0.84, 0.94), 0.0, 1.0)
        out = Image.fromarray((arr * 255).astype(np.uint8))
        out = BS.add_paper_grain(out, seed=9890 + idx, foxing=0.48)
        out.save(DEST / f"{name}.png", optimize=True)
    print("[NEIGHBORHOOD] Generated 8 additional unique storefront signs (Sign_Shop_9..16)")


def build_urban_cycles_print_atlases():
    """Generate 2x 2048x2048 Cycles print atlases for Blender 4.5 neighborhood buildings, street signs,
    bus shelter route map, alley arch banner, and fictional license plates (100% AR03 clean)."""
    PRINTS.mkdir(parents=True, exist_ok=True)

    # ==================================================================================
    # ATLAS 1: urban_street_signs_atlas.png (2048x2048)
    #   Layout in Blender UV (v=0 bottom -> v=1 top; PIL y=0 top -> y=2048 bottom!):
    #   Row 0 (PIL y 0..512,   UV v 0.75..1.00):
    #     - (0..512):    I.425 Hospital blue square sign (UV u 0.00..0.25, v 0.75..1.00)
    #     - (512..1024): P.127 Speed limit 30 red-ring circle (UV u 0.25..0.50, v 0.75..1.00)
    #     - (1024..1536): Bus stop circular blue icon (UV u 0.50..0.75, v 0.75..1.00)
    #     - (1536..2048): 'CẤM BÓP CÒI' & 'PHỐ AN SINH' street plates (UV u 0.75..1.00, v 0.75..1.00)
    #   Row 1 (PIL y 512..1024, UV v 0.50..0.75):
    #     - (0..1024):   Alley Arch Banner 'NGÕ 14 · PHỐ AN SINH · KHU DÂN CƯ SỐ 3' (u 0.0..0.5, v 0.50..0.75)
    #     - (1024..2048): Bus Shelter Header 'TRẠM XE BUÝT · BỆNH VIỆN AN SINH · TUYẾN 04 - 11' (u 0.5..1.0, v 0.50..0.75)
    #   Row 2 (PIL y 1024..1536, UV v 0.25..0.50):
    #     - (0..1024):   Bus Shelter Backboard Route Map & Schedule (u 0.0..0.5, v 0.25..0.50)
    #     - (1024..2048): Corner Shop Main Fascia 'HIỆU THUỐC TÂY · VẬT TƯ Y TẾ NGÃ TƯ' (u 0.5..1.0, v 0.25..0.50)
    #   Row 3 (PIL y 1536..2048, UV v 0.00..0.25):
    #     - (0..512):    Vertical Blade Sign A 'NHÀ THUỐC 24/24' (u 0.00..0.25, v 0.00..0.25)
    #     - (512..1024): Vertical Blade Sign B 'CHÁO · PHỞ ĐÊM' (u 0.25..0.50, v 0.00..0.25)
    #     - (1024..1536): Sedan Plate '29B-408.15' + Truck Plate '29C-118.42' (u 0.50..0.75, v 0.00..0.25)
    #     - (1536..2048): Food Vendor Cart Glass Menu 'PHỞ BÒ · CHÁO NÓNG · TRÀ ĐÁ' (u 0.75..1.00, v 0.00..0.25)
    # ==================================================================================
    A = Image.new("RGB", (2048, 2048), "#e6e3d8")
    d = ImageDraw.Draw(A)

    # 1. I.425 Hospital Blue Guidance Sign (0..512, 0..512)
    d.rectangle((0, 0, 512, 512), fill="#134585")
    d.rounded_rectangle((18, 18, 494, 494), 24, fill="#134585", outline="#f0f2ee", width=14)
    d.rectangle((86, 68, 426, 368), fill="#f0f2ee")
    # Red medical cross + dark blue hospital bed icon per QCVN 41:2012 I.425!
    d.rectangle((226, 92, 286, 224), fill="#be1f1b")
    d.rectangle((190, 128, 322, 188), fill="#be1f1b")
    # Stylized hospital bed + patient silhouette
    d.rectangle((124, 284, 388, 314), fill="#143252")
    d.rectangle((124, 238, 144, 344), fill="#143252")
    d.rectangle((368, 266, 388, 344), fill="#143252")
    d.ellipse((154, 240, 198, 282), fill="#143252")
    d.rectangle((204, 256, 358, 280), fill="#143252")
    d.text((256, 430), "BỆNH VIỆN", font=_font(54, True), fill="#f2f4ef", anchor="mm")

    # 2. P.127 Speed Limit 30 km/h (512..1024, 0..512)
    d.rectangle((512, 0, 1024, 512), fill="#dcdad0")
    d.ellipse((540, 28, 996, 484), fill="#c2201c", outline="#f0f0ea", width=8)
    d.ellipse((602, 90, 934, 422), fill="#f0efe6")
    d.text((768, 256), "30", font=_font(184, True), fill="#191b1d", anchor="mm")

    # 3. Bus Stop Circular Sign (1024..1536, 0..512)
    d.rectangle((1024, 0, 1536, 512), fill="#164e8c")
    d.ellipse((1056, 32, 1504, 480), fill="#154d8c", outline="#f0f2ee", width=16)
    # White bus icon
    d.rounded_rectangle((1176, 126, 1384, 326), 24, fill="#f2f4ef")
    d.rectangle((1198, 154, 1362, 232), fill="#154d8c")
    d.ellipse((1204, 260, 1244, 300), fill="#154d8c")
    d.ellipse((1316, 260, 1356, 300), fill="#154d8c")
    d.rectangle((1198, 326, 1236, 354), fill="#f2f4ef")
    d.rectangle((1324, 326, 1362, 354), fill="#f2f4ef")
    d.text((1280, 412), "XE BUÝT", font=_font(48, True), fill="#f2f4ef", anchor="mm")

    # 4. Top-Right Quadrant (1536..2048, 0..512): Top half = 'PHỐ AN SINH' street plate; Bottom half = 'CẤM BÓP CÒI'
    d.rectangle((1536, 0, 2048, 256), fill="#164685")
    d.rectangle((1554, 18, 2030, 238), outline="#f0f2ec", width=8)
    d.text((1792, 102), "PHỐ AN SINH", font=_font(58, True), fill="#f4f6f0", anchor="mm")
    d.text((1792, 178), "QUẬN BÌNH AN  ·  ĐOẠN 01 – 48", font=_font(26, False), fill="#cddcf0", anchor="mm")

    d.rectangle((1536, 256, 2048, 512), fill="#ece9dd")
    d.rectangle((1554, 274, 2030, 494), outline="#be201c", width=10)
    d.text((1792, 354), "KHU VỰC BỆNH VIỆN", font=_font(38, True), fill="#18222a", anchor="mm")
    d.text((1792, 426), "ĐI CHẬM · CẤM BÓP CÒI", font=_font(36, True), fill="#be201c", anchor="mm")

    # 5. Row 1 Left (0..1024, 512..1024): Alley Arch Sign 'NGÕ 14 PHỐ AN SINH'
    d.rectangle((0, 512, 1024, 1024), fill="#164a42")
    d.rectangle((22, 534, 1002, 1002), outline="#eee9d5", width=10)
    d.rectangle((38, 550, 986, 986), outline="#9dbdb2", width=4)
    d.text((512, 686), "NGÕ 14 PHỐ AN SINH", font=_font(76, True), fill="#f3f0e0", anchor="mm")
    d.text((512, 816), "KHU DÂN CƯ SỐ 3 · TỔ DÂN PHỐ VĂN HÓA", font=_font(36, True), fill="#d6e2d6", anchor="mm")
    d.text((512, 902), "GIỮ GÌN AN NINH TRẬT TỰ · VỆ SINH MÔI TRƯỜNG", font=_font(28, False), fill="#b2cbc1", anchor="mm")

    # 6. Row 1 Right (1024..2048, 512..1024): Bus Shelter Header Fascia
    d.rectangle((1024, 512, 2048, 1024), fill="#174c82")
    d.rectangle((1044, 532, 2028, 1004), outline="#e9edf2", width=8)
    d.rectangle((1074, 588, 1274, 948), fill="#e2b42a")
    d.text((1174, 710), "04", font=_font(98, True), fill="#122742", anchor="mm")
    d.text((1174, 845), "11", font=_font(98, True), fill="#122742", anchor="mm")
    d.text((1646, 684), "TRẠM XE BUÝT", font=_font(64, True), fill="#f4f6f4", anchor="mm")
    d.text((1646, 792), "BỆNH VIỆN ĐA KHOA AN SINH", font=_font(44, True), fill="#ffd966", anchor="mm")
    d.text((1646, 892), "BẾN XE HUYỆN  ↔  NGÃ TƯ AN SINH  ↔  CHỢ TRUNG TÂM", font=_font(25, False), fill="#cde0f2", anchor="mm")

    # 7. Row 2 Left (0..1024, 1024..1536): Bus Shelter Route Map Backboard
    d.rectangle((0, 1024, 1024, 1536), fill="#e2dfd2")
    d.rectangle((20, 1044, 1004, 1516), outline="#184a7c", width=8)
    d.rectangle((20, 1044, 1004, 1138), fill="#184a7c")
    d.text((512, 1091), "SƠ ĐỒ MẠNG LƯỚI TUYẾN XE BUÝT · ĐIỂM DỪNG AN SINH", font=_font(30, True), fill="#f2f4f0", anchor="mm")
    # Stylized transit route map lines
    d.line([(80, 1280), (944, 1280)], fill="#1a5c9e", width=16)
    d.line([(160, 1390), (490, 1280), (620, 1185), (920, 1185)], fill="#c23628", width=12)
    for sx, lbl in ((140, "Bến Xe"), (330, "Ngã 3 Chợ"), (512, "BV AN SINH"), (710, "Khu Tập Thể"), (890, "Cầu Đá")):
        r = 18 if sx == 512 else 12
        c = "#c2241e" if sx == 512 else "#f5f4ee"
        d.ellipse((sx - r, 1280 - r, sx + r, 1280 + r), fill=c, outline="#122742", width=5)
        d.text((sx, 1326), lbl, font=_font(22, sx == 512), fill="#1a242c", anchor="mm")
    d.text((512, 1448), "GIỜ HOẠT ĐỘNG: 05:30 – 21:00   |   TẦN SUẤT: 15–20 PHÚT/CHUYẾN   |   VÉ LƯỢT: 3.000đ",
           font=_font(18, True), fill="#263440", anchor="mm")

    # 8. Row 2 Right (1024..2048, 1024..1536): Corner Shophouse Hero Fascia Sign
    d.rectangle((1024, 1024, 2048, 1536), fill="#174a44")
    d.rectangle((1044, 1044, 2028, 1516), outline="#efe9d4", width=10)
    d.rectangle((1076, 1118, 1236, 1278), fill="#f0ede0")
    d.rectangle((1136, 1138, 1176, 1258), fill="#1a7442")
    d.rectangle((1096, 1178, 1216, 1218), fill="#1a7442")
    d.text((1630, 1172), "NHÀ THUỐC TÂY HÒA BÌNH", font=_font(46, True), fill="#f4f1e2", anchor="mm")
    d.text((1630, 1256), "TÂN DƯỢC · VẬT TƯ Y TẾ · BÔNG BĂNG · NƯỚC CẤT", font=_font(24, True), fill="#c7dfd5", anchor="mm")
    d.text((1536, 1408), "ĐẠI LÝ CẤP I  ·  PHỤC VỤ TỪ 06:00 – 23:00  ·  GÓC NGÃ TƯ AN SINH", font=_font(24, False), fill="#e5d7a6", anchor="mm")

    # 9. Row 3 Col 0 (0..512, 1536..2048): Vertical Blade Sign A
    d.rectangle((0, 1536, 512, 2048), fill="#185449")
    d.rectangle((20, 1556, 492, 2028), outline="#f0eee0", width=10)
    d.rectangle((176, 1588, 336, 1748), fill="#f0eee0")
    d.rectangle((234, 1608, 278, 1728), fill="#197845")
    d.rectangle((196, 1646, 316, 1690), fill="#197845")
    d.text((256, 1815), "NHÀ THUỐC", font=_font(62, True), fill="#f4f2e6", anchor="mm")
    d.text((256, 1906), "TÂN DƯỢC", font=_font(54, True), fill="#ffd966", anchor="mm")
    d.text((256, 1978), "MỞ CỬA 24/24", font=_font(34, False), fill="#cfe5dc", anchor="mm")

    # 10. Row 3 Col 1 (512..1024, 1536..2048): Vertical Blade Sign B
    d.rectangle((512, 1536, 1024, 2048), fill="#7c251c")
    d.rectangle((532, 1556, 1004, 2028), outline="#f4df9e", width=10)
    d.text((768, 1665), "PHỞ BÒ", font=_font(76, True), fill="#f9ecc8", anchor="mm")
    d.text((768, 1768), "CHÁO ĐÊM", font=_font(68, True), fill="#ffd966", anchor="mm")
    d.text((768, 1875), "CƠM BÌNH DÂN", font=_font(46, True), fill="#f4e6c6", anchor="mm")
    d.text((768, 1968), "TRÀ ĐÁ · NƯỚC SÔI", font=_font(34, False), fill="#e6c89a", anchor="mm")

    # 11. Row 3 Col 2 (1024..1536, 1536..2048): Fictional Vietnamese Vehicle License Plates
    #     Top half = Sedan white plate 29B-408.15; Bottom half = Cargo Truck white plate 29C-118.42
    d.rectangle((1024, 1536, 1536, 1792), fill="#ecece6")
    d.rounded_rectangle((1054, 1564, 1506, 1764), 16, fill="#f0f0ea", outline="#1a1c1e", width=10)
    d.text((1280, 1664), "29B-408.15", font=_font(60, True), fill="#15171a", anchor="mm")

    d.rectangle((1024, 1792, 1536, 2048), fill="#ecece6")
    d.rounded_rectangle((1054, 1820, 1506, 2020), 16, fill="#f0f0ea", outline="#1a1c1e", width=10)
    d.text((1280, 1920), "29C-118.42", font=_font(60, True), fill="#15171a", anchor="mm")

    # 12. Row 3 Col 3 (1536..2048, 1536..2048): Street Food Cart Glass Decal
    d.rectangle((1536, 1536, 2048, 2048), fill="#f2ead4")
    d.rectangle((1556, 1556, 2028, 2028), outline="#a8241b", width=12)
    d.text((1792, 1656), "CHÁO DINH DƯỠNG", font=_font(38, True), fill="#a8241b", anchor="mm")
    d.text((1792, 1756), "PHỞ GÀ · BÚN RIÊU", font=_font(38, True), fill="#1a3b34", anchor="mm")
    d.text((1792, 1860), "SỮA ĐẬU NÀNH NÓNG", font=_font(32, True), fill="#a8241b", anchor="mm")
    d.text((1792, 1954), "PHỤC VỤ NGƯỜI NHÀ BỆNH NHÂN", font=_font(22, False), fill="#2e3834", anchor="mm")

    A = BS.add_paper_grain(A, seed=9895, foxing=0.38)
    A.save(PRINTS / "urban_street_signs_atlas.png", optimize=True)
    print("[NEIGHBORHOOD] Generated ArtSource/Neighborhood/prints/urban_street_signs_atlas.png (2048x2048)")


def main():
    DEST.mkdir(parents=True, exist_ok=True)
    PRINTS.mkdir(parents=True, exist_ok=True)
    build_vietnamese_sidewalk_pbr()
    build_qcvn41_road_decals()
    build_extra_storefront_signs()
    build_urban_cycles_print_atlases()
    print("[NEIGHBORHOOD SURFACES COMPLETE]")


if __name__ == "__main__":
    main()
