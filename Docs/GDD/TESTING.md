# Bằng chứng kiểm thử gameplay

- DUAL-AI-001 · Đối chiếu tĩnh đường dẫn, phiên bản Unity, dependencies, tệp .meta và phạm vi thay đổi. Kiểm tra tự động quy trình chạy bằng Python và Git.
- Checkout audit chưa có Unity Test Framework hoặc test assembly. Unity 6000.3.28f1 không hiện diện trong môi trường Cloud đã dùng, nên Edit Mode, Play Mode và animation validation đang chờ chạy.
- Khi có task gameplay, ghi SHA, build/Editor version, rules tham chiếu, lệnh/kịch bản, expected/actual và đường dẫn log/result. Dùng smoke test tương ứng với phạm vi, ví dụ xây và tải lại save trên Đảo 1 hoặc luồng Trứng Lai từ menu dự án. Ghi riêng các trường hợp chưa chạy.

## GDB-001 · Audit tích hợp tài liệu

- **Tĩnh** — SHA audit `1b533a8998d59f5e373ef9aef191bf654c2e5aac`. Đối chiếu 8 script C#, hai scene kể cả recovery, shader, danh mục tài sản, packages/settings, menu Editor và hai script Tools. `EditorBuildSettings.asset` chưa đăng ký scene build. Manifest khai IMGUI và JSON Serialize, chưa có Test Framework. Kết quả từng quy tắc và kịch bản chờ chạy nằm trong [ma trận](DESIGN-TRACEABILITY.md).
- **Nguồn** — SHA-256 v1.0 `f5ae18b8d871788d042ea66ff6ae952dd9edea5f574e04f40614413a71894a06`. Đối chiếu byte cả ba tệp với blob của SHA audit và kiểm tra diff chỉ có tài liệu Markdown.
- **Tự động** — Chạy `git diff --check` và `python3 Tools/check_workflow.py origin/main HEAD --branch codex/gdb-source-import`. Kết quả GitHub Actions được ghi trực tiếp trên PR và xác nhận quyền sở hữu/phạm vi tài liệu theo bộ kiểm tra của repo.
- **Unity/Player** — Chưa chạy compile, Edit Mode, Play Mode, animation, build hoặc kiểm tra save trên Unity `6000.3.28f1` vì môi trường audit chưa có Editor. Menu `Kiểm tra cân bằng công trình` trong [IslandSceneMenu.cs](../../Assets/IslandPrototype/Editor/IslandSceneMenu.cs) là kiểm tra Editor hiện hữu. Tình trạng khớp tĩnh chưa phải nghiệm thu runtime.
