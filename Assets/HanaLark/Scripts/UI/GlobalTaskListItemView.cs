using System;
using HanaLark.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class GlobalTaskListItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text locationText;
        [SerializeField] private TMP_Text dueText;
        [SerializeField] private Button completionButton;
        [SerializeField] private TMP_Text completionButtonText;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button placementButton;
        [SerializeField] private TMP_Text placementButtonText;
        [SerializeField] private Button editButton;

        private GlobalTaskListItemData data;
        private Action<string, bool> completionRequested;
        private Action<string> deletionRequested;
        private Action<string, string> placementRequested;
        private Action<string> editRequested;

        public void Bind(
            GlobalTaskListItemData item,
            Action<string, bool> onCompletionRequested,
            Action<string> onDeletionRequested,
            Action<string, string> onPlacementRequested,
            Action<string> onEditRequested)
        {
            ConfigureMobileLayout();
            data = item;
            completionRequested = onCompletionRequested;
            deletionRequested = onDeletionRequested;
            placementRequested = onPlacementRequested;
            editRequested = onEditRequested;

            titleText.text = item.Task.Text;
            locationText.text = item.Task.PlacementMode == TaskPlacementMode.MarkerLocal
                ? $"{item.LocationName} - AR placed"
                : $"{item.LocationName} - Not placed";
            dueText.text = BuildDueLabel(item);
            ApplyTheme(item);
            if (completionButtonText != null)
                completionButtonText.text = item.Task.IsCompleted ? "Reopen" : "Done";

            completionButton.onClick.RemoveListener(HandleCompletion);
            completionButton.onClick.AddListener(HandleCompletion);
            deleteButton.onClick.RemoveListener(HandleDelete);
            deleteButton.onClick.AddListener(HandleDelete);
            if (placementButton != null)
            {
                bool canPlace = !item.Task.IsCompleted;
                placementButton.gameObject.SetActive(canPlace);
                placementButton.onClick.RemoveListener(HandlePlacement);
                placementButton.onClick.AddListener(HandlePlacement);
                if (placementButtonText != null)
                    placementButtonText.text =
                        item.Task.PlacementMode == TaskPlacementMode.MarkerLocal
                            ? "Re-place"
                            : "Place in AR";
            }
            if (editButton != null)
            {
                editButton.gameObject.SetActive(!item.Task.IsCompleted);
                editButton.onClick.RemoveListener(HandleEdit);
                editButton.onClick.AddListener(HandleEdit);
            }
        }

        private static string BuildDueLabel(GlobalTaskListItemData item)
        {
            if (!item.Task.HasDueDate) return "No due date";
            string due = TaskDueDateUtility.Format(item.Task.DueAtUnixTime, true);
            return item.DueStatus == TaskDueStatus.Overdue ? $"Overdue - {due}" : due;
        }

        private void HandleCompletion()
        {
            if (data != null)
                completionRequested?.Invoke(data.Task.TaskId, !data.Task.IsCompleted);
        }

        private void HandleDelete()
        {
            if (data != null) deletionRequested?.Invoke(data.Task.TaskId);
        }

        private void HandlePlacement()
        {
            if (data != null)
                placementRequested?.Invoke(data.Task.TaskId, data.SpaceId);
        }

        private void HandleEdit()
        {
            if (data != null) editRequested?.Invoke(data.Task.TaskId);
        }

        private void ConfigureMobileLayout()
        {
            ConfigureTextRect(titleText, 16f, 50f);
            ConfigureTextRect(locationText, 72f, 36f);
            ConfigureTextRect(dueText, 112f, 34f);

            ConfigureRightButton(editButton, 14f, 46f);
            ConfigureRightButton(completionButton, 68f, 46f);
            ConfigureRightButton(deleteButton, 122f, 46f);
            ConfigureRightButton(placementButton, 176f, 48f);

            LayoutElement layout = GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = 240f;
                layout.preferredHeight = 240f;
            }
        }

        private static void ConfigureTextRect(TMP_Text text, float top, float height)
        {
            if (text == null) return;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(18f, -top - height);
            rect.offsetMax = new Vector2(-184f, -top);
        }

        private static void ConfigureRightButton(Button button, float top, float height)
        {
            if (button == null) return;
            RectTransform rect = button.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -top);
            rect.sizeDelta = new Vector2(156f, height);
        }

        private void ApplyTheme(GlobalTaskListItemData item)
        {
            Image card = GetComponent<Image>();
            if (card != null) card.color = HanaLarkTheme.Surface;
            titleText.color = item.Task.IsCompleted
                ? HanaLarkTheme.MutedText
                : HanaLarkTheme.PrimaryText;
            titleText.fontSize = 28f;
            titleText.fontStyle = FontStyles.Bold;
            locationText.color = HanaLarkTheme.Accent;
            locationText.fontSize = 20f;
            dueText.color = item.DueStatus == TaskDueStatus.Overdue
                ? HanaLarkTheme.Danger
                : item.DueStatus == TaskDueStatus.Today
                    ? HanaLarkTheme.Warning
                    : HanaLarkTheme.SecondaryText;
            dueText.fontSize = 19f;

            HanaLarkTheme.StyleButton(
                editButton,
                HanaLarkTheme.SurfaceRaised,
                HanaLarkTheme.PrimaryText,
                19f);
            HanaLarkTheme.StyleButton(
                completionButton,
                item.Task.IsCompleted
                    ? HanaLarkTheme.SurfaceRaised
                    : HanaLarkTheme.AccentDark,
                item.Task.IsCompleted
                    ? HanaLarkTheme.SecondaryText
                    : HanaLarkTheme.Accent,
                21f);
            HanaLarkTheme.StyleButton(
                deleteButton,
                HanaLarkTheme.SurfaceRaised,
                HanaLarkTheme.Danger,
                20f);
            HanaLarkTheme.StyleButton(
                placementButton,
                HanaLarkTheme.Accent,
                HanaLarkTheme.Background,
                20f);
        }
    }
}
