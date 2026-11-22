# GDB-002 · Baseline Unity

Base `2e72e703858fd970336f5a485d73aa70c1409343`. Đối chiếu [GDB §3–6](GAME-DESIGN-BIBLE-v1.0.md), [ma trận](DESIGN-TRACEABILITY.md) và [hiện trạng](PROTOTYPE.md). Các giá trị demo dưới đây chỉ dùng phát hiện hồi quy trên prototype.

## Gameplay và lưu hiện tại

- [IslandConstruction](../../Assets/IslandPrototype/IslandConstruction.cs#L258-L332) xây vào ô trống và trừ vàng, chặn công trình cùng loại thứ ba. Nâng cấp có giá và xác suất, thất bại vẫn trừ phí. Thu hoạch cộng tài nguyên theo loại. Bán thu phần đang tích lũy và hoàn giá xây. Các mô tả cũ về nâng cấp miễn phí hoặc thiếu sản lượng trong BAT-DAU không phản ánh đường chạy hiện tại.
- [SaveData/Load/Store](../../Assets/IslandPrototype/IslandConstruction.cs#L44-L61) là JSON dưới khóa `DragonIsland.Reborn.Construction.v1` trong PlayerPrefs. Có vàng, kim cương, EXP, Hổ Phách, Thạch Anh và bốn ô `kind/level/stored/since`. [Load và Refresh](../../Assets/IslandPrototype/IslandConstruction.cs#L163-L241) kiểm tra dữ liệu và tích lũy lại theo UTC. Dữ liệu sai bị thay bằng mặc định khi Awake ghi lại. Không có bản sao lưu trong đường chạy này.
- [BreedingReview](../../Assets/IslandPrototype/BreedingReview.cs) sử dụng deck, ví, túi, tiến trình ấp và thời gian riêng theo phiên. [IslandBreedingReview](../../Assets/IslandPrototype/IslandBreedingReview.cs#L9-L14) tạo instance mới cho scene component. Đóng cửa sổ đang lai hủy lượt, ấp đang chạy tiếp trong cùng phiên. Sau thoát Play hoặc tải scene mới, trạng thái review quay về seed, kể cả rồng đã trưởng thành trong túi demo. Trứng LV12 vẫn là chênh lệch GDB-001.
- Save được xuất từ profile thử và fixture tổng hợp là hai bằng chứng khác nhau. Chỉ save xuất từ Play Mode chứng minh payload đã được ghi từ thao tác thật.

## Kiểm tra tự động trong Editor

Dùng Unity `6000.3.28f1` đã kích hoạt. Đóng Editor của checkout trước khi chạy batch. Từ PowerShell, đặt đường dẫn tuyệt đối đến Editor và checkout ở commit PR, tạo thư mục log ngoài repo, rồi chạy:

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe'
$project = (Get-Location).Path
$evidence = Join-Path ([System.IO.Path]::GetTempPath()) ("GDB-002-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $evidence | Out-Null
$log = Join-Path $evidence 'editor.log'
$run = Start-Process -FilePath $unity -ArgumentList "-batchmode -nographics -projectPath `"$project`" -executeMethod DragonIslandReborn.GameplayBaseline.RunBatch -logFile `"$log`"" -Wait -PassThru
$run.ExitCode
Select-String -Path $log -Pattern 'GDB-002'
```

Trên macOS/Linux, dùng cùng các đối số với executable Unity của máy và log vào đường dẫn tuyệt đối mới. Có thể chạy tương tác qua **Dragon Island → Baseline → Run isolated checks**.

| ID | Kỳ vọng |
| --- | --- |
| BUILD | Menu cân bằng hiện có đạt, bốn ô, bốn giá xây và LV30 đúng, chu kỳ tích lũy không nhân đôi. |
| BREED | Chặn trùng bố/mẹ và lệnh lai lặp, chưa hết thời gian thì chưa có Baby, hủy không ra kết quả. Thử lại ra Baby 1★ từ deck mẫu. Chúc phúc một lần đúng debit; bán chỉ ở màn xác nhận và không bán lặp. |
| INCUBATE | Không đặt trùng, trừ nguyên liệu một lần, chưa tới hạn không thu, tới hạn thu được cùng cá thể, Adult 2★ trong túi; không thể ấp Adult. |
| SAVE | JSON round-trip giữ tiền, tài nguyên, ô trống/đã xây và thời gian. Validator từ chối công trình thứ ba cùng loại, LV31, ví âm và null. Log có JSON fixture tổng hợp. |

Đạt khi exit code 0, cả bốn dòng PASS và tổng `GDB-002 PASS 4/4`, không có lỗi biên dịch hay kích hoạt. Nếu có FAIL, giữ log đầu tiên, ghi ca không chạy. Công cụ gọi mã hiện có qua Unity Editor; kiểm tra SAVE chỉ kiểm tra serialization và validator, còn PlayerPrefs thực tế thuộc ca bên dưới.

## Smoke test Play Mode trên Antigravity

Dùng **tài khoản hệ điều hành thử riêng** có Unity đã kích hoạt để cô lập PlayerPrefs. Unity Desktop lưu theo tên công ty/sản phẩm, nên clone ở thư mục khác vẫn có thể dùng cùng save. Chỉ xuất dữ liệu profile thử, đặt log/JSON ngoài repo.

| ID | Thao tác và kỳ vọng |
| --- | --- |
| PLAY-BUILD | Mở Đảo 1 qua menu Dragon Island. Save mới có 4 ô và 50.000 vàng. Xây 2 Cây vàng, kiểm tra trừ 1.000 mỗi lần và bản thứ ba bị chặn. Nạp ví thử qua menu, dùng kim cương nâng LV1→2 (mốc 100% của prototype), đợi đủ chu kỳ thu sản lượng. Bán một cây, ghi tiền và ô trống. |
| PLAY-BREED | Bấm trứng, chọn hai mẫu khác nhau. Đóng trong khi cast, mở lại và xác nhận chưa có Baby. Lai lại, dùng menu nạp nguyên liệu, chúc phúc tăng một sao, thử lặp. Vào bán, hủy để giữ Baby. Xác nhận bán và kiểm tra thông báo/ví theo kết quả. |
| PLAY-POD | Lai lần nữa, cất Baby, vào Lồng Ấp, chọn Baby và ấp. Thử thu trước hạn. Sau hạn, thu và đối chiếu +1★ đúng một lần và trạng thái Adult. |
| PLAY-RELOAD | Xuất save qua **Dragon Island → Baseline → Export construction test save** trước khi thoát. Thoát Play Mode và đóng Editor, mở lại, chạy Đảo 1 và xuất save lần hai. So wallet, cấp, ô trống và tài nguyên. Kho/timestamp có thể đổi theo sản lượng offline. Đối chiếu túi/pod prototype reset theo phiên và ghi là giới hạn đã biết. |

Ghi SHA, Unity version, OS, từng ID và expected/actual, vị trí log và JSON trước/sau, ảnh nếu cần để chẩn đoán. Cần xác nhận compile và 4/4 ca tự động, đủ bốn ca Play Mode với fixture, và triage mọi sai lệch trước khi mở triển khai DRAGON-001. Giới hạn prototype đã biết được ghi nhận riêng với lỗi baseline mới.

## Kết quả sau khi Gemini xác minh

Gate đạt với Unity 6000.3.28f1 tại commit `7605952`. Cả bốn nhóm batch và bốn ca Play Mode đạt. Xem [log marker, biên bản smoke và JSON PlayerPrefs trước/sau](../Handoffs/GDB-001.md#test-results). [DRAGON-001](DRAGON-001-DESIGN.md) dùng JSON trước khi tải lại làm fixture migration.
