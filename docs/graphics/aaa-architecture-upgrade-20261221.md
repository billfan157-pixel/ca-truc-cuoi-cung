# Hồ sơ Kỹ thuật · Nâng cấp Kiến trúc Bệnh viện An Sinh chuẩn AAA Horror (`DEC-WORLD-17` / `TASK030-V`)

> **Nguồn chân lý sở hữu:** [Core 03 — Kiến trúc Quần thể](../Core/03_World_Architecture_Bible.docx) · [Core 05 — Mỹ thuật & Bề mặt](../Core/05_Art_Audio_Bible.docx) · [Core 06 — Kỹ thuật URP](../Core/06_Technical_Design_Document.docx) · [Core 07 — Dữ liệu & QA `WORLD-ARCH-AAA-Q01..Q04`](../Core/07_Production_Database.xlsx) · [Số đo JSON](aaa-arch-20261221.json).  
> Tài liệu này chỉ tổng hợp phạm vi kỹ thuật, đối chiếu thị giác và bằng chứng kiểm chứng build Windows x64 — không lặp đặc tả canon/gameplay/thoại.

---

## 1. Các điểm yếu gốc đã xử lý dứt điểm

| Điểm yếu hiện trạng trước `DEC-WORLD-17` | Giải pháp kỹ thuật đã triển khai & xác minh |
| --- | --- |
| **Cận cảnh `HALL` Lớp R:** vết ố bầu dục phẳng, độ phân giải thấp, cắt xuyên gờ chỉ dado và đường nối tấm tường; tay vịn dạng hộp đơn sắc | Nâng toàn bộ 11 họ decal DBuffer lên **`2048²`**, dựng lại `PaintLoss`/`PlasterPeel` theo cấu trúc **5 lớp bong tróc lộ gạch nung**, thêm mặt nạ tránh rãnh dado (`storeyY = 1,152 m`) + parallax chiều sâu trong `LayeredWear.shader`, nâng vị trí `PaintLoss_Corridor` lên `Y = 1,82 m`, thay mảng dán phẳng bằng cụm **sứt vữa lộ gạch 3D hữu cơ** (`PlasterSpallBrick3D_A/B`) và **nứt lún chữ V 3D** (`WallCrack3D_Vertical`) vuốt mép chìm vào tường; bỏ lớp ốp hộp chồng lên `CTCC_ENV_HandrailBay` và hiệu chỉnh roughness tay vịn gỗ mờ tự nhiên. |
| **Cận cảnh `HALL` Lớp B:** tường kem phẳng một màu, nẹp xám dọc nổi lỗi trên tường, khung cửa gỗ bóng kiểu nhựa | Bổ sung nhiễu vữa vôi trát tay đa tần + biến thiên ấm/ô-liu + AO tiếp xúc sàn/dado/trần trong `HospitalSurfacePass.hlsl`; xóa dứt điểm 2 nẹp dọc lỗi tại góc cửa `P.101`; kẹp độ bóng điện môi gỗ (`≤ 0,40 B / ≤ 0,26 R`) trên shader và 14 atlas kiến trúc (giữ nguyên kim loại và kênh chiều cao B chính xác từng bit). |
| **Khối chính K-A Tầng 1 (`mainblock-ka-1f-clinical-rbn.jpg`):** phòng rộng trống, sàn gạch bóng lặp đều, tường trần đơn sắc, thiếu đồ trung tâm | Nâng `LabCeramicTileB/R` lên **`2048²`** có độ vênh từng viên gạch, sứt góc, ron mốc và roughness lâm sàng bán mờ; bố trí hệ **đảo thiết bị trung tâm & đạo cụ dẫn chuyện** cho `KA-108E1` (đảo hấp sấy & đóng gói dụng cụ), `KA-103W` (đảo xử lý đồ bẩn + vách Đông kín), `KA-102W` (xe tiêm, ghế đẩu, truyền dịch), `KA-107N` (bộ ấm trà bàn trực, bình nước, tủ hồ sơ), `KA-KD-LINK` & `KA-101W` (cụm cáng, ECG, O2). |
| **Thiếu chi tiết kiến trúc AAA:** cạnh vát bevel/chamfer, trim sheet, khe co giãn, vệt nước trọng lực, dây điện võng, trần thả & MEP, hậu cảnh sau cửa kính, bụi trọng lực & AO tiếp xúc | Dựng **Trim Sheet kiến trúc 8 băng `2048²`** (`ArchTrimSheetB/R`) + bộ mesh vát cạnh **45°** (`BeveledTrimMeshes.asset`, `272` cụm static-batched); dựng kit Blender 4.5 Cycles PBR **`CTCC_ARCH_AAADetails.fbx`** (**10 cấu kiện mô-đun / `36.506` tris**: trần thả T-bar nguyên/sập lộ khoang kỹ thuật, máng ống MEP Unistrut, dây điện võng catenary, ống thoát ngưng tụ rỉ vệt tường, khe co giãn sàn nhôm-cao su, vữa sứt gạch 3D & nứt tường 3D); thay thẻ kính phẳng bằng shader **3D Ray-Box Parallax** `CTCC/HospitalInteriorWindow`; bổ sung bụi tích tụ hướng lên (`Ngeom.y > 0,45`), vết nứt giải tích 2-tap (`< 10 m`), khe co giãn sàn và sửa `ExteriorMask` của `AtmosphericHeightFog.shader` phủ kín toàn bộ cánh K-A 1F (giữ mở Sân sáng). |

---

## 2. Bằng chứng Đối chiếu Thị giác (`Windows x64 · High 1920×1080`)

### 2.1. Bảng Đối chiếu Trước / Sau (`HALL` Cận cảnh & Khối K-A 1F)

![Đối chiếu Trước/Sau Nâng cấp Kiến trúc Bệnh viện chuẩn AAA Horror](aaa-arch-upgrade-20261221.jpg)

### 2.2. Toàn cảnh Khối chính K-A Tầng 1, Hành lang HALL & Cửa kính Parallax 3D

![Khối chính K-A Tầng 1 và Cửa kính Parallax 3D sau nâng cấp DEC-WORLD-17](../campus/evidence/mainblock-ka-1f-aaa-20261221.jpg)

---

## 3. Kiểm chứng Kỹ thuật & Hiệu năng (`Unity 6000.3.28f1` · `ASM 1db341025953`)

### 3.1. Kết quả các Cổng Kiểm tra Tự động

| Hạng mục | Môi trường | Kết quả | Ghi chú |
| --- | --- | --- | --- |
| `tools/verify_material_relief.py` | Python nguồn ảnh | **PASS** | `1.393` PNG, `288` normal map, `invalid = 0`, bảo toàn 4K BC5 & chiều cao B/R khớp bit |
| `VerifyBuildingArchitecture` / `VN2005` / `VerifyDressing` | Unity Editor (`ReferenceScene`) | **PASS** | `12/12` kết cấu, `8/8` VN2005 (`Bed 4 intrusions = 0`), `631` mesh (`42/42` buồng `≥ 12`, tất cả phòng `≤ 24` projector) |
| `BakeSurfaceLighting` (`-force-d3d11`) | Unity Editor | **PASS** | Dual GI Lớp B + Lớp R, ReflectionProbes & LightProbes trên cả 8 scene additive |
| `PatchAAAArchQuickFixes` | Unity Editor | **PASS** | `272` trim static-batched, `+140` `LODGroup` CrossFade (`1.265` tổng), bake lại Occlusion Culling đa scene |
| `MaterialReliefQA.Capture` + `verify_material_views.py --editor` | Unity Editor (`1080p High`) | **PASS** | `34` khung, `0` lỗi magenta, `chartMaxDelta = 0` |
| Player `-ctcc-qa-probe material-relief` + `verify_material_views.py --player` | Windows x64 (`1080p High`) | **PASS** | `24` khung R/B đèn pin & ambient, `0` lỗi magenta, độ tương phản đèn pin đạt |
| Player `-ctcc-qa-probe mainblock-aaa` | Windows x64 (`1080p High`) | **PASS** | `20` khung (`gameplay.txt` `RESULT=PASS`); lưu ý kỹ thuật: góc camera QA tĩnh `ka103w-sluice` tại `(-7,15; 1,64; 5,65)` chạm biên occluder vách Tây trong probe tĩnh (không ảnh hưởng không gian đi lại trong phòng) |

### 3.2. Benchmark `1920×1080 Medium D3D12` (Intel Core Ultra 7 155H · Intel Arc iGPU)

| Chỉ số | Mốc nền `DEC-WORLD-16` (`0bf6249ce0bd`, `2.399` khung) | Sau `DEC-WORLD-17` (`1db341025953`, `2.182` khung) | Biến thiên |
| --- | ---: | ---: | ---: |
| **`draws` p50 (toàn tuyến / non-zero)** | `1.674` | **`1.537`** (`1.602` nz) | **`−137` (`−8,2%`)** |
| **`draws` p95** | `5.118` | **`5.105`** | **`−13` (`−0,3%`)** |
| **`triangles` p50 (toàn tuyến / non-zero)** | `2,37M` | **`2,22M`** (`2,43M` nz) | **`−6,3%`** (`+2,5%` nz) |
| **`gpu_ms` p50 (toàn tuyến / non-zero)** | `25,46 ms` | `26,96 ms` / **`27,33 ms` (nz)** | **`+1,87 ms`** (`+7,3%`, trong trần `+2,0 ms`) |
| **`gpu_ms` p95 (non-zero)** | `35,93 ms` | `37,90 ms` | `+1,97 ms` |
| **`wall_ms` p50 / `main_ms` p50 / `render_ms` p50** | `25,34 / 5,11 / 2,46 ms` | `27,92 / 5,62 / 2,41 ms` | `35,8 FPS` trên iGPU Arc |
| **Bộ nhớ Unity p95 / `LODGroups`** | `0,57 GB` / `1.125` | `0,57 GB` / **`1.265`** | Ổn định bộ nhớ |

> **Giới hạn & Cổng mở:** Số đo benchmark thực hiện trên iGPU Intel Arc laptop (khi thoát tiến trình D3D12 UMA vẫn gặp mã lỗi trình điều khiển `0xc0000005` sau khi đã ghi trọn vẹn `2.182` khung và `result.txt` `passed=True`, giống `DEC-WORLD-PBR-01`). Việc xác nhận 60 FPS trên GPU rời cấu hình đích và duyệt mỹ thuật / playtest thực tế vẫn mở tại `WORLD-ARCH-AAA-Q04`, `WORLD-GI-Q03` và `TASK010`. Giữ nguyên 100% canon, `AR03`, `143/143` thoại `DEC-VO-01`, `Save Schema v7` và các cổng `G01–G08`.
