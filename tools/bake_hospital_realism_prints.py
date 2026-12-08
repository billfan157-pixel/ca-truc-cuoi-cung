"""Generate crisp, 100% original Vietnamese 1987-2005 hospital print graphics
for An Sinh Hospital (AR03 fictional) used by Cycles PBR baking in Blender 4.5.

Outputs -> ArtSource/CampusV2/prints/*.png
"""
from __future__ import annotations

import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FONTS_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
OUT_DIR = ROOT / "ArtSource" / "CampusV2" / "prints"
OUT_DIR.mkdir(parents=True, exist_ok=True)


def font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont:
    name = "BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf"
    p = FONTS_DIR / name
    if p.exists():
        return ImageFont.truetype(str(p), size)
    return ImageFont.load_default()


def add_subtle_paper_grain(img: Image.Image, strength: int = 7, seed: int = 101) -> Image.Image:
    import numpy as np
    arr = np.asarray(img, dtype=np.int16)
    rng = np.random.default_rng(seed)
    noise = rng.integers(-strength, strength + 1, size=(arr.shape[0], arr.shape[1], 1))
    arr = np.clip(arr + noise, 0, 255).astype(np.uint8)
    return Image.fromarray(arr, mode=img.mode)


def draw_medical_cross(d: ImageDraw.ImageDraw, cx: int, cy: int, r: int, color=(188, 34, 30)):
    w = max(4, r // 3)
    d.rectangle((cx - w, cy - r, cx + w, cy + r), fill=color)
    d.rectangle((cx - r, cy - w, cx + r, cy + w), fill=color)


def draw_radiation_trefoil(d: ImageDraw.ImageDraw, cx: int, cy: int, r: int, fg=(22, 22, 20), bg=(236, 186, 28)):
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=bg, outline=fg, width=5)
    for start in (30, 150, 270):
        d.pieslice((cx - int(r * 0.82), cy - int(r * 0.82), cx + int(r * 0.82), cy + int(r * 0.82)),
                   start=start, end=start + 60, fill=fg)
    d.ellipse((cx - int(r * 0.28), cy - int(r * 0.28), cx + int(r * 0.28), cy + int(r * 0.28)), fill=bg)
    d.ellipse((cx - int(r * 0.16), cy - int(r * 0.16), cx + int(r * 0.16), cy + int(r * 0.16)), fill=fg)


def draw_biohazard_symbol(d: ImageDraw.ImageDraw, cx: int, cy: int, r: int, fg=(22, 22, 20), bg=(232, 184, 34)):
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=bg, outline=fg, width=4)
    cr = int(r * 0.44)
    for deg in (90, 210, 330):
        rad = math.radians(deg)
        ox = cx + int(math.cos(rad) * r * 0.34)
        oy = cy - int(math.sin(rad) * r * 0.34)
        d.ellipse((ox - cr, oy - cr, ox + cr, oy + cr), outline=fg, width=max(5, r // 7))
    d.ellipse((cx - int(r * 0.16), cy - int(r * 0.16), cx + int(r * 0.16), cy + int(r * 0.16)), fill=bg, outline=fg, width=3)


def make_poster_handwash():
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (236, 234, 222))
    d = ImageDraw.Draw(img)
    d.rectangle((18, 18, W - 18, H - 18), outline=(28, 78, 66), width=8)
    d.rectangle((26, 26, W - 26, 172), fill=(26, 86, 72))
    draw_medical_cross(d, 88, 99, 36, (238, 240, 232))
    d.text((150, 52), "BỘ Y TẾ · BỆNH VIỆN ĐA KHOA AN SINH", font=font(24, True), fill=(214, 234, 224))
    d.text((150, 92), "QUY TRÌNH RỬA TAY THƯỜNG QUY", font=font(32, True), fill=(248, 248, 240))
    d.text((150, 134), "6 BƯỚC SÁT KHUẨN BÀN TAY · TỐI THIỂU 30 GIÂY", font=font(20), fill=(198, 224, 210))

    steps = [
        ("BƯỚC 1", "Làm ướt tay, lấy xà phòng\nvà chà hai lòng bàn tay"),
        ("BƯỚC 2", "Chà lòng bàn tay này lên\nmu và kẽ ngoài ngón tay kia"),
        ("BƯỚC 3", "Chà hai lòng bàn tay vào\nnhau, miết mạnh các kẽ ngón"),
        ("BƯỚC 4", "Chà mặt ngoài các ngón tay\nvào lòng bàn tay kia"),
        ("BƯỚC 5", "Dùng bàn tay này xoay ngón\ncái của bàn tay kia và ngược lại"),
        ("BƯỚC 6", "Xoay các đầu ngón tay vào\nlòng bàn tay kia rồi rửa sạch"),
    ]
    for idx, (title, desc) in enumerate(steps):
        col = idx % 2
        row = idx // 2
        x0 = 46 + col * 348
        y0 = 204 + row * 246
        x1 = x0 + 328
        y1 = y0 + 224
        d.rounded_rectangle((x0, y0, x1, y1), radius=14, fill=(246, 245, 238), outline=(48, 102, 88), width=3)
        d.rounded_rectangle((x0 + 12, y0 + 12, x0 + 114, y0 + 48), radius=8, fill=(32, 96, 80))
        d.text((x0 + 63, y0 + 30), title, font=font(20, True), fill=(246, 246, 238), anchor="mm")
        # Stylized hand diagram silhouette inside circular clinical badge
        cx, cy = x0 + 214, y0 + 82
        d.ellipse((cx - 56, cy - 52, cx + 56, cy + 52), fill=(214, 232, 224), outline=(44, 104, 88), width=2)
        for f in range(-2, 3):
            fx = cx + f * 12 + (idx % 2) * 3
            d.rounded_rectangle((fx - 5, cy - 34, fx + 5, cy + 4), radius=4, fill=(194, 152, 126), outline=(92, 68, 56), width=2)
        d.rounded_rectangle((cx - 28, cy - 8, cx + 28, cy + 32), radius=10, fill=(202, 160, 134), outline=(92, 68, 56), width=2)
        # Soap foam bubbles
        for bx, by, br in ((cx - 34, cy - 18, 7), (cx + 32, cy - 22, 6), (cx + 26, cy + 16, 8)):
            d.ellipse((bx - br, by - br, bx + br, by + br), fill=(250, 252, 250), outline=(88, 152, 144), width=2)
        d.multiline_text((x0 + 16, y0 + 148), desc, font=font(18), fill=(32, 46, 42), spacing=5)

    d.rectangle((46, 948, W - 46, 988), fill=(218, 226, 214))
    d.text((W // 2, 968), "THỰC HIỆN NGHIÊM TRƯỚC VÀ SAU KHI KHÁM, CHĂM SÓC BỆNH NHÂN",
           font=font(17, True), fill=(30, 68, 58), anchor="mm")
    add_subtle_paper_grain(img, 5, 11).save(OUT_DIR / "poster_handwash_6step.png", optimize=True)


def make_poster_snellen():
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (242, 240, 228))
    d = ImageDraw.Draw(img)
    d.rectangle((22, 22, W - 22, H - 22), outline=(36, 44, 42), width=6)
    d.text((W // 2, 62), "BẢNG ĐO THỊ LỰC · KHOẢNG CÁCH 5 MÉT", font=font(26, True), fill=(28, 34, 32), anchor="mm")
    d.text((W // 2, 94), "BỆNH VIỆN ĐA KHOA AN SINH · PHÒNG KHÁM NGOẠI TRÚ", font=font(18), fill=(68, 76, 72), anchor="mm")
    d.line((54, 118, W - 54, 118), fill=(48, 56, 52), width=3)

    rows = [
        (134, "E   Ш", 110, "1/10"),
        (274, "C  E  M  Ш", 74, "2/10"),
        (382, "H  K  O  E  C", 58, "3/10"),
        (472, "E  Ш  C  N  H  T", 46, "4/10"),
        (548, "M  C  E  O  H  K  Ш", 38, "5/10"),
        (612, "T  E  H  C  O  M  E  N", 32, "6/10"),
        (670, "C  O  E  T  K  H  M  E  C", 27, "7/10"),
        (722, "H  E  M  C  O  K  T  E  N  H", 23, "8/10"),
        (770, "E  C  T  H  M  O  E  K  C  N  T", 20, "9/10"),
        (812, "O  K  E  H  C  M  T  E  N  H  C  O", 17, "10/10"),
    ]
    for y, text, sz, score in rows:
        d.text((W // 2 - 22, y + sz // 2), text, font=font(sz, True), fill=(18, 20, 20), anchor="mm")
        d.text((W - 64, y + sz // 2), score, font=font(18, True), fill=(72, 76, 70), anchor="rm")
    d.line((58, 654, W - 58, 654), fill=(36, 126, 62), width=5)
    d.line((58, 756, W - 58, 756), fill=(182, 38, 34), width=5)
    d.text((W // 2, 926), "KHÁM TỪNG MẮT · KHÔNG ĐÈ ÉP LÊN NHÃN CẦU", font=font(18, True), fill=(52, 58, 56), anchor="mm")
    d.text((W // 2, 960), "MẪU CHUẨN BỘ Y TẾ · NĂM 1996", font=font(16), fill=(96, 98, 90), anchor="mm")
    add_subtle_paper_grain(img, 6, 12).save(OUT_DIR / "poster_snellen_chart.png", optimize=True)


def make_poster_er_protocol():
    W, H = 1024, 768
    img = Image.new("RGB", (W, H), (238, 235, 222))
    d = ImageDraw.Draw(img)
    d.rectangle((16, 16, W - 16, H - 16), outline=(146, 30, 26), width=8)
    d.rectangle((24, 24, W - 24, 134), fill=(154, 28, 26))
    draw_medical_cross(d, 86, 79, 34, (246, 244, 236))
    d.text((146, 46), "PHÁC ĐỒ CẤP CỨU CHỐNG SỐC PHẢN VỆ", font=font(34, True), fill=(250, 248, 240))
    d.text((146, 92), "KHOA CẤP CỨU · HỒI SỨC TÍCH CỰC · BỆNH VIỆN ĐA KHOA AN SINH", font=font(20), fill=(242, 208, 196))

    boxes = [
        (44, 162, 496, 428, (248, 238, 234), (154, 38, 32), "1. XỬ TRÍ KHẨN CẤP TẠI CHỖ",
         "• Ngừng ngay đường tiếp xúc dị nguyên\n• Cho bệnh nhân nằm đầu thấp, nghiêng an toàn\n• Tiêm bắp Adrenalin 1mg/1ml ngay lập tức:\n   - Người lớn: 1/2 - 1 ống\n   - Trẻ em: 1/3 ống (0,01 ml/kg)\n• Gọi bác sĩ trực & xe cấp cứu ngừng tuần hoàn"),
        (528, 162, 980, 428, (236, 244, 240), (30, 92, 76), "2. HỖ TRỢ HÔ HẤP & TUẦN HOÀN",
         "• Thở Oxy qua mặt nạ 6 - 10 lít/phút\n• Thiết lập đường truyền tĩnh mạch lớn\n• Truyền nhanh Natri Clorid 0,9% 500ml\n• Theo dõi Mạch, Huyết áp, SpO2 mỗi 5 phút\n• Sẵn sàng đặt nội khí quản nếu phù thanh quản"),
        (44, 452, 980, 718, (244, 242, 232), (48, 70, 94), "3. THEO DÕI SAU CẤP CỨU & TRỰC ĐÊM",
         "• Tiếp tục theo dõi sát tối thiểu 24 giờ sau khi huyết áp ổn định để đề phòng sốc pha 2.\n"
         "• Ghi đầy đủ giờ xử trí, liều thuốc, diễn biến mạch/huyết áp vào Phiếu Theo Dõi & Sổ Trực.\n"
         "• Mọi trường hợp chuyển buồng lưu / chuyển tuyến phải có chữ ký xác nhận của Bác sĩ trực đêm."),
    ]
    for x0, y0, x1, y1, bg, border, heading, body in boxes:
        d.rounded_rectangle((x0, y0, x1, y1), radius=12, fill=bg, outline=border, width=4)
        d.rectangle((x0, y0, x1, y0 + 48), fill=border)
        d.text((x0 + 18, y0 + 24), heading, font=font(21, True), fill=(248, 248, 240), anchor="lm")
        d.multiline_text((x0 + 18, y0 + 62), body, font=font(18), fill=(28, 34, 32), spacing=8)
    add_subtle_paper_grain(img, 6, 13).save(OUT_DIR / "poster_er_protocol.png", optimize=True)


def make_poster_ward_rules():
    W, H = 768, 1024
    img = Image.new("RGB", (W, H), (236, 233, 218))
    d = ImageDraw.Draw(img)
    d.rectangle((20, 20, W - 20, H - 20), outline=(28, 76, 62), width=7)
    d.rectangle((32, 32, W - 32, 160), fill=(30, 82, 68))
    d.text((W // 2, 74), "NỘI QUY BUỒNG BỆNH", font=font(38, True), fill=(246, 244, 232), anchor="mm")
    d.text((W // 2, 126), "BỆNH VIỆN ĐA KHOA AN SINH · KHOA NỘI TRÚ", font=font(21), fill=(202, 224, 212), anchor="mm")

    rules = [
        "1. Bệnh nhân mặc trang phục bệnh viện, giữ vệ sinh giường\n    chiếu, không tự ý đổi giường khi chưa có y lệnh.",
        "2. Giờ thăm bệnh hằng ngày:\n    • Buổi trưa: 11g30 – 13g30   • Buổi chiều: 16g30 – 20g00",
        "3. Mỗi bệnh nhân chỉ tối đa 01 người nhà chăm sóc ban đêm.\n    Sau 21g30 giữ im lặng tuyệt đối trong hành lang & buồng.",
        "4. Tuyệt đối KHÔNG hút thuốc, không đun nấu bằng bếp dầu,\n    bếp điện trong buồng bệnh và ban công.",
        "5. Thực hiện đúng hướng dẫn phân loại rác thải y tế và rác\n    sinh hoạt; rửa tay sạch trước và sau khi chăm sóc.",
        "6. Khi có diễn biến bất thường, bấm chuông đầu giường hoặc\n    báo ngay Điều dưỡng tại bàn trực.",
    ]
    y = 204
    for r in rules:
        d.multiline_text((56, y), r, font=font(22), fill=(30, 42, 38), spacing=8)
        y += 116
    d.line((60, 916, W - 60, 916), fill=(34, 82, 68), width=3)
    d.text((W - 80, 956), "BAN GIÁM ĐỐC BỆNH VIỆN", font=font(22, True), fill=(30, 76, 62), anchor="rm")
    add_subtle_paper_grain(img, 6, 14).save(OUT_DIR / "poster_ward_rules.png", optimize=True)


def make_poster_xray_safety():
    W, H = 768, 768
    img = Image.new("RGB", (W, H), (236, 192, 34))
    d = ImageDraw.Draw(img)
    d.rectangle((20, 20, W - 20, H - 20), outline=(22, 22, 20), width=14)
    d.rectangle((38, 38, W - 38, 148), fill=(22, 22, 20))
    d.text((W // 2, 93), "CẢNH BÁO BỨC XẠ TIA X", font=font(42, True), fill=(242, 202, 42), anchor="mm")
    draw_radiation_trefoil(d, W // 2, 344, 152)
    d.text((W // 2, 548), "KHU VỰC KIỂM SOÁT · PHÒNG CHỤP X-QUANG", font=font(26, True), fill=(22, 22, 20), anchor="mm")
    d.multiline_text((W // 2, 636),
                     "• ĐÈN ĐỎ SÁNG: ĐANG PHÁT TIA — CẤM VÀO\n• PHỤ NỮ CÓ THAI BÁO NGAY KỸ THUẬT VIÊN\n• MẶC ÁO CHÌ BẢO HỘ KHI HỖ TRỢ BỆNH NHÂN",
                     font=font(21, True), fill=(24, 24, 20), anchor="mm", align="center", spacing=10)
    add_subtle_paper_grain(img, 6, 15).save(OUT_DIR / "poster_xray_safety.png", optimize=True)


def make_poster_director_cert():
    W, H = 1024, 768
    img = Image.new("RGB", (W, H), (242, 232, 204))
    d = ImageDraw.Draw(img)
    d.rectangle((24, 24, W - 24, H - 24), outline=(156, 114, 42), width=12)
    d.rectangle((44, 44, W - 44, H - 44), outline=(168, 42, 34), width=4)
    # Corner rosettes
    for cx in (66, W - 66):
        for cy in (66, H - 66):
            d.ellipse((cx - 16, cy - 16, cx + 16, cy + 16), fill=(176, 128, 44), outline=(120, 82, 24), width=3)
    d.text((W // 2, 108), "SỞ Y TẾ · BỆNH VIỆN ĐA KHOA AN SINH", font=font(26, True), fill=(68, 48, 28), anchor="mm")
    d.line((320, 134, W - 320, 134), fill=(156, 114, 42), width=3)
    d.text((W // 2, 214), "GIẤY KHEN", font=font(74, True), fill=(176, 32, 28), anchor="mm")
    d.text((W // 2, 294), "TẬP THỂ Y BÁC SĨ & ĐIỀU DƯỠNG BỆNH VIỆN ĐA KHOA AN SINH", font=font(26, True), fill=(42, 34, 24), anchor="mm")
    d.multiline_text((W // 2, 404),
                     "Đã có thành tích xuất sắc trong công tác khám chữa bệnh,\n"
                     "trực cấp cứu đêm và chăm sóc sức khỏe nhân dân giai đoạn 1987 – 2004.\n"
                     "Ghi nhận tinh thần tận tụy vì người bệnh.",
                     font=font(24), fill=(52, 44, 34), anchor="mm", align="center", spacing=12)
    # Red official circular stamp on bottom right
    sx, sy = 760, 594
    d.ellipse((sx - 68, sy - 68, sx + 68, sy + 68), outline=(182, 36, 34), width=5)
    d.ellipse((sx - 56, sy - 56, sx + 56, sy + 56), outline=(182, 36, 34), width=2)
    draw_medical_cross(d, sx, sy, 22, (182, 36, 34))
    d.text((sx, sy + 88), "Ký duyệt · Năm 2004", font=font(20), fill=(76, 56, 38), anchor="mm")
    d.text((220, 594), "THÀNH LẬP 1987\nQUY MÔ 88 GIƯỜNG", font=font(22, True), fill=(116, 86, 40), anchor="mm", align="center")
    add_subtle_paper_grain(img, 7, 16).save(OUT_DIR / "poster_director_cert.png", optimize=True)


def make_poster_noticeboard():
    W, H = 1024, 768
    img = Image.new("RGB", (W, H), (146, 110, 74))  # Cork texture base
    d = ImageDraw.Draw(img)
    # Pinned institutional notices (overlapping paper sheets)
    sheets = [
        (42, 44, 336, 434, (242, 238, 222), (32, 86, 72), "LỊCH TRỰC ĐÊM THÁNG 11",
         "Thứ 2: BS Hùng · ĐD Lan\nThứ 3: BS Minh · ĐD Thảo\nThứ 4: BS Đức · ĐD Lan\nThứ 5: BS Hùng · ĐD Hoa\nThứ 6: BS Minh · ĐD Lan\nThứ 7: BS Đức · ĐD Thảo\nCN: BS Hùng · ĐD Hoa\n\nLưu ý: Bàn giao sổ 06g30"),
        (366, 36, 688, 378, (246, 242, 226), (156, 34, 30), "THÔNG BÁO BẢO TRÌ",
         "Tổ kỹ thuật kiểm tra hệ\nthống máy phát dự phòng\nvà đường ống nước nóng\nvào sáng Thứ Bảy.\n\nCác khoa phòng lưu ý tắt\nđèn, khóa vòi nước và\nđóng cửa sổ trước khi\nbàn giao ca trực."),
        (716, 52, 982, 424, (238, 242, 230), (38, 72, 108), "LỊCH KHÁM BHYT",
         "Sáng: 07g00 – 11g30\nChiều: 13g30 – 17g00\n\nPhòng 1: Nội tổng quát\nPhòng 2: Ngoại - Tiểu phẫu\nPhòng 3: Nhi - Tai Mũi Họng\nPhòng 4: Xét nghiệm máu\n\nPhát thuốc tại Quầy số 1"),
        (68, 464, 412, 722, (248, 240, 206), (124, 78, 28), "NHẮC NHỞ KHO VẬT TƯ",
         "• Kiểm kê bình oxy lúc 19g00\n• Cấp phát bông băng sạch K-C\n• Sửa van đường ống B1 hành lang\n• Báo ông Bảy kiểm tra máy phát"),
        (448, 418, 760, 726, (242, 240, 232), (36, 90, 74), "SỐ ĐIỆN THOẠI NỘI BỘ",
         "Quầy trực đêm:  101\nCấp cứu K-D:    115\nPhòng Giám đốc: 301\nKho hồ sơ 3F:   302\nNhà thuốc K-B:  104\nKỹ thuật B1:    009\nBảo vệ cổng:    100"),
        (788, 460, 976, 696, (250, 242, 186), (112, 48, 32), "GHI CHÚ",
         "Phích nước sôi\nđặt ở sảnh chờ.\n\nKhóa cổng phụ\nsau 22g00.\n\n— Tổ Hành chính"),
    ]
    pin_colors = ((188, 38, 34), (34, 96, 168), (224, 174, 34), (36, 134, 68))
    for i, (x0, y0, x1, y1, bg, hdr, title, body) in enumerate(sheets):
        d.rectangle((x0 + 6, y0 + 6, x1 + 6, y1 + 6), fill=(86, 62, 40))  # drop shadow
        d.rectangle((x0, y0, x1, y1), fill=bg, outline=(182, 174, 152), width=2)
        d.rectangle((x0, y0, x1, y0 + 42), fill=hdr)
        d.text(((x0 + x1) // 2, y0 + 21), title, font=font(18, True), fill=(248, 248, 240), anchor="mm")
        d.multiline_text((x0 + 14, y0 + 54), body, font=font(17), fill=(30, 34, 32), spacing=6)
        # Pushpins at top corners (clear of title text)
        pc = pin_colors[i % len(pin_colors)]
        for px in (x0 + 18, x1 - 18):
            py = y0 + 10
            d.ellipse((px - 7, py - 7, px + 7, py + 7), fill=pc, outline=(30, 24, 22), width=2)
    add_subtle_paper_grain(img, 9, 17).save(OUT_DIR / "poster_noticeboard_sheet.png", optimize=True)


def make_labels_medical_atlas():
    """4x4 grid (2048x2048, each cell 512x512) of crisp Vietnamese hospital equipment & supply labels.
    Sub-rect helper: cell (col, row) with row=0 top, row=3 bottom -> uv_rect in Blender V-up coords:
      u0 = col/4, v0 = (3-row)/4, u1 = (col+1)/4, v1 = (4-row)/4
    """
    S = 512
    img = Image.new("RGB", (S * 4, S * 4), (232, 228, 214))

    def paste_cell(col: int, row: int, cell: Image.Image):
        img.paste(cell, (col * S, row * S))

    # (0,0) NaCl 0.9% Saline IV Bottle Label
    c = Image.new("RGB", (S, S), (242, 244, 240))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(28, 92, 156), width=8)
    d.rectangle((24, 24, S - 24, 134), fill=(26, 96, 162))
    d.text((S // 2, 62), "NATRI CLORID 0,9%", font=font(38, True), fill=(248, 250, 252), anchor="mm")
    d.text((S // 2, 108), "DUNG DỊCH TIÊM TRUYỀN TĨNH MẠCH", font=font(20), fill=(208, 232, 248), anchor="mm")
    d.text((S // 2, 216), "500 ml", font=font(76, True), fill=(24, 72, 128), anchor="mm")
    d.multiline_text((42, 290), "Thành phần: NaCl 4,5g · Nước cất vđ 500ml\nVô khuẩn · Không gây sốt · Chỉ dùng 1 lần\nLô SX: AS-0511 · HSD: 11/2007", font=font(20), fill=(36, 44, 52), spacing=10)
    # Volume graduation ticks on right
    for k in range(5):
        ty = 160 + k * 60
        d.line((S - 72, ty, S - 32, ty), fill=(28, 92, 156), width=3)
    paste_cell(0, 0, c)

    # (1,0) Antiseptic Alcohol 70 / Povidone Label
    c = Image.new("RGB", (S, S), (244, 236, 212))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(156, 36, 30), width=8)
    d.rectangle((24, 24, S - 24, 140), fill=(166, 34, 28))
    d.text((S // 2, 68), "CỒN Y TẾ 70°", font=font(46, True), fill=(250, 248, 240), anchor="mm")
    d.text((S // 2, 114), "SÁT KHUẨN NGOÀI DA · KHÔNG ĐƯỢC UỐNG", font=font(18, True), fill=(248, 214, 198), anchor="mm")
    d.text((S // 2, 248), "POVIDONE · ETHANOL", font=font(32, True), fill=(138, 34, 26), anchor="mm")
    d.text((S // 2, 322), "KHOA DƯỢC · BV AN SINH", font=font(26, True), fill=(42, 40, 36), anchor="mm")
    d.text((S // 2, 412), "ĐỂ XA NGUỒN LỬA · ĐẬY KÍN NẮP", font=font(22, True), fill=(164, 34, 28), anchor="mm")
    paste_cell(1, 0, c)

    # (2,0) Formalin 10% Morgue Jerrycan Label
    c = Image.new("RGB", (S, S), (236, 232, 218))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(26, 26, 24), width=10)
    d.rectangle((26, 26, S - 26, 146), fill=(224, 174, 28))
    d.text((S // 2, 86), "FORMALIN 10%", font=font(50, True), fill=(20, 20, 18), anchor="mm")
    d.text((S // 2, 218), "HÓA CHẤT BẢO QUẢN · ĐỘC HẠI", font=font(26, True), fill=(168, 28, 26), anchor="mm")
    d.multiline_text((44, 274), "NHÀ ĐẠI THỂ (LOC10) · TẦNG HẦM B1\nTránh tiếp xúc da & hít trực tiếp.\nBảo quản nơi thoáng mát, khóa kín.\nThể tích: 5 LÍT", font=font(21), fill=(30, 32, 30), spacing=10)
    paste_cell(2, 0, c)

    # (3,0) Yellow Medical Waste Biohazard Stencil
    c = Image.new("RGB", (S, S), (232, 184, 34))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(22, 22, 20), width=10)
    draw_biohazard_symbol(d, S // 2, 214, 132)
    d.text((S // 2, 396), "RÁC THẢI Y TẾ LÂY NHIỄM", font=font(32, True), fill=(20, 20, 18), anchor="mm")
    d.text((S // 2, 448), "KHÔNG ĐỰNG QUÁ VẠCH 3/4", font=font(24, True), fill=(20, 20, 18), anchor="mm")
    paste_cell(3, 0, c)

    # (0,1) Archive Banker Box Stencil
    c = Image.new("RGB", (S, S), (186, 154, 108))
    d = ImageDraw.Draw(c)
    d.rectangle((26, 46, S - 26, S - 46), outline=(44, 38, 32), width=6)
    d.rectangle((40, 66, S - 40, 152), fill=(238, 232, 214), outline=(52, 46, 38), width=3)
    d.text((S // 2, 109), "HỒ SƠ BỆNH ÁN LƯU TRỮ", font=font(30, True), fill=(34, 30, 26), anchor="mm")
    d.text((S // 2, 236), "1998 – 2005", font=font(64, True), fill=(38, 34, 28), anchor="mm")
    d.text((S // 2, 324), "KHOA NỘI TRÚ · KHO TẦNG 3", font=font(26, True), fill=(44, 38, 32), anchor="mm")
    d.text((S // 2, 398), "BỆNH VIỆN ĐA KHOA AN SINH · KỆ B", font=font(22), fill=(52, 44, 36), anchor="mm")
    paste_cell(0, 1, c)

    # (1,1) Liquid Hand Soap Pump Label
    c = Image.new("RGB", (S, S), (242, 240, 228))
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((20, 20, S - 20, S - 20), radius=24, outline=(28, 96, 82), width=8)
    d.rectangle((28, 28, S - 28, 162), fill=(30, 102, 86))
    d.text((S // 2, 80), "XÀ PHÒNG SÁT KHUẨN", font=font(36, True), fill=(248, 248, 240), anchor="mm")
    d.text((S // 2, 130), "DUNG DỊCH RỬA TAY Y TẾ", font=font(22), fill=(204, 234, 222), anchor="mm")
    draw_medical_cross(d, S // 2, 276, 54, (32, 112, 92))
    d.text((S // 2, 392), "DIỆT KHUẨN NHANH · DỊU DA TAY", font=font(24, True), fill=(36, 58, 52), anchor="mm")
    d.text((S // 2, 444), "CHAI 500ML · DÙNG TẠI BỒN RỬA", font=font(20), fill=(72, 84, 78), anchor="mm")
    paste_cell(1, 1, c)

    # (2,1) Supply Carton Shipping Label
    c = Image.new("RGB", (S, S), (236, 228, 204))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(36, 46, 42), width=7)
    d.rectangle((26, 26, S - 26, 120), fill=(32, 74, 64))
    d.text((S // 2, 73), "VẬT TƯ Y TẾ · BV AN SINH", font=font(25, True), fill=(246, 244, 232), anchor="mm")
    d.text((38, 148), "MẶT HÀNG: BÔNG BĂNG · GẠC", font=font(21, True), fill=(28, 34, 32))
    d.text((38, 192), "QUY CÁCH: 24 HỘP / THÙNG", font=font(20), fill=(46, 52, 48))
    d.line((36, 240, S - 36, 240), fill=(48, 56, 52), width=3)
    # Barcode visual
    for k in range(34):
        bx = 44 + k * 12
        bw = 4 if (k * 7) % 3 == 0 else 7
        d.rectangle((bx, 266, bx + bw, 386), fill=(22, 24, 24))
    d.text((S // 2, 434), "GIỮ KHÔ RÁO · TRÁNH ẨM · 2005", font=font(20, True), fill=(154, 36, 30), anchor="mm")
    paste_cell(2, 1, c)

    # (3,1) Yellow Wet Floor A-Frame Warning
    c = Image.new("RGB", (S, S), (238, 190, 26))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(22, 22, 20), width=10)
    # Warning triangle
    d.polygon([(S // 2, 66), (S - 110, 276), (110, 276)], fill=(238, 190, 26), outline=(182, 30, 26), width=14)
    d.text((S // 2, 206), "!", font=font(112, True), fill=(22, 22, 20), anchor="mm")
    d.text((S // 2, 346), "CẨN THẬN SÀN ƯỚT", font=font(40, True), fill=(22, 22, 20), anchor="mm")
    d.text((S // 2, 408), "TRƠN TRƯỢT · ĐANG LAU SÀN", font=font(26, True), fill=(166, 28, 24), anchor="mm")
    d.text((S // 2, 456), "CAUTION · WET FLOOR", font=font(22, True), fill=(28, 28, 24), anchor="mm")
    paste_cell(3, 1, c)

    # (0,2) Fire Hose Cabinet Red/White Glass Lettering
    c = Image.new("RGB", (S, S), (168, 26, 24))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(244, 240, 228), width=8)
    d.text((S // 2, 114), "CHỮA CHÁY", font=font(68, True), fill=(248, 246, 238), anchor="mm")
    d.text((S // 2, 210), "PCCC · HỘP VÒI VÁCH TƯỜNG", font=font(30, True), fill=(244, 220, 192), anchor="mm")
    d.line((56, 264, S - 56, 264), fill=(248, 244, 232), width=4)
    d.text((S // 2, 338), "ĐẬP VỠ KÍNH KHI KHẨN CẤP", font=font(28, True), fill=(248, 246, 238), anchor="mm")
    d.text((S // 2, 412), "BỆNH VIỆN ĐA KHOA AN SINH · 114", font=font(24, True), fill=(252, 228, 122), anchor="mm")
    paste_cell(0, 2, c)

    # (1,2) High Voltage Switchgear Danger Sign
    c = Image.new("RGB", (S, S), (236, 192, 30))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(20, 20, 18), width=10)
    d.polygon([(276, 56), (176, 230), (252, 230), (218, 344), (344, 176), (264, 176)], fill=(182, 28, 24), outline=(20, 20, 18), width=4)
    d.text((S // 2, 396), "NGUY HIỂM ĐIỆN 380V", font=font(38, True), fill=(20, 20, 18), anchor="mm")
    d.text((S // 2, 448), "CẤM LẠI GẦN · CHẾT NGƯỜI", font=font(28, True), fill=(172, 26, 24), anchor="mm")
    paste_cell(1, 2, c)

    # (2,2) Director Desk Brass-on-Ironwood Nameplate
    c = Image.new("RGB", (S, S), (58, 30, 18))
    d = ImageDraw.Draw(c)
    d.rectangle((22, 76, S - 22, S - 76), fill=(182, 146, 68), outline=(232, 204, 124), width=6)
    d.rectangle((38, 92, S - 38, S - 92), outline=(72, 46, 18), width=4)
    d.text((S // 2, 210), "GIÁM ĐỐC BỆNH VIỆN", font=font(33, True), fill=(42, 26, 12), anchor="mm")
    d.line((96, 256, S - 96, 256), fill=(72, 46, 18), width=3)
    d.text((S // 2, 314), "BỆNH VIỆN ĐA KHOA AN SINH", font=font(23, True), fill=(56, 36, 16), anchor="mm")
    paste_cell(2, 2, c)

    # (3,2) Retro Vietnamese Rạng Đông Thermos Floral Band
    c = Image.new("RGB", (S, S), (186, 54, 42))
    d = ImageDraw.Draw(c)
    for y in (28, 52, S - 52, S - 28):
        d.line((0, y, S, y), fill=(236, 206, 118), width=6)
    # Stylized lotus/peony vintage enamel pattern
    for cx in (128, 384):
        for a in range(0, 360, 45):
            rad = math.radians(a)
            px = cx + int(math.cos(rad) * 56)
            py = S // 2 + int(math.sin(rad) * 56)
            d.ellipse((px - 28, py - 28, px + 28, py + 28), fill=(242, 208, 178), outline=(146, 34, 28), width=3)
        d.ellipse((cx - 26, S // 2 - 26, cx + 26, S // 2 + 26), fill=(238, 188, 66))
    d.text((S // 2, S - 96), "PHÍCH NƯỚC NÓNG · 2 LÍT", font=font(26, True), fill=(246, 232, 184), anchor="mm")
    paste_cell(3, 2, c)

    # (0,3) Enamel Sign: BỒN RỬA TAY
    c = Image.new("RGB", (S, S), (234, 230, 208))
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((18, 68, S - 18, S - 68), radius=18, outline=(30, 78, 66), width=8)
    d.line((44, 286, S - 44, 286), fill=(30, 78, 66), width=4)
    d.text((S // 2, 198), "BỒN RỬA TAY", font=font(56, True), fill=(28, 74, 62), anchor="mm")
    d.text((S // 2, 348), "AN SINH · KHU ĐIỀU TRỊ", font=font(30, True), fill=(44, 78, 68), anchor="mm")
    paste_cell(0, 3, c)

    # (1,3) Enamel Sign: NƯỚC UỐNG
    c = Image.new("RGB", (S, S), (236, 231, 206))
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((18, 68, S - 18, S - 68), radius=18, outline=(28, 72, 68), width=8)
    d.line((44, 286, S - 44, 286), fill=(28, 72, 68), width=4)
    d.text((S // 2, 198), "NƯỚC UỐNG", font=font(58, True), fill=(26, 68, 64), anchor="mm")
    d.text((S // 2, 348), "NƯỚC ĐUN SÔI · ĐẶT CA LẠI KHAY", font=font(24, True), fill=(42, 74, 70), anchor="mm")
    paste_cell(1, 3, c)

    # (2,3) Enamel Sign: VẬT TƯ SẠCH / KHO NỘI BỘ
    c = Image.new("RGB", (S, S), (30, 74, 66))
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((18, 68, S - 18, S - 68), radius=18, outline=(238, 232, 206), width=8)
    d.line((44, 286, S - 44, 286), fill=(238, 232, 206), width=4)
    d.text((S // 2, 198), "VẬT TƯ SẠCH", font=font(54, True), fill=(244, 238, 212), anchor="mm")
    d.text((S // 2, 348), "TỦ SOẠN KHAY · CẤP PHÁT", font=font(28, True), fill=(214, 228, 214), anchor="mm")
    paste_cell(2, 3, c)

    # (3,3) Enamel Sign: ĐỒ VẢI BẨN
    c = Image.new("RGB", (S, S), (218, 198, 152))
    d = ImageDraw.Draw(c)
    d.rounded_rectangle((18, 68, S - 18, S - 68), radius=18, outline=(84, 58, 40), width=8)
    d.line((44, 286, S - 44, 286), fill=(84, 58, 40), width=4)
    d.text((S // 2, 198), "ĐỒ VẢI BẨN", font=font(58, True), fill=(76, 52, 36), anchor="mm")
    d.text((S // 2, 348), "CHUYỂN VỀ KHU GIẶT K-F", font=font(28, True), fill=(88, 64, 44), anchor="mm")
    paste_cell(3, 3, c)

    add_subtle_paper_grain(img, 5, 18).save(OUT_DIR / "labels_medical_atlas.png", optimize=True)


def make_dials_instruments_atlas():
    """2x2 grid (1024x1024, each cell 512x512) of gauges, switchgear meters, X-ray console, & clinical ledger."""
    S = 512
    img = Image.new("RGB", (S * 2, S * 2), (232, 228, 216))

    # (0,0) Industrial Pressure Gauge & Ammeter Dial
    c = Image.new("RGB", (S, S), (238, 234, 220))
    d = ImageDraw.Draw(c)
    cx, cy, r = S // 2, S // 2, 224
    d.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(244, 240, 226), outline=(36, 38, 36), width=10)
    d.arc((cx - 186, cy - 186, cx + 186, cy + 186), start=-50, end=25, fill=(184, 34, 28), width=16)
    for k in range(11):
        ang = math.radians(225 - k * 27)
        x0, y0 = cx + int(math.cos(ang) * 164), cy - int(math.sin(ang) * 164)
        x1, y1 = cx + int(math.cos(ang) * 198), cy - int(math.sin(ang) * 198)
        d.line((x0, y0, x1, y1), fill=(24, 26, 24), width=5 if k % 2 == 0 else 3)
        if k % 2 == 0:
            tx, ty = cx + int(math.cos(ang) * 130), cy - int(math.sin(ang) * 130)
            d.text((tx, ty), str(k), font=font(28, True), fill=(26, 28, 26), anchor="mm")
    d.text((cx, cy + 78), "kgf/cm² · BAR", font=font(26, True), fill=(52, 54, 50), anchor="mm")
    # Needle
    d.line((cx - 24, cy + 18, cx + 122, cy - 92), fill=(176, 30, 26), width=9)
    d.ellipse((cx - 20, cy - 20, cx + 20, cy + 20), fill=(36, 38, 36))
    img.paste(c, (0, 0))

    # (1,0) X-Ray Control Console Panel (kV / mAs / TIMER)
    c = Image.new("RGB", (S, S), (42, 46, 44))
    d = ImageDraw.Draw(c)
    d.rectangle((14, 14, S - 14, S - 14), outline=(146, 154, 148), width=4)
    d.text((S // 2, 52), "BẢNG ĐIỀU KHIỂN X-QUANG · 1998", font=font(24, True), fill=(226, 232, 224), anchor="mm")
    for idx, (lbl, val) in enumerate((("kV", "72"), ("mA", "200"), ("SEC", "0.18"))):
        bx = 44 + idx * 148
        d.rectangle((bx, 94, bx + 126, 212), fill=(228, 232, 218), outline=(92, 98, 94), width=3)
        d.text((bx + 63, 126), lbl, font=font(22, True), fill=(42, 50, 46), anchor="mm")
        d.text((bx + 63, 174), val, font=font(38, True), fill=(176, 36, 28), anchor="mm")
        # Dial ring underneath
        dcx, dcy = bx + 63, 316
        d.ellipse((dcx - 46, dcy - 46, dcx + 46, dcy + 46), fill=(72, 78, 76), outline=(188, 194, 188), width=4)
        d.line((dcx, dcy, dcx + 28, dcy - 26), fill=(238, 240, 232), width=5)
    # Indicator lamps
    for lx, col, txt in ((108, (46, 172, 78), "NGUỒN"), (256, (232, 182, 34), "CHUẨN BỊ"), (404, (206, 38, 32), "PHÁT TIA")):
        d.ellipse((lx - 22, 404, lx + 22, 448), fill=col, outline=(220, 224, 218), width=3)
        d.text((lx, 472), txt, font=font(18, True), fill=(216, 222, 216), anchor="mm")
    img.paste(c, (S, 0))

    # (0,1) Open Vietnamese Clinical Examination Logbook + Prescription
    c = Image.new("RGB", (S, S), (236, 228, 206))
    d = ImageDraw.Draw(c)
    d.line((S // 2, 10, S // 2, S - 10), fill=(138, 124, 100), width=6)
    d.text((S // 4, 42), "SỔ KHÁM BỆNH", font=font(24, True), fill=(36, 48, 66), anchor="mm")
    d.text((3 * S // 4, 42), "ĐƠN THUỐC · BHYT", font=font(22, True), fill=(148, 36, 32), anchor="mm")
    for row in range(14):
        ry = 78 + row * 30
        d.line((20, ry, S // 2 - 14, ry), fill=(162, 174, 186), width=2)
        d.line((S // 2 + 14, ry, S - 20, ry), fill=(162, 174, 186), width=2)
        if row % 2 == 0:
            d.line((28, ry - 10, 176 + (row * 17) % 52, ry - 10), fill=(44, 62, 114), width=3)
            d.line((S // 2 + 24, ry - 10, S - 42 - (row * 23) % 64, ry - 10), fill=(44, 62, 114), width=3)
    # Red hospital stamp on right page
    d.ellipse((392, 412, 470, 490), outline=(180, 38, 34), width=4)
    img.paste(c, (0, S))

    # (1,1) Mercury Blood Pressure Scale (0-300 mmHg)
    c = Image.new("RGB", (S, S), (232, 232, 224))
    d = ImageDraw.Draw(c)
    d.rectangle((164, 24, 348, S - 24), fill=(244, 244, 238), outline=(44, 48, 46), width=6)
    d.rectangle((246, 44, 266, S - 44), fill=(210, 214, 214), outline=(74, 78, 76), width=2)
    d.rectangle((249, 240, 263, S - 44), fill=(138, 144, 148))  # mercury column
    for k in range(16):
        val = k * 20
        y = S - 54 - k * 27
        d.line((212, y, 244, y), fill=(24, 26, 24), width=3)
        d.line((268, y, 300, y), fill=(24, 26, 24), width=3)
        if k % 2 == 0:
            d.text((190, y), str(val), font=font(18, True), fill=(28, 32, 30), anchor="rm")
            d.text((314, y), str(val), font=font(18, True), fill=(28, 32, 30), anchor="lm")
    d.text((S // 2, 486), "mmHg · AN SINH", font=font(20, True), fill=(42, 46, 44), anchor="mm")
    img.paste(c, (S, S))

    add_subtle_paper_grain(img, 5, 19).save(OUT_DIR / "dials_instruments_atlas.png", optimize=True)


def make_labels_moh_standard_atlas():
    """2048x2048 4x4 grid of Vietnamese Ministry of Health (BYT) district hospital device & waste labels (AR03 clean)."""
    S = 512
    img = Image.new("RGB", (S * 4, S * 4), (234, 232, 222))

    def paste_cell(col: int, row: int, cell: Image.Image):
        img.paste(cell, (col * S, row * S))

    # Row 0: 4 color-coded medical waste labels per QD 43/2007/QD-BYT & TTLT 58/2015
    waste_specs = [
        (0, (234, 186, 26), (22, 22, 20), "CHẤT THẢI LÂY NHIỄM", "BÔNG GẠC · GĂNG TAY · SẮC NHỌN", "biohazard"),
        (1, (36, 128, 76), (246, 246, 238), "CHẤT THẢI THÔNG THƯỜNG", "SINH HOẠT · GIẤY BÁO · KHÔNG DÍNH MÁU", "leaf"),
        (2, (36, 38, 40), (242, 236, 214), "CHẤT THẢI NGUY HẠI", "HÓA CHẤT · DƯỢC PHẨM QUÁ HẠN · ĐỘC HẠI", "hazard"),
        (3, (238, 240, 236), (26, 78, 122), "CHẤT THẢI TÁI CHẾ", "CHAI NHỰA · THỦY TINH SẠCH KHÔNG DÍNH MÁU", "recycle"),
    ]
    for col, bg, fg, title, sub, icon in waste_specs:
        c = Image.new("RGB", (S, S), bg)
        d = ImageDraw.Draw(c)
        d.rectangle((16, 16, S - 16, S - 16), outline=fg, width=10)
        if icon == "biohazard":
            draw_biohazard_symbol(d, S // 2, 186, 108)
        elif icon == "leaf":
            d.ellipse((S // 2 - 72, 118, S // 2 + 72, 262), outline=fg, width=9)
            d.line((S // 2 - 38, 234, S // 2 + 40, 146), fill=fg, width=9)
            d.arc((S // 2 - 44, 146, S // 2 + 46, 236), 210, 40, fill=fg, width=8)
        elif icon == "hazard":
            d.polygon([(S // 2, 102), (S // 2 + 94, 260), (S // 2 - 94, 260)], outline=(234, 186, 26), width=12)
            d.text((S // 2, 208), "!", font=font(96, True), fill=(234, 186, 26), anchor="mm")
        else:
            pts = [(S // 2, 108), (S // 2 + 86, 250), (S // 2 - 86, 250)]
            d.polygon(pts, outline=fg, width=10)
            # Crisp inner chasing arrows motif (avoid missing Unicode glyph)
            d.polygon([(S // 2, 140), (S // 2 + 52, 226), (S // 2 - 52, 226)], outline=fg, width=6)
            d.line((S // 2 - 22, 198, S // 2 + 22, 198), fill=fg, width=6)
        d.text((S // 2, 314), title, font=font(30, True), fill=fg, anchor="mm")
        d.text((S // 2, 360), sub, font=font(18, True), fill=fg, anchor="mm")
        # Mandatory 3/4 limit dashed line per BYT regulation
        for x in range(36, S - 36, 26):
            d.line((x, 406, min(x + 14, S - 36), 406), fill=fg, width=5)
        d.text((S // 2, 444), "KHÔNG ĐƯỢC ĐỰNG QUÁ VẠCH 3/4", font=font(21, True), fill=fg, anchor="mm")
        paste_cell(col, 0, c)

    # (0,1) Anaphylaxis Emergency Kit (Hộp chống sốc phản vệ)
    c = Image.new("RGB", (S, S), (242, 240, 232))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(176, 28, 28), width=10)
    d.rectangle((26, 26, S - 26, 134), fill=(176, 28, 28))
    d.text((S // 2, 80), "HỘP CHỐNG SỐC PHẢN VỆ", font=font(32, True), fill=(250, 248, 240), anchor="mm")
    draw_medical_cross(d, S // 2, 242, 62, (186, 30, 30))
    d.text((S // 2, 348), "ADRENALIN 1mg · BƠM TIÊM · DÂY GARO", font=font(21, True), fill=(32, 34, 34), anchor="mm")
    d.text((S // 2, 392), "BỆNH VIỆN ĐA KHOA AN SINH · SẴN SÀNG 24/24", font=font(18, True), fill=(154, 34, 30), anchor="mm")
    d.text((S // 2, 440), "KIỂM TRA HẠN DÙNG HẰNG TUẦN", font=font(18), fill=(58, 62, 60), anchor="mm")
    paste_cell(0, 1, c)

    # (1,1) Stainless Injection Cart Nameplate
    c = Image.new("RGB", (S, S), (32, 86, 74))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 86, S - 18, S - 86), outline=(238, 240, 230), width=8)
    d.text((S // 2, 188), "XE TIÊM · PHÁT THUỐC", font=font(36, True), fill=(248, 248, 240), anchor="mm")
    d.line((64, 244, S - 64, 244), fill=(224, 236, 228), width=4)
    d.text((S // 2, 304), "KHOA ĐIỀU TRỊ NỘI TRÚ · AN SINH", font=font(24, True), fill=(214, 236, 224), anchor="mm")
    d.text((S // 2, 362), "KHỬ KHUẨN MẶT KHAY SAU MỖI CA", font=font(20), fill=(196, 220, 208), anchor="mm")
    paste_cell(1, 1, c)

    # (2,1) Vertical Autoclave Pressure Gauge & Spec Plate
    c = Image.new("RGB", (S, S), (236, 236, 228))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(36, 42, 42), width=8)
    d.rectangle((24, 24, S - 24, 118), fill=(28, 72, 92))
    d.text((S // 2, 71), "NỒI HẤP TIỆT TRÙNG HƠI NƯỚC", font=font(26, True), fill=(246, 248, 242), anchor="mm")
    d.multiline_text((44, 152), "ÁP SUẤT LÀM VIỆC: 0,14 – 0,21 MPa\nNHIỆT ĐỘ HẤP: 121°C / 134°C\nTHỜI GIAN GIỮ ÁP: 20 – 30 PHÚT\nXẢ HẾT HƠI TRƯỚC KHI MỞ NẮP!", font=font(22, True), fill=(28, 34, 36), spacing=18)
    d.text((S // 2, 434), "KHOA CHỐNG NHIỄM KHUẨN · AN SINH", font=font(21, True), fill=(168, 32, 28), anchor="mm")
    paste_cell(2, 1, c)

    # (3,1) Dry Heat Sterilizer Control Fascia
    c = Image.new("RGB", (S, S), (42, 48, 50))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(196, 202, 198), width=6)
    d.text((S // 2, 72), "TỦ SẤY DỤNG CỤ Y TẾ · AS-180", font=font(27, True), fill=(238, 242, 236), anchor="mm")
    d.line((36, 112, S - 36, 112), fill=(154, 166, 162), width=3)
    # Left & right dial markings
    for cx, lbl, vals in ((144, "NHIỆT ĐỘ (°C)", ["50", "120", "180", "250"]), (368, "HẸN GIỜ (PHÚT)", ["0", "30", "60", "120"])):
        d.ellipse((cx - 78, 178, cx + 78, 334), outline=(224, 228, 222), width=5)
        for i, v in enumerate(vals):
            ang = math.radians(-210 + i * 80)
            tx = cx + int(math.cos(ang) * 98)
            ty = 256 + int(math.sin(ang) * 98)
            d.text((tx, ty), v, font=font(18, True), fill=(228, 232, 224), anchor="mm")
        d.text((cx, 396), lbl, font=font(20, True), fill=(214, 224, 218), anchor="mm")
    d.ellipse((214, 432, 242, 460), fill=(212, 42, 36), outline=(240, 240, 234), width=3)
    d.ellipse((270, 432, 298, 460), fill=(46, 186, 86), outline=(240, 240, 234), width=3)
    paste_cell(3, 1, c)

    # (0,2) 3-Channel ECG Thermal Grid Paper & Waveform
    c = Image.new("RGB", (S, S), (248, 236, 232))
    d = ImageDraw.Draw(c)
    for g in range(0, S, 16):
        w_line = 2 if g % 80 == 0 else 1
        col_g = (212, 116, 108) if g % 80 == 0 else (234, 182, 176)
        d.line((g, 0, g, S), fill=col_g, width=w_line)
        d.line((0, g, S, g), fill=col_g, width=w_line)
    for row_i, (base_y, ch_lbl) in enumerate(((136, "LEAD I"), (272, "LEAD II"), (408, "LEAD V1"))):
        d.text((16, base_y - 68), ch_lbl, font=font(17, True), fill=(116, 28, 28))
        pts = []
        for x in range(12, S - 12, 4):
            phase = ((x + row_i * 44) % 128) / 128.0
            dy = 0
            if 0.14 < phase < 0.22:
                dy = -14 * math.sin((phase - 0.14) / 0.08 * math.pi)
            elif 0.28 < phase < 0.32:
                dy = 12
            elif 0.32 <= phase < 0.38:
                dy = -62 * math.sin((phase - 0.32) / 0.06 * math.pi)
            elif 0.38 <= phase < 0.43:
                dy = 22
            elif 0.54 < phase < 0.70:
                dy = -20 * math.sin((phase - 0.54) / 0.16 * math.pi)
            pts.append((x, base_y + dy))
        d.line(pts, fill=(24, 28, 32), width=4)
    d.text((S // 2, 28), "ECG 3 KÊNH · 25mm/s · 10mm/mV · BV AN SINH", font=font(20, True), fill=(142, 30, 28), anchor="mm")
    paste_cell(0, 2, c)

    # (1,2) Hospital Suggestion & Hotline Box Faceplate
    c = Image.new("RGB", (S, S), (22, 62, 92))
    d = ImageDraw.Draw(c)
    d.rectangle((18, 18, S - 18, S - 18), outline=(232, 198, 92), width=10)
    d.rectangle((34, 34, S - 34, S - 34), outline=(232, 198, 92), width=3)
    draw_medical_cross(d, S // 2, 118, 42, (218, 46, 42))
    d.text((S // 2, 212), "HÒM THƯ GÓP Ý", font=font(46, True), fill=(250, 224, 118), anchor="mm")
    d.line((72, 258, S - 72, 258), fill=(232, 198, 92), width=4)
    d.text((S // 2, 316), "BỆNH VIỆN ĐA KHOA AN SINH", font=font(26, True), fill=(244, 246, 240), anchor="mm")
    d.text((S // 2, 368), "TIẾP NHẬN Ý KIẾN NGƯỜI BỆNH", font=font(22), fill=(214, 228, 236), anchor="mm")
    d.text((S // 2, 428), "ĐƯỜNG DÂY NÓNG: 100 · MỞ HÒM THỨ 6", font=font(20, True), fill=(250, 224, 118), anchor="mm")
    paste_cell(1, 2, c)

    # (2,2) Patient Chart Binder Cover (Hồ sơ bệnh án nội trú)
    c = Image.new("RGB", (S, S), (46, 98, 134))
    d = ImageDraw.Draw(c)
    d.rectangle((22, 22, S - 22, S - 22), outline=(236, 238, 232), width=6)
    d.rectangle((48, 74, S - 48, 226), fill=(242, 238, 224), outline=(32, 48, 62), width=4)
    d.text((S // 2, 122), "BỆNH ÁN NỘI TRÚ", font=font(34, True), fill=(28, 42, 56), anchor="mm")
    d.text((S // 2, 178), "BỆNH VIỆN ĐA KHOA AN SINH", font=font(22, True), fill=(154, 34, 30), anchor="mm")
    for k in range(4):
        ly = 278 + k * 46
        d.line((58, ly, S - 58, ly), fill=(214, 228, 236), width=3)
    d.text((S // 2, 456), "KHOA NỘI TỔNG HỢP · MẪU QĐ 1895", font=font(19, True), fill=(236, 240, 234), anchor="mm")
    paste_cell(2, 2, c)

    # (3,2) Medical Equipment Calibration Sticker
    c = Image.new("RGB", (S, S), (242, 242, 232))
    d = ImageDraw.Draw(c)
    d.rectangle((20, 20, S - 20, S - 20), outline=(28, 108, 72), width=10)
    d.rectangle((28, 28, S - 28, 142), fill=(28, 108, 72))
    d.text((S // 2, 85), "KIỂM ĐỊNH THIẾT BỊ Y TẾ", font=font(32, True), fill=(248, 248, 242), anchor="mm")
    d.text((S // 2, 214), "ĐẠT TIÊU CHUẨN AN TOÀN", font=font(30, True), fill=(26, 92, 62), anchor="mm")
    d.text((S // 2, 294), "KỲ KIỂM ĐỊNH: THÁNG 09/2005", font=font(24, True), fill=(36, 40, 38), anchor="mm")
    d.text((S // 2, 356), "PHÒNG VẬT TƯ - TBYT · BV AN SINH", font=font(22), fill=(52, 58, 56), anchor="mm")
    d.text((S // 2, 426), "KHÔNG TỰ Ý THÁO NIÊM PHONG", font=font(21, True), fill=(168, 32, 28), anchor="mm")
    paste_cell(3, 2, c)

    # Row 3: Micro instrument details
    # (0,3) Autoclave Circular Pressure Gauge (0 - 0.25 MPa)
    c = Image.new("RGB", (S, S), (236, 236, 228))
    d = ImageDraw.Draw(c)
    cx, cy, R = S // 2, S // 2, 214
    d.ellipse((cx - R, cy - R, cx + R, cy + R), fill=(248, 248, 242), outline=(28, 32, 32), width=14)
    d.arc((cx - R + 22, cy - R + 22, cx + R - 22, cy + R - 22), -55, 18, fill=(196, 36, 30), width=18)
    for k in range(11):
        ang = math.radians(-215 + k * 25)
        x0, y0 = cx + math.cos(ang) * (R - 20), cy + math.sin(ang) * (R - 20)
        x1, y1 = cx + math.cos(ang) * (R - 48), cy + math.sin(ang) * (R - 48)
        d.line((x0, y0, x1, y1), fill=(24, 24, 24), width=5)
        if k % 2 == 0:
            tx, ty = cx + math.cos(ang) * (R - 84), cy + math.sin(ang) * (R - 84)
            d.text((tx, ty), f"{k * 0.025:.2f}", font=font(22, True), fill=(24, 26, 26), anchor="mm")
    d.text((cx, cy + 126), "MPa · HƠI NƯỚC", font=font(21, True), fill=(36, 42, 42), anchor="mm")
    d.line((cx, cy, cx + 88, cy - 116), fill=(186, 28, 24), width=9)
    d.ellipse((cx - 18, cy - 18, cx + 18, cy + 18), fill=(32, 34, 34))
    paste_cell(0, 3, c)

    # (1,3) Sterile Cotton / Gauze Drum Tag
    c = Image.new("RGB", (S, S), (240, 236, 220))
    d = ImageDraw.Draw(c)
    d.rectangle((24, 68, S - 24, S - 68), outline=(36, 78, 68), width=8)
    d.text((S // 2, 146), "BÔNG GẠC VÔ KHUẨN", font=font(34, True), fill=(28, 72, 62), anchor="mm")
    d.text((S // 2, 232), "HẤP TIỆT TRÙNG 121°C", font=font(26, True), fill=(42, 46, 44), anchor="mm")
    d.text((S // 2, 314), "NGÀY HẤP: 14/11/2005", font=font(26, True), fill=(166, 34, 30), anchor="mm")
    d.text((S // 2, 384), "HẠN SỬ DỤNG: 7 NGÀY · KHOA CNK", font=font(21), fill=(52, 56, 54), anchor="mm")
    paste_cell(1, 3, c)

    # (2,3) Yellow Sharps Container Front
    c = Image.new("RGB", (S, S), (232, 186, 24))
    d = ImageDraw.Draw(c)
    d.rectangle((16, 16, S - 16, S - 16), outline=(22, 22, 20), width=10)
    draw_biohazard_symbol(d, S // 2, 182, 102)
    d.text((S // 2, 326), "HỘP HỦY KIM TIÊM", font=font(34, True), fill=(20, 20, 18), anchor="mm")
    d.text((S // 2, 382), "VẬT SẮC NHỌN LÂY NHIỄM", font=font(24, True), fill=(154, 24, 22), anchor="mm")
    d.text((S // 2, 440), "KHÔNG MỞ NẮP · VẠCH 3/4", font=font(22, True), fill=(20, 20, 18), anchor="mm")
    paste_cell(2, 3, c)

    # (3,3) ECG Control Panel & LCD Screen
    c = Image.new("RGB", (S, S), (222, 226, 220))
    d = ImageDraw.Draw(c)
    d.rectangle((22, 22, S - 22, 214), fill=(28, 66, 56), outline=(44, 52, 50), width=8)
    d.text((48, 52), "HR 74 bpm   25mm/s   AUTO", font=font(22, True), fill=(156, 242, 184))
    pts = [(48 + x * 4, 152 + (-44 if (x % 22) == 8 else (16 if (x % 22) == 10 else (-10 if (x % 22) == 15 else 0)))) for x in range(104)]
    d.line(pts, fill=(144, 246, 178), width=4)
    # Membrane buttons below LCD
    btn_labels = ["START", "STOP", "LEAD", "25/50", "FILTER", "COPY", "MODE", "PAPER"]
    for idx, bl in enumerate(btn_labels):
        r, col_b = divmod(idx, 4)
        bx0, by0 = 32 + col_b * 114, 258 + r * 106
        bcol = (44, 134, 82) if idx == 0 else ((182, 42, 38) if idx == 1 else (58, 76, 92))
        d.rounded_rectangle((bx0, by0, bx0 + 100, by0 + 82), radius=12, fill=bcol, outline=(28, 34, 36), width=4)
        d.text((bx0 + 50, by0 + 41), bl, font=font(18, True), fill=(246, 248, 242), anchor="mm")
    paste_cell(3, 3, c)

    add_subtle_paper_grain(img, 5, 29).save(OUT_DIR / "labels_moh_standard_atlas.png", optimize=True)


def main():
    make_poster_handwash()
    make_poster_snellen()
    make_poster_er_protocol()
    make_poster_ward_rules()
    make_poster_xray_safety()
    make_poster_director_cert()
    make_poster_noticeboard()
    make_labels_medical_atlas()
    make_dials_instruments_atlas()
    make_labels_moh_standard_atlas()
    print(f"[REALISM PRINTS] Generated 10 crisp Vietnamese hospital print sheets -> {OUT_DIR}")


if __name__ == "__main__":
    main()
