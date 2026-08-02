using System;
using HanaLark.Data;
using UnityEngine;

namespace HanaLark.UI
{
    public sealed class TaskPinFactory : MonoBehaviour
    {
        [SerializeField] private TaskPinView taskPinPrefab;
        [SerializeField] private Transform taskPinRoot;

        public TaskPinView Create(
            TaskPinDisplayData data,
            Action<string> onCompletionRequested)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (taskPinPrefab == null)
            {
                throw new InvalidOperationException("Task Pin Prefab is not assigned.");
            }

            if (taskPinRoot == null)
            {
                throw new InvalidOperationException("Task Pin Root is not assigned.");
            }

            TaskPinView view = Instantiate(taskPinPrefab, taskPinRoot, false);
            view.name = $"TaskPin_{data.TaskId}";
            view.transform.localPosition = data.LocalPosition;
            view.Bind(data, onCompletionRequested);
            return view;
        }
    }
}
