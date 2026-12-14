using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Level-up card selection and application. Selection is weighted, seeded, never offers a
    /// duplicate or an over-stacked card, validates prerequisites, and filters cards that would do
    /// nothing for the current build ("protection against irrelevant offers").
    /// </summary>
    public static class UpgradeSystem
    {
        public const int MaxSecondaries = 2;
        public const int EvolutionFamilyUpgrades = 3;

        /// <summary>XP needed to advance from <paramref name="level"/> to the next level.</summary>
        public static float XpForLevel(int level)
        {
            float l = Math.Max(1, level);
            return 5f + 2.2f * l + 0.12f * l * l;
        }

        public static float RarityWeight(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return 1f;
                case Rarity.Rare: return 0.62f;
                case Rarity.Epic: return 0.34f;
                default: return 0.2f;
            }
        }

        // -----------------------------------------------------------------------------------------
        //  Eligibility
        // -----------------------------------------------------------------------------------------

        public static bool OwnsWeapon(Player p, string weaponId)
        {
            if (weaponId == null) return true;
            if (p.Primary != null && p.Primary.Def.Id == weaponId) return true;
            for (int i = 0; i < p.Secondaries.Count; i++) if (p.Secondaries[i].Def.Id == weaponId) return true;
            return false;
        }

        public static bool IsEligible(GameSim sim, Player p, UpgradeDef u)
        {
            if (u.Category == UpgradeCategory.Consolation) return false;      // only offered as a fallback
            if (p.UpgradeStacks[u.Index] >= u.MaxStacks) return false;
            if (u.SurvivalOnly && sim.Config.Mode != GameMode.Survival) return false;
            if (u.MinPlayerLevel > p.Level) return false;
            if (u.UnlockCondition != null && sim.Config.Unlocks != null && !sim.Config.Unlocks.Contains(u.UnlockCondition)) return false;

            switch (u.Category)
            {
                case UpgradeCategory.Primary:
                    if (p.Primary.Def.Id != u.WeaponId) return false;
                    break;
                case UpgradeCategory.Evolution:
                    if (p.Primary.Def.Id != u.WeaponId || p.Evolved) return false;
                    if (p.PrimaryUpgradesOwned < u.RequiresFamilyUpgrades) return false;
                    break;
                case UpgradeCategory.Secondary:
                    if (!OwnsWeapon(p, u.WeaponId)) return false;
                    break;
                case UpgradeCategory.NewSecondary:
                    if (p.Secondaries.Count >= MaxSecondaries || OwnsWeapon(p, u.WeaponId)) return false;
                    break;
                case UpgradeCategory.Synergy:
                    if (u.NeedsElementA != Element.None && (p.Elements & u.NeedsElementA) == 0) return false;
                    if (u.NeedsElementB != Element.None && (p.Elements & u.NeedsElementB) == 0) return false;
                    if (u.NeedsWeaponId != null && !OwnsWeapon(p, u.NeedsWeaponId)) return false;
                    break;
            }

            for (int i = 0; i < u.Requires.Length; i++) if (p.Stacks(u.Requires[i]) <= 0) return false;
            for (int i = 0; i < u.Incompatible.Length; i++) if (p.Stacks(u.Incompatible[i]) > 0) return false;
            return IsRelevant(sim, p, u);
        }

        /// <summary>Filters cards that would have no effect on the current build.</summary>
        public static bool IsRelevant(GameSim sim, Player p, UpgradeDef u)
        {
            for (int i = 0; i < u.Mods.Length; i++)
            {
                switch (u.Mods[i].stat)
                {
                    case Stat.ShieldRegen:
                    case Stat.ZenShieldRestore:
                        if (p.MaxShields <= 0) return false;
                        break;
                    case Stat.DroneBoost:
                        if (p.Secondaries.Count == 0) return false;
                        break;
                    case Stat.ExtraProjectiles:
                        if (p.Primary.Def.IsBeam && !BeamUsesExtraProjectiles(p.Primary.Def.Id)) return false;
                        break;
                    case Stat.MaxHealth:
                        if (sim.Diff.Level == Difficulty.Impossible) return false;      // one heart is the point of the mode
                        break;
                    case Stat.SynCelestial:
                        break;
                }
            }
            return true;
        }

        private static bool BeamUsesExtraProjectiles(string weaponId)
        {
            // Every beam family converts "extra projectiles" into side beams / extra chains (see BeamPrimaries.cs).
            return true;
        }

        public static float WeightFor(GameSim sim, Player p, UpgradeDef u)
        {
            float w = u.Weight * RarityWeight(u.Rarity);
            switch (u.Category)
            {
                case UpgradeCategory.Primary: w *= 1.7f; break;
                case UpgradeCategory.Evolution: w *= 14f; break;                 // once earned it should turn up promptly
                case UpgradeCategory.Synergy: w *= 5f; break;
                case UpgradeCategory.Secondary: w *= 1.25f; break;
                case UpgradeCategory.NewSecondary: w *= p.Secondaries.Count == 0 ? 1.6f : 0.8f; break;
                case UpgradeCategory.Core: w *= 0.8f; break;
            }
            // Gentle catch-up: hurt players see more defensive cards.
            if (u.Group == PerkGroup.Defence && p.Hp <= Math.Max(1, p.MaxHp / 2)) w *= 1.6f;
            // Stacking an owned card is slightly less likely than discovering a new one (build diversity).
            if (p.UpgradeStacks[u.Index] > 0) w *= 0.85f;
            return w;
        }

        // -----------------------------------------------------------------------------------------
        //  Rolling
        // -----------------------------------------------------------------------------------------

        public static void RollChoices(GameSim sim, Player p, int count)
        {
            p.Choices.Clear();
            IReadOnlyList<UpgradeDef> all = Content.Upgrades;
            List<UpgradeDef> pool = new List<UpgradeDef>(64);
            List<float> weights = new List<float>(64);
            for (int i = 0; i < all.Count; i++)
            {
                UpgradeDef u = all[i];
                if (!IsEligible(sim, p, u)) continue;
                pool.Add(u);
                weights.Add(WeightFor(sim, p, u));
            }

            Rng rng = sim.UpgradeRng;

            // Slot one favours the primary weapon family so a build always has a way to grow its main gun.
            if (pool.Count > 0 && rng.NextFloat() < 0.75f)
            {
                float total = 0f;
                for (int i = 0; i < pool.Count; i++) if (IsPrimaryFamily(pool[i])) total += weights[i];
                if (total > 0f)
                {
                    float r = rng.NextFloat() * total;
                    for (int i = 0; i < pool.Count; i++)
                    {
                        if (!IsPrimaryFamily(pool[i])) continue;
                        r -= weights[i];
                        if (r <= 0f) { Take(p, pool, weights, i); break; }
                    }
                }
            }

            while (p.Choices.Count < count && pool.Count > 0)
            {
                float total = 0f;
                for (int i = 0; i < pool.Count; i++) total += weights[i];
                if (total <= 0f) break;
                float r = rng.NextFloat() * total;
                int pick = pool.Count - 1;
                for (int i = 0; i < pool.Count; i++)
                {
                    r -= weights[i];
                    if (r <= 0f) { pick = i; break; }
                }
                Take(p, pool, weights, pick);
            }

            // Pool exhausted (very long survival runs): pad with consolation cards so a level-up is never empty.
            if (p.Choices.Count < count)
            {
                for (int i = 0; i < all.Count && p.Choices.Count < count; i++)
                {
                    if (all[i].Category == UpgradeCategory.Consolation && !p.Choices.Contains(all[i])) p.Choices.Add(all[i]);
                }
            }

            // Present in a stable order: rarest last so the eye lands on it.
            if (p.Choices.Count > 1 && rng.NextFloat() < 0.5f) { UpgradeDef t = p.Choices[0]; p.Choices[0] = p.Choices[p.Choices.Count - 1]; p.Choices[p.Choices.Count - 1] = t; }
        }

        private static bool IsPrimaryFamily(UpgradeDef u) => u.Category == UpgradeCategory.Primary || u.Category == UpgradeCategory.Evolution;

        private static void Take(Player p, List<UpgradeDef> pool, List<float> weights, int i)
        {
            p.Choices.Add(pool[i]);
            pool.RemoveAt(i);
            weights.RemoveAt(i);
        }

        // -----------------------------------------------------------------------------------------
        //  Applying
        // -----------------------------------------------------------------------------------------

        public static bool GrantSecondary(GameSim sim, Player p, WeaponDef wd)
        {
            if (wd == null || wd.Slot != WeaponSlot.Secondary) return false;
            if (p.Secondaries.Count >= MaxSecondaries || OwnsWeapon(p, wd.Id)) return false;
            SecondaryWeapon w = WeaponFactory.CreateSecondary(wd.Id);
            if (w == null) return false;
            p.Secondaries.Add(w);
            p.Mods[wd.OwnedStat] = 1f;
            p.Elements |= wd.Elements;
            return true;
        }

        /// <summary>Applies one stack of an upgrade. Works outside the card flow too (tests, Boss Rush loadouts).</summary>
        public static bool Apply(GameSim sim, Player p, UpgradeDef u)
        {
            if (u == null) return false;
            if (u.Category == UpgradeCategory.Consolation)
            {
                if (u.InstantHeal > 0) sim.HealPlayer(p, u.InstantHeal);
                if (u.InstantCoins > 0) p.CoinsCollected += u.InstantCoins;
                if (u.InstantZen > 0f) sim.AddZen(p, u.InstantZen);
                sim.Events.Add(SimEventType.UpgradeChosen, p.X, p.Y, 0f, 0f, p.Index, u.Index);
                return true;
            }
            if (p.UpgradeStacks[u.Index] >= u.MaxStacks) return false;

            if (u.Category == UpgradeCategory.NewSecondary)
            {
                if (!GrantSecondary(sim, p, Content.Weapon(u.WeaponId))) return false;
            }

            bool first = p.UpgradeStacks[u.Index] == 0;
            p.UpgradeStacks[u.Index]++;
            if (first) p.Owned.Add(u);
            for (int i = 0; i < u.Mods.Length; i++)
            {
                StatMod m = u.Mods[i];
                // NewSecondary cards carry the weapon's Owned stat, which GrantSecondary has already set.
                if (u.Category == UpgradeCategory.NewSecondary && p.Mods[m.stat] >= 1f && m.value >= 1f && IsOwnedStat(m.stat)) continue;
                p.Mods.Add(m.stat, m.value);
                switch (m.stat)
                {
                    case Stat.EmergencyRecovery: p.EmergencyCharges += (int)Math.Round(m.value); break;
                    case Stat.Rerolls: p.RerollsLeft += (int)Math.Round(m.value); p.RerollsGranted += (int)Math.Round(m.value); break;
                }
            }
            p.Elements |= u.GrantsElements;

            if (u.Category == UpgradeCategory.Primary)
            {
                if (first) p.PrimaryUpgradesOwned++;
                p.WeaponLevel++;
            }
            else if (u.Category == UpgradeCategory.Evolution)
            {
                p.Evolved = true;
                p.WeaponLevel += 2;
                sim.Stats.Evolved = true;
                sim.Events.Add(SimEventType.WeaponEvolved, p.X, p.Y, 0f, 0f, p.Index, u.Index);
            }

            p.RecomputeStats(sim.Diff);
            sim.Events.Add(SimEventType.UpgradeChosen, p.X, p.Y, 0f, 0f, p.Index, u.Index);
            return true;
        }

        private static bool IsOwnedStat(Stat s)
        {
            return s == Stat.MissileOwned || s == Stat.BladeOwned || s == Stat.DroneOwned || s == Stat.GravityOwned ||
                   s == Stat.MineOwned || s == Stat.SatelliteOwned || s == Stat.StarBombOwned || s == Stat.ShieldEmitterOwned;
        }

        public static bool Apply(GameSim sim, Player p, string upgradeId) => Apply(sim, p, Content.Upgrade(upgradeId));
    }
}
