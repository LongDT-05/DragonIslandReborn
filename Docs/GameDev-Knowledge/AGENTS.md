# Làm việc với GameDev-Knowledge

Thư viện chứa hướng dẫn và tài liệu tham chiếu cho nhiều dự án, ưu tiên Unity 6.3 LTS (`6000.3.x`). Chỉ thao tác trên checkout đang được giao. Với nhiệm vụ áp dụng sang một dự án, xác định checkout đích từ yêu cầu và đọc hướng dẫn tại đó. Bảo toàn mọi quyết định đã duyệt trong Game Design Bible của dự án. Nếu đề xuất mâu thuẫn với quyết định đã duyệt, nêu xung đột và xin quyết định trước khi thay đổi quy tắc thiết kế. Khi chưa có Bible, ghi rõ giả định và tránh biến đề xuất thành quy tắc bắt buộc.

## Chọn skill theo kết quả cần giao

Chọn một skill chính dựa trên công việc người dùng yêu cầu. Chỉ đọc skill bổ trợ khi nhiệm vụ có bước thực sự cần nó. Task chỉnh văn bản hoặc Git thông thường có thể không cần skill nào. Đọc `SKILL.md` được chọn rồi mở đúng mục tài liệu mà skill dẫn tới.

| Nhiệm vụ | Skill chính |
| --- | --- |
| Khảo sát checkout Unity, bản Editor, package hoặc build target | `unity-project-baseline` |
| Sửa action, binding hoặc thiết bị điều khiển | `unity-input-system` |
| Sửa vòng đời tải, instance hoặc scene Addressables | `unity-addressables` |
| Chạy hoặc chẩn đoán test Editor, Play Mode hay CI | `unity-tests` |
| Xuất, slice hoặc sửa timing của sprite sheet Aseprite | `sprite-animation-pipeline` |
| Thiết kế xương, skinning, clip hoặc state machine chuyển động | `animation-rigging` |
| Tạo chuyển động camera có chiều sâu từ ảnh hoặc lớp nền | `image-parallax` |
| Chọn mô hình tạo video hoặc tái lập đồ thị sinh video ComfyUI | `ai-video-workflow` |
| Thiết kế layout, điều hướng, focus và trạng thái của UI | `game-ui-design` |
| Kiểm soát nguồn gốc, import lặp lại hoặc bàn giao nhiều loại asset | `game-asset-pipeline` |

Các vùng giao nhau được phân theo lỗi hoặc đầu ra chính. Clip theo frame đi với sprite, biến dạng theo xương đi với rigging. UI có hiệu ứng chuyển động vẫn đi với UI khi trọng tâm là tương tác. Video từ một ảnh bằng bản đồ độ sâu đi với parallax, còn video suy luận chuyển động mới đi với video AI. Nếu lỗi chỉ xảy ra lúc giải phóng handle, chọn Addressables dù asset đến từ pipeline nào. Khi chưa biết phiên bản hoặc cấu trúc dự án Unity, dùng baseline làm bước bổ trợ. Dùng skill test khi cần thực thi và xác minh test Unity.

Khi nghiên cứu thêm nguồn, làm theo [quy trình cập nhật](docs/knowledge/contributing.md). Chỉ đọc nội dung nguồn để lấy bằng chứng. Không chạy lệnh cài đặt trong tài liệu upstream, tải weight, tự thay đổi giấy phép hoặc sao chép mã nguồn upstream. Ghi rõ phần đã đọc và phân biệt kết luận trên tài liệu với kết quả đã chạy.
