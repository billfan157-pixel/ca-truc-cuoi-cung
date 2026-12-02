# Core v3.6.2 · Tương tác cơ học Chương 1 (DEC-CH01-PROP-01) · 02/12/2026

- Cập nhật pose cửa, ngăn, ghế và rèm theo thao tác người chơi. Kiểm tiếp xúc suốt hành trình, giữ được độ mở giữa cữ, hủy và lỗi ghi trả pose trước thao tác. Nhấp, bàn phím và giữ kéo dùng cùng điều kiện chuyển động.
- Sửa khoảng hở bản lề hai cửa LOC03. Đồng bộ cổng chốt sau T08, lượt thử kéo ngắn kích T09 một lần và WR05 tới G08.
- 2fbf14afecd9 · Module QA PASS. Player Input cơ học PASS. Thêm nghiên cứu R58–R62 và QA CH01-PROP-Q01 đến Q04.

# Core v3.6.2 · CH01 AAA Horror Overhaul (`DEC-V38-CH01-AAA-01`) · 02/12/2026

- `DEC-V38-CH01-AAA-01`: Đại tu toàn diện 5 trụ cột đồ họa, âm thanh 48 kHz, chi tiết vật thể, cảnh quan và tương tác xúc giác cho Chương 1 trên build Windows x64 D3D12 `8e6def75d97f` (bảo toàn 100% `DEC-V37-AN01-03`, 143 thoại `DEC-VO-01`, Save Schema v7 và các gate `G01–G08`):
  - **Ánh sáng, Bóng đổ & Khí quyển:** Screen-Space Contact Shadows zero-copy (6-tap High / 4-tap Medium) + nón bụi Mie đèn pin kẹp độ sâu trong `AtmosphericHeightFog.shader`; đảo đúng dấu `moonDir` khớp `MonsoonNightSky.shader`; tắt sương mù đôi (`fogDensity = 0.0022`, `CourtyardMist alpha = 0.042`); bật bóng đổ mềm cho đèn bàn lễ tân R/B, đèn tường STAFF & pha xe máy; nâng cấp đèn pin halogen 2 nón đồng trục (`torch` ≤ 16,4f + `torchFlood` + `torchSpill` + cookie 256² parabol + giật lùi tránh tường + vá góc `torchPivot`); bổ sung chớp giông phi-nhấp-nháy đồng bộ bầu trời/sương/trăng/sấm trễ (tắt ở Layer B & `ReducedMotion`); nâng phản chiếu ẩm Fresnel trên `HospitalSurface.shader` & `WetMonsoonSurface.shader`.
  - **Âm thanh Kinh dị 48 kHz:** Nâng cấp 100% **21 WAV legacy lên 48 kHz** & tổng hợp mới **44 WAV 48 kHz** (`tools/bake_ch01_aaa_audio.py`, peak ≤ −3,6 dBTP, sạch `AR03`, 0 VO mới); 6 bề mặt × 4 biến thể bước chân round-robin + 3 sột soạt áo vải; mở rộng 16 voice, `AudioReverbZone` riêng cho `LOC02 Reception`, nhiễu xạ đa tia qua ngưỡng cửa (>1,85 m) + hấp thụ không khí, 3 vòng lặp mưa gõ cửa kính trong nhà, foley kéo cửa/ngăn kéo liên tục theo vận tốc (`UpdateDragFoley`) và 3 tiếng rên kết cấu ban đêm Layer R.
  - **Chi tiết Vật thể & Cảnh quan:** Viết mới `CTCC/HospitalCurtain` (hai mặt `SV_IsFrontFace`, đầy đủ `DepthNormals` chống lọt bóng tủ/cửa sổ, micro-weave `fwidth` `_WeaveScale = 320`, Charlie sheen & backlit translucency); lắp mương song chắn rác gang đúc khe cổng (`CH01_GateDrainGrate`) + 10 DBuffer decal phong hóa (`CH01_WetEntryTracks`, `CH01_RustBracketDrip`, `CH01_CeilingLeakStain`); tạo **8 biển hiệu cửa hiệu phố tỉnh hư cấu** (`Sign_Shop_1..8.png`) xóa trùng lặp dãy phố đối diện kèm giật cấp cao độ mái; nâng cấp hạt mưa đêm mềm mảnh & độ phản chiếu sân ướt `CH01_CourtyardRain`.
  - **Tương tác Vật thể Xúc giác:** Bổ sung `Ch01InteractiveFixtures.cs` với **7 thiết bị tương tác cơ học tùy chọn** khắp `LOC01–LOC03` & `STAFF` (gồm vòi nước Phòng 101 phun nhỏ giọt/khục khặc, đèn bàn/đèn trực, công tắc Bakelite 1987, pha xe máy, gõ kính lễ tân, nút quạt trần — ưu tiên thấp `-1/-2`, 0 thay đổi Save v7, tự hoàn nguyên đèn trước `AN01`); nâng cấp `InteractableRig.cs` với lò xo giảm chấn `SmoothDampAngle`/`SmoothDamp` và rung tay nắm cửa khóa (`RattleDoor` + `CH01_LockedRattle`).
- Đồng bộ `Core 05`, `Core 06`, `Core 07` (`+DEC-V38-CH01-AAA-01` → 80 Decisions, `+CH01-AAA-A01..A03`, `+CH01-AAA-Q01` → 159 QA PASS **40/40** cả `Medium` & `High` + benchmark 1080p Medium native `1.00x` `gpu_ms P50=13,79 ms / wall_ms P50=14,84 ms ~67,4 FPS` trên build `8e6def75d97f`, `+v3.6.2-CH01-AAA`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 8), `docs/INDEX.md` và `11/11` `SHA256SUMS.txt`. Bảo toàn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

---

# Core v3.6.2 · AN01 AAA Cutscene Upgrade v3.0 (`DEC-V37-AN01-03`) · 02/12/2026

- `DEC-V37-AN01-03` (nâng cấp & thay thế `DEC-V37-AN01-02`): Giải quyết dứt điểm toàn bộ 8 lỗi kiểm toán cutscene 3 hồi `AN01`:
  - Cài đặt chính thức `com.unity.cinemachine@3.1.8` (`CinemachineBrain` tắt hoàn toàn lúc idle, `EaseInOut 0,80 s`, `Perlin Handheld_normal_mild` Amp `0,35` / Freq `0,45`, `CinemachineImpulseSource`/`Listener`), rút gọn dựng cắt rời `11+8+6` thành **`3+4+2` cú máy liền mạch**.
  - Nâng cấp `CTCC_PROP_An01TurningPage.fbx` lên **5-bone SkinnedMesh (1.152 tris)** uốn cong chữ S kèm `AN01_TurnPage_Normal.png` + dấu mộc đỏ; tách vật lý `DeskPen` khỏi `DutyLedger` lăn rơi trước khi trang lật; dựng 3D `CTCC_PROP_An01GlassHand.fbx` (2.976 tris, 0 collider) áp trượt sau kính mờ khúc xạ quang học `_CameraOpaqueTexture` (9-tap Poisson + 5 vệt nước chảy dọc); chuyển cận mặt Lan sang **góc trung cảnh 3/4 qua kính sương** dưới ánh đèn bàn 3200K Rembrandt chiaroscuro & catchlight mắt.
  - Hồi 2 (`CH01-T08`): 4 máng đèn hành lang nổ hồ quang HDR + tia lửa nóng chảy nảy sàn + khói thể tích (`CorridorArcVfx.cs`), dùng **chớp hồ quang `0,15 s` bọc `CommitAsync()` B→R (0 s màn đen)** + tắt sợi đốt `Tungsten Decay`, và **đóng sầm chốt khóa vật lý cổng sắt ngoài `LOC01`** đến `G08` (giữ `WR05` dự phòng + kiểm chứng probe `v36-wr05-bypass`).
  - Hồi 3 (`CH01-T10`): Giữ **đèn pin thể tích thực BẬT**, xóa bỏ 100% hologram cyan Sci-Fi thay bằng **mực thấm mao dẫn đỏ sẫm vật lý** (`B08Echo` / `PerceptualEcho.shader`) trên trang phải `DutyLedger`, xoay liền mạch trả FPS đối diện hành lang Bắc (`FirstPerson.ApplyHandoffLook`).
  - Xóa 100% phụ đề tường thuật hình ảnh; giữ phụ đề thoại VO Lan và tách `VisitSettings.sfxCaptions` tắt mặc định (Accessibility); tự ẩn `[Space/Esc]` (`CanvasGroup alpha=0`, hiện 2,6 s khi nhấn phím).
  - Nâng cấp **14 WAV 48 kHz** (thêm `AN01_PenDropDesk`, `AN01_OuterGateSlamLock`, `AN01_PhantomNibScratch`, 0 VO mới theo `DEC-VO-01`).
- Đồng bộ `Core 02`, `Core 04`, `Core 05`, `Core 06`, `Core 07` (`+DEC-V37-AN01-03` → 79 Decisions, cập nhật `AN01-A01..A04`, `V36-CH01-Q04/Q07` & `AN01-Q00..Q07` PASS 39/39 cả `High`/`Medium` + `v36-wr05-bypass` + 18/18 ảnh 1080p + 3 video 1080p@60fps stereo 48 kHz trên build `936e4f2e0f79`, `+v3.6.2-AN01-V3`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 7) và `11/11` `SHA256SUMS.txt`. Bảo toàn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

---

# Core v3.6.2 · AN01 Director's Cut v2.0 (`DEC-V37-AN01-02`) · 01/12/2026

- `DEC-V37-AN01-02`: Đại tu toàn diện cutscene 3 hồi điểm neo `AN01` lên chuẩn điện ảnh kinh dị tâm lý đa cú máy (**11 + 8 + 6 shot**) và **loại bỏ hoàn toàn cảnh hội thoại Lan 4-shot kiểu RPG (`LAN_TALK`)**, hợp nhất thành **Cú Twist Chiếc Ghế Trống**: Hồi 1 (`CH01-T03` *Đêm 18 · Giờ Thứ Ba*, `R → B`: tự lật trang, điện thoại 2012 đổ chuông & rung ống nghe rồi cắt phụp, đồng hồ 3D quay ngược chốt `03:17`, Vertigo Dolly-Zoom hành lang Bắc hé lộ bóng Bé An biến mất, hơi lạnh & dấu bàn tay áp trong kính, băng tan hé lộ Lan nói 2 câu VO gốc `CH01-D03`/`CH01-D05`, cắt xuống `BOARD` rơi bút rồi ghế sau kính trống không); Hồi 2 (`CH01-T08 / HE05` *Ca Trực Đứt Mạch*, `B → R`: nhánh `F101`, sóng sập điện hành lang xa→gần, bóng cao Kẻ Giữ Cửa sau cửa kính mờ phòng trong, ánh trăng & cổng ngoài mở); Hồi 3 (`CH01-T10` *Khép Sổ · Bóng Hành Lang*, `B08 R → CH02 R`: `B08Echo` khép sổ không màn đen, đèn đỏ Cấp cứu & thẻ Chương 02 live). Bảo toàn 4 chế độ (`Standard`, `DisableCameraAssist`, `ReducedMotion`, `QA Fast-Path`), Safe Skip & rollback nguyên tử.
- Bổ sung trọn bộ tài sản sạch `AR03`: `CTCC_PROP_An01TurningPage.fbx` + `AN01_TurnPage_R/B.png`, mặt nạ hơi lạnh & dấu bàn tay giải phẫu 1024² `AN01_GlassHandprintMask.png`, **11 WAV 48 kHz** tổng hợp thuần NumPy (`bake_an01_anchor_audio.py` + `bake_an01_horror_audio.py`, 0 VO mới theo `DEC-VO-01`), và mở rộng shader URP 17.3 (`ReceptionGlazing.shader`, `AtmosphericHeightFog.shader`).
- Đồng bộ `Core 04`, `Core 05`, `Core 06`, `Core 07` (`+DEC-V37-AN01-02` → 78 Decisions, `+AN01-A01..A03`, `+AN01-Q00..Q07` → 158 QA PASS trên build v2.1 `95767f97727c` cả `Medium` & `High` 39/39 + 18/18 khung hình 1080p mỗi tier + 3 video MP4 hậu kiểm với đèn pin bật thực tế, `+Changelog`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 6) và `11/11` `SHA256SUMS.txt`. Giữ nguyên vẹn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

---

# Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02) · 30/11/2026

- `DEC-WORLD-02`: Cập nhật mặt bằng tổng thể & hồ sơ kiến trúc quần thể An Sinh trong `Core 03` (`Campus-v0 → Campus-v2`), sửa tọa độ `K-C` thành `(22; 46) → (48; 68)`, bổ sung nội thất đầy đủ 6 khối `K-A`–`K-F`, 5 trạm hạ tầng `UT-01–UT-05`, Đài nước `+17,5 m`, Ống khói `12,2 m`, tách hố thang `S1` tầng 2, hạ trần `B1` (`-0,175 m`), cố định Sân sau/Ram nhà xác ở `Campus_Grounds`; thay 5 hình minh họa cũ và chèn thêm Hình 1b (mặt bằng 4 tầng B1–3F).
- Đồng bộ `Core 05` (34 asset Blender Cycles, 191 PBR/biển, 8 WAV 48 kHz + 11 reverb, Dual-GI 531 probes, Ánh sáng trung tính `N`), `Core 06` (3D XYZ `zoneBounds`, 8 scenes additive, `Umbra Occlusion`, benchmark 1080p Medium `gpu50=10,45 ms`), `Core 01/02/04` (tham chiếu `Campus-v2`) và `Core 07` (`Decisions` +`DEC-WORLD-02`, `Locations`, `Backlog` `TASK030-A..F`/`TASK031-D`, `QA` `WORLD-Q01..Q06`/`V31-Q08`/`V33-Q05`, `Assets` `WORLD-A01..A05`, `Changelog`).
- Giữ nguyên vẹn 100% `dialogue_silent_exploration_runtime.json`, 143 dòng thoại, canon `CAN01–09`, walkthrough `CH01 B01–B08` và `Save Schema v7`; cập nhật 11/11 mã `SHA256SUMS.txt`.

---
## Lịch sử trước Campus V2.0 Sync

# Core v3.6.2 — Documentation Consolidation · 26/11/2026

- Tích hợp đầy đủ walkthrough CH01 B01–B08 vào Core 04 tại các mục hiện có; xóa tệp walkthrough riêng khỏi gói, không tạo đặc tả song song.
- Đồng bộ tham chiếu, metadata v3.6.2 của 7 Core và JSON; thêm một hàng lịch sử trong 07/Changelog, không thêm Decisions hay QA.
- Bảo toàn hợp đồng v3.6.1, canon, thoại, logic và các điểm chưa nghiệm thu; gói còn 12 tệp, 11 checksum.

---
## Lịch sử trước v3.6.2 (không ghi đè hợp đồng hiện hành)

# Core v3.6.1 — Consistency & Gameplay Contract Patch · 26/11/2026

- DEC-V361-CH01-01: sửa T02, guard D08 và recovery H08; giữ 4 part E10a, không thêm chứng cứ. WR05 prototype chống sequence break; OBS101A dép/chăn.
- Đồng bộ phụ lục Core 04, Core 03, bìa Core 02, Q12/Q14/Q01/Q07/Q08, loader và V30-03; giữ 25 phút ngân sách. 52 ô/12 sheet; 76 Decisions, QA 150, Backlog 100. Không thay lời thoại; chỉ sửa guard D08.
- Task 02 chờ duyệt, CH02 bridge sau prototype. Không gán nghiệm thu mới.

---
## Lịch sử phiên bản cũ

# Core v3.6 — CH01 Design Revision · 26/11/2026

- DEC-V36-CH01-01: đưa Unified Walkthrough B01–B08 vào Core; hộp thư ngoài cổng, SMS hẹn/hoãn, provenance E10a; F101/EX01 3D và chuỗi nhiệm vụ điều tra; Pocket Note CH01 chỉ đọc lại.
- DEC-V36-CH01-02: gate hồ sơ thường chờ quyết định, mặc định A/B không đòi OBS.
- 07: 8 QA mới V36-CH01-Q01..Q08; 100 backlog giữ ID, sửa phạm vi TASK007-A/B/C, TASK009-C, TASK010, TASK031-B. 143 dialogue lines giữ nguyên. Giữ checksum mới, chart và formulas workbook.
- Giới hạn: thiết kế cập nhật, chưa Unity/QA runtime/playtest; xem CANON-AUDIT và Core 04 — CH01 / Walkthrough B01–B08 (đường dẫn cập nhật ở v3.6.2).

---

# Nhật ký thay đổi Core v3.0 → v3.5 (Pre-Production Lock)

## Core v3.4 → v3.5 — Pre-Production Lock · Vá 5 điểm kiểm toán cuối (26/11/2026)

| Quyết định | Thay đổi |
|---|---|
| DEC-V35-01 | Khép sạch 5 hạng mục kiểm toán v3.4: (1) sửa `CH06-D15` thành *"Đêm nay mình không xác nhận số 0. Năm đó thì có."* khớp cơ chế ký F101 ở cả 3 nhánh A/B/C; (2) sửa `CH05-D08` thành câu nghi vấn mở *"Khóa van bị bẻ, cửa gió chèn hở. Chập điện thật sao?"* dựa trực tiếp trên LOC09 + `E10a` (không cần thêm guard `E09`; ghi chú `Core 04` CH05 B06 nêu rõ đối chứng `E09` nếu đã thu thập); (3) tách hoàn toàn `stageDirection` và `timecodeCard` khỏi `runtimeCopy` cho `CH07-D15` (rút caption xuống 16 từ / 68 ký tự) và vá liên đới `POST-D08` (gỡ mã nội bộ `MUS-LAN` khỏi phụ đề người chơi), đồng bộ cột L mới trên `07/Dialogue` & JSON; (4) giữ mặc định `INNER_SUB_SILENT` `2,8–4,5s` (`1.0x`) và bổ sung `ThoughtReadDurationScale` (`1.0x / 1.35x` tự giãn khi bật Large Print / `1.6x` đọc chậm tối đa `7,2s`) + `routeToTranscriptHistory: true`; (5) đánh dấu rõ trạng thái kế thừa trong `07/Decisions` (`DEC-V33-03` Partially Superseded by `DEC-V34-01`, `DEC-NPR01-02` Clarified by `DEC-V34-01`, `DEC-NPR01-04` Updated by `DEC-V34-03`, `DEC-VO-01` Enhanced) và dọn nốt 3 cụm sót *"chụp mã"* ở `Core 02`, `EVT023`, `LOG03`. |

## Core v3.3.3 → v3.4 — Pre-Production Lock · Tiếp thu đánh giá độc lập (26/11/2026)

| Quyết định | Thay đổi |
|---|---|
| DEC-V34-01 | Vá 4 điểm canon/logic: rút `E01-B` & `PROP-XK12` khỏi bộ giấy Bảy nộp độc lập mọi ending; chốt lý do Vĩnh giấu `E01-A/B` tại ngăn khóa phụ `LOC08` làm bảo hiểm ngược; chốt Public Cover Story báo 2005 (`E10a`); kịch hóa nấc quyết định đêm cháy 02:50/03:05 của Vĩnh và ghi rõ `~03:25` cứu hỏa mới tiếp cận ngoài cổng/sân (chưa phá cửa B1). |
| DEC-V34-02 | Vá 6 điểm thoại & dữ liệu: bỏ `K-A` khỏi `CH05-D07`, thống nhất `"anh"` ở `CH06-D18`, đồng bộ `CH04-D02`, tách trùng `CH01-D16b`, gọt khẩu ngữ `CH06-D05` & `CH07-D11/D12/D19/D24`; hạ dấu `…` trên `INNER_SUB_SILENT` từ 20/28 xuống 2/28 và sửa `CH06-D11/D13`; làm sạch cấp cha `CH01-D10/D13` và bổ sung 12/12 `pocketNoteText` (JSON + cột K `07/Dialogue`). |
| DEC-V34-03 | Nâng chuẩn tương phản `SilentThoughtSubtitle` lên WCAG AA `≥ 4,5:1` (`#F4F1E8` + scrim tối mềm `alpha 0.56` + toggle `HighContrastThoughtBox`); bổ sung sheet `Voice Bible & Barks` (8 cặp đại từ + 14 câu PA/AI bark đồng bộ vào JSON `ambientBarks`); thêm 4 task Backlog `TASK031-A..D` (100 task: `26 S, 74 M`); chèn cached values cho `07/Dashboard`; đổi nhãn sang **Pre-Production Lock** và dừng cập nhật bản mới cho đến khi hoàn tất thử nghiệm Unity & `TASK010`. |

## Core v3.3.2 → v3.3.3 — Silent Exploration & VO Lock (26/11/2026 — bảo lưu truy vết)

| Quyết định | Thay đổi |
|---|---|
| DEC-VO-01 | Áp dụng chính sách Khám phá Im lặng (82 core VO lines, 28 `INNER_SUB_SILENT`, 12 `CUT_TO_JOURNAL`, 21 `UI_NON_VO`) và xuất `dialogue_silent_exploration_runtime.json`. |

## Core v3.3.1 → v3.3.2 — NPR-01 Locked (26/11/2026 — bảo lưu truy vết)

| Quyết định | Thay đổi |
|---|---|
| DEC-NPR01-01..05 | Khóa 6 câu thoại nâng cấp, phân tầng 3 lớp thông tin, chuỗi lưu Phương án A, kiến trúc Vietnamese-first và gỡ trang bìa chờ duyệt. |

## Core v3.0 → v3.3.1 Final Clean (24/11/2026 — bảo lưu truy vết)

| Quyết định | Thay đổi |
|---|---|
| DEC-V31..V331 | Khóa tổng 13 (`12 cháy + 1 thế thân`), tuyến `LOC10↔09↔11↔12`, tâm lý `~03:25 → 04:15 → 07:40`, `PROP-XK12` lưu lạnh `14/11/2005` & auto-acquire, tách UI `PZ10`, tách trục thang `S1`, phản hồi chủ quan `LOC01`. |
