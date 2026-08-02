#if UNITY_EDITOR
using HanaLark.AR;
using HanaLark.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.Editor
{
    public static class Phase4CDSceneSetup
    {
        public static void SetupAndSave()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            Setup();
            EditorSceneManager.SaveOpenScenes();
        }

        [MenuItem("HanaLark/Setup Phase 4C-4D")]
        public static void Setup()
        {
            Canvas canvas = FindScreenCanvas();
            GlobalTaskListView list = Object.FindFirstObjectByType<GlobalTaskListView>(FindObjectsInactive.Include);
            TaskEditorView editor = Object.FindFirstObjectByType<TaskEditorView>(FindObjectsInactive.Include);
            AppNavigationController nav = Object.FindFirstObjectByType<AppNavigationController>(FindObjectsInactive.Include);
            MultiSpaceController controller = Object.FindFirstObjectByType<MultiSpaceController>(FindObjectsInactive.Include);
            if (canvas == null || list == null || editor == null || nav == null || controller == null)
            {
                Debug.LogError("Phase 4C-4D requires the completed Phase 4B scene.");
                return;
            }

            ConfigureTemplate(list);
            CreateSummary(list.transform, controller);
            TaskDeleteConfirmationView dialog = CreateDeleteDialog(canvas.transform);
            Assign(list, "deleteConfirmation", dialog);
            CreateEditCoordinator(nav, list, editor);
            AssignEditorLabels(editor);

            canvas.GetComponent<HanaLarkThemeController>()?.Apply();
            nav.transform.SetAsLastSibling();
            dialog.transform.SetAsLastSibling();
            dialog.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
            Selection.activeGameObject = list.gameObject;
            Debug.Log("Phase 4C-4D setup completed. Save the scene and test edit, delete, deadlines, and AR re-placement.", list);
        }

        private static void ConfigureTemplate(GlobalTaskListView list)
        {
            SerializedObject listObject = new(list);
            GlobalTaskListItemView template =
                listObject.FindProperty("itemTemplate")?.objectReferenceValue as GlobalTaskListItemView;
            template ??= list.GetComponentInChildren<GlobalTaskListItemView>(true);
            if (template == null) return;
            foreach (GlobalTaskListItemView duplicate in template.GetComponents<GlobalTaskListItemView>())
                if (duplicate != template) Undo.DestroyObjectImmediate(duplicate);
            Button edit = FindButton(template.transform, "EditButton");
            if (edit == null)
            {
                edit = CreateButton(template.transform, "EditButton", "Edit");
                ConfigureRightButton(edit.GetComponent<RectTransform>(), 14f, 46f);
            }
            Assign(template, "editButton", edit);
            LayoutElement layout = template.GetComponent<LayoutElement>();
            if (layout != null)
            {
                layout.minHeight = 240f;
                layout.preferredHeight = 240f;
            }
        }

        private static void CreateSummary(Transform page, MultiSpaceController controller)
        {
            GameObject panel = FindOrCreatePanel(page, "TaskSummaryPanel");
            TopStretch(panel.GetComponent<RectTransform>(), 24f, 24f, 72f, 68f);
            panel.GetComponent<Image>().color = HanaLarkTheme.SurfaceRaised;
            panel.GetComponent<Image>().raycastTarget = false;

            TMP_Text summary = FindOrCreateText(panel.transform, "SummaryText", "All clear");
            TextRect(summary.rectTransform, 16f, 6f, 16f, 30f);
            summary.fontSize = 22f;
            summary.fontStyle = FontStyles.Bold;
            summary.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text locations = FindOrCreateText(panel.transform, "LocationsText", "No active reminders");
            TextRect(locations.rectTransform, 16f, 36f, 16f, 24f);
            locations.fontSize = 15f;
            locations.alignment = TextAlignmentOptions.MidlineLeft;

            TaskSummaryView view = panel.GetComponent<TaskSummaryView>();
            if (view == null) view = Undo.AddComponent<TaskSummaryView>(panel);
            Assign(view, "controller", controller);
            Assign(view, "summaryText", summary);
            Assign(view, "locationsText", locations);
        }

        private static TaskDeleteConfirmationView CreateDeleteDialog(Transform canvas)
        {
            GameObject root = FindOrCreatePanel(canvas, "DeleteConfirmationDialog");
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = rootRect.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0f, 0f, 0f, .68f);

            GameObject card = FindOrCreatePanel(root.transform, "DialogCard");
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, .5f);
            cardRect.pivot = new Vector2(.5f, .5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(480f, 260f);
            card.GetComponent<Image>().color = HanaLarkTheme.SurfaceRaised;

            TMP_Text message = FindOrCreateText(card.transform, "Message", "Delete this task?");
            TextRect(message.rectTransform, 28f, 26f, 28f, 100f);
            message.fontSize = 22f;
            message.alignment = TextAlignmentOptions.Center;

            Button cancel = CreateButton(card.transform, "CancelButton", "Cancel");
            BottomButton(cancel.GetComponent<RectTransform>(), 128f, 26f);
            Button delete = CreateButton(card.transform, "DeleteButton", "Delete");
            BottomButton(delete.GetComponent<RectTransform>(), 26f, 26f);
            delete.GetComponent<Image>().color = HanaLarkTheme.Danger;

            TaskDeleteConfirmationView view = root.GetComponent<TaskDeleteConfirmationView>();
            if (view == null) view = Undo.AddComponent<TaskDeleteConfirmationView>(root);
            Assign(view, "dialogRoot", root);
            Assign(view, "messageText", message);
            Assign(view, "deleteButton", delete);
            Assign(view, "cancelButton", cancel);
            return view;
        }

        private static void CreateEditCoordinator(AppNavigationController nav, GlobalTaskListView list, TaskEditorView editor)
        {
            TaskEditCoordinator coordinator = nav.GetComponent<TaskEditCoordinator>();
            if (coordinator == null) coordinator = Undo.AddComponent<TaskEditCoordinator>(nav.gameObject);
            Assign(coordinator, "taskList", list);
            Assign(coordinator, "navigation", nav);
            Assign(coordinator, "editor", editor);
        }

        private static void AssignEditorLabels(TaskEditorView editor)
        {
            TMP_Text title = FindText(editor.transform, "EditorTitle");
            Button save = FindButton(editor.transform, "SaveTaskButton");
            Assign(editor, "editorTitle", title);
            Assign(editor, "saveButtonText", save == null ? null : save.GetComponentInChildren<TMP_Text>(true));
        }

        private static GameObject FindOrCreatePanel(Transform parent, string name)
        {
            Transform found = parent.Find(name);
            if (found != null) return found.gameObject;
            GameObject go = new(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            go.layer = parent.gameObject.layer;
            go.transform.localScale = Vector3.one;
            return go;
        }

        private static TMP_Text FindOrCreateText(Transform parent, string name, string value)
        {
            Transform found = parent.Find(name);
            if (found != null && found.TryGetComponent(out TMP_Text existing)) return existing;
            GameObject go = TMP_DefaultControls.CreateText(Resources());
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            go.layer = parent.gameObject.layer;
            go.transform.localScale = Vector3.one;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label)
        {
            Button existing = FindButton(parent, name);
            if (existing != null) return existing;
            GameObject go = TMP_DefaultControls.CreateButton(Resources());
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            Undo.SetTransformParent(go.transform, parent, $"Parent {name}");
            go.layer = parent.gameObject.layer;
            go.transform.localScale = Vector3.one;
            go.GetComponentInChildren<TMP_Text>().text = label;
            return go.GetComponent<Button>();
        }

        private static void TopStretch(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void TextRect(RectTransform rect, float left, float top, float right, float height)
        {
            TopStretch(rect, left, right, top, height);
        }

        private static void ConfigureRightButton(RectTransform rect, float top, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-14f, -top);
            rect.sizeDelta = new Vector2(116f, height);
        }

        private static void BottomButton(RectTransform rect, float right, float bottom)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-right, bottom);
            rect.sizeDelta = new Vector2(90f, 58f);
        }

        private static void Assign(Object target, string fieldName, Object value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty field = serialized.FindProperty(fieldName);
            if (field == null) return;
            field.objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
        }

        private static Button FindButton(Transform root, string name)
        {
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
                if (button.name == name) return button;
            return null;
        }

        private static TMP_Text FindText(Transform root, string name)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
                if (text.name == name) return text;
            return null;
        }

        private static Canvas FindScreenCanvas()
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (canvas.renderMode != RenderMode.WorldSpace && canvas.name.Contains("ScreenSpace")) return canvas;
            return Object.FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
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
