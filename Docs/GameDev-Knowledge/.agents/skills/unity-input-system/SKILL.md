---
name: unity-input-system
description: Add or debug Unity Input System actions, bindings, control schemes, and callback lifetimes in projects using com.unity.inputsystem.
---

# Unity Input System

1. Xác định phiên bản `com.unity.inputsystem` trong manifest và lockfile, thiết lập Active Input Handling, tệp `.inputactions` và nơi tiếp nhận input hiện có.
2. Xác định thành phần sở hữu action map. Nếu dự án dùng `PlayerInput`, lấy action từ instance của người chơi tương ứng và theo cơ chế chuyển map hiện có. Với action map do mã gọi quản lý, ghép `Enable()` với `Disable()` theo vòng đời của chủ sở hữu. Không tắt map dùng chung khi một subscriber kết thúc.
3. Ghép đăng ký với hủy đăng ký callback trên cùng instance. Chọn pha theo loại action và interaction. Với trạng thái giữ hoặc đọc giá trị liên tục, kiểm tra đường reset khi action bị hủy, map đổi hoặc component bị tắt.
4. Thử thiết bị và scheme liên quan, bao gồm thao tác nhấn, nhả và chuyển map. Tắt rồi bật lại đối tượng để phát hiện callback trùng. Nếu có nhiều người chơi, xác minh input chỉ tác động đến người chơi đã ghép thiết bị.

## Nguồn GitHub

- Tài liệu về vòng đời và pha của action. Đối chiếu tài liệu tương ứng với phiên bản package đã phân giải trước khi áp dụng chi tiết API. [Input System Actions](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/Actions.md)
