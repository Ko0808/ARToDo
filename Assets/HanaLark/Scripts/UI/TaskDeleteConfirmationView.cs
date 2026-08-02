using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HanaLark.UI
{
    public sealed class TaskDeleteConfirmationView : MonoBehaviour
    {
        [SerializeField] private GameObject dialogRoot;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button cancelButton;
        private Action confirmed;

        private void Awake()
        {
            if (deleteButton != null) deleteButton.onClick.AddListener(Confirm);
            if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
        }

        private void OnDestroy()
        {
            if (deleteButton != null) deleteButton.onClick.RemoveListener(Confirm);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Hide);
        }

        public void Show(string taskName, Action onConfirmed)
        {
            confirmed = onConfirmed;
            if (messageText != null)
                messageText.text = $"Delete \"{taskName}\"?\nThis cannot be undone.";
            if (dialogRoot != null)
            {
                dialogRoot.SetActive(true);
                dialogRoot.transform.SetAsLastSibling();
            }
        }

        public void Hide()
        {
            confirmed = null;
            if (dialogRoot != null) dialogRoot.SetActive(false);
        }

        private void Confirm()
        {
            Action callback = confirmed;
            Hide();
            callback?.Invoke();
        }
    }
}
