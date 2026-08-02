using System;
using System.Collections.Generic;
using UnityEngine;

namespace HanaLark.Data
{
    [Serializable]
    public sealed class SpaceData
    {
        [SerializeField] private string spaceId;
        [SerializeField] private string targetName;
        [SerializeField] private string displayName;
        [SerializeField] private long createdAtUnixTime;
        [SerializeField] private List<TaskData> tasks = new();

        public string SpaceId => spaceId;
        public string TargetName => targetName;
        public string DisplayName => displayName;
        public long CreatedAtUnixTime => createdAtUnixTime;
        public IReadOnlyList<TaskData> Tasks => tasks;

        public SpaceData(string targetName, string displayName)
        {
            spaceId = Guid.NewGuid().ToString("N");
            this.targetName = targetName;
            this.displayName = displayName;
            createdAtUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            tasks = new List<TaskData>();
        }

        internal List<TaskData> MutableTasks
        {
            get
            {
                tasks ??= new List<TaskData>();
                return tasks;
            }
        }

        internal void EnsureValidCollections()
        {
            tasks ??= new List<TaskData>();
            foreach (TaskData task in tasks)
            {
                task?.NormalizeAfterLoad();
            }
        }

        internal void BindTarget(string newTargetName)
        {
            targetName = newTargetName ?? string.Empty;
        }
    }
}
