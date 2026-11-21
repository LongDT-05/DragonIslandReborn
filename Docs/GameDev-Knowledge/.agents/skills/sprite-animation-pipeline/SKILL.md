---
name: sprite-animation-pipeline
description: Export Aseprite sprite sheets and validate frame slicing, pivots, tags, and timing in a Unity 2D project.
---

# Sprite và hoạt ảnh theo khung hình

1. Đọc quy ước pixel, canvas, pivot và tên clip của dự án. Giữ tệp nguồn chỉnh sửa được và xác định quy ước tag, layer, độ dài frame.
2. Chọn đường import có sẵn. Với importer Aseprite, kiểm tra phiên bản package, định dạng và các tùy chọn hỗ trợ trong dự án. Với sprite sheet, xuất PNG và metadata tương ứng, ưu tiên lưới đều nếu dự án không đọc metadata đóng gói.
3. Khi dùng trim hoặc packing, dùng rect và offset gốc để giữ pivot ổn định giữa frame. Giữ thứ tự và thời lượng theo tag, đừng suy ra timing từ FPS mặc định nếu frame có duration riêng.
4. Kiểm tra biên alpha, padding, lọc và nén theo art direction. Import lại một clip nhỏ có frame lệch kích thước và thời lượng khác nhau. So sánh pivot, thứ tự, tổng thời lượng và vòng lặp trong dự án.

Đọc mục Sprite trong [Kỹ thuật hình ảnh](../../../docs/knowledge/visual-assets.md).
