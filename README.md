# Ca trực cuối cùng (*The Last Night Shift*)

Game FPS kinh dị tâm lý điều tra độc lập lấy bối cảnh **Bệnh viện Đa khoa An Sinh** hư cấu (1987–2005–2012). Vòng chơi chính đi từ quan sát hiện trường, đối chiếu vật chứng hai mặt đến ký quyết định hồ sơ, rồi đối diện hậu quả ngay trong không gian giữa các lớp thực tại **R (2012)**, **B (2005)** và **M (ký ức)**.

## Cổng Tra cứu Nhanh cho Chủ Dự án & AI Agent

- **Cổng Đọc Tương tác Offline (dành cho Chủ Dự án):** Mở trực tiếp **[docs/reference/portal.html](docs/reference/portal.html)** bằng trình duyệt *(100% offline, tìm kiếm toàn văn không dấu, đọc Core 01–06, duyệt bản vẽ 2D, lọc 143 câu thoại/77 quyết định/150 QA)*.
- **Bảng Điều khiển KPI & Chờ Duyệt:** [Executive Dashboard](docs/reference/executive-dashboard.md) · [Sổ Quyết định Phân lớp](docs/reference/active-decisions.md) · [Bản đồ 8 Chương](docs/reference/chapter-atlas.md) · [Sổ tay Canon & Voice Bible](docs/reference/canon-quickref.md).
- **Nguồn Chân lý Duy nhất (Tầng 1 — 11/11 SHA-256):** **[Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02`)](docs/RELEASE-NOTES.md)** tại `docs/01…07` kèm [dialogue_silent_exploration_runtime.json](docs/dialogue_silent_exploration_runtime.json) ([SHA256SUMS.txt](docs/SHA256SUMS.txt)).
- **Trung tâm Điều hướng & Vận hành:** [docs/INDEX.md](docs/INDEX.md) · [docs/operations/README.md](docs/operations/README.md) · [AGENTS.md](AGENTS.md) · [docs/agent/README.md](docs/agent/README.md).

## Trạng thái sản xuất hiện tại

- **Chuẩn thiết kế:** **Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02`)** (`100` task trong [Production Database](docs/07_Production_Database.xlsx) / 28 sheet / 150 QA; M0/M1 hoàn thành, M2 đang làm). Áp dụng **Khám phá Im lặng & Chữ nội tâm không VO (`DEC-VO-01`, 82/143 dòng VO)** và hợp nhất **toàn bộ walkthrough CH01 B01–B08 duy nhất vào [Core 04](docs/04_Level_Chapter_Design.docx)**.
- **Quần thể Bệnh viện An Sinh Campus V2.0 (`5067c303b457`):** Hoàn thiện kiến trúc & nội thất công năng 6 khối `K-A`–`K-F`, tầng hầm `B1`, 5 trạm hạ tầng `UT-01–UT-05`, 34 bộ mô hình Blender 4.5 Cycles PBR, 191 bản đồ PBR/biển hiệu và 8 vòng lặp 48 kHz ([Hồ sơ Kiến trúc](docs/campus/an-sinh-campus-v2-architecture-spec.md) · [Báo cáo Nghiệm thu V2.0](docs/campus/an-sinh-campus-v2-acceptance-report.md)). Đã PASS `38/38` Module QA (`Medium`/`High`), Benchmark 1080p `Medium` (`gpu50 = 10,45 ms ≤ 14,73 ms`, `~90,9 FPS`) & `High`.
- **Hạng mục cần Chủ dự án / Còn mở:** Quyết định thiết kế `DEC-V36-CH01-02` (`Chờ duyệt`), cổng playtest mù [TASK010](docs/operations/playtest-kit-task010.md) (`0/6`), thẩm định 3 chuyên gia độc lập [TASK026–028](docs/operations/specialist-review-dossiers.md) (`0/3`), `TASK031-A/B` (loader/presenter runtime v3.6.2) và 1 lượt chạy lại `-PlayerInput` đầy đủ trên desktop có focus màn hình.

## Điều khiển

| Phím | Thao tác |
| --- | --- |
| `WASD` và chuột | Di chuyển và nhìn |
| `E` | Cầm bì thư/tài liệu, mở hộp thư, giở sổ trực, mở cửa và thao tác với vật thể đang nhìn |
| Giữ chuột trái khi nhìn tay nắm | Kéo cửa, ngăn, rèm hoặc ghế. Thả để giữ vị trí, `Esc` để hủy |
| Kéo chuột / `WASD` & lăn chuột / `Q`–`Z` (khi soi 3D) | Xoay và thu phóng vật chứng / hồ sơ trong 3D Physical Inspector |
| `Space` / `M` (khi cầm giấy) | Lật mặt giấy (`T` để soi xiên mặt sau). Bấm phải vào dòng trên F101 hoặc AS-05B để đánh dấu, hoặc chọn vùng bằng phím số rồi nhấn `M` |
| `Tab` hoặc `J` theo cấu hình | Mở ba lô (Pocket Note dùng để đọc lại/theo dõi tùy chọn; CH01 không bắt buộc Journal gameplay) |
| `Q` khi nhìn bảng kẹp phòng 101 | Đổi lớp tại chỗ trong CH02. Dùng `E` để mở hồ sơ |
| `F` | Đèn pin (bóng đổ thật, cảnh báo pin yếu) |
| `Shift` và `Ctrl` | Chạy và cúi |
| `Esc` | Khép trang đọc / thoát soi 3D hoặc mở menu |

Trong Cài đặt có mức đồ họa Low/Medium/High, phím mũi tên, `K` tương tác, `J` mở ba lô, `L` bật đèn pin, cỡ chữ 130%, giảm chuyển động, tăng sáng, âm thanh mono, phụ đề âm thanh định hướng, hộp chữ nội tâm tương phản cao (`HighContrastThoughtBox`), tốc độ đọc chữ nội tâm (`ThoughtReadDurationScale`), chế độ Cốt truyện (Story Mode), độ nhạy chuột và âm lượng tổng/âm nền. Bản tự lưu ghi sau các mốc chính theo Save Schema v7; lưu tay dùng ở bàn trực trong lễ tân.

## Stack, Tra cứu CLI v2.0 & Cách dựng

Project dùng **Unity 6.3 LTS `6000.3.28f1`**, **URP 17.3 Forward+**, **Windows x64 (D3D12)** và nguồn **Blender 4.5.10 LTS**. Mở thư mục `Prototype` bằng Unity; trên Windows khi đường dẫn repo có dấu tiếng Việt, dùng junction ASCII `C:\CTCC-Unity-Workspace` trỏ tới repo cho trình dựng Unity. `AnSinh_Bootstrap.unity` tải 5 scene nền (`LOC01–04` + `Campus_Grounds`) và stream theo ngữ cảnh 3D XYZ cho tầng trên, B1 và `Campus_Interiors`. Xem bản đồ toàn bộ 86 C# scripts & `tools/` tại [docs/reference/codebase-map.md](docs/reference/codebase-map.md).

```powershell
# Tra cứu nhanh bằng CLI v2.0 (cho Chủ dự án & AI Agent)
python docs/agent/project_docs.py dashboard             # KPI sống & mục chờ duyệt
python docs/agent/project_docs.py brief CH01            # Hồ sơ 360° cho Chương / Task / LOC / Vật chứng / DEC
python docs/agent/project_docs.py search "PROP-XK12"    # Tìm toàn văn không phân biệt dấu khắp dự án
python docs/agent/project_docs.py decisions --pending   # Danh sách quyết định chờ duyệt

# Đồng bộ kho tham chiếu & kiểm cổng toàn vẹn cuối phiên
python docs/agent/project_docs.py build-reference
python docs/agent/project_docs.py check
python docs/agent/project_docs.py audit-docs
python tools/sync_production_data.py

# Dựng lại bản Windows x64 và chạy bộ kiểm chứng tự động
./tools/build_m2.ps1 -SkipGenerate -Output output/repro/windows
./tools/verify_windows.ps1 -Executable output/repro/windows/CaTrucCuoiCung.exe -Evidence output/repro/module
./tools/verify_windows.ps1 -Executable output/repro/windows/CaTrucCuoiCung.exe -Evidence output/repro/input -PlayerInput
```

`-SkipGenerate` dựng lại từ các scene và dữ liệu chiếu sáng đã commit; bỏ tham số khi cần tái sinh scene từ mã authoring.

## Liên kết tra cứu nhanh

- **Chủ dự án đọc nhanh:** [Portal Offline](docs/reference/portal.html) · [Executive Dashboard](docs/reference/executive-dashboard.md) · [Sổ Quyết định](docs/reference/active-decisions.md) · [Bản đồ 8 Chương](docs/reference/chapter-atlas.md) · [Cổng Mở Operations](docs/operations/README.md)
- **Thiết kế chuẩn (Tầng 1):** [Release Notes](docs/RELEASE-NOTES.md) · [Canon Audit](docs/CANON-AUDIT.md) · [Core 03 World & Architecture](docs/03_World_Architecture_Bible.docx) · [Core 04 Level & CH01 Walkthrough](docs/04_Level_Chapter_Design.docx) · [Production Database](docs/07_Production_Database.xlsx)
- **Kiến trúc, Mã nguồn & Bản quyền:** [Campus V2.0 Spec](docs/campus/an-sinh-campus-v2-architecture-spec.md) · [Campus V2.0 Acceptance](docs/campus/an-sinh-campus-v2-acceptance-report.md) · [Bản đồ Mã nguồn](docs/reference/codebase-map.md) · [ThirdPartyNotices](Prototype/ThirdPartyNotices.md) · [Danh mục Đầy đủ](docs/INDEX.md)
