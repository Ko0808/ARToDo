using System;
using System.Collections;
using HanaLark.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    /// <summary>
    /// Displays one task and reports user actions to a controller.
    /// Persistence and task collection management do not belong in this view.
    /// </summary>
    public class TaskPinView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] protected TextMeshProUGUI taskText;
        [SerializeField] protected Image backgroundImage;
        [SerializeField] private Button completeButton;

        [Header("Completion Visual")]
        [SerializeField] private Color completedTextColor = Color.gray;
        [SerializeField] private Color completedBackgroundColor =
            new Color(0.2f, 0.8f, 0.2f, 0.5f);
        [SerializeField, Min(0f)] private float hideDelaySeconds = 1f;

        private string taskId;
        private string plainText = string.Empty;
        private bool isCompleted;
        private Color defaultTextColor = Color.white;
        private Color defaultBackgroundColor = Color.white;
        private Coroutine completionRoutine;
        private Action<string> completionRequested;

        public string TaskId => taskId;
        public bool IsCompleted => isCompleted;

        protected virtual void Awake()
        {
            if (completeButton == null)
            {
                completeButton = GetComponentInChildren<Button>(true);
            }

            if (completeButton != null)
            {
                completeButton.onClick.AddListener(OnCompleteTask);
            }

            if (taskText != null)
            {
                defaultTextColor = taskText.color;
                plainText = taskText.text;
            }

            if (backgroundImage != null)
            {
                defaultBackgroundColor = backgroundImage.color;
            }
        }

        protected virtual void OnDestroy()
        {
            if (completeButton != null)
            {
                completeButton.onClick.RemoveListener(OnCompleteTask);
            }
        }

        public void Bind(TaskPinDisplayData data, Action<string> onCompletionRequested)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            ValidateReferences();
            StopCompletionRoutine();

            taskId = data.TaskId;
            plainText = data.Text ?? string.Empty;
            completionRequested = onCompletionRequested;
            gameObject.SetActive(true);

            ApplyState(data.IsCompleted, hideCompletedImmediately: true);
        }

        public void OnCompleteTask()
        {
            if (isCompleted)
            {
                return;
            }

            isCompleted = true;
            completionRequested?.Invoke(taskId);
            ApplyCompletedVisual();

            StopCompletionRoutine();
            completionRoutine = StartCoroutine(HideAfterDelay());
        }

        public void SetCompleted(bool completed, bool hideCompletedImmediately = false)
        {
            StopCompletionRoutine();
            ApplyState(completed, hideCompletedImmediately);
        }

        private void ApplyState(bool completed, bool hideCompletedImmediately)
        {
            isCompleted = completed;

            if (completed)
            {
                ApplyCompletedVisual();
                gameObject.SetActive(!hideCompletedImmediately);
                return;
            }

            taskText.text = plainText;
            taskText.color = defaultTextColor;
            backgroundImage.color = defaultBackgroundColor;
            completeButton.interactable = true;
        }

        private void ApplyCompletedVisual()
        {
            taskText.text = $"<s>{plainText}</s>";
            taskText.color = completedTextColor;
            backgroundImage.color = completedBackgroundColor;
            completeButton.interactable = false;
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(hideDelaySeconds);
            completionRoutine = null;
            gameObject.SetActive(false);
        }

        private void StopCompletionRoutine()
        {
            if (completionRoutine == null)
            {
                return;
            }

            StopCoroutine(completionRoutine);
            completionRoutine = null;
        }

        private void ValidateReferences()
        {
            if (taskText == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(TaskPinView)} on '{name}' requires a task text reference.");
            }

            if (backgroundImage == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(TaskPinView)} on '{name}' requires a background image reference.");
            }

            if (completeButton == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(TaskPinView)} on '{name}' requires a complete button reference.");
            }
        }
    }
}
