using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace HanaLark.AR
{
    public sealed class TaskPlacementController : MonoBehaviour
    {
        [SerializeField] private Camera arCamera;
        [SerializeField] private MultiSpaceController multiSpaceController;
        [SerializeField] private LayerMask placementLayerMask = ~0;
        [SerializeField, Min(0f)] private float surfaceOffset = 0.009f;

        private string pendingTaskText = string.Empty;
        private string pendingTaskId = string.Empty;
        private string pendingSpaceId = string.Empty;
        private long pendingDueAtUnixTime;

        public bool IsPlacementActive { get; private set; }
        public event Action PlacementCompleted;
        public event Action PlacementCancelled;
        public event Action<string> PlacementFeedback;
        public string PendingSpaceId => pendingSpaceId;

        private void Awake()
        {
            if (arCamera == null) arCamera = Camera.main;
            if (multiSpaceController == null)
                multiSpaceController = GetComponent<MultiSpaceController>();
        }

        public bool BeginPlacement(string taskText)
        {
            string recognizedSpaceId = multiSpaceController?.GetRecognizedSpaceId();
            return BeginPlacement(taskText, recognizedSpaceId, 0);
        }

        public bool BeginPlacement(string taskText, string spaceId, long dueAtUnixTime)
        {
            string normalizedText = taskText?.Trim();
            if (string.IsNullOrWhiteSpace(normalizedText) ||
                string.IsNullOrWhiteSpace(spaceId) ||
                dueAtUnixTime < 0)
            {
                return false;
            }

            pendingTaskText = normalizedText;
            pendingTaskId = string.Empty;
            pendingSpaceId = spaceId;
            pendingDueAtUnixTime = dueAtUnixTime;
            IsPlacementActive = true;
            Debug.Log($"Placement mode started: {pendingTaskText}", this);
            return true;
        }

        public bool BeginExistingTaskPlacement(string taskId, string spaceId)
        {
            if (string.IsNullOrWhiteSpace(taskId) ||
                string.IsNullOrWhiteSpace(spaceId) ||
                multiSpaceController == null)
            {
                return false;
            }

            if (!multiSpaceController.CanPlaceTask(taskId, spaceId) &&
                !multiSpaceController.TryPrepareTaskForPlacement(taskId, spaceId))
            {
                return false;
            }
            if (!multiSpaceController.CanPlaceTask(taskId, spaceId)) return false;

            pendingTaskId = taskId;
            pendingTaskText = string.Empty;
            pendingSpaceId = spaceId;
            pendingDueAtUnixTime = 0;
            IsPlacementActive = true;
            Debug.Log($"Existing task placement mode started: {taskId}", this);
            PlacementFeedback?.Invoke(
                "Scan the selected location marker, then tap it to place the task.");
            return true;
        }

        public void CancelPlacement()
        {
            if (!IsPlacementActive) return;
            pendingTaskText = string.Empty;
            pendingTaskId = string.Empty;
            pendingSpaceId = string.Empty;
            pendingDueAtUnixTime = 0;
            IsPlacementActive = false;
            Debug.Log("Placement mode cancelled.", this);
            PlacementCancelled?.Invoke();
        }

        private void Update()
        {
            if (!IsPlacementActive) return;

            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var touch = touchscreen.primaryTouch;
                if (!touch.press.wasPressedThisFrame) return;

                int touchId = touch.touchId.ReadValue();
                if (EventSystem.current != null &&
                    EventSystem.current.IsPointerOverGameObject(touchId))
                {
                    return;
                }

                TryPlace(touch.position.ReadValue());
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null &&
                EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            TryPlace(mouse.position.ReadValue());
        }

        private void TryPlace(Vector2 screenPosition)
        {
            if (arCamera == null || multiSpaceController == null)
            {
                Debug.LogError("TaskPlacementController references are incomplete.", this);
                PlacementFeedback?.Invoke("Placement is not configured correctly.");
                return;
            }

            Ray ray = arCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, placementLayerMask))
            {
                Debug.Log("Placement tap did not hit a placement surface.", this);
                PlacementFeedback?.Invoke("Tap within the image target.");
                return;
            }

            PlacementSurface surface = hit.collider.GetComponent<PlacementSurface>();
            if (surface == null || surface.TargetContext == null)
            {
                Debug.Log("Placement tap hit an object without PlacementSurface.", this);
                PlacementFeedback?.Invoke("A task cannot be placed here.");
                return;
            }

            Vector3 localPosition =
                surface.TargetContext.transform.InverseTransformPoint(hit.point);
            localPosition.z += surfaceOffset;

            bool saved = string.IsNullOrEmpty(pendingTaskId)
                ? multiSpaceController.TryCreatePlacedTask(
                    surface.TargetContext,
                    pendingSpaceId,
                    pendingTaskText,
                    pendingDueAtUnixTime,
                    localPosition)
                : multiSpaceController.TryAssignTaskPlacement(
                    surface.TargetContext,
                    pendingSpaceId,
                    pendingTaskId,
                    localPosition);
            if (!saved)
            {
                PlacementFeedback?.Invoke("Scan the selected location marker and try again.");
                return;
            }

            pendingTaskText = string.Empty;
            pendingTaskId = string.Empty;
            pendingSpaceId = string.Empty;
            pendingDueAtUnixTime = 0;
            IsPlacementActive = false;
            PlacementCompleted?.Invoke();
        }
    }
}
