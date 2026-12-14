using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>Whole missions played headlessly by the autopilot through the public input interface.</summary>
    public class MissionTests
    {
        private static SimConfig Campaign(string world, Difficulty d, ulong seed, string aircraft = "orange_fighter")
        {
            return new SimConfig { Mode = GameMode.Campaign, WorldId = world, Difficulty = d, Seed = seed, EmitEvents = false, Players = new[] { new PlayerSetup { AircraftId = aircraft } } };
        }

        [Test]
        public void EveryWorld_CanBeCompleted_OnEasyAndMedium()
        {
            foreach (WorldDef w in Content.Worlds)
            {
                foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium })
                {
                    HeadlessRun.Result r = HeadlessRun.Play(Campaign(w.Id, d, 4242), 0.85f, 900f);
                    Assert.AreEqual(SimPhase.Victory, r.Phase, w.Id + " on " + d + " ended after " + r.Time.ToString("0") + " s");
                    Assert.AreEqual(2, r.Stats.BossesDefeated, w.Id + ": both bosses must be fought");
                    Assert.IsTrue(r.Stats.FragmentCollected, w.Id + ": the Zen Orange fragment must be collected");
                    Assert.IsTrue(r.Time >= 240f && r.Time <= 660f, w.Id + " on " + d + " took " + r.Time.ToString("0") + " s (a mission should last roughly 5-10 minutes)");
                }
            }
        }

        [Test]
        public void EveryWorld_Terminates_OnHardAndImpossible()
        {
            foreach (WorldDef w in Content.Worlds)
            {
                foreach (Difficulty d in new[] { Difficulty.Hard, Difficulty.Impossible })
                {
                    HeadlessRun.Result r = HeadlessRun.Play(Campaign(w.Id, d, 99), 0.9f, 900f);
                    Assert.IsTrue(r.Phase == SimPhase.Victory || r.Phase == SimPhase.Defeat, w.Id + " on " + d + " never finished");
                }
            }
        }

        [Test]
        public void PlayerHealth_MatchesTheDifficultyTable()
        {
            int[] expected = { 8, 5, 3, 1 };
            for (int d = 0; d < 4; d++)
            {
                GameSim sim = new GameSim(Campaign("orange_island", (Difficulty)d, 1));
                Assert.AreEqual(expected[d], sim.Players[0].MaxHp, ((Difficulty)d).ToString());
                Assert.AreEqual(expected[d], sim.Players[0].Hp);
            }
        }

        [Test]
        public void Difficulty_ChangesPatterns_NotOnlyHealth()
        {
            // Higher tiers must put more bullets in the air for the same mission and seed.
            int[] spawned = new int[4];
            for (int d = 0; d < 4; d++)
            {
                SimConfig cfg = Campaign("orange_island", (Difficulty)d, 7);
                GameSim sim = new GameSim(cfg);
                // Keep the aircraft alive and passive so the comparison is about the enemy's behaviour only.
                InputFrame[] idle = new InputFrame[2];
                for (int f = 0; f < 60 * 60 && !sim.Finished; f++)
                {
                    sim.Players[0].Invuln = 1f; sim.Players[0].PendingLevelUps = 0;
                    sim.Step(idle);
                }
                spawned[d] = sim.Bullets.TotalSpawned;
            }
            Assert.Less(spawned[0], spawned[1], "Easy should fire fewer bullets than Medium");
            Assert.Less(spawned[1], spawned[2], "Medium should fire fewer bullets than Hard");
            Assert.Less(spawned[2], spawned[3], "Hard should fire fewer bullets than Impossible");
            Assert.Less(Content.Difficulty(Difficulty.Easy).BulletSpeedMul, Content.Difficulty(Difficulty.Impossible).BulletSpeedMul);
            Assert.Greater(Content.Difficulty(Difficulty.Easy).TelegraphMul, Content.Difficulty(Difficulty.Impossible).TelegraphMul);
        }

        [Test]
        public void Coop_TwoAircraft_PlayAMissionTogether()
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.Campaign, WorldId = "orange_island", Difficulty = Difficulty.Medium, Seed = 31, EmitEvents = false,
                Players = new[] { new PlayerSetup { AircraftId = "bubble_guardian" }, new PlayerSetup { AircraftId = "solar_emperor", AutoZen = true, BeginnerProtection = true } }
            };
            HeadlessRun.Result r = HeadlessRun.Play(cfg, 0.8f, 900f);
            Assert.AreEqual(SimPhase.Victory, r.Phase);
        }

        [Test]
        public void Coop_DownedPartner_CanBeRevived()
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.Sandbox, Difficulty = Difficulty.Medium, Seed = 3, Modifiers = new[] { "sandbox_mortal", "sandbox_targets:0" },
                Players = new[] { new PlayerSetup(), new PlayerSetup { AircraftId = "bamboo_storm" } }
            };
            GameSim sim = new GameSim(cfg);
            Player a = sim.Players[0], b = sim.Players[1];
            while (!b.Down) { b.Invuln = 0f; b.Shields = 0; sim.HurtPlayer(b, b.X, b.Y + 1f); }
            Assert.IsTrue(b.Down);
            InputFrame[] inputs = new InputFrame[2];
            for (int f = 0; f < 60 * 12 && b.Down; f++)
            {
                // Player one flies to the downed partner and stays close.
                inputs[0].moveX = MathX.Clamp((b.X - a.X) * 4f, -1f, 1f);
                inputs[0].moveY = MathX.Clamp((b.Y - a.Y) * 4f, -1f, 1f);
                sim.Step(inputs);
            }
            Assert.IsFalse(b.Down, "the partner should be revived by staying close");
            Assert.Greater(b.Hp, 0);
            Assert.IsFalse(sim.Finished);
        }

        [Test]
        public void Survival_RunsEscalate_AndCanBeBanked()
        {
            SimConfig cfg = new SimConfig { Mode = GameMode.Survival, Difficulty = Difficulty.Medium, Seed = 11, EmitEvents = false, Players = new[] { new PlayerSetup { AircraftId = "thunder_cappy" } } };
            GameSim sim = new GameSim(cfg);
            HeadlessRun.Result r = HeadlessRun.Play(sim, 0.85f, 150f);
            Assert.AreNotEqual(SimPhase.Victory, r.Phase, "Survival is endless: it only ends in defeat or by banking");
            Assert.Greater(r.Stats.EnemiesKilled, 20);
            if (!sim.Finished)
            {
                sim.BankRun();
                Assert.AreEqual(SimPhase.Victory, sim.Phase);
            }
        }

        [Test]
        public void BossRush_FightsTheRequestedBossesInOrder()
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.BossRush, Difficulty = Difficulty.Medium, Seed = 5, EmitEvents = false, StartLevelUps = 4,
                BossIds = new[] { Content.Bosses[0].Id, Content.Bosses[1].Id }, Players = new[] { new PlayerSetup { AircraftId = "orange_fighter" } }
            };
            HeadlessRun.Result r = HeadlessRun.Play(cfg, 0.9f, 600f);
            Assert.AreEqual(SimPhase.Victory, r.Phase);
            Assert.AreEqual(2, r.Stats.BossesDefeated);
            CollectionAssert.AreEqual(new[] { Content.Bosses[0].Id, Content.Bosses[1].Id }, r.Stats.BossesDefeatedIds);
        }

        [Test]
        public void StressScene_HoldsThousandsOfBullets_WithoutDroppingAny()
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.StressTest, Difficulty = Difficulty.Hard, Seed = 99, EmitEvents = false, BulletCapacity = 8192,
                Modifiers = new[] { "stress_bullets:3000", "stress_enemies:100" },
                Players = new[] { new PlayerSetup { AircraftId = "thunder_cappy" }, new PlayerSetup { AircraftId = "solar_emperor" } }
            };
            GameSim sim = new GameSim(cfg);
            AutoPilot a = new AutoPilot(1, 1f), b = new AutoPilot(2, 1f);
            InputFrame[] inputs = new InputFrame[2];
            int peak = 0;
            for (int f = 0; f < 60 * 20; f++)
            {
                if (sim.Phase == SimPhase.UpgradeChoice) { sim.ChooseUpgrade(0, 0); sim.ChooseUpgrade(1, 0); continue; }
                inputs[0] = a.Think(sim, 0); inputs[1] = b.Think(sim, 1);
                sim.Step(inputs);
                if (sim.Bullets.Count > peak) peak = sim.Bullets.Count;
            }
            Assert.GreaterOrEqual(peak, 2500, "the stress scene should sustain thousands of hostile bullets");
            Assert.AreEqual(0, sim.Bullets.Dropped, "the bullet pool must never overflow at its configured capacity");
            Assert.LessOrEqual(sim.Enemies.Count, 160);
        }

        [Test]
        public void SimulationStep_DoesNotAllocate_InSteadyState()
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.StressTest, Difficulty = Difficulty.Hard, Seed = 5, EmitEvents = false,
                Modifiers = new[] { "stress_bullets:1500", "stress_enemies:60" }, Players = new[] { new PlayerSetup { AircraftId = "orange_fighter" } }
            };
            GameSim sim = new GameSim(cfg);
            InputFrame[] inputs = new InputFrame[2];
            inputs[0].fire = true;
            for (int f = 0; f < 60 * 12; f++) { sim.Players[0].PendingLevelUps = 0; sim.Step(inputs); }      // warm every pool
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            const int frames = 600;
            for (int f = 0; f < frames; f++) { sim.Players[0].PendingLevelUps = 0; sim.Step(inputs); }
            long perFrame = (System.GC.GetAllocatedBytesForCurrentThread() - before) / frames;
            Assert.LessOrEqual(perFrame, 256, "steady-state simulation should be (almost) allocation free; measured " + perFrame + " bytes per step");
        }
    }
}
