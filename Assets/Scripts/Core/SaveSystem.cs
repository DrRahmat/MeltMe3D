using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeltMe.Core
{
    [Serializable]
    public class BestTimeEntry
    {
        public int levelIndex;
        public float seconds;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int totalCoins;
        public int unlockedLevel = 1;
        public string selectedSkinId = "crystal";
        public List<string> ownedSkinIds = new List<string> { "crystal" };
        public List<BestTimeEntry> bestTimes = new List<BestTimeEntry>();
        public bool adsRemoved;
        public bool hapticsEnabled = true;
        public bool soundEnabled = true;
        public int qualityTier = 2; // 0 = Low, 1 = Medium, 2 = High
        public string lastDailyChallengeDate = "";
        public int dailyChallengeStreak;
        public List<BestTimeEntry> levelStars = new List<BestTimeEntry>();
        public List<string> achievements = new List<string>();
        public int secretsCollected;
    }

    public static class SaveSystem
    {
        private const string SaveKey = "MELT_ME_3D_SAVE_V1";
        public static PlayerSaveData Data { get; private set; } = new PlayerSaveData();

        public static void Load()
        {
            if (!PlayerPrefs.HasKey(SaveKey))
            {
                Data = new PlayerSaveData();
                return;
            }

            try
            {
                string json = PlayerPrefs.GetString(SaveKey);
                Data = JsonUtility.FromJson<PlayerSaveData>(json) ?? new PlayerSaveData();
                if (Data.ownedSkinIds == null || Data.ownedSkinIds.Count == 0)
                    Data.ownedSkinIds = new List<string> { "crystal" };
                if (Data.bestTimes == null)
                    Data.bestTimes = new List<BestTimeEntry>();
            }
            catch
            {
                Data = new PlayerSaveData();
            }
        }

        public static void Save()
        {
            string json = JsonUtility.ToJson(Data);
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public static float GetBestTime(int levelIndex)
        {
            foreach (var entry in Data.bestTimes)
            {
                if (entry.levelIndex == levelIndex)
                    return entry.seconds;
            }
            return 0f;
        }

        public static void SetBestTime(int levelIndex, float seconds)
        {
            foreach (var entry in Data.bestTimes)
            {
                if (entry.levelIndex == levelIndex)
                {
                    entry.seconds = seconds;
                    return;
                }
            }
            Data.bestTimes.Add(new BestTimeEntry { levelIndex = levelIndex, seconds = seconds });
        }

        public static int GetStars(int levelIndex)
        {
            if (Data.levelStars == null) return 0;
            foreach (var entry in Data.levelStars)
            {
                if (entry.levelIndex == levelIndex)
                    return Mathf.Clamp(Mathf.RoundToInt(entry.seconds), 0, 3);
            }
            return 0;
        }

        public static void SetStars(int levelIndex, int stars)
        {
            if (Data.levelStars == null)
                Data.levelStars = new List<BestTimeEntry>();
            int clamped = Mathf.Clamp(stars, 0, 3);
            foreach (var entry in Data.levelStars)
            {
                if (entry.levelIndex == levelIndex)
                {
                    if (clamped > Mathf.RoundToInt(entry.seconds))
                        entry.seconds = clamped;
                    return;
                }
            }
            Data.levelStars.Add(new BestTimeEntry { levelIndex = levelIndex, seconds = clamped });
        }

        public static void UnlockAchievement(string id)
        {
            if (Data.achievements == null)
                Data.achievements = new List<string>();
            if (!Data.achievements.Contains(id))
            {
                Data.achievements.Add(id);
                Save();
            }
        }

        public static bool OwnsSkin(string skinId) => Data.ownedSkinIds.Contains(skinId);

        public static bool TryUnlockSkin(string skinId, int price)
        {
            if (OwnsSkin(skinId))
                return true;
            if (Data.totalCoins < price)
                return false;

            Data.totalCoins -= price;
            Data.ownedSkinIds.Add(skinId);
            Data.selectedSkinId = skinId;
            Save();
            return true;
        }
    }
}
