# DragonIslandReborn (Unity 6.3 LTS)

## 1. Phân công chung & Trọng tâm
- **Codex (Gameplay & Core):** Chuyên phụ trách logic game C#, dữ liệu (ScriptableObject/Data), hệ thống sự kiện (Events) và điều khiển Animator/Entity.
- **Antigravity / Gemini (UI/UX & Animation UI):** Chuyên phụ trách thiết kế và lập trình giao diện người dùng, trải nghiệm tương tác và hiệu ứng UI bằng **Unity UI Toolkit (`UXML` / `USS`)**.
- **Typography Tiếng Việt:** Dùng `Baloo 2 ExtraBold` cho tiêu đề/nhãn nút, `Nunito SemiBold` cho nội dung/chỉ số, `Nunito Italic` cho thông báo.

## 2. Tài liệu & Skill bắt buộc phải đọc trước khi làm
1. Đọc quy tắc gốc tại `AGENTS.md` và trạng thái bàn giao mới nhất tại `Docs/HANDOFF.md` trước khi sửa code.
2. Đọc tổng quan dự án tại `BAT-DAU.md` và `GHI-CHU-PHAT-TRIEN-GAME.md`.
3. Đọc và áp dụng các skill, quy chuẩn thiết kế game trong `Docs/GameDev-Knowledge/` — đặc biệt là skill `game-ui-design` (`Docs/GameDev-Knowledge/.agents/skills/game-ui-design/SKILL.md`) và tài liệu `Docs/GameDev-Knowledge/docs/knowledge/ui.md`.

## 3. Phân chia vai trò & Ranh giới thư mục (Tuyệt đối tuân thủ)
- **Antigravity / Gemini (UI/UX & Animation UI):**
  - **CHỈ** tạo/sửa file trong `Assets/Scripts/UI/` và `Assets/UI/` (ưu tiên UI Toolkit: `UXML`/`USS`), và cập nhật `Docs/HANDOFF.md`.
  - **TUYỆT ĐỐI KHÔNG** sửa code trong thư mục `Gameplay` (`Assets/Scripts/Gameplay/`, `Assets/Scripts/Core/` hoặc logic gameplay cốt lõi).
- **Codex (Gameplay & Core):**
  - **CHỈ** tạo/sửa script logic trong `Assets/Scripts/Gameplay/`, `Assets/Scripts/Core/` và cập nhật `Docs/HANDOFF.md`. **TUYỆT ĐỐI KHÔNG** sửa file UI.

## 4. Quy tắc kiến trúc UI & Phối hợp
- **Giao tiếp tách biệt:** Giao tiếp giữa Gameplay và UI bắt buộc đi qua **C# Events** hoặc **ScriptableObject Events**.
- **Chuẩn UI Toolkit (`Docs/GameDev-Knowledge/docs/knowledge/ui.md`):**
  - Xác định rõ chủ sở hữu state, luồng đóng/mở modal, chuyển và trả focus, và độ ưu tiên khi có nhiều yêu cầu điều hướng cùng lúc.
  - Quản lý chặt chẽ việc đăng ký/hủy callback (`RegisterCallback`/`UnregisterCallback`) và event listeners theo vòng đời Visual Tree để tránh sót listener khi reload.
  - Hỗ trợ đầy đủ trạng thái tương tác (`:hover`, `:active`, `:focus`, `:disabled`), safe area, tỷ lệ `1280 × 720`, chuỗi tiếng Việt có dấu dài, và chống lỗi khi bấm nhanh/bấm Back lúc đang transition.
- **Bàn giao:** Sau khi làm xong một task, cập nhật tóm tắt (file `.uxml`, `.uss`, `.cs` đã tạo/sửa, Event mới) vào `Docs/HANDOFF.md`.
