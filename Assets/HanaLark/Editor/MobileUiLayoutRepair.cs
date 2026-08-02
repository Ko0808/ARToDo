#if UNITY_EDITOR
using HanaLark.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.Editor
{
    public static class MobileUiLayoutRepair
    {
        [MenuItem("HanaLark/Repair Mobile UI Layout")]
        public static void Repair()
        {
            Canvas canvas = FindScreenCanvas();
            AppNavigationController navigation =
                Object.FindFirstObjectByType<AppNavigationController>(
                    FindObjectsInactive.Include);
            GlobalTaskListView taskList =
                Object.FindFirstObjectByType<GlobalTaskListView>(
                    FindObjectsInactive.Include);
            TaskEditorView editor = Object.FindFirstObjectByType<TaskEditorView>(
                FindObjectsInactive.Include);

            if (canvas == null || navigation == null || taskList == null || editor == null)
            {
                Debug.LogError(
                    "Mobile UI repair requires ScreenSpaceCanvas and Phase 3F UI.");
                return;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(canvas.gameObject);
            Undo.RecordObject(scaler, "Configure Mobile Canvas");
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(540f, 960f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject tasksPage = taskList.gameObject;
            GameObject taskEditor = editor.gameObject;
            GameObject bottomNavigation = navigation.gameObject;
            SerializedObject navSerialized = new(navigation);
            GameObject arPage = navSerialized.FindProperty("arPageRoot")
                ?.objectReferenceValue as GameObject;

            RepairRoot(arPage, canvas.transform);
            RepairRoot(tasksPage, canvas.transform);
            RepairRoot(taskEditor, canvas.transform);
            RepairRoot(bottomNavigation, canvas.transform);

            TaskListView legacyList = Object.FindFirstObjectByType<TaskListView>(
                FindObjectsInactive.Include);
            RecognitionStatusView recognition =
                Object.FindFirstObjectByType<RecognitionStatusView>(
                    FindObjectsInactive.Include);
            if (arPage != null)
            {
                if (legacyList != null) RepairRoot(legacyList.gameObject, arPage.transform);
                if (recognition != null)
                {
                    RepairRoot(recognition.gameObject, arPage.transform);
                    foreach (Graphic graphic in
                             recognition.GetComponentsInChildren<Graphic>(true))
                    {
                        graphic.raycastTarget = false;
                    }
                }
            }

            ConfigurePage(arPage, 104f);
            ConfigurePage(tasksPage, 104f);
            ConfigureBottomNavigation(bottomNavigation, 104f);
            ConfigureTaskEditor(taskEditor);
            ConfigureTasksPageChildren(tasksPage);

            if (arPage != null) arPage.transform.SetAsFirstSibling();
            tasksPage.transform.SetSiblingIndex(1);
            taskEditor.transform.SetAsLastSibling();
            bottomNavigation.transform.SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = bottomNavigation;
            Debug.Log(
                "Mobile UI layout repaired: moved to ScreenSpaceCanvas and set to 540x960.",
                canvas);
        }

        private static void RepairRoot(GameObject root, Transform parent)
        {
            if (root == null) return;
            Undo.SetTransformParent(root.transform, parent, "Move UI to ScreenSpaceCanvas");
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;
            if (root.transform is RectTransform rect)
            {
                Vector3 position = rect.anchoredPosition3D;
                position.z = 0f;
                rect.anchoredPosition3D = position;
            }
            SetLayer(root.transform, parent.gameObject.layer);
        }

        private static void ConfigurePage(GameObject page, float bottom)
        {
            if (page == null || !page.TryGetComponent(out RectTransform rect)) return;
            Undo.RecordObject(rect, "Configure Mobile Page");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(0, bottom);
            rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureBottomNavigation(GameObject navigation, float height)
        {
            if (navigation == null ||
                !navigation.TryGetComponent(out RectTransform rect)) return;
            Undo.RecordObject(rect, "Configure Mobile Navigation");
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, height);
        }

        private static void ConfigureTaskEditor(GameObject editor)
        {
            if (editor == null || !editor.TryGetComponent(out RectTransform rect)) return;
            Undo.RecordObject(rect, "Configure Mobile Task Editor");
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, .5f);
            rect.offsetMin = new Vector2(16, 112);
            rect.offsetMax = new Vector2(-16, -20);
        }

        private static void ConfigureTasksPageChildren(GameObject tasksPage)
        {
            if (tasksPage == null) return;
            ConfigureTop(
                tasksPage.transform.Find("TasksHeading") as RectTransform,
                24f, 24f, 20f, 64f);
            ConfigureTop(
                tasksPage.transform.Find("TaskFilterDropdown") as RectTransform,
                24f, 24f, 96f, 64f);

            RectTransform scroll =
                tasksPage.transform.Find("TaskScrollView") as RectTransform;
            if (scroll != null)
            {
                Undo.RecordObject(scroll, "Configure Task Scroll View");
                scroll.anchorMin = Vector2.zero;
                scroll.anchorMax = Vector2.one;
                scroll.pivot = new Vector2(.5f, .5f);
                scroll.offsetMin = new Vector2(18f, 106f);
                scroll.offsetMax = new Vector2(-18f, -174f);
                ZeroTransform(scroll);
            }

            RectTransform add =
                tasksPage.transform.Find("AddTaskButton") as RectTransform;
            if (add != null)
            {
                Undo.RecordObject(add, "Configure Add Task Button");
                add.anchorMin = new Vector2(0, 0);
                add.anchorMax = new Vector2(1, 0);
                add.pivot = new Vector2(.5f, 0);
                add.anchoredPosition = new Vector2(0, 22);
                add.sizeDelta = new Vector2(-36, 68);
                ZeroTransform(add);
            }

            RectTransform empty =
                tasksPage.transform.Find("EmptyState") as RectTransform;
            if (empty != null)
            {
                Undo.RecordObject(empty, "Configure Empty State");
                empty.anchorMin = new Vector2(0, .5f);
                empty.anchorMax = new Vector2(1, .5f);
                empty.pivot = new Vector2(.5f, .5f);
                empty.anchoredPosition = new Vector2(0, 40);
                empty.sizeDelta = new Vector2(-48, 100);
                ZeroTransform(empty);
            }
        }

        private static void ConfigureTop(
            RectTransform rect,
            float left,
            float right,
            float top,
            float height)
        {
            if (rect == null) return;
            Undo.RecordObject(rect, "Configure Tasks Page Header");
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            ZeroTransform(rect);
        }

        private static void ZeroTransform(RectTransform rect)
        {
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            Vector3 position = rect.anchoredPosition3D;
            position.z = 0;
            rect.anchoredPosition3D = position;
        }

        private static void SetLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root) SetLayer(child, layer);
        }

        private static Canvas FindScreenCanvas()
        {
            Canvas fallback = null;
            foreach (Canvas candidate in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (candidate.renderMode == RenderMode.WorldSpace) continue;
                fallback ??= candidate;
                if (candidate.name.Contains("ScreenSpace")) return candidate;
            }
            return fallback;
        }
    }
}
#endif
