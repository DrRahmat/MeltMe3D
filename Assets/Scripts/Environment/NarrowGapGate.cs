using UnityEngine;

namespace MeltMe.Environment
{
    /// <summary>
    /// Low/narrow obstacle clearance hint. The physical bar blocks a full-sized ice cube,
    /// encouraging players to intentionally melt down near heat before sliding underneath.
    /// </summary>
    public sealed class NarrowGapGate : MonoBehaviour
    {
        [SerializeField] private float maxAllowedScaleY = 0.58f;
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField] private Color blockedColor = new Color(1f, 0.35f, 0.2f);
        [SerializeField] private Color passableColor = new Color(0.25f, 0.95f, 0.72f);

        private Player.IceMeltSystem _playerMelt;
        private Material _indicatorMat;

        private void Start()
        {
            _playerMelt = FindFirstObjectByType<Player.IceMeltSystem>();
            if (indicatorRenderer != null)
                _indicatorMat = indicatorRenderer.material;
        }

        private void Update()
        {
            if (_playerMelt == null || _indicatorMat == null)
                return;

            bool canFit = _playerMelt.transform.localScale.y <= maxAllowedScaleY;
            Color target = canFit ? passableColor : blockedColor;
            if (_indicatorMat.HasProperty("_BaseColor"))
                _indicatorMat.SetColor("_BaseColor", target);
            if (_indicatorMat.HasProperty("_EmissionColor"))
                _indicatorMat.SetColor("_EmissionColor", target * 1.4f);
        }
    }
}
