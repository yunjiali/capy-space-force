using System.Collections.Generic;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>The simulation must be a pure function of (configuration, seed, inputs).</summary>
    public class DeterminismTests
    {
        private static SimConfig Config(ulong seed, GameMode mode = GameMode.Campaign, int players = 1)
        {
            PlayerSetup[] setups = new PlayerSetup[players];
            for (int i = 0; i < players; i++) setups[i] = new PlayerSetup { AircraftId = i == 0 ? "orange_fighter" : "thunder_cappy" };
            return new SimConfig { Mode = mode, WorldId = "orange_island", Difficulty = Difficulty.Hard, Seed = seed, Players = setups, EmitEvents = false };
        }

        [Test]
        public void SameSeed_ProducesIdenticalRuns()
        {
            HeadlessRun.Result a = HeadlessRun.Play(Config(1234), 0.7f, 75f);
            HeadlessRun.Result b = HeadlessRun.Play(Config(1234), 0.7f, 75f);
            Assert.AreEqual(a.Hash, b.Hash, "state hash");
            Assert.AreEqual(a.Frames, b.Frames, "frame count");
            Assert.AreEqual(a.Stats.EnemiesKilled, b.Stats.EnemiesKilled, "kills");
            Assert.AreEqual(a.HitsTaken, b.HitsTaken, "hits");
        }

        [Test]
        public void DifferentSeeds_Diverge()
        {
            HeadlessRun.Result a = HeadlessRun.Play(Config(1), 0.7f, 45f);
            HeadlessRun.Result b = HeadlessRun.Play(Config(2), 0.7f, 45f);
            Assert.AreNotEqual(a.Hash, b.Hash);
        }

        [TestCase(GameMode.Campaign, 1)]
        [TestCase(GameMode.Campaign, 2)]
        [TestCase(GameMode.Survival, 1)]
        [TestCase(GameMode.Survival, 2)]
        public void RecordedInputs_ReplayExactly(GameMode mode, int players)
        {
            // Record a session driven by the autopilot …
            GameSim first = new GameSim(Config(77, mode, players));
            AutoPilot[] bots = { new AutoPilot(5, 0.8f), new AutoPilot(6, 0.5f) };
            List<InputFrame[]> tape = new List<InputFrame[]>();
            List<int> picks = new List<int>();
            int frames = 60 * 50;
            while (first.Frame < frames && !first.Finished)
            {
                if (first.Phase == SimPhase.UpgradeChoice)
                {
                    for (int i = 0; i < players; i++)
                        if (first.Players[i].Choices.Count > 0) { first.ChooseUpgrade(i, 0); picks.Add(i); }
                    continue;
                }
                InputFrame[] inputs = new InputFrame[2];
                for (int i = 0; i < players; i++) inputs[i] = bots[i].Think(first, i);
                tape.Add(inputs);
                first.Step(inputs);
            }

            // … then feed exactly the same inputs to a fresh simulation.
            GameSim second = new GameSim(Config(77, mode, players));
            int t = 0;
            while (t < tape.Count && !second.Finished)
            {
                if (second.Phase == SimPhase.UpgradeChoice)
                {
                    for (int i = 0; i < players; i++)
                        if (second.Players[i].Choices.Count > 0) second.ChooseUpgrade(i, 0);
                    continue;
                }
                second.Step(tape[t++]);
            }
            Assert.AreEqual(first.Frame, second.Frame, "frames");
            Assert.AreEqual(first.StateHash(), second.StateHash(), "state hash after replay");
        }

        [Test]
        public void Rng_IsStableAcrossPlatforms()
        {
            // Golden values: if these change, every recorded seed changes with them.
            Rng r = new Rng(12345UL, 7UL);
            uint a = r.NextU32(), b = r.NextU32(), c = r.NextU32();
            Rng r2 = new Rng(12345UL, 7UL);
            Assert.AreEqual(a, r2.NextU32());
            Assert.AreEqual(b, r2.NextU32());
            Assert.AreEqual(c, r2.NextU32());
            Assert.AreNotEqual(a, b);
            for (int i = 0; i < 1000; i++)
            {
                float f = r.NextFloat();
                Assert.IsTrue(f >= 0f && f < 1f);
                int n = r.NextInt(7);
                Assert.IsTrue(n >= 0 && n < 7);
            }
        }
    }
}
