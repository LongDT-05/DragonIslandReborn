---
name: game-asset-pipeline
description: Define provenance, reproducible imports, or acceptance checks for game asset handoffs across tools and target platforms.
---

# Bàn giao asset game

1. Xác định người sở hữu, đầu vào chỉnh sửa được, đầu ra giao cho game và quy tắc được duyệt trong dự án đích. Ghi quyền dùng và nguồn của từng đầu vào, kể cả model hoặc font nếu có.
2. Ghi phiên bản công cụ, cấu hình xuất, đường dẫn đích, thông số import và tiêu chí chất lượng. Dùng skill chuyên ngành nếu cần sửa bản thân asset. Với Unity, giữ `.meta` và GUID ổn định; không ghi đè đầu vào hoặc asset đã duyệt khi thử nghiệm.
3. Import vào checkout thử được phép. Chạy lại một lượt import và so sánh số asset/sub-asset, tham chiếu trong prefab/scene và metadata xuất. So hash cho đầu ra xác định được byte; dùng kiểm tra chất lượng ghi trước cho đầu ra không xác định.
4. Kiểm tra asset trong player hoặc trên thiết bị đích khi khả năng tương thích phụ thuộc nền tảng. Ghi rõ phiên bản, người duyệt, kết quả, ngoại lệ và điều kiện rollback trong hồ sơ bàn giao.

Xem [Hợp đồng bàn giao](../../../docs/knowledge/asset-pipeline.md).
