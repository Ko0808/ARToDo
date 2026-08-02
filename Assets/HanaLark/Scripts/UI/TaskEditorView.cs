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
        [SerializeField] private TMP_Text editorTitle;
        [SerializeField] private TMP_Text saveButtonText;
        [SerializeField, Min(1)] private int maximumCharacters = 80;
        [SerializeField] private bool clearAfterSave = true;

        public event Action TaskSaved;
        public event Action EditorCancelled;
        private string editingTaskId = string.Empty;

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
            if (editorTitle == null)
                editorTitle = transform.Find("EditorTitle")?.GetComponent<TMP_Text>();
            if (saveButtonText == null && saveButton != null)
                saveButtonText = saveButton.GetComponentInChildren<TMP_Text>(true);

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
            editingTaskId = string.Empty;
            if (editorRoot != null)
            {
                editorRoot.SetActive(true);
            }

            string initialSpaceId = string.IsNullOrWhiteSpace(preferredSpaceId)
                ? multiSpaceController.GetRecognizedSpaceId()
                : preferredSpaceId;
            locationPicker.SetPreferredSpace(initialSpaceId);
            SetEditorModeText(false);
            SetStatus(string.Empty);
            UpdateButtons();
            taskNameInput.ActivateInputField();
        }

        public bool OpenForEdit(string taskId)
        {
            TaskData task = multiSpaceController?.FindTaskById(taskId);
            SpaceData space = multiSpaceController?.FindSpaceContainingTask(taskId);
            if (task == null || space == null) return false;

            editingTaskId = task.TaskId;
            if (editorRoot != null) editorRoot.SetActive(true);
            taskNameInput.SetTextWithoutNotify(task.Text);
            locationPicker.SetPreferredSpace(space.SpaceId);
            if (task.HasDueDate)
            {
                DateTimeOffset localDue =
                    TaskDueDateUtility.ToLocalTime(task.DueAtUnixTime);
                dueDateInput?.SetTextWithoutNotify(
                    localDue.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                dueTimeInput?.SetTextWithoutNotify(
                    localDue.ToString("HH:mm", CultureInfo.InvariantCulture));
            }
            else
            {
                dueDateInput?.SetTextWithoutNotify(string.Empty);
                dueTimeInput?.SetTextWithoutNotify(string.Empty);
            }

            SetEditorModeText(true);
            SetStatus(task.PlacementMode == TaskPlacementMode.MarkerLocal
                ? "This task is placed in AR. Changing location removes its AR position."
                : string.Empty);
            SetEditingInteractable(true);
            UpdateButtons();
            taskNameInput.ActivateInputField();
            return true;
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
            editingTaskId = string.Empty;
            EditorCancelled?.Invoke();
        }

        private void SaveWithoutPlacement()
        {
            if (!TryReadInput(out string text, out string spaceId, out long dueAtUnixTime))
            {
                return;
            }

            bool saved = string.IsNullOrEmpty(editingTaskId)
                ? multiSpaceController.TryCreateUnplacedTask(
                    spaceId, text, dueAtUnixTime)
                : multiSpaceController.TryUpdateTask(
                    editingTaskId, text, spaceId, dueAtUnixTime);
            if (!saved)
            {
                SetStatus("Could not save the task.");
                return;
            }

            SetStatus(string.IsNullOrEmpty(editingTaskId)
                ? "Task saved. Place it in AR later."
                : "Task updated.");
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
            if (!string.IsNullOrEmpty(editingTaskId))
            {
                if (!multiSpaceController.TryUpdateTask(
                        editingTaskId, text, spaceId, dueAtUnixTime) ||
                    !placementController.BeginExistingTaskPlacement(
                        editingTaskId, spaceId))
                {
                    SetStatus("Could not start AR re-placement.");
                    return;
                }

                SetEditingInteractable(false);
                SetStatus("Scan the selected marker, then tap it to place the task.");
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
            editingTaskId = string.Empty;
            SetEditorModeText(false);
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
            if (cancelButton != null) cancelButton.gameObject.SetActive(true);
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

        private void SetEditorModeText(bool editing)
        {
            if (editorTitle != null)
                editorTitle.text = editing ? "Edit task" : "New task";
            if (saveButtonText != null)
                saveButtonText.text = editing ? "Save changes" : "Save task";
        }
    }
}
