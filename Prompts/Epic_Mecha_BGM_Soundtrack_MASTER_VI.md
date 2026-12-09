# MASTER PROMPT — HỆ THỐNG NHẠC NỀN CHIẾN ĐẤU HÙNG MẠNH (EPIC MECHA SOUNDTRACK & DYNAMIC BGM ENGINE)

> **Dự án**: `AR_Transformer_Gundam` (Unity `6000.5.8f1` · URP `17.5.0` · New Input System)
> **Phong cách âm nhạc chủ đạo**: **Epic Mecha Symphonic-Electronic Hybrid** (Lấy cảm hứng từ *Hiroyuki Sawano — Mobile Suit Gundam Unicorn / Hathaway*, *Pacific Rim*, *Armored Core VI*, *Two Steps From Hell*)
> **Mục tiêu**: Xây dựng bản sắc âm thanh **chiến đấu, hào hùng, uy lực, kịch tính** xuyên suốt từ Màn hình Đăng nhập → Sảnh Hangar 3D → Giao chiến → Đại chiến Boss → Chiến thắng/Thất bại, kèm hệ thống quản lý BGM động (Dynamic Crossfade + Ducking + Boss Phase Escalation) chạy mượt 0 lỗi trong Unity.

---

## PHẦN 1: BỘ PROMPT TẠO NHẠC NỀN CHẤT LƯỢNG PHÒNG THU (SUNO AI v4 / UDIO / ELEVENLABS MUSIC)

> **Hướng dẫn nhanh**: Copy nguyên khối `Style / Prompt` bên dưới dán vào **Suno AI (bật chế độ Instrumental — KHÔNG LỜI)** hoặc **Udio / ElevenLabs Music / Stable Audio**. Sau khi tải về (`.mp3` hoặc `.wav` / `.ogg`), đặt đúng tên file vào thư mục:
> `Assets/GundamLobby/Audio/Resources/BGM/`
> Hệ thống `GundamBgmManager` trong Unity sẽ tự động nhận diện và phát chuẩn xác theo từng màn chơi!

---

### Track 1: `BGM_Login_Title` — Hào Khí Khởi Hành (Màn hình Đăng nhập & Splash Screen)
- **Tâm trạng**: Hùng vĩ, choáng ngợp quy mô vũ trụ, khơi dậy tinh thần chỉ huy trước giờ xuất kích.
- **Thông số âm nhạc**: `124 BPM` · `D Minor` · `4/4` · Độ dài lý tưởng `1:45 – 2:30` (Seamless Loop).
- **Nhạc cụ chủ đạo**: French Horns (kèn đồng vang rền), Dàn dây Staccato (Spiccato Strings), Trống Taiko & Trống trận War Drums, Tiếng Sub-Bass Drone quỹ đạo, hợp xướng không lời nhẹ (Epic Wordless Choir Swell).
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON)**:
  ```text
  Epic heroic mecha anime orchestral hybrid soundtrack, Gundam Unicorn and Pacific Rim inspired, 124 BPM, D minor, grand soaring French horns and brass fanfare, urgent cinematic spiccato strings ostinato, thunderous Taiko war drums and cinematic impacts, subtle futuristic sci-fi synth arpeggio pulse, majestic space orbital atmosphere, triumphant heroic tension, clean studio mix, seamless game title screen loop, no vocals, strictly instrumental
  ```
- **Exclude / Negative Prompt**:
  ```text
  vocals, singing, lyrics, rap, acoustic folk, lofi, comedy, jazz, muddy bass, harsh clipping, silence fade out
  ```

---

### Track 2: `BGM_Lobby_Hangar` — Chiến Hạm Quỹ Đạo (Sảnh 3D Hangar · Shop · Weaponry · Campaign Map)
- **Tâm trạng**: Uy lực, công nghệ tối tân, kỷ luật quân sự, vừa "máu chiến" vừa không gây mệt tai khi đứng nâng cấp Gundam / mua mô-đun lâu.
- **Thông số âm nhạc**: `116 BPM` · `D Minor` · `4/4` · Độ dài lý tưởng `2:00 – 2:45` (Seamless Loop).
- **Nhạc cụ chủ đạo**: Cyberpunk/Sci-Fi Analog Bass Pulse, Cello & Viola Ostinato nhịp hành quân, Brass Swell trầm ấm, Tiếng gõ kim loại công nghiệp nhẹ (Metallic Percussion), Synth Pad không gian rộng.
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON)**:
  ```text
  Heroic sci-fi mecha hangar background music, modern orchestral electronic hybrid, 116 BPM, D minor, steady driving analog synth bass pulse, tactical military cello ostinato, noble low brass swells, crisp industrial mechanical percussion, wide atmospheric sci-fi pads, high-tech armored mobile suit briefing room vibe, confident heroic determination, balanced non-fatiguing loopable game lobby music, no vocals, strictly instrumental
  ```
- **Exclude / Negative Prompt**:
  ```text
  vocals, singing, lyrics, chaotic dubstep, overly aggressive screaming guitar, sad slow ballad, silence
  ```

---

### Track 3: `BGM_Battle_Combat` — Xung Kích Chiến Trường (Chiến đấu Thường · Story · Tập Luyện)
- **Tâm trạng**: Máu lửa, tốc độ cao, hùng mạnh, mỗi cú chém Beam Saber hay bắn Full Burst đều cảm giác "cháy máy".
- **Thông số âm nhạc**: `142 BPM` · `E Minor` · `4/4` · Độ dài lý tưởng `2:00 – 2:45` (Seamless Loop).
- **Nhạc cụ chủ đạo**: Dàn dây hành động tốc độ cao (Fast Aggressive Strings), Guitar điện đánh Riff dồn dập (Heavy Rock Rhythm Guitar), Kèn đồng Brass Stab uy lực, Bộ trống Rock + War Drums dập liên hồi, Lead Synth chói sáng kiểu anime Mecha.
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON)**:
  ```text
  High-energy heroic mecha anime battle theme, Hiroyuki Sawano inspired orchestral rock electronic hybrid, 142 BPM, E minor, fierce fast string ostinato, heavy distorted electric guitar riffs, powerful brass section stabs and heroic soaring melody, pounding hybrid rock drums and war taiko percussion, energetic synth lead, adrenaline pumping Gundam turn-based combat soundtrack, seamless high-intensity loop, crisp punchy mix, no vocals, strictly instrumental
  ```
- **Exclude / Negative Prompt**:
  ```text
  vocals, lyrics, singing, slow intro over 8 seconds, quiet ambient, acoustic guitar, country, reggae
  ```

---

### Track 4: `BGM_Battle_Boss` — Đại Chiến Lãnh Địa Boss (Boss · Challenge · Final Boss · Quái Mạnh Lv >= 15)
- **Tâm trạng**: Cực đại hùng mạnh, áp lực nghẹt thở, sử thi tối thượng, xứng tầm trận chiến sinh tử giữa Gundam & Boss khổng lồ.
- **Thông số âm nhạc**: `152 BPM` · `C Minor` · `4/4` · Độ dài lý tưởng `2:15 – 3:00` (Seamless Loop).
- **Nhạc cụ chủ đạo**: Dàn hợp xướng sử thi gầm vang (Epic Latin-style Dramatic Choir *chỉ hát âm nền/chant, không lời pop*), Dàn kèn đồng cực đại (Massive Trombones + Horns + Tuba Braams), Trống kép tốc độ cao (Double-Kick Metal/Industrial Drums + Timpani + Anvil Strikes), Violin & Guitar điện rượt đuổi kịch tính, Sub-Bass Drop chấn động.
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON — hoặc bật Epic Choir chants)**:
  ```text
  Colossal epic final boss mecha battle soundtrack, massive orchestral metal electronic hybrid, 152 BPM, C minor, thunderous low brass braams and heroic triumphant horns, dramatic epic choir chants, furious double-kick industrial percussion and heavy war drums, shredding electric guitar solo trading with frantic violin ostinato, earth-shaking sub-bass drops, intense desperate heroic climax, Armored Core meets Gundam Boss theme, seamless battle loop, studio mastered, no pop lyrics
  ```
- **Exclude / Negative Prompt**:
  ```text
  pop singing, English lyrics, rap, happy upbeat pop, acoustic, quiet lullaby, long silent breakdown
  ```

---

### Track 5: `BGM_Victory_Fanfare` — Khúc Khải Hoàn Chiến Thắng (Stinger 10–14 giây)
- **Tâm trạng**: Vỡ òa chiến thắng, vinh quang, oai hùng.
- **Thông số âm nhạc**: `132 BPM` · `D Major` · Độ dài `10 – 15s` (One-shot Fanfare, không lặp hoặc có đuôi pad nhẹ).
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON)**:
  ```text
  Short triumphant heroic orchestral fanfare for mecha game victory screen, 132 BPM, D major, glorious soaring brass trumpets and French horns victory chord progression, sparkling rapid strings crescendo, decisive timpani roll and crash cymbal hit, glowing futuristic synth chord resolution, victorious heroic pride, 12 seconds duration, strictly instrumental, no vocals
  ```

---

### Track 6: `BGM_Defeat_Tension` — Bại Trận & Tái Thiết (Stinger 10–12 giây)
- **Tâm trạng**: Bi tráng, nặng nề nhưng vẫn giữ khí chất chiến binh thép (không ủy mị).
- **Thông số âm nhạc**: `82 BPM` · `C Minor` · Độ dài `10 – 12s`.
- **Prompt dán trực tiếp vào Suno / Udio (Instrumental ON)**:
  ```text
  Solemn dramatic orchestral mecha defeat stinger, 82 BPM, C minor, deep mournful cello and low brass descending chords, distant resonant war drum thud, fading sci-fi power-down synth texture, dignified tragic battlefield aftermath, 10 seconds duration, strictly instrumental, no vocals
  ```

---

### Quy chuẩn Mastering & Xuất File cho Unity
| Thông số | Giá trị chuẩn | Lý do kỹ thuật |
| :--- | :--- | :--- |
| **Định dạng file** | `.ogg` (Vorbis, Quality `0.75`) hoặc `.wav` 16-bit PCM | Nhẹ bộ nhớ, hỗ trợ loop hoàn hảo không bị khoảng trắng đầu/cuối như `.mp3` |
| **Sample Rate** | `44,100 Hz` Stereo | Chuẩn Unity AudioMixer / Windows / Android |
| **Độ lớn (Loudness)** | `-14 LUFS` (Peak $\le -1.0\text{ dBTP}$) | Đủ dày và uy lực nhưng không át SFX tiếng súng Beam, kiếm Saber, Armor Break |
| **Zero-Crossing Loop** | Cắt đúng nhịp đầu Bar 1 & cuối Bar cuối | Lặp lại vô hạn mượt mà không phát tiếng "tách" |
| **Unity Import Settings** | `Load Type = Streaming` (hoặc `Compressed In Memory`), `Force To Mono = Off` | Tối ưu RAM và không gây lag khi chuyển scene |

---

## PHẦN 2: PROMPT CẤP CAO CHO AI AGENT TRIỂN KHAI HỆ THỐNG NHẠC NỀN TRONG UNITY (`AR_Transformer_Gundam`)

> Copy toàn bộ khối dưới đây để giao cho AI Coding Agent (hoặc yêu cầu triển khai ngay) nhằm tạo đầy đủ **C# Dynamic BGM Engine + Bộ tổng hợp nhạc nền chiến đấu Offline dự phòng + Tích hợp Settings & HUD** khớp 100% với codebase thực tế của dự án.

```markdown
Bạn là Senior Audio Engineer & Unity Gameplay Programmer cho dự án `AR_Transformer_Gundam` (Unity 6000.5.8f1, URP 17.5.0, New Input System, TextMeshPro).

Hãy xây dựng và tích hợp trọn vẹn **Hệ thống Nhạc nền Chiến đấu Hùng mạnh (Dynamic Epic Mecha BGM Engine)** vào dự án với 4 yêu cầu cốt lõi sau:

### 1. Kiến trúc `GundamBgmManager.cs` (DontDestroyOnLoad, Dual-Channel Crossfade)
Tạo file `Assets/GundamLobby/Audio/Runtime/GundamBgmManager.cs` (namespace `GundamLobby`):
- Singleton tự khởi tạo bằng `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]` — **KHÔNG cần sửa tay file `.unity` nào**.
- Sở hữu **2 `AudioSource` (Channel A & Channel B)** (`loop = true`, `spatialBlend = 0`, `ignoreListenerPause = false`) + **1 `AudioSource` cho Stinger** (`Victory` / `Defeat` one-shot) để thực hiện **Smooth Equal-Power Crossfade** (`0.8s – 1.4s`) khi chuyển trạng thái, hoàn toàn không khựng frame hay cắt ngang đột ngột.
- Định nghĩa `enum BgmState { None, Login, Lobby, Battle, Boss, BossClimax, Victory, Defeat, MutedByDomain }`.
- **Cơ chế ưu tiên nạp nhạc thông minh (Studio Override + Procedural Fallback)**:
  1. Ưu tiên nạp file phòng thu từ `Resources.Load<AudioClip>("BGM/BGM_Login_Title")`, `"BGM/BGM_Lobby_Hangar"`, `"BGM/BGM_Battle_Combat"`, `"BGM/BGM_Battle_Boss"`, `"BGM/BGM_Victory_Fanfare"`, `"BGM/BGM_Defeat_Tension"` (thư mục `Assets/GundamLobby/Audio/Resources/BGM/`).
  2. Nếu người dùng chưa kịp bỏ file Suno/Udio vào `Resources/BGM/`, tự động fallback sang bản nhạc WAV chiến đấu đa nhạc cụ được sinh sẵn bằng Python Studio Synthesizer (Mục 4 bên dưới) — đảm bảo vào game là có ngay nhạc nền chiến đấu hùng mạnh!
- **Điều khiển âm lượng độc lập & Lưu bền vững**:
  - `PlayerPrefs "Gundam.BgmVolume"` (mặc định `0.55f`, tách biệt với Master `AudioListener.volume` đang dùng trong `LobbyServices.cs` để không bao giờ át tiếng Beam Rifle / Saber / Armor Break).
  - `PlayerPrefs "Gundam.BgmMuted"` (mặc định `0`).
  - Phím tắt toàn cục **`[M]`** (New Input System `Keyboard.current.mKey`, bỏ qua khi đang nhập text trong `TMP_InputField` ở màn hình Login hoặc Settings!) để bật/tắt nhanh nhạc nền mọi lúc.
- **Tự động Ducking thông minh (Dynamic Mixing)**:
  - Khi trận đấu Pause → hạ âm lượng BGM xuống `35%` trong `0.25s` (tạo cảm giác không gian chiến thuật tĩnh lại).
  - Khi **`BossDomainController.IsDomainRunning == true`** (Lãnh Địa Boss Audition mở lên và `AuditionBeatSynth` 124 BPM đang chạy) → tự động fade BGM chiến đấu về `0%` trong `0.25s` để **TUYỆT ĐỐI không bị chồng 2 bản nhạc lệch nhịp**, và tự động swell BGM Boss trở lại trong `0.7s` ngay khi thoát Lãnh Địa!
  - Khi Boss HP xuống `<= 50%` (hoặc Player đạt `Full Burst 5/5` trong trận Boss) → kích hoạt hiệu ứng **Boss Climax Escalation** (tăng nhẹ `volume` +8%, `pitch` 1.00 → 1.035 mượt mà hoặc chuyển sang track `BGM_Battle_Boss_Phase2` nếu có).
  - Khi `Victory` hoặc `Defeat` xuất hiện → fade out BGM trận đấu trong `0.35s` và phát Stinger `BGM_Victory_Fanfare` / `BGM_Defeat_Tension`.

### 2. Tự động Định tuyến Nhạc theo Trạng thái Thực tế của Game (Zero-Touch Scene YAML)
Gắn kết sạch sẽ với các điểm điều phối hiện có trong dự án:
- **`Assets/GundamLobby/Onboarding/Runtime/AuthOverlayUi.cs`**:
  - Khi màn hình Đăng nhập/Đăng ký mở (`IsBlocking == true`) → phát `BgmState.Login`.
  - Khi đăng nhập / Chơi Khách thành công và đóng Overlay vào Sảnh 3D → crossfade mượt (`1.2s`) sang `BgmState.Lobby`.
- **`Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryArenaHost.cs`** & **`StoryBattleController.cs`**:
  - Khi vào trận thường / Tutorial / Training → phát `BgmState.Battle`.
  - Khi vào trận Boss / Challenge / Final Domain Boss / Map 6 Boss / Quái mạnh (`plan.isBoss || isMap6FinalBoss || isBossArena || SortieSession.IsChallenge || plan.globalLevel >= 15`) → phát `BgmState.Boss`.
  - Theo dõi `bossDomain.IsDomainRunning`, `paused`, `Victory`, `Defeat` và HP Boss <= 50% để tự động Ducking / Climax / Stinger.
  - Khi quay về Sảnh Lobby → crossfade mượt về `BgmState.Lobby`.

### 3. Tích hợp UI Điều chỉnh Nhạc nền (Tiếng Việt 100%, chuẩn font `Lobby Vietnamese SDF`)
- **`Assets/GundamLobby/Progression/Runtime/LobbyServices.cs`** (mục `SETTINGS`):
  - Giữ nguyên nút `ÂM LƯỢNG TỔNG` (`AudioListener.volume`) và bổ sung dòng **`NHẠC NỀN (BGM)   XX%`** với các nút **`- 10%`**, **`+ 10%`**, và nút **`TẮT NHẠC` / `BẬT NHẠC`**.
- **Nút Loa gọn gàng ở Màn hình Đăng nhập (`AuthOverlayUi.cs`) & góc HUD Chiến đấu (`StoryBattleHud.Layout.cs`)**:
  - Thêm nút nhỏ gọn `[M] NHẠC: BẬT` / `[M] NHẠC: TẮT` dùng font `Lobby Vietnamese SDF` (tuyệt đối không dùng emoji/glyph lỗi `□` như `🔊`/`🔇`).

### 4. Bộ Sinh Nhạc Nền Chiến Đấu Hùng Mạnh Offline (`Tools/AudioGen/generate_epic_bgm.py`)
Tạo script Python sử dụng `numpy` + `scipy` (không cần internet, chạy dưới 15 giây) sinh trọn bộ 6 file `.wav` Stereo `44.1 kHz` chất lượng cao, lưu trực tiếp vào `Assets/GundamLobby/Audio/Resources/BGM/`:
- Thiết kế kiến trúc tổng hợp đa tầng **Epic Mecha Symphonic-Electronic** chuẩn nhạc lý:
  1. **War Drums & Hybrid Percussion**: Sub-kick 50Hz nén chặt, Taiko boom trầm sâu, Snare công nghiệp cắt ngang, Hi-hat 16th-note tạo xung lực tốc độ, Anvil/Metallic hit ở điểm nhấn nhịp 1.
  2. **Epic Brass Ensemble**: Multi-detuned Sawtooth + Low-pass Filter Envelope mô phỏng kèn French Horn & Trombone chơi hợp âm power-fifth & giai điệu chiến thắng anh hùng (D Minor / E Minor / C Minor).
  3. **Spiccato Ostinato Strings**: Dàn dây 16th-note / 8th-note nhịp dồn dập xuyên suốt (đặc trưng nhạc chiến đấu Gundam / Hiroyuki Sawano).
  4. **Driving Synth Bass & Distorted Rhythm Guitar**: Sub-bass giữ nền vững chắc + Power-chord overdrive tăng sức nặng chiến đấu.
  5. **Heroic Lead Melody & Choir Pad**: Giai điệu chủ đạo hùng tráng vút cao ở điệp khúc (Chorus) + Formant Choir Pad cho `BGM_Battle_Boss`.
  6. **Stereo Widening + Algorithmic Hall Reverb + Soft-Clip Limiter (-14 LUFS)** và đảm bảo **Seamless Beat-Exact Loop** (không bị khựng ở điểm lặp).
- Lưu ý: Sau này người dùng chỉ cần ghi đè file `.ogg`/`.mp3`/`.wav` tải từ **Suno AI / Udio** cùng tên vào `Assets/GundamLobby/Audio/Resources/BGM/` là hệ thống tự đổi sang nhạc phòng thu mà không cần sửa bất kỳ dòng code C# nào!

### 5. Tiêu chuẩn Kiểm thử Bắt buộc
1. Chạy `python Tools/AudioGen/generate_epic_bgm.py` tạo đủ 6 file WAV trong `Assets/GundamLobby/Audio/Resources/BGM/`, kiểm tra không bị clip (`peak <= 0.98`), không có NaN/Inf, đúng độ dài chia hết cho nhịp BPM.
2. Chạy `dotnet build Assembly-CSharp.csproj` và `Unity_GetConsoleLogs` xác nhận **0 Error(s)**.
3. Xác nhận không trùng âm thanh khi vào **Boss Domain Audition**, hoạt động đúng phím **`[M]`**, và lưu bền vững `Gundam.BgmVolume` / `Gundam.BgmMuted` qua `PlayerPrefs`.
```

---

## PHẦN 3: BẢNG TÓM TẮT ĐỊNH TUYẾN NHẠC THEO NGỮ CẢNH GAME

| Trạng thái game | Track BGM | BPM / Giọng | Hành vi động (Dynamic Behavior) |
| :--- | :--- | :--- | :--- |
| Màn hình Đăng nhập / Đăng ký | `BGM_Login_Title` | `124 BPM · Dm` | Fade-in mượt `1.2s`, có nút `[M]` bật/tắt góc trên |
| Sảnh 3D Hangar / Shop / Weaponry | `BGM_Lobby_Hangar` | `116 BPM · Dm` | Crossfade `1.2s` sau khi đăng nhập thành công |
| Chiến đấu Thường / Story / Tập luyện | `BGM_Battle_Combat` | `142 BPM · Em` | Crossfade `0.8s` khi xuất kích, hạ còn `35%` khi Pause |
| Trận Boss / Challenge / Quái mạnh | `BGM_Battle_Boss` | `152 BPM · Cm` | Tăng cao trào khi Boss HP $\le 50\%$ hoặc Full Burst |
| Boss Domain (Minigame Audition) | *(Tự động Duck về 0%)* | `124 BPM` | Nhường hoàn toàn cho `AuditionBeatSynth`, swell lại khi thoát |
| Chiến thắng / Thất bại | `BGM_Victory_Fanfare` / `BGM_Defeat_Tension` | `132 / 82 BPM` | Phát Stinger một lần rồi trở lại yên lắng |
