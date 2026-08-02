#if UNITY_EDITOR
using HanaLark.AR;
using HanaLark.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.Editor
{
    public static class Phase3FSceneSetup
    {
        [MenuItem("HanaLark/Setup Phase 3F Tasks Page")]
        public static void Setup()
        {
            TaskEditorView editor = Object.FindFirstObjectByType<TaskEditorView>(
                FindObjectsInactive.Include);
            if (editor == null)
            {
                Phase3ESceneSetup.Setup();
                editor = Object.FindFirstObjectByType<TaskEditorView>(
                    FindObjectsInactive.Include);
            }

            MultiSpaceController controller =
                Object.FindFirstObjectByType<MultiSpaceController>(FindObjectsInactive.Include);
            Canvas canvas = FindScreenCanvas();
            if (editor == null || controller == null || canvas == null)
            {
                Debug.LogError(
                    "Phase 3F setup needs a Canvas, MultiSpaceController, and TaskEditorView.");
                return;
            }

            TMP_DefaultControls.Resources resources = Resources();
            Transform root = canvas.transform;

            GameObject arPage = GetOrCreatePanel(root, "ARPage", new Color(0, 0, 0, 0));
            Stretch(arPage.GetComponent<RectTransform>(), 0, 0, 104, 0);
            Image arImage = arPage.GetComponent<Image>();
            arImage.raycastTarget = false;

            GameObject tasksPage = GetOrCreatePanel(
                root, "TasksPage", new Color(0.055f, 0.067f, 0.09f, 1f));
            Stretch(tasksPage.GetComponent<RectTransform>(), 0, 0, 104, 0);

            TMP_Text heading = GetOrCreateText(
                tasksPage.transform, "TasksHeading", "Tasks", resources);
            Rect(heading.rectTransform, 32, -28, -64, 64);
            heading.fontSize = 42;
            heading.fontStyle = FontStyles.Bold;

            TMP_Dropdown filter = GetOrCreateDropdown(
                tasksPage.transform, "TaskFilterDropdown", resources);
            Rect(filter.GetComponent<RectTransform>(), 32, -104, -64, 70);

            ScrollRect scroll = GetOrCreateScroll(tasksPage.transform, resources);
            RectTransform scrollRect = scroll.GetComponent<RectTransform>();
            Stretch(scrollRect, 24, 24, 116, 190);

            Transform content = scroll.content;
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            if (layout == null) layout = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 12;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = Undo.AddComponent<ContentSizeFitter>(content.gameObject);
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GlobalTaskListItemView template = GetOrCreateItemTemplate(content, resources);
            TMP_Text empty = GetOrCreateText(
                tasksPage.transform, "EmptyState", "No tasks here.", resources);
            empty.alignment = TextAlignmentOptions.Center;
            empty.fontSize = 28;
            Stretch(empty.rectTransform, 40, 40, 360, 300);

            Button addButton = GetOrCreateButton(
                tasksPage.transform, "AddTaskButton", "+ Add task", resources);
            Stretch(addButton.GetComponent<RectTransform>(), 32, 32, 28, 72);

            GlobalTaskListView listView = tasksPage.GetComponent<GlobalTaskListView>();
            if (listView == null) listView = Undo.AddComponent<GlobalTaskListView>(tasksPage);
            Assign(listView, "multiSpaceController", controller);
            Assign(listView, "contentRoot", content.GetComponent<RectTransform>());
            Assign(listView, "itemTemplate", template);
            Assign(listView, "filterDropdown", filter);
            Assign(listView, "emptyState", empty.gameObject);

            GameObject navigation = GetOrCreatePanel(
                root, "BottomNavigation", new Color(0.09f, 0.11f, 0.15f, 1f));
            Bottom(navigation.GetComponent<RectTransform>(), 104);
            Button arButton = GetOrCreateButton(
                navigation.transform, "ARButton", "AR", resources);
            Button tasksButton = GetOrCreateButton(
                navigation.transform, "TasksButton", "Tasks", resources);
            Half(arButton.GetComponent<RectTransform>(), false);
            Half(tasksButton.GetComponent<RectTransform>(), true);

            AppNavigationController nav = navigation.GetComponent<AppNavigationController>();
            if (nav == null) nav = Undo.AddComponent<AppNavigationController>(navigation);
            Assign(nav, "arPageRoot", arPage);
            Assign(nav, "tasksPageRoot", tasksPage);
            Assign(nav, "taskEditorRoot", editor.gameObject);
            Assign(nav, "taskEditor", editor);

            ClearPersistent(arButton);
            ClearPersistent(tasksButton);
            ClearPersistent(addButton);
            UnityEventTools.AddPersistentListener(arButton.onClick, nav.ShowAr);
            UnityEventTools.AddPersistentListener(tasksButton.onClick, nav.ShowTasks);
            UnityEventTools.AddPersistentListener(addButton.onClick, nav.OpenTaskEditor);

            editor.gameObject.transform.SetAsLastSibling();
            navigation.transform.SetAsLastSibling();
            tasksPage.SetActive(false);
            editor.gameObject.SetActive(false);
            arPage.SetActive(true);

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = tasksPage;
            Debug.Log(
                "Phase 3F Tasks Page setup completed. Save the scene, then test AR/Tasks navigation.",
                tasksPage);
        }

        private static GlobalTaskListItemView GetOrCreateItemTemplate(
            Transform parent,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find("TaskListItemTemplate");
            GameObject item = existing != null
                ? existing.gameObject
                : GetOrCreatePanel(parent, "TaskListItemTemplate",
                    new Color(0.12f, 0.14f, 0.19f, 1f));
            LayoutElement element = item.GetComponent<LayoutElement>();
            if (element == null) element = Undo.AddComponent<LayoutElement>(item);
            element.preferredHeight = 180;
            element.minHeight = 180;

            TMP_Text title = GetOrCreateText(item.transform, "Title", "Task", resources);
            TMP_Text location = GetOrCreateText(item.transform, "Location", "Location", resources);
            TMP_Text due = GetOrCreateText(item.transform, "Due", "No due date", resources);
            Button done = GetOrCreateButton(item.transform, "CompletionButton", "Done", resources);
            Button delete = GetOrCreateButton(item.transform, "DeleteButton", "Delete", resources);
            StretchTop(title.rectTransform, 18, 184, 16, 50);
            StretchTop(location.rectTransform, 18, 184, 72, 36);
            StretchTop(due.rectTransform, 18, 184, 112, 34);
            title.fontSize = 30; title.fontStyle = FontStyles.Bold;
            location.fontSize = 23; due.fontSize = 21;
            Rect(done.GetComponent<RectTransform>(), -174, -20, 154, 58, true);
            Rect(delete.GetComponent<RectTransform>(), -174, -92, 154, 52, true);

            GlobalTaskListItemView view = item.GetComponent<GlobalTaskListItemView>();
            if (view == null) view = Undo.AddComponent<GlobalTaskListItemView>(item);
            Assign(view, "titleText", title);
            Assign(view, "locationText", location);
            Assign(view, "dueText", due);
            Assign(view, "completionButton", done);
            Assign(view, "completionButtonText", done.GetComponentInChildren<TMP_Text>(true));
            Assign(view, "deleteButton", delete);
            item.SetActive(false);
            return view;
        }

        private static ScrollRect GetOrCreateScroll(
            Transform parent,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find("TaskScrollView");
            if (existing != null && existing.TryGetComponent(out ScrollRect found)) return found;

            GameObject go = new(
                "TaskScrollView",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(ScrollRect));
            Undo.RegisterCreatedObjectUndo(go, "Create Task Scroll View");
            Parent(go, parent);
            go.GetComponent<Image>().color = new Color(0, 0, 0, 0.16f);

            GameObject viewport = new(
                "Viewport",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Mask));
            Parent(viewport, go.transform);
            Stretch(viewport.GetComponent<RectTransform>(), 0, 0, 0, 0);
            viewport.GetComponent<Image>().color = Color.white;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = new("Content", typeof(RectTransform));
            Parent(content, viewport.transform);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(.5f, 1);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            ScrollRect scroll = go.GetComponent<ScrollRect>();
            scroll.viewport = viewport.GetComponent<RectTransform>();
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30;
            return scroll;
        }

        private static GameObject GetOrCreatePanel(Transform parent, string name, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(
                name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
                Parent(go, parent);
            }
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TMP_Text GetOrCreateText(
            Transform parent, string name, string value, TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            TMP_Text text;
            if (existing != null && existing.TryGetComponent(out text)) return text;
            GameObject go = TMP_DefaultControls.CreateText(resources);
            go.name = name; Parent(go, parent);
            text = go.GetComponent<TMP_Text>(); text.text = value;
            return text;
        }

        private static TMP_Dropdown GetOrCreateDropdown(
            Transform parent, string name, TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out TMP_Dropdown value)) return value;
            GameObject go = TMP_DefaultControls.CreateDropdown(resources);
            go.name = name; Parent(go, parent);
            return go.GetComponent<TMP_Dropdown>();
        }

        private static Button GetOrCreateButton(
            Transform parent, string name, string label, TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            Button button;
            if (existing != null && existing.TryGetComponent(out button))
            {
                button.GetComponentInChildren<TMP_Text>(true).text = label;
                return button;
            }
            GameObject go = TMP_DefaultControls.CreateButton(resources);
            go.name = name; Parent(go, parent);
            button = go.GetComponent<Button>();
            button.GetComponentInChildren<TMP_Text>(true).text = label;
            button.GetComponentInChildren<TMP_Text>(true).fontSize = 26;
            return button;
        }

        private static void Parent(GameObject go, Transform parent)
        {
            Undo.SetTransformParent(go.transform, parent, "Parent Phase 3F UI");
            go.transform.localScale = Vector3.one;
            go.transform.localRotation = Quaternion.identity;
            if (go.transform is RectTransform rect)
            {
                Vector3 position = rect.anchoredPosition3D;
                position.z = 0f;
                rect.anchoredPosition3D = position;
            }
            go.layer = parent.gameObject.layer;
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = parent.gameObject.layer;
        }

        private static void Assign(Object target, string property, Object value)
        {
            SerializedObject so = new(target);
            SerializedProperty field = so.FindProperty(property);
            field.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void ClearPersistent(Button button)
        {
            while (button.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
        }

        private static void Stretch(RectTransform r, float l, float right, float bottom, float top)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, bottom); r.offsetMax = new Vector2(-right, -top);
        }

        private static void Bottom(RectTransform r, float height)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = new Vector2(1, 0);
            r.pivot = new Vector2(.5f, 0); r.anchoredPosition = Vector2.zero;
            r.sizeDelta = new Vector2(0, height);
        }

        private static void Half(RectTransform r, bool right)
        {
            r.anchorMin = new Vector2(right ? .5f : 0, 0);
            r.anchorMax = new Vector2(right ? 1 : .5f, 1);
            r.offsetMin = new Vector2(8, 8); r.offsetMax = new Vector2(-8, -8);
        }

        private static void Rect(
            RectTransform r, float x, float y, float widthDelta, float height,
            bool fromRight = false)
        {
            r.anchorMin = r.anchorMax = new Vector2(fromRight ? 1 : 0, 1);
            r.pivot = new Vector2(fromRight ? 1 : 0, 1);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(widthDelta, height);
        }

        private static void StretchTop(
            RectTransform rect,
            float left,
            float right,
            float top,
            float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static TMP_DefaultControls.Resources Resources() => new()
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };

        private static Canvas FindScreenCanvas()
        {
            Canvas fallback = null;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (canvas.renderMode == RenderMode.WorldSpace) continue;
                fallback ??= canvas;
                if (canvas.name.Contains("ScreenSpace")) return canvas;
            }
            return fallback;
        }
    }
}
#endif
