# Hồ sơ Kỹ thuật Nâng cấp Đồ họa AAA Horror P1 (#4–#7) & P2 (#8–#10) (`DEC-WORLD-20` · `TASK030-Y`)

> [!IMPORTANT]
> Tài liệu báo cáo kỹ thuật & nghiệm thu Tầng 3 (`docs/graphics/`). Nguồn chân lý duy nhất (Single Source of Truth) nằm tại [Core 03](../Core/03_World_Architecture_Bible.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx). Tài liệu này **không viết lại canon, bảng thoại hay walkthrough**; mọi đường dẫn dưới đây chỉ trỏ đến hiện vật kỹ thuật đã lưu trong repository.

## 1. Định danh Bản dựng & Phạm vi Thực thi

- **Quyết định / Backlog:** `DEC-WORLD-20` · `TASK030-Y` (`WORLD-AAA-P1P2-A01`, `WORLD-AAA-P1P2-Q01`–`Q05`).
- **Động cơ & Đồ họa:** Unity `6000.3.28f1` (URP 17, D3D11/D3D12) · Blender `4.5.10 LTS` (Cycles PBR).
- **Bản dựng Windows x64 kiểm chứng:** `win64-d6db75ee863f` (`CaTrucCuoiCung.exe` `fbd073ca59c4`, `Assembly-CSharp.dll` `d6db75ee863f`, 9 scene additive, `1.723/1.723` bề mặt Dual GI, `39` room reflection probe, `16+16` bản đồ ánh sáng B↔R).
- **Bảo toàn tuyệt đối:** `143/143` thoại (`DEC-VO-01`, `validate_runtime_canon.py --profile m2` 0 lỗi), Save Schema v7, cổng `G01–G08`, `0` xâm lấn hốc Giường 4 lớp B (`DEC-V361-CH01-01`), `12/12` kết cấu xây dựng, `8/8` bản sắc VN 2005, `72/72` kích thước hành lang/cửa `TCVN`, và `0` chú thích hiệu ứng rò lên HUD.

---

## 2. Tổng hợp Nâng cấp Kỹ thuật theo 7 Hạng mục P1–P2

### P1-4 · Mở rộng Kit Hình học & Nâng cấp Đạo cụ Cận cảnh `< 3k` tris
- Bổ sung 4 mô-đun kiến trúc cận cảnh có bản lề, khe cửa, van ống, mặt bích, đầu vít và cửa chớp vào `CTCC_ARCH_AAADetails` (tăng lên **14 phần**, 2048² B↔R): `WallTechBoxAssembly`, `PipeValveManifold`, `WallHandrailEndKit`, `FacadeShutterAndEaveDetail`, lắp đặt xuyên suốt `LOC01`, `LOC02`, `HALL`, `STAFF`, `P.101`, `P.102`, `LOC04`, `KA-102W`, `KA-103W`, `KA-108E1`, `LOC09`.
- Nâng cấp 29+ đạo cụ/cấu kiện cận cảnh vượt ngưỡng hình học chi tiết (tổng thư viện tăng từ `361` mục / `2.225.592` tris lên **`365` mục / `2.390.043` tris**, trung bình **`6.548,1` tris/mục**, `0` mục `< 1k` tris; nhóm `< 3k` giảm từ `151` xuống `125` mục đã tính cả 3 mảnh dây leo/rêu nhỏ). Ví dụ: `MorgueColdBank` `28.206` tris, `CourtyardFenceBay` `14.442` tris, `HospitalWheelchair` `13.156` tris, `CourtyardTree_A` `12.835` tris, `TerrazzoBench` `6.112` tris, `CeilingFan` `6.076` tris, `ThermosAndMug` `4.648` tris, `HoneycombSlippers` `4.376` tris, `WallOutlet` `3.756` tris.

### P1-5 · Làm lại Foliage Nhiệt đới, Dây leo, Rêu & Chiều sâu Mặt đứng
- Tạo `tools/bake_foliage_atlas.py` sinh **15 bản đồ PBR thực vật gốc** (100% thủ tục, tuân thủ `AR03`): `TropicalLeaf` (cây bàng 2×2), `TropicalShrub` (cây ráy), `TropicalVine` (dây leo rủ), `TropicalMoss` (rêu nhung 1024²), `TropicalPalm` (cau cảnh + dương xỉ 2048²).
- Dựng mới và nâng cấp **6 FBX thực vật** trong `build_vegetation.py`: nâng cấp `CTCC_ENV_CourtyardTree_A/B` (rễ bạnh, 3 tầng cành, 3 mặt tán đan chéo + dây leo bám thân) và thêm 4 prefab thư viện mới `LIB-EXT-053` (`ArecaPalmCluster`), `LIB-EXT-054` (`FacadeVineDrape`), `LIB-EXT-055` (`WallMossClump`), `LIB-EXT-056` (`TropicalFernClump`).
- Nâng cấp `TropicalFoliage.shader` (tangent-space normal, mask AO/SSS/Smoothness, xuyên sáng lá backlit, giọt mưa phản chiếu, đung đưa gió hai tần số tuân thủ `_CTCCReduceWeatherMotion`) và ánh sáng viền trăng raking nhấn chiều sâu mặt đứng Nam K-A.

### P1-6 · Chống Lặp Bề mặt, Hero Story Moments & Lấp Phòng Trống
- Nâng cấp `HospitalSurfacePass.hlsl` với lấy mẫu ngẫu nhiên 2-tap `SampleStochasticSurface` (dùng `SAMPLE_TEXTURE2D_GRAD` không lộ đường nối mip) khử lặp trên toàn bộ tường vôi/trần (`_TileCells <= 0`) và biến thiên mẻ gạch vá (~7,5%) cho sàn gạch (`_TileCells > 0`).
- Nâng cấp `HospitalPropPBRPass.hlsl` & `CloseUpHeroPBRPass.hlsl` thêm biến thiên tông màu và độ mòn độ bóng theo tọa độ world-pivot mỗi vật thể (bỏ qua giấy tờ hồ sơ và phát sáng).
- Tạo `HospitalAuthoring.HeroStoryMoments.cs` (0 collider mới, 0 DecalProjector vượt ngân sách `<= 84`/phòng, 0 xâm lấn Giường 4 lớp B) dựng **10 cụm kể chuyện trọng điểm** cho `P.102`, `LOC02`, `LOC01`, `HALL`, `STAFF`, `P.101`, `LOC04`, `LOC09`, `KA-103W` và `KA-108E1`.

### P1-7 · GI 4 Lượt, Quang học Đèn pin Chống Cháy Trắng, Volumetric & Ánh sáng theo Beat
- Tái cân bằng `FirstPerson.cs` (bảo toàn 100% hợp đồng `TorchSurfaceGain` của QA): thêm cookie quầng spill lõm tâm (`BuildFlashlightSpillCookie` cho `torchFlood`), điều chỉnh `torch` (`10,4`), `torchFlood` (`5,6`), `torchSpill` (`0,38`), `torchBounceProxy` (`1,85`) khử hoàn toàn chồng đỉnh trắng.
- Nâng cấp `HospitalFinish.hlsl` (`IndirectFinish` bảo toàn chiều sâu bóng gầm nội thất khỏi bết xám và phân cực bounce sàn/trần; `SoftenHotspot` nâng bờ nén filmic chống cháy trắng tuyệt đối) và `SurfaceGI.lighting` (`maxBounces = 4`, `indirectSampleCount = 96`, `aoMaxDistance = 0.65m`, `indirectScale = 1.24`).
- Thêm biến thiên ánh sáng/thể tích theo beat (`_CtccBeatLightWarmth`, `_CtccBeatVolumetricScale`, `_CtccBeatShadowDepth`) trong `HorrorExperienceDirector.cs` và `AtmosphericHeightFog.shader` (tự động đưa về `0` khi chụp QA tĩnh).

### P2-8 · Hero Prop Điêu khắc, Vật liệu Scan-Grade, Mô phỏng Vải/Da & Chuyển động Có Trọng lượng
- Viết lại `_k_inox_brushed` (vân inox 304 chải ngang dị hướng mịn, loại bỏ hoàn toàn hạt búa nhiễu) và `_k_clinic_teal_vinyl` (vân da vinyl pebbled Voronoi + nếp gập) trong `campus_v2_lib.py`, kết hợp điêu khắc lại `MorgueColdBank` (`28.206` tris — chốt cam, bản lề bu-lông, gioăng kép, ống đồng, van khóa, đồng hồ áp suất), `HospitalWheelchair`, `ExamCouch` và `PrivacyScreen`.
- Chạy `tools/bake_scan_hero_materials.py` nâng cấp **15 bản đồ PBR 2048²** (`Steel`, `Cotton`, `CottonOld`, `MattressB`, `MattressR`), thêm lớp ánh trượt da/vinyl grazing trong `HospitalPropPBRPass.hlsl`.
- Bổ sung mô phỏng vải GPU thời gian thực trên `HospitalCurtain.shader` và `HospitalTulle.shader` (khóa cứng thanh ray nhôm + khoen đồng, phần thân vải lay theo gió và dạt nhẹ khi vai người chơi đi sát qua, tắt sạch khi `ReducedMotion` bật) và động lực học có trọng lượng/quán tính trên `Ch01PedalBin.cs`, `InteractableRig.cs`, `EnvironmentMotion.cs`.

### P2-9 & P2-10 · Visual Target Pack, Rubric 14 Phòng & Cổng Con Người
- Khóa bộ 5 mốc tham chiếu AAA Horror (`VT-01`–`VT-05`, tuân thủ `AR03`) và rubric nghiệm thu 5 trục cho 14 không gian trọng điểm tại [aaa-visual-target-and-room-rubric.md](aaa-visual-target-and-room-rubric.md).
- Xây dựng công cụ đo định lượng khách quan `tools/score_visual_rubric.py` xuất [aaa-world20-rubric-scores.json](aaa-world20-rubric-scores.json) và 3 bảng ảnh 1080p High, đồng thời mở phiếu cổng ký duyệt thực tế cho Đạo diễn Mỹ thuật (`TASK030-Y-AD`: `0/1 PENDING`) và bổ sung câu hỏi thẩm mỹ/độ rõ đèn pin vào `TASK010` (`0/6 PENDING`) tại [human-gates-and-errata.md](../operations/human-gates-and-errata.md).

---

## 3. Bằng chứng Kiểm chứng Build Windows x64 (`win64-d6db75ee863f`)

### 3.1. Kết quả Các Bài QA Tự động & Kiểm toàn vẹn
| Hạng mục kiểm chứng | Công cụ / Bài thử | Kết quả thực tế |
| --- | --- | --- |
| Canon & Thoại `DEC-VO-01` | `validate_runtime_canon.py --profile m2` | **PASS** (`0` lỗi, `143/143` thoại) |
| Thư viện Prefab & Truy vết FBX | `hospital_library_tool.py validate` | **PASS** (`365/365` Prefab & đo đạc, `14/14` Preset, `379/379` thumb 3D, `240/240` FBX `0` orphan) |
| Kết cấu, Bản sắc VN 2005 & Alcove | Unity `RebuildDressingLayout` + `BakeDressing` | **PASS** (`12/12` Arch, `8/8` VN2005, `Bed 4 intrusions=0`, `42/42` buồng `>=12`, `P.102 1.20m` PASS) |
| Dual GI 4 lượt & Floor Contacts | `verify_surface_gi.py` + `verify_hospital_finish.py` | **PASS** (`1.723/1.723` bề mặt, `16+16` map, `39` probe, `AnSinhFloorContacts` 4096×2048 BC5 + `AnSinhFinish` 1024² BC7) |
| Gameplay & Trợ năng M2 | `CaTrucCuoiCung.exe -ctcc-qa-probe m2-slice` | **PASS** (`55` ảnh, `TASK007/008/009-C`, `CHAR-Q05/06/08`, `G01–G08`, Save v7, `TorchSurfaceGain`) |
| Dressing / Relief / MainBlock / GI | `dressing` (30) · `material-relief` (24) · `mainblock-aaa` (20) · `surface-gi` (19) | **4/4 PASS** (`93` ảnh 1080p High, `19/19` họ decal, `5/5` chu kỳ B↔R, `0` pixel magenta) |
| Chống cháy trắng đèn pin | `score_visual_rubric.py` trên `48` ảnh đại diện 14 phòng | **PASS TUYỆT ĐỐI (`Max over249 = 0,000%`, `over234 = 0,000%` trên 48/48 ảnh)** |

### 3.2. Điểm Proxy Tự động theo Rubric 14 Phòng & Trạng thái Cổng Con Người
- **Điểm Proxy trung bình toàn viện (tự động):** **`4,20 / 5,0`** (`9/14` phòng đạt ngưỡng proxy máy; cao nhất: `LOC09` **`4,80`**, `KA-102W` **`4,58`**, `LOC02` **`4,53`**, `KA-101W` **`4,39`**, `KA-103W` **`4,35`**, `P.101` **`4,26`**).
- **Giải trình minh bạch 5 phòng chưa đạt ngưỡng proxy máy:**
  - `ALCOVE` (`4,03`, `Density=3,46`): Hốc Giường 4 lớp B **bắt buộc trống theo canon (`DEC-V361-CH01-01`, `0` xâm lấn)** nên mật độ cạnh thấp có chủ đích.
  - `LOC04` (`4,22`, `Min=4,13`, `Readability=4,47`): thiếu `0,03` so với mốc `4,50` của phòng manh mối do góc chụp `kakd-link-R` quay cửa nối không bật đèn.
  - `LOC01` (`3,60`), `STAFF` (`3,76`), `HALL` (`3,91`): bị kéo giảm điểm bởi các góc chụp cố định tắt đèn pin ở lớp R mất điện (`ext-window-R`, `staff-R`, `hall-R-ambient` với `meanLuma 4–7`).
- **Trạng thái Cổng Con Người (Trung thực 100%):**
  - **Đạo diễn Mỹ thuật (`TASK030-Y-AD`):** **CHỜ KÝ DUYỆT CON NGƯỜI (`0/1 PENDING`)**.
  - **Playtest người mới (`TASK010`):** **CHỜ KÝ DUYỆT CON NGƯỜI (`0/6 PENDING`)**.

### 3.3. Bảng Ảnh Đối chiếu 1920×1080 High (`win64-d6db75ee863f`)
- **Kiến trúc, Foliage 3D, Dây leo, Rêu & Chiều sâu Mặt đứng:** [world20-architecture-foliage.jpg](world20-architecture-foliage.jpg)
- **Chống lặp, Hero Story Moments & Lấp phòng trống:** [world20-interiors-stories.jpg](world20-interiors-stories.jpg)
- **GI 4 lượt, Đèn pin không cháy trắng, Inox chải & Vải/Da:** [world20-lighting-materials.jpg](world20-lighting-materials.jpg)
- **Dữ liệu JSON đầy đủ 14 phòng / 48 góc chụp:** [aaa-world20-rubric-scores.json](aaa-world20-rubric-scores.json)
