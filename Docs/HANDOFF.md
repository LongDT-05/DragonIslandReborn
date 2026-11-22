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

### Cập nhật gần nhất · `FIRE-RIG-001` (Gemini · v8 Visual Quality Recovery — Chờ Gate 5)
- Đã hoàn tất phân tích nguyên nhân gốc v7 bằng dữ liệu mesh/tỷ lệ/silhouette và khôi phục toàn diện chất lượng hình ảnh Adult & Baby trên nhánh `gemini/fire-rig-001-recovery` (từ `origin/main` `28fd2ab`): khóa tỷ lệ mesh `Distort == 1.000` (0% bóp/kéo), thay cánh Adult bản rộng đúng `Adult.png`, thay cặp chân trước Baby mũm mĩm mới loại bỏ hoàn toàn vệt bẻ thẳng của v7, phục hồi đầu to tròn & đuôi lửa uốn mượt cho Baby, thêm răng nanh hàm dưới cho Adult `CombatAttack`, bổ sung đầy đủ trạng thái `Hungry` (`Adult_Hungry.anim`, `Baby_Hungry.anim`, mắt buồn `EyelidHungry`, `HungryBubble`), và sửa lỗi đục kênh alpha trên RenderTexture trong `FireDragonRig2D.shader` (`Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha`).
- Đã đồng bộ quy trình bắt buộc sử dụng `Docs/GameDev-Knowledge` và 5 tầng Visual Quality Gate vào `.agents/rules/dragon-island.md`.
- Đã kiểm thử thực tế trên Unity `6000.3.28f1`: **`FIRE-RIG-001 QA PASS 8/8`** (Gate 1 IoU Adult `0.722 → 0.830`, Baby `0.693 → 0.803`; 0% aspect distortion; 4 GIF Gate 3 tốc độ `1.0x`/`0.35x`; 9 rồng trên nền Đảo 1 Gate 4), **`DRAGON-001 PASS 4/4`**, **`GDB-002 PASS 4/4`**, **`CheckEconomy PASS`**, bảo toàn 6/6 GUID cốt lõi.
- Trạng thái: **`READY` (chờ chủ dự án nghiệm thu Gate 5)**. Chi tiết xem tại [Docs/Handoffs/FIRE-RIG-001.md](Handoffs/FIRE-RIG-001.md).
