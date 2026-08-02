#if UNITY_EDITOR
using System;
using HanaLark.Data;
using HanaLark.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace HanaLark.Tests.Editor
{
    public sealed class HanaLarkPhase3ETests
    {
        [Test]
        public void ConfiguredLocationsAreAvailableWithoutRecognition()
        {
            HanaLarkSaveData data = HanaLarkSaveData.CreateEmpty();
            TaskRepository repository = new(data);
            repository.GetOrCreateSpace("desk_target", "Desk");
            repository.GetOrCreateSpace("entrance_target", "Entrance");

            var spaces = repository.GetAllSpaces();

            Assert.That(spaces, Has.Count.EqualTo(2));
            Assert.That(spaces[0].DisplayName, Is.EqualTo("Desk"));
            Assert.That(spaces[1].DisplayName, Is.EqualTo("Entrance"));
        }

        [Test]
        public void SelectedLocationReceivesUnplacedTaskWithoutArCoordinates()
        {
            HanaLarkSaveData data = HanaLarkSaveData.CreateEmpty();
            TaskRepository repository = new(data);
            SpaceData desk = repository.GetOrCreateSpace("desk_target", "Desk");
            SpaceData entrance = repository.GetOrCreateSpace("entrance_target", "Entrance");
            const long dueAt = 1_900_000_000;

            TaskData task = repository.AddTask(
                entrance.SpaceId,
                "Take keys",
                dueAt,
                TaskPlacementMode.Unplaced,
                new Vector3(99f, 99f, 99f));

            Assert.That(desk.Tasks, Is.Empty);
            Assert.That(entrance.Tasks, Has.Count.EqualTo(1));
            Assert.That(entrance.Tasks[0], Is.SameAs(task));
            Assert.That(task.PlacementMode, Is.EqualTo(TaskPlacementMode.Unplaced));
            Assert.That(task.LocalPosition, Is.EqualTo(Vector3.zero));
            Assert.That(task.DueAtUnixTime, Is.EqualTo(dueAt));
        }

        [Test]
        public void LocalDueDateAndTimeConvertsToExpectedUnixTime()
        {
            DateTime localDateTime = new(2030, 5, 10, 18, 30, 0);
            long unixTime = TaskDueDateUtility.LocalDateTimeToUnixTimeSeconds(
                localDateTime,
                TimeZoneInfo.Utc);

            Assert.That(
                unixTime,
                Is.EqualTo(new DateTimeOffset(2030, 5, 10, 18, 30, 0, TimeSpan.Zero)
                    .ToUnixTimeSeconds()));
            Assert.That(
                TaskDueDateUtility.Format(unixTime, includeTime: true, TimeZoneInfo.Utc),
                Is.EqualTo("May 10, 2030 18:30"));
        }
    }
}
#endif
