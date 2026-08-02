using System;
using UnityEngine;

namespace HanaLark.Data
{
    [Serializable]
    public struct SerializableVector3
    {
        public float x;
        public float y;
        public float z;

        public SerializableVector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public SerializableVector3(Vector3 value)
            : this(value.x, value.y, value.z)
        {
        }

        public Vector3 ToVector3()
        {
            return new Vector3(x, y, z);
        }
    }
}
