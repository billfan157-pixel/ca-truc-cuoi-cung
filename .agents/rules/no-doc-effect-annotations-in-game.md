---
description: Không đem các dòng chú thích hiệu ứng âm thanh, hình ảnh hoặc chỉ dẫn dàn dựng từ tài liệu vào chuỗi chữ hiển thị trong game.
---

# Cấm đưa chú thích hiệu ứng từ tài liệu vào game

Các chú thích hiệu ứng trong tài liệu thiết kế/kịch bản (`Core 01–07`, `07/Dialogue`, `stageDirection`) là **chỉ dẫn triển khai cho âm thanh, ánh sáng, VFX, animation và vật lý** — tuyệt đối không sao chép thành dòng chữ hiển thị mặc định trên HUD/UI của game.

## Quy tắc bắt buộc

1. **Không hiện chữ mô tả hiệu ứng mặc định:** Không truyền chuỗi mô tả tiếng động, ánh sáng, chuyển động hoặc chỉ dẫn dàn dựng (ví dụ `[Tách] ...`, `[Cốc, cốc] ...`, `[Tiếng mưa ...]`, `[Dấu cao su chạm giấy]`, `[Lò xo kéo nắp men]`, `[Nhiễu điện não ...]`, `[Âm thanh · ...]`, `stageDirection`) vào `ui.Caption`, `ui.Toast`, `ui.Prompt` hay văn bản HUD.
2. **Không gắn tiền tố hiệu ứng/hướng vào lời thoại:** Không truyền `directionalPrefix` kiểu `[Rè rồi ngắt đột ngột]`, `[Tiếng dép tổ ong · ...]`, `[Giọng trầm · ...]`, `[Tiếng chùm chìa khóa · ...]` vào `voice.Speak` hoặc `PresentLine`. Chỉ hiển thị tên người nói và câu thoại/suy nghĩ nội tâm (`DEC-VO-01`).
3. **Không rò mã thiết kế ra UI:** Không đưa ID/nhãn kỹ thuật từ tài liệu (`CH06-D12`, `POST-D08`, `CH07-D31 (im lặng)`, `LOC11`, `DEC-...`) vào chuỗi hiển thị người chơi.
4. **Ngoại lệ trợ năng (Nhóm B):** Chỉ hệ thống phụ đề SFX trợ năng khiếm thính đã khóa (`DEC-V37-AN01-03` / `DEC-V44-P0-STABILIZATION-01`) mới được phép giữ mô tả âm thanh ngắn, và **bắt buộc** kiểm tra cờ `Options.sfxCaptions` (mặc định `false`).

## Ví dụ

```csharp
// ❌ BAD — đem chú thích hiệu ứng trong tài liệu thành chữ hiện mặc định
scene.atmosphere?.From("bakeliteSwitch", sourcePos, 0.82f);
ui.Caption("[Tách] Đèn bàn chụp xanh bật lên, rọi vòng sáng ấm xuống mặt sổ trực.", 2.8f, true);
voice?.Speak("CH01-PA04", "Loa hành lang", Line("CH01-PA04"), scene.PaSpeakerAnchor,
    directionalPrefix: "[Rè rồi ngắt đột ngột]");

// ✅ GOOD — để âm thanh, ánh sáng, VFX và diễn hoạt 3D tự kể (Show, Don't Tell)
scene.atmosphere?.From("bakeliteSwitch", sourcePos, 0.82f);
voice?.Speak("CH01-PA04", "Loa hành lang", Line("CH01-PA04"), scene.PaSpeakerAnchor);
```
