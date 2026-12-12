# Khởi động lại Transformer Gundam

Cập nhật ngày 13/12/2026. Đây là điểm bắt đầu khi mở lại dự án sau thời gian tạm nghỉ.

## 1. Xác định bản source

Repository: `https://github.com/RyezenKaito/AR_Transformer_Gundam.git`.

```powershell
git status --short --branch
git log -5 --oneline
```

Giữ bản sao hoặc commit thay đổi đang làm trước khi cập nhật nhánh. Không dùng `reset --hard` hoặc `clean -fdx` trên thư mục có tài liệu/source cục bộ. Khi clone mới, dùng Git LFS và làm theo [README](README.md).

## 2. Mở Unity

- Editor **6000.5.8f1**, theo `ProjectSettings/ProjectVersion.txt`.
- Scene đầu: `Assets/Game/Scenes/HomeLobby.unity`.
- Build scene: `ProjectSettings/EditorBuildSettings.asset`.
- Package: `Packages/manifest.json` và `Packages/packages-lock.json`.

Đợi import và compile, thử S3 cục bộ trước rồi đi qua chọn Gundam, Story và quay về Lobby. Nếu Unity thiếu license, xử lý đăng nhập/license trong Hub trước khi đánh giá source.

## 3. Các điểm vào của source

| Cần làm gì | Điểm bắt đầu |
|---|---|
| Lobby, login, save, online | `Assets/Game/Features/MainMenu/Lobby/` |
| Nhân vật chơi được | `Assets/Game/Features/Characters/Scripts/PlayerSelectionData.cs` |
| Profile/skill/animation | `Assets/Game/Features/Characters/<nhân vật>/Resources/CombatProfiles/`, cùng thư mục Runtime/Animations của nhân vật |
| 30 Story + 6 Challenge | `Assets/Game/Features/Story/Runtime/StoryArenaHost.cs`, lớp StoryCampaignCatalog |
| Boss và chỉ số | `Assets/Game/Features/Challenge/` |
| Boss Audition | `Assets/Game/Features/World/BossDomain/` |
| AI runtime và ONNX | `Assets/Game/Features/World/TurnBasedBattle/AI/` |
| Train bot và Advisor | `Tools/BotAI/`, `Tools/SkillAdvisorAI/`, `Tools/AutoTrain/` |
| API, DB, Web Console | `Backend/app/`, `Backend/docker-compose.yml` |
| Windows build | `Assets/Tools/Editor/Lobby/TeamWindowsBuild.cs` |

Phạm vi phát triển AI là PPO + GRU và Skill Advisor. Repo còn nhánh AlphaZero được runtime tham chiếu. Không bỏ cơ chế đó chỉ bằng dọn file.

## 4. Khởi động backend nếu cần online

Đọc [Backend/README.md](Backend/README.md). Giữ `.env` thật riêng, dùng `.env.example` khi dựng máy mới.

```powershell
Set-Location Backend
docker compose up -d --build
docker compose ps
docker compose logs --tail 50 api
```

Kiểm tra `http://localhost:8000/health`. Hai client dùng địa chỉ chung truy cập được và tài khoản khác nhau. S3 không thay thế dữ liệu S1/S2.

Volume PostgreSQL nằm ngoài source. Trước khi gỡ Docker/chuyển máy, xuất database bằng `pg_dump` và lưu file dump ở kho riêng. Push Git không backup tài khoản/save.

## 5. Bộ cần giữ trên máy hoặc kho bàn giao

| Bộ | Cần giữ |
|---|---|
| Source mở được | Assets kèm META, Packages, ProjectSettings, Backend, Tools, Git và các file cấu hình gốc |
| AI tiếp tục train | Checkpoint PT, ONNX, calibration/parity vectors, source mô phỏng, config và báo cáo đánh giá |
| Sản phẩm đã demo | Toàn bộ Windows build tốt, APK Beta/online và icon. Giữ dữ liệu/DLL đi kèm EXE |
| Hồ sơ bảo vệ | Word chính, slide nguồn chỉnh sửa được, PDF cuối, tài liệu AI, kịch bản và ảnh gốc |
| Nguồn sáng tạo | Blender/FBX/animation, map/texture gốc, giấy phép, audio/footage chính và nguồn dựng cần thiết |
| Dữ liệu riêng | ENV, khóa ký Android nếu có, cấu hình triển khai, database dump, save cục bộ cần giữ |
| Mốc phục hồi | Backup duy nhất chưa có nguồn khôi phục thay thế đã kiểm chứng |
| Theo quyết định hiện tại | Giữ Library và đủ 16 file E4 trong hai thư mục report dưới work |

Một số file trên bị Git bỏ qua. Chỉ bỏ bản cục bộ sau khi bản lưu bên ngoài đã được kiểm tra. Không đưa bí mật/dữ liệu người chơi lên repository.

## 6. Trạng thái dọn dẹp

- A1/A2/A3/B_CACHE và dọn Clone đã hoàn tất. Scene test riêng đã được bỏ, một số menu chuyển về Story Battle.
- E1/E2/E3 đã xóa 2.720 file, 619.938.357 byte. **E4 giữ nguyên** theo yêu cầu.
- Hồ sơ cục bộ: `Docs/Reports/Cleanup_Audit_20261212/`, `Docs/Reports/Cleanup_Review_20261213/`.
- Đã có kết quả compile C# 0 lỗi ở đợt trước. Play Mode chưa được xác nhận lại khi Unity thiếu license. Không dùng hồ sơ cũ thay việc thử gameplay sau merge.

## 7. Trước tính năng tiếp theo

1. Ghi mục tiêu và file liên quan vào plan ngắn.
2. Thử Lobby, Story, Challenge và Audition.
3. Với online, thử Windows + Android bằng hai tài khoản.
4. Giữ commit tốt và build đang chạy trước khi thay đổi.
5. Cập nhật README khi môi trường, đường dẫn hoặc luồng khởi động thay đổi.
