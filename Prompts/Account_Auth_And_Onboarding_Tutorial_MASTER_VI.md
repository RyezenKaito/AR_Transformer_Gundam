# PHÂN TÍCH HỆ THỐNG, GIẢI PHÁP KIẾN TRÚC & MASTER PROMPT CẤP CAO — ĐĂNG KÝ / ĐĂNG NHẬP TÀI KHOẢN & HƯỚNG DẪN TÂN THỦ TƯƠNG TÁC

> **Loại tài liệu:** Phân tích nghiệp vụ & kỹ thuật thực địa + Thiết kế giải pháp + Master Prompt cấp cao sẵn sàng triển khai cho Unity `6000.5.8f1` (URP `17.5.0`, Input System, TextMeshPro) & FastAPI/PostgreSQL (`Backend/app/`).
> **Dự án áp dụng:** `D:\AR_Transformer_Gundam`
> **Trạng thái:** Bản phân tích & đặc tả kiến trúc chuẩn trước khi lập trình (chưa sửa scene hay runtime khi chỉ lưu tài liệu).

---

# PHẦN A: PHÂN TÍCH YÊU CẦU & KIỂM TOÁN HIỆN TRẠNG DỰ ÁN

## 1. Bóc tách 5 yêu cầu cốt lõi của người dùng

Từ yêu cầu thực tế, hệ thống cần giải quyết trọn vẹn 5 trụ cột liên thông:

1. **Luồng Tài khoản (Register / Login):**
   - Người chơi mới mở game có thể **Tạo tài khoản mới** (Tên đăng nhập, Tên Chỉ huy/Commander Name, Mật khẩu, Xác nhận mật khẩu).
   - Người chơi đã có tài khoản chuyển tab **Đăng nhập** để khôi phục đúng tiến trình, Gundam, trang bị, Credits/Crystals và trạng thái hướng dẫn đã lưu.
2. **Rẽ nhánh sau Đăng ký (New Player vs Skip):**
   - Ngay sau khi đăng ký thành công, hiện bảng lựa chọn rõ ràng:
     - **Người chơi mới (Bắt đầu hướng dẫn):** Kích hoạt toàn bộ hệ thống hướng dẫn tương tác.
     - **Bỏ qua hướng dẫn:** Tắt toàn bộ chỉ dẫn, không làm phiền, vào thẳng sảnh Hangar tự do.
3. **Hướng dẫn chi tiết các nút & mô tả chức năng / loại quái khi ấn vào:**
   - Ở Sảnh Hangar (`HomeLobby`) và Màn hình `BATTLE` (Bản đồ Hologram 6 Map + 4 Mode): khi người chơi mới ấn vào từng nút / pin Map / thẻ Mode, hiển thị khung mô tả trực quan cho biết **nút/khu vực đó dùng để làm gì**, **bản đồ đó địa hình ra sao**, và **đấu với loại quái / Boss nào** (`RX-78-2 Ranged/Melee`, `AI Lv.1→30`, `Full Armor Unicorn // Overlord`, `Audition Warehouse`).
4. **3 Trải nghiệm Thực hành Tương tác (Interactive Hands-On Trials):**
   - **Chơi thử 1 Map thực chiến:** Trận mở màn an toàn trên `Map 01 · City Street` hướng dẫn từng thao tác chiến đấu theo lượt (chọn mục tiêu, tích Burst, phá giáp, đỡ/né `Parry/Dodge`, tung chiêu cuối `Full Burst`).
   - **Mua thử trang bị khi ấn vào `SHOP`:** Khi người chơi mới mở `SHOP`, tự động kích hoạt hướng dẫn mua thử 1 món trang bị/module thật (đảm bảo luôn đủ Credits / có ưu đãi Tân Thủ để không bị kẹt ví).
   - **Gán thử trang bị khi vào nơi gán trang bị trên Gundam (`WEAPONRY / MODULES`):** Khi người chơi mới mở khu vực lắp trang bị lên 7 bộ phận cơ thể Gundam (`WeaponryLoadout`), tự động dẫn từng bước chọn bộ phận → xem trước tăng chỉ số (`NOW > PREVIEW`) → bấm `EQUIP PART`.
5. **Tôn trọng tuyệt đối lựa chọn "Bỏ qua":**
   - Nếu chọn **Bỏ qua** ngay từ đầu (hoặc bấm **Bỏ qua hướng dẫn** giữa chừng), hệ thống đánh dấu `tutorialStatus = Skipped`, đóng sạch mọi overlay, trả quyền điều khiển 100% và **không hiện lại** ở các lần đăng nhập sau.

---

## 2. Kiểm toán hiện trạng Codebase (`D:\AR_Transformer_Gundam`)

Qua rà soát trực tiếp mã nguồn đang chạy trên nhánh `phuc`:

| Thành phần | Tệp hiện có | Hiện trạng & Điểm nối kỹ thuật |
|---|---|---|
| **Cloud & PlayerId** | `Assets/GundamLobby/Progression/Runtime/CloudSyncClient.cs` | Đang tự tạo ngẫu nhiên `pilot_xxxx` trong `PlayerPrefs`; đã có `IsSecondaryInstance` + `-player <id>` cho test nhiều cửa sổ Online 4P. **Chưa có màn hình Login/Register và chưa có xác thực mật khẩu.** |
| **Save Tiến trình** | `Assets/GundamLobby/Progression/Runtime/PlayerProgress.cs` | Đang dùng **1 key cố định** `SaveKey = "Gundam.Progression.v1"` trong `PlayerPrefs`. Nếu đăng xuất TK A rồi đăng nhập TK B trên cùng 1 PC sẽ **bị lẫn dữ liệu save** nếu không phân tách key theo `playerId`! |
| **Backend Database** | `Backend/app/db.py`, `Backend/app/main.py` | Đã chạy PostgreSQL với 3 bảng `players`, `transactions`, `live_config` + REST + WebSocket. **Chưa có bảng `accounts` và nhóm API `/api/auth/*`.** |
| **Điều hướng Sảnh** | `Assets/GundamLobby/Weaponry/Runtime/LobbyNavigationBar.cs`, `HomeLobbyDashboard.cs` | Thanh điều hướng gồm `Profile`, `Laboratory` (`Weaponry/Modules`), `Battle`, `Inventory`, `Shop`, `Settings`, `Striker`. `LobbyServices.BlocksInput` đang là chốt chặn chung ngăn `Esc` & phím tắt khi có modal mở. |
| **Chiến đấu & Map** | `Assets/GundamLobby/Battle/Runtime/BattleController.cs`, `BattleMapPin.cs`, `StoryArenaHost.cs` | Đã có 6 Map 3D (`City Street` → `Orbital Frontier`), 4 Mode (`01 Orbital Frontier`, `02 Training`, `03 Challenge`, `04 Online PvP Arena`), `BattleCanvas (order=70)`, `Campaign Selection (order=200)`, `OnlineSquadPanel (order=320)`. |
| **Cửa hàng (Shop)** | `Assets/GundamLobby/Shop/Runtime/ShopController.cs` | Đã có `Open()`, `ShowItem(int)`, mua vật phẩm bằng `Credits`/`Crystals` qua `PlayerProgress`. `ShopCanvas` ở `order=80`. |
| **Gán trang bị Gundam** | `Assets/GundamLobby/Weaponry/Runtime/WeaponryLoadout.cs` | Đã có đầy đủ 7 bộ phận cơ thể (`EquipmentSlot` 0..6: Head, Core, RightArm, LeftArm, Legs, Backpack, Auxiliary), nút `partButtons[7]`, `markers[7]` trên model 3D, `optionButtons[4]`, `statRows[6]`, `equip` (`EQUIP PART`), `kit` (`CLAIM ENGINEERING KIT`). `WeaponryCanvas` ở `order=60`. |

---

# PHẦN B: GIẢI QUYẾT 6 BÀI TOÁN KỸ THUẬT & UX CỐT LÕI

## Bài toán 1: Tách biệt dữ liệu nhiều tài khoản trên cùng 1 máy & Giữ nguyên Online 4P
- **Vấn đề:** Hiện tại `PlayerProgress` đọc/ghi chung một khóa `Gundam.Progression.v1` nên 2 tài khoản đăng nhập luân phiên trên 1 máy sẽ ghi đè nhau; đồng thời không được làm hỏng cơ chế mở 2–4 cửa sổ `.exe` test Online của Duy (`CloudSyncClient.IsSecondaryInstance`).
- **Giải pháp:**
  1. Đổi khóa lưu cục bộ theo tài khoản: `SaveKeyFor(string playerId) => "Gundam.Progression.v1." + playerId` (tự migrate dữ liệu cũ nếu có).
  2. Tách `AuthSession` (quản lý `CurrentAccountId`, `Username`, `DisplayName`, `AuthToken`, `IsGuest`, `IsAuthenticated`).
  3. Khi mở cửa sổ phụ (`IsSecondaryInstance == true`): vẫn hiện màn hình Login nhưng **không ghi đè token nhớ đăng nhập (`RememberMe`) của cửa sổ chính**, đồng thời có nút nhanh **`QUICK TEST PILOT`** để test 2–4 cửa sổ Online ngay trong 1 click!

## Bài toán 2: Xác thực an toàn & Không bao giờ "chết kẹt" khi Server Render ngủ hoặc mất mạng
- **Vấn đề:** Server Render Free có thể mất 15–30s để thức dậy (cold start) hoặc người chơi test offline không có mạng. Nếu chỉ phụ thuộc 100% vào HTTP sẽ gây treo màn hình Login.
- **Giải pháp — Kiến trúc Hybrid Auth (Cloud Primary + Local Vault Fallback):**
  1. **Backend (`Backend/app/auth.py` + `db.py`):**
     - Thêm bảng `accounts (player_id TEXT PRIMARY KEY, username TEXT UNIQUE NOT NULL, password_hash TEXT NOT NULL, salt TEXT NOT NULL, commander_name TEXT NOT NULL, tutorial_status TEXT NOT NULL DEFAULT 'pending', created_at TIMESTAMPTZ, last_login_at TIMESTAMPTZ)`.
     - Hash mật khẩu bằng **`hashlib.pbkdf2_hmac('sha256', ..., iterations=120_000)`** (100% Python stdlib — **không cần cài thêm thư viện ngoài**, triển khai Docker/Render 0 lỗi!).
     - Cấp token ký bằng **`HMAC-SHA256`** (`AUTH_SECRET` từ biến môi trường, có default dev an toàn).
     - API mới:
       - `POST /api/auth/register` (`username`, `password`, `commanderName`) → kiểm tra trùng `username` (case-insensitive), tạo bản ghi `accounts` + tạo sẵn `players` với gói tân thủ mặc định → trả `{ playerId, username, commanderName, token, isNewAccount: true, tutorialStatus: "pending", saveData }`.
       - `POST /api/auth/login` (`username`, `password`) → xác thực hash constant-time (`hmac.compare_digest`), cập nhật `last_login_at` → trả `{ playerId, username, commanderName, token, isNewAccount: false, tutorialStatus, saveData }`.
       - `GET /api/auth/me` (Header `Authorization: Bearer <token>`) → tự động đăng nhập lại (Auto-Login) nếu token còn hạn.
       - `POST /api/auth/tutorial` (`tutorialStatus`, `tutorialFlags`) → lưu tiến độ hướng dẫn đồng bộ lên Cloud.
  2. **Unity Client (`AuthService.cs`):**
     - Luôn thử gọi Cloud API trước (`timeout = 10s`, hiện trạng thái `"Đang kết nối máy chủ Cloud..."`).
     - Nếu không có mạng / server lỗi kết nối → tự động chuyển mượt sang **Local Account Vault** (`Application.persistentDataPath/gundam_accounts.json`, hash SHA-256 + salt cục bộ) kèm thông báo rõ *"Chế độ Offline — Tài khoản lưu trên máy"* để người chơi vẫn đăng ký/đăng nhập và trải nghiệm đầy đủ 100% luồng hướng dẫn!
     - Hỗ trợ nút **Đăng xuất (`LOG OUT`)** trong mục `PROFILE` / `SETTINGS` để đổi tài khoản bất cứ lúc nào.

## Bài toán 3: Sắp xếp thứ tự tầng UI (Canvas Sorting Order) & Chặn lọt Input
- **Vấn đề:** `HomeLobby` có tới 8 Canvas chồng nhau (`0 → 320`). Nếu Overlay Đăng nhập hoặc Hướng dẫn đặt sai `sortingOrder` hoặc để lọt click/phím `Esc`, người chơi sẽ bấm nhầm nền hoặc xoay camera Hangar phía sau.
- **Giải pháp phân tầng chuẩn (Sorting Order Contract):**
  - `HomeLobby (0)` < `Inventory (40)` < `Design (45)` < `Striker (50)` < `Weaponry (60)` < `Battle (70)` < `Shop (80)` < `Lab Tabs (100)` < `Campaign (200)` < `OnlineSquadPanel (320)`
  - **`TutorialOverlayCanvas = 360`** (nằm trên mọi màn hình Lobby/Shop/Weaponry/Battle, dưới Modal Đăng nhập!).
  - **`AuthOverlayCanvas = 420`** (cao nhất toàn game — che kín sảnh cho tới khi đăng nhập xong; đồng thời nối vào `LobbyServices.BlocksInput` để khóa `Esc`, xoay Hangar và mọi phím tắt!).

## Bài toán 4: Kỹ thuật Spotlight "Đục lỗ 4 mảng" (4-Quad Hole Mask) — Vừa làm nổi nút thật, vừa bấm trực tiếp được!
- **Vấn đề:** Nếu vẽ 1 tấm phủ tối full-screen (`raycastTarget = true`), người chơi sẽ không bấm được nút thật bên dưới; ngược lại nếu để `raycastTarget = false`, người chơi lại bấm lung tung sang nút khác làm gãy luồng hướng dẫn.
- **Giải pháp chuẩn AAA:**
  - Dùng **4 tấm tối độc lập (Top, Bottom, Left, Right)** bao sát 4 cạnh của `RectTransform` mục tiêu thật (tính theo `RectTransformUtility.WorldToScreenPoint` mỗi khung hình trong `LateUpdate()`):
    - Vùng tối xung quanh chặn click (`raycastTarget = true`).
    - **Chính giữa là "lỗ trống vật lý"** bao quanh đúng nút thật (`BATTLE`, `SHOP`, `WEAPONRY`, `EQUIP PART`, `BUY`, Pin Map 01..06...) với khung viền neon cyan/gold nhấp nháy + mũi tên chỉ hướng → Người chơi **ấn trực tiếp lên nút thật của game**, không cần nhân bản nút giả!
  - Kèm 1 **Thẻ Trình báo Giải thích (Operator Tooltip Card)** tự tính vị trí thông minh (tự đặt sang trái/phải/trên/dưới để không bao giờ bị tràn ra ngoài khung `1920×1080` và không che nút đang hướng dẫn!).

## Bài toán 5: Giải thích chi tiết khi ấn từng nút / Map / Quái — Tránh "nhồi chữ" & Tránh khóa cứng người chơi
- **Vấn đề:** Nếu bắt người chơi phải bấm tuần tự 15 nút mới được vào chơi, trải nghiệm sẽ rất gò bó.
- **Giải pháp kết hợp 2 chế độ siêu mượt (`TutorialMode`):**
  1. **Phần 1 — Giới thiệu Sảnh & Chế độ Giải thích Khi Ấn (`Explain-on-Tap`):**
     - Ngay sau khi chọn **"Tôi là người chơi mới"**, Operator AI chào mừng và hiển thị **Bảng Nhiệm Vụ Tân Thủ (3 Mục tiêu chính)** ở góc phải trên + giải thích ngắn 4 khu vực trọng yếu ở Sảnh (`BATTLE`, `SHOP`, `WEAPONRY`, `STRIKER`).
     - Khi ở chế độ Tân Thủ (`Active`), **mỗi lần người chơi ấn vào 1 nút / khu vực / Map Pin / Mode lần đầu tiên**, hiện ngay **Thẻ Mô tả Tương tác (Contextual Guide Card)** giải thích đúng ngữ cảnh đó:
       - Ấn **`BATTLE`**: Giải thích Bản đồ Hologram 3D & 4 Chế độ (`01 Orbital Frontier`, `02 Training`, `03 Challenge`, `04 Online PvP Arena`).
       - Ấn **từng Pin Map `01..06` trên Bản đồ Hologram**: Hiện thẻ mô tả **Bối cảnh 3D + Loại quái/Boss sẽ gặp + Độ khó AI**:
         - `01 CITY STREET`: Đại lộ đô thị 18m · Quái `RX-78-2 Scout / Ranged` (`LV 1–5`) · AI cơ bản làm quen chiến đấu.
         - `02 WAREHOUSE SECTOR 09`: Nhà kho công nghiệp 18m · Quái `RX-78-2 Melee Assault` (`LV 6–10`) · AI bắt đầu biết phá giáp (`GuardBreak`).
         - `03 DESERT OUTPOST`: Hẻm núi đá đỏ Red Canyon · Đội hình hỗn hợp (`LV 11–15`) · AI bật trí nhớ GRU đọc nhịp né đòn.
         - `04 SUNKEN HARBOR`: Cảng chìm đáy biển 42m · Đội hình bọc thép (`LV 16–20`) · AI phối hợp `TacticalGuard` + nhử né `DelayedFeint`.
         - `05 VOLCANIC CALDERA`: Đảo đá basalt giữa hồ dung nham · Tinh nhuệ 3 đơn vị (`LV 21–25`) · AI mở đủ 6 kỹ năng + `SquadOverdrive`.
         - `06 ORBITAL FRONTIER`: Chiến trường vũ trụ không trọng lực 360° · **Boss cuối `FULL ARMOR UNICORN // OVERLORD` (`LV 30`)** · Ở ≤50% HP kéo vào **Warehouse Audition Domain** đấu nhịp điệu!
       - Ấn **`STRIKER`**: Giải thích 3 Gundam chơi được (`Unicorn`, `Strike Rouge Ootori`, `Extreme Gundam EXA`) và bộ 4 kỹ năng riêng.
       - Ấn **`INVENTORY`**: Giải thích kho vật phẩm tiêu hao, chuẩn bị trước trận (`Prepare`) và nâng cấp cấp độ Gundam.
  2. **Phần 2 — 3 Nhiệm vụ Thực hành Kích hoạt Đúng Ngữ cảnh (Contextual Hands-On Quests):**
     - **Nhiệm vụ A — Chơi thử 1 Map (`Trial Battle`):**
       - Người chơi bấm nút **`CHƠI THỬ 1 MAP NGAY`** trên bảng nhiệm vụ (hoặc chọn `01 City Street` trong Battle) → Vào `StreetCity_Battle.unity` với cờ `SortieSession.IsTutorialTrial = true`:
         - Chỉ sinh **1 quái RX-78-2 tập sự** (`HP × 0.55`, `ATK × 0.45`, AI `Lv.1`, người chơi bất tử sàn `MinimumHealthForTest = 1`).
         - `BattleTutorialCoach` hướng dẫn từng lượt trực tiếp trên HUD thật (`StoryBattleHud`):
           1. **Lượt 1 — Đánh thường `[1]`:** Giải thích thanh `BURST (0–5)` & chọn mục tiêu bằng click chuột / phím mũi tên.
           2. **Lượt địch — Phản xạ `Parry [Q]` / `Dodge [E]`:** Tự làm chậm nhẹ thời gian (`0.55×`) khi địch ra đòn lần đầu + nổi sáng thanh canh nhịp để người chơi bấm đỡ/né thành công dễ dàng!
           3. **Lượt 2 — Phá Giáp (`ARMOR BREAK`) bằng Skill `[2]`/`[3]`:** Giải thích giáp vàng giảm 50% sát thương, phá vỡ giáp để gây choáng & đánh trọn 100% sát thương.
           4. **Lượt 3 — Chiêu cuối `FULL BURST [4]`:** Nạp đầy `5/5 BURST` để người chơi tung chiêu cuối kết liễu → Thắng trận thử, thưởng **`+2.000 Credits + 1 Module Tân Thủ`**, quay về Sảnh Hangar tự động tích xanh Nhiệm vụ A!
     - **Nhiệm vụ B — Mua thử trang bị khi ấn vào `SHOP` (`ShopController`):**
       - Hễ người chơi mới đang bật hướng dẫn **ấn vào `SHOP`** (và chưa xong Nhiệm vụ B):
         - Tự động kiểm tra: nếu `PlayerProgress.Credits < giá món rẻ nhất` → cấp ngay **Trợ cấp Tân Thủ (`Tutorial Stipend`)** để không bao giờ bị báo "Not enough Credits"!
         - Spotlight lần lượt: (1) Thẻ giải thích khu vực Shop (`Credits` mua trang bị/module/vật phẩm, `Crystals` mua skin) → (2) Spotlight vào **món trang bị/module đầu tiên hợp túi tiền** (`ShopItemCard`) → (3) Spotlight nút **`BUY`** trong khung chi tiết → Khi sự kiện `ShopController.ItemPurchased` bắn ra → Tích xanh Nhiệm vụ B + hiện gợi ý 1 chạm **`ĐI GÁN TRANG BỊ LÊN GUNDAM →`**!
     - **Nhiệm vụ C — Gán thử trang bị khi vào nơi gán trang bị trên Gundam (`WeaponryLoadout`):**
       - Hễ người chơi mới đang bật hướng dẫn **mở `LABORATORY → WEAPONRY`** (và chưa xong Nhiệm vụ C):
         - Tự động kiểm tra: nếu kho chưa có trang bị nào tương thích cho slot đầu tiên (VD `RightArm`) → tự tặng miễn phí 1 Module cơ bản (hoặc hướng dẫn bấm `CLAIM ENGINEERING KIT` ngay trên panel trái!).
         - Spotlight lần lượt: (1) **Chọn bộ phận cơ thể Gundam** (`partButtons[2]` Right Arm hoặc chấm `Hotspot` trên model 3D, kèm giải thích 7 bộ phận & 6 chỉ số) → (2) **Chọn trang bị tương thích** (`optionButtons[0]`, chỉ nổi khung `COMBAT STATS: NOW > PREVIEW` thấy chỉ số tăng màu xanh!) → (3) **Bấm nút `EQUIP PART`** → Khi sự kiện `WeaponryLoadout.PartEquipped` bắn ra → Hiệu ứng ăn mừng, tích xanh Nhiệm vụ C!
     - Khi cả **3/3 Nhiệm vụ** hoàn thành → Hiện popup chúc mừng **"HOÀN TẤT HUẤN LUYỆN TÂN THỦ!"**, thưởng **`+3.000 Credits + 50 Crystals`**, chuyển `tutorialStatus = Completed`, đồng bộ Cloud và tắt hoàn toàn mọi overlay hướng dẫn!

## Bài toán 6: Luồng "Bỏ qua hướng dẫn" sạch tuyệt đối & Khả năng xem lại khi cần
- Nếu người chơi chọn **`BỎ QUA HƯỚNG DẪN`** ngay sau khi đăng ký (hoặc bấm nút **`BỎ QUA`** ở góc phải trên trong bất kỳ bước nào):
  1. Gọi `TutorialDirector.SkipAll()` → lập tức hủy mọi Spotlight, đóng mọi Tooltip, khôi phục `Time.timeScale = 1f`, trả `LobbyServices.BlocksInput = false`.
  2. Ghi `tutorialStatus = TutorialStatus.Skipped` vào `PlayerProgress.SaveData` + gọi `POST /api/auth/tutorial` (nếu online).
  3. Từ thời điểm đó trở đi, toàn bộ hook ở `HomeLobby`, `Battle`, `Shop`, `Weaponry`, `StoryArenaHost` đều kiểm tra `if (!TutorialState.IsActive) return;` ngay dòng đầu tiên (**0 overhead, 0 popup làm phiền**).
  4. Trong mục **`SETTINGS`**, thêm 1 nút tùy chọn **`KHỞI ĐỘNG LẠI HƯỚNG DẪN TÂN THỦ`** phòng trường hợp người chơi đã bỏ qua nhưng muốn xem lại về sau.

---

# PHẦN C: MASTER PROMPT CẤP CAO (COPY & THỰC THI TRỰC TIẾP)

> **Hướng dẫn sử dụng:** Copy toàn bộ khối prompt dưới đây gửi cho Agent lập trình (hoặc chạy trực tiếp trong workspace `D:\AR_Transformer_Gundam`). Prompt đã khóa chặt kiến trúc, đường dẫn file thật, tiêu chuẩn kiểm định và ràng buộc chống phá vỡ tính năng hiện có.

```markdown
# MASTER PROMPT — XÂY DỰNG HỆ THỐNG TÀI KHOẢN (ĐĂNG KÝ / ĐĂNG NHẬP) & HƯỚNG DẪN TÂN THỦ TƯƠNG TÁC (INTERACTIVE ONBOARDING) CHO AR_TRANSFORMER_GUNDAM

## 1. BỐI CẢNH & MỤC TIÊU
Bạn đang làm việc trực tiếp trên dự án Unity 6 (`6000.5.8f1`, URP `17.5.0`, New Input System, TextMeshPro) kết hợp Backend FastAPI + PostgreSQL tại `D:\AR_Transformer_Gundam`.

Hãy thiết kế và triển khai trọn bộ **Hệ thống Tài khoản Người chơi (Đăng ký / Đăng nhập / Đăng xuất / Lưu tiến trình riêng từng tài khoản)** nối liền với **Hệ thống Hướng dẫn Tân thủ Tương tác (Interactive Onboarding Tutorial)** đáp ứng chính xác luồng trải nghiệm sau:

1. **Màn hình Xác thực khi mở game (`HomeLobby.unity`):**
   - Cho phép **Đăng ký tài khoản mới** (`Username`, `Tên Chỉ huy`, `Mật khẩu`, `Xác nhận mật khẩu`) và **Đăng nhập** nếu đã có tài khoản.
   - Hỗ trợ tự động nhớ phiên đăng nhập (`Auto-Login`), nút **Đăng xuất (`LOG OUT`)** trong `PROFILE`/`SETTINGS`, và cơ chế **Hybrid Auth**: kết nối Cloud Backend (`CloudSyncClient.BaseUrl`) là chính, nhưng nếu mất mạng/timeout thì tự động fallback sang kho tài khoản cục bộ (`Application.persistentDataPath/gundam_accounts.json`) + tùy chọn `CHƠI KHÁCH (OFFLINE)` để không bao giờ kẹt màn hình đăng nhập.
   - Giữ nguyên tương thích 100% với tính năng **chơi Online 4P mở nhiều cửa sổ trên cùng 1 máy** (`CloudSyncClient.IsSecondaryInstance` + tham số `-player <id>`): cửa sổ phụ không được ghi đè session/PlayerPrefs của cửa sổ chính và có nút **`QUICK TEST PILOT`** đăng nhập nhanh để test 2–4 người.
2. **Rẽ nhánh sau khi Đăng ký thành công:**
   - Hiển thị hộp thoại lựa chọn trực quan với 2 lựa chọn rõ ràng:
     - **`TÔI LÀ NGƯỜI CHƠI MỚI — BẮT ĐẦU HƯỚNG DẪN`**: Kích hoạt chế độ hướng dẫn chi tiết (`tutorialStatus = Active`).
     - **`ĐÃ QUEN GAME — BỎ QUA HƯỚNG DẪN`**: Đặt `tutorialStatus = Skipped`, đóng sạch mọi chỉ dẫn và vào chơi tự do hoàn toàn không hiển thị hướng dẫn nữa.
3. **Hướng dẫn chi tiết khi ấn từng nút / khu vực / Bản đồ / Quái:**
   - Trong chế độ Tân Thủ (`Active`), xây dựng lớp **Spotlight 4-Quad Hole Mask** (để hở đúng nút thật bên dưới vẫn click được bình thường) + **Thẻ Mô tả AI Operator tiếng Việt**.
   - Khi ấn vào các nút trên Sảnh (`BATTLE`, `SHOP`, `WEAPONRY / MODULES`, `STRIKER`, `INVENTORY`, `SETTINGS`) hoặc ấn vào từng **Map Pin (`01–06`)** và từng **Battle Mode (`01–04`)** trong màn hình `BATTLE`: hiển thị mô tả rõ ràng **nút/khu vực đó dùng để làm gì**, **bản đồ có địa hình gì**, và **sẽ đấu với loại quái / Boss nào** (`RX-78-2 Ranged/Melee`, `AI Lv.1→30`, `Boss Map 6 Full Armor Unicorn // Overlord` + `Audition Warehouse Sector 09`).
4. **3 Nhiệm vụ Thực hành Tương tác (có bảng theo dõi góc phải trên + kích hoạt theo đúng nơi người chơi vào):**
   - **Thực hành 1 — Chơi thử 1 Map (`Tutorial Trial Battle`):** Cho người chơi mới đánh thử 1 trận mẫu an toàn trên `StreetCity_Battle.unity` (`1× RX-78-2` tập sự, máu người chơi không tụt dưới 1 HP) hướng dẫn trực tiếp trên HUD chiến đấu thật: chọn mục tiêu & đánh thường `[1]` tích Burst → đỡ/né đúng nhịp `Parry [Q]` / `Dodge [E]` (tự slow-motion `0.55×` ở nhịp hướng dẫn đầu) → phá giáp `[2]/[3]` → tung chiêu cuối `Full Burst [4]` kết liễu và nhận thưởng tân thủ quay về sảnh.
   - **Thực hành 2 — Mua thử trang bị khi ấn vào `SHOP`:** Khi người chơi mới mở `SHOP` (và chưa xong bước Shop), tự đảm bảo đủ Credits (tặng gói trợ cấp tân thủ nếu thiếu), spotlight dẫn người chơi **chọn 1 trang bị/module** → giải thích tác dụng & tiền tệ → spotlight nút **`BUY`** → ghi nhận hoàn tất ngay khi mua thành công và gợi ý sang mục gán trang bị.
   - **Thực hành 3 — Gán thử trang bị khi vào nơi gán trang bị trên Gundam (`WEAPONRY / MODULES`):** Khi người chơi mới mở `WeaponryLoadout` (và chưa xong bước Gán trang bị), tự đảm bảo kho có sẵn ít nhất 1 module tương thích cho slot mặc định (`RightArm` hoặc bấm `CLAIM ENGINEERING KIT`), spotlight dẫn người chơi **chọn bộ phận trên Gundam 3D / danh sách 7 bộ phận** → **chọn trang bị trong danh sách tương thích** (chỉ nổi bảng `NOW > PREVIEW` tăng chỉ số) → spotlight nút **`EQUIP PART`** → hoàn tất bước gán trang bị.
   - Khi hoàn thành đủ 3/3 mục tiêu: tặng thưởng hoàn tất (`+3.000 Credits + 50 Crystals`), chuyển `tutorialStatus = Completed`, đồng bộ lưu vào tài khoản.
   - Luôn có nút **`BỎ QUA HƯỚNG DẪN`** ở góc trên phải của mọi bước hướng dẫn (kèm tùy chọn **`XEM LẠI HƯỚNG DẪN`** trong `SETTINGS`).

---

## 2. RÀNG BUỘC BẮT BUỘC & CHỐNG LỖI THỰC ĐỊA (KHÔNG ĐƯỢC VI PHẠM)
1. **Không phá vỡ cấu trúc `HomeLobby.unity` hay bất kỳ Prefab/Scene nào hiện có:** Toàn bộ UI Đăng nhập, Popup chọn Tân thủ/Bỏ qua, Spotlight, Tooltip và Bảng Nhiệm vụ phải được **dựng động hoàn toàn bằng code (procedural uGUI/TMP)** theo đúng phong cách hình học `LobbyShape` + `ProgressionUi` + bảng màu Cyan/Gold/Navy của `GundamLobby`.
2. **Bắt buộc dùng font tiếng Việt (`Lobby Vietnamese SDF`):** Toàn bộ `TMP_Text` và `TMP_InputField` của `AuthOverlayUi`, `TutorialSpotlightUi`, `BattleTutorialCoach` phải nạp **`Lobby Vietnamese SDF`** (tìm qua `Resources` / `FindObjectsOfTypeAll<TMP_FontAsset>()` ưu tiên tên chứa `"Vietnamese"`) để **tuyệt đối không lỗi ô vuông `□□□`** khi hiển thị dấu tiếng Việt.
3. **Không sửa hỏng 6 Map 3D, 3 Gundam chơi được (`Unicorn`, `StrikeRouge`, `Extreme`), Boss Map 6 (`Full Armor Unicorn`), Audition Warehouse, Deep Bot AI ONNX, hay Online Squad 4P.**
4. **Cô lập tuyệt đối save-data & trạng thái theo tài khoản:**
   - Sửa `PlayerProgress.cs` dùng khóa lưu riêng theo `playerId` (`Gundam.Progression.v1.<playerId>`), đồng thời cô lập/khôi phục đúng `EquippedId` và tiến độ màn theo tài khoản khi gọi `SwitchAccount(...)` để đăng xuất TK A → đăng nhập TK B trên cùng 1 PC không bao giờ bị lẫn Credits, Gundam, trang bị hay trạng thái Tutorial.
   - `AuthSession.IsAuthenticated` giữ bền trong RAM qua các lần `SceneManager.LoadScene` để **khi đánh xong trận thử quay về `HomeLobby` KHÔNG hiện lại màn hình Đăng nhập**.
   - Nếu chạy game với tham số dòng lệnh `-player <id>`, tự động bỏ qua màn hình Auth (đăng nhập nhanh bằng ID đó) để không chặn script test đa cửa sổ.
5. **Chống Race Condition của `CloudSyncClient` & Xử lý cả `HTTP 404/502/503` trên Render:**
   - Trì hoãn auto-sync & kết nối WebSocket của `CloudSyncClient` cho đến khi `AuthSession.IsAuthenticated == true`. Khi người chơi **Đăng xuất → Đăng nhập tài khoản khác**, phải **ngắt sạch WebSocket cũ** rồi mới mở WebSocket mới với `playerId` mới.
   - Khi gọi `/api/auth/register` hoặc `/api/auth/login`: khóa nút submit (`interactable = false`) chống bấm đúp; nếu gặp mất mạng, timeout, **hoặc `HTTP 404 / 502 / 503`** (trường hợp server Render chưa kịp redeploy route `/api/auth/*`), tự động fallback mượt sang **Local Account Vault** (`Application.persistentDataPath/gundam_accounts.json`) kèm thông báo rõ *"Chế độ Offline — Lưu tài khoản trên máy"* để không bao giờ kẹt đăng nhập.
6. **Phân tầng Canvas Sorting Order & Chống lọt Input / Chống Soft-Lock:**
   - `TutorialOverlayCanvas`: `sortingOrder = 360`; `AuthOverlayCanvas`: `sortingOrder = 420`.
   - Nối cả `AuthOverlayUi.IsBlocking` và `TutorialSpotlightUi.IsModalBlocking` vào `LobbyServices.BlocksInput`, đồng thời khóa kéo xoay Hangar (`HomeLobbyController`) và xoay bản đồ 3D (`BattleMapDrag`) khi modal Auth/Spotlight đang mở.
   - **Watchdog chống kẹt màn hình (Anti-Soft-Lock):** Trong `TutorialSpotlightUi.LateUpdate()`, nếu `targetRect == null || !targetRect.gameObject.activeInHierarchy` (ví dụ người chơi ấn `Esc` đóng `Shop`/`Weaponry` giữa chừng), lập tức ẩn 4 tấm che tối và trả về bảng `Quest Tracker` không chặn click — **tuyệt đối không để màn hình bị đóng băng bởi overlay mồ côi**.
7. **An toàn cho trận chơi thử (`BattleTutorialCoach`) & chọn mục tiêu động trong Shop / Weaponry:**
   - Trong trận thử `City Street`, kẹp cả `player.MinimumHealthForTest = 1` lẫn **`enemy.MinimumHealthForTest = 1` ở các bước 1–3** (tránh người chơi đánh chết quái sớm trước khi tới bước 4 `Full Burst`), rồi mở `enemy.MinimumHealthForTest = 0` đúng lúc bước 4 để chiêu cuối kết liễu đẹp mắt. Trong `BattleTutorialCoach.OnDestroy()`, **bắt buộc khôi phục `Time.timeScale = 1f`** để thoát trận giữa lúc slow-mo không làm chậm Lobby.
   - Trong `Shop`, tự động chọn **thẻ món đồ đầu tiên có thể mua được bằng Credits** (bỏ qua món đã sở hữu/skin); trong `Weaponry`, tự kiểm tra nếu kho chưa có module tương thích thì tặng 1 module cơ bản rồi mới mở spotlight chọn bộ phận → `EQUIP PART`.
8. **Backend không thêm dependency ngoài:** Dùng `hashlib.pbkdf2_hmac('sha256', ...)`, `secrets`, `hmac` có sẵn trong Python stdlib để Docker & Render build sạch 100%.
9. **Zero Warning/Error & Zero Memory Leak:** Dọn sạch toàn bộ event listeners trong `OnDestroy()`, kiểm tra null an toàn, tương thích Unity `6000.5.8f1` (`FindAnyObjectByType`, New Input System `Keyboard.current`).

---

## 3. KIẾN TRÚC TỆP CẦN TẠO & ĐIỂM MÓC CHÍNH XÁC

### A. Backend (`Backend/app/`)
1. **Sửa `Backend/app/db.py`:**
   - Trong `init_schema()`, thêm bảng `accounts` (`player_id PRIMARY KEY`, `username_lower UNIQUE`, `username_display`, `password_hash`, `password_salt`, `commander_name`, `tutorial_status DEFAULT 'pending'`, `tutorial_flags JSONB DEFAULT '{}'::jsonb`, `created_at`, `last_login_at`).
2. **Tạo mới `Backend/app/auth.py`:**
   - `hash_password(password, salt)` dùng `PBKDF2-HMAC-SHA256` (`120_000` vòng), `verify_password(...)` dùng `hmac.compare_digest`.
   - `issue_token(player_id, username)` & `verify_token(token)` dùng `HMAC-SHA256` có hạn `30 ngày`.
   - Router FastAPI `/api/auth`:
     - `POST /api/auth/register` (validate `username` 3–24 ký tự `[a-zA-Z0-9_.]`, `password` >= 4 ký tự, trả HTTP `409` nếu trùng username; tự sinh `player_id = "acc_" + hex8`, tạo hàng tương ứng trong `players`).
     - `POST /api/auth/login` (xác thực mật khẩu, trả HTTP `401` nếu sai, trả kèm `saveData`, `tutorialStatus`, `tutorialFlags`).
     - `GET /api/auth/me` (xác thực Bearer Token cho Auto-Login).
     - `POST /api/auth/tutorial` (cập nhật `tutorialStatus` và `tutorialFlags` lên DB).
3. **Sửa `Backend/app/main.py`:**
   - Gắn `app.include_router(auth_router)` (không ảnh hưởng các route `/api/player`, `/api/rooms`, `/ws/*` hiện có).

### B. Unity Client — Thư mục độc lập `Assets/GundamLobby/Onboarding/Runtime/`
1. **`AuthSession.cs`** (`static`):
   - Giữ trạng thái phiên hiện tại (`PlayerId`, `Username`, `CommanderName`, `Token`, `IsAuthenticated`, `IsGuest`, `IsOfflineAccount`).
   - Lưu/đọc session nhớ đăng nhập (bỏ qua ghi `PlayerPrefs` nếu `CloudSyncClient.IsSecondaryInstance == true`).
   - Quản lý Local Fallback Vault tại `Application.persistentDataPath/gundam_accounts.json` (hash SHA-256 + salt cục bộ cho chế độ Offline).
   - Sự kiện `Authenticated`, `LoggedOut`.
2. **`AuthOverlayUi.cs`** (`MonoBehaviour`, Canvas `sortingOrder = 420`):
   - Tự bootstrap khi `HomeLobby.unity` tải (chỉ hiện nếu chưa `IsAuthenticated`).
   - Giao diện Sci-Fi Mecha 2 cột sắc nét (trái: giới thiệu dự án + trạng thái Cloud Live/Offline; phải: 2 Tab **`ĐĂNG NHẬP`** / **`ĐĂNG KÝ`** + các `TMP_InputField` hỗ trợ `Tab` chuyển ô, `Enter` gửi form, ẩn mật khẩu dạng `*`, báo lỗi tiếng Việt rõ ràng).
   - Nút phụ **`CHƠI KHÁCH (OFFLINE)`** và (khi `IsSecondaryInstance`) nút **`QUICK TEST PILOT (MULTI-WINDOW)`**.
   - Ngay sau khi đăng ký tài khoản mới thành công, chuyển sang thẻ **Chọn Trải Nghiệm**:
     - **`TÔI LÀ NGƯỜI CHƠI MỚI · HƯỚNG DẪN CHI TIẾT`**
     - **`BỎ QUA HƯỚNG DẪN · VÀO CHƠI NGAY`**
3. **`TutorialCatalog.cs`** (`static` dữ liệu tiếng Việt chuẩn xác theo game thật):
   - Từ điển mô tả chi tiết cho:
     - **6 nút Sảnh chính:** `BATTLE`, `SHOP`, `LABORATORY / WEAPONRY`, `STRIKER`, `INVENTORY`, `SETTINGS`.
     - **6 Map 3D trên Hologram (`01–06`):** Tên map, bối cảnh, **loại quái / Boss cụ thể**, cấp độ AI, phần thưởng.
     - **4 Chế độ Battle (`01–04`):** `01 Orbital Frontier`, `02 Training`, `03 Challenge` (nhấn mạnh Boss cuối Map 6 + Audition Warehouse), `04 Online PvP Arena (4P)`.
4. **`TutorialSpotlightUi.cs`** (`MonoBehaviour`, Canvas `sortingOrder = 360`):
   - **4-Quad Hole Mask ép buộc nhấn đúng nút (Strict Forced-Click Lock):**
     - 4 tấm phủ tối (`alpha = 0.76`, `raycastTarget = true`) bao kín toàn màn hình, chỉ khoét đúng 1 lỗ trống vật lý khít với `RectTransform` nút mục tiêu thật (cập nhật mỗi frame trong `LateUpdate()`) → **làm mờ & khóa cứng toàn bộ các nút khác**, người chơi **bắt buộc phải bấm đúng nút đang phát sáng** (chỉ duy nhất nút `BỎ QUA HƯỚNG DẪN` nằm trên lớp trên cùng `sortingOrder = 361` luôn bấm được để thoát nếu muốn).
     - **Phản hồi khi cố bấm vào nút khác đang bị làm mờ (`Blocked-Click Feedback Note`):** Gắn `Button`/`IPointerClickHandler` lên cả 4 tấm che mờ — nếu người chơi bấm ra ngoài nút đang sáng, lập tức nháy khung mục tiêu (`scale 1.12×` + rung mũi tên) và hiện dòng **Note nhắc nhanh màu vàng/đỏ** (*"Hãy nhấn vào nút đang phát sáng để tiếp tục!"*).
     - Khóa cả phím tắt không liên quan ở các bước bắt buộc (VD trong trận thử: bước 1 chỉ cho dùng `[1]`, bước 2 chỉ cho `[Q]/[E]`, bước 4 chỉ cho `[4]`).
   - **Hiệu ứng Nút Mục Tiêu Phát Sáng Nhấp Nháy Đa Tầng (AAA Pulsing Glow — toàn bộ `raycastTarget = false` để không cản click thật):**
     1. **Viền Neon Thở (`Breathing Neon Frame`):** Khung `LobbyShape` ôm sát nút mục tiêu (padding `+4px`), đổi màu mượt theo sóng sin **Cyan rực (`#28E6FF`) ↔ Vàng kim (`#FFD64A`)** (`ω = 4.2 rad/s` theo `Time.unscaledTime`), độ dày viền dao động `2.0px → 3.4px`, phóng nhẹ `1.00× → 1.035×`.
     2. **2 Vòng Sóng Hào Quang Lan Tỏa (`Expanding Pulse Ripple Rings`):** Hai khung hào quang lệch pha `0.5` chu kỳ liên tục nở ra từ biên nút thêm `+18px` và mờ dần (`alpha 0.72 → 0.0`) tạo nhịp đập radar thu hút mắt ngay lập tức.
     3. **4 Góc Khóa Mục Tiêu Mecha (`Corner Brackets`) + Vệt Sáng Quét Ngang (`Sheen Sweep`):** 4 góc chữ L vàng kim (`LobbyShape.Geometry.Corners`) nhấp nhô ôm 4 góc nút (`+6px ↔ +12px`) + vệt sáng mờ (`alpha 0.22`) lướt chéo ngang nút mỗi `1,8s` + mũi tên động nhấp nhô chỉ thẳng vào tâm nút.
     4. **Tăng sáng khi bấm nhầm vùng mờ:** Nháy sáng vàng rực `1.12×` trong `0.35s` ở cả 3 lớp hào quang + rung mũi tên + hiện dòng Note nhắc nhanh.
   - **Hộp Thông báo Note hướng dẫn (`Operator Note Card`):** Tự tính vị trí thông minh né biên màn hình & không che nút mục tiêu, gồm đủ 4 thành phần:
     1. Header bước (`BƯỚC 03 / 10  ·  HƯỚNG DẪN TÂN THỦ`) + huy hiệu **`[NOTE]`**.
     2. Tiêu đề nút/khu vực (VD: `CỬA HÀNG TRANG BỊ (SHOP)`, `MAP 01 · CITY STREET`).
     3. Nội dung Note mô tả chi tiết (*Công dụng của nút/nơi này*, và *Đấu với loại quái/Boss gì* nếu là Map/Mode).
     4. Dòng **Lệnh hành động bắt buộc tô vàng kim** (VD: `👉 Nhấn vào nút [BUY] đang phát sáng để mua thử trang bị`). Phân biệt rạch ròi 2 loại bước:
        - **Bước Hành động bắt buộc (`ForcedAction`):** KHÔNG hiện nút `TIẾP TỤC` — chỉ qua bước tiếp theo khi người chơi **bấm thật vào đúng nút đang sáng**.
        - **Bước Đọc thông tin (`InfoNote`):** Hiện nút `ĐÃ HIỂU / TIẾP TỤC >` để đọc xong rồi đi tiếp.
   - **Bảng theo dõi 3 Nhiệm vụ Tân Thủ (`Quest Tracker`)** nhỏ gọn góc trên phải (tự ẩn khi đang mở Modal hoặc sau khi `Completed`/`Skipped`):
     - `[ ] 1. Chơi thử 1 trận chiến (City Street)` + nút nhanh `ĐI NGAY`
     - `[ ] 2. Mua thử 1 trang bị trong Shop` + nút nhanh `MỞ SHOP`
     - `[ ] 3. Gán thử trang bị lên Gundam` + nút nhanh `MỞ GÁN ĐỒ`
5. **`TutorialDirector.cs`** (`MonoBehaviour`, `DontDestroyOnLoad` hoặc tự gắn theo `HomeLobby`):
   - Lắng nghe sự kiện từ `HomeLobbyDashboard`, `BattleController`, `ShopController`, `WeaponryLoadout`, `StoryArenaHost`.
   - Điều phối:
     - **Explain-on-Tap:** Lần đầu ấn vào nút/Map Pin/Mode khi đang ở trạng thái `Active` → bật thẻ mô tả tương ứng (ghi nhớ vào `tutorialFlags` để không lặp lại gây phiền, vẫn có nút `?` nhỏ nếu muốn xem lại).
     - **Luồng Nhiệm vụ 1 (Chơi thử 1 Map):** Gọi `LobbyStoryFlow.DeployQuickSortie(0)` với `SortieSession.IsTutorialTrial = true` (Map 01 City Street).
     - **Luồng Nhiệm vụ 2 (Shop Trial):** Khi `ShopController.Opened` và `!HasDoneShopTrial`: đảm bảo đủ Credits → spotlight chọn món đầu tiên → spotlight nút `BUY` → lắng nghe `ShopController.ItemPurchased` → hoàn thành Nhiệm vụ 2 + hiện nút nhảy nhanh sang `WEAPONRY`.
     - **Luồng Nhiệm vụ 3 (Weaponry Equip Trial):** Khi `WeaponryLoadout.Opened` và `!HasDoneEquipTrial`: đảm bảo có sẵn module hợp lệ trong kho → spotlight chọn bộ phận `RightArm` → spotlight chọn module ở `optionButtons[0]` & chỉ vào bảng `NOW > PREVIEW` → spotlight nút `EQUIP PART` → lắng nghe `WeaponryLoadout.PartEquipped` → hoàn thành Nhiệm vụ 3.
     - Tự phát hiện khi đủ `3/3` nhiệm vụ → tặng quà hoàn thành, đặt `tutorialStatus = Completed`, lưu Cloud & tắt toàn bộ overlay.
6. **`BattleTutorialCoach.cs`** (`MonoBehaviour`, tự gắn trong `StoryArenaHost` khi `SortieSession.IsTutorialTrial == true`):
   - Chạy 4 bước hướng dẫn sống ngay trên `StoryBattleHud`:
     - Bước 1: Chọn mục tiêu & đánh thường `[1]` (giải thích Burst +1).
     - Bước 2: Khi địch tấn công (`battle.Incoming`) → giảm nhẹ tốc độ `Time.timeScale = 0.55f`, hiện hướng dẫn bấm **`[Q] PARRY`** hoặc **`[E] DODGE`** đúng vùng sáng → khôi phục `1.0f` ngay khi bấm xong.
     - Bước 3: Dùng kỹ năng `[2]` hoặc `[3]` phá giáp (`Armor Break`).
     - Bước 4: Tự nạp đủ `5/5 BURST` → hướng dẫn bấm **`[4] FULL BURST`** tung chiêu cuối kết liễu → hiện màn hình chiến thắng Tân Thủ, cộng thưởng, đánh dấu `doneBattleTrial = true` và đưa về Sảnh Hangar.

### C. Điểm móc tối thiểu vào mã nguồn hiện có
1. **`PlayerProgress.cs` & `PlayerProgress.Items.cs`:**
   - Thêm vào `SaveData`: `public int tutorialStatus;` (`0=Pending, 1=Active, 2=Completed, 3=Skipped`), `public List<string> tutorialFlags = new();`.
   - Thêm `SortieSession.IsTutorialTrial` (tự reset khi rời trận).
   - Chuyển `SaveKey` theo tài khoản: `ActiveSaveKey => "Gundam.Progression.v1." + CloudSyncClient.PlayerId` + hàm `SwitchAccount(string playerId, string commanderName, string cloudJson)` nạp sạch tiến trình của tài khoản mới.
2. **`CloudSyncClient.cs`:**
   - Thêm `SetAuthenticatedIdentity(string playerId, string token)` để cập nhật `sessionPlayerId`, lưu Bearer Token và khởi chạy lại đồng bộ Cloud + WebSocket đúng tài khoản vừa đăng nhập.
3. **`LobbyServices.cs`:**
   - Cập nhật `BlocksInput` để bao gồm `AuthOverlayUi.IsBlocking || TutorialSpotlightUi.IsModalBlocking`.
   - Thêm nút **`ĐĂNG XUẤT (LOG OUT)`** trong panel `COMMANDER PROFILE` / `SETTINGS` và nút **`XEM LẠI HƯỚNG DẪN TÂN THỦ`** trong `SETTINGS`.
4. **`BattleController.cs`, `ShopController.cs`, `WeaponryLoadout.cs`, `StoryArenaHost.cs`:**
   - Chỉ thêm các `public static event Action<...>` gọn nhẹ (`BattleOpened`, `MapPinClicked`, `ModeClicked`, `ShopOpened`, `ShopItemSelected`, `ShopItemPurchased`, `WeaponryOpened`, `WeaponryPartSelected`, `WeaponryOptionSelected`, `WeaponryPartEquipped`).
   - Trong `StoryArenaHost.cs`: khi `SortieSession.IsTutorialTrial == true`, sinh `1` quái `RX-78-2` tập sự (`HP × 0.55`, `ATK × 0.45`, AI `Lv.1`), đặt `package.player.MinimumHealthForTest = 1` và gắn `BattleTutorialCoach`.

---

## 4. QUY TRÌNH KIỂM THỬ & TIÊU CHÍ NGHIỆM THU BẮT BUỘC (DEFINITION OF DONE)

Sau khi lập trình xong, phải tự kiểm định và báo cáo bằng chứng thực tế cho đủ 8 tiêu chí sau:

1. **Biên dịch sạch:** `dotnet build Assembly-CSharp.csproj` = **0 Error**; Unity Console = **0 Error**; Python syntax check `python -m py_compile Backend/app/db.py Backend/app/auth.py Backend/app/main.py` = **0 Error**.
2. **Test luồng Đăng ký & Đăng nhập (Cloud + Offline Fallback):**
   - Đăng ký tài khoản mới `test_new_01` → tạo thành công, không cho đăng ký trùng username (`409`), đăng nhập sai mật khẩu báo lỗi rõ (`401`), đăng xuất rồi đăng nhập lại giữ nguyên 100% Credits/Gundam/trạng thái Tutorial.
   - Đổi giữa tài khoản A và tài khoản B trên cùng 1 máy → dữ liệu hoàn toàn độc lập, không bị ghi đè lẫn nhau.
3. **Test nhánh "Bỏ qua hướng dẫn":**
   - Tạo tài khoản `test_skip_01` → chọn **`BỎ QUA HƯỚNG DẪN`** → không hiện bất kỳ spotlight, tooltip hay tracker nào khi bấm `BATTLE`, `SHOP`, `WEAPONRY`, `STRIKER`; đăng xuất rồi đăng nhập lại vẫn không hiện hướng dẫn.
4. **Test nhánh "Người chơi mới" — Mô tả nút & Map/Quái:**
   - Tạo tài khoản `test_guide_01` → chọn **`TÔI LÀ NGƯỜI CHƠI MỚI`** → bấm từng nút Sảnh và từng Map Pin `01–06` trong `BATTLE` → thẻ mô tả hiện sắc nét, đúng chức năng và đúng loại quái/Boss từng map, không tràn viền `1920×1080` và `1280×720`.
5. **Test Thực hành 1 — Chơi thử 1 Map:**
   - Vào trận thử `City Street` → đủ 4 bước (Đánh thường → Parry/Dodge có slow-mo → Phá giáp → Full Burst) → thắng trận nhận thưởng, quay về `HomeLobby` tích xanh nhiệm vụ 1.
6. **Test Thực hành 2 — Mua thử trang bị trong `SHOP`:**
   - Bấm vào `SHOP` → tự kích hoạt hướng dẫn → spotlight chọn món → bấm `BUY` mua thật thành công → tích xanh nhiệm vụ 2.
7. **Test Thực hành 3 — Gán thử trang bị trong `WEAPONRY`:**
   - Bấm vào nơi gán trang bị trên Gundam → spotlight chọn bộ phận → chọn trang bị tương thích thấy `NOW > PREVIEW` → bấm `EQUIP PART` → trang bị gắn thật lên Gundam 3D, tích xanh nhiệm vụ 3 và hoàn tất 3/3 Tutorial!
8. **Test chống Soft-Lock & Edge Cases thực địa:**
   - Đang mở Spotlight trong `SHOP` hoặc `WEAPONRY` rồi bấm `Esc` đóng panel → overlay tối tự tắt ngay, không bị kẹt màn hình.
   - Đánh xong trận thử quay về `HomeLobby` → **KHÔNG hiện lại màn hình Đăng nhập**, tự động tích xanh nhiệm vụ 1.
   - Khi server Render trả `404` cho `/api/auth/*` (chưa redeploy) hoặc tắt mạng → đăng ký/đăng nhập vẫn hoạt động mượt qua Local Vault.
   - Toàn bộ chữ hướng dẫn tiếng Việt hiển thị đúng dấu bằng `Lobby Vietnamese SDF`, **0 ô vuông lỗi font**.
   - Mở `Online PvP Arena (4P)` tạo/tham gia phòng vẫn chạy bình thường; 6 Map 3D, 3 Gundam (`Unicorn`, `StrikeRouge`, `Extreme`) và Boss Map 6 Audition không phát sinh lỗi hồi quy.
```
