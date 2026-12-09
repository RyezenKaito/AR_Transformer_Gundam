# Kế Hoạch Triển Khai: Chapter 1 - Màn 3 (Boss Sky Defender & Map Vũ Trụ)

**Project:** `AR_Transformer_Gundam` (`https://github.com/RyezenKaito/AR_Transformer_Gundam`)  
**Mục tiêu:** Xây dựng màn trùm cuối Chapter 1 với Boss **Sky Defender**, tích hợp **Map Vũ Trụ** (từ branch `phuc`), hệ thống **AI nhận diện độ sâu (Depth) + học hành vi**, và cơ chế kết liễu bằng **Minigame nhảy Audition**.

---

## 1. Tích Hợp Map Vũ Trụ (Từ Branch `phuc`)

Vì Map Vũ Trụ đã có sẵn trên branch `phuc`, cần đồng bộ tài nguyên và tinh chỉnh để hiển thị mượt mà cùng không gian AR mà không gây xung đột với Camera thực tế.

### 1.1. Quy trình Git (Đồng bộ từ branch `phuc`)
* **Cách 1 (Merge toàn bộ nếu branch `phuc` chỉ chứa Map):**
  ```bash
  git checkout <branch-hien-tai-cua-ban>
  git pull origin phuc
  ```
* **Cách 2 (Chỉ lấy thư mục Map/Scene để tránh xung đột code):**
  ```bash
  git fetch origin phuc
  git checkout origin/phuc -- Assets/Scenes/<TenSceneMapVuTru> Assets/Prefabs/SpaceMap
  ```

### 1.2. Cấu hình AR + Map Vũ Trụ
* **Chế độ hiển thị (AR Blending / Space Portal):**
  * *Phương án AR Overlay (Khuyên dùng):* Giữ `ARCameraBackground` làm nền thực tế, đặt các cụm tiểu hành tinh (Asteroids), tinh vân (Nebula Particle), và vòng quỹ đạo lơ lửng bao quanh bán kính `3.0m – 8.0m` tính từ tâm người chơi để tạo cảm giác chiến trường vũ trụ chồng lên không gian thật.
  * *Phương án Full Space Skybox (Chuyển cảnh Phase 2 / Ult):* Khi Boss tụ năng lượng Ult hoặc bước vào Phase 2, làm mờ dần nền AR (fade alpha) để hiện toàn bộ Skybox vũ trụ từ branch `phuc` tăng độ kịch tính.
* **Ánh sáng & Hiệu ứng (Lighting & VFX):**
  * Thêm `Directional Light` tông xanh lạnh/tím nhạt đồng bộ với Skybox vũ trụ, kết hợp Rim Light lên giáp của Sky Defender để mô hình nổi bật trên nền tối.
  * Thêm hiệu ứng bụi sao (`SpaceDust` Particle System) trôi chậm theo hướng chuyển động của Boss.
* **Tương tác với Depth & Không gian:**
  * Các vật thể trang trí của Map Vũ Trụ (tiểu hành tinh, mảnh vỡ) đặt ở layer `EnvironmentDecor` (không gắn Collider chặn đường đi của người chơi, chỉ gắn Collider nhẹ nếu muốn đạn Boss/người chơi có thể va chạm nổ hiệu ứng).

---

## 2. Cấu Trúc Chỉ Số & Logic Độ Khó (Boss Sky Defender)

Sky Defender được thiết kế với **lớp giáp năng lượng dày**, **khả năng bay lơ lửng không trọng lực trong map vũ trụ**, và **nhịp độ tăng tốc đột biến khi dưới 50% máu**.

### 2.1. Bảng thông số cơ bản (Base Stats)
*(Tỷ lệ không gian AR: `1 Unity unit = 1 mét`, thời lượng trận đấu mục tiêu: `2.5 – 4 phút`)*

| Chỉ số | Phase 1 (100% - 50% HP) | Phase 2 (< 50% HP - Overdrive) | Mục đích thiết kế |
|---|---|---|---|
| **Max HP** | 15,000 | Chuyển Phase tại 7,500 HP | Đủ dày để người chơi tích ít nhất 2 lần Ult |
| **Max Shield (Giáp)** | 4,000 | 4,000 (Tự nạp full nếu thua Minigame) | Ép người chơi dùng đòn phá giáp trước khi dồn sát thương |
| **Damage Reduction (khi vỡ giáp)** | 20% | 30% | Tránh boss bốc hơi quá nhanh sau khi vỡ giáp |
| **Move Speed (Hover)** | 1.4 m/s | 2.1 m/s | Đủ nhanh để người chơi phải xoay camera AR theo dõi |
| **Dash Speed** | 4.5 m/s | 6.0 m/s | Tạo bất ngờ ở cự ly trung bình |
| **Rotation Speed** | 120 độ/giây | 180 độ/giây | Khó bị vòng ra sau lưng liên tục ở Phase 2 |
| **Cooldown Multiplier** | 1.0x | 0.75x (Hồi chiêu nhanh hơn 25%) | Tăng áp lực né đòn liên tục |
| **Poise (Chỉ số choáng)** | 1,200 | 1,600 | Phá Poise giúp boss khựng 2.5s và nhận thêm 25% sát thương |

### 2.2. Logic điều tiết độ khó trong không gian AR
* **AR Bounds Clamping:** Khóa vị trí Boss trong bán kính `1.2m – 4.5m` tính từ Camera người chơi. Quá `4.5m` Boss tự Dash áp sát; dưới `1.0m` Boss lùi nhẹ hoặc xả xung đẩy để tránh mô hình đâm xuyên camera.
* **Cơ chế Giáp (Shield Rule):** Khi `CurrentShield > 0`, toàn bộ sát thương trừ vào Giáp và Boss có **Super Armor** (miễn nhiễm choáng). Khi Giáp về `0`, Boss bị **Shield Break** (choáng `2.5s`, nhận thêm `25%` sát thương).

---

## 3. Bộ Skill Chi Tiết Của Sky Defender

Mỗi skill đều có **Telegraph (tín hiệu báo trước)** bằng ánh sáng/âm thanh rõ ràng để người chơi AR kịp phản xạ trên màn hình điện thoại.

| Skill | Phase | Tầm đánh | Sát thương | Startup / Active / Recovery | Cooldown | Đặc tính & Cách phản công |
|---|---|---|---|---|---|---|
| **1. Twin Beam Volley** *(Bắn loạt tia kép)* | P1 & P2 | 2.5m - 5.0m | 180 x 3 tia (P2: 5 tia) | 0.6s / 0.8s / 0.5s | 3.5s | Tốc độ đạn `12 m/s`. Chớp sáng ở súng trước `0.6s`. Né ngang hoặc di chuyển camera sang bên. |
| **2. Aero-Wing Slash Dash** *(Lướt chém cánh)* | P1 & P2 | 1.0m - 3.5m | 450 (đẩy lùi) | 0.8s / 0.4s / 1.0s | 7.0s | Gập cánh, lóe đỏ `0.8s` rồi lướt thẳng tới vị trí người chơi. Hở sườn `1.0s` sau khi chém hụt để phản công. |
| **3. Sky Funnel Barrage** *(Vây bắn Funnel)* | P1 & P2 | Mọi tầm | 140 x 4 (P2: 6 funnel) | 1.2s / 2.5s / 0.8s | 11.0s | Tách cánh thành 4–6 Funnel bay tản ra vòng cung trên không, chiếu tia laser khóa mục tiêu `0.7s` rồi bắn tuần tự. Có thể bắn rụng từng Funnel (`200 HP/cái`). |
| **4. Aegis Wing Guard** *(Khiên cánh phản xung)* | P1 & P2 | Bản thân + AoE `2.0m` | 350 (nếu kích nổ) | 0.4s / 2.5s / 0.6s | 14.0s | Xòe cánh chặn 80% sát thương trong `2.5s`. Hấp thụ đủ `600` sát thương sẽ nổ xung AoE; nếu người chơi **ngừng bắn** lúc khiên sáng vàng, Boss chỉ hồi nhẹ `10%` giáp và không nổ. |
| **5. Celestial Judgment** *(Pháo hủy diệt - Ult Boss)* | Chỉ P2 (< 50% HP) | Toàn bản đồ AR | 850 (xuyên 50% thủ) | 2.0s / 1.8s / 1.8s | 22.0s | Bay lên cao `1.5m`, gom năng lượng trước ngực, vẽ vùng cảnh báo đỏ hình nón rồi quét tia laser lớn từ trái sang phải. Cắt chiêu được nếu phá Poise trong `2.0s` nạp đạn. |

---

## 4. Kế Hoạch Tích Hợp Model Depth & Học Hành Vi (Adaptive Boss AI)

Tách làm 2 tầng xử lý bất đồng bộ để đảm bảo ổn định `30–60 FPS` trên di động khi chạy cùng AR và Map Vũ Trụ.

### 4.1. Tầng 1: Model Depth (Hiểu không gian & Vật cản thật)
1. **Nguồn dữ liệu Depth:**
   * *Ưu tiên (nhẹ nhất):* Dùng **ARFoundation `AROcclusionManager`** (ARCore Depth API / ARKit Scene Depth) lấy `EnvironmentDepthTexture`.
   * *Fallback bằng Deep Learning:* Xuất model **Depth Anything V2 Small** hoặc **MiDaS v2.1 Small** sang `.onnx` (FP16/INT8) và chạy qua **Unity Sentis**.
2. **Tối ưu hiệu năng:** Resize ảnh đầu vào về `256x256` (hoặc `192x192`), chạy suy luận mỗi **6–10 frames** (`5–10 Hz`) bất đồng bộ.
3. **Trích xuất đặc trưng (`depth_grid[9]`):**
   * Chia Depth Map thành lưới `3x3`, lấy độ sâu trung bình từng ô.
   * **Ứng dụng:** Nếu ô giữa (`depth_grid[4]`) có vật cản thật gần hơn Boss (người chơi núp sau bàn/ghế), Boss tự bay cao hơn hoặc ưu tiên dùng **Skill 3 (Funnel)** vòng qua vật cản. Tránh Dash đâm vào vùng có độ sâu nhỏ.

### 4.2. Tầng 2: Học hành vi người chơi (Behavioral Learning)
Mỗi `0.5s`, gom **State Vector (~20 tham số)** đưa vào bộ não AI:
* **Nhóm Depth & Không gian (11 tham số):** `depth_grid[9]`, khoảng cách Boss-Player, độ lệch cao độ.
* **Nhóm Hành vi người chơi trong 12s gần nhất (6 tham số):** `strafe_bias` (`-1` né trái đến `+1` né phải), `avg_distance`, `camp_ratio`, `dodge_rate`, `attack_spam_rate`, `player_ult_ready` (`0/1`).
* **Nhóm Trạng thái Boss (3 tham số):** `% HP`, `% Shield`, Phase hiện tại.

**Lộ trình cài đặt:**
* **Bước 1 (Online Adaptive Utility / Contextual Bandit):** Tính điểm ưu tiên từng Skill theo trọng số `W`. Cập nhật trực tiếp `W` sau mỗi chiêu dựa trên `Reward` (trúng `+1.0`, bị né `-0.5`, bị phản công `-0.8`) với `lr = 0.05`. Boss sẽ tự thích nghi góc bắn đón đầu ngay trong trận.
* **Bước 2 (Nâng cao - Unity ML-Agents PPO):** Train trên Scene 3D mô phỏng lưới Depth bằng Raycast với 4 Bot đại diện (*Aggressive, Kiter, Dodger, Camper*), xuất `.onnx` (`2 hidden layers x 64 neurons`) gắn vào Boss chạy inference.

---

## 5. Logic Kết Liễu (HP < 50% + Ult) & Minigame Nhảy Audition

### 5.1. Luồng State Machine
1. **Điều kiện kích hoạt (Lethal Trigger Check):**
   * Đòn **Ultimate** của người chơi chạm trúng Boss.
   * Boss đang ở Phase 2 (`currentHP < maxHP * 0.5f`).
   * Boss không đang trong trạng thái `isInExecutionClash` và hết `clashLockout`.
   * Sát thương thực nhận của đòn Ult đủ phá phần giáp còn lại và đưa HP Boss về `<= 0`.
2. **Chuyển cảnh Clash (Lock State):**
   * Khóa máu Boss ở `1 HP`, bật `isInvulnerable = true`.
   * Dừng AI Boss, giữ animation gồng chống đỡ, hạ `Time.timeScale = 0.15f` (toàn bộ Minigame chạy bằng `Time.unscaledDeltaTime`).
   * Bắn event `OnStartAuditionFinisher` để mở UI Minigame.
3. **Cơ chế Minigame Nhảy Audition:**
   * **Nhịp độ:** `120 BPM` (`2.0s` / thanh bar 4 nhịp).
   * **3 Wave liên tiếp:**
     * *Wave 1:* 4 phím mũi tên (`← ↑ ↓ →`).
     * *Wave 2:* 6 phím mũi tên.
     * *Wave 3 (Finish Move):* 7 phím mũi tên + 1 phím đỏ ngược hướng, tốc độ bi nhanh hơn `15%`.
   * **Thao tác:** Bấm đúng chuỗi mũi tên rồi nhấn **BEAT / SPACE** khi viên bi vào vùng sáng **Sweet Spot** (Perfect `±60ms`, Great `±120ms`).
   * **Thắng / Thua:** Thắng nếu vượt qua tối thiểu `2/3` Wave và **bắt buộc qua Wave 3**. Thua nếu hết giờ thanh nhịp, Miss ở Wave 3, hoặc tổng số lần Miss `>= 2`.
4. **Xử lý kết quả:**
   * **WIN:** Khôi phục `Time.timeScale = 1f`, chạy animation kết liễu, `currentHP = 0`, Boss nổ và hoàn thành Chapter 1 Màn 3.
   * **LOSE:** Khôi phục `Time.timeScale = 1f`, Boss phá vỡ đòn Ult, **hồi lại 10% Max HP** (`1,500 HP`), **hồi Full Giáp** (`4,000 Shield`), đặt `clashLockout = 5.0f` và tiếp tục chiến đấu ở Phase 2 Overdrive.

### 5.2. Khung code mẫu xử lý Hook Kết Liễu (C# Unity)
```csharp
public void ApplyDamage(float rawDamage, bool isPlayerUltimate)
{
    if (isInvulnerable || isDead) return;

    float remainingDamage = rawDamage;

    // 1. Tính sát thương vào Giáp trước
    float simulatedShield = currentShield;
    if (simulatedShield > 0f)
    {
        float shieldDmg = Mathf.Min(simulatedShield, remainingDamage);
        simulatedShield -= shieldDmg;
        remainingDamage -= shieldDmg;
    }

    // 2. Tính sát thương thực vào HP
    float effectiveHpDamage = remainingDamage * (1f - GetCurrentDamageReduction());

    // 3. Kiểm tra điều kiện kích hoạt Minigame Audition:
    // Máu < 50% + dùng Ult + đủ kết liễu Boss
    bool isBelowHalfHp = currentHP < (maxHP * 0.5f);
    bool isLethal = (currentHP - effectiveHpDamage) <= 0f;

    if (isPlayerUltimate && isBelowHalfHp && isLethal && !isInExecutionClash && clashLockoutTimer <= 0f)
    {
        currentShield = 0f;
        currentHP = 1f;
        TriggerAuditionClash();
        return;
    }

    // 4. Áp dụng sát thương bình thường
    currentShield = simulatedShield;
    currentHP = Mathf.Max(0f, currentHP - effectiveHpDamage);

    if (currentHP <= 0f)
    {
        Die();
    }
    else if (currentHP < maxHP * 0.5f && currentPhase == 1)
    {
        EnterPhase2Overdrive();
    }
}

public void OnAuditionMinigameFinished(bool playerWon)
{
    Time.timeScale = 1f;
    isInExecutionClash = false;
    isInvulnerable = false;

    if (playerWon)
    {
        currentHP = 0f;
        PlayFinisherDeathSequence();
    }
    else
    {
        // Thua Minigame: Hồi 10% Max HP + Full Giáp
        currentHP = Mathf.Min(maxHP, maxHP * 0.10f);
        currentShield = maxShield;
        clashLockoutTimer = 5f;
        PlayBossBreakoutCounterAnimation();
        ResumeBossAI();
    }
}
```

---

## 6. Lộ Trình Triển Khai

1. **Giai đoạn 1 — Đồng bộ Map Vũ Trụ & Khung Boss (2–3 ngày):**
   * Merge/checkout Map Vũ Trụ từ branch `phuc`, cấu hình ánh sáng và AR Blending.
   * Tạo `SkyDefenderStatsSO` (ScriptableObject) và hệ thống HP, Shield, Poise, chuyển Phase.
2. **Giai đoạn 2 — Bộ 5 Skill & Telegraph AR (4–5 ngày):**
   * Xây dựng 5 class skill kế thừa `BossSkillBase`, test trên Scene 3D trước khi đưa vào AR.
3. **Giai đoạn 3 — Hệ thống Clash & Minigame Audition (3–4 ngày):**
   * Làm UI nhịp Audition chạy theo `Time.unscaledDeltaTime`, nối sự kiện Win/Lose với `ApplyDamage()`.
4. **Giai đoạn 4 — Tích hợp Depth & Behavioral AI (4–6 ngày):**
   * Gắn `AROcclusionManager` (hoặc Sentis ONNX Depth) xuất `depth_grid[9]` kèm màn hình debug nhỏ.
   * Nối `PlayerTelemetryTracker` vào bộ chọn skill Adaptive Utility (và nâng cấp lên ML-Agents `.onnx` nếu cần).
5. **Giai đoạn 5 — Cân bằng & Tối ưu thực tế (2 ngày):**
   * Đo FPS trên máy thật khi chạy đồng thời AR + Map Vũ Trụ + Depth, tinh chỉnh lại bán kính AR Bounds và tốc độ đạn.