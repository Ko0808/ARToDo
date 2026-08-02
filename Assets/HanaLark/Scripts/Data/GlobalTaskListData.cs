using System;
using System.Collections.Generic;

namespace HanaLark.Data
{
    public enum GlobalTaskFilter
    {
        Open,
        Today,
        Upcoming,
        NoDueDate,
        Completed,
        All
    }

    public sealed class GlobalTaskListItemData
    {
        public TaskData Task { get; }
        public string SpaceId { get; }
        public string LocationName { get; }
        public TaskDueStatus DueStatus { get; }

        public GlobalTaskListItemData(
            TaskData task,
            string spaceId,
            string locationName,
            TaskDueStatus dueStatus)
        {
            Task = task;
            SpaceId = spaceId;
            LocationName = locationName;
            DueStatus = dueStatus;
        }
    }

    public static class GlobalTaskQuery
    {
        public static List<GlobalTaskListItemData> Build(
            IReadOnlyList<SpaceData> spaces,
            GlobalTaskFilter filter,
            DateTimeOffset now)
        {
            List<GlobalTaskListItemData> result = new();
            if (spaces == null) return result;

            foreach (SpaceData space in spaces)
            {
                if (space == null) continue;
                foreach (TaskData task in space.Tasks)
                {
                    if (task == null) continue;
                    TaskDueStatus status = TaskDueDateUtility.GetStatus(task, now);
                    if (!Matches(task, status, filter)) continue;
                    result.Add(new GlobalTaskListItemData(
                        task,
                        space.SpaceId,
                        string.IsNullOrWhiteSpace(space.DisplayName)
                            ? "Unknown location"
                            : space.DisplayName,
                        status));
                }
            }

            result.Sort(Compare);
            return result;
        }

        private static bool Matches(
            TaskData task,
            TaskDueStatus status,
            GlobalTaskFilter filter)
        {
            return filter switch
            {
                GlobalTaskFilter.Open => !task.IsCompleted,
                GlobalTaskFilter.Today => !task.IsCompleted &&
                                          (status == TaskDueStatus.Today ||
                                           status == TaskDueStatus.Overdue),
                GlobalTaskFilter.Upcoming => !task.IsCompleted &&
                                             status == TaskDueStatus.Upcoming,
                GlobalTaskFilter.NoDueDate => !task.IsCompleted &&
                                              status == TaskDueStatus.None,
                GlobalTaskFilter.Completed => task.IsCompleted,
                GlobalTaskFilter.All => true,
                _ => false
            };
        }

        private static int Compare(
            GlobalTaskListItemData left,
            GlobalTaskListItemData right)
        {
            if (left.Task.IsCompleted != right.Task.IsCompleted)
                return left.Task.IsCompleted ? 1 : -1;

            bool leftHasDue = left.Task.HasDueDate;
            bool rightHasDue = right.Task.HasDueDate;
            if (leftHasDue != rightHasDue) return leftHasDue ? -1 : 1;

            if (leftHasDue)
            {
                int dueOrder = left.Task.DueAtUnixTime.CompareTo(
                    right.Task.DueAtUnixTime);
                if (dueOrder != 0) return dueOrder;
            }

            return right.Task.CreatedAtUnixTime.CompareTo(
                left.Task.CreatedAtUnixTime);
        }
    }
}
