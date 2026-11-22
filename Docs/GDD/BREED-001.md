# BREED-001 · Giao dịch Lai Rồng

**Trạng thái IN DEVELOPMENT.** Gameplay và dữ liệu lưu đã có trong commit `7d714a742c7a0af2111854f77df2b9b188cd8233`. Luật hiện hành theo [GDB §5–6](GAME-DESIGN-BIBLE-v1.0.md#5-hệ-thống-rồng) và [quyết định 22-11-2026](BREEDING-LIFE-2026-11-22.md). Áp dụng đính chính 12 cấp và cho phép Baby đơn hoặc song hệ. Trường hợp nâng cấp trứng đã cấp quyền được lưu từ LV1 đến LV12.

## Gameplay đã triển khai

- Báo giá dựa trên hai ID Adult sở hữu khác nhau, kể cả cùng loài, cùng hệ hoặc ở trong túi. Danh mục kết quả lọc theo hệ kế thừa và loại loài Event khỏi kết quả. Loài Event vẫn hợp lệ làm bố mẹ. Danh mục thử chỉ gồm năm loài Phổ biến. Loài lai song hệ dùng các dòng danh mục được cung cấp cho gameplay. [BreedingRules](../../Assets/Scripts/Gameplay/Dragons/BreedingRules.cs)
- Gameplay trừ một loại nguyên liệu theo báo giá và sinh Baby trực tiếp trong Túi trong cùng lần ghi. Kiểm tra lại revision, bố mẹ, bảng kết quả và số dư tại thời điểm xác nhận. Từ chối báo giá cũ, thiếu vật liệu hoặc danh mục thiếu kết quả mà không trừ nguyên liệu. Operation ID đã ghi chặn tạo rồng hoặc trừ tài nguyên lặp lại sau khi mở hồ sơ. [DragonBreeding](../../Assets/Scripts/Gameplay/Dragons/DragonBreeding.cs)
- Giá chúc phúc lấy từ số sao thực tế của Baby. Lệnh có xác nhận giá, kiểm tra đủ Huyền Tinh và lưu tăng đúng một sao một lần. Khi chưa có biểu giá, lệnh trả `UpgradeNotAuthorized`. Thu ấp tiếp tục dùng Food Boat. Baby giữ ID, hệ thứ hai và trạng thái chúc phúc qua đổi tên, chuyển vị trí, nuôi, ấp và trưởng thành. [DragonRoster](../../Assets/Scripts/Gameplay/Dragons/DragonRoster.cs)
- Schema v4 lưu cấp trứng, kho nguyên liệu và ID giao dịch. Save v1–v3 vào với kho lai trống và trứng LV1. Rồng, Champion, Thuyền Thức Ăn, lồng ấp và Tầng Sinh Mệnh hiện hữu giữ nguyên dữ liệu. Hồ sơ cũ được giữ ở bản backup trong lần ghi nâng schema đầu tiên. [DragonRosterStore](../../Assets/Scripts/Gameplay/Dragons/DragonRosterStore.cs)

## Cân bằng và tích hợp đang mở

- Bảng sao, xác suất, phép nội suy phí và trọng số năm loài trong `CreatePlaytest()` là **PROPOSED**. Tính phí thử theo sao cao nhất có thể ra ở lượt lai. Ví dụ trứng đủ cấp, 13★ × 24★ ra báo giá 580 Thạch Anh. Khớp mốc mẫu 30★ × 30★ ở LV12 là 1.000 Hồng Ngọc. Chờ danh mục loài ngoài Phổ biến, trọng số kế thừa chính thức và chính sách chúc phúc Baby ở biên sao cao hoặc đã nuôi. [Bảng đề xuất](BREEDING-LIFE-2026-11-22.md#sao-baby-và-phí-lai--proposed)
- Giá Huyền Tinh, giá bán Baby và kinh tế nâng trứng còn mở. Bán Baby, thanh toán nâng trứng và nhập nguyên liệu từ ví đảo cần giao dịch kinh tế dùng chung. Kho lai v4 nhận tài nguyên qua lệnh gameplay đã cấp quyền. PlayerPrefs của prototype tiếp tục giữ ví đảo hiện có. Nối giao diện, ví và scene chờ phối hợp Shared.

[Xem kết quả kiểm thử](TESTING.md#breed-001--giao-dịch-lai-rồng) · [Handoff cho Gemini](../Handoffs/BREED-001.md)
