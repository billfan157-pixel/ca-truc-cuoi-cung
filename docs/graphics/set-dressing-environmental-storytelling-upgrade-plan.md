# Kế hoạch Nâng cấp Toàn diện Set Dressing & Mật độ Kể chuyện Môi trường (Environmental Storytelling Density)

- **Dự án:** *Ca trực cuối cùng* — Bệnh viện Đa khoa An Sinh (1987–2005–2012)
- **Ngày lập:** 18/12/2026
- **Chuẩn tham chiếu:** Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02..14`) · [Core 03](../Core/03_World_Architecture_Bible.docx) · [Core 04](../Core/04_Level_Chapter_Design.docx) · [Core 05](../Core/05_Art_Audio_Bible.docx) · [Core 06](../Core/06_Technical_Design_Document.docx) · [Core 07](../Core/07_Production_Database.xlsx)
- **Phạm vi kỹ thuật:** `Prototype/Assets/CTCC/Editor/HospitalAuthoring*.cs`, `HospitalPropLibrary` (300 Prefab / 229 FBX), Blender 4.5.10 LTS Cycles PBR (`tools/blender_assets/`), Unity 6.3 LTS (`6000.3.28f1`) / URP 17.3 Forward+.
- **Ràng buộc khóa cứng:** Tuân thủ `AR03` (bản sắc bệnh viện VN 2005 trung tính, 0 thương hiệu thật, 0 spoiler text), `no-doc-effect-annotations-in-game` (*Show, Don't Tell*), bảo toàn `72/72` `VerifyHospitalDimensions`, `38/38` Module QA, Save v7, sightline `Lan` / `AN01` / `F101` / `OBS101A–C`, và trần hiệu năng `gpu50 ≤ 14,73 ms` (1080p Medium).

---

## 1. Chẩn đoán Chuyên sâu từ Mã nguồn & Thư viện Thực tế

Qua rà soát trực tiếp bộ mã dựng màn chơi (`HospitalAuthoring*.cs`) và thư viện đạo cụ (`docs/campus/hospital-prop-library-guide.md`), điểm yếu hiện tại không phải do thiếu asset tổng thể mà bắt nguồn từ **5 nút thắt mang tính cấu trúc**:

### 1.1. Nghịch lý "Thư viện giàu nhưng khu vực cốt lõi CH01 lại trống"
- `HospitalPropLibrary` đã có **300 Prefab** (`229/229` FBX truy vết, 0 orphan, trung bình `4.357,8` tris/asset), gồm cả bộ bản sắc VN 2005 (`DEC-WORLD-13`: màn tuyn `LIB-WARD-022`, chiếu cói `LIB-WARD-023`, phích nước/cà mèn `LIB-WARD-024`, chồng ghế nhựa `LIB-WARD-025`, giường xếp `LIB-WARD-026`, quạt treo tường 2 dây giật `LIB-MEP-043`, hộp số quạt `LIB-MEP-044`, cụm 4 thùng rác y tế `LIB-HYGN-004`, xe tiêm `LIB-CLIN-013`, giá úp bô `LIB-HYGN-017`).
- Tuy nhiên, `HospitalAuthoring.VN2005Authenticity.cs` chủ động đặt rào cản *không can thiệp vào Phòng 101 (`LOC03`) và khu vực quầy tiếp tân (`LOC02`)* để tránh đụng tuyến chính CH01. Hệ quả là các cánh phụ (`P.102`, `K-B`, `K-C`) có độ chân thực tốt hơn hẳn, trong khi **4 không gian người chơi dành nhiều thời gian nhất đầu game** lại trống và sạch nhất.

### 1.2. Mật độ đặt prop và weathering quá thưa tại `LOC02`, `LOC03` và Hành lang
- **Phòng 101 & Hành lang (`LOC03`):**
  - `HospitalAuthoring.InteriorDetails.cs`: trong `LOC03` chỉ gọi duy nhất **1 lệnh `DressToilet(...)`** (nhà vệ sinh), không đặt thêm bồn rửa, tủ chuẩn bị hay cụm vật tư y tế.
  - `HospitalAuthoring.RealismOverhaul.cs` (`DressRealism_LOC03AndLOC04`): chỉ đặt 5 prop tường/góc và đúng 1 cụm `PatientBedsideClutter` ở Giường 1 (lớp B).
  - `HospitalAuthoring.Weathering.cs`: toàn bộ `LOC03` (cả Phòng 101 và Hành lang) chỉ có **3 weathering quad** (`Vữa bong sát dầm`, `Dấu bảng đã tháo`, `Sơn bong dưới bậu`).
  - `HospitalAuthoring.CloseupDetails.cs`: có **0 công tắc tường** trong `LOC03` (chỉ có 8 công tắc toàn khuôn viên) và chỉ 1 decal sàn ở hành lang.
- **Quầy tiếp tân & Sảnh chính (`LOC02`):**
  - Mặt quầy tiếp tân gom toàn bộ vào 1 khối tĩnh `CTCC_PROP_ReceptionProps`.
  - 5 dãy ghế chờ inox (`CTCC_LOC02_WaitingBench` trong `HospitalAuthoring.Art.cs`) đặt vuông góc tuyệt đối (`0° / 90°`), trống trơn, không có đồ người nhà bỏ quên, rác giấy hay sự xô lệch ở lớp R.
  - Toàn bộ sảnh `LOC02` chỉ có **2 weathering quad** trong `Weathering.cs`.

### 1.3. Lặp module cứng và đối xứng hình học giữa các phòng
- `HospitalAuthoring.Art.cs` (`BuildFurnishing`): 3 giường Phòng 101 đặt song song cứng (`yaw = 0° / 180°`); Giường 1 & 3 dùng chung 1 mesh `CTCC_PROP_WardBed`, chỉ Giường 2 dùng `CTCC_LOC03_WardBedLived`; cả 3 tủ đầu giường dùng chung 1 mesh đóng kín `CTCC_PROP_BedsideCabinet`.
- `HospitalAuthoring.Ward102.cs`: 6 giường xếp theo lưới đối xứng 3+3 tuyệt đối (`x = 10.47` và `16.38`, `yaw = ±90°`, jitter = `0°`), chỉ có 2 trạng thái vải (`tucked: true/false`).
- `VN2005Authenticity.cs` và `InteriorDetails.cs`: các phòng `P.201–203`, `P.205–207` và 3 tầng `CAMPUS_WINGS` bị sinh bằng vòng lặp `for/foreach` với tọa độ tương đối lặp lại y hệt nhau.

### 1.4. Chuyển đổi B (2005) ↔ R (2012) mới dừng ở đổi vật liệu, thiếu biến đổi hình học
- Hệ thống `LayerFinish` (`*_B` ↔ `*_R`) xử lý tốt bề mặt ố màu/bong tróc, nhưng hình học gần như bất động giữa 2 mốc thời gian: tủ không mở hé/bung bản lề, rèm chỉ co giãn scale (`.77` ↔ `.31`) chứ chưa tuột khoen/rủ xéo, ghế/cọc truyền chưa đổ nghiêng hay bị xô lệch, sàn chưa có vũng nước đọng phản xạ thật.

### 1.5. Mất cân đối giữa Textual Storytelling và Spatial Storytelling
- Kể chuyện bằng văn bản, phiếu bàn giao (`F101`, `AS-05B`, `OBS101C`), sổ trực (`AN01`), biển hiệu và bảng nội quy đang ở mức rất mạnh.
- Kể chuyện bằng không gian 3D và đồ vật (silhouette, clutter, dấu vết sinh hoạt, vết cào, vật thể bị xê dịch) chưa tạo đủ tầng đọc thị giác trong 5 giây đầu để người chơi *cảm và nghi ngờ* trước khi bấm Inspect đọc chữ.

---

## 2. Chuẩn AAA Horror: Mô hình 5 Tầng Mật độ Kể chuyện Không gian

Nâng cấp set dressing không phải là "rải rác đồ vật ngẫu nhiên", mà là tổ chức không gian theo **5 tầng lớp có chủ đích**:

1. **Tầng Kiến trúc & Dấu vết thời gian (Macro):** Phào chỉ, gờ chống va băng ca (`Phase3Upgrade.cs`), kết hợp vũng nước đọng phản xạ (URP Decal Projector), mảng vữa rơi vụn tụ ngay chân tường, vết cào/xước cao su ở độ cao băng ca (`0,85 m`) và tay nắm cửa.
2. **Tầng Nội thất & Phá đối xứng (Medium):** Không có phòng nào đặt 100% vuông góc. Ít nhất 20–30% đồ nội thất phải mang độ lệch có lý do (giường bị đẩy xéo, ghế xoay về phía người từng ngồi trực, cánh tủ/ngăn kéo mở góc khác nhau).
3. **Tầng Cụm Clutter sinh hoạt (Micro-Clusters):** Đồ vật đi theo cụm chức năng (khay thuốc + vỉ thuốc bóc dở + cốc nước; ổ cắm + dây điện + quạt; cọc truyền + chai dịch + dây truyền rối), không rải rời rạc.
4. **Tầng Tiểu truyện hiện trường (Environmental Vignettes):** Mỗi phòng/góc kể đúng **1 biến cố nhỏ** đọc được không cần chữ (rời giường gấp, lục ngăn kéo vội, xe đẩy hỏng bánh bỏ dở giữa ca).
5. **Tầng Tương phản Thời gian (R 2012 ↔ B 2005 Physical Delta):** Cùng một cụm đồ vật nhưng ở **B (2005)** là *đang sống / vừa bị cắt ngang*, sang **R (2012)** là *bị kéo lê / đổ vỡ / ẩm mục / tụ rác* — kể trực tiếp quãng đứt gãy 7 năm mà không cần giải thích bằng text.

---

## 3. Kế hoạch Nâng cấp Toàn diện (5 Trụ cột)

### Trụ cột 1: Hệ thống Biến thể Phòng & Phá đối xứng có kiểm soát (`RoomVariation`)

Thay thế cơ chế lặp tọa độ cứng bằng **Ma trận 6 Trạng thái Phòng (Room Archetypes)** kết hợp seed xác định theo `roomId` (deterministic seed, đảm bảo mỗi lần build scene cho kết quả nhất quán):

| Archetype | Dấu hiệu hình học (Lớp B · 2005) | Biến đổi vật lý sang Lớp R · 2012 | Khu vực áp dụng ưu tiên |
| :--- | :--- | :--- | :--- |
| **1. Vừa xuất viện / Dọn dở** | Chăn gấp gọn cuối giường, tủ trống hé `10°`, cốc ráo nước | Viền bụi chữ nhật mặt đệm, ngăn kéo hé `12 cm`, vỏ thuốc rỗng rơi góc | Giường 1 (P.101), P.201 |
| **2. Rời đi đột ngột** | Chăn hất lệch, dép lệch hướng ra cửa, dây truyền tháo dở | Ghế đẩu đổ nghiêng, cốc men úp trên sàn, giấy hồ sơ bung rời | Giường 2 (P.101), P.102 |
| **3. Quá tải / Người nhà trực** | Chiếu cói cuộn dở, phích nước, cà mèn, chồng ghế nhựa | Chiếu mốc bung sợi, túi nilon/rác tụ góc, ghế gãy dạt tường | Giường 3 (P.101), K-C |
| **4. Bị lục lọi / Di tản** | Ngăn kéo mở `35–60%`, bìa còng xếp chồng cao bất thường | Thùng carton rạch nắp, hồ sơ rơi vãi theo hướng gió cửa sổ | Quầy LOC02, Phòng trực |
| **5. Hỏng hóc / Ngập dột** | Xô hứng nước + biển sàn ướt, vệt ố trần nhẹ | Vũng nước đọng phản xạ thật, mảng vữa rơi vụn, giấy mục dính sàn | Cửa sổ P.101, LOC05, P.206 |
| **6. Bị phong tỏa / Kéo lê** | Rèm kéo lửng bất đối xứng, khoảng trống bất thường | Vết xước vữa, băng keo bóc dở, rèm tuột `2–3` khoen rủ xéo | Hốc Giường 4 (P.101), LOC04 |

**Quy tắc phá đối xứng bắt buộc:**
- **Micro-Jitter có biên độ:** Đồ di động (ghế, cọc truyền, thùng rác, thùng carton) luôn xoay lệch `±6°–28°` và dịch tâm `±4–12 cm`; giường ở lớp R có thể lệch `±1,5°–3,5°` (riêng Giường 1–3 Phòng 101 giữ nguyên `BoxCollider` để bảo toàn `NavMesh` và `VerifyHospitalDimensions`).
- **4 biến thể vải & rèm:** Mở rộng từ 2 trạng thái (`tucked: true/false`) lên 4 mesh độc lập: *gấp gọn*, *hất lệch*, *nhàu nhĩ kèm gối xẹp*, và *rèm tuột khoen rủ xéo*.
- **Tủ & ngăn kéo đa trạng thái:** Tách cánh tủ và ngăn kéo của `CTCC_PROP_BedsideCabinet` thành sub-mesh xoay/trượt được khi author (`0°`, `15°`, `45°`; ngăn kéo kéo ra `0,08–0,18 m`).

---

### Trụ cột 2: Danh mục Clutter Kit & Micro-Props (Tái triển khai vs Sản xuất mới)

#### Nhóm A — Tài sản đã có trong 300 Prefab, cần mở khóa & tái triển khai ngay
Đưa có chọn lọc vào `LOC02`, `LOC03` và Hành lang (tránh hoàn toàn vùng tương tác khóa cứng):
- **Đời sống buồng bệnh VN 2005:** `LIB-WARD-023` (chiếu cói & gối kẻ sọc), `LIB-WARD-024` (phích nước & cà mèn), `LIB-WARD-025` (chồng ghế nhựa), `LIB-WARD-026` (giường xếp người nhà).
- **MEP & Thiết bị điện:** `LIB-MEP-043` (quạt treo tường 2 dây giật), `LIB-MEP-044` (hộp số quạt 5 tốc độ), `CTCC_ENV_WallOutlet` / công tắc đèn (bổ sung ngay cho `LOC03` đang có 0 công tắc).
- **Lâm sàng & Vệ sinh:** `LIB-HYGN-004` (thùng rác y tế phân loại), `LIB-HYGN-017` (giá úp bô), `LIB-CLIN-013` (xe tiêm inox), `SpilledFoldersFloor`, `PatientBedsideClutter`, `FamilyCareCluster`, `IVSalineDrip`, `CrutchesAndStools`.

#### Nhóm B — 5 Bộ Kit Micro-Clutter cần tạo mới (Blender 4.5 LTS → Cycles PBR R/B)
Mục tiêu polycount: `150–1.200` tris/asset, gom chung **2 Texture Atlas 2K** (cặp `*_B` và `*_R`), tổng ngân sách thư viện tăng thêm `≤ 15.000` tris:

| Bộ Kit | Danh sách Asset cần dựng | Biến thể B (2005) ↔ R (2012) |
| :--- | :--- | :--- |
| **1. Clinical Micro-Clutter** | Khay thuốc inox + vỉ thuốc dở, khay quả đậu, chai dịch truyền thủy tinh/nhựa, **dây truyền dịch rối (3 biến thể spline)**, bông băng gạc dính povidine, bô vịt & bô dẹt inox | B: chai còn dịch, dây vắt gọn, băng gạc sạch · R: chai cạn/nứt lăn sàn, dây rối rủ xuống giường, gạc ố bẩn |
| **2. Textile & Soft-Clutter** | 3 biến thể chăn/gối nhàu phủ giường, khăn mặt vắt thành giường/ghế, rèm tuột khoen rủ xéo, túi vải/áo khoác người nhà bỏ quên | B: vải sạch, nếp gấp tự nhiên · R: ẩm mốc, xẹp lún, rèm rách gấu, tuột khoen |
| **3. MEP & Cable Clutter** | Dây điện thoại xoắn, dây nguồn đèn bàn/quạt nối tới ổ cắm, ổ cắm chia điện kiểu VN 2005, máng nhựa nẹp dây điện nổi | B: nẹp gọn sát tường, cắm chắc · R: máng bung nắp, dây thõng/rối góc tường & gầm quầy |
| **4. Waste, Carton & Broken Props** | Túi rác y tế vàng/đen (buộc hờ & rách miệng), thùng carton hồ sơ lưu trữ (nguyên & rạch nắp/ẩm mủn), **xe đẩy inox bánh kẹt/khay nghiêng**, cụm rác góc hành lang (giấy vụn, tờ rơi nhàu, lá khô, mảnh vữa vỡ) | B: túi buộc gọn, thùng xếp ngay · R: rác tràn chân tường, thùng mủn sụp góc, xe đẩy dạt xéo góc chết |
| **5. Storytelling Decal & Wetness** | Vết cào móng/xước kim loại quanh cửa & thành giường, vệt thuốc đỏ/trà/dịch khô, vết chân ẩm, **Puddle/Wetness Decal** (Smoothness `0,90–0,95` + Normal gợn nhẹ) | B: vệt mòn nhẹ, sàn ẩm gần khu lau · R: vũng nước đọng phản xạ đèn pin, vết cào sâu, vệt ố nặng |

---

### Trụ cột 3: Blueprint Kể chuyện Bằng Không gian cho 4 Khu vực Trọng điểm

#### 3.1. Phòng bệnh 101 (`LOC03`) — 4 Tiểu truyện đọc bằng mắt trước khi chạm `F101`
- **Giường 1 (Xuất viện bình thường):** Ở B, chăn gấp gọn cuối giường, khay thuốc thu dọn chỉ còn lọ nước muối nhỏ và cốc men ráo nước; sang R, ngăn kéo tủ đầu giường hé `12 cm`, vỏ vỉ thuốc rỗng rơi sát chân tủ.
- **Giường 2 (Chuyển giường gấp — neo thị giác cho `OBS101C`):** Giữ `CTCC_LOC03_WardBedLived` (chăn hất lệch), bổ sung khăn mặt vắt hờ thành đầu giường, chai truyền cạn treo trên cọc với **dây truyền tháo dở rủ xuống**, đôi dép tổ ong xoay lệch hướng ra cửa. Người chơi cảm nhận được sự rời đi vội vã trước khi đọc phiếu chuyển giường.
- **Giường 3 (Dấu vết người nhà trực đêm):** Gầm giường có chiếu cói cuộn dở + bô inox đẩy sâu vào trong; ghế đẩu/ghế nhựa xoay chéo hướng về phía hốc Giường 4; thùng rác đạp chân gần cửa mở hé với băng gạc và giấy vò tràn nhẹ ở lớp R.
- **Hốc Giường 4 (Điểm neo bí ẩn — giữ canon B không có vết bánh xe):** Kéo rèm lửng bất đối xứng; sang R, rèm tuột 2 khoen rủ xéo, quanh ổ cắm số 4 có vệt băng keo bóc dở và vết xước sơn tường ở cao độ đầu giường (`0,82 m`), dưới sàn có viền bụi mốc hình chữ nhật cho thấy từng có một chiếc giường đặt lâu ngày rồi bị kéo đi.
- **MEP & Cửa sổ:** Gắn công tắc đèn + hộp số quạt cạnh cửa `GATE-101`, dây điện nổi từ quạt treo tường; dưới bậu cửa sổ Bắc (lớp R) nâng cấp `WindowFloorDamp` thành **vũng nước đọng phản xạ thật**, kèm mảnh vữa rơi vụn và 1–2 tờ giấy mục ẩm dính chân tường.

#### 3.2. Quầy tiếp tân & Sảnh chính (`LOC02`) — Chiều sâu ca trực & cú twist "Chiếc Ghế Trống"
- **Quầy tiếp tân:** Giữ 100% khoảng trống vùng tương tác trung tâm (`AN01`, `F101`, tầm nhìn Lan). Đẩy mật độ clutter về **2 cánh quầy và phía sau kính**: dây điện thoại bàn xoắn + dây đèn bàn chạy qua lỗ luồn xuống ổ cắm gầm quầy, chồng bìa còng nghiêng, hộp găng + cồn sát khuẩn, thùng rác gầm quầy đầy giấy vò. Khi chuyển sang **R (2012)**, đặt 2–3 thùng carton lưu trữ rạch nắp sát chân tường sau quầy và hồ sơ rơi vãi quanh chân ghế trống của Lan.
- **Sảnh chờ (5 dãy ghế inox):** Phá đội hình 90° cứng ở lớp R bằng cách xoay lệch nhẹ 1 dãy ghế (`5–7°`), đặt 1 cụm "đồ chờ bỏ quên" (túi vải xẹp, tờ rơi nhàu, chai nước nhựa lăn dưới gầm ghế); cạnh bình lọc nước 20L thêm chồng cốc giấy nghiêng và vệt nước rỉ; sát hai góc cửa chính (lớp R) thêm lá khô và giấy vụn gió mưa tấp vào.

#### 3.3. Hành lang (`LOC03` HALL/STAFF & `LOC05`) — Nguyên tắc "Dải Clutter bám tường"
- **Khóa chuẩn thông thủy:** Toàn bộ clutter hành lang chỉ được phép nằm trong **dải rộng `25–40 cm` bám sát chân tường và hốc cột pilaster**, tuyệt đối không gắn `Collider` cho đồ nhỏ → đảm bảo giữ vững `3,00 m` (HALL), `1,80 m` (STAFF) và `2,40 m` (`LOC05`).
- **Điểm nhấn kể chuyện:**
  - 1 xe tiêm/xe đẩy inox hỏng bánh bị đẩy xéo vào góc chết hành lang `STAFF` (trên xe có khay thuốc và hộp băng gạc nghiêng).
  - Túi rác y tế màu vàng buộc hờ cạnh cửa WC Phòng 101.
  - Vệt xước cao su băng ca dọc gờ tường `Phase3` ở cao độ `0,85 m`.
  - Máng dây điện nổi bung nắp ở lớp R, cụm mảnh vữa rơi ngay dưới mảng tường bong, và rác giấy/lá khô tụ ở các góc chết gần cửa `LOC04`.

#### 3.4. Phòng bệnh mở rộng (`P.102`, `P.201–207`, `K-C`)
- Xóa bỏ vòng lặp đặt tọa độ giống hệt nhau trong `VN2005Authenticity.cs` và `InteriorDetails.cs`.
- Gán mỗi phòng 1 Archetype riêng từ Trụ cột 1 (ví dụ: `P.201` vừa dọn, `P.202` quá tải có giường xếp mở dở + màn tuyn buông nửa, `P.203` dột trần ngập nước góc cửa sổ có xô hứng, `P.102` có 1 giường lệch góc và 2 tủ mở hé ở lớp R).

---

### Trụ cột 4: Kiến trúc Kỹ thuật & Ngân sách GPU (Unity 6.3 / URP 17.3)

Baseline 1080p Medium hiện tại là **`gpu50 = 10,45 ms ≤ 14,73 ms`** (`~90,9 FPS`), tức còn **`~4,28 ms` headroom GPU**. Kế hoạch đặt trần tiêu thụ thêm tối đa **`≤ 2,0 ms`** (giữ `gpu50 ≤ 12,5 ms`):

1. **Kiến trúc Script Authoring tách biệt (không làm phình `HospitalAuthoring.Art.cs`):**
   - `Prototype/Assets/CTCC/Editor/HospitalAuthoring.RoomVariation.cs`: Seed xác định theo `roomId`, xử lý micro-jitter, chọn biến thể mesh (vải/rèm/tủ mở) và tính toán chênh lệch trạng thái `B ↔ R`.
   - `Prototype/Assets/CTCC/Editor/HospitalAuthoring.ClutterDressing.cs`: Triển khai `PlaceClutterCluster(...)` cho `LOC02`, `LOC03`, Hành lang và `P.102`, tách bạch `permanent` / `report` (B) / `real` (R).
   - `PropClusterPreset` (`ScriptableObject`): Gom 4–10 micro-prop thành cụm kể chuyện tái sử dụng có hỗ trợ bật/tắt sub-prop theo seed.
2. **Nâng cấp Decal sang URP `DecalProjector`:**
   - Thay dần `PrimitiveType.Quad` trong `HospitalAuthoring.Weathering.cs` tại các khu vực trọng điểm bằng URP `DecalProjector` (bật `Albedo + Normal + Smoothness` cho vũng nước và vết cào để ăn phản xạ đèn pin).
   - Giới hạn ngân sách: `≤ 24` projector/phòng, `Draw Distance = 18–25 m`.
3. **Tối ưu Draw Call, GI & Shadow:**
   - Mọi micro-clutter (`maxExtent < 0,45 m`): `ShadowCastingMode.Off`, `ContributeGI = false` (nhận Dual-GI LightProbe R/B tự động), không gắn `Collider`.
   - Dùng chung **2 Texture Atlas 2K** cho toàn bộ 5 bộ kit mới để tối ưu **SRP Batcher** và **GPU Instancing**.
   - Chạy lại pipeline `ApplyPropLODGroupsAllZones()` trong `HospitalAuthoring.Phase3Upgrade.cs` để gắn `CrossFade LODGroup` (cull clutter nhỏ ở `3,6%` chiều cao màn hình).

---

### Trụ cột 5: Lộ trình Triển khai 4 Phase & Cổng Kiểm chứng QA

| Phase | Thời gian | Hạng mục chính | Đầu ra cụ thể |
| :--- | :--- | :--- | :--- |
| **Phase 1: Quick Wins & Phá đối xứng** | Tuần 1 | Xây `RoomVariation.cs`; phá vòng lặp ở `P.102`, `P.201–207`, `K-C`; đưa ngay prop VN2005/MEP/Realism có sẵn vào `LOC02`, `LOC03`, Hành lang | Tăng ngay mật độ & độ khác biệt phòng mà chưa cần đợi asset mới |
| **Phase 2: Sản xuất 5 Bộ Kit Blender** | Tuần 2–3 | Dựng & bake Cycles PBR (`*_B`/`*_R`) cho 5 bộ kit Nhóm B (~25–30 asset); tách cánh/ngăn kéo tủ đầu giường; thêm 2 biến thể chăn & rèm tuột khoen | Đăng ký mã `LIB-*` chuẩn vào `HospitalPropLibrary` (0 orphan FBX) |
| **Phase 3: Dàn dựng Vignette CH01 & Puddle** | Tuần 3–4 | Xây `ClutterDressing.cs` theo Blueprint Trụ cột 3 cho Phòng 101, Quầy `LOC02`, Sảnh, Hành lang; chuyển vũng nước/vết cào sang URP `DecalProjector` | Hoàn thiện toàn bộ 4 tiểu truyện P.101, quầy/sảnh `LOC02` và dải clutter hành lang |
| **Phase 4: Tối ưu & Cổng QA** | Tuần 4 | Chạy `Phase3` LOD pass, kiểm tra `VerifyHospitalDimensions`, benchmark Windows 1080p, chạy "5-Second Silent Read Test" | Đóng gói nghiệm thu & đồng bộ Core `03/05/06/07` |

#### Tiêu chí nghiệm thu bắt buộc (QA Gates)
1. **KPI Mật độ & Biến thể:**
   - Tối thiểu **12–18 micro-prop / phòng bệnh** (tăng từ mức 3–5 hiện tại).
   - **100% phòng cùng dãy** có Archetype hoặc trạng thái mở tủ/rèm/vải khác nhau.
   - Mỗi không gian trọng điểm CH01 (`LOC02` Sảnh, `LOC02` Quầy, `LOC03` P.101, `LOC03` Hành lang) có tối thiểu **2–3 điểm Physical Delta rõ rệt giữa lớp B và R**.
2. **Bài kiểm tra "5 giây không chữ" (Silent Read Test):**
   - Tắt toàn bộ UI/prompt, đứng ở ngưỡng cửa Phòng 101, cửa Sảnh `LOC02` và đầu Hành lang: trong 5 giây đầu phải đọc ra ngay không khí vội vã/bỏ hoang và sự bất thường tại Giường 2 + hốc Giường 4 mà không cần đọc văn bản.
3. **Cổng Kỹ thuật & Hiệu năng:**
   - `VerifyHospitalDimensions`: **72/72 PASS** (không thu hẹp hành lang hay cản cửa).
   - Module QA: **38/38 PASS**; không kẹt `NavMesh`, không che sightline `Lan` / `AN01` / `F101` / `OBS101A–C`.
   - Benchmark 1080p Medium: **`gpu50 ≤ 14,73 ms`** (mục tiêu lý tưởng `≤ 12,5 ms`).
   - Đồng bộ tài liệu cuối phiên: `python docs/agent/project_docs.py check` và `audit-docs` đều trả về **exit 0**.
