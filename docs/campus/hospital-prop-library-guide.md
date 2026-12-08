# Nghiên cứu Chuyên sâu & Hệ thống Thư mục Quản lý Khoa học Vật dụng – Nội thất Bệnh viện An Sinh (`DEC-WORLD-07` · `DEC-WORLD-08`)

> **Phạm vi & Chống trùng lặp (`AGENTS.md`):** Tài liệu này thuộc Tầng 3 (`docs/campus/`) — là hồ sơ nghiên cứu quy chuẩn trang thiết bị bệnh viện đa khoa tuyến huyện Việt Nam (1987–2012) và cẩm nang vận hành **Hệ thống Thư mục Quản lý Khoa học Vật dụng – Nội thất Tái sử dụng** (`228` Prefab chuẩn hóa trong **8 danh mục → 32 tiểu mục** + `10` cụm bài trí phòng `PRESET-*` trong **3 tiểu mục** = **35 thư mục con khoa học**, `238` ảnh thumbnail 3D URP, `100%` truy vết `212/212` FBX ↔ `.blend` ↔ script dựng). Không sao chép canon cốt truyện, kịch bản thoại hay walkthrough; mọi nguồn chân lý kiến trúc/art/kỹ thuật/dữ liệu trỏ về [Core 03](../03_World_Architecture_Bible.docx), [Core 05](../05_Art_Audio_Bible.docx), [Core 06](../06_Technical_Design_Document.docx) và [Core 07](../07_Production_Database.xlsx).
>
> **Thư mục Quản lý Khoa học & Cổng Tra cứu Trực quan (`docs/campus/hospital-library/`):**
> - **Cổng Quản lý Trực quan Offline (Visual Asset Manager HTML, 238 thumbnail 3D, lọc 3 tầng & chép `PlaceLib` 1-click):** [hospital-library/catalog.html](hospital-library/catalog.html)
> - **Bảng kê Excel Bill of Materials (`228` đạo cụ + `10` cụm phòng, UTF-8 BOM):** [hospital-library/inventory.csv](hospital-library/inventory.csv) · **Sổ quản trị 42 FBX phi thư viện:** [hospital-library/governed-non-library.csv](hospital-library/governed-non-library.csv)
> - **Danh mục phân cấp JSON Schema v2.0:** [hospital-library/manifest.json](hospital-library/manifest.json) *(đồng bộ 1:1 với [hospital-prop-library.json](hospital-prop-library.json), kèm tách sẵn `by-category/` 10 tệp & `by-room/` 25 loại phòng)*
> - **Bảng đối chiếu trực quan 3D & 1080p:** [Tổng quan 3D 35 tiểu mục](evidence/hospital-library-thumbnails-overview.jpg) · [8 đạo cụ chuẩn Bộ Y tế trong game](evidence/hospital-prop-library-catalog.jpg) · [Nhật ký QA & build](evidence/hospital-library-qa.txt)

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

---

## 2. Kiến trúc Thư mục Quản lý Khoa học 3 Tầng (`DEC-WORLD-08` · Zero-Breakage, 0 Orphan)

Thay vì di chuyển trực tiếp tệp `.fbx`/`.blend` nguồn (gây gãy GUID hoặc đường dẫn xuất script Blender), hệ thống tổ chức song song **2 thư mục quản lý khoa học đồng bộ 1:1** trên nền kho nguồn bất biến (`Prototype/Assets/CTCC/Art/Meshes/` `212/212` FBX & `ArtSource/Blender/` `212/212` `.blend` truy vết 100%):

### 2.1. Thư mục Sản xuất Unity (`Prototype/Assets/CTCC/Art/Library/` — 35 Thư mục Con Khoa học)

```text
Prototype/Assets/CTCC/Art/Library/
├── 00_Catalog_Index/
│   └── HospitalPropLibrary.asset                # ScriptableObject tổng mục lục (228 Prefabs + 10 Room Presets)
├── 01_Ward_Furniture/                           # [20 mục · 128.395 tris] Nội trú & Buồng bệnh
│   ├── 01A_Beds_And_Frames/                     #   4 mục: Giường bệnh inox, P.102, biến thể sống, khung thanh lý
│   ├── 01B_Bedside_And_Tables/                  #   2 mục: Tủ đầu giường, bàn ăn có bánh xe
│   ├── 01C_IV_Curtains_And_Charts/              #   4 mục: Cọc truyền, dịch truyền, rèm che giường, giá bệnh án 12 ngăn
│   └── 01D_Patient_Life_And_Care/               #  10 mục: Phích nước, cà mèn, giỏ người nhà, nạng, ghế đẩu, dép, ca men
├── 02_Clinical_Equipment/                       # [30 mục · 121.824 tris] Lâm sàng, Cấp cứu, X-Quang & Xét nghiệm
│   ├── 02A_Radiology_And_Darkroom/              #   4 mục: Máy X-Quang ray sàn, giá áo chì, 3 bể tráng phim, hộp đọc phim
│   ├── 02B_Emergency_And_Resuscitation/         #   6 mục: Cáng cấp cứu, xe thuốc đỏ, monitor, bình oxy, đèn mổ, hút dịch
│   ├── 02C_Outpatient_And_Diagnostics/          #   7 mục: Giường khám, bậc chân, bình phong, đèn cổ ngỗng, ECG, cân, bộ bàn BS
│   ├── 02D_Treatment_And_Sterilization/         #   8 mục: Xe tiêm + hộp sốc, nồi hấp hơi nước, tủ sấy AS-180, tủ/xe dụng cụ
│   └── 02E_Laboratory_And_Pharmacy/             #   5 mục: Bàn xét nghiệm & ly tâm, tủ lạnh mẫu, quầy thuốc, tủ thuốc kính
├── 03_Hygiene_Sanitation/                       # [15 mục · 51.051 tris] Vệ sinh, Khử khuẩn & Kiểm soát Nhiễm khuẩn
│   ├── 03A_Handwash_And_Scrub/                  #   4 mục: Bồn rửa tay 3D, xà phòng & khăn, bồn P.101, sát khuẩn tay nhanh
│   ├── 03B_Medical_Waste_And_Linen/             #   5 mục: Cụm 4 thùng rác 4 màu BYT, thùng đạp chân vàng, xe/túi đồ vải bẩn
│   └── 03C_Ward_WC_Water_And_Cleaning/          #   6 mục: Bồn cầu, phụ kiện WC, giấy VS, tay vịn WC, bình nước sôi, xô lau sàn
├── 04_MEP_Signage_Safety/                       # [32 mục · 52.666 tris] Cơ điện (MEP), Khí y tế, PCCC & Biển báo
│   ├── 04A_Medical_Gas_And_Power/               #   8 mục: Hộp khí đầu giường, dàn khí, tủ điện 380V, CB1–CB6, máng ống B1
│   ├── 04B_HVAC_Lighting_And_Plumbing/          #   9 mục: Điều hòa trong/ngoài, đèn T8, quạt trần/tường/cây, đèn B1, cụm bơm
│   ├── 04C_Fire_Safety_And_PA/                  #   4 mục: Tủ chữa cháy PCCC, bình MFZ4, đèn EXIT, loa phát thanh PA
│   └── 04D_Signage_Posters_And_Clocks/          #  11 mục: 6 áp phích BYT, sơ đồ tầng, biển treo trần, biển phòng, đồng hồ, bảng giường
├── 05_Admin_Archive_Office/                     # [29 mục · 140.416 tris] Hành chính, Tiếp đón, Lưu trữ & Hội trường
│   ├── 05A_Reception_And_Information/           #   7 mục: Quầy lễ tân, vách kính, tủ tin, ghế băng chờ, bảng bần, hòm thư góp ý
│   ├── 05B_Desks_Seating_And_Offices/           #  12 mục: Bàn điều dưỡng/hành chính/GĐ, ghế trực, tủ hồ sơ, két sắt, sofa, cây cảnh
│   ├── 05C_Archives_And_Records/                #   6 mục: Kệ hồ sơ 2 mặt, bục tra cứu, chồng thùng hồ sơ, thang kho, giấy tờ rơi
│   └── 05D_Briefing_Hall_And_Stage/             #   4 mục: Bục phát biểu, phông sân khấu, ghế hội trường 3 chỗ, bàn chủ tọa
├── 06_Logistics_Morgue_B1/                      # [18 mục · 71.929 tris] Hậu cần, Bếp, Giặt là, Kho & Nhà đại thể
│   ├── 06A_Power_Boiler_And_Workshop/           #   4 mục: Lò hơi công nghiệp, máy phát 150kVA, bàn nguội B1, phuy dầu & ống
│   ├── 06B_Kitchen_Laundry_And_Stores/          #   7 mục: Máy giặt, nồi súp hơi, chụp hút mùi bếp, giá blouse, kệ kho & carton
│   ├── 06C_Morgue_And_Autopsy/                  #   5 mục: Tủ lạnh thi thể 6 ngăn, bàn khám nghiệm, băng ca liệm, giá Formalin, tủ khô
│   └── 06D_Internal_Transport/                  #   2 mục: Xe lăn bệnh viện, xe đẩy vận chuyển nội bộ
├── 07_Courtyard_Exterior/                       # [34 mục · 180.933 tris] Ngoại thất, Sân vườn & Hạ tầng Quần thể
│   ├── 07A_Gates_Guardhouse_And_Fences/         #   7 mục: 3 cổng vòm chính/cấp cứu/hậu cần, trụ cổng 1987, nhà bảo vệ, rào niêm phong
│   ├── 07B_Site_Utilities_And_Kiosks/           #  10 mục: Trạm Oxy, TBA, căng-tin, nhà xe, bảng sơ đồ, trụ cứu hỏa, thùng rác sân
│   ├── 07C_Landscape_And_Street_Furniture/      #  15 mục: Ghế đá mài, cột cờ, tủ Công đoàn, bồn cây/cây xanh nhiệt đới, đèn đường, mương
│   └── 07D_Campus_Vehicles/                     #   2 mục: Xe cứu thương cổ 1990s–2005, xe máy số thập niên 2000
├── 08_Modular_Architecture/                     # [50 mục · 263.391 tris] Cấu kiện Kiến trúc Mô-đun Bệnh viện
│   ├── 08A_Exterior_Facades_And_Canopies/       #  15 mục: Mặt đứng K-A/B/C/D/F, mái đón, gạch bông gió cầu thang, hành lang cầu nối
│   ├── 08B_Roofs_Chimney_And_Site_Walls/        #   5 mục: Ống khói gạch, hàng rào gạch sắt, mái tôn, đài nước, bồn inox sân thượng
│   ├── 08C_Structural_Beams_Arches_And_Rails/   #  14 mục: Dầm BTCT, vòm hành lang, cột pilaster, tay vịn 0,78 m, lan can, bậc vỡ B1
│   └── 08D_Doors_Windows_And_Thresholds/        #  16 mục: Cửa buồng/nhân viên/cấp cứu/B1/GĐ, cửa sổ khung thép 3 khổ, ngưỡng cửa
└── 09_Room_Presets/                             # [10 Nested Prefab] Cụm Bài trí Phòng Kéo-Thả
    ├── 09A_Inpatient_And_Outpatient/            #   3 cụm: PRESET-WARD-BAY, PRESET-CLINIC-EXAM, PRESET-NURSE-STATION
    ├── 09B_Emergency_Surgery_And_Lab/           #   3 cụm: PRESET-TRAUMA-BAY, PRESET-MINOR-SURGERY, PRESET-LAB-BAY
    └── 09C_Hygiene_Admin_And_Morgue/            #   4 cụm: PRESET-WASH-STATION, PRESET-WASTE-POINT, PRESET-ADMIN-OFFICE, PRESET-MORGUE-BAY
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
