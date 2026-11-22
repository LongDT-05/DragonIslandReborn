# FOOD-001 · Thuyền Thức Ăn và Ấp Rồng

Cơ chế theo yêu cầu của chủ dự án ngày 22-11-2026 và GDB §5.2–5.3. Gameplay chạy qua [FoodBoat](../../Assets/Scripts/Gameplay/Dragons/FoodBoat.cs) và dùng chung trạng thái với hồ sơ DRAGON-001. Giao diện và phối hợp scene thuộc task tích hợp. Xem [handoff](../Handoffs/FOOD-001.md).

| Hạng mục | Luật đã triển khai |
| --- | --- |
| Thuyền | Lưu một mục được chọn cho mỗi nhóm Thức ăn, Skin và Bình. Skin khác mặc định cần được kho skin xác nhận. |
| Cho ăn | Rồng phải ở đảo và tiêu hóa còn 0 giây. Bòn Bon +1.000 EXP, Kobe +500.000 EXP, cả hai tiêu hóa trong 15 giây và cần xác nhận. Hai ảnh xác nhận phân biệt tên kẹo. Baby đạt đủ EXP trưởng thành ngay, giữ ID, +1 sao tối đa 30. |
| Bình tiêu hóa | Chỉ dùng khi còn tiêu hóa. Trừ 30 phút, 1 giờ hoặc 3 giờ, tối thiểu về 0. Không cấp EXP. |
| Nâng thức ăn | Hoa Quả và Thịt bắt đầu cấp 1, không có trần thiết kế ngoài khả năng biểu diễn của số cấp. Mỗi lần tăng một cấp. Báo giá theo tiền và cấp người chơi. Tích hợp ví cần cung cấp giao dịch nâng đã được cấp quyền. |
| Ấp | Baby trong Túi có hai báo giá riêng theo EXP còn thiếu. Chọn một báo giá chỉ tiêu hao loại kẹo đã chọn từ cùng kho cho ăn. Slot đã mở do Tầng Sinh Mệnh cung cấp. Khi hết giờ, nhận về Túi thành Adult, +1 sao tối đa 30. |

## Mốc tham chiếu và thông số tạm tính

[Quyết định ngày 22-11-2026](BREEDING-LIFE-2026-11-22.md) có đề xuất mới cho EXP và thời gian ấp. Các giá trị bên dưới mô tả lần bàn giao FOOD-001. Từ LIFE-001, gameplay dùng bảng EXP và công thức thời gian theo tài liệu cập nhật, cùng giảm từ Tầng Sinh Mệnh.

| Thức ăn | Cấp tham chiếu | EXP hiển thị | EXP rồng | Tiêu hóa | Vàng/phút và tổng | Hiệu quả đến cấp |
| --- | --- | ---: | ---: | --- | --- | --- |
| Hoa Quả | 6 → 7 | 100 → 120 | 300 | 30 phút | 25 / 750 | 18 → 21 |
| Thịt | 101 → 102 | 1.466.615 → 1.510.614 | 11.600 | 12 giờ | 20 / 14.400 | 303 → 306 |

Mốc Hoa Quả 6→7 dùng cấp người chơi 21 và 50.000 vàng hoặc cấp 19 và 12 kim cương. Mốc Thịt 101→102 dùng cấp 323 và 132.500.000 vàng hoặc cấp 321 và 249 kim cương. Giữ nguyên các mốc này. Cấp còn thiếu dùng đường tăng trong [FoodBoatBalance](../../Assets/Scripts/Gameplay/Dragons/FoodBoatBalance.cs). Sau các mốc ảnh, cấp và giá tiếp tục tăng, EXP rồng từ mỗi suất giữ ở mốc quan sát được. EXP hiển thị, vàng/phút, tổng vàng và cấp hiệu quả là thông số cho bảng xem trước, chờ nối cơ chế thưởng, ví và quy tắc hiệu quả.

Ngưỡng trưởng thành mặc định tạm tính **1.000 × sao²**, có thể thay bằng bảng cân bằng do gameplay cung cấp. Giá ấp là EXP còn thiếu chia EXP mỗi viên và làm tròn lên. Thời gian thử **5 giây/viên Bòn Bon, 15 giây/viên Kobe**, tối thiểu 5 giây. Tầng Sinh Mệnh có thể cung cấp giảm thời gian và giảm lượng Bòn Bon. Mốc 5 giây áp dụng cho ca 1 Bòn Bon chưa giảm. Các hệ số này cần duyệt trước khi chốt cân bằng chính thức.

Save roster v2 giữ EXP, mốc UTC kết thúc tiêu hóa/ấp, vị trí lồng, lựa chọn và kho. Khi đọc v1, dữ liệu mới bắt đầu với cấp thức ăn 1, skin mặc định và kho rỗng. Giao dịch đầu tiên ghi v2 cùng hồ sơ hiện có, giữ backup. Chọn kẹo chỉ đổi lựa chọn. Thoát xác nhận bỏ phiếu preview, không phát sinh giao dịch. Không đổi ví PlayerPrefs, cảnh hay cơ chế lai/ấp demo hiện hữu.
