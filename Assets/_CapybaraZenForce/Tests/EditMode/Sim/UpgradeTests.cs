using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    public class UpgradeTests
    {
        private static GameSim NewSim(string aircraft = "orange_fighter", string primary = null, GameMode mode = GameMode.Sandbox)
        {
            return new GameSim(new SimConfig { Mode = mode, Seed = 9, Players = new[] { new PlayerSetup { AircraftId = aircraft, PrimaryWeaponId = primary } } });
        }

        /// <summary>The "no placeholder upgrades" rule: every single card must change what happens in play.</summary>
        [Test]
        public void EveryUpgrade_ChangesTheSimulation()
        {
            StringBuilder failures = new StringBuilder();
            int bad = 0;
            foreach (UpgradeDef u in Content.Upgrades)
            {
                if (UpgradeProbe.HasEffect(u, out string detail)) continue;
                bad++;
                failures.AppendLine(detail);
            }
            Assert.AreEqual(0, bad, "Upgrades with no observable effect:\n" + failures);
        }

        [Test]
        public void EveryUpgrade_HasPlayerFacingText()
        {
            foreach (UpgradeDef u in Content.Upgrades)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.Name), u.Id + " has no name");
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.Description), u.Id + " has no description");
                Assert.IsTrue(u.Description.Length >= 12, u.Id + " description is too short to explain the card");
                Assert.IsTrue(u.Mods.Length > 0 || u.Category == UpgradeCategory.Consolation, u.Id + " has no stat modifiers");
                Assert.GreaterOrEqual(u.MaxStacks, 1, u.Id);
            }
        }

        [Test]
        public void Choices_AreDistinct_Eligible_AndRelevant()
        {
            foreach (AircraftDef a in Content.Aircrafts)
            {
                GameSim sim = NewSim(a.Id, null, GameMode.Campaign);
                Player p = sim.Players[0];
                for (int round = 0; round < 40; round++)
                {
                    UpgradeSystem.RollChoices(sim, p, 3);
                    Assert.AreEqual(3, p.Choices.Count, a.Id + " round " + round + ": three cards are always offered");
                    HashSet<string> seen = new HashSet<string>();
                    foreach (UpgradeDef u in p.Choices)
                    {
                        Assert.IsTrue(seen.Add(u.Id), a.Id + ": duplicate card " + u.Id);
                        if (u.Category == UpgradeCategory.Consolation) continue;
                        Assert.IsTrue(UpgradeSystem.IsEligible(sim, p, u), a.Id + ": ineligible card offered: " + u.Id);
                        if (u.Category == UpgradeCategory.Primary || u.Category == UpgradeCategory.Evolution) Assert.AreEqual(p.Primary.Def.Id, u.WeaponId, "a card for a weapon the aircraft is not using");
                        Assert.IsFalse(u.SurvivalOnly, "survival-only card offered in the campaign: " + u.Id);
                    }
                    UpgradeDef pick = p.Choices[round % 3];
                    p.Choices.Clear();
                    UpgradeSystem.Apply(sim, p, pick);
                    Assert.LessOrEqual(p.Stacks(pick), pick.MaxStacks, pick.Id + " exceeded its stack limit");
                    Assert.LessOrEqual(p.Secondaries.Count, UpgradeSystem.MaxSecondaries);
                }
            }
        }

        [Test]
        public void Evolution_NeedsThreeFamilyUpgrades()
        {
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Primary) continue;
                GameSim sim = NewSim("orange_fighter", w.Id);
                Player p = sim.Players[0];
                p.Level = 10;       // evolutions also need player level 6
                UpgradeDef evo = null;
                foreach (UpgradeDef u in Content.Upgrades) if (u.Category == UpgradeCategory.Evolution && u.WeaponId == w.Id) evo = u;
                Assert.IsNotNull(evo, w.Id + " has no evolution");
                Assert.AreEqual(UpgradeSystem.EvolutionFamilyUpgrades, evo.RequiresFamilyUpgrades);
                Assert.IsFalse(UpgradeSystem.IsEligible(sim, p, evo), w.Id + ": evolution offered with no family upgrades");
                for (int i = 0; i < 2; i++) UpgradeSystem.Apply(sim, p, w.UpgradeIds[i]);
                Assert.IsFalse(UpgradeSystem.IsEligible(sim, p, evo), w.Id + ": evolution offered with two family upgrades");
                UpgradeSystem.Apply(sim, p, w.UpgradeIds[2]);
                Assert.IsTrue(UpgradeSystem.IsEligible(sim, p, evo), w.Id + ": evolution should unlock at three family upgrades");
                Assert.IsTrue(UpgradeSystem.Apply(sim, p, evo));
                Assert.IsTrue(p.Evolved);
                Assert.IsFalse(UpgradeSystem.IsEligible(sim, p, evo), "a weapon evolves once");
            }
        }

        [Test]
        public void Synergies_RequireBothElements()
        {
            foreach (UpgradeDef u in Content.Upgrades)
            {
                if (u.Category != UpgradeCategory.Synergy) continue;
                // A plain Orange Vulcan with no secondaries has only the Zen element.
                GameSim bare = NewSim("orange_fighter", "orange_vulcan");
                bare.Players[0].Secondaries.Clear();
                bare.Players[0].Elements = Element.Zen;
                bare.Players[0].Level = 10;
                Assert.IsFalse(UpgradeSystem.IsEligible(bare, bare.Players[0], u), u.Id + " offered without its elements");

                UpgradeProbe.Loadout l = UpgradeProbe.LoadoutFor(u);
                GameSim sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Seed = 2, Players = new[] { new PlayerSetup { AircraftId = l.AircraftId, PrimaryWeaponId = l.PrimaryId, SecondaryIds = l.Secondaries.ToArray() } } });
                Player p = sim.Players[0];
                foreach (string pre in l.Prerequisites) UpgradeSystem.Apply(sim, p, pre);
                Assert.IsFalse(UpgradeSystem.IsEligible(sim, p, u), u.Id + " should wait for player level " + u.MinPlayerLevel);
                p.Level = 10;
                Assert.IsTrue(UpgradeSystem.IsEligible(sim, p, u), u.Id + " should be offered once both elements are present");
            }
        }

        [Test]
        public void Synergies_AreDiscovered_DuringPlay()
        {
            // Each synergy, once owned in a suitable build, must actually trigger (and be recorded as discovered) in combat.
            StringBuilder missing = new StringBuilder();
            foreach (UpgradeDef u in Content.Upgrades)
            {
                if (u.Category != UpgradeCategory.Synergy) continue;
                UpgradeProbe.Loadout l = UpgradeProbe.LoadoutFor(u);
                SimConfig cfg = new SimConfig
                {
                    Mode = GameMode.Practice, WorldId = "orange_island", Seed = 17, EmitEvents = false,
                    Players = new[] { new PlayerSetup { AircraftId = l.AircraftId, PrimaryWeaponId = l.PrimaryId, SecondaryIds = l.Secondaries.ToArray() } }
                };
                GameSim sim = new GameSim(cfg);
                Player p = sim.Players[0];
                foreach (string pre in l.Prerequisites) UpgradeSystem.Apply(sim, p, pre);
                Assert.IsTrue(UpgradeSystem.Apply(sim, p, u), u.Id);
                AutoPilot bot = new AutoPilot(3, 0.9f);
                InputFrame[] inputs = new InputFrame[2];
                for (int f = 0; f < 60 * 90 && !sim.Stats.SynergiesDiscovered.Contains(u.Id); f++)
                {
                    p.PendingLevelUps = 0; p.Invuln = 1f;
                    if (f % 600 == 300) sim.AddZen(p, 100f);
                    // Something drifts into melee range now and then (short-ranged weapons such as the blades need it).
                    if (f % 240 == 120) sim.SpawnEnemy("target_balloon", p.X + 0.4f, p.Y + 1.5f, false);
                    // … and a sturdy one lingers nearby long enough for two elements to meet on the same target.
                    if (f % 420 == 200) sim.SpawnEnemy("coconut_robot", p.X - 0.5f, p.Y + 2.4f, true);
                    inputs[0] = bot.Think(sim, 0);
                    sim.Step(inputs);
                }
                if (!sim.Stats.SynergiesDiscovered.Contains(u.Id)) missing.AppendLine(u.Id + " (" + l.PrimaryId + " + " + string.Join("/", l.Secondaries) + ")");
            }
            Assert.AreEqual(0, missing.Length, "Synergies that never triggered in 90 s of combat:\n" + missing);
        }

        [Test]
        public void Levelling_OpensAChoice_AndPausesTheSimulation()
        {
            GameSim sim = NewSim("orange_fighter", null, GameMode.Campaign);
            Player p = sim.Players[0];
            p.PendingLevelUps = 1;
            int frame = sim.Frame;
            sim.Step(null);
            Assert.AreEqual(SimPhase.UpgradeChoice, sim.Phase);
            Assert.AreEqual(3, p.Choices.Count);
            sim.Step(null); sim.Step(null);
            Assert.AreEqual(frame, sim.Frame, "the simulation must wait while a card is being chosen");
            int rerolls = p.RerollsLeft;
            if (rerolls > 0) { Assert.IsTrue(sim.RerollUpgrades(0)); Assert.AreEqual(rerolls - 1, p.RerollsLeft); Assert.AreEqual(3, p.Choices.Count); }
            Assert.IsTrue(sim.ChooseUpgrade(0, 1));
            Assert.AreEqual(SimPhase.Playing, sim.Phase);
            Assert.AreEqual(1, p.Owned.Count);
            sim.Step(null);
            Assert.AreEqual(frame + 1, sim.Frame);
        }
    }
}
