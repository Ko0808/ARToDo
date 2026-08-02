#if UNITY_EDITOR
using System;
using HanaLark.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace HanaLark.Editor
{
    public static class Phase3FValidation
    {
        [MenuItem("HanaLark/Validate Phase 3F")]
        public static void RunFromMenu()
        {
            if (!RunAll()) throw new InvalidOperationException("Phase 3F validation failed.");
        }

        public static void RunBatch() => EditorApplication.Exit(RunAll() ? 0 : 1);

        private static bool RunAll()
        {
            HanaLarkPhase3FTests tests = new();
            (string, Action)[] cases =
            {
                (nameof(tests.OpenFilterCombinesTasksFromEveryLocation),
                    tests.OpenFilterCombinesTasksFromEveryLocation),
                (nameof(tests.DueTasksSortBeforeTasksWithoutDueDate),
                    tests.DueTasksSortBeforeTasksWithoutDueDate),
                (nameof(tests.CompletedFilterExcludesOpenTasks),
                    tests.CompletedFilterExcludesOpenTasks)
            };
            int failures = 0;
            foreach ((string name, Action test) in cases)
            {
                try { test(); Debug.Log($"[Phase3F PASS] {name}"); }
                catch (Exception e)
                {
                    failures++;
                    Debug.LogException(new Exception($"[Phase3F FAIL] {name}", e));
                }
            }
            Debug.Log(failures == 0
                ? $"Phase 3F validation passed: {cases.Length}/{cases.Length}."
                : $"Phase 3F validation failed: {failures}/{cases.Length} failed.");
            return failures == 0;
        }
    }
}
#endif
