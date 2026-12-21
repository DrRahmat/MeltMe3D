using UnityEngine;

namespace MeltMe.Environment
{
    [RequireComponent(typeof(Collider))]
    public sealed class CheckpointZone : MonoBehaviour
    {
        [SerializeField] private float restoreVolume = 0.7f;
        [SerializeField] private Renderer padRenderer;
        [SerializeField] private Color inactiveColor = new Color(0.25f, 0.65f, 0.95f);
        [SerializeField] private Color activeColor = new Color(0.3f, 1.0f, 0.85f);

        private bool _activated;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (padRenderer != null && padRenderer.material.HasProperty("_BaseColor"))
                padRenderer.material.SetColor("_BaseColor", inactiveColor);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_activated)
                return;
            if (!other.TryGetComponent<Player.IceMeltSystem>(out var melt))
                return;

            _activated = true;
            Core.GameManager.Instance?.RegisterCheckpoint(transform.position + Vector3.up * 0.8f, restoreVolume);
            melt.RestoreFrost(0.15f);

            if (padRenderer != null && padRenderer.material.HasProperty("_BaseColor"))
                padRenderer.material.SetColor("_BaseColor", activeColor);
        }
    }
}
