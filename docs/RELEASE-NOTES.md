# THE LAST NIGHT SHIFT · Core v3.6.2 · Campus V2.0 + AN01 v3.0 + CH01 AAA Horror Overhaul (`DEC-WORLD-02` / `DEC-V37-AN01-03` / `DEC-V38-CH01-AAA-01`)

02/12/2026 · Baseline: Core v3.6.2 (26/11/2026) · Đồng bộ mặt bằng Campus V2.0 (`5067c303b457`), Cutscene `AN01` v3.0 (`DEC-V37-AN01-03`) và gói nâng cấp toàn diện chuẩn đồ họa, âm thanh 48 kHz, chi tiết vật thể, cảnh quan & tương tác xúc giác Chương 1 (`DEC-V38-CH01-AAA-01`, build Windows x64 D3D12 `8e6def75d97f`).

## Tương tác cơ học Chương 1 (DEC-CH01-PROP-01)

- Cửa Phòng 101 và STAFF, ba ngăn kéo, rèm giường 4 và ghế STAFF nhận thao tác bấm hoặc giữ kéo theo điểm cầm. Cửa, ngăn và ghế dừng khi vướng. Âm ma sát theo tốc độ thực và dừng khi tay đứng. Vị trí đã đạt được ghi bằng Save v7.
- Core 04 B07 dùng cổng chốt theo DEC-V37-AN01-03. Lượt thử cổng có độ rơ 4,5 phần trăm hành trình. Buông sớm trả về chốt. Đạt ngưỡng kích hoạt T09 một lần. Cổng về chốt và WR05 bảo vệ hướng ra tới G08.
- Điều chỉnh khoảng hở bản lề hai cửa gỗ ở LOC03. Thêm Research R58–R62 và QA CH01-PROP-Q01 đến Q04 trong Core 07. Kỳ vọng AN01-Q02 khớp trạng thái cổng đóng và chốt.
- Build Windows x64 `2fbf14afecd9`. Module QA PASS. Player Input cơ học PASS. TASK010 và TASK026–028 vẫn mở.

## Phạm vi đợt nâng cấp (`DEC-V38-CH01-AAA-01` — Đại tu 5 Trụ cột Kinh dị AAA Chương 1: Ánh sáng/Contact Shadows, Âm thanh 48 kHz, Chi tiết Vật thể, Cảnh quan & 7 Thiết bị Tương tác Xúc giác)

- **Core 05 (`05_Art_Audio_Bible.docx`):** Đăng ký trọn bộ nâng cấp 5 trụ cột cho Chương 1 (sạch tuyệt đối `AR03`, giữ 0 VO mới theo `DEC-VO-01`):
  - *Ánh sáng & Shader URP 17.3:* tích hợp Screen-Space Contact Shadows zero-copy (6-tap High / 4-tap Medium) & nón bụi Mie đèn pin kẹp độ sâu trong `AtmosphericHeightFog.shader`, sửa đúng dấu `moonDir` khớp `MonsoonNightSky.shader`, khử sương mù đôi (`fogDensity = 0.0022`, `CourtyardMist alpha = 0.042`), bật bóng đổ mềm trên đèn bàn lễ tân/STAFF/pha xe máy, nâng cấp đèn pin halogen hai nón đồng trục (`torch` ≤ 16,4f + `torchFlood` + `torchSpill` + cookie 256²), đồng bộ chớp giông phi-nhấp-nháy & tiếng sấm trễ (tắt ở Layer B/`ReducedMotion`), nâng độ ẩm Fresnel trên `HospitalSurface.shader` & `WetMonsoonSurface.shader`.
  - *Chi tiết Vật thể & Cảnh quan:* viết mới shader vải rèm bệnh viện hai mặt `CTCC/HospitalCurtain` (`ForwardLit` + `ShadowCaster` + `DepthOnly` + `DepthNormals` chống lọt bóng nền, micro-weave `fwidth` `_WeaveScale = 320`, Charlie sheen & backlit translucency); lắp mương song chắn rác gang đúc khe cổng `CH01_GateDrainGrate`, 10 DBuffer decal phong hóa (`CH01_WetEntryTracks`, `CH01_RustBracketDrip`, `CH01_CeilingLeakStain`), **8 biển hiệu cửa hiệu phố tỉnh hư cấu** (`Sign_Shop_1..8.png`, xóa lặp clone dãy phố Nam kèm giật cấp cao độ mái) và mưa đêm hạt mềm mảnh dày hơn.
  - *Âm thanh Kinh dị 48 kHz:* nâng cấp **21 WAV legacy lên 48 kHz** & tổng hợp mới **44 WAV 48 kHz** (`tools/bake_ch01_aaa_audio.py`, peak ≤ −3,6 dBTP): 6 bề mặt × 4 biến thể bước chân round-robin + 3 lớp sột soạt áo vải, `AudioReverbZone` riêng cho `LOC02 Reception`, 3 nguồn mưa gõ cửa kính trong nhà, foley kéo cửa/ngăn kéo liên tục theo vận tốc, 8 SFX tương tác cơ học, 3 tiếng rên kết cấu ban đêm Layer R và 2 biến thể sấm rền.
- **Core 06 (`06_Technical_Design_Document.docx`):** Chốt hợp đồng kỹ thuật cho `CtccAtmosphereRendererFeature` (Contact Shadows + Mie torch), `FirstPerson` (đèn pin 2 nón + giật lùi tránh xuyên tường + vá góc `torchPivot` khi bật ngoài `Update`), `EnvironmentalAudio` (16 voice, nhiễu xạ đa tia qua ngưỡng cửa >1,85 m + chặn trực tiếp sát vách ≤1,85 m bảo toàn `AU01`, hấp thụ không khí theo khoảng cách, `UpdateDragFoley`), `EnvironmentMotion` (giông bão đồng bộ tôn trọng `ReducedMotion`), `Ch01InteractiveFixtures.cs` (**7 thiết bị tương tác tùy chọn** tại `LOC01–LOC03` & `STAFF`, ưu tiên thấp `-1/-2`, **0 thay đổi Save v7**, tự hoàn nguyên đèn trước `AN01`) và `InteractableRig.cs` (`SmoothDampAngle`/`SmoothDamp` + rung tay nắm cửa khóa `RattleDoor`).
- **Core 07 (`07_Production_Database.xlsx`):** Thêm `DEC-V38-CH01-AAA-01` (`80` Decisions), `CH01-AAA-A01..A03` (`Assets`), `CH01-AAA-Q01` (`159` QA cases) và dòng `v3.6.2-CH01-AAA` (`Changelog`). Bảo toàn nguyên vẹn 28 sheet, 42 công thức `Dashboard`, 143 thoại và `dialogue_silent_exploration_runtime.json` 100% bit-for-bit.
- **Bằng chứng xác minh & ranh giới công khai:** Build Windows x64 D3D12 `8e6def75d97f` (`3.164.355.184 bytes`) đạt **40/40 Module QA PASS** trên cả `Medium` và `High` (gồm suite mới `CH01-AAA-HORROR PASS` & trọn bộ `AN01 AAA V3.0 PASS`), kiểm duyệt trực tiếp **29 góc máy 1080p High** (BEFORE → Pass 1 → Pass 2 → kiểm tra `HospitalCurtain DepthNormals` trên `C15`/`C17`/`D03`), và đạt benchmark **1080p Medium native `1.00x`** (`gpu_ms mean=13,45 ms / P50=13,79 ms / P95=17,89 ms`, `wall_ms P50=14,84 ms ~67,4 FPS`, `draws mean=697,9`, `3.978` khung hình trên Intel Arc iGPU). Còn mở: 1 lượt `-PlayerInput` có focus desktop, playtest mù `TASK010 (0/6)` và thẩm định chuyên gia `TASK026–028 (0/3)`.

---
## Lịch sử trước đó (`DEC-V37-AN01-03` · 02/12/2026)

### Phạm vi `DEC-V37-AN01-03` — Nâng cấp AAA 3 Hồi Cutscene `AN01` v3.0: Cinemachine 3.1, Kính khúc xạ 3D, Điện chập HDR, Cổng sắt khóa & Mực thấm vật lý

- **Core 02 (`02_Narrative_Bible.docx`):** Cập nhật diễn biến vật lý nhất quán cuối Hồi 2 (`CH01-T08`): cánh cổng sắt ngoài `LOC01` đóng sầm và chốt khóa vật lý (`outerGate.isOpen = false`, `b07GateLatched = true`) cho tới khi `G08` mở ở `CH08` (bảo toàn nhịp `CH01-T09` SEAM một lần & lớp bảo vệ biên `WR05` dự phòng). Chốt quy tắc chữ hiển thị cutscene: xóa 100% phụ đề tường thuật hình ảnh, giữ phụ đề thoại VO của Lan, tách riêng chú thích SFX ngắn tắt mặc định (`VisitSettings.sfxCaptions`). Giữ nguyên 143/143 thoại `DEC-VO-01` và 0 VO mới.
- **Core 04 (`04_Level_Chapter_Design.docx`):** Tái cấu trúc đặc tả 3 hồi `AN01` từ dựng cắt rời `11+8+6` sang **`3+4+2` cú máy liền mạch Cinemachine 3.1**:
  - **Hồi 1 (`CH01-T03`, 3 cú máy liền mạch ~29,8 s):** One-take POV `EaseInOut 0,80 s` → `DeskPen` lăn rơi vật lý trước khi trang sổ 5 xương SkinnedMesh uốn chữ S (`0°→176°`) → lia mượt sang điện thoại đổ chuông/cắt phụp → nghiêng mượt lên đồng hồ `03:17` → chớp đèn hành lang Bé An & whip-pan Bokeh Rack-Focus (`8,5 m → 0,66 m`) vào bàn tay 3D + bóng dáng trượt sau kính mờ khúc xạ kèm 5 vệt nước → veil `0,14 s` bọc `CommitAsync()` R→B → **góc trung cảnh 3/4 nhìn Lan qua kính sương** dưới ánh đèn bàn 3200K Rembrandt chiaroscuro & catchlight mắt (loại bỏ hoàn toàn cận mặt chính diện Uncanny Valley) → Lan nói `CH01-D03`/`CH01-D05` → khoảng lặng + tiếng bút rơi + nghiêng mượt xuống `BOARD` → nghiêng lên **Cú Twist Chiếc Ghế Trống** → blend Cinemachine `0,80 s` trả FPS.
  - **Hồi 2 (`CH01-T08 / HE05`, 4 cú máy liền mạch ~14,2 s):** Blend POV & nhánh `F101` → **4 máng đèn tuýp hành lang Bắc chập nổ nối tiếp xa→gần** bằng hồ quang HDR, tia lửa nóng chảy nảy sàn và khói thể tích (`CorridorArcVfx`) + thoáng bóng Kẻ Giữ Cửa sau cửa kính mờ → **chớp hồ quang xanh-trắng HDR `0,15 s` bọc `CommitAsync()` B→R (0 giây màn đen!)** chuyển thẳng sang tắt sợi đốt đèn bàn 3200K (`Tungsten Decay`) vào ánh trăng 2012 → cảnh đêm đồng bộ độ tối `2,5 s` tại `LOC01` quay cánh cổng sắt đóng sầm & chốt khóa vật lý → trả FPS về `CH01-D13`.
  - **Hồi 3 (`CH01-T10`, 2 cú máy liền mạch ~8,0 s):** Giữ nguyên **đèn pin thể tích thực của Minh BẬT** → cúi xuống `DutyLedger` với **100% mực đỏ sẫm thấm ướt mao dẫn trên giấy thật** (`B08EchoController._InkBleed 0→1`, 0% hologram Sci-Fi) đồng bộ tiếng ngòi bút cào giấy → `CommitAsync()` không màn đen sang `CH01-CP04` (`CH02`) → xoay liền mạch hướng thẳng vào hành lang Bắc tối với 3 nhịp đèn đỏ `CẤP CỨU` → **trả FPS trực diện nhìn thẳng hành lang Bắc** (`FirstPerson.ApplyHandoffLook`) cùng thẻ `CHƯƠNG 02`.
- **Core 05 (`05_Art_Audio_Bible.docx`):** Đăng ký 4 nâng cấp 3D Blender 4.5 (`CTCC_PROP_An01TurningPage.fbx` 5-bone SkinnedMesh 1.152 tris + normal map; `DeskPen` tách rời trong `CTCC_PROP_ReceptionWorking.fbx`; `CTCC_PROP_An01GlassHand.fbx` 2.976 tris 0 collider; `CTCC_VFX_B08Echo.fbx` 516 tris mực thấm ôm trang sổ), 3 shader URP 17.3 (`ReceptionGlazing.shader` khúc xạ `_CameraOpaqueTexture` 9-tap Poisson, `PerceptualEcho.shader` mực thấm bắt sáng đèn pin, `DigitalHumanEye.shader` catchlight), `CorridorArcVfx.cs`, và **14 WAV 48 kHz** (thêm 3 stem `AN01_PenDropDesk`, `AN01_OuterGateSlamLock`, `AN01_PhantomNibScratch`, true peak ≤ −3,30 dBTP, sạch `AR03`).
- **Core 06 (`06_Technical_Design_Document.docx`):** Cài chính thức `com.unity.cinemachine@3.1.8` (`CinemachineBrain` chỉ bật trong cutscene, 0 chi phí idle; `Perlin Handheld_normal_mild` Amp `0,35` / Freq `0,45`; `CinemachineImpulseSource`/`Listener`), `FirstPerson.ApplyHandoffLook` & `RefreshTorchForExternalCamera`, `VisitSettings.sfxCaptions` (mặc định `false`, tương thích Save v7), auto-hide `[Space/Esc]` `CanvasGroup` (`alpha = 0`), `RealityTransaction` bật `b07GateLatched` sau `T08` song song lớp dự phòng `WR05`, và hỗ trợ `Time.captureFramerate = 60` + `audio-timeline.tsv`.
- **Core 07 (`07_Production_Database.xlsx`):** Thêm `DEC-V37-AN01-03` (`79` Decisions; đánh dấu `DEC-V37-AN01-02` *Superseded*), cập nhật `Assets` (`AN01-A01..A04`), `QA` (`V36-CH01-Q04`, `V36-CH01-Q07`, `AN01-Q00..Q07` đạt trên build `936e4f2e0f79`) và thêm dòng `v3.6.2-AN01-V3` (`Changelog`). Giữ nguyên 28 sheet, 42 công thức `Dashboard`, 143 thoại và `dialogue_silent_exploration_runtime.json` 100% bit-for-bit.
- **Ranh giới nghiệm thu công khai:** Build Windows x64 D3D12 `936e4f2e0f79` đạt **39/39 Module QA PASS** ở cả `High` và `Medium`, xác minh fault-injection probe `v36-wr05-bypass` (exit 1), đạt **18/18 khung hình 1080p** (`overrides_clean=True`) và xuất trọn bộ **3 video review 1080p@60fps kèm âm thanh stereo 48 kHz** (`output/an01-v3-final/act1.mp4`, `act2.mp4`, `act3.mp4`). Còn mở: 1 lượt `-PlayerInput` có focus desktop, playtest mù `TASK010 (0/6)` và thẩm định chuyên gia `TASK026–028 (0/3)`.

---
## Lịch sử trước đó (`DEC-V37-AN01-02` · 01/12/2026)

### Phạm vi cũ (`DEC-V37-AN01-02` — đã được nâng cấp bởi `DEC-V37-AN01-03`)

- **Core 04 (`04_Level_Chapter_Design.docx`):** Cập nhật đặc tả trình diễn 3 hồi kinh dị tâm lý cho điểm neo `AN01` tại `LOC02` theo chỉ đạo sáng tạo đã duyệt (**loại bỏ hoàn toàn cảnh nói chuyện Lan 4-shot kiểu RPG** `LAN_TALK` / `LanDirector.PlayCinematicSequence`, hợp nhất vào **Cú Twist Chiếc Ghế Trống** ngay cuối Hồi 1):
  - **Hồi 1 (`CH01-T03` — *"ĐÊM 18 · GIỜ THỨ BA"*, 11 shot, ~31 s, `R → B`):** Cận cảnh sổ trực & nén mưa LPF → tự lật trang 3D & sương lạnh → **Bất ngờ #1:** điện thoại bàn 2012 mất điện bỗng đổ chuông dữ dội, rung ống nghe vật lý rồi cắt phụp giữa hồi #2 → **Bí ẩn #1:** đồng hồ 3D quay ngược giật cục rồi chốt cứng `03:17` → **Kinh dị #2:** Vertigo Dolly-Zoom hành lang Bắc với sóng đèn T8 hé lộ bóng mờ Bé An rồi biến mất sau 1 nhịp chớp → **Kinh dị #3:** hơi lạnh & dấu bàn tay 5 ngón áp từ phía trong kính kèm J-cut tiếng bút cào → màn tối xanh thẫm bọc `CommitAsync()` (`CH01-T03`, `CH01-LAN-NOTICED`, `CH01-T04`; không tự ghi `OBS_CLOCK_0317`/`BOARD`) → băng kính tan hé lộ Lan đang ngồi viết dưới đèn 2005 → cận cảnh telephoto Lan ngừng bút, ngước mắt nói 2 câu VO gốc (`CH01-D03`, `CH01-D05`) → cú cắt xuống `BOARD` kèm tiếng rơi bút → whip-tilt lên kính: **chiếc ghế sau kính trống không** → trả FPS mượt đối diện quầy trống & `BOARD`.
  - **Hồi 2 (`CH01-T08 / HE05` — *"CA TRỰC ĐỨT MẠCH"*, 8 shot, ~15,2 s, `B → R`):** Đối xứng chiếc ghế trống → bất thường phản ứng 3 nhánh `F101` (`Affirmed`/`Unverified`/`Refuted`) → sóng sập điện hành lang từ xa chạy tới gần → **Bất ngờ #3:** bóng cao mờ Kẻ Giữ Cửa sau cửa kính mờ phòng trong dưới ánh đèn bàn xanh trước khi đèn tắt phụp → `CommitAsync()` (`CH01-CP03`, mở cổng ngoài, pin ≥ 120 s, thu hồi vật phẩm lớp B) → ánh trăng mưa 2012 → cái nhìn về cổng ngoài đã mở trong mưa → trả FPS vào `CH01-D13` (*"Lan?..."*).
  - **Hồi 3 (`CH01-T10` — *"KHÉP SỔ · BÓNG HÀNH LANG"*, 6 shot, ~7,6 s + thẻ chương live, `B08 R → CH02 R`):** `B08Echo` nhấp nhịp → khép sổ không màn đen bọc `CH01-CP04` (`CH02`) → đẩy telephoto dọc hành lang Bắc với ánh đèn đỏ `CẤP CỨU` bùng lên & vang kim loại → trả FPS sống ngay lúc thẻ `CHƯƠNG 02 · 17.11.2012 / PHÒNG BỆNH TRỐNG` và `CH02-D01` phát.
- **Core 05 (`05_Art_Audio_Bible.docx`):** Đăng ký trọn bộ tài sản `DEC-V37-AN01-02` sạch `AR03`: prop 3D `CTCC_PROP_An01TurningPage.fbx` + `AN01_TurnPage_R/B.png`, mặt nạ hơi lạnh & dấu bàn tay 1024² `AN01_GlassHandprintMask.png` (`tools/bake_an01_horror_textures.py`), **11 tệp SFX 48 kHz** tổng hợp thuần NumPy (`tools/bake_an01_anchor_audio.py` + `tools/bake_an01_horror_audio.py`, true peak ≤ −3,4 dBTP, 0 VO mới theo `DEC-VO-01`) và mở rộng shader URP 17.3 (`ReceptionGlazing.shader`, `AtmosphericHeightFog.shader`).
- **Core 06 (`06_Technical_Design_Document.docx`):** Chốt kiến trúc `AnchorCinematicDirector` v2.1 (`11+8+6` shot) + `AnchorTransitionProfile` (mở rộng cho `AN01–AN08`), dỡ bỏ `LanDirector.PlayCinematicSequence` / `LAN_TALK` (`Casework.PrepareHub` đồng bộ `CH01-T04`), tạm tắt đèn pin người chơi (`FirstPerson.TorchSuppressed`) trong cutscene, cắt chớp tối (`BlinkCutToNaturalFps`) không bay xuyên tường, cache dập điện toàn bộ đèn & GI hành lang 3 vùng, phụ đề `aboveModal: true` cho lời thoại Lan, preload 11 WAV tại `EnvironmentalAudio.Start()`, bảo toàn 4 chế độ (`Standard`, `DisableCameraAssist`, `ReducedMotion`, `QA Fast-Path`), Safe Skip `[Space/Esc]` và hoàn nguyên nguyên tử 0 override rò rỉ.
- **Core 07 (`07_Production_Database.xlsx`):** Thêm `DEC-V37-AN01-02` (`78` Decisions), `AN01-A01..A03` (`Assets`), `AN01-Q00..Q07` (`158` QA cases, xác minh **39/39 PASS** trên Windows x64 D3D12 ở cả `Medium` và `High` cùng **18/18 khung hình 1080p** mỗi tier và 3 video hậu kiểm 10 FPS bật đèn pin trên build `95767f97727c`), và dòng `v3.6.2-AN01-DC2` (`Changelog`). Bảo toàn nguyên vẹn 28 sheet, 42 công thức `Dashboard`, biểu đồ, 143 dòng `Dialogue` và tệp `dialogue_silent_exploration_runtime.json` 100% bit-for-bit.
- **Ranh giới nghiệm thu công khai:** Bộ Module QA + `AN01-Q00..Q07` đạt **39/39 PASS** (`Medium` & `High`), kiểm định ảnh **18/18 khung hình 1080p** + 3 video MP4 (với đèn pin bật thực tế) đạt cả 2 mức (`Medium` ~55 FPS / `17,8–18,9 ms`, `High` `25,0–27,3 ms` trên Intel Arc iGPU, `overrides_clean=True`). Còn mở: 1 lượt `-PlayerInput` đầy đủ có focus desktop, playtest mù `TASK010 (0/6)` và thẩm định chuyên gia `TASK026–028 (0/3)`.

## Phạm vi cập nhật (`DEC-WORLD-02`)

- **Core 03 (`03_World_Architecture_Bible.docx` — Campus-v2):** Cập nhật toàn diện mặt bằng tổng thể An Sinh (`100 × 110 m`, `6` khối `K-A`–`K-F` đầy đủ công năng nội thất, hiệu chỉnh tọa độ `K-C` `(22; 46) → (48; 68)` khớp 1:1 với Unity/JSON, chừa sạch hố thang `S1` tầng 2 `K-A`, hạ trần `B1` xuống `-0,175 m` dưới bãi cỏ `-0,16 m`, cố định hố Sân sau `-1,90 m` & Ram nhà xác `-3,40 m` tại `Campus_Grounds`, bổ sung 5 trạm hạ tầng `UT-01–UT-05` + Đài nước `+17,5 m` + Ống khói gạch `12,2 m`). Thay **5 hình minh họa cũ** (`image1.png`, `image2.jpg`, `image4.png`, `image6.png`, `image8.png`) bằng ảnh dựng trung tính thực tế & bản vẽ 2D đồng bộ, đồng thời chèn mới **Hình 1b (Mặt bằng chi tiết 4 tầng B1–3F)**.
- **Core 05 (`05_Art_Audio_Bible.docx`):** Cập nhật mục Mỹ thuật môi trường Campus An Sinh với 34 mô hình Blender 4.5 Cycles PBR (+`LOD0–2`), 191 bản đồ PBR/biển hiệu, tối ưu gạch bông gió `956 tris`, `Dual-GI 531` probe (`R/B`), `ReflectionProbe` (`LOC05/LOC09/CAMPUS_EXT`), chế độ kiểm định Ánh sáng Trung tính (`N`), 8 vòng lặp 48 kHz mới và 11 `AudioReverbZone` (100% nguyên bản, sạch `AR03`).
- **Core 06 (`06_Technical_Design_Document.docx`):** Cập nhật mục Phân vùng tải cảnh từ `ZoneAt(z)` sang hệ 3D XYZ `ZoneRegion.zoneBounds`, 8 vùng additive (`5` boot + `3` stream), `CampusWingRenderGroup` culling, `Umbra Occlusion` 9 scenes lọc `ShouldBeOccluder()`, và kết quả benchmark `1080p Medium` (`gpu50 = 10,45 ms ≤ 14,73 ms`, `wall50 = 11,00 ms ~90,9 FPS`).
- **Core 01, 02, 04:** Chỉ đồng bộ các tham chiếu `Campus-v0 → Campus-v2 (DEC-WORLD-02)` — **bảo toàn 100%** canon (`CAN01–09`), 143 dòng thoại (`DEC-VO-01`), walkthrough `CH01 B01–B08`, `DEC-V36-CH01-01` / `DEC-V361-CH01-01`, `DEC-V331-01`, `G01–G08`, `PZ01–10`, `END01–04` và `Save Schema v7`.
- **Core 07 (`07_Production_Database.xlsx`):** Giữ nguyên 28 sheet, 42 công thức `Dashboard`, 143 dòng `Dialogue`, 150 `QA`, 100 `Backlog`; bổ sung `DEC-WORLD-02` (77 Decisions), cập nhật `Locations` (`LOC05–12`), `Backlog` (`TASK030-A..D` & `TASK031-D` Hoàn thành; `TASK030-E/F` Đang làm), `QA` (`WORLD-Q01..Q06`, `V31-Q08`, `V33-Q05` theo build `5067c303b457`), `Assets` (`WORLD-A01..A05`) và thêm dòng `v3.6.2-CV2` trong `Changelog`.
- **`dialogue_silent_exploration_runtime.json`:** Giữ **nguyên vẹn 100% bit-for-bit** (`designRevision: "3.6.2-documentation-consolidation"`, `VAL-V3-01` bảo toàn tuyệt đối).
- **Ranh giới nghiệm thu công khai:** Build `5067c303b457` đã PASS `38/38` Module QA (`Medium`/`High`), Benchmark CH01→CH05 (`Medium`/`High`) và kiểm định ảnh/video `N/R/B`. Còn mở: playtest mù `TASK010 (0/6)`, thẩm định chuyên gia `TASK026–028 (0/3)` và 1 lượt chạy lại `-PlayerInput` đầy đủ trên desktop có focus.

---
## Lịch sử Core v3.6.2 gốc (26/11/2026)

# THE LAST NIGHT SHIFT · Core v3.6.2 — Documentation Consolidation

26/11/2026 · Baseline: Core v3.6.1 · Hợp nhất tài liệu theo yêu cầu người dùng.

## Phạm vi hiện hành

- Core 04 là nguồn walkthrough CH01 duy nhất: tích hợp trực tiếp toàn bộ B01–B08, bảng Task B01/B04, bảng nhánh F101, quy tắc runtime, trợ năng, nghiệm thu và các điểm mở vào đúng mục hiện hữu; không tạo phụ lục walkthrough trùng lặp.
- Bỏ `CH01-WALKTHROUGH.md` khỏi gói phát hành. Các tham chiếu hiện hành trong Core 01–07 và JSON chuyển sang Core 04 / CH01 B01–B08; lịch sử vẫn lưu việc hợp nhất.
- Kế thừa nguyên hợp đồng v3.6.1 (DEC-V361-CH01-01): T02, WR05, OBS101A/B, F101/EX01, D08 guard, H08 recovery và tri thức E10a. Task 02 chưa hard gate; CH02–08 chưa migration. Không thêm ID hoặc quyết định gameplay.
- 7 tài liệu chính + 4 tệp hỗ trợ (RELEASE-NOTES, CHANGELOG, CANON-AUDIT, JSON) + SHA256SUMS: 12 tệp, 11 checksum. Workbook vẫn 28 sheet, 150 QA, 76 Decisions, 100 Backlog, 42 công thức Dashboard; cập nhật metadata/tham chiếu và thêm 1 hàng Changelog. JSON chỉ đổi designRevision và ch01WorldFirst.source.
- Trạng thái: chỉ hợp nhất tài liệu. Unity, parser/save runtime, QA candidate, TASK010 và TASK026–028 chưa nghiệm thu. Không phải Pre-Production Lock mới. Giữ ZIP v3.6.1 nguyên trạng.

---
## Lịch sử trước v3.6.2 (không ghi đè hợp đồng hiện hành)

# THE LAST NIGHT SHIFT · Core v3.6.1 — Consistency & Gameplay Contract Patch

26/11/2026 · DEC-V361-CH01-01 · Baseline v3.6 CH01 Design Revision

## Phạm vi hiện hành

- Vá OBS101A, phụ lục F101/E10a, WR05, bìa/metadata, QA và thời lượng, schema/loader và Canon checks.
- T01 nhận gói tại hộp thư (chìa ngoài bì). T02 mở bằng đúng chìa, không gate E10aComplete/SMSRead. Giữ gói/điện thoại; đọc riêng. CH05-D08 cần đã đọc báo, H08 cần đủ E10a/b; kiểm lại gói tại LOC08 R.
- WR05 sau seam một lần: prototype Minh tự dừng tại ngưỡng; input hướng ra bị giới hạn trước G08, không collider vô hình, relock, ép lùi/camera hoặc Journal. Cần test sequence break, không tuyên bố đã giải runtime.
- Task 02 dẫn dắt tự nhiên, chưa hard gate. CH02–08 chưa migration; TASK010 chỉ nghiệm thu sau bridge. Giữ 143 ID/copy, Save v7 mục tiêu, gate và canon. Không ghi đè v3.6.
- 7/7 Core cập nhật; 28 sheet, 150 QA (không chạy ca mới), 76 Decisions; 42 công thức và chart giữ nguyên; 12 checksum phát hành. Xem Core 04 — CH01 / Walkthrough B01–B08, CANON-AUDIT.md (đường dẫn cập nhật ở v3.6.2).

**Trạng thái:** thiết kế cập nhật, Unity/QA/playtest/thẩm định chưa nghiệm thu; chưa Pre-Production Lock.

---
## Lịch sử phát hành v3.6/v3.5 (không phải hợp đồng hiện hành)

# THE LAST NIGHT SHIFT · Core v3.6 — CH01 Design Revision

**26/11/2026 · Baseline: Core v3.5 Pre-Production Lock · DEC-V36-CH01-01**

Bản cập nhật thiết kế được tách phiên bản v3.6 vì thay hợp đồng tiếp nhận E10a và presentation CH01. Bản v3.5 gốc không bị ghi đè. Đây là revision tài liệu, KHÔNG phải Pre-Production Lock hoặc nghiệm thu Unity mới.

## Nội dung cập nhật
- Ở v3.6, tệp walkthrough riêng là nguồn chi tiết thay walkthrough v1; từ v3.6.2 nội dung đã hợp nhất vào Core 04 B01–B08.
- B01: SMS hẹn trước, Bảy tìm lại thư gốc trong kiểm kê, hộp thư sắt ngoài cổng chứa chìa cổng, giấy nhắn và E10a chống ẩm chứa thư Lan, báo công bố sơ bộ và chìa C cũ. T01 seed fixture; T02 kiểm đủ nguồn E10a, SMSRead, đúng chìa. Không cấp starter kit; không nhầm chìa C với chìa nhà S-12.
- B04: chuỗi nhiệm vụ kiểm phòng, hồ sơ thường, hốc giường, thẻ AS-05B và đối chứng tại hiện trường. Lượt hồ sơ thường đề xuất bắt buộc nhưng mặc định chưa gate (DEC-V36-CH01-02 chờ duyệt). A/B vẫn ký không OBS.
- B05: F101 trên bảng kẹp 3D; giữ đủ mark/link/kết luận và confirm lần hai; EX01 chủ động chọn đúng mốc trên bề mặt vật lý, không auto solve.
- B06–08: thu hồi giấy B, seam một lần không relock/prompt Journal, echo nhận thức tùy chọn, T10/CP04 giữ. Pocket Note CH01 đọc lại tùy chọn; CH02–08 chưa migration.
- 6 DOCX đồng bộ; 07 cập nhật 131 ô trên 17/28 sheet; thêm DEC-V36-CH01-01/02 và 8 ca QA (150 tổng), 100 task backlog giữ ID. JSON thêm metadata/prop copy, giữ token schema cũ và 143 bản ghi nguyên vẹn. 42 công thức Dashboard, chart và 11 media trong Word giữ nguyên.

## Kiểm tra và giới hạn
- Bản gốc 11/11 checksum đúng; kiểm ZIP nội bộ, ID duy nhất các bảng chính, so sánh JSON lines, 12 pocketNoteText, 14 barks, Voice Bible, UI spec và 7 bảng thoại CH02–POST trong Core 04; tất cả kiểm tra nêu trên đạt.
- Không chạy Unity, không audit repo, không xác nhận fixture/asset thực có, không đo hiệu năng, chưa playtest hoặc thẩm định nghiệp vụ; Save v7 là hợp đồng cần regression, không phải xác nhận tương thích runtime.
- Cần quyết định lượt hồ sơ giường 02 bắt buộc, prototype clearance/pivot hộp thư, thao tác EX01, A→B→C và echo B08; TASK010, TASK026–028 và V36-CH01-Q01..Q08 chưa nghiệm thu. T02 thiếu E10a sẽ không mở ở new game; nạp save cũ giữ acquired, đây là quyết định tích hợp để bảo toàn H08/CH05-D08.
- Tài liệu Word được render phục vụ kiểm bố cục; kiểm tự động nội dung/ảnh không thay thế review trình bày từng trang ở mức sản xuất. Không sửa nội dung các chương khác ngoài tham chiếu liên đới CH01.

---
## Lịch sử v3.5 (giữ nguyên nội dung release notes gốc, không áp dụng kết luận nghiệm thu cho v3.6)

# THE LAST NIGHT SHIFT · Core v3.5 (Pre-Production Lock)

**Bản khóa tiền sản xuất hoàn thiện ngày 26/11/2026.** Gói `Core v3.5 (Pre-Production Lock)` tiếp thu và xử lý dứt điểm 5 điểm còn mở sau kiểm toán v3.4 (`DEC-V35-01`), giữ nguyên 100% tương thích kỹ thuật (`143` core ID, `28` dòng legacy `CH01`, `Save Schema v7`, `G01–G08`, `PZ01–PZ10`, `Campus-v0`, `100` task Backlog) và **đóng băng tài liệu** để chuyển toàn bộ sang triển khai Unity (`TASK031-A..D`), playtest mù `TASK010` và thẩm định chuyên gia `TASK026–028`.

## 5 hạng mục vá chính ở Core v3.5 (`DEC-V35-01`)

1. **Sửa `CH06-D15` khớp cơ chế ký F101:**
   - Đổi `runtimeCopy` thành *"Đêm nay mình không xác nhận số 0. Năm đó thì có."* (12 từ, 48 ký tự) trên JSON, `07/Dialogue` và `Core 04` để không phủ nhận thao tác ký tên của nhánh B/C ở CH01.
2. **Sửa `CH05-D08` giữ trọn độ bất định & không cần guard `E09`:**
   - Đổi `runtimeCopy` thành *"Khóa van bị bẻ, cửa gió chèn hở. Chập điện thật sao?"* (12 từ, 52 ký tự) — câu nghi vấn mở chỉ dựa trên hiện trường LOC09 + mẩu báo `E10a` (CH01), miễn nhiễm với thứ tự nhặt `E09`. Cập nhật `Core 04` CH05 B06 ghi rõ đối chứng `E09` *(nếu đã thu thập)*.
3. **Tách sạch chỉ đạo dựng cảnh (`stageDirection`) khỏi phụ đề (`runtimeCopy`):**
   - Thêm cột L `Stage Direction / Cutscene Cue (Non-HUD)` trên `07/Dialogue` và trường `stageDirection` (kèm `timecodeCard`) trong JSON.
   - `CH07-D15`: rút `runtimeCopy` từ 101 từ xuống caption 16 từ `"[Tiếng thở gấp — chùm chìa khóa va khẽ — còi cứu hỏa vọng ngoài sân]"`, chuyển toàn bộ mô tả hành động/chuyển cảnh sang `stageDirection` + `timecodeCard: "04:15 — Bàn chỉ huy ngoài sân"`.
   - `POST-D08` (vá liên đới): rút `runtimeCopy` thành `"[Tiếng ngân chậm rãi, tròn đủ năm nốt giai điệu của Lan]"` (gỡ mã asset `MUS-LAN` khỏi phụ đề người chơi).
4. **Nâng cấp trợ năng thời gian đọc `INNER_SUB_SILENT` & lưu Transcript History:**
   - Giữ thời lượng mặc định `2,8–4,5s` (`1.0x`) để giữ nhịp tĩnh lặng khám phá, đồng thời bổ sung `ThoughtReadDurationScale` (`1.0x` mặc định / `1.35x` tự động khi bật Large Print = tối đa `6,08s` / `1.6x` đọc chậm = tối đa `7,2s`) và `routeToTranscriptHistory: true` vào JSON, `Core 05`, `Core 06` và `TASK031-A/B`.
5. **Chuẩn hóa quản trị nguồn canon trên `07/Decisions` & dọn nốt 3 tàn dư:**
   - Cập nhật trạng thái kế thừa rõ ràng: `DEC-V33-03` → `Partially Superseded by DEC-V34-01`; `DEC-NPR01-02` → `Clarified by DEC-V34-01` (bảo toàn Phương án A & 3 tầng thông tin); `DEC-NPR01-04` → `Updated by DEC-V34-03`; `DEC-VO-01` → `Enhanced by DEC-V34-02..03 & DEC-V35-01`; bổ sung `DEC-V35-01`.
   - Xóa sạch 3 tàn dư *"chụp mã"* / *"chụp/chép mã"* cũ ở `Core 02` (§3.2 CH06), `07/Timeline` (`EVT023`) và `07/Canon checks` (`LOG03`).

## Kết quả kiểm toán (`V35-DOC01`) & Ranh giới nghiệm thu

- **12 tệp đầy đủ** trong `Core_v3.5_PreProd_Lock.zip`; **11/11 mã `SHA-256`** khớp tuyệt đối.
- **0 lỗi cấu trúc**, **0 tàn dư cũ**, **143/143 dòng** khớp giữa `07/Dialogue` và JSON, **115/115 dòng** trên 7 bảng thoại `Core 04` khớp `07/Dialogue`, **12/12 `pocketNoteText`**, **14/14 `ambientBarks`**, **28/28 dòng legacy `CH01`** nguyên vẹn, **142 ca QA**, **100 task Backlog (`26 S, 74 M`)**, **100% hình ảnh `Core 03`** bảo toàn.
- **Ranh giới trung thực:** Đây là mốc **Pre-Production Lock** ở cấp tài liệu & dữ liệu; các cổng build thực tế (`VO-SILENT-Q01` trên Unity, tối ưu phòng 101 `≤ 16,6 ms`, `TASK010` 0/6 playtest mù, `TASK026–028` thẩm định chuyên gia) vẫn giữ nguyên trạng thái chờ thực thi.
