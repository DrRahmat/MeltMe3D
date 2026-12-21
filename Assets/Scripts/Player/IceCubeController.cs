using UnityEngine;

namespace MeltMe.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class IceCubeController : MonoBehaviour
    {
        [Header("Sliding Physics")]
        [SerializeField] private float acceleration = 28f;
        [SerializeField] private float maxSpeed = 11.5f;
        [SerializeField] private float dragOnIce = 1.6f;
        [SerializeField] private float brakingDrag = 3.2f;
        [SerializeField] private float steerResponsiveness = 12f;

        [Header("Touch Controls (One-Finger Drag Joystick)")]
        [SerializeField] private float touchDeadZonePixels = 10f;
        [SerializeField] private float touchFullRangePixels = 120f;

        [Header("Impact & Fall Safety")]
        [SerializeField] private float fallYThreshold = -4.5f;
        [SerializeField] private float impactShakeThreshold = 4.0f;

        public Rigidbody Body => _rb;
        public float NormalizedSpeed => Mathf.Clamp01(new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.z).magnitude / maxSpeed);
        public Vector3 MoveInputWorld => _smoothedInput;

        private Rigidbody _rb;
        private CinematicCamera _cam;
        private IceMeltSystem _melt;
        private float _surfaceDragMultiplier = 1f;
        private bool _inputEnabled;
        private bool _isDragging;
        private Vector2 _dragOrigin;
        private Vector2 _currentInput;
        private Vector3 _smoothedInput;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rb.linearDamping = dragOnIce;
            _rb.angularDamping = 2.8f;

            // Keep cube upright while allowing realistic subtle tilt/roll on corners
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            _cam = FindFirstObjectByType<CinematicCamera>();
            _melt = GetComponent<IceMeltSystem>();
        }

        private void Update()
        {
            if (!_inputEnabled)
            {
                _currentInput = Vector2.zero;
                _isDragging = false;
                Core.AudioManager.Instance?.UpdateSlideAudio(0f);
                return;
            }

            ReadTouchOrMouseInput();
            ReadKeyboardFallback();

            // Project input relative to forward camera XZ plane
            Vector3 desiredWorld = new Vector3(_currentInput.x, 0f, _currentInput.y);
            _smoothedInput = Vector3.Lerp(_smoothedInput, desiredWorld, Time.deltaTime * steerResponsiveness);

            Core.AudioManager.Instance?.UpdateSlideAudio(IsGrounded() ? NormalizedSpeed : 0f);

            if (transform.position.y < fallYThreshold)
            {
                Core.GameManager.Instance?.RespawnAtCheckpoint();
            }
        }

        private void FixedUpdate()
        {
            if (!_inputEnabled)
                return;

            // Smaller melted ice cubes accelerate slightly faster & feel nimbler
            float sizeBoost = _melt != null ? Mathf.Lerp(1.25f, 1.0f, _melt.CurrentVolume) : 1.0f;

            if (_smoothedInput.sqrMagnitude > 0.0025f)
            {
                _rb.linearDamping = dragOnIce * _surfaceDragMultiplier;
                _rb.AddForce(_smoothedInput * (acceleration * sizeBoost), ForceMode.Acceleration);
            }
            else
            {
                _rb.linearDamping = brakingDrag * _surfaceDragMultiplier;
            }

            Vector3 flatVel = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
            if (flatVel.magnitude > maxSpeed * sizeBoost)
            {
                flatVel = flatVel.normalized * (maxSpeed * sizeBoost);
                _rb.linearVelocity = new Vector3(flatVel.x, _rb.linearVelocity.y, flatVel.z);
            }

            // Gentle yaw rotation towards direction of travel for crisp visual feel
            if (flatVel.sqrMagnitude > 0.35f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatVel.normalized, Vector3.up);
                _rb.MoveRotation(Quaternion.Slerp(_rb.rotation, targetRot, Time.fixedDeltaTime * 6.5f));
            }
        }

        private void ReadTouchOrMouseInput()
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    _isDragging = true;
                    _dragOrigin = touch.position;
                    _currentInput = Vector2.zero;
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    UpdateDragVector(touch.position);
                }
                else
                {
                    _isDragging = false;
                    _currentInput = Vector2.zero;
                }
                return;
            }

            // Mouse fallback for Unity Editor testing
            if (Input.GetMouseButtonDown(0))
            {
                _isDragging = true;
                _dragOrigin = Input.mousePosition;
                _currentInput = Vector2.zero;
            }
            else if (Input.GetMouseButton(0) && _isDragging)
            {
                UpdateDragVector(Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
                _currentInput = Vector2.zero;
            }
        }

        private void UpdateDragVector(Vector2 currentPos)
        {
            Vector2 delta = currentPos - _dragOrigin;
            float dist = delta.magnitude;
            if (dist < touchDeadZonePixels)
            {
                _currentInput = Vector2.zero;
                return;
            }

            float strength = Mathf.Clamp01((dist - touchDeadZonePixels) / Mathf.Max(1f, touchFullRangePixels - touchDeadZonePixels));
            _currentInput = delta.normalized * strength;
        }

        private void ReadKeyboardFallback()
        {
            if (_isDragging)
                return;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector2 kb = new Vector2(h, v);
            if (kb.sqrMagnitude > 0.01f)
                _currentInput = kb.normalized;
            else
                _currentInput = Vector2.zero;
        }

        private bool IsGrounded()
        {
            float halfH = transform.localScale.y * 0.5f + 0.12f;
            return Physics.Raycast(transform.position, Vector3.down, halfH);
        }

        public void SetSurfaceDragMultiplier(float multiplier)
        {
            _surfaceDragMultiplier = Mathf.Clamp(multiplier, 0.25f, 3.0f);
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                _currentInput = Vector2.zero;
                _smoothedInput = Vector3.zero;
                _isDragging = false;
            }
        }

        public void ResetMotion(Vector3 position)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(position, Quaternion.identity);
        }

        public void ApplyKnockback(Vector3 impulse)
        {
            _rb.AddForce(impulse, ForceMode.VelocityChange);
            _cam?.AddShake(0.28f, 0.22f);
            Core.AudioManager.Instance?.PlayImpact(0.85f);
            if (Core.SaveSystem.Data.hapticsEnabled)
                TriggerLightHaptic();
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact >= impactShakeThreshold)
            {
                float norm = Mathf.Clamp01((impact - impactShakeThreshold) / 10f);
                _cam?.AddShake(norm * 0.18f, 0.14f);
                Core.AudioManager.Instance?.PlayImpact(norm * 0.6f);
            }
        }

        private static void TriggerLightHaptic()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
