---
name: ai-video-workflow
description: Compare offline AI video generation models, document a ComfyUI video workflow, or review generated video for a game asset handoff.
---

# Video AI

1. Xác định dạng đầu vào, đầu ra, mục đích sử dụng, độ dài, FPS, aspect ratio và tiêu chí duyệt. Chọn một ứng viên trong tài liệu theo kiểu điều kiện đầu vào và ngân sách VRAM/thời gian.
2. Ghi commit công cụ, checkpoint cụ thể, workflow và phiên bản node nếu dùng ComfyUI, seed, kích thước, số frame, tham số suy luận và fingerprint đầu vào. Kiểm tra điều khoản riêng cho mã, weight, đầu vào và đầu ra trước khi đưa asset vào dự án.
3. Lập một phép so sánh clip ngắn với cùng đầu vào và yêu cầu đầu ra. Chỉ chạy trên công cụ đã được cấp quyền và chuẩn bị sẵn. Nếu chưa có runtime, bàn giao phiếu thử và ghi rõ chưa suy luận.
4. Duyệt drift, flicker, biến dạng, nhịp chuyển động, loop và độ nhất quán với thiết kế. Với Unity, xác minh codec, alpha nếu cần, audio, thời gian giải mã và đường phát trên nền tảng đích. Chuyển sang game-asset-pipeline nếu cần bàn giao có thể tái lập.

Xem [Video AI và đồ thị offline](../../../docs/knowledge/ai-video.md).
