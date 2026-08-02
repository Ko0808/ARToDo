using System;
using System.Collections.Generic;
using HanaLark.AR;
using HanaLark.Data;
using TMPro;
using UnityEngine;

namespace HanaLark.UI
{
    public sealed class LocationPickerView : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown dropdown;
        [SerializeField] private TMP_Text emptyStateText;
        [SerializeField] private MultiSpaceController multiSpaceController;
        [SerializeField] private bool preferRecognizedLocation = true;

        private readonly List<string> spaceIds = new();
        private string preferredSpaceId = string.Empty;

        public event Action<string> SelectionChanged;
        public string SelectedSpaceId { get; private set; } = string.Empty;
        public bool HasLocations => spaceIds.Count > 0;

        private void Awake()
        {
            if (dropdown == null)
            {
                dropdown = GetComponent<TMP_Dropdown>();
            }
            if (multiSpaceController == null)
            {
                multiSpaceController = FindFirstObjectByType<MultiSpaceController>();
            }

            if (dropdown == null || multiSpaceController == null)
            {
                Debug.LogError("LocationPickerView references are incomplete.", this);
                enabled = false;
                return;
            }

            dropdown.onValueChanged.AddListener(HandleDropdownChanged);
        }

        private void OnEnable()
        {
            if (multiSpaceController != null)
            {
                multiSpaceController.SpacesChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (multiSpaceController != null)
            {
                multiSpaceController.SpacesChanged -= Refresh;
            }
        }

        private void OnDestroy()
        {
            if (dropdown != null)
            {
                dropdown.onValueChanged.RemoveListener(HandleDropdownChanged);
            }
        }

        public void SetPreferredSpace(string spaceId)
        {
            preferredSpaceId = spaceId ?? string.Empty;
            SelectSpace(preferredSpaceId);
        }

        public bool SelectSpace(string spaceId)
        {
            int index = spaceIds.IndexOf(spaceId);
            if (index < 0 || dropdown == null)
            {
                return false;
            }

            dropdown.SetValueWithoutNotify(index);
            ApplySelection(index, notify: true);
            return true;
        }

        public void SetInteractable(bool interactable)
        {
            if (dropdown != null)
            {
                dropdown.interactable = interactable && HasLocations;
            }
        }

        public void Refresh()
        {
            if (dropdown == null || multiSpaceController == null)
            {
                return;
            }

            string previousSelection = SelectedSpaceId;
            List<SpaceData> spaces = new(multiSpaceController.GetAllSpaces());
            spaces.RemoveAll(space => space == null);
            spaces.Sort((left, right) => string.Compare(
                left.DisplayName,
                right.DisplayName,
                StringComparison.OrdinalIgnoreCase));

            spaceIds.Clear();
            List<TMP_Dropdown.OptionData> options = new();
            foreach (SpaceData space in spaces)
            {
                spaceIds.Add(space.SpaceId);
                options.Add(new TMP_Dropdown.OptionData(
                    string.IsNullOrWhiteSpace(space.DisplayName)
                        ? "Unnamed location"
                        : space.DisplayName));
            }

            dropdown.ClearOptions();
            dropdown.AddOptions(options);
            dropdown.interactable = spaceIds.Count > 0;

            if (spaceIds.Count == 0)
            {
                SelectedSpaceId = string.Empty;
                SetEmptyState("No locations available");
                SelectionChanged?.Invoke(string.Empty);
                return;
            }

            SetEmptyState(string.Empty);
            string desiredSpaceId = preferredSpaceId;
            if (string.IsNullOrWhiteSpace(desiredSpaceId) && preferRecognizedLocation)
            {
                desiredSpaceId = multiSpaceController.GetRecognizedSpaceId();
            }
            if (string.IsNullOrWhiteSpace(desiredSpaceId))
            {
                desiredSpaceId = previousSelection;
            }

            int selectedIndex = spaceIds.IndexOf(desiredSpaceId);
            if (selectedIndex < 0)
            {
                selectedIndex = 0;
            }

            dropdown.SetValueWithoutNotify(selectedIndex);
            ApplySelection(selectedIndex, notify: true);
        }

        private void HandleDropdownChanged(int index)
        {
            preferredSpaceId = string.Empty;
            ApplySelection(index, notify: true);
        }

        private void ApplySelection(int index, bool notify)
        {
            string nextSpaceId = index >= 0 && index < spaceIds.Count
                ? spaceIds[index]
                : string.Empty;
            bool changed = nextSpaceId != SelectedSpaceId;
            SelectedSpaceId = nextSpaceId;
            if (notify && (changed || !string.IsNullOrEmpty(nextSpaceId)))
            {
                SelectionChanged?.Invoke(nextSpaceId);
            }
        }

        private void SetEmptyState(string message)
        {
            if (emptyStateText == null)
            {
                return;
            }

            emptyStateText.text = message;
            emptyStateText.gameObject.SetActive(!string.IsNullOrEmpty(message));
        }
    }
}
