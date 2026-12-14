# Hệ thống vận hành & Tra cứu AI Agent · Ca trực cuối cùng

[AGENTS.md](../../AGENTS.md) chọn skill theo đầu việc. **Core v3.6.2 · Campus V2.0 Sync (`DEC-WORLD-02`)** tại `docs/Core/01…07` và [dialogue_silent_exploration_runtime.json](../Core/dialogue_silent_exploration_runtime.json) là **Nguồn chân lý duy nhất (Tầng 1 — SSoT)** của dự án (`11/11` SHA-256 khóa tại [SHA256SUMS.txt](../Core/SHA256SUMS.txt)).

Để tăng tốc tra cứu cho cả **Người chủ dự án** và **AI Agent** mà không tạo đặc tả song song hay phân mảnh tệp nhỏ, hệ thống biên dịch tự động một **Kho Tham chiếu Read-Only (Tầng 2B)** gọn sạch tại `docs/reference/` (gồm [portal.html](../reference/portal.html), [PROJECT-HANDBOOK.md](../reference/PROJECT-HANDBOOK.md), [DESIGN-REFERENCE.md](../reference/DESIGN-REFERENCE.md) và 7 bản chiếu Markdown `core-mirrors/01…07.md`), được kiểm độ tươi mới tự động bằng `manifest.json` trong `audit-docs`. Các cổng con người đang mở (`TASK010`, `TASK026–028`), errata đã duyệt và bảng truy vết Git archive (`345034c`) gom trọn trong [human-gates-and-errata.md](../operations/human-gates-and-errata.md).

## Điều phối công việc (1-Shot Brief Workflow)

```mermaid
flowchart TD
    A[Yêu cầu và đầu ra] --> B[Chọn skill & chạy brief ID / dashboard]
    B --> C[Đối chiếu DEC hiệu lực, dependency & nguồn Tầng 1]
    C --> D[Triển khai trong phạm vi đã xác định]
    D --> E[Chạy ca QA phù hợp]
    E --> F[Ghi build, kết quả và bằng chứng]
    F --> G[Đồng bộ Core 01–07 + build-reference + check + audit-docs]
    E -->|Lỗi| D
```

Với yêu cầu đi qua nhiều khâu, chọn skill theo đầu ra chính và chạy `python docs/agent/project_docs.py brief <ID>` ngay ở bước đầu để gom đầy đủ DEC hiệu lực, Events, Puzzles, Evidence, Dialogue, QA và mã nguồn liên quan trong một lượt. Ghi vị trí chính xác bằng heading Word hoặc tên sheet và ID dòng.

## Bảy nguồn sở hữu (Tầng 1 — SSoT)

| Nguồn | Dùng để quyết định | Tra nhanh |
| --- | --- | --- |
| [Core 01 Game Design](../Core/01_Game_Design_Document.docx) | Vòng chơi, UX, phạm vi sản phẩm và mục tiêu chất lượng | §2 hệ thống chơi, §3 quản trị sản xuất, §6 hợp đồng trải nghiệm v3.6.2 |
| [Core 02 Narrative](../Core/02_Narrative_Bible.docx) | Canon, tri thức nhân vật, WR, ending và hậu đề | §1.3 CAN01–09, §2 timeline, §3 các chương/ending, §4 nhân vật, §§5–10 |
| [Core 03 World & Architecture](../Core/03_World_Architecture_Bible.docx) | Hình học R, mặt bằng 6 khối + B1 + `UT-01..05`, cao độ, tuyến sử dụng, xuất xứ vật chứng và tính thời kỳ | §§3.1–3.6, §6.1 W-Q01–07, §8 liên tục 2005/2012, `DEC-WORLD-01/02/03` |
| [Core 04 Level & Chapter](../Core/04_Level_Chapter_Design.docx) | Tuyến CH01–08, **nguồn walkthrough CH01 B01–B08 duy nhất**, trigger, checkpoint và hậu đề | §1, `CH01 / Walkthrough B01–B08`, heading từng chương và phần V3.1–V3.6.2 |
| [Core 05 Art & Audio](../Core/05_Art_Audio_Bible.docx) | Vật liệu, kit, lighting, cue/mixer/VO (82 dòng VO + 14 bark, WCAG AA `INNER_SUB_SILENT`), license | §§01–04 và phần V3.1–V3.6.2 |
| [Core 06 Technical Design](../Core/06_Technical_Design_Document.docx) | Module, schema, gate, giao dịch, save, 2 kênh phụ đề (`SilentThoughtSubtitle`), validator & kiểm kỹ thuật | §§01–04, Save v7, mục validator kích thước An Sinh và phần V3.1–V3.6.2 |
| [Core 07 Production Database](../Core/07_Production_Database.xlsx) | 28 sheet dữ liệu theo ID, master Dialogue (10+ cột `DEC-VO-01`) & Voice Bible, 77 quyết định, 100 task và 150 QA | Nhóm sheet theo bảng dưới (hoặc dùng `brief`/`search`) |

| Việc đang làm | Sheet Core 07 mở theo nhu cầu |
| --- | --- |
| Chọn việc và nghiệm thu | `Roadmap`, `Backlog`, `Decisions`, `Changelog`. Dùng lệnh `dashboard` thay cho `Dashboard` Excel khi `[cache=trống]`. |
| Luồng chơi và triển khai | `Chapter gates`, `Events`, `Puzzle specs`, `Locations`, `Evidence Specs`. |
| Nội dung và kiểm tiết lộ | `Dialogue`, `Voice Bible & Barks`, `Patients`, `Timeline`, `Reveal order`, `Plot twists`, `Foreshadowing`, `Payoff`. |
| Đối chiếu quy tắc giữa chương | `Canon Matrix`, `Provenance Matrix`, `PZ10 Matrix`, `Ending Matrix`, `Mystery Matrix`. |
| Kiểm nguồn và độ tin cậy | `Canon checks`, `Narrative QA`, `QA`, `Research`, `Assets`. |

Mã `DOCxx` trong đoạn cũ dùng bảng chuyển đổi Core 01 §4. Chẳng hạn `DOC06` cũ về twist/manh mối đã chuyển sang `07/Plot twists`, `Foreshadowing` và `Payoff`. Core 06 hiện hành là Technical Design.

## Cơ chế nối các skill

- Mỗi manh mối bắt buộc có dấu hiệu trong cảnh, nguồn và vị trí rõ, thao tác cho người chơi suy luận, kết quả cập nhật state và cách lấy lại. R là hiện thực vật lý, B trình bày hệ quả của hồ sơ, M tái hiện một phần quá khứ đã cố định. Tái sử dụng địa hình và landmark R/B. Mọi gói công bố lấy từ chứng cứ vật lý đủ provenance, E08 được đánh dấu nonexport.
- Đường dạy chính là F101/OBS101 ở CH01 → ký A/B hoặc hoàn tất đánh dấu, liên kết và kết luận C → G01 → E11 đủ ba phần và E12 vật lý ở CH02 → G02 và xác thực C01. Điều tra sau đó đi từ tồn tại C02, sự thật về Lan, lối sau bị bịt đến mâu thuẫn phiếu nội bộ.
- Sau G06, PZ09 mở M. Xem hoặc skip đủ ba đoạn M để hoàn tất E08 với transcript tương ứng. G07 đọc năm phản bác PZ10 đã commit qua UI Chất vấn riêng. AN08 xác nhận snapshot cuối cho bốn ending. Hồ sơ ghi 13 thi thể gồm 12 người chết do cháy và một người vô danh chết trước cháy. C12 được chuyển sống lúc 02:50, giữ danh tính chưa xác định và nằm ngoài số thi thể.
- Với END03/04, hoàn tất B02 hoặc fallback AN08 qua xem/skip tự thu liên gốc `PROP-XK12` từ túi Bảy vào manifest nguồn R. Inspect 3D là tùy chọn. Bảy nộp phần ngoài độc lập ở cả bốn ending. Chỉ hậu đề END04 xác nhận S-12 còn sống tại Cơ sở 02 năm 2013.
- Nhịp đi từ nỗi sợ của không gian quen mà sai lệch, qua An như người dẫn đường, đến thực thể báo trước bằng cue, rồi chuyển thành đối đầu qua chứng cứ. Test manh mối ở chế độ mute, bàn phím và giảm chuyển động theo Core 04/05 và `07/QA`.

## Giải quyết chênh lệch giữa nguồn

1. Đối chiếu Core sở hữu chủ đề và sổ [PROJECT-HANDBOOK.md](../reference/PROJECT-HANDBOOK.md) *(Phần II · Sổ Quyết định)* / `07/Decisions` theo ID. Áp dụng `DEC-V31-01–08`, `DEC-V32-01–05`, `DEC-V33-01–07`, `DEC-V331-01–02`, `DEC-NPR01-01–05`, `DEC-VO-01`, `DEC-V34-01–03`, `DEC-V35-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01` và `DEC-WORLD-02/03` tại các điểm sửa. Đọc Chapter và Context từ `Dialogue` khi gặp ID cũ.
2. Nếu skill hoặc tài liệu liên quan đến task có chỉ dẫn mâu thuẫn hay lỗi thời, áp dụng quy định trong [AGENTS.md](../../AGENTS.md#nguồn-chân-lý--luồng-tra-cứu-nhanh-dual-audience-architecture). Dừng task và báo người dùng vị trí nguồn, nội dung bị lệch, căn cứ đối chiếu, ảnh hưởng và phương án xử lý.
3. Khi thay đổi được chốt trong phạm vi, cập nhật nơi sở hữu ở Tầng 1 trước, đồng bộ các tham chiếu bị tác động theo ID, cập nhật `SHA256SUMS.txt`, rồi chạy **`build-reference` → `check` → `audit-docs`** đạt exit 0 trước khi bàn giao.

| Điểm dễ lệch giữa các phiên bản | Cách vận hành |
| --- | --- |
| Tin công bố và phân loại thi thể | CH01 tiếp nhận tin báo 13 tử vong. CH03 xác thực sự tồn tại C02. CH08 dùng E04, E09 và PROP-XK12 để phân loại 13 thi thể và xác lập việc chuyển sống C12. Tra CAN02/CAN08, `07/Canon Matrix` và `Reveal order`. |
| E10 và sửa phiếu | CH01 chỉ seed E10a. CH02 cho sửa F101 ở AN02, giữ firstDecision. E10 hoàn chỉnh sau E10b ở CH06. Tra Core 04 CH02 B05 và DEC-CH06. |
| `CH01-D16b` có Chapter CH04 | Phát tại CH04 B06 sau H05/PT02. Tra guard riêng của `CH04-D06` trong Context. Kiểm V22-Q03 và V31-Q01. |
| Trục thang S1 và cổng phụ LOC01 | S1 trong nhà nối LOC02 ⇄ LOC05 ⇄ LOC07 trong R. Riêng cửa xả sân S1 bị chắn ở R, thông ở M CH05. LOC01 chốt sau T08. B07 cho thử kéo một lần theo Core 04, cổng trở về chốt sau T09. WR05 giữ phản hồi chủ quan của Minh đến G08. Tra `DEC-V37-AN01-03`, `DEC-CH01-PROP-01` và `V33-Q05`. |

## Cổng sản xuất (M0–M5)

| Mốc | Cần chứng minh theo Core 07 |
| --- | --- |
| M0 | Hoàn thành TASK001/022/023/029. |
| M1 | M0 pass, LOC03 thử qua module thực với F101 ba nhánh, R/B, save và E11/E12. TASK025 nghiệm thu các phần phụ thuộc và blocker. |
| M2 | Vertical slice 20–30 phút, CH01 rút gọn + C01 và cameo scripted. Playtest 6 người mới (`TASK010`) và review `TASK026–028` trước art lock. |
| M3 | 8 chương greybox, đầy đủ 4 ending, core stealth và critical QA. |
| M4 | Art/VO/audio, trợ năng, hiệu năng và hồ sơ giấy phép theo build. |
| M5 | Regression toàn build, phân phối đúng phạm vi và hết P0. |

Core 07 ghi M0/M1 đã hoàn thành và M2 đang làm. Xem số task và ca QA hiện hành trên dashboard. Unity 6.3 LTS `6000.3.28f1`, URP 17.3 và Windows x64 đã chốt theo `TASK029`/`DEC-V2-04`. Campus V2.0 (`5067c303b457`) đã PASS `38/38` Module QA và Benchmark 1080p Medium/High. Còn mở: `DEC-V36-CH01-02`, `TASK010` (`0/6`), `TASK026–028` (`0/3`) — toàn bộ bộ kit playtest & hồ sơ thẩm định gom trong [human-gates-and-errata.md](../operations/human-gates-and-errata.md) — và `TASK031-A/B`.

## Bộ CLI v2.0 Tra cứu & Kiểm cổng (`project_docs.py`)

[project_docs.py](project_docs.py) dùng thuần thư viện chuẩn Python 3.9+, kết hợp [ref_builder.py](ref_builder.py) và [portal_builder.py](portal_builder.py):

```powershell
# 1. Tổng quan & đóng gói ngữ cảnh 360° (dùng đầu phiên)
python docs/agent/project_docs.py dashboard
python docs/agent/project_docs.py status
python docs/agent/project_docs.py brief CH01
python docs/agent/project_docs.py brief TASK007-A --compact
python docs/agent/project_docs.py decisions --pending
python docs/agent/project_docs.py decisions --status partial

# 2. Tìm kiếm toàn văn không phân biệt dấu & tra cứu chi tiết
python docs/agent/project_docs.py search "PROP-XK12"
python docs/agent/project_docs.py search "phong 101" --scope core --limit 15
python docs/agent/project_docs.py doc 04 --outline
python docs/agent/project_docs.py doc 04 --section "CH02 /"
python docs/agent/project_docs.py sheet "Evidence Specs" "E01-B (AS-05B)"
python docs/agent/project_docs.py task TASK025-B

# 3. Biên dịch Kho tham chiếu & Cổng kiểm toàn vẹn cuối phiên (Bắt buộc)
python docs/agent/project_docs.py build-reference
python docs/agent/project_docs.py check
python docs/agent/project_docs.py audit-docs
python docs/agent/project_docs.py hashes
```

**6 lớp kiểm soát tự động của `audit-docs` v2.0:**
1. Khớp `11/11` SHA-256 trong `docs/Core/SHA256SUMS.txt`.
2. Khớp whitelist vị trí `.md` toàn repo (duyệt nhanh có cắt tỉa `Prototype/Library/`, `.git`, `output/`).
3. **0 liên kết gãy trên 100% tệp `.md` toàn repo** (không chỉ 4 tệp điều phối).
4. **100% tài liệu trong `docs/`** đã đăng ký tại `docs/Core/INDEX.md`.
5. **Độ tươi mới 100% của `docs/reference/`** (`manifest.json` khớp SHA-256 của gói Core và từng tệp sinh tự động — phát hiện ngay bản mirror cũ hoặc bị sửa tay).
6. **Đối khớp `143/143` dòng thoại** giữa `07/Dialogue` và `docs/Core/dialogue_silent_exploration_runtime.json` (kèm thông báo nếu Unity `Dialogue.json` cần đồng bộ `sourceSha256`).

**Cổng Git Pre-Commit Tự động (`.githooks/pre-commit`):** Đã cấu hình qua `git config core.hooksPath .githooks` — tự động chạy `check` và `audit-docs` mỗi khi commit có thay đổi trong `docs/`, `AGENTS.md`, `README.md`, `.agents/` hoặc `Prototype/ThirdPartyNotices.md` để chặn triệt để liên kết gãy, tệp sai vị trí hoặc bản chiếu `docs/reference/` cũ.

## Bằng chứng bàn giao

| Trường | Cần ghi |
| --- | --- |
| Phạm vi | TASK, milestone, đầu ra, điều kiện Pass hiện hành. |
| Nguồn | Phiên bản, heading hoặc sheet + ID, DEC/LOCK liên quan. |
| Thay đổi | File, scene hoặc dòng bị tác động, điểm vào để dùng và điều kiện phục hồi nếu có. |
| Kiểm chứng | ID QA, build/revision, môi trường, bước, kỳ vọng, kết quả thật và bằng chứng. |
| Trạng thái | Ca đã chạy, ca chưa chạy và lý do, issue/dependency còn mở hoặc dấu vết phê duyệt nếu cổng cần. |
