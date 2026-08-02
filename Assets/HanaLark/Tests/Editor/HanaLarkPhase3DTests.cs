#if UNITY_EDITOR
using System;
using HanaLark.Data;
using HanaLark.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace HanaLark.Tests.Editor
{
    public sealed class HanaLarkPhase3DTests
    {
        [Test]
        public void Version1SaveMigratesWithoutLosingExistingTask()
        {
            const string version1Json =
                "{\"schemaVersion\":1,\"spaces\":[{" +
                "\"spaceId\":\"desk-space\",\"targetName\":\"artodo_target\"," +
                "\"displayName\":\"Desk\",\"createdAtUnixTime\":100," +
                "\"tasks\":[{\"taskId\":\"task-1\",\"text\":\"Charge phone\"," +
                "\"localPosition\":{\"x\":0.1,\"y\":0.2,\"z\":0.3}," +
                "\"isCompleted\":false,\"createdAtUnixTime\":200," +
                "\"completedAtUnixTime\":0}]}]}";

            HanaLarkSaveData data = JsonUtility.FromJson<HanaLarkSaveData>(version1Json);

            bool succeeded = SaveDataMigrator.TryMigrate(
                data,
                out bool wasMigrated,
                out string error);

            Assert.That(succeeded, Is.True, error);
            Assert.That(wasMigrated, Is.True);
            Assert.That(data.SchemaVersion, Is.EqualTo(2));
            Assert.That(data.Spaces, Has.Count.EqualTo(1));
            Assert.That(data.Spaces[0].Tasks, Has.Count.EqualTo(1));

            TaskData task = data.Spaces[0].Tasks[0];
            Assert.That(task.TaskId, Is.EqualTo("task-1"));
            Assert.That(task.Text, Is.EqualTo("Charge phone"));
            Assert.That(task.LocalPosition, Is.EqualTo(new Vector3(0.1f, 0.2f, 0.3f)));
            Assert.That(task.PlacementMode, Is.EqualTo(TaskPlacementMode.MarkerLocal));
            Assert.That(task.DueAtUnixTime, Is.Zero);
        }

        [Test]
        public void Version2TaskRoundTripsDueDateAndPlacementMode()
        {
            HanaLarkSaveData source = HanaLarkSaveData.CreateEmpty();
            TaskRepository repository = new(source);
            SpaceData desk = repository.GetOrCreateSpace("artodo_target", "Desk");
            const long dueAt = 1_800_000_000;

            TaskData created = repository.AddTask(
                desk.SpaceId,
                "Prepare documents",
                dueAt,
                TaskPlacementMode.Unplaced,
                new Vector3(9f, 9f, 9f));

            string json = JsonUtility.ToJson(source);
            HanaLarkSaveData restored = JsonUtility.FromJson<HanaLarkSaveData>(json);
            bool succeeded = SaveDataMigrator.TryMigrate(
                restored,
                out bool wasMigrated,
                out string error);

            Assert.That(succeeded, Is.True, error);
            Assert.That(wasMigrated, Is.False);
            TaskData task = restored.Spaces[0].Tasks[0];
            Assert.That(task.TaskId, Is.EqualTo(created.TaskId));
            Assert.That(task.DueAtUnixTime, Is.EqualTo(dueAt));
            Assert.That(task.PlacementMode, Is.EqualTo(TaskPlacementMode.Unplaced));
            Assert.That(task.LocalPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void MovingTaskToAnotherSpaceClearsArPlacement()
        {
            HanaLarkSaveData data = HanaLarkSaveData.CreateEmpty();
            TaskRepository repository = new(data);
            SpaceData desk = repository.GetOrCreateSpace("desk_target", "Desk");
            SpaceData entrance = repository.GetOrCreateSpace("entrance_target", "Entrance");
            TaskData task = repository.AddTask(
                desk.SpaceId,
                "Take documents",
                new Vector3(0.25f, 0f, 0.01f));

            bool updated = repository.UpdateTask(
                task.TaskId,
                "Take documents and keys",
                entrance.SpaceId,
                1_900_000_000);

            Assert.That(updated, Is.True);
            Assert.That(desk.Tasks, Is.Empty);
            Assert.That(entrance.Tasks, Has.Count.EqualTo(1));
            Assert.That(task.Text, Is.EqualTo("Take documents and keys"));
            Assert.That(task.DueAtUnixTime, Is.EqualTo(1_900_000_000));
            Assert.That(task.PlacementMode, Is.EqualTo(TaskPlacementMode.Unplaced));
            Assert.That(task.LocalPosition, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void DueStatusDistinguishesOverdueTodayAndNoDueDate()
        {
            TimeZoneInfo utc = TimeZoneInfo.Utc;
            DateTimeOffset now = new(2030, 5, 10, 12, 0, 0, TimeSpan.Zero);
            long endOfToday = TaskDueDateUtility.EndOfLocalDayToUnixTimeSeconds(
                new DateTime(2030, 5, 10),
                utc);

            TaskData noDue = new("No deadline", Vector3.zero);
            TaskData today = new(
                "Due today",
                endOfToday,
                TaskPlacementMode.Unplaced,
                Vector3.zero);
            TaskData overdue = new(
                "Overdue",
                now.AddMinutes(-1).ToUnixTimeSeconds(),
                TaskPlacementMode.Unplaced,
                Vector3.zero);

            Assert.That(
                TaskDueDateUtility.GetStatus(noDue, now, utc),
                Is.EqualTo(TaskDueStatus.None));
            Assert.That(
                TaskDueDateUtility.GetStatus(today, now, utc),
                Is.EqualTo(TaskDueStatus.Today));
            Assert.That(
                TaskDueDateUtility.GetStatus(overdue, now, utc),
                Is.EqualTo(TaskDueStatus.Overdue));
        }
    }
}
#endif
