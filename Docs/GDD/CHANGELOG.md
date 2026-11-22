# Changelog

- 2026-11-21 · DUAL-AI-001 · Khởi tạo Living GDD và ghi hiện trạng prototype từ checkout. Chờ Game Design Bible v1.0 ngày 17/11/2026.

## 21/11/2026 · GDB-001

- Liên kết Bible v1.0, Addendum và Roadmap đã có trong commit `1b533a8` vào Living GDD. Giữ nguyên cả ba bản nguồn.
- Thêm ma trận quy tắc, báo cáo tương thích và backlog theo ownership. Ghi chênh lệch LV12/LV10 của trứng và các hệ thống chưa hiện diện.
- Đồng bộ hướng dẫn đọc cho Codex/Gemini và lập [handoff GDB-001](../Handoffs/GDB-001.md). Phạm vi là Markdown.

## 21/11/2026 · GDB-002

- Thêm công cụ Editor kiểm tra kinh tế, lai, ấp, JSON và xuất save của profile thử. Thêm ca smoke cho scene và PlayerPrefs thật.
- Chuẩn bị DRAGON-001 với mô hình ID, stage, vị trí, migration và hợp đồng UI/rig để review. Chờ baseline Unity trước khi triển khai.

## 21-11-2026 · DRAGON-001 lát 1

- Ghi nhận GDB-002 đạt gate từ bằng chứng Unity của Gemini trong PR #5.
- Bổ sung gameplay quản lý hồ sơ rồng cho Đảo 1, sức chứa 6→9, đổi tên, Champion, chuyển Đảo/Túi và danh sách ứng viên Adult với save v1.
- Lưu bản đối chiếu Construction.v1 đã xác minh, kiểm tra revision và giữ backup khi thay file. Bổ sung runner và handoff Unity cho Gemini. [Trạng thái và phạm vi](DRAGON-001-DESIGN.md) · [Kiểm thử](TESTING.md).
