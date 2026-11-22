# FIRE-MOTION-RECOVERY · Rồng Lửa Baby và Adult

**IN DEVELOPMENT.** Ngày 22-11-2026, chủ dự án cấp ngoại lệ cho Codex thực hiện technical art riêng của Rồng Lửa theo quy trình Integration. Mục tiêu là dùng tạo hình đã duyệt và đưa chuyển động Motion Demo vào prefab Unity. Quyết định áp dụng cho sprite, mesh, rig, animation, prefab, renderer, shader và VFX của Rồng Lửa. Các luật chiến đấu giữ theo GDB §5.1 và §9.1–9.5. [Handoff](../Handoffs/FIRE-MOTION-RECOVERY.md) · [GDB](GAME-DESIGN-BIBLE-v1.0.md#9-rồng-lửa--thiết-kế-chính-thức)

## Nguồn và lựa chọn kỹ thuật

Gói nguồn `Rong-Lua-Motion-Demo-Source-Handoff.zip` có SHA-256 `d909add54254ce5847a047d3cb4dbc3adad85d34b4742a60ccd9c83d8d8b`. Bản web xuất bản ở commit `848375a79ce47bf3177b5aedd6ceaabecafdd479`. Đọc README, PNG lớp **FireRig46** và ZIP gốc, composite, bốn bảng Adult, file xuất trong `web/dist`, CSS/JS tách trong `web/source-extracted`, prefab/clip Unity, `CHUYEN-DONG-VA-RIG.md`, `web-pivots.json`, `web-timing.json`, `unity-hierarchy.json` và `unity-clip-index.json`. Đã xác minh manifest băm của ZIP. [Motion Demo](https://rong-lua-motion-demo.nettedglade16.chatgpt.site)

| Hướng | Kết quả đối chiếu | Áp dụng |
| --- | --- | --- |
| A · Dùng pose xuất bản | `drawPose()` phát ảnh theo các mốc rời rạc. Bảy clip Adult có 36 ảnh, gồm tám pose bay và tám pose Attack. Các ô giữ đúng offset canvas và RGBA đã giải mã | Rồng Adult dùng trực tiếp pose và timing nguồn. Cánh, chân, hàm và cổ đổi theo từng pose gốc |
| B · Port biến dạng | `makeContinuousSkin()` dùng lưới 8 px, smoothstep cho cổ/hàm/cánh/chân. Canvas dự phòng uốn thân theo hàng và xoay các lớp quanh pivot. Hai nhánh này là chế độ so sánh của web | Baby dùng các lớp RGBA FireRig46. Tạo pose từ pivot chân, cánh, đuôi, mí mắt phủ và biến dạng theo dải của cổ/đầu/hàm. Web xuất bản không có chuỗi pose Baby |
| C · Kết hợp với rig Unity | Prefab tham chiếu trong ZIP thuộc `38bd96c`, có 14 clip và bind pose/weight riêng. Main v8 có thêm Hungry, shader Porter–Duff, 15 renderer skinned và 30 xương mỗi lứa. Thân, cánh và hàm được ghép theo quy cách v8, không có cùng silhouette với pose mặc định trên web | Prefab recovery dùng cấu trúc rig, shadow, death smoke và presenter v8. Bộ sprite vẽ pose giữ đường nét. Rig v8 còn là đường dự phòng khi tắt recovery hoặc thiếu texture |

Tỷ lệ root dùng cấu hình hiện có Adult 1,50 và Baby 0,96. Mật độ ảnh được hiệu chỉnh 345/330 px mỗi đơn vị dựa trên chiều cao pose nghỉ tại cùng camera để đánh giá hình dáng. Ảnh chiếu tĩnh dựng từ `PartSpec` và texture đã pack cho thấy khác biệt ở phân bố thể tích cổ, ngực, thân và mở cánh. Mesh v8 bảo toàn aspect của **từng texture**, nhưng kích thước, vị trí/layer của từng mảnh và weight thay đổi silhouette khi ghép. Phép chiếu này chỉ phản ánh các quad ở bind pose, chưa đo biến dạng sau animation trong Unity. [Builder v8](../../Assets/Art/Dragons/Fire/Editor/FireDragonRigBuilder.cs) · [Tái tạo ảnh và phép chiếu](../../Tools/ArtSources/FireDragon/pack_motion_recovery.py)

## Tích hợp đã giao

- Hai prefab recovery trong `MotionRecovery/Prefabs` có cùng `IDragonRigPresenter`. Mỗi cá thể có trạng thái, pha và cue riêng. Hệ thống dùng chung các sprite đã slice. Baby không có clip hay cue combat. Adult có flight, Attack với cháy ở miệng, recovery và fade dùng khói v8. Rest Adult dùng pose nghỉ trong chuỗi Sleep của nguồn. Blink chủ động dùng pose nhắm mắt trong Idle. Baby có pose riêng cho bảy trạng thái sinh hoạt và Blink.
- Snapshot tiếp tục mang DragonId, SpeciesId, stage, facing, movement, expression và revision. AttackStart, Launch, Finish và Cancel dùng cùng OperationId. Một pha phát lại hoặc cue cũ bị bỏ qua. Sau khi đổi facing, điểm phóng theo pose được biến đổi cùng nhân vật. Khi không có hướng ngắm hợp lệ, điểm phóng theo facing. Biểu cảm đầu Adult trong Attack gắn với pose nguồn, chưa có aim blend độc lập cho góc quá cao/thấp. Sau death, snapshot mới từ gameplay có thể khôi phục pose sống.
- `FireMotionProjectileVisual` vẽ bolt hoặc hit theo vị trí, hướng và thời gian được cấp. Preview mô phỏng mốc web 0,60 giây và 1,05 giây để thu ảnh. Combat vẫn sở hữu projectile, va chạm, sát thương và hồi sinh. Đồng hồ ở bản web không đổi luật trận.
- `FireMotionRecoveryQA` xác minh catalog và liên kết prefab, hai hướng miệng, cue cũ/lặp, hồi phục từ death và luật Baby. Menu mở scene mới từ scene rig hiện có. Scene Đảo 1 chưa có adapter đưa roster và vị trí gameplay vào presenter. Main chưa có trận hoàn chỉnh để chạy kiểm thử tích hợp chiến đấu.

## Bằng chứng

18 atlas PNG lossless, tải theo clip, khoảng 63,5 MiB RGBA nếu mở toàn bộ đồng thời. MPB, prefab và script kế thừa từ v8. Cần đo FPS/GC/VRAM với 1 và 9 cá thể ở camera Đảo 1. Clip pose chuyển frame theo nhịp nguồn, cần xem riêng chân trượt, cực trị khớp Baby và chuyển giữa các state trong Unity. Không kết luận chất lượng từ số lượng pose hoặc từ ảnh tĩnh. [Testing](TESTING.md#fire-motion-recovery--khôi-phục-rồng-lửa)

## Sửa lỗi nạp prefab

Ảnh Unity từ máy chủ dự án ghi lỗi `Missing real prefab variant for Adult` khi mở preview trên PR #23. Bản sửa dùng hai prefab root lưu đầy đủ với GUID recovery đã có. Menu xác thực presenter, đúng lứa, Animator và component recovery. Nếu bản import thiếu binding, menu yêu cầu Unity lưu lại từ prefab v8 rồi kiểm tra trước khi mở scene. [Handoff sửa lỗi](../Handoffs/FIRE-MOTION-PREVIEW-FIX.md)

## Làm mượt giữa pose

Phản hồi trên Unity sau PR #24 ghi nhận chuyển động còn khựng giữa các nhịp. Nguyên nhân là renderer giữ một sprite tới cuối đoạn rồi đổi ngay. FIRE-MOTION-SMOOTHING dùng bản đồ dịch chuyển hai chiều giữa các pose đã có. Shader dịch nét và silhouette rồi trộn alpha, dùng cùng atlas màu. Walk/Fly nội suy theo nhịp đều và nối vòng. Chuyển Fly ↔ Combat Fly tiếp tục pha cánh. Thân lên hoặc xuống độ cao trình bày trong 0,12 giây. Khoảng nghỉ trong các động tác dài và pose nhả cầu lửa 0,60 giây vẫn có điểm neo. Hai lần đổi tư thế cánh mạnh trong Adult Fly dùng cửa sổ 35 ms để hạn chế bóng chồng. Các động tác khác nhau vẫn chuyển tại pose gốc của state đích. Khi shader hoặc dữ liệu thiếu, renderer phát pose theo cách cũ. [Handoff làm mượt](../Handoffs/FIRE-MOTION-SMOOTHING.md)

## Giữ một silhouette khi nội suy

Ảnh Play Mode sau PR #25 cho thấy cánh/chân chồng bóng và có đốm đỏ sau gáy Adult. Shader hiện chọn một pose nguồn cho toàn bộ khung hình, rồi biến dạng tọa độ texture theo hướng tới pose kế. Độ biến dạng giảm về 0 ở vùng mà phép so khớp tiến/lùi lệch lớn. Các pose có vùng che khuất thay đổi mạnh vẫn có thể đổi đường viền rõ khi chuyển nguồn ở giữa khoảng nội suy.

Các pose Adult có lớp màu mauve còn sót trong khe giữa gai gáy và cánh, cùng một số cụm pixel tách khỏi silhouette. Bản xuất Unity xử lý riêng kênh alpha ở vùng này và dọn cụm nhỏ. RGBA nguồn trong gói Motion Demo, rig, prefab, VFX và thời điểm phóng giữ theo bản tham chiếu. Atlas dịch chuyển được tái tạo từ atlas Unity đã làm sạch. [Handoff](../Handoffs/FIRE-MOTION-CLEAN-SILHOUETTE.md)

## Ổn định pose sau phản hồi Unity

Ảnh Hungry sau PR #26 xác nhận mảng đỏ sau gáy còn nguyên và báo hình bị xé khi chuyển động. Mảng ở Hungry có alpha đục và màu khác swatch dùng ở PR trước. Bản xuất cắt alpha theo đường viền riêng của bốn frame Hungry. Giữ màu RGB, pivot, biểu cảm và hiệu ứng báo đói.

Đường render đọc trực tiếp một sprite hoàn chỉnh theo mốc gốc. Gỡ shader biến dạng và atlas flow khỏi runtime. Nhịp nhấc/hạ khi bay, pha dùng chung giữa Fly và Combat Fly và timing Attack vẫn giữ. Walk và Fly có thể thấy nhịp đổi frame của nguồn rõ hơn. Chuyển động giữa các bộ phận cần clip hoặc pose bổ sung có kiểm tra hình dáng trước khi áp dụng lại. [Handoff](../Handoffs/FIRE-MOTION-STABLE-POSES.md)
