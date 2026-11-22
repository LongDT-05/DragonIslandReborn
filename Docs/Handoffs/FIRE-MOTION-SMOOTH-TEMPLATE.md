# FIRE-MOTION-SMOOTH-TEMPLATE · Mẫu Chuyển Động Mượt 60fps Tái Sử Dụng Cho Pose-Sheet Rồng

## Task ID
FIRE-MOTION-SMOOTH-TEMPLATE

## Owner
Gemini

## Target agent
Chủ dự án (nghiệm thu thẩm mỹ Gate 5) và Codex (đối chiếu để mở rộng mẫu sang Baby và các loài rồng tiếp theo)

## Base commit
b77b0dc7a08011b6b1a2aafc30433a77829bbbcf

## Status
READY

## Dependencies
- Kế thừa trực tiếp kỹ thuật pose-sheet ổn định trên `main` (`PR #27`, `FIRE-MOTION-STABLE-POSES.md`) — giữ 100% tạo hình vẽ tay Adult sắc nét, không dùng optical-flow warp pixel (tránh tuyệt đối chồng bóng và xé hình như PR #25–#26).
- Chủ dự án cho phép Gemini truy cập và nâng cấp độ mượt Rồng Lửa Adult theo đúng kỹ thuật pose-sheet hiện tại để làm **mẫu tái sử dụng** cho Baby và các loài rồng sau.
- **Kỹ năng `Docs/GameDev-Knowledge/` đã áp dụng:**
  - `animation-rigging` (`SKILL.md`, `docs/knowledge/visual-assets.md#animation-và-rigging`, `docs/examples/dragon-skeletal-animation.md`): áp dụng anticipation, follow-through, volume-preserving squash & stretch, arcs, critically-damped transitions và giữ bất biến `MouthSocket` / `transform.position`.
  - `sprite-animation-pipeline` (`SKILL.md`): giữ 1 sprite sắc nét trên mỗi frame (`Sprites/Default`), tránh trộn hai silhouette, khắc phục lỗi mất cache `Sprite.Create` khi Unity dọn tài nguyên lúc chuyển scene.
  - `game-asset-pipeline` (`SKILL.md`): không ghi đè bất kỳ atlas/GUID nguồn nào, tách rõ data profile khỏi renderer để tái sử dụng cho nhiều loài.
  - `unity-tests` (`SKILL.md`): kiểm định batch đầy đủ trên Unity `6000.3.28f1` kết hợp xuất bằng chứng Camera thực (Gate 1–3).

## Changed files
- **Module mới tái sử dụng (vùng Gemini):**
  - `Assets/Art/Dragons/Fire/MotionRecovery/DragonPoseMotionProfile.cs` (+ `.meta`): Cấu hình dữ liệu chuyển động 60fps theo từng trạng thái (`Idle, Walk, Fly, Hungry, Eat, Rest, Sleep, CombatFly, CombatAttack, Death`) độc lập với tên file ảnh, kèm preset mặc định cho cả `Adult` và `Baby` để nhân bản sang mọi loài rồng mới.
  - `Assets/Art/Dragons/Fire/MotionRecovery/DragonPoseMeshRenderer.cs` (+ `.meta`): Renderer lưới chia nhỏ `8×8` zero-GC (`Sprites/Default`, `MaterialPropertyBlock`) vẽ đúng **1 sprite hoàn chỉnh** mỗi khung hình (0% chồng bóng/xé hình), hỗ trợ khóa chân mặt đất (`GroundLocked` cho `v <= 0.08` giữ móng cố định tuyệt đối khi thở/nghiêng), sóng lướt khí động học phần đuôi khi bay, và hàm `EvaluateDeformedLocalPoint` giữ `MouthSocket` + hiệu ứng tụ lửa khóa chính xác từng pixel vào hàm rồng.
- **Nâng cấp tích hợp (vùng Gemini):**
  - `Assets/Art/Dragons/Fire/MotionRecovery/FireMotionRecoveryVisual.cs`: Tích hợp `DragonPoseMotionProfile` + `DragonPoseMeshRenderer`, lò xo chuyển trạng thái mượt (`SmoothDamp`), xung nhún vi mô theo nhịp đổi pose (`poseImpulse`), lò xo lật hướng trái/phải (`flipSquash`), nghiêng ngắm mục tiêu (`MaxAimPitchDeg`), và công tắc so sánh A/B trực tiếp `SmoothMotionEnabled`.
  - `Assets/Art/Dragons/Fire/MotionRecovery/FireMotionSheet.cs`: Sửa lỗi ẩn nghiêm trọng trong bản cũ — đánh dấu `HideFlags.DontUnloadUnusedAsset` và tự tái tạo `Sprite` nếu bị `Resources.UnloadUnusedAssets()` hủy khi chuyển scene.
  - `Assets/Art/Dragons/Fire/Scripts/FireDragonRigPresenter.cs`: Truyền `attackAimDirection` sang recovery, tạm tắt `Animator` 30 xương thừa khi recovery đang render (tiết kiệm CPU và khôi phục sạch khi tắt recovery), và đồng bộ co giãn/độ mờ/dịch X của bóng mặt đất 60fps theo độ cao bay thực tế.
  - `Assets/Art/Dragons/Fire/Scripts/FireDragonRigPreviewController.cs`: Thêm nút so sánh A/B 1 chạm **`Mượt 60fps: BẬT (Mẫu mới)` ↔ `TẮT (Gốc PR#27)`** ngay trong Play Mode Preview.
  - `Assets/Art/Dragons/Fire/MotionRecovery/Editor/FireMotionRecoveryQA.cs`: Bổ sung bộ kiểm định `ValidateSmoothMotionProfile()`, xác minh bất biến khóa chân `v==0`, đối xứng `MouthSocket` trái/phải `< 0.001`, tự khôi phục `Animator` khi tắt recovery, và lệnh `CaptureComparisonBatch` xuất khung hình so sánh trực tiếp từ Camera Unity.
- **Handoff:** `Docs/Handoffs/FIRE-MOTION-SMOOTH-TEMPLATE.md`, `Docs/HANDOFF.md`. Không chỉnh sửa bất kỳ tệp nào trong vùng sở hữu Codex (`Assets/Scripts/Gameplay/`, `Assets/Scripts/Core/`, `Assets/Tests/`, `Docs/GDD/`) hay prefab/atlas nguồn.

## Shared interfaces
- Giữ nguyên 100% `Assets/Scripts/Contracts/DragonPresentationContract.cs`, `IDragonRigPresenter`, toàn bộ GUID prefab/atlas và cấu trúc `catalog.json` của PR #27.
- Mọi thay đổi đều nằm trong `Assets/Art/Dragons/Fire/` (vùng Presentation của Gemini) và tuân thủ ngoại lệ nâng cấp độ mượt Rồng Lửa do chủ dự án trực tiếp cho phép.
- Cách tái sử dụng sang Baby (sau khi có pose sheet Baby sạch không thủng lỗ alpha) và 4 loài Common còn lại: mỗi loài chỉ cần cung cấp `catalog.json` + atlas pose sạch và dùng trực tiếp `DragonPoseMotionProfile` + `DragonPoseMeshRenderer` (hoặc tách hai file này lên `Assets/Art/Dragons/Shared/` khi mở rộng sang loài thứ hai).

## Gameplay constraints
- Không thay đổi timing nguồn của `catalog.json` (`release = 0.60s`, `impact = 1.05s`, chu kỳ Walk `0.76s`, Fly `0.85s`, Attack `1.32s`).
- Không thay đổi `transform.position` logic của gameplay; toàn bộ độ nhấc bay, lùi lấy đà và chồm bắn cầu lửa đều là trình bày thuần cục bộ trên `Body` con của `RigRoot`.
- Bảo toàn 100% luật Baby không có `CombatFly`/`CombatAttack`/`Death` và chống lặp `OperationId`.

## UI/animation/VFX requirements
- Mở Unity `6000.3.28f1` → menu **Dragon Island → Fire Dragon → Open Motion Recovery Preview** → bấm **Play**.
- Bấm nút **`Mượt 60fps: BẬT (Mẫu mới)` ↔ `TẮT (Gốc PR#27)`** để so sánh A/B trực tiếp ở cả tốc độ `1.0x` và `0.35x` (hai hướng Trái/Phải) trên các trạng thái:
  - **Idle / Rest / Sleep / Hungry:** Thở ngực mềm 60fps trong khi móng chân khóa chặt mặt đất (đặc biệt `Rest` và `Sleep` không còn đứng tượng bất động).
  - **Walk:** Nhịp nảy 2 bước/chu kỳ không lún đất + nghiêng đà thân trên + nhún tiếp đất.
  - **Fly / CombatFly:** Thân nâng rõ theo nhịp đập cánh xuống (`f2–f4`), nghiêng khí động học, sóng đuôi mềm, bóng mặt đất thu nhỏ/mờ mượt theo độ cao thực.
  - **Eat:** Nghiêng cúi gắp thịt + 3 nhịp nhai phồng má 60fps sinh động.
  - **CombatAttack:** Thu người tích lực + rung năng lượng (`0.20–0.39s`) → rướn gầm (`0.39–0.54s`) → chồm bắn cầu lửa đúng tại `MouthSocket` (`0.60s`) → giật lùi đàn hồi về `CombatFly`.
  - **Chuyển trạng thái & Đổi hướng Trái/Phải:** Chuyển mượt bằng lò xo cản tới hạn, không giật cứng.

## Acceptance criteria
1. Biên dịch 0 lỗi, 0 cảnh báo trên Unity `6000.3.28f1`; `FireMotionRecoveryQA.RunBatch` đạt `PASS 4/4` (`ExitCode=0`), `FireDragonRigQA.RunBatch` đạt `PASS 8/8`, cùng toàn bộ hồi quy gameplay/roster/economy đạt.
2. **Gate 1 (Tĩnh):** `adult_idle` render từ `DragonPoseMeshRenderer` (`Sprites/Default`) khớp tạo hình gốc với `Body-Only IoU = 0.9584`, `UnityAR = 1.046` vs `RefAR = 1.048` (sai lệch `< 0.2%`), 0% ghosting, 0% xé hình.
3. **Gate 2 & Gate 3 (Động):** Đạt đủ bằng chứng ảnh bảng cực trị và 2 tệp GIF so sánh song song Before (PR #27) vs After (Smooth 60fps) ở `1.0x` và `0.35x` trực tiếp từ Camera Unity `6000.3.28f1`.
4. **Gate 5:** Chờ chủ dự án nghiệm thu trong Unity Play Mode trước khi nhân rộng làm mẫu sang Baby và các loài rồng khác.

## Test results
- **Unity `6000.3.28f1 (8f082d2fe476)` trên Windows 11 x64:**
  - `FireMotionRecoveryQA.RunBatch`: **`ExitCode=0` — `FIRE-MOTION-RECOVERY PASS 4/4`** (`SHEETS`, `POSE TIMING`, `SMOOTH PROFILE`, `VARIANTS`).
  - `FireMotionRecoveryQA.CaptureComparisonBatch`: **`ExitCode=0` — `FIRE-MOTION-SMOOTH CAPTURE PASS`** (xuất 198 khung hình A/B + Gate 1/2/3 trực tiếp từ Camera Unity; Gate 1 `Body-Only IoU = 0.9584`, `RefAR = 1.048`, `UnityAR = 1.046`).
  - `FireDragonRigQA.RunBatch`: **`FIRE-RIG-001 QA PASS 8/8`** (xác minh đường fallback v8 giữ nguyên vẹn).
  - Hồi quy Gameplay & Economy trên Unity `6000.3.28f1`:
    - `DragonRosterValidation.RunBatch`: **`ExitCode=0` — `DRAGON-001 PASS 4/4`**
    - `GameplayBaseline.RunBatch`: **`ExitCode=0` — `GDB-002 PASS 4/4`**
    - `IslandSceneMenu.CheckEconomy`: **`ExitCode=0` — `Kiểm tra bảng giá, xác suất và sức chứa công trình đạt.`**

## Known issues
- Bản mẫu 60fps làm tăng rõ rệt độ sống động, độ mượt chuyển pha, trọng lượng bước đi, lực nâng cánh và cảm giác bắn lửa mà **không xé hình**, nhưng do nguồn Adult vẫn chỉ có **4 pose Walk** và **8 pose Fly**, khi tua rất chậm (`0.35x`) mắt vẫn nhận ra bước nhảy đổi hình của chân/cánh giữa các pose gốc.
- Bộ atlas `baby_*.png` hiện có trên `main` đang bị thủng lỗ trắng sau cánh/đuôi/chân từ nguồn `FireRig46` nên chưa sẵn sàng làm mẫu Baby sạch; khi chủ dự án duyệt xong mẫu Adult này, bước tiếp theo là tạo bộ pose sheet Baby sạch (hoặc vẽ bù phần thân dưới cánh/chân) rồi gắn ngay `DragonPoseMotionProfile` + `DragonPoseMeshRenderer`.
- Hai tệp `Assets/Art/Dragons/Fire/MotionRecovery/FireMotionRecoveryPreview.unity` (+ `.meta`) do Unity tự sinh cục bộ không đưa vào commit để giữ PR gọn.

## Next actions
- **Chủ dự án (Gate 5):**
  1. Xem bảng Gate 1–2 và 2 GIF so sánh song song (`1.0x` và `0.35x`) trong báo cáo đính kèm.
  2. Mở Unity `6000.3.28f1` → **Dragon Island → Fire Dragon → Open Motion Recovery Preview** → Play và bấm nút **`Mượt 60fps: BẬT / TẮT`** để kiểm tra trực tiếp trên Adult.
  3. Xác nhận nếu đạt chuẩn mẫu để triển khai áp dụng sang **Baby** (sửa bộ pose Baby sạch) và tách hai module `DragonPoseMotionProfile` / `DragonPoseMeshRenderer` thành khung chuẩn cho các loài rồng tiếp theo.
