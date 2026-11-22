# Bàn giao công việc (Handoff Log) · DragonIslandReborn

> Tài liệu này ghi lại trạng thái bàn giao giữa **Codex (Gameplay & Core)** và **Antigravity / Gemini (UI/UX & UI Toolkit)**.
> - Trước khi làm việc: Đọc mục mới nhất để nắm trạng thái hiện tại, các file đã thay đổi và hệ thống C# Events / ScriptableObject Events.
> - Sau khi hoàn thành task: Cập nhật mục mới gồm danh sách file đã tạo/sửa, các Event mới hoặc yêu cầu phối hợp giữa UI và Gameplay.

---

## Trạng thái hiện tại
- Đã khởi tạo Workspace Rules (`AGENTS.md`) và cấu hình liên kết kiến thức `Docs/GameDev-Knowledge/`.
- Phân quyền rõ:
  - **UI/UX Agent (Antigravity):** Chỉ làm việc trong `Assets/Scripts/UI/` và `Assets/UI/` (ưu tiên UI Toolkit: `UXML`/`USS`). Tuyệt đối không sửa code trong `Gameplay` / `Core`.
  - **Gameplay Agent (Codex):** Làm việc trong `Assets/Scripts/Gameplay/` và `Assets/Scripts/Core/`.

## Quy trình hiện hành

Xem [Docs/Handoffs/](Handoffs/README.md) và [ownership](OWNERSHIP.md). Các mục bên trên ghi lại phân quyền ban đầu.

### Cập nhật gần nhất · `FIRE-RIG-001` (Gemini · v7)
- Đã tinh chỉnh toàn diện rig xương 2D đối chiếu 1:1 với `Adult.png` và `fire_dragon_baby_design_sheet.jpg` theo `Docs/GameDev-Knowledge/docs/examples/dragon-skeletal-animation.md`: 30 xương, 14 `SkinnedMeshRenderer`/prefab, khôi phục họa tiết xoáy lửa vàng trên sườn Baby, cổ thon liền mạch không viền đen, chân trước Baby nắn thẳng trụ mũm mĩm, 2 cánh lớp trước/sau đúng góc mở, và cơ chế đổi slot `HeadClosed` ↔ tách hàm thật `HeadUpper + JawLower + MouthBack` giữ nguyên 100% khuôn mặt khi mở miệng.
- Đã kiểm thử thực tế trên Unity `6000.3.28f1`: `FIRE-RIG-001 QA PASS 8/8` kèm 5 bảng ảnh Camera Unity đối chiếu 1:1, `DRAGON-001 PASS 4/4`, `GDB-002 PASS 4/4`, `CheckEconomy PASS`.
- Chi tiết bàn giao, GUID và hướng dẫn kiểm tra xem tại [Docs/Handoffs/FIRE-RIG-001.md](Handoffs/FIRE-RIG-001.md).
