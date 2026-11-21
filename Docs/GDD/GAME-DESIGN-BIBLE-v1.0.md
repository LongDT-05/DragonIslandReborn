# DRAGON ISLAND: REBORN
## GAME DESIGN BIBLE — VERSION 1.0

**Ngày tổng hợp:** 17/11/2026  
**Nền tảng phát triển:** Unity 6.3 LTS  
**Tên project:** DragonIslandReborn  
**Trạng thái:** Tài liệu thiết kế đang được cập nhật

---

# 1. TẦM NHÌN DỰ ÁN

## 1.1. Mục tiêu

Dragon Island: Reborn là trò chơi 2D lấy cảm hứng trực tiếp từ **Đảo Rồng Zing Me**, với mục tiêu tái hiện những trải nghiệm đặc trưng của trò chơi cũ, đồng thời nâng cấp hình ảnh, animation, giao diện và một số hệ thống gameplay.

Định hướng đã chọn: **Đảo Rồng phiên bản nâng cấp**.

Trò chơi không được tự ý chuyển sang phong cách quản lý rồng của Dragon City hoặc thay đổi các cơ chế cốt lõi đã thống nhất.

## 1.2. Nguyên tắc phát triển

1. Ưu tiên cơ chế Đảo Rồng Zing Me và video/hình ảnh tham chiếu mà người dùng cung cấp.
2. Gameplay đã duyệt phải được bảo toàn khi cập nhật phiên bản.
3. Không tự thiết kế lại ngoại hình rồng đã được duyệt.
4. Phân biệt rõ nguyên tắc gameplay với giải pháp kỹ thuật tạm thời.
5. Tính năng mới không được làm hỏng chức năng cũ.
6. Ưu tiên tạo bản cập nhật Unity thực sự chạy được, thay vì chỉ trình diễn hình ảnh.
7. Mỗi phiên bản cần có một gói cập nhật ZIP rõ ràng, hướng dẫn cài đặt và kiểm tra lỗi.
8. Không tuyên bố đã kiểm thử trong Unity Editor nếu chưa thực hiện.
9. Với cơ chế chưa được xác nhận, phải hỏi người dùng thay vì tự quyết định.

---

# 2. TRẠNG THÁI THIẾT KẾ

Sử dụng bốn trạng thái:

**ĐÃ DUYỆT:** Quy tắc hoặc thiết kế đã được người dùng xác nhận; không tự ý thay đổi.

**TẠM DUYỆT:** Được chấp nhận để tiếp tục phát triển, nhưng chưa phải nghiệm thu cuối cùng.

**ĐANG PHÁT TRIỂN:** Đã có prototype hoặc giải pháp thử, chưa được xác nhận hoàn thiện.

**CHƯA QUYẾT ĐỊNH:** Cần tiếp tục thảo luận trước khi triển khai chính thức.

Một cơ chế có thể đã được duyệt về mặt thiết kế nhưng chưa được kiểm chứng đầy đủ về mặt lập trình.

---

# 3. HỆ THỐNG ĐẢO

## 3.1. Sức chứa rồng

- Mỗi đảo có sức chứa ban đầu là **6 rồng**.
- Có thể nâng cấp tối đa lên **9 rồng**.
- Nâng cấp thông qua công trình hình **khúc gỗ rỗng**.
- Khúc gỗ mặc định cấp 1.
- Cấp độ và giao diện nâng cấp chỉ xuất hiện khi tương tác.

**Trạng thái:** Đã thống nhất về thiết kế.

## 3.2. Ô xây dựng

Mỗi đảo có bốn vị trí xây dựng cố định.

Có tối đa hai công trình cùng loại trên một đảo.

Bốn loại công trình:

| Công trình | Giá xây dựng |
|---|---:|
| Cây vàng | 1.000 vàng |
| Nấm EXP | 10.000 vàng |
| Mỏ Hổ Phách | 10.000 vàng |
| Mỏ Thạch Anh | 20.000 vàng |

Các công trình có thể nâng cấp đến cấp 30.

## 3.3. Đảo 1

Đảo đầu tiên có chức năng đặc biệt liên quan đến trứng, lai tạo và ấp rồng Baby.

Các yêu cầu giao diện đã thống nhất:

- Bốn biển nhỏ có chữ **ĐẤT TRỐNG** tại các vị trí chưa xây.
- Không dùng dấu cộng lớn thay cho biển.
- Khúc gỗ nâng cấp đặt gần góc dưới bên trái.
- Trứng tương tác phát sáng tại khu vực phía trên bên trái.
- Bố cục đảo đủ rộng và có vùng biển xung quanh.
- Rồng có thể đi ngang hoặc đi đè lên khu vực công trình.
- Giữ tỷ lệ và cách bố trí đảo đã được duyệt, trừ khi người dùng yêu cầu chỉnh sửa.

## 3.4. Tương tác rồng trên đảo

Người chơi có thể:

- Nhấn vào rồng để mở menu chức năng.
- Giữ và kéo rồng đến vị trí khác.
- Thả rồng ở bất kỳ vị trí nào, kể cả dưới biển.
- Nếu bị thả xuống biển, rồng tự tìm đường bơi hoặc bay trở lại đất liền.

Rồng sinh hoạt với các hành vi phù hợp như đi, bay, ăn, nghỉ, ngủ và chớp mắt.

Rồng chỉ đổi hướng trái/phải theo thiết kế 2D hiện tại.

---

# 4. MENU TƯƠNG TÁC RỒNG

Menu tròn khi nhấn vào rồng có năm chức năng:

1. **Vương miện:** Đặt làm Champion.
2. **Ngọc:** Trang bị ngọc, phát triển ở giai đoạn sau.
3. **Tờ giấy:** Đổi tên rồng.
4. **Túi:** Cất rồng vào kho, chỉ thực hiện khi rồng đủ điều kiện đói.
5. **Dấu hỏi:** Xem thông tin rồng.

Nhấn ra ngoài để đóng menu.

Rồng đã cất trong túi có thể được kéo ra đảo nếu đảo còn sức chứa.

---

# 5. HỆ THỐNG RỒNG

## 5.1. Hai giai đoạn phát triển

**Baby:**
- Sinh hoạt trên đảo.
- Có thể ăn, đi lại, nghỉ, ngủ và tương tác.
- Không được tham gia chiến đấu.
- Không sử dụng Combat Attack.
- Không xuất hiện trong danh sách lựa chọn đội hình chiến đấu.

**Adult:**
- Sinh hoạt trên đảo.
- Được tham gia PvE và PvP.
- Có thể được chọn làm Champion.
- Có kỹ năng và animation chiến đấu.

**Đây là quy tắc bắt buộc, không được thay đổi.**

## 5.2. Nuôi rồng Baby

Hai phương pháp phát triển đã thống nhất:

- Cho rồng ăn bằng cách thả thức ăn trên đảo.
- Sử dụng lồng ấp để phát triển Baby thành Adult.

## 5.3. Sao của rồng

Số sao tối đa: **30 sao**.

Quy tắc ví dụ đã thống nhất:

- Adult 1★ + Adult 1★ có thể tạo Baby 1★.
- Baby 1★ trưởng thành thành Adult 2★.
- Khi Baby trưởng thành, tăng thêm một sao.

Các công thức xác suất chi tiết cho tất cả trường hợp chưa được xác nhận đầy đủ trong tài liệu này.

---

# 6. LAI TẠO VÀ TRỨNG

## 6.1. Lai tạo

Hai Adult tham gia lai tạo để tạo ra **Baby trực tiếp**.

Không tạo vật phẩm trứng riêng sau mỗi lần lai.

Nguyên tố Baby là một trong hai nguyên tố của bố mẹ, theo xác suất quy định.

## 6.2. Cấp độ trứng

Trứng tại Đảo 1 có tối đa **10 cấp**.

- Cấp 1–5: Giới hạn sao tương đối rộng, hỗ trợ người chơi mới.
- Cấp 6–10: Giới hạn sao hẹp hơn.

Mục đích nâng cấp là mở giới hạn sao Baby và khả năng lai tạo rồng sao cao.

Thông số chính xác từng cấp cần được lưu trong bảng cân bằng gameplay riêng trước khi triển khai hoàn chỉnh.

## 6.3. Chúc phúc

Baby mới sinh có thể được chúc phúc **một lần duy nhất**.

- Chúc phúc tăng **1 sao**.
- Tiêu hao tài nguyên Huyền Tinh.
- Ví dụ: Baby 1★ được chúc phúc thành Baby 2★, sau khi trưởng thành thành Adult 3★.

Giao diện Baby có các chức năng liên quan như **Chúc phúc**, **Cất rồng**, **Bán rồng**.

Chức năng bán cần hiển thị số vàng nhận được và yêu cầu xác nhận.

## 6.4. Tài nguyên

- Hổ Phách: Sử dụng cho lai tạo tới 15★.
- Thạch Anh: Sử dụng cho lai tạo từ 16★ đến 24★.
- Tài nguyên cho 25★–30★: **Chưa quyết định**.

---

# 7. HỆ THỐNG CHIẾN ĐẤU

## 7.1. Chế độ

**PvE:** Đánh boss, vượt ải và các trận đấu với hệ thống.

**PvP:** Đấu người chơi, bao gồm hệ thống xếp hạng lôi đài.

Trong PvP, người chơi có thể khiêu chiến người có thứ hạng cao hơn. Nếu chiến thắng, người chơi chiếm vị trí tương ứng theo cơ chế xếp hạng đã thống nhất.

## 7.2. Chuẩn bị đội hình

Danh sách lựa chọn phải bao gồm toàn bộ rồng **Adult** mà người chơi sở hữu, kể cả rồng đang nằm trong túi.

Không chỉ liệt kê rồng đang ở trên đảo.

Số lượng triệu hồi tối đa phụ thuộc sức chứa đảo, từ 6 đến 9 rồng.

Người chơi có thể chọn số rồng thấp hơn mức tối đa.

**Baby tuyệt đối không được chọn để chiến đấu.**

## 7.3. Triệu hồi

Sử dụng một nút triệu hồi chính.

- Nhấn hoặc giữ để triệu hồi rồng theo đội hình.
- Khi tất cả rồng đã được triệu hồi, nút chính được chuyển sang chức năng hồi sinh trong PvE.

Cơ chế hồi sinh cần được xác nhận điều kiện tài nguyên cụ thể trước khi hoàn thiện.

## 7.4. Champion và sư phụ

Mỗi người chơi có thể chọn Champion đại diện.

Người chơi mới có thể mượn Champion của sư phụ trong PvE.

Champion được mượn:

- Có nút triệu hồi riêng.
- Khi chết sẽ biến mất.
- Không được hồi sinh trong trận.
- Không được hiển thị như rồng hồi sinh thông thường.

## 7.5. Thần Long Hộ Bảo

Mỗi phe có một trụ Thần Long Hộ Bảo.

Trụ chỉ được phép bị tấn công khi phe phòng thủ không còn rồng đang bảo vệ trên chiến trường.

Khi HP của trụ giảm về 0, trụ sụp đổ.

**Trụ không được dùng làm điểm neo cố định để xác định vị trí chiến đấu tuyến sau.**

## 7.6. Hệ thống kỹ năng chủ động

Người chơi có thể trang bị tối đa ba chức năng/kỹ năng hỗ trợ chiến đấu.

Các chức năng có thời gian hồi và tự kích hoạt khi sẵn sàng theo thiết kế đã thảo luận.

Danh sách kỹ năng và thông số cụ thể chưa hoàn thiện.

---

# 8. AI CHIẾN ĐẤU BA TUYẾN

**Nền tảng hiện tại:** Fire Combat 4.4 — Role-Based Engagement.

**Trạng thái:** Tạm duyệt.

## 8.1. Ba vai trò

**Front — Tuyến trước**

Rồng tiếp cận mục tiêu gần, phù hợp các đòn cận chiến và kỹ năng tầm ngắn.

**Middle — Tuyến giữa**

Rồng sử dụng kỹ năng tầm trung và dừng ở khoảng cách phù hợp với mục tiêu.

**Rear — Tuyến sau**

Rồng sử dụng kỹ năng tầm xa, dừng từ xa khi đã có mục tiêu trong tầm tấn công.

## 8.2. Những nguyên tắc bắt buộc

1. Vai trò chiến đấu là thuộc tính của loài rồng hoặc cấu hình chiến đấu, không dựa vào thứ tự triệu hồi.
2. Rồng tuyến sau được triệu hồi đầu vẫn chủ động dừng khi mục tiêu vào tầm.
3. Rồng tuyến trước được triệu hồi sau có thể tiến vượt rồng tuyến sau.
4. Mỗi rồng có nhịp tấn công độc lập.
5. Không dùng cơ chế thay phiên nhau đánh.
6. Khi mục tiêu chết, rồng tự tìm mục tiêu mới.
7. Khi mục tiêu mới ở ngoài tầm, rồng có thể tiếp tục tiến.
8. **Không tự động bay lùi hoặc đi lùi để giữ khoảng cách.**
9. Chỉ lùi khi chịu kỹ năng đẩy lùi hoặc một cơ chế đặc biệt được thiết kế và duyệt riêng.
10. Không xác định vị trí tuyến sau bằng khoảng cách cố định từ trụ.
11. AI phải tương thích với bản đồ chiến đấu dài hơn trong tương lai.

## 8.3. Cấu hình AI dự kiến

Mỗi loài rồng cần các tham số như:

- `CombatRole`: Front / Middle / Rear.
- `MovementType`: Ground / Flying.
- `AttackRange`: Tầm kỹ năng.
- `EngagementRange`: Khoảng cách bắt đầu giao chiến.
- `AttackInterval`: Nhịp tấn công.
- `TargetMode`: Đơn mục tiêu hoặc đa mục tiêu.

Tên trường và cách tổ chức code có thể thay đổi khi tái cấu trúc, nhưng ý nghĩa gameplay phải được bảo toàn.

---

# 9. RỒNG LỬA — THIẾT KẾ CHÍNH THỨC

## 9.1. Ngoại hình

Rồng Lửa sử dụng thiết kế đã duyệt:

- Thân đỏ.
- Vùng bụng vàng/cam.
- Cánh mang màu đỏ, cam và vàng.
- Sừng và móng sáng màu.
- Baby đáng yêu, Adult trưởng thành hơn.

Không được tự ý tạo lại một loài rồng có ngoại hình khác.

Tỷ lệ hiển thị đã sử dụng:

- Adult: `1.50`.
- Baby: `0.96`.

## 9.2. Rồng Lửa trong chiến đấu

- Chỉ **Adult** được chiến đấu.
- Thuộc **Rear — tuyến sau**.
- Là rồng **Flying**.
- Luôn ở trên không khi tham chiến.
- Bay đến mục tiêu và dừng trong tầm kỹ năng.
- Không đi bộ hoặc đứng trên mặt đất khi chiến đấu.
- Không tự bay lùi.
- Phun **một cầu lửa vào một mục tiêu** cho mỗi lần tấn công.
- Mỗi rồng tự duy trì thời gian hồi đòn.
- Sát thương tính khi cầu lửa chạm mục tiêu.
- Khi mục tiêu chết, đổi mục tiêu theo AI.
- Không thực hiện cú đấm hoặc đánh cận chiến thay cho cầu lửa.
- Khi chết, hóa thành một đốm khói rồi biến mất.

## 9.3. Quy tắc chết và hồi sinh

Trong PvE:
- Rồng đủ điều kiện có thể hồi sinh.
- Biểu tượng chết chuyển sang trạng thái hồi sinh và hiển thị tài nguyên yêu cầu.

Trong PvP:
- Rồng chết biến mất.
- Biểu tượng chuyển thành đầu lâu.
- Không hồi sinh trong trận.

## 9.4. Animation sinh hoạt trên đảo

Cần bao gồm:

- Idle.
- Walk.
- Fly.
- Eat.
- Rest.
- Sleep.
- Blink.
- Các tương tác phù hợp với hệ thống đảo.

Baby và Adult cần có chuyển động riêng phù hợp với hình dáng.

## 9.5. Animation chiến đấu Adult

Chuỗi Combat Attack mong muốn:

1. Lấy đà.
2. Thân nhún nhẹ về phía trước.
3. Đầu chuyển động theo hướng mục tiêu.
4. Hàm mở.
5. Phun cầu lửa từ vị trí miệng.
6. Thân, đầu và hàm trở lại tư thế bay.

Trong suốt quá trình, hai cánh vẫn duy trì chuyển động bay.

Động tác nhún là biến đổi hình ảnh, không làm thay đổi vị trí giao chiến thực tế.

**Baby không được có Combat Attack.**

---

# 10. RIG VÀ ANIMATION 2D

## 10.1. Mục tiêu

Chân, cánh, đầu, hàm và đuôi phải có chuyển động độc lập và tự nhiên.

Không coi việc làm toàn bộ sprite nhún lên xuống là hệ rig hoàn chỉnh.

## 10.2. Những vấn đề từng gặp

Các bản thử rig 2.0A–2.0K gặp vấn đề về tách bộ phận và hở khớp.

Những bản animation sau đó sử dụng thay frame hoặc biến dạng hình để duy trì chuyển động, nhưng chưa giải quyết triệt để vấn đề khớp.

## 10.3. Fire Rig 4.6

Đã xây dựng rig phân lớp sử dụng Transform cho các bộ phận như chân, cánh và đuôi.

Đây chưa phải hệ xương Sprite Skin với lưới biến dạng hoàn chỉnh.

Bản 4.6b bổ sung preview nhiều trạng thái cho Baby và Adult.

**Trạng thái:** Đang phát triển, chưa nghiệm thu chất lượng chuyển động.

## 10.4. Fire Rig 4.6c

Mục tiêu:

- Khớp đầu và hàm của Adult.
- Animation Attack có biểu cảm.
- Nhún thân và phối hợp cánh/đuôi.
- Đồng bộ miệng với thời điểm xuất hiện cầu lửa.
- Không hở khớp, không biến dạng ngoại hình.
- Tích hợp vào chiến đấu thật, không chỉ scene preview.

**Trạng thái:** Chưa được xác nhận hoàn thành.

---

# 11. LỊCH SỬ PHÁT TRIỂN GẦN ĐÂY

| Phiên bản | Nội dung | Trạng thái |
|---|---|---|
| Fire Combat 3.7 | Cầu lửa đơn mục tiêu, sát thương khi trúng, hóa khói | Đã triển khai thử |
| Fire Combat 3.8 | Rồng Lửa luôn bay khi chiến đấu | Đã triển khai thử |
| Fire Combat 3.9–4.0 | Điều chỉnh khoảng cách tầm xa | Đã thay thế |
| Fire Combat 4.1–4.2 | Tự lùi giữ tầm | **Thiết kế bị bác bỏ** |
| Fire Combat 4.3 | Giữ tuyến sau theo khoảng cách từ trụ | **Thiết kế bị bác bỏ** |
| Fire Combat 4.4 | AI giao chiến theo vai trò Front/Middle/Rear | **Tạm duyệt** |
| Fire Combat 4.5 | Cải thiện hiệu ứng cầu lửa và điểm phóng | Người dùng xác nhận ổn |
| Fire Rig 4.6 | Rig phân lớp Adult/Baby | Đang phát triển |
| Fire Rig 4.6a | Sửa khung preview | Bản sửa kỹ thuật |
| Fire Rig 4.6b | Preview nhiều trạng thái animation | Đang kiểm thử |
| Fire Rig 4.6c | Expressive Attack cho Adult | Công việc tiếp theo |

**Lưu ý:** Lịch sử này ghi nhận tiến trình và quyết định thiết kế, không chứng nhận mọi phiên bản đã được kiểm thử trực tiếp trong Unity.

---

# 12. NHỮNG ĐIỀU KHÔNG ĐƯỢC TỰ Ý THAY ĐỔI

1. Không biến game thành Dragon City.
2. Không tự thay đổi ngoại hình Rồng Lửa đã duyệt.
3. Không cho Baby chiến đấu.
4. Không cho Rồng Lửa tự lùi giữ khoảng cách.
5. Không biến Rồng Lửa thành rồng đánh cận chiến.
6. Không cho Rồng Lửa đi bộ dưới đất trong chiến đấu.
7. Không xác định tuyến chiến đấu theo thứ tự triệu hồi.
8. Không neo rồng tuyến sau vào trụ của mình.
9. Không biến nhịp đánh độc lập thành đánh theo lượt.
10. Không cho rồng hồi sinh trong PvP.
11. Không cho Champion mượn hồi sinh.
12. Không tự sửa bố cục Đảo 1 đã được duyệt.
13. Không thay animation chớp mắt bằng hiệu ứng sai thiết kế.
14. Không gọi rig là hoàn chỉnh khi còn hở khớp hoặc chuyển động chưa đạt.
15. Không coi thông số thử nghiệm là thông số cân bằng cuối cùng.

---

# 13. CÔNG VIỆC SẮP TỚI

## Mốc A — Hoàn thiện Rồng Lửa

**4.6c — Expressive Attack**

- Hoàn thiện khớp đầu/hàm Adult.
- Tạo animation Attack có lực và biểu cảm.
- Đồng bộ cầu lửa với chuyển động miệng.
- Kiểm tra trong preview và chiến đấu.

**Rig Refinement**

- Hoàn thiện bước chân.
- Làm mượt chuyển động cánh.
- Cải thiện chuyển động đuôi.
- Khắc phục hở khớp.
- Duy trì chất lượng animation Baby và Adult trên đảo.

## Mốc B — Tích hợp hệ Lửa

- Sinh hoạt trên đảo.
- Nuôi lớn Baby.
- Tương tác và menu chức năng.
- Chiến đấu PvE/PvP.
- Kiểm tra triệu hồi, chọn mục tiêu và hồi sinh.
- Kiểm tra hoạt động khi có nhiều Rồng Lửa.

## Mốc C — Final QA

- Kiểm thử các trạng thái animation.
- Kiểm thử chuyển scene.
- Kiểm tra gameplay không bị hồi quy.
- Tối ưu hiệu năng.
- Xác nhận nghiệm thu với người dùng.

**Chưa được đánh dấu hệ Lửa hoàn thiện 100%.**

## Mốc D — Mở rộng dự án

Sau khi hệ Lửa đạt yêu cầu:

- Mở rộng bản đồ chiến đấu theo hướng tham chiếu Đảo Rồng cũ.
- Tăng số loài rồng.
- Áp dụng AI ba tuyến cho các loài mới.
- Phát triển kỹ năng và hiệu ứng riêng từng loài.
- Mở rộng các đảo, hệ thống nuôi dưỡng và tiến trình game.

---

# 14. QUY TẮC DÀNH CHO CHATGPT Ở CÁC CUỘC TRÒ CHUYỆN SAU

Khi tiếp tục Dragon Island: Reborn:

1. Đọc Game Design Bible trước khi thay đổi gameplay.
2. Kiểm tra đúng phiên bản project và các bản vá đã cài.
3. Giữ nguyên nội dung đã duyệt.
4. Nếu có mâu thuẫn giữa phiên bản cũ và quyết định mới, ưu tiên quyết định mới nhất của người dùng.
5. Nếu cần thay đổi một quy tắc đã duyệt, phải xin xác nhận trước.
6. Không tự suy diễn chi tiết chưa được quyết định.
7. Khi triển khai, ưu tiên mã Unity thực tế và ZIP cập nhật rõ ràng.
8. Cung cấp hướng dẫn cài đặt từng bước bằng tiếng Việt.
9. Kiểm tra các chức năng cũ để tránh lỗi hồi quy.
10. Phân biệt kiểm tra mã tĩnh với kiểm thử trong Unity Editor.
11. Duy trì tiến độ bằng các bản cập nhật tích hợp có mục tiêu cụ thể.
12. Không tuyên bố hoàn thiện 100% nếu chưa đạt tiêu chí nghiệm thu.

---

# 15. NGUỒN THAM CHIẾU VÀ GIỚI HẠN

Nguồn chính của tài liệu:

- Các quyết định trong những cuộc trò chuyện phát triển Dragon Island: Reborn.
- Các ảnh chụp Đảo Rồng Zing Me do người dùng cung cấp.
- Video gameplay Đảo Rồng cũ và Đảo Rồng Mobile được sử dụng làm tham khảo.
- Những lần kiểm thử bằng ảnh và video từ Unity.
- Lịch sử các prototype và bản cập nhật.

Tài liệu này ghi lại **những nội dung đã được thảo luận và thống nhất**, không khẳng định đã kiểm chứng đầy đủ toàn bộ hành vi của trò chơi Zing Me gốc.

Những phần chưa xác định chính xác như công thức lai tạo, xác suất, sát thương, cân bằng tài nguyên và thông số kỹ năng cần được nghiên cứu hoặc xác nhận riêng.

**KẾT THÚC GAME DESIGN BIBLE — VERSION 1.0**