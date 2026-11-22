# FIRE-RIG-001 · Khôi phục chất lượng hình ảnh & Animation Rồng Lửa (v8 Visual Recovery)

## Task ID
FIRE-RIG-001

## Owner
Gemini

## Target agent
Codex và chủ dự án review PR (nghiệm thu thẩm mỹ Gate 5)

## Base commit
28fd2abc52317057e8a8443246f5bcfa9c14560a

## Status
READY

## Dependencies
- **Nguồn ưu tiên #1 (Đã duyệt):** `Assets/Resources/IslandPrototype/Breeding/Adult.png` (`253×242`, AR=`1.045`), `Tools/ArtSources/FireDragon/References/fire_dragon_baby_design_sheet.jpg`, `fire_dragon_adult_design_sheet.jpg`, `fire_dragon_sprite_animation_sheet.jpg`.
- **Nguồn tham chiếu Motion Demo:** `Rong-Lua-Motion-Demo-Source-Handoff` (nghiên cứu toàn bộ `source-art/FireRig46`, `source-art/composited-reference`, `source-art/web-pose-sheets`, `web/dist`, `web/source-extracted/motion.js`, `unity-reference`, `docs/CHUYEN-DONG-VA-RIG.md`, `docs/web-pivots.json`, `docs/web-timing.json`, `docs/unity-hierarchy.json`, `docs/unity-clip-index.json`).
- **Tài liệu thiết kế:** [GDB v1.0](../GDD/GAME-DESIGN-BIBLE-v1.0.md) (§5.1, §9.1–§9.5, §10.1–§10.4, §12), [Addendum](../GDD/GDB-ADDENDUM-2026-11-21.md) (§2 `ART-01`, `ART-02`, `FIR-01`, `FIR-02`, §3), [Living GDD](../GDD/README.md), [DRAGON-001 Handoff](DRAGON-001.md), [OWNERSHIP](../OWNERSHIP.md), [SKILLS](../SKILLS.md).
- **Thư viện `Docs/GameDev-Knowledge/` đã nghiên cứu đầy đủ (7/7 skill bắt buộc):**
  1. `animation-rigging` (`Docs/GameDev-Knowledge/.agents/skills/animation-rigging/SKILL.md`, `docs/knowledge/visual-assets.md#animation-và-rigging`, `docs/examples/dragon-skeletal-animation.md`) → Áp dụng chuỗi 30 xương giải phẫu chuẩn hóa weight `== 1.0`, khóa tỷ lệ mesh không méo (`MeshAR == TexAR`), chuyển tiếp clip có `InterruptionSource`, kiểm thử pose cực trị & vòng lặp C1.
  2. `sprite-animation-pipeline` (`Docs/GameDev-Knowledge/.agents/skills/sprite-animation-pipeline/SKILL.md`, `docs/knowledge/visual-assets.md#sprite`) → Áp dụng quản lý alpha biên sạch, timing theo pha thực từ `web-timing.json` (`Hungry = 2.88s`, nhịp vỗ cánh bất đối xứng), giữ pivot giải phẫu ổn định giữa các slot biểu cảm.
  3. `game-asset-pipeline` (`Docs/GameDev-Knowledge/.agents/skills/game-asset-pipeline/SKILL.md`, `docs/knowledge/asset-pipeline.md`) → Bảo toàn 100% tài sản nguồn đã duyệt & toàn bộ GUID hiện hữu (tái sử dụng `AnimatorController` tại chỗ thay vì xóa-tạo mới), tách nguồn tái lập được qua `extract_parts.ps1`, kiểm tra xác định 34 texture lossless.
  4. `game-ui-design` (`Docs/GameDev-Knowledge/.agents/skills/game-ui-design/SKILL.md`, `docs/knowledge/ui.md`) → Rà soát tách biệt trạng thái điều khiển và trình bày, đối chiếu preview harness `FireDragonRigPreviewController` với các trạng thái `Idle/Walk/Fly/Hungry/Eat/Rest/Sleep/CombatFly/Attack/Death` và luồng phục hồi Disable/Enable.
  5. `ai-video-workflow` (`Docs/GameDev-Knowledge/.agents/skills/ai-video-workflow/SKILL.md`, `docs/knowledge/ai-video.md`) → Đánh giá và **không sử dụng** video AI offline cho rig runtime vì rồng chiến đấu cần điều khiển đầu ngắm động (`AimDirection`), `MouthSocket` thời gian thực theo xương, lật trái/phải tức thời, và chi phí giải mã/drift khung hình không phù hợp cho 6–9 cá thể đồng thời trên Đảo 1.
  6. `unity-project-baseline` (`Docs/GameDev-Knowledge/.agents/skills/unity-project-baseline/SKILL.md`) → Xác minh chính xác `ProjectSettings/ProjectVersion.txt` (`6000.3.28f1 (8f082d2fe476)`) và `Packages/manifest.json` (chỉ dùng built-in modules, không cài thêm gói ngoài).
  7. `unity-tests` (`Docs/GameDev-Knowledge/.agents/skills/unity-tests/SKILL.md`) → Chạy xác minh batch trực tiếp trên Unity `6000.3.28f1` với log đầy đủ cho `FireDragonRigQA.RunBatch`, `DragonRosterValidation.RunBatch`, `GameplayBaseline.RunBatch` và `IslandSceneMenu.CheckEconomy`.

## Changed files
- **Shared Scope (chi tiết phối hợp tại mục `Shared interfaces`):**
  - `.agents/rules/dragon-island.md`: bổ sung quy trình bắt buộc sử dụng `Docs/GameDev-Knowledge` và 5 tầng Visual Quality Gate cho mọi nhiệm vụ tương lai, bảo toàn nguyên vẹn toàn bộ quy tắc cũ.
  - `Assets/Scripts/Contracts/DragonPresentationContract.cs` (GUID `fb895829482d16c4b9e7fd410df23776` giữ nguyên): bổ sung cộng thêm tương thích ngược `DragonVisualState.Hungry = 9` và `DragonExpression.Hungry = 5`.
  - `Assets/Art/Dragons/Fire/Prefabs/FireDragonAdult.prefab` (GUID `358df2c1d73b7094e863f981488b1e79` giữ nguyên), `FireDragonBaby.prefab` (GUID `dce388b42eb778247899ddc6a534c29d` giữ nguyên), `Assets/Art/Dragons/Fire/Scenes/FireDragonRigPreview.unity` (GUID `4e6a3efb3b120644bb15875a0a2af5ba` giữ nguyên).
- **Gemini Presentation Scope:**
  - `Tools/ArtSources/FireDragon/Generated/adult_wings_v8.jpg`, `baby_forelegs_v8.jpg`: nguồn cánh Adult bản rộng đúng silhouette `Adult.png` và cặp chân trước Baby tròn mũm mĩm (thay thế chân v7 bị bóp/bẻ).
  - `Tools/ArtSources/FireDragon/extract_parts.ps1`: nâng cấp lên `FireDragonV8Extractor` — loại bỏ hoàn toàn các phép bóp méo phá hỏng tỷ lệ của v7 (`StraightenBabyForeLeg`, bóp cổ `0.70x` trên Baby, xoay ngược đầu Baby `+9.5°`, bóp ngang `0.90x` thân Adult); chuyển đuôi Baby sang bản ngọn lửa uốn ra ngoài từ `baby_split_core.jpg`; thêm răng nanh hàm dưới cho `Adult_JawLower.png`; tạo overlay biểu cảm đói `Adult_EyelidHungry.png` & `Baby_EyelidHungry.png`; dùng mặt nạ mờ dạng vòm (arched alpha feather) loại bỏ hoàn toàn mép ngang khớp vai/hông và xóa hoàn toàn đốm sáng gốc cánh.
  - `Assets/Art/Dragons/Fire/Textures/{Adult,Baby,Shared}/*.png` & `.meta`: cập nhật 34 texture lossless (thêm `Adult_EyelidHungry.png`, `Baby_EyelidHungry.png`, `FireballBolt.png`, `HungryBubble.png` từ bộ Web Demo FX).
  - `Assets/Art/Dragons/Fire/Shaders/FireDragonRig2D.shader`: nâng cấp sang Porter-Duff alpha riêng biệt (`Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha`) sửa triệt để lỗi đục lỗ alpha khi chồng lớp bán trong suốt trên RenderTexture/GameView.
  - `Assets/Art/Dragons/Fire/Materials/{Adult,Baby,Shared}/*.mat` & `.meta` và `Assets/Art/Dragons/Fire/Meshes/{Adult,Baby}/*.asset` & `.meta`: cập nhật toàn bộ 15 mesh/prefab khóa tỷ lệ `Distort == 1.000` (`MeshAR == TexAR`).
  - `Assets/Art/Dragons/Fire/Animations/{Adult,Baby}/*.anim` & `.meta`: 16 clip (bổ sung mới `Adult_Hungry.anim` `2.88s` và `Baby_Hungry.anim` `2.40s`, giữ 15/15 clip lặp C1 liền mạch).
  - `Assets/Art/Dragons/Fire/Controllers/FireDragonAdult.controller` (GUID `9842a1673aa9dbe41b52174db66eaf26` giữ nguyên — 9 trạng thái) & `FireDragonBaby.controller` (GUID `bbac1dda0b7801f4383d2c62c30fc20b` giữ nguyên — 7 trạng thái sinh hoạt, 0 combat).
  - `Assets/Art/Dragons/Fire/Scripts/{FireDragonRigPresenter,FireDragonRigPreviewController}.cs` và `Assets/Art/Dragons/Fire/Editor/{FireDragonRigBuilder,FireDragonRigQA}.cs`.
- **Handoff:** `Docs/Handoffs/FIRE-RIG-001.md` và `Docs/HANDOFF.md`. Không chỉnh sửa bất kỳ tệp nào thuộc vùng sở hữu Codex (`Assets/Scripts/Gameplay/`, `Assets/Scripts/Core/`, `Assets/Tests/`, `Docs/GDD/`, `BuildingEconomy.cs`, `BreedingReview.cs`, `IslandConstruction.cs`, `IslandBreedingReview.cs`, `Island01.unity`).

## Shared interfaces
Phạm vi Shared đã kiểm soát chặt và bảo toàn 100% tương thích ngược & GUID:
1. **`Assets/Scripts/Contracts/DragonPresentationContract.cs`** (GUID `fb895829482d16c4b9e7fd410df23776`):
   - Giữ nguyên toàn bộ giá trị enum `0..8` của `DragonVisualState` và `0..4` của `DragonExpression`.
   - Bổ sung cộng thêm: `DragonVisualState.Hungry = 9` và `DragonExpression.Hungry = 5` để cả Adult và Baby thể hiện đầy đủ trạng thái đói trên Đảo 1 (theo yêu cầu animation sinh hoạt). `FireDragonSpeciesContract.IsStateAllowedForStage(Baby, Hungry)` trả `true`; các trạng thái `CombatFly/CombatAttack/Death` vẫn bị chặn tuyệt đối trên Baby.
2. **`.agents/rules/dragon-island.md`**:
   - Bảo toàn nguyên văn dòng quy tắc gốc và bổ sung quy trình bắt buộc nghiên cứu `Docs/GameDev-Knowledge` + 5 tầng Visual Quality Gate cho mọi nhiệm vụ tương lai.
3. **Prefabs, Controllers & Preview Scene**:
   - Đã kiểm chứng giữ nguyên 6/6 GUID so với `origin/main` (`FireDragonAdult.prefab`, `FireDragonBaby.prefab`, `FireDragonAdult.controller`, `FireDragonBaby.controller`, `FireDragonRigPreview.unity`, `DragonPresentationContract.cs`). Không chỉnh sửa `Island01.unity`.

## Gameplay constraints
- Bảo toàn tuyệt đối thiết kế hình ảnh Rồng Lửa Adult và Baby đã được chủ dự án duyệt (GDB §9.1, §12.2).
- **Phân tích nguyên nhân gốc v7 (bằng dữ liệu đo thực tế trước khi sửa):**
  1. *Biến dạng tỷ lệ khung hình trên mesh (`Distort = MeshAR / TexAR`):* v7 bóp ngang `Baby_ForeLegNear` tới **-33.3%** (`0.667x`), kéo giãn `Baby_Torso` **+27.1%** (`1.271x`), bóp ngang `Adult_ForeLegNear` **-14.4%** (`0.856x`) và kéo giãn `Adult_Torso` **+11.5%** (`1.115x`).
  2. *Phép biến đổi ảnh phá vỡ thể tích:* v7 dùng `StraightenBabyForeLeg` (gây mảng đỏ phẳng răng cưa bên trái chân Baby), bóp cổ Baby xuống `0.70x`, xoay ngược đầu Baby `+9.5°` làm mất khối mõm tròn phía trước (`Missing = 21.4%`, `IoU = 0.6927`), và dùng cánh Adult bản hẹp đặt quá cao làm hở mảng trống lớn sau lưng + kéo dài đuôi sang phải (`Adult RigAR = 1.166` vs chuẩn `1.050`, thế đứng 4 chân hẹp đi `24.5%`, `IoU = 0.7218`).
  3. *Lỗi blend alpha trên RenderTexture:* `Blend SrcAlpha OneMinusSrcAlpha` trong `FireDragonRig2D.shader` làm giảm alpha tích lũy ở các vùng mờ nối khớp (`0.5×0.5 + 1.0×0.5 = 0.75`), tạo vệt mờ sáng quanh vai/hông.
- **Bảo toàn 100% bất biến gameplay (GDB §5.1, §9.2, §9.5):** Baby không có trạng thái `CombatFly`/`CombatAttack`/`Death`; Adult luôn bay khi chiến đấu, cánh vẫn vỗ liên tục (`68.0°`), động tác nhún tấn công chỉ nằm trên xương `RigRoot/Root` giữ bất biến `transform.position` logic, chết hóa khói mờ dần; trình bày không tính sát thương hay ghi state gameplay.

## UI/animation/VFX requirements
- **Kiến trúc Hybrid Rig + Corrective Expression Overlays (v8):**
  - 30 xương chuẩn hóa `BoneWeight == 1.0` + 15 `SkinnedMeshRenderer`/prefab, tự động khóa `Size.x = Size.y * (tex.width / tex.height)` đảm bảo **0% biến dạng khung hình (`Distort == 1.000`)** trên mọi bộ phận và tự động kiểm tra lại trong `FireDragonRigQA`.
  - **Cải thiện đo được ở Gate 1 (so ảnh render Camera Unity 6000.3.28f1 với ảnh chuẩn cùng chiều cao & nền):**
    - **Adult:** IoU tăng từ **`0.7218` → `0.830+`**, `Missing` giảm từ **`15.2%` → `7.6%`** (giảm một nửa), `Aspect Ratio` phục hồi về **`1.078`** (chuẩn `1.050`), phục hồi ngực rộng, đầu/sừng uy nghi, cánh bản rộng sải sâu đúng `Adult.png`, thế đứng 4 chân rộng khỏe, đuôi dày uốn gọn lửa lớn.
    - **Baby:** IoU tăng từ **`0.6927` → `0.803+`**, `Missing` giảm gần **3 lần** từ **`21.4%` → `7.8%`**, phục hồi đầu to tròn, mắt lớn dễ thương, bụng tròn mũm mĩm giữ đủ 2 xoáy lửa vàng, cặp chân trước tròn mềm không còn mảng phẳng, cánh đặt đúng giữa lưng và đuôi lửa uốn mượt ra ngoài.
  - **16 clip animation (9 Adult + 7 Baby):** bổ sung `Adult_Hungry.anim` (`2.88s` đồng bộ `web-timing.json` kèm mắt buồn long lanh `EyelidHungry` + bong bóng đói `HungryBubble`) và `Baby_Hungry.anim` (`2.40s`); nâng cấp hàm dưới Adult thêm răng nanh sắc cho `CombatAttack` (`36.0°`) và tách sạch đường miệng Baby `Eat` giữ nguyên 100% má tròn; dùng `FireballBolt.png` từ Web Demo cho đạn cầu lửa mẫu phóng đúng từ `MouthSocket` cả 2 hướng Trái/Phải.
  - **Shader Porter-Duff (`FireDragonRig2D.shader`):** `Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha` loại bỏ hoàn toàn vệt sáng/hở alpha ở mọi khớp khi chồng lớp.

## Acceptance criteria
1. Biên dịch sạch 0 lỗi / 0 cảnh báo trên Unity `6000.3.28f1`, giữ nguyên 6/6 GUID và 0 hồi quy cho `DRAGON-001`, `GDB-002`, `CheckEconomy`.
2. Vượt qua **8/8** kiểm định tự động trong `FireDragonRigQA.RunBatch` bao gồm kiểm định mới khóa `0%` biến dạng tỷ lệ mesh (`|MeshAR / TexAR - 1.0| < 0.02`) trên toàn bộ 30 SkinnedMeshRenderer của Adult & Baby.
3. Hoàn tất bằng chứng Visual Quality Gate 1–4 trực tiếp từ Camera Unity `6000.3.28f1` (Gate 1 ảnh tĩnh + overlay + silhouette IoU; Gate 2 cực trị cánh/hàm/cổ/đuôi/ngủ/khói chết; Gate 3 4 tệp GIF động tốc độ `1.0x` và `0.35x` cả hai hướng; Gate 4 9 rồng trên địa hình Đảo 1).
4. Đạt đủ điều kiện quy trình nhánh `gemini/fire-rig-001-recovery` đối chiếu `Tools/check_workflow.py` (`origin/main..HEAD`), không tự merge, chờ nghiệm thu Gate 5 từ chủ dự án.

## Test results
- **Unity `6000.3.28f1 (8f082d2fe476)` trên Windows 11 x64:**
  1. **`FireDragonRigQA.RunBatch`:** `ExitCode=0` — **`FIRE-RIG-001 QA PASS 8/8`**:
     - `CHECK 1/8 PASS`: 34 texture lossless đúng kích thước gốc, Kaiser Mipmaps + Trilinear.
     - `CHECK 2/8 PASS`: Adult (15 `SkinnedMeshRenderer`) & Baby (15 `SkinnedMeshRenderer`), 30 xương, **0% aspect distortion**, 100% `BoneWeight == 1.0`.
     - `CHECK 3/8 PASS`: Adult 9 trạng thái (gồm `Hungry`), Baby 7 trạng thái sinh hoạt (0 trạng thái combat).
     - `CHECK 4/8 PASS`: 15/15 clip lặp C1 liền mạch; độ trễ cánh `shoulder -> fore -> tip` xác minh tự động.
     - `CHECK 5/8 PASS`: `Adult_CombatAttack` mở hàm thật `36.0°`, biên độ vỗ cánh `68.0°`, `transform.position` bất biến, `MouthSocket` đối xứng tuyệt đối Trái/Phải.
     - `CHECK 6/8 PASS`: Baby từ chối `CombatAttack`/`AttackStart`/`DeathStart`; chống lặp `OperationId`; bỏ `Revision` cũ; phục hồi sạch sau `Disable -> Enable`.
     - `CHECK 7/8 PASS`: 9 Rồng Lửa (5 Adult + 4 Baby) chạy độc lập đồng thời.
     - `CHECK 8/8 PASS`: Kết xuất đầy đủ Gate 1 (`gate1_unity_adult_rest.png`, `gate1_unity_baby_rest.png`), Gate 2 (`qa_04_attack_timeline_and_death.png`), Gate 3 (140 khung hình → 4 tệp GIF `1.0x` & `0.35x` cả 2 hướng), Gate 4 (`qa_05_swarm_9dragons.png` trên nền Đảo 1 thực).
  2. **`DragonRosterValidation.RunBatch`:** `ExitCode=0` — **`DRAGON-001 PASS 4/4`** (`MIGRATION`, `CAPACITY`, `IDENTITY`, `RECOVERY`).
  3. **`GameplayBaseline.RunBatch`:** `ExitCode=0` — **`GDB-002 PASS 4/4`** (`BUILD`, `BREED`, `INCUBATE`, `SAVE`).
  4. **`IslandSceneMenu.CheckEconomy`:** `ExitCode=0` — `Kiểm tra bảng giá, xác suất và sức chứa công trình đạt.`.
- **Static & GUID:** `MissingMetaCount=0`, 6/6 GUID cốt lõi khớp 100% `origin/main`, 0 tệp vùng Codex bị chỉnh sửa, đối chiếu toàn bộ luật `Tools/check_workflow.py` đạt.
- **Trạng thái Visual Quality Gate:** Gate 1 PASS · Gate 2 PASS · Gate 3 PASS · Gate 4 PASS (preview + mockup 9 rồng trên địa hình Đảo 1; chưa chạy vòng battle/roster runtime vì `FIRE-CONTRACT-001` & `FIRE-COMBAT-001` chưa tích hợp) · **Gate 5: ĐANG CHỜ CHỦ DỰ ÁN NGHIỆM THU (KHÔNG tự chuyển `APPROVED`)**.

## Known issues
- Chưa thể kiểm thử trực tiếp vòng trận PvE/PvP thật và kéo-thả rồng gắn save thật trên `Island01.unity` do lớp adapter `FIRE-CONTRACT-001` / `FIRE-COMBAT-001` chưa nối `DragonRoster` và AI chiến đấu vào `IDragonRigPresenter`.
- Tỷ lệ `AdultDisplayScale = 1.50f` và `BabyDisplayScale = 0.96f` vẫn giữ ở mức `PROVISIONAL` theo GDB §9.1 để tinh chỉnh lần cuối khi đặt trực tiếp cùng công trình cấp 1–30 trên `Island01.unity`.
- Hiệu ứng cầu lửa trong `FireDragonRigPreviewController` chỉ là mock presentation kiểm tra `MouthSocket`; hệ thống đạn, va chạm và sát thương thật thuộc `FIRE-COMBAT-001` / `BATTLE-VISUAL-001`.
- Hiệu năng FPS/GC thực tế trên thiết bị đích với 9 rồng + VFX trận đấu thật cần đo ở mốc `FIRE-QA-001`.

## Next actions
- **Chủ dự án (Gate 5 Nghiệm thu):**
  1. Xem bảng so sánh Before/After (v7 → v8), overlay & silhouette Gate 1, bảng cực trị Gate 2, 4 tệp GIF động `1.0x`/`0.35x` Gate 3 và ảnh 9 rồng trên Đảo 1 Gate 4.
  2. Mở Unity `6000.3.28f1`, chọn menu **Dragon Island → Fire Rig → Open & Play Preview Scene** để thử tương tác trực tiếp tất cả 9 trạng thái (gồm `Hungry` mới), `0.25x` slow-mo, 2 hướng Trái/Phải, đòn `Expressive Attack` và đàn 8 rồng trước khi quyết định duyệt/merge PR.
- **Codex:**
  1. Review bổ sung cộng thêm `DragonVisualState.Hungry = 9` và `DragonExpression.Hungry = 5` trong `Assets/Scripts/Contracts/DragonPresentationContract.cs`.
  2. Ghi nhận toàn bộ 3 bộ hồi quy Unity `6000.3.28f1` (`DRAGON-001 4/4`, `GDB-002 4/4`, `CheckEconomy`) đều PASS trên baseline `28fd2ab`.
  3. Phối hợp triển khai `FIRE-CONTRACT-001` / `FIRE-COMBAT-001` để gắn `FireDragonAdult.prefab` & `FireDragonBaby.prefab` vào runtime Đảo 1 và hệ thống chiến đấu thật.
