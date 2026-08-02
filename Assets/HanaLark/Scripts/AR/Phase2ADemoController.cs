using System;
using System.Collections.Generic;
using HanaLark.Data;
using HanaLark.UI;
using UnityEngine;

namespace HanaLark.AR
{
    /// <summary>
    /// Generates independent task pins from temporary data for Phase 2A.
    /// Phase 2B will replace this source with persistent TaskData.
    /// </summary>
    public sealed class Phase2ADemoController : MonoBehaviour
    {
        [Serializable]
        private sealed class DemoTask
        {
            [SerializeField] private string text = "新しいタスク";
            [SerializeField] private Vector3 localPosition;

            public string Text => text;
            public Vector3 LocalPosition => localPosition;

            public DemoTask(string text, Vector3 localPosition)
            {
                this.text = text;
                this.localPosition = localPosition;
            }
        }

        [SerializeField] private TaskPinFactory taskPinFactory;
        [SerializeField] private bool generateOnStart = true;
        [SerializeField] private List<DemoTask> demoTasks = new()
        {
            new DemoTask("書類を持っていく", new Vector3(-0.04f, 0f, 0.009f)),
            new DemoTask("充電する", new Vector3(0.04f, 0f, 0.009f))
        };

        private readonly List<TaskPinView> spawnedViews = new();

        private void Start()
        {
            if (generateOnStart)
            {
                GenerateDemoTasks();
            }
        }

        [ContextMenu("Generate Demo Tasks")]
        public void GenerateDemoTasks()
        {
            if (taskPinFactory == null)
            {
                Debug.LogError("Phase2ADemoController requires a TaskPinFactory.", this);
                return;
            }

            ClearSpawnedViews();

            for (int index = 0; index < demoTasks.Count; index++)
            {
                DemoTask demoTask = demoTasks[index];
                TaskPinDisplayData data = new(
                    $"phase2a-{index + 1}",
                    demoTask.Text,
                    demoTask.LocalPosition);

                TaskPinView view = taskPinFactory.Create(data, HandleTaskCompleted);
                spawnedViews.Add(view);
            }
        }

        private void HandleTaskCompleted(string taskId)
        {
            Debug.Log($"Task completed: {taskId}", this);
        }

        private void ClearSpawnedViews()
        {
            foreach (TaskPinView view in spawnedViews)
            {
                if (view != null)
                {
                    Destroy(view.gameObject);
                }
            }

            spawnedViews.Clear();
        }
    }
}
