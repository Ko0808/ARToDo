#if UNITY_EDITOR
using System;
using HanaLark.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace HanaLark.Editor
{
    public static class Phase3GValidation
    {
        [MenuItem("HanaLark/Validate Phase 3G")]
        public static void RunFromMenu()
        {
            if (!RunAll()) throw new InvalidOperationException("Phase 3G validation failed.");
        }

        public static void RunBatch() => EditorApplication.Exit(RunAll() ? 0 : 1);

        private static bool RunAll()
        {
            HanaLarkPhase3GTests tests = new();
            (string, Action)[] cases =
            {
                (nameof(tests.AssignPlacementConvertsExistingTaskWithoutDuplicatingIt),
                    tests.AssignPlacementConvertsExistingTaskWithoutDuplicatingIt),
                (nameof(tests.AssignedPlacementSurvivesJsonRoundTrip),
                    tests.AssignedPlacementSurvivesJsonRoundTrip)
            };
            int failures = 0;
            foreach ((string name, Action test) in cases)
            {
                try { test(); Debug.Log($"[Phase3G PASS] {name}"); }
                catch (Exception e)
                {
                    failures++;
                    Debug.LogException(new Exception($"[Phase3G FAIL] {name}", e));
                }
            }
            Debug.Log(failures == 0
                ? $"Phase 3G validation passed: {cases.Length}/{cases.Length}."
                : $"Phase 3G validation failed: {failures}/{cases.Length} failed.");
            return failures == 0;
        }
    }
}
#endif
