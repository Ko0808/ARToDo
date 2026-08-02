using System.Collections.Generic;
using HanaLark.Data;
using HanaLark.Persistence;
using HanaLark.UI;
using UnityEngine;

namespace HanaLark.AR
{
    /// <summary>
    /// Loads one target's tasks, creates their views, and persists completion.
    /// Phase 2C will provide targetName dynamically for multiple Image Targets.
    /// </summary>
    [RequireComponent(typeof(TaskPinFactory), typeof(SaveManager))]
    public sealed class Phase2BPersistenceController : MonoBehaviour
    {
        [Header("Current Phase 2B Target")]
        [SerializeField] private string targetName = "artodo_target";
        [SerializeField] private string defaultSpaceName = "検証場所";
        [SerializeField] private bool createSeedTasksWhenEmpty = true;

        private TaskPinFactory taskPinFactory;
        private SaveManager saveManager;
        private TaskRepository repository;
        private readonly List<TaskPinView> spawnedViews = new();

        private void Awake()
        {
            taskPinFactory = GetComponent<TaskPinFactory>();
            saveManager = GetComponent<SaveManager>();
        }

        private void Start()
        {
            HanaLarkSaveData saveData = saveManager.Load();
            repository = new TaskRepository(saveData);

            SpaceData space = repository.GetOrCreateSpace(targetName, defaultSpaceName);
            if (createSeedTasksWhenEmpty && space.Tasks.Count == 0)
            {
                repository.AddTask(
                    space.SpaceId,
                    "書類を持っていく",
                    new Vector3(-0.04f, 0f, 0.009f));
                repository.AddTask(
                    space.SpaceId,
                    "充電する",
                    new Vector3(0.04f, 0f, 0.009f));
                saveManager.Save(repository.SaveData);
            }

            SpawnTasks(space);
        }

        private void SpawnTasks(SpaceData space)
        {
            ClearSpawnedViews();

            foreach (TaskData task in space.Tasks)
            {
                if (task == null)
                {
                    continue;
                }

                TaskPinView view = taskPinFactory.Create(
                    task.ToDisplayData(),
                    HandleTaskCompleted);
                spawnedViews.Add(view);
            }
        }

        private void HandleTaskCompleted(string taskId)
        {
            if (!repository.CompleteTask(taskId))
            {
                return;
            }

            saveManager.Save(repository.SaveData);
            Debug.Log($"Task completed and saved: {taskId}", this);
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
