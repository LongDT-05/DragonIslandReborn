# FIRE-MOTION-RECOVERY · Khôi phục Rồng Lửa Baby và Adult

## Task ID
FIRE-MOTION-RECOVERY

## Owner
Integration

## Target agent
Gemini trên Antigravity, hỗ trợ kiểm thử Unity và thu kết quả. Chủ dự án nghiệm thu hình ảnh.

## Base commit
cfd2fdc2de889cb5abcb12a9e7c6720cd9b81ad0

## Status
READY

## Dependencies
Main đã nhận FIRE-RIG-001 v8 từ PR #22 và COMMON-COMBAT-001 từ PR #19. FIRE-CONTRACT-001 chưa có handoff riêng, dùng `DragonPresentationContract.cs` đã merge. Nguồn do chủ dự án giao trong ZIP `Rong-Lua-Motion-Demo-Source-Handoff.zip`. Đối chiếu repo và hai cổng QA v8 đã được ghi ở [FIRE-RIG-001](FIRE-RIG-001.md). Tài liệu nguồn, kết quả từng hướng và minh họa lập lại ở [Living GDD](../GDD/FIRE-MOTION-RECOVERY.md).

## Changed files
`Assets/Art/Dragons/Fire/MotionRecovery/` gồm atlas, manifest, prefab variant, sprite playback và Editor QA. `Assets/Art/Dragons/Fire/Scripts/` thêm đường dàn dựng và VFX preview opt-in. `Tools/ArtSources/FireDragon/pack_motion_recovery.py` tạo atlas và ảnh đối chiếu. Living GDD, ma trận, backlog, changelog và bằng chứng cập nhật cùng PR.

## Shared interfaces
Chủ dự án trực tiếp cho phép Codex tiếp quản riêng technical art Rồng Lửa trong chỉ thị **Fire Dragon Technical Art Takeover** ngày 22-11-2026, mục 1 và 12. Giao trong branch `integration/fire-dragon-motion-recovery`. `IDragonRigPresenter` và schema Shared hiện tại được tái sử dụng nguyên vẹn. Prefab variant giữ prefab gốc làm nguồn. Vai trò miệng theo pose được tra bằng `TryGetSocketWorldPose`. Gameplay hoặc adapter có thể dùng `FireMotionProjectileVisual.Present` với transform của đạn thật và hit đã xác nhận. Bản cũ vẫn có tác dụng khi chọn prefab v8. Quyền phối hợp với các loài khác và UI tiếp tục theo [ownership](../OWNERSHIP.md).

## Gameplay constraints
GDB §5.1, §9.1–9.5. Baby không nhận cue combat, Adult bay khi chiến đấu, một cầu lửa/đích mỗi lượt. Presenter chỉ phản ánh snapshot mới nhất và phase của OperationId. Mốc 0,60/1,05 giây là mốc hình ảnh web. Sát thương và hồi sinh chỉ đến từ gameplay.

## UI/animation/VFX requirements
Unity menu **Dragon Island → Fire Dragon → Open Motion Recovery Preview** tạo bản scene riêng từ preview v8 và gắn hai biến thể. Play, xem Idle, Walk, Fly, Hungry, Eat, Rest, Sleep, Blink, Expressive Attack và Death, theo thứ tự lẫn ngắt giữa các pha. Dùng hai hướng, bật Slow và Swarm. Tua Attack ở 0,39, 0,60, 0,77, 1,08 giây, xác nhận ngọn cánh đổi pose và miệng trùng nơi bolt xuất hiện. Dùng góc nhìn cố định cho v8 và biến thể mới. Đặt thêm prefab trên bản sao kiểm thử của Island01 để đo kích thước ở camera thật. Khôi phục bằng cách chọn hai prefab rig v8 trong cùng checkout.

## Acceptance criteria
Gate A capture cùng camera, pose, nền và scale, kiểm tỷ lệ đầu/ngực/chân/cánh và các panel side-by-side, overlay, silhouette. Gate B kiểm khớp, méo texture, chân trượt, đuôi, mắt/sừng, đổi state, lật hướng và điểm phóng. Gate C ghi GIF/video 1,00× và 0,35× cho hai hướng. Gate D thu log batch, Play Mode preview, 1/9 cá thể độc lập, profiler CPU/GC/texture memory và đặt vào Đảo 1. Trận thật kiểm sau khi có vòng gameplay. Gate E chờ người dùng duyệt.

## Test results
`animation-rigging` và [ví dụ rig nhiều lớp](../GameDev-Knowledge/docs/examples/dragon-skeletal-animation.md) giữ binding/xương/clip cũ và áp dụng kiểm tra pose cực trị, cue lặp, đổi hướng. `sprite-animation-pipeline` và [kỹ thuật hình ảnh](../GameDev-Knowledge/docs/knowledge/visual-assets.md) giữ canvas/pivot, padding và timing phân đoạn. `game-asset-pipeline` và [hợp đồng asset](../GameDev-Knowledge/docs/knowledge/asset-pipeline.md) lưu nguồn, GUID, metadata và script tái lập với Pillow 13.0. `unity-project-baseline` xác nhận Unity 6000.3.28f1, built-in render pipeline, không thêm package. `unity-tests` dùng runner batch riêng của repo, kiểm exit code và marker. Kết xuất GIF dùng frame nguồn và Python vì bằng chứng yêu cầu pose tái lập được. C# runtime compile trên API tham chiếu, chưa chạy Unity tại Cloud. [Bằng chứng và lệnh batch](../GDD/TESTING.md#fire-motion-recovery--khôi-phục-rồng-lửa)

## Known issues
Hình đối chiếu và GIF ngoại tuyến là đầu ra atlas, có thêm phép chiếu bind v8, chưa có capture SpriteRenderer trong Unity. Đường aim dọc độc lập khi Adult dùng pose vẽ sẵn, blend chuyển state và chất lượng cực trị Baby cần xác nhận. Trên Đảo 1 chưa nối roster/transform và trận thật chưa có adapter sử dụng presenter. Preview dùng lại camera và bộ điều khiển kiểm thử của v8. Gate D/E đang mở.

## Next actions
Gemini chạy batch và thu log với SHA cùng phiên bản Unity. Xuất PNG/GIF 1,00× và 0,35× từ scene QA theo ca nêu trên. Báo các lỗi quan sát được bằng state, frame, hướng và capture. Chủ dự án xét chất lượng hình ảnh sau khi có capture Unity.
