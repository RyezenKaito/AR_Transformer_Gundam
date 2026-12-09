# MASTER PROMPT — HỆ THỐNG HƯỚNG DẪN TÂN THỦ TIẾN TRÌNH 2 MAP (3 CHIÊU ĐẦU → FULL BURST 5/5 ULTI → SHOP/WEAPONRY → MAP 2 BOSS AUDITION 50% HP)

> **Dự án**: `AR_Transformer_Gundam` (Unity `6000.5.8f1` · URP `17.5.0` · New Input System · TextMeshPro)
> **Mục tiêu**: Khắc phục triệt để tình trạng người mới vào game **không thấy hướng dẫn**, đồng thời xây dựng chuỗi hướng dẫn tân thủ **thực chiến, từng bước, khóa/mở kỹ năng đúng nhịp** gồm:
> 1. **Map 1 (Đại Lộ Thành Phố)**: Học **3 kỹ năng cơ bản `[1]`, `[2]`, `[3]`** + phản xạ **`[Q]`/`[E]`** (khóa Ulti `[4]` ban đầu) → Khi nạp đủ **5/5 BURST** thì mở khóa phát sáng **Chiêu `[4]` FULL BURST (Ulti)** kết liễu!
> 2. **Trạm chuẩn bị Sảnh (Shop + Weaponry)**: Spotlight hướng dẫn vào **Cửa hàng (SHOP)** mua mô-đun & vào **Trang bị (WEAPONRY)** gắn lên cơ thể 3D của Gundam để chuẩn bị đánh Boss.
> 3. **Map 2 (Nhà Kho Khu 09 · Boss Tân Thủ)**: Chiến đấu với **Boss Map 2** (thanh HP có vạch mốc **50%**) → Khi Boss xuống **50% HP**, tự kích hoạt **Lãnh Địa Audition** kèm **Hướng dẫn chơi Audition trực tiếp từng bước** (chỉ dãy mũi tên, làm chậm đúng nhịp Beat 4 bấm `[SPACE]`, miễn phạt chết khi học) → Thắng Audition cắt 50% HP Boss → Kết liễu & Tốt nghiệp Tân Thủ!

---

## PHẦN 1: PHÂN TÍCH NGUYÊN NHÂN GỐC RỄ TẠI SAO HIỆN TẠI KHÔNG THẤY HƯỚNG DẪN

Qua kiểm tra trực tiếp mã nguồn `Assets/GundamLobby/Onboarding/Runtime/`, `StoryArenaHost.cs`, `StoryBattleHud.cs` và `BossDomainController.cs`, có **6 nguyên nhân kỹ thuật cụ thể**:

| # | Vị trí code hiện tại | Vấn đề thực tế | Hệ quả người chơi gặp phải |
| :-: | :--- | :--- | :--- |
| **1** | `AuthOverlayUi.cs:1565-1575`<br>`AuthSession.cs:329`<br>`TutorialDirector.cs:47` | Tài khoản đã tồn tại (`phuc124` hoặc `Guest` đã từng lưu `PlayerPrefs`) có `tutorialStatus = 2` hoặc `3` → `IsTutorialActive == false`. Nút chơi lại bị giấu sâu trong `Cài đặt (SETTINGS)`. | Đăng nhập vào Sảnh là **trống trơn, không thấy hướng dẫn đâu**. |
| **2** | `StoryArenaHost.cs:570, 791` | `BattleTutorialCoach` chỉ được gắn khi `SortieSession.IsTutorialTrial == true` (chỉ bật khi bấm nút từ popup `TutorialDirector`). Nếu người chơi tự bấm vào Map 1 / Map 2 trong Chiến dịch → `isTutorial == false`. | Tự vào Map 1 hoặc Map 2 đánh **hoàn toàn không có 1 dòng chỉ dẫn nào**. |
| **3** | `StoryBattleHud.cs:96-100, 151-163`<br>`BattleTutorialCoach.cs:131-164` | `StoryBattleHud` **chưa có API khóa/mở từng nút kỹ năng `[1]..[4]`** và chưa có mũi tên Spotlight chỉ thẳng xuống từng thẻ chiêu. `BattleTutorialCoach` hiện chỉ treo 1 banner chữ ở trên cùng, còn cả 4 chiêu bấm tự do và tự bơm `FillBurst()` ở Step 3. | **Không dạy đủ 3 chiêu đầu `[1] → [2] → [3]`**, không có cảm giác **tích đủ 5 Burst mới mở khóa Ulti `[4]`**. |
| **4** | `StoryArenaHost.cs:573`<br>`BossDomainController.cs:38-96` | `bool isBossArena = plan.isFinalDomainBoss && !isTraining && !isPvp && !isTutorial;` — Cơ chế Lãnh Địa Boss 50% HP bị **khóa cứng ở tận Map 6 (Chế độ Thử Thách)** và **bị tắt luôn khi `isTutorial == true`**. | **Map 2 không hề có Boss Audition 50% HP**. Người chơi mới không bao giờ được tập chơi Audition trước khi lên Map 6. |
| **5** | `AuditionMinigameController.cs:114-160` | Vào Lãnh Địa là chạy thẳng `3-2-1-ĐỒNG BỘ!` ở 100–124 BPM, sai quá 3 lần lập tức mất 50% HP. **Không có overlay giải thích luật chơi** hay câu thực hành nhịp chậm cho người mới. | Tân thủ lần đầu gặp Audition bị ngợp, không biết khi nào bấm mũi tên và khi nào bấm `[SPACE]`. |
| **6** | `BossSkillAdvisorController.cs:99` | Deep Skill Advisor đã có sẵn hàm `SetSkillLocked(int, bool)` nhưng chưa được đồng bộ với `BattleTutorialCoach`. | Dễ bị 2 khung gợi ý (Tutorial + Deep AI) hiển thị cùng lúc nếu không tách vai trò rõ ràng. |

---

## PHẦN 2: KIẾN TRÚC LUỒNG HƯỚNG DẪN TÂN THỦ TIẾN TRÌNH 4 GIAI ĐOẠN

```mermaid
flowchart TD
    A["Đăng nhập / Tạo tài khoản mới\n(hoặc bấm nút 'HƯỚNG DẪN TÂN THỦ' ở Sảnh)"] --> B["GIAI ĐOẠN 1: MAP 1 — ĐẠI LỘ THÀNH PHỐ\n(Học chiến đấu cơ bản & Full Burst)"]
    B --> B1["Bước 1.1: Khóa [2][3][4] -> Chỉ mở [1] Đánh cơ bản (+2 Burst)"]
    B1 --> B2["Bước 1.2: Địch phản công (Slow-mo 0.55x) -> Học [Q] Parry / [E] Dodge"]
    B2 --> B3["Bước 1.3: Chỉ mở [2] (Buff/Phá giáp) -> Thực hành Chiêu 2"]
    B3 --> B4["Bước 1.4: Chỉ mở [3] (Kỹ năng mạnh/AOE) -> Thực hành Chiêu 3"]
    B4 --> B5["Bước 1.5: Tích đủ 5/5 BURST -> Vỡ khóa & Phát sáng [4] ULTI FULL BURST!\n(Khóa [1][2][3], bắt buộc tung Ulti kết liễu)"]
    B5 --> C["GIAI ĐOẠN 2: SẢNH HANGAR (SHOP + WEAPONRY)\nThưởng +2,500 Credits -> Chuẩn bị đánh Boss Map 2"]
    C --> C1["Spotlight nút CỬA HÀNG (SHOP) -> Mua mô-đun trang bị"]
    C1 --> C2["Spotlight nút TRANG BỊ (WEAPONRY) -> Gắn mô-đun lên Gundam 3D"]
    C2 --> D["GIAI ĐOẠN 3: MAP 2 — NHÀ KHO KHU 09 (BOSS TÂN THỦ)\nThanh HP Boss có vạch mốc vàng 50% AUDITION"]
    D --> D1["Bước 3.1: Chiến đấu tự do 4 kỹ năng -> Kéo HP Boss xuống <= 50%"]
    D1 --> D2["Bước 3.2: Boss 50% HP -> Kích hoạt LÃNH ĐỊA AUDITION\n(Đóng băng giải thích 1 lần -> Câu 1 chậm 78 BPM + Slow-mo Beat 4 'BẤM SPACE NGAY!')"]
    D2 --> D3["Bước 3.3: Thắng Audition cắt -50% HP Boss -> Thoát Lãnh Địa -> Kết liễu Boss!"]
    D3 --> E["GIAI ĐOẠN 4: TỐT NGHIỆP TÂN THỦ\n+3,000 Credits · +50 Crystals · Mở khóa trọn bộ 6 Map & Deep Skill Advisor!"]
```

### Chi tiết cơ chế khóa kỹ năng chuẩn xác theo cả 3 Gundam (Unicorn / Strike Rouge / Extreme)
Vì mỗi Gundam có bộ chiêu `[2]` và `[3]` khác nhau, hệ thống Tutorial phải đọc **tên chiêu & công dụng thực tế** từ `CharacterCombatProfile`:
- **Chiêu `[1]` (Cost 0, +2 Burst)**: Đòn cơ bản để tích thanh BURST.
- **Chiêu `[2]` (Cost 2)**:
  - *Unicorn*: Tự cường hóa ATK/DEF (Buff)
  - *Strike Rouge*: Đòn phá giáp đơn mục tiêu (`1.45x` Armor)
  - *Extreme*: Tự dựng giáp / Buff phòng thủ
- **Chiêu `[3]` (Cost 3)**:
  - *Unicorn*: Đòn đơn mục tiêu phá giáp mạnh
  - *Strike Rouge*: Quét diện rộng AOE
  - *Extreme*: Xuyên phá giáp diện rộng (`1.80x` Armor)
- **Chiêu `[4]` (Cost 5 — FULL BURST / ULTI)**:
  - **Bị khóa cứng ở Map 1 cho tới khi người chơi đã thử xong 3 chiêu `[1]`, `[2]`, `[3]` VÀ thanh BURST đạt đúng `5/5`!**
  - Khi Burst < 5 ở Bước 1.5 (nếu sau khi dùng `[3]` người chơi mới có `3/5` hoặc `4/5` Burst): tự mở riêng Chiêu `[1]` kèm thông báo *"Thanh BURST hiện đang 3/5 — dùng Chiêu [1] để nạp đầy 5/5 BURST mở khóa ULTI!"* → Ngay khi chạm `5/5`, tự động **khóa `[1][2][3]`**, bật hiệu ứng phát sáng vàng-cam trên hình lục giác **Chiêu `[4]`** + mũi tên chỉ thẳng xuống nút `[4]` để người chơi tung Tuyệt Chiêu kết liễu!
  - *(Đảm bảo đúng 100% trải nghiệm tự nhiên: người chơi THẬT SỰ hiểu quy luật tích Burst từ 0 → 5 để kích hoạt Ulti thay vì bị bơm đầy ảo!)*

---

## PHẦN 3: MASTER PROMPT CẤP CAO ĐỂ TRIỂN KHAI TRỌN VẸN TRONG UNITY

> **Cách dùng**: Copy toàn bộ khối prompt dưới đây gửi cho AI Coding Agent (hoặc yêu cầu thực thi trực tiếp) để cài đặt chuẩn xác, 0 lỗi biên dịch, không sửa tay `.unity` scene YAML.

```markdown
Bạn là Senior Unity Gameplay & UX Systems Engineer cho dự án `AR_Transformer_Gundam` (Unity 6000.5.8f1, URP 17.5.0, New Input System, TextMeshPro).

Hãy nâng cấp toàn diện **Hệ thống Hướng Dẫn Tân Thủ Tiến Trình 2 Map + Shop/Weaponry + Boss Audition 50% HP** dựa trên codebase hiện có, đáp ứng chính xác 6 hạng mục kỹ thuật sau:

---

### HẠNG MỤC 1 — Đảm bảo Người Mới LUÔN Thấy Hướng Dẫn & Có Nút Khởi Động Lại Dễ Thấy
1. **Cập nhật `Assets/GundamLobby/Onboarding/Runtime/TutorialDirector.cs` & `PlayerProgress.cs`**:
   - Mở rộng cờ tiến trình Tutorial (lưu bền vững theo từng tài khoản trong `PlayerProgress.TutorialFlags`):
     - `done_map1_combat` (Hoàn thành Map 1: 3 kỹ năng cơ bản + Parry/Dodge + Full Burst 5/5 Ulti)
     - `done_shop` (Mua thử 1 trang bị trong SHOP)
     - `done_equip` (Gắn thử 1 mô-đun lên Gundam 3D trong WEAPONRY)
     - `done_map2_boss_audition` (Đánh Boss Map 2, qua hướng dẫn Audition ở 50% HP và hạ Boss)
   - Bổ sung trường `SortieSession.TutorialStage` (`0 = None`, `1 = Map 1 Combat & Ulti`, `2 = Map 2 Boss & Audition 50% HP`), giữ tương thích ngược với `SortieSession.IsTutorialTrial` (`=> TutorialStage > 0`).
   - **Tự động kích hoạt khi người chơi tự vào Map 1 / Map 2 lần đầu**:
     - Trong `StoryArenaHost.cs`: Ngay cả khi người chơi tự bấm vào **Map 1 Màn 1 (`mapIndex == 0, levelInMap == 1`)** trong chế độ Chiến dịch mà tài khoản chưa có cờ `done_map1_combat` và `TutorialStatus != 3` (không chọn Skip), tự động kích hoạt `TutorialStage = 1`!
     - Tương tự, khi vào **Map 2 (`mapIndex == 1`)** (hoặc khi `TutorialDirector` khởi chạy Quest Map 2 Boss) mà chưa có cờ `done_map2_boss_audition` và `TutorialStatus != 3`, tự động kích hoạt `TutorialStage = 2` (gắn Boss Map 2 + `BossDomainController` chế độ Tutorial Audition)!
   - **Nút lối tắt trực tiếp ngay ngoài Sảnh 3D (`HomeLobbyDashboard` / `TutorialSpotlightUi`)**:
     - Khi `TutorialStatus == 1` (đang làm tân thủ): luôn hiển thị bảng **Nhiệm vụ Tân Thủ (4 bước: Map 1 Kỹ năng -> Shop -> Weaponry -> Map 2 Boss Audition)** có thể click trực tiếp từng bước để nhảy tới ngay!
     - Khi `TutorialStatus == 2 hoặc 3` (tài khoản cũ / đã từng bấm Bỏ qua): hiển thị một nút pill nhỏ gọn, không che HUD ở góc trên bên trái/phải Sảnh mang tên **`[?] HƯỚNG DẪN TÂN THỦ`** (dùng font `Lobby Vietnamese SDF`) để người chơi hoặc hội đồng chấm đồ án bấm 1 phát là mở ngay chuỗi hướng dẫn Map 1 → Shop → Weaponry → Map 2 Boss Audition mà không phải mò vào Settings!

---

### HẠNG MỤC 2 — Cơ Chế Khóa/Mở & Highlight Từng Nút Kỹ Năng Trên `StoryBattleHud`
Cập nhật `Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryBattleHud.cs`, `StoryBattleHud.Layout.cs`, và `StoryBattleHudState.cs`:
1. Thêm API public trên `StoryBattleHud` (và delegate vào `StoryBattleHudState`):
   - `public void SetTutorialSkillConstraints(bool[] allowedSkills, int spotlightSkillIndex, string[] lockLabels = null)`
   - `public void ClearTutorialSkillConstraints()`
   - `public RectTransform GetSkillCardRect(int slot)` (trả về `RectTransform` của thẻ Skill `[0..3]` để vẽ viền phát sáng & nhãn mũi tên chỉ trực tiếp!).
2. Khi một kỹ năng bị khóa bởi Tutorial (`allowedSkills[i] == false`):
   - Chặn cả bấm phím số `[1]..[4]` lẫn click chuột vào nút đó (`SelectSkill` / `Cast` trả về `false` và hiện thông báo nhẹ ở `inputHint` ví dụ: `"LÀM THEO HƯỚNG DẪN · DÙNG CHIÊU ĐANG PHÁT SÁNG"`).
   - Làm mờ thẻ chiêu bị khóa (`alpha = 0.28f`), phủ nhãn khóa gọn gàng bằng tiếng Việt (ví dụ trên Chiêu `[4]`: `"KHÓA · CẦN 5 BURST"`).
3. **Hiệu ứng SÁNG CHIÊU NHẤP NHÁY 4 lớp trên thẻ chiêu đang hướng dẫn (`spotlightSkillIndex == i`)**:
   - **Lớp 1 — Hào quang viền nhấp nháy (Outer Glow Halo)**: Bao quanh thẻ chiêu (`MechaPlateGraphic` cho `[1]..[3]` và `StoryHudGraphic.Mark.Hexagon` cho `[4]` Full Burst), phóng to/thu nhỏ nhịp tim (`scale 1.00 ↔ 1.06`), viền nhấp nháy dày `3.0px → 6.0px` đổi màu rực rỡ giữa **Vàng Kim (`#FFD64A`) ↔ Trắng Sáng ↔ Cyan Neon (`#38E8FF`)** (`tần số ~5.5–6.5 rad/s`).
   - **Lớp 2 — Ánh sáng chớp trên mặt thẻ (Inner Blink Overlay)**: Phủ lớp sáng mềm (`raycastTarget = false`) nhấp nháy `alpha 0.08 ↔ 0.34` làm toàn bộ icon + mặt thẻ chiêu bật sáng nổi bật hẳn lên.
   - **Lớp 3 — Thẻ chữ nhấp nhô chỉ dẫn (Bouncing Callout Badge)**: Hiện nổi phía trên thẻ chiêu, nhấp nhô lên xuống ±5px theo nhịp sin: **`BẤM CHIÊU [1]` / `[2]` / `[3]`**, riêng khi nạp đủ 5/5 Burst cho Ulti `[4]` đổi thành **`BẤM ULTI [4] · 5/5!`** với nhịp nhấp nháy nhanh hơn (`8 rad/s`) chuyển màu **Vàng Kim ↔ Cam Lửa** cực kỳ mãn nhãn.
   - **Lớp 4 — Tương phản làm tối các chiêu còn lại**: 3 chiêu chưa đến lượt bị giảm sáng xuống `alpha = 0.28` + khóa mờ (`KHÓA` / `CẦN 5 BURST`), khiến ánh mắt người mới lập tức bị hút vào đúng duy nhất chiêu đang phát sáng nhấp nháy!
   - *(Tương tự ở Lãnh Địa Audition Map 2: ô mũi tên kế tiếp cần bấm và vùng trắng Beat 4 `[SPACE]` cũng phát sáng nhấp nháy rực rỡ để người mới nhìn là biết bấm ngay.)*
4. Đồng bộ với `BossSkillAdvisorController.Active`: gọi `SetSkillLocked(i, !allowedSkills[i])` và tạm ẩn thanh Deep Skill Advisor ở Map 1 Tutorial (tránh chồng UI với `BattleTutorialCoach`).

---

### HẠNG MỤC 3 — Nâng Cấp `BattleTutorialCoach.cs` Cho Map 1 (3 Chiêu Đầu → Tích Đủ 5 Burst → Mở Ulti [4])
Viết lại máy trạng thái của `Assets/GundamLobby/Onboarding/Runtime/BattleTutorialCoach.cs` hỗ trợ `tutorialStage == 1` (Map 1) và `tutorialStage == 2` (Map 2 Boss):

#### A. Luồng chi tiết Map 1 (`tutorialStage == 1`, Map 01 — Đại Lộ Thành Phố):
- **Khởi tạo an toàn**:
  - `player.MinimumHealthForTest = 1` (không thể thua).
  - `enemy.MinimumHealthForTest = Mathf.Max(1, Mathf.RoundToInt(enemy.maxHealth * 0.18f))` (giữ địch còn ít nhất 18% HP cho tới khi đến bước tung Ulti `[4]`, tránh địch chết sớm trước khi người chơi kịp thử đủ 3 chiêu & Ulti!).
- **Bước 1 / 5 — Chiêu `[1]` Đánh Cơ Bản (+2 BURST)**:
  - `allowed = [true, false, false, false]`, `spotlight = 0`.
  - Tiêu đề: *"BƯỚC 1/5 · ĐÒN CƠ BẢN [1] — TÍCH THANH BURST"*
  - Giải thích rõ: đánh chiêu `[1]` (0 Burst) giúp hồi **+2 điểm BURST** (1 từ chiêu + 1 cuối lượt).
  - Sau khi tung Chiêu `[1]` trúng địch → chuyển sang Bước 2.
- **Bước 2 / 5 — Phản Xạ Phòng Thủ (`[Q]` Parry / `[E]` Dodge)**:
  - Khi địch lao tới tấn công: làm chậm thời gian `Time.timeScale = 0.55f`, bật bảng cảnh báo nhấp nháy trung tâm: **`ĐỊCH TẤN CÔNG! BẤM [Q] ĐỠ ĐÒN (PARRY) HOẶC [E] NÉ ĐÒN (DODGE)!`**
  - Sau khi xong lượt địch → khôi phục `Time.timeScale = 1f`, chuyển sang Bước 3.
- **Bước 3 / 5 — Chiêu `[2]` Kỹ Năng Chiến Thuật (Buff / Phá Giáp)**:
  - Đảm bảo Burst >= Cost(1) (nếu người chơi lỡ thiếu Burst thì nhắc dùng `[1]` trước, hoặc thực tế sau bước 1 Burst đã đạt `4/5` nên đủ ngay!).
  - `allowed = [false, true, false, false]`, `spotlight = 1`.
  - Hiển thị đúng tên và công dụng Chiêu `[2]` của Gundam hiện tại (Unicorn: *Cường hóa ATK/DEF*, Strike Rouge: *Phá giáp đơn*, Extreme: *Tăng phòng thủ / Dựng giáp*).
  - Sau khi dùng xong Chiêu `[2]` → chuyển sang Bước 4.
- **Bước 4 / 5 — Chiêu `[3]` Kỹ Năng Chủ Lực (Bào Giáp / Diện Rộng)**:
  - Kiểm tra Burst: nếu `Burst < Cost(2)`, tạm mở **`[1]`** kèm chữ *"Nạp thêm BURST bằng Chiêu [1] để đủ kích hoạt Chiêu [3]!"*; ngay khi `Burst >= Cost(2)`, khóa lại và chỉ mở **`[3]`** (`allowed = [false, false, true, false]`, `spotlight = 2`).
  - Sau khi dùng xong Chiêu `[3]` → chuyển sang Bước 5.
- **Bước 5 / 5 — Tích Đủ 5/5 BURST → Mở Khóa Tuyệt Chiêu ULTI `[4]`**:
  - **Pha 5A (Chờ đủ 5 Burst)**: Nếu `Burst < 5`, mở riêng Chiêu **`[1]`** (`allowed = [true, false, false, false]`, `spotlight = 0`, nhãn trên Chiêu `[4]`: `"CẦN ĐỦ 5/5 BURST"`). Hiển thị rõ: *"Thanh BURST đang X/5 — dùng Chiêu [1] để nạp đầy 5/5 BURST và mở khóa Tuyệt chiêu ULTI!"*.
  - **Pha 5B (Đạt đúng 5/5 BURST — MỞ KHÓA ULTI!)**:
    - Gỡ sàn máu địch (`enemy.MinimumHealthForTest = 0`).
    - `allowed = [false, false, false, true]`, `spotlight = 3` (Chiêu `[4]` phát sáng cực mạnh kèm banner **`FULL BURST 5/5 ĐÃ ĐẦY! BẤM [4] + [SPACE] TUNG TUYỆT CHIÊU ULTI KẾT LIỄU!`**).
    - Khi địch gục (Victory): đánh dấu cờ `done_map1_combat`, thưởng **`+2,500 Credits + 1 Mô-đun Assault`**, thông báo quay về Sảnh để vào **SHOP** & **WEAPONRY** chuẩn bị đánh **Boss Map 2**!

---

### HẠNG MỤC 4 — Boss Map 2 & Kích Hoạt Audition Khi 50% HP (`StoryArenaHost.cs` + `BossDomainController.cs`)
1. **Cập nhật `StoryArenaHost.cs`**:
   - Khi `isTutorialStage2` (`SortieSession.TutorialStage == 2` — Map 2: **Nhà Kho Khu 09 · Boss Tân Thủ**):
     - Spawn **1 Boss Tân Thủ Map 2** (`[BOSS TÂN THỦ] RX-78-2 COMMANDER`, HP cân chỉnh vừa tay khoảng `1.35x` người chơi để đánh 2–3 lượt là chạm mốc 50%, ATK giảm còn `0.55x` để người mới an toàn).
     - **BẬT `BossDomainController`** cho trận Map 2 Boss Tutorial này (`bool enableBossDomain = isBossArena || isTutorialStage2;`), truyền tham số `tutorialAuditionMode: isTutorialStage2` vào `bossDomain.Bind(...)`!
     - Hiển thị thanh **Boss HP Bar** ở đỉnh màn hình với **vạch đánh dấu vàng nổi bật ở chính giữa `50% — MỐC AUDITION`**.
2. **Cập nhật `BattleTutorialCoach.cs` cho Map 2 (`tutorialStage == 2`)**:
   - Mở tự do toàn bộ 4 kỹ năng `[1]..[4]` (`ClearTutorialSkillConstraints()`).
   - **Pha 1 (Boss HP > 50%)**: Banner hướng dẫn trên màn hình: *"BOSS MAP 2 · THỬ THÁCH LÃNH ĐỊA AUDITION — Hãy kết hợp 4 kỹ năng (ưu tiên phá giáp rồi dồn sát thương) để kéo HP Boss xuống dưới 50%!"* (cập nhật % HP Boss theo thời gian thực).
   - **Pha 2 (Boss HP <= 50%)**: Ngay khi Boss giảm xuống `<= 50% HP`, thay vì phải đợi Boss tới lượt mới chạy (hoặc vẫn chặn ngay lượt kế tiếp của Boss), đảm bảo `BossDomainController` kích hoạt **Lãnh Địa Audition** trơn tru, đồng thời ẩn banner `BattleTutorialCoach` trong lúc ở trong Lãnh Địa để nhường sân khấu cho **Hướng Dẫn Audition**.
   - **Pha 3 (Sau khi thoát Lãnh Địa Audition)**: Nếu thắng Audition (Boss mất 50% HP còn rất ít máu), hiện banner chúc mừng: *"CHÍNH XÁC! LÃNH ĐỊA ĐÃ BỊ PHÁ VỠ (-50% HP BOSS) — TUNG ĐÒN KẾT LIỄU BOSS NGAY!"*
   - Khi hạ Boss Map 2 (Victory): đánh dấu cờ `done_map2_boss_audition` & `TutorialStatus = 2` (Hoàn thành Tân Thủ), trao thưởng tốt nghiệp **`+3,000 Credits + 50 Crystals`**!

---

### HẠNG MỤC 5 — Chế Độ Hướng Dẫn Minigame Audition Từng Bước (`AuditionMinigameController.cs` + `AuditionMinigameHud.cs`)
Cập nhật `Assets/BossDomain/Scripts/Runtime/AuditionMinigameController.cs` & `AuditionMinigameHud.cs` để hỗ trợ tham số `bool tutorialMode = false`:
1. **Bảng Giải Thích Nhanh Trước Khi Vào Nhịp (Chỉ chạy 1 lần ở `tutorialMode == true`)**:
   - Đóng băng ngay sau khi bước vào Sân Khấu Lãnh Địa Nhà Kho, hiển thị thẻ hướng dẫn cực rõ ràng (tiếng Việt 100%, font `Lobby Vietnamese SDF`, không dùng ký tự lỗi):
     - **LUẬT CHƠI LÃNH ĐỊA AUDITION (KÍCH HOẠT KHI BOSS CÒN 50% HP)**:
       - **Bước 1**: Nhìn dãy mũi tên ở giữa màn hình → bấm lần lượt từ trái sang phải bằng phím **`Mũi Tên (↑ ↓ ← →)`** hoặc **`W A S D`**.
       - **Bước 2**: Khi bấm xong hết dãy mũi tên, canh **hạt sáng trên thanh nhịp** chạy vào **Vùng Sáng Trắng (Beat 4)** rồi bấm **`[SPACE]`**!
       - **Thưởng / Phạt**: Vượt qua Lãnh Địa → **Cắt ngay 50% HP Boss**! (Ở chế độ hướng dẫn tân thủ, bạn được luyện câu đầu chậm và không bị xử thua oan).
     - Nút **`BẮT ĐẦU THỰC HÀNH [SPACE / CLICK]`** để người chơi chủ động bắt đầu.
2. **Câu Thực Hành Đầu Tiên Thông Minh (Guided Slow-Mo Practice Phrase)**:
   - Câu 1 trong `tutorialMode`: chỉ có **4 mũi tên thường** (tắt mũi tên Đỏ ngược chiều), nhịp êm **`82 BPM`** (~`5.8s`/câu).
   - Hiện hướng dẫn sống ngay trên dãy mũi tên:
     - Khi chưa bấm xong 4 mũi tên: hiện chữ vàng **`BẤM PHÍM MŨI TÊN HOẶC WASD THEO THỨ TỰ (CÒN X PHÍM)`** + khung sáng quanh đúng mũi tên kế tiếp cần bấm.
     - Ngay khi bấm xong mũi tên cuối cùng & chấm sáng sắp chạm **Vùng Trắng Beat 4 (progress `0.73..0.85`)**: giảm nhẹ tốc độ thanh nhịp xuống `0.55x` kèm chữ lớn nhấp nháy **`>>> BẤM [SPACE] NGAY BÂY GIỜ! <<<`** để tân thủ cảm nhận rõ ràng khoảnh khắc `PERFECT`!
   - Câu 2–3 trong `tutorialMode`: tăng dần lên `96 BPM` (4–5 mũi tên), tổng thời lượng gọn **`18 giây`** thay vì 30 giây, tăng giới hạn sai lên `maxAllowedMistakes = 6` (miễn phạt chết để người mới chắc chắn nắm luật và thưởng thức pha phá Lãnh Địa `-50% HP Boss`!).
   - Bảo đảm **`Time.timeScale = 1f`** luôn được khôi phục trong mọi nhánh thoát và `OnDestroy()`.

---

### HẠNG MỤC 6 — Nối Liền Mạch Sảnh (Map 1 → Shop → Weaponry → Map 2 Boss) & Kiểm Thử Bắt Buộc
1. Cập nhật `TutorialDirector.cs`:
   - Chuỗi 4 bước nhất quán: **Bước 1: Map 1 (3 Chiêu + Ulti 5 Burst)** → **Bước 2: SHOP (Mua mô-đun)** → **Bước 3: WEAPONRY (Gắn lên Gundam 3D)** → **Bước 4: Map 2 Boss (Audition 50% HP)**.
   - Sau khi gắn xong trang bị ở WEAPONRY (`OnWeaponryPartEquipped`), hiển thị thông báo: *"Gundam của bạn đã mạnh hơn rõ rệt! Giờ hãy tiến vào MAP 2 (NHÀ KHO KHU 09) để đối đầu BOSS TÂN THỦ và học cơ chế Lãnh Địa Audition khi Boss xuống 50% HP!"* kèm nút **`VÀO ĐẤU BOSS MAP 2 NGAY >`**.
2. **Tiêu chuẩn kiểm thử bắt buộc**:
   - Biên dịch `dotnet build Assembly-CSharp.csproj` đạt **0 Error(s)**, Unity Console **0 Error**.
   - Kiểm tra 100% không có ô vuông lỗi font (`□`) — chỉ dùng font `Lobby Vietnamese SDF` (`AuthSession.FindVietnameseFont`) và ký tự an toàn (tránh dùng ký tự mũi tên Unicode hiếm nếu font không có; vẽ mũi tên bằng đồ họa UI hoặc chữ `TRÁI / PHẢI / LÊN / XUỐNG` + `A / D / W / S` rõ nét).
   - Không sửa tay bất kỳ file `.unity` scene YAML nào.
   - Đảm bảo khi bấm `BỎ QUA` bất kỳ lúc nào: `Time.timeScale = 1f`, mở khóa toàn bộ 4 kỹ năng, gỡ toàn bộ `MinimumHealthForTest = 0`, không soft-lock.
```
