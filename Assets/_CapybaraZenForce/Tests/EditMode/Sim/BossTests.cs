using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    public class BossTests
    {
        private static GameSim Fight(BossDef def, Difficulty d, ulong seed = 21, int startLevels = 0)
        {
            int index = 0;
            for (int i = 0; i < Content.Bosses.Count; i++) if (Content.Bosses[i] == def) index = i;
            return new GameSim(new SimConfig
            {
                Mode = GameMode.BossRush, WorldId = def.WorldId, Difficulty = d, Seed = seed, EmitEvents = false, BossIds = new[] { def.Id }, StartLevelUps = startLevels,
                Players = new[] { new PlayerSetup { AircraftId = Content.Aircrafts[index % Content.Aircrafts.Count].Id } }
            });
        }

        [Test]
        public void EveryBoss_CanBeDefeated_OnEveryDifficulty_ByAPowerfulBuild()
        {
            // A fight that cannot be won at all would be a content bug. Player survival is tested separately; here the
            // aircraft is kept alive so the test checks that every phase can be reached and finished.
            StringBuilder problems = new StringBuilder();
            foreach (BossDef def in Content.Bosses)
            {
                for (int d = 0; d < 4; d++)
                {
                    GameSim sim = Fight(def, (Difficulty)d, 21, 6);
                    HashSet<int> phases = new HashSet<int>();
                    sim.Players[0].Invuln = 5f;
                    HeadlessRun.Result r = HeadlessRun.Play(sim, 0.9f, 420f, 0, s =>
                    {
                        s.Players[0].Invuln = 1f;       // kept safe: this test is about the boss, not the pilot
                        if (s.Bosses.Count > 0) phases.Add(s.Bosses[0].Phase);
                    });
                    if (r.Phase != SimPhase.Victory) problems.AppendLine(def.Id + " on " + (Difficulty)d + ": not defeated within 7 minutes");
                    else if (phases.Count != def.Phases.Length) problems.AppendLine(def.Id + " on " + (Difficulty)d + ": saw " + phases.Count + " of " + def.Phases.Length + " phases");
                }
            }
            Assert.AreEqual(0, problems.Length, problems.ToString());
        }

        [Test]
        public void EveryBoss_FightLength_IsReasonable_OnMedium()
        {
            foreach (BossDef def in Content.Bosses)
            {
                GameSim sim = Fight(def, Difficulty.Medium, 8, def.IsFinal ? 9 : 5);
                HeadlessRun.Result r = HeadlessRun.Play(sim, 0.9f, 420f, 0, s => { s.Players[0].Hp = s.Players[0].MaxHp; });
                Assert.AreEqual(SimPhase.Victory, r.Phase, def.Id);
                float min = def.IsFinal ? 40f : 25f, max = def.IsFinal ? 240f : 170f;
                Assert.IsTrue(r.Stats.BossTime >= min && r.Stats.BossTime <= max, def.Id + " fight lasted " + r.Stats.BossTime.ToString("0") + " s (expected " + min + "-" + max + " s with a mid-mission build)");
            }
        }

        [Test]
        public void Bosses_CannotBeHurt_DuringIntroOrTransitions_AndAlwaysTelegraph()
        {
            foreach (BossDef def in Content.Bosses)
            {
                GameSim sim = Fight(def, Difficulty.Hard, 5, 6);
                AutoPilot bot = new AutoPilot(4, 0.9f);
                InputFrame[] inputs = new InputFrame[2];
                float lastHp = -1f; BossState lastState = BossState.Intro;
                int lastAttack = -2; bool telegraphed = true;
                int attacksSeen = 0;
                for (int f = 0; f < 60 * 400 && !sim.Finished; f++)
                {
                    if (sim.Phase == SimPhase.UpgradeChoice) { sim.ChooseUpgrade(0, 0); continue; }
                    sim.Players[0].Hp = sim.Players[0].MaxHp;
                    inputs[0] = bot.Think(sim, 0);
                    sim.Step(inputs);
                    if (sim.Bosses.Count == 0) continue;
                    Boss b = sim.Bosses[0];
                    if (b.Body == null) continue;
                    if (lastHp >= 0f && (b.State == BossState.Intro || b.State == BossState.Transition) && lastState == b.State)
                        Assert.GreaterOrEqual(b.Body.Hp + 0.001f, lastHp, def.Id + " lost health while " + b.State);
                    lastHp = b.Body.Hp; lastState = b.State;

                    if (b.State == BossState.Fight && b.AttackIndex >= 0)
                    {
                        if (b.AttacksStarted != lastAttack)
                        {
                            // A new attack must begin with its telegraph stage, never straight into firing.
                            if (b.AttackStage != BossAttackStage.Telegraph) telegraphed = false;
                            lastAttack = b.AttacksStarted;
                            attacksSeen++;
                        }
                    }
                }
                Assert.IsTrue(telegraphed, def.Id + " started an attack without a telegraph");
                Assert.Greater(attacksSeen, 3, def.Id + " hardly attacked");
            }
        }

        [Test]
        public void Bosses_AreBeatableWithoutBeingHit_InPrinciple()
        {
            // "Never unavoidable damage": for every boss the skilled autopilot must be able to finish the fight on Medium
            // with only a few hits. The autopilot is far from a perfect player, so a small allowance is made; a boss that
            // cannot be approached at all will blow straight through it.
            StringBuilder report = new StringBuilder();
            foreach (BossDef def in Content.Bosses)
            {
                int best = int.MaxValue;
                for (ulong seed = 1; seed <= 3; seed++)
                {
                    GameSim sim = Fight(def, Difficulty.Medium, seed * 13, def.IsFinal ? 9 : 5);
                    HeadlessRun.Result r = HeadlessRun.Play(sim, 1f, 420f, 0, s => { if (s.Players[0].Hp < 2) s.Players[0].Hp = 2; });
                    int contacts = r.HitsTaken + r.ShieldsLost;
                    if (r.Phase == SimPhase.Victory && contacts < best) best = contacts;
                }
                if (best > 6) report.AppendLine(def.Id + ": best run still took " + best + " hits");
            }
            Assert.AreEqual(0, report.Length, report.ToString());
        }
    }
}
