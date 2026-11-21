---
name: unity-tests
description: Run or troubleshoot Unity Edit Mode and Play Mode tests locally or in GameCI, with verified XML results and Editor logs.
---

# Kiểm thử Unity

1. Xác định bản Editor từ `ProjectSettings/ProjectVersion.txt` và đọc phiên bản Test Framework, cấu hình assembly test cùng workflow CI. Dùng Edit Mode cho logic hoặc công cụ Editor không cần vòng đời runtime. Dùng Play Mode khi hành vi phụ thuộc scene, frame, coroutine hoặc vòng đời runtime.
2. Dùng lệnh CI của dự án nếu có. Với Editor cục bộ đã kích hoạt, có thể chạy mẫu dưới đây. `UNITY_EDITOR` là đường dẫn đến Editor đúng phiên bản, `PROJECT_DIR` là đường dẫn tuyệt đối đến dự án và `RESULTS_DIR` là thư mục đầu ra tuyệt đối mới cho mỗi lượt chạy. Đổi `EditMode` thành `PlayMode` và đổi tên tệp khi chạy suite còn lại.

   ```bash
   mkdir -p "$RESULTS_DIR"
   "$UNITY_EDITOR" -batchmode -projectPath "$PROJECT_DIR" \
     -runTests -testPlatform EditMode \
     -testResults "$RESULTS_DIR/editmode.xml" \
     -logFile "$RESULTS_DIR/editmode.log"
   ```

3. Kiểm tra mã thoát, log và XML của lượt chạy vừa thực hiện. Xác nhận suite hoặc test mong đợi thực sự chạy, thống kê riêng test thành công, thất bại và bỏ qua. Nếu XML thiếu hoặc không có test nào chạy, kiểm tra lỗi kích hoạt, biên dịch, bộ lọc và cấu hình test assembly.
4. Với GitHub Actions, đối chiếu `projectPath`, `unityVersion`, `testMode` và `artifactsPath` theo phiên bản action repo đang ghim. Giữ log và kết quả làm artifact khi workflow thất bại để chẩn đoán.

## Nguồn GitHub

- Định nghĩa đầu vào của GameCI Unity Test Runner. Tra lại cùng tệp tại ref action mà CI đang dùng. [game-ci/unity-test-runner action.yml](https://github.com/game-ci/unity-test-runner/blob/main/action.yml)
