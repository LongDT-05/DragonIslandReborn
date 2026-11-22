# Handoff · Bộ rồng phổ biến

## Task ID
COMMON-COMBAT-001

## Owner
Codex

## Target agent
Gemini

## Base commit
38bd96c81bcf695ccfe61734d445eca182852156

## Status
READY

## Dependencies
DRAGON-001 cung cấp ID và phân loại Adult. FIRE-RIG-001 có hợp đồng trình bày đã duyệt cho Rồng Lửa. [Luật chiến đấu trong GDB](../GDD/GAME-DESIGN-BIBLE-v1.0.md#8-ai-chiến-đấu-ba-tuyến)

## Changed files
`Assets/Scripts/Gameplay/Dragons/CommonDragonCatalog.cs`, `Assets/Scripts/Gameplay/Dragons/CommonDragonCombat.cs`, hai runner mới dưới `Assets/Tests/` cùng `.meta`, Living GDD, changelog và kiểm thử.

## Shared interfaces
`CommonDragonCombat` là logic nội bộ. Bộ điều khiển trận sau này đưa hồ sơ Adult vào `Deploy`, gửi khoảng cách tại `TryBeginAttack`, và báo va chạm hoặc hụt cho `ResolveAttack` bằng đối tượng `Attack` của lần bắn tương ứng. `TryRead` cung cấp HP, tỷ lệ tốc độ, trạng thái choáng và khả năng mở đòn. Tham số thời gian là mili giây từ đầu trận, theo thứ tự không giảm. Việc nối với `DragonPresentationContract` cần task tích hợp riêng.

## Gameplay constraints
Baby bị từ chối. Cây làm chậm tốc đánh, Sấm gây choáng, Băng làm chậm di chuyển. Rồng Lửa bay tuyến sau và có một mục tiêu trên mỗi đòn cầu lửa. HP và thời lượng kỹ năng chưa được chốt bằng số. [Living GDD](../GDD/COMMON-COMBAT-001.md)

## UI/animation/VFX requirements
Rồng Lửa dùng rig và tín hiệu đã duyệt. Trình bày HP và trạng thái dựa vào snapshot. Thời điểm đạn chạm do bộ điều khiển trận gửi cho gameplay. Khi bổ sung di chuyển, giữ luật bay của Rồng Lửa và luật chỉ tiến để vào tầm theo GDB.

## Acceptance criteria
Runner xác nhận năm hồ sơ, chỉ Adult tham chiến, mỗi đòn trúng tính một lần, né/hụt không mất máu, HP dừng ở 0, ba hiệu ứng áp dụng và hết đúng thời hạn.

## Test results
.NET 8 đạt COMMON-COMBAT-001, DRAGON-001, FOOD-001 và LIFE-001, mỗi suite 4/4. Runtime `netstandard2.1` compile với 0 lỗi và 0 cảnh báo. Unity 6000.3.28f1 chưa có bằng chứng chạy. [Lệnh Editor và kiểm thử](../GDD/TESTING.md#common-combat-001--bộ-rồng-phổ-biến)

## Known issues
Ảnh cung cấp thanh chỉ số, phần HP gốc và quan hệ HP với sao chưa có số xác nhận. Scene trận, AI và visual tích hợp đang chờ task tiếp theo.

## Next actions
Gemini chạy runner bằng Unity và ghi marker, exit code và phiên bản Editor vào kết quả tích hợp. Codex đối chiếu bảng HP gốc khi có dữ liệu và phối hợp hợp đồng nối trận.
