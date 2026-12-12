# Transformer Gundam

Game chiến thuật Gundam 3D theo lượt, phát triển bằng Unity URP cho Windows và Android. Người chơi chọn kỹ năng theo Burst, phá giáp và phản ứng bằng Dodge/Parry. Dự án có Story, Challenge Boss, Boss Audition, gợi ý kỹ năng bằng AI và phòng đấu online.

**Mở từ:** [HomeLobby](Assets/Game/Scenes/HomeLobby.unity). Khi quay lại dự án sau thời gian tạm nghỉ, đọc [START_HERE.md](START_HERE.md).

Tên sản phẩm là **Transformer Gundam**. Tên repository và một số cấu hình cũ còn chữ AR để giữ tương thích. AR là hướng phát triển tiếp theo, chưa được xem là trải nghiệm hoàn chỉnh của bản demo.

## Nội dung hiện có

| Hệ thống | Nội dung trong source |
|---|---|
| Lobby | Đăng nhập, tutorial, chọn Gundam, chỉ số, kho đồ, cửa hàng và cài đặt Việt/Anh |
| Gundam người chơi | Unicorn, Strike Rouge Ootori và Extreme Gundam / ONEX, nạp qua Combat Profile |
| Story | 6 khu vực × 5 màn = 30 màn, có tiến độ mở khóa |
| Challenge | 6 trận theo mức độ khó, dùng catalog và môi trường chiến đấu |
| Combat | HP, Attack, Defense, Speed, Break Dmg, Armor và Burst 0–5 |
| Boss Audition | Nhập hướng và nhấn Space theo nhịp khi thỏa điều kiện boss/config |
| Online | PvP 1v1, Co-op Boss tối đa 4 người, phòng đấu và đồng bộ qua backend |
| AI | Bot PPO + GRU và Skill Advisor xuất ONNX, suy luận trong Unity |
| Quản trị | Công cụ quản trị và Dev Mode phụ thuộc quyền tài khoản |

Các nội dung trên được đối chiếu từ source. Chúng không xác nhận mọi tổ hợp thiết bị/mạng đã được kiểm thử.

## Môi trường

| Thành phần | Phiên bản/cấu hình project |
|---|---|
| Unity Editor | **6000.5.8f1** |
| Universal Render Pipeline | 17.5.0 |
| Input System | 1.20.0 |
| AI Inference | 2.6.1 |
| glTFast | 6.20.0 |
| Android tối thiểu | API 26 |
| Backend | Python 3.12, FastAPI, PostgreSQL 16, Docker Compose |
| Asset lớn | Git LFS |

Cài Windows Build Support để xuất Windows. Với Android, cài Android Build Support, SDK, NDK và OpenJDK qua Unity Hub. Các package được khóa trong [manifest](Packages/manifest.json) và `Packages/packages-lock.json`.

## Lấy source và mở game

```powershell
git lfs install
git clone --branch main https://github.com/RyezenKaito/AR_Transformer_Gundam.git
Set-Location AR_Transformer_Gundam
git lfs pull
```

1. Dùng Unity Hub mở thư mục vừa clone bằng Unity **6000.5.8f1**.
2. Đợi Unity khôi phục package và import asset.
3. Mở `Assets/Game/Scenes/HomeLobby.unity`, sau đó nhấn Play.
4. Chọn S3 để thử tài khoản cục bộ. Chọn S1/S2 khi backend online sẵn sàng.
5. Đi qua chọn Gundam, Battle, Story/Challenge và quay lại Lobby sau trận.

Tài khoản/save S3 nằm trên máy. S1/S2 dùng backend online và không mặc định có cùng tài khoản hoặc tiến độ với S3. Mỗi người chơi online cần tài khoản riêng.

Các scene test riêng từng model đã được dọn theo danh sách đã duyệt. Dùng Lobby và các trận thật để kiểm tra luồng. Một số script có chữ `CombatTest` vẫn được code hiện hành tham chiếu.

## Bản build và cách xuất

Các bản chạy cục bộ không được commit vào repository:

| Bản | Đường dẫn |
|---|---|
| Windows online | `Builds/Windows/OnlineSyncReviewed/TransformerGundam.exe` |
| Android online | `Builds/Android/Android_OnlineSyncReviewed/TransformerGundam.apk` |
| Beta đã lưu | `Builds/Windows/Beta/` và `Builds/Android/Beta/` |

Giữ **toàn bộ thư mục Windows build**, gồm EXE, `*_Data`, DLL và thư mục đi kèm. Chép riêng EXE không tạo được bản chơi độc lập. Khi kiểm tra online, dùng các client cùng phiên bản.

- Windows: menu **Gundam → Build → Windows Beta Release**, hoặc Build Profiles với Windows x64.
- Android: mở Build Profiles, chọn Android, kiểm tra SDK/NDK, package name và khóa ký trước khi Build.
- Dùng các scene đang bật trong [EditorBuildSettings](ProjectSettings/EditorBuildSettings.asset), với HomeLobby đầu tiên.

Catalog sinh 30 màn Story và 6 Challenge từ dữ liệu, không cần 36 file scene riêng. Các scene `Stage_1_*` và `Challenger_*` cũ còn trong Build Settings là đường tương thích. Cần kiểm tra lời gọi load scene trước khi tiếp tục dọn chúng.

## Backend và online

Source chính ở [Backend](Backend/). Hướng dẫn chi tiết: [Backend/README.md](Backend/README.md).

```powershell
Set-Location Backend
if (-not (Test-Path -LiteralPath .env)) {
    Copy-Item -LiteralPath .env.example -Destination .env
}
# Điền các khóa bí mật trong .env trước khi chạy.
docker compose up -d --build
docker compose ps
```

- Web Console: `http://localhost:8000`
- Swagger: `http://localhost:8000/docs`
- Healthcheck: `http://localhost:8000/health`
- URL cloud mặc định trong client: `https://gundam-cloud-api.onrender.com`

Để điện thoại kết nối backend trên PC, dùng IP LAN truy cập được hoặc URL HTTPS cloud. `127.0.0.1` chỉ trỏ tới chính thiết bị đang chạy game.

Giữ `.env`, khóa ký Android và database dump ở nơi riêng. Không đưa bí mật lên GitHub. `docker compose down` giữ volume PostgreSQL; `docker compose down -v` xóa volume.

Push lên `main` không tự cập nhật một Render service đang lấy source từ nhánh khác. Khi deploy, kiểm tra repository, branch, Root Directory/Dockerfile và environment của service.

`backend_release/` là mốc phục hồi cục bộ từ lần chuyển backend, không phải thư mục mặc định dùng để deploy.

## AI và huấn luyện

| Vai trò | Source | Model chạy trong game |
|---|---|---|
| Bot PPO + GRU | `Tools/BotAI/` | `GundamBotPolicy.onnx` |
| Gợi ý kỹ năng/mục tiêu | `Tools/SkillAdvisorAI/` | `GundamSkillAdvisor.onnx` |

ONNX và dữ liệu hiệu chuẩn Unity nằm trong `Assets/Game/Features/World/TurnBasedBattle/AI/Resources/`. Chơi với model có sẵn không cần train lại.

```powershell
powershell -ExecutionPolicy Bypass -File Tools/AutoTrain/run_overnight.ps1 -Smoke -Models advisor,ppo -Init current
```

Đọc [hướng dẫn AutoTrain](Tools/AutoTrain/README.md) trước lượt train dài. `-Models advisor,ppo` giới hạn đúng hai model. Mặc định cũ của pipeline còn chứa AlphaZero. Runtime cũng còn nhánh AlphaZero/MCTS, nên cần refactor trước khi bỏ các file đó. Lệnh trên không tự bảo đảm CUDA/GPU đã cài đúng.

Giữ source mô phỏng, checkpoint PT, ONNX, calibration, parity vectors, config và kết quả đánh giá để tiếp tục huấn luyện. Chỉ thay model trong Assets sau khi kiểm tra xuất ONNX, parity và gameplay.

## Cấu trúc cần giữ

```text
AR_Transformer_Gundam/
├── Assets/             Scene, C#, prefab, model, animation, UI, audio, data
├── Packages/           Package manifest và lock
├── ProjectSettings/    Cấu hình Unity, render, input và build
├── Backend/            API, WebSocket, Docker và database
├── Tools/              Build, huấn luyện AI và công cụ tạo tài nguyên
├── Docs/               Thiết kế, hướng dẫn, báo cáo và bằng chứng kiểm tra
├── SourceArt/          Nguồn Blender/art để tiếp tục chỉnh sửa
├── Sources/            Tài nguyên/map nguồn và giấy phép
├── Builds/             Bản đã xuất, lưu cục bộ
├── Archive/            Mốc phục hồi cục bộ
├── work/               Nguồn authoring và output xử lý cần phân loại
├── START_HERE.md       Luồng khởi động lại dự án
└── README.md
```

Giữ asset kèm `.meta`. `Library`, `Temp`, `Logs` và môi trường Python có thể sinh lại. `work`, `Archive`, `Docs/Reports` có nhiều file bị Git bỏ qua, không tự khôi phục chỉ bằng clone.

Trên máy cũ, `Docs/Art`, `Docs/BlueFlame`, `Docs/SkyDefender`, `Docs/SceneBackups` là junction. Công cụ authoring cũ có thể cần tạo lại chúng bằng `Tools/Build/Setup-LegacyPaths.ps1`. Không xóa đệ quy qua junction.

## Kiểm tra khi tiếp tục phát triển

1. Kiểm tra `git status` và nhánh trước khi sửa.
2. Unity hết lỗi compile, HomeLobby mở được, các scene bật trong Build Settings còn tồn tại.
3. Thử ba profile nhân vật, font Việt/Anh, menu và nút Back.
4. Chạy một màn Story, một Challenge, Boss Audition và kiểm tra kết quả trận.
5. Online: hai client cùng thấy ready, bắt đầu trận, lượt đánh, HP/Armor, VFX, retry và thoát phòng.
6. Giữ commit/build tốt trước khi nâng Unity, đổi model AI hoặc merge nhánh thành viên.

Đợt dọn 13/12/2026 có kiểm tra hash và hồ sơ tại `Docs/Reports/Cleanup_Review_20261213/`. Đợt compile trước ghi nhận 0 lỗi C# nhưng Play Mode bị chặn bởi license Unity. Cần kiểm thử gameplay lại khi Editor sẵn sàng.

Word, slide, video và một số nguồn dựng chỉ tồn tại cục bộ hoặc ở kho bàn giao riêng. Xem bộ cần giữ trong [START_HERE.md](START_HERE.md).
