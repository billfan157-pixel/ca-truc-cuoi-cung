# Hồ sơ giao diện tương tác 3D với vật cầm tay (Diegetic Object Interaction)

**13/12/2026 · `DEC-V49-DIEGETIC-INTERACT-01`** · Phạm vi kỹ thuật: nghiên cứu tham chiếu kinh dị 3A và thiết kế lại điện thoại 3D (`DiegeticPhone3D`) cùng lớp trình bày dùng chung cho các overlay 3D độc lập.
Không viết lại canon, thoại hay contract gameplay: đọc [Core 01](../Core/01_Game_Design_Document.docx) (UX), [Core 05](../Core/05_Art_Audio_Bible.docx) (ánh sáng, âm thanh), [Core 06](../Core/06_Technical_Design_Document.docx) (contract kỹ thuật) và `DEC-V49-DIEGETIC-INTERACT-01` trong [Core 07](../Core/07_Production_Database.xlsx). Nội dung SMS, gate `SmsAppointmentViewed`/`PostponementSms`/`PhoneCalledBay` và `Inbox` không tự đánh dấu đã đọc giữ nguyên theo `DEC-CH01-B01-01`.

## 1. Kết quả nghiên cứu: các game kinh dị 3A làm gì

| Tham chiếu | Bài học áp dụng được | Nguồn |
| --- | --- | --- |
| *Alien: Isolation* (motion tracker) | Thiết bị cầm tay là **đánh đổi**: màn hình sáng, nền mờ, mất nhìn xung quanh. Ánh sáng màn hình rọi lên tay và mặt. Âm thanh thiết bị có thể bị nghe thấy. | Creative Assembly; phân tích thiết kế UI diegetic |
| *Dead Space* (RIG, hologram) | “Nếu người chơi thấy thì Isaac cũng thấy”: không đặt giao diện lên kính camera. Màu mã hóa nhất quán. Menu không dừng thế giới. | Dino Ignacio, GDC 2013, *Crafting Destruction* |
| *Silent Hill 2 Remake* | Bản đồ là tờ giấy James tự rút ra và tự ghi chú. Có chế độ không UI, thay bằng tín hiệu thân thể. Radio là cảnh báo bằng âm. | Bloober Team (phỏng vấn, tài liệu truyền thông) |
| *Resident Evil Village / RE4 Remake* (examine) | Vật được kéo vào giữa khung, nền tối và mờ, đèn riêng cho vật (key + rim), xoay đa trục, “click” khi ăn khớp. | Capcom (hệ thống Examine) |
| *Silent Hill: The Short Message*, *Fears to Fathom* | Điện thoại là nguồn sáng duy nhất, màu đổi theo nội dung, kính có vân tay/xước, tay có trọng lượng và rung nhẹ. | Phân tích gameplay |
| *Outlast*, *Signalis*, *Tormented Souls* | Màn hình là vật lý (LCD, CRT) với nhiễu, quét dòng, độ trễ. Làm mờ có chủ đích nhưng giữ chữ cần đọc luôn rõ. | Phân tích gameplay |

> Các nguồn đa phần là phân tích thứ cấp. Mọi con số cụ thể dưới đây (thời lượng, độ lệch, cường độ) là **hạt giống thiết kế** do dự án tự chọn và phải được chỉnh bằng playtest, không phải số đo từ các game trên.

## 2. Ngôn ngữ tương tác (Diegetic Interaction Language · DIL v1)

1. **Cầm, không lơ lửng.** Vật nằm trong tay: thấy bàn tay và cẳng tay áo khoác của Minh, có hơi thở, tay run rất nhỏ, rung khi bấm.
2. **Rút lên và cất xuống.** Có hình cung từ hông lên tư thế đọc (có overshoot), âm vải áo. Không `SetActive` bật hiện ngay.
3. **Ánh sáng là giao diện.** LCD là nguồn sáng thật: bật có chớp đèn nền, rọi lên ngón cái, các ngón và tường gần. Phòng tối thì sáng rõ, phòng sáng thì bị lấn.
4. **Kinh tế tiêu điểm.** Nền mờ sâu và sớm (bắt đầu 0,8 m), viền tối dần, chính vật và bàn tay luôn nét 100%.
5. **Xúc giác.** Phím lún 1,4 mm, phím sáng khi trỏ/bấm, máy ngả theo cú bấm, ngón cái thật sự với tới phím đang trỏ.
6. **Chrome tối thiểu.** Không còn vòng tròn trắng phủ lên bàn phím. Chỉ nhãn nhỏ của phím đang trỏ và dải gợi ý phím tắt dạng keycap.
7. **Vật liệu trung thực.** Kính có vệt vân tay và phản chiếu, LCD tối góc đèn nền, độ tương phản giảm theo góc nhìn, nhấp nháy khi làm mới.
8. **Trợ năng không đổi.** Chữ lớn `[L]`, phím mũi tên/Enter/C/Backspace, Esc cất máy. `Reduce Motion` tắt hơi thở, run, vung cung, flicker và rút còn 0,12 s.

## 3. Ánh xạ sang mã nguồn

| Hạng mục DIL | Mã nguồn |
| --- | --- |
| 1, 2, 3, 5, 7 | `Prototype/Assets/CTCC/Runtime/DiegeticPhone3D.cs` (máy trạng thái `Idle → Raising → Held → Lowering`, lò xo, đèn màn hình, kính, hand mount) |
| Tay cầm máy và ngón cái với phím | `MinhSigningHandController.cs`: pose `MinhHandPose.PhoneHold`, `MinhHandRig.ReachThumb()` (CCD có giới hạn khớp) |
| 4 | `InspectionSharpnessGuard.Acquire(grade, soften, start, end, radius)` và vignette trong `HospitalUI.MinimalHud.cs` |
| 6 | `HospitalUI.MinimalHud.cs` (`FocusVignette`, chip dạng keycap), `HospitalGame.Phone.cs` (`showIdleMarkers: false`) |
| Âm thanh | `EnvironmentalAudio.cs`: cue mới `clothRustle` (dùng lại 3 file `CH01_ClothRustle_*`, không thêm tài nguyên mới) |
| Xem trước và đối chiếu | `Prototype/Assets/CTCC/Editor/InteractionPreview.cs` (`-executeMethod CTCC.Editor.InteractionPreview.RunPhone`) |

Giữ nguyên chữ ký công khai `Open/PressButton/SyncFlags/Close/ProjectHotspots/IsOpen/CurrentScreen/HoveredKey/IsDragging/InputBlocked` nên QA `P25-F` và `CH01-B01-Q01…Q03` không đổi cách gọi. `Close()` có thêm tham số mặc định `immediate=false`: trạng thái logic đóng ngay, phần hình ảnh hạ máy 0,3 s chạy nền.

## 4. Ca QA đề xuất

| Mã | Bước | Kỳ vọng |
| --- | --- | --- |
| `DIL-PH-Q01` | Mở máy ở `LOC01` tối rồi sáng, chụp khung 0,2/0,55/1,6 s | Tay và máy lên theo cung, LCD chớp bật, ánh LCD lên ngón cái/tường gần. |
| `DIL-PH-Q02` | Rê chuột lên từng phím rồi bấm | Ngón cái tới đúng phím, phím sáng, máy khựng nhẹ, không còn vòng trắng. |
| `DIL-PH-Q03` | Đọc SMS 22:48 và 16/11, gọi Bảy, quay lại | Cờ `PostponementSms`/`SmsAppointmentViewed`/`PhoneCalledBay` ghi đúng một lần, Inbox không tự đọc. |
| `DIL-PH-Q04` | Bật `Reduce Motion` | Không hơi thở/run/flicker/parallax, thời gian rút 0,12 s, vẫn thao tác đủ bằng bàn phím. |
| `DIL-PH-Q05` | Cất máy rồi mở lại liên tiếp, thoát giữa lúc đang hạ | Không rò `nearClipPlane`, DoF, ánh sáng hay vật liệu; `IsOpen` false ngay. |

Kết quả build và ảnh đối chiếu: xem mục 5.

## 5. Kết quả xác minh

_(điền sau khi chạy preview và QA)_
