# FOOD-001 · Gameplay Thuyền Thức Ăn và Ấp Rồng

## Task ID
FOOD-001

## Owner
Codex

## Target agent
Gemini

## Base commit
025166579eb8190bd1cf37f640c4e106ef6b83ed

## Status
READY

## Dependencies
[DRAGON-001, PR #6](https://github.com/LongDT-05/DragonIslandReborn/pull/6), GDB §5.2–5.3 và [quyết định 22-11-2026](../GDD/FOOD-001.md). Skill `unity-tests` tại GameDev-Knowledge `299837c7d56583e1301eb88739e11ce2f71bd394`.

## Changed files
`Assets/Scripts/Gameplay/Dragons/`, `Assets/Tests/` và Living GDD.

## Shared interfaces
Các điểm gọi hiện là API nội bộ gameplay. `UnityDragonRoster.OpenFoodBoat` nhận nguồn cấp player, số lồng đã mở, quyền dùng skin và cấu hình Tầng Sinh Mệnh. Cấp giảm dùng basis point, 100 tương đương 1%. Giữ nhánh trình bày theo [PR #7](https://github.com/LongDT-05/DragonIslandReborn/pull/7). Nối UI, ví và scene cần task Shared.

## Gameplay constraints
Chỉ cho ăn khi đói hoàn toàn. Bình chỉ dùng khi còn tiêu hóa. Xác nhận kẹo gắn với ID, loại kẹo và revision hiện tại. Báo giá ấp được tính lại trước khi trừ một loại kẹo. Giữ sao tối đa 30 và nhận trưởng thành đúng một lần.

## UI/animation/VFX requirements
Ba tab đọc `FoodBoat.Read` để đặt dấu tick cho từng lựa chọn. Bảng nâng cấp đọc `QuoteFoodUpgrade`. Kẹo dùng `PreviewCandy` và chỉ gọi `ConfirmCandy` sau khi đồng ý. Khi chọn Baby và lồng, hiển thị hai hàng từ `QuoteIncubation`, đưa nguyên báo giá vào `StartIncubation`. Dùng `DigestionRemaining`, `IncubationEnds`, `Stage` và cùng Dragon ID để hiển thị đồng hồ và chuyển pose. Khi revision cũ, lấy lại snapshot trước khi xác nhận. Hoãn nút mua thật tới khi có giao dịch ví đã nối.

## Acceptance criteria
Bốn nhóm test xác minh chọn tab/kho, mốc thông số, ăn/giảm tiêu hóa/xác nhận, hai giá ấp và nhận sau restart. Rà scene khi task tích hợp có wiring.

## Test results
.NET 8 đạt FOOD-001 4/4, DRAGON-001 4/4. Compile runtime với API tham chiếu Unity đạt. Xem [Testing](../GDD/TESTING.md#food-001--thuyền-thức-ăn-và-ấp-rồng). Unity 6000.3.28f1 chờ chạy.

## Known issues
Công thức tại cấp chưa có ảnh, ngưỡng trưởng thành và thời gian trên mỗi viên là thông số tạm tính. Vàng định kỳ và EXP hiển thị chưa trả về ví người chơi. Ví hiện tại vẫn lưu riêng qua PlayerPrefs.

## Next actions
Chạy batch `DragonIslandReborn.FoodBoatValidation.RunBatch` trên Unity 6000.3.28f1. Khi nối ví, thống nhất giao dịch nâng cấp và cách xử lý lỗi ghi. Khi nối UI, giữ logic tính giá và tiêu hao trong gameplay, dùng snapshot để giả lập tab và luồng xác nhận trước.
