"""Bake the Vietnamese wayfinding and equipment labels used by An Sinh's ward kit."""

from PIL import Image, ImageDraw, ImageFont

from bake_campus_v2_surfaces import ROOT, TEX_DIR, draw_centered


CREAM = (237, 231, 211)
BLUE = (30, 63, 92)
GREEN = (25, 93, 64)
RED = (128, 36, 34)
INK = (30, 42, 44)
TYPE = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"


def fnt(size, bold=True):
    name = "BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf"
    return ImageFont.truetype(str(TYPE / name), size)


def plaque(key, title, subtitle="", color=BLUE):
    width, height = 768, 240
    image = Image.new("RGB", (width, height), color)
    draw = ImageDraw.Draw(image)
    draw.rounded_rectangle((9, 9, width - 10, height - 10), 10, outline=CREAM, width=4)
    for x in (22, width - 22):
        for y in (22, height - 22):
            draw.ellipse((x - 3, y - 3, x + 3, y + 3), fill=(151, 150, 136))
    if subtitle:
        draw_centered(draw, (36, 30, width - 36, 136), title, fnt(53), CREAM)
        draw_centered(draw, (30, 145, width - 30, 217), subtitle, fnt(31, False), CREAM)
    else:
        draw_centered(draw, (36, 27, width - 36, height - 27), title, fnt(62), CREAM)
    image.save(TEX_DIR / f"Sign_AnSinh_{key}.png")


def directory():
    image = Image.new("RGB", (1024, 768), CREAM)
    draw = ImageDraw.Draw(image)
    draw.rectangle((10, 10, 1013, 757), outline=BLUE, width=7)
    draw.rectangle((20, 20, 1003, 137), fill=BLUE)
    draw_centered(draw, (30, 27, 995, 132), "CHỈ DẪN KHOA PHÒNG", fnt(62), CREAM)
    rows = [
        ("TRỆT", "CẤP CỨU · X-QUANG", "Mái đón xe · cánh Đông"),
        ("TRỆT", "NHÀ THUỐC · XÉT NGHIỆM", "Khu Khám bệnh · cánh Tây"),
        ("TẦNG 2", "KHU B · NỘI TRÚ", "Thang cáng · sảnh hành lang Tây"),
        ("TẦNG 3", "KHOA NGOẠI · PHÒNG MỔ", "Cánh Nội trú · khu kỹ thuật"),
    ]
    for index, (level, name, note) in enumerate(rows):
        y = 156 + 143 * index
        draw.rectangle((35, y + 9, 206, y + 110), fill=BLUE)
        draw_centered(draw, (44, y + 9, 197, y + 110), level, fnt(31), CREAM)
        draw.text((240, y + 6), name, font=fnt(45), fill=INK)
        draw.text((240, y + 72), note, font=fnt(32, False), fill=BLUE)
        draw.line((230, y + 125, 984, y + 125), fill=(155, 155, 137), width=2)
    image.save(TEX_DIR / "Sign_AnSinh_Floors.png")


if __name__ == "__main__":
    directory()
    plaque("PharmacyClosed", "QUẦY PHÁT THUỐC", "TẠM NGỪNG PHỤC VỤ")
    plaque("Lift", "THANG MÁY CÁNG", "TRỆT · TẦNG 2")
    plaque("LiftClosed", "NGỪNG SỬ DỤNG", "ĐÃ CẮT NGUỒN", RED)
    plaque("Emergency", "LỐI CÁNG CẤP CỨU", "TIẾP NHẬN XE CỨU THƯƠNG", RED)
    plaque("SideER", "LỐI PHỤ CẤP CỨU", "CÁNG ĐI MÁI ĐÓN XE", RED)
    plaque("Exit", "LỐI THOÁT  S1", "CẦU THANG · RA SÂN", GREEN)
    plaque("FireDoor", "CỬA NGĂN CHÁY", "ĐÓNG CỬA SAU KHI QUA", RED)
    plaque("FirePoint", "BÌNH CHỮA CHÁY", color=RED)
    plaque("WC", "VỆ SINH", "RỬA TAY SAU KHI SỬ DỤNG")
    plaque("Family", "ĐỒ NGƯỜI NHÀ", "ĐỂ GỌN TRONG Ô NÀY")
    for number in range(1, 5):
        plaque(f"Bed{number}", f"GIƯỜNG {number:02d}")
    plaque("Gas", "O₂     HÚT", color=GREEN)
