"""Generate 100% fictional Vietnamese 1987-2005 An Sinh Hospital archival print textures
for Blender LOC02 hero props (duty ledger, Lan's open logbook, taped partition notices,
vintage landline keypad/extension card, clock dials, duty roster board, retro battery wrap,
archival binder spines).

Zero third-party trademarks or real hospital details (Core 05 / AR03 compliant).
"""
import math
import random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / "ArtSource" / "LOC02" / "prints"
OUT.mkdir(parents=True, exist_ok=True)


def load_font(size: int, bold: bool = False, italic: bool = False, serif: bool = False):
    candidates = []
    if serif:
        if bold and italic:
            candidates += ["timesbi.ttf", "georgiab.ttf"]
        elif bold:
            candidates += ["timesbd.ttf", "georgiab.ttf"]
        elif italic:
            candidates += ["timesi.ttf", "georgiai.ttf"]
        else:
            candidates += ["times.ttf", "georgia.ttf"]
    else:
        if bold and italic:
            candidates += ["arialbi.ttf", "segoeuiz.ttf", "calibriz.ttf"]
        elif bold:
            candidates += ["arialbd.ttf", "segoeuib.ttf", "calibrib.ttf"]
        elif italic:
            candidates += ["ariali.ttf", "segoeuii.ttf", "calibrii.ttf"]
        else:
            candidates += ["arial.ttf", "segoeui.ttf", "calibri.ttf"]
    candidates += ["arial.ttf", "tahoma.ttf", "times.ttf"]
    for name in candidates:
        p = Path("C:/Windows/Fonts") / name
        if p.exists():
            try:
                return ImageFont.truetype(str(p), size)
            except OSError:
                pass
    return ImageFont.load_default()


def add_paper_grain(img: Image.Image, seed: int = 11, strength: float = 1.0, foxing: bool = False):
    rng = random.Random(seed)
    w, h = img.size
    overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    dr = ImageDraw.Draw(overlay)
    # subtle warm paper speckles and aging vignette
    count = int((w * h) / 480 * strength)
    for _ in range(count):
        x = rng.randint(0, w - 1)
        y = rng.randint(0, h - 1)
        r = rng.randint(1, 3)
        c = rng.randint(115, 168)
        a = rng.randint(8, 22)
        dr.ellipse((x - r, y - r, x + r, y + r), fill=(c, int(c * 0.90), int(c * 0.72), a))
    if foxing:
        for _ in range(int(26 * strength)):
            x = rng.randint(0, w)
            y = rng.randint(0, h)
            rx = rng.randint(18, 95)
            ry = rng.randint(14, 72)
            a = rng.randint(14, 34)
            dr.ellipse((x - rx, y - ry, x + rx, y + ry), fill=(116, 86, 48, a))
        overlay = overlay.filter(ImageFilter.GaussianBlur(radius=6))
    return Image.alpha_composite(img.convert("RGBA"), overlay)


def draw_red_stamp(draw_img: Image.Image, cx: int, cy: int, radius: int, top_txt: str, mid_txt: str, bot_txt: str, angle: float = -11.0):
    sz = radius * 3
    stamp = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(stamp)
    c = sz // 2
    ink = (168, 36, 34, 188)
    d.ellipse((c - radius, c - radius, c + radius, c + radius), outline=ink, width=4)
    d.ellipse((c - radius + 7, c - radius + 7, c + radius - 7, c + radius - 7), outline=ink, width=2)
    f_sm = load_font(max(11, int(radius * 0.16)), bold=True)
    f_md = load_font(max(13, int(radius * 0.21)), bold=True)
    d.text((c, c - int(radius * 0.45)), top_txt, fill=ink, font=f_sm, anchor="mm")
    d.text((c, c), mid_txt, fill=ink, font=f_md, anchor="mm")
    d.text((c, c + int(radius * 0.44)), bot_txt, fill=ink, font=f_sm, anchor="mm")
    stamp = stamp.rotate(angle, resample=Image.BICUBIC, expand=False)
    draw_img.alpha_composite(stamp, (cx - c, cy - c))


def make_an01_ledger_spread():
    """2048x1024 open cloth-bound Vietnamese hospital duty ledger spread (AN01)."""
    w, h = 2048, 1024
    img = Image.new("RGBA", (w, h), (218, 209, 182, 255))
    d = ImageDraw.Draw(img)

    # Center gutter shadow
    for dx in range(-48, 49):
        t = 1.0 - abs(dx) / 48.0
        a = int((t ** 2.2) * 125)
        d.line([(w // 2 + dx, 0), (w // 2 + dx, h)], fill=(42, 34, 24, a))

    f_hdr = load_font(32, bold=True, serif=True)
    f_sub = load_font(22, bold=True, serif=True)
    f_col = load_font(19, bold=True)
    f_hand = load_font(22, italic=True, serif=True)
    f_small = load_font(17, serif=True)

    rule_col = (86, 106, 114, 185)
    red_rule = (156, 52, 46, 195)
    ink_blue = (20, 38, 86, 242)
    ink_dark = (24, 28, 36, 238)

    for page_idx, x0 in enumerate((56, w // 2 + 52)):
        pw = w // 2 - 112
        # Top header
        if page_idx == 0:
            d.text((x0 + pw // 2, 48), "BỆNH VIỆN ĐA KHOA AN SINH · KHOA NỘI TRÚ", fill=(42, 46, 44, 230), font=f_sub, anchor="mm")
            d.text((x0 + pw // 2, 86), "SỔ TRỰC ĐÊM & BÀN GIAO CA", fill=(28, 32, 30, 240), font=f_hdr, anchor="mm")
            d.text((x0 + 14, 124), "Tháng 11 / 2005  ·  Quyển số 04", fill=(60, 56, 48, 220), font=f_small)
            d.text((x0 + pw - 18, 124), "Trang 42", fill=(60, 56, 48, 220), font=f_small, anchor="ra")
        else:
            d.text((x0 + pw // 2, 54), "THEO DÕI CA TRỰC NGOÀI GIỜ (19:00 – 07:00)", fill=(42, 46, 44, 230), font=f_sub, anchor="mm")
            d.text((x0 + 14, 98), "Ngày trực: 17 – 18 / 11 / 2005   ·   ĐDV trực: Trần Ngọc Lan", fill=ink_blue, font=f_hand)
            d.text((x0 + pw - 18, 124), "Trang 43", fill=(60, 56, 48, 220), font=f_small, anchor="ra")

        # Table border + column headers
        top_y = 150
        bot_y = h - 56
        d.rectangle((x0, top_y, x0 + pw, bot_y), outline=(72, 78, 76, 210), width=3)
        d.line([(x0, top_y + 42), (x0 + pw, top_y + 42)], fill=red_rule, width=2)

        cols = [0.0, 0.14, 0.27, 0.78, 1.0]
        headers = ["GIỜ", "PHÒNG", "NỘI DUNG BÀN GIAO / GHI CHÉP", "KÝ NHẬN"]
        for i in range(1, len(cols) - 1):
            cx = x0 + int(pw * cols[i])
            d.line([(cx, top_y), (cx, bot_y)], fill=rule_col, width=2)
        for i, htxt in enumerate(headers):
            cx = x0 + int(pw * (cols[i] + cols[i + 1]) * 0.5)
            d.text((cx, top_y + 21), htxt, fill=(44, 48, 46, 225), font=f_col, anchor="mm")

        # Ruled horizontal lines
        row_h = 40
        rows = (bot_y - (top_y + 42)) // row_h
        for r in range(1, rows + 1):
            ry = top_y + 42 + r * row_h
            d.line([(x0 + 2, ry), (x0 + pw - 2, ry)], fill=rule_col, width=1)

        if page_idx == 0:
            entries = [
                ("19:00", "Trệt", "Nhận ca trực đêm Khu A. Đủ chìa khóa, sổ trực.", "Lan"),
                ("19:45", "P.101", "Kiểm kê 03 giường kê cố định (G.01, G.02, G.03).", "Lan"),
                ("20:30", "P.102", "Bệnh nhân ổn định, đã phát thuốc tối.", "Lan"),
                ("21:15", "Sảnh", "Khóa cổng phụ theo quy chế sau 21:00.", "Bảy"),
                ("22:10", "P.101", "Thay dịch truyền G.01, kiểm tra mạch/nhiệt.", "Lan"),
                ("23:05", "P.101", "G.02 hoàn tất phiếu chuyển khoa sáng mai.", "Lan"),
                ("23:40", "Cấp cứu", "Nhận điện báo chuẩn bị hồ sơ kê bổ sung.", "Lan"),
                ("00:25", "Kho", "Mở kho giường 101 kiểm tra khung dự phòng.", "Lan"),
                ("01:10", "P.101", "Ghi nhận lưu ý vị trí kê tạm góc tường Bắc.", "Lan"),
                ("01:55", "Khu B", "Cầu thang S1 khóa chốt ngoài giờ theo lệnh.", "Bảy"),
                ("02:30", "P.101", "Bệnh nhân G.03 ngủ yên, không phát sinh.", "Lan"),
            ]
        else:
            entries = [
                ("02:45", "Quầy", "Kiểm tra lại Phiếu bàn giao P.101 (mẫu F101).", "Lan"),
                ("03:00", "P.101", "Đối chiếu số giường trên bảng trực & sổ kho.", "Lan"),
                ("03:10", "Khu A", "Điện hành lang chập chờn ngắn, đã ổn định.", "Lan"),
                ("03:15", "P.101", "Hồ sơ chuyển 101/4 chờ xác minh sáng.", "Lan"),
                ("03:17", "Quầy", "Ghi chép bàn giao ca — chờ BS kiểm phiếu...", "T.N.Lan"),
                ("", "", "", ""),
                ("", "Lưu ý:", "Không để trống mục xác nhận giường 04.", ""),
                ("", "", "Giữ bản lưu tại tủ khô Phòng 101.", ""),
            ]

        for idx, (tm, rm, txt, sig) in enumerate(entries):
            ry = top_y + 42 + idx * row_h + 20
            col_ink = ink_blue if (page_idx == 1 or idx % 3 != 1) else ink_dark
            if tm:
                d.text((x0 + int(pw * 0.07), ry), tm, fill=col_ink, font=f_hand, anchor="mm")
            if rm:
                d.text((x0 + int(pw * 0.205), ry), rm, fill=col_ink, font=f_hand, anchor="mm")
            if txt:
                d.text((x0 + int(pw * 0.285), ry), txt, fill=col_ink, font=f_hand, anchor="lm")
            if sig:
                d.text((x0 + int(pw * 0.89), ry), sig, fill=col_ink, font=f_hand, anchor="mm")

    draw_red_stamp(img, w // 2 + 760, 745, 74, "BV ĐA KHOA AN SINH", "BAN TRỰC ĐÊM", "KHOA NỘI TRÚ", angle=-14)
    img = add_paper_grain(img, seed=101, strength=1.0, foxing=True)
    img.save(OUT / "an01_ledger_spread.png")


def make_lan_dutybook_spread():
    """2048x1024 Lan's active open duty notebook resting right under her pen in B."""
    w, h = 2048, 1024
    img = Image.new("RGBA", (w, h), (224, 217, 192, 255))
    d = ImageDraw.Draw(img)
    for dx in range(-56, 57):
        t = 1.0 - abs(dx) / 56.0
        d.line([(w // 2 + dx, 0), (w // 2 + dx, h)], fill=(46, 38, 28, int((t ** 2) * 105)))

    f_hdr = load_font(40, bold=True, serif=True)
    f_txt = load_font(34, italic=True, serif=True)
    ink = (20, 40, 96, 242)
    rule = (112, 136, 154, 165)

    for pi, x0 in enumerate((68, w // 2 + 56)):
        pw = w // 2 - 128
        for y in range(148, h - 64, 56):
            d.line([(x0, y), (x0 + pw, y)], fill=rule, width=2)
        d.line([(x0 + 116, 96), (x0 + 116, h - 64)], fill=(176, 78, 74, 170), width=4)
        if pi == 0:
            d.text((x0 + pw // 2, 92), "GHI CHÉP CA TRỰC · 17/11/2005", fill=(32, 36, 34, 240), font=f_hdr, anchor="mm")
            lines = [
                "19:30  Bàn giao dụng cụ y tế ca đêm",
                "20:15  Phát thuốc P.101 (3 giường)",
                "21:00  Kiểm tra khóa cửa sau sảnh",
                "22:20  Cập nhật nhiệt độ P.101 G.01",
                "23:15  Lưu phiếu chuyển giường 02",
                "00:40  Báo bảo vệ đèn sân chập chờn",
                "01:30  Kiểm tra hồ sơ lưu tủ khô",
                "02:10  Soát lại danh sách bệnh nhân",
            ]
        else:
            d.text((x0 + pw // 2, 92), "PHIẾU BÀN GIAO SÁNG 18/11", fill=(32, 36, 34, 240), font=f_hdr, anchor="mm")
            lines = [
                "02:50  Điền sẵn mẫu F101 — P.101",
                "03:05  Đánh dấu mục cần đối chiếu",
                "03:12  Để phiếu tại khay cửa sổ 1",
                "03:17  Chờ BS trực xác nhận ký...",
            ]
        for i, line in enumerate(lines):
            d.text((x0 + 20, 160 + i * 56), line, fill=ink, font=f_txt)

    img = add_paper_grain(img, seed=202, strength=0.45, foxing=False)
    img.save(OUT / "lan_dutybook_spread.png")


def make_partition_notices():
    """2048x2048 crisp atlas with 2 authentic Vietnamese hospital reception glass notices (top + bottom halves)."""
    w, h = 2048, 2048
    img = Image.new("RGBA", (w, h), (222, 216, 194, 255))
    d = ImageDraw.Draw(img)

    f_title = load_font(88, bold=True)
    f_sub = load_font(56, bold=True)
    f_body = load_font(50, bold=False)

    # Top half: Notice A (QUY ĐỊNH TIẾP NHẬN NGOÀI GIỜ)
    d.rectangle((56, 56, w - 56, h // 2 - 56), outline=(24, 62, 50, 245), width=12)
    d.rectangle((80, 80, w - 80, h // 2 - 80), outline=(24, 62, 50, 195), width=4)
    d.rectangle((80, 80, w - 80, 256), fill=(26, 68, 54, 245))
    d.text((w // 2, 168), "QUY ĐỊNH TIẾP NHẬN NGOÀI GIỜ", fill=(238, 234, 218, 255), font=f_title, anchor="mm")
    lines_a = [
        "1. Xuất trình Sổ khám bệnh và Thẻ BHYT tại ô cửa số 1.",
        "2. Giữ trật tự, ngồi ghế chờ theo thứ tự gọi tên.",
        "3. Ca cấp cứu đi thẳng hành lang đến Khoa Cấp Cứu.",
        "4. Không tự ý vào khu vực nội trú sau 21 giờ 00.",
    ]
    for i, ln in enumerate(lines_a):
        d.text((148, 352 + i * 124), ln, fill=(22, 26, 24, 250), font=f_body)
    d.text((w - 148, h // 2 - 144), "BAN GIÁM ĐỐC BỆNH VIỆN AN SINH", fill=(138, 28, 26, 245), font=f_sub, anchor="rm")

    # Bottom half: Notice B (THÔNG BÁO GIỜ TRỰC ĐÊM)
    y0 = h // 2
    d.rectangle((56, y0 + 56, w - 56, h - 56), outline=(136, 30, 26, 245), width=12)
    d.rectangle((80, y0 + 80, w - 80, h - 80), outline=(136, 30, 26, 175), width=4)
    d.text((w // 2, y0 + 192), "THÔNG BÁO GIỜ TRỰC ĐÊM", fill=(142, 26, 22, 250), font=f_title, anchor="mm")
    d.line([(188, y0 + 272), (w - 188, y0 + 272)], fill=(142, 26, 22, 220), width=6)
    d.text((w // 2, y0 + 412), "CA ĐÊM: 19:00 – 07:00 SÁNG HÔM SAU", fill=(20, 24, 24, 250), font=f_sub, anchor="mm")
    d.text((w // 2, y0 + 532), "Phụ trách tiếp nhận: Điều dưỡng trực tầng trệt", fill=(28, 32, 30, 245), font=f_body, anchor="mm")
    d.text((w // 2, y0 + 644), "Cổng phụ đóng lúc 21:00 · Gọi bảo vệ số máy lẻ 100", fill=(28, 32, 30, 245), font=f_body, anchor="mm")
    d.text((w // 2, y0 + 784), "KHU B TẠM DỪNG TIẾP NHẬN BAN ĐÊM", fill=(138, 32, 28, 245), font=f_sub, anchor="mm")

    img = add_paper_grain(img, seed=303, strength=0.45, foxing=True)
    img.save(OUT / "partition_notices.png")


def make_phone_label():
    """512x512 internal telephone extension strip taped to desktop phone."""
    w, h = 512, 512
    img = Image.new("RGBA", (w, h), (232, 226, 202, 255))
    d = ImageDraw.Draw(img)
    f_hdr = load_font(34, bold=True)
    f_row = load_font(28, bold=True)
    d.rectangle((14, 14, w - 14, h - 14), outline=(45, 58, 52, 230), width=5)
    d.rectangle((14, 14, w - 14, 96), fill=(36, 74, 62, 240))
    d.text((w // 2, 55), "MÁY LẺ NỘI BỘ", fill=(242, 238, 222, 255), font=f_hdr, anchor="mm")
    rows = [
        ("BẢO VỆ CỔNG", "100"),
        ("QUẦY TRỰC", "101"),
        ("KHOA CẤP CỨU", "104"),
        ("KHO VẬT TƯ", "108"),
        ("PHÒNG 101", "112"),
        ("TRỰC LÃNH ĐẠO", "115"),
    ]
    for i, (lbl, num) in enumerate(rows):
        y = 126 + i * 60
        if i > 0:
            d.line([(24, y - 16), (w - 24, y - 16)], fill=(140, 145, 138, 160), width=2)
        d.text((34, y + 12), lbl, fill=(32, 36, 34, 240), font=f_row, anchor="lm")
        d.text((w - 34, y + 12), num, fill=(148, 32, 30, 245), font=f_row, anchor="rm")
    img = add_paper_grain(img, seed=404, strength=0.8, foxing=True)
    img.save(OUT / "phone_extension_card.png")


def make_clock_dials():
    """1024x1024 crisp vintage Vietnamese hospital wall clock dials (B clean ivory, R aged damp-spotted)."""
    for tag, bg, ink, fox in (
        ("clock_dial_B", (236, 231, 212, 255), (26, 28, 28, 245), False),
        ("clock_dial_R", (196, 188, 162, 255), (38, 38, 34, 235), True),
    ):
        sz = 1024
        img = Image.new("RGBA", (sz, sz), bg)
        d = ImageDraw.Draw(img)
        c = sz // 2
        # Outer chapter rings
        d.ellipse((c - 440, c - 440, c + 440, c + 440), outline=ink, width=6)
        d.ellipse((c - 420, c - 420, c + 420, c + 420), outline=ink, width=2)
        # 60 minute ticks
        for m in range(60):
            a = math.radians(m * 6.0 - 90.0)
            r0 = 376 if m % 5 == 0 else 396
            r1 = 418
            w_line = 9 if m % 15 == 0 else (6 if m % 5 == 0 else 2)
            d.line(
                [(c + math.cos(a) * r0, c + math.sin(a) * r0),
                 (c + math.cos(a) * r1, c + math.sin(a) * r1)],
                fill=ink, width=w_line,
            )
        # 12 numerals
        f_num = load_font(86, bold=True, serif=True)
        for hr in range(1, 13):
            a = math.radians(hr * 30.0 - 90.0)
            r = 310
            d.text((c + math.cos(a) * r, c + math.sin(a) * r), str(hr), fill=ink, font=f_num, anchor="mm")
        f_brand = load_font(30, bold=True, serif=True)
        f_sub = load_font(22, serif=True)
        d.text((c, c - 135), "AN SINH", fill=(42, 68, 58, 220), font=f_brand, anchor="mm")
        d.text((c, c + 150), "QUARTZ · 1987", fill=(72, 72, 66, 200), font=f_sub, anchor="mm")
        img = add_paper_grain(img, seed=505 if not fox else 506, strength=0.7 if not fox else 1.6, foxing=fox)
        img.save(OUT / f"{tag}.png")


def make_roster_board():
    """2048x2048 crisp wall-mounted Vietnamese hospital shift roster & notices board (BẢNG PHÂN CÔNG TRỰC)."""
    w, h = 2048, 2048
    # Green baize backing
    img = Image.new("RGBA", (w, h), (34, 70, 56, 255))
    d = ImageDraw.Draw(img)
    f_hdr = load_font(76, bold=True)
    f_sub = load_font(48, bold=True)
    f_txt = load_font(38)
    f_sm = load_font(32)

    # Top title banner strip
    d.rectangle((64, 52, w - 64, 228), fill=(22, 48, 38, 255), outline=(212, 198, 152, 235), width=6)
    d.text((w // 2, 140), "BẢNG PHÂN CÔNG TRỰC · KHOA NỘI TRÚ", fill=(242, 236, 210, 255), font=f_hdr, anchor="mm")

    # Left pinned sheet: Shift Roster Nov 2005
    sx0, sy0, sx1, sy1 = 96, 292, 1120, 1640
    d.rectangle((sx0 + 12, sy0 + 16, sx1 + 12, sy1 + 16), fill=(15, 26, 22, 145))
    d.rectangle((sx0, sy0, sx1, sy1), fill=(226, 220, 198, 255), outline=(128, 122, 108, 255), width=4)
    d.text(((sx0 + sx1) // 2, sy0 + 72), "LỊCH TRỰC THÁNG 11 / 2005", fill=(22, 28, 26, 250), font=f_sub, anchor="mm")
    d.text(((sx0 + sx1) // 2, sy0 + 136), "Ca đêm: 19:00 – 07:00", fill=(138, 30, 26, 245), font=f_txt, anchor="mm")
    rows = [
        ("14/11", "BS. Hải", "ĐDV. Hương", "Bảy"),
        ("15/11", "BS. Minh", "ĐDV. Lan", "Hùng"),
        ("16/11", "BS. Hải", "ĐDV. Mai", "Bảy"),
        ("17/11", "BS. Minh", "ĐDV. Lan", "Bảy"),
        ("18/11", "BS. Tuấn", "ĐDV. Lan", "Bảy"),
        ("19/11", "BS. Hải", "ĐDV. Hương", "Hùng"),
        ("20/11", "BS. Tuấn", "ĐDV. Mai", "Bảy"),
    ]
    ty = sy0 + 208
    d.rectangle((sx0 + 40, ty, sx1 - 40, ty + 960), outline=(56, 62, 60, 235), width=4)
    for i, (dt, bs, ddv, bv) in enumerate(rows):
        ry = ty + 64 + i * 128
        if dt in ("17/11", "18/11"):
            d.rectangle((sx0 + 44, ry - 52, sx1 - 44, ry + 60), fill=(238, 220, 170, 195))
        if i > 0:
            d.line([(sx0 + 40, ry - 56), (sx1 - 40, ry - 56)], fill=(108, 114, 110, 200), width=2)
        d.text((sx0 + 78, ry), dt, fill=(22, 26, 26, 250), font=f_txt)
        d.text((sx0 + 278, ry), bs, fill=(22, 26, 26, 250), font=f_txt)
        d.text((sx0 + 530, ry), ddv, fill=(22, 42, 102, 250), font=f_txt)
        d.text((sx0 + 816, ry), bv, fill=(30, 34, 32, 245), font=f_txt)

    # Right top sheet: Safety / Fire Memo
    rx0, ry0, rx1, ry1 = 1204, 324, 1952, 1080
    d.rectangle((rx0 + 12, ry0 + 16, rx1 + 12, ry1 + 16), fill=(15, 26, 22, 145))
    d.rectangle((rx0, ry0, rx1, ry1), fill=(230, 222, 194, 255), outline=(128, 120, 104, 255), width=4)
    d.text(((rx0 + rx1) // 2, ry0 + 72), "QUY CHẾ BÀN GIAO", fill=(142, 28, 24, 250), font=f_sub, anchor="mm")
    for i, ln in enumerate([
        "- Kiểm đếm đủ hồ sơ nội trú.",
        "- Đối chiếu mẫu F101 trước 07:00.",
        "- Ghi rõ số giường & giờ bàn giao.",
        "- Khoá cửa Khu B lúc 21:00.",
        "- Báo trực lãnh đạo nếu quá tải.",
    ]):
        d.text((rx0 + 44, ry0 + 168 + i * 88), ln, fill=(26, 28, 26, 250), font=f_txt)

    # Right bottom slip: Phone Directory
    bx0, by0, bx1, by1 = 1232, 1176, 1928, 1876
    d.rectangle((bx0 + 10, by0 + 14, bx1 + 10, by1 + 14), fill=(15, 26, 22, 145))
    d.rectangle((bx0, by0, bx1, by1), fill=(216, 222, 204, 255), outline=(82, 98, 88, 255), width=4)
    d.text(((bx0 + bx1) // 2, by0 + 72), "SỐ ĐIỆN THOẠI KHẨN", fill=(24, 66, 52, 250), font=f_sub, anchor="mm")
    for i, ln in enumerate([
        "Cấp cứu tầng trệt ..... 104",
        "Bảo vệ cổng phụ ....... 100",
        "Kỹ thuật điện B1 ...... 109",
        "Kho vật tư ............ 108",
        "Phòng Hành chính ...... 115",
    ]):
        d.text((bx0 + 48, by0 + 168 + i * 92), ln, fill=(24, 28, 26, 250), font=f_txt)

    # Red pushpins
    for px, py in ((140, 332), (1076, 332), (1576, 364), (1580, 1216)):
        d.ellipse((px - 20, py - 20, px + 20, py + 20), fill=(176, 38, 34, 255), outline=(85, 18, 16, 255), width=4)
        d.ellipse((px - 10, py - 10, px - 2, py - 2), fill=(242, 150, 142, 220))

    draw_red_stamp(img, 904, 1496, 104, "AN SINH", "ĐÃ DUYỆT", "11/2005", angle=-9)
    img = add_paper_grain(img, seed=606, strength=0.40, foxing=True)
    img.save(OUT / "roster_board.png")


def make_battery_label():
    """512x512 vintage fictional Vietnamese 1.5V D-cell battery wrap (no real brand)."""
    w, h = 512, 512
    img = Image.new("RGBA", (w, h), (156, 34, 30, 255))
    d = ImageDraw.Draw(img)
    # Navy top/bottom bands & cream/gold accent stripe
    d.rectangle((0, 0, w, 78), fill=(26, 42, 78, 255))
    d.rectangle((0, h - 78, w, h), fill=(26, 42, 78, 255))
    d.rectangle((0, 78, w, 98), fill=(214, 178, 86, 255))
    d.rectangle((0, h - 98, w, h - 78), fill=(214, 178, 86, 255))
    f_big = load_font(56, bold=True)
    f_md = load_font(30, bold=True)
    f_sm = load_font(22, bold=True)
    d.text((w // 2, 175), "PIN ĐẠI", fill=(242, 224, 162, 255), font=f_big, anchor="mm")
    d.text((w // 2, 250), "SAO MAI · R20", fill=(250, 246, 232, 255), font=f_md, anchor="mm")
    d.text((w // 2, 318), "1.5V  ·  DÙNG CHO ĐÈN PIN", fill=(238, 214, 142, 245), font=f_sm, anchor="mm")
    d.text((w // 2, 39), "+  CỰC DƯƠNG  +", fill=(240, 236, 218, 245), font=f_sm, anchor="mm")
    d.text((w // 2, h - 39), "CHỐNG RÒ RỈ · VIỆT NAM", fill=(214, 210, 194, 230), font=f_sm, anchor="mm")
    img = add_paper_grain(img, seed=707, strength=0.6, foxing=False)
    img.save(OUT / "battery_label.png")


def make_binder_spines():
    """1024x1024 sheet of archival folder/binder spine labels."""
    w, h = 1024, 1024
    img = Image.new("RGBA", (w, h), (220, 212, 186, 255))
    d = ImageDraw.Draw(img)
    f_sp = load_font(34, bold=True)
    labels = [
        ("HỒ SƠ BỆNH ÁN · 2005", (36, 74, 62, 240)),
        ("SỔ CHUYỂN VIỆN · KHOA NỘI", (138, 38, 34, 240)),
        ("PHIẾU TRỰC ĐÊM · T11/2005", (34, 52, 92, 240)),
        ("LƯU TRỮ PHÒNG 101 – 104", (52, 48, 42, 240)),
        ("HỒ SƠ BỆNH ÁN · 2004", (36, 74, 62, 240)),
        ("SỔ KHO VẬT TƯ · TẦNG TRỆT", (92, 64, 34, 240)),
        ("BÁO CÁO GIAO BAN ĐÊM", (138, 38, 34, 240)),
        ("QUY CHẾ TRỰC · AN SINH", (34, 52, 92, 240)),
    ]
    strip_h = h // len(labels)
    for i, (txt, col) in enumerate(labels):
        y0 = i * strip_h
        d.rectangle((20, y0 + 12, w - 20, y0 + strip_h - 12), fill=(232, 224, 198, 255), outline=col, width=4)
        d.rectangle((20, y0 + 12, 110, y0 + strip_h - 12), fill=col)
        d.text((65, y0 + strip_h // 2), f"0{i + 1}", fill=(242, 238, 220, 255), font=f_sp, anchor="mm")
        d.text((140, y0 + strip_h // 2), txt, fill=(32, 34, 32, 240), font=f_sp, anchor="lm")
    img = add_paper_grain(img, seed=808, strength=0.8, foxing=True)
    img.save(OUT / "binder_spines.png")


if __name__ == "__main__":
    make_an01_ledger_spread()
    make_lan_dutybook_spread()
    make_partition_notices()
    make_phone_label()
    make_clock_dials()
    make_roster_board()
    make_battery_label()
    make_binder_spines()
    print(f"[PRINTS] Generated 9 archival print sheets in {OUT}")
