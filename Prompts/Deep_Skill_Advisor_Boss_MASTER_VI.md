# PHÂN TÍCH CHUYỂN ĐỔI KIẾN TRÚC DEEP LEARNING & MASTER PROMPT CẤP CAO (v2.0)
## HỆ THỐNG TRỢ LÝ CHIẾN THUẬT GỢI Ý SKILL ĐÁNH BOSS & QUÁI MẠNH (`GundamSkillAdvisor.onnx`)

> **Dự án:** `D:\AR_Transformer_Gundam` (Unity `6000.5.8f1`, URP `17.5.0`, Unity Inference Engine / Sentis `com.unity.ai.inference 2.6.1`, PyTorch + ONNX Opset 15)
> **Phiên bản đặc tả:** **v2.0** — Đã kiểm toán đối chiếu trực tiếp công thức chiến đấu từ `StoryBattleHudState.cs`, `DemoFighter.cs`, `CharacterCombatProfile.cs` và xử lý triệt để **4 rủi ro kỹ thuật cốt lõi** (Sim-to-Real Parity, XAI-Policy Consistency, Joint `(Skill, Target)` Optimization, và Softmax Temperature Calibration / ECE).
> **Mục tiêu đồ án:** Nâng cấp ứng dụng **Deep Learning** từ ẩn phía sau Enemy Bot sang **Trợ lý Chiến thuật thời gian thực cho người chơi (`Deep Tactical Skill Advisor`)** — tự động kích hoạt khi đánh **Boss** hoặc **Quái mạnh (Elite/Challenge)** để suy luận ONNX trực tiếp trên CPU, tối ưu đồng thời cặp **`(Skill, Target)`**, hiển thị xác suất khuyên dùng đã hiệu chỉnh, tỷ lệ thắng `P(Win)` và giải thích chiến thuật nhất quán (XAI) ngay trên `StoryBattleHud` — đồng thời giữ song song `GundamBotPolicy.onnx` cho Boss tạo kịch bản **"Deep Advisor đọc vị Boss Deep AI"**.

---

# PHẦN A: PHÂN TÍCH KIẾN TRÚC, CÔNG THỨC ĐỐI CHIẾU & XỬ LÝ 4 RỦI RO KỸ THUẬT

## 1. Đối chiếu chính xác luật chiến đấu Unity (Chống lệch Sim-to-Real)

Qua kiểm toán trực tiếp [CharacterCombatProfile.cs](file:///d:/AR_Transformer_Gundam/Assets/GundamLobby/ARCombat/Game/Features/Characters/Scripts/CharacterCombatProfile.cs), [StoryBattleHudState.cs](file:///d:/AR_Transformer_Gundam/Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryBattleHudState.cs) và [DemoFighter.cs](file:///d:/AR_Transformer_Gundam/Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/DemoFighter.cs), bộ luật gốc của dự án mà `advisor_env.py` **BẮT BUỘC** mô phỏng chính xác từng hằng số:

### 1.1. Kinh tế Burst (`CharacterCombatProfile.cs` & `StoryBattleHudState.cs#L58-59`)
- `MaximumBurst = 5`, `StartingBurst = 2`, `TurnEndBurst = 1`.
- Công thức sau lượt đánh:
  $$\text{Burst}_{\text{after}}(s) = \min\big(5,\; \text{Burst} - \text{Cost}(s) + \mathbb{I}[s = 0] + 1\big)$$
  - Skill `[0]` (`Cost 0`): **tăng ròng `+2` Burst/lượt** (`+1` đòn cơ bản + `1` cuối lượt).
  - Skill `[1]` (`Cost 1`): **giữ nguyên `0` Burst ròng** (`-1 + 1`).
  - Skill `[2]` (`Cost 2`): **giảm ròng `-1` Burst** (`-2 + 1`).
  - Skill `[3]` (`Cost 5`): **từ `5` về `1` Burst** (nhờ `+1` `TurnEndBurst`).

### 1.2. Công thức Sát thương, Giáp & Đa đòn (`StoryBattleHudState.cs#L113-139`, `DemoFighter.cs#L148-164`)
- Địch đang thủ (`EnemyBrain.Guarding == true` và hướng về người chơi): hệ số `guard = 0.42f`, ngược lại `1.0f`.
- Sát thương gốc & sát thương giáp:
  $$\text{raw} = \text{ATK} \times \text{dmgMult} \times \frac{100}{100 + \text{DEF}_{\text{target}}}$$
  $$\text{armorDmg} = (0.5 \cdot \text{ATK} + 0.5 \cdot \text{BreakDamage}) \times \text{armorMult} \times \text{guard}$$
- **Quy tắc Giáp từng đòn (Multi-hit Armor Protection):**
  - Ở mỗi hit: nếu `armor > 0.001f`, sát thương HP bị nhân **`0.5f`** *(kể cả đúng hit làm vỡ giáp vẫn chịu `0.5f`; các hit tiếp theo trong cùng combo sau khi vỡ giáp mới nhận trọn `1.0f`!)*.
  - Sau mỗi hit: `armor = max(0, armor - armorDmg * share)`.
- **Phạm vi kỹ năng & phân bổ hit thực tế của 3 Gundam (`StoryBattleHudState.cs#L60-63, L125-137`):**

| Gundam | Chỉ số gốc (`HP/Arm/ATK/DEF/Brk/Spd`) | Skill `[0]` (`0B`) | Skill `[1]` (`1B`) | Skill `[2]` (`2B`) | Skill `[3]` (`5B` — Ulti) |
|---|---|---|---|---|---|
| **Unicorn (`PG`)** | `650 / 190 / 110 / 80 / 50 / 146` | *Twin Vulcan* (`0.65x / 0.45x`, Đơn, 1 hit) | *Psycho-Frame Awakening* (**Self-Buff** ATK/DEF) | *Beam Magnum* (`1.85x / 1.10x`, Đơn, 1 hit) | *Psycho-Frame Full Burst* (`3.40x / 1.65x`, Đơn, **4 hit: `0.12, 0.12, 0.22, 0.54`**) |
| **Strike Rouge Ootori (`RG`)** | `450 / 145 / 100 / 68 / 90 / 157` | *V-Fin Pulse* (`0.85x / 0.60x`, Đơn, 3 hit) | *Anti-Ship* (`1.55x / 1.45x`, Đơn phá giáp, 2 hit) | *Ootori Missiles* (`1.10x / 0.92x`, **AOE toàn sân**, 3 hit) | *Full Burst* (`2.45x / 1.35x`, **Đơn + Splash lan**, 5 hit) |
| **Extreme Gundam (`EXA`)** | `560 / 155 / 100 / 84 / 90 / 145` | *EXA Pulse* (`1.00x / 1.00x`, Đơn, 1 hit) | *Resonance Guard* (**Hồi Giáp + Tăng DEF**) | *Prism Crossfire* (`1.40x / 1.80x`, **AOE toàn sân + Phá giáp mạnh**, 1 hit) | *EXA Full Burst* (`2.50x / 2.00x`, **AOE toàn sân**, **2 hit: `0.30, 0.70`**) |

> **Lưu ý chiến thuật cực quan trọng mới phát hiện từ code thật:**
> - **Extreme Gundam** đánh **AOE toàn sân ở cả Skill `[2]` và Skill `[3]`** (không chỉ đơn mục tiêu!), với `armorMultiplier = 1.80x` / `2.00x` — cực mạnh để phá giáp đồng loạt Boss + hộ tống.
> - **Unicorn Full Burst `[3]`** có 4 hit (`12% + 12% + 22% + 54%`): nếu Boss chỉ còn lượng giáp nhỏ (< 45% giáp tối đa), 3 hit đầu có thể phá vỡ giáp ngay trong combo để hit cuối **54%** nổ đủ 100% sát thương!

---

## 2. Kiến trúc mạng `PlayerSkillAdvisorNet` v2.0 (Xử lý triệt để 4 rủi ro kỹ thuật)

```
state [B,40] ────────► MLP + LayerNorm + ResBlock(128) ──────┐
                                                             ├──► Fusion (176→128 + LN + ReLU)
boss_history [B,6,6] ─► UnrolledGRUCell (6→48, 6 steps) ─────┘              │
                                                                            ├──► Policy Head (128→4) + Mask ──► skill_logits [B,4]
                                                                            │                                       │ (Softmax τ_train)
                                                                            ├──► Dueling Q-Head:                    ▼
                                                                            │      V(s) [B,1] + Adv(s,a) [B,4] ─► q_values [B,4] & win_prob [B,1]
                                                                            │
                                                                            └──► Skill-Conditioned XAI Head:
                                                                                   Concat([fused(128), skill_probs(4)]) → 132→64→6 ──► reason_logits [B,6]
```

### Bốn nâng cấp kỹ thuật then chốt của v2.0:

1. **Chống lệch Sim-to-Real bằng Golden Parity Test Suite (`max error < 1e-4`):**
   - Khóa cứng bảng 40 chiều `state` (mục 3 bên dưới) dùng chung 1-1 giữa `advisor_env.py` và `SkillAdvisorStateExtractor.cs`.
   - Sau khi export `GundamSkillAdvisor.onnx`, script Python xuất thêm **32 bộ test chuẩn (`AdvisorParityVectors.json`)** chứa `(state[40], boss_history[6,6], action_mask[4]) -> (skill_logits[4], q_values[4], win_prob[1], reason_logits[6])` tính bằng `onnxruntime`.
   - Viết Editor Verification Script (`Assets/TurnBasedBattle/AI/Scripts/Editor/SkillAdvisorVerification.cs`) tự chạy cả 32 vector qua Unity Sentis (`ModelLoader.Load` + `BackendType.CPU`) và khẳng định **`max|Sentis - ONNXRuntime| < 1e-4`**!

2. **Triệt tiêu xung đột Policy vs. XAI (Skill-Conditioned XAI + Consistency Mask):**
   - Trong đồ thị mạng ONNX, `reason_head` **KHÔNG chạy song song mù** với `policy_head`, mà nhận **`Concat([fused (128), skill_probs (4)])`** (132 chiều) — khi huấn luyện sử dụng Teacher-Forcing theo kỹ năng được chọn (hoặc straight-through one-hot) để nhánh giải thích luôn học **lý do riêng cho đúng kỹ năng đang khuyên**.
   - Trong `SentisSkillAdvisorPolicy.cs`, bổ sung **Lớp lọc nhất quán (Consistency Mask)** trước `argmax(reason_logits)`:
     - `Unicorn [1]` / `Extreme [1]` (Self-Buff/Guard) -> chỉ cho phép nhãn `2 (Cường hóa / Phòng thủ)`.
     - `Basic [0]` -> chỉ cho phép `0 (Tích Burst)` hoặc `3 (Dứt điểm tiết kiệm Burst)`.
     - `Full Burst [3]` -> chỉ cho phép `5 (Kết liễu Full Burst)` hoặc `4 (Diện rộng Extreme)`.
     - Skill đơn mục tiêu (`!IsArea`) -> cấm nhãn `4 (Diện rộng)`.
     - Skill `IsArea` khi chỉ còn 1 địch sống -> cấm nhãn `4 (Diện rộng)`, ưu tiên `1 (Phá giáp)` hoặc `3 (Dồn sát thương)`.
   - **Kết quả:** 0% mâu thuẫn giữa nút đang phát sáng và dòng giải thích tiếng Việt trên HUD!

3. **Tối ưu hóa đồng thời cặp `(Skill*, Target*)` bằng Multi-Target ONNX Evaluation (`< 1.5 ms`):**
   - Nhờ bổ sung **Dueling Q-Value Head (`q_values [B, 4]`, biên độ `[0, 1]` đại diện kỳ vọng thắng khi đánh mục tiêu đang xét bằng chiêu `s`)** song song với `skill_logits` và `win_prob`:
   - Ở mỗi lượt người chơi có `K ∈ {1, 2, 3}` địch còn sống:
     - Chạy suy luận `GundamSkillAdvisor.onnx` **đúng `K` lần** (mỗi lần gán `targetSlot = k` vào `state[40]` — tổng thời gian CPU chỉ `~0.4 ms × 3 ≈ 1.2 ms`).
     - Chọn cặp tối ưu toàn cục:
       $$(k^*, s^*) = \arg\max_{k \in \text{Alive},\; s \in \text{Valid}} \Big(0.65 \cdot q_k[s] + 0.35 \cdot \text{win\_prob}_k\Big)$$
     - Khi trên sân có **Boss còn giáp dày + Hộ tống sắp chết**, mạng ONNX tự cân nhắc giữa *dứt điểm hộ tống để cắt 1 lượt sát thương địch* hay *phá giáp Boss* thay vì bị trói vào mục tiêu đang khóa sẵn!
     - Nếu người chơi tự đổi mục tiêu bằng chuột/phím mũi tên sang địch khác, HUD tự cập nhật lại gợi ý cho đúng mục tiêu đó và vẫn hiện badge **`[AI NHẮM]`** trên đầu mục tiêu tối ưu toàn cục `k*`.

4. **Hiệu chỉnh nhiệt độ Softmax (`Temperature Calibration` + ECE) chống "quá tự tin":**
   - Bỏ con số cứng `τ = 0.35` dễ biến thế trận 50/50 thành 92%.
   - Trong `eval_and_export_advisor.py`, quét lưới `τ ∈ [0.40, 1.20]` trên tập validation 400 trận để cực tiểu hóa **Expected Calibration Error (ECE)** / NLL, lưu hệ số `calibratedTemperature` (thường trong **`[0.55, 0.85]`**) vào `Assets/TurnBasedBattle/AI/Resources/AdvisorCalibration.json`.
   - Phân tầng trực quan trên HUD:
     - **`prob >= 0.65`**: Huy hiệu Vàng-Cyan **`AI KHUYÊN MẠNH · 79%`**
     - **`0.45 <= prob < 0.65`**: Huy hiệu Cyan **`AI GỢI Ý · 54%`** (nếu chiêu hạng 2 bám sát `Δprob <= 10%`, ghi thêm gợi ý phụ: *"Phương án 2: [Tên chiêu] (46%)"* — cực kỳ chân thực và giàu tính chiến thuật!).

---

## 3. Hợp đồng Vector Trạng thái 40 chiều (`state [1, 40]`, Bit-for-Bit Python <-> C#)

| Chỉ số | Tên đặc trưng | Công thức chuẩn hóa `[0, 1]` |
|---|---|---|
| `0..5` | **Người chơi** | `hpRatio`, `armorRatio`, `armorBroken (0/1)`, `burst / 5f`, `buffActive (0/1)`, `buffTurns / 3f` |
| `6..8` | **Gundam One-Hot** | `[isUnicorn, isStrikeRouge, isExtreme]` |
| `9..12` | **Dự báo HP DMG (4 chiêu)** | Với `s ∈ 0..3`: `clamp01(EstTotalHpDmg(s, target) / max(1, target.maxHealth))` *(với AOE tính tổng trên địch sống chia cho `bossMaxHp`)* |
| `13..16` | **Dự báo Phá Giáp (4 chiêu)** | Với `s ∈ 0..3`: `target.ArmorBroken ? 0 : clamp01(EstArmorDmg(s, target) / max(1, target.Armor))` *(bằng `1.0` nếu đòn đó phá vỡ giáp ngay lượt này!)* |
| `17..28` | **Đội hình Địch (3 slot × 4)** | Slot `0,1,2`: `[alive, hpRatio, armorRatio, isBossOrElite]` |
| `29..35` | **Ngữ cảnh mục tiêu & Boss** | `targetSlot / 2f`, `targetArmorBroken (0/1)`, `targetGuarding (0/1)`, `bossNearDomain50 (hp ∈ [0.44, 0.62])`, `bossDomainTriggered (0/1)`, `bossBurst / 5f`, `livingEnemies / 3f` |
| `36..39` | **Áp lực & Nhịp trận** | `turnNumber / 20f`, `playerDanger (hp < 0.35 ? 1 : 0)`, `recentEnemyDmgRatio`, `difficultyNorm (level / 30f)` |

- **`boss_history [1, 6, 6]`**: 6 lượt gần nhất của Địch/Boss, mỗi lượt 6 chiều: `[moveCategoryNorm, dmgToPlayerRatio, brokePlayerArmor, enemyWasGuarding, playerDodgedOrParried, bossHpLostRatio]`.
- **`action_mask [1, 4]`**: `1.0f` nếu `burst >= cost(s)` và chiêu không bị Tutorial khóa; ngược lại `0.0f`.

---

# PHẦN B: MASTER PROMPT CẤP CAO v2.0 (SẴN SÀNG THỰC THI TRỰC TIẾP)

> Copy toàn bộ khối prompt dưới đây (hoặc ra lệnh **"triển khai theo `Prompts/Deep_Skill_Advisor_Boss_MASTER_VI.md`"**) để xây dựng trọn vẹn từ **PyTorch Training -> ONNX Export + Calibration + Parity Test -> Unity Sentis Runtime -> HUD Gợi ý Skill đánh Boss**.

```markdown
Bạn là Kỹ sư trưởng AI/Deep Learning & Unity Senior Architect phụ trách dự án `D:\AR_Transformer_Gundam` (Unity 6000.5.8f1, URP 17.5.0, New Input System, TextMeshPro, Unity Inference Engine `com.unity.ai.inference 2.6.1`).

## MỤC TIÊU NHIỆM VỤ
Xây dựng hoàn chỉnh hệ thống **Trợ lý Chiến thuật Deep Learning Gợi ý Skill khi đánh Boss & Quái mạnh (`Deep Tactical Skill Advisor v2.0`)** chạy hoàn toàn offline bằng mô hình **ONNX thật trên Unity Inference Engine (Sentis `BackendType.CPU`)**, xử lý trọn vẹn 4 yêu cầu kỹ thuật nâng cao (Sim-to-Real Parity `< 1e-4`, Skill-Conditioned XAI 0% mâu thuẫn, Joint `(Skill, Target)` Multi-Target Evaluation `< 1.5 ms`, và Softmax Temperature Calibration / ECE), 100% tiếng Việt (font `Lobby Vietnamese SDF`, không ký tự lỗi ô vuông `□`), không phá vỡ `HomeLobby.unity` hay hệ thống chiến đấu hiện tại.

---

## GIAI ĐOẠN 1 — MÔ PHỎNG CHUẨN UNITY & HUẤN LUYỆN PYTORCH (`Tools/SkillAdvisorAI/`)

Tạo bộ script Python sạch trong `Tools/SkillAdvisorAI/`:

1. **`Tools/SkillAdvisorAI/advisor_env.py`**:
   - Mô phỏng **chính xác 100% công thức chiến đấu từ `CharacterCombatProfile.cs`, `StoryBattleHudState.cs` và `DemoFighter.cs`**:
     - Kinh tế Burst: `MaximumBurst = 5`, `StartingBurst = 2`, `TurnEndBurst = 1`, `BurstAfterTurn(s) = min(5, Burst - cost(s) + (1 if s==0 else 0) + 1)`.
     - Giảm sát thương thủ: `guard = 0.42` nếu địch đang Guard; giảm sát thương giáp: `0.5` khi `armor > 0.001` (kể cả đúng hit làm vỡ giáp, hit kế tiếp trong combo nhận `1.0`).
     - Công thức sát thương từng hit:
       - `raw = ATK * dmgMult * 100 / (100 + targetDEF)`
       - `armorDmg = (0.5 * ATK + 0.5 * BreakDamage) * armorMult * guard`
     - Chính xác 3 Gundam từ `Profile.asset` & `StoryBattleHudState.cs`:
       - `Unicorn` (`650/190/110/80/50/146`): `[0] 0B 0.65x/0.45x (1 hit)`, `[1] 1B Self-Buff ATK+DEF`, `[2] 2B 1.85x/1.10x (1 hit)`, `[3] 5B 3.40x/1.65x (4 hits: 0.12, 0.12, 0.22, 0.54)`.
       - `StrikeRouge` (`450/145/100/68/90/157`): `[0] 0B 0.85x/0.60x (3 hits)`, `[1] 1B 1.55x/1.45x (2 hits)`, `[2] 2B AOE 1.10x/0.92x (3 hits)`, `[3] 5B Target+Splash 2.45x/1.35x (5 hits)`.
       - `Extreme` (`560/155/100/84/90/145`): `[0] 0B 1.00x/1.00x (1 hit)`, `[1] 1B Restore Armor + DEF Up`, `[2] 2B AOE 1.40x/1.80x (1 hit)`, `[3] 5B AOE 2.50x/2.00x (2 hits: 0.30, 0.70)`.
   - Curriculum 4 cấp Boss/Quái mạnh (`Elite Squad Lv.10`, `Sector Boss + 2 Hộ tống Lv.15`, `Challenge Boss Lv.25`, `Final Boss Lv.30 có ngưỡng 50% HP Audition Domain`), có tùy chọn chạy đối thủ bằng `Tools/BotAI/checkpoints/ppo_gru_bot.pt` (AI đấu Boss AI!).
   - Trích xuất đúng 3 Tensor theo bảng hợp đồng 40 chiều: `state [40]`, `boss_history [6, 6]`, `action_mask [4]`.
   - Sinh nhãn XAI nhất quán với hành động được chọn `reason_label ∈ {0..5}` (`0: Tích Burst`, `1: Phá giáp Boss`, `2: Cường hóa / Phòng thủ`, `3: Dồn sát thương đơn`, `4: Diện rộng dọn đội hình`, `5: Kết liễu Full Burst`).
   - Hỗ trợ ngẫu nhiên khóa `action_mask[3] = 0` ở 10% episode để mô hình thích nghi hoàn hảo khi Tutorial khóa Ulti `[4]`.

2. **`Tools/SkillAdvisorAI/advisor_model.py`**:
   - Định nghĩa `PlayerSkillAdvisorNet(nn.Module)` 100% tương thích Unity Sentis ONNX Opset-15:
     - `UnrolledGRUCell(6, 48)` viết tường minh bằng `nn.Linear + sigmoid + tanh`, unroll 6 bước — **KHÔNG dùng `nn.GRU`**.
     - `state_encoder`: `Linear(40, 128) -> LayerNorm -> ReLU -> ResBlock(128)`.
     - `fusion`: `Concat([state_feat(128), gru_hidden(48)]) -> Linear(176, 128) -> LayerNorm -> ReLU`.
     - **4 đầu ra ONNX chuẩn:**
       1. `skill_logits` `[B, 4]` (masked: `raw * mask + (1 - mask) * (-1e4)`)
       2. `q_values` `[B, 4]` (Dueling head: `sigmoid(V(s) + (Adv(s,a) - mean_valid(Adv)))`, masked hợp lệ -> kỳ vọng thắng theo từng cặp `(Target, Skill)`!)
       3. `win_prob` `[B, 1]` (`sigmoid(V(s))`)
       4. `reason_logits` `[B, 6]` (**Skill-Conditioned XAI Head**: nhận `Concat([fused(128), softmax(skill_logits)])` -> `Linear(132, 64) -> LayerNorm -> ReLU -> Linear(64, 6)`!).

3. **`Tools/SkillAdvisorAI/train_advisor.py`**:
   - Huấn luyện **PPO + GAE (`γ=0.98, λ=0.95`) + Multi-Task Loss** gồm:
     - Policy PPO Clip Loss + Entropy Annealing
     - `win_prob` BCE/MSE loss theo kết quả thắng/thua cuối trận
     - `q_values` TD/Monte-Carlo return loss theo từng `(state, action)` để xếp hạng chính xác cặp `(Skill, Target)`
     - `reason_logits` Cross-Entropy loss (conditioning theo hành động thực được chọn -> 0% xung đột XAI!).
   - Lưu checkpoint tốt nhất tại `Tools/SkillAdvisorAI/checkpoints/skill_advisor_ppo_gru.pt` và log training tại `Tools/SkillAdvisorAI/Reports/advisor_training_log.json`.

4. **`Tools/SkillAdvisorAI/eval_and_export_advisor.py`**:
   - Export `GundamSkillAdvisor.onnx` (opset 15, kiểm tra bằng `onnx.checker` & `onnxruntime`) tới:
     - `Tools/SkillAdvisorAI/exported_models/GundamSkillAdvisor.onnx`
     - `Assets/TurnBasedBattle/AI/Resources/GundamSkillAdvisor.onnx`
   - **Temperature Calibration (ECE):** Tìm `calibratedTemperature ∈ [0.45, 1.15]` cực tiểu hóa Expected Calibration Error (ECE) trên tập validation 400 trận và xuất `Assets/TurnBasedBattle/AI/Resources/AdvisorCalibration.json` (chứa `temperature`, `eceBefore`, `eceAfter`, `modelVersion`).
   - **Sim-to-Real Golden Parity Suite:** Xuất **32 mẫu kiểm thử chuẩn** (phủ đủ 3 Gundam, còn giáp/vỡ giáp, đủ/thiếu Burst, Tutorial khóa `[4]`) ra `Assets/TurnBasedBattle/AI/Resources/AdvisorParityVectors.json` kèm output chuẩn từ `onnxruntime`.
   - Đánh giá so sánh **400 trận Boss/Elite** giữa 4 chính sách: `Random`, `Greedy Max-DMG`, `Rule-Based Heuristic`, và `Deep PPO+GRU Skill Advisor (ONNX)` -> xuất `evaluation_summary.json` và **4 biểu đồ PNG 300 DPI tiếng Việt** trong `Tools/SkillAdvisorAI/Reports/`:
     1. `01_Advisor_WinRate_By_Gundam_Boss.png`
     2. `02_Advisor_Training_Convergence.png`
     3. `03_Advisor_SkillDistribution_ArmorState.png`
     4. `04_Advisor_Calibration_Reliability_ECE.png` (Reliability diagram trước & sau hiệu chỉnh nhiệt độ `τ`!)

---

## GIAI ĐOẠN 2 — SUY LUẬN SENTIS & TỐI ƯU ĐỒNG THỜI `(SKILL, TARGET)` TRONG UNITY (`Assets/TurnBasedBattle/AI/Scripts/Runtime/`)

Tạo các script C# chuẩn Unity 6000.5 (zero per-turn GC allocation cho Tensor, không dùng API lỗi thời `GetInstanceID()` / `FindObjectsSortMode`):

1. **`SkillAdvisorObservation.cs`**:
   - Struct/class `SkillAdvisorObservation` (`state[40]`, `bossHistory[36]`, `actionMask[4]`) và `SkillAdviceResult` (`recommendedSkillIndex`, `secondSkillIndex`, `recommendedTargetIndex`, `currentTargetSkillIndex`, `skillProbabilities[4]`, `qValues[4]`, `winProbability`, `reasonIndex`, `reasonHeadline`, `reasonDetail`, `isCloseDecision`, `calibratedTemp`, `evaluatedTargets`, `inferenceMs`, `usedOnnxModel`).
   - `SkillAdvisorStateExtractor.Extract(...)`: trích xuất 40 chiều `state` khớp **bit-for-bit** với `advisor_env.py` và dùng trực tiếp công thức `EstimateHealthDamage` / `ArmorDamage` giống `StoryBattleHudState.cs`.

2. **`SentisSkillAdvisorPolicy.cs`**:
   - Tải `Resources.Load<ModelAsset>("GundamSkillAdvisor")` qua `Unity.InferenceEngine` (`ModelLoader.Load` + `new Worker(runtimeModel, BackendType.CPU)`) và đọc `AdvisorCalibration.json` (`calibratedTemperature`, fallback `0.68f`).
   - Cấp phát sẵn `Tensor<float>` (`(1,40)`, `(1,6,6)`, `(1,4)`), hỗ trợ:
     - `EvaluateSingleTarget(obs)` -> trả `skill_logits`, `q_values`, `win_prob`, `reason_logits`.
     - **`EvaluateJointSkillAndTarget(...)`**: lặp qua mọi kẻ địch còn sống `k ∈ [0..2]` (tối đa 3 lần, tổng thời gian `< 1.5 ms`), chọn cặp toàn cục `(k*, s*) = argmax(0.65 * q_k[s] + 0.35 * winProb_k)`.
   - Áp **Consistency Mask** lên `reason_logits` theo đúng `(gundamKind, recommendedSkillIndex, targetArmorBroken, livingCount)` trước khi chọn câu giải thích tiếng Việt -> **đảm bảo 0% xung đột Policy vs. XAI**.
   - Phát hiện thế trận sát nút (`isCloseDecision = (p1 - p2) <= 0.10f`) để HUD hiển thị trung thực cả phương án phụ.
   - Đầy đủ fallback an toàn + `Dispose()` sạch trong `OnDestroy()`.

3. **`BossSkillAdvisorController.cs`**:
   - Gắn vào trận chiến (`StoryArenaHost.cs` & `StoryBattleController.cs`).
   - Tự xác định `IsHighThreatEncounter` (Boss, Challenge, Final Domain Boss, Elite `maxHealth >= player.maxHealth * 1.35f`, hoặc `globalLevel >= 15`): tự bật khi gặp Boss/quái mạnh, ẩn mặc định ở quái thường (bật/tắt tùy ý bằng phím `[H]` hoặc nút `AI GỢI Ý`).
   - Theo dõi 6 lượt hành động gần nhất của Địch/Boss (`boss_history`) và chỉ chạy suy luận khi bắt đầu `PlayerTurn`, khi đổi mục tiêu, hoặc khi Burst/Tutorial lock thay đổi (không chạy lại mỗi frame!).
   - Bắn event `AdviceUpdated(SkillAdviceResult)` tới `StoryBattleHud`.
   - Phím **`[F4]`** mở **Bảng Telemetry Deep Advisor cho Hội đồng**: hiển thị 4 thanh xác suất Softmax đã hiệu chỉnh (`τ`), `q_values[0..3]`, `P(Win)`, số mục tiêu vừa quét (`1–3`), lý do XAI, độ trễ thực (`ms · Sentis CPU`), và **công tắc chuyển trực tiếp ONNX vs. Heuristic**!

4. **`Assets/TurnBasedBattle/AI/Scripts/Editor/SkillAdvisorVerification.cs`**:
   - Menu test `Tools/Gundam AI/Verify Skill Advisor ONNX Parity`: đọc 32 vector trong `AdvisorParityVectors.json`, chạy qua `SentisSkillAdvisorPolicy` và kiểm tra **`max|Sentis - ONNXRuntime| < 1e-4`** trên cả 4 output tensors!

---

## GIAI ĐOẠN 3 — TÍCH HỢP UX TRỰC QUAN LÊN `StoryBattleHud`

Cập nhật gọn nhẹ `StoryBattleHud.cs`, `StoryBattleHud.Layout.cs`, và `StoryEnemyOverhead.cs`:

1. **Huy hiệu phát sáng trực tiếp lên thẻ Skill được khuyên dùng (`skills[0..3]`):**
   - Trong lượt người chơi, thẻ `skills[advice.recommendedSkillIndex]` phát sáng viền Vàng-Cyan nhấp nháy + hiện badge gọn:
     - `prob >= 0.65`: **`AI MẠNH · 79%`** (Vàng-Cyan)
     - `prob < 0.65`: **`AI GỢI Ý · 54%`** (Cyan)
   - Hoàn toàn không ép buộc bấm — người chơi tự do chọn bất kỳ kỹ năng nào.
2. **Thanh Gợi Ý Chiến Thuật Gọn (`Tactical Advisor Strip`)** đặt phía trên cụm Skill (không đè `BattleTutorialCoach`, tự ẩn khi `BossDomainController.IsDomainRunning == true`):
   - Dòng 1: **`[DEEP AI] KHUYÊN DÙNG: <TÊN SKILL> [<PHÍM>] (<%>)   ·   TỶ LỆ THẮNG: <%>`**
   - Dòng 2: Lý do XAI tiếng Việt súc tích (kèm phương án 2 nếu `isCloseDecision == true`, dùng font `AuthSession.FindVietnameseFont()`).
   - Nút nhỏ góc phải bật/tắt **`[H] AI GỢI Ý`**.
3. **Chỉ báo Mục tiêu Tối ưu (`[AI NHẮM]`):**
   - Khi có ≥ 2 địch sống, hiện nhãn nhỏ **`[AI NHẮM]`** trên đầu mục tiêu `recommendedTargetIndex` trong `StoryEnemyOverhead.cs`.
4. **An toàn với Tutorial:**
   - Nhận `lockedSkillMask` từ `BattleTutorialCoach` (VD: Màn 1 Chapter 1 khóa `[4]` -> `actionMask[3] = 0f`) trước khi đưa vào mạng ONNX.

---

## GIAI ĐOẠN 4 — TIÊU CHÍ NGHIỆM THU (DEFINITION OF DONE)

1. `Assets/TurnBasedBattle/AI/Resources/GundamSkillAdvisor.onnx`, `AdvisorCalibration.json`, và `AdvisorParityVectors.json` tồn tại đầy đủ.
2. Kiểm thử **Sim-to-Real Parity** giữa `onnxruntime` (Python) và `Unity.InferenceEngine` (Sentis CPU) đạt **`max_abs_error < 1e-4`** trên toàn bộ 32 vector chuẩn.
3. Đánh giá 400 trận Boss/Elite chứng minh **Deep PPO+GRU Advisor** vượt trội rõ rệt so với `Random`, `Greedy`, và `Rule-Based`, đồng thời ECE giảm sau Temperature Calibration; xuất đủ 4 biểu đồ PNG 300 DPI.
4. `dotnet build Assembly-CSharp.csproj -v minimal` đạt **0 Error(s)** và `Unity_GetConsoleLogs(Error)` đạt **0 Error**.
5. Xác minh trực tiếp trong trận: quái thường không làm rối (`[H]` bật/tắt mượt); Boss tự kích hoạt gợi ý `(Skill*, Target*)` + lý do XAI 0% mâu thuẫn; `[F4]` hiển thị Telemetry ONNX live `< 1.5 ms`.
```
