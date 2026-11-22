# Bằng chứng kiểm thử gameplay

- DUAL-AI-001 · Đối chiếu tĩnh đường dẫn, phiên bản Unity, dependencies, tệp .meta và phạm vi thay đổi. Kiểm tra tự động quy trình chạy bằng Python và Git.
- Checkout audit chưa có Unity Test Framework hoặc test assembly. Unity 6000.3.28f1 không hiện diện trong môi trường Cloud đã dùng, nên Edit Mode, Play Mode và animation validation đang chờ chạy.
- Khi có task gameplay, ghi SHA, build/Editor version, rules tham chiếu, lệnh/kịch bản, expected/actual và đường dẫn log/result. Dùng smoke test tương ứng với phạm vi, ví dụ xây và tải lại save trên Đảo 1 hoặc luồng Trứng Lai từ menu dự án. Ghi riêng các trường hợp chưa chạy.

## GDB-001 · Audit tích hợp tài liệu

- **Tĩnh** — SHA audit `1b533a8998d59f5e373ef9aef191bf654c2e5aac`. Đối chiếu 8 script C#, hai scene kể cả recovery, shader, danh mục tài sản, packages/settings, menu Editor và hai script Tools. `EditorBuildSettings.asset` chưa đăng ký scene build. Manifest khai IMGUI và JSON Serialize, chưa có Test Framework. Kết quả từng quy tắc và kịch bản chờ chạy nằm trong [ma trận](DESIGN-TRACEABILITY.md).
- **Nguồn** — SHA-256 v1.0 `f5ae18b8d871788d042ea66ff6ae952dd9edea5f574e04f40614413a71894a06`. Đối chiếu byte cả ba tệp với blob của SHA audit và kiểm tra diff chỉ có tài liệu Markdown.
- **Tự động** — Chạy `git diff --check` và `python3 Tools/check_workflow.py origin/main HEAD --branch codex/gdb-source-import`. Kết quả GitHub Actions được ghi trực tiếp trên PR và xác nhận quyền sở hữu/phạm vi tài liệu theo bộ kiểm tra của repo.
- **Unity/Player** — Chưa chạy compile, Edit Mode, Play Mode, animation, build hoặc kiểm tra save trên Unity `6000.3.28f1` vì môi trường audit chưa có Editor. Menu `Kiểm tra cân bằng công trình` trong [IslandSceneMenu.cs](../../Assets/IslandPrototype/Editor/IslandSceneMenu.cs) là kiểm tra Editor hiện hữu. Tình trạng khớp tĩnh chưa phải nghiệm thu runtime.

## GDB-002 · Baseline gameplay

- **Tĩnh** — Base `2e72e703858fd970336f5a485d73aa70c1409343`. Đối chiếu runtime xây, lai, ấp và Load/Store trên main; bổ sung runner dưới `Assets/Tests/` và [runbook](GDB-002-BASELINE.md). Fixture trong runner là tổng hợp, không phải dữ liệu từng ghi bởi Play Mode.
- **Tự động ngoài Unity** — `git diff --check`, xác minh đường dẫn/GUID và `python3 Tools/check_workflow.py origin/main HEAD --branch codex/gdb-002-baseline`. GitHub Actions chỉ kiểm tra ownership và hồ sơ task.
- **Unity 6000.3.28f1** — Chưa chạy compile, bốn nhóm runner hoặc bốn smoke case. Chưa có log và save trước/sau. [Antigravity handoff](../Handoffs/GDB-002.md) ghi cách chạy và tiêu chí trả bằng chứng. Tại thời điểm PR #4, gate DRAGON-001 đang chờ. Xem kết quả Gemini bên dưới.

## GDB-002 · Kết quả Gemini

Gemini chạy Unity 6000.3.28f1 trên Windows với SHA `7605952`. Batch đạt 4/4, exit 0. Bốn ca Play Mode đều đạt và đã đối chiếu JSON PlayerPrefs trước/sau restart. Ví, ô xây và mốc sản lượng được giữ, còn túi/lồng demo trở về seed phiên khi tải lại. PR #5 đã hợp nhất báo cáo và fixture trong [handoff của Gemini](../Handoffs/GDB-001.md#test-results). Gate DRAGON-001 lát 1 đã đạt.

## DRAGON-001 · Hồ sơ rồng

- **Tĩnh** — Base `04973c4d99657df2391985b839eb8297095e5bb1`. Đối chiếu GDB §3.1, §4, §5.1/5.3 và §7.2. Compile mã runtime và các ca chung cho `netstandard2.1`, dùng API tham chiếu Unity 2021.3.33 cho adapter, 0 lỗi và 0 cảnh báo.
- **Tự động ngoài Unity** — Chạy chung [DragonRosterChecks](../../Assets/Tests/DragonRosterChecks.cs) qua .NET SDK 8.0.100 trên Linux. MIGRATION, CAPACITY, IDENTITY và RECOVERY đều PASS. Suite kiểm tra fixture thật của Gemini, 6→9, Adult trong túi, từ chối Baby làm Champion, giữ ID qua restart, từ chối stale, thử lỗi thay file và backup khi JSON hỏng, ID trùng hoặc version lạ.
- **Unity 6000.3.28f1** — Môi trường Codex chưa có Editor. Gemini chạy `Unity -batchmode -projectPath <dự-án> -executeMethod DragonIslandReborn.DragonRosterValidation.RunBatch -logFile <log-mới>` hoặc mở menu **Dragon Island → Baseline → Run dragon roster checks**. Chờ marker `DRAGON-001 PASS 4/4` và exit 0. Chạy lại runner GDB-002 theo [runbook](GDB-002-BASELINE.md). Play Mode/Player của thay đổi mới chưa có bằng chứng.

## FOOD-001 · Thuyền Thức Ăn và Ấp Rồng

- **Tự động ngoài Unity** — .NET 8 chạy FOOD-001 4/4 và DRAGON-001 4/4. Kiểm tra save v1, lựa chọn, cấp player và các mốc ảnh, điều kiện đói, cả ba bình, xác nhận kẹo, EXP còn thiếu, giảm thời gian, khóa lồng, restart và trần 30 sao.
- **Tĩnh** — Compile runtime netstandard2.1 với API tham chiếu Unity. Không đổi Game Design Bible nguồn.
- **Unity** — Chờ log từ Unity 6000.3.28f1. Lệnh `Unity -batchmode -projectPath <project> -executeMethod DragonIslandReborn.FoodBoatValidation.RunBatch -logFile <log>` cần marker `FOOD-001 PASS 4/4` và exit 0. Cũng có menu **Dragon Island → Baseline → Run food boat checks**.

## GDB-003 · Bảng đề xuất cân bằng

- Dùng Python kiểm tra đường EXP Baby tăng qua 30 mốc, các neo 10/15/20/24, báo giá 23★ là 477 Bòn Bon hoặc 1 Kobe và thời gian 4.600 giây. Đối chiếu ví dụ sau khi nuôi 100.000 EXP là 3.638 giây. Kiểm tra đường EXP Tầng Sinh Mệnh đến cấp 70 và mốc 30.800. Đây là kiểm tra phép tính tài liệu.

## GDB-004 · Hiệu chỉnh phí lai

- Kiểm tra bằng Python năm giá mẫu, đối xứng khi đổi thứ tự bố mẹ, các ranh nguyên liệu và phân bố 1★ × 30★ ở trứng cấp 1. Chỉ kiểm tra phép tính tài liệu.

## GDB-005 · Phí Hồng Ngọc

Duyệt toàn bộ cặp bố mẹ 1–30★ và 12 cấp trứng theo bảng đề xuất. Kiểm tra Hồng Ngọc dương, tăng theo tổng sao bố mẹ, đối xứng khi đổi bố mẹ và khớp mốc 1.000.

## LIFE-001 · Tầng Sinh Mệnh và Ấp Rồng

- **.NET 8** — LIFE-001 4/4, FOOD-001 4/4, DRAGON-001 4/4. Ca gồm chuyển save thật dạng v2 lên v3, phần dư EXP, từ chối nguyên liệu thiếu hoặc reward lặp, tám mốc nâng, mở lồng, báo giá từ 3★ và 23★, áp giảm, tải lại và nhận Adult một lần.
- **Compile tham chiếu** — Runtime netstandard2.1 với UnityEngine.CoreModule, 0 lỗi và 0 cảnh báo.
- **Unity 6000.3.28f1** — Chưa chạy tại Cloud. Dùng `Unity -batchmode -projectPath <project> -executeMethod DragonIslandReborn.LifeTowerValidation.RunBatch -logFile <log>` hoặc menu **Dragon Island → Baseline → Run life tower checks**. Kỳ vọng exit 0 và marker `LIFE-001 PASS 4/4`.

## BREED-001 · Giao dịch Lai Rồng

- **Tĩnh** — Base `28fd2abc52317057e8a8443246f5bcfa9c14560a`, mã `7d714a742c7a0af2111854f77df2b9b188cd8233`. Compile C# 9 với `netstandard2.1` và API tham chiếu Unity, 0 lỗi và 0 cảnh báo. GitHub Actions chỉ kiểm tra quy trình.
- **Tự động ngoài Unity** — .NET SDK 8.0.100 chạy [DragonBreedingChecks](../../Assets/Tests/DragonBreedingChecks.cs), đạt `BREED-001 PASS 4/4`. Các nhóm đối chiếu bảng giá mẫu và toàn bộ 10.800 tổ hợp cấp trứng/sao bố mẹ, lệnh sai/thiếu kho, rollback lỗi thay file, retry sau lỗi, chặn giao dịch lặp sau restart, Baby song hệ qua chúc phúc và ấp, di trú v3 giữ dữ liệu cũ. DRAGON-001, FOOD-001 và LIFE-001 đều đạt 4/4.
- **Unity 6000.3.28f1** — Chưa có Editor trong môi trường Codex. Áp dụng `unity-tests` bằng runner Edit Mode của repo vì project chưa có Unity Test Framework và CI hiện dùng bộ kiểm tra ownership. Chạy `Unity -batchmode -projectPath <project> -executeMethod DragonIslandReborn.DragonBreedingValidation.RunBatch -logFile <log-mới>` hoặc menu **Dragon Island → Baseline → Run dragon breeding checks**. Xác minh exit 0, bốn marker nhóm và `BREED-001 PASS 4/4`. Smoke Play Mode dành cho PR nối scene.

## COMMON-COMBAT-001 · Bộ rồng phổ biến

- **Tĩnh** — Base `38bd96c81bcf695ccfe61734d445eca182852156`. Đối chiếu ba mô tả kỹ năng trong ảnh, luật Adult và Rồng Lửa theo GDB. Compile C# 9 `netstandard2.1` với API tham chiếu Unity, 0 lỗi và 0 cảnh báo.
- **Tự động ngoài Unity** — .NET 8 chạy [CommonDragonCombatChecks](../../Assets/Tests/CommonDragonCombatChecks.cs) và đạt 4/4 nhóm CATALOG, IMPACT, ATTACK-SLOW, STATUS. Kiểm tra HP, Adult/Baby, tầm đánh, đòn hụt, sát thương một lần khi va chạm, HP về 0, hồi đòn kéo dài và thời điểm hiệu ứng hết hạn. Các suite DRAGON-001, FOOD-001 và LIFE-001 cũng đều đạt 4/4.
- **Unity 6000.3.28f1** — Chờ chạy Editor. Dùng `Unity -batchmode -projectPath <project> -executeMethod DragonIslandReborn.CommonDragonCombatValidation.RunBatch -logFile <log>` hoặc menu **Dragon Island → Baseline → Run common dragon combat checks**. Kỳ vọng exit 0 và marker `COMMON-COMBAT-001 PASS 4/4`.
- **Hồi quy khi đồng bộ PR #19** — Áp dụng `unity-tests` với runner của dự án. Gộp `main` tại `d9d0fcc`, chạy lại .NET 8 trên bản gộp. COMMON-COMBAT-001, BREED-001, DRAGON-001, FOOD-001 và LIFE-001 đều đạt 4/4. Compile tham chiếu `netstandard2.1` đạt 0 lỗi và 0 cảnh báo. Unity Editor chưa chạy.

## FIRE-MOTION-RECOVERY · Khôi phục Rồng Lửa

- **Tĩnh** — Base `cfd2fdc2de889cb5abcb12a9e7c6720cd9b81ad0`. Kiểm SHA-256 trong gói nguồn, đối chiếu RGBA tất cả pose Adult/VFX web với các ô atlas và pose nghỉ Baby với composite FireRig46. Pack lại với Pillow 13.0 và đối chiếu byte. Rà timing, pivot, kích thước, metadata và GUID của hai prefab variant. C# 9 `netstandard2.1` compile runtime trên API tham chiếu, 0 lỗi/0 cảnh báo. Năm bộ logic DRAGON-001, FOOD-001, LIFE-001, BREED-001 và COMMON-COMBAT-001 đều đạt 4/4 trên .NET. Kiểm tra workflow chỉ rà quyền sở hữu và hồ sơ.
- **Gate ngoại tuyến** — Có PNG side-by-side, overlay, silhouette XOR và phép chiếu quad v8 cùng mật độ camera. Hai GIF xuất từ atlas ở tốc độ thường và 0,35× có cả hai hướng. Đây là bằng chứng dữ liệu nguồn, khung hình và pha, chưa thay thế capture từ prefab Unity.
- **Unity 6000.3.28f1** — Editor không có trên Codex Cloud. Lệnh `Unity -batchmode -projectPath <project> -executeMethod DragonIslandReborn.Art.FireDragon.Editor.FireMotionRecoveryQA.RunBatch -logFile <log>` kỳ vọng exit 0 và `FIRE-MOTION-RECOVERY PASS 3/3`. Mở **Dragon Island → Fire Dragon → Open Motion Recovery Preview** rồi Play và chạy ma trận trong [handoff](../Handoffs/FIRE-MOTION-RECOVERY.md). Compile Editor, Play Mode, capture, Đảo 1, battle và hiệu năng cần bằng chứng riêng.

## FIRE-MOTION-PREVIEW-FIX · Nạp prefab

- Ảnh từ máy người dùng trên baseline `ae97ae8` xác nhận menu dừng với `Missing real prefab variant for Adult`.
- Kiểm tra tĩnh đối chiếu cây đối tượng, mọi file ID nội bộ và tham chiếu ngoài của hai prefab với bản v8, rồi xác minh component recovery được gắn trực tiếp vào đúng root cùng GUID prefab đã phát hành.
- Unity 6000.3.28f1 chờ xác minh import, batch và Play Mode trên máy local. Chạy lại menu mở preview hai lần để xác nhận đường dùng lại asset hợp lệ.

## FIRE-MOTION-SMOOTHING · Nội suy pose

- Kiểm tra tĩnh 14 atlas dịch chuyển có bốn kênh dữ liệu tuyến tính, gồm cả kênh alpha. Pack lại bằng OpenCV 4.11 và đối chiếu byte. Mã C# runtime compile trên API tham chiếu với 0 lỗi và 0 cảnh báo.
- Chạy kiểm tra hàm thời gian trích trực tiếp từ runtime trên .NET. Các vòng Walk/Fly có pose trung gian, nối về pose đầu, Idle giữ nhịp, Attack giữ pose mở hàm tại 0,60 giây và giữ pose cuối. GIF 0,35× so song song bản đổi pose thẳng với nội suy CPU cùng công thức, dùng để kiểm mắt và cánh trước khi vào Unity.
- Unity 6000.3.28f1 chưa chạy trong Cloud. Runner `DragonIslandReborn.Art.FireDragon.Editor.FireMotionRecoveryQA.RunBatch` thêm kiểm tra timing, texture và gắn shader khi có thiết bị đồ họa. Kỳ vọng `FIRE-MOTION-RECOVERY PASS 3/3`. So Walk, Fly, Attack và bật chín rồng trong scene Motion Recovery để ghi nhận hình ảnh và hiệu năng.

## FIRE-MOTION-CLEAN-SILHOUETTE

- Dùng `sprite-animation-pipeline` và `unity-tests`. Xác minh bản xuất từ 36 pose Adult giữ mọi giá trị RGB và kích thước frame. Có 26 pose thay đổi alpha ở cụm pixel nhỏ và vùng matte phía gáy. Mẫu Walk 1 tại (176, 152) từ alpha 255 về 0. Không đổi dữ liệu atlas Baby, VFX, catalog, rig, prefab hoặc animation timing.
- Mẫu tổng hợp hai silhouette tách rời kiểm qua bảy mức nội suy. Mỗi mẫu chỉ giữ vùng phủ từ một pose nguồn. Chạy lại pipeline atlas và displacement rồi so byte. Ảnh trước/sau và GIF 0,35× là bản xuất ngoại tuyến.
- Unity 6000.3.28f1 chưa chạy trong workspace này. Hồi quy local dùng `FireMotionRecoveryQA.RunBatch` và preview, kiểm Walk/Fly/Idle/Hungry, hai hướng, 0,35× và 1×.

## FIRE-MOTION-STABLE-POSES

- Đối chiếu ảnh Unity sau PR #26 với atlas Hungry. Kiểm cả bốn pose. Tại điểm mẫu bên trong khe, alpha đổi từ 255 xuống 0. Màu RGB và các điểm mẫu trên tai, cổ và cánh giữ nguyên. Atlas đóng gói khớp đầu ra pipeline.
- Runtime C# compile trên API tham chiếu. Kiểm tra tĩnh không còn đường gọi shader warp. Editor runner đã đổi sang kiểm pose gốc ở giữa/cuối đoạn và renderer chuẩn trong Fly/Hungry. Giữ mốc nhả 0,60 giây. Unity 6000.3.28f1 và Play Mode chưa chạy ở Codex Cloud.
