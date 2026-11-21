# Hợp đồng bàn giao asset

Dùng cho sprite, rig, video, parallax và UI khi cần theo dõi đầu vào, cách tái tạo và trạng thái phê duyệt. Các thiết lập cụ thể do dự án đích và Game Design Bible quyết định.

| Mục | Thông tin tối thiểu |
| --- | --- |
| Nguồn | ID asset, chủ sở hữu, đường dẫn tới bản nguồn, provenance và quyền sử dụng |
| Cách tạo | Công cụ, phiên bản hoặc commit, preset và tham số, phiên bản model/node nếu có |
| Đầu ra | Đường dẫn, định dạng, dimensions, thời lượng/timing nếu có, metadata đi kèm |
| Import Unity | Editor, package, platform override, quy ước GUID và import settings |
| Phê duyệt | Cấu hình kiểm tra, kết quả, người duyệt, điểm còn mở và bản có thể quay lại |

Để bản nguồn ở vị trí nhóm có thể truy lại. Chỉ đưa đầu ra và metadata cần thiết vào cây import. Import lần hai từ cùng đầu vào để kiểm tra số lượng asset, GUID, tham chiếu và thông số. Ví dụ, sprite sheet phải giữ được tham chiếu tới frame trong prefab/clip, còn video cần phát đúng trên nền tảng build với cấu hình đã chọn. Khi thay asset đã duyệt, giữ bản trước hoặc commit phục hồi và ghi khác biệt cần duyệt lại.
