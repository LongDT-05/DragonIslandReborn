---
name: unity-project-baseline
description: Identify the root, Unity Editor version, package versions, target platforms, and validation workflow of a Unity project before changing code or configuring builds.
---

# Khảo sát dự án Unity

1. Xác định thư mục chứa `Assets/`, `Packages/` và `ProjectSettings/`. Nếu có nhiều dự án, dùng mục tiêu người dùng chỉ định hoặc cấu hình CI để chọn. Khi chưa có checkout Unity, ghi rõ những kiểm tra cần checkout.
2. Đọc `ProjectSettings/ProjectVersion.txt` và lấy phiên bản Editor đầy đủ từ `m_EditorVersion`. Unity 6.3 LTS thuộc dòng `6000.3.x`. Dùng đúng bản vá của dự án khi mở hoặc chạy batch mode để tránh vô tình nâng cấp tài sản.
3. Đọc `Packages/manifest.json` để biết phụ thuộc khai báo và `Packages/packages-lock.json` nếu có để biết phụ thuộc đã phân giải. Kiểm tra các nguồn package nội bộ, các tệp `.asmdef`, nền tảng build và lệnh chạy từ README hoặc CI.
4. Kiểm tra bản Editor, module nền tảng và quyền kích hoạt có sẵn trước khi chạy. Xác minh bằng thao tác phù hợp, ví dụ chạy test sẵn có hoặc build mục tiêu được CI định nghĩa. Kiểm tra log, kết quả test hoặc sản phẩm build. Báo riêng những bước chưa chạy và điều kiện còn thiếu.

## Nguồn GitHub

- Tham chiếu API C# theo dòng Editor `6000.3`. Chọn tag khớp bản vá nếu có. Kho này áp dụng giấy phép chỉ dùng để tham chiếu. [UnityCsReference 6000.3](https://github.com/Unity-Technologies/UnityCsReference/tree/6000.3)
