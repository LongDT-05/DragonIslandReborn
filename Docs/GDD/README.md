# Living Game Design Document

## Thứ tự đọc

[Quyết định ngày 22-11-2026](BREEDING-LIFE-2026-11-22.md) là luật hiện hành cho Lai Rồng, Ấp Rồng và Tầng Sinh Mệnh. Khi khác v1.0, áp dụng các mục APPROVED ở bản cập nhật.

1. [Game Design Bible v1.0 · 17/11/2026](GAME-DESIGN-BIBLE-v1.0.md) là baseline chính thức theo xác nhận của chủ dự án. Giữ nguyên bản nguồn. Khi có quyết định mới được chủ dự án xác nhận, ghi nguồn quyết định và lịch sử trong Living GDD.
2. [Addendum · 21/11/2026](GDB-ADDENDUM-2026-11-21.md) cung cấp chỉ mục, đề xuất kỹ thuật và ghi nhận lịch sử cần truy nguồn phê duyệt.
3. [Roadmap · 17/11/2026](ROADMAP-2026-11-17.md) cung cấp định hướng triển khai. Các phiên bản, file và phản hồi lịch sử chỉ áp dụng cho bản được nêu trong tài liệu.
4. [Design Traceability Matrix](DESIGN-TRACEABILITY.md) nối quy tắc với mã, tình trạng triển khai và kiểm thử. [Hiện trạng prototype](PROTOTYPE.md) tóm tắt độ tương thích. [Backlog theo ownership](DEVELOPMENT-BACKLOG.md) ghi ưu tiên và quyết định mở.

| Nhãn | Ý nghĩa |
| --- | --- |
| APPROVED | Quy tắc hoặc yêu cầu đã xác nhận trong baseline hoặc quyết định có nguồn của chủ dự án |
| PROVISIONAL | Tạm duyệt hoặc hành vi prototype cần xác nhận |
| IN DEVELOPMENT | Phạm vi đang phát triển theo nguồn nêu rõ, kể cả công việc được Bible ghi nhận trong bản lịch sử |
| PROPOSED | Đề xuất đang chờ quyết định hoặc kế hoạch triển khai |
| UNDECIDED | Thiết kế hoặc thông số chưa chốt |

Mỗi mục ghi riêng nguồn quyết định, nhãn, bằng chứng triển khai và kiểm thử. Với mỗi PR thay đổi gameplay, đối chiếu baseline trước khi sửa và cập nhật mục Living GDD, [changelog](CHANGELOG.md), [testing evidence](TESTING.md) và [handoff](../Handoffs/README.md) trong cùng PR. Khi tệp thuộc Shared, ghi phạm vi, tác động contract và tiêu chí nghiệm thu theo [ownership](../OWNERSHIP.md). Chỉ chủ dự án phê duyệt thay đổi quy tắc và thông số chưa chốt.

## Giai đoạn phát triển

- [GDB-002 · Runbook baseline](GDB-002-BASELINE.md) có bộ kiểm tra logic và ca smoke để ghi save thực tế.
- [DRAGON-001 · Thiết kế dữ liệu và Shared Contracts](DRAGON-001-DESIGN.md) đang IN DEVELOPMENT. Lát 1 có gameplay và lưu bền vững sau khi Gemini xác nhận baseline. Hợp đồng tích hợp tiếp tục qua task Shared.

- [FOOD-001 · Thuyền Thức Ăn và Ấp Rồng](FOOD-001.md) có gameplay và save v2. Các thông số tạm tính và phần tích hợp ghi trong handoff.
- [BREED-001 · Giao dịch Lai Rồng](BREED-001.md) dùng roster bền vững để báo giá, tạo Baby và chúc phúc. Bảng cân bằng thử và việc nối ví, scene ghi trong handoff.
- [COMMON-COMBAT-001 · Chiến đấu của bộ rồng phổ biến](COMMON-COMBAT-001.md) có logic HP, sát thương khi chạm và hiệu ứng của năm hệ, kèm cấu hình thử.
- [FIRE-MOTION-RECOVERY · Rồng Lửa Baby và Adult](FIRE-MOTION-RECOVERY.md) có hai prefab biến thể dùng nguồn Motion Demo. Gate Unity và nghiệm thu đang mở.
