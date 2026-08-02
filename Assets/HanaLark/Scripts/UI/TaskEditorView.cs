using System;
using System.Globalization;
using HanaLark.AR;
using HanaLark.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class TaskEditorView : MonoBehaviour
    {
        [Header("Required")]
        [SerializeField] private TMP_InputField taskNameInput;
        [SerializeField] private LocationPickerView locationPicker;
        [SerializeField] private Button saveButton;
        [SerializeField] private MultiSpaceController multiSpaceController;

        [Header("Optional due date: yyyy-MM-dd / HH:mm")]
        [SerializeField] private TMP_InputField dueDateInput;
        [SerializeField] private TMP_InputField dueTimeInput;

        [Header("Optional AR placement")]
        [SerializeField] private Button placeInArButton;
        [SerializeField] private TaskPlacementController placementController;

        [Header("Presentation")]
        [SerializeField] private Button cancelButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject editorRoot;
        [SerializeField, Min(1)] private int maximumCharacters = 80;
        [SerializeField] private bool clearAfterSave = true;

        public event Action TaskSaved;
        public event Action EditorCancelled;

        private void Awake()
        {
            if (multiSpaceController == null)
            {
                multiSpaceController = FindFirstObjectByType<MultiSpaceController>();
            }
            if (placementController == null)
            {
                placementController = FindFirstObjectByType<TaskPlacementController>();
            }

            if (taskNameInput == null || locationPicker == null ||
                saveButton == null || multiSpaceController == null)
            {
                Debug.LogError("TaskEditorView references are incomplete.", this);
                enabled = false;
                return;
            }

            taskNameInput.characterLimit = maximumCharacters;
            taskNameInput.onValueChanged.AddListener(HandleInputChanged);
            if (dueDateInput != null) dueDateInput.onValueChanged.AddListener(HandleInputChanged);
            if (dueTimeInput != null) dueTimeInput.onValueChanged.AddListener(HandleInputChanged);
            locationPicker.SelectionChanged += HandleLocationChanged;
            saveButton.onClick.AddListener(SaveWithoutPlacement);
            if (placeInArButton != null) placeInArButton.onClick.AddListener(BeginArPlacement);
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);

            if (placementController != null)
            {
                placementController.PlacementCompleted += HandlePlacementCompleted;
                placementController.PlacementCancelled += HandlePlacementCancelled;
                placementController.PlacementFeedback += SetStatus;
            }

            multiSpaceController.RecognitionChanged += UpdateButtons;
            SetEditingInteractable(true);
        }

        private void OnDestroy()
        {
            if (taskNameInput != null) taskNameInput.onValueChanged.RemoveListener(HandleInputChanged);
            if (dueDateInput != null) dueDateInput.onValueChanged.RemoveListener(HandleInputChanged);
            if (dueTimeInput != null) dueTimeInput.onValueChanged.RemoveListener(HandleInputChanged);
            if (locationPicker != null) locationPicker.SelectionChanged -= HandleLocationChanged;
            if (saveButton != null) saveButton.onClick.RemoveListener(SaveWithoutPlacement);
            if (placeInArButton != null) placeInArButton.onClick.RemoveListener(BeginArPlacement);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);

            if (placementController != null)
            {
                placementController.PlacementCompleted -= HandlePlacementCompleted;
                placementController.PlacementCancelled -= HandlePlacementCancelled;
                placementController.PlacementFeedback -= SetStatus;
            }
            if (multiSpaceController != null)
            {
                multiSpaceController.RecognitionChanged -= UpdateButtons;
            }
        }

        public void Open(string preferredSpaceId = null)
        {
            if (editorRoot != null)
            {
                editorRoot.SetActive(true);
            }

            string initialSpaceId = string.IsNullOrWhiteSpace(preferredSpaceId)
                ? multiSpaceController.GetRecognizedSpaceId()
                : preferredSpaceId;
            locationPicker.SetPreferredSpace(initialSpaceId);
            SetStatus(string.Empty);
            UpdateButtons();
            taskNameInput.ActivateInputField();
        }

        public void Cancel()
        {
            if (placementController != null && placementController.IsPlacementActive)
            {
                placementController.CancelPlacement();
            }

            if (editorRoot != null)
            {
                editorRoot.SetActive(false);
            }
            EditorCancelled?.Invoke();
        }

        private void SaveWithoutPlacement()
        {
            if (!TryReadInput(out string text, out string spaceId, out long dueAtUnixTime))
            {
                return;
            }

            if (!multiSpaceController.TryCreateUnplacedTask(spaceId, text, dueAtUnixTime))
            {
                SetStatus("Could not save the task.");
                return;
            }

            SetStatus("Task saved. Place it in AR later.");
            CompleteSave();
        }

        private void BeginArPlacement()
        {
            if (placementController == null)
            {
                SetStatus("AR placement is not configured.");
                return;
            }
            if (!TryReadInput(out string text, out string spaceId, out long dueAtUnixTime))
            {
                return;
            }
            if (!multiSpaceController.IsSpaceRecognized(spaceId))
            {
                SetStatus("Scan the selected location marker, or save without AR placement.");
                UpdateButtons();
                return;
            }
            if (!placementController.BeginPlacement(text, spaceId, dueAtUnixTime))
            {
                SetStatus("Could not start AR placement.");
                return;
            }

            SetEditingInteractable(false);
            SetStatus("Tap the selected location marker to place the task.");
        }

        private bool TryReadInput(
            out string text,
            out string spaceId,
            out long dueAtUnixTime)
        {
            text = taskNameInput.text?.Trim();
            spaceId = locationPicker.SelectedSpaceId;
            dueAtUnixTime = 0;

            if (string.IsNullOrWhiteSpace(text))
            {
                SetStatus("Enter a task name.");
                taskNameInput.ActivateInputField();
                return false;
            }
            if (string.IsNullOrWhiteSpace(spaceId))
            {
                SetStatus("Select a location.");
                return false;
            }

            string dateText = dueDateInput?.text?.Trim() ?? string.Empty;
            string timeText = dueTimeInput?.text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(dateText))
            {
                if (!string.IsNullOrEmpty(timeText))
                {
                    SetStatus("Enter a due date before entering a time.");
                    return false;
                }
                return true;
            }

            if (!DateTime.TryParseExact(
                    dateText,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime dueDate))
            {
                SetStatus("Use yyyy-MM-dd for the due date.");
                return false;
            }

            try
            {
                if (string.IsNullOrEmpty(timeText))
                {
                    dueAtUnixTime = TaskDueDateUtility.EndOfLocalDayToUnixTimeSeconds(dueDate);
                    return true;
                }

                if (!TimeSpan.TryParseExact(
                        timeText,
                        "hh\\:mm",
                        CultureInfo.InvariantCulture,
                        out TimeSpan dueTime))
                {
                    SetStatus("Use HH:mm for the due time.");
                    return false;
                }

                dueAtUnixTime = TaskDueDateUtility.LocalDateTimeToUnixTimeSeconds(
                    dueDate.Date.Add(dueTime));
                return true;
            }
            catch (ArgumentException exception)
            {
                SetStatus(exception.Message);
                return false;
            }
        }

        private void HandlePlacementCompleted()
        {
            SetEditingInteractable(true);
            SetStatus("Task placed and saved.");
            CompleteSave();
        }

        private void HandlePlacementCancelled()
        {
            SetEditingInteractable(true);
            SetStatus(string.Empty);
        }

        private void CompleteSave()
        {
            if (clearAfterSave)
            {
                taskNameInput.SetTextWithoutNotify(string.Empty);
                dueDateInput?.SetTextWithoutNotify(string.Empty);
                dueTimeInput?.SetTextWithoutNotify(string.Empty);
            }
            SetEditingInteractable(true);
            TaskSaved?.Invoke();
        }

        private void HandleInputChanged(string _)
        {
            SetStatus(string.Empty);
            UpdateButtons();
        }

        private void HandleLocationChanged(string _)
        {
            SetStatus(string.Empty);
            UpdateButtons();
        }

        private void SetEditingInteractable(bool interactable)
        {
            taskNameInput.interactable = interactable;
            locationPicker.SetInteractable(interactable);
            if (dueDateInput != null) dueDateInput.interactable = interactable;
            if (dueTimeInput != null) dueTimeInput.interactable = interactable;
            if (cancelButton != null) cancelButton.gameObject.SetActive(!interactable);
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool hasRequiredInput = taskNameInput != null && taskNameInput.interactable &&
                                    !string.IsNullOrWhiteSpace(taskNameInput.text) &&
                                    locationPicker != null && locationPicker.HasLocations &&
                                    !string.IsNullOrWhiteSpace(locationPicker.SelectedSpaceId);
            if (saveButton != null)
            {
                saveButton.interactable = hasRequiredInput;
            }
            if (placeInArButton != null)
            {
                placeInArButton.interactable = hasRequiredInput &&
                                                placementController != null &&
                                                multiSpaceController.IsSpaceRecognized(
                                                    locationPicker.SelectedSpaceId);
            }
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message ?? string.Empty;
            }
        }
    }
}
