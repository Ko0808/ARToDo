using System;
using System.Collections.Generic;
using HanaLark.AR;
using HanaLark.Data;
using TMPro;
using UnityEngine;

namespace HanaLark.UI
{
    public sealed class TaskSummaryView : MonoBehaviour
    {
        [SerializeField] private MultiSpaceController controller;
        [SerializeField] private TMP_Text summaryText;
        [SerializeField] private TMP_Text locationsText;

        private void Awake()
        {
            controller ??= FindFirstObjectByType<MultiSpaceController>();
            if (summaryText == null) summaryText = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            if (controller != null) controller.TasksChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (controller != null) controller.TasksChanged -= Refresh;
        }

        public void Refresh()
        {
            if (summaryText == null || controller == null || !controller.IsReady) return;
            int open = 0;
            int today = 0;
            int overdue = 0;
            List<string> locations = new();
            DateTimeOffset now = DateTimeOffset.Now;
            foreach (SpaceData space in controller.GetAllSpaces())
            {
                int locationOpen = 0;
                foreach (TaskData task in space.Tasks)
                {
                    if (task == null || task.IsCompleted) continue;
                    open++;
                    locationOpen++;
                    TaskDueStatus status = TaskDueDateUtility.GetStatus(task, now);
                    if (status == TaskDueStatus.Today) today++;
                    if (status == TaskDueStatus.Overdue) overdue++;
                }
                if (locationOpen > 0)
                    locations.Add($"{space.DisplayName} {locationOpen}");
            }

            summaryText.text = open == 0
                ? "All clear"
                : $"{open} open   {today} today   {overdue} overdue";
            summaryText.color = overdue > 0
                ? HanaLarkTheme.Danger
                : today > 0
                    ? HanaLarkTheme.Warning
                    : HanaLarkTheme.Accent;
            if (locationsText != null)
                locationsText.text = locations.Count == 0
                    ? "No active reminders"
                    : string.Join("   •   ", locations);
        }
    }
}
