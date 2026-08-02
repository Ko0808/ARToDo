using System;
using System.Collections.Generic;
using HanaLark.Data;
using HanaLark.Persistence;
using HanaLark.UI;
using UnityEngine;

namespace HanaLark.AR
{
    [RequireComponent(typeof(SaveManager))]
    public sealed class MultiSpaceController : MonoBehaviour
    {
        [SerializeField] private List<ImageTargetContext> imageTargets = new();
        [SerializeField] private bool findTargetsAutomatically = true;
        [SerializeField] private bool createSeedTasksWhenEmpty = true;

        private SaveManager saveManager;
        private TaskRepository repository;
        private readonly Dictionary<string, List<TaskPinView>> viewsByTarget = new();

        public event Action TasksChanged;
        public event Action SpacesChanged;
        public event Action RecognitionChanged;
        public bool IsReady => repository != null;

        private void Awake() => saveManager = GetComponent<SaveManager>();

        private void Start()
        {
            repository = new TaskRepository(saveManager.Load());
            if (findTargetsAutomatically)
                imageTargets = new List<ImageTargetContext>(
                    FindObjectsByType<ImageTargetContext>(FindObjectsSortMode.None));

            bool createdSpace = false;
            foreach (ImageTargetContext context in imageTargets)
            {
                createdSpace |= EnsureConfiguredSpace(context);
                Register(context);
            }

            if (createdSpace)
            {
                saveManager.Save(repository.SaveData);
            }

            SpacesChanged?.Invoke();
            TasksChanged?.Invoke();
        }

        private void OnDestroy()
        {
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleTargetRecognized;
                context.Lost -= HandleTargetLost;
            }
        }

        private void Register(ImageTargetContext context)
        {
            if (context == null) return;
            context.Recognized -= HandleTargetRecognized;
            context.Recognized += HandleTargetRecognized;
            context.Lost -= HandleTargetLost;
            context.Lost += HandleTargetLost;
            if (context.IsRecognized) HandleTargetRecognized(context);
        }

        private bool EnsureConfiguredSpace(ImageTargetContext context)
        {
            if (context == null)
            {
                return false;
            }

            string targetName = context.ResolveTargetName();
            if (string.IsNullOrWhiteSpace(targetName) ||
                repository.FindSpaceByTargetName(targetName) != null)
            {
                return false;
            }

            repository.GetOrCreateSpace(targetName, context.DefaultSpaceName);
            return true;
        }

        private void HandleTargetRecognized(ImageTargetContext context)
        {
            string targetName = context.ResolveTargetName();
            if (string.IsNullOrWhiteSpace(targetName))
            {
                Debug.LogError("Vuforia did not provide a target name. Set Target Name explicitly on ImageTargetContext.", context);
                return;
            }

            if (viewsByTarget.ContainsKey(targetName))
            {
                RecognitionChanged?.Invoke();
                TasksChanged?.Invoke();
                return;
            }

            if (context.TaskPinFactory == null)
            {
                Debug.LogError($"TaskPinFactory is not assigned for target '{targetName}'.", context);
                return;
            }

            SpaceData space = repository.GetOrCreateSpace(targetName, context.DefaultSpaceName);
            EnsureSeedTasks(space, context.DefaultSpaceName);
            List<TaskPinView> views = new();

            foreach (TaskData task in space.Tasks)
            {
                if (task == null || task.PlacementMode != TaskPlacementMode.MarkerLocal)
                {
                    continue;
                }
                views.Add(context.TaskPinFactory.Create(task.ToDisplayData(), HandleTaskCompleted));
            }

            viewsByTarget.Add(targetName, views);
            Debug.Log($"Loaded space: {space.DisplayName} ({targetName})", context);
            RecognitionChanged?.Invoke();
            TasksChanged?.Invoke();
        }

        private void HandleTargetLost(ImageTargetContext context)
        {
            // Vuforia controls target visibility. Views stay instantiated for reacquisition.
            RecognitionChanged?.Invoke();
        }

        private void HandleTaskCompleted(string taskId) => TryCompleteTask(taskId);

        public IReadOnlyList<TaskData> GetTasks(ImageTargetContext context)
        {
            if (context == null || repository == null) return Array.Empty<TaskData>();
            SpaceData space = repository.FindSpaceByTargetName(context.ResolveTargetName());
            return space?.Tasks ?? Array.Empty<TaskData>();
        }

        public IReadOnlyList<SpaceData> GetAllSpaces()
        {
            return repository?.GetAllSpaces() ?? Array.Empty<SpaceData>();
        }

        public SpaceData FindSpaceById(string spaceId)
        {
            return repository?.FindSpaceById(spaceId);
        }

        public TaskData FindTaskById(string taskId)
        {
            return repository?.FindTaskById(taskId);
        }

        public SpaceData FindSpaceContainingTask(string taskId)
        {
            return repository?.FindSpaceContainingTask(taskId);
        }

        public string GetRecognizedSpaceId()
        {
            if (repository == null)
            {
                return string.Empty;
            }

            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null || !context.IsRecognized)
                {
                    continue;
                }

                SpaceData space = repository.FindSpaceByTargetName(context.ResolveTargetName());
                if (space != null)
                {
                    return space.SpaceId;
                }
            }

            return string.Empty;
        }

        public bool IsSpaceRecognized(string spaceId)
        {
            SpaceData space = repository?.FindSpaceById(spaceId);
            if (space == null || string.IsNullOrWhiteSpace(space.TargetName))
            {
                return false;
            }

            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null || !context.IsRecognized)
                {
                    continue;
                }

                if (string.Equals(
                        context.ResolveTargetName(),
                        space.TargetName,
                        StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryCompleteTask(string taskId)
        {
            if (repository == null || !repository.CompleteTask(taskId)) return false;
            saveManager.Save(repository.SaveData);
            SetTaskViewCompleted(taskId);
            TasksChanged?.Invoke();
            Debug.Log($"Task completed and saved: {taskId}", this);
            return true;
        }

        public bool TryReopenTask(string taskId)
        {
            if (repository == null || !repository.ReopenTask(taskId)) return false;
            saveManager.Save(repository.SaveData);
            TaskData task = repository.FindTaskById(taskId);
            SpaceData space = repository.FindSpaceContainingTask(taskId);
            if (task != null && space != null)
                InstantiateTaskViewIfRecognized(task, space);
            TasksChanged?.Invoke();
            Debug.Log($"Task reopened and saved: {taskId}", this);
            return true;
        }

        public bool TryUpdateTask(
            string taskId,
            string text,
            string destinationSpaceId,
            long dueAtUnixTime)
        {
            if (repository == null || string.IsNullOrWhiteSpace(text)) return false;
            RemoveTaskView(taskId);
            if (!repository.UpdateTask(
                    taskId,
                    text,
                    destinationSpaceId,
                    dueAtUnixTime))
            {
                return false;
            }

            saveManager.Save(repository.SaveData);
            TaskData task = repository.FindTaskById(taskId);
            SpaceData space = repository.FindSpaceContainingTask(taskId);
            if (task != null && space != null)
                InstantiateTaskViewIfRecognized(task, space);
            TasksChanged?.Invoke();
            Debug.Log($"Task updated and saved: {taskId}", this);
            return true;
        }

        public bool TryClearTaskPlacement(string taskId)
        {
            if (repository == null || repository.FindTaskById(taskId) == null)
                return false;
            RemoveTaskView(taskId);
            if (!repository.ClearPlacement(taskId)) return false;
            saveManager.Save(repository.SaveData);
            TasksChanged?.Invoke();
            Debug.Log($"Task AR placement cleared: {taskId}", this);
            return true;
        }

        public bool TryPrepareTaskForPlacement(string taskId, string spaceId)
        {
            if (repository == null) return false;
            TaskData task = repository.FindTaskById(taskId);
            SpaceData space = repository.FindSpaceContainingTask(taskId);
            if (task == null || space == null || task.IsCompleted ||
                space.SpaceId != spaceId)
            {
                return false;
            }

            if (task.PlacementMode == TaskPlacementMode.MarkerLocal)
                return TryClearTaskPlacement(taskId);
            return true;
        }

        public bool TryDeleteTask(string taskId)
        {
            if (repository == null || !repository.DeleteTask(taskId)) return false;
            saveManager.Save(repository.SaveData);
            RemoveTaskView(taskId);
            TasksChanged?.Invoke();
            Debug.Log($"Task deleted and saved: {taskId}", this);
            return true;
        }

        public bool TryCreateTask(ImageTargetContext context, string text, Vector3 localPosition)
        {
            if (context == null || repository == null)
            {
                return false;
            }

            SpaceData space = repository.FindSpaceByTargetName(context.ResolveTargetName());
            return space != null && TryCreatePlacedTask(
                context,
                space.SpaceId,
                text,
                0,
                localPosition);
        }

        public bool TryCreateUnplacedTask(string spaceId, string text, long dueAtUnixTime)
        {
            if (repository == null || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            SpaceData space = repository.FindSpaceById(spaceId);
            if (space == null)
            {
                return false;
            }

            TaskData task = repository.AddTask(
                space.SpaceId,
                text,
                dueAtUnixTime,
                TaskPlacementMode.Unplaced,
                Vector3.zero);
            saveManager.Save(repository.SaveData);
            TasksChanged?.Invoke();
            Debug.Log($"Unplaced task created and saved: {task.TaskId} ({space.DisplayName})", this);
            return true;
        }

        public bool CanPlaceTask(string taskId, string spaceId)
        {
            if (repository == null) return false;
            SpaceData space = repository.FindSpaceById(spaceId);
            TaskData task = repository.FindTaskById(taskId);
            if (space == null || task == null || task.IsCompleted ||
                task.PlacementMode != TaskPlacementMode.Unplaced)
            {
                return false;
            }

            foreach (TaskData candidate in space.Tasks)
            {
                if (candidate == task) return true;
            }
            return false;
        }

        public bool TryAssignTaskPlacement(
            ImageTargetContext context,
            string spaceId,
            string taskId,
            Vector3 localPosition)
        {
            if (context == null || repository == null || !context.IsRecognized ||
                !CanPlaceTask(taskId, spaceId))
            {
                return false;
            }

            SpaceData space = repository.FindSpaceById(spaceId);
            string targetName = context.ResolveTargetName();
            if (space == null ||
                !string.Equals(space.TargetName, targetName, StringComparison.Ordinal) ||
                context.TaskPinFactory == null ||
                !repository.AssignPlacement(taskId, localPosition))
            {
                return false;
            }

            TaskData task = repository.FindTaskById(taskId);
            saveManager.Save(repository.SaveData);
            if (!viewsByTarget.TryGetValue(targetName, out List<TaskPinView> views))
            {
                views = new List<TaskPinView>();
                viewsByTarget[targetName] = views;
            }
            views.Add(context.TaskPinFactory.Create(
                task.ToDisplayData(), HandleTaskCompleted));
            TasksChanged?.Invoke();
            Debug.Log($"Existing task placed and saved: {taskId}", context);
            return true;
        }

        public bool TryCreatePlacedTask(
            ImageTargetContext context,
            string spaceId,
            string text,
            long dueAtUnixTime,
            Vector3 localPosition)
        {
            if (context == null || repository == null || string.IsNullOrWhiteSpace(text)) return false;

            string targetName = context.ResolveTargetName();
            if (string.IsNullOrWhiteSpace(targetName) || !context.IsRecognized) return false;

            SpaceData space = repository.FindSpaceById(spaceId);
            if (space == null ||
                !string.Equals(space.TargetName, targetName, StringComparison.Ordinal))
            {
                return false;
            }

            TaskData task = repository.AddTask(
                space.SpaceId,
                text,
                dueAtUnixTime,
                TaskPlacementMode.MarkerLocal,
                localPosition);
            saveManager.Save(repository.SaveData);

            if (!viewsByTarget.TryGetValue(targetName, out List<TaskPinView> views))
            {
                views = new List<TaskPinView>();
                viewsByTarget[targetName] = views;
            }

            views.Add(context.TaskPinFactory.Create(task.ToDisplayData(), HandleTaskCompleted));
            TasksChanged?.Invoke();
            Debug.Log($"Task created and saved: {task.TaskId}", context);
            return true;
        }

        private void SetTaskViewCompleted(string taskId)
        {
            foreach (List<TaskPinView> views in viewsByTarget.Values)
            {
                TaskPinView view = views.Find(candidate => candidate != null && candidate.TaskId == taskId);
                if (view == null) continue;
                view.SetCompleted(true, hideCompletedImmediately: true);
                return;
            }
        }

        private void RemoveTaskView(string taskId)
        {
            foreach (List<TaskPinView> views in viewsByTarget.Values)
            {
                int index = views.FindIndex(
                    candidate => candidate != null && candidate.TaskId == taskId);
                if (index < 0) continue;
                TaskPinView view = views[index];
                views.RemoveAt(index);
                if (view != null) Destroy(view.gameObject);
                return;
            }
        }

        private void InstantiateTaskViewIfRecognized(TaskData task, SpaceData space)
        {
            if (task == null || space == null || task.IsCompleted ||
                task.PlacementMode != TaskPlacementMode.MarkerLocal)
            {
                return;
            }

            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null || !context.IsRecognized ||
                    context.TaskPinFactory == null ||
                    !string.Equals(
                        context.ResolveTargetName(),
                        space.TargetName,
                        StringComparison.Ordinal))
                {
                    continue;
                }

                if (!viewsByTarget.TryGetValue(space.TargetName, out List<TaskPinView> views))
                {
                    views = new List<TaskPinView>();
                    viewsByTarget[space.TargetName] = views;
                }
                views.Add(context.TaskPinFactory.Create(
                    task.ToDisplayData(), HandleTaskCompleted));
                return;
            }
        }

        private void EnsureSeedTasks(SpaceData space, string spaceName)
        {
            if (!createSeedTasksWhenEmpty || space.Tasks.Count != 0) return;
            repository.AddTask(space.SpaceId, $"{spaceName} left task", new Vector3(-0.04f, 0f, 0.009f));
            repository.AddTask(space.SpaceId, $"{spaceName} right task", new Vector3(0.04f, 0f, 0.009f));
            saveManager.Save(repository.SaveData);
        }
    }
}
