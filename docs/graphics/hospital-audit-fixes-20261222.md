# Báo cáo Kỹ thuật Khắc phục Toàn diện Audit Bệnh viện An Sinh & Nâng cấp Chất lượng 3A Horror (`DEC-WORLD-21` · `22/12/2026`)

> [!IMPORTANT]
> Hồ sơ kỹ thuật Tầng 3 (`docs/graphics/`) ghi nhận phạm vi sửa mã nguồn/Blender/texture, kết quả bake Dual GI 4 lượt, rebuild Windows x64 và kiểm chứng chụp lại 1080p High cho báo cáo audit toàn diện (`output\hospital-audit-20261222\BAO-CAO-AUDIT-TOAN-DIEN.md`). Nguồn chân lý duy nhất (Single Source of Truth) nằm tại [Core 03](../Core/03_World_Architecture_Bible.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx). Tài liệu này **không viết lại canon, bảng thoại hay walkthrough**.

## 1. Định danh Bản dựng & Môi trường Kiểm chứng

- **Engine & Asset Pipeline:** Unity `6000.3.28f1` (URP 17, D3D12) · Blender `4.5 LTS` (Cycles PBR).
- **Bản dựng Windows x64 kiểm chứng:** `output\world20\windows\CaTrucCuoiCung.exe` (`ASM 280941a8fada` / `Assembly-CSharp.dll` `2.267.648` bytes; `EXE fbd073ca59c4` / `667.136` bytes — rebuild sạch từ `RebuildDressingLayout` → `BakeDressing` → `Windows`, **ghi đè đích duy nhất để bảo toàn dung lượng ổ `C:`** — còn `3,61 GB` trống; lưu ý `build-identity.txt` trong thư mục vẫn là bản cũ `d6db75ee863f` do batchmode không sinh lại).
- **Dual GI 4 lượt sau sửa:** `B = 16` lightmaps (`219` active lights, `649` probe positions) · `R = 16` lightmaps (`153` active lights, `649` probe positions) · `643` mesh dressing (`B=267`, `R=376`, `520` projectors).
- **Thư mục bằng chứng giữ nguyên:** ảnh gốc `663` PNG tại `output\hospital-audit-20261222\`; bộ ảnh retest `103` PNG (`79` ảnh `N` + `24` ảnh `R/B` bật đèn pin ở `R`) tại `output\hospital-audit-retest-20261222\`.

## 2. Kết quả Xử lý Đầy đủ `F-01`–`F-14` & Các Lỗi Ẩn Phát hiện Bổ sung

| Mã | Mức | Vấn đề | Tệp sửa chính | Trạng thái retest 1080p High |
| --- | --- | --- | --- | --- |
| **F-01** | P1 | Hở nền (sky void) hai bên dốc xe sân sau hạ cốt `−1,90 m` và dải cắt địa hình Đông | `HospitalAuthoring.Campus.cs` | **PASS** — mở rộng sàn/tường chắn tới `x=52,28`, bổ sung tường chắn Đông, 2 khối lấp `flank fill`, 2 lăng trụ tam giác đặc `CreateSolidWedgeRampWall`, gờ coping, rãnh thoát nước & lan can. |
| **F-02** | P1 | Thiếu Nhà Bơm `KF-104` dưới chân Đài nước `17,5 m` | `HospitalAuthoring.Campus.cs` | **PASS** — dựng `BuildKF104PumpHouse` gọn trong 6 cột lục giác (`[-20,5..−16,5, 64,5..68,5]` plinth), tường vữa vàng, trụ góc, mái diềm thoát nước, cửa sắt kép chớp, ống hút/xả, `CTCC_ENV_BoosterPumpSkid` bên trong & đèn ấm. |
| **F-03** | P1 | Cầu thang SW xuyên qua phòng KHTH `KE-102` + đồ bàn lơ lửng dưới gầm thang | `HospitalAuthoring.CampusV2.cs`, `HospitalAuthoring.RealismOverhaul.cs` | **PASS** — đóng vách lõi thang `KE-1F StairCore E` (`x=-37,0`, khung cửa gỗ `z=42,15`), sửa điều kiện `oz > 49.0f` xóa `DoctorDeskCluster` lơ lửng, trang bị lại phòng `KE-102` & `KE_STAIR_SLAB_CLEAR` PASS `5/5`. |
| **F-04** | P1 | Hố nhà xác hở khe `z=42,0..42,98` tại `LOC10` + lộ trần gạch hoa K-A lộn ngược | `HospitalAuthoring.Campus.cs` | **PASS** — bịt kín `closure NE/SE/TopE`, lăng trụ hông dốc `Morgue ramp cheek N/S`, rãnh thoát nước và ốp trần bê tông `Morgue pit concrete soffit` (`diag void194=0`, `wide-east void194=10` do phản xạ nhỏ, hết hở nền). |
| **F-05** | P2 | Bảng Campus Directory bị loá trắng & dính 200 gạch đen nhiễu trên texture | `tools/bake_campus_surfaces.py`, `HospitalAuthoring.Art.cs`, `HospitalAuthoring.Zones.cs` | **PASS (B/R) / Lưu ý N** — vẽ lại `Sign_CampusMap.png` sạch sắc nét (thêm `KF-104`, sân sau, `G1–G4`, la bàn Bắc), tách `smooth: 0.04f` matte & dịu đèn hộp (`0.30f`); ở `rb-dir-kiosk-B/R` đọc nét 100%, ở `N` còn ánh lóa nhẹ do nắng `NeutralInspectionSun` chiếu thẳng mặt. |
| **F-06** | P2 | Mật độ & biến thiên nội thất thấp ở `K-B 2F`, `K-C`, `K-E 2F`, `K-A 2F/3F`, `K-F`, `LOC12`, `E05b` | `HospitalAuthoring.CampusV2.cs`, `HospitalAuthoring.RealismOverhaul.cs`, `HospitalAuthoring.MainBlockClinical.cs`, `HospitalAuthoring.Expansion.cs` | **PASS** — hoàn thiện 9 phòng chuyên khoa `K-B 2F`, 2 phòng Phó GĐ `K-E 2F` (tương đương `LOC08`), `KE-1F` hành lang, `KC-F1..F3` biến thiên theo buồng + hành lang/sảnh ngày, `KA-2F WestAlcove`, `KA-303 Gallery`, `K-F` bếp/giặt là, `LOC12` & `E05b`. |
| **F-07** | P2 | Hai ô trần thả `DroppedCeilingBay_2x2` tối mốc đen bóng & răng cưa viền T-bar ở `KA-108E1` | `tools/blender_assets/build_aaa_arch_details.py`, `HospitalAuthoring.Art.cs`, `HospitalAuthoring.MainBlockClinical.cs` | **PASS** — chỉnh `_k_acoustic_tile` mịn mờ (`rough 0.93–0.97`, bump `0.07`), bake `margin=0.012` + dilate `1,31M` pixel biên đen (`AAA_ArchDetailsB/R`), giảm `_MicroStrength`/`_InkSpecBoost` và cân đèn 2 bay Nam `KA-108E1`. |
| **F-08** | P3 | Mặt Tây/Bắc `K-B`, `K-C`, `K-E` tối thấp tương phản & rim đêm `K-A` | `HospitalAuthoring.Campus.cs` | **PASS** — bổ sung cụm đèn raking moonlight & fill kiến trúc Tây/Bắc (`kb-west-facade-N` `mean 47,2 → 59,3`, `rb-kb-west-B/R` và `rb-ka-south-R` đọc rõ khối 3A). |
| **F-09** | P3 | Gương WC trắng đục thiếu chiều sâu | `HospitalScene.cs` | **PASS** — chỉnh albedo thủy ngân bạc sâu hơn (`R: 0.42/0.46/0.47`, `B: 0.60/0.65/0.64`), thu gọn vùng ố mép `0.84..0.99`; `rb-loc03-wc-B/R` có phản chiếu sâu tự nhiên. |
| **F-10** | P3 | Kính cầu nối `K-A–K-C` tầng 2 trắng sữa đục | `HospitalAuthoring.Art.cs` | **PASS** — chỉnh `FrostedGlass` sang kính xanh xám trong mờ (`0.22, 0.31, 0.32, a=0.28`, `smooth=0.82`); nhìn xuyên rõ không gian qua cửa cầu nối. |
| **F-11 & F-12** | P3 | Sơn trắng loang mây ở tủ lạnh `KA-102W`, `K-B Lab` & hộp đèn trơn `K-D Darkroom` | `tools/blender_assets/campus_v2/campus_v2_lib.py`, `HospitalAuthoring.RealismOverhaul.cs` | **PASS** — viết lại `_k_enamel_white_clinic`, re-bake `CTCC_REAL_ClinicalProps` (`24.902` tris, 2K B↔R); gắn thêm `LIB-CLIN-034` (`FourBayXRayViewbox`) phát sáng xanh lạnh tại `K-D Darkroom`. |
| **F-13** | P3 | Vách chặn `LOC07` là hộp kim loại trơn + quạt đứng đâm xuyên kệ | `HospitalAuthoring.Expansion.cs`, `HospitalAuthoring.RealismOverhaul.cs` | **PASS** — thay hình khối bằng cặp kệ hồ sơ `CTCC_ENV_ArchiveShelfRack` (giữ nguyên collider gốc chắn tầm nhìn), dời `PedestalStandFan` ra `(-1.90, 8.0, 30.85)`. |
| **Lỗi ẩn mới** | P1–P2 | Máy giặt `K-F` quay ngược mặt sau; cây sân xuyên tường `K-B 2F E4`; bồn cây dưới `campusPalms`; `AddWardWC` lệch `12 cm`; crash D3D12 `exit=-1073741819` ở `Loc02Shots` | `CampusV2.cs`, `Campus.cs`, `HospitalGame.Loc02Shots.cs` | **PASS** — xoay `IndustrialWasher` `180°` lộ cửa lồng 12 bu-lông; thu/dời cây sân `(-18.5, 15.5)` scale `0.62` & `(-21.2, 33.2)`; đặt bồn `CourtyardPlanter` dưới `campusPalms`; căn `AddWardWC` sát `WardDiv`; dọn `customReflectionTexture = null` trước `Destroy(neutralEnvCube)` (`retest_N` & `retest_RB` đều `exit=0`). |

## 3. Kiểm tra Tự động, Toàn vẹn & Điểm Tinh chỉnh Nhỏ Còn Mở

- **Validator Unity (`unity-rebuild.log` & `unity-bake.log`):**
  - `CTCC_HOSPITAL_DIMENSIONS`: `passed=72 failed=0`.
  - `CTCC_BUILDING_ARCH`: `passed=12 failed=0 RESULT=PASS` (gồm `KE_STAIR_SLAB_CLEAR 5/5`, `S2_STAIR_UNBURIED_CLEAR 6/6`, `LIGHTCOURT_OPEN_SKY`).
  - `CTCC_VN2005_AUTH_SUMMARY`: `passed=8 failed=0 total=8 status=PASS` (`Bed 4 intrusions=0`).
  - `CTCC_INTERIOR_ROUTE R/B`: `PASS` (`P102` `1.20 m` / `2.80 m`, `beds=6`, `thresholdSupport=18/18`).
  - `CTCC_INTERIOR_CHECK`: `PASS` (`assets=15 fixed=47 B=32 solidColliders=17`).
  - `CTCC_SURFACE_GI_COMPLETE` + `retest_N` (`79/79`, `exit=0`, `PASS`) + `retest_RB` (`24/24`, `exit=0`, `PASS`, `over249 = 0.000%` trên toàn bộ ảnh đo, `mag = 0`).
- **3 điểm tinh chỉnh nhỏ ghi nhận cho vòng polish kế tiếp (không chặn phát hành):**
  1. Tại `KF-104`, đèn `BulkheadLamp` (`y0 + 2.48f`) hơi chồng vào giữa biển `Sign_KF_Service` (`y0 + 2.52f`) — nên nâng đèn lên `y0 + 2.86f`.
  2. Tại `LOC01`, `Sign_CampusMap` sắc nét 100% ở `B/R`, riêng lớp chụp `N` còn ánh lóa từ hướng nắng `NeutralInspectionSun`; cụm dương xỉ/cau gần cửa sổ Nam `K-A` (nguồn khác `campusPalms`) có thể bổ sung thêm bồn gạch riêng.
  3. Tại `K-C` `kc1-dayhall-diag`, vách WC cao `2,58 m` đứng sát `WardDiv` `3,62 m` nhìn từ góc Tây còn mảng tường trơn — có thể gắn thêm bảng tin quay sang mặt Tây.
- **Lưu ý dung lượng:** chưa xóa bất kỳ thư mục `output\` cũ nào (giữ nguyên cho tới khi chủ dự án duyệt danh sách đường dẫn cụ thể); hiện ổ `C:` còn `3,61 GB` trống. *(Ghi nhận `F-14` mái tôn K-A hợp lý, không sửa.)*
