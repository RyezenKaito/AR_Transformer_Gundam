# KỊCH BẢN & BẢN THIẾT KẾ CHI TIẾT 15 SLIDE BẢO VỆ ĐỒ ÁN `AR_Transformer_Gundam`

> **Mục tiêu tài liệu**: Là cẩm nang hoàn chỉnh giúp bạn vừa **thiết kế PowerPoint / Canva chuẩn đẹp ngay lập tức** (có sẵn tỷ lệ bố cục, mã màu, cỡ chữ, tên file ảnh thật & chú thích từng ảnh), vừa có **kịch bản lời nói đầy đủ từng giây (~11 phút 30 giây)**, **kịch bản Live Demo từng bước (~4 phút 30 giây)** và **10 câu hỏi Q&A Hội đồng kèm đáp án chuẩn số liệu thực tế**.  
> **Thư mục ảnh đã gom sẵn**: **`Presentation/SlideImages/`** gồm **28 file ảnh & biểu đồ thực tế** (25 ảnh chụp trực tiếp trong game + 3 biểu đồ đối chứng Deep Learning Bot AI).

---

## HƯỚNG DẪN THIẾT KẾ CHUNG (STYLE GUIDE CHO POWERPOINT / CANVA)

- **Khổ Slide**: Widescreen `16:9` (`1920 × 1080 px`).
- **Bảng màu chủ đạo (Mecha Sci-Fi — đồng nhất 100% với giao diện trong game)**:
  - **Nền chính (Deep Navy)**: `#0A111F` hoặc gradient dọc `#0B1628` → `#070D18`
  - **Khung thẻ (Card Surface)**: `#112238` (độ trong suốt 85–90%, viền `1.5 px` màu `#2B5B78`)
  - **Màu nhấn chính (HUD Cyan)**: `#38BDF8` (tiêu đề phụ, đường kẻ nhấn, số liệu nổi bật)
  - **Màu nhấn cảnh báo / Chiêu cuối (Amber Gold)**: `#F59E0B` (Ultimate, Bot AI, điểm thưởng)
  - **Màu nhấn tích cực (Emerald Green)**: `#22C55E` (tỷ lệ thắng, kiểm thử đạt, `ONNX OK`)
  - **Chữ chính**: Trắng sáng `#F1F5F9` · **Chữ phụ / chú thích**: Xám xanh `#94A3B8`
- **Phông chữ gợi ý (hỗ trợ tiếng Việt chuẩn)**:
  - Tiêu đề Slide: `Montserrat ExtraBold` hoặc `Be Vietnam Pro Bold` (`32–36 pt`, in hoa)
  - Tiêu đề phụ (Subtitle): `Be Vietnam Pro Medium` (`16–18 pt`, màu `#38BDF8`)
  - Nội dung thẻ: `Be Vietnam Pro Regular / SemiBold` (`15–17 pt`, giãn dòng `1.25`)
  - Chú thích ảnh: `12–13 pt`, nền đen trong suốt `65%` đặt sát mép dưới ảnh
- **Phân bổ thời gian tổng (16 phút gọn gàng — không cháy giờ)**:
  - Trình bày 15 Slide: **11 phút 30 giây** (trung bình `40–55 giây/slide`)
  - Live Demo thực tế (Slide 14): **4 phút 30 giây**

---

## SLIDE 1 — TRANG BÌA *(Thời lượng: 30 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Tỷ lệ**: Ảnh nền toàn màn hình lệch phải (`65%`) kết hợp dải gradient tối `#0A111F` phủ từ trái (`100%` opacity) sang phải (`15%` opacity) để nổi bật chữ.
- **Vị trí các khối**:
  - Góc trên trái: Logo trường / Khoa + dòng nhỏ màu `#38BDF8`: `ĐỒ ÁN TỐT NGHIỆP / ĐỒ ÁN CHUYÊN NGÀNH · 2026`.
  - Giữa trái: Tiêu đề lớn `AR_TRANSFORMER_GUNDAM` (`44 pt`, trắng) + thanh gạch chân Cyan dài `120 px`.
  - Dưới tiêu đề: Tên đề tài tiếng Việt (`20 pt`) + dải 4 huy hiệu công nghệ cốt lõi (dạng viên thuốc bo góc viền Cyan).
  - Góc dưới trái: Khối thông tin Sinh viên thực hiện & Giảng viên hướng dẫn.

### 2. Ảnh thật đưa vào Slide
- `Presentation/SlideImages/Slide01_TrangBia_Hangar.png` *(Hangar 3D Gundam làm ảnh chủ đạo)*

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Tiêu đề**: **AR_TRANSFORMER_GUNDAM**
- **Tên đề tài**: *Xây dựng Game Chiến đấu Gundam 3D đánh theo lượt đa chiến trường — Nền tảng AR-Ready & Tích hợp Deep Learning*
- **4 công nghệ cốt lõi đã hoàn thiện**: `Unity 6 (URP 17.5)` · `AR Foundation 6.5.1 (AR-Ready)` · `Unity Inference Engine 2.6.1 (ONNX)` · `PyTorch / MediaPipe Deep Learning`
- **Thông tin**:
  - Sinh viên thực hiện: `[Điền Họ tên — MSSV]`
  - Giảng viên hướng dẫn: `[Điền Học vị + Họ tên GVHD]`
  - Khoa / Trường: `[Điền tên Khoa / Trường]` · Năm `2026`

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Kính chào quý Thầy Cô trong Hội đồng chấm đồ án. Em tên là `[Họ tên]`. Hôm nay em xin phép trình bày đồ án **AR_Transformer_Gundam** — một sản phẩm game chiến đấu Gundam 3D đánh theo lượt đa chiến trường, được xây dựng trên nền tảng Unity 6 theo kiến trúc **AR-Ready**, đồng thời huấn luyện và tích hợp thực tế hai hệ thống **Deep Learning**: nhận diện cử chỉ bàn tay và Bot AI tiến hóa trí tuệ qua 30 cấp độ bản đồ. Phần trình bày của em gồm 15 slide trong khoảng 11 phút, tiếp theo là 4 đến 5 phút demo trực tiếp sản phẩm."

---

## SLIDE 2 — TỔNG QUAN TRÒ CHƠI & PHẠM VI ĐỒ ÁN *(Thời lượng: 50 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Phần trên (35% chiều cao)**: Vẽ sơ đồ vòng lặp chơi gồm **4 khối nối mũi tên ngang** màu Cyan: `[1. Sảnh chờ & Trang bị]` → `[2. Chọn Chế độ / Chapter]` → `[3. Chiến đấu 3D + Né đòn]` → `[4. Nhận thưởng & Đối đầu Bot AI mạnh hơn]`.
- **Phần dưới (65% chiều cao)**: Chia **2 cột 50 / 50**:
  - **Cột trái (Khung viền Cyan)**: *Trải nghiệm Gameplay cốt lõi* (3 gạch đầu dòng lớn kèm icon).
  - **Cột phải (Khung viền Amber Gold)**: *Phạm vi thực hiện — Chốt rõ AR-Ready & Deep Learning* (giải thích thẳng và minh bạch ngay từ đầu).

### 2. Nội dung hiển thị trực tiếp trên Slide
- **Cột trái — Game chơi như thế nào?**:
  - **Thể loại**: Game hành động chiến thuật **3D đánh theo lượt** (`1v1` & `1v3`), góc nhìn **sau lưng Gundam** kết hợp **né đòn thời gian thực (`Space`)**.
  - **Hệ sinh thái hoàn chỉnh**: Sảnh chờ Hangar 3D, đổi 2 mẫu Gundam (**Unicorn** & **Strike Rouge**), Kho đồ, Lắp trang bị, Cửa hàng.
  - **Quy mô màn chơi**: **10 bản đồ 3D**, **Story Campaign (3 Chapter · 6 bản đồ chính)** và **World Map 2D gồm 30 màn**.
- **Cột phải — Chốt rõ Phạm vi Đồ án**:
  - **Tên gọi `AR_Transformer_Gundam`**: *Transformer* chỉ phong cách Mecha chuyển đổi trạng thái chiến đấu (Unicorn/Strike Rouge), không phải kiến trúc Transformer NLP.
  - **Mức độ AR (`AR-Ready`)**: Tích hợp sẵn `AR Foundation 6.5.1` (`ARCore/ARKit`), `XR Simulation`, cơ chế tách camera ngoài & nhận diện tay Webcam *(hiện chạy demo trên Unity PC, chưa đóng gói APK thực địa)*.
  - **Deep Learning chạy thật**: Model nhận diện cử chỉ tay (`99,44%`) và **Bot AI ONNX** suy luận trực tiếp trong game qua `Unity Inference Engine 2.6.1`.

### 3. Lời thuyết trình chi tiết (Speaker Notes)
> "Trước hết, em xin tóm tắt tổng quan sản phẩm và chốt rõ phạm vi đồ án để quý Thầy Cô dễ theo dõi. Thay vì chỉ dựng một màn thử nghiệm rời rạc, đồ án xây dựng vòng lặp game hoàn chỉnh gồm 4 bước: người chơi tùy biến Gundam trong Hangar 3D, chọn chế độ chơi hoặc chiến dịch, bước vào chiến đấu 3D đánh theo lượt kết hợp phản xạ né đòn, rồi nhận thưởng quay về nâng cấp và đối đầu Bot AI ngày càng thông minh hơn.  
> Em cũng xin làm rõ hai ý trong tên đề tài: chữ *Transformer* chỉ phong cách robot cơ khí chuyển đổi vũ khí và trạng thái chiến đấu chứ không phải mô hình Transformer trong xử lý ngôn ngữ; còn phần *AR* được đồ án hoàn thiện ở mức **AR-Ready** — tức đã cài sẵn AR Foundation, tách camera điều khiển và có bộ nhận diện cử chỉ tay qua webcam, trong khi giai đoạn này tập trung trình diễn trọn vẹn 10 chiến trường và 2 mô hình Deep Learning chạy thật trên Unity PC."

---

## SLIDE 3 — MÀN HÌNH TRANG CHỦ & SẢNH CHỜ HANGAR 3D *(Thời lượng: 45 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Bố cục**: Chia 2 tầng trên/dưới hoặc 2 cột lệch `60% ảnh / 40% nội dung`.
- **Khối ảnh (trái)**: Xếp chồng lệch 2 ảnh có viền phát sáng Cyan nhẹ (ảnh chính to phía trên, ảnh góc thấp lồng góc dưới phải).
- **Khối chữ (phải)**: 3 thẻ thông tin gọn + 1 hộp nổi liệt kê **5 chế độ chơi kết nối 2 chiều**.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide03_TrangChu_SanhCho.png` — *Chú thích*: `Màn hình Trang chủ HomeLobby — Hangar 3D & thanh điều hướng`
- `Presentation/SlideImages/Slide03_TrangChu_GocThap.png` — *Chú thích*: `Góc nhìn cận cảnh xoay tự do 360° quanh mô hình Gundam`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Trung tâm Hangar 3D tương tác**: Kéo chuột / chạm để **xoay ngắm Gundam 360°**, ánh sáng nhà chứa công nghiệp.
- **Thanh điều hướng nhanh**: `Sảnh chờ · Chiến đấu · Kho đồ · Cửa hàng` kèm số dư **Credits & Crystals** đồng bộ thời gian thực.
- **Màn hình Chiến đấu (`BATTLE`) tích hợp bản đồ 3D Hologram & 5 chế độ**:
  - `01 CAMPAIGN`: Story Campaign **3 Chapter / 6 bản đồ 3D thật**
  - `02 AI SKIRMISH`: Đấu nhanh `1v1 / 1v3` chọn trực tiếp từ ghim hologram
  - `03 WORLD MAP`: Bản đồ Chiến dịch 2D (**6 chiến tuyến / 30 màn**)
  - `04 TRAINING`: Sàn luyện tập Hangar · `05 ALL ARENAS`: Trung tâm mở cả **10 bản đồ**

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Đây là ảnh chụp thật màn hình Trang chủ khi người chơi vừa khởi động game. Ngay giữa trung tâm là nhà chứa Hangar 3D cho phép kéo xoay tự do 360 độ ngắm chi tiết Gundam. Thanh điều hướng ở trên cùng gom đầy đủ các phân hệ gồm Sảnh chờ, Chiến đấu, Kho đồ và Cửa hàng kèm số dư tiền tệ. Khi bấm vào Chiến đấu, một bản đồ 3D hologram hiện ra cho phép chọn nhanh 5 chế độ chơi — từ Story Campaign 3 Chapter, Đấu nhanh AI Skirmish, Bản đồ Thế giới 30 màn cho đến mở trực tiếp cả 10 chiến trường, và ở mọi màn đều có thể quay ngược về Sảnh chờ liền mạch."

---

## SLIDE 4 — CHỌN GUNDAM, KHO ĐỒ, TRANG BỊ & CỬA HÀNG *(Thời lượng: 45 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Phần trên (58% chiều cao)**: Đặt **2 ảnh thật song song 50 / 50** với chiều cao bằng nhau, bo góc `8 px`, có nhãn góc trên trái (`STRIKER SELECTION` và `INVENTORY & GEAR`).
- **Phần dưới (42% chiều cao)**: **3 thẻ ngang đều nhau** (`Chọn Gundam & Skin`, `Trang bị & Chỉ số`, `Cửa hàng & Phần thưởng`).

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide04_ChonGundam_Striker.png` — *Chú thích*: `Màn hình chọn đơn vị Gundam & tùy biến skin`
- `Presentation/SlideImages/Slide04_KhoDo_Inventory.png` — *Chú thích*: `Kho đồ, vật phẩm hỗ trợ & chỉ số nhân vật`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Chọn Gundam & Skin (`Striker`)**: Chuyển đổi tức thì giữa **Unicorn Gundam** và **Strike Rouge Ootori**, đổi màu sơn skin áp dụng thẳng vào chiến trường 3D.
- **Kho đồ & Trang bị (`Inventory / Weaponry`)**: Lắp bộ phận giáp, vũ khí và mang vật phẩm chuẩn bị xuất kích để tăng trực tiếp **HP · ARM · ATK · SPD**.
- **Cửa hàng & Tiến trình (`Shop & Economy`)**: Thắng trận nhận **Credits & F-Cores**, tự động lưu trạng thái để mua trang bị và nâng cấp cấp độ đơn vị.

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Để tạo động lực gắn bó qua nhiều màn chơi, game có đầy đủ hệ thống tùy biến nhân vật. Như quý Thầy Cô thấy ở ảnh bên trái, người chơi chuyển qua lại giữa Unicorn Gundam và Strike Rouge, đồng thời tùy chỉnh màu skin ngoại hình. Bên phải là màn hình Kho đồ và quản lý trang bị: các vật phẩm mua từ Cửa hàng bằng Credits và F-Core kiếm được sau chiến thắng sẽ cộng trực tiếp vào bốn chỉ số Máu, Giáp, Tấn công, Tốc độ và đồng bộ màu skin ngay khi bước vào trận đấu 3D."

---

## SLIDE 5 — TRẢI NGHIỆM CHIẾN ĐẤU 3D & GÓC NHÌN SAU LƯNG GUNDAM *(Thời lượng: 55 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Phần trên (54% chiều cao)**: **3 ảnh ngang bằng nhau (1/3 – 1/3 – 1/3)** thể hiện đúng 3 khoảnh khắc kinh điển trong một vòng đấu: *Chém kiếm → Bắn súng → Né đòn*.
- **Phần dưới (46% chiều cao)**: Chia 2 khung:
  - **Khung trái (55%)**: *Lượt của người chơi (4 hành động)* trình bày dạng 4 ô phím tắt gọn (`[1] Kiếm` · `[2] Súng` · `[3] Thủ` · `[R] Ult`).
  - **Khung phải (45%)**: *Lượt của địch & Camera 360°* nhấn mạnh **Né đúng nhịp (`Space`)** và **góc nhìn sau lưng Gundam**.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide05_ChienDau_KiemAnhSang.png` — *Chú thích*: `Phím [1]: Rút kiếm ánh sáng áp sát mục tiêu`
- `Presentation/SlideImages/Slide05_ChienDau_BanSung.png` — *Chú thích*: `Phím [2]: Súng năng lượng bắn tầm xa tại chỗ`
- `Presentation/SlideImages/Slide05_ChienDau_NeDon.png` — *Chú thích*: `Phím [Space]: Canh vạch vàng né trọn sát thương`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Góc nhìn chiến đấu sau lưng Gundam**: Đặt lệch nhẹ vai phải nhìn thẳng đội hình `1v1` hoặc chữ V `1v3` phía trước; kéo chuột phải xoay **360°**, cuộn zoom, nhấn `F` về góc gốc.
- **Lượt người chơi (4 kỹ năng chiến thuật)**:
  - `[1] Kiếm ánh sáng` (`100 DMG`, `+25% Ult`) · `[2] Súng năng lượng` (`180 DMG`, hồi 2 lượt)
  - `[3] Phòng thủ Guard` (giảm **50% sát thương**) · `[R] Chiêu cuối Earth Prison` (tốn `100% Ult`)
- **Lượt của địch — Phản xạ Né đòn (`Space`)**: Thanh cảnh báo nhịp đánh hiện rõ thời điểm bấm; né chuẩn tránh **100% sát thương** và cộng thưởng `+15% Ultimate`.

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Tiếp theo là trải nghiệm chiến đấu thực tế trong game. Toàn bộ các bản đồ và các Chapter Story đều sử dụng góc nhìn sau lưng Gundam, vừa thấy rõ nhân vật của mình vừa bao quát đội hình địch 1 đấu 1 hoặc 1 đấu 3 phía trước, đồng thời cho phép người chơi xoay camera 360 độ và zoom tự do. Ở lượt của mình, người chơi có 4 lựa chọn chiến thuật: chém kiếm cận chiến, bắn pháo năng lượng gây sát thương cao, bật khiên Guard giảm một nửa sát thương nhận vào, hoặc tung chiêu cuối. Đến lượt địch, game lồng ghép cơ chế canh nhịp bấm Space đúng vạch vàng để né sạch sát thương và nạp nhanh năng lượng chiêu cuối — điều này giúp game đánh theo lượt vẫn có cảm giác hành động rất kịch tính."

---

## SLIDE 6 — ĐIỂM NHẤN THỊ GIÁC: CHIÊU CUỐI `EARTH PRISON` *(Thời lượng: 40 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Phần trên (66% chiều cao)**: **2 ảnh lớn song song** có mũi tên nhỏ Cyan ở giữa (`Giai đoạn 1: Khởi động bay cao` → `Giai đoạn 2: Kích hoạt lồng năng lượng`).
- **Phần dưới (34% chiều cao)**: Dải **3 thẻ số liệu lớn (KPI Cards)** nằm ngang: `100% ULTIMATE` · `5 NHỊP · 360 DMG AOE` · `CAMERA 360° TỰ DO`.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide06_ChieuCuoi_BayCao.png` — *Chú thích*: `Bước 1: Động cơ phản lực đẩy Gundam bay cao khỏi mặt đất`
- `Presentation/SlideImages/Slide06_ChieuCuoi_EarthPrison.png` — *Chú thích*: `Bước 2: Triển khai lồng năng lượng & tia sét trùm toàn bộ địch`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Trình tự thi triển ấn tượng**: Đạt `100%` thanh Ultimate → Gundam kích hoạt thruster bay lơ lửng trên cao → phóng luồng năng lượng tạo **vòm giam giữ và tia sét** bao trùm toàn đội hình địch trong `8 giây`.
- **Hiệu quả chiến thuật**: Gây **5 nhịp sát thương liên hoàn** (`120 + 4×60 = 360 DMG`) lên toàn bộ mục tiêu cùng lúc.
- **Tương tác với Bot AI**: Ở các màn cấp cao, Bot Deep Learning nhận biết thanh Ultimate sắp đầy để tự dựng khiên `TacticalGuard` giảm `50%` sát thương chiêu này.

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Điểm nhấn thị giác lớn nhất trong trận đấu là chiêu cuối Earth Prison. Khi tích đủ 100% năng lượng, Gundam kích hoạt động cơ phản lực bay vọt lên không trung như ảnh bên trái, rồi phóng vòm năng lượng kèm sấm sét khóa toàn bộ kẻ địch bên dưới trong 8 giây, gây 5 nhịp sát thương diện rộng tổng 360 điểm. Một chi tiết thú vị là ở các màn cao, Bot AI Deep Learning của đồ án đã học được cách nhận diện nguy cơ từ chiêu cuối này để chủ động dựng khiên giảm sát thương."

---

## SLIDE 7 — HỆ THỐNG CHIẾN DỊCH: 3 CHAPTER STORY & 30 MÀN WORLD MAP *(Thời lượng: 50 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Cột trái (58%)**: Đặt ảnh lớn **Bản đồ Thế giới 2D** chiếm trọn chiều cao phần ảnh, phía dưới là 2 dòng chú thích ngắn.
- **Cột phải (42%)**:
  - Nửa trên: **2 ảnh nhỏ xếp cạnh nhau** (Bản đồ vùng Núi lửa & Bản đồ vùng Vũ trụ).
  - Nửa dưới: **Bảng nhỏ 3 hàng** liệt kê **3 Chapter Story (6 bản đồ thật)**.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide07_BanDoTheGioi_2D.png` — *Chú thích*: `Bản đồ Thế giới 2D minh họa (16:9) — hỗ trợ kéo & phóng to/thu nhỏ`
- `Presentation/SlideImages/Slide07_BanDoVung_NuiLua.png` — *Chú thích*: `Bản đồ vùng Núi lửa (5 màn)`
- `Presentation/SlideImages/Slide07_BanDoVung_VuTru.png` — *Chú thích*: `Bản đồ vùng Ngoài Vũ trụ (5 màn)`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **World Map 2D (`03 WORLD MAP`)**: **6 khu vực × 5 màn = 30 màn chơi** tăng dần độ khó (`1v1 → 1v2 → 1v3 & Boss`), tự động lưu tiến độ và mở khóa từng chặng.
- **Story Campaign (`01 CAMPAIGN` — 3 Chapter / 6 bản đồ thật, góc nhìn sau lưng Gundam)**:

| Chapter | Màn 01 | Màn 02 |
| :-: | --- | --- |
| **Chapter 1** | `1-1` City Street · Gundam | `1-2` Warehouse · Sector 09 |
| **Chapter 2** | `2-1` Desert Outpost · Red Canyon | `2-2` Sunken Harbor · Thalassa |
| **Chapter 3** | `3-1` Volcanic Caldera · Emberfall | `3-2` Orbital Frontier · Earthward |

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Để kết nối các chiến trường thành một hành trình liền mạch, đồ án thiết kế song song hai hệ thống chiến dịch. Bên trái là Bản đồ Thế giới 2D cho phép kéo xem và phóng to vào 6 chiến tuyến lớn — mỗi chiến tuyến có 5 màn nối tiếp nhau tạo thành 30 màn chơi tăng dần từ 1 đấu 1 lên 1 đấu 3 và Boss cuối vùng. Song song đó, chế độ Story Campaign chia thành 3 Chapter gồm đủ 6 bản đồ 3D chính với giao diện chọn màn, thông tin địch và góc nhìn sau lưng Gundam."

---

## SLIDE 8 — CHIẾN TRƯỜNG 3D (1): NÚI LỬA LAVA & NGOÀI VŨ TRỤ *(Thời lượng: 50 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Chia đôi 2 cột đều nhau (50 / 50)** có đường kẻ dọc mờ ngăn giữa:
  - **Cột trái — VOLCANIC CALDERA (Viền nhấn cam `#F97316`)**: 1 ảnh trận đấu lớn ở trên + 1 ảnh toàn cảnh nhỏ hơn ở dưới + 2 gạch đầu dòng cô đọng.
  - **Cột phải — ORBITAL FRONTIER (Viền nhấn tím/cyan `#38BDF8`)**: Bố cục đối xứng y hệt (2 ảnh + 2 gạch đầu dòng).
- *Nguyên tắc*: Ảnh chiếm `70%` diện tích, giữ slide thật thoáng mắt.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide08_Map_NuiLua_Lava.png` — *Chú thích*: `Giao chiến trên đảo basalt giữa hồ dung nham`
- `Presentation/SlideImages/Slide08_Map_NuiLua_ToanCanh.png` — *Chú thích*: `Toàn cảnh miệng núi lửa & bầu trời mây tro 360°`
- `Presentation/SlideImages/Slide08_Map_VuTru_Orbital.png` — *Chú thích*: `Gundam bay không trọng lực trước Trái Đất tự xoay`
- `Presentation/SlideImages/Slide08_Map_VuTru_ToanCanh.png` — *Chú thích*: `Hạm đội tàu chiến, tiểu hành tinh & thiên thạch bay lướt`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **1. Núi Lửa Dung Nham (`Volcanic Caldera · Emberfall`)**:
  - Đấu trên đảo đá basalt giữa hồ dung nham chảy động nhờ **shader advection** (không lặp texture cứng).
  - Hiệu ứng khói bốc quanh mặt lava, cột khói đỉnh núi và bầu trời mây tro chuyển động đủ 360°.
- **2. Ngoài Vũ Trụ (`Orbital Frontier · Earthward`)**:
  - Không mặt đất: Gundam chiến đấu ở **tư thế bay không trọng lực**, camera mở **`freeOrbit` 360°** (nhìn được cả từ phía dưới đội hình).
  - Trái Đất (ảnh vệ tinh NASA) tự xoay kèm mây khí quyển, hạm đội tàu chiến, tiểu hành tinh và **thiên thạch phát sáng bay lướt**.

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Tiếp theo em xin giới thiệu nhanh bộ sưu tập 10 môi trường 3D trong game, bắt đầu với 2 bản đồ khắc nghiệt nhất. Bên trái là Volcanic Caldera: hai bên giao chiến trên đảo đá basalt giữa hồ dung nham chảy động được xử lý bằng shader advection thay vì chạy ảnh tĩnh, bao quanh là khói nóng và mây tro 360 độ. Bên phải là Orbital Frontier: toàn bộ mặt đất được loại bỏ, Gundam chuyển sang trạng thái bay không trọng lực và camera mở khóa freeOrbit giúp xoay tự do cả trên lẫn dưới trước khung cảnh Trái Đất NASA tự xoay, hạm đội tàu chiến và các vệt thiên thạch lướt qua."

---

## SLIDE 9 — CHIẾN TRƯỜNG 3D (2): CẢNG CHÌM ĐÁY BIỂN & TIỀN ĐỒN SA MẠC *(Thời lượng: 45 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Chia đôi 2 cột đối xứng 50 / 50** giống Slide 8 để tạo nhịp thị giác nhất quán:
  - **Cột trái — SUNKEN HARBOR (Viền nhấn xanh ngọc `#06B6D4`)**: 2 ảnh + 2 ý kỹ thuật đắt giá.
  - **Cột phải — DESERT OUTPOST (Viền nhấn vàng cát `#EAB308`)**: 2 ảnh + 2 ý chính.

### 2. Ảnh thật & Chú thích
- `Presentation/SlideImages/Slide09_Map_DayBien_Harbor.png` — *Chú thích*: `Đáy biển sâu 42 m với cần cẩu cảng chìm & rong biển`
- `Presentation/SlideImages/Slide09_Map_DayBien_MatNuoc.png` — *Chú thích*: `Góc nhìn ngước lên mặt sóng xuyên sáng từ đáy biển`
- `Presentation/SlideImages/Slide09_Map_SaMac_Desert.png` — *Chú thích*: `Khu tiền đồn hoang mạc với công trình gỗ–tôn & bụi gió`
- `Presentation/SlideImages/Slide09_Map_SaMac_VachNui.png` — *Chú thích*: `Vách núi đá sa thạch & ánh nắng gắt đặc trưng`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **3. Cảng Chìm Đáy Biển (`Sunken Harbor · Thalassa`)**:
  - Sử dụng **URP Renderer riêng (`Index 1`)** mô phỏng quang học hấp thụ ánh sáng RGB ở độ sâu **42 m** và mặt sóng xuyên sáng phía trên.
  - Môi trường sống động: cần cẩu cảng đổ nát, đàn cá bơi, rong biển đung đưa và **bụi cát bùng lên khi Gundam tiếp đất**.
- **4. Tiền Đồn Sa Mạc (`Desert Outpost · Red Canyon`)**:
  - Bối cảnh khu tiền đồn hoang tàn giữa hẻm núi đá sa thạch, xương rồng, cây khô và lớp bụi gió thổi sát mặt đất.
  - Tông ánh sáng nắng gắt tương phản mạnh với 3 bản đồ tối/ẩm còn lại.

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Hai bản đồ tiếp theo mang sắc thái hoàn toàn đối lập. Sunken Harbor đưa trận đấu xuống độ sâu 42 mét dưới đáy biển; để tái hiện đúng sắc xanh hấp thụ ánh sáng dưới nước và hiệu ứng ngước nhìn xuyên lên mặt sóng như ảnh dưới, bản đồ này dùng một cấu hình URP Renderer riêng tách biệt, kèm đàn cá bơi, rong biển đung đưa và hạt cát bùng lên mỗi khi Gundam đáp chân. Đối lập hoàn toàn bên phải là Desert Outpost với nắng gắt, công trình hoang mạc, bụi gió sát mặt đất và vách núi sa thạch."

---

## SLIDE 10 — CHIẾN TRƯỜNG 3D (3): ĐÔ THỊ, NHÀ KHO, HANGAR & ĐẢO NGHIÊN CỨU *(Thời lượng: 40 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Lưới 2×2 gọn gàng**: 4 ô bằng nhau, mỗi ô có ảnh lớn phía trên (`78%`) và thanh tiêu đề + 1 dòng mô tả ngắn phía dưới (`22%`).
- **Huy hiệu góc trên phải Slide**: `TỔNG CỘNG: 10 MÔI TRƯỜNG 3D`.

### 2. Ảnh thật & Chú thích (Lưới 2×2)
- **Ô 1 (Trên trái)**: `Presentation/SlideImages/Slide10_Map_ThanhPho_City.png`
  - **5. City Street · Gundam**: Đại lộ nhựa rộng `18 m` kẹp giữa hai dãy cao ốc đô thị hiện đại.
- **Ô 2 (Trên phải)**: `Presentation/SlideImages/Slide10_Map_NhaKho_Warehouse.png`
  - **6. Warehouse · Sector 09**: Nhà kho công nghiệp Sci-Fi mái cao `18 m` với cầu đi bộ & container bao quanh.
- **Ô 3 (Dưới trái)**: `Presentation/SlideImages/Slide10_Map_SanhHangar_MegaKit.png`
  - **7–9. Sci-Fi Hangar · Sphere City · Sàn tập**: 3 đấu trường luyện tập cho phép đổi phông nền trực tiếp trong trận.
- **Ô 4 (Dưới phải)**: `Presentation/SlideImages/Slide10_Map_DaoNghienCuu_Biogear.png`
  - **10. Biogear Lab**: Đảo nghiên cứu giữa biển dùng cho khám phá tự do với tháp reactor & nhà vòm.

### 3. Lời thuyết trình chi tiết (Speaker Notes)
> "Hoàn thiện đủ 10 môi trường 3D trong dự án là 6 bối cảnh đô thị và khoa học viễn tưởng: Đại lộ Thành phố giữa hai dãy cao ốc, Nhà kho công nghiệp Sector 09 có cầu đi bộ trên cao, cụm 3 đấu trường luyện tập Sci-Fi Hangar, Sphere City và Sàn tập có thể đổi phông nền ngay trong trận, và Đảo nghiên cứu Biogear Lab. Tất cả 10 bản đồ đều mở nhanh chỉ bằng một cú bấm từ Sảnh chờ."

---

## SLIDE 11 — DEEP LEARNING (1): NHẬN DIỆN CỬ CHỈ BÀN TAY *(Thời lượng: 55 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Cột trái (48%)**:
  - Trên: Ảnh chụp cửa sổ Webcam chạy thật `python app.py` (thấy khung 21 khớp tay + nhãn cử chỉ) *(bạn chụp 1 ảnh webcam của chính bạn rồi chèn vào đây)*.
  - Dưới: Sơ đồ quy trình 3 bước ngang: `Webcam` → `MediaPipe (21 khớp tay)` → `MLP / LSTM (TFLite)` → `Lệnh điều khiển Gundam`.
- **Cột phải (52%)**:
  - Bảng kết quả 2 model (gọn 2 hàng, làm nổi số **99,44%** và **98,99%** bằng màu xanh `#22C55E`).
  - Lưới ánh xạ 6 cử chỉ tay vào hành động game (dạng icon + chữ ngắn).

### 2. Nội dung hiển thị trực tiếp trên Slide
- **Kết quả huấn luyện thực tế (~10.000 mẫu tọa độ khớp tay chuẩn hóa)**:

| Mô hình (TFLite) | Loại cử chỉ | Độ chính xác (Test) | Kích thước file | Thời gian suy luận |
| --- | --- | :-: | :-: | :-: |
| **Model 1 · MLP** | 4 cử chỉ tĩnh (1 frame) | **99,44%** | `8,9 KB` | `0,03 ms` |
| **Model 2 · LSTM** | 4 chuyển động động (16 frame) | **98,99%** | `54,5 KB` | `0,08 ms` |

- **Ánh xạ điều khiển Gundam (hướng tới chơi AR không chạm)**:
  - ✋ **Xòe tay (`Open`)** → Chém kiếm `[1]` · ✊ **Nắm tay (`Close`)** → Phòng thủ `[3]`
  - ☝️ **Chỉ ngón (`Pointer`)** → Bắn súng `[2]` · 👌 **Ký hiệu `OK`** → Chiêu cuối `[R]`
  - 🔄 **Xoay ngón (`Clockwise / Counter`)** → Xoay Camera 360° · 👋 **Vẫy nhanh (`Move`)** → Né đòn `[Space]`

### 3. Lời thuyết trình chi tiết (Speaker Notes)
> "Chuyển sang mảng Trí tuệ nhân tạo, ứng dụng Deep Learning thứ nhất của đồ án là hệ thống nhận diện cử chỉ bàn tay nhằm phục vụ điều khiển game không chạm cho chế độ Webcam và AR. Thay vì đưa cả ảnh RGB nặng vào mạng CNN, hệ thống dùng MediaPipe trích 21 điểm khớp bàn tay rồi chuẩn hóa tọa độ để đưa vào hai mạng học sâu siêu nhẹ do em huấn luyện và xuất ra định dạng TFLite: mạng MLP nhận diện cử chỉ tĩnh đạt 99,44% chỉ nặng 8,9 KB, và mạng LSTM theo dõi chuỗi 16 khung hình cho cử chỉ chuyển động đạt 98,99% nặng 54,5 KB. Nhờ mô hình cực gọn, thời gian suy luận dưới 0,1 mili-giây trên CPU thường, ánh xạ trực tiếp 6 thao tác từ chém kiếm, phòng thủ đến xoay camera và né đòn."

---

## SLIDE 12 — DEEP LEARNING (2): BOT AI MẠNH DẦN QUA 30 LEVEL (CHẠY LIVE ONNX) *(Thời lượng: 70 giây — Slide trọng tâm)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Phần trên (55% chiều cao)**: Đặt **2 biểu đồ thực nghiệm thật song song 50 / 50** (nền tối đồng nhất hoàn toàn với slide!).
- **Phần dưới (45% chiều cao)**: Chia 2 khối:
  - **Khối trái (48%)**: Giải thích cực gọn *Kiến trúc & Cơ chế mạnh dần 1 file ONNX*.
  - **Khối phải (52%)**: Bảng số liệu đối chứng 4 chính sách Bot tại Boss Level 30 (tô nổi dòng **PPO + GRU** màu xanh/cyan).

### 2. Ảnh thật & Chú thích (đã có sẵn trong `Presentation/SlideImages/`)
- `Presentation/SlideImages/Slide12_BotAI_WinRate_4Models.png` — *Chú thích*: `Tỷ lệ thắng của 4 chính sách Bot tăng tiến từ Level 1 → 30`
- `Presentation/SlideImages/Slide12_BotAI_Tactical_Lv30.png` — *Chú thích*: `Khả năng phá Guard & phòng thủ trước EarthPrison tại Boss Level 30`
- *(Ảnh dự phòng cho Q&A nếu thầy cô hỏi đường cong hội tụ)*: `Presentation/SlideImages/Slide12_BotAI_PPO_TrainingCurve.png`

### 3. Nội dung hiển thị trực tiếp trên Slide
- **Kiến trúc chạy live trong Unity (`GundamBotPolicy.onnx` · `247,6 KB` · sai số `1,91e-06`)**:
  - **Đầu vào**: `state[32]` (HP/Ult/Guard/Level/Map) + `opp_history[6×6]` (6 lượt gần nhất) + `action_mask[6]`.
  - **Mạng PPO + Unrolled GRU** mở rộng Bot lên **6 chiêu chiến thuật** (`QuickStrike`, `HeavyCombo`, `GuardBreak`, `DelayedFeint`, `TacticalGuard`, `SquadOverdrive`).
  - **Tăng sức mạnh mượt qua 30 Level bằng 1 model duy nhất**: Mở khóa chiêu theo vùng + giảm nhiệt độ **Boltzmann** $\tau(L): 2.0 \to 0.15$ + mở cổng đọc vị **GRU** $\alpha(L): 0 \to 1$ + tự cân bằng **DDA**.
- **Bảng đối chứng thực nghiệm (4 kiểu người chơi giả lập)**:

| Chính sách Bot | Win Lv.1 | Win Lv.15 | Win Lv.20 | **Win Lv.30** | Phá Guard (Lv.30) | **Thủ trước EarthPrison** |
| --- | :-: | :-: | :-: | :-: | :-: | :-: |
| Rule-Based Modulo *(Bot cũ)* | 0% | 0% | 6,2% | 12,5% | 0% | 0% |
| Heuristic Greedy *(1 bước)* | 0% | 12,5% | 28,8% | 51,2% | 43,3% | **0,0%** |
| **PPO + GRU (ONNX · Chính)** | **0%** | **20,0%** | **47,5%** | **53,8%** | **36,8%** | **57,1%** |
| Expectimax-AlphaZero *(MCTS)* | 0% | 16,7% | 41,7% | 45,8% | 34,1% | 43,1% |

### 4. Lời thuyết trình chi tiết (Speaker Notes)
> "Ứng dụng Deep Learning thứ hai là phần cải tiến Bot AI tiến hóa theo 30 màn chiến dịch — và hệ thống này đã được huấn luyện hoàn chỉnh, xuất ra chuẩn ONNX và chạy trực tiếp offline trong Unity bằng Unity Inference Engine 2.6.1.  
> Bài toán đặt ra là: nếu chỉ nhân máu và sát thương, người chơi không cảm thấy Bot thông minh hơn; còn nếu dùng thuật toán tham lam Greedy chỉ tính một bước, Bot luôn ham sát thương tức thời nên không bao giờ biết phòng thủ trước chiêu cuối Earth Prison.  
> Để giải quyết, em huấn luyện mô hình **PPO kết hợp nhánh GRU** trên bộ giả lập 348.000 bước, đọc trạng thái 32 chiều cùng lịch sử 6 lượt gần nhất của người chơi để chọn 1 trong 6 hành động chiến thuật. Chỉ với một file ONNX 247 KB, Bot mạnh dần từ màn 1 đến màn 30 nhờ mở khóa dần kỹ năng, giảm nhiệt độ Boltzmann từ 2,0 về 0,15 và mở dần cổng đọc vị GRU.  
> Nhìn vào hai biểu đồ đối chứng thực nghiệm: tại Boss màn 30, PPO+GRU đạt tỷ lệ thắng **53,8%** (vượt xa Bot cũ 12,5%) và đạt **57,1%** tỷ lệ chủ động dựng khiên `TacticalGuard` chống Earth Prison — trong khi thuật toán tham lam Greedy chỉ đạt **0%**. Lát nữa trong phần Demo, em sẽ bật trực tiếp bảng `AI HUD` ngay giữa trận để quý Thầy Cô xem Bot suy luận theo thời gian thực."

---

## SLIDE 13 — CÔNG NGHỆ, KIẾN TRÚC & KIỂM CHỨNG CHẤT LƯỢNG *(Thời lượng: 45 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Lưới 2×2 gồm 4 thẻ kỹ thuật rõ ràng**, mỗi thẻ có 1 icon + tiêu đề màu Cyan + 2 dòng mô tả cực gọn (không dán code lên slide).

### 2. Nội dung hiển thị trực tiếp trên Slide
- **1. Engine & Đồ họa (`Unity 6 · 6000.5` + `URP 17.5`)**:
  - Tối ưu shader dung nham, quang học đáy biển (`Renderer Index 1`), hiệu ứng không trọng lực và ánh sáng hậu kỳ đồng bộ qua 15 scene.
- **2. Kiến trúc `AR-Ready` (`AR Foundation 6.5.1`)**:
  - Cài sẵn `ARCore` / `ARKit` + `XR Simulation`, tách độc lập camera điều khiển (`UseExternalCamera`) giúp gắn đấu trường lên không gian thực mà không phải sửa logic chiến đấu.
- **3. Deep Learning Offline (`Unity Inference Engine 2.6.1`)**:
  - Huấn luyện bằng Python (`PyTorch`, `TensorFlow`, `MediaPipe`) → xuất **ONNX opset 15** chạy offline trên CPU/GPU ngay trong game, có **Fallback an toàn** về Rule-Based nếu thiếu model.
- **4. Kiểm thử tự động (`Play Mode Verification`)**:
  - Bộ script kiểm thử tự động xác minh chuyển 15 cảnh, collider, camera 360°, hiệu năng suy luận ONNX và **20 chu kỳ tạo/hủy `Worker/Tensor` không rò rỉ bộ nhớ** (`0 Error, 0 Warning`).

### 3. Lời thuyết trình chi tiết (Speaker Notes)
> "Tóm tắt về nền tảng kỹ thuật: dự án chạy trên Unity 6 và URP 17.5 để đảm bảo chất lượng thị giác trên cả 10 bản đồ. Phần thực tế tăng cường sử dụng chuẩn AR Foundation 6.5.1 với kiến trúc tách camera sẵn sàng triển khai lên điện thoại. Toàn bộ mô hình Deep Learning Bot AI được xuất chuẩn ONNX chạy offline trực tiếp trong Unity qua Unity Inference Engine 2.6.1 mà không cần chạy server Python song song, kèm cơ chế tự động fallback đảm bảo game không bao giờ lỗi. Ngoài ra, hệ thống có các script Play Mode Verification tự động kiểm tra chuyển cảnh, va chạm, camera và xác nhận 0 lỗi rò rỉ bộ nhớ Tensor."

---

## SLIDE 14 — KỊCH BẢN DEMO TRỰC TIẾP (4–5 PHÚT · 3 PHÂN ĐOẠN CHÍNH) *(Thời lượng thuyết minh slide: 20 giây + 4 phút 30 giây Live Demo)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **3 cột dọc đánh số lớn `01` · `02` · `03`** nối nhau bằng mũi tên ngang, mỗi cột hiển thị **Tiêu đề + Thời lượng + 3 ý trình diễn cụ thể**.
- **Dòng ghi chú nhỏ mép dưới**: `Phím tắt điều khiển nhanh: [1] Kiếm · [2] Súng · [3] Guard · [Space] Né · [R] Earth Prison · [B/F3] Bật AI HUD · [F] Reset Camera`.

### 2. Nội dung hiển thị trực tiếp trên Slide
- **`01` Sảnh chờ & Story Campaign (`~1,5 phút`)**:
  - Xoay Gundam 360° ở **HomeLobby** → xem nhanh Chọn Striker & Trang bị.
  - Vào **`01 CAMPAIGN` (3 Chapter / 6 map)** → triển khai vào 1 bản đồ (ví dụ *Sunken Harbor*) cho thấy **góc nhìn sau lưng Gundam** và bấm **`AI HUD [B/F3]`**.
- **`02` Núi Lửa, Chiêu cuối & Bot AI ONNX Live (`~2 phút`)**:
  - Vào **Volcanic Caldera (Lava)** → đánh Kiếm (`1`), Súng (`2`), Né đòn (`Space`), tung **Earth Prison (`R`)**.
  - Bật **`AI HUD [B/F3]`**: đổi nóng **`Modulo → Greedy → PPO+GRU → AlphaZero`**, kéo thanh **Level `1 → 30`** xem xác suất 6 chiêu & $V(s)$ đổi tức thì.
  - Mở **World Map 2D** nhảy nhanh sang **Ngoài Vũ Trụ (`Orbital Frontier`)** xoay 360° ngắm Trái Đất.
- **`03` Deep Learning Cử chỉ bàn tay (`~1 phút`)**:
  - Chạy nhanh cửa sổ Webcam (`python app.py`) trình diễn **4 cử chỉ tĩnh (`99,44%`)** & **chuyển động động (`98,99%`)**.

### 3. Kịch bản thao tác Live Demo từng giây (Dành cho bạn cầm chuột thực hiện)
| Thời điểm | Thao tác cụ thể | Điều cần nói chỉ cho Hội đồng thấy |
| :-: | --- | --- |
| `0:00–0:35` | Đang mở sẵn `HomeLobby.unity` ở chế độ Play. Kéo xoay Gundam 360° → bấm tab **STRIKER** đổi sang Unicorn/Strike Rouge → bấm **BATTLE**. | *"Từ Sảnh chờ Hangar, người chơi xoay ngắm 360°, đổi Gundam và mở bản đồ hologram chọn 5 chế độ."* |
| `0:35–1:25` | Bấm **01 CAMPAIGN** → **CHAPTERS** → chỉ nhanh đủ 3 Chapter (6 bản đồ) → bấm **CHAPTER 2** → **2-2 SUNKEN HARBOR** → **DEPLOY**. Xoay nhẹ chuột phải, bấm nút **`AI HUD [B/F3]`** trên giữa màn hình. | *"Đây là bản đồ Đáy biển sâu 42 m với góc nhìn sau lưng Gundam. Bấm nút AI HUD để thấy model PPO+GRU ONNX đang chạy trực tiếp và quyết định đòn đánh cho 3 RX-78-2."* |
| `1:25–2:45` | Bấm **PAUSE → LOBBY** → **BATTLE** → **02 AI SKIRMISH** chọn ghim **VOLCANIC CALDERA** → **DEPLOY ARENA**. Trong trận bấm `1` (Kiếm), `Space` (Né đòn), `F2` (nạp nhanh đầy Ultimate nếu cần tiết kiệm giờ demo!), bấm `3` (Guard) hoặc `R` (**Earth Prison**). Bật **`AI HUD [B/F3]`**, kéo thanh **Level `1 → 30`** và chuyển giữa `Modulo / Greedy / PPO+GRU`. | *"Khi thanh Ultimate đầy 100% hoặc khi em bật Guard, quý Thầy Cô có thể thấy trên bảng AI HUD xác suất PPO+GRU lập tức đẩy mạnh sang TacticalGuard hoặc GuardBreakShot — khác hẳn Bot cũ."* |
| `2:45–3:30` | Bấm **`← SẢNH CHỜ`** hoặc mở **03 WORLD MAP** → phóng to vùng **Ngoài Vũ Trụ** → vào **Orbital Frontier** xoay camera tự do xuống dưới đáy ngắm Trái Đất tự xoay & thiên thạch. | *"Từ bản đồ 2D 30 màn, nhảy thẳng sang chiến trường không trọng lực ngoài vũ trụ với camera freeOrbit 360°."* |
| `3:30–4:30` | Alt-Tab sang cửa sổ PowerShell đã mở sẵn tại `Tools\HandGesture_Kinivi` → chạy `python app.py` → giơ lần lượt `Open`, `Close`, `Pointer`, `OK` và xoay ngón tay. | *"Cuối cùng là mô hình Deep Learning nhận diện cử chỉ tay qua webcam — phản hồi tức thì dưới 0,1 ms với độ chính xác 99,44%."* |

> **Phương án dự phòng bắt buộc**: Quay trước **1 clip màn hình Full HD dài ~3 phút 30 giây** chứa đủ 3 phân đoạn trên (không âm thanh nền để bạn tự thuyết minh trực tiếp nếu máy chiếu/Unity Editor gặp trục trặc bất ngờ).

---

## SLIDE 15 — KẾT LUẬN, HẠN CHẾ & HƯỚNG PHÁT TRIỂN *(Thời lượng: 45 giây)*

### 1. Bố cục thiết kế (Layout Blueprint)
- **Ảnh nền**: `Presentation/SlideImages/Slide08_Map_VuTru_ToanCanh.png` phủ lớp tối `#070D18` opacity `78%`.
- **Thân slide chia 2 cột**:
  - **Cột trái (Viền xanh `#22C55E`)**: *Kết quả đã đạt được* (3 gạch đầu dòng ngắn gọn kèm số liệu chốt).
  - **Cột phải (Viền vàng `#F59E0B`)**: *Hạn chế hiện tại & Hướng phát triển*.
- **Dải cuối trang**: Dòng lớn nổi bật **`CẢM ƠN QUÝ THẦY CÔ ĐÃ LẮNG NGHE — HỎI & ĐÁP (Q&A)`**.

### 2. Nội dung hiển thị trực tiếp trên Slide
- **Kết quả đạt được**:
  - Hoàn thiện tựa game Gundam 3D đánh theo lượt trọn vẹn: Sảnh chờ Hangar, Trang bị, **10 môi trường 3D**, **3 Chapter Story (6 map)** và **30 màn World Map 2D**.
  - Huấn luyện & kiểm chứng mô hình **Deep Learning Nhận diện cử chỉ tay** (`99,44%` tĩnh / `98,99%` động).
  - Huấn luyện, xuất **ONNX** và tích hợp chạy live **Bot AI Deep Learning (`PPO + GRU` & `AlphaZero`)** trên `Unity Inference Engine 2.6.1` (`53,8%` win rate tại Boss Lv.30, `57,1%` tự phòng thủ trước `Earth Prison`).
- **Hạn chế hiện tại**:
  - Chưa đóng gói file APK kiểm thử thực địa trên điện thoại Android ARCore và chưa tối ưu hóa lưới/LOD chuyên sâu cho máy di động cấu hình thấp.
- **Hướng phát triển tiếp theo**:
  - Build bản **Android ARCore** hoàn chỉnh, tối ưu LOD/Lightmap đạt 60 FPS di động và nối trực tiếp cử chỉ tay từ camera điện thoại vào game; mở rộng chế độ PvP trực tuyến.

### 3. Lời thuyết trình chi tiết (Speaker Notes)
> "Tổng kết lại, đồ án AR_Transformer_Gundam đã hoàn thiện đồng bộ cả ba trụ cột: trải nghiệm game 3D hoàn chỉnh với 10 chiến trường và 30 màn chiến dịch, mô hình Deep Learning nhận diện cử chỉ bàn tay đạt độ chính xác trên 99%, và đặc biệt là hệ thống Bot AI Deep Reinforcement Learning xuất chuẩn ONNX chạy trực tiếp offline trong Unity giúp Bot thực sự thông minh hơn qua từng màn chơi. Hạn chế mà em nhìn nhận thẳng thắn là chưa đóng gói bản APK chạy thực địa trên điện thoại Android cấu hình thấp — đây cũng là hướng tối ưu LOD và phát triển trực tiếp tiếp theo. Em xin chân thành cảm ơn quý Thầy Cô đã lắng nghe và rất mong nhận được câu hỏi góp ý từ Hội đồng."

---

## NGÂN HÀNG 10 CÂU HỎI Q&A HỘI ĐỒNG & ĐÁP ÁN MẪU (CHUẨN SỐ LIỆU THỰC TẾ)

### Nhóm A — Kiến trúc Game, AR & Hiệu năng Di động

**Câu 1: *Tên đề tài có chữ `AR` nhưng tại sao hôm nay demo trên máy tính chứ chưa chạy trên điện thoại?***
> *"Thưa Thầy/Cô, đồ án đã tích hợp sẵn bộ gói `AR Foundation 6.5.1`, `ARCore`, `ARKit`, cấu hình `XR` và cơ chế tách rời camera điều khiển (`UseExternalCamera` / `RougeArenaPlacement`) để bàn đấu 3D đặt được lên không gian thật ở mức **AR-Ready**. Trong phạm vi đồ án hiện tại, em ưu tiên hoàn thiện đầy đủ 10 chiến trường, chiến dịch 30 màn và triển khai chạy thật cả 2 mô hình Deep Learning trên Unity PC; việc build APK và tinh chỉnh hiệu năng thực địa trên Android là hạn chế em đã ghi nhận rõ ở Slide 15."*

**Câu 2: *Các bản đồ như Đáy biển Sunken Harbor, Núi lửa hay Thành phố rất nhiều chi tiết. Nếu build lên Android chạy kèm Camera AR sẽ rất nặng — giải pháp tối ưu là gì?***
> *"Đúng ạ, trên điện thoại chạy kèm Camera AR sẽ cần tối ưu mạnh theo 4 bước chuẩn của URP: (1) Áp dụng **LOD Group (`LOD0–LOD2`)** và giảm đa giác cho các khối nền xa như cần cẩu cảng và cao ốc; (2) Bật **SRP Batcher + Static Batching + GPU Instancing** để cắt mạnh Draw Calls; (3) **Bake Lightmap** thay đèn realtime và giới hạn số hạt particle khói/lava theo cấu hình máy (`Quality Tier`); (4) Trong chế độ AR thật đặt lên mặt bàn, tự động ẩn các lớp nền bầu trời/địa hình xa để chỉ render bàn đấu và Gundam giúp giữ 60 FPS."*

**Câu 3: *Tại sao phải chuyển góc nhìn chiến đấu về sau lưng Gundam thay vì góc nhìn ngang?***
> *"Góc nhìn sau lưng lệch vai phải (`FOV 48°`, tương tự phong cách game hành động mecha 3D) giúp người chơi vừa cảm nhận trực quan chi tiết lưng/cánh/vũ khí của Gundam mình đang điều khiển, vừa nhìn thẳng vào đội hình 3 địch bố trí hình chữ V phía trước mà không bị chồng lấp thanh máu hay vướng HUD ở cạnh dưới. Người chơi vẫn có thể giữ chuột phải xoay 360° bất cứ lúc nào và nhấn `F` để quay lại góc sau lưng chuẩn."*

**Câu 4: *Hệ thống kiểm thử tự động trong đồ án kiểm tra những gì?***
> *"Thay vì chỉ bấm tay, dự án có các script `Play Mode Verification` tự động trong Unity để kiểm tra: toàn bộ 15 Build Scenes tải sạch không lỗi thiếu script/shader, camera không đâm xuyên collider môi trường, sát thương/nhịp né tính chính xác, và riêng cho AI là script `BotAiVerification` chạy kiểm chứng 20 chu kỳ nạp/suy luận/giải phóng `Worker` và `Tensor` ONNX liên tục với 0 lỗi rò rỉ bộ nhớ."*

---

### Nhóm B — Chuyên sâu Deep Learning Bot AI (Rất dễ được Thầy/Cô AI hỏi!)

**Câu 5: *Tại sao không dùng thuật toán Tham lam (Greedy) hay luật `if-else` mà phải huấn luyện Deep RL (`PPO + GRU`)?***
> *"Em đã cài đặt cả `Rule-Based Modulo` và `Heuristic Greedy` để đo đối chứng trực tiếp trên cùng bộ giả lập. Kết quả chỉ ra rõ điểm yếu chí mạng của Greedy là **thiển cận 1 bước**: nó chỉ tối đa sát thương ngay lượt hiện tại nên tỷ lệ chọn `TacticalGuard` là **0,0%** (vì thủ không gây sát thương ngay), dẫn tới dễ bị chiêu cuối `Earth Prison` (`360 DMG` toàn đội) quét sạch. Trong khi đó **PPO + GRU** tối ưu phần thưởng dài hạn nhiều lượt nên chủ động bật `TacticalGuard` tới **57,1%** trước EarthPrison, đồng thời phá Guard và bắt bài nhịp né tốt hơn hẳn."*

**Câu 6: *Hãy nói rõ Không gian Trạng thái (State Space), Hành động (Action Space) và Hàm Phần thưởng (Reward) của Bot AI?***
> - **State (`32 chiều` chuẩn hóa `[0,1]`)**: 6 biến của Player (HP, Ultimate, Guard, hồi Skill), 9 biến của Bot & đội hình 1v3 (HP bản thân, 2 đồng đội, cooldown, số địch sống, Boss, lượt), 6 biến thói quen Player đọc từ lịch sử trận (tỷ lệ né, bấm sớm, bấm muộn, tần suất Guard, nguy cơ EarthPrison), và 11 biến ngữ cảnh (`Level/30`, độ khó vùng, one-hot 6 bản đồ, cờ không trọng lực & phối hợp đội). Kèm theo ma trận `opp_history[6×6]` lưu 6 lượt gần nhất của Player.
> - **Action (`6 hành động` có Action Masking)**: `QuickStrike`, `HeavyCombo`, `DelayedFeint` (nhử trễ nhịp +0,36s), `GuardBreakShot` (xuyên Guard 120 DMG), `TacticalGuard` (giảm 50% sát thương nhận vào), `SquadOverdrive` (buff +25% đồng đội).
> - **Reward**: Kết hợp trao đổi máu (`+1.15 × dmgGâyRa/maxHP_Player - 0.65 × dmgNhận/maxHP_Đội`), thưởng chiến thuật (`+0.28` phá Guard thành công, `+0.30` thủ đúng lúc trước EarthPrison, `+0.22` đánh trúng bằng DelayedFeint, `-0.15` nếu bị né), phạt spam 3 lượt giống nhau (`-0.10`), và thưởng/phạt kết trận (`±2.0`).

**Câu 7: *Làm sao chỉ dùng 1 file ONNX duy nhất (`247,6 KB`) mà Bot vẫn mạnh dần mượt qua cả 30 Level?***
> *"Nhờ 3 cơ chế kết hợp: (1) Đưa trực tiếp `Level / 30` vào đầu vào mạng khi huấn luyện theo **3 tầng Curriculum**; (2) Mở khóa dần từ 2 lên 6 chiêu bằng **Action Masking** theo từng vùng bản đồ và giảm nhiệt độ **Boltzmann** $\tau(L) = 0.15 + 1.85 e^{-0.10(L-1)}$ (Level 1 đánh phóng khoáng dễ làm quen → Level 30 đánh sát tối ưu); (3) Nhân đầu ra nhánh GRU với cổng $\alpha(L) = \text{clamp}((L-10)/15, 0, 1)$ nên từ màn 11 trở lên Bot mới mở dần khả năng bắt bài. Ngoài ra còn có **DDA** tự cộng `+0.25` nhiệt độ nếu người chơi thua 2 lần liên tiếp cùng màn để tránh gây nản."*

**Câu 8: *Tại sao dùng `Unrolled GRU` thay vì `nn.GRU` chuẩn khi xuất ONNX cho Unity Sentis? Và chạy ONNX có bị lag không?***
> *"Chuỗi lịch sử có độ dài cố định `T = 6` lượt nên em triển khai **Unrolled GRUCell** trải phẳng 6 bước bằng các phép toán chuẩn (`MatMul`, `Add`, `Sigmoid`, `Tanh`) hoàn toàn tương đương toán học với `nn.GRU` (sai số PyTorch vs ONNXRuntime chỉ `1,91e-06`), đảm bảo tương thích 100% với Unity Inference Engine 2.6.1 trên cả PC lẫn Android. Vì game đánh theo lượt, model chỉ chạy **1 lần mỗi lượt địch** (vài giây 1 lần), đo thực tế trên Unity Editor chỉ mất ~`4,8 ms` (và ~`1 ms` ở bản build), không ảnh hưởng FPS. Riêng nhánh AlphaZero MCTS được tách chạy theo **Coroutine 4 mô phỏng/frame** nên vẫn giữ mượt 60 FPS."*

---

### Nhóm C — Deep Learning Nhận diện Cử chỉ Tay

**Câu 9: *Tại sao dùng MediaPipe trích 21 khớp tay rồi đưa vào MLP/LSTM thay vì train trực tiếp CNN / YOLO trên ảnh webcam?***
> *"Dùng ảnh RGB trực tiếp rất nhạy với ánh sáng phòng, phông nền phức tạp và đòi hỏi mô hình nặng vài chục MB gây tốn pin/nóng máy trên thiết bị AR. Khi dùng MediaPipe tách 21 điểm khớp bàn tay rồi chuẩn hóa tọa độ tương đối theo cổ tay, đặc trưng đầu vào chỉ còn 42 số thực (bất biến theo vị trí tay và nền phía sau). Nhờ đó mạng MLP chỉ nặng `8,9 KB` (đạt `99,44%`) và LSTM chỉ `54,5 KB` (đạt `98,99%`), chạy dưới `0,1 ms` và dễ dàng thu thêm cử chỉ mới bằng phím tắt ngay trên webcam."*

**Câu 10: *Dữ liệu huấn luyện cử chỉ tay có bị overfitting không? Đã đánh giá thế nào?***
> *"Tập dữ liệu gồm khoảng 10.000 mẫu tọa độ khớp tay đã được chia tách tập Train / Validation / Test độc lập (75% / 25% stratified theo từng lớp), áp dụng Dropout chống overfitting, lưu mô hình tốt nhất theo `val_loss` và kiểm chứng bằng Confusion Matrix + F1-Score từng lớp (đều đạt trên `98,5%`) trong notebook [Gundam_HandGesture_Model_Standard.ipynb](file:///d:/AR_Transformer_Gundam/Tools/HandGesture_Kinivi/Gundam_HandGesture_Model_Standard.ipynb), sau đó test thực tế trực tiếp qua webcam với nhiều góc tay và khoảng cách khác nhau."*

---

## CHECKLIST CHUẨN BỊ TRƯỚC GIỜ BẢO VỆ (15 PHÚT TRƯỚC KHI LÊN BẢNG)

- [ ] Điền đầy đủ **Họ tên, MSSV, Tên GVHD** ở Slide 1.
- [ ] Chụp 1 ảnh cửa sổ webcam đang chạy `python app.py` (giơ tay rõ nhãn cử chỉ) chèn vào Slide 11.
- [ ] Kéo thả đủ các ảnh tương ứng từ `Presentation/SlideImages/` vào Slide 1, 3, 4, 5, 6, 7, 8, 9, 10, 12, 15.
- [ ] Mở sẵn **Unity Editor** tại scene `Assets/GundamLobby/Scenes/HomeLobby.unity` (đặt cửa sổ Game ở `16:9` / `Full HD`, tắt các log không cần thiết, thử bấm Play 1 lượt trước giờ lên bảng để cache shader ấm sẵn).
- [ ] Mở sẵn 1 cửa sổ Terminal tại `D:\AR_Transformer_Gundam\Tools\HandGesture_Kinivi` gõ sẵn lệnh `python app.py` (chỉ chờ nhấn Enter lúc đến Phân đoạn 3).
- [ ] Quay sẵn **1 video backup 3–4 phút** lưu ngay trên Desktop phòng trường hợp máy chiếu hoặc mạng/Unity trục trặc.
