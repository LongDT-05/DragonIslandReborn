# Thiết lập phát triển song song

## Task ID
DUAL-AI-001

## Owner
Codex

## Target agent
Gemini trong Antigravity, và chủ dự án review PR

## Base commit
7d04adc607adf58bddb0f05bea6f94beb048ed7d

## Status
READY

## Dependencies
Main tại SHA gốc, thư viện GameDev-Knowledge hiện hữu. Cần Game Design Bible v1.0 để thiết lập baseline chính thức.

## Changed files
AGENTS.md, GEMINI.md, .agents/rules/, .agents/skills/, .github/, Docs/OWNERSHIP.md, Docs/ARCHITECTURE.md, Docs/SKILLS.md, Docs/REPOSITORY-AUDIT.md, Docs/HANDOFF.md, Docs/Handoffs/, Docs/GDD/, Tools/check_workflow.py.

## Shared interfaces
Phạm vi chủ dự án giao gồm quy tắc, CI và tài liệu tích hợp. Tài liệu ghi các điểm phối hợp giữa các agent. Bản thử dùng API, GUID, save schema và wiring tại commit gốc. Chủ dự án xác nhận cấu hình khi review PR.

## Gameplay constraints
Giữ hành vi prototype tại commit gốc. Quy tắc chính thức chờ Bible và xác nhận chủ dự án.

## UI/animation/VFX requirements
Giữ typography và chuẩn UI trong AGENTS.md. Khi kích hoạt Antigravity, kiểm tra rule, skill dispatch và quyền vùng Shared trước task presentation đầu tiên.

## Acceptance criteria
PR riêng về main chứa quy tắc, audit, registry, Living GDD, handoff, ownership và kiểm tra tự động. Diff Assets, Packages, ProjectSettings và thư viện GameDev-Knowledge rỗng.

## Test results
Static audit Unity manifest/version, Git ignore và meta pairing. Kiểm tra Python/Git đạt trên diff của PR. Fixture xác nhận chặn branch sai owner, tệp visual do Codex sửa, thiếu GDD và trường handoff trống, đồng thời cho qua task Integration có GDD đầy đủ. Unity Editor, Play Mode và animation chưa chạy.

## Known issues
Bible chưa có trong tree. Tệp partial prototype ghép logic và UI. Chưa xác minh Antigravity trong phiên Cloud.

## Next actions
Gemini mở checkout và xác minh Workspace Rules theo GEMINI.md, sau đó ghi Task ID và commit đã đọc trong PR hoặc handoff. Chủ dự án cung cấp Bible và review PR.
