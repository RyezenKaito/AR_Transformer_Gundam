# NHIỆM VỤ 1: PHÂN TÍCH ĐỒ ÁN `AR_Transformer_Gundam` (THEO HƯỚNG TRƯNG BÀY SẢN PHẨM, HÌNH ẢNH & DEEP LEARNING) + PROMPT TẠO SLIDE

> Tài liệu này trình bày tổng quan sản phẩm **AR_Transformer_Gundam** theo phong cách trực quan, dễ hiểu (lược bỏ chi tiết kỹ thuật nặng, không phân công tên thành viên, chỉ giới thiệu sơ công nghệ), tập trung vào **hình ảnh thực tế trong game**, **các bản đồ**, và **các mô hình Deep Learning**.  
> Toàn bộ **25 ảnh thật đẹp nhất** đã được gom gọn vào thư mục **`Presentation/SlideImages/`**.

---

## PHẦN 1: TỔNG QUAN SẢN PHẨM ĐỒ ÁN

### 1.1. Game `AR_Transformer_Gundam` là gì?
- Là tựa game chiến đấu **Gundam 3D đánh theo lượt** (1v1 và 1v3) kết hợp **né đòn đúng nhịp thời gian thực**, có hệ thống **Sảnh chờ 3D, Trang bị, Cửa hàng**, **Bản đồ Chiến dịch 2D gồm 30 màn**, **10 chiến trường 3D** và ứng dụng **Deep Learning** hướng tới trải nghiệm **AR**.
- **Vòng lặp trải nghiệm người chơi**:
  `Màn hình Trang chủ (Sảnh chờ 3D)` → `Chọn Gundam / Kho đồ / Cửa hàng / Lắp trang bị` → `Chọn chế độ & Bản đồ` → `Chiến đấu 3D + Né đòn + Chiêu cuối Earth Prison` → `Nhận thưởng Credits & F-Cores quay về nâng cấp`.

### 1.2. Các màn hình chính & Tính năng trong Game
1. **Trang chủ / Sảnh chờ Hangar 3D (`HomeLobby`)**:
   - Đứng trong nhà chứa Hangar 3D, kéo xoay ngắm Gundam tự do 360°.
   - Thanh điều hướng nhanh sang **Chiến đấu**, **Kho đồ**, **Cửa hàng**, **Lắp trang bị** và hiển thị tiền tệ (`Credits`, `Crystals`).
2. **Quản lý Gundam, Kho đồ, Trang bị & Cửa hàng**:
   - Đổi nhân vật giữa **Unicorn Gundam** & **Strike Rouge**, thay đổi màu skin.
   - Mua sắm vật phẩm, mở rộng kho đồ, lắp các bộ phận giáp/vũ khí lên cơ thể Gundam để tăng chỉ số (`HP`, `ARM`, `ATK`, `SPD`).
3. **Màn hình Chọn trận (`Battle`)**:
   - Bản đồ 3D hologram chọn nhanh 5 chiến trường nổi bật cùng 5 chế độ: **Campaign** (Cốt truyện + World Map + 10 Maps), **AI Skirmish** (Đánh nhanh 1v1 / 1v3), **World Map** (Chiến dịch 30 màn), **Training** (Sảnh Hangar luyện tập), **All Arenas** (Mở đủ 10 bản đồ).
4. **Chiến đấu trong trận (1v1 & 1v3)**:
   - 4 hành động chính: **Kiếm ánh sáng (`1`)**, **Súng năng lượng (`2`)**, **Phòng thủ giảm 50% sát thương (`3`)**, **Chiêu cuối Earth Prison (`R`)** bay lên cao tạo lồng năng lượng gây 5 nhịp sát thương toàn đội địch.
   - Cơ chế **Né đòn đúng nhịp (`Space`)** khi địch tấn công + **Camera xoay 360°** tự do.
5. **Bản đồ Chiến dịch 2D (30 màn trên 6 khu vực)**:
   - Giao diện tranh minh họa 2D tỷ lệ 16:9: từ Bản đồ Thế giới phóng to chọn từng khu vực để vào 5 màn chơi kế tiếp nhau, có lưu tiến độ.

### 1.3. Danh sách 10 Bản đồ / Chiến trường trong Game (kèm ảnh sẵn có)

| STT | Tên bản đồ | Đặc điểm nổi bật | File ảnh sẵn có trong `Presentation/SlideImages/` |
| :-: | --- | --- | --- |
| 1 | **Volcanic Caldera (Núi Lửa Lava)** | Đảo đá giữa hồ dung nham chảy động, hàng trăm dòng lava sườn núi, khói tro 360° | `Slide08_Map_NuiLua_Lava.png`, `Slide08_Map_NuiLua_ToanCanh.png` |
| 2 | **Orbital Frontier (Ngoài Vũ Trụ)** | Bay không trọng lực, Trái Đất NASA tự xoay, hành tinh, tàu chiến, 88 asteroid & thiên thạch lướt | `Slide08_Map_VuTru_Orbital.png`, `Slide08_Map_VuTru_ToanCanh.png` |
| 3 | **Sunken Harbor (Cảng Chìm Đáy Biển)** | Dưới đáy biển sâu 42 m, cần cẩu cảng chìm, ánh sáng xuyên mặt nước, cá/rong/cát trầm tích | `Slide09_Map_DayBien_Harbor.png`, `Slide09_Map_DayBien_MatNuoc.png` |
| 4 | **Desert Outpost (Tiền Đồn Sa Mạc)** | 22 công trình hoang tàn, xương rồng, cỏ khô, bụi gió và vách núi sa thạch | `Slide09_Map_SaMac_Desert.png`, `Slide09_Map_SaMac_VachNui.png` |
| 5 | **City Street (Đại Lộ Thành Phố)** | Giao chiến ngay giữa con đường rộng 18 m với hai dãy nhà cao tầng | `Slide10_Map_ThanhPho_City.png` |
| 6 | **Warehouse Sector 09 (Nhà Kho)** | Nhà kho công nghiệp Sci-Fi mái cao 18 m có cầu đi bộ và container | `Slide10_Map_NhaKho_Warehouse.png` |
| 7–9 | **Sci-Fi Hangar · Sphere City · Sàn tập** | Các sảnh đấu luyện tập có thể đổi phông nền trực tiếp trong trận | `Slide10_Map_SanhHangar_MegaKit.png` |
| 10 | **Biogear Lab (Đảo Nghiên Cứu)** | Khu phức hợp tháp reactor, nhà vòm, 5 bệ nước — tham quan tự do 8 góc nhìn | `Slide10_Map_DaoNghienCuu_Biogear.png` |

### 1.4. Các Model Deep Learning sử dụng & nghiên cứu trong Đồ án
1. **Model Deep Learning Nhận diện Cử chỉ Tay (Đã huấn luyện & kiểm chứng thực tế)**:
   - Sử dụng **MediaPipe Hands** tách 21 điểm khớp bàn tay → đưa vào 2 mạng học sâu nhẹ (trong file `Tools/HandGesture_Kinivi/Gundam_HandGesture_Model_Standard.ipynb`):
     - **Mạng MLP (Cử chỉ tĩnh — `Open / Close / Pointer / OK`)**: Độ chính xác **99.44%**, dung lượng `8.9 KB`, tốc độ `0.03 ms/mẫu`.
     - **Mạng LSTM (Cử chỉ động 16 khung hình — `Stop / Clockwise / Counter Clockwise / Move`)**: Độ chính xác **98.99%**, dung lượng `54.5 KB`, tốc độ `0.08 ms/mẫu`.
   - Ứng dụng: Điều khiển kỹ năng Gundam (chém kiếm, bắn súng, phòng thủ, chiêu cuối, né đòn) và xoay camera 360° bằng tay thật.
2. **Model Deep Learning cho Bot AI mạnh dần sau mỗi Level Map (Hướng nâng cấp trọng tâm)**:
   - So sánh với Bot luật cố định & thuật toán Tham lam (**Greedy**) để đề xuất 2 mô hình Học tăng cường sâu (Deep RL):
     - **PPO + GRU**: Ghi nhớ chuỗi hành vi người chơi để tung đòn bắt bài (nhử trễ nhịp né, phá phòng thủ, dựng khiên chống chiêu cuối).
     - **Expectimax-AlphaZero (MCTS)**: 1 model duy nhất nhưng tăng dần độ sâu suy nghĩ theo từng màn từ Level 1 đến Level 30.
   - Chạy offline ngay trong game qua định dạng **ONNX** trên **Unity Inference Engine (Sentis)**.

### 1.5. Giới thiệu sơ về Công nghệ (1 trang gọn nhẹ)
- **Game Engine & Đồ họa**: Unity 6 + Universal Render Pipeline (URP).
- **AR (Thực tế tăng cường)**: AR Foundation hỗ trợ ARCore (Android) & ARKit (iOS).
- **AI / Deep Learning**: Python (TensorFlow, PyTorch, MediaPipe) & Unity Inference Engine (Sentis) chạy model trực tiếp trên thiết bị.

---

## PHẦN 2: MASTER PROMPT TẠO SLIDE THUYẾT TRÌNH (COPY-PASTE READY)

```markdown
Bạn là chuyên gia thiết kế bài thuyết trình giới thiệu sản phẩm Game 3D & AI.

Hãy tạo nội dung cho bộ **15 slide thuyết trình** (bằng tiếng Việt, phong cách Sci-Fi Mecha hiện đại, **nhiều hình ảnh — ít chữ — dễ hiểu**, KHÔNG đi sâu vào chi tiết kỹ thuật lập trình phức tạp, KHÔNG nhắc tên cá nhân hay phân chia nhiệm vụ nhóm) cho đồ án **AR_Transformer_Gundam**.

### 1. Thông tin sản phẩm bắt buộc sử dụng:
- **Trò chơi**: Game chiến đấu Gundam 3D đánh theo lượt (1v1 & 1v3) kết hợp né đòn đúng nhịp thời gian thực, hướng tới AR.
- **Nhân vật**: Unicorn Gundam & Strike Rouge.
- **Các màn hình chính**:
  - Màn hình Trang chủ / Sảnh chờ Hangar 3D (xoay Gundam 360°, thanh điều hướng nhanh).
  - Chọn Gundam (Striker), Kho đồ (Inventory), Lắp trang bị/Vũ khí (Weaponry), Cửa hàng (Shop), thưởng Credits & F-Cores sau trận.
  - Màn hình Chọn trận có bản đồ 3D hologram và 5 chế độ chơi.
- **Lối chơi trong trận**: Chém kiếm ánh sáng (`1`), Bắn súng tại chỗ (`2`), Phòng thủ giảm 50% sát thương (`3`), Né đòn đúng vạch vàng (`Space`), Chiêu cuối **Earth Prison (`R`)** bay lên cao tạo lồng năng lượng gây 5 nhịp sát thương toàn đội địch, Camera xoay 360°.
- **Bản đồ Chiến dịch 2D**: Tranh minh họa 16:9 gồm 6 khu vực × 5 màn = **30 màn chơi**, zoom/pan mượt, tự lưu tiến độ.
- **10 Bản đồ 3D trong game**:
  1. Núi lửa dung nham (`Volcanic Caldera` — hồ lava & dòng dung nham động, khói tro 360°).
  2. Ngoài vũ trụ (`Orbital Frontier` — bay không trọng lực, Trái Đất NASA tự xoay, tàu chiến, thiên thạch bay lướt).
  3. Cảng chìm đáy biển (`Sunken Harbor` — sâu 42 m, cần cẩu chìm, ánh sáng xuyên nước, cá/rong/trầm tích).
  4. Tiền đồn Sa mạc (`Desert Outpost` — 22 công trình, xương rồng, bụi gió, vách núi sa thạch).
  5. Đại lộ Thành phố (`City Street`), Nhà kho công nghiệp (`Warehouse`), Sảnh Sci-Fi Hangar, Sphere City, Sàn tập, Đảo nghiên cứu (`Biogear Lab`).
- **Model Deep Learning sử dụng trong đồ án**:
  1. **Nhận diện cử chỉ tay (Đã huấn luyện thực tế)**: MediaPipe Hands (21 khớp) + **MLP** nhận diện cử chỉ tĩnh (đạt **99.44%**, 8.9 KB) & **LSTM** nhận diện cử chỉ động 16 frame (đạt **98.99%**, 54.5 KB) để điều khiển chiêu thức & xoay camera Gundam bằng tay.
  2. **Bot AI thông minh hơn qua 30 Level Map**: Nâng cấp từ Bot cố định / Greedy lên **PPO + GRU** (đọc vị thói quen né đòn & phòng thủ của người chơi) và **Expectimax-AlphaZero** (tăng số bước suy nghĩ từ Level 1 đến Level 30), chạy offline dạng ONNX.
- **Phần kỹ thuật (chỉ trình bày sơ 1 slide)**: Unity 6 + URP, AR Foundation (ARCore/ARKit), Python (TensorFlow/PyTorch/MediaPipe) và Unity Inference Engine (Sentis).

### 2. Yêu cầu cấu trúc cho MỖI slide (15 slide):
1. **Tiêu đề & Subtitle** ngắn gọn, hấp dẫn.
2. **Nội dung trên Slide**: Tối đa 3–4 gạch đầu dòng cực ngắn (<= 15 từ/ý) để chừa 60–70% diện tích trưng bày ảnh thật của game.
3. **Chỉ định vị trí đặt ảnh thật** từ thư mục `Presentation/SlideImages/` (ví dụ `Slide01_TrangBia_Hangar.png`, `Slide06_ChieuCuoi_EarthPrison.png`, `Slide08_Map_NuiLua_Lava.png`...).
4. **Lời thuyết trình (Speaker Notes)**: 3–5 câu tự nhiên, thân thiện, như đang giới thiệu sản phẩm trực tiếp cho Hội đồng xem.

### 3. Thứ tự 15 slide bắt buộc:
1. Trang bìa
2. Tổng quan game `AR_Transformer_Gundam` chơi như thế nào?
3. Màn hình Trang chủ & Sảnh chờ Hangar 3D
4. Chọn Gundam, Kho đồ, Trang bị & Cửa hàng
5. Ảnh trong game: Chiến đấu theo lượt & Né đòn đúng nhịp
6. Điểm nhấn trong game: Chiêu cuối `Earth Prison` & Camera 360°
7. Hệ thống Bản đồ Chiến dịch 2D (30 màn · 6 khu vực)
8. Bộ sưu tập Map (1): Núi Lửa (Lava) & Ngoài Vũ Trụ (Space)
9. Bộ sưu tập Map (2): Cảng Chìm Đáy Biển & Tiền Đồn Sa Mạc
10. Bộ sưu tập Map (3): Thành phố, Nhà kho, Sảnh Hangar & Đảo Biogear
11. Deep Learning (1): Nhận diện cử chỉ tay điều khiển game (`MLP 99.44%` & `LSTM 98.99%`)
12. Deep Learning (2): Bot AI tăng sức mạnh thông minh qua 30 Level Map (`PPO+GRU` & `AlphaZero`)
13. Giới thiệu sơ về Công nghệ & Nền tảng sử dụng
14. Kịch bản Demo trực tiếp (5 phút)
15. Kết luận, Hướng phát triển & Cảm ơn (Q&A)
```
