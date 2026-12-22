# 22/12/2026 · DEC-WORLD-21 · Khắc phục Toàn diện Báo cáo Audit Bệnh viện An Sinh & Tinh chỉnh 3A Horror

- **Phạm vi sửa P1–P3 (`F-01`–`F-13`, `F-14` giữ nguyên) & 5 lỗi ẩn mới:** `HospitalAuthoring.Campus.cs` (mở rộng sân sau hạ cốt `−1,90 m` tới `x=52,28` + lăng trụ nêm `CreateSolidWedgeRampWall`, dựng `BuildKF104PumpHouse`, bịt hố nhà xác + trần bê tông, moonlight/fill Tây–Bắc, dời cây sân & thêm `CourtyardPlanter`); `HospitalAuthoring.CampusV2.cs` & `RealismOverhaul.cs` (đóng lõi thang `KE-1F StairCore E`, chặn bàn lơ lửng `oz > 49.0f`, nội thất `K-B 2F`/`K-E 2F`/`K-C`/`KE-1F`/`K-F`/`LOC12`/`E05b`, `FourBayXRayViewbox` `K-D`, xoay máy giặt `K-F` `180°`, căn `AddWardWC`, dời quạt `LOC07`); `MainBlockClinical.cs` & `Expansion.cs` (`KA-2F/3F`, đèn 2 bay Nam `KA-108E1`, thay hộp `LOC07` bằng cặp `ArchiveShelfRack`); `Art.cs`, `Zones.cs`, `HospitalScene.cs` & `HospitalGame.Loc02Shots.cs` (`Sign_CampusMap` matte, `FrostedGlass` trong mờ, gương WC, vá crash D3D12 `customReflectionTexture=null`); `build_aaa_arch_details.py`, `campus_v2_lib.py` & `bake_campus_surfaces.py` (re-bake `CTCC_ARCH_AAADetails` `48.082` tris + dilate `1.310.912` px/lớp, `CTCC_REAL_ClinicalProps` `24.902` tris, vẽ lại `Sign_CampusMap.png`).
- **Kiểm chứng & Đồng bộ Core:** Windows x64 `ASM 280941a8fada` / `EXE fbd073ca59c4` (`output\world20\windows\CaTrucCuoiCung.exe`): `72/72` TCVN, `12/12` `BUILDING_ARCH`, `8/8` VN2005 (`Bed 4 intrusions=0`), `643` mesh / `520` projector, Dual GI `16+16` map / `219` & `153` đèn / `649` probe, `validate_runtime_canon.py --profile m2` (`0` lỗi), `retest_N 79/79` + `retest_RB 24/24` đều `exit=0`, `PASS`, `max_over249=0,000%`, `max_mag=0`. Đồng bộ `07_Production_Database.xlsx` (`DEC-WORLD-21`, `v3.6.2-AUDIT-FIX`, `WORLD-AUDIT-FIX-Q01..Q03`), `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Chưa chạy lại `m2-slice` trên `ASM 280941a8fada`; giữ mở 3 điểm polish nhỏ, `TASK030-Y-AD` (`0/1`) & `TASK010` (`0/6`). [Báo cáo khắc phục](../graphics/hospital-audit-fixes-20261222.md)

---

# 22/12/2026 · DEC-WORLD-20 · TASK030-Y · Nâng cấp Đồ họa AAA Horror P1 (#4–#7) & P2 (#8–#10)

- **P1-4 & P1-5 (Hình học cận cảnh, Foliage 3D, Dây leo, Rêu & Mặt đứng · `WORLD-AAA-P1P2-A01`):** Mở rộng `CTCC_ARCH_AAADetails` (`10 → 14` phần) và nâng cấp 29+ cấu kiện/đạo cụ cận cảnh trên 17 bộ script Blender 4.5 (`tools/run_world20_blender_batch.py`, giữ `CAMPUS2_RealArchKit` 4096²); thư viện chuẩn hóa đạt **`365` Prefab / `2.390.043` tris** (TB `6.548,1`, `<1k = 0`, `<3k` giảm `151 → 125`, `379/379` thumb 3D, `240/240` FBX `0` orphan). Sinh 15 bản đồ PBR thực vật (`tools/bake_foliage_atlas.py`), dựng lại `CourtyardTree_A/B` + 4 Prefab mới `LIB-EXT-053..056` (`ArecaPalmCluster`, `FacadeVineDrape`, `WallMossClump`, `TropicalFernClump`), nâng cấp `TropicalFoliage.shader` và thêm ánh trăng raking cho mặt đứng K-A.
- **P1-6 & P1-7 (Chống lặp, 10 Hero Story Moments, GI 4 lượt & Quang học Đèn pin):** Bổ sung `SampleStochasticSurface` (tường/trần) + biến thiên mẻ gạch sàn trong `HospitalSurfacePass.hlsl`, biến thiên từng cá thể world-pivot trong `HospitalPropPBRPass.hlsl`/`CloseUpHeroPBRPass.hlsl`, tạo `HospitalAuthoring.HeroStoryMoments.cs` (10 cụm kể chuyện cho `P.102`/`LOC02`/`LOC01`/`HALL`/`STAFF`/`P.101`/`LOC04`/`LOC09`/`KA-103W`/`KA-108E1`, `0` xâm lấn Giường 4 lớp B). Thêm `BuildFlashlightSpillCookie` trong `FirstPerson.cs`, nâng cấp `HospitalFinish.hlsl` (`IndirectFinish`/`SoftenHotspot`), `SurfaceGI.lighting` (`maxBounces=4`, `indirectSampleCount=96`) và điều biến theo beat trong `HorrorExperienceDirector.cs` + `AtmosphericHeightFog.shader`.
- **P2-8, P2-9 & P2-10 (Scan-Grade PBR, Mô phỏng Vải/Da, Chuyển động Có trọng lượng, Visual Target & Rubric):** Viết lại `_k_inox_brushed` & `_k_clinic_teal_vinyl`, điêu khắc lại `MorgueColdBank` (`28.206` tris), `HospitalWheelchair` (`13.156`), `ExamCouch`, `PrivacyScreen`; nướng 15 bản đồ PBR scan-grade 2K (`tools/bake_scan_hero_materials.py`); thêm mô phỏng vải GPU trên `HospitalCurtain.shader`/`HospitalTulle.shader`, ánh trượt vinyl trên `HospitalPropPBRPass.hlsl`, vật lý quán tính/lò xo trên `Ch01PedalBin.cs`/`InteractableRig.cs`/`EnvironmentMotion.cs`. Lập bộ 5 Visual Target (`VT-01`–`VT-05`, `AR03`) + Rubric 14 phòng ([aaa-visual-target-and-room-rubric.md](../graphics/aaa-visual-target-and-room-rubric.md)), công cụ `tools/score_visual_rubric.py` và mở cổng `TASK030-Y-AD` (`0/1`) + câu hỏi Q7–Q8 `TASK010` (`0/6`) tại [human-gates-and-errata.md](../operations/human-gates-and-errata.md).
- **Kiểm chứng Windows x64 (`win64-d6db75ee863f`) & Đồng bộ Core:** 5/5 live Player QA 1080p High PASS (`m2-slice`, `dressing`, `material-relief`, `mainblock-aaa`, `surface-gi`, `148` ảnh), `verify_hospital_finish.py` PASS, `validate_runtime_canon.py --profile m2` PASS (`0` lỗi), `Max Torch >249 = 0,000%`, điểm proxy tự động `4,20/5,0` (`9/14` đạt ngưỡng máy). Đồng bộ Core `03`, `05`, `06`, `07` (`DEC-WORLD-20`, `TASK030-Y`, `WORLD-AAA-P1P2-A01`, `WORLD-AAA-P1P2-Q01..Q05`), `RELEASE-NOTES.md`, `INDEX.md`, `ThirdPartyNotices.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Hồ sơ kỹ thuật](../graphics/world20-aaa-p1p2-visual-overhaul.md) · [Rubric](../graphics/aaa-visual-target-and-room-rubric.md) · [JSON](../graphics/aaa-world20-rubric-scores.json)

---

# 21/12/2026 · DEC-WORLD-18 · TASK030-W · Đồng đều 361 Đạo cụ, 19 Họ Decal 2K & Biến dạng Vật lý B↔R chuẩn AAA Horror

- **Đồng đều hình học, texture 2K+ & shader PBR (`WORLD-PARITY-AAA-A01`):** Nâng cấp 15 script Blender 4.5 Cycles PBR (`build_dressing.py` 60 prop `82.312 → 177.040` tris, `build_hospital_interior_details.py` 15 cụm `2048²`, `build_ch01_threshold.py` + 22 prop `CH01` `2048²`, 9 bộ kit `Realism`/`VN2005`/`Clinical`/`Equipment`/`MedicalStandard`/`ArchUpgrade`/`InteriorRealism`/`Neighborhood`/`Loc01` + `67/67` atlas Cycles qua `bake_material_relief.py`) và nâng cấp vật liệu trên Unity (`HospitalAuthoring.Art.cs`, `HospitalAuthoring.Relief.cs`). Toàn thư viện `361` Prefab (`236/236` FBX, `0` orphan, `375` thumbnail 3D): `<1.000` tris **`66 → 0`**, min **`160 → 1.044`**, trung vị **`2.072 → 3.280` (`+58,3%`)**, tổng **`1.948.542 → 2.225.592`**; texture `512px` **`12 → 0`**, `1024px` `110 → 56`, `2048px+` **`239 → 305/361` (`84,5%`)**; `CTCC/HospitalPropPBR` **`14 → 161` (`+11,5×`)** + `129` `CTCC/CloseUpHeroPBR`.
- **19 họ Decal 2K & Biến dạng vật lý 3D B (2005) ↔ R (2012):** Nướng thêm 8 họ decal DBuffer `2048²` trong `tools/bake_layered_wear.py` (`PuddleMirror`, `PovidineSpill`, `PlasterCrumbScatter`, `CornerWindDrift`, `StretcherWallGouge`, `BedDragScuff`, `DoorKickGrime`, `MattressTideStain`), đạt **`19/19` họ `CTCC/Layered Wear` (`211` projector sống; `506` tổng projector `VerifyDressing`, `0` bị cắt dưới `MaxRoomProjectors=84`)**; chuyển `20 → 0` quad `WeatheringQuads` sang `DecalProjector`; thêm lọc góc pháp tuyến trong `DressingDecal.shader`; phủ sâu biến dạng 3D B↔R (`643` mesh dressing: `B=267`, `R=376` — rèm tuột khoen rủ xéo, cánh tủ xệ bung bản lề, ghế đẩu đổ, 3 băng ghế `LOC02` kéo lê, đống vữa gạch 3D, rác tụ góc gió lùa) tại `LOC02`, `P.101`, `HALL`, `STAFF`, `P.102`, `LOC04`, `LOC05`, `LOC09`, giữ `0` xâm lấn hốc Giường 4 ở Lớp B. Thêm giới hạn mip trong batchmode `BakeSurfaceLighting` (`HospitalAuthoring.SurfaceLighting.cs`) tránh OOM iGPU 16 GB.
- **Kiểm chứng Windows x64 (`Win64-f841d628977b`) & Đồng bộ Core:** Đạt `verify_dressing.py`, `verify_material_relief.py` (`invalid=0`), `validate_runtime_canon.py --profile m2` (`0` lỗi), `hospital_library_tool.py validate`, Dual GI (`16 B + 16 R`, `1.723/1.723` bề mặt, `39` probe), `VerifyDressing` (`643`/`506`), `VerifyHospitalInteriorDetails` (`15`), 4 bộ live Player QA (`m2-slice`, `dressing` 24 PNG, `material-relief` 24 PNG + `verify_material_views.py` PASS, `surface-gi` PASS) và benchmark `1920×1080` Medium D3D12 Intel Arc (`2.363` khung, `passed=True`, `wall_ms` p50 `25,26 ms`, `gpu_ms` p50 nz `25,51 ms` `+0,05 ms`, `draws` p50 `1.679`, `setpass` p95 `343`, `tris` p50 `2,33M`, `Unity RAM` p95 `0,55 GB`). Đồng bộ Core `03`, `05`, `06`, `07` (`DEC-WORLD-18`, `TASK030-W`, `WORLD-PARITY-AAA-A01`, `WORLD-PARITY-AAA-Q01..Q04`), `RELEASE-NOTES.md`, `INDEX.md`, `hospital-prop-library-guide.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Hồ sơ kỹ thuật](../graphics/world18-aaa-prop-parity-decals-audit.md) · [Số đo JSON](../graphics/aaa-parity-world18-20261221.json) · [Đối chiếu Trước/Sau](../graphics/world18-aaa-props-parity-before-after.jpg) · [Biến đổi B↔R & Đèn pin](../graphics/world18-br-decals-geometry-before-after.jpg)

---

# 21/12/2026 · DEC-WORLD-17 · TASK030-V · Nâng cấp Kiến trúc Bệnh viện An Sinh chuẩn AAA Horror

- **Shader URP & Chiếu sáng kiến trúc:** Sửa `storeyY` 4,0 m, bổ sung vữa vôi trát tay, nứt giải tích 2-tap (`<10 m`), vệt nước trọng lực + muối khoáng, khe co giãn sàn, bụi hướng lên (`Ngeom.y > 0,45`) và AO tiếp xúc trong `HospitalSurfacePass.hlsl`; thêm parallax chiều sâu & mặt nạ né rãnh dado `1,152 m` trong `LayeredWear.shader`; tạo shader **3D Ray-Box Parallax** `CTCC/HospitalInteriorWindow` cho cửa kính ngoại thất; kẹp độ bóng gỗ điện môi Profile 0 (`0,40 B / 0,26 R`) trên `HospitalPropPBRPass.hlsl`/`CloseUpHeroPBRPass.hlsl`; mở rộng `ExteriorMask` của `AtmosphericHeightFog.shader` phủ kín K-A 1F (giữ mở Sân sáng) chống rò sương nội thất.
- **Tài nguyên 2K & Kit 3D Cycles PBR (`WORLD-ARCH-AAA-A01`):** Nướng **Trim Sheet 8 băng `2048²` B/R** (`ArchTrimSheetB/R`), nâng 11 họ decal lên `2048²` với `PaintLoss`/`PlasterPeel` 5 lớp lộ gạch nung, nâng `LabCeramicTileB/R` lên `2048²` và hiệu chỉnh roughness 14 atlas kiến trúc; điêu khắc kit Blender 4.5 `CTCC_ARCH_AAADetails.fbx` (**10 cấu kiện / `36.506` tris** + atlas `2048²`: trần thả T-bar nguyên/hỏng, ống MEP Unistrut, dây điện võng catenary, ống thoát nước, khe co giãn sàn, vữa sứt lộ gạch 3D & nứt lún chữ V 3D hữu cơ).
- **Unity Authoring, Tối ưu & Kiểm chứng Windows x64 (`1db341025953`):** Dựng `BeveledTrimMeshes.asset` vát 45° (`272` cụm static-batched), xóa 2 nẹp dọc lỗi góc `P.101`, bỏ thanh hộp đè tay vịn `HALL`, bổ sung vách Đông kín `KA-103W` và đảo thiết bị phim trường 8 phòng K-A 1F, gắn `+140` `LODGroup` (`1.265` tổng) + bake lại Dual GI (`-force-d3d11`) & Occlusion Culling đa scene. Đạt `verify_material_relief.py` (`1.393` PNG, `0` lỗi), `12/12` kiến trúc, `8/8` VN2005, `631` dressing, `34` khung Editor relief (`chartMaxDelta=0`), Player High `24` khung `material-relief` PASS + `20` khung `mainblock-aaa` PASS, benchmark 1080p Medium Intel Arc (`2.182` khung, `passed=True`, `draws50=1.537` `−8,2%`, `tris50=2,22M` `−6,3%`, `gpu50=27,33 ms nz` `+1,87 ms`). Đồng bộ Core `03`, `05`, `06`, `07` (`DEC-WORLD-17`, `TASK030-V`, `WORLD-ARCH-AAA-A01`, `WORLD-ARCH-AAA-Q01..Q04`), `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Hồ sơ kỹ thuật](../graphics/aaa-architecture-upgrade-20261221.md) · [Số đo JSON](../graphics/aaa-arch-20261221.json) · [Đối chiếu Trước/Sau](../graphics/aaa-arch-upgrade-20261221.jpg) · [Toàn cảnh K-A 1F](../campus/evidence/mainblock-ka-1f-aaa-20261221.jpg)

---

# 21/12/2026 · DEC-WORLD-PBR-01 · TASK030-T · Độ nổi và hao mòn bề mặt An Sinh

Cập nhật Core 05–07 và WORLD-PBR-A01 trên bộ nội thất DEC-WORLD-16. 164 normal được làm lại. Thêm hai normal mới và tích hợp ba normal từ DEC-WORLD-16. Mười ảnh 4096², 66 vật liệu có lớp chi tiết và 96 vùng chiếu thuộc 11 nhóm hao mòn. Cùng 280 tên, XY trung vị 0,03407 → 0,07799 và dưới 0,05 giảm 205 → 64. Khi thu BOX 256², trung vị 0,01601 → 0,05237 và dưới 0,05 giảm 234 → 133.

Bổ sung trên bản nén 49fed96b39a5 sau lần cập nhật vải của ba giường. Ba normal và sáu mask xuất lại từ Cycles khớp từng byte. Trong cùng bộ 280 tên, kết quả ở độ phân giải gốc giữ nguyên. Khi thu BOX 256², số tệp dưới 0,05 còn 132. Kiểm tra lại 24 ảnh đèn pin R/B ở High D3D11 đạt, tiến trình thoát với mã 0. Xem supplementaryWardBedCheck trong hồ sơ đính kèm. Các phép thử ba mức đồ họa và ảnh minh họa bên dưới thuộc bản chưa nén.

34 cặp ảnh đối chiếu trước và sau khi thay vật liệu, cùng đèn và camera ở R/B. Đã kiểm tra lại 34 góc sau khi tích hợp đạo cụ DEC-WORLD-16. Sáu đối chứng tắt decal. Vùng chữ mẫu 219 × 347 px trên bảng rửa tay không đổi khi bật tắt decal. Windows Win64-0bf6249ce0bd đạt kiểm tra đèn pin trên D3D11 High, Medium và Low với 72 ảnh R/B. Tám normal BC5 4096² có 13 mip. Kiểm tra GI và m2-slice đạt trên D3D11. Tuyến tự động ẩn Medium chạy hết trên cả D3D11 và D3D12. Hai lượt chụp Medium D3D12 trên Intel Arc gặp lỗi D3D12Core.dll 0xc0000005 lúc thoát sau khi ghi đủ ảnh. Dùng -force-d3d11 cho bản thử trên máy này. Tuyến chạy ẩn không có số đo GPU dùng được. Chờ WORLD-PBR-Q04 về hình ảnh khi di chuyển và hiệu năng trên máy mục tiêu.

[Số đo và định danh bản chạy](../graphics/pbr-20261221.json) · [Đối chiếu trước và sau](../graphics/pbr-comparison-20261221.jpg) · [Đèn pin trên Windows](../graphics/pbr-player-20261221.jpg)

# 21/12/2026 · DEC-WORLD-16 · TASK030-U · Nâng cấp Nội thất & Đạo cụ Bệnh viện An Sinh chuẩn AAA Horror

- **Định lượng thư viện & tích hợp 10/10 hero-closeup vào bản chơi thực (`WORLD-AAA-PROPS-A01`):** Mở rộng thư viện từ `360` → **`361` Prefab** (`+1` `LIB-WARD-040` `CTCC_LOC03_WardBedCaregiver` `63.228` LOD0 giúp 3 giường Phòng 101 dùng 3 mesh riêng), `14` preset, `375` thumbnail 3D, `235/235` FBX↔`.blend`↔`.py` (`0` orphan); tổng tam giác `1.362.762` → **`1.948.542`** (`+43,0%`), TB `3.785,4` → **`5.397,6`**, TV `1.850` → **`2.072`**, p90 `9.238` → **`10.890`**, `<1k` giảm `112` → **`66/361`** (`18,3%`), `≥20k` tăng `10` → **`16/361`**. Tích hợp trọn bộ 10/10 ứng viên hero-closeup phi nhân vật vào các script sản xuất và bản chơi thực (`WardBed`, `WardBedLived`, `WardBedCaregiver`, `Ward102Bed`, `MedicalCabinet`, `CurtainAssembly`, `IVStand`, `BedsideCabinet`, `ReceptionCounter`, `ServiceDoor S2`, `GateArch`, `EntryCanopy`, `CorridorBeams`, `StaffCorridorArch`, `BreakerPanel`).
- **Thị giác, vật liệu 4K & kỹ thuật đường ống:** Bổ sung `HospitalTulle.shader` (`CTCC/HospitalTulle` bán trong suốt có lưới Nyquist & Fresnel cho màn tuyn `16.392` tris), ghế nhựa VN có lỗ ngón tay (`17.616` tris), chiều sâu nội thất `MainFacadeBay_Glazed` (`21.514` tris) + `WindowGlassB`, bố trí lệch P.102 (`Ward102BedSlots`) + đèn Spot bóng mềm + `ReflectionProbe Ward 102` (`39` probe / `1.732` bề mặt GI), đại tu 60 đạo cụ tiểu cảnh (`14.686` → `82.312` tris + `DressingRelief_Normal.png` `2048²`, sửa z-fighting gấu rèm `Curtain_R`), mở rộng 7 bộ 4K BC5 `LargeRelief` (`47/47` texture), vá `hero_lib.py` ghi PNG zlib/atomic và tách `HospitalAuthoring.PrepareLibraryMaterials()` không ghi đè 9 scene `.unity`.
- **Kiểm chứng Windows x64 (`0bf6249ce0bd`) & Đồng bộ Core:** `validate_runtime_canon` (`0` lỗi), `72/72` `VerifyHospitalDimensions`, `VerifyDressing` (`631` mesh, `42/42` buồng `≥12`), `WORLD-GI-Q01 PASS`, `WORLD-ENV-AAA-Q02` Đạt, `WORLD-AAA-PROPS-Q01..Q03` Đạt trên 4 bộ live Player QA (`qa-dressing-v3`, `qa-relief`, `qa-gi`, `qa-m2-slice` đều `RESULT=PASS`), `WORLD-AAA-PROPS-Q04` benchmark 1080p Medium Intel Arc `passed=True` (`gpu50 25,46 ms` `+1,74 ms`, `draws50 1.674` `+2`, chờ máy đích & duyệt art cùng `WORLD-GI-Q03`/`TASK010`). Đồng bộ Core `03`, `05`, `06`, `07`, `RELEASE-NOTES.md`, `INDEX.md`, [cẩm nang thư viện](../campus/hospital-prop-library-guide.md), `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Hồ sơ định lượng & QA](../graphics/aaa-props-20261221.json) · [Bảng đối chiếu Trước/Sau](../graphics/aaa-props-20261221-comparison.jpg)

---

# 19/12/2026 · DEC-V49-NARRATIVE-CANON-SYNC-01 · Chuỗi lưu giữ Vĩnh–Bảy, tách mốc 02:50 & đồng bộ FS24/END02

- **Chuỗi lưu giữ Vĩnh–Bảy & `AN08`:** Cập nhật cơ chế tủ quyết toán có tem niêm phong bàn giao 2006 tại `LOC08` kèm danh sách tổ kiểm kê cuối 2012 (Vĩnh không còn quyền tiếp cận tại chỗ theo kế hoạch ban đầu, không suy diễn ý định). Làm lạnh văn phong `PROP-HD03` (bản lưu thanh toán tách khỏi bộ nghiên cứu, bỏ cụm "Giao thức Đóng Nắp", giữ nguyên quan hệ tài trợ, phạm vi 12 giường B1/AS-05 và ghi chú tiền thuốc). Tách hai lần phát hiện của Bảy và tách hai phần hiển thị trên cùng ID `E10b`: bản danh mục gốc `15–16/11` gửi kèm bộ bản sao `2005–06` ngoài, còn ghi chú bổ sung tại chỗ `17/11` (gặp xe lạ dừng chuyến giao, chưa có bản sao mới của `E01-B`/`PROP-XK12` chuyển ra ngoài, túi đặt dở tại `AN08`) chỉ có trên bản tại `LOC08`. Khóa mối nối chứng minh `PT06` là mã ngăn lạnh `N-04` trên `PROP-XK12` ↔ nhãn `N-04` mục `#12` trên `E04` (kèm `E09` xác nhận chuyến xe; vị trí giường 12 và bàn `AN08` chỉ cho ngữ cảnh).
- **Tách nghĩa mốc `02:50` & cảnh Lan:** Giữ `02:50` là mốc bàn giao/xuất ngăn trên `PROP-XK12` và giữ nguyên chuỗi `02:58–07:40`; tách giờ xe đến nhánh K-F (`E09`) và giờ Minh mở cửa `LOC11` (`E02`) sang trước `02:50` (giờ cụ thể chờ kiểm tuyến trên sơ đồ Campus-v2). Cảnh Lan giữ gọn (được báo `C12` dự kiến đi kiểm tra, đang chăm An sau đợt sốt ban ngày, nghe cáng nhưng không thấy cuộc bàn giao).
- **Đồng bộ `FS24` & `END02`:** Bỏ dấu ba vòng khuyết `FS24` khỏi công văn tiếp nhận `POST-D01` và bỏ mọi chỗ gọi "đình chỉ điều tra"; chuyển `FS24` sang tờ giấy riêng của đầu mối y tế từng theo dõi Minh (chỉ gợi liên hệ). Đồng bộ `END02` (`CH08-D19`) thành một hình ảnh duy nhất trên Core `02/04/07`, JSON runtime và modal Unity: vị khách đến khám đeo miếng băng y tế chỉ in gọn mã `AS-06`.
- **Phạm vi đồng bộ:** Core `02`, `03`, `04`, `07` (`Evidence Specs`, `Timeline`, `Foreshadowing`, `Dialogue`, `Provenance Matrix`, `Decisions`, `Changelog`), `dialogue_silent_exploration_runtime.json`, `tools/bake_p3_documents.py`, `HospitalGame.ChapterFour/Six/Eight.cs`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Bảo toàn 143/143 ID thoại (82 VO), Save v7, cổng `G01–G08` và 3 bất biến (`03:17`, phạm vi `CH08`, hậu đề `END04`).

# 18/12/2026 · DEC-WORLD-GI-01 · TASK030-S

Bổ sung ánh sáng gián tiếp R/B, cubemap theo phòng và SSR High. Đồng bộ Core 05–07, WORLD-GI-A01 và WORLD-GI-Q01–03. Windows x64 qua kiểm tra R/B/M ở 8 vùng, dỡ và nạp lại Campus_Interiors, 6 lượt đổi lớp. High thực thi SSR ở 4 góc thử. Hồi quy tự động M2 và toàn game đạt. Có 40 cặp ảnh 1080p dùng được. Loại 15 cặp ảnh giao diện P25 bị đen khi chạy ẩn. Với 120 lần dựng đồng bộ 1080p trên Intel Arc, P50/P95 (ms) D3D11 High 24,80/27,65, Medium 20,56/24,95, Low 13,54/19,88. Medium D3D12 20,40/33,73. Medium và Low có giảm độ phân giải bóng đèn phụ. Chưa xác nhận mốc 16,6 ms khi chơi. Chờ duyệt art và hiệu năng tuyến chơi.

[Kết quả và định danh bản chạy](../graphics/gi-20261218.json) · [Ảnh đối chiếu hai bản Windows](../graphics/gi-comparison-20261218.jpg) · [Ánh sáng theo lớp R/B](../graphics/gi-layers-20261218.jpg)

# 16/12/2026 · Minh nhận và giữ đồ vật · DEC-GRIP-01

## 17/12/2026 · DESIGN LOCK v2.2

Ghi phê duyệt REV-01–10, HF-01–11, CV01–05, lộ trình Track A/B và Save v7 hậu đề. Đồng bộ mồi câu ở giấy nhắn Bảy. Giữ 143 ID và cổng TASK010.

- TASK007-B, TASK009-A/C · Cập nhật Core 05–07, R140–145 và GRIP-Q01–05. Bổ sung nhịp chuyển vật giữa hai tay, điểm tì từng ngón và cách giữ vật khi sử dụng. Tái dùng mẫu tay, tạo dải vòng có lòng rỗng. Giữ nguyên save v7, 143 thoại và điều kiện tiến trình.
- Windows x64 f2ba09adb7b3, Unity 6000.3.28f1 từ cảnh có sẵn. Các bài hands, f101-desk, f101-motion, f101-v47 và Module đạt. Thử trực tiếp đầu vào cửa sổ ẩn dừng vì thiếu tiêu điểm hoặc khóa trỏ. Bài bổ sung với khóa trỏ mô phỏng đạt. Chưa nghiệm thu trên thiết bị thật.

[Phim chuyển vật](../ch01r/evidence/grip-transfer.mp4) · [Phim ký và đóng dấu](../ch01r/evidence/grip-desk.mp4) · [Kết quả và giới hạn](../ch01r/evidence/grip-run.json)

# 15/12/2026 · Cử động tay của Minh và Lan · DEC-HANDS-01

- TASK007-B · TASK009-A/C · [Core 05](05_Art_Audio_Bible.docx), [06](06_Technical_Design_Document.docx) và [07](07_Production_Database.xlsx). Thêm nguồn R134–R139 và HANDS-Q01–Q05. Dùng lại các bộ xương, vật và vật liệu trong dự án. Giữ thoại, mốc sự kiện, cách quyết định F101 và dữ liệu lưu v7.
- Điều chỉnh hướng khuỷu, xoay cẳng tay, khép và mở ngón. Khớp tay vào vật đang kéo, thân bút, dấu, phím và bìa sổ. Sửa việc chìa bị cất trước động tác vặn. Giữ ngòi bút của Lan ổn định khi chuyển tư thế.
- Unity 6000.3.28f1 dựng Windows x64 từ cảnh sẵn có, mã thư viện fea65eb69fac. Kiểm tra tự động về cầm vật, bàn ký, đối chiếu F101, cảnh AN01 và Module đạt. Chờ duyệt bằng mắt và thử trên thiết bị thật.

[Phim nhấc sổ và chỉ bảng](../ch01r/evidence/hands-an01.mp4) · [Phim ký và đóng dấu](../ch01r/evidence/hands-f101.mp4) · [Hồ sơ chạy thử](../ch01r/evidence/hands-run.json)

# 18/12/2026 · Thư viện An Sinh · Nâng cấp Hình học AAA Mặt đứng & Đạo cụ Cận cảnh (`DEC-WORLD-14`)

- **`DEC-WORLD-14` / `TASK030-R` (`WORLD-ENV-AAA-A01`):** Dựng lại 3 mô-đun mặt đứng kính 4,0 m (`CTCC_ENV_MainFacadeBay_Glazed` `19.666` tris; `CTCC_ENV_ClinicFacadeBay_Glazed` `16.924` tris; `CTCC_ENV_WardBalconyBay_Glazed` `23.359` tris) và nâng cấp 22 FBX / 38 mục đạo cụ, cấu kiện cận cảnh (tổng 25 FBX / 41 mục danh mục) bằng thư viện `tools/blender_assets/aaa_detail_lib.py` (đường diềm mái, hốc tường, khung bao cửa, hộp kỹ thuật, ống đứng, máng cáp, dây dẫn, bản lề, tay vịn, chân tường, khe ron, vết nứt; cạnh vát mềm, mép mỏng, gioăng, vít, nếp gấp, khay trượt, nhãn). Xuất ghi đè in-place giữ GUID/pivot/atlas; thêm `reorder_material_slots()` + `material_order` trong `common.py` để khóa tiền tố slot vật liệu khớp override scene.
- **Danh mục & Đồng bộ Core:** `tools/hospital_library_tool.py` vá builder active + bổ sung 2 FBX quản trị phi thư viện, xuất 300 mục / `1.307.345` tam giác (trung bình `4.357,8`; +`144.614`), 44 FBX quản trị, 229/229 FBX↔`.blend`↔`.py` (`0` orphan); `LIBRARY VALIDATE PASS`. Ghi Core `03`, `05`, `06`, `07` (`DEC-WORLD-14`, `TASK030-R` Đang làm, `WORLD-ENV-AAA-A01`, QA `WORLD-ENV-AAA-Q01` Đạt / `WORLD-ENV-AAA-Q02` Chưa test, Changelog `v3.6.2-ENV-AAA`), `RELEASE-NOTES.md`, `INDEX.md`, [cẩm nang thư viện](../campus/hospital-prop-library-guide.md), `SHA256SUMS.txt` (`11/11`) và `docs/reference/`.
- **Bảo toàn & giới hạn:** Không đổi canon, `143/143` thoại `DEC-VO-01`, `Save Schema v7`, `G01–G08`, layout/72 TCVN; không thêm tài sản ngoài (`ThirdPartyNotices.md` giữ nguyên). Chưa Rebuild Prefab/thumbnail Unity, chưa chụp URP 1080p hay chạy `verify_windows.ps1` trên FBX mới (`WORLD-ENV-AAA-Q02` còn mở). [Bằng chứng đo & 41 mục thay đổi](../campus/evidence/env-aaa-geometry-20261218.json) · [Ảnh cận cảnh](../campus/evidence/env-aaa-20261218-closeups.jpg)

---

# 15/12/2026 · F101 trên mặt quầy trực · DEC-F101-DESK-01

- TASK007-B · TASK009-A/C. [Core 01](01_Game_Design_Document.docx), [03](03_World_Architecture_Bible.docx), [04](04_Level_Chapter_Design.docx), [05](05_Art_Audio_Bible.docx) và [06](06_Technical_Design_Document.docx) cập nhật vị trí ký, cách cầm từng vật, nhịp ký và điều kiện in dấu. [Core 07](07_Production_Database.xlsx) ghi quyết định thay phần dàn dựng cũ, sự kiện, câu đố, địa điểm, tài sản và F101-DESK-Q01–Q04.
- Giữ điều tra tại AN02, điều kiện A/B/C và bản ký đầu. Tách ghế trống và gấp sổ khỏi lúc ký. Giữ dữ liệu 143 thoại, schema v7 và cảnh đối chiếu CH06.
- Windows D3D11, thư viện trò chơi bf54734168f0, dùng lại cảnh và dữ liệu của bản thử có sẵn. Các bài tự động về bàn ký, đối chiếu F101 và hồi quy Module đạt. Chờ bản dựng sạch từ Unity Editor, thử với người chơi mới và duyệt chuyển động. [Phim thao tác](../ch01r/evidence/f101-desk-motion.mp4) · [Hồ sơ kiểm tra](../ch01r/evidence/f101-desk-run.json)

# 14/12/2026 · Cảnh mở đầu CH01 · DEC-CH01-INTRO-01 · Chờ duyệt

- [Core 04](04_Level_Chapter_Design.docx) bổ sung phần thiết kế **Tiếng gõ thứ ba** cho TASK007-A, gồm phân cảnh, giới hạn tiết lộ, đối chiếu sáu trò chơi kinh dị, hình minh họa và cách trả quyền tại AP00.
- [Core 07](07_Production_Database.xlsx) ghi đề xuất ở Decisions, mười nguồn ở Research và INTRO-Q01–Q06 ở QA với trạng thái Chưa test. Chưa thay đổi mã game, vật chứng, thoại, Save v7 hay trạng thái nghiệm thu.

---

# 14/12/2026 · CH01–CH08 · DEC-UI-NO-EFFECT-ANNOTATIONS-01

- Xóa sạch các dòng chữ chú thích hiệu ứng âm thanh/hình ảnh hiển thị mặc định (Nhóm A), tiền tố `directionalPrefix` gắn trước thoại và các nhãn mã thiết kế bị rò (`CH06-D12`, `CH07-D31`, `POST-D08`) trên 16 tệp mã nguồn runtime C# (`Ch01InteractiveFixtures.cs`, `HospitalGame.cs`, `HospitalGame.World.cs`, `HospitalGame.F101.cs`, `HospitalGame.An02Clipboard.cs`, `HospitalGame.Phone.cs`, `HospitalGame.Pages.cs`, `HospitalGame.ChapterFive.cs`, `HospitalGame.ChapterSix.cs`, `HospitalGame.ChapterSeven.cs`, `HospitalGame.ChapterEight.cs`, `GatekeeperCameo.cs`, `AnApparitionDirector.cs`, `HorrorExperienceDirector.cs`, `HunterOrderlyAI.cs`, `WorldStorytellingSystem.cs`). Giữ nguyên lời thoại nhân vật, suy nghĩ nội tâm `INNER_SUB_SILENT`, phản hồi WR05 (`"Tìm lối ra."`), `143/143` ID thoại `dialogue_silent_exploration_runtime.json`, `Save Schema v7` và hệ thống phụ đề trợ năng khiếm thính Nhóm B đặt sau cờ `VisitSettings.sfxCaptions` (mặc định `false`).
- Ban hành rule workspace cấm đưa chú thích hiệu ứng hoặc `stageDirection` từ tài liệu thành văn bản HUD mặc định tại [.agents/rules/no-doc-effect-annotations-in-game.md](../../.agents/rules/no-doc-effect-annotations-in-game.md), `.cursor/rules/no-doc-effect-annotations-in-game.mdc` và [AGENTS.md](../../AGENTS.md); mở whitelist `.agents/rules/*.md` trong `docs/agent/project_docs.py`.
- Đồng bộ Core `06–07` (`DEC-UI-NO-EFFECT-ANNOTATIONS-01`, `UI-CLEANUP-Q01`, `v3.6.2-UI-NO-EFFECT-ANNOTATIONS`), `RELEASE-NOTES.md`, `CHANGELOG.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Bản biên dịch Windows x64 D3D11 High `0ab9ad524380` (dùng lại cảnh/asset) đạt `CSC EXIT=0` và `53/53` Module QA `RESULT=PASS` (Input QA chưa chạy do yêu cầu tiêu điểm cửa sổ Windows).

---

# 13/12/2026 · CH01 · DEC-CH01-AAA-POLISH-01

- Nâng cấp toàn diện Chương 1 Pass 1–2 (19 tệp mã nguồn C# & HLSL: `HospitalScene`, `CharacterActor`, `AnchorCinematicDirector`, `DiegeticPhone3D`, `MinhSigningHandController`, `DiegeticAn02Surface`, `BackpackStage3D`, `InspectionLightingRig`, `PhysicalInspector`, `B08EchoController`, `AmbientDreadDirector`, `HorrorExperienceDirector`, `Casework`, `HospitalUI.Backpack`, `HospitalGame.PovCapture`, `HospitalGame.World`, `EnvironmentalAudio`, `TarnishedMirror.shader`, `DigitalHumanEye.shader`): khử lỗi bóng CH07 trên gương Phòng 101 bằng PBR bạc thủy ngân; sửa triệt để tay xuyên màn hình & lỗi trắng bàn phím trên điện thoại 2012 `B01` sang thế cầm ngang lưng máy (`0 mm` chạm viền LCD) + bàn phím T9 đèn nền `512×384` trên `Sprites/Default`; nâng cấp mắt nâu trầm, tay tựa sổ cầm bút và cử chỉ mở lòng bàn tay `BOARD` của Y tá Lan; gắn tay trái 3D giữ bảng kẹp `F101` + khay gỗ 3D 5 đạo cụ không đè nhãn; hiển thị giấy nhắn chú Bảy trên phong bì 3D & khử lóa thư Lan 2005; tách 3 dấu ấn ánh sáng A/B/C tại `AP04`; tăng độ sâu mực sắt ướt theo nhánh của dư ảnh `B08`; bổ sung chớp gió mùa không tốn shadow đồng bộ sấm `B01`/`B07`, thang bất an điều tra Phòng 101 & kẹt cổng `WR05`, sảnh `B02` sạch HUD và sửa cướp kênh foley xúc giác.
- Đồng bộ Core `04–07` (`DEC-CH01-AAA-POLISH-01`, `CH01-POLISH-Q01–Q03`), `RELEASE-NOTES.md`, `INDEX.md`, `ch01-visual-overhaul-dossier.md` và `SHA256SUMS.txt` (`11/11`). Giữ nguyên 143/143 ID thoại, `dialogue_silent_exploration_runtime.json`, `Save Schema v7` và các human gate `TASK010`, `TASK026–028`.
- Bản thử Windows x64 D3D12 High `d82fcddd74ea` đạt `28/28` POV, `52/52` Module QA và `3/3` nhánh Input QA CH01 `RESULT=PASS` (19 tệp bằng chứng). [Hồ sơ đối chiếu](../graphics/ch01-visual-overhaul-dossier.md) · [Định danh build](../ch01r/evidence/ch01-aaa-run.json).

---

# 13/12/2026 · CH01 và đầu CH02 · DEC-CH01-HANDOVER-01

- Cập nhật Core 01, 02, 04, 05 và 06 về định hướng sau khi ký, đối chiếu tại giường, câu hỏi ở ghế trống và cách đọc lại bên cạnh vật chứng tìm được ở CH02. Giữ quyền ký ngay, ký tay và sửa phiếu.
- Ghi Core 07 tại Decisions, Research R121–123, Events, Locations, Backlog, QA CH01-HANDOVER-Q01–Q05 và Changelog. Không đổi 143 ID thoại, JSON, vật chứng, cổng tiến độ hay cấu trúc save v7.
- Windows Player `afef1065f8ca` dùng lại cảnh. Sửa cách đo đèn trong QA để đối chiếu cả ba trạng thái với ánh sáng gốc của phòng. [Hồi quy](../ch01r/evidence/ch01-handover-module.txt) · [Ba lượt chơi bằng đầu vào mô phỏng](../ch01r/evidence/ch01-handover-input.txt) · [Định danh bản thử](../ch01r/evidence/ch01-handover-run.json).

---

# 12/12/2026 · TASK007 và TASK009 · CH01-UX

- Cập nhật Core 01, 04, 05 và 06 về T11, cửa STAFF, đọc gần AN02, ánh sáng, quan sát AP04 và phụ đề D19/PA04. Thực thi phần mực F101 của DEC-V48-NARRATIVE-POLISH-01. Giữ các điều kiện ký đã chốt.
- Ghi Core 07 tại Backlog, Assets, Locations, Decisions, QA, Research và Changelog. Không đổi trạng thái task, canon, mặt bằng, ID thoại, JSON thoại hay schema save v7.
- Bản thử `6ca09dc273e2` dùng lại cảnh. [Đối chiếu kết quả và giới hạn](../graphics/ch01-visual-overhaul-dossier.md) · [Bằng chứng](../ch01r/evidence/ch01-ux-run.json).

---

# 12/12/2026 · Cụm 1 (DEC-V48-NARRATIVE-POLISH-01)

Đã cập nhật thiết kế canon, dàn cảnh CH07/CH08, công văn END04, ba prop tùy chọn và thoại trong Core 01–07. V48-NP-Q01–Q06 chờ build ứng viên. Chi tiết ứng cứu và nguồn hồ sơ vẫn theo TASK027/028. [Sổ quyết định và QA](07_Production_Database.xlsx)

---

# 11/12/2026 · Đại tu Lan ở AN01 (DEC-AN01-LAN-PERF-01)

- Làm lại chân tóc, vật liệu da và mắt, nếp áo và diễn xuất của Lan khi ghi sổ, nhìn Minh và đưa tay ở pha 5 của AN01. Căn âm vị cho CH01-D03/D05/D07 trên WAV hiện hành.
- Core 04–07 cập nhật theo TASK007-A, AN01-LAN-A01, AN01-LAN-Q01/Q02 và R111–R118. Windows x64 642102781af3 đạt nhóm QA Lan và AN01 trên High D3D11. Đã kiểm 28 góc POV và 18 mốc AN01, gồm 00:21,50 của cử chỉ.

# 10/12/2026 · Tái thiết kế Cutscene AN01 Act 1 7 Pha & Đại tu Cánh tay – Chuyển động Minh Chuẩn AAA (`DEC-V48-AN01-AAA-01` & `DEC-V48-MINH-HANDS-AAA-01`)

- **`DEC-V48-AN01-AAA-01` (`AN01-V48-AAA-A01`, `AN01-V48-AAA-Q01`):** Tái cấu trúc toàn bộ `AnchorCinematicDirector.cs` (`RunAct1HorrorEnterB`), `AtmosphericHeightFog.shader` (`_CtccEyelidClose`, `_CtccFirewallWarp`), `CloseUpHeroPBR.shader` (`_CtccFirewallWarp`), `EnvironmentalAudio.cs`, `ZoneRegion.cs`, `HospitalScene.cs`, `HospitalAuthoring.{Art,Ch01Art,Expansion,RebirthTwo}.cs` và `HospitalGame.{cs,An01QA,An01Capture}.cs`: dựng `CTCC_LOC02_S1DoorWorking.fbx` (`tools/blender_assets/build_an01_s1door_working.py`) với cánh `S1Door_NorthLeaf` khớp bản lề đóng `22° → 0°`, tổng hợp 4 WAV 48 kHz nguyên bản (`tools/bake_an01_horror_audio.py`: `AN01_LedgerPickupDamp`, `AN01_As05FirewallOnset`, `AN01_LedgerDropCounterBrace`, `AN01_PenSetQuiet`, nâng kho lên `244/244 WAV PASS`), và dàn dựng cú máy 7 pha góc nhìn thứ nhất (0 teleport, chớp mí mắt giải phẫu `0,36 s` bọc lệnh `R → B CommitAsync()`, đủ 4 câu thoại `CH01-D03/D04/D05/D07` + khoảng lặng `0,80 s` cạnh đồng hồ `03:17`, rút hậu trường & đóng cửa sau quầy).
- **`DEC-V48-MINH-HANDS-AAA-01` (`MINH-HANDS-AAA-A01`, `MINH-HANDS-AAA-Q01`):** Xây dựng pipeline `tools/character_pipeline/build_minh_fp_arms.py` thay đôi tay trụ cũ bằng giải phẫu nam Việt Nam 33 tuổi thật MPFB 2.0.18 `hm08` CC0-1.0 (`CTCC_CHR_MinhHand_FP.fbx` `15.232` tris / `CTCC_CHR_MinhHand_Left_FP.fbx` `16.312` tris, 20 xương có `Minh_ForearmTwist`, `det = +1`), điêu khắc 3D gân duỗi/khớp/mỏm trâm trụ/tĩnh mạch, đóng gói riêng UV bàn tay + cẳng tay vào `2048²` `MinhHandSkin_*` (mật độ texel tăng `5,3×–25×`), dựng ống tay áo khoác chéo 2/2 hai lớp định hướng pháp tuyến tường minh + vách bịt trong + sơ-mi poplin ngà + cúc sừng (`MinhSleeve_*`) + đồng hồ cơ thép chải dây da cổ tay trái `03:14` (`MinhWatchSteel/Leather/Dial`), nâng cấp `DigitalHumanSkin.shader` (lobe keratin móng tay, vi hạt da `< 0,95 m`, giảm bóng khe nếp gấp, ánh mịn lông tơ) và nâng cấp cơ sinh học chuyển động trên `MinhSigningHandController.cs`, `MinhCutsceneHandsController.cs` & `HandItemPresenter.cs` (trục ngón cái xoay sấp `q1 * flexAxis`, góc duỗi cổ tay `-34°`, tay thuận dẫn trước `55–90 ms`, nén cổ tay `13 mm`, lò xo quán tính vận tốc góc bậc 2, vặn chìa 3 nhịp).
- **Nghiệm thu & Đồng bộ Core:** Build Windows x64 `ec405e99e4c5` (`3.906.914.110 bytes`, Dual-GI `649/649`) đạt **`48/48` QA PASS** trên cả `Medium D3D12` và `High D3D11`, probe `v36-wr05-bypass PASS`, **`244/244` WAV PASS**, soi mắt toàn bộ ảnh cận cảnh 1080p D3D12 (`01/03/04/05/09/12/13/14/15`) và xuất video review `act1.mp4` (`34.673.150 bytes`, `32,30 s`, `1.938` khung `1920×1080@60fps` H.264 High + AAC 48 kHz Stereo master **`-23,00 LUFS`**, `TruePeak = -10,63 dBTP`). Đồng bộ Core `02`, `04`, `05`, `06`, `07`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 14), `RELEASE-NOTES.md`, `ThirdPartyNotices.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`.

---

# 09/12/2026 · Bản sắc Kiến trúc, Nội thất & Đời sống Bệnh viện Việt Nam năm 2005 (`DEC-WORLD-13`)

- **`DEC-WORLD-13` / `TASK030-Q` (`R105–R110`, `WORLD-VN2005-A01`):** Nghiên cứu chuyên sâu 6 trụ cột kiến trúc, quy chế ngành Y, biểu giá BHYT, sinh hoạt nội trú, công nghệ văn phòng CRT và lịch âm-dương bệnh viện đa khoa Việt Nam năm 2005 (`18/11/2005 = 17/10 năm Ất Dậu`); sản xuất 100% nguyên bản sạch `AR03` gồm 9 bảng in 2005 + atlas 2048² + 36 biển men xanh dương (`#104286`) chữ trắng chữ thập đỏ + cân chỉnh vôi vàng đất Lớp B (`tools/bake_vn2005_hospital_prints.py`), và **3 bộ kit Blender 4.5 Cycles PBR** (`tools/blender_assets/campus_v2/build_vn2005_hospital_kits.py`: `CTCC_REAL_VN2005WardLife.fbx`, `CTCC_REAL_VN2005ClinicalOffice.fbx`, `CTCC_REAL_VN2005ArchSignage.fbx` — 24 sub-asset, 15 bản đồ PBR 2048² cặp B↔R `CAMPUS2_RealVN2005*`), mở rộng Thư viện 3 tầng (`schema v2.4.0`) lên **`300` Prefab (`1.162.731` tris) + `14` Room Presets / `36` tiểu mục / `314` thumbnail 3D / `227/227` FBX (`0` orphan)**.
- **Triển khai Bản sắc 2005 Toàn khuôn viên & Kiểm định Tự động (`HospitalAuthoring.VN2005Authenticity.cs`, `Art.cs`, `RealismOverhaul.cs`, `MainBlockClinical.cs`, `HospitalAuthoring.cs`):** Thay điều hòa treo tường phi thời đại ở buồng bệnh thường & sảnh chờ bằng 31 quạt treo tường 2 dây + 29 hộp số quạt trần 5 nấc; triển khai 5 mái tôn chống nóng khung thép, 13/13 gốc cây quét vôi trắng, 2 chốt vé gửi xe 500đ/1.000đ, Quốc kỳ sao vàng 5 cánh hai mặt (`UT-05` Lớp B), đèn huỳnh quang Lớp B cho 6 phòng khám K-B, 51 khung màn tuyn 4 cọc inox, 35 chiếu cói viền đỏ (`y=+0,722 m`), 17 cụm phích nước hoa văn 2L + cà mèn inox 3 tầng, 19 chồng ghế nhựa, 15 giường gấp người nhà, 7 ban công phơi đồ K-C, 7 khẩu hiệu đỏ-vàng, 8 bảng 12 Điều Y Đức (`QĐ 2088/BYT`), Biểu giá BHYT 2005 (`NĐ 95/CP`), cặp áp phích Sốt xuất huyết & TCMR, 4 máy tính CRT 15", 4 TV CRT 21", 5 bàn bác sĩ lót kính + ấm chè + sổ BHYT hồng, 11 ghế đẩu inox, 13 tủ thuốc gỗ kính xanh, 8 bình lọc nước sứ 20L, 3 bộ ấm chén tiếp khách và 16 lịch bloc 18/11/2005 (100% gắn tường/trụ đặc, 0 rò lọt vào `LOC03` Phòng 101); tích hợp `VerifyVN2005HospitalAuthenticity()` (`8/8`).
- **`WORLD-VN2005-Q01–Q04` & Đồng bộ Core:** Bản Windows x64 Pass-3 (`3.881.001.808 bytes`, `SHA-256 FBD073CA59C4...`, `DLL 9fe870c323b0`) đạt `8/8` `CTCC_VN2005_AUTH_SUMMARY PASS`, `12/12` `CTCC_BUILDING_ARCH PASS`, `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `CTCC_INTERIOR_CHECK PASS`, `300/300` & `314/314` `CTCC_PROP_LIBRARY_VERIFY PASS`, `227/227` FBX (`0` orphan), `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`49/49` nhóm), soi mắt 3 vòng ảnh 1080p sạch 100% và benchmark 1080p Medium D3D12 `passed=True` (`3.758` khung, `mean 64,6 FPS / 15,48 ms`, `median 63,0 FPS / 15,86 ms`, `p95 19,16 ms`, `draws p50 782`, `RAM` đỉnh `3.237 MiB`). Đồng bộ Core `03`, `05`, `06`, `07`, `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/vn2005-qa-summary.txt)

---

# 09/12/2026 · Rà soát Toàn vẹn Kết cấu & Nâng cấp Công trình Bệnh viện Hoàn chỉnh (`DEC-WORLD-12`)

- **`DEC-WORLD-12` / `TASK030-P` (`R101–R104`, `WORLD-ARCH-INTEGRITY-A01`):** Rà soát mã dựng & 24 góc X-quang trung tính toàn bộ 6 khối (`K-A..K-F`) + Sân sáng + hầm `B1`; dựng & bake Cycles PBR 3 FBX mới (`tools/blender_assets/campus_v2/build_hospital_arch_upgrade_kit.py`: `CTCC_ENV_MainEntrancePortal_1987.fbx`, `CTCC_ENV_ClinicEntrancePortal_2002.fbx`, `CTCC_REAL_HospitalArchKit.fbx` 12.376 tris / 8 sub-asset + 5 bản đồ 2048² cặp B↔R `CAMPUS2_RealArchKit_*`), mở rộng Thư viện 3 tầng (`schema v2.3.0`) lên **`276` Prefab + `12` Room Presets / `36` tiểu mục / `288` thumbnail 3D / `224/224` FBX (`0` orphan)**.
- **Sửa 16 lỗi xây dựng + 5 tinh chỉnh Pass-2 & Mô-đun Kiến trúc Hoàn chỉnh (`HospitalAuthoring.BuildingArchitecture.cs`, `Campus.cs`, `Expansion.cs`, `CampusV2.cs`, `MainBlockClinical.cs`, `Art.cs`, `RealismOverhaul.cs`, `HospitalAuthoring.cs`):** Mở thông trời 100% Sân sáng (dời tường 3F Đông `z=14,12` + kín mặt Bắc), cắt cỏ & xây kín lồng thang ngầm `S2`, bịt các lỗ hở bao che 1F Tây (`7 m`), 1F Tây Bắc (`2 m`), lõi Bắc K-A (`2 m` × 2 tầng), góc Đông Nam K-A (`0,40 m`), vách Đông `KA-108E1` (`20 cm`), hố dốc nhà xác Tây, sàn/trần Đông Sân sáng 2F/3F và chu vi 3F quanh `LOC07/08`; khoét sàn thang `K-C` 2F/3F & mở thang nội bộ `K-B`/`K-E`; thông giếng thang cáng đủ 3 tầng + Tum phòng máy mái + Tum thang `S1`/`K-C`; thêm 32 đoạn lan can mái + mũ bê tông, 4 công-xôn console 3F Tây, 9 cửa kính đôi sảnh/cầu nối, 2 cụm tam cấp + ram dốc xe lăn `1:12`, 23 cửa lâm sàng có ô gió (biển phòng `+2,82 m`), ống thoát mưa thông tầng + rãnh song gang, bản đáy nghiêng BTCT + tường má + tay vịn áp tường cầu thang; tích hợp kiểm định tự động `VerifyBuildingArchitecture()` (`12/12`).
- **`WORLD-ARCH-Q01–Q04` & Đồng bộ Core:** Bản Windows x64 Pass-2 (`3.794.695.784 bytes`, `SHA-256 FBD073CA59C4...`, `DLL 9fe870c323b0`) đạt `12/12` `CTCC_BUILDING_ARCH PASS`, `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `CTCC_INTERIOR_CHECK PASS`, `276/276` & `288/288` `CTCC_PROP_LIBRARY_VERIFY PASS`, `224/224` FBX (`0` orphan), `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`49/49` nhóm), soi mắt 2 vòng × 34 ảnh 1080p sạch 100% và benchmark 1080p Medium D3D12 `passed=True` (`3.442` khung, `mean 58,4 FPS / 17,14 ms`, `p95 20,95 ms`, `draws p50 775`, `RAM` đỉnh `3.199 MiB`). Đồng bộ Core `03`, `05`, `06`, `07`, `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/arch-integrity-qa-summary.txt)

---

# 09/12/2026 · Hoàn thiện Lâm sàng & Cơ sở Hạ tầng 4 Tầng Khối chính K-A (`DEC-WORLD-11`)

- **`DEC-WORLD-11` / `TASK030-O` (`R95–R100`, `WORLD-MAINBLOCK-A01`):** Nghiên cứu chuyên sâu 6 bộ quy chuẩn bệnh viện tuyến huyện VN (`TCVN 4470/9213`, `QĐ 1895/2032`, `TT 08/1999`, `TCVN 8022-1 / ISO 7396-1`, `TT 18/2009 & QĐ 3671`, `TCVN 2622:1995`); dựng & bake Cycles PBR 2 bộ kit mới (`tools/blender_assets/campus_v2/build_mainblock_clinical_kits.py`: `CTCC_REAL_MainBlockClinical.fbx` 16.618 tris / 10 sub-asset & `CTCC_REAL_MainBlockInfra.fbx` 7.098 tris / 12 sub-asset, 10 bản đồ PBR 2048² cặp B↔R `CAMPUS2_RealMain*`), atlas 16 bản in + 3 áp phích BYT + 27 biển men phòng (`tools/bake_mainblock_clinical_prints.py`), mở rộng Thư viện 3 tầng lên **`266` Prefab + `12` Room Presets / `36` tiểu mục / `278` thumbnail 3D / `221/221` FBX (`0` orphan)**.
- **4 tầng Khối chính K-A & Kỹ thuật (`HospitalAuthoring.MainBlockClinical.cs`, `Art.cs`, `CampusV2.cs`, `Lighting.cs`, `RealismOverhaul.cs`, `HospitalPropLibraryBuilder.cs`, `HospitalScene.Performance.cs`):** Hoàn thiện toàn bộ không gian 1F (`KA-102W` Tiêm–Thay băng, `KA-101W` Sảnh thang máy cáng, `KA-103W` WC/Sluice/Đồ sạch, `KA-KD-LINK`, `KA-107N`, `KA-108*` + hạ tầng vi mô lõi 1F sạch Bed 4 alcove), 2F Khoa Nội Tổng hợp (`P.201–P.207`, Trạm Điều dưỡng 16 buồng + Tủ thuốc Độc A–B, Thủ thuật, Phòng Bác sĩ + Hộp đọc phim 4 khoang, Sluice, Trực ĐD), 3F (`KA-301` Hội trường Giao ban–Hội chẩn, Phòng Trưởng khoa, `KA-302` Kho Bệnh án 1987–1999, `KA-303` Phòng Trực Bác sĩ, Kho Dự phòng) và B1 (`LOC09` ZVB/tủ điện/quạt/đèn sự cố, `LOC10` vệ sinh Đại thể); nâng Dual-GI lên **`649/649` probe**, thu hẹp `RenderBudgetBucket.Emergency` đúng hộp `LOC04`, và gia cố atomic write chống lỗi khóa thumbnail Windows.
- **`WORLD-MAINBLOCK-Q01–Q04` & Đồng bộ Core:** Bản Windows x64 `9fe870c323b0` (`3.759.148.428 bytes`) đạt `CTCC_PROP_LIBRARY_VERIFY PASS` (`266/266`, `12/12`, `278/278`), `LIBRARY VALIDATE PASS` (`221/221` FBX, `0` orphan), `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `VerifyHospitalInteriorDetails PASS`, `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`49/49` nhóm), soi mắt 2 vòng × 63 ảnh 1080p sửa sạch 8/8 lỗi vòng 1 và benchmark 1080p Medium D3D12 `passed=True` (`wall_ms` mean `16,42 ms / 60,9 FPS`, `p50 17,10 ms`, `draws p50 767`, `LOC03 72,3–97,4 FPS`, `LOC04 68,0 FPS`). Đồng bộ Core `03`, `05`, `06`, `07`, `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/mainblock-ka-qa-summary.txt)

---

# 08/12/2026 · Nâng cấp Toàn diện Tiếng Bước Chân Minh Chuẩn Cơ sinh học & Đàn nhớt (`DEC-AUDIO-AAA-03`)

- **Động cơ Bước chân Vật lý Đàn nhớt & 8 Biến thể/Bề mặt (`tools/master_aaa_audio_overhaul.py`, `tools/audit_audio_quality.py`):** Thay tổng hợp bước chân bùng nhiễu cũ bằng mô hình đế cao su đàn nhớt 2 nhịp (`Gamma pulse` + bộ cộng hưởng RLC bậc 2 + chuyển trọng lượng gót→mũi `72–106 ms` + phản xạ sớm mặt sàn `1,62 m` + lọc che khuất cơ thể `3,65 kHz`), mở rộng đủ 6 chất liệu lên **8 biến thể/bề mặt** (`+24 WAV` `CH01_Step_*_{5..8}.wav`, tổng **54 WAV bước chân** / **240 WAV toàn kho**, giữ nguyên `36/36` VO `DEC-VO-01`), master về **`−34,0..−33,0 LUFS`**, trọng tâm phổ **`626..1.319 Hz`**, năng lượng `2–6 kHz ≤ 3,5%` (**240/240 WAV audit PASS**).
- **Sải chân Cơ sinh học, Khóa Head-Bob 1:1 & Hòa âm Cận trường (`FirstPerson.cs`, `EnvironmentalAudio.cs`, `HospitalAuthoring.cs`, `HospitalGame.QA.cs`):** Hiệu chỉnh `WalkStrideMeters = 1,16 m` (`~1,90 bước/s`), `RunStrideMeters = 1,52 m`, `CrouchStrideMeters = 0,90 m`, đồng bộ `bobPhase` 1:1 với nhịp bước; tách child `FootstepEmitter` + `AudioLowPassFilter` theo tư thế (`2.400 / 4.800 / 8.200 Hz`, xóa sạch cảnh báo `Only custom filters`); nạp đủ 48 biến thể với bộ nhớ 3 bước không lặp, hệ số đi bộ êm `0,18` (~26 dB dưới VO), bất đối xứng chân trái/phải (`±1,4%` pitch, `±0,09` pan) và tự tối ưu `240/240` `AudioImporter` khi dựng Windows; gia cố `WaitForApplied` / `VerifyPhase3Ch06ToCh08FinaleSuite` tránh race lưu bất đồng bộ.
- **`AUDIO-AAA-MIX-Q01` & Đồng bộ Core:** Bản Windows x64 (`3.728.242.684 bytes`, `DLL 6fd79538a6db`) đạt **`verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`49/49` nhóm)** với 0 cảnh báo `Only custom filters` và 0 lỗi ngoài dự kiến. Đồng bộ Core `05`, `06`, `07`, `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`.

---

# 08/12/2026 · Đại tu Toàn diện Hệ thống Âm thanh Kinh dị Chuẩn AAA (`DEC-AUDIO-AAA-02`)

- **Động cơ Tổng hợp Vật lý & Master ITU-R BS.1770-4 (`tools/master_aaa_audio_overhaul.py`, `tools/audit_audio_quality.py`, `tools/bake_ch01_aaa_audio.py`):** Nghiên cứu chuẩn âm thanh kinh dị AAA (`Core 07/Research` `R93–R94`: Sony ASWG-R001, ITU-R BS.1770-4, SH2R/RE7/RE2R/Amnesia: The Bunker/Alien: Isolation/Dead Space A.L.I.V.E.); tái tổng hợp & master **153 tệp WAV phi-VO** + bổ sung **27 tệp foley xoay vòng 3 biến thể** (`CTCC_Foley_*_1..3.wav`) = **180 WAV 48 kHz mono** thuần NumPy (`AR03`, giữ nguyên `36/36` VO theo `DEC-VO-01`), đạt **216/216 PASS** (`AMBIENCE_LOOP −38,5..−33,5 LUFS`, `SOMATIC_LOOP −37,0..−31,1 LUFS`, `FOOTSTEP −28,2..−27,0 LUFS` / trọng tâm `670..2.055 Hz`, true-peak `≤ −2,0 dBTP`, 0 sóng sin đơn tần, 0 vết cắt vòng lặp).
- **Bộ trộn 6 Bus Phòng thu, Âm học 3D & Sửa Lỗi Mỏi Tai A.L.I.V.E. (`HospitalAudioMixer.cs`, `EnvironmentalAudio.cs`, `VoiceDirector.cs`, `HorrorExperienceDirector.cs`, `InteractableRig.cs`, `FirstPerson.cs`, `Protocol.cs`, `HospitalGame.Pages.cs`, `HospitalAuthoring.Lighting.cs`, `HospitalAuthoring.RebirthTwo.cs`):** Triển khai `HospitalAudioMixer` (6 bus, taper logarit, 7 snapshot, sidechain VO 80/680 ms, 3 hồ sơ dải động `WideHeadphones`/`BalancedSpeakers`/`NightQuiet` tương thích Save v7) + `HospitalMasterLimiter` không GC; nâng cấp toàn bộ nguồn 3D sang `AudioRolloffMode.Custom` nghịch đảo bình phương + lọc chắn tường/kính `10 Hz` cho cả 25 `RoomLoop` và spatial VO + 12 `AudioReverbZone` hiệu chỉnh `User` + tối ưu tự động `216/216` `AudioImporter` qua API chính thức; sửa lỗi `Mathf.SmoothStep` trong `HorrorExperienceDirector.cs` để 4 kênh thân thể hoàn toàn im lặng khi khám phá bình tĩnh.
- **`AUDIO-AAA-MIX-Q01` & Đồng bộ Core:** Bản Windows x64 (`3.727.493.964 bytes`, `DLL f3747508ab67`, 9 additive scenes, `558/558` Dual GI, `72/72` `CTCC_HOSPITAL_DIMENSIONS`) đạt **`verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`49/49` nhóm)** gồm `AUDIO-AAA-MIX-Q01 PASS`, `AU01 PASS`, `CH01-AAA-HORROR PASS`, `HORROR-EXP PASS`, `AUDIO-UX-ID PASS` và `VO-SILENT-Q01 PASS`. Đồng bộ Core `05`, `06`, `07`, `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`.

---

# 08/12/2026 · Đăng ký đề xuất lượt đi buồng 101 (DEC-CH01-F101-ROUND-01)

- Core 07/Decisions ghi `DEC-CH01-F101-ROUND-01` ở trạng thái **Chờ duyệt**. Đề xuất thuộc `TASK007-B/C` và cần bản dựng thử, playtest `TASK010` cùng review `TASK026/028`.

---

# 08/12/2026 · Hoàn thiện chi tiết nội thất An Sinh

- `DEC-WORLD-10` / `TASK030-N` thêm 48 cụm lưới chi tiết tại các buồng bệnh, khu cấp cứu, kho hồ sơ, khu xét nghiệm, hành lang, khu giặt và B1. Cập nhật vật liệu gạch bông, độ đọc ánh sáng B và decal theo vị trí sử dụng trong hai lớp.
- Core 03, 05, 06 và 07 ghi công năng, vật liệu, cách dựng cảnh và kết quả nhóm `WORLD-CLOSEUP-Q01–Q03`. [Bản ghi QA](../campus/evidence/hospital-closeup-qa.txt)

---

# 08/12/2026 · Quy hoạch Đường xá, Cảnh quan & Khu phố 4 Mặt Quanh Bệnh viện An Sinh (`DEC-WORLD-09`)

- `DEC-WORLD-09` và `TASK030-M`: Nghiên cứu chuyên sâu 7 chuẩn đô thị & giao thông Việt Nam (`Core 07/Research` `R84–R90`); dựng & bake Cycles PBR **7 bộ kit ngoại cảnh đô thị mới** (`tools/blender_assets/neighborhood/build_neighborhood_kits.py`, 7 `.blend` + 7 FBX `CTCC_URBAN_*` + 35 bản đồ `URBAN_*` cặp B↔R), bề mặt vỉa hè terrazzo `SidewalkTileR/B`, 4 mẫu vạch đường `QCVN 41:2012` Alpha-Cutout, 8 biển cửa hiệu mới `Sign_Shop_9..16`, `urban_street_signs_atlas.png` (`tools/bake_neighborhood_surfaces.py`) và 2 vòng lặp âm thanh phố đêm 48 kHz (`tools/bake_neighborhood_audio.py`: `Urban_DistantTownNight_R/B.wav`).
- Tích hợp `HospitalAuthoring.Neighborhood.cs` cùng cập nhật `Campus.cs`, `Art.cs`, `Lighting.cs`, `HospitalScene.Performance.cs`, `HospitalGame.Loc02Shots.cs`, `HospitalGame.QA.cs`: mạng lưới 4 tuyến đường kết nối (Phố An Sinh `256 m`, Phố Hông Tây/Đông `252 m`, Đường Bắc An Sinh `256 m` nối Cổng `G4`), 3 ngõ dân sinh (`Ngõ 14` sâu `56 m`), `65+` công trình 2 tầng chiều sâu, nhà chờ xe buýt `04/11`, cổng chào `NGÕ 14 PHỐ AN SINH`, 21 cột điện + dây võng, 31 cây trồng chuẩn hố cây `TCXDVN 362`, đời sống vỉa hè & xe đỗ, mở rộng vòng chân trời `152 m` + culling 4 mặt phòng kín, và mở rộng Thư viện lên **244 Prefab + 10 Room Presets (`36` tiểu mục, `254` thumbnail 3D, `219/219` FBX 0 orphan)**.
- `WORLD-NEIGHBORHOOD-Q01–Q04`: Bản Windows x64 `e8c96aed41bf` đạt `CTCC_PROP_LIBRARY_VERIFY PASS` (`244/244`, `10/10`, `36 subFolders`, `254/254 thumbs`), `LIBRARY VALIDATE PASS` (`219/219 FBX`, `0 orphan`), `72/72` `CTCC_HOSPITAL_DIMENSIONS`, Dual-GI `558/558`, `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (`48/48` nhóm), soi mắt 3 vòng 35 ảnh 1080p R/B/N và benchmark 1080p Medium D3D12 `passed=True` (`wall50=16,18 ms / 61,8 FPS`, `mean=15,56 ms / 64,3 FPS`, `gpu50=15,93 ms`, nội thất `72–108 FPS`). Đồng bộ Core `03`, `05`, `06`, `07`, `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/neighborhood-qa-summary.txt)

---

# 08/12/2026 · Hệ thống Thư mục Quản lý Khoa học 3 Tầng & Trình duyệt Trực quan Vật dụng Bệnh viện (`DEC-WORLD-08`)

- `DEC-WORLD-08` và `TASK030-L`: Nâng cấp `Prototype/Assets/CTCC/Art/Library/` thành cấu trúc 3 tầng chuẩn Studio (`00_Catalog_Index/HospitalPropLibrary.asset` + 8 danh mục → 32 tiểu mục `01A..08D` + `09_Room_Presets` → 3 tiểu mục `09A..09C` = **35 thư mục con**, dọn sạch 238 Prefab phẳng cũ, sửa góc xoay nội bộ sang `Quaternion.identity` khớp trục `+Z` bản địa); xây dựng bộ render 3D URP xuất **238/238 ảnh thumbnail 256×256 chính diện** (`bad_or_blank=0`), cửa sổ Unity Editor `HospitalPropLibraryWindow.cs` (`CTCC -> Library -> Hospital Asset Manager`), công cụ `tools/build_hospital_library_portal.py` và kho quản trị `docs/campus/hospital-library/` (`catalog.html` offline, `inventory.csv`, `governed-non-library.csv`, `manifest.json` schema v2.0.0, `by-category/` 10 JSON, `by-room/` 25 loại phòng), truy vết 100% `212/212` FBX ↔ `.blend` ↔ script dựng `.py` (`0` orphan).
- `WORLD-LIBRARY-Q04–Q05`: Bản Windows x64 `6f5ff9906fa2` (`3.460.772.195 bytes`) đạt `CTCC_PROP_LIBRARY_VERIFY PASS` (`228/228`, `10/10`, `35 subFolders`, `238/238 thumbs`), `LIBRARY VALIDATE PASS`, `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `VerifyHospitalInteriorDetails PASS`, Dual-GI `558/558` và `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (48/48 nhóm). Đồng bộ Core `03`, `05`, `06`, `07`, [Cẩm nang Thư viện](../campus/hospital-prop-library-guide.md), `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/hospital-library-qa.txt)

---

# 08/12/2026 · Nghiên cứu Chuyên sâu & Thư viện Vật dụng – Nội thất Bệnh viện Chuẩn hóa Tái sử dụng (`DEC-WORLD-07`)

- `DEC-WORLD-07` và `TASK030-K`: Nghiên cứu chuyên sâu 6 bộ quy chuẩn bệnh viện tuyến huyện VN (`Core 07/Research` `R78–R83`: `QĐ 1895/1997`, `QĐ 437/2002`, `TCVN 4470/9213/6913`, `QĐ 43/2007`, WHO); dựng & bake Cycles PBR bộ 8 đạo cụ chuẩn Bộ Y tế `CTCC_REAL_MedicalStandardKit.fbx` (`14.172 tris`, 5 bản đồ 2048² `CAMPUS2_RealMedStd_*`, atlas nhãn 4×4 `labels_moh_standard_atlas.png` sạch `AR03`); xây dựng kiến trúc Thư viện 2 lớp Zero-Breakage gồm **228 Prefab Unity chuẩn hóa** (`Assets/CTCC/Art/Library/01..08`, đo thực tế Unity `1.010.605` tris) + **10 Cụm Phòng `09_Room_Presets/`** + `HospitalPropLibraryAsset.cs` / `HospitalPropMeta.cs` / `HospitalPropLibraryBuilder.cs` + `HospitalPropLibrary.asset` + API `PlaceLib("LIB-...")` triển khai trực tiếp trên `LOC02/04/K-B/K-C/K-D/K-F` + CLI `tools/hospital_library_tool.py` (`212/212` FBX quản trị 100%, `0` orphan).
- `WORLD-LIBRARY-Q01–Q03`: Bản Windows x64 `8ef187224399` (`3.460.789.341 bytes`) đạt `LIBRARY VALIDATE PASS` (`228/228` Prefab & measured, `10/10` Presets, `212/212` FBX `0` orphan), `CTCC_PROP_LIBRARY_VERIFY PASS`, `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `VerifyHospitalInteriorDetails PASS`, Dual-GI `558/558` R/B, `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS` (48/48 nhóm), và soi mắt 2 vòng 1080p (sửa vị trí Hòm thư góp ý K-C/K-B lên tường đặc và hướng Nồi hấp/ECG K-D). Đồng bộ Core `03`, `05`, `06`, `07`, [Cẩm nang Thư viện](../campus/hospital-prop-library-guide.md), `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/hospital-library-qa.txt)

---

# 07/12/2026 · Nâng cấp Toàn diện Độ chân thực Nội thất & Cơ sở vật chất Bệnh viện An Sinh (`DEC-WORLD-06`)

- `WORLD-REALISM-Q04` chỉnh bản Blender/FBX và năm bản đồ PBR của bàn xét nghiệm, cùng 16 vị trí máng T8 trong trình sinh cảnh và `Campus_Interiors.unity`. Core 05 ghi cấu tạo, Core 07 ghi xác minh và nguồn ảnh tham chiếu R77. [Ảnh và kết quả](../campus/an-sinh-campus-v2-acceptance-report.md#tinh-chỉnh-bàn-xét-nghiệm-và-máng-đèn)

- `DEC-WORLD-06` và `TASK030-J`: Nâng cấp toàn bộ 15 cụm `CTCC_INTERIOR_*` sang bake Cycles PBR thực thụ (75 bản đồ `CAMPUS2_Int*`, gương bạc mờ, gạch 3D, nhãn tiếng Việt rõ nét); dựng mới 5 kit `CTCC_REAL_*` gồm 31 sub-asset (25 bản đồ `CAMPUS2_Real*` 2048² + 9 tờ in bệnh viện gốc tại `tools/bake_hospital_realism_prints.py`); nâng cấp chi tiết 6 bộ thiết bị `CTCC_PROP_*`; bổ sung vi hạt 2 tầng `< 4,0 m` trong `HospitalSurface.shader`; viết `HospitalAuthoring.RealismOverhaul.cs` phủ 176+ cụm prop sống động, dầm BTCT trần, phào chân tường, chỉ ốp gỗ `1,15 m`, bóng tiếp xúc, vệt phong hóa R và đèn thực dụng trên toàn bộ `LOC01–12`, `P.102`, `K-B..K-F` và sân viện.
- `WORLD-REALISM-Q01–Q03`: Bản Windows x64 `c54284e10143` (`3.429.075.085 bytes`) đạt `72/72` `CTCC_HOSPITAL_DIMENSIONS`, `VerifyHospitalInteriorDetails PASS` (`assets=15 fixed=47 B=32 solidColliders=17`), Dual-GI `558/558` R/B, `verify_windows.ps1` D3D12 Medium 1080p `RESULT=PASS`, và soi trực quan 92 ảnh 1080p (B/R/N) xác nhận sạch 9/9 lỗi tinh chỉnh vòng 2. Đồng bộ Core `03`, `05`, `06`, `07`, `ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. [Bằng chứng theo build](../campus/evidence/hospital-realism-qa.txt)

---

# 07/12/2026 · Nội thất vận hành An Sinh

- `DEC-WORLD-05` và `TASK030-I`. Tạo 15 mesh gốc và atlas vật liệu R/B. Cập nhật năm scene cộng tải, bổ sung đồ dùng theo lớp và giới hạn culling tại K-F.
- `WORLD-INTERIOR-Q01–Q03`. Kiểm 46 khung Medium D3D12 và 18 khung High D3D11, hai dải đi Phòng 102 và 48/48 nhóm Module QA Windows trên build `92ff283eeea5`. [Bằng chứng theo build](../campus/evidence/hospital-interiors-qa.txt)

---

# 07/12/2026 · Tái thiết kế Toàn diện Phiếu F101 — "Nghi lễ Bàn giao / The Complicity Clipboard" (`DEC-V47-F101-REBIRTH-01`)

- **Xóa sạch giao diện trắc nghiệm & Xây dựng Nghi lễ Bàn giao 3D (6 Trụ cột):** Viết mới toàn bộ `DiegeticAn02Surface.cs` (3 RenderTexture: mặt giấy `F101.png` gốc `1024×1360` không `DecisionBox`, kẹp đối chiếu tài liệu thật `768×1040` + kẹp ghim thép 3D + dãy mép giấy `AS-05B`/`Giường 02`/`Giường 03`/`Quy chế`/`TB-101`/`Sổ ca`, khay dụng cụ gỗ 5 món `1024×160`), nâng cấp `DiegeticInkGraphic.cs` (gạch chéo đúp, khung vẽ tay, mũi tên nối sai lệch, gạch đúp chì, chữ số viết tay `0–9`) và `MinhSigningHandController.cs` (6 công cụ MPB, ký kéo tay `ManualSign` dừng giữa nét, ấn dấu gỗ `ManualStamp` nén `0,55 s`, run tay thân thể `SomaticTremor01` tắt ở `ReducedMotion`, hạ bảng `PeekBlend`).
- **Góc máy Phòng 101 sống, Ký/Đóng dấu theo nhánh, `EX01` bút chì & Thống nhất CH02/CH06:** Tái cấu trúc `HospitalGame.An02Clipboard.cs`, `AmbientDreadDirector.cs` (`SetF101RitualActive`), `HospitalGame.F101.cs`, `HospitalGame.World.cs` và `HospitalGame.ChapterSix.cs`: góc máy 3/4 tại `AP04` nhìn Đông vào Phòng 101 và rèm Giường 4 (~36% màn hình sống) + `[RMB]`/`[V]` Liếc qua vai; Lời phê Lâm sàng 2 ô ánh xạ 1-1 đủ 5 `HypothesisService.F101Claims` kèm `SilentThoughtSubtitle` (`0` VO mới); dấu chìm ma `"07:40 · AS-05-00"` thoáng `0,42 s` (nhánh A), làm chậm quạt trần (nhánh B), run tay + sụt áp đèn tuýp + thoáng xanh mưa 2012 (nhánh C); dòng bút chì lề `EX01 (03:17)` trực tiếp trên `F101`; thống nhất `CH02` qua bảng kẹp 3D giữ Vết mực lần 1 và mở gương đối chiếu 3D `CH06 AN06` đặt `F101` thực tế của Minh cạnh `E01-B (07:40)`.
- **Nghiệm thu & Đồng bộ Core:** Bổ sung Suite #48 `VerifyF101RebirthV47Suite()` (`F101-V47-Q01..Q06`) và cập nhật `Phase25QA`/`InputQA`/`PovCapture`. Build Windows x64 `f5a69025ae56` (`3.219.114.880 bytes`) đạt **`48/48` Module QA PASS (`EXIT=0` trên cả `High D3D11` và `Medium D3D12`)**, xác minh Shipping strip `csc /define:CTCC_SHIPPING_BUILD` exit 0 (`−532.480 bytes` / `−27,7%` DLL) và kiểm duyệt mắt 100% trên 5 ảnh 1080p High D3D11 (`p25-an02-3d-surface`, `f101-v2-live-ward-audit`, `f101-v2-shoulder-peek`, `f101-v2-branch-a-phantom0740`, `f101-v2-ch06-e01b-mirror`). Đồng bộ Core `01`, `04`, `05`, `06`, `07` (`+DEC-V47-F101-REBIRTH-01`, `+F101-V47-A01`, `+F101-V47-Q01..Q06`, `+v3.6.2-F101-REBIRTH`), `RELEASE-NOTES.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`.

---

# 07/12/2026 · Giai đoạn P3 — Hoàn thiện Mạch Cuối CH06–CH08, 4 Kết cục (`END01–END04`) & Post-Credit `Cơ sở 02` (`DEC-V46-P3-CH06-CH08-FINALE-01`)

- **Domain, Save v7 & Cổng G06–G08:** Tạo mới `ChapterSix.cs`, `ChapterSeven.cs`, `ChapterEight.cs`; mở rộng `Protocol.cs` (`EvidenceRegistry` `E01`/`E06`/`E10b`/`PROP-HD03`/`PROP-XK12` trong khi khóa vĩnh viễn `E08` non-exportable, `GateService` `H01`/`H02Verified`/`H08`/`G06`/`G07`/`G08`, `SafeCheckpoints` `CH06–CH08` → `AP11`/`AP12`/`AP13`), `AtomicSaves.Valid` (mở khóa `CH06–CH08` & `CH06-PU01`/`CH07-PU01`/`CH07-PU02` giữ nguyên khóa biên `CH01–CH05` và cấm `s.Has("E08")`), `RegionStreamer.cs` (`AP12`/`AP13`) và `SceneAnchorRegistry.cs` (+9 anchor P3 → **49** Transform neo).
- **Nghệ thuật, Shader & Không gian LOC08/11/12:** Tạo `tools/bake_p3_documents.py` sinh **7 tài liệu tiếng Việt `1024×1448`** sạch `AR03` (bổ sung fallback `Resources.Load` trong `HospitalGame.Image()` + `RefreshObjective()` cho `CH06–CH08`); viết shader URP gốc `TarnishedMirror.shader` (`CTCC/TarnishedMirror`, bóng áo blouse 2005 + 5 tầng vết nứt hướng tâm + `_ReducedMotion`) và `DiegeticMirrorConfrontation3D.cs`; dựng `AN06_BAY_BOX` tại `LOC08`, `AN07_DOOR` + `CH07_MIRROR` + 5 chốt tường lửa + `CH07_M_WindowStage` + `CH07_SYMBOLIC_KEY` + cửa vật lý động `loc12GateBlocker` tại `LOC11` (NavMesh thông `AP08 → AP12 → AP13`), và 12 giường + tủ đầu giường Giường 12 + `CH08_BAY_BAG` + `AN08_DESK` + `CH08_LAN_ECHO` tại `LOC12`.
- **Runtime CH06–CH08, 4 Ending & Post-Credit Độc quyền `END04`:** Triển khai `HospitalGame.ChapterSix.cs` (`E06` giấy, `E01-A/B` lật 2 mặt 3D + xung nhiễu B/R, `PROP-HD03`, `E10b`, `PZ08`, sửa công bằng `F101`, `H08`, báo động `B06` & truy đuổi Hunter dừng tại `LOC11` mà vẫn giữ `LOC11` nguy hiểm ở `CH04–CH05`, cổng `G06`), `HospitalGame.ChapterSeven.cs` (`PZ09` 6 mốc từ `02:58`, Ký ức `M` 3 đoạn + Skip parity lưu `E08` nội tâm, `PT04` + đối chất 5 vòng `PZ10` trên Gương ố 3D, Chìa khóa biểu tượng mở `G07`), và `HospitalGame.ChapterEight.cs` (dạo 12 giường `C12` khuyết danh, `PT06` tự gộp `PROP-XK12`, đối thoại Lan lưu mốc chơi lại `CH08-CP02`, bàn `AN08` 2 bước Xem trước `ExportManifest` cho `END01–END04`, `WR05` mở cổng `G08`, và Cảnh Sau Credit `Cơ sở 02` độc quyền `END04`).
- **Nghiệm thu & Đồng bộ Core:** Đồng bộ Core `01`, `02`, `04`, `05`, `06`, `07` (`+DEC-V46-P3-CH06-CH08-FINALE-01`, `+P3-FINALE-A01`, `+P3-Q01..Q08`, `+v3.6.2-P3-FINALE`), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Build Windows x64 `9966b26b7f7f` (`3.221.284.900 bytes`) đạt **`47/47` Module QA PASS (`EXIT=0` trên cả `High D3D11` và `Medium D3D12`)**, xác minh Shipping strip `csc /define:CTCC_SHIPPING_BUILD` exit 0 (`−602.624 bytes` / `−32,1%` DLL) và soi mắt xác minh 4 ảnh High D3D11 (`p3-ch06-e01b-flip-3d`, `p3-ch07-mirror-pz10`, `p3-ch08-loc12-beds`, `p3-post-facility02`).

---

# 07/12/2026 · Giai đoạn P2 — Tái cấu trúc Kiến trúc, Tương tác 3D Diegetic CH03–CH05 & Nâng cấp Kinh dị/AI (`DEC-V45-P2-DIEGETIC-REFACTOR-01`)

- **P2-1 (Shipping Strip & SceneAnchorRegistry):** Tách toàn bộ 12 tệp QA/Benchmark/Capture và nhánh boot QA sau `#if !CTCC_SHIPPING_BUILD` (kèm cờ `-ctcc-shipping` / `-Shipping` trong `HospitalAuthoring.cs` & `tools/build_m2.ps1`; xác minh `csc /define:CTCC_SHIPPING_BUILD` exit 0 cắt giảm **568.320 bytes / 32,7%** `Assembly-CSharp.dll`). Tạo `SceneAnchorRegistry.cs` tác giả hóa **40 `Transform` neo** trực tiếp trong 9 additive scenes (`LOC02/03/04/05/09`) thay thế tọa độ cứng ở `HorrorExperienceDirector`, `HunterOrderlyAI` và `WorldStorytellingSystem`.
- **P2-2 (3D Diegetic CH03–CH05 & CH05 Silhouettes):** Đăng ký `E03_LEDGER`, `C12_BOX`, `C02_BAG` mở trên `PhysicalInspector` 3D song song `ShowInspectSidebar` và dọn spec-bleed `(PZ03)`/`CH03-PU02`; tạo `DiegeticBreakerPanel3D.cs` (CH04 `PZ05`: 4 cần gạt 3D bấm trực tiếp, LED xanh, đèn chốt nhà xác, ampe kế kim sống + quá tải); tạo `DiegeticBlueprintTable3D.cs` (CH05 `PZ07`: bàn đèn bản vẽ 2004 + giấy can 2005 bán trong suốt trượt mượt theo 2 chốt mốc 3D + khung đỏ cửa Đông); chuyển nhóm nhân vật CH05 Lớp M sang silhouette ngược sáng hổ phách (`CTCC_CH05_MemorySilhouette.mat` trên `CTCC/ReceptionSilhouette`, xóa hoàn toàn lặp mặt clone) kèm `Ch05EvacuationStageMotion.cs` (9 lớp khói, 3 đèn dẫn lối, xe lăn trượt mượt, tôn trọng `ReducedMotion`).
- **P2-3 (Hunter AI, Nín thở & Gaze Subversion):** Hunter tự đẩy mở cửa đóng trong `2,15 m` (`InteractableRig.OpenDoorFromAi`) và quét `2,4 s`; nâng `SafeZoneThresholdStare` lên `3,2 s` kèm lắc tay nắm `lockedRattle` (bảo toàn 100% `TASK011-E`); thêm **Nín thở trong bóng tối** (`Shift` khi cúi hoặc `[B]`, tối đa `5,5 s`, hồi `2,2 s`, triệt tiêu `HeavyBreathing` trong `2,85 m`, hiện micro-cue `Đang nín thở`, đồng bộ bảng Điều khiển); tạo `GazeSubversionDirector.cs` (4 biến đổi ngoài tầm nhìn `>110°`, 0 stinger/caption, tắt khi `ReducedMotion=true`).
- Đồng bộ Core `01`, `04`, `05`, `06`, `07` (`+DEC-V45-P2-DIEGETIC-REFACTOR-01`, `+P2-DIEG-A01`, `+P2-Q01..Q06`, `+v3.6.2-P2-DIEGETIC`), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Build Windows x64 `fff7433bd4d4` (`3.217.328.004 bytes`) đạt **46/46 Module QA PASS (`EXIT=0` trên cả `High D3D11` và `Medium D3D12`)** kèm 4 ảnh thực tế P2 đã soi mắt xác minh.

---

# 06/12/2026 · Gói Ổn định Khẩn cấp P0 — Bé An, Kẻ Giữ Cửa, UI/3D & Chuẩn hóa Canon CH04–CH05 (`DEC-V44-P0-STABILIZATION-01`)

- **P0-1 & P0-2 (Digital Human Blender 4.5 + Shader):** Dựng lại `CTCC_CHR_AnApparition.fbx`/`.blend` (khóa `cupsize=0`/`firmness=0`, làm phẳng ngực trẻ em trước & sau cloth sim, cổ áo tròn `smoothstep` không vành hở, giảm Fresnel viền cổ trong `ApparitionHuman.shader`) và `CTCC_CHR_Gatekeeper.fbx`/`.blend` (bổ sung `GatekeeperEye` hốc mắt tối, khuôn mặt hốc hác phủ tro `GatekeeperSkin_*`, vải áo khoác than xám liền mạch `CharredBlouse_*` khử vết cắt ngang UV, cổ áo đứng ôm gọn và xóa lỗi `bone_scales` tay A-pose 45°). Cả hai đạt `inspect_character.py --verify` (`EXIT=0`).
- **P0-3 (UI/3D Hygiene, Icons & Sign_MainArch):** Tạo 7 icon Ba lô 2.0 nền trong suốt 256×256 (`tools/bake_inventory_icons.py`), tạm ẩn `CTCC_PROP_ClipboardF101` & `AN02_ComparisonClipAnchor` khi mở `DiegeticAn02Surface`, ẩn dấu tròn hotspot tĩnh khi không hover/đang ký, chuyển vùng phụ đề sang nửa trái khi mở Ba lô 2.0, hạ alpha HUD ô nhanh khi nghỉ về `0` và thu gọn biển `Sign_MainArch` cổng K-B (`4,68 × 0,86 m`, lề `0,80`) không còn bị cột bê tông che chữ.
- **P0-4 (Canon CH05, Zero Spec-Bleed & SFX Captions):** Vá sạch sai lệch canon bệnh nhân/vật chứng (`C01 Bé An` vs `C12` hộp trống tầng 3, khớp đúng `E03/E11/E02/E09/E06a/E04/E07`) và nối đúng ID dấu vết `WorldStorytellingSystem` trong `BuildCaseReflectionDossier()`, dọn mã nội bộ/GDD (`DEC-V32-03`, `LOC09`, `M3.3`, `PZ08`, `G06`, `Kiểm thử đặt lại phân đoạn`) trong CH04–CH05, khóa 29 phụ đề mô tả âm thanh kinh dị của `AmbientDreadDirector` và rơ-le CH04–CH05 về cờ trợ năng `Options.sfxCaptions`, thêm `Lightmapping.Clear()` giữa hai lượt bake Dual GI (`HospitalAuthoring.Lighting.cs`) và bổ sung ca hồi quy canon/trace vào `AUDIO-UX-ID-Q07`.
- Đồng bộ Core `02`, `05`, `06`, `07` (`+DEC-V44-P0-STABILIZATION-01`, `+P0-STAB-A01..A02`, `+P0-STAB-Q01..Q03`, cập nhật `AUDIO-UX-ID-Q07`, `+v3.6.2-P0-STAB`), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md`, `SHA256SUMS.txt` (`11/11`) và `docs/reference/`. Build Windows x64 `707ba7ff2a6f` (`3.217.171.312 bytes`) đạt **45/45 Module QA PASS (`EXIT=0` trên cả `Medium D3D12` và `High D3D11`)** cùng 28/28 ảnh POV High D3D11 đã soi mắt xác minh sạch 100%.

---

# 05/12/2026 · Nâng cấp Nhóm D (Hình ảnh & Âm thanh), Nhóm E (Kỹ thuật & UX) & Nhóm F (Bản sắc & Dư âm) (`DEC-V43-AUDIO-UX-ID-01`)

- Tổng hợp mới 8 tệp WAV 48 kHz mono 16-bit PCM thuần NumPy (`tools/bake_ost_and_acoustics_audio.py`, peak `≤ −4,60 dBTP`, sạch `AR03`, 0 VO mới theo `DEC-VO-01`): 3 lớp OST tối giản ngũ cung Việt Nam (`CTCC_OST_AnSinhSolitude`, `FirewallDissonance`, `MemoryReprise`) nối trực tiếp thanh `musicVolume` và nhường khoảng lặng `Dead-Air`, cùng 5 âm thanh không gian khuất/phòng bên & tầng trên (`NextRoomChair`, `NextRoomTap`, `DistantWheelRoll`, `CeilingFootstep`, `PipeResonanceB1`) lọc qua wall-occlusion + 12 `AudioReverbZone` + `sfxCaptions` định hướng.
- Bổ sung theo dõi chuyển không gian âm học (`Exterior/WardCorridor/UpperArchive/BasementB1`), lớp ánh ấm vùng an toàn `_CtccSanctuaryWarmth` & viền tập trung `_CtccListeningFocus` trong `AtmosphericHeightFog.shader`, đồng nhất Độ sáng/Gamma trên cả `postExposure` & `ShadowsMidtonesHighlights` từ `MainMenu`, trang `Điều khiển & Hướng dẫn` động theo `WASD`/`alternateBindings`, micro-cue trạng thái tối giản góc dưới trái (bảo toàn 0-banner Phase 2.5), phản hồi âm bấm UI xúc giác, sửa điểm biên cửa S1 trong `HospitalGame.InputQA.cs`, và **Hồ sơ Ca trực · Dư âm Đêm An Sinh** cá nhân hóa tại `CH05-CP03` (`LOC08`).
- Đồng bộ Core `01`, `05`, `06`, `07` (`+DEC-V43-AUDIO-UX-ID-01`, `+AUDIO-UX-ID-A01..A02`, `+AUDIO-UX-ID-Q01..Q07`, `+v3.6.2-AUDIO-UX-ID`), `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 13), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md` và `11/11` `SHA256SUMS.txt`. Build Windows x64 `51b094dd774c` đạt **45/45 Module QA PASS (`EXIT=0` trên `Medium D3D12` và `High D3D11`)** cùng benchmark D3D12 1080p Medium native `1.00x` (`wall_ms mean=16,79 ms ~59,6 FPS / P50=17,14 ms / main_ms P50=4,54 ms`, `3.483/3.483` khung có focus).

---

# 05/12/2026 · Nâng cấp Nhóm B (Gameplay & Game Design) & Nhóm C (Cốt truyện & Xây dựng Thế giới) (`DEC-V42-DESIGN-NARR-01`)

- Xây dựng `WorldStorytellingSystem.cs` gắn 12 dấu vết kể chuyện môi trường & nhân vật chuẩn canon trên `LOC02–LOC11` (gồm dấu vết `C03–C09`, backtracking `LOC02`, sơ tán `LOC04`, móc áo `BS.TT N.H.M` của Minh, thùng dung môi `HĐ-2003`, dấu phấn `14/11` ngăn lạnh `N-04`), 2 đôi pin rủi ro–phần thưởng (`BATTERY_CH03`/`CH04`) và bẫy âm thanh ống hơi B1 (`LOC09_PIPE_LURE`).
- Nâng cấp cơ chế và AI: Lắng nghe & Quan sát Tập trung (`RMB`/`V`, thu FOV `−9°` tĩnh ở `ReducedMotion`, `ListeningFocus01` `+24%`), Ẩn nấp Bóng tối (`IsShadowConcealed` giảm tầm nhìn Hunter còn `6,5 m` & `0,55×`), dừng quét tuần tra có tín hiệu tắt tiếng chùm chìa khóa, truy tìm theo hướng chạy (`lastSeenVelocityDir`), **Safe-Zone Threshold Stare** (bảo toàn 100% bất khả xâm phạm `TASK011-E`), phản hồi phục hồi chẩn đoán (`DetectionAlertReason`), gợi ý tiến độ chuẩn đủ `CH01–CH05`, phản biện `PZ01`, quá tải điện `PZ05`, đài `LOC07` hồi 12 s, phản chiếu tâm lý `F101` và **Hồ sơ nhân vật & bệnh nhân** tự tổng hợp không spoiler trong Sổ trực `CH02–CH05`.
- Đồng bộ Core `01`, `02`, `04`, `06`, `07` (`+DEC-V42-DESIGN-NARR-01`, `+DESIGN-NARR-A01`, `+DESIGN-NARR-Q01..Q07`, `+v3.6.2-DESIGN-NARR`), `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 12), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md` và `11/11` `SHA256SUMS.txt`. Build Windows x64 `309abc809341` đạt **44/44 Module QA PASS (`EXIT=0` trên `Medium D3D12` và `High D3D11`)** cùng benchmark D3D12 1080p Medium native `1.00x` (`wall_ms P50=15,60 ms ~64,1 FPS / gpu_ms P50=15,49 ms`, `3.888/3.888` khung có focus).

---

# 05/12/2026 · Nâng cấp Trải nghiệm Kinh dị Toàn diện 5 Trụ cột (`DEC-V41-HORROR-EXP-01`)

- Xây dựng `HorrorExperienceDirector.cs` điều phối 5 trụ cột kinh dị: máy trạng thái nhịp độ 5 pha (`Calm → Build → Peak → Aftermath → Relief`) + chốt chống spam `CanTriggerMajorScare`, áp lực bóng tối không quái (`DarknessExposure01`), áp lực `AS-05` (`Unreality01`), 6 vùng Threshold Hesitation một lần, Dead-Air Acoustic Vacuum trước cao trào, EMI Flashlight Sag phi-nhấp-nháy, Lingering Aftermath 25–42 s kèm tiếng vọng vi mô ở phòng kế tiếp, F101 Decision Anxiety và 5 nhịp Emotional Stillness (`OBS101A`, `C01`, `C12`, `Lan L-13`, `E05b`).
- Tổng hợp mới 14 tệp WAV 48 kHz mono 16-bit PCM thuần NumPy (`tools/bake_horror_experience_audio.py`, peak ≤ −4,40 dBTP, 0 VO mới theo `DEC-VO-01`, sạch `AR03`), mở rộng 6 kênh vòng lặp kinh dị động + nén room-tone trong `EnvironmentalAudio.cs`, mở rộng zero-copy `AtmosphericHeightFog.shader` (`_CtccTensionVignette`/`Desat`/`DarknessCreep`/`Pulse`), triển khai phản hồi cơ thể & `IsShiningTorchAt` trong `FirstPerson.cs`, nối **Flashlight Exposure vs. Darkness Stealth** (Core 01 §2.04) và đủ **14/14 `ambientBarks`** (`PA-AMB-01..06`, `BARK-GK-01..05`, `BARK-ORD-01..03`) vào `HunterOrderlyAI`/`HorrorExperienceDirector`, mở rộng `AmbientDreadDirector` thêm 11 sự kiện phủ suốt `CH01–CH05` (gồm Paranoia gõ kính đáp lại & công tắc đèn tự bật sau lưng trong `Ch01InteractiveFixtures`).
- Đồng bộ Core `01`, `05`, `06`, `07` (`+DEC-V41-HORROR-EXP-01`, `+HORROR-EXP-A01..A02`, `+HORROR-EXP-Q01..Q07`, `+v3.6.2-HORROR-EXP`), `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 11), `Prototype/ThirdPartyNotices.md`, `RELEASE-NOTES.md`, `INDEX.md` và `11/11` `SHA256SUMS.txt`. Build Windows x64 `34037aaa9875` đạt **43/43 Module QA PASS (`EXIT=0` trên `Medium D3D12` và `High D3D11`)** cùng benchmark D3D12 1080p Medium native `1.00x` (`wall_ms P50=15,37 ms ~65,1 FPS / gpu_ms P50=15,25 ms`, `3.960/3.960` khung có focus).

---

# 05/12/2026 · Bóng người sau kính quầy tiếp nhận CH01 B02 (`DEC-V40-B02-SIL-01`)

- Khóa tắt hoàn toàn `LanActor` trong `LOC02` Layer R (2012) và dựng thực thể bóng người đứng ngược sáng vô diện riêng biệt (`B02_ReceptionSilhouette` + `ReceptionSilhouetteActor.cs` + shader URP `CTCC/ReceptionSilhouette.shader` + ghép nối bụi kính `ReceptionGlazing.shader`).
- Triển khai máy trạng thái 5 pha (`Absent → PresentStill → AwareGaze → Vanishing → Vanished`) trong `LanDirector.cs` với 4 điều kiện biến mất tự nhiên, ngưỡng khoảng cách cứng `1,78 m`, lưu bền vững `DREAD_B02_SILHOUETTE_VANISHED` trên Save v7 và 2 tệp âm thanh 48 kHz (`CH01_B02_SilhouetteNotice.wav`, `CH01_B02_SilhouetteVanish.wav`, 0 VO mới).
- Đồng bộ Core `04–07` (`+DEC-V40-B02-SIL-01`, `+B02-SIL-A01`, `+B02-SIL-Q01–Q03`, `+v3.6.2-B02-SIL`), `Prototype/ThirdPartyNotices.md` và `11/11` `SHA256SUMS.txt`. Build Windows x64 `b929ca05f752` đạt 42/42 nhóm Module QA (`EXIT=0` trên `Medium D3D12` và `High D3D11`) cùng 28/28 ảnh 1080p High.

---

# 04/12/2026 · Phòng Nội 102 và vật liệu xuống cấp (`DEC-WORLD-04`)

- Khôi phục công năng KA-105E, mở nhánh từ LOC02, bố trí bốn giường có đầu nối và hai giường kê. Kiểm diện tích theo số vị trí thực tế, khẩu độ cửa và dải đi ở R/B.
- Tách mô hình khung, nệm và vải giường. Thêm dấu vữa tróc, chân tường ẩm, khe sân rêu và vật dụng còn sót sau thanh lý. Tra nguồn `R63–R73` và ca `WORLD-WEAR-Q01–Q02` tại Core 07.

# 03/12/2026 · Nhịp báo tin CH01 B01 (`DEC-CH01-B01-01`)

- Chuyển nhịp nhắc SMS hoãn từ spawn sang đường tiếp cận cổng. Ghi lần đã báo và lần thấy quầy bằng Save v7. Dùng lịch sử D01 để chặn phát lại.
- Đồng bộ đặc tả và kiểm thử B01 trong Core 04–07. Windows Medium D3D12 đạt 42/42 nhóm Module QA và Input QA B01 có focus.

---

# 03/12/2026 · Cơ sở vật chất An Sinh (`DEC-WORLD-03`)

- Đồng bộ Core 03–07 với 88 giường quy hoạch và số buồng dựng ở K-C. Cập nhật chỉ dẫn khoa, kit buồng bệnh, thang cáng đóng, cửa xe cấp cứu K-D, đồ quá tải B và các chi tiết thoát nạn.
- Gắn validator kích thước vào luồng sinh cảnh Unity và ghi bằng chứng `WORLD-INFRA-Q01–Q04`. [Báo cáo Campus](../campus/an-sinh-campus-v2-acceptance-report.md)

---

# Core v3.6.2 · Hoàn thiện Last-Mile 3 Hồi Cutscene AN01 v3.1 (`DEC-V37-AN01-03`) · 02/12/2026

- `DEC-V37-AN01-03` (v3.1 Last-Mile Polish trên build Windows x64 D3D12 `2c419c977a59`, bảo toàn 100% canon, `DEC-V39-POV-FIDELITY-01`, `DEC-V38-CH01-AAA-01`, `DEC-CH01-PROP-01`, 143 thoại `DEC-VO-01`, Save Schema v7 và `G01–G08`):
  - **Vệt ngón tay xóa sương quang học & xóa sạch viền bầu dục bóng kính (`Hồi 1` & `Hồi 2`):** kéo dài phần thân/áo `CTCC_PROP_An01GlassHand.fbx` (2.804 tris) xuống `z=-0,78 m` dưới mặt bàn `Y=1,13 m` xóa 100% viền bầu dục cắt dưới mép bàn; hiệu chỉnh dấu trục Z 5 ngón tay & viết lại `ReceptionGlazing.shader` bằng vệt vuốt đầu tròn thuôn nhỏ kết hợp 2D UV curl-noise xóa sương quang học + viền meniscus mảnh (xóa hoàn toàn 5 dải trắng đầu vuông và mặt nạ bầu dục texture).
  - **Bố cục 1/3 kéo đèn xanh lục vào khung Lan, chiaroscuro bóng mềm & đồng bộ 100% phụ đề (`Hồi 1`):** chuyển Shot 3 sang `ShotLan34Eye=(2,64; 1,64; -2,88)` / `FOV 43,5°→38,2°` kéo đèn bàn xanh lục + lịch ngày 18 vào phần ba trái và Lan vào phần ba phải né sạch cả hai trụ gỗ; hạ đèn tuýp trần `0,04–0,07` + tắt fill/backlight để đèn rọi 3000K bóng mềm (`LightShadows.Soft`) đánh xiên chiaroscuro nửa mặt Lan; bổ sung vi chuyển động bút viết; thêm `HospitalUI.UiNow`/`UiDt` + `VoiceDirector.GetClipLength` / `suppressHudCaption` khóa phụ đề `CH01-D03` & `CH01-D05` khớp chính xác 1:1 tới âm tiết cuối.
  - **Tia lửa rơi từ máng đèn trần, chớp hồ quang 2 pha & giữ nhịp đóng cổng (`Hồi 2`):** nâng góc máy hành lang (`y=2,04`), phát tia lửa đa hướng trực tiếp từ 4 máng đèn tuýp trần `y=3,22 m` nảy trên gạch ướt kèm `PointLight ForcePixel` 2 pha (`185–260`) chiếu rực cả hai vách tường (`CorridorArcVfx.cs`); kéo dài thời lượng giữ cảnh cổng sắt khóa thêm `+0,75 s` (`slamDur = 3,25 s`).
  - **2 nét mực bất đối xứng tuần tự & rung/lăn cây bút (`Hồi 3`):** tái sinh `EchoB08_*.png` bằng nét ngòi sắt vẽ tròn chống răng cưa kèm 3 bản đồ thứ tự nét `EchoB08_Order_{Affirmed,Unverified,Refuted}.png` nối vào `_OrderMap` của `PerceptualEcho.shader` (xóa vết mực hình sao đối xứng); đồng bộ `DeskPen` rung giật & lăn lệch `3,6 cm` sang rìa sổ khớp tiếng cào giấy.
  - **Làm mịn vân giấy mặt sau & xuyên sáng ngược (`Hồi 1`):** làm mịn 3,5× `AN01_TurnPage_Normal.png`, bổ sung tán xạ xuyên sáng giấy mỏng `_Translucency` vào `CloseUpHeroPBR.shader` và hạ `_BumpScale` xuống `0,10–0,12` / `_MicroStrength 0,07` / `_Translucency 0,48` cho `AN01_TurnPage_R/B.mat`.
  - **Master âm lượng phát sóng `-23,00 LUFS`:** giảm gain runtime Hồi 3 (`an01PhantomNib 0,50`, `an01Ch02Overture 0,56`) và chuẩn hóa ITU-R BS.1770-4 cả 3 video review về đúng `-23,00 LUFS` (`0,00 LU` lệch, Peak `-6,59` đến `-7,79 dBTP`, Crest `16,7–20,5 dB`). Thay giọng Temp VO Lan bằng diễn viên thu âm thật giữ nguyên cổng mở `TASK009-B` / `TASK028`.
- Đồng bộ `Core 04`, `Core 05`, `Core 06`, `Core 07` (`AN01-A01..A04`, `V36-CH01-Q04/Q07`, `AN01-Q00..Q07` PASS **42/42** cả `High` & `Medium` + probe `v36-wr05-bypass` exit 1 + 18/18 ảnh 1080p + 3 video `1920×1080 @ 60fps` `-23,00 LUFS` trên build `2c419c977a59`, `+v3.6.2-AN01-V3.1`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 10) và `11/11` `SHA256SUMS.txt`. Bảo toàn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

---

# Core v3.6.2 · Nâng cấp Chuyên sâu Chất lượng Theo Từng Góc nhìn Người chơi (`DEC-V39-POV-FIDELITY-01`) · 02/12/2026

- `DEC-V39-POV-FIDELITY-01`: Đầu tư chuyên sâu chất lượng thực hiện trên 5 trụ cột theo từng góc nhìn người chơi trên build Windows x64 D3D12 `da6820cc5a5f` (bảo toàn 100% canon, `DEC-V37-AN01-03`, `DEC-V38-CH01-AAA-01`, `DEC-CH01-PROP-01`, 143 thoại `DEC-VO-01`, Save Schema v7 và `G01–G08`):
  - **Bố cục ánh sáng dẫn mắt (`LOC01 → LOC03`):** chuẩn hóa phân cấp sáng dẫn hướng tại `AP00` cổng viện & hốc hòm thư, vệt phản xạ mái đón sân ướt lên sảnh `LOC02`, ánh sáng bàn trực `LOC02 R/B`, vệt ánh sáng xẻ ngưỡng cửa Phòng 101 đối lập biển `CẤP CỨU` đỏ ở `HALL`, bàn trực `STAFF` và 3 dải gobo song cửa sổ ôm giường số 4 ở `LOC03`.
  - **Độ rõ vật chứng môi trường tối:** highlight-knee & siết mặt nạ xuyên sáng ngược `HospitalCurtain.shader`; mở rộng nón đọc đèn pin (`54°/22°` + `82°/36°` + cookie Gaussian mịn, bảo toàn `TorchSurfaceGain 16/58/100%` của `CH01-CONTACT`); thêm pass `DepthNormals`, normal thớ giấy 2 tần số & bóng mực bi cho `InspectPaperRaking.shader` (xóa hoàn toàn lọt SSAO nền lên tờ `AS-05B` `03:17`); thêm bù scotopic (`1,04–1,26x`) + rim mát (`1,32x`) & cân bằng key/rim 3D (`0,34/0,14`) trên `InspectionLightingRig`/`PhysicalInspector`.
  - **Animation bàn tay, thao tác ký & cầm bút:** dựng mới 3 tài sản Blender 4.5.10 LTS gốc 100% (`CTCC_CHR_MinhHand_FP.fbx` 19 xương 1.706 tris, `CTCC_PROP_BallpointPen.fbx` 844 tris, `CTCC_PROP_RubberStamp.fbx` 498 tris) + PBR `1024²` `MinhHandSkin_*`/`MinhSleeve_*`; viết mới `MinhSigningHandController.cs` + `DiegeticInkGraphic.cs` (0 RT) ký mực xanh liên nét `"N. H. Minh"`, khoanh `"0"`, đánh dấu tích và đóng dấu mộc gỗ trực tiếp trên `F101`, cộng bàn tay FP cầm chìa khóa/giấy (`HandItemPresenter`); nâng cấp Lan với `CTCC_PROP_BallpointPen` + đủ 30 xương ngón tay tripod (cổ tay `+2,2 cm`, bút ~54°) và cử chỉ mở lòng bàn tay chỉ bảng.
  - **Vật liệu cận cảnh `< 1,0 m`:** tạo shader URP 17.3 Forward+ `CTCC/CloseUpHeroPBR.shader` (5 hồ sơ vi chi tiết, `UNITY_BRANCH > 2,65 m`, 0 keyword bị strip) + ghim mip `noStreamCloseupHero`; tái sinh `AN01_TurnPage_Normal.png` `1024²` vân cotton mịn; thêm vân poplin `< 2,2 m` trong `DigitalHumanFabric.shader` và làm mềm chân tóc trán `LanSkin_*`.
  - **Biểu cảm, ánh mắt & cử chỉ của Lan:** sửa `"Lan_IdleListen"` → `"Lan_ReceptionListen"`, nối đủ 29/29 FACS ở **0 B/frame GC**, sửa trục mắt gương MakeHuman/Mixamo bằng liên hợp trục thế giới + hội tụ hai mắt (binocular vergence) + bám mí mắt dọc & Duchenne AU6/AU7, nâng cấp `DigitalHumanEye.shader` (dual catchlight + màng nước mắt), và dàn dựng 3 nhịp eye-lead Hồi 1 + `Lan_ReceptionBoard` (`T03_S09B_LAN_BOARD_GESTURE`).
- Đồng bộ `Core 05`, `Core 06`, `Core 07` (`+DEC-V39-POV-FIDELITY-01` → 82 Decisions, `+POV-A01..A02`, `+POV-Q01..Q04` → 167 QA PASS **42/42** cả `Medium` & `High` + **22/22** ảnh kiểm định POV 1080p High qua 3 vòng + benchmark 1080p Medium native `1.00x` `wall_ms P50=16,49 ms ~60,6 FPS / gpu_ms P50=15,83 ms` trên build `da6820cc5a5f`, `+v3.6.2-POV-FIDELITY`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 9), `docs/Core/INDEX.md` và `11/11` `SHA256SUMS.txt`. Bảo toàn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

---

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
- Đồng bộ `Core 05`, `Core 06`, `Core 07` (`+DEC-V38-CH01-AAA-01` → 80 Decisions, `+CH01-AAA-A01..A03`, `+CH01-AAA-Q01` → 159 QA PASS **40/40** cả `Medium` & `High` + benchmark 1080p Medium native `1.00x` `gpu_ms P50=13,79 ms / wall_ms P50=14,84 ms ~67,4 FPS` trên build `8e6def75d97f`, `+v3.6.2-CH01-AAA`), `Prototype/ThirdPartyNotices.md`, `docs/graphics/ch01-visual-overhaul-dossier.md` (Phần 8), `docs/Core/INDEX.md` và `11/11` `SHA256SUMS.txt`. Bảo toàn 100% `dialogue_silent_exploration_runtime.json`, 143 thoại và `Save Schema v7`.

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
