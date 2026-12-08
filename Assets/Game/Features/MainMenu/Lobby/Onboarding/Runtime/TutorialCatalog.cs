namespace GundamLobby
{
    public readonly struct TutorialIntel
    {
        public readonly string Badge;
        public readonly string Title;
        public readonly string Description;
        public readonly string EnemyIntel;
        public readonly string ActionHint;

        public TutorialIntel(string badge, string title, string description, string enemyIntel, string actionHint)
        {
            Badge = badge;
            Title = title;
            Description = description;
            EnemyIntel = enemyIntel;
            ActionHint = actionHint;
        }
    }

    /// <summary>
    /// Complete Vietnamese encyclopedia of Lobby buttons, 6 Hologram Battle Maps, enemy/Boss intel, and 4 Battle Modes.
    /// </summary>
    public static class TutorialCatalog
    {
        public static readonly TutorialIntel[] MapIntels =
        {
            new TutorialIntel(
                "BẢN ĐỒ 01 / 06  ·  HỒ SƠ KHU VỰC",
                "01 · ĐẠI LỘ THÀNH PHỐ (KHU ĐÔ THỊ 18M)",
                "Đại lộ đô thị giữa các tòa nhà chọc trời — khu vực khởi đầu lý tưởng để làm quen nhịp tấn công, tích thanh BURST và tập phản xạ Đỡ đòn [Q] / Né đòn [E].",
                "Địch tại đây: Đội hình 1-2x RX-78-2 tầm xa & cận chiến (AI Cấp 1-5), tầng 5 có Chỉ huy Khu vực cùng đơn vị hộ tống.",
                "Nhấn chọn bản đồ khác để xem hồ sơ, hoặc nhấn nút xuất kích để vào trận!"
            ),
            new TutorialIntel(
                "BẢN ĐỒ 02 / 06  ·  HỒ SƠ KHU VỰC",
                "02 · NHÀ KHO KHU 09 (CƠ SỞ CÔNG NGHIỆP)",
                "Nhà kho Sci-Fi 18m bên dưới hệ thống cầu sắt công nghiệp — tầm nhìn hẹp, thích hợp luyện kỹ năng phá giáp.",
                "Địch tại đây: 1-3x RX-78-2 cận chiến áp sát (AI Cấp 6-10), tốc độ tấn công nhanh hơn và có Boss Chỉ huy ở màn 5.",
                "Chú ý căn thời điểm Đỡ đòn [Q] khi địch lao tới chém cận chiến!"
            ),
            new TutorialIntel(
                "BẢN ĐỒ 03 / 06  ·  HỒ SƠ KHU VỰC",
                "03 · TIỀN ĐỒN SA MẠC (HẺM NÚI ĐỎ)",
                "Tiền đồn giữa sa mạc gió cát & vách đá đỏ — bắt đầu xuất hiện đội hình phối hợp hỗn hợp cả tầm xa lẫn cận chiến.",
                "Địch tại đây: 2-3x Đội hỗn hợp RX-78-2 (AI Cấp 11-15), giáp dày hơn và biết phòng thủ giảm sát thương.",
                "Dùng kỹ năng [2] / [3] để phá giáp trước khi tung đòn mạnh!"
            ),
            new TutorialIntel(
                "BẢN ĐỒ 04 / 06  ·  HỒ SƠ KHU VỰC",
                "04 · CẢNG CHÌM ĐÁY BIỂN (ĐỘ SÂU 42M)",
                "Bến cảng ngập sâu 42m dưới đại dương với cần cẩu khổng lồ — áp lực chiến đấu cao, phần thưởng Credits & Lõi F-Core tăng mạnh.",
                "Địch tại đây: 2-3x Đội tinh nhuệ hỗn hợp (AI Cấp 16-20), sát thương cao và có Boss Hộ tống ở tầng cuối.",
                "Nhớ vào TRANG BỊ lắp mô-đun tăng ATK / DEF và nâng cấp Gundam trước khi đánh!"
            ),
            new TutorialIntel(
                "BẢN ĐỒ 05 / 06  ·  HỒ SƠ KHU VỰC",
                "05 · MIỆNG NÚI LỬA (HỒ DUNG NHAM)",
                "Đảo đá bazan bao quanh bởi hồ dung nham rực lửa — thử thách khắc nghiệt cuối cùng trước khi tiến lên quỹ đạo Trái Đất.",
                "Địch tại đây: 2-3x Đội cơ giới nặng (AI Cấp 21-25), máu & giáp cực cao, phản công dồn dập.",
                "Nên mang theo vật phẩm hỗ trợ (Gel Sửa Chữa / Khuếch Đại Quá Tải) trong Kho đồ!"
            ),
            new TutorialIntel(
                "BẢN ĐỒ 06 / 06  ·  TRÙM CUỐI QUỸ ĐẠO",
                "06 · VÀNH ĐAI QUỸ ĐẠO (KHÔNG TRỌNG LỰC)",
                "Chiến trường không trọng lực phía trên Trái Đất — nơi diễn ra trận chiến đỉnh cao với Trùm Cuối khổng lồ.",
                "Địch tại đây: 1x TRÙM CUỐI KHỔNG LỒ — FULL ARMOR UNICORN // OVERLORD (AI Cấp 26-30). Khi còn 50% HP ở chế độ Thử Thách, Boss kéo bạn vào Lãnh Địa Nhà Kho (Audition 30 giây)!",
                "Trong Lãnh Địa Boss, bấm đúng mũi tên + SPACE đúng nhịp để cắt 50% HP của Boss!"
            )
        };

        public static readonly TutorialIntel[] ModeIntels =
        {
            new TutorialIntel(
                "CHẾ ĐỘ 01  ·  CHIẾN DỊCH CỐT TRUYỆN",
                "VÀNH ĐAI QUỸ ĐẠO / CHIẾN DỊCH (5 CẤP ĐỘ / BẢN ĐỒ)",
                "Chinh phục từng màn chơi từ cấp 1 đến 5 trên mỗi bản đồ để nhận 100% thưởng Credits và Lõi F-Core nâng cấp Gundam.",
                "Đối thủ: Đội hình RX-78-2 tăng dần từ Cấp 1 đến Cấp 30 và Boss Chỉ huy ở màn 5 mỗi Bản đồ.",
                "Chế độ tiêu chuẩn để cày tài nguyên và mở khóa các khu vực mới."
            ),
            new TutorialIntel(
                "CHẾ ĐỘ 02  ·  TẬP LUYỆN TỰ DO",
                "CHẾ ĐỘ TẬP LUYỆN (LUYỆN COMBO & PHẢN XẠ)",
                "Vào trận ngay với 5/5 BURST đầy sẵn, có thanh công cụ hồi đầy máu, hồi BURST và đổi Bản đồ nhanh. Không mất vật phẩm (không nhận thưởng).",
                "Đối thủ: 2x Robot tập huấn RX-78-2 (sát thương giảm còn 65%, an toàn để thử chiêu).",
                "Rất hữu ích khi bạn vừa mở khóa Gundam mới hoặc muốn luyện Đỡ đòn [Q] / Né đòn [E]."
            ),
            new TutorialIntel(
                "CHẾ ĐỘ 03  ·  THỬ THÁCH THƯỢNG ĐỈNH",
                "CHẾ ĐỘ THỬ THÁCH (6 BẢN ĐỒ DỄ -> TRÙM CUỐI · THƯỞNG 1.5X)",
                "Chuỗi 6 bản đồ leo thang độ khó từ Dễ đến Cực Khó với AI Chiến Thuật Sâu và phần thưởng Credits x1.5.",
                "Đối thủ: 1-3x AI Tinh Nhuệ Cấp 5->25 và Bản đồ 6 đấu 1x TRÙM CUỐI KHỔNG LỒ (FULL ARMOR UNICORN // OVERLORD) có cơ chế Lãnh Địa Audition 30 giây!",
                "Dành cho Chỉ huy đã lắp đủ trang bị và nâng cấp Gundam mạnh mẽ."
            ),
            new TutorialIntel(
                "CHẾ ĐỘ 04  ·  ĐẤU TRƯỜNG TRỰC TUYẾN 4P",
                "ĐẤU TRƯỜNG ONLINE 4P / PHÒNG CLOUD",
                "Tạo phòng hoặc nhập mã phòng để chiến đấu cùng bạn bè (tối đa 4 người chơi) qua hệ thống Phòng Cloud thời gian thực.",
                "Đối thủ: Phòng PvP / Phối hợp 4 người đồng bộ trực tiếp HP, Giáp và kỹ năng qua Cloud.",
                "Mở nhiều cửa sổ hoặc rủ bạn bè nhập cùng mã phòng để trải nghiệm!"
            )
        };

        public static TutorialIntel GetMapIntel(int mapIndex)
        {
            // The primary lobby has four mode beacons; the six imported environments remain a separate asset catalog.
            return GetModeIntel(mapIndex);
        }

        public static TutorialIntel GetModeIntel(int modeIndex)
        {
            return modeIndex switch
            {
                0 => new TutorialIntel("CHẾ ĐỘ 01 · CHIẾN DỊCH", "CHAPTER 1 · CỐT TRUYỆN",
                    "Chọn màn 1-1, 1-2 hoặc 1-3 trong Chapter 1.",
                    "Đội RX-78-2 tầm xa, cận chiến và boss Sky Defender.", "Chơi trận tập huấn để làm quen tấn công, phản xạ và Burst."),
                1 => ModeIntels[3],
                2 => new TutorialIntel("CHẾ ĐỘ 03 · THỬ THÁCH", "NĂM BOSS HÀNH TINH",
                    "Sao Thủy, Sao Kim, Sao Hỏa, Sao Mộc và Sao Thổ đều có thể chọn.",
                    "Blue Flame, Hao Ling, Kamiki Burning, Justice và Full Armor Unicorn.", "Canh Dodge/Parry và hoàn thành minigame execution."),
                3 => ModeIntels[1],
                _ => ModeIntels[0]
            };
        }
    }
}
