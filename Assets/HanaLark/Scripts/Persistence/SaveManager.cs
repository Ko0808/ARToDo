using System;
using HanaLark.Data;
using UnityEngine;

namespace HanaLark.Persistence
{
    public sealed class SaveManager : MonoBehaviour
    {
        public const string DefaultSaveKey = "hanalark.save.v1";
        private const string MigrationBackupSuffix = ".backup.schema1";

        [SerializeField] private string saveKey = DefaultSaveKey;
        [SerializeField] private bool prettyPrintInEditor = true;

        private HanaLarkSaveData currentData;
        private bool saveBlockedByLoadError;

        public HanaLarkSaveData CurrentData => currentData;
        public bool HasLoadError => saveBlockedByLoadError;

        public HanaLarkSaveData Load()
        {
            string json = PlayerPrefs.GetString(saveKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
            {
                saveBlockedByLoadError = false;
                currentData = HanaLarkSaveData.CreateEmpty();
                return currentData;
            }

            try
            {
                HanaLarkSaveData loadedData = JsonUtility.FromJson<HanaLarkSaveData>(json);
                if (!SaveDataMigrator.TryMigrate(
                        loadedData,
                        out bool wasMigrated,
                        out string migrationError))
                {
                    Debug.LogWarning(
                        "HanaLark save data could not be migrated. The original save will not " +
                        $"be overwritten. {migrationError}",
                        this);
                    saveBlockedByLoadError = true;
                    currentData = HanaLarkSaveData.CreateEmpty();
                    return currentData;
                }

                saveBlockedByLoadError = false;
                currentData = loadedData;

                if (wasMigrated)
                {
                    PlayerPrefs.SetString(saveKey + MigrationBackupSuffix, json);
                    Save(currentData);
                    Debug.Log(
                        $"Migrated HanaLark save data to schema {currentData.SchemaVersion}.",
                        this);
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "Failed to load HanaLark save data. The original save will not be " +
                    $"overwritten. {exception.Message}",
                    this);
                saveBlockedByLoadError = true;
                currentData = HanaLarkSaveData.CreateEmpty();
            }

            return currentData;
        }

        public void Save(HanaLarkSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            if (saveBlockedByLoadError)
            {
                Debug.LogError(
                    "Saving is blocked because the existing HanaLark save could not be loaded. " +
                    "Delete the invalid save data explicitly before creating a new save.",
                    this);
                return;
            }

#if UNITY_EDITOR
            bool prettyPrint = prettyPrintInEditor;
#else
            bool prettyPrint = false;
#endif
            string json = JsonUtility.ToJson(data, prettyPrint);
            PlayerPrefs.SetString(saveKey, json);
            PlayerPrefs.Save();
            currentData = data;
        }

        [ContextMenu("Delete HanaLark Save Data")]
        public void DeleteSaveData()
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.DeleteKey(saveKey + MigrationBackupSuffix);
            PlayerPrefs.Save();
            saveBlockedByLoadError = false;
            currentData = HanaLarkSaveData.CreateEmpty();
            Debug.Log("HanaLark save data was deleted.", this);
        }

        [ContextMenu("Log HanaLark Save Data")]
        public void LogSaveData()
        {
            HanaLarkSaveData data = currentData ?? Load();
            Debug.Log(JsonUtility.ToJson(data, true), this);
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused && currentData != null)
            {
                Save(currentData);
            }
        }

        private void OnApplicationQuit()
        {
            if (currentData != null)
            {
                Save(currentData);
            }
        }
    }
}
