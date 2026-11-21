---
name: unity-addressables
description: Diagnose or implement Unity Addressables loading, instantiation, scene transitions, and release lifetimes in projects using com.unity.addressables.
---

# Unity Addressables

1. Đọc phiên bản package đã phân giải và xác định group, profile, Play Mode Script và nền tảng đang dùng. Tìm nơi chịu trách nhiệm giữ handle hoặc instance trước khi sửa.
2. Khi tải asset bằng `LoadAssetAsync`, giữ handle trong suốt thời gian còn cần asset. Nếu tự dùng `Object.Instantiate` từ prefab đã tải, giữ handle cho tới khi các instance phụ thuộc đã được hủy. Ghép `InstantiateAsync` với API giải phóng instance tương ứng, và ghép tải scene với luồng `UnloadSceneAsync` phù hợp với cách dự án nạp scene.
3. Kiểm tra trạng thái thành công trước khi đọc kết quả. Cho mỗi lần tải, xác định ai giải phóng và khi nào. Xử lý cả lỗi, đối tượng bị hủy khi yêu cầu còn chờ, và kết quả về sau khi scene hoặc yêu cầu đã thay đổi. Giải phóng mỗi tài nguyên do luồng đó sở hữu đúng một lần theo hợp đồng API.
4. Thử tải, sử dụng, giải phóng và tải lại. Thử key thiếu và chuyển scene khi tải còn chờ. Với thay đổi catalog, profile hoặc phân phối từ xa, kiểm tra thêm bằng content build của đúng nền tảng và một player dùng cấu hình đó.

## Nguồn GitHub

- Ví dụ `Basic AssetReference` minh họa tạo instance và vòng đời giải phóng. Dùng mẫu để đối chiếu ý tưởng và kiểm tra lại API theo phiên bản package của dự án. [Addressables-Sample](https://github.com/Unity-Technologies/Addressables-Sample)
