---
trigger: always_on
---

Đọc AGENTS.md và GEMINI.md ở gốc workspace. Trước khi sửa, kiểm tra Docs/OWNERSHIP.md và các mục liên quan trong Docs/Handoffs/. Chọn skill từ Docs/SKILLS.md, chỉ mở nội dung liên quan. Ghi Task ID và dùng workflow Git trong AGENTS.md.

## Quy trình bắt buộc sử dụng GameDev-Knowledge & Visual Quality Gate (Mọi nhiệm vụ tương lai)
1. Trước khi thực hiện bất kỳ nhiệm vụ nào: đọc `AGENTS.md`, `GEMINI.md`, `Docs/OWNERSHIP.md`, `Docs/SKILLS.md`, Game Design Bible (`Docs/GDD/GAME-DESIGN-BIBLE-v1.0.md`), Living GDD (`Docs/GDD/README.md`) và các handoff liên quan trong `Docs/Handoffs/`.
2. Kiểm tra `Docs/GameDev-Knowledge/`, xác định và đọc đầy đủ `SKILL.md` cùng các tài liệu tham chiếu được skill chỉ định (ví dụ với nhân vật/rig/animation: `animation-rigging`, `sprite-animation-pipeline`, `game-asset-pipeline`, `game-ui-design`, `ai-video-workflow`, `unity-project-baseline`, `unity-tests`).
3. Trong báo cáo và handoff mỗi nhiệm vụ, luôn ghi rõ: skill đã đọc, đường dẫn tài liệu đã nghiên cứu, kỹ thuật đã áp dụng, cải thiện thực tế trên sản phẩm và lý do không chọn phương án khác nếu có. Nếu thư viện chưa đủ, chủ động nghiên cứu thêm từ tài liệu Unity/technical art chính thức và chuyển hóa thành cải thiện thực tế trong game.
4. Mọi nhiệm vụ hình ảnh/rig/animation phải vượt qua 5 tầng Visual Quality Gate (Gate 1: đối chiếu hình tĩnh cùng camera/tỷ lệ/overlay/silhouette; Gate 2: kiểm tra cực trị chuyển động không hở khớp/mất thể tích; Gate 3: video/GIF tốc độ thực & chậm cả hai hướng trái/phải; Gate 4: tích hợp & kiểm thử trực tiếp Unity 6000.3.28f1; Gate 5: chờ chủ dự án nghiệm thu, không tự đặt trạng thái APPROVED).
5. Bảo toàn mọi quy tắc hiện hữu; khi chỉnh sửa vùng Shared, ghi rõ phạm vi và quyết định phối hợp trong `Shared interfaces` của handoff.

