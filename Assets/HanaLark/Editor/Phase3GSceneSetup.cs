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
    public static class Phase3GSceneSetup
    {
        [MenuItem("HanaLark/Setup Phase 3G AR Placement")]
        public static void Setup()
        {
            GlobalTaskListView listView = Object.FindFirstObjectByType<GlobalTaskListView>(
                FindObjectsInactive.Include);
            AppNavigationController navigation =
                Object.FindFirstObjectByType<AppNavigationController>(
                    FindObjectsInactive.Include);
            TaskPlacementController placement =
                Object.FindFirstObjectByType<TaskPlacementController>(
                    FindObjectsInactive.Include);
            if (listView == null || navigation == null || placement == null)
            {
                Debug.LogError(
                    "Run 'HanaLark/Setup Phase 3F Tasks Page' first, then retry Phase 3G.");
                return;
            }

            Transform tasksPage = listView.transform;
            Transform templateTransform = tasksPage.Find(
                "TaskScrollView/Viewport/Content/TaskListItemTemplate");
            if (templateTransform == null ||
                !templateTransform.TryGetComponent(out GlobalTaskListItemView itemView))
            {
                Debug.LogError("TaskListItemTemplate was not found. Run Phase 3F setup again.");
                return;
            }

            TMP_DefaultControls.Resources resources = Resources();
            Button placementButton = GetOrCreateButton(
                templateTransform, "PlacementButton", "Place in AR", resources);
            RectTransform placementRect = placementButton.GetComponent<RectTransform>();
            AnchorRight(placementRect, -20, -156, 154, 56);

            LayoutElement itemLayout = templateTransform.GetComponent<LayoutElement>();
            if (itemLayout != null)
            {
                itemLayout.minHeight = 244;
                itemLayout.preferredHeight = 244;
            }

            Transform completion = templateTransform.Find("CompletionButton");
            Transform delete = templateTransform.Find("DeleteButton");
            if (completion != null)
                AnchorRight(completion.GetComponent<RectTransform>(), -20, -20, 154, 56);
            if (delete != null)
                AnchorRight(delete.GetComponent<RectTransform>(), -20, -88, 154, 52);

            Assign(itemView, "placementButton", placementButton);
            Assign(
                itemView,
                "placementButtonText",
                placementButton.GetComponentInChildren<TMP_Text>(true));

            Transform canvas = tasksPage.parent;
            Transform arPage = canvas.Find("ARPage");
            Transform bottomNavigation = canvas.Find("BottomNavigation");
            if (arPage == null || bottomNavigation == null)
            {
                Debug.LogError("ARPage or BottomNavigation is missing. Run Phase 3F setup again.");
                return;
            }

            GameObject banner = GetOrCreatePanel(
                arPage, "PlacementBanner", new Color(0.08f, 0.10f, 0.14f, 0.96f));
            RectTransform bannerRect = banner.GetComponent<RectTransform>();
            bannerRect.anchorMin = new Vector2(0, 1);
            bannerRect.anchorMax = new Vector2(1, 1);
            bannerRect.pivot = new Vector2(.5f, 1);
            bannerRect.anchoredPosition = new Vector2(0, -24);
            bannerRect.sizeDelta = new Vector2(-40, 170);

            TMP_Text message = GetOrCreateText(
                banner.transform,
                "Message",
                "Scan the selected location marker, then tap it to place the task.",
                resources);
            Stretch(message.rectTransform, 22, 178, 18, 18);
            message.fontSize = 26;
            message.alignment = TextAlignmentOptions.MidlineLeft;
            message.textWrappingMode = TextWrappingModes.Normal;

            Button cancel = GetOrCreateButton(
                banner.transform, "CancelPlacementButton", "Cancel", resources);
            AnchorRight(cancel.GetComponent<RectTransform>(), -18, -54, 142, 62);

            ArPlacementCoordinator coordinator =
                bottomNavigation.GetComponent<ArPlacementCoordinator>();
            if (coordinator == null)
                coordinator = Undo.AddComponent<ArPlacementCoordinator>(
                    bottomNavigation.gameObject);
            Assign(coordinator, "taskListView", listView);
            Assign(coordinator, "placementController", placement);
            Assign(coordinator, "navigationController", navigation);
            Assign(coordinator, "bannerRoot", banner);
            Assign(coordinator, "messageText", message);
            Assign(coordinator, "cancelButton", cancel);

            banner.SetActive(false);
            EditorSceneManager.MarkSceneDirty(tasksPage.gameObject.scene);
            Selection.activeGameObject = banner;
            Debug.Log(
                "Phase 3G AR placement setup completed. Save the scene, then enter Play Mode.",
                banner);
        }

        private static GameObject GetOrCreatePanel(
            Transform parent, string name, Color color)
        {
            Transform existing = parent.Find(name);
            if (existing != null)
            {
                existing.GetComponent<Image>().color = color;
                return existing.gameObject;
            }
            GameObject go = new(
                name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");
            Parent(go, parent);
            go.GetComponent<Image>().color = color;
            return go;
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
            go.name = name;
            Parent(go, parent);
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = value;
            return text;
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
                button.GetComponentInChildren<TMP_Text>(true).text = label;
                return button;
            }
            GameObject go = TMP_DefaultControls.CreateButton(resources);
            go.name = name;
            Parent(go, parent);
            button = go.GetComponent<Button>();
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.text = label;
            text.fontSize = 24;
            return button;
        }

        private static void Parent(GameObject go, Transform parent)
        {
            Undo.SetTransformParent(go.transform, parent, "Parent Phase 3G UI");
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

        private static void Assign(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void AnchorRight(
            RectTransform rect, float right, float top, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(right, top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(
            RectTransform rect, float left, float right, float bottom, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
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
    }
}
#endif
