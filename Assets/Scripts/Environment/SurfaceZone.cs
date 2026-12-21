using UnityEngine;

namespace MeltMe.Environment
{
    public enum SurfaceKind
    {
        Normal = 0,
        Slippery = 1,   // butter / soap / wet tile
        Grippy = 2,     // leather / towel
        SpeedBoost = 3, // cold slide strip
        Cooling = 4     // AC vent / ice pad
    }

    [RequireComponent(typeof(Collider))]
    public sealed class SurfaceZone : MonoBehaviour
    {
        [SerializeField] private SurfaceKind kind = SurfaceKind.Slippery;
        [SerializeField] private float dragMultiplier = 0.45f;
        [SerializeField] private float boostForce = 18f;
        [SerializeField] private float coolingRestorePerSecond = 0.08f;

        public SurfaceKind Kind => kind;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent<Player.IceCubeController>(out var controller))
            {
                switch (kind)
                {
                    case SurfaceKind.Slippery:
                        controller.SetSurfaceDragMultiplier(Mathf.Min(dragMultiplier, 0.55f));
                        break;
                    case SurfaceKind.Grippy:
                        controller.SetSurfaceDragMultiplier(Mathf.Max(dragMultiplier, 1.85f));
                        break;
                    case SurfaceKind.SpeedBoost:
                        controller.SetSurfaceDragMultiplier(0.4f);
                        controller.Body.AddForce(transform.forward * boostForce, ForceMode.Acceleration);
                        break;
                    case SurfaceKind.Cooling:
                        controller.SetSurfaceDragMultiplier(0.85f);
                        break;
                }
            }

            if (kind == SurfaceKind.Cooling && other.TryGetComponent<Player.IceMeltSystem>(out var melt))
            {
                melt.RestoreFrost(coolingRestorePerSecond * Time.deltaTime, silent: true);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<Player.IceCubeController>(out var controller))
                controller.SetSurfaceDragMultiplier(1.0f);
        }
    }
}
