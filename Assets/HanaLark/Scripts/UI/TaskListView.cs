using System.Collections.Generic;
using HanaLark.AR;
using HanaLark.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class TaskListView : MonoBehaviour
    {
        [SerializeField] private MultiSpaceController multiSpaceController;
        [SerializeField] private Transform contentRoot;
        [SerializeField] private TaskListItemView itemPrefab;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private List<ImageTargetContext> imageTargets = new();
        [SerializeField] private bool findTargetsAutomatically = true;

        private readonly List<TaskListItemView> items = new();
        private ImageTargetContext activeTarget;

        private void Awake()
        {
            if (multiSpaceController == null)
                multiSpaceController = FindFirstObjectByType<MultiSpaceController>();
            if (findTargetsAutomatically)
                imageTargets = new List<ImageTargetContext>(
                    FindObjectsByType<ImageTargetContext>(FindObjectsSortMode.None));

            ConfigureContentLayout();
        }

        private void ConfigureContentLayout()
        {
            if (contentRoot == null) return;

            if (contentRoot is RectTransform contentRect)
            {
                contentRect.anchorMin = new Vector2(0f, 1f);
                contentRect.anchorMax = new Vector2(1f, 1f);
                contentRect.pivot = new Vector2(0.5f, 1f);
                contentRect.anchoredPosition = Vector2.zero;
                contentRect.sizeDelta = new Vector2(0f, contentRect.sizeDelta.y);
            }

            VerticalLayoutGroup layout = contentRoot.GetComponent<VerticalLayoutGroup>();
            if (layout == null) layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 12f;

            ContentSizeFitter fitter = contentRoot.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private void OnEnable()
        {
            if (multiSpaceController != null) multiSpaceController.TasksChanged += Refresh;
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized += HandleRecognized;
                context.Lost += HandleLost;
                if (context.IsRecognized) activeTarget = context;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (multiSpaceController != null) multiSpaceController.TasksChanged -= Refresh;
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleRecognized;
                context.Lost -= HandleLost;
            }
        }

        private void HandleRecognized(ImageTargetContext context)
        {
            activeTarget = context;
            Refresh();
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
            Refresh();
        }

        private void Refresh()
        {
            ClearItems();
            if (activeTarget == null || multiSpaceController == null)
            {
                SetEmptyState("Scan an image target to view tasks");
                return;
            }

            int visibleTaskCount = 0;
            foreach (TaskData task in multiSpaceController.GetTasks(activeTarget))
            {
                if (task == null || task.IsCompleted) continue;
                if (contentRoot == null || itemPrefab == null) break;
                TaskListItemView item = Instantiate(itemPrefab, contentRoot, false);
                item.Bind(task.TaskId, task.Text, CompleteTask);
                items.Add(item);
                visibleTaskCount++;
            }
            SetEmptyState(visibleTaskCount == 0 ? "No active tasks" : string.Empty);
        }

        private void CompleteTask(string taskId) => multiSpaceController.TryCompleteTask(taskId);

        private void ClearItems()
        {
            foreach (TaskListItemView item in items)
                if (item != null) Destroy(item.gameObject);
            items.Clear();
        }

        private void SetEmptyState(string message)
        {
            if (emptyStateText == null) return;
            emptyStateText.text = message;
            emptyStateText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }
    }
}
