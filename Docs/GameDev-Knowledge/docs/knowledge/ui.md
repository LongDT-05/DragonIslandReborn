# Kiến trúc UI

Phiên bản và tệp đã đọc nằm trong [sources.yaml](sources.yaml).

| Nguồn | Kỹ thuật tham khảo | Áp dụng cho Unity 6.3 LTS |
| --- | --- | --- |
| **pmndrs-uikit** | Thư viện UI 3D của Three.js. README minh họa Flexbox, khoảng cách và trạng thái hover. Mã hover theo dõi pointer ID và dọn trạng thái con trỏ. | Tái dùng nguyên tắc layout, trạng thái và cleanup trong hệ UI hiện hữu. API TypeScript và xử lý con trỏ trình duyệt thuộc stack web. |
| **rive-react** | Runtime React. Hook đợi load và quản lý cleanup khi instance bị thay hoặc canvas biến mất. | Tách trạng thái UI khỏi renderer animation. Kiểm chứng riêng runtime và tính năng Rive trên target nếu dự định dùng tệp `.riv`. |
| **oneuikit** | Kit Unity theo uGUI. README có ví dụ bind view và điều hướng với dữ liệu, transition. `SceneController.cs` cho thấy demo đăng ký view khi scene bắt đầu. | Có thể thử nghiệm trực tiếp trong dự án mẫu được phép sau khi kiểm tra phiên bản Editor, UGUI/TMP, framework phụ thuộc, shader, quyền dùng font/asset và target. Mức hỗ trợ 6.3 chưa được xác nhận. |

Đối với một màn hình, xác định chủ sở hữu state, đường vào/ra và thứ tự ưu tiên khi hai yêu cầu điều hướng xảy ra cùng lúc. Với UI Toolkit, kiểm tra layout, focus và đăng ký callback theo vòng đời visual tree. Với uGUI, kiểm tra EventSystem, navigation, Canvas và vòng đời subscriber khi đổi scene. Khi mở modal bằng gamepad, chuyển focus đến mục đầu tiên hợp lệ và trả focus khi modal đóng. Khi dùng hover, có trạng thái tương ứng cho thiết bị không có con trỏ.

Thử đổi aspect ratio, safe area, font dự phòng và chuỗi dài. Thử thao tác Back trong lúc transition, nhấn nhanh nhiều lần và mở/đóng lặp lại. Đo tải lại giao diện và chi phí render nếu màn hình có nhiều hiệu ứng hoặc chạy trên thiết bị hạn chế.
