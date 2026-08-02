using System;
using UnityEngine;

namespace HanaLark.Data
{
    [Serializable]
    public sealed class TaskData
    {
        [SerializeField] private string taskId;
        [SerializeField] private string text;
        [SerializeField] private SerializableVector3 localPosition;
        [SerializeField] private TaskPlacementMode placementMode;
        [SerializeField] private long dueAtUnixTime;
        [SerializeField] private bool isCompleted;
        [SerializeField] private long createdAtUnixTime;
        [SerializeField] private long completedAtUnixTime;

        public string TaskId => taskId;
        public string Text => text;
        public Vector3 LocalPosition => localPosition.ToVector3();
        public TaskPlacementMode PlacementMode => placementMode;
        public long DueAtUnixTime => dueAtUnixTime;
        public bool HasDueDate => dueAtUnixTime > 0;
        public bool IsCompleted => isCompleted;
        public long CreatedAtUnixTime => createdAtUnixTime;
        public long CompletedAtUnixTime => completedAtUnixTime;

        public TaskData(string text, Vector3 localPosition)
            : this(
                Guid.NewGuid().ToString("N"),
                text,
                localPosition,
                TaskPlacementMode.MarkerLocal,
                0,
                false,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                0)
        {
        }

        public TaskData(
            string text,
            long dueAtUnixTime,
            TaskPlacementMode placementMode,
            Vector3 localPosition)
            : this(
                Guid.NewGuid().ToString("N"),
                text,
                localPosition,
                placementMode,
                dueAtUnixTime,
                false,
                DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                0)
        {
        }

        public TaskData(
            string taskId,
            string text,
            Vector3 localPosition,
            bool isCompleted,
            long createdAtUnixTime,
            long completedAtUnixTime)
            : this(
                taskId,
                text,
                localPosition,
                TaskPlacementMode.MarkerLocal,
                0,
                isCompleted,
                createdAtUnixTime,
                completedAtUnixTime)
        {
        }

        public TaskData(
            string taskId,
            string text,
            Vector3 localPosition,
            TaskPlacementMode placementMode,
            long dueAtUnixTime,
            bool isCompleted,
            long createdAtUnixTime,
            long completedAtUnixTime)
        {
            this.taskId = taskId;
            this.text = text;
            this.localPosition = new SerializableVector3(localPosition);
            this.placementMode = placementMode;
            this.dueAtUnixTime = Math.Max(0, dueAtUnixTime);
            this.isCompleted = isCompleted;
            this.createdAtUnixTime = createdAtUnixTime;
            this.completedAtUnixTime = completedAtUnixTime;
        }

        public bool IsOverdueAt(long unixTimeSeconds)
        {
            return !isCompleted && dueAtUnixTime > 0 && dueAtUnixTime < unixTimeSeconds;
        }

        public TaskPinDisplayData ToDisplayData()
        {
            return new TaskPinDisplayData(taskId, text, LocalPosition, isCompleted);
        }

        internal void Complete(long completedTime)
        {
            if (isCompleted)
            {
                return;
            }

            isCompleted = true;
            completedAtUnixTime = completedTime;
        }

        internal void Reopen()
        {
            isCompleted = false;
            completedAtUnixTime = 0;
        }

        internal void UpdateDetails(string newText, long newDueAtUnixTime)
        {
            text = newText;
            dueAtUnixTime = Math.Max(0, newDueAtUnixTime);
        }

        internal void AssignPlacement(Vector3 newLocalPosition)
        {
            localPosition = new SerializableVector3(newLocalPosition);
            placementMode = TaskPlacementMode.MarkerLocal;
        }

        internal void ClearPlacement()
        {
            localPosition = new SerializableVector3(Vector3.zero);
            placementMode = TaskPlacementMode.Unplaced;
        }

        internal void MigrateFromSchemaVersion1()
        {
            placementMode = TaskPlacementMode.MarkerLocal;
            dueAtUnixTime = 0;
        }

        internal void NormalizeAfterLoad()
        {
            taskId ??= string.Empty;
            text ??= string.Empty;
            dueAtUnixTime = Math.Max(0, dueAtUnixTime);

            if (!Enum.IsDefined(typeof(TaskPlacementMode), placementMode))
            {
                placementMode = TaskPlacementMode.Unplaced;
            }

            if (!isCompleted)
            {
                completedAtUnixTime = 0;
            }
        }
    }
}
