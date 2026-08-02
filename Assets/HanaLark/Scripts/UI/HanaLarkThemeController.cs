using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class HanaLarkThemeController : MonoBehaviour
    {
        private void Awake() => Apply();

        [ContextMenu("Apply HanaLark Theme")]
        public void Apply()
        {
            Transform tasks = transform.Find("TasksPage");
            Transform editor = transform.Find("TaskEditorPanel");
            Transform navigation = transform.Find("BottomNavigation");
            Transform ar = transform.Find("ARPage");

            StyleTasksPage(tasks);
            StyleEditor(editor);
            StyleNavigation(navigation);
            StyleArPage(ar);
        }

        private static void StyleTasksPage(Transform page)
        {
            if (page == null) return;
            SetImage(page, HanaLarkTheme.Background);
            StyleText(page.Find("TasksHeading"), HanaLarkTheme.PrimaryText, 38f, FontStyles.Bold);
            HanaLarkTheme.StyleDropdown(
                page.Find("TaskFilterDropdown")?.GetComponent<TMP_Dropdown>());
            HanaLarkTheme.StyleButton(
                page.Find("AddTaskButton")?.GetComponent<Button>(),
                HanaLarkTheme.Accent,
                HanaLarkTheme.Background,
                26f);

            Transform scroll = page.Find("TaskScrollView");
            SetImage(scroll, new Color(0f, 0f, 0f, 0f));
            StyleText(page.Find("EmptyState"), HanaLarkTheme.MutedText, 24f);
        }

        private static void StyleEditor(Transform editor)
        {
            if (editor == null) return;
            SetImage(editor, HanaLarkTheme.Background);
            foreach (TMP_InputField input in
                     editor.GetComponentsInChildren<TMP_InputField>(true))
                HanaLarkTheme.StyleInput(input);
            foreach (TMP_Dropdown dropdown in
                     editor.GetComponentsInChildren<TMP_Dropdown>(true))
                HanaLarkTheme.StyleDropdown(dropdown);

            Transform save = editor.Find("SaveTaskButton");
            HanaLarkTheme.StyleButton(
                save?.GetComponent<Button>(),
                HanaLarkTheme.Accent,
                HanaLarkTheme.Background,
                25f);
            HanaLarkTheme.StyleButton(
                FindButton(editor, "PlaceInARButton", "PlacementButton"),
                HanaLarkTheme.SurfaceRaised,
                HanaLarkTheme.PrimaryText,
                24f);
            HanaLarkTheme.StyleButton(
                FindButton(editor, "CancelButton"),
                HanaLarkTheme.Surface,
                HanaLarkTheme.SecondaryText,
                23f);
            StyleText(editor.Find("EditorTitle"), HanaLarkTheme.PrimaryText, 34f, FontStyles.Bold);
        }

        private static void StyleNavigation(Transform navigation)
        {
            if (navigation == null) return;
            SetImage(navigation, HanaLarkTheme.Surface);
            HanaLarkTheme.StyleButton(
                navigation.Find("ARButton")?.GetComponent<Button>(),
                HanaLarkTheme.Surface,
                HanaLarkTheme.SecondaryText,
                22f);
            HanaLarkTheme.StyleButton(
                navigation.Find("TasksButton")?.GetComponent<Button>(),
                HanaLarkTheme.Surface,
                HanaLarkTheme.SecondaryText,
                22f);
        }

        private static void StyleArPage(Transform ar)
        {
            if (ar == null) return;
            StyleText(ar.Find("ARHeader/Title"), HanaLarkTheme.PrimaryText, 30f, FontStyles.Bold);
            StyleText(ar.Find("ARHeader/Subtitle"), HanaLarkTheme.SecondaryText, 20f);
            Transform status = ar.Find("RecognitionStatusText");
            if (status != null)
            {
                StyleText(status, HanaLarkTheme.PrimaryText, 22f, FontStyles.Bold);
                foreach (Graphic graphic in status.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
            }
        }

        private static Button FindButton(Transform root, params string[] names)
        {
            foreach (string name in names)
            {
                Transform direct = root.Find(name);
                if (direct != null && direct.TryGetComponent(out Button button))
                    return button;
            }
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                foreach (string name in names)
                    if (button.name == name) return button;
            }
            return null;
        }

        private static void SetImage(Transform target, Color color)
        {
            if (target != null && target.TryGetComponent(out Image image))
                image.color = color;
        }

        private static void StyleText(
            Transform target,
            Color color,
            float size,
            FontStyles style = FontStyles.Normal)
        {
            if (target == null || !target.TryGetComponent(out TMP_Text text)) return;
            text.color = color;
            text.fontSize = size;
            text.fontStyle = style;
        }
    }
}
