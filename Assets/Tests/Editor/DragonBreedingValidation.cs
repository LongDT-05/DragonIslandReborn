using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class DragonBreedingValidation
    {
        [MenuItem("Dragon Island/Baseline/Run dragon breeding checks")]
        public static void Run() => DragonBreedingChecks.Run(message => Debug.Log(message));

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
