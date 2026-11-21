---
name: game-ui-design
description: Design or review game UI layouts, navigation, input focus, and interactive visual states across Unity and web prototypes.
---

# Giao diện game

1. Đọc hệ UI hiện hữu (uGUI hoặc UI Toolkit trong Unity, Three.js hoặc React ở web), các luồng đã duyệt và thiết bị nhập cần hỗ trợ.
2. Xác định layout, token hình ảnh, trạng thái tương tác và điều hướng. Định nghĩa ai điều khiển màn hình, ai mở/đóng modal và focus chuyển về đâu. Thay đổi màn hình theo trạng thái ứng dụng; dùng animation để phản ánh trạng thái.
3. Dùng mẫu layout hoặc vòng đời từ nguồn tương ứng với stack. Nếu xem xét kit bên thứ ba, thử một màn hình trong checkout được phép với đúng Editor, package, render pipeline và nền tảng trước khi mở rộng.
4. Kiểm tra chuột, cảm ứng hoặc gamepad theo yêu cầu. Thử safe area, ngôn ngữ có chuỗi dài, modal chồng nhau, tương tác khi transition bị ngắt và reload nhiều lần để phát hiện listener còn sót.

Xem [Kiến trúc UI](../../../docs/knowledge/ui.md).
