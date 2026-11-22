# Hiện trạng prototype và độ tương thích

Audit tại `1b533a8998d59f5e373ef9aef191bf654c2e5aac`. Xem [ma trận từng quy tắc](DESIGN-TRACEABILITY.md) và [testing evidence](TESTING.md).

| Phạm vi | Thiết kế và độ tương thích quan sát được |
| --- | --- |
| Công trình Đảo 1 | Các quy tắc xây APPROVED khớp tĩnh về bốn ô, tối đa hai công trình cùng loại, bảng giá và LV30. Sản lượng, chu kỳ, giá nâng cấp và dữ liệu seed vẫn là PROVISIONAL. |
| Bố cục và môi trường | Có scene Đảo 1, biển ĐẤT TRỐNG, trứng và môi trường nước/ngày đêm. Chưa đối chiếu tỷ lệ/vị trí với bản hình đã duyệt. Ngày đêm đang PROVISIONAL. Chưa có tương tác khúc gỗ hay rồng đi qua ô xây. |
| Lai và ấp | Prototype có Baby trực tiếp, hiển thị bán/xác nhận, chúc phúc một lần và trưởng thành +1★ với trần 30★. Luồng sử dụng deck, túi, ví và tài nguyên riêng trong phiên. Trần LV12 hiện khớp [Quyết định ngày 22-11-2026](BREEDING-LIFE-2026-11-22.md). Chưa có thuộc tính/thừa kế nguyên tố, nguyên liệu lai theo nhóm sao hoặc thả thức ăn trên đảo. |
| Tiến triển bản thử | Đột phá, hạng, thuốc, mảnh và bonus ấp là PROVISIONAL. Tài liệu baseline chưa chốt các thông số này. |
| Quản lý rồng | Thiếu danh tính/roster bền vững, sức chứa 6→9, quản lý rồng trên đảo, túi↔đảo, đói, đổi tên, thông tin, ngọc và Champion. Lồng ấp và túi demo tồn tại một phần. |
| Combat | Thiếu đội hình, trận PvE/PvP, lôi đài, triệu hồi, hồi sinh, Champion mượn, trụ, kỹ năng hỗ trợ, AI ba tuyến, đạn/cầu lửa, sát thương, death và vòng kết quả. |
| Fire Rig và animation | Thiếu rig/Animator/clip cho vòng chơi, trạng thái Baby/Adult trên đảo, Expressive Attack, điểm phóng và death VFX. Hình và hiệu ứng lai demo phục vụ luồng khác. |
| Lưu | JSON trong `PlayerPrefs` cho tài nguyên và ô xây. Chưa thấy hệ save rồng, dữ liệu trận, tệp tạm hay .bak/migration được Roadmap nhắc đến. |
