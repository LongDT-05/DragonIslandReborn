# Kỹ thuật hình ảnh

Các ID nguồn bên dưới trỏ tới phiên bản và tệp đã đọc trong [sources.yaml](sources.yaml). Các cách áp dụng Unity là hướng dẫn để kiểm chứng tại dự án đích.

## Sprite

**aseprite** là phần mềm vẽ và tạo hoạt ảnh pixel. README tách layer khỏi frame. Mã xuất sheet nhận tên layer, tag, kiểu metadata, trim, extrude và các kiểu padding. Dùng tag để phân nhóm clip và chọn rõ các layer sẽ xuất. Pad hoặc extrude khi lấy mẫu chạm biên, rồi kiểm lại ở mức scale nhỏ nhất dự án dùng.

Với Unity 6.3, thử importer Aseprite tương thích nếu dự án đã dùng nó. Đường thay thế là Sprite (Multiple) từ PNG. Sheet đóng gói hoặc trim cần rect và thông tin bù so với canvas gốc để tránh sprite giật vị trí khi đổi frame. Lưu thứ tự, thời lượng và chế độ lặp theo hợp đồng xuất. Nếu pipeline chỉ hỗ trợ slice theo lưới, xuất ô đều và giữ canvas đồng nhất. Kiểm tra màu, filtering, pixels per unit và compression theo quy ước dự án. Tôn trọng EULA của Aseprite khi sử dụng/phân phối công cụ và xử lý quyền của hình đầu vào riêng.

## Animation và rigging

**rive-react** là thư viện runtime React cho tệp Rive. README mô tả rig và animation được tạo trong Rive Editor, còn hook đã đọc minh họa việc đợi asset tải và dọn runtime khi thay instance hoặc hủy trước khi tải xong. Từ đó có thể áp dụng hợp đồng gồm asset, trạng thái, tham số và chủ sở hữu vòng đời vào Unity. Đây là bằng chứng về hướng tích hợp React, còn thiết kế xương Unity bên dưới là hướng triển khai cần kiểm chứng.

- Với hoạt ảnh 2D dùng xương, thử Skinning Editor và Sprite Skin nếu gói 2D Animation tương thích với bản Editor đích. Giữ tên và quan hệ cha con của xương nếu clip cũ còn dùng. Thử uốn tại các khớp để thấy weight tràn hoặc mất thể tích.
- Với rig 3D, đọc cấu hình import và Avatar của dự án, kiểm tra pose chuẩn và root motion trước khi retarget. Thử ít nhất một clip chuyển động và một chuyển trạng thái bị ngắt.
- Với tệp Rive dự định chạy trong Unity, kiểm tra riêng runtime Unity, trình vẽ, tính năng của tệp và build target. API của React không dùng trực tiếp trong C#. Nếu runtime không đáp ứng, cân nhắc biểu diễn lại trạng thái bằng Animator/UI Toolkit hoặc dựng sẵn media cho hiệu ứng thụ động.

## Parallax

**depthflow** là công cụ ảnh sang clip parallax. `DepthScene` nhận ảnh và depth map tùy chọn, có thể gọi estimator để tạo depth map, rồi đưa cả hai texture vào shader. README mô tả hướng ray marching GLSL. Có thể tái sử dụng cách tách dữ liệu độ sâu khỏi chuyển động camera mà không chuyển mã GLSL vào dự án.

| Nhu cầu | Phương án trong Unity | Phép kiểm tra |
| --- | --- | --- |
| Clip nền có chuyển động định sẵn | Render ngoài Unity, bàn giao video cho VideoPlayer | Vòng lặp, tỉ lệ khung hình, màu, codec và chi phí giải mã |
| Camera phản hồi với chi phí dễ kiểm soát | Các lớp có vùng bù, tốc độ dịch riêng và giới hạn dịch chuyển | Mép lớp, vùng bị lộ và hướng chuyển động ở biên |
| Giả chiều sâu liên tục | Shader riêng phù hợp render pipeline, đọc depth map tuyến tính | Đảo gần/xa, halo tại biên vật thể, nhiễu và ngân sách GPU |

Một ảnh không có dữ liệu cho bề mặt bị che hoặc ngoài khung. Giảm biên độ, mở rộng vùng nền hoặc tách lớp khi thử cho thấy lỗ hổng. Đo chất lượng và chi phí trên thiết bị đích trước khi chọn shader chạy mỗi frame.
