# Vận hành Sản xuất & Cổng Duyệt Đang Mở (`docs/operations/`)

Thư mục này gom toàn bộ **bộ công cụ thực thi cho các cổng nghiệm thu còn mở**, các **Errata đã chủ dự án duyệt**, và các **tài liệu nghiên cứu / chứng từ âm thanh** đang được tham chiếu trực tiếp bởi [Prototype/ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md) và [docs/ch01r/acceptance.md](../ch01r/acceptance.md).

> [!IMPORTANT]
> Không viết lại canon, bảng thoại hay walkthrough tại đây. Mọi nguồn thiết kế chuẩn nằm tại **Tầng 1 (`docs/01…07`)** và bản chiếu tra cứu nhanh tại [docs/reference/README.md](../reference/README.md).

---

## 1. Các Cổng Nghiệm thu Con người Đang Mở (Human Gates)

| Hồ sơ | Hạng mục Backlog | Trạng thái | Mục đích sử dụng |
| --- | --- | --- | --- |
| [playtest-kit-task010.md](playtest-kit-task010.md) | `TASK010` | **MỞ (`0/6`)** | Bộ hướng dẫn điều phối playtest mù 6 người chơi mới, tiêu chí Pass (5/6 C01 ≤ 8 phút, hiểu F101, phân biệt guide/threat) và biểu mẫu chấm. |
| [specialist-review-dossiers.md](specialist-review-dossiers.md) | `TASK026`, `TASK027`, `TASK028` | **MỞ (`0/3`)** | Hồ sơ thẩm định tổng hợp gửi 3 chuyên gia độc lập: kiến trúc/y tế 1987–2012, PCCC lịch sử Khu C/B1, và provenance/y tế hồ sơ nạn nhân. |
| [human-review-checklist.md](human-review-checklist.md) | `TASK026–028` (bổ trợ CH01) | **MỞ (`0/3`)** | Phiếu kiểm duyệt trực tiếp trên bản dựng Windows x64 (`CaTrucCuoiCung.exe`) cho cụm hiện vật CH01 (tỷ lệ, decal, ánh sáng, staging Lan). |

## 2. Errata Đã Duyệt & Chứng từ Nghiên cứu / Âm thanh Đang Tham chiếu

| Tệp | Vai trò |
| --- | --- |
| [design-lock-errata.md](design-lock-errata.md) | Các điểm errata đã được chủ dự án duyệt (`EVT026` mốc `~03:25 → 04:15` cho hồ sơ `TASK027`, và bề mặt hiển thị `E03` / `C02`). |
| [research-r42-r50-art-direction.md](research-r42-r50-art-direction.md) | Sổ đăng ký nghiên cứu lịch sử mở rộng `R42–R50` (kiến trúc bệnh viện 1980s–2000s, trang thiết bị Cấp cứu, trang phục y tế, ánh sáng URP 17.3) — tiếp nối `R01–R41` tại [docs/prototype/research.md](../prototype/research.md). |
| [audio-research-and-pipeline.md](audio-research-and-pipeline.md) | Quy trình kỹ thuật âm thanh, mastering −4 dBTP, tổng hợp NumPy/SciPy và TTS tạm (VieNeu-TTS v3 Turbo). |
| [audio-masters-m2.json](audio-masters-m2.json) | Bảng dấu vân tay WAV master & thông số đo cụm âm thanh M2 (được `Prototype/ThirdPartyNotices.md` dẫn chiếu bản quyền). |
| [audio-masters-ch03.json](audio-masters-ch03.json) | Bảng dấu vân tay WAV master & thông số đo cụm âm thanh CH03 (được `Prototype/ThirdPartyNotices.md` dẫn chiếu bản quyền). |

---

## 3. Bảng Truy vết Lưu trữ Lịch sử trên Git (Git Archive Trace Map)

Trong đợt hợp nhất tài liệu về **Core v3.6.2 · Campus V2.0 Sync**, các báo cáo mốc lịch sử cũ (`docs/m2/`, `docs/m3/`, `docs/archive/`, walkthrough rời cũ và gói ảnh/video nặng của các bản dựng trước) đã được dọn khỏi thư mục làm việc để giảm nhiễu cho người đọc và AI agent, đồng thời giữ toàn vẹn lịch sử trên Git.

Nếu cần đối chiếu các đường dẫn lịch sử ghi trong cột nhật ký cũ của [Core 07](../07_Production_Database.xlsx) (`QA!G*`, `Decisions!C31/C33/C35`, `Changelog!D12/D13`), chạy lệnh `git show` từ commit mốc **`345034c`** (trước đợt dọn thư mục):

| Đường dẫn lịch sử trong sổ cũ | Nguồn thay thế hiện hành hoặc lệnh trích từ Git |
| --- | --- |
| `docs/m2/playtest-kit-task010.md` | Đã chuyển sang [playtest-kit-task010.md](playtest-kit-task010.md) |
| `docs/m2/specialist-review-dossiers.md` | Đã chuyển sang [specialist-review-dossiers.md](specialist-review-dossiers.md) |
| `docs/m2/design-lock-errata.md` | Đã chuyển sang [design-lock-errata.md](design-lock-errata.md) |
| `docs/m2/research-and-art-direction.md` | Đã chuyển sang [research-r42-r50-art-direction.md](research-r42-r50-art-direction.md) |
| `docs/m2/audio-research-and-pipeline.md` | Đã chuyển sang [audio-research-and-pipeline.md](audio-research-and-pipeline.md) |
| `docs/m2/evidence/audio/masters.json` | Đã chuyển sang [audio-masters-m2.json](audio-masters-m2.json) |
| `docs/m3/evidence/ch03-audio-masters.json` | Đã chuyển sang [audio-masters-ch03.json](audio-masters-ch03.json) |
| `docs/archive/ch01-history/human-review-checklist.md` | Đã chuyển sang [human-review-checklist.md](human-review-checklist.md) |
| `docs/archive/ch01-history/walkthrough-gameplay-B01-B08-investigation-v1.md` | **Hợp nhất vào Core 04** (`CH01 / Walkthrough B01–B08`). Bản cũ: `git show 345034c:docs/archive/ch01-history/walkthrough-gameplay-B01-B08-investigation-v1.md` |
| `docs/m2/acceptance.md`, `m2c-acceptance.md`, `m2c1-acceptance.md`, `m2-final-candidate-report.md` | Lưu trữ lịch sử trên Git: `git show 345034c:docs/m2/<file>` |
| `docs/m3/m31-acceptance.md`, `m32-implementation-and-acceptance-report.md`, `m33-phase-a-audit-and-test-plan.md` | Lưu trữ lịch sử trên Git: `git show 345034c:docs/m3/<file>` |
| `docs/ch01r/puzzle-dependency-graph.md`, `docs/archive/m1-to-m2/m2-scene-handoff.md`, `docs/archive/m3-history/m31/m31-world.md` | Lưu trữ lịch sử trên Git: `git show 345034c:<path>` |
