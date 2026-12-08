# Trung tâm Điều hướng & Kiến trúc Tài liệu · Ca trực cuối cùng

**Chuẩn tham chiếu duy nhất (Single Source of Truth):** **Core v3.6.2 · Campus V2.0 + AN01 v3.1 + CH01 AAA Horror + POV Fidelity + B02 Silhouette + 5-Pillar Horror + Design/Narrative + Audio/UX/Identity + P2/P3/F101 + Hospital Realism & Scientific Prop Library (`DEC-WORLD-02..08` / `DEC-V37-AN01-03` / `DEC-V38-CH01-AAA-01` / `DEC-CH01-PROP-01` / `DEC-V39-POV-FIDELITY-01` / `DEC-V40-B02-SIL-01` / `DEC-V41-HORROR-EXP-01` / `DEC-V42-DESIGN-NARR-01` / `DEC-V43-AUDIO-UX-ID-01` / `DEC-V45..V47`)** (`11/11` SHA-256 khóa tại [SHA256SUMS.txt](SHA256SUMS.txt)).

Workspace được tổ chức tinh gọn theo **kiến trúc Dual-Audience 5 tầng**: chỉ còn **17 tài liệu Markdown cho người đọc** (cộng 7 bản chiếu 1:1 `core-mirrors/01…07.md`), phục vụ đồng thời **Người chủ dự án** và **AI Agent** trên một nguồn chân lý duy nhất — tuyệt đối **không viết đặc tả song song**.

---

## Lộ trình Mở Tài liệu theo Vai trò (Quick Start)

| Vai trò | Điểm vào nhanh nhất | Mục tiêu chính |
| --- | --- | --- |
| **Chủ dự án / Director** | Mở **[portal.html](reference/portal.html)** *(100% offline, `Ctrl+K` tìm toàn văn, ngăn kéo 360°, đọc Core 01–06 & toàn bộ hồ sơ)* · [PROJECT-HANDBOOK.md](reference/PROJECT-HANDBOOK.md) | Xem KPI sống, mục chờ duyệt (`DEC-V36-CH01-02`, `TASK010`, `TASK026–028`), sổ quyết định phân lớp & duyệt bản vẽ 2D. |
| **Narrative / Level Designer** | [DESIGN-REFERENCE.md](reference/DESIGN-REFERENCE.md) · [Core 02](02_Narrative_Bible.docx) · [Core 04](04_Level_Chapter_Design.docx) | Tra Canon `CAN01–09`, Twist `PT01–07`, `CH01 B01–B08`, Voice Bible `DEC-VO-01` và bản đồ 8 chương. |
| **Unity / Tech / Art Engineer** | [PROJECT-HANDBOOK.md](reference/PROJECT-HANDBOOK.md) *(Phần III · Mã nguồn)* · [Campus V2.0 Dossier](campus/an-sinh-campus-v2-acceptance-report.md) · [CH01 Visual Overhaul Dossier](graphics/ch01-visual-overhaul-dossier.md) · [ThirdPartyNotices.md](../Prototype/ThirdPartyNotices.md) | Tra cứu ánh xạ Core ↔ mã C# ↔ `ArtSource/` ↔ `tools/`, kiến trúc 6 khối + B1, tọa độ `layout.json` & bản quyền `AR03`. |
| **QA / Playtest / Chuyên gia** | [human-gates-and-errata.md](operations/human-gates-and-errata.md) · [Campus V2.0 Dossier](campus/an-sinh-campus-v2-acceptance-report.md) · [CH01-R Acceptance](ch01r/acceptance.md) | Thực thi cổng con người `TASK010` (`0/6`) & `TASK026–028` (`0/3`), đối chiếu errata, QA & benchmark build Windows. |
| **AI Agent (mọi phiên)** | [AGENTS.md](../AGENTS.md) → `python docs/agent/project_docs.py brief <ID>` / `search` / `dashboard` → `docs/reference/core-mirrors/*.md` | Đóng gói ngữ cảnh 360° trong 1 lệnh, grep tức thì, chống bỏ sót DEC kế thừa, kiểm cổng `audit-docs` cuối phiên. |

---

## Nhịp báo tin tại cổng phụ

Tra [Core 04](04_Level_Chapter_Design.docx) mục CH01 B01 và `DEC-CH01-B01-01` trong [Core 07](07_Production_Database.xlsx). Ca kiểm liên quan gồm `V36-CH01-Q01` và `CH01-B01-Q01–Q03`.

## Tương tác cơ học Chương 1

Tra `DEC-CH01-PROP-01` trong [Core 07](07_Production_Database.xlsx). [Core 06](06_Technical_Design_Document.docx) sở hữu hợp đồng điểm cầm, va chạm và ghi pose. [Core 03](03_World_Architecture_Bible.docx) giữ thông số khoảng hở hai bản lề LOC03. [Core 04](04_Level_Chapter_Design.docx) giữ cách thử cổng B07. Core 07 Research có nguồn R58–R62 và QA có kết quả CH01-PROP-Q01 đến Q04.

## Quy hoạch 5 Tầng Workspace & Quy tắc Tinh gọn

| Tầng & Thư mục | Vai trò duy nhất | Quy tắc quản trị & chống phân mảnh |
| --- | --- | --- |
| **Tầng 0 · Control Plane:** `AGENTS.md`, `README.md`, `.agents/skills/ctcc-*/SKILL.md` | Luật vận hành, định tuyến 6 skill chuyên môn & quickstart | Root chỉ giữ đúng 2 tệp `.md` (`AGENTS.md`, `README.md`). |
| **Tầng 1 · Master SSoT:** `docs/01…07`, `dialogue_silent_exploration_runtime.json`, `RELEASE-NOTES.md`, `CHANGELOG.md`, `CANON-AUDIT.md`, `SHA256SUMS.txt` | **Nguồn chân lý duy nhất (khóa 11/11 SHA-256)** | Mọi thay đổi thiết kế đi qua `07/Decisions`, đồng bộ `01–07`, cập nhật `SHA256SUMS.txt` rồi chạy `build-reference`. |
| **Tầng 2A · Điều phối & Công cụ:** `docs/INDEX.md`, `docs/agent/`, `Prototype/ThirdPartyNotices.md` | Bản đồ tài liệu, CLI v2.0 (`brief`, `search`, `dashboard`, `build-reference`, `audit-docs`) & bản quyền | `.githooks/pre-commit` tự động chạy `check` + `audit-docs` kiểm 100% liên kết toàn repo. |
| **Tầng 2B · Kho Tham chiếu Tự động (`docs/reference/`):** `portal.html`, `PROJECT-HANDBOOK.md`, `DESIGN-REFERENCE.md`, `core-mirrors/01…07.md`, `search-index.json`, `manifest.json` | **Bản chiếu Read-Only biên dịch tự động từ Tầng 1** (đọc nhanh, grep & `git diff` từng dòng cho Word/Excel) | **Cấm sửa tay.** Gộp toàn bộ tổng hợp vào 2 sổ tay master; chỉ giữ tách riêng 7 bản chiếu `core-mirrors/01…07.md`. |
| **Tầng 2C · Hồ sơ Vận hành & Cổng Mở (`docs/operations/`):** `human-gates-and-errata.md`, `production-research-and-audio-pipeline.md`, `audio-masters-*.json` | Toàn bộ cổng con người đang mở (`TASK010`, `TASK026–028`), errata, nghiên cứu `R42–R50`, quy trình âm thanh & bảng truy vết Git `345034c` | Đã hợp nhất từ 7 tệp nhỏ xuống 2 hồ sơ master + 2 JSON manifest. |
| **Tầng 3 · Phân hệ & Tọa độ Kỹ thuật:** `docs/campus/`, `docs/ch01r/`, `docs/graphics/`, `docs/prototype/` | Báo cáo kỹ thuật phân hệ, ảnh/bản vẽ 2D và JSON tọa độ Unity | Gom báo cáo cùng phân hệ thành hồ sơ tổng hợp; giữ tách riêng các tệp được Core 01–07 dẫn chiếu trực tiếp. |
| **Khu làm việc & Đầu ra:** `ArtSource/`, `Prototype/`, `tools/`, `output/` (`.gitignore`) | Mã nguồn Unity, `.blend`, script dựng và build tạm | Không tạo tài liệu `.md` ở đây (ngoại lệ duy nhất: `Prototype/ThirdPartyNotices.md`). |

---

## Tầng 1 — Core v3.6.2 · Campus V2.0 Sync (Single Source of Truth)

> Kiểm toàn vẹn bằng `python docs/agent/project_docs.py check` và `python docs/agent/project_docs.py audit-docs`.

| Tệp | Phạm vi sở hữu | Bản chiếu Markdown (Read-Only) |
| --- | --- | --- |
| [01_Game_Design_Document.docx](01_Game_Design_Document.docx) | Vòng chơi, UX, phạm vi sản phẩm, hợp đồng trải nghiệm & khám phá im lặng v3.6.2 | [01_Game_Design_Document.md](reference/core-mirrors/01_Game_Design_Document.md) |
| [02_Narrative_Bible.docx](02_Narrative_Bible.docx) | Canon `CAN01–09`, `WR01–08`, timeline 1987–2013, 8 chương, 4 kết thúc | [02_Narrative_Bible.md](reference/core-mirrors/02_Narrative_Bible.md) |
| [03_World_Architecture_Bible.docx](03_World_Architecture_Bible.docx) | Kiến trúc An Sinh, 6 khối `K-A`–`K-F`, `B1`, `UT-01..05`, cao độ, quy mô quy hoạch và phạm vi dựng theo `DEC-WORLD-02/03` | [03_World_Architecture_Bible.md](reference/core-mirrors/03_World_Architecture_Bible.md) |
| [04_Level_Chapter_Design.docx](04_Level_Chapter_Design.docx) | Tuyến chơi `CH01–08`, **nguồn walkthrough CH01 B01–B08 duy nhất**, trigger, checkpoint & bảng thoại | [04_Level_Chapter_Design.md](reference/core-mirrors/04_Level_Chapter_Design.md) |
| [05_Art_Audio_Bible.docx](05_Art_Audio_Bible.docx) | Ngôn ngữ hình ảnh R/B/M & Ánh sáng trung tính `N`, kit 34 Cycles + 191 PBR/biển, âm thanh/VO (82 VO + 14 barks), `INNER_SUB_SILENT` & giấy phép | [05_Art_Audio_Bible.md](reference/core-mirrors/05_Art_Audio_Bible.md) |
| [06_Technical_Design_Document.docx](06_Technical_Design_Document.docx) | Kiến trúc module, phân vùng 3D XYZ `zoneBounds` (8 scene additive), `Umbra Occlusion`, Save v7, `SilentThoughtSubtitle`, validator `VAL-V3-01` | [06_Technical_Design_Document.md](reference/core-mirrors/06_Technical_Design_Document.md) |
| [07_Production_Database.xlsx](07_Production_Database.xlsx) | **28 sheet** dữ liệu chuẩn: `Dialogue` (143), `Voice Bible & Barks` (14 barks), `Decisions` (89), `Backlog` (101), `QA` (200), `Assets` (53), `Locations` | [07_Production_Database_Summary.md](reference/core-mirrors/07_Production_Database_Summary.md) |
| [dialogue_silent_exploration_runtime.json](dialogue_silent_exploration_runtime.json) | Projection JSON chuẩn runtime Unity (`DEC-VO-01`, `ch01WorldFirst`, 143 dòng, 14 `ambientBarks`) | *(JSON trực tiếp)* |
| [RELEASE-NOTES.md](RELEASE-NOTES.md) | Ghi chú phát hành `Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02)` và lịch sử `v3.5 → v3.6.2` | — |
| [CHANGELOG.md](CHANGELOG.md) | Nhật ký thay đổi hợp nhất từ Core v3.0 → v3.6.2 · Campus V2.0 Sync | — |
| [CANON-AUDIT.md](CANON-AUDIT.md) | Biên bản kiểm toán canon và tính liên tục xuyên suốt các phiên bản Core | — |
| [SHA256SUMS.txt](SHA256SUMS.txt) | Bản kê SHA-256 khóa **11/11 tệp** gói Core chính thức | — |

---

## Tầng 2A — Điều phối, Bộ Công cụ CLI v2.0 & Bản quyền

- [AGENTS.md](../AGENTS.md) — Luật vận hành workspace, quy hoạch 5 tầng, cổng đồng bộ cuối phiên & định tuyến 6 skill.
- [README.md](../README.md) — Cổng vào dự án, điều khiển, lệnh dựng/kiểm chứng và liên kết tra cứu nhanh.
- [agent/README.md](agent/README.md) — Sổ tay vận hành AI Agent: bản đồ nguồn, giải quyết chênh lệch, CLI v2.0, cổng M0–M5 & `.githooks/pre-commit`.
- [agent/project_docs.py](agent/project_docs.py) — Bộ CLI v2.0 (`dashboard`, `brief`, `search`, `decisions`, `status`, `task`, `doc`, `sheet`, `build-reference`, `check`, `hashes`, `audit-docs`), kết hợp [ref_builder.py](agent/ref_builder.py) và [portal_builder.py](agent/portal_builder.py).
- [Prototype/ThirdPartyNotices.md](../Prototype/ThirdPartyNotices.md) — Hồ sơ nguồn tài nguyên, quyền sử dụng & tuân thủ `AR03` của bản dựng.

---

## Tầng 2B — Kho Tham chiếu Tự động (`docs/reference/` · Read-Only)

- [reference/portal.html](reference/portal.html) — **Cổng tra cứu Studio Workstation offline** (Command Palette `Ctrl+K`, ngăn kéo Hồ sơ 360°, trình đọc Core 01–06 chuẩn bảng, trình đọc Markdown tích hợp, biểu đồ vòng SVG, thư viện bản vẽ 2D Lightbox Zoom, chế độ Tối / Giấy sáng).
- [reference/PROJECT-HANDBOOK.md](reference/PROJECT-HANDBOOK.md) — **Sổ tay Điều hành, Quyết định & Kiến trúc Mã nguồn** (hợp nhất Hướng dẫn kho tham chiếu + KPI sống M0–M5 + 77 Quyết định phân lớp + Bản đồ Unity/ArtSource/Tools).
- [reference/DESIGN-REFERENCE.md](reference/DESIGN-REFERENCE.md) — **Sổ tay Thiết kế: Canon, Voice Bible & Bản đồ 8 Chương** (hợp nhất Canon Matrix, Twist, Ending, PZ10, 12 Bệnh nhân, `DEC-VO-01` & bản đồ `CH01–CH08`).
- [reference/search-index.json](reference/search-index.json) & [reference/manifest.json](reference/manifest.json) — Chỉ mục toàn văn & dấu vân tay khóa đồng bộ với Tầng 1.
- `docs/reference/core-mirrors/01…07.md` — 7 bản chiếu Markdown 1:1 của `Core 01–07` (giữ tách riêng theo từng bộ sách để grep và `git diff` từng dòng).

---

## Tầng 2C — Hồ sơ Vận hành & Cổng Duyệt Đang Mở (`docs/operations/`)

- [operations/human-gates-and-errata.md](operations/human-gates-and-errata.md) — **Sổ tay Cổng Con người, Playtest, Thẩm định Chuyên gia & Errata** (hợp nhất bộ Playtest `TASK010` 0/6, Hồ sơ 3 Chuyên gia `TASK026–028` 0/3, Phiếu kiểm duyệt CH01, Errata `EVT026`/`E03` và **Bảng truy vết Lưu trữ Git `345034c`**).
- [operations/production-research-and-audio-pipeline.md](operations/production-research-and-audio-pipeline.md) — **Hồ sơ Nghiên cứu Sản xuất (`R42–R50`) & Quy trình Âm thanh M2** (tiếp nối `R01–R41`, mastering −4 dBTP & TTS tạm).
- [operations/audio-masters-m2.json](operations/audio-masters-m2.json) & [operations/audio-masters-ch03.json](operations/audio-masters-ch03.json) — Chứng từ dấu vân tay WAV master M2 & CH03 (dẫn chiếu bởi `ThirdPartyNotices.md`).

---

## Tầng 3 — Hồ sơ Phân hệ, Bằng chứng Kỹ thuật & Tọa độ Runtime

### 3.1. Quần thể Bệnh viện An Sinh (`docs/campus/`)

- `DEC-WORLD-03` ghi quy mô 88 giường quy hoạch và 48 giường đã dựng ở K-C. Xem mục cơ sở vật chất trong [báo cáo Campus](campus/an-sinh-campus-v2-acceptance-report.md) và Core 07/QA `WORLD-INFRA-Q01–Q04`.
- `DEC-WORLD-04` khôi phục Phòng Nội 102 với sáu vị trí và bổ sung dấu thời gian trong R/B. Xem [ảnh và số đo trong báo cáo Campus](campus/an-sinh-campus-v2-acceptance-report.md), Core 03–06 và Core 07/Research `R63–R73`.
- `DEC-WORLD-05` bổ sung nội thất theo công năng và kiểm hiển thị K-F. Tra Core 03, 05, 06, 07 và [ảnh cùng log nội thất](campus/an-sinh-campus-v2-acceptance-report.md).
- `DEC-WORLD-06` nâng cấp toàn diện độ chân thực nội thất, 15 cụm `CTCC_INTERIOR_*` Cycles PBR, 5 bộ kit `CTCC_REAL_*` (31 sub-asset + 9 bản in gốc), 6 bộ thiết bị nâng cấp, dầm/phào/chỉ ốp toàn viện và kiểm định 92 ảnh 1080p (`WORLD-REALISM-Q01–Q03`). Tra Core 03, 05, 06, 07 và [bảng ảnh & log nghiệm thu](campus/an-sinh-campus-v2-acceptance-report.md).
- `WORLD-REALISM-Q04` ghi lượt kiểm bàn xét nghiệm cận cảnh và máng T8 tại K-B/K-C/K-D. [Ảnh Blender R/B và trạng thái build](campus/an-sinh-campus-v2-acceptance-report.md#tinh-chỉnh-bàn-xét-nghiệm-và-máng-đèn)
- `DEC-WORLD-07` & `DEC-WORLD-08` nghiên cứu chuyên sâu quy chuẩn bệnh viện tuyến huyện VN (`R78–R83`), bổ sung 8 đạo cụ chuẩn Bộ Y tế (`CTCC_REAL_MedicalStandardKit`, 14.172 tris) và tổ chức lại 212/212 FBX thành **Hệ thống Thư mục Quản lý Khoa học 3 tầng** (`35` tiểu mục `01A..09C` + `00_Catalog_Index`, `228` Prefab `+Z` + `10` Room Presets + `238` thumbnail 3D URP + cửa sổ Unity `HospitalPropLibraryWindow.cs` + kho quản trị `docs/campus/hospital-library/` + CLI `tools/hospital_library_tool.py`, `WORLD-LIBRARY-Q01–Q05`, build `6f5ff9906fa2`).
- [campus/hospital-library/catalog.html](campus/hospital-library/catalog.html) · [campus/hospital-library/inventory.csv](campus/hospital-library/inventory.csv) · [campus/hospital-prop-library-guide.md](campus/hospital-prop-library-guide.md) & [campus/hospital-prop-library.json](campus/hospital-prop-library.json) — **Kho Quản lý Khoa học & Cẩm nang Thư viện Vật dụng – Nội thất Bệnh viện (`DEC-WORLD-07/08`)** *(Cổng Visual Asset Manager offline 238 thumbnail 3D, bảng tính Excel BOM, tách sẵn `by-category/` 10 tệp & `by-room/` 25 loại phòng, truy vết 100% 212/212 FBX↔`.blend`↔`.py`, chuẩn `R78–R83` và hướng dẫn dùng `HospitalPropLibraryWindow` / `PlaceLib` / CLI)*.
- [campus/an-sinh-campus-v2-acceptance-report.md](campus/an-sinh-campus-v2-acceptance-report.md) — **Hồ sơ Tổng hợp Kiến trúc & Nghiệm thu Campus V2.0** *(được Core 03 dẫn chiếu; hợp nhất Báo cáo Nghiệm thu build `5067c303b457`, Module QA `38/38`, benchmark 1080p, đối chiếu Trước/Sau + Đặc tả Kiến trúc & Chương trình Công năng 6 khối `K-A`–`K-F`, `B1`, `UT-01..05`)* cùng 3 bản vẽ 2D ([campus-master-plan.png](campus/campus-master-plan.png), [campus-floors-B1-3F.png](campus/campus-floors-B1-3F.png), [campus-sections.png](campus/campus-sections.png)).

### 3.2. Chương 01 & Đồ họa / Môi trường (`docs/ch01r/`, `docs/graphics/`)
- [ch01r/acceptance.md](ch01r/acceptance.md) — Hồ sơ nghiệm thu kỹ thuật gameplay CH01-R *(giữ tách riêng vì được `07/QA` & `07/Decisions` dẫn chiếu; hợp đồng walkthrough hiện hành dùng **Core 04 — CH01 / Walkthrough B01–B08**)*.
- [graphics/ch01-visual-overhaul-dossier.md](graphics/ch01-visual-overhaul-dossier.md) — **Hồ sơ Tổng hợp Nâng cấp Đồ họa, Mỹ thuật, Cutscene AN01, Kinh dị 5 Trụ cột, Gameplay/Cốt truyện & Âm thanh/UX/Bản sắc** *(hợp nhất 13 phần: đại tu ngoại cảnh `LOC01`, hành lang/quầy `HALL`/`STAFF`, nâng cấp AAA CH01, chi tiết đạo cụ CH01, mỹ thuật CH01 nền, Cutscene `AN01` v2.0/v3.0/v3.1 `DEC-V37-AN01-02/03`, Đại tu 5 trụ cột Kinh dị AAA CH01 `DEC-V38-CH01-AAA-01`, Chất lượng Góc nhìn Người chơi `DEC-V39-POV-FIDELITY-01`, Trải nghiệm Kinh dị 5 Trụ cột `DEC-V41-HORROR-EXP-01`, Nâng cấp Nhóm B & Nhóm C `DEC-V42-DESIGN-NARR-01` và Nâng cấp Nhóm D–E–F `DEC-V43-AUDIO-UX-ID-01`)*.

### 3.3. Mốc Nền M0 / M1 & Tọa độ Runtime (`docs/prototype/`)
- [prototype/layout.json](prototype/layout.json) & [prototype/campus-layout-concept.json](prototype/campus-layout-concept.json) — Dữ liệu tọa độ sống (`HospitalAuthoring.cs` & `Campus-v2`).
- [prototype/engine.md](prototype/engine.md) — Kết quả engine spike & chốt Unity 6.3 LTS / URP 17.3 (`TASK029` / `DEC-V2-04`; *dẫn chiếu bởi Core 06/07*).
- [prototype/research.md](prototype/research.md) — Register tư liệu nghiên cứu lịch sử & bệnh viện Việt Nam `R01–R41` (`TASK023`; *dẫn chiếu bởi Core 03/07 & `ThirdPartyNotices.md`*).
- [prototype/verification.md](prototype/verification.md) — Nhật ký kiểm chứng prototype M0-R/M1 *(hợp nhất kèm Phụ lục Mặt cắt & Mặt bằng nháp `TASK022`; dẫn chiếu bởi Core 01/04/06/07)*.
- [prototype/m1p-acceptance.md](prototype/m1p-acceptance.md) — Hồ sơ nghiệm thu M0-R & M1-P (`TASK025`; *dẫn chiếu bởi Core 07*).
