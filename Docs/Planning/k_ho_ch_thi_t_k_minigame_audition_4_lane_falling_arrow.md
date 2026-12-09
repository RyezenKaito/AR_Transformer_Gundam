# Kế Hoạch Thiết Kế & Triển Khai Minigame Kết Liễu Audition (4-Lane Falling Arrow)

Tài liệu đặc tả kỹ thuật nhằm thay thế minigame gõ chuỗi phím ngang cũ bằng hệ thống **4-Lane Falling Arrow Rhythm** (kiểu Audition Beat Up / O2Jam / Friday Night Funkin') cho cơ chế kết liễu Boss khi **`Boss.CurrentHP < 50% MaxHP`** trong dự án **AR Transformer Gundam**.

---

## 1. Kiến Trúc Giao Diện & Bố Cục Màn Hình (`ExecutionRhythmPanel`)

Thay vì che kín toàn bộ màn hình bằng hộp thoại phẳng, giao diện được thiết kế dưới dạng **Lớp Kính Ngắm Tác Chiến Bán Trong Suốt (Transparent Cockpit Rhythm Overlay)** đặt ở chính giữa màn hình (chiếm khoảng `35%` chiều rộng, `80%` chiều cao) để người chơi vừa gõ phím vừa quan sát cảnh 2 Gundam đang đọ chùm tia / đọ kiếm ở hậu cảnh.

### 1.1. Cấu trúc 4 Làn Rơi Dọc (4 Vertical Lanes)
Xếp cạnh nhau từ trái sang phải theo đúng chuẩn game nhịp điệu 4 phím (hỗ trợ đồng thời cả **Phím Mũi Tên** và **WASD**):

| Làn (Lane Index) | Hướng mũi tên | Phím tắt điều khiển | Màu sắc nhận diện |
| :---: | :---: | :---: | :--- |
| **Lane 0** | Trái (`←`) | `LeftArrow` hoặc `A` | Xanh Cyan (`#00F0FF`) |
| **Lane 1** | Xuống (`↓`) | `DownArrow` hoặc `S` | Xanh Dương / Tím (`#5E8BFF`) |
| **Lane 2** | Lên (`↑`) | `UpArrow` hoặc `W` | Xanh Lục (`#00FF88`) |
| **Lane 3** | Phải (`→`) | `RightArrow` hoặc `D` | Cam / Đỏ (`#FF5533`) |

### 1.2. Thanh Phán Đoán Đáy (Judgment Line / Receptor Bar)
* Nằm ở vị trí khoảng **15% tính từ đáy khung Rhythm**.
* Gồm **4 ô Receptor** hình mũi tên rỗng xếp thẳng hàng với 4 làn rơi.
* **Phản hồi bấm phím (`KeyDown` Feedback):** Ngay khi người chơi nhấn phím của làn nào, ô Receptor của làn đó phóng nhẹ (`scale 1.15x`) và phát sáng viền để tạo cảm giác phản hồi tức thì.

### 1.3. Thanh Tiến Trình Kết Liễu & Combo (Execution Gauge & Combo)
* **Combo Counter:** Hiển thị số chuỗi bấm trúng liên tiếp (`COMBO x12`) ngay phía trên khung rơi.
* **Execution Gauge:** Thanh năng lượng nằm phía trên hoặc dọc cạnh bên khung rơi, có **Vạch Đích (Win Threshold Line)** đánh dấu rõ ở mức **75%**. Đánh trúng nốt đẩy thanh tiến về phía đạt chuẩn; trượt nốt làm tụt nhẹ thanh.

---

## 2. Cơ Chế Chuyển Động & Phán Đoán Thời Gian Thực (Deterministic Rhythm Engine)

Để đảm bảo nốt rơi mượt mà và khớp nhịp tuyệt đối ở mọi mức khung hình (FPS), **không sử dụng `transform.Translate` cộng dồn theo `Time.deltaTime`**, mà tính tọa độ nốt dựa trên mốc thời gian chuẩn (`Time.unscaledTime` hoặc `AudioSettings.dspTime`).

### 2.1. Công thức tính tọa độ Y của nốt (`RhythmNoteController`)
$$\text{CurrentY} = \text{JudgmentLineY} + (\text{TargetHitTime} - \text{CurrentTime}) \times \text{NoteSpeed}$$

* Khi `CurrentTime == TargetHitTime`, tâm của cục mũi tên trùng khít 100% với tâm của thanh `JudgmentLineY`.
* Nốt được sinh (spawn) ở đỉnh khung rơi trước thời điểm `TargetHitTime` một khoảng $\Delta T_{\text{spawn}} = \frac{\text{SpawnY} - \text{JudgmentLineY}}{\text{NoteSpeed}}$.

### 2.2. Cửa Sổ Phán Đoán (Hit Windows) & Tính Điểm
Khi người chơi nhấn phím của một làn, hệ thống tìm nốt chưa xử lý gần thanh phán đoán nhất trong làn đó và tính độ lệch thời gian $\Delta t = |\text{CurrentTime} - \text{TargetHitTime}|$:

| Mức phán đoán | Độ lệch thời gian ($\Delta t$) | Điểm số | Hiệu ứng phản hồi (VFX / SFX) | Trạng thái nốt |
| :--- | :---: | :---: | :--- | :--- |
| **PERFECT!** | $\le 0.065\text{s}$ (65ms) | **`+100`** | Nổ tia sáng vàng kim rực rỡ + rung nhẹ camera + tăng Combo | Biến mất ngay (Hit) |
| **GREAT!** | $\le 0.130\text{s}$ (130ms) | **`+70`** | Vòng sáng xanh Cyan + tăng Combo | Biến mất ngay (Hit) |
| **GOOD** | $\le 0.200\text{s}$ (200ms) | **`+40`** | Hiệu ứng trắng nhẹ + giữ Combo | Biến mất ngay (Hit) |
| **MISS** | $> 0.200\text{s}$ (hoặc nốt trôi quá đáy $-0.20\text{s}$) | **`-30`** | Hiện chữ đỏ **`MISS`**, reset Combo về `0` | Mờ đi và rơi khỏi khung |

### 2.3. Quy tắc chống Spam phím (Anti-Mash Penalty)
* Nếu người chơi bấm phím tại một làn khi trong làn đó **không có nốt nào nằm trong phạm vi $\Delta t \le 0.25\text{s}$**, hệ thống không tính trúng nốt nào và trừ nhẹ **`-10` điểm** (nháy đỏ nhẹ ô Receptor) để ngăn tình trạng bấm loạn cả 4 phím cùng lúc.

---

## 3. Bộ Sinh Pattern Nốt Theo Cấp Độ Boss (`RhythmPatternGenerator`)

Mỗi lượt Execution kéo dài tổng cộng khoảng **7 – 9 giây** (bao gồm **1.2 giây đếm ngược chuẩn bị `READY — EXECUTE!`** ở đầu để người chơi đặt tay vào bàn phím).

| Nhóm Boss | Tốc độ rơi (`NoteSpeed`) | Khoảng cách nhịp | Tổng số nốt | Cấu trúc Pattern đặc trưng |
| :--- | :---: | :---: | :---: | :--- |
| **Cấp 1 (Thường):**<br>Sky Defender (1-3), Blue Flame (Mercury) | `550 px/s` | `0.45s – 0.60s` | **14 – 15 nốt** | 100% **Nốt đơn (Single Notes)** rải nhịp bậc thang đều qua 4 làn (`←`, `↓`, `↑`, `→`). |
| **Cấp 2 (Trung bình - Khó):**<br>Hao Ling (Venus), Kamiki Burning (Mars) | `650 px/s` | `0.35s – 0.50s` | **16 – 18 nốt** | Kết hợp nốt đơn + **Nốt Đôi (Double / Chord Notes — 2 mũi tên rơi ngang hàng bấm cùng lúc)** ở cuối mỗi nhịp. |
| **Cấp 3 (Cực khó):**<br>Justice (Jupiter), Full Armor Unicorn (Saturn) | `750 px/s` | `0.28s – 0.42s` | **20 – 22 nốt** | Tốc độ cao + nhiều **Nốt Đôi** + **Chuỗi đảo tay nhanh** (`← → ← →` hoặc `↓ ↑ ↓ ↑`). |

---

## 4. Tích Hợp Vào Vòng Lặp Trận Đấu (`ExecutionClashController`)

1. **Điều kiện kích hoạt:**
   * `Boss.CurrentHP < Boss.MaxHP * 0.5f` (Boss dưới 50% máu).
   * Người chơi sử dụng **Full Burst (`5/5 ô Burst`)** đủ lượng sát thương kết liễu (hoặc đánh trúng Boss trong ngưỡng máu dưới 50%).
2. **Diễn biến thực thi:**
   * Tạm dừng vòng lặp lượt thông thường (`BattleStateMachine`), chuyển góc camera cận cảnh pha đọ kiếm / đọ chùm tia năng lượng.
   * Khởi chạy `ExecutionRhythmPanel` với độ khó tương ứng của Boss hiện tại.
3. **Xử lý Kết Quả sau khi kết thúc chuỗi nốt:**
   * **Trường hợp WIN (`TotalScore >= 75% MaxPossibleScore`):**
     * Hiển thị banner **`EXECUTION SUCCESS!`**.
     * Chạy animation kết liễu xuyên qua Boss $\rightarrow$ đặt `Boss.CurrentHP = 0` $\rightarrow$ kích hoạt hiệu ứng nổ phá hủy Boss $\rightarrow$ chuyển sang màn hình **VICTORY**.
   * **Trường hợp FAIL (`TotalScore < 75% MaxPossibleScore`):**
     * Hiển thị banner **`EXECUTION FAILED — BOSS COUNTER!`**.
     * Boss gầm lên đẩy văng Gundam của Player về vị trí cũ:
       * Boss hồi ngay **`+10% MaxHP`**.
       * Boss phục hồi **`100% MaxArmor`** (tái kích hoạt lớp giảm 50% sát thương HP theo GDD v0.1).
       * Toàn bộ **5 ô Burst** của Player vẫn bị tiêu hao (hồi `+1` cuối lượt theo luật) và trận đấu tiếp tục lượt kế tiếp.

---

## 5. Prompt Giao Việc Cho Agent Triển Khai

Copy nguyên văn đoạn dưới đây gửi cho Agent để triển khai trực tiếp vào Unity:

```text
Hãy đọc file đặc tả `audition_plan.md` và thiết kế lại hoàn toàn minigame kết liễu Audition (`ExecutionClashController`) trong Unity theo cơ chế **4-Lane Falling Arrow Rhythm** (từng cục mũi tên rơi từ trên xuống 4 làn dọc và chạm vào thanh phán đoán ở đáy màn hình) để thay thế cho kiểu gõ chuỗi phím ngang cũ.

### Các hạng mục cần triển khai:
1. **Tạo UI Prefab `ExecutionRhythmPanel`:**
   - Khung overlay bán trong suốt ở chính giữa màn hình (35% width, 80% height) để vẫn nhìn thấy cảnh 2 Gundam đọ chiêu phía sau.
   - 4 làn dọc (`←`, `↓`, `↑`, `→`) nhận đồng thời phím `Left/Down/Up/Right Arrow` và `A/S/W/D`.
   - Thanh phán đoán đáy (`JudgmentLine`) gồm 4 ô receptor phát sáng khi bấm phím (`KeyDown`), kèm thanh `ExecutionGauge` có vạch mốc **75% (WIN)** và bộ đếm `COMBO`.
2. **Xây dựng Logic Rơi Nốt & Phán Đoán (`RhythmNoteController` & `RhythmPatternGenerator`):**
   - Tính vị trí Y theo thời gian thực (`Y = JudgmentLineY + (TargetHitTime - CurrentTime) * NoteSpeed`).
   - Áp dụng đầy đủ 4 mức phán đoán (`PERFECT <= 0.065s`, `GREAT <= 0.130s`, `GOOD <= 0.200s`, `MISS > 0.200s`) và cơ chế chống spam phím (`-10` điểm khi bấm trượt vùng nốt).
   - Hỗ trợ 3 cấp độ sinh pattern nốt (Cấp 1: nốt đơn; Cấp 2: có nốt đôi; Cấp 3: tốc độ cao + nhiều nốt đôi & đảo tay nhanh) kéo dài 7–9 giây (có 1.2s đếm ngược chuẩn bị).
3. **Kết nối Logic Kết Liễu `< 50% HP`:**
   - Khi `Boss.CurrentHP < Boss.MaxHP * 0.5f` và Player tung **Full Burst (5 ô)**, kích hoạt minigame mới.
   - Đạt **>= 75% điểm**: Tiêu diệt Boss (`CurrentHP = 0`) và mở bảng **Victory**.
   - Dưới **75% điểm**: Boss hồi ngay **`+10% MaxHP`**, phục hồi **`100% MaxArmor`**, tiêu hao 5 Burst của Player và tiếp tục trận đấu.
   - Cập nhật đồng bộ cho tất cả các Scene Boss (Story 1-3 và các map Challenger).
```