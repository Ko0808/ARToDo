using System.Collections.Generic;
using HanaLark.AR;
using TMPro;
using UnityEngine;

namespace HanaLark.UI
{
    public sealed class RecognitionStatusView : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private List<ImageTargetContext> imageTargets = new();
        [SerializeField] private bool findTargetsAutomatically = true;
        [SerializeField] private string scanningMessage = "Scan an image target";
        [SerializeField] private string recognizedFormat = "Location: {0}";

        private ImageTargetContext activeTarget;

        private void Awake()
        {
            if (statusText == null) statusText = GetComponent<TMP_Text>();
            if (findTargetsAutomatically)
                imageTargets = new List<ImageTargetContext>(
                    FindObjectsByType<ImageTargetContext>(FindObjectsSortMode.None));
        }

        private void OnEnable()
        {
            SubscribeToTargets();
            RefreshFromCurrentState();
        }

        private void OnDisable()
        {
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleRecognized;
                context.Lost -= HandleLost;
            }
        }

        private void SubscribeToTargets()
        {
            foreach (ImageTargetContext context in imageTargets)
            {
                if (context == null) continue;
                context.Recognized -= HandleRecognized;
                context.Recognized += HandleRecognized;
                context.Lost -= HandleLost;
                context.Lost += HandleLost;
            }
        }

        private void RefreshFromCurrentState()
        {
            activeTarget = null;
            foreach (ImageTargetContext context in imageTargets)
                if (context != null && context.IsRecognized) activeTarget = context;
            RefreshText();
        }

        private void HandleRecognized(ImageTargetContext context)
        {
            activeTarget = context;
            RefreshText();
        }

        private void HandleLost(ImageTargetContext context)
        {
            if (activeTarget != context) return;
            activeTarget = null;

            foreach (ImageTargetContext candidate in imageTargets)
            {
                if (candidate == null || !candidate.IsRecognized) continue;
                activeTarget = candidate;
                break;
            }

            RefreshText();
        }

        private void RefreshText()
        {
            if (statusText == null) return;
            if (activeTarget == null)
            {
                statusText.text = scanningMessage;
                return;
            }

            string displayName = string.IsNullOrWhiteSpace(activeTarget.DefaultSpaceName)
                ? activeTarget.ResolveTargetName()
                : activeTarget.DefaultSpaceName;
            statusText.text = string.Format(recognizedFormat, displayName);
        }
    }
}
