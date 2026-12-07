# PROMPT V3 — 30 ĐIỂM CHIẾN ĐẤU BẰNG GÓC CAMERA VÀ BIẾN THỂ VẬT THỂ

Trạng thái: đã triển khai bộ 30 preset trên sáu arena, chế độ thử nghiệm 1v1. Thông số thực tế sau hiệu chỉnh và ảnh Play Mode nằm tại `Assets/CampaignSystem/Documentation/ReviewBattleViews`; các số đề xuất bên dưới được giữ để đối chiếu thiết kế ban đầu. Yêu cầu V3 được ưu tiên hơn cơ chế tăng độ khó theo màn trong các prompt chiến dịch trước.

**Hiệu chỉnh theo yêu cầu mới nhất (ưu tiên hơn mọi thông số đề xuất bên dưới):** giữ nguyên toàn bộ góc camera gốc của từng scene, gồm homeYaw, homePitch, homeDistance, pivot, shoulder offset và FOV. Cả năm màn trong cùng môi trường dùng cùng góc sau lưng như ban đầu. Chỉ xoay hướng Gundam và bot bằng `formationYaw`; camera theo sau frame đội hình với nguyên thông số gốc. Môi trường giữ nguyên. Màn 01 giữ hướng đội hình gốc. Không dùng yaw tương đối 78° chung và không đổi độ cao/độ xa theo màn. Home/Retry giữ đúng hướng này, không xoay cộng dồn.

## 1. Mục tiêu và quyết định phạm vi

Bạn là Unity Gameplay Engineer, Camera Designer và Environment Artist. Hãy hoàn thiện các màn bên trong sáu khu vực của chiến dịch Gundam ở `D:/AR_Transformer_Gundam` theo cách tận dụng tối đa các chiến trường hiện có.

Mỗi khu vực giữ năm điểm nhiệm vụ. Bấm một điểm vào scene của môi trường đó, nhưng camera mở đầu khác nhau và có thể thay một ít vật thể trang trí. Chưa triển khai quái mạnh dần, boss, wave hoặc hệ thống đối thủ riêng theo cấp.

Chốt phạm vi phiên bản đầu:
- Sáu scene chiến trường hiện có, mỗi scene có năm biến thể trình bày, tổng 30 điểm chọn.
- Camera là khác biệt bắt buộc của mỗi điểm.
- Đổi vài vật thể chỉ là phần bổ sung khi asset phù hợp có sẵn và không ảnh hưởng gameplay.
- Giữ cùng vị trí giao chiến và đội hình robot trong từng môi trường; chưa cần chuyển cả sân đấu sang vị trí khác.
- Dùng trận thử nghiệm 1 đấu 1. Giữ tuning gốc của scene, không tăng máu/sát thương/số quái theo số màn.
- Giữ bản đồ ảnh ngang 16:9, các chấm, tuyến nhiệm vụ, chuyển zoom/mờ, lưu hoàn thành và mở khóa hiện có.

Giải thích kết quả đúng mức: đây là 30 biến thể góc nhìn/bối cảnh trên sáu arena, chưa phải 30 địa hình độc lập. Vì người chơi vẫn có thể xoay camera tự do nên sẽ nhận ra nhiều góc thuộc cùng một sân đấu; điều này phù hợp phạm vi hiện tại.

Không dựng lại sáu chiến trường, không sao chép 30 scene nặng, không dùng ảnh 2D làm nền giả trong trận, không tạo thêm mô hình/texture bằng AI cho công việc chỉ cần đổi camera và props có sẵn.

## 2. Luồng trải nghiệm

World Map 2D → ảnh khu vực → chọn điểm 01–05 → zoom/mờ vào điểm → tải scene tương ứng → áp dụng biến thể → hiện trận 1 đấu 1.

Mỗi màn cần có:
1. Một tên địa điểm hoặc góc nhìn, không ngụ ý độ khó hay boss.
2. Camera mặc định được thiết kế riêng.
3. Một địa danh chính trong hậu cảnh giúp nhận diện.
4. Nhóm props tùy chọn, ít và có mục đích.
5. Home/Retry trở về đúng góc mặc định của màn đó.

Trong trận vẫn cho người chơi orbit 360 độ và zoom như hiện có. Các preset chỉ là góc xuất phát và góc Home, không khóa cứng người chơi. Không reset camera mỗi lượt đánh hoặc mỗi lần chọn mục tiêu.

## 3. Hiện trạng kỹ thuật đã đối chiếu

### 3.1. Camera

`Assets/TurnBasedBattle/Scripts/Runtime/BattleOrbitCamera.cs` hiện có:
- homeYaw, homePitch, homeDistance.
- localPivot, shoulderOffset.
- arenaRoot làm hệ quy chiếu.
- ResetView(true) đặt góc ngay; ResetView() đưa về Home có smoothing.
- LateUpdate/ApplyPose tự điều khiển transform camera.
- ApplyPose hiện gán fieldOfView=48 mỗi lần cập nhật.
- freeOrbit và clipping riêng cho ngoài không gian.
- ExternallyDriven dành cho camera AR/external; không được giành quyền điều khiển khi cờ này bật.

Do đó không chỉ gán Camera.transform rồi coi là xong: góc đó sẽ bị ghi đè. Giai đoạn đầu giữ FOV 48; không cần thêm cấu hình FOV. Nếu muốn đổi FOV sau này phải bổ sung một field được chính ApplyPose sử dụng, không gán ở script khác mỗi frame.

### 3.2. Cấu hình hiện tại của sáu scene

Đọc từ scene YAML khi soạn tài liệu, chưa thay đổi:

| Môi trường | Home yaw | Home pitch | Home distance |
|---|---:|---:|---:|
| City Street | 90 | 14 | 8.2 |
| Warehouse | 72 | 16 | 8 |
| Desert | 85 | 8 | 9 |
| Sunken Harbor | 85 | 8 | 9 |
| Volcano | 85 | 4 | 9 |
| Orbital Frontier | 65 | 18 | 10 |

localPivot hiện là (0,1.85,0), shoulderOffset 0.55. Các khoảng cách là đơn vị cấu hình của rig, chịu scale của arenaRoot; không khẳng định luôn tương đương mét ngoài thế giới.

Các số preset ở phần sau là điểm khởi đầu thiết kế dựa trên baseline này. Cần xem ảnh render thực để căn theo địa danh; chưa phải tọa độ đã chụp và nghiệm thu.

### 3.3. Gameplay và campaign

`CampaignBattleBridge.Bind` hiện clone tuning, bật combo từ màn 2, tăng hệ số theo region và biến màn 5 thành chỉ huy/hộ vệ. `CampaignMission.EnemyCount`, Health và Damage hiện cũng tính theo level. Đây là cơ chế phải được vô hiệu hóa ở chế độ biến thể camera.

`TurnBattleManager.Start` gọi CampaignSession.Configure trước Restart. Restart hiện dùng campaignEnemyCount và campaignHealth để khởi tạo quái. Cấu hình camera cuối cùng cần được áp dụng khi các actor đã khởi tạo xong, không dựa vào việc sceneLoaded luôn diễn ra sau mọi Start.

`CampaignAtlasMap` đang dùng level để hiện màu, thông tin độ khó và nhãn chỉ huy. Khi đổi chế độ gameplay phải sửa phần chữ hiển thị tương ứng để không quảng cáo boss/độ khó chưa được triển khai.

## 4. Nguyên tắc camera

- Tất cả preset định nghĩa theo arenaRoot, không theo trục world tùy ý.
- Giữ robot người chơi, đối thủ và hướng giao chiến hiện tại.
- Chủ yếu thay yaw, pitch và distance; giữ localPivot và shoulderOffset ở baseline nếu không thật sự cần đổi.
- Tránh góc nhìn từ sau lưng đối thủ hoặc góc làm hai robot chồng thành một khối.
- Đổi yaw khoảng 20–45 độ và độ cao đủ rõ giữa các điểm, không chỉ đổi 2–3 độ rồi gọi là màn khác.
- Mỗi vùng có một góc tiêu chuẩn, hai góc chéo khác nhau, một góc thấp tương đối và một góc cao tổng quan.
- Góc thấp trên mặt đất vẫn phải qua cơ chế chống camera chui sàn. Không bật freeOrbit cho toàn bộ môi trường.
- Ngoài không gian giữ freeOrbit, khả năng nhìn lên/xuống, far clip ít nhất bằng cấu hình scene hiện tại. Không kéo near/far của vùng khác sang không gian.
- Giữ camera follow khi robot tiếp cận, bay lên hoặc dùng Ultimate. Preset không thay thế cơ chế action focus hiện có.
- Không tạo camera active mới cho mỗi màn; dùng camera battle đang được HUD/hiệu ứng tham chiếu.
- Nếu camera bị obstruction kéo sát khiến mất bố cục, điều chỉnh preset hoặc props; không tắt mọi collider của cả scene.
- Kiểm tra FixedBattleCamera có đang active không để tránh hai script đồng thời ép orthographic/perspective. Chỉ một hệ thống được sở hữu pose/lens của camera desktop.

## 5. Bộ preset cho thành phố

Scene: `Assets/Environments/StreetCity/Scenes/StreetCity_Battle.unity`.
Mục tiêu: đại lộ, các mặt tiền và độ sâu dãy nhà đổi vai trò trong khung hình. Không giả định đã có quảng trường mới hoặc một con phố khác nếu scene chưa có.

| ID giữ nguyên | Tên hiển thị đề xuất | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| city-01 | Đại lộ trung tâm | 90 / 14 / 8.2 | Góc chuẩn dễ nhìn cả hai robot, đường dẫn vào dãy nhà | 0–2 thùng hoặc barrier ở mép đường |
| city-02 | Dãy phố bên trái | 65 / 18 / 8.9 | Chéo trái để mặt tiền và chiều dài đường nổi rõ | 2–3 kiện hàng/thùng ở xa hành lang đánh |
| city-03 | Góc phố mở rộng | 115 / 22 / 9.2 | Chéo phía đối diện, hậu cảnh đổi sang dãy nhà còn lại | Đổi vị trí một nhóm đổ nát nhỏ, 2–4 chi tiết |
| city-04 | Tầm nhìn sát đại lộ | 50 / 12 / 8.6 | Thấp hơn, giữ khoảng trống trước robot, nhà tạo chiều sâu | 1 barrier và 1–2 vật thể thấp ở ngoài rìa |
| city-05 | Toàn cảnh đô thị | 100 / 30 / 9.7 | Cao hơn để thấy bố cục mặt đường và các khối nhà | Thêm 2–3 mảnh vụn nhỏ; không dựng tòa nhà mới |

Nếu xoay sang một phía lộ mặt sau GLB thiếu geometry hoặc khoảng trống ngoài mô hình, giảm yaw hoặc chọn một hướng khác. Không bù bằng cách phóng đại một tấm ảnh mặt tiền sát camera.

## 6. Bộ preset cho Warehouse / Sector 09

Scene: `Assets/Environments/Warehouse/Scenes/Warehouse_Battle.unity`.
Mục tiêu: dùng nhà kho, container, thiết bị và kết cấu có thật làm các hậu cảnh khác nhau.

| ID | Tên hiển thị | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| warehouse-01 | Sân kho chính | 72 / 16 / 8 | Góc chuẩn, robot đọc rõ, thấy cấu trúc kho | Giữ props gốc |
| warehouse-02 | Hướng bãi hàng | 47 / 19 / 8.8 | Chéo về cụm hàng/container hiện có | 2–3 crate/container nhỏ ở trung cảnh |
| warehouse-03 | Hướng thiết bị kho | 97 / 25 / 9.2 | Cao hơn để thấy thiết bị và sân bên cạnh | 2 thùng phuy và 1 pallet nếu có asset |
| warehouse-04 | Góc nhà xưởng | 35 / 12 / 8.4 | Góc thấp tương đối, kết cấu nhà kho ở hậu cảnh | 1 cụm máy hoặc tủ điện đặt phía ngoài |
| warehouse-05 | Toàn cảnh Sector 09 | 85 / 31 / 9.6 | Góc cao bao quát, không bị mái/giàn che robot | Bật nhóm hàng xếp gọn ở xa, 3–5 props |

Không mở thêm nguyên scene demo của package vào runtime; chỉ dùng prefab thật cần thiết. Nếu góc cao bị mái che, chỉnh yaw/pitch hoặc ẩn riêng một module mái bằng biến thể có kiểm soát; không xóa cả mái và không làm trần biến mất trong các màn khác.

## 7. Bộ preset cho sa mạc

Scene: `Assets/Environments/Desert/Scenes/Desert_Battle.unity`.
Mục tiêu: thay đổi hướng nhìn tới nhà bỏ hoang, vách đá, tháp canh và cụm cây hiện có.

| ID | Tên hiển thị | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| desert-01 | Đường cát tiền đồn | 85 / 8 / 9 | Hướng chuẩn, nhìn thấy đường và khu định cư | Giữ gốc |
| desert-02 | Hướng làng bỏ hoang | 60 / 14 / 9.7 | Chéo về mặt nhà, tránh hậu cảnh trống | 2 thùng, 2 bụi cỏ vàng cạnh chân nhà |
| desert-03 | Hướng hẻm núi | 110 / 20 / 10.1 | Vách đá và lớp trầm tích hiện rõ hơn | 2–3 đá nhỏ, 2 bụi khô ở rìa |
| desert-04 | Hướng tháp canh | 45 / 10 / 9.5 | Tháp/cột hiện có tạo điểm nhận diện phía xa | 1 nhóm thùng phuy và 1–2 xương rồng |
| desert-05 | Toàn cảnh tiền đồn | 95 / 28 / 10.6 | Nhìn xuống vùng đánh, thấy quan hệ nhà–đường–núi | 3–5 bụi cỏ vàng, một cụm đá thấp |

Không đổi vật liệu núi, không dựng lại vòm đá, không thêm rừng xanh. Các cỏ/xương rồng thêm vào không được che chân robot hoặc cắt qua camera orbit.

## 8. Bộ preset cho cảng chìm

Scene: `Assets/Environments/SunkenHarbor/Scenes/SunkenHarbor_Battle.unity`.
Mục tiêu: cùng arena dưới nước, đổi hậu cảnh giữa container, phế tích cảng và cần cẩu nếu những chi tiết đó hiện có trong scene.

| ID | Tên hiển thị | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| harbor-01 | Lối vào cảng chìm | 85 / 8 / 9 | Góc chuẩn dưới nước, robot không chìm vào fog | Giữ gốc |
| harbor-02 | Hướng bãi hàng chìm | 60 / 13 / 9.9 | Nhìn chéo về cụm container/phế tích | 2 kiện hàng chìm ở rìa |
| harbor-03 | Hướng cần cẩu | 110 / 19 / 10.4 | Nhìn cao hơn để đọc kết cấu cảng | 2–3 đá và một đoạn ống nếu có |
| harbor-04 | Hướng phế tích sâu | 45 / 9 / 9.5 | Góc chéo thấp, khung kiến trúc tạo chiều sâu | 3–5 cụm rong thấp, mật độ vừa phải |
| harbor-05 | Toàn cảnh đáy cảng | 95 / 25 / 10.8 | Cao vừa đủ thấy mặt đáy và vùng giao chiến | Một cụm container nhỏ hoặc phế liệu phía xa |

Giữ camera luôn trong trạng thái underwater hợp lệ; không đẩy lens ra trên mặt nước chỉ để có góc rộng. Không tăng fog/độ tối để giả lập màn khó. Không đổi renderer hoặc material nước toàn project. Nếu góc dự kiến bị fog che mất toàn bộ robot, giảm distance và tìm góc rõ hơn.

## 9. Bộ preset cho núi lửa

Scene: `Assets/Environments/Volcano/Scenes/Volcano_Battle.unity`.
Mục tiêu: núi chính, dòng lava gần sân, vách basalt và đường chân trời đổi vai trò; giữ mặt sân hiện có.

| ID | Tên hiển thị | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| volcano-01 | Sân đá basalt | 85 / 4 / 9 | Góc chuẩn thấp, robot có silhouette trước hậu cảnh lava | Giữ gốc |
| volcano-02 | Hướng dòng dung nham | 60 / 10 / 9.9 | Đổi hướng nhìn để lava nằm lệch một bên | 2–3 đá basalt nhỏ ở mép ngoài |
| volcano-03 | Hướng sườn núi | 110 / 17 / 10.4 | Nhìn chéo cao hơn, thấy quan hệ sân–sườn núi | Một cụm đá đen 3–4 mảnh |
| volcano-04 | Hướng khe lửa | 45 / 7 / 9.5 | Lava làm dải dẫn mắt phía sau, không sáng ngay sau mặt robot | Dịch một cụm đá trang trí để mở đường nhìn |
| volcano-05 | Toàn cảnh lòng chảo | 95 / 26 / 10.8 | Góc cao thấy sân, lava quanh sân và núi xa | Bật một nhóm đá rìa hoặc một làn hơi nhẹ có sẵn |

Lava vẫn chỉ là cảnh quan nếu chưa có gameplay hazard. Không thêm sát thương lava, bão tro, sàn nứt hoặc buộc Gundam đổi vị trí. Không tăng bloom/khói làm mất robot. Khói và lava chuyển động hiện có tiếp tục hoạt động.

## 10. Bộ preset cho ngoài không gian

Scene: `Assets/Environments/OrbitalFrontier/Scenes/OrbitalFrontier_Battle.unity`.
Mục tiêu: cùng vùng giao chiến tự do, đổi bố cục Trái Đất, tàu lớn, mảnh vỡ và một phần tinh vân. Không đưa robot lên sàn trạm.

| ID | Tên hiển thị | Yaw / pitch / distance | Ý đồ khung hình | Props tùy chọn |
|---|---|---|---|---|
| orbital-01 | Quỹ đạo Trái Đất | 65 / 18 / 10 | Giữ góc mặc định đã có, Earth là mốc chính | Giữ gốc |
| orbital-02 | Hướng đoàn tàu | 40 / 22 / 11 | Chéo để tàu hộ tống có chiều sâu | Đổi vị trí một tốp 1–2 tàu nhỏ ở xa |
| orbital-03 | Hướng vùng mảnh vỡ | 90 / 24 / 11.5 | Mảnh vỡ nằm ở cạnh khung, trung tâm vẫn trống | Bật nhóm 3–5 mảnh vỡ đã có |
| orbital-04 | Hướng thiên thạch | 20 / 12 / 10.5 | Góc khác với Earth/nebula và vài asteroid bên rìa | Đổi 2–3 asteroid tĩnh ngoài vùng đánh |
| orbital-05 | Toàn cảnh hạm đội | 75 / 32 / 12 | Cao hơn, thấy hạm đội ở một bên và chiều sâu không gian | Một cụm xác tàu hoặc hộ tống xa; không đổi tàu thành boss |

Giữ tàu lớn ở phía phải và khoảng cách đã được người dùng chỉnh. Trước tiên đổi camera; chỉ dịch tàu chính nếu không thể đạt bố cục tốt bằng preset và có lý do rõ. Không phục hồi vệ tinh hình khối đã bị yêu cầu bỏ. Giữ Earth xoay, meteor đỏ–cam–vàng và khoảng trống quanh hai phe. Không xoay toàn skybox liên tục để tạo cảm giác màn khác; mỗi preset phải có bố cục ổn định.

## 11. Quy tắc thay vật thể

Các props trong bảng là tùy chọn sau khi camera đạt yêu cầu. Nếu không có prefab đúng loại, có thể bỏ phần props và bàn giao camera hoàn chỉnh; báo rõ, không tự dựng vật thể thô lạc phong cách.

Mỗi biến thể chỉ cần khoảng 0–8 vật thể, không bắt buộc thêm đủ số. Ưu tiên asset đang có trong scene hoặc project. Tránh thêm ồ ạt khiến mất dấu mục tiêu chính.

Cách tổ chức gợi ý dưới root môi trường:
- StageVariantProps/Common.
- StageVariantProps/View01 … View05.

Common luôn bật. Khi vào một màn, chỉ bật group của màn đó và tắt các group biến thể khác. Nếu cần dịch/ẩn props sẵn có, dùng stable ID và bản ghi transform/active gốc; không dùng tên chuỗi dễ trùng như “Cube (1)”.

Props trang trí mới nên không có gameplay collider. Không đụng collider sàn, không làm vật thể cản đường tiếp cận/đường về đội hình, không che thanh HP hoặc HUD, không đè lên vị trí đứng của hai phe. Với props đứng ở tiền cảnh, kiểm tra toàn bộ orbit và animation, không chỉ ảnh chụp tĩnh.

Không sửa shared material, mesh hoặc prefab gốc để đổi riêng một màn. Dùng prefab instance/variant hoặc MaterialPropertyBlock khi phù hợp. Khi đổi màn hoặc reload phải trở về baseline trước rồi áp dụng một lần, không cộng dồn offset/scale/số lượng.

## 12. Chế độ quái cố định cho giai đoạn này

Tạo một lựa chọn cấu hình rõ, ví dụ CampaignCombatMode.PresentationPreview. Khi bật:
- enemyCount = 1 ở cả 30 nhiệm vụ.
- Hệ số HP và damage bổ sung đều 1; không nhân CampaignRegion.difficulty.
- Dùng tuning gốc của scene cho HP, sát thương, combo, cửa sổ né và kỹ năng. Không ép mọi vùng có cùng HP nếu các scene đã có baseline khác nhau; chỉ không tăng theo số màn.
- Không bật enemyCombos dựa vào level >= 2.
- Không đổi actorName thành chỉ huy/hộ vệ ở level 5.
- Giữ các slot địch còn lại để sau này mở rộng, nhưng chúng không active trong chế độ này.
- Retry, Home, Next và vào lại màn không làm thay số địch hoặc tăng chỉ số.

Không cần xóa hẳn công thức độ khó cũ nếu có thể đặt sau flag, nhưng flag mặc định của chiến dịch này phải là chế độ trình bày. Không để UI ghi 1 quái trong khi trận thực tế có 3 quái do EnemyCount cũ vẫn được dùng.

Luồng tự do từ EnvironmentHub giữ chức năng hiện có. Không chỉnh các tuning asset toàn project chỉ để đồng nhất quái trong campaign.

## 13. Dữ liệu biến thể và tích hợp

Đề xuất BattleViewDefinition chứa:
- viewId ổn định, ví dụ city-view-01.
- regionId/environmentId.
- homeYaw, homePitch, homeDistance.
- localPivot/shoulderOffset override tùy chọn; không bắt buộc dùng.
- propVariantId hoặc tham chiếu tới group biến thể.
- landmarkHint và ghi chú căn camera chỉ dùng trong Editor/tài liệu.

CampaignMission bổ sung battleViewId/reference; không dùng level để suy ra camera mỗi frame. Giữ missionId hiện có cho save. Tách rõ mapUV của bản đồ ảnh với camera preset của scene 3D; hai loại dữ liệu phục vụ hai không gian khác nhau.

Đề xuất CampaignBattlePresentation chịu trách nhiệm:
1. Xác nhận session và scene/environment đúng.
2. Lưu baseline props/camera khi cần phục hồi trong cùng scene.
3. Khởi tạo trận bằng tuning/roster chế độ preview.
4. Khi actor đã Initialize/Restart xong, reset biến thể cũ, áp dụng props hiện tại.
5. Gán homeYaw/homePitch/homeDistance vào BattleOrbitCamera.
6. Gọi ResetView(true) khi còn lớp che chuyển cảnh.
7. Báo presentation ready rồi mới fade vào trận.

Không dựa vào chờ cố định hai frame hoặc sceneLoaded callback như một bảo đảm lifecycle. Có thể bổ sung hook BattleInitialized/BattleRestarted trong manager để áp dụng camera đúng lúc. Tránh subscription trùng sau Retry hoặc reload; unsubscribe theo vòng đời.

Khi Retry: giữ missionId/viewId, roster 1v1, áp lại baseline + props group, đưa camera về Home của màn. Khi người chơi nhấn Home: về preset hiện tại chứ không về mặc định gốc của scene. Khi freeplay hoặc bỏ session: không để góc/props stage trước rò sang.

Nếu ExternallyDriven bật, không sửa transform/FOV hoặc tắt camera AR. Camera preset chỉ áp dụng cho desktop orbit; định nghĩa hành vi phục hồi desktop rõ nếu sau này chuyển từ AR về desktop.

Không bật FixedBattleCamera song song với BattleOrbitCamera. Không tạo thêm AudioListener, EventSystem hoặc camera thứ hai để thực hiện một preset.

## 14. Nội dung UI và tiến trình

Giữ bảy ảnh ngang đã tạo, sáu chấm khu vực và tuyến 01–05. Không tạo lại tranh chỉ để đổi góc camera trong trận.

Đổi cách gọi trên UI:
- “Độ khó cấp N” → “Điểm chiến đấu N” hoặc “Góc nhìn N”.
- “Chỉ huy và hai hộ vệ” → “Trận thử nghiệm 1 đấu 1”.
- Bỏ nhãn CHỈ HUY/BOSS trên node 05 trong chế độ preview.
- Tên hiển thị dùng các tên trong bảng hoặc tên địa danh đã xác nhận có thật.
- Màu node có thể giữ để biểu diễn thứ tự/tuyến đi, nhưng không kèm lời hứa độ khó tăng; có thể dùng một màu nền đồng nhất và phân biệt khóa/hoàn thành bằng icon.

Giữ mở khóa và hoàn thành tuần tự theo hệ thống đang có. Không tự mở toàn bộ màn trong save thật để phục vụ demo. Dùng save sandbox hoặc công cụ Editor riêng cho test tất cả preset.

Màn 05 là điểm cuối của khu vực, chưa phải boss. Thắng vẫn mở khu vực tiếp theo theo quy tắc cũ. Không rename missionId dù đổi tên hiển thị. Giữ trạng thái đã hoàn thành của save trước.

## 15. Thứ tự triển khai

1. Đọc scene/camera/flow hiện tại, backup dữ liệu campaign và scene trước khi chỉnh.
2. Tạo chế độ preview 1v1, nối cùng một nguồn dữ liệu cho roster runtime và thông tin UI.
3. Làm mẫu năm camera cho Volcano vì nền núi/lava dễ nhận diện; chụp ảnh so sánh theo cùng tỷ lệ 16:9.
4. Chốt lifecycle ApplyPreset sau khi trận đã khởi tạo và trước khi fade-in; thử Home, Retry, orbit, Ultimate.
5. Nhân mẫu dữ liệu sang năm môi trường còn lại, căn từng góc trong scene thật.
6. Chỉ sau khi đủ 30 preset rõ ràng mới thêm props nhẹ nơi thật sự có lợi.
7. Kiểm tra tiến trình, chuyển điểm, chuyển vùng và freeplay; cập nhật tài liệu và ảnh review.

Không dùng thời gian dựng nhiều props để bỏ dở các camera. Nếu một địa danh không có trong scene hoặc không thể nhìn thấy an toàn, đổi tên/ý đồ của preset theo thực tế, không tự mở rộng sân đấu ra ngoài phạm vi.

## 16. Kiểm tra và tiêu chí nghiệm thu

Kiểm tra dữ liệu:
- Có 30 mission ID cũ và 30 liên kết preset hợp lệ, không trùng hoặc thiếu.
- Camera của từng vùng có ít nhất ba góc khác nhau rõ về silhouette hậu cảnh; đủ năm góc dùng được.
- Mọi preset giữ giá trị hợp lệ trong giới hạn distance/pitch của scene.
- 30 nhiệm vụ đều resolve roster 1v1 và không có multiplier theo cấp trong chế độ preview.
- Save cũ giữ nguyên completion và mở khóa; việc thêm viewId không làm mất tiến trình.

Kiểm tra thực tế trong Play Mode:
- Chọn đủ năm điểm mỗi vùng, thấy đúng góc camera ngay khi lớp che biến mất.
- Không nháy góc mặc định cũ rồi mới nhảy sang góc mới.
- Home, Retry và vào lại giữ đúng góc mặc định riêng của màn.
- Người chơi vẫn xoay 360 độ/zoom; không bị preset giành lại điều khiển mỗi frame.
- Hai robot không bị che, cắt đầu/chân hoặc chồng nhau khó đọc; thanh HP, action UI và mục tiêu vẫn đúng.
- Chạy Attack, Skill, Guard, Ultimate để kiểm tra camera follow và đường bay/đường về không lỗi.
- Props không cản robot, không cắt qua camera, không rò từ group màn khác.
- Không có shader hồng, thiếu material, camera chui sàn, underwater mất hiệu ứng hoặc clipping hành tinh.
- Đổi màn liên tục, Retry nhiều lần và vào freeplay không cộng dồn HP/damage/offset/props.
- Màn 05 vẫn 1 địch như màn 01; UI không ghi boss hoặc độ khó tăng.
- Không tạo thêm camera/listener/EventSystem.

Chơi thử chức năng trên cả sáu scene; chụp 30 ảnh review, cùng độ phân giải và HUD, mỗi ảnh ghi missionId/preset trong tên file thay vì in chữ kỹ thuật vào game. Có một contact sheet nếu có công cụ phù hợp, hoặc bảng liên kết tới 30 ảnh; không bắt buộc tạo montage để hoàn thành.

Không giữ nguyên các assertion cũ “màn 5 phải có 3 quái/chỉ huy mạnh hơn” rồi báo lỗi mới. Cập nhật chúng theo yêu cầu preview 1v1; vẫn giữ kiểm tra victory/defeat/save/navigation có giá trị.

## 17. Định nghĩa hoàn thành

Người chơi có thể chọn bất kỳ điểm đã mở trong mỗi khu vực và vào cùng chiến trường với một góc mặc định khác, hậu cảnh được chọn có chủ đích và vài props tùy chọn. Cả 30 điểm hoạt động, quái không tăng theo cấp, Home/Retry đúng preset, orbit và kỹ năng không bị hỏng, bản đồ ảnh ngang và tiến trình vẫn giữ nguyên. Bàn giao phải phân biệt rõ số preset đã căn/kiểm chứng với những đề xuất chưa thực hiện.
