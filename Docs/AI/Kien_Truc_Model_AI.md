# Kiến trúc AI trong AR Transformer Gundam

> Tài liệu kỹ thuật. Mọi số liệu đều đọc trực tiếp từ file ONNX, checkpoint, code và log trong project tại thời điểm 09/12/2026.
> Hình nằm trong `Docs/AI/figures/`. Pipeline train qua đêm nằm ở `Tools/AutoTrain/` (xem `Tools/AutoTrain/README.md`).

## 0. Tổng quan

Game có **3 mạng nơ-ron**. Cả ba đều được nhóm tự train bằng reinforcement learning trên bộ mô phỏng Python, xuất sang ONNX opset 15, và chạy offline trong Unity bằng **Unity Inference Engine 2.6.1** (`com.unity.ai.inference`, tên cũ là Sentis) với `BackendType.CPU`.

| | Bot địch PPO + GRU | Bot địch AlphaZero | Skill Advisor |
|---|---|---|---|
| File | `GundamBotPolicy.onnx` | `GundamAlphaZeroNet.onnx` | `GundamSkillAdvisor.onnx` |
| Ai dùng | Địch (mặc định) | Địch (tùy chọn qua F3) | Người chơi (gợi ý chiêu) |
| Tham số | 53.127 | 77.063 | 96.975 |
| Kích thước | 248 KB | 310 KB | 425 KB |
| Đầu vào | state 32, history 6×6, mask 6 | state 32, history 6×6, mask 6 | state 40, history 6×6, mask 4 |
| Đầu ra | logits 6, V(s) | prior 6, V(s) ∈ [−1,1] | logits 4, Q 4, P(thắng), lý do 6 |
| Thuật toán | PPO + GAE, curriculum level | AlphaZero self-play + Expectimax MCTS | Behaviour cloning, sau đó PPO + GAE đa nhiệm |
| Code train | `Tools/BotAI/train_ppo.py` | `Tools/BotAI/train_alphazero.py` | `Tools/SkillAdvisorAI/train_advisor.py` |
| Code chạy trong Unity | `SentisPpoGruBotPolicy.cs` | `SentisAlphaZeroMctsPolicy.cs` | `SentisSkillAdvisorPolicy.cs` |

Đường đi chung cho cả 3 model:

```
sim_env.py / advisor_env.py ──► PyTorch train ──► checkpoints/*.pt ──► torch.onnx.export (opset 15)
      ──► kiểm tra parity với onnxruntime (sai số < 1e-4) ──► Assets/.../AI/Resources/*.onnx ──► Worker CPU trong Unity
```

![pipeline](figures/05_Training_Pipeline.png)

### Vì sao model nhỏ và dùng GRU "trải tay"

- Unity Inference Engine hỗ trợ không tốt op `GRU` hoặc `LSTM` của ONNX. Vì vậy nhóm tự viết `UnrolledGRUCell` chỉ bằng `Linear`, `Sigmoid`, `Tanh`, `Mul`, `Add` rồi **trải ra 6 bước**. Đồ thị ONNX vì thế chỉ còn các op cơ bản (`Gemm`, `Slice`, `Sigmoid`, `Tanh`, `ReduceMean` cho LayerNorm), chạy được trên mọi backend.
- Mask hành động được đưa thẳng vào đồ thị dưới dạng `logits·mask + (1−mask)·(−10⁴)`, nên không cần op `Where`.
- Mỗi lần gọi mất dưới 1,5 ms trên CPU. Model chạy mỗi lượt đánh một lần, nên không cần GPU.

---

## 1. Bot địch PPO + GRU (`GundamBotPolicy.onnx`)

![PPO](figures/01_PPO_GRU_BotPolicy.png)

### 1.1 Không gian hành động (6)

`QuickStrike`, `HeavyCombo`, `DelayedFeint`, `GuardBreakShot`, `TacticalGuard`, `SquadOverdrive`. Enum `BotTacticalAction` trong C# và `ACTION_*` trong `sim_env.py` khớp nhau từng chỉ số.

Khi đánh với boss Story hoặc Challenge, `StoryBotAiBridge` ánh xạ 6 hành động này sang 4 chiêu của boss (đánh thường, chiêu 1, chiêu 2, Ultimate), có tính đến Burst.

### 1.2 Vector trạng thái 32 chiều (`BattleStateExtractor.cs` ⇄ `sim_env.get_observation`)

| Chỉ số | Ý nghĩa |
|---|---|
| 0–5 | Người chơi: HP, Ultimate/100, đang Guard, skill sẵn sàng, chờ skill/3, chế độ né dễ |
| 6–14 | Bản thân và đồng đội: HP, vị trí slot/2, cooldown HeavyCombo, cooldown TacticalGuard, HP 2 đồng đội, số địch còn sống/3, là boss, lượt/20 |
| 15–20 | **Thói quen người chơi**: tỉ lệ né gần đây, bấm sớm, bấm muộn, tần suất Guard, tần suất dùng skill, Ultimate sắp đầy |
| 21–31 | Ngữ cảnh: **level/30** (chỉ số 21), độ khó vùng, chế độ progressive, one-hot 6 vùng (24–29), không trọng lực, còn đồng đội đánh sau |

`opp_history [6,6]` là 6 lượt gần nhất của người chơi (mỗi lượt là 6 đặc trưng hành vi) do `BotAiTelemetry` ghi lại.

### 1.3 Kiến trúc (53.127 tham số)

| Khối | Phép tính | Tham số |
|---|---|---:|
| `state_enc` | Linear 32→128, LN, ReLU, Linear 128→128, LN, ReLU | 21.248 |
| `gru_cell` | x2h 6→144, h2h 48→144; r = σ(·), z = σ(·), n = tanh(x_n + r⊙h_n), h' = (1−z)⊙n + z⊙h; lặp 6 bước | 8.064 |
| Cổng đối thủ | α(L) = clamp((L−10)/15, 0, 1) với L = state[21]·30; h ← α·h | 0 |
| `fusion` | Concat(128 + 48) = 176, Linear 176→128, LN, ReLU | 22.912 |
| `policy_head` | Linear 128→6, rồi mask | 774 |
| `value_head` | Linear 128→1 | 129 |

**Ý tưởng chính: cổng nhận biết đối thủ α(L).** Mạng chỉ được dùng thông tin về thói quen người chơi khi level đủ cao. Ở level ≤ 10, α = 0, nên bot chơi như không biết gì về người chơi. Ở level ≥ 25, α = 1, bot khai thác thói quen đầy đủ. Độ khó vì thế nằm sẵn trong kiến trúc mạng, không chỉ nằm ở chỉ số HP hay sát thương.

### 1.4 Từ logits tới hành động trong Unity

- `T(L) = 0.15 + 1.85·e^(−0.1(L−1))`, kẹp trong khoảng [0.1, 2.5], cộng thêm `ddaTempOffset` (độ khó động). Hành động được lấy mẫu từ softmax(logits / T).
- Level 1 có T ≈ 2.0 (gần ngẫu nhiên). Level 30 có T ≈ 0.25 (gần như luôn chọn hành động tốt nhất).

![difficulty](figures/15_Difficulty_schedule.png)

> Story Stage 1-1 chạy ở level 5, Stage 1-2 ở level 10 (`StoryBattleController.cs` dòng 176). Ở cả hai, **α = 0 và T ≥ 0.9**, nên phần GRU không ảnh hưởng tới quyết định. Muốn demo khả năng "đọc thói quen người chơi", cần chơi ở chế độ Training (level 15) hoặc level cao hơn.

### 1.5 Huấn luyện

- **Môi trường:** `GundamBattleSim` mô phỏng lại luật của `TurnBattleManager.cs` và `BattleTuning.asset`. Có 4 kiểu người chơi giả lập: `CasualPlayer`, `AggressivePlayer`, `GuardHeavyPlayer`, `DodgeMasterPlayer`. Tốc độ khoảng 50.000 bước/giây trên 1 nhân CPU.
- **Phần thưởng (reward shaping):**
  - +1,15 × (sát thương gây ra / HP tối đa của người chơi).
  - −0,65 × (sát thương nhận vào / tổng HP đội).
  - +2 khi thắng, −2 khi thua, −1 khi trận vượt quá 35 lượt.
  - +0,28 khi GuardBreak trúng người đang Guard, −0,06 khi GuardBreak người không Guard.
  - +0,22 khi Feint trúng.
  - +0,30 khi TacticalGuard đúng lúc người chơi sắp tung Ultimate, −0,06 khi Guard vô ích.
  - −0,15 khi người chơi né được (vì người chơi được cộng Ultimate).
  - −0,10 khi lặp một hành động từ 3 lần trở lên.
- **PPO:** 64 môi trường × 64 bước = 4.096 bước mỗi update. γ = 0.99, λ_GAE = 0.95, clip 0.2, 4 epoch, minibatch 512, Adam lr 4e-4 giảm tuyến tính, ent 0.015, vf 0.5, grad-clip 0.5.
- **Curriculum level:** 25% đầu thiên về level 1–15. Từ 25% đến 65%, level đều từ 1 đến 30. Phần còn lại, 72% số trận ở level 11–30.

### 1.6 Log train gốc (8/12/2026)

![ppo log](figures/10_PPO_learning_curves.png)

Lần train gốc chỉ có **85 update, 348 nghìn bước, 290 giây**.
- Return tăng từ −2,53 lên −0,88, và **chưa bão hòa**.
- Win-rate khi train (tính cả level thấp, nơi bot cố tình yếu) chỉ đạt 9,5%.
- Entropy giảm từ 1,03 xuống 0,35 rất nhanh, nghĩa là policy trở nên gần tất định sớm.
- Value loss tăng dần, do return thay đổi theo curriculum.

Kết luận: **model chưa hội tụ**. Đây là lý do chính để train lâu hơn qua đêm.

---

## 2. Bot địch AlphaZero + MCTS (`GundamAlphaZeroNet.onnx`)

![AZ](figures/02_AlphaZero_PolicyValue.png)

### 2.1 Mạng policy-value (77.063 tham số)

| Khối | Phép tính | Tham số |
|---|---|---:|
| Làm phẳng | history 6×6 → 36; Concat với state thành 68 | 0 |
| `input_proj` | Linear 68→128, LN, ReLU | 9.088 |
| `block1`, `block2` | ResBlock: Linear, LN, ReLU, Linear, LN, cộng skip, ReLU | 2 × 33.536 |
| `policy_head` | Linear 128→6, rồi mask | 774 |
| `value_head` | Linear 128→1, tanh | 129 |

### 2.2 Expectimax MCTS

- **Chọn nhánh theo PUCT:** `Q(s,a) + c·P(s,a)·√N(s) / (1 + N(s,a))`, với c = 1.6, độ sâu tối đa 6.
- **Chance node:** mỗi bước mô phỏng tính cả khả năng người chơi né đòn (lấy từ xác suất né của bộ mô phỏng).
- **Giá trị lá:** `0.55·V_net + 0.45·tanh(reward tích lũy, chiết khấu 0.95)`. Nếu trận kết thúc thì dùng ±1.
- **Khi train:** thêm nhiễu Dirichlet (0.35) vào gốc, với tỉ lệ 22%.
- **Số lần mô phỏng theo level:** 0, 10, 25, 50, 90, 160. Riêng level 1–5 không dùng MCTS mà lấy mẫu trực tiếp từ prior đã chia cho T.

### 2.3 Huấn luyện

- Self-play: 14 vòng × 28 trận, 20 lần mô phỏng mỗi nước.
- Replay buffer 12.000 mẫu.
- Loss = cross-entropy(π_MCTS, policy) + MSE(z, V), với z = ±0.85 + 0.15·tanh(0.35·reward).
- AdamW lr 8e-4.

![az log](figures/11_AlphaZero_learning_curves.png)

**Đọc log:** policy loss gần như đứng yên ở 1,05 đến 1,09 suốt 14 vòng, nghĩa là mạng chưa học được gì đáng kể từ MCTS. Win-rate self-play dao động từ 0% đến 10,7%. Tổng cộng chỉ có 392 trận và 109 giây train, **quá ít đối với AlphaZero**. Kết quả là ở level 30, bot AlphaZero (45,8%) còn thua bot Greedy đơn giản (51,2%).

![bot eval](figures/13_BotEval_by_level.png)

---

## 3. Skill Advisor (`GundamSkillAdvisor.onnx`)

![Advisor](figures/03_SkillAdvisor.png)

### 3.1 Đầu vào

- `state [40]`:
  - HP, giáp, giáp vỡ, Burst/5, buff và số lượt buff còn lại.
  - One-hot loại Gundam (6–8): Unicorn, StrikeRouge, Extreme.
  - Với mỗi ô địch: HP sau đòn và hiệu quả phá giáp ước tính cho từng chiêu (9–16).
  - 3 ô địch × [còn sống, HP, giáp, có phải boss] (17–28).
  - Mục tiêu: slot, giáp vỡ, đang Guard (29–31).
  - Domain sắp kích hoạt hoặc đã kích hoạt (32–33).
  - Nhịp lượt, số địch còn sống, lượt/20, HP thấp, sát thương vừa nhận, level/30 (34–39).
- `boss_history [6,6]`: 6 lượt gần nhất của boss.
- `action_mask [4]`: 4 chiêu, đã tính Burst và khóa Ultimate trong tutorial.

### 3.2 Kiến trúc (96.975 tham số)

| Khối | Phép tính | Tham số |
|---|---|---:|
| `state_proj` | Linear 40→128, LN, ReLU | 5.504 |
| `state_res` | ResBlock 128 | 33.536 |
| `gru_cell` | GRU trải 6 bước, hidden 48 (không có cổng α) | 8.064 |
| `fusion` | 176→128 (LN, ReLU), rồi 128→128 (LN, ReLU) | 39.680 |
| `policy_head` | 128→4, rồi mask | 516 |
| `value_head` | 128→1. **win_prob** = σ(V) | 129 |
| `advantage_head` | 128→4. **Dueling:** Q = σ(V + A − mean_hợp_lệ(A)) · mask | 516 |
| `reason_head` | Concat(fused 128 + softmax chiêu 4) = 132, 64 (LN, ReLU), 6 | 9.030 |

**6 lý do (XAI):** tích Burst, phá giáp boss, cường hóa hoặc phòng thủ, dồn sát thương đơn, diện rộng dọn đội hình, kết liễu Full Burst.

Đầu lý do nhận xác suất chiêu làm đầu vào, nên lời giải thích luôn đi theo chiêu được gợi ý. Thêm vào đó, C# có `PickConsistentReason` chặn những lý do mâu thuẫn với chiêu.

### 3.3 Cách Unity chọn gợi ý

1. Với mỗi địch k còn sống (tối đa 3), chạy model một lần.
2. Điểm của cặp (mục tiêu, chiêu) = `0.65·Q(s,a) + 0.35·win_prob`. Chọn cặp có điểm cao nhất.
3. Xác suất hiển thị = softmax(logits / τ), với τ = 1.15 lấy từ `AdvisorCalibration.json`.
4. Lý do được chọn qua mask nhất quán, rồi in bằng tiếng Việt lên `StoryBattleHud`.

### 3.4 Huấn luyện

- **Giai đoạn 0 (behaviour cloning):** 500 trận do policy luật chơi. Loss = CE(chiêu) + 0.8·BCE(win) + 0.8·BCE(Q) + 0.7·CE(lý do), chạy 10 epoch.
- **Giai đoạn 1 (PPO đa nhiệm):** 110 update × 84 trận. Loss = PPO-clip + 0.75·BCE(win_prob, kết quả) + 0.75·[0.7·BCE(Q, kết quả) + 0.3·MSE(Q, kết quả chiết khấu)] + 0.55·[0.7·CE(lý do | chiêu thật) + 0.3·CE(lý do | chiêu mềm)] − ent·H. AdamW lr 3.5e-4, GAE γ = 0.98, λ = 0.95.
- **Hiệu chỉnh nhiệt độ:** tìm τ trong khoảng [0.45, 1.15] để giảm ECE. Kết quả ECE giảm từ 0,170 xuống 0,072, với τ = 1.15 nằm đúng ở biên trên của khoảng tìm.

![adv log](figures/12_Advisor_learning_curves.png)
![adv eval](figures/14_AdvisorEval.png)

**Đọc log:**
- Win-rate khi train (lấy mẫu ngẫu nhiên) đi từ 51% lên khoảng 58–60%, rồi đi ngang từ khoảng update 60.
- Khi đánh giá với chiến lược chọn tất định, Advisor thắng **72,5%**, so với Greedy 52% và Rule-based 47%.
- Unicorn chỉ đạt 49%, thấp hơn nhiều so với Extreme 86%.
- Độ chính xác XAI đạt 100% gần như ngay lập tức. Lý do là nhãn lý do được sinh bằng một hàm luật tất định (`compute_xai_reason_label`), nên đầu lý do thực chất đang học lại hàm luật đó. Đây là "lời giải thích được dạy", không phải giải thích hậu nghiệm của mạng.

---

## 4. Luồng chạy trong Unity

![runtime](figures/04_Runtime_Unity.png)

- `StoryBattleController` gắn `StoryBotAiBridge` và `BossSkillAdvisorController` khi bắt đầu trận.
- `StoryBotAiBridge` ghi đè `EnemyBrain.DecisionOverride`, `SkyDefenderBoss.DecisionOverride` và `ChallengeBossController.DecisionOverride`.
- Không có cấp phát Tensor mỗi lượt: các Tensor được tạo sẵn một lần và tái sử dụng.
- Khi thiếu ONNX hoặc model lỗi, game tự chuyển sang `RuleBasedBotPolicy`, nên không crash.
- Phím debug: **F3 hoặc B** mở bảng telemetry của bot (có nút đổi policy). **H** ẩn hoặc hiện khung Advisor, **F4** mở bảng telemetry của Advisor. Các phím này chưa được tắt trong bản release.

## 5. Điểm yếu và hướng cải thiện

| # | Vấn đề | Ảnh hưởng | Hướng xử lý (pipeline AutoTrain đã làm phần nào) |
|---|---|---|---|
| 1 | Train quá ngắn: 5 phút cho PPO, 2 phút cho AlphaZero | Chưa hội tụ, bot không mạnh hơn Greedy | Train 7 tiếng song song, khoảng 300 lần nhiều dữ liệu hơn ✅ |
| 2 | Checkpoint Advisor được chọn theo win-rate **khi train** (84 trận, có lấy mẫu) | Chọn trúng bản "may mắn" | Chọn `best.pt` theo eval held-out tất định ✅ |
| 3 | Không so sánh model mới với model đang chạy trong game | Có thể vô tình thay bằng model kém hơn | Cổng duyệt so sánh trên cùng seed, rồi mới promote ✅ |
| 4 | Script export cũ ghi vào `Assets/TurnBasedBattle/AI/Resources` (đường dẫn cũ) | Nếu chạy lại có thể tạo bản trùng tên trong Resources, khiến `Resources.Load` lấy nhầm file | Pipeline chặn ghi vào đó và chuyển hướng sang thư mục run ✅ |
| 5 | Code train của bot nằm trong `Clone/MAP` (bị gitignore) | Mất máy là mất code train | Đã sao chép sang `Tools/BotAI` ✅. Cần commit |
| 6 | Mỗi lần sửa gameplay trong C#, bộ mô phỏng Python phải sửa theo | Lệch giữa môi trường train và game thật (sim-to-real) | Dùng `AdvisorParityVectors.json` và các test parity cho bot; nên viết test so sánh luật C# và Python |
| 7 | Story Chương 1 chạy ở level 5–10, nên α = 0 | Người chơi không thấy được khả năng "AI đọc thói quen" | Cân nhắc nâng level hoặc đổi công thức α |
| 8 | τ hiệu chỉnh nằm ở biên khoảng tìm (1.15). Mục tiêu hiệu chỉnh là kết quả cả trận, không phải độ đúng của chiêu | Hiệu chỉnh chưa chuẩn | Mở rộng khoảng tìm τ. Định nghĩa lại "độ đúng" (ví dụ chiêu trùng với chiêu tốt nhất theo rollout) |
| 9 | Phím F3, B, H, F4 vẫn hoạt động trong bản release; B có thể trùng phím điều khiển | Người chơi vô tình mở bảng debug | Bọc trong `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` |

## 6. Phụ lục: kiểm tra ONNX

| Model | Sai số logit tối đa (PyTorch so với ORT) | Sai số value | Thời gian ORT trên CPU |
|---|---:|---:|---:|
| PPO + GRU | 1.9e-6 | 1.4e-6 | 1,05 ms |
| AlphaZero | 1.1e-6 | 1.9e-6 | 0,43 ms |
| Skill Advisor | 1.9e-6 (logits) / 4.8e-6 (lý do) | 6.0e-7 (win) | 0,39 ms |

Nguồn: `Clone/MAP/Tools/BotAI/Reports/evaluation_summary.json` và `Tools/SkillAdvisorAI/Reports/evaluation_summary.json`.
