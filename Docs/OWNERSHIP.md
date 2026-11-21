# Quyền sở hữu

| Đường dẫn | Chủ trì | Phạm vi |
| --- | --- | --- |
| `Assets/IslandPrototype/{BuildingEconomy,BreedingReview}.cs` và `.meta` | Codex | Tính giá, giới hạn, logic và dữ liệu bản thử lai |
| `Assets/IslandPrototype/{IslandEnvironment,IslandBreedingVisuals}.cs`, `Editor/IslandTextureImport.cs` và `.meta` | Gemini | Môi trường, render chuyển động lai và import texture |
| `Assets/Resources/`, `Tools/ArtSources/`, `Tools/prepare-island01-environment.py` | Gemini | Resource trình bày và công cụ chuẩn bị ảnh hiện có. Đổi đường dẫn Resources hoặc import contract cần phối hợp |
| `Assets/IslandPrototype/{IslandConstruction,IslandBreedingReview}.cs`, `Editor/IslandSceneMenu.cs` và `.meta` | Shared | State, UI và wiring hiện cùng tệp |
| Scene, prefab, `Assets/_Recovery/`, `Packages/`, `ProjectSettings/` | Shared | Serialization, scene wiring, dependencies và cấu hình |
| `Assets/Scripts/{Gameplay,Core}/`, `Assets/Tests/`, `Docs/GDD/` | Codex | Đường dẫn gameplay/test dự kiến và GDD hiện có |
| `Assets/Scripts/UI/`, `Assets/UI/`, `Assets/Art/` | Gemini | Đường dẫn presentation dự kiến |
| `Assets/Scripts/{Contracts,Integration}/` | Shared | Đường dẫn dự kiến cho API, event schema và wiring |
| Rules, CI, ownership, skill registry và `Docs/GameDev-Knowledge/` | Shared | Đồng bộ quy trình và tài liệu chung |
| `Docs/Handoffs/` | Agent của task | Chủ task tạo hồ sơ, agent nhận ghi xác nhận |

Các đường dẫn chưa phân loại trong Assets, Tools hoặc cấu hình dự án mặc định Shared. Các đường dẫn dự kiến chỉ áp dụng khi task thực tế cần tạo.

Shared yêu cầu ghi phạm vi và liên kết quyết định phối hợp trong handoff. PR `integration/` có thể chạm cả hai vùng khi hồ sơ nêu rõ các bên và phạm vi đã thống nhất. Với hai tệp runtime hỗn hợp, CI yêu cầu cập nhật GDD. Nếu Gemini cần sửa các tệp đó, dùng task Integration và phối hợp với Codex để cập nhật GDD. Review thủ công xác minh phê duyệt từ chủ dự án, thay đổi API/event, tên asset dùng bởi `Resources.Load`, tệp YAML và GUID. Bộ kiểm tra tự động đối chiếu đường dẫn và sự hiện diện của hồ sơ.
