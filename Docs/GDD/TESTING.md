# Bằng chứng kiểm thử gameplay

- DUAL-AI-001 · Đối chiếu tĩnh đường dẫn, phiên bản Unity, dependencies, tệp .meta và phạm vi thay đổi. Kiểm tra tự động quy trình chạy bằng Python và Git.
- Checkout audit chưa có Unity Test Framework hoặc test assembly. Unity 6000.3.28f1 không hiện diện trong môi trường Cloud đã dùng, nên Edit Mode, Play Mode và animation validation đang chờ chạy.
- Khi có task gameplay, ghi SHA, build/Editor version, rules tham chiếu, lệnh/kịch bản, expected/actual và đường dẫn log/result. Dùng smoke test tương ứng với phạm vi, ví dụ xây và tải lại save trên Đảo 1 hoặc luồng Trứng Lai từ menu dự án. Ghi riêng các trường hợp chưa chạy.
