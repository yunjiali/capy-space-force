using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// Proves that an upgrade card is wired into gameplay. The probe plays the same scripted,
    /// deterministic scenario twice — once without the card and once with it — and compares what
    /// happened. A card whose two runs are indistinguishable is a no-op and fails validation.
    /// Used by the automated tests and by the Editor content builder.
    /// </summary>
    public static class UpgradeProbe
    {
        public sealed class Loadout
        {
            public string AircraftId = "orange_fighter";
            public string PrimaryId;
            public readonly List<string> Secondaries = new List<string>();
            /// <summary>Upgrades owned in both runs (evolution prerequisites, required cards, element sources).</summary>
            public readonly List<string> Prerequisites = new List<string>();
            public GameMode Mode = GameMode.Practice;
        }

        public struct Signature
        {
            /// <summary>What happened in the world: positions, health, damage dealt, kills, hits taken …</summary>
            public ulong Behaviour;
            /// <summary>The player's derived statistics at the end of the run.</summary>
            public ulong Stats;
            public float DamageDealt;
            public int Kills, HitsTaken, ShieldsLost;
            public float SurvivedSeconds;
        }

        public const float ScenarioSeconds = 60f;
        public const float ApplyAtSeconds = 3f;

        /// <summary>Chooses an aircraft, weapons and prerequisite cards under which the upgrade can be taken and matters.</summary>
        public static Loadout LoadoutFor(UpgradeDef u)
        {
            Loadout l = new Loadout();
            if (u.SurvivalOnly) l.Mode = GameMode.Survival;
            switch (u.Category)
            {
                case UpgradeCategory.Primary:
                    l.PrimaryId = u.WeaponId;
                    break;
                case UpgradeCategory.Evolution:
                {
                    l.PrimaryId = u.WeaponId;
                    WeaponDef w = Content.Weapon(u.WeaponId);
                    for (int i = 0; i < w.UpgradeIds.Length && l.Prerequisites.Count < Math.Max(1, u.RequiresFamilyUpgrades); i++) l.Prerequisites.Add(w.UpgradeIds[i]);
                    break;
                }
                case UpgradeCategory.Secondary:
                    l.Secondaries.Add(u.WeaponId);
                    break;
                case UpgradeCategory.NewSecondary:
                    break;      // needs a free slot: start with no secondaries at all
                case UpgradeCategory.Synergy:
                    SolveSynergy(u, l);
                    break;
                default:
                    l.Secondaries.Add("homing_missiles");
                    ChooseRelevantPrimary(u, l);
                    break;
            }
            for (int i = 0; i < u.Requires.Length; i++) if (!l.Prerequisites.Contains(u.Requires[i])) l.Prerequisites.Add(u.Requires[i]);
            return l;
        }

        private static void ChooseRelevantPrimary(UpgradeDef u, Loadout l)
        {
            // Some perks only matter for certain weapons (blast radius needs explosions, for instance).
            for (int k = 0; k < u.Mods.Length; k++)
            {
                switch (u.Mods[k].stat)
                {
                    case Stat.BlastRadius: l.PrimaryId = "coconut_mortar"; return;
                    case Stat.DroneBoost: if (!l.Secondaries.Contains("companion_drones")) l.Secondaries.Add("companion_drones"); return;
                    case Stat.CorePrism: l.Prerequisites.Add("perk_crit_chance"); return;
                }
            }
        }

        private static void SolveSynergy(UpgradeDef u, Loadout l)
        {
            Element a = u.NeedsElementA, b = u.NeedsElementB;
            WeaponDef needed = u.NeedsWeaponId != null ? Content.Weapon(u.NeedsWeaponId) : null;
            Element have = Element.Zen;
            if (needed != null)
            {
                if (needed.Slot == WeaponSlot.Primary) l.PrimaryId = needed.Id; else l.Secondaries.Add(needed.Id);
                have |= needed.Elements;
            }
            // Primary first (it is the strongest source of an element), then a secondary, then a core.
            if (l.PrimaryId == null)
            {
                foreach (WeaponDef w in Content.Weapons)
                {
                    if (w.Slot != WeaponSlot.Primary) continue;
                    if (((w.Elements & a) != 0 && (have & a) == 0) || ((w.Elements & b) != 0 && (have & b) == 0)) { l.PrimaryId = w.Id; have |= w.Elements; break; }
                }
            }
            if (l.PrimaryId == null) l.PrimaryId = "orange_vulcan";
            foreach (Element need in new[] { a, b })
            {
                if (need == Element.None || (have & need) != 0) continue;
                bool found = false;
                foreach (WeaponDef w in Content.Weapons)
                {
                    if (w.Slot != WeaponSlot.Secondary || (w.Elements & need) == 0 || l.Secondaries.Count >= UpgradeSystem.MaxSecondaries) continue;
                    l.Secondaries.Add(w.Id); have |= w.Elements; found = true; break;
                }
                if (found) continue;
                foreach (UpgradeDef g in Content.Upgrades)
                {
                    if (g.Category != UpgradeCategory.Core || (g.GrantsElements & need) == 0) continue;
                    l.Prerequisites.Add(g.Id); have |= g.GrantsElements; break;
                }
            }
        }

        /// <summary>Plays the probe scenario and returns its signature.</summary>
        public static Signature Run(UpgradeDef u, bool apply, ulong seed = 2024UL)
        {
            Loadout l = LoadoutFor(u);
            SimConfig cfg = new SimConfig
            {
                Mode = l.Mode, WorldId = Content.Worlds[0].Id, Difficulty = Difficulty.Medium, Seed = seed, EmitEvents = false,
                Players = new[] { new PlayerSetup { AircraftId = l.AircraftId, PrimaryWeaponId = l.PrimaryId, SecondaryIds = l.Secondaries.ToArray() } }
            };
            GameSim sim = new GameSim(cfg);
            Player p = sim.Players[0];
            if (u.Category == UpgradeCategory.NewSecondary) p.Secondaries.Clear();
            for (int i = 0; i < l.Prerequisites.Count; i++) UpgradeSystem.Apply(sim, p, l.Prerequisites[i]);

            AutoPilot bot = new AutoPilot(seed + 5UL, 0.6f);
            InputFrame[] inputs = new InputFrame[2];
            int frames = (int)(ScenarioSeconds / Field.Dt), applyFrame = (int)(ApplyAtSeconds / Field.Dt);
            bool applied = false;
            int rerollsUsed = 0;
            ulong midState = 0UL;
            for (int f = 0; f < frames && !sim.Finished; f++)
            {
                float t = f * Field.Dt;
                // No level-up cards during the probe: the only difference between the two runs is the card under test.
                p.PendingLevelUps = 0;

                if (f == applyFrame)
                {
                    if (u.InstantHeal > 0 && p.Hp > 1) p.Hp -= 1;         // give a healing card something to heal
                    if (apply) applied = UpgradeSystem.Apply(sim, p, u);
                    if (u.Category == UpgradeCategory.Perk || u.Category == UpgradeCategory.Core || u.Category == UpgradeCategory.Survival)
                    {
                        // A reroll card is only observable through the reroll itself.
                        p.Choices.Clear();
                        UpgradeSystem.RollChoices(sim, p, 3);
                        while (p.RerollsLeft > 0 && rerollsUsed < 8 && sim.RerollUpgrades(0)) rerollsUsed++;
                        p.Choices.Clear();
                        if (sim.Phase == SimPhase.UpgradeChoice) sim.Phase = SimPhase.Playing;
                    }
                }

                // A snapshot before the scripted finale, so effects that the finale would level out still count.
                if (f == 60 * 45) midState = sim.StateHash();

                Script(sim, p, f, t);
                inputs[0] = bot.Think(sim, 0);
                sim.Step(inputs);
            }

            Signature s = new Signature();
            unchecked
            {
                ulong h = sim.StateHash() ^ (midState * 31UL);
                void MixF(float v) { h ^= (ulong)BitConverter.SingleToInt32Bits(v); h *= 1099511628211UL; }
                void MixI(long v) { h ^= (ulong)v; h *= 1099511628211UL; }
                MixF(p.DamageDealt); MixI(p.Kills); MixI(p.HitsTaken); MixI(p.ShieldsLost); MixI(p.CoinsCollected); MixF(p.Healing); MixI(p.ZenUses); MixI(p.SpecialUses);
                MixI(p.Grazes); MixI(sim.Stats.BulletsPurified); MixI(p.Level); MixF(p.Xp); MixI(sim.Stats.EnemiesKilled); MixI(sim.Bullets.TotalSpawned); MixI(sim.Shots.TotalSpawned);
                MixI(rerollsUsed); MixI((int)sim.Phase); MixI(sim.Frame); MixI(sim.Stats.SynergiesDiscovered.Count);
                s.Behaviour = h;

                h = 1469598103934665603UL;
                MixI(p.MaxHp); MixI(p.MaxShields); MixF(p.MoveSpeed); MixF(p.PickupRadius); MixF(p.DamageMul); MixF(p.FireRateMul); MixF(p.CritChance); MixF(p.CritMul);
                MixF(p.ZenGainMul); MixF(p.XpMul); MixF(p.SecondaryMul); MixF(p.ShieldRegenTime); MixF(p.HitImmunity); MixF(p.BlastMul); MixI(p.EmergencyCharges);
                MixI(p.RerollsGranted); MixI(p.Secondaries.Count); MixI((int)p.Elements); MixI(p.WeaponLevel); MixI(p.Evolved ? 1 : 0); MixI(p.Owned.Count);
                s.Stats = h;
            }
            s.DamageDealt = p.DamageDealt; s.Kills = p.Kills; s.HitsTaken = p.HitsTaken; s.ShieldsLost = p.ShieldsLost; s.SurvivedSeconds = sim.Time;
            if (apply && !applied) s.Behaviour = 0UL;        // the card could not even be taken: report as "no effect"
            return s;
        }

        /// <summary>
        /// The scripted part of the scenario. It guarantees that every kind of trigger an upgrade may
        /// depend on actually occurs: armoured and elite targets, clustered groups, hostile bullets to
        /// graze and purify, unavoidable hits (so defensive cards matter), bumps (collision guard), full
        /// Zen meters, a damaged aircraft, and a finishing blow that only a recovery card survives.
        /// </summary>
        private static void Script(GameSim sim, Player p, int frame, float t)
        {
            if (frame % 240 == 120) sim.SpawnEnemy("mech_crab", sim.Rng.Range(-3f, 3f), 5.5f, (frame / 240) % 2 == 0);
            if (frame % 300 == 60)
            {
                for (int i = -2; i <= 2; i++) sim.SpawnEnemy("fruit_drone", p.X * 0.5f + i * 0.7f, 6.5f, false);
            }
            if (frame % 45 == 0)
            {
                // A slow ring from the upper field: something to graze, purify, absorb and slow.
                for (int i = 0; i < 14; i++)
                {
                    BulletSpawn b = default(BulletSpawn);
                    b.x = MathF.Sin(frame * 0.013f) * 3f; b.y = 4.5f; b.angle = MathX.Tau * i / 14f + frame * 0.01f; b.speed = 2.6f; b.radius = 0.13f; b.life = 9f;
                    b.shape = BulletShape.Orb; b.palette = 1;
                    sim.Bullets.Spawn(ref b);
                }
            }
            // Bumps: an enemy appears on top of the aircraft.
            if (frame == 60 * 20 || frame == 60 * 23 || frame == 60 * 26 || frame == 60 * 29)
            {
                p.Invuln = 0f;
                sim.SpawnEnemy("fruit_drone", p.X, p.Y + 0.15f, false);
            }
            // Unavoidable hits (the first usually costs a shield, the second a heart).
            if (frame == 60 * 8 || frame == 60 * 14)
            {
                p.Invuln = 0f;
                bool zen = p.ZenActive; p.ZenActive = false;
                sim.HurtPlayer(p, p.X, p.Y + 1f);
                p.ZenActive = zen;
            }
            // A follow-up 2.5 s later that only lands once the post-hit immunity has run out.
            if (frame == 60 * 14 + 150 && !p.ZenActive) sim.HurtPlayer(p, p.X, p.Y + 1f);
            // Zen: a partial top-up early (so anything that changes the meter stays visible), a full meter later.
            if (frame == 60 * 10) sim.AddZen(p, 60f);
            if (frame == 60 * 34) sim.AddZen(p, 100f);
            // 29 s - 46 s is left quiet so shield recharging can be observed, then the aircraft is on its final heart …
            if (frame == 60 * 46 && p.Hp > 1) p.Hp = 1;
            // … and takes the finishing blow, which brings it down unless something saves it.
            if (frame == 60 * 50)
            {
                p.ZenActive = false; p.ZenTime = 0f; p.ZenNovaTime = 0f;
                for (int i = 0; i < 12 && !p.Down; i++) { p.Invuln = 0f; sim.HurtPlayer(p, p.X, p.Y + 1f); }
            }
        }

        /// <summary>True when taking the card changes what happens in the probe scenario.</summary>
        public static bool HasEffect(UpgradeDef u, out string detail)
        {
            Signature without = Run(u, false), with = Run(u, true);
            bool behaviour = without.Behaviour != with.Behaviour && with.Behaviour != 0UL;
            bool stats = without.Stats != with.Stats;
            detail = u.Id + ": behaviour " + (behaviour ? "changed" : "IDENTICAL") + ", stats " + (stats ? "changed" : "identical")
                     + " (damage " + without.DamageDealt.ToString("0") + " -> " + with.DamageDealt.ToString("0") + ", kills " + without.Kills + " -> " + with.Kills
                     + ", hits " + without.HitsTaken + " -> " + with.HitsTaken + ", survived " + without.SurvivedSeconds.ToString("0.0") + " -> " + with.SurvivedSeconds.ToString("0.0") + " s)";
            return behaviour;
        }
    }
}
