# BÁO CÁO NGHIỆM THU — PROJECT AN SINH: CAMPUS V2.0

## Hoàn thiện Lâm sàng & Cơ sở Hạ tầng 4 Tầng Khối chính K-A (`DEC-WORLD-11`) · 09/12/2026

`DEC-WORLD-11` / `TASK030-O`. Thực hiện nghiên cứu chuyên sâu 6 bộ quy chuẩn bệnh viện đa khoa Việt Nam giai đoạn 1987–2012 (`Core 07/Research` `R95–R100`: `TCVN 4470:2012 & 9213:2012`, `QĐ 1895/1997 & QĐ 2032/1999/QĐ-BYT`, `TT 08/1999/TT-BYT` phòng chống sốc phản vệ, `TCVN 8022-1:2009 / ISO 7396-1` khí y tế & hộp van tầng ZVB, `TT 18/2009 & QĐ 3671/2012/QĐ-BYT` kiểm soát nhiễm khuẩn / Sluice / 3 màu, và `TCVN 2622:1995` chiếu sáng sự cố & PCCC) để phát triển toàn diện **4 tầng Khối chính K-A** (`B1 -3,40 m`, `1F ±0,00 m`, `2F +4,00 m`, `3F +8,00 m`) thành một khối điều trị nội trú bệnh viện ngoài đời thực không còn khoảng trống vô nghĩa (bảo toàn 100% tọa độ khóa `LOC01–LOC12`, `AP00–AP13`, `F101`, sự tinh khiết của hốc Giường 4 theo `DEC-V361-CH01-01`, `72/72` `TCVN`, `Save v7` và `143/143` thoại `DEC-VO-01`):

- **2 bộ kit Blender 4.5 Cycles PBR mới (22 sub-asset), 16 bản in lâm sàng, 3 áp phích BYT & 27 biển phòng men (`WORLD-MAINBLOCK-A01`, sạch `AR03`):**
  - `CTCC_REAL_MainBlockClinical.fbx` (`16.618 tris`, 10 sub-asset) và `CTCC_REAL_MainBlockInfra.fbx` (`7.098 tris`, 12 sub-asset) kèm **10 bản đồ PBR 2048² cặp B↔R** (`CAMPUS2_RealMain{Clin,Infra}_*`), `labels_mainblock_clinical_atlas.png` (4×4 = 16 bản in), 3 áp phích (`poster_anaphylaxis_1999.png`, `poster_ka_floor_escape.png`, `poster_lift_rules.png`) và **27 biển phòng men** `Sign_AnSinh_KA_*.png`.
  - Mở rộng Thư viện Quản lý Khoa học 3 tầng lên **`266` Prefab + `12` Room Presets** *(bổ sung `PRESET-INJECTION-ROOM` và `PRESET-SLUICE-UTILITY`)* trong **`36` tiểu mục**, **`278/278` thumbnail 3D URP**, **`1.107.843` tam giác đo thực tế Unity**, truy vết 100% **`221/221` FBX ↔ `.blend` ↔ `.py` (`0` orphan)**.
- **Hoàn thiện đủ công năng từng chi tiết nhỏ trên cả 4 tầng Khối chính K-A (`HospitalAuthoring.MainBlockClinical.cs`, 97 mã `LIB-*`):**
  - **Tầng 1 (`±0,00 m`):** `KA-102W` Phòng Tiêm – Thay băng & Góc Chống sốc (`TT 08/1999`), `KA-101W` Sảnh Thang máy Cáng nối K-B, `KA-103W` WC Bệnh nhân + Phòng Đồ bẩn Sluice tách riêng Kho Đồ vải Sạch (`TT 18/2009`), `KA-106E` Kho Sạch Đông, `KA-KD-LINK` Hành lang Chuyển viện Cấp cứu K-A/K-D, `KA-107N` Phòng Trực Bác sĩ 1F, `KA-108E1` Tiệt khuẩn Hấp Sấy 1F, `KA-108E2` Vật lý trị liệu, `KA-108W` Kho Dịch truyền, `KA-108-HALL` Sảnh nối K-C 1F, cùng hạ tầng vi mô không chắn lối tại `LOC02`, `P.102`, `HALL` và `LOC04` (tuyến ống khí y tế `O2/VAC/AIR` chạy nổi trần, hộp van ZVB, đèn gọi y tá trên cửa, sát khuẩn cần khuỷu tay, phiếu mạch–nhiệt–huyết áp chân giường Lớp B, đèn sự cố 2 mắt và sơ đồ thoát hiểm).
  - **Tầng 2 (`+4,00 m` — Khoa Nội Tổng hợp / Khu B):** nâng cấp `P.201–P.203` & hành lang cáng phía Nam; ngăn vách & bài trí hoàn chỉnh **4 buồng bệnh 4 giường mới `P.204–P.207`**; dựng `KA-2F-NS` **Trạm Điều dưỡng 2F** (quầy L, Bảng Trung tâm Gọi 16 buồng, Bảng phân công trực, Tủ thuốc trực khóa đôi Độc A–B / Hướng thần, giá 12 ngăn hồ sơ, xe tiêm, ECG, tủ lạnh vắc-xin), `KA-2F-Proc` Phòng Thủ thuật 2F, Hành lang Giếng trời, `KA-2F-Util` (WC + Sluice + Kho Đồ sạch 2F), `KA-2F-DocOffice` (3 bàn bác sĩ + Hộp đọc phim X-Quang 4 khoang), `KA-2F-KCLink` và `KA-2F-NurseOnCall` hai bên `LOC06`.
  - **Tầng 3 (`+8,00 m` — Core 03 §3.1):** `KA-301` Hội trường Giao ban & Hội chẩn X-Quang (2 hộp đọc phim 4 khoang, bàn chủ tọa, bục phát biểu, dãy ghế) + Phòng Trưởng khoa Nội + Tiền sảnh 3F; `KA-302` Kho Lưu trữ Hồ sơ Bệnh án 1987–1999 (8 dãy kệ 2 mặt, thùng lưu, bàn đọc gỗ sạch, thang kho, giấy tờ rơi Lớp R); `KA-303` Phòng Nghỉ Trực Bác sĩ (vách ngăn Nam kín có cửa + 4 giường trực đơn khung sắt đầu gỗ) + WC Nhân viên 3F + Kho Thiết bị Y tế Dự phòng + Hành lang Bắc 3F.
  - **Tầng hầm `B1` (`-3,40 m`):** bổ sung cụm Van Khóa Khí Y tế Trục Chính ZVB, tủ điện phân phối phụ, quạt hút áp lực âm, đèn sự cố 2 mắt và biển men tại `LOC09`; trạm rửa tay inox, thùng rác vàng đạp chân, sát khuẩn khuỷu tay/găng, quạt hút và đèn sự cố tại Nhà Đại thể `LOC10` (thông thoáng hoàn toàn với `AP09`, tủ lạnh thi thể 6 ngăn, bàn khám nghiệm và `CHAR007`); đèn sự cố & quạt hút tại `LOC11`.
- **Xác minh thực tế, Soi ảnh 2 vòng & Benchmark 1080p Medium (`WORLD-MAINBLOCK-Q01..Q04`, bản Windows x64 `DLL 9fe870c323b0`, `3.759.148.428 bytes`):**
  - `CTCC_PROP_LIBRARY_VERIFY PASS items=266/266 presets=12/12 subFolders=36 thumbs=278/278 missingMeshes=0 missingMaterials=0 invalidBounds=0`; `python tools/hospital_library_tool.py validate` → **`LIBRARY VALIDATE PASS`** (`221/221` FBX, `0` orphan).
  - `CTCC_HOSPITAL_DIMENSIONS` **`passed=72 failed=0`**; `VerifyHospitalInteriorDetails` **`PASS`** (`assets=15 fixed=47 B=32 solidColliders=17`); Dual-GI **`R=649 / B=649`** (+91 probe cho 4 tầng K-A); `CTCC_OCCLUSION_BAKE success=True (loadedScenes=9)`; `CTCC_AUDIO_IMPORTERS 240/240`; `verify_windows.ps1` D3D12 Medium 1080p **`RESULT=PASS` (49/49 nhóm, 0 hồi quy)**.
  - Soi trực quan 2 vòng × 63 khung 1080p High D3D12 (26 góc máy phủ 1F/2F/3F/B1 ở B, R và N): phát hiện và khắc phục triệt để 8/8 lỗi vòng 1 (hướng gắn tường tay vịn `LIB-ARCH-027`, khóa phạm vi `RenderBudgetBucket.Emergency` đúng `LOC04` mở lại 100% ánh sáng/nội thất cho `KA-KD-LINK` & 1F Bắc, dựng lại `MedGasZoneValveBox` `LIB-MEP-034` để 3 van bi + 3 đồng hồ lộ sáng tách sạch bảng báo áp suất, bịt kín vách góc Tây `KA-103W` Sluice, đóng vách Nam phòng trực `KA-303`, dọn bàn đọc hồ sơ `KA-302`, bổ sung ánh trăng phụ Lớp R cho các buồng mới và căn góc `P.205`/`LOC10`).
  - **Benchmark 1080p Medium D3D12 (`render_scale = 1,0`, Intel Arc iGPU, `3.587` khung):** `passed=True`, **`wall_ms` mean = `16,42 ms` (`60,9 FPS`)**, **`p50 = 17,10 ms` (`58,5 FPS`)**, **`p95 = 20,12 ms`**, **`gpu_ms` p50 = `16,91 ms`**, **`main_ms` p50 = `4,43 ms`**, **`draws` p50 = `767`**, RAM hệ thống `3,09 GiB` (`412 MiB` Unity); `hall-B` đạt `60,3 FPS`, `LOC03` `72,3–97,4 FPS`, `LOC04` `68,0 FPS`. Cổng con người (`TASK010 0/6`, `TASK026–028 0/3`, `TASK009-B`) và các đề xuất chờ duyệt giữ nguyên trạng thái mở trung thực.
  - [Bảng ảnh Tầng 1 Lâm sàng & Hạ tầng Vi mô (1080p)](evidence/mainblock-ka-1f-clinical-rbn.jpg) · [Bảng ảnh Tầng 2 Khoa Nội, Trạm Điều dưỡng & 4 Buồng mới (1080p)](evidence/mainblock-ka-2f-wards-ns-rbn.jpg) · [Bảng ảnh Tầng 3 Giao ban/Lưu trữ/Trực & B1 (1080p)](evidence/mainblock-ka-3f-b1-infra-rbn.jpg) · [Nhật ký QA, SHA-256 & Benchmark](evidence/mainblock-ka-qa-summary.txt)

## Chi tiết nội thất An Sinh · 08/12/2026

`DEC-WORLD-10` / `TASK030-N`. Bản Windows dựng 20 bộ ga, gối và chăn theo hai kiểu soạn giường, 3 ga cáng, 8 cụm công tắc và 17 phễu có song. Kiểm kỹ thuật đối chiếu 16 góc trong mỗi lớp R và B cùng 72 phép đo mặt bằng. Cấu hình, định danh build và trạng thái từng ca nằm trong [nhật ký QA](evidence/hospital-closeup-qa.txt).

[Ảnh đối chiếu trước và sau](evidence/hospital-closeup-comparison.jpg) · [Ảnh B và R trong bản Windows](evidence/hospital-closeup-rb.jpg)

## Quy hoạch Đường xá, Cảnh quan & Khu phố 4 Mặt Quanh Bệnh viện An Sinh (`DEC-WORLD-09`) · 08/12/2026

`DEC-WORLD-09` / `TASK030-M`. Thực hiện nghiên cứu chuyên sâu quy chuẩn đường phố, báo hiệu giao thông, chiếu sáng, cây xanh, hình thái nhà ở và đời sống đô thị Việt Nam 1987–2012 (`Core 07/Research` `R84–R90`: `TCXDVN 104:2007`, `QCVN 41:2012/BGTVT`, `TCXDVN 259:2001`, `TCXDVN 362:2005`, nhà ống / nhà góc vát / mái ngói / Khu tập thể, hệ sinh thái mặt phố bệnh viện & nhà chờ xe buýt, âm học phố đêm) để biến toàn bộ cảnh quan 4 mặt ngoài Bệnh viện An Sinh thành khu phố sống động, chân thực ở cả lớp **B (2005)**, **R (2012)** và **Ánh sáng Trung tính N** (giữ nguyên 100% tọa độ bệnh viện, `LOC01–12`, `AP00–13`, `72/72` `TCVN`, `Save v7` và `143/143` `DEC-VO-01`):

- **Mạng lưới 4 tuyến đường & 3 ngõ dân sinh (`HospitalAuthoring.Neighborhood.cs`):**
  - Mở rộng địa hình đô thị ra `268 × 274 m` (`yTop = -0,18 m`), nâng bán kính vòng chân trời hữu cơ `Organic Horizon Ring 360` lên `152 m` (`farClipPlane = 290 m`), kết nối liền mạch **Phố An Sinh** (`256 m × 9,6 m`, mặt Nam), **Phố Hông Tây** & **Phố Hông Đông** (`252 m × 7,0 m`, mặt Tây/Đông) và **Đường Bắc An Sinh** (`256 m × 7,0 m`, nối trực tiếp sân tiếp cận Cổng Hậu cần `G4`), cùng **Ngõ 14 Phố An Sinh** sâu `56 m` đối diện Cổng Đêm `G2` và 2 ngõ dân sinh Đông/Tây có nhà chốt cuối ngõ (xóa 100% void nền trống).
  - Vỉa hè gạch terrazzo `40×40 cm` (`SidewalkTileR/B`), bó vỉa `14 cm`, song chắn thoát nước gang, vạch sơn đường nhiệt dẻo **URP/Lit Alpha Cutout** chuẩn `QCVN 41:2012` (vạch kép vàng, 8 vạch ngựa vằn, gờ giảm tốc vàng-đen, vạch dừng + mũi tên đi bên phải không lỗi bóng viền phản chiếu) và 4 cột biển báo `I.425 Bệnh viện` / `Cấm bóp còi` / `P.127 30 km/h` xoay chuẩn hướng lưu thông.
- **7 bộ kit Blender 4.5 Cycles PBR mới, 65+ công trình & Âm thanh phố đêm 48 kHz (`WORLD-NEIGHBORHOOD-A01`):**
  - Dựng và bake Cycles PBR (`tools/blender_assets/neighborhood/build_neighborhood_kits.py`, 7 `.blend` + 7 FBX + `35` bản đồ `URBAN_*` cặp B↔R): `CTCC_URBAN_TubeHouse3F`, `CornerHouse` (vát góc 45° + biển dọc `NHÀ THUỐC TÂN DƯỢC 24/24` hai mặt), `TileRoofHouse`, `CollectiveBlock` (`LOD0–2`), `BusShelter` (*Trạm Xe buýt Bệnh viện Đa khoa An Sinh · Tuyến 04/11*), `StreetPropsKit` (`AlleyArchSign` *NGÕ 14 PHỐ AN SINH*, biển `QCVN 41`, quán trà đá, xe phở/cháo đêm, tủ điện hạ thế, hố cây `TreeGrateCurb`, thùng rác & biển dọc) và `StreetVehicles` (sedan vát kính `29B-408.15`, xe tải 1,25 tấn `29C-118.42`, xe đạp cổ).
  - Bổ sung 8 biển cửa hiệu mới (`Sign_Shop_9..16` nâng lên 16 cửa hiệu hư cấu riêng biệt), 3 cặp vật liệu cửa sổ phát xạ B↔R (`UrbanWinWarm/Night/ShopGlow`), 21 cột điện kèm dây võng đa sợi và 11 đèn natri tầm chiếu `≤ 16 m`, 31 cây xanh đô thị đặt trong hố cây bê tông trên vỉa hè (sửa sạch lỗi 2 cây cũ mọc trên lòng đường nhựa), cùng 2 vòng lặp âm thanh phố đêm 48 kHz (`Urban_DistantTownNight_R.wav`, `Urban_HospitalStreetNight_B.wav`).
  - Mở rộng Thư viện Quản lý Khoa học 3 tầng thêm tiểu mục `07E_Surrounding_Neighborhood` + `16` Prefab (`LIB-EXT-035..050`) → **`244` Prefab + `10` Room Presets (`36` tiểu mục, `254/254` thumbnail 3D, `219/219` FBX ↔ `.blend` ↔ `.py` 0 orphan)**.
- **Xác minh thực tế, Soi ảnh 3 vòng & Benchmark 1080p Medium (`WORLD-NEIGHBORHOOD-Q01..Q04`, bản Windows x64 chốt `DLL e8c96aed41bf`):**
  - `CTCC_PROP_LIBRARY_VERIFY PASS items=244/244 presets=10/10 subFolders=36 thumbs=254/254 missingMeshes=0 missingMaterials=0 invalidBounds=0`; `python tools/hospital_library_tool.py validate` → **`LIBRARY VALIDATE PASS`** (`219/219` FBX, `0` orphans).
  - `CTCC_HOSPITAL_DIMENSIONS` **`passed=72 failed=0`**; `VerifyHospitalInteriorDetails` **`PASS`**; Dual-GI **`R=558 / B=558`**; `CTCC_OCCLUSION_BAKE success=True (loadedScenes=9)`; `verify_windows.ps1` D3D12 Medium 1080p **`RESULT=PASS` (48/48 nhóm, 0 hồi quy)**.
  - Soi trực quan 3 vòng × 35 khung 1080p High D3D12 (R/B/N): khắc phục sạch 6 điểm (đẩy lộ mặt kính phát xạ R/B trước khung cửa + đố cửa; sửa hướng mặt biển dọc 2 mặt `CornerHouse` & hạ nhẹ biển ngang khỏi mép ban công 2F; chuyển vạch sơn đường sang Alpha Cutout triệt tiêu 100% bóng hộp phản chiếu trên `Phố Hông Tây/Đông`; đảo 4 biển báo `QCVN 41` chuẩn chiều bên phải; dịch cột điện `x = +1,15 m` & cây `x = +18,2 m` mở sạch 100% biển quán ở góc B07; tách gọn gờ giảm tốc & vát kính lái `VintageSedan`).
  - **Benchmark 1080p Medium D3D12 (`render_scale = 1,0`, Intel Arc iGPU, `3.771` khung):** `passed=True`, **`wall_ms` P50 = `16,18 ms` (`61,8 FPS`)**, **mean = `15,56 ms` (`64,3 FPS`)**, **`gpu_ms` P50 = `15,93 ms`**, **`draws` P50 = `782`**, RAM hệ thống `3,05 GiB`; nhờ culling 4 mặt khu phố trong `HospitalScene.Performance.cs`, các phòng nội thất đạt **`72–108 FPS`** (`LOC03 enter-room 12,96 ms / 77,2 FPS`, `store 9,30 ms / 107,6 FPS`, `LOC04 13,55 ms / 73,8 FPS`). Cổng con người (`TASK010 0/6`, `TASK026–028 0/3`, `TASK009-B`) giữ nguyên trạng thái mở trung thực.
  - [Bảng ảnh Toàn cảnh 4 Mặt & Cổng Đêm B07 (1080p)](evidence/neighborhood-aerial-and-gate-rbn.jpg) · [Bảng ảnh Đời sống Phố phường, Xe buýt & Ngõ 14 (1080p)](evidence/neighborhood-streetlife-4sides.jpg) · [Nhật ký QA, SHA-256 & Benchmark](evidence/neighborhood-qa-summary.txt)

## Hệ thống Thư mục Quản lý Khoa học 3 Tầng, Thumbnail 3D & Trình duyệt Trực quan (`DEC-WORLD-08`) · 08/12/2026

`DEC-WORLD-08` / `TASK030-L`. Tiếp nối `DEC-WORLD-07`, tổ chức lại toàn bộ vật dụng, nội thất, trang thiết bị và cấu kiện bệnh viện thành **Hệ thống Thư mục Quản lý Khoa học 3 tầng** đồng bộ 1:1 giữa Unity Editor và thư mục quản trị dự án (giữ nguyên 100% GUID của `212/212` FBX nguồn, `Save v7` và `143/143` thoại `DEC-VO-01`):

- **Cây thư mục Unity 3 tầng (`Prototype/Assets/CTCC/Art/Library/` — `35` thư mục con khoa học):**
  - `00_Catalog_Index/HospitalPropLibrary.asset` (mục lục `ScriptableObject` schema v2.0.0; đã dọn sạch `238` Prefab phẳng cũ).
  - `01_Ward_Furniture/` .. `08_Modular_Architecture/` chia sâu vào **32 tiểu mục khoa học (`01A`..`08D`)** chứa `228/228` Prefab chuẩn hướng mặt trước `+Z` bản địa (`Quaternion.identity`, sửa triệt để lỗi xoay ngược `180°`).
  - `09_Room_Presets/` chia vào **3 tiểu mục (`09A`..`09C`)** chứa `10/10` cụm bài trí phòng lắp ghép sẵn (`Nested Prefab`).
  - **Cửa sổ Trực quan trong Unity (`HospitalPropLibraryWindow.cs`):** Menu `CTCC -> Library -> Hospital Asset Manager (Visual Browser)` — lọc 3 tầng + 25 loại phòng + kiểu gắn + lớp R/B, hiển thị thumbnail 3D, bấm 1 nút `Spawn in Scene` (có `Undo`), `Ping Prefab` và `Copy PlaceLib(...) C#`.
- **Thư mục Quản trị Dự án & Cổng Trực quan Offline (`docs/campus/hospital-library/`):**
  - [catalog.html](hospital-library/catalog.html) (trình duyệt quản lý tài sản 100% offline, lọc 3 tầng, tab BOM 25 loại phòng & tab kiểm soát 42 FBX phi thư viện), [inventory.csv](hospital-library/inventory.csv) (Excel BOM `228+10`), [governed-non-library.csv](hospital-library/governed-non-library.csv) (`42` FBX), [manifest.json](hospital-library/manifest.json), `by-category/` (10 tệp JSON), `by-room/` (25 tệp JSON) và `thumbnails/` (**238/238 ảnh 3D URP 256×256 chính diện**, `bad_or_blank=0`).
  - Truy vết 100% chuỗi nguồn `212/212` FBX ↔ `ArtSource/Blender/*.blend` ↔ `tools/*.py` (`0` orphan).
- **Xác minh kỹ thuật (`WORLD-LIBRARY-Q04..Q05`, build Windows x64 `DLL 6f5ff9906fa2`, `3.460.772.195 bytes`):**
  - `CTCC_PROP_LIBRARY_VERIFY PASS items=228/228 presets=10/10 subFolders=35 thumbs=238/238 missingMeshes=0 missingMaterials=0 invalidBounds=0`.
  - `python tools/hospital_library_tool.py validate`: **`LIBRARY VALIDATE PASS`** (`228/228` 3-tier Prefabs, `10/10` presets, `238/238` 3D thumbnails, `212/212` FBX+`.blend`+`.py`, `0` orphans).
  - `CTCC_HOSPITAL_DIMENSIONS` (`72/72`), `VerifyHospitalInteriorDetails` (`PASS`), Dual-GI `558/558` và `verify_windows.ps1` D3D12 Medium 1080p **`RESULT=PASS` (48/48 nhóm)**.
  - [Tổng quan 3D 35 tiểu mục](evidence/hospital-library-thumbnails-overview.jpg) · [Cổng Visual Asset Manager](hospital-library/catalog.html) · [Cẩm nang Thư viện](hospital-prop-library-guide.md) · [Nhật ký QA](evidence/hospital-library-qa.txt)

## Nghiên cứu Chuyên sâu & Thư viện Vật dụng – Nội thất Chuẩn hóa Tái sử dụng (`DEC-WORLD-07`) · 08/12/2026

`DEC-WORLD-07` / `TASK030-K`. Thực hiện nghiên cứu chuyên sâu theo 6 nhóm quy chuẩn bệnh viện đa khoa tuyến huyện Việt Nam 1987–2012 (`Core 07/Research` `R78–R83`: `QĐ 1895/1997/QĐ-BYT`, `QĐ 437/2002/QĐ-BYT`, `TCVN 4470:2012 & TCVN 9213:2012`, `TCVN 6913:2001`, `QĐ 43/2007/QĐ-BYT` phân loại rác 4 màu, và `WHO Priority Medical Devices`), lấp đủ 8 đạo cụ chuẩn Bộ Y tế còn thiếu và tổ chức lại toàn bộ **212/212 tệp FBX** thành **Thư viện Vật dụng & Nội thất Tái sử dụng chuẩn Studio** (giữ nguyên 100% đường dẫn/GUID FBX gốc, `Save v7` và `143/143` thoại `DEC-VO-01`):

- **8 đạo cụ chuẩn Bộ Y tế mới (`CTCC_REAL_MedicalStandardKit.fbx`, `14.172 tris`, 5 bản đồ Cycles PBR 2048² `CAMPUS2_RealMedStd_*` cặp B 2005 ↔ R 2012 + atlas nhãn 4×4 `labels_moh_standard_atlas.png` sạch `AR03`):** Xe tiêm inox 2 tầng kèm hộp chống sốc phản vệ (`LIB-CLIN-013`), Cụm 4 thùng rác y tế phân loại 4 màu Vàng–Xanh–Đen–Trắng có vạch 3/4 (`LIB-HYGN-004`), Nồi hấp tiệt trùng hơi nước đứng inox (`LIB-CLIN-014`), Đèn khám bệnh cổ ngỗng 5 bánh xe (`LIB-CLIN-015`), Máy đo điện tim 3 cần ECG trên xe đẩy (`LIB-CLIN-016`), Hòm thư góp ý & Đường dây nóng (`LIB-ADMN-017`), Tủ sấy dụng cụ y tế để bàn AS-180 (`LIB-CLIN-017`) và Giá treo hồ sơ bệnh án inox 12 ngăn (`LIB-WARD-015`).
- **Tổ chức lại quy củ & Tái sử dụng (`Assets/CTCC/Art/Library/` + `tools/hospital_library_tool.py`):**
  - **228 Prefab Unity chuẩn hóa** (hướng mặt trước `+Z`, tâm đặt chuẩn theo `mountType`, gắn sẵn vật liệu cặp R/B và siêu dữ liệu `HospitalPropMeta`) chia rõ theo **8 thư mục danh mục** (`01_Ward_Furniture`..`08_Modular_Architecture`, tổng `1.010.605` tam giác đo thực tế Unity, trung bình `4.432,5` tris/Prefab).
  - **10 Cụm Bài trí Phòng lắp ghép sẵn (`09_Room_Presets/PRESET-*.prefab`)** dùng kéo-thả trực tiếp trong Unity Editor và lập chỉ mục qua `HospitalPropLibrary.asset` (`ScriptableObject`) cùng API mã hóa `PlaceLib("LIB-...")` đã chạy thực tế trong `HospitalAuthoring.RealismOverhaul.cs`.
  - **42 FBX phi thư viện quản trị rõ ràng** (`30 StoryExclusive`, `7 LegacySuperseded`, `4 CharacterRig`, `1 StoryVFX`) — đạt **0 tệp mồ côi trên 212/212 FBX**.
- **Kiểm định thực địa & Soi mắt 2 vòng (`WORLD-LIBRARY-Q01..Q03`, bản Windows x64 `DLL 8ef187224399`, `3.460.789.341 bytes`):**
  - `python tools/hospital_library_tool.py validate`: **`LIBRARY VALIDATE PASS`** (`228/228` Unity Prefabs, `228/228` measured, `10/10` presets, `212/212` FBX, `0` orphans).
  - `HospitalPropLibraryBuilder.VerifyLibraryIntegrity`: **`CTCC_PROP_LIBRARY_VERIFY PASS items=228/228 presets=10/10 missingMeshes=0 missingMaterials=0 invalidBounds=0`**.
  - `CTCC_HOSPITAL_DIMENSIONS`: **`passed=72 failed=0`**; `VerifyHospitalInteriorDetails`: **`PASS assets=15 fixed=47 B=32 solidColliders=17`**; Dual-GI `R=558 / B=558`; `verify_windows.ps1` (`D3D12 Medium 1080p`): **`RESULT=PASS` (48/48 nhóm)**.
  - Soi trực quan 2 vòng 1080p (18 + 20 khung B/R): phát hiện và khắc phục dứt điểm vị trí Hòm thư góp ý K-C/K-B lên trụ tường đặc (không đè cửa kính) và xoay hướng Nồi hấp/ECG K-D về phía hành lang. Cổng con người (`TASK010 0/6`, `TASK026–028 0/3`, `TASK009-B` diễn viên thật) giữ nguyên trạng thái mở trung thực.
  - [Cẩm nang Nghiên cứu & Vận hành Thư viện](hospital-prop-library-guide.md) · [Danh mục JSON máy đọc được (228+10)](hospital-prop-library.json) · [Bảng đối chiếu 8 đạo cụ chuẩn BYT (1080p)](evidence/hospital-prop-library-catalog.jpg) · [Nhật ký QA & SHA-256 build](evidence/hospital-library-qa.txt)

## Tinh chỉnh bàn xét nghiệm và máng đèn

`WORLD-REALISM-Q04` theo Core 05/07. Tệp FBX của bàn xét nghiệm giữ dấu chân 2,42 × 0,78 m, 3 mức LOD và một khe vật liệu. Blender xác nhận 11.624 / 5.578 / 2.551 tam giác theo LOD và render hai bộ vật liệu B 2005, R 2012. R77 đối chiếu cách xếp chai lọ bằng ảnh phòng xét nghiệm ở Việt Nam năm 2006. [Ảnh dựng Blender R/B](evidence/lab-bench-rb-blender.png)

So tệp cảnh đã chỉnh với nguồn sinh cảnh, đạt 16/16 máng ở K-B, K-C và K-D, đồng trục và ngay dưới dầm. Roslyn Unity 6000.3.28f1 biên dịch thành công assembly Editor. Module QA chạy lại đạt `RESULT=PASS` trên Windows x64 `c54284e10143` ở Medium D3D12 1080p. Lượt tinh chỉnh đang chờ ảnh trong game và hồi quy trên build mới do Unity Licensing chưa khởi tạo được trong phiên này.

## Nâng cấp Độ chân thực Toàn diện Nội thất, Vật dụng & Cơ sở vật chất (`DEC-WORLD-06`) · 07/12/2026

`DEC-WORLD-06` / `TASK030-J`. Bản Windows x64 (`Assembly-CSharp.dll` SHA-256 `c54284e10143`, tổng `3.429.075.085 bytes`) nâng cấp toàn diện độ chi tiết nội thất, thiết bị y tế, kiến trúc vi mô và không gian sống động trên toàn bộ 6 khối `K-A..K-F`, tầng hầm `B1`, Phòng `102` và sân vườn (sạch tuyệt đối `AR03`, 0 spoiler, bảo toàn 100% tọa độ khóa, `Save v7` và `143/143` thoại `DEC-VO-01`):

- **15 cụm `CTCC_INTERIOR_*` nâng cấp bake Cycles PBR thực thụ** (`tools/blender_assets/build_hospital_interior_details.py`, 75 bản đồ `CAMPUS2_Int*_{B,R}_{Color,Mask}` + `_Normal`, giữ nguyên hợp đồng 1 renderer / 1 material slot / 1 `LayerFinish` R↔B): gạch men vát cạnh 3D sau bồn rửa, gương bạc mờ phản chiếu ánh đèn, van chữ T và dây cấp nước, nhãn `XÀ PHÒNG SÁT KHUẨN` đọc sắc nét, phích nước hoa đỏ, cà mèn inox, thùng carton đóng nhãn vật tư 2005 và chăn ga gấp trong xe đồ vải.
- **5 bộ kit hiện thực mới `CTCC_REAL_*` gồm 31 sub-asset** (`tools/blender_assets/campus_v2/build_hospital_realism_kits.py`, 25 bản đồ `CAMPUS2_Real*` 2048² Cycles PBR + 9 bảng in tiếng Việt nguyên bản `tools/bake_hospital_realism_prints.py`): tủ chữa cháy PCCC, điều hòa tách khối trong/ngoài, hộp đầu giường khí y tế & dây gọi y tá, tủ điện 380V có đồng hồ ampe, 6 mẫu áp phích y tế/quy trình/giấy khen/bảng tin 6 cột, cụm bàn bác sĩ (đèn bàn xanh, máy đo huyết áp thủy ngân, ống nghe), giá áo chì X-quang, bộ 3 bể tráng phim buồng tối đèn đỏ, khay Mayo, máy hút dịch, tủ lạnh mẫu xét nghiệm, giỏ thăm nuôi, kệ nạng/ghế nhựa xếp, biển sàn ướt & xô lau, cây cảnh trong nhà & bồn cây nhiệt đới sân viện, bàn thợ & thùng phuy B1, băng ca nhà đại thể phủ vải, bếp công nghiệp chụp hút mùi inox và giá treo áo blouse giặt là.
- **Nâng cấp 6 cụm thiết bị lớn `CTCC_PROP_*`** (`XRayMachine`, `OutpatientExamSet`, `PharmacyCounter`, `LabBenchSet`, `LogisticsMachinery`, `BriefingPodium`), bổ sung vi hạt bề mặt 2 tầng (`< 4,0 m`) cho `HospitalSurface.shader`, và bố trí **176+ cụm prop** cùng dầm BTCT trần, phào chân tường/chỉ ốp gỗ `1,15 m`, bóng tiếp xúc `BedContact`, vệt phong hóa R và đèn cục bộ ấm/tiểu phẫu qua `HospitalAuthoring.RealismOverhaul.cs`.
- **Kiểm định thực tế & Soi mắt 2 vòng (`WORLD-REALISM-Q01..Q03`):**
  - `CTCC_HOSPITAL_DIMENSIONS`: **`passed=72 failed=0`** (giữ nguyên 100% kích thước TCVN và hành lang).
  - `VerifyHospitalInteriorDetails`: **`CTCC_INTERIOR_CHECK PASS assets=15 fixed=47 B=32 solidColliders=17`** (thông tuyến P.102 `1,20 m` / `2,80 m` cả R và B, `18/18` điểm sàn giường).
  - `CTCC_GI_PROBES_BAKE`: `okR=True (558 probes)`, `okB=True (558 probes)`; `CTCC_OCCLUSION_BAKE success=True (loadedScenes=9)`.
  - `verify_windows.ps1` (`D3D12 Medium 1920×1080`): **`RESULT=PASS`** toàn bộ nhóm hồi quy.
  - Chụp và soi trực quan **92 khung 1080p** (46 khung toàn viện + 46 khung đối chiếu nội thất ở cả B, R và ánh sáng trung tính N); đã phát hiện và khắc phục dứt điểm 9 lỗi nhỏ ở vòng 1 (gương bạc `WashSink`, chậu cây `LOC02`, biển sàn ướt `LOC04`, bình phong phòng khám `K-B`, tủ lạnh giữa sàn Lab `K-B`, tủ thuốc treo & áp phích không chắn kính/cửa tại `K-C`/`K-D`, băng rôn hội trường `K-E` và tủ chữa cháy hành lang giặt là `K-F`), đồng thời xác nhận sạch 100% trên bản build cuối. Cổng con người (`TASK010 0/6`, `TASK026–028 0/3`) giữ nguyên trạng thái mở trung thực.
  - [Bảng ảnh Lâm sàng & Kỹ thuật](evidence/hospital-realism-showcase-clinical.jpg) · [Bảng ảnh Nội trú, Hành chính & B1](evidence/hospital-realism-showcase-campus.jpg) · [Cận cảnh 15 cụm Cycles](evidence/hospital-interiors-detail.jpg) · [Đối chiếu R ↔ B](evidence/hospital-interiors-rb.jpg) · [Log kiểm định & SHA-256 build](evidence/hospital-realism-qa.txt)

## Nội thất vận hành An Sinh · 07/12/2026

`DEC-WORLD-05` / `TASK030-I`. Bản Windows x64 `92ff283eeea5` dựng 15 mẫu FBX và 79 cụm ở sảnh, Phòng 102, WC Phòng 101, LOC04, Khu B và các khối K-B, K-C, K-D, K-F. Nhãn và hình học tự dựng. Đối chiếu công năng tại Core 07/Research `R74–R75`. [Ảnh thiết bị](evidence/hospital-interiors-detail.jpg) · [Ảnh R và B](evidence/hospital-interiors-rb.jpg)

Hộp va chạm của thiết bị dùng SolidLayer. Phép quét Unity đạt dải vào Phòng 102 1,20 m và dải giữa 2,80 m ở R và B, sáu vị trí giường và 18/18 điểm sàn qua ngưỡng mỗi lớp. Kiểm 17 hộp va chạm cùng model và cặp vật liệu. Module QA Windows đạt 48/48 nhóm trên Medium D3D12. [Định danh build và log](evidence/hospital-interiors-qa.txt)

Kiểm trực quan 46 khung Medium D3D12 và 18 khung High D3D11 từ Player ở 1920×1080. Tại K-F, khung xe và kệ hiện trong R, túi vải và vật tư còn bày ở B. Camera trong thể tích K-F dùng ngân sách ngoại cảnh và tạm bỏ che khuất từ dữ liệu bake trong lượt render. Thẩm định chuyên gia và playtest theo Core 07.

## Phòng Nội 102 và dấu xuống cấp · 04–05/12/2026

`DEC-WORLD-04` dùng Core 03 để giải quyết chênh lệch công năng ở khu Đông tầng trệt K-A. Bản dựng trước đó đặt phòng khám và khu lấy máu tại đây. Cảnh mới đưa Phòng Nội 102 vào vùng sảnh `LOC02_Reception` và dành sáu vị trí theo Core 03. Core 05 mô tả dấu hao mòn theo lớp. Core 07/Research `R63–R73` ghi nguồn quan sát, phạm vi sử dụng và cách áp dụng.

Lượt quét đầu phát hiện lan can cầu thang lấn dải đi từ sảnh. Cửa buồng dịch về nam 0,48 m và hai ghế chờ lùi dọc tường đông. Lượt đo lại đạt **72/72** kiểm tra hình học. P.102 có 78,76 m² (13,13 m²/vị trí), cửa thông thủy 1,28 m và dải giữa hai dãy thông suốt tối thiểu 2,80 m. Cả R và B đạt phép quét từ sảnh và đủ 18 điểm có mặt sàn qua ngưỡng.

Bản Windows x64 dùng Unity 6000.3.28f1. Ca `WORLD-WEAR-Q02` chụp 22 khung 1920×1080 trên mỗi cấu hình High D3D11 và Medium D3D12 ở Intel Arc. Các cặp ảnh dùng cùng tọa độ máy và so vệt dột, sơn tróc, nệm/khung, tủ treo và khe sân. Mép trong suốt của vệt ố đã hết viền phản sáng ở cả hai cấu hình sau khi chỉnh vật liệu. [Ảnh Phòng 102](evidence/ward102-rb.jpg) · [Ảnh sân, sảnh và hành lang](evidence/hospital-weathering-rb.jpg) · [Dấu vân tay bản dựng và log kiểm thử](evidence/ward102-weathering-qa.txt)

Trên bản Windows chạy trong cửa sổ Medium D3D12, cả ba nhánh F101 qua kiểm tra va chạm, E11/E12, chuyển vùng và lưu. Bộ kiểm tra toàn game qua ca khuôn mặt Lan và hai ca đầu của cảnh bóng người B02. Ca `B02-SIL-Q03` về bóng người biến mất ở sát quầy khi bật giảm chuyển động còn lỗi. Hạng mục Phòng 102 và phong hóa đạt `WORLD-WEAR-Q01–Q02`. Chưa tổ chức playtest người chơi cho hạng mục này.

## Cơ sở vật chất An Sinh · 03/12/2026

Theo `DEC-WORLD-03`, 88 giường là quy mô thường quy của quy hoạch. Unity là mốc cho số đo và phạm vi đã dựng. Khối K-C có 4 buồng mỗi tầng, tổng 12 buồng và 48 giường. Khu B nằm ở K-A tầng 2. Sơ đồ quy hoạch và dữ liệu kỹ thuật theo [Core 03](../Core/03_World_Architecture_Bible.docx).

Ngưỡng so sánh dùng TCVN 9213:2012 cho bệnh viện quận huyện, các điều 6.1.2 và 6.3 viện dẫn TCVN 4470:2012, cùng Bảng 6 của TCVN 9213 cho lưu cấp cứu. Đồ họa biển, cửa và bình chữa cháy tham chiếu bố trí theo thời kỳ của công trình. Thẩm định chuyên gia vẫn theo TASK026–028. [TCVN 9213:2012](https://tieuchuan.vsqi.gov.vn/tieuchuan/view?sohieu=TCVN+9213%3A2012) · [TCVN 4470:2012, kích thước và diện tích](https://ktxdbinhdinh.vn/thu-vien-phap-luat/tcvn-4470-2012/) · [TCVN 2622:1995](https://tieuchuan.vsqi.gov.vn/tieuchuan/view?sohieu=TCVN+2622%3A1995)

### Kiểm hình học theo M3.1

`VerifyHospitalDimensions` triển khai phép đo của đề xuất A-01–A-03 trong kế hoạch M3.1 (`05a5bfa`) trên luồng `ReferenceScene`. Giá trị hành lang là mặt cắt hẹp nhất trong các điểm lấy mẫu. Cửa đo lúc mở. Diện tích buồng tính tới mặt trong vách kết cấu, với khu vệ sinh tính riêng.

| Phép kiểm | Kết quả Unity |
| --- | --- |
| Hành lang và đường qua giường kê B | 9/9. HALL 3,00 m, STAFF 2,10 m, K-B 3,04 m, hành lang P201–203 2,84 m, LOC06 2,62 m, hành lang điều dưỡng K-C 3,44 m. Khu B có dải thông 2,40 m qua đoạn 4,64 m có giường kê. |
| Cửa | 36/36. Cửa cáng chính K-D 2,06 m so với ngưỡng 1,60 m. Hai cửa phụ LOC04 1,40 m. Cửa X-quang 1,40 m, cửa tiểu phẫu 1,60 m, cửa buồng mới 1,28 m và cửa WC 0,86 m. |
| Diện tích trên mỗi giường | 17/17. Phòng 101 12,00 m²/giường, P201–203 7,30–7,68 m²/giường, K-C 6,98 m²/giường và lưu cấp cứu K-D 19,28 m²/giường. |

Validator kiểm ngưỡng tối thiểu theo từng chức năng. Khu đặt bốn giường ở mỗi buồng K-C đạt 27,90 m², trong dải tham chiếu 24–28 m² của Bảng 6 TCVN 4470:2012. Ghế chờ và WC nằm trong sảnh đệm. Kết quả hồi quy NavMesh gồm ba nhánh F101, hai nhánh LOC04, S1 ra sân độc lập B1 và quan sát E05b. [Log kích thước và danh mục giường](evidence/hospital-dimensions.txt)

### Kiểm bản chơi Windows

Bản Windows x64 dựng bằng Unity `6000.3.28f1`, `Campus_Interiors` SHA-256 bắt đầu bằng `30df61b853ee` và assembly bắt đầu bằng `04e815bac817`. Bake đủ 531 probe cho mỗi lớp R/B. Module QA chạy trên Direct3D 12, preset Medium, đạt 42/42 nhóm. Bộ kiểm tra hình ảnh ghi 31 ảnh ở lớp R, B và ánh sáng trung tính N. [Log Module QA](evidence/hospital-module.txt) · [Ảnh kiểm tra các hạng mục](evidence/hospital-infrastructure-gallery.jpg)

## Hồ sơ bản dựng 30/11/2026

- **Dự án:** *Ca Trực Cuối Cùng* (*The Last Night Shift*)
- **Phiên bản kiến trúc:** **An Sinh Campus V2.0** (*Real Hospital First — Horror Game Second*)
- **Chuẩn thiết kế tham chiếu:** **Core v3.6.2 — Documentation Consolidation (26/11/2026)** (`docs/Core/01…07` + `dialogue_silent_exploration_runtime.json`, `7/7` Core SHA-256 nguyên vẹn), `DEC-WORLD-01`, `DEC-V31-01..08`, `DEC-V331-01`, `DEC-VO-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`, `AR03`.
- **Ngày nghiệm thu kỹ thuật:** 30/11/2026
- **Môi trường kiểm thử:** Windows x64, Unity `6000.3.28f1` (URP 17.3 Forward+, Direct3D 12 Level 12.2), Blender `4.5.10 LTS`, CPU `Intel(R) Core(TM) Ultra 7 155H`, GPU tích hợp `Intel(R) Arc(TM) Graphics` (15.868 MiB RAM, driver `32.0.101.6127`).

---

## 1. Tóm tắt Điều hành

**Project An Sinh — Campus V2.0** đã tái thiết toàn diện Bệnh viện Đa khoa An Sinh hư cấu (giai đoạn kiến trúc **1987–2012**) từ tình trạng **vỏ kiến trúc rỗng với 14 lỗi cấu trúc** (`Campus_Interiors.unity` 107 KB) thành một **quần thể bệnh viện đa khoa tuyến huyện/khu vực hoàn chỉnh công năng trên khu đất `100 × 110 m` (`1,1 ha`)**, bao gồm cả **6 khối nhà `K-A`–`K-F`**, **tầng hầm `B1` (`LOC09–12` + hố quan sát `E05b`)**, **hệ cầu thang `S1/S2/S3` bọc kín**, **5 trạm hạ tầng kỹ thuật ngoài trời (`UT-01`–`UT-05`)**, **34 bộ mô hình 3D Blender 4.5 Cycles PBR (+`LOD0–2`)**, **191 bản đồ PBR/biển hiệu**, **8 vòng lặp âm thanh không gian 48 kHz mới** và **11 vùng vang (`AudioReverbZone`)**.

Toàn bộ công trình đã được kiểm định trung thực dưới **Chế độ Ánh sáng Kiến trúc Trung tính (`Neutral Light N`)** — tắt hoàn toàn bóng tối kinh dị, sương mù và color grading — song song với **Thực tại `R` (2012 mưa đêm)** và **Thực tại `B` (2005 vận hành)**. Bản build Windows x64 cuối cùng đạt **100% `RESULT=PASS` ở Module QA (cả `Medium` lẫn `High`, `38/38` nhóm ca thử)**, đạt **`passed=True` toàn tuyến CH01→CH05 ở cả Benchmark 1080p `Medium` (`gpu50 = 10,45 ms` ≤ ngân sách `14,73 ms`, `wall50 = 11,00 ms` ~90,9 FPS) lẫn `High` (`gpu50 = 17,50 ms`, `wall50 = 18,81 ms` ~53,2 FPS)** trên GPU tích hợp Intel Arc, và không vi phạm bất kỳ tọa độ khóa, canon hay hợp đồng gameplay nào của Core v3.6.2.

---

## 2. Đối chiếu Trước Nâng cấp (Pass 0 / Campus-v1) · Sau Nâng cấp (Campus V2.0) · Bệnh viện Thực tế Việt Nam (1987–2012)

| Hạng mục | Chuẩn Bệnh viện Đa khoa tuyến huyện/khu vực VN (1987–2012: `TCVN 4470:1995/2012`, `52 TCN-CTYT 0041:2005`) | Hiện trạng Trước Nâng cấp (Campus-v1 / Pass 0) | Hiện trạng Sau Nâng cấp (Campus V2.0 — Đã kiểm chứng trên build) | Đánh giá khách quan |
| --- | --- | --- | --- | --- |
| **Tổng mặt bằng & Phân luồng** | `1–1,5 ha`, tách 4 luồng (Ngoại trú / Cấp cứu / Nội trú / Hậu cần – Nhà xác), đặt nhà xác–bếp–nồi hơi–rác y tế cuối hướng gió. | Đã có khung 6 khối & 4 cổng (`DEC-WORLD-01`), nhưng `K-B/C/E` vỏ rỗng, `K-F` hộp đặc, `Sân sau -1,90 m` & `Ram nhà xác` đặt trong `Campus_Interiors` gây thủng địa hình khi unload. | 6 khối hoàn chỉnh công năng + 4 cổng Cycles (`G1–G4`) + 5 trạm ngoài trời (`UT-01` Trạm Oxy, `UT-02` TBA 250kVA, `UT-03` Nhà rác y tế, `UT-04` Căng-tin Nước sôi, `UT-05` Cột cờ & Bảng tin); hố sân sau & ram nhà xác cố định vĩnh viễn tại `Campus_Grounds` có lan can an toàn. | **Đạt chuẩn bệnh viện thực tế** về phân khu và phân luồng (`W-Q01`–`W-Q04`). |
| **Khối K-A (Nhà chính 1987, 3F + B1)** | Khung BTCT nhịp 4 m, mặt tiền kính–vữa vôi–sơn dầu chân tường 1,15 m, gạch bông gió cầu thang, buồng 4 giường, hố thang tách sàn 2F/3F. | Ngoài lõi CH01–02 (`LOC01–04`), phần phụ trợ 1F–3F rỗng không sàn/vách; cầu nối `K-D` cụt vào tường & lấn `Sân Sáng`; hở tường 1–2 m ở 3F & `Sân Sáng`; `S1` 2F/3F hở vực 4–8 m trong void đen. | Đóng kín 100% khe tường/mái; lấp đầy phụ trợ 1F (`KA-101W..108N`, `KA-KD-LINK` không lấn `Sân Sáng`), buồng bệnh 2F (`P.201–P.207`, tách sạch hố thang `S1` tại `x=[-11..-0.9]`), phòng 3F (`KA-301..303`); bọc kín cầu thang `S1/S3` kèm lan can terrazzo–gỗ lim & gạch bông gió tối ưu (`956 tris`). | **Đạt chuẩn kiến trúc & an toàn thực tế** (`BOARD_01`, `BOARD_04`, `BOARD_05`). |
| **Khối K-B (Ngoại trú 2F, 1998–2002)** | Sảnh chờ ghế inox, Quầy Đón tiếp–Thu ngân BHYT, Quầy Phát thuốc, phòng khám chuyên khoa (giường khám, bình phong, bàn BS), tầng 2 Xét nghiệm/Siêu âm. | Lớp vỏ ngoài kín kính mờ, bên trong rỗng hoàn toàn (`0` phòng, `0` nội thất); xe máy bãi gửi bay lơ lửng `+24 cm` trên cỏ. | Mặt đứng kính trong nhìn xuyên nội thất; tầng 1 có Sảnh chờ + Quầy Đón tiếp BHYT + Quầy Phát thuốc xoay đúng hướng sảnh + 4 Phòng khám (Nội/Ngoại/Nhi/TMH) + Phòng Xét nghiệm gạch men trắng (kính hiển vi, máy ly tâm); tầng 2 Siêu âm/CLS; bãi xe đổ nền bê tông chống bay. | **Đạt chuẩn thực tế** về bố cục & trang bị (`BOARD_03`). |
| **Khối K-D (Cấp cứu & X-Quang 1F, 1995–2000)** | Mái đón xe 115, khu phân loại, khoang hồi sức (cáng, bình oxy, đèn mổ trần, xe cấp cứu ngừng tuần hoàn), lưu cấp cứu, tiểu phẫu, phòng X-Quang chì có buồng tối. | Chỉ có 3 cáng + 1 bình oxy chìm `−4 cm` đặt trên sàn phẳng, hở 1 m mặt Nam/Bắc và chồng 2 m mặt Đông. | Vá kín toàn bộ vỏ; hoàn thiện 5 khu công năng thật (`KD-101..105`): Mái đón xe 115, Tiếp nhận–Phân loại, Hồi sức 3 khoang (cáng, bình phong, `CrashCart` đỏ, đèn tiểu phẫu trần), Lưu bệnh 4 giường, Tiểu phẫu–Bó bột, và Phòng X-Quang 1998 có máy trục đứng ray sàn + vách chì (`BOARD_03`). | **Đạt chuẩn thực tế** (mặt nhìn xuyên cả `N`, `B`, `R` tại `BOARD_02`, `BOARD_03`). |
| **Khối K-C (Nội trú 3F, 2001–2004)** | Quy hoạch 14 buồng 4 giường, ban công Nam, trạm điều dưỡng và tháp thang Đông. | Vỏ ngoài thiếu 2 m ở 4 mặt, bên trong rỗng. | Unity sinh 4 cụm 4 giường mỗi tầng, tổng 12 cụm và 48 giường. Các ảnh `BOARD_04` ghi lại vỏ, thang và nội thất của bản dựng. | Số buồng thực tế đã đối chiếu lại theo `DEC-WORLD-03`. |
| **Khối K-E (Hành chính 2F, 1990s)** | Sảnh vào hướng sân, phòng KHTH, Kế toán, Lưu trữ hồ sơ bệnh án tầng 1; Hội trường Giao ban bệnh viện & TCHC tầng 2. | Vỏ rỗng chồng bay 2 m ở Nam/Bắc, **không có cửa hay sảnh vào**. | Vá kín bay, bổ sung mái sảnh vào phía Đông (`x=-26, z=52`), hoàn thiện phòng KHTH/Kế toán/Lưu trữ tầng 1 và **Hội trường Giao ban tầng 2** (bục phát biểu, phông rèm nỉ, biển hội trường, 5 dãy × 3 băng ghế khán phòng, `BOARD_04`). | **Đạt chuẩn thực tế** về công năng hành chính bệnh viện Việt Nam. |
| **Khối K-F (Hậu cần, Kỹ thuật & Đài nước)** | Bếp ăn bệnh nhân (nồi hơi inox, sàn gạch men), Nhà giặt/hấp tiệt khuẩn, Phòng nồi hơi nối ống khói gạch + Máy phát dự phòng 150kVA, Đài nước +17,5 m & nhà bơm. | Một khối hộp kín đặc `Box("K-F main shell")`, không có ống khói hay không gian bên trong. | Thay hoàn toàn bằng nhà xưởng 4 khoang thực thể có cửa cuốn mở hé, lanh-tô kín góc, sàn bê tông/gạch men, **Ống khói gạch 12,2 m**, Nồi hơi, Máy phát 150kVA, Máy giặt công nghiệp, Bếp nồi nấu inox và cụm bơm tăng áp cạnh Đài nước +17,5 m (`BOARD_01`, `BOARD_04`). | **Đạt chuẩn thực tế** (loại bỏ hoàn toàn hộp giả). |
| **Tầng trên `LOC05–08` & Hầm `B1` (`LOC09–12`, `E05b`)** | Hành lang tay vịn chuẩn 0,8 m, biển khoa phòng rõ ràng, hầm kỹ thuật có dàn ống MEP/bơm, nhà đại thể ốp gạch men trắng với tủ lạnh inox 6 ngăn & bàn khám nghiệm, cửa lưới thép an ninh, hố kỹ thuật bê tông thoát nước. | Trần B1 nhô `+6 cm` xuyên bãi cỏ; tay vịn `LOC06` bay lơ lửng & xoay ngang 90°; bảng `PZ04` chồng chéo; `AN05` dùng cáng scale làm xe lăn giả; hố `E05b` lát gạch hoa nội thất & bậc hộp thô; `LOC09/10` thiếu thiết bị đặc trưng. | Hạ trần B1 xuống `-0,175 m` (dưới cỏ `-0,16 m`); sửa tay vịn `LOC06` gắn sàn đúng chiều; tách rõ `PZ04`/`BedStatusBoard`; thay bằng **Xe lăn inox thật (`AN05`)**; trang bị **Tủ lạnh nhà xác 6 ngăn & Bàn khám nghiệm inox (`LOC10`)**, **Giàn ống MEP & cụm bơm (`LOC09`)**, **Cửa kính lưới thép `G06`** nhìn xuyên `LOC12` không bị Umbra che; đổ sàn **bê tông ngoài trời + cửa bịt gạch 2004 & bậc vỡ Cycles** cho hố `E05b`; trang bị đầy đủ `LOC07` & `LOC08` (`BOARD_05`, `BOARD_06`). | **Vượt trội về độ chân thực & độ chính xác kỹ thuật** (không còn lỗi va chạm hay che khuất). |
| **Ánh sáng, Vật liệu PBR & Âm thanh không gian** | Không phụ thuộc bóng tối; vật liệu inox/bê tông/gạch men đọc đúng độ nhám/phản xạ; âm học phân vùng (hầm vang ẩm, sảnh/hành lang, sân gió). | Thiếu `ReflectionProbe` tại `LOC05/09/CAMPUS_EXT`; thiếu `LightProbe` tại `K-B..K-F/LOC12`; `PC_Low_RPAsset` chưa cấu hình; chỉ có 4 `AudioReverbZone`; thiếu chế độ kiểm định ánh sáng trung tính. | Mở rộng **Dual-GI `531` probe (`R=531, B=531`)**, thêm `ReflectionProbe` cho `LOC05`, `LOC09`, `CAMPUS_EXT`, hiệu chỉnh `inox_brushed` satin PBR; thêm **8 vòng lặp 48 kHz** + nâng lên **11 `AudioReverbZone`**; hoàn thiện **Chế độ Ánh sáng Trung tính (`N`)** có cubemap trời âm u nhân tạo. | **Đạt chuẩn thẩm định AAA** (hình khối & vật liệu đứng vững dưới ánh sáng ngày trung tính). |

---

## 3. Danh mục Sản phẩm Bàn giao & Dấu vân tay (Build Identity)

### 3.1. Bản dựng Windows x64 D3D12 cuối cùng

- **Thư mục bản dựng:** [output/campus-v2/final/windows/](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/windows/CaTrucCuoiCung.exe) (`3.122.972.524 bytes` / `2,91 GiB`)
- **Executable (`CaTrucCuoiCung.exe`):** `667.136 bytes` · `SHA-256 = fbd073ca59c4918edbc6704f5393cf59021173af11714c00db4212c50117492b`
- **Managed Assembly (`Assembly-CSharp.dll`):** `SHA-256 = 5067c303b457e90520eb3c54b29d53cb0340120f23fd40fcac9c6d3aab94e661`
- **Thông số dựng Unity Editor (`build_m2.ps1`):**
  - `CTCC_AUDIO_WIRED`: `23 VO clips (DEC-VO-01 filtered out 13 non-VO WAVs), lanMotif=True`
  - `CTCC_GREYBOX_PASS` & `CTCC_WQ03_PASS`: `10/10` tuyến đường & kiểm tra cáng `0,72 m`, `W-Q02` (`S1` độc lập B1), `W-Q03` (quan sát `E05b` trước `G06` & `LOC12` bịt kín) đều **PASS**
  - `CTCC_GI_PROBES_BAKE`: `okR=True (118,3s, 531 probes)`, `okB=True (102,2s, 531 probes)`
  - `CTCC_OCCLUSION_BAKE`: `success=True, activeScene=AnSinh_Bootstrap, loadedScenes=9` (`smallestOccluder = 3,5 m`, lọc không đặt `OccluderStatic` lên kính & nội thất)
  - `CTCC_SCENE`: `additive-8regions`, **`3.567` cặp vật liệu R/B**, **`2.073` đối tượng tĩnh**

| Unity Scene | Kích thước (bytes) | SHA-256 (bản build cuối) | Vai trò trong Campus V2.0 |
| --- | ---: | --- | --- |
| `AnSinh_Bootstrap.unity` | `104.291` | `f0e8196a4b131341a4e8372d2f9e0316bdbedcc50eeb28f15439a50fb5290ebf` | Scene điều phối 8 vùng streaming & Dual-GI |
| `Campus_Grounds.unity` | `7.511.018` | `f55c52cbf393b84aeccc7bf871bd19af41f9b8f342e7f1bc850a665bf5bc85b7` | Tổng thể 6 khối kính trong, 5 trạm `UT-01..05`, Sân sau `-1,9 m` & Ram nhà xác `-3,4 m` cố định |
| `Campus_Interiors.unity` | `4.132.434` | `b83ca4a1af5c90c6cd56aab5093f672e7218ef61f53781fa1235fd5a4f23cb01` | Toàn bộ nội thất công năng 6 khối (`WingGroup_KA_Annex..KF`) — **tăng 38,6× từ 107 KB** |
| `LOC01_Exterior.unity` | `1.063.060` | `614e933dce76a3d12ac33fb198bdcb456c4c4f151ee8e4c101eb30698854a67a` | Lõi cổng đêm CH01 (`T01/T02`, `AP00/01`, `WR05`) bảo toàn 100% |
| `LOC02_Reception.unity` | `766.626` | `1e50bd3fc578fb0418ff55212228e70314fbe7c3949a20770e622d0faa84cd23` | Sảnh lễ tân & `S1` bảo toàn 100% |
| `LOC03_Ward101.unity` | `2.377.172` | `6ddcc63e510088ed5350431a5dfcf3a5bfca9370e9d5547c37f1a3e76e400fe8` | Phòng 101 & hành lang đôi (`DEC-V361-CH01-01` thuần khiết giường 4) |
| `LOC04_Emergency.unity` | `445.226` | `afcff43e1408dc7c2808d19ac84ae705d8f74b425b6a9f39755a0b598c460d13` | Ngưỡng cấp cứu & kết nối `KA-KD-LINK` |
| `LOC05_ArchiveWing.unity` | `1.577.545` | `551876df65124c96e3e54d0e0ff3c5f0d24a0e68df202d93256d095d1ca4ba37` | Tầng 2–3 (`S1/S3` bọc kín, `LOC05–08`, xe lăn `AN05`, nội thất `LOC07/08`) |
| `LOC09_ServiceWing.unity` | `913.719` | `5f162af22533bab10baaf9e5f7d07ab5d00348904a0d910a6101db61eac4468d` | Hầm B1 (`LOC09–12`, tủ lạnh 6 ngăn, bàn giải phẫu, cửa `G06`, hố bê tông `E05b`) |

### 3.2. Tài sản gốc, Mã nguồn & Hồ sơ Kiến trúc

- **Hồ sơ kiến trúc & bản vẽ 2D đồng bộ 1:1:**
  - **Phần II · Đặc tả Kiến trúc 3D Campus V2.0** *(hợp nhất trực tiếp ở nửa sau cùng tài liệu này)*
  - [campus-layout-concept.json](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/prototype/campus-layout-concept.json) (`revision: "Campus-v2"`)
  - [campus-master-plan.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/campus/campus-master-plan.png), [campus-floors-B1-3F.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/campus/campus-floors-B1-3F.png), [campus-sections.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/campus/campus-sections.png) (tạo bởi [draw_campus_plans.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/draw_campus_plans.py))
- **Blender 4.5 Cycles PBR Assets (34 `.blend` + 34 `.fbx` có `LOD0–2` + 30 bộ atlas cặp B/R):**
  - Scripts: [campus_v2_lib.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/blender_assets/campus_v2/campus_v2_lib.py), [build_campus_v2_arch.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/blender_assets/campus_v2/build_campus_v2_arch.py), [build_campus_v2_equipment.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/blender_assets/campus_v2/build_campus_v2_equipment.py), [build_campus_v2_mep_site.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/blender_assets/campus_v2/build_campus_v2_mep_site.py)
  - Nguồn `.blend`: `ArtSource/Blender/CampusV2/` (`34` tệp) · Bản in: `ArtSource/CampusV2/prints/` (`18` tệp) · FBX: `Prototype/Assets/CTCC/Art/Meshes/` · PBR/Biển: `191` tệp PNG
- **Vật liệu PBR, Biển hiệu & Âm thanh 48 kHz:**
  - [bake_campus_v2_surfaces.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/bake_campus_v2_surfaces.py) (5 bộ vật liệu 1024², 2 DBuffer decals, 18 biển hiệu/sơ đồ)
  - [bake_campus_v2_audio.py](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/tools/bake_campus_v2_audio.py) (8 vòng lặp 24 s / 48 kHz mono 16-bit thuần NumPy)
- **Mã nguồn Unity Editor & Runtime:**
  - Mới: [HospitalAuthoring.CampusV2.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.CampusV2.cs)
  - Nâng cấp: [HospitalAuthoring.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.cs), [HospitalAuthoring.Art.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Art.cs), [HospitalAuthoring.Campus.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Campus.cs), [HospitalAuthoring.Expansion.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Expansion.cs), [HospitalAuthoring.Zones.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Zones.cs), [HospitalAuthoring.Lighting.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Lighting.cs), [HospitalScene.Performance.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Runtime/HospitalScene.Performance.cs), [EnvironmentalAudio.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Runtime/EnvironmentalAudio.cs), [HospitalGame.Benchmark.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Runtime/HospitalGame.Benchmark.cs), [HospitalGame.Loc02Shots.cs](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/Assets/CTCC/Runtime/HospitalGame.Loc02Shots.cs)
- **Bản quyền & Danh mục Tài liệu:** [ThirdPartyNotices.md](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/ThirdPartyNotices.md) (100% tài sản Campus V2.0 tự dựng thủ tục/Cycles/NumPy, không dùng tài nguyên có bản quyền hay tên bệnh viện có thật, tuân thủ `AR03`), [docs/Core/INDEX.md](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/INDEX.md).

---

## 4. Kết quả Kiểm thử Tự động (QA) & Benchmark Hiệu năng (Bản Build Cuối)

### 4.1. Ma trận Kiểm thử Tự động (Tách biệt theo Cấp độ Bằng chứng)

| Hạng mục kiểm thử | Preset / Điều kiện | Trạng thái | Bằng chứng trực tiếp |
| --- | --- | --- | --- |
| **Core v3.6.2 Integrity & SHA-256** | `project_docs.py check` & `hashes` | **PASS** (`7/7` tệp, `28` sheet, `100` task DAG khớp) | Đầu ra kiểm tra trực tiếp 30/11/2026 |
| **Editor Geometry, NavMesh & Lighting Gate** | `build_m2.ps1` (`VerifyBlockout`, `Dual-GI`, `Umbra`) | **PASS** (`CTCC_GREYBOX_PASS`, `CTCC_WQ03_PASS`, `R=531/B=531`, `9 scenes` occlusion) | Log dựng `output/campus-v2/final/windows` |
| **Module QA Suite (Windows x64 D3D12)** | `Medium` (1920×1080) | **PASS (`38/38` nhóm, `RESULT=PASS`, exit 0)** | [qa-module-medium/gameplay.txt](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/qa-module-medium/gameplay.txt) |
| **Module QA Suite (Windows x64 D3D12)** | `High` (1920×1080) | **PASS (`38/38` nhóm, `RESULT=PASS`, exit 0)** | [qa-module-high/gameplay.txt](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/qa-module-high/gameplay.txt) |
| **Benchmark CH01→CH05 (`-ctcc-expansion true`)** | `Medium` (1920×1080, 18.947 khung, 62 actions) | **PASS (`passed=True`, `gpu50=10,45 ms ≤ 14,73 ms`)** | [bench-medium/result.txt](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/bench-medium/result.txt) · [frames.csv](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/bench-medium/frames.csv) |
| **Benchmark CH01→CH05 (`-ctcc-expansion true`)** | `High` (1920×1080, 11.277 khung, 62 actions) | **PASS (`passed=True`, `gpu50=17,50 ms`)** | [bench-high/result.txt](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/bench-high/result.txt) · [frames.csv](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/bench-high/frames.csv) |
| **Player Input QA (Real Keyboard/Mouse)** | `Medium` (1920×1080) | **PENDING_FOCUSED_RUN** (đã xác minh đi thực tế qua `Affirmed`, `Unverified`, `S1`, `CH03`, `CH04` tới `CH05-CP02B`/`G05.opened` ở lần chạy 480s; lần chạy 900s không nhận focus màn hình Windows nên báo `Input QA needs a focused Windows player` — xem Mục 6) | [qa-input-rerun/input-save/auto.json](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/qa-input-rerun/input-save/auto.json) · [qa-input-final/gameplay.txt](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/qa-input-final/gameplay.txt) |
| **Thẩm định Hình ảnh Trực tiếp (`N` / `R` / `B`)** | `High` (1920×1080, 34 góc / 90 ảnh PNG + 6 bảng) | **PASS** (đã kiểm tra trực tiếp 6/6 bảng, 0 lỗi hình học/culling/kim loại đen) | `output/campus-v2/final/comparisons/BOARD_01..06.png` |
| **Video Walkthrough 1080p H.264** | `High` (`N` 24fps + `R` 16fps) | **PASS** | `campus-v2-walkthrough-neutral.mp4` & `campus-v2-walkthrough-R.mp4` |
| **Cổng Con người (`TASK010`, `TASK026–028`)** | Playtest mù 6 người & thẩm định 3 chuyên gia | **CHƯA CHẠY (`0/6`, `0/3`)** — ngoài phạm vi tự động hóa | [human-gates-and-errata.md](../operations/human-gates-and-errata.md) |

### 4.2. Bảng Đo Hiệu năng Chi tiết (1920×1080, `render_scale = 1.0`, `Expansion ON`, Intel Arc iGPU)

| Chỉ số | Ngân sách dự án (`TASK031-D` Medium) | **Medium (18.947 khung)** | **High (11.277 khung)** | Ghi chú kỹ thuật |
| --- | --- | ---: | ---: | --- |
| **`gpu_ms` P50** | `≤ 14,73 ms` | **`10,451 ms`** (**dư 4,28 ms**) | `17,503 ms` | `StairwellBreezeBay` giảm `-96,4%` tris + `CAMPUS_WINGS` render culling |
| **`gpu_ms` P95 / P99** | — | `16,387 ms` / `19,871 ms` | `26,611 ms` / `33,782 ms` | Ổn định xuyên suốt 62 bước từ `LOC01` đến `LOC08`/`LOC11` |
| **`wall_ms` P50 (FPS)** | `≤ 16,60 ms` (`≥ 60 FPS`) | **`11,002 ms` (~90,9 FPS)** | `18,808 ms` (~53,2 FPS) | Vượt xa mục tiêu 60 FPS ở Medium trên iGPU |
| **`wall_ms` P95 / P99** | — | `18,259 ms` / `23,375 ms` | `29,598 ms` / `41,720 ms` | — |
| **`main_ms` P50 / `render_ms` P50** | — | `3,861 ms` / `1,599 ms` | `4,971 ms` / `2,106 ms` | CPU nhẹ, không nghẽn main thread |
| **`draws` P50 / P95** | — | `399` / `1.105` | `674` / `1.778` | SRP Batcher + Umbra Occlusion 9 scenes |
| **`setpass` P50 / P95** | — | `58` / `127` | `92` / `188` | — |
| **`triangles` P50 / P95** | — | `79.581` / `617.453` | `202.987` / `1.169.793` | `851` `LODGroup` hoạt động mượt |
| **Bộ nhớ hệ thống (Max)** | — | `2,59 GiB` (`Unity 380,0 MiB`) | `2,83 GiB` (`Unity 387,6 MiB`) | `678` streaming textures, `841,9 MB` active mips |
| **Runtime Nav/Probe/Save Stalls** | `0 ms` | **`0,000 ns`** (P50/P95/Max) | **`0,000 ns`** (P50/P95/Max) | Đảm bảo zero stutter do bake/save nền |

---

## 5. Bằng chứng Hình ảnh & Video (Bản Build Cuối)

### 5.1. 6 Bảng Đối chiếu 1920×892 (Trực tiếp kiểm chứng dưới Ánh sáng Trung tính `N`, `R`, `B` & Trước/Sau Pass 0)

1. [BOARD_01_Campus_Aerial_Neutral.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_01_Campus_Aerial_Neutral.png) — Tổng mặt bằng 6 khối, mặt chính `K-A` 1987, sân `K-B` + `UT-04` Quầy Nước sôi–Căng-tin + Cột cờ, khối `K-F` + Ống khói 12,2 m + Đài nước dưới ánh sáng trung tính `N`.
2. [BOARD_02_RB_Neutral_Comparison.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_02_RB_Neutral_Comparison.png) — Đối chiếu trực tiếp 3 chế độ `Layer R (2012)` · `Layer B (2005)` · `Neutral N` toàn cảnh Tây Nam, Sảnh Cấp cứu `K-D` & Xe 115, và `UT-01` Trạm Oxy + Lan can Sân sau hạ cốt.
3. [BOARD_03_KB_KD_Clinical_Interiors.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_03_KB_KD_Clinical_Interiors.png) — Nội thất `K-B` (Sảnh chờ, Quầy tiếp nhận BHYT, Quầy thuốc xoay đúng hướng, Phòng khám ngoại trú, Phòng Xét nghiệm) & `K-D` (Hồi sức cấp cứu 3 khoang `N`/`B`, Phòng X-Quang 1998).
4. [BOARD_04_KC_KE_KF_Interiors.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_04_KC_KE_KF_Interiors.png) — Nội thất `K-C` (3 tầng ban công Nam, Buồng bệnh 4 giường), `K-E 2F` (Hội trường Giao ban), `K-F` (Nồi hơi–Máy phát 150kVA, Bếp inox–Giặt là đã bịt kín góc mái) & `K-A 2F` (Buồng `P.202` đầy đủ tường cửa sổ Nam).
5. [BOARD_05_Upper_Fixes_BeforeAfter.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_05_Upper_Fixes_BeforeAfter.png) — Đối chiếu Trước (Pass 0 `S1/LOC05` void đen) / Sau (Campus V2.0 `S1 West Gallery` bọc kín, xe lăn inox `AN05`, tách sạch `PZ04`/`BedStatusBoard`, tay vịn `LOC06`, `LOC07` bục đọc `AN03`, `LOC08` Phòng Giám đốc nguyên vẹn tường Bắc).
6. [BOARD_06_B1_Morgue_E05b.png](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/comparisons/BOARD_06_B1_Morgue_E05b.png) — Đối chiếu Trước (Pass 0 hố `E05b` gạch hoa nội thất) / Sau (`E05b` bê tông ngoài trời + cửa bịt gạch 2004 + bậc vỡ Cycles ở `N` & `R`; `LOC09` giàn ống MEP + bơm + `PZ07`; `LOC10` tủ lạnh 6 ngăn inox + bàn khám nghiệm inox; `LOC11→LOC12` cửa kính lưới `G06` nhìn xuyên giường Khu C, hết chạm biển).

### 5.2. Video Walkthrough 1080p H.264 MP4

- **Walkthrough Ánh sáng Trung tính (`N`, 24 fps, 1.077 khung, ~44,9 s):** [campus-v2-walkthrough-neutral.mp4](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/campus-v2-walkthrough-neutral.mp4) (`59.898.220 bytes` · `SHA-256 = 0138fc0ce524fecca6b3336f092aecd2b293277b59f7e1d22d486bbb02a24c84`)
- **Walkthrough Thực tại R 2012 (`R`, 16 fps, 1.179 khung, ~73,7 s):** [campus-v2-walkthrough-R.mp4](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/output/campus-v2/final/campus-v2-walkthrough-R.mp4) (`34.857.144 bytes` · `SHA-256 = 8a4fef9c131a1c896b2c90c2e6d27aa88b0dcfbf17f7c28aede6f015420b3be7`)
- **Bộ 90 ảnh tĩnh gốc 1080p (`V2-01`–`V2-34`):** `output/campus-v2/final/shots/`

---

## 6. Công khai Minh bạch các Hạn chế Chưa giải quyết & Hạng mục Chờ Phê duyệt

Để tuân thủ nghiêm nguyên tắc **không đánh đồng thiết kế, triển khai và nghiệm thu**, báo cáo công khai rõ **4 giới hạn thực tế** hiện còn mở:

1. **Phạm vi tương tác gameplay của các cánh mở rộng `K-B`, `K-C`, `K-D`, `K-E`, `K-F`:**
   - Trong Campus V2.0, toàn bộ 6 khối đã được hoàn thiện đầy đủ kiến trúc, mặt đứng kính trong, phân phòng, nội thất y tế/kỹ thuật, ánh sáng R/B/N và âm thanh không gian để loại bỏ hoàn toàn tình trạng vỏ rỗng/phòng giả.
   - Tuy nhiên, theo đúng phạm vi tuyến chơi hiện khóa trong `Core 04` (`CH01–CH05`, `DEC-V331-01`), các khối `K-B`, `K-D`, `K-F` vẫn được chốt rào tôn tháo dỡ ở thực tại `R` và không mở tuyến điều tra tương tác `CH06–CH08` (chưa xây NavMesh tự do hay đạo cụ tương tác mới ngoài tuyến `LOC01–LOC12`). Phần nội thất V2.0 là nền tảng kiến trúc/mỹ thuật sẵn sàng cho các chương về sau mà không làm phá vỡ cấu trúc cốt truyện hoặc ngân sách hiệu năng.
2. **Player Input QA toàn tuyến (`-PlayerInput`):**
   - Module QA (`Medium` & `High`, `38/38` nhóm) và Full-Campaign Benchmark (`Medium` & `High`, 62 actions CH01→CH05) đã **PASS 100%** trên bản build cuối.
   - Riêng `-PlayerInput` (mô phỏng bàn phím/chuột thời gian thực trên cả 3 nhánh + CH01–CH05, cần ~9–11 phút và yêu cầu cửa sổ Windows luôn ở chế độ foreground có focus): lần chạy 480s đã vượt qua toàn bộ `Affirmed`, `Unverified`, `S1`, `CH03`, `CH04` tới `CH05-CP02B` (`G05.opened`), còn lần chạy 900s không nhận được focus desktop nên thoát sớm (`Input QA needs a focused Windows player`). Cần chạy lại 1 lần `verify_windows.ps1 -PlayerInput -TimeoutSeconds 900` trong phiên màn hình desktop đang mở khóa để chốt thêm dấu `RESULT=PASS` trọn vẹn cho hạng mục mô phỏng phím/chuột.
3. **Đồng bộ tệp Core `.docx`/`.xlsx` (Tầng 1) theo `DEC-WORLD-02`:**
   - **ĐÃ HOÀN TẤT (30/11/2026 theo yêu cầu trực tiếp của người dùng):** Đã rà soát toàn bộ 7 tệp Core (`01`–`07`), ghi nhận quyết định **`DEC-WORLD-02`** trong `07_Production_Database.xlsx`, cập nhật mặt bằng tổng thể, tọa độ `K-C (22;46)→(48;68)`, bảng 6 khối + `UT-01..05`, thay 5 hình minh họa cũ & chèn bản vẽ 4 tầng vào `03_World_Architecture_Bible.docx`, đồng bộ `05`/`06`/`01`/`02`/`04`/`07`, cập nhật `RELEASE-NOTES.md`, `CHANGELOG.md`, `SHA256SUMS.txt` (`11/11` khớp) và giữ nguyên vẹn 100% `dialogue_silent_exploration_runtime.json`.
4. **Các cổng con người chưa thực hiện (`TASK010`, `TASK026–028`):**
   - Playtest mù 6 người chơi mới (`TASK010`: `0/6`) và thẩm định 3 chuyên gia độc lập (`TASK026` Môi trường/Vật liệu, `TASK027` Kiến trúc/Lịch sử bệnh viện VN, `TASK028` Giọng nói/Âm thanh: `0/3`) là cổng nghiệm thu thủ công bắt buộc trước khi đóng mốc M2/Art Lock, chưa thể thay thế bằng kiểm thử tự động.

---

## Phần II · Hồ Sơ Đặc Tả Kiến Trúc & Quy Hoạch Công Năng 6 Khối + B1 (Campus V2.0)

*(Hợp nhất từ `docs/campus/an-sinh-campus-v2-architecture-spec.md` để gom trọn bộ Đặc tả Kiến trúc và Báo cáo Nghiệm thu Campus V2.0 trong một hồ sơ duy nhất, bảo toàn đường dẫn được Core 03 dẫn chiếu.)*

### PROJECT AN SINH — CAMPUS V2.0: HỒ SƠ KIẾN TRÚC & QUY HOẠCH CÔNG NĂNG TỔNG THỂ

- **Dự án:** *Ca Trực Cuối Cùng* (*The Last Night Shift*)
- **Triết lý thiết kế:** **Real Hospital First — Horror Game Second** (Thiết kế một bệnh viện đa khoa tuyến huyện/khu vực Việt Nam giai đoạn **1987–2012** có thể tồn tại và vận hành thực sự ngoài đời thực trước khi áp đặt lớp bối cảnh kinh dị và hai thực tại **R 2012 ↔ B 2005**).
- **Nguồn chuẩn & Ràng buộc bảo toàn:** Core v3.6.2 (`docs/Core/01…07`), `DEC-WORLD-01`, `DEC-V33-06` / `DEC-V331-01`, `DEC-V36-CH01-01` / `DEC-V361-CH01-01`, `DEC-VO-01`, `AR03` (100% hư cấu), `docs/prototype/layout.json` (khóa tuyệt đối toàn bộ tọa độ `LOC01–12`, `AP00–11`, `AN01–08`, `G01–G08`, `S1/S2/S3`, `E01–E12`, `F101`, `WR05`, Save v7).
- **Chuẩn đối chiếu kiến trúc y tế Việt Nam thời kỳ 1987–2012:**
  - `TCVN 4470:1995` & `TCVN 4470:2012` (Tiêu chuẩn thiết kế Bệnh viện Đa khoa — hành lang giữa ≥ 2,4–3,0 m có tay vịn cao 0,75–0,80 m, hành lang bên ≥ 1,8–2,4 m, chiều cao thông thủy phòng thường ≥ 3,0 m, phòng thủ thuật/phẫu thuật ≥ 3,3 m, tách 5 khối chức năng).
  - `52 TCN–CTYT 0041:2005` & `TCVN 9213:2012` (Tiêu chuẩn thiết kế Bệnh viện Quận/Huyện quy mô nhỏ 50–100 giường hạng III — tách 4 luồng giao thông, đặt nhà đại thể/bếp/giặt/rác thải ở cuối hướng gió với cổng hậu cần riêng).
  - Đối chiếu hình thái phát triển nhiều giai đoạn của các bệnh viện công lập Việt Nam thời kỳ Đổi Mới (BVĐK Củ Chi 2002/2004, BVĐK Long Thành, hồ sơ JICA BV Trung ương Huế 2003 & Đà Nẵng 2004–2005): khung BTCT nhịp 4 m, gạch bông gió cầu thang, ốp chân tường sơn dầu xanh 1,15 m / gạch men lửng, sàn gạch bông 20×20 cm và đá mài granito, phòng X-quang có buồng tối tráng phim ướt thủ công, giường inox + tủ đầu giường inox + quạt trần Vinawind, bảng nội quy khung kính.

---

#### 1. Kiểm toán Hiện trạng (Campus-v1 / World-Realism) & 14 Lỗi Cấu trúc Cần Khắc phục

Cuộc kiểm toán trực tiếp toàn bộ mã nguồn Unity (`HospitalAuthoring.*.cs`, `HospitalScene.*.cs`, `ZoneRegion.cs`, `RegionStreamer.cs`, `HospitalGame.QA.cs`, `HospitalGame.Benchmark.cs`), 9 tệp `.unity`, 150 FBX Blender và ảnh chụp thực tế 1080p phát hiện **14 khiếm khuyết cốt lõi**:

1. **5/6 khối nhà chỉ có lớp vỏ kiến trúc rỗng (`Campus_Interiors.unity` chỉ nặng 107 KB, 0 collider):** `K-B`, `K-C`, `K-E` rỗng hoàn toàn; `K-F` là một khối lập phương đặc `Box("K-F main shell")`; `K-D` chỉ có 3 cáng và 1 bình oxy đặt trần trên nền phẳng; phần ngoài lõi của `K-A` Tầng 1–3 không có tường ngăn, phòng hay sàn 2F/3F.
2. **Sàn trần tầng hầm B1 nhô cao +6 cm xuyên qua bãi cỏ (`y = -0,10 m` > bãi cỏ `-0,16 m`):** Trần `LOC09–LOC12` (`Expansion.cs:118-135`) đâm xuyên lên mặt đất khu vực `X[-1.5..34.5], Z[31.1..51.5]`.
3. **Cầu nối `K-D ↔ LOC04` cụt vào tường đặc & đâm lẹm vào `Sân Sáng`:** Dải sàn/mái `z=[13.8..22.2]` và mái hiên `K-A East-2F terrace` (`z=13.9..40.1`) lấn vào giếng trời `Sân Sáng` (`z=[8.1..14.1]`).
4. **Hở tường 1–2 m và trùng lắp mặt đứng gây Z-fighting across K-A, K-C, K-D, K-E & Hàng rào:**
   - `K-A`: 3F Bắc chồng 1,5 m (`x=6.0`/`8.5`); 3F Đông/Tây giật cấp không có tường hồi; 1F/2F Bắc hở ở `z=40`; `Sân Sáng` vách Đông/Tây đặt 1 bay 4 m cho khoảng 6 m (hở 1 m hai đầu).
   - `K-C`: Vòng lặp bay dừng thiếu 2 m ở cả 4 mặt (`x=46..48`, `z=66..68`).
   - `K-D`: Mặt Đông chồng 2 m (`z=28`/`30`), mặt Nam/Bắc hở 1 m (`x=42..43`).
   - `K-E`: Mặt Nam/Bắc chồng 2 m (`x=-30`/`-28`), không có cửa/sảnh vào!
   - `FenceRun`: Làm tròn số bay gây hở 1 m hoặc chồng 0,5 m.
5. **Thủng hố địa hình khi dỡ `Campus_Interiors` (`CAMPUS_WINGS`):** Sân sau hạ cốt `-1,90 m` và ram dốc nhà xác Tây `-3,40 m` đặt trong `Campus_Interiors` trong khi lỗ cắt cỏ nằm vĩnh viễn trong `Campus_Grounds`.
6. **Tay vịn `LOC06` bay lơ lửng +0,92 m và xoay ngang 90° chắn hành lang** (`Zones.cs:635-636`).
7. **Bảng `BedStatusBoard` chồng lấn lên `PZ04 · Ward status board` tại `LOC05`** (`Zones.cs:630` vs `Expansion.cs:217`).
8. **Xe máy bãi gửi K-B bay lơ lửng +24 cm trên cỏ; bình Oxy K-D chìm −4 cm xuống nền** (`Campus.cs:442-443, 513`).
9. **Hành lang `S1` Tầng 2–3 lơ lửng trong khoảng đen rỗng, hở vực 4–8 m không lan can** ở cạnh Bắc cầu `S1` & cạnh Đông hành lang Tây (`campus-upper-s1-loc05-R.jpg`).
10. **`PC_Low_RPAsset` chưa được cấu hình** trong `ConfigureUrpPipeline()`, khiến preset Low nặng hơn Medium!
11. **`BenchmarkCh01Weather` ép `puddles.Length == 4`** trong khi `AddCh01Puddles()` tạo 5 vũng (`z < 0`).
12. **Thiếu hoàn toàn `ReflectionProbe` tại `LOC09` (B1), `LOC05/06/08`, `CAMPUS_EXT`, `CAMPUS_WINGS`**, thiếu `LightProbe` trong `K-B`–`K-F` & `LOC12`, và `HospitalScene.Performance.cs` chưa quản lý ngân sách cho `CAMPUS_WINGS`.
13. **`ZoneRegion.zoneBounds` trùng độ ưu tiên (20)** giữa `LOC04` và `LOC09` tại đỉnh cầu thang `S2`, và `LOC05` bỏ sót nửa dưới thang `S1`/`S3`.
14. **Nội thất/kiến trúc B1 & Tầng 2–3 dùng khối hộp thô (`RoomShell`, `Box`):** Hố ngoài trời `E05b` lát gạch bông trong nhà `FloorR` (`campus-b1-e05b-R.jpg`), thiếu tủ lạnh bảo quản tử thi & bàn mổ inox `LOC10`, thiếu dàn ống MEP tầng hầm `LOC09`, thiếu xe lăn thật cho `AN05` (đang scale `TransportTrolley`), thiếu cửa kính thép đặc trưng `LOC11→LOC12` (`CH07`), thiếu âm thanh không gian/reverb cho `2F/3F/B1/K-B..K-F`, và chưa có chế độ chụp **Ánh sáng trung tính (Neutral Light)** để thẩm định kiến trúc không phụ thuộc bóng tối.

---

#### 2. Phương án Tổng thể & Chương trình Công năng 6 Khối + B1 (Campus V2.0)

- **Diện tích khu đất:** `100 × 110 m = 11.000 m²` (`1,1 ha`), `X ∈ [-42..+58]`, `Z ∈ [-30..+80]`.
- **Tổng diện tích sàn xây dựng (GFA):** `~6.680 m²` (gồm B1 `~740 m²` và toàn bộ sàn nổi `K-A..K-F` đã đóng kín công năng).
- **Quy mô quy hoạch theo `DEC-WORLD-01/03`.** 88 giường thường quy gồm 32 ở K-A tầng 2 và 56 ở K-C. K-C trong Unity có 48 giường. Giường lưu K-D, giường tạm 101/4 và 12 vị trí Khu C (`LOC12`) có phép đếm riêng.
- **4 Luồng giao thông & 4 Cổng độc lập (`W-Q01 / W-Q04`):**
  1. **Luồng 1 (Ngoại trú / Công cộng):** Cổng chính `G1 (-30, -30)` → Sảnh `K-B` → Quầy thuốc / Phòng khám / Căng-tin → Cầu nối có mái `K-B ↔ K-A`.
  2. **Luồng 2 (Cấp cứu Ưu tiên):** Cổng Cấp cứu `G3 (53, -30)` có barie & vòm biển đỏ → Đường riêng vạch đỏ-trắng → Mái đón xe cấp cứu `K-D` → Sảnh phân loại / Hồi sức / X-quang → Hành lang chuyển `K-D ↔ LOC04`.
  3. **Luồng 3 (Trực đêm & Nội trú):** Cổng phụ `G2 (4, -20)` → Sân `LOC01` → Quầy trực đêm `LOC02` → `LOC03/P.101` → Thang `S1` (độc lập B1) → Khu B (`LOC05–06`) → Cầu nối 2 tầng `K-A ↔ K-C` → Khối Nội trú `K-C`.
  4. **Luồng 4 (Hậu cần, Kỹ thuật & Nhà đại thể):** Cổng Hậu cần Bắc `G4 (14, 80)` → Sân giao nhận `K-F` (Bếp, Giặt là, Nồi hơi/Máy phát, Trạm Oxy, Trạm Biến áp, Nhà rác) → Nhánh Tây kín đáo xuống Ram dốc Nhà xác `-3,40 m` (`LOC10`, tách biệt sảnh công cộng & `LOC12`) và Nhánh Đông xuống Sân sau hạ cốt `-1,90 m`.

##### Bảng Danh mục Phòng & Công năng Toàn Bệnh viện (100% Có Thực thể Kiến trúc & Nội thất 3D)

| Khối | Tầng & Cốt | Mã phòng / Khu vực | Phạm vi tọa độ `(X, Z)` | Công năng & Trang thiết bị đặc trưng 1987–2012 |
|---|---|---|---|---|
| **K-A (1987)** | **1F (±0,00m)** | `LOC02`, `HALL`, `STAFF`, `LOC03`, `STORE`, `LOC04` | Lõi khóa theo `layout.json` | Quầy trực đêm Lan, hành lang đôi, Phòng 101 + kho giường, ngưỡng cấp cứu (giữ 100% bất biến) |
| **K-A (1987)** | **1F (±0,00m)** | `KA-101W` Sảnh nối K-B | `[-14.8..-8.0], [2.5..7.5]` | Đón cầu nối `K-B ↔ K-A`, cửa kính 2 cánh, băng ghế chờ, sơ đồ chỉ dẫn |
| **K-A (1987)** | **1F (±0,00m)** | `KA-102W` Phòng Tiêm – Thay băng | `[-14.8..-8.0], [-7.8..2.4]` | Giường thủ thuật, xe dụng cụ inox, tủ thuốc treo tường, bồn rửa tay |
| **K-A (1987)** | **1F (±0,00m)** | `KA-103W` Khu WC & Phòng Đồ bẩn 1F | `[-7.8..-3.1], [-2.4..10.0]` | Khu vệ sinh lát gạch men, bồn rửa, hốc thu gom đồ bẩn (tránh chân thang `S1`) |
| **K-A (1987)** | **1F (±0,00m)** | `KA-105E` Phòng Nội 102 | `[9.20..17.77], [-7.72..1.47]` | Sáu vị trí ngoài phân bổ 88 giường quy hoạch, cửa hai cánh từ sảnh. Xem Core 03 và `DEC-WORLD-04`. |
| **K-A (1987)** | **1F (±0,00m)** | `KA-106E` Phòng Đồ sạch 1F | `[14.3..17.8], [5.8..13.9]` | Kệ đồ vải sạch, xe thuốc, cửa sổ nhìn ra `Sân Sáng` |
| **K-A (1987)** | **1F (±0,00m)** | `KA-107N..109N` Lõi Bắc 1F + Vách thang S2/S3 | `[-7.8..17.8], [22.2..49.8]` | Vách bao bê tông thang `S2`/`S3`, Phòng trực bác sĩ, kho vật tư, sảnh nối cầu `K-C` |
| **K-A ↔ K-D** | **1F (±0,00m)** | `KA-KD-LINK` Hành lang chuyển Cấp cứu | `[9.2..17.9], [14.2..22.0]` | Hành lang dầm trần, thanh chống va, cửa đẩy `ER` vào `K-D`, xe đẩy & tủ vật tư (không lấn `Sân Sáng`) |
| **K-A (1987)** | **2F (+4,00m)** | `S1` Hành lang Tây & Thang bọc kín | `[-14.8..-10.9], [-5.4..38.2]` | Trần dầm BTCT kín, lan can terrazzo-gỗ lim an toàn 2 bên, mảng gạch bông gió, đèn chống ẩm |
| **K-A (1987)** | **2F (+4,00m)** | `LOC05` Khu B & `LOC06` Phòng trực | Lõi khóa (`Expansion.cs`) | Dầm trần/cột áp, tay vịn `LOC06` sửa đúng cao độ, cửa gỗ kính `GATE-G03`, **Xe lăn thật `AN05`**, bảng `PZ04` tách rõ |
| **K-A (1987)** | **2F (+4,00m)** | `P.201–P.208` (8 buồng × 4G = 32G) + WC/Utility | Toàn bộ phần còn lại của K-A 2F | 8 buồng nội trú tiêu chuẩn đầy đủ giường, tủ đầu giường, quạt trần, cửa sổ kính nhìn ra sân & `Sân Sáng` |
| **K-A (1987)** | **3F (+8,00m)** | `LOC07` Kho Hồ sơ & `LOC08` Phòng Giám đốc | Lõi khóa (`Expansion.cs`) | Dầm trần/cột, bục đọc `AN03` & bàn radio Cycles, giá hồ sơ 2 mặt, cửa gỗ lim `G05`, tủ sách kính, sofa gỗ-kính tiếp khách, két sắt |
| **K-A (1987)** | **3F (+8,00m)** | `KA-301..304` Giao ban Khoa & Kho lưu 1987–99 | Nam & Trung-Tây K-A 3F | Đóng kín sàn 3F, bàn họp khoa, dãy giá hồ sơ, kho thiết bị dự phòng |
| **K-B (2002)** | **1F (±0,00m)** | `KB-101` Sảnh Đón tiếp & Thu ngân – BHYT | `[-37.8..-22.2], [-7.8..3.2]` | Cửa kính 2 cánh dưới mái đón, quầy kính Thu ngân/Đăng ký, dãy ghế chờ inox, bảng quy trình khám |
| **K-B (2002)** | **1F (±0,00m)** | `KB-102` Quầy Phát thuốc Ngoại trú | `[-28.5..-22.2], [-7.8..-1.0]` | Quầy phát thuốc kính, kệ thuốc bày chai lọ/hộp thuốc nhìn thấy từ sân |
| **K-B (2002)** | **1F (±0,00m)** | `KB-103..108` 4 Phòng Khám + Hành lang + Thang/WC | `[-37.8..-22.2], [3.2..27.8]` | 4 phòng khám (Nội/Ngoại/Nhi/TMH) đầy đủ giường khám, bàn bác sĩ, đèn đọc phim, bồn rửa; sảnh nối `K-A`; cầu thang lên 2F |
| **K-B (2002)** | **2F (+4,00m)** | `KB-201..205` Khoa Xét nghiệm, Siêu âm, Sản & CLS | `[-37.8..-22.2], [-7.8..27.8]` | Bàn xét nghiệm lát gạch men, máy ly tâm, kính hiển vi, phòng siêu âm/điện tim, ghế chờ hành lang |
| **K-D (1998)** | **1F (±0,00m)** | `KD-101` Tiếp nhận Cấp cứu & Phân loại | `[35.5..42.8], [18.5..26.5]` | Mở thẳng ra Mái đón xe cấp cứu `x=43`, bàn phân loại, băng ca & bình oxy |
| **K-D (1998)** | **1F (±0,00m)** | `KD-102` Phòng Cấp cứu Hồi sức (3 khoang) | `[25.5..35.4], [14.2..23.5]` | 3 băng ca hồi sức, đèn tiểu phẫu trần, máy monitor ECG, hệ thống khí y tế tường, xe cấp cứu ngừng tuần hoàn (`CrashCart`) |
| **K-D (1998)** | **1F (±0,00m)** | `KD-103` Phòng Lưu bệnh Cấp cứu (4G) | `[18.2..25.4], [14.2..23.5]` | 4 giường lưu theo dõi, cọc truyền dịch, trạm điều dưỡng, nối sang `KA-KD-LINK` |
| **K-D (1998)** | **1F (±0,00m)** | `KD-104` Phòng Tiểu phẫu – Bó bột | `[18.2..29.5], [23.7..31.8]` | Bàn tiểu phẫu, đèn trần, tủ dụng cụ thủy tinh, nồi hấp tiệt trùng, chậu rửa |
| **K-D (1998)** | **1F (±0,00m)** | `KD-105` Phòng Chụp X-Quang & Buồng tối Tráng phim | `[29.7..42.8], [23.7..31.8]` | Cửa chì cảnh báo tia X, máy chụp X-quang trục đứng & bàn chụp, buồng điều khiển kính chì, buồng tối tráng phim ướt đèn đỏ |
| **K-C (2004)** | **1F–3F** | 12 buồng dựng × 4 giường, thang Đông và trạm trực. Quy hoạch 14 buồng. | `[22.2..47.8], [46.2..67.8]` | Hành lang điều dưỡng phía Bắc, buồng bệnh hướng ban công Nam và tháp thang gạch bông gió phía Đông. Số đo theo validator mới. |
| **K-E (1990s)** | **1F–2F** | `KE-101..104` (KHTH, Kế toán, Lưu trữ) & `KE-201..202` (Hội trường Giao ban, TCHC) | `[-39.8..-26.2], [41.2..62.8]` | Thêm mái sảnh vào phía Đông (`x=-26, z=52`), bàn làm việc, két sắt, 4 dãy giá lưu trữ hồ sơ bệnh án; Tầng 2 có Hội trường Giao ban bàn phủ nỉ xanh, bục phát biểu & bảng giao ban |
| **K-F (1987)** | **1F (±0,00m)** | `KF-101` Bếp ăn, `KF-102` Giặt là/Tiệt khuẩn, `KF-103` Nồi hơi & Máy phát, `KF-104` Nhà bơm Đài nước | `[-13.8..9.8], [59.2..72.8]` + Đài nước `(-18.5, 66.5)` | Thay hoàn toàn khối hộp đặc bằng công trình hậu cần thực thụ: cửa cuốn mở hé, bếp nồi hơi inox, máy giặt công nghiệp/nồi hấp, nồi hơi nối ống khói gạch mới, máy phát điện 150kVA, nhà bơm chân đài nước |
| **B1 (-3,40m)** | **B1 (-3,40m)** | `LOC09` Kỹ thuật, `LOC10` Nhà xác, `LOC11` Tiền C, `LOC12` Khu C, Hành lang `E05b` | Lõi khóa (`Expansion.cs`) | Dầm cột BTCT, **giàn ống MEP & máng cáp trần**, cụm máy bơm tăng áp, bàn bản vẽ `PZ07` & cụm van `AS-05` Cycles, **Tủ lạnh bảo quản thi thể 6 ngăn inox + Bàn khám nghiệm inox** (`LOC10`), **Cửa sắt ô kính quan sát `G06`** (`LOC11→LOC12`), hố `E05b` đổ bê tông ngoài trời + mương thoát nước + bậc vỡ Cycles + cửa bịt gạch 2004 siêu thực |
| **Hạ tầng Sân** | **±0,00m / -1,90m** | Cổng `G3`/`G4`, Trạm Oxy, Trạm Biến áp, Nhà rác y tế, Căng-tin Nước sôi, Sân sau & Ram nhà xác | Toàn khuôn viên `100 × 110 m` | Nâng cấp cổng G3/G4 & rào niêm phong tháo dỡ Cycles, chuyển kết cấu hố sân sau & ram nhà xác về `Campus_Grounds` chống thủng địa hình, thêm cột cờ, bảng tin Công đoàn, trụ cứu hỏa, bãi xe đạp/xe máy, ống thoát mưa, cụm cục nóng điều hòa |

---

#### 3. Chính sách Hiệu năng, Ánh sáng Trung tính & Bảo toàn Canon

- **Ngân sách hiệu năng `TASK031-D` (1080p Medium, Intel Arc iGPU):** Giữ `gpu50 ≤ 14,73 ms`, `wall50 ≤ 16,60 ms` nhờ:
  1. Tối ưu `CTCC_ENV_StairwellBreezeBay_1987` từ `26.796 tris` xuống `~4.800 tris` (`LOD0`) kèm `LOD1/LOD2`.
  2. Mã hiện hành trong `HospitalScene.Performance.cs` quản lý đèn và các renderer xa theo vị trí camera. `DEC-WORLD-05` xác minh hiển thị đồ nội thất ở K-F và bổ sung phạm vi camera cục bộ cho khối hậu cần.
  3. Cấu hình đồng bộ `PC_Low_RPAsset`, `PC_RPAsset` (Medium) và `PC_High_RPAsset` (High).
  4. Mở rộng `LightProbeGroup` Dual-GI (`R` & `B`) phủ toàn bộ `K-B..K-F`, `LOC05–12` và `S1–S3`, thêm `ReflectionProbe` cho `LOC05`, `LOC09` và `CAMPUS_EXT`.
- **Kiểm định Ánh sáng Trung tính (Neutral Architectural Light Mode):** Bổ sung kênh ảnh `N` trong `HospitalGame.Loc02Shots.cs` (tắt sương mù kinh dị, tắt color grading tối, dùng ánh sáng ngày trung tính đều + đèn nội thất trung tính) để thẩm định hình khối, tỷ lệ, UV, khớp nối, nội thất và chữ biển hiệu của **tất cả 6 khối + B1** mà không giấu khuyết điểm dưới bóng tối.
- **Mở rộng Âm thanh 48 kHz:** Thêm 8 vòng lặp không gian mới (máy bơm/kỹ thuật B1, máy nén tủ lạnh nhà xác, giọt nước ống B1, gió rít gạch bông gió `S1`, phòng kho `LOC07`, gió lá sân viện, tiếng phố đêm xa, nồi hơi `K-F` ở B), nâng tổng `AudioReverbZone` từ 4 lên 11 vùng bao phủ toàn viện, và nâng cấp `EnvironmentalAudio.Step()` theo vật liệu sàn thực tế.

---

## Phần III · Rà soát Toàn vẹn Kết cấu & Nâng cấp Công trình Bệnh viện Hoàn chỉnh (`DEC-WORLD-12` · `TASK030-P` · 09/12/2026)

- **Phạm vi & Chuẩn đối chiếu:** Rà soát toàn diện mã dựng và 24 góc X-quang trung tính (`N`) toàn bộ 6 khối `K-A..K-F`, Sân sáng và hầm `B1` theo `Core 07/Research` `R101–R104` (`TCVN 4319:2012 & QCVN 06:2010/BXD`, `QCVN 10:2014/BXD & TCVN 4470:2012`, `TCVN 4474:1987 & TCVN 5718:1993`, `TCVN 6395:2008`). Nguồn đặc tả chính thức lưu tại [Core 03](../Core/03_World_Architecture_Bible.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx).
- **16 lỗi xây dựng đã xử lý triệt để + 5 tinh chỉnh Pass-2 (`WORLD-ARCH-Q01–Q04`):**
  1. **Sân sáng trung tâm & Giật cấp 3F Đông:** gỡ vách chữ X cắt ngang Sân sáng, khóa tường 3F Đông về `z=14,12` kín mặt Bắc nhìn ra sân thượng 2F kèm gờ mái đồng màu.
  2. **Lồng cầu thang ngầm `S2` (1F→B1):** cắt địa hình quanh `x=[5,50..8,50], z=[22,0..31,5]` chấm dứt cỏ lấp cầu thang và xây kín lồng cầu thang bê tông ngầm + đèn bulkhead.
  3. **Khép kín bao che K-A:** bịt lỗ 7 m thụt lùi 1F Tây (`z=12`) bằng cửa kính đôi 1987 + lát sân hiên Tây; bịt lỗ 2 m góc Tây Bắc 1F (`z=40`), lỗ 2 m lõi Bắc K-A (`z=48..50` cả 1F/2F), khe 0,40 m góc Đông Nam K-A, khe 20 cm vách Đông `KA-108E1`, hố dốc nhà xác Tây; đóng trần đáy + 4 công-xôn BTCT đỡ console 3F Tây (`z=28..40`); khép kín sàn/trần hành lang Đông Sân sáng 2F/3F và các hốc chu vi 3F quanh `LOC07/LOC08`.
  4. **Mái, lan can, thoát nước & thang máy 3 tầng:** hoàn thiện **32 đoạn lan can mái + mũ bê tông** đủ 6 khối + viền Sân sáng + sân thượng 2F; kéo thông giếng thang máy chở cáng lên **3 tầng (`1F/2F/3F`)** nối **Tum phòng máy thang máy mái** (+ kim thu sét) và Tum thang `S1`/`K-C`; lắp ống thoát mưa thông tầng + cửa xả lan can + bó vỉa + rãnh song gang.
  5. **Cửa sảnh, ram xe lăn, cầu thang nội bộ & cửa lâm sàng:** lắp **9 cửa kính đôi sảnh/cầu nối** (`K-A/K-B/K-C/K-E`), **2 cụm tam cấp + ram dốc xe lăn `1:12`** (`K-B`, `K-E`), khoét lỗ sàn thang `K-C` 2F/3F và mở cầu thang nội bộ 1F↔2F có lan can cho `K-B`/`K-E`, nâng cấp bản đáy nghiêng BTCT + tường má sơn xanh + tay vịn áp tường gỗ lim, thay rào sắt đặc `S1` bằng lan can con tiện thoáng sáng, và lắp **23 bộ cửa lâm sàng có ô gió kính mờ** (biển phòng `+2,82 m`).
- **Kết quả Nghiệm thu Pass-2 (`DLL 9fe870c323b0`, `CaTrucCuoiCung.exe` `3.794.695.784 bytes`, `SHA-256 FBD073CA59C4...`):** `12/12` `CTCC_BUILDING_ARCH PASS`, `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `CTCC_INTERIOR_CHECK PASS`, `276/276` Prefab + `288/288` 3D thumbnails + `224/224` FBX (`0` orphan), `49/49` `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS`, 2 vòng × 34 ảnh 1080p sạch 100%, benchmark 1080p Medium D3D12 `passed=True` (`mean 58,4 FPS / 17,14 ms`, `p95 20,95 ms`, `draws p50 775`, `RAM` đỉnh `3.199 MiB`).
- **Bằng chứng thường trực:** [Bảng Đối chiếu Trước/Sau](evidence/arch-integrity-before-after.jpg) · [Bảng Mái, Cửa & Thang Nâng cấp](evidence/arch-integrity-roof-portals-stairs.jpg) · [Nhật ký QA & Benchmark](evidence/arch-integrity-qa-summary.txt)
