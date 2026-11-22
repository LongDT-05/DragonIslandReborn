# BREED-001 · Giao dịch Lai Rồng

## Task ID
BREED-001

## Owner
Codex

## Target agent
Gemini trên Antigravity

## Base commit
28fd2abc52317057e8a8443246f5bcfa9c14560a

## Status
READY

## Dependencies
DRAGON-001, FOOD-001, LIFE-001 và GDB-009 đã merge. COMMON-COMBAT-001 đang ở PR #19, hai task độc lập. [Quyết định 22-11-2026](../GDD/BREEDING-LIFE-2026-11-22.md)

## Changed files
`Assets/Scripts/Gameplay/Dragons/` và `Assets/Tests/`, commit gameplay `7d714a742c7a0af2111854f77df2b9b188cd8233`. Living GDD, ma trận, backlog, changelog và Testing ghi luồng và giới hạn.

## Shared interfaces
Gameplay nội bộ mở qua `UnityDragonRoster.OpenBreeding`. `Read` cho cấp trứng, kho và revision. Dùng `Quote` để hiển thị phí, tỷ lệ sao và danh mục kết quả. `Breed` nhận báo giá cùng operation ID, xuất Baby ID sau khi commit. Cùng operation ID tại revision mới trả `NoChange`, còn revision cũ trả `StaleRevision`. `QuoteBlessing` và `Bless` dùng Baby ID và giá đã hiển thị. Trong lần nối sau, UI đọc lại snapshot sau lệnh và giữ ID trong cue. `GrantMaterial` và `ApplyAuthorizedEggUpgrade` dành cho gameplay đã cấp quyền. Chốt adapter Shared và ví đảo trước khi gọi từ scene.

## Gameplay constraints
Hai cá thể Adult bất kỳ đủ điều kiện về loài/hệ. Trứng LV12, Baby đơn hoặc song hệ, loài Event được làm bố mẹ, không xuất hiện trong bảng kết quả. Tiền lai trả trước, Huyền Tinh tính theo Baby. Thiết kế nguồn áp dụng bản cập nhật 22-11-2026 khi khác bản v1.0 hoặc mô tả lộ trình. [Living GDD](../GDD/BREED-001.md)

## UI/animation/VFX requirements
Khi nối scene, giữ luồng trình bày hiện tại và dùng báo giá từ gameplay. Chạy hiệu ứng kết quả dựa trên Baby ID sau lệnh thành công và đọc sao/hệ từ snapshot đã commit. Khi thiếu nguyên liệu hay báo giá cũ, hiển thị mã lỗi hoặc báo giá mới. Tín hiệu hình ảnh phục vụ nhân vật nào đọc theo ID do gameplay trả.

## Acceptance criteria
Ca cùng loài, cùng hệ, cha/mẹ Event, chặn trùng ID và Baby, thanh toán một lần, giá mẫu, reload, rollback lỗi ghi file, chúc phúc và ấp giữ đúng hệ, trần LV12.

## Test results
Dùng `project-knowledge` để chọn `unity-tests`, xác định Editor và package, chạy ca quyết định được với seed cố định, xác thực marker/mã thoát. Dùng runner Editor có sẵn thay cho framework ngoài vì manifest chưa khai Test Framework. .NET 8 đạt bốn nhóm BREED-001, ba bộ hồi quy đều 4/4. Compile C# 9 `netstandard2.1` đạt. Unity 6000.3.28f1 chưa chạy. [Lệnh và kết quả](../GDD/TESTING.md#breed-001--giao-dịch-lai-rồng)

## Known issues
Catalog thử gồm năm loài Phổ biến, chưa có bộ loài song hệ thật. Chờ giá Huyền Tinh và giá bán. Ví prototype lưu qua PlayerPrefs riêng. Nâng trứng hiện mới ghi nhận cấp khi gameplay đã cấp quyền. Chưa nối giá bán, giao dịch ví và scene.

## Next actions
Gemini chạy `DragonIslandReborn.DragonBreedingValidation.RunBatch` và trả SHA, phiên bản, exit code, marker và log. Codex và Gemini thống nhất adapter ví/scene sau khi rà nơi sở hữu tài nguyên. Chủ dự án cung cấp bảng loài, trọng số hoặc giá Huyền Tinh khi chốt cân bằng.
