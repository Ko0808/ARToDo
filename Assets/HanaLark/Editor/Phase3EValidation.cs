#if UNITY_EDITOR
using System;
using HanaLark.Tests.Editor;
using UnityEditor;
using UnityEngine;

namespace HanaLark.Editor
{
    public static class Phase3EValidation
    {
        [MenuItem("HanaLark/Validate Phase 3E")]
        public static void RunFromMenu()
        {
            if (!RunAll())
            {
                throw new InvalidOperationException("Phase 3E validation failed. See Console.");
            }
        }

        public static void RunBatch()
        {
            EditorApplication.Exit(RunAll() ? 0 : 1);
        }

        private static bool RunAll()
        {
            HanaLarkPhase3ETests tests = new();
            (string Name, Action Test)[] cases =
            {
                (
                    nameof(HanaLarkPhase3ETests.ConfiguredLocationsAreAvailableWithoutRecognition),
                    tests.ConfiguredLocationsAreAvailableWithoutRecognition),
                (
                    nameof(HanaLarkPhase3ETests.SelectedLocationReceivesUnplacedTaskWithoutArCoordinates),
                    tests.SelectedLocationReceivesUnplacedTaskWithoutArCoordinates),
                (
                    nameof(HanaLarkPhase3ETests.LocalDueDateAndTimeConvertsToExpectedUnixTime),
                    tests.LocalDueDateAndTimeConvertsToExpectedUnixTime)
            };

            int failures = 0;
            foreach ((string name, Action test) in cases)
            {
                try
                {
                    test();
                    Debug.Log($"[Phase3E PASS] {name}");
                }
                catch (Exception exception)
                {
                    failures++;
                    Debug.LogException(new Exception($"[Phase3E FAIL] {name}", exception));
                }
            }

            Debug.Log(
                failures == 0
                    ? $"Phase 3E validation passed: {cases.Length}/{cases.Length}."
                    : $"Phase 3E validation failed: {failures}/{cases.Length} failed.");
            return failures == 0;
        }
    }
}
#endif
