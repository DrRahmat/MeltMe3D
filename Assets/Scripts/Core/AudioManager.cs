using UnityEngine;

namespace MeltMe.Core
{
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("SFX Clips (Optional — procedural fallback built-in)")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip frostPickupClip;
        [SerializeField] private AudioClip coinPickupClip;
        [SerializeField] private AudioClip hitImpactClip;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip gameOverClip;
        [SerializeField] private AudioClip slideLoopClip;
        [SerializeField] private AudioClip sizzleLoopClip;

        private AudioSource _sfxSource;
        private AudioSource _slideSource;
        private AudioSource _sizzleSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;

            _slideSource = gameObject.AddComponent<AudioSource>();
            _slideSource.loop = true;
            _slideSource.playOnAwake = false;
            _slideSource.volume = 0f;
            if (slideLoopClip != null) _slideSource.clip = slideLoopClip;

            _sizzleSource = gameObject.AddComponent<AudioSource>();
            _sizzleSource.loop = true;
            _sizzleSource.playOnAwake = false;
            _sizzleSource.volume = 0f;
            if (sizzleLoopClip != null) _sizzleSource.clip = sizzleLoopClip;

            GenerateFallbackClips();
        }

        private void GenerateFallbackClips()
        {
            if (frostPickupClip == null) frostPickupClip = CreateToneClip(880f, 1320f, 0.14f, 0.2f);
            if (coinPickupClip == null) coinPickupClip = CreateToneClip(1046f, 1568f, 0.11f, 0.18f);
            if (buttonClickClip == null) buttonClickClip = CreateToneClip(520f, 420f, 0.05f, 0.12f);
            if (hitImpactClip == null) hitImpactClip = CreateToneClip(190f, 70f, 0.16f, 0.28f);
            if (victoryClip == null) victoryClip = CreateToneClip(523f, 1046f, 0.45f, 0.22f);
            if (gameOverClip == null) gameOverClip = CreateToneClip(320f, 110f, 0.45f, 0.22f);
        }

        private static AudioClip CreateToneClip(float startFreq, float endFreq, float duration, float gain)
        {
            int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[length];
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)length;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = (1f - t) * (1f - t);
                samples[i] = Mathf.Sin(phase) * env * gain;
            }
            var clip = AudioClip.Create("ProcSFX", length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private bool IsEnabled => SaveSystem.Data.soundEnabled;

        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.6f);
        public void PlayFrostPickup() => PlayOneShot(frostPickupClip, 0.85f);
        public void PlayCoinPickup() => PlayOneShot(coinPickupClip, 0.75f);
        public void PlayImpact(float intensity = 0.7f) => PlayOneShot(hitImpactClip, Mathf.Clamp01(intensity));
        public void PlayVictory() => PlayOneShot(victoryClip, 0.9f);
        public void PlayGameOver() => PlayOneShot(gameOverClip, 0.9f);

        public void UpdateSlideAudio(float normalizedSpeed)
        {
            if (!IsEnabled || _slideSource.clip == null)
            {
                _slideSource.volume = 0f;
                return;
            }
            if (!_slideSource.isPlaying && normalizedSpeed > 0.05f)
                _slideSource.Play();

            _slideSource.volume = Mathf.Lerp(_slideSource.volume, Mathf.Clamp01(normalizedSpeed) * 0.25f, Time.deltaTime * 8f);
            _slideSource.pitch = Mathf.Lerp(0.85f, 1.35f, normalizedSpeed);
        }

        public void UpdateHeatSizzle(float heatIntensity)
        {
            if (!IsEnabled || _sizzleSource.clip == null)
            {
                _sizzleSource.volume = 0f;
                return;
            }
            if (!_sizzleSource.isPlaying && heatIntensity > 0.05f)
                _sizzleSource.Play();

            _sizzleSource.volume = Mathf.Lerp(_sizzleSource.volume, Mathf.Clamp01(heatIntensity) * 0.35f, Time.deltaTime * 8f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (!IsEnabled || clip == null)
                return;
            _sfxSource.PlayOneShot(clip, volume);
        }
    }
}
