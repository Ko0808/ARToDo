using System.Collections.Generic;
using HanaLark.AR;
using TMPro;
using UnityEngine;
using HanaLark.Data;
using System;

namespace HanaLark.UI
{
    public sealed class RecognitionStatusView : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private List<ImageTargetContext> imageTargets = new();
        [SerializeField] private bool findTargetsAutomatically = true;
        [SerializeField] private string scanningMessage = "Scan an image target";
        [SerializeField] private string recognizedFormat = "Location: {0}";

        private ImageTargetContext activeTarget;
        private MultiSpaceController multiSpaceController;

        private void Awake()
        {
            if (statusText == null) statusText = GetComponent<TMP_Text>();
            if (findTargetsAutomatically)
                imageTargets = new List<ImageTargetContext>(
                    FindObjectsByType<ImageTargetContext>(FindObjectsSortMode.None));
            multiSpaceController = FindFirstObjectByType<MultiSpaceController>();
        }

        private void OnEnable()
        {
            SubscribeToTargets();
            if (multiSpaceController != null)
                multiSpaceController.TasksChanged += RefreshText;
            RefreshFromCurrentState();
        }

        private void OnDisable()
        {
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleRecognized;
                context.Lost -= HandleLost;
            }
            if (multiSpaceController != null)
                multiSpaceController.TasksChanged -= RefreshText;
        }

        private void SubscribeToTargets()
        {
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleRecognized;
                context.Recognized += HandleRecognized;
                context.Lost -= HandleLost;
                context.Lost += HandleLost;
            }
        }

        private void RefreshFromCurrentState()
        {
            activeTarget = null;
            foreach (ImageTargetContext context in imageTargets)
                if (context != null && context.IsRecognized) activeTarget = context;
            RefreshText();
        }

        private void HandleRecognized(ImageTargetContext context)
        {
            activeTarget = context;
            RefreshText();
        }

        private void HandleLost(ImageTargetContext context)
        {
            if (activeTarget != context) return;
            activeTarget = null;

            foreach (ImageTargetContext candidate in imageTargets)
            {
                if (candidate == null || !candidate.IsRecognized) continue;
                activeTarget = candidate;
                break;
            }

            RefreshText();
        }

        private void RefreshText()
        {
            if (statusText == null) return;
            if (activeTarget == null)
            {
                statusText.text = scanningMessage;
                return;
            }

            string displayName = string.IsNullOrWhiteSpace(activeTarget.DefaultSpaceName)
                ? activeTarget.ResolveTargetName()
                : activeTarget.DefaultSpaceName;
            int open = 0;
            int dueNow = 0;
            if (multiSpaceController != null)
            {
                foreach (TaskData task in multiSpaceController.GetTasks(activeTarget))
                {
                    if (task == null || task.IsCompleted) continue;
                    open++;
                    TaskDueStatus dueStatus =
                        TaskDueDateUtility.GetStatus(task, DateTimeOffset.Now);
                    if (dueStatus == TaskDueStatus.Today ||
                        dueStatus == TaskDueStatus.Overdue)
                    {
                        dueNow++;
                    }
                }
            }

            statusText.text = open == 0
                ? $"{displayName}  •  All clear"
                : dueNow > 0
                    ? $"{displayName}  •  {open} reminders  •  {dueNow} due now"
                    : $"{displayName}  •  {open} reminders";
            statusText.color = dueNow > 0
                ? HanaLarkTheme.Warning
                : HanaLarkTheme.PrimaryText;
        }
    }
}
