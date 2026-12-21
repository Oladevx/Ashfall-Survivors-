using System.Collections.Generic;
using UnityEngine;

namespace AshfallSurvivors
{
    public sealed class RunUpgradeSystem : MonoBehaviour
    {
        const int MaxWeaponSlots = 6;
        readonly Dictionary<string, int> levels = new Dictionary<string, int>();
        readonly List<UpgradeData> scratch = new List<UpgradeData>();
        readonly List<AutoWeapon> weapons = new List<AutoWeapon>();
        PlayerController movement;
        PlayerHealth health;
        PlayerExperience experience;
        AshfallContentCatalog catalog;
        float permanentDamageBonus;

        public void Configure(PlayerController playerMovement, PlayerHealth playerHealth, AutoWeapon startingWeapon, PlayerExperience playerExperience, AshfallContentCatalog content, float startDamageBonus = 0f)
        {
            movement = playerMovement; health = playerHealth; experience = playerExperience; catalog = content; permanentDamageBonus = startDamageBonus;
            weapons.Clear();
            if (startingWeapon != null) weapons.Add(startingWeapon);
        }

        public bool ApplyStartingPassive(string passiveId)
        {
            if (string.IsNullOrEmpty(passiveId) || catalog == null || catalog.upgrades == null) return false;
            foreach (UpgradeData passive in catalog.upgrades)
            {
                if (passive == null || passive.id != passiveId || passive.kind == UpgradeKind.AcquireWeapon || passive.kind == UpgradeKind.EvolveWeapon) continue;
                levels[passive.id] = Mathf.Max(1, LevelOf(passive.id));
                ApplyEffect(passive);
                return true;
            }
            return false;
        }

        public List<UpgradeData> Draft(int count)
        {
            scratch.Clear();
            if (catalog == null || catalog.upgrades == null) return new List<UpgradeData>();
            foreach (UpgradeData offer in catalog.upgrades)
            {
                if (offer == null || string.IsNullOrWhiteSpace(offer.id)) continue;
                if (LevelOf(offer.id) >= offer.maxLevel) continue;
                if (offer.kind == UpgradeKind.AcquireWeapon && !CanAcquireWeapon(offer.weaponId)) continue;
                if (offer.kind == UpgradeKind.EvolveWeapon && !CanEvolve(offer)) continue;
                scratch.Add(offer);
            }
            for (int i = scratch.Count - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (scratch[i], scratch[swap]) = (scratch[swap], scratch[i]);
            }
            if (scratch.Count > count) scratch.RemoveRange(count, scratch.Count - count);
            return new List<UpgradeData>(scratch);
        }

        public int LevelOf(string id) => levels.TryGetValue(id, out int value) ? value : 0;

        public void Apply(UpgradeData offer)
        {
            if (offer == null || offer.maxLevel <= LevelOf(offer.id)) return;
            if (offer.kind == UpgradeKind.AcquireWeapon && !CanAcquireWeapon(offer.weaponId)) return;
            if (offer.kind == UpgradeKind.EvolveWeapon && !CanEvolve(offer)) return;
            levels[offer.id] = LevelOf(offer.id) + 1;
            ApplyEffect(offer);
        }

        void ApplyEffect(UpgradeData offer)
        {
            switch (offer.kind)
            {
                case UpgradeKind.Damage:
                    foreach (AutoWeapon item in weapons) item?.IncreaseDamagePercent(offer.amount);
                    break;
                case UpgradeKind.AttackSpeed:
                case UpgradeKind.CooldownReduction:
                    foreach (AutoWeapon item in weapons) item?.ImproveRate(1f - offer.amount);
                    break;
                case UpgradeKind.MoveSpeed: movement?.AddMoveSpeed(offer.amount); break;
                case UpgradeKind.MaxHealth: health?.IncreaseMaxHealth(offer.amount); break;
                case UpgradeKind.Heal: health?.Heal(offer.amount); break;
                case UpgradeKind.ExperienceGain: experience?.AddExperienceMultiplier(offer.amount); break;
                case UpgradeKind.AcquireWeapon: AddWeapon(offer.weaponId); break;
                case UpgradeKind.EvolveWeapon: EvolveWeapon(offer.weaponId, offer.evolvedWeaponId); break;
            }
        }

        bool CanEvolve(UpgradeData offer)
        {
            if (catalog == null || catalog.weapons == null || offer == null || LevelOf(offer.requiredPassiveId) < offer.requiredPassiveLevel) return false;
            if (FindWeapon(offer.weaponId) == null || FindWeapon(offer.evolvedWeaponId) != null) return false;
            foreach (WeaponData data in catalog.weapons)
                if (data != null && data.id == offer.evolvedWeaponId && data.isEvolution) return true;
            return false;
        }

        AutoWeapon FindWeapon(string id)
        {
            foreach (AutoWeapon item in weapons)
                if (item != null && item.Definition != null && item.Definition.id == id) return item;
            return null;
        }

        void EvolveWeapon(string baseId, string evolvedId)
        {
            AutoWeapon instance = FindWeapon(baseId);
            if (instance == null) return;
            foreach (WeaponData data in catalog.weapons ?? new WeaponData[0])
            {
                if (data == null || data.id != evolvedId) continue;
                instance.Configure(data);
                ApplyAccumulatedWeaponBuffs(instance);
                return;
            }
        }

        void ApplyAccumulatedWeaponBuffs(AutoWeapon instance)
        {
            instance.IncreaseDamagePercent(permanentDamageBonus);
            foreach (UpgradeData upgrade in catalog.upgrades ?? new UpgradeData[0])
            {
                if (upgrade == null) continue;
                int rank = LevelOf(upgrade.id);
                if (upgrade.kind == UpgradeKind.Damage)
                    for (int i = 0; i < rank; i++) instance.IncreaseDamagePercent(upgrade.amount);
                else if (upgrade.kind == UpgradeKind.AttackSpeed || upgrade.kind == UpgradeKind.CooldownReduction)
                    for (int i = 0; i < rank; i++) instance.ImproveRate(1f - upgrade.amount);
            }
        }

        bool CanAcquireWeapon(string id)
        {
            if (string.IsNullOrEmpty(id) || weapons.Count >= MaxWeaponSlots || catalog == null || catalog.weapons == null) return false;
            foreach (AutoWeapon item in weapons)
                if (item != null && item.Definition != null && item.Definition.id == id) return false;
            foreach (WeaponData data in catalog.weapons)
                if (data != null && data.id == id && !data.isEvolution) return true;
            return false;
        }

        void AddWeapon(string id)
        {
            if (!CanAcquireWeapon(id)) return;
            foreach (WeaponData data in catalog.weapons)
            {
                if (data == null || data.id != id) continue;
                AutoWeapon instance = gameObject.AddComponent<AutoWeapon>();
                instance.Configure(data);
                ApplyAccumulatedWeaponBuffs(instance);
                weapons.Add(instance);
                return;
            }
        }
    }
}
