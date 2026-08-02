using System;
using UnityEngine;

namespace HanaLark.Data
{
    [Serializable]
    public sealed class TaskPinDisplayData
    {
        [SerializeField] private string taskId;
        [SerializeField] private string text;
        [SerializeField] private Vector3 localPosition;
        [SerializeField] private bool isCompleted;

        public string TaskId => taskId;
        public string Text => text;
        public Vector3 LocalPosition => localPosition;
        public bool IsCompleted => isCompleted;

        public TaskPinDisplayData(
            string taskId,
            string text,
            Vector3 localPosition,
            bool isCompleted = false)
        {
            this.taskId = taskId;
            this.text = text;
            this.localPosition = localPosition;
            this.isCompleted = isCompleted;
        }
    }
}
