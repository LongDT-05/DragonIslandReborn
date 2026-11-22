# Backlog phát triển theo ownership

Ưu tiên dưới đây là **PROPOSED**, dựa trên phụ thuộc quan sát được. Mỗi task gameplay giữ bất biến trong [ma trận](DESIGN-TRACEABILITY.md) và cập nhật hồ sơ trong cùng PR.

| Ưu tiên | Chủ trì | Phạm vi | Điều kiện bàn giao |
| --- | --- | --- | --- |
| P0 · [GDB-002](GDB-002-BASELINE.md) | Codex | Tạo baseline QA Unity 6000.3.28f1. Compile, mở scene và ghi save mẫu, chạy menu kinh tế và smoke test xây/lai/ấp. Đối chiếu nguồn Fix04b riêng nếu được cung cấp | Log Editor, fixture/save hiện tại, danh sách lỗi và SHA. Đánh giá bản vá/GUID/diff trước khi đề xuất nhập |
| P1 · [DRAGON-001](DRAGON-001-DESIGN.md) | Codex | ID, stage, nguyên tố, roster sở hữu, sức chứa/khúc gỗ 6→9, trạng thái đảo/túi/ấp, điều kiện đói, đổi tên, thông tin, Champion. Thiết kế lưu bền vững và tương thích save đang có | Thử tải/lưu, chặn vượt sức chứa và thao tác lặp; điều kiện đói chờ duyệt |
| P1 · [BREED-001](BREED-001.md) | Codex | Đã có báo giá, giao dịch Adult → Baby, chúc phúc theo cấu hình, lưu từng cấp trứng và hệ thứ hai. Nối ví, bán, UI và nguồn thu đang mở | .NET 4/4. Unity Editor chờ Gemini. Cần giá Huyền Tinh, bảng loài ngoài Phổ biến và quyết định giao dịch kinh tế trước tích hợp |
| P1 · FIRE-CONTRACT-001 | Shared | Chốt contract giữa state/command, UI và rig. Ghi vòng đời, tín hiệu start/launch/cancel/death, điểm phóng và cách chống lặp cho review | Codex và Gemini thống nhất file, serialization/API, acceptance; chủ dự án duyệt mọi luật mới |
| P1 · FIRE-RIG-001 | Gemini | Đối chiếu tài sản Lửa với mẫu duyệt, kiểm kê nguồn rig. Baby/Adult độc lập, rig chân/cánh/đuôi/đầu/hàm, blink, Expressive Attack và socket miệng | Giữ hình/GUID, hai hướng, khớp kín, thử nhiều rồng. Đối chiếu tín hiệu trận thật sau khi có vertical slice |
| P1 · [FIRE-MOTION-RECOVERY](FIRE-MOTION-RECOVERY.md) | Integration · Codex | Biến thể Baby/Adult, QA pose Motion Demo, cue và VFX. Ngoại lệ sở hữu giới hạn Rồng Lửa. Gemini hỗ trợ đo và thu bằng chứng | Kiểm silhouette ở Walk/Fly, khe gáy–cánh ở Idle/Hungry/Eat, luồng Attack và 1/9 cá thể ở cả hai hướng |
| P1 · DRAGON-UI-001 | Gemini | Trình bày menu rồng, khúc gỗ, túi, kéo thả/đảo, thông tin stage, đói và sức chứa. Chốt camera, layer rồng đi qua công trình, cùng Codex trên Shared | Giữ bố cục Đảo 1 và state đi qua contract. Kiểm tra đóng ngoài, từ chối khi hết chỗ, phản hồi nhanh |
| P1 · FIRE-COMBAT-001 | Codex | Đội hình lấy mọi Adult, nút triệu hồi, AI theo role/tầm, Fire Adult bay, cầu lửa đơn mục tiêu, hit khi chạm, đổi mục tiêu, trụ và kết thúc PvE thử nghiệm | Kịch bản có Baby, Adult trong túi, triệu hồi đảo thứ tự, cooldown độc lập, không tự lùi, không neo trụ và mục tiêu chết giữa đòn |
| P1 · BATTLE-VISUAL-001 | Gemini | Trình bày đội hình/triệu hồi, biểu tượng chết và hồi sinh, VFX cầu lửa/khói, animation và màn kết quả theo quyết định áp dụng | Cánh vỗ khi đánh, khớp điểm phóng hai hướng, visual theo tín hiệu gameplay; chi tiết mới trong Addendum phải truy nguồn |
| P2 · BATTLE-MODES-001 | Codex | Hồi sinh PvE, Champion mượn, PvE boss/ải và phần thưởng, PvP/lôi đài và tối đa ba kỹ năng hỗ trợ | Chặn hồi sinh PvP/Champion mượn, thắng/thua/rank đúng, không trả thưởng trùng; giá/chỉ số/nội dung chờ duyệt |
| P2 · FIRE-QA-001 | Shared | Vòng đảo→nuôi→đội→trận→kết quả→đảo→lưu/tải, QA hồi quy và đo với 6–9 rồng, đóng gói ZIP và hướng dẫn tiếng Việt | Log Editor, smoke test Player, log hiệu năng, hướng dẫn thử/khôi phục và xác nhận chủ dự án |
| P3 · EXPANSION-001 | Shared | Mốc mở rộng dữ liệu loài, đảo mới, chế độ online và hoạt động cộng đồng | Đợi nghiệm thu vòng Lửa và phê duyệt thiết kế từng mốc |

GDB-002 đạt gate theo [bằng chứng Gemini](../Handoffs/GDB-001.md#test-results). DRAGON-001 đã có lát dữ liệu, lưu và quản lý rồng cho Đảo 1. Lát hợp đồng tích hợp, lồng ấp và điều kiện đói tiếp tục theo [handoff](../Handoffs/DRAGON-001.md).

## Quyết định còn mở

- Xác suất lai/nguyên tố/sao, trần sao của các cấp trứng trung gian, giá/thời gian lai và nâng trứng, số lượng nguyên liệu từng nhóm theo [Quyết định ngày 22-11-2026](BREEDING-LIFE-2026-11-22.md).
- Giá chúc phúc, biên sao khi chúc phúc, giá bán, thức ăn/EXP, điều kiện đói, giá/thời gian ấp, sản lượng và chu kỳ công trình.
- HP, damage, tầm, nhịp, giá/HP/điều kiện hồi sinh, thông số kỹ năng, phần thưởng và progression PvE, boss/ải, chi tiết màn kết quả và biểu tượng theo Addendum.
- Ngọc, danh hiệu, loài và đảo tiếp theo, cơ chế PvP online, mentor thật và tương thích dữ liệu lịch sử nếu có.
