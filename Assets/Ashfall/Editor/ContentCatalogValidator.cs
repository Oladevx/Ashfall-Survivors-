#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AshfallSurvivors.Editor
{
    public static class ContentCatalogValidator
    {
        [MenuItem("Ashfall Survivors/Validate Content Catalog")]
        public static void Validate() => IsValid();

        public static bool IsValid()
        {
            string[] ids = AssetDatabase.FindAssets("t:AshfallContentCatalog");
            if (ids.Length == 0)
            {
                Debug.LogError("Ashfall: no content catalog found. Run Create Prototype Scene first.");
                return false;
            }
            bool failed = false;
            foreach (string guid in ids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AshfallContentCatalog catalog = AssetDatabase.LoadAssetAtPath<AshfallContentCatalog>(path);
                if (catalog == null) { failed = true; continue; }
                failed |= !CheckUnique(catalog.weapons, item => item.id, "weapon", path);
                failed |= !CheckUnique(catalog.passives, item => item.id, "passive", path);
                failed |= !CheckUnique(catalog.enemies, item => item.id, "enemy", path);
                failed |= !CheckUnique(catalog.upgrades, item => item.id, "upgrade", path);
                failed |= !CheckUnique(catalog.survivors, item => item.id, "survivor", path);
                failed |= !CheckUnique(catalog.achievements, item => item.id, "achievement", path);
                failed |= CheckSurvivorReferences(catalog, path);
                failed |= CheckUpgradeReferences(catalog, path);
                failed |= CheckGameplayValues(catalog, path);
                int evolutionCount = 0;
                foreach (UpgradeData upgrade in catalog.upgrades ?? new UpgradeData[0])
                    if (upgrade != null && upgrade.kind == UpgradeKind.EvolveWeapon) evolutionCount++;
                if (evolutionCount != 2) { Debug.LogError(path + ": MVP currently requires exactly two weapon evolution recipes."); failed = true; }
                if (catalog.weapons == null || catalog.weapons.Length < 6) { Debug.LogError(path + ": MVP needs six weapon definitions."); failed = true; }
                if (catalog.passives == null || catalog.passives.Length < 6) { Debug.LogError(path + ": MVP needs six passive definitions."); failed = true; }
                if (catalog.enemies == null || catalog.enemies.Length < 6) { Debug.LogError(path + ": MVP needs six enemy definitions."); failed = true; }
                if (catalog.survivors == null || catalog.survivors.Length < 2) { Debug.LogError(path + ": MVP needs two survivor definitions."); failed = true; }
                if (catalog.achievements == null || catalog.achievements.Length < 5) { Debug.LogError(path + ": prototype catalog needs at least five achievement definitions."); failed = true; }
            }
            if (!failed) Debug.Log("Ashfall: content catalog validation passed for " + ids.Length + " catalog asset(s).");
            return !failed;
        }

        static bool CheckUnique<T>(T[] items, System.Func<T, string> getId, string label, string path) where T : class
        {
            if (items == null || items.Length == 0) return false;
            bool okay = true;
            var seen = new HashSet<string>();
            foreach (T item in items)
            {
                if (item == null) { Debug.LogError(path + ": null " + label + " entry."); okay = false; continue; }
                string id = getId(item);
                if (string.IsNullOrWhiteSpace(id)) { Debug.LogError(path + ": " + label + " has an empty ID."); okay = false; }
                else if (!seen.Add(id)) { Debug.LogError(path + ": duplicate " + label + " ID '" + id + "'."); okay = false; }
            }
            return okay;
        }

        static bool CheckGameplayValues(AshfallContentCatalog catalog, string path)
        {
            bool failed = false;
            var baseArchetypes = new HashSet<WeaponArchetype>();
            foreach (WeaponData weapon in catalog.weapons ?? new WeaponData[0])
            {
                if (weapon == null) continue;
                if (weapon.damage < 0f || weapon.attackInterval <= 0f || weapon.range < 0f || weapon.projectileSpeed < 0f || weapon.maxLevel < 1)
                { Debug.LogError(path + ": weapon '" + weapon.id + "' has invalid damage, timing, range, speed or level cap."); failed = true; }
                if (!weapon.isEvolution && !baseArchetypes.Add(weapon.archetype))
                { Debug.LogError(path + ": more than one base weapon uses archetype '" + weapon.archetype + "'."); failed = true; }
            }
            foreach (WeaponArchetype archetype in System.Enum.GetValues(typeof(WeaponArchetype)))
                if (!baseArchetypes.Contains(archetype)) { Debug.LogError(path + ": no base weapon covers archetype '" + archetype + "'."); failed = true; }

            var enemyRoles = new HashSet<EnemyRole>();
            foreach (EnemyData enemy in catalog.enemies ?? new EnemyData[0])
            {
                if (enemy == null) continue;
                if (enemy.health <= 0f || enemy.moveSpeed < 0f || enemy.damage < 0f || enemy.experienceReward < 0f)
                { Debug.LogError(path + ": enemy '" + enemy.id + "' has invalid combat/reward values."); failed = true; }
                if (!enemyRoles.Add(enemy.role)) { Debug.LogError(path + ": duplicate enemy role '" + enemy.role + "'."); failed = true; }
            }
            foreach (EnemyRole role in System.Enum.GetValues(typeof(EnemyRole)))
                if (!enemyRoles.Contains(role)) { Debug.LogError(path + ": no enemy definition covers role '" + role + "'."); failed = true; }

            foreach (PassiveData passive in catalog.passives ?? new PassiveData[0])
            {
                UpgradeKind expectedKind = passive == null ? UpgradeKind.Heal : passive.stat switch
                {
                    PassiveStat.MaxHealth => UpgradeKind.MaxHealth,
                    PassiveStat.MoveSpeed => UpgradeKind.MoveSpeed,
                    PassiveStat.Damage => UpgradeKind.Damage,
                    PassiveStat.AttackSpeed => UpgradeKind.AttackSpeed,
                    PassiveStat.ExperienceGain => UpgradeKind.ExperienceGain,
                    _ => UpgradeKind.CooldownReduction
                };
                bool hasUpgrade = false;
                if (passive != null)
                    foreach (UpgradeData upgrade in catalog.upgrades ?? new UpgradeData[0])
                        if (upgrade != null && upgrade.id == passive.id && upgrade.kind == expectedKind) { hasUpgrade = true; break; }
                if (passive == null || passive.valuePerLevel < 0f || passive.maxLevel < 1 || !hasUpgrade)
                { Debug.LogError(path + ": passive definition is invalid or lacks a matching functional upgrade."); failed = true; }
            }
            foreach (SurvivorData survivor in catalog.survivors ?? new SurvivorData[0])
                if (survivor != null && (survivor.maxHealth <= 0f || survivor.moveSpeed <= 0f))
                { Debug.LogError(path + ": survivor '" + survivor.id + "' has invalid base stats."); failed = true; }
            foreach (UpgradeData upgrade in catalog.upgrades ?? new UpgradeData[0])
                if (upgrade != null && (upgrade.maxLevel < 1 || upgrade.amount < 0f))
                { Debug.LogError(path + ": upgrade '" + upgrade.id + "' has an invalid level cap or negative amount."); failed = true; }
            foreach (AchievementData achievement in catalog.achievements ?? new AchievementData[0])
                if (achievement != null && (achievement.threshold < 1 || achievement.shardReward < 0))
                { Debug.LogError(path + ": achievement '" + achievement.id + "' has an invalid threshold or reward."); failed = true; }
            if (catalog.stageBossTime <= 0f || catalog.bossHealth <= 0f || catalog.ashfallSurgeInterval <= 0f || catalog.ashfallSurgeDuration <= 0f || catalog.ashfallSurgeDuration >= catalog.ashfallSurgeInterval)
            { Debug.LogError(path + ": stage boss/surge timing or boss health values are invalid."); failed = true; }
            if (catalog.ashShardsPerKill < 0 || catalog.ashShardsBossClearBonus < 0 || catalog.ashfallSurgeShardReward < 0 || catalog.ashfallSurgeExperienceMultiplier < 1f)
            { Debug.LogError(path + ": reward or Ashfall XP multiplier values are invalid."); failed = true; }
            return failed;
        }

        static bool CheckSurvivorReferences(AshfallContentCatalog catalog, string path)
        {
            bool failed = false;
            foreach (SurvivorData survivor in catalog.survivors ?? new SurvivorData[0])
            {
                if (survivor == null) continue;
                if (!ContainsWeapon(catalog, survivor.startingWeaponId)) { Debug.LogError(path + ": survivor '" + survivor.id + "' references missing weapon '" + survivor.startingWeaponId + "'."); failed = true; }
                if (!ContainsPassive(catalog, survivor.startingPassiveId)) { Debug.LogError(path + ": survivor '" + survivor.id + "' references missing passive '" + survivor.startingPassiveId + "'."); failed = true; }
            }
            return failed;
        }

        static bool CheckUpgradeReferences(AshfallContentCatalog catalog, string path)
        {
            bool failed = false;
            foreach (UpgradeData upgrade in catalog.upgrades ?? new UpgradeData[0])
            {
                if (upgrade == null) continue;
                if (upgrade.kind == UpgradeKind.AcquireWeapon && !ContainsWeapon(catalog, upgrade.weaponId))
                { Debug.LogError(path + ": upgrade '" + upgrade.id + "' references missing weapon '" + upgrade.weaponId + "'."); failed = true; }
                if (upgrade.kind == UpgradeKind.EvolveWeapon)
                {
                    if (!ContainsWeapon(catalog, upgrade.weaponId) || !ContainsWeapon(catalog, upgrade.evolvedWeaponId) || !IsEvolutionWeapon(catalog, upgrade.evolvedWeaponId))
                    { Debug.LogError(path + ": evolution '" + upgrade.id + "' has a missing base/evolved weapon reference or target is not marked as an evolution."); failed = true; }
                    if (!ContainsPassive(catalog, upgrade.requiredPassiveId) || upgrade.requiredPassiveLevel < 1)
                    { Debug.LogError(path + ": evolution '" + upgrade.id + "' has an invalid passive requirement."); failed = true; }
                }
            }
            return failed;
        }

        static bool ContainsWeapon(AshfallContentCatalog catalog, string id)
        {
            foreach (WeaponData item in catalog.weapons ?? new WeaponData[0]) if (item != null && item.id == id) return true;
            return false;
        }
        static bool IsEvolutionWeapon(AshfallContentCatalog catalog, string id)
        {
            foreach (WeaponData item in catalog.weapons ?? new WeaponData[0]) if (item != null && item.id == id && item.isEvolution) return true;
            return false;
        }
        static bool ContainsPassive(AshfallContentCatalog catalog, string id)
        {
            foreach (PassiveData item in catalog.passives ?? new PassiveData[0]) if (item != null && item.id == id) return true;
            return false;
        }
    }
}
#endif
