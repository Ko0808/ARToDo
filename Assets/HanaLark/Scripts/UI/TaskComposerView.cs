using HanaLark.AR;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class TaskComposerView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField taskInput;
        [SerializeField] private Button placementButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TaskPlacementController placementController;
        [SerializeField, Min(1)] private int maximumCharacters = 80;

        private void Awake()
        {
            if (taskInput == null || placementButton == null ||
                cancelButton == null || placementController == null)
            {
                Debug.LogError("TaskComposerView references are incomplete.", this);
                enabled = false;
                return;
            }

            taskInput.characterLimit = maximumCharacters;
            taskInput.onValueChanged.AddListener(HandleInputChanged);
            placementButton.onClick.AddListener(BeginPlacement);
            cancelButton.onClick.AddListener(CancelPlacement);
            placementController.PlacementCompleted += HandlePlacementCompleted;
            placementController.PlacementCancelled += HandlePlacementCancelled;
            placementController.PlacementFeedback += HandlePlacementFeedback;
            ShowEditingState();
        }

        private void OnDestroy()
        {
            if (taskInput != null) taskInput.onValueChanged.RemoveListener(HandleInputChanged);
            if (placementButton != null) placementButton.onClick.RemoveListener(BeginPlacement);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(CancelPlacement);

            if (placementController != null)
            {
                placementController.PlacementCompleted -= HandlePlacementCompleted;
                placementController.PlacementCancelled -= HandlePlacementCancelled;
                placementController.PlacementFeedback -= HandlePlacementFeedback;
            }
        }

        private void BeginPlacement()
        {
            if (!placementController.BeginPlacement(taskInput.text))
            {
                SetStatus("Enter a task.");
                taskInput.ActivateInputField();
                return;
            }

            taskInput.interactable = false;
            placementButton.interactable = false;
            cancelButton.gameObject.SetActive(true);
            SetStatus("Tap where you want to place the task.");
        }

        private void CancelPlacement()
        {
            placementController.CancelPlacement();
        }

        private void HandlePlacementCompleted()
        {
            taskInput.text = string.Empty;
            ShowEditingState();
            SetStatus("Task placed.");
        }

        private void HandlePlacementCancelled()
        {
            ShowEditingState();
            SetStatus(string.Empty);
        }

        private void HandleInputChanged(string value)
        {
            UpdatePlacementButton();
            if (!string.IsNullOrWhiteSpace(value)) SetStatus(string.Empty);
        }

        private void HandlePlacementFeedback(string message)
        {
            SetStatus(message);
        }

        private void ShowEditingState()
        {
            taskInput.interactable = true;
            cancelButton.gameObject.SetActive(false);
            UpdatePlacementButton();
        }

        private void UpdatePlacementButton()
        {
            placementButton.interactable = taskInput.interactable &&
                                           !string.IsNullOrWhiteSpace(taskInput.text);
        }

        private void SetStatus(string message)
        {
            if (statusText != null) statusText.text = message;
        }
    }
}
