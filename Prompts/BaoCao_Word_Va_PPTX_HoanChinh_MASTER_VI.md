# MASTER PROMPT CẤP CAO: XÂY DỰNG BÁO CÁO WORD HOÀN CHỈNH, BỘ ẢNH CHỤP MÀN HÌNH THỰC TẾ & SLIDE PPTX THUYẾT TRÌNH ĐỒ ÁN `AR_TRANSFORMER_GUNDAM`

> **Mục tiêu tài liệu:** Bản thiết kế & Master Prompt tiêu chuẩn học thuật (ĐH Công nghiệp TP.HCM — IUH) điều phối trọn bộ 3 sản phẩm bảo vệ đồ án dựa trên **100% dữ liệu thật** trong workspace `D:\AR_Transformer_Gundam`:
> 1. **Bộ ảnh chụp màn hình thực tế Full-HD (`Presentation/CaptureScreens/Cap01..Cap12.png`)** chụp trực tiếp từ bản game & Cloud Backend mới nhất.
> 2. **Báo cáo Word hoàn chỉnh (`Presentation/BAO_CAO_DO_AN_HOAN_CHINH_AR_TRANSFORMER_GUNDAM.docx`)** chuẩn đồ án tốt nghiệp/chuyên ngành (8 Chương + Phụ lục, ~45–60 trang, hình ảnh, sơ đồ kiến trúc, biểu đồ thực nghiệm & bảng biểu đầy đủ).
> 3. **Slide thuyết trình PowerPoint (`Presentation/AR_Transformer_Gundam_BaoVe_HoanChinh_IUH.pptx`)** dựng trực tiếp từ mẫu chuẩn `Template Powerpoint v2 (ty le 16-9).pptx` (20 slide 16:9, không tràn chữ, có Speaker Notes chi tiết từng slide, hậu kiểm bằng ảnh PNG).

---

## PHẦN 1: KIỂM KÊ THỰC TẾ DỮ LIỆU & THÔNG SỐ HỆ THỐNG (CHỈ DÙNG SỐ LIỆU THẬT — KHÔNG BỊA ĐẶT)

### 1.1. Môi trường Phần cứng phát triển & huấn luyện thực tế
| Hạng mục | Cấu hình thực tế máy phát triển | Vai trò trong đồ án |
|---|---|---|
| **CPU** | 12th Gen Intel(R) Core(TM) i5-12500H | Biên dịch Unity 6, chạy Docker Desktop, suy luận ONNX CPU Sentis (`0.393 ms`) |
| **GPU (Rời)** | NVIDIA GeForce RTX 3060 Laptop GPU (4 GB VRAM, CUDA 12.8) | Render URP 17.5 3D Real-time, huấn luyện mạng Deep RL PPO+GRU trên PyTorch CUDA |
| **GPU (Tích hợp)** | Intel(R) Iris(R) Xe Graphics (1 GB) | Kiểm thử tương thích đồ họa cơ bản |
| **RAM** | 16 GB (15.7 GB khả dụng) | Chạy đồng thời Unity Editor + Docker (PostgreSQL + FastAPI) + kiểm thử 2 cửa sổ Online |
| **Hệ điều hành** | Microsoft Windows 11 Home Single Language 64-bit (Build 26300) | Môi trường phát triển & đóng gói Standalone Windows 64-bit (`Transformer_Gundam.exe`) |

### 1.2. Ngăn xếp Phần mềm & Công nghệ (Software Tech Stack)
| Nhóm công nghệ | Công cụ / Thư viện | Phiên bản thực tế | Phạm vi ứng dụng |
|---|---|---|---|
| **Game Engine** | Unity Editor (URP) | `6000.5.8f1` · URP `17.5.0` | Engine 3D, ánh sáng PBR, Post-Processing, Build Win64 Mono |
| **AI Inference (In-Game)** | Unity Inference Engine (`com.unity.ai.inference`) | `2.6.1` (Sentis CPU) | Chạy offline `GundamSkillAdvisor.onnx` & `GundamBotPolicy.onnx` trong trận |
| **AR & XR Readiness** | AR Foundation / ARCore / ARKit | `6.5.1` | Kiến trúc hỗ trợ mở rộng AR trên di động |
| **UI & Điều khiển** | Unity uGUI / TextMeshPro / New Input System | uGUI `2.5.0` · Input `1.20.0` | Toàn bộ giao diện tiếng Việt/Anh không vỡ dấu, điều khiển bàn phím + chuột |
| **3D Pipeline** | glTFast / ProBuilder / Timeline | glTFast `6.20.0` · ProBuilder `6.1.4` | Nạp mô hình Gundam GLB/FBX, dựng hình khối 6 bản đồ 3D |
| **Deep Learning (Train)** | Python · PyTorch CUDA · ONNX · ONNXRuntime | Python `3.12` · PyTorch `2.8.0+cu128` · ONNX `1.17.0` · ORT `1.32.0` | Huấn luyện PPO+GRU, kiểm chứng Parity PyTorch–Sentis, xuất đồ thị Matplotlib |
| **Backend & Cloud** | FastAPI · Uvicorn · Psycopg3 · Pydantic | FastAPI `0.115.6` · Uvicorn `0.32.1` · Psycopg `3.2.3` · Pydantic `2.10.3` | 17 REST API + 2 WebSocket Real-time + Web Console |
| **Container & Database** | Docker · Docker Compose · PostgreSQL | `python:3.12-slim` · `postgres:16-alpine` | Đóng gói hạ tầng 2 container (`gundam_cloud_db`, `gundam_cloud_api`), triển khai Cloud Render (`https://gundam-cloud-api.onrender.com`) |
| **Âm thanh & Tài liệu** | Python Wave DSP · `python-docx` · `python-pptx` | `docx 1.2.0` · `pptx 1.0.2` · `matplotlib 3.10.8` | Tổng hợp 6 track nhạc nền Cyber-Mecha WAV 44.1 kHz Stereo, xuất báo cáo & slide tự động |

### 1.3. Ứng dụng Docker & Kiến trúc Cloud Online 4P (`Backend/`)
- **Đóng gói 2 Container độc lập qua `Backend/docker-compose.yml` & `Backend/Dockerfile`:**
  1. `gundam_cloud_db` (`postgres:16-alpine`): Lưu trữ bền vững qua volume `gundam_pgdata`, mở cổng `5432`, cấu hình `healthcheck` bằng `pg_isready` (chu kỳ 5s).
  2. `gundam_cloud_api` (`python:3.12-slim`): Cài đặt dependencies tối giản, chạy `uvicorn app.main:app --host 0.0.0.0 --port ${PORT}`, phụ thuộc điều kiện `db: service_healthy`, có `HEALTHCHECK` kiểm tra `/health` mỗi 15s.
- **Lược đồ Cơ sở dữ liệu 4 bảng (`Backend/app/db.py`):**
  - `accounts`: Lưu tài khoản đăng ký/đăng nhập, mật khẩu băm an toàn **PBKDF2-SHA256 + salt ngẫu nhiên**, sinh `player_id` dạng `acc_<hex8>`, cấp **Bearer Token hiệu lực 30 ngày**.
  - `players`: Lưu tiến độ theo từng tài khoản (Cấp độ Gundam, Credits, Crystals, Kho đồ, Trang bị 7 vị trí, Màn đã vượt).
  - `transactions`: Nhật ký giao dịch/chiến thắng chống cộng thưởng trùng lặp (`rewardRunId` idempotency).
  - `live_config`: Cấu hình cân bằng từ xa thời gian thực.
- **Hệ thống Giao tiếp REST + WebSocket (`Backend/app/main.py`):**
  - **REST API (17 endpoints):** `/health`, `/api/auth/register`, `/api/auth/login`, `/api/config`, `/api/players`, `/api/player/{id}` (GET/PUT), `/api/player/{id}/victory`, `/api/player/{id}/gift`, `/api/transactions`, và cụm phòng chơi 4 người `/api/rooms`, `/join`, `/ready`, `/leave`, `/launch`, `/battle`, `/battle/init`, `/battle/hit`, `/battle/self`.
  - **WebSocket Real-time (2 kênh):** `/ws/{player_id}` (đẩy trạng thái phòng & sát thương đồng đội tức thời tới Unity client) và `/ws/dashboard` (cập nhật trực tiếp giao diện Web Admin Console tại `/`).
  - **Triển khai thực tế (Production Cloud):** Đang hoạt động tại `https://gundam-cloud-api.onrender.com` (đã xác minh `HTTP 200` cả `/health` lẫn `/api/rooms`), hỗ trợ đa cửa sổ trên cùng máy tính qua cơ chế tự tách phiên `IsSecondaryInstance`.

### 1.4. Ứng dụng Deep Learning — Mô hình Dự đoán & Gợi ý Đòn đánh Tiếp theo (`GundamSkillAdvisor.onnx`)
- **Định hướng cốt lõi:** Chuyển đổi giá trị Deep Learning từ ẩn phía sau (chỉ điều khiển quái) sang **Trợ lý Chiến thuật Trực quan Thời gian thực** hiển thị trực tiếp trên HUD khi giao chiến Boss/quái mạnh (`globalLevel >= 15`, Boss, Challenge, Final Domain), đồng thời giữ lại `GundamBotPolicy.onnx` (`253.5 KB`) để tạo kịch bản **AI Trợ lý đối đầu Boss AI**.
- **Kiến trúc mạng `PlayerSkillAdvisorNet` (Multi-Branch & Multi-Head — `96,975` tham số, `434.8 KB` ONNX Opset-15):**
  - **Đầu vào (3 tensor):**
    - `state [1, 40]`: Ảnh chụp trạng thái hiện tại (HP/Giáp/Burst người chơi & địch, One-Hot 3 Gundam, sát thương dự kiến, trạng thái vỡ giáp, cờ ngưỡng Boss ≤ 50% HP, chỉ số mục tiêu).
    - `boss_history [1, 6, 6]`: Chuỗi lịch sử 6 lượt hành động gần nhất của Boss (để dự đoán nhịp dồn sát thương / phòng thủ).
    - `action_mask [1, 4]`: Mặt nạ kỹ năng hợp lệ (chặn tuyệt đối chiêu thiếu Burst hoặc đang bị Tutorial khóa).
  - **Nhánh trích xuất đặc trưng:**
    - Nhánh tĩnh: MLP `40 → 128 → 128` (LayerNorm + GELU).
    - Nhánh chuỗi thời gian: **`UnrolledGRUCell` (6 bước, hidden 64)** cài đặt thuần toán tử cơ bản (`Linear + Sigmoid + Tanh`) thay cho `nn.GRU` nguyên khối, đảm bảo xuất ONNX Opset-15 **tương thích 100% trên Unity Sentis CPU**.
    - Hợp nhất (`Fusion`): `Concat(128 + 64) → 128`.
  - **3 Đầu ra Đa nhiệm (Multi-Task + Explainable AI):**
    1. `skill_logits [1, 4]`: Áp Action Masking nội đồ thị `raw * mask + (1 - mask) * (-1e4)` và Softmax nhiệt độ hiệu chuẩn **`T = 1.15`**.
    2. `win_prob [1, 1]`: Dự đoán xác suất thắng $P(\text{Win} \mid s) \in [0, 1]$ theo từng lượt.
    3. `reason_logits [1, 6]`: Dự đoán 6 mã lý do chiến thuật XAI được **điều kiện hóa theo xác suất kỹ năng chọn** (triệt tiêu mâu thuẫn Policy vs. XAI → đạt **100% XAI Consistency**).
  - **Tối ưu đồng thời cặp `(Skill, Target)`:** Với trận có 2–3 địch, chạy suy luận CPU trên từng mục tiêu còn sống (`≤ 3 × 0.393 ms ≈ 1.18 ms < 1.5 ms`) để chọn cặp `(Kỹ năng, Mục tiêu)` có `win_prob` lớn nhất.
- **Kết quả Thực nghiệm Định lượng (400 trận đánh giá — 3 Gundam × 4 cấp Boss):**
  - **Win Rate:** Deep PPO+GRU Advisor đạt **`72.5%`** vượt trội **`46.8%`** của Heuristic/Rule-Based (**+25.7%**) và **`16.5%`** của Random (**+56.0%**).
  - **Hiệu chuẩn độ tin cậy (Temperature Scaling):** **ECE giảm từ `0.1698` xuống `0.0719`** (giảm 57.7% sai số quá tự tin) tại $T = 1.15$.
  - **Đối chiếu Sim-to-Real Parity (PyTorch/ORT vs Unity Sentis):** Sai số tuyệt đối cực đại $< 10^{-4}$ trên tập vector kiểm chuẩn `AdvisorParityVectors.json`.
  - **Hiệu năng thời gian thực:** **`0.393 ms`** / lần suy luận trên CPU Sentis, có **Bảng Telemetry `[F4]`** hiển thị live 4 thanh Softmax, $P(\text{Win})$, độ trễ (ms) và công tắc chuyển đổi trực tiếp **ONNX ↔ Heuristic** ngay trong trận để chứng minh trước hội đồng.
- **Biểu đồ & Sơ đồ đã có sẵn (tái sử dụng trực tiếp):**
  - `Tools/SkillAdvisorAI/Reports/01_Advisor_WinRate_By_Gundam_Boss.png`
  - `Tools/SkillAdvisorAI/Reports/02_Advisor_Training_Convergence.png`
  - `Tools/SkillAdvisorAI/Reports/03_Advisor_SkillDistribution_ArmorState.png`
  - `Tools/SkillAdvisorAI/Reports/04_Advisor_Calibration_Reliability_ECE.png`
  - `Tools/BuildSlides/_advisor_docx_figures/fig1_advisor_net_arch.png`
  - `Tools/BuildSlides/_advisor_docx_figures/fig2_execution_pipeline.png`
  - `Tools/BotAI/Reports/01_WinRate_Progression_4Models.png`
  - `Tools/BotAI/Reports/02_Tactical_Counterplay_Lv30.png`
  - `Tools/BotAI/Reports/03_PPO_GRU_Training_Curve.png`

### 1.5. Các Phân hệ Gameplay & UX hoàn thiện trên nhánh `phuc`
1. **Màn hình Đăng nhập / Đăng ký AAA (`AuthOverlayUi.cs`)**: Key Art 3 Gundam (Unicorn, Strike Rouge, Extreme), chọn Máy chủ + Ping, đăng ký/đăng nhập lưu theo từng tài khoản riêng biệt cấp 1, chế độ Chơi khách Offline, nút bật/tắt nhạc góc trên.
2. **Sảnh chính Hangar (`HomeLobbyDashboard.cs`)**: Mô hình Gundam 3D xoay/thu phóng tự do, nâng cấp chỉ số trực tiếp (HP/ATK/DEF/SPD), Hồ sơ Chỉ huy, Hộp thư, Nhiệm vụ, Trạng thái Cloud trực tuyến.
3. **3 Gundam chơi được (`StrikerSelectionController.cs`)**: *Unicorn Gundam (PG)* (Buff + Full Burst 3.40x), *Strike Rouge (RG)* (Phá giáp đơn + AOE), *Extreme Gundam (EXA)* (Phòng thủ/Giáp + Phá giáp cực mạnh).
4. **Cửa hàng (`SHOP`), Kho đồ (`INVENTORY`) & Trang bị (`WEAPONRY`)**: 7 vị trí lắp mô-đun cộng chỉ số chiến đấu (giữ nguyên ngoại hình 3D sạch của Gundam với `ShowMountedVisuals = false`), đổi Ngoại hình Skin (`STRIKE DESIGN`).
5. **Trung tâm Chiến đấu (`BATTLE`) & Bàn Hologram 3D**:
   - 4 Chế độ đồng bộ giao diện mờ/sáng: `01 CHIẾN DỊCH` (6 bản đồ · 30 màn), `02 TẬP LUYỆN` (mở khóa chọn tự do 6 Pin trên Hologram 3D, 5/5 Burst, địch giảm 35% sát thương), `03 THỬ THÁCH` (chuỗi 6 bản đồ tăng dần độ khó + Trùm Cuối + 1.5X thưởng), `04 ĐẤU TRƯỜNG ONLINE 4P` (Phòng Cloud PvP/Co-op).
   - Logic bảo vệ UX: 6 Pin bản đồ trên bàn Hologram **chỉ mở khóa bấm chọn khi ở chế độ `TẬP LUYỆN`** (và bước Tutorial Pin 01), tự khóa mờ ở các chế độ khác.
6. **6 Chiến trường 3D + Bản đồ Chiến dịch 2D**: `01 Đại Lộ Thành Phố`, `02 Nhà Kho Khu 09`, `03 Tiền Đồn Sa Mạc`, `04 Cảng Chìm Đáy Biển`, `05 Miệng Núi Lửa`, `06 Vành Đai Quỹ Đạo`.
7. **Lãnh Địa Boss 50% HP (`FactoryAuditionDomain`)**: Chuyển cảnh vào Đấu trường Nhịp điệu 4 phím mũi tên khi Trùm Cuối xuống dưới 50% HP, tự động ngắt nhạc chiến đấu (duck BGM 0%) để phát nhạc Audition.
8. **Hệ thống Nhạc nền Động Cyber-Mecha (`GundamBgmManager.cs`)**: 6 track WAV 44.1 kHz Stereo (Login, Lobby, Battle, Boss, Victory, Defeat), chuyển mượt Equal-Power Crossfade, tự giảm âm khi Pause (35%), tự cao trào khi Boss yếu máu/Full Burst, phím tắt `[M]`.
9. **Cài đặt Hệ thống & Song ngữ trực tiếp (`LobbyServices.cs` + `VietnameseLocalizer.cs`)**: Âm lượng Tổng, Nhạc nền BGM, đổi ngôn ngữ trực tiếp `TIẾNG VIỆT ↔ ENGLISH`, Màn hình, Chất lượng Đồ họa (`THẤP/VỪA/CAO`), Giới hạn FPS (`30/60/MAX`), Đồng bộ Cloud, Xem lại Hướng dẫn Tân thủ, Đăng xuất.

---

## PHẦN 2: KỊCH BẢN CHỤP ẢNH 12 MÀN HÌNH THỰC TẾ (GIAI ĐOẠN 2 — CAPTURE PIPELINE)

Lưu toàn bộ ảnh chụp độ phân giải chuẩn **1920 × 1080 PNG (16:9)**, không dính thanh công cụ Unity Editor, không bị che/cắt chữ, vào thư mục **`Presentation/CaptureScreens/`**:

| Mã ảnh | Tên file chuẩn | Màn hình & Trạng thái cần chụp | Mục đích nhúng |
|---|---|---|---|
| **Cap01** | `Cap01_Login_Splash_AAA.png` | Màn hình Đăng nhập / Đăng ký AAA (thấy rõ Key Art 3 Gundam, khung bo tròn, chọn Máy chủ + Ping, nút Vào Game) | Word Ch.6 · Slide 06 |
| **Cap02** | `Cap02_Lobby_Hangar_3D.png` | Sảnh chính Hangar tiếng Việt (Gundam 3D trung tâm, thanh điều hướng, bảng Nâng cấp chỉ số, thanh `CLOUD TRỰC TUYẾN`) | Word Ch.6 · Slide 06 |
| **Cap03** | `Cap03_Striker_3Gundams.png` | Màn hình Đổi Gundam (thể hiện đủ 3 Gundam chơi được: Unicorn, Strike Rouge, Extreme EXA + thông số kỹ năng) | Word Ch.4/6 · Slide 07 |
| **Cap04** | `Cap04_Shop_And_Inventory.png` | Màn hình Cửa Hàng (hoặc ghép 2 ảnh Shop + Kho đồ tiếng Việt sạch rõ) | Word Ch.6 · Slide 07 |
| **Cap05** | `Cap05_Weaponry_7Slots_Clean.png` | Màn hình Trang Bị 7 vị trí (Gundam 3D sạch không có khối thừa, bảng so sánh chỉ số Hiện tại > Xem trước) | Word Ch.4/6 · Slide 07 |
| **Cap06** | `Cap06_Battle_Hologram_Training.png` | Màn hình Chiến Đấu chọn `02 TẬP LUYỆN` (6 Pin sáng chọn tự do, thẻ `06` gọn trong khung, 4 thẻ chế độ đồng bộ đẹp) | Word Ch.6 · Slide 08 |
| **Cap07** | `Cap07_Online_Squad_4P_Cloud.png` | Cửa sổ Đội hình Online 4P (đã tạo phòng hiện Mã mời 4 ký tự, danh sách 4 slot, trạng thái Cloud Live) | Word Ch.3/6 · Slide 11 |
| **Cap08** | `Cap08_Settings_Bilingual_Full.png` | Bảng Cài Đặt Hệ Thống (Âm lượng, BGM, nút `TIẾNG VIỆT / ENGLISH`, Đồ họa, FPS, Cloud Sync) | Word Ch.6 · Slide 08 |
| **Cap09** | `Cap09_Campaign_WorldMap_6Maps.png` | Bản đồ Chiến dịch 2D 6 khu vực (chụp mới hoặc dùng `Slide07_BanDoTheGioi_2D.png` sắc nét) | Word Ch.4/6 · Slide 09 |
| **Cap10** | `Cap10_Combat_DeepSkillAdvisor_HUD.png` | Trận đánh Boss có **Thẻ Gợi ý Đòn đánh Tiếp theo** phát sáng viền vàng + `% tự tin` + lý do XAI tiếng Việt | Word Ch.5/6 · Slide 15 |
| **Cap11** | `Cap11_Combat_Advisor_Telemetry_F4.png` | Trận đánh Boss đang mở **Bảng Telemetry `[F4]`** (4 thanh Softmax, `P(Win)`, `ms · Sentis CPU`, nút đổi ONNX/Heuristic) | Word Ch.5/7 · Slide 16 |
| **Cap12** | `Cap12_Docker_Cloud_WebConsole.png` | Giao diện Web Admin Console trực tiếp của Cloud Backend (`https://gundam-cloud-api.onrender.com/`) + log Docker | Word Ch.3/7 · Slide 12 |

*(Kết hợp thêm các ảnh 6 chiến trường 3D & Boss Audition 50% HP chất lượng cao đã có trong `Presentation/SlideImages/` để tạo trọn bộ hình minh họa không thiếu một phân hệ nào!)*

---

## PHẦN 3: BẢN THIẾT KẾ FILE WORD BÁO CÁO HOÀN CHỈNH (GIAI ĐOẠN 3A — `python-docx`)

### 3.1. Quy chuẩn định dạng học thuật chuẩn ĐH Công nghiệp TP.HCM (IUH)
- **Khổ giấy & Lề:** A4 (`210 × 297 mm`); Lề Trái `3.0 cm`, Phải `2.0 cm`, Trên `2.5 cm`, Dưới `2.5 cm`.
- **Phông chữ & Giãn dòng:** `Times New Roman` (báo cáo học thuật chuẩn) — Nội dung `13 pt`, giãn dòng `1.35`, căn đều (`Justify`), lùi đầu dòng `1.0 cm`; Chương (`Heading 1`): `16 pt` In đậm, In hoa, màu xanh Navy `#1B3C8B`, ngắt trang mới mỗi chương; Mục (`Heading 2`): `14 pt` In đậm; Tiểu mục (`Heading 3`): `13 pt` In đậm nghiêng.
- **Bảng biểu & Hình ảnh:** Mọi bảng kẻ khung chuyên nghiệp (header xanh `#1B3C8B` chữ trắng, hàng xen kẽ `#F3F6FB`, `cantSplit` + lặp tiêu đề khi sang trang `tblHeader`). Mọi hình ảnh căn giữa, có khung viền nhẹ, chú thích chuẩn `Hình X.Y: ...` in nghiêng dưới ảnh, không bị tách khỏi chú thích (`keep_with_next`).
- **Header & Footer:** Header tên đề tài `Đồ án Chuyên ngành CNTT — AR_Transformer_Gundam`; Footer đánh số trang tự động `Trang X / Y`.

### 3.2. Cấu trúc 8 Chương + Phụ lục (~45–60 trang)
- **Phần mở đầu:** Trang bìa chuẩn IUH (có khung đôi trang trọng), Trang phụ bìa, Lời cảm ơn, Lời cam đoan, Tóm tắt đồ án (Tiếng Việt & Abstract Tiếng Anh), Mục lục tự động (TOC field), Danh mục Hình ảnh, Danh mục Bảng biểu, Danh mục Từ viết tắt.
- **CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI**
  - 1.1. Lý do chọn đề tài & Bối cảnh ứng dụng AI/3D/Cloud trong Game.
  - 1.2. Mục tiêu và Phạm vi nghiên cứu (5 trụ cột: 3D Turn-Based, Deep RL Gợi ý Đòn đánh, Docker Cloud Online 4P, Boss Audition 50% HP, Đóng gói Windows `.exe`).
  - 1.3. Đối tượng, Phương pháp nghiên cứu & Đóng góp nổi bật của đồ án.
- **CHƯƠNG 2: PHÂN TÍCH YÊU CẦU & MÔI TRƯỜNG PHẦN CỨNG – PHẦN MỀM**
  - 2.1. Phân tích yêu cầu chức năng (Use-Case tổng quát: Tài khoản, Sảnh/Trang bị/Shop, 4 chế độ Chiến đấu, Trợ lý AI Đòn đánh, Online 4P, Cài đặt song ngữ).
  - 2.2. Phân tích yêu cầu phi chức năng (Độ trễ AI `< 2 ms`, FPS ổn định, đồng bộ WebSocket thời gian thực, bảo mật PBKDF2, chạy offline hoàn toàn cho AI).
  - 2.3. Môi trường Phần cứng phát triển & huấn luyện (Bảng thông số thật i5-12500H / RTX 3060 / 16GB RAM / Win 11 + Yêu cầu tối thiểu người chơi).
  - 2.4. Môi trường Phần mềm & Công nghệ sử dụng (Bảng chi tiết Unity 6, URP 17.5, Sentis 2.6.1, PyTorch 2.8 CUDA 12.8, ONNX 1.17, FastAPI, PostgreSQL 16, Docker Compose, Render Cloud).
- **CHƯƠNG 3: KIẾN TRÚC TỔNG THỂ HỆ THỐNG & ỨNG DỤNG DOCKER CLOUD BACKEND**
  - 3.1. Sơ đồ Kiến trúc Tổng thể 4 Tầng (Client Unity 3D ↔ Inference Sentis Offline ↔ Docker FastAPI/WebSocket ↔ PostgreSQL 16). *(Vẽ sơ đồ kiến trúc vector chất lượng cao bằng Matplotlib 300 DPI)*.
  - 3.2. Thiết kế Hạ tầng Containerization với Docker & Docker Compose (`Dockerfile`, `docker-compose.yml`, luồng `service_healthy`, Volume `gundam_pgdata`, biến môi trường).
  - 3.3. Thiết kế Cơ sở dữ liệu 4 bảng (`accounts`, `players`, `transactions`, `live_config`) & Cơ chế xác thực PBKDF2-SHA256 + Bearer Token.
  - 3.4. Hệ thống REST API (17 endpoints) & Kênh WebSocket Thời gian thực (`/ws/{player_id}`, `/ws/dashboard`) cho chế độ Online 4P Co-op/PvP và Web Console *(nhúng `Cap07`, `Cap12`)*.
  - 3.5. Quy trình triển khai Cloud trên Render (`https://gundam-cloud-api.onrender.com`) & Cơ chế cô lập phiên đa cửa sổ `IsSecondaryInstance`.
- **CHƯƠNG 4: THIẾT KẾ HỆ THỐNG GAMEPLAY 3D, 6 CHIẾN TRƯỜNG & ÂM THANH ĐỘNG**
  - 4.1. Thiết kế 3 Mẫu Gundam chơi được (Unicorn PG, Strike Rouge RG, Extreme EXA — bảng chỉ số & bộ 4 kỹ năng/Burst).
  - 4.2. Quy trình dựng 6 Chiến trường 3D URP & Bản đồ Chiến dịch 30 màn *(nhúng ảnh 6 map 3D + `Cap09`)*.
  - 4.3. Cơ chế Chiến đấu theo lượt (Hệ thống Burst 0–5, Phá giáp giảm 50% ST, Nhịp Né/Đỡ đòn) & Lãnh Địa Boss 50% HP `FactoryAuditionDomain` *(nhúng `Slide13_Boss_WarehouseAudition.png`)*.
  - 4.4. Hệ thống Kinh tế, Trang bị 7 vị trí sạch mô hình (`GundamPartRig`), Bàn Hologram 3D khóa chọn theo chế độ `TẬP LUYỆN`, và Hệ thống Nhạc nền Động Cyber-Mecha BGM 6 trạng thái (`GundamBgmManager`).
- **CHƯƠNG 5: ỨNG DỤNG DEEP LEARNING — MÔ HÌNH DỰ ĐOÁN & GỢI Ý ĐÒN ĐÁNH TIẾP THEO**
  - 5.1. Đặt bài toán & Lý do tách biệt Mô hình Trợ lý (`GundamSkillAdvisor.onnx`) khỏi Bot AI (`GundamBotPolicy.onnx`).
  - 5.2. Mô hình hóa MDP: Không gian trạng thái 40 chiều, Chuỗi lịch sử Boss `[6 × 6]`, Không gian hành động 4 kỹ năng + Action Masking nội đồ thị.
  - 5.3. Kiến trúc mạng `PlayerSkillAdvisorNet` (`UnrolledGRUCell` xuất ONNX Opset-15 an toàn 100%, Multi-Task Policy + WinProb + Conditional XAI Reason Head, 96.975 tham số) *(nhúng `fig1_advisor_net_arch.png`, `fig2_execution_pipeline.png`)*.
  - 5.4. Thuật toán huấn luyện PPO + GAE + Curriculum 4 cấp Boss trên GPU RTX 3060 & Hiệu chuẩn nhiệt độ Softmax (Temperature Scaling $T = 1.15$).
  - 5.5. Tối ưu đồng thời `(Skill, Target)` bằng Multi-Target Rollouts trên Unity Sentis CPU (`< 1.5 ms`) & Kiểm chứng Sim-to-Real Parity (`< 10^-4`).
  - 5.6. Kết quả thực nghiệm 400 trận & So sánh đa mô hình (Random vs. Greedy vs. Rule-Based Heuristic vs. Deep PPO+GRU) *(nhúng đủ 4 biểu đồ Skill Advisor + 3 biểu đồ Bot AI + `Cap10`, `Cap11`)*.
- **CHƯƠNG 6: HIỆN THỰC & MINH HỌA CHI TIẾT CÁC MÀN HÌNH HỆ THỐNG**
  - Trình bày bài bản từng màn hình từ khi khởi động đến khi kết thúc trận đấu, **mỗi màn hình có ảnh chụp thực tế sắc nét (`Cap01` → `Cap12`) + bảng mô tả thành phần UI + luồng tương tác người dùng**:
    - 6.1. Đăng nhập & Đăng ký (`Cap01`)
    - 6.2. Sảnh chính Hangar 3D (`Cap02`)
    - 6.3. Danh sách 3 Gundam (`Cap03`), Cửa hàng & Kho đồ (`Cap04`)
    - 6.4. Lắp ráp Trang bị 7 vị trí (`Cap05`)
    - 6.5. Trung tâm Chiến đấu 4 Chế độ & Bàn Hologram 3D (`Cap06`)
    - 6.6. Đấu trường Online 4P & Cloud Console (`Cap07`, `Cap12`)
    - 6.7. Cài đặt Hệ thống & Song ngữ trực tiếp VI/EN (`Cap08`)
    - 6.8. Màn hình Chiến đấu, Trợ lý Gợi ý Đòn đánh & Telemetry `[F4]` (`Cap10`, `Cap11`)
- **CHƯƠNG 7: KIỂM THỬ HỆ THỐNG, ĐÓNG GÓI WINDOWS `.EXE` & THỰC NGHIỆM ONLINE**
  - 7.1. Ma trận kịch bản kiểm thử chức năng (Unit / Integration / UI / AI Parity / Online 2 máy — 18 test cases, trạng thái PASS).
  - 7.2. Đánh giá hiệu năng thời gian thực (FPS, RAM/VRAM, độ trễ ONNX Sentis `0.393 ms`, thời gian phản hồi Cloud API).
  - 7.3. Quy trình đóng gói Windows Standalone 64-bit (`Transformer_Gundam.exe`), xử lý lỗi biên dịch URP/HDRP (`AnimRandomStart.cs`) & kiểm nghiệm chơi Online liên máy qua Render Cloud.
- **CHƯƠNG 8: KẾT LUẬN & HƯỚNG PHÁT TRIỂN**
  - 8.1. Tổng kết kết quả đạt được so với mục tiêu đề ra.
  - 8.2. Hạn chế còn tồn tại & Hướng phát triển tương lai (AR Mobile Build Android/iOS, mở rộng PvP Ranked toàn cầu, tinh chỉnh mô hình AI theo phong cách người chơi).
- **TÀI LIỆU THAM KHẢO (Chuẩn IEEE)** & **PHỤ LỤC** (Trích cấu hình `Dockerfile`, `docker-compose.yml`, bảng 40 chiều State Vector).

---

## PHẦN 4: BẢN THIẾT KẾ BỘ SLIDE THUYẾT TRÌNH PPTX (GIAI ĐOẠN 3B — 20 SLIDE CHUẨN MẪU IUH 16:9)

Dựng trực tiếp từ `Template Powerpoint v2 (ty le 16-9).pptx`, xuất ra `Presentation/AR_Transformer_Gundam_BaoVe_HoanChinh_IUH.pptx`:

| Slide | Nhãn phần | Tiêu đề Slide | Hình ảnh / Biểu đồ chính |
|---|---|---|---|
| **01** | TRANG BÌA | **AR_TRANSFORMER_GUNDAM** — Game Gundam 3D Turn-Based tích hợp Deep RL Gợi ý Đòn đánh & Docker Cloud Online 4P | Key Art Hangar + 4 Tech Pills + Thông tin SV/GVHD IUH |
| **02** | NỘI DUNG | Lộ trình Trình bày (6 phần chính — 12 phút bảo vệ) | 6 thẻ số hóa trực quan |
| **03** | ĐẶT VẤN ĐỀ | Lý do chọn đề tài & 5 Đóng góp cốt lõi của Đồ án | So sánh Game truyền thống vs. Hệ thống tích hợp AI + Cloud |
| **04** | HẠ TẦNG | Môi trường Phần cứng & Ngăn xếp Phần mềm (Tech Stack) | Bảng 2 cột: Hardware (i5-12500H/RTX 3060) & Software (Unity 6, Sentis, PyTorch, Docker, FastAPI) |
| **05** | KIẾN TRÚC | Kiến trúc Tổng thể Hệ thống 4 Tầng (Client – AI Offline – Docker API – PostgreSQL) | Sơ đồ kiến trúc hệ thống 300 DPI |
| **06** | MÀN HÌNH 1 | Luồng Người chơi: Đăng nhập AAA & Sảnh Hangar 3D Tiếng Việt | `Cap01_Login_Splash_AAA.png` + `Cap02_Lobby_Hangar_3D.png` |
| **07** | MÀN HÌNH 2 | Hệ thống 3 Gundam, Cửa hàng, Kho đồ & Trang bị 7 Vị trí sạch 3D | `Cap03_Striker_3Gundams.png` + `Cap04_Shop_And_Inventory.png` + `Cap05_Weaponry_7Slots_Clean.png` |
| **08** | MÀN HÌNH 3 | Trung tâm Chiến đấu 4 Chế độ (Hologram 3D) & Cài đặt Song ngữ VI/EN | `Cap06_Battle_Hologram_Training.png` + `Cap08_Settings_Bilingual_Full.png` |
| **09** | CHIẾN TRƯỜNG | 6 Chiến trường 3D URP & Bản đồ Chiến dịch 30 Màn chơi | `Cap09` + Collage 6 Map 3D (`City`, `Warehouse`, `Desert`, `Harbor`, `Volcano`, `Orbital`) |
| **10** | GAMEPLAY & BGM | Chiến đấu Theo lượt, Lãnh Địa Boss 50% HP Audition & Nhạc nền Động Cyber-Mecha | `Slide13_Boss_WarehouseAudition.png` + Sơ đồ 6 trạng thái BGM |
| **11** | DOCKER & CLOUD | Ứng dụng Docker Compose (`PostgreSQL 16` + `FastAPI`) & Bảo mật Tài khoản | Sơ đồ 2 Container Docker + 4 bảng DB + PBKDF2-SHA256 |
| **12** | ONLINE 4P | Đồng bộ Phòng 4P Co-op/PvP qua WebSocket & Live Cloud Console | `Cap07_Online_Squad_4P_Cloud.png` + `Cap12_Docker_Cloud_WebConsole.png` |
| **13** | DEEP LEARNING 1 | Bài toán Dự đoán Đòn đánh Tiếp theo & Kiến trúc `PlayerSkillAdvisorNet` | `fig1_advisor_net_arch.png` (40-dim State + 6×6 UnrolledGRU + 3 Multi-Task Heads) |
| **14** | DEEP LEARNING 2 | Huấn luyện PPO+GRU trên RTX 3060, Action Masking & Hiệu chuẩn Độ tin cậy ECE | `02_Advisor_Training_Convergence.png` + `04_Advisor_Calibration_Reliability_ECE.png` |
| **15** | DEEP LEARNING 3 | Luồng Suy luận Offline trên Unity Sentis (`0.393 ms`) & Tối ưu `(Skill, Target)` | `fig2_execution_pipeline.png` + `Cap10_Combat_DeepSkillAdvisor_HUD.png` |
| **16** | THỰC NGHIỆM AI | Kết quả Benchmark 400 Trận (`72.5%` vs `46.8%`) & Minh chứng Live Telemetry `[F4]` | `01_Advisor_WinRate_By_Gundam_Boss.png` + `Cap11_Combat_Advisor_Telemetry_F4.png` |
| **17** | BOT AI SONG SONG | Kịch bản AI Trợ lý đối đầu Deep Bot AI (`GundamBotPolicy.onnx`) | `01_WinRate_Progression_4Models.png` + `02_Tactical_Counterplay_Lv30.png` |
| **18** | KIỂM THỬ & BUILD | Kiểm thử Tổng thể, Hiệu năng & Đóng gói `Transformer_Gundam.exe` (Win64) | Bảng KPI (FPS, 0.393ms AI, Parity <1e-4, 0 lỗi Build, Cloud HTTP 200) |
| **19** | KẾT LUẬN | Tổng kết Thành quả & Hướng phát triển Tương lai (AR Mobile, Ranked PvP) | 2 cột: Đạt được vs. Mở rộng |
| **20** | CẢM ƠN & DEMO | Cảm ơn Hội đồng — Sẵn sàng Demo Trực tiếp (Game + `[F4]` AI + Online 4P) | Khung Q&A + Checklist Demo trực tiếp |

---

## PHẦN 5: QUY CHUẨN KIỂM ĐỊNH CHẤT LƯỢNG (QA GATE BẮT BUỘC)

1. **Chống sai lệch dữ liệu:** 100% số liệu phần cứng, phiên bản gói, API, bảng DB và chỉ số AI phải khớp tuyệt đối giữa Word, PPTX và mã nguồn thực tế trong `D:\AR_Transformer_Gundam`.
2. **Chất lượng ảnh chụp:** Tất cả 12 ảnh chụp mới phải kiểm tra mắt thường (`read_file`) đảm bảo rõ nét, đúng khung 16:9, không vỡ chữ tiếng Việt, không chụp nhầm khung đen hay lỗi UI.
3. **Chống vỡ bố cục Word & PPTX:**
   - Word: Chuyển thử sang PDF / kiểm tra XML cấu trúc bảng, mục lục, ảnh nhúng không thiếu file nào.
   - PPTX: Chuyển toàn bộ 20 slide sang PNG kiểm tra trực quan từng slide đảm bảo **0 lỗi chồng chữ, 0 lỗi tràn lề, 0 khung ảnh méo tỷ lệ**.
4. **Speaker Notes đầy đủ:** Mỗi slide đều có kịch bản thuyết trình tự nhiên (~30–45 giây/slide, tổng 10–12 phút) sẵn sàng cho buổi bảo vệ trước hội đồng.
