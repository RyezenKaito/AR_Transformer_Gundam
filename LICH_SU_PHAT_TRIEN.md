# Nhật ký & Lịch sử Phát triển — `AR_Transformer_Gundam`

Tài liệu này lưu tổng quan kiến trúc dự án Unity **AR_Transformer_Gundam** và ghi nhận lịch sử công việc **từng bữa** để dễ theo dõi tiến độ, đối chiếu thay đổi và tiếp nối trong các phiên làm việc tiếp theo.

---

## 1. Tổng quan Dự án Unity

| Thuộc tính | Thông tin |
| --- | --- |
| **Thư mục dự án** | `D:\AR_Transformer_Gundam` *(chuyển từ `E:\My project` ngày 02/11/2026)* |
| **Phiên bản Unity** | `6000.5.8f1` (Unity 6) |
| **Render Pipeline** | Universal Render Pipeline (**URP 17.5.0**) |
| **Các package chính** | Input System `1.20.0`, uGUI `2.5.0`, PostProcessing `3.5.4`, Timeline `1.8.12`, AI Assistant / Inference / Navigation, Visual Scripting, **AR Foundation / ARCore / ARKit `6.5.1`**, **glTFast `6.20.0`**, **ProBuilder `6.1.4`** *(tích hợp từ nhánh `duy` ngày 30/11/2026)* |
| **Nhánh Git hiện tại** | `phuc` (đồng bộ `origin/phuc` tới commit `e4bcae0` ngày 02/11/2026; đang có phần `CampaignSystem` ngày 03/11/2026 **chưa commit**) |
| **Model nhân vật chính** | Unicorn Gundam (`Assets/Models/Unicorn Gundam/UNICORN_GUNDAM_OBJ.obj`), rig cơ khí 26 khớp điều khiển 375 chi tiết, cao 2,6 m |
| **Thể loại / Gameplay** | Chiến đấu Mecha/Gundam **theo lượt (Turn-Based)** 1v1 & 1v3, né đòn đúng nhịp (Timing Dodge), camera xoay 360° + sẵn hook camera ngoài cho AR, kèm Bản đồ Chiến dịch 2D (30 màn trên 6 khu vực) |

### 1.1. Các phân hệ chính trong `Assets/`

1. **`Assets/CampaignSystem/`** — Hệ thống Chiến dịch 2D Illustrated Atlas (`CampaignWorldMap.unity`):
   - Bản đồ Thế giới + 6 tranh khu vực tỷ lệ 16:9 (`Art2D/Landscape`), 30 màn chơi (5 màn/khu vực).
   - Quản lý tiến độ (`CampaignProgress`), cầu nối vào trận (`CampaignBattleBridge`, `CampaignFlow`, `CampaignTransitionOverlay`), biến thể hướng đội hình & props theo màn (`CampaignBattlePresentation`).
2. **`Assets/TurnBasedBattle/`** — Hệ thống chiến đấu theo lượt cốt lõi (`TurnBattleDemo.unity`):
   - `TurnBattleManager`, `BattleActor`, `BattleActionDefinition`, `BattleLocomotionPose`, `BattleWeaponRig`, `BattleThrusterVfx`, `BattleOrbitCamera`, `BattleHUD`, `BattleEnvironmentSwitcher`.
   - 4 hành động chính: **Kiếm ánh sáng (`1`)**, **Súng năng lượng (`2`)**, **Phòng thủ (`3`)**, **Chiêu cuối Earth Prison (`R`)**, cùng cơ chế **Né đòn (`Space`)** theo cửa sổ vàng.
   - Tích hợp sẵn 3 phông nền tại chỗ qua `BattleEnvironmentSwitcher`: *Sàn tập*, *Sci-fi Hangar (MegaKit)*, *Sphere City*.
3. **`Assets/EnvironmentSystem/`** — Hub chọn môi trường (`EnvironmentHub.unity`):
   - `EnvironmentCatalog` (10 môi trường), `EnvironmentNavigator` (tải scene bất đồng bộ bằng `LoadSceneAsync`, nút **CHỌN MÔI TRƯỜNG** và **BẢN ĐỒ CHIẾN DỊCH**).
4. **`Assets/Environments/`** — 6 chiến trường 3D độc lập (đều gắn hệ chiến đấu `TurnBasedBattle`):
   - `Warehouse/` — **Warehouse · Sector 09** (`Warehouse_Battle.unity`)
   - `StreetCity/` — **City Street · Gundam** (`StreetCity_Battle.unity`)
   - `Volcano/` — **Volcanic Caldera · Emberfall** (`Volcano_Battle.unity`)
   - `Desert/` — **Desert Outpost · Red Canyon** (`Desert_Battle.unity`)
   - `SunkenHarbor/` — **Sunken Harbor · Thalassa** (`SunkenHarbor_Battle.unity`)
   - `OrbitalFrontier/` — **Orbital Frontier · Earthward** (`OrbitalFrontier_Battle.unity`)
5. **`Assets/BiogearLab/`** — Scene tái dựng môi trường **Biogear Lab** (`BiogearLab_Reconstruction.unity`, chế độ camera bay tham quan tự do).
6. **`Assets/MechaCombatDemo/`** — Nguyên mẫu chiến đấu **thời gian thực (Realtime)** đầu tiên (`MechaCombatTest.unity`, giữ lại làm tham chiếu rig/animation).
7. **`Assets/GundamLobby/` + `Assets/TextMesh Pro/` + `Assets/XR/`** *(kéo từ nhánh `origin/duy` commit `76b7b524` ngày 30/11/2026)*:
   - **Home Lobby & Industrial Hangar** (`HomeLobby.unity`), **Inventory**, **Shop**, **Striker**, **Weaponry** (lắp bộ phận cơ thể & vũ khí), **Progression** (tiền tệ & tiến trình người chơi).
   - **ARCombat & Story** (`Stage_1_1.unity`, `Stage_1_2.unity`) với 2 nhân vật **Unicorn** & **Strike Rouge**, hỗ trợ đặt đấu trường AR (`RougeArenaPlacement`).
8. **Thư mục hỗ trợ ngoài `Assets/`**:
   - `Prompts/` — Toàn bộ bộ đặc tả & prompt thiết kế từng giai đoạn.
   - `Tools/` — Các script Python/Node.js hỗ trợ import GLB, chuẩn hóa material URP, dựng video review.
   - `Backups/` — Các bản sao lưu scene/script trước mỗi đợt nâng cấp lớn.
   - `ReviewMedia/` — Ảnh và video WebM/MP4 nghiệm thu từng tính năng.
   - `Sources/` — Lưu trữ bản gốc các file `.glb` đã nhập.

### 1.2. Danh sách 15 Scene trong `EditorBuildSettings`

| # | Scene Path | Vai trò |
| :-: | --- | --- |
| 0 | `Assets/GundamLobby/Scenes/HomeLobby.unity` | **Scene mở đầu**: Sảnh chờ Lobby / Hangar / Inventory / Shop / Striker / Weaponry *(kết nối xuyên suốt tới toàn bộ bản đồ)* |
| 1 | `Assets/CampaignSystem/Scenes/CampaignWorldMap.unity` | Bản đồ Chiến dịch 2D (30 màn trên 6 khu vực) |
| 2 | `Assets/TurnBasedBattle/Scenes/TurnBattleDemo.unity` | Sân đấu theo lượt gốc (Sàn tập / Sci-Fi Hangar / Sphere City) |
| 3 | `Assets/Scenes/SampleScene.unity` | Scene mặc định ban đầu |
| 4 | `Assets/MechaCombatDemo/Scenes/MechaCombatTest.unity` | Nguyên mẫu hành động thời gian thực |
| 5 | `Assets/EnvironmentSystem/Scenes/EnvironmentHub.unity` | Hub chọn tự do 10 môi trường |
| 6 | `Assets/BiogearLab/Scenes/BiogearLab_Reconstruction.unity` | Môi trường tham quan Biogear Lab |
| 7 | `Assets/Environments/Warehouse/Scenes/Warehouse_Battle.unity` | Chiến trường Nhà kho Sci-Fi |
| 8 | `Assets/Environments/StreetCity/Scenes/StreetCity_Battle.unity` | Chiến trường Đại lộ Thành phố |
| 9 | `Assets/Environments/Volcano/Scenes/Volcano_Battle.unity` | Chiến trường Miệng Núi Lửa (Lava) |
| 10 | `Assets/Environments/Desert/Scenes/Desert_Battle.unity` | Chiến trường Tiền đồn Sa mạc |
| 11 | `Assets/Environments/SunkenHarbor/Scenes/SunkenHarbor_Battle.unity` | Chiến trường Cảng Chìm Dưới Đáy Biển |
| 12 | `Assets/Environments/OrbitalFrontier/Scenes/OrbitalFrontier_Battle.unity` | Chiến trường Không Gian Quỹ Đạo |
| 13 | `Assets/GundamLobby/ARCombat/Game/Scenes/Story/Stage_1_1.unity` | Màn Story 1-1 ARCombat *(từ nhánh `duy`)* |
| 14 | `Assets/GundamLobby/ARCombat/Game/Scenes/Story/Stage_1_2.unity` | Màn Story 1-2 ARCombat *(từ nhánh `duy`)* |

### 1.3. Hạng mục còn bỏ ngỏ (Roadmap / Lưu ý)

- **Git**: Cần review & commit các thay đổi ngày 03/11/2026 (`Assets/CampaignSystem/`, `EnvironmentNavigator.cs`, `TurnBattleManager.cs`, `BattleHUD.cs`, `EditorBuildSettings.asset`, `AlienShip_*.mat`, 3 file prompt Campaign).
- **AR / Mobile**: Đã chuẩn bị `UseExternalCamera(camera)` và bàn đấu theo `BattleContent`, nhưng **chưa tích hợp AR Foundation**, chưa build Android và chưa đo hiệu năng/FPS trên thiết bị thật.
- **Cân bằng chiến dịch**: 30 màn hiện chạy chế độ `PresentationPreview` (1v1, chỉ số gốc). Chế độ `Progressive` (tăng độ khó/số lượng địch/boss theo màn) đã có khung mã nhưng chưa bật.
- **Biogear Lab**: Hiện mới là chế độ camera bay tham quan tự do, chưa gắn hệ thống chiến đấu Gundam.

---

## 2. Lịch sử Phát triển Từng Bữa

### Bữa 1 — 26/10/2026: Nguyên mẫu Hành động Thời gian thực (`MechaCombatDemo`)
- **Mục tiêu**: Dựng rig cơ khí cho model Unicorn Gundam OBJ và tạo bản demo chiến đấu thời gian thực đầu tiên trong Unity.
- **Công việc đã làm**:
  - Xây dựng rig cơ khí **26 joint** điều khiển toàn bộ **375 chi tiết** giáp cứng (chiều cao 2,6 m), có socket tay/kiếm/súng/nozzle và giáp vai/hông độc lập (`MechaRigBuilder.cs`, `Unicorn_CombatRig.prefab`).
  - Tạo **37 clip animation** keyframe bằng công cụ (`MechaAnimationBuilder.cs`), `MechaDemo.controller`, `UpperBody.mask`.
  - Lập trình gameplay thời gian thực (`MechaPlayer.cs`, `MechaCamera.cs`, `MechaEffects.cs`, `MechaEnemy.cs`): chạy/boost/dash, nhảy/hover, combo kiếm 3 đòn, bắn hitscan, Q lao chém, E bắn beam, R **Celestial Breaker** điện ảnh 4 giây.
  - Dựng scene `MechaCombatTest.unity` và `MechaRigValidation.unity` kèm Dummy & AI sparring.
- **Tài liệu / Bằng chứng**: `Assets/MechaCombatDemo/README_VI.md`, `Assets/MechaCombatDemo/Reports/`.

---

### Bữa 2 — 27/10/2026: Phân tích Reference & Thiết kế Chiêu cuối Earth Prison
- **Mục tiêu**: Nghiên cứu video tham chiếu chiêu cuối **Earth Prison** để đưa vào game.
- **Công việc đã làm**:
  - Phân tích từng pha chuyển động, thời điểm hiệu ứng và bố cục chiêu **Earth Prison**.
  - Soạn bộ tài liệu đặc tả & prompt gốc (hiện lưu trữ tại `Prompts/Archive/2026-10-27-Realtime/EarthPrison/`).

---

### Bữa 3 — 28/10/2026: Chuyển hướng sang Cơ chế Đánh Theo Lượt (`TurnBasedBattle`)
- **Mục tiêu**: Chuyển trọng tâm dự án từ hành động thời gian thực sang chiến đấu theo lượt phù hợp trải nghiệm AR/Gundam.
- **Công việc đã làm**:
  - Phân tích và chốt kiến trúc đánh theo lượt (`Prompts/PHAN_TICH_CO_CHE_DANH_THEO_LUOT_VI.md`, `Prompts/GUNDAM_TURN_BASED_MASTER_PROMPT_VI.md`).
  - Khởi tạo khung `Assets/TurnBasedBattle/` và cập nhật đặc tả Earth Prison cho luồng theo lượt.

---

### Bữa 4 — 29/10/2026: Hoàn thiện Hệ thống Đánh Theo Lượt, Camera 360°, Locomotion & 2 Môi trường đầu
- **Mục tiêu**: Hoàn thiện toàn bộ vòng lặp chiến đấu theo lượt, chất lượng chuyển động, hiệu ứng vũ khí/phản lực và dựng phông nền đầu tiên.
- **Công việc đã làm**:
  - **Chiến đấu cốt lõi (`TurnBattleDemo.unity`)**: hoàn thiện trận 1v1 & 1v3, Kiếm ánh sáng (`1`), Súng bắn tại chỗ (`2`), Guard giảm 50% sát thương (`3`), Né đòn theo cửa sổ vàng (`Space`), Ultimate **Earth Prison (`R`)** gây `120 + 60 × 4 = 360` sát thương nhiều nhịp.
  - **Camera & AR Hook (`BattleOrbitCamera.cs`)**: xoay 360° chuột phải / `Q,E`, zoom cuộn chuột, hỗ trợ cảm ứng 1–2 ngón, cung cấp `UseExternalCamera(camera)` / `RestoreDesktopCamera()`.
  - **Tinh chỉnh Locomotion & R bay cao**: nâng sải hai bước lên `2.10` đơn vị, chạy đi `4.70s` / về `4.90s` (Attack tổng `12.45s`), R bay cao `1.15 × chiều cao rig` (`~2.99` đơn vị, tổng `13.10s`, VFX bắt đầu `2.55s`), đổi hiệu ứng phản lực sang flash/jet additive tại socket gốc (`BattleThrusterVfx.cs`, `BattleWeaponRig.cs`, `BattleLocomotionPose.cs`).
  - **Môi trường trong `BattleEnvironmentSwitcher`**:
    - Nhập **Modular SciFi MegaKit** (Quaternius CC0, 189 model FBX, chuyển 25 material sang URP) dựng `MegaKitHangar.prefab`.
    - Nhập và chuẩn bị **Sphere City** (`SphereCityEnvironmentBuilder.cs`).
  - **Công cụ & Kiểm thử**: xây dựng pipeline quay review (`BattleReviewMovie.cs`, `Tools/encode-battle-review.cjs`), xuất `ReviewMedia/HighCastReview_20261029.webm`, đạt **31/31 kiểm tra** (`Acceptance_20261029.md`).

---

### Bữa 5 — 31/10/2026: Hệ thống Đa Môi Trường (`EnvironmentSystem`), Biogear Lab & 3 Chiến trường mới
- **Mục tiêu**: Xây dựng Hub chuyển map dùng chung và mở rộng kho chiến trường đa dạng chủ đề.
- **Công việc đã làm**:
  - **Environment System**: dựng `EnvironmentHub.unity`, `EnvironmentCatalog.asset`, `EnvironmentNavigator.cs` (tải scene async, chống tải lặp, lưu lựa chọn gần nhất, nút **CHỌN MÔI TRƯỜNG** tự động).
  - **Biogear Lab (`BiogearLab_Reconstruction.unity`)**: tái dựng khu phức hợp nghiên cứu bằng mesh procedural (đấu trường vòng, tháp 3 nhánh reactor, nhà vòm hở đỉnh, 5 bệ nước, vách đá, cây dừa, shader biển & sky stylized), camera bay tự do + 8 góc preset. Đạt **94 kiểm tra Play Mode**.
  - **Warehouse · Sector 09 (`Warehouse_Battle.unity`)**: dựng nhà kho Sci-Fi 48×42×18 m từ `SciFi Warehouse Kit` chuyển sang URP, chừa không gian bay cho Ultimate. Đạt **42 kiểm tra battle** & **106 kiểm tra chuyển map**.
  - **City Street · Gundam (`StreetCity_Battle.unity`)**: viết `Tools/import_street_city_glb.py` nhập `street_city_buildings_8.glb` (73 mesh, 127.321 vertex, 77.066 tam giác), dựng đại lộ rộng 18 m, Gundam đứng tại `(0,0,0)`. Đạt **45 kiểm tra battle** & **118 kiểm tra chuyển map**.
  - **Volcanic Caldera · Emberfall (`Volcano_Battle.unity`)**: dựng sàn basalt 54×40 m, hồ lava ở `Y=-1.4m` cùng **154 mặt lava** chảy trên núi chính và đá xung quanh, **50 emitter khói mặt lava**, **21 cột khói đỉnh núi**, 10 cụm mây tro + skybox mây tro động, âm thanh rumble tổng hợp. Đạt **62 kiểm tra battle**, **130 kiểm tra chuyển map**, **24 kiểm tra chuyển cảnh liên hoàn**.

---

### Bữa 6 — 02/11/2026: 3 Chiến trường mới (Sa mạc, Đáy biển, Vũ trụ), Chuyển Ổ D & Đẩy GitHub
- **Mục tiêu**: Hoàn thiện đủ 6 chiến trường chủ đề lớn, chuẩn hóa đường dẫn dự án sang ổ D và đưa toàn bộ dự án lên GitHub.
- **Công việc đã làm**:
  - **Desert Outpost · Red Canyon (`Desert_Battle.unity`)**: nhập 2 GLB + chuyển vật liệu URP, dựng **22 công trình**, **32 cây**, **28 xương rồng**, **1.500 bụi cỏ**, vách núi sa thạch phong hóa có khe xuyên thật (thay vòm nhân tạo cũ), 6 vùng bụi gió. Đạt **66/66 kiểm tra**.
  - **Sunken Harbor · Thalassa (`SunkenHarbor_Battle.unity`)**: chiến trường đáy biển (`Y≈0`, mặt nước `Y=42`), nhập cần cẩu GLB (255.362 tam giác), 5 đảo lấy mẫu heightmap, hệ quang học hấp thụ RGB dưới nước bằng URP Renderer riêng, rong/sea fan/30 cá/bong bóng/trầm tích khi robot đáp xuống, viết adapter `Water_Volume.cs` tương thích Unity 6. Đạt **80/80 kiểm tra**.
  - **Orbital Frontier · Earthward (`OrbitalFrontier_Battle.unity`)**: chiến trường không trọng lực (`BattleActor.zeroGravity`, `BattleOrbitCamera.freeOrbit`, far clip 10.000 m), Trái Đất từ ảnh **NASA Blue Marble** + lớp mây/khí quyển xoay, Mặt Trăng/Sao Mộc/Sao Thổ/Tinniuq, 7 tàu chiến, **3 cụm xác tàu W01–W03** + 36 mảnh vỡ, 88 asteroid & **6 thiên thạch lướt flyby** có vệt sáng. Đạt **107/107 kiểm tra**.
  - **Chuyển dự án & Dọn dẹp**: xóa 2 map blockout mẫu cũ, di dời dự án sang `D:\AR_Transformer_Gundam`, chạy `ProjectMoveValidation` xác nhận toàn bộ **10 môi trường** tải sạch (`Logs/ProjectMoveValidation.json`).
  - **Git / GitHub**: tạo 5 commit nền tảng trên nhánh `phuc` (`32b4d16` → `e4bcae0`) và tài liệu `Git va GitHub Huong Dan Hang Ngay.docx`.

---

### Bữa 7 — 03/11/2026: Hệ thống Bản đồ Chiến dịch 2D & 30 Biến thể Màn chơi (`CampaignSystem`)
- **Mục tiêu**: Kết nối 6 chiến trường thành một hành trình chiến dịch hoàn chỉnh có bản đồ thế giới, lưu tiến độ và biến thể góc giao chiến.
- **Công việc đã làm** *(hiện đang ở working tree, chưa commit)*:
  - Dựng kiến trúc `Assets/CampaignSystem/`: tiến hóa từ diorama 3D sang **Bản đồ 2D Illustrated Atlas** (`CampaignWorldMap.unity`) với bộ 7 tranh ngang 16:9 (`Art2D/Landscape`: World Map + 6 vùng), hỗ trợ zoom theo con trỏ, pan, xem chi tiết vùng, chuyển cảnh blur (`CampaignTransitionOverlay.cs`).
  - Cấu hình **30 màn chơi** (6 khu vực × 5 màn) trong `CampaignDefinition.asset`:
    - Mọi màn dùng chế độ `PresentationPreview` (1v1), giữ nguyên góc camera chuẩn sau lưng Gundam của từng scene, thay đổi `formationYaw` (hướng đội hình) giữa các màn và bổ sung props nhẹ không ảnh hưởng scene gốc cho màn 02–05 ở Warehouse, Desert, Harbor, Orbital.
  - Tích hợp sâu vào core: cập nhật `TurnBattleManager.cs` (sự kiện `BattleFinished`/`BattleRestarted`, cấu hình chiến dịch), `BattleHUD.cs`, `EnvironmentNavigator.cs` (nút **BẢN ĐỒ CHIẾN DỊCH**), và đưa `CampaignWorldMap.unity` lên vị trí đầu trong `ProjectSettings/EditorBuildSettings.asset`.
  - **Kiểm thử**: `246` kiểm tra dữ liệu/lưu save, `120` kiểm tra luồng thắng/thua/Retry/về map, **975 kiểm tra trên đủ 30 màn** (`ReviewBattleViews/PlayVerification.txt`) kèm 30 ảnh Full HD.

---

### Bữa 8 — 30/11/2026: Khảo sát dự án, Lập sổ lịch sử & Tích hợp Package/Phân hệ từ nhánh `duy`
- **Mục tiêu**: Rà soát tổng thể dự án Unity, lập file `.md` lưu lịch sử từng bữa và kéo toàn bộ package/module từ nhánh `origin/duy` (`76b7b524`) về thư mục dự án hiện tại để chạy liên tục chung trong một project.
- **Công việc đã làm**:
  - Kiểm tra cấu hình Unity `6000.5.8f1`, URP `17.5.0`, toàn bộ build scenes, 10 môi trường catalog, các phân hệ C#, báo cáo kiểm thử và lịch sử từ 26/10/2026 đến 03/11/2026.
  - Khởi tạo file nhật ký `LICH_SU_PHAT_TRIEN.md` tại gốc dự án.
  - Sao lưu `Packages/manifest.json`, `Packages/packages-lock.json` và `ProjectSettings/EditorBuildSettings.asset` vào `Backups/ImportDuy_20261130/`.
  - Cài đặt 5 gói Unity Registry từ nhánh `duy` tương thích Unity `6000.5.8f1` vào `Packages/manifest.json`: `com.unity.xr.arfoundation` (`6.5.1`), `com.unity.xr.arcore` (`6.5.1`), `com.unity.xr.arkit` (`6.5.1`), `com.unity.cloud.gltfast` (`6.20.0`), `com.unity.probuilder` (`6.1.4`).
  - Trích xuất trọn bộ **3.458 mục (~1,08 GB)** gồm `Assets/GundamLobby/`, `Assets/TextMesh Pro/`, `Assets/XR/` từ `origin/duy` (0 xung đột GUID, 0 trùng tên file `.cs`).
  - Sửa lỗi tương thích Unity `6000.5` (`CS0619` `GetInstanceID()` obsolete) trong `Assets/GundamLobby/Progression/Runtime/GundamSkinBinding.cs`.
  - Đăng ký thêm 3 scene (`HomeLobby.unity`, `Stage_1_1.unity`, `Stage_1_2.unity`) và 4 XR config objects vào `EditorBuildSettings.asset`, sau đó đưa `HomeLobby.unity` lên vị trí Scene `#0` (tổng 15 Build Scenes).
  - **Kết nối 2 chiều Sảnh chờ (`HomeLobby`) ↔ Toàn bộ 10 Bản đồ & Chiến dịch 30 màn**:
    - Gắn 5 ghim trên bản đồ 3D hologram trong `BattleModeCatalog.asset` & `BattleController.cs` tới 5 chiến trường thật: **Volcanic Caldera (Lava)**, **Orbital Frontier (Ngoài vũ trụ)**, **Warehouse Sector 09**, **Sunken Harbor (Đáy biển)**, **City Street**.
    - Gắn đủ 5 chế độ trong màn **BATTLE**: `CAMPAIGN` (mở khóa đủ **Chapter 1** AR Story, **Chapter 2** World Atlas 30 màn, **Chapter 3** All 10 Arenas), `AI SKIRMISH` (vào thẳng ghim map đang chọn, Standard 1v1 / Advanced 1v3, thắng cộng Credits & F-Cores), `WORLD MAP` (mở thẳng `CampaignWorldMap.unity`), `TRAINING` (vào thẳng `Sci-Fi Hangar / Sàn tập / Sphere City`), `ALL ARENAS` (mở thẳng `EnvironmentHub.unity` đủ 10 map kể cả Desert Outpost & Biogear Lab).
    - Nâng cấp `EnvironmentNavigator.cs`, `CampaignFlow.cs`, `CampaignAtlasMap.cs`, `CampaignBattleMenu.cs` để tự khởi tạo khi xuất phát từ `HomeLobby.unity` và hiển thị nút **`← SẢNH CHỜ`** ở mọi bản đồ / Hub / Chiến dịch 2D.
  - **Phân tích Đồ án & Thiết kế Deep Learning Bot AI (2 tài liệu + Master Prompt)**:
    - Tạo `Prompts/NHIEM_VU_1_PHAN_TICH_DO_AN_VA_SLIDE_VI.md`: phân tích đồ án từ đầu tới cuối với số liệu codebase thực tế, dàn ý 18 Slide thuyết trình, Q&A Hội đồng và Master Prompt tạo slide.
    - Tạo `Presentation/NOI_DUNG_18_SLIDE_CHI_TIET_VI.md`: kịch bản nội dung đầy đủ từng trang (18 slide), hướng dẫn bố cục, đường dẫn ảnh chụp thật trong dự án, lời thuyết trình (Speaker Notes) và gợi ý Q&A.
    - Tạo `Prompts/NHIEM_VU_2_PHAN_TICH_DEEP_LEARNING_BOT_AI_VI.md`: phân tích chuyên sâu MDP & so sánh 6 phương pháp cho Bot tăng sức mạnh qua 30 level map (gồm **Heuristic Greedy / $\varepsilon$-Greedy**, **Dueling Double DQN**, **PPO**, **PPO + GRU Opponent Encoder**, **Expectimax-AlphaZero MCTS**, **Decision Transformer**) chạy ONNX qua `com.unity.ai.inference 2.6.1`, kèm Master Prompt triển khai 4 Phase.
- **Kết quả kiểm tra**:
  - Biên dịch C# trong Unity `6000.5.8f1` và kiểm tra lại toàn bộ `Assembly-CSharp.csproj` (`dotnet build`): **`Build succeeded.` (0 lỗi biên dịch)**.
  - Kiểm tra tải prefab/GLB (`ガンダム_ライフル.glb`, `rx-78-2_gundam_part_2.glb`, `RX-78-2 Ranged/Melee`, `UnicornGundam_Lobby`, `StrikeRouge/Combat Package`): **đủ mesh, 0 Missing Scripts**.
  - Kiểm tra mở 3 scene (`HomeLobby`: 4.904 đối tượng, `Stage_1_1`: 2.678 đối tượng, `Stage_1_2`: 383 đối tượng) và chạy Play Mode trên `HomeLobby.unity`: **0 Missing Scripts, 0 Error Runtime**.
- **Việc gợi ý cho bữa tiếp theo**:
  - [ ] Chơi thử thực tế toàn bộ vòng lặp trong Unity Play Mode: `HomeLobby` → trang bị/mua đồ → `BATTLE` → vào thử Lava / Vũ trụ / Hangar / World Map → bấm `← SẢNH CHỜ`.
  - [ ] Review diff & commit gọn gàng các thay đổi (`CampaignSystem` + tích hợp từ `duy` + kết nối toàn bộ bản đồ) lên Git.
  - [ ] Nếu cần: đồng bộ skin/trang bị đã chọn ở `HomeLobby` sang mô hình Gundam trong các chiến trường `TurnBasedBattle`, và thử build Android / AR Simulation với `ARFoundation 6.5.1`.

---

### Bữa 9 — 02/12/2026: Đưa đủ 6 bản đồ vào Story Chapters & Đổi góc camera sau lưng Gundam
- **Mục tiêu**: Mở rộng chế độ **Story Campaign (`01 CAMPAIGN`)** thành đủ **3 Chapter × 2 Màn = 6 bản đồ 3D chính** (`City Street`, `Warehouse · Sector 09`, `Desert Outpost`, `Sunken Harbor`, `Volcanic Caldera`, `Orbital Frontier`) theo đúng giao diện chọn màn + HUD chiến đấu Story, đồng thời chuyển toàn bộ góc nhìn chiến đấu về **sau lưng Gundam** giống các bản đồ đã dựng trước đó.
- **Công việc đã làm**:
  - **Camera góc nhìn sau lưng Gundam**:
    - Nâng cấp `Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/CharacterBattlePackage.cs`, `RougeArenaCamera.cs`, `UnicornCombatDemo.cs`, `RougeCinematicDirector.cs`: bổ sung `ConfigureStory(..., freeOrbit, farClip, fov)`, nới khoảng zoom `3.5–40 m`, hạ góc pitch tối thiểu xuống `2°` (và `-80°..85°` cho `freeOrbit` ngoài vũ trụ), nâng `farClipPlane` lên `10.000 m` để không cắt mất Trái Đất NASA & núi lửa, hỗ trợ phím `F` đặt lại góc nhìn trên cả Strike Rouge và Unicorn, đồng bộ URP post-processing & renderer index cho camera cut-in.
    - Cập nhật góc nhìn sau lưng Gundam cho 2 scene Story gốc `Stage_1_1.unity` và `Stage_1_2.unity` (`cameraFocus: (6.05, 1.15, -1.25)`, `cameraPitchYaw: (13, -14)`, `cameraDistance: 8.2`).
  - **Runtime Host chạy Story Mode trực tiếp trên cả 6 bản đồ thật**:
    - Tạo `Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryArenaHost.cs` (`StoryCampaignCatalog`, `StoryArenaSession`, `StoryArenaHost`): khi bấm `DEPLOY` từ `STORY CAMPAIGN // OPERATION LOG`, tải trực tiếp scene 3D thật, giữ nguyên 100% kiến trúc môi trường (kể cả `Warehouse_Sector09`, URP Renderer Index `1` dưới đáy biển `SunkenHarbor`, hiệu ứng dung nham `Volcano`, Trái Đất & thiên thạch `OrbitalFrontier`), đặt Gundam đang trang bị tại Lobby (Strike Rouge / Unicorn + skin & chỉ số nâng cấp) đối đầu đội hình chữ V `3× RX-78-2`, đặt camera sau lưng lệch vai phải giống `BattleOrbitCamera`, gắn đầy đủ `StoryBattleHud` + hộp thoại `PAUSED / VICTORY / DEFEAT / NEXT STAGE / LOBBY` và cộng Credits/F-Core.
    - Cập nhật `StoryBattleHud.cs` (bổ sung `SetFonts`) và `EnvironmentNavigator.cs` (ẩn nút IMGUI chồng chéo khi đang ở Story Mode và tự dọn session khi chuyển chế độ).
  - **Giao diện 3 Chapter / 6 Màn trong `STORY CAMPAIGN // OPERATION LOG`**:
    - Nâng cấp `CampaignHud.cs`, `CampaignHud.Story.cs`, `LobbyStoryFlow.cs` và `BattleModeCatalog.asset` thành **3 thẻ Chapter hoàn chỉnh** có ảnh thu nhỏ thật lấy từ `EnvironmentCatalog`, thanh tiến độ `X/2 STAGES`, ngăn kéo Stage bên trái & Mission Briefing bên phải:
      - **Chapter 1**: `1-1 City Street · Gundam` (`StreetCity_Battle.unity`) & `1-2 Warehouse · Sector 09` (`Warehouse_Battle.unity`)
      - **Chapter 2**: `2-1 Desert Outpost · Red Canyon` (`Desert_Battle.unity`) & `2-2 Sunken Harbor · Thalassa` (`SunkenHarbor_Battle.unity`)
      - **Chapter 3**: `3-1 Volcanic Caldera · Emberfall` (`Volcano_Battle.unity`) & `3-2 Orbital Frontier · Earthward` (`OrbitalFrontier_Battle.unity`)
- **Scene / File chính thay đổi**:
  - `Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryArenaHost.cs` (mới)
  - `Assets/GundamLobby/ARCombat/Game/Features/Story/Runtime/StoryBattleHud.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/CharacterBattlePackage.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/Combat/Scripts/RougeArenaCamera.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/Characters/Unicorn/Runtime/UnicornCombatDemo.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/Characters/StrikeRouge/Runtime/RougeCinematicDirector.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/MainMenu/Lobby/Runtime/CampaignHud.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/MainMenu/Lobby/Runtime/CampaignHud.Story.cs`
  - `Assets/GundamLobby/ARCombat/Game/Features/MainMenu/Lobby/Runtime/LobbyStoryFlow.cs`
  - `Assets/EnvironmentSystem/Scripts/Runtime/EnvironmentNavigator.cs`
  - `Assets/GundamLobby/Battle/Data/BattleModeCatalog.asset`
  - `Assets/GundamLobby/ARCombat/Game/Scenes/Story/Stage_1_1.unity`, `Stage_1_2.unity`

---

### Bữa 10 — 02/12/2026: Triển khai Nhiệm vụ 2 — Deep Learning Progressive Bot AI (`PPO + GRU` & `Expectimax-AlphaZero` ONNX + Unity Sentis 2.6.1)
- **Mục tiêu**: Thay thế hoàn toàn logic Bot modulo chẵn/lẻ cũ bằng hệ thống **Deep Learning Progressive Bot AI** học tăng trí thông minh theo 30 level chiến dịch (6 khu vực × 5 màn), xuất chuẩn **ONNX (opset 15)** và chạy suy luận offline trực tiếp trên **Unity Inference Engine (`com.unity.ai.inference 2.6.1`)**.
- **Công việc đã làm**:
  - **Phase 1 — Headless Battle Simulator (`Tools/BotAI/sim_env.py`)**:
    - Tái hiện chính xác thông số từ `TurnBattleManager.cs`, `BattleTuning.asset` và `CampaignDefinition.asset` (1v1/1v2/1v3, HP/DMG theo vùng, Guard 50%, Ultimate gain, EarthPrison 360 AOE, 6 hành động chiến thuật Bot có Action Masking, 4 kiểu người chơi giả lập `Casual / Aggressive / GuardHeavy / DodgeMaster`, tốc độ benchmark `> 25.000 bước/giây`).
  - **Phase 2 — Huấn luyện, Xuất ONNX & Đánh giá đối chứng (`Tools/BotAI/models.py`, `train_ppo.py`, `train_alphazero.py`, `eval_and_export.py`)**:
    - Huấn luyện **Difficulty-Conditioned PPO + Unrolled GRU Opponent Encoder** (348.160 bước môi trường với 3 tầng Curriculum + cổng đọc vị $\alpha(L)$) → xuất `Assets/TurnBasedBattle/AI/Resources/GundamBotPolicy.onnx` (`247,6 KB`, sai số PyTorch vs ORT `1.91e-06`).
    - Huấn luyện **Expectimax-AlphaZero-lite** (Dual-Head ResNet + Expectimax MCTS có Chance Node theo $\hat{p}_{\text{dodge}}$) → xuất `Assets/TurnBasedBattle/AI/Resources/GundamAlphaZeroNet.onnx` (`310,3 KB`, sai số `1.13e-06`).
    - Đối chứng 4 mô hình qua Level `1 / 10 / 15 / 20 / 30`: tại Boss Level 30, **PPO+GRU** đạt tỷ lệ thắng **`53,8%`** (tăng `+41,3%` so với Bot Modulo cũ `12,5%`), chủ động bật **`TacticalGuard` trước EarthPrison `57,1%`** (so với `0,0%` của `Heuristic Greedy` & `Rule-Based Modulo`), xuất 3 biểu đồ PNG vào `Tools/BotAI/Reports/` và báo cáo `Assets/TurnBasedBattle/AI/Reports/BotAI_Evaluation_VI.md`.
  - **Phase 3 & 4 — Tích hợp Unity Inference Engine 2.6.1 & Kiểm thử (`Assets/TurnBasedBattle/AI/`)**:
    - Tạo trọn bộ runtime: `IBotDecisionPolicy.cs`, `BotAiTelemetry.cs` (ghi nhận lịch sử 6 lượt, nhịp né sớm/muộn & DDA), `BattleStateExtractor.cs` (32-dim state + 6×6 history + 6-dim mask), `RuleBasedAndGreedyPolicies.cs`, `SentisPpoGruBotPolicy.cs`, `SentisAlphaZeroMctsPolicy.cs` (Coroutine chia `16` mô phỏng/frame giữ 60 FPS), `BotAiController.cs` (kèm **Debug Overlay phím `F3`** đổi nóng 4 chính sách + kéo Level 1–30 trực tiếp lúc demo) và `BotAiVerification.cs`.
    - Mở rộng `BattleDefinition.cs`, `BattleEffects.cs`, `TurnBattleManager.cs` thêm 4 hành động chiến thuật (`DelayedFeint`, `GuardBreakShot`, `TacticalGuard`, `SquadOverdrive`) và gắn truyền Level/Region từ `CampaignBattleBridge.cs` (có tự động fallback an toàn về `RuleBased` cho `PresentationPreview` & `manualSimulation`).

---

## 3. Mẫu ghi chép cho các bữa tiếp theo

*(Sao chép khung dưới đây và dán lên trên mục này sau mỗi buổi làm việc)*

```markdown
### Bữa X — DD/MM/YYYY: <Tiêu đề ngắn gọn của buổi làm việc>
- **Mục tiêu**: ...
- **Công việc đã làm**:
  - ...
  - ...
- **Scene / File chính thay đổi**:
  - `...`
- **Kết quả kiểm tra / Bug gặp phải**:
  - ...
- **Commit Git**: `<hash>` (hoặc *Chưa commit*)
- **Việc cần làm bữa sau**:
  - [ ] ...
```
