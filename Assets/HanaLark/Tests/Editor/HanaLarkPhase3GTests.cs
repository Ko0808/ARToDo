using HanaLark.Data;
using HanaLark.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace HanaLark.Tests.Editor
{
    public sealed class HanaLarkPhase3GTests
    {
        [Test]
        public void AssignPlacementConvertsExistingTaskWithoutDuplicatingIt()
        {
            TaskRepository repository = CreateRepository(out SpaceData space);
            TaskData task = repository.AddTask(
                space.SpaceId,
                "Buy milk",
                0,
                TaskPlacementMode.Unplaced,
                Vector3.zero);
            Vector3 expected = new(.12f, -.03f, .009f);

            bool result = repository.AssignPlacement(task.TaskId, expected);

            Assert.That(result, Is.True);
            Assert.That(space.Tasks.Count, Is.EqualTo(1));
            Assert.That(task.PlacementMode, Is.EqualTo(TaskPlacementMode.MarkerLocal));
            Assert.That(task.LocalPosition, Is.EqualTo(expected));
        }

        [Test]
        public void AssignedPlacementSurvivesJsonRoundTrip()
        {
            TaskRepository repository = CreateRepository(out SpaceData space);
            TaskData task = repository.AddTask(
                space.SpaceId,
                "Keys",
                0,
                TaskPlacementMode.Unplaced,
                Vector3.zero);
            repository.AssignPlacement(task.TaskId, new Vector3(.2f, .1f, .009f));

            string json = JsonUtility.ToJson(repository.SaveData);
            HanaLarkSaveData restored = JsonUtility.FromJson<HanaLarkSaveData>(json);
            TaskRepository restoredRepository = new(restored);
            TaskData restoredTask = restoredRepository.FindTaskById(task.TaskId);

            Assert.That(restoredTask, Is.Not.Null);
            Assert.That(
                restoredTask.PlacementMode,
                Is.EqualTo(TaskPlacementMode.MarkerLocal));
            Assert.That(restoredTask.LocalPosition.x, Is.EqualTo(.2f).Within(.0001f));
        }

        private static TaskRepository CreateRepository(out SpaceData space)
        {
            TaskRepository repository = new(HanaLarkSaveData.CreateEmpty());
            space = repository.GetOrCreateSpace("desk", "Desk");
            return repository;
        }
    }
}
