---
name: animation-rigging
description: Design or validate bone-based game animation, skinning, clip transitions, or interactive animation state machines.
---

# Animation và rigging

1. Xác định kết quả cần bàn giao, chẳng hạn sprite skinning, rig 3D hoặc animation giao diện. Với frame vẽ tay, dùng sprite-animation-pipeline. Đọc rig, clip, các trạng thái và quy tắc chuyển động đã duyệt.
2. Giữ các hợp đồng hiện hữu giữa clip và rig. Kiểm tra xương gốc, xương cha, pose nghỉ, hướng trục, đơn vị và weight. Với rig đã dùng qua nhiều clip, thử một clip cũ sau khi thay đổi cấu trúc.
3. Tách trạng thái gameplay hoặc UI khỏi việc phát clip. Định nghĩa tham số chuyển trạng thái, ưu tiên khi bị ngắt, hướng chuyển ngược và hành vi khi view bị hủy. Nếu nhận tệp Rive, xác minh runtime Unity và các tính năng của tệp trước khi tích hợp.
4. Kiểm tra pose nghỉ, pose cực trị, đường cong quanh mối nối, clip lặp và chuyển trạng thái giữa chừng. Ghi rõ tính năng chưa kiểm chứng nếu thiếu rig hoặc runtime đích.

Đọc mục Animation và rigging trong [Kỹ thuật hình ảnh](../../../docs/knowledge/visual-assets.md).
