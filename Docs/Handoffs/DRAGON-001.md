# DRAGON-001 · Hồ sơ rồng và lưu bền vững

## Task ID
DRAGON-001

## Owner
Codex

## Target agent
Gemini trên Antigravity

## Base commit
04973c4d99657df2391985b839eb8297095e5bb1

## Status
READY

## Dependencies
[GDB v1.0](../GDD/GAME-DESIGN-BIBLE-v1.0.md), [GDB-002](../GDD/GDB-002-BASELINE.md), [kết quả Gemini đã merge ở PR #5](https://github.com/LongDT-05/DragonIslandReborn/pull/5). Batch và Play Mode baseline đều đạt 4/4 trên commit `7605952`. Đã đối chiếu skill `unity-tests` với GameDev-Knowledge `299837c7d56583e1301eb88739e11ce2f71bd394`.

## Changed files
`Assets/Scripts/Gameplay/Dragons/` thêm gameplay và lưu trữ với metadata. `Assets/Tests/` thêm bốn nhóm kiểm thử và menu chạy batch. `Docs/GDD/` cập nhật gate, trạng thái, traceability, changelog và bằng chứng.

## Shared interfaces
Hai metadata thư mục cha `Assets/Scripts.meta` và `Assets/Scripts/Gameplay.meta` tạo cây đường dẫn đã mô tả trong [ownership](../OWNERSHIP.md). Chúng chỉ cấp GUID thư mục, không đổi binding. API trong PR là nội bộ gameplay. Quyết định phối hợp ghi trong [GDB-001](GDB-001.md#shared-interfaces) dành Contracts, adapter, scene/prefab và UI chính thức cho task tích hợp. Adapter đó cần chuyển từ intent có operation ID và revision sang giao dịch gameplay, đọc snapshot sau khi commit và xử lý lỗi đọc hoặc ghi. Tên file và schema lưu ở [DRAGON-001](../GDD/DRAGON-001-DESIGN.md#lát-cắt-1--đã-triển-khai).

## Gameplay constraints
Sức chứa 6–9 riêng với bốn ô công trình. Champion và ứng viên đội hình phải là Adult. Adult trong túi vẫn nằm trong danh sách. Cất từ đảo cần chính sách đói xác nhận; thiếu chính sách thì lệnh bị từ chối. Nâng sức chứa chỉ nhận tín hiệu từ gameplay đã cấp quyền; UI và giá nâng khúc gỗ nằm ngoài lát cắt.

## UI/animation/VFX requirements
Để chuẩn bị UI, dùng mock dựa trên `Revision`, trạng thái Túi/Đảo, thông tin loài/hệ, tên, sao, stage, Champion và sức chứa. Hiển thị lỗi lệnh từ snapshot mới nhất. Tích hợp lifecycle, UI Toolkit, art và cue nằm trong task Shared tiếp theo theo quyết định ở GDB-001.

## Acceptance criteria
Cùng ID sau đổi tên, đổi vị trí và reload. Giới hạn 6–9, chặn ghi lặp hoặc stale, Champion và đội Adult đúng, fixture công trình giữ nguyên, file lỗi và version lạ giữ nguyên, backup đọc được. Sau checkout chạy menu kiểm tra hoặc batch và thu log trên Unity 6000.3.28f1.

## Test results
Xem [Testing](../GDD/TESTING.md#dragon-001--hồ-sơ-rồng). Bốn nhóm .NET đạt, compile tương thích API trên bộ tham chiếu Unity đạt. Unity Editor, Player và kiểm tra trên Windows đang chờ Gemini.

## Known issues
Lát cắt một quản lý Đảo 1. Lồng ấp, điều kiện đói chính thức, giá và UI khúc gỗ, nối luồng lai/ấp hiện tại và replay operation ID xuyên phiên thuộc các lát tiếp theo. File hỏng yêu cầu phục hồi có chủ đích; backup chỉ mở để đọc.

## Next actions
Gemini checkout HEAD của PR. Chạy `DragonIslandReborn.DragonRosterValidation.RunBatch` và chạy lại GDB-002 trên Unity 6000.3.28f1 bằng profile thử. Trả SHA, phiên bản, mã thoát và các marker trong log. Xác nhận cách thể hiện lỗi `HungerNotMet`, `IslandFull` và `SaveUnavailable` khi review task tích hợp.
