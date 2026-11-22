using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class FoodBoatValidation
    {
        [MenuItem("Dragon Island/Baseline/Run food boat checks")]
        public static void Run() => FoodBoatChecks.Run(message => Debug.Log(message));

        public static void RunBatch()
        {
            try
            {
                Run();
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
