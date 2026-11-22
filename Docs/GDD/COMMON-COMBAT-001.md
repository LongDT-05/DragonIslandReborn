# COMMON-COMBAT-001 · Chiến đấu của bộ rồng phổ biến

**Trạng thái.** Logic chiến đấu và ca kiểm thử đã có. Các thông số số học và phân tuyến ngoài Rồng Lửa là cấu hình thử. Scene chiến đấu và bộ điều khiển trận chưa được nối.

## Dữ liệu tham chiếu

Nguồn là năm ảnh Thư Viện chủ dự án gửi ngày 22-11-2026, kết hợp với [GDB §7.2, §8 và §9.2](GAME-DESIGN-BIBLE-v1.0.md#72-chuẩn-bị-đội-hình). Cây làm chậm tốc đánh, Sấm gây choáng, Băng làm chậm di chuyển. Thẻ Đất và Lửa để trống phần mô tả kỹ năng. Rồng Lửa giữ luật cầu lửa đơn mục tiêu của GDB.

Chỉ số cạnh biểu tượng trái tim chỉ có thanh vạch. Vạch máu Đất rõ nhất, Cây và Sấm hiện một phần nhỏ, Lửa và Băng rất ít. Mức nâng cấp hiển thị giữa các ảnh khác nhau. Cần số HP gốc tại cùng cấp hoặc cùng số sao để xác nhận HP chính thức và cách tăng HP. Tiến độ 30/40 hoặc 0/60 ở đáy thẻ thuộc nâng cấp thư viện.

## Cấu hình thử

| Loài | ID | HP | Sát thương | Hồi đòn | Tầm | Vai trò và đòn đánh | Hiệu ứng khi trúng |
| --- | --- | ---: | ---: | ---: | ---: | --- | --- |
| Đất | `earth_dragon` | 140 | 12 | 1,45 s | 1,15 | Tuyến trước, mặt đất, tiếp xúc | — |
| Cây | `plant_dragon` | 110 | 16 | 1,50 s | 3 | Tuyến giữa, mặt đất, đạn | −25% tốc đánh trong 2 s |
| Sấm | `thunder_dragon` | 105 | 13 | 1,50 s | 3 | Tuyến giữa, bay, đạn | Choáng 0,45 s |
| Lửa | `fire_dragon` | 100 | 22 | 1,60 s | 5 | Tuyến sau, bay, cầu lửa | — |
| Băng | `ice_dragon` | 100 | 12 | 1,55 s | 5 | Tuyến sau, bay, đạn | −35% tốc di chuyển trong 2 s |

## Luật có mã

- Chỉ Adult có hồ sơ loài và hệ tương ứng mới vào trận thử. Mỗi cá thể có HP, mốc hồi đòn và trạng thái riêng. Cùng một loài có thể xuất hiện ở cả hai phe với ID cá thể khác nhau.
- Mỗi đòn chọn một đối thủ còn sống trong tầm và giữ mục tiêu đã chọn. Mỗi đòn chỉ xử lý một lần. Khi chạm, HP giảm đến tối thiểu 0. Đòn hụt hoặc mục tiêu đã bị hạ sẽ kết thúc lượt đòn mà không gây sát thương. Đạn cần một mốc va chạm sau mốc được bắn.
- Làm chậm tốc đánh kéo dài phần hồi đòn còn lại theo tốc độ đang áp dụng. Làm chậm di chuyển tác động riêng lên tốc độ di chuyển. Choáng chặn di chuyển và mở đòn mới. Hồi đòn vẫn chạy khi choáng và đạn đã bắn có thể va chạm. Trúng lại cùng hiệu ứng làm mới thời hạn. Các tỷ lệ cùng loại không cộng dồn.
- Trạng thái HP và hiệu ứng chỉ tồn tại trong trận. Sao chưa tham gia công thức cân bằng thử. Tiến tới trong tầm, đổi mục tiêu, hoạt ảnh bay và trình bày đòn trúng là phần tích hợp của bộ điều khiển trận theo GDB.

[Mã danh mục](../../Assets/Scripts/Gameplay/Dragons/CommonDragonCatalog.cs) · [Mã chiến đấu](../../Assets/Scripts/Gameplay/Dragons/CommonDragonCombat.cs) · [Kiểm thử](TESTING.md#common-combat-001--bộ-rồng-phổ-biến) · [Handoff](../Handoffs/COMMON-COMBAT-001.md)
