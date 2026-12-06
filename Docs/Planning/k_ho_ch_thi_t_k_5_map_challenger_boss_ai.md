# Kế Hoạch Thiết Kế Hệ Thống 5 Map Challenger (5 Hành Tinh) & Boss Deep Learning

Tài liệu đặc tả chi tiết cho chế độ **Challenger (5 Hành Tinh)** của dự án **AR Transformer Gundam**, bám sát bộ luật chiến đấu trong GDD v0.1 (`HP`, `Attack`, `Defense`, `Speed`, `Break Dmg`, `Armor`, `Burst 5 ô`, `Dodge/Parry timing`), cơ chế kết liễu `< 50% HP` kích hoạt **Minigame Audition** và kiến trúc huấn luyện **Deep Reinforcement Learning (`.onnx`)**.

---

## Phần 1: Tổng Quan 5 Map Challenger & Chỉ Số 5 Boss Hành Tinh

Độ khó tăng tiến qua 5 hành tinh trong Hệ Mặt Trời, mỗi Boss đại diện cho một bài toán chiến thuật khác nhau:

| Map / Hành tinh | Tên Boss | Scene & Bối cảnh Map | Max HP | Max Armor | Atk | Def | Spd | Break Dmg | Đặc trưng chiến thuật (Archetype) |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **CH-01: Sao Thủy (Mercury)** | **Blue Flame** | `Challenger_01_Mercury` (Bề mặt hố thiên thạch tối màu, ánh sáng xanh lạnh) | **1,600** | **280** | **130** | **95** | **156** | **125** | **Tốc độ cao & Tích Burst nhanh:** Đè ngưỡng Speed của Unicorn (`156 > 153`), ép người chơi phải Parry chuẩn thay vì ỷ lại Dodge. |
| **CH-02: Sao Kim (Venus)** | **Hao Ling** | `Challenger_02_Venus` (Trạm nghiên cứu giữa tầng mây bão vàng cam) | **1,850** | **380** | **135** | **120** | **144** | **120** | **Hồi phục & Giáp dày:** Liên tục tái tạo Armor và giảm hiệu quả tích Burst của người chơi. |
| **CH-03: Sao Hỏa (Mars)** | **Kamiki Burning** | `Challenger_03_Mars` (Hẻm núi đá đỏ bụi bặm, hiệu ứng tia lửa) | **2,100** | **340** | **158** | **105** | **154** | **145** | **Sát thương bùng nổ & Phá giáp cực mạnh:** Chuyên đánh multi-hit cận chiến, đục thủng Armor của Player chỉ sau 1–2 lượt. |
| **CH-04: Sao Mộc (Jupiter)** | **Justice Gundam** | `Challenger_04_Jupiter` (Bến cảng quỹ đạo khổng lồ trên nền khí quyển Sao Mộc) | **2,450** | **450** | **152** | **135** | **155** | **150** | **Cân bằng hoàn hảo & Đánh phối hợp Fatum-00:** Vừa nhanh vừa trâu, đòn đánh kép buộc người chơi phản ứng timing liên hoàn. |
| **CH-05: Sao Thổ (Saturn)** | **RX-0 Full Armor Unicorn** | `Challenger_05_Saturn` (Trạm không gian giữa vành đai băng Sao Thổ) | **3,000** | **550** | **170** | **145** | **159** | **165** | **Trùm cuối toàn diện (Apex Raid Boss):** Chỉ số áp đảo mọi mặt, liên tục xoay vòng vũ khí hạng nặng và khóa chặt lối đánh đơn điệu. |

---

## Phần 2: Bộ Kỹ Năng Riêng Biệt Cho Từng Boss (4 Chiêu / Boss)

Tất cả các kỹ năng đều áp dụng công thức sát thương giáp chuẩn của GDD v0.1:
$$\text{Sát thương giáp} = 0.5 \times \text{Attack} \times a + 0.5 \times \text{Break Dmg} \times b$$

### 1. CH-01 (Sao Thủy): **Blue Flame** — *Kẻ Săn Mồi Tốc Độ*
* **Skill 1: Azure Beam Rifle (0 Burst | Ròng +2 Burst)**
  * **Hiệu ứng:** Bắn tỉa năng lượng xanh tốc độ cao (`1.0 × Atk`, `a = 1.0, b = 1.0`). Cửa sổ timing ngắn (`0.42s`).
* **Skill 2: Mercury Dash Slash (1 Burst | Ròng 0 Burst)**
  * **Hiệu ứng:** Lướt chớp nhoáng chém 2 nhát (`0.7 × Atk` mỗi hit, `a = 0.9, b = 1.3`). Tự tăng **+6 Speed** trong 1 lượt.
* **Skill 3: Cryo-Plasma Surge (2 Burst | Ròng -1 Burst)**
  * **Hiệu ứng:** Phóng xung điện lạnh (`1.2 × Atk`, `a = 1.2, b = 1.2`), nếu trúng đích sẽ **trừ 1 ô Burst** của người chơi.
* **Full Burst (5 Burst): "BLUE NOVA OVERLOAD"**
  * **Hiệu ứng:** Phân thân ảnh ảo lao vào tấn công liên hoàn 3 nhịp (`2.3 × Atk`, `a = 1.5, b = 1.6`).

### 2. CH-02 (Sao Kim): **Hao Ling** — *Pháo Đài Bão Từ*
* **Skill 1: Solar Palm Strike (0 Burst | Ròng +2 Burst)**
  * **Hiệu ứng:** Chưởng khí năng lượng (`1.0 × Atk`, `a = 1.0, b = 1.1`).
* **Skill 2: Golden Lotus Barrier (1 Burst | Ròng 0 Burst)**
  * **Hiệu ứng:** Hồi ngay **+110 Armor** cho bản thân và phản lại một luồng sóng năng lượng nhẹ (`0.75 × Atk`, `a = 0.8, b = 1.0`).
* **Skill 3: Venusian Gravity Bind (2 Burst | Ròng -1 Burst)**
  * **Hiệu ứng:** Tấn công trọng lực (`1.15 × Atk`, `a = 1.3, b = 1.4`) và gây hiệu ứng **Heavy** lên Player (giảm **-12 Speed** trong 1 lượt, khiến Player mất lợi thế 100% Dodge).
* **Full Burst (5 Burst): "CELESTIAL STORM MANDALA"**
  * **Hiệu ứng:** Triệu hồi vòng hào quang bão từ giáng đòn diện rộng (`2.25 × Atk`, `a = 1.6, b = 1.6`) đồng thời hồi phục **+150 Armor**.

### 3. CH-03 (Sao Hỏa): **Kamiki Burning** — *Cuồng Chiến Sĩ Hỏa Diệm*
* **Skill 1: Jigen Haoh Jab (0 Burst | Ròng +2 Burst)**
  * **Hiệu ứng:** Cú đấm lửa cận chiến (`1.05 × Atk`, `a = 1.0, b = 1.2`).
* **Skill 2: Flame Kick Combo (1 Burst | Ròng 0 Burst)**
  * **Hiệu ứng:** Liên hoàn cước 2 nhịp (`0.75 × Atk` mỗi hit, `a = 0.9, b = 1.5` — sát thương phá giáp cực lớn).
* **Skill 3: Crimson Aura Ignition (2 Burst | Ròng -1 Burst)**
  * **Hiệu ứng:** Bùng cháy nội tại, tăng **+20% Attack** cho lượt này và tung cú đấm xuyên giáp (`1.35 × Atk`, `a = 1.2, b = 1.6`).
* **Full Burst (5 Burst): "HOUOU HAOH-KEN (PHƯỢNG HOÀNG BÁ VƯƠNG QUYỀN)"**
  * **Hiệu ứng:** Hóa chim lửa lao thẳng vào Player (`2.5 × Atk`, `a = 1.7, b = 2.0`).

### 4. CH-04 (Sao Mộc): **Justice Gundam** — *Hiệp Sĩ Công Lý Kép*
* **Skill 1: Lupus Beam Rifle (0 Burst | Ròng +2 Burst)**
  * **Hiệu ứng:** Bắn súng trường tiêu chuẩn (`1.0 × Atk`, `a = 1.0, b = 1.0`).
* **Skill 2: Fatum-00 Twin Assault (1 Burst | Ròng 0 Burst)**
  * **Hiệu ứng:** Máy bay phản lực sau lưng tách ra bắn yểm trợ trước khi Justice lao vào chém (`0.65 × Atk` + `0.75 × Atk`, `a = 1.1, b = 1.3`).
* **Skill 3: Lacerta Twin Saber (2 Burst | Ròng -1 Burst)**
  * **Hiệu ứng:** Xoay song kiếm năng lượng (`1.3 × Atk`, `a = 1.2, b = 1.4`), nếu đánh vỡ giáp Player sẽ tự hồi **+1 ô Burst**.
* **Full Burst (5 Burst): "METEOR JUSTICE SALVO"**
  * **Hiệu ứng:** Khai hỏa toàn bộ pháo hạng nặng và kiếm laser (`2.4 × Atk`, `a = 1.6, b = 1.8`).

### 5. CH-05 (Sao Thổ): **RX-0 Full Armor Unicorn Gundam** — *Pháo Đài Vũ Trang Tối Thượng*
* **Skill 1: Gatling & Beam Magnum (0 Burst | Ròng +2 Burst)**
  * **Hiệu ứng:** Xả đạn đa nòng kết hợp phát bắn Magnum uy lực (`1.1 × Atk`, `a = 1.1, b = 1.2`).
* **Skill 2: Hyper Bazooka Barrage (1 Burst | Ròng 0 Burst)**
  * **Hiệu ứng:** Bắn loạt tên lửa phá giáp (`1.25 × Atk`, `a = 0.9, b = 1.7` — chuyên trị phá vỡ giáp Unicorn/Rouge).
* **Skill 3: Triple Shield Funnel Guard (2 Burst | Ròng -1 Burst)**
  * **Hiệu ứng:** 3 khiên bay xoay quanh tạo lá chắn hồi **+140 Armor**, tăng **+15 Defense** trong 1 lượt và bắn tia phản công (`1.1 × Atk`).
* **Full Burst (5 Burst): "RAINBOW PSYCHO-FIELD ANNIHILATION"**
  * **Hiệu ứng:** Giải phóng toàn bộ kho vũ khí Full Armor cùng trường lực Psycho-Frame (`2.6 × Atk`, `a = 1.8, b = 2.0`).

---

## Phần 3: Cơ Chế Kết Liễu `< 50% HP` & Minigame Audition (`ExecutionClashManager`)

### 1. Điều kiện kích hoạt
Khi `Boss.CurrentHP < Boss.MaxHP * 0.5f` và người chơi kích hoạt **Full Burst (`5/5 ô Burst`)** (có lượng sát thương dự kiến đủ kết liễu Boss hoặc đánh trúng Boss ở ngưỡng máu dưới 50%).

### 2. Luồng xử lý State Machine (`ExecutionClashState`)
1. **Tạm dừng & Zoom Camera:** Tạm dừng vòng lặp tính lượt thông thường, chuyển góc máy cận cảnh vào pha đọ kiếm / đọ chùm tia năng lượng giữa Gundam của Player và Boss.
2. **Minigame Audition Beat Bar:**
   * Hiển thị thanh nhịp điệu kéo dài ~6–8 giây gồm **3 nhịp Beat** liên tiếp.
   * Mỗi nhịp yêu cầu người chơi nhập đúng **4–6 phím mũi tên** (`↑ ↓ ← →` hoặc `W A S D`) và bấm phím **`SPACE`** đúng vùng ngọt (`GREAT` / `PERFECT`) ở cuối thanh chạy.
3. **Kết quả sau Minigame:**
   * **WIN (Đạt chuẩn $\ge 2/3$ nhịp):** Chạy animation kết liễu xuyên qua Boss $\rightarrow$ đặt `Boss.CurrentHP = 0` $\rightarrow$ kích hoạt hiệu ứng nổ phá hủy Boss $\rightarrow$ mở bảng **VICTORY** và mở khóa map tiếp theo.
   * **LOSE (Thất bại):** Boss đẩy văng Gundam của Player về vị trí ban đầu:
     * Boss hồi ngay **`+10% MaxHP`**.
     * Boss phục hồi **`100% MaxArmor`** (kích hoạt lại lớp giảm 50% sát thương HP).
     * Toàn bộ **5 ô Burst** của Player vẫn bị tiêu hao (sau đó hồi `+1` cuối lượt theo luật) và trận đấu tiếp tục.

---

## Phần 4: Kiến Trúc Huấn Luyện Model Deep Learning cho Boss AI

Sử dụng môi trường **Headless Combat Simulator** chuẩn luật GDD v0.1 để train thuật toán **PPO (PyTorch / Unity ML-Agents)** trên GPU (như RTX 5050) và xuất ra 5 file model `.onnx` (`Boss_Mercury.onnx`, `Boss_Venus.onnx`, `Boss_Mars.onnx`, `Boss_Jupiter.onnx`, `Boss_Saturn.onnx`) chạy qua **Unity Sentis**.

### 1. Vector Observation (Input — 14 tham số chuẩn hóa về `[0, 1]`)
1. `Boss_HP_Ratio` (`CurrentHP / MaxHP`)
2. `Boss_Armor_Ratio` (`CurrentArmor / MaxArmor`)
3. `Boss_Burst_Normalized` (`CurrentBurst / 5.0`)
4. `Boss_Buff_State` (Trạng thái buff Speed / Def / Atk hiện tại)
5. `Player_HP_Ratio` (`CurrentHP / MaxHP`)
6. `Player_Armor_Ratio` (`CurrentArmor / MaxArmor`)
7. `Player_Burst_Normalized` (`CurrentBurst / 5.0`)
8. `Player_Debuff_State` (Trạng thái giảm Speed / giảm Burst)
9. `Speed_Advantage` (`(BossSpeed - PlayerSpeed) / 40.0`)
10. `In_Execution_Danger` (`1.0` nếu `Boss_HP < 50%` VÀ `Player_Burst >= 4`, ngược lại `0.0`)
11. `Player_Dodge_Success_Rate` (Tỷ lệ né thành công 3 lượt gần nhất)
12. `Player_Parry_Success_Rate` (Tỷ lệ đỡ thành công 3 lượt gần nhất)
13. `Boss_Planet_ID` (`0..4` đại diện cho 5 hành tinh)
14. `Turn_Normalized` (`CurrentTurn / 25.0`)

### 2. Discrete Action Space (Output — 4 hành động có Action Masking)
* `Action 0`: **Skill 1** (`0 Burst`)
* `Action 1`: **Skill 2** (`1 Burst` — bị mask nếu `Burst < 1`)
* `Action 2`: **Skill 3** (`2 Burst` — bị mask nếu `Burst < 2`)
* `Action 3`: **Full Burst** (`5 Burst` — bị mask nếu `Burst < 5`)

### 3. Hàm Phần Thưởng (Reward Function)
* `+0.02` cho mỗi 1% HP trừ được của Player.
* `+0.35` khi đánh vỡ `Armor` của Player từ `> 0` về `0`.
* `+0.45` nếu Boss kích hoạt kỹ năng hồi Armor / Buff phòng thủ / Trừ Burst đúng lúc `Boss_HP < 50%` và `Player_Burst >= 4` (né bị kết liễu bởi Full Burst).
* `+0.50` nếu dùng **Full Burst** đúng thời điểm `Player_Armor == 0`.
* `+2.00` khi hạ gục Player (`Player_HP <= 0`); `-2.00` khi Boss bị hạ gục.

---

## Phần 5: Prompt Giao Việc Cho Agent (Chạy Từng Map & Dừng Hỏi Xác Nhận)

Copy toàn bộ đoạn prompt dưới đây để giao cho Agent triển khai từng map một:

```text
Hãy triển khai hệ thống 5 Màn Chơi Challenger (5 Hành Tinh) theo tài liệu đặc tả Challenge.md, bám sát luật combat GDD v0.1 (HP, Attack, Defense, Speed, Break Dmg, Armor, Burst 5 ô, Dodge/Parry timing), sử dụng Battle HUD mới nhất và kiến trúc Boss AI hỗ trợ model Deep Learning (.onnx qua Unity Sentis / ML-Agents, kèm fallback rule-based thông minh khi chưa nạp file .onnx).

### QUY TẮC THỰC THI BẮT BUỘC (CHECKPOINT WORKFLOW):
- Tuyệt đối KHÔNG làm ồ ạt cả 5 map cùng một lúc.
- Bạn phải thực hiện tuần tự **từng Map một** theo thứ tự trong Challenge.md:
  1. **Map 1 (Sao Thủy - Mercury):** Boss `Blue Flame` -> Scene `Challenger_01_Mercury`
  2. **Map 2 (Sao Kim - Venus):** Boss `Hao Ling` -> Scene `Challenger_02_Venus`
  3. **Map 3 (Sao Hỏa - Mars):** Boss `Kamiki Burning` -> Scene `Challenger_03_Mars`
  4. **Map 4 (Sao Mộc - Jupiter):** Boss `Justice Gundam` -> Scene `Challenger_04_Jupiter`
  5. **Map 5 (Sao Thổ - Saturn):** Boss `RX-0 Full Armor Unicorn Gundam` -> Scene `Challenger_05_Saturn`
- **Sau khi hoàn thành xong MỖI Map (đã tạo xong Data Boss, Bộ 4 Skill riêng, Map Environment, cơ chế Audition Execution <50% HP, tạo Scene Test và thêm vào Build Settings):**
  - Bạn PHẢI **DỪNG LẠI**, báo cáo danh sách file/scene đã tạo cho Map đó, và **đặt câu hỏi xác nhận cho tôi: "Đã hoàn tất Map [X] - Boss [Tên Boss] và Scene test. Bạn đã kiểm tra xong và đồng ý để tôi bắt đầu làm tiếp Map [X+1] chưa?"**
  - Chỉ khi tôi trả lời đồng ý thì mới được phép triển khai Map tiếp theo.

### BƯỚC KHỞI ĐẦU & TRIỂN KHAI MAP 1 (SAO THỦY - BLUE FLAME):
1. Xây dựng hệ thống dùng chung `ExecutionClashController` (Minigame Audition 3 nhịp Beat Bar khi `Boss.CurrentHP < 50%` bị trúng Full Burst: Win giết Boss, Lose hồi `+10% MaxHP` và `100% MaxArmor`) và `DeepBossAIController` (14 input, 4 discrete actions hỗ trợ `.onnx` + heuristic fallback).
2. Triển khai đầy đủ dữ liệu, bộ 4 skill, map môi trường và Scene test `Challenger_01_Mercury` cho Boss **Blue Flame** theo đúng thông số trong Challenge.md.
3. **DỪNG LẠI VÀ HỎI XÁC NHẬN** trước khi sang Map 2.
```