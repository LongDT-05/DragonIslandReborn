# LIFE-001 · Tầng Sinh Mệnh và báo giá ấp

## Task ID
LIFE-001

## Owner
Codex

## Target agent
Gemini và nhóm gameplay

## Base commit
a1e861a93476b3063cadcc9252467a3ac0ac3dca

## Status
READY

## Dependencies
[GDB-003, luật hiện hành](../GDD/BREEDING-LIFE-2026-11-22.md), [GDB-006](GDB-006.md), [GDB-008](GDB-008.md), [FOOD-001](FOOD-001.md). Kiểm thử theo skill unity-tests của GameDev-Knowledge ở 299837c7d56583e1301eb88739e11ce2f71bd394.

## Changed files
Gameplay Dragons, kiểm thử, Living GDD và handoff.

## Shared interfaces
Phạm vi là API nội bộ gameplay và lưu hồ sơ. Composition gọi `UnityDragonRoster.OpenLifeTower()` và `OpenFoodBoat(playerLevel, ownsSkin)`. `LifeTower.Read()` trả revision, level, XP, kho, rank, giá mốc kế tiếp, số lồng và mức giảm theo điểm cơ bản (100 = 1%). Thao tác gửi revision rồi tải snapshot mới. Báo giá ấp đọc cùng hồ sơ tại thời điểm giao dịch. UI, scene và ví event vẫn thuộc phần tích hợp.

## Gameplay constraints
Đột phá I cần 50 Bụi Tiên và 1 Đá Đột Phá. Rank II và III mở lồng 2 và 3. Giảm số kẹo chỉ áp vào Bòn Bon. Chỉ cấp nguyên liệu Đột phá bằng reward event exchange hoặc achievement từ gameplay có thẩm quyền, dùng cùng GUID khi giao dịch thử lại.

## UI/animation/VFX requirements
Hiển thị Tầng Sinh Mệnh từ snapshot. Gọi UseMedicine hoặc BreakThrough với revision mới nhất. Sau giao dịch áp snapshot mới cho số lồng, mốc giảm và báo giá ở cả hai dòng. Kho vật phẩm và nguồn đổi event/thành tựu cần adapter gọi đúng API.

## Acceptance criteria
Thuốc Tiên 20/100/500/2.000 EXP. Rank I tốn đúng hai nguyên liệu. Kiểm tra lưu/tải, từ chối quyền cũ, giảm 20,5% thời gian tại cấp 70 rank III, hẹn giờ và nhận Adult đúng một lần.

## Test results
LIFE-001, FOOD-001 và DRAGON-001 mỗi bộ đạt 4/4 nhóm trên .NET 8. C# runtime netstandard2.1 với API tham chiếu Unity đạt 0 lỗi, 0 cảnh báo. [Runbook](../GDD/TESTING.md#life-001--tầng-sinh-mệnh-và-ấp-rồng)

## Known issues
EXP, giá các mốc thử và đường giảm cơ bản dùng cấu hình ghi trong Living GDD. Chưa chạy Editor 6000.3.28f1. Prototype OnGUI còn dữ liệu phiên của mình.

## Next actions
Gemini chạy runner LIFE-001 trong Unity, sau đó tích hợp bảng và màn ấp vào composition. Adapter event và thành tựu gọi GrantBreakthroughReward với GUID bền vững.
