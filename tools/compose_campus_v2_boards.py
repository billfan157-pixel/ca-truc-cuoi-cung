#!/usr/bin/env python3
"""Project An Sinh — Campus V2.0 Comparison & Neutral-Light Evidence Board Composer.

Builds 6 high-resolution annotated multi-panel comparison boards (1920x1140) in
output/campus-v2/comparisons/ from captured R (2012), B (2005), and Neutral Architectural Light (N)
renders, plus optional Before (Pass 0) vs After (Campus V2.0) panels.
"""
from __future__ import annotations

import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent


def load_font(size: int, bold: bool = False):
    candidates = [
        "C:/Windows/Fonts/segoeuib.ttf" if bold else "C:/Windows/Fonts/segoeui.ttf",
        "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf",
    ]
    for p in candidates:
        if Path(p).exists():
            return ImageFont.truetype(p, size)
    return ImageFont.load_default()


def fit_crop(img: Image.Image, tw: int, th: int) -> Image.Image:
    sw, sh = img.size
    scale = max(tw / sw, th / sh)
    nw, nh = int(round(sw * scale)), int(round(sh * scale))
    r = img.resize((nw, nh), Image.Resampling.LANCZOS)
    x0 = (nw - tw) // 2
    y0 = (nh - th) // 2
    return r.crop((x0, y0, x0 + tw, y0 + th))


def make_grid_board(title: str, subtitle: str, panels: list[tuple[Path, str]], out_path: Path, cols: int = 3):
    rows = (len(panels) + cols - 1) // cols
    W = 1920
    header_h = 84
    pad = 14
    pw = (W - pad * (cols + 1)) // cols
    ph = int(round(pw * 9 / 16))
    cap_h = 34
    H = header_h + rows * (ph + cap_h + pad) + pad

    canvas = Image.new("RGB", (W, H), (16, 20, 22))
    draw = ImageDraw.Draw(canvas)
    f_title = load_font(26, bold=True)
    f_sub = load_font(15, bold=False)
    f_cap = load_font(15, bold=True)

    draw.rectangle([0, 0, W, header_h], fill=(22, 29, 32))
    draw.rectangle([0, header_h - 3, W, header_h], fill=(64, 152, 128))
    draw.text((22, 14), title, font=f_title, fill=(240, 246, 242))
    draw.text((22, 50), subtitle, font=f_sub, fill=(168, 192, 184))

    for idx, (img_path, label) in enumerate(panels):
        r = idx // cols
        c = idx % cols
        x0 = pad + c * (pw + pad)
        y0 = header_h + pad + r * (ph + cap_h + pad)
        draw.rectangle([x0 - 1, y0 - 1, x0 + pw + 1, y0 + ph + cap_h + 1], outline=(54, 68, 70), width=1)
        if img_path.exists():
            im = fit_crop(Image.open(img_path).convert("RGB"), pw, ph)
            canvas.paste(im, (x0, y0))
        else:
            draw.rectangle([x0, y0, x0 + pw, y0 + ph], fill=(42, 24, 24))
            draw.text((x0 + 16, y0 + ph // 2 - 10), f"MISSING: {img_path.name}", font=f_cap, fill=(240, 140, 140))
        draw.rectangle([x0, y0 + ph, x0 + pw, y0 + ph + cap_h], fill=(24, 30, 33))
        draw.text((x0 + 10, y0 + ph + 7), label, font=f_cap, fill=(228, 236, 232))

    out_path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(out_path, quality=94)
    print(f"  [BOARD] {out_path.name} ({W}x{H})")


def main():
    shots_dir = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "output" / "campus-v2" / "pass1" / "shots"
    out_dir = Path(sys.argv[2]) if len(sys.argv) > 2 else ROOT / "output" / "campus-v2" / "comparisons"
    before_dir = ROOT / "docs" / "campus" / "evidence"

    def s(name: str) -> Path:
        for ext in (".png", ".jpg"):
            p = shots_dir / f"{name}{ext}"
            if p.exists():
                return p
        return shots_dir / f"{name}.png"

    print(f"=== Composing Campus V2.0 Evidence Boards from {shots_dir} ===")

    make_grid_board(
        "BOARD 01 · TỔNG MẶT BẰNG & KIẾN TRÚC 6 KHỐI DƯỚI ÁNH SÁNG TRUNG TÍNH (NEUTRAL LIGHT N)",
        "Kiểm chứng trung thực quy hoạch, hình khối, tỷ lệ 6 khối K-A–K-F, 4 cổng & trạm tiện ích không phụ thuộc bóng tối/sương mù",
        [
            (s("V2-01-Aerial-SW-Overview-N"),      "01. Toàn cảnh Tây Nam (N) — K-B, K-A, K-D, Cổng 1-3"),
            (s("V2-02-Aerial-NE-Overview-N"),      "02. Toàn cảnh Đông Bắc (N) — K-C, K-F, Đài nước, Ống khói"),
            (s("V2-03-Aerial-SE-KD-KC-N"),         "03. Cụm Đông (N) — K-D Cấp cứu, K-C Nội trú, Sân sau"),
            (s("V2-04-LOC01-Front-Approach-N"),    "04. Mặt chính K-A 3 tầng 1987 (N) — kính trong & gạch thông gió"),
            (s("V2-06-KB-Plaza-UT04-Flag-N"),      "05. Sân K-B & UT-04 Quầy Nước sôi–Căng-tin, Cột cờ (N)"),
            (s("V2-09-KF-WaterTower-Chimney-N"),   "06. Khối K-F Hậu cần, Ống khói gạch 12.2m & Cổng G4 (N)"),
        ],
        out_dir / "BOARD_01_Campus_Aerial_Neutral.png",
        cols=3,
    )

    make_grid_board(
        "BOARD 02 · SO SÁNH ĐA LỚP THỰC TẠI (R 2012 HOANG PHẾ · B 2005 VẬN HÀNH · N TRUNG TÍNH)",
        "Đối chiếu trực tiếp độ nhất quán kiến trúc, ánh sáng, vật liệu PBR và công năng giữa 3 chế độ hiển thị",
        [
            (s("V2-01-Aerial-SW-Overview-R"),      "Toàn cảnh Tây Nam — Layer R (2012 mưa đêm)"),
            (s("V2-01-Aerial-SW-Overview-B"),      "Toàn cảnh Tây Nam — Layer B (2005 vận hành)"),
            (s("V2-01-Aerial-SW-Overview-N"),      "Toàn cảnh Tây Nam — Neutral Light (N)"),
            (s("V2-08-KD-Ambulance-Canopy-R"),     "Sảnh Cấp cứu K-D & Xe 115 — Layer R (2012)"),
            (s("V2-08-KD-Ambulance-Canopy-B"),     "Sảnh Cấp cứu K-D & Xe 115 — Layer B (2005)"),
            (s("V2-12-UT01-OxygenShed-RearCt-N"),  "UT-01 Trạm Oxy Y tế & Lan can sân sau hạ cốt (N)"),
        ],
        out_dir / "BOARD_02_RB_Neutral_Comparison.png",
        cols=3,
    )

    make_grid_board(
        "BOARD 03 · NỘI THẤT KHỐI K-B (KHÁM BỆNH – NHÀ THUỐC – XÉT NGHIỆM) & KHỐI K-D (CẤP CỨU – X-QUANG)",
        "Xóa bỏ hoàn toàn vỏ rỗng: nội thất y tế đúng công năng bệnh viện Việt Nam 1987–2012 dưới ánh sáng trung tính",
        [
            (s("V2-22-KB-1F-Waiting-Pharmacy-N"),  "K-B 1F: Sảnh chờ, Quầy tiếp đón & Nhà thuốc (N)"),
            (s("V2-23-KB-1F-Outpatient-Clinic-N"), "K-B 1F: Phòng khám ngoại trú — giường khám, bình phong (N)"),
            (s("V2-24-KB-1F-Clinical-Lab-N"),      "K-B 1F: Phòng Xét nghiệm — kính hiển vi, máy ly tâm (N)"),
            (s("V2-25-KD-Trauma-CrashCarts-N"),    "K-D 1F: Hồi sức Cấp cứu — 3 cáng, xe cấp cứu đỏ, đèn mổ (N)"),
            (s("V2-25-KD-Trauma-CrashCarts-B"),    "K-D 1F: Hồi sức Cấp cứu — Layer B (2005 vận hành)"),
            (s("V2-26-KD-XRay-Room-N"),            "K-D 1F: Phòng X-Quang 1998 — máy chụp, vách chì, đèn đọc phim (N)"),
        ],
        out_dir / "BOARD_03_KB_KD_Clinical_Interiors.png",
        cols=3,
    )

    make_grid_board(
        "BOARD 04 · NỘI THẤT KHỐI K-C (NỘI TRÚ 3 TẦNG), KHỐI K-E (HỘI TRƯỜNG GIAO BAN) & KHỐI K-F (HẬU CẦN)",
        "Hoàn thiện 100% buồng bệnh K-C, Hội trường giao ban K-E 2F, Lò hơi–Máy phát–Giặt là–Bếp ăn K-F",
        [
            (s("V2-11-KC-South-Balconies-N"),      "K-C Mặt Nam: 3 tầng ban công buồng bệnh kính trong (N)"),
            (s("V2-27-KC-2F-Ward-Interior-N"),     "K-C 2F: Buồng bệnh nội trú 4 giường & tủ đầu giường (N)"),
            (s("V2-28-KE-2F-Briefing-Hall-N"),     "K-E 2F: Hội trường Giao ban — bục phát biểu & 5 dãy ghế (N)"),
            (s("V2-29-KF-Boiler-Generator-N"),     "K-F 1F: Khu Lò hơi hơi nước & Máy phát dự phòng 150kVA (N)"),
            (s("V2-30-KF-Kitchen-Laundry-N"),      "K-F 1F: Khu Bếp ăn nồi nấu inox & Giặt là hấp sấy (N)"),
            (s("V2-15-KA-2F-Ward-P202-N"),         "K-A 2F: Buồng bệnh phụ trợ P.202 sau mặt kính Nam (N)"),
        ],
        out_dir / "BOARD_04_KC_KE_KF_Interiors.png",
        cols=3,
    )

    make_grid_board(
        "BOARD 05 · SỬA LỖI TẦNG TRÊN (S1/LOC05/LOC06/LOC07/LOC08) — XÓA HỐ ĐEN, XE LĂN THẬT, NỘI THẤT HÀNH CHÍNH",
        "Khắc phục triệt để void đen cầu thang S1, thay xe lăn thật AN05, sửa tay vịn LOC06 & bảng PZ04 chồng chéo",
        [
            (before_dir / "campus-upper-s1-loc05-R.jpg", "TRƯỚC (Pass 0): S1/LOC05 hở trần void đen & thiếu lan can"),
            (s("V2-16-S1-WestGallery-Balust-N"),         "SAU (V2.0 N): S1 West Gallery bọc trần, dầm bê tông & lan can"),
            (s("V2-17-LOC05-KhuB-Wheelchair-N"),         "SAU (V2.0 N): Xe lăn inox–simili thật AN05 tại LOC05 Khu B"),
            (s("V2-18-LOC05-LOC06-Boards-Rail-N"),       "SAU (V2.0 N): Tách rõ bảng PZ04 & BedStatusBoard (đọc được chữ)"),
            (s("V2-20-LOC07-Archive-Lectern-N"),         "SAU (V2.0 N): LOC07 Kho lưu trữ — bục đọc AN03 & radio Cycles"),
            (s("V2-21-LOC08-Director-Office-N"),         "SAU (V2.0 N): LOC08 Phòng Giám đốc — cửa gỗ lim, tủ kính, két sắt"),
        ],
        out_dir / "BOARD_05_Upper_Fixes_BeforeAfter.png",
        cols=3,
    )

    make_grid_board(
        "BOARD 06 · HẦM B1 (LOC09 KỸ THUẬT · LOC10 NHÀ XÁC · LOC11 CỬA G06 · HỐ BÊ TÔNG E05b)",
        "Cải tạo toàn diện hầm B1: tủ lạnh nhà xác 6 ngăn inox, bàn giải phẫu, dàn ống MEP, cửa kính lưới G06 & hố bê tông E05b",
        [
            (before_dir / "campus-b1-e05b-R.jpg",        "TRƯỚC (Pass 0): Hố E05b dùng gạch hoa nội thất & bậc hộp thô"),
            (s("V2-34-B1-E05b-Concrete-Pit-N"),          "SAU (V2.0 N): Hố bê tông E05b, cửa bịt gạch 2004 & cầu thang Cycles"),
            (s("V2-34-B1-E05b-Concrete-Pit-R"),          "SAU (V2.0 R): Hố E05b dưới ánh trăng, vết muội cháy & nước rò"),
            (s("V2-31-B1-LOC09-Tech-Pump-PZ07-N"),       "LOC09 Kỹ thuật (N): Dàn ống trần MEP, cụm bơm & bàn vẽ PZ07"),
            (s("V2-32-B1-LOC10-Morgue-Bank-N"),          "LOC10 Nhà xác (N): Tủ lạnh 6 ngăn inox, bàn giải phẫu & gạch men"),
            (s("V2-33-B1-LOC11-G06-GlazedDoor-N"),       "LOC11 → LOC12 G06 (N): Cửa an ninh thép kính lưới nhìn xuyên Khu C"),
        ],
        out_dir / "BOARD_06_B1_Morgue_E05b.png",
        cols=3,
    )
    print("=== All 6 Campus V2.0 Comparison Boards Generated ===")


if __name__ == "__main__":
    main()
