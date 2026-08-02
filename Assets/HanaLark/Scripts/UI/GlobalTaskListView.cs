using System;
using System.Collections.Generic;
using HanaLark.AR;
using HanaLark.Data;
using TMPro;
using UnityEngine;

namespace HanaLark.UI
{
    public sealed class GlobalTaskListView : MonoBehaviour
    {
        [SerializeField] private MultiSpaceController multiSpaceController;
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private GlobalTaskListItemView itemTemplate;
        [SerializeField] private TMP_Dropdown filterDropdown;
        [SerializeField] private GameObject emptyState;
        [SerializeField] private TaskDeleteConfirmationView deleteConfirmation;

        private readonly List<GlobalTaskListItemView> items = new();
        public event Action<string, string> PlacementRequested;
        public event Action<string> EditRequested;

        private void Awake()
        {
            ConfigurePageLayout();
            if (multiSpaceController == null)
                multiSpaceController = FindFirstObjectByType<MultiSpaceController>();
            ConfigureFilter();
            if (itemTemplate != null) itemTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (multiSpaceController != null)
                multiSpaceController.TasksChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (multiSpaceController != null)
                multiSpaceController.TasksChanged -= Refresh;
        }

        private void ConfigureFilter()
        {
            if (filterDropdown == null) return;
            filterDropdown.ClearOptions();
            filterDropdown.AddOptions(new List<string>
            {
                "Open", "Today", "Upcoming", "No due date", "Completed", "All"
            });
            filterDropdown.SetValueWithoutNotify(0);
            filterDropdown.onValueChanged.RemoveListener(HandleFilterChanged);
            filterDropdown.onValueChanged.AddListener(HandleFilterChanged);
        }

        public void Refresh()
        {
            foreach (GlobalTaskListItemView item in items)
                if (item != null) Destroy(item.gameObject);
            items.Clear();

            if (multiSpaceController == null || !multiSpaceController.IsReady ||
                contentRoot == null || itemTemplate == null)
            {
                if (emptyState != null) emptyState.SetActive(true);
                return;
            }

            GlobalTaskFilter filter = filterDropdown == null
                ? GlobalTaskFilter.Open
                : (GlobalTaskFilter)Mathf.Clamp(filterDropdown.value, 0, 5);
            List<GlobalTaskListItemData> data = GlobalTaskQuery.Build(
                multiSpaceController.GetAllSpaces(),
                filter,
                DateTimeOffset.Now);

            foreach (GlobalTaskListItemData itemData in data)
            {
                GlobalTaskListItemView item = Instantiate(itemTemplate, contentRoot);
                item.gameObject.SetActive(true);
                item.Bind(
                    itemData,
                    HandleCompletion,
                    HandleDeletion,
                    HandlePlacement,
                    HandleEdit);
                items.Add(item);
            }
            if (emptyState != null) emptyState.SetActive(data.Count == 0);
        }

        private void HandleFilterChanged(int _) => Refresh();

        private void HandleCompletion(string taskId, bool complete)
        {
            if (complete)
                multiSpaceController.TryCompleteTask(taskId);
            else
                multiSpaceController.TryReopenTask(taskId);
        }

        private void HandleDeletion(string taskId)
        {
            TaskData task = multiSpaceController.FindTaskById(taskId);
            if (deleteConfirmation == null)
            {
                multiSpaceController.TryDeleteTask(taskId);
                return;
            }
            deleteConfirmation.Show(
                task?.Text ?? "this task",
                () => multiSpaceController.TryDeleteTask(taskId));
        }

        private void HandlePlacement(string taskId, string spaceId)
        {
            PlacementRequested?.Invoke(taskId, spaceId);
        }

        private void HandleEdit(string taskId) => EditRequested?.Invoke(taskId);

        private void ConfigurePageLayout()
        {
            ConfigureTopRect(transform.Find("TasksHeading") as RectTransform, 24f, 24f, 16f, 52f);
            ConfigureTopRect(
                transform.Find("TaskFilterDropdown") as RectTransform,
                24f,
                24f,
                150f,
                58f);

            RectTransform scroll = transform.Find("TaskScrollView") as RectTransform;
            if (scroll != null)
            {
                scroll.anchorMin = Vector2.zero;
                scroll.anchorMax = Vector2.one;
                scroll.pivot = new Vector2(0.5f, 0.5f);
                scroll.offsetMin = new Vector2(18f, 106f);
                scroll.offsetMax = new Vector2(-18f, -220f);
                SetZeroZ(scroll);
            }

            RectTransform addButton = transform.Find("AddTaskButton") as RectTransform;
            if (addButton != null)
            {
                addButton.anchorMin = new Vector2(0f, 0f);
                addButton.anchorMax = new Vector2(1f, 0f);
                addButton.pivot = new Vector2(0.5f, 0f);
                addButton.anchoredPosition = new Vector2(0f, 22f);
                addButton.sizeDelta = new Vector2(-36f, 68f);
                SetZeroZ(addButton);
            }

            RectTransform empty = transform.Find("EmptyState") as RectTransform;
            if (empty != null)
            {
                empty.anchorMin = new Vector2(0f, 0.5f);
                empty.anchorMax = new Vector2(1f, 0.5f);
                empty.pivot = new Vector2(0.5f, 0.5f);
                empty.anchoredPosition = new Vector2(0f, 40f);
                empty.sizeDelta = new Vector2(-48f, 100f);
                SetZeroZ(empty);
            }
        }

        private static void ConfigureTopRect(
            RectTransform rect,
            float left,
            float right,
            float top,
            float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            SetZeroZ(rect);
        }

        private static void SetZeroZ(RectTransform rect)
        {
            Vector3 position = rect.anchoredPosition3D;
            position.z = 0f;
            rect.anchoredPosition3D = position;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
    }
}
