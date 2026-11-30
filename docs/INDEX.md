# Trung tâm Điều hướng & Kiến trúc Tài liệu · Ca trực cuối cùng

**Chuẩn tham chiếu duy nhất (Single Source of Truth):** **Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02`)** (`11/11` SHA-256 khóa tại [SHA256SUMS.txt](SHA256SUMS.txt)).

Workspace được thiết kế theo **kiến trúc Dual-Audience 5 tầng** phục vụ đồng thời **Người chủ dự án (đọc, duyệt, ra quyết định)** và **AI Agent (tra cứu tất định, tìm toàn văn, đóng gói ngữ cảnh 360°)** trên một nguồn chân lý duy nhất — tuyệt đối **không viết đặc tả song song**.

---

## Lộ trình Mở Tài liệu theo Vai trò (Quick Start)

| Vai trò | Điểm vào nhanh nhất | Mục tiêu chính |
| --- | --- | --- |
| **Chủ dự án / Director** | Mở **[portal.html](reference/portal.html)** *(100% offline trên trình duyệt)* · [executive-dashboard.md](reference/executive-dashboard.md) · [active-decisions.md](reference/active-decisions.md) | Xem KPI sống, danh sách chờ duyệt (`DEC-V36-CH01-02`, `TASK010`, `TASK026–028`), duyệt bản vẽ 2D & tìm kiếm toàn văn không cần mở Word/Excel. |
| **Narrative / Level Designer** | [canon-quickref.md](reference/canon-quickref.md) · [chapter-atlas.md](reference/chapter-atlas.md) · [Core 02](02_Narrative_Bible.docx) · [Core 04](04_Level_Chapter_Design.docx) | Đối chiếu Canon `CAN01–09`, Twist `PT01–07`, `CH01 B01–B08`, thoại `DEC-VO-01` và luồng 8 chương. |
| **Unity / Tech / Art Engineer** | [codebase-map.md](reference/codebase-map.md) · [Campus V2.0 Architecture](campus/an-sinh-campus-v2-architecture-spec.md) · [ThirdPartyNotices.md](../Prototype/ThirdPartyNotices.md) · [Core 03](03_World_Architecture_Bible.docx)/[05](05_Art_Audio_Bible.docx)/[06](06_Technical_Design_Document.docx) | Tra cứu ánh xạ Core ↔ 86 C# scripts ↔ `ArtSource/` ↔ `tools/`, tọa độ `layout.json` và chuẩn bản quyền `AR03`. |
| **QA / Playtest / Chuyên gia** | [docs/operations/README.md](operations/README.md) · [playtest-kit-task010.md](operations/playtest-kit-task010.md) · [specialist-review-dossiers.md](operations/specialist-review-dossiers.md) · [Campus V2.0 Acceptance](campus/an-sinh-campus-v2-acceptance-report.md) | Thực thi cổng con người `TASK010` (`0/6`) & `TASK026–028` (`0/3`), đối chiếu bằng chứng QA & benchmark build Windows. |
| **AI Agent (mọi phiên)** | [AGENTS.md](../AGENTS.md) → `python docs/agent/project_docs.py brief <ID>` / `search` / `dashboard` → `docs/reference/core-mirrors/*.md` | Đóng gói ngữ cảnh 360° trong 1 lệnh, grep tức thì, không rơi vào bẫy DEC lỗi thời, kiểm cổng `audit-docs` cuối phiên. |

---

## Quy hoạch 5 Tầng Workspace & Quy tắc Vị trí Hợp lệ

| Tầng & Thư mục | Vai trò duy nhất | Quy tắc quản trị & chống lệch nguồn |
| --- | --- | --- |
| **Tầng 0 · Control Plane:** `AGENTS.md`, `README.md`, `.agents/skills/ctcc-*/SKILL.md` | Luật vận hành, định tuyến 6 skill chuyên môn & quickstart | Root chỉ giữ đúng 2 tệp `.md` (`AGENTS.md`, `README.md`). |
| **Tầng 1 · Master SSoT:** `docs/01…07`, `dialogue_silent_exploration_runtime.json`, `RELEASE-NOTES.md`, `CHANGELOG.md`, `CANON-AUDIT.md`, `SHA256SUMS.txt` | **Nguồn chân lý duy nhất (khóa 11/11 SHA-256)** | Mọi thay đổi thiết kế đi qua `07/Decisions`, đồng bộ `01–07`, cập nhật `SHA256SUMS.txt` rồi chạy `build-reference`. |
| **Tầng 2A · Điều phối & Công cụ:** `docs/INDEX.md`, `docs/agent/`, `Prototype/ThirdPartyNotices.md` | Bản đồ tài liệu, bộ CLI v2.0 (`brief`, `search`, `dashboard`, `build-reference`, `audit-docs`) & bản quyền | `audit-docs` kiểm toàn bộ 100% liên kết trên mọi tệp `.md` toàn repo, không riêng 4 tệp điều phối. |
| **Tầng 2B · Kho Tham chiếu Tự động (`docs/reference/`):** `portal.html`, `executive-dashboard.md`, `active-decisions.md`, `canon-quickref.md`, `chapter-atlas.md`, `codebase-map.md`, `core-mirrors/01…07.md`, `search-index.json`, `manifest.json` | **Bản chiếu Read-Only biên dịch tự động từ Tầng 1** phục vụ đọc nhanh, grep tức thì và `git diff` từng dòng cho Word/Excel | **Cấm sửa tay.** Luôn tái tạo bằng `python docs/agent/project_docs.py build-reference`; `audit-docs` kiểm độ tươi mới qua `manifest.json`. |
| **Tầng 2C · Hồ sơ Vận hành & Cổng Mở (`docs/operations/`):** bộ playtest `TASK010`, hồ sơ chuyên gia `TASK026–028`, errata đã duyệt, register `R42–R50`, manifest WAV master | Bộ công cụ thực thi cho các cổng đang mở & chứng từ đang được `ThirdPartyNotices.md` dẫn chiếu | Không viết lại canon; mọi tài liệu lịch sử đã dọn được truy vết rõ về Git commit `345034c` trong [operations/README.md](operations/README.md). |
| **Tầng 3 · Phân hệ & Bằng chứng Kỹ thuật:** `docs/campus/`, `docs/ch01r/`, `docs/graphics/`, `docs/prototype/` | Đặc tả kỹ thuật phân hệ, tọa độ JSON cho Unity, bản vẽ 2D và báo cáo/ảnh nghiệm thu | Giữ nguyên đường dẫn JSON/ảnh được Unity & `tools/` đọc trực tiếp. Mọi `.md` mới đều phải đăng ký tại đây. |
| **Khu làm việc & Đầu ra:** `ArtSource/`, `Prototype/`, `tools/`, `output/` (`.gitignore`) | Mã nguồn Unity, file `.blend`, script dựng và bản build tạm | Không tạo tài liệu `.md` trong khu vực này (ngoại lệ duy nhất: `Prototype/ThirdPartyNotices.md`). |

---

## Tầng 1 — Core v3.6.2 · Campus V2.0 Sync (Single Source of Truth)

> Kiểm toàn vẹn bằng `python docs/agent/project_docs.py check` và `python docs/agent/project_docs.py audit-docs`.

| Tệp | Phạm vi sở hữu | Bản chiếu Markdown (Read-Only) |
| --- | --- | --- |
| [01_Game_Design_Document.docx](01_Game_Design_Document.docx) | Vòng chơi, UX, phạm vi sản phẩm, hợp đồng trải nghiệm & khám phá im lặng v3.6.2 | [01_Game_Design_Document.md](reference/core-mirrors/01_Game_Design_Document.md) |
| [02_Narrative_Bible.docx](02_Narrative_Bible.docx) | Canon `CAN01–09`, `WR01–08`, timeline 1987–2013, 8 chương, 4 kết thúc | [02_Narrative_Bible.md](reference/core-mirrors/02_Narrative_Bible.md) |
| [03_World_Architecture_Bible.docx](03_World_Architecture_Bible.docx) | Kiến trúc quần thể An Sinh (**`Campus-v2`, `DEC-WORLD-02`**), 6 khối `K-A`–`K-F` + `B1` + `UT-01..05`, cao độ & bản vẽ 1:1 Unity | [03_World_Architecture_Bible.md](reference/core-mirrors/03_World_Architecture_Bible.md) |
| [04_Level_Chapter_Design.docx](04_Level_Chapter_Design.docx) | Tuyến chơi `CH01–08`, **nguồn walkthrough CH01 B01–B08 duy nhất**, trigger, checkpoint & bảng thoại | [04_Level_Chapter_Design.md](reference/core-mirrors/04_Level_Chapter_Design.md) |
| [05_Art_Audio_Bible.docx](05_Art_Audio_Bible.docx) | Ngôn ngữ hình ảnh R/B/M & Ánh sáng trung tính `N`, kit 34 Cycles + 191 PBR/biển, âm thanh/VO (82 VO + 14 barks), `INNER_SUB_SILENT` & giấy phép | [05_Art_Audio_Bible.md](reference/core-mirrors/05_Art_Audio_Bible.md) |
| [06_Technical_Design_Document.docx](06_Technical_Design_Document.docx) | Kiến trúc module, phân vùng 3D XYZ `zoneBounds` (8 scene additive), `Umbra Occlusion`, Save v7, `SilentThoughtSubtitle`, validator `VAL-V3-01` | [06_Technical_Design_Document.md](reference/core-mirrors/06_Technical_Design_Document.md) |
| [07_Production_Database.xlsx](07_Production_Database.xlsx) | **28 sheet** dữ liệu chuẩn: `Dialogue` (143), `Voice Bible & Barks`, `Decisions` (77), `Backlog` (100), `QA` (150), `Assets`, `Locations` | [07_Production_Database_Summary.md](reference/core-mirrors/07_Production_Database_Summary.md) |
| [dialogue_silent_exploration_runtime.json](dialogue_silent_exploration_runtime.json) | Projection JSON chuẩn runtime Unity (`DEC-VO-01`, `ch01WorldFirst`, 143 dòng, 14 `ambientBarks`) | *(JSON trực tiếp)* |
| [RELEASE-NOTES.md](RELEASE-NOTES.md) | Ghi chú phát hành `Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02)` và lịch sử `v3.5 → v3.6.2` | — |
| [CHANGELOG.md](CHANGELOG.md) | Nhật ký thay đổi hợp nhất từ Core v3.0 → v3.6.2 · Campus V2.0 Sync | — |
| [CANON-AUDIT.md](CANON-AUDIT.md) | Biên bản kiểm toán canon và tính liên tục xuyên suốt các phiên bản Core | — |
| [SHA256SUMS.txt](SHA256SUMS.txt) | Bản kê SHA-256 khóa **11/11 tệp** gói Core chính thức | — |

---

## Tầng 2A — Điều phối, Bộ Công cụ CLI v2.0 & Bản quyền

- [AGENTS.md](../AGENTS.md) — Luật vận hành workspace, quy hoạch 5 tầng, cổng đồng bộ cuối phiên & định tuyến 6 skill.
- [README.md](../README.md) — Cổng vào dự án, điều khiển, lệnh dựng/kiểm chứng và liên kết tra cứu nhanh.
- [agent/README.md](agent/README.md) — Sổ tay vận hành AI Agent: bản đồ nguồn, giải quyết chênh lệch, CLI v2.0 và cổng M0–M5.
- [agent/project_docs.py](agent/project_docs.py) — Bộ CLI v2.0 (`dashboard`, `brief`, `search`, `decisions`, `status`, `task`, `doc`, `sheet`, `build-reference`, `check`, `hashes`, `audit-docs`), kết hợp [ref_builder.py](agent/ref_builder.py) và [portal_builder.py](agent/portal_builder.py).
- [Prototype/ThirdPartyNotices.md](../Prototype/ThirdPartyNotices.md) — Hồ sơ nguồn tài nguyên, quyền sử dụng & tuân thủ `AR03` của bản dựng.

---

## Tầng 2B — Kho Tham chiếu Tự động (`docs/reference/` · Read-Only)

- [reference/README.md](reference/README.md) — Hướng dẫn sử dụng kho tham chiếu tự động cho chủ dự án và AI agent.
- [reference/portal.html](reference/portal.html) — **Cổng tra cứu tương tác offline** (mở trực tiếp trên trình duyệt: KPI sống, tìm kiếm toàn văn không dấu, trình đọc Core 01–06, Explorer 8 chương, Decision/Canon Matrix, lọc thoại `DEC-VO-01`, thư viện bản vẽ Lightbox, Backlog/QA/Codebase).
- [reference/executive-dashboard.md](reference/executive-dashboard.md) — Bảng điều khiển KPI tính trực tiếp (thay thế Excel `[cache=trống]`), tiến độ M0–M5 và danh mục cần chủ duyệt.
- [reference/active-decisions.md](reference/active-decisions.md) — Sổ 77 Quyết định phân tách rõ `Chờ duyệt` / `Đang hiệu lực` / `Kế thừa & Thay thế một phần`.
- [reference/canon-quickref.md](reference/canon-quickref.md) — Sổ tay tra nhanh Canon Matrix, Plot Twists, Ending Matrix, PZ10, 12 Bệnh nhân & Voice Bible.
- [reference/chapter-atlas.md](reference/chapter-atlas.md) — Bản đồ sản xuất hợp nhất 8 chương `CH01–CH08`.
- [reference/codebase-map.md](reference/codebase-map.md) — Bản đồ ánh xạ Core ↔ Unity Scenes/Shaders/86 C# scripts ↔ `ArtSource/` ↔ `tools/`.
- [reference/search-index.json](reference/search-index.json) & [reference/manifest.json](reference/manifest.json) — Chỉ mục tìm kiếm toàn văn & dấu vân tay khóa đồng bộ với Tầng 1.
- `docs/reference/core-mirrors/01…07.md` — 7 bản chiếu Markdown 1:1 của `Core 01–07` (phục vụ grep & `git diff` từng dòng).

---

## Tầng 2C — Hồ sơ Vận hành & Cổng Duyệt Đang Mở (`docs/operations/`)

- [operations/README.md](operations/README.md) — Tổng quan các cổng con người đang mở & **Bảng truy vết Lưu trữ Git (`345034c`)** cho đường dẫn lịch sử cũ.
- [operations/playtest-kit-task010.md](operations/playtest-kit-task010.md) — Bộ điều phối Playtest mù 6 người chơi mới (`TASK010` — **MỞ 0/6**).
- [operations/specialist-review-dossiers.md](operations/specialist-review-dossiers.md) — Hồ sơ thẩm định 3 chuyên gia độc lập (`TASK026`, `TASK027`, `TASK028` — **MỞ 0/3**).
- [operations/human-review-checklist.md](operations/human-review-checklist.md) — Phiếu kiểm duyệt trực tiếp trên bản dựng Windows cho cụm hiện vật CH01.
- [operations/design-lock-errata.md](operations/design-lock-errata.md) — Các điểm Errata đã chủ dự án phê duyệt (`EVT026`, `E03`).
- [operations/research-r42-r50-art-direction.md](operations/research-r42-r50-art-direction.md) — Register nghiên cứu lịch sử mở rộng `R42–R50` (được `ThirdPartyNotices.md` dẫn chiếu).
- [operations/audio-research-and-pipeline.md](operations/audio-research-and-pipeline.md) — Quy trình kỹ thuật âm thanh, mastering −4 dBTP và TTS tạm.
- [operations/audio-masters-m2.json](operations/audio-masters-m2.json) & [operations/audio-masters-ch03.json](operations/audio-masters-ch03.json) — Chứng từ dấu vân tay WAV master M2 & CH03.

---

## Tầng 3 — Hồ sơ Kiến trúc, Nghiệm thu & Tọa độ Kỹ thuật theo Phân hệ

### 3.1. Quần thể Bệnh viện An Sinh (`docs/campus/`)
- [campus/an-sinh-campus-v2-architecture-spec.md](campus/an-sinh-campus-v2-architecture-spec.md) — Đặc tả kiến trúc thực tế 1987–2012 (6 khối `K-A`–`K-F`, `B1`, `UT-01..05`, 34 asset Blender Cycles, vật liệu PBR & âm thanh 48 kHz).
- [campus/an-sinh-campus-v2-acceptance-report.md](campus/an-sinh-campus-v2-acceptance-report.md) — **Báo cáo Nghiệm thu Campus V2.0**: đối chiếu Trước/Sau & bệnh viện thực tế, build Windows x64 (`5067c303b457`), Module QA `38/38`, benchmark 1080p, 6 bảng `N/R/B` & 3 bản vẽ 2D ([campus-master-plan.png](campus/campus-master-plan.png), [campus-floors-B1-3F.png](campus/campus-floors-B1-3F.png), [campus-sections.png](campus/campus-sections.png)).

### 3.2. Chương 01 & Tái cấu trúc `CH01-R` (`docs/ch01r/`)
- [ch01r/art-production.md](ch01r/art-production.md) — Báo cáo đợt nâng cấp mỹ thuật CH01 đã tích hợp trên `main`.
- [ch01r/acceptance.md](ch01r/acceptance.md) — Hồ sơ nghiệm thu kỹ thuật CH01-R mốc lịch sử (hợp đồng walkthrough hiện hành dùng **Core 04 — CH01 / Walkthrough B01–B08**).

### 3.3. Nghiên cứu & Nâng cấp Đồ họa / Môi trường (`docs/graphics/`)
- [graphics/loc01-exterior-overhaul-report.md](graphics/loc01-exterior-overhaul-report.md) — Báo cáo đại tu ngoại cảnh & mặt tiền `K-A` (`LOC01`, 18 asset Cycles PBR).
- [graphics/hall-staff-overhaul-report.md](graphics/hall-staff-overhaul-report.md) — Báo cáo đại tu kiến trúc & quầy điều dưỡng `HALL` / `STAFF` (25 asset Cycles PBR).
- [graphics/ch01-aaa-upgrade-report.md](graphics/ch01-aaa-upgrade-report.md) — Báo cáo nâng cấp đồ họa AAA cho CH01 (`ch01-aaa-upgrade`).
- [graphics/ch01-object-detail-report.md](graphics/ch01-object-detail-report.md) — Báo cáo chi tiết đạo cụ & tương tác CH01.

### 3.4. Mốc Nền M0 / M1 & Tọa độ Runtime (`docs/prototype/`)
- [prototype/layout.json](prototype/layout.json) — Tọa độ cốt lõi (được `Prototype/Assets/CTCC/Editor/HospitalAuthoring.cs` đọc trực tiếp).
- [prototype/campus-layout-concept.json](prototype/campus-layout-concept.json) — Dữ liệu tọa độ 6 khối, tầng hầm `B1` & 5 trạm `UT-01..05` (`revision: Campus-v2`).
- [prototype/engine.md](prototype/engine.md) — Kết quả engine spike & chốt Unity 6.3 LTS / URP 17.3 (`TASK029` / `DEC-V2-04`).
- [prototype/research.md](prototype/research.md) — Register tư liệu nghiên cứu lịch sử & bệnh viện Việt Nam `R01–R41` (`TASK023`).
- [prototype/layout.md](prototype/layout.md) — Mặt cắt & kích thước nháp lõi M0 (`TASK022`).
- [prototype/verification.md](prototype/verification.md) — Nhật ký kiểm chứng prototype lõi M1.
- [prototype/m1p-acceptance.md](prototype/m1p-acceptance.md) — Hồ sơ nghiệm thu M0-R & M1-P (`TASK025`).
