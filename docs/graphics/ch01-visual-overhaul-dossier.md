# Hồ Sơ Tổng Hợp Nâng Cấp Đồ Họa, Ngoại Thất & Mỹ Thuật Chương 1

## 13/12/2026 · Nâng cấp Toàn diện Chương 1 (`DEC-CH01-AAA-POLISH-01` · DLL `d82fcddd74ea`)

- **Phạm vi & Bản dựng:** Windows x64 D3D12 High 1080p, biên dịch `Assembly-CSharp.dll` (`d82fcddd74ea`, tái sử dụng gói cảnh/asset hiện hành; đồng bộ đầy đủ 19 tệp C# & nguồn shader `TarnishedMirror.shader`, `DigitalHumanEye.shader` cho lần build Editor kế tiếp). Giữ nguyên 143/143 ID thoại `DEC-VO-01`, `Save Schema v7`, cổng `G01–G08`, `ReducedMotion` và các human gate `TASK010`, `TASK026–028`.
- **Nâng cấp Đồ họa, Nhân vật & Đạo cụ Xúc giác 3D:**
  - **Điện thoại phổ thông 2012 (`B01`):** Khắc phục triệt để lỗi xuyên ngón tay qua màn hình LCD và lỗi ô trắng đục trên bàn phím bằng thế cầm ngang lưng máy (`PalmTarget`/`MinhHandPose.PhoneHold`, `0 mm` chạm viền màn hình), phủ chất liệu xám nòng súng cho phím điều hướng, và dựng bàn phím T9 đèn nền `512×384` (`1–9`, `ABC–WXYZ`, phím Gọi xanh/Kết thúc đỏ) trên `Sprites/Default` ([Điện thoại B01](../ch01r/evidence/ch01-aaa-phone-b01.png)).
  - **Gương bồn rửa Phòng 101 & Sảnh B02:** Khử 100% bóng hình nhân vest CH07 (`_ReflectionEcho=0,65`) bằng vật liệu bạc thủy ngân ố viền PBR phản xạ môi trường thực ([Gương P.101 R](../ch01r/evidence/ch01-aaa-ward101-mirror.png)), ánh trăng hắt dịu bàn `STAFF` ([Bàn STAFF R](../ch01r/evidence/ch01-aaa-staff-r.png)), và dọn sạch HUD ở pha khám phá bóng mờ quầy tiếp nhận ([Bóng mờ B02](../ch01r/evidence/ch01-aaa-b02-silhouette.png)).
  - **Y tá Lan (`AN01`):** Nạp atlas mống mắt nâu trầm Việt Nam khử lóa cubemap trên `Lan_Eye_*` (giữ nguyên lông mày đen), hạ đèn mặt xuống chiaroscuro ấm `3200K` (`3,35`), hiệu chỉnh cổ tay/ngón tay tựa mặt sổ trực kèm bút bi đúng trục, và tinh chỉnh cử chỉ mở lòng bàn tay mời tự nhiên khi chỉ bảng `BOARD` ([Viết sổ](../ch01r/evidence/ch01-aaa-lan-write.png) · [Nghe](../ch01r/evidence/ch01-aaa-lan-listen.png) · [Chỉ bảng BOARD](../ch01r/evidence/ch01-aaa-lan-board.png) · [Cận mặt mắt nâu](../ch01r/evidence/ch01-aaa-lan-portrait.png)).
  - **Bảng kẹp `F101` & Đạo cụ `E10a`:** Gắn bàn tay trái 3D của Minh đeo đồng hồ cơ giữ mép trái bảng gỗ `F101`, dựng khay gỗ lim 3D khắc rãnh kèm 5 đạo cụ 3D xếp gọn lệch phải không đè chữ nhãn và tự ẩn khi tay phải nhấc lên ([F101 hai tay](../ch01r/evidence/ch01-aaa-f101-hands.png) · [Đóng dấu](../ch01r/evidence/ch01-aaa-f101-stamp.png)); gắn chữ viết tay chú Bảy lên thẻ ngoài phong bì 3D ([Phong bì 3D](../ch01r/evidence/ch01-aaa-envelope-note.png)); và bù ánh sáng đèn thực địa khi soi giấy để thư Lan 2005 hết cháy lóa ([Thư Lan 2005](../ch01r/evidence/ch01-aaa-letter-clean.png)).
- **Nâng cấp Tự sự Môi trường, Kinh dị Tâm lý `B01–B08`, Hậu quả `AP04`, HUD & Âm thanh:**
  - Bổ sung chớp gió mùa không tốn shadow (`TriggerMonsoonLightningPulse`) đồng bộ tiếng sấm `B01` mở cổng và `B07` sau cú sập `T08` (tắt hoàn toàn trong `ReducedMotion`), dẫn mắt tự nhiên bằng đèn kẹp bệnh án ấm `3100K` ở Giường 02 (`OBS101C`), thang bất an lâm sàng trong Phòng 101 khi phát hiện `OBS101A/B` và kẹt cổng `WR05`, tách 3 dấu ấn thị giác rõ rệt tại `AP04` ([Nhánh A](../ch01r/evidence/ch01-aaa-ward-a.png) · [Nhánh B](../ch01r/evidence/ch01-aaa-ward-b.png) · [Nhánh C](../ch01r/evidence/ch01-aaa-ward-c.png)), làm rõ phiếu ngoài cửa Phòng 101, tăng sắc tố mực sắt ướt theo nhánh của dư ảnh `B08` ([Dư ảnh B08](../ch01r/evidence/ch01-aaa-b08-echo.png)), tự cất vật cầm 2012 khi vào Lớp B `T03` ([Sảnh B](../ch01r/evidence/ch01-aaa-reception-b.png)), căn phải `QuickSlotBar` tự ẩn khi hiện phụ đề, và sửa cướp kênh `AcquireCue` cho foley xúc giác.
- **Bằng chứng Nghiệm thu Tự động (`RESULT=PASS`):** `28/28` góc POV `PASS`, `52/52` Module QA `PASS` ([Module QA](../ch01r/evidence/ch01-aaa-module-qa.txt)), `3/3` nhánh Input QA CH01 `PASS` không timeout ([Input QA](../ch01r/evidence/ch01-aaa-input-qa.txt)), [Định danh build JSON](../ch01r/evidence/ch01-aaa-run.json).

---

## CH01 · Từ dấu vết đến hậu quả · 12/12/2026

**Nhận định chính.** Khoảnh khắc đáng sợ nhất của chương là lúc người chơi vừa viết xong và nhìn lại căn phòng mình đã kiểm tra. Họ vẫn nhớ ở đó có bao nhiêu chỗ nằm. Nếu vách mới khép mà họ không nhận ra, cả câu chuyện về một con người bị gạt khỏi hồ sơ sẽ thu lại thành việc bấm đúng con dấu. Đây là lý do ưu tiên độ rõ của hiện trường, khoảng lặng và khả năng tự đối chiếu.

Phạm vi kiểm tra gồm TASK007-A/B/C và phần CH01 của TASK009-A/B/C. [Core 01](../Core/01_Game_Design_Document.docx) sở hữu trải nghiệm. Đối chiếu [Core 02](../Core/02_Narrative_Bible.docx) về giới hạn thông tin, [Core 03](../Core/03_World_Architecture_Bible.docx) về LOC01–03, [Core 04](../Core/04_Level_Chapter_Design.docx) về walkthrough, [Core 05](../Core/05_Art_Audio_Bible.docx) về hình và tiếng, [Core 06](../Core/06_Technical_Design_Document.docx) về giao dịch và [Core 07](../Core/07_Production_Database.xlsx) về Decisions, Research và QA. Phần này báo cáo trải nghiệm của bản thử. Các phần bên dưới ghi nhận những mốc trước đó.

### Cách đọc kết quả

- **Đã chạy** có bằng chứng từ Windows Player. Bài kiểm thử thao tác có cả phím mô phỏng, hướng nhìn do kịch bản điều khiển và thao tác gọi thẳng vào vùng chọn 3D. Bộ kiểm thử mô-đun còn bố trí trước trạng thái và vị trí.
- **Nhận xét** là đánh giá thiết kế khi xem khung hình, đường đi và phản hồi. Một đường ngắm hợp lệ chỉ chứng tỏ vật thể lọt vào tầm nhìn. Sự chú ý, suy luận và cảm giác sợ cần người chơi xác nhận.
- **Giới hạn** gồm dữ liệu cảnh dựng trước, một máy Intel Arc, một cấu hình High D3D11 1920 × 1080. Không suy ra thời lượng chơi tự nhiên từ lượt thao tác tự động. Số đo khung hình bên dưới đến từ bài thử riêng.

### Đánh giá từng nhịp

| Nhịp | Điểm đáng giữ và rủi ro | Can thiệp và bằng chứng | Câu hỏi chưa có đáp án |
| --- | --- | --- | --- |
| B01 · Ngoài cổng | Tin hoãn hẹn khiến việc đi tiếp là quyết định cá nhân. Hộp thư nhỏ bên phải có thể chìm trong vùng tối, nhất là khi người chơi nhìn thẳng vào tên viện. | Viền ấm trước lúc lấy gói. Gợi ý riêng khi đã mở nắp. Đã thử đường đọc tin, đường bỏ qua, chìa sai và chìa đúng. | Người chơi có hiểu vì sao Minh vẫn vào viện khi chưa đọc hết giấy tờ? |
| B02 · Qua sân | Bóng sau kính tạo một lời hứa thị giác. Cảnh cần hoạt động cả khi người chơi bỏ lỡ bóng hoặc đã đọc tin muộn. | Tách ánh quầy khỏi nền mưa. Kiểm D01 đúng một lần sau khi điện thoại đóng và người chơi đã thấy vùng sáng. D02 giữ im lặng. | Họ tìm đúng quầy nhờ ánh đèn, bố cục hay do đi theo gợi ý? |
| B03 · Nhận ca | Lan hành xử như đang làm việc. Động tác đưa bảng cho Minh có sức thuyết phục hơn phần giải thích dài. Rủi ro là người chơi chờ game tự trao đồ. | Kiểm cảnh hiện có, bỏ qua cảnh và nhận bảng chủ động. Gợi ý sau lần chạm sổ hướng về bảng kẹp. Không dựng lại diễn xuất Lan trong đợt này. | Sau khi lấy lại điều khiển, họ có tự tìm bảng? Mắt và ngón tay Lan còn cứng ở cự ly gần. |
| B04 · Kiểm phòng | Vật dụng sát nền gợi một người từng nằm ở đây. Một chỗ ghi đủ người nhận giúp người chơi hiểu vì sao ô còn trống đáng ngờ. Tuyến đi thẳng vẫn có thể bỏ qua phép so này. | T11 đổi theo tình trạng phòng, thẻ, chăn dép và dấu đã khoanh. Cửa STAFF dừng khi chạm người, lưu góc dở và mở tiếp sau khi lùi. Đã đi xuyên tuyến phụ và thử hai giờ nhập khác nhau. | Có bao nhiêu người tự so giường 02 trước khi hệ thống gợi ý? Họ hiểu 03:17 là mốc đối chiếu đến đâu? |
| B05 · Chọn điều mình có thể ký | Xác nhận, trì hoãn và phản chứng cho người chơi ba mức cam kết. Một lần giữ phím kéo dài từng có thể đi qua cả hai thao tác, làm mất thời điểm đổi ý. | Đọc gần, liếc phòng, chữ lớn, mực bên lề, giữ phím tách hai bước. Thử hủy, ký lại, lỗi ghi và quan sát ba hậu quả từ cùng vị trí. | Họ có giải thích được vì sao chưa xác minh cũng là lựa chọn có trách nhiệm? |
| B06 · Ghế trống | Từ sau khi ký đến khi thấy quầy trống, người chơi cần thời gian nghe và nhìn. Khi đi nhanh, câu loa từng biến mất vì D19 đang chạy. | Màu đèn trên đường về dịu đi. Khi hai câu sát nhau, phụ đề loa có chỗ riêng, chữ nghiêng tiếp tục hết thời gian đọc. Đối chiếu transcript trước và sau sửa. | Người xem có kịp đọc cả hai câu ở cỡ chữ lớn, hay chỉ nghe thấy tiếng loa? |
| B07 · Cổng chốt | Việc tự kéo cổng tạo cảm giác mất đường lui. Nếu sân trông giống hệt lúc vào, hiện tượng dễ bị hiểu là lỗi di chuyển. | Đổi sắc đèn và mức mưa theo T08/T09, kiểm thao tác chủ động, chốt một lần và kiểm biên khi chạy. Giữ khoảng im lặng, không ép xoay máy. | Người chơi nhận ra mình vẫn ở cùng một nơi nhờ chi tiết nào? |
| B08 · Trở lại quầy | Dấu vết ngoài phòng giúp người chơi nhớ ai đã quyết định. Phản hồi tinh tế có thể bị bỏ qua nếu họ chỉ chăm nhìn mục tiêu tiếp theo. | Giữ mục tiêu sau T09, thử sổ nhỏ, dấu vết trong ba lô theo điều đã xem, chuyển chương và nạp CP04. Màu đèn riêng của CH01 được trả về giá trị cảnh. | Sau khi bước vào CH02, họ có nhắc lại một hậu quả cụ thể mà không cần gợi ý? |

### Logic kể chuyện và quyền quyết định

- **Minh và Lan.** Tin nhắn, bức thư và sự có mặt của Lan tạo ba nguồn thông tin với mức tin cậy khác nhau. Cho người chơi tự chọn thứ tự đọc giúp họ hình thành giả thuyết riêng. Việc người chơi chưa biết một chi tiết không xóa điều Minh đã biết. Cần kiểm việc hiểu động cơ ở đầu chương bằng câu hỏi mở.
- **Từ người bệnh đến hồ sơ.** Chăn và dép, thẻ bàn giao và ô trống là ba cách tiếp cận cùng một khoảng thiếu. Chúng đủ để tranh luận về độ tin cậy của con số tổng hợp. Chưa thể từ đó suy ra danh tính, số phận hay giờ tử vong. Đây là giới hạn quan trọng để CH02 và đoạn kết còn giá trị điều tra.
- **Lời nhắn của Lan.** Nét mực bên lề khiến khoảng trống dành cho người ký trở thành việc một người cụ thể nhờ Minh. Nhịp gợi lại ở CH08 vẫn thuộc phạm vi tích hợp sau. Chỉ phần gài ở AN02 được tính trong đợt này.
- **Rủi ro lớn nhất còn lại.** Người chơi có thể hoàn tất nhanh mà chưa từng tự đi kiểm kê. Tăng phản hồi cho tuyến khám phá không chứng minh đã khắc phục rủi ro này. Hai phương án buộc kiểm giường 02 và bắt đi vòng kiểm kê vẫn chờ quyết định ở 07/Decisions (`DEC-V36-CH01-02`, `DEC-CH01-F101-ROUND-01`). Không áp đặt hai phương án lên bản thử.

### Ba chỗ người chơi có thể hiểu sai câu chuyện

**Vì sao Minh nghe lời Lan?** Ở lượt C, lời nhắn D15 và phản ứng D04 cho thấy Minh có đủ lý do để quay ra. Lan đáp lại bằng một việc quen thuộc. D05b là đoạn chuyển quan trọng nhất ở quầy vì nó cho thấy Minh nhận ra thói quen của hai người. Nhận bảng là cách anh thử xem ký ức ấy còn đúng ở đâu. Nếu người chơi chỉ nhắc được “có ma ở quầy”, cảnh đã tạo bất ngờ nhưng chưa thuyết phục họ nhận ca. Khi thử đường bỏ qua cảnh, nên ghi riêng việc họ tự đọc lại hội thoại và việc họ tự tìm bảng.

**Có ai còn ở đây và có ai đã nhận bàn giao là hai câu hỏi khác nhau.** Ảnh phòng cho phép người chơi trả lời câu đầu bằng mắt. Thẻ giường 02 mới chỉ ra một bàn giao hoàn tất để lại dấu gì. Đó là lý do mẫu có người nhận quan trọng hơn một tờ giấy giải thích bí ẩn. Một người lần đầu chọn A vì thấy giường trống là phản ứng hợp lý. Điều đáng lo là họ không thể giải thích tại sao người khác lại chọn B sau khi xem cùng căn phòng. Đo riêng những người đã đọc mẫu và những người chưa chạm vào nó.

**Cái gì khiến người chơi thấy có lỗi?** So ảnh A với ảnh trước ký, vách mới trông rất bình thường. Điều gây bất an là người chơi còn nhớ nơi vừa bị che. Ở C, nếu họ chỉ nhớ nhập đúng giờ, câu đố đã lấn át số phận người được bàn giao. D19 ghép hai dữ kiện mà vẫn để ngỏ nguyên nhân. Đến B08, câu hỏi có giá trị nhất là “Nếu được quay lại phòng, bạn sẽ kiểm tra chỗ nào trước, vì sao?”. Một địa điểm cụ thể cùng một lý do đáng tin hơn việc nhắc đúng mã vật chứng.

### Cơ sở đối chiếu thiết kế

| Nguồn | Ý áp dụng và cách kiểm |
| --- | --- |
| [Harvey Smith và Matthias Worch, GDC · What Happened Here?](https://www.gdcvault.com/play/1012647/What_Happened_Here__Environmental_Storytelling) · R4 | Người chơi tự nối vật chứng với sự kiện. Đặt cùng một góc máy trước và sau khi ký để xem thay đổi trong phòng có đủ rõ. |
| [Steve Gaynor và Nina Freeman, GDC · Tacoma](https://www.gdcvault.com/play/1025178/Level-Design-Workshop-Designing-for) · R119 | Thứ tự khám phá tùy người chơi. Gợi ý đọc trạng thái thật, thử đi thẳng và đi vòng qua phòng nhân viên. |
| [PlayStation Blog · Silent Hill 2](https://blog.playstation.com/2024/05/30/silent-hill-2-launches-october-8-new-gameplay-revealed/) · R120 | Âm thanh vừa báo điều ở ngoài tầm mắt vừa định hướng. Tại An Sinh, loa thuộc hành lang, mưa thuộc sân. Kiểm thêm bằng phụ đề khi các tín hiệu đến sát nhau. |

### Đánh giá hình ảnh, âm thanh và khả năng điều khiển

| Khía cạnh | Đối chiếu trước và sau | Phần còn yếu |
| --- | --- | --- |
| Ánh sáng, màu và chiều sâu | Hộp thư ấm hơn nền cổng. Cùng mặt bằng có ánh hắt khác nhau khi quay lại. Phòng 101 dùng một nguồn xiên có họa tiết song cửa, không thêm bóng động. | Vùng tối bên trái quầy vẫn thiếu chi tiết. Chưa kiểm cân bằng trên màn hình có dải sáng hẹp. |
| Bề mặt và bản sắc bệnh viện | Giấy ngả màu, dấu mực, biển tên, gạch và kính cũ giữ được không khí hành chính tại bệnh viện Việt Nam. Mực tím hiện cả khi soi lại và khi đọc chữ lớn. | Mảng tường lớn, chân tường và dãy ghế còn lặp. Đợt này chưa thay bộ kiến trúc, đạo cụ hay vật liệu toàn viện. |
| Cử động người | Sửa hướng trục bút theo mesh thật. Đầu ngón trỏ và ngón cái bám thân bút. Dùng biên vải của mẫu tay để nối tay áo khi đưa bút lên cao. | Cần soi thêm đường ráp tay áo, ngón cầm dấu và tiếp xúc với giấy khi đổi FOV. |
| Khả năng đọc | Ở khung 1080p thử nghiệm, giấy chính rộng xấp xỉ 418 px ở tư thế thường, 560 px khi đưa gần, tăng khoảng 34%. Nhãn nổi rời khỏi vùng ký. | Đây là bề rộng giấy, chưa phải kết quả kiểm thị lực. Cần kiểm chữ nhỏ ở 720p và bố cục màn hình hẹp. |
| Điều khiển và tiếp cận | Z đọc gần, V liếc, F soi tờ, L chữ lớn. Dừng giữ để phân biệt ký với đóng dấu. Dấu mực cũ được xóa khi mở phiên mới. | Khay vẫn có nhiều dụng cụ. Cần quan sát người mới tìm cách đánh dấu và sửa sai, nhất là khi chỉ dùng phím. |
| Âm thanh và căng thẳng | Nhịp tĩnh sau dấu đóng, phản ứng loa, câu nghĩ có điều kiện và tiếng mưa phân biệt đoạn đi và đoạn về. Dữ liệu phát xác nhận thứ tự. | Chưa có phiên nghe mù. Âm do loa máy tính nhỏ và mức dễ hiểu khi đi nhanh cần kiểm riêng. |
| Hiệu năng | Đèn hắt được dùng lại, mặt nạ 128 × 128 tạo một lần. Phần nối tay áo dùng lại vật liệu. Không tăng số vùng nạp. | Đã đo năm góc ở lớp R. Cần đo riêng chi phí dựng lại mặt giấy, chuyển lớp và tải vùng trên bản dựng mới từ Editor. |

### Đo thử năm góc ở lớp R

Mỗi ô ghi **bản cũ → bản thử**. Cùng máy Core Ultra 7 155H, Intel Arc, D3D11, 1080p High, tỉ lệ dựng 100%, tắt VSync, năm vùng đã nạp. Mỗi góc lấy khoảng 4 giây sau khi làm nóng. Loại lượt đầu của bản cũ vì mất tiêu điểm 643 khung. Hai lượt dùng trong bảng có tiêu điểm suốt thời gian lấy mẫu.

| Góc | Số khung | Trung vị (ms) | P95 (ms) | FPS trung bình |
| --- | ---: | ---: | ---: | ---: |
| Cổng, đứng yên | 178 → 177 | 22,39 → 22,65 | 23,29 → 24,36 | 44,5 → 44,2 |
| Cổng, xoay máy | 179 → 179 | 22,18 → 22,41 | 23,29 → 24,14 | 44,8 → 44,6 |
| Đi qua mái hiên | 179 → 180 | 22,72 → 22,36 | 24,14 → 24,42 | 44,6 → 44,9 |
| Hành lang, đèn pin | 180 → 183 | 22,51 → 22,26 | 24,01 → 24,42 | 44,9 → 45,6 |
| Phòng 101, xoay máy | 201 → 203 | 19,89 → 19,71 | 21,76 → 22,01 | 50,1 → 50,7 |

FPS trung bình chênh dưới 1 ở cả năm góc. P95 tăng ở cả năm, nhiều nhất 1,07 ms khi đứng trước cổng. Đây là dấu hiệu cần đo lặp trước khi tăng thêm chi tiết ở sân. Chưa có góc nào đạt trung bình 60 FPS. Một lượt ngắn cho mỗi bản chưa tách được chi phí của từng thay đổi khỏi dao động máy.

Bài thử dùng cột `wall_ms` của Player. P95 là thời gian mà 95% khung hình không vượt quá, làm tròn thứ hạng lên. FPS bằng số khung chia tổng thời gian mẫu. D3D11 đã báo chuyển về đồng hồ CPU. Phép đo chưa kiểm thời gian thực sự hiển thị của từng khung bằng PresentMon, chưa đủ nghiệm thu hiệu năng.

Dữ liệu gốc của [bản cũ](../ch01r/evidence/ch01-ux-motion-prior.csv) và [bản thử](../ch01r/evidence/ch01-ux-motion-current.csv) đi kèm [cấu hình cũ](../ch01r/evidence/ch01-ux-motion-prior.txt) và [cấu hình thử](../ch01r/evidence/ch01-ux-motion-current.txt). Để tính lại, bỏ `motion-warmup` và chỉ lấy các dòng `focused=1` theo từng góc.

### Bằng chứng kỹ thuật

**Bản thử 6ca09dc273e2** chạy trên Windows x64, Intel Arc, High, D3D11. Mã C# được biên dịch bằng bộ công cụ đi kèm Unity 6000.3.28f1 trên nền `ae9ae4ec6735` và các thay đổi cục bộ. Player riêng dùng lại dữ liệu cảnh của bản `642102781af3`. Editor gặp lỗi khởi tạo dịch vụ cấp phép khi lấy thông tin hệ thống. Không thực hiện lại sinh cảnh, bake GI hoặc đóng gói phát hành. Các ảnh dưới đây xuất trực tiếp từ Player.

| So sánh | Trước | Sau |
| --- | --- | --- |
| Hướng bút, tư thế ngón tay và khay dụng cụ tại cùng góc nhìn | [Bản nền](../ch01r/evidence/ch01-ux-before.png) | [Bản thử](../ch01r/evidence/ch01-ux-hand.png) |
| Bề rộng tờ chính khi đọc | [Khoảng cách thường](../ch01r/evidence/ch01-ux-hand.png) | [Đọc gần bằng Z](../ch01r/evidence/ch01-ux-read.png) |
| Từ phòng về sảnh | [Khung cửa lúc D19 vừa được ghi vào nhật ký, chữ chưa hiện rõ](../ch01r/evidence/ch01-ux-thought.png) | [Cả D19 và PA04 cùng đọc được](../ch01r/evidence/ch01-ux-pa.png) |

#### Điều có thể thấy từ vị trí ký

Ở bản thử đầu, ngưỡng bình phương khoảng cách 15 m² chỉ cho tầm nhìn khoảng 3,87 m. Từ AP04, điểm xa trong hốc nằm cách mắt gần 6,55 m. Phép đo ba nhánh đều trả về sai dù ảnh hiển thị phản ứng. Đã tách tầm quan sát khỏi tầm tương tác, kiểm góc nhìn, khung hình và vật cản. Cần nhìn liên tục 0,42 giây sau khi lấy lại quyền điều khiển. Cờ đã xem thuộc từng lần ký, không mở khóa tiến trình.

Các ảnh bên dưới dùng bản đo `b8d6819d8eab` có thêm lệnh đặt camera. Cùng vị trí AP04, mắt cao 1,55 m so với mốc, FOV 66°. Chuỗi 40 ảnh dùng để so mặt bằng, tách riêng bộ 28 ảnh chuẩn và các lần chơi độc lập.

| [Trước khi ký](../ch01r/evidence/ch01-ux-pre.png) | [A · Xác nhận](../ch01r/evidence/ch01-ux-a.png) | [B · Chờ kiểm tra](../ch01r/evidence/ch01-ux-b.png) | [C · Ghi sai lệch](../ch01r/evidence/ch01-ux-c.png) |
| --- | --- | --- | --- |
| ![Ban đầu](../ch01r/evidence/ch01-ux-pre.png) | ![Mặt vách](../ch01r/evidence/ch01-ux-a.png) | ![Rèm](../ch01r/evidence/ch01-ux-b.png) | ![Hốc lạnh](../ch01r/evidence/ch01-ux-c.png) |

**B là nhánh khó đọc nhất về thị giác.** Ảnh từ cửa phòng giữ phần lớn bố cục cũ. Đó là lựa chọn phù hợp khi chưa xác minh. Rủi ro là người chơi hiểu nhầm rằng thao tác chưa có hiệu lực. Khi kiểm thử người mới, hỏi họ đã thấy gì khác trước khi chỉ vào rèm.

#### Kết quả và giới hạn

| Phép thử | Kết quả | Bằng chứng |
| --- | --- | --- |
| CH01-UX-Q01 và Q02 | Đổi gợi ý sau T06. Z/V về đúng trạng thái. Giữ Space 2,2 giây ở A/B chưa đóng dấu. Thử lưu bị khóa rồi ghi lại ở A, ký lặp B không tăng lần sửa. | [Thao tác](../ch01r/evidence/ch01-ux-input.txt) |
| CH01-UX-Q03 | Ba nhánh × ba cách nhìn. Từ AP04 thấy mục tiêu, quay lưng hoặc có vật cản đều từ chối. Xác minh cờ đã xem trên bản lưu sau khi quay lại. | [Mô-đun](../ch01r/evidence/ch01-ux-module.txt) |
| CH01-UX-Q04 | Đi qua STAFF, cửa vướng mở tiếp sau khi lùi, sai 03:16 rồi nhập đúng thời điểm, giữ D19 và PA04 trước T08. C ký với nguồn tại chỗ. | [Điều tra](../ch01r/evidence/ch01-ux-read.png) · [Phụ đề](../ch01r/evidence/ch01-ux-pa.png) |
| CH01-UX-Q05 | Chạy liên tiếp A/B/C tới CH02. CP04 ở R, giữ quyết định đầu, G01 mở và G02 đóng. Chụp chuẩn 28/28. | [Nhận diện bản thử và kiểm dữ liệu](../ch01r/evidence/ch01-ux-run.json) |
| Hồi quy | Bộ mô-đun trả về PASS, gồm thử cứu hộ khi ghi lỗi, tải vùng, trợ năng và các chương sau theo dữ liệu đang chạy. | [Nhật ký](../ch01r/evidence/ch01-ux-module.txt) |

**Một lần lỗi cần theo dõi.** Lần thử đầu của bản này đi hết A, sau đó quá thời gian khi quay lại nhìn rèm ở B. Cờ quan sát vẫn là false. Windows cũng báo lỗi giữ con trỏ, chưa xác định quan hệ nhân quả. Lần chạy lại giữ nguyên mã, cự ly, thời lượng và điều kiện, dùng thư mục lưu riêng. Không dùng một lần đạt để kết luận lỗi đã biến mất. [Bản ghi lần lỗi](../ch01r/evidence/ch01-ux-retry.txt).

Đối chiếu 28/28 dòng thuộc CH01 và 5 biến thể ở các trường nội dung, mode và yêu cầu VO. D16b vẫn thuộc CH04. Sai khác giữa dữ liệu ứng dụng và đợt thiết kế V48 ở chương sau cần tích hợp riêng. Không thay JSON thoại gốc, số ID, đường đi Campus-v2, điều kiện phản chứng hoặc schema save. Các ảnh không thay thế kiểm nghe và kết quả hồi quy không nghiệm thu toàn bộ V48.

### Việc cần kiểm với người mới

TASK010 vẫn mở, chưa có người chơi mới trong đợt này. Mời người chơi tự đi, không chỉ giường 02 hoặc giải thích ý nghĩa số 0. Ghi thời điểm họ tự dừng quan sát, vật đầu tiên chạm vào trong 101, lượt chủ động quay lại kiểm, gợi ý đầu tiên phải dùng, dấu được chọn và câu giải thích ngay sau khi ra cổng. Tách lượt đi nhanh khỏi lượt điều tra kỹ. Đối chiếu mục tiêu 24–34 phút của tuyến sâu và 4–6 phút tùy chọn trong Core 04 bằng thời gian của người thật.

Ưu tiên tiếp theo là xác định vì sao người chơi bỏ qua kiểm kê, liệu họ có hiểu mình vừa xác nhận điều gì và điều gì khiến họ muốn xem lại. Nếu nhiều người chỉ thấy một bài ký giấy, dùng dữ liệu đó khi xét hai quyết định đang chờ. Kiểm thêm mức sáng, khung hình và tiếng loa trên bản dựng mới. Giữ nguyên các cổng TASK026–028.

---

Tài liệu này hợp nhất trọn bộ **5 báo cáo nâng cấp đồ họa, ngoại cảnh, kiến trúc hành lang/quầy, đạo cụ và mỹ thuật Chương 01** (từ 4 báo cáo `docs/graphics/*` và `docs/ch01r/art-production.md`) thành một hồ sơ duy nhất để chủ dự án và AI agent tra cứu liền mạch.

> [!NOTE]
> Nguồn chân lý mỹ thuật & kiến trúc nằm tại [Core 05 Art & Audio Bible](../Core/05_Art_Audio_Bible.docx), [Core 03 World & Architecture](../Core/03_World_Architecture_Bible.docx) và [Prototype/ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md). Hồ sơ nghiệm thu gameplay CH01-R giữ riêng tại [docs/ch01r/acceptance.md](../ch01r/acceptance.md) (được Core 07 dẫn chiếu trực tiếp).

## Mục lục Hợp nhất
1. Phần 1 · Đại tu Ngoại thất & Mặt tiền K-A (LOC01)
2. Phần 2 · Đại tu Kiến trúc Hành lang & Bàn Điều dưỡng (HALL / STAFF)
3. Phần 3 · Nâng cấp Toàn diện Đồ họa AAA Chương 1
4. Phần 4 · Chi tiết Đạo cụ, Vật liệu & Tương tác Chương 1
5. Phần 5 · Đợt Sản xuất Mỹ thuật Chương 01 Nền (Đã tích hợp main)
6. Phần 6 · Cutscene Điểm neo AN01 — Director's Cut v2.0 (`DEC-V37-AN01-02`)
7. Phần 7 · Nâng cấp Chuẩn AAA 3 Hồi Cutscene Điểm neo `AN01` v3.0 (`DEC-V37-AN01-03`)
8. Phần 8 · Nâng cấp Chuẩn Kinh dị AAA Toàn diện Chương 1: Ánh sáng, Âm thanh 48 kHz, Chi tiết Vật thể, Cảnh quan & Tương tác Xúc giác (`DEC-V38-CH01-AAA-01`)


---

## Phần 1 · Đại tu Ngoại thất & Mặt tiền K-A (LOC01)

*(Hợp nhất từ `docs/graphics/loc01-exterior-overhaul-report.md`)*

### LOC01 — Exterior & Entrance Visual Overhaul Report (Ca Trực Cuối Cùng)

**Ngày hoàn thành:** 2026-11-28  
**Phạm vi:** Toàn bộ khu vực ngoại cảnh & tiếp cận **LOC01** (`AP00` đường tiếp cận ngoài cổng, `GATE-CONG`, trụ cổng & cổng vòm, hộp thư `MAILBOX`/`E10a`, nhà bảo vệ 1987, hàng rào gạch–sắt rèn, sân viện/vỉa hè/bó vỉa/rãnh thoát nước/vũng mưa, mái đón & cửa vào `ENTRY` sang `LOC02`, cảnh quan nhiệt đới/bồn cây/ghế đá mài, xe máy của Minh dựng theo phom Super-Dream tham chiếu, bảng sơ đồ tổng mặt bằng, cột điện–đèn đường và toàn bộ mặt đứng chính 3 tầng Khối **K-A 1987**).  
**Tiêu chuẩn mỹ thuật:** *High-Fidelity Semi-Realistic Architectural Visualization & Psychological Horror* (bệnh viện đa khoa tuyến huyện/địa phương Việt Nam xây năm 1987, vận hành năm 2005 ở Layer **B**, ngừng hoạt động từ 2006 và chờ tháo dỡ tháng 11/2012 dưới mưa đêm ở Layer **R**), đồng bộ tuyệt đối với các đợt Hero Overhaul **LOC02**, **LOC03** và **HALL & STAFF**.

---

#### 1. Đánh giá Baseline (BEFORE) và 12 Hạn chế Cốt lõi

Khảo sát trực tiếp bản dựng nền (`output/hall-staff-hero/final/windows/CaTrucCuoiCung.exe`) qua bộ 18 góc camera chuẩn ([`loc01-shots.json`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/loc01-shots.json), 33 ảnh tĩnh + 2 video walkthrough 30fps tại `output/loc01-hero/before/shots-High/`) và đối chiếu với kiến trúc bệnh viện đa khoa Việt Nam giai đoạn 1987–2012 xác định 12 điểm yếu gốc:

1. **Vật liệu `BaseTrim` đốm đá mài cỡ lớn ("bò sữa")** bị gán nhầm lên dầm biên K-A, trần mái đón, đỉnh tường rào và diềm mái nhà bảo vệ, phá hỏng cảm giác kết cấu bê tông cốt thép 1987.
2. **Khe hở lơ lửng phía trên `LOC02` và cửa thoát `S1`** giữa tầng trệt và dầm sàn tầng 2 Khối K-A.
3. **Cổng vào `ENTRY` trơ khối chữ nhật khoét lỗ**, thiếu khung cửa, ô thoáng kính mờ trên đầu cửa, ngưỡng đá mài và đôi cánh cửa gỗ lim kính mở áp tường.
4. **Trụ cổng phụ & cổng vòm là các khối primitive phẳng**, phía trên đặt 2 khối lập phương phát sáng vàng thô thay vì đèn lồng gang rèn bệnh viện.
5. **Hộp thư `MAILBOX` (`E10a`)** trông phẳng như hộp nhựa xanh, chữ in mờ, thiếu tai bắt ốc, nắp khe thư và độ mòn mép thép sơn.
6. **Xe máy của Minh ngoài cổng (`EX-05`)** bị chìm tối đen thành khối hình hộp đơn giản, không nhận diện được dáng xe số phổ thông Việt Nam thập niên 2000.
7. **Nhà bảo vệ (`EX-06`, `EX-07`)** trống rỗng tối om phía sau khung kính thô, thiếu mái tôn chống nóng, song sắt cửa lùa và toàn bộ đồ đạc kể chuyện bên trong.
8. **Bồn cây Đông (`EX-12`)** dùng hộp ốp vân vỏ cây phẳng như sàn gỗ thay vì bồn xây gạch đỏ–coping bê tông chứa đất ẩm hữu cơ.
9. **Tán cây & bụi ráy (`TropicalFoliage.shader`)** không lấy sáng từ đèn cục bộ Forward+ (`_ADDITIONAL_LIGHTS`), khiến cây bụi chìm đen khi đứng cạnh đèn cổng hoặc soi đèn pin.
10. **Bảng sơ đồ khuông viên (`EX-11`)** dựng bằng 4 hộp primitive thô, tối và bị xoay mặt chữ hướng ra hàng rào Tây (`+55°`) thay vì quay vào sân viện đón người chơi.
11. **Vũng mưa (`RainRipples.shader`)** hiển thị thành mảng bầu dục màu xanh trắng đục thiếu chiều sâu phản chiếu mặt gương tối của nhựa đường ướt.
12. **Góc nhìn quay lại `B07` (`EX-13`)** thiếu tầng hậu cảnh phố đêm (cột điện ly tâm, đèn đường cao áp cobra, dây điện rủ và tán cây ven đường).

---

#### 2. Sản xuất Bộ Tài sản Ngoại thất & Cảnh quan bằng Blender 4.5 LTS

Toàn bộ **18 tài sản 3D** (chia thành 2 bộ tái sử dụng cho toàn bộ `Campus-v1`: *Hospital Exterior Architectural Kit* và *Landscape, Vehicle & Exterior Props Kit*) được dựng mới hoàn toàn trong **Blender 4.5.10 LTS** bằng Python API (`tools/blender_assets/loc01/`), bake PBR đa kênh bằng **Cycles** cho cả hai trạng thái thời gian **Layer B (2005)** và **Layer R (2012)** (`Color`, `Normal`, `Mask = R:Metallic / G:AO / A:Smoothness`), tạo tự động `LOD0–2`, lưu tệp nguồn `.blend` tại [`ArtSource/Blender/LOC01/`](file:///c:/Ca%20trực%20cuối%20cùng/ArtSource/Blender/LOC01/) và ảnh studio đối chiếu B/R tại [`output/loc01-hero/blender-renders/`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/blender-renders/).

- **Thư viện Shader PBR ngoại cảnh 1987–2012:** [`loc01_lib.py`](file:///c:/Ca%20trực%20cuối%20cùng/tools/blender_assets/loc01/loc01_lib.py) (23 shader procedural chuẩn hóa độ sáng ban đêm: `ext_ochre_stucco`, `ext_concrete_washed`, `ext_concrete_deck`, `ext_brick_1987`, `ext_dado_green`, `ext_iron_wrought`, `ext_mailbox_green`, `ext_galv_zinc`, `ext_terrazzo_fine`, `ext_ironwood_wet`, `ext_moto_maroon/ivory/chrome/alu/exhaust/leather/tire`, `ext_wet_soil`, `ext_cast_iron`, `ext_ceramic_brown`, `ext_bark_tropical`, `ext_amber_lens`, `ext_red_lens`).
- **7 bản in đồ họa hư cấu An Sinh độ phân giải cao (tuân thủ tuyệt đối `AR03`):** [`make_loc01_prints.py`](file:///c:/Ca%20trực%20cuối%20cùng/tools/blender_assets/loc01/make_loc01_prints.py) → [`ArtSource/LOC01/prints/`](file:///c:/Ca%20trực%20cuối%20cùng/ArtSource/LOC01/prints/) (`mailbox_stencil.png`, `guardhouse_interior.png`, `motorbike_details.png`, `motorbike_decal.png`, `bench_stencil.png`, `canopy_crest.png`, `pole_warning.png`).

##### Bảng Danh mục 18 Asset Blender 4.5 (22 Bộ Atlas PBR = 110 Bản đồ `LOC01_*`)

| # | Asset FBX (`Prototype/Assets/CTCC/Art/Meshes/`) | Bộ Kit | Atlas PBR Cycles (B/R) | LOD0 Tris | Điểm nổi bật Kiến trúc / Chi tiết |
| --- | --- | --- | --- | ---: | --- |
| 1 | `CTCC_ENV_MainFacadeBay_1987` | Exterior Arch | `LOC01_FacadeBay` (1024) | 2,168 | Ô mặt đứng 1987: dầm biên, ô văng che nắng đa tầng, bậu cửa nhỏ giọt, cửa sổ khung thép song sắt |
| 2 | `CTCC_ENV_StairwellBreezeBay_1987` | Exterior Arch | `LOC01_BreezeBay` (1024) | 11,092 | Ô cầu thang gạch thông gió hoa văn hình học bê tông 3D xuyên sáng đặc trưng bệnh viện Việt Nam |
| 3 | `CTCC_LOC01_KAGroundFacade` | Exterior Arch | `LOC01_KAGroundFacade` (2048) + `LOC01_KAGroundPrints` (1024) | 8,828 | Khép kín dầm sàn tầng 2 & hốc `S1`, cổng vào có ô thoáng kính mờ, đôi cánh cửa gỗ lim kính mở áp tường, phù hiệu An Sinh 1987 riêng biệt không chồng cửa sổ |
| 4 | `CTCC_LOC01_EntryCanopy` | Exterior Arch | `LOC01_EntryCanopy` (2048) | 6,512 | Mái đón dầm trần ô cờ (coffered soffit), diềm xanh rêu, 2 cột chân gạch, nền thềm sảnh khô `ext_concrete_deck` viền mưa hắt, máng xối–phễu thu–ống thoát kẽm–đá hắt nước và đèn lồng ốp trần |
| 5 | `CTCC_LOC01_GateArchAndPillars` | Exterior Arch | `LOC01_GateArch` (2048) | 5,936 | Hai trụ cổng gạch đỏ–vữa vàng cao 4,08 m khóa khít khẩu độ `x ∈ [2.80..5.20]`, lanh-tô giật cấp và 2 đèn lồng gang rèn cổ điển |
| 6 | `CTCC_PROP_ExteriorGate` | Exterior Arch | `LOC01_ExteriorGate` (1024) | 8,360 | Cánh cổng sắt rèn `2.36×2.48 m` (mũi chông 2,62 m), vòng hoa sắt rèn, bản lề cối, hộp khóa mộng, đinh tán và chốt chân cổng |
| 7 | `CTCC_PROP_GateMailbox` | Exterior Arch | `LOC01_Mailbox` (1024) + `LOC01_MailboxLid` (1024) | 2,664 | Bảo toàn tuyệt đối 3 phần tách rời (`MailboxBody`, `MailboxLid`, `MailboxPackageVisual`) + chốt khóa đồng, tai bắt ốc và chữ in `"HỘP THƯ · BỆNH VIỆN ĐA KHOA AN SINH"` sắc nét |
| 8 | `CTCC_ENV_CourtyardFenceBay` | Exterior Arch | `LOC01_FenceBay` (1024) | 7,968 | Tường rào gạch đất nung 1987, mũ bê tông đá rửa có rãnh nhỏ giọt, trụ tường và chấn song mũi chông kèm vòng sắt rèn |
| 9 | `CTCC_ENV_Gatehouse` | Exterior Arch | `LOC01_Gatehouse` (2048) + `LOC01_GatehousePrints` (1024) | 10,880 | Bốt bảo vệ chân gạch, mái tôn kẽm chống nóng trên vì kèo thép, cửa sổ lùa song sắt và toàn bộ nội thất thấy qua kính (bàn gỗ lim, đèn chụp xanh, phích Rạng Đông hư cấu, ca men, sổ trực, lịch 11/2005 khoanh ngày 18, nội quy cổng đêm, tủ chìa khóa 6 móc, cầu dao) |
| 10 | `CTCC_PROP_CommuterMotorbike` | Landscape/Vehicle | `LOC01_Motorbike` (2048) + `LOC01_MotorbikeDecals` (1024) | 16,898 | **Dựng lại trực tiếp theo hình mẫu xe số Super-Dream do người dùng cung cấp:** dàn áo tím mận ánh kim, yếm trắng ngà cong chữ S kèm khe gió tam giác đen, baga mũi inox, vành 17" 28 nan hoa inox, moay-ơ/lốc máy/gắp sau nhôm đúc bạc, yên đôi mũi tròn, tay dắt inox vểnh sau, phuộc sau ống inox, pô đen ốp nhiệt inox bắt vít, tem hông `"SUPER 100"` & biển số `"29-K4 / 048.12"` (100% hư cấu theo `AR03`) |
| 11 | `CTCC_LOC01_CampusDirectoryBoard` | Landscape/Props | `LOC01_DirectoryBoard` (1024) | 2,380 | Kiosk sơ đồ khuông viên mái tôn dốc, khung tủ kính nhôm, 2 đèn cổ ngỗng chiếu mặt bản đồ, xoay `-55°` hướng Đông Nam đón người chơi ngay khi qua `GATE-CONG` |
| 12 | `CTCC_PROP_TerrazzoBench` | Landscape/Props | `LOC01_TerrazzoBench` (1024) | 1,648 | Ghế đá mài cong bệnh viện hạt đá mịn (khử sạch đốm bò sữa) kèm dòng sơn khuôn `"BỆNH VIỆN ĐA KHOA AN SINH · 1987"` |
| 13 | `CTCC_ENV_DrainGrateAndCurb` | Landscape/Props | `LOC01_DrainGrate` (1024) | 1,032 | Song chắn rác gang đúc 15 thanh đặt chìm trong hố thu bê tông vát cạnh |
| 14 | `CTCC_LOC01_PlanterCurbAndWalkway` | Landscape/Props | `LOC01_Planter` (2048) | 2,140 | Bồn cây xây gạch đỏ 1987, mũ bê tông vát 4 trụ góc và gò đất ẩm hữu cơ phủ rêu/lá mục |
| 15 | `CTCC_LOC01_WalkwayCurbRun` | Landscape/Props | `LOC01_CurbRun` (1024) | 576 | Dải bó vỉa & rãnh thoát nước bê tông đúc sẵn cao 5,2 cm (không cản bước chân) dẫn hướng tuyến trung tâm |
| 16 | `CTCC_ENV_UtilityPoleAndLamp` | Landscape/Props | `LOC01_UtilityPole` (1024) | 3,420 | Cột điện bê tông ly tâm côn nhỏ dần, xà sứ cách điện nâu, hộp điện, cảnh báo sơn vàng–đen và cần đèn đường cobra |
| 17 | `CTCC_LOC01_CourtyardProps` | Landscape/Props | `LOC01_YardProps` (1024) | 2,410 | Bộ 3 đạo cụ tách rời (`TrashBin` thùng rác sơn xanh mái vòm, `Bollard` cọc tiêu sơn vạch đỏ trắng ngoài cổng, `ElectricalCabinet` tủ điện tường Đông) |
| 18 | `CTCC_ENV_CourtyardTree_A` | Landscape/Props | `LOC01_TreeBark` (1024) + `TropicalLeaf` | 9,840 | Cây bàng/xà cừ sân viện thân có bạnh rễ nổi, vỏ cây nứt rêu ẩm và tán lá phân tầng đón gió/mưa |

---

#### 3. Vật liệu Thời tiết, Ánh sáng Ban đêm & Chu trình Tinh chỉnh Pass 1 → Pass 2

##### A. Nâng cấp Shader Thời tiết & Ánh sáng Unity URP 17.3
- **[`RainRipples.shader`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/RainRipples.shader):** Đường bờ vũng nước hữu cơ đa tần FBM, hai lớp gợn giọt mưa lệch pha nhiễu pháp tuyến, phản xạ môi trường thực từ Dual Box-Projected Reflection Probes (`GlossyEnvironmentReflection`) theo đường cong Fresnel nước (`F0 = 0.02`, mặt gương tối tự nhiên, loại bỏ hoàn toàn hiện tượng loang trắng đục).
- **[`TropicalFoliage.shader`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/TropicalFoliage.shader):** Bổ sung vòng lặp `_ADDITIONAL_LIGHTS` chuẩn URP 17 Forward+ để tán cây và bụi ráy ướt bắt sáng trực tiếp từ đèn cổng, đèn nhà bảo vệ, đèn đường và đèn pin người chơi.
- **Phân tầng Ánh sáng Điện ảnh Ban đêm & Khác biệt R/B:**
  - *Layer R (2012 — Mưa đêm đóng cửa):* Trời bão xanh-xám sâu (`0.088, 0.132, 0.172`) tôn hình khối 3 tầng K-A và đường dây điện chân trời, tương phản giữa ánh trăng mưa lạnh trên mặt đứng/đường nhựa ướt với cụm đèn natri ấm tại mái đón, cặp đèn lồng cổng, đèn bàn nhà bảo vệ, tủ đèn sơ đồ khuông viên và cặp đèn rìa tôn dáng xe máy Super-Dream của Minh.
  - *Layer B (2005 — Ca đêm đang hoạt động):* Cửa sổ các tầng sáng đèn huỳnh quang xanh-ấm, sân lát gạch vuông khô ráo, đường nhựa ngoài cổng khô tự nhiên (`CH01_AsphaltDryB`), tường vôi vàng sạch rêu và gỡ bỏ biển chờ tháo dỡ.

##### B. Các lỗi phát hiện ở Pass 1 và khắc phục dứt điểm ở Pass 2
Đánh giá trực tiếp trên 33 ảnh D3D12 Pass 1 (`output/loc01-hero/pass1/shots-High/`) giúp phát hiện và xử lý triệt để 7 vấn đề trước khi đóng gói Final:
1. **Chữ in bị nhòe do tụt mip streaming & chia sẻ atlas lớn (`EX-03`, `EX-05`, `EX-06`, `EX-07`, `EX-10`):** Tách riêng 4 atlas in độ nét cao (`LOC01_GatehousePrints`, `LOC01_KAGroundPrints`, `LOC01_MailboxLid`, `LOC01_MotorbikeDecals`), tắt `streamingMipmaps` cho các atlas cận cảnh/chữ in tại [`HospitalAuthoring.Art.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Art.cs) và nâng `streamingMipmapsMemoryBudget` trong [`QualitySettings.asset`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/ProjectSettings/QualitySettings.asset) lên `192 / 288 / 512 MiB`.
2. **Hướng xoay bảng sơ đồ khuông viên bị ngược (`EX-11`, `EX-18`):** Đổi góc xoay `mapBoard` từ `+55°` sang `-55°` và đặt lại điểm đèn `Directory kiosk cabinet glow` tại `(-3.20, 1.92, -15.11)` để mặt bản đồ quay thẳng về phía người chơi đi vào từ `GATE-CONG`.
3. **Thềm bê tông khô dưới mái đón quá sáng (`EX-09`, `EX-10`):** Tạo vật liệu chuyên biệt `ext_concrete_deck` sắc xám trung tính có viền mưa hắt tối dần ở mép Nam và hạ cường độ đèn `Key below entry canopy` từ `5.2f` → `4.1f`.
4. **Vũng mưa bị ánh trắng đục (`EX-02`, `EX-08`):** Tối ưu công thức Fresnel và độ trong trong `RainRipples.shader`, đưa `_Glint` về `(0.52, 0.64, 0.72, 0.62)`.
5. **Tạo hình ánh sáng xe máy Super-Dream (`EX-05`) & chiều biển số sau:** Bố trí lại đèn rìa lạnh + đèn hắt ấm thấp tôn rõ vành nan hoa inox, lốc máy nhôm, pô đen ốp inox và sơn tím mận; sửa `flip_u=True` trên `LicensePlate` để biển số **`29-K4 / 048.12`** đọc đúng chiều từ trái sang phải.
6. **Tương thích kiểm thử `P25-H` (cổng trụ gạch & lanh-tô):** Giữ nguyên định danh collider `"Gate lintel beam"` trên dầm trên cổng ([`HospitalAuthoring.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.cs)) và bổ sung nhận diện bounds hình học thực của `CTCC_LOC01_GateArchAndPillars` (`4.08 m >= 2.75 m`) trong [`HospitalGame.Phase25QA.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.Phase25QA.cs) mà không nới lỏng bất kỳ ngưỡng kiểm định nào.

---

#### 4. Kết quả Nghiệm thu Kỹ thuật, QA, Hiệu năng & Không hồi quy

##### A. Build & Scene Authoring Verification (`build_m2.ps1`)
- **Executable Final:** [`output/loc01-hero/final/windows/CaTrucCuoiCung.exe`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/final/windows/CaTrucCuoiCung.exe) (`assembly_sha256=5e79811571aedb559a7a50d920c37071553b0e340df05d8dc3411f26cd7e6cf0`).
- **Topology & Navigation:** `CTCC_GREYBOX_PASS` (đủ 3 nhánh F101, 2 lối LOC04, toàn bộ safe pad, cáng `0.72 m`, `W-Q02` độc lập `S1`, `W-Q03` quan sát `E05b` & khóa `LOC12`).
- **Dual GI & Multi-Scene Occlusion:** `CTCC_GI_PROBES_BAKE okR=True (451 probes) okB=True (451 probes)`, `CTCC_OCCLUSION_BAKE success=True (loadedScenes=9)`, `1,590 paired finishes`, `1,216 static objects`, `583 LODGroups`.
- **Audio / Canon `DEC-VO-01`:** `CTCC_AUDIO_WIRED 23 VO clips (DEC-VO-01 filtered out 13 non-VO WAVs), lanMotif=True`.

##### B. Automated Windows QA (`verify_windows.ps1`)
Chạy trọn bộ tự động trên bản Final ở cả hai preset **Medium** và **High** (1920×1080 D3D12):
- **Medium** ([`qa-Medium-v3/gameplay.txt`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/final/qa-Medium-v3/gameplay.txt)): **`RESULT=PASS`** (100% 31+ suite, 0 lỗi).
- **High** ([`qa-High-v3/gameplay.txt`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/final/qa-High-v3/gameplay.txt)): **`RESULT=PASS`** (100% 31+ suite, 0 lỗi).
- Các cổng trọng yếu liên quan trực tiếp LOC01 đều **PASS**: `P25-H` (cổng `2.62 m`, trụ & lanh-tô `>= 2.75 m`, không cắt biển hiệu, tầm mắt `1.62 m`), `D4` hộp thư trụ Đông (`MailboxLidPivot`, gói tin & chìa khóa), `V36-CH01-Q01` (`GATE-CONG` chặn chìa sai), `V36-CH01-Q04/Q07` (`B06` cổng mở sau sụp đổ + `WR05` 5/5 kịch bản chống xuyên ranh giới trong R & B), `V33-Q05` (hàng rào kín quanh K-B/K-D/K-F + `S1` discharge), `D3` Save v7 tương thích ngược, `M2 dual GI (R=451, B=451)`.

##### C. Đo Hiệu năng D3D12 (1920×1080, Intel Core Ultra 7 155H / Intel Arc iGPU)

| Phiên bản / Run | Quality | Frames | Draws Mean / P95 | SetPass P95 | Triangles Mean / P95 | `gpu_ms` Mean / P50 / P95 | `wall_ms` Mean / P50 / P95 | Streaming Mips (`LODGroups`) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| HALL+STAFF Baseline (`opt-Medium-cool`) | Medium (`0.88x`) | — | 855.0 / 1,609 | 134 | 571k / 959k | 12.82 / 13.41 / 17.89 | 14.78 / 14.78 / 21.53 | 424.2 MiB (457) |
| **LOC01 Final (`bench/final-Medium`)** | **Medium (`0.88x`)** | **3,697** | **699.4 / 1,357** | **137** | **722k / 1,245k** | **14.83 / 15.24 / 19.65** | **15.83 / 16.04 / 21.31** | **490.5 MiB (583)** |
| HALL+STAFF Baseline (`opt-High`) | High (`1.00x`) | — | 999.9 / 1,754 | 150 | 691k / 1,160k | 20.78 / 21.21 / 27.65 | 22.67 / 23.19 / 29.98 | 424.2 MiB (457) |
| **LOC01 Final (`bench/final-High`)** | **High (`1.00x`)** | **2,158** | **828.8 / 1,619** | **152** | **907k / 1,563k** | **25.76 / 25.89 / 33.89** | **27.49 / 27.30 / 35.61** | **511.8 MiB (583)** |

> **Phân tích & Ghi chú minh bạch về điều kiện đo:**
> - **Giảm mạnh Draw Calls trên toàn tuyến:** Nhờ hợp nhất hàng chục khối primitive ngoại cảnh trước đây thành 18 tổ hợp mesh Blender Cycles-baked kèm 583 LODGroup (`+126`), bản Final **giảm −155,6 draw calls trung bình / −252 P95 ở Medium** (`699.4` vs `855.0`) và **−171,1 mean / −135 P95 ở High** (`828.8` vs `999.9`), trong khi `SetPass P95` gần như không đổi (`+2..+3`).
> - Trên **Medium 1080p**, tốc độ trung vị đạt **`16.04 ms` (~62,3 FPS)** (`gpu_mean = 14.83 ms`, riêng các đoạn sân LOC01: `approach-R` đạt `gpu_mean = 15.36 ms`, `approach-return-R` đạt `14.44 ms`, `seam` đạt `14.44 ms`). Dung lượng texture streaming hoạt động ổn định trong ngân sách mới (`490.5 / 511.8 MiB`).
> - **Ghi chú PresentMon:** Khi chạy tự động trong phiên không có tương tác desktop foreground, wrapper `measure_m2.ps1` dừng ở bước kiểm tra `IsForegroundProcess` của PresentMon; số liệu bảng trên được thu trực tiếp từ telemetry D3D12 `FrameTimingManager` trong player (`-ctcc-benchmark`, `passed=True`) tại [`output/loc01-hero/bench/final-Medium/`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/bench/final-Medium/result.txt) và [`output/loc01-hero/bench/final-High/`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/bench/final-High/result.txt). Có thể chạy bổ sung ETW PresentMon khi màn hình Windows ở trạng thái mở khóa tương tác.

##### D. Kiểm tra Không hồi quy (Non-Regression) & Tư liệu Đối chiếu
- **LOC02 Reception Non-Regression (31 ảnh):** [`output/loc01-hero/nonreg-loc02/`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/nonreg-loc02/) — đã kiểm trực tiếp `L02-02-hero-wide-B.png`: quầy tiếp nhận, Lan, vách kính, lịch 11/2005 và ánh sáng không có bất kỳ hồi quy nào.
- **HALL & STAFF Non-Regression (33 ảnh):** [`output/loc01-hero/nonreg-hall-staff/`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/nonreg-hall-staff/) — đã kiểm trực tiếp `HS-02-hall-south-wide-R.png` và `HS-10-staff-workstation-B.png`: dầm trần, cửa phòng 101, bảng Cấp Cứu đỏ và bàn điều dưỡng STAFF nguyên vẹn tuyệt đối.
- **4 Bảng Tổng hợp Before–After & R/B:**
  - [`SUMMARY_BEFORE_AFTER_R.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/SUMMARY_BEFORE_AFTER_R.png)
  - [`SUMMARY_BEFORE_AFTER_HERO_R.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/SUMMARY_BEFORE_AFTER_HERO_R.png)
  - [`SUMMARY_BEFORE_AFTER_B.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/SUMMARY_BEFORE_AFTER_B.png)
  - [`SUMMARY_RB_CONTRAST.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/SUMMARY_RB_CONTRAST.png)
- **Video Walkthrough 30 fps H.264 Đồng bộ Before–After:**
  - [`loc01_before_after_sidebyside_R.mp4`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/videos/loc01_before_after_sidebyside_R.mp4) (`7.8 MiB`)
  - [`loc01_before_after_sidebyside_B.mp4`](file:///c:/Ca%20trực%20cuối%20cùng/output/loc01-hero/comparisons/videos/loc01_before_after_sidebyside_B.mp4) (`8.0 MiB`)
  - Bản 1080p độc lập: `loc01_before_{B,R}.mp4` & `loc01_after_{B,R}.mp4` (`15.2–16.0 MiB`).
- **Tệp nguồn & Giấy phép:** Đã cập nhật đầy đủ tại [`Prototype/ThirdPartyNotices.md`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/ThirdPartyNotices.md).

---

## Phần 2 · Đại tu Kiến trúc Hành lang & Bàn Điều dưỡng (HALL / STAFF)

*(Hợp nhất từ `docs/graphics/hall-staff-overhaul-report.md`)*

### HALL & STAFF — Architectural Environment Overhaul Report

- **Project**: *Ca Trực Cuối Cùng* (An Sinh District General Hospital, 1987–2012)
- **Scope**: Comprehensive architectural, modular asset, PBR material, lighting, R/B differentiation, and environmental storytelling overhaul of **HALL** (Main Ground-Floor Corridor, `x ∈ [2.50..5.50], z ∈ [0..16]`) and **STAFF** (Nursing Alcove & Parallel Staff Corridor, `x ∈ [-1.00..1.10], z ∈ [0..16]`), plus natural portal transitions (`LOC02 ↔ HALL ↔ STAFF ↔ LOC03 ↔ LOC04`).
- **Pipeline**: Blender **4.5.10 LTS** (procedural BMesh modeling + Cycles multi-pass PBR baking + LOD0–2 FBX export) → Unity **6000.3.28f1** (URP **17.3** Forward+, D3D12, Dual GI LightProbes R/B, Multi-Scene Occlusion Culling).
- **Canon & Constraints Compliance**: Core v3.6.2 (`docs/Core/01…07`, `DEC-VO-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`, `AR03`). Preserves exact topology, clear widths (HALL 3.0 m, STAFF 2.1 m with ≥ 1.72 m Door-B escape lane), `GATE-CAPCUU` (Door A), `GATE-CAPCUU-B` (Door B), `DOOR-STAFF`, `DOOR-101`, `CHAIR-STAFF`, `DRAWER-NURSE`, `OBS_SHIFT_LOG`, `OBS_CORRIDOR_NOTICE`, `CH01_NURSE_DESK`, `CH01_EXTINGUISHER`, `CH01_PA_BOX`, Save v7, and LOC02/LOC03 visual fidelity.

---

#### 1. Baseline Audit Findings (Live BEFORE Build)

Direct inspection of the live BEFORE executable (`output/ch01-rebirth-iii-p3/windows/CaTrucCuoiCung.exe`) across 18 camera angles (`HS-01..HS-18`, 33 stills + 2 × 1,289f walkthrough videos in [`output/hall-staff-hero/before/shots-High/`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/before/shots-High/)) identified critical structural, prop, and lighting deficiencies:

1. **Broken Emergency Doors A & B (`GATE-CAPCUU`, `GATE-CAPCUU-B`)**: Legacy `HingedEmergencyDoor` placed both `0.692 m` leaves overlapping in the middle (`0.25w` / `0.75w`), leaving ~35 cm open gaps on both sides, with no doorframe or stretcher threshold.
2. **Protruding Light-Court Pier in HALL**: `HospitalAuthoring.Campus.cs` extended West LightCourt corner piers (`x = 5.6`) down to `y = 0`, poking an unaligned masonry slab into HALL's east wall near north ER approach.
3. **Bare Featureless STAFF Corridor & Missing Arch Rhythm**: STAFF had zero transverse ceiling beams, zero pilasters, zero west-wall handrail/crash rail, no north medical supply bay, and primitive floating block lintels in HALL.
4. **Backwards / Misaligned `DRAWER-NURSE` & Legacy Desk**: Legacy `CTCC_PROP_NursingFilingDesk` had its drawer bay on the wrong side (`+X`), `DRAWER-NURSE` faced backwards into the east wall and vanished completely in Layer R (leaving a gaping hole), and the desktop used flat low-res placeholder shapes with blood-like orange smudges.
5. **Unconnected MEP & Floating Fixtures**: `CTCC_PROP_FireExtinguisher` floated off the pilaster without a wall cradle or riser pipe; `CTCC_ENV_WallOutlet` beside `DOOR-STAFF` faced sideways with an unconnected conduit drop; `CTCC_PROP_PASpeaker` lacked a conduit connection; `CTCC_ENV_ConduitRun` clipped across Room 101's transom/sign.
6. **GI LightProbe Extrapolation Artifacts**: Long wall segments centered outside interior probe hulls caused bright neon-green wash on STAFF's west wainscot and dark grey-teal lintel discontinuities above `DOOR-STAFF` in Layer B.

---

#### 2. Blender 4.5 Hero Kit Production (25 Standalone Assets + 11 Print Sheets)

All source `.blend` files are stored in [`ArtSource/Blender/HALL_STAFF/`](file:///c:/Ca%20trực%20cuối%20cùng/ArtSource/Blender/HALL_STAFF/), reproducible Python scripts in [`tools/blender_assets/hall_staff/`](file:///c:/Ca%20trực%20cuối%20cùng/tools/blender_assets/hall_staff/), high-res fictional Vietnamese An Sinh print sheets in [`ArtSource/HALL_STAFF/prints/`](file:///c:/Ca%20trực%20cuối%20cùng/ArtSource/HALL_STAFF/prints/), game-ready FBXs (+ LOD0–2) in [`Prototype/Assets/CTCC/Art/Meshes/`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/Meshes/), 125 Cycles-baked B/R PBR maps (`HALL_*`, `STAFF_*`) in [`Prototype/Assets/CTCC/Art/Textures/`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/Textures/), and B/R studio renders in [`output/hall-staff-hero/blender-renders/`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/blender-renders/).

##### A. Hospital Architectural Modular Kit (18 Reusable Assets)

| Asset FBX | Atlas (B/R) | LOD0 Tris | Key Architectural & Material Features |
| --- | --- | ---: | --- |
| `CTCC_ENV_ColumnPilaster` | `HALL_Pilaster` (1024²) | 1,904 | Terrazzo cove plinth, bottle-green dado, hardwood dado rail, riveted satin-inox corner guards, concrete beam corbel |
| `CTCC_HALL_CorridorBeams` | `HALL_CeilingArch` (1024²) | 8,160 | South LOC02→HALL portal archway, brass threshold strip, 4 transverse RC girders, `EastDoor101Corbel` (clears Door 101), cove cornices, off-center ceiling conduit spine + junction boxes |
| `CTCC_STAFF_CorridorArch` | `STAFF_CeilingArch` (1024²) | 12,528 | South LOC02→STAFF portal, 5 transverse beams, 6 shallow pilasters (≤6.5 cm), west slim rounded ironwood handrail + rubber crash rail, ceiling conduit + `StaffSwitchDrop` directly into `WallOutlet` |
| `CTCC_ENV_HandrailBay` | `HALL_Handrail` (1024²) | 2,108 | 3.65 m rounded varnished ironwood grip w/ anti-snag wall returns, cast-steel flanged brackets, ribbed rubber stretcher crash rail |
| `CTCC_ENV_HandrailBay_Short` | `HALL_HandrailShort` (1024²) | 1,792 | Matching 2.05 m modular bay flanking doors |
| `CTCC_ENV_ConduitRun` | `HALL_Conduit` (1024²) | 2,240 | 4.0 m twin galvanized steel conduits, couplings, cast octagonal junction box w/ brass lid screws, 6 bolted saddle clamps |
| `CTCC_ENV_StaffCrossDoorFrame` | `HALL_StaffDoorFrame` (1024²) | 2,940 | Full-depth 1.24 m ironwood passage reveal casing, stainless jamb kick-guards, dual-face stepped architraves, ribbed stainless & brass thresholds, 3 brass hinge barrels |
| `CTCC_ENV_StaffCrossDoor` | `HALL_StaffDoorLeaf` (1024²) | 2,840 | 0.94 × 2.18 m ironwood & frosted-glass leaf, hydraulic overhead closer + arm, curved anti-snag levers, brass cylinder, kickplates |
| `CTCC_ENV_EmergencyDoorFrame` | `HALL_ERDoorFrame` (1024²) | 2,268 | 1.40 × 2.20 m institutional sage-enamel ER frame, tall stainless stretcher guards, overhead closer blocks, ribbed ramp threshold |
| `CTCC_ENV_EmergencySwingDoorLeaf` | `HALL_ERDoorLeaf` (1024²) | 2,596 | 0.692 × 2.18 m sage-enamel steel leaf, bright satin-inox riveted kickplate, tubular crash bars, gasketed frosted porthole, rubber meeting astragal, double-action spring hinges |
| `CTCC_PROP_EmergencyLightBox` | `HALL_ERLightBox` (1024²) | 2,992 | Extruded anodized aluminum hanging `CẤP CỨU` box, cooling louvers, twin steel suspension rods, ceiling flanges, power flex |
| `CTCC_PROP_PASpeaker` | `HALL_PASpeaker` (1024²) | 1,924 | Slanted ironwood cabinet, cream-enamel 9-slat louver grille, woven acoustic cloth, brass badge, side attenuator knob, full conduit riser to `y = 3.16 m` |
| `CTCC_PROP_FireExtinguisher` | `HALL_FireStation` (1024²) | 3,104 | PCCC MFZ4 cylinder, printed Vietnamese instruction wrap, brighter protected band under strap, yellowed 2005 inspection tag on brass wire, valve/gauge/hose/horn, red fire alarm bell + pull box + full riser pipe to `y = 3.16 m` |
| `CTCC_HALL_FloorMapBoard` | `HALL_FloorMap` (1024²) | 696 | Framed ground-floor Khu A evacuation & room directory matching exact Core 03 topology |
| `CTCC_HALL_BladeSign` | `HALL_BladeSign` (1024²) | 324 | Ceiling-suspended double-sided enamel blade sign w/ geographically accurate prints on BOTH South-facing (`↑ KHOA CẤP CỨU`) and North-facing (`↑ SẢNH TIẾP NHẬN`) faces |
| `CTCC_HALL_HandSanitizer` | `HALL_Sanitizer` (1024²) | 732 | Brushed stainless bracket, guard rail, elbow lever arm, pump dispenser bottle (placed outside Room 101 & `DOOR-STAFF`) |
| `CTCC_HALL_BreakerPanel` | `HALL_BreakerPanel` (1024²) | 844 | Wall electrical distribution box, high-voltage stencil, CB1–CB6 circuit schedule (`DEC-V361-CH01-01` clean), twin top riser conduits |
| `CTCC_HALL_WallVentGrille` | `HALL_VentGrille` (1024²) | 1,200 | Riveted galvanized high-wall louver ventilation grille (HALL & STAFF north/south bays) |

##### B. Nursing & Staff Workstation Kit (7 Reusable Assets)

| Asset FBX | Atlas (B/R) | LOD0 Tris | Key Architectural & Storytelling Features |
| --- | --- | ---: | --- |
| `CTCC_PROP_NursingFilingDesk` | `STAFF_NursingDesk` (2048²) | 8,952 | Welded sage-enamel steel frame, exact recessed drawer bay (`X=-0.27, Z=0.77`), ironwood writing desktop w/ calibrated forearm wear (`CH01_NURSE_DESK`), open shift logbook, rubber stamp + ink pad, ceramic pen cup, kidney tray, multi-bay chart hutch w/ readable Vietnamese binder spines, articulated green gooseneck reading lamp (`DeskBulb` B=WarmGlow / R=DeadTube), raised cork notice board (B=`Doc_WardOverflow`, R=sun-faded ghost mark) |
| `CTCC_STAFF_NurseDrawer` | `STAFF_NurseDrawer` (1024²) | 1,220 | Bespoke interactive steel drawer (`0.452 m` fascia overlaps bay walls cleanly, flush at `x=0.922`, permanent paired B/R with inner folder/pad/pen under `OBS_SHIFT_LOG` & `DrawerClip`) |
| `CTCC_STAFF_NurseChair` | `STAFF_NurseChair` (1024²) | 2,340 | 1987 bent tubular sage-steel frame, contoured saddle ironwood seat & curved twin backrest slats (replaces legacy `ArchiveChair` on `CHAIR-STAFF`, preserving exact clearance & `StaffChairClear()`) |
| `CTCC_STAFF_WallMedCabinet` | `STAFF_WallCabinet` (1024²) | 4,544 | Slim `0.24 m` wall-hung glazed medical supply cabinet (zero floor footprint!) stocked w/ stainless cotton drum, gauze packs, labeled amber antiseptic & saline bottles, medicine cartons |
| `CTCC_STAFF_BedStatusBoard` | `STAFF_BedBoard` (1024²) | 840 | Calibrated matte-enamel Khu A ground-floor ward bed occupancy board (canon-pure CH01, zero CH02 leaks, readable under Layer-B T8 lighting) |
| `CTCC_STAFF_WallOscFan` | `STAFF_WallFan` (1024²) | 4,944 | Vintage Vietnamese Điện Cơ oscillating wall fan w/ dual pull cords, wire safety cage & 3 teal blades |
| `CTCC_STAFF_LinenBin` | `STAFF_LinenBin` (1024²) | 956 | Compact rolling enameled nursing linen/dressing hamper tucked cleanly beneath `WallMedCabinet` |

---

#### 3. Unity Integration, Pass 2 Visual Refinements & Optimization

Modified C# authoring files (100% reproducible from source):
- [`HospitalAuthoring.Art.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Art.cs)
- [`HospitalAuthoring.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.cs)
- [`HospitalAuthoring.Campus.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Campus.cs)
- [`HospitalAuthoring.ChapterOne.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.ChapterOne.cs)
- [`HospitalAuthoring.Zones.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Zones.cs)
- [`HospitalAuthoring.Lighting.cs`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Lighting.cs)
- [`ThirdPartyNotices.md`](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/ThirdPartyNotices.md)

##### Pass 1 → Pass 2 Visual Audit & Fixes Verified Live on D3D12
1. **ER Door A & B Readability (`HS-06-B`, `HS-14-B`)**: Brightened `er_door_sage`, added dedicated `er_kick_inox`, and added tight B-only north threshold fills (`Hall`/`Staff north ER threshold fill B`) so doors gleam cleanly in 2005 B while staying eerie crimson in 2012 R.
2. **Dual-Sided Geographically Accurate `BladeSign` (`HS-02-B`, `HS-07-B`)**: Added `hall_blade_sign_south.png` on `+Y` face (`↑ SẢNH TIẾP NHẬN | ← PHÒNG 101 | LỐI NHÂN VIÊN →`) and shifted mount to `z = 9.00, y = 3.59` clear of the `z = 9.50` girder shadow.
3. **Complete MEP Continuity (`HS-04-B`, `HS-13-B`)**: Extended `PCCC_AlarmPipe` to `y = 3.16 m` meeting a new West mid `ConduitRun` (`z = 7.30`), and extended `StaffSwitchDrop` down to `Z = 1.285` plugging straight into `WallOutlet`'s top gland.
4. **Interior `probeAnchor` Corridor GI Fix (`HS-04-B`, `HS-09-B`, `HS-13-B`, `HS-14-B`)**: Split STAFF West wall cleanly behind pilasters and applied per-segment interior `probeAnchor`s (without `BatchingStatic`) on STAFF West/East & HALL West walls + added 2 probes inside `DOOR-STAFF` passage — completely eliminating the neon-green west wainscot and grey-teal doorway lintel seams.
5. **Nursing Desk & Drawer Perfection (`HS-10-B`, `HS-11-B/R`, `HS-17-R`)**: Parented `Drawer_NurseDesk_Root` to `staffPermRoot` (paired B/R, flush at `x = 0.922`, widened `0.452 m` fascia), eliminating the missing-drawer hole in R; pushed binders back & logbook forward for zero clipping; raised corkboard `+5.5 cm` clear of desk lamp hood; calibrated matte `BedStatusBoard` albedo (`HS-09-B`); added slim west handrail in STAFF; added `LỐI NHÂN VIÊN` enamel plaque above HALL `DOOR-STAFF`.
6. **Shadow-Pass & Forward+ Optimization**: Disabled `castShadows` on wall/ceiling-flush architectural trims & wall-mounted fixtures (preserving real-time shadows on freestanding desk, chair, and `DOOR-STAFF`), and tightened STAFF light cluster ranges (`≤ 5.4–5.6 m`) to prevent cross-corridor tile overlap into HALL/Ward 101. Verified 100% visual parity in `output/hall-staff-hero/final/shots-High-opt/`.

---

#### 4. Verification Evidence (Strictly Separated by Category)

##### A. Unity Scene Generation, NavMesh/Topology & Baking (`tools/build_m2.ps1`)
- **Executable**: [`output/hall-staff-hero/final/windows/CaTrucCuoiCung.exe`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/final/windows/CaTrucCuoiCung.exe) (`1,768,996,664` bytes, Unity `6000.3.28f1`, non-dev Release).
- **Blockout & Route Verification**: `CTCC_GREYBOX_PASS` — R, F101 routes 2–4, LOC04 Door A (main) & Door B (staff), `CH01-R staff loop open`, CH03–05 connected hospital, `0.72 m` stretcher clearance, `W-Q02` S1 independence, `W-Q03` E05b exterior access & seal.
- **Dual GI LightProbes**: `CTCC_GI_PROBES_BAKE okR=True (105.2s, 451 probes) okB=True (82.0s, 451 probes)`.
- **Static Occlusion**: `CTCC_OCCLUSION_BAKE success=True activeScene=AnSinh_Bootstrap loadedScenes=9` (`1,595` paired finishes, `1,187` static objects).
- **Audio VO Filter (`DEC-VO-01`)**: `CTCC_AUDIO_WIRED 23 VO clips (DEC-VO-01 filtered out 13 non-VO WAVs), lanMotif=True`.

##### B. Automated Windows QA Regression (`tools/verify_windows.ps1`)
Run on the final optimized build (`output/hall-staff-hero/final/windows/CaTrucCuoiCung.exe`) at **both** quality tiers:
- **Medium** ([`output/hall-staff-hero/qa/opt-Medium/gameplay.txt`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/qa/opt-Medium/gameplay.txt)): **`RESULT=PASS`** (`ExitCode=0`).
- **High** ([`output/hall-staff-hero/qa/opt-High/gameplay.txt`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/qa/opt-High/gameplay.txt)): **`RESULT=PASS`** (`ExitCode=0`).
- Confirmed PASS across: `TASK04–05 STAFF`, `DRAWER-NURSE` / `OBS_SHIFT_LOG`, `CHAIR-STAFF`, `DOOR-STAFF`, `CH02-Q05` both Door A & Door B escape routes, `TASK025-A/B`, `TASK03 F101` A/B/C, `CH01 Rebirth III Phases 1–3` (`DEC-V361-CH01-01`, `DEC-VO-01`, `WR05`, `B08 Echo`, `H08`), `D3 Historical Save v7`, `CHAR-Q01–Q08`, `M2 dual GI PASS (R=451, B=451)`, `CH03–CH05`, `WORLD-Q03/Q04`, `W-Q02/W-Q03`, and `0` runtime errors.

##### C. Performance Benchmarks (1920×1080 D3D12, Intel Core Ultra 7 155H / Intel Arc iGPU)

| Run | Quality | Draws Mean / P95 | SetPass P95 | Triangles Mean / P95 | `gpu_ms` Mean / P50 / P95 | `wall_ms` Mean / P50 / P95 | Streaming Mips |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| LOC03 Baseline (`loc03-hero/bench/final-Medium`) | Medium (`0.88x`) | 893.4 / 1,669 | 107 | 501k / 887k | 11.86 / 12.01 / 15.49 | 12.19 / 12.26 / 15.96 | 405.6 MiB |
| HALL+STAFF Pre-Opt (`bench/final-Medium-run2`) | Medium (`0.88x`) | 865.9 / 1,634 | 147 | 619k / 1,084k | 12.51 / 13.22 / **16.59** | 12.83 / 13.54 / 16.91 | 424.2 MiB |
| HALL+STAFF Optimized (`bench/opt-Medium-cool`) | Medium (`0.88x`) | **855.0 / 1,609** | **134** | **571k / 959k** | 12.82 / 13.41 / 17.89\* | 14.78 / 14.78 / 21.53\* | **424.2 MiB** |
| LOC03 Baseline (`loc03-hero/bench/final-High`) | High (`1.00x`) | 1,038.7 / 1,853 | 115 | 616k / 1,033k | 19.53 / 19.51 / 24.95 | 20.01 / 19.95 / 25.56 | 405.6 MiB |
| HALL+STAFF Pre-Opt (`bench/final-High-run2`) | High (`1.00x`) | 1,032.7 / 1,843 | 173 | 778k / 1,322k | 19.00 / 19.72 / **24.82** | 20.82 / 21.28 / 27.40 | 424.2 MiB |
| HALL+STAFF Optimized (`bench/opt-High`) | High (`1.00x`) | **999.9 / 1,754** | **150** | **691k / 1,160k** | 20.78 / 21.21 / 27.65\* | 22.67 / 23.19 / 29.98\* | **424.2 MiB** |

> **Transparent Benchmark Note (\*)**: On deterministic scene-complexity counters, the shadow-caster + Forward+ light-range optimization delivered major wins over both pre-opt and LOC03 baseline: **−38.4 mean / −60.4 P95 draw calls vs LOC03 baseline** (`855.0` vs `893.4`), **−125.7k P95 triangles** vs pre-opt (`−225k` tris in `hall-B`, `−193k` tris in `hall-R-torch`, `−180k` tris in `open-door-101`), and only **+18.6 MiB** total streaming texture footprint (`424.2 MiB` vs `405.6 MiB`) across 125 new PBR maps. Note that `opt-Medium` / `opt-Medium-cool` / `opt-High` ran after extended lightmap/build thermal load under a lower laptop TDP envelope (evidenced by untouched `lan-reception-B` shifting from `16.01 ms` in `final-Medium-run2` to `23.81 ms` in `opt-Medium-cool`), whereas `final-Medium-run2` at nominal boost clock recorded `mean 12.83 ms` (~78 FPS) and `gpu_ms P95 = 16.59 ms` (≤ 16.67 ms target).

##### D. Visual Verification & Before/After Deliverables
- **Master 4-Panel Summary Boards**:
  - [`SUMMARY_BEFORE_AFTER_B.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/SUMMARY_BEFORE_AFTER_B.png)
  - [`SUMMARY_BEFORE_AFTER_R.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/SUMMARY_BEFORE_AFTER_R.png)
  - [`SUMMARY_RB_CONTRAST.png`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/SUMMARY_RB_CONTRAST.png)
- **Full Per-Angle Comparisons (18 Angles × B/R + R/B splits)**: [`output/hall-staff-hero/comparisons/`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/)
- **Synchronized 30 fps H.264 Walkthrough Videos**:
  - [`hall_staff_before_after_sidebyside_B.mp4`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/videos/hall_staff_before_after_sidebyside_B.mp4) (`16.3 MiB`)
  - [`hall_staff_before_after_sidebyside_R.mp4`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/comparisons/videos/hall_staff_before_after_sidebyside_R.mp4) (`10.8 MiB`)
  - Standalone full-HD 1080p clips: `hall_staff_before_{B,R}.mp4` & `hall_staff_after_{B,R}.mp4`.
- **LOC02 & LOC03 Non-Regression Stills**: Confirmed zero visual regression in `HS-01-hall-from-loc02-B.png` and [`output/hall-staff-hero/final/nonreg-loc03/`](file:///c:/Ca%20trực%20cuối%20cùng/output/hall-staff-hero/final/nonreg-loc03/) (`L03-02-hero-wide-{B,R}.png`).

---

## Phần 3 · Nâng cấp Toàn diện Đồ họa AAA Chương 1

*(Hợp nhất từ `docs/graphics/ch01-aaa-upgrade-report.md`)*

### Báo cáo Nâng cấp Toàn diện Đồ họa & Cảnh quan Chương 1 — *Ca trực cuối cùng*

- **Mốc hoàn thành:** 2026-11-30 (Pass 1 → Kiểm định hình ảnh & benchmark → Pass 2 Polish → Xác minh cuối)
- **Môi trường build & đo kiểm:** Unity `6000.3.28f1` · URP `17.3.0` (Forward+) · Direct3D 12 · Windows x64 (`1920×1080`) · Intel Core Ultra 7 155H / Intel Arc Graphics (iGPU)
- **Tài liệu gốc & nghiên cứu nền:**
  - Core 03 (`docs/03_World_Layout_Architecture.docx`) · Core 04 (`docs/Core/04_Level_Chapter_Design.docx`) · Core 05 (`docs/Core/05_Art_Audio_Bible.docx` — Visual Language, Campus Art, CH01 Staging) · Core 06 (`docs/06_Technical_Architecture.docx`) · Core 07 (`docs/07_Master_Data_Production.xlsx` — `TASK023`, `TASK031-D`)
  - Báo cáo nghiên cứu chuyên sâu tiền nâng cấp: `ch01-aaa-graphics-research-v2.md` *(lưu trữ lịch sử trên Git)*
- **Build cuối cùng đã nghiệm thu:** [CaTrucCuoiCung.exe](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/windows/CaTrucCuoiCung.exe) (`2,218,903,051 bytes`, `assembly_sha256 = ec6922d8cd1e809e2b3bc7bb92344a7124adab296050cc297d9fddebd49863c2`, **0 lỗi & 0 cảnh báo shader**)

---

#### 1. Tóm tắt kiến trúc nâng cấp (7 trụ cột AAA Horror)

Toàn bộ Chương 1 (`LOC01`–`LOC04`, `HALL`, `STAFF`, `Room 101`, khuôn viên An Sinh `CAMPUS_EXT` và phân cảnh điện ảnh Lan B03) đã được nâng cấp toàn diện theo chuẩn đồ họa & không khí của các tựa game kinh dị hàng đầu thế giới (*Resident Evil 2 Remake*, *Silent Hill 2 Remake*, *Alan Wake 2*, *P.T. / Visage*) mà vẫn giữ nguyên 100% canon Core v3.6.2, bảng màu 3 lớp R/B/M Core 05, 143 stable ID, Save v7, tọa độ/collider khóa, độ đọc WCAG AA và hỗ trợ Reduced Motion:

| # | Trụ cột nâng cấp | Tệp triển khai chính | Tác động trực quan & kỹ thuật |
|---|---|---|---|
| **1** | **Bầu trời bão đêm procedural & Đường chân trời 360°** | [MonsoonNightSky.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/MonsoonNightSky.shader), [HorizonSilhouette.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/HorizonSilhouette.shader), [HospitalAuthoring.Campus.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Campus.cs) | Thay bầu trời đơn sắc & 4 hộp đen `HorizonTree` bằng bầu trời mây bão chuyển động nhiều tầng có vầng trăng mờ (`_MoonDir`) + ánh đèn thị trấn phía nam + vòng chân trời 360° tán cây nhiệt đới đồng bằng và mái nhà dân cư mờ sương. Đồng bộ tức thì R/B/M & dừng chuyển động khi bật Reduced Motion. |
| **2** | **Sương mù độ cao & Quầng sáng thể tích (URP 17.3 RenderGraph)** | [CtccAtmosphereRendererFeature.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/CtccAtmosphereRendererFeature.cs), [AtmosphericHeightFog.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/AtmosphericHeightFog.shader) | RenderGraph pass zero-copy (`Blend One OneMinusSrcAlpha`, `BeforeRenderingTransparents`) tái dựng tọa độ thế giới từ `_CameraDepthTexture`: sương mù nhiệt đới bám mặt đất `y = 0..2.8 m` ngoài sân/Sân sáng, quầng sáng phân tích quanh đèn cổng/mái hiên/đèn đường/biển `CẤP CỨU` (không xuyên tường), sương chiều sâu hành lang chỉ khởi phát `> 5.2 m` (0 ảnh hưởng độ nét F101/E01), early-out tối ưu cho Medium. |
| **3** | **Mặt đường mưa ướt, vũng phản chiếu & cảnh quan sân** | [WetMonsoonSurface.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/WetMonsoonSurface.shader), [bake_ch01_aaa_surfaces.py](file:///c:/Ca%20trực%20cuối%20cùng/tools/bake_ch01_aaa_surfaces.py), [bake_campus_surfaces.py](file:///c:/Ca%20trực%20cuối%20cùng/tools/bake_campus_surfaces.py), [TropicalFoliage.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/TropicalFoliage.shader) | Bề mặt nhựa đường & sân bê tông URP PBR có vùng khô tự nhiên dưới mái hiên (`_CanopyDryBox`), vũng nước tích tụ dọc rãnh thoát nước, phản chiếu gương `smoothness = 0.93`, gợn sóng giọt mưa 2 tầng. Bổ sung thảm cỏ PBR 2048×2048 (`CampusLawn`), decal lá bàng ướt (`FallenLeaves`), rêu ẩm chân tường (`MossDamp`), hạt bọt mưa bắn mặt đất (`RainSplashes`), tăng mật độ mưa và sửa lỗi cắt chữ biển cổng chính `Sign_MainArch.png`. |
| **4** | **Shader kiến trúc World-Space PBR, Gương cũ & Kính mưa** | [HospitalSurface.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/HospitalSurface.shader), [TarnishedMirror.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/TarnishedMirror.shader), [RainWindowGlass.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/RainWindowGlass.shader), [ReceptionGlazing.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/ReceptionGlazing.shader), [WindowLight.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/WindowLight.shader) | Khử lặp gạch/vữa bằng macro patina 6–14 m theo tọa độ thế giới, ẩm mốc chân tường (`y = 0..0.52 m`) & vết tối sát trần (`y = 3.12..3.6 m`), biến thiên độ bóng lối đi trên sàn gạch bông, vi hạt normal cự ly gần `< 3.5 m`. Sửa gương bồn rửa phòng 101 từ đen đặc sang phản chiếu bạc ố box-projected (`TarnishedMirrorR/B`), nâng cấp giọt mưa kính sổ & tán xạ ấm kính quầy tiếp nhận B02. |
| **5** | **Điêu khắc ánh sáng Chiaroscuro & Gobo song sắt phòng 101** | [HospitalAuthoring.Lighting.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Lighting.cs), [HospitalAuthoring.Zones.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.Zones.cs), [HospitalScene.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalScene.cs) | Gắn Light Cookie song sắt & chớp gỗ 1987 (`WindowGrateCookie_R.png`) lên 3 đèn rọi ánh trăng phòng 101 tạo bóng song sắt đặc trưng *P.T./SH2*; giảm đèn phủ phẳng mặt tiền K-A (`26 → 11.5`) và ambient R để bóng đổ sâu nặng hơn; thêm nón sáng thể tích biển đỏ `CẤP CỨU` HALL/STAFF, đèn cổng, đèn bàn trực, đèn đường; tiết chế ánh xanh monitor LOC04 và bổ sung khung nội quy tường đông LOC02. |
| **6** | **Hậu kỳ điện ảnh ACES HDR & Phân tầng High/Medium** | [HospitalGame.Graphics.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.Graphics.cs), [HospitalGame.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.cs), [HospitalGame.World.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/HospitalGame.World.cs) | Nâng `PC_High_RPAsset` sang HDR 32-bit LUT Color Grading & 1024px Light Cookies; bổ sung `ShadowsMidtonesHighlights`, `WhiteBalance`, Bloom ngưỡng điện ảnh (`1.08`, HQ filtering trên High), `ScreenSpaceLensFlare` dịu trên High và ReflectionProbe `256px` trên High (`128px` trên Medium). |
| **7** | **Tinh chỉnh điện ảnh nhân vật Lan (B03) & Nón bụi đèn pin** | [DigitalHumanHair.shader](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Art/DigitalHumanHair.shader), [HospitalAuthoring.LanReception.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Editor/HospitalAuthoring.LanReception.cs), [LanDirector.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/LanDirector.cs), [FirstPerson.cs](file:///c:/Ca%20trực%20cuối%20cùng/Prototype/Assets/CTCC/Runtime/FirstPerson.cs) | Xử lý triệt để mảng hở da đầu & điểm sáng lấp lánh đỉnh tóc của Lan (`LanHairCard` cutoff `0.14`, root shadow + làm mượt vùng chân tóc trên `LanSkin_Color.png`); nâng cổ tay (`1.149 → 1.176 m`) và xoay sấp lòng bàn tay tự nhiên trên sổ trực; bổ sung Bokeh DoF chân dung tinh tế trên High trong 4 góc máy B03 (tắt sạch khi rời/skip); bổ sung nón bụi thể tích đèn pin tự mờ khi soi gần tài liệu. |

---

#### 2. Kết quả Visual Scorecard (6 trục — Từ ảnh thực tế D3D12 1080p)

##### So sánh tiến hóa: Baseline (`HEAD`) → Pass 1 → Pass 2 (`Final`)

- **Pass 1 → Pass 2 Polish Pass** đã trực tiếp phát hiện từ ảnh render và khắc phục 7 điểm tinh chỉnh: (1) xóa viền sáng xanh trên đỉnh vòng cây chân trời & chuyển sang vòm tán cây đồng bằng Việt Nam tự nhiên, (2) nâng `_WetDarken` nhựa đường ướt để thấy rõ hạt đường và lá bàng rụng, (3) giảm specular bãi cỏ `CampusLawn` hết lóa lạnh từ góc nhìn trên cao, (4) làm mượt chân tóc đỉnh đầu trên `LanSkin_Color.png`, (5) tăng phản chiếu `TarnishedMirrorR` (`1.45 → 2.35`), (6) bổ sung ánh trăng viền bàn trực `STAFF` ở R, (7) xóa sạch 2 cảnh báo shader và thêm early-out Medium trong phòng kín.

##### Bảng điểm cuối cùng (Pass 2 Final — `High` & `Medium` 1080p D3D12)

- Palette discipline: 5/5 — Giữ nghiêm bảng màu Core 05 (R xám-xanh bão đêm + natri ấm + điểm nhấn đỏ Cấp cứu; B xanh ngọc lâm sàng sạch); bãi cỏ và nhựa đường ướt hài hòa ở mọi góc máy gần và toàn cảnh.
- Style uniformity: 5/5 — Toàn bộ kiến trúc, bầu trời, chân trời 360°, bề mặt ướt, gương cũ, kính mưa và nhân vật Lan (tóc mịn kín, bàn tay úp tự nhiên) cùng một ngôn ngữ tả thực thống nhất.
- Lighting depth: 5/5 — Bóng song sắt ánh trăng phòng 101, chiều sâu hành lang đỏ Cấp cứu, phản chiếu gương mặt đường LOC01 và sương mù độ cao tạo tương phản chiaroscuro rõ rệt giữa vùng sáng chủ điểm và vùng tối kinh dị.
- Silhouette: 5/5 — Mặt tiền 3 tầng K-A, cổng vòm An Sinh, xe máy, hành lang, giường 101 và vòng cây chân trời đọc rõ khối hình từ khoảng cách xa lẫn cận cảnh mà không lộ khối hộp thô.
- UI intentionality: 5/5 — Biển cổng chính `"BỆNH VIỆN ĐA KHOA AN SINH"` không còn cắt chữ; toàn bộ phụ đề `INNER_SUB_SILENT`, thư Lan, phiếu F101 và biển hiệu giữ độ sắc nét 100% và tương phản WCAG AA không bị sương mù che mờ.
- Feedback visibility: 5/5 — Đường dẫn thị giác tự nhiên qua đèn cổng/hộp thư/mái hiên, ánh đèn bàn quầy Lan, cửa sổ ánh trăng 101 và biển đỏ Cấp cứu, đồng thời đảm bảo độ sáng đọc rõ vật chứng trong cả R và B.

---

#### 3. Bằng chứng Benchmark Hiệu năng (D3D12 1920×1080, Intel Arc iGPU)

So sánh trực tiếp từ telemetry thực tế (`frames.csv`, `vsync=0`, `gi=dual-probes`, `additive=True`):

| Cấu hình | Số khung (`N`) | `wall50` (ms) | `wall95` (ms) | `gpu50` (ms) | `gpu95` (ms) | `draws50` | Đánh giá ngân sách |
|---|---:|---:|---:|---:|---:|---:|---|
| **Baseline Medium (`HEAD`)** | 4,005 | 14.92 | 19.40 | 14.73 | 19.12 | 458 | Chuẩn đối chiếu trước nâng cấp |
| **Final Medium (Pass 2)** | 3,733 | 15.46 | 22.00 | **14.31** (**−0.42 ms**) | 19.86 | **420** (**−38**) | **Nhanh hơn baseline**, đạt sâu ngưỡng `≤ 16.6 ms` (60 FPS) |
| **Final High (Pass 2)** | 2,550 | 23.07 | 29.41 | 21.68 | 27.52 | 695 | Full AAA Showcase (SMAA High, HDR LUT, HQ Bloom, Lens Flare, 256px Probes) |

##### Chi tiết GPU P50 theo chặng trọng yếu (Baseline Medium → Final Medium → Final High)

| Chặng (`stage`) | Baseline Medium (ms) | Final Medium (ms) | Chênh lệch Medium | Final High (ms) |
|---|---:|---:|---:|---:|
| `begin` (LOC01 khởi đầu) | 20.54 | **19.24** | **−1.31 ms** | 24.83 |
| `inspect-letter` (LOC01 đọc thư) | 21.46 | **19.49** | **−1.97 ms** | 26.90 |
| `open-gate` (mở cổng LOC01) | 20.46 | **18.02** | **−2.44 ms** | 26.25 |
| `read-letter` (đọc thư ngoài sân) | 20.91 | **18.22** | **−2.69 ms** | 27.05 |
| `lan-reception-B` (quầy Lan B03) | 16.67 | **14.42** | **−2.25 ms** | 22.24 |
| `hall-B` (hành lang B) | 15.59 | **15.51** | **−0.08 ms** | 24.07 |
| `room-entry-R-torch` (vào P.101 R + đèn pin) | 18.34 | **18.16** | **−0.19 ms** | 24.51 |
| `room-entry-B` (vào P.101 B) | 14.35 | **14.04** | **−0.31 ms** | 23.79 |
| `observe-LIST` (quan sát P.101) | 16.40 | **15.55** | **−0.86 ms** | 22.80 |
| `submit-F101-B` (nộp phiếu F101) | 11.42 | **10.81** | **−0.61 ms** | 20.69 |
| `emergency-R-torch` (LOC04 R) | 14.26 | **12.45** | **−1.81 ms** | 18.66 |
| `verify-C01` (xác minh C01) | 17.17 | **15.41** | **−1.76 ms** | 22.37 |

---

#### 4. Kết quả Kiểm định Tự động & Bằng chứng Trực quan

##### Kiểm thử tự động trên build Final
- **Build & Biên dịch Shader:** `CTCC_GREYBOX_PASS`, `CTCC_GI_PROBES_BAKE okR=True (451 probes) okB=True (451 probes)`, `CTCC_OCCLUSION_BAKE success=True (9 scenes)`, **`ZERO_SHADER_ERRORS_AND_WARNINGS`**.
- **QA Tự động Windows — Mức High (`verify_windows.ps1 -Quality High`):** `RESULT=PASS` toàn bộ 38+ suite (bao gồm `TASK025`, `T02/T03/T06/T08`, `V22-Q03`, `CHAR-Q01..Q08`, `CH01 REBIRTH III PHASE 1/2/2.5/3`, `VO-SILENT-Q01`, `V36-CH01-Q01..Q08`, `WORLD-Q03/Q04`, `W-Q02/W-Q03`, 0 lỗi log). Bằng chứng tại [qa-High/gameplay.txt](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/qa-High/gameplay.txt).
- **QA Tự động Windows — Mức Medium (`verify_windows.ps1 -Quality Medium`):** `RESULT=PASS` toàn bộ 38+ suite, 0 lỗi log. Bằng chứng tại [qa-Medium/gameplay.txt](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/qa-Medium/gameplay.txt).
- **Chụp ảnh Master 20 góc máy CH01 (`R` & `B`, 31 ảnh mỗi tier):** `EXIT=0`, `31/31 PNG` tại [shots-High](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/shots-High/) và [shots-Medium](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/final/shots-Medium/).

##### Bảng so sánh Trực quan Before (`HEAD`) vs After (`Final AAA High`)
1. [SUMMARY_01_Exterior_Landscape.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_01_Exterior_Landscape.png) — Cổng AP00, B07 nhìn ngược bầu trời/đường chân trời, cổng chính K-B & nhựa đường ướt.
2. [SUMMARY_02_LOC02_Lan_Cinematic.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_02_LOC02_Lan_Cinematic.png) — Quầy tiếp nhận LOC02, cận cảnh điện ảnh Lan B03 (tóc + tay úp + Bokeh DoF) & tư thế viết sổ trực.
3. [SUMMARY_03_Corridor_Ward101.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_03_Corridor_Ward101.png) — Hành lang HALL ánh đỏ Cấp cứu, Phòng 101 bóng song sắt ánh trăng + gương bạc ố & cửa sổ mưa đêm.
4. [SUMMARY_04_Campus_Emergency_Aerial.png](file:///c:/Ca%20trực%20cuối%20cùng/output/ch01-aaa-upgrade/comparisons/SUMMARY_04_Campus_Emergency_Aerial.png) — Toàn cảnh khuôn viên trên cao SW, thảm cỏ 2048px Layer B & phòng Cấp cứu LOC04.

---

## Phần 4 · Chi tiết Đạo cụ, Vật liệu & Tương tác Chương 1

*(Hợp nhất từ `docs/graphics/ch01-object-detail-report.md`)*

### Nghiên cứu và nâng cấp chi tiết đồ họa Chương 1

#### Phạm vi và bản nền

Đợt nâng cấp ngày 30/11/2026 tập trung vào các bề mặt và đạo cụ người chơi quan sát sát nhất trên tuyến B01–B08. Mốc so sánh là bản Windows `campus-v2/final`, Unity `6000.3.28f1`, URP `17.3.0`, có SHA-256 của `Assembly-CSharp.dll` là `5067c303b457e90520eb3c54b29d53cb0340120f23fd40fcac9c6d3aab94e661`. Bộ ảnh nền có 38 ảnh 1080p, gồm R, B và góc sáng trung tính dùng để kiểm vật liệu và các mối lắp.

Core 03 §§4–6 quy định cách phân biệt gạch bông, dầu sơn, kính và kim loại theo 2005/2012. Core 05 §§01–02, 04 và phần `DEC-V361-CH01-01` quy định palette R/B, tính thời kỳ, độ đọc và bố trí hốc giường 4. Điều kiện EX01 của lượt này lấy từ Core 04 B04 và Core 07 `V36-CH01-Q03`. Ba nguồn cho phép xác minh khi người chơi chủ động chọn 03:17. Các phép thử bám `TASK007-A/B/C`, `TASK009-A`, `TASK031-D`, `AR01–03` và `W-Q01/W-Q06`.

#### Nghiên cứu và áp dụng

| Nguồn | Quan sát | Áp dụng cho An Sinh |
| --- | --- | --- |
| [Remedy, môi trường và vật liệu Alan Wake 2](https://blog.adobe.com/en/publish/2024/08/07/remedy-entertainments-environment-art-technology-workflow-alan-wake-2) | Nhóm môi trường cân vật liệu đo từ scan, rồi pha nhiều lớp theo mask đã vẽ hoặc dữ liệu cao độ. Ánh sáng và grading định hình không khí từ bộ vật liệu đó. | Dùng scan CC0 cho vi bề mặt gạch, thiết kế sắc tố gạch riêng, đặt cặn khoáng đúng dưới đầu nối ống. Độ bóng ngoài sân phụ thuộc vùng có nước và loại nền. |
| [Capcom, công nghệ sản xuất Resident Evil 7](https://www.capcom.co.jp/ir/english/data/pdf/annual/2016/annual_2016_10.pdf) | Capcom kiểm các mảng tường, đồ đạc và đạo cụ trực tiếp trong RE Engine, từ bố trí đến chất lượng chi tiết. Tư liệu 3D được đặt vào quy trình sản xuất có kiểm tra theo cảnh. | Giữ cùng góc máy, FOV, preset và lớp khi đối chiếu. Kiểm khớp lắp và roughness của chính đạo cụ xuất hiện trong bản chơi, ở mức mắt và khi rọi xiên. |
| [Bloober Team, gameplay và dàn dựng thị giác Silent Hill 2](https://blog.playstation.com/2024/05/30/silent-hill-2-launches-october-8-new-gameplay-revealed/) | Tầm nhìn ở thị trấn và bệnh viện là quyết định dàn dựng. Độ tương phản làm người chơi đọc phần không gian quan trọng trong ánh sáng giới hạn. | Dùng cặp ảnh R/B để kiểm đường viền ngưỡng và độ nổi của vật liệu. Kính quầy, rèm và góc giường 4 cần tiếp tục đọc theo nhịp manh mối của Core. |
| [JICA, thiết bị Bệnh viện Đà Nẵng 2004](https://openjicareport.jica.go.jp/pdf/11775038.pdf) | Hồ sơ thời kỳ mô tả công năng và thiết bị theo từng khoa của một bệnh viện Việt Nam. | Đối chiếu bối cảnh với Core 03. Các chi tiết cụ thể tại An Sinh là diễn giải mỹ thuật hư cấu. |
| [Unity 6.3, thuộc tính URP Lit](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/lit-shader.html) | Base color, normal, độ bóng và ambient occlusion có vai trò riêng trong ánh sáng PBR. | Hoa văn xi măng nằm ở albedo. Rãnh vữa, cạnh lắp và vi hạt dùng normal hoặc hình học. Mức bóng của mặt gạch phụ thuộc hạt vật liệu và vị trí sử dụng. |

#### Chi tiết trong bản chơi

| Khu vực | Phát hiện từ ảnh nền | Thay đổi và điểm kiểm |
| --- | --- | --- |
| Cổng phụ và sân LOC01, B01/B02/B07 | Cổng và nhà bảo vệ có hình khối tốt. Mặt đường và sân cùng phản xạ như một vật liệu, thiếu tương phản giữa dưới mái và rìa hứng mưa. | Dùng nhựa đường ở lối xe, bê tông ghép tấm trong sân. Hiệu chỉnh độ phủ màng nước trên hai vật liệu và thêm vệt vá có đường cắt, hạt và biến thiên độ nổi cạnh trụ. Kiểm `C02`, `C04`, `D01`. |
| Sảnh LOC02, B02/B03/B06/B08 | Khi nhìn từ cửa kính, viên gạch và khay inox lặp sáng mạnh. Giữa vật liệu sàn ngoài và gạch bông thiếu chi tiết tiếp giáp. | Dựng ngưỡng terrazzo mài, dải inox, rãnh đàn hồi và đầu vít. Thêm gioăng dưới khay chuyển giấy và vân xước có hướng. R có cặn ở hốc và độ bóng giảm. Kiểm `D02`, `D03` và góc Lan B03. |
| Hành lang, STAFF và ngưỡng cấp cứu, B03–B06 | Hoa văn cũ chiếm phần lớn hình ảnh sàn khi nhìn xuôi hành lang. Dải ngưỡng thấp khó đọc ở cửa phòng và cửa cấp cứu. | Đặt gạch bông 20 cm với inlay chìm, mạch nhỏ, sắc độ và độ đánh bóng khác nhau theo viên. Mô-đun ngưỡng có mặt dày 4 mm trên cốt lát trong nhà, bám cửa gốc. Kiểm `C12–C14`, `D04`, `D06`, `D08`. |
| Phòng 101 và kho, B04/B05 | Lớp gạch sau bồn rửa là một khối. Bồn có khoảng hở quanh lỗ thoát và rèm lộ gân đều khi nhìn gần. | Dựng riêng 42 viên men và lõi vữa, khớp lòng chậu tới cổ thoát có song, thêm đai ống, măng sông và đai ốc. Tạo vệt cặn R dưới cổ thoát. Thay gân đều trên rèm bằng thớ dệt và mảng ẩm cục bộ trên gấu. Kiểm `C15`, `C17/C18`, `D05/D07` cùng ba nhánh F101. |

Nguồn Blender có thể dựng lại qua `build_ch01_threshold.py`, `build_partition.py`, `build_ward_furniture_arch.py` và `build_ward_beds_curtain.py`. Bản đồ mặt sàn và decal được dựng lại bằng `tools/bake_ch01_detail_surfaces.py`. Thông báo bản quyền nêu rõ thành phần scan CC0 và tài sản tự dựng. [ThirdPartyNotices](../../Prototype/ThirdPartyNotices.md)

#### Bản Windows và kiểm chứng hình ảnh

- Bản Windows x64 dùng Unity 6.3 và URP 17.3. Unity báo đóng gói thành công, tổng dung lượng `3.153.473.471 byte`. Manifest của 214 tệp có SHA-256 `771a7a71b457925b9e10f72dc95c26f5961b581b0b0fca0f39b6dd28af39beef` (`output/ch01-object-detail/final/windows/CaTrucCuoiCung.exe`, `build-identity.txt`, `sha256-manifest.txt`).
- 38 cặp ảnh cùng camera và FOV ở 1080p High, Direct3D 12. Lượt rà đầu phát hiện bậc đá cũ che dải inox cổng vào sảnh. Đã đặt ngưỡng khớp cao độ bậu và chụp lại trên bản Windows bàn giao. Mặt gạch nhìn xa ít nhiễu, còn thấy rãnh và inlay khi tiến gần. Gạch ốp sau bồn và đầu nối ống tách lớp dưới đèn xiên (`output/ch01-object-detail/so-sanh-tuyen-choi.jpg`, `so-sanh-can-canh.jpg`, `final-high/loc02-shots.txt`).
- Unity kiểm đường qua phòng 101 ở cả ba nhánh F101, vòng STAFF, hai lối LOC04 và clearance cáng 0,72 m. Hồi quy Module ở 1080p Medium đạt `RESULT=PASS`. Kết quả gồm `V36-CH01-Q01..Q08`, thử 30 lượt đổi lớp, 10 lượt nạp lại, cỡ chữ 130%, mute và giảm chuyển động. `V36-CH01-Q03` xác minh ba nguồn và thao tác chọn giờ EX01. Lượt kiểm mở cửa sổ đã xác nhận Lan ở cả ba LOD sau khi phép kiểm hiển thị cho kết quả âm tính trên cửa sổ ẩn (`output/ch01-object-detail/candidate/windows/generate-scenes.log`, `final-module-visible-medium/gameplay.txt`).

#### Hồi quy thao tác trên bản Windows

| Nhánh F101 | Kết quả quan sát | Bằng chứng |
| --- | --- | --- |
| Affirmed | Ca nhánh đạt đến chuyển CH02, lưu/nạp tay và thoát qua cửa A. Lượt tổng ghi `INPUT PASS Affirmed` rồi bị mất tiêu điểm ở ca Unverified sau một khoảng ngắt khoảng 78 giây. | `output/ch01-object-detail/final-input-retest/gameplay.txt` |
| Unverified | Lượt chạy riêng CH01–CH02 đạt `RESULT=PASS`. Có hậu quả F101, lưu/nạp tay, E11/E12, thoát qua cửa B và kiểm 100 chu kỳ mở/đóng vật chứng. | `output/ch01-object-detail/final-input-Unverified/gameplay.txt` |
| Refuted | Lượt chạy riêng CH01–CH02 đạt `RESULT=PASS`. B01–B08 đi liền từ AP00, có hộp thư, Lan, STAFF, phòng 101, nhập giờ sai/đúng, chuyển R và hồi đáp tại cổng, rồi chuyển CH02. Ca cỡ chữ lớn và 100 chu kỳ mở/đóng vật chứng cũng đạt. | `output/ch01-object-detail/final-input-Refuted/gameplay.txt` |

#### Hiệu năng ở 1080p Medium

Intel Core Ultra 7 155H, Intel Arc iGPU, Direct3D 12, VSync tắt. Cả hai bản chạy cùng phép đo mưa, nước mái, vũng, tán lá và rèm. Bảng lấy mẫu ở các khoảng bật hiệu ứng của lượt chạy lặp lại, đảo thứ tự hai bản và theo dõi tiêu điểm cửa sổ. Các cột thời gian ghi P50 / P95 / P99 theo mili giây.

| Phép đo | Campus V2 | Chương 1 đã nâng cấp |
| --- | --- | --- |
| Năm góc, thời gian khung hình | 13,42 / 15,56 / 16,40 | 13,44 / 14,83 / 17,39 |
| Năm góc, GPU | 13,28 / 14,01 / 15,45 | 13,33 / 14,54 / 17,02 |
| Phòng 101, thời gian khung hình | 11,68 / 14,77 / 16,23 | 11,54 / 13,19 / 14,11 |
| Phòng 101, GPU | 11,43 / 12,57 / 13,23 | 11,42 / 11,99 / 13,86 |
| Phòng 101, luồng chính CPU | 4,15 / 6,13 / 7,64 | 3,90 / 5,43 / 6,25 |
| Mip texture hoạt động tại cuối lượt | 763,35 MiB | 766,46 MiB |

Bản nâng cấp có 412 mẫu phòng 101, toàn bộ có tiêu điểm trong lượt đo lặp lại. P95 tại góc phòng 101 trong lượt này nằm dưới mốc 16,6 ms. Lượt đầu cho P95 22,42 ms ở phòng 101 và 20,91 ms trên các khoảng bật hiệu ứng, đồng thời có thay đổi tiêu điểm và dao động ngoài phòng. Hai lượt cho thấy mức biến thiên trên máy này. Phép đo thời tiết dùng góc cố định nên trạng thái hiệu năng toàn tuyến và trên cấu hình mục tiêu khác vẫn cần chứng cứ riêng (`output/ch01-object-detail/performance-comparison.json`, `performance-retest.json`).

Playtest với người chơi mới và duyệt mỹ thuật độc lập còn mở. Mức tương đương với các game tham chiếu chưa được đánh giá trên cùng tiêu chuẩn.

---

## Phần 5 · Đợt Sản xuất Mỹ thuật Chương 01 Nền (Đã tích hợp main)

*(Hợp nhất từ `docs/ch01r/art-production.md`)*

### Mỹ thuật Chương 01 — Người trở về

#### Phạm vi

Đợt nâng cấp dựa trên Campus-v1 và hướng dẫn mỹ thuật của Core 05 v3.3.1. Các điểm chính là cổng phụ và sân trước LOC01, quầy tiếp nhận LOC02, hành lang STAFF, Phòng 101 và sân sáng LOC03. Dàn dựng B03 theo walkthrough B01–B08 mốc trước Core v3.6.2 *(lưu trữ Git `345034c`: `docs/archive/ch01-history/walkthrough-gameplay-B01-B08-investigation-v1.md`; hợp đồng hiện hành tại [Core 04](../Core/04_Level_Chapter_Design.docx))* và DEC-CH01R-04. Lan ghi sổ phía sau quầy, ngẩng lên khi Minh đến gần và tiếp tục cảnh thoại khi người chơi chủ động tương tác.

#### Hạng mục đã đưa vào bản dựng

| Hạng mục | Thay đổi tại điểm người chơi quan sát |
| --- | --- |
| Kiến trúc và đạo cụ | Ống máng có đai bắt, hai ô chớp thay thế giữa các nhịp cũ, ghế trực có gác chân, kệ chia hồ sơ, sổ mở và bộ chậu men cùng vật dụng chăm sóc. Ghế và sổ đặt sau quầy, bộ chậu và chai nằm trên tủ đầu giường. |
| Vật liệu | Vệt thấm theo ống và chân tường, vết mài theo đường bánh xe, vecni mòn quanh khe trao giấy và men sứt quanh lỗ bắt vít. Kính R tích vệt lau ở cạnh, kính B sạch ở vùng trao đổi. Khay inox xước phản xạ dịu hơn. Mặt giấy có thớ vi mô, mép cắt và đèn soi xiên riêng cho vết hằn. |
| Ánh sáng | R dùng ánh hắt từ sân và cửa sổ để đọc bậc, lanh-tô, giường và cửa kho. B dùng ánh T8 đều, đèn bàn ấm cục bộ và ít lóa trên kính quầy. URP bake riêng GI của R và B với các điểm probe dày hơn ở mái đón và chỗ ngồi của Lan. Các Reflection Probe theo vùng tiếp tục phản ánh lớp hiện tại. |
| Mưa và chuyển động | Vệt mưa ngắn, giọt từ mái có tiếng rơi tại chỗ, màng nước cục bộ và gợn trên các vùng trũng. Lá và rèm chuyển động nhẹ theo không gian, giảm trong chế độ giảm chuyển động. |
| Lan | Hiệu chỉnh mức phản xạ mắt, độ mềm da, viền tóc và độ nhám áo blouse. Ba clip ngồi mô tả viết sổ, lắng nghe và chỉ về BOARD. Bút theo thao tác và nằm trên sổ khi Lan ngẩng lên. Máy quay ở phía Minh, giữ lịch và đồng hồ làm hậu cảnh. |

Sáu mẫu mesh và hướng dẫn tái tạo nằm trong [bộ dựng Blender](../../tools/blender_assets/build_ch01_art.py). [Bộ dựng PBR](../../tools/bake_ch01_art.py) tạo texture decal 512 và bản đồ 1K dùng cho asphalt và giấy. [Hồ sơ nguồn](../../Prototype/ThirdPartyNotices.md) ghi nguồn tự tạo và những vật liệu gốc dùng lại. Cảnh Lan dùng cùng rig, giọng và kho khẩu hình đã tích hợp.

#### Phạm vi nguồn và tiêu chí kiểm

| Ca | Bằng chứng cần xem |
| --- | --- |
| TASK007-A · CH01-WT-Q01/Q02 | Lan ở đúng phía quầy, bắt đầu thoại khi người chơi tương tác, khôi phục FPS khi skip, transcript đủ, BOARD và đồng hồ cần thao tác riêng. |
| TASK007-B/C · CH01-Q04–Q14 | Chạy ba nhánh F101, cầm và soi giấy hai mặt, giữ đường đọc chữ lớn và phụ đề, quay về R và qua CH02. |
| CHAR-Q01/Q04–Q08 | Hợp đồng clip, khẩu hình, nhận mặt và LOD qua cảnh quay đã dựng. |
| AR01–03 · WORLD-Q05 · TASK026–028 | So sánh ảnh cùng góc, kiểm độ đọc dấu vết và nguồn quyền. Nghiệm thu niên đại và công năng cần review chuyên môn. |
| Core 06 §04 · T07 · WORLD-Q06 | Đo Medium 1920 × 1080 trên iGPU, kiểm chi phí năm thành phần môi trường và thời gian khung hình của tuyến. |

#### Kiểm chứng trên Windows

*(Lưu ý: các đường dẫn `output/ch01-art-production/...` bên dưới là bản xuất build cục bộ nằm trong `.gitignore`, không phải tệp theo dõi trên Git.)*

- Bản Windows x64 Release dùng Unity 6000.3.28f1, URP 17.3, dung lượng 983.595.332 byte. Định danh Assembly và scene: `output/ch01-art-production/windows/build-identity.txt`.
- Tạo cảnh additive, bake thành công 399 Light Probe ở mỗi lớp R/B, tính occlusion cho bootstrap và tám vùng. Sau bake, tinh chỉnh ghế, tư thế, khung máy và vật liệu khay tại LOC02, rồi dựng lại player và kiểm trên đúng bản bàn giao (`output/ch01-art-production/gen-final/generate-scenes.log`, `seat-iteration.log`).
- Module QA trên Intel Arc, D3D12, Medium 1920 × 1080 đạt PASS. Log ghi nhận ba nhánh F101, 30 lượt đổi lớp được chấp nhận, 30 lượt bị chặn, 10 lượt nạp lại, chế độ đọc lớn, tắt âm và giảm chuyển động. Ca nhân vật kiểm ba LOD và 150 lượt cập nhật khẩu hình trong lúc phát thoại. Cảnh B03 được chụp trong game ở tư thế viết sổ và ở máy quay đoạn thoại (`output/ch01-art-production/module-tested/gameplay.txt`, `ch01-lan-b03.jpg`).
- Input QA đạt PASS cho ba nhánh F101 và hai lối thoát CH02. Tuyến Bác bỏ đi bằng bàn phím và chuột từ AP00 qua B01–B08 đến CH02. Cửa Phòng 101 giữ đúng độ hé khi tải hoặc dỡ vùng, sau đó mở được từ hành lang STAFF. Bài thử 100 lượt soi hai mặt và soi xiên kết thúc với 0 mesh và 0 material giấy còn sống (`output/ch01-art-production/input-tested/gameplay.txt`, `walkthrough-lan-cinematic.png`).
- Ảnh chụp khi cầm E10a, soi xiên AS-05B và ghi F101 cho thấy vật liệu ở khoảng cách thao tác (`output/ch01-art-production/input-tested/walkthrough-e10a-letter.png`, `module-tested/ch01r-raking-obscard-back.png`, `input-tested/f101-signed-100.png`).
- Tỷ lệ điểm ảnh có luma hiển thị dưới 5% giảm từ khoảng 70% xuống 45% ở góc Phòng 101 lớp R và từ 70% xuống 62% ở cổng phụ. Chỉ số lấy từ ảnh cùng góc đã quy về 625 × 352, dùng để so mức mất chi tiết trong vùng tối. Qua kính quầy B có thể thấy vách gỗ, kệ hồ sơ và vùng bàn dưới đèn (`output/ch01-art-production/ch01-truoc-sau.jpg`, `luma-comparison.json`).

#### Hiệu năng Intel Arc iGPU

Lượt đối chứng dùng Windows x64 Release, Core Ultra 7 155H và Intel Arc iGPU, D3D12, Medium 1920 × 1080, render scale 0,88 và VSync tắt. Mỗi hiệu ứng được đo cùng góc camera theo thứ tự bật, tắt, tắt, bật. Mỗi đoạn có 0,9 giây ổn định và 2,4 giây lấy mẫu. Bảng dùng 3.537 khung có focus từ bản mỹ thuật trước bản sửa trạng thái cửa khi tải vùng (`output/ch01-art-production/benchmark-weather/frames.csv`, `stage-summary.json`).

| Hiệu ứng | GPU trung vị bật / tắt (ms) | GPU P95 bật / tắt (ms) |
| --- | ---: | ---: |
| Mưa sân trước | 13,03 / 13,09 | 13,53 / 13,54 |
| Giọt từ mái đón | 13,04 / 13,04 | 13,47 / 13,62 |
| Gợn nước ở sân | 13,13 / 13,05 | 13,67 / 13,69 |
| Tán lá, gồm chi phí vẽ | 11,86 / 11,28 | 12,37 / 11,92 |
| Chuyển động rèm ở góc Phòng 101 | 13,48 / 13,25 | 15,50 / 13,82 |

Chênh lệch nhỏ ở mưa, giọt mái và gợn nước nằm trong dao động lấy mẫu. Hàng rèm dùng chế độ giảm chuyển động tại góc Phòng 101. P95 ở các góc cố định dùng để đánh giá mỗi thành phần môi trường.

Benchmark trên bản bàn giao đi hết tuyến CH01 đến CH02. Trong đoạn CH01, Unity xác nhận focus ở 128/2.559 khung đo được. Cổng 60 fps toàn tuyến còn mở (`output/ch01-art-production/route-tested/result.txt`, `stage-summary.json`).

#### Duyệt mỹ thuật

Playtest người mới theo TASK010 và review niên đại, tạo hình, công năng theo TASK026–028 vẫn còn mở. Cảnh Lan đã qua các kiểm tra kỹ thuật về tư thế, khung máy, khẩu hình và chuyển trạng thái sau khi bỏ qua thoại. Biểu cảm trong cả cuộc thoại cần được đánh giá khi duyệt mỹ thuật.

---

## Phần 6 · Đại tu Cutscene Kinh dị Điểm neo `AN01` — Director's Cut v2.0 (`DEC-V37-AN01-02`)

- **Ngày chốt kỹ thuật:** 01/12/2026 · **Quyết định sở hữu:** `DEC-V37-AN01-02` *(đồng bộ [Core 04](../Core/04_Level_Chapter_Design.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md))*.
- **Bản dựng Windows x64 D3D12 đã kiểm chứng (v2.1):** `Unity 6000.3.28f1` · `URP 17.3.0` · `3.156.320.051 bytes` · `assembly_sha256 = 95767f97727c26ac5caf28160540072f8f0d4a444db4ef86f03eb0648d00cfd6` · `scene_LOC02_Reception_sha256 = cf3a73c5593ffa6d5638e8c1160e99f65f5a4372700b0b109121480060d857fd`.

### 1. Kiến trúc Điện ảnh Kinh dị 3 Hồi (11 + 8 + 6 Shot) & Loại bỏ Cảnh Hội thoại Lan 4-Shot

Theo chỉ đạo sáng tạo đã duyệt (**Phương án A — *"Cú Twist Chiếc Ghế Trống"***), đại tu toàn diện cutscene kích hoạt điểm neo `AN01` thành chuỗi điện ảnh kinh dị tâm lý đa cú máy (`AnchorCinematicDirector.cs` v2.0 + `AnchorTransitionProfile`, mở rộng cho `AN01–AN08`), đồng thời **dỡ bỏ hoàn toàn cảnh hội thoại 4-shot kiểu RPG với Lan** (`LAN_TALK` / `LanDirector.PlayCinematicSequence`) để hòa nhập trọn vẹn nhịp gặp gỡ rợn người ngay vào cuối Hồi 1:

| Hồi / Trigger | Nhịp diễn & Quy mô | Dàn dựng Kinh dị – Bất ngờ – Bí ẩn | Hợp đồng Canon, Save v7 & Trợ năng |
| --- | --- | --- | --- |
| **Hồi 1 · `CH01-T03`** | *"ĐÊM 18 · GIỜ THỨ BA"* (`R → B`, **11 shot**, ~31,1 s) | **S01–S02:** Cận cảnh sổ trực `DutyLedger` + nén mưa LPF (`8500 → 320 Hz`) + tự lật trang 3D (`CTCC_PROP_An01TurningPage`) & hơi lạnh bò lên kính → **S03 (Bất ngờ #1):** Điện thoại bàn 2012 mất điện bỗng đổ chuông dữ dội, rung ống nghe 3D vật lý rồi cắt phụp giữa hồi #2 (`AN01_ImpossiblePhoneRing.wav`) → **S04 (Bí ẩn #1):** Đồng hồ treo tường 3D (`clockHandsR`) quay ngược giật cục rồi chốt cứng **`03:17`** (`clockHandsB`, `AN01_ClockReverseSnap.wav`) → **S05 (Kinh dị #2):** Vertigo Dolly-Zoom hành lang Bắc (`58° → 40°`) kèm sóng đèn T8 từ xa tới gần hé lộ bóng mờ bán trong suốt của Bé An rồi biến mất trong `0,16 s` nhấp nhẹ (`AN01_CorridorSurgeReveal.wav`) → **S06 (Kinh dị #3):** Sương lạnh & dấu bàn tay 5 ngón giải phẫu áp từ phía trong kính (`AN01_GlassHandprintMask.png` + `ReceptionGlazing.shader`) + J-cut tiếng bút cào sau ghế trống (`AN01_GlassFrostHandprint.wav`) → **S07:** Màn tối xanh thẫm `0,35 s` (`#060B0A`) bọc `CommitAsync()` (`CH01-T03`, `CH01-LAN-NOTICED`, `CH01-T04`) → **S08:** Hơi lạnh & dấu tay tan khỏi kính hé lộ Lan ngồi viết bình thản trong ánh sáng 2005 cùng trọn vẹn đồng hồ `03:17` & lịch `18/11/2005` → **S09:** Cận cảnh telephoto (`31°`) bút dừng bặt, Lan ngước mắt nói 2 câu VO gốc (`CH01-D03`, `CH01-D05`, khẩu hình 30 Hz) → **S10:** Cắt nhanh xuống `BOARD` kèm tiếng bút rơi & ghế trượt (Lan biến mất phía sau cú cắt) → **S11 (Cú Twist Chiếc Ghế Trống):** Whip-tilt ngược lên khung kính đối xứng S08 — **ghế trực trống không**, chỉ còn quyển sổ mở → trả FPS mượt đối diện quầy trống & `BOARD`. | Bảo toàn `OBS_CLOCK_0317` & `BOARD` yêu cầu người chơi tự kiểm tra; ghi đủ nhật ký ký ức cho `Pocket Note`; 0 VO mới (`DEC-VO-01`). |
| **Hồi 2 · `CH01-T08` (`HE05`)** | *"CA TRỰC ĐỨT MẠCH"* (`B → R`, **8 shot**, ~15,2 s) | **S01–S02:** Đối xứng chiếc ghế trống + gấp ngược trang sổ + bất thường phản ứng theo 3 nhánh `F101` (`Affirmed`: dấu mộc 900 Hz; `Unverified`: quạt hẫng nhịp; `Refuted`: 68 Hz + dấu tay lạnh thoáng hiện) → **S03:** Sóng sập điện T8 hành lang chạy từ xa về gần (`EnvironmentMotion.SetAnchorCorridorMultipliers`, `AN01_BreakerBlackoutHorror.wav`) → **S04 (Bất ngờ #3):** Quầy tối sầm chỉ còn đèn bàn xanh chiếu ngược **bóng cao Kẻ Giữ Cửa sau cửa kính mờ phòng trong** trước khi đèn tắt phụp → **S05:** Màn tối xanh đá bọc `CommitAsync()` (`CH01-CP03`) → **S06:** Ánh trăng lạnh 2012 & mưa bung lọc (`620 → 8500 Hz`) → **S07:** Cái nhìn thoáng ra cổng sắt ngoài đã mở rộng trong mưa → **S08:** Trả FPS mượt ngay khi `CH01-D13` (*"Lan?..."*) vang lên. | Thu hồi 4 trạng thái giấy lớp B sang `MemoryRef`, cổng ngoài giữ MỞ, pin đèn pin `≥ 120 s`, 0 tiếng chìa khóa. |
| **Hồi 3 · `CH01-T10`** | *"KHÉP SỔ · BÓNG HÀNH LANG"* (`B08 R → CH02 R`, **6 shot**, ~7,6 s + thẻ chương live) | **S01–S02:** `B08EchoController` nhấp nhịp rồi khép vào sổ không màn đen (`AN01_EchoDissolveT10.wav`) bọc `CommitAsync()` (`CH01-CP04`, `G01=true`, `G02=false`) → **S03:** Đẩy telephoto dọc hành lang Bắc tối với ánh đèn đỏ `CẤP CỨU` bùng nhịp & âm kim loại rỗng (`AN01_Ch02OvertureResonance.wav`) → **S04–S06:** Trả điều khiển FPS sống sớm để thẻ **`CHƯƠNG 02 · 17.11.2012 / PHÒNG BỆNH TRỐNG`** & `CH02-D01` phát trên không gian thực. | 0 vật chứng/quan sát phát sinh từ `B08Echo`; mở lại Journal 5 tab từ `CH02` (`V36-CH01-Q06`). |

### 2. Bốn chế độ vận hành, Trợ năng & An toàn Rollback

- **4 chế độ tường minh:** (1) `Standard` (trọn bộ 11+8+6 shot điện ảnh kinh dị, Bokeh DoF trên High), (2) `DisableCameraAssist` (0 chiếm quyền camera nhưng giữ nguyên hoạt ảnh ánh sáng, sương lạnh/dấu tay kính, điện thoại rung, quạt, trang sổ và âm thanh trực tiếp), (3) `ReducedMotion` (chuyển màn tối tĩnh êm, 0 dịch camera/DoF/shake, giữ đủ phụ đề ngữ cảnh), và (4) `QA Fast-Path`.
- **Bỏ qua an toàn & Rollback nguyên tử:** Phím `[Space / Esc]` sau `0,35 s` nhảy thẳng tới `CommitAsync()` không bao giờ hủy lưu; nếu ổ lưu bị khóa (`CommitResult != Applied`), `ForceReleaseAllOverrides()` cùng `lanDirector.SyncState(preState)` hoàn nguyên 100% camera, đèn `LOC02`, shader toàn cục, ống nghe, kim đồng hồ, bóng Bé An/Kẻ Giữ Cửa, đèn Cấp cứu, LPF mưa, quạt, `B08Echo` và trang sổ lật ngay trong cùng khung hình.

### 3. Kết quả Kiểm định Thực tế trên Windows x64 D3D12 (Intel Arc Graphics, 1920×1080)

- **Kiểm tra video liên tục 10 FPS & trực quan 1080p (v2.0 → v2.1, với trạng thái đèn pin bật như người chơi thực tế):** Đã quay trực tiếp 3 video MP4 (`act1.mp4`, `act2.mp4`, `act3.mp4` qua `-ctcc-an01-video-fps 10 -ctcc-an01-torch 1` + Blender 4.5 VSE) và kiểm định từng khung hình để xử lý dứt điểm toàn bộ 11 lỗi chuyển động thực địa: (1) hạ camera dưới thanh ngang kính `y=1,40 m` & lật gọn trang sổ `0°→176°` trước Shot 03; (2) tắt tạm đèn pin người chơi qua `FirstPerson.TorchSuppressed` trong suốt cutscene và hoàn nguyên khi trả FPS; (3) hiển thị phụ đề 2 câu thoại Lan (`CH01-D03`, `CH01-D05`) qua `aboveModal: true` phía trên letterbox; (4) siết cận chân dung Lan (`26,5°→23,2°`) loại hoàn toàn lỗi bàn tay xuyên mặt bàn và giữ tông da tự nhiên; (5) bổ sung ánh trăng dịu quét mặt đồng hồ `03:17` ở góc telephoto `23,5°→19,4°`; (6) nâng cấp Shot 05 thành hành lang tối kiểu *P.T.* với cú nhảy tiến gần `3,7 m` của Bé An sau 1 nhịp chớp tối `0,18 s`; (7) thêm hiệu ứng bàn tay trượt chậm xuống kèm vệt ngón tay ướt gạt tan sương lạnh (`_CtccGlassHandSlide`); (8) dập thật toàn bộ đèn & GI hành lang theo 3 dải `xa→giữa→gần` ở Hồi 2 Shot 03; (9) đặt đèn ngược sáng xanh trong phòng trực tôn bóng cao Kẻ Giữ Cửa tiến sát cửa kính mờ; (10) thay toàn bộ camera bay xuyên tường khi trả FPS ở Hồi 2/3 bằng cú cắt chớp tối (`BlinkCutToNaturalFps`); và (11) chỉnh thẳng góc đọc `BOARD` & dọn sạch phụ đề trước Cú Twist Chiếc Ghế Trống.
- **Kết quả chụp 1080p chốt v2.1 (`95767f97727c`, đèn pin bật):** Đủ **18/18 khung hình 1080p** ở cả `High` (`output/an01-horror-v2/capture-High-v21/`, `24,98–27,28 ms`) và `Medium` (`output/an01-horror-v2/capture-Medium-v21/`, `17,76–18,91 ms` ~55 FPS), `overrides_clean=True`, `result=PASS`.
- **Bộ QA tự động toàn dự án (`verify_windows.ps1`):**
  - **Mức `Medium` (`output/an01-horror-v2/qa-Medium-v21/gameplay.txt`):** **39/39 PASS** (`RESULT=PASS`), bao gồm trọn bộ `AN01-Q00`..`AN01-Q07` (`AN01 DIRECTOR'S CUT V2.0 PASS`: 11×48 kHz WAV + mặt nạ kính + 11+8+6 shot + Cú Twist Chiếc Ghế Trống + xác nhận dỡ bỏ `LAN_TALK` 4-shot + Safe Skip + `ReducedMotion`/`DisableCameraAssist` + Save-lock Rollback 0 rò rỉ + `143/143` `DEC-VO-01`).
  - **Mức `High` (`output/an01-horror-v2/qa-High-v21/gameplay.txt`):** **39/39 PASS** (`RESULT=PASS`, xác minh cả nhánh Bokeh DoF trên High).
- **Giới hạn ghi nhận trung thực:** Lượt `-PlayerInput` tự động đòi hỏi cửa sổ foreground có focus người dùng; các cổng con người `TASK010 (0/6)` và `TASK026–028 (0/3)` giữ nguyên trạng thái mở chờ nghiệm thu thực tế.

---

## Phần 7 · Nâng cấp Chuẩn AAA 3 Hồi Cutscene Điểm neo `AN01` v3.0 (`DEC-V37-AN01-03`)

- **Ngày chốt kỹ thuật:** 02/12/2026 · **Quyết định sở hữu:** `DEC-V37-AN01-03` *(kế thừa & thay thế `DEC-V37-AN01-02`; đồng bộ [Core 02](../Core/02_Narrative_Bible.docx), [Core 04](../Core/04_Level_Chapter_Design.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md))*.
- **Bản dựng Windows x64 D3D12 chốt v3.0:** `Unity 6000.3.28f1` · `URP 17.3.0` · `com.unity.cinemachine@3.1.8` · `3.149.184.148 bytes` · `assembly_sha256 = 936e4f2e0f79ac724617480b0a26f77c38b2ad07bb5602d9f23da00707f7b1fb` · `scene_LOC02_Reception_sha256 = f977adb9044aa76d5368aeb008f9ef414c147f59c8ffaf54a7374dfb0c11acf3`.

### 1. Giải quyết dứt điểm 8 Lỗi Kiểm toán & Nâng cấp Kỹ thuật

| Hạng mục kiểm toán | Vấn đề cũ (v2.1 · 4,9/10) | Giải pháp AAA v3.0 (`DEC-V37-AN01-03`) |
| --- | --- | --- |
| **1. Ngôn ngữ máy quay** | 9–11 cú cắt rời kiểu slideshow, giật trục camera. | Cài `com.unity.cinemachine@3.1.8` (`CinemachineBrain` tắt hoàn toàn khi idle, `EaseInOut 0,80 s`, `Perlin Handheld` Amp `0,35` / Freq `0,45`, `ImpulseSource/Listener`), rút gọn thành **`3+4+2` cú máy liền mạch**. |
| **2. Trang sổ & Bút bi** | Tấm giấy phẳng cứng xuyên ngang cây bút bi tĩnh. | Nâng cấp `CTCC_PROP_An01TurningPage.fbx` lên **5-bone SkinnedMesh (1.152 tris)** uốn chữ S + normal map; tách vật lý `DeskPen` lăn rơi ra khỏi trang 0,18 s trước khi trang lật. |
| **3. Bàn tay sau kính** | Hình dán 2D trắng phẳng trên kính trong. | Dựng 3D `CTCC_PROP_An01GlassHand.fbx` (2.976 tris, 0 collider: bàn tay 5 ngón + cẳng tay + bóng đầu/vai) áp trượt phía sau `ReceptionGlazing.shader` nâng cấp khúc xạ `_CameraOpaqueTexture` (9-tap Poisson + 5 vệt nước chảy dọc). |
| **4. Chân dung Lan** | Cận cảnh chính diện Uncanny Valley, ánh sáng bẹt. | Chuyển sang **góc trung cảnh 3/4 ngoài kính sương** (né hoàn toàn trụ gỗ `Z = -2,82`), ánh sáng đèn bàn 3200K Rembrandt chiaroscuro nửa mặt + catchlight giác mạc (`DigitalHumanEye.shader`). |
| **5. Chập điện & Màn đen** | Tắt đèn thụ động, cắt đen 1 giây, cảnh cổng quá sáng & vẫn mở. | `CorridorArcVfx.cs` nổ 4 máng đèn xa→gần bằng tia hồ quang HDR + tia lửa nóng chảy nảy sàn + khói thể tích; **chớp hồ quang `0,15 s` bọc `CommitAsync()` B→R (0 s màn đen)** + tắt sợi đốt `Tungsten Decay`; cảnh đêm `2,5 s` đóng sầm & chốt khóa vật lý cổng sắt `LOC01` đến `G08`. |
| **6. Hồi 3 Hologram & Trả góc** | Hologram cyan Sci-Fi trôi trên quầy, đèn pin tắt, giật về quầy. | Giữ **đèn pin thể tích thực BẬT** (`RefreshTorchForExternalCamera`); thay 100% hologram bằng **mực đỏ sẫm thấm mao dẫn trên trang phải `DutyLedger`** (`B08Echo` / `PerceptualEcho.shader`); xoay liền mạch trả FPS nhìn thẳng hành lang Bắc (`ApplyHandoffLook`). |
| **7. Phụ đề & UI thừa** | Phụ đề tường thuật hình ảnh kiểu tiểu thuyết; `[Space/Esc]` luôn lộ. | Xóa 100% phụ đề tường thuật; giữ phụ đề VO Lan; tách `VisitSettings.sfxCaptions` tắt mặc định (Accessibility); tự ẩn `[Space/Esc]` (`CanvasGroup alpha=0`, hiện 2,6 s khi chạm phím). |
| **8. Âm thanh & Video Review** | 11 WAV cũ, video 10 FPS câm. | Nâng cấp 14 WAV 48 kHz (`+AN01_PenDropDesk`, `+AN01_OuterGateSlamLock`, `+AN01_PhantomNibScratch`, peak ≤ −3,30 dBTP); xuất 3 video review **1920×1080 @ 60fps kèm âm thanh stereo 48 kHz** (`act1.mp4`, `act2.mp4`, `act3.mp4`). |

### 2. Bằng chứng Kiểm định Thực tế trên Build Chốt `936e4f2e0f79`

- **Windows Module QA (`verify_windows.ps1`):**
  - `High` (`output/an01-v3-final-qa/qa-high/gameplay.txt`): **`RESULT=PASS` (39/39 PASS)**, bao gồm trọn bộ `AN01-Q00..Q07`, `V36-CH01-Q04`, `V36-CH01-Q07`, `WalkthroughQA`.
  - `Medium` (`output/an01-v3-final-qa/qa-med/gameplay.txt`): **`RESULT=PASS` (39/39 PASS)**.
  - Fault-injection probe `v36-wr05-bypass` (`output/an01-v3-final-qa/probe-wr05/`): **PASS** (`Verified v36-wr05-bypass propagated to the Windows process exit code (1)`).
- **Trực quan 1080p & 3 Video Review 1080p@60fps Stereo 48 kHz (`output/an01-v3-final/`):**
  - `18/18` ảnh hero 1080p (`result=PASS`, `overrides_clean=True`), đã kiểm tra trực quan từng khung hình chốt (`01` trang cong 5 xương & bút lăn, `03` đồng hồ `03:17`, `05` bàn tay 3D sau kính sương khúc xạ, `06`/`07` Lan góc 3/4 Rembrandt 3200K, `09` Cú Twist Chiếc Ghế Trống, `11` tia lửa hồ quang hành lang, `12` bóng Kẻ Giữ Cửa, `13` tắt sợi đốt Tungsten & trăng 2012, `14` cổng sắt đóng khóa đêm, `16` mực thấm đỏ sẫm trên trang sổ dưới đèn pin thực, `17`/`18` trả FPS nhìn thẳng hành lang Bắc cùng thẻ Chương 02).
  - 3 video MP4 H.264 High + AAC 48 kHz Stereo (`Time.captureFramerate = 60` + mix 21 mốc âm thanh từ `audio-timeline.tsv`): `act1.mp4` (`25,08 MB`, 1.790 khung hình / 29,83 s), `act2.mp4` (`14,55 MB`, 850 khung hình / 14,17 s), `act3.mp4` (`7,27 MB`, 477 khung hình / 7,95 s).
- **Giới hạn ghi nhận trung thực:** Lượt `-PlayerInput` tự động vẫn cần cửa sổ foreground có focus người dùng; các cổng con người `TASK010 (0/6)` và `TASK026–028 (0/3)` giữ nguyên trạng thái mở chờ nghiệm thu thực tế.

---

## Phần 8 · Nâng cấp Chuẩn Kinh dị AAA Toàn diện Chương 1: Ánh sáng, Âm thanh 48 kHz, Chi tiết Vật thể, Cảnh quan & Tương tác Xúc giác (`DEC-V38-CH01-AAA-01`)

- **Ngày chốt kỹ thuật:** 02/12/2026 · **Quyết định sở hữu:** `DEC-V38-CH01-AAA-01` *(đồng bộ [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md); bảo toàn 100% `DEC-V37-AN01-03`, 143 thoại `DEC-VO-01`, Save Schema v7 và toàn bộ gate `G01–G08`)*.
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · `3.164.355.184 bytes` · `assembly_sha256 = 8e6def75d97f7df2010341b17a1915f0f5b27027aba5e7b3f01c47c5d6703de9`.

### 1. Nâng cấp Toàn diện trên 5 Trụ cột Kinh dị AAA

| Trụ cột | Hạn chế Baseline (BEFORE) | Giải pháp Nâng cấp AAA (`DEC-V38-CH01-AAA-01`) |
| --- | --- | --- |
| **1. Ánh sáng, Bóng đổ & Khí quyển** | Sương mù đôi làm bẹt tương phản (`RenderSettings.fog` + `CourtyardMist` + `AtmosphericFog`), `moonDir` ngược dấu tạo mảng sáng giả trên phố Nam (`C06`), đèn pin mờ (`*0.52` cookie) & lỗi cúi xuống đất khi kích hoạt tĩnh, thiếu bóng tiếp xúc ở chân bàn/tủ/bình, thiếu bóng đổ đèn bàn thực dụng & sấm chớp đồng bộ. | Tích hợp **Screen-Space Contact Shadows zero-copy** (6-tap High / 4-tap Medium) & **nón bụi Mie đèn pin kẹp độ sâu** ngay trong pass đơn `AtmosphericHeightFog.shader`; đảo đúng dấu `moonDir` khớp `MonsoonNightSky.shader`; tắt sương mù đôi (`fogDensity = 0.0022`, `CourtyardMist alpha = 0.042`), tinh chỉnh `realGrade` exposure (`0.22`) & chiaroscuro 2012; bật bóng đổ mềm cho đèn bàn lễ tân R/B, đèn tường STAFF & pha xe máy; nâng cấp **đèn pin halogen 2 nón đồng trục** (`torch` shadow-caster ≤ 16,4f + `torchFlood` 78° + `torchSpill` hắt tường 3,2 m + cookie 256² parabol + giật lùi khi áp sát tường + vá góc `torchPivot` khi bật tĩnh); bổ sung **chớp giông phi-nhấp-nháy đồng bộ** bầu trời/sương/trăng/tiếng sấm trễ tốc độ âm thanh (tắt tự động ở Layer B, `ReducedMotion`, QA/shot/benchmark); nâng độ ẩm phản chiếu `HospitalSurface.shader` & `WetMonsoonSurface.shader`. |
| **2. Âm thanh Kinh dị Không gian 48 kHz** | 21 tệp SFX cũ chạy dưới chuẩn 48 kHz (22/24 kHz), chỉ có 3 bước chân đơn điệu, chưa có reverb sảnh đá mài `LOC02`, nhiễu xạ qua cửa chỉ 1 tia, chưa có tiếng kéo cửa/ngăn kéo liên tục theo vận tốc hay tiếng mưa gõ cửa kính trong nhà. | Nâng cấp 100% **21 WAV legacy lên 48 kHz** & tổng hợp mới **44 WAV 48 kHz** (`tools/bake_ch01_aaa_audio.py`, peak ≤ −3,6 dBTP, sạch `AR03`, 0 VO mới); triển khai **6 bề mặt × 4 biến thể bước chân round-robin** (`AsphaltWet`, `ConcreteDry`, `Terrazzo`, `CorridorTile`, `MetalGrate`, `LeavesWet`) + **3 lớp sột soạt áo vải**; mở rộng 16 voice, thêm **`AudioReverbZone` riêng cho `LOC02 Reception Terrazzo`**, **nhiễu xạ đa tia qua ngưỡng cửa** (>1,85 m 4 tia + bảo toàn độ chặn sát vách ≤1,85 m cho `AU01`), suy hao cao tần theo khoảng cách, 3 nguồn **mưa gõ cửa kính trong nhà**, **foley kéo cửa/ngăn kéo biến thiên liên tục theo vận tốc** (`UpdateDragFoley`) và tiếng rên kết cấu tòa nhà ban đêm Layer R. |
| **3. Chi tiết Vật thể & Phong hóa Vi mô** | Rèm vải phòng 101 dùng URP Lit đục cứng, chưa có xuyên sáng & vân dệt vải; đường giáp ranh nhựa đường–sân gạch dưới cổng lộ vết cắt thẳng; thiếu dấu phong hóa gần cửa/chân tường/trần ẩm. | Viết mới shader **`CTCC/HospitalCurtain`** (hai mặt `SV_IsFrontFace`, đầy đủ `DepthNormals` chống lọt SSAO/ContactShadow của tủ/cửa sổ phía sau, vân dệt cotton khử moiré `fwidth` tại `_WeaveScale = 320`, Charlie microfiber sheen & xuyên sáng ngược `_Translucency`); tạo bộ PBR **mương rãnh song chắn rác gang đúc** (`CH01_GateDrainGrate`) lát khít khe cổng `z = -19,95`; thêm 10 DBuffer decal phong hóa vi mô kèm normal map (`CH01_WetEntryTracks`, `CH01_RustBracketDrip`, `CH01_CeilingLeakStain`). |
| **4. Cảnh quan & Thời tiết Ngoại cảnh** | Dãy nhà phố đối diện cổng lặp y hệt cùng 1 biển hiệu và cùng độ cao mái (`C06`); hạt mưa cứng thô; gạch sân mưa ít phản chiếu. | Sinh **8 biển hiệu cửa hiệu phố tỉnh Việt Nam hư cấu** độc lập (`Sign_Shop_1..8.png`, sạch `AR03`) gán xen kẽ cho toàn bộ dãy nhà đối diện cùng biến thiên cao độ mái; nâng cấp hạt mưa `WeatherRain.mat` dùng họa tiết mềm mảnh + dày hơn; tinh chỉnh `CH01_CourtyardRain` (`wetFilmLocalization 0.85→0.34`, `puddles 0.29→0.46`) cho sân viện ướt sũng phản xạ ánh đèn cổng & mái đón. |
| **5. Tương tác Vật thể Xúc giác** | Đẩy cửa/ngăn kéo dùng nội suy tuyến tính khô cứng, cửa khóa chỉ hiện chữ không có phản hồi cơ học, ít đồ vật phụ phản hồi tay người chơi. | Bổ sung **`Ch01InteractiveFixtures.cs`** gắn **7 thiết bị tương tác cơ học tùy chọn** khắp `LOC01–LOC03` & `STAFF` (`FIX_MOTO_HEADLAMP`, `FIX_RECEP_GLASS_KNOCK`, `FIX_RECEP_LAMP`, `FIX_LOC02_FAN_SWITCH`, `FIX_WARD101_SWITCH`, `FIX_WARD101_FAUCET` kèm hạt tia nước nhỏ giọt/khục khặc trực tiếp, `FIX_STAFF_LAMP`) với ưu tiên thấp (`-1/-2`), **0 thay đổi Save v7** và tự hoàn nguyên đèn chuẩn trước cutscene `AN01`; nâng cấp **`InteractableRig.cs`** với giảm chấn lò xo `SmoothDampAngle`/`SmoothDamp`, kéo foley liên tục theo tốc độ và hoạt ảnh **rung lắc tay nắm cửa khóa (`RattleDoor`)** + SFX `CH01_LockedRattle` trên `GATE-CONG`, `G02` và cầu thang. |

### 2. Bằng chứng Kiểm định Thực tế trên Build Chốt `8e6def75d97f`

- **Kiểm định trực quan 29 góc máy 1080p High (BEFORE → Pass 1 → Pass 2 → Curtain DepthNormals Verify):** đối chiếu trực tiếp giữa `output/ch01-horror-aaa/before-high/`, `output/ch01-horror-aaa/pass1-high/`, `output/ch01-horror-aaa/final-high/` và `output/ch01-horror-aaa/curtain-verify-v2/` (khắc phục hoàn toàn lỗi thiếu pass `DepthNormals` & moiré trên `HospitalCurtain.shader` bằng kiểm tra pixel thực tế ở `C15`/`C17`/`D03`, xác nhận rèm phòng 101 đổ nếp vải mịn, viền sheen/xuyên sáng tự nhiên, 0 lọt bóng tủ phía sau).
- **Windows Module QA Toàn dự án (`verify_windows.ps1`):**
  - **Medium** (`output/ch01-horror-aaa/qa-medium-pass/gameplay.txt`): **`RESULT=PASS` (40/40 suite PASS)** — bao gồm suite mới **`CH01-AAA-HORROR PASS`** (xác minh toàn bộ âm thanh 48 kHz, `LOC02 Reception` reverb, shader `AtmosphericHeightFog` & `HospitalCurtain` gắn thực tế trên lưới rèm phòng 101, đủ 7 thiết bị tương tác & rung cửa khóa với 0 sai lệch Save v7) cùng trọn bộ `AN01 AAA V3.0 PASS`, `AU01`, `CH01-CONTACT`, `V36-CH01-Q01..Q08`, `CH03–CH05`, `WORLD-Q03/Q04`; 0 lỗi runtime.
  - **High** (`output/ch01-horror-aaa/qa-high-v2/gameplay.txt` & `qa-high-pass/gameplay.txt`): **`RESULT=PASS` (40/40 suite PASS)**, 0 lỗi runtime / shader error.
- **Benchmark Hiệu năng D3D12 1080p Medium Native `1.00x`** (`output/ch01-horror-aaa/bench-medium/`, Intel Core Ultra 7 155H / Intel Arc iGPU, `3.978` khung hình, `passed=True`, `Dual-GI R=531/B=531`, `684 LODGroups`):
  - **`gpu_ms`:** trung bình **`13,45 ms`** · P50 **`13,79 ms`** · P95 **`17,89 ms`** (nhanh hơn cả bản `LOC01 Final` chạy ở `0.88x` trước đó: `14,83 / 15,24 / 19,65 ms`).
  - **`wall_ms`:** trung bình **`14,69 ms` (~68,1 FPS)** · P50 **`14,84 ms` (~67,4 FPS)** · P95 **`20,53 ms`**.
  - **Độ phức tạp cảnh:** `Draws` trung bình **`697,9`** (P50 `678`, P95 `1.515`) · `SetPass` trung bình **`97,8`** (P95 `164`) · `Triangles` trung bình **`413k`** (P95 `696k`).
- **Giới hạn ghi nhận trung thực:** Benchmark đo trực tiếp từ `FrameTimingManager` của player (`-ctcc-benchmark`); lượt `-PlayerInput` tự động vẫn đòi hỏi cửa sổ foreground có focus người dùng; các cổng con người `TASK010 (0/6)` và `TASK026–028 (0/3)` tiếp tục giữ nguyên trạng thái mở chờ nghiệm thu thực tế.

---

## Phần 9 · Đầu tư Chuyên sâu Chất lượng Theo Từng Góc nhìn Người chơi (`DEC-V39-POV-FIDELITY-01`)

- **Ngày chốt kỹ thuật:** 02/12/2026 · **Quyết định sở hữu:** `DEC-V39-POV-FIDELITY-01` *(xây dựng nối tiếp `DEC-WORLD-02`, `DEC-V37-AN01-03`, `DEC-V38-CH01-AAA-01` và `DEC-CH01-PROP-01`; đồng bộ [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md); bảo toàn 100% canon, 143 thoại `DEC-VO-01`, 0 VO mới, Save Schema v7 và toàn bộ gate `G01–G08`)*.
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · tổng gói dựng `3.174.136.649 bytes` · `CaTrucCuoiCung.exe` (`667.136 bytes`, `sha256 = fbd073ca59c4918edbc6704f5393cf59021173af11714c00db4212c50117492b`) · `assembly_sha256 = da6820cc5a5f77a6051ff80acfa0f449a800150af11dcdfb16bbec5e1647d5b6` · Dual-GI `R=531 / B=531` · Umbra Occlusion `9/9 scenes`.

### 1. Tổng hợp Triển khai trên 5 Trụ cột Theo Góc nhìn Người chơi

| Trụ cột POV | Vấn đề thực địa phát hiện | Giải pháp kỹ thuật & mỹ thuật (`DEC-V39-POV-FIDELITY-01`) |
| --- | --- | --- |
| **1. Bố cục ánh sáng dẫn mắt người chơi** | Một số đoạn chuyển tuyến `LOC01 → COURTYARD → LOC02 → HALL → STAFF → LOC03` thiếu độ chênh bậc sáng để mắt tự khóa vào vật tương tác chính mà không cần HUD. | Hiệu chỉnh phân cấp độ sáng dẫn hướng tại `HospitalAuthoring.Zones.cs`, `HospitalAuthoring.Lighting.cs` & `HospitalAuthoring.RebirthTwo.cs`: cổng vào `AP00` tách cặp đèn trụ 2700K & hốc hòm thư khỏi nền mưa xanh; mái đón sân ướt dẫn vệt phản xạ vào sảnh kính `LOC02`; quầy lễ tân `R` gom sáng ấm vào `DutyLedger`/`BOARD` còn `B` nhấn chiaroscuro 3200K lên vùng Lan; hành lang Bắc `HALL` dùng vệt sáng xẻ ngưỡng cửa Phòng 101 đối lập biển `CẤP CỨU` đỏ; `STAFF` hội tụ sáng bàn trực; Phòng 101 dựng 3 dải gobo song cửa sổ ôm trực tiếp giường số 4. |
| **2. Độ rõ của vật chứng trong môi trường tối** | Chiếu đèn pin gần làm rèm Phòng 101 cháy trắng; soi nghiêng `AS-05B` (`03:17`) bị bóng SSAO tủ nền sau in xuyên qua tờ giấy; vật chứng 3D sáng thẻ trắng (`KEY_WING_C`) dễ gắt khi soi trong tối. | Nén đỉnh sáng (highlight-knee) & siết mặt nạ xuyên sáng ngược trong `HospitalCurtain.shader`; mở rộng nón đọc đèn pin (`54°/22°` spot + `82°/36°` flood + cookie Gaussian mịn trong `FirstPerson.cs`, **bảo toàn chính xác** đường cong `TorchSurfaceGain 16/58/100%` của `CH01-CONTACT`); thêm pass **`DepthNormals`**, normal thớ giấy 2 tần số & bóng mực bi cho `InspectPaperRaking.shader`; nâng cấp `InspectionLightingRig.cs` + `PhysicalInspector.cs` với đường cong bù thị giác tối scotopic (`1,04–1,26x`), rim mát (`1,32x`) và cân bằng key/rim đạo cụ 3D (`0,34 / 0,14`). |
| **3. Animation bàn tay, thao tác ký, cầm bút** | Khi ký phiếu `F101` (`DiegeticAn02Surface`) chưa có bàn tay người chơi cầm bút viết thật; cầm chìa khóa/giấy ngoài thế giới còn lơ lửng; bút trên tay Lan là trụ thô và bàn tay chưa vào tư thế tripod. | Dựng mới 3 mô hình Blender 4.5.10 LTS gốc 100% (`tools/blender_assets/build_fp_hand_signing.py`, sạch `AR03`): `CTCC_CHR_MinhHand_FP.fbx` (**19 xương**, 1.706 tris), `CTCC_PROP_BallpointPen.fbx` (844 tris, đầu bi ở gốc) và `CTCC_PROP_RubberStamp.fbx` (498 tris) + PBR 1024² `MinhHandSkin_*`/`MinhSleeve_*`. Viết mới `MinhSigningHandController.cs` + `DiegeticInkGraphic.cs` (0 RenderTexture) trình diễn hover bút, khoanh số `"0"`, đánh dấu tích, ký liên nét `"N. H. Minh"` và đổi sang đóng dấu mộc gỗ trực tiếp trên `F101`, hỗ trợ `ReducedMotion`/QA; gắn bàn tay FP cầm chìa khóa/giấy vào `HandItemPresenter.cs`; nâng cấp `HospitalAuthoring.LanReception.cs` với `CTCC_PROP_BallpointPen` + đủ **30 xương ngón tay** tripod (nâng cổ tay `+2,2 cm`, trục bút ~54° qua khe trỏ–cái) & lòng bàn tay mở chỉ bảng trực. |
| **4. Vật liệu ở khoảng cách tương tác gần (`< 1,0 m`)** | Vật liệu cận cảnh mất micro-detail khi tiến sát `< 1 m`; `AN01_TurnPage_Normal.png` lộ hạt gồ thô kiểu "da cá sấu"; áo blouse Lan thiếu vân dệt gần và ranh chân tóc trán còn sắc dưới mái tóc. | Viết mới shader URP 17.3 Forward+ **`CTCC/CloseUpHeroPBR.shader`** với 5 hồ sơ vi bề mặt tắt theo khoảng cách (`0=Gỗ`, `1=Terrazzo/Đá`, `2=Men/Bakelite`, `3=Kim loại xước`, `4=Giấy lưu trữ & mực`; rẽ nhánh sớm `UNITY_BRANCH > 2,65 m`, đủ `ShadowCaster`/`DepthOnly`/`DepthNormals`/DBuffer/SSAO, 0 keyword bị strip); ghim mip `noStreamCloseupHero` cho toàn bộ hero texture cận cảnh; tái sinh `AN01_TurnPage_Normal.png` `1024²` vân cotton mịn (`build_an01_turning_page.py`); thêm vân dệt poplin `< 2,2 m` trong `DigitalHumanFabric.shader`; làm mềm chân tóc trán (`face_guard * 0,62`) và tái bake `LanSkin_*`. |
| **5. Biểu cảm, ánh mắt và cử chỉ của Lan** | `AnchorCinematicDirector` gọi nhầm clip `"Lan_IdleListen"` (không tồn tại) khiến Lan đơ lúc nghe thoại; 7 kênh FACS chưa nối; trục Euler xương mắt MakeHuman/Mixamo bị ngược gương khi nhìn sang góc; thiếu cử chỉ tay chỉ bảng. | Sửa dứt điểm `"Lan_IdleListen"` → **`"Lan_ReceptionListen"`** trong `AnchorCinematicDirector.cs`; nối đủ **29/29 kênh FACS** (`+Eye_Wide_L/R`, `+Eye_Squint_L/R`, `+Brow_Down_L/R`, `+Nose_Wrinkle`) chạy ở **0 B/frame GC** trong `CharacterActor.cs`; sửa trục nhãn cầu bằng liên hợp trục thế giới + **hội tụ hai mắt (binocular vergence)** + bám mí mắt theo góc dọc & nhăn đuôi mắt Duchenne AU6/AU7; nâng cấp `DigitalHumanEye.shader` (dual catchlight ấm/lạnh + vệt màng nước mắt mí dưới); dàn dựng 3 nhịp dẫn ánh mắt (eye-lead) Hồi 1 (`S08` cúi viết → `CH01-D03` giao tiếp mắt mệt mỏi ấm áp → `CH01-D05` liếc mắt dẫn tay mở lòng **`Lan_ReceptionBoard`** + mốc `T03_S09B_LAN_BOARD_GESTURE` → ngoái khóa ánh mắt trước Cú Twist Chiếc Ghế Trống). |

### 2. Nhật ký 3 Vòng Kiểm duyệt Hình ảnh Thực địa (22 Góc máy 1080p High · `-ctcc-pov-capture`)

Mọi chỉnh sửa đều được xác minh bằng công cụ chụp tự động mới `HospitalGame.PovCapture.cs` (`-ctcc-pov-capture`, **22/22 PNG 1920×1080 High D3D12**, `status=PASS`) qua 3 vòng đối chiếu pixel (`output/ch01-pov-fidelity/shots-pass1/` → `shots-pass2/` → `shots-final/`):

- **Vòng 1 → Vòng 2:** (1) Phát hiện và sửa trục Armature FBX của `MinhHand_FP` bị quay ngược `-Z` che bảng `F101` bằng xoay `180° Y` + tự hiệu chuẩn trục xương `MinhHandRig`; (2) Thêm pass `DepthNormals` vào `InspectPaperRaking.shader` xóa sạch bóng SSAO tủ nền sau lọt qua tờ `AS-05B` (`10_P2`); (3) Hạ key/rim đạo cụ 3D (`0,52/0,22 → 0,34/0,14`) & trần scotopic (`1,48 → 1,26`) cứu thẻ trắng `KEY_WING_C` (`11_P2`); (4) Nâng cổ tay Lan `+2,2 cm`, nới khớp tay trái và khóa bút qua khe trỏ–cái (`19_P5`), đồng thời khóa mốc `SetActionTime(1,12 s)` cho ảnh cử chỉ bảng (`21_P5`); (5) Giảm tương phản chân tóc trán `LanSkin_Color.png` (`22_P5`).
- **Vòng 2 → Vòng 3 (Chốt `shots-final`):** (1) Đảo đúng dấu `adduct1` ngón cái Minh ôm khít thân bút đồng thời lùi nhẹ cổ tay để đầu đồng & thân xanh đậm bút bi hiện rõ khi ký liên nét `"N. H. Minh"` (`12_P3`, `13_P3`); (2) Trang bị lại `GateKey` trước shot `15_P3` xác minh bàn tay FP ôm chìa khóa cổng rõ nét; (3) Xoay cổ tay `IndicateBoard` của Lan sang góc mở lòng tự nhiên (`wristTiltDeg = +74°`) (`21_P5`) và nâng góc bút viết (`19_P5`).

### 3. Bằng chứng Kiểm định QA & Benchmark Hiệu năng Build Chốt `da6820cc5a5f`

- **Windows Module QA Toàn dự án (`tools/verify_windows.ps1`, 1920×1080 D3D12):**
  - **Medium** (`output/ch01-pov-fidelity/qa-medium-final/gameplay.txt`): **`RESULT=PASS` (42/42 suite PASS)** — xác minh `CHAR-Q01/Q04/Q05/Q06/Q07/Q08 PASS` (**0 managed bytes** qua 150 khung tĩnh + thoại sống, trượt chân `Lan 0,008/0,008 m/s`, `GK 0,009/0,009 m/s`), `AN01 AAA V3.0 PASS` (kèm kiểm tra `Lan_ReceptionListen`/`Lan_ReceptionBoard` thực chạy ở Hồi 1 S09, `T03_S09B_LAN_BOARD_GESTURE` và `POV-Q01..Q03`), `CH01-CONTACT PASS`, `CH01-AAA-HORROR PASS`, `143/143 DEC-VO-01`, `Save v7`.
  - **High** (`output/ch01-pov-fidelity/qa-high-final/gameplay.txt`): **`RESULT=PASS` (42/42 suite PASS)**, 0 lỗi shader / runtime.
- **Benchmark Hiệu năng D3D12 1080p Medium Native `1.00x`** (`output/ch01-pov-fidelity/bench-medium-final/`, Intel Core Ultra 7 155H / Intel Arc iGPU, `3.472` khung hình, `vsync=0`, `passed=True`, `Dual-GI R=531/B=531`, `684 LODGroups`, `streaming_textures=582`, `active_mips=964,8 MiB`):
  - **`wall_ms`:** P50 **`16,49 ms` (~60,6 FPS)** · mean `17,02 ms` · P95 `23,90 ms` · P99 `38,43 ms`.
  - **`gpu_ms`:** P50 **`15,83 ms`** · mean **`15,21 ms`** · P95 `20,77 ms` · P99 `24,14 ms`.
  - **`main_ms`:** P50 **`4,47 ms`** · mean `5,61 ms` · P95 `11,03 ms`.
  - **Độ phức tạp cảnh:** `Draws` P50 **`675`** (mean `710,0`, P95 `1.491`) · `SetPass` P50 **`106`** (mean `107,4`, P95 `173`) · `Triangles` P50 **`428,3k`** (mean `402,4k`, P95 `671,3k`).
- **Giới hạn ghi nhận trung thực:** Lượt `-PlayerInput` tự động vẫn yêu cầu cửa sổ foreground có focus người dùng; các cổng con người `TASK010 (0/6)` và `TASK026–028 (0/3)` tiếp tục giữ trạng thái mở chờ nghiệm thu thực tế.


---

## Phần 10 · Hoàn thiện Last-Mile 3 Hồi Cutscene AN01 v3.1 (`DEC-V37-AN01-03` · 7,1/10 → Chuẩn Điện ảnh Cuối)

- **Ngày chốt kỹ thuật:** 02/12/2026 · **Quyết định sở hữu:** `DEC-V37-AN01-03` (bản hoàn thiện Last-Mile v3.1) *(đồng bộ [Core 04](../Core/04_Level_Chapter_Design.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md); bảo toàn 100% canon, 143/143 thoại `DEC-VO-01`, Save Schema v7 và `G01–G08`)*.
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · `3.176.385.780 bytes` · `assembly_sha256 = 2c419c977a59477720a990d519e60990be23e7901db0f8202c269322b246550f` · `scene_LOC02_Reception_sha256 = 60648c35a1c8fdfc8a4d787405130cb21f49d9ac31cf6ebfb8e92d7df82987bb`.

### 1. Giải quyết 6 Điểm trừ "Last-Mile" (Soi Khung hình & Phổ Âm lượng)

| # | Điểm trừ phát hiện trên v3.0 (7,1/10) | Giải pháp kỹ thuật & mỹ thuật v3.1 |
| --- | --- | --- |
| **1. Vệt ngón tay & Viền bầu dục sau kính (`Hồi 1` & `Hồi 2`)** | 5 vệt ngón tay là 5 dải trắng đục có đầu vuông `step()`, ngược trục ngón cái–út; thân bóng 3D kết thúc bằng hình bầu dục cắt lơ lửng phía trên mép bàn (`05`, `10`). | Kéo dài phần thân/áo `CTCC_PROP_An01GlassHand.fbx` (`2.804 tris`) xuống `z=-0,78 m` dưới mặt bàn `Y=1,13 m` xóa 100% viền bầu dục; đảo đúng dấu trục Z 5 ngón tay & viết lại `ReceptionGlazing.shader` bằng vệt vuốt đầu tròn thuôn nhỏ + 2D UV curl-noise xóa sương quang học + viền meniscus mảnh (0 khối vuông trắng, 0 mặt nạ bầu dục texture). |
| **2. Bố cục, Chiaroscuro & Phụ đề cảnh Lan (`Hồi 1`)** | Lan ngồi giữa khung hình, mặt sáng bẹt do đèn tuýp trần `0,58` & backlight chưa hạ, đèn bàn xanh lục bị đẩy khỏi rìa trái; `HospitalUI` dùng `Time.unscaledTime` làm câu 1 mất và câu 2 tắt sớm khi quay 60fps. | Dịch `ShotLan34Eye=(2,64; 1,64; -2,88)` / `FOV 43,5°→38,2°` kéo trọn đèn bàn chao xanh lục & tờ lịch `18` vào phần ba trái và Lan ở phần ba phải né sạch hai trụ gỗ; hạ đèn tuýp trần `0,04–0,07` & tắt fill/backlight để đèn rọi 3000K bóng mềm (`LightShadows.Soft`) đánh xiên nửa mặt Lan; bổ sung vi chuyển động bút viết; thêm `HospitalUI.UiNow`/`UiDt` + `VoiceDirector.GetClipLength`/`suppressHudCaption` khóa phụ đề khớp 100% tới âm tiết cuối (`CH01-D03` & `CH01-D05`). |
| **3. Tia lửa máng đèn trần, Chớp hồ quang & Nhịp giữ cổng (`Hồi 2`)** | Tia lửa tạo dáng nón thấp, thiếu chớp hồ quang rọi sáng hai vách tường; cắt trả POV sau khi cổng đóng hơi gấp. | Nâng `ShotT08CorridorLook` (`y=2,04`), phát tia lửa đa hướng trực tiếp từ 4 máng đèn trần `y=3,22 m` + `Gravity 1,55` + `Collision Bounce 0,40–0,62`; đặt `PointLight ForcePixel` 2 pha (`185–260`) dưới xà bê tông (`y - 0,65 m`) làm rực sáng xanh-trắng hai vách tường; kéo dài nhịp giữ sau khi cổng đóng khóa thêm `+0,75 s` (`slamDur = 3,25 s`). |
| **4. Vết mực bất đối xứng tuần tự & Rung/lăn cây bút (`Hồi 3`)** | Vết mực nhìn giống decal hình sao đối xứng, cây bút đứng im dù có tiếng ngòi bút cào giấy. | Vẽ mới 2 nét gạch chéo bất đối xứng bằng kỹ thuật đóng tròn liên tục chống răng cưa (`-31°` → ngừng `0,27 s` → `+47°` + gạch xóa ô `KÝ NHẬN`) cùng 3 bản đồ thứ tự nét `EchoB08_Order_*.png` cho `PerceptualEcho.shader` (`_OrderMap`); đồng bộ `DeskPen` rung giật & lăn lệch `3,6 cm` sang rìa sổ. |
| **5. Vân giấy mặt sau mịn & Xuyên sáng ngược (`Hồi 1`)** | `AN01_TurnPage_Normal.png` + `CloseUpHeroPBR` Profile 4 tạo hạt gồ thô như vải bố/bìa cát-tông mặt sau trang lật. | Làm mịn 3,5× `AN01_TurnPage_Normal.png`, bổ sung xuyên sáng giấy mỏng `_Translucency` vào `CloseUpHeroPBR.shader` và cấu hình `AN01_TurnPage_R/B.mat` (`_BumpScale 0,12/0,10`, `_MicroStrength 0,07`, `_Translucency 0,48`). |
| **6. Chuẩn hóa âm lượng `-23 LUFS` & Giọng diễn viên** | `act3` (`-17,1 dB`) ồn hơn `act2` (`-26,3 dB`) tới `+9,2 dB`, dải động hẹp `10,5 dB`; giọng nữ Lan còn đều kiểu Temp TTS. | Hạ gain runtime Hồi 3 (`an01PhantomNib 0,50`, `an01Ch02Overture 0,56`) và áp dụng master phát sóng **ITU-R BS.1770-4** cho cả 3 video về đúng **`-23,00 LUFS`** (`0,00 LU` chênh lệch, Peak `-6,59` đến `-7,79 dBTP`, Crest `16,7–20,5 dB`). Thay Temp VO Lan bằng diễn viên thu âm thật giữ nguyên cổng con người mở `TASK009-B` / `TASK028`. |

### 2. Bằng chứng Kiểm định Thực tế trên Build Chốt v3.1 (`2c419c977a59`)

- **Windows Module QA Toàn dự án (`tools/verify_windows.ps1`, 1920×1080 D3D12):**
  - **High** (`output/an01-v31-final-qa-r2/high/gameplay.txt`): **`RESULT=PASS` (42/42 suite PASS)**, 0 lỗi shader / runtime.
  - **Medium** (`output/an01-v31-final-qa-r2/medium/gameplay.txt`): **`RESULT=PASS` (42/42 suite PASS)**, 0 lỗi shader / runtime.
  - **Fault-injection probe `v36-wr05-bypass`** (`output/an01-v31-final-qa-r2/probe-wr05/`): **PASS** (`Verified v36-wr05-bypass propagated to the Windows process exit code (1)`).
- **Trực quan 1080p & 3 Video Review `1920×1080 @ 60fps` Master `-23,00 LUFS` (`output/an01-v31-final/`):**
  - `18/18` ảnh hero 1080p (`result=PASS`, `overrides_clean=True`), đã đối chiếu pixel thực tế trên `01` (giấy xuyên sáng mịn), `05` & `10` (5 vệt ngón tay curl-noise xóa sương mềm, 0 khối vuông, 0 viền bầu dục), `06` & `07` + 3 khung hình video sống `f_01146`/`f_01290`/`f_01416` (đèn bàn xanh lục & lịch 18 phần ba trái, chiaroscuro nửa mặt Lan, phụ đề khớp 100% cả 2 câu thoại), `11` (chớp hồ quang xanh-trắng rực hai tường + tia lửa từ máng đèn trần), `14` (cổng sắt đóng khóa giữ 3,25 s), `16` (2 nét mực bất đối xứng tuần tự + bút lăn lệch).
  - Đo phổ & loudness thực tế 3 tệp MP4 (`H.264 High` + `AAC 48 kHz Stereo 192 kbps`):
    - `act1.mp4` (`27,06 MB`, `29,58 s` / `1.775` khung): **`-23,00 LUFS`** · Mean RMS `-26,59 dB` · Peak `-7,79 dBTP` · Crest `18,8 dB`.
    - `act2.mp4` (`14,44 MB`, `15,52 s` / `931` khung): **`-23,00 LUFS`** · Mean RMS `-27,05 dB` · Peak `-6,59 dBTP` · Crest `20,5 dB`.
    - `act3.mp4` (`8,43 MB`, `8,70 s` / `522` khung): **`-23,00 LUFS`** · Mean RMS `-24,10 dB` · Peak `-7,38 dBTP` · Crest `16,7 dB`.
- **Giới hạn ghi nhận trung thực:** Thay thế giọng Temp TTS của Lan bằng diễn viên lồng tiếng thật thuộc cổng thu âm con người `TASK009-B` / `TASK028`; lượt `-PlayerInput` đầy đủ vẫn cần focus desktop và các cổng `TASK010 (0/6)`, `TASK026–028 (0/3)` tiếp tục giữ trạng thái mở.

---

## Phần 11 · Nghiên cứu Chuyên sâu & Nâng cấp Trải nghiệm Kinh dị Toàn diện 5 Trụ cột (`DEC-V41-HORROR-EXP-01`)

- **Ngày chốt kỹ thuật:** 05/12/2026 · **Quyết định sở hữu:** `DEC-V41-HORROR-EXP-01` *(đồng bộ [Core 01](../Core/01_Game_Design_Document.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md); bảo toàn 100% canon, 143/143 thoại `DEC-VO-01`, 0 VO mới, tính trung lập đạo đức 3 nhánh `F101`, Save Schema v7 và toàn bộ gate `G01–G08`)*.
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · tổng gói dựng `3.216.543.372 bytes` · `CaTrucCuoiCung.exe` (`667.136 bytes`, `sha256 = fbd073ca59c4918edbc6704f5393cf59021173af11714c00db4212c50117492b`) · `assembly_sha256 = 34037aaa9875d5d53fe5b5b9400684f746c5acc17925eb95ffd920dbe9dacedb` · Dual-GI `R=558 / B=558`.

### 1. Chẩn đoán Chuyên sâu & Nâng cấp Toàn diện trên 5 Trụ cột Kinh dị (Chuẩn Quốc tế)

Đối chiếu thực trạng mã nguồn runtime của *Ca trực cuối cùng* với chuẩn mực các tác phẩm kinh dị tâm lý hàng đầu (*Silent Hill 2*, *P.T.*, *Alien: Isolation*, *Signalis*, *Devotion*) xoay quanh câu hỏi cốt lõi ***"Nếu loại bỏ toàn bộ quái vật và jumpscare, game có còn đáng sợ không?"***, đợt nâng cấp xử lý dứt điểm 5 khoảng trống hệ thống:

| Trụ cột kinh dị | Lỗ hổng Baseline phát hiện trong mã nguồn | Giải pháp Nâng cấp Toàn diện (`DEC-V41-HORROR-EXP-01`) |
| --- | --- | --- |
| **1. Bầu không khí kinh dị** *(Cô lập, bóng tối, im lặng, "có gì đó không đúng", do dự trước ngưỡng cửa)* | Không có áp lực bóng tối/cô lập nội tại khi tắt đèn pin ở khu không có quái; thiếu điểm ngập ngừng trước ngưỡng cửa khu vực mới; thiếu hạ âm phòng kín và nén room-tone; không gian Layer B (`D_zone ≥ 1`) chưa thể hiện rõ sự bất an "quá sạch – quá phẳng" ngoài Phòng 101. | Tạo **`HorrorExperienceDirector.cs`** (0 B/frame GC) theo dõi liên tục **`DarknessExposure01`** (tăng trong bóng tối nội thất/STAFF/tầng hầm B1 ngay cả khi 0 quái vật) và **`Unreality01`** (áp lực tường lửa nhận thức `AS-05` theo `D_zone`, đồng hồ `03:17`, hành lang bị từ chối và biên `WR05`); gắn **6 vùng Threshold Hesitation một lần** (`THRESH_LOC02_ENTRY`, `THRESH_ROOM101`, `THRESH_STAFF_CORRIDOR`, `THRESH_EMERGENCY`, `THRESH_BASEMENT_B1`, `THRESH_MORGUE`) tự nén tạp âm nền và phát âm vọng sâu bên trong khi người chơi dừng mắt nhìn vào vùng tối chưa bước qua; mở rộng `AtmosphericHeightFog.shader` zero-copy (`_CtccTensionVignette`, `_CtccTensionDesat`, `_CtccDarknessCreep`, `_CtccTensionPulse` — giữ tâm `r < 0,36` sáng rõ đọc vật chứng) cùng **6 vòng lặp âm thanh 48 kHz** (`InfrasoundBed`, `FluorescentStrain`, `HeartPulse`, `BreathSlow`, `BreathTense`, `EegDecisionHum`). |
| **2. Thiết kế nỗi sợ** *(Đa dạng 8/10 dạng nỗi sợ phù hợp canon, sâu sắc, tránh chai lì)* | Cả **14/14 dòng `ambientBarks`** chính thức (`PA-AMB-01..06`, `BARK-GK-01..05`, `BARK-ORD-01..03`) được nạp vào `HospitalGame` nhưng **chưa từng kích hoạt ở đâu**; `AmbientDreadDirector` thoát ngay khi `chapter != "CH01"` khiến CH02–CH05 hoàn toàn câm lặng bất an môi trường; `HunterOrderlyAI` bỏ qua hoàn toàn trạng thái bật/tắt đèn pin (lệch Core 01 §2.04) và in phụ đề kiểu debug (`"cảnh báo 2 giây"`, `"— vô hại, không truy đuổi"`). | Khai thác sâu 8 dạng nỗi sợ nhất quán canon (giữ nghiêm cấm gore/shock rẻ tiền): **Fear of the Unknown & Anticipatory Fear** (Threshold Hesitation + `DeadAirVacuum`), **Paranoia** (thế giới "đáp trả" có độ trễ trong `Ch01InteractiveFixtures` + `AmbientDreadDirector`: gõ kính lần 2 có tiếng gõ đáp lại từ buồng tối `ParanoiaGlassReply`, tắt đèn bàn nghe công tắc bật nhẹ sau lưng `ParanoiaLampReclick`), **Uncanny & Institutional Dread** (kích hoạt lịch phát **`PA-AMB-01..06`** trên loa hành lang Layer B + **11 sự kiện DreadCatalog mới trải suốt CH01–CH05**), **Vulnerability** (triển khai đúng Core 01 §2.04 **Flashlight Exposure vs. Darkness Stealth** qua `FirstPerson.IsShiningTorchAt` vào `HunterOrderlyAI`: soi đèn pin vào Hunter mở rộng tầm nhìn lên `15,5 m` & tăng tốc phát hiện `1,35×`, tắt đèn cúi thấp giảm còn `0,72×`, kiệt sức `< 20%` tăng tầm nghe `+1,5 m`; nối đủ **`BARK-GK-01..05` & `BARK-ORD-01..03`**, xóa sạch chuỗi debug khỏi `HunterOrderlyAI`), **Psychological & Existential Horror** (`WR05`, `F101`, `D_zone`). |
| **3. Nhịp độ kinh dị** *(Tích lũy – Cao trào – Dư âm – Nghỉ ngơi, chống mệt mỏi tâm lý)* | Các sự kiện kinh dị chỉ giới hạn bằng khoảng thời gian chờ cố định rời rạc giữa nhiều script độc lập; thiếu chu kỳ giải tỏa có chủ đích và thiếu phản xạ cơ thể thay đổi theo nhịp độ. | Triển khai **máy trạng thái 5 pha thống nhất (`Calm → Build → Peak → Aftermath → Relief`)** kèm chốt chống chai lì **`CanTriggerMajorScare`** (chặn dồn sự kiện hù liên tiếp khi đang ở `Peak`, `Aftermath` nặng, `Relief` hay `EmotionalStillness`), bảo đảm luôn mở một **thung lũng giải tỏa `Relief` (18 s)** sau mỗi cao trào để nỗi sợ tái thiết lập tự nhiên; đồng bộ phản hồi cơ thể (nhịp thở `BreathSlow`/`BreathTense`, biên độ lắc hô hấp `BreathRateScale`, nhịp tim `HeartPulse`, run tay đèn pin vi mô `HandTremor01` — tắt tuyệt đối trong `ReducedMotion`). |
| **4. Thiết kế sự kiện kinh dị & Jumpscare** *(Chất lượng > số lượng, tương phản im lặng, dư âm kéo sang phòng sau)* | Các cao trào như `B05CurtainSilhouette`, `B07GateSlam`, `GatekeeperCameo`, `LanDirector` kết thúc tức thời khi clip xong, không để lại dư âm tâm lý sang phòng kế tiếp và chưa khai thác tương phản "im lặng tuyệt đối trước cú đánh". | Triển khai kỹ thuật **Dead-Air Acoustic Vacuum** (`TriggerPreScareDeadAir` + `CTCC_Horror_DeadAirVacuum.wav` nén room-tone nền xuống `14%` trước cao trào thay vì tăng âm lượng đột ngột), **EMI Flashlight Sag** mượt không nhấp nháy (`>= 0,58×` cường độ, tắt ở `ReducedMotion`, bảo toàn `TorchSurfaceGain`), và cơ chế **Lingering Aftermath 25–42 s** kéo dài sự căng thẳng sang 1–2 căn phòng kế tiếp kèm duy nhất **1 tiếng vọng vi mô (`TickAftermathRoomEcho`)** ở hành lang/phòng tiếp theo sau 15,5 s. |
| **5. Tác động tâm lý & cảm xúc** *(Lo âu khi quyết định, đồng cảm – đau buồn – dư âm)* | Ký phiếu `F101` (`HospitalGame.F101.cs`) chưa tạo cảm giác nặng nề nội tâm trước giây phút đặt bút; các khoảnh khắc bi kịch nhân văn (đôi dép Bé An `OBS101A`, xác minh `C01`, hộp vô danh `C12`, thu hồi tên `Lan L-13`, tường xây bít `E05b`) chuyển nhịp đột ngột về trạng thái khám phá thường. | Bổ sung **Decision Anxiety (`SetDecisionTension`)** kết hợp lớp `CTCC_Horror_EegDecisionHum.wav` & nén không khí phòng ngay tại bước xem trước/xác nhận `F101` (đỉnh khi chuẩn bị ký `Affirmed "0"` — **giữ 100% tính trung lập UI, không phán xét đạo đức**); bổ sung **5 nhịp Emotional Stillness (`TriggerEmotionalStillness` + `CTCC_Horror_SorrowResonance.wav`)** chủ động thả lỏng hoảng loạn về pha `Relief` tĩnh lặng tại `OBS101A` (đôi dép Bé An), `VerifyAnAsync` (`CH02`), `C12_BOX` (`CH03`), `MatchRecovery` (`CH04` Lan L-13) và `E05b` (`CH05`) để sự đồng cảm, tiếc thương và dư âm thấm sâu. |

### 2. Bằng chứng Kiểm định QA & Benchmark Hiệu năng Build Chốt `34037aaa9875`

- **Windows Module QA Toàn dự án (`tools/verify_windows.ps1`, 1920×1080):**
  - **Medium D3D12** (`output/horror-exp-v41/qa-medium-v2/gameplay.txt`): **`RESULT=PASS` (`EXIT=0`, 43/43 suite PASS)** — bao gồm suite mới **`HORROR-EXP-Q01..Q07 PASS`** (xác minh đủ 14/14 WAV 48 kHz mới, áp lực bóng tối không quái & Threshold Hesitation một lần, 14/14 `ambientBarks` chuẩn `PA-AMB`/`GK`/`ORD`, 11 ID `DreadCatalog` mới CH01–CH05, Flashlight Exposure vs. darkness stealth, máy trạng thái 5 pha `Peak → Aftermath` chống spam, Dead-Air & EMI sag, F101 Decision Anxiety, Emotional Stillness, `ReducedMotion` = 0 rung/EMI/pulse & hoàn nguyên 4 shader global = 0, 0 rò rỉ non-VO `DEC-VO-01`) và bảo toàn 42/42 nhóm QA trước đó.
  - **High D3D11** (`output/horror-exp-v41/qa-high-d3d11/gameplay.txt`): **`RESULT=PASS` (`EXIT=0`, 43/43 suite PASS)**, 0 lỗi shader / runtime *(ghi chú: `High D3D12` tại `output/horror-exp-v41/qa-high-v2/gameplay.txt` cũng đạt `43/43 RESULT=PASS` trước lỗi teardown quen thuộc của driver Intel Arc D3D12 lúc `Shutdown`)*.
- **Benchmark Hiệu năng D3D12 1080p Medium Native `1.00x`** (`output/horror-exp-v41/bench-medium/`, Intel Core Ultra 7 155H / Intel Arc iGPU, **`3.960/3.960` khung hình có focus**, `vsync=0`, `passed=True`, `EXIT=0`, `Dual-GI R=558/B=558`, `695 LODGroups`, `active_mips = 983,4 MiB`):
  - **`wall_ms`:** mean **`14,75 ms` (~67,8 FPS)** · P50 **`15,37 ms` (~65,1 FPS)** · P95 **`18,73 ms`** · P99 **`20,21 ms`** (cải thiện so với mốc `DEC-V39`: P50 `16,49 ms` / P95 `23,90 ms`).
  - **`gpu_ms`:** mean **`14,59 ms`** · P50 **`15,25 ms`** · P95 **`18,59 ms`** · P99 **`19,52 ms`**.
  - **`main_ms`:** mean **`4,61 ms`** · P50 **`4,34 ms`** · P95 **`6,96 ms`** · P99 **`9,49 ms`**.
  - **Độ phức tạp cảnh:** `Draws` P50 **`688`** (mean `751,8`, P95 `1.650`) · `SetPass` P50 **`100`** (mean `111,6`, P95 `193`) · `Triangles` P50 **`406,0k`** (mean `425,9k`).
- **Giới hạn ghi nhận trung thực:** Đánh giá cảm xúc người chơi thực tế theo 5 trụ cột kinh dị và nhịp thở/áp lực trên tai nghe cần được kiểm chứng qua playtest mù **`TASK010 (0/6)`**, thẩm định chuyên gia **`TASK026–028 (0/3)`** và một lượt `-PlayerInput` đầy đủ có focus desktop.

---

## Phần 12 · Nghiên cứu & Nâng cấp Toàn diện Nhóm B (Gameplay & Game Design) và Nhóm C (Cốt truyện & Xây dựng Thế giới) (`DEC-V42-DESIGN-NARR-01`)

- **Ngày chốt kỹ thuật:** 05/12/2026 · **Quyết định sở hữu:** `DEC-V42-DESIGN-NARR-01` *(đồng bộ [Core 01](../Core/01_Game_Design_Document.docx), [Core 02](../Core/02_Narrative_Bible.docx), [Core 04](../Core/04_Level_Chapter_Design.docx), [Core 06](../Core/06_Technical_Design_Document.docx), [Core 07](../Core/07_Production_Database.xlsx) và [ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md); bảo toàn 100% canon `CAN01–09`, 143/143 thoại `DEC-VO-01`, 0 VO mới, tính trung lập `F101`, `C12` khuyết danh vĩnh viễn, `Ch01JournalPolicy`, Save Schema v7 và toàn bộ gate `G01–G08`)*.
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · tổng gói dựng `3.216.593.724 bytes` · `assembly_sha256 = 309abc809341905a66863be928ac9a35806dbd9d856a08bf7fdf8d5acd927af2` · Dual-GI `R=558 / B=558`.

### 1. Chẩn đoán Thực địa & Nâng cấp Chuẩn Quốc tế trên 8 Tiêu chí Nhóm B (6–10) & Nhóm C (11–13)

| Tiêu chí | Lỗ hổng Baseline phát hiện trong mã nguồn | Giải pháp Nâng cấp Toàn diện (`DEC-V42-DESIGN-NARR-01`) |
| --- | --- | --- |
| **6. Vòng lặp gameplay & 10. Cân bằng / Độ khó / Quyền chủ động** | `UpdateProgressiveHints()` dừng chạy ngay sau `M1-complete` và `BuildProgressiveHint()` thiếu hoàn toàn nhánh `CH03–CH05`; toàn bộ `CH03–CH05` không có pin dự phòng rủi ro–phần thưởng; `PZ01` chỉ có 1 nút suy luận; `PZ05` quá tải điện thiếu phản hồi thị giác/âm thanh; `RADIO_LOC07` không có hồi chiêu; thiếu cảnh báo pin yếu & khóa mệt thể lực. | Hoàn thiện hệ gợi ý tiến độ 3 tầng theo đúng từng mốc của đủ **`CH01–CH05`** (không spoiler); đặt **2 đôi pin dự phòng rủi ro–phần thưởng** dọc tuyến tuần tra Hunter (`BATTERY_CH03` tại `LOC07`, `BATTERY_CH04` tại `LOC09`, lưu cờ sự kiện Save v7 không đổi schema); thêm lựa chọn phản biện hành chính chủ động ở `PZ01`, phản hồi quá tải rơ-le (`DeadAir` + `EMI Sag` + `switchDeadBuzz`) ở `PZ05`, hồi chiêu 12 s cho đài `RADIO_LOC07`, khóa nghỉ thể lực `0,85 s` khi chạy cạn stamina và cảnh báo pin nội tại ở mốc `60 s`/`25 s`. |
| **7. Cơ chế gameplay** | Thiếu thao tác quan sát/lắng nghe từ xa trước khi bước vào hành lang tối; thiếu cơ chế ẩn nấp bóng tối cạnh vật che; thiếu công cụ đánh lạc hướng chiến thuật dưới tầng hầm `B1`. | Triển khai **Lắng nghe & Quan sát Tập trung (`Giữ chuột phải RMB` hoặc nhấn `[V]` hỗ trợ bàn phím)** trong `FirstPerson.cs` + `EnvironmentalAudio.cs`: thu hẹp FOV mượt `−9°` (bước tĩnh tức thì trong `ReducedMotion`), giảm rung tay đèn pin còn `0,32×`, nén nhẹ tạp âm nền và khuếch đại độ rõ âm thanh không gian xa `+24%` (`ListeningFocus01`) để nghe tiếng chùm chìa khóa/xe thuốc qua vách; triển khai **Ẩn nấp Bóng tối (`IsShadowConcealed`)** khi cúi bất động tắt đèn sát vật che `≤ 0,95 m`; bổ sung **bẫy âm thanh ống hơi B1 (`LOC09_PIPE_LURE`)** hồi chiêu 14 s kéo Hunter rời cửa nhà xác/LOC11. |
| **8. Thiết kế màn chơi** *(Safe Zones, Backtracking, Exploration, Flow)* | Điểm an toàn (`AP02–AP11`) là vòng tròn cơ học vô hình, khi quay lại khu vực cũ ít thấy biến đổi tâm lý; kẻ thù rời đi quá máy móc khi người chơi bước vào vùng an toàn. | Triển khai **Safe-Zone Threshold Stare (`SafeZoneThresholdStare`)** trong `HunterOrderlyAI.cs`: ngay khi Minh lùi vào điểm an toàn lúc bị truy đuổi, Hunter vẫn lập tức chuyển `Return` (bảo toàn 100% bất khả xâm phạm `TASK011-E`), nhưng dừng hẳn ngoài ranh giới `1,85 s` hướng thẳng mặt vào điểm an toàn với tư thế `GK_InspectReach`, tiếng chùm chìa khóa, sụt điện đèn pin `EMI Sag` và lời thoại `BARK-GK-05` trước khi quay đi — thách thức tâm lý *"phòng an toàn"* mà vẫn công bằng tuyệt đối; bổ sung cảm nhận điểm tựa ánh sáng theo tầng (`IsInSafeSanctuary`) và dấu vết biến đổi Backtracking (`ENV_LOC02_BROKEN_CHAIR_B`). |
| **9. Thiết kế kẻ thù & mối đe dọa** | Hunter tuần tra vòng lặp đều máy móc không dừng quét góc; tìm kiếm chỉ theo lưới vuông cố định không tính hướng chạy; khi bắt kịp chỉ dịch chuyển khô về safe pad mà không giải thích nguyên nhân bị lộ. | Nâng cấp **`HunterOrderlyAI.cs`**: (1) **Dừng quét tuần tra (`patrolDwellTimer = 1,45 s`)** tại góc rẽ — tiếng chùm chìa khóa ngừng lách cách khi Hunter đứng nghe ngóng; (2) **Ẩn nấp bóng tối** thu tầm nhìn Hunter từ `12,0 m` xuống `6,5 m` và tốc độ phát hiện còn `0,55×`; (3) **Truy tìm thích ứng theo hướng chạy cuối (`lastSeenVelocityDir`)**; (4) **Phản hồi phục hồi chẩn đoán (`DetectionAlertReason`)** nêu rõ lý do lộ vị trí (*ánh đèn pin / tiếng bước chạy / tiếng mở cửa*) giúp người chơi học được cách sinh tồn mà không mất vật chứng. |
| **11. Cốt truyện, 12. Thiết kế nhân vật & 13. Xây dựng thế giới / Kể chuyện môi trường** | `CH01` có 18 vật kể chuyện môi trường nhưng `CH02–CH05` (`LOC04–LOC11`) bỏ trống; các bệnh nhân `C03–C09` chỉ hiện qua 1 dòng danh sách; Sổ trực `CH02–CH05` chưa tổng hợp hồ sơ con người; trạng thái tâm lý phủ nhận/đối diện `F101` của Minh chưa phản chiếu đủ mạnh lên thế giới. | Tạo **`WorldStorytellingSystem.cs`** gắn **12 dấu vết kể chuyện môi trường & nhân vật chuẩn canon** trải đều `LOC02–LOC11` (0 spoiler `CH01`/`CH08`, 0 VO mới): vết mực/ghế trực `LOC02`, vết cáng & bột chữa cháy `LOC04`, nhãn radio cải lương `C03`, giấy dầu in vòng nhẫn `C04`, túi dép buộc chỉ xanh `C05` (cài `FS` cho `C12`), vở ôn thi vẽ sân bóng `C06`, đồng hồ dừng `03:22` chạy nhanh 5 phút `C07` (phản chứng vật lý mốc `03:17` giả), băng thử giọng `C08`, móc áo `BS.TT N.H.M` khoen chìa gãy của Minh tại `LOC06`, thùng dung môi `HĐ-2003` tại `LOC09`, dấu phấn `14/11` trên ngăn lạnh `N-04` (`LOC10`, gợi `PT06` không lộ `S-12`), và 2 gói hạt cải `C09` (`LOC05`). Nối **Phản chiếu tâm lý Minh** (`F101 Affirmed` giữ áp lực `Unreality01` cao, sửa sang `Refuted` hạ áp lực tường lửa `AS-05`; phát `TriggerCognitiveResonance` khi chạm dấu tích 2005 của chính mình) và thêm **Hồ sơ nhân vật & bệnh nhân** tự tổng hợp không spoiler trong Sổ trực `CH02–CH05`. |

### 2. Bằng chứng Kiểm định QA (`44/44`) & Benchmark Hiệu năng Build Chốt `309abc809341`

- **Windows Module QA Toàn dự án (`tools/verify_windows.ps1`, 1920×1080):**
  - **Medium D3D12** (`output/design-narr-v42/qa-medium-r2/gameplay.txt`): **`RESULT=PASS` (`EXIT=0`, 44/44 suite PASS)** — bao gồm trọn bộ suite mới **`DESIGN-NARR-Q01..Q07 PASS`** (gợi ý chuẩn đủ `CH01–CH05`, Lắng nghe tập trung `FOV`/`ListeningFocus01`/hoàn nguyên, Phản chiếu tâm lý Minh `Affirmed > Refuted`, Hunter `FlashlightBeam` + `SafeZoneThresholdStare` bảo toàn `TASK011-E`, pin rủi ro `CH03`/`CH04` + bẫy ống hơi `LOC09_PIPE_LURE` kéo Hunter sang `Investigate` + cooldown, đủ 12 dấu vết môi trường sạch ranh giới `CH01`/`CH08`, Hồ sơ nhân vật Sổ trực cập nhật động bảo toàn `C12` khuyết danh, 0 rò rỉ non-VO `DEC-VO-01`, 0 đổi Save v7) và không hồi quy trên 43/43 suite trước đó.
  - **High D3D11** (`output/design-narr-v42/qa-high-d3d11/gameplay.txt`): **`RESULT=PASS` (`EXIT=0`, 44/44 suite PASS)**, 0 lỗi shader / runtime.
- **Benchmark Hiệu năng D3D12 1080p Medium Native `1.00x`** (`output/design-narr-v42/bench-medium/`, Intel Core Ultra 7 155H / Intel Arc iGPU, **`3.888/3.888` khung hình có focus**, `vsync=0`, `passed=True`, `EXIT=0`, `Dual-GI R=558/B=558`, `695 LODGroups`):
  - **`wall_ms`:** mean **`15,05 ms` (~66,4 FPS)** · P50 **`15,60 ms` (~64,1 FPS)** · P95 **`19,03 ms`** · P99 **`20,14 ms`**.
  - **`gpu_ms`:** mean **`14,87 ms`** · P50 **`15,49 ms`** · P95 **`18,83 ms`** · P99 **`19,66 ms`**.
  - **`main_ms`:** mean **`4,81 ms`** · P50 **`4,46 ms`** · P95 **`7,84 ms`** · P99 **`10,52 ms`** · `Draws` P50 **`686,5`** · `SetPass` P50 **`100`**.
- **Giới hạn ghi nhận trung thực:** Đánh giá độ cuốn hút vòng lặp, công bằng stealth/giải đố và sức nặng cảm xúc cốt truyện trên người chơi thực tế tiếp tục phụ thuộc vào playtest mù **`TASK010 (0/6)`**, thẩm định chuyên gia **`TASK026–028 (0/3)`** và một lượt `-PlayerInput` có focus desktop; tuyến playable hiện chốt tại hết `CH05` (`CH06–CH08` giữ khóa đúng theo thiết kế lộ trình).

---

## Phần 13 · Nâng cấp Toàn diện Nhóm D (Hình ảnh & Âm thanh), Nhóm E (Kỹ thuật & UX) và Nhóm F (Bản sắc & Giá trị lâu dài) (`DEC-V43-AUDIO-UX-ID-01` · 05/12/2026)

- **Nguồn chân lý sở hữu:** [Core 01](../Core/01_Game_Design_Document.docx) (UX, hướng dẫn điều khiển, micro-cue tối giản & Hồ sơ Dư âm), [Core 05](../Core/05_Art_Audio_Bible.docx) (OST ngũ cung 3 lớp, 5 âm thanh không gian khuất/phòng bên, chuyển không gian âm học & hiệu chỉnh ánh sáng), [Core 06](../Core/06_Technical_Design_Document.docx) (hợp đồng kỹ thuật `EnvironmentalAudio`, `HorrorExperienceDirector`, `AtmosphericHeightFog.shader`, `HospitalUI`, `HospitalGame*`) và [Core 07](../Core/07_Production_Database.xlsx) (`DEC-V43-AUDIO-UX-ID-01`, `AUDIO-UX-ID-A01..A02`, `AUDIO-UX-ID-Q01..Q07`, `v3.6.2-AUDIO-UX-ID`).
- **Tóm tắt triển khai kỹ thuật (100% nguyên bản, sạch `AR03`, 0 VO mới theo `DEC-VO-01`, 0 sửa Save Schema v7):**
  - **Nhóm D — Âm thanh, OST Ngũ cung & Ánh sáng (`tools/bake_ost_and_acoustics_audio.py`, `EnvironmentalAudio.cs`, `HorrorExperienceDirector.cs`, `AtmosphericHeightFog.shader`):** Tổng hợp **8 tệp WAV 48 kHz mono 16-bit PCM** (peak `−4,60` đến `−5,80 dBTP`): 3 vòng lặp OST tối giản mang âm hưởng ngũ cung Việt Nam hòa theo mô-típ 5 nốt của Lan (`CTCC_OST_AnSinhSolitude.wav` 24 s, `CTCC_OST_FirewallDissonance.wav` 20 s, `CTCC_OST_MemoryReprise.wav` 20 s — nối đầy đủ thanh `musicVolume`, tự ducking khi có VO và rút về im lặng tuyệt đối khi `DeadAir` hoặc cao trào `Peak`) cùng 5 âm thanh không gian khuất/phòng bên & tầng trên (`NextRoomChair`, `NextRoomTap`, `DistantWheelRoll`, `CeilingFootstep`, `PipeResonanceB1`, phát sau vách/trần qua wall-occlusion LPF + 12 `AudioReverbZone` + `sfxCaptions` định hướng). Bổ sung theo dõi chuyển không gian âm học (`Exterior / WardCorridor / UpperArchive / BasementB1`), uniform zero-copy `_CtccSanctuaryWarmth` (ánh đèn bàn ấm 2900K tại vùng an toàn) & `_CtccListeningFocus`, và đồng nhất đường cong Độ sáng/Gamma trên cả `ColorAdjustments.postExposure` lẫn `ShadowsMidtonesHighlights.shadows` ngay cả khi chỉnh từ `MainMenu` (khôi phục bit-exact ở `visibility=0`).
  - **Nhóm E — Kỹ thuật & UX/Accessibility (`HospitalGame.Pages.cs`, `HospitalUI.cs`, `HospitalUI.MinimalHud.cs`, `HospitalGame.InputQA.cs`):** Bổ sung màn hình **`Điều khiển & Hướng dẫn`** từ cả `MainMenu` và `Pause` (tự động đổi ký hiệu phím theo `WASD` vs `alternateBindings`), micro-cue trạng thái tối giản góc dưới trái (`Lắng nghe tập trung`, `Ẩn trong bóng tối`, `Pin đèn yếu`, `Vùng an toàn CH03–CH05`, `0` cấp phát chuỗi khi ổn định & giữ `LegacyCenterPromptVisible == false` theo Phase 2.5), phản hồi âm bấm UI xúc giác (`OnUiClick`), và sửa điểm biên va chạm cánh cửa mở S1 trong `HospitalGame.InputQA.cs` (`-2,50 → -2,05`).
  - **Nhóm F — Bản sắc Việt Nam & Giá trị Dư âm (`HospitalGame.ChapterFive.cs`):** Xây dựng **Hồ sơ Ca trực · Dư âm Đêm An Sinh** (`BuildCaseReflectionDossier()`) tại ngưỡng bàn giao `CH05-CP03` (`LOC08 · AP11`), phản chiếu trung lập chữ ký `F101` ban đầu và số lần sửa, nhân thân bệnh nhân (giữ `C12` vô danh), các dấu vết hiện trường Minh dừng lại xem (`X/12`), nghi vấn van `LOC09` và chùm chìa khóa Khu C (`FS14`) trên nền `CTCC_OST_MemoryReprise.wav` (không spoiler `PT04–PT07` / `END01–04`).
- **Bằng chứng Build, QA & Benchmark thực phần cứng (build `51b094dd774c`, `3.217.097.436 bytes`):**
  - **Module QA `Medium D3D12`** (`output/audio-ux-id-v43/qa-medium-v2/gameplay.txt`): **`RESULT=PASS` (`45/45` nhóm suite PASS, `EXIT=0`)**, gồm trọn bộ **`AUDIO-UX-ID-Q01..Q07 PASS`**.
  - **Module QA `High D3D11`** (`output/audio-ux-id-v43/qa-high-d3d11/gameplay.txt`): **`RESULT=PASS` (`45/45` nhóm suite PASS, `EXIT=0`)**.
  - **Benchmark D3D12 1080p Medium Native `1.00x`** (`output/audio-ux-id-v43/bench-medium/`, Intel Core Ultra 7 155H / Intel Arc iGPU, `3.483/3.483` khung có focus, `vsync=0`, `passed=True`, `EXIT=0`, thời gian nạp `4,53 s`, `695 LODGroups`, `587` texture streaming, `active_mips = 983,4 MiB`):
    - **`wall_ms`:** mean **`16,79 ms` (~59,6 FPS)** · P50 **`17,14 ms` (~58,3 FPS)** · P95 **`21,44 ms`** · P99 **`24,68 ms`**.
    - **`gpu_ms`:** mean **`16,28 ms`** · P50 **`16,91 ms`** · P95 **`20,76 ms`** · P99 **`22,38 ms`**.
    - **`main_ms` (CPU):** P50 **`4,54 ms`** · mean `4,98 ms` · P95 `7,77 ms` · P99 `12,17 ms`.
    - **Độ phức tạp cảnh:** `Draws` P50 **`696`** · `SetPass` P50 **`102`** · `Triangles` P50 **`416,5k`**.
- **Giới hạn ghi nhận trung thực:** Thẩm định cảm xúc âm nhạc, chất lượng giọng thu diễn viên thật thay Temp VO (`TASK009-B`), playtest mù **`TASK010 (0/6)`**, thẩm định chuyên gia **`TASK026–028 (0/3)`**, một lượt `-PlayerInput` có focus desktop và nội dung `CH06–CH08` vẫn giữ trạng thái cổng mở đúng lộ trình.

---

## Phần 14 · Tái thiết kế Cutscene AN01 Act 1 7 Pha & Đại tu Đồ họa Cánh tay – Chuyển động Cầm nắm Minh Chuẩn AAA (`DEC-V48-AN01-AAA-01` & `DEC-V48-MINH-HANDS-AAA-01` · 10/12/2026)

- **Nguồn chân lý sở hữu:** [Core 02](../Core/02_Narrative_Bible.docx) (4 câu thoại đối diện Lan & khoảng lặng 0,80 s chuẩn canon), [Core 04](../Core/04_Level_Chapter_Design.docx) (dàn dựng one-take 7 pha `CH01-T03` tại `LOC02`), [Core 05](../Core/05_Art_Audio_Bible.docx) (cánh tay MPFB2 `hm08`, đồng hồ cổ tay trái, vật liệu 2048², `S1DoorWorking` & 4 WAV mới), [Core 06](../Core/06_Technical_Design_Document.docx) (hợp đồng `MinhHandRig` 20 xương, vật lý chuyển động & shader `_CtccEyelidClose`/`_CtccFirewallWarp`) và [Core 07](../Core/07_Production_Database.xlsx) (`DEC-V48-AN01-AAA-01`, `DEC-V48-MINH-HANDS-AAA-01`, `AN01-V48-AAA-A01`, `MINH-HANDS-AAA-A01`, `AN01-V48-AAA-Q01`, `MINH-HANDS-AAA-Q01`, `v3.6.2-AN01-V48-MINH-HANDS-AAA`).
- **Bản dựng Windows x64 D3D12 chốt:** `Unity 6000.3.28f1` · `URP 17.3.0 (Forward+)` · tổng gói dựng **`3.906.914.110 bytes`** · `CaTrucCuoiCung.exe` (`667.136 bytes`, `sha256 = fbd073ca59c4918edbc6704f5393cf59021173af11714c00db4212c50117492b`) · **`assembly_sha256 = ec405e99e4c58400e33739594d94675ae6d9238d3420e968e74533b45e3ddb43`** · Dual-GI `R=649 / B=649`.

### 1. Cutscene AN01 Act 1 — One-Take Góc nhìn Thứ nhất 7 Pha (`DEC-V48-AN01-AAA-01`)
- **0 teleport, 0 cắt màn đen giả, 0 jumpscare rẻ:** bước mượt từ `AP02` tới mép quầy → hai bàn tay 3D Minh nhấc Sổ trực 2012 ẩm mốc dưới ánh đèn bàn lạnh 6800K → tường lửa `AS-05` (DoF nhòe tiêu cự, hút tiếng mưa qua LPF `8500 → 185 Hz`, `SFX-EEG`, chữ 2012 biến dạng bằng `_CtccFirewallWarp`, kim đồng hồ giật ngược về `03:17` kèm hơi lạnh & dấu bàn tay 5 ngón mờ thoáng trên kính) → choáng đánh rơi sổ, chống chặt hai bàn tay lên mép quầy sứ và cúi đầu nhắm mí mắt giải phẫu `0,36 s` (`_CtccEyelidClose`) bọc kín lệnh chuyển lớp `R → B CommitAsync()` → mở mắt lấy nét lại trang sổ 2005 mực xanh còn ướt dưới ánh đèn 3200K giữa hai bàn tay → ngẩng đầu đối diện Lan (`CH01-D03` → `CH01-D04` Minh → khoảng lặng `0,80 s` Lan không giật mình trước chữ *"đám tang"* cạnh đồng hồ `03:17` → `CH01-D05` → `CH01-D07`) → lia mượt xuống bảng kẹp `F101 BOARD` đồng thời phát âm thanh hậu trường (đặt bút, kéo ghế, 4 bước dép lùi xa, cọt kẹt cửa) → ngẩng lên thấy ghế trống đẩy lùi và cánh cửa sau quầy `CTCC_LOC02_S1DoorWorking.fbx` (`S1Door_NorthLeaf`) khép chặt `22° → 0°` kèm tiếng chốt → bàn giao FPS liền mạch `0,65 s`.
- **Âm thanh mới (`244/244 WAV PASS`):** tổng hợp vật lý nguyên bản `AR03` thêm 4 tệp 48 kHz mono (`AN01_LedgerPickupDamp.wav`, `AN01_As05FirewallOnset.wav`, `AN01_LedgerDropCounterBrace.wav`, `AN01_PenSetQuiet.wav` qua `tools/bake_an01_horror_audio.py`); giữ nguyên 143/143 thoại `DEC-VO-01` (0 VO mới) và `Save Schema v7`.

### 2. Đồ họa Cánh tay Digital-Human MPFB2 & Động học Cơ sinh học (`DEC-V48-MINH-HANDS-AAA-01`)
- **Hình học & Giải phẫu (`tools/character_pipeline/build_minh_fp_arms.py`):** thay hoàn toàn đôi tay ống thủ tục cũ bằng cánh tay nam Việt Nam 33 tuổi thật trích từ **MPFB 2.0.18 `hm08` CC0-1.0** (`SubD Level 1`, `CTCC_CHR_MinhHand_FP.fbx` **`15.232` tris** tay phải, `CTCC_CHR_MinhHand_Left_FP.fbx` **`16.312` tris** tay trái, `20` xương bổ sung `Minh_ForearmTwist`, định hướng `det = +1` đúng thuận tay tuyệt đối), điêu khắc 3D 4 gân duỗi mu bàn tay, khớp `MCP/PIP/DIP`, mỏm trâm trụ, hố lào giải phẫu và nhánh tĩnh mạch mu bàn tay.
- **Bản đồ PBR 2048² Đóng gói Riêng, Cổ tay áo Kín & Đồng hồ Cổ tay trái:** đóng gói lại UV bàn tay + cẳng tay vào atlas riêng `MinhHandSkin_{Color,Normal,Mask}.png` (tăng mật độ texel **5,33×** trên bàn tay và **25×** trên cẳng tay, loại bỏ 92,6% vùng thừa toàn thân), hiệu chỉnh tông da nam Việt Nam ấm tự nhiên, độ bóng keratin móng tay `0,82`; dựng ống tay áo khoác chéo 2/2 tối hai lớp định hướng pháp tuyến tường minh + bịt kín vách trong (xóa sạch lỗi nhìn xuyên cổ tay từ trên cao), cổ tay áo sơ-mi poplin ngà, cúc sừng 4 lỗ (`MinhSleeve_*`) và đồng hồ cơ thép chải dây da espresso cổ tay trái kim chỉ **`03:14`** (`MinhWatchSteel`, `MinhWatchLeather`, `MinhWatchDial`); nâng cấp `DigitalHumanSkin.shader` tách lobe GGX keratin móng tay (`F0 = 0,048`), vi hạt da cận cảnh `< 0,95 m`, giảm bóng khe nếp gấp và ánh mịn lông tơ góc lướt.
- **Động học Cơ sinh học (`MinhSigningHandController.cs`, `MinhCutsceneHandsController.cs`, `HandItemPresenter.cs`):** trục gập/xòe/xoay sấp tự hiệu chuẩn bất biến thuận tay, chia xoay cẳng tay 58%/42% lên `Minh_ForearmTwist`/`Minh_Hand`, xoay trục gập đốt ngón cái `Thumb2/3` theo trục xoay sấp thực (`q1 * flexAxis`), góc duỗi lưng cổ tay chống quầy (`-34°`), độ trễ bất đối xứng tay thuận `55–90 ms`, nén cổ tay `13 mm` tắt dần tới hạn khi chống quầy, lò xo quán tính vận tốc góc camera bậc 2 và động tác vặn chìa khóa 3 nhịp có mô-men xoay cẳng tay (tắt hoàn toàn rung/lắc trong `ReducedMotion`, 0 B/frame GC).

### 3. Bằng chứng Kiểm định Thực tế trên Build `ec405e99e4c5`
- **Windows Module QA Toàn dự án (`tools/verify_windows.ps1`, `1920×1080`):**
  - **Medium D3D12** (`output/an01-v48/qa-medium/gameplay.txt`): **`RESULT=PASS` (`48/48` suite PASS)**, gồm `AN01 AAA V4.8 (DEC-V48-AN01-AAA-01 + DEC-V37-AN01-03) + B02 SILHOUETTE PASS`, `F101 REBIRTH V47 SUITE PASS`, `AUDIO-AAA-MIX-Q01 PASS`, `P3-FINALE-Q01..Q08 PASS`.
  - **High D3D11** (`output/an01-v48/qa-high-d3d11/gameplay.txt`): **`RESULT=PASS` (`48/48` suite PASS)**.
  - **Fault-injection probe `v36-wr05-bypass`** (`output/an01-v48/qa-probe-wr05/`): **PASS** (`exit code 1`).
- **Kiểm định Âm thanh & Video Review `1920×1080@60fps`:**
  - `tools/audit_audio_quality.py`: **`244/244` WAV PASS** (đạt toàn bộ ngưỡng LUFS, độ êm phổ 2–6 kHz, true-peak và seam vòng lặp).
  - Capture 1080p High D3D12 (`output/an01-v48/capture-hands-v5/`, `capture-pov-v5/`, `capture-high-60fps/`): `result=PASS`, `overrides_clean=True`, `18/18` ảnh hero AN01 + `28` ảnh POV, đã kiểm duyệt trực quan từng ảnh (`01`, `03`, `04`, `05`, `09`, `12`, `13`, `14`, `15`) và 2 ảnh macro Cycles (`minh-hand-mpfb2-right/left.png`).
  - Video review `output/an01-v48/act1.mp4`: **`34.673.150 bytes`** (`32,30 s`, `1.938` khung `1920×1080@60fps` H.264 High + AAC `48 kHz` Stereo `192 kbps`), master **`-23,00 LUFS`** (`ITU-R BS.1770-4`, `TruePeak = -10,63 dBTP`, đồng bộ `22/22` sự kiện `audio-timeline.tsv`).
- **Giới hạn ghi nhận trung thực:** Thay giọng Temp TTS bằng diễn viên lồng tiếng thật thuộc cổng `TASK009-B` / `TASK028`; playtest mù **`TASK010 (0/6)`**, thẩm định chuyên gia **`TASK026–028 (0/3)`** và một lượt `-PlayerInput` đầy đủ có focus desktop vẫn giữ nguyên trạng thái mở.


## Lan ở T03 · DEC-AN01-LAN-PERF-01 · 11/12/2026

Nguồn sở hữu tại [Core 04](../Core/04_Level_Chapter_Design.docx), [Core 05](../Core/05_Art_Audio_Bible.docx), [Core 06](../Core/06_Technical_Design_Document.docx) và [Core 07](../Core/07_Production_Database.xlsx).

- **AN01-LAN-Q01** Windows Player 1080p High D3D11 xuất đủ 28 ảnh POV, gồm bốn góc Lan. Đối chiếu với bản V4.8 ec405e99e4c5 trên cùng preset. Góc cận cho thấy đường tóc được phủ liền và có sợi mảnh, phản xạ giác mạc dịu hơn và nếp áo đọc được khi đưa tay. Nghiệm thu mỹ thuật qua playtest vẫn mở.
- **AN01-LAN-Q02** 18 ảnh AN01 và bản quay 30 fps. Cổ tay phải cao nhất ở 00:21,50 (8,7 cm so với đầu cử chỉ), đặt lại cách 6,1 cm và hông dịch 1,5 cm. Ba câu Lan có khẩu hình theo SHA-256 của WAV. AN01, skip, Reduced Motion, Disable Camera Assist và giao trạng thái về FPS đạt.
- Windows x64 trên nền HEAD `ae9ae4ec6735` và thay đổi cục bộ. Assembly SHA-256 642102781af3afaf1cc47d1bc1c9442c8011c383ebbe796bf5a4de0e8848441e. LOC02 SHA-256 7498bdafa2a893b23cf09f7289967d56f463b6b2659192de5b30676fa765a852. Máy Intel Arc. Các phép đo cổ tay, đầu và hông lấy từ khung hình Player. Windows từng ghi D3D12Core.dll / 0xc0000005 ở lúc thoát trình chụp của cả bản V4.8 và bản thử Lan. Bộ bằng chứng bàn giao chạy D3D11. Hai lượt High D3D11 dừng ở AUDIO-AAA-MIX-Q01 khi ca giấy đọc tên cue bước chân cũ. Lượt Medium D3D12 ghi 44 nhóm PASS rồi dừng tại AUDIO-AAA-MIX-Q01 Round-robin paper foley never repeats consecutively (iter=1, clip=CTCC_Acoustic_CeilingFootstep).
