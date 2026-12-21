using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MeltMe.Core
{
    public enum GraphicsTier
    {
        BatterySaver = 0,
        Balanced = 1,
        Ultra60 = 2
    }

    public sealed class AdaptiveQualityManager : MonoBehaviour
    {
        [Header("Target Performance")]
        [SerializeField] private int targetFps = 60;
        [SerializeField] private bool autoAdjust = true;
        [SerializeField] private float sampleWindowSeconds = 2.0f;

        public GraphicsTier CurrentTier { get; private set; } = GraphicsTier.Ultra60;
        public float CurrentFps { get; private set; } = 60f;

        private float _accumTime;
        private int _frameCount;

        private void Start()
        {
            Application.targetFrameRate = targetFps;
            QualitySettings.vSyncCount = 0;

            int savedTier = Mathf.Clamp(SaveSystem.Data.qualityTier, 0, 2);
            ApplyTier((GraphicsTier)savedTier, save: false);
        }

        private void Update()
        {
            _accumTime += Time.unscaledDeltaTime;
            _frameCount++;

            if (_accumTime < sampleWindowSeconds)
                return;

            CurrentFps = _frameCount / Mathf.Max(_accumTime, 0.001f);
            _accumTime = 0f;
            _frameCount = 0;

            if (!autoAdjust || GameManager.Instance?.CurrentState != GameState.Playing)
                return;

            if (CurrentFps < 44f && CurrentTier > GraphicsTier.BatterySaver)
            {
                ApplyTier(CurrentTier - 1, save: false);
            }
            else if (CurrentFps > 57f && CurrentTier < GraphicsTier.Ultra60)
            {
                ApplyTier(CurrentTier + 1, save: false);
            }
        }

        public void ApplyTier(GraphicsTier tier, bool save = true)
        {
            CurrentTier = tier;
            var urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;

            switch (tier)
            {
                case GraphicsTier.BatterySaver:
                    if (urpAsset != null)
                    {
                        urpAsset.renderScale = 0.72f;
                        urpAsset.shadowDistance = 14f;
                        urpAsset.msaaSampleCount = 1;
                    }
                    QualitySettings.globalTextureMipmapLimit = 1;
                    break;

                case GraphicsTier.Balanced:
                    if (urpAsset != null)
                    {
                        urpAsset.renderScale = 0.85f;
                        urpAsset.shadowDistance = 24f;
                        urpAsset.msaaSampleCount = 2;
                    }
                    QualitySettings.globalTextureMipmapLimit = 0;
                    break;

                case GraphicsTier.Ultra60:
                    if (urpAsset != null)
                    {
                        urpAsset.renderScale = 1.0f;
                        urpAsset.shadowDistance = 35f;
                        urpAsset.msaaSampleCount = 4;
                    }
                    QualitySettings.globalTextureMipmapLimit = 0;
                    break;
            }

            if (save)
            {
                SaveSystem.Data.qualityTier = (int)tier;
                SaveSystem.Save();
            }
        }

        public void CycleTier()
        {
            int next = ((int)CurrentTier + 1) % 3;
            ApplyTier((GraphicsTier)next, save: true);
        }
    }
}
