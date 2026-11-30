# Nghiên cứu và nâng cấp chi tiết đồ họa Chương 1

## Phạm vi và bản nền

Đợt nâng cấp ngày 30/11/2026 tập trung vào các bề mặt và đạo cụ người chơi quan sát sát nhất trên tuyến B01–B08. Mốc so sánh là bản Windows `campus-v2/final`, Unity `6000.3.28f1`, URP `17.3.0`, có SHA-256 của `Assembly-CSharp.dll` là `5067c303b457e90520eb3c54b29d53cb0340120f23fd40fcac9c6d3aab94e661`. Bộ ảnh nền có 38 ảnh 1080p, gồm R, B và góc sáng trung tính dùng để kiểm vật liệu và các mối lắp.

Core 03 §§4–6 quy định cách phân biệt gạch bông, dầu sơn, kính và kim loại theo 2005/2012. Core 05 §§01–02, 04 và phần `DEC-V361-CH01-01` quy định palette R/B, tính thời kỳ, độ đọc và bố trí hốc giường 4. Điều kiện EX01 của lượt này lấy từ Core 04 B04 và Core 07 `V36-CH01-Q03`. Ba nguồn cho phép xác minh khi người chơi chủ động chọn 03:17. Các phép thử bám `TASK007-A/B/C`, `TASK009-A`, `TASK031-D`, `AR01–03` và `W-Q01/W-Q06`.

## Nghiên cứu và áp dụng

| Nguồn | Quan sát | Áp dụng cho An Sinh |
| --- | --- | --- |
| [Remedy, môi trường và vật liệu Alan Wake 2](https://blog.adobe.com/en/publish/2024/08/07/remedy-entertainments-environment-art-technology-workflow-alan-wake-2) | Nhóm môi trường cân vật liệu đo từ scan, rồi pha nhiều lớp theo mask đã vẽ hoặc dữ liệu cao độ. Ánh sáng và grading định hình không khí từ bộ vật liệu đó. | Dùng scan CC0 cho vi bề mặt gạch, thiết kế sắc tố gạch riêng, đặt cặn khoáng đúng dưới đầu nối ống. Độ bóng ngoài sân phụ thuộc vùng có nước và loại nền. |
| [Capcom, công nghệ sản xuất Resident Evil 7](https://www.capcom.co.jp/ir/english/data/pdf/annual/2016/annual_2016_10.pdf) | Capcom kiểm các mảng tường, đồ đạc và đạo cụ trực tiếp trong RE Engine, từ bố trí đến chất lượng chi tiết. Tư liệu 3D được đặt vào quy trình sản xuất có kiểm tra theo cảnh. | Giữ cùng góc máy, FOV, preset và lớp khi đối chiếu. Kiểm khớp lắp và roughness của chính đạo cụ xuất hiện trong bản chơi, ở mức mắt và khi rọi xiên. |
| [Bloober Team, gameplay và dàn dựng thị giác Silent Hill 2](https://blog.playstation.com/2024/05/30/silent-hill-2-launches-october-8-new-gameplay-revealed/) | Tầm nhìn ở thị trấn và bệnh viện là quyết định dàn dựng. Độ tương phản làm người chơi đọc phần không gian quan trọng trong ánh sáng giới hạn. | Dùng cặp ảnh R/B để kiểm đường viền ngưỡng và độ nổi của vật liệu. Kính quầy, rèm và góc giường 4 cần tiếp tục đọc theo nhịp manh mối của Core. |
| [JICA, thiết bị Bệnh viện Đà Nẵng 2004](https://openjicareport.jica.go.jp/pdf/11775038.pdf) | Hồ sơ thời kỳ mô tả công năng và thiết bị theo từng khoa của một bệnh viện Việt Nam. | Đối chiếu bối cảnh với Core 03. Các chi tiết cụ thể tại An Sinh là diễn giải mỹ thuật hư cấu. |
| [Unity 6.3, thuộc tính URP Lit](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/lit-shader.html) | Base color, normal, độ bóng và ambient occlusion có vai trò riêng trong ánh sáng PBR. | Hoa văn xi măng nằm ở albedo. Rãnh vữa, cạnh lắp và vi hạt dùng normal hoặc hình học. Mức bóng của mặt gạch phụ thuộc hạt vật liệu và vị trí sử dụng. |

## Chi tiết trong bản chơi

| Khu vực | Phát hiện từ ảnh nền | Thay đổi và điểm kiểm |
| --- | --- | --- |
| Cổng phụ và sân LOC01, B01/B02/B07 | Cổng và nhà bảo vệ có hình khối tốt. Mặt đường và sân cùng phản xạ như một vật liệu, thiếu tương phản giữa dưới mái và rìa hứng mưa. | Dùng nhựa đường ở lối xe, bê tông ghép tấm trong sân. Hiệu chỉnh độ phủ màng nước trên hai vật liệu và thêm vệt vá có đường cắt, hạt và biến thiên độ nổi cạnh trụ. Kiểm `C02`, `C04`, `D01`. |
| Sảnh LOC02, B02/B03/B06/B08 | Khi nhìn từ cửa kính, viên gạch và khay inox lặp sáng mạnh. Giữa vật liệu sàn ngoài và gạch bông thiếu chi tiết tiếp giáp. | Dựng ngưỡng terrazzo mài, dải inox, rãnh đàn hồi và đầu vít. Thêm gioăng dưới khay chuyển giấy và vân xước có hướng. R có cặn ở hốc và độ bóng giảm. Kiểm `D02`, `D03` và góc Lan B03. |
| Hành lang, STAFF và ngưỡng cấp cứu, B03–B06 | Hoa văn cũ chiếm phần lớn hình ảnh sàn khi nhìn xuôi hành lang. Dải ngưỡng thấp khó đọc ở cửa phòng và cửa cấp cứu. | Đặt gạch bông 20 cm với inlay chìm, mạch nhỏ, sắc độ và độ đánh bóng khác nhau theo viên. Mô-đun ngưỡng có mặt dày 4 mm trên cốt lát trong nhà, bám cửa gốc. Kiểm `C12–C14`, `D04`, `D06`, `D08`. |
| Phòng 101 và kho, B04/B05 | Lớp gạch sau bồn rửa là một khối. Bồn có khoảng hở quanh lỗ thoát và rèm lộ gân đều khi nhìn gần. | Dựng riêng 42 viên men và lõi vữa, khớp lòng chậu tới cổ thoát có song, thêm đai ống, măng sông và đai ốc. Tạo vệt cặn R dưới cổ thoát. Thay gân đều trên rèm bằng thớ dệt và mảng ẩm cục bộ trên gấu. Kiểm `C15`, `C17/C18`, `D05/D07` cùng ba nhánh F101. |

Nguồn Blender có thể dựng lại qua `build_ch01_threshold.py`, `build_partition.py`, `build_ward_furniture_arch.py` và `build_ward_beds_curtain.py`. Bản đồ mặt sàn và decal được dựng lại bằng `tools/bake_ch01_detail_surfaces.py`. Thông báo bản quyền nêu rõ thành phần scan CC0 và tài sản tự dựng. [ThirdPartyNotices](../../Prototype/ThirdPartyNotices.md)

## Bản Windows và kiểm chứng hình ảnh

- Bản Windows x64 dùng Unity 6.3 và URP 17.3. Unity báo đóng gói thành công, tổng dung lượng `3.153.473.471 byte`. Manifest của 214 tệp có SHA-256 `771a7a71b457925b9e10f72dc95c26f5961b581b0b0fca0f39b6dd28af39beef`. [Bản chơi](../../output/ch01-object-detail/final/windows/CaTrucCuoiCung.exe) · [Build identity](../../output/ch01-object-detail/final/windows/build-identity.txt) · [Manifest](../../output/ch01-object-detail/final/windows/sha256-manifest.txt)
- 38 cặp ảnh cùng camera và FOV ở 1080p High, Direct3D 12. Lượt rà đầu phát hiện bậc đá cũ che dải inox cổng vào sảnh. Đã đặt ngưỡng khớp cao độ bậu và chụp lại trên bản Windows bàn giao. Mặt gạch nhìn xa ít nhiễu, còn thấy rãnh và inlay khi tiến gần. Gạch ốp sau bồn và đầu nối ống tách lớp dưới đèn xiên. [Tuyến chơi](../../output/ch01-object-detail/so-sanh-tuyen-choi.jpg) · [Cận cảnh](../../output/ch01-object-detail/so-sanh-can-canh.jpg) · [Kết quả chụp](../../output/ch01-object-detail/final-high/loc02-shots.txt)
- Unity kiểm đường qua phòng 101 ở cả ba nhánh F101, vòng STAFF, hai lối LOC04 và clearance cáng 0,72 m. Hồi quy Module ở 1080p Medium đạt `RESULT=PASS`. Kết quả gồm `V36-CH01-Q01..Q08`, thử 30 lượt đổi lớp, 10 lượt nạp lại, cỡ chữ 130%, mute và giảm chuyển động. `V36-CH01-Q03` xác minh ba nguồn và thao tác chọn giờ EX01. Lượt kiểm mở cửa sổ đã xác nhận Lan ở cả ba LOD sau khi phép kiểm hiển thị cho kết quả âm tính trên cửa sổ ẩn. [Kiểm tuyến khi dựng](../../output/ch01-object-detail/candidate/windows/generate-scenes.log) · [Log Module](../../output/ch01-object-detail/final-module-visible-medium/gameplay.txt)

## Hồi quy thao tác trên bản Windows

| Nhánh F101 | Kết quả quan sát | Bằng chứng |
| --- | --- | --- |
| Affirmed | Ca nhánh đạt đến chuyển CH02, lưu/nạp tay và thoát qua cửa A. Lượt tổng ghi `INPUT PASS Affirmed` rồi bị mất tiêu điểm ở ca Unverified sau một khoảng ngắt khoảng 78 giây. | [Lượt tổng có kết quả nhánh Affirmed](../../output/ch01-object-detail/final-input-retest/gameplay.txt) |
| Unverified | Lượt chạy riêng CH01–CH02 đạt `RESULT=PASS`. Có hậu quả F101, lưu/nạp tay, E11/E12, thoát qua cửa B và kiểm 100 chu kỳ mở/đóng vật chứng. | [Lượt Unverified](../../output/ch01-object-detail/final-input-Unverified/gameplay.txt) |
| Refuted | Lượt chạy riêng CH01–CH02 đạt `RESULT=PASS`. B01–B08 đi liền từ AP00, có hộp thư, Lan, STAFF, phòng 101, nhập giờ sai/đúng, chuyển R và hồi đáp tại cổng, rồi chuyển CH02. Ca cỡ chữ lớn và 100 chu kỳ mở/đóng vật chứng cũng đạt. | [Lượt Refuted](../../output/ch01-object-detail/final-input-Refuted/gameplay.txt) |

## Hiệu năng ở 1080p Medium

Intel Core Ultra 7 155H, Intel Arc iGPU, Direct3D 12, VSync tắt. Cả hai bản chạy cùng phép đo mưa, nước mái, vũng, tán lá và rèm. Bảng lấy mẫu ở các khoảng bật hiệu ứng của lượt chạy lặp lại, đảo thứ tự hai bản và theo dõi tiêu điểm cửa sổ. Các cột thời gian ghi P50 / P95 / P99 theo mili giây.

| Phép đo | Campus V2 | Chương 1 đã nâng cấp |
| --- | --- | --- |
| Năm góc, thời gian khung hình | 13,42 / 15,56 / 16,40 | 13,44 / 14,83 / 17,39 |
| Năm góc, GPU | 13,28 / 14,01 / 15,45 | 13,33 / 14,54 / 17,02 |
| Phòng 101, thời gian khung hình | 11,68 / 14,77 / 16,23 | 11,54 / 13,19 / 14,11 |
| Phòng 101, GPU | 11,43 / 12,57 / 13,23 | 11,42 / 11,99 / 13,86 |
| Phòng 101, luồng chính CPU | 4,15 / 6,13 / 7,64 | 3,90 / 5,43 / 6,25 |
| Mip texture hoạt động tại cuối lượt | 763,35 MiB | 766,46 MiB |

Bản nâng cấp có 412 mẫu phòng 101, toàn bộ có tiêu điểm trong lượt đo lặp lại. P95 tại góc phòng 101 trong lượt này nằm dưới mốc 16,6 ms. Lượt đầu cho P95 22,42 ms ở phòng 101 và 20,91 ms trên các khoảng bật hiệu ứng, đồng thời có thay đổi tiêu điểm và dao động ngoài phòng. Hai lượt cho thấy mức biến thiên trên máy này. Phép đo thời tiết dùng góc cố định nên trạng thái hiệu năng toàn tuyến và trên cấu hình mục tiêu khác vẫn cần chứng cứ riêng. [Lượt đầu](../../output/ch01-object-detail/performance-comparison.json) · [Lượt lặp lại](../../output/ch01-object-detail/performance-retest.json)

Playtest với người chơi mới và duyệt mỹ thuật độc lập còn mở. Mức tương đương với các game tham chiếu chưa được đánh giá trên cùng tiêu chuẩn.
