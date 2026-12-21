using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltMe.Player
{
    public sealed class IceMeltSystem : MonoBehaviour
    {
        [Header("Melting Rates (volume per second)")]
        [SerializeField] private float baseMeltRate = 0.018f;
        [SerializeField] private float maxHeatMultiplier = 5.5f;
        [SerializeField] private float sunlightMeltBonus = 0.025f;

        [Header("Physical Scaling")]
        [SerializeField] private float fullScale = 0.85f;
        [SerializeField] private float minAliveVolume = 0.08f;
        [SerializeField] private float minVisualScale = 0.28f;

        [Header("Visual & Particle Refs")]
        [SerializeField] private Renderer cubeRenderer;
        [SerializeField] private ParticleSystem dripParticles;
        [SerializeField] private ParticleSystem steamParticles;
        [SerializeField] private ParticleSystem frostBurstParticles;

        [Header("Wet Trail")]
        [SerializeField] private float trailSpawnInterval = 0.09f;
        [SerializeField] private float trailMinMoveDistance = 0.18f;

        public float CurrentVolume { get; private set; } = 1f;
        public float CurrentHeatIntensity { get; private set; }
        public float EstimatedTemperatureC => Mathf.Lerp(-4f, 68f, CurrentHeatIntensity) + (IsInSunlight ? 9f : 0f);
        public bool IsInSunlight { get; private set; }

        public event Action<float, float> OnMeltChanged; // (volume01, heatIntensity01)

        private static readonly int MeltProgressId = Shader.PropertyToID("_MeltProgress");
        private static readonly int HeatIntensityId = Shader.PropertyToID("_HeatIntensity");
        private static readonly int FrostAmountId = Shader.PropertyToID("_FrostAmount");
        private static readonly int CrackAmountId = Shader.PropertyToID("_CrackAmount");
        private static readonly int IceTintId = Shader.PropertyToID("_IceTint");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");

        private readonly Dictionary<int, float> _activeHeatSources = new Dictionary<int, float>();
        private Material _runtimeMaterial;
        private Light _mainSunLight;
        private Vector3 _lastTrailPos;
        private float _trailTimer;
        private float _crackAmount;
        private IceCubeController _controller;

        private void Awake()
        {
            _controller = GetComponent<IceCubeController>();
            if (cubeRenderer == null)
                cubeRenderer = GetComponentInChildren<Renderer>();

            if (cubeRenderer != null)
                _runtimeMaterial = cubeRenderer.material;

            _mainSunLight = RenderSettings.sun;
            _lastTrailPos = transform.position;
        }

        private void Update()
        {
            if (Core.GameManager.Instance?.CurrentState != Core.GameState.Playing)
            {
                Core.AudioManager.Instance?.UpdateHeatSizzle(0f);
                return;
            }

            float heatFactor = ComputeCombinedHeat();
            CurrentHeatIntensity = Mathf.Clamp01(heatFactor / Mathf.Max(0.01f, maxHeatMultiplier - 1f));
            IsInSunlight = CheckSunlightExposure();

            float meltRate = baseMeltRate * (1f + heatFactor);
            if (IsInSunlight)
                meltRate += sunlightMeltBonus;

            CurrentVolume = Mathf.Max(0f, CurrentVolume - meltRate * Time.deltaTime);
            _crackAmount = Mathf.MoveTowards(_crackAmount, 0f, Time.deltaTime * 0.65f);
            UpdateScaleAndShader();
            UpdateParticles();
            UpdateWetTrail();

            Core.AudioManager.Instance?.UpdateHeatSizzle(CurrentHeatIntensity);
            OnMeltChanged?.Invoke(CurrentVolume, CurrentHeatIntensity);

            if (CurrentVolume <= minAliveVolume)
            {
                Core.GameManager.Instance?.TriggerGameOver();
            }
        }

        public void SetHeatSource(int sourceId, float extraMultiplier)
        {
            if (extraMultiplier <= 0f)
                _activeHeatSources.Remove(sourceId);
            else
                _activeHeatSources[sourceId] = extraMultiplier;
        }

        public void RemoveHeatSource(int sourceId)
        {
            _activeHeatSources.Remove(sourceId);
        }

        public void RestoreFrost(float amount, bool silent = false)
        {
            CurrentVolume = Mathf.Clamp01(CurrentVolume + amount);
            UpdateScaleAndShader();
            if (!silent)
            {
                if (frostBurstParticles != null)
                    frostBurstParticles.Play();
                Core.AudioManager.Instance?.PlayFrostPickup();
            }
            OnMeltChanged?.Invoke(CurrentVolume, CurrentHeatIntensity);
        }

        public void ApplyInstantMeltShock(float amount)
        {
            CurrentVolume = Mathf.Max(0f, CurrentVolume - amount);
            _crackAmount = Mathf.Clamp01(_crackAmount + 0.55f);
            UpdateScaleAndShader();
            if (steamParticles != null)
                steamParticles.Emit(14);
            OnMeltChanged?.Invoke(CurrentVolume, CurrentHeatIntensity);

            if (CurrentVolume <= minAliveVolume)
                Core.GameManager.Instance?.TriggerGameOver();
        }

        public void ResetVolume(float volume01)
        {
            CurrentVolume = Mathf.Clamp01(volume01);
            CurrentHeatIntensity = 0f;
            _activeHeatSources.Clear();
            _lastTrailPos = transform.position;
            UpdateScaleAndShader();
            OnMeltChanged?.Invoke(CurrentVolume, 0f);
        }

        public void ApplySkin(UI.SkinDefinition skin)
        {
            if (_runtimeMaterial == null || skin == null)
                return;

            _runtimeMaterial.SetColor(IceTintId, skin.iceTint);
            _runtimeMaterial.SetColor(DeepColorId, skin.deepColor);
            _runtimeMaterial.SetColor(RimColorId, skin.rimColor);
        }

        private float ComputeCombinedHeat()
        {
            float sum = 0f;
            foreach (var kvp in _activeHeatSources)
                sum += kvp.Value;
            return Mathf.Clamp(sum, 0f, maxHeatMultiplier - 1f);
        }

        private bool CheckSunlightExposure()
        {
            if (_mainSunLight == null || _mainSunLight.intensity < 0.5f)
                return false;

            Vector3 sunDir = -_mainSunLight.transform.forward;
            return !Physics.Raycast(transform.position + Vector3.up * 0.1f, sunDir, 25f);
        }

        private void UpdateScaleAndShader()
        {
            float t = Mathf.InverseLerp(minAliveVolume, 1f, CurrentVolume);
            float scale = Mathf.Lerp(minVisualScale, fullScale, Mathf.Pow(t, 0.55f));
            transform.localScale = new Vector3(scale, scale * Mathf.Lerp(0.82f, 1.0f, t), scale);

            if (_runtimeMaterial != null)
            {
                _runtimeMaterial.SetFloat(MeltProgressId, 1f - t);
                _runtimeMaterial.SetFloat(HeatIntensityId, CurrentHeatIntensity);
                _runtimeMaterial.SetFloat(FrostAmountId, Mathf.Lerp(0.05f, 0.5f, t));
                _runtimeMaterial.SetFloat(CrackAmountId, _crackAmount);
            }
        }

        private void UpdateParticles()
        {
            if (dripParticles != null)
            {
                var emission = dripParticles.emission;
                emission.rateOverTime = Mathf.Lerp(2f, 18f, CurrentHeatIntensity);
            }

            if (steamParticles != null)
            {
                var emission = steamParticles.emission;
                emission.rateOverTime = CurrentHeatIntensity > 0.12f ? CurrentHeatIntensity * 28f : 0f;
            }
        }

        private void UpdateWetTrail()
        {
            _trailTimer += Time.deltaTime;
            float moved = Vector3.Distance(transform.position, _lastTrailPos);
            float requiredInterval = Mathf.Lerp(trailSpawnInterval, trailSpawnInterval * 0.45f, CurrentHeatIntensity);

            if (_trailTimer < requiredInterval || moved < trailMinMoveDistance)
                return;

            _trailTimer = 0f;
            _lastTrailPos = transform.position;

            if (Environment.WetTrailPool.Instance != null)
            {
                Vector3 groundPos = transform.position - Vector3.up * (transform.localScale.y * 0.49f);
                float puddleScale = transform.localScale.x * Mathf.Lerp(0.75f, 1.45f, CurrentHeatIntensity);
                Environment.WetTrailPool.Instance.SpawnDrop(groundPos, puddleScale);
            }
        }
    }
}
