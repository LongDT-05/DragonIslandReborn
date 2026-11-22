using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class CommonDragonCombatValidation
    {
        [MenuItem("Dragon Island/Baseline/Run common dragon combat checks")]
        public static void Run() => CommonDragonCombatChecks.Run(message => Debug.Log(message));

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
