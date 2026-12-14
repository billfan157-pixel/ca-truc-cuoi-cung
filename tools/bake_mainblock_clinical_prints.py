"""Generate 100% original Vietnamese clinical prints, charts, X-ray films, posters,
and enamel room plaques for Block K-A (Main Clinical Block, 1987-2012, AR03 fictional).

Outputs:
  - ArtSource/CampusV2/prints/labels_mainblock_clinical_atlas.png (2048x2048, 4x4)
  - ArtSource/CampusV2/prints/poster_anaphylaxis_1999.png (768x1024)
  - ArtSource/CampusV2/prints/poster_ka_floor_escape.png (1024x768)
  - ArtSource/CampusV2/prints/poster_lift_rules.png (768x1024)
  - Prototype/Assets/CTCC/Art/Textures/Sign_AnSinh_KA_*.png (768x240 enamel plaques)
"""
from __future__ import annotations

import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
FONTS_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
PRINTS_DIR = ROOT / "ArtSource" / "CampusV2" / "prints"
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
PRINTS_DIR.mkdir(parents=True, exist_ok=True)
TEX_DIR.mkdir(parents=True, exist_ok=True)

CREAM = (237, 231, 211)
BLUE = (28, 63, 94)
GREEN = (24, 94, 65)
RED = (138, 34, 30)
AMBER = (176, 114, 22)
INK = (28, 38, 40)


def fnt(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    name = "BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf"
    p = FONTS_DIR / name
    if p.exists():
        return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def grain(img: Image.Image, strength: int = 5, seed: int = 404) -> Image.Image:
    arr = np.asarray(img, dtype=np.int16)
    rng = np.random.default_rng(seed)
    n = rng.integers(-strength, strength + 1, size=(arr.shape[0], arr.shape[1], 1))
    arr = np.clip(arr + n, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, mode=img.mode)


def draw_cross(d: ImageDraw.ImageDraw, cx: int, cy: int, r: int, color=(188, 34, 30)):
    w = max(4, r // 3)
    d.rectangle((cx - w, cy - r, cx + w, cy + r), fill=color)
    d.rectangle((cx - r, cy - w, cx + r, cy + w), fill=color)


def centered(d: ImageDraw.ImageDraw, box: tuple[int, int, int, int], text: str, font_obj, fill):
    x0, y0, x1, y1 = box
    d.text(((x0 + x1) // 2, (y0 + y1) // 2), text, font=font_obj, fill=fill, anchor="mm")


def make_clinical_atlas():
    S = 512
    atlas = Image.new("RGB", (S * 4, S * 4), (235, 233, 222))

    def put(col: int, row: int, cell: Image.Image):
        atlas.paste(cell, (col * S, row * S))

    # (0,0) Nurse Call Master Panel face (16 ward/bed indicators)
    c = Image.new("RGB", (S, S), (222, 225, 220))
    d = ImageDraw.Draw(c)
    d.rectangle((10, 10, S - 10, S - 10), fill=(42, 52, 54), outline=(140, 150, 148), width=5)
    d.rectangle((22, 22, S - 22, 92), fill=(26, 78, 66))
    centered(d, (22, 22, S - 22, 60), "HỆ THỐNG GỌI Y TÁ TRUNG TÂM", fnt(24, True), (244, 246, 238))
    centered(d, (22, 60, S - 22, 90), "KHOA NỘI TỔNG HỢP · TẦNG 2 · AN SINH", fnt(16), (196, 230, 214))
    rooms = ["P.201-1", "P.201-2", "P.202-1", "P.202-2",
             "P.203-1", "P.203-2", "P.204-1", "P.204-2",
             "P.205-1", "P.205-2", "P.206-1", "P.206-2",
             "P.207-1", "P.207-2", "WC-2F",   "THỦ THUẬT"]
    for idx, lbl in enumerate(rooms):
        cx = 28 + (idx % 4) * 116
        cy = 110 + (idx // 4) * 76
        active = idx in (1, 6)
        led = (224, 58, 44) if active else (46, 156, 86)
        d.rounded_rectangle((cx, cy, cx + 104, cy + 62), radius=7, fill=(60, 70, 72), outline=(112, 124, 122), width=2)
        d.ellipse((cx + 10, cy + 12, cx + 28, cy + 30), fill=led, outline=(22, 26, 26), width=2)
        d.text((cx + 36, cy + 21), lbl, font=fnt(14, True), fill=(236, 238, 230), anchor="lm")
        d.text((cx + 52, cy + 46), "GỌI" if active else "SẴN", font=fnt(12, True),
               fill=(255, 196, 168) if active else (154, 206, 174), anchor="mm")
    d.rectangle((28, 424, S - 28, 488), fill=(32, 38, 40), outline=(92, 102, 100), width=2)
    d.rounded_rectangle((44, 438, 176, 474), radius=6, fill=(38, 128, 72))
    centered(d, (44, 438, 176, 474), "XÁC NHẬN", fnt(16, True), (248, 250, 244))
    d.rounded_rectangle((194, 438, 322, 474), radius=6, fill=(168, 44, 38))
    centered(d, (194, 438, 322, 474), "KHẨN CẤP", fnt(16, True), (248, 250, 244))
    d.text((344, 456), "NGUỒN 24V", font=fnt(15, True), fill=(138, 224, 152), anchor="lm")
    put(0, 0, c)

    # (1,0) Medical Gas Zone Valve Alarm Panel (TCVN 8022-1)
    c = Image.new("RGB", (S, S), (232, 232, 224))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=(34, 68, 86), width=8)
    d.rectangle((22, 22, S - 22, 104), fill=(26, 76, 94))
    centered(d, (22, 22, S - 22, 66), "BÁO ĐỘNG ÁP SUẤT KHÍ Y TẾ", fnt(26, True), (248, 248, 242))
    centered(d, (22, 66, S - 22, 100), "HỘP VAN KHÓA VÙNG TẦNG · TCVN 8022-1", fnt(16), (200, 230, 236))
    gases = [
        ("OXY Y TẾ (O₂)", "4.2 bar", (26, 128, 72), "BÌNH THƯỜNG"),
        ("HÚT CHÂN KHÔNG (VAC)", "-0.58 bar", (32, 92, 156), "BÌNH THƯỜNG"),
        ("KHÍ NÉN Y TẾ (AIR)", "4.0 bar", (184, 134, 22), "BÌNH THƯỜNG"),
    ]
    for i, (name, val, col, st) in enumerate(gases):
        y0 = 122 + i * 114
        d.rounded_rectangle((32, y0, S - 32, y0 + 98), radius=10, fill=(246, 246, 240), outline=col, width=4)
        d.rectangle((32, y0, 104, y0 + 98), fill=col)
        centered(d, (32, y0, 104, y0 + 98), name.split("(")[1][:-1], fnt(26, True), (250, 250, 246))
        d.text((120, y0 + 20), name, font=fnt(20, True), fill=INK)
        d.rectangle((120, y0 + 50, 290, y0 + 86), fill=(24, 34, 30))
        centered(d, (120, y0 + 50, 290, y0 + 86), val, fnt(22, True), (96, 238, 132))
        d.ellipse((318, y0 + 56, 342, y0 + 80), fill=(48, 186, 86), outline=INK, width=2)
        d.text((352, y0 + 68), st, font=fnt(14, True), fill=(26, 98, 56), anchor="lm")
    centered(d, (22, 466, S - 22, 496), "KHÓA VAN KHẨN CẤP KHI CÓ CHÁY HOẶC RÒ RỈ KHÍ", fnt(15, True), RED)
    put(1, 0, c)

    # (2,0) Cloramin B 0.5% Disinfection Tub Label (QĐ 3671/BYT)
    c = Image.new("RGB", (S, S), (238, 224, 148))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(146, 38, 28), width=10)
    d.rectangle((26, 26, S - 26, 136), fill=(154, 34, 28))
    centered(d, (26, 26, S - 26, 84), "DUNG DỊCH KHỬ KHUẨN", fnt(30, True), (250, 246, 236))
    centered(d, (26, 84, S - 26, 132), "CLORAMIN B 0,5% · KSNK", fnt(26, True), (255, 228, 144))
    lines = [
        "• NGÂM NGẬP BÔ VỊT / DỤNG CỤ ĐỦ 30 PHÚT",
        "• ĐẬY KÍN NẮP THÙNG — TRÁNH BAY HƠI CLO",
        "• PHA MỚI MỖI 24 GIỜ · GHI NGÀY GIỜ PHA",
        "• ĐEO GĂNG TAY CAO SU & KHẨU TRANG KHI PHA",
    ]
    for i, line in enumerate(lines):
        d.text((34, 168 + i * 60), line, font=fnt(16, True), fill=(36, 32, 24))
    d.rectangle((34, 424, S - 34, 480), fill=(248, 246, 236), outline=(64, 64, 58), width=3)
    d.text((48, 452), "GIỜ PHA: 07:00   ·   NGƯỜI PHA: HỘ LÝ TRỰC", font=fnt(16, True), fill=INK, anchor="lm")
    put(2, 0, c)

    # (3,0) Poison A-B / Psychotropic Lockbox Label (QĐ 2032/1999)
    c = Image.new("RGB", (S, S), (242, 238, 224))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(168, 28, 26), width=12)
    d.rectangle((28, 28, S - 28, 146), fill=(168, 28, 26))
    draw_cross(d, 78, 87, 30, (250, 246, 238))
    d.text((126, 50), "THUỐC ĐỘC BẢNG A – B", font=fnt(28, True), fill=(252, 248, 238))
    d.text((126, 94), "THUỐC GÂY NGHIỆN · HƯỚNG THẦN", font=fnt(19, True), fill=(250, 214, 196))
    d.rounded_rectangle((36, 174, S - 36, 378), radius=12, fill=(250, 244, 236), outline=(154, 42, 36), width=4)
    centered(d, (40, 192, S - 40, 240), "NGĂN KHÓA ĐÔI · QUẢN LÝ NGHIÊM NGẶT", fnt(17, True), RED)
    d.multiline_text((52, 254), "• Chỉ Điều dưỡng trưởng & BS trực giữ chìa\n• Kiểm đếm & ký Sổ Bàn Giao Thuốc mỗi ca\n• Lưu đủ vỏ ống thuốc đã dùng theo y lệnh", font=fnt(16), fill=INK, spacing=12)
    centered(d, (32, 412, S - 32, 474), "QĐ 1895/1997 & QĐ 2032/1999/QĐ-BYT", fnt(18, True), BLUE)
    put(3, 0, c)

    # (0,1) Floor Electrical Distribution Panel Label
    c = Image.new("RGB", (S, S), (236, 202, 42))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=(22, 24, 24), width=12)
    d.rectangle((26, 26, S - 26, 128), fill=(24, 26, 26))
    centered(d, (26, 26, S - 26, 78), "TỦ PHÂN PHỐI ĐIỆN TẦNG", fnt(28, True), (246, 212, 48))
    centered(d, (26, 78, S - 26, 122), "NGUỒN ƯU TIÊN MÁY PHÁT 380/220V", fnt(18, True), (242, 242, 234))
    # High-voltage lightning bolt triangle
    tri = [(256, 152), (168, 314), (344, 314)]
    d.polygon(tri, fill=(246, 208, 42), outline=(22, 22, 22))
    d.line(tri + [tri[0]], fill=(22, 22, 22), width=10)
    bolt = [(266, 192), (232, 252), (262, 252), (240, 300), (288, 240), (258, 240)]
    d.polygon(bolt, fill=(22, 22, 22))
    centered(d, (26, 338, S - 26, 392), "NGUY HIỂM · ĐIỆN ÁP CAO", fnt(28, True), (168, 24, 22))
    d.rectangle((42, 404, S - 42, 478), fill=(248, 246, 236), outline=(24, 26, 26), width=3)
    centered(d, (42, 404, S - 42, 442), "CB1: CHIẾU SÁNG · CB2: Ổ CẮM GIƯỜNG", fnt(16, True), INK)
    centered(d, (42, 442, S - 42, 476), "CB3: ĐIỀU HÒA · CB4: ĐÈN SỰ CỐ / GỌI Y TÁ", fnt(16, True), INK)
    put(0, 1, c)

    # (1,1) Bedhead Vitals Chart (Nhiệt độ - Mạch - Huyết áp)
    c = Image.new("RGB", (S, S), (244, 240, 226))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=(42, 62, 74), width=4)
    centered(d, (16, 20, S - 16, 52), "BỆNH VIỆN ĐA KHOA AN SINH · KHOA NỘI", fnt(16, True), BLUE)
    centered(d, (16, 52, S - 16, 86), "PHIẾU THEO DÕI CHỨC NĂNG SỐNG", fnt(22, True), INK)
    d.text((28, 96), "BUỒNG: 202   GIƯỜNG: 01   CHẾ ĐỘ CS: CẤP II", font=fnt(15, True), fill=(48, 56, 58))
    # Clinical vitals grid (x=46..482, y=130..418)
    gx0, gy0, gx1, gy1 = 56, 132, 484, 412
    d.rectangle((gx0, gy0, gx1, gy1), fill=(250, 248, 240), outline=(56, 72, 82), width=2)
    for col_i in range(1, 14):
        x = gx0 + int((gx1 - gx0) * col_i / 14)
        d.line((x, gy0, x, gy1), fill=(182, 202, 208), width=2 if col_i % 2 == 0 else 1)
    for row_i in range(1, 12):
        y = gy0 + int((gy1 - gy0) * row_i / 12)
        d.line((gx0, y, gx1, y), fill=(182, 202, 208), width=2 if row_i % 3 == 0 else 1)
    # Normal 37C red reference line
    y37 = gy0 + int((gy1 - gy0) * 7 / 12)
    d.line((gx0, y37, gx1, y37), fill=(212, 118, 110), width=2)
    # Pulse curve (red) & Temperature curve (blue)
    pulse_pts = [(gx0 + int((gx1 - gx0) * i / 13), gy0 + int((gy1 - gy0) * v)) for i, v in enumerate(
        [0.42, 0.36, 0.45, 0.38, 0.48, 0.44, 0.50, 0.46, 0.52, 0.49, 0.54, 0.51, 0.55, 0.52])]
    temp_pts = [(gx0 + int((gx1 - gx0) * i / 13), gy0 + int((gy1 - gy0) * v)) for i, v in enumerate(
        [0.32, 0.38, 0.46, 0.52, 0.56, 0.58, 0.57, 0.59, 0.58, 0.58, 0.59, 0.58, 0.58, 0.58])]
    d.line(pulse_pts, fill=(196, 36, 32), width=4)
    for px, py in pulse_pts:
        d.ellipse((px - 4, py - 4, px + 4, py + 4), fill=(196, 36, 32))
    d.line(temp_pts, fill=(32, 78, 168), width=4)
    for px, py in temp_pts:
        d.ellipse((px - 4, py - 4, px + 4, py + 4), fill=(32, 78, 168))
    d.text((22, 152), "40°", font=fnt(13, True), fill=(32, 78, 168))
    d.text((22, 232), "38°", font=fnt(13, True), fill=(32, 78, 168))
    d.text((22, 294), "37°", font=fnt(13, True), fill=RED)
    d.text((22, 368), "36°", font=fnt(13, True), fill=(32, 78, 168))
    d.text((28, 428), "HUYẾT ÁP: 120/75   115/70   120/80   118/75 mmHg", font=fnt(15, True), fill=INK)
    d.text((28, 462), "Đỏ: Mạch (lần/phút)   ·   Xanh: Nhiệt độ (°C)   ·   Ký ĐD trực", font=fnt(14), fill=(68, 76, 78))
    put(1, 1, c)

    # (2,1) X-Ray Film Pair A-B (Chest PA + Skull Lateral — fictional anatomical silhouettes)
    def make_xray_pair(left_kind: str, right_kind: str) -> Image.Image:
        img = Image.new("RGB", (S, S), (12, 18, 22))
        dr = ImageDraw.Draw(img)
        for idx, kind in enumerate((left_kind, right_kind)):
            x0 = 12 + idx * 248
            x1 = x0 + 236
            y0, y1 = 16, S - 16
            dr.rectangle((x0, y0, x1, y1), fill=(18, 30, 38), outline=(146, 178, 188), width=3)
            cx, cy = (x0 + x1) // 2, (y0 + y1) // 2
            if kind == "chest":
                # Spine + ribcage + clavicles + soft lung fields
                dr.rectangle((cx - 12, y0 + 54, cx + 12, y1 - 60), fill=(162, 188, 196))
                for side in (-1, 1):
                    dr.ellipse((cx + side * 46 - 44, y0 + 86, cx + side * 46 + 44, y1 - 110),
                               fill=(28, 46, 56), outline=(130, 160, 170), width=3)
                for r_i in range(8):
                    ry = y0 + 96 + r_i * 34
                    dr.arc((cx - 94, ry - 18, cx + 94, ry + 30), 195, 345, fill=(176, 206, 214), width=5)
                dr.ellipse((cx - 24, cy + 10, cx + 42, cy + 102), fill=(142, 172, 180))  # heart shadow
                dr.line((cx - 78, y0 + 78, cx - 10, y0 + 66), fill=(198, 224, 230), width=7)
                dr.line((cx + 78, y0 + 78, cx + 10, y0 + 66), fill=(198, 224, 230), width=7)
                dr.text((x0 + 12, y0 + 12), "PHIM NGỰC THẲNG · R", font=fnt(14, True), fill=(214, 238, 242))
            elif kind == "skull":
                dr.ellipse((cx - 74, y0 + 68, cx + 68, y0 + 230), fill=(52, 74, 84), outline=(196, 224, 232), width=9)
                dr.polygon([(cx + 12, y0 + 190), (cx + 76, y0 + 215), (cx + 58, y0 + 302), (cx - 10, y0 + 292)],
                           fill=(112, 142, 154), outline=(194, 222, 228))
                dr.ellipse((cx + 22, y0 + 160, cx + 56, y0 + 194), fill=(20, 32, 38), outline=(182, 210, 218), width=3)
                for v in range(6):
                    vy = y0 + 296 + v * 26
                    dr.rounded_rectangle((cx - 32, vy, cx + 6, vy + 18), radius=4, fill=(164, 194, 204))
                dr.text((x0 + 12, y0 + 12), "PHIM SỌ NGHIÊNG · L", font=fnt(14, True), fill=(214, 238, 242))
            elif kind == "spine":
                for v in range(10):
                    vy = y0 + 64 + v * 36
                    dr.rounded_rectangle((cx - 34, vy, cx + 34, vy + 26), radius=5,
                                         fill=(152, 182, 192), outline=(206, 232, 238), width=3)
                    dr.rectangle((cx - 64, vy + 8, cx - 34, vy + 18), fill=(120, 150, 160))
                    dr.rectangle((cx + 34, vy + 8, cx + 64, vy + 18), fill=(120, 150, 160))
                dr.text((x0 + 12, y0 + 12), "CỘT SỐNG THẮT LƯNG", font=fnt(14, True), fill=(214, 238, 242))
            else:  # knee / femur-tibia
                dr.rounded_rectangle((cx - 30, y0 + 54, cx + 30, cy - 12), radius=14, fill=(154, 184, 194), outline=(210, 236, 242), width=4)
                dr.ellipse((cx - 48, cy - 42, cx + 48, cy + 4), fill=(172, 202, 212), outline=(220, 244, 248), width=4)
                dr.ellipse((cx - 46, cy + 14, cx + 46, cy + 56), fill=(166, 196, 206), outline=(218, 242, 246), width=4)
                dr.rounded_rectangle((cx - 26, cy + 42, cx + 26, y1 - 44), radius=12, fill=(150, 180, 190), outline=(206, 232, 238), width=4)
                dr.rounded_rectangle((cx + 32, cy + 50, cx + 50, y1 - 48), radius=6, fill=(138, 168, 178))
                dr.text((x0 + 12, y0 + 12), "PHIM KHỚP GỐI THẲNG", font=fnt(14, True), fill=(214, 238, 242))
            dr.text((x0 + 12, y1 - 30), "BVĐK AN SINH · 2005", font=fnt(12), fill=(160, 192, 200))
        return img

    put(2, 1, make_xray_pair("chest", "skull"))
    put(3, 1, make_xray_pair("spine", "knee"))

    # (0,2) Ward Duty Roster & Care Level Board (neutral fictional names, 0 canon spoilers)
    c = Image.new("RGB", (S, S), (238, 242, 238))
    d = ImageDraw.Draw(c)
    d.rectangle((10, 10, S - 10, S - 10), outline=GREEN, width=8)
    d.rectangle((18, 18, S - 18, 92), fill=GREEN)
    centered(d, (18, 18, S - 18, 56), "PHÂN CÔNG BUỒNG BỆNH · KHOA NỘI", fnt(22, True), (248, 250, 244))
    centered(d, (18, 56, S - 18, 88), "BỆNH VIỆN ĐA KHOA AN SINH · THÁNG 11/2005", fnt(15), (206, 236, 220))
    headers = ["BUỒNG", "BS ĐIỀU TRỊ", "ĐIỀU DƯỠNG", "SỐ BN"]
    xs = [24, 118, 266, 412, 488]
    d.rectangle((24, 104, 488, 140), fill=(214, 230, 222), outline=GREEN, width=2)
    for i, h in enumerate(headers):
        centered(d, (xs[i], 104, xs[i + 1], 140), h, fnt(15, True), GREEN)
    rows = [
        ("P.201", "BS. N.V. Hùng",  "ĐD. T.T. Hoa",   "04/04"),
        ("P.202", "BS. N.V. Hùng",  "ĐD. T.T. Hoa",   "03/04"),
        ("P.203", "BS. L.T. Mai",   "ĐD. P.V. Nam",   "04/04"),
        ("P.204", "BS. L.T. Mai",   "ĐD. P.V. Nam",   "04/04"),
        ("P.205", "BS. Đ.Q. Dũng",  "ĐD. N.T. Hạnh",  "03/04"),
        ("P.206", "BS. Đ.Q. Dũng",  "ĐD. N.T. Hạnh",  "04/04"),
        ("P.207", "BS. T.H. Sơn",   "ĐD. V.T. Nga",   "03/04"),
    ]
    for r_i, row in enumerate(rows):
        y0 = 140 + r_i * 44
        bg = (248, 250, 246) if r_i % 2 == 0 else (234, 242, 236)
        d.rectangle((24, y0, 488, y0 + 44), fill=bg, outline=(146, 172, 160), width=1)
        for ci, txt in enumerate(row):
            centered(d, (xs[ci], y0, xs[ci + 1], y0 + 44), txt, fnt(15, ci == 0), INK)
    centered(d, (24, 456, 488, 492), "TRỰC ĐÊM KHOA NỘI: 18:00 – 07:00 · GỌI NỘI BỘ 202", fnt(14, True), BLUE)
    put(0, 2, c)

    # (1,2) Ward Medicine Cupboard Shelf Labels
    c = Image.new("RGB", (S, S), (242, 240, 230))
    d = ImageDraw.Draw(c)
    d.rectangle((12, 12, S - 12, S - 12), outline=BLUE, width=6)
    d.rectangle((18, 18, S - 18, 86), fill=BLUE)
    centered(d, (18, 18, S - 18, 86), "DANH MỤC TỦ THUỐC TRỰC", fnt(26, True), CREAM)
    cats = [
        ("TẦNG 1: KHÁNG SINH · TIÊM TĨNH MẠCH", (34, 108, 84)),
        ("TẦNG 2: TIM MẠCH · HỒI SỨC · CHỐNG SỐC", (158, 36, 32)),
        ("TẦNG 3: GIẢM ĐAU · HẠ SỐT · AN THẦN", (42, 82, 134)),
        ("TẦNG 4: DỊCH TRUYỀN NaCl 0,9% · GLUCOSE 5%", (146, 102, 24)),
        ("TẦNG 5: BÔNG GẠC · DÂY TRUYỀN · KIM LUỒN", (76, 86, 88)),
    ]
    for i, (txt, col) in enumerate(cats):
        y0 = 104 + i * 76
        d.rounded_rectangle((28, y0, S - 28, y0 + 62), radius=8, fill=col)
        centered(d, (28, y0, S - 28, y0 + 62), txt, fnt(18, True), (250, 250, 246))
    put(1, 2, c)

    # (2,2) Hand Sanitizer + Gloves/Mask Dispenser Labels
    c = Image.new("RGB", (S, S), (240, 244, 242))
    d = ImageDraw.Draw(c)
    # Top half: Alcohol 70 sanitizer label
    d.rectangle((16, 16, S - 16, 244), fill=(232, 246, 244), outline=(22, 108, 128), width=6)
    draw_cross(d, 74, 84, 28, (22, 108, 128))
    d.text((120, 48), "DUNG DỊCH SÁT KHUẨN", font=fnt(24, True), fill=(18, 82, 98))
    d.text((120, 84), "TAY NHANH · CỒN 70°", font=fnt(28, True), fill=BLUE)
    centered(d, (28, 148, S - 28, 224), "SÁT KHUẨN TAY TRƯỚC & SAU KHI VÀO BUỒNG BỆNH", fnt(17, True), INK)
    # Bottom half: Gloves & Mask boxes
    d.rectangle((16, 266, 248, S - 16), fill=(224, 236, 248), outline=BLUE, width=5)
    centered(d, (16, 284, 248, 350), "GĂNG TAY Y TẾ", fnt(22, True), BLUE)
    centered(d, (16, 354, 248, 412), "KHÔNG BỘT · CỠ M", fnt(17, True), INK)
    centered(d, (16, 420, 248, 474), "100 CHIẾC / HỘP", fnt(16), (62, 74, 82))
    d.rectangle((264, 266, S - 16, S - 16), fill=(224, 244, 234), outline=GREEN, width=5)
    centered(d, (264, 284, S - 16, 350), "KHẨU TRANG", fnt(22, True), GREEN)
    centered(d, (264, 354, S - 16, 412), "Y TẾ 3 LỚP VÔ KHUẨN", fnt(16, True), INK)
    centered(d, (264, 420, S - 16, 474), "50 CHIẾC / HỘP", fnt(16), (52, 74, 64))
    put(2, 2, c)

    # (3,2) Mop Color-Coding Infection Control Sign
    c = Image.new("RGB", (S, S), (242, 240, 230))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=GREEN, width=8)
    d.rectangle((22, 22, S - 22, 106), fill=GREEN)
    centered(d, (22, 22, S - 22, 66), "QUY ĐỊNH MÃ MÀU VỆ SINH", fnt(24, True), CREAM)
    centered(d, (22, 66, S - 22, 100), "PHÒNG NGỪA LÂY NHIỄM CHÉO · KSNK", fnt(16), (206, 236, 220))
    mops = [
        ("MÀU ĐỎ",   "KHU VỆ SINH · NHÀ TẮM · PHÒNG ĐỒ BẨN", (174, 36, 32)),
        ("MÀU XANH", "HÀNH LANG · SẢNH CHỜ · CẦU THANG",     (32, 92, 152)),
        ("MÀU VÀNG", "BUỒNG BỆNH NỘI TRÚ · PHÒNG THỦ THUẬT", (196, 146, 24)),
    ]
    for i, (tag, desc, col) in enumerate(mops):
        y0 = 128 + i * 108
        d.rounded_rectangle((30, y0, S - 30, y0 + 90), radius=10, fill=(250, 249, 244), outline=col, width=4)
        d.rectangle((30, y0, 154, y0 + 90), fill=col)
        centered(d, (30, y0, 154, y0 + 90), tag, fnt(20, True), (252, 250, 246))
        d.text((168, y0 + 45), desc, font=fnt(15, True), fill=INK, anchor="lm")
    centered(d, (22, 456, S - 22, 494), "TUYỆT ĐỐI KHÔNG DÙNG LẪN DỤNG CỤ GIỮA CÁC KHU", fnt(14, True), RED)
    put(3, 2, c)

    # (0,3) Medical Gas Pipe Color Bands
    c = Image.new("RGB", (S, S), (234, 234, 228))
    d = ImageDraw.Draw(c)
    bands = [
        (0,   170, (24, 128, 72),  "OXY Y TẾ  O₂   →", True),
        (170, 340, (30, 88, 154),  "←   HÚT CHÂN KHÔNG  VAC", False),
        (340, 512, (194, 142, 22), "KHÍ NÉN Y TẾ  AIR   →", True),
    ]
    for y0, y1, col, txt, right_arrow in bands:
        d.rectangle((0, y0, S, y1), fill=col)
        d.line((0, y1 - 2, S, y1 - 2), fill=(24, 24, 24), width=4)
        centered(d, (16, y0, S - 16, y1), txt, fnt(27, True), (250, 250, 246))
        ym = (y0 + y1) // 2
        if right_arrow:
            d.polygon([(448, ym - 18), (484, ym), (448, ym + 18)], fill=(250, 250, 246))
        else:
            d.polygon([(64, ym - 18), (28, ym), (64, ym + 18)], fill=(250, 250, 246))
    put(0, 3, c)

    # (1,3) Saline Carton / Clean Store Label
    c = Image.new("RGB", (S, S), (206, 178, 134))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(54, 42, 28), width=6)
    centered(d, (26, 36, S - 26, 100), "NATRI CLORID 0,9%", fnt(34, True), (36, 28, 20))
    centered(d, (26, 102, S - 26, 154), "DỊCH TRUYỀN TĨNH MẠCH VÔ KHUẨN", fnt(20, True), (58, 44, 30))
    d.line((40, 172, S - 40, 172), fill=(54, 42, 28), width=4)
    d.multiline_text((44, 194), "QUY CÁCH: 20 CHAI × 500 ML\nLÔ SX: 05-1104 · HSD: 11/2008\nBẢO QUẢN NƠI KHÔ RÁO < 30°C\nKHO VẬT TƯ · BVĐK AN SINH", font=fnt(21, True), fill=(42, 32, 22), spacing=14)
    put(1, 3, c)

    # (2,3) Zone Valve Box Break-Glass Warning Print
    c = Image.new("RGB", (S, S), (220, 232, 234))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(168, 30, 26), width=10)
    centered(d, (28, 42, S - 28, 132), "HỘP VAN KHÓA KHÍ Y TẾ", fnt(30, True), RED)
    centered(d, (28, 146, S - 28, 230), "TRƯỜNG HỢP KHẨN CẤP", fnt(26, True), INK)
    centered(d, (28, 236, S - 28, 316), "ĐẬP VỠ KÍNH — GẠT VAN 90°", fnt(24, True), RED)
    d.line((48, 344, S - 48, 344), fill=BLUE, width=4)
    centered(d, (28, 366, S - 28, 466), "O₂ (XANH LÁ) · VAC (XANH DƯƠNG) · AIR (VÀNG)", fnt(18, True), BLUE)
    put(2, 3, c)

    # (3,3) Sluice Room Processing Protocol Sign
    c = Image.new("RGB", (S, S), (238, 240, 232))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=BLUE, width=8)
    d.rectangle((22, 22, S - 22, 108), fill=BLUE)
    centered(d, (22, 22, S - 22, 66), "QUY TRÌNH XỬ LÝ BÔ VỊT", fnt(26, True), CREAM)
    centered(d, (22, 66, S - 22, 102), "PHÒNG ĐỒ BẨN (SLUICE) · QĐ 3671", fnt(17), (196, 224, 238))
    steps = [
        "1. Đổ bỏ chất thải trực tiếp vào chậu xả",
        "2. Xịt rửa sạch bằng vòi áp lực & xà phòng",
        "3. Ngâm ngập Cloramin B 0,5% trong 30 phút",
        "4. Xả nước sạch và úp ráo lên giá inox",
        "5. Rửa tay sát khuẩn sau khi tháo găng",
    ]
    for i, st in enumerate(steps):
        d.text((34, 134 + i * 68), st, font=fnt(19, True), fill=INK)
    put(3, 3, c)

    grain(atlas, 4, 701).save(PRINTS_DIR / "labels_mainblock_clinical_atlas.png", optimize=True)


def make_poster_anaphylaxis():
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (242, 238, 226))
    d = ImageDraw.Draw(img)
    d.rectangle((18, 18, W - 18, H - 18), outline=RED, width=8)
    d.rectangle((26, 26, W - 26, 174), fill=RED)
    draw_cross(d, 86, 100, 34, (250, 248, 240))
    d.text((146, 44), "BỘ Y TẾ · THÔNG TƯ 08/1999/TT-BYT", font=font_safe(22, True), fill=(248, 218, 206))
    d.text((146, 80), "PHÁC ĐỒ CẤP CỨU SỐC PHẢN VỆ", font=font_safe(32, True), fill=(252, 250, 244))
    d.text((146, 126), "ÁP DỤNG TẠI PHÒNG TIÊM · BUỒNG THỦ THUẬT · KHOA LÂM SÀNG", font=font_safe(18), fill=(244, 214, 202))

    blocks = [
        (44, 200, W - 44, 466, (250, 240, 236), RED, "I. XỬ TRÍ KHẨN CẤP TẠI CHỖ (NGAY LẬP TỨC)",
         "1. Ngừng ngay đường tiếp xúc thuốc hoặc dị nguyên gây sốc.\n"
         "2. Đặt bệnh nhân nằm đầu thấp, nghiêng an toàn, nới rộng quần áo.\n"
         "3. Tiêm Adrenaline 1mg/1ml ngay lập tức:\n"
         "   • Người lớn: 0,5 – 1 ống (tiêm dưới da / tiêm bắp mặt trước ngoài đùi).\n"
         "   • Trẻ em: pha loãng 1 ống + 9 ml nước cất, tiêm 0,1 ml/kg.\n"
         "4. Nhắc lại liều mỗi 10 – 15 phút cho tới khi mạch, huyết áp ổn định."),
        (44, 488, W - 44, 734, (238, 246, 242), GREEN, "II. DANH MỤC 7 KHOẢN HỘP CHỐNG SỐC PHẢN VỆ",
         "1. Adrenaline 1mg/1ml (02 ống)\n"
         "2. Nước cất 10ml (02 ống)  ·  3. Bơm tiêm 10ml & 1ml (mỗi loại 02)\n"
         "4. Hydrocortisone 100mg hoặc Methylprednisolone 40mg (02 ống)\n"
         "5. Bông, băng, gạc, cồn sát trùng 70°  ·  6. Dây garo cao su (01)\n"
         "7. Bản in Phác đồ cấp cứu xử trí sốc phản vệ (TT 08/1999/TT-BYT)"),
        (44, 756, W - 44, 956, (242, 244, 248), BLUE, "III. HỒI SỨC & THEO DÕI SAU CẤP CỨU",
         "• Thở Oxy 6–8 lít/phút, thiết lập đường truyền Natri Clorid 0,9%.\n"
         "• Gọi Bác sĩ trực & chuyển khẩn sang Khoa Cấp cứu (K-D) khi ổn định.\n"
         "• Theo dõi sát mạch, huyết áp, nhịp thở tối thiểu 24 giờ sau cơn sốc."),
    ]
    for x0, y0, x1, y1, bg, bd, head, body in blocks:
        d.rounded_rectangle((x0, y0, x1, y1), radius=12, fill=bg, outline=bd, width=4)
        d.rectangle((x0, y0, x1, y0 + 48), fill=bd)
        d.text((x0 + 20, y0 + 24), head, font=fnt(19, True), fill=(252, 250, 244), anchor="lm")
        d.multiline_text((x0 + 18, y0 + 60), body, font=fnt(16), fill=INK, spacing=10)
    centered(d, (44, 968, W - 44, 1000), "BỆNH VIỆN ĐA KHOA AN SINH · KIỂM TRA HỘP CHỐNG SỐC ĐẦU MỖI CA TRỰC", fnt(16, True), RED)
    grain(img, 5, 702).save(PRINTS_DIR / "poster_anaphylaxis_1999.png", optimize=True)


def font_safe(size: int, bold: bool = False):
    return fnt(size, bold)


def make_poster_ka_escape():
    W, H = 1024, 768
    img = Image.new("RGB", (W, H), (242, 242, 234))
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=GREEN, width=8)
    d.rectangle((24, 24, W - 24, 124), fill=GREEN)
    centered(d, (24, 24, W - 24, 74), "SƠ ĐỒ CHỈ DẪN THOÁT HIỂM — KHỐI NHÀ CHÍNH (K-A)", fnt(30, True), (250, 250, 244))
    centered(d, (24, 74, W - 24, 118), "BỆNH VIỆN ĐA KHOA AN SINH · TCVN 2622:1995 · GIỮ THÔNG LỐI THOÁT", fnt(18), (206, 238, 222))

    # Crisp architectural schematic of K-A floorplan
    bx0, by0, bx1, by1 = 64, 152, 712, 650
    d.rectangle((bx0, by0, bx1, by1), fill=(248, 248, 242), outline=(42, 52, 54), width=4)
    # Rooms schematic inside K-A
    rects = [
        (80,  474, 210, 636, (226, 236, 232), "TIÊM / K-B"),
        (216, 474, 316, 636, (220, 240, 228), "THANG S1"),
        (322, 474, 524, 636, (234, 238, 230), "SẢNH LỄ TÂN"),
        (530, 474, 696, 636, (226, 238, 242), "PHÒNG 102"),
        (80,  310, 210, 468, (236, 234, 224), "WC / ĐỒ BẨN"),
        (216, 310, 316, 468, (232, 236, 234), "TRỰC ĐD"),
        (322, 310, 404, 468, (214, 238, 222), "H.LANG"),
        (410, 354, 610, 468, (226, 238, 242), "PHÒNG 101"),
        (410, 252, 610, 348, (214, 232, 218), "SÂN SÁNG"),
        (616, 252, 696, 468, (236, 234, 224), "KHO SẠCH"),
        (80,  168, 210, 304, (232, 234, 242), "TRỰC BS"),
        (216, 168, 524, 246, (244, 224, 222), "CẤP CỨU · S3 / S2"),
        (530, 168, 696, 246, (246, 230, 226), "CẦU K-D →"),
    ]
    for x0, y0, x1, y1, col, lbl in rects:
        d.rectangle((x0, y0, x1, y1), fill=col, outline=(68, 78, 80), width=2)
        centered(d, (x0, y0, x1, y1), lbl, fnt(13, True), INK)
    # Green evacuation path arrows (kept clear of room titles)
    d.line([(362, 234), (362, 514), (266, 514), (266, 646)], fill=(22, 148, 74), width=7)
    d.line([(362, 514), (420, 514), (420, 646)], fill=(22, 148, 74), width=7)
    d.line([(362, 234), (688, 234)], fill=(22, 148, 74), width=6)
    # Red fire extinguisher dots & amber O2 zone valve dots
    for fx, fy in ((392, 326), (492, 494), (236, 224), (192, 492)):
        d.ellipse((fx - 9, fy - 9, fx + 9, fy + 9), fill=(198, 34, 30), outline=(250, 248, 240), width=2)
    for gx, gy in ((196, 336), (550, 234)):
        d.rectangle((gx - 8, gy - 8, gx + 8, gy + 8), fill=(184, 126, 22), outline=(250, 248, 240), width=2)
    # "BẠN ĐANG Ở ĐÂY" blue dot
    d.ellipse((349, 501, 375, 527), fill=(26, 98, 186), outline=(250, 250, 246), width=3)

    # Legend column on right
    lx0, lx1 = 736, 976
    d.rounded_rectangle((lx0, 152, lx1, 650), radius=10, fill=(248, 248, 242), outline=GREEN, width=3)
    centered(d, (lx0, 166, lx1, 208), "CHÚ GIẢI KÝ HIỆU", fnt(20, True), GREEN)
    items = [
        ((26, 98, 186),  "Vị trí hiện tại"),
        ((22, 148, 74),  "Hướng thoát nạn"),
        ((198, 34, 30),  "Tủ PCCC / Bình MFZ4"),
        ((184, 126, 22), "Hộp van khóa O₂"),
    ]
    for i, (col, txt) in enumerate(items):
        yy = 236 + i * 52
        d.rectangle((lx0 + 18, yy, lx0 + 48, yy + 26), fill=col)
        d.text((lx0 + 60, yy + 13), txt, font=fnt(16, True), fill=INK, anchor="lm")
    d.line((lx0 + 18, 456, lx1 - 18, 456), fill=(140, 150, 146), width=2)
    d.multiline_text((lx0 + 18, 474),
                     "KHI CÓ CHÁY:\n• Bấm chuông báo cháy\n• Không dùng thang máy\n• Theo cầu thang S1/S3\n• Gọi PCCC: 114",
                     font=fnt(16, True), fill=RED, spacing=10)
    centered(d, (44, 676, W - 44, 728), "CỬA THOÁT NẠN LUÔN ĐƯỢC GIỮ THÔNG THOÁNG — CẤM XẾP VẬT CẢN", fnt(18, True), GREEN)
    grain(img, 5, 703).save(PRINTS_DIR / "poster_ka_floor_escape.png", optimize=True)


def make_poster_lift_rules():
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (240, 238, 228))
    d = ImageDraw.Draw(img)
    d.rectangle((18, 18, W - 18, H - 18), outline=BLUE, width=8)
    d.rectangle((26, 26, W - 26, 174), fill=BLUE)
    centered(d, (26, 36, W - 26, 96), "NỘI QUY THANG MÁY CHỞ CÁNG", fnt(34, True), CREAM)
    centered(d, (26, 102, W - 26, 158), "TẢI TRỌNG 1.350 KG · KHỐI NHÀ CHÍNH K-A · AN SINH", fnt(20), (198, 224, 240))

    d.rounded_rectangle((44, 202, W - 44, 490), radius=12, fill=(248, 248, 242), outline=BLUE, width=3)
    centered(d, (44, 214, W - 44, 262), "CHỈ DẪN CÁC TẦNG PHỤC VỤ", fnt(24, True), BLUE)
    floors = [
        ("TẦNG 3 (+8,0m)", "Phòng Giao ban · Kho Hồ sơ · Ban Giám đốc"),
        ("TẦNG 2 (+4,0m)", "Khoa Nội (Khu B) · Trạm ĐD · P.201–207"),
        ("TẦNG 1 (±0,0m)", "Lễ tân · Phòng Tiêm · P.101/102 · Cấp cứu K-D"),
        ("HẦM B1 (-3,4m)", "Khu Kỹ thuật · Nhà đại thể (Nhân viên trực)"),
    ]
    for i, (lv, desc) in enumerate(floors):
        y = 278 + i * 50
        d.rounded_rectangle((62, y, 250, y + 38), radius=6, fill=BLUE)
        centered(d, (62, y, 250, y + 38), lv, fnt(16, True), CREAM)
        d.text((264, y + 19), desc, font=fnt(15, True), fill=INK, anchor="lm")

    rules = [
        "1. Ưu tiên tuyệt đối cho bệnh nhân cấp cứu, cáng đẩy và xe lăn.",
        "2. Không vận chuyển đồ bẩn, rác y tế cùng lúc với bệnh nhân.",
        "3. Đẩy cáng ra vào nhẹ nhàng, tránh va chạm mạnh vào cửa tầng.",
        "4. Không chở quá tải 1.350 kg (tối đa 1 cáng + 4 người đi kèm).",
        "5. Khi mất điện lưới hoặc có hỏa hoạn: CẤM SỬ DỤNG THANG MÁY.",
    ]
    d.rounded_rectangle((44, 514, W - 44, 886), radius=12, fill=(250, 246, 238), outline=RED, width=3)
    centered(d, (44, 526, W - 44, 574), "QUY ĐỊNH AN TOÀN VẬN HÀNH", fnt(24, True), RED)
    for i, r in enumerate(rules):
        d.text((62, 594 + i * 54), r, font=fnt(16, True), fill=INK)

    centered(d, (44, 916, W - 44, 976), "SỰ CỐ THANG MÁY GỌI PHÒNG KỸ THUẬT B1 · NHÁNH NỘI BỘ 109", fnt(18, True), BLUE)
    grain(img, 5, 704).save(PRINTS_DIR / "poster_lift_rules.png", optimize=True)


def make_enamel_plaques():
    def plaque(key: str, title: str, subtitle: str = "", color=BLUE):
        W, H = 768, 240
        img = Image.new("RGB", (W, H), color)
        d = ImageDraw.Draw(img)
        d.rounded_rectangle((9, 9, W - 10, H - 10), 10, outline=CREAM, width=4)
        for x in (22, W - 22):
            for y in (22, H - 22):
                d.ellipse((x - 4, y - 4, x + 4, y + 4), fill=(155, 154, 140))
        if subtitle:
            centered(d, (32, 26, W - 32, 134), title, fnt(48, True), CREAM)
            centered(d, (28, 144, W - 28, 218), subtitle, fnt(29, False), CREAM)
        else:
            centered(d, (32, 24, W - 32, H - 24), title, fnt(56, True), CREAM)
        img.save(TEX_DIR / f"Sign_AnSinh_{key}.png", optimize=True)

    plaques = [
        ("KA_TiemBang",    "PHÒNG TIÊM – THAY BĂNG",   "THỦ THUẬT VÔ KHUẨN · P.103",        GREEN),
        ("KA_LinkKB",      "SẢNH NỐI KHOA KHÁM",       "← KHU NGOẠI TRÚ K-B · THANG CÁNG",  BLUE),
        ("KA_DoBan",       "PHÒNG ĐỒ BẨN (SLUICE)",    "XỬ LÝ BÔ VỊT · CHẤT THẢI Y TẾ",     AMBER),
        ("KA_DoSach",      "KHO ĐỒ SẠCH · VẬT TƯ",     "ĐỒ VẢI VÔ KHUẨN · DỊCH TRUYỀN",     GREEN),
        ("KA_TrucBS",      "PHÒNG TRỰC BÁC SĨ",        "TRỰC CHUYÊN MÔN 24/24",             BLUE),
        ("KA_TietKhuan",   "PHÒNG TIỆT KHUẨN",         "HẤP SẤY DỤNG CỤ Y TẾ",              GREEN),
        ("KA_VLTL",        "PHÒNG PHỤC HỒI · LƯU BỆNH","TẬP VẬN ĐỘNG · CHĂM SÓC",           BLUE),
        ("KA_LinkKC",      "CẦU NỐI KHU NỘI TRÚ",      "KHỐI ĐIỀU TRỊ K-C →",               BLUE),
        ("KA_LinkKD",      "LỐI CHUYỂN CẤP CỨU",       "← KHOA CẤP CỨU · X-QUANG (K-D)",    RED),
        ("KA_TramDD2F",    "TRẠM ĐIỀU DƯỠNG · TẦNG 2", "KHOA NỘI TỔNG HỢP · KHU B",         GREEN),
        ("KA_ThuThuat2F",  "PHÒNG THỦ THUẬT · TIÊM 2F","VÔ KHUẨN · KHÔNG PHẬN SỰ MIỄN VÀO", GREEN),
        ("KA_BSNoi2F",     "PHÒNG BÁC SĨ ĐIỀU TRỊ",    "KHOA NỘI TỔNG HỢP · HỘI CHẨN",      BLUE),
        ("KA_GiaoBan3F",   "PHÒNG GIAO BAN KHOA",      "HỘI CHẨN CHUYÊN MÔN · TẦNG 3",      BLUE),
        ("KA_TruongKhoa3F","PHÒNG TRƯỞNG KHOA",        "ĐIỀU DƯỠNG TRƯỞNG · TẦNG 3",        BLUE),
        ("KA_KhoHS3F",     "KHO LƯU HỒ SƠ BỆNH ÁN",    "GIAI ĐOẠN 1987–1999 · CẤM LỬA",     RED),
        ("KA_NghiTruc3F",  "PHÒNG NGHỈ TRỰC ĐÊM",      "BÁC SĨ & ĐIỀU DƯỠNG CA TRỰC",       BLUE),
        ("KA_KhoTB3F",     "KHO THIẾT BỊ Y TẾ",        "VẬT TƯ DỰ PHÒNG · TẦNG 3",          BLUE),
        ("KA_WC_1F2F",     "KHU VỆ SINH BỆNH NHÂN",    "NAM · NỮ · HỖ TRỢ XE LĂN",          BLUE),
        ("KA_B1Tech",      "KHU KỸ THUẬT · ĐIỆN NƯỚC", "CHỈ NHÂN VIÊN KỸ THUẬT B1",         RED),
        ("KA_MainDept2F",  "KHOA NỘI TỔNG HỢP · TẦNG 2","BUỒNG BỆNH 201 – 207 · GIỮ TRẬT TỰ", GREEN),
    ]
    for k, t, s, col in plaques:
        plaque(k, t, s, col)
    for num in range(201, 208):
        plaque(f"KA_P{num}", f"BUỒNG BỆNH {num}", "KHOA NỘI TỔNG HỢP · 04 GIƯỜNG", BLUE)


if __name__ == "__main__":
    make_clinical_atlas()
    make_poster_anaphylaxis()
    make_poster_ka_escape()
    make_poster_lift_rules()
    make_enamel_plaques()
    print("Baked Main Block K-A clinical atlas, 3 posters, and 27 enamel room plaques.")
