# Bộ Chuẩn Mục Tiêu Hình Ảnh (Visual Target Pack) & Rubric Nghiệm Thu Mỹ Thuật Từng Phòng (`DEC-WORLD-20` · P2-9 & P2-10)

> [!IMPORTANT]
> Tài liệu kỹ thuật Tầng 3 (`docs/graphics/`). Không viết lại canon, kịch bản hay luật chơi song song; mọi nguồn chân lý nằm tại [Core 03](../Core/03_World_Architecture_Bible.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx). Các cổng thẩm định con người (`TASK030-Y-AD` Đạo diễn Mỹ thuật `0/1` và `TASK010` Playtest người mới `0/6`) được theo dõi tại [human-gates-and-errata.md](../operations/human-gates-and-errata.md).

---

## 1. Bộ 5 Visual Target Chuẩn AAA Horror (`VT-01`–`VT-05`, Tuân thủ `AR03`)

Để tuân thủ tuyệt đối quy tắc bản quyền `AR03` (không nhúng ảnh chụp màn hình thương mại của bên thứ ba vào repository hay bản dựng), bộ **Visual Target Pack** khóa 5 mốc tham chiếu AAA Horror cụ thể dưới dạng **thông số quang học, vật liệu, mật độ hình học và bảng đối chiếu cục bộ cho phiên review cùng Đạo diễn Mỹ thuật** (người duyệt đặt 3–5 ảnh chụp tham chiếu chuẩn trên màn hình đối chiếu song song với ảnh 1080p High của bản dựng):

| Mã Target | Tựa game & Phân cảnh tham chiếu AAA | Tiêu chuẩn Quang học, Vật liệu & Không gian cần đạt | Không gian An Sinh đối chiếu |
| --- | --- | --- | --- |
| **`VT-01`** | *Resident Evil 2 Remake* — Hành lang Đông RPD & Khu NEST | Đèn pin có tâm chùm dịu, **quầng spill bao biên rộng**, tuyệt đối không cháy trắng ở cự ly `1,2–2,5 m` (`over249 <= 0,08%`); sàn gạch ẩm tách rõ độ bóng giữa vệt nước và phần bụi; bóng tiếp xúc gầm tủ/chân tường sâu nhưng không bết xám. | `HALL`, `LOC02`, `KA-108-HALL`, `KAKD-LINK` |
| **`VT-02`** | *Silent Hill 2 Remake* — Bệnh viện Brookhaven (Buồng bệnh & Hành lang) | Tương phản có chủ đích giữa lớp B (vận hành 2005 sáng, sạch, gọn) và lớp R (2012 bỏ hoang, mảng vữa bong lộ gạch 3D, trần thả võng/hư cục bộ, bụi phủ mặt ngang); mỗi phòng có 1 **hero story moment** kể câu chuyện ca trực bị ngắt quãng mà không biến phòng thành bãi rác. | `P.101`, `P.102`, `STAFF`, `KA-102W` |
| **`VT-03`** | *Alan Wake 2* — Nhà dưỡng lão Valhalla & Rừng đêm mưa | Khối sương thấp tầng mặt đất và tia sáng thể tích qua cửa sổ/hiên mưa tiết chế (không gây mờ đục tổng thể); nhiệt màu đối lập ấm (đèn bàn trực/cổng) vs lạnh (ánh trăng/hành lang) chuyển nhịp rõ theo từng beat tường thuật (`CH01-B01..B08`, `CH02`). | `LOC01`, `LOC02`, `P.101`, `LOC04` |
| **`VT-04`** | *The Last of Us Part II* — Ngoại thất Bệnh viện Seattle sau mưa | Cây nhiệt đới 3D nhiều tầng (cây bàng, cau cảnh, ráy lá lớn, dương xỉ) có silhouette cành–tán tách bạch; dây leo rủ tự nhiên dọc ô văng/cửa chớp và cụm rêu 3D bám gờ tường ẩm; mặt đứng có chiều sâu giật cấp (cửa chớp, diềm mái, ống đứng, hộp kỹ thuật). | `LOC01`, Sân sáng nội bộ, Mặt đứng `K-A`/`K-B`/`K-C` |
| **`VT-05`** | *Alien: Isolation* / *The Outlast Trials* — Nhà đại thể & Hạ tầng Kỹ thuật | Inox 304 chải xước ngang dị hướng sạch (không nhiễu hạt búa), bản lề/chốt cam/ống đồng/van khóa/ốc vít nổi khối thật ở cự ly `0,4–1,2 m`; nệm/ghế vinyl y tế có hạt pebbled, nếp gấp áp lực và ánh trượt grazing mềm. | `LOC09` (B1), `LOC04`, `KA-103W`, `KA-108E1`, `KA-107N` |

---

## 2. Rubric Nghiệm Thu Mỹ Thuật Từng Phòng (5 Trục · Thang điểm 1,0–5,0)

Mỗi không gian chính được chấm độc lập trên **5 trục** theo thang `1,0` (Chưa đạt / khối thô) đến `5,0` (Đạt chuẩn thương mại AAA Horror):

| Trục Rubric | Trọng số | Tiêu chí đạt mức `4,0–5,0` (Chuẩn AAA Horror) | Cờ lỗi loại trực tiếp (`<= 2,5`) |
| --- | --- | --- | --- |
| **1. Composition** *(Bố cục & Điểm nhấn)* | 20% | Tiền cảnh–trung cảnh–hậu cảnh có chiều sâu rõ; mỗi phòng sở hữu một **hero story moment** đọc được trong 3 giây; đường dẫn mắt hướng tự nhiên về cửa, bảng hiệu hoặc vật chứng. | Tâm phòng trống trơ kéo dài; bố cục đối xứng gương cứng nhắc không có điểm neo thị giác. |
| **2. Lighting** *(Ánh sáng, GI & Đèn pin)* | 25% | Bounce GI 4 lượt phản xạ màu tường/sàn thật; gầm giường/tủ có contact shadow chắc không bết sương xám; đèn pin soi cận không cháy trắng (`over249 <= 0,08%`) và có quầng spill tự nhiên; rõ phân biệt R ↔ B. | Cháy trắng vùng lớn (`over249 > 0,5%`); bóng tối phẳng/đục xám đồng đều; sai lớp ánh sáng R/B. |
| **3. Material** *(Vật liệu & Chống lặp)* | 20% | Tường vôi/trần không còn vân lặp nhìn thấy bằng mắt thường; gạch sàn có biến thiên mẻ gạch; tách bạch rõ inox chải, vôi ẩm, gỗ vecni, vải dệt twill/tuyn mềm và da/vinyl pebbled. | Lộ lặp tile tường/trần rõ rệt; kim loại bị hạt nhiễu búa giả; bề mặt bóng nhựa đồng nhất. |
| **4. Density** *(Mật độ hình học & Cận cảnh)* | 20% | Đạo cụ tầm mắt/cận cảnh đều đủ khối vát cạnh, chốt/ốc vít/nhãn/khe ghép, đường ống/van/hộp kỹ thuật/tay vịn hoàn chỉnh; đồ vải/lá có độ rủ hữu cơ và phản ứng chuyển động tinh tế. | Lộ prop cận cảnh khối hộp thô `< 3k` tris; xuyên vật lý (clipping) giữa nội thất và tường/sàn. |
| **5. Readability** *(Độ đọc Lối chơi & Canon)* | 15% | Lối đi chính và cửa thoát rộng thoáng (`TCVN` 72/72); vật chứng, biển phòng và điểm tương tác đọc rõ tự nhiên không cần chú thích HUD; Giường 4 lớp B giữ nguyên độ trống canon (`0` vật thể xâm lấn). | Che khuất vật chứng chính; vật thể chắn đường đi hoặc phá luật Giường 4 lớp B (`DEC-V361-CH01-01`). |

### Ngưỡng Đạt Chính Thức (`DEC-WORLD-20`)
- **Trung bình 5 trục của từng phòng:** `>= 4,0 / 5,0`.
- **Điểm tối thiểu trên từng trục đơn lẻ:** `>= 3,5 / 5,0`.
- **Phòng chứa manh mối / beat chủ lực (`LOC01`, `LOC02`, `P.101`, `STAFF`, `LOC04`, `LOC09`):** `Readability >= 4,5 / 5,0`.
- **Điều kiện tuyên bố Đạt hoàn toàn P2:** Phải vượt đồng thời cả **(a) Bộ đo định lượng tự động (`tools/score_visual_rubric.py` + `verify_hospital_finish.py` + `m2-slice` QA PASS)** VÀ **(b) Cổng ký duyệt của con người (`TASK030-Y-AD` Đạo diễn Mỹ thuật `1/1` & `TASK010` Playtest người mới `>= 5/6`)**. Điểm proxy tự động tuyệt đối **không thay thế** chữ ký Đạo diễn Mỹ thuật.

---

## 3. Ma trận 14 Không Gian Nghiệm Thu

Kết quả đo tự động từng bản dựng được xuất sang [aaa-world20-rubric-scores.json](aaa-world20-rubric-scores.json) và bảng ảnh đối chiếu 1080p High ([world20-architecture-foliage.jpg](world20-architecture-foliage.jpg), [world20-interiors-stories.jpg](world20-interiors-stories.jpg), [world20-lighting-materials.jpg](world20-lighting-materials.jpg)):

| # | Không gian | Mã Target chính | Hero Story Moment (`DEC-WORLD-20`) | Góc chụp đối chiếu 1080p | Trạng thái Đạo diễn Mỹ thuật |
| --- | --- | --- | --- | --- | --- |
| 1 | `LOC01` · Sân cổng & Hiên đón tiếp | `VT-03`, `VT-04` | Góc trực mưa bỏ dở + vườn cây bàng/cau cảnh/dây leo/rêu & mặt đứng có cửa chớp, ống đứng | `gi-court-R`, `ext-window-R/B` | **PENDING (`0/1`)** |
| 2 | `LOC02` · Sảnh tiếp đón & Quầy trực | `VT-01`, `VT-03` | Hàng ghế chờ rời đi vội vã (xe lăn, túi thăm nuôi, phích nước, dép tổ ong bỏ lại) | `lobby-B/R`, `desk-B/R`, `queue-B/R` | **PENDING (`0/1`)** |
| 3 | `P.102` · Buồng bệnh Nội 102 | `VT-02`, `VT-05` | Ca phát thuốc đêm bị ngắt quãng (xe đẩy thuốc lệch trục, xe lăn, chậu/dép, trần thả võng R) | `p102-B`, `p102-R` | **PENDING (`0/1`)** |
| 4 | `HALL` · Hành lang trục chính 1F | `VT-01`, `VT-02` | Vệt cáng đẩy vội đêm mưa, cọc truyền dịch bỏ dở, dây cáp võng & hộp kỹ thuật tường | `hall-B/R`, `hall-R-torch`, `hall-long-R/B`, `wheels-R-torch` | **PENDING (`0/1`)** |
| 5 | `STAFF` · Phòng trực & Lối nhân viên | `VT-02`, `VT-05` | Ca đêm bỏ dở bên bàn trực (phích/ca men, hồ sơ rơi sàn R, bảng giường gắn đinh tán đồng) | `staff-B`, `staff-R` | **PENDING (`0/1`)** |
| 6 | `P.101` · Buồng bệnh 101 (`LOC03`) | `VT-02`, `VT-03` | Dấu vết thăm nuôi còn ấm quanh Giường 1–2; rèm y tế & màn tuyn tương tác gió/vai; Giường 4 sạch canon | `ward-B/R`, `bed1-B/R`, `bed2-B/R`, `bed3-B/R`, `bed-R-torch`, `side-B-torch` | **PENDING (`0/1`)** |
| 7 | `Kho giường` · Hốc Giường 4 (`LOC03`) | `VT-02`, `VT-03` | Rèm mở sang khoảng trống Giường 4 (B) ↔ dấu vết giường tháo dỡ & tranh sáp (R) | `alcove-B`, `alcove-R` | **PENDING (`0/1`)** |
| 8 | `LOC04` · Khoa Cấp cứu | `VT-03`, `VT-05` | Bàn hồi sức bỏ dở dưới ánh đèn đỏ CẤP CỨU (xe cấp cứu, bình oxy, ghế đẩu y tế) | `kakd-link-R/B` *(cửa nối)*, `m2-slice` | **PENDING (`0/1`)** |
| 9 | `LOC09` · Nhà đại thể & B1 | `VT-05`, `VT-01` | Tủ lạnh xác inox chải dị hướng có chốt cam/đồng hồ áp suất/ống đồng + bàn khám nghiệm dừng giữa chừng | `morgue-R-ambient`, `morgue-R-torch`, `morgue-B-ambient`, `morgue-B-torch` | **PENDING (`0/1`)** |
| 10 | `KA-101W` · Sảnh thang máy cáng | `VT-01`, `VT-05` | Cửa thang máy inox + hộp kỹ thuật & hành lang chờ y tế 2005 ↔ 2012 | `ka101w-lift-R`, `ka101w-lift-B` | **PENDING (`0/1`)** |
| 11 | `KA-102W` · Phòng tiêm / Lấy máu | `VT-02`, `VT-05` | Ghế lấy máu bọc vinyl pebbled + đèn đọc phim 4 khoang + bàn dụng cụ | `ka102w-inj-R`, `ka102w-inj-B` | **PENDING (`0/1`)** |
| 12 | `KA-103W` · Phòng đổ chất thải / Sluice | `VT-05`, `VT-02` | Cụm phân loại rác y tế 4 màu + bồn đổ rửa & giá bô Cloramin B | `ka103w-sluice-R`, `ka103w-sluice-B` | **PENDING (`0/1`)** |
| 13 | `KA-107N` · Phòng trực Bác sĩ 1F | `VT-02`, `VT-03` | Bàn trực giao ban, màn hình CRT, tủ thuốc trực & bảng theo dõi ca đêm | `ka107n-duty-R`, `ka107n-duty-B` | **PENDING (`0/1`)** |
| 14 | `KA-108E1` · Tiệt khuẩn CSSD | `VT-05`, `VT-01` | Nồi hấp đứng dừng giữa chu trình + xe dụng cụ inox & cụm vệ sinh sàn | `ka108e1-ster-R`, `ka108e1-ster-B` | **PENDING (`0/1`)** |

---

## 4. Hướng dẫn Đạo diễn Mỹ thuật & Đồng bộ Cổng Con Người

1. Mở 3 bảng đối chiếu 1080p High ([world20-architecture-foliage.jpg](world20-architecture-foliage.jpg), [world20-interiors-stories.jpg](world20-interiors-stories.jpg), [world20-lighting-materials.jpg](world20-lighting-materials.jpg)) cùng bản dựng Windows x64 (`CaTrucCuoiCung.exe -ctcc-quality High -screen-width 1920 -screen-height 1080`).
2. Soi song song với 3–5 ảnh tham chiếu cá nhân theo bảng `VT-01`–`VT-05`.
3. Chấm điểm 5 trục cho 14 phòng và ghi chữ ký nghiệm thu trực tiếp vào mục **`TASK030-Y-AD`** trong [human-gates-and-errata.md](../operations/human-gates-and-errata.md).
4. Kết hợp dữ liệu playtest người mới `TASK010` (`0/6`, câu hỏi `Q4`, `Q5`, `Q7`, `Q8`) để chốt danh sách tinh chỉnh vòng cuối trước Art Lock.
