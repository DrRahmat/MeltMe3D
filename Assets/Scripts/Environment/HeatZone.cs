using UnityEngine;

namespace MeltMe.Environment
{
    [RequireComponent(typeof(Collider))]
    public sealed class HeatZone : MonoBehaviour
    {
        [Header("Heat Settings")]
        [SerializeField] private float extraMeltMultiplier = 3.2f;
        [SerializeField] private bool pulseVisual = true;
        [SerializeField] private Renderer visualGlowRenderer;
        [SerializeField] private Color hotColor = new Color(1f, 0.35f, 0.08f, 0.85f);

        private int _sourceId;
        private Material _mat;
        private Collider _col;

        private void Awake()
        {
            _sourceId = GetInstanceID();
            _col = GetComponent<Collider>();
            _col.isTrigger = true;
            if (visualGlowRenderer != null)
                _mat = visualGlowRenderer.material;
        }

        private void Update()
        {
            if (!pulseVisual || _mat == null)
                return;

            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 4.5f);
            Color c = hotColor * pulse;
            if (_mat.HasProperty("_BaseColor"))
                _mat.SetColor("_BaseColor", c);
            if (_mat.HasProperty("_EmissionColor"))
                _mat.SetColor("_EmissionColor", hotColor * (pulse * 2.2f));
        }

        private void OnTriggerStay(Collider other)
        {
            if (!other.TryGetComponent<Player.IceMeltSystem>(out var melt))
                return;

            float radius = Mathf.Max(0.5f, _col.bounds.extents.magnitude * 0.8f);
            float dist = Vector3.Distance(transform.position, other.transform.position);
            float falloff = Mathf.Clamp01(1f - (dist / (radius * 1.4f)));
            melt.SetHeatSource(_sourceId, extraMeltMultiplier * Mathf.Max(0.35f, falloff));
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<Player.IceMeltSystem>(out var melt))
                melt.RemoveHeatSource(_sourceId);
        }
    }
}
