using UnityEngine;

namespace MeltMe.Player
{
    public sealed class CinematicCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 6.2f, -6.8f);
        [SerializeField] private float lookHeightOffset = 0.35f;

        [Header("Smoothing & Look-Ahead")]
        [SerializeField] private float positionSmoothTime = 0.16f;
        [SerializeField] private float lookAheadAmount = 1.6f;
        [SerializeField] private float rotationLerpSpeed = 8.0f;

        [Header("Cinematic Orbit (Menu / Victory)")]
        [SerializeField] private float orbitRadius = 4.5f;
        [SerializeField] private float orbitHeight = 2.6f;
        [SerializeField] private float orbitSpeed = 24f;

        private Vector3 _smoothVelocity;
        private float _shakeAmplitude;
        private float _shakeDuration;
        private float _orbitAngle;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void AddShake(float amplitude, float duration)
        {
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            var state = Core.GameManager.Instance != null ? Core.GameManager.Instance.CurrentState : Core.GameState.Playing;

            if (state == Core.GameState.MainMenu || state == Core.GameState.Victory)
            {
                _orbitAngle += Time.unscaledDeltaTime * orbitSpeed;
                float rad = _orbitAngle * Mathf.Deg2Rad;
                Vector3 orbitPos = target.position + new Vector3(Mathf.Sin(rad) * orbitRadius, orbitHeight, Mathf.Cos(rad) * orbitRadius);
                transform.position = Vector3.Lerp(transform.position, orbitPos, Time.unscaledDeltaTime * 3.5f);
                Quaternion orbitRot = Quaternion.LookRotation((target.position + Vector3.up * 0.3f) - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, orbitRot, Time.unscaledDeltaTime * 5f);
                return;
            }

            Vector3 velocityAhead = Vector3.zero;
            if (target.TryGetComponent<Rigidbody>(out var rb))
            {
                Vector3 flat = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                velocityAhead = Vector3.ClampMagnitude(flat * 0.16f, lookAheadAmount);
            }

            Vector3 desiredPos = target.position + followOffset + velocityAhead;
            Vector3 smoothedPos = Vector3.SmoothDamp(transform.position, desiredPos, ref _smoothVelocity, positionSmoothTime);

            if (_shakeDuration > 0f)
            {
                _shakeDuration -= Time.deltaTime;
                smoothedPos += Random.insideUnitSphere * _shakeAmplitude;
                _shakeAmplitude = Mathf.Lerp(_shakeAmplitude, 0f, Time.deltaTime * 10f);
            }

            transform.position = smoothedPos;
            Vector3 lookTarget = target.position + Vector3.up * lookHeightOffset + velocityAhead * 0.4f;
            Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * rotationLerpSpeed);
        }
    }
}
