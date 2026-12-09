# AutoTrain: train 3 model AI qua đêm

Pipeline này tự train lại 3 model AI của game, tự đánh giá rồi xuất ONNX. Sáng hôm sau bạn chỉ cần đọc báo cáo và quyết định có đưa model mới vào game hay không.

| Model | File trong game | Thuật toán |
|---|---|---|
| Bot địch | `GundamBotPolicy.onnx` | PPO + GRU |
| Bot địch (chế độ khó) | `GundamAlphaZeroNet.onnx` | AlphaZero + MCTS |
| Gợi ý chiêu cho người chơi | `GundamSkillAdvisor.onnx` | PPO + GRU, Dueling Q, đầu XAI |

**Không cần mở Unity.** Việc train chạy trên bộ mô phỏng Python (`Tools/BotAI/sim_env.py`, `Tools/SkillAdvisorAI/advisor_env.py`). Unity chỉ cần mở vào sáng hôm sau để thử model mới.

## Cách chạy

Mở PowerShell ở thư mục gốc project (`G:\MotChutVibe\Unity\AR_Transformer_Gundam`):

```powershell
# Lần đầu: chạy thử 6 phút để chắc chắn mọi thứ hoạt động (tự cài Python packages)
powershell -ExecutionPolicy Bypass -File Tools\AutoTrain\run_overnight.ps1 -Smoke

# Buổi tối: train 8 tiếng
powershell -ExecutionPolicy Bypass -File Tools\AutoTrain\run_overnight.ps1 -Hours 8
```

Cần cài sẵn **Python 3.10 đến 3.13** (khuyên dùng 3.12 từ python.org, nhớ tick "Add to PATH"). Lần chạy đầu tiên, script tự tạo `Tools/AutoTrain/.venv-ai` và cài PyTorch (bản CPU là đủ), ONNX, onnxruntime và matplotlib. Bước này cần mạng và mất khoảng 5 đến 10 phút.

Các tùy chọn khác:

| Tham số | Ý nghĩa |
|---|---|
| `-Hours 8` | Tổng thời gian, đã gồm khoảng 45 phút đánh giá và xuất file ở cuối |
| `-Models advisor,ppo` | Chỉ train một số model |
| `-Init current` | Train tiếp từ checkpoint hiện tại thay vì train lại từ đầu (mặc định là `scratch`) |
| `-Resume Tools\AutoTrain\runs\<tên run>` | Chạy tiếp một đêm bị gián đoạn, ví dụ máy bị khởi động lại |

## Trong lúc chạy

- 3 model được train **song song**, mỗi model là một tiến trình riêng.
- Mỗi model tự lưu `last.pt` 10 phút một lần. Nếu tiến trình bị crash, orchestrator tự chạy lại từ checkpoint, tối đa 5 lần.
- Định kỳ, mỗi model được đánh giá trên **bộ seed cố định không dùng để train**. Bản tốt nhất được giữ lại thành `best.pt`.
- Trong suốt thời gian chạy, script giữ máy không ngủ và tự trả lại chế độ cũ khi xong. Nhớ cắm sạc nếu dùng laptop, và hoãn Windows Update qua đêm.

## Sáng hôm sau

Kết quả nằm trong `Tools/AutoTrain/runs/<ngày_giờ>/`:

```
REPORT.md                 <- đọc file này trước: bảng PASS/FAIL, kiểm tra ONNX, hình
figures/                  <- learning curve và so sánh với model production
candidates/               <- file .onnx mới (+ AdvisorCalibration.json, AdvisorParityVectors.json)
advisor|ppo|alphazero/    <- train_log.jsonl, eval_log.jsonl, best.pt, last.pt, stdout.log
summary.json              <- toàn bộ số liệu dạng máy đọc được
```

**Cổng duyệt (gate):** model mới chỉ được đánh dấu PASS khi thỏa cả hai điều kiện:

1. Mạnh hơn model đang có trong game ít nhất 1 điểm phần trăm, đo trên **cùng bộ seed** (80 trận mỗi level cho bot, 400 trận cho Advisor).
2. Không phá đường cong độ khó: ở level 1, bot vẫn phải dễ. Riêng Advisor phải có XAI nhất quán từ 99% trở lên.

**Đưa model vào game:** đóng Unity trước, rồi chạy

```powershell
Tools\AutoTrain\.venv-ai\Scripts\python Tools\AutoTrain\promote.py --run latest --dry-run   # xem trước
Tools\AutoTrain\.venv-ai\Scripts\python Tools\AutoTrain\promote.py --run latest             # copy model PASS
```

`promote.py` giữ nguyên tên file, nên các `.meta` GUID và mọi tham chiếu trong Unity vẫn đúng. File cũ được sao lưu vào `Tools/AutoTrain/backups/<thời điểm>/`. Muốn hoàn tác thì chạy `promote.py --rollback Tools\AutoTrain\backups\<thời điểm>`.

## Cấu hình

Mọi tham số nằm trong `config.json`: learning rate, số môi trường, số lần mô phỏng MCTS, tần suất đánh giá, ngưỡng gate... Mỗi lần chạy, cấu hình thực tế được lưu lại thành `config_effective.json` trong thư mục run.

## Các file

| File | Vai trò |
|---|---|
| `run_overnight.ps1` | Điểm vào trên Windows: tạo venv, giữ máy thức, ghi log console |
| `autotrain.py` | Orchestrator: chạy 3 trainer song song theo deadline, tự khởi động lại khi crash, rồi gọi finalize |
| `trainers.py` | Vòng train có giới hạn thời gian, checkpoint và eval định kỳ (dùng lại simulator và model của nhóm) |
| `finalize.py` | Xuất ONNX opset 15, kiểm tra parity với onnxruntime, đánh giá model mới so với production, vẽ hình, viết REPORT.md |
| `promote.py` | Copy model đạt gate vào `Assets/Game/Features/World/TurnBasedBattle/AI/Resources` |
| `common.py` | Đường dẫn chung. Riêng `eval_and_export_advisor.py` cũ đang ghi vào đường dẫn `Assets/TurnBasedBattle/...` (sai so với project hiện tại); pipeline chặn việc ghi đó và chuyển hướng sang thư mục run |
