#if UNITY_EDITOR
using System;
using HanaLark.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace HanaLark.Editor
{
    public static class Phase3DValidation
    {
        [MenuItem("HanaLark/Validate Phase 3D")]
        public static void RunFromMenu()
        {
            if (!RunAll())
            {
                throw new InvalidOperationException("Phase 3D validation failed. See Console.");
            }
        }

        public static void RunBatch()
        {
            bool succeeded = RunAll();
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        private static bool RunAll()
        {
            HanaLarkPhase3DTests tests = new();
            (string Name, Action Test)[] cases =
            {
                (
                    nameof(HanaLarkPhase3DTests.Version1SaveMigratesWithoutLosingExistingTask),
                    tests.Version1SaveMigratesWithoutLosingExistingTask),
                (
                    nameof(HanaLarkPhase3DTests.Version2TaskRoundTripsDueDateAndPlacementMode),
                    tests.Version2TaskRoundTripsDueDateAndPlacementMode),
                (
                    nameof(HanaLarkPhase3DTests.MovingTaskToAnotherSpaceClearsArPlacement),
                    tests.MovingTaskToAnotherSpaceClearsArPlacement),
                (
                    nameof(HanaLarkPhase3DTests.DueStatusDistinguishesOverdueTodayAndNoDueDate),
                    tests.DueStatusDistinguishesOverdueTodayAndNoDueDate)
            };

            int failures = 0;
            foreach ((string name, Action test) in cases)
            {
                try
                {
                    test();
                    Debug.Log($"[Phase3D PASS] {name}");
                }
                catch (Exception exception)
                {
                    failures++;
                    Debug.LogException(new Exception($"[Phase3D FAIL] {name}", exception));
                }
            }

            Debug.Log(
                failures == 0
                    ? $"Phase 3D validation passed: {cases.Length}/{cases.Length}."
                    : $"Phase 3D validation failed: {failures}/{cases.Length} failed.");
            return failures == 0;
        }
    }
}
#endif
