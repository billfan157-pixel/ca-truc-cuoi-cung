"""Generate AAA 5-bone Skinned Mesh AN01 Turning Page (CTCC_PROP_An01TurningPage.fbx) + 2-sided R/B textures + paper bump.

Upgrades from rigid flat board to a true 5-bone Blender 4.5 Armature SkinnedMesh so Unity can curl
the paper in a realistic physical S-curve with corner lead & air resistance flutter!

Usage:
  1) Generate crisp 1024x1024 Vietnamese hospital ledger textures (AR03 100% fictional An Sinh):
       python tools/blender_assets/loc02/build_an01_turning_page.py --textures-only
  2) Build & export 5-bone SkinnedMesh turning-page FBX + editable .blend in Blender 4.5 LTS:
       "C:\\Program Files\\Blender Foundation\\Blender 4.5\\blender.exe" --background --python tools/blender_assets/loc02/build_an01_turning_page.py
"""
from __future__ import annotations

import math
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
RES_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC"
FBX_DIR = ROOT / "Prototype" / "Assets" / "CTCC" / "Art" / "Meshes"
BLEND_DIR = ROOT / "ArtSource" / "Blender" / "LOC02"


def generate_textures() -> None:
    import numpy as np
    from PIL import Image, ImageDraw, ImageFilter, ImageFont

    RES_DIR.mkdir(parents=True, exist_ok=True)

    def font(sz: int, bold: bool = False, italic: bool = False, serif: bool = False):
        cands = []
        if serif:
            cands += ["timesbd.ttf" if bold else ("timesi.ttf" if italic else "times.ttf"), "georgia.ttf"]
        else:
            cands += ["arialbd.ttf" if bold else ("ariali.ttf" if italic else "arial.ttf"), "tahoma.ttf"]
        for c in cands:
            p = Path("C:/Windows/Fonts") / c
            if p.exists():
                try:
                    return ImageFont.truetype(str(p), sz)
                except OSError:
                    pass
        return ImageFont.load_default()

    def draw_red_stamp(canvas: Image.Image, cx: int, cy: int, radius: int, angle: float = -12.0) -> None:
        sz = radius * 3
        stamp = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
        sd = ImageDraw.Draw(stamp)
        c = sz // 2
        ink = (164, 34, 32, 206)
        sd.ellipse((c - radius, c - radius, c + radius, c + radius), outline=ink, width=5)
        sd.ellipse((c - radius + 8, c - radius + 8, c + radius - 8, c + radius - 8), outline=ink, width=2)
        f_sm = font(max(14, int(radius * 0.165)), bold=True)
        f_md = font(max(16, int(radius * 0.215)), bold=True)
        sd.text((c, c - int(radius * 0.44)), "BỆNH VIỆN AN SINH", fill=ink, font=f_sm, anchor="mm")
        sd.text((c, c), "BAN TRỰC NỘI TRÚ", fill=ink, font=f_md, anchor="mm")
        sd.text((c, c + int(radius * 0.43)), "CA ĐÊM · KHU A", fill=ink, font=f_sm, anchor="mm")
        stamp = stamp.rotate(angle, resample=Image.Resampling.BICUBIC, expand=False)
        canvas.alpha_composite(stamp, (cx - c, cy - c))

    def build_page(aged_r: bool) -> Image.Image:
        w, h = 1024, 1024
        # Warm natural cotton-rag paper tones (avoiding harsh cyan cast under night lighting!)
        base = (196, 184, 154, 255) if aged_r else (238, 231, 208, 255)
        img = Image.new("RGBA", (w, h), base)

        shade = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        sd = ImageDraw.Draw(shade)
        for x in range(0, 74):
            k = 1.0 - x / 74.0
            a = int((96 if aged_r else 62) * (k ** 1.75))
            sd.line([(x, 0), (x, h)], fill=(44, 34, 22, a))
        for x in range(w - 38, w):
            k = (x - (w - 38)) / 38.0
            a = int((58 if aged_r else 26) * (k ** 1.6))
            sd.line([(x, 0), (x, h)], fill=(78, 60, 38, a))
        img = Image.alpha_composite(img, shade)

        d = ImageDraw.Draw(img)
        line_col = (114, 118, 108, 170) if aged_r else (104, 128, 120, 192)
        head_col = (44, 46, 40, 220) if aged_r else (26, 52, 44, 244)
        ink_col = (38, 48, 72, 184) if aged_r else (24, 48, 104, 236)
        red_col = (150, 44, 38, 180) if aged_r else (172, 34, 32, 232)

        f_sub = font(22, bold=True)
        f_title = font(34, bold=True, serif=True)
        f_col = font(19, bold=True)
        f_hand = font(21, italic=True, serif=True)

        d.text((525, 62), "BỆNH VIỆN ĐA KHOA AN SINH · KHU A", fill=head_col, font=f_sub, anchor="mm")
        d.text((525, 108), "SỔ TRỰC CA ĐÊM", fill=head_col, font=f_title, anchor="mm")
        date_line = "Ghi nhận trông coi · 11 / 2012 (Lưu tại quầy)" if aged_r else "Ca đêm: 17 – 18 / 11 / 2005  ·  Quầy Tiếp nhận"
        d.text((525, 148), date_line, fill=red_col if not aged_r else head_col, font=f_col, anchor="mm")

        top_y, bot_y = 186, 946
        d.rectangle((86, top_y, 968, bot_y), outline=line_col, width=3)
        for cx in (202, 404, 786):
            d.line([(cx, top_y), (cx, bot_y)], fill=line_col, width=2)

        d.line([(86, top_y + 44), (968, top_y + 44)], fill=line_col, width=3)
        d.text((144, top_y + 22), "GIỜ", fill=head_col, font=f_col, anchor="mm")
        d.text((303, top_y + 22), "KHOA / PHÒNG", fill=head_col, font=f_col, anchor="mm")
        d.text((595, top_y + 22), "NỘI DUNG BÀN GIAO", fill=head_col, font=f_col, anchor="mm")
        d.text((877, top_y + 22), "TRỰC CA", fill=head_col, font=f_col, anchor="mm")

        rows = (
            [
                ("16/11", "Cổng phụ", "Kiểm kê đợt cuối trước bàn giao", "Bảy"),
                ("17/11", "Sảnh K-A", "Cắt điện tầng trên · Giữ đèn bàn", "Bảy"),
                ("—", "Phòng 101", "Đã khóa sổ nội trú từ 2006", "—"),
                ("—", "Khuôn viên", "Lịch bàn giao mặt bằng 18/11/2012", "—"),
            ]
            if aged_r
            else [
                ("22:00", "Sảnh Tiếp nhận", "Nhận ca đêm · Bật đèn hành lang", "T. N. Lan"),
                ("22:20", "Hành lang trệt", "Kiểm tra cửa sảnh và bảng trực", "T. N. Lan"),
                ("22:45", "Phòng 101", "Đã treo phiếu bàn giao tại bảng kẹp", "T. N. Lan"),
                ("23:00", "Cấp cứu", "Cửa tạm đóng · Chờ bàn giao ca", "Trực K-A"),
            ]
        )

        row_h = 56
        for r in range(12):
            ry = top_y + 44 + (r + 1) * row_h
            if ry < bot_y:
                d.line([(86, ry), (968, ry)], fill=line_col, width=1)
            if r < len(rows):
                tm, dept, note, sign = rows[r]
                yc = top_y + 44 + r * row_h + 28
                d.text((144, yc), tm, fill=ink_col, font=f_hand, anchor="mm")
                d.text((216, yc), dept, fill=ink_col, font=f_hand, anchor="lm")
                d.text((418, yc), note, fill=ink_col, font=f_hand, anchor="lm")
                d.text((877, yc), sign, fill=ink_col, font=f_hand, anchor="mm")

        # Authentic Vietnamese red rubber hospital stamp catching warm grazing light!
        draw_red_stamp(img, 760 if not aged_r else 720, 742 if not aged_r else 715, 92, angle=-14.0 if not aged_r else 9.0)

        # Organic paper tooth speckles & foxing patina
        rng = random.Random(2012 if aged_r else 2005)
        overlay = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        od = ImageDraw.Draw(overlay)
        for _ in range(2800 if aged_r else 1100):
            x = rng.randint(0, w - 1)
            y = rng.randint(0, h - 1)
            rad = rng.randint(1, 3 if aged_r else 2)
            tone = rng.randint(85, 148)
            al = rng.randint(12, 34 if aged_r else 16)
            od.ellipse((x - rad, y - rad, x + rad, y + rad), fill=(tone, int(tone * 0.9), int(tone * 0.72), al))
        if aged_r:
            for _ in range(20):
                x = rng.randint(60, w - 40)
                y = rng.randint(40, h - 40)
                rx, ry = rng.randint(28, 120), rng.randint(24, 95)
                od.ellipse((x - rx, y - ry, x + rx, y + ry), fill=(104, 80, 46, rng.randint(18, 40)))
            overlay = overlay.filter(ImageFilter.GaussianBlur(radius=7))
        img = Image.alpha_composite(img, overlay)
        return img.convert("RGB")

    # Bake fine smooth 1024x1024 laid-cotton archival paper normal map (zero burlap/cardboard pebble grain!)
    rng = np.random.default_rng(707)
    sz = 1024
    fine = rng.normal(0.0, 1.0, (sz, sz)).astype(np.float32)
    med = np.asarray(
        Image.fromarray(np.clip((rng.normal(0.0, 1.0, (256, 256)) * 0.18 + 0.5) * 255, 0, 255).astype(np.uint8), mode="L")
        .resize((sz, sz), Image.Resampling.BICUBIC)
        .filter(ImageFilter.GaussianBlur(radius=2.2)),
        dtype=np.float32,
    ) / 255.0 - 0.5
    yy, xx = np.mgrid[:sz, :sz].astype(np.float32) / float(sz)
    laid_lines = np.sin(yy * math.pi * 2.0 * 140.0) * 0.022 + np.sin(xx * math.pi * 2.0 * 28.0) * 0.010
    gutter_fold = -0.09 * np.exp(-((xx / 0.085) ** 2))
    hmap = fine * 0.016 + med * 0.048 + laid_lines + gutter_fold
    hmap = np.asarray(
        Image.fromarray(np.clip((hmap * 0.45 + 0.5) * 255, 0, 255).astype(np.uint8), mode="L")
        .filter(ImageFilter.GaussianBlur(radius=1.15)),
        dtype=np.float32,
    ) / 255.0
    gx = (np.roll(hmap, -1, axis=1) - np.roll(hmap, 1, axis=1)) * 0.14
    gy = (np.roll(hmap, -1, axis=0) - np.roll(hmap, 1, axis=0)) * 0.14
    nz = np.sqrt(np.clip(1.0 - gx * gx - gy * gy, 0.65, 1.0))
    nrm = np.stack([(-gx * 0.5 + 0.5), (-gy * 0.5 + 0.5), (nz * 0.5 + 0.5)], axis=-1)
    nrm_path = RES_DIR / "AN01_TurnPage_Normal.png"
    Image.fromarray(np.clip(nrm * 255, 0, 255).astype(np.uint8), mode="RGB").save(nrm_path, optimize=True)

    r_path = RES_DIR / "AN01_TurnPage_R.png"
    b_path = RES_DIR / "AN01_TurnPage_B.png"
    build_page(aged_r=True).save(r_path, optimize=True)
    build_page(aged_r=False).save(b_path, optimize=True)
    print(f"Generated textures: {r_path.name}, {b_path.name}, {nrm_path.name}")


def build_blender_skinned_page() -> None:
    import bmesh
    import bpy

    bpy.ops.wm.read_factory_settings(use_empty=True)

    # Material slots: slot 0 = Front (2012 R aged top face), slot 1 = Back (2005 B clean underside face)
    mat_front = bpy.data.materials.new("AN01_TurnPage_R")
    mat_front.use_nodes = True
    mat_back = bpy.data.materials.new("AN01_TurnPage_B")
    mat_back.use_nodes = True

    # Build 5-bone chain along +X from spine (x=0.002) to outer edge (x=0.232)
    arm_data = bpy.data.armatures.new("AN01_PageArmature")
    arm_obj = bpy.data.objects.new("AN01_PageArmature", arm_data)
    bpy.context.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    pw = 0.230
    ph = 0.336
    num_bones = 5
    bone_names = [f"PageBone_{i}" for i in range(num_bones)]
    bone_centers_u = [i / float(num_bones) for i in range(num_bones)]
    prev_bone = None
    for i in range(num_bones):
        eb = arm_data.edit_bones.new(bone_names[i])
        x0 = 0.002 + (i / float(num_bones)) * pw
        x1 = 0.002 + ((i + 1) / float(num_bones)) * pw
        eb.head = (x0, 0.0, 0.0)
        eb.tail = (x1, 0.0, 0.0)
        eb.roll = 0.0
        if prev_bone is not None:
            eb.parent = prev_bone
            eb.use_connect = True
        prev_bone = eb

    bpy.ops.object.mode_set(mode="OBJECT")

    mesh = bpy.data.meshes.new("AN01_TurningPage_Mesh")
    obj = bpy.data.objects.new("AN01_TurningPage", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat_front)
    obj.data.materials.append(mat_back)

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    nx, ny = 24, 12
    thickness = 0.0008

    def page_pt(u: float, v: float, z_off: float):
        x = 0.002 + u * pw
        y = (v - 0.5) * ph
        # Subtle resting open-book arch (real S-curve bend is driven dynamically by the 5 bones in Unity!)
        arch = 0.009 * math.sin(u * math.pi) + 0.003 * (1.0 - math.exp(-u * 6.5))
        curl = 0.0030 * (u ** 2.2) * ((1.0 - v) ** 2.0)
        return (x, y, arch + curl + z_off)

    top_verts = [[bm.verts.new(page_pt(i / nx, j / ny, thickness * 0.5)) for j in range(ny + 1)] for i in range(nx + 1)]
    bot_verts = [[bm.verts.new(page_pt(i / nx, j / ny, -thickness * 0.5)) for j in range(ny + 1)] for i in range(nx + 1)]
    bm.verts.ensure_lookup_table()

    for i in range(nx):
        for j in range(ny):
            u0, u1 = i / nx, (i + 1) / nx
            v0, v1 = j / ny, (j + 1) / ny

            f_top = bm.faces.new((top_verts[i][j], top_verts[i + 1][j], top_verts[i + 1][j + 1], top_verts[i][j + 1]))
            f_top.material_index = 0
            f_top.smooth = True
            for loop, uv in zip(f_top.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
                loop[uv_layer].uv = uv

            f_bot = bm.faces.new((bot_verts[i][j], bot_verts[i][j + 1], bot_verts[i + 1][j + 1], bot_verts[i + 1][j]))
            f_bot.material_index = 1
            f_bot.smooth = True
            for loop, uv in zip(f_bot.loops, ((1.0 - u0, v0), (1.0 - u0, v1), (1.0 - u1, v1), (1.0 - u1, v0))):
                loop[uv_layer].uv = uv

    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()

    # Bind mesh to 5-bone armature with smooth overlapping C1 skin weights along U (plus slight bottom-corner lead!)
    vgroups = [obj.vertex_groups.new(name=bn) for bn in bone_names]
    for v in mesh.vertices:
        u = max(0.0, min(1.0, (v.co.x - 0.002) / pw))
        v_coord = max(0.0, min(1.0, (v.co.y / ph) + 0.5))
        # Subtle diagonal corner lead (bottom edge v=0 bends ~6% earlier than top edge v=1 like natural paper lift!)
        u_eff = max(0.0, min(1.0, u + (1.0 - v_coord) * 0.06 * u))
        pos_b = u_eff * (num_bones - 1)
        weights = []
        for bi in range(num_bones):
            dist = abs(pos_b - bi)
            # Smooth cubic kernel spanning +/- 1.35 bones so bends have zero polygonal creases!
            w = max(0.0, 1.0 - (dist / 1.35))
            w = w * w * (3.0 - 2.0 * w)
            weights.append(w)
        total = sum(weights)
        if total <= 1e-6:
            weights[0] = 1.0
            total = 1.0
        for bi, w in enumerate(weights):
            if w > 0.002:
                vgroups[bi].add([v.index], w / total, "REPLACE")

    obj.parent = arm_obj
    mod = obj.modifiers.new(name="Armature", type="ARMATURE")
    mod.object = arm_obj

    BLEND_DIR.mkdir(parents=True, exist_ok=True)
    FBX_DIR.mkdir(parents=True, exist_ok=True)
    blend_path = BLEND_DIR / "CTCC_PROP_An01TurningPage.blend"
    fbx_path = FBX_DIR / "CTCC_PROP_An01TurningPage.fbx"

    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path))
    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        object_types={"ARMATURE", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_tspace=True,
        add_leaf_bones=False,
        bake_anim=False,
    )
    print(f"Exported 5-bone SkinnedMesh {fbx_path} ({len(mesh.polygons)} tris, {num_bones} bones) and {blend_path}")


if __name__ == "__main__":
    if "--textures-only" in sys.argv:
        generate_textures()
    else:
        try:
            import bpy  # noqa: F401
            build_blender_skinned_page()
        except ImportError:
            generate_textures()
