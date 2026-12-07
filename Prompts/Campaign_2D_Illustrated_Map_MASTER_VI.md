# PROMPT V2 — BẢN ĐỒ CHIẾN DỊCH BẰNG ẢNH 2D, CHỌN KHU VỰC RỒI CHỌN MÀN

> Cập nhật gameplay ưu tiên: xem `Campaign_Battle_Camera_Variants_MASTER_VI.md`. Giai đoạn hiện tại mỗi điểm nhiệm vụ dùng một góc camera riêng trên scene sẵn có, props nhẹ tùy chọn và trận thử nghiệm 1v1; chưa tăng quái/độ khó theo cấp, chưa có boss riêng. Giữ bản đồ ảnh ngang và tiến trình.

> Cập nhật ưu tiên theo yêu cầu mới: bản đồ thế giới và sáu ảnh khu vực dùng bố cục ngang 16:9 cho máy tính, không còn ưu tiên ảnh dọc. Vẽ lại/mở rộng cảnh theo chiều ngang, không kéo giãn ảnh cũ. Ảnh chiếm toàn khung, thanh điều hướng gọn trên/dưới và bảng thông tin nổi có thể thu gọn. Prompt thực tế: `Assets/CampaignSystem/Documentation/LandscapeImagePrompts.json`.

Trạng thái: đặc tả trước triển khai. Tài liệu này thay yêu cầu diorama/bản đồ chọn màn 3D của `Campaign_World_Map_MASTER_VI.md`. Giữ cơ chế chiến đấu, mission ID, tiến trình và sáu scene đã có. Việc viết tài liệu chưa thực hiện thay đổi scene hoặc tạo ảnh mới.

## 1. Yêu cầu chính xác của người dùng

Bạn là Unity UI Engineer, Game UX Designer và Game Map Illustrator. Hãy sửa hệ thống chiến dịch trong dự án `D:/AR_Transformer_Gundam` thành bản đồ chọn màn hoàn toàn bằng ảnh 2D.

Người dùng đã cung cấp:
- Ảnh A: một bản đồ thế giới minh họa dọc, có lục địa xanh, biển teal, núi, sa mạc, đảo núi lửa ở trên phải, thành trì ở dưới trái và công trình ở dưới phải. Đây là ảnh nền thế giới cần dùng.
- Ảnh B: ảnh cận cảnh đảo núi lửa có tuyến đường chấm nối các điểm màn từ chân đảo tới boss. Đây là tham khảo cho bố cục chọn màn trong một khu vực.

Luồng bắt buộc: **ẢNH THẾ GIỚI → CHẤM XANH KHU VỰC → ẢNH CẬN CẢNH KHU VỰC → ĐIỂM MÀN → CHIẾN TRƯỜNG ĐÃ CÓ**.

Ở ảnh thế giới, chỉ hiện các điểm khu vực, không dàn toàn bộ 30 màn ra cùng lúc. Bấm chấm xanh núi lửa mở một ảnh riêng chỉ tập trung vào đảo núi lửa. Trong ảnh khu vực đó có các điểm nhiệm vụ theo thứ tự, đi từ dễ tới khó; chọn một điểm màn mới chuyển vào trận.

Không tiếp tục dựng bản đồ terrain 3D, nhà khối hộp, cây hình nón hoặc camera bay quanh diorama. Các chiến trường thực tế vẫn là các scene 3D đang có; thay đổi này áp dụng cho phần giao diện chọn khu vực/chọn màn.

## 2. Nguồn ảnh và quyết định nghệ thuật

Ảnh A hiện tại:
`C:/Users/LENOVO/AppData/Local/Temp/codex-clipboard-d634e97a-3b85-4a65-b49b-870e2111fb6d.png`

Ảnh B hiện tại:
`C:/Users/LENOVO/AppData/Local/Temp/codex-clipboard-6fb8a6b5-6930-4350-b740-5f5333cecb2c.png`

Khi được giao triển khai, kiểm tra file còn tồn tại và sao chép bản nguồn vào thư mục dự án để không phụ thuộc file Temp. Giữ bản nguồn nguyên vẹn. Nếu thiếu nguồn, yêu cầu đính kèm lại đúng ảnh; không tự thay bằng hình khác rồi báo đã dùng ảnh gốc.

Giữ ảnh thế giới A làm nền chính. Không tự đổi bờ biển, chuyển vị trí núi lửa hoặc biến toàn bộ tranh thành một bản đồ khác. Các ảnh khu vực mới cần phát triển từ vị trí tương ứng trong A, dùng crop làm tham chiếu và vẽ mở rộng/tái dựng chi tiết ở độ phân giải cao. Phóng to crop nhỏ không tạo thêm chi tiết thật; không dùng riêng crop mờ làm kết quả cuối.

Thống nhất mỹ thuật: tranh bản đồ game vẽ tay, góc nhìn chim bay xiên, mảng địa hình dễ đọc, đá và cây có nét vẽ, màu xanh teal cho biển, đất có sắc vàng ấm, bóng có sắc xanh tím. Ảnh B chỉ hướng dẫn đường nhiệm vụ và cấu trúc đảo; không bắt buộc bê nguyên phong cách viền cartoon dày nếu làm lệch ảnh A.

Không tạo chữ, số màn, nút, đường chấm, biểu tượng khóa hay boss trực tiếp vào ảnh nền. Tất cả những thành phần tương tác được Unity vẽ thành lớp UI riêng, để thay đổi tiến trình và vị trí dễ dàng. Không sao chép các số trùng, số sai và ký hiệu giao diện bị cắt trong ảnh B.

## 3. Các màn hình cần có

### 3.1. World Map — Bản đồ thế giới

- Hiển thị ảnh A rõ, đúng tỷ lệ.
- Có năm chấm xanh cho các môi trường trên mặt đất/biển và một chấm xanh có ký hiệu quỹ đạo cho môi trường không gian.
- Tên khu vực hiện khi hover, focus hoặc chạm chọn; không phủ nhãn lớn khắp tranh.
- Một dòng tiêu đề nhỏ “BẢN ĐỒ CHIẾN DỊCH”, một nút về menu/hub, thanh tổng tiến trình 0/30.
- Không hiện thanh HP, nút đánh, Ultimate, roster hoặc HUD trận đấu trên bản đồ thế giới.
- Không yêu cầu chọn khu vực bằng danh sách sáu thẻ lớn cạnh tranh với các chấm. Có thể có danh sách hỗ trợ truy cập, nhưng chấm trên tranh là tương tác chính.

### 3.2. Region Map — Bản đồ khu vực

- Một ảnh riêng độ phân giải cao chỉ mô tả khu vực được chọn.
- Có tuyến năm nhiệm vụ đặt trực tiếp lên đường/địa hình trong tranh.
- Nút “VỀ THẾ GIỚI”, tên khu vực, tiến trình 0/5.
- Hover/focus màn hiện thông tin gọn: tên nhiệm vụ, số đối thủ, cấp độ, điều kiện mở.
- Bấm một màn đã mở chạy hiệu ứng chuyển vào chiến trường.
- Có thể xem tranh khu vực chưa mở để biết mục tiêu tiếp theo; các màn vẫn khóa đúng tiến trình.

### 3.3. Battle — Chiến trường

Giữ sáu scene đã có và cơ chế đánh theo lượt. Thắng/thua và Retry tiếp tục dùng hệ thống chiến dịch hiện tại. “VỀ BẢN ĐỒ” từ trận phải trở về ảnh khu vực vừa chơi; từ đó người chơi mới chọn về ảnh thế giới nếu muốn.

## 4. Đặt các chấm khu vực trên ảnh A

Dùng tọa độ chuẩn hóa UV quy ước của tài liệu: (0,0) ở trên trái ảnh; (1,1) ở dưới phải ảnh. Tọa độ sau chỉ là điểm bắt đầu để căn theo ảnh thực tế, không phải đo đạc đã xác nhận:

| Region ID | Môi trường | Vị trí gợi ý (u,v) | Lý do |
|---|---|---|---|
| city | Thành phố | (0.18, 0.68) | Cụm thành trì/khu dân cư ở dưới trái |
| warehouse | Khu công nghiệp Sector 09 | (0.72, 0.79) | Cụm công trình ở dưới phải |
| desert | Sa mạc | (0.83, 0.56) | Vùng đất cam, bậc đá và địa hình khô phía phải |
| harbor | Cảng chìm | (0.61, 0.88) | Vùng biển sát bờ phía nam, gần khu công trình |
| volcano | Núi lửa | (0.84, 0.19) | Đảo núi lửa trên phải |
| orbital | Ngoài không gian | (0.61, 0.10) | Vùng biển trống trên bản đồ, có ký hiệu quỹ đạo rõ ràng |

Ảnh gốc thiên về fantasy; tên và chấm là lớp điều hướng đến các chiến trường Gundam, không khẳng định trong ảnh có sẵn mô hình nhà máy sci-fi chính xác. Không ép các công trình hiện có trong tranh thành một công trình khác bằng chỉnh sửa không được yêu cầu.

Chấm quỹ đạo là **lối chuyển tới bản đồ không gian**, không đại diện cho một hành tinh nằm trên mặt biển. Luôn có icon quỹ đạo và tooltip “NGOÀI KHÔNG GIAN”. Không vẽ Trái Đất, sao Mộc hoặc một ô vũ trụ đè lên lục địa gốc.

Chấm vùng có màu xanh lục ngọc, tham khảo #58E6A1; kích thước lõi 9–13 px và vòng ngoài 18–24 px tại độ hiển thị chuẩn. Vùng bấm 44–56 px, tách khỏi kích thước nhìn thấy. Có pulse rất nhẹ, không nhấp nháy gấp. Khu chưa mở vẫn có chấm xanh định vị nhưng vòng ngoài mờ và một dấu khóa nhỏ; không tạo cảm giác đã chơi được chỉ vì chấm xanh.

## 5. Bộ ảnh cần có

Bản đầu cần bảy ảnh nền: một ảnh thế giới dùng lại từ A và sáu ảnh khu vực mới. Chưa cần 30 ảnh riêng cho từng nhiệm vụ.

Tên gợi ý:
- WorldMap_Original.png
- Region_City.png
- Region_Warehouse.png
- Region_Desert.png
- Region_SunkenHarbor.png
- Region_Volcano.png
- Region_Orbital.png

Ảnh nguồn thế giới hiện là ảnh dọc khoảng 9:16. Giữ đúng tỷ lệ. Ảnh khu vực nên cùng tỷ lệ 9:16 để chuyển tiếp nhất quán, hoặc một tỷ lệ khác được layout hỗ trợ rõ ràng. Mục tiêu ảnh mới khoảng 1440×2560 hoặc 2048×3640 nếu công cụ hỗ trợ; không báo đã có độ phân giải này trước khi kiểm tra file đầu ra. Ưu tiên ảnh thật đẹp và nhất quán hơn việc upscale một ảnh mờ lên kích thước lớn trên giấy.

Chuẩn bị ảnh trước khi chạy game. Không gọi dịch vụ tạo ảnh mỗi lần người chơi bấm chấm. Không để vào khu vực bị phụ thuộc mạng hoặc phải chờ AI sinh ảnh trong gameplay. Nếu công cụ không thể tạo được một ảnh, báo rõ asset thiếu; không dùng một ô màu hoặc ảnh vùng khác làm bản hoàn thiện.

## 6. Prompt tạo ảnh khu vực núi lửa — vùng làm mẫu đầu tiên

Tạo ảnh minh họa bản đồ khu vực núi lửa dựa trực tiếp trên đảo núi lửa ở góc trên phải ảnh thế giới A. Dùng ảnh crop đảo đó làm tham chiếu hình khối và màu, dùng ảnh B tham chiếu tổ chức một tuyến đường leo dần từ bờ biển đến núi chính. Đây là bản đồ game vẽ tay nhìn từ trên cao nghiêng, không phải ảnh chụp thực, không phải render diorama 3D.

Khung dọc 9:16. Núi lửa chính chiếm khoảng phần trên một phần ba ảnh, có thân đá basalt xám tím đậm, các khe lava cam đỏ, miệng phun sáng và khói tím đen bay ra phía trên. Để khói đi ra mép tranh thay vì che toàn bộ các địa danh. Chân núi có các bậc đá nứt, vùng tro và rãnh dung nham. Biển teal bao quanh hai mép đảo; gần bờ có nước nông sáng, sóng trắng và một ít đá lẻ.

Phần dưới là bãi đáp/bờ đá có đường bắt đầu. Một con đường màu cát tro nhạt đi lên theo hình chữ S qua năm khoảng trống đủ đặt marker: bờ basalt phía dưới, khe lava thấp ở dưới giữa, sườn núi giữa ảnh, lòng chảo phía trên giữa, mỏm đá gần chân núi chính ở phần trên. Đường có thể gấp khúc qua vách và cầu đá tự nhiên, nhưng tuyến phải nhìn liên tục. Không để đường buộc người chơi tưởng phải đi trên lava.

Đặt 2–3 núi phụ nhỏ ở hai bên, một dòng lava đổ như thác xuống biển phía phải, vài mảng đá sáng cạnh đường để phân tầng. Giữ các khoảng đặt marker sạch, không đầy cây, khói hoặc đá nhọn. Giữ khoảng trống an toàn 6–8% quanh mép tranh cho marker và crop linh hoạt.

Không có người, Gundam, thanh máu, chữ, số, boss icon, đường chấm, nút hay watermark trong ảnh. Những lớp đó được thêm bằng Unity. Không sao chép các marker đang có trong ảnh tham chiếu B. Cảnh phải là phiên bản mở rộng chi tiết của đúng đảo trong ảnh A, không phải một hành tinh lava hoàn toàn khác.

## 7. Prompt tạo năm ảnh khu vực còn lại

### 7.1. Thành phố

Tạo bản đồ khu vực đô thị từ cụm khu dân cư/thành trì phía dưới trái ảnh thế giới. Giữ biển và đồi quanh vùng để nhận ra vị trí. Chuyển trọng tâm thành một chiến khu đô thị Gundam phù hợp các scene hiện có: đại lộ chính từ dưới lên, các cụm nhà cao thấp, một số công trình đổ nát, quảng trường trung tâm và khu chỉ huy xa hơn. Dùng phong cách tranh vẽ tay thống nhất với A, không chèn các khối 3D photorealistic vào tranh.

Năm khoảng đặt điểm: cổng vào, đại lộ, ngã tư, khu phong tỏa, quảng trường chỉ huy. Đường chính phải dễ đọc; nhà hai bên tạo khung, không che mặt đường. Bảng màu xám xanh và đất ấm; cây xanh ít ở rìa, có dấu hư hại vừa phải. Không bắn nổ hoặc đặt Gundam vào ảnh nền. Không chữ/số/UI.

### 7.2. Warehouse / Sector 09

Tạo bản đồ khu công nghiệp ven biển từ vị trí công trình phía dưới phải ảnh A. Tranh vẽ tay góc cao nghiêng, có nhà kho mái kim loại, bãi container, bồn chứa, cần cẩu và sân hàng. Phối màu thép xanh xám, gỉ nâu cam, bê tông cát để hòa với tranh thế giới.

Tuyến từ cổng phía dưới qua bãi container, khu bồn chứa, nhà xưởng tới sân điều hành ở trên. Năm sân trống đủ đặt node; container chia thành cụm rõ, không phủ kín đường. Một bệ phóng nhỏ ở rìa có thể gợi liên kết quỹ đạo, nhưng không là màn thứ sáu. Không chữ/số/UI, không neon sci-fi quá dày.

### 7.3. Sa mạc

Tạo bản đồ khu vực sa mạc từ địa hình khô màu cam phía phải ảnh A. Có hẻm núi trầm tích đỏ, đường cát uốn cong từ dưới lên, làng/tiền đồn bỏ hoang, một tháp liên lạc và khu chỉ huy nằm trên bậc đá. Xương rồng, bụi khô và cỏ vàng mọc theo cụm; chỉ có vài cây xanh gần nguồn nước hoặc bồn chứa.

Năm khoảng điểm theo đường: tiền đồn, làng, hẻm núi, trạm liên lạc, bậc đá chỉ huy. Núi có silhouette tự nhiên bất đối xứng, phân lớp đá có tỷ lệ phù hợp; không vân đồng tâm đều và không vòm hình ống hoàn hảo. Đồng bộ với phong cách minh họa A. Không chữ/số/UI.

### 7.4. Cảng chìm

Tạo bản đồ minh họa khu cảng chìm nằm ngoài bờ biển phía nam thế giới. Góc nhìn cao nghiêng, nước teal có độ trong đủ gợi thấy cầu cảng gãy, các container chìm, chân cần cẩu và phế tích dưới đáy. Một phần bờ/đảo nhỏ ở mép tranh giúp định hướng. Làm rõ đây là vùng nhiệm vụ dưới nước, không chỉ là một bến tàu còn nguyên trên mặt biển.

Tuyến năm vị trí đi từ cảng nông ở dưới đến phế tích sâu hơn ở trên: cầu cảng, bãi hàng chìm, cần cẩu, cảng sâu, khu chỉ huy đáy biển. Phân tách độ sâu bằng màu nước và độ tương phản; tránh làm toàn ảnh xanh đục không đọc được. Các marker sẽ được UI đặt như vòng sonar phía trên vị trí tương ứng. Không sinh tàu chìm chi tiết như thể project có asset đó nếu chưa kiểm tra nguồn. Không chữ/số/UI.

### 7.5. Ngoài không gian

Tạo bản đồ khu vực quỹ đạo bằng tranh minh họa, thống nhất chất liệu vẽ với A nhưng bảng màu chuyển sang xanh đen và tím trầm. Khung dọc 9:16, Trái Đất có đường cong rõ ở trái/dưới trái, thấy biển, lục địa và lớp mây. Một tàu lớn ở phải/phía trên, 2–3 tàu hộ tống ở trung cảnh, cụm xác tàu và một vành thiên thạch thưa. Tinh vân chỉ chiếm một phần nền; không làm nền quá sáng sau các node.

Chừa năm vùng để UI đặt điểm nối dần từ quỹ đạo thấp phía dưới, đoàn tàu, vùng mảnh vỡ, vành thiên thạch đến soái hạm phía trên phải. Có thể có Mặt Trăng và một chấm sao Mộc rất nhỏ ở nền xa, không đặt các hành tinh cùng cỡ ngay sát Trái Đất. Đây là tuyến chiến dịch biểu diễn bằng sơ đồ, không mô phỏng khoảng cách thiên văn.

Không dùng sân đấu nổi, sàn đất, cây, nước biển foreground hoặc khói khí quyển. Không có Gundam, chữ, số, node hay UI trong ảnh. Ảnh nền 2D không tự có chuyển động quay 3D: nếu cần chuyển động, tách lớp mây/ánh khí quyển hoặc điểm sao để animate nhẹ; không xoay toàn bức tranh và gọi đó là Trái Đất quay.

## 8. Bố trí màn trong ảnh núi lửa

Giữ năm nhiệm vụ đã có trong phiên bản đầu. Ảnh B có nhiều điểm và số lặp; chỉ dùng làm tham khảo đường đi, không tự tăng lên 10 màn hoặc sao chép số 6/8/10 trùng lặp.

| Mission ID | Số UI | Tên | UV sơ bộ trên ảnh khu vực mới | Độ khó |
|---|---:|---|---|---|
| volcano-01 | 01 | Rìa basalt | (0.28, 0.88) | Khởi đầu |
| volcano-02 | 02 | Khe dung nham | (0.42, 0.71) | Tiêu chuẩn |
| volcano-03 | 03 | Sườn núi cháy | (0.59, 0.55) | Tổ đội |
| volcano-04 | 04 | Lòng chảo tro | (0.51, 0.37) | Tinh nhuệ |
| volcano-05 | 05 | Chỉ huy miệng núi lửa | (0.69, 0.22) | Chỉ huy |

Căn lại UV sau khi ảnh đã được tạo và kiểm tra; đường trong tranh là chuẩn bố cục, không ép marker theo tọa độ phỏng đoán nếu lệch đường. Đường chấm UI có các điểm điều khiển để bám quanh vách đá. Không nối bằng một đường thẳng xuyên qua núi khi đường thật uốn hình S.

Mỗi ảnh vùng khác cũng có năm anchor UV riêng và tuyến đi hợp địa hình, không dùng một bộ tọa độ y hệt cho tất cả ảnh. Node 01 nằm ở lối vào dễ nhận ra, node 05 là điểm cuối nổi bật. Thêm màn sau này bằng dữ liệu; không hardcode giới hạn UI thành năm button cố định.

## 9. Trạng thái và màu của điểm màn

Chấm xanh ở thế giới chỉ chọn khu vực. Node màn trong ảnh vùng là một lớp khác, lớn hơn để dễ bấm và có số.

- Màn 01–02 có viền vàng, màn 03 cam, màn 04–05 đỏ theo độ khó, tham khảo ảnh B.
- Trạng thái chưa mở làm tối màu, có ổ khóa; không chỉ dựa vào màu để phân biệt.
- Đã hoàn thành có dấu tích xanh và vòng xanh ngọc bên ngoài; màu độ khó có thể còn ở phần lõi.
- Màn hiện có thể chơi pulse nhẹ, focus rõ.
- Node chỉ huy có silhouette hoặc icon riêng, nhãn “CHỈ HUY”; giữ số 05 ở vị trí dễ đọc, không lặp số nơi khác.
- Đường tới màn đã qua sáng ổn định; đường tới màn chưa mở là nét chấm mờ.

Kích thước hiển thị tăng nhẹ theo cấp, ví dụ 26, 28, 30, 33, 38 px tại độ scale chuẩn; vùng bấm tối thiểu 44–56 px. Không phóng boss lớn đến mức chắn tranh. Bố trí số và tên không đè node bên cạnh.

## 10. Chuyển từ thế giới vào ảnh khu vực

Đây là chuyển đổi giữa hai ảnh khác mức chi tiết, không phải load chiến trường.

1. Bấm chấm xanh: ghi regionId và trạng thái pan/zoom của ảnh thế giới; khóa tương tác khoảng chuyển cảnh.
2. Trong 0.3–0.55 giây, zoom ảnh thế giới 1.6–2.2 lần về đúng vị trí chấm, không zoom về giữa màn hình bất kể chọn đâu.
3. Dùng lớp che mềm hoặc crossfade để thay crop ảnh gốc bằng ảnh khu vực mới. Có thể blur nhẹ trong 0.15–0.25 giây để che thay đổi chi tiết; không giả vờ ảnh mới là phép crop hoàn toàn khớp pixel.
4. Ảnh vùng xuất hiện ở scale đọc được, lần lượt hiện tuyến đường và node bằng fade ngắn.
5. Tổng nhịp mục tiêu 0.8–1.2 giây nếu asset đã sẵn. Bấm nhiều lần chỉ mở một vùng.

Không lộ ảnh mới nhảy vị trí, không flash trắng, không kéo giãn ảnh. Khi “VỀ THẾ GIỚI”, khôi phục đúng pan/zoom trước đó; không tự reset về giữa mỗi lần quay lại. Có chế độ giảm chuyển động: bỏ zoom mạnh, dùng fade ngắn.

## 11. Chuyển từ điểm màn vào chiến đấu

1. Bấm node đã mở → xác nhận missionId, roster và scene route hợp lệ.
2. Zoom **RectTransform chứa ảnh khu vực và marker** về node được chọn. Không dùng camera 3D bay tới Vector3 cũ.
3. Tăng độ mờ của ảnh khu vực, fade che màn hình; giữ chữ báo tải sắc nét.
4. LoadSceneAsync qua đầu mối điều hướng đã có; áp dụng thông số nhiệm vụ trước Restart lần đầu của battle manager.
5. Khi scene/gameplay sẵn sàng mới mở lớp che, hiện HUD trận đấu.

Tổng animation tối thiểu khoảng 1.4–1.9 giây, không bao gồm tải lâu hơn. Nếu tải lâu, giữ overlay; nếu lỗi, trở lại Region Map còn hợp lệ và mở input. Dùng unscaled time để tránh kẹt khi game bị pause. Không có hai overlay của CampaignFlow và EnvironmentNavigator chồng lên nhau.

## 12. Layout Unity cho ảnh dọc và màn hình ngang

Ưu tiên Unity uGUI hiện có: Canvas, RectTransform, Image/RawImage, CanvasScaler, GraphicRaycaster; dùng hệ input tương thích Input System đang cài. Chỉ một EventSystem hoạt động. Có thể dùng Sprite hoặc Texture tùy yêu cầu asset; không buộc chuyển mọi ảnh thành texture đọc CPU.

Cấu trúc gợi ý:
CampaignCanvas
  SafeArea / Header / Navigation
  MapViewport [RectMask2D]
    MapContent [pan + zoom]
      BackgroundImage
      RouteLayer
      RegionMarkerLayer hoặc MissionMarkerLayer
  RegionInfoPanel / Progress / Tooltip
  TransitionCanvas [screen overlay, thứ tự trên HUD trận]

Ảnh và marker/route cần dùng cùng không gian nội dung. Không đặt marker theo Screen.width/height độc lập với ảnh. Không dùng WorldToScreenPoint hoặc Vector3 anchor của diorama để tính vị trí 2D.

Khi ảnh content thực có W,H, với anchor trên trái thì node anchoredPosition=(u×W, -v×H). Có thể dùng quy ước pivot khác nhưng phải có một hàm chuyển đổi duy nhất và test. Bắt chuột qua RectTransformUtility.ScreenPointToLocalPointInRectangle cùng canvas camera phù hợp. Pan/zoom giữ nguyên UV, marker đi theo đúng địa hình.

Hiển thị ảnh bằng Aspect Fit trong viewport, không Stretch ép ảnh 9:16 thành 16:9. Trên desktop ngang: có thể đặt tranh dọc ở giữa, hai bên là nền tối lấy màu tranh và panel gọn. Cho pan/zoom để xem chi tiết; nút “XEM TOÀN BẢN ĐỒ” đưa về fit toàn ảnh. Nếu dùng Cover phải kiểm soát phần bị cắt và vẫn cho người chơi tiếp cận mọi node; không để chấm ngoài viewport vĩnh viễn.

Đường UI có thể dựng bằng mesh/các đoạn ảnh, đủ mượt ở zoom; không dùng LineRenderer world-space rồi cố căn với Canvas. Marker trong MapContent nên inverse-scale trong giới hạn nếu cần giữ vùng bấm/đọc được khi zoom. Chốt thứ tự raycast: overlay → panel → marker → nền kéo ảnh. Kéo ảnh vượt ngưỡng không được phát sinh click mở màn khi thả.

## 13. Nối với mã đang có, không làm mất tiến trình

Kiểm tra thực tế các file trước khi sửa:
- CampaignDefinition.cs hiện có region.center và mission.anchor dạng Vector3.
- CampaignMap.cs hiện dùng camera 3D, WorldToScreenPoint, hai diorama và OnGUI.
- CampaignMapWorld.cs dựng geometry thu nhỏ.
- CampaignFlow.cs hiện zoom camera map rồi capture/blur và load scene.
- CampaignProgress.cs lưu danh sách completedMissionIds và lastSelectedMissionId.
- CampaignBattleBridge.cs và TurnBattleManager.cs áp dụng roster/tuning và nhận kết quả.
- EnvironmentNavigator.cs hiện là đầu mối điều hướng scene và giữ hub chọn môi trường tự do.

Mục tiêu sửa: thay phần trình bày/điều hướng bản đồ bằng UI ảnh, giữ phần load battle, cấu hình màn và lưu hoàn thành đã hoạt động.

Bổ sung dữ liệu rõ ràng:
- WorldMapPresentation: texture/sprite nền và danh sách marker khu vực.
- RegionMapPresentation: regionId, artwork, các anchor UV và các điểm điều khiển route.
- RegionWorldMarker: regionId, worldUV, icon và tooltip.
- MissionMapMarker: missionId, regionUV; không dùng index mảng làm khóa save.
- MapViewState: World/Region, regionId đang mở, pan/zoom riêng cho từng view.

Giữ nguyên các mission ID city-01…city-05, warehouse-01…warehouse-05, desert-01…desert-05, harbor-01…harbor-05, volcano-01…volcano-05, orbital-01…orbital-05. Không rename để tạo bản save mới không tương thích. Nếu mở rộng schema save, migrate thêm trường view/region, giữ toàn bộ completedMissionIds cũ.

Tách chuyển ảnh World→Region khỏi chuyển scene Region→Battle. Không dùng scene loader để mở một ảnh nếu cùng một Canvas có thể làm được. Nút Return từ battle cần truyền/khôi phục missionId và regionId để vào Region Map đúng nơi; không phải luôn về World Map hoặc EnvironmentHub.

Ngừng gọi BuildVisuals/CampaignMapWorld.Build trên đường chạy mới. Không để diorama cũ vẫn active/render phía sau UI và tốn hiệu năng. Có thể giữ code/scene cũ như backup ngoài luồng chính; không xóa asset môi trường, material hoặc scene battle chỉ để bỏ bản đồ 3D.

Camera 3D trên bản đồ chọn màn có thể được loại khỏi scene mới hoặc disable hợp lý. Canvas Screen Space Overlay không cần một camera bản đồ để render tranh. Vẫn bảo đảm đúng một AudioListener nếu có nhạc/âm thanh UI và không nhân listener khi vào scene trận đấu. Không đụng renderer dưới nước hoặc skybox chiến trường để thực hiện UI này.

## 14. Mapping chiến trường và độ khó

Giữ mapping môi trường đang có:
- city → street-city → StreetCity_Battle.unity
- warehouse → warehouse-sector09 → Warehouse_Battle.unity
- desert → desert-outpost → Desert_Battle.unity
- harbor → sunken-harbor → SunkenHarbor_Battle.unity
- volcano → volcanic-caldera → Volcano_Battle.unity
- orbital → orbital-frontier → OrbitalFrontier_Battle.unity

Resolve ScenePath qua EnvironmentCatalog, không rải chuỗi path trong từng button. 30 nhiệm vụ vẫn dùng sáu arena; ảnh vùng là giao diện chọn màn, không tự tạo địa hình chiến đấu mới.

Giữ năm cấp trong mỗi vùng: 1 địch cơ bản → 1 địch mạnh/combo → 2 địch → 3 địch → chỉ huy và hai hộ vệ. Dùng các tuning hiện có làm điểm xuất phát, chơi thử để cân bằng; không sửa action asset dùng chung hoặc nhân hệ số lại sau Retry. Không thêm bẫy lava, wave, phá hủy thành phố hoặc boss AI mới chỉ vì tranh có chi tiết đó.

Giữ mở khóa tuyến tính hiện có; có thể xem vùng khóa nhưng không chơi node khóa. Thắng một lần mở node tiếp; thua/thoát không mở. Chơi tự do không hoàn thành campaign. Sau thắng, trở về Region Map thấy node vừa hoàn thành và đường tới node tiếp sáng lên; cuối vùng có thể giới thiệu chấm vùng tiếp trên World Map.

## 15. Trình tự triển khai và bàn giao ảnh

1. Backup scene/map presentation hiện tại; kiểm tra nguồn ảnh A/B và ID/save đang có.
2. Import ảnh A nguyên vẹn; tạo World Map 2D có sáu marker đúng địa danh, hỗ trợ fit/zoom/pan và tooltip.
3. Tạo ảnh vùng núi lửa từ tham chiếu; duyệt thị giác để đúng đảo, đúng đường và không có UI bị bake vào tranh.
4. Nối vòng hoàn chỉnh: World → Volcano Region → node mission → battle → result → Volcano Region → World. Trong kiểm thử dùng save sandbox để mở vùng, không tự mở khóa progress chơi thật.
5. Hoàn thiện năm ảnh vùng khác, căn UV riêng sau khi ảnh có thật; thêm các tuyến màn.
6. Nối tất cả region vào dữ liệu cũ; kiểm tra save migration, Retry, Next và freeplay.
7. Rà nét ảnh, chữ, input, chuyển cảnh, loading và hiệu năng. Chỉ tối ưu/compress sau khi đánh giá chất lượng trên màn hình thật.
8. Bàn giao ảnh trước/sau, đường dẫn scene, cách mở, điều khiển, test thực chạy và giới hạn còn lại.

Chỉ gọi công cụ tạo ảnh khi đã được giao triển khai/tạo asset; yêu cầu hiện tại là soạn prompt. Khi tạo ảnh sau này, dùng ảnh tham chiếu thật và kiểm tra kết quả từng vùng. Không dùng một prompt text thuần bỏ qua ảnh người dùng rồi khẳng định đã phát triển từ ảnh gốc.

## 16. Checklist nghiệm thu

- World Map thực sự hiển thị ảnh A, không còn terrain/nhà/cây 3D thay ảnh.
- Chỉ có marker khu vực trên World Map; node cấp độ chỉ xuất hiện ở Region Map tương ứng.
- Bấm chấm xanh núi lửa mở tranh cận cảnh núi lửa, không vào trận ngay và không chỉ phóng một crop mờ.
- Sáu vùng có sáu ảnh riêng phù hợp địa danh và cùng phong cách.
- Node/route là UI độc lập; đổi trạng thái không phải sửa PNG.
- Mỗi vùng có đủ node 01–05, không trùng số/ID; chỉ huy dễ nhận ra.
- Marker giữ đúng địa điểm khi resize, zoom, pan, letterbox và thay tỷ lệ màn hình.
- Bấm khóa chỉ hiện điều kiện; spam click không mở hai vùng hoặc tải hai scene.
- Pan không biến thành click; thao tác trên panel không xuyên xuống ảnh.
- World→Region và Region→Battle là hai bước riêng với hiệu ứng đúng điểm được chọn.
- Về từ trận trở lại đúng ảnh vùng và node; về World giữ góc xem trước đó.
- Tiến trình bản cũ được giữ; Retry không nhân độ khó, freeplay không mở stage.
- Loading dùng unscaled time, có đường phục hồi khi lỗi, không mắc màn đen.
- Tranh không bị kéo giãn, chữ đủ dấu, node không quá nhỏ trên 720p/1080p/màn hình rộng.
- Asset ảnh không phụ thuộc Temp hoặc dịch vụ mạng lúc chạy game; kích thước và bộ nhớ đã được kiểm tra.
- Không xóa sáu scene battle, không phá renderer dưới nước, camera chiến đấu hoặc các môi trường khác.

## 17. Định nghĩa hoàn thành

Người chơi mở một bức tranh thế giới đúng ảnh đã gửi, nhìn thấy các chấm xanh nhỏ trên các địa danh. Bấm vào núi lửa được chuyển mượt sang một bức tranh riêng đẹp và rõ của khu núi lửa; trong đó có tuyến màn 01–05 tiến dần tới chỉ huy như tinh thần ảnh B. Bấm màn đã mở sẽ zoom/mờ rồi vào scene núi lửa đang có. Thắng/thua, thử lại, về ảnh vùng và về ảnh thế giới đều hoạt động. Năm môi trường còn lại có cùng chất lượng và luồng tương tác, không cần mô hình 3D cho phần chọn màn.
