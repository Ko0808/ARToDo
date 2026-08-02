using HanaLark.Data;

namespace HanaLark.Persistence
{
    public static class SaveDataMigrator
    {
        public static bool TryMigrate(
            HanaLarkSaveData data,
            out bool wasMigrated,
            out string errorMessage)
        {
            wasMigrated = false;
            errorMessage = string.Empty;

            if (data == null)
            {
                errorMessage = "Save data is null.";
                return false;
            }

            data.NormalizeAfterLoad();

            if (data.SchemaVersion > HanaLarkSaveData.CurrentSchemaVersion)
            {
                errorMessage =
                    $"Save schema {data.SchemaVersion} is newer than supported schema " +
                    $"{HanaLarkSaveData.CurrentSchemaVersion}.";
                return false;
            }

            if (data.SchemaVersion < 1)
            {
                errorMessage = $"Save schema {data.SchemaVersion} is not supported.";
                return false;
            }

            while (data.SchemaVersion < HanaLarkSaveData.CurrentSchemaVersion)
            {
                switch (data.SchemaVersion)
                {
                    case 1:
                        MigrateVersion1ToVersion2(data);
                        wasMigrated = true;
                        break;
                    default:
                        errorMessage = $"No migration exists for schema {data.SchemaVersion}.";
                        return false;
                }
            }

            data.NormalizeAfterLoad();
            return true;
        }

        private static void MigrateVersion1ToVersion2(HanaLarkSaveData data)
        {
            foreach (SpaceData space in data.MutableSpaces)
            {
                if (space == null)
                {
                    continue;
                }

                foreach (TaskData task in space.MutableTasks)
                {
                    task?.MigrateFromSchemaVersion1();
                }
            }

            data.SetSchemaVersion(2);
        }
    }
}
