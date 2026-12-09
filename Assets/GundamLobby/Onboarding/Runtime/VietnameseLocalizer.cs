using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GundamLobby
{
    /// <summary>
    /// Universal runtime Vietnamese localizer for all static scene labels, catalog data, and dynamic HUD texts.
    /// Automatically swaps fonts to Lobby Vietnamese SDF whenever Vietnamese diacritics are present so zero missing-glyph boxes occur.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class VietnameseLocalizer : MonoBehaviour
    {
        public static VietnameseLocalizer Instance { get; private set; }
        public const string PrefLanguage = "Gundam.Language";
        public static bool IsVietnamese { get; private set; } = true;
        public static event Action LanguageChanged;

        public static string Pick(string vi, string en) => IsVietnamese ? vi : en;

        static Dictionary<string, string> reverseViToEn;
        readonly Dictionary<TMP_Text, string> processedCache = new Dictionary<TMP_Text, string>(512);
        readonly Dictionary<TMP_Text, string> originalEnglishCache = new Dictionary<TMP_Text, string>(512);
        readonly HashSet<TMP_Text> inputTexts = new HashSet<TMP_Text>();
        TMP_Text[] trackedTexts = Array.Empty<TMP_Text>();
        TMP_FontAsset viFont;
        float nextRescanAt;

        static Dictionary<string, string> GetReverseMap()
        {
            if (reverseViToEn != null) return reverseViToEn;
            reverseViToEn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in ExactMap)
            {
                if (!string.IsNullOrEmpty(kv.Value) && !reverseViToEn.ContainsKey(kv.Value))
                    reverseViToEn[kv.Value] = kv.Key;
            }
            return reverseViToEn;
        }

        public static void SetLanguage(bool vietnamese)
        {
            IsVietnamese = vietnamese;
            PlayerPrefs.SetString(PrefLanguage, vietnamese ? "vi" : "en");
            PlayerPrefs.Save();
            if (Instance != null)
            {
                Instance.ApplyLanguageSwitchImmediate();
            }
            LanguageChanged?.Invoke();
        }

        static readonly Dictionary<string, string> ExactMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Navigation & Top-Level Tabs
            { "LABORATORY", "CĂN CỨ" },
            { "BATTLE", "CHIẾN ĐẤU" },
            { "INVENTORY", "KHO ĐỒ" },
            { "SHOP", "CỬA HÀNG" },
            { "LOBBY", "SẢNH CHÍNH" },
            { "WEAPONRY", "TRANG BỊ" },
            { "STRIKE DESIGN", "NGOẠI HÌNH" },
            { "STRIKER DESIGN", "NGOẠI HÌNH" },
            { "UPDATE", "CỐT TRUYỆN" },
            { "STORY", "CỐT TRUYỆN" },
            { "PLAY", "XUẤT KÍCH" },
            { "PLAY     >", "XUẤT KÍCH   >" },
            { "DEPLOY   >", "XUẤT KÍCH  >" },
            { "DEPLOY NOW   >", "XUẤT KÍCH NGAY  >" },
            { "DEPLOY", "XUẤT KÍCH" },
            { "BASE", "CĂN CỨ" },
            { "BASE  /  SECTOR 07", "CĂN CỨ  /  KHU VỰC 07" },
            { "SECTOR 07", "KHU VỰC 07" },
            { "MAINTENANCE DOCK   /   07", "BỆ BẢO TRÌ  /  KHU 07" },
            { "CAUTION   /   MOBILE SUIT SERVICE AREA", "CẢNH BÁO  /  KHU VỰC BẢO DƯỠNG GUNDAM" },
            { "ORBITAL MAINTENANCE / PRESSURE LOCK", "BẢO TRÌ QUỸ ĐẠO / KHÓA ÁP SUẤT" },
            { "SYSTEM ONLINE", "HỆ THỐNG TRỰC TUYẾN" },
            { "LOCAL ACTIVITY LOG", "NHẬT KÝ HOẠT ĐỘNG" },
            { "EXPLORE BASE", "KHÁM PHÁ CĂN CỨ" },
            { "MENU", "DANH MỤC" },
            { "MAIL", "HỘP THƯ" },
            { "MISSIONS", "NHIỆM VỤ" },
            { "SETTINGS", "CÀI ĐẶT" },
            { "COMMS", "LIÊN LẠC" },
            { "SQUAD", "ĐỘI HÌNH" },
            { "PILOTS", "PHI CÔNG" },
            { "RECRUIT", "CHIÊU MỘ" },
            { "STORE", "CỬA HÀNG" },
            { "LOGISTICS", "HẬU CẦN" },
            { "MARKETPLACE", "CỬA HÀNG" },
            { "MATRIX MARKETPLACE", "CỬA HÀNG TRANG BỊ" },
            { "BASE EXCHANGE", "TRẠM GIAO DỊCH" },
            { "VIEW EVENT   >", "XEM SỰ KIỆN  >" },
            { "EVENT  /  01", "SỰ KIỆN  /  01" },
            { "CHAPTER 01  /  SIGNAL FROM ORBIT", "CHƯƠNG 01  /  TÍN HIỆU TỪ QUỸ ĐẠO" },
            { "SIGNAL FROM ORBIT", "TÍN HIỆU TỪ QUỸ ĐẠO" },
            { "An unidentified signal awaits decoding.", "Một tín hiệu lạ từ quỹ đạo đang chờ giải mã." },
            { "-  NO MISSION  -", "-  CHƯA CÓ NHIỆM VỤ  -" },
            { "Feature in development", "Tính năng đang phát triển" },

            // Common Controls & Shortcuts
            { "BACK", "QUAY LẠI" },
            { "Esc   BACK", "Esc  QUAY LẠI" },
            { "ESC // BACK", "ESC // QUAY LẠI" },
            { "← BATTLE", "<- CHIẾN ĐẤU" },
            { "CLOSE", "ĐÓNG" },
            { "CONFIRM", "XÁC NHẬN" },
            { "CANCEL", "HỦY BỎ" },
            { "APPLY", "ÁP DỤNG" },
            { "RESET", "ĐẶT LẠI" },
            { "SEARCH", "TÌM KIẾM" },
            { "FILTER", "BỘ LỌC" },
            { "CLEAR FILTERS", "XÓA BỘ LỌC" },
            { "REFRESH", "LÀM MỚI" },
            { "FULL VIEW", "TOÀN CẢNH" },
            { "UNLOCK", "MỞ KHÓA" },
            { "Space   USE", "Space  SỬ DỤNG" },
            { "DRAG TO ROTATE GUNDAM", "KÉO CHUỘT ĐỂ XOAY GUNDAM" },
            { "DRAG: ROTATE   SCROLL: ZOOM", "KÉO: XOAY   CUỘN: THU PHÓNG" },
            { "DRAG: ROTATE GUNDAM       SCROLL: ZOOM", "KÉO: XOAY GUNDAM   ·   CUỘN: THU PHÓNG" },
            { "DRAG: ROTATE MAP   /   SELECT DEPLOYMENT POINT", "KÉO: XOAY BẢN ĐỒ  /  CHỌN ĐIỂM TRIỂN KHAI" },
            { "DRAG: ROTATE   SCROLL: ZOOM   UP / DOWN: SELECT   ENTER: EQUIP", "KÉO: XOAY  ·  CUỘN: PHÓNG TO  ·  LÊN/XUỐNG: CHỌN  ·  ENTER: TRANG BỊ" },
            { "DRAG TO ROTATE  /  SKIN PREVIEW", "KÉO CHUỘT ĐỂ XOAY  /  XEM TRƯỚC NGOẠI HÌNH" },
            { "Enter item name...", "Nhập tên vật phẩm..." },
            { "ENTER CODE (E.G. A7K9)", "NHẬP MÃ PHÒNG (VD: A7K9)" },

            // Gundam Info, Stats & Striker Selection
            { "GUNDAM INFORMATION", "THÔNG TIN GUNDAM" },
            { "GUNDAM ROSTER", "DANH SÁCH GUNDAM" },
            { "SWITCH GUNDAM", "ĐỔI GUNDAM" },
            { "SWITCH GUNDAM    >", "ĐỔI GUNDAM   >" },
            { "STRIKER BAY", "KHO GUNDAM" },
            { "ACTIVE GUNDAM", "GUNDAM ĐANG DÙNG" },
            { "SELECTED GUNDAM", "GUNDAM ĐÃ CHỌN" },
            { "GUNDAM PREVIEW", "XEM TRƯỚC GUNDAM" },
            { "EQUIP GUNDAM", "CHỌN GUNDAM NÀY" },
            { "EQUIPPED", "ĐANG TRANG BỊ" },
            { "ACTIVE", "ĐANG DÙNG" },
            { "IN USE", "ĐANG DÙNG" },
            { "COMBAT POWER", "LỰC CHIẾN" },
            { "UNIT SPECIFICATION", "THÔNG SỐ CHIẾN ĐẤU" },
            { "CORE STATS", "CHỈ SỐ CƠ BẢN" },
            { "SURVIVABILITY", "KHẢ NĂNG SINH TỒN" },
            { "TURN ECONOMY", "TÀI NGUYÊN LƯỢT" },
            { "COMBAT SYSTEM", "HỆ THỐNG CHIẾN ĐẤU" },
            { "SKILL PARAMETERS", "THÔNG SỐ KỸ NĂNG" },
            { "SKILLS", "KỸ NĂNG" },
            { "SKILL 1", "KỸ NĂNG 1" },
            { "SKILL 2", "KỸ NĂNG 2" },
            { "SKILL 3", "KỸ NĂNG 3" },
            { "FULL BURST", "TUYỆT CHIÊU" },
            { "MAX BURST", "BURST TỐI ĐA" },
            { "SKILL COSTS", "TIÊU HAO CHIÊU" },
            { "TURN END GAIN", "HỒI MỖI LƯỢT" },
            { "ULTIMATE COST", "TIÊU HAO TUYỆT CHIÊU" },
            { "5  /  START 2", "5  /  KHỞI ĐẦU 2" },
            { "0 / 1 / 2 BURST", "0 / 1 / 2 BURST" },
            { "+1 BURST / TURN", "+1 BURST / LƯỢT" },
            { "5 BURST / FULL BURST", "5 BURST / TUYỆT CHIÊU" },
            { "MAX HP", "HP TỐI ĐA" },
            { "ATTACK", "TẤN CÔNG" },
            { "DEFENSE", "PHÒNG THỦ" },
            { "SPEED", "TỐC ĐỘ" },
            { "BREAK DMG", "PHÁ GIÁP" },
            { "BREAK DAMAGE", "PHÁ GIÁP" },
            { "ARMOR", "GIÁP" },
            { "ENERGY", "NĂNG LƯỢNG" },
            { "BALANCED ATTACKER", "CÔNG THỦ TOÀN DIỆN" },
            { "RANGED ASSAULT", "ĐỘT KÍCH TẦM XA" },
            { "PRISM STRIKER", "XUNG KÍCH LĂNG KÍNH" },
            { "HEAVY ASSAULT", "TẤN CÔNG HẠNG NẶNG" },
            { "MOBILE STRIKER", "ĐỘT KÍCH CƠ ĐỘNG" },
            { "ENERGY ATTACKER", "TẤN CÔNG NĂNG LƯỢNG" },
            { "BURST ATTACKER", "TẤN CÔNG BÙNG NỔ" },
            { "TACTICAL SUPPORT", "HỖ TRỢ CHIẾN THUẬT" },
            { "MELEE BRAWLER", "ĐẤU SĨ CẬN CHIẾN" },
            { "RIFLE SPECIALIST", "XẠ THỦ TRƯỜNG" },
            { "MELEE", "CẬN CHIẾN" },
            { "TEST IN TRAINING", "THỬ TRONG TẬP LUYỆN" },
            { "SET DEFAULT STRIKERS", "ĐẶT GUNDAM MẶC ĐỊNH" },
            { "GET MATERIALS", "MUA NGUYÊN LIỆU" },
            { "MAX LEVEL REACHED", "ĐÃ ĐẠT CẤP TỐI ĐA" },

            // Battle Screen & Hologram Map
            { "TACTICAL COMMAND", "CHỈ HUY CHIẾN THUẬT" },
            { "DEPLOYMENT MAP", "BẢN ĐỒ TRIỂN KHAI" },
            { "BATTLE MODES", "CHẾ ĐỘ CHIẾN ĐẤU" },
            { "RECOMMENDED LEVEL", "CẤP ĐỘ ĐỀ XUẤT" },
            { "DEPLOYMENT LOCATION", "KHU VỰC TRIỂN KHAI" },
            { "MATCHMAKING MODE", "CHẾ ĐỘ GHÉP TRẬN" },
            { "STANDARD", "TIÊU CHUẨN" },
            { "ADVANCED", "NÂNG CAO" },
            { "START TRAINING >", "BẮT ĐẦU TẬP LUYỆN >" },
            { "CHALLENGE >", "THỬ THÁCH >" },
            { "SELECT LEVEL >", "CHỌN MÀN >" },
            { "CAMPAIGN", "CHIẾN DỊCH" },
            { "6 MAPS · 30 STAGES", "6 BẢN ĐỒ · 30 MÀN" },
            { "FREE SELECT · 6 MAPS", "CHỌN TỰ DO 6 BẢN ĐỒ" },
            { "5 PLANETS · SOLAR CONQUEST", "5 HÀNH TINH · SOLAR CONQUEST" },
            { "TRAINING", "TẬP LUYỆN" },
            { "CHALLENGE", "THỬ THÁCH" },
            { "CHALLENGE MODE", "CHẾ ĐỘ THỬ THÁCH" },
            { "ONLINE PVP ARENA", "ĐẤU TRƯỜNG ONLINE 4P" },
            { "4P CLOUD ROOM  ·  CO-OP & PVP", "PHÒNG CLOUD 4P  ·  PHỐI HỢP & PVP" },
            { "FREE PRACTICE · 6 MAPS", "TẬP TỰ DO · 6 BẢN ĐỒ" },
            { "6 MAPS · FINAL BOSS", "6 BẢN ĐỒ · BOSS CUỐI" },
            { "LV 26-30 · 5 LEVELS", "CẤP 26-30 · 5 MÀN" },
            { "CITY STREET", "ĐẠI LỘ THÀNH PHỐ" },
            { "WAREHOUSE SECTOR 09", "NHÀ KHO KHU 09" },
            { "WAREHOUSE · 09", "NHÀ KHO · 09" },
            { "DESERT OUTPOST", "TIỀN ĐỒN SA MẠC" },
            { "SUNKEN HARBOR", "CẢNG CHÌM ĐÁY BIỂN" },
            { "VOLCANIC CALDERA", "MIỆNG NÚI LỬA" },
            { "ORBITAL FRONTIER", "VÀNH ĐAI QUỸ ĐẠO" },
            { "Zero-gravity space sector above rotating Earth, warships, and asteroids. 5 endgame levels culminating in the Final Boss.", "Chiến trường không trọng lực phía trên Trái Đất cùng chiến hạm và thiên thạch. 5 màn cuối cùng dẫn tới Trùm Cuối." },
            { "Zero-gravity space sector above rotating Earth, warships, and asteroids.", "Chiến trường không trọng lực phía trên Trái Đất cùng chiến hạm và thiên thạch." },
            { "Select any of the 6 hologram maps and deploy with 5/5 Full Burst, instant heal, enemy reset, and free map switching.", "Chọn bất kỳ bản đồ nào trong 6 bản đồ Hologram và vào trận ngay với 5/5 Burst, hồi máu tức thì và đổi bản đồ miễn phí." },
            { "6-map gauntlet scaling Easy → Extreme with Deep Bot AI, ending at Orbital Frontier against 1 Giant Final Boss with 50% HP Factory Audition Domain!", "Chuỗi 6 bản đồ tăng độ khó Dễ → Cực Khó với Deep Bot AI, kết thúc tại Vành Đai Quỹ Đạo đấu Trùm Cuối khổng lồ có Lãnh Địa Audition khi còn 50% HP!" },

            // Shop Screen
            { "ALL", "TẤT CẢ" },
            { "ALL CATEGORIES", "TẤT CẢ DANH MỤC" },
            { "CATEGORIES", "DANH MỤC" },
            { "GUNDAM", "GUNDAM" },
            { "MATERIALS", "NGUYÊN LIỆU" },
            { "MODULES", "MÔ-ĐUN" },
            { "MODS", "MÔ-ĐUN" },
            { "SUPPLIES", "TIẾP TẾ" },
            { "SKINS", "NGOẠI HÌNH" },
            { "DEVICES", "THIẾT BỊ" },
            { "WEAPONS", "VŨ KHÍ" },
            { "PAINT", "SƠN" },
            { "PATTERNS", "HỌA TIẾT" },
            { "VEHICLES", "PHƯƠNG TIỆN" },
            { "OUTFITS", "TRANG PHỤC" },
            { "STYLES", "PHONG CÁCH" },
            { "GLIDERS", "CÁNH LƯỢN" },
            { "TRANSACTIONS", "LỊCH SỬ MUA" },
            { "ITEM GUIDE", "CẨM NANG ĐỒ" },
            { "MY LISTINGS", "LỊCH SỬ MUA" },
            { "MY BIDS", "CẨM NANG ĐỒ" },
            { "PRICE LOW TO HIGH", "GIÁ THẤP -> CAO" },
            { "PRICE HIGH TO LOW", "GIÁ CAO -> THẤP" },
            { "BY NAME", "THEO TÊN" },
            { "RARITY", "ĐỘ HIẾM" },
            { "RARE", "HIẾM" },
            { "EPIC", "SỬ THI" },
            { "LEGENDARY", "HUYỀN THOẠI" },
            { "PRICE", "GIÁ BÁN" },
            { "STATUS", "TRẠNG THÁI" },
            { "OWNED", "ĐÃ SỞ HỮU" },
            { "LICENSE", "GIẤY PHÉP" },
            { "UNLOCKED", "ĐÃ MỞ KHÓA" },
            { "AVAILABLE", "CÓ SẴN" },
            { "CURRENCY", "TIỀN TỆ" },
            { "ROLE", "VAI TRÒ" },
            { "FUNCTION", "CÔNG DỤNG" },
            { "PLAYABLE", "ĐIỀU KHIỂN" },
            { "COSMETIC", "NGOẠI HÌNH" },
            { "BUY GUNDAM", "MUA GUNDAM" },
            { "EQUIP DESIGN", "TRANG BỊ SKIN" },
            { "UNLOCK DESIGN", "MỞ KHÓA SKIN" },
            { "ITEM DETAILS", "CHI TIẾT VẬT PHẨM" },
            { "NO MATCHING ITEMS", "KHÔNG TÌM THẤY VẬT PHẨM" },
            { "FOR SALE", "ĐANG BÁN" },
            { "AUCTION", "ĐẤU GIÁ" },
            { "PLACE BID", "ĐẶT GIÁ" },

            // Weaponry & Loadout Screen
            { "LOADOUT", "LẮP RÁP" },
            { "INTEGRATED MODULES", "MÔ-ĐUN TÍCH HỢP" },
            { "INTEGRATED WEAPON CONFIGURATION", "CẤU HÌNH TRANG BỊ GUNDAM" },
            { "CLAIM ENGINEERING KIT", "NHẬN BỘ KỸ SƯ MIỄN PHÍ" },
            { "ENGINEERING KIT RECEIVED", "ĐÃ NHẬN BỘ KỸ SƯ" },
            { "EQUIP PART", "GÁN TRANG BỊ" },
            { "RESTORE STOCK", "GỠ VỀ MẶC ĐỊNH" },
            { "GET MODULES", "MUA THÊM MÔ-ĐUN" },
            { "COMPATIBLE EQUIPMENT  /  STORAGE", "TRANG BỊ TƯƠNG THÍCH  /  TRONG KHO" },
            { "COMBAT STATS                 NOW  >  PREVIEW", "CHỈ SỐ CHIẾN ĐẤU     HIỆN TẠI > XEM TRƯỚC" },
            { "STOCK CONFIGURATION", "CẤU HÌNH MẶC ĐỊNH" },
            { "NO MODULE BONUS", "CHƯA CÓ CỘNG CHỈ SỐ" },
            { "CURRENT CONFIGURATION", "ĐANG ĐƯỢC GÁN SẴN" },
            { "AVAILABLE  /  NO CURRENCY COST", "SẴN SÀNG LẮP  /  MIỄN PHÍ" },
            { "SELECT A BODY PART\nClick the Gundam or use the list.\nDrag to rotate  /  Scroll to zoom", "CHỌN BỘ PHẬN GUNDAM\nNhấn vào mô hình hoặc danh sách.\nKéo: xoay  /  Cuộn: thu phóng" },
            { "Factory configuration. Select a compatible module from storage below. Each body part has an independent slot.", "Cấu hình xuất xưởng. Chọn một mô-đun tương thích trong kho bên dưới. Mỗi bộ phận có 1 ô gắn độc lập." },
            { "HEAD", "ĐẦU" },
            { "TORSO / REACTOR", "THÂN / LÕI NĂNG LƯỢNG" },
            { "LEFT ARM", "TAY TRÁI" },
            { "RIGHT ARM", "TAY PHẢI" },
            { "LEFT LEG", "CHÂN TRÁI" },
            { "RIGHT LEG", "CHÂN PHẢI" },
            { "BACKPACK", "BA-LÔ PHẢN LỰC" },
            { "01  HEAD", "01  ĐẦU" },
            { "02  TORSO / REACTOR", "02  THÂN / LÕI" },
            { "03  LEFT ARM", "03  TAY TRÁI" },
            { "04  RIGHT ARM", "04  TAY PHẢI" },
            { "05  LEFT LEG", "05  CHÂN TRÁI" },
            { "06  RIGHT LEG", "06  CHÂN PHẢI" },
            { "07  BACKPACK", "07  BA-LÔ" },

            // Inventory Screen
            { "FIELD STORAGE", "KHO LƯU TRỮ" },
            { "ITEM INSPECTION", "KIỂM TRA VẬT PHẨM" },
            { "SUPPLY PRICE", "GIÁ TRỊ TIẾP TẾ" },
            { "UNLOCK STORAGE", "MỞ RỘNG KHO" },
            { "UNLOCK STORAGE SLOT", "MỞ RỘNG Ô KHO ĐỒ" },
            { "BULK SELL", "BÁN HÀNG LOẠT" },
            { "BULK DISCARD", "HỦY HÀNG LOẠT" },
            { "SELL SELECTED", "BÁN ĐÃ CHỌN" },
            { "LIST ON MARKETPLACE", "BÁN ĐÃ CHỌN" },
            { "TYPE", "LOẠI" },
            { "NAME", "TÊN" },
            { "QUANTITY", "SỐ LƯỢNG" },
            { "EMPTY SLOT", "Ô TRỐNG" },
            { "AVAILABLE STORAGE", "Ô KHO CÒN TRỐNG" },
            { "NO ITEMS", "KHÔNG CÓ VẬT PHẨM" },
            { "STORAGE", "KHO ĐỒ" },
            { "CANCEL SELECTION", "HỦY CHỌN" },
            { "CANCEL PREPARATION", "HỦY CHUẨN BỊ" },
            { "PROTECTED UPGRADE MATERIAL", "NGUYÊN LIỆU NÂNG CẤP ĐƯỢC BẢO VỆ" },
            { "This unlocked slot is ready for loot.", "Ô kho đã mở khóa, sẵn sàng chứa vật phẩm mới." },
            { "Acquire items from campaign rewards or the Shop.", "Nhận thêm vật phẩm từ phần thưởng chiến đấu hoặc Cửa hàng." },

            // Design / Skin Screen
            { "CUSTOM DESIGN", "TÙY CHỈNH NGOẠI HÌNH" },
            { "CUSTOM SKINS  /  MORE DESIGNS COMING SOON", "NGOẠI HÌNH GUNDAM  /  SẮP RA MẮT THÊM" },
            { "FACTORY ORIGINAL", "NGUYÊN BẢN NHÀ MÁY" },
            { "MIDNIGHT SENTINEL", "VỆ BINH NỬA ĐÊM" },
            { "CRIMSON COMET", "SAO CHỔI ĐỎ THẪM" },
            { "COMING SOON", "SẮP RA MẮT" },
            { "SELECTED  /  EQUIPPED", "ĐANG CHỌN  /  ĐÃ TRANG BỊ" },
            { "DEFAULT  /  AVAILABLE", "MẶC ĐỊNH  /  CÓ SẴN" },
            { "DESIGN EQUIPPED", "ĐÃ TRANG BỊ NGOẠI HÌNH" },

            // Online Squad 4P Panel
            { "ONLINE SQUAD  //  INVITE FRIENDS", "ĐỘI HÌNH ONLINE 4P  //  MỜI BẠN BÈ" },
            { "SQUAD ROSTER", "DANH SÁCH ĐỘI HÌNH" },
            { "WAITING FOR PILOT...", "ĐANG CHỜ PHI CÔNG..." },
            { "Share Invite Code so friends can join this slot", "Chia sẻ mã phòng để bạn bè tham gia vị trí này" },
            { "OPEN", "TRỐNG" },
            { "EMPTY", "TRỐNG" },
            { "OPEN SLOT", "VỊ TRÍ TRỐNG" },
            { "INVITE A FRIEND", "MỜI BẠN BÈ" },
            { "SOLO PILOT  ·  YOU", "PHI CÔNG ĐƠN  ·  BẠN" },
            { "DEPLOY SOLO PRACTICE   >", "XUẤT KÍCH TẬP ĐƠN   >" },
            { "DEPLOY SOLO   >", "XUẤT KÍCH ĐƠN   >" },
            { "Create a room on the right to generate an Invite Code", "Nhấn TẠO PHÒNG ở bên phải để lấy mã mời bạn bè" },
            { "No open public rooms yet — click CREATE ONLINE ROOM above", "Chưa có phòng công khai — nhấn TẠO PHÒNG ONLINE ở trên" },
            { "HOST A NEW ONLINE ROOM", "TẠO PHÒNG ONLINE MỚI" },
            { "Create a 4-player room on Cloud Server and share the 4-character Invite Code with up to 3 friends.", "Tạo phòng 4 người trên máy chủ Cloud và gửi mã phòng 4 ký tự cho tối đa 3 người bạn." },
            { "+  CREATE ONLINE ROOM (MAX 4)", "+  TẠO PHÒNG ONLINE (TỐI ĐA 4P)" },
            { "JOIN FRIEND'S ROOM BY CODE", "VÀO PHÒNG BẠN BÈ BẰNG MÃ" },
            { "JOIN ROOM", "VÀO PHÒNG" },
            { "ACTIVE PUBLIC ROOMS", "PHÒNG CÔNG KHAI ĐANG MỞ" },
            { "No active rooms", "Chưa có phòng nào đang mở" },
            { "SHARE THIS INVITE CODE WITH FRIENDS", "GỬI MÃ MỜI NÀY CHO BẠN BÈ" },
            { "COPY CODE", "SAO CHÉP MÃ" },
            { "ONLINE CO-OP BONUS: +15% REWARDS WITH FRIENDS", "THƯỞNG CO-OP ONLINE: +15% PHẦN THƯỞNG CÙNG BẠN BÈ" },
            { "READY", "SẴN SÀNG" },
            { "UNREADY", "HỦY SẴN SÀNG" },
            { "LEAVE ROOM", "RỜI PHÒNG" },
            { "HOST", "CHỦ PHÒNG" },
            { "CLOUD CHECKING...", "ĐANG KIỂM TRA CLOUD..." },

            // Campaign & Combat HUD
            { "OP: CAMPAIGN LOG // STAGE-01", "CHIẾN DỊCH CỐT TRUYỆN // MÀN 01" },
            { "STORY CAMPAIGN // OPERATION LOG", "CHIẾN DỊCH CỐT TRUYỆN // NHẬT KÝ HÀNH QUÂN" },
            { "CAMPAIGN ROUTE", "LỘ TRÌNH CHIẾN DỊCH" },
            { "YOUR TURN", "LƯỢT CỦA BẠN" },
            { "PLAYER ACTION", "ĐANG RA ĐÒN" },
            { "ENEMY ACTION", "LƯỢT CỦA ĐỊCH" },
            { "DEPLOYING", "ĐANG TRIỂN KHAI" },
            { "NOW", "LƯỢT" },
            { "PAUSE", "TẠM DỪNG" },
            { "PAUSED", "TẠM DỪNG" },
            { "VICTORY", "CHIẾN THẮNG" },
            { "DEFEAT", "THẤT BẠI" },
            { "LOADING", "ĐANG TẢI" },
            { "RESUME", "TIẾP TỤC" },
            { "RETRY", "CHƠI LẠI" },
            { "NEXT LEVEL", "MÀN TIẾP THEO" },
            { "NEXT CHALLENGE", "THỬ THÁCH TIẾP" },
            { "NEXT STAGE", "MÀN TIẾP THEO" },
            { "FULL BURST READY", "SẴN SÀNG TUYỆT CHIÊU" },
            { "DODGE WINDOW", "NHỊP NÉ ĐÒN" },
            { "PARRY WINDOW", "NHỊP ĐỠ ĐÒN" },
            { "DODGE", "NÉ ĐÒN" },
            { "PARRY", "ĐỠ ĐÒN" },
            { "DODGE!", "NÉ ĐÒN!" },
            { "PARRY BLOCK!", "ĐỠ HOÀN HẢO!" },
            { "50% MITIGATED", "GIẢM 50% ST" },
            { "HIT!", "TRÚNG ĐÒN!" },
            { "100% EVADE", "100% NÉ TRÁNH" },
            { "50% EVADE", "50% NÉ TRÁNH" },
            { "BLOCK 100% DMG", "CHẶN 100% ST" },
            { "REDUCE 50% DMG", "GIẢM 50% ST" },
            { "SELF BUFF", "TỰ CƯỜNG HÓA" },
            { "ALL ENEMIES", "TOÀN BỘ ĐỊCH" },
            { "SINGLE TARGET", "ĐƠN MỤC TIÊU" },
            { "TARGET + SPLASH", "MỤC TIÊU + LAN" },
            { "HEAL FULL", "HỒI ĐẦY HP" },
            { "RESET ENEMIES", "HỒI LẠI ĐỊCH" },
            { "NEXT MAP", "ĐỔI BẢN ĐỒ" },
            { "LOCAL MODE  ·  OFFLINE", "CHẾ ĐỘ MÁY  ·  NGOẠI TUYẾN" },
            { "WAITING FOR LOGIN...", "ĐANG CHỜ ĐĂNG NHẬP..." }
        };

        static readonly (string from, string to)[] SubstringReplacements =
        {
            ("COMMANDER  /  LV.", "CHỈ HUY  /  CẤP"),
            ("BALANCED ATTACKER  /  LV.", "CÔNG THỦ TOÀN DIỆN  /  CẤP"),
            ("BALANCED ATTACKER / LV.", "CÔNG THỦ TOÀN DIỆN / CẤP"),
            ("RANGED ASSAULT  /  LV.", "ĐỘT KÍCH TẦM XA  /  CẤP"),
            ("RANGED ASSAULT / LV.", "ĐỘT KÍCH TẦM XA / CẤP"),
            ("PRISM STRIKER  /  LV.", "XUNG KÍCH LĂNG KÍNH  /  CẤP"),
            ("PRISM STRIKER / LV.", "XUNG KÍCH LĂNG KÍNH / CẤP"),
            ("HEAVY ASSAULT  /  LV.", "TẤN CÔNG HẠNG NẶNG  /  CẤP"),
            ("MOBILE STRIKER  /  LV.", "ĐỘT KÍCH CƠ ĐỘNG  /  CẤP"),
            ("ENERGY ATTACKER  /  LV.", "TẤN CÔNG NĂNG LƯỢNG  /  CẤP"),
            ("BURST ATTACKER  /  LV.", "TẤN CÔNG BÙNG NỔ  /  CẤP"),
            ("TACTICAL SUPPORT  /  LV.", "HỖ TRỢ CHIẾN THUẬT  /  CẤP"),
            ("MELEE BRAWLER  /  LV.", "ĐẤU SĨ CẬN CHIẾN  /  CẤP"),
            ("RIFLE SPECIALIST  /  LV.", "XẠ THỦ TRƯỜNG  /  CẤP"),
            ("/ 7 MOUNTS", "/ 7 VỊ TRÍ"),
            ("STAT POINTS", "ĐIỂM CHỈ SỐ"),
            ("(DRAFT)", "(NHÁP)"),
            ("LEVEL UP  LV.", "TĂNG CẤP  CẤP "),
            ("(+3 PTS)", "(+3 ĐIỂM)"),
            ("COST  ", "CHI PHÍ  "),
            ("OWNED  ", "ĐANG CÓ  "),
            ("PURCHASE  x", "MUA  x"),
            ("PURCHASE  ", "MUA  "),
            ("INSTALLED  /  ", "ĐANG LẮP  /  "),
            ("IN STORAGE  ", "TRONG KHO  "),
            ("/   QUANTITY  ", "/   SỐ LƯỢNG  "),
            ("/   IN STORAGE", "/   TRONG KHO"),
            ("/   EQUIPPED", "/   ĐANG TRANG BỊ"),
            ("/   ARMED FOR NEXT SORTIE", "/   ĐÃ CHUẨN BỊ XUẤT KÍCH"),
            ("SELL VALUE  ", "GIÁ BÁN  "),
            ("CREDITS EACH", "CREDITS / MÓN"),
            ("TURN-BASED COMBAT  /  ", "CHIẾN ĐẤU THEO LƯỢT  /  "),
            ("5 PLAYABLE LEVELS  ·  100% REWARDS", "5 MÀN CHƠI  ·  100% THƯỞNG"),
            ("5/5 BURST  ·  FREE PRACTICE", "5/5 BURST  ·  TẬP MIỄN PHÍ"),
            ("6 MAPS EASY→BOSS  ·  1.5X REWARDS", "6 MAP DỄ→BOSS  ·  THƯỞNG 1.5X"),
            ("CLOUD LIVE  ·  ", "CLOUD TRỰC TUYẾN  ·  "),
            ("CLOUD SYNCED  ·  ", "ĐỒNG BỘ CLOUD  ·  "),
            ("ONLINE ROOM  [", "PHÒNG ONLINE  ["),
            ("PLAYERS  ·  CLICK TO OPEN", "NGƯỜI  ·  NHẤN ĐỂ MỞ"),
            ("SQUAD ", "ĐỘI "),
            ("FILTER: ", "LỌC: "),
            ("ARMOR BROKEN  ·  ", "VỠ GIÁP  ·  "),
            ("ENEMY ATTACK // ", "ĐỊCH TẤN CÔNG // "),
            ("Targets defeated", "Mục tiêu đã hạ"),
            ("REWARDS  +", "PHẦN THƯỞNG  +"),
            ("FREE TRAINING · NO REWARDS", "TẬP LUYỆN TỰ DO · KHÔNG THƯỞNG"),
            ("PERMANENTLY OWNED", "ĐÃ SỞ HỮU VĨNH VIỄN"),
            ("UNLOCKS A PLAYABLE MOBILE SUIT", "MỞ KHÓA GUNDAM CHIẾN ĐẤU"),
            ("COSMETIC ONLY · NO STAT BONUS", "CHỈ ĐỔI NGOẠI HÌNH · KHÔNG TĂNG CHỈ SỐ"),
            ("DESIGN OWNED", "ĐÃ SỞ HỮU SKIN"),
            ("SKIN COLLECTION", "BỘ SƯU TẬP NGOẠI HÌNH"),
            ("STANDARD FACTORY FINISH", "LỚP SƠN TIÊU CHUẨN NHÀ MÁY"),
            ("Loading\n", "Đang tải\n"),
            ("MAX HP<pos=", "HP TỐI ĐA<pos="),
            ("ATTACK<pos=", "TẤN CÔNG<pos="),
            ("DEFENSE<pos=", "PHÒNG THỦ<pos="),
            ("SPEED<pos=", "TỐC ĐỘ<pos="),
            ("BREAK DMG<pos=", "PHÁ GIÁP<pos="),
            ("ARMOR<pos=", "GIÁP<pos="),
            ("MAX HP <color=", "HP TỐI ĐA <color="),
            ("ATTACK <color=", "TẤN CÔNG <color="),
            ("DEFENSE <color=", "PHÒNG THỦ <color="),
            ("SPEED <color=", "TỐC ĐỘ <color="),
            ("BREAK DMG <color=", "PHÁ GIÁP <color="),
            ("ARMOR <color=", "GIÁP <color="),
            ("[LINKED]", "[ĐÃ GẮN]"),
            ("[SHOP]", "[CỬA HÀNG]"),
            ("01  CITY STREET", "01  ĐẠI LỘ THÀNH PHỐ"),
            ("02  WAREHOUSE SECTOR 09", "02  NHÀ KHO KHU 09"),
            ("03  DESERT OUTPOST", "03  TIỀN ĐỒN SA MẠC"),
            ("04  SUNKEN HARBOR", "04  CẢNG CHÌM ĐÁY BIỂN"),
            ("05  VOLCANIC CALDERA", "05  MIỆNG NÚI LỬA"),
            ("06  ORBITAL FRONTIER", "06  VÀNH ĐAI QUỸ ĐẠO"),
            (" ITEMS", " VẬT PHẨM"),
            (" STAGES", " MÀN"),
            (" PLAYERS", " NGƯỜI"),
            ("Reusable equipment.", "Trang bị tái sử dụng."),
            ("Removing it returns the copy to storage.", "Tháo ra sẽ trả mô-đun về kho đồ."),
            ("Fits ", "Lắp vào: "),
            ("STOCK CONFIGURATION", "CẤU HÌNH MẶC ĐỊNH"),
            ("RARE", "HIẾM"),
            ("EPIC", "SỬ THI"),
            ("LEGENDARY", "HUYỀN THOẠI")
        };

        static readonly Regex LevelSuffixRegex = new Regex(@"\bLV\.\s*(\d+)", RegexOptions.Compiled);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatic()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (Instance == null)
            {
                var go = new GameObject("Vietnamese Localizer");
                Instance = go.AddComponent<VietnameseLocalizer>();
                DontDestroyOnLoad(go);
            }
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Instance.OnActiveSceneReady();
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Instance != null) Instance.OnActiveSceneReady();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnActiveSceneReady()
        {
            IsVietnamese = !string.Equals(PlayerPrefs.GetString(PrefLanguage, "vi"), "en", StringComparison.OrdinalIgnoreCase);
            processedCache.Clear();
            originalEnglishCache.Clear();
            inputTexts.Clear();
            viFont = AuthSession.FindVietnameseFont();
            RefreshTrackedList(includeInactive: true);
            ProcessTrackedList();
            nextRescanAt = Time.unscaledTime + 0.35f;
        }

        void ApplyLanguageSwitchImmediate()
        {
            processedCache.Clear();
            RefreshTrackedList(includeInactive: true);
            if (!IsVietnamese)
            {
                var rev = GetReverseMap();
                for (int i = 0; i < trackedTexts.Length; i++)
                {
                    var t = trackedTexts[i];
                    if (t == null || inputTexts.Contains(t)) continue;
                    if (originalEnglishCache.TryGetValue(t, out string orig) && !string.IsNullOrEmpty(orig))
                    {
                        t.text = orig;
                    }
                    else if (!string.IsNullOrWhiteSpace(t.text) && rev.TryGetValue(t.text.Trim(), out string en))
                    {
                        t.text = en;
                    }
                    processedCache[t] = t.text;
                }
            }
            else
            {
                ProcessTrackedList();
            }
        }

        void LateUpdate()
        {
            if (Time.unscaledTime >= nextRescanAt)
            {
                nextRescanAt = Time.unscaledTime + 0.35f;
                RefreshTrackedList(includeInactive: false);
            }
            // Instant 0-frame translation check every frame so clicking a button NEVER flashes English!
            ProcessTrackedList();
        }

        public void SweepNow(bool includeInactive = false)
        {
            RefreshTrackedList(includeInactive);
            ProcessTrackedList();
        }

        void RefreshTrackedList(bool includeInactive)
        {
            if (viFont == null) viFont = AuthSession.FindVietnameseFont();

            var inputs = FindObjectsByType<TMP_InputField>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
            for (int i = 0; i < inputs.Length; i++)
            {
                var inp = inputs[i];
                if (inp != null && inp.textComponent != null)
                {
                    inputTexts.Add(inp.textComponent);
                    if (viFont != null && inp.textComponent.font != viFont)
                        inp.textComponent.font = viFont;
                }
            }

            trackedTexts = FindObjectsByType<TMP_Text>(includeInactive ? FindObjectsInactive.Include : FindObjectsInactive.Exclude);
        }

        void ProcessTrackedList()
        {
            if (viFont == null) viFont = AuthSession.FindVietnameseFont();
            var texts = trackedTexts;
            if (texts == null) return;
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                if (inputTexts.Contains(t)) continue;

                string raw = t.text;
                if (string.IsNullOrEmpty(raw)) continue;

                if (processedCache.TryGetValue(t, out string cached) && string.Equals(cached, raw, StringComparison.Ordinal))
                    continue;

                if (!IsVietnamese)
                {
                    var rev = GetReverseMap();
                    string trimmed = raw.Trim();
                    if (rev.TryGetValue(trimmed, out string en))
                        t.text = en;
                    processedCache[t] = t.text;
                    continue;
                }

                string translated = Translate(raw);
                bool changed = !string.Equals(translated, raw, StringComparison.Ordinal);
                if (changed)
                {
                    if (!originalEnglishCache.ContainsKey(t))
                        originalEnglishCache[t] = raw;
                    t.text = translated;
                }

                if (viFont != null && (changed || ContainsVietnameseOrExtended(translated)) && t.font != viFont)
                {
                    t.font = viFont;
                    if (!t.enableAutoSizing && t.fontSize >= 15f && t.textWrappingMode == TextWrappingModes.NoWrap)
                    {
                        t.enableAutoSizing = true;
                        t.fontSizeMax = t.fontSize;
                        t.fontSizeMin = Mathf.Max(11f, t.fontSize * 0.68f);
                    }
                }

                processedCache[t] = t.text;
            }
        }

        public static string Translate(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return raw;
            if (!IsVietnamese)
            {
                var rev = GetReverseMap();
                return rev.TryGetValue(raw.Trim(), out string en) ? en : raw;
            }
            string trimmed = raw.Trim();

            if (ExactMap.TryGetValue(trimmed, out string exact))
            {
                return exact;
            }

            string result = raw;
            for (int i = 0; i < SubstringReplacements.Length; i++)
            {
                var pair = SubstringReplacements[i];
                if (result.IndexOf(pair.from, StringComparison.Ordinal) >= 0)
                {
                    result = result.Replace(pair.from, pair.to);
                }
            }

            if (result.IndexOf("LV.", StringComparison.Ordinal) >= 0)
            {
                result = LevelSuffixRegex.Replace(result, "CẤP $1");
            }

            return result;
        }

        static bool ContainsVietnameseOrExtended(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c > 127) return true;
            }
            return false;
        }
    }
}
