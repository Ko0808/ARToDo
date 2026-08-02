using UnityEngine;

namespace HanaLark.UI
{
    public sealed class MobileSafeAreaController : MonoBehaviour
    {
        [SerializeField] private RectTransform arPage;
        [SerializeField] private RectTransform tasksPage;
        [SerializeField] private RectTransform taskEditor;
        [SerializeField] private RectTransform bottomNavigation;
        [SerializeField] private float navigationHeight = 96f;
        [SerializeField] private float pageTopPadding = 8f;

        private Rect lastSafeArea;
        private Vector2Int lastScreen;

        private void Awake()
        {
            ResolveReferences();
            Apply();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea ||
                lastScreen.x != Screen.width ||
                lastScreen.y != Screen.height)
            {
                Apply();
            }
        }

        private void ResolveReferences()
        {
            arPage ??= transform.Find("ARPage") as RectTransform;
            tasksPage ??= transform.Find("TasksPage") as RectTransform;
            taskEditor ??= transform.Find("TaskEditorPanel") as RectTransform;
            bottomNavigation ??= transform.Find("BottomNavigation") as RectTransform;
        }

        private void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            lastSafeArea = Screen.safeArea;
            lastScreen = new Vector2Int(Screen.width, Screen.height);

            RectTransform canvasRect = transform as RectTransform;
            float logicalWidth = canvasRect != null ? canvasRect.rect.width : 540f;
            float logicalHeight = canvasRect != null ? canvasRect.rect.height : 960f;
            float bottomInset = Screen.safeArea.yMin / Screen.height * logicalHeight;
            float topInset =
                (Screen.height - Screen.safeArea.yMax) / Screen.height * logicalHeight;

            if (bottomNavigation != null)
            {
                bottomNavigation.anchorMin = Vector2.zero;
                bottomNavigation.anchorMax = new Vector2(1f, 0f);
                bottomNavigation.pivot = new Vector2(.5f, 0f);
                bottomNavigation.anchoredPosition = new Vector2(0f, bottomInset);
                bottomNavigation.sizeDelta = new Vector2(0f, navigationHeight);
            }

            ConfigurePage(arPage, bottomInset, topInset);
            ConfigurePage(tasksPage, bottomInset, topInset);
            if (taskEditor != null)
            {
                taskEditor.anchorMin = Vector2.zero;
                taskEditor.anchorMax = Vector2.one;
                taskEditor.offsetMin =
                    new Vector2(12f, bottomInset + navigationHeight + 12f);
                taskEditor.offsetMax =
                    new Vector2(-12f, -(topInset + pageTopPadding + 8f));
            }
        }

        private void ConfigurePage(
            RectTransform page,
            float bottomInset,
            float topInset)
        {
            if (page == null) return;
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            page.offsetMin =
                new Vector2(0f, bottomInset + navigationHeight);
            page.offsetMax = new Vector2(0f, -(topInset + pageTopPadding));
        }
    }
}
