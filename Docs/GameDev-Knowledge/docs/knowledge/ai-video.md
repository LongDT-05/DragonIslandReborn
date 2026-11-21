# Video AI và đồ thị offline

Dùng clip đã duyệt cho mockup, cutscene hoặc nền động trong Unity 6.3 LTS. Các nguồn được đọc ở cấp tài liệu và mã chọn lọc, chưa benchmark hay suy luận. ID nguồn và bằng chứng theo commit nằm trong [sources.yaml](sources.yaml).

| Nguồn | Loại và kỹ thuật đã đối chiếu | Khi cân nhắc |
| --- | --- | --- |
| **wan-2-2** | Họ model và mã inference. README giải thích MoE của A14B và biến thể TI2V-5B. `generate.py` chọn theo task và truyền seed, số frame, offload sang pipeline. | Chọn checkpoint theo dữ liệu điều kiện và giới hạn tài nguyên. Đo VRAM và thời gian bằng cấu hình cụ thể. |
| **ltx-video** | Họ model legacy và thư viện inference. README mô tả cách xử lý kích thước/số frame. YAML đã đọc cho bản distilled dùng hai pass và tham chiếu spatial upscaler. | Thử preset nhỏ cho vòng lặp dựng nhanh. Ghi checkpoint, encoder, upscaler và mọi cấu hình phụ thuộc. Quy tắc của nhánh legacy không mặc nhiên áp dụng cho LTX-2.x. |
| **framepack** | Kiến trúc dự đoán theo đoạn và phần mềm demo. README mô tả nén ngữ cảnh frame. Worker đặt seed, chọn bucket kích thước và sinh theo đoạn latent. | Với ảnh tham chiếu cần kéo dài, kiểm tra drift và nhất quán giữa các đoạn. Kết quả còn phụ thuộc phần cứng, mức lượng tử hóa và cấu hình. |
| **comfyui** | Phần mềm điều phối đồ thị. Ví dụ API gửi graph ở trường `prompt`, mã thực thi có validation, cache và hàng đợi. | Giữ workflow JSON chỉnh sửa được và payload API tương ứng nếu có tự động hóa. Ghim phiên bản của core, custom node và model riêng. |

## Quy trình thử có thể lặp lại

1. Chọn ảnh đầu vào đã được cấp quyền, một clip ngắn và tiêu chí cụ thể về chủ thể, chuyển động, tỉ lệ, thời lượng, FPS, âm thanh và vòng lặp.
2. Ghi model/checkpoint và điều khoản tương ứng, commit công cụ, phiên bản node, seed, cấu hình suy luận và hash của đầu vào. Nếu so sánh ứng viên, giữ đầu vào và tiêu chí như nhau. Seed dùng để truy lại cấu hình; có thể có sai khác giữa các môi trường.
3. Duyệt cả các đoạn chuyển nhanh và khung đầu/cuối. Loại clip có flicker, drift, biến dạng hoặc sai thiết kế. Kiểm tra điều khoản của weight và ảnh, âm thanh, dữ liệu điều kiện riêng với giấy phép phần mềm.
4. Bàn giao clip đã duyệt qua [quy trình asset](asset-pipeline.md). Chọn định dạng dựa trên nền tảng build và xác minh phát bằng player đích, nhất là codec, alpha, audio, độ phân giải và chi phí giải mã.
