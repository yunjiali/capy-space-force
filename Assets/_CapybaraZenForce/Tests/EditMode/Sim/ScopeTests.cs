using System.Collections.Generic;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>
    /// The fixed scope of the game, counted from the database the simulation actually plays from, together with
    /// checks that each counted thing is reachable in play (a definition nobody can meet does not count).
    /// </summary>
    public class ScopeTests
    {
        [Test]
        public void TwelveAircraft_AllPlayable()
        {
            Assert.AreEqual(12, Content.Aircrafts.Count);
            HashSet<AircraftSpecial> specials = new HashSet<AircraftSpecial>();
            foreach (AircraftDef a in Content.Aircrafts)
            {
                GameSim sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, EmitEvents = false, Players = new[] { new PlayerSetup { AircraftId = a.Id } } });
                Assert.AreSame(a, sim.Players[0].Aircraft, a.Id);
                Assert.IsNotNull(sim.Players[0].Primary, a.Id + " has no primary weapon in play");
                Assert.IsTrue(specials.Add(a.SpecialAbility), a.Id + " shares its Special ability with another aircraft");
            }
        }

        [Test]
        public void TwelveWorlds_TwentyFourBosses_TwoPerWorld()
        {
            Assert.AreEqual(12, Content.Worlds.Count);
            Assert.AreEqual(24, Content.Bosses.Count);
            HashSet<string> fought = new HashSet<string>(), names = new HashSet<string>();
            foreach (WorldDef w in Content.Worlds)
            {
                Assert.IsTrue(fought.Add(w.MidBossId), w.Id + ": mid-boss " + w.MidBossId + " is used twice");
                Assert.IsTrue(fought.Add(w.FinalBossId), w.Id + ": final boss " + w.FinalBossId + " is used twice");
                Assert.AreEqual(w.Id, Content.Boss(w.MidBossId).WorldId);
                Assert.AreEqual(w.Id, Content.Boss(w.FinalBossId).WorldId);
            }
            foreach (BossDef b in Content.Bosses)
            {
                Assert.IsTrue(fought.Contains(b.Id), b.Id + " is defined but never fought in the campaign");
                Assert.IsTrue(names.Add(b.Name), "two bosses are both called " + b.Name);
                Assert.GreaterOrEqual(b.Phases.Length, 2, b.Id + " needs at least two phases");
                foreach (BossPhaseDef ph in b.Phases) Assert.Greater(ph.Attacks.Length, 0, b.Id + " has a phase with no attacks");
            }
        }

        [Test]
        public void WeaponFamilies_TwelvePrimary_EightSecondary_EightPremiumBeams()
        {
            int primary = 0, secondary = 0;
            HashSet<string> beams = new HashSet<string>();
            HashSet<string> mountable = new HashSet<string>(), obtainable = new HashSet<string>();
            foreach (AircraftDef a in Content.Aircrafts)
            {
                mountable.Add(a.PrimaryWeaponId);
                if (a.AltPrimaryIds != null) foreach (string id in a.AltPrimaryIds) mountable.Add(id);
                if (a.DefaultSecondaryId != null) obtainable.Add(a.DefaultSecondaryId);
            }
            foreach (UpgradeDef u in Content.Upgrades)
                if (u.Category == UpgradeCategory.NewSecondary && u.WeaponId != null) obtainable.Add(u.WeaponId);

            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot == WeaponSlot.Primary)
                {
                    primary++;
                    Assert.IsTrue(mountable.Contains(w.Id), "no aircraft can mount the primary family " + w.Id);
                    if (w.IsBeam) Assert.IsTrue(beams.Add(w.BeamId), "two beam weapons share the beam effect " + w.BeamId);
                }
                else
                {
                    secondary++;
                    Assert.IsTrue(obtainable.Contains(w.Id), "the secondary family " + w.Id + " can never be obtained in a run");
                }
            }
            Assert.GreaterOrEqual(primary, 12, "primary weapon families");
            Assert.GreaterOrEqual(secondary, 8, "secondary weapon families");
            // Seven premium beams are primary families; the eighth, the Zen Nova Cannon, is every aircraft's Zen ultimate
            // (WeaponTests.ZenMode_PurifiesBullets_AndEnds checks that it really fires for all twelve).
            Assert.AreEqual(7, beams.Count, "premium beam primaries");
            Assert.AreEqual(7, (int)BeamType.ZenNova, "the Zen Nova Cannon is the eighth premium beam type");
        }

        [Test]
        public void AtLeast120Upgrades_InTheRequiredGroups()
        {
            Assert.GreaterOrEqual(Content.Upgrades.Count, 120);
            Dictionary<string, int> perPrimary = new Dictionary<string, int>(), perSecondary = new Dictionary<string, int>();
            int perks = 0, synergies = 0, evolutions = 0;
            foreach (UpgradeDef u in Content.Upgrades)
            {
                switch (u.Category)
                {
                    case UpgradeCategory.Primary: perPrimary[u.WeaponId] = (perPrimary.TryGetValue(u.WeaponId, out int a) ? a : 0) + 1; break;
                    case UpgradeCategory.Secondary: perSecondary[u.WeaponId] = (perSecondary.TryGetValue(u.WeaponId, out int b) ? b : 0) + 1; break;
                    case UpgradeCategory.Perk: perks++; break;
                    case UpgradeCategory.Synergy: synergies++; break;
                    case UpgradeCategory.Evolution: evolutions++; break;
                }
            }
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot == WeaponSlot.Primary) Assert.AreEqual(5, perPrimary.TryGetValue(w.Id, out int n) ? n : 0, w.Id + " needs five primary upgrades");
                else Assert.AreEqual(3, perSecondary.TryGetValue(w.Id, out int m) ? m : 0, w.Id + " needs three secondary upgrades");
            }
            Assert.GreaterOrEqual(perks, 24, "perks");
            Assert.GreaterOrEqual(synergies + evolutions, 12, "synergies and evolutions");
            Assert.GreaterOrEqual(evolutions, 12, "every primary family needs an evolution");
        }

        [Test]
        public void FourGameModes_EachRunsItsOwnRules()
        {
            // Campaign
            GameSim campaign = Run(new SimConfig { Mode = GameMode.Campaign, WorldId = Content.Worlds[0].Id, Seed = 3, EmitEvents = false }, 20f);
            Assert.Greater(campaign.Stats.EnemiesSpawned, 0, "the campaign spawned nothing in twenty seconds");
            Assert.Greater(campaign.Director.Progress, 0f);

            // Survival
            GameSim survival = Run(new SimConfig { Mode = GameMode.Survival, Seed = 3, EmitEvents = false }, 20f);
            Assert.Greater(survival.Stats.EnemiesSpawned, 0, "survival spawned nothing in twenty seconds");
            Assert.AreNotEqual(SimPhase.Victory, survival.Phase, "survival has no scripted end");

            // Boss Rush
            GameSim rush = Run(new SimConfig { Mode = GameMode.BossRush, Seed = 3, EmitEvents = false, StartLevelUps = 4, BossIds = new[] { Content.Bosses[0].Id, Content.Bosses[2].Id } }, 20f);
            Assert.IsTrue(rush.BossActive || rush.Stats.BossesDefeated > 0 || rush.Director.BossWarningTime > 0f, "Boss Rush did not bring on a boss");

            // Local co-op
            GameSim coop = Run(new SimConfig { Mode = GameMode.Campaign, WorldId = Content.Worlds[0].Id, Seed = 3, EmitEvents = false,
                                               Players = new[] { new PlayerSetup { AircraftId = Content.Aircrafts[0].Id }, new PlayerSetup { AircraftId = Content.Aircrafts[1].Id } } }, 20f);
            Assert.IsTrue(coop.IsCoop);
            Assert.AreEqual(2, coop.Players.Length);
            Assert.Greater(coop.Players[0].DamageDealt + coop.Players[1].DamageDealt, 0f);
            Assert.Greater(coop.Players[1].DamageDealt, 0f, "the second player did nothing");
        }

        private static GameSim Run(SimConfig config, float seconds)
        {
            GameSim sim = new GameSim(config);
            AutoPilot[] pilots = { new AutoPilot(1, 0.9f), new AutoPilot(2, 0.9f) };
            InputFrame[] inputs = new InputFrame[2];
            int frames = (int)(seconds / Field.Dt);
            for (int f = 0; f < frames && !sim.Finished; f++)
            {
                for (int i = 0; i < sim.Players.Length; i++) inputs[i] = pilots[i].Think(sim, i);
                sim.Step(inputs);
                if (sim.Phase == SimPhase.UpgradeChoice)
                    for (int i = 0; i < sim.Players.Length; i++) if (sim.Players[i].Choices.Count > 0) sim.ChooseUpgrade(i, 0);
            }
            return sim;
        }

        [Test]
        public void PlayerFacingText_IsComplete_AndPlainEnglish()
        {
            List<string> problems = new List<string>();
            void Check(string owner, string field, string text, bool required = true)
            {
                if (string.IsNullOrWhiteSpace(text)) { if (required) problems.Add(owner + "." + field + " is empty"); return; }
                string lower = text.ToLowerInvariant();
                foreach (string bad in new[] { "todo", "lorem", "placeholder", "tbd", "xxx", "fixme" })
                    if (lower.Contains(bad)) problems.Add(owner + "." + field + " contains \"" + bad + "\"");
                foreach (string american in new[] { "color", "armor", "defense", "center", "gray ", "favorite" })
                    if (lower.Contains(american)) problems.Add(owner + "." + field + " uses the spelling \"" + american.Trim() + "\"");
                foreach (char c in text)
                {
                    bool ok = (c >= ' ' && c <= '~') || c == '\n' || "’‘“”—–…×·•°£é".IndexOf(c) >= 0;
                    if (!ok) { problems.Add(owner + "." + field + " contains the character U+" + ((int)c).ToString("X4") + " which the interface font may lack"); break; }
                }
                if (text != text.Trim()) problems.Add(owner + "." + field + " has leading or trailing spaces");
            }

            foreach (AircraftDef a in Content.Aircrafts)
            {
                Check(a.Id, "Name", a.Name); Check(a.Id, "Tagline", a.Tagline); Check(a.Id, "Description", a.Description);
                Check(a.Id, "SpecialName", a.SpecialName); Check(a.Id, "SpecialDescription", a.SpecialDescription); Check(a.Id, "ZenUltimateName", a.ZenUltimateName);
            }
            foreach (PilotDef p in Content.Pilots) { Check(p.Id, "Name", p.Name); Check(p.Id, "Description", p.Description); Check(p.Id, "Quip", p.Quip); }
            foreach (WeaponDef w in Content.Weapons) { Check(w.Id, "Name", w.Name); Check(w.Id, "Description", w.Description); if (w.Slot == WeaponSlot.Primary) Check(w.Id, "EvolutionName", w.EvolutionName); }
            foreach (UpgradeDef u in Content.Upgrades) { Check(u.Id, "Name", u.Name); Check(u.Id, "Description", u.Description); Check(u.Id, "Detail", u.Detail, false); }
            foreach (BossDef b in Content.Bosses)
            {
                Check(b.Id, "Name", b.Name); Check(b.Id, "Title", b.Title); Check(b.Id, "IntroLine", b.IntroLine); Check(b.Id, "DefeatLine", b.DefeatLine);
                Check(b.Id, "Description", b.Description, false);
                foreach (BossPhaseDef ph in b.Phases) Check(b.Id, "TransitionLine", ph.TransitionLine, false);
            }
            foreach (WorldDef w in Content.Worlds)
            {
                Check(w.Id, "Name", w.Name); Check(w.Id, "Subtitle", w.Subtitle); Check(w.Id, "Description", w.Description); Check(w.Id, "FragmentName", w.FragmentName);
                for (int i = 0; i < w.Story.Length; i++) Check(w.Id, "Story[" + i + "]", w.Story[i]);
                for (int i = 0; i < w.Objectives.Length; i++) Check(w.Id, "Objectives[" + i + "]", w.Objectives[i].Text);
            }
            foreach (AchievementDef a in Content.Achievements) { Check(a.Id, "Name", a.Name); Check(a.Id, "Description", a.Description); }
            foreach (DifficultyDef d in Content.Difficulties) { Check(d.Id, "Name", d.Name); Check(d.Id, "Description", d.Description); Check(d.Id, "Audience", d.Audience); }
            foreach (ComponentDef c in Content.Components) { Check(c.Kind.ToString(), "Name", c.Name); Check(c.Kind.ToString(), "Description", c.Description); }
            foreach (SkinDef s in Content.Skins) Check(s.Id, "Name", s.Name);
            foreach (BeamSkinDef s in Content.BeamSkins) { Check(s.Id, "Name", s.Name); Check(s.Id, "Description", s.Description); }
            foreach (ModifierDef m in Content.Modifiers) { Check(m.Id, "Name", m.Name); Check(m.Id, "Description", m.Description); }
            Assert.AreEqual(0, problems.Count, string.Join("\n", problems));
        }
    }
}
