# Kiến trúc Unity

| Lớp | Hiện trạng | Hướng cho task tương lai |
| --- | --- | --- |
| Gameplay | `BuildingEconomy.cs`, `BreedingReview.cs`, save và thao tác trong `IslandConstruction.cs` | Gameplay sở hữu state, rule, validation và persistence |
| Presentation | `IslandEnvironment.cs`, `IslandBreedingVisuals.cs`, OnGUI trong prototype, `Assets/Resources/IslandPrototype/` | Đọc snapshot/event, hiển thị trạng thái, gửi intent đã định nghĩa; đăng ký/hủy listener theo vòng đời |
| Shared contracts | Partial class và serialization hiện hữu tạo ra phụ thuộc nội bộ | Công khai event, interface hoặc dữ liệu bất biến. Ghi payload, thứ tự, lifecycle và tương thích save/prefab trước khi đổi |
| Integration | `Island01.unity`, `Editor/IslandSceneMenu.cs`, liên kết runtime trong prototype | Scene/composition root và adapter nối input/UI với gameplay và nối events với UI/animation/VFX |

Luồng mục tiêu là `Input/UI → intent → gameplay → snapshot/event → presentation`. Gameplay kiểm tra intent rồi mới ghi state. Adapter chịu trách nhiệm wiring; đường dẫn Resources và GUID được xem như một phần hợp đồng tích hợp.

Việc tách các partial đang dùng chung cần PR riêng. Trước khi tách, ghi baseline save, binding scene, hành vi UI và kịch bản lai. Đối chiếu [quyền sở hữu](OWNERSHIP.md) trước khi đề xuất một thay đổi.
