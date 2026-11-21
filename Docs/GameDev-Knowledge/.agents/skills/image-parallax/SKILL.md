---
name: image-parallax
description: Plan or validate layered or depth-map parallax from still images, including baked loops and live Unity camera motion.
---

# Parallax từ ảnh tĩnh

1. Xác định camera có cần phản hồi khi chơi hay chỉ cần clip nền, rồi chọn lớp ảnh, shader dùng depth map hoặc clip dựng sẵn cho nhu cầu đó.
2. Với lớp ảnh, phân tách foreground, midground và background, tạo vùng bù cho chuyển động dự kiến. Với depth map, xác nhận kích thước, UV, chiều gần/xa và cách import dữ liệu tuyến tính trước khi hiệu chỉnh biên độ.
3. Bắt đầu với chuyển động nhỏ. Chỉ tăng khi mép ảnh và vùng bị che giữ được chất lượng. Với clip, so sánh khung đầu/cuối và cấu hình VideoPlayer và codec của nền tảng đích. Với runtime, dùng render pipeline của dự án.
4. Kiểm tra mép trống, halo, kéo giãn, rung khi đổi aspect ratio và bước nhảy cuối vòng. Đo thời gian frame trên thiết bị đích nếu hiệu ứng chạy mỗi frame.

Đọc mục Parallax trong [Kỹ thuật hình ảnh](../../../docs/knowledge/visual-assets.md).
