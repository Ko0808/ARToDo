using UnityEngine;

namespace HanaLark.UI
{
    public sealed class TaskEditCoordinator : MonoBehaviour
    {
        [SerializeField] private GlobalTaskListView taskList;
        [SerializeField] private AppNavigationController navigation;
        [SerializeField] private TaskEditorView editor;

        private void Awake()
        {
            if (taskList != null) taskList.EditRequested += Edit;
        }

        private void OnDestroy()
        {
            if (taskList != null) taskList.EditRequested -= Edit;
        }

        private void Edit(string taskId)
        {
            navigation?.OpenTaskEditorForEdit(taskId);
        }
    }
}
