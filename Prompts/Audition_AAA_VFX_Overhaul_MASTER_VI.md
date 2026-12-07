# MASTER PROMPT CẤP CAO: HỆ THỐNG HIỆU ỨNG AUDITION AAA (RUNG CHUYỂN PHÍM • VỠ PHA LÊ ĐÚNG/SAI • ĐỒNG BỘ SÂN KHẤU 3D)

> **Áp dụng cho:** `AR_Transformer_Gundam` — Chế độ `08 CHALLENGE → CH-6 Orbital Frontier (Final Boss)` → Lãnh địa `FactoryAuditionDomain.unity` (`Assets/BossDomain/`)  
> **Nền tảng:** Unity `6000.5.8f1` · URP `17.5.0` · New Input System `1.20.0` · TextMeshPro · 100% Offline Procedural Sprites & PCM Audio

---

## 1. PHÂN TÍCH CHUYÊN SÂU VIDEO THAM CHIẾU (`Audition Online`) & KHOẢNG TRỐNG CẦN VƯỢT TRỘI

### 1.1. Phân tích từng khung hình đắt giá trong video mẫu (`0.00s → 14.67s`)
Qua bóc tách chi tiết chuỗi khung hình thực tế của video tham chiếu, hệ thống Audition kinh điển tạo ra cảm giác "đã tay — đã mắt" nhờ 6 yếu tố thị giác cốt lõi:
1. **Bố cục vỏ phím tối giản, trong suốt (Floating Glass Capsule):**
   - Không dùng bảng hộp vuông lớn che khuất nhân vật đang nhảy phía sau; thay bằng một **khung viên nang bo tròn bán trong suốt** mảnh gọn đặt thấp, nhường trọn sân khấu 3D phía trên.
   - **Thanh nhịp Beat Bar nằm ngay phía trên vỏ phím** (căn phải gọn gàng), có vùng sáng xanh ngọc tại mốc nhịp 4 (`~80%`) và **viên bi đỏ lõi sáng viền trắng** lướt mượt qua từng nhịp.
   - **Nhãn cấp độ (`LEVEL X` / `FINISH MOVE!!`)** nằm góc trên trái vỏ phím; **huy hiệu `C NGƯỢC` (Chance Reverse)** nằm góc dưới phải.
2. **Hệ phím mũi tên dạng viên cầu thủy tinh 3D bóng (Glossy 3D Arrow Orbs):**
   - Phím chưa ấn: **Xanh dương Sapphire bóng gương** có mũi tên trắng dày rõ nét.
   - Phím ngược (`Chance Reverse`): **Đỏ Ruby bóng gương** báo hiệu phải bấm hướng đảo ngược (`↑↔↓`, `←↔→`).
   - **Đúng khoảnh khắc ấn trúng (`0.25s`, `10.65s`, `14.63s`):** Viên phím **chớp lóe trắng tinh khiết** rồi chuyển ngay sang màu **Vàng Cam rực rỡ (Amber-Gold)**.
3. **Khoảnh khắc nổ nhịp `[SPACE]` (`11.90s`):** Khi hoàn thành dãy phím và gõ `SPACE` đúng nhịp 4, toàn bộ thanh phím bùng sáng, bắn ra **cơn mưa sao và hạt sáng lấp lánh** lan rộng lên phía trên.

### 1.2. Các giới hạn của bản HUD hiện tại & Cách làm **ĐẸP HƠN HẲN VIDEO MẪU**
| Khía cạnh | Video mẫu (2006) | Bản Audition hiện tại trong dự án | Mục tiêu nâng cấp **AAA Cyber-Audition (Vượt trội video)** |
|---|---|---|---|
| **Hình khối phím mũi tên** | Viên cầu 3D nhỏ, độ phân giải thấp | Ô vuông phẳng đơn điệu, ký tự Unicode mảnh | **Procedural 256×256 Glossy 3D Crystal Orb** + mũi tên vector dày có bóng nổi + vòng hào quang nhịp 124 BPM |
| **Cảm giác bấm phím (Key Juice)** | Chỉ nháy màu, đứng yên một chỗ | Phóng nhẹ 1,22× rồi thôi | **Động học lò xo (Spring Recoil) theo đúng hướng bấm** (`↑` bật lên, `←` giật trái...) + rung đàn hồi + chớp trắng tinh khiết + gợn sóng nhỏ |
| **Hiệu ứng VỠ khi ấn ĐÚNG** | Chỉ biến màu hoặc ít sao phẳng | Không có hiệu ứng vỡ | **Vỡ lớp vỏ pha lê (Crystal Shell Shatter)**: bắn 12–16 mảnh đa giác 3D xoay có trọng lực + tia sao 4 cánh + vòng sóng xung kích xanh/vàng |
| **Hiệu ứng VỠ khi ấn SAI / MISS** | Không rõ hiệu ứng vỡ phím | Chỉ rung ngang nhẹ `±16px` | **Nứt kính (Crack Overlay) → Vỡ vụn 20–26 mảnh kính Đỏ/Than hồng rơi rụng** + rung giật toàn vỏ phím đa trục + chớp viền đỏ + **Khiên lỗi (Mistake Shield) vỡ tung thành mảnh** + **rung Camera 3D Nhà máy** |
| **Nổ `[SPACE]` kết thúc tổ hợp** | Mưa sao nhỏ đơn sắc | Chỉ hiện chữ `PERFECT` phóng nhẹ | **Đại nổ pha lê toàn dãy (50–75 mảnh + sao 4 cánh + vòng sóng kép + tia lóe ngang vỏ phím)** + **Sóng vòng sàn 3D Nhà máy bung rộng** + **Boss giật lùi chớp sáng** + **Equalizer 16 cột nhảy theo nhịp 124 BPM** |
| **Âm thanh phản hồi** | Tiếng bíp cố định | Sóng sin cơ bản | Thêm tầng **tiếng vỡ pha lê thanh mảnh (Crystal Shatter Chime)** tăng cao độ theo từng phím đúng, và **tiếng nứt vỡ kim loại trầm đục** khi ấn sai/miss |

---

## 2. PROMPT CẤP CAO (MASTER SPECIFICATION PROMPT)

> **Vai trò:** Kiến trúc sư UI/VFX & Gameplay Feel cho game nhịp điệu AAA trong Unity 6 URP.  
> **Mục tiêu:** Nâng cấp toàn diện hệ thống Audition Minigame (`Assets/BossDomain/Scripts/Runtime/`) thành phiên bản **AAA Cyber-Gundam Audition** đẹp vượt trội video tham chiếu, chạy mượt 60+ FPS với **0 cấp phát rác bộ nhớ (Zero-GC Pooled VFX)** và **0 phụ thuộc tệp ảnh/MP3 ngoài**.

### 2.1. Kiến trúc mô-đun cần triển khai
1. **`AuditionProceduralSprites.cs` (Tạo tài nguyên đồ họa HD 100% bằng code — chống mờ, chống răng cưa):**
   - Sinh runtime một bộ Sprite RGBA32 có khử răng cưa mượt (`smoothstep` SDF):
     - `GlossyOrb` (`256×256`): Viên cầu kính 3D có đổ bóng khối, viền sáng trong, điểm loá gương cong góc trên trái.
     - `ArrowGlyph` (`256×256`): Mũi tên Audition bản dày sắc nét có bóng đổ nhẹ (xoay `0°/180°/90°/-90°` cho 4 hướng).
     - `Capsule` (`128×128`, 9-slice): Khung vỏ viên nang bo tròn cho dãy phím & thanh Beat Bar.
     - `BeatOrb` (`128×128`): Viên bi nhịp kinh điển (nhân đỏ phát sáng, vòng trắng sắc nét, quầng hào quang mềm).
     - `Shards[4]` (`64×64`): 4 hình dạng mảnh vỡ pha lê bất đối xứng (tam giác nhọn, thoi vát, thang xéo, mảnh dài) có ánh phản chiếu.
     - `StarSpark` (`128×128`): Ngôi sao 4 cánh phát sáng sắc nét.
     - `ShockwaveRing` (`256×256`): Vòng sóng xung kích mảnh dần theo bán kính.
     - `CrackOverlay` (`256×256`): Mạng vết nứt kính hình tia sét phủ lên viên phím & khiên lỗi khi sai.
     - `SoftGlow` (`128×128`) & `EdgeVignette` (`256×256`): Quầng sáng mềm Gaussian và viền màn hình báo nguy/hưng phấn (tâm trong suốt 100%).
   - Quản lý vòng đời chuẩn: `Dispose()` giải phóng toàn bộ `Texture2D` và `Sprite` trong `OnDestroy()`.

2. **`AuditionVfxEngine.cs` (Hệ thống Vỡ Pha Lê & Hạt UI Pooled — 0 GC):**
   - Khởi tạo sẵn pool: **120 mảnh vỡ pha lê**, **48 ngôi sao lấp lánh**, **18 vòng sóng xung kích**, **10 vệt quét ánh sáng / tia năng lượng**.
   - Quy luật vật lý từng hạt (`UnscaledDeltaTime`): vận tốc bắn tung theo góc + lực cản không khí (`drag`) + trọng lực (`gravity`) + tốc độ xoay 2D + nhấp nháy lấp lánh (`twinkle`) + thu nhỏ mượt về 0.
   - Cung cấp 5 hàm sự kiện cốt lõi:
     - `BurstCorrectKey(pos, isChance, pitchIndex)`: Bắn 12–16 mảnh pha lê Xanh-Vàng-Trắng + 6 sao 4 cánh + 1 vòng sóng xung kích + loá tâm trắng.
     - `BurstWrongKey(pos)`: Bắn 22–26 mảnh kính sắc cạnh Đỏ-Cam-Than rơi nặng + 6 tia chập điện + vòng sóng đỏ cảnh báo.
     - `BurstSpaceFinish(orbPositions, tierColor, intensity)`: Nổ vỡ đồng loạt toàn bộ viên phím (55–75 mảnh pha lê + 22 sao 4 cánh bay bổng như pháo hoa + vòng sóng xung kích kép + vệt quét ngang vỏ phím).
     - `BurstShieldBreak(pos)`: Vỡ tan 16 mảnh khi 1 trong 3 khiên lỗi bị mất.
     - `BurstOutcome(center, playerWon)`: Đại nổ pha lê toàn màn hình khi công bố thắng (`BOSS -50% HP`) hoặc thua (`PLAYER -50% HP`).

3. **Nâng cấp toàn diện `AuditionMinigameHud.cs` (Bố cục Audition kinh điển + Cảm giác bấm phím đỉnh cao):**
   - **Bố cục chuẩn video mẫu nâng cấp Cyber-Gundam:**
     - **Vỏ phím viên nang kính mờ** đặt gọn phía dưới (`y ≈ 795`), viền neon phát sáng đổi màu theo trạng thái (Xanh dương → Vàng kim khi sẵn sàng bấm `SPACE` → Đỏ chớp khi sai → Cầu vồng Vàng-Cyan khi đạt `COMBO ≥ 3`).
     - **Thanh nhịp Beat Bar viên nang nằm NGAY PHÍA TRÊN vỏ phím** (căn phải theo đúng phong cách Audition), vùng Sweet Spot phát sáng nhịp 124 BPM, **viên bi đỏ lõi sáng có đuôi sao chổi 7 bóng mờ (Comet Trail)** lướt siêu mượt.
     - **Nhãn `LEVEL X` / `FINISH MOVE!!`** nổi bật góc trên trái vỏ phím; **huy hiệu `C NGƯỢC` (CHANCE)** sáng đỏ góc dưới phải khi có mũi tên đảo ngược.
     - **Thanh Equalizer 16 cột neon** nhảy theo nhịp 124 BPM ẩn tinh tế dọc mép vỏ phím.
   - **Hiệu ứng rung chuyển phím ấn (Tactile Key Recoil & Spring Physics):**
     - **Mỗi viên phím có trạng thái lò xo riêng:** `recoilOffset`, `recoilVel`, `scalePunch`, `rotWobble`, `whiteFlash`, `crackAlpha`, `shatterHideTimer`.
     - **Ấn ĐÚNG:** Viên phím **giật nảy theo đúng hướng mũi tên** (`↑` nảy lên `+18px`, `↓` nhấn xuống `-18px`, `←` giật trái `-18px`, `→` giật phải `+18px`), phóng nảy lò xo `1,42× → 0,92× → 1,05× → 1,0×`, **chớp trắng tinh khiết trong `0,11s`**, vỡ bung mảnh pha lê từ lớp vỏ ngoài rồi chuyển thành **Viên cầu Vàng Cam phát sáng**!
     - **Ấn SAI / MISS:** Viên phím sai hiện **mạng vết nứt kính trắng-đỏ**, **rung giật dữ dội cả trục X, Y và góc xoay (`±18°`)**, **bùng vỡ thành mảnh kính đỏ**, đồng thời **cả vỏ phím rung mạnh theo hàm tắt dần (Damped Multi-Axis Shake)**, viền màn hình chớp đỏ (`Crimson Edge Vignette`), và **Khiên lỗi tương ứng nứt vỡ bay mảnh**!
     - **Chữ phán định (`PERFECT!! ×3`, `GREAT!`, `COOL`, `BAD`, `MISS!`, `WRONG KEY!`):** Phóng bật mạnh (`1,8× → 1,0×`), kèm hào quang nền, vệt loá ngang và hiệu ứng rung lắc nếu là `MISS / WRONG`.

4. **Nâng cấp đồng bộ sân khấu 3D & âm thanh (`AuditionMinigameController.cs`, `AuditionBeatSynth.cs`, `BossDomainController.cs`):**
   - Truyền `domainCam` và các vòng sàn 3D (`OuterBeatRing`, `PlayerRing`, `BossRing`) từ `FactoryAuditionDomain` vào `AuditionMinigameController`.
   - **Đồng bộ nhịp 124 BPM trên sân khấu 3D:** Vòng sàn neon giãn nở theo từng phách; khi bấm `SPACE` thành công, **vòng sàn bung sóng mạnh + ánh đèn Factory bùng sáng Vàng/Cyan + Boss giật lùi (recoil stagger)**; khi ấn sai/miss, **Camera 3D rung giật (`Camera Micro-Shake`) + đèn Factory chớp đỏ báo động**.
   - **Nâng cấp âm thanh PCM (`AuditionBeatSynth.cs`):** Bổ sung `CreateCrystalShatterHit()` (tiếng chạm pha lê trong trẻo tăng cao độ theo từng phím trong chuỗi) và `CreateGlassCrackMiss()` (tiếng kính nứt + xung trầm báo lỗi), cùng `CreateFinishMoveFanfare()` cho pha `PERFECT` / `FINISH MOVE!!`.

### 2.2. Tiêu chí kiểm thử & nghiệm thu
- Biên dịch C# (`dotnet build`) đạt **0 Error**.
- Đủ 4 trải nghiệm cảm giác rõ rệt: (1) Rung bật phím theo hướng khi ấn, (2) Hiệu ứng vỡ pha lê sáng khi ấn đúng từng phím & nổ toàn dãy khi bấm `SPACE`, (3) Nứt kính + vỡ mảnh đỏ + rung vỏ phím + vỡ khiên + rung camera 3D khi ấn sai/miss, (4) Giữ nguyên toàn bộ luật chơi `15s · >3 lỗi -50% HP Player · thắng -50% HP Boss` và phím tắt demo `F8`.
