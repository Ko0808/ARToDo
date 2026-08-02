using System;
using System.Collections.Generic;
using HanaLark.Data;
using UnityEngine;

namespace HanaLark.Persistence
{
    public sealed class TaskRepository
    {
        private readonly HanaLarkSaveData saveData;

        public HanaLarkSaveData SaveData => saveData;

        public TaskRepository(HanaLarkSaveData saveData)
        {
            this.saveData = saveData ?? throw new ArgumentNullException(nameof(saveData));
        }

        public SpaceData FindSpaceByTargetName(string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
            {
                return null;
            }

            return saveData.MutableSpaces.Find(
                space => space != null &&
                         string.Equals(space.TargetName, targetName, StringComparison.Ordinal));
        }

        public SpaceData FindSpaceById(string spaceId)
        {
            if (string.IsNullOrWhiteSpace(spaceId))
            {
                return null;
            }

            return saveData.MutableSpaces.Find(
                space => space != null && space.SpaceId == spaceId);
        }

        public IReadOnlyList<SpaceData> GetAllSpaces()
        {
            return saveData.Spaces;
        }

        public IReadOnlyList<TaskData> GetAllTasks(bool includeCompleted = false)
        {
            List<TaskData> result = new();
            foreach (SpaceData space in saveData.MutableSpaces)
            {
                if (space == null)
                {
                    continue;
                }

                foreach (TaskData task in space.MutableTasks)
                {
                    if (task == null || (!includeCompleted && task.IsCompleted))
                    {
                        continue;
                    }

                    result.Add(task);
                }
            }

            return result;
        }

        public SpaceData GetOrCreateSpace(string targetName, string displayName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
            {
                throw new ArgumentException("Target name is required.", nameof(targetName));
            }

            SpaceData existingSpace = FindSpaceByTargetName(targetName);
            if (existingSpace != null)
            {
                return existingSpace;
            }

            SpaceData newSpace = new(targetName, displayName);
            saveData.MutableSpaces.Add(newSpace);
            return newSpace;
        }

        public TaskData AddTask(string spaceId, string text, Vector3 localPosition)
        {
            return AddTask(
                spaceId,
                text,
                0,
                TaskPlacementMode.MarkerLocal,
                localPosition);
        }

        public TaskData AddTask(
            string spaceId,
            string text,
            long dueAtUnixTime,
            TaskPlacementMode placementMode,
            Vector3 localPosition)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Task text is required.", nameof(text));
            }
            if (dueAtUnixTime < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dueAtUnixTime),
                    "Due time must be zero or a Unix timestamp.");
            }
            if (!Enum.IsDefined(typeof(TaskPlacementMode), placementMode))
            {
                throw new ArgumentOutOfRangeException(nameof(placementMode));
            }

            SpaceData space = FindSpaceById(spaceId)
                ?? throw new InvalidOperationException($"Space was not found: {spaceId}");

            TaskData task = new(
                text.Trim(),
                dueAtUnixTime,
                placementMode,
                placementMode == TaskPlacementMode.Unplaced ? Vector3.zero : localPosition);
            space.MutableTasks.Add(task);
            return task;
        }

        public bool UpdateTask(
            string taskId,
            string text,
            string destinationSpaceId,
            long dueAtUnixTime)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException("Task text is required.", nameof(text));
            }
            if (dueAtUnixTime < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(dueAtUnixTime));
            }

            SpaceData destination = FindSpaceById(destinationSpaceId)
                ?? throw new InvalidOperationException($"Space was not found: {destinationSpaceId}");
            if (!TryFindTaskAndSpace(taskId, out TaskData task, out SpaceData source))
            {
                return false;
            }

            task.UpdateDetails(text.Trim(), dueAtUnixTime);
            if (source != destination)
            {
                source.MutableTasks.Remove(task);
                destination.MutableTasks.Add(task);
                task.ClearPlacement();
            }

            return true;
        }

        public bool AssignPlacement(string taskId, Vector3 localPosition)
        {
            TaskData task = FindTaskById(taskId);
            if (task == null)
            {
                return false;
            }

            task.AssignPlacement(localPosition);
            return true;
        }

        public bool ClearPlacement(string taskId)
        {
            TaskData task = FindTaskById(taskId);
            if (task == null)
            {
                return false;
            }

            task.ClearPlacement();
            return true;
        }

        public bool DeleteTask(string taskId)
        {
            return TryFindTaskAndSpace(taskId, out TaskData task, out SpaceData space) &&
                   space.MutableTasks.Remove(task);
        }

        public bool CompleteTask(string taskId)
        {
            TaskData task = FindTaskById(taskId);
            if (task == null || task.IsCompleted)
            {
                return false;
            }

            task.Complete(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return true;
        }

        public bool ReopenTask(string taskId)
        {
            TaskData task = FindTaskById(taskId);
            if (task == null || !task.IsCompleted)
            {
                return false;
            }

            task.Reopen();
            return true;
        }

        public bool BindTarget(string spaceId, string targetName)
        {
            if (string.IsNullOrWhiteSpace(targetName))
            {
                throw new ArgumentException("Target name is required.", nameof(targetName));
            }

            SpaceData space = FindSpaceById(spaceId);
            if (space == null)
            {
                return false;
            }

            SpaceData existing = FindSpaceByTargetName(targetName);
            if (existing != null && existing != space)
            {
                throw new InvalidOperationException(
                    $"Target '{targetName}' is already bound to another space.");
            }

            space.BindTarget(targetName.Trim());
            return true;
        }

        public TaskData FindTaskById(string taskId)
        {
            if (string.IsNullOrWhiteSpace(taskId))
            {
                return null;
            }

            foreach (SpaceData space in saveData.MutableSpaces)
            {
                TaskData task = space?.MutableTasks.Find(
                    candidate => candidate != null && candidate.TaskId == taskId);
                if (task != null)
                {
                    return task;
                }
            }

            return null;
        }

        public SpaceData FindSpaceContainingTask(string taskId)
        {
            return TryFindTaskAndSpace(taskId, out _, out SpaceData space)
                ? space
                : null;
        }

        private bool TryFindTaskAndSpace(
            string taskId,
            out TaskData foundTask,
            out SpaceData foundSpace)
        {
            foundTask = null;
            foundSpace = null;
            if (string.IsNullOrWhiteSpace(taskId))
            {
                return false;
            }

            foreach (SpaceData space in saveData.MutableSpaces)
            {
                if (space == null)
                {
                    continue;
                }

                TaskData task = space.MutableTasks.Find(
                    candidate => candidate != null && candidate.TaskId == taskId);
                if (task == null)
                {
                    continue;
                }

                foundTask = task;
                foundSpace = space;
                return true;
            }

            return false;
        }
    }
}
