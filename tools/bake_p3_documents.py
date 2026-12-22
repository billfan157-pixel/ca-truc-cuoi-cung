"""
Generate 7 high-resolution (1024x1448) Vietnamese diegetic document PNGs for
Phase P3 (DEC-V46-P3-CH06-CH08-FINALE-01: CH06, CH07, CH08 & END04 Post-Credit).
Uses Be Vietnam Pro (SIL OFL 1.1) bundled in Prototype/Assets/CTCC/Art/Resources/CTCC/.
100% original procedural authoring (AR03 compliant).
"""
import json
import math
import os
import random
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "Prototype", "Assets", "CTCC", "Art", "Resources", "CTCC")
FONT_REG = os.path.join(OUT_DIR, "BeVietnamPro-Regular.ttf")
FONT_BOLD = os.path.join(OUT_DIR, "BeVietnamPro-SemiBold.ttf")

W, H = 1024, 1448


def load_font(size: int, bold: bool = False):
    path = FONT_BOLD if bold else FONT_REG
    return ImageFont.truetype(path, size)


def aged_paper(seed: int, base_rgb=(234, 224, 202), dark_edge=26, grid=False, cold=False):
    rng = random.Random(seed)
    img = Image.new("RGB", (W, H), base_rgb)
    draw = ImageDraw.Draw(img)

    # Subtle mottled stains & horizontal aging bands
    for _ in range(180):
        x = rng.randint(0, W)
        y = rng.randint(0, H)
        r = rng.randint(18, 95)
        delta = rng.randint(-14, 7)
        c = tuple(max(0, min(255, v + delta)) for v in base_rgb)
        draw.ellipse((x - r, y - r, x + r, y + r), fill=c)

    if grid:
        line_c = (196, 204, 200) if cold else (206, 198, 178)
        for y in range(210, H - 120, 44):
            draw.line((74, y, W - 74, y), fill=line_c, width=2)

    # Edge vignette
    for i in range(42):
        alpha = (42 - i) / 42.0
        drop = int(dark_edge * alpha)
        c = tuple(max(0, v - drop) for v in base_rgb)
        draw.rectangle((i, i, W - 1 - i, H - 1 - i), outline=c)

    # Fold crease line across middle
    fold_y = H // 2
    fold_c = tuple(max(0, v - 22) for v in base_rgb)
    draw.line((32, fold_y, W - 32, fold_y), fill=fold_c, width=3)
    draw.line((32, fold_y + 3, W - 32, fold_y + 3), fill=tuple(min(255, v + 12) for v in base_rgb), width=2)
    return img


def draw_wrapped(draw, text, x, y, max_w, font, fill, line_h):
    words = text.split(" ")
    line = ""
    cy = y
    for w in words:
        cand = (line + " " + w).strip()
        bbox = draw.textbbox((0, 0), cand, font=font)
        if bbox[2] - bbox[0] <= max_w or not line:
            line = cand
        else:
            draw.text((x, cy), line, font=font, fill=fill)
            cy += line_h
            line = w
    if line:
        draw.text((x, cy), line, font=font, fill=fill)
        cy += line_h
    return cy


def draw_three_broken_circles(draw, cx, cy, radius, color, width=6):
    """FS24 watermark: 3 concentric broken circles (Sponsor / Cơ sở 02)."""
    for idx, r in enumerate((radius, int(radius * 0.72), int(radius * 0.44))):
        start = 25 + idx * 110
        end = start + 285
        draw.arc((cx - r, cy - r, cx + r, cy + r), start=start, end=end, fill=color, width=width)


def draw_stamp(draw, cx, cy, label_top, label_mid, color=(158, 36, 34)):
    r = 84
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), outline=color, width=5)
    draw.ellipse((cx - r + 10, cy - r + 10, cx + r - 10, cy + r - 10), outline=color, width=2)
    f_sm = load_font(18, True)
    f_md = load_font(22, True)
    tb1 = draw.textbbox((0, 0), label_top, font=f_sm)
    draw.text((cx - (tb1[2] - tb1[0]) // 2, cy - 34), label_top, font=f_sm, fill=color)
    tb2 = draw.textbbox((0, 0), label_mid, font=f_md)
    draw.text((cx - (tb2[2] - tb2[0]) // 2, cy - 4), label_mid, font=f_md, fill=color)


def draw_minh_signature(draw, x, y, color=(26, 36, 84)):
    pts = [
        (x, y + 36), (x + 18, y + 6), (x + 34, y + 40), (x + 52, y + 10),
        (x + 76, y + 34), (x + 102, y + 18), (x + 128, y + 38), (x + 168, y + 24),
        (x + 210, y + 32), (x + 258, y + 18), (x + 290, y + 30)
    ]
    draw.line(pts, fill=color, width=4, joint="curve")
    draw.line((x + 12, y + 52, x + 280, y + 44), fill=color, width=2)


def make_e01a_front():
    img = aged_paper(101, base_rgb=(236, 227, 206), grid=False)
    d = ImageDraw.Draw(img)
    ink = (30, 32, 36)
    red = (154, 34, 32)
    blue = (28, 42, 92)

    d.rectangle((56, 56, W - 56, H - 56), outline=(120, 112, 96), width=3)
    d.text((88, 84), "BỆNH VIỆN ĐA KHOA AN SINH  ·  PHÒNG HÀNH CHÍNH", font=load_font(24, True), fill=ink)
    d.text((88, 122), "MẪU SỐ: AS-01/BC-ST  |  LƯU NỘI BỘ  (MẶT TRƯỚC — E01-A)", font=load_font(19), fill=(90, 84, 72))
    d.line((88, 160, W - 88, 160), fill=ink, width=3)

    title = "PHIẾU BÁO CÁO SƠ TÁN NỘI BỘ"
    tb = d.textbbox((0, 0), title, font=load_font(40, True))
    d.text(((W - (tb[2] - tb[0])) // 2, 192), title, font=load_font(40, True), fill=ink)
    sub = "Đêm trực 17/11/2005 — Tổng hợp bàn giao sau sự cố hỏa hoạn"
    tb2 = d.textbbox((0, 0), sub, font=load_font(22))
    d.text(((W - (tb2[2] - tb2[0])) // 2, 248), sub, font=load_font(22), fill=(72, 68, 60))

    # Summary box
    d.rectangle((88, 305, W - 88, 690), outline=ink, width=2)
    rows = [
        ("Khu vực báo cáo:", "Khu nội trú tầng hầm / bán hầm (Khu C — ghi mục kho lưu)"),
        ("Số bệnh nhân chưa sơ tán:", "00  (KHÔNG NGƯỜI — đã hoàn tất kiểm soát)"),
        ("Mốc giờ ghi nhận hoàn tất:", "03:17  ngày 18/11/2005  (mất tín hiệu đầu mối B1)"),
        ("Số ca Khu B đưa ra cầu thang S1:", "06 bệnh nhân an toàn tại sân tập kết"),
        ("Kết luận hành chính:", "Khép ca trực đêm 17/11; không phát sinh tồn đọng bàn giao.")
    ]
    ry = 330
    for k, v in rows:
        d.text((112, ry), k, font=load_font(22, True), fill=ink)
        ry = draw_wrapped(d, v, 440, ry, 470, load_font(22, k.startswith("Số bệnh")), red if "00" in v else ink, 30) + 18

    # Notes & warning about flipping page
    y = 735
    d.text((88, y), "GHI CHÚ ĐỐI CHIẾU TẠI PHÒNG GIÁM ĐỐC:", font=load_font(22, True), fill=ink)
    y += 38
    y = draw_wrapped(d,
        "• Thời điểm lập và ký xác nhận thực tế: 07:40 sáng 18/11/2005 (sau khi hoàn tất lập danh mục bàn giao ca).",
        88, y, W - 176, load_font(22), ink, 34)
    y += 12
    y = draw_wrapped(d,
        "• Mốc 03:17 trên phiếu chỉ phản ánh thời điểm mất liên lạc đường dây tầng hầm, KHÔNG phải giờ tử vong y khoa.",
        88, y, W - 176, load_font(22), red, 34)

    # Signature blocks
    d.line((88, 970, W - 88, 970), fill=(150, 142, 126), width=2)
    d.text((104, 995), "NGƯỜI PHÊ DUYỆT (TRƯỞNG CA)", font=load_font(20, True), fill=ink)
    d.text((104, 1030), "BS. Phạm Đức Vĩnh", font=load_font(22), fill=ink)
    draw_stamp(d, 235, 1140, "BV AN SINH", "ĐÃ KHÉP CA")

    d.text((540, 995), "BÁC SĨ TRỰC TIẾP KÝ BÀN GIAO", font=load_font(20, True), fill=ink)
    d.text((540, 1030), "Giờ ký thực: 07:40 — 18/11/2005", font=load_font(20, True), fill=blue)
    draw_minh_signature(d, 555, 1085, color=blue)
    d.text((555, 1152), "Nguyễn Hoàng Minh", font=load_font(24, True), fill=blue)

    d.rectangle((88, 1275, W - 88, 1362), fill=(224, 212, 186), outline=(140, 120, 90), width=2)
    d.text((112, 1303), "↻  LẬT MẶT SAU TỜ GIẤY ĐỂ XEM PHỤ LỤC ĐÍNH KÈM (E01-B / AS-05B)", font=load_font(21, True), fill=red)

    img.save(os.path.join(OUT_DIR, "Doc_Ch06_E01A_Front.png"))


def make_e01b_back():
    img = aged_paper(102, base_rgb=(224, 216, 198), dark_edge=34, grid=True)
    d = ImageDraw.Draw(img)
    ink = (28, 30, 34)
    red = (162, 32, 30)
    blue = (24, 38, 86)

    # Subtle AS-05 watermark
    draw_three_broken_circles(d, W // 2, H // 2 + 40, 220, (204, 194, 174), width=8)

    d.rectangle((56, 56, W - 56, H - 56), outline=red, width=4)
    d.rectangle((66, 66, W - 66, 152), fill=(46, 36, 34))
    d.text((92, 88), "PHỤ LỤC BẢO MẬT AS-05B  ·  MẶT SAU E01 (KHÔNG SAO LƯU)", font=load_font(25, True), fill=(242, 224, 196))

    d.text((92, 186), "ĐIỀU KHOẢN ĐỒNG THUẬN ĐIỀU TRỊ & XỬ LÝ HỒ SƠ", font=load_font(31, True), fill=ink)
    d.text((92, 232), "Hồ sơ đối tượng nội bộ:   AS-05-00   (Gắn liền chữ ký bàn giao 07:40)", font=load_font(25, True), fill=red)

    y = 296
    paras = [
        "1. Người ký dưới đây xác nhận tiếp nhận quy trình điều trị ổn định ký ức ngắn hạn theo phác đồ AS-05 (nhóm dự phòng sang chấn ca trực đêm 17/11/2005).",
        "2. Toàn bộ biên bản đối chiếu ca đêm, danh sách 12 mã Khu C và tình tiết hành lang tầng hầm B1 được niêm phong khỏi hồ sơ công bố; giữ nguyên con số 0 tại mặt trước E01-A.",
        "3. Bệnh viện bảo lưu hồ sơ giải trình đối với 06 bệnh nhân Khu B đã sơ tán an toàn qua cầu thang S1; không truy cứu trách nhiệm giữ chìa khóa Khu C nếu người ký tuân thủ điều khoản im lặng."
    ]
    for p in paras:
        y = draw_wrapped(d, p, 92, y, W - 184, load_font(24), ink, 38) + 22

    # Highlight box with Minh's handwriting
    d.rectangle((92, 740, W - 92, 985), fill=(238, 232, 216), outline=red, width=3)
    d.text((120, 766), "ĐỐI TƯỢNG ÁP DỤNG (MÃ HỒ SƠ):", font=load_font(21, True), fill=(90, 82, 70))
    d.text((510, 764), "AS-05-00", font=load_font(30, True), fill=red)
    d.text((120, 816), "HỌ TÊN NGƯỜI KÝ XÁC NHẬN:", font=load_font(21, True), fill=(90, 82, 70))
    d.text((510, 814), "Nguyễn Hoàng Minh", font=load_font(28, True), fill=blue)
    d.text((120, 868), "THỜI ĐIỂM KÝ TẠI PHÒNG GIÁM ĐỐC:", font=load_font(21, True), fill=(90, 82, 70))
    d.text((510, 866), "07:40 · 18/11/2005", font=load_font(26, True), fill=ink)
    d.text((120, 920), "TÌNH TRẠNG HIỆU LỰC:", font=load_font(21, True), fill=(90, 82, 70))
    d.text((510, 918), "ĐÃ KÝ TAY — CHÍNH BÚT TÍCH", font=load_font(24, True), fill=red)

    d.text((112, 1040), "CHỮ KÝ ĐỐI TƯỢNG AS-05-00:", font=load_font(22, True), fill=ink)
    draw_minh_signature(d, 130, 1095, color=blue)
    d.text((130, 1168), "Nguyễn Hoàng Minh  (07:40)", font=load_font(24, True), fill=blue)

    draw_stamp(d, 760, 1130, "PHÁC ĐỒ AS-05", "AS-05-00", color=red)
    d.text((92, 1310), "LƯU Ý: Bản gốc lưu duy nhất trong hộp niêm phong ông Bảy — không có trong bộ bản sao nộp ngoài.", font=load_font(19, True), fill=(96, 48, 42))

    img.save(os.path.join(OUT_DIR, "Doc_Ch06_E01B_Back.png"))


def make_e06_paper_order():
    img = aged_paper(103, base_rgb=(232, 224, 196), grid=True)
    d = ImageDraw.Draw(img)
    ink = (32, 34, 38)
    red = (150, 38, 34)

    d.rectangle((56, 56, W - 56, H - 56), outline=(110, 102, 86), width=3)
    d.text((92, 88), "SỔ GHI CHÉP TRỰC ĐÊM  ·  TỜ RỜI XÉ GÁY (VẬT CHỨNG E06)", font=load_font(24, True), fill=ink)
    d.text((92, 126), "CHỨNG CỨ GIẤY GỐC — KHÔNG PHẢI BĂNG GHI ÂM", font=load_font(20, True), fill=red)
    d.line((92, 164, W - 92, 164), fill=ink, width=3)

    d.text((92, 206), "PHIẾU TIẾP NHẬN LỆNH PHONG TỎA — 03:05", font=load_font(35, True), fill=ink)
    d.text((92, 260), "Ngày trực: đêm 17 rạng sáng 18/11/2005  |  Người truyền lệnh: BS. Phạm Đức Vĩnh", font=load_font(21), fill=(74, 70, 62))

    y = 338
    lines = [
        "• 02:58 — Báo cháy tầng hầm B1 (phòng kỹ thuật LOC09). Khói bốc qua hành lang dưới.",
        "• 03:05 — LỆNH KHẨN TỪ PHÒNG GIÁM ĐỐC:",
        "   “Giữ nguyên khóa ngoài Khu C. Báo cáo nghi rò rỉ dung môi sinh học từ kho lạnh — CẤM TỰ Ý MỞ CỬA KHU C khi chưa có lệnh mới.”",
        "• Ghi chú chép tay bên lề (chữ BS. trực ca):",
        "   “Ưu tiên đưa 06 bệnh nhân Khu B qua cầu thang S1 trước, rồi quay lại kiểm tra chốt tầng hầm.”",
        "• Không có văn bản xác nhận rò rỉ sinh học từ tổ kỹ thuật sau 03:05."
    ]
    for ln in lines:
        is_quote = ln.strip().startswith("“")
        y = draw_wrapped(d, ln, 96, y, W - 192, load_font(24, is_quote), red if is_quote else ink, 40) + 18

    draw_stamp(d, 770, 1080, "LỆNH TRỰC", "03:05 · GIỮ KHÓA", color=red)
    d.text((96, 1040), "Ký nhận ghi sổ lúc 03:06:", font=load_font(21, True), fill=ink)
    d.text((96, 1080), "Trực chính tầng hầm / Hành lang B1", font=load_font(21), fill=(76, 72, 64))
    d.text((96, 1280), "Tờ giấy có vết ám muội ở góc dưới phải — tách biệt hoàn toàn với cuộn băng họp 08/2003 (E06a).", font=load_font(19, True), fill=(86, 78, 66))

    img.save(os.path.join(OUT_DIR, "Doc_Ch06_E06_PaperOrder.png"))


def make_e10b_bay_manifest():
    img = aged_paper(104, base_rgb=(228, 222, 206), grid=True)
    d = ImageDraw.Draw(img)
    ink = (30, 34, 38)
    red = (154, 36, 32)
    blue = (34, 54, 96)

    d.rectangle((56, 56, W - 56, H - 56), outline=(102, 98, 86), width=3)
    d.text((92, 86), "TỜ KIỂM KÊ NGUỒN HỒ SƠ CỦA ÔNG BẢY  (VẬT CHỨNG E10b)", font=load_font(25, True), fill=ink)
    d.text((92, 124), "Bản gốc 15–16/11/2012 (đã gửi kèm bộ ngoài) · Ghi chú bổ sung 17/11 chỉ có tại LOC08", font=load_font(19), fill=(80, 76, 68))
    d.line((92, 162, W - 92, 162), fill=ink, width=3)

    y = 196
    items = [
        ("1. BẢN DANH MỤC GỐC (15–16/11 · ĐÃ GỬI NGOÀI):", "Bộ giấy gửi ngoài gồm bản sao 2005–2006 (E02, E04, E07, E09, giấy Lan) và phần danh mục gốc này. Tủ quyết toán LOC08 có tem niêm phong bàn giao 2006; danh sách tổ kiểm kê cuối 2012 không còn tên Vĩnh tại hiện trường."),
        ("2. HẠN THÁO DỠ 7 NĂM:", "Ngày 18/11/2012 bệnh viện An Sinh chính thức bàn giao tháo dỡ — trùng khít hạn kết thúc theo dõi bảy năm."),
        ("3. GHI CHÚ BỔ SUNG TẠI CHỖ (17/11 · CHỈ CÓ TẠI LOC08):", "Mở tủ niêm LOC08 thấy E01-A/B hai mặt, phiếu lệnh E06 và bản lưu thanh toán HD03. Gặp xe biển lạ bám theo hai đoạn đường nên tôi dừng chuyến đi giao — chưa có bản sao mới của E01-B hay PROP-XK12 được chuyển ra ngoài."),
        ("4. BÀN LÀM VIỆC DỞ AN08 (CUỐI NGÀY 17/11):", "Rà tủ sắt LOC10 thấy liên hồng 02:50 (PROP-XK12) kẹt sau gáy tủ; đã mang xuống bàn kiểm kê cuối dãy LOC12 (AN08) để đối chiếu mã ngăn lạnh N-04 với nhãn N-04 mục #12 trên E04.")
    ]
    for head, body in items:
        d.text((92, y), head, font=load_font(22, True), fill=red if "HẠN" in head or "BỔ SUNG" in head else blue)
        y += 32
        y = draw_wrapped(d, body, 108, y, W - 208, load_font(21), ink, 34) + 22

    d.rectangle((92, 1135, W - 92, 1295), fill=(218, 210, 192), outline=ink, width=2)
    d.text((118, 1160), "“Cậu Minh: tôi không đứng ra phán xét cậu. Tôi chỉ đưa lại đủ giấy tờ", font=load_font(23, True), fill=ink)
    d.text((118, 1200), "trước khi máy ủi vào sân sáng 18/11. Phần còn lại, tự tay cậu quyết.”", font=load_font(23, True), fill=ink)
    d.text((660, 1248), "— Ông Bảy (bảo vệ cũ)", font=load_font(22, True), fill=blue)

    img.save(os.path.join(OUT_DIR, "Doc_Ch06_E10b_BayManifest.png"))


def make_hd03_contract():
    img = aged_paper(105, base_rgb=(225, 224, 214), dark_edge=30, cold=True)
    d = ImageDraw.Draw(img)
    ink = (28, 34, 40)
    slate = (46, 68, 86)

    # Prominent FS24 watermark: 3 concentric broken circles
    draw_three_broken_circles(d, W // 2, 740, 250, (186, 194, 198), width=10)
    draw_three_broken_circles(d, 820, 210, 68, (64, 88, 104), width=5)

    d.rectangle((56, 56, W - 56, H - 56), outline=slate, width=3)
    d.text((92, 88), "THỎA THUẬN TÀI TRỢ NGHIÊN CỨU · BẢN LƯU THANH TOÁN SỐ 02", font=load_font(22, True), fill=slate)
    d.text((92, 126), "Ký kết tháng 07/2003 — Tách khỏi bộ hồ sơ nghiên cứu", font=load_font(19), fill=(86, 92, 98))
    d.line((92, 164, W - 92, 164), fill=slate, width=3)

    d.text((92, 206), "THỎA THUẬN TÀI TRỢ CƠ SỞ VẬT CHẤT &", font=load_font(33, True), fill=ink)
    d.text((92, 250), "THEO DÕI LÂM SÀNG PHÁC ĐỒ AS-05", font=load_font(33, True), fill=ink)

    y = 330
    clauses = [
        "• Bên A (Đơn vị Tài trợ): Hội đồng Bảo trợ Tĩnh Tâm — Văn phòng Điều phối Đề án Bạch Hóa [dấu chìm ba vòng tròn khuyết].",
        "• Bên B (Cơ sở Thực địa): Bệnh viện Từ thiện An Sinh (Đại diện: BS. Phạm Đức Vĩnh).",
        "• Điều 4.2: Tài trợ kinh phí vận hành 88 giường công khai gắn kèm điều kiện duy trì Cơ sở Thực nghiệm Đáy Số 01 tại tầng bán hầm B1 (12 vị trí lưu trú kín, mã hóa ngoài sổ nhập viện thường quy).",
        "• Điều 7.1: Theo dõi, hiệu chỉnh phác đồ AS-05 làm cơ sở đánh giá triển khai cho đơn vị tiếp nhận giai đoạn tiếp theo (Cơ sở 02); ca đáp ứng đặc biệt được điều chuyển theo lệnh liên ký nội bộ.",
        "• Điều 9.0: Khi phát sinh rò rỉ thông tin mẫu thử ra khu công cộng hoặc chấm dứt hoạt động cơ sở, Bên A có quyền đình chỉ hạng mục và thu hồi toàn bộ hồ sơ nghiên cứu."
    ]
    for c in clauses:
        y = draw_wrapped(d, c, 92, y, W - 184, load_font(22), ink, 36) + 20

    d.text((92, 1180), "Ghi chú tay bên lề (BS. Phạm Đức Vĩnh — 07/2003):", font=load_font(20, True), fill=slate)
    draw_wrapped(d, "“Khoa Nội–Nhi đã có đủ thuốc quý IV. Không được để rò rỉ làm mất nguồn viện trợ.”", 92, 1216, W - 184, load_font(22), (32, 48, 86), 34)

    img.save(os.path.join(OUT_DIR, "Doc_Ch06_HD03_Contract.png"))


def make_xk12_transfer_slip():
    img = aged_paper(106, base_rgb=(235, 226, 204), dark_edge=32, grid=True)
    d = ImageDraw.Draw(img)
    ink = (28, 30, 34)
    red = (158, 32, 30)
    blue = (28, 48, 92)

    d.rectangle((56, 56, W - 56, H - 56), outline=red, width=4)
    d.text((92, 86), "LIÊN GIAO NHẬN KHO · LOC10  (VẬT CHỨNG PROP-XK12)", font=load_font(25, True), fill=red)
    d.text((92, 124), "Liên hồng lưu kho — đặt trong túi niêm phong trên bàn làm việc dở AN08 (LOC12)", font=load_font(19), fill=(86, 78, 66))
    d.line((92, 162, W - 92, 162), fill=ink, width=3)

    d.text((92, 198), "BIÊN BẢN BÀN GIAO & XUẤT NGĂN LẠNH — 02:50", font=load_font(31, True), fill=ink)
    d.text((92, 246), "Mốc bàn giao ghi trên liên: 02:50 ngày 18/11/2005  (Xe rời nhánh K-F lúc 02:56 · E09)", font=load_font(21, True), fill=red)

    # Split 2 boxes: C12 Alive transfer vs N-04 Substitute corpse
    d.rectangle((92, 306, W - 92, 620), fill=(242, 236, 220), outline=blue, width=3)
    d.text((118, 328), "PHẦN I — ĐIỀU CHUYỂN ĐỐI TƯỢNG CÒN SỐNG", font=load_font(24, True), fill=blue)
    y = 374
    y = draw_wrapped(d, "• Mã giường tại Khu C:   C12  (Họ tên: ĐỂ TRỐNG — Chưa xác định danh tính).", 118, y, W - 236, load_font(23, True), ink, 36) + 10
    y = draw_wrapped(d, "• Mã tiếp nhận tuyến ngoài:   S-12   (Bàn giao trong tình trạng CÒN SỐNG lúc 02:50; nơi nhận ghi trên liên: Cơ sở 02).", 118, y, W - 236, load_font(23), blue, 36) + 10
    draw_wrapped(d, "• Kỷ vật sót lại đáy hộp Giường 12: chỉ còn vết gỉ hình chiếc chìa khóa nhà đã mang theo người.", 118, y, W - 236, load_font(22), (76, 70, 62), 34)

    d.rectangle((92, 658, W - 92, 972), fill=(238, 226, 218), outline=red, width=3)
    d.text((118, 680), "PHẦN II — XUẤT NGĂN LẠNH NHÀ XÁC (MÃ N-04)", font=load_font(24, True), fill=red)
    y = 726
    y = draw_wrapped(d, "• Nguồn xuất:   Ngăn lạnh N-04 (LOC10) — Tử thi nam vô danh tiếp nhận lưu lạnh ngày 14/11/2005 (chết trước cháy).", 118, y, W - 236, load_font(23, True), ink, 36) + 10
    y = draw_wrapped(d, "• Mối nối chứng minh trực tiếp:   Mã N-04 trên liên này ↔ nhãn N-04 đính kèm mục #12 trên Biên bản tiếp nhận E04 (kèm E09 xác nhận chuyến xe).", 118, y, W - 236, load_font(22), red, 36) + 10
    draw_wrapped(d, "• Tổng 13 thi thể thu hồi = 12 người chết cháy (C01–C11 + Lan) + 01 thi thể vô danh N-04. Mã C12 KHÔNG nằm trong 13 người chết.", 118, y, W - 236, load_font(22, True), ink, 34)

    draw_stamp(d, 230, 1135, "02:50 · 18/11", "C12 → S-12", color=blue)
    draw_stamp(d, 770, 1135, "XUẤT NGĂN", "N-04 · 14/11", color=red)
    d.text((92, 1300), "CHỨNG CỨ VẬT LÝ LỚP R — TỰ ĐỘNG GỘP VÀO BỘ HỒ SƠ NỘP (END03 / END04).", font=load_font(20, True), fill=blue)

    img.save(os.path.join(OUT_DIR, "Doc_Ch08_XK12_TransferSlip.png"))


def make_post_suspension_notice():
    img = aged_paper(107, base_rgb=(220, 226, 230), dark_edge=22, cold=True)
    d = ImageDraw.Draw(img)
    ink = (22, 28, 34)
    slate = (42, 60, 78)
    red = (146, 36, 34)

    # DEC-V49-NARRATIVE-CANON-SYNC-01: Công văn cơ quan tiếp nhận hoàn toàn bình thường (KHÔNG in dấu FS24).
    # Dấu ba vòng khuyết FS24 chuyển sang tờ giấy riêng của đầu mối y tế liên kết từng theo dõi Minh.

    d.rectangle((54, 54, W - 54, H - 54), outline=slate, width=4)
    d.text((92, 86), "CƠ QUAN TIẾP NHẬN HỒ SƠ", font=load_font(24, True), fill=slate)
    d.text((92, 124), "Số 114/TB-ĐC · Ngày 18 tháng 11 năm 2013", font=load_font(20), fill=(76, 86, 96))
    d.line((92, 162, W - 92, 162), fill=slate, width=3)

    path = os.path.join(ROOT, "docs", "Core", "dialogue_silent_exploration_runtime.json")
    with open(path, encoding="utf-8-sig") as source:
        notice = next(row["runtimeCopy"] for row in json.load(source)["lines"] if row["id"] == "POST-D01")
    heading, body = notice.split("\n", 1)
    d.text((92, 240), heading, font=load_font(38, True), fill=ink)
    draw_wrapped(d, body, 92, 342, W - 184, load_font(28), ink, 49)
    draw_stamp(d, 760, 1080, "18/11/2013", "TIẾP NHẬN", color=red)

    img.save(os.path.join(OUT_DIR, "Doc_Post_SuspensionNotice.png"))


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    make_e01a_front()
    make_e01b_back()
    make_e06_paper_order()
    make_e10b_bay_manifest()
    make_hd03_contract()
    make_xk12_transfer_slip()
    make_post_suspension_notice()
    print("Generated 7 P3 high-res Vietnamese document PNGs in", OUT_DIR)


if __name__ == "__main__":
    main()
