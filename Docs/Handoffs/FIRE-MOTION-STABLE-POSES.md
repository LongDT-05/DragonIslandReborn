# FIRE-MOTION-STABLE-POSES

## Task ID
FIRE-MOTION-STABLE-POSES

## Owner
Integration

## Target agent
Chủ dự án và Gemini trên Antigravity.

## Base commit
9575e6f6685de86fd20610007264fc6f74677501

## Status
READY

## Dependencies
Ảnh từ Unity sau [PR #26](https://github.com/LongDT-05/DragonIslandReborn/pull/26) xác nhận còn lỗi sau gáy và báo xé hình khi nội suy. Gói nguồn Motion Demo và prefab Recovery đã có trên main.

## Changed files
Renderer và kiểm thử Motion Recovery, atlas Adult Hungry và pipeline xuất, tài liệu GDD. Gỡ shader và dữ liệu flow có thể tái tạo từ các commit trước.

## Shared interfaces
Ngoại lệ giới hạn technical art Rồng Lửa theo [FIRE-MOTION-RECOVERY](FIRE-MOTION-RECOVERY.md#shared-interfaces). Giữ Shared contract, các prefab, rig, nguyên liệu ảnh nguồn và cue gameplay.

## Gameplay constraints
Giữ điểm phóng, thời gian, VFX đói và quy tắc của Baby/Adult. Không đổi tốc độ di chuyển hay tấn công.

## UI/animation/VFX requirements
Preview phát sprite hoàn chỉnh ở từng mốc. Walk/Fly còn nhịp pose gốc. Kiểm bốn pose Adult Hungry, cả hai hướng và so vùng gáy với ảnh trước/sau.

## Acceptance criteria
Renderer không thể kéo xé pixel từ pose khác hoặc chồng hai silhouette. Mảng opaque trong khe giữa gáy và cánh không còn ở bốn pose Hungry. Mốc nhả trỏ cùng pose 4.

## Test results
Áp dụng `sprite-animation-pipeline` và `unity-tests`. Kiểm alpha theo tọa độ và RGBA trên atlas, tái tạo dữ liệu PNG, compile runtime và giữ runner batch cho Unity. [Testing](../GDD/TESTING.md#fire-motion-stable-poses)

## Known issues
Chưa kiểm GPU hoặc Play Mode trên máy này. Đổi tư thế giữa các frame vẽ sẵn của Adult vẫn có thể thấy ở Walk/Fly.

## Next actions
Kiểm Preview trên 6000.3.28f1 với Hungry, Walk và Fly ở hai hướng. Giữ log batch và ảnh ở pha sai nếu còn lỗi.
