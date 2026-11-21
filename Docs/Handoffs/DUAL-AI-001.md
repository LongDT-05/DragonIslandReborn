# Thiết lập phát triển song song

## Task ID
DUAL-AI-001

## Owner
Gemini

## Target agent
Codex và chủ dự án review PR

## Base commit
3a3325a2d4504f39350919f483971819576e920a

## Status
ACKNOWLEDGED

## Dependencies
Main tại commit `3a3325a2d4504f39350919f483971819576e920a` (merge PR #1 từ commit gốc `7d04adc607adf58bddb0f05bea6f94beb048ed7d`), thư viện GameDev-Knowledge hiện hữu. Cần Game Design Bible v1.0 để thiết lập baseline chính thức.

## Changed files
Docs/Handoffs/DUAL-AI-001.md (xác nhận bàn giao các tệp từ PR #1: AGENTS.md, GEMINI.md, .agents/rules/, .agents/skills/, .github/, Docs/OWNERSHIP.md, Docs/ARCHITECTURE.md, Docs/SKILLS.md, Docs/REPOSITORY-AUDIT.md, Docs/HANDOFF.md, Docs/Handoffs/, Docs/GDD/, Tools/check_workflow.py).

## Shared interfaces
Đã xác nhận phạm vi quy tắc, CI và tài liệu tích hợp tại commit `3a3325a2d4504f39350919f483971819576e920a` (và commit nhánh `09d92cb`). Mọi giao tiếp giữa Gameplay và Presentation đi qua C# Events / ScriptableObject Events hoặc view model bất biến; bảo toàn API, GUID, save schema và wiring hiện hữu. Mọi thay đổi vùng Shared hoặc tệp runtime hỗn hợp (`IslandConstruction.cs`, `IslandBreedingReview.cs`) sẽ đi qua bàn giao và phối hợp Integration.

## Gameplay constraints
Giữ nguyên hành vi prototype tại commit gốc `7d04adc607adf58bddb0f05bea6f94beb048ed7d` và `3a3325a2d4504f39350919f483971819576e920a`. Gemini không chỉnh sửa logic gameplay, economy, breeding data hoặc Living GDD. Quy tắc chính thức chờ Game Design Bible v1.0 và xác nhận từ chủ dự án.

## UI/animation/VFX requirements
Đã xác nhận Workspace Rules (`.agents/rules/dragon-island.md`, `AGENTS.md`, `GEMINI.md`), typography tiếng Việt (`Baloo 2 ExtraBold`, `Nunito SemiBold`, `Nunito Italic`), chuẩn UI Toolkit (`1280 × 720`, lifecycle callback, focus, interactive states), bảng định tuyến `Docs/SKILLS.md` (chỉ nạp đúng skill chính theo ngữ cảnh như `unity-project-baseline`, `game-ui-design` thay vì nạp toàn bộ thư viện) và ranh giới `Docs/OWNERSHIP.md`.

## Acceptance criteria
Branch `gemini/dual-ai-acknowledgement` chỉ cập nhật `Docs/Handoffs/DUAL-AI-001.md` sang trạng thái `ACKNOWLEDGED`, vượt qua `Tools/check_workflow.py` và mở PR về `main`. Diff đối với `Assets/`, `Packages/`, `ProjectSettings/` và `Docs/GameDev-Knowledge/` hoàn toàn rỗng.

## Test results
Static: Đã xác nhận đọc và áp dụng Workspace Rules, `Docs/SKILLS.md`, `Docs/OWNERSHIP.md`, `Docs/GDD/` và cơ chế đọc handoff từ Codex tại commit `3a3325a2d4504f39350919f483971819576e920a` (kèm đối chiếu gốc `7d04adc607adf58bddb0f05bea6f94beb048ed7d`). Automated: Chạy `python Tools/check_workflow.py 3a3325a2d4504f39350919f483971819576e920a HEAD --branch gemini/dual-ai-acknowledgement` đạt 100%. Unity Editor: Chưa chạy (task chỉ xác nhận cấu hình, không thay đổi game/asset).

## Known issues
Game Design Bible v1.0 ngày 17/11/2026 chưa có trong tree. Tệp partial prototype (`IslandConstruction.cs`, `IslandBreedingReview.cs`) hiện ghép chung logic và UI, cần task Integration riêng khi tách.

## Next actions
Chủ dự án review và merge PR xác nhận `DUAL-AI-001`, đồng thời cung cấp Game Design Bible v1.0. Sẵn sàng cho các task Presentation / Technical Art và Gameplay tiếp theo trên branch riêng.
