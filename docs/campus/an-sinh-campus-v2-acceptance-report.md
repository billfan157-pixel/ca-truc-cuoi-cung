# BÁO CÁO NGHIỆM THU — PROJECT AN SINH: CAMPUS V2.0

- **Dự án:** *Ca Trực Cuối Cùng* (*The Last Night Shift*)
- **Phiên bản kiến trúc:** **An Sinh Campus V2.0** (*Real Hospital First — Horror Game Second*)
- **Chuẩn thiết kế tham chiếu:** **Core v3.6.2 — Documentation Consolidation (26/11/2026)** (`docs/01…07` + `dialogue_silent_exploration_runtime.json`, `7/7` Core SHA-256 nguyên vẹn), `DEC-WORLD-01`, `DEC-V31-01..08`, `DEC-V331-01`, `DEC-VO-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`, `AR03`.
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
| **Khối K-C (Nội trú 3F, 2001–2004, 56 giường*)** | Hành lang giữa, 14 buồng 4 giường mở ban công Nam đón gió nhiệt đới, trạm điều dưỡng nối cầu có mái `K-A ↔ K-C`, tháp thang Đông gạch bông gió. | Vỏ ngoài thiếu 2 m ở 4 mặt, bên trong rỗng hoàn toàn (`0` sàn/buồng/thang). | Vá kín 4 mặt kính trong, tháp cầu thang Đông thực thể, hoàn thiện sàn–vách–nội thất cả 3 tầng (14 buồng × 4 giường, tủ đầu giường, cọc truyền, quạt trần, đèn huỳnh quang) và cầu nối 1F/2F `K-A ↔ K-C` (`BOARD_04`). | **Đạt chuẩn thực tế** cho bệnh viện nội trú tuyến huyện 2000s. |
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
- **Bản quyền & Danh mục Tài liệu:** [ThirdPartyNotices.md](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/Prototype/ThirdPartyNotices.md) (100% tài sản Campus V2.0 tự dựng thủ tục/Cycles/NumPy, không dùng tài nguyên có bản quyền hay tên bệnh viện có thật, tuân thủ `AR03`), [docs/INDEX.md](file:///c:/Ca%20tr%E1%BB%B1c%20cu%E1%BB%91i%20c%C3%B9ng/docs/INDEX.md).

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
- **Nguồn chuẩn & Ràng buộc bảo toàn:** Core v3.6.2 (`docs/01…07`), `DEC-WORLD-01`, `DEC-V33-06` / `DEC-V331-01`, `DEC-V36-CH01-01` / `DEC-V361-CH01-01`, `DEC-VO-01`, `AR03` (100% hư cấu), `docs/prototype/layout.json` (khóa tuyệt đối toàn bộ tọa độ `LOC01–12`, `AP00–11`, `AN01–08`, `G01–G08`, `S1/S2/S3`, `E01–E12`, `F101`, `WR05`, Save v7).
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
- **Quy mô giường quy hoạch (`DEC-WORLD-01`, Planning Seed — không phải canon thoại):** **88 giường thường quy** = `22 buồng chuẩn × 4 giường` (`K-A Tầng 2`: 8 buồng = 32 giường; `K-C 3 tầng`: 2 + 6 + 6 = 14 buồng = 56 giường), tách biệt hoàn toàn với 4 giường lưu cấp cứu `K-D`, giường tạm `101/4` và 12 vị trí đặc biệt Khu C (`LOC12`).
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
| **K-A (1987)** | **1F (±0,00m)** | `KA-105E` Phòng Bệnh Nội 102 | `[9.2..17.8], [-7.8..1.8]` | Buồng 4 giường tiêu chuẩn, tủ đầu giường inox, quạt trần, biển `PHÒNG 102` |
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
| **K-C (2004)** | **1F–3F** | `KC-1F..3F` (14 buồng × 4G = 56G) + Thang Đông + Trạm trực | `[22.2..47.8], [46.2..67.8]` | Hành lang giữa 2,8 m, lõi cầu thang bộ trong tháp gạch bông gió Đông, trạm điều dưỡng Tây nối cầu 2 tầng `K-A ↔ K-C`, 14 buồng bệnh mở ra ban công Nam đầy đủ ghế nhựa/sào phơi (B) |
| **K-E (1990s)** | **1F–2F** | `KE-101..104` (KHTH, Kế toán, Lưu trữ) & `KE-201..202` (Hội trường Giao ban, TCHC) | `[-39.8..-26.2], [41.2..62.8]` | Thêm mái sảnh vào phía Đông (`x=-26, z=52`), bàn làm việc, két sắt, 4 dãy giá lưu trữ hồ sơ bệnh án; Tầng 2 có Hội trường Giao ban bàn phủ nỉ xanh, bục phát biểu & bảng giao ban |
| **K-F (1987)** | **1F (±0,00m)** | `KF-101` Bếp ăn, `KF-102` Giặt là/Tiệt khuẩn, `KF-103` Nồi hơi & Máy phát, `KF-104` Nhà bơm Đài nước | `[-13.8..9.8], [59.2..72.8]` + Đài nước `(-18.5, 66.5)` | Thay hoàn toàn khối hộp đặc bằng công trình hậu cần thực thụ: cửa cuốn mở hé, bếp nồi hơi inox, máy giặt công nghiệp/nồi hấp, nồi hơi nối ống khói gạch mới, máy phát điện 150kVA, nhà bơm chân đài nước |
| **B1 (-3,40m)** | **B1 (-3,40m)** | `LOC09` Kỹ thuật, `LOC10` Nhà xác, `LOC11` Tiền C, `LOC12` Khu C, Hành lang `E05b` | Lõi khóa (`Expansion.cs`) | Dầm cột BTCT, **giàn ống MEP & máng cáp trần**, cụm máy bơm tăng áp, bàn bản vẽ `PZ07` & cụm van `AS-05` Cycles, **Tủ lạnh bảo quản thi thể 6 ngăn inox + Bàn khám nghiệm inox** (`LOC10`), **Cửa sắt ô kính quan sát `G06`** (`LOC11→LOC12`), hố `E05b` đổ bê tông ngoài trời + mương thoát nước + bậc vỡ Cycles + cửa bịt gạch 2004 siêu thực |
| **Hạ tầng Sân** | **±0,00m / -1,90m** | Cổng `G3`/`G4`, Trạm Oxy, Trạm Biến áp, Nhà rác y tế, Căng-tin Nước sôi, Sân sau & Ram nhà xác | Toàn khuôn viên `100 × 110 m` | Nâng cấp cổng G3/G4 & rào niêm phong tháo dỡ Cycles, chuyển kết cấu hố sân sau & ram nhà xác về `Campus_Grounds` chống thủng địa hình, thêm cột cờ, bảng tin Công đoàn, trụ cứu hỏa, bãi xe đạp/xe máy, ống thoát mưa, cụm cục nóng điều hòa |

---

#### 3. Chính sách Hiệu năng, Ánh sáng Trung tính & Bảo toàn Canon

- **Ngân sách hiệu năng `TASK031-D` (1080p Medium, Intel Arc iGPU):** Giữ `gpu50 ≤ 14,73 ms`, `wall50 ≤ 16,60 ms` nhờ:
  1. Tối ưu `CTCC_ENV_StairwellBreezeBay_1987` từ `26.796 tris` xuống `~4.800 tris` (`LOD0`) kèm `LOD1/LOD2`.
  2. Gắn hệ thống `CampusWingRenderGroup` theo từng khối (`KB`, `KC`, `KD`, `KE`, `KF`, `KA_Annex`) vào `HospitalScene.Performance.cs`: tự động ẩn nội thất khối xa khi người chơi đứng trong phòng kín (`LOC03`, `LOC04`, `LOC09`), nhưng luôn hiển thị 100% khi nhìn từ sân, cửa sổ, trên cao hoặc đứng gần/trong khối đó.
  3. Cấu hình đồng bộ `PC_Low_RPAsset`, `PC_RPAsset` (Medium) và `PC_High_RPAsset` (High).
  4. Mở rộng `LightProbeGroup` Dual-GI (`R` & `B`) phủ toàn bộ `K-B..K-F`, `LOC05–12` và `S1–S3`, thêm `ReflectionProbe` cho `LOC05`, `LOC09` và `CAMPUS_EXT`.
- **Kiểm định Ánh sáng Trung tính (Neutral Architectural Light Mode):** Bổ sung kênh ảnh `N` trong `HospitalGame.Loc02Shots.cs` (tắt sương mù kinh dị, tắt color grading tối, dùng ánh sáng ngày trung tính đều + đèn nội thất trung tính) để thẩm định hình khối, tỷ lệ, UV, khớp nối, nội thất và chữ biển hiệu của **tất cả 6 khối + B1** mà không giấu khuyết điểm dưới bóng tối.
- **Mở rộng Âm thanh 48 kHz:** Thêm 8 vòng lặp không gian mới (máy bơm/kỹ thuật B1, máy nén tủ lạnh nhà xác, giọt nước ống B1, gió rít gạch bông gió `S1`, phòng kho `LOC07`, gió lá sân viện, tiếng phố đêm xa, nồi hơi `K-F` ở B), nâng tổng `AudioReverbZone` từ 4 lên 11 vùng bao phủ toàn viện, và nâng cấp `EnvironmentalAudio.Step()` theo vật liệu sàn thực tế.
