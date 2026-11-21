# Ghi chú phát triển game · Dragon Island Reborn

Khi nghiên cứu kỹ thuật thiết kế hoặc phát triển game cho project, bổ sung vào tài liệu này ngày, nguồn, điều đã học, cách áp dụng và cách kiểm tra trong game. Các quyết định về phong cách giao diện được ghi trong PHONG-CACH-GIAO-DIEN.md.

## 19-11-2026 · Aseprite và sprite động

- Tách lớp hình chính, vệt sáng, đốm sáng và bụi để chỉnh màu, thời lượng và độ che phủ từng lớp. Dùng timeline và tag để đánh dấu ba nhịp tụ sáng, hiện công trình và tàn sáng. Dùng onion skin để kiểm tra hướng chuyển động giữa các khung. [Aseprite](https://github.com/aseprite/aseprite) · [Timeline](https://www.aseprite.org/docs/timeline/) · [Onion skinning](https://www.aseprite.org/docs/onion-skinning/)
- Khi cần đưa animation tạo trong Aseprite vào Unity, giữ tệp nguồn theo lớp và xuất sprite sheet PNG kèm JSON. CLI hỗ trợ `--sheet`, `--data` và `--list-tags`. Dùng kích thước và thời lượng khung từ dữ liệu xuất nếu sheet được cắt hoặc đóng gói. [CLI Aseprite](https://www.aseprite.org/docs/cli/) · [Sprite sheet](https://www.aseprite.org/docs/sprite-sheet/)
- Với hiệu ứng dựng bằng mã hiện tại, áp dụng cùng nguyên tắc phân lớp. Tính tâm từ chân sprite, vẽ nửa sau của dải sáng dưới sprite và nửa trước trên sprite. Kiểm tra riêng công trình cao và mỏ bè ở kích thước Game View thực tế.

## 19-11-2026 · Font giao diện tiếng Việt

- Dùng Baloo 2 ExtraBold cho nhãn điều khiển và tiêu đề. Dùng Nunito SemiBold cho nội dung lẫn chỉ số, bản Italic cho thông báo. Đi kèm SIL Open Font License của từng họ chữ. [Baloo 2](https://github.com/google/fonts/tree/main/ofl/baloo2) · [Nunito](https://github.com/google/fonts/tree/main/ofl/nunito)
- Xuất các font TTF tĩnh từ trục độ đậm để Unity dùng các trọng lượng đã chọn. Kiểm tra bảng mã với các tên công trình và biển ĐẤT TRỐNG. Đo nhóm icon và chữ trước khi căn giữa trong nút.

## 20-11-2026 · Agent Sprite Forge

- Bắt đầu từ một ảnh nhân vật đã duyệt và làm một clip riêng cho từng hành động. Căn tỉ lệ, chân và điểm neo theo ảnh chuẩn trước khi tách nền và đóng gói. Đo điểm nối vòng lặp cho idle hoặc walk. Với hành động một lần, khóa khung va chạm vào thời điểm mong muốn. [Agent Sprite Forge](https://github.com/0x0funky/agent-sprite-forge) · [Quy trình video2dsprite](https://github.com/0x0funky/agent-sprite-forge/blob/main/skills/video2dsprite/SKILL.md)
- Với Dragon Island Reborn, dùng quy trình đó để thử sprite rồng baby và animation theo hướng nhìn. Giữ bản HD có alpha mềm để hợp mỹ thuật hiện tại. Kiểm tra canvas, điểm neo và metadata PNG trước khi thiết lập Sprite và Animator riêng trong Unity.
- Với cảnh đảo, dùng ảnh nền làm mốc. Tách lớp nước khỏi phần đất và kiểm tra đường nối của vòng lặp trước khi tích hợp. Bản duyệt mặt biển chạy bằng các lớp nước và hiệu ứng riêng trong project.

## 20-11-2026 · Môi trường Đảo 1

- Áp dụng `image-parallax` và `game-asset-pipeline` từ GameDev-Knowledge tại commit `299837c7d56583e1301eb88739e11ce2f71bd394`. [Nguồn kỹ thuật](https://github.com/LongDT-05/GameDev-Knowledge/tree/299837c7d56583e1301eb88739e11ce2f71bd394)
- `Island.png` là ảnh gốc. Các kênh R, G, B và A của `WaterMask.png` lần lượt đánh dấu biển, độ xa bờ, thác và hồ. `WaveDetail.png` chứa chi tiết mặt nước từ ảnh gốc, kéo đệm từ các điểm nước hợp lệ để mép đá và cầu tàu không lọt vào lớp sóng. Hai ảnh dữ liệu dùng tuyến tính, tắt nén và mipmap.
- `IslandWater.shader` chạy hai hướng sóng trong vòng 8 giây. Tùy khoảng cách bờ, shader điều chỉnh độ dịch của gợn nước, đồng thời vẽ nhịp bọt ven bờ, gợn gần cầu tàu, dòng thác và hơi nước. `IslandEnvironment.cs` kết xuất một lượt vào ảnh nền trong Unity. `IslandConstruction.cs` dùng nền tĩnh khi phần cứng hoặc tài nguyên shader không khả dụng.
- Đã kiểm tra cú pháp C# và kết xuất công thức shader qua OpenGL ngoài Unity. Bốn phía biển, vùng cầu tàu, hai tầng thác và hồ đều có chuyển động. Các điểm đối chiếu trên cỏ, vách đá, cây, cầu và buồm giữ nguyên giữa các khung. Hai đầu chu kỳ trùng nhau. Còn cần xác minh Play Mode, trình biên dịch shader của Unity và hiệu năng trong Unity 6000.3.28f1.
- Để cập nhật một bản Đảo 1 đang chạy, giải nén gói môi trường tại gốc dự án rồi mở scene `Island01` và bấm Play. Nếu dự án vừa được tạo, dùng menu **Dragon Island → Mở bản thử Đảo 1** để tạo scene trước.

## 20-11-2026 · Cây vàng, thuyền và hậu cảnh Đảo 1

- Dùng `image-parallax` và `game-asset-pipeline` theo mốc GameDev-Knowledge `299837c7d56583e1301eb88739e11ce2f71bd394`. Biển, chi tiết sóng, hai đảo xa và hai lớp mây nằm trong `Assets/Resources/IslandPrototype/Environment/Shared/`. Thêm đảo bằng một thư mục mang mã đảo với `Foreground.png`, `ForegroundMask.png`, `WaterMask.png` và `Layout.json`. Truyền mã đó vào `IslandEnvironment` để dùng chung hậu cảnh. Tọa độ dùng khung chuẩn 1280 × 720. Các trường trong `Layout.json` đặt vị trí thác, bến, tán cây, thuyền và điểm phát lá. Tán cây và thuyền là các lớp tùy chọn.
- `Island.png` là ảnh gốc và phương án hiển thị tĩnh. `Island01/Foreground.png` giữ bố cục gốc, bỏ các lá rời vẽ sẵn và có vùng nước, đất vẽ bù dưới các lớp chuyển động. Tán lắc theo chiều cao, lá rời có vòng đời và hướng bay riêng. Thuyền lớn hơn 12,5%, nhún và nghiêng quanh mực nước. Buồm và cờ có độ lệch tăng dần về mép tự do, neo tại cột buồm.
- Các sprite đảo xa, mây và lá được tạo bằng ImageGen. Ảnh nguồn nằm trong `Tools/ArtSources/IslandDecorAtlas.png`. Xuất lại các lớp bằng `python Tools/prepare-island01-environment.py Tools/ArtSources/IslandDecorAtlas.png` với Pillow, NumPy, SciPy và OpenCV. Công cụ dùng mặt nạ nước của bản trước ở `Environment/WaterMask.png` làm mốc. Asset màu dùng sRGB và viền alpha. Mặt nạ và dữ liệu sóng dùng tuyến tính. Các lớp môi trường tắt nén và mipmap trong Unity.
- Đã kiểm tra cú pháp C#, kết xuất công thức shader trong OpenGL và so sánh các vùng theo thời gian. Tán cây, thân thuyền, buồm, cờ, mây, biển và thác có chuyển động. Các điểm mẫu dưới chân cây và trên cầu tàu giữ vị trí. Vòng chuyển động khép lại sau 48 giây. Đã thử ẩn lớp đảo để kiểm tra hậu cảnh dùng chung. Còn cần xác minh Play Mode và hiệu năng trong Unity 6000.3.28f1.

## 20-11-2026 · Tiếp giáp bờ biển và mây trôi

- Tiếp tục áp dụng `image-parallax` và `game-asset-pipeline` từ GameDev-Knowledge tại mốc `299837c7d56583e1301eb88739e11ce2f71bd394`. Mở rộng dải hòa màu `ForegroundMask` ra phía biển và tăng bề rộng ở bờ gần máy quay. `Island01/ShoreData.png` dùng R cho vùng nông, G cho bọt, B cho vùng tiếp nước và A cho chi tiết ánh sáng của mặt nước. Các lớp đá và cỏ tiếp tục dùng hình gốc. Lớp nước nông lấy chi tiết từ bờ của đảo để gợn biển khơi chuyển sang nhịp sóng nhỏ gần đá.
- Năm cụm mây có quỹ đạo riêng, khoảng 324–458 px theo khung chuẩn 1280 × 720. Mây bắt đầu và kết thúc ngoài khung, có độ phủ nhẹ khi đi qua phần trên của địa hình. Chu kỳ mây 96 giây giữ quan hệ với chu kỳ nước 8 giây và chuyển động cây, thuyền 48 giây. Đảo xa mờ dần sát mặt nước.
- `Tools/ArtSources/WindCloudSource.png` giữ atlas mây nguồn do ImageGen tạo. Để xuất lại, chạy `python Tools/prepare-island01-environment.py Tools/ArtSources/IslandDecorAtlas.png --cloud-source Tools/ArtSources/WindCloudSource.png`. Atlas chạy trong Unity là `Shared/WindClouds.png`. `ShoreData.png` được nhập tuyến tính và giữ cả bốn kênh.
- Đã kiểm tra bản kết xuất OpenGL ở năm vị trí dọc chiều ngang, khớp hình tại hai đầu chu kỳ 96 giây và xem riêng lớp biển khi ẩn đảo. Hash của sprite cây, thuyền và `Layout.json` trùng với bản đã duyệt. Play Mode và hiệu năng trong Unity 6000.3.28f1 còn chờ xác minh.

## 20-11-2026 · Đường chân trời Đảo 1

- Dùng `image-parallax` và `game-asset-pipeline` tại commit `299837c7d56583e1301eb88739e11ce2f71bd394`. Đặt đường chân trời tại hàng 178 của bố cục 1280 × 720, xấp xỉ vạch đỏ ở ảnh duyệt. Biển phía dưới chuyển dần từ dải nước xa sang mặt biển có sóng.
- `Shared/SkyHorizon.png` chứa bầu trời và các dãy đảo xa trong sương. Mây từ `Shared/WindClouds.png` chạy ngang trong lớp trời rồi được địa hình che khuất. `Island01/HorizonIsland.png` là lớp RGBA của phần đảo cao trước trời, có viền đã làm sạch màu biển cũ. Khi làm đảo khác, dùng chung bầu trời, mây và biển, đồng thời chuẩn bị lớp RGBA tương ứng cho phần địa hình cao của đảo đó.
- `Tools/ArtSources/TropicalHorizonSource.png` là ảnh nền do ImageGen tạo, có đường nước nguồn ở hàng 784. Xuất lại bằng lệnh dưới đây.

  ```sh
  python Tools/prepare-island01-environment.py Tools/ArtSources/IslandDecorAtlas.png \
    --cloud-source Tools/ArtSources/WindCloudSource.png \
    --sky-source Tools/ArtSources/TropicalHorizonSource.png --sky-waterline 784
  ```

- Đã rà mép cây, vách đá và thác qua nhiều khung OpenGL. Đã kiểm tra mây ở năm vị trí dọc chiều ngang, vùng biển dưới chân trời, vùng trời khi chỉ đổi pha sóng và điểm nối của vòng lặp 96 giây. Play Mode và hiệu năng trên Unity 6000.3.28f1 còn cần xác minh.

## 20-11-2026 · Ngày đêm theo giờ Việt Nam

- Áp dụng `image-parallax` và `game-asset-pipeline` từ GameDev-Knowledge tại commit `299837c7d56583e1301eb88739e11ce2f71bd394`. `IslandEnvironment.cs` quy đổi đồng hồ UTC của máy sang UTC+7. Hai mốc là 06:00 và 18:00, với chuyển sáng từ 05:40 đến 06:20 và chuyển tối từ 17:40 đến 18:20. Đồng hồ ngày đêm cập nhật độc lập với thời gian chạy hiệu ứng.
- Shader đổi màu trời, biển và địa hình, đồng thời đặt mặt trời hoặc mặt trăng phía sau mây và địa hình. Đom đóm dùng điểm bay trong `Island01/Layout.json` và mờ dần theo lượng ánh sáng. Công trình nhận sắc đêm ở lớp hình đặt trên đảo để cùng ánh sáng với môi trường. Giao diện dùng lớp riêng.
- Dựng lại alpha của cây vàng quanh khe thân và các dải treo để loại màu xanh của biển cũ cùng các mảng cỏ nhỏ. Các lớp nền đã làm sạch được xuất lại từ `Island.png` gốc. Ảnh mặt trăng do ImageGen tạo nằm tại `Tools/ArtSources/MoonSource.png`. Chạy lệnh xuất của phần đường chân trời với thêm `--moon-source Tools/ArtSources/MoonSource.png` để xuất mặt trăng và sprite đom đóm.
- Đã kiểm tra cú pháp C#, quy đổi giờ UTC+7 qua nửa đêm và các mốc sáng tối bằng mẫu thời gian, đồng thời xem bản kết xuất OpenGL lúc 12:00, 18:00 và 21:00. Video tăng tốc hoàng hôn để nhìn rõ độ chuyển sáng. Play Mode và hiệu năng trong Unity 6000.3.28f1 còn cần xác minh.
