# Vận hành dự án Ca trực cuối cùng

Áp dụng cho toàn workspace. Bắt đầu ở thư mục chứa `AGENTS.md` và `docs/`. “Ca trực cuối cùng” là game FPS kinh dị điều tra độc lập trong bệnh viện An Sinh hư cấu. Vòng chơi chính đi từ quan sát và đối chiếu vật chứng đến quyết định về hồ sơ, rồi thấy hậu quả trong không gian. Thiết kế giữ nhân tính của bệnh nhân, quyền để ngỏ và khả năng sửa sai của người chơi.

## Chọn skill

| Đầu việc chính | Skill |
| --- | --- |
| Yêu cầu build chung, chọn task, M0–M5, engine spike, đồng bộ tài liệu hoặc chốt milestone | [ctcc-production](.agents/skills/ctcc-production/SKILL.md) |
| Controller, tương tác, evidence, F101, puzzle/gate, R/B/M, save, AI, journal và ending logic | [ctcc-gameplay](.agents/skills/ctcc-gameplay/SKILL.md) |
| Bản đồ, mặt cắt, LOC, greybox, beat, checkpoint, route và encounter | [ctcc-level](.agents/skills/ctcc-level/SKILL.md) |
| Canon, timeline, reveal, thoại, prop text, vignette và nội dung ending | [ctcc-narrative](.agents/skills/ctcc-narrative/SKILL.md) |
| Reference, vật liệu, mesh, model, ánh sáng, audio, VO, caption và quyền sử dụng | [ctcc-art-audio](.agents/skills/ctcc-art-audio/SKILL.md) |
| Test, regression, playtest, nghiệm thu hoặc xác minh một claim trên build | [ctcc-qa](.agents/skills/ctcc-qa/SKILL.md) |

Đọc skill sở hữu đầu việc. Đọc thêm skill liên quan khi thay đổi chạm sang hợp đồng khác, chẳng hạn sửa cue hé lộ phải tra narrative, gameplay và các ca QA tương ứng. Mở [hướng dẫn vận hành](docs/agent/README.md) khi cần chọn nguồn, xử lý mâu thuẫn hoặc lập bằng chứng bàn giao.

## Nguồn chân lý & Luồng tra cứu nhanh (Dual-Audience Architecture)

- Dùng [Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02`)](docs/agent/README.md#bảy-nguồn-sở-hữu) làm bộ nguồn chính thức duy nhất (**Single Source of Truth — Tầng 1**) tại `docs/Core/01…07` kèm `docs/Core/dialogue_silent_exploration_runtime.json`. Core 01 sở hữu mục tiêu gameplay và UX, Core 02 sở hữu canon và WR, Core 03 sở hữu không gian vật lý (`Campus-v2`, 6 khối + B1 + `UT-01..05`), Core 04 sở hữu luồng chương và walkthrough CH01 B01–B08 duy nhất, Core 05 sở hữu art/audio, Core 06 sở hữu contract kỹ thuật, Core 07 sở hữu dữ liệu và trạng thái sản xuất. Tra câu thoại ở `07/Dialogue` (10+ cột kèm `Presentation Mode`), quy chuẩn xưng hô/bark ở `07/Voice Bible & Barks`, văn bản vật chứng ở `07/Evidence Specs` và bối cảnh phát ở Core 04.
- **Tra cứu hiệu suất cao cho AI Agent (Tầng 2B — Read-Only):** Trước khi mở rời rạc nhiều tệp Word/Excel, ưu tiên dùng bộ CLI v2.0 để đóng gói đủ ngữ cảnh và tránh rơi vào DEC đã bị thay thế:
  - `python docs/agent/project_docs.py dashboard` — KPI sống & quyết định đang chờ chủ duyệt.
  - `python docs/agent/project_docs.py brief <ID>` — Hồ sơ 360° cho bất kỳ thực thể nào (`CH01`, `TASK007-A`, `LOC03`, `E11`, `F101`, `DEC-WORLD-02`…).
  - `python docs/agent/project_docs.py search "<từ khóa>"` — Tìm toàn văn không phân biệt dấu khắp Core `01–07`, JSON, báo cáo & mã nguồn.
  - `python docs/agent/project_docs.py decisions --status pending` — Kiểm tra các quyết định chờ duyệt và chuỗi kế thừa DEC.
  - Có thể `read_file` / `grep` trực tiếp trên các bản chiếu chỉ đọc tại `docs/reference/` ([PROJECT-HANDBOOK.md](docs/reference/PROJECT-HANDBOOK.md), [DESIGN-REFERENCE.md](docs/reference/DESIGN-REFERENCE.md), `core-mirrors/01…07.md`). Khi có nghi ngờ định dạng/công thức/ảnh gốc, đối chiếu lại `docs/Core/01…07`.
- Tra `07/Decisions` và `07/Changelog` theo ID. Áp dụng `DEC-V31`, `DEC-V32`, `DEC-V33`, `DEC-V331`, `DEC-NPR01`, `DEC-VO-01`, `DEC-V34-01–03`, `DEC-V35-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01` và `DEC-WORLD-02` tại các điểm đã sửa. Xem [cách áp dụng quyết định](docs/agent/README.md#giải-quyết-chênh-lệch-giữa-nguồn) và [ghi chú phát hành](docs/Core/RELEASE-NOTES.md). Xác minh tiến độ theo build và ca QA tương ứng.
- Với CH01 B01–B08, **Core 04 (`docs/Core/04_Level_Chapter_Design.docx` — CH01 / Walkthrough B01–B08)** là nguồn walkthrough duy nhất *(bản walkthrough rời cũ lưu trữ lịch sử tại Git commit `345034c`; xem bảng truy vết tại [docs/operations/human-gates-and-errata.md](docs/operations/human-gates-and-errata.md))*. Áp dụng hộp thư ngoài cổng `T01`/`T02`, `Pocket Note` CH01 chỉ đọc lại, `DEC-VO-01` (0 VO độc thoại khám phá tự do của Minh, 82/143 dòng VO, 28 `INNER_SUB_SILENT`, 12 `CUT_TO_JOURNAL`) và phản hồi im lặng tại `LOC01` sau `T09`. Giữ 143 stable ID, schema save v7 và các gate đã khóa theo Core v3.6.2.
- Khi bắt đầu việc sản xuất, đọc `07/Roadmap` và `07/Backlog` tại thời điểm làm (`python docs/agent/project_docs.py status` và `task <ID>`). Dẫn theo chuỗi task → mục nguồn và ID liên quan → thay đổi → ca QA → kết quả và bằng chứng theo build. Giữ các ID đã được dùng trong scene, dữ liệu và save.
- Khi phát hiện skill hoặc tài liệu liên quan đến task có chỉ dẫn mâu thuẫn hoặc đã lỗi thời, dừng thực hiện task và báo người dùng. Nêu vị trí nguồn, nội dung bị lệch, căn cứ đối chiếu, ảnh hưởng đến task và phương án xử lý. Chỉ tiếp tục sau khi người dùng quyết định nguồn áp dụng hoặc cách xử lý.
- Đưa thay đổi thiết kế đang đề xuất vào luồng `07/Decisions`. Sau khi chốt, đồng bộ các nguồn bị tác động và ghi `07/Changelog`.
- Tự chạy các kiểm tra có thể thực hiện trong môi trường hiện tại. Trạng thái hoàn thành bám điều kiện Pass của từng task. Ghi riêng kết quả rà tài liệu, mô phỏng, chạy build, playtest và review chuyên gia theo bằng chứng thực tế.
- **Không đưa chú thích hiệu ứng từ tài liệu vào game (Rule bắt buộc — xem [.agents/rules/no-doc-effect-annotations-in-game.md](.agents/rules/no-doc-effect-annotations-in-game.md)):** Mọi mô tả/chú thích hiệu ứng âm thanh, ánh sáng, chuyển động và `stageDirection` trong tài liệu (`Core 01–07`, `07/Dialogue`) chỉ dùng làm chỉ dẫn triển khai bằng âm thanh, VFX, ánh sáng, animation và tương tác 3D (Show, Don't Tell) — tuyệt đối không hiển thị thành dòng chữ chú thích mặc định trên HUD (`ui.Caption`/`Toast`/`Prompt`) hoặc gắn tiền tố hiệu ứng `directionalPrefix` trước thoại, và không rò mã tài liệu (`CHxx-Dxx`, `POST-Dxx`, `LOCxx`) ra màn hình người chơi. Ngoại lệ duy nhất là phụ đề SFX trợ năng khiếm thính Nhóm B đã khóa (`DEC-V37-AN01-03`/`DEC-V44-P0-STABILIZATION-01`) **bắt buộc** đặt sau cờ `Options.sfxCaptions` (mặc định `false`).

## Quản trị Tài liệu & Cổng Đồng bộ Cuối Phiên (Bắt buộc)

1. **Vị trí đặt tệp hợp lệ (Whitelist 5 tầng — Cấm tạo tài liệu lung tung):**
   - **Root (Tầng 0):** chỉ được có `AGENTS.md` và `README.md`. Tuyệt đối không tạo tệp `.md`, ghi chú, báo cáo hay kế hoạch ở root.
   - **`Prototype/`:** chỉ được có `Prototype/ThirdPartyNotices.md`. Không tạo tài liệu thiết kế/báo cáo trong `Prototype/`.
   - **`docs/Core/` (Tầng 1):** `01…07`, `dialogue_silent_exploration_runtime.json`, `RELEASE-NOTES.md`, `CHANGELOG.md`, `CANON-AUDIT.md`, `SHA256SUMS.txt`.
   - **Tầng 2:** `docs/Core/INDEX.md`, `docs/agent/` (công cụ & sổ tay AI), `docs/reference/` (**kho tham chiếu + `portal.html` sinh tự động — cấm sửa tay**), `docs/operations/` (hồ sơ cổng mở `TASK010`/`TASK026–028`, errata đã duyệt & chứng từ âm thanh/nghiên cứu).
   - **`docs/` (Tầng 3 — theo phân hệ):** `docs/campus/` (kiến trúc quần thể & nghiệm thu Campus), `docs/ch01r/` (CH01 & tái cấu trúc CH01-R), `docs/graphics/` (đồ họa/rendering), `docs/prototype/` (JSON tọa độ & mốc nền M0/M1). **Cấm tự ý mở thư mục mới trong `docs/`** khi chưa cập nhật whitelist tại [docs/Core/INDEX.md](docs/Core/INDEX.md) và [docs/agent/project_docs.py](docs/agent/project_docs.py).
   - **Tài liệu nháp / file tạm:** chỉ ghi vào thư mục artifact/scratch của phiên hoặc `output/` (`.gitignore`), tuyệt đối không vứt vào workspace và không đặt link Markdown trỏ sang `output/`.
2. **Chống trùng lặp (Zero Parallel Spec):** Không viết lại canon, bảng thoại, quy tắc puzzle hay walkthrough song song trong các tệp `.md`. Báo cáo trong `docs/campus|ch01r|graphics/` chỉ ghi phạm vi kỹ thuật, kết quả build/QA/ảnh và trỏ liên kết về `docs/Core/01…07`. Mọi tệp trong `docs/reference/` là đầu ra biên dịch tự động 100% từ Tầng 1. Mọi `.md` do người/agent viết trong `docs/` **bắt buộc** phải đăng ký vào [docs/Core/INDEX.md](docs/Core/INDEX.md) ngay trong phiên.
3. **Cổng Đồng bộ Cuối Phiên (Session-End Core Sync Gate):** Trước khi báo hoàn thành bất kỳ phiên nào có thay đổi về **mặt bằng/kiến trúc/phòng/cao độ, gameplay/gate/save, canon/thoại, asset/vật liệu/âm thanh, hiệu năng, tài liệu điều phối hoặc kết quả QA/build**, agent **bắt buộc** phải:
   - Cập nhật Core sở hữu tương ứng (`01–06`) và `07_Production_Database.xlsx` (`Decisions`, `Locations`/`Assets`/`Backlog`/`QA`/`Changelog` theo phạm vi tác động); không sửa `dialogue_silent_exploration_runtime.json` nếu không đổi thoại/contract `VAL-V3-01`.
   - Cập nhật `docs/Core/RELEASE-NOTES.md`, `docs/Core/CHANGELOG.md`, `docs/Core/INDEX.md`, `Prototype/ThirdPartyNotices.md` (nếu thêm asset/audio) và tính lại `docs/Core/SHA256SUMS.txt` (`11/11`) nếu Tầng 1 thay đổi.
   - Chạy **`python docs/agent/project_docs.py build-reference`** để đồng bộ toàn bộ `docs/reference/` và `portal.html` theo SHA-256 mới nhất.
   - Chạy **`python docs/agent/project_docs.py check`** và **`python docs/agent/project_docs.py audit-docs`** — chỉ được phép kết thúc phiên khi cả hai lệnh trả về **exit 0** (11/11 SHA-256 khớp, 0 tệp sai vị trí, 0 liên kết gãy trên toàn repo, 100% đăng ký `INDEX.md`, `docs/reference/` tươi mới 100% và 143/143 thoại đồng bộ).
