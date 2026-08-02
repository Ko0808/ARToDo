using UnityEngine;

namespace HanaLark.AR
{
    [RequireComponent(typeof(Collider))]
    public sealed class PlacementSurface : MonoBehaviour
    {
        [SerializeField] private ImageTargetContext targetContext;

        public ImageTargetContext TargetContext => targetContext;

        private void Awake()
        {
            if (targetContext == null)
            {
                targetContext = GetComponentInParent<ImageTargetContext>();
            }
        }
    }
}
