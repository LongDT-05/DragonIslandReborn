# FIRE-MOTION-CLEAN-SILHOUETTE

## Task ID
FIRE-MOTION-CLEAN-SILHOUETTE

## Owner
Integration

## Target agent
Chủ dự án và Gemini trên Antigravity.

## Base commit
9bbf986dd7d20a1d7e5947a9fe1691621952374e

## Status
READY

## Dependencies
FIRE-MOTION-SMOOTHING đã merge ở [PR #25](https://github.com/LongDT-05/DragonIslandReborn/pull/25). Chủ dự án cung cấp ảnh phản hồi Unity có bóng chồng và đốm đỏ sau gáy. Nguồn atlas từ gói Motion Demo.

## Changed files
Shader PoseInterpolation, atlas màu Adult và atlas displacement liên quan, hai công cụ tái tạo, Living GDD và bằng chứng kiểm thử.

## Shared interfaces
Áp dụng ngoại lệ technical art riêng cho Rồng Lửa theo [handoff gốc](FIRE-MOTION-RECOVERY.md#shared-interfaces). Giữ schema Shared, rig, prefab và atlas metadata. Shader dùng cùng binding.

## Gameplay constraints
Giữ timing, các điểm neo pose và cue, gồm điểm nhả 0,60 giây. Gameplay vẫn sở hữu kết quả va chạm.

## UI/animation/VFX requirements
Mỗi khung chỉ lấy mẫu màu từ một pose, có chuyển động UV. Hạ độ biến dạng khi hai hướng flow không khớp. Atlas Adult làm sạch alpha của matte theo swatch trong vùng gáy, cùng vài cụm alpha nhỏ tách rời.

## Acceptance criteria
Walk và Fly không còn chân/cánh bán trong suốt chồng nhau. Kiểm đốm gáy ở Walk, Idle, Hungry và Eat, cả hai hướng. Giữ màu gốc và kiểm vùng gáy/cánh ở pose trung gian để phát hiện lẹm nét. Kiểm lại Attack ở tốc độ chậm.

## Test results
Mẫu hai silhouette tách rời chỉ hiện một nguồn ở các pha thử. Đối chiếu RGB, vị trí, kênh alpha và tái lập build bằng OpenCV 4.11/Pillow 13.0. [Living GDD](../GDD/FIRE-MOTION-RECOVERY.md#giữ-một-silhouette-khi-nội-suy) · [Testing](../GDD/TESTING.md#fire-motion-clean-silhouette)

## Known issues
Chưa chạy Unity trên máy này. Chỗ một phần cánh bị che/lộ nhanh có thể đổi đường viền tại độ giữa vì hai pose nguồn khác hình học.

## Next actions
Mở Motion Recovery Preview và kiểm ca trên Unity 6000.3.28f1. Nếu còn đốm, ghi lứa, state, hướng và pha để đối chiếu atlas cụ thể.
