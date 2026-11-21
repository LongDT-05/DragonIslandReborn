# Skeletal animation cho rồng 2D trong Unity 6.3 LTS

## Phạm vi và giả định

Ví dụ dùng rồng nhìn ngang, hai cánh, bốn chân và một đuôi. Các pose, nhịp và ngưỡng bên dưới là điểm khởi đầu để thử trên artwork thật. Khi áp dụng, dùng quy ước hình ảnh và chuyển động đã duyệt của dự án đích. Thực hiện trong một scene thử thuộc dự án mẫu độc lập. Quy trình dùng công cụ Editor và không cần mã Unity.

Unity ghép Editor `6000.3.x` với gói **2D Animation `13.x.x`**. Trong dự án mẫu, ghi lại bản vá Editor và phiên bản gói thực tế trước khi dựng rig. [Bảng tương thích của Unity](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/index.html)

## 1. Chuẩn bị artwork và bone

1. Tách thân, cổ/đầu, đuôi, từng cánh và từng chân thành lớp. Giữ cùng canvas, tỷ lệ và Pixels Per Unit. Vẽ dư phần gốc cánh, gốc cổ, gốc đuôi và gốc chân để chúng vẫn phủ nhau khi xoay. Có thể dùng PSD Importer để giữ bố cục các lớp. Chốt thứ tự vẽ của cánh/chân gần và xa tùy góc nhìn. [Tích hợp PSD Importer](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/index.html#2d-animation-and-psd-importer-package-integration)
2. Mở **Sprite Editor → Skinning Editor** và chọn pose nghỉ có cánh hơi mở, chân hơi gập. Dùng **Create Bone** để dựng chuỗi theo bảng. Đặt đầu bone tại tâm xoay giải phẫu, hướng bone dọc đoạn cần kéo, ghi lại hướng trục và pose nghỉ. Quy ước XY cho mặt phẳng hình, xoay quanh Z và scale rig ban đầu bằng 1. [Quy trình dựng rig](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/CharacterRig.html)
3. Dùng hậu tố `_L`/`_R` theo phía cơ thể rồng. Giữ tên, đường dẫn Transform tương đối từ Animator, cấu trúc cha con và pose nghỉ sau khi đã có clip. Nếu chỉnh cấu trúc, rà lại binding và phát ít nhất một clip cũ trước khi bàn giao. [Animation và rigging trong GameDev-Knowledge](../knowledge/visual-assets.md#animation-và-rigging)

| Vùng | Chuỗi bone đề xuất | Điểm đặt khớp |
| --- | --- | --- |
| Thân | `Root → Pelvis → Chest` | Pelvis đỡ đuôi và chân sau. Chest đỡ cổ, cánh và chân trước. |
| Cánh | `Chest → WingUpper → WingFore → WingTip` mỗi bên | Vai, khuỷu, cổ tay. Thêm bone nan cánh khi cần điều khiển màng độc lập. |
| Đầu | `Chest → NeckBase → NeckUpper → Head` | Gốc cổ, đoạn uốn giữa cổ và khớp sát hộp sọ. |
| Đuôi | `Pelvis → Tail01 → Tail02 → Tail03 → TailTip` | Gốc nằm trong thân, các đoạn ngắn dần về ngọn nếu silhouette cần. |
| Chân trước/sau | `Chest → ForeUpper → ForeLower → ForeFoot` và `Pelvis → HindUpper → HindLower → HindFoot` mỗi bên | Vai/hông, khuỷu/gối, cổ chân. Xác định điểm tiếp xúc ở bàn chân. |

## 2. Tạo mesh và chỉnh skin weight

1. Tạo mesh bằng **Auto Geometry**. Dùng **Edit Geometry** để thêm đỉnh hai phía nếp gập tại gốc cánh, cổ tay cánh, cổ, gối và gốc đuôi. Bố trí cạnh theo gân cánh và đường uốn, giữ vùng cứng như sọ ít đỉnh hơn. Kiểm tra các tam giác dài ở màng cánh và giữ vùng artwork chồng lấn trong mesh. [Công cụ geometry](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/SkinEdToolsShortcuts.html#geometry-tools)
2. Trong **Bone Influence**, giới hạn mỗi sprite vào các bone liên quan. Chạy **Auto Weights** sau khi đã có mesh và bone phù hợp; bone cần giao với mesh để công cụ tạo weight tự động. Kiểm tra vùng cánh xa và chân xa vì các lớp có thể nằm chồng lên nhau trong pose nghỉ. [Quy trình skinning và weighting](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/CharacterRig.html)
3. Dùng **Weight Slider** cho đỉnh cần chỉnh chính xác, **Weight Brush** cho vùng chuyển tiếp, và **Normalize** để tổng weight trên mỗi đỉnh bằng 1. Với hai bone kề nhau, thử dải 100/0 → 75/25 → 50/50 → 25/75 → 0/100 quanh khớp rồi hiệu chỉnh theo pose cực trị. Giữ sọ và phần cứng của bàn chân chủ yếu theo một bone. Neo vùng gốc màng cánh theo thân và bone gốc cánh phù hợp, còn mép màng đi theo các bone gân tương ứng. Tại chỗ nối hai sprite, cho các đỉnh ở vùng chồng lấn chia sẻ chuyển động tương thích để hai mép không tách ra khi xoay. [Công cụ chỉnh weight](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/SkinEdToolsShortcuts.html#weight-tools)
4. Preview từng khớp và thử cả pose kết hợp. Trả rig về pose nghỉ rồi **Apply**. Trong scene thử, kiểm tra mỗi **Sprite Skin** tham chiếu đúng Root Bone và các Transform tương ứng. Với sprite chưa có Transform, **Create Bones** có thể tạo chúng. Với rồng nhiều lớp, kiểm tra các Sprite Skin cùng trỏ đến hệ xương chung trước khi tạo clip. [Sprite Skin](https://docs.unity3d.com/Packages/com.unity.2d.animation@13.0/manual/SpriteSkin.html)

## 3. Tạo animation clips và transition

Chọn đối tượng gốc có Animator, mở **Window → Animation → Animation**, tạo clip đầu bằng **Create** và các clip tiếp theo bằng **Create New Clip**. Ghi key cho local rotation Z và chỉ key local position khi cần, chẳng hạn độ nhún của thân. Giữ di chuyển toàn nhân vật ở đối tượng điều khiển bên ngoài rig. Với clip lặp, bật **Loop Time** và so cả pose lẫn hướng/tốc độ chuyển động ở mép vòng lặp. Dùng Curves để sửa tiếp tuyến bị gãy hoặc vượt biên góc. [Tạo clip trong Unity 6.3](https://docs.unity3d.com/6000.3/Documentation/Manual/animeditor-CreatingANewAnimationClip.html)

| Clip | Pose và nhịp cần tạo |
| --- | --- |
| `Idle` · lặp | Thân thở nhẹ, chân trụ cố định. Đầu bù độ nhún của ngực, ngọn đuôi theo sau gốc. |
| `Walk` · lặp | Lệch pha các chân theo dáng đi đã chọn. Đặt rõ pose chạm đất → chịu lực → nhấc → vung. So tốc độ bước với tốc độ di chuyển để bàn chân trụ không trượt. |
| `Takeoff` · một lần | Hạ hông để lấy đà, đạp bằng chân sau, bắt đầu quạt cánh xuống rồi thu chân. Đưa pose cuối về gần pose vào `FlyLoop`. |
| `FlyLoop` · lặp | Đặt pose mở ở đỉnh, quạt xuống, đổi hướng ở đáy và thu cánh khi nâng lên. Cho khuỷu, cổ tay và ngọn cánh theo sau vai. Đầu giữ hướng tương đối ổn định, đuôi uốn dần từ gốc ra ngọn, chân thu về sát thân. |
| `Land` · một lần | Xòe cánh để hãm, duỗi chân trước tiếp đất, hạ thân theo nhịp chịu lực rồi thu cánh. Kết thúc gần pose `Idle`. |

Dùng trạng thái gameplay cung cấp điều kiện như `Grounded` và `MoveSpeed`. Với scene mẫu, thiết lập `Idle ↔ Walk`, `Takeoff → FlyLoop` và `FlyLoop → Land → Idle`. Kiểm tra tình huống tiếp đất sớm giữa lúc cất cánh hoặc đang blend sang bay. Ưu tiên vào `Land` khi đã xác nhận tiếp đất, và cho phép cất cánh lại sau khi đã qua pose chịu lực nếu thiết kế cho phép. Dùng **Has Exit Time** để giữ pose bắt buộc, **Transition Duration** để chỉnh độ dài blend và **Interruption Source** cùng **Ordered Interruption** để xác lập thứ tự ngắt. Kiểm tra khi vô hiệu hóa rồi bật lại đối tượng để chốt pose và trạng thái khởi tạo. [Animation transitions trong Unity 6.3](https://docs.unity3d.com/6000.3/Documentation/Manual/class-Transition.html)

## 4. Ma trận nghiệm thu

Chạy từng ca trên rig mẫu, dùng nền tương phản và xem ở hai mức zoom gồm phóng lớn để chẩn đoán và kích thước gameplay để nghiệm thu. Ghi Editor, package, clip, frame/thời điểm, ảnh hoặc video và kết quả đạt/trượt. Các mục dưới đây là phép thử đề xuất.

| Ca kiểm thử | Thao tác | Tiêu chí đạt và hướng xử lý khi trượt |
| --- | --- | --- |
| Pose nghỉ và binding | Preview, Apply, chọn lại rig và phát từng clip. | Sprite giữ bố cục ban đầu và đi đúng xương. Nếu lệch, rà root, parent, trục, PPU và Transform binding. |
| Hở khớp | Xoay riêng từng khớp tới hai đầu biên độ, sau đó tua từng frame qua pose kết hợp của `Takeoff` và `Land`. Xem gốc cánh, màng, cổ, gốc đuôi, vai/hông và gối ở cả hai bên. | Không thấy nền lọt qua mối nối ở kích thước gameplay. Nếu hở khi silhouette đúng, tăng phần artwork chồng lấn và giữ vùng đó trong mesh. Nếu mép bị kéo lệch, sửa influence/weight. Nếu chi tiết chỉ biến mất khi hai lớp cắt qua nhau, kiểm tra thứ tự vẽ. |
| Mất thể tích và tràn weight | Cô lập một cánh/chân, gập tối đa và quan sát wireframe cùng sprite. Lặp với cổ và đuôi. | Không có tam giác lật, khớp bị bóp thành đường hoặc phần xa bị kéo. Chỉnh vị trí pivot, topology và dải weight, rồi thử lại cả hai chiều gập. |
| Chuyển động cứng | Xem `FlyLoop` ở tốc độ thật và 0,25×. So vai với ngọn cánh, đuôi gốc với ngọn và đầu với thân. | Có độ trễ giữa các đoạn và nhịp đổi hướng rõ. Không có đoạn giật do tangent hoặc cả chuỗi đổi hướng cùng frame ngoài chủ ý. Nếu trượt, dịch key từng đoạn và chỉnh Curves trước khi tăng số bone. |
| Vòng lặp và chân trụ | Xem ít nhất ba vòng `Idle`, `Walk` và `FlyLoop`; tua sát frame cuối–đầu. So bàn chân trụ với mốc trên nền khi di chuyển ở tốc độ mục tiêu. | Không nhảy pose hay đổi vận tốc đột ngột tại mép vòng. Mục tiêu ban đầu cho bàn chân trụ là trôi tối đa 1 pixel màn hình trong pha chịu lực ở camera mục tiêu. Chỉnh sải bước, timing hoặc tốc độ di chuyển theo kết quả. |
| Blend, ngắt và hồi quy | Trong Play Mode, kích hoạt chuyển trạng thái ở đầu, giữa và cuối clip, thử ngắt giữa blend, vô hiệu hóa/bật lại đối tượng và phát clip cũ nếu có. | Không bật pose, hở khớp, trượt chân hoặc kẹt trạng thái. Clip cũ vẫn điều khiển đúng bone. Ghi thời điểm blend bị lỗi và rà pose vào/ra, điều kiện và thứ tự ngắt. |

## 5. Kết quả xác minh

- **Đã đối chiếu tài liệu.** Unity 6.3 tương ứng nhánh 2D Animation 13.x. Unity mô tả quy trình bone → mesh → weight, binding Sprite Skin, tạo clip và điều khiển ngắt transition. Các đường dẫn nguồn nằm ngay cạnh từng bước.
- **Đã kiểm tra định tuyến trong lượt này.** Đọc `AGENTS.md`, `animation-rigging/SKILL.md`, mục Animation và rigging trong `visual-assets.md` và hướng dẫn `contributing.md`. Skill `animation-rigging` phù hợp vì đầu ra tập trung vào biến dạng theo xương và clip. `sprite-animation-pipeline` dành cho đầu ra theo frame; `unity-tests` dùng khi thực thi/chẩn đoán test Unity; `unity-project-baseline` dùng khi khảo sát checkout Unity. Bản ví dụ này dùng phiên bản đích đã nêu và chỉ thiết kế ca nghiệm thu. [Quy tắc chọn Skill](../../AGENTS.md#chọn-skill-theo-kết-quả-cần-giao) · [Ca kiểm tra định tuyến](../knowledge/validation.md)
- **Chưa xác minh trên Editor hoặc runtime.** Lượt này chưa có asset/rig mẫu được cung cấp để dựng và phát thử. Chưa có kết quả về độ kín khớp, chất lượng biến dạng, nhịp chuyển động, vòng lặp, transition, hiệu năng hay tương thích với cấu hình DragonIslandReborn. Kết quả định tuyến chỉ ghi nhận lựa chọn Skill trong lượt này; chưa đo tính lặp lại qua các phiên mới.
