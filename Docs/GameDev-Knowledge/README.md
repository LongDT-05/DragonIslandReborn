# GameDev-Knowledge

Thư viện Codex Skill và tài liệu phát triển game dùng chung cho nhiều dự án, ưu tiên Unity 6.3 LTS (`6000.3.x`). Codex Skill là hướng dẫn theo nhiệm vụ. Các phần mềm, thư viện và mô hình được nghiên cứu là nguồn tham chiếu hoặc công cụ tùy chọn của dự án đích.

- [Chọn skill theo nhiệm vụ](AGENTS.md)
- [Danh mục nguồn GitHub và phiên bản đã đọc](docs/knowledge/sources.yaml)
- [Sprite, animation, rigging và parallax](docs/knowledge/visual-assets.md)
- [Video AI và ComfyUI](docs/knowledge/ai-video.md)
- [UI và điều hướng](docs/knowledge/ui.md)
- [Bàn giao và import asset](docs/knowledge/asset-pipeline.md)
- [Bổ sung và cập nhật nguồn](docs/knowledge/contributing.md)
- [Kịch bản kiểm tra định tuyến](docs/knowledge/validation.md)

Codex trong checkout này có thể phát hiện các skill dưới `.agents/skills/`. Gọi đích danh khi cần, ví dụ `$sprite-animation-pipeline`. Từ checkout khác, có thể chỉ định đường dẫn đến `SKILL.md` nếu agent truy cập được thư viện. Khi phân phối skill mới sang checkout khác, giữ nguyên đường dẫn `.agents/skills/` và `docs/knowledge/` tương ứng để các liên kết còn hoạt động. Bốn skill Unity cơ bản có phần tham chiếu ngay trong tệp skill và có thể mang sang riêng.
