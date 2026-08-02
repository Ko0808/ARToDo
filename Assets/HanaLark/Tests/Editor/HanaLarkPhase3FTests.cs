using System;
using System.Collections.Generic;
using HanaLark.Data;
using HanaLark.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace HanaLark.Tests.Editor
{
    public sealed class HanaLarkPhase3FTests
    {
        [Test]
        public void OpenFilterCombinesTasksFromEveryLocation()
        {
            SpaceData desk = new("desk", "Desk");
            SpaceData entrance = new("entrance", "Entrance");
            TaskRepository repository = BuildRepository(desk, entrance);
            desk = repository.FindSpaceByTargetName("desk");
            entrance = repository.FindSpaceByTargetName("entrance");
            Add(repository, desk, "Desk task", 0);
            Add(repository, entrance, "Entrance task", 0);

            List<GlobalTaskListItemData> result = GlobalTaskQuery.Build(
                new[] { desk, entrance }, GlobalTaskFilter.Open, DateTimeOffset.Now);

            Assert.That(result.Count, Is.EqualTo(2));
            Assert.That(result.Exists(x => x.LocationName == "Desk"), Is.True);
            Assert.That(result.Exists(x => x.LocationName == "Entrance"), Is.True);
        }

        [Test]
        public void DueTasksSortBeforeTasksWithoutDueDate()
        {
            SpaceData space = new("desk", "Desk");
            TaskRepository repository = BuildRepository(space);
            space = repository.FindSpaceByTargetName("desk");
            Add(repository, space, "No date", 0);
            long tomorrow = DateTimeOffset.Now.AddDays(1).ToUnixTimeSeconds();
            Add(repository, space, "Tomorrow", tomorrow);

            List<GlobalTaskListItemData> result = GlobalTaskQuery.Build(
                new[] { space }, GlobalTaskFilter.Open, DateTimeOffset.Now);

            Assert.That(result[0].Task.Text, Is.EqualTo("Tomorrow"));
        }

        [Test]
        public void CompletedFilterExcludesOpenTasks()
        {
            SpaceData space = new("desk", "Desk");
            TaskRepository repository = BuildRepository(space);
            space = repository.FindSpaceByTargetName("desk");
            TaskData open = Add(repository, space, "Open", 0);
            TaskData done = Add(repository, space, "Done", 0);
            repository.CompleteTask(done.TaskId);

            List<GlobalTaskListItemData> result = GlobalTaskQuery.Build(
                new[] { space }, GlobalTaskFilter.Completed, DateTimeOffset.Now);

            Assert.That(result.Count, Is.EqualTo(1));
            Assert.That(result[0].Task.Text, Is.EqualTo("Done"));
            Assert.That(result[0].Task, Is.Not.SameAs(open));
        }

        private static TaskRepository BuildRepository(params SpaceData[] spaces)
        {
            HanaLarkSaveData save = HanaLarkSaveData.CreateEmpty();
            TaskRepository repository = new(save);
            foreach (SpaceData source in spaces)
                repository.GetOrCreateSpace(source.TargetName, source.DisplayName);
            return repository;
        }

        private static TaskData Add(
            TaskRepository repository,
            SpaceData source,
            string text,
            long due)
        {
            SpaceData stored = repository.FindSpaceByTargetName(source.TargetName);
            return repository.AddTask(
                stored.SpaceId, text, due, TaskPlacementMode.Unplaced, Vector3.zero);
        }
    }
}
