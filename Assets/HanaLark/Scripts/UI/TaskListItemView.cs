using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class TaskListItemView : MonoBehaviour
    {
        private const float ItemHeight = 96f;
        private const float ButtonWidth = 180f;

        [SerializeField] private TMP_Text taskText;
        [SerializeField] private Button completeButton;
        private string taskId;
        private Action<string> completionRequested;

        private void Awake()
        {
            if (taskText == null) taskText = GetComponentInChildren<TMP_Text>(true);
            if (completeButton == null) completeButton = GetComponentInChildren<Button>(true);
            ConfigureLayout();
            if (completeButton != null) completeButton.onClick.AddListener(Complete);
        }

        private void ConfigureLayout()
        {
            LayoutElement itemLayout = GetComponent<LayoutElement>();
            if (itemLayout == null) itemLayout = gameObject.AddComponent<LayoutElement>();
            itemLayout.minHeight = ItemHeight;
            itemLayout.preferredHeight = ItemHeight;
            itemLayout.flexibleWidth = 1f;

            HorizontalLayoutGroup row = GetComponent<HorizontalLayoutGroup>();
            if (row != null)
            {
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = true;
            }

            if (taskText != null)
            {
                LayoutElement textLayout = taskText.GetComponent<LayoutElement>();
                if (textLayout == null) textLayout = taskText.gameObject.AddComponent<LayoutElement>();
                textLayout.flexibleWidth = 1f;
            }

            if (completeButton != null)
            {
                LayoutElement buttonLayout = completeButton.GetComponent<LayoutElement>();
                if (buttonLayout == null)
                    buttonLayout = completeButton.gameObject.AddComponent<LayoutElement>();
                buttonLayout.minWidth = ButtonWidth;
                buttonLayout.preferredWidth = ButtonWidth;
                buttonLayout.flexibleWidth = 0f;
            }
        }

        private void OnDestroy()
        {
            if (completeButton != null) completeButton.onClick.RemoveListener(Complete);
        }

        public void Bind(string id, string text, Action<string> onCompletionRequested)
        {
            taskId = id;
            completionRequested = onCompletionRequested;
            if (taskText != null) taskText.text = text ?? string.Empty;
            if (completeButton != null) completeButton.interactable = true;
        }

        private void Complete()
        {
            if (string.IsNullOrWhiteSpace(taskId)) return;
            if (completeButton != null) completeButton.interactable = false;
            completionRequested?.Invoke(taskId);
        }
    }
}
