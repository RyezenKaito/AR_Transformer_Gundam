# PHÂN TÍCH HỆ THỐNG & MASTER PROMPT CẤP CAO — MAP 6 FINAL BOSS, DEEP LEARNING BOT PROGRESSION & FACTORY AUDITION DOMAIN

> **Loại tài liệu:** Phân tích kỹ thuật thực địa + Master Prompt cấp cao sẵn sàng thực thi cho Unity `6000.5.8f1` (URP `17.5.0`, `com.unity.ai.inference 2.6.1`).
> **Dự án áp dụng:** `D:\AR_Transformer_Gundam`
> **Lưu ý:** Tài liệu này là **bản phân tích & đặc tả kiến trúc trước khi lập trình** (chưa sửa scene hay gameplay khi chỉ lưu tài liệu). Các tên class/scene mới trong thư mục `Assets/BossDomain/` là thiết kế cần triển khai.

--- 

# PHẦN A: PHÂN TÍCH KỸ THUẬT & TÌM HIỂU THỰC ĐỊA TRƯỚC KHI TẠO PROMPT

## 1. Kiểm toán hiện trạng Codebase & Deep Bot AI trong dự án

Qua rà soát trực tiếp mã nguồn và tài nguyên hiện có tại `D:\AR_Transformer_Gundam`:

1. **Hệ thống Deep Learning Bot AI đã hoàn thiện & chạy live trên Unity Sentis 2.6.1:**
   - Mô hình chính: `Assets/TurnBasedBattle/AI/Resources/GundamBotPolicy.onnx` (`247,6 KB`, kiến trúc **Difficulty-Conditioned PPO + Unrolled 6-step GRU**, sai số `1,91e-06`).
   - Mô hình mở rộng: `Assets/TurnBasedBattle/AI/Resources/GundamAlphaZeroNet.onnx` (`310,3 KB`, **Expectimax-AlphaZero MCTS**).
   - Cầu nối vào chế độ Story 6 map: `Assets/TurnBasedBattle/AI/Scripts/Runtime/StoryBotAiBridge.cs` đang gắn trực tiếp delegate `EnemyBrain.DecisionOverride` để điều khiển hành vi AI theo `levelGlobal ∈ [1..30]` (giảm nhiệt độ Boltzmann $\tau(L): 2{,}00 \to 0{,}15$, mở dần cổng đọc vị người chơi $\alpha(L): 0{,}00 \to 1{,}00$).
2. **Hệ thống 6 Map × 5 Level (= 30 Level) hiện tại (`Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryArenaHost.cs`):**
   - Đã có đủ 6 map 3D:
     1. `StreetCity_Battle.unity` (`LV 1–5`)
     2. `Warehouse_Battle.unity` (`LV 6–10`)
     3. `Desert_Battle.unity` (`LV 11–15`)
     4. `SunkenHarbor_Battle.unity` (`LV 16–20`)
     5. `Volcano_Battle.unity` (`LV 21–25`)
     6. `OrbitalFrontier_Battle.unity` (`LV 26–30`)
   - **Điểm cần nâng cấp theo yêu cầu mới:** Hiện tại màn cuối `6-5 FINAL BOSS` (`Global Level 30`) vẫn đang gọi `ComputeEnemyCount(5, 4) => 3` (sinh 3 con RX-78-2 thường, chỉ gắn chữ `[BOSS]` vào con số 1). Cần chuyển riêng **màn Boss cuối Map 6 (`6-5`) thành ĐÚNG 1 CON BOSS KHỔNG LỒ DUY NHẤT (`enemyCount = 1`)**, mạnh vượt trội so với toàn bộ bot nhỏ ở Map 1–5 và màn 6-1..6-4, sử dụng mô hình Deep AI ở đỉnh cấp độ (`Level 30`, $\tau = 0{,}15, \alpha = 1{,}00$).
3. **Điểm móc chính xác cho sự kiện "Khi còn nửa máu tới lượt Boss → Kéo vào Không gian riêng":**
   - Trong `RougeBattleDemo.cs`: vòng lặp `AdvanceTurns()` (dòng 421) gọi `PlayEnemySkill(EnemyBrain brain)` (dòng 464).
   - Trong `UnicornCombatDemo.cs`: hàm `Advance()` (dòng 554) gọi `enemyBrain.Begin(player)` (dòng 568).
   - `CharacterBattlePackage.cs` đã có sẵn `SetPaused(bool paused)` cho cả **Strike Rouge** lẫn **Unicorn**; `DemoFighter.cs` đã có `Health`, `maxHealth`, `TakeDamage(int)` và `ReceivePreciseCombatHit(float hpDamage, float armorDamage, float defenseMultiplier, int healthFloor)`.
   - ⇒ Chỉ cần bổ sung 1 điểm móc sạch (`Func<DemoFighter, bool> BeforeEnemyTurnIntercept`) ở cả `RougeBattleDemo` và `UnicornCombatDemo` là có thể **chặn đúng lượt Boss khi `HP <= 50%`**, tạm dừng chiến đấu theo lượt mà **không phá vỡ bất kỳ trận thường nào**.

---

## 2. Kiểm toán Tài nguyên "Không gian Nhà máy" & Bẫy kỹ thuật cần tránh

Qua kiểm tra thực tế thư mục `Assets/TirgamesAssets/Factory/`:
- Dự án đã có sẵn bộ tài sản nhà máy công nghiệp hoàn chỉnh với 2 scene chính:
  - `Assets/TirgamesAssets/Factory/Scenes/FactoryNight.unity` (`19` nhóm đối tượng modular: `Factory1Modular`, `Factory2`, `Crane`, `Gates`, `LampCeiling01Night`, `FanBig01Motor01Animated`... — **rất hợp làm không gian lãnh địa riêng huyền bí, tối nền để làm nổi đèn sân khấu Audition & hiệu ứng neon!**).
  - `Assets/TirgamesAssets/Factory/Scenes/FactoryDay.unity`.
- **CẢNH BÁO KỸ THUẬT QUAN TRỌNG #1 — Bẫy Pink Shader (URP):**
  - Kiểm toán 41 tệp `.mat` trong `Assets/TirgamesAssets/Factory/` cho thấy **41/41 material đang dùng Built-in Render Pipeline** (`38x Standard`, `2x Skybox/6 Sided`, `1x Legacy`).
  - Vì dự án chạy **Unity 6000.5.8f1 + URP 17.5.0**, nếu nạp thẳng `FactoryNight.unity` thì **toàn bộ nhà máy sẽ bị hồng (magenta)**!
  - **Giải pháp bắt buộc:** Tạo scene chuyên biệt `Assets/BossDomain/Scenes/FactoryAuditionDomain.unity` (sao chép bố cục từ `FactoryNight.unity`) và tạo bản sao material chuyển sang `Universal Render Pipeline/Lit` lưu trong `Assets/BossDomain/Materials/` (giữ nguyên toàn bộ `_MainTex → _BaseMap`, `_BumpMap`, `_MetallicGlossMap`, `_EmissionMap`; **không phá hủy asset gốc của bên thứ ba**).
- **CẢNH BÁO KỸ THUẬT QUAN TRỌNG #2 — Bảo toàn trạng thái trận đấu khi chuyển map:**
  - Nếu dùng `LoadSceneMode.Single` chuyển từ `OrbitalFrontier_Battle.unity` sang nhà máy, toàn bộ `StoryArenaHost`, máu/giáp/Burst của người chơi, máu của Boss và `StoryBotAiBridge` (ONNX Worker) sẽ bị hủy.
  - **Giải pháp kiến trúc chuẩn:** Nạp `FactoryAuditionDomain.unity` ở chế độ **`LoadSceneMode.Additive`** (đặt toàn bộ không gian nhà máy dưới một root offset tách biệt, ví dụ `Vector3(0f, -200f, 0f)` hoặc bật/tắt root hiển thị giữa `OrbitalFrontier` và `FactoryAuditionDomain`), tạm di chuyển vị trí (và lưu Transform gốc) của Player Gundam + Boss sang sàn đấu Nhà máy có đèn spotlight, chạy minigame Audition 15 giây, xử lý sát thương `-50%`, rồi chuyển cảnh ngược về `OrbitalFrontier_Battle.unity` với **100% state & ONNX Worker còn nguyên vẹn**.
- **CẢNH BÁO KỸ THUẬT QUAN TRỌNG #3 — Tài nguyên Âm thanh:**
  - Dự án hiện chưa có sẵn tệp nhạc nền `.wav/.mp3/.ogg` trong `Assets/`.
  - **Giải pháp bắt buộc:** Xây dựng bộ tổng hợp âm thanh nhịp điệu điện tử **Procedural PCM `AudioClip` (`AuditionBeatSynth.cs`)** ngay trong C# (tạo loop synth điện tử đúng chuẩn `124 BPM`, trống kick/snare/hi-hat đánh rõ phách 1-2-3-**4**, âm click khi gõ phím mũi tên, hợp âm `PERFECT!`, còi lỗi `MISS!`, và hiệu ứng Bass Drop khi mở Lãnh Địa) — đồng thời vẫn có slot `AudioClip` tùy chọn trong Inspector nếu sau này người dùng muốn thay bằng nhạc MP3 riêng.

---

## 3. Tìm hiểu & Chuẩn hóa Cơ chế Game Audition Online cho Boss Domain 15 Giây

Đặc trưng cốt lõi làm nên thương hiệu của **Audition Online** (khác với Guitar Hero hay Osu! rơi nốt) gồm 4 trụ cột phải tái hiện đúng:

1. **Thanh chuỗi mũi tên theo từng ô nhịp (Arrow Sequence Bar):**
   - Mỗi ô nhịp (1 measure = 4 phách tại `124 BPM` ≈ **`1,935 giây`**) hiện ra 1 hàng gồm $N$ mũi tên 4 hướng (**`↑ ↓ ← →`**, hỗ trợ song song **`W A S D`** để người chơi PC thuận tay).
   - Người chơi phải bấm đúng tuần tự từ trái sang phải **trước khi chấm nhịp chạm vùng Space**.
   - **Tăng nhịp kịch tính trong 15 giây (khoảng 7 ô nhịp liên tiếp):**
     - Nhịp 1–2: **4 mũi tên** (làm quen nhịp).
     - Nhịp 3–4: **5 mũi tên**.
     - Nhịp 5–6: **6 mũi tên**.
     - Nhịp 7 (Cao trào cuối): **6 mũi tên + 1–2 mũi tên đỏ Reverse (Chance Arrow)** chuẩn Audition *(gặp mũi tên đỏ → bấm hướng ngược lại!)* — có thể bật/tắt bằng flag `enableChanceArrows` trong config để dễ cân chỉnh khi demo.
   - Khi bấm đúng từng mũi tên: ô mũi tên sáng xanh cyan/vàng + nảy scale nhẹ (`1.18×`) + tiếng click nhịp.
   - Khi bấm **sai mũi tên** giữa chuỗi: toàn bộ hàng rung lắc đỏ (`shake`), **cộng +1 lỗi (`mistakes++`)**, và reset con trỏ chuỗi (hoặc chuyển sang nhịp mới nếu đã trễ phách) để người chơi cảm nhận rõ áp lực.
2. **Thanh nhịp điệu & Chấm tròn phát sáng (Beat Bar + Moving Beat Ball + Sweet Spot):**
   - Nằm ngay phía dưới hàng mũi tên, dài ngang màn hình, có một **vùng sáng nhịp 4 (Sweet Spot / Beat Zone)** nằm ở khoảng **`76% – 86%`** chiều dài thanh (nhấp nháy theo đúng BPM bài nhạc!).
   - Một **Chấm tròn ánh sáng (Beat Ball)** trượt mượt từ `0% → 100%` đúng đồng bộ thời gian thực theo từng ô nhịp (`AudioSettings.dspTime` hoặc `unscaledDeltaTime`).
3. **Thao tác chốt nhịp bằng phím `SPACE` (Two-Stage Input chuẩn Audition):**
   - Sau khi gõ đủ hết dãy mũi tên của ô nhịp hiện tại, người chơi phải **căn đúng lúc Beat Ball đi vào giữa vùng sáng Sweet Spot rồi bấm `SPACE`**!
   - **5 mức đánh giá chuẩn Audition** (hiện pop-up chữ nổi cỡ lớn + combo + Gundam/Boss nhảy/phản đòn theo nhịp):
     - **`PERFECT!`** (sai lệch $\le 0{,}065\text{s}$): Chữ vàng kim rực rỡ, x2 combo, Gundam tung tia năng lượng áp đảo Boss!
     - **`GREAT`** ($\le 0{,}120\text{s}$): Chữ xanh cyan, giữ combo, Gundam giữ thế chủ động.
     - **`COOL`** ($\le 0{,}175\text{s}$): Chữ xanh lục, đạt yêu cầu qua nhịp.
     - **`BAD`** ($\le 0{,}230\text{s}$): Chữ cam, mất combo *(không cộng lỗi hoặc tùy chọn)*.
     - **`MISS!`** (quá vùng `> 0,230s`, chưa gõ xong mũi tên khi hết thanh nhịp, hoặc bấm `SPACE` khi chưa xong chuỗi): Chữ đỏ vỡ nứt + màn hình chớp đỏ + **cộng `+1` lỗi (`mistakes++`)**!
4. **Phân tích toán học điều kiện Thắng / Thua & Trừ 50% Máu (Cực kỳ quan trọng):**
   - **Bộ đếm thời gian:** Đếm ngược **`15,0s → 0,0s`**.
   - **Ngưỡng lỗi:** `"trong 15s nếu bạn sai quá 3 lần"` ⇒ **`mistakes > 3` (tức sai đến lần thứ 4: `mistakes >= 4`)** là **THUA NGAY LẬP TỨC** (hiển thị `3 / 3` khe khiên lỗi — mất sạch 3 khiên vẫn sống, vỡ lần thứ 4 là `DOMAIN BREACHED!`).
   - **Xử lý trừ 50% máu (Phân tích 2 chế độ để không bị bug cân bằng):**
     - **Khi Player THUA (`mistakes > 3`):** Boss tung đòn kết liễu Lãnh Địa → **Player mất 50% máu**.
       - Nếu tính theo **50% Max HP** (`-0.50 × player.maxHealth`): khi Player đang còn `< 50% HP` sẽ chết ngay lập tức; nếu kẹp sàn `healthFloor = 1` thì Player còn đúng `1 HP` cực kịch tính.
       - Nếu tính theo **50% Current HP** (`-0.50 × player.Health`): Player luôn bị chặt đôi đúng một nửa cây máu hiện tại mà không bao giờ chết đột ngột vô lý.
     - **Khi Player THẮNG (hết `15,0s` với `mistakes <= 3` và hoàn thành tối thiểu `>= 3` nhịp không MISS):** Gundam phản công Synchronized Overdrive → **Boss mất 50% máu**!
       - **Chú ý đặc biệt:** Vì Boss kích hoạt Lãnh Địa lúc máu Boss đang ở **`<= 50% MaxHP`**, nếu trừ `50% MaxHP` thì Boss sẽ về ngay **`0 HP` (K.O. kết liễu luôn trong nhà máy — cực đã tay khi demo!)**, còn nếu trừ `50% CurrentHP` thì Boss tụt từ `50% → 25% HP` để đánh tiếp hiệp cuối ngoài không gian!
       - **Quyết định thiết kế trong Prompt:** Cài đặt enum cấu hình `DomainPenaltyMode { PercentOfMaxHp, PercentOfCurrentHp }` trong `BossDomainConfig` (mặc định **`PercentOfCurrentHp`** cho Player & **`PercentOfMaxHp` hoặc `PercentOfCurrentHp`** tùy chọn ngay trên Inspector — khuyến nghị mặc định **`PercentOfCurrentHp` cho cả hai** để sau khi thoát Nhà máy cả 2 bên vẫn quay về `OrbitalFrontier` hoàn tất pha chiến đấu cuối mượt mà, đồng thời cho phép bật 1 nút `InstantExecuteOnWin` nếu muốn thắng Audition là kết liễu Boss luôn!).

---

## 4. Thiết kế Hiệu ứng Chuyển cảnh Làm mờ & Xé Không gian (Cinematic Blur Domain Transition)

Để cú chuyển từ **Vũ trụ (`OrbitalFrontier_Battle`) → Không gian Nhà máy (`FactoryAuditionDomain`) → Vũ trụ** đẹp đạt chuẩn game AAA trên **URP 17.5.0**:
- Sử dụng kết hợp **2 lớp đồng bộ** (đều chạy mượt 60 FPS không cần render texture nặng):
  1. **URP Post-Processing Volume động (`BossDomainTransitionVolume`, `priority = 100`):**
     - `DepthOfField` (`Gaussian` mode): đẩy `gaussianStart/End` & `gaussianMaxRadius` từ `0 → 1.5` tạo hiệu ứng **làm mờ nhòe toàn khung hình (Gaussian Blur)** cực mịn.
     - `ChromaticAberration`: tách kênh RGB (`0 → 0.85`) tạo cảm giác đứt gãy không-thời gian.
     - `LensDistortion`: hút xoáy không gian (`0 → -0.58` lúc vào, rồi bật ngược `+0.35 → 0` lúc mở ra nhà máy).
     - `Bloom` + `ColorAdjustments` (`postExposure` + `saturation`): lóe sáng cyan/crimson ở điểm đỉnh chuyển map.
  2. **Lớp Shader UI toàn màn hình (`BossDomainWarpOverlay.shader` — URP Unlit UI):**
     - Vòng sóng xung kích đồng tâm (Radial Energy Ripple) + đường quét kỹ thuật số (Scanline / Cyber Glitch) + khung chữ cảnh báo điện ảnh:
       - Pha 1 (`0.0s – 0.55s`): Camera zoom nhẹ vào mặt Boss + Boss gầm kích hoạt + banner **`WARNING // DOMAIN EXPANSION: FACTORY OVERRIDE`**.
       - Pha 2 (`0.55s – 1.15s`): Gaussian Blur + Lens Distortion + Chromatic Aberration tăng cực đại + vòng sáng khép/mở → **Hoán đổi không gian sang `FactoryAuditionDomain` tại đúng đỉnh mờ/lóe sáng** (`0` giật khung hình!).
       - Pha 3 (`1.15s – 1.75s`): Độ mờ tan dần (Focus Pull rõ nét) hé lộ **Nhà máy tối rực ánh đèn sân khấu neon, sàn chiếu hologram, Boss khổng lồ đứng đối diện Gundam**, đồng hồ `3 - 2 - 1 - DANCE!` bắt đầu đếm `15,0s`!

---

# PHẦN B: MASTER PROMPT CẤP CAO (SAO CHÉP ĐỂ TRIỂN KHAI TRỰC TIẾP)

> *Bạn có thể sao chép toàn bộ khối bên dưới gửi cho AI lập trình (hoặc yêu cầu mình thực thi ngay bước tiếp theo).*

```markdown
# MASTER PROMPT — TRIỂN KHAI HỆ THỐNG MAP 6 FINAL BOSS (DEEP BOT AI LV.30), CHUYỂN CẢNH BLUR ĐẸP & KHÔNG GIAN NHÀ MÁY AUDITION 15 GIÂY

## 1. Vai trò, Phạm vi & Ràng buộc tuyệt đối
Bạn là **Senior Unity Gameplay Engineer, Technical Artist (URP), Audio Programmer & UI/UX Motion Designer** làm việc trực tiếp trên dự án Unity **`D:\AR_Transformer_Gundam`** (**Unity `6000.5.8f1`**, **URP `17.5.0`**, **`com.unity.ai.inference 2.6.1`**).

**Nguyên tắc bắt buộc trước khi sửa mã:**
1. Đọc mã thực tế của các tệp hiện hữu trước khi chỉnh sửa:
   - `Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryArenaHost.cs`
   - `Assets/TurnBasedBattle/AI/Scripts/Runtime/StoryBotAiBridge.cs`
   - `Assets/GundamLobby/ARCombat/Game/Features/Characters/StrikeRouge/Runtime/RougeBattleDemo.cs`
   - `Assets/GundamLobby/ARCombat/Game/Features/Characters/Unicorn/Runtime/UnicornCombatDemo.cs`
   - `Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/CharacterBattlePackage.cs`
   - `Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/DemoFighter.cs`
   - `Assets/GundamLobby/ARCombat/Game/Features/Combat/Enemies/EnemyBrain.cs`
   - `Assets/TirgamesAssets/Factory/Scenes/FactoryNight.unity`
2. **Không phá vỡ hệ thống cũ:** Giữ nguyên toàn bộ 15 Build Scenes đang có, giữ nguyên 6 Map Battle + Floating Orbital Frontier + Training trong `HomeLobby.unity`, giữ nguyên `GundamBotPolicy.onnx` & `GundamAlphaZeroNet.onnx` và bảng `AI HUD [B/F3]`.
3. **Không sửa trực tiếp material gốc bên thứ ba** trong `Assets/TirgamesAssets/Factory/`. Mọi tài nguyên mới (scene nhà máy URP, material chuyển đổi URP, shader chuyển cảnh, script Boss & Audition) phải nằm gọn trong thư mục mô-đun **`Assets/BossDomain/`**.
4. Không tạo shader hồng (magenta), không cài thêm package bên ngoài, không dùng âm thanh có bản quyền bên ngoài (tự tổng hợp beat PCM trong C# kèm slot override tùy chọn).

---

## 2. Phân hệ 1 — Tiến hóa Bot từ Dễ → Khó qua 6 Map & Final Boss Đơn Độc ở Map 6

### 2.1. Đường cong sức mạnh Bot & Deep Learning AI hiện có
- Giữ nguyên nguyên tắc kế thừa mô hình Deep Learning đã huấn luyện (`GundamBotPolicy.onnx` — PPO + Unrolled GRU 6 bước, và `GundamAlphaZeroNet.onnx`) thông qua `StoryBotAiBridge`:
  - **Map 1 (`City Street`, LV 1–5) → Map 5 (`Volcanic Caldera`, LV 21–25) & Map 6 (`6-1` đến `6-4`, LV 26–29):** Bot thường (1 → 2 → 3 con) tăng dần **HP (`hpMult`)**, **Sát thương (`atkMult`)**, **Giáp (`armorMult`)** và **trí tuệ Deep AI** theo `globalLevel` ($\tau(L)$ giảm từ `2.00 → 0.17`, cổng đọc vị $\alpha(L)$ mở từ `0.00 → 1.00`, mở dần từ 2 lên 6 hành động chiến thuật).
- **Màn cuối Map 6 — `6-5 FINAL BOSS` (`OrbitalFrontier_Battle.unity`, `Global Level 30`):**
  - Chỉnh `ComputeEnemyCount(5, 4)` trả về **ĐÚNG `1` CON BOSS DUY NHẤT (`enemyCount = 1`)** — không đi kèm lính nhỏ.
  - **Chỉ số vượt trội hẳn Bot thường:**
    - `HP`: gấp **`4.5× – 5.2×`** bot tiêu chuẩn (mục tiêu thực tế khoảng **`2.400 – 2.800 HP`** sau scale để trận đấu đủ căng thẳng và có rõ pha xuống 50% máu).
    - `Armor`: **`450`** (giáp dày, cần phá giáp chiến thuật).
    - `Damage / ATK`: gấp **`1.55× – 1.70×`** bot thường; tốc độ `Speed = 165`.
    - `Deep Bot AI`: Khóa mặc định ở **`BotPolicyKind.SentisPpoGru` · `Global Level 30`** ($\tau = 0{,}15$, $\alpha = 1{,}00$, đủ 6 kỹ năng chiến thuật, đọc vị thói quen né đòn và chủ động phòng thủ trước Burst/Ultimate).

### 2.2. Ngoại hình & Giao diện Demo con Boss Khổng Lồ (`BossVisualDecorator.cs` + `BossHudBar.cs`)
- Tái sử dụng rig chiến đấu ổn định của RX-78-2 (bảo đảm 100% animation `EnemyBrain` / `EnemyAttackPresentation` chạy mượt không vỡ xương) nhưng nâng cấp thành **Final Boss Khổng Lồ**:
  - **Kích thước:** Scale **`1.58×`** (cao lớn áp đảo rõ rệt so với Gundam người chơi và các bot nhỏ), đặt đúng trung tâm đội hình (`origin + new Vector3(6.8f, 0f, 0f)`).
  - **Vật liệu URP Boss Độc quyền:** Tự tạo bản sao Material URP Lit phủ giáp **Đen Obsidian – Đỏ Crimson – Viền Vàng Gold** có phát sáng Emissive ở mắt/lò phản ứng ngực/ống đẩy vai.
  - **Hiệu ứng Boss Aura:** Vòng năng lượng xoay sau lưng (Boss Overdrive Halo) + hạt tia lửa/plasma đỏ-vàng; khi máu xuống `<= 50%` chuyển sang trạng thái **ENRAGED OVERDRIVE** (tăng cường độ sáng aura).
  - **Thanh Máu Boss Điện ảnh (Top Boss HP Bar):** Hiển thị nổi bật ở cạnh trên màn hình với tên **`FINAL BOSS // RX-78-X OVERLORD [DEEP AI LV.30]`**, thanh HP dài màu đỏ-vàng, thanh Armor và **vạch đánh dấu mốc `50%` ghi rõ `DOMAIN THRESHOLD`** để người chơi thấy rõ thời điểm Lãnh Địa sắp kích hoạt!

---

## 3. Phân hệ 2 — Không gian Nhà máy URP (`FactoryAuditionDomain.unity`)

1. Tạo Editor script tự động (`Assets/BossDomain/Editor/FactoryDomainBuilder.cs` kèm menu `Tools/Gundam Boss/Build Factory Audition Domain`):
   - Đọc kiến trúc không gian từ `Assets/TirgamesAssets/Factory/Scenes/FactoryNight.unity` (nhà máy đêm, khung thép, cần cẩu, cột, tường gạch công nghiệp).
   - **Chuyển đổi sạch toàn bộ Material sang URP (`Universal Render Pipeline/Lit`)** và lưu thành bản sao riêng trong `Assets/BossDomain/Materials/` (giữ nguyên toàn bộ albedo, normal, metallic, emission texture — **xác minh 0 shader hồng**).
   - Đặt toàn bộ kiến trúc nhà máy dưới một root `FactoryDomainRoot` sạch, chọn một khoảng sàn rộng thoáng bên trong nhà xưởng làm **Sàn đấu Audition (`AuditionStageAnchor`)**:
     - Tạo vòng sàn Hologram Neon phát sáng theo nhịp Beat (vòng tròn đồng tâm cyan/crimson + lưới phát sáng đập theo BPM).
     - Bố trí 4 đèn **Spotlight sân khấu** (2 cyan + 2 crimson/amber) rọi xuống vị trí đứng của **Player Gundam** và **Giant Boss** đối mặt nhau cách `6.5m`.
     - Bố trí `DomainCamera` góc thấp điện ảnh (liếc qua vai Gundam nhìn thấy trọn dáng Boss khổng lồ và không gian nhà máy phía sau, lắc nhẹ theo nhịp beat `124 BPM`).
   - Lưu thành `Assets/BossDomain/Scenes/FactoryAuditionDomain.unity` và đăng ký vào `EditorBuildSettings.asset`.
2. **Cơ chế nạp không làm mất trạng thái trận đấu:**
   - Khi Boss kích hoạt Lãnh Địa từ `OrbitalFrontier_Battle.unity`, nạp `FactoryAuditionDomain.unity` bằng **`LoadSceneMode.Additive`** (đặt toàn bộ `FactoryDomainRoot` ở tọa độ tách biệt `Vector3(0f, -200f, 0f)`), ẩn tạm môi trường & camera `OrbitalFrontier`, đưa bản sao/hoặc tạm dời Transform của Player & Boss (có lưu gốc) sang `AuditionStageAnchor` của Nhà máy, chạy xong thì trả nguyên vị trí, bật lại `OrbitalFrontier`, dỡ scene Additive cleanly (`UnloadSceneAsync`) — **giữ nguyên 100% HP, Armor, Burst, TurnOrder và ONNX Worker**.

---

## 4. Phân hệ 3 — Hiệu ứng Chuyển cảnh Làm mờ & Xé Không gian (URP Cinematic Transition)

Xây dựng `Assets/BossDomain/Scripts/Runtime/BossDomainTransitionFX.cs` và shader `Assets/BossDomain/Shaders/BossDomainWarpOverlay.shader`:

1. **Pha mở Lãnh Địa (`PlayEnterDomainTransition`, tổng `1.75s`):**
   - `0.00s – 0.55s` (**Cảnh báo & Tích tụ**): Tạm dừng combat (`package.SetPaused(true)`), ẩn HUD chiến đấu thường, camera đẩy nhẹ vào Boss + rung máy nhẹ, hiện thanh cảnh báo đỏ-cyan điện ảnh **`⚠ BOSS DOMAIN EXPANSION // FACTORY AUDITION PROTOCOL`**, phát âm thanh Bass Drop.
   - `0.55s – 1.15s` (**Làm mờ Blur & Bẻ cong không gian**):
     - Điều khiển URP Global Volume ưu tiên cao (`priority = 100`): tăng mượt **`DepthOfField (Gaussian)`** (làm mờ nhòe mượt toàn màn hình), **`ChromaticAberration` (`0 → 0.85`)**, **`LensDistortion` (`0 → -0.58`)**, **`Bloom` (`+3.5`)**.
     - Phủ lớp Shader toàn màn hình `BossDomainWarpOverlay`: tạo vòng xoáy năng lượng đồng tâm (Radial Blur / Ripples + Cyber Scanlines) + lóe sáng đỉnh ở `t = 1.05s`.
     - **Đúng tại đỉnh mờ/lóe sáng (`t = 1.05s`)**: hoàn tất hoán đổi khung cảnh từ Vũ trụ → Nhà máy (`FactoryAuditionDomain`) để chuyển map tuyệt đối mượt, không bị khựng khung hình.
   - `1.15s – 1.75s` (**Lấy nét Focus Pull vào Nhà máy**): Giảm mượt Gaussian Blur về `0`, Lens Distortion bật ngược `+0.25 → 0`, Chromatic Aberration về `0`, đèn sân khấu Nhà máy bật sáng từng nhịp, hé lộ sàn Audition!
2. **Pha thoát Lãnh Địa (`PlayExitDomainTransition`, tổng `1.20s`):**
   - Sau màn kết liễu thắng/thua trong Nhà máy, chạy ngược hiệu ứng **Glass/Holo Shatter + Gaussian Blur + White-Cyan Flash**, trả về `OrbitalFrontier_Battle.unity`, phục hồi toàn bộ Volume & HUD ban đầu sạch sẽ không để lại bất kỳ hiệu ứng tồn dư nào.

---

## 5. Phân hệ 4 — Minigame Nhịp điệu Chuẩn Game Audition Online (`15 Giây · Tối đa 3 Lỗi`)

Xây dựng `Assets/BossDomain/Scripts/Runtime/AuditionMinigameController.cs` + `AuditionMinigameHud.cs` + `AuditionBeatSynth.cs`:

### 5.1. Âm nhạc & Bộ đếm nhịp (`AuditionBeatSynth.cs`)
- Tự sinh `AudioClip` PCM điện tử chuẩn **`124 BPM`** (1 phách = `0.4839s`, 1 ô nhịp 4 phách = **`1.9355s`**): có kick mạnh phách 1 & 3, snare/clap phách 2 & 4, arpeggio synth Sci-Fi sôi động; kèm các clip SFX tổng hợp riêng cho:
  - `ArrowHit` (tiếng tạch sắc gọn tăng cao độ dần theo từng phím đúng trong chuỗi),
  - `ArrowWrong` (tiếng rè ngắn),
  - `SpacePerfect` (hợp âm sáng rực),
  - `SpaceGreatCool` (âm thanh gọn),
  - `MissBreak` (tiếng vỡ kính/cảnh báo),
  - `DomainBoom` (âm bass trầm khi mở Lãnh Địa).
- Hỗ trợ gán `AudioClip` tùy chỉnh trong Inspector nếu muốn đổi nhạc nền sau này.

### 5.2. Cơ chế Chơi Chuẩn Audition Online
- **Đếm ngược khởi động ngắn (`1.5s`)**: `3 - 2 - 1 - SYNC!` rồi bắt đầu đồng hồ **`15.0s`** (tương đương ~7–8 ô nhịp liên tiếp).
- **Giao diện HUD Audition chuyên nghiệp (Canvas `1920×1080`, phong cách Cyber-Neon):**
  - **Cạnh trên:** Đồng hồ đếm ngược **`15.0s`** cỡ lớn (chuyển đỏ đập theo nhịp khi còn `< 4s`), **3 Khiên/Mạng lỗi (`MISTAKES: 0 / 3`)** hiển thị rõ ràng, chỉ số `COMBO` và `PHRASES CLEARED`.
  - **Nửa dưới màn hình (cụm chính của Audition):**
    - **Hàng Mũi tên (Arrow Sequence Row):** Hiển thị 4 → 5 → 6 mũi tên (`↑ ↓ ← →`), mỗi phím hỗ trợ cả **Phím Mũi tên** lẫn **`W A S D`** (Input System mới `UnityEngine.InputSystem.Keyboard`).
      - Mũi tên chưa gõ: nền tối viền cyan sáng.
      - Mũi tên đã gõ đúng: phát sáng xanh ngọc/vàng kim + hiệu ứng nảy scale.
      - Ở 2 nhịp cuối (khi bật `enableChanceArrows`): xuất hiện 1–2 **mũi tên đỏ Chance** có viền đỏ phát sáng — bấm **hướng ngược lại** đúng chất Audition!
    - **Thanh Nhịp Điệu (Beat Bar) nằm ngay dưới hàng mũi tên:**
      - Có **Vùng mục tiêu phát sáng (Sweet Spot / Beat Zone)** nằm ở khoảng `76% – 86%` thanh, có vòng tròn nhịp tim đập đúng phách 4 + nhãn **`[SPACE]`**.
      - **Chấm Beat Ball** phát sáng trượt mượt từ trái sang phải theo đúng pha BPM của ô nhịp.
- **Luật chấm điểm & Đếm lỗi chính xác 100% theo yêu cầu:**
  1. Trong mỗi ô nhịp, người chơi bấm đúng tuần tự toàn bộ mũi tên trước khi Beat Ball qua vùng Sweet Spot.
  2. Nếu bấm **sai phím mũi tên**: hàng mũi tên rung đỏ, **tăng `+1` lỗi (`mistakes++`)**, reset chuỗi hiện tại về phím đầu để bấm lại (nếu vẫn còn đủ thời gian trong ô nhịp).
  3. Khi đã gõ xong hết mũi tên → người chơi bấm **`SPACE`** đúng lúc Beat Ball nằm trong vùng sáng:
     - Sai lệch `<= 0.065s` → **`PERFECT!`** (vàng kim, Gundam tung hiệu ứng phản xạ nhịp cực ngầu, `+1` Combo).
     - Sai lệch `<= 0.120s` → **`GREAT`** (cyan).
     - Sai lệch `<= 0.180s` → **`COOL`** (xanh lá).
     - Sai lệch `<= 0.240s` → **`BAD`** (cam, reset combo, không cộng lỗi).
     - Ngoài `0.240s`, bấm `SPACE` khi chưa gõ xong mũi tên, hoặc để Beat Ball chạy hết thanh mà chưa hoàn thành → **`MISS!`** (đỏ, **tăng `+1` lỗi `mistakes++`**).
  4. **Điều kiện kết thúc:**
     - **THUA NGAY khi sai quá 3 lần (`mistakes > 3`, tức chạm lỗi thứ 4):**
       - Dừng nhạc nhịp, hiện banner **`SYNC FAILED // BOSS OVERLOAD (-50% PLAYER HP)`**, Boss tung tia năng lượng đánh trúng Gundam trong nhà máy.
       - Áp dụng **giảm 50% HP của Player** (hỗ trợ cấu hình `DomainPenaltyMode`: mặc định trừ `50% CurrentHP` hoặc `50% MaxHP` kẹp tối thiểu `1 HP` / cho phép thua tùy chọn trên `BossDomainConfig`).
     - **THẮNG khi hết `15.0s` mà `mistakes <= 3`:**
       - Hiện banner **`AUDITION CLEARED! // OVERDRIVE COUNTER (-50% BOSS HP)`**, Gundam tung đòn phản công rực sáng làm nứt Lãnh Địa Nhà máy.
       - Áp dụng **giảm 50% HP của Boss** (theo `BossDomainConfig`: mặc định `PercentOfCurrentHp` đưa Boss từ `~50% → ~25%` vào pha Enraged ngoài vũ trụ, hoặc `PercentOfMaxHp` để kết liễu Boss về `0 HP` ngay khi thắng Audition!).

---

## 6. Phân hệ 5 — Tích hợp Hook Trận đấu & Phím Demo Trình diễn

1. **Hook sạch vào `RougeBattleDemo.cs` & `UnicornCombatDemo.cs`:**
   - Thêm delegate `public Func<DemoFighter, bool> BeforeEnemyTurnIntercept;` (và phương thức `ResumeAfterExternalInterrupt()`).
   - Trước khi gọi `brain.Begin(player)`, nếu `BeforeEnemyTurnIntercept != null && BeforeEnemyTurnIntercept(actingEnemy)` trả về `true`, combat tạm dừng lượt đó và nhường quyền điều khiển cho `BossDomainController`.
2. **Điều kiện kích hoạt chuẩn trong `BossDomainController.cs`:**
   - Chỉ kích hoạt ở màn **Map 6 Final Boss (`6-5`)**, **1 lần duy nhất mỗi trận** (`!domainTriggered`), khi **`boss.IsAlive && boss.Health <= boss.maxHealth * 0.50f`** và **đến lượt của Boss**.
   - Sau khi thoát Lãnh Địa về `OrbitalFrontier_Battle.unity`:
     - Nếu Boss về `0 HP` → kích hoạt luôn chuỗi `VICTORY` của `StoryArenaHost`!
     - Nếu cả 2 còn sống → trả lượt sạch sẽ, bật lại `StoryBattleHud`, Boss tiếp tục chiến đấu bằng **Deep Learning Bot AI (PPO+GRU Level 30)** trong trạng thái Enraged!
3. **Chế độ Demo nhanh phục vụ thuyết trình / kiểm thử:**
   - Gắn phím tắt **`F8`** (và 1 nút nhỏ `DEMO BOSS DOMAIN [F8]` trên thanh debug hoặc khi mở `AI HUD [B/F3]` ở màn `6-5`): cho phép kéo Boss xuống `49% HP` và kích hoạt ngay Lãnh Địa Nhà máy Audition ở lượt Boss kế tiếp để trình diễn mượt mà trước Hội đồng mà không phải đánh tay từ 100% máu.

---

## 7. Cấu trúc Thư mục & Tệp Đầu ra Bắt buộc

```text
Assets/BossDomain/
├── Data/
│   └── BossDomainConfig.asset          (ScriptableObject: BPM=124, Duration=15s, MaxMistakes=3, PenaltyMode, EnableChanceArrows, BossScale=1.58)
├── Editor/
│   ├── FactoryDomainBuilder.cs         (Chuyển đổi URP không phá asset gốc + dựng sàn spotlight + tạo FactoryAuditionDomain.unity)
│   └── BossDomainVerification.cs       (Kiểm thử tự động: 0 pink shader, kiểm tra luật 3 lỗi vs 4 lỗi, tính toán -50% HP)
├── Materials/                          (Bản sao URP Lit từ FactoryNight + Material giáp Boss Crimson/Obsidian/Gold)
├── Scenes/
│   └── FactoryAuditionDomain.unity     (Scene Nhà máy URP chuyên dụng, đăng ký trong EditorBuildSettings)
├── Shaders/
│   └── BossDomainWarpOverlay.shader    (URP Unlit UI shader: Radial Ripple + Cyber Glitch + Flash)
└── Scripts/Runtime/
    ├── BossDomainConfig.cs
    ├── BossVisualDecorator.cs          (Nâng scale 1.58x, giáp Boss URP, Boss Halo & Enrage Aura)
    ├── BossHudBar.cs                   (Thanh máu Boss trên đỉnh màn hình + vạch mốc 50% DOMAIN)
    ├── BossDomainTransitionFX.cs       (URP DepthOfField Blur + ChromaticAberration + LensDistortion + Warp Overlay)
    ├── AuditionBeatSynth.cs            (Procedural 124 BPM Electronic Beat & SFX generator)
    ├── AuditionMinigameHud.cs          (HUD chuẩn Audition: Arrow Row, Beat Bar, Beat Ball, Sweet Spot, 15s Timer, 3 Shields, Judgement Popup)
    ├── AuditionMinigameController.cs   (State machine 15s Audition, Keyboard Arrows + WASD + Space, đếm lỗi >3, Perfect/Great/Cool/Bad/Miss)
    └── BossDomainController.cs         (Điều phối toàn luồng: 50% HP Boss Turn Trigger → Blur Transition → Additive Factory → Audition → -50% HP → Return)
```

---

## 8. Quy trình Kiểm thử & Tiêu chí Nghiệm thu (Definition of Done)

Sau khi triển khai, bắt buộc kiểm chứng thực tế trên Unity `6000.5.8f1` và báo cáo kết quả thật (kèm ảnh chụp màn hình Scene/Game View):
1. **Biên dịch sạch:** `0 Compile Error`, `0 Missing Script` trên `HomeLobby.unity`, `OrbitalFrontier_Battle.unity` và `FactoryAuditionDomain.unity`.
2. **Kiểm định URP Nhà máy:** `0 Pink / Broken Shader` trong `FactoryAuditionDomain.unity`; ánh sáng spotlight sân khấu rõ đẹp, Gundam và Boss khổng lồ (`1.58×`) không bị xuyên sàn hay cắt cột.
3. **Kiểm định Map 6 Final Boss:** Vào Battle → `06 ORBITAL FRONTIER` → `LEVEL 05 · FINAL BOSS` chỉ xuất hiện **đúng 1 con Boss khổng lồ**, có Boss HP Bar kèm vạch 50%, chạy `GundamBotPolicy.onnx` ở `Level 30` (kiểm chứng trên `AI HUD [B/F3]`).
4. **Kiểm định Chuyển cảnh Blur & Minigame Audition 15s:**
   - Khi Boss `<= 50% HP` và tới lượt Boss (hoặc nhấn `F8` ở chế độ Demo): hiệu ứng **Gaussian Blur + Chromatic Aberration + Lens Distortion + Warp Flash** chuyển mượt sang Nhà máy mà không khựng khung hình.
   - Chơi được đầy đủ bằng **Phím Mũi Tên / WASD + SPACE** đồng bộ nhịp `124 BPM`, hiển thị rõ `PERFECT / GREAT / COOL / BAD / MISS`.
   - **Test Case Thắng:** Sống hết `15.0s` với `0..3` lỗi → Boss bị trừ **50% HP**, chuyển cảnh ngược về `OrbitalFrontier_Battle.unity` nguyên vẹn.
   - **Test Case Thua:** Cố tình sai **4 lần (`> 3` lỗi)** trong `15.0s` → thua ngay lập tức, Player bị trừ **50% HP**, chuyển cảnh ngược về `OrbitalFrontier_Battle.unity` nguyên vẹn.
5. **Không rò rỉ tài nguyên:** Chơi lại (Retry) hoặc thoát về Lobby rồi vào lại `6-5` nhiều lần không bị kẹt Volume mờ, không bị nhân đôi scene Additive, không lỗi `NullReferenceException`.
```
