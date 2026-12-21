using System;
using UnityEngine;

namespace AshfallSurvivors
{
    public enum WeaponArchetype { Projectile, Directional, Area, Orbit, Chain, GroundTargeted }
    public enum EnemyRole { Swarm, Fast, Heavy, Ranged, Special, Elite }
    public enum PassiveStat { MaxHealth, MoveSpeed, Damage, AttackSpeed, ExperienceGain, CooldownReduction }
    public enum UpgradeKind { Damage, AttackSpeed, MoveSpeed, MaxHealth, Heal, ExperienceGain, CooldownReduction, AcquireWeapon, EvolveWeapon }
    public enum AchievementCondition { TotalRuns, BossesDefeated, TotalKills, HighestLevel, AshfallSurgesSurvived }

    [Serializable]
    public sealed class WeaponData
    {
        public string id = "cinderbolt";
        public string displayName = "Cinderbolt";
        public WeaponArchetype archetype;
        [TextArea] public string description = "A focused ash projectile seeks the nearest threat.";
        [Min(0f)] public float damage = 18f;
        [Min(0.05f)] public float attackInterval = 0.8f;
        [Min(0f)] public float range = 14f;
        [Min(0f)] public float projectileSpeed = 18f;
        [Min(1)] public int maxLevel = 5;
        public int projectileCount = 1;
        [Range(0f, 1f)] public float projectileDamageMultiplier = 1f;
        [Range(-1f, 1f)] public float directionalDotThreshold = 0.3f;
        public bool isEvolution;
    }

    [Serializable]
    public sealed class EnemyData
    {
        public string id = "ashling";
        public string displayName = "Ashling";
        public EnemyRole role;
        [Min(1f)] public float health = 30f;
        [Min(0f)] public float moveSpeed = 2f;
        [Min(0f)] public float damage = 8f;
        [Min(0f)] public float experienceReward = 2f;
        public Vector3 prototypeScale = new Vector3(1f, 1f, 1f);
        public Color prototypeTint = new Color(0.48f, 0.25f, 0.2f);
    }

    [Serializable]
    public sealed class PassiveData
    {
        public string id = "vitality";
        public string displayName = "Ashbound Vitality";
        public PassiveStat stat;
        [TextArea] public string description;
        public float valuePerLevel = 0.1f;
        [Min(1)] public int maxLevel = 5;
    }

    [Serializable]
    public sealed class SurvivorData
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        [Min(1f)] public float maxHealth = 100f;
        [Min(0.1f)] public float moveSpeed = 6f;
        public string startingWeaponId;
        public string startingPassiveId;
        public string unlockCondition = "Available from the start";
    }

    [Serializable]
    public sealed class UpgradeData
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public UpgradeKind kind;
        public string weaponId;
        public string evolvedWeaponId;
        public string requiredPassiveId;
        public int requiredPassiveLevel = 3;
        public float amount;
        [Min(1)] public int maxLevel = 5;
    }

    [Serializable]
    public sealed class AchievementData
    {
        public string id;
        public string displayName;
        [TextArea] public string description;
        public AchievementCondition condition;
        [Min(1)] public int threshold = 1;
        [Min(0)] public int shardReward;
    }

    [CreateAssetMenu(fileName = "AshfallContent", menuName = "Ashfall Survivors/Content Catalog")]
    public sealed class AshfallContentCatalog : ScriptableObject
    {
        public SurvivorData[] survivors =
        {
            new SurvivorData { id = "mara", displayName = "Mara Venn", description = "A disciplined pathfinder who excels at keeping distance.", maxHealth = 100f, moveSpeed = 6.2f, startingWeaponId = "cinderbolt", startingPassiveId = "fleetfoot" },
            new SurvivorData { id = "bram", displayName = "Bram Korr", description = "A hardened warden who can withstand punishing encounters.", maxHealth = 125f, moveSpeed = 5.6f, startingWeaponId = "cinderbolt", startingPassiveId = "vitality" }
        };

        public WeaponData[] weapons =
        {
            new WeaponData { id = "cinderbolt", displayName = "Cinderbolt", archetype = WeaponArchetype.Projectile, damage = 18f, attackInterval = 0.8f, range = 14f, projectileSpeed = 18f },
            new WeaponData { id = "gravecleaver", displayName = "Gravecleaver", description = "Sweeps a cone toward the nearest foe. Vitality rank 3 unlocks Last Rite.", archetype = WeaponArchetype.Directional, damage = 30f, attackInterval = 1.15f, range = 3.5f, projectileSpeed = 0f },
            new WeaponData { id = "emberwake", displayName = "Emberwake", description = "Ignites an area around the nearest enemy, hitting every foe in the blast.", archetype = WeaponArchetype.Area, damage = 14f, attackInterval = 2.4f, range = 6f, projectileSpeed = 0f },
            new WeaponData { id = "orbitshard", displayName = "Orbit Shard", description = "Two orbiting shards strike a nearby enemy at short intervals.", archetype = WeaponArchetype.Orbit, damage = 12f, attackInterval = 0.45f, range = 3f, projectileSpeed = 0f },
            new WeaponData { id = "chainbrand", displayName = "Chainbrand", description = "Lightning jumps between up to four foes, losing power with each jump.", archetype = WeaponArchetype.Chain, damage = 15f, attackInterval = 1.5f, range = 11f, projectileSpeed = 0f },
            new WeaponData { id = "graveflare", displayName = "Graveflare", description = "Marks the ground beneath a foe. After 0.7 seconds the mark explodes.", archetype = WeaponArchetype.GroundTargeted, damage = 42f, attackInterval = 2.8f, range = 12f, projectileSpeed = 0f },
            new WeaponData { id = "ashstorm", displayName = "Ashstorm", archetype = WeaponArchetype.Projectile, description = "An evolved Cinderbolt that releases a three-shot fan.", damage = 30f, attackInterval = 0.72f, range = 17f, projectileSpeed = 20f, projectileCount = 3, projectileDamageMultiplier = 0.6f, isEvolution = true },
            new WeaponData { id = "last_rite", displayName = "Last Rite", archetype = WeaponArchetype.Directional, description = "An evolved Gravecleaver with a broad, punishing sweep.", damage = 44f, attackInterval = 0.9f, range = 4.4f, projectileSpeed = 0f, directionalDotThreshold = -0.05f, isEvolution = true }
        };

        public PassiveData[] passives =
        {
            new PassiveData { id = "vitality", displayName = "Ashbound Vitality", stat = PassiveStat.MaxHealth, description = "Raises maximum health.", valuePerLevel = 15f },
            new PassiveData { id = "fleetfoot", displayName = "Fleetfoot", stat = PassiveStat.MoveSpeed, description = "Improves movement speed.", valuePerLevel = 0.3f },
            new PassiveData { id = "tempered", displayName = "Tempered Edge", stat = PassiveStat.Damage, description = "Increases weapon damage.", valuePerLevel = 0.08f },
            new PassiveData { id = "quickening", displayName = "Quickening Sigil", stat = PassiveStat.AttackSpeed, description = "Reduces weapon attack interval.", valuePerLevel = 0.06f },
            new PassiveData { id = "collector", displayName = "Grave Collector", stat = PassiveStat.ExperienceGain, description = "Increases experience gained.", valuePerLevel = 0.1f },
            new PassiveData { id = "cooldown", displayName = "Cinder Clock", stat = PassiveStat.CooldownReduction, description = "Reduces weapon cooldowns.", valuePerLevel = 0.05f }
        };

        public EnemyData[] enemies =
        {
            new EnemyData { id = "ashling", displayName = "Ashling", role = EnemyRole.Swarm, health = 30f, moveSpeed = 2.1f, damage = 8f, experienceReward = 1.5f, prototypeScale = new Vector3(1f, 1f, 1f), prototypeTint = new Color(0.48f, 0.25f, 0.2f) },
            new EnemyData { id = "cinderstalker", displayName = "Cinderstalker", role = EnemyRole.Fast, health = 21f, moveSpeed = 3.4f, damage = 7f, experienceReward = 1.8f, prototypeScale = new Vector3(0.8f, 0.8f, 0.8f), prototypeTint = new Color(0.67f, 0.3f, 0.12f) },
            new EnemyData { id = "slagbound", displayName = "Slagbound", role = EnemyRole.Heavy, health = 75f, moveSpeed = 1.35f, damage = 15f, experienceReward = 3.2f, prototypeScale = new Vector3(1.5f, 1.6f, 1.5f), prototypeTint = new Color(0.25f, 0.28f, 0.3f) },
            new EnemyData { id = "ashcaller", displayName = "Ashcaller", role = EnemyRole.Ranged, health = 40f, moveSpeed = 1.6f, damage = 10f, experienceReward = 2.4f, prototypeTint = new Color(0.38f, 0.23f, 0.48f) },
            new EnemyData { id = "hollowmire", displayName = "Hollowmire", role = EnemyRole.Special, health = 48f, moveSpeed = 1.9f, damage = 11f, experienceReward = 2.8f, prototypeTint = new Color(0.2f, 0.42f, 0.34f) },
            new EnemyData { id = "cinderelite", displayName = "Cinder Elite", role = EnemyRole.Elite, health = 140f, moveSpeed = 2.15f, damage = 18f, experienceReward = 7f, prototypeScale = new Vector3(1.35f, 1.5f, 1.35f), prototypeTint = new Color(0.72f, 0.13f, 0.08f) }
        };

        public UpgradeData[] upgrades =
        {
            new UpgradeData { id = "tempered", displayName = "Tempered Edge", description = "Increase weapon damage by 8%.", kind = UpgradeKind.Damage, amount = 0.08f, maxLevel = 5 },
            new UpgradeData { id = "quickening", displayName = "Quickening Sigil", description = "Attack 6% faster.", kind = UpgradeKind.AttackSpeed, amount = 0.06f, maxLevel = 5 },
            new UpgradeData { id = "fleetfoot", displayName = "Fleetfoot", description = "Increase movement speed.", kind = UpgradeKind.MoveSpeed, amount = 0.3f, maxLevel = 5 },
            new UpgradeData { id = "vitality", displayName = "Ashbound Vitality", description = "Gain maximum health and heal by the same amount.", kind = UpgradeKind.MaxHealth, amount = 15f, maxLevel = 5 },
            new UpgradeData { id = "field_dressing", displayName = "Field Dressing", description = "Restore health immediately.", kind = UpgradeKind.Heal, amount = 30f, maxLevel = 99 },
            new UpgradeData { id = "collector", displayName = "Grave Collector", description = "Gain 10% more experience from pickups.", kind = UpgradeKind.ExperienceGain, amount = 0.10f, maxLevel = 5 },
            new UpgradeData { id = "cooldown", displayName = "Cinder Clock", description = "Reduce weapon cooldowns by 5%.", kind = UpgradeKind.CooldownReduction, amount = 0.05f, maxLevel = 5 },
            new UpgradeData { id = "acquire_gravecleaver", displayName = "Gravecleaver", description = "Unlock a sweeping directional strike.", kind = UpgradeKind.AcquireWeapon, weaponId = "gravecleaver", maxLevel = 1 },
            new UpgradeData { id = "acquire_emberwake", displayName = "Emberwake", description = "Unlock a blast centered on the nearest enemy.", kind = UpgradeKind.AcquireWeapon, weaponId = "emberwake", maxLevel = 1 },
            new UpgradeData { id = "acquire_orbitshard", displayName = "Orbit Shard", description = "Unlock orbiting blades that strike nearby threats.", kind = UpgradeKind.AcquireWeapon, weaponId = "orbitshard", maxLevel = 1 },
            new UpgradeData { id = "acquire_chainbrand", displayName = "Chainbrand", description = "Unlock a bolt that jumps between enemies.", kind = UpgradeKind.AcquireWeapon, weaponId = "chainbrand", maxLevel = 1 },
            new UpgradeData { id = "acquire_graveflare", displayName = "Graveflare", description = "Unlock a delayed ground-targeted explosion.", kind = UpgradeKind.AcquireWeapon, weaponId = "graveflare", maxLevel = 1 },
            new UpgradeData { id = "evolve_cinderbolt", displayName = "Weapon Evolution: Ashstorm", description = "Evolve Cinderbolt after Tempered Edge reaches rank 3.", kind = UpgradeKind.EvolveWeapon, weaponId = "cinderbolt", evolvedWeaponId = "ashstorm", requiredPassiveId = "tempered", requiredPassiveLevel = 3, maxLevel = 1 },
            new UpgradeData { id = "evolve_gravecleaver", displayName = "Weapon Evolution: Last Rite", description = "Evolve Gravecleaver after Ashbound Vitality reaches rank 3.", kind = UpgradeKind.EvolveWeapon, weaponId = "gravecleaver", evolvedWeaponId = "last_rite", requiredPassiveId = "vitality", requiredPassiveLevel = 3, maxLevel = 1 }
        };

        public string firstStageId = "ashen_verge";
        public string firstStageName = "The Ashen Verge";
        [TextArea] public string firstStageDescription = "A shattered frontier buried under supernatural ash. Survive the escalating swarm and confront the Ash Warden.";
        public float ashfallSurgeInterval = 52f;
        public float ashfallSurgeDuration = 16f;
        public AchievementData[] achievements =
        {
            new AchievementData { id = "first_run", displayName = "First Steps", description = "Complete your first run.", condition = AchievementCondition.TotalRuns, threshold = 1, shardReward = 20 },
            new AchievementData { id = "warden_slayer", displayName = "Warden Slayer", description = "Defeat the Ash Warden.", condition = AchievementCondition.BossesDefeated, threshold = 1, shardReward = 60 },
            new AchievementData { id = "swarm_breaker", displayName = "Swarm Breaker", description = "Defeat 100 enemies across all runs.", condition = AchievementCondition.TotalKills, threshold = 100, shardReward = 40 },
            new AchievementData { id = "veteran", displayName = "Ash Veteran", description = "Reach level 10 in a single run.", condition = AchievementCondition.HighestLevel, threshold = 10, shardReward = 30 },
            new AchievementData { id = "surge_walker", displayName = "Surge Walker", description = "Survive three Ashfall Surges across your runs.", condition = AchievementCondition.AshfallSurgesSurvived, threshold = 3, shardReward = 35 }
        };

        public float stageBossTime = 300f;
        public float bossHealth = 900f;
        [Min(0)] public int ashShardsPerKill = 1;
        [Min(0)] public int ashShardsBossClearBonus = 50;
        [Min(0)] public int ashfallSurgeShardReward = 8;
        [Min(0f)] public float ashfallSurgeExperienceMultiplier = 1.35f;
        [Min(0f)] public float permanentResourceGainPerRank = 0.1f;
    }
}
