using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace HanaLark.UI
{
    public sealed class AppNavigationController : MonoBehaviour
    {
        [SerializeField] private GameObject arPageRoot;
        [SerializeField] private GameObject tasksPageRoot;
        [SerializeField] private GameObject taskEditorRoot;
        [SerializeField] private TaskEditorView taskEditor;
        private Button arButton;
        private Button tasksButton;

        private void Awake()
        {
            Canvas screenCanvas = FindScreenCanvas();
            if (screenCanvas != null)
            {
                MoveToScreenCanvas(arPageRoot, screenCanvas.transform);
                MoveToScreenCanvas(tasksPageRoot, screenCanvas.transform);
                MoveToScreenCanvas(taskEditorRoot, screenCanvas.transform);
                MoveToScreenCanvas(gameObject, screenCanvas.transform);
                ConfigureMobileCanvas(screenCanvas);
                MoveLegacyArUi(arPageRoot);
                transform.SetAsLastSibling();
            }

            NormalizeScreenSpaceRect(transform as RectTransform);
            NormalizeScreenSpaceRect(arPageRoot != null
                ? arPageRoot.transform as RectTransform
                : null);
            NormalizeScreenSpaceRect(tasksPageRoot != null
                ? tasksPageRoot.transform as RectTransform
                : null);
            NormalizeScreenSpaceRect(taskEditorRoot != null
                ? taskEditorRoot.transform as RectTransform
                : null);

            if (taskEditor != null)
            {
                taskEditor.TaskSaved += ReturnToTasks;
                taskEditor.EditorCancelled += ReturnToTasks;
            }
            arButton = transform.Find("ARButton")?.GetComponent<Button>();
            tasksButton = transform.Find("TasksButton")?.GetComponent<Button>();
            ShowAr();
        }

        private void OnDestroy()
        {
            if (taskEditor != null)
            {
                taskEditor.TaskSaved -= ReturnToTasks;
                taskEditor.EditorCancelled -= ReturnToTasks;
            }
        }

        public void ShowAr()
        {
            SetPages(true, false, false);
            UpdateNavigationVisual(true, false);
        }

        public void ShowTasks()
        {
            SetPages(false, true, false);
            UpdateNavigationVisual(false, true);
        }

        public void OpenTaskEditor()
        {
            if (arPageRoot != null) arPageRoot.SetActive(false);
            if (tasksPageRoot != null) tasksPageRoot.SetActive(false);
            if (taskEditorRoot != null) taskEditorRoot.SetActive(true);
            taskEditor?.Open();
            UpdateNavigationVisual(false, true);
        }

        public void OpenTaskEditorForEdit(string taskId)
        {
            if (arPageRoot != null) arPageRoot.SetActive(false);
            if (tasksPageRoot != null) tasksPageRoot.SetActive(false);
            if (taskEditorRoot != null) taskEditorRoot.SetActive(true);
            if (taskEditor == null || !taskEditor.OpenForEdit(taskId))
            {
                ShowTasks();
                return;
            }
            UpdateNavigationVisual(false, true);
        }

        private void ReturnToTasks() => ShowTasks();

        private void SetPages(bool ar, bool tasks, bool editor)
        {
            if (arPageRoot != null) arPageRoot.SetActive(ar);
            if (tasksPageRoot != null) tasksPageRoot.SetActive(tasks);
            if (taskEditorRoot != null) taskEditorRoot.SetActive(editor);
        }

        private static void NormalizeScreenSpaceRect(RectTransform rect)
        {
            if (rect == null) return;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            Vector3 position = rect.anchoredPosition3D;
            position.z = 0f;
            rect.anchoredPosition3D = position;
        }

        private static Canvas FindScreenCanvas()
        {
            Canvas fallback = null;
            foreach (Canvas canvas in FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
                    continue;
                fallback ??= canvas;
                if (canvas.name.Contains("ScreenSpace"))
                    return canvas;
            }
            return fallback;
        }

        private static void MoveToScreenCanvas(GameObject page, Transform canvas)
        {
            if (page == null || canvas == null || page.transform.parent == canvas)
                return;
            page.transform.SetParent(canvas, false);
            SetLayerRecursively(page.transform, canvas.gameObject.layer);
        }

        private static void ConfigureMobileCanvas(Canvas canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(540f, 960f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
                SetLayerRecursively(child, layer);
        }

        private static void MoveLegacyArUi(GameObject arPage)
        {
            if (arPage == null) return;

            TaskListView legacyList = FindFirstObjectByType<TaskListView>(
                FindObjectsInactive.Include);
            if (legacyList != null && legacyList.transform.parent != arPage.transform)
            {
                legacyList.transform.SetParent(arPage.transform, false);
                NormalizeScreenSpaceRect(legacyList.transform as RectTransform);
            }

            RecognitionStatusView status = FindFirstObjectByType<RecognitionStatusView>(
                FindObjectsInactive.Include);
            if (status != null && status.transform.parent != arPage.transform)
            {
                status.transform.SetParent(arPage.transform, false);
                NormalizeScreenSpaceRect(status.transform as RectTransform);
            }

            if (status != null)
            {
                foreach (Graphic graphic in status.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
        }

        private void UpdateNavigationVisual(bool arSelected, bool tasksSelected)
        {
            StyleNavigationButton(arButton, arSelected);
            StyleNavigationButton(tasksButton, tasksSelected);
        }

        private static void StyleNavigationButton(Button button, bool selected)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
                image.color = selected
                    ? HanaLarkTheme.AccentDark
                    : HanaLarkTheme.Surface;
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.color = selected
                    ? HanaLarkTheme.Accent
                    : HanaLarkTheme.SecondaryText;
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }
}
