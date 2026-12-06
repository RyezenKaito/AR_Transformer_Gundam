# Kịch bản thuyết minh SSRC Demo v3

Bản dựng gốc dài khoảng 1 phút 55 giây. Giọng nam tiếng Việt, rõ ràng và trang trọng. Giữ thứ tự hình ảnh của video gốc; lời dẫn tiếng Việt và phụ đề tiếng Anh dùng chung nội dung. Challenge là cinematic minh họa; AI cho boss là hướng phát triển.

| Thời gian (giây) | Cảnh | Lời dẫn tiếng Việt | English subtitles |
|---|---|---|---|
| 0.9–5.7 | Unicorn intro / không gian | Từ những mô hình cơ khí, chúng tôi xây dựng một thế giới chiến đấu mang dấu ấn Gundam. | From mechanical models, we are building a combat experience inspired by Gundam. |
| 6.2–11.6 | Hero reveal | Nơi mỗi trận đấu kết hợp tư duy chiến thuật với phản xạ đúng thời điểm. | Where every battle combines tactical thinking with well-timed reactions. |
| 12.4–18.7 | Title đề tài | Xin giới thiệu Transformer Gundam, dự án game chiến thuật theo lượt của nhóm tại hội nghị SSRC. | Introducing Transformer Gundam, our turn-based strategy game project for SSRC. |
| 19.0–22.7 | Title / nối sang gameplay | Mỗi Gundam mang đến một cách tiếp cận trận đấu khác nhau. | Each Gundam offers a different approach to battle. |
| 23.5–30.0 | Lobby / Battle / Shop | Từ sảnh chính, người chơi lựa chọn chế độ, quản lý vật phẩm và chuẩn bị Gundam trước khi xuất kích. | Choose a mode, manage items, and prepare your Gundam in the lobby. |
| 31.0–35.8 | Switch Gundam | Bảng thông số giúp so sánh sức mạnh, phòng thủ và tốc độ của từng mẫu máy. | The unit specifications make attack, defense, and speed easy to compare. |
| 36.2–41.5 | Đổi Gundam / dữ liệu | Dữ liệu nhân vật được tổ chức riêng, giúp mở rộng và chuyển đổi giữa các Gundam thuận tiện hơn. | Separate character data packages make Gundams easier to add and switch. |
| 42.7–47.1 | Combat title / loading | Trong chiến đấu theo lượt, tốc độ quyết định tần suất hành động. | In turn-based combat, speed determines how often a unit can act. |
| 49.0–55.5 | Chọn mục tiêu / thanh skill | Người chơi chọn mục tiêu và kỹ năng phù hợp, thay vì chỉ tấn công theo một thứ tự cố định. | Choose the right target and skill instead of following a fixed attack order. |
| 56.0–60.8 | Skill / impact | Chuyển động, hiệu ứng và thời điểm gây sát thương được đồng bộ trong từng đòn đánh. | Animation, effects, and damage timing are synchronized for each attack. |
| 61.5–66.7 | Dodge / phản ứng | Khi đối thủ ra đòn, người chơi có thể né tránh hoặc đỡ đòn bằng thao tác đúng thời điểm. | Time your response to dodge or parry incoming enemy attacks. |
| 67.2–73.0 | Armor / Burst | Phá giáp tạo lợi thế. Tích lũy đủ năm ô năng lượng mở ra chiêu cuối mang sức mạnh bùng nổ. | Break armor for an advantage. Five Burst cells unlock a powerful ultimate. |
| 74.0–79.8 | Parry / trận đấu | Lựa chọn phòng thủ phù hợp giúp bảo toàn sinh lực và thay đổi cục diện của lượt tiếp theo. | Smart defense preserves health and can turn the next round in your favor. |
| 80.7–84.6 | Challenge title / gắn nhãn concept | Tiếp theo là cinematic minh họa cho cơ chế Challenge đang được phát triển. | Next: a cinematic concept for the Challenge system in development. |
| 85.1–91.7 | Ult → khóa kiếm → QTE | Khi máu boss dưới một nửa, chiêu cuối đủ kết liễu sẽ mở màn đấu kiếm theo nhịp. | Below half HP, a boss faces a rhythm clash when an ultimate can finish it. |
| 92.0–98.4 | Nhịp UP / DOWN | Bấm lên hoặc xuống đúng thời điểm để giữ combo và hoàn thành chuỗi phản xạ. | Time your up and down inputs to keep the combo and complete the sequence. |
| 98.8–104.8 | Kết quả / luật hai nhánh | Thắng để kết liễu. Nếu thua, boss hồi mười phần trăm máu tối đa và đầy giáp. | Win to finish the boss. Lose, and it regains 10% max HP and full armor. |
| 105.0–109.1 | Victory / hướng phát triển | Mô hình học sâu cho boss là hướng phát triển tiếp theo của dự án. | Deep learning for the boss is planned for a future update. |
| 109.5–114.8 | Outro | Transformer Gundam. Chiến thuật trong từng lượt. Xin trân trọng cảm ơn quý vị. | Transformer Gundam. Strategy in every turn. Thank you for your attention. |

## Thiết kế âm thanh

- Intro: nền không gian nhẹ, tiếng cơ khí và năng lượng tăng dần.
- Chuyển mục: âm whoosh ngắn, click UI vừa đủ nghe.
- Combat: laser, va chạm, né và đỡ khớp với footage.
- Challenge: khôi phục âm va kiếm, nhịp, năng lượng và nổ từ footage Blender tương ứng nếu khớp thời gian; giảm âm khi có lời dẫn.
- Outro: hợp âm kết thúc gọn; lời cảm ơn nổi rõ.
- Không dùng nhạc thương mại; âm nền và SFX được tổng hợp riêng hoặc lấy lại từ footage đã tạo cho dự án.

## Đầu ra dự kiến

- MP4 có giọng Việt, SFX và engsub hiển thị trực tiếp.
- English SRT rời để sửa/dùng lại.
- Track giọng Việt và bản mix để tái dựng.
- Cấu hình JSON lưu lời dẫn, bản dịch và timing thực tế sau khi tạo giọng.

## Quyền dùng dịch vụ giọng đọc

Giọng neural được sử dụng: vi-VN-NamMinhNeural của Microsoft. Chỉ gửi phần lời dẫn tiếng Việt ở bảng trên, không gửi video hoặc file project. Người dùng đã đồng ý gửi riêng lời dẫn tới Microsoft trong chat ngày 04/12/2026. Giọng được chọn: vi-VN-NamMinhNeural. Video và project không được gửi.


## Timing giọng đọc sau khi căn

| Đoạn | Bắt đầu | Kết thúc lời | Tốc độ căn |
|---|---|---|---|
| 1 | 0.90s | 5.69s | 1.018× |
| 2 | 6.20s | 10.02s | 1.000× |
| 3 | 12.40s | 18.05s | 1.000× |
| 4 | 19.00s | 22.46s | 1.000× |
| 5 | 23.50s | 28.94s | 1.000× |
| 6 | 31.00s | 35.22s | 1.000× |
| 7 | 36.20s | 41.29s | 1.000× |
| 8 | 42.70s | 46.17s | 1.000× |
| 9 | 49.00s | 53.77s | 1.000× |
| 10 | 56.00s | 60.13s | 1.000× |
| 11 | 61.50s | 66.07s | 1.000× |
| 12 | 67.20s | 72.90s | 1.043× |
| 13 | 74.00s | 78.45s | 1.000× |
| 14 | 80.70s | 84.60s | 1.000× |
| 15 | 85.10s | 89.62s | 1.000× |
| 16 | 92.00s | 96.01s | 1.000× |
| 17 | 98.80s | 104.37s | 1.000× |
| 18 | 105.00s | 108.70s | 1.000× |
| 19 | 109.50s | 114.70s | 1.184× |


## Bàn giao video đã lồng tiếng

| Hạng mục | Kết quả |
|---|---|
| Video gốc | C:/Users/KAITO/Downloads/SSRC_Demo_v3.mp4, giữ nguyên |
| Video hoàn chỉnh | Media/SSRC/Narration_v3/SSRC_Demo_v3_VI_Voice_SFX_ENGSUB.mp4 |
| Độ dài / hình | 115,233 giây / 1920×1080 / 30 FPS / 3.457 frame |
| Giọng đọc | Nam tiếng Việt, vi-VN-NamMinhNeural; 19 đoạn đã căn theo hình |
| Engsub | 19 caption, tối đa hai dòng; nằm trong dải riêng dưới hình để giữ HUD |
| Phụ đề rời | Media/SSRC/Narration_v3/English_Subtitles.srt và English_Subtitles.ass |
| Giọng đọc riêng | Media/SSRC/Narration_v3/Narration_VI.wav và Narration_VI.mp3 |
| Mix âm thanh | Media/SSRC/Narration_v3/Final_Mix_VI_SFX.wav |
| SFX | Media/SSRC/Narration_v3/SFX_Timed.wav; cue sheet ở Sound_Cue_Sheet.json |
| Âm nền gốc | Media/SSRC/Narration_v3/Atmosphere_Music_Original.wav |
| Timing thực tế | Media/SSRC/Narration_v3/Narration_Timing_Final.json |
| Báo cáo kiểm tra | Media/SSRC/Narration_v3/Delivery_Validation.json |

Video giữ nguyên thứ tự và thời lượng hình ảnh của bản v3. Hình gốc được thu đồng đều còn 1792×1008, đặt trong khung 1920×1080; phần dưới dành riêng cho engsub. Không cắt bỏ vùng hình gốc, không sửa gameplay hoặc cinematic đã có trong bản nguồn.

Âm thanh có nền tổng hợp nguyên gốc, hiệu ứng UI/combat và âm va chạm/chiêu cuối khôi phục từ footage Blender đã tạo cho dự án. Có giảm âm nền và SFX khi giọng đọc xuất hiện. Challenge được giới thiệu là cinematic minh họa; deep learning cho boss là công việc dự kiến, chưa được mô tả là đã hoàn thành.

### Kiểm tra sau xuất

- Giữ nguyên video nguồn; ghi lại SHA-256 trong báo cáo.
- Giải mã trọn video và audio không lỗi.
- Đủ 19 đoạn giọng và 19 caption tiếng Anh; caption không chồng thời gian hoặc vượt cuối clip.
- Đã xem frame giải mã tại giây 14, 33, 63, 94 và 111 để kiểm tra phụ đề và HUD.
- Âm lượng tích hợp -16.02 LUFS; đỉnh thật -2.33 dBTP, không clipping.

### Chỉnh lại và tái xuất

Các script nằm trong SourceArt/Cinematics/SSRC. Dữ liệu lời dẫn ở Demo_v3_Narration.json; giọng MP3 và timestamp từng từ ở Media/SSRC/Narration_v3/Voice_Clips.

1. Chỉnh lời Việt / bản dịch / mốc thời gian trong JSON và tài liệu này.
2. Chỉ tạo lại những đoạn giọng thay đổi; xóa cache của đúng đoạn do pipeline tạo trước khi chạy Synthesize_Demo_Narration.py. Việc tạo giọng gửi riêng lời Việt tới dịch vụ Microsoft theo chấp thuận trong chat.
3. Chạy Build_Demo_Sound_Design.py nếu thay cue âm thanh.
4. Chạy Assemble_Demo_Audio_Subtitles.py để căn giọng, mix, và tạo SRT/ASS.
5. Chạy Export_Narrated_Demo_v3.py, rồi Validate_Narrated_Demo_v3.py.
6. Script hỗ trợ hiện dùng thư viện trong C:/Users/KAITO/Documents/Codex/ssrc_media_deps. Nếu chuyển máy, chuẩn bị imageio-ffmpeg, Pillow, numpy, edge-tts và sửa đường dẫn thư viện.

Bản 180 giây trong plan là mục tiêu sản xuất trước đây. Bản lồng tiếng lần này bám đúng video v3 1 phút 55 giây do người dùng cung cấp.
