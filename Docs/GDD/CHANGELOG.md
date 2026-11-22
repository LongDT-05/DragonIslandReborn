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

## 22-11-2026 · FOOD-001

- Thêm gameplay lựa chọn Thuyền Thức Ăn, nâng Hoa Quả và Thịt theo cấp player, xác nhận kẹo, tiêu hóa, bình giảm giờ và hai báo giá ấp cùng kho kẹo.
- Roster save v2 lưu EXP, mốc tiêu hóa và ấp qua phiên. Ghi rõ mốc ảnh, thông số tạm tính và các điểm cần tích hợp. [FOOD-001](FOOD-001.md)

## 22-11-2026 · Cập nhật luật Lai Rồng và Tầng Sinh Mệnh

- Chốt 12 cấp trứng, Baby đơn/song hệ, phí lai thu trước, Hồng Ngọc cho 25–28★, EXP của bốn loại Thuốc Tiên và Đột phá cộng dồn. [Luật hiện hành và các bảng đề xuất](BREEDING-LIFE-2026-11-22.md)

## 22-11-2026 · Năm mốc phí lai

- Hiệu chỉnh đề xuất phí Hổ Phách và Thạch Anh theo năm mốc chủ dự án cung cấp. Bổ sung ví dụ 1★ × 30★ ở trứng cấp 1 và biểu giá thử cho Hồng Ngọc. [Bảng cân bằng](BREEDING-LIFE-2026-11-22.md#sao-baby-và-phí-lai--proposed)

## GDB-005 · Phí Hồng Ngọc

Chốt mốc tham chiếu 30★ × 30★ là 1.000 Hồng Ngọc. Bảng phí thử nội suy chưa có thêm mẫu.

## GDB-006 · Nguyên liệu Đột phá

- Chốt tên Bụi Tiên và Đá Đột Phá. Nguồn nhận là đổi trong event và thưởng hoàn thành thành tựu. [Luật hiện hành](BREEDING-LIFE-2026-11-22.md#nguyên-liệu-đột-phá--approved)

## GDB-007 · Giá từng mốc Đột phá

- Ghi mốc I đã chốt ở 50 Bụi Tiên và tính bảng II–VIII từ mốc tham chiếu II là 100 Bụi Tiên và 2 Đá Đột Phá. Kiểm tra các mốc và tổng chi bằng Python. [Bảng giá đề xuất](BREEDING-LIFE-2026-11-22.md#giá-đột-phá)

## GDB-008 · Đính chính giá Đột phá I

- Đột phá I cần 50 Bụi Tiên và 1 Đá Đột Phá theo xác nhận mới nhất của chủ dự án. Tổng I–VIII là 1.800 Bụi Tiên và 36 Đá Đột Phá.

## LIFE-001 · Tầng Sinh Mệnh và tính lại giá ấp

- Lưu EXP Thuốc Tiên, Đột phá I–VIII, kho Bụi Tiên/Đá Đột Phá và số lồng đã mở trên hồ sơ v3.
- Dùng EXP còn thiếu và thưởng Tầng Sinh Mệnh cho báo giá ấp. Chỉ giảm số lượng Bòn Bon. [Luật bản thử và handoff](BREEDING-LIFE-2026-11-22.md#life-001--cấu-hình-bản-chơi-thử)

## GDB-009 · Điều kiện cặp bố mẹ

- Xác nhận mọi cặp gồm hai cá thể Adult khác nhau đều có thể lai. Danh mục loài và hệ dùng để xác định kết quả Baby.

## 22-11-2026 · BREED-001

- Thêm báo giá, tạo Baby, chúc phúc theo giá cấu hình và mức trứng đến LV12. Lưu kho nguyên liệu, hệ thứ hai và ID chống lặp trong schema v4. Tích hợp đường trưởng thành đã có qua lồng ấp. [Thiết kế và trạng thái](BREED-001.md)

## 22-11-2026 · COMMON-COMBAT-001

- Thêm hồ sơ chiến đấu cho năm hệ phổ biến, HP theo loài, sát thương khi chạm và ba hiệu ứng làm chậm tốc đánh, choáng, làm chậm di chuyển. Ghi nguồn ảnh và giá trị dùng để thử trong [Living GDD](COMMON-COMBAT-001.md).

## 22-11-2026 · FIRE-MOTION-RECOVERY

- Thêm biến thể prefab Rồng Lửa và scene QA theo ngoại lệ technical art của chủ dự án. Adult dùng pose Motion Demo, Baby có chuyển động từ lớp RGBA gốc. Dùng lại presenter, khói và cơ chế lật hướng của rig v8. [Thiết kế và giới hạn](FIRE-MOTION-RECOVERY.md)

## 22-11-2026 · FIRE-MOTION-PREVIEW-FIX

- Sửa lỗi preview dừng ở prefab Adult. Hai prefab recovery giữ GUID đã phát hành, dùng binding root đầy đủ và có đường tự sửa qua Unity Editor.

## 22-11-2026 · FIRE-MOTION-SMOOTHING

- Thêm nội suy theo chuyển động giữa pose của Rồng Lửa Baby và Adult. Giữ nguồn pose, rig, prefab, điểm nhả cầu lửa và luật gameplay.

## 22-11-2026 · FIRE-MOTION-CLEAN-SILHOUETTE

- Nội suy Rồng Lửa dùng một pose biến dạng mỗi khung thay cho trộn hai silhouette. Làm sạch lớp màu thừa sau gáy trong atlas Unity Adult và giữ nguyên rig.

## 22-11-2026 · FIRE-MOTION-STABLE-POSES

- Gỡ nội suy biến dạng làm xé silhouette khi hiển thị. Sửa mảng alpha đục giữa gáy và cánh của bốn pose Hungry Adult.
