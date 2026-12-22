# Hồ sơ Kỹ thuật · Đồng đều Hình học Đạo cụ, Mật độ Decal Đa lớp & Biến đổi Vật lý B (2005) ↔ R (2012) chuẩn AAA Horror (`DEC-WORLD-18` / `TASK030-W`)

> **Nguồn chân lý sở hữu:** [Core 03 — Kiến trúc Quần thể](../Core/03_World_Architecture_Bible.docx) · [Core 05 — Mỹ thuật & Bề mặt](../Core/05_Art_Audio_Bible.docx) · [Core 06 — Kỹ thuật URP](../Core/06_Technical_Design_Document.docx) · [Core 07 — Dữ liệu & QA `WORLD-PARITY-AAA-Q01..Q04`](../Core/07_Production_Database.xlsx) · [Số đo JSON](aaa-parity-world18-20261221.json).  
> Tài liệu này chỉ ghi phạm vi kỹ thuật, chênh lệch định lượng Trước/Sau và bằng chứng kiểm chứng build Windows x64 — không lặp đặc tả canon, thoại hay gameplay.

---

## 1. Hai khoảng cách so với chuẩn AAA Horror đã xử lý dứt điểm

| Khoảng cách hiện trạng trước `DEC-WORLD-18` | Giải pháp kỹ thuật đã triển khai & xác minh |
| --- | --- |
| **Chênh lệch chất lượng quá lớn giữa Hero (`63k–69k` tris / `4K`) và đồ nền (`361` Prefab: trung vị `2.072` tris, `66` mục `<1.000` tris, `12` texture `512px`, `110` texture `1024px`, `231` dùng `URP/Lit` trần)** | Nâng cấp đồng loạt **15 script Blender 4.5 Cycles PBR** (toàn bộ 60 đạo cụ tiểu cảnh `build_dressing.py` từ `82.312` → **`177.040` tris**; 15 cụm `CTCC_INTERIOR_*` + 22 đạo cụ `CH01` lên `2048²`; 9 bộ kit `Realism`/`VN2005`/`MainBlockClinical`/`Equipment`/`MedicalStandard`/`ArchUpgrade`/`InteriorRealism`/`Neighborhood`/`Loc01` + chạy toàn bộ `67/67` atlas Cycles qua `bake_material_relief.py`) và nâng cấp vật liệu trong Unity (`HospitalAuthoring.Art.cs` + `HospitalAuthoring.Relief.cs`). Kết quả trên toàn bộ **`361` Prefab**: nhóm `<1.000` tris giảm **`66 → 0`** (xóa sạch 100%), tối thiểu **`160 → 1.044` tris (`+6,5×`)**, trung vị **`2.072 → 3.280` tris (`+58,3%`)**, trung bình **`5.397,6 → 6.165,1` tris**, tổng **`1.948.542 → 2.225.592` tris**; nhóm `512px` giảm **`12 → 0`**, `1024px` giảm **`110 → 56`**, `2048px+` tăng **`239 → 305/361` (`84,5%`)**; Prefab dùng `CTCC/HospitalPropPBR` tăng **`14 → 161` (`+11,5×`)** bên cạnh `129` `CTCC/CloseUpHeroPBR` và `16` `CTCC/HospitalSurface`. |
| **Mật độ Decal mỏng (`17` projector `Dressing Decal`, `11` họ `Layered Wear`, `20` quad `WeatheringQuads` phẳng) và chuyển lớp B (2005) ↔ R (2012) còn thiên về đổi vật liệu** | Nướng thêm **8 họ decal DBuffer `2048²` mới** (`tools/bake_layered_wear.py`: `PuddleMirror` phản xạ gương đèn pin, `PovidineSpill`, `PlasterCrumbScatter`, `CornerWindDrift`, `StretcherWallGouge`, `BedDragScuff`, `DoorKickGrime`, `MattressTideStain`), nâng tổng lên **`19/19` họ `CTCC/Layered Wear` (`211` projector sống trên các vùng nạp; tổng `506` projector toàn viện trong `VerifyDressing`: `LOC02=54`, `P101=61`, `HALL=46`, `STAFF=31`, `P102=24`, `WC=5`, `LOC05=23`, `0` bị cắt dưới trần `MaxRoomProjectors=84`)**; chuyển hóa **`20 → 0`** quad `WeatheringQuads` phẳng thành URP `DecalProjector` thực và bổ sung lọc góc pháp tuyến nhận vào `DressingDecal.shader`. Tăng cường biến dạng hình học 3D giữa Lớp B và Lớp R (`643` mesh dressing: `B=267`, `R=376`): rèm tuột khoen rủ xéo, cánh tủ xệ bung bản lề & ngăn kéo xoắn lệch, ghế đẩu đổ lật, 3 băng ghế chờ `LOC02` bị kéo xô lệch kèm vệt xước cong dưới sàn, đống vữa gạch 3D dưới mảng tường sứt và rác tụ góc gió lùa trên `LOC02`, `P.101`, `HALL`, `STAFF`, `P.102`, `LOC04`, `LOC05`, `LOC09` — bảo toàn **`0` xâm lấn hốc Giường 4 ở Lớp B**. |

---

## 2. Bằng chứng Đối chiếu Thị giác (`Windows x64 · High 1920×1080`)

### 2.1. Đối chiếu Trước (`DEC-WORLD-16`) / Sau (`DEC-WORLD-18`) tại `P.101`, `LOC02`, `P.102` và `HALL`

![Đối chiếu Trước/Sau Đồng đều Đạo cụ, Decal Đa lớp và Biến đổi Vật lý DEC-WORLD-18](world18-aaa-props-parity-before-after.jpg)

### 2.2. Biến đổi Hình học Vật lý Lớp B (2005) ↔ Lớp R (2012) & Độ nổi Đèn pin 4K/2K

![Biến đổi Lớp B 2005 sang Lớp R 2012 và Độ nổi PBR Đèn pin DEC-WORLD-18](world18-br-decals-geometry-before-after.jpg)

---

## 3. Kiểm chứng Kỹ thuật & Hiệu năng (`Unity 6000.3.28f1` · `Win64-f841d628977b`)

### 3.1. Kết quả các Cổng Kiểm tra Tự động

| Hạng mục | Môi trường | Kết quả | Ghi chú |
| --- | --- | --- | --- |
| `tools/verify_dressing.py` & `tools/verify_material_relief.py` | Python nguồn ảnh | **PASS** | `60/60` prop dressing (`177.040` tris), `741` PNG `2048²` + `10` normal `4096²`, `invalid = 0` |
| `tools/hospital_library_tool.py validate` & `validate_runtime_canon.py --profile m2` | Python CLI | **PASS** | `361/361` Prefab đo đủ, `14/14` preset, `375/375` thumbnail 3D, `236/236` FBX↔`.blend`↔`.py` (`0` orphan), `0` lỗi canon |
| `ReferenceSceneGeometry` + `BakeSurfaceLighting` (`-force-d3d11`) | Unity Editor | **PASS** | `CTCC_GREYBOX_PASS`, `CTCC_CH01_WORLD`, `CTCC_WEATHERING`, `CTCC_DRESSING_PASS` (`643` mesh, `506` projector, `42/42` buồng `≥12`), `CTCC_INTERIOR_CHECK PASS` (`15` asset, `1,20 m` / `2,80 m` P.102), Dual GI `16 B + 16 R` lightmap / `1.723/1.723` bề mặt / `39` probe |
| Player `-ctcc-qa-probe m2-slice` | Windows x64 (`Medium D3D11`) | **PASS** | Đạt trọn CH01 `Affirmed`/`Unverified`/`Refuted`, `TASK025-A/B`, `T02/T03` (30 lần chặn ngưỡng cửa + 30 lần đổi lớp + rollback + 10 lần nạp), `T08`, `V22-Q03`, `Rebirth III Ph1–2` (`Bed 4 = 0` dấu bánh ở B) |
| Player `-ctcc-qa-probe dressing` | Windows x64 (`1080p High D3D11`) | **PASS** | `24` ảnh 1080p High (`12` góc B + `12` góc R), kiểm mắt sạch lỗi vật liệu/xuyên hình |
| Player `-ctcc-qa-probe material-relief` + `verify_material_views.py --player` | Windows x64 (`1080p High D3D11`) | **PASS** | `8/8` normal `4096² BC5 mips=13`, **`19/19` họ decal `Layered Wear` (`211` projector sống)**, `24` ảnh đèn pin/ambient R/B đạt |
| Player `-ctcc-qa-probe surface-gi` | Windows x64 (`1080p High D3D11`) | **PASS** | `all-B`/`all-R` `8` vùng / `1.723` bề mặt / `16` lightmap / `39` probe / `SH=649`, `4/4` góc SSR, `6` chu kỳ nạp/dỡ |

### 3.2. Benchmark `1920×1080 Medium D3D12` (Intel Core Ultra 7 155H · Intel Arc iGPU)

| Chỉ số | Mốc nền `DEC-WORLD-16` (`0bf6249ce0bd`, `2.399` khung) | Sau `DEC-WORLD-18` (`f841d628977b`, `2.363` khung) | Biến thiên |
| --- | ---: | ---: | ---: |
| **`wall_ms` p50 / p95** | `25,34 / 36,70 ms` | **`25,26 / 36,61 ms`** (`39,6 FPS` p50) | **`−0,08 / −0,09 ms`** |
| **`gpu_ms` p50 / p95 (non-zero)** | `25,46 / 35,87 ms` | **`25,51 / 36,06 ms`** | **`+0,05 / +0,19 ms`** *(gần như 0 chi phí GPU!)* |
| **`draws` p50 / `setpass` p95** | `1.674 / 363` | **`1.679 / 343`** | `+5` draw / **`−20` setpass** |
| **`triangles` p50 / `LODGroups`** | `2,37M / 1.228` | **`2,33M / 1.285`** | **`−1,6%` tris** / `+57` LOD |
| **Bộ nhớ Unity p95 / Hệ thống p95** | `0,57 GB / 4,39 GB` | **`0,55 GB / 5,28 GB`** (`722` streaming tex) | `−0,02 GB` Unity / `+0,89 GB` streaming |

> **Giới hạn & Cổng mở:** Số đo benchmark thực hiện trên Intel Arc iGPU laptop (`passed=True`, `2.363` khung). Xác nhận mốc 60 FPS trên GPU rời cấu hình đích và duyệt mỹ thuật / playtest thực tế vẫn mở tại `WORLD-PARITY-AAA-Q04`, `WORLD-ARCH-AAA-Q04`, `WORLD-GI-Q03` và `TASK010`. Bảo toàn 100% canon, `AR03`, `143/143` thoại `DEC-VO-01`, quy tắc cấm chú thích hiệu ứng HUD, `Save Schema v7` và các cổng `G01–G08`.
