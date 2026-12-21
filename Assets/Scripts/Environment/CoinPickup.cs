using UnityEngine;

namespace MeltMe.Environment
{
    [RequireComponent(typeof(Collider))]
    public sealed class CoinPickup : MonoBehaviour
    {
        [SerializeField] private int coinValue = 5;
        [SerializeField] private float spinSpeed = 180f;

        private bool _collected;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Update()
        {
            if (!_collected)
                transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected)
                return;
            if (!other.GetComponent<Player.IceCubeController>())
                return;

            _collected = true;
            Core.GameManager.Instance?.AddCoins(coinValue);
            gameObject.SetActive(false);
        }
    }
}
