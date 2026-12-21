using UnityEngine;

namespace MeltMe.Environment
{
    public sealed class HazardObstacle : MonoBehaviour
    {
        [Header("Patrol Motion")]
        [SerializeField] private Vector3 moveOffset = new Vector3(2.4f, 0f, 0f);
        [SerializeField] private float moveSpeed = 1.8f;
        [SerializeField] private float spinSpeed = 0f;

        [Header("Impact Penalty")]
        [SerializeField] private float knockbackForce = 7.5f;
        [SerializeField] private float meltShockAmount = 0.12f;

        private Vector3 _origin;

        private void Awake()
        {
            _origin = transform.position;
        }

        private void Update()
        {
            if (moveOffset.sqrMagnitude > 0.001f)
            {
                float ping = Mathf.Sin(Time.time * moveSpeed);
                transform.position = _origin + moveOffset * ping;
            }
            if (Mathf.Abs(spinSpeed) > 0.01f)
            {
                transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!collision.gameObject.TryGetComponent<Player.IceCubeController>(out var controller))
                return;

            Vector3 dir = (collision.transform.position - transform.position);
            dir.y = 0.35f;
            controller.ApplyKnockback(dir.normalized * knockbackForce);

            if (collision.gameObject.TryGetComponent<Player.IceMeltSystem>(out var melt))
                melt.ApplyInstantMeltShock(meltShockAmount);
        }
    }
}
