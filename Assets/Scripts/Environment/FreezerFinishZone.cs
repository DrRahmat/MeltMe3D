using UnityEngine;

namespace MeltMe.Environment
{
    [RequireComponent(typeof(Collider))]
    public sealed class FreezerFinishZone : MonoBehaviour
    {
        [SerializeField] private Transform freezerDoor;
        [SerializeField] private ParticleSystem coldMistParticles;
        [SerializeField] private float doorOpenAngle = -110f;

        private bool _triggered;
        private Quaternion _closedRot;
        private Quaternion _openRot;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (freezerDoor != null)
            {
                _closedRot = freezerDoor.localRotation;
                _openRot = _closedRot * Quaternion.Euler(0f, doorOpenAngle, 0f);
            }
        }

        private void Update()
        {
            if (!_triggered || freezerDoor == null)
                return;
            freezerDoor.localRotation = Quaternion.Slerp(freezerDoor.localRotation, _openRot, Time.deltaTime * 5.5f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggered)
                return;
            if (!other.GetComponent<Player.IceCubeController>())
                return;

            _triggered = true;
            if (coldMistParticles != null)
                coldMistParticles.Play();

            Core.GameManager.Instance?.CompleteLevel();
        }
    }
}
