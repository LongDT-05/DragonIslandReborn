# DragonIslandReborn (Unity 6.3 LTS)

## Trước khi sửa

1. Xác định Task ID, agent, commit gốc và phạm vi từ `main`. Mở [ownership](Docs/OWNERSHIP.md), [handoffs](Docs/Handoffs/README.md), [Living GDD](Docs/GDD/README.md), [Game Design Bible v1.0](Docs/GDD/GAME-DESIGN-BIBLE-v1.0.md) và bằng chứng phê duyệt liên quan. Đọc [BAT-DAU.md](BAT-DAU.md) và [ghi chú phát triển](GHI-CHU-PHAT-TRIEN-GAME.md) theo phạm vi.
2. Dùng [skill registry](Docs/SKILLS.md) để chọn một skill chính và đọc SKILL.md cùng các mục tham chiếu cần thiết. Kiểm tra hướng dẫn lồng trong thư mục.
3. Đối chiếu handoff đang mở và PR cùng phạm vi. Với vùng Shared, thống nhất tệp, serialization/API và tiêu chí nghiệm thu trước khi sửa. Chủ dự án phải đồng ý trước khi thay đổi gameplay hoặc thiết kế hình ảnh đã duyệt. Ghi liên kết quyết định trong handoff/PR.

## Phân công

- Codex phụ trách gameplay, dữ liệu và state, combat, AI, economy, progression, kiểm thử gameplay và Living GDD. Tín hiệu gameplay điều khiển Animator đi qua hợp đồng dùng chung. Quyền tác giả rig, clip và Animator Controller thuộc Gemini.
- Gemini phụ trách UI/UX, sprite, technical art, rigging, animation, VFX, shader và trình bày. Tương tác chuyển yêu cầu về gameplay qua hợp đồng; tính toán luật game và ghi trạng thái thuộc gameplay.
- Dùng [architecture](Docs/ARCHITECTURE.md) để xác định vai trò của tệp hiện hữu. Asset và tệp .meta đi cùng nhau. Giữ GUID và tránh commit tệp sinh ra từ Editor.

## Chuẩn UI

- Ưu tiên Unity UI Toolkit (UXML/USS) cho UI mới theo phạm vi đã duyệt. Giữ bảng chữ tiếng Việt Baloo 2 ExtraBold cho tiêu đề/nhãn nút, Nunito SemiBold cho nội dung/chỉ số và Nunito Italic cho thông báo.
- **Chuẩn UI Toolkit (`Docs/GameDev-Knowledge/docs/knowledge/ui.md`):**
  - Xác định rõ chủ sở hữu state, luồng đóng/mở modal, chuyển và trả focus, và độ ưu tiên khi có nhiều yêu cầu điều hướng cùng lúc.
  - Quản lý chặt chẽ việc đăng ký/hủy callback (`RegisterCallback`/`UnregisterCallback`) và event listeners theo vòng đời Visual Tree để tránh sót listener khi reload.
  - Hỗ trợ đầy đủ trạng thái tương tác (`:hover`, `:active`, `:focus`, `:disabled`), safe area, tỷ lệ `1280 × 720`, chuỗi tiếng Việt có dấu dài, và chống lỗi khi bấm nhanh/bấm Back lúc đang transition.

## Giao việc

- Dùng branch riêng `codex/`, `gemini/` hoặc `integration/` từ `main`. Với branch do Codex Cloud cấp, ghi owner trong PR và handoff. GitHub là nguồn chính thức. Tránh direct push vào `main`, force push, ghi đè thay đổi song song và tự merge.
- Cập nhật handoff cho từng task. Với gameplay, đối chiếu Game Design Bible trước khi sửa. Cập nhật Living GDD, trạng thái triển khai, changelog, bằng chứng kiểm thử và handoff trong cùng PR. Addendum cần đối chiếu quyết định của chủ dự án. Roadmap dùng để định hướng triển khai. Ghi kết quả static, automated và Unity Editor riêng. Mở PR về `main` khi có quyền, hoặc chuẩn bị commit để dùng Create PR của Codex Web.
