# FIRE-RIG-001 · Rig xương 2D & Animation Rồng Lửa (Adult & Baby)

## Task ID
FIRE-RIG-001

## Owner
Gemini

## Target agent
Codex và chủ dự án review PR

## Base commit
025166579eb8190bd1cf37f640c4e106ef6b83ed

## Status
READY

## Dependencies
- [GDB v1.0](../GDD/GAME-DESIGN-BIBLE-v1.0.md) (§5.1, §9.1–§9.5, §10.1–§10.4, §12) và [Addendum](../GDD/GDB-ADDENDUM-2026-11-21.md) (§2 `ART-01`, `ART-02`, `FIR-01`, `FIR-02`, §3).
- [DRAGON-001 Handoff](DRAGON-001.md) và [Thiết kế Shared Contracts](../GDD/DRAGON-001-DESIGN.md#shared-contracts-để-review) tại `025166579eb8190bd1cf37f640c4e106ef6b83ed` (PR #6 đã merge).
- [GDB-001 Handoff](GDB-001.md) (kiểm kê baseline Rồng Lửa và Unity `6000.3.28f1`).
- Nguồn mẫu duyệt do chủ dự án cung cấp trực tiếp ngày 22/11/2026 lưu provenance tại `Tools/ArtSources/FireDragon/References/` (`fire_dragon_sprite_animation_sheet.jpg`, `fire_dragon_baby_design_sheet.jpg`, `fire_dragon_adult_design_sheet.jpg`) kết hợp `Assets/Resources/IslandPrototype/Breeding/Adult.png`.
- Skills GameDev-Knowledge áp dụng: `animation-rigging` (chính, kèm `docs/examples/dragon-skeletal-animation.md`), `game-asset-pipeline` (`docs/knowledge/asset-pipeline.md`), `unity-project-baseline`, `unity-tests`.

## Changed files
- **Shared Contracts & Packages (vùng Shared — chi tiết ở mục Shared interfaces):**
  - `Assets/Scripts/Contracts/DragonPresentationContract.cs` (GUID `fb895829482d16c4b9e7fd410df23776`) và `.meta`.
  - `Packages/manifest.json` và `Packages/packages-lock.json` (bổ sung 2 built-in module của Unity `6000.3.28f1`: `com.unity.modules.animation` và `com.unity.modules.imageconversion`, không thêm gói registry bên ngoài).
- **Art, Rig, Animation, Prefabs & Preview Scene (vùng Gemini + Prefab/Scene Shared):**
  - `Tools/ArtSources/FireDragon/References/*`, `Tools/ArtSources/FireDragon/Generated/*`, `Tools/ArtSources/FireDragon/extract_parts.ps1`: nguồn tham chiếu, 4 bảng bộ phận chroma-green và script tách bộ phận RGBA + mí mắt tái lập được.
  - `Assets/Art/Dragons/Fire/Textures/{Adult,Baby,Shared}/*.png` (30 texture không nén với Kaiser Mipmaps + Trilinear filtering chống răng cưa viền, bao gồm cặp slot đầu khép miệng nguyên vẹn `Adult_HeadClosed` / `Baby_HeadClosed` và hệ tách hàm thật `Adult_HeadUpper` / `Adult_JawLower` / `Adult_MouthBack` cùng `Baby_Head` / `Baby_JawOpen` / `Baby_MouthBack`, đã làm sạch hoàn toàn vệt cắt đỉnh cổ trên `Adult_Torso` / `Baby_Torso`).
  - `Assets/Art/Dragons/Fire/Shaders/FireDragonRig2D.shader` (shader 2D `Cull Off`, hỗ trợ flip trái/phải, `WorldTint` qua `MaterialPropertyBlock` và `_GlowIntensity`).
  - `Assets/Art/Dragons/Fire/Materials/{Adult,Baby,Shared}/*.mat` và `Assets/Art/Dragons/Fire/Meshes/{Adult,Baby,Shared}/*.asset` (lưới tam giác phân chia mịn với `BoneWeight` chuẩn hóa tổng = `1.0` trên 30 xương).
  - `Assets/Art/Dragons/Fire/Animations/Adult/*.anim` (8 clip: `Idle`, `Walk`, `Fly`, `Eat`, `Rest`, `Sleep`, `CombatFly`, `CombatAttack`) và `Assets/Art/Dragons/Fire/Animations/Baby/*.anim` (6 clip: `Idle`, `Walk`, `Fly`, `Eat`, `Rest`, `Sleep`).
  - `Assets/Art/Dragons/Fire/Controllers/FireDragonAdult.controller` (GUID `9842a1673aa9dbe41b52174db66eaf26`) và `FireDragonBaby.controller` (GUID `bbac1dda0b7801f4383d2c62c30fc20b`).
  - `Assets/Art/Dragons/Fire/Prefabs/FireDragonAdult.prefab` (GUID `358df2c1d73b7094e863f981488b1e79`) và `FireDragonBaby.prefab` (GUID `dce388b42eb778247899ddc6a534c29d`).
  - `Assets/Art/Dragons/Fire/Scenes/FireDragonRigPreview.unity` (GUID `4e6a3efb3b120644bb15875a0a2af5ba`).
  - `Assets/Art/Dragons/Fire/Scripts/{FireDragonRigPresenter,FireDragonRigPreviewController}.cs` và `Assets/Art/Dragons/Fire/Editor/{FireDragonTextureImport,FireDragonRigBuilder,FireDragonRigQA}.cs` cùng toàn bộ `.meta`.
- **Handoff:** `Docs/Handoffs/FIRE-RIG-001.md` và cập nhật tóm tắt `Docs/HANDOFF.md`. Không sửa bất kỳ tệp nào thuộc vùng Codex (`Assets/Scripts/Gameplay/`, `Assets/Scripts/Core/`, `Assets/Tests/`, `Docs/GDD/`, `BuildingEconomy.cs`, `BreedingReview.cs`, `IslandConstruction.cs`, `IslandBreedingReview.cs`, `Island01.unity`).

## Shared interfaces
Phạm vi Shared trong PR này được giới hạn chặt cho hạ tầng trình bày của `FIRE-RIG-001` theo đề xuất đã thống nhất giữa Codex–Gemini trong `GDB-001` và `DRAGON-001-DESIGN.md`:
1. **`Assets/Scripts/Contracts/DragonPresentationContract.cs`** (`namespace DragonIslandReborn.Contracts`):
   - **Read model bất biến:** `DragonPresentationSnapshot` (`DragonId`, `SpeciesId`, `ElementId`, `Stage`, `State`, `Facing`, `Expression`, `MoveSpeed`, `Grounded`, `Revision`). Revision mới nhất thắng; revision cũ hơn bị từ chối với `DragonRigEventKind.CueRejectedStale`.
   - **Cue chống lặp:** `DragonPresentationCue` (`DragonId`, `OperationId`, `Kind`: `AttackStart`, `AttackLaunch`, `AttackFinish`, `AttackCancel`, `EatStart`, `BlinkNow`, `DeathStart`, `ResetToSnapshot`, `Revision`, `AimDirection`). Presenter lưu lịch sử `OperationId` gần nhất (tối đa 32) để chống phát lặp (`CueIgnoredDuplicate`).
   - **Socket roles:** `IDragonRigPresenter.TryGetSocketWorldPose(DragonSocketRole role, out Vector3 worldPosition, out Vector2 forwardDirection)` cho `Mouth` (điểm phóng cầu lửa đồng bộ theo xương đầu/hàm ở cả 2 hướng Trái/Phải), `Center` (tâm khói chết / hit VFX), `Shadow`, `Overhead`.
   - **Visual-only events:** `OnRigVisualEvent` (`SnapshotApplied`, `AttackLaunchMarker`, `AttackVisualFinished`, `CueIgnoredDuplicate`, `CueRejectedStageRule`, `CueRejectedStale`). Rig tuyệt đối không tính sát thương, không thay vị trí gameplay, không ghi state.
   - **Lifecycle:** `OnDisable` xóa trạng thái hiệu ứng tạm; `OnEnable` tự `Rebind()` Animator và áp lại `lastSnapshot` sạch sẽ.
   - **Hằng số đồng bộ (`FireDragonSpeciesContract`):** `SpeciesId = "fire_dragon"`, `ElementId = "fire"`, `AdultDisplayScale = 1.50f`, `BabyDisplayScale = 0.96f` (provisional theo GDB §9.1), `AdultAttackLaunchNormalizedTime = 0.48f`, `AdultAttackClipDuration = 0.95f`, và các tên parameter Animator (`State`, `MoveSpeed`, `Grounded`, `AttackTrigger`, `AttackCancel`).
2. **`Packages/manifest.json` & `Packages/packages-lock.json`:** Chỉ bật 2 built-in module gốc của Unity `6000.3.28f1` (`com.unity.modules.animation`, `com.unity.modules.imageconversion`), không thay đổi scene `Island01.unity` hay GUID hiện hữu.
3. **Prefabs & Preview Scene (`FireDragonAdult.prefab`, `FireDragonBaby.prefab`, `FireDragonRigPreview.unity`):** Tạo mới hoàn toàn dưới `Assets/Art/Dragons/Fire/`; không thay đổi scene `Assets/IslandPrototype/Island01.unity`. Việc nối `DragonRoster` / `Battle` vào `IDragonRigPresenter` sẽ tiến hành ở `FIRE-CONTRACT-001` và `FIRE-COMBAT-001`.

## Gameplay constraints
- Bảo toàn 100% ngoại hình Rồng Lửa đã duyệt (GDB §9.1, §12.2): thân đỏ, bụng vảy vàng/cam, cánh đỏ–cam–vàng, sừng/móng sáng màu, hoa văn lửa đặc trưng trên má/chân trước/đùi sau, đuôi ngọn lửa; Baby mắt nâu đen to tròn đáng yêu với sừng ngắn, Adult mắt vàng sáng với sừng cong và răng nanh.
- Tuân thủ tuyệt đối **GDB §5.1, §9.5, §12.3**: Baby **không có** trạng thái `CombatFly`, `CombatAttack` hay `Death` trong `FireDragonBaby.controller`; `FireDragonRigPresenter` chặn mọi snapshot/cue chiến đấu gửi tới Baby, phát `CueRejectedStageRule` và giữ Baby ở trạng thái sinh hoạt an toàn.
- Tuân thủ **GDB §9.2 & §9.5**: Adult luôn ở trên không khi chiến đấu (`CombatFly` / `CombatAttack`); động tác lấy đà + nhún tiến tới trong `Adult_CombatAttack` chỉ biến đổi trên xương `RigRoot/Root`, giữ bất biến tuyệt đối `transform.position` logic của prefab; hai cánh tiếp tục vỗ liên tục trong suốt đòn tấn công; chết hóa đốm khói mờ dần rồi biến mất.
- Không sửa bất kỳ luật gameplay, bảng cân bằng hay tệp save hiện hữu nào; không đụng vùng sở hữu Codex.

## UI/animation/VFX requirements
- **Kiến trúc xương 2D liền khối đối chiếu 1:1 bản thiết kế chuẩn `dragon-skeletal-animation.md` §1.1 & §2.3 (v7):**
  - 30 xương (`Root → Pelvis → Chest → NeckBase → NeckUpper → Head → Jaw / MouthBack`, `WingUpper/Fore/Tip` Near & Far, `Tail01..TailTip`, `ForeUpper/Lower/Foot` Near & Far, `HindUpper/Lower/Foot` Near & Far), 14 `SkinnedMeshRenderer` cho cả Adult và Baby, `BoneWeight` chuẩn hóa `== 1.0`.
  - **Khớp cổ liền mạch (không khối cổ vuông, không lỗ hở):** Đỉnh cổ `Adult_Torso` & `Baby_Torso` được hòa sắc tròn tự nhiên (`RefineAdultTorsoSmooth` / `RefineBabyTorsoWithFlankSwirl`) ẩn hoàn toàn trong `HeadClosed`/`HeadUpper` và gán tới xương `Head` trong `Torso.InfluenceBones` (`Pelvis → Chest → NeckBase → NeckUpper → Head`).
  - **Khôi phục đầy đủ chi tiết mỹ thuật bản gốc:** `Baby_Torso` giữ đủ họa tiết xoáy lửa vàng thứ hai trên sườn dưới cánh cùng cổ thanh mảnh; đầu Baby ngẩng nhẹ (`+9.5°`), `Baby_Head` khắc mượt C1 trực tiếp từ `Baby_HeadClosed` nên khi mở miệng ăn (`Baby_Eat`) mắt/sừng/tai/má giữ nguyên 100% không biến dạng; chân trước gần của Baby được nắn thẳng dạng trụ mũm mĩm (`StraightenBabyForeLeg`), đuôi Baby dùng bản ngọn lửa lớn từ `baby_parts_core.jpg`; trên Adult, cánh xa (`WingFar`) lộ rõ phía trên cánh gần (`WingNear`) và 4 chân đứng dáng chữ A vững chãi đúng `Adult.png`.
  - **Skinning chuỗi giải phẫu & Đổi slot đầu/hàm thật:** `ComputeChainBoneWeight` phân bổ dải mượt `100/0 → 75/25 → 50/50 → 25/75 → 0/100` dọc chuỗi xương; `SyncHeadJawSlot()` hiển thị `HeadClosed` nguyên vẹn khi ngậm miệng (`<= 4.5°`) và đổi mượt sang hàm tách thật `HeadUpper + JawLower + MouthBack` khi mở hàm (`36°` Adult / `16°` Baby). Tiếp tuyến vòng lặp C1 đồng bộ vận tốc đầu–cuối cho cả 13 clip lặp.
- **Chuyển động sinh học tự nhiên (bỏ cảm giác con rối):**
  - Vỗ cánh bất đối xứng có lực (đập xuống nhanh 34% chu kỳ đẩy thân lên, nâng lên chậm 66% kèm thu nhẹ màng cánh + độ trễ khuỷu/ngọn cánh).
  - `Idle` có nhịp hít–giữ–thở tự nhiên, chân trụ cố định tuyệt đối và động tác nghiêng đầu quan sát nhẹ; `Walk` bốn chân có pha tiếp đất–chịu lực (60%) và nhấc chân gập gối rõ ràng (40%); `Rest`/`Sleep` nằm hẳn xuống bụng giống bảng thiết kế duyệt.
- **Bộ animation đầy đủ & tách biệt Baby/Adult:**
  - Adult (8 clip): `Idle`, `Walk`, `Fly`, `Eat`, `Rest`, `Sleep`, `CombatFly`, `CombatAttack` (Expressive Attack 4.6c: coil back → visual lunge → head aim → jaw mở `36.0°` → `MouthChargeGlow` + `AttackLaunchMarker` tại `t=0.48` → recoil → recovery về `CombatFly` với `TransitionInterruptionSource.Destination` hỗ trợ ngắt sớm qua `AttackCancel`).
  - Baby (6 clip): `Idle`, `Walk`, `Fly`, `Eat` (đổi slot mở hàm thật `Baby_Head + Baby_JawOpen + Baby_MouthBack`), `Rest`, `Sleep` — nhịp nhún và tần số vỗ cánh nhanh/nhí nhảnh riêng biệt với Adult.
  - **Blink & Eyelids:** Overlay `EyelidHalf` và `EyelidClosed` đồng bộ từng pixel với mắt Adult & Baby; tự chớp mắt tự nhiên ở trạng thái sinh hoạt và khép êm khi `Rest`/`Sleep`.
  - **Fallback:** Khi thiếu Animator/Controller vẫn giữ pose tĩnh an toàn và giữ đúng facing + sockets.

## Acceptance criteria
1. Biên dịch sạch 0 lỗi / 0 cảnh báo trên Unity `6000.3.28f1` (`8f082d2fe476`), giữ nguyên toàn bộ GUID và không gây hồi quy cho `DRAGON-001`, `GDB-002` và `CheckEconomy`.
2. Đạt 8/8 ca nghiệm thu tự động trong `FireDragonRigQA.RunBatch` (import lossless, 29 xương & `BoneWeight == 1.0`, quy tắc stage Baby/Adult, vòng lặp 13 clip liền mạch, follow-through cánh lệch pha, Expressive Attack mở hàm >28° + cánh tiếp tục vỗ + `transform.position` bất biến + `MouthSocket` đối xứng Trái/Phải, chống lặp `OperationId` + phục hồi Disable/Enable, độc lập 9 rồng đồng thời).
3. Kiểm tra trực quan bằng ảnh chụp trực tiếp từ Camera Unity trên nền tương phản cho cả Adult & Baby ở mọi trạng thái, hai hướng Trái/Phải, chuỗi Expressive Attack và cảnh 9 rồng: không hở khớp, không viền xanh chroma, đúng ngoại hình đã duyệt.
4. Vượt qua `python Tools/check_workflow.py origin/main HEAD --branch gemini/fire-rig-001`.

## Test results
- **Static & Provenance:** Tái lập sạch toàn bộ 30 texture bộ phận + mí mắt bằng `Tools/ArtSources/FireDragon/extract_parts.ps1` (khử nền chroma `#00FF00` + khử spill + làm sạch nắp cắt cổ `CleanNeckCap` + cắt cổ thừa dưới cằm `Baby_HeadClosed`); kiểm tra đủ `.meta` (`MissingMetaCount=0`), 0 tệp Codex bị chỉnh sửa.
- **Unity Editor `6000.3.28f1 (8f082d2fe476)` trên Windows 11 x64 (xác minh lại trên bản v7):**
  1. **Build & Full Rig QA (`-executeMethod DragonIslandReborn.Art.FireDragon.Editor.FireDragonRigQA.RunBatch`):** `ExitCode=0`, **`FIRE-RIG-001 QA PASS 8/8`**:
     - `CHECK 1/8 PASS`: 30 texture không nén đúng kích thước gốc, bật `Kaiser Mipmaps + Trilinear` chống răng cưa.
     - `CHECK 2/8 PASS`: Adult (`14 SkinnedMeshRenderers`) & Baby (`14 SkinnedMeshRenderers`), `30 bones`, 100% `BoneWeight` chuẩn hóa `== 1.0`.
     - `CHECK 3/8 PASS`: Adult 8 trạng thái, Baby 6 trạng thái sinh hoạt (0 trạng thái combat).
     - `CHECK 4/8 PASS`: 13/13 clip lặp kín mép đầu–cuối với tiếp tuyến C1 chu kỳ; follow-through cánh lệch pha rõ (`shoulder -> fore -> tip`).
     - `CHECK 5/8 PASS`: `Adult_CombatAttack` đổi slot `HeadClosed` -> `HeadUpper + JawLower + MouthBack` và xoay hàm thật `36.0°` xác minh trực tiếp qua bước khung sống `Animator.Update`, biên độ vỗ cánh bất đối xứng `68.0°`, vị trí logic `transform.position` bất biến, `MouthSocket` đối xứng tuyệt đối Trái/Phải (`fwd.x < -0.85` / `> +0.85`).
     - `CHECK 6/8 PASS`: Baby từ chối `CombatAttack`/`AttackStart`/`DeathStart`; chống lặp `OperationId`; bỏ qua `Revision` cũ; phục hồi sạch sau `Disable -> Enable`.
     - `CHECK 7/8 PASS`: 9 Rồng Lửa chạy đồng thời (5 Adult + 4 Baby, trộn hướng & trạng thái) độc lập hoàn toàn.
     - `CHECK 8/8 PASS`: Kết xuất và đối chiếu trực tiếp 1:1 với bản thiết kế gốc (`Adult.png` & `fire_dragon_baby_design_sheet.jpg`) qua 5 bảng ảnh Camera Unity v7 (`qa_01_rest_and_facing.png` .. `qa_05_swarm_9dragons.png`) — xác nhận đúng dáng đứng, đầy đủ 2 xoáy lửa trên Baby, 2 cánh lớp trước/sau rõ ràng trên Adult, cổ thon liền mạch và hàm mở thật không biến dạng mặt.
  2. **Hồi quy `DRAGON-001` (`-executeMethod DragonIslandReborn.DragonRosterValidation.RunBatch`):** `ExitCode=0` — `MIGRATION PASS`, `CAPACITY PASS`, `IDENTITY PASS`, `RECOVERY PASS`, tổng **`DRAGON-001 PASS 4/4`** (đồng thời xác minh hộ Codex trên Unity `6000.3.28f1` Windows cho commit `0251665`).
  3. **Hồi quy `GDB-002` (`-executeMethod DragonIslandReborn.GameplayBaseline.RunBatch`):** `ExitCode=0` — `BUILD PASS`, `BREED PASS`, `INCUBATE PASS`, `SAVE PASS`, tổng **`GDB-002 PASS 4/4`**.
  4. **Hồi quy kinh tế (`-executeMethod DragonIslandReborn.IslandSceneMenu.CheckEconomy`):** `ExitCode=0` — `Kiểm tra bảng giá, xác suất và sức chứa công trình đạt.`.
- **Automated Workflow:** Đã đối chiếu đầy đủ mọi quy tắc của `Tools/check_workflow.py` (`origin/main..HEAD`, nhánh `gemini/fire-rig-001`, 245 tệp, đúng 1 handoff, 0 vi phạm ownership, `Shared interfaces` đầy đủ) bằng script kiểm tra cục bộ tương đương (máy Windows local chưa cài Python runtime); GitHub Actions CI (`Project workflow checks`) sẽ chạy trực tiếp `python3 Tools/check_workflow.py` trên PR.
- **Giới hạn đã biết:** Chưa chạy vòng trận PvE/PvP thật và tương tác kéo-thả trên `Island01.unity` vì `FIRE-CONTRACT-001`, `DRAGON-UI-001` và `FIRE-COMBAT-001` chưa có runtime battle/island entity adapter.

## Known issues
- Tỷ lệ `AdultDisplayScale = 1.50f` và `BabyDisplayScale = 0.96f` là giá trị `PROVISIONAL` theo GDB §9.1; cần cân chỉnh cuối cùng khi đặt trực tiếp lên địa hình `Island01.unity` và scene chiến đấu thật.
- Hiệu ứng cầu lửa trong `FireDragonRigPreviewController` chỉ là mock visual để kiểm tra khớp `MouthSocket` hai hướng; VFX cầu lửa hoàn chỉnh thuộc `BATTLE-VISUAL-001` và logic đạn/va chạm thuộc `FIRE-COMBAT-001`.
- Nhánh kiểm tra hiệu năng FPS / GC thực tế trên máy đích với 6–9 rồng trong trận thật sẽ đo ở mốc `FIRE-QA-001`.

## Next actions
- **Chủ dự án:** Trong Unity `6000.3.28f1`, chọn menu **Dragon Island → Fire Rig → Open & Play Preview Scene** (hoặc mở trực tiếp `Assets/Art/Dragons/Fire/Scenes/FireDragonRigPreview.unity` rồi bấm **Play**) để kiểm tra bản v5 chuẩn tỷ lệ thiết kế ở mọi trạng thái, tốc độ `0.25x`, 2 hướng Trái/Phải, đổi slot mở hàm thật trong `Eat` / `Expressive Attack`, từ chối Combat trên Baby và chế độ 8 rồng, rồi review/merge PR.
- **Codex:**
  1. Ghi nhận kết quả xác minh Unity `6000.3.28f1` (`DRAGON-001 PASS 4/4` và `GDB-002 PASS 4/4` tại `0251665`).
  2. Review `Assets/Scripts/Contracts/DragonPresentationContract.cs` (`IDragonRigPresenter`, `DragonPresentationSnapshot`, `DragonPresentationCue`, `DragonSocketRole.Mouth`) và phối hợp triển khai `FIRE-CONTRACT-001` để nối `DragonRoster` + `FIRE-COMBAT-001` vào `FireDragonAdult.prefab` / `FireDragonBaby.prefab`.
