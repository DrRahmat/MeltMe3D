using UnityEngine;
using UnityEngine.UI;
using MeltMe.Core;

namespace MeltMe.UI
{
    public sealed class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("HUD Elements")]
        [SerializeField] private Slider iceVolumeSlider;
        [SerializeField] private Image iceFillImage;
        [SerializeField] private Slider heatGaugeSlider;
        [SerializeField] private Text timerText;
        [SerializeField] private Text coinsText;
        [SerializeField] private Text qualityBadgeText;
        [SerializeField] private Text victorySummaryText;
        [SerializeField] private Text totalCoinsText;
        [SerializeField] private Text activeSkinText;

        private Player.IceMeltSystem _meltSystem;
        private AdaptiveQualityManager _qualityManager;
        private int _skinCycleIndex;

        private void Start()
        {
            _meltSystem = FindFirstObjectByType<Player.IceMeltSystem>();
            _qualityManager = FindFirstObjectByType<AdaptiveQualityManager>();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnCoinsChanged += HandleCoinsChanged;
                GameManager.Instance.OnTimerUpdated += HandleTimerUpdated;
                HandleStateChanged(GameManager.Instance.CurrentState);
            }

            if (_meltSystem != null)
                _meltSystem.OnMeltChanged += HandleMeltChanged;

            RefreshMetaLabels();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnCoinsChanged -= HandleCoinsChanged;
                GameManager.Instance.OnTimerUpdated -= HandleTimerUpdated;
            }
            if (_meltSystem != null)
                _meltSystem.OnMeltChanged -= HandleMeltChanged;
        }

        public void SetRefs(
            GameObject menu, GameObject hud, GameObject pause, GameObject victory, GameObject gameOver,
            Slider iceSlider, Image iceFill, Slider heatSlider, Text timer, Text coins,
            Text qualityBadge, Text victorySummary, Text totalCoins, Text activeSkin)
        {
            mainMenuPanel = menu;
            hudPanel = hud;
            pausePanel = pause;
            victoryPanel = victory;
            gameOverPanel = gameOver;
            iceVolumeSlider = iceSlider;
            iceFillImage = iceFill;
            heatGaugeSlider = heatSlider;
            timerText = timer;
            coinsText = coins;
            qualityBadgeText = qualityBadge;
            victorySummaryText = victorySummary;
            totalCoinsText = totalCoins;
            activeSkinText = activeSkin;
        }

        public void OnPlayPressed() => GameManager.Instance?.StartGame();
        public void OnPausePressed() => GameManager.Instance?.TogglePause();
        public void OnRestartPressed() => GameManager.Instance?.RestartLevel();
        public void OnRevivePressed() => GameManager.Instance?.ReviveWithRewardedAd();
        public void OnCycleQualityPressed()
        {
            _qualityManager?.CycleTier();
            RefreshMetaLabels();
        }

        public void OnCycleSkinPressed()
        {
            _skinCycleIndex = (_skinCycleIndex + 1) % SkinCatalog.AllSkins.Count;
            var skin = SkinCatalog.AllSkins[_skinCycleIndex];
            if (!SaveSystem.OwnsSkin(skin.id))
            {
                if (!SaveSystem.TryUnlockSkin(skin.id, skin.coinPrice))
                {
                    // Not enough coins yet; stay on current skin and show price
                    if (activeSkinText != null)
                        activeSkinText.text = $"{skin.displayName} ({skin.coinPrice}c)";
                    return;
                }
            }
            else
            {
                SaveSystem.Data.selectedSkinId = skin.id;
                SaveSystem.Save();
            }

            GameManager.Instance?.ApplySelectedSkin();
            RefreshMetaLabels();
        }

        private void HandleStateChanged(GameState state)
        {
            if (mainMenuPanel != null) mainMenuPanel.SetActive(state == GameState.MainMenu);
            if (hudPanel != null) hudPanel.SetActive(state == GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (victoryPanel != null) victoryPanel.SetActive(state == GameState.Victory);
            if (gameOverPanel != null) gameOverPanel.SetActive(state == GameState.GameOver);

            if (state == GameState.Victory && victorySummaryText != null && GameManager.Instance != null)
            {
                float t = GameManager.Instance.ElapsedTime;
                int icePct = _meltSystem != null ? Mathf.RoundToInt(_meltSystem.CurrentVolume * 100f) : 0;
                victorySummaryText.text = $"TIME: {t:0.0}s\nICE LEFT: {icePct}%\nCOINS: +{GameManager.Instance.LastRewardCoins}";
            }

            RefreshMetaLabels();
        }

        private void HandleMeltChanged(float volume01, float heat01)
        {
            if (iceVolumeSlider != null)
                iceVolumeSlider.value = volume01;

            if (iceFillImage != null)
                iceFillImage.color = Color.Lerp(new Color(1f, 0.35f, 0.2f), new Color(0.38f, 0.90f, 1f), volume01);

            if (heatGaugeSlider != null)
                heatGaugeSlider.value = heat01;
        }

        private void HandleCoinsChanged(int runCoins)
        {
            if (coinsText != null)
                coinsText.text = $"{runCoins}";
        }

        private void HandleTimerUpdated(float elapsed)
        {
            if (timerText != null)
                timerText.text = $"{elapsed:0.0}s";
        }

        private void RefreshMetaLabels()
        {
            if (totalCoinsText != null)
                totalCoinsText.text = $"COINS: {SaveSystem.Data.totalCoins}";

            if (qualityBadgeText != null && _qualityManager != null)
                qualityBadgeText.text = $"GFX: {_qualityManager.CurrentTier}";

            if (activeSkinText != null)
            {
                var skin = SkinCatalog.GetById(SaveSystem.Data.selectedSkinId);
                activeSkinText.text = $"SKIN: {skin.displayName}";
            }
        }
    }
}
