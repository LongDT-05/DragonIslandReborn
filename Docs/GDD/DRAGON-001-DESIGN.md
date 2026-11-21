# DRAGON-001 · Thiết kế và tiến độ

Mô hình kỹ thuật đầy đủ và Shared Contracts bên dưới là **PROPOSED**. Xem trạng thái đã giao ở cuối tài liệu. Luật giữ theo GDB §3.1, §4, §5, §6.1/6.3 và §7.2. Bắt đầu triển khai khi [gate GDB-002](GDB-002-BASELINE.md#smoke-test-play-mode-trên-antigravity) có bằng chứng và hai bên thống nhất phần Shared cần dùng.

## Mô hình dữ liệu đề xuất

| Thành phần | Dữ liệu và bất biến |
| --- | --- |
| Dragon | `DragonId` là chuỗi GUID bất biến, phát một lần khi tạo cá thể. `SpeciesId` ổn định cho cấu hình và asset; `ElementId` lấy từ dữ liệu thiết kế, biểu thị một hệ cho Baby mới. `Stage` Baby/Adult, `Stars` 1–30, `DisplayName`, `HasBeenBlessed`. ID giữ nguyên qua chuyển vị trí, trưởng thành và save/load. |
| Roster | Một bản ghi theo ID. Mỗi rồng thuộc đúng một vị trí tagged: Island(`IslandId`), Bag, Incubator(`SlotId`). `ChampionId` tùy chọn trỏ tới Adult sở hữu. Chọn đội theo roster Adult kể cả trong túi. Các điều kiện khác phải được thiết kế xác nhận trước khi áp dụng. |
| Island | Sức chứa GDB 6→9 qua khúc gỗ. Lưu tiến độ sức chứa riêng với 4 ô công trình. Khi chuyển rồng từ túi phải kiểm số rồng trên đảo theo state mới nhất. |
| Incubation | Một slot giữ một `DragonId`. Lưu trạng thái và thời điểm kết thúc UTC đã được gameplay tính để phục hồi qua phiên. Huỷ/thu phải đối chiếu slot và ID hiện tại. Thu hoàn tất là giao dịch duy nhất trưởng thành +1★ có trần 30 và nhả slot. Đích sau thu và quy tắc dùng thời gian offline cần xác nhận trước khi nối luồng chính thức. |
| Progression | Theo dõi giá trị/điều kiện đói do Codex xác định sau duyệt. Snapshot có thể hiển thị khả năng ra lệnh và lý do khóa. Giữ chi phí, thời gian và ngưỡng chưa duyệt ngoài dữ liệu mặc định chính thức. |

## Lưu và tương thích

- Đề xuất save mới versioned, một snapshot chứa roster, vị trí, đảo, slot, tiến trình và dữ liệu giao dịch cùng phiên bản. Validate ID trùng/tham chiếu treo, trường bắt buộc và version trước khi đổi state. Dữ liệu version mới hơn hoặc lỗi trả trạng thái phục hồi, giữ bản gốc, tránh ghi đè mặc định.
- Adapter migration đọc bản cũ từ khóa Construction.v1 khi chưa có save mới. Validate và làm bản sao fixture trước khi dùng. Giữ wallet, bốn ô và timestamps. Lưu bản mới ở đích riêng, chỉ coi migration thành công sau đọc lại. Không ghi đè khóa cũ. Deck/túi phiên demo không có bản ghi sở hữu đã lưu để tự nhập. Bản vá lịch sử cần mẫu riêng và quyết định riêng.
- Đề xuất ghi file tạm cùng thư mục, flush, thay bản chính theo API nền tảng đã kiểm thử và giữ bản hợp lệ gần nhất. Chỉ phát kết quả thành công sau commit bền vững. Một tác vụ ghi tại một thời điểm. Khi retry một giao dịch kinh tế, dùng operation ID và kết quả đã ghi theo vòng đời được thống nhất; stale revision không tự thực hiện lại. Test lỗi ghi/đọc, file hỏng hoặc version lạ, thao tác lặp, restart đang ấp và fixture PlayerPrefs từ baseline.

## Shared Contracts để review

| Bề mặt đề xuất | Payload và lifecycle |
| --- | --- |
| Read model | `RosterSnapshot` immutable có `Revision`, previews theo ID gồm loài, hệ, stage, sao, tên, vị trí, slot và khả năng thao tác. `IslandSnapshot` có số đang dùng/trần; `IncubatorSnapshot` có slot, phase, deadline tùy chọn. Bind UI từ snapshot hiện tại ngay khi attach; unsubscribe khi detach hoặc đổi scene. Revision mới nhất thắng. |
| Commands | UI gửi intent `RenameDragon`, `MoveToBag`, `PlaceOnIsland`, `SetChampion`, `Assign/Start/CollectIncubation` với ID, `OperationId`, revision và tham số cần thiết. Gameplay trả accepted/rejected và mã lý do ổn định như capacity, invalid stage, slot conflict, stale, unavailable, persistence failure. UI dịch chuỗi và đọc snapshot cập nhật sau commit. |
| Presentation | State visual theo DragonId/stage/species và facing trái/phải; cue start/finish/cancel có operation ID để Gemini chống phát lặp. Khi reconnect dùng snapshot để khôi phục pose hiện tại. Gemini có thể mock dữ liệu, dùng hành vi fallback tĩnh khi thiếu clip và giữ socket role miệng cho task Fire riêng. Cue chỉ điều khiển hình ảnh; gameplay xác định thời gian, vị trí và kết quả. Baby không nhận cue Combat Attack. |

Gemini có thể mock màn túi, menu rồng và chuyển pose từ payload trên. Tên type/API, ownership adapter, event ordering, wiring scene/prefab và serialization cần Codex–Gemini đồng thuận trước khi đưa vào `Assets/Scripts/Contracts/`. Test contract bằng snapshot giả, scene detach/reattach, revision đến trễ, cue lặp/hủy và lệnh bị từ chối. Hành vi UI/rig phải giữ hình và bố cục hiện tại.

Lát cắt đầu tiên sau gate: dữ liệu + migration fixture → tạo ID và đổi vị trí → snapshot cho túi/đảo. Ca nghiệm thu gồm save/load cùng ID, không đếm trùng, từ chối vượt sức chứa và lệnh cũ. Lát cắt ấp và giao dịch nối sau khi chốt các quyết định còn mở. [Backlog](DEVELOPMENT-BACKLOG.md)

## Lát cắt 1 · Đã triển khai

Gate GDB-002 đạt theo [báo cáo Gemini](../Handoffs/GDB-001.md#test-results) và [PR #5](https://github.com/LongDT-05/DragonIslandReborn/pull/5). Trạng thái toàn hệ thống là **IN DEVELOPMENT**.

- [DragonRoster](../../Assets/Scripts/Gameplay/Dragons/DragonRoster.cs) quản lý hồ sơ có GUID, loài, hệ, stage Baby/Adult, 1–30 sao, tên và trạng thái chúc phúc. Snapshot chỉ đọc gồm vị trí Đảo 1/Túi, sức chứa, Champion và danh sách Adult sở hữu. Đội hình thực tế là phạm vi combat.
- Gameplay có lệnh cấp cá thể, đổi tên, chuyển Túi/Đảo, chọn Champion và áp dụng từng lượt nâng khúc gỗ đã được cấp quyền. Đảo bắt đầu 6 chỗ và tăng tối đa 9. Không có chính sách đói mặc định nên thao tác cất từ đảo bị từ chối đến khi gameplay cung cấp điều kiện. Các lệnh kiểm tra revision hiện tại dưới khóa lưu.
- [DragonRosterStore](../../Assets/Scripts/Gameplay/Dragons/DragonRosterStore.cs) lưu schema v1 vào `dragon-roster.json` dưới `Application.persistentDataPath` khi dùng [UnityDragonRoster.Open](../../Assets/Scripts/Gameplay/Dragons/UnityDragonRoster.cs). Save cũ hợp lệ được lưu nguyên văn làm bản đối chiếu trong lần khởi tạo. PlayerPrefs tiếp tục là nguồn của ví và bốn ô công trình. Roster ban đầu rỗng vì GDB-002 xác nhận túi demo chưa lưu.
- Ghi file tạm cùng thư mục, flush, xác minh rồi thay file chính và giữ một bản backup. Save lỗi, version lạ hoặc file chính thiếu nhưng backup còn sẽ khóa ghi. Backup có đường đọc riêng cho việc phục hồi. Lệnh trả thành công sau khi thay file.
- UI gameplay, schema Shared, wiring Đảo 1, phục hồi chủ động và luồng lồng ấp thật để ở các lát tiếp theo. Đầu vào `OperationId` và journal xuyên phiên cần được chốt cùng adapter giao dịch. Lát hiện tại kiểm tra stale revision và thao tác lặp trên vị trí/cùng Champion.

Xem [kiểm thử](TESTING.md#dragon-001--hồ-sơ-rồng) và [handoff cho Gemini](../Handoffs/DRAGON-001.md).
