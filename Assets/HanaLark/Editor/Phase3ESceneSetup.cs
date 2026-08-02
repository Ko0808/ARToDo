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
    public static class Phase3ESceneSetup
    {
        [MenuItem("HanaLark/Setup Phase 3E Task Editor")]
        public static void Setup()
        {
            TaskComposerView legacyComposer = Object.FindFirstObjectByType<TaskComposerView>(
                FindObjectsInactive.Include);
            MultiSpaceController multiSpaceController =
                Object.FindFirstObjectByType<MultiSpaceController>(FindObjectsInactive.Include);
            TaskPlacementController placementController =
                Object.FindFirstObjectByType<TaskPlacementController>(FindObjectsInactive.Include);

            if (legacyComposer == null || multiSpaceController == null || placementController == null)
            {
                Debug.LogError(
                    "Phase 3E setup requires TaskComposerView, MultiSpaceController, and " +
                    "TaskPlacementController in the open scene.");
                return;
            }

            SerializedObject legacySerialized = new(legacyComposer);
            TMP_InputField taskInput = GetReference<TMP_InputField>(legacySerialized, "taskInput");
            Button placeButton = GetReference<Button>(legacySerialized, "placementButton");
            Button cancelButton = GetReference<Button>(legacySerialized, "cancelButton");
            TMP_Text statusText = GetReference<TMP_Text>(legacySerialized, "statusText");
            if (taskInput == null || placeButton == null || cancelButton == null)
            {
                Debug.LogError("The existing TaskComposerView references are incomplete.", legacyComposer);
                return;
            }

            GameObject panel = legacyComposer.gameObject;
            Undo.RecordObject(panel, "Setup Phase 3E Task Editor");
            panel.name = "TaskEditorPanel";
            panel.transform.SetAsLastSibling();
            ConfigurePanel(panel.GetComponent<RectTransform>());

            Image panelImage = panel.GetComponent<Image>();
            if (panelImage != null)
            {
                Undo.RecordObject(panelImage, "Configure Task Editor Background");
                panelImage.color = new Color(0.10f, 0.12f, 0.16f, 0.94f);
                panelImage.raycastTarget = true;
            }

            Undo.RecordObject(legacyComposer, "Disable Legacy Task Composer");
            legacyComposer.enabled = false;

            TMP_DefaultControls.Resources resources = GetStandardResources();
            TMP_Dropdown locationDropdown = GetOrCreateDropdown(panel.transform, resources);
            TMP_InputField dueDateInput = GetOrCreateInput(
                panel.transform,
                "DueDateInput",
                "Due date (yyyy-MM-dd)",
                resources);
            TMP_InputField dueTimeInput = GetOrCreateInput(
                panel.transform,
                "DueTimeInput",
                "Time (HH:mm)",
                resources);
            Button saveButton = GetOrCreateButton(
                panel.transform,
                "SaveTaskButton",
                "Save Task",
                resources);

            ConfigureStretchRect(taskInput.GetComponent<RectTransform>(), 24f, 24f, 520f, 88f);
            ConfigureStretchRect(locationDropdown.GetComponent<RectTransform>(), 24f, 24f, 420f, 76f);
            ConfigureSplitRect(dueDateInput.GetComponent<RectTransform>(), 24f, 0.62f, 320f, 76f);
            ConfigureSplitRect(dueTimeInput.GetComponent<RectTransform>(), 0.62f, -24f, 320f, 76f);
            ConfigureStretchRect(saveButton.GetComponent<RectTransform>(), 24f, 24f, 205f, 72f);
            ConfigureStretchRect(placeButton.GetComponent<RectTransform>(), 24f, 24f, 120f, 68f);
            ConfigureStretchRect(cancelButton.GetComponent<RectTransform>(), 24f, 24f, 36f, 60f);
            if (statusText != null)
            {
                ConfigureStretchRect(statusText.rectTransform, 24f, 24f, 278f, 34f);
                statusText.alignment = TextAlignmentOptions.Center;
                statusText.fontSize = 24f;
            }

            SetButtonLabel(placeButton, "Place in AR");
            SetButtonLabel(cancelButton, "Cancel");
            SetTextSizes(panel.transform, 28f);

            LocationPickerView locationPicker = panel.GetComponent<LocationPickerView>();
            if (locationPicker == null)
            {
                locationPicker = Undo.AddComponent<LocationPickerView>(panel);
            }
            Assign(locationPicker, "dropdown", locationDropdown);
            Assign(locationPicker, "multiSpaceController", multiSpaceController);

            TaskEditorView taskEditor = panel.GetComponent<TaskEditorView>();
            if (taskEditor == null)
            {
                taskEditor = Undo.AddComponent<TaskEditorView>(panel);
            }
            Assign(taskEditor, "taskNameInput", taskInput);
            Assign(taskEditor, "locationPicker", locationPicker);
            Assign(taskEditor, "saveButton", saveButton);
            Assign(taskEditor, "multiSpaceController", multiSpaceController);
            Assign(taskEditor, "dueDateInput", dueDateInput);
            Assign(taskEditor, "dueTimeInput", dueTimeInput);
            Assign(taskEditor, "placeInArButton", placeButton);
            Assign(taskEditor, "placementController", placementController);
            Assign(taskEditor, "cancelButton", cancelButton);
            Assign(taskEditor, "statusText", statusText);
            Assign(taskEditor, "editorRoot", panel);

            EditorSceneManager.MarkSceneDirty(panel.scene);
            Selection.activeGameObject = panel;
            Debug.Log(
                "Phase 3E Task Editor setup completed. Save the scene, then enter Play Mode.",
                panel);
        }

        private static T GetReference<T>(SerializedObject owner, string propertyName)
            where T : Object
        {
            return owner.FindProperty(propertyName)?.objectReferenceValue as T;
        }

        private static void Assign(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogError($"Property '{propertyName}' was not found on {target.GetType().Name}.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static TMP_Dropdown GetOrCreateDropdown(
            Transform parent,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find("LocationDropdown");
            if (existing != null && existing.TryGetComponent(out TMP_Dropdown dropdown))
            {
                return dropdown;
            }

            GameObject go = TMP_DefaultControls.CreateDropdown(resources);
            Undo.RegisterCreatedObjectUndo(go, "Create Location Dropdown");
            go.name = "LocationDropdown";
            SetParent(go, parent);
            return go.GetComponent<TMP_Dropdown>();
        }

        private static TMP_InputField GetOrCreateInput(
            Transform parent,
            string name,
            string placeholder,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            TMP_InputField input;
            if (existing != null && existing.TryGetComponent(out input))
            {
                SetInputPlaceholder(input, placeholder);
                return input;
            }

            GameObject go = TMP_DefaultControls.CreateInputField(resources);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            SetParent(go, parent);
            input = go.GetComponent<TMP_InputField>();
            SetInputPlaceholder(input, placeholder);
            return input;
        }

        private static Button GetOrCreateButton(
            Transform parent,
            string name,
            string label,
            TMP_DefaultControls.Resources resources)
        {
            Transform existing = parent.Find(name);
            Button button;
            if (existing != null && existing.TryGetComponent(out button))
            {
                SetButtonLabel(button, label);
                return button;
            }

            GameObject go = TMP_DefaultControls.CreateButton(resources);
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            go.name = name;
            SetParent(go, parent);
            button = go.GetComponent<Button>();
            SetButtonLabel(button, label);
            return button;
        }

        private static void SetParent(GameObject child, Transform parent)
        {
            Undo.SetTransformParent(child.transform, parent, "Parent Phase 3E UI");
            child.layer = parent.gameObject.layer;
            child.transform.localScale = Vector3.one;
            child.transform.localRotation = Quaternion.identity;
            foreach (Transform descendant in child.GetComponentsInChildren<Transform>(true))
            {
                descendant.gameObject.layer = parent.gameObject.layer;
            }
        }

        private static void ConfigurePanel(RectTransform rect)
        {
            Undo.RecordObject(rect, "Configure Task Editor Panel");
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 24f);
            rect.sizeDelta = new Vector2(-48f, 640f);
        }

        private static void ConfigureStretchRect(
            RectTransform rect,
            float left,
            float right,
            float bottom,
            float height)
        {
            Undo.RecordObject(rect, "Configure Phase 3E UI Rect");
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2((left - right) * 0.5f, bottom);
            rect.sizeDelta = new Vector2(-(left + right), height);
        }

        private static void ConfigureSplitRect(
            RectTransform rect,
            float leftOrAnchor,
            float rightOrAnchor,
            float bottom,
            float height)
        {
            Undo.RecordObject(rect, "Configure Phase 3E Split Rect");
            if (leftOrAnchor > 1f)
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(rightOrAnchor, 0f);
                rect.anchoredPosition = new Vector2(leftOrAnchor * 0.5f, bottom);
                rect.sizeDelta = new Vector2(-leftOrAnchor, height);
            }
            else
            {
                rect.anchorMin = new Vector2(leftOrAnchor, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.anchoredPosition = new Vector2(rightOrAnchor * 0.5f, bottom);
                rect.sizeDelta = new Vector2(rightOrAnchor, height);
            }
            rect.pivot = new Vector2(0.5f, 0f);
        }

        private static void SetInputPlaceholder(TMP_InputField input, string text)
        {
            if (input.placeholder is TMP_Text placeholder)
            {
                placeholder.text = text;
            }
        }

        private static void SetButtonLabel(Button button, string label)
        {
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
            }
        }

        private static void SetTextSizes(Transform root, float size)
        {
            foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.fontSize < size)
                {
                    text.fontSize = size;
                }
            }
        }

        private static TMP_DefaultControls.Resources GetStandardResources()
        {
            return new TMP_DefaultControls.Resources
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
}
#endif
