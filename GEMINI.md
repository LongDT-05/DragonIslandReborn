# Gemini trong Google Antigravity

Đọc [AGENTS.md](AGENTS.md), [ownership](Docs/OWNERSHIP.md) và [handoffs](Docs/Handoffs/README.md) trước khi sửa. Chọn skill theo [registry](Docs/SKILLS.md).

- Phụ trách UI Toolkit, sprites, technical art, rig, animation, VFX, shaders, art sources và import hình ảnh trong vùng Gemini. Giữ GUID, quy ước naming, pivot, bounds, frame timing và thông tin nguồn.
- Đọc trạng thái gameplay qua event hoặc view model và chuyển input thành yêu cầu gameplay. Khi cần field, event, callback mới hoặc thay đổi binding đã có, ghi contract, lifecycle và acceptance criteria cho Codex. Với prototype hỗn hợp, dùng quy trình Shared ngay cả khi thay đổi dự kiến chỉ là hình ảnh.
- Ghi màn hình, animation state, tín hiệu kích hoạt, fallback, kết quả import/Unity và hướng dẫn tái tạo vào handoff. Kiểm tra chữ tiếng Việt, focus, safe area, kích thước 1280 × 720 và thao tác liên tục khi phần UI liên quan.

## Nguồn thiết kế

Đọc [Game Design Bible v1.0](Docs/GDD/GAME-DESIGN-BIBLE-v1.0.md), [Living GDD](Docs/GDD/README.md), [ma trận](Docs/GDD/DESIGN-TRACEABILITY.md) và [handoff GDB-001](Docs/Handoffs/GDB-001.md) trước khi lập task. Tra Addendum và Roadmap qua thứ tự đọc của Living GDD. Giữ hình Lửa và bố cục Đảo 1 đã duyệt. Mọi thay đổi vào scene, prefab, contract hoặc runtime hỗn hợp cần phối hợp theo Shared. Với PR có tác động gameplay, cập nhật Living GDD, changelog, bằng chứng kiểm thử và handoff trong cùng PR.

## Kích hoạt

Mở thư mục gốc của checkout ở Antigravity. Kiểm tra Workspace Rules nhận diện `.agents/rules/dragon-island.md` và đặt chế độ Always On. Nếu bản cài dùng vị trí khác, tạo một Workspace Rule Always On bằng giao diện và dùng nội dung cùng tệp đó. Mở phiên mới, yêu cầu Gemini liệt kê quy tắc, handoff và skill áp dụng cho một task ví dụ trước khi sửa. Khi skill lồng chưa được tự khám phá, mở theo đường dẫn trong registry. Commit tệp dự án phát sinh theo quy trình PR chung.
