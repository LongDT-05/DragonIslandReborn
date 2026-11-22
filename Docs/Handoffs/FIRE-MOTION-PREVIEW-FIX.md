# FIRE-MOTION-PREVIEW-FIX · Nạp prefab

## Task ID
FIRE-MOTION-PREVIEW-FIX

## Owner
Integration

## Target agent
Chủ dự án và Gemini trên Antigravity kiểm tra trên Unity.

## Base commit
ae97ae8b22b4eec2742650365795527537a1051e

## Status
READY

## Dependencies
FIRE-MOTION-RECOVERY đã merge qua [PR #23](https://github.com/LongDT-05/DragonIslandReborn/pull/23). Ảnh từ Unity local ghi `Missing real prefab variant for Adult`. Dùng skill `unity-tests` và runner đã có.

## Changed files
Hai prefab trong `MotionRecovery/Prefabs`, `FireMotionRecoveryQA.cs` và Living GDD.

## Shared interfaces
Cùng ngoại lệ technical art Rồng Lửa từ [FIRE-MOTION-RECOVERY](FIRE-MOTION-RECOVERY.md#shared-interfaces). Giữ GUID của cả hai prefab recovery và binding tới tài sản v8. Hai prefab đóng gói có cấu trúc root đầy đủ. Nếu prefab lỗi, menu nhờ Unity tái tạo từ prefab v8 và xác thực lại binding. Shared contract và prefab gốc giữ nguyên.

## Gameplay constraints
Điều kiện lứa và cue giữ theo GDB §5.1 và §9.5.

## UI/animation/VFX requirements
Chọn **Dragon Island → Fire Dragon → Open Motion Recovery Preview**. Hierarchy phải hiện scene `FireMotionRecoveryPreview`. Bấm Play để kiểm Idle và Attack Adult.

## Acceptance criteria
Cả hai prefab phải nạp đúng lứa, có Animator và component recovery. Menu mở preview thành công ở lần đầu và khi mở lại. Import hỏng có chẩn đoán nêu lứa và đường dẫn prefab nếu Unity không thể phục hồi.

## Test results
Đã đối chiếu cấu trúc root, fileID và GUID với prefab v8 và asset đã phát hành. Kiểm tra workflow dùng scope Integration. Chưa chạy Unity Editor trong Codex Cloud. [Kiểm thử](../GDD/TESTING.md#fire-motion-preview-fix--nạp-prefab)

## Known issues
Chưa có capture Unity sau hotfix. Visual QA, hiệu năng và wiring Đảo 1/trận vẫn theo hồ sơ Motion Recovery.

## Next actions
Chạy menu preview trên Unity 6000.3.28f1, kiểm tra scene mở đúng rồi bấm Play. Nếu còn lỗi, ghi dòng đỏ đầu tiên kèm stack trace.
