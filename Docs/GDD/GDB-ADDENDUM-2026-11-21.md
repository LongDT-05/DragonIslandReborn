# Dragon Island: Reborn — GDB Addendum

> Các dòng Lai Rồng bên dưới là ghi nhận ngày 21-11. Luật hiện hành nằm ở [Quyết định ngày 22-11-2026](BREEDING-LIFE-2026-11-22.md).

Ngày: 21/11/2026 | Trạng thái: bản bổ sung để chủ dự án review, không thay thế GDB v1.0.

## 1. Nguồn và thứ tự ưu tiên

- `GAME-DESIGN-BIBLE-v1.0.md`: bản gốc 17/11/2026 được khôi phục nguyên văn từ tệp người dùng lưu. Giữ bất biến, trừ khi chủ dự án phát hành phiên bản mới.
- Quyết định mới nhất có xác nhận trực tiếp của chủ dự án được ưu tiên nếu mâu thuẫn; ghi lịch sử thay đổi, không sửa ngầm bản gốc.
- `ROADMAP-2026-11-17.md`: kế hoạch lịch sử, không phải bằng chứng triển khai trên checkout hiện tại.
- Living GDD: theo dõi triển khai, kiểm thử, quyết định mới và liên kết đến mục tương ứng trong Bible.
- Code prototype, video tham khảo và thông số demo không có quyền tự thay đổi luật thiết kế.

## 2. Chỉ mục quy tắc và tiêu chí chống hồi quy

| ID | Nguồn Bible | Quy tắc / tiêu chí | Phân loại |
|---|---|---|---|
| ISL-01 | §3.1 | Mỗi đảo 6 slot, tối đa 9, nâng qua khúc gỗ LV1 mặc định | Đã thống nhất |
| ISL-02 | §3.2 | 4 ô cố định, tối đa 2 công trình cùng loại, max LV30; giá xây 1.000/10.000/10.000/20.000 vàng | Đã thống nhất |
| ISL-03 | §3.3 | Đảo 1 có trứng tương tác; biển ĐẤT TRỐNG, khúc gỗ và trứng đúng vị trí, rồng đi qua công trình | Đã thống nhất |
| ISL-04 | §3.4 | Kéo thả rồng, thả xuống biển tự quay về; hướng trái/phải | Đã thống nhất |
| DRG-01 | §5.1 | Baby không ra trận, không Combat Attack, không có trong danh sách đội; Adult mới đủ điều kiện | Bắt buộc |
| DRG-02 | §5.2–5.3 | Thả thức ăn hoặc ấp để trưởng thành; +1 sao khi lớn; trần 30 sao | Đã thống nhất |
| DRG-03 | §4 | Menu 5 chức năng; chỉ cất khi đủ điều kiện đói; kéo ra nếu còn chỗ | Đã thống nhất |
| BRD-01 | §6.1 | Hai Adult tạo Baby trực tiếp; Baby chỉ nhận một hệ từ bố hoặc mẹ | Đã thống nhất; xác suất chưa chốt |
| BRD-02 | §6.2 | Trứng tối đa LV10; mở cap sao; LV1–5 rộng hơn LV6–10 | Đã thống nhất nguyên tắc; bảng cap chưa chốt |
| BRD-03 | §6.3 | Chúc phúc một lần cho Baby mới sinh, +1 sao, tiêu Huyền Tinh; bán có xác nhận và giá | Đã thống nhất; chi phí chưa chốt |
| BRD-04 | §6.4 | Hổ Phách tới 15 sao; Thạch Anh 16–24; 25–30 chưa chốt tài nguyên | Một phần chưa quyết định |
| CBT-01 | §7.2 | Đội hình lấy tất cả Adult sở hữu gồm trong túi; chọn ít hơn hoặc bằng sức chứa | Đã thống nhất |
| CBT-02 | §7.3, §9.3 | Một nút triệu hồi nhấn/giữ; hết lượt thì hồi sinh PvE; PvP không hồi sinh | Đã thống nhất; giá hồi sinh chưa chốt |
| CBT-03 | §7.4 | Champion mượn PvE có nút riêng, chết biến mất, không hồi sinh | Đã thống nhất |
| CBT-04 | §7.5 | Chỉ đánh Thần Long Hộ Bảo nếu không còn rồng phòng thủ; HP=0 sụp | Bắt buộc |
| CBT-05 | §7.6 | Tối đa 3 kỹ năng hỗ trợ tự kích hoạt khi sẵn sàng | Đã thống nhất nguyên tắc; chi tiết chưa chốt |
| CBT-06 | §7.1 | PvP khiêu chiến hạng cao, thắng chiếm vị trí tương ứng | Đã thống nhất nguyên tắc |
| AI-01 | §8 | Fire Combat 4.4: Front/Middle/Rear theo vai trò và tầm đến mục tiêu, nhịp độc lập | PROVISIONAL toàn bộ baseline; không thay các bất biến |
| AI-02 | §8.2, §12 | Không tự lùi, không neo trụ, không theo thứ tự triệu hồi, không đánh theo lượt | Bắt buộc; các bản 4.1–4.3 bị bác bỏ |
| FIR-01 | §9.1–9.2 | Adult Lửa Flying Rear, luôn bay, một cầu lửa một mục tiêu, damage khi chạm, không melee, chết hóa khói | Bắt buộc |
| FIR-02 | §9.1, §11 | Ngoại hình Lửa đã duyệt; 4.5 hiệu ứng và điểm phóng xác nhận ổn | Giữ thiết kế; không suy ra toàn bộ combat đã nghiệm thu |
| ART-01 | §9.4–10 | Baby/Adult có animation riêng; chân/cánh/đuôi/đầu/hàm vận động tự nhiên, khớp kín | Yêu cầu chất lượng; rig chưa nghiệm thu |
| ART-02 | §9.5 | Adult lấy đà, nhún, đầu/hàm, cầu lửa từ miệng, cánh tiếp tục vỗ; nhún chỉ là visual | Yêu cầu thiết kế; cần QA |

Các ID là chỉ mục mới để truy vết, không phải phê duyệt mới. Nếu nhãn cụ thể thiếu bằng chứng, Codex giữ nguyên nội dung Bible và yêu cầu chủ dự án xác nhận trước khi đánh dấu APPROVED trong Living GDD.

## 3. Quy tắc bổ sung từ lịch sử trao đổi

- Màn kết quả trận Thắng/Thua có Quay lại và Thống kê; thống kê theo từng rồng gồm sát thương gây ra, nhận vào và hồi máu. Cần đối chiếu quyết định gốc khi nhập Living GDD.
- PvE icon chết màu xanh, có tài nguyên yêu cầu; hồi sinh bằng icon hoặc nút chính sau khi đã triệu hồi hết. PvP icon đầu lâu. Champion mượn không vào danh sách hồi sinh. Cần truy vết nguồn quyết định chi tiết.
- Chủ dự án cho phép cải tiến kỹ thuật, kể cả phân tách lại sprite Lửa, nhưng không thay ngoại hình đã duyệt hoặc luật gameplay. Sau phản hồi 17/11, rig vẫn còn hở và chuyển động thiếu tự nhiên; trạng thái chưa nghiệm thu.
- Mục tiêu ưu tiên: hoàn thiện vòng chơi hệ Lửa xuyên scene thật trước khi nhân rộng. Không coi Fix04b chạy ổn là bằng chứng rig/combat hoàn thiện hoặc đã có trên main.

## 4. Đối chiếu repository hiện tại

Repo LongDT-05/DragonIslandReborn, Unity 6000.3.28f1. Báo cáo Codex 21/11 dựa trên checkout main tại 3a3325a; tài liệu Docs/GDD/README.md, PROTOTYPE.md, OWNERSHIP.md đọc từ GitHub trong lần tổng hợp này.

| Khu vực | Quan sát hiện tại | Việc đối chiếu |
|---|---|---|
| Công trình | BuildingEconomy.cs và IslandConstruction.cs; PlayerPrefs, sản lượng, nâng cấp, UI trộn | So từng luật ISL với code và save thực tế |
| Lai/ấp | BreedingReview.cs, IslandBreedingReview.cs, IslandBreedingVisuals.cs | So BRD, DRG; không bê thông số demo thành chính thức |
| Môi trường | IslandEnvironment.cs | So bố cục/art đã duyệt |
| Combat/đội hình/rig | Tài liệu lịch sử mô tả nhiều bản vá cũ; checkout audit mới không đủ bằng chứng các bản đó có mặt | Kiểm tra tree/source/assets trước khi chọn bản nền; không tuyên bố đã triển khai |
| Save | Audit mới ghi PlayerPrefs ở prototype; kế hoạch cũ ghi JSON/.bak ở bản khác | Không giả định cùng schema; kiểm tra tương thích, không tự xóa dữ liệu |

Tham chiếu: https://github.com/LongDT-05/DragonIslandReborn/pull/1 ; https://github.com/LongDT-05/DragonIslandReborn/blob/main/Docs/GDD/PROTOTYPE.md ; https://github.com/LongDT-05/DragonIslandReborn/blob/main/Docs/OWNERSHIP.md .

## 5. Phối hợp Codex – Gemini

Tuân thủ AGENTS.md, GEMINI.md, Docs/OWNERSHIP.md và Docs/SKILLS.md của repo; không tạo quy tắc song song mâu thuẫn.

- Codex: luật, state, gameplay, test, Living GDD. Gemini: UI, rig, animation, sprite, shader, VFX. Shared: contract, scene/prefab, packages, project settings, runtime hỗn hợp.
- Gameplay xác định kết quả; presentation chỉ phản ánh trạng thái. Animation không tự gây damage, thay nhịp đánh, hồi sinh hoặc di chuyển gameplay. Điểm phóng visual khớp thời điểm sự kiện gameplay; không tự chốt cơ chế sync chưa duyệt.
- Hợp đồng đề xuất (chưa phải API đã duyệt): snapshot chỉ đọc theo ID; command/result; sự kiện bắt đầu/hoàn tất/hủy; socket role cho rig; ID thao tác chống phát VFX lặp. Chốt bằng integration PR trước khi thay vùng Shared.
- Task đọc Bible, handoff và skill liên quan; branch riêng, CI, PR; chủ dự án merge. Không direct push main, không force push, không ghi đè asset/GUID.
- Mỗi task gameplay cập nhật mục tính năng, changelog, hồ sơ kiểm thử và handoff theo quy ước repo. Tách trạng thái thiết kế, triển khai và bằng chứng QA. Chỉ chủ dự án phê duyệt quy tắc mới.
- CI hiện kiểm tra đường dẫn và sự hiện diện tài liệu, có thể bỏ sót gameplay ở đường dẫn không phân loại. Review thủ công vẫn bắt buộc. Branch protection chưa được xác minh hoạt động.

## 6. Thứ tự triển khai đề xuất cho checkout hiện tại

1. Nhập Bible nguyên văn và addendum vào Docs/GDD qua PR tài liệu, Codex lập ma trận truy vết; không sửa gameplay.
2. Chốt baseline Unity thực tế: compile, mở scene, ghi save mẫu, thử xây/nâng cấp/thu hoạch/bán, lai/hủy/ấp; xác định bản rig/combat nào thực sự có trong repo.
3. Tách từng luồng nhỏ của IslandConstruction/IslandBreedingReview qua integration PR, giữ GUID, trình tự state, hành vi hủy và save cũ. Các luật khác Bible ghi chênh lệch, sửa ở task riêng.
4. Hoàn thiện vòng hệ Lửa đảo → nuôi → đội hình → combat → kết quả → lưu/tải; nếu thiếu bản vá lịch sử thì khôi phục có kiểm soát sau audit. Codex làm gameplay, Gemini làm chất lượng hình ảnh song song ở vùng riêng.
5. Cân bằng, PvE progression, khuôn loài mới, mở rộng đảo, online sau khi vòng lõi đạt QA. Roadmap lịch sử chỉ là tham khảo, không mặc định đã phát hành các mốc 4.7–5.1.

## 7. Danh sách quyết định còn mở

Xác suất lai và sao; cap từng cấp trứng; giá/thời gian lai, ấp, chúc phúc, hồi sinh; tài nguyên sao 25–30; điều kiện đói; giá bán; sản lượng và chu kỳ công trình; chỉ số HP/damage/range/interval; phần thưởng và tiến trình PvE; chi tiết kỹ năng hỗ trợ; ngọc, danh hiệu; chức năng đảo khác; loài mới; PvP online và mentor thật; phương án dữ liệu cũ. Không dùng giá trị demo như thông số cuối cùng. Những mâu thuẫn phát hiện phải đưa ra quyết định riêng, không tự hợp thức hóa prototype.

## 8. Điều kiện nghiệm thu chung

Có bằng chứng compile và Play Mode đúng Unity; bảo toàn save/GUID; lặp thao tác không nhân đôi tài nguyên hay sao; Baby không ra trận; AI 4.4/4.5 không hồi quy; PvE/PvP/Champion đúng luật; chuyển động Adult/Baby tự nhiên, không hở khớp, hai hướng, nhiều rồng; visual không đổi kết quả gameplay; vòng chơi thật thay vì preview đơn lẻ. Không tuyên bố hoàn thiện nếu chỉ chạy static/Python. Lần lập tài liệu này không chạy Unity và không sửa mã nguồn.
