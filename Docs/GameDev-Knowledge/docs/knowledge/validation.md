# Kiểm tra định tuyến Skill

Đây là bảng ca kiểm tra theo đầu ra. Đối chiếu mỗi ca với `AGENTS.md` và điều kiện kích hoạt trong `SKILL.md`. Cột xác minh mô tả phép thử nên làm trong checkout đích. Các ca hiện chỉ được rà theo quy tắc định tuyến, chưa chạy qua bộ chọn skill của một phiên Codex mới hay chạy runtime Unity.

| Yêu cầu mẫu | Skill chính | Phép xác minh tại dự án đích |
| --- | --- | --- |
| Xác định bản vá Editor của một checkout mới | `unity-project-baseline` | Đọc ProjectVersion và so với CI |
| Sửa nút nhảy chạy callback hai lần | `unity-input-system` | Tắt/bật lại player rồi nhấn và nhả một lần |
| Prefab biến mất sau khi release một handle | `unity-addressables` | Chạy load, instantiate, release theo vòng đời và kiểm tra tải lại |
| CI báo thành công nhưng thiếu kết quả Edit Mode | `unity-tests` | Đối chiếu log, mã thoát, số test và XML mới |
| Xuất clip pixel có tag và frame giữ lâu | `sprite-animation-pipeline` | Kiểm tra thứ tự, pivot và tổng thời lượng ở clip nhập |
| Sửa weight khuỷu tay và retarget các clip cũ | `animation-rigging` | Thử pose cực trị và clip cũ sau khi sửa rig |
| Dịch camera qua ảnh phong cảnh theo depth map | `image-parallax` | Thử mép ảnh, gần/xa và vòng lặp khi pan |
| So sánh hai checkpoint cho clip từ ảnh | `ai-video-workflow` | Dùng cùng đầu vào, ghi tham số và chấm drift/flicker |
| Sửa focus khi modal đóng giữa animation | `game-ui-design` | Đóng/mở và thử Back bằng gamepad giữa transition |
| Bàn giao sprite, font và video cho nhóm Unity | `game-asset-pipeline` | Import lại, xác minh GUID và quyền dùng các đầu vào |
| Sửa lỗi chính tả trong README | Không cần skill chuyên ngành | Soát diff văn bản |

Bộ kiểm tra tĩnh của thư viện tập trung vào YAML, tên và mô tả skill, liên kết, bằng chứng nguồn theo SHA và việc mỗi skill có một ca định tuyến. Khi áp dụng trong dự án, ghi riêng kiểm tra runtime đã chạy, kết quả, môi trường và phần còn thiếu.
