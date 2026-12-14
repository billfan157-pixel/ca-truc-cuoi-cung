#!/usr/bin/env python3
"""Generate 100% original Vietnamese 2005 hospital cultural, architectural, clinical &
administrative print graphics for Project An Sinh (DEC-WORLD-13, AR03 fictional, 0 spoilers).

Grounded in authentic 1995-2005 Vietnamese Ministry of Health regulations & hospital culture:
  - R105: QĐ 2088/BYT-QĐ (06/11/1996) — 12 Điều Y Đức & "Lương y như từ mẫu"
  - R106: Nghị định 95/CP, QĐ 139/2002/QĐ-TTg & 2005 BHYT / Hospital Fee Schedules
  - R107-R109: Authentic 2005 Vietnamese public hospital calendars (18/11/2005 = 17/10 Ất Dậu),
    dengue & immunization posters, parking ticket fee signs (500đ/1.000đ), CRT screens,
    thermos floral wrap, glass-desk phone list & sedge mat weaves.

Outputs -> ArtSource/CampusV2/prints/vn2005_*.png & labels_vn2005_hospital_atlas.png
"""
from __future__ import annotations

import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FONTS_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
PRINTS_DIR = ROOT / "ArtSource" / "CampusV2" / "prints"
TEX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Textures"
PRINTS_DIR.mkdir(parents=True, exist_ok=True)
TEX_DIR.mkdir(parents=True, exist_ok=True)

# Authentic 2005 Vietnamese Public Hospital Graphic Palette (R105-R106)
VN_RED      = (168, 24, 22)      # Cờ đỏ / Khẩu hiệu y tế
VN_RED_DARK = (128, 18, 18)
VN_GOLD     = (244, 210, 64)     # Chữ vàng kim khẩu hiệu
VN_BLUE     = (16, 66, 134)      # Biển mica/tôn xanh dương công sở VN 2005
VN_BLUE_DK  = (12, 48, 102)
VN_BLUE_LT  = (214, 232, 248)
VN_GREEN    = (22, 102, 66)
VN_CREAM    = (244, 240, 224)    # Giấy in/sơn nền kem cũ
VN_WHITE    = (248, 248, 242)
VN_INK      = (24, 30, 36)


def fnt(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    candidates = [
        FONTS_DIR / ("BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf"),
        Path(r"C:\Windows\Fonts\segoeuib.ttf" if bold else r"C:\Windows\Fonts\segoeui.ttf"),
        Path(r"C:\Windows\Fonts\arialbd.ttf" if bold else r"C:\Windows\Fonts\arial.ttf"),
    ]
    for p in candidates:
        if p.exists():
            return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def grain(img: Image.Image, strength: int = 5, seed: int = 2005) -> Image.Image:
    arr = np.asarray(img, dtype=np.int16)
    rng = np.random.default_rng(seed)
    n = rng.integers(-strength, strength + 1, size=(arr.shape[0], arr.shape[1], 1))
    arr = np.clip(arr + n, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, mode=img.mode)


def centered(d: ImageDraw.ImageDraw, box: tuple[int, int, int, int], text: str, font_obj, fill):
    x0, y0, x1, y1 = box
    d.text(((x0 + x1) // 2, (y0 + y1) // 2), text, font=font_obj, fill=fill, anchor="mm")


def draw_cross(d: ImageDraw.ImageDraw, cx: int, cy: int, r: int, color=(190, 28, 26), bg=None):
    if bg is not None:
        d.rectangle((cx - int(r * 1.35), cy - int(r * 1.35), cx + int(r * 1.35), cy + int(r * 1.35)), fill=bg, outline=color, width=3)
    w = max(4, r // 3)
    d.rectangle((cx - w, cy - r, cx + w, cy + r), fill=color)
    d.rectangle((cx - r, cy - w, cx + r, cy + w), fill=color)


def draw_star(d: ImageDraw.ImageDraw, cx: float, cy: float, r_outer: float, fill=VN_GOLD):
    pts = []
    r_inner = r_outer * 0.382
    for i in range(10):
        ang = math.radians(-90 + i * 36)
        r = r_outer if i % 2 == 0 else r_inner
        pts.append((cx + math.cos(ang) * r, cy + math.sin(ang) * r))
    d.polygon(pts, fill=fill)


# --------------------------------------------------------------------------------------
# 1. STANDALONE HIGH-RES VIETNAMESE 2005 SIGNS, SLOGANS & BOARDS
# --------------------------------------------------------------------------------------

def make_red_slogan(filename: str, line1: str, line2: str, seed: int = 101):
    W, H = 1536, 384
    img = Image.new("RGB", (W, H), VN_RED)
    d = ImageDraw.Draw(img)
    # Traditional double yellow border & corner flourishes
    d.rectangle((14, 14, W - 14, H - 14), outline=VN_GOLD, width=8)
    d.rectangle((28, 28, W - 28, H - 28), outline=(246, 232, 168), width=3)
    for sx in (68, W - 68):
        draw_star(d, sx, H // 2, 30, VN_GOLD)
    # Auto-fit headline cleanly inside the golden corner stars with generous horizontal margin
    max_w = W - 270
    sz = 104
    while sz > 54:
        bb = d.textbbox((0, 0), line1, font=fnt(sz, True))
        if (bb[2] - bb[0]) <= max_w:
            break
        sz -= 4
    centered(d, (130, 48, W - 130, 246), line1, fnt(sz, True), VN_GOLD)
    centered(d, (130, 248, W - 130, 344), line2, fnt(34, True), (252, 244, 214))
    grain(img, 4, seed).save(PRINTS_DIR / filename, optimize=True)


def make_twelve_medical_ethics():
    """QĐ 2088/BYT-QĐ (06/11/1996) — 12 Điều Y Đức framed board (iconic in every VN hospital 2005)."""
    W, H = 1024, 1360
    img = Image.new("RGB", (W, H), VN_CREAM)
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=VN_RED, width=10)
    d.rectangle((30, 30, W - 30, H - 30), outline=VN_GOLD, width=4)
    # Crimson header bar
    d.rectangle((36, 36, W - 36, 216), fill=VN_RED)
    draw_cross(d, 108, 126, 36, VN_RED, VN_WHITE)
    draw_star(d, W - 108, 126, 38, VN_GOLD)
    centered(d, (165, 48, W - 165, 96), "BỘ Y TẾ · BỆNH VIỆN ĐA KHOA AN SINH", fnt(28, True), (252, 244, 218))
    centered(d, (165, 96, W - 165, 168), "12 ĐIỀU Y ĐỨC", fnt(62, True), VN_GOLD)
    centered(d, (165, 168, W - 165, 208), "Ban hành kèm theo QĐ số 2088/BYT-QĐ ngày 06/11/1996", fnt(21, False), (252, 236, 198))

    ethics = [
        ("1.", "Chăm sóc sức khỏe cho mọi người là nghề cao quý; có lương tâm, trách nhiệm cao, hết lòng yêu nghề."),
        ("2.", "Tôn trọng pháp luật và thực hiện nghiêm túc các quy chế chuyên môn; không thử nghiệm khi chưa được phép."),
        ("3.", "Tôn trọng quyền khám chữa bệnh và bí mật riêng tư của người bệnh; không phân biệt đối xử, trung thực viện phí."),
        ("4.", "Khi tiếp xúc với người bệnh và gia đình luôn niềm nở, tận tình; trang phục chỉnh tề, giải thích rõ ràng."),
        ("5.", "Khi cấp cứu phải khẩn trương chẩn đoán, xử trí kịp thời, không được đùn đẩy người bệnh."),
        ("6.", "Kê đơn phù hợp với chẩn đoán, bảo đảm sử dụng thuốc hợp lý, an toàn; không vì lợi ích cá nhân."),
        ("7.", "Không được rời bỏ vị trí trong khi làm nhiệm vụ, theo dõi và xử trí kịp thời các diễn biến của người bệnh."),
        ("8.", "Khi người bệnh ra viện phải dặn dò chu đáo, hướng dẫn tiếp tục điều trị và tự chăm sóc sức khỏe."),
        ("9.", "Khi người bệnh tử vong phải thông cảm sâu sắc, chia buồn và hướng dẫn, giúp đỡ gia đình làm thủ tục."),
        ("10.", "Thật thà đoàn kết, tôn trọng đồng nghiệp, kính trọng các bậc thầy, sẵn sàng truyền thụ kiến thức."),
        ("11.", "Khi bản thân có thiếu sót phải tự giác nhận trách nhiệm về mình, không đổ lỗi cho đồng nghiệp, tuyến trước."),
        ("12.", "Hăng hái tham gia công tác tuyên truyền giáo dục sức khỏe, phòng chống dịch bệnh cứu chữa người bị nạn."),
    ]
    y = 240
    for idx, (num, text) in enumerate(ethics):
        bg = (248, 245, 232) if idx % 2 == 0 else (238, 234, 218)
        d.rectangle((48, y, W - 48, y + 84), fill=bg, outline=(196, 184, 154), width=2)
        d.rectangle((48, y, 108, y + 84), fill=VN_RED if idx % 2 == 0 else VN_BLUE)
        centered(d, (48, y, 108, y + 84), num, fnt(28, True), VN_GOLD if idx % 2 == 0 else VN_WHITE)
        # Proper sequential 2-line wrap (never skip words into line_a after line_b starts!)
        words = text.split()
        line_a, line_b = [], []
        on_b = False
        for w in words:
            if not on_b and len(" ".join(line_a + [w])) <= 56:
                line_a.append(w)
            else:
                on_b = True
                line_b.append(w)
        d.text((124, y + 14), " ".join(line_a), font=fnt(22, True), fill=VN_INK)
        if line_b:
            d.text((124, y + 48), " ".join(line_b), font=fnt(21, False), fill=(46, 52, 58))
        y += 88

    d.rectangle((48, H - 64, W - 48, H - 38), fill=VN_BLUE)
    centered(d, (48, H - 64, W - 48, H - 38), "LƯƠNG Y PHẢI NHƯ TỪ MẪU · NIÊM YẾT THƯỜNG TRỰC TẠI KHOA PHÒNG", fnt(18, True), VN_WHITE)
    grain(img, 4, 2088).save(PRINTS_DIR / "vn2005_twelve_ethics.png", optimize=True)


def make_hospital_fee_table_2005():
    """Authentic 2005 Vietnamese Public Hospital Fee & BHYT Notice Board (Blue & White enamel/mica)."""
    W, H = 1536, 1024
    img = Image.new("RGB", (W, H), VN_WHITE)
    d = ImageDraw.Draw(img)
    d.rectangle((14, 14, W - 14, H - 14), outline=VN_BLUE, width=10)
    d.rectangle((24, 24, W - 24, 184), fill=VN_BLUE)
    draw_cross(d, 102, 104, 38, VN_RED, VN_WHITE)
    centered(d, (170, 32, W - 40, 82), "SỞ Y TẾ ĐỊA PHƯƠNG · BỆNH VIỆN ĐA KHOA AN SINH", fnt(30, True), VN_BLUE_LT)
    centered(d, (170, 80, W - 40, 142), "BẢNG NIÊM YẾT GIÁ VIỆN PHÍ & QUY ĐỊNH BHYT (2005)", fnt(46, True), VN_WHITE)
    centered(d, (170, 140, W - 40, 178), "Áp dụng theo Nghị định 95/CP · Thông tư Liên bộ Y tế – Tài chính · QĐ 139/2002/QĐ-TTg", fnt(22, False), (218, 236, 250))

    # Left table: Service fees in 2005 VND
    tx0, ty0, tx1 = 42, 210, 976
    cols = [tx0, tx0 + 70, tx0 + 572, tx0 + 738, tx1]
    rows = [
        ("STT", "DANH MỤC DỊCH VỤ Y TẾ", "VIỆN PHÍ", "BHYT / NGHÈO"),
        ("01", "Khám bệnh lâm sàng (Nội, Ngoại, Nhi, TMH)", "3.000 đ", "Theo thẻ BHYT"),
        ("02", "Ngày giường Nội trú (Buồng 4–6 giường)", "15.000 đ", "Miễn / đồng chi"),
        ("03", "Tiêm tĩnh mạch / Thay băng vết thương nhỏ", "2.000 đ", "Theo danh mục"),
        ("04", "Xét nghiệm công thức máu · Đường huyết", "15.000 đ", "Theo chỉ định"),
        ("05", "Xét nghiệm nước tiểu · Sinh hóa thường quy", "12.000 đ", "Theo chỉ định"),
        ("06", "Chụp X-Quang tim phổi thẳng (Phim 30×40)", "25.000 đ", "Theo thẻ BHYT"),
        ("07", "Điện tâm đồ (ECG 3 cần) · Siêu âm ổ bụng", "20.000 đ", "Theo chỉ định"),
        ("08", "Tiểu phẫu cấp cứu · Khâu vết thương nhỏ", "35.000 đ", "Cấp cứu 24/24"),
        ("09", "Trẻ em dưới 6 tuổi · Hộ nghèo (QĐ 139)", "MIỄN PHÍ", "Quỹ Người nghèo"),
    ]
    y = ty0
    for idx, r in enumerate(rows):
        rh = 66 if idx == 0 else 72
        bg = VN_BLUE_DK if idx == 0 else ((236, 244, 252) if idx % 2 else VN_WHITE)
        if idx == len(rows) - 1:
            bg = (252, 240, 224)
        d.rectangle((cols[0], y, cols[-1], y + rh), fill=bg, outline=(108, 134, 166), width=2)
        for ci in range(4):
            d.line((cols[ci], y, cols[ci], y + rh), fill=(108, 134, 166), width=2)
            col_txt = VN_WHITE if idx == 0 else (VN_RED if idx == len(rows) - 1 and ci >= 2 else (VN_BLUE_DK if ci == 2 else VN_INK))
            if ci == 1 and idx > 0:
                d.text((cols[ci] + 12, y + rh // 2), r[ci], font=fnt(20, idx == len(rows) - 1), fill=col_txt, anchor="lm")
            else:
                centered(d, (cols[ci] + 4, y + 4, cols[ci + 1] - 4, y + rh - 4), r[ci], fnt(20 if idx == 0 else 19, idx == 0 or ci in (0, 2)), col_txt)
        y += rh

    # Right column: 2005 BHYT & Patient Step Guide
    rx0, rx1 = 998, W - 42
    d.rectangle((rx0, ty0, rx1, 628), fill=(242, 247, 254), outline=VN_BLUE, width=4)
    d.rectangle((rx0, ty0, rx1, ty0 + 58), fill=VN_BLUE)
    centered(d, (rx0, ty0, rx1, ty0 + 58), "QUY TRÌNH KHÁM BỆNH BHYT", fnt(24, True), VN_WHITE)
    steps = [
        "1. Xuất trình Thẻ BHYT (ép plastic)\n   kèm CMND hoặc Giấy chuyển tuyến.",
        "2. Mua Sổ khám bệnh (2.000 đ) và\n   nhận Phiếu số thứ tự tại Cửa số 1.",
        "3. Ngồi chờ tại băng ghế sảnh, nghe\n   gọi tên vào Phòng khám chuyên khoa.",
        "4. Đóng biên lai viện phí tại Quầy Thu\n   ngân trước khi làm XN / X-Quang.",
        "5. Cầm Đơn thuốc lĩnh thuốc BHYT\n   tại Quầy Dược (Cánh Đông sảnh).",
    ]
    sy = ty0 + 72
    for st in steps:
        d.multiline_text((rx0 + 18, sy), st, font=fnt(20, False), fill=VN_INK, spacing=5)
        sy += 68

    # Bottom right red notice box
    d.rectangle((rx0, 646, rx1, 932), fill=(254, 242, 238), outline=VN_RED, width=4)
    d.rectangle((rx0, 646, rx1, 700), fill=VN_RED)
    centered(d, (rx0, 646, rx1, 700), "QUYỀN LỢI & LƯU Ý BỆNH NHÂN", fnt(23, True), VN_GOLD)
    notes = (
        "• Giờ tiếp đón hành chính:\n"
        "  Sáng 07h00–11h30 | Chiều 13h30–16h30\n"
        "• Cấp cứu & Trực đêm: 24/24 giờ.\n"
        "• Nhận Biên lai thu tiền đỏ đóng dấu\n"
        "  Bệnh viện sau khi nộp viện phí.\n"
        "• Đường dây nóng phản ánh: 100"
    )
    d.multiline_text((rx0 + 18, 714), notes, font=fnt(19, True), fill=(74, 24, 22), spacing=8)

    d.rectangle((44, 948, W - 44, 994), fill=VN_BLUE_DK)
    centered(d, (44, 948, W - 44, 994), "BAN GIÁM ĐỐC BỆNH VIỆN ĐA KHOA AN SINH · CÔNG KHAI MINH BẠCH VIỆN PHÍ NĂM 2005", fnt(21, True), VN_WHITE)
    grain(img, 4, 20051).save(PRINTS_DIR / "vn2005_fee_table_bhyt.png", optimize=True)


def make_poster_dengue():
    """Authentic 2005 Vietnamese Ministry of Health Dengue Prevention Poster (Sốt xuất huyết)."""
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (246, 242, 224))
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=VN_RED, width=10)
    d.rectangle((26, 26, W - 26, 210), fill=VN_RED)
    centered(d, (30, 38, W - 30, 86), "BỘ Y TẾ · CHƯƠNG TRÌNH PHÒNG CHỐNG DỊCH", fnt(26, True), (254, 236, 198))
    centered(d, (30, 88, W - 30, 160), "PHÒNG CHỐNG SỐT XUẤT HUYẾT", fnt(42, True), VN_GOLD)
    centered(d, (30, 158, W - 30, 202), "KHÔNG CÓ LOĂNG QUĂNG, BỌ GẬY — KHÔNG CÓ SỐT XUẤT HUYẾT", fnt(21, True), VN_WHITE)

    # Stylized iconic mosquito-prohibition emblem in top-center
    cx, cy, rad = W // 2, 360, 118
    d.ellipse((cx - rad, cy - rad, cx + rad, cy + rad), fill=(252, 248, 236), outline=VN_RED, width=16)
    # Stylized mosquito body + wings
    d.ellipse((cx - 12, cy - 42, cx + 12, cy + 52), fill=(36, 38, 42))
    d.ellipse((cx - 76, cy - 28, cx - 8, cy + 8), fill=(112, 128, 138), outline=(42, 48, 52), width=3)
    d.ellipse((cx + 8, cy - 28, cx + 76, cy + 8), fill=(112, 128, 138), outline=(42, 48, 52), width=3)
    for lx in (-48, -32, 32, 48):
        d.line((cx, cy + 10, cx + lx, cy + 62), fill=(36, 38, 42), width=5)
    d.line((cx - 82, cy - 82, cx + 82, cy + 82), fill=VN_RED, width=18)

    items = [
        ("1. ĐẬY KÍN CHUM, VẠI, BỂ NƯỚC", "Thả cá bảy màu diệt loăng quăng, bọ gậy hàng tuần."),
        ("2. LẬT ÚP DỤNG CỤ CHỨA NƯỚC", "Thu gom vỏ chai, lốp xe cũ, gáo dừa quanh nhà ở."),
        ("3. NGỦ MÀN KỂ CẢ BAN NGÀY", "Mặc quần áo dài tay, dọn dẹp nhà cửa thoáng mát."),
        ("4. KHI SỐT CAO ĐỘT NGỘT", "Đưa ngay đến Cơ sở Y tế khám — không tự ý truyền dịch!"),
    ]
    y = 514
    for idx, (head, desc) in enumerate(items):
        d.rounded_rectangle((46, y, W - 46, y + 102), radius=12, fill=(252, 250, 242), outline=VN_BLUE, width=3)
        d.rectangle((46, y, W - 46, y + 42), fill=VN_BLUE if idx < 3 else VN_RED)
        d.text((66, y + 21), head, font=fnt(23, True), fill=VN_WHITE, anchor="lm")
        d.text((66, y + 72), desc, font=fnt(22, False), fill=VN_INK, anchor="lm")
        y += 116

    d.rectangle((46, H - 64, W - 46, H - 28), fill=VN_GREEN)
    centered(d, (46, H - 64, W - 46, H - 28), "TRUNG TÂM TRUYỀN THÔNG GIÁO DỤC SỨC KHỎE · AN SINH 2005", fnt(19, True), VN_WHITE)
    grain(img, 5, 20052).save(PRINTS_DIR / "vn2005_poster_dengue.png", optimize=True)


def make_poster_vaccine():
    """Authentic 2005 Vietnamese Expanded Program on Immunization Poster (Tiêm chủng Mở rộng)."""
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (238, 246, 252))
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=VN_BLUE, width=10)
    d.rectangle((26, 26, W - 26, 204), fill=VN_BLUE)
    draw_cross(d, 96, 115, 36, VN_RED, VN_WHITE)
    centered(d, (150, 38, W - 36, 86), "BỘ Y TẾ · CHƯƠNG TRÌNH QUỐC GIA", fnt(25, True), VN_BLUE_LT)
    centered(d, (150, 84, W - 36, 152), "TIÊM CHỦNG MỞ RỘNG", fnt(48, True), VN_GOLD)
    centered(d, (150, 152, W - 36, 196), "VÌ TƯƠNG LAI KHỎE MẠNH CỦA TRẺ EM VIỆT NAM", fnt(22, True), VN_WHITE)

    # 6 classic EPI diseases (2005 Vietnam: Lao, Bạch hầu, Ho gà, Uốn ván, Bại liệt, Sởi + Viêm gan B)
    d.rounded_rectangle((46, 232, W - 46, 404), radius=14, fill=(252, 248, 230), outline=VN_GREEN, width=4)
    centered(d, (56, 244, W - 56, 294), "ĐƯA TRẺ DƯỚI 1 TUỔI ĐI TIÊM PHÒNG ĐẦY ĐỦ", fnt(27, True), VN_RED)
    centered(d, (56, 294, W - 56, 344), "MIỄN PHÍ TẠI PHÒNG TIÊM CHỦNG KHỐI K-A", fnt(25, True), VN_BLUE)
    centered(d, (56, 344, W - 56, 392), "Thứ Tư hàng tuần · 07h30 – 11h00 · Mang theo Phiếu tiêm", fnt(22, False), VN_INK)

    vaccines = [
        ("SƠ SINH", "Tiêm phòng Lao (BCG) & Viêm gan B mũi 0"),
        ("2 THÁNG", "Bạch hầu – Ho gà – Uốn ván (DPT 1) & Uống Bại liệt"),
        ("3 THÁNG", "DPT mũi 2 · Uống vắc-xin Bại liệt lần 2"),
        ("4 THÁNG", "DPT mũi 3 · Uống vắc-xin Bại liệt lần 3"),
        ("9 THÁNG", "Tiêm phòng Sởi · Theo dõi sau tiêm 30 phút"),
    ]
    y = 434
    for age, desc in vaccines:
        d.rectangle((46, y, W - 46, y + 92), fill=VN_WHITE, outline=(120, 154, 188), width=3)
        d.rectangle((46, y, 214, y + 92), fill=VN_GREEN)
        centered(d, (46, y, 214, y + 92), age, fnt(26, True), VN_WHITE)
        d.text((232, y + 46), desc, font=fnt(22, True), fill=VN_INK, anchor="lm")
        y += 104

    d.rectangle((46, H - 64, W - 46, H - 28), fill=VN_RED)
    centered(d, (46, H - 64, W - 46, H - 28), "TIÊM CHỦNG ĐẦY ĐỦ, ĐÚNG LỊCH LÀ BẢO VỆ CON EM CHÚNG TA", fnt(20, True), VN_GOLD)
    grain(img, 5, 20053).save(PRINTS_DIR / "vn2005_poster_vaccine.png", optimize=True)


def make_red_bloc_calendar_2005():
    """Iconic 2005 Vietnamese Red-and-Gold Wall Bloc Calendar showing Friday 18/11/2005 (17/10 Ất Dậu)."""
    W, H = 512, 768
    img = Image.new("RGB", (W, H), (164, 20, 20))
    d = ImageDraw.Draw(img)
    # Ornate red lacquer cardboard backing with gold border & festive header
    d.rectangle((12, 12, W - 12, H - 12), outline=VN_GOLD, width=6)
    d.rectangle((22, 22, W - 22, 264), fill=(184, 24, 22), outline=VN_GOLD, width=3)
    draw_star(d, W // 2, 74, 28, VN_GOLD)
    centered(d, (32, 108, W - 32, 168), "CHÚC MỪNG NĂM MỚI", fnt(34, True), VN_GOLD)
    centered(d, (32, 168, W - 32, 246), "2005 · ẤT DẬU", fnt(48, True), (255, 240, 174))

    # Metal tear-off clamp bar
    d.rectangle((56, 280, W - 56, 312), fill=(198, 168, 72), outline=(112, 88, 28), width=3)
    for rx in (110, W // 2, W - 110):
        d.ellipse((rx - 9, 287, rx + 9, 305), fill=(92, 74, 24))

    # Tear-off paper sheet: 18 THÁNG 11 NĂM 2005 · THỨ SÁU · 17/10 Ất Dậu
    sx0, sy0, sx1, sy1 = 56, 312, W - 56, H - 36
    d.rectangle((sx0, sy0, sx1, sy1), fill=(250, 248, 238), outline=(146, 138, 122), width=3)
    d.rectangle((sx0 + 10, sy0 + 10, sx1 - 10, sy0 + 68), fill=VN_RED)
    centered(d, (sx0 + 10, sy0 + 10, sx1 - 10, sy0 + 68), "THÁNG 11 · 2005", fnt(34, True), VN_WHITE)
    centered(d, (sx0 + 10, sy0 + 76, sx1 - 10, sy0 + 124), "THỨ SÁU  ·  FRIDAY", fnt(25, True), VN_BLUE)
    # Huge bold red/blue date number "18"
    centered(d, (sx0 + 10, sy0 + 124, sx1 - 10, sy0 + 300), "18", fnt(168, True), VN_RED)
    d.line((sx0 + 24, sy0 + 308, sx1 - 24, sy0 + 308), fill=VN_BLUE, width=3)
    # Lunar calendar footer (verified 18/11/2005 = 17/10 Ất Dậu, ngày Bính Ngọ, tháng Đinh Hợi!)
    centered(d, (sx0 + 10, sy0 + 318, sx1 - 10, sy0 + 358), "ÂM LỊCH: 17 / 10 ẤT DẬU", fnt(24, True), VN_BLUE_DK)
    centered(d, (sx0 + 10, sy0 + 358, sx1 - 10, sy0 + 394), "Ngày Bính Ngọ · Tháng Đinh Hợi", fnt(18, False), (62, 68, 72))
    centered(d, (sx0 + 10, sy0 + 392, sx1 - 10, sy1 - 8), "Bệnh viện Đa khoa An Sinh", fnt(16, True), VN_RED)
    grain(img, 4, 20054).save(PRINTS_DIR / "vn2005_calendar_2005.png", optimize=True)


def make_parking_fees_2005():
    """Authentic 2005 Vietnamese Hospital Bike/Motorbike Parking Fee Sign (500đ / 1.000đ)."""
    W, H = 768, 512
    img = Image.new("RGB", (W, H), VN_BLUE)
    d = ImageDraw.Draw(img)
    d.rectangle((14, 14, W - 14, H - 14), outline=VN_WHITE, width=8)
    d.rectangle((26, 26, W - 26, 134), fill=VN_BLUE_DK, outline=VN_GOLD, width=3)
    centered(d, (30, 32, W - 30, 92), "NHÀ ĐỂ XE BỆNH NHÂN", fnt(46, True), VN_GOLD)
    centered(d, (30, 92, W - 30, 128), "BỆNH VIỆN ĐA KHOA AN SINH · QUY ĐỊNH NĂM 2005", fnt(22, True), VN_WHITE)

    rows = [
        ("XE ĐẠP (NGÀY / ĐÊM)", "500 đ / 1.000 đ"),
        ("XE MÁY (NGÀY / ĐÊM)", "1.000 đ / 2.000 đ"),
    ]
    y = 160
    for lbl, price in rows:
        d.rounded_rectangle((42, y, W - 42, y + 96), radius=10, fill=VN_WHITE, outline=VN_GOLD, width=4)
        d.text((62, y + 48), lbl, font=fnt(25, True), fill=VN_BLUE_DK, anchor="lm")
        d.text((W - 62, y + 48), price, font=fnt(28, True), fill=VN_RED, anchor="rm")
        y += 116

    d.rectangle((42, 404, W - 42, 476), fill=VN_RED)
    centered(d, (42, 404, W - 42, 476), "ĐỀ NGHỊ LẤY VÉ TRƯỚC KHI GỬI · KHÓA CỔ CẨN THẬN", fnt(24, True), VN_GOLD)
    grain(img, 5, 20055).save(PRINTS_DIR / "vn2005_parking_fees.png", optimize=True)


def make_visiting_nosmoke_board():
    """Visiting hours + No Smoking notice board (11h00-13h00 & 16h30-20h30)."""
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), VN_WHITE)
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=VN_BLUE, width=10)
    d.rectangle((26, 26, W - 26, 166), fill=VN_BLUE)
    centered(d, (30, 38, W - 30, 102), "GIỜ THĂM BỆNH NHÂN", fnt(48, True), VN_WHITE)
    centered(d, (30, 102, W - 30, 156), "BỆNH VIỆN ĐA KHOA AN SINH · KHOA NỘI TRÚ", fnt(24, True), VN_BLUE_LT)

    # Visiting hours box
    d.rounded_rectangle((48, 198, W - 48, 466), radius=14, fill=(242, 247, 254), outline=VN_BLUE, width=4)
    centered(d, (60, 214, W - 60, 272), "BUỔI SÁNG:   11h00 – 13h00", fnt(38, True), VN_BLUE_DK)
    centered(d, (60, 280, W - 60, 338), "BUỔI CHIỀU:  16h30 – 20h30", fnt(38, True), VN_BLUE_DK)
    d.line((88, 356, W - 88, 356), fill=(136, 164, 198), width=3)
    centered(d, (60, 372, W - 60, 452), "Ngoài giờ quy định chỉ 01 người nhà có Thẻ Chăm Nuôi\nđược ở lại buồng bệnh. Giữ yên lặng tuyệt đối!", fnt(23, True), VN_INK)

    # Giant iconic NO SMOKING emblem
    cx, cy, rad = W // 2, 668, 146
    d.ellipse((cx - rad, cy - rad, cx + rad, cy + rad), fill=VN_WHITE, outline=VN_RED, width=22)
    # Cigarette + rising smoke lines
    d.rectangle((cx - 96, cy - 12, cx + 88, cy + 16), fill=(238, 236, 228), outline=(44, 44, 44), width=3)
    d.rectangle((cx - 96, cy - 12, cx - 42, cy + 16), fill=(214, 152, 66), outline=(44, 44, 44), width=2)
    d.rectangle((cx + 76, cy - 12, cx + 92, cy + 16), fill=(198, 42, 28))
    for sx in (76, 86):
        d.arc((cx + sx - 18, cy - 82, cx + sx + 18, cy - 16), 250, 70, fill=(96, 102, 108), width=5)
    d.line((cx - 102, cy - 102, cx + 102, cy + 102), fill=VN_RED, width=22)

    d.rectangle((48, 846, W - 48, 976), fill=VN_RED)
    centered(d, (48, 852, W - 48, 922), "CẤM HÚT THUỐC LÁ", fnt(52, True), VN_GOLD)
    centered(d, (48, 920, W - 48, 970), "KHÔNG KHẠC NHỔ · KHÔNG ĐUN NẤU TRONG BUỒNG BỆNH", fnt(22, True), VN_WHITE)
    grain(img, 4, 20056).save(PRINTS_DIR / "vn2005_visiting_nosmoke.png", optimize=True)


# --------------------------------------------------------------------------------------
# 2. 2048x2048 4x4 SHARED PRINT ATLAS FOR CYCLES PBR PROPS
# --------------------------------------------------------------------------------------

def make_vn2005_atlas():
    S = 512
    atlas = Image.new("RGB", (S * 4, S * 4), VN_CREAM)

    def put(col: int, row: int, cell: Image.Image):
        atlas.paste(cell.resize((S, S), Image.Resampling.LANCZOS), (col * S, row * S))

    # (0,0) Vietnamese Thermos Floral Metal Wrap (Red background w/ classic peony-gold bands — AR03 clean)
    c = Image.new("RGB", (S, S), (168, 26, 28))
    d = ImageDraw.Draw(c)
    d.rectangle((0, 0, S, 46), fill=(218, 178, 72))
    d.rectangle((0, S - 46, S, S), fill=(218, 178, 72))
    d.rectangle((0, 46, S, 64), fill=(116, 18, 18))
    d.rectangle((0, S - 64, S, S - 46), fill=(116, 18, 18))
    for fx, fy, rad in ((130, 210, 62), (380, 250, 70), (255, 345, 56)):
        # Layered floral blossom silhouette
        for k in range(8):
            ang = math.radians(k * 45)
            px = fx + math.cos(ang) * rad * 0.55
            py = fy + math.sin(ang) * rad * 0.55
            d.ellipse((px - 28, py - 28, px + 28, py + 28), fill=(242, 186, 176), outline=(146, 36, 42), width=2)
        d.ellipse((fx - 24, fy - 24, fx + 24, fy + 24), fill=(244, 212, 74))
        for lx, ly in ((fx - 64, fy + 48), (fx + 56, fy - 42)):
            d.ellipse((lx - 26, ly - 12, lx + 26, ly + 12), fill=(36, 118, 66))
    put(0, 0, c)

    # (1,0) Sedge Mat Traditional Red-Bordered Weave (Chiếu cói viền vải đỏ dệt hoa văn)
    yy, xx = np.mgrid[0:S, 0:S]
    reed = 0.5 + 0.5 * np.sin(xx * 0.62)
    warp = 0.5 + 0.5 * np.sin(yy * 0.16)
    weave = 0.65 * reed + 0.35 * warp
    mat_rgb = np.stack([
        0.74 + 0.12 * weave,
        0.65 + 0.11 * weave,
        0.42 + 0.08 * weave,
    ], axis=-1)
    c = Image.fromarray(np.clip(mat_rgb * 255, 0, 255).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(c)
    # Red cotton stitched edge tape & traditional diamond center motif
    d.rectangle((0, 0, S, 36), fill=(158, 28, 28))
    d.rectangle((0, S - 36, S, S), fill=(158, 28, 28))
    d.rectangle((0, 0, 28, S), fill=(158, 28, 28))
    d.rectangle((S - 28, 0, S, S), fill=(158, 28, 28))
    for rx in range(64, S - 40, 88):
        d.polygon([(rx, 92), (rx + 28, 122), (rx, 152), (rx - 28, 122)], outline=(148, 34, 30), width=6)
        d.polygon([(rx, S - 92), (rx + 28, S - 122), (rx, S - 152), (rx - 28, S - 122)], outline=(148, 34, 30), width=6)
    centered(d, (60, 210, S - 60, 302), "AN SINH · NỘI TRÚ", fnt(32, True), (144, 38, 34))
    put(1, 0, c)

    # (2,0) Vietnamese Blue-and-White Striped Patient Textile (Vải sọc xanh-trắng bệnh viện VN 2005)
    c = Image.new("RGB", (S, S), (236, 240, 238))
    d = ImageDraw.Draw(c)
    for x in range(0, S, 32):
        d.rectangle((x, 0, x + 14, S), fill=(92, 146, 194))
        d.line((x + 17, 0, x + 17, S), fill=(154, 188, 218), width=2)
    put(2, 0, c)

    # (3,0) Glass-Top Desk Tucked Internal Phone Directory & Shift Chart (Dưới mặt kính bàn làm việc)
    c = Image.new("RGB", (S, S), (222, 234, 228))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), fill=(242, 238, 224), outline=(56, 78, 86), width=4)
    d.rectangle((22, 22, S - 22, 90), fill=VN_BLUE)
    centered(d, (22, 22, S - 22, 90), "DANH BẠ ĐIỆN THOẠI NỘI BỘ · AN SINH", fnt(22, True), VN_WHITE)
    ext_rows = [
        ("100", "Trực Ban & Đường dây nóng"),
        ("101", "Quầy Tiếp nhận – Lễ tân đêm"),
        ("102", "Khoa Cấp cứu – Hồi sức (K-D)"),
        ("105", "Khoa Khám bệnh – Thu ngân BHYT"),
        ("108", "Khoa Xét nghiệm – X-Quang"),
        ("201", "Trạm Điều dưỡng Khoa Nội (2F)"),
        ("205", "Khoa Điều trị Nội trú (K-C)"),
        ("301", "Ban Giám đốc – Phòng KHTH"),
    ]
    y = 104
    for ext, name in ext_rows:
        d.rectangle((28, y, 108, y + 44), fill=VN_BLUE_LT, outline=(96, 118, 136), width=2)
        d.rectangle((108, y, S - 28, y + 44), fill=VN_WHITE, outline=(96, 118, 136), width=2)
        centered(d, (28, y, 108, y + 44), ext, fnt(22, True), VN_RED)
        d.text((120, y + 22), name, font=fnt(19, True), fill=VN_INK, anchor="lm")
        y += 48
    put(3, 0, c)

    # (0,1) 2005 CRT Desktop Monitor Screen (Windows 98/2000 style BHYT Fee Software UI)
    c = Image.new("RGB", (S, S), (32, 96, 112))  # Classic Teal desktop
    d = ImageDraw.Draw(c)
    # Classic grey window
    d.rectangle((28, 36, S - 28, S - 58), fill=(212, 208, 200), outline=(64, 64, 64), width=3)
    d.rectangle((32, 40, S - 32, 82), fill=(12, 42, 128))
    d.text((44, 61), "QUẢN LÝ VIỆN PHÍ & BHYT 2005 - [AN SINH]", font=fnt(16, True), fill=VN_WHITE, anchor="lm")
    # Toolbar & table inside app
    d.rectangle((40, 92, S - 40, 126), fill=(236, 234, 228), outline=(128, 128, 128), width=2)
    d.text((52, 109), "Hồ sơ   Thu ngân   BHYT   Kho Dược   Báo cáo", font=fnt(16, False), fill=VN_INK, anchor="lm")
    d.rectangle((40, 136, S - 40, S - 76), fill=VN_WHITE, outline=(96, 96, 96), width=2)
    for ri, row_txt in enumerate((
        "MÃ BN      KHOA KHÁM          BHYT       SỐ TIỀN",
        "05-1182    Nội Tổng hợp       80%         3.000 đ",
        "05-1183    Cấp cứu 115        Miễn            0 đ",
        "05-1184    Xét nghiệm máu     80%        15.000 đ",
        "05-1185    Chụp X-Quang       Dịch vụ    25.000 đ",
        "05-1186    Nội trú P.202      QĐ 139          0 đ",
    )):
        ry = 148 + ri * 44
        if ri == 0:
            d.rectangle((44, ry - 4, S - 44, ry + 34), fill=(208, 222, 240))
        d.text((52, ry + 14), row_txt, font=fnt(15, ri == 0), fill=VN_BLUE_DK if ri == 0 else VN_INK, anchor="lm")
    # Bottom classic taskbar
    d.rectangle((0, S - 42, S, S), fill=(198, 194, 186), outline=(240, 240, 240), width=2)
    d.rectangle((8, S - 36, 98, S - 6), fill=(214, 210, 202), outline=(64, 64, 64), width=2)
    centered(d, (8, S - 36, 98, S - 6), "Bắt đầu", fnt(16, True), VN_INK)
    d.text((S - 84, S - 21), "11/2005", font=fnt(15, True), fill=VN_INK, anchor="lm")
    put(0, 1, c)

    # (1,1) 2005 Waiting Hall CRT TV 21" Screen (Vietnamese Health Broadcast / Queue Screen)
    c = Image.new("RGB", (S, S), (18, 54, 118))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, 96), fill=(156, 26, 24))
    centered(d, (18, 18, S - 18, 96), "BỆNH VIỆN ĐA KHOA AN SINH · THÔNG BÁO", fnt(21, True), VN_GOLD)
    d.rounded_rectangle((32, 122, S - 32, 344), radius=12, fill=(24, 78, 152), outline=(146, 198, 248), width=4)
    centered(d, (40, 140, S - 40, 212), "MỜI BỆNH NHÂN SỐ:  042", fnt(34, True), VN_GOLD)
    centered(d, (40, 218, S - 40, 276), "VÀO PHÒNG KHÁM NỘI — TẦNG 1", fnt(26, True), VN_WHITE)
    centered(d, (40, 278, S - 40, 326), "Chuẩn bị sẵn Sổ khám bệnh & Thẻ BHYT", fnt(20, False), VN_BLUE_LT)
    d.rectangle((0, S - 74, S, S), fill=(14, 34, 68))
    centered(d, (16, S - 70, S - 16, S - 6), "PHÒNG CHỐNG SỐT XUẤT HUYẾT · BỘ Y TẾ 2005", fnt(16, True), (242, 244, 232))
    put(1, 1, c)

    # (2,1) Classic Vietnamese Ceiling Fan 5-Speed Regulator Box & Bakelite Switch Face
    c = Image.new("RGB", (S, S), (232, 228, 212))
    d = ImageDraw.Draw(c)
    d.rectangle((22, 22, S - 22, S - 22), outline=(74, 76, 70), width=8)
    centered(d, (30, 38, S - 30, 96), "HỘP SỐ QUẠT TRẦN", fnt(32, True), VN_BLUE_DK)
    centered(d, (30, 96, S - 30, 134), "ĐIỆN CƠ 220V · 50Hz", fnt(22, False), (72, 74, 68))
    # Circular speed scale 0..5
    cx, cy, rr = S // 2, 304, 124
    d.ellipse((cx - rr, cy - rr, cx + rr, cy + rr), fill=(244, 242, 232), outline=(64, 68, 66), width=5)
    for idx, lbl in enumerate(("0", "1", "2", "3", "4", "5")):
        ang = math.radians(-140 + idx * 56)
        tx = cx + math.cos(ang) * (rr + 28)
        ty = cy + math.sin(ang) * (rr + 28)
        d.text((tx, ty), lbl, font=fnt(34, True), fill=VN_RED if idx == 0 else VN_INK, anchor="mm")
    put(2, 1, c)

    # (3,1) Condensed Milk Can / Medicine Box / BHYT Exam Booklet Labels (AR03 fictional)
    c = Image.new("RGB", (S, S), (242, 234, 194))
    d = ImageDraw.Draw(c)
    # Top half: Golden-cream condensed milk can label (fictional "SỮA ĐẶC CÓ ĐƯỜNG · DINH DƯỠNG")
    d.rectangle((0, 0, S, 248), fill=(242, 226, 152))
    d.rectangle((0, 0, S, 42), fill=VN_RED)
    d.rectangle((0, 208, S, 248), fill=VN_RED)
    centered(d, (20, 54, S - 20, 132), "SỮA ĐẶC CÓ ĐƯỜNG", fnt(42, True), VN_RED_DARK)
    centered(d, (20, 132, S - 20, 194), "BỔ DƯỠNG CHO NGƯỜI BỆNH · 380g", fnt(24, True), VN_BLUE_DK)
    # Bottom half: Classic Pink/Blue BHYT Outpatient Exam Booklet cover ("SỔ KHÁM BỆNH")
    d.rectangle((0, 256, S, S), fill=(238, 214, 216), outline=VN_RED, width=6)
    centered(d, (20, 276, S - 20, 326), "BỆNH VIỆN ĐA KHOA AN SINH", fnt(26, True), VN_BLUE_DK)
    centered(d, (20, 336, S - 20, 412), "SỔ KHÁM BỆNH", fnt(52, True), VN_RED)
    centered(d, (20, 420, S - 20, 488), "BẢO HIỂM Y TẾ · NĂM 2005", fnt(26, True), VN_INK)
    put(3, 1, c)

    # (0,2) Blue Enamel Counter Sign: QUẦY THU NGÂN · BHYT
    c = Image.new("RGB", (S, S), VN_BLUE)
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=VN_WHITE, width=8)
    centered(d, (24, 68, S - 24, 240), "QUẦY THU NGÂN\nVIỆN PHÍ · BHYT", fnt(46, True), VN_WHITE)
    d.line((48, 274, S - 48, 274), fill=VN_GOLD, width=5)
    centered(d, (24, 304, S - 24, 448), "XUẤT TRÌNH THẺ BHYT\n& NHẬN BIÊN LAI ĐỎ", fnt(30, True), VN_GOLD)
    put(0, 2, c)

    # (1,2) Blue Enamel Counter Sign: QUẦY CẤP PHÁT THUỐC BHYT
    c = Image.new("RGB", (S, S), VN_BLUE)
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=VN_WHITE, width=8)
    centered(d, (24, 68, S - 24, 240), "QUẦY PHÁT THUỐC\nTHEO ĐƠN BHYT", fnt(44, True), VN_WHITE)
    d.line((48, 274, S - 48, 274), fill=VN_GOLD, width=5)
    centered(d, (24, 304, S - 24, 448), "KIỂM TRA ĐỦ THUỐC\nTRƯỚC KHI RỜI QUẦY", fnt(28, True), VN_GOLD)
    put(1, 2, c)

    # (2,2) Vietnamese Red Flag (for Courtyard Flagpole in Layer B 2005!)
    c = Image.new("RGB", (S, S), (192, 24, 24))
    d = ImageDraw.Draw(c)
    draw_star(d, S * 0.5, S * 0.5, S * 0.25, (250, 218, 36))
    put(2, 2, c)

    # (3,2) Granite Courtyard Bench Donor Engraving ("BỆNH VIỆN AN SINH · KÍNH TẶNG 2001")
    c = Image.new("RGB", (S, S), (192, 194, 186))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(92, 96, 94), width=6)
    centered(d, (24, 124, S - 24, 250), "BỆNH VIỆN AN SINH", fnt(34, True), VN_BLUE_DK)
    centered(d, (24, 260, S - 24, 372), "CÁN BỘ Y TẾ KÍNH TẶNG · 2001", fnt(23, True), VN_RED)
    put(3, 2, c)

    # (0,3) Red Slogan Banner preview cell
    put(0, 3, Image.open(PRINTS_DIR / "vn2005_slogan_luong_y.png"))
    # (1,3) Red Bloc Calendar 2005 cell
    put(1, 3, Image.open(PRINTS_DIR / "vn2005_calendar_2005.png"))
    # (2,3) Parking Fee Sign 2005 cell
    put(2, 3, Image.open(PRINTS_DIR / "vn2005_parking_fees.png"))
    # (3,3) Visiting Hours & No Smoking cell
    put(3, 3, Image.open(PRINTS_DIR / "vn2005_visiting_nosmoke.png"))

    grain(atlas, 3, 20059).save(PRINTS_DIR / "labels_vn2005_hospital_atlas.png", optimize=True)


def _fit_font(draw: ImageDraw.ImageDraw, text: str, max_w: int, start_sz: int, bold: bool = True, min_sz: int = 16):
    sz = start_sz
    while sz > min_sz:
        ff = fnt(sz, bold)
        bb = draw.textbbox((0, 0), text, font=ff)
        if (bb[2] - bb[0]) <= max_w:
            return ff
        sz -= 2
    return fnt(min_sz, bold)


def upgrade_vn2005_campus_signs_and_facades():
    """Upgrade campus exterior/interior hospital plaques to authentic 2005 Vietnamese Enamel Blue/White
    & Red/Gold institutional identity (R105-R106) and warm Layer-B 2005 ochre-cream limewash facades (R107),
    strictly preserving Sign_MainArch 0.80 safe width (DEC-V44-P0) and Layer-R 2012 horror weathering."""

    def make_vn_banner(name: str, title: str, sub: str, bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE,
                       accent=VN_GOLD, size=(1024, 256), red_cross: bool = False, seed: int = 9100):
        w, h = size
        img = Image.new("RGB", size, bg)
        d = ImageDraw.Draw(img)
        d.rectangle((10, 10, w - 11, h - 11), outline=border, width=6)
        d.rectangle((22, 22, w - 23, h - 23), outline=accent, width=2)
        # Corner rivets
        for rx in (34, w - 34):
            for ry in (34, h - 34):
                d.ellipse((rx - 5, ry - 5, rx + 5, ry + 5), fill=(176, 180, 174), outline=(44, 48, 52), width=1)
        x_left = 36
        if red_cross:
            box_sz = int(h * 0.56)
            bx0 = 42
            by0 = (h - box_sz) // 2
            d.rectangle((bx0, by0, bx0 + box_sz, by0 + box_sz), fill=VN_WHITE, outline=VN_RED, width=4)
            draw_cross(d, bx0 + box_sz // 2, h // 2, int(box_sz * 0.34), VN_RED)
            x_left = bx0 + box_sz + 24
        usable_w = int((w - x_left - 36) * 0.90) if red_cross else int(w * 0.80)
        cx = (x_left + w - 36) // 2 if red_cross else w // 2
        f_t = _fit_font(d, title, usable_w, int(h * 0.31), bold=True)
        f_s = _fit_font(d, sub, usable_w, int(h * 0.145), bold=True) if sub else None
        if sub:
            d.text((cx, int(h * 0.38)), title, font=f_t, fill=fg, anchor="mm")
            d.line((x_left + 16, int(h * 0.61), w - 52, int(h * 0.61)), fill=accent, width=3)
            d.text((cx, int(h * 0.78)), sub, font=f_s, fill=accent if bg != VN_WHITE else VN_BLUE_DK, anchor="mm")
        else:
            d.text((cx, h // 2), title, font=f_t, fill=fg, anchor="mm")
        grain(img, 4, seed).save(TEX_DIR / f"{name}.png", optimize=True)

    # Authentic 2005 Vietnamese Public Hospital Enamel Blue & White signage across all 6 blocks
    make_vn_banner("Sign_MainArch", "BỆNH VIỆN ĐA KHOA AN SINH", "THÀNH LẬP 1987  ·  LƯƠNG Y NHƯ TỪ MẪU",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(1024, 256), red_cross=False, seed=9101)
    make_vn_banner("Sign_KB_Outpatient", "KHOA KHÁM BỆNH", "ĐĂNG KÝ BHYT  ·  NỘI – NGOẠI – NHI  ·  NHÀ THUỐC",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(1024, 256), red_cross=True, seed=9102)
    make_vn_banner("Sign_KC_Inpatient", "KHỐI ĐIỀU TRỊ NỘI TRÚ", "KHOA NỘI – NGOẠI – SẢN  ·  GIỮ GÌN TRẬT TỰ VỆ SINH",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(1024, 256), red_cross=True, seed=9103)
    make_vn_banner("Sign_KE_Admin", "KHỐI HÀNH CHÍNH – QUẢN TRỊ", "KẾ HOẠCH TỔNG HỢP  ·  TÀI CHÍNH  ·  HỘI TRƯỜNG GIAO BAN",
                   bg=VN_BLUE_DK, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(1024, 256), red_cross=False, seed=9104)
    make_vn_banner("Sign_NightGate", "CỔNG PHỤ TRỰC ĐÊM", "TIẾP NHẬN CẤP CỨU & TRỰC NGOÀI GIỜ · 18h00 – 06h00",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(768, 224), red_cross=True, seed=9105)
    make_vn_banner("Sign_Pharmacy", "QUẦY PHÁT THUỐC BHYT", "CẤP PHÁT THEO ĐƠN BÁC SĨ",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(512, 180), red_cross=True, seed=9106)
    make_vn_banner("Sign_XRay", "KHOA CHẨN ĐOÁN HÌNH ẢNH", "X-QUANG · ĐIỆN TIM · SIÊU ÂM",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(512, 180), red_cross=False, seed=9107)
    make_vn_banner("Sign_Ward102", "BUỒNG BỆNH 102", "KHOA NỘI TỔNG HỢP · 06 GIƯỜNG",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(512, 180), red_cross=False, seed=9108)
    make_vn_banner("Sign_Ward201", "BUỒNG BỆNH 201", "KHU B · NỘI TRÚ TẦNG 2",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(512, 180), red_cross=False, seed=9109)
    make_vn_banner("Sign_Ward202", "BUỒNG BỆNH 202", "KHU B · NỘI TRÚ TẦNG 2",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(512, 180), red_cross=False, seed=9110)
    make_vn_banner("Sign_CourtyardCanteen", "QUẦY NƯỚC SÔI · CĂNG-TIN BỆNH VIỆN", "CẤP NƯỚC SÔI MIỄN PHÍ · CHÁO DINH DƯỠNG · 05h30 – 21h00",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(768, 224), red_cross=False, seed=9111)
    make_vn_banner("Sign_KB_Registration", "ĐÓN TIẾP · THU NGÂN · BẢO HIỂM Y TẾ", "LẤY SỐ THỨ TỰ KHÁM BỆNH · GIỜ LÀM VIỆC 07h00 – 16h30",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_GOLD, size=(1024, 256), red_cross=True, seed=9112)
    make_vn_banner("Sign_KB_Clinics", "DÃY PHÒNG KHÁM CHUYÊN KHOA", "NỘI · NGOẠI · NHI · TAI MŨI HỌNG · SẢN",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(768, 224), red_cross=False, seed=9113)
    make_vn_banner("Sign_KB_Lab", "KHOA XÉT NGHIỆM · LẤY MẪU", "HUYẾT HỌC · SINH HÓA · NƯỚC TIỂU",
                   bg=VN_BLUE, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(768, 224), red_cross=False, seed=9114)
    make_vn_banner("Sign_KE_BriefingHall", "BỆNH VIỆN ĐA KHOA AN SINH · HỘI TRƯỜNG", "LƯƠNG Y NHƯ TỪ MẪU · VÌ SỨC KHỎE NHÂN DÂN",
                   bg=VN_RED, fg=VN_GOLD, border=VN_GOLD, accent=VN_WHITE, size=(1024, 256), red_cross=False, seed=9115)

    # Upgrade K-A 1F-3F internal room plaques (Sign_AnSinh_KA_*.png) from muted dark slate to crisp 2005 VN Enamel Blue
    ka_blue_plaques = [
        ("KA_LinkKB",      "SẢNH NỐI KHOA KHÁM",        "← KHU NGOẠI TRÚ K-B · THANG CÁNG",  VN_BLUE),
        ("KA_TrucBS",      "PHÒNG TRỰC BÁC SĨ",         "TRỰC CHUYÊN MÔN 24/24",             VN_BLUE),
        ("KA_VLTL",        "PHÒNG PHỤC HỒI · LƯU BỆNH", "TẬP VẬN ĐỘNG · CHĂM SÓC",           VN_BLUE),
        ("KA_LinkKC",      "CẦU NỐI KHU NỘI TRÚ",       "KHỐI ĐIỀU TRỊ K-C →",               VN_BLUE),
        ("KA_BSNoi2F",     "PHÒNG BÁC SĨ ĐIỀU TRỊ",     "KHOA NỘI TỔNG HỢP · HỘI CHẨN",      VN_BLUE),
        ("KA_GiaoBan3F",   "HỘI TRƯỜNG GIAO BAN KHOA",  "HỘI CHẨN CHUYÊN MÔN · TẦNG 3",      VN_BLUE),
        ("KA_TruongKhoa3F","PHÒNG TRƯỞNG KHOA NỘI",     "ĐIỀU DƯỠNG TRƯỠNG · TẦNG 3",        VN_BLUE),
        ("KA_NghiTruc3F",  "PHÒNG NGHỈ TRỰC ĐÊM",       "BÁC SĨ & ĐIỀU DƯỠNG CA TRỰC",       VN_BLUE),
        ("KA_KhoTB3F",     "KHO THIẾT BỊ Y TẾ",         "VẬT TƯ DỰ PHÒNG · TẦNG 3",          VN_BLUE),
        ("KA_WC_1F2F",     "KHU VỆ SINH BỆNH NHÂN",     "NAM · NỮ · GIỮ VỆ SINH CHUNG",      VN_BLUE),
        ("KA_TiemBang",    "PHÒNG TIÊM – THAY BĂNG",    "THỦ THUẬT VÔ KHUẨN · P.103",        VN_BLUE),
        ("KA_TramDD2F",    "TRẠM ĐIỀU DƯỠNG · TẦNG 2",  "KHOA NỘI TỔNG HỢP · KHU B",         VN_BLUE),
        ("KA_ThuThuat2F",  "PHÒNG THỦ THUẬT · TIÊM 2F", "VÔ KHUẨN · KHÔNG PHẬN SỰ MIỄN VÀO", VN_BLUE),
        ("KA_MainDept2F",  "KHOA NỘI TỔNG HỢP · TẦNG 2","BUỒNG BỆNH 201 – 207 · GIỮ TRẬT TỰ", VN_BLUE),
    ]
    for num in range(201, 208):
        ka_blue_plaques.append((f"KA_P{num}", f"BUỒNG BỆNH {num}", "KHOA NỘI TỔNG HỢP · 04 GIƯỜNG", VN_BLUE))
    for k, t, s, bg in ka_blue_plaques:
        make_vn_banner(f"Sign_AnSinh_{k}", t, s, bg=bg, fg=VN_WHITE, border=VN_WHITE, accent=VN_BLUE_LT, size=(768, 240), red_cross=False, seed=9200 + abs(hash(k)) % 900)

    # Calibrate Layer-B (2005 operational) exterior limewash toward authentic Vietnamese ochre-yellow (K-A 1987)
    # & warm cream-ochre (K-B/K-C/K-E 1998-2004), preserving 100% existing trowel grain, normal & AO masks!
    # Idempotent: computes exact luminance structure from the base image and re-tints cleanly.
    def recalibrate_facade_b(tex_name: str, target_rgb: tuple[float, float, float]):
        p = TEX_DIR / f"{tex_name}_Color.png"
        if not p.exists():
            return
        arr = np.asarray(Image.open(p).convert("RGB"), dtype=np.float32) / 255.0
        luma = arr[..., 0] * 0.299 + arr[..., 1] * 0.587 + arr[..., 2] * 0.114
        med = float(np.median(luma))
        rel = np.clip(luma / max(med, 0.05), 0.55, 1.30)
        # Preserve subtle natural saturation variance while shifting median hue cleanly to Vietnamese ochre limewash
        out = np.stack([
            rel * target_rgb[0],
            rel * target_rgb[1],
            rel * target_rgb[2],
        ], axis=-1)
        out = np.clip(out, 0.0, 0.94)
        Image.fromarray((out * 255.0 + 0.5).astype(np.uint8), "RGB").save(p, optimize=True)
        print(f"  [FACADE-B] Recalibrated {tex_name}_Color.png -> VN 2005 limewash {target_rgb}")

    # K-A 1987 Main Block (B 2005): iconic Vietnamese warm ochre-yellow limewash (vôi ve vàng nghệ nhạt)
    recalibrate_facade_b("ExteriorFacadeB", (0.82, 0.72, 0.46))
    # K-B/K-C/K-D/K-E 1998-2004 Wings (B 2005): warm Vietnamese institutional cream-yellow (vàng kem công sở)
    recalibrate_facade_b("CampusStuccoB", (0.83, 0.79, 0.62))
    print("[VN2005 SIGNS & FACADES] Upgraded 36 hospital plaques + 2 Layer-B Vietnamese limewash facades.")


def main():
    print("=== Baking Vietnamese 2005 Hospital Prints, Slogans & Graphics (DEC-WORLD-13) ===")
    make_red_slogan("vn2005_slogan_luong_y.png", "LƯƠNG Y NHƯ TỪ MẪU", "BỆNH VIỆN ĐA KHOA AN SINH · THÀNH LẬP 1987", seed=101)
    make_red_slogan("vn2005_slogan_suc_khoe.png", "TẤT CẢ VÌ SỨC KHỎE NGƯỜI BỆNH", "NHIỆT TÌNH ĐÓN TIẾP · TẬN TÌNH CHĂM SÓC · CHU ĐÁO ĐIỀU TRỊ", seed=102)
    make_twelve_medical_ethics()
    make_hospital_fee_table_2005()
    make_poster_dengue()
    make_poster_vaccine()
    make_red_bloc_calendar_2005()
    make_parking_fees_2005()
    make_visiting_nosmoke_board()
    make_vn2005_atlas()
    upgrade_vn2005_campus_signs_and_facades()
    print("[VN2005 PRINTS COMPLETE] Generated 9 standalone boards + 2048^2 4x4 atlas + 36 enamel signs.")


if __name__ == "__main__":
    main()
