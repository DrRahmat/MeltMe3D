using UnityEngine;

namespace MeltMe.Environment
{
    [RequireComponent(typeof(Collider))]
    public sealed class FrostPickup : MonoBehaviour
    {
        [SerializeField] private float restoreAmount = 0.24f;
        [SerializeField] private float spinSpeed = 110f;
        [SerializeField] private float bobHeight = 0.14f;
        [SerializeField] private float bobSpeed = 3.2f;

        private Vector3 _basePos;
        private bool _collected;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected)
                return;

            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            float offsetY = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = _basePos + Vector3.up * offsetY;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected)
                return;
            if (!other.TryGetComponent<Player.IceMeltSystem>(out var melt))
                return;

            _collected = true;
            melt.RestoreFrost(restoreAmount);
            gameObject.SetActive(false);
        }
    }
}
