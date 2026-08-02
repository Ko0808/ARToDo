using System;
using System.Collections.Generic;
using UnityEngine;

namespace HanaLark.Data
{
    [Serializable]
    public sealed class HanaLarkSaveData
    {
        public const int CurrentSchemaVersion = 2;

        [SerializeField] private int schemaVersion = CurrentSchemaVersion;
        [SerializeField] private List<SpaceData> spaces = new();

        public int SchemaVersion => schemaVersion;
        public IReadOnlyList<SpaceData> Spaces => spaces;

        internal List<SpaceData> MutableSpaces
        {
            get
            {
                spaces ??= new List<SpaceData>();
                return spaces;
            }
        }

        public static HanaLarkSaveData CreateEmpty()
        {
            return new HanaLarkSaveData
            {
                schemaVersion = CurrentSchemaVersion,
                spaces = new List<SpaceData>()
            };
        }

        internal void NormalizeAfterLoad()
        {
            spaces ??= new List<SpaceData>();
            foreach (SpaceData space in spaces)
            {
                space?.EnsureValidCollections();
            }
        }

        internal void SetSchemaVersion(int value)
        {
            schemaVersion = value;
        }
    }
}
