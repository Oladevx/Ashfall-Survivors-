using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AshfallSurvivors
{
    [Serializable]
    public sealed class PermanentUpgradeRecord
    {
        public string id;
        public int rank;
    }

    [Serializable]
    public sealed class PlayerSaveData
    {
        public int schemaVersion = 3;
        public int ashShards;
        public int totalRuns;
        public int bossesDefeated;
        public string selectedSurvivorId = "mara";
        public bool tutorialCompleted;
        public bool tutorialSkipped;
        public int totalKills;
        public int highestPlayerLevel;
        public int totalAshfallSurges;
        public List<string> unlockedAchievementIds = new List<string>();
        public List<PermanentUpgradeRecord> permanentUpgrades = new List<PermanentUpgradeRecord>();
    }

    /// <summary>Offline-first local progression. Save data is versioned and written with a backup.</summary>
    public sealed class MetaProgression : MonoBehaviour
    {
        const int CurrentSchema = 3;
        const int MaxPermanentRank = 10;
        PlayerSaveData data;
        AshfallContentCatalog catalog;
        readonly List<string> lastRunAchievementIds = new List<string>();
        int shardsPerKill = 1;
        int bossClearBonus = 50;
        int surgeShardReward = 8;
        float resourceGainPerRank = 0.1f;
        bool mainSaveKnownValid;
        bool saveWritesBlocked;
        string SavePath {
            get {
#if UNITY_EDITOR
                if (UnityEditor.SessionState.GetBool("Ashfall.QA",false)) return Path.Combine(Application.persistentDataPath,"ashfall-smoke.json");
#endif
                return Path.Combine(Application.persistentDataPath, "ashfall-save.json");
            }
        }
        string BackupPath => SavePath + ".bak";

        public int AshShards => data != null ? data.ashShards : 0;
        public int TotalRuns => data != null ? data.totalRuns : 0;
        public int BossesDefeated => data != null ? data.bossesDefeated : 0;
        public int TotalKills => data != null ? data.totalKills : 0;
        public int TotalAshfallSurges => data != null ? data.totalAshfallSurges : 0;
        public bool TutorialCompleted => data != null && data.tutorialCompleted;
        public bool TutorialSkipped => data != null && data.tutorialSkipped;
        public bool IsAchievementUnlocked(string id) => data != null && data.unlockedAchievementIds != null && data.unlockedAchievementIds.Contains(id);
        public string LastRunAchievementsSummary
        {
            get
            {
                if (catalog == null || catalog.achievements == null || lastRunAchievementIds.Count == 0) return string.Empty;
                var names = new List<string>();
                foreach (AchievementData achievement in catalog.achievements)
                    if (achievement != null && lastRunAchievementIds.Contains(achievement.id)) names.Add(achievement.displayName);
                return names.Count > 0 ? "\nAchievements unlocked: " + string.Join(", ", names) : string.Empty;
            }
        }

        public void MarkTutorialCompleted()
        {
            if (data == null) return;
            data.tutorialCompleted = true; data.tutorialSkipped = false; Save();
        }
        public void MarkTutorialSkipped()
        {
            if (data == null) return;
            data.tutorialSkipped = true; Save();
        }

        public void Configure(AshfallContentCatalog catalog)
        {
            if (catalog == null) return;
            this.catalog = catalog;
            shardsPerKill = Mathf.Max(0, catalog.ashShardsPerKill);
            bossClearBonus = Mathf.Max(0, catalog.ashShardsBossClearBonus);
            surgeShardReward = Mathf.Max(0, catalog.ashfallSurgeShardReward);
            resourceGainPerRank = Mathf.Max(0f, catalog.permanentResourceGainPerRank);
        }

        public void Initialize()
        {
            data = Load();
            if (data == null) data = new PlayerSaveData();
            MigrateAndSanitize(data);
        }

        public bool SelectSurvivor(string id, AshfallContentCatalog catalog)
        {
            if (data == null || catalog == null || catalog.survivors == null) return false;
            foreach (SurvivorData survivor in catalog.survivors)
            {
                if (survivor == null || survivor.id != id) continue;
                data.selectedSurvivorId = id;
                Save();
                return true;
            }
            return false;
        }

        public SurvivorData GetSelectedSurvivor(AshfallContentCatalog catalog)
        {
            if (catalog == null || catalog.survivors == null || catalog.survivors.Length == 0) return null;
            foreach (SurvivorData survivor in catalog.survivors)
                if (survivor != null && survivor.id == data.selectedSurvivorId) return survivor;
            return catalog.survivors[0];
        }

        public int Rank(string id)
        {
            if (data == null || data.permanentUpgrades == null) return 0;
            foreach (PermanentUpgradeRecord record in data.permanentUpgrades)
                if (record != null && record.id == id) return record.rank;
            return 0;
        }

        public float MaxHealthBonus => Rank("vitality") * 5f;
        public float MoveSpeedBonus => Rank("fleetfoot") * 0.15f;
        public float StartDamageBonus => Rank("tempered") * 0.04f;
        public float ExperienceBonus => Rank("collector") * 0.05f;
        public float ResourceRewardBonus => Rank("resource_gain") * resourceGainPerRank;
        public float ResourceGainPerRank => resourceGainPerRank;

        public int Cost(string id)
        {
            int rank = Rank(id);
            switch (id)
            {
                case "vitality": return 30 + rank * 25;
                case "tempered": return 40 + rank * 30;
                case "fleetfoot": return 35 + rank * 30;
                case "collector": return 50 + rank * 35;
                case "resource_gain": return 60 + rank * 40;
                default: return int.MaxValue;
            }
        }

        public bool CanPurchase(string id) => Rank(id) < MaxPermanentRank && AshShards >= Cost(id);

        public bool TryPurchase(string id)
        {
            if (data == null || !CanPurchase(id)) return false;
            int cost = Cost(id);
            PermanentUpgradeRecord record = FindRecord(id);
            if (record == null) { record = new PermanentUpgradeRecord { id = id, rank = 0 }; data.permanentUpgrades.Add(record); }
            data.ashShards -= cost;
            record.rank++;
            Save();
            return true;
        }

        public int CompleteRun(bool victory, int kills, int level, int surgesSurvived)
        {
            if (data == null) { data = Load() ?? new PlayerSaveData(); MigrateAndSanitize(data); }
            lastRunAchievementIds.Clear();
            int baseReward = Mathf.Max(0, kills) * shardsPerKill + (victory ? bossClearBonus : 0) + Mathf.Max(0, surgesSurvived) * surgeShardReward;
            int reward = Mathf.RoundToInt(baseReward * (1f + ResourceRewardBonus));
            data.totalRuns++;
            data.totalKills += Mathf.Max(0, kills);
            data.highestPlayerLevel = Mathf.Max(data.highestPlayerLevel, level);
            data.totalAshfallSurges += Mathf.Max(0, surgesSurvived);
            if (victory) data.bossesDefeated++;
            if (catalog != null && catalog.achievements != null)
            {
                foreach (AchievementData achievement in catalog.achievements)
                {
                    if (achievement == null || string.IsNullOrWhiteSpace(achievement.id) || IsAchievementUnlocked(achievement.id)) continue;
                    if (AchievementProgress(achievement.condition) < achievement.threshold) continue;
                    data.unlockedAchievementIds.Add(achievement.id);
                    lastRunAchievementIds.Add(achievement.id);
                    reward += Mathf.Max(0, achievement.shardReward);
                }
            }
            data.ashShards += reward;
            Save();
            return reward;
        }

        public int AchievementProgress(AchievementCondition condition)
        {
            switch (condition)
            {
                case AchievementCondition.TotalRuns: return data.totalRuns;
                case AchievementCondition.BossesDefeated: return data.bossesDefeated;
                case AchievementCondition.TotalKills: return data.totalKills;
                case AchievementCondition.HighestLevel: return data.highestPlayerLevel;
                case AchievementCondition.AshfallSurgesSurvived: return data.totalAshfallSurges;
                default: return 0;
            }
        }

        PlayerSaveData Load()
        {
            PlayerSaveData loaded = TryLoad(SavePath);
            if (loaded != null && loaded.schemaVersion <= CurrentSchema) { mainSaveKnownValid = true; return loaded; }
            if (loaded != null && loaded.schemaVersion > CurrentSchema)
            {
                if (!PreserveUnsupportedSave(SavePath, loaded.schemaVersion)) saveWritesBlocked = true;
                Debug.LogError("Ashfall save schema " + loaded.schemaVersion + " is newer than this build supports (v" + CurrentSchema + "). Trying the recovery backup.");
            }
            mainSaveKnownValid = false;
            loaded = TryLoad(BackupPath);
            if (loaded != null && loaded.schemaVersion <= CurrentSchema)
            {
                Debug.LogWarning("Ashfall save recovered from backup.");
                return loaded;
            }
            if (loaded != null && loaded.schemaVersion > CurrentSchema)
            {
                if (!PreserveUnsupportedSave(BackupPath, loaded.schemaVersion)) saveWritesBlocked = true;
                Debug.LogError("Ashfall backup schema " + loaded.schemaVersion + " is also unsupported. Starting fresh; original files were preserved.");
            }
            return new PlayerSaveData();
        }

        bool PreserveUnsupportedSave(string source, int version)
        {
            try
            {
                if (!File.Exists(source)) return true;
                string archive = source + ".unsupported-v" + version;
                if (File.Exists(archive)) archive += "." + Guid.NewGuid().ToString("N");
                File.Copy(source, archive, false);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError("Ashfall could not preserve an unsupported save before recovery: " + ex.Message + ". Save writes are blocked to avoid data loss.");
                return false;
            }
        }

        static PlayerSaveData TryLoad(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (!json.Contains("\"schemaVersion\"") && !json.Contains("\"ashShards\"") && !json.Contains("\"totalRuns\"")) return null;
                return JsonUtility.FromJson<PlayerSaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Ashfall save could not be read: " + ex.Message);
                return null;
            }
        }

        void MigrateAndSanitize(PlayerSaveData loaded)
        {
            int sourceSchema = Mathf.Max(1, loaded.schemaVersion);
            if (sourceSchema < 2)
            {
                loaded.tutorialCompleted = false;
                loaded.tutorialSkipped = false;
                sourceSchema = 2;
            }
            if (sourceSchema < 3)
            {
                loaded.totalKills = Mathf.Max(0, loaded.totalKills);
                loaded.highestPlayerLevel = Mathf.Max(0, loaded.highestPlayerLevel);
                loaded.totalAshfallSurges = Mathf.Max(0, loaded.totalAshfallSurges);
                if (loaded.unlockedAchievementIds == null) loaded.unlockedAchievementIds = new List<string>();
                sourceSchema = 3;
            }
            if (loaded.permanentUpgrades == null) loaded.permanentUpgrades = new List<PermanentUpgradeRecord>();
            if (loaded.unlockedAchievementIds == null) loaded.unlockedAchievementIds = new List<string>();
            loaded.totalKills = Mathf.Max(0, loaded.totalKills);
            loaded.highestPlayerLevel = Mathf.Max(0, loaded.highestPlayerLevel);
            loaded.totalAshfallSurges = Mathf.Max(0, loaded.totalAshfallSurges);
            var uniqueAchievements = new HashSet<string>();
            for (int i = loaded.unlockedAchievementIds.Count - 1; i >= 0; i--)
            {
                string id = loaded.unlockedAchievementIds[i];
                if (string.IsNullOrWhiteSpace(id) || !uniqueAchievements.Add(id)) loaded.unlockedAchievementIds.RemoveAt(i);
            }
            loaded.ashShards = Mathf.Max(0, loaded.ashShards);
            loaded.totalRuns = Mathf.Max(0, loaded.totalRuns);
            loaded.bossesDefeated = Mathf.Max(0, loaded.bossesDefeated);
            if (string.IsNullOrWhiteSpace(loaded.selectedSurvivorId)) loaded.selectedSurvivorId = "mara";
            var uniqueUpgrades = new Dictionary<string, PermanentUpgradeRecord>();
            for (int i = 0; i < loaded.permanentUpgrades.Count; i++)
            {
                PermanentUpgradeRecord record = loaded.permanentUpgrades[i];
                if (record == null || string.IsNullOrWhiteSpace(record.id)) { loaded.permanentUpgrades.RemoveAt(i--); continue; }
                record.rank = Mathf.Clamp(record.rank, 0, MaxPermanentRank);
                if (uniqueUpgrades.TryGetValue(record.id, out PermanentUpgradeRecord existing))
                {
                    existing.rank = Mathf.Max(existing.rank, record.rank);
                    loaded.permanentUpgrades.RemoveAt(i--);
                    continue;
                }
                uniqueUpgrades.Add(record.id, record);
            }
            loaded.bossesDefeated = Mathf.Min(loaded.bossesDefeated, loaded.totalRuns);
            if (loaded.tutorialCompleted) loaded.tutorialSkipped = false;
            loaded.schemaVersion = CurrentSchema;
            Save();
        }

        PermanentUpgradeRecord FindRecord(string id)
        {
            foreach (PermanentUpgradeRecord record in data.permanentUpgrades)
                if (record != null && record.id == id) return record;
            return null;
        }

        void Save()
        {
            if (saveWritesBlocked) return;
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string tempPath = SavePath + ".tmp";
                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
                if (mainSaveKnownValid && File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                try
                {
                    if (File.Exists(SavePath)) File.Replace(tempPath, SavePath, null);
                    else File.Move(tempPath, SavePath);
                }
                catch
                {
                    File.Copy(tempPath, SavePath, true);
                    File.Delete(tempPath);
                }
                mainSaveKnownValid = true;
            }
            catch (Exception ex)
            {
                Debug.LogError("Ashfall could not save local progression: " + ex.Message);
            }
        }
    }
}
