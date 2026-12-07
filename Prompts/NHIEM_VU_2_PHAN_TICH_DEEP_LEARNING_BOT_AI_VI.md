# NHIỆM VỤ 2: PHÂN TÍCH MÔ HÌNH DEEP LEARNING CHO BOT TĂNG SỨC MẠNH SAU MỖI LEVEL MAP & MASTER PROMPT TRIỂN KHAI

> Tài liệu này phân tích chuyên sâu bài toán **AI Bot học và mạnh dần theo từng Level Map (Level 1 → 30)** gắn trực tiếp với codebase thực tế của `AR_Transformer_Gundam` (`TurnBattleManager.cs`, `CampaignDefinition.cs`, `EnemyBrain.cs`) và gói **`com.unity.ai.inference` (Unity Sentis `2.6.1`)** đã cài sẵn trong dự án.

---

## PHẦN 1: CHẨN ĐOÁN HIỆN TRẠNG BOT AI TRONG DỰ ÁN

### 1.1. Bot hiện tại đang hoạt động thế nào?
1. **Trong hệ chiến đấu chính (`Assets/TurnBasedBattle/Scripts/Runtime/TurnBattleManager.cs`, dòng 321–322)**:
   ```csharp
   bool combo = tuning.enemyCombos && PlayerTurn >= 2 && (PlayerTurn + enemy.actorId) % 2 == 0;
   BeginAction(enemy, combo ? tuning.enemyCombo : tuning.enemyStrike, BattlePhase.EnemyAction);
   ```
   - Bot hoàn toàn là **quy tắc chẵn/lẻ cố định** theo `(PlayerTurn + enemy.actorId) % 2`.
   - Bot **không biết** HP của mình/đồng đội/người chơi, **không biết** người chơi đang `Guarding` (giảm 50% sát thương), **không biết** thanh `Ultimate` của người chơi đã đạt `100` (sắp tung `EarthPrison` gây `360` sát thương toàn đội), và **không đọc** lịch sử né đòn (`BattleHitRecord`) dù hệ thống đã ghi sẵn `records`!
2. **Trong hệ `ARCombat` (`Assets/GundamLobby/ARCombat/Game/Features/Combat/Enemies/EnemyBrain.cs`, dòng 115–118)**:
   ```csharp
   if (IsRanged)
       slot = cooldown[2] == 0 && recentDamage >= 22 ? 2 : cooldown[1] == 0 ? 1 : 0;
   else
       slot = cooldown[1] == 0 && distance > 2.8f ? 1 : cooldown[2] == 0 ? 2 : 0;
   ```
   - Là **if-else heuristic 3 nhánh cứng**, không thích nghi theo lối đánh hay cấp độ màn chơi.
3. **Trong hệ Chiến dịch 30 màn (`Assets/CampaignSystem/Scripts/Runtime/CampaignDefinition.cs`, dòng 37–39)**:
   - Ngay cả khi bật chế độ `CampaignCombatMode.Progressive`, độ khó mới dừng ở **Stat Scaling tuyến tính** (tăng số lượng địch `1 → 2 → 3`, nhân hệ số `Health` và `Damage`).
   - **Hệ quả**: Người chơi càng lên map cao (Volcano, Orbital Frontier, Boss màn 05) chỉ cảm thấy bot *"trâu hơn và đánh đau hơn"* chứ **không cảm thấy bot thông minh hơn, phối hợp tốt hơn hay biết bắt bài mình**.

### 1.2. Tại sao đồ án có lợi thế đặc biệt để triển khai Deep Learning ngay lập tức?
- Trong `Packages/manifest.json` của dự án **đã cài sẵn `"com.unity.ai.inference": "2.6.1"` (Unity Inference Engine / Sentis)**.
- Đây là engine suy luận mạng nơ-ron (chạy định dạng chuẩn **`.onnx`**) tích hợp trực tiếp trong Unity 6, chạy offline trên **CPU / Burst / GPU Compute Shader** ở cả PC và Android mà **không cần server Python bên ngoài** lúc chơi!
- Vì game là **đánh theo lượt (Turn-Based)**, Bot chỉ cần gọi suy luận **1 lần duy nhất mỗi lượt địch** (vài giây mới chạy 1 lần, không phải 60 FPS) → độ trễ **< 0,5 ms/lượt**, hầu như **0% ảnh hưởng FPS**!

---

## PHẦN 2: MÔ HÌNH HÓA BÀI TOÁN DƯỚI DẠNG MARKOV DECISION PROCESS (MDP)

Để bất kỳ mô hình Deep Learning / Deep RL nào làm Bot mạnh lên thực sự, trước hết phải thiết kế **Không gian Trạng thái ($S$)**, **Không gian Hành động ($A$)** và **Hàm Phần thưởng ($R$)** chuẩn theo cơ chế của `TurnBasedBattle`.

### 2.1. Không gian Trạng thái — State Vector $s_t \in \mathbb{R}^{32}$ (chuẩn hóa về $[0, 1]$)

| Nhóm đặc trưng | Số chiều | Các biến thực tế đọc từ `TurnBattleManager` & `CampaignMission` |
| --- | :-: | --- |
| **1. Thông số Player** | 6 | `playerHP / maxHP`, `Ultimate / 100`, `isGuarding` (0/1), `skillReady` (0/1), `turnsUntilSkill / 3`, `easyDodge` (0/1) |
| **2. Thông số Bot hiện tại & Đội hình 1v3** | 9 | `selfHP / maxHP`, `selfSlotId / 2`, `selfComboCooldown`, `selfGuardCooldown`, `ally1HP / maxHP`, `ally2HP / maxHP`, `livingEnemies / 3`, `isCommanderBoss` (0/1), `turnNorm = min(PlayerTurn/20, 1)` |
| **3. Thống kê thói quen Player (từ `records`)** | 6 | `dodgeRateLast5Hits`, `earlyPressRate` (bấm `QUÁ SỚM`), `latePressRate` (bấm `QUÁ MUỘN`), `guardFrequency`, `skillUsageRate`, `earthPrisonReadyRisk` |
| **4. Ngữ cảnh Map & Cấp độ (Conditioning)** | 11 | **`difficultyNorm = levelGlobal / 30f`** ($1/30 \to 30/30$), `regionDifficulty`, `combatMode`, **`biomeOneHot[6]`** (`street-city`, `warehouse`, `desert`, `harbor`, `volcano`, `orbital`), `isZeroGravity` (0/1), `squadSynergyFlag` (0/1) |

> **Điểm mấu chốt**: Nhờ đưa trực tiếp `difficultyNorm = levelGlobal / 30` và `Thống kê thói quen né đòn của Player` vào vector trạng thái, **một mô hình ONNX duy nhất** có thể học và thể hiện hành vi khác biệt rõ rệt từ Màn 01 đến Màn 30!

### 2.2. Không gian Hành động Chiến thuật — Action Space $A$ (6 hành động rời rạc + Action Masking)

Nếu Bot chỉ có 2 đòn (`EnemyStrike` và `EnemyCombo`) thì ngay cả mạng nơ-ron sâu nhất cũng không có đủ chiều sâu chiến thuật để thể hiện sự thông minh. Do đó cần mở rộng `BattleActionKind` cho Bot lên **6 hành động chiến thuật** (tái sử dụng animation hiện có, chỉ thay đổi nhịp timing / VFX / thuộc tính):

| ID | Hành động Bot | Bản chất chiến thuật & Tương tác với Player | Cooldown |
| :-: | --- | --- | :-: |
| `0` | **`QuickStrike`** (`EnemyStrike`) | Đòn cận chiến chuẩn 1 hit, áp lực cơ bản | 0 |
| `1` | **`HeavyCombo`** (`EnemyCombo`) | Đòn bắn liên xạ đa hit tại chỗ — ép người chơi phải né nhiều nhịp liên tiếp | 2 lượt |
| `2` | **`DelayedFeint`** *(Đòn nhử trễ nhịp)* | Giả động tác chém nhưng kéo trễ cửa sổ `open/close` thêm `0.28s–0.45s` — **khắc chế người chơi hay bấm `Space` sớm (`earlyPressRate` cao)** | 2 lượt |
| `3` | **`GuardBreakShot`** *(Xuyên giáp)* | Gây sát thương cao gấp `1.5×` nếu Player đang `Guarding`, nhưng sát thương thường thấp hơn `QuickStrike` — **bắt bài Player lạm dụng phím `3` (Guard)** | 2 lượt |
| `4` | **`TacticalGuard`** *(Phòng thủ chiến thuật)* | Giảm `50%` sát thương nhận vào trong lượt tiếp theo của Player — **cực kỳ hiệu quả khi Player vừa đầy `Ultimate = 100` (chống bị `EarthPrison` quét sạch!)** | 3 lượt |
| `5` | **`SquadOverdrive / FocusOrder`** *(Phối hợp 1v3 / Boss)* | Chỉ mở ở trận 1v2/1v3 hoặc Boss màn 05: buff `+25%` sát thương cho đồng đội đánh sau trong cùng lượt hoặc đánh đòn tốc độ cao | 3 lượt |

> **Action Masking**: Những hành động đang hồi chiêu (`cooldown > 0`) hoặc chưa mở ở Level thấp (ví dụ Level 1–5 khóa `DelayedFeint` & `SquadOverdrive`) được gán logit $= -\infty$ trước lớp Softmax, đảm bảo Bot **không bao giờ chọn hành động bất hợp lệ**.

### 2.3. Hàm Phần thưởng — Reward Function $R(s_t, a_t, s_{t+1})$

$$R_t = R_{\text{dmg}} + R_{\text{tactic}} + R_{\text{anti-spam}} + R_{\text{terminal}}$$

- **$R_{\text{dmg}} = +1.0 \times \frac{\text{damageDealt}}{\text{playerMaxHP}} - 0.6 \times \frac{\text{damageTaken}}{\text{teamMaxHP}}$**: khuyến khích tối ưu trao đổi máu.
- **$R_{\text{tactic}}$**:
  - `+0.25` nếu dùng `GuardBreakShot` trúng lúc Player đang `Guarding`.
  - `+0.30` nếu dùng `TacticalGuard` đúng lượt trước khi Player tung `EarthPrison` hoặc `Skill`.
  - `+0.20` nếu `DelayedFeint` đánh trúng Player (Player bấm né sớm/trượt).
  - `-0.15` nếu đòn của Bot bị Player né hoàn hảo (`DodgeOutcome.Dodged` — tránh tặng thêm `dodgeGain` cho thanh Ultimate của Player!).
- **$R_{\text{anti-spam}} = -0.10$** nếu Bot lặp lại cùng 1 hành động 3 lượt liên tiếp (tránh lối chơi nhàm chán).
- **$R_{\text{terminal}}$**: `+2.0` nếu Bot thắng, `-2.0` nếu Bot thua.

---

## PHẦN 3: PHÂN TÍCH CHUYÊN SÂU GREEDY, ALPHAZERO & SO SÁNH 6 MÔ HÌNH AI/DEEP LEARNING CHO BOT

### 3.1. Phân tích sâu: Greedy (Thuật toán Tham lam) & Deep $\varepsilon$-Greedy
- **Greedy thuần (Myopic / Heuristic Greedy)**:
  - Ở mỗi lượt, Bot đánh giá điểm tức thời của từng hành động $a \in A$ (ví dụ sát thương kỳ vọng 1 bước) rồi chọn:
    $$a^* = \arg\max_{a \in A_{\text{valid}}} \text{Score}_{\text{immediate}}(s_t, a)$$
  - **Ưu điểm**: Cực đơn giản, độ phức tạp $O(|A|)$, độ trễ gần như `0 ms`, dễ giải thích.
  - **Nhược điểm chí mạng cho bài toán 30 Level**:
    1. **Thiển cận (Myopic)**: Chỉ nhìn lợi ích ngay lượt này — ví dụ luôn chọn đòn gây sát thương cao nhất kể cả khi Player vừa đủ `100% Ultimate` (lẽ ra phải bật `TacticalGuard` để sống sót qua `EarthPrison` gây `360 dmg`).
    2. **Không tự học được chiến thuật phối hợp 1v3** và **không tự học cách đọc vị nhịp né** của người chơi.
    3. **Khó chia 30 bậc độ khó mượt**: Đánh gần như rập khuôn một kiểu ở mọi màn.
- **Deep Q-Greedy / $\varepsilon$-Greedy (Kết hợp Greedy với Deep Q-Network — DQN)**:
  - Thay vì dùng công thức điểm thủ công, mạng Deep học **giá trị kỳ vọng dài hạn $Q_\theta(s_t, a)$** (tính cả sát thương nhiều lượt sau & khả năng thắng trận).
  - Sau đó áp dụng chiến lược **$\varepsilon$-Greedy theo Level $L$**:
    - Với xác suất $1 - \varepsilon(L)$: chọn **Greedy** $a = \arg\max_a Q_\theta(s_t, a)$.
    - Với xác suất $\varepsilon(L)$: chọn ngẫu nhiên một hành động hợp lệ (giảm dần $\varepsilon$ từ `0.45` ở Level 1 xuống `0.02` ở Level 30).
  - **Vai trò lý tưởng trong Đồ án**:
    - Dùng **Heuristic Greedy** làm **Baseline chuẩn** để so sánh đối chứng trước Hội đồng (*Rule-Based Modulo cũ* vs *Heuristic Greedy* vs *Deep RL / AlphaZero*).
    - Dùng **$\varepsilon$-Greedy / Boltzmann trên DQN** như một phương án Deep Learning nhẹ, cực dễ trực quan hóa giá trị $Q(s,a)$ của từng chiêu!

### 3.2. Phân tích sâu: AlphaZero (MCTS + Policy-Value Deep Network) áp dụng cho Deep Bot
- **Kiến trúc AlphaZero áp dụng cho `TurnBasedBattle`**:
  - Gồm **1 mạng nơ-ron 2 đầu** $f_\theta(s_t) = (\mathbf{p}, v)$:
    - **Policy Head $\mathbf{p} \in \mathbb{R}^6$**: dự đoán phân bố xác suất tiên nghiệm (prior) cho 6 hành động chiến thuật.
    - **Value Head $v \in [-1, 1]$**: ước lượng xác suất đội Bot thắng trận từ trạng thái $s_t$.
  - Kết hợp **Monte Carlo Tree Search (MCTS)** dùng công thức chọn nhánh **PUCT**:
    $$a^* = \arg\max_{a \in A_{\text{valid}}} \left( Q(s, a) + c_{\text{puct}} \cdot P(s, a) \cdot \frac{\sqrt{\sum_b N(s, b)}}{1 + N(s, a)} \right)$$
  - **Lợi thế ĐỘC NHẤT của AlphaZero cho bài toán "Bot mạnh dần sau mỗi Level Map (1 → 30)"**:
    - Chỉ cần huấn luyện **1 model ONNX duy nhất**, nhưng có thể **tăng trực tiếp "độ sâu suy nghĩ" (số vòng mô phỏng cây MCTS $N_{\text{sim}}(L)$)** sau mỗi Level Map mà không cần train 30 model riêng!
      - **Level 1–5 (City Street)**: $N_{\text{sim}} = 0$ (chỉ lấy Policy raw + nhiệt độ cao, không nhìn trước).
      - **Level 6–10 (Warehouse)**: $N_{\text{sim}} = 10$ (nhìn trước ~1 lượt).
      - **Level 11–15 (Desert)**: $N_{\text{sim}} = 25$ (nhìn trước ~2 lượt, bắt đầu nhận ra nguy cơ `EarthPrison`).
      - **Level 16–20 (Sunken Harbor)**: $N_{\text{sim}} = 50$ (tính toán phối hợp đội hình 1v2/1v3).
      - **Level 21–25 (Volcano)**: $N_{\text{sim}} = 90$ (tính toán chuỗi nhiều lượt, tối ưu cooldown).
      - **Level 26–30 & Boss (Orbital Frontier)**: $N_{\text{sim}} = 160$ (nhìn sâu 3–5 lượt, ra quyết định gần tối ưu tuyệt đối!).
    - **Học bằng Self-Play**: Không cần viết tay bộ script Player mẫu phức tạp — hai mạng tự đấu với nhau hàng trăm nghìn trận để tự khám phá chiến thuật tối ưu (ví dụ tự phát hiện combo `SquadOverdrive` + `GuardBreakShot` và tự biết phòng thủ trước `EarthPrison`).
- **2 Thách thức thực tế của AlphaZero trong `AR_Transformer_Gundam` & Cách giải quyết (ăn điểm phản biện!)**:
  1. **Game có yếu tố ngẫu nhiên (Timing Dodge bằng phím `Space`)**: AlphaZero gốc thiết kế cho game thông tin hoàn hảo & tất định (Cờ Vua, Cờ Vây). Trong Gundam, đòn đánh của Bot có thể bị người chơi né thành công!
     - **Cách khắc phục — Expectimax-AlphaZero (Chance Nodes)**: Chèn thêm nút xác suất `Chance Node` vào cây MCTS sử dụng đúng tỷ lệ né thực tế $\hat{p}_{\text{dodge}}$ của người chơi ước lượng từ `BattleHitRecord` (phân riêng theo `QuickStrike`, `HeavyCombo`, `DelayedFeint`). Khi đó MCTS tự tính được kỳ vọng sát thương thực tế trước mặt chính người chơi đó!
  2. **Chi phí suy luận (Inference Latency) khi gọi MCTS trong Unity**:
     - Mỗi lượt của Bot cần chạy $N_{\text{sim}}$ bước mở rộng cây; nếu gọi mạng ONNX `160` lần tuần tự mất khoảng `25–50 ms`.
     - **Cách khắc phục trong Unity 6 (`com.unity.ai.inference 2.6.1`)**:
       - Vì game là **Turn-Based**, có khoảng nghỉ chuyển lượt `~0.3–0.5s` trước khi Bot bắt đầu chạy tới tấn công. Ta chạy MCTS theo **Batched Coroutine** (mỗi frame mở rộng `16–20` mô phỏng, mất `< 3 ms/frame`, hoàn tất sau 8–10 frame = ~0.15 giây) → **60 FPS hoàn toàn mượt mà, không hề khựng hình trên cả PC lẫn Android!**

### 3.3. Bảng so sánh định lượng 6 Phương pháp / Mô hình cho Bot

| Tiêu chí | 1. **Heuristic Greedy** *(Baseline)* | 2. **Dueling Double DQN** *($\varepsilon$-Greedy / Boltzmann)* | 3. **Difficulty-Conditioned PPO** *(Actor-Critic MLP)* | 4. **PPO + GRU Opponent Encoder** *(Recurrent RL)* | 5. **Expectimax-AlphaZero** *(MCTS + Policy-Value Net)* | 6. **Decision Transformer** *(Offline Sequence RL)* |
| --- | --- | --- | --- | --- | --- | --- |
| **Bản chất** | Chọn hành động điểm tức thời cao nhất (1 bước) | Học $Q_\theta(s,a)$ dài hạn + chọn $\varepsilon$-Greedy | Học trực tiếp $\pi_\theta(a \mid s, d)$ + Action Masking | PPO + GRU mã hóa chuỗi 6 lượt hành vi Player | MCTS (có Chance Node né đòn) + mạng 2 đầu $(\mathbf{p}, v)$ | Transformer học từ log trận đấu có sẵn |
| **Độ thông minh chiến thuật 1v1 / 1v3** | Thấp (5/10) — thiển cận, dễ bị bắt bài | Cao (8.5/10) — nhìn dài hạn, hợp 6 hành động | Rất cao (9.2/10) — ổn định, hỗ trợ 1v3 tốt | **Xuất sắc (9.7/10)** — đọc vị nhịp né & Guard | **Xuất sắc (9.6/10)** — nhìn trước 3–5 lượt bằng cây tìm kiếm | Trung bình (6.5/10) — phụ thuộc dữ liệu log |
| **Tăng sức mạnh qua 30 Level** | Kém — gần như 1 kiểu đánh duy nhất | Tốt — giảm $\varepsilon(L)$ hoặc $\tau(L)$ | Rất mượt — $d=L/30$ + $\tau(L)$ + Curriculum | Rất mượt — mở dần $\alpha(L)$ bắt bài + $\tau(L)$ | **Tự nhiên nhất** — tăng số vòng suy nghĩ $N_{\text{sim}}(L): 0 \to 160$ | Khó kiểm soát chính xác theo từng màn |
| **Xử lý yếu tố Né đòn (`Space`)** | Không thích nghi | Thích nghi qua thống kê trong state | Thích nghi qua thống kê trong state | **Tốt nhất** (GRU nhớ chuỗi nhịp né) | Tốt nếu dùng **Expectimax Chance Nodes** ($\hat{p}_{\text{dodge}}$) | Phụ thuộc dữ liệu người chơi thật |
| **Thời gian huấn luyện** | `0` (viết luật tay) | ~20–45 phút | ~15–40 phút | ~45–90 phút | ~2–5 giờ (Self-Play MCTS trên Python) | ~1–3 giờ + công thu thập dataset |
| **Kích thước `.onnx` & Độ trễ Sentis** | Không cần model (`~0 ms`) | ~150 KB (`< 0.2 ms`) | ~150 KB (`< 0.2 ms`) | ~350 KB (`< 0.5 ms`) | ~300 KB (`~15–45 ms` chia coroutine ~3 ms/frame) | 5–30 MB (`5–20 ms`) |
| **Giá trị Học thuật trước Hội đồng** | Chuẩn để làm **Baseline đối chứng** | Cao — kinh điển, dễ vẽ $Q$-values | Rất cao — chuẩn Unity ML-Agents | **Đỉnh cao (9.5–10)** — giải quyết trúng bài toán bắt bài | **Đỉnh cao (9.5–10)** — tự học Self-Play + scale trí tuệ theo $N_{\text{sim}}(L)$ | Rủi ro bị hỏi về thiếu dữ liệu thật |

### 3.4. Kết luận: Nên chọn mô hình nào để làm Đồ án?

Tùy vào hướng nhấn mạnh khi bảo vệ trước Hội đồng, có **2 phương án xuất sắc nhất** (cả 2 đều lấy **Heuristic Greedy** và **Rule-Based Modulo cũ** làm Baseline đối chứng):

- **Phương án A (Khuyến nghị mạnh nhất nếu ưu tiên tốc độ train nhanh + bắt bài nhịp né người thật)**:
  - **`Difficulty-Conditioned PPO + GRU Opponent Encoder`**
  - Chạy **1 forward pass duy nhất (< 0.5 ms)** qua `com.unity.ai.inference 2.6.1`, tự đọc chuỗi 6 lượt của người chơi để tung `DelayedFeint` phá thói quen né sớm, tăng độ khó mượt qua 30 Level bằng $\tau(L) + \alpha(L)$.
- **Phương án B (Khuyến nghị mạnh nhất nếu Hội đồng thích AlphaZero / Tree Search / Self-Play)**:
  - **`Expectimax-AlphaZero-lite` (Dual-Head Policy-Value MLP/ResNet nhỏ + MCTS có Chance Node)**
  - Điểm cực thuyết phục: **1 model ONNX duy nhất** nhưng ở Level 1 Bot chỉ nghĩ `0` bước, Level 15 nghĩ `25` bước, Level 30 Boss nghĩ `160` bước (chạy coroutine chia frame mượt 60 FPS) — trực quan hóa được cả **cây suy nghĩ & tỷ lệ thắng dự đoán $v(s)$** ngay trên Debug HUD khi demo!
- **Phương án C (So sánh thực nghiệm đầy đủ cho báo cáo khoa học — điểm tuyệt đối)**:
  - Giữ chung 1 **Headless Battle Simulator** và so sánh cùng lúc **4 chính sách Bot** trên 30 Level:
    1. `RuleBasedModulo` *(Bot cũ trong `TurnBattleManager.cs`)*
    2. `HeuristicGreedy` *(Thuật toán tham lam 1 bước)*
    3. `PPO_GRU` *(Deep RL đọc vị chuỗi)*
    4. `AlphaZero_Expectimax` *(Deep Policy-Value + MCTS tăng $N_{\text{sim}}$ theo Level)*
  - Khi đưa bảng/biểu đồ tỷ lệ thắng & điểm chiến thuật của 4 mô hình qua Level `1 → 30` lên slide, đồ án sẽ có tính học thuật và thực nghiệm cực kỳ chặt chẽ!

---

## PHẦN 4: CƠ CHẾ "BOT MẠNH LÊN SAU MỖI LEVEL MAP" (PROGRESSIVE INTELLIGENCE 3 TẦNG)

Để người chơi cảm nhận rõ sự tiến hóa qua **6 khu vực × 5 màn = 30 Level** (và không bị cảm giác "chỉ nhân máu/công cho trâu"), ta kết hợp **3 tầng tăng tiến đồng bộ**:

### Tầng 1 — Tăng trí thông minh chiến thuật bằng Boltzmann Temperature Annealing & Curriculum
Với đầu ra logits $\mathbf{z} = f_\theta(s_t, d_L)$ từ mô hình ONNX (đã áp Action Mask), xác suất chọn hành động tại Level $L \in [1..30]$ được tính bởi:

$$P(a \mid s_t, L) = \frac{\exp\!\left(z_a / \tau(L)\right)}{\sum_{k \in A_{\text{valid}}} \exp\!\left(z_k / \tau(L)\right)}$$

Trong đó nhiệt độ $\tau(L)$ giảm mượt theo hàm mũ theo số thứ tự màn $L$:

$$\tau(L) = \tau_{\min} + (\tau_{\max} - \tau_{\min}) \cdot e^{-\lambda (L - 1)}$$

*(Ví dụ: $\tau_{\max} = 2.0,\ \tau_{\min} = 0.15,\ \lambda = 0.10$)*:
- **Map 1 (`Street City`, Level 1–5)**: $\tau \approx 2.0 \to 1.35$ — phân bố xác suất phẳng, Bot đánh cơ bản, đôi lúc chọn nước đi chưa tối ưu để người chơi làm quen cơ chế né đòn.
- **Map 2–3 (`Warehouse`, `Desert`, Level 6–15)**: $\tau \approx 1.15 \to 0.60$ — Bot bắt đầu biết chọn `GuardBreakShot` khi thấy Player bật `Guard`, biết giữ `HeavyCombo` đúng lúc.
- **Map 4–5 (`Sunken Harbor`, `Volcano`, Level 16–25)**: $\tau \approx 0.50 \to 0.25$ — Bot đánh gần như tối ưu, biết bật `TacticalGuard` khi thanh `Ultimate` của Player chạm 100%, biết phối hợp đội hình 1v2 / 1v3 (`SquadOverdrive`).
- **Map 6 (`Orbital Frontier`, Level 26–30 & Boss Màn 05)**: $\tau \approx 0.22 \to 0.15$ — gần như `argmax` tối ưu tuyệt đối, kết hợp tối đa nhánh bắt bài!

### Tầng 2 — Mở khóa dần Khả năng Đọc vị Người chơi (Opponent-Awareness Gating $\alpha(L)$)
Ta nhân vector đầu ra của nhánh GRU Opponent Encoder với hệ số cổng $\alpha(L) = \text{clamp}\!\left(\frac{L - 10}{15}, 0, 1\right)$:
- **Level 1–10**: $\alpha(L) = 0$ → Bot không dùng hành vi bắt bài (`DelayedFeint` bị ẩn bởi Action Mask).
- **Level 11–20**: $\alpha(L) \in (0, 0.67]$ → Mở khóa `DelayedFeint`; nếu Player có tỷ lệ bấm `QUÁ SỚM` > 40% trong `BattleHitRecord`, Bot tăng xác suất tung đòn trễ nhịp.
- **Level 21–30**: $\alpha(L) \to 1.0$ → Bot phản ứng sắc bén với cả thói quen né, thói quen Guard và chu kỳ hồi Skill của Player.

### Tầng 3 — Kết hợp Stat Scaling & Dynamic Difficulty Adjustment (DDA — Chống gây nản)
- Kết hợp nhẹ với `CampaignMission.Progressive` (mở dần 1v1 → 1v2 → 1v3, HP/ATK tăng nhẹ theo vùng `region.difficulty`, thay vì nhân quá tay).
- **Cơ chế DDA an toàn (Online Micro-Adjustment)**:
  - Nếu người chơi thua liên tiếp **2 lần** ở cùng 1 màn → tạm tăng $\tau$ thêm `+0.25` (Bot nới lỏng nhẹ tay trong lần Retry) để giữ trải nghiệm cuốn hút (Flow State).
  - Nếu người chơi thắng liên tiếp **3 màn không mất quá 30% HP** → giảm $\tau$ đi `-0.10` (Bot thử thách hơn).

### Bảng tiến hóa sức mạnh Bot qua 6 Chiến trường (30 Level)

| Vùng (Level) | Chiến trường | Đội hình | Bộ kỹ năng mở khóa | Nhiệt độ $\tau(L)$ | Gating bắt bài $\alpha(L)$ | Hành vi nổi bật của Bot |
| --- | --- | :-: | --- | :-: | :-: | --- |
| **Vùng 1 (1–5)** | City Street | 1v1 | `QuickStrike`, `HeavyCombo` | `2.00 → 1.35` | `0.00` | Đánh trực diện, dễ đoán nhịp né để hướng dẫn người chơi |
| **Vùng 2 (6–10)** | Warehouse | 1v1 → 1v2 | + `GuardBreakShot` | `1.20 → 0.85` | `0.00` | Biết phản ứng khi người chơi giữ Guard liên tục |
| **Vùng 3 (11–15)** | Desert Outpost | 1v2 | + `TacticalGuard` | `0.80 → 0.55` | `0.07 → 0.33` | Biết thủ khi Player đầy 100% Ultimate (chống Earth Prison) |
| **Vùng 4 (16–20)** | Sunken Harbor | 1v2 → 1v3 | + `DelayedFeint` | `0.52 → 0.35` | `0.40 → 0.67` | Bắt đầu tung đòn nhử trễ nhịp phá thói quen bấm `Space` sớm |
| **Vùng 5 (21–25)** | Volcanic Caldera | 1v3 | + `SquadOverdrive` (Full 6) | `0.33 → 0.23` | `0.73 → 1.00` | Phối hợp 3 bot: 1 bot buff/phá Guard, 2 bot dồn sát thương |
| **Vùng 6 (26–30)** | Orbital Frontier | 1v3 + Boss | Full 6 + Boss Commander | `0.22 → 0.15` | `1.00` | Tối ưu chiến thuật gần tuyệt đối, đọc vị toàn diện chuỗi đánh |

---

## PHẦN 5: KIẾN TRÚC TRIỂN KHAI THỰC TẾ TRONG UNITY 6 (`com.unity.ai.inference 2.6.1`)

```mermaid
flowchart LR
    subgraph OFFLINE["1. Huấn luyện Offline (Python · PyTorch / CleanRL)"]
        SIM["Headless TurnBattle Simulator<br/>(Tái hiện chính xác luật TurnBattleManager.cs<br/>tốc độ ~50.000 lượt/giây)"] --> BOTPOOL["Tập 4 Player Bots đa phong cách<br/>(Random · Aggressive · Guard-Heavy · Dodge-Master)"]
        BOTPOOL --> TRAIN["Train PPO + GRU + Action Masking<br/>+ Difficulty Conditioning d ∈ [0,1]"]
        TRAIN --> ONNX["Export ONNX (opset 15)<br/>GundamBotPolicy_v1.onnx (~250 KB)"]
    end
    subgraph UNITY["2. Suy luận Realtime trong Unity 6 (Offline trên PC & Android)"]
        ONNX --> SENTIS["Unity Inference Engine<br/>com.unity.ai.inference 2.6.1<br/>(BackendType.CPU / GPUCompute)"]
        STATE["BattleStateExtractor.cs<br/>Đọc TurnBattleManager + BattleHitRecord<br/>→ Tensor(1, 32) + History(1, 6, 6)"] --> SENTIS
        SENTIS --> TEMP["Temperature Scaling τ(Level)<br/>+ Action Masking + DDA"]
        TEMP --> MGR["TurnBattleManager.NextEnemy()<br/>Thực thi hành động & VFX"]
    end
```

### Vị trí tích hợp sạch trong mã nguồn dự án (không phá vỡ kiểm thử cũ)
- **`Assets/TurnBasedBattle/AI/`** *(thư mục mới độc lập)*:
  - `Models/GundamBotPolicy.onnx`: file model ONNX xuất từ PyTorch.
  - `Scripts/Runtime/IBotDecisionPolicy.cs`: interface chuẩn cho mọi chính sách Bot (`RuleBasedFallbackPolicy` & `SentisDeepBotPolicy`), đảm bảo nếu thiếu file `.onnx` game tự fallback mượt về logic cũ.
  - `Scripts/Runtime/BattleStateExtractor.cs`: trích xuất vector trạng thái 32 chiều & lịch sử 6 lượt của Player từ `TurnBattleManager` và `records` (`BattleHitRecord`).
  - `Scripts/Runtime/SentisDeepBotPolicy.cs`: nạp `ModelAsset` bằng `Unity.InferenceEngine` (`Worker`, `Tensor<float>`), chạy suy luận 1 lần/lượt, áp `ActionMask` + `Temperature(levelGlobal)` + `DDA` → trả về hành động tối ưu.
  - `Scripts/Editor/BotAiEvaluationTests.cs`: chạy mô phỏng 300 trận tự động (100 trận ở Level 1, 100 trận ở Level 15, 100 trận ở Level 30) xuất bảng thống kê **Tỷ lệ thắng của Bot, Tỷ lệ phá Guard, Tỷ lệ dùng TacticalGuard trước EarthPrison, Thời gian suy luận trung bình (ms)** để đưa thẳng vào báo cáo & slide bảo vệ!
- **`TurnBattleManager.cs`** (chỉ thay thế đúng 2 dòng trong `NextEnemy()` tại dòng 321–322 để gọi `botPolicy.ChooseAction(this, enemy)` thay cho biểu thức modulo cố định!).

---

## PHẦN 6: MASTER PROMPT CHI TIẾT ĐỂ TRIỂN KHAI DEEP LEARNING BOT AI (COPY-PASTE READY)

```markdown
Bạn là kỹ sư Machine Learning & Unity 6 Gameplay AI chuyên về Deep Reinforcement Learning (PyTorch) và Unity Inference Engine (Sentis `com.unity.ai.inference 2.6.1`).

Hãy thiết kế và triển khai hoàn chỉnh hệ thống **Deep Learning Progressive Bot AI** cho dự án Unity `D:\AR_Transformer_Gundam` sao cho Bot tự động tăng trí thông minh, khả năng phối hợp 1v3 và khả năng bắt bài người chơi qua **30 level map (6 khu vực × 5 màn)** trong `CampaignSystem` & `TurnBasedBattle`.

### 1. Ràng buộc kỹ thuật dự án bắt buộc tuân thủ:
- Unity `6000.5.8f1`, URP `17.5.0`, gói **`com.unity.ai.inference` (`2.6.1`)** đã cài sẵn trong `Packages/manifest.json`.
- Không được làm hỏng 15 Build Scenes và toàn bộ bộ kiểm thử hiện có (`TurnBasedBattle`, `CampaignSystem`).
- Luôn có cơ chế **Fallback** về `RuleBasedBotPolicy` nếu chưa gán file `.onnx` hoặc khi chạy ở chế độ `PresentationPreview`.
- Suy luận phải chạy hoàn toàn **offline trên thiết bị** qua `Unity.InferenceEngine.Worker` (`BackendType.CPU`), độ trễ < 1 ms/lượt, không rò rỉ bộ nhớ `Tensor` (luôn `Dispose()` trong `OnDestroy()`).

### 2. Kiến trúc mô hình cần xây dựng:
- **Mô hình**: `Difficulty-Conditioned PPO + GRU Opponent Encoder` (PyTorch, export ONNX opset 15).
  - Input 1 `state`: `float[1, 32]` (HP/Ultimate/Guard/Cooldown Player & đội hình 3 Bot, thống kê tỷ lệ né/bấm sớm/bấm muộn từ `BattleHitRecord`, `difficultyNorm = level/30`, one-hot 6 vùng bản đồ).
  - Input 2 `opp_history`: `float[1, 6, 6]` (6 lượt gần nhất của Player).
  - Input 3 `action_mask`: `float[1, 6]` (`1` = hợp lệ, `0` = đang cooldown hoặc khóa theo level).
  - Output 1 `logits`: `float[1, 6]` tương ứng 6 hành động: `0=QuickStrike`, `1=HeavyCombo`, `2=DelayedFeint`, `3=GuardBreakShot`, `4=TacticalGuard`, `5=SquadOverdrive`.
  - Output 2 `value`: `float[1, 1]` (State value $V(s)$ dùng cho debug HUD & báo cáo đồ án).
- **Cơ chế tăng sức mạnh mượt qua 30 Level**:
  1. Áp Action Mask mở khóa dần kỹ năng theo từng vùng (Vùng 1: 2 chiêu → Vùng 5–6: đủ 6 chiêu).
  2. Boltzmann Temperature Annealing $\tau(L) = 0.15 + 1.85 \cdot e^{-0.10(L-1)}$ kết hợp hệ số gating GRU $\alpha(L) = \text{clamp}((L-10)/15, 0, 1)$.
  3. Dynamic Difficulty Adjustment (DDA): thua 2 lần liên tiếp cùng màn tự tăng $\tau$ thêm `+0.25`; thắng áp đảo 3 trận liên tiếp giảm $\tau$ đi `-0.10`.

### 3. Hãy thực hiện lần lượt theo 4 Phase (mỗi Phase đều có kiểm chứng định lượng):

- **Phase 1 — Headless Python Battle Simulator (`Tools/BotAI/sim_env.py`)**:
  - Tái hiện chính xác luật chiến đấu từ `Assets/TurnBasedBattle/Scripts/Runtime/TurnBattleManager.cs` và `BattleDefinition.cs` (HP, Guard 50%, Ultimate gain khi đánh/né/trúng đòn, EarthPrison 360 dmg, 1v1/1v2/1v3, 6 hành động Bot).
  - Xây dựng 4 tác nhân Player giả lập để huấn luyện không bị overfit: `CasualPlayer`, `AggressivePlayer`, `GuardHeavyPlayer`, `DodgeMasterPlayer` (mô phỏng xác suất bấm sớm/đúng nhịp/muộn khi gặp `DelayedFeint`).
  - Viết unit test xác minh simulator đạt tốc độ >= 10.000 bước/giây.

- **Phase 2 — Huấn luyện & Xuất ONNX so sánh đa mô hình (`Tools/BotAI/train_ppo.py`, `train_alphazero.py`, `eval_baselines.py`, `export_onnx.py`)**:
  - Cài đặt 2 Baseline đối chứng: `RuleBasedModulo` (đúng logic cũ của `TurnBattleManager.cs`) và **`HeuristicGreedy` (thuật toán tham lam 1 bước + biến thể $\varepsilon$-Greedy)**.
  - Triển khai **Phương án chính (`PPO + GRU` với GAE, clip `0.2`, action masking)** và **Phương án mở rộng (`Expectimax-AlphaZero-lite`: Dual-Head Policy-Value Net + MCTS có Chance Node theo $\hat{p}_{\text{dodge}}$, scale $N_{\text{sim}}(L)$ từ `0 → 160` theo Level 1 → 30)**.
  - Lưu biểu đồ so sánh quá trình học & đối chứng 4 mô hình (*Modulo* vs *Greedy* vs *PPO+GRU* vs *Expectimax-AlphaZero*) theo Level 1 / 10 / 20 / 30 vào `Tools/BotAI/Reports/`.
  - Xuất model ONNX sang `Assets/TurnBasedBattle/AI/Models/GundamBotPolicy.onnx` (và `GundamAlphaZeroNet.onnx` nếu bật chế độ MCTS) và xác minh sai số giữa PyTorch và `onnxruntime` `< 1e-5`.

- **Phase 3 — Tích hợp Unity Inference Engine (`Assets/TurnBasedBattle/AI/Scripts/Runtime/`)**:
  - Tạo `IBotDecisionPolicy.cs`, `BattleStateExtractor.cs`, `RuleBasedBotPolicy.cs`, `GreedyBotPolicy.cs`, `SentisPpoGruBotPolicy.cs`, `SentisAlphaZeroMctsPolicy.cs` (chạy MCTS chia frame bằng Coroutine để giữ 60 FPS) và `BotAiTelemetry.cs`.
  - Mở rộng `BattleActionKind` / `BattleTuning` hỗ trợ thêm 4 hành động chiến thuật (`DelayedFeint`, `GuardBreakShot`, `TacticalGuard`, `SquadOverdrive`) tái sử dụng animation & VFX hiện có.
  - Gắn `IBotDecisionPolicy` vào `TurnBattleManager.NextEnemy()` và truyền `levelGlobal` + `regionId` từ `CampaignBattleBridge.cs` & `BattleController.cs` (AI Skirmish).
  - Thêm chế độ Debug Overlay (phím `F3`) cho phép đổi nóng giữa *Rule-Based / Greedy / PPO+GRU / AlphaZero-MCTS* ngay trong trận, đồng thời hiển thị xác suất 6 hành động, nhiệt độ $\tau(L)$ / số vòng MCTS $N_{\text{sim}}(L)$, giá trị $V(s)$ và độ trễ suy luận (ms) để trình diễn trực tiếp trước Hội đồng!

- **Phase 4 — Kiểm thử & Báo cáo đánh giá (`Assets/TurnBasedBattle/AI/Scripts/Editor/BotAiVerification.cs`)**:
  - Viết script kiểm thử trong Unity Play Mode: kiểm tra tải ONNX 0 lỗi, 0 rò rỉ Tensor qua 20 lần chuyển scene, xác minh độ trễ trung bình (`< 1 ms` cho PPO+GRU, `< 3 ms/frame` cho AlphaZero-MCTS Coroutine), và so sánh định lượng **Modulo vs Greedy vs PPO+GRU vs Expectimax-AlphaZero** tại Level 1, 10, 20, 30.
  - Xuất báo cáo tổng hợp ra `Assets/TurnBasedBattle/AI/Reports/BotAI_Evaluation_VI.md`.
```
