# FIRE-MOTION-SMOOTHING · Làm mượt giữa pose

## Task ID
FIRE-MOTION-SMOOTHING

## Owner
Integration

## Target agent
Chủ dự án và Gemini trên Antigravity xác minh hình ảnh trong Unity.

## Base commit
aefa1a5f8b2dd65cec4b9de1a2c29eb9b698b5bc

## Status
READY

## Dependencies
[PR #24](https://github.com/LongDT-05/DragonIslandReborn/pull/24) và xác nhận của chủ dự án rằng scene preview đã chạy. Hướng xử lý theo [Motion Recovery](../GDD/FIRE-MOTION-RECOVERY.md).

## Changed files
`MotionRecovery` thêm shader và các atlas dịch chuyển. `FireMotionRecoveryVisual` áp dụng nội suy. `FireMotionRecoveryQA` kiểm tra timeline mở rộng. `pack_pose_flow.py` tái tạo atlas và xuất GIF đối chiếu.

## Shared interfaces
Giữ scope Integration technical art riêng Rồng Lửa do chủ dự án cấp trong [handoff gốc](FIRE-MOTION-RECOVERY.md#shared-interfaces). Giữ Shared contract, rig, prefab và ảnh nguồn đã duyệt. Các file mới chỉ tham gia trình bày.

## Gameplay constraints
Không thay đổi nhịp đánh, tốc độ di chuyển, sát thương, projectile hoặc luật Baby. Giữ mốc hình ảnh gốc 0,60 giây và pose điểm nhả. Độ cao mới được áp dụng riêng lên renderer.

## UI/animation/VFX requirements
Mở **Dragon Island → Fire Dragon → Open Motion Recovery Preview**. Kiểm bước đi, vòng bay và cú đánh ở 1× và 0,35×, hai hướng. So video và camera cùng tỷ lệ. Nhìn cánh ở đoạn 2→3 và 5→6 của Adult Fly. Cặp này đổi overlap mạnh nên chỉ nội suy 35 ms. Có thể thấy sai khác ở rìa khi khuất hoặc lộ mảng lớn. Chuyển giữa các clip khác nhau vẫn dùng pose gốc của state đích.

## Acceptance criteria
Các đoạn Walk/Fly có pose trung gian, vòng lặp giữ pha, điểm nhả đúng pose cũ, texture RGBA data không bị nén hoặc đổi gamma. Khi asset thiếu, pose tĩnh cũ vẫn vẽ. Unity cần so motion thực tế và Profiler với 9 rồng.

## Test results
Áp dụng `sprite-animation-pipeline`, `animation-rigging` và `unity-tests`. Nội suy hai chiều cùng pivot và timing, kiểm mép vòng cùng pose nhả. Dữ liệu tái tạo bằng OpenCV 4.11 và Pillow 13.0. C# và kiểm timing .NET đạt. GIF là trình bày ngoại tuyến. [Kết quả](../GDD/TESTING.md#fire-motion-smoothing--nội-suy-pose)

## Known issues
Chưa có Unity Editor trong Cloud nên shader và hiệu năng chưa được xác nhận trên GPU đích. Các lớp cánh có occlusion lớn cần quan sát trong Unity.

## Next actions
Chạy batch hiện có với Unity 6000.3.28f1 và ghi marker `FIRE-MOTION-RECOVERY PASS 3/3`. Kiểm Walk/Fly/Attack cùng capture tốc độ chậm ở cả hai hướng.
