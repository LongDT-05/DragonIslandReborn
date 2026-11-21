using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class DragonRosterValidation
    {
        [MenuItem("Dragon Island/Baseline/Run dragon roster checks")]
        public static void Run() => DragonRosterChecks.Run(message => Debug.Log(message));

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
