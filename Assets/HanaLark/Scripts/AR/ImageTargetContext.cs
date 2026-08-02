using System;
using HanaLark.UI;
using UnityEngine;
using Vuforia;

namespace HanaLark.AR
{
    [RequireComponent(typeof(ObserverBehaviour))]
    public sealed class ImageTargetContext : MonoBehaviour
    {
        [SerializeField] private string targetName;
        [SerializeField] private string defaultSpaceName = "New Space";
        [SerializeField] private TaskPinFactory taskPinFactory;

        private DefaultObserverEventHandler observerEventHandler;
        private ObserverBehaviour observerBehaviour;

        public string TargetName => targetName;
        public string DefaultSpaceName => defaultSpaceName;
        public TaskPinFactory TaskPinFactory => taskPinFactory;
        public bool IsRecognized { get; private set; }

        public event Action<ImageTargetContext> Recognized;
        public event Action<ImageTargetContext> Lost;

        private void Awake()
        {
            observerBehaviour = GetComponent<ObserverBehaviour>();
            ResolveTargetName();
            observerEventHandler = GetComponent<DefaultObserverEventHandler>();
            if (taskPinFactory == null) taskPinFactory = GetComponent<TaskPinFactory>();
        }

        public string ResolveTargetName()
        {
            if (!string.IsNullOrWhiteSpace(targetName)) return targetName;
            if (observerBehaviour == null) observerBehaviour = GetComponent<ObserverBehaviour>();
            if (!string.IsNullOrWhiteSpace(observerBehaviour.TargetName))
                targetName = observerBehaviour.TargetName;
            return targetName;
        }

        private void OnEnable()
        {
            if (observerEventHandler == null)
                observerEventHandler = GetComponent<DefaultObserverEventHandler>();

            if (observerEventHandler == null)
            {
                Debug.LogError("ImageTargetContext requires DefaultObserverEventHandler.", this);
                return;
            }

            observerEventHandler.OnTargetFound.AddListener(HandleFound);
            observerEventHandler.OnTargetLost.AddListener(HandleLost);
        }

        private void OnDisable()
        {
            if (observerEventHandler == null) return;
            observerEventHandler.OnTargetFound.RemoveListener(HandleFound);
            observerEventHandler.OnTargetLost.RemoveListener(HandleLost);
        }

        private void HandleFound()
        {
            ResolveTargetName();
            IsRecognized = true;
            Recognized?.Invoke(this);
        }

        private void HandleLost()
        {
            IsRecognized = false;
            Lost?.Invoke(this);
        }
    }
}
