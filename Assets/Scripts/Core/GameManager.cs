using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MeltMe.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Victory,
        GameOver
    }

    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Level Config")]
        [SerializeField] private int levelIndex = 1;
        [SerializeField] private float parTimeSeconds = 45f;
        [SerializeField] private int victoryBonusCoins = 50;

        [Header("References")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Player.IceCubeController playerController;
        [SerializeField] private Player.IceMeltSystem meltSystem;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public int LevelIndex => levelIndex;
        public float ElapsedTime { get; private set; }
        public float ParTimeSeconds => parTimeSeconds;
        public int RunCoins { get; private set; }
        public int LastRewardCoins { get; private set; }
        public bool HasCheckpoint { get; private set; }

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnCoinsChanged;
        public event Action<float> OnTimerUpdated;

        private Vector3 _checkpointPosition;
        private float _checkpointIceVolume = 1f;
        private bool _usedRevive;
        private bool _revivePending;
        private int _bankedRunCoins;
        private int _runGeneration;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Start()
        {
            SaveSystem.Load();

            if (playerController == null)
                playerController = FindFirstObjectByType<Player.IceCubeController>();
            if (meltSystem == null)
                meltSystem = FindFirstObjectByType<Player.IceMeltSystem>();

            _checkpointPosition = spawnPoint != null
                ? spawnPoint.position
                : (playerController != null ? playerController.transform.position : Vector3.up);

            ApplySelectedSkin();
            SetState(GameState.MainMenu);
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing)
                return;

            ElapsedTime += Time.deltaTime;
            OnTimerUpdated?.Invoke(ElapsedTime);
        }

        public void SetReferences(Transform spawn, Player.IceCubeController controller, Player.IceMeltSystem melt)
        {
            spawnPoint = spawn;
            playerController = controller;
            meltSystem = melt;
            if (spawnPoint != null)
                _checkpointPosition = spawnPoint.position;
        }

        public void StartGame()
        {
            Time.timeScale = 1f;
            ElapsedTime = 0f;
            RunCoins = 0;
            LastRewardCoins = 0;
            _bankedRunCoins = 0;
            _revivePending = false;
            _runGeneration++;
            HasCheckpoint = false;
            _usedRevive = false;
            _checkpointPosition = spawnPoint != null ? spawnPoint.position : new Vector3(0f, 1.0f, 0f);
            _checkpointIceVolume = 1f;

            ResetPlayerTo(_checkpointPosition, 1f);
            ApplySelectedSkin();
            OnCoinsChanged?.Invoke(RunCoins);
            SetState(GameState.Playing);
            AudioManager.Instance?.PlayButtonClick();
        }

        public void TogglePause()
        {
            if (CurrentState == GameState.Playing)
            {
                Time.timeScale = 0f;
                SetState(GameState.Paused);
            }
            else if (CurrentState == GameState.Paused)
            {
                Time.timeScale = 1f;
                SetState(GameState.Playing);
            }
            AudioManager.Instance?.PlayButtonClick();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RespawnAtCheckpoint()
        {
            if (!HasCheckpoint)
            {
                StartGame();
                return;
            }
            Time.timeScale = 1f;
            ResetPlayerTo(_checkpointPosition, Mathf.Max(0.45f, _checkpointIceVolume));
            SetState(GameState.Playing);
        }

        public void ReviveWithRewardedAd()
        {
            if (_usedRevive || _revivePending || CurrentState != GameState.GameOver)
                return;

            _revivePending = true;
            int requestRun = _runGeneration;
            Monetization.MonetizationHooks.ShowRewardedAd("revive_frost", success =>
            {
                if (this == null || requestRun != _runGeneration)
                    return;
                _revivePending = false;
                if (!success || _usedRevive || CurrentState != GameState.GameOver)
                    return;

                _usedRevive = true;
                Time.timeScale = 1f;
                Vector3 revivePos = _checkpointPosition;
                ResetPlayerTo(revivePos, 0.75f);
                SetState(GameState.Playing);
            });
        }

        public void RegisterCheckpoint(Vector3 position, float restoredVolume = 0.65f)
        {
            _checkpointPosition = position;
            _checkpointIceVolume = Mathf.Clamp(
                Mathf.Max(meltSystem != null ? meltSystem.CurrentVolume : 0.6f, restoredVolume),
                0.35f,
                1f
            );
            HasCheckpoint = true;
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0)
                return;

            RunCoins += amount;
            OnCoinsChanged?.Invoke(RunCoins);
            AudioManager.Instance?.PlayCoinPickup();
        }

        public void CompleteLevel()
        {
            if (CurrentState != GameState.Playing)
                return;

            float timeBonusMultiplier = ElapsedTime <= parTimeSeconds ? 1.5f : 1.0f;
            float remainingIce = meltSystem != null ? meltSystem.CurrentVolume : 0.5f;
            int stars = 1;
            if (remainingIce >= 0.35f) stars++;
            if (ElapsedTime <= parTimeSeconds && remainingIce >= 0.50f) stars++;
            int totalReward = Mathf.RoundToInt((RunCoins + victoryBonusCoins + remainingIce * 40f + stars * 15f) * timeBonusMultiplier);

            LastRewardCoins = Mathf.Max(0, totalReward - _bankedRunCoins);
            SaveSystem.Data.totalCoins += LastRewardCoins;
            SaveSystem.Data.unlockedLevel = Mathf.Max(SaveSystem.Data.unlockedLevel, levelIndex + 1);
            SaveSystem.SetStars(levelIndex, stars);
            SaveSystem.UnlockAchievement($"clear_l{levelIndex}");
            if (stars == 3) SaveSystem.UnlockAchievement("perfect_freeze");
            if (remainingIce >= 0.75f) SaveSystem.UnlockAchievement("ice_master");
            float prevBest = SaveSystem.GetBestTime(levelIndex);
            if (prevBest <= 0f || ElapsedTime < prevBest)
                SaveSystem.SetBestTime(levelIndex, ElapsedTime);
            SaveSystem.Save();

            if (playerController != null)
                playerController.SetInputEnabled(false);

            AudioManager.Instance?.PlayVictory();
            SetState(GameState.Victory);
        }

        public void TriggerGameOver()
        {
            if (CurrentState != GameState.Playing)
                return;

            LastRewardCoins = Mathf.Max(0, RunCoins - _bankedRunCoins);
            _bankedRunCoins = RunCoins;
            SaveSystem.Data.totalCoins += LastRewardCoins;
            SaveSystem.Save();

            if (playerController != null)
                playerController.SetInputEnabled(false);

            AudioManager.Instance?.PlayGameOver();
            SetState(GameState.GameOver);
        }

        public void ApplySelectedSkin()
        {
            if (meltSystem == null)
                return;

            UI.SkinDefinition skin = UI.SkinCatalog.GetById(SaveSystem.Data.selectedSkinId);
            meltSystem.ApplySkin(skin);
        }

        private void ResetPlayerTo(Vector3 position, float volume)
        {
            if (playerController != null)
            {
                playerController.ResetMotion(position);
                playerController.SetInputEnabled(true);
            }
            if (meltSystem != null)
                meltSystem.ResetVolume(volume);
        }

        private void SetState(GameState next)
        {
            CurrentState = next;
            if (playerController != null)
                playerController.SetInputEnabled(next == GameState.Playing);
            OnStateChanged?.Invoke(next);
        }
    }
}
