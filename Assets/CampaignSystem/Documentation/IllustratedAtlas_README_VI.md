# Bản đồ chiến dịch ảnh 2D

**Bản máy tính:** dùng bộ ảnh ngang 16:9 trong `Art2D/Landscape`, ảnh phủ toàn khung bản đồ ở Full HD, thanh điều hướng gọn ở trên/dưới và bảng thông tin nổi có thể đóng bằng ×. Các ảnh dọc gốc vẫn được giữ để đối chiếu. Menu **Tools / Campaign / Apply Desktop Landscape Artwork** cập nhật ảnh và tọa độ marker mà không tạo lại nhiệm vụ hoặc xóa save. Prompt tạo ảnh ngang: `LandscapeImagePrompts.json`; ảnh kiểm tra và kết quả kiểm thử: `ReviewLandscape`.

Scene mở: `Assets/CampaignSystem/Scenes/CampaignWorldMap.unity`, nhấn Play. Hoặc từ EnvironmentHub chọn **BẢN ĐỒ CHIẾN DỊCH**.

## Cách dùng

- Ảnh thế giới giữ nguyên ảnh người dùng cung cấp. Sáu chấm xanh chọn khu vực; chấm có mũi tên trên biển là lối tới quỹ đạo.
- Bấm chấm để mở tranh riêng của khu vực. Có thể xem khu vực chưa mở nhưng chưa chơi được các màn khóa.
- Bấm màn 01–05 đã mở để zoom/mờ và vào chiến trường. Các điểm thử nghiệm có cùng màu xanh nhạt, dấu khóa/dấu hoàn thành riêng; chưa phân độ khó.
- Cuộn chuột để zoom quanh con trỏ; kéo ảnh để pan; Home hoặc **XEM TOÀN ẢNH** để fit. **VỀ THẾ GIỚI** khôi phục góc xem thế giới trong phiên.
- Sau trận, **VỀ BẢN ĐỒ** về đúng ảnh khu vực vừa chơi. Thắng mở màn tiếp, Retry giữ cấu hình màn. **MÔI TRƯỜNG TỰ DO** về hub cũ.

## Tài sản ảnh

`Assets/CampaignSystem/Art2D/WorldMap_Original.png` là bản sao nguyên vẹn của ảnh tham chiếu. Sáu file `Region_*.png` là bộ tranh dọc ban đầu. Bộ đang dùng nằm trong `Art2D/Landscape`: bảy tranh được vẽ lại theo bố cục ngang từ các ảnh đó, không ép giãn tranh dọc. Tất cả được tạo bằng công cụ image_gen tích hợp và lưu trong project; không sinh ảnh qua mạng lúc chơi. Kích thước thật có thể xem trong Inspector.

Prompt thực tế đã dùng: `ImageGenerationPrompts.json`. Bản đặc tả: `Prompts/Campaign_2D_Illustrated_Map_MASTER_VI.md`. Ảnh gốc và ảnh mới không chứa node hoặc số màn baked-in; các lớp tương tác do uGUI dựng.

## Mã và dữ liệu

- `CampaignAtlasMap`: Canvas ảnh, hai cấp World/Region, input, marker và chuyển ảnh.
- `CampaignAtlasGraphics`: nét chấm UV, input kéo/scroll và pulse marker.
- `CampaignTransitionOverlay`: overlay Canvas trên cùng để che/blur khi load trận.
- `CampaignDefinition`: worldArtwork, region.artwork/worldUV/routeUV, mission.mapUV; giữ nguyên ID.
- `CampaignAtlasInstaller`: import ảnh và dựng scene rỗng chứa controller 2D. Menu **Tools / Campaign / Install Illustrated 2D Atlas** sẽ ghi lại scene bản đồ; không dùng để sửa scene battle.
- `CampaignProgress`: schema 1 vẫn đọc save cũ; bổ sung regionView và lastRegionId, không reset completedMissionIds.

Backup trước chuyển đổi nằm trong `Backups/Campaign2D_Before_20261103`. Mã diorama cũ vẫn còn để đối chiếu, nhưng scene mới không chứa và không gọi builder đó. Sáu scene chiến đấu và các môi trường khác không bị xóa.

## Giới hạn nội dung

Bản này có 30 điểm chiến đấu trên sáu arena hiện có, mỗi khu vực có năm hướng giao chiến khác nhau với cùng góc camera gốc sau lưng Gundam. Mọi điểm đang dùng trận thử nghiệm **1 đấu 1**, máu/sát thương và combo theo tuning gốc của scene; không có tăng sức mạnh hay boss theo số màn. Các tranh vùng là giao diện chọn màn. Bản đồ không gian là ảnh minh họa tĩnh; Trái Đất xoay và camera tự do vẫn nằm ở chiến trường 3D.

## Góc nhìn và vật thể theo màn

- Dữ liệu `Resources/CampaignDefinition.asset` → missions → battleView: formationYaw xoay hướng đội hình. **Giữ nguyên yaw/pitch/distance camera gốc của từng scene** cho cả năm màn: City (90,14,8.2), Warehouse (72,16,8), Desert (85,8,9), Harbor (85,8,9), Volcano (85,4,9), Orbital (65,18,10). Khác biệt giữa các màn chỉ là hướng Gundam và bot trong môi trường; camera theo sau đội hình với nguyên góc gốc, không thêm góc chéo/cao/xa. Màn 01 giữ hướng đội hình gốc.
- `CampaignBattlePresentation` áp dụng preset sau khi actor khởi tạo và sau mỗi Retry. **Home** trở về preset của điểm đang chơi; vẫn xoay 360° và zoom tự do. Chọn hành động không ghi đè góc người chơi. Camera AR/external giữ quyền điều khiển riêng.
- Đội hình được gom vào một transform dùng chung trước khi actor lưu vị trí đứng, xoay quanh trung điểm hai robot. Môi trường không xoay. Di chuyển áp sát, né và trở về dùng cùng hệ tọa độ; Retry không xoay cộng dồn.
- Warehouse thêm 1–2 thùng hàng, Desert thêm 1–2 thùng phuy, Harbor thêm 1–2 thùng phuy chìm, Orbital thêm 1–2 thiên thạch tĩnh ở các màn 02–05. Nguồn cụ thể xem `ReviewBattleViews/InstalledViews.txt`. City và Volcano chỉ đổi hướng đội hình, không thêm props.
- Vật thể thêm chỉ chia sẻ mesh/material gốc, không nhân collider, script, particle, ánh sáng hoặc vật thể gameplay. Không sửa sáu scene nguồn; nhóm vật thể biến thể bị hủy khi rời scene.
- `CampaignCombatMode.PresentationPreview` giữ 1v1 và hệ số 1. Chế độ `Progressive` vẫn được lưu trong mã cho giai đoạn sau, hiện không bật cho 30 điểm.
- Menu **Tools / Campaign / Install 30 Camera Views · 1v1 Preview** ghi lại bộ preset mặc định đã hiệu chỉnh. Để tự chỉnh Inspector, không chạy lại menu này sau khi chỉnh. ID nhiệm vụ, điều kiện mở khóa và save cũ được giữ.
- Đặc tả: `Prompts/Campaign_Battle_Camera_Variants_MASTER_VI.md`. Backup trước thay đổi: `Backups/CampaignViews_Before_20261103`.

## Kiểm tra

`AtlasValidation.txt`: ánh xạ và tài sản ảnh. `DataVerification.txt`: 246 kiểm tra ID, mở khóa và save. `ReviewBattleViews/PlayVerification.txt`: 975 kiểm tra trên 30 màn, gồm góc camera gốc sau lưng, hướng đội hình, 1v1, Home, xoay/zoom, Retry ba lần, đòn đánh/kỹ năng/phòng thủ/Ultimate trên sáu vùng; có 30 ảnh Full HD tương ứng. `PlayVerification.txt`: 120 kiểm tra thắng/thua, save, Retry và trở về map qua sáu scene. `ReviewLandscape/AtlasPlayVerification.txt` kiểm tra click UI và luồng Volcano Region → battle → kết quả → region. Mọi test dùng save sandbox tại Temp/CampaignVerification, không mở khóa toàn bộ save chơi của người dùng.
