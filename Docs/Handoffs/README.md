# Bàn giao giữa Codex và Gemini

1. Trước khi sửa, đọc handoff có subsystem, dependency hoặc tệp Shared trùng phạm vi. Kiểm tra PR đang mở và xác định commit gốc.
2. Sao chép [template](TEMPLATE.md) thành `<TASK-ID>.md`. Ghi owner (`Codex`, `Gemini` hoặc `Integration`), agent nhận, phạm vi và quyết định điều phối. Dùng một hồ sơ chính cho mỗi PR.
3. Dùng trạng thái `DRAFT`, `READY`, `ACKNOWLEDGED`, `BLOCKED` hoặc `DONE`. Khi gửi review, cập nhật changed files, contract và bằng chứng kiểm thử. Agent nhận ghi xác nhận với Task ID và commit đã đọc trong tệp hoặc PR, kèm việc còn thiếu. Trước xác nhận, công việc bên nhận vẫn đang chờ.
4. Dẫn handoff trong PR về `main`. Chủ dự án quyết định merge sau review. Khi handoff đã được thực hiện, ghi commit/PR xác minh và chuyển `DONE`.

Chạy `python3 Tools/check_workflow.py BASE HEAD` sau khi commit, với BASE là commit gốc hoặc commit hiện hành của `main`. Với branch Cloud tên tự sinh, khai owner rõ trong mô tả PR và handoff.
