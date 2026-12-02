"""CTCC Chapter 1 AAA Horror Detail & Scenery Generator.

Generates 100% original procedural PBR textures, decals, and fictional Vietnamese
storefront signboards into Prototype/Assets/CTCC/Art/Textures/ (100% AR03 clean):

1. Sign_Shop_1..8.png (1024x256) — 8 unique weathered 1990s/2000s Vietnamese provincial
   nocturnal storefront boards eliminating shophouse cloning across South Avenue (C06).
2. CH01_WetEntryTracks.png + _Normal (1024x1024 RGBA) — tracked-in monsoon bootprints,
   umbrella drip sheen & wet grit inside LOC02 lobby threshold (D04).
3. CH01_RustBracketDrip.png + _Normal (1024x1024 RGBA) — iron-oxide rainwater/condensation
   rust streaks beneath conduits, junction boxes, outlets & door brackets (C15/C17/D03).
4. CH01_CeilingLeakStain.png + _Normal (1024x1024 RGBA) — humid monsoon roof-leak plaster
   bloom & damp blister stain for Room 101, HALL & STAFF walls.
5. CH01_GateDrainGrate_{Color,Normal,Mask}.png (1024x512) — cast-iron slotted drainage
   channel bridging the z=-20.0 asphalt-to-courtyard seam cleanly (D01).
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
FONTS = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"


def _font(size: int, bold: bool = True) -> ImageFont.FreeTypeFont:
    path = FONTS / ("BeVietnamPro-SemiBold.ttf" if bold else "BeVietnamPro-Regular.ttf")
    return ImageFont.truetype(str(path), size)


def build_unique_storefront_signs():
    """8 authentic fictional provincial Vietnamese shop signboards (eliminating clone repetition in C06)."""
    specs = [
        ("Sign_Shop_1", "#1d3554", "#e8e3cf", "#d6cfba", "PHOTOCOPY · IN ẤN HỒNG HÀ",
         "ĐÁNH MÁY · ĐÓNG SÁCH · HỒ SƠ BỆNH ÁN · MỞ CỬA 06:30", None),
        ("Sign_Shop_2", "#59432b", "#f0e7cf", "#d7c7a5", "GIẶT LÀ · CHĂN GA CÔ LANH",
         "GIẶT ỦI LẤY NGAY · CHĂN MÀN · ĐỒ DÙNG BỆNH NHÂN", None),
        ("Sign_Shop_3", "#234a36", "#ece9d8", "#c4d9c9", "TẠP HÓA · SỮA HỘP THANH MAI",
         "NƯỚC SUỐI · KHĂN MẶT · ĐỒ DÙNG SINH HOẠT · PHÍCH NƯỚC", None),
        ("Sign_Shop_4", "#28364a", "#eadcb4", "#c5be9f", "HIỆU KÍNH · SỬA ĐỒNG HỒ BÌNH AN",
         "ĐO MẮT · THAY PIN · SỬA CHỮA ĐỒNG HỒ ĐEO TAY & TREO TƯỜNG", None),
        ("Sign_Shop_5", "#6e251e", "#f4e6c4", "#e3c59e", "PHỞ ĐÊM · TRÀ ĐÁ HẢI VÂN",
         "PHỞ BÒ · HỦ TIẾU · NƯỚC SÔI · BÁN TỪ 17:00 ĐẾN 02:00", None),
        ("Sign_Shop_6", "#194c48", "#eff0e6", "#bedad4", "VẬT TƯ Y TẾ · BÔNG BĂNG AN PHÚ",
         "MÁY ĐO HUYẾT ÁP · NẠNG GỖ · KHẨU TRANG · DỤNG CỤ Y KHOA", "cross"),
        ("Sign_Shop_7", "#4d231a", "#efd99c", "#d6ba7c", "NHÀ THUỐC ĐÔNG Y PHÚC THỌ",
         "BẮT MẠCH · KÊ ĐƠN · SẮC THUỐC BẮC · GIA TRUYỀN 3 ĐỜI", None),
        ("Sign_Shop_8", "#243b42", "#e8dfc2", "#b8c9c7", "NHÀ NGHỈ BÌNH DÂN · GIỮ XE 24/24",
         "PHÒNG SẠCH SẼ · CÓ NƯỚC NÓNG · GỬI XE MÁY QUA ĐÊM", None),
    ]
    w, h = 1024, 256
    for idx, (name, bg, fg, sub, title, subtitle, badge) in enumerate(specs, start=1):
        img = Image.new("RGB", (w, h), bg)
        d = ImageDraw.Draw(img)
        # Double painted enamel border
        d.rectangle((8, 8, w - 9, h - 9), outline=fg, width=5)
        d.rectangle((18, 18, w - 19, h - 19), outline=sub, width=2)

        tx = w // 2
        if badge == "cross":
            d.rectangle((36, 46, 152, 162), fill="#ece9da")
            d.rectangle((78, 62, 110, 146), fill="#1b7444")
            d.rectangle((52, 88, 136, 120), fill="#1b7444")
            tx = 570

        d.text((tx, 96), title, font=_font(44, True), fill=fg, anchor="mm")
        d.text((tx, 178), subtitle, font=_font(23, False), fill=sub, anchor="mm")

        # Weathering: monsoon vertical rain streaks + corner rust bolts + slight fade
        arr = np.asarray(img, dtype=np.float32) / 255.0
        yy, xx = np.mgrid[:h, :w]
        rng = Random(9600 + idx * 31)
        streak = BS.fbm_aniso(1024, [48, 96], [6, 12], seed=9610 + idx)[:h, :w]
        # Top-down rain grime wash
        top_wash = np.exp(-(yy / float(h)) * 3.8) * np.clip((streak - 0.35) * 2.2, 0.0, 1.0)
        arr *= (1.0 - top_wash[..., None] * 0.42)
        # Subtle paint aging & dark bolt rust halos near 4 corners
        for bx, by in ((28, 28), (w - 28, 28), (28, h - 28), (w - 28, h - 28)):
            r2 = ((xx - bx) / 26.0) ** 2 + ((yy - by) / 36.0) ** 2
            rust = np.exp(-r2 * 1.4) * 0.65
            arr = arr * (1.0 - rust[..., None]) + np.array([0.22, 0.11, 0.06]) * rust[..., None]
        # Overall aged provincial night-dimmed saturation so signs blend naturally into street fog
        arr = np.clip(arr * rng.uniform(0.84, 0.94), 0.0, 1.0)
        out = Image.fromarray((arr * 255).astype(np.uint8))
        out = BS.add_paper_grain(out, seed=9650 + idx, foxing=0.52)
        out.save(DEST / f"{name}.png", optimize=True)
    print("[CH01 DETAIL] Generated 8 unique Vietnamese storefront signs (Sign_Shop_1..8)")


def build_wet_entry_tracks_decal():
    """1024x1024 RGBA wet doorway bootprints, damp mud-grit arc & umbrella drip puddles inside LOC02 ENTRY."""
    sz = 1024
    yy, xx = np.mgrid[:sz, :sz]
    u = xx / float(sz)
    v = yy / float(sz)
    edge = np.clip(np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v)) * 14.0, 0.0, 1.0)

    n1 = BS.fbm(sz, [4, 8, 16, 32], seed=9701)
    n2 = BS.fbm(sz, [24, 48, 96, 192], seed=9702)

    # Organic fan of tracked-in rainwater spreading inward from doorway sill (bottom v=1 -> top v=0)
    dx = (u - 0.5) * 2.0
    dy = (v - 0.65) * 1.7
    fan = np.clip(1.0 - (dx * dx * 1.15 + dy * dy * 1.05), 0.0, 1.0) ** 1.35
    damp_pool = np.clip((fan * (0.52 + 0.48 * n1) - 0.18) * 2.6, 0.0, 0.72)

    # Crisp wet shoe sole prints walking from door toward reception counter!
    prints = Image.new("L", (sz, sz), 0)
    dp = ImageDraw.Draw(prints)
    steps = [
        (465, 835, -8, 1.00), (558, 705, -14, 0.92),
        (442, 570, -18, 0.80), (528, 435, -22, 0.68),
        (410, 305, -26, 0.52), (486, 185, -30, 0.36),
        (332, 765, 6, 0.55),  (635, 790, -4, 0.48),  # faint older side scuffs
    ]
    for cx, cy, ang_deg, strength in steps:
        sole = Image.new("L", (140, 220), 0)
        ds = ImageDraw.Draw(sole)
        # Heel pad + forefoot sole with rubber tread ribs
        ds.rounded_rectangle((42, 148, 98, 202), 16, fill=int(210 * strength))
        ds.ellipse((34, 18, 106, 132), fill=int(225 * strength))
        for ry in range(34, 122, 16):
            ds.line((38, ry, 102, ry), fill=int(95 * strength), width=4)
        sole = sole.rotate(ang_deg, expand=True, resample=Image.BICUBIC)
        prints.paste(sole, (cx - sole.width // 2, cy - sole.height // 2), sole)
    # Add 20 small raindrop splash beads near doorway
    rng = Random(9709)
    for _ in range(38):
        px = rng.randint(200, 824)
        py = rng.randint(520, 910)
        rr = rng.randint(4, 14)
        dp.ellipse((px - rr, py - rr, px + rr, py + rr), fill=rng.randint(90, 185))
    prints_arr = np.asarray(prints.filter(ImageFilter.GaussianBlur(1.8)), dtype=np.float32) / 255.0

    alpha = np.clip(np.maximum(damp_pool * 0.68, prints_arr * 0.88) * edge, 0.0, 0.88)
    col = np.full((sz, sz, 3), (0.09, 0.115, 0.125), dtype=np.float32) + BS.center(n2)[..., None] * 0.03
    col = col * (1.0 - prints_arr[..., None] * 0.30)

    rgba = np.zeros((sz, sz, 4), dtype=np.uint8)
    rgba[..., :3] = np.clip(col * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(DEST / "CH01_WetEntryTracks.png", optimize=True)
    BS.save("CH01_WetEntryTracks_Normal", BS.normal_from_height(alpha * 0.45 + prints_arr * 0.35, 3.2))
    print("[CH01 DETAIL] Generated CH01_WetEntryTracks RGBA decal + Normal")


def build_rust_drip_and_ceiling_leak_decals():
    """1024x1024 RGBA iron-oxide vertical wall rust drips + tropical ceiling/wall water seepage ring."""
    sz = 1024
    yy, xx = np.mgrid[:sz, :sz]
    u = xx / float(sz)
    v = yy / float(sz)
    edge = np.clip(np.minimum(np.minimum(u, 1.0 - u), np.minimum(v, 1.0 - v)) * 14.0, 0.0, 1.0)

    # 1. CH01_RustBracketDrip (vertical oxide runs beneath metal conduit straps, hinges, outlets!)
    streak = BS.fbm_aniso(sz, [36, 72, 144], [4, 8, 16], seed=9720)
    fine = BS.fbm(sz, [32, 64, 128], seed=9721)
    # 3 natural gravity plumes wider near top anchor (v=0.08), tapering downward
    plumes = (
        np.exp(-((u - 0.50) / (0.14 - 0.05 * v)) ** 2) * np.exp(-np.maximum(0.0, v - 0.08) * 1.9)
        + 0.72 * np.exp(-((u - 0.34) / 0.08) ** 2) * np.exp(-np.maximum(0.0, v - 0.14) * 2.4)
        + 0.65 * np.exp(-((u - 0.67) / 0.07) ** 2) * np.exp(-np.maximum(0.0, v - 0.12) * 2.6)
    )
    top_fade = np.clip((v - 0.04) / 0.08, 0.0, 1.0)
    rust_a = np.clip((plumes * (0.45 + 0.75 * streak) - 0.16) * 2.4 * top_fade * edge, 0.0, 0.88)
    rust_core = np.clip(rust_a * 1.35 - 0.25, 0.0, 1.0)
    rust_dark = np.array([0.24, 0.11, 0.06], dtype=np.float32)
    rust_ochre = np.array([0.42, 0.20, 0.09], dtype=np.float32)
    rcol = rust_ochre * (1.0 - rust_core[..., None]) + rust_dark * rust_core[..., None] + BS.center(fine)[..., None] * 0.03
    rgba = np.zeros((sz, sz, 4), dtype=np.uint8)
    rgba[..., :3] = np.clip(rcol * 255.0, 0, 255).astype(np.uint8)
    rgba[..., 3] = np.clip(rust_a * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(rgba, mode="RGBA").save(DEST / "CH01_RustBracketDrip.png", optimize=True)
    BS.save("CH01_RustBracketDrip_Normal", BS.normal_from_height(rust_a * (0.5 + 0.5 * fine), 3.6))

    # 2. CH01_CeilingLeakStain (mineral tide-ring seepage stain with humid dark center!)
    dx = (u - 0.5) * 2.0
    dy = (v - 0.5) * 2.0
    n_mac = BS.fbm(sz, [4, 8, 16, 32], seed=9730)
    n_fin = BS.fbm(sz, [32, 64, 128, 256], seed=9731)
    r = np.sqrt(dx * dx * 1.08 + dy * dy * 0.94) + (n_mac - 0.5) * 0.42
    inner = np.clip((0.76 - r) * 3.2, 0.0, 1.0)
    tide_ring = np.exp(-((r - 0.66) / 0.085) ** 2) * (0.55 + 0.45 * n_fin)
    leak_a = np.clip((inner * 0.55 + tide_ring * 0.85) * edge, 0.0, 0.86)
    center_col = np.array([0.19, 0.22, 0.18], dtype=np.float32)
    ring_col = np.array([0.33, 0.25, 0.15], dtype=np.float32)
    lcol = center_col * (1.0 - tide_ring[..., None]) + ring_col * tide_ring[..., None] + BS.center(n_fin)[..., None] * 0.03
    l_rgba = np.zeros((sz, sz, 4), dtype=np.uint8)
    l_rgba[..., :3] = np.clip(lcol * 255.0, 0, 255).astype(np.uint8)
    l_rgba[..., 3] = np.clip(leak_a * 255.0, 0, 255).astype(np.uint8)
    Image.fromarray(l_rgba, mode="RGBA").save(DEST / "CH01_CeilingLeakStain.png", optimize=True)
    BS.save("CH01_CeilingLeakStain_Normal", BS.normal_from_height(inner * 0.35 - tide_ring * 0.45 + n_fin * 0.18, 4.0))
    print("[CH01 DETAIL] Generated CH01_RustBracketDrip & CH01_CeilingLeakStain RGBA decals + Normals")


def build_gate_drain_grate_pbr():
    """1024x1024 PBR cast-iron slotted storm-channel drainage grate bridging the z=-20.0 gate seam cleanly!"""
    sz = 1024
    yy, xx = np.mgrid[:sz, :sz]
    u = xx / float(sz)
    v = yy / float(sz)
    fine = BS.fbm(sz, [24, 48, 96, 192], seed=9740)
    macro = BS.fbm(sz, [4, 8, 16], seed=9741)

    # Outer beveled stone/concrete curb cheeks (top & bottom 14%) + central iron slotted trench
    in_iron = (v > 0.15) & (v < 0.85)
    # 22 crisp cross-slotted cast-iron bars with center spine
    slot_x = ((u * 22.0) % 1.0)
    in_slot_x = (slot_x > 0.22) & (slot_x < 0.78)
    in_slot_y = ((v > 0.22) & (v < 0.46)) | ((v > 0.54) & (v < 0.78))
    slot = (in_iron & in_slot_x & in_slot_y).astype(np.float32)
    slot_soft = np.asarray(Image.fromarray(np.uint8(slot * 255)).filter(ImageFilter.GaussianBlur(1.5)), dtype=np.float32) / 255.0

    # Concrete curb vs wet cast iron vs dark recessed wet channel
    iron_mask = in_iron.astype(np.float32) * (1.0 - slot_soft)
    conc_mask = 1.0 - in_iron.astype(np.float32)
    rust = np.clip((macro * 0.6 + fine * 0.4 - 0.50) * 3.0, 0.0, 1.0) * iron_mask

    conc_col = np.full((sz, sz, 3), (0.24, 0.26, 0.25), dtype=np.float32) + BS.center(fine)[..., None] * 0.05
    iron_col = np.full((sz, sz, 3), (0.14, 0.155, 0.16), dtype=np.float32) + BS.center(fine)[..., None] * 0.03
    iron_col = iron_col * (1.0 - rust[..., None] * 0.65) + np.array([0.28, 0.14, 0.08]) * (rust[..., None] * 0.65)
    void_col = np.full((sz, sz, 3), (0.025, 0.032, 0.036), dtype=np.float32)

    col = conc_col * conc_mask[..., None] + iron_col * iron_mask[..., None] + void_col * slot_soft[..., None]
    h = 0.72 * conc_mask + 0.68 * iron_mask + 0.05 * slot_soft + BS.center(fine) * 0.08
    norm = BS.normal_from_height(h, 6.5)
    ao = np.clip(0.92 - slot_soft * 0.82 - (1.0 - np.abs(v - 0.15) * 30.0).clip(0, 1) * 0.25, 0.10, 1.0)
    smooth = np.clip(0.32 * conc_mask + (0.64 - rust * 0.34) * iron_mask + 0.88 * slot_soft, 0.12, 0.90)
    metal = np.clip(0.72 * iron_mask * (1.0 - rust * 0.65), 0.0, 0.80)
    BS.map_set("CH01_GateDrainGrate", col, norm, smooth, ao, metal=metal)
    print("[CH01 DETAIL] Generated 1024x1024 CH01_GateDrainGrate PBR set")


def main() -> None:
    DEST.mkdir(parents=True, exist_ok=True)
    build_unique_storefront_signs()
    build_wet_entry_tracks_decal()
    build_rust_drip_and_ceiling_leak_decals()
    build_gate_drain_grate_pbr()
    print("[CH01 HORROR DETAIL ASSETS COMPLETE]")


if __name__ == "__main__":
    main()
