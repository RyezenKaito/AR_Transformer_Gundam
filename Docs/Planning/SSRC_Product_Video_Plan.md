# Kế hoạch video SSRC — AR Transformer Gundam

Cập nhật: **04/12/2026**. Đây là file ngữ cảnh, kế hoạch và nhật ký bàn giao duy nhất cho công việc làm video. Khi tiếp tục phiên mới, đọc mục 1, 6 và 8 trước.

## 1. Quyết định hiện hành của người dùng

- Video giới thiệu sản phẩm để trình diễn tại hội nghị SSRC của trường.
- Kịch bản dự kiến 180 giây, khung ngang 16:9, Full HD 30 FPS. Thời lượng sẽ điều chỉnh nếu hội nghị có quy định khác.
- Intro dùng **Unicorn base chuẩn của project**, dựng/render bằng **Blender**, bối cảnh vũ trụ.
- Gameplay và Lobby có thể quay từ Unity hiện tại.
- **Challenge phải dựng/render ngoài Unity bằng Blender.** Scene showcase Unity cũ không còn là phương án được chọn.
- Dùng đúng tài nguyên map vũ trụ **Orbital Frontier · Earthward** từ branch **phuc**, không tự thay bằng một sàn tập chung.
- Tham khảo nhịp chuyển skill → va chạm → QTE → kết liễu trong [video boss Baran, từ 2:40](https://www.youtube.com/watch?v=Ts1wgfEfxbI&t=160s). Đã xem trực tiếp đoạn 2:40–2:59 qua trình duyệt. Đây là tham khảo nhịp dàn dựng; không lấy footage của video đưa vào sản phẩm.
- **Bỏ thông báo “boss dưới 50% HP”.** Điều kiện được xử lý kín; cảnh đi thẳng từ ult vào cú khóa kiếm và bảng nhịp.
- **Không có phân đoạn trải nghiệm AR** vì nhóm chưa có demo AR.
- Deep learning cho boss chơi nhịp là định hướng chưa triển khai. Footage giữ nhãn **CINEMATIC PROTOTYPE / AI PLANNED**.
- Giữ nguyên branch làm việc và các thay đổi game hiện có; không merge branch phuc, không di chuyển/xóa tài nguyên gốc chỉ để làm video.

> Bản Challenge Blender là phim minh họa được render trước. Nó không phải footage gameplay tương tác hoặc bằng chứng mô hình AI đã hoạt động.

## 2. Luật Challenge đã sửa

### 2.1 Điều kiện kích hoạt

Chỉ mở Finisher Clash khi **đồng thời** đủ các điều kiện:

1. Đang trong trận Challenge, boss còn sống.
2. HP boss **nhỏ hơn 50% HP tối đa**, dùng phép so sánh nghiêm ngặt `currentHP < maxHP × 0.5`.
3. Người chơi yêu cầu dùng **Ultimate**, đủ 5 Burst và có thể dùng chiêu.
4. Sát thương ult dự kiến **sau giảm trừ/phòng thủ/giáp** đủ kết liễu boss: `predictedEffectiveDamage >= currentHP`.
5. Chưa có một Finisher Clash đang xử lý.

HP thấp đơn lẻ không mở QTE. Skill thường không mở QTE. Ult không đủ kết liễu chạy theo xử lý sát thương bình thường.

### 2.2 Xử lý sát thương và kết quả

- Khi đủ điều kiện, trừ 5 Burst, giữ lại sát thương kết liễu ở trạng thái **pending**. Chưa trừ HP boss về 0.
- Chạy cutscene ult lao vào → khóa kiếm → chuỗi nhịp UP/DOWN.
- **Thắng nhịp:** chạy đòn kết liễu, HP boss = 0, chuyển Victory.
- **Thua nhịp:** hủy sát thương kết liễu đang giữ, boss hồi HP và đầy Armor, trở lại Battle. Không hoàn lại Burst trong bản thiết kế thử.
- Mỗi lần xử lý chỉ được áp dụng kết quả một lần; không cộng hồi HP lặp hoặc mở nhiều bảng nhịp chồng nhau.
- Những lần ult sau có thể mở QTE lại nếu tiếp tục đủ các điều kiện. Không có quy tắc “chỉ một QTE trong cả trận”.

### 2.3 Các giả định cần người dùng duyệt sau

| Nội dung | Giả định cho bản minh họa |
|---|---|
| “Hồi 10% HP” | Cộng **10% HP tối đa**, giới hạn ở max HP |
| Ví dụ nhánh thua | Boss 490/1.000 HP → 590/1.000 HP; Armor 0/250 → 250/250 |
| Mốc phân định thắng nhịp | Tạm dùng ít nhất 80% số nốt đúng; chưa phải cân bằng được chốt |
| Hoàn Burst khi thua | Không hoàn; có thể cấu hình lại khi tích hợp gameplay |
| Boss minh họa | Strike Rouge đối đầu Unicorn; không quyết định boss chính thức |
| Mốc dự đoán sát thương | Cần tái sử dụng cùng công thức combat thật khi tích hợp; không lấy raw Attack để so |

### 2.4 Sơ đồ trạng thái

```mermaid
stateDiagram-v2
    [*] --> Battle
    Battle --> UltimateRequest: Chọn Ultimate
    UltimateRequest --> NormalUltimate: Không đủ điều kiện Finisher Clash
    NormalUltimate --> Battle: Boss còn sống
    NormalUltimate --> Victory: Sát thương thường kết liễu
    UltimateRequest --> ClashIntro: Boss HP < 50% và ult đủ kết liễu
    ClashIntro --> RhythmClash: Va kiếm / mở timing
    RhythmClash --> FinishingCutscene: WIN
    FinishingCutscene --> Victory: HP boss = 0
    RhythmClash --> BossRecovery: LOSS
    BossRecovery --> Battle: +10% max HP / full Armor
    Victory --> [*]
```

## 3. Kịch bản tổng dự kiến 180 giây

| Thời gian | Nội dung | Cách thể hiện |
|---|---|---|
| 00:00–00:12 | Unicorn trong vũ trụ | Blender: ánh sáng đỏ, viền xanh, cận → toàn thân |
| 00:12–00:24 | Intro đề tài | Tên sản phẩm, nhóm, trường, GVHD |
| 00:24–00:36 | Ý tưởng | Game chiến thuật theo lượt, đội hình, giáp và Burst |
| 00:36–01:00 | Luồng sử dụng | Lobby → chọn Gundam → chỉ số → Story/Stage |
| 01:00–01:35 | Combat hiện có | Chọn mục tiêu, skill, phá giáp, Dodge/Parry, Ultimate |
| 01:35–02:05 | Challenge cinematic concept | Ult đủ kết liễu → khóa kiếm → nhịp lên/xuống → thắng; có thể chèn nhánh thua ngắn |
| 02:05–02:35 | Công nghệ | Dynamic Data Loading, animation/VFX; tách riêng phần dự kiến AI |
| 02:35–02:50 | Kết quả và hướng phát triển | Chức năng đã có; định hướng huấn luyện boss; chỉ dùng số liệu đo thật |
| 02:50–03:00 | Outro | Hero shot, cảm ơn, tên nhóm, QR khi có liên kết |

Tên nhóm, trường, GVHD, logo, liên hệ và QR chưa có nội dung chính thức. Chưa có bản dựng tổng 3 phút.

## 4. Nguồn tài nguyên và pipeline

### 4.1 Unicorn

- Model chuẩn: `Assets/Game/Features/Characters/Unicorn/Art/Unicorn_Base.fbx`.
- Intro đã xuất: `Media/SSRC/Footage/Unicorn_Space_Intro.mp4`, 12 giây / 360 frame / 1080p / 30 FPS.
- Scene nguồn: `SourceArt/Cinematics/SSRC/Unicorn_Space_Intro.blend`.
- Texture nguồn được đóng gói trong file Blender.
- Các file .blend Unicorn cũ ở SourceArt/Blender/Unicorn đang là Git LFS pointer; bản cinematic dùng canonical FBX có dữ liệu thật.

### 4.2 Map chuẩn từ branch phuc

| Thuộc tính | Giá trị |
|---|---|
| Repo | `https://github.com/RyezenKaito/AR_Transformer_Gundam.git` |
| Branch | `phuc` |
| Commit nguồn đã có trong clone | `e4bcae06d42f19d05ea8c7e237b297e723c9ea7a` |
| Clone hiện có | `Clone/MAP` |
| Scene tham chiếu | `Clone/MAP/Assets/Environments/OrbitalFrontier/Scenes/OrbitalFrontier_Battle.unity` |
| Prefab bố cục | `Clone/MAP/Assets/Environments/OrbitalFrontier/Prefabs/OrbitalFrontier_Battlefield.prefab` |
| Ảnh kiểm tra gốc | `Clone/MAP/Assets/Environments/OrbitalFrontier/Documentation/Review/Orbital_Gameplay.png` |
| Tài nguyên nền | NASA Earth Blue Marble, Purple skybox, tàu, xác tàu, thiên thạch từ map gốc |
| Kết quả chuyển | 729 node, 279 mesh, 25 vật liệu trong lượt import cuối |

Đã kiểm tra remote có branch phuc và bản clone hiện có đúng commit đó. Lệnh fetch bổ sung bị ngắt; việc dựng sử dụng bản clone đã tồn tại, không checkout hoặc merge vào branch game.

### 4.3 Chuyển map sang Blender

1. Đọc prefab và prefab lồng nhau từ YAML, giải GUID bằng .meta.
2. Giữ hierarchy, vị trí, rotation và scale; đổi hệ tọa độ Unity sang Blender.
3. Đọc mesh .asset trực tiếp từ vertex/index buffers; import FBX có sẵn.
4. FBX 6100 cũ được đọc vertex/polygon/UV bằng bộ parser của Blender vì importer chuẩn không nhận bản quá cũ.
5. Chuyển material/texture sang Blender nodes; dùng cùng nguồn skybox ở độ phân giải 2K.
6. Đặt Unicorn và Strike Rouge vào trung tâm, làm animation, IK, kiếm năng lượng và điện va chạm.
7. Ghép HUD PNG trong compositor Blender và render H.264.
8. Thêm âm thanh tổng hợp gốc bằng FFmpeg, giải mã lại video để kiểm tra.

Các shader Unity tùy biến không thể chạy nguyên trạng trong Blender. Khí quyển/cloud và vật liệu tàu được chuyển/chỉnh cho render; một số lớp khí quyển gây nhiễu đã tắt trong bản cinematic. Đây là cùng tài nguyên/bố cục map, với ánh sáng và shader được dàn dựng lại cho video.

### 4.4 Công cụ thực tế

| Công cụ | Vai trò |
|---|---|
| Blender 5.2 cài sẵn | Map, nhân vật, animation bake 30 FPS, camera, VFX, render |
| Python / PyYAML | Đọc bố cục prefab offline |
| Pillow | Vẽ HUD động Full HD trong suốt |
| FFmpeg qua imageio-ffmpeg | Ghép audio, ghép nhánh kết quả và kiểm tra video |
| Unity | Chỉ dùng cho các footage game có thật khác; không quay Challenge mới |
| CapCut hoặc DaVinci Resolve | Công cụ đề xuất cho bước dựng tổng cuối |

Các thư viện hỗ trợ tải vào `Temp/ssrc_pydeps`, không thay đổi Packages/manifest.json của Unity.

## 5. Dàn dựng Challenge Blender

### 5.1 Timeline nhánh thắng — 24 giây

| Thời gian | Hình ảnh / UI / âm thanh |
|---|---|
| 00:00–00:01,8 | Góc chiến trường, boss 490/1.000 HP, không thông báo ngưỡng máu |
| 00:01,8–00:03,1 | Cận Unicorn, Psycho-Frame sáng và title Full Burst |
| 00:03,1–00:04,6 | Lao vào, đưa kiếm tới vùng tiếp xúc |
| 00:04,6–00:05,3 | Khóa kiếm, flash, điện phân nhánh, tiếng kim loại |
| 00:05,25–00:06,5 | Vòng timing đầu xuất hiện ngay trên cảnh khóa kiếm |
| 00:06,5–00:15,8 | Chuỗi 16 nhịp UP/DOWN; ô active vàng, nốt kế tiếp cyan/tím, PERFECT và combo |
| 00:16–00:18 | Link Complete, tách kiếm, Unicorn bay lên tụ lực |
| 00:18–00:19,4 | Ultra Beam xuống mục tiêu, áp lực ánh sáng và nổ |
| 00:19,4–00:20,4 | Boss biến mất sau impact; Unicorn hạ về vị trí |
| 00:20,4–00:24 | Victory, HP boss về 0, giữ hình cho dựng chuyển |

### 5.2 Nhánh thua

- Dùng cùng đoạn mở đầu và nhịp trước 14,5 giây.
- Chèn lỗi timing/MISS ở các nhịp cuối, combo đứt.
- Khoảng giây 16,3 hiện Clash Lost trong giao diện kết quả gọn.
- Hai nhân vật tách về đội hình; boss có các vòng năng lượng cyan khôi phục.
- HP tăng từ 490 lên 590; Armor tăng từ 0 lên 250.
- Hiện Return to Battle, không chạy đòn kết liễu.
- Đây là bản kết quả thay thế để so sánh, không ghép cả hai kết quả liên tiếp như một trận thật.

### 5.3 HUD mới

- Bảng hẹp ở phần dưới, chừa phần giữa cho nhân vật và điểm chạm kiếm.
- Chuỗi mũi tên nằm ngang, ô đang căn nhịp có vòng thu thời gian.
- Nốt trước mờ, nốt tiếp theo rõ, màu phân biệt lên/xuống.
- Có combo, số nhịp và thanh tiến trình.
- UI chuyển từ Full Burst sang timing trực tiếp, không có bảng giải thích điều kiện HP.
- Nhãn cinematic prototype nhỏ ở góc trên; không ghi AI đã huấn luyện.
- Phần HUD là animation đã render, không nhận thao tác thật trong MP4.

## 6. Danh sách file và cách tiếp tục

Các đường dẫn dưới tính từ thư mục gốc `AR_Transformer_Gundam`.

| File | Công dụng |
|---|---|
| `Docs/Planning/SSRC_Product_Video_Plan.md` | Context và kế hoạch duy nhất |
| `SourceArt/Cinematics/SSRC/Export_Orbital_Source.py` | Đọc prefab branch phuc thành manifest |
| `SourceArt/Cinematics/SSRC/Orbital_Source_Manifest.json` | Hierarchy, transform, mesh/material references và commit nguồn |
| `SourceArt/Cinematics/SSRC/Import_Orbital_Blender.py` | Chuyển dữ liệu map gốc sang Blender |
| `SourceArt/Cinematics/SSRC/Build_Challenge_HUD.py` | Tạo PNG sequence HUD thắng/thua |
| `SourceArt/Cinematics/SSRC/ChallengeHUD/win` | 720 frame HUD nhánh thắng |
| `SourceArt/Cinematics/SSRC/ChallengeHUD/loss` | HUD 720 frame; render nhánh thay thế từ frame 436 |
| `SourceArt/Cinematics/SSRC/Build_Challenge_Blender.py` | Dựng và bake animation Challenge |
| `SourceArt/Cinematics/SSRC/Challenge_Orbital_Cinematic.blend` | Nguồn cinematic thắng |
| `SourceArt/Cinematics/SSRC/Prepare_Challenge_Loss.py` | Dựng kết quả thua từ bản thắng |
| `SourceArt/Cinematics/SSRC/Challenge_Orbital_Cinematic_LOSS.blend` | Nguồn kết quả thua |
| `SourceArt/Cinematics/SSRC/Render_Challenge_Blender.py` | Render MP4 không tiếng; thêm `-- --loss` để render nhánh thua |
| `SourceArt/Cinematics/SSRC/Finish_Challenge_Videos.py` | Ghép audio, nối phần mở đầu cho nhánh thua, xuất file cuối |
| `SourceArt/Cinematics/SSRC/Challenge_Rules.py` | Logic tham chiếu và kiểm tra quy tắc ngoại tuyến |
| `Media/SSRC/Raw` | Video render không tiếng và WAV tổng hợp |
| `Media/SSRC/Footage/Challenge_Orbital_WIN.mp4` | Video Challenge mới — kết quả thắng |
| `Media/SSRC/Footage/Challenge_Orbital_LOSS.mp4` | Video Challenge mới — kết quả thua |
| `Media/SSRC/Challenge_Blender_Validation.json` | Kiểm tra luật và các giả định |
| `Media/SSRC/Orbital_Blender_Import_Report.json` | Báo cáo chuyển map |
| `Media/SSRC/Blender_Render_Progress.json` | Tiến độ render hiện tại |
| `Media/SSRC/Footage/Challenge_*_Decoded_*.png` | Frame giải mã từ MP4 cuối để kiểm tra |

### Mở scene nguồn

Mở `Challenge_Orbital_Cinematic.blend` bằng Blender 5.2, chuyển sang camera và kéo timeline. HUD là image sequence; giữ thư mục `ChallengeHUD` ở cùng cấu trúc tương đối với file .blend. Các texture tĩnh được đóng gói; image sequence được lưu ngoài.

Bản nguồn .blend đã có các sửa hình ảnh từ lượt kiểm tra. Script Apply_Challenge_Polish.py đã lưu trong SourceArt để tái tạo trạng thái cuối; ưu tiên mở file .blend bàn giao khi chỉ cần chỉnh camera/animation.

### Quy trình render lại

1. Chạy `Challenge_Rules.py` để kiểm tra điều kiện/nhánh kết quả.
2. Nếu đổi HUD, chạy `Build_Challenge_HUD.py`.
3. Chỉnh scene Blender bàn giao rồi lưu.
4. Render bản thắng bằng `Render_Challenge_Blender.py`.
5. Chuẩn bị nguồn thua bằng `Prepare_Challenge_Loss.py`, rồi render với `-- --loss`.
6. **Render tuần tự từng bản.** Máy 16 GB RAM không đủ ổn định khi chạy hai phiên render cùng lúc với Unity.
7. Chạy `Finish_Challenge_Videos.py`, kiểm tra file cuối và các frame giải mã.
8. Cập nhật mục 8 bằng kết quả thực tế; không đánh dấu hoàn thành khi mới bắt đầu render.

## 7. Kiểm thử và giới hạn

### Kiểm tra logic ngoại tuyến đã đạt

- HP = 50% không mở Clash.
- Ult không đủ kết liễu không mở Clash.
- Skill thường không mở Clash.
- Burst < 5 từ chối yêu cầu ult.
- HP < 50% + ult đủ kết liễu giữ pending damage, chưa giết boss ngay.
- Không mở lặp khi đang xử lý Clash.
- WIN đưa HP boss về 0 và chuyển Victory.
- LOSS cộng 10% max HP, hồi full Armor, không hoàn Burst, trở lại Battle.
- Không được áp dụng cùng một kết quả hai lần.

Các kiểm tra này thuộc module Python tham chiếu phục vụ thiết kế phim. **Chưa tích hợp công thức dự đoán sát thương hoặc QTE này vào combat runtime của game.**

### Kiểm tra hình ảnh

- [x] Dùng Unicorn base hiện tại.
- [x] Lấy nguồn Orbital Frontier từ clone branch phuc.
- [x] Kiểm tra hierarchy và chuyển đủ 279 mesh.
- [x] Thấy được điểm giao kiếm, điện và HUD ở cùng frame.
- [x] Bỏ thông báo dưới 50% HP.
- [x] Xử lý lỗi compositor Blender 5.2 và preview nửa độ phân giải.
- [x] Chỉnh mảng trắng ở vật liệu tàu và lớp khí quyển nhiễu.
- [x] Hai MP4 kết quả hoàn tất, đủ frame, giải mã được và có audio.
- [ ] Người dùng duyệt nhịp animation và chất lượng cinematic.
- [ ] Dựng video SSRC tổng, lời dẫn, intro danh tính và outro chính thức.

### Bản Unity cũ

`Assets/Sandbox/Showcases/SSRC/Scenes/SSRC Challenge Preview.unity` và `Media/SSRC/Footage/Challenge_Rhythm_Prototype.mp4` là **bản nháp cũ không còn được chọn**. Giữ lại để không tự ý xóa file; không dùng footage đó thay cho bản Blender mới. Bộ skill, scene game và dữ liệu nhân vật không bị sửa cho lượt cinematic này.

## 8. Nhật ký hiện tại và bước tiếp theo

| Hạng mục | Trạng thái |
|---|---|
| Intro Unicorn ngoài Unity | Đã có MP4 12 giây / 1080p / 30 FPS |
| Xem video tham chiếu | Đã xem đoạn Baran 2:40–2:59 |
| Tìm map phuc | Đã xác định Orbital Frontier trong Clone/MAP |
| Chuyển map | Đã chuyển 729 node / 279 mesh, kiểm tra texture và vật liệu |
| Animation, kiếm, điện, camera | Đã bake 30 FPS và kiểm tra frame tĩnh |
| HUD nhịp mới | Đã tạo sequence và ghép bằng compositor Blender |
| Logic điều kiện/nhánh kết quả | Kiểm tra Python PASS; chưa tích hợp gameplay |
| Render thắng | Hoàn thành MP4 có âm thanh, 720 frame / 24 giây / 1080p / 30 FPS |
| Render thua | Hoàn thành MP4 có âm thanh, 720 frame / 24 giây / 1080p / 30 FPS |
| Ghép audio và kiểm tra MP4 | PASS: hai track video/audio, full-stream decode, xem frame thắng/thua |
| Footage Lobby/combat khác | Chưa quay bổ sung cho video tổng |
| Thông tin nhóm, trường, GVHD, QR | Chưa có nội dung chính thức |
| Video tổng 180 giây | Chưa dựng |

**Bước tiếp theo:** người dùng duyệt hai video Challenge Blender. Sau đó chỉnh theo timestamp phản hồi, quay Lobby/combat thật và dựng tổng SSRC theo mục 3.


### Bàn giao cuối lượt dựng Blender

- **Bản thắng:** `Media/SSRC/Footage/Challenge_Orbital_WIN.mp4` — 15.167.942 byte.
- **Bản thua:** `Media/SSRC/Footage/Challenge_Orbital_LOSS.mp4` — 14.906.878 byte.
- Mỗi bản đúng 24 giây, 720 frame, 1920×1080, 30 FPS; có track audio stereo.
- Đã giải mã trọn luồng cả hai MP4 bằng FFmpeg, không báo lỗi.
- Đã xem frame từ MP4 cuối: giao kiếm tại 6,5 giây; Victory/HP 0 ở 21,3 giây; nhánh thua có combo đứt và bảng hồi HP 590/1.000 cùng thanh Armor đầy ở 17,8 giây.
- Nhãn cinematic prototype được giữ dễ đọc cả trong đoạn letterbox.
- Đã sửa lỗi HUD kết quả thua do sequence bắt đầu ở frame 436. Pipeline render loss xuất hình 3D/VFX trước, rồi `Finish_Challenge_Videos.py` ghép chính xác PNG 0436–0720 bằng FFmpeg. File nguồn .blend dùng sequence đầy đủ từ 0001 để xem timeline trong Blender.
- Chạy `Verify_Challenge_Videos.py` sau bước ghép audio để kiểm tra metadata và giải mã.
- SourceArt chứa nguồn Blender, source map manifest, script bake, HUD và script render/kiểm tra. Không cần mở Unity để xem hoặc render lại phân đoạn này.
- Bản Unity Challenge cũ được giữ, nhưng không dùng trong video mới.
- Nhánh thua từng bị lỗi thiếu RAM khi render song song; hai bản bàn giao đã được xuất tuần tự và kiểm tra thành công.

Các video này là cinematic để duyệt và đưa vào clip sản phẩm. Hệ thống QTE tương tác, damage prediction trong combat thật và mô hình deep learning vẫn là phần phát triển sau.


## 9. Bản demo v3 có thuyết minh — 04/12/2026

Người dùng cung cấp C:/Users/KAITO/Downloads/SSRC_Demo_v3.mp4, dài 115,234 giây, và yêu cầu viết kịch bản, lồng tiếng nam tiếng Việt, bổ sung SFX cùng engsub.

Đã hoàn tất:
- Kịch bản Việt–Anh theo cảnh ở Docs/Planning/SSRC_Demo_v3_Narration_Script.md.
- Video Media/SSRC/Narration_v3/SSRC_Demo_v3_VI_Voice_SFX_ENGSUB.mp4.
- SRT/ASS tiếng Anh, track giọng và mix riêng ở Media/SSRC/Narration_v3.
- Đủ 19 đoạn giọng và 19 caption; 1080p/30 FPS, 3.457 frame; có giảm SFX/nền dưới lời.
- Đã giải mã trọn luồng, đo âm lượng, kiểm tra phụ đề từ frame MP4 cuối và giữ nguyên nguồn.
- Người dùng đã đồng ý gửi riêng lời dẫn tới Microsoft để tạo giọng nam. Không gửi video hoặc project.

Bản demo v3 là phiên bản hoàn chỉnh theo footage người dùng gửi. Kịch bản 180 giây ở trên vẫn là phương án mở rộng; không kéo giãn bản v3 chỉ để đạt mốc đó. Tiếp theo: người dùng xem/nghe và phản hồi theo timestamp.


## 10. Bản v4 — chỉnh tên hội nghị và câu chốt

Theo yêu cầu mới, đã bỏ tên SSRC khỏi hình ảnh, lời đọc và engsub; bỏ lời cảm ơn ở cả câu đọc cuối, phụ đề cuối và thẻ outro.

Bản mới nhất: Media/SSRC/Narration_v4/Transformer_Gundam_Demo_v4.mp4.
Kịch bản hiện hành: Docs/Planning/Transformer_Gundam_Demo_v4_Narration_Script.md.
Phụ đề hiện hành: Media/SSRC/Narration_v4/English_Subtitles.srt.

Giữ nguyên thời lượng, footage, SFX và nhạc nền của bản v3; bản v3 vẫn được lưu để đối chiếu.
