# PROJECT AN SINH — CAMPUS V2.0: HỒ SƠ KIẾN TRÚC & QUY HOẠCH CÔNG NĂNG TỔNG THỂ

- **Dự án:** *Ca Trực Cuối Cùng* (*The Last Night Shift*)
- **Triết lý thiết kế:** **Real Hospital First — Horror Game Second** (Thiết kế một bệnh viện đa khoa tuyến huyện/khu vực Việt Nam giai đoạn **1987–2012** có thể tồn tại và vận hành thực sự ngoài đời thực trước khi áp đặt lớp bối cảnh kinh dị và hai thực tại **R 2012 ↔ B 2005**).
- **Nguồn chuẩn & Ràng buộc bảo toàn:** Core v3.6.2 (`docs/01…07`), `DEC-WORLD-01`, `DEC-V33-06` / `DEC-V331-01`, `DEC-V36-CH01-01` / `DEC-V361-CH01-01`, `DEC-VO-01`, `AR03` (100% hư cấu), `docs/prototype/layout.json` (khóa tuyệt đối toàn bộ tọa độ `LOC01–12`, `AP00–11`, `AN01–08`, `G01–G08`, `S1/S2/S3`, `E01–E12`, `F101`, `WR05`, Save v7).
- **Chuẩn đối chiếu kiến trúc y tế Việt Nam thời kỳ 1987–2012:**
  - `TCVN 4470:1995` & `TCVN 4470:2012` (Tiêu chuẩn thiết kế Bệnh viện Đa khoa — hành lang giữa ≥ 2,4–3,0 m có tay vịn cao 0,75–0,80 m, hành lang bên ≥ 1,8–2,4 m, chiều cao thông thủy phòng thường ≥ 3,0 m, phòng thủ thuật/phẫu thuật ≥ 3,3 m, tách 5 khối chức năng).
  - `52 TCN–CTYT 0041:2005` & `TCVN 9213:2012` (Tiêu chuẩn thiết kế Bệnh viện Quận/Huyện quy mô nhỏ 50–100 giường hạng III — tách 4 luồng giao thông, đặt nhà đại thể/bếp/giặt/rác thải ở cuối hướng gió với cổng hậu cần riêng).
  - Đối chiếu hình thái phát triển nhiều giai đoạn của các bệnh viện công lập Việt Nam thời kỳ Đổi Mới (BVĐK Củ Chi 2002/2004, BVĐK Long Thành, hồ sơ JICA BV Trung ương Huế 2003 & Đà Nẵng 2004–2005): khung BTCT nhịp 4 m, gạch bông gió cầu thang, ốp chân tường sơn dầu xanh 1,15 m / gạch men lửng, sàn gạch bông 20×20 cm và đá mài granito, phòng X-quang có buồng tối tráng phim ướt thủ công, giường inox + tủ đầu giường inox + quạt trần Vinawind, bảng nội quy khung kính.

---

## 1. Kiểm toán Hiện trạng (Campus-v1 / World-Realism) & 14 Lỗi Cấu trúc Cần Khắc phục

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

## 2. Phương án Tổng thể & Chương trình Công năng 6 Khối + B1 (Campus V2.0)

- **Diện tích khu đất:** `100 × 110 m = 11.000 m²` (`1,1 ha`), `X ∈ [-42..+58]`, `Z ∈ [-30..+80]`.
- **Tổng diện tích sàn xây dựng (GFA):** `~6.680 m²` (gồm B1 `~740 m²` và toàn bộ sàn nổi `K-A..K-F` đã đóng kín công năng).
- **Quy mô giường quy hoạch (`DEC-WORLD-01`, Planning Seed — không phải canon thoại):** **88 giường thường quy** = `22 buồng chuẩn × 4 giường` (`K-A Tầng 2`: 8 buồng = 32 giường; `K-C 3 tầng`: 2 + 6 + 6 = 14 buồng = 56 giường), tách biệt hoàn toàn với 4 giường lưu cấp cứu `K-D`, giường tạm `101/4` và 12 vị trí đặc biệt Khu C (`LOC12`).
- **4 Luồng giao thông & 4 Cổng độc lập (`W-Q01 / W-Q04`):**
  1. **Luồng 1 (Ngoại trú / Công cộng):** Cổng chính `G1 (-30, -30)` → Sảnh `K-B` → Quầy thuốc / Phòng khám / Căng-tin → Cầu nối có mái `K-B ↔ K-A`.
  2. **Luồng 2 (Cấp cứu Ưu tiên):** Cổng Cấp cứu `G3 (53, -30)` có barie & vòm biển đỏ → Đường riêng vạch đỏ-trắng → Mái đón xe cấp cứu `K-D` → Sảnh phân loại / Hồi sức / X-quang → Hành lang chuyển `K-D ↔ LOC04`.
  3. **Luồng 3 (Trực đêm & Nội trú):** Cổng phụ `G2 (4, -20)` → Sân `LOC01` → Quầy trực đêm `LOC02` → `LOC03/P.101` → Thang `S1` (độc lập B1) → Khu B (`LOC05–06`) → Cầu nối 2 tầng `K-A ↔ K-C` → Khối Nội trú `K-C`.
  4. **Luồng 4 (Hậu cần, Kỹ thuật & Nhà đại thể):** Cổng Hậu cần Bắc `G4 (14, 80)` → Sân giao nhận `K-F` (Bếp, Giặt là, Nồi hơi/Máy phát, Trạm Oxy, Trạm Biến áp, Nhà rác) → Nhánh Tây kín đáo xuống Ram dốc Nhà xác `-3,40 m` (`LOC10`, tách biệt sảnh công cộng & `LOC12`) và Nhánh Đông xuống Sân sau hạ cốt `-1,90 m`.

### Bảng Danh mục Phòng & Công năng Toàn Bệnh viện (100% Có Thực thể Kiến trúc & Nội thất 3D)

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

## 3. Chính sách Hiệu năng, Ánh sáng Trung tính & Bảo toàn Canon

- **Ngân sách hiệu năng `TASK031-D` (1080p Medium, Intel Arc iGPU):** Giữ `gpu50 ≤ 14,73 ms`, `wall50 ≤ 16,60 ms` nhờ:
  1. Tối ưu `CTCC_ENV_StairwellBreezeBay_1987` từ `26.796 tris` xuống `~4.800 tris` (`LOD0`) kèm `LOD1/LOD2`.
  2. Gắn hệ thống `CampusWingRenderGroup` theo từng khối (`KB`, `KC`, `KD`, `KE`, `KF`, `KA_Annex`) vào `HospitalScene.Performance.cs`: tự động ẩn nội thất khối xa khi người chơi đứng trong phòng kín (`LOC03`, `LOC04`, `LOC09`), nhưng luôn hiển thị 100% khi nhìn từ sân, cửa sổ, trên cao hoặc đứng gần/trong khối đó.
  3. Cấu hình đồng bộ `PC_Low_RPAsset`, `PC_RPAsset` (Medium) và `PC_High_RPAsset` (High).
  4. Mở rộng `LightProbeGroup` Dual-GI (`R` & `B`) phủ toàn bộ `K-B..K-F`, `LOC05–12` và `S1–S3`, thêm `ReflectionProbe` cho `LOC05`, `LOC09` và `CAMPUS_EXT`.
- **Kiểm định Ánh sáng Trung tính (Neutral Architectural Light Mode):** Bổ sung kênh ảnh `N` trong `HospitalGame.Loc02Shots.cs` (tắt sương mù kinh dị, tắt color grading tối, dùng ánh sáng ngày trung tính đều + đèn nội thất trung tính) để thẩm định hình khối, tỷ lệ, UV, khớp nối, nội thất và chữ biển hiệu của **tất cả 6 khối + B1** mà không giấu khuyết điểm dưới bóng tối.
- **Mở rộng Âm thanh 48 kHz:** Thêm 8 vòng lặp không gian mới (máy bơm/kỹ thuật B1, máy nén tủ lạnh nhà xác, giọt nước ống B1, gió rít gạch bông gió `S1`, phòng kho `LOC07`, gió lá sân viện, tiếng phố đêm xa, nồi hơi `K-F` ở B), nâng tổng `AudioReverbZone` từ 4 lên 11 vùng bao phủ toàn viện, và nâng cấp `EnvironmentalAudio.Step()` theo vật liệu sàn thực tế.
