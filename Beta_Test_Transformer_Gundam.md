# Beta Test Master Plan — AR Transformer Gundam

> **Mục tiêu tài liệu**: Kế hoạch kỹ thuật chi tiết, có thể giao trực tiếp cho Agent/Team triển khai để hoàn thiện bản **Beta Test** của **AR_Transformer_Gundam** (Unity `6000.5.8f1`, URP, FastAPI Backend).  
> **Ngày lập kế hoạch**: 2026-12-08  
> **Phạm vi**: Khắc phục hiển thị scale `1.3x` -> `1.0x`, Quản lý Data theo từng người chơi (khởi đầu chỉ có **ONEX**, các Gundam khác phải mua), Đa ngôn ngữ **English / Tiếng Việt** triệt để (0% pha trộn), Hệ thống **Settings** hoàn chỉnh, Hệ thống **Audio & Sound Design** toàn game (BGM + UI + toàn bộ chiêu thức Gundam), và các hạng mục **Beta Polish** còn thiếu.

---

## 0. Tóm tắt hiện trạng sau khi kiểm toán (Codebase Audit Summary)

| Hạng mục | Hiện trạng phát hiện trong project | Vấn đề cần xử lý |
|---|---|---|
| **Scale & Chất lượng hình ảnh** | Active URP là `Unicorn Mobile Pipeline` có `renderScale = 0.85`, `MSAA = 1` (tắt), `shadowRes = 1024`; Editor GameView trong `UserSettings/Layouts/default-6000.dwlt` đang zoom `m_Scale = 1.25` (~1.3x) và bật `LowResolutionForAspectRatios`; `ProjectSettings` mặc định `1280x720` Windowed; 12 Canvas trong `HomeLobby.unity` dùng lẫn lộn `matchWidthOrHeight` (`0`, `0.5`, `1`); `InventoryPreview.renderTexture` & `GundamStoryJournal` tắt MSAA. | Hình bị phóng to, răng cưa, vỡ pixel rõ rệt trên màn hình PC. Cần đưa toàn bộ về chuẩn sắc nét **`1.0x`**, bật MSAA và tách preset PC/Mobile. |
| **Quản lý Data & Starter Gundam** | `PlayerProgress.cs` (`Normalize`, `SwitchAccount`, `Data`), `Backend/app/auth.py` (`_default_account_save`), `Backend/app/main.py` (`default_save_data`), `EconomyRules.cs`, `ShopCatalog.asset`, `PlayerSelectionData.cs`, `StrikerSelectionController.cs` đang hardcode `Unicorn` làm mặc định và tự động tặng cả `Unicorn` + `Extreme`. `main.py` và `auth.py` còn lệch số Credits khởi đầu (`17020` vs `1500`). `PlayerPrefs` của `ActiveStriker` chưa tách theo `playerId`. | Sai yêu cầu khởi đầu (phải chỉ có **ONEX** = `Extreme`, còn lại khóa và mua trong Shop). Nguy cơ lẫn data giữa các tài khoản trên cùng máy và thiếu xác thực Bearer token khi PUT/GET save. |
| **Ngôn ngữ (EN / VI)** | `VietnameseLocalizer.cs` là script quét `TMP_Text` một chiều (ép dịch sang tiếng Việt, không có công tắc đổi EN/VI, không lưu chuỗi gốc tiếng Anh). Hơn **45 file C#** (`GameItems.cs`, `LobbyServices.cs`, `ShopController.cs`, `PlayerProgress.Items.cs`, `AuthOverlayUi.cs`, `TutorialCatalog.cs`, `BattleHUD.cs`, `StoryBattleHud`, `Campaign*`, `BossDomain*`, `Backend/app/auth.py`) đang hardcode lẫn lộn Anh – Việt. | Giao diện pha trộn Anh/Việt nặng, không thể chuyển qua lại sạch sẽ giữa 100% English và 100% Tiếng Việt. |
| **Hệ thống Settings** | `LobbyServices.Settings()` chỉ có nút `-10% / +10%` chỉnh `AudioListener.volume`, 1 nút Fullscreen và ô nhập Cloud URL/PlayerId. Chưa có Settings trong trận (Pause Menu). | Thiếu toàn bộ điều chỉnh âm thanh theo kênh (Master/BGM/SFX/UI), đồ họa (Resolution, Render Scale, Quality, MSAA, FPS, VSync), Ngôn ngữ, Điều khiển. |
| **Âm thanh (BGM & SFX)** | Không có `AudioManager`, không có `AudioMixer`, **Lobby & Battle hoàn toàn im lặng không có nhạc nền**. Âm thanh chiến đấu chỉ là synth sơ sài (`UnicornCombatEffects.cs`, `RougeSkillPresentation.cs`, 6 file `TurnBasedBattle/Audio/Synth_*.wav`). Không có UI SFX (click, hover, mua đồ, nâng cấp, mở hòm). | Trải nghiệm thiếu sức sống, chiêu thức Gundam chưa có âm thanh đặc trưng, âm lượng không kiểm soát được theo nhóm. |
| **Thiếu sót bổ sung phát hiện thêm** | `PlayerProgress.EquipSkin` chỉ hỗ trợ `Unicorn` và `StrikeRouge` (bỏ quên `Extreme` / ONEX); chưa có Pause Menu chuẩn trong trận; chưa có Loading Screen chuyển scene mượt; `ShopCatalog.asset` chưa có mục `gundam:Extreme`; chưa có test tự động cho bộ tiêu chí Beta. | Cần bổ sung vào plan để bản Beta Test chạy trọn vẹn, không cụt luồng. |

---

## 1. Giai đoạn 1 — Chuẩn hóa hiển thị Scale `1.0x` & Khử vỡ pixel (Priority: P0)

### 1.1. Nguyên nhân gốc & mục tiêu
Đưa toàn bộ pipeline hiển thị từ trạng thái bị phóng đại/nội suy (`renderScale = 0.85`, GameView `1.25x–1.3x`, cửa sổ `1280x720`, không MSAA) về chuẩn sắc nét **`1.0x` Native Resolution**.

### 1.2. Hạng mục cần sửa chi tiết
1. **URP Render Pipeline Assets (`Assets/Settings/`)**:
   - Kiểm tra `Unicorn Mobile Pipeline` (hiện đang gán làm Active URP): đặt `m_RenderScale = 1.0` (thay vì `0.85`).
   - Tạo / chuẩn hóa 2 URP Asset trong `QualitySettings`:
     - **`URP-PC-High.asset`** (dùng cho StandaloneWindows64): `renderScale = 1.0`, `msaaSampleCount = 4` (4x MSAA), `mainLightShadowmapResolution = 2048`, `upscalingFilter = Auto` (tắt nội suy khi scale = 1.0).
     - **`URP-Mobile-Balanced.asset`** (dùng cho Android): `renderScale = 1.0`, `msaaSampleCount = 2` (2x MSAA), `mainLightShadowmapResolution = 1024`.
   - Gán mặc định Quality Level cho PC là `High` (`URP-PC-High`) trong `ProjectSettings/QualitySettings.asset`.
2. **Độ phân giải mặc định & Fullscreen (`ProjectSettings/ProjectSettings.asset`)**:
   - Đổi `defaultScreenWidth = 1920`, `defaultScreenHeight = 1080`.
   - Đổi `fullScreenMode` cho PC sang `FullScreenWindow` (Borderless Fullscreen) để khớp 1:1 với pixel màn hình Windows và không bị Windows DPI scaling (125%/150%) làm mờ.
3. **Chuẩn hóa Unity Editor GameView (`UserSettings/Layouts/default-6000.dwlt` & Editor Script)**:
   - Tạo Editor utility menu `Gundam/Display/Reset Editor GameView To 1.0x`: đặt `GameView` về `1920x1080` (hoặc `16:9` Full HD), `m_Scale = 1.0`, tắt `Low Resolution Aspect Ratios` (`false`).
4. **Chuẩn hóa toàn bộ `CanvasScaler` (12 Canvas trong `HomeLobby.unity` + Battle/Story/Challenge/TurnBased)**:
   - Thống nhất `uiScaleMode = ScaleWithScreenSize`, `referenceResolution = (1920, 1080)`, `scaleFactor = 1.0`.
   - Viết helper chung `UiCanvasScalerHelper.Fit16x9(CanvasScaler scaler)` (dùng chung cho `HomeLobbyDashboard`, `ShopController`, `InventoryPanel`, `StrikerSelectionController`, `WeaponryController`, `BattleController`, `LobbyServices`, `AuthOverlayUi`, `GundamStoryJournal`, `ChallengeScreenView`, `BattleHUD`):
     - `matchWidthOrHeight = (Screen.width / (float)Screen.height >= 16f / 9f) ? 1f : 0f;` (không dùng lẫn lộn `0`, `0.5`, `1`).
   - Đảm bảo mọi `Sprite` UI và `TMP_FontAsset` có `Filter Mode = Bilinear`, `Mip Maps = Off`, `Compression = None` (hoặc High Quality) cho icon/UI sắc nét.
5. **Khử răng cưa RenderTexture 3D Preview**:
   - `Assets/Game/Features/MainMenu/Lobby/Inventory/InventoryPreview.renderTexture` & `InventoryBuilder.cs`: bật `antiAliasing = 4` (fallback `2` trên Android).
   - `GundamStoryJournal.cs` (`stageTexture`): bật `antiAliasing = 4`.
   - Đảm bảo kích thước RenderTexture khớp tỷ lệ khung hiển thị (`1:1` cho Inventory, `840x996` -> `1050x1245` cho Story Journal) để không bị giãn ảnh.

### 1.3. Tiêu chí nghiệm thu (Acceptance Criteria)
- `UniversalRenderPipelineAsset.renderScale == 1.0f` và `msaaSampleCount >= 4` trên PC.
- Build Windows chạy ở `1920x1080` (hoặc native monitor) không mờ chữ, không răng cưa nặng ở viền Gundam và khung HUD.
- GameView trong Unity Editor hiển thị đúng `1x` (không còn `1.25x` / `1.3x`).

---

## 2. Giai đoạn 2 — Quản lý Data theo từng người chơi & Cơ chế Starter ONEX (Priority: P0)

### 2.1. Quy tắc nghiệp vụ cốt lõi
1. **Mỗi người chơi có 1 hồ sơ (Profile) hoàn toàn độc lập**, định danh bằng `playerId` (từ Backend Account hoặc Local Vault / Guest ID). Không bao giờ lẫn dữ liệu giữa 2 tài khoản trên cùng 1 máy.
2. **Tài khoản mới tạo (Fresh Account)**:
   - **Chỉ sở hữu duy nhất 1 Gundam khởi đầu: `Extreme` (ONEX — EXtreme Application ONEXtreme Gundam)**.
   - `activeGundam = "Extreme"`.
   - **Tất cả Gundam còn lại** (`Unicorn`, `StrikeRouge`, và các Gundam khác trong Roster) đều ở trạng thái **KHÓA (Locked)** và **phải mua bằng Credits trong Shop** (hoặc mở khóa bằng sự kiện/mốc sau này).
   - Tài nguyên khởi đầu thống nhất 100% giữa Client & Backend:
     - `credits = 1500` (đủ trải nghiệm nâng cấp/mua tiếp tế cơ bản, chưa đủ mua ngay Gundam thứ 2 -> tạo động lực chơi Story/Challenge kiếm Credits).
     - `crystals = 100`
     - `fCores = 2`
     - `inventorySlots = 10`
     - `items`: `xp_chip x3`, `credit_cache x1`, `assault_module x1`.

### 2.2. Kiến trúc dữ liệu & Bảng giá Gundam (`EconomyRules` + `ShopCatalog`)
- Cập nhật `EconomyRules.cs` & `Resources/GundamEconomyRules.asset`:
  - `startingCredits = 1500`, `startingCrystals = 100`, `startingFCores = 2`.
  - Bảng giá Gundam có thể cấu hình (thay thế ternary cứng `id == "Unicorn" ? 0 : strikeRougePrice`):
    - `Extreme` (ONEX): **`0` Credits** (Starter — tặng sẵn khi tạo tài khoản).
    - `Unicorn`: **`8,000` Credits** (Purchasable in Shop).
    - `StrikeRouge`: **`10,000` Credits** (Purchasable in Shop).
    - Dự phòng mở rộng cho các unit trong `StrikerCatalog` khi mở khóa playable về sau (`RX78`, `Justice`, `BlueFlame`, `HaoLing`, `Kamiki`, `SkyDefender`) — đánh dấu rõ `isPlayable` vs `comingSoon` để không cho mua nhầm unit chưa có combat profile.
- Cập nhật `ShopCatalog.asset` & `ShopController.cs`:
  - Thêm mục `gundam:Extreme` (ONEX — hiển thị `OWNED / ĐÃ SỞ HỮU` với tài khoản mới).
  - Cập nhật `gundam:Unicorn` có `price = 8000` (không còn `price = 0`).
  - Giữ `gundam:StrikeRouge` có `price = 10000`.
- Bổ sung **Skin cho ONEX (`Extreme`)**:
  - Thêm `public int extremeSkin;` vào `PlayerProgress.SaveData`.
  - Cập nhật `PlayerProgress.EquippedSkin(id)` và `PlayerProgress.EquipSkin(id, skin)` để hỗ trợ `"Extreme"` ngang hàng với `"Unicorn"` và `"StrikeRouge"`.

### 2.3. Các file bắt buộc đồng bộ (Client + Backend)
| File | Thay đổi chi tiết |
|---|---|
| `Assets/Game/Features/MainMenu/Lobby/Progression/Runtime/PlayerProgress.cs` | Đổi `activeGundam = "Extreme"`. Trong `Normalize(SaveData)`: chỉ đảm bảo `s.gundams.Contains("Extreme")`, **BỎ dòng ép thêm `"Unicorn"`**. Nếu `activeGundam` rỗng hoặc không sở hữu -> fallback `"Extreme"`. Tăng `schema = 4` (migration sạch cho account mới, không ghi đè mất Gundam đã mua của account cũ nếu họ đã mua hợp lệ, hoặc cung cấp flag reset Beta DB). |
| `Assets/Game/Features/Characters/Scripts/PlayerSelectionData.cs` | Đổi `DefaultId = "Extreme"`. Đổi `PreferenceKey` sang đọc/ghi theo `playerId` (`"GundamLobby.ActiveStriker." + ActiveAccountId`) để không bị dính Gundam của tài khoản trước khi đổi tài khoản. |
| `Assets/Game/Features/MainMenu/Lobby/Striker/Runtime/StrikerSelectionController.cs` | Đổi fallback `"Unicorn"` -> `"Extreme"`. Khi chọn Gundam chưa sở hữu: hiển thị trạng thái **LOCKED / CHƯA SỞ HỮU** + giá Credits + nút **"BUY IN SHOP / MUA TRONG CỬA HÀNG"** (nhảy thẳng tới đúng item đó trong `ShopController`), **tuyệt đối không cho Equip** Gundam chưa mua. |
| `Assets/Game/Features/MainMenu/Lobby/Progression/Runtime/LobbyServices.cs` | Cập nhật `Profile()` hiển thị chính xác tổng số playable Gundam đang sở hữu (`1/3`, `2/3`, `3/3`) và đồng bộ khi đổi tài khoản. |
| `Assets/Game/Features/World/CampaignSystem/Scripts/Runtime/CampaignProgress.cs` | Kiểm tra & cô lập key `PlayerPrefs` của tiến trình Campaign/Challenge theo `playerId` (hoặc đưa vào `PlayerProgress.SaveData.clearedStages` làm nguồn dữ liệu duy nhất — Single Source of Truth) để mỗi tài khoản có tiến trình màn chơi riêng và đồng bộ lên Cloud. |
| `Assets/Game/Features/MainMenu/Lobby/Onboarding/Runtime/AuthSession.cs` | Khi `Logout`: xóa sạch cache RAM (`PlayerProgress.ClearSession()`, `CampaignProgress.ClearSession()`, `OnlineSquadPanel`, `ActiveStriker` runtime), KHÔNG xóa dữ liệu lưu theo `playerId` của account khác. Khi `Login/Register`: nạp đúng `SaveData` của `playerId` đó, gọi `SyncFromAccount()` trên toàn bộ UI. |
| `Backend/app/auth.py` | Sửa `_default_account_save`: `"activeGundam": "Extreme"`, `"gundams": ["Extreme"]`, `"extremeSkin": 0`, `"fCores": 2`, `"schema": 4`, `"language": "vi"`. |
| `Backend/app/main.py` | Sửa `default_save_data` khớp 100% với `_default_account_save` (dùng chung 1 hàm helper để tránh lệch giữa `auth.py` và `main.py`!). Thêm kiểm tra `Authorization: Bearer <token>` (hoặc xác thực ownership `pid == player_id`) cho `GET/PUT /api/player/{player_id}` và `POST /api/player/{player_id}/victory`. |
| `Assets/Game/Features/MainMenu/Lobby/Progression/Runtime/CloudSyncClient.cs` | Gửi header `Authorization: Bearer <AuthToken>` trong mọi request đồng bộ player. Xử lý conflict bằng `version` + `updatedAt`: nếu Cloud mới hơn Local -> prompt hoặc auto-merge an toàn; nếu Offline -> xếp hàng pending push khi có mạng trở lại. |

### 2.4. Tiêu chí nghiệm thu
- Tạo tài khoản A mới -> vào game thấy **ONEX (`Extreme`)** đứng ở Hangar; vào `Switch Gundam` thấy `Unicorn` và `Strike Rouge` bị khóa; vào `Shop` thấy mua được `Unicorn` (8,000) và `Strike Rouge` (10,000).
- Tài khoản A mua `Unicorn` -> Đăng xuất -> Tạo tài khoản B mới -> Tài khoản B **chỉ có ONEX**, không bị dính `Unicorn`, Credits, hay tiến trình màn chơi của tài khoản A.
- Đăng nhập lại tài khoản A (kể cả trên máy khác qua Backend Cloud) -> còn nguyên `Unicorn`, đồ trong kho, cấp độ và màn đã vượt.

---

## 3. Giai đoạn 3 — Hệ thống Đa ngôn ngữ chuẩn 2 chiều (English ↔ Tiếng Việt) (Priority: P0)

### 3.1. Vấn đề của kiến trúc cũ
`VietnameseLocalizer.cs` hiện tại quét `TMP_Text` định kỳ và thay chữ tiếng Anh sang tiếng Việt theo `ExactMap`. Cách này có 3 nhược điểm chí mạng:
1. Không thể chuyển ngược về **100% English** vì chuỗi gốc bị ghi đè và nhiều script C# hardcode sẵn tiếng Việt (`GameItems.cs`, `LobbyServices.cs`, `ShopController.cs`, `AuthOverlayUi.cs`, `PlayerProgress.Items.cs`, `TutorialCatalog.cs`, `Backend/app/auth.py`).
2. Các chuỗi động (format số, toast, tên kỹ năng, mô tả nhiệm vụ, nút trong trận) không khớp `ExactMap` -> gây ra tình trạng **pha trộn Anh – Việt**.
3. Quét `FindObjectsByType<TMP_Text>` lặp lại gây tốn CPU và giật nhẹ khi mở UI.

### 3.2. Kiến trúc `LocalizationManager` mới (`Assets/Game/Core/Localization/`)
1. **Enum & Persistence**:
   - `public enum GameLanguage { English = 0, Vietnamese = 1 }`
   - Lưu trong `GameSettingsManager` (`PlayerPrefs` key `Gundam.Settings.Language` + đồng bộ trong `SaveData.preferredLanguage`).
   - Hỗ trợ đổi ngôn ngữ **tức thì (Hot-Swap)** không cần reload scene, phát sự kiện `public static event Action<GameLanguage> LanguageChanged;`.
2. **Kho từ điển tập trung (String Tables)**:
   - `Assets/Game/Resources/Localization/en.json`
   - `Assets/Game/Resources/Localization/vi.json`
   - Nhóm key theo namespace rõ ràng:
     - `auth.*` (Đăng nhập, Đăng ký, Chế độ khách, lỗi validation)
     - `nav.*` (Lobby, Laboratory, Battle, Inventory, Shop, Weaponry, Story, Settings...)
     - `lobby.*` (Hangar labels, System clock `System Time` / `Giờ hệ thống`, Activity log)
     - `settings.*` (Tất cả tab, slider, dropdown, thông báo lưu cài đặt)
     - `gundam.*` (Tên, role, mô tả, tên & mô tả 4 kỹ năng cho từng Gundam: ONEX, Unicorn, Strike Rouge...)
     - `shop.*`, `inventory.*`, `weaponry.*`, `striker.*`, `item.<id>.name`, `item.<id>.desc`, `item.<id>.summary`
     - `battle.*`, `story.*`, `challenge.*`, `campaign.*`, `boss.*`, `pause.*`
     - `tutorial.*` (Toàn bộ bước hướng dẫn tân thủ + BattleTutorialCoach)
     - `profile.*`, `mail.*`, `mission.*`, `cloud.*`, `err.*` (Mã lỗi thống nhất cho cả Client & Backend)
3. **API & Component**:
   - `Loc.Get(string key)` và `Loc.Format(string key, params object[] args)` — gọn nhẹ, fallback hiển thị `[MISSING:key]` trong Editor Dev build để dễ bắt sót 100%.
   - `LocalizedText : MonoBehaviour` gắn lên các `TMP_Text` tĩnh trong Scene/Prefab (tự đăng ký `LanguageChanged`, tự đổi font).
   - **Quản lý Font tự động (`LocFontResolver`)**:
     - Khi `GameLanguage.Vietnamese`: ưu tiên `Lobby Vietnamese SDF` (có đủ dấu tiếng Việt), fallback `LiberationSans SDF`.
     - Khi `GameLanguage.English`: dùng font hiển thị chuẩn `Lobby HUD SDF` / `Inventory Barlow Condensed SDF` (sắc nét cho UI sci-fi).
4. **Chuẩn hóa Backend Error Codes (`Backend/app/auth.py` & `main.py`)**:
   - Trả thêm trường `"errorCode"` (ví dụ `AUTH_USERNAME_EXISTS`, `AUTH_INVALID_CREDENTIALS`, `AUTH_TOKEN_EXPIRED`) bên cạnh `"detail"` để Client dịch sang đúng ngôn ngữ người chơi đang chọn.
5. **Loại bỏ / Vô hiệu hóa `VietnameseLocalizer.cs`**:
   - Sau khi chuyển toàn bộ 45+ file sang `Loc.Get(...)` và `LocalizedText`, gỡ `VietnameseLocalizer` để tránh đè text ngoài ý muốn.

### 3.3. Danh sách khu vực bắt buộc chuyển đổi 100% sang `Loc.Get`
- **Auth & Onboarding**: `AuthOverlayUi.cs`, `AuthSession.cs`, `TutorialCatalog.cs`, `TutorialDirector.cs`, `TutorialSpotlightUi.cs`, `BattleTutorialCoach.cs`.
- **Lobby & Progression**: `HomeLobbyDashboard.cs`, `HomeLobbyController.cs`, `LobbyScreenData.cs`, `LobbyNavigationBar.cs`, `LobbyServices.cs`, `CloudSyncClient.cs`, `OnlineSquadPanel.cs`, `OnlineBattleSync.cs`, `GundamStoryJournal.cs`, `PlayerProgress.cs`, `PlayerProgress.Items.cs`, `GameItems.cs`, `GundamEquipment.cs`, `LobbyStatUpgradePanel.cs`, `StrikerDesignController.cs`.
- **Shop / Inventory / Striker / Weaponry**: `ShopController.cs`, `ShopItemCard.cs`, `InventoryPanel.cs`, `InventoryItemTile.cs`, `StrikerSelectionController.cs`, `StrikerRosterCard.cs`, `WeaponryController.cs`, `WeaponryLoadout.cs`, `EnglishLobbyStats.cs`.
- **Battle / Story / Challenge / World**: `BattleController.cs`, `BattleHUD.cs`, `TurnBattleManager.cs`, `StoryBattleController.cs`, `StoryBattleHud.*.cs`, `ChallengeSelectionUI.cs`, `ChallengeScreenView.cs`, `CampaignAtlasMap.cs`, `CampaignBattleMenu.cs`, `CampaignTransitionOverlay.cs`, `AuditionMinigameHud.cs`, `BossHudBar.cs`, `BiogearExplorer.cs`, `UnicornBattleHud.cs`, `ExtremeBattleHud.cs`.

### 3.4. Công cụ kiểm tra sót dịch tự động (Editor Validator)
- Viết Editor menu `Gundam/Localization/Audit Parity & Hardcoded Strings`:
  1. Kiểm tra `en.json` và `vi.json` có tập key **khớp 100%** (không thiếu key nào ở bất kỳ ngôn ngữ nào, không chuỗi rỗng).
  2. Quét toàn bộ `Assets/Game/**/*.cs` phát hiện chuỗi tiếng Việt cứng còn sót ngoài file localization.
  3. Chụp screenshot tự động các màn hình chính ở cả 2 chế độ **English** và **Vietnamese** để đối chiếu trực quan.

---

## 4. Giai đoạn 4 — Hệ thống Settings hoàn chỉnh (Lobby + In-Battle) (Priority: P1)

### 4.1. Kiến trúc `GameSettingsManager` (`Assets/Game/Core/Settings/`)
- Singleton persistent (`DontDestroyOnLoad`), khởi tạo tự động trước khi vào Lobby qua `[RuntimeInitializeOnLoadMethod]`.
- Data model `GameSettingsData` (lưu JSON tại `Application.persistentDataPath/settings.json` + mirror key cơ bản vào `PlayerPrefs`):
  ```csharp
  public sealed class GameSettingsData
  {
      // Audio
      public float masterVolume = 0.85f;
      public float bgmVolume = 0.70f;
      public float sfxVolume = 0.90f;
      public float uiVolume = 0.80f;
      public bool masterMuted = false;
      public bool bgmMuted = false;
      public bool sfxMuted = false;

      // Display & Graphics
      public int displayMode = 0; // 0: Borderless Fullscreen, 1: Exclusive Fullscreen, 2: Windowed
      public int resolutionWidth = 1920;
      public int resolutionHeight = 1080;
      public float renderScale = 1.0f; // Mặc định đúng chuẩn 1.0x
      public int qualityLevel = 2; // 0: Low, 1: Medium, 2: High, 3: Ultra
      public int msaaLevel = 4; // 1 (Off), 2, 4
      public int targetFps = 60; // 30, 60, 120, -1 (Unlimited)
      public bool vSync = true;
      public bool postProcessing = true;
      public bool screenShake = true;

      // Language
      public GameLanguage language = GameLanguage.Vietnamese;

      // Gameplay & Controls
      public float cameraSensitivity = 1.0f;
      public bool invertCameraY = false;
      public float battleSpeed = 1.0f; // 1.0x / 1.5x / 2.0x
      public bool showDamageNumbers = true;
  }
  ```

### 4.2. Giao diện Settings Modal (`SettingsPanelUI.cs`) — 5 Tab khoa học
Thay thế hoàn toàn trang `Settings()` sơ sài hiện tại trong `LobbyServices.cs`, dùng chung cho cả **HomeLobby** và **Pause Menu trong trận**:

1. **Tab 1 — Audio / Âm thanh**:
   - 4 thanh trượt `Slider` mượt (0% – 100%) + nút Mute nhanh cho: **Master**, **BGM (Nhạc nền)**, **Combat SFX (Hiệu ứng chiến đấu)**, **UI SFX (Âm thanh giao diện)**.
   - Nút **Test Sound** phát 1 chuỗi âm mẫu (beam + UI chime) để người chơi nghe chỉnh ngay lập tức.
2. **Tab 2 — Graphics / Đồ họa**:
   - Chế độ màn hình (`Borderless Fullscreen` / `Fullscreen` / `Windowed`).
   - Độ phân giải (`1920x1080`, `1600x900`, `1280x720`, hoặc Native màn hình).
   - **Render Scale**: mặc định **`1.0x`**, bước `0.05` (`0.75x` – `1.25x`), hiển thị rõ nhãn `1.00x (Native - Recommended)`.
   - Chất lượng đồ họa (`Low` / `Medium` / `High` / `Ultra`), **MSAA** (`Off` / `2x` / `4x`), **FPS Limit** (`30` / `60` / `120` / `Unlimited`), **V-Sync**, **Post-Processing**, **Screen Shake**.
   - Nút `Reset Defaults` (Đặt lại mặc định).
3. **Tab 3 — Language / Ngôn ngữ**:
   - 2 thẻ chọn lớn trực quan: **ENGLISH (EN)** và **TIẾNG VIỆT (VI)** kèm trạng thái `ACTIVE`.
   - Áp dụng ngay lập tức cho toàn bộ giao diện đang mở (kể cả chính cửa sổ Settings).
4. **Tab 4 — Controls & Gameplay / Điều khiển**:
   - Thanh trượt `Camera Sensitivity`, công tắc `Invert Y`, tốc độ trận đấu mặc định (`1x` / `2x`), bật/tắt số sát thương.
   - Bảng tra cứu phím tắt (`WASD`, `Mouse Drag`, `Space`, `1-4` Skills, `Esc` Pause/Back).
   - Nút **Replay Tutorial / Xem lại hướng dẫn tân thủ** (chỉ hiện ở Lobby).
5. **Tab 5 — Account & Cloud / Tài khoản**:
   - Hiển thị Username, PlayerId, trạng thái Cloud Sync & WebSocket realtime.
   - Nút `Pull from Cloud`, `Push to Cloud`, `Switch Account / Logout`.
   - Mục **Advanced / Server Endpoint** (thu gọn mặc định để người chơi thường không bấm nhầm làm hỏng kết nối Cloud).

---

## 5. Giai đoạn 5 — Thiết kế toàn bộ Hệ thống Âm thanh & Sound Design (BGM + UI + Chiêu Gundam) (Priority: P1)

### 5.1. Kiến trúc Audio cốt lõi (`Assets/Game/Shared/Audio/`)
1. **Unity AudioMixer (`Assets/Game/Shared/Audio/GundamMasterMixer.mixer`)**:
   - Cây routing chuẩn:
     - `Master` (Exposed: `MasterVol`)
       - `BGM` (Exposed: `BgmVol`, thêm Lowpass Filter cho hiệu ứng khi mở Pause Menu)
       - `SFX` (Exposed: `SfxVol`)
         - `Combat` (Chiêu thức, súng, kiếm, nổ, bước chân)
         - `Ambience` (Tiếng hangar, gió sa mạc, đáy biển, núi lửa, không gian)
       - `UI` (Exposed: `UiVol`)
       - `Voice` (Exposed: `VoiceVol` — dành cho announcer / combat callouts)
   - Công thức chuyển đổi âm lượng chuẩn dB: `dB = (linear <= 0.0001f) ? -80f : Mathf.Log10(linear) * 20f;`
2. **`AudioManager.cs` (Persistent Singleton)**:
   - **Dual-Source BGM Player**: 2 `AudioSource` chạy crossfade mượt (`PlayBgm(BgmId id, float fadeSeconds = 1.2f)`), hỗ trợ **Audio Ducking** (tự giảm BGM -6dB trong 0.8s khi tung Ultimate / Full Burst để tiếng chiêu thức nổi bật và uy lực!).
   - **SFX Object Pool**:
     - Pool 8 `AudioSource` 2D cho `UI` (không bị cắt tiếng khi bấm nhanh).
     - Pool 20 `AudioSource` 3D cho `Combat` (có `minDistance`, `maxDistance`, `pitchRandom` ±5% để các phát bắn liên thanh không bị chói/trùng pha, và cooldown throttle 40ms/clip tránh vỡ loa khi nhiều missile nổ cùng lúc).
   - **Ambience Loop Channel**: Tự chuyển âm nền môi trường theo bản đồ (`City`, `Warehouse`, `Desert`, `SunkenHarbor`, `Volcano`, `OrbitalFrontier`, `Hangar`).
3. **`AudioCatalog.asset` (`ScriptableObject`)**:
   - Lưu toàn bộ mapping `BgmId -> AudioClip`, `UiSfxId -> AudioClip`, `CombatSfxId -> AudioClip[]` (nhiều biến thể clip cho cùng 1 hành động), `GundamAudioProfile` riêng cho từng Gundam (`Extreme`, `Unicorn`, `StrikeRouge`, Boss).
   - Thiết kế này giúp tách biệt 100% giữa Code và Asset: Agent tạo bộ clip chất lượng cao trước, sau này bạn muốn thay bằng file nhạc/SFX phòng thu chỉ cần kéo thả vào `AudioCatalog.asset`.

### 5.2. Danh mục Nhạc nền (BGM Tracklist — 9 Track)
Tất cả file lưu tại `Assets/Game/Shared/Audio/BGM/` (định dạng `.ogg` Vorbis quality 70%, `Load Type = Streaming` cho BGM để nhẹ RAM):

| ID | Vị trí phát | Phong cách âm nhạc (Mood & Instrumentation) | BPM / Loop |
|---|---|---|---|
| `BGM_Login` | Màn hình đăng nhập / Title | Sci-fi orchestral pad huyền bí, nhịp pulse nhẹ, tạo cảm giác bước vào căn cứ quỹ đạo | 85 BPM · Seamless |
| `BGM_Lobby` | **Home Lobby / Hangar / Căn cứ** | Mecha Hangar Synthwave + Ambient ấm áp, tiếng radar nhẹ, bass sâu, nghe lâu không mệt tai | 96 BPM · Seamless |
| `BGM_ShopInventory` | Shop / Kho đồ / Lắp ráp Weaponry | Nhẹ nhàng, công nghệ cao (Cyber Lounge / UI groove), giữ nhịp từ Lobby nhưng giảm layer trống | 96 BPM · Seamless |
| `BGM_Briefing` | Bản đồ Battle Hologram / Chọn màn | Nhịp chiến thuật (Tactical percussion + arpeggio bass), tăng sự hồi hộp trước khi xuất kích | 112 BPM · Seamless |
| `BGM_Battle_Standard` | Training / Story Stage thường / Turn-Based | Mecha Action Rock + Electronic Synth dồn dập, guitar riff sắc, năng lượng cao | 136 BPM · Seamless |
| `BGM_Battle_Boss` | Planetary Challenge / Sky Defender Boss | Epic Orchestral Metal + Brass hùng tráng, trống dồn dập, cảm giác đấu trùm | 148 BPM · Seamless |
| `BGM_Boss_Domain` | Boss Domain 50% HP (đồng bộ `AuditionBeatSynth`) | High-energy Cyberpunk / Rhythm synth khóa theo BPM minigame | Đồng bộ BPM |
| `BGM_Victory` | Màn hình Chiến thắng | Fanfare kèn đồng + synth bùng nổ (10–15s one-shot + loop nhẹ sau đó) | Stinger + Loop |
| `BGM_Defeat` | Màn hình Thất bại | Synth trầm lắng, hợp âm thứ chậm (8–10s) | One-shot |

### 5.3. Danh mục Âm thanh Giao diện & Hangar (UI & Hangar SFX — 18 Cue)
Lưu tại `Assets/Game/Shared/Audio/UI/` (`Load Type = Decompress On Load`):
- `UI_Hover`: Tiếng tick điện tử cực ngắn (30ms, nhẹ).
- `UI_Click_Primary`: Tiếng bấm nút xác nhận mecha chắc gọn.
- `UI_Click_Secondary`: Tiếng bấm nút phụ / lọc.
- `UI_Back`: Tiếng trượt ngược / đóng panel.
- `UI_Tab_Switch`: Tiếng chuyển tab cơ khí nhẹ.
- `UI_Modal_Open` / `UI_Modal_Close`: Tiếng trượt cửa kính hologram.
- `UI_Purchase_Success`: Tiếng giao dịch thành công (chime công nghệ + xác nhận).
- `UI_Error_Deny`: Tiếng báo lỗi trầm ngắn (không đủ Credits / bị khóa).
- `UI_Equip_Module`: Tiếng ngàm cơ khí khóa vào giáp (`clank + lock hum`).
- `UI_Unequip_Module`: Tiếng mở chốt tháo mô-đun.
- `UI_Upgrade_LevelUp`: Chuỗi năng lượng tăng dần + âm bùng sáng lên cấp.
- `UI_Stat_Allocate`: Tiếng tinh chỉnh thông số tăng tông theo từng điểm.
- `UI_Crate_Open` / `UI_Rarity_Reveal`: Tiếng mở hòm tiếp tế + âm phát sáng theo độ hiếm (Rare / Epic / Legendary).
- `UI_Gundam_Select`: Tiếng bệ xoay hangar khởi động + servo cơ khí khi đổi Gundam.
- `UI_Toast_Notify`: Tiếng thông báo mềm.
- `UI_Deploy_Launch`: Tiếng còi xuất kích + động cơ phóng catapult khi bấm **DEPLOY / XUẤT KÍCH**!

### 5.4. Thiết kế Âm thanh Chiêu thức từng Gundam (Gundam Skill Audio Matrix)
Lưu tại `Assets/Game/Shared/Audio/Combat/<GundamId>/` — gắn trực tiếp vào từng animation event / phase (Cast -> Fire/Swing -> Travel -> Impact) và **thay thế hoàn toàn** các hàm `AudioClip.Create` sơ sài cũ trong `UnicornCombatEffects.cs`, `RougeSkillPresentation.cs`, `ExtremeSkillEffects.cs`, `BattleEffects.cs`:

#### A. Extreme Gundam — **ONEX** (Starter Gundam — Phong cách: Prism / Plasma / Resonance)
| Kỹ năng (từ `CombatProfiles/Extreme/Profile.asset`) | Thiết kế các lớp âm thanh (Layered SFX) |
|---|---|
| **Skill 1 — `EXA Pulse`** | 1) *Charge/Fire*: Tiếng xung plasma sắc gọn pha tiếng pha lê cao tần (3 nhịp liên tiếp).<br>2) *Impact*: Tiếng nổ năng lượng xanh lam đanh, vang nhẹ. |
| **Skill 2 — `Resonance Guard`** | 1) *Activate*: Tiếng cộng hưởng năng lượng tròn đầy + bung khiên lục giác.<br>2) *Block/Parry*: Tiếng phản xạ năng lượng lanh lảnh như thủy tinh cộng hưởng kim loại. |
| **Skill 3 — `Prism Crossfire`** | 1) *Lock-on*: 3 tiếng beep khóa mục tiêu nhanh.<br>2) *Sweep*: Tiếng quét tia laser lăng kính chéo (stereo pan trái -> phải).<br>3) *Hit*: Chuỗi nổ tán xạ ánh sáng liên hoàn. |
| **Ultimate — `EXA Full Burst`** | 1) *Intro/Charge*: BGM duck -6dB, tiếng lò phản ứng EXA rít lên + hợp âm điện tử dâng cao (1.2s).<br>2) *Unleash*: Chùm đại pháo plasma hội tụ dày, uy lực (sub-bass 50Hz + laser roar).<br>3) *Detonation*: Vụ nổ chấn động lớn kéo đuôi reverb 1.5s. |

#### B. Unicorn Gundam — **RX-0** (Purchasable — Phong cách: Heavy Beam / Mechanical Transform / Psycho-Frame)
| Kỹ năng (từ `CombatProfiles/Unicorn/Profile.asset`) | Thiết kế các lớp âm thanh (Layered SFX) |
|---|---|
| **Skill 1 — `Twin Vulcan`** | Chuỗi súng máy đầu 60mm tốc độ cao (`brrrt-brrrt`) + tiếng đạn nảy trên giáp kim loại. |
| **Skill 2 — `Psycho-Frame Awakening`** | Tiếng các mảng giáp trượt tách biến hình NT-D (`hydraulic hiss + mechanical clack`) + tiếng ngân Psycho-Frame huyền ảo. |
| **Skill 3 — `Beam Magnum`** | **Âm thanh đặc trưng nhất**: Tiếng nạp tụ điện cao áp cực ngắn (0.15s) -> tiếng nổ chùm tia siêu nặng (`THOOM-KRAACK!`) đặc trưng của Beam Magnum + sóng xung kích vang dội. |
| **Ultimate — `Psycho-Frame Full Burst`** | BGM duck, tiếng trường Psycho-Field dâng trào + loạt tia beam hội tụ + vụ nổ ánh sáng đỏ/xanh rung chuyển màn hình. |

#### C. Strike Rouge Ootori — **MBF-02** (Purchasable — Phong cách: Heavy Sword / Missile Barrage / Tactical Striker)
| Kỹ năng (từ `CombatProfiles/StrikeRouge/Profile.asset`) | Thiết kế các lớp âm thanh (Layered SFX) |
|---|---|
| **Skill 1 — `V-Fin Pulse`** | Tiếng súng trường năng lượng gọn gàng, tốc độ cao + tia xung cắt không khí. |
| **Skill 2 — `Anti-Ship`** | Tiếng rút Đại Đao Chống Chiến Hạm (`metallic unsheathe`) -> kích hoạt lưỡi plasma (`ignition hum`) -> cú chém ngang cực nặng (`heavy whoosh`) -> tiếng chém vỡ giáp kim loại (`cleave crunch`). |
| **Skill 3 — `Ootori Missiles`** | Tiếng mở nắp ống phóng cánh Ootori -> 6–8 tiếng tên lửa vút ra lệch nhịp (`whoosh-whoosh-whoosh`) -> chuỗi nổ cụm liên tiếp. |
| **Ultimate — `Full Burst`** | Tiếng bung toàn bộ cánh Ootori + khóa đa mục tiêu -> khai hỏa đồng thời Railgun + Beam + Tên lửa -> thảm bom nổ rền. |

#### D. Âm thanh Chiến đấu & Môi trường dùng chung (`Shared Combat & Ambience`)
- **Di chuyển Mecha**: Bước chân kim loại nặng (`footstep_metal_01..04`), tiếng bật thruster lướt (`thruster_boost`), tiếng đáp đất thủy lực (`mech_land`).
- **Tương tác chiến đấu**: Đỡ đòn hoàn hảo (`parry_perfect` — tiếng choang kim loại sắc + slow-mo thump), né đòn (`dodge_whoosh`), vỡ thanh giáp (`armor_break` — tiếng kính/giáp vỡ tan), đánh chí mạng (`crit_hit`), báo động HP thấp (`low_hp_beep`), cảnh báo địch sắp tấn công (`enemy_telegraph`).
- **Boss & Môi trường**: Tiếng gầm cơ khí Boss xuất hiện (`boss_intro`), chuyển cảnh Lãnh Địa (`domain_shift`), môi trường theo 6 map (`City`, `Warehouse`, `Desert`, `SunkenHarbor` đã có `UnderwaterAmbience`, `Volcano` đã có `VolcanicRumble`, `OrbitalFrontier` cần thêm `SpaceHum`).

### 5.5. Pipeline tạo & tích hợp Audio Asset cho Agent
Để Agent có thể hoàn thiện bản Beta Test chạy có đủ âm thanh **chất lượng tốt ngay lập tức** (không để slot null):
1. Viết script Python DSP nâng cao trong `Tools/Audio/GenerateGundamAudioBank.py` (sử dụng `numpy`/`scipy` hoặc `wave` chuẩn, tổng hợp đa lớp: FM synthesis + filtered noise + sub-bass envelope + stereo reverb/chorus + harmonic chord progression cho BGM loop mượt không click ở điểm nối) để sinh toàn bộ 9 BGM + 18 UI SFX + toàn bộ Skill SFX của ONEX, Unicorn, Strike Rouge và Shared Combat vào đúng cấu trúc thư mục `Assets/Game/Shared/Audio/`.
2. Tạo Unity Editor Script `Assets/Tools/Editor/Audio/AudioBankBuilder.cs` tự động:
   - Cấu hình Import Settings chuẩn cho từng file (BGM: `Vorbis 70% + Streaming`, SFX ngắn: `PCM/ADPCM + DecompressOnLoad`).
   - Tạo `GundamMasterMixer.mixer` (hoặc cấu hình sẵn các AudioMixerGroup) và tự động điền 100% clip vào `Resources/AudioCatalog.asset`.
3. Nối hook âm thanh vào tất cả UI button (`UiButtonSoundHook` gắn tự động cho Button qua Lobby/Canvas) và tất cả controller chiến đấu (`ExtremeSkillEffects`, `UnicornCombatEffects`, `RougeSkillPresentation`, `BattleEffects`, `TurnBattleManager`, `StoryBattleController`, `ChallengeBossController`).

---

## 6. Giai đoạn 6 — Sửa lỗi tương thích ONEX toàn game & Dọn sạch Placeholder/Stub (Priority: P0–P1)

Qua kiểm toán sâu toàn bộ scene và script, phát hiện **4 nhóm lỗi nghiêm trọng** sẽ làm hỏng trải nghiệm Beta nếu không xử lý đồng thời với Giai đoạn 2:

### 6.1. Sửa các chỗ hardcode `"Unicorn"` trong Tutorial & Combat
1. **`TutorialDirector.cs` (dòng 515, 753, 793)**:
   - Hiện tại `TutorialDirector` ép `PlayerSelectionData.Equip("Unicorn")` và fallback `"Unicorn"`. Khi tài khoản mới chỉ sở hữu **ONEX (`Extreme`)**, bước tutorial sẽ ép trang bị Gundam chưa sở hữu!
   - **Khắc phục**: Đổi toàn bộ sang `"Extreme"` (ONEX), đồng thời cập nhật `TutorialCatalog.cs` và `BattleTutorialCoach.cs` hướng dẫn đúng bộ 4 chiêu của ONEX (`EXA Pulse`, `Resonance Guard`, `Prism Crossfire`, `EXA Full Burst`).
2. **`StoryBattleHudState.cs` (dòng 29) & Toàn bộ chế độ chiến đấu**:
   - Hiện tại `CallSign => Unicorn ? "UNICORN" : "STRIKE ROUGE"` -> nếu người chơi cầm **ONEX** vào Story Battle sẽ bị hiển thị nhầm thành `"STRIKE ROUGE"`.
   - **Khắc phục**: Hỗ trợ đầy đủ cả 3 playable Gundam (`Extreme` / `ONEX`, `Unicorn`, `StrikeRouge`) trong `StoryBattleHudState`, `StoryBattleController`, `ChallengeBossController`, `TurnBattleManager` và `OnlineBattleSync`.
3. **Hỗ trợ Skin & Loadout đầy đủ cho ONEX (`Extreme`)**:
   - Đảm bảo `GundamSkinBinding.cs`, `StrikerDesignController.cs`, `WeaponryController.cs`, và `InventoryPanel.cs` hoạt động 100% với `Extreme` (ONEX) — vì đây là Gundam đầu tiên mọi người chơi nhìn thấy và nâng cấp.

### 6.2. Xóa toàn bộ nút/nhãn "In Development" & Placeholder lộ ra ngoài
- `InventoryBuilder.cs` (dòng 81, 125) & `LobbyVietnameseBuilder.cs` (dòng 91): Các tab header trong Kho đồ đang bắn toast `"Function in development"` / `"Chức năng đang phát triển"` và nhãn preview bị fix cứng `"UNICORN / RX-0"`.
  - **Khắc phục**: Nối thẳng các tab header sang đúng màn hình tương ứng (`Lobby`, `Battle`, `Shop`, `Weaponry`, `Striker`), nhãn preview lấy động từ `dashboard.ActiveUnit.displayName + " / " + dashboard.ActiveUnit.code`.
- `CampaignHud.cs` (dòng 197): Xóa ribbon `"IN DEVELOPMENT"` trên các màn đã chơi được, chỉ giữ badge khóa màn theo tiến độ (`LOCKED / CHƯA MỞ KHÓA`).
- `StrikerDesignController.cs` (dòng 58, 64): Hoàn thiện 3 slot skin (Mặc định + Midnight + Crimson) mua bằng Crystals cho cả 3 playable Gundam thay vì hiện `"COMING SOON / SẮP RA MẮT"`.
- `HomeLobbyController.cs` & `GundamLobbyBuilder.cs`: Đảm bảo không bao giờ lộ `PlaceholderGundam` / `PlaceholderHangar` hay `Avatar placeholder` khi chạy thật.

---

## 7. Giai đoạn 7 — Hoàn thiện Trải nghiệm Gameplay, UX & Online/AR (Priority: P1–P2)

### 7.1. Pause Menu & Loading Screen chuẩn
1. **Pause Menu thống nhất trong trận (`BattlePauseOverlay.cs`)**:
   - Nhấn `Esc` trong mọi chế độ (`Training`, `Story`, `Challenge`, `TurnBasedBattle`) mở Pause Overlay (`Time.timeScale = 0`, tự bật Audio Lowpass filter cho BGM).
   - 4 nút song ngữ: **Resume / Tiếp tục**, **Settings / Cài đặt** (mở thẳng `SettingsPanelUI`), **Restart / Chơi lại**, **Return to Lobby / Về Sảnh chính** (có hộp thoại xác nhận).
2. **Màn hình chuyển cảnh có thanh tải & Mẹo chiến đấu (`SceneLoadingOverlay.cs`)**:
   - Dùng `SceneManager.LoadSceneAsync` với thanh tiến độ mượt + 10–15 mẹo chiến đấu (Tips) song ngữ EN/VI khi chuyển `HomeLobby` ↔ `Stage_1_x` / `Challenger_0x`.
3. **Nút Thoát Game & Lưu cuối phiên (`Quit Confirmation`)**:
   - Thêm nút `Quit Game / Thoát game` trên PC Lobby có hộp thoại xác nhận và tự động `PushToCloud` lần cuối trước khi đóng ứng dụng.

### 7.2. Cân bằng Kinh tế Beta (Economy Pacing)
- Với khởi đầu **ONEX + 1,500 Credits + 100 Crystals + 2 F-Cores**:
  - Rà soát phần thưởng `Story` (Stage 1-1: 1,200 Cr, Stage 1-2: 1,800 Cr, Stage 1-3: 2,500 Cr), `Challenge` (Mercury -> Saturn: 1,500 -> 4,000 Cr), `Mail` (500 Cr), và `Missions` (3,000+ Cr tổng).
  - Mục tiêu nhịp chơi Beta: sau ~30–45 phút chơi thật (hoàn thành Story + vài màn Challenge + nhiệm vụ), người chơi đủ **8,000 Credits** để mua **Unicorn** hoặc tiết kiệm lên **10,000 Credits** mua **Strike Rouge**.

### 7.3. Gia cố Backend, Bảo mật & Online 4P (`Backend/` + `CloudSyncClient`)
1. **Bảo mật API (`Backend/app/main.py` & `auth.py`)**:
   - Bắt buộc xác thực `Authorization: Bearer <token>` (kiểm tra `token.pid == player_id`) cho `GET/PUT /api/player/{player_id}` và `POST /api/player/{player_id}/victory` để không ai sửa được save người khác.
   - Bảo vệ các endpoint quản trị (`PUT /api/config`, `POST /api/player/{player_id}/gift`) bằng header `X-Admin-Key` (đọc từ biến môi trường `GUNDAM_ADMIN_KEY`).
   - Giới hạn CORS theo cấu hình env thay vì mở rộng toàn bộ nếu triển khai public; cấu hình `GUNDAM_AUTH_SECRET` bắt buộc đổi khỏi giá trị default khi deploy production.
2. **Trải nghiệm mạng thực tế (Render Cold-Start & Reconnect)**:
   - Backend trên Render có thể sleep 20–45 giây ở request đầu tiên: thêm trạng thái UI *"Đang đánh thức máy chủ Cloud... / Waking up Cloud server..."*, tăng timeout request đầu lên 45s, và tự chuyển mượt sang Local Vault offline nếu quá hạn (không treo màn hình đăng nhập).
   - Đặt `Application.runInBackground = true` trên PC để WebSocket Online 4P không bị rớt kết nối khi người chơi Alt-Tab.
   - Xử lý rõ các tình huống Online 4P (`OnlineSquadPanel` & `OnlineBattleSync`): Host thoát giữa trận (chuyển Host hoặc đóng phòng gọn), phòng đầy, sai mã phòng — tất cả báo lỗi song ngữ rõ ràng.

### 7.4. Định hướng AR & Mobile (Android) cho bản Beta
- **Tách bạch rõ PC vs Android**:
  - Trên **PC**: Ẩn hoặc ghi chú rõ các tính năng AR Camera chỉ khả dụng trên thiết bị di động hỗ trợ ARCore/ARKit, không để nút bấm chết.
  - Trên **Android**: Kiểm tra `Screen.safeArea` trên mọi Canvas (tránh tai thỏ/camera đục lỗ), bật nút **AR Hangar / AR Showcase** (dùng `ARPlacement.cs` hiển thị Gundam đang chọn — mặc định ONEX — đặt ngoài đời thật hoặc tự fallback sân ảo nếu máy không hỗ trợ ARCore).

---

## 8. Giai đoạn 8 — Thương hiệu, Build Release, Telemetry & Kiểm thử Beta (Priority: P1)

### 8.1. Nhận diện sản phẩm & Cấu hình Build chuẩn (`ProjectSettings` + `TeamWindowsBuild.cs`)
- Cập nhật `ProjectSettings/ProjectSettings.asset`:
  - `productName`: đổi từ `"Unicorn Gundam Demo"` -> **`"AR Transformer Gundam"`**.
  - `companyName`: đổi từ `"DefaultCompany"` -> tên studio/nhóm của bạn.
  - `bundleVersion`: `"0.9.0-beta.1"`.
  - `applicationIdentifier`: đồng bộ Android & Standalone (ví dụ `com.kaito.artransformergundam`, bỏ `com.unity.template.ar-mobile`).
  - Gắn **App Icon** (chuẩn 512x512) và **Splash Screen** cho game.
- Cập nhật `Assets/Tools/Editor/Lobby/TeamWindowsBuild.cs`:
  - Hiện tại dòng 43 đang build với `BuildOptions.Development` (sẽ hiện dòng chữ "Development Build" và console lỗi ở góc dưới).
  - Tách làm 2 menu rõ ràng:
    - `Gundam/Build/Windows Dev Build` (`BuildOptions.Development`)
    - `Gundam/Build/Windows Beta Release` (`BuildOptions.None`, nén `LZ4HC`, gọn nhẹ & sạch watermark).

### 8.2. Công cụ Góp ý Beta & Thu thập Log lỗi (`BetaFeedbackOverlay.cs`)
- Thêm nút **Report Bug / Góp ý Beta** trong Settings (Tab Account) và Pause Menu:
  - Cho phép tester nhập nhanh mô tả lỗi + tự động đính kèm thông tin chẩn đoán (Version, PlayerId, Active Scene, Active Gundam, Language, Resolution/RenderScale, 25 dòng log gần nhất).
  - Gửi về endpoint mới `POST /api/feedback` trên Backend (lưu vào bảng `feedback_reports`) hoặc xuất file `beta_bug_report_<timestamp>.txt` nếu đang offline.

### 8.3. Bộ kiểm thử tự động Beta Validation (`Assets/Tools/Editor/Lobby/BetaReadinessValidator.cs`)
- Chạy 1 nút duy nhất `Gundam/Beta/Run Full Beta Readiness Check`:
  - Kiểm tra URP `renderScale == 1.0`, MSAA >= 4 (PC), `defaultScreenWidth == 1920`, `productName == "AR Transformer Gundam"`.
  - Kiểm tra `PlayerProgress` + `Backend` starter = `Extreme` (ONEX) only, `Unicorn` & `StrikeRouge` có giá > 0 trong `ShopCatalog`.
  - Kiểm tra `en.json` vs `vi.json` parity 100% và **0 chuỗi tiếng Việt hardcode** còn sót trong C#.
  - Kiểm tra `AudioCatalog.asset` không có clip `null` nào cho 9 BGM, 18 UI SFX và 3 Gundam playable.
  - Kiểm tra toàn bộ 9 scene trong `EditorBuildSettings` không có Missing Script / Missing Reference.

---

## 9. Lộ trình thực thi theo thứ tự (Execution Roadmap cho Agent — 8 Milestones)

Để tránh xung đột code giữa các hệ thống, Agent triển khai tuần tự theo 8 Milestone sau (mỗi Milestone kết thúc bằng kiểm tra biên dịch không lỗi + test trực tiếp qua Unity MCP):

| Milestone | Nội dung chính | Deliverable / Kiểm chứng |
|---|---|---|
| **M1 — Display & Scale `1.0x`** | URP PC/Mobile assets (`renderScale = 1.0`, MSAA), `ProjectSettings` `1920x1080` Borderless, Editor GameView `1.0x`, chuẩn hóa `CanvasScaler` + RenderTexture MSAA. | Chụp screenshot Lobby trước/sau qua `Unity_Camera_Capture` xác nhận hết vỡ pixel. |
| **M2 — Player Data, Starter ONEX & Backend Auth** | Sửa `PlayerProgress`, `EconomyRules`, `ShopCatalog`, `PlayerSelectionData`, `StrikerSelectionController`, `CampaignProgress`, `AuthSession`, `CloudSyncClient`, `Backend/app/auth.py` & `main.py`, thêm `extremeSkin`, bảo mật Bearer Auth + Admin Key. | Chạy `pytest Backend/tests/` + test tạo 2 tài khoản mới A & B trong Editor xác nhận tách data 100% và chỉ mở sẵn ONEX. |
| **M3 — ONEX Gameplay Compatibility & Cleanup** | Sửa `TutorialDirector`, `BattleTutorialCoach`, `StoryBattleHudState`, `InventoryBuilder`, `CampaignHud`, `StrikerDesignController`; xóa sạch nút `"In development"` và nhãn `"UNICORN / RX-0"` hardcode. | Tài khoản mới cầm ONEX chạy thông suốt Tutorial -> Lobby -> Inventory -> Story -> Challenge không lỗi tên/equip. |
| **M4 — Localization EN/VI (Zero Mixing)** | Tạo `LocalizationManager`, `LocalizedText`, `en.json`, `vi.json`, chuẩn hóa font, migrate 45+ script C# và error code Backend, gỡ `VietnameseLocalizer`. | Chạy `Audit Parity & Hardcoded Strings` đạt 0 lỗi; test đổi EN ↔ VI live trên mọi màn hình Lobby & Battle. |
| **M5 — Settings System, Pause & Loading UX** | Tạo `GameSettingsManager`, `SettingsPanelUI` (5 tab), `BattlePauseOverlay`, `SceneLoadingOverlay`, Quit Confirmation + auto-save. | Test thay đổi Volume, Resolution, Render Scale, Language, Pause trong trận, restart game vẫn giữ nguyên cài đặt. |
| **M6 — Full Audio & Gundam Sound Design** | Tạo `AudioManager`, `GundamMasterMixer`, `AudioCatalog`, sinh full bank (9 BGM + 18 UI + ONEX/Unicorn/StrikeRouge skills + Shared Combat), nối hook vào UI & toàn bộ Combat scripts. | Play test: Lobby có nhạc nền, mọi nút bấm có SFX, vào trận chuyển sang Battle BGM, từng chiêu 1-2-3-Ult của cả 3 Gundam phát đúng âm thanh đặc trưng, Pause tự lọc Lowpass. |
| **M7 — Online Resilience, Economy Pacing & Feedback** | Cân bằng thưởng Credits Beta, xử lý Render cold-start + `runInBackground` + Online 4P disconnect, thêm `BetaFeedbackOverlay` + `POST /api/feedback`, kiểm tra SafeArea Mobile/AR. | Test mất mạng / server sleep / 2 client Online 4P / gửi 1 bug report thành công. |
| **M8 — Branding, Beta Validator & Release Build** | Đổi `productName`/`applicationIdentifier`/Icon/Splash, tách build `Windows Beta Release` (tắt Development watermark), chạy `BetaReadinessValidator`, xuất build Windows 64-bit & kiểm tra Android. | Báo cáo `Docs/Reports/BetaReadinessReport.md` với toàn bộ tiêu chí PASS 100% + file `.exe` Beta sạch. |

---

## 10. Checklist nghiệm thu cuối cùng trước khi phát hành Beta Test

- [ ] **Hiển thị**: Scale chuẩn `1.0x`, MSAA bật, không vỡ pixel trên 1080p/1440p, UI không tràn/lệch ở `16:9` và `21:9`.
- [ ] **Tài khoản & Dữ liệu**: Đăng ký tài khoản mới chỉ có **ONEX**; `Unicorn` và `Strike Rouge` phải mua trong Shop; ONEX chạy mượt trong Tutorial, Story, Challenge, Skin, Weaponry; đổi tài khoản không lẫn dữ liệu; đồng bộ Cloud có Bearer Auth.
- [ ] **Ngôn ngữ**: Chọn **English** -> 100% tiếng Anh từ Login, Lobby, Shop, Inventory, Weaponry, Tutorial đến Battle & lỗi Backend. Chọn **Tiếng Việt** -> 100% tiếng Việt có dấu chuẩn, 0 lỗi font.
- [ ] **Settings & UX**: Mở được ở Lobby và Pause (`Esc`); chỉnh Master/BGM/SFX/UI, Đồ họa, Ngôn ngữ, Điều khiển, Tài khoản; có Loading Screen mượt, Quit Confirmation và nút Report Bug.
- [ ] **Âm thanh**: Đủ 9 track BGM, 18 UI SFX, đầy đủ âm thanh riêng cho toàn bộ 4 chiêu của ONEX, Unicorn, Strike Rouge và âm thanh chiến đấu dùng chung.
- [ ] **Thương hiệu & Build**: `AR Transformer Gundam`, không còn chữ `Unicorn Gundam Demo` hay `Development Build`, không còn nút `In development`; 0 lỗi biên dịch C#, 0 NullReferenceException khi chạy trọn vòng Login -> Tutorial -> Lobby -> Shop -> Battle -> Pause -> Settings -> Logout.
