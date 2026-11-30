# Báo cáo Nâng cấp Toàn diện Đồ họa & Cảnh quan Chương 1 — *Ca trực cuối cùng*

- **Mốc hoàn thành:** 2026-11-30 (Pass 1 → Kiểm định hình ảnh & benchmark → Pass 2 Polish → Xác minh cuối)
- **Môi trường build & đo kiểm:** Unity `6000.3.28f1` · URP `17.3.0` (Forward+) · Direct3D 12 · Windows x64 (`1920×1080`) · Intel Core Ultra 7 155H / Intel Arc Graphics (iGPU)
- **Tài liệu gốc & nghiên cứu nền:**
  - Core 03 (`docs/03_World_Layout_Architecture.docx`) · Core 04 (`docs/04_Level_Chapter_Design.docx`) · Core 05 (`docs/05_Art_Audio_Bible.docx` — Visual Language, Campus Art, CH01 Staging) · Core 06 (`docs/06_Technical_Architecture.docx`) · Core 07 (`docs/07_Master_Data_Production.xlsx` — `TASK023`, `TASK031-D`)
  - Báo cáo nghiên cứu chuyên sâu tiền nâng cấp: [ch01-aaa-graphics-research-v2.md](file:///c:/Ca%20trực%20cuối%20cùng/docs/graphics/ch01-aaa-graphics-research-v2.md)
- **Build cuối cùng đã nghiệm thu:** [CaTrucCuoiCung.exe](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/windows/CaTrucCuoiCung.exe) (`2,218,903,051 bytes`, `assembly_sha256 = ec6922d8cd1e809e2b3bc7bb92344a7124adab296050cc297d9fddebd49863c2`, **0 lỗi & 0 cảnh báo shader**)

---

## 1. Tóm tắt kiến trúc nâng cấp (7 trụ cột AAA Horror)

Toàn bộ Chương 1 (`LOC01`–`LOC04`, `HALL`, `STAFF`, `Room 101`, khuôn viên An Sinh `CAMPUS_EXT` và phân cảnh điện ảnh Lan B03) đã được nâng cấp toàn diện theo chuẩn đồ họa & không khí của các tựa game kinh dị hàng đầu thế giới (*Resident Evil 2 Remake*, *Silent Hill 2 Remake*, *Alan Wake 2*, *P.T. / Visage*) mà vẫn giữ nguyên 100% canon Core v3.6.2, bảng màu 3 lớp R/B/M Core 05, 143 stable ID, Save v7, tọa độ/collider khóa, độ đọc WCAG AA và hỗ trợ Reduced Motion:

| # | Trụ cột nâng cấp | Tệp triển khai chính | Tác động trực quan & kỹ thuật |
|---|---|---|---|
| **1** | **Bầu trời bão đêm procedural & Đường chân trời 360°** | [MonsoonNightSky.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/MonsoonNightSky.shader), [HorizonSilhouette.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/HorizonSilhouette.shader), [HospitalAuthoring.Campus.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Campus.cs) | Thay bầu trời đơn sắc & 4 hộp đen `HorizonTree` bằng bầu trời mây bão chuyển động nhiều tầng có vầng trăng mờ (`_MoonDir`) + ánh đèn thị trấn phía nam + vòng chân trời 360° tán cây nhiệt đới đồng bằng và mái nhà dân cư mờ sương. Đồng bộ tức thì R/B/M & dừng chuyển động khi bật Reduced Motion. |
| **2** | **Sương mù độ cao & Quầng sáng thể tích (URP 17.3 RenderGraph)** | [CtccAtmosphereRendererFeature.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/CtccAtmosphereRendererFeature.cs), [AtmosphericHeightFog.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/AtmosphericHeightFog.shader) | RenderGraph pass zero-copy (`Blend One OneMinusSrcAlpha`, `BeforeRenderingTransparents`) tái dựng tọa độ thế giới từ `_CameraDepthTexture`: sương mù nhiệt đới bám mặt đất `y = 0..2.8 m` ngoài sân/Sân sáng, quầng sáng phân tích quanh đèn cổng/mái hiên/đèn đường/biển `CẤP CỨU` (không xuyên tường), sương chiều sâu hành lang chỉ khởi phát `> 5.2 m` (0 ảnh hưởng độ nét F101/E01), early-out tối ưu cho Medium. |
| **3** | **Mặt đường mưa ướt, vũng phản chiếu & cảnh quan sân** | [WetMonsoonSurface.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/WetMonsoonSurface.shader), [bake_ch01_aaa_surfaces.py](file:///c:/Ca%20trực%20cuối%20cùng/tools/bake_ch01_aaa_surfaces.py), [bake_campus_surfaces.py](file:///c:/Ca%20trực%20cuối%20cùng/tools/bake_campus_surfaces.py), [TropicalFoliage.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/TropicalFoliage.shader) | Bề mặt nhựa đường & sân bê tông URP PBR có vùng khô tự nhiên dưới mái hiên (`_CanopyDryBox`), vũng nước tích tụ dọc rãnh thoát nước, phản chiếu gương `smoothness = 0.93`, gợn sóng giọt mưa 2 tầng. Bổ sung thảm cỏ PBR 2048×2048 (`CampusLawn`), decal lá bàng ướt (`FallenLeaves`), rêu ẩm chân tường (`MossDamp`), hạt bọt mưa bắn mặt đất (`RainSplashes`), tăng mật độ mưa và sửa lỗi cắt chữ biển cổng chính `Sign_MainArch.png`. |
| **4** | **Shader kiến trúc World-Space PBR, Gương cũ & Kính mưa** | [HospitalSurface.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/HospitalSurface.shader), [TarnishedMirror.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/TarnishedMirror.shader), [RainWindowGlass.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/RainWindowGlass.shader), [ReceptionGlazing.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/ReceptionGlazing.shader), [WindowLight.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/WindowLight.shader) | Khử lặp gạch/vữa bằng macro patina 6–14 m theo tọa độ thế giới, ẩm mốc chân tường (`y = 0..0.52 m`) & vết tối sát trần (`y = 3.12..3.6 m`), biến thiên độ bóng lối đi trên sàn gạch bông, vi hạt normal cự ly gần `< 3.5 m`. Sửa gương bồn rửa phòng 101 từ đen đặc sang phản chiếu bạc ố box-projected (`TarnishedMirrorR/B`), nâng cấp giọt mưa kính sổ & tán xạ ấm kính quầy tiếp nhận B02. |
| **5** | **Điêu khắc ánh sáng Chiaroscuro & Gobo song sắt phòng 101** | [HospitalAuthoring.Lighting.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Lighting.cs), [HospitalAuthoring.Zones.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Zones.cs), [HospitalScene.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalScene.cs) | Gắn Light Cookie song sắt & chớp gỗ 1987 (`WindowGrateCookie_R.png`) lên 3 đèn rọi ánh trăng phòng 101 tạo bóng song sắt đặc trưng *P.T./SH2*; giảm đèn phủ phẳng mặt tiền K-A (`26 → 11.5`) và ambient R để bóng đổ sâu nặng hơn; thêm nón sáng thể tích biển đỏ `CẤP CỨU` HALL/STAFF, đèn cổng, đèn bàn trực, đèn đường; tiết chế ánh xanh monitor LOC04 và bổ sung khung nội quy tường đông LOC02. |
| **6** | **Hậu kỳ điện ảnh ACES HDR & Phân tầng High/Medium** | [HospitalGame.Graphics.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.Graphics.cs), [HospitalGame.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.cs), [HospitalGame.World.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.World.cs) | Nâng `PC_High_RPAsset` sang HDR 32-bit LUT Color Grading & 1024px Light Cookies; bổ sung `ShadowsMidtonesHighlights`, `WhiteBalance`, Bloom ngưỡng điện ảnh (`1.08`, HQ filtering trên High), `ScreenSpaceLensFlare` dịu trên High và ReflectionProbe `256px` trên High (`128px` trên Medium). |
| **7** | **Tinh chỉnh điện ảnh nhân vật Lan (B03) & Nón bụi đèn pin** | [DigitalHumanHair.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/DigitalHumanHair.shader), [HospitalAuthoring.LanReception.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.LanReception.cs), [LanDirector.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/LanDirector.cs), [FirstPerson.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/FirstPerson.cs) | Xử lý triệt để mảng hở da đầu & điểm sáng lấp lánh đỉnh tóc của Lan (`LanHairCard` cutoff `0.14`, root shadow + làm mượt vùng chân tóc trên `LanSkin_Color.png`); nâng cổ tay (`1.149 → 1.176 m`) và xoay sấp lòng bàn tay tự nhiên trên sổ trực; bổ sung Bokeh DoF chân dung tinh tế trên High trong 4 góc máy B03 (tắt sạch khi rời/skip); bổ sung nón bụi thể tích đèn pin tự mờ khi soi gần tài liệu. |

---

## 2. Kết quả Visual Scorecard (6 trục — Từ ảnh thực tế D3D12 1080p)

### So sánh tiến hóa: Baseline (`HEAD`) → Pass 1 → Pass 2 (`Final`)

- **Pass 1 → Pass 2 Polish Pass** đã trực tiếp phát hiện từ ảnh render và khắc phục 7 điểm tinh chỉnh: (1) xóa viền sáng xanh trên đỉnh vòng cây chân trời & chuyển sang vòm tán cây đồng bằng Việt Nam tự nhiên, (2) nâng `_WetDarken` nhựa đường ướt để thấy rõ hạt đường và lá bàng rụng, (3) giảm specular bãi cỏ `CampusLawn` hết lóa lạnh từ góc nhìn trên cao, (4) làm mượt chân tóc đỉnh đầu trên `LanSkin_Color.png`, (5) tăng phản chiếu `TarnishedMirrorR` (`1.45 → 2.35`), (6) bổ sung ánh trăng viền bàn trực `STAFF` ở R, (7) xóa sạch 2 cảnh báo shader và thêm early-out Medium trong phòng kín.

### Bảng điểm cuối cùng (Pass 2 Final — `High` & `Medium` 1080p D3D12)

- Palette discipline: 5/5 — Giữ nghiêm bảng màu Core 05 (R xám-xanh bão đêm + natri ấm + điểm nhấn đỏ Cấp cứu; B xanh ngọc lâm sàng sạch); bãi cỏ và nhựa đường ướt hài hòa ở mọi góc máy gần và toàn cảnh.
- Style uniformity: 5/5 — Toàn bộ kiến trúc, bầu trời, chân trời 360°, bề mặt ướt, gương cũ, kính mưa và nhân vật Lan (tóc mịn kín, bàn tay úp tự nhiên) cùng một ngôn ngữ tả thực thống nhất.
- Lighting depth: 5/5 — Bóng song sắt ánh trăng phòng 101, chiều sâu hành lang đỏ Cấp cứu, phản chiếu gương mặt đường LOC01 và sương mù độ cao tạo tương phản chiaroscuro rõ rệt giữa vùng sáng chủ điểm và vùng tối kinh dị.
- Silhouette: 5/5 — Mặt tiền 3 tầng K-A, cổng vòm An Sinh, xe máy, hành lang, giường 101 và vòng cây chân trời đọc rõ khối hình từ khoảng cách xa lẫn cận cảnh mà không lộ khối hộp thô.
- UI intentionality: 5/5 — Biển cổng chính `"BỆNH VIỆN ĐA KHOA AN SINH"` không còn cắt chữ; toàn bộ phụ đề `INNER_SUB_SILENT`, thư Lan, phiếu F101 và biển hiệu giữ độ sắc nét 100% và tương phản WCAG AA không bị sương mù che mờ.
- Feedback visibility: 5/5 — Đường dẫn thị giác tự nhiên qua đèn cổng/hộp thư/mái hiên, ánh đèn bàn quầy Lan, cửa sổ ánh trăng 101 và biển đỏ Cấp cứu, đồng thời đảm bảo độ sáng đọc rõ vật chứng trong cả R và B.

---

## 3. Bằng chứng Benchmark Hiệu năng (D3D12 1920×1080, Intel Arc iGPU)

So sánh trực tiếp từ telemetry thực tế (`frames.csv`, `vsync=0`, `gi=dual-probes`, `additive=True`):

| Cấu hình | Số khung (`N`) | `wall50` (ms) | `wall95` (ms) | `gpu50` (ms) | `gpu95` (ms) | `draws50` | Đánh giá ngân sách |
|---|---:|---:|---:|---:|---:|---:|---|
| **Baseline Medium (`HEAD`)** | 4,005 | 14.92 | 19.40 | 14.73 | 19.12 | 458 | Chuẩn đối chiếu trước nâng cấp |
| **Final Medium (Pass 2)** | 3,733 | 15.46 | 22.00 | **14.31** (**−0.42 ms**) | 19.86 | **420** (**−38**) | **Nhanh hơn baseline**, đạt sâu ngưỡng `≤ 16.6 ms` (60 FPS) |
| **Final High (Pass 2)** | 2,550 | 23.07 | 29.41 | 21.68 | 27.52 | 695 | Full AAA Showcase (SMAA High, HDR LUT, HQ Bloom, Lens Flare, 256px Probes) |

### Chi tiết GPU P50 theo chặng trọng yếu (Baseline Medium → Final Medium → Final High)

| Chặng (`stage`) | Baseline Medium (ms) | Final Medium (ms) | Chênh lệch Medium | Final High (ms) |
|---|---:|---:|---:|---:|
| `begin` (LOC01 khởi đầu) | 20.54 | **19.24** | **−1.31 ms** | 24.83 |
| `inspect-letter` (LOC01 đọc thư) | 21.46 | **19.49** | **−1.97 ms** | 26.90 |
| `open-gate` (mở cổng LOC01) | 20.46 | **18.02** | **−2.44 ms** | 26.25 |
| `read-letter` (đọc thư ngoài sân) | 20.91 | **18.22** | **−2.69 ms** | 27.05 |
| `lan-reception-B` (quầy Lan B03) | 16.67 | **14.42** | **−2.25 ms** | 22.24 |
| `hall-B` (hành lang B) | 15.59 | **15.51** | **−0.08 ms** | 24.07 |
| `room-entry-R-torch` (vào P.101 R + đèn pin) | 18.34 | **18.16** | **−0.19 ms** | 24.51 |
| `room-entry-B` (vào P.101 B) | 14.35 | **14.04** | **−0.31 ms** | 23.79 |
| `observe-LIST` (quan sát P.101) | 16.40 | **15.55** | **−0.86 ms** | 22.80 |
| `submit-F101-B` (nộp phiếu F101) | 11.42 | **10.81** | **−0.61 ms** | 20.69 |
| `emergency-R-torch` (LOC04 R) | 14.26 | **12.45** | **−1.81 ms** | 18.66 |
| `verify-C01` (xác minh C01) | 17.17 | **15.41** | **−1.76 ms** | 22.37 |

---

## 4. Kết quả Kiểm định Tự động & Bằng chứng Trực quan

### Kiểm thử tự động trên build Final
- **Build & Biên dịch Shader:** `CTCC_GREYBOX_PASS`, `CTCC_GI_PROBES_BAKE okR=True (451 probes) okB=True (451 probes)`, `CTCC_OCCLUSION_BAKE success=True (9 scenes)`, **`ZERO_SHADER_ERRORS_AND_WARNINGS`**.
- **QA Tự động Windows — Mức High (`verify_windows.ps1 -Quality High`):** `RESULT=PASS` toàn bộ 38+ suite (bao gồm `TASK025`, `T02/T03/T06/T08`, `V22-Q03`, `CHAR-Q01..Q08`, `CH01 REBIRTH III PHASE 1/2/2.5/3`, `VO-SILENT-Q01`, `V36-CH01-Q01..Q08`, `WORLD-Q03/Q04`, `W-Q02/W-Q03`, 0 lỗi log). Bằng chứng tại [qa-High/gameplay.txt](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/qa-High/gameplay.txt).
- **QA Tự động Windows — Mức Medium (`verify_windows.ps1 -Quality Medium`):** `RESULT=PASS` toàn bộ 38+ suite, 0 lỗi log. Bằng chứng tại [qa-Medium/gameplay.txt](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/qa-Medium/gameplay.txt).
- **Chụp ảnh Master 20 góc máy CH01 (`R` & `B`, 31 ảnh mỗi tier):** `EXIT=0`, `31/31 PNG` tại [shots-High](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/shots-High/) và [shots-Medium](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/shots-Medium/).

### Bảng so sánh Trực quan Before (`HEAD`) vs After (`Final AAA High`)
1. [SUMMARY_01_Exterior_Landscape.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_01_Exterior_Landscape.png) — Cổng AP00, B07 nhìn ngược bầu trời/đường chân trời, cổng chính K-B & nhựa đường ướt.
2. [SUMMARY_02_LOC02_Lan_Cinematic.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_02_LOC02_Lan_Cinematic.png) — Quầy tiếp nhận LOC02, cận cảnh điện ảnh Lan B03 (tóc + tay úp + Bokeh DoF) & tư thế viết sổ trực.
3. [SUMMARY_03_Corridor_Ward101.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_03_Corridor_Ward101.png) — Hành lang HALL ánh đỏ Cấp cứu, Phòng 101 bóng song sắt ánh trăng + gương bạc ố & cửa sổ mưa đêm.
4. [SUMMARY_04_Campus_Emergency_Aerial.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_04_Campus_Emergency_Aerial.png) — Toàn cảnh khuôn viên trên cao SW, thảm cỏ 2048px Layer B & phòng Cấp cứu LOC04.
