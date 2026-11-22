using System;
using UnityEditor;
using UnityEngine;

namespace DragonIslandReborn
{
    public static class LifeTowerValidation
    {
        [MenuItem("Dragon Island/Baseline/Run life tower checks")]
        public static void Run() => LifeTowerChecks.Run(message => Debug.Log(message));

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
