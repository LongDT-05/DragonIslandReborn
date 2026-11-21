using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class IslandSceneMenu
    {
        const string Path = "Assets/IslandPrototype/Island01.unity";

        [MenuItem("Dragon Island/Kiểm tra cân bằng công trình")]
        public static void CheckEconomy()
        {
            if (BuildingEconomy.Price(1, false) != 100000 ||
                BuildingEconomy.Price(29, false) != 250000000 ||
                BuildingEconomy.Chance(10, false) != 10 ||
                BuildingEconomy.Chance(10, true) != 95 ||
                BuildingEconomy.Chance(20, true) != 90 ||
                BuildingEconomy.Capacity(0, 30) != 54997920 ||
                BuildingEconomy.Capacity(1, 30) != 3000960 ||
                BuildingEconomy.Capacity(2, 30) != 105120 ||
                BuildingEconomy.Capacity(3, 30) != 105120)
                throw new System.InvalidOperationException("Bảng cân bằng công trình sai mốc.");
            const long start = 1000;
            var full = BuildingEconomy.Accrue(0,30,0,start,start+259200);
            var partial = BuildingEconomy.Accrue(0,1,0,start,start+75);
            if (full.amount != 54997920 || partial.amount != 87 || partial.since != 1060)
                throw new System.InvalidOperationException("Kho công trình tích lũy sai.");
            Debug.Log("Kiểm tra bảng giá, xác suất và sức chứa công trình đạt.");
        }

        [MenuItem("Dragon Island/Nạp ví kiểm thử trong Play Mode")]
        public static void CreditTestFunds()
        {
            if (!EditorApplication.isPlaying) return;
            var island = Object.FindFirstObjectByType<IslandConstruction>();
            if (island != null) island.CreditTestFunds();
        }

        [MenuItem("Dragon Island/Mở bản thử Đảo 1")]
        public static void Open() => TryOpenIsland();

        [MenuItem("Dragon Island/Nạp nguyên liệu thử Trứng Lai")]
        public static void RefillBreedingReview()
        {
            if (!EditorApplication.isPlaying) return;
            var island = Object.FindFirstObjectByType<IslandConstruction>();
            if (island != null) island.RefillBreedingReviewMaterials();
        }

        [MenuItem("Dragon Island/Chạy thử Trứng Lai")]
        public static void PlayBreedingReview()
        {
            if (TryOpenIsland())
                EditorApplication.EnterPlaymode();
        }

        static bool TryOpenIsland()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null)
            {
                EditorSceneManager.OpenScene(Path);
                return true;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("Đảo 1 – xây dựng").AddComponent<IslandConstruction>();
            return EditorSceneManager.SaveScene(scene, Path);
        }
    }
}
