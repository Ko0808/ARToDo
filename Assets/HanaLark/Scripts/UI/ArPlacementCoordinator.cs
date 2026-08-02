using HanaLark.AR;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class ArPlacementCoordinator : MonoBehaviour
    {
        [SerializeField] private GlobalTaskListView taskListView;
        [SerializeField] private TaskPlacementController placementController;
        [SerializeField] private AppNavigationController navigationController;
        [SerializeField] private GameObject bannerRoot;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button cancelButton;

        private void Awake()
        {
            if (taskListView != null)
                taskListView.PlacementRequested += BeginPlacement;
            if (placementController != null)
            {
                placementController.PlacementFeedback += ShowMessage;
                placementController.PlacementCompleted += HandleCompleted;
                placementController.PlacementCancelled += HandleCancelled;
            }
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
            if (bannerRoot != null) bannerRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (taskListView != null)
                taskListView.PlacementRequested -= BeginPlacement;
            if (placementController != null)
            {
                placementController.PlacementFeedback -= ShowMessage;
                placementController.PlacementCompleted -= HandleCompleted;
                placementController.PlacementCancelled -= HandleCancelled;
            }
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
        }

        private void BeginPlacement(string taskId, string spaceId)
        {
            if (placementController == null ||
                !placementController.BeginExistingTaskPlacement(taskId, spaceId))
            {
                ShowMessage("This task cannot be placed.");
                return;
            }

            navigationController?.ShowAr();
            ShowMessage("Scan the selected location marker, then tap it to place the task.");
        }

        private void HandleCompleted()
        {
            if (bannerRoot != null) bannerRoot.SetActive(false);
            navigationController?.ShowTasks();
        }

        private void HandleCancelled()
        {
            if (bannerRoot != null) bannerRoot.SetActive(false);
            navigationController?.ShowTasks();
        }

        private void Cancel() => placementController?.CancelPlacement();

        private void ShowMessage(string message)
        {
            if (bannerRoot != null) bannerRoot.SetActive(true);
            if (messageText != null) messageText.text = message ?? string.Empty;
        }
    }
}
