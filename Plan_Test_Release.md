# Plan Test Release — AR Transformer Gundam

> Ngày lập: 09/12/2026 · Phiên bản đang đánh giá: `0.9.0-beta.1` (Unity 6000.5.8f1)
> Nguồn đối chiếu: `Beta_Test_Transformer_Gundam.md`, `Docs/Reports/BetaReadinessReport.md` (06:06 sáng 09/12), `Docs/Reports/Beta/Play/Validation.txt`, `Docs/Reports/TeamIntegration20261208/Handover.txt`, source code `Assets/Game`, `Backend/`, `ProjectSettings/`.
> Tài liệu này chỉ ghi nhận và đề xuất kiểm thử. Không có file nào khác bị sửa khi lập plan.

---

## 1. Kết luận nhanh

Game đã có **luồng chơi chính hoàn chỉnh trên PC (Windows)**: Đăng nhập → Tutorial → Lobby → Shop/Inventory/Weaponry → Story Chương 1 (3 màn) → Challenge (5 hành tinh) → Pause/Settings. Toàn bộ 26 kiểm tra tự động của `BetaReadinessValidator` đều PASS.

Tuy nhiên **chưa đủ điều kiện phát hành**, vì 6 điểm chặn (blocker) sau:

| # | Điểm chặn | Vì sao chặn |
|---|---|---|
| B1 | ~50 file đã sửa nhưng **chưa commit** (toàn bộ đợt Beta M1–M8) | Mất máy / lỗi ổ G: là mất toàn bộ công việc Beta; không có mốc để rollback. |
| B2 | Server cloud đang chạy **chưa có API đăng nhập** (`/api/auth/*`) theo Handover 08/12 | Bản build nối cloud sẽ không đăng ký/đăng nhập được, chỉ còn tài khoản offline. |
| B3 | **AR không có trong bản build**: 9 scene build không scene nào chứa `ARSession`/`ARPlacement`; script AR chỉ dùng trong Sandbox | Tên sản phẩm là "AR Transformer Gundam" nhưng người chơi không gặp tính năng AR nào. Cần quyết định: bỏ AR khỏi Beta, hoặc đưa vào. |
| B4 | **Chưa có bản Android Beta**: APK duy nhất là `UnicornGundamDemo.apk` (bản demo cũ) | Mọi tiêu chí mobile/AR/SafeArea chưa được kiểm. |
| B5 | Còn **5 nút/nhãn "Feature in development"** trong `HomeLobby.unity` (BULK DISCARD, LIST ON MARKETPLACE, BULK SELL, COMMS, và 1 text tĩnh) | Vi phạm checklist mục 10 của Beta plan ("không còn nút In development"). Validator chỉ quét C#, không quét text trong scene nên không bắt được. |
| B6 | Build Windows gần nhất là **Development build** (515 warning), chưa có bản Release sạch | Còn watermark "Development Build", chưa smoke test bản release. |

---

## 2. Mức độ hoàn thiện theo hạng mục

Phần trăm là ước lượng của người rà soát dựa trên code và báo cáo hiện có, không phải số đo.

| Hạng mục | Trạng thái | Ước lượng | Ghi chú / bằng chứng |
|---|---|---:|---|
| Hiển thị 1.0x, MSAA, 1920×1080 | Xong (tự động) | 90% | Validator PASS. Chưa test 21:9, 1440p, màn DPI 125–150%. |
| Tài khoản & data theo người chơi | Xong (tự động) | 85% | Starter ONEX, giá, tách 2 tài khoản PASS. Còn fallback `"Unicorn"` trong `OnlineSquadPanel.cs:410,563` và `GundamStoryJournal.cs:163`. |
| Đa ngôn ngữ EN/VI | Gần xong | 80% | 1303 key parity PASS. Còn `VietnameseLocalizer.cs` (plan yêu cầu gỡ), text cứng trong scene (B5), 6 Editor builder còn chuỗi tiếng Việt cứng (`ShopScreenBuilder` "Nhập tên vật phẩm...", `LobbyVietnameseBuilder`...) có thể "nướng" lại vào scene nếu chạy lại builder. |
| Settings, Pause, Loading | Xong (tự động) | 85% | Pause/Resume/Settings trong trận PASS. Chưa test lưu cài đặt sau khi tắt/mở lại game trên build thật. |
| Âm thanh | Có đủ asset | 70% | 9 BGM, 18 UI SFX, mixer PASS. Mix âm thanh chiêu chưa nghe/chỉnh thủ công. |
| Story | Chương 1 | 60% | Chỉ có `Stage_1_1..1_3`. Bảng "Rewards placeholder" trong `CampaignHud.Story.cs:185`. |
| Challenge | Xong | 85% | 5 hành tinh mở được; rhythm judgment PASS. Chưa test cân bằng độ khó. |
| Shop / Inventory / Weaponry | Gần xong | 75% | Mua/trang bị PASS. Bulk sell/discard/marketplace chưa làm (B5). Skin "COMING SOON". |
| Online 4P / Cloud sync | Chưa kiểm | 40% | Chỉ mới test UI phòng + backend in-memory. Server cloud thiếu auth (B2). Chưa test 2 máy thật. |
| Backend (FastAPI) | Có test | 75% | 3 file pytest. Cần xác nhận `GUNDAM_ADMIN_KEY`, CORS production, rate limit. |
| AR | Chưa tích hợp | 15% | B3. |
| Android | Chưa build Beta | 20% | B4. `AndroidTargetSdkVersion: 0` (tự chọn cao nhất), min SDK 26, ARM64, IL2CPP. |
| Build & phát hành | Chưa | 40% | B1, B6. `Builds/Windows/AR_Transformer_Gundam/Beta` có bản dev. |
| Tài liệu | Lỗi thời | 40% | `README.md`, `ProjectStructure.md` vẫn mô tả bản Unicorn Demo. |

**Tổng thể (PC Beta, không tính AR/Android): khoảng 75–80%. Tính cả AR + Android: khoảng 55–60%.**

---

## 3. Luồng đánh giá mức hoàn thiện (Release Gate)

Chạy tuần tự. Gate sau chỉ bắt đầu khi gate trước PASS. Ghi kết quả vào bảng ở mục 7.

```text
G0 Repo sạch  →  G1 Tự động  →  G2 Chức năng PC  →  G3 Online/Backend  →  G4 Android/AR  →  G5 Release build  →  GO / NO-GO
```

| Gate | Mục tiêu | Cách chạy | Điều kiện qua |
|---|---|---|---|
| **G0 — Repo** | Có mốc code an toàn | `git status` sạch, commit + tag `v0.9.0-beta.1-rc1`, push lên remote | 0 file chưa commit; tag tồn tại trên remote |
| **G1 — Tự động** | Không hồi quy | Unity: `Gundam/Beta/Run Full Beta Readiness Check`; Backend: `pytest Backend/tests -q`; các validator Challenge/Story trong `Assets/Tools/Editor` | 0 FAIL, 0 lỗi biên dịch, pytest 100% pass |
| **G2 — Chức năng PC** | Người chơi đi trọn luồng không cụt | Test case nhóm TC-FLOW, TC-LOC, TC-UI, TC-SET, TC-AUD, TC-ECO (mục 5) trên Editor và build Windows | 100% P0 pass, ≥ 90% P1 pass, không crash |
| **G3 — Online/Backend** | Cloud dùng được thật | TC-NET, TC-BE trên server đã deploy | Đăng ký/đăng nhập cloud OK, 2 client cùng phòng OK, mất mạng không mất save |
| **G4 — Android/AR** | Chạy được trên điện thoại | TC-AND, TC-AR (hoặc ghi rõ "AR ngoài phạm vi Beta") | Cài được, ≥ 30 FPS, không tràn UI, AR hoạt động hoặc ẩn sạch |
| **G5 — Release build** | Bản phát hành sạch | TC-REL | Không watermark Development, smoke test trọn luồng, file build được lưu và ghi checksum |

---

## 4. Danh sách thiếu sót cần xử lý

| ID | Mức | Thiếu sót | Bằng chứng | Đề xuất |
|---|---|---|---|---|
| GAP-01 | P0 | ~50 file Beta chưa commit | `git status` 09/12 | Commit theo milestone, push, tag RC |
| GAP-02 | P0 | Cloud server thiếu `/api/auth/register, /login, /me, /tutorial` | `Handover.txt` mục ONLINE BACKEND STATUS | Deploy lại Backend, kiểm `/docs` |
| GAP-03 | P0 | AR không có trong build | `EditorBuildSettings` 9 scene, không scene nào chứa script AR | Quyết định phạm vi; nếu giữ AR thì thêm scene/nút AR Hangar |
| GAP-04 | P0 | Không có APK Beta | `Builds/Android` chỉ có UnicornDemo | Build APK Beta, test máy ARCore + máy không ARCore |
| GAP-05 | P0 | 5 chỗ "Feature in development" trong HomeLobby | `HomeLobby.unity` dòng 32444, 128986, 167589, 220044, 308155 | Ẩn nút hoặc làm tính năng; thêm quét scene vào validator |
| GAP-06 | P0 | Chưa có bản Windows Release | `Handover.txt`: Development build, 515 warnings | Build Release, smoke test |
| GAP-07 | P1 | Fallback `"Unicorn"` khi chưa có unit | `OnlineSquadPanel.cs:410,563`, `GundamStoryJournal.cs:163` | Đổi fallback sang Gundam đang trang bị / `Extreme` |
| GAP-08 | P1 | `VietnameseLocalizer.cs` vẫn còn | Beta plan M4 yêu cầu gỡ | Xác nhận không còn component trong scene, rồi gỡ |
| GAP-09 | P1 | Editor builder còn chuỗi VI cứng | `ShopScreenBuilder.cs:88`, `LobbyVietnameseBuilder.cs:91`, 4 builder khác | Chuyển sang `Loc.Get` hoặc ghi chú "không chạy lại builder" |
| GAP-10 | P1 | Validator không quét text trong scene/prefab | GAP-05 lọt qua | Mở rộng `BetaReadinessValidator` quét `m_text` / `m_StringArgument` |
| GAP-11 | P1 | Online 2 client chưa test end-to-end | `Handover.txt` | Chạy TC-NET-02..05 |
| GAP-12 | P1 | Mix âm thanh chiêu chưa nghe thử | `BetaReadinessReport.md` Manual | TC-AUD-03 |
| GAP-13 | P1 | Kinh tế 30–45 phút chưa đo | `BetaReadinessReport.md` Manual | TC-ECO-03 |
| GAP-14 | P1 | Story chỉ có Chương 1, ô phần thưởng placeholder | `CampaignHud.Story.cs:185` | Xác nhận UI không hiện chữ placeholder; ghi phạm vi Beta = Chương 1 |
| GAP-15 | P2 | Skin "COMING SOON" | `en.json legacy.label251/255` | Chấp nhận cho Beta hoặc ẩn |
| GAP-16 | P2 | 31 lệnh `Debug.Log` trong runtime | grep `Assets/Game` | Bọc trong `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` |
| GAP-17 | P2 | README, ProjectStructure lỗi thời | Nội dung vẫn là Unicorn Demo | Cập nhật sau khi chốt RC |
| GAP-18 | P2 | Bảo mật backend production | `GUNDAM_ADMIN_KEY` từ env, `admin_seed.py` chứa hash bootstrap | Đặt key mạnh, đổi mật khẩu admin sau seed, CORS chỉ domain thật |

---

## 5. Test case

Cột **Mức**: P0 = phải pass để phát hành, P1 = nên pass, P2 = có thể ghi nhận.
Môi trường: **E** = Unity Editor, **W** = build Windows, **A** = Android, **S** = server cloud.

### 5.1. Repo & Build (G0, G5)

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-REPO-01 | P0 | — | `git status` | Không còn file chưa commit |
| TC-REPO-02 | P0 | — | Clone repo sang thư mục mới, mở bằng Unity 6000.5.8f1 | Import xong, 0 lỗi biên dịch, 0 missing script ở 9 scene |
| TC-REPO-03 | P1 | — | Chạy `Tools/Build/Setup-LegacyPaths.ps1` trên máy khác | Junction tạo đúng, builder trong Models không lỗi đường dẫn |
| TC-REL-01 | P0 | W | Build Windows 64-bit, tắt Development Build | Build thành công, không watermark "Development Build" |
| TC-REL-02 | P0 | W | Mở `.exe` lần đầu trên máy chưa từng chạy game | Vào màn Login < 15 giây, không crash |
| TC-REL-03 | P0 | W | Kiểm tên cửa sổ, icon, splash | "AR Transformer Gundam", không còn "Unicorn Gundam Demo" |
| TC-REL-04 | P1 | W | Mở `Player.log` sau 1 vòng chơi | 0 `NullReferenceException`, 0 `MissingReferenceException` |

### 5.2. Luồng chính (G2)

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-FLOW-01 | P0 | E, W | Đăng ký tài khoản mới (offline) | Vào Tutorial, chỉ sở hữu ONEX, 1500 Credits |
| TC-FLOW-02 | P0 | E, W | Hoàn thành Tutorial Lobby → Shop → Weaponry → trận hướng dẫn | Không kẹt bước, spotlight đúng nút, kết thúc về Lobby |
| TC-FLOW-03 | P0 | E, W | Chơi Story 1-1 → 1-2 → 1-3 bằng ONEX | Thắng được, nhận thưởng, màn sau mở khóa |
| TC-FLOW-04 | P0 | E, W | Chơi Challenge Mercury → Saturn | Rhythm 4 làn chạy, boss có kết thúc thắng/thua, về Lobby đúng |
| TC-FLOW-05 | P0 | E, W | Thua 1 trận Story | Có màn thua, nút thử lại/về Lobby hoạt động, không mất data |
| TC-FLOW-06 | P0 | E, W | Đăng xuất → đăng nhập lại cùng tài khoản | Giữ nguyên Gundam, Credits, màn đã qua |
| TC-FLOW-07 | P0 | E, W | Tạo tài khoản B trên cùng máy | B chỉ có ONEX; dữ liệu A không bị ảnh hưởng |
| TC-FLOW-08 | P1 | W | Tắt game bằng Alt+F4 giữa trận, mở lại | Không hỏng save; tiến độ trước trận còn nguyên |
| TC-FLOW-09 | P1 | E | Chọn "bỏ qua tutorial" (onboarding choice) | Vào Lobby bình thường, tutorial không bật lại |

### 5.3. Gundam & Combat

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-GUN-01 | P0 | E, W | Dùng từng chiêu 1-2-3-Ult của ONEX, Unicorn, Strike Rouge trong Story | Chiêu chạy hết, có VFX + âm thanh, gây sát thương |
| TC-GUN-02 | P0 | E | Tài khoản mới, vào Online Squad / Story Journal khi chưa mua Unicorn (GAP-07) | Hiện ONEX, không hiện tên/model Unicorn |
| TC-GUN-03 | P1 | E | Đổi skin cho từng Gundam | ONEX, Unicorn, Strike Rouge đều đổi được và lưu lại |
| TC-GUN-04 | P1 | E | Đổi Gundam giữa các trận | Trận sau dùng đúng Gundam mới, HUD đúng tên |

### 5.4. Kinh tế & Shop

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-ECO-01 | P0 | E | Mua Unicorn khi không đủ Credits | Bị chặn, có thông báo rõ, Credits không đổi |
| TC-ECO-02 | P0 | E | Mua Unicorn khi đủ Credits, trang bị | Trừ đúng giá, Unicorn mở khóa, lưu sau khi đăng nhập lại |
| TC-ECO-03 | P1 | W | Tài khoản mới chơi liên tục, bấm giờ tới lúc đủ tiền mua Gundam thứ 2 | Trong khoảng 30–45 phút (mục tiêu Beta plan 7.2) |
| TC-ECO-04 | P1 | E | Dùng item (xp_chip, credit_cache, assault_module) | Hiệu ứng đúng, số lượng giảm đúng |

### 5.5. Ngôn ngữ

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-LOC-01 | P0 | W | Chọn English, đi trọn TC-FLOW-01..04 | 0 chữ tiếng Việt, 0 key thô (dạng `legacy.labelXX`) |
| TC-LOC-02 | P0 | W | Chọn Tiếng Việt, đi trọn TC-FLOW-01..04 | 0 chữ tiếng Anh ngoài tên riêng, dấu hiển thị đúng font |
| TC-LOC-03 | P0 | W | Đổi ngôn ngữ trong Settings khi đang ở Lobby và khi Pause trong trận | Đổi ngay, không cần khởi động lại, không vỡ layout |
| TC-LOC-04 | P1 | W | Gây lỗi backend (sai mật khẩu, trùng tên) ở cả 2 ngôn ngữ | Thông báo lỗi đúng ngôn ngữ |
| TC-LOC-05 | P1 | E | Tìm component `VietnameseLocalizer` trong 9 scene (GAP-08) | Không còn; nếu còn thì không ghi đè khi chọn English |

### 5.6. UI & tính năng dở dang

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-UI-01 | P0 | W | Inventory: bấm BULK DISCARD, BULK SELL, LIST ON MARKETPLACE (GAP-05) | Nút bị ẩn hoặc hoạt động thật; không hiện "Feature in development" |
| TC-UI-02 | P0 | W | Lobby: bấm COMMS | Như trên |
| TC-UI-03 | P0 | W | Tìm chữ "In development", "Coming soon", "placeholder" trên mọi màn hình | Không có, hoặc đã được duyệt giữ lại cho Beta (ghi rõ) |
| TC-UI-04 | P1 | W | Story briefing: xem khung phần thưởng (GAP-14) | Hiện phần thưởng thật, không phải ô trống |
| TC-UI-05 | P1 | W | Chạy ở 1280×720, 1920×1080, 2560×1440, 2560×1080 (21:9) | UI không tràn, không lệch, chữ sắc |
| TC-UI-06 | P1 | W | Windows scale 150% | Không mờ, không lệch click |

### 5.7. Settings & Âm thanh

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-SET-01 | P0 | W | Đổi Master/BGM/SFX/UI, độ phân giải, chất lượng, FPS; tắt game; mở lại | Mọi cài đặt được giữ |
| TC-SET-02 | P0 | W | Esc trong trận → Settings → Resume | Trận dừng hẳn và tiếp tục đúng trạng thái |
| TC-SET-03 | P1 | W | Quit từ Lobby và từ Pause | Có hỏi xác nhận, auto-save trước khi thoát |
| TC-AUD-01 | P0 | W | Lobby → trận → Lobby | Nhạc đổi đúng track, không chồng 2 nhạc |
| TC-AUD-02 | P1 | W | Bấm mọi loại nút, hover, mua đồ, nâng cấp | Có SFX, không bị lặp chói |
| TC-AUD-03 | P1 | W | Nghe từng chiêu của 3 Gundam (GAP-12) | Âm thanh trùng khung va chạm, không át BGM |
| TC-AUD-04 | P1 | W | Mute Master | Hoàn toàn im lặng, kể cả video/cutscene |

### 5.8. Online & Backend (G3)

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-BE-01 | P0 | S | Mở `<server>/docs` | Có đủ `/api/auth/register`, `/login`, `/me`, `/tutorial` (GAP-02) |
| TC-BE-02 | P0 | — | `pytest Backend/tests -q` | 100% pass |
| TC-BE-03 | P0 | S | Gọi API save không có / sai Bearer token | Trả 401/403, không đọc/ghi được save người khác |
| TC-BE-04 | P0 | S | Gọi API admin không có `GUNDAM_ADMIN_KEY` | Trả 403 (GAP-18) |
| TC-BE-05 | P1 | S | Server ngủ (cold start trên Render), mở game | Game báo đang kết nối, không treo, tự thử lại |
| TC-NET-01 | P0 | W + S | Đăng ký tài khoản cloud, đăng nhập trên máy thứ 2 | Cùng dữ liệu trên 2 máy |
| TC-NET-02 | P0 | W×2 + S | 2 máy tạo/vào cùng phòng Online Squad | Thấy nhau, thấy đúng Gundam của nhau (GAP-11) |
| TC-NET-03 | P1 | W×2 + S | Vào trận online, 1 máy rút mạng 10 giây rồi cắm lại | Máy còn lại không crash; máy rớt vào lại được hoặc được báo rõ |
| TC-NET-04 | P1 | W×4 + S | 4 người cùng phòng | Phòng đầy, người thứ 5 bị từ chối rõ ràng |
| TC-NET-05 | P1 | W + S | Gửi Report Bug từ `BetaFeedbackOverlay` | Server nhận được qua `POST /api/feedback` |

### 5.9. Android & AR (G4)

| ID | Mức | Môi trường | Bước | Kết quả mong đợi |
|---|---|---|---|---|
| TC-AND-01 | P0 | A | Build APK Beta, cài trên Android 8+ | Cài và mở được, vào Login |
| TC-AND-02 | P0 | A | Chơi TC-FLOW-01..04 bằng cảm ứng | Mọi nút bấm được, joystick/skill dùng được |
| TC-AND-03 | P0 | A | Máy có tai thỏ / đục lỗ | UI không bị che (SafeArea) |
| TC-AND-04 | P1 | A | Đo FPS trong trận nặng nhất (Stage 1-3, Saturn) | ≥ 30 FPS, không nóng máy bất thường sau 15 phút |
| TC-AND-05 | P1 | A | Ẩn app 1 phút rồi mở lại | Không mất trạng thái, nhạc tiếp tục |
| TC-AR-01 | P0 | — | Chốt phạm vi AR cho Beta (GAP-03) | Có quyết định ghi lại: "AR có" hoặc "AR ngoài Beta" |
| TC-AR-02 | P0* | A (ARCore) | Nếu AR có: mở AR Hangar, quét mặt phẳng, đặt Gundam | Đặt được, xoay/zoom được, thoát về Lobby không lỗi |
| TC-AR-03 | P0* | A (không ARCore) | Nếu AR có: mở AR trên máy không hỗ trợ | Báo không hỗ trợ, ẩn nút hoặc chuyển sân ảo, không crash |

\* Chỉ bắt buộc nếu TC-AR-01 chọn đưa AR vào Beta.

---

## 6. Tiêu chí GO / NO-GO

**GO** khi:
- Tất cả 6 blocker ở mục 1 đã xử lý (hoặc B3 được ghi rõ "AR ngoài phạm vi Beta").
- 100% test case P0 pass ở môi trường được yêu cầu.
- ≥ 90% test case P1 pass; P1 lỗi còn lại có issue ghi lại.
- `BetaReadinessValidator` và `pytest` vẫn 0 FAIL trên commit RC.
- Có build Windows Release (và APK nếu Beta có Android) kèm checksum trong `Docs/Reports/`.

**NO-GO** khi có một trong các điều: crash trong luồng chính, mất save, lẫn dữ liệu giữa tài khoản, không đăng nhập được cloud, hoặc còn chữ "In development" lộ ra người chơi.

---

## 7. Mẫu ghi kết quả

Sao chép bảng này mỗi lần chạy test, lưu vào `Docs/Reports/ReleaseTest/<ngày>.md`.

| ID | Người test | Ngày | Build / commit | Môi trường | Kết quả (PASS/FAIL/BLOCKED) | Ghi chú / link ảnh |
|---|---|---|---|---|---|---|
| TC-REPO-01 | | | | | | |
| TC-FLOW-01 | | | | | | |
| ... | | | | | | |

**Tổng hợp gate**

| Gate | Ngày chạy | PASS | FAIL | BLOCKED | Kết luận |
|---|---|---:|---:|---:|---|
| G0 Repo | | | | | |
| G1 Tự động | | | | | |
| G2 Chức năng PC | | | | | |
| G3 Online/Backend | | | | | |
| G4 Android/AR | | | | | |
| G5 Release | | | | | |

---

## 8. Thứ tự làm đề xuất

1. **Ngay hôm nay**: GAP-01 (commit + push), chốt quyết định AR (TC-AR-01).
2. **Ngày 1–2**: GAP-05, GAP-07, GAP-08, GAP-10 (sửa nhỏ, chạy lại G1).
3. **Ngày 2–3**: GAP-02 deploy backend → chạy G3.
4. **Ngày 3–4**: G2 đầy đủ trên build Windows, song song GAP-04 build Android → G4.
5. **Ngày 5**: GAP-06 build Release → G5 → họp GO/NO-GO.
