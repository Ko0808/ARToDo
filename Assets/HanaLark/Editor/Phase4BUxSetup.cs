#if UNITY_EDITOR
using HanaLark.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.Editor
{
    public static class Phase4BUxSetup
    {
        [MenuItem("HanaLark/Setup Phase 4B UX")]
        public static void Setup()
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
                    "Phase 4B requires ScreenSpaceCanvas and the Phase 3F/3G UI.");
                return;
            }

            Transform arPage = canvas.transform.Find("ARPage");
            Transform tasksPage = taskList.transform;
            Transform editorPage = editor.transform;
            Transform bottomNavigation = navigation.transform;
            if (arPage == null)
            {
                Debug.LogError("ARPage was not found under ScreenSpaceCanvas.");
                return;
            }

            DisableLegacyList();
            MoveRecognitionStatus(arPage);
            CreateArHeader(arPage);
            CreateEditorTitle(editorPage);
            ConfigureLabels(tasksPage, editorPage, bottomNavigation);

            HanaLarkThemeController theme =
                canvas.GetComponent<HanaLarkThemeController>();
            if (theme == null)
                theme = Undo.AddComponent<HanaLarkThemeController>(canvas.gameObject);
            if (canvas.GetComponent<MobileSafeAreaController>() == null)
                Undo.AddComponent<MobileSafeAreaController>(canvas.gameObject);

            theme.Apply();
            ConfigureRaycasts(arPage, tasksPage, editorPage);
            bottomNavigation.SetAsLastSibling();

            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = canvas.gameObject;
            Debug.Log(
                "Phase 4B UX setup completed. Save the scene and test in portrait Game View.",
                canvas);
        }

        private static void DisableLegacyList()
        {
            TaskListView legacy = Object.FindFirstObjectByType<TaskListView>(
                FindObjectsInactive.Include);
            if (legacy == null) return;
            Undo.RecordObject(legacy.gameObject, "Disable Legacy Task List");
            legacy.gameObject.SetActive(false);
        }

        private static void MoveRecognitionStatus(Transform arPage)
        {
            RecognitionStatusView status =
                Object.FindFirstObjectByType<RecognitionStatusView>(
                    FindObjectsInactive.Include);
            if (status == null) return;
            Undo.SetTransformParent(status.transform, arPage, "Move Recognition Status");
            if (status.transform is RectTransform rect)
            {
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one;
                rect.anchorMin = new Vector2(.08f, 1f);
                rect.anchorMax = new Vector2(.92f, 1f);
                rect.pivot = new Vector2(.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -98f);
                rect.sizeDelta = new Vector2(0f, 64f);
                SetZeroZ(rect);
            }
            foreach (Graphic graphic in status.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        private static void CreateArHeader(Transform arPage)
        {
            TMP_DefaultControls.Resources resources = Resources();
            Transform existing = arPage.Find("ARHeader");
            GameObject header = existing != null
                ? existing.gameObject
                : new GameObject(
                    "ARHeader",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
            if (existing == null)
            {
                Undo.RegisterCreatedObjectUndo(header, "Create AR Header");
                Undo.SetTransformParent(header.transform, arPage, "Parent AR Header");
            }
            header.layer = arPage.gameObject.layer;
            Image image = header.GetComponent<Image>();
            image.color = new Color(
                HanaLarkTheme.Background.r,
                HanaLarkTheme.Background.g,
                HanaLarkTheme.Background.b,
                .86f);
            image.raycastTarget = false;
            RectTransform headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(.5f, 1f);
            headerRect.anchoredPosition = Vector2.zero;
            headerRect.sizeDelta = new Vector2(0f, 84f);
            SetZeroZ(headerRect);

            TMP_Text title = GetOrCreateText(header.transform, "Title", "HanaLark", resources);
            ConfigureTextRect(title.rectTransform, 18f, 8f, 250f, 38f);
            title.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text subtitle = GetOrCreateText(
                header.transform,
                "Subtitle",
                "Spatial reminders",
                resources);
            ConfigureTextRect(subtitle.rectTransform, 18f, 44f, 300f, 26f);
            subtitle.alignment = TextAlignmentOptions.MidlineLeft;
        }

        private static void CreateEditorTitle(Transform editor)
        {
            TMP_Text title = GetOrCreateText(
                editor,
                "EditorTitle",
                "New task",
                Resources());
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-36f, 48f);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            SetZeroZ(title.rectTransform);
        }

        private static void ConfigureLabels(
            Transform tasks,
            Transform editor,
            Transform navigation)
        {
            SetText(tasks.Find("TasksHeading"), "Tasks");
            SetButtonText(tasks.Find("AddTaskButton"), "+  Add task");
            SetButtonText(navigation.Find("ARButton"), "AR");
            SetButtonText(navigation.Find("TasksButton"), "TASKS");
            SetButtonText(editor.Find("SaveTaskButton"), "Save task");
            SetButtonText(FindDeep(editor, "PlacementButton"), "Place in AR");
            SetButtonText(FindDeep(editor, "CancelButton"), "Cancel");
        }

        private static void ConfigureRaycasts(
            Transform ar,
            Transform tasks,
            Transform editor)
        {
            foreach (TMP_Text text in ar.GetComponentsInChildren<TMP_Text>(true))
                text.raycastTarget = false;
            foreach (TMP_Text text in tasks.GetComponentsInChildren<TMP_Text>(true))
                text.raycastTarget = false;
            foreach (TMP_Text text in editor.GetComponentsInChildren<TMP_Text>(true))
                if (text.GetComponent<Button>() == null)
                    text.raycastTarget = false;
        }

        private static TMP_Text GetOrCreateText(
            Transform parent,
            string name,
            string value,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            if (existing != null && existing.TryGetComponent(out TMP_Text found))
            {
                found.text = value;
                return found;
            }
            GameObject go = TMP_DefaultControls.CreateText(resources);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            go.layer = parent.gameObject.layer;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static void ConfigureTextRect(
            RectTransform rect,
            float left,
            float top,
            float width,
            float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
            SetZeroZ(rect);
        }

        private static void SetText(Transform target, string value)
        {
            if (target != null && target.TryGetComponent(out TMP_Text text))
                text.text = value;
        }

        private static void SetButtonText(Transform target, string value)
        {
            if (target == null) return;
            TMP_Text text = target.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = value;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private static void SetZeroZ(RectTransform rect)
        {
            Vector3 position = rect.anchoredPosition3D;
            position.z = 0f;
            rect.anchoredPosition3D = position;
        }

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
    }
}
#endif
