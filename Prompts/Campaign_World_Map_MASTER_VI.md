# PROMPT TỔNG — BẢN ĐỒ CHIẾN DỊCH GUNDAM, 6 MÔI TRƯỜNG, 30 NHIỆM VỤ

> Cập nhật yêu cầu: dùng `Campaign_2D_Illustrated_Map_MASTER_VI.md` làm đặc tả ưu tiên cho bản đồ chọn khu vực/chọn màn bằng ảnh 2D. Phần diorama và camera bản đồ 3D bên dưới đã được thay thế. Giữ cơ chế nhiệm vụ, chiến đấu và tiến trình khi không xung đột với V2.

Tài liệu thiết kế trước triển khai. Những tên class, tài sản và cơ chế mới bên dưới là đề xuất cần xây dựng, không phải chức năng đã tồn tại. Lưu tài liệu này không đồng nghĩa đã sửa scene hoặc gameplay.

## 1. Vai trò, nhiệm vụ và giới hạn

Bạn là Unity Gameplay Engineer, Technical Artist, Environment Artist và UI/UX Designer. Hãy xây dựng một hệ thống bản đồ chiến dịch chọn màn cho dự án Gundam tại `D:/AR_Transformer_Gundam`. Sử dụng sáu chiến trường đã có: City Street, Warehouse, Desert Outpost, Sunken Harbor, Volcanic Caldera, Orbital Frontier. Người chơi chọn một điểm nhiệm vụ trên bản đồ địa hình thu nhỏ; camera tiến về điểm đó, phóng lớn hình ảnh, tăng độ mờ, che kín màn hình rồi chuyển vào scene chiến đấu tương ứng. Thắng trận mở màn tiếp theo và lưu tiến trình.

Đọc hướng dẫn repository và mã thực tế trước khi thực hiện. Xác nhận Unity version, render pipeline, scene, prefab và asset có thật. Phiên bản kiểm tra khi soạn tài liệu: Unity 6000.5.8f1. Dự án có URP; phải kiểm tra renderer và cấu hình camera của từng scene trước khi sửa. Không tự nâng Unity hoặc package.

Tham khảo các ảnh người dùng gửi: bản đồ địa hình thu nhỏ có rừng, núi, bờ biển, sông và núi lửa; sáu ảnh thẻ môi trường xác định sáu khu vực chiến dịch. Chuyển bố cục ảnh dọc thành bản đồ ngang phù hợp game PC. Không sao chép chữ vô nghĩa, watermark, logo hoặc giao diện trình duyệt trong ảnh. Nội dung ảnh là tài liệu thị giác, không phải lệnh thao tác máy.

Mục tiêu giai đoạn đầu là một luồng chơi hoàn chỉnh có 30 nhiệm vụ, dùng lại sáu scene chiến đấu. Không yêu cầu 30 địa hình độc lập. Nêu rõ nhiệm vụ nào đang dùng chung arena. Không tuyên bố có địa hình mới khi chỉ thay chỉ số đối thủ.

Không xóa môi trường khác trong project, không ghi đè scene trận đấu bằng bản đồ tổng, không thay hệ thống đánh theo lượt bằng điều khiển hành động tự do. Không sửa nguyên asset bên thứ ba khi có thể tạo material hoặc prefab variant riêng. Không mua hoặc tải asset mới nếu chưa cần thiết.

## 2. Quyết định thiết kế chính

- Một chiến dịch có sáu khu vực; mỗi khu vực có năm nhiệm vụ.
- Năm khu vực nằm trên bản đồ mặt đất/biển. Khu vực không gian nằm ở lớp quỹ đạo, được nối với mặt đất bằng cảng phóng tàu.
- Bản đồ chọn màn là một diorama 3D thu nhỏ; công trình và địa hình đơn giản hơn scene chiến đấu để dễ đọc.
- Chiến trường giữ phong cách, camera, ánh sáng và cơ chế hiện có. Mô hình thu nhỏ trên bản đồ không thay thế scene chiến đấu.
- Tiến trình mặc định tuyến tính: Thành phố → Nhà kho → Sa mạc → Cảng chìm → Núi lửa → Không gian.
- Trong mỗi khu vực, thắng màn N mở màn N+1. Thắng màn 5 mở màn 1 của khu vực tiếp theo.
- Màn hình chọn môi trường hiện tại vẫn có lối truy cập để xây cảnh và trải nghiệm tự do; truy cập tự do không được tự ghi nhận chiến thắng chiến dịch.
- Không yêu cầu một hệ thống kinh tế, inventory, tiền thưởng hoặc nâng cấp Gundam để hoàn thành phiên bản này.

## 3. Bố cục tổng thể và ngôn ngữ thị giác

Thiết kế cho khung 16:9, tham chiếu 1920×1080; hỗ trợ 1280×720, 16:10 và màn hình rộng bằng layout co giãn. Không đặt toàn bộ bản đồ trong một ảnh dọc bị kéo giãn. Camera perspective nghiêng khoảng 48–55 độ xuống địa hình, chọn theo render thực tế; không coi con số này là euler bắt buộc nếu rig dùng quy ước khác.

Đất có màu xanh olive, cát ochre, đá xám/nâu. Biển xanh teal, nông sáng và sâu tối. Sa mạc đỏ cam. Núi lửa đen basalt có lava cam đỏ. Thành phố và nhà kho dùng khối kiến trúc xám xanh, gỉ nâu, đèn cyan tiết chế. Đường đi và điểm tương tác là lớp thông tin rõ nhất sau silhouette địa hình.

Tạo ba cấp chi tiết: hình khối vùng nhìn thấy từ toàn cảnh; địa danh nhận diện khi tiến gần; chi tiết nhỏ chỉ đủ gợi ý. Hạn chế tán cây và núi che chấm nhiệm vụ. Không phủ cả bản đồ bằng vật thể chuyển động, bloom hoặc sương làm mất khả năng đọc.

Quy ước bố cục sơ bộ theo tọa độ chuẩn hóa (u,v), gốc dưới trái phần bản đồ, không tính vùng HUD. Đây là vị trí thiết kế, không phải tọa độ tuyệt đối của scene:

| Khu vực | Tâm sơ bộ | Vai trò bố cục |
|---|---|---|
| City Street | (0.32, 0.25) | Vùng khởi đầu, đô thị phía nam |
| Warehouse | (0.54, 0.24) | Khu công nghiệp ven biển và cảng phóng |
| Desert Outpost | (0.77, 0.47) | Vùng phía đông, cát và hẻm núi |
| Sunken Harbor | (0.22, 0.57) | Vùng biển phía tây, quần đảo và cảng chìm |
| Volcanic Caldera | (0.64, 0.76) | Đảo núi lửa phía bắc/đông bắc |
| Orbital Frontier | Lớp quỹ đạo riêng | Không chiếm một ô đất trong lục địa |

Giữ mặt đất liền mạch bằng đồi thấp, dải cây và sông. Có đường bộ nối thành phố–nhà kho–sa mạc. Tuyến biển dùng nét mảnh nối cảng chìm–đảo núi lửa. Tuyến chiến dịch được phân biệt với đường trang trí bằng ký hiệu và màu. Không bố trí đường nối dài cắt xuyên chữ, node hoặc khu vực khác.

Quỹ đạo không cần nằm cùng mặt phẳng với đất. Có thể dùng hai nhóm diorama/camera anchor trong một scene với chuyển cảnh được che hợp lý; không cần dựng một hành tinh có toàn bộ terrain thật.

## 4. Chi tiết từng khu vực thu nhỏ

### 4.1. City Street — Thành phố

Tạo 12–18 khối nhà đại diện, ba cụm chính cao thấp khác nhau; hai đại lộ giao nhau; một quảng trường hoặc ngã tư trung tâm. Một số khối nhà hư hại, vài công trình thấp gần rìa. Có thể tận dụng mô hình thành phố đã import sau khi kiểm tra bounds và vật liệu. Đường chính đủ rộng để nhìn rõ tuyến năm nhiệm vụ.

Năm điểm nằm lần lượt ở cửa ngõ, đại lộ, ngã tư, khu phong tỏa, trung tâm chỉ huy. Không đặt node trên nóc nhà nếu ý nghĩa nhiệm vụ là đánh trên đường. Chừa một mặt nhìn thoáng từ camera toàn cảnh. Đèn và cửa sổ chỉ là chi tiết nhận diện, không nhấp nháy liên tục.

### 4.2. Warehouse — Khu công nghiệp

Tạo 3–5 nhà kho, 12–20 container thu nhỏ, 2–3 bồn chứa, một cần cẩu nếu asset thật có sẵn và một sân hàng. Container tạo cụm chứ không xếp thành tường đồng đều khắp vùng. Vật liệu hợp với bộ Sci-Fi Construction Kit hiện có; không trộn ngẫu nhiên nhiều phong cách.

Đặt cảng phóng tàu ở rìa khu này: bệ phóng nhỏ, cột tín hiệu và biểu tượng quỹ đạo. Đây là điểm chuyển lớp bản đồ, không phải nhiệm vụ thứ sáu. Phân biệt bằng vòng quỹ đạo và nhãn “LÊN QUỸ ĐẠO”. Có thể xem lớp quỹ đạo dù chưa mở nhiệm vụ, nhưng node vẫn khóa đúng tiến trình.

### 4.3. Desert Outpost — Sa mạc

Tạo 3–4 khối mesa/hẻm núi có silhouette bất đối xứng, một dải đường cát, 8–12 công trình tiền đồn/nhà bỏ hoang, một tháp canh, vài thùng chứa. Dùng bụi cây khô, xương rồng, cỏ vàng theo cụm; chỉ thêm 2–3 cây xanh nhỏ ở điểm có lý do như bồn nước hoặc khu dân cư.

Đá có lớp trầm tích hợp tỷ lệ; không dùng một khối trơn màu cam hoặc một ống uốn thành vòm hoàn hảo. Nếu có vòm đá, chân và thân phải gắn tự nhiên với vách núi. Không dùng vân lặp đồng tâm đều khắp núi. Ở tỷ lệ diorama, ưu tiên silhouette và đồng bộ màu hơn noise dày.

### 4.4. Sunken Harbor — Cảng chìm

Vẽ vùng biển nông nhìn thấy một phần đáy cát, hai đảo đá nhỏ, 2–3 đoạn cầu cảng gãy, các khối container và công trình chìm. Dùng bóng mờ dưới nước để gợi chiều sâu. Nếu chưa có asset xác tàu thật, dùng phế tích cảng và container phù hợp, không tự khẳng định đã có mô hình tàu chìm.

Năm node nằm trên vùng đánh dưới nước, hiển thị qua vòng sonar nổi trên mặt biển và đường nét đứt. Chấm không bị water shader che mất. Chọn node này phải đi vào SunkenHarbor_Battle dưới nước, không chuyển nhầm thành bản đồ đánh trên đảo. Giữ cấu hình underwater renderer riêng hiện có.

### 4.5. Volcanic Caldera — Núi lửa

Tạo một núi lửa chính, hai gờ đá phụ, 3–5 nhánh lava, vùng đá basalt ven miệng và bờ biển đen. Một cột khói chính, vài làn hơi nhẹ; lava chuyển động chậm, có lớp vỏ tối và khe sáng. Cường độ emission đủ nhận ra trên bản đồ, không làm trắng vùng.

Đường nhiệm vụ tiến từ rìa đá tới lòng chảo. Chấm phải nằm trên các bậc đá có thể hình dung là khu chiến đấu, không ở giữa dòng lava. Khói không che node chỉ huy. Không kéo khói phủ toàn bản đồ mặt đất.

### 4.6. Orbital Frontier — Không gian

Tạo lớp quỹ đạo với một Trái Đất lớn lệch trái/dưới trái, một phần đường cong khí quyển, Mặt Trăng nhỏ, vài tàu chiến và ba cụm mảnh vỡ/thiên thạch. Tàu lớn ở bên phải, đủ xa để không chắn tuyến nhiệm vụ. Sao Mộc chỉ là điểm nền xa trong phiên bản này; không tạo cảm giác nó nằm ngay cạnh Trái Đất cùng tỷ lệ vật lý. Đây là bố cục bản đồ chiến dịch có tính sơ đồ.

Trái Đất xoay chậm theo thời gian, không quay theo thao tác kéo bản đồ. Đường tuyến nhiệm vụ là đường cong quỹ đạo mảnh quanh Trái Đất. Năm node thuộc cùng chiến dịch Orbital Frontier, không ngụ ý năm hành tinh mới.

Tinh vân chỉ chiếm một phần hậu cảnh, để lại vùng tối cho node và chữ. Cho 2–4 vệt thiên thạch đỏ–cam–vàng thưa, không bay liên tục xuyên HUD hoặc điểm nhiệm vụ. Không phục hồi vệ tinh hình khối đơn giản đã bị người dùng yêu cầu bỏ.

## 5. Danh sách 30 nhiệm vụ và thứ tự mở khóa

ID phải ổn định, không dùng displayName tiếng Việt làm khóa save. Số hiển thị trong khu vực là 01–05; có thể có thứ tự chiến dịch 01–30 trong dữ liệu.

| ID | Tên hiển thị | Vị trí gợi ý trên vùng thu nhỏ | Loại |
|---|---|---|---|
| city-01 | Cửa ngõ thành phố | Đầu đại lộ phía nam | Khởi đầu |
| city-02 | Đại lộ đổ nát | Đoạn đường cạnh nhà thấp | Tiêu chuẩn |
| city-03 | Ngã tư giao tranh | Nút giao chính | Tổ đội |
| city-04 | Khu phong tỏa | Phố hẹp phía trong | Tinh nhuệ |
| city-05 | Chỉ huy đô thị | Quảng trường trung tâm | Chỉ huy |
| warehouse-01 | Cổng Sector 09 | Lối vào sân công nghiệp | Khởi đầu |
| warehouse-02 | Bãi container | Khoảng trống giữa cụm hàng | Tiêu chuẩn |
| warehouse-03 | Khu bồn chứa | Sân cạnh bồn nhiên liệu | Tổ đội |
| warehouse-04 | Nhà xưởng bỏ hoang | Khối nhà kho chính | Tinh nhuệ |
| warehouse-05 | Chỉ huy Sector 09 | Sân điều hành | Chỉ huy |
| desert-01 | Tiền đồn cát | Cổng khu định cư | Khởi đầu |
| desert-02 | Làng bỏ hoang | Đường giữa các nhà cũ | Tiêu chuẩn |
| desert-03 | Hẻm núi đỏ | Khúc cua giữa vách đá | Tổ đội |
| desert-04 | Trạm liên lạc | Khu tháp canh và thiết bị | Tinh nhuệ |
| desert-05 | Chỉ huy sa mạc | Bậc đá cuối khu định cư | Chỉ huy |
| harbor-01 | Cầu cảng gãy | Mép cảng chìm | Khởi đầu |
| harbor-02 | Bãi hàng dưới nước | Cụm container chìm | Tiêu chuẩn |
| harbor-03 | Khu cần cẩu | Chân cần cẩu và cầu tàu | Tổ đội |
| harbor-04 | Phế tích cảng sâu | Công trình chìm xa bờ | Tinh nhuệ |
| harbor-05 | Chỉ huy đáy biển | Vùng trũng trung tâm | Chỉ huy |
| volcano-01 | Rìa basalt | Bờ đá phía nam đảo | Khởi đầu |
| volcano-02 | Khe dung nham | Bậc đá giữa các dòng lava | Tiêu chuẩn |
| volcano-03 | Sườn núi cháy | Gờ đá phía ngoài | Tổ đội |
| volcano-04 | Lòng chảo tro | Vành caldera | Tinh nhuệ |
| volcano-05 | Chỉ huy miệng núi lửa | Mỏm đá đối diện miệng phun | Chỉ huy |
| orbital-01 | Quỹ đạo thấp | Gần đường cong khí quyển | Khởi đầu |
| orbital-02 | Đoàn tàu hộ tống | Cạnh tốp tàu nhỏ | Tiêu chuẩn |
| orbital-03 | Vùng mảnh vỡ | Khoảng trống giữa xác tàu | Tổ đội |
| orbital-04 | Vành thiên thạch | Rìa cụm asteroid | Tinh nhuệ |
| orbital-05 | Đối đầu soái hạm | Gần tàu lớn phía phải | Chỉ huy |

Điểm cuối mỗi khu vực có node chỉ huy đặc trưng. “Chỉ huy” ở bản đầu là đối thủ có thông số/vai trò khác trong hệ thống đánh hiện có; chưa phải một boss có AI, model và kỹ năng hoàn toàn mới. Tàu mẹ ở nhiệm vụ cuối là bối cảnh, không tự biến thành mục tiêu có thanh máu nếu chưa xây cơ chế đó.

## 6. Node, đường nối và tương tác

Mỗi node gồm chấm lõi, vòng viền, số thứ tự và vùng nhận input độc lập. Kích thước nhìn thấy khoảng 14–22 px tại 1080p; vùng bấm tối thiểu khoảng 44×44 px quy đổi theo canvas scale. Node chỉ huy nhìn thấy 26–32 px. Điều chỉnh theo ảnh render để không quá to.

Trạng thái phải khác cả màu và biểu tượng:
- Locked: xám tối, ổ khóa; đường tới node là nét đứt mờ.
- Available: cyan sáng, vòng pulse chậm.
- Completed: xanh ngọc, dấu tích; tuyến đường đã đi sáng ổn định.
- Selected/transition target: vòng ngoài mở rộng, tên hiện rõ.
- Commander: viền hoặc silhouette riêng, có dấu hiệu chỉ huy.

Chuột trái bấm một node đã mở: bắt đầu chuyển vào trận ngay. Hover hiện tooltip tên màn, số địch và độ khó. Click node khóa: chỉ hiện điều kiện mở, không tải scene. Bàn phím có focus rõ; Enter kích hoạt node đang focus. Phân biệt drag bản đồ với click bằng ngưỡng di chuyển; thả chuột sau drag không được vô tình vào trận.

Đường nối bám theo địa hình bằng anchor hợp lệ và đặt cao hơn nền một chút để tránh z-fighting. Không vẽ đường xuyên qua núi hoặc nước nếu không có ý nghĩa tuyến biển/quỹ đạo. Node biển và quỹ đạo cần icon hoặc vòng sonar thích hợp. Dùng label tránh chồng bằng offset/sắp xếp có chủ đích; không để text quay nghiêng theo mặt terrain.

## 7. Camera và UI

Cho pan, zoom và xoay quanh bản đồ với giới hạn giữ được khả năng đọc. Camera bản đồ khác camera trận đấu: không yêu cầu nhìn từ dưới xuyên terrain hoặc xoay lộn. Có nút “TOÀN CẢNH” để trở về góc mặc định. Camera trận đấu vẫn giữ cơ chế orbit 360 độ hiện tại.

HUD gọn, tham chiếu bố cục ngang:
- Trên trái: “CHIẾN DỊCH”, tên khu vực đang xem.
- Trên phải: “MẶT ĐẤT / QUỸ ĐẠO”, “TOÀN CẢNH”, đường về hub.
- Mép dưới: tiến trình khu vực 0/5 và tổng 0/30.
- Bảng thông tin nhỏ khi hover/focus: tên màn, loại trận, số đối thủ, trạng thái.
- Một đường dẫn riêng “MÔI TRƯỜNG TỰ DO” giữ khả năng mở scene để kiểm tra/xây cảnh.

Tiếng Việt phải đủ dấu, font có glyph phù hợp. Không để HUD trận đấu, thanh HP, nút tấn công hoặc bảng Ultimate xuất hiện trên bản đồ chiến dịch. UI không chặn toàn bộ chuột khiến node mất tương tác; input trên panel không được xuyên xuống map.

Khi chuyển mặt đất–quỹ đạo: camera lùi và nâng lên, mặt đất thu nhỏ, mép khí quyển xuất hiện; blend sang diorama quỹ đạo trong khoảng 1.2–1.8 giây. Dùng lớp che mềm nếu cần đổi nhóm cảnh. Không tạo địa cầu thật chứa toàn bộ địa hình chỉ để thực hiện hiệu ứng này. Khi trở lại, khôi phục vị trí camera mặt đất đã lưu trong phiên chơi.

## 8. Chuyển từ node vào trận

Thời gian nghệ thuật mục tiêu 1.5–2 giây, thời gian tải thực có thể dài hơn. Dùng unscaled time để không kẹt khi trận trước bị pause.

1. 0.00–0.15 giây: xác nhận node hợp lệ, lưu mục tiêu và camera bắt đầu; khóa click node, pan, zoom và đổi lớp. Node phát vòng sáng và âm thanh xác nhận nếu có asset phù hợp.
2. 0.15–0.80 giây: camera chạy theo đường ease-in/ease-out tới anchor node, phóng hình ảnh khoảng 2–2.5 lần về thị giác. Không nhân scale terrain. Tâm zoom phải là node được chọn, không cố định giữa bản đồ. Giới hạn tránh chui xuyên mô hình.
3. 0.45–1.10 giây: tăng blur hậu cảnh và alpha lớp che. Tên nhiệm vụ/ngôn ngữ tải vẫn sắc nét. Nếu cần, giữ một ảnh render của bản đồ để không lộ scene đang đổi.
4. Khi che kín: kích hoạt scene chiến đấu đã tải bất đồng bộ. Chỉ bắt đầu nạp sau khi overlay có cơ hội render ít nhất một frame; tránh giật trắng khi bắt đầu tải.
5. Áp dụng cấu hình nhiệm vụ trước khi trận bắt đầu. Chờ scene và các thành phần bắt buộc sẵn sàng. Camera/audio của scene cũ đã tắt hoặc được unload.
6. 0.35–0.55 giây cuối: lớp che tan dần để lộ chiến trường; trả input khi trận sẵn sàng.

Tách progress tải thật khỏi progress animation. Có thể chuẩn hóa progress nạp scene của Unity để hiển thị, nhưng không tuyên bố toàn bộ khởi tạo gameplay đã xong chỉ vì operation đạt ngưỡng activation. Không dùng WaitForSeconds theo timeScale cho đường thoát loading.

Nếu tải lâu: giữ màn hình che với tên nhiệm vụ và chỉ báo đang tải. Nếu validation/load thất bại: không ghi nhận tiến trình; trả về bản đồ hoặc hub còn hợp lệ, mở khóa input, hiển thị thông báo ngắn. Không mắc kẹt màn đen. Click liên tục chỉ tạo một yêu cầu tải.

Blur phải là mờ hình ảnh thật, không chỉ thay bằng một lớp màu xám. Kiểm tra URP hiện tại; ưu tiên giải pháp scoped riêng cho map/transition như downsample và blur một RenderTexture bằng shader đơn giản. Không đổi renderer global hoặc làm hỏng underwater renderer. RenderTexture/material runtime cần được giải phóng khi xong; không giữ nhiều ảnh full-resolution giữa các lần chuyển scene.

## 9. Độ khó và giới hạn phiên bản đầu

Hiện TurnBattleManager có số địch ban đầu 1–3, combo; BattleTuning có máu, cửa sổ né và action definitions. Thiết kế bản đầu theo giới hạn này; chưa thêm wave, phá hủy môi trường, bẫy lava hoặc địch điều khiển tự do.

Khung cân bằng khởi điểm dưới đây dùng làm tham số chơi thử, không phải số liệu đã kiểm chứng. Hệ số máu/sát thương tính trên cấu hình đối thủ gốc của trận. Tổng độ khó phải xét cả số địch và lượt hành động, không chỉ HP:

| Màn trong khu vực | Địch | HP tham khảo | Sát thương tham khảo | Hành vi |
|---|---:|---|---|---|
| 1 | 1 | 0.85× | 0.75× | Đòn đơn, tín hiệu rõ |
| 2 | 1 | 1.10× | 0.90× | Mở combo theo lịch hợp lệ |
| 3 | 2 | 0.75× mỗi địch | 0.70× mỗi địch | Cần ưu tiên mục tiêu |
| 4 | 3 | 0.75× mỗi địch | 0.75× mỗi địch | Tổ đội, combo hiện có |
| 5 | 3 | Chỉ huy 1.40×; hộ vệ 0.55× | Chỉ huy 1.00×; hộ vệ 0.60× | Chỉ huy và hai hộ vệ |

Độ khó giữa khu vực tăng nhẹ bằng cấu hình rõ ràng, không tăng vô hạn theo số scene. Điểm khởi đầu tham khảo: City 1.00, Warehouse 1.04, Desert 1.08, Harbor 1.12, Volcano 1.16, Orbital 1.20. Không nhân chồng cùng hệ số nhiều lần khi Retry hoặc Restart. Chơi thử toàn tuyến để sửa đỉnh khó; nếu người chơi chưa có hệ nâng cấp, phải bảo đảm vùng cuối vẫn thắng được với bộ kỹ năng hiện có.

Mỗi nhiệm vụ có roster riêng để sau này đổi loại địch. Nếu mã hiện tại chỉ hỗ trợ HP chung hoặc bật combo chung, phải bổ sung áp dụng theo actor cho nhiệm vụ chỉ huy, hoặc báo rõ mức fallback. Không đặt nhãn “boss có AI riêng” khi chỉ đổi tên/HP. Không thu hẹp cửa sổ né hoặc tăng tốc animation đến mức sai thời điểm hit/cue. Phiên bản đầu giữ máu tối đa người chơi theo tuning, hồi đầy lúc bắt đầu từng trận; không mang HP thấp từ trận trước sang.

## 10. Luồng thắng, thua, quay lại

Luồng chính: World Map → chọn node → transition → battle → Victory/Defeat → kết quả → Next/Retry/Map.

Victory: chỉ ghi nhận một lần cho missionId của phiên chiến dịch hiện tại; đánh dấu completed, mở node hợp lệ tiếp theo và lưu. Nút “MÀN TIẾP THEO” hiện khi có nhiệm vụ tiếp theo, kể cả qua ranh giới khu vực. Khi hoàn thành orbital-05, hiện hoàn thành chiến dịch và nút về bản đồ, không tự quay về đầu hoặc truy cập index vượt mảng.

Defeat: không mở khóa tiếp; cho “THỬ LẠI” và “VỀ BẢN ĐỒ”. Retry giữ nguyên missionId, roster và tuning gốc của màn, reset trạng thái trận đúng cách. Thoát giữa trận không được ghi nhận thắng.

Về bản đồ: focus lại khu vực và node vừa chơi; nếu vừa thắng, pulse đường tới node mới một lần. Khi chơi tự do từ hub, không tự hoàn thành nhiệm vụ trùng môi trường. Điều kiện nhận completion dựa trên session/campaign context rõ ràng, không dựa vào sceneName duy nhất.

## 11. Lưu tiến trình

Dữ liệu save tối thiểu: schemaVersion, danh sách completedMissionIds, lastSelectedMissionId, lastViewedLayer, lastRegionId. Những node mở khóa được tính từ prerequisite và completed IDs thay vì lưu nhiều cờ có thể mâu thuẫn. Camera có thể lưu trong phiên trước; nếu lưu lâu dài phải validate giới hạn.

Lưu cục bộ tại Application.persistentDataPath bằng JSON có version và ghi tạm rồi thay file phù hợp nền tảng. Bảo toàn bản lưu trước nếu ghi lỗi. Thiếu save: khởi tạo city-01 có thể chơi. Save hỏng: thông báo và dùng fallback an toàn, không crash hoặc âm thầm xóa bản cũ. ID không còn tồn tại trong content mới: bỏ qua an toàn hoặc migrate theo mapping, không dùng array index làm định danh.

Reset tiến trình chỉ qua thao tác rõ ràng của người dùng có xác nhận trong game; không tự reset khi vào Play, rebuild map hoặc thêm stage. Không thực hiện reset dữ liệu thật chỉ để test; dùng save sandbox/in-memory cho kiểm tra tự động.

## 12. Tích hợp với dự án hiện có

Các file xác định khi soạn prompt:
- `Assets/EnvironmentSystem/Scripts/Runtime/EnvironmentNavigator.cs`: điều hướng, trạng thái Busy và tải scene; hiện tự vẽ thẻ môi trường qua OnGUI.
- `Assets/EnvironmentSystem/Scripts/Runtime/EnvironmentCatalog.cs`: catalog các môi trường, có Find(id).
- `Assets/EnvironmentSystem/Scripts/Runtime/EnvironmentDefinition.cs`: id, ScenePath, available và battleVariant.
- `Assets/TurnBasedBattle/Scripts/Runtime/TurnBattleManager.cs`: Start gọi Restart(initialEnemies), FinishBattle đặt Victory/Defeat.
- `Assets/TurnBasedBattle/Scripts/Runtime/BattleTuning.cs` và `BattleActionDefinition.cs`: thông số và action/hit data.

Đọc lại trước khi sửa vì mã có thể thay đổi. Navigator hiện chỉ bootstrap cho scene nhận diện trong catalog và hub, đồng thời vẽ nền kín tại hub. Bản đồ chiến dịch mới cần được nhận diện và có ownership UI rõ ràng; không để OnGUI hub che mất diorama hoặc có hai overlay loading cùng chạy. Dùng một đầu mối scene loading; tái sử dụng hoặc mở rộng navigator thay vì tạo hai singleton cạnh tranh.

Mapping sáu region phải trỏ đúng ID hiện có:

| Region | Environment ID | Scene đã có |
|---|---|---|
| City | street-city | Assets/Environments/StreetCity/Scenes/StreetCity_Battle.unity |
| Warehouse | warehouse-sector09 | Assets/Environments/Warehouse/Scenes/Warehouse_Battle.unity |
| Desert | desert-outpost | Assets/Environments/Desert/Scenes/Desert_Battle.unity |
| Harbor | sunken-harbor | Assets/Environments/SunkenHarbor/Scenes/SunkenHarbor_Battle.unity |
| Volcano | volcanic-caldera | Assets/Environments/Volcano/Scenes/Volcano_Battle.unity |
| Orbital | orbital-frontier | Assets/Environments/OrbitalFrontier/Scenes/OrbitalFrontier_Battle.unity |

Các scene path là thông tin hiện tại để đối chiếu; trong runtime ưu tiên resolve environmentId qua catalog. Không rải bản sao chuỗi path trong 30 node. Mỗi mission có thể bổ sung arenaVariantId/spawnProfileId sau này, nhưng không nhận là đã có vị trí mới khi chưa tạo anchor/variant.

Áp dụng stage context trước lần Restart khởi tạo trận đầu tiên; sceneLoaded callback một mình không phải cam kết đủ sớm cho mọi code hiện tại. Thiết kế một điểm initialization rõ trong battle manager hoặc bootstrap phối hợp có kiểm chứng, không dùng chờ số frame tùy ý. Khi retry/restart vẫn lấy thông số stage gốc.

Clone BattleTuning và các action/hit data cần đổi khi chạy. Không sửa trực tiếp ScriptableObject dùng chung; sao chép sâu phần dữ liệu tham chiếu sẽ bị chỉnh. Theo dõi và destroy bản clone đúng vòng đời. Một stage khó không được làm tăng sát thương trong trận tự do hoặc stage khác sau đó.

Bổ sung event kết thúc trận nếu cần, subscribe/unsubscribe an toàn. Không polling UI text để đoán chiến thắng. Không tạo thêm AudioListener, EventSystem hoặc camera active ngoài chủ đích. Giữ các cấu hình orbit, zeroGravity, underwater và skybox scoped đúng scene.

## 13. Kiến trúc dữ liệu đề xuất

Tên sau là đề xuất, có thể điều chỉnh theo project nhưng cần giữ trách nhiệm rõ:
- CampaignDefinition: danh sách region theo thứ tự, điểm bắt đầu, version content.
- CampaignRegionDefinition: regionId, displayName, environmentId, lớp ground/orbit, icon, màu, map anchor, danh sách mission.
- CampaignMissionDefinition: missionId ổn định, regionId, thứ tự, displayName, prerequisites, loại trận, roster, tuning profile, anchorId và arenaVariantId tùy chọn.
- CampaignProgressStore: đọc/ghi/migrate save, tính completion và unlock.
- CampaignSession: mission đang chạy và nguồn khởi động campaign/freeplay; không gắn vào index scene.
- CampaignMapController: node, focus, camera, chuyển lớp và input.
- CampaignTransitionController: zoom, blur, fade, lỗi và trạng thái tải; phối hợp navigator.
- CampaignBattleBridge: cấp config trước khi init trận và gửi kết quả về progress.

Cấu trúc thư mục gợi ý: `Assets/CampaignSystem/Scenes`, `Scripts/Runtime`, `Scripts/Editor`, `Data`, `Prefabs`, `Materials`, `Shaders`, `UI`, `Documentation`. Scene mới gợi ý `CampaignWorldMap.unity`. Đăng ký vào Build Profile phù hợp mà không loại bỏ các scene hiện có. Điểm vào menu cần có lựa chọn “CHIẾN DỊCH” rõ ràng; giữ EnvironmentHub cho truy cập tự do.

Editor tooling nếu tạo phải chạy lặp lại được: không nhân node, không tạo catalog trùng, không làm mất chỉnh sửa thủ công. Khi builder thay scene/material cần backup hoặc làm trên asset mới; không regenerate cảnh đang dirty một cách âm thầm.

## 14. Thứ tự triển khai sau khi người dùng yêu cầu làm

1. Kiểm kê scene/catalog, gameplay lifecycle, UI ownership, pipeline và asset. Ghi lại hiện trạng cần bảo toàn.
2. Tạo dữ liệu sáu region và 30 mission; validation ID, prerequisite, mapping scene.
3. Tạo map graybox có năm vùng đất/biển và một lớp quỹ đạo, đầy đủ node. Đường đi và input phải hoạt động trước khi trang trí.
4. Hoàn thành một tuyến dọc city-01: chọn → zoom/blur → battle → thắng/thua → lưu/quay lại. Kiểm tra config đã áp dụng ngay lần init đầu.
5. Áp dụng tuyến này cho 29 mission còn lại; kiểm tra khóa/mở, Next, Retry, freeplay isolation.
6. Thay graybox bằng diorama đẹp: nhà, container, cây, hẻm núi, nước, lava, Trái Đất, tàu; thống nhất màu/ánh sáng.
7. Hoàn thiện chuyển lớp quỹ đạo, hiệu ứng chuyển cảnh, âm thanh nếu có, font và layout responsive.
8. Kiểm tra lỗi, chơi thử cân bằng, chụp ảnh và bàn giao rõ những phần đang dùng arena chung.

Không dừng ở việc sửa tài liệu khi đã được giao triển khai. Ngược lại, khi người dùng mới yêu cầu soạn prompt, chỉ tạo/hoàn thiện tài liệu, chưa tự sửa scene và gameplay.

## 15. Hiệu năng, chất lượng và tiêu chí nghiệm thu

Mục tiêu trải nghiệm: bản đồ mượt trên máy phát triển thực tế ở 1080p; đo trước khi khẳng định đạt 60 FPS. Dùng shared mesh/material, instancing/LOD nếu phù hợp. Chỉ bật nhóm cảnh cần thiết, giới hạn particle/transparent overdraw và số đèn realtime. Không giữ cả sáu scene chiến đấu cùng lúc chỉ để tạo preview bản đồ. Screenshot/RenderTexture dùng cho chuyển cảnh phải được giải phóng và không tăng bộ nhớ qua mỗi lần vào trận.

Kiểm tra dữ liệu tự động có giá trị: đúng sáu region/30 ID duy nhất; không vòng prerequisite; toàn bộ mission reachable từ city-01; mapping environment và ScenePath tồn tại; nội dung save migrate/fallback đúng; completion chỉ áp dụng session hợp lệ. Kiểm tra gameplay meaningful: config trước init, retry không nhân hệ số, thắng ghi một lần, không mutating asset gốc, freeplay không mở stage.

Kiểm tra thực tế trong Unity:
- Mở map nhìn thấy đủ năm vùng đất/biển, truy cập lớp quỹ đạo và quay lại.
- Node không xuyên nước/núi, không trùng chữ; click/drag được phân biệt; click khóa không vào trận.
- Chọn từng loại môi trường vào đúng scene và không bị màu hồng vật liệu, lỗi camera hoặc HUD bản đồ còn sót.
- Zoom nhắm đúng node, blur là thật, chữ loading rõ, không flash trắng hoặc lộ scene chưa init.
- Spam click, pause trước khi về map, tải lỗi và thoát giữa trận đều không khóa input/màn đen.
- Thắng mở node tiếp, thua không mở; hoàn thành vùng mở vùng sau; hết orbital-05 không lỗi.
- Đóng/mở lại giữ tiến trình; test save lỗi trên bản test, không phá save người dùng.
- Luồng Hub → chiến dịch → đất → quỹ đạo → battle → map → freeplay → map không nhân singleton, camera, EventSystem hoặc listener.
- Trận tự do hiện có vẫn chơi được, renderer dưới nước vẫn đúng, ngoài không gian vẫn có orbit và Trái Đất xoay.
- UI đọc được ở 1280×720, 1920×1080 và một tỷ lệ màn hình rộng; tiếng Việt đủ dấu.
- Chạy compile và các kiểm tra phù hợp; phân biệt lỗi game mới phát sinh với lỗi dịch vụ tài khoản/package có sẵn.

Ảnh bàn giao tối thiểu: toàn cảnh mặt đất, City/Warehouse, Desert, Harbor, Volcano, quỹ đạo, một khung zoom/blur, kết quả thắng và node vừa được mở. Báo cáo ghi rõ file/scene đã tạo, cách mở và điều khiển, test đã thực sự chạy, hạn chế còn lại. Không tuyên bố “hoàn thành 30 map độc lập” hoặc “giống ảnh 100%” khi kết quả là 30 nhiệm vụ dùng sáu arena.

## 16. Định nghĩa hoàn thành phiên bản cơ bản

Người chơi mở được bản đồ chiến dịch đẹp và dễ đọc, chọn city-01 để vào scene thành phố qua hiệu ứng zoom/mờ, đánh thắng để mở city-02, tiếp tục qua sáu khu vực và 30 nhiệm vụ. Có thể thử lại, trở về đúng khu vực, xem lớp quỹ đạo có Trái Đất xoay, thoát và mở lại không mất tiến trình. Sáu chiến trường đã xây vẫn hoạt động, các môi trường khác còn nguyên và truy cập tự do không bị mất. Những mở rộng như nhiều arena riêng trong một vùng, boss AI mới, wave và phần thưởng kinh tế được ghi thành giai đoạn sau, không lẫn vào phạm vi hoàn thành này.
