# Nghiên cứu Chuyên sâu & Hệ thống Thư mục Quản lý Khoa học Vật dụng, Nội thất, Kiến trúc & Cảnh quan Bệnh viện An Sinh (`DEC-WORLD-07` · `DEC-WORLD-08` · `DEC-WORLD-09` · `DEC-WORLD-11` · `DEC-WORLD-12` · `DEC-WORLD-13`)

> **Phạm vi & Chống trùng lặp (`AGENTS.md`):** Tài liệu này thuộc Tầng 3 (`docs/campus/`) — là hồ sơ nghiên cứu quy chuẩn trang thiết bị bệnh viện đa khoa tuyến huyện, lâm sàng Khối chính K-A, kiến trúc xây dựng toàn vẹn, bản sắc bệnh viện Việt Nam năm 2005 & không gian phố phường Việt Nam (1987–2012, `R78–R90`, `R95–R110`) và cẩm nang vận hành **Hệ thống Thư mục Quản lý Khoa học Vật dụng – Nội thất – Kiến trúc – Cảnh quan Tái sử dụng** (`300` Prefab chuẩn hóa trong **8 danh mục → 33 tiểu mục** + `14` cụm bài trí phòng `PRESET-*` trong **3 tiểu mục** = **36 thư mục con khoa học**, `314` ảnh thumbnail 3D URP, `100%` truy vết `227/227` FBX ↔ `.blend` ↔ script dựng). Không sao chép canon cốt truyện, kịch bản thoại hay walkthrough; mọi nguồn chân lý kiến trúc/art/kỹ thuật/dữ liệu trỏ về [Core 03](../Core/03_World_Architecture_Bible.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx).
>
> **Thư mục Quản lý Khoa học & Cổng Tra cứu Trực quan (`docs/campus/hospital-library/`):**
> - **Cổng Quản lý Trực quan Offline (Visual Asset Manager HTML, 314 thumbnail 3D, lọc 3 tầng & chép `PlaceLib` 1-click):** [hospital-library/catalog.html](hospital-library/catalog.html)
> - **Bảng kê Excel Bill of Materials (`300` đạo cụ/cấu kiện/công trình + `14` cụm phòng, UTF-8 BOM):** [hospital-library/inventory.csv](hospital-library/inventory.csv) · **Sổ quản trị 42 FBX phi thư viện:** [hospital-library/governed-non-library.csv](hospital-library/governed-non-library.csv)
> - **Danh mục phân cấp JSON Schema v2.4:** [hospital-library/manifest.json](hospital-library/manifest.json) *(đồng bộ 1:1 với [hospital-prop-library.json](hospital-prop-library.json), kèm tách sẵn `by-category/` 10 tệp & `by-room/` 29 loại phòng/không gian)*
> - **Bảng đối chiếu trực quan 3D & 1080p:** [Ngoại thất, Mái chống nóng & Sân viện 2005 (`DEC-WORLD-13`)](evidence/vn2005-exterior-courtyard-campus.jpg) · [Buồng bệnh Nội trú & Đời sống Chăm nuôi 2005 (`DEC-WORLD-13`)](evidence/vn2005-wards-patient-life.jpg) · [Phòng khám, Khẩu hiệu, CRT & Văn hóa Hành chính 2005 (`DEC-WORLD-13`)](evidence/vn2005-clinics-signage-culture.jpg) · [Tổng quan 3D tiểu mục](evidence/hospital-library-thumbnails-overview.jpg) · [8 đạo cụ chuẩn Bộ Y tế](evidence/hospital-prop-library-catalog.jpg) · [Khối chính K-A Tầng 1](evidence/mainblock-ka-1f-clinical-rbn.jpg) · [Khối chính K-A Tầng 2](evidence/mainblock-ka-2f-wards-ns-rbn.jpg) · [Khối chính K-A Tầng 3 & B1](evidence/mainblock-ka-3f-b1-infra-rbn.jpg) · [Kiến trúc Trước/Sau (`DEC-WORLD-12`)](evidence/arch-integrity-before-after.jpg) · [Mái, Cửa & Thang Nâng cấp (`DEC-WORLD-12`)](evidence/arch-integrity-roof-portals-stairs.jpg) · [Khu phố 4 Mặt & Đời sống Vỉa hè](evidence/neighborhood-streetlife-4sides.jpg)

---

## 1. Nghiên cứu Chuyên sâu: Quy chuẩn Vật dụng & Trang thiết bị Bệnh viện Tuyến Huyện Việt Nam (1987–2012)

Để không gian Bệnh viện Đa khoa An Sinh (xây 1987, mở rộng 1998–2004, hoạt động 2005 ở **Lớp B**, xuống cấp bỏ hoang 2012 ở **Lớp R**) thoát khỏi cảm giác "mô hình minh họa" và đạt độ chân thực ở tầm chuẩn viện thực địa, dự án đối chiếu 6 nhóm nguồn quy chuẩn gốc (`Core 07/Research`: `R78–R83`):

| Mã `Research` | Văn bản / Quy chuẩn gốc | Nội dung áp dụng trực tiếp vào thư viện đạo cụ & nội thất |
| --- | --- | --- |
| **`R78`** | **QĐ 1895/1997/QĐ-BYT** — *Quy chế Bệnh viện* (Bộ Y tế) | Quy định tổ chức từng khoa/phòng chức năng: Khoa Khám bệnh phải có **Hòm thư góp ý & Đường dây nóng** đặt nơi dễ thấy (`LIB-ADMN-017`), bàn ghế chờ, quầy tiếp đón/phát thuốc; Khoa Lâm sàng phải quản lý **hồ sơ bệnh án theo mẫu thống nhất** trên giá/tủ chuyên dụng (`LIB-WARD-015`); Khoa Cấp cứu & Tiểu phẫu phải bố trí đủ xe đẩy, bình oxy, tủ thuốc trực; **Nhà đại thể** bắt buộc có hệ thống lạnh bảo quản thi thể lưu quá 24 giờ (`LIB-SERV-012`) và bàn khám nghiệm inox thoát nước (`LIB-SERV-013`). |
| **`R79`** | **QĐ 437/2002/QĐ-BYT** — *Danh mục trang thiết bị y tế bệnh viện đa khoa tuyến tỉnh, huyện* | Chuẩn hóa danh mục thiết bị bắt buộc ở tuyến huyện giai đoạn 2002–2012: **xe tiêm inox 2 tầng kèm hộp chống sốc phản vệ** (`LIB-CLIN-013`), **nồi hấp tiệt trùng hơi nước đứng inox** (`LIB-CLIN-014`), **đèn khám bệnh cổ ngỗng di động chân 5 bánh** (`LIB-CLIN-015`), **máy đo điện tim 3 cần trên xe đẩy** (`LIB-CLIN-016`), **tủ sấy khô dụng cụ y tế để bàn** (`LIB-CLIN-017`), cân sức khỏe kèm thước đo chiều cao (`LIB-CLIN-022`), máy hút dịch, máy đo huyết áp thủy ngân và bình phong inox 3 cánh. |
| **`R80`** | **TCVN 4470:2012** & **TCVN 9213:2012** — *Bệnh viện đa khoa: Tiêu chuẩn thiết kế* | Khóa thông số thông thủy và công thái học: hành lang giữa ≥ `2.40 m` (≥ `3.00 m` khi có giường đẩy), hành lang bên ≥ `1.80 m` (≥ `2.40 m`), chiều cao thông thủy phòng ≥ `3.00 m`, tay vịn hành lang cao `0.75–0.80 m`, cửa phòng bệnh chính ≥ `1.20 m`, cửa WC ≥ `0.80 m`. Mọi Prefab thư viện khi bố trí phải giữ 100% `72/72` bài kiểm `VerifyHospitalDimensions`. |
| **`R81`** | **TCVN 6913:2001** & *Quy cách nội thất inox y tế Việt Nam* | Khóa kích thước chuẩn sản xuất công nghiệp inox SUS 201/304: giường bệnh inox `1900–2000 × 900 × 540 mm` (lan can, cọc truyền, đệm mút bọc simili xanh/kem); tủ đầu giường inox `400–600 × 350–490 × 800–850 mm` có gờ chống rơi `50 mm`; xe tiêm inox 2 tầng `800–900 × 500 × 850–1000 mm` bánh xe $\Phi 75\text{–}100\text{ mm}$; cọc truyền dịch điều chỉnh cao `1500–1900 mm`. |
| **`R82`** | **QĐ 43/2007/QĐ-BYT** *(kế thừa bởi TTLT 58/2015 & TT 20/2021/TT-BYT)* | Quy chuẩn **phân loại chất thải y tế 4 màu đạp chân bắt buộc**: **Vàng** (chất thải lây nhiễm — biểu tượng biohazard), **Xanh lá** (chất thải thông thường), **Đen** (chất thải nguy hại/hóa chất/dược phẩm quá hạn), **Trắng** (chất thải tái chế); tất cả phải có **vạch mức 3/4** ghi `"KHÔNG ĐƯỢC ĐỰNG QUÁ VẠCH 3/4"` và hộp kháng thủng vàng đựng vật sắc nhọn trên xe tiêm (`LIB-HYGN-004`, `LIB-CLIN-013`). |
| **`R83`** | **WHO Core & Priority Medical Devices** & *Văn hóa sinh hoạt bệnh viện công VN 1987–2005* | Bổ sung tầng "đời sống thật" phân biệt bệnh viện Việt Nam với bệnh viện phương Tây: phích nước nóng Rạng Đông, ca nhựa, giỏ đồ chăm bệnh nhân người nhà dưới gầm giường, dép nhựa, gạch bông xi măng hoa văn chữ thập/gạch men xanh rêu chân tường `1.2–1.5 m`, khung chữ nhật bảng gỗ/mica kẻ tay, tủ kính khung gỗ/sắt sơn xanh y tế, ghế đá mài sân viện và tủ sấy cơ núm xoay analog. |

### 1.1. Bảng Quy chuẩn Công thái học & Kích thước Thực đo Unity

So sánh trực tiếp giữa quy chuẩn thực tế Việt Nam (`R79–R82`) và kích thước thực đo trực tiếp từ `Renderer.bounds` của các Prefab chuẩn trong Unity:

| Mã Thư viện | Tên vật dụng | Kích thước thực tế VN (mm) | Kích thước thực đo Unity `W×H×D` (m) | Số tam giác | Căn cứ chuẩn |
| --- | --- | --- | --- | ---: | --- |
| `LIB-WARD-001` | Giường bệnh inox đầy đủ (đệm, gối, cọc truyền) | `900–960 × 1100 × 2000–2080` | `0.952 × 1.141 × 2.088` | `30,666` | `R81` (`TCVN 6913`) |
| `LIB-WARD-005` | Tủ đầu giường bệnh nhân inox/tôn sơn | `400–600 × 800–850 × 450–500` | `0.607 × 0.803 × 0.493` | `7,070` | `R81` (`TCVN 6913`) |
| `LIB-WARD-015` | **Giá treo hồ sơ bệnh án inox 12 ngăn** *(mới)* | `650 × 1200 × 360` | `0.658 × 1.194 × 0.365` | `3,872` | `R78` (`QĐ 1895`) |
| `LIB-CLIN-013` | **Xe tiêm inox 2 tầng kèm hộp chống sốc** *(mới)* | `850–920 × 850–1000 × 500–520` | `0.921 × 1.005 × 0.520` | `2,654` | `R79`, `R81`, `R82` |
| `LIB-CLIN-014` | **Nồi hấp tiệt trùng hơi nước đứng inox** *(mới)* | `Ø500–520 × 980–1020` | `0.519 × 1.003 × 0.522` | `1,512` | `R79` (`QĐ 437`) |
| `LIB-CLIN-015` | **Đèn khám bệnh cổ ngỗng 5 bánh xe** *(mới)* | `Ø430–650 × 1500–1700` | `0.426 × 1.540 × 0.696` | `1,524` | `R79` (`QĐ 437`) |
| `LIB-CLIN-016` | **Máy đo điện tim 3 cần ECG trên xe đẩy** *(mới)* | `500 × 920–950 × 430` | `0.514 × 0.932 × 0.430` | `1,388` | `R79` (`QĐ 437`) |
| `LIB-CLIN-017` | **Tủ sấy dụng cụ y tế để bàn** *(mới)* | `540 × 670 × 490` | `0.540 × 0.672 × 0.493` | `836` | `R79` (`QĐ 437`) |
| `LIB-HYGN-004` | **Cụm 4 thùng rác y tế phân loại 4 màu** *(mới)* | `4 × 300 × 470 × 340` | `1.240 × 0.472 × 0.343` | `1,844` | `R82` (`QĐ 43/2007`) |
| `LIB-ADMN-017` | **Hòm thư góp ý & Đường dây nóng** *(mới)* | `360 × 460 × 170` | `0.360 × 0.460 × 0.169` | `542` | `R78` (`QĐ 1895`) |

### 1.2. Nguyên tắc Vật liệu Hai Niên đại (`B 2005` ↔ `R 2012`) & Nhãn Nguyên bản (`AR03`)

- **Lớp B (Ca trực 2005 — Hoạt động):** Inox xước mờ có dấu lau cồn, sơn dầu xanh y tế/kem ngà sạch nhưng mòn nhẹ ở tay nắm và cạnh ngăn kéo, nhãn giấy tiếng Việt đọc rõ, vật tư tiêu hao đầy đủ (khay bông, cồn, hộp chống sốc, giỏ chăm bệnh nhân).
- **Lớp R (Bỏ hoang 2012 — Hiện thực xuống cấp):** Phủ bụi phấn tường, vệt ẩm loang chân tủ, ố vàng nhãn giấy, rỉ sét chân bánh xe inox và phai màu nhựa thùng rác — đồng bộ tự động qua cặp bản đồ PBR Cycles (`*_B_{Color,Mask}` ↔ `*_R_{Color,Mask}` + `*_Normal`).
- **Quy tắc nguyên bản `AR03`:** Mọi chữ in trên `labels_moh_standard_atlas.png` (2048×2048) và toàn bộ đạo cụ đều dùng văn phong hành chính bệnh viện An Sinh trung tính (`BỆNH VIỆN ĐA KHOA AN SINH`, `ĐƯỜNG DÂY NÓNG: 100`, `XE TIÊM · PHÁT THUỐC`, `HỘP CHỐNG SỐC PHẢN VỆ`, `NỒI HẤP TIỆT TRÙNG HƠI NƯỚC`, `TỦ SẤY DỤNG CỤ Y TẾ AS-180`, `CHẤT THẢI LÂY NHIỄM / THÔNG THƯỜNG / NGUY HẠI / TÁI CHẾ`), **0 spoiler** và **0 logo thương hiệu thật**.

### 1.3. Mở rộng Lâm sàng & Cơ sở Hạ tầng Khối chính K-A (`DEC-WORLD-11` · `R95–R100`, +22 Prefab & +2 Room Presets)

Nhằm hoàn thiện toàn bộ 4 tầng Khối chính K-A (`B1`, `1F`, `2F`, `3F`) theo `TCVN 4470/9213`, `QĐ 1895/2032`, `TT 08/1999`, `TCVN 8022-1 / ISO 7396-1`, `TT 18/2009 / QĐ 3671` và `TCVN 2622:1995`, thư viện bổ sung **2 bộ kit Cycles PBR mới** (`CTCC_REAL_MainBlockClinical.fbx` 16.618 tris + `CTCC_REAL_MainBlockInfra.fbx` 7.098 tris, 10 bản đồ 2048² cặp B↔R), **22 Prefab chuẩn hóa** và **2 Cụm Bài trí Phòng lắp ghép sẵn** (`PRESET-INJECTION-ROOM`, `PRESET-SLUICE-UTILITY`):

| Nhóm bổ sung (`DEC-WORLD-11`) | Mã Thư viện mới | Số lượng | Căn cứ chuẩn |
| --- | --- | ---: | --- |
| **Nội trú & Theo dõi bệnh nhân** | `LIB-WARD-021` (Bảng kẹp phiếu mạch–nhiệt–huyết áp chân giường) | `1` | `R96` (`QĐ 1895`) |
| **Lâm sàng Trạm Điều dưỡng, Tiêm & Hội chẩn** | `LIB-CLIN-031` (Bảng trung tâm gọi y tá 16 buồng), `LIB-CLIN-032` (Tủ thuốc trực khóa đôi Độc A–B), `LIB-CLIN-033` (Ghế tiêm 2 tay tỳ), `LIB-CLIN-034` (Hộp đèn đọc phim X-Quang 4 khoang) | `4` | `R95–R97` |
| **Kiểm soát Nhiễm khuẩn & Sluice Room** | `LIB-HYGN-016` (Chậu đổ bô vịt Sluice Hopper), `LIB-HYGN-017` (Giá úp bô 6 tầng & thùng Cloramin B 0,5%), `LIB-HYGN-018` (Trạm sát khuẩn cần khuỷu tay + găng), `LIB-HYGN-019` (Giá lau phân vùng 3 màu) | `4` | `R99` (`TT 18/2009`, `QĐ 3671`) |
| **Khí Y tế, PCCC, Sự cố & Biển quy trình K-A** | `LIB-MEP-033` (Đèn gọi y tá vòm hành lang), `LIB-MEP-034` (Hộp van khóa khí y tế tầng ZVB), `LIB-MEP-035` (Đèn sự cố 2 mắt ếch), `LIB-MEP-036` (Gương cầu lồi nút cáng), `LIB-MEP-037` (Tủ điện phân phối tầng), `LIB-MEP-038` (Tuyến ống đồng khí y tế trần O2/VAC/AIR), `LIB-MEP-039` (Quạt hút áp lực âm), `LIB-MEP-040` (Áp phích Sốc Phản vệ 1999), `LIB-MEP-041` (Sơ đồ Thoát hiểm K-A), `LIB-MEP-042` (Nội quy Thang máy Cáng) | `10` | `R97`, `R98`, `R100` |
| **Trực Chuyên môn & Kho Đồ vải Sạch** | `LIB-ADMN-030` (Giường trực đơn nhân viên khung sắt đầu gỗ), `LIB-ADMN-031` (Bảng phân công trực khoa Nội), `LIB-SERV-019` (Kệ inox 4 tầng chăn ga gối sạch) | `3` | `R95`, `R96`, `R99` |

### 1.4. Mở rộng Cấu kiện Xây dựng Hoàn chỉnh Bệnh viện (`DEC-WORLD-12` · `R101–R104`, +10 Prefab Kiến trúc)

Bổ sung **3 FBX Cycles PBR mới** (`CTCC_ENV_MainEntrancePortal_1987.fbx`, `CTCC_ENV_ClinicEntrancePortal_2002.fbx`, `CTCC_REAL_HospitalArchKit.fbx` 12.376 tris / 8 sub-asset + 5 bản đồ 2048² cặp B↔R `CAMPUS2_RealArchKit_*`) và **10 Prefab chuẩn hóa (`LIB-ARCH-051..060`)** nâng tổng thư viện lên **`276` Prefab + `12` Room Presets / `288` thumbnail 3D / `224/224` FBX (`0` orphan)**:

| Tiểu mục (`08_Modular_Architecture`) | Mã Thư viện mới (`DEC-WORLD-12`) | Số lượng | Căn cứ chuẩn |
| --- | --- | ---: | --- |
| **`08A` Mặt đứng & Sảnh** | `LIB-ARCH-051` (Cửa kính đôi sảnh/cầu K-A 1987), `LIB-ARCH-052` (Cửa kính đôi sảnh/cầu K-B/K-C/K-E 2002), `LIB-ARCH-053` (Bậc tam cấp terrazzo & Ram dốc xe lăn 1:12 tay vịn inox kép) | `3` | `R102` (`QCVN 10`, `TCVN 4470`) |
| **`08B` Mái & Tum kỹ thuật** | `LIB-ARCH-055` (Tum phòng máy thang máy / Tum cầu thang mái kèm kim thu sét), `LIB-ARCH-056` (Ống đứng thoát mưa kẽm thông tầng 4 m + phễu thu), `LIB-ARCH-060` (Cửa xả nước lan can mái) | `3` | `R101`, `R103`, `R104` |
| **`08C` Giao thông đứng & Kết cấu** | `LIB-ARCH-057` (Tay vịn gỗ lim áp tường cầu thang), `LIB-ARCH-059` (Công-xôn BTCT đỡ console mặt đứng 3F) | `2` | `R101` (`TCVN 4319`) |
| **`08D` Cửa nội thất & Thoát nước mặt** | `LIB-ARCH-054` (Bộ cửa nội thất lâm sàng có ô gió kính mờ, cánh mở & ngưỡng inox), `LIB-ARCH-058` (Rãnh thoát nước sân song chắn gang) | `2` | `R102`, `R103` |

### 1.5. Mở rộng Bản sắc Bệnh viện Đa khoa Việt Nam năm 2005 (`DEC-WORLD-13` · `R105–R110`, +24 Prefab & +2 Room Presets)

Bổ sung **3 bộ kit Blender 4.5 Cycles PBR mới** (`CTCC_REAL_VN2005WardLife.fbx`, `CTCC_REAL_VN2005ClinicalOffice.fbx`, `CTCC_REAL_VN2005ArchSignage.fbx` — 24 sub-asset tách rời + 15 bản đồ PBR 2048² cặp B↔R `CAMPUS2_RealVN2005*` + 9 bảng in 2005 & 36 biển men xanh nâng cấp, 100% sạch `AR03`), **24 Prefab chuẩn hóa** và **2 Cụm Bài trí Phòng lắp ghép sẵn** (`PRESET-VN2005-WARD-BED`, `PRESET-VN2005-CLINIC-DESK`), nâng tổng thư viện lên **`300` Prefab (`1.162.731` tam giác đo thực tế Unity) + `14` Room Presets / `314` thumbnail 3D / `227/227` FBX (`0` orphan)**:

| Nhóm bổ sung (`DEC-WORLD-13`) | Mã Thư viện mới | Số lượng | Căn cứ chuẩn |
| --- | --- | ---: | --- |
| **Đời sống Buồng bệnh Nội trú VN 2005** | `LIB-WARD-022` (Khung màn tuyn 4 cọc inox & màn tuyn trắng), `LIB-WARD-023` (Chiếu cói viền đỏ & gối kẻ sọc), `LIB-WARD-024` (Phích nước vỏ sắt hoa văn 2L & cà mèn inox 3 tầng), `LIB-WARD-025` (Chồng ghế đẩu nhựa xanh-đỏ), `LIB-WARD-026` (Giường xếp vải bạt người nhà chăm nuôi), `LIB-WARD-027` (Dây phơi quần áo & khăn mặt ban công K-C) | `6` | `R108` |
| **Phòng khám & Nước uống Y tế 2005** | `LIB-CLIN-035` (Ghế đẩu inox tròn không tựa bác sĩ), `LIB-CLIN-036` (Tủ thuốc gỗ kính sơn xanh y tế), `LIB-HYGN-020` (Bình lọc nước sứ 20L trên kệ inox) | `3` | `R109` |
| **Thông gió Quạt, Khẩu hiệu, Biểu giá & Lịch 2005** | `LIB-MEP-043` (Quạt treo tường 2 dây giật), `LIB-MEP-044` (Hộp số quạt trần 5 nấc), `LIB-MEP-045` (Khẩu hiệu đỏ-vàng "Lương y như từ mẫu"), `LIB-MEP-046` (Khẩu hiệu đỏ-vàng "Sức khỏe là vốn quý nhất..."), `LIB-MEP-047` (Bảng 12 Điều Y Đức QĐ 2088/BYT), `LIB-MEP-048` (Biểu giá viện phí & BHYT 2005 NĐ 95/CP), `LIB-MEP-049` (Cặp áp phích Sốt xuất huyết & TCMR), `LIB-MEP-050` (Lịch bloc đỏ 18/11/2005 = 17/10 Ất Dậu) | `8` | `R105–R107`, `R110` |
| **Công nghệ CRT & Văn hóa Hành chính 2005** | `LIB-ADMN-032` (Máy tính bàn CRT 15" kem Win98/2000 BHYT), `LIB-ADMN-033` (TV CRT 21" treo giá góc cao), `LIB-ADMN-034` (Mặt bàn bác sĩ lót kính + danh bạ + ấm chè + sổ BHYT hồng), `LIB-ADMN-035` (Bộ ấm chén tiếp khách men sứ) | `4` | `R109` |
| **Cảnh quan Sân viện & Mái chống nóng 2005** | `LIB-EXT-051` (Cổ gốc cây quét vôi trắng chống sâu), `LIB-EXT-052` (Chốt vé gửi xe 500đ/1.000đ & dãy xe đạp sân viện), `LIB-ARCH-061` (Hệ mái tôn chống nóng khung kèo thép mạ kẽm) | `3` | `R105`, `R107` |

---

## 2. Kiến trúc Thư mục Quản lý Khoa học 3 Tầng (`DEC-WORLD-08..13` · Zero-Breakage, 0 Orphan)

Thay vì di chuyển trực tiếp tệp `.fbx`/`.blend` nguồn (gây gãy GUID hoặc đường dẫn xuất script Blender), hệ thống tổ chức song song **2 thư mục quản lý khoa học đồng bộ 1:1** trên nền kho nguồn bất biến (`Prototype/Assets/CTCC/Art/Meshes/` `227/227` FBX & `ArtSource/Blender/` `227/227` `.blend` truy vết 100%):

### 2.1. Thư mục Sản xuất Unity (`Prototype/Assets/CTCC/Art/Library/` — 36 Thư mục Con Khoa học)

```text
Prototype/Assets/CTCC/Art/Library/
├── 00_Catalog_Index/
│   └── HospitalPropLibrary.asset                # ScriptableObject tổng mục lục (300 Prefabs + 14 Room Presets)
├── 01_Ward_Furniture/                           # [27 mục · 138.641 tris] Nội trú & Buồng bệnh (+Màn tuyn, Chiếu cói, Phích/Cà mèn, Ghế nhựa, Giường gấp, Dây phơi)
├── 02_Clinical_Equipment/                       # [36 mục · 132.542 tris] Lâm sàng, Cấp cứu, X-Quang & Xét nghiệm (+Ghế đẩu inox BS, Tủ thuốc gỗ kính xanh)
├── 03_Hygiene_Sanitation/                       # [20 mục ·  56.555 tris] Vệ sinh, Khử khuẩn & KSNK (+Bình lọc nước 20L kệ inox)
├── 04_MEP_Signage_Safety/                       # [50 mục ·  66.526 tris] Cơ điện, Khí y tế, PCCC & Biển (+Quạt tường 2 dây, Hộp số quạt, Khẩu hiệu, 12 Điều Y Đức, Biểu giá 2005, Áp phích, Lịch bloc 18/11/2005)
├── 05_Admin_Archive_Office/                     # [35 mục · 146.274 tris] Hành chính, Tiếp đón, Lưu trữ & Trực (+Máy tính CRT 15", TV CRT 21", Mặt bàn kính+trà+BHYT, Bộ ấm chén)
├── 06_Logistics_Morgue_B1/                      # [19 mục ·  75.425 tris] Hậu cần, Bếp, Giặt là, Kho & Nhà đại thể
├── 07_Courtyard_Exterior/                       # [52 mục · 258.569 tris] Ngoại thất, Sân vườn, Khu phố & Đời sống sân viện (+Gốc cây quét vôi, Chốt gửi xe đạp/xe máy)
├── 08_Modular_Architecture/                     # [61 mục · 288.199 tris] Cấu kiện Kiến trúc Mô-đun, Cửa, Tum mái, Ram dốc & Mái tôn chống nóng (`DEC-WORLD-12..13`)
└── 09_Room_Presets/                             # [14 Nested Prefab] Cụm Bài trí Phòng Kéo-Thả (+PRESET-VN2005-WARD-BED, +PRESET-VN2005-CLINIC-DESK)
```

### 2.2. Thư mục Quản trị Dữ liệu & Trình duyệt Trực quan (`docs/campus/hospital-library/`)

```text
docs/campus/hospital-library/
├── catalog.html                  # Cổng Visual Asset Manager offline (lọc 3 tầng, 238 thumbnail 3D, BOM theo phòng, chép C#)
├── inventory.csv                 # Bảng tính BOM mở trực tiếp bằng Excel (228 đạo cụ + 10 cụm phòng, đủ kích thước & nguồn)
├── governed-non-library.csv      # Sổ kiểm soát 42 FBX phi thư viện (StoryExclusive / LegacySuperseded / CharacterRig / StoryVFX)
├── manifest.json                 # Dữ liệu phân cấp JSON Schema v2.0.0 (đồng bộ 1:1 với hospital-prop-library.json)
├── by-category/                  # 10 tệp JSON tách sẵn theo từng danh mục (01_Ward_Furniture.json .. 10_Governed_NonLibrary.json)
├── by-room/                      # 25 tệp JSON BOM tách riêng cho từng loại phòng (Ward.json, ER_Trauma.json, Surgery.json...)
└── thumbnails/                   # 238 ảnh PNG 256×256 render trực tiếp bằng camera URP 3D cho 228 Prefabs + 10 Room Presets
```

### 2.3. Quản trị 42 FBX Phi Thư viện (0 Tệp Mồ côi & 100% Truy vết `.blend`/`.py` trên 212/212 FBX)

Để đảm bảo kỷ luật tuyệt đối (`212/212` FBX trong `Prototype/Assets/CTCC/Art/Meshes/` đều có phân loại rõ ràng, truy vết đủ `212/212` tệp `.blend` trong `ArtSource/Blender/` và `212/212` script dựng trong `tools/`, **0 orphan**), 42 FBX không đưa vào kho tái sử dụng chung được lưu tại [governed-non-library.csv](hospital-library/governed-non-library.csv) và `by-category/10_Governed_NonLibrary.json`:
- **`StoryExclusive` (30 tệp):** Các đạo cụ cốt truyện/vật chứng/câu đố độc bản của chương CH01–CH08 (như hòm thư ngoài cổng `T01`, sổ trực, hộp cầu chì, vật chứng `E01–E12`, nhật ký/tài liệu khóa tuyến cốt truyện). Không được đặt trùng ngoài beat canon.
- **`LegacySuperseded` (7 tệp):** Các mesh thử nghiệm thời kỳ đầu đã được thay bằng phiên bản hero/Cycles chi tiết hơn; giữ nguyên tệp nguồn để bảo toàn an toàn tham chiếu cũ, đánh dấu cấm dùng cho phòng mới.
- **`CharacterRig` (4 tệp):** Hệ khung xương/mô hình nhân vật (Minh, Lan, Bảy, Orderly).
- **`StoryVFX` (1 tệp):** Hiệu ứng lưới chuyên biệt theo phân cảnh câu chuyện.

---

## 3. Quy chuẩn Kỹ thuật Prefab & Cách Tái sử dụng Nhanh

### 3.1. Hợp đồng Hệ trục, Tâm đặt (`Pivot`) & Lớp R/B

Mọi Prefab trong `Assets/CTCC/Art/Library/01..08/` và `09_Room_Presets/` đều tuân thủ 5 quy tắc cứng được kiểm chứng tự động bởi `HospitalPropLibraryBuilder.VerifyLibraryIntegrity`:
1. **Hướng mặt trước chuẩn Unity (`+Z` Forward):** Unity FBX Importer ánh xạ mặt trước Blender `-Y` thẳng sang trục **`+Z`** (`localRotation = Quaternion.identity`) và trục đứng **`+Y`**, giúp cả Prefab đơn lẫn 10 cụm `Nested Prefab` quay đúng mũi tên xanh `+Z` của Unity.
2. **Tâm đặt (`Pivot`) theo loại gắn (`mountType`):**
   - `Floor` / `ExteriorGround`: tâm đáy chạm sàn `Y = 0` — đặt trực tiếp lên cao độ sàn (`0.00f`, `0.20f`, `0.30f`, `4.04f`...) không cần cộng bù.
   - `Wall`: mặt lưng sát tường tại `Z = 0`, nhô vào phòng theo hướng `+Z`.
   - `Tabletop`: mặt đáy vật đặt tại `Y = 0` — cộng thẳng cao độ mặt bàn (`+0.882f` bàn làm việc, `+0.785f` tủ đầu giường).
   - `Ceiling`: đỉnh treo bám trần hoặc đáy dầm BTCT tại `Y = 0`.
3. **Vật liệu PBR hai lớp tự động:** Mọi Prefab gắn sẵn `Renderer` với cặp vật liệu Cycles PBR tương ứng (`PermanentRB`: tự động chuyển đổi `B ↔ R` qua `LayerFinish`; `ReportBOnly`: chỉ hiện ở Ca trực B; `RealROnly`: chỉ hiện ở Hiện thực R).
4. **Siêu dữ liệu gắn sẵn (`HospitalPropMeta`):** Mỗi Prefab mang sẵn `libId`, `viName`, `categoryCode`, `mountType`, `defaultLayer`, `measuredSizeMeters`, `triangleCount` — tra được ngay trong Unity Inspector.
5. **Tối ưu GI & Va chạm:** Đồ trang trí vừa/nhỏ mặc định tắt `ContributeGI` (nhận ánh sáng qua cặp Dual-GI LightProbe R/B để giữ thời gian bake nhanh) và giữ `BoxCollider` sạch cho đồ nội thất lớn (`collider = SolidBox`), tuyệt đối không tạo collider lởm chởm gây kẹt người chơi.

### 3.2. Ba Cách Tái sử dụng Thư viện (Cho Level Designer, Artist & Developer)

#### Cách 1: Trình duyệt Trực quan trong Unity Editor & Kéo-thả 3 tầng (Level Design)
- **Mở cửa sổ quản lý trực quan ngay trong Unity:** Menu `CTCC -> Library -> Hospital Asset Manager (Visual Browser)` (`HospitalPropLibraryWindow.cs`) để lọc theo 8 danh mục / 32 tiểu mục / 25 loại phòng / kiểu gắn / lớp R-B, xem ảnh thumbnail 3D, bấm **`Spawn in Scene`** đặt thẳng tại điểm nhìn Scene View (hỗ trợ `Undo`), **`Ping Prefab`**, hoặc **`Copy PlaceLib(...) C#`**.
- **Hoặc kéo-thả trực tiếp trong Project View (`Prototype/Assets/CTCC/Art/Library/`):**
  - Đồ đơn lẻ: mở đúng tiểu mục `01_Ward_Furniture/01A_Beds_And_Frames/` .. `08_Modular_Architecture/08D_Doors_Windows_And_Thresholds/` → kéo Prefab vào Scene.
  - Dựng nhanh cả phòng: kéo trực tiếp một trong 10 cụm từ `09_Room_Presets/09A..09C/` (`PRESET-WARD-BAY.prefab`, `PRESET-CLINIC-EXAM.prefab`, `PRESET-NURSE-STATION.prefab`, `PRESET-MINOR-SURGERY.prefab`...).
- Cập nhật lại toàn bộ thư viện & render 238 thumbnail 3D sau khi thêm tài sản mới:
  - `CTCC -> Library -> Rebuild Standardized Prefab Library`
  - `CTCC -> Library -> Render 3D Preview Thumbnails (238 PNGs)`
  - `CTCC -> Library -> Verify Library Integrity`

#### Cách 2: Mở Cổng Quản lý Trực quan Offline & Bảng tính Excel ngoài Unity
- Mở thẳng [docs/campus/hospital-library/catalog.html](hospital-library/catalog.html) trên bất kỳ trình duyệt nào (100% offline, không cần server) để duyệt toàn bộ `228` đạo cụ + `10` cụm phòng có ảnh 3D, lọc BOM theo phòng và sao chép mã C# chỉ với 1 lần bấm.
- Mở [docs/campus/hospital-library/inventory.csv](hospital-library/inventory.csv) bằng Microsoft Excel để lập kế hoạch sản xuất, theo dõi ngân sách tam giác và phân công artist.

#### Cách 3: Gọi bằng mã C# không dùng chuỗi FBX cứng (`HospitalAuthoring` / Procedural Dressing)
Trong các kịch bản dựng màn (`HospitalAuthoring.RealismOverhaul.cs` hoặc các chương mới), chỉ cần gọi `PlaceLib("<LIB-ID>", ...)`:
```csharp
// Đặt cụm 4 thùng rác y tế chuẩn BYT (QĐ 43/2007) tại hành lang thủ thuật
PlaceLib("LIB-HYGN-004", parentGroup, new Vector3(8.62f, 0f, 20.65f), yaw: 90f);

// Đặt xe tiêm inox 2 tầng kèm hộp chống sốc phản vệ (tự áp vật liệu cặp R/B)
PlaceLib("LIB-CLIN-013", parentGroup, new Vector3(30.55f, 0.20f, 28.42f), yaw: 162f);

// Tra cứu danh mục tại Editor/Runtime qua ScriptableObject (00_Catalog_Index/HospitalPropLibrary.asset):
var lib = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
var entry = lib.Find("LIB-CLIN-016");         // Máy đo điện tim 3 cần ECG
var sterilizers = lib.FindBySubFamily("02D"); // Toàn bộ nhóm Tiêm truyền, Thủ thuật & Tiệt khuẩn
```

#### Cách 4: Tra cứu cây thư mục, tiểu mục, BOM theo phòng & kiểm định bằng CLI (`tools/hospital_library_tool.py`)
```powershell
# In toàn bộ cây thư mục 3 tầng (35 tiểu mục) kèm số lượng và ngân sách tam giác
python tools/hospital_library_tool.py tree

# Xem danh sách vật dụng theo tiểu mục khoa học (VD: 02D, 06C, 01A)
python tools/hospital_library_tool.py subfamily 02D

# Tìm nhanh đạo cụ theo từ khóa tiếng Việt không dấu hoặc tiếng Anh
python tools/hospital_library_tool.py search "tiem"

# Lấy bảng vật tư (BOM) & Room Preset khuyến nghị cho 1 loại phòng
python tools/hospital_library_tool.py bom ExamClinic
python tools/hospital_library_tool.py bom NurseStation

# Xuất toàn bộ kho docs/campus/hospital-library/ (JSON, CSV, by-category, by-room, catalog.html) & kiểm định nghiêm ngặt
python tools/hospital_library_tool.py build
python tools/hospital_library_tool.py validate
```

---

## 4. Checklist Bài trí Tiêu chuẩn theo Loại Phòng Bệnh viện (Áp dụng Mở rộng CH02–CH08)

| Loại phòng (`roomType`) | Cụm dựng sẵn (`Preset`) | Bộ đạo cụ cốt lõi bắt buộc | Chi tiết đời sống & kiểm soát nhiễm khuẩn |
| --- | --- | --- | --- |
| **Buồng bệnh nội trú** (`Ward`) | `PRESET-WARD-BAY` | `LIB-WARD-001..003` (giường inox), `LIB-WARD-005` (tủ đầu giường), `LIB-WARD-007` (cọc truyền), `LIB-WARD-009` (rèm ngăn), `LIB-MEP-001` (thanh khí đầu giường) | `LIB-WARD-010/011` (phích nước, ca, giỏ người nhà — Lớp B), `LIB-MEP-025` (nội quy buồng bệnh), `LIB-HYGN-003` (thùng rác đạp chân) |
| **Phòng khám ngoại trú** (`ExamClinic`) | `PRESET-CLINIC-EXAM` | `LIB-ADMN-006` (bàn bác sĩ), `LIB-CLIN-026` (cụm máy đo huyết áp + ống nghe + sổ khám), `LIB-CLIN-010` (giường khám), `LIB-CLIN-015` (đèn cổ ngỗng), `LIB-CLIN-022` (cân chiều cao) | `LIB-MEP-023` (bảng đo thị lực Snellen), `LIB-ADMN-016` (giá treo áo blouse), `LIB-CLIN-016` (máy ECG ở phòng Nội/Tim mạch), `LIB-HYGN-001` (chậu rửa tay) |
| **Trạm Điều dưỡng trực** (`NurseStation`) | `PRESET-NURSE-STATION` | `LIB-ADMN-006/008`, `LIB-WARD-015` (giá hồ sơ bệnh án 12 ngăn), `LIB-CLIN-013` (xe tiêm 2 tầng + hộp chống sốc), `LIB-CLIN-027` (tủ thuốc treo tường) | `LIB-ADMN-015` (bảng tin bần lịch trực), `LIB-ADMN-017` (hòm thư góp ý gắn trên trụ tường đặc), `LIB-MEP-003` (tủ chữa cháy) |
| **Khoang Cấp cứu / Hồi sức** (`ER_Trauma`) | `PRESET-TRAUMA-BAY` | `LIB-CLIN-005` (cáng cấp cứu), `LIB-CLIN-009` (đèn tiểu phẫu), `LIB-CLIN-006` (xe thuốc cấp cứu), `LIB-CLIN-016` (máy ECG 3 cần), `LIB-CLIN-020/021` (khay Mayo & máy hút dịch) | `LIB-HYGN-004` (cụm 4 thùng rác 4 màu), `LIB-MEP-001` (thanh đầu giường gắn tường đặc), `LIB-MEP-024` (áp-phích quy trình cấp cứu) |
| **Phòng Tiểu phẫu & Tiệt khuẩn** (`Surgery`) | `PRESET-MINOR-SURGERY` | `LIB-CLIN-010`, `LIB-CLIN-009`, `LIB-CLIN-013` (xe tiêm), `LIB-CLIN-014` (nồi hấp hơi nước đứng), `LIB-CLIN-015` (đèn cổ ngỗng), `LIB-CLIN-017` (tủ sấy để bàn) | `LIB-HYGN-004` (4 thùng rác y tế), `LIB-MEP-022` (áp-phích 6 bước rửa tay), `LIB-CLIN-020/021` (khay dụng cụ & hút dịch) |
| **Phòng Xét nghiệm** (`Lab`) | `PRESET-LAB-BAY` | `LIB-CLIN-023` (bàn thí nghiệm & máy ly tâm), `LIB-CLIN-024` (tủ lạnh bảo quản mẫu/vắc-xin), `LIB-CLIN-017` (tủ sấy dụng cụ để bàn) | `LIB-HYGN-004` (4 thùng rác phân loại), `LIB-CLIN-020` (khay dụng cụ), `LIB-MEP-022` (áp-phích rửa tay) |
| **Sảnh Tiếp đón / Chờ khám** (`Reception`) | `PRESET-WASH-STATION` | `LIB-ADMN-001/002` (quầy tiếp đón/vách kính), `LIB-ADMN-010` (ghế băng chờ), `LIB-ADMN-017` (hòm thư góp ý & đường dây nóng) | `LIB-ADMN-015` (bảng tin), `LIB-HYGN-015` (xô lau sàn & biển sàn ướt), `LIB-ADMN-029` (cây cảnh chậu sứ), `LIB-SERV-018` (xe lăn) |
| **Nhà Đại thể B1** (`B1_Morgue`) | `PRESET-MORGUE-BAY` | `LIB-SERV-012` (tủ lạnh thi thể 6 ngăn), `LIB-SERV-013` (bàn khám nghiệm inox), `LIB-SERV-014` (băng ca phủ vải liệm), `LIB-SERV-015` (giá khay & bình Formalin 10%) | `LIB-SERV-016` (tủ sắt đồ khô), `LIB-MEP-007` (đèn chống ẩm bulkhead tầng hầm), `LIB-HYGN-001` (bồn rửa tay thoát sàn) |

---

## 5. Quy trình Thêm Đạo cụ Mới vào Thư viện (Standard Operating Procedure)

Khi sản xuất thêm bất kỳ vật dụng/nội thất mới nào cho Bệnh viện An Sinh:
1. **Nghiên cứu chuẩn trước khi dựng khối:** Xác nhận kích thước công thái học (mm), vật liệu đúng thời kỳ (1987–2005 vs 2012), và nội dung nhãn tiếng Việt nguyên bản (`AR03`, không spoiler).
2. **Dựng hình & Bake Cycles PBR cặp `B ↔ R`:** Dựng mặt trước theo trục Blender `-Y`, tâm đặt `Pivot` đúng loại (`Floor`/`Wall`/`Tabletop`/`Ceiling`), xuất `.fbx` vào `Prototype/Assets/CTCC/Art/Meshes/` và cặp texture PBR vào `Prototype/Assets/CTCC/Art/Textures/CampusV2/`.
3. **Đăng ký danh mục & Sinh Prefab:** Thêm bản ghi mới vào `tools/hospital_library_tool.py` (mã `LIB-<CAT>-<NNN>`), chạy:
   - `python tools/hospital_library_tool.py build`
   - Unity Menu `CTCC -> Library -> Rebuild Standardized Prefab Library`
   - `python tools/hospital_library_tool.py build` *(ghép lại `measuredSizeMeters` & `triangleCount` mới từ Unity)*
   - `python tools/hospital_library_tool.py validate` *(bắt buộc PASS `0 orphans`, `100%` Prefab & measured)*
4. **Kiểm định thực địa & Hình ảnh 1080p:** Đặt thử bằng `PlaceLib("LIB-...")`, chạy `VerifyLibraryIntegrity`, `VerifyHospitalDimensions` (72/72), `verify_windows.ps1` và kiểm tra trực tiếp bằng mắt qua ảnh chụp 1080p (tránh tuyệt đối việc treo đồ lên khung cửa kính, xuyên tường hoặc che lối đi TCVN).
