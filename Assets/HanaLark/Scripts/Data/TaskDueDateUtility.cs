using System;
using System.Globalization;

namespace HanaLark.Data
{
    public enum TaskDueStatus
    {
        None,
        Upcoming,
        Today,
        Overdue,
        Completed
    }

    public static class TaskDueDateUtility
    {
        public static long LocalDateTimeToUnixTimeSeconds(
            DateTime localDateTime,
            TimeZoneInfo timeZone = null)
        {
            TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Local;
            DateTime unspecified = DateTime.SpecifyKind(
                localDateTime,
                DateTimeKind.Unspecified);
            if (zone.IsInvalidTime(unspecified))
            {
                throw new ArgumentException(
                    "The selected local time does not exist in the current time zone.",
                    nameof(localDateTime));
            }

            TimeSpan offset = zone.GetUtcOffset(unspecified);
            return new DateTimeOffset(unspecified, offset).ToUnixTimeSeconds();
        }

        public static long EndOfLocalDayToUnixTimeSeconds(
            DateTime localDate,
            TimeZoneInfo timeZone = null)
        {
            TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Local;
            DateTime endOfDay = DateTime.SpecifyKind(
                localDate.Date.AddDays(1).AddTicks(-1),
                DateTimeKind.Unspecified);
            TimeSpan offset = zone.GetUtcOffset(endOfDay);
            return new DateTimeOffset(endOfDay, offset).ToUnixTimeSeconds();
        }

        public static DateTimeOffset ToLocalTime(
            long unixTimeSeconds,
            TimeZoneInfo timeZone = null)
        {
            if (unixTimeSeconds <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(unixTimeSeconds));
            }

            return TimeZoneInfo.ConvertTime(
                DateTimeOffset.FromUnixTimeSeconds(unixTimeSeconds),
                timeZone ?? TimeZoneInfo.Local);
        }

        public static TaskDueStatus GetStatus(
            TaskData task,
            DateTimeOffset now,
            TimeZoneInfo timeZone = null)
        {
            if (task == null)
            {
                throw new ArgumentNullException(nameof(task));
            }
            if (task.IsCompleted)
            {
                return TaskDueStatus.Completed;
            }
            if (!task.HasDueDate)
            {
                return TaskDueStatus.None;
            }
            if (task.DueAtUnixTime < now.ToUnixTimeSeconds())
            {
                return TaskDueStatus.Overdue;
            }

            TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Local;
            DateTimeOffset localDue = ToLocalTime(task.DueAtUnixTime, zone);
            DateTimeOffset localNow = TimeZoneInfo.ConvertTime(now, zone);
            return localDue.Date == localNow.Date
                ? TaskDueStatus.Today
                : TaskDueStatus.Upcoming;
        }

        public static string Format(
            long unixTimeSeconds,
            bool includeTime,
            TimeZoneInfo timeZone = null)
        {
            if (unixTimeSeconds <= 0)
            {
                return "No due date";
            }

            DateTimeOffset localDue = ToLocalTime(unixTimeSeconds, timeZone);
            string format = includeTime ? "MMM d, yyyy HH:mm" : "MMM d, yyyy";
            return localDue.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
