using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CapybaraZenForce.Game;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests.PlayMode
{
    /// <summary>
    /// End-to-end checks in a running player: the application boots, every screen builds, a mission of each mode
    /// simulates and renders for a while, and both laboratory scenes run. Any error or exception logged during a
    /// test fails it (Unity Test Framework default).
    /// </summary>
    public sealed class SmokeTests
    {
        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator GameApp_Boots_AndPersists()
        {
            GameApp app = GameApp.Ensure();
            Assert.IsNotNull(app);
            yield return Frames(2);
            Assert.AreSame(app, GameApp.Instance);
            Assert.IsNotNull(app.Profile);
            Assert.IsNotNull(app.Ui);
            Assert.IsNotNull(app.Audio);
            Assert.IsNotNull(app.Input);
        }

        [UnityTest]
        public IEnumerator EveryRegisteredScreen_Builds()
        {
            GameApp app = GameApp.Ensure();
            SceneManager.LoadScene(GameApp.SceneMenu);
            yield return Frames(3);
            List<string> names = new List<string>(app.Ui.RegisteredNames);
            foreach (string required in new[]
                     {
                         "loading", "title", "main", "aircraft", "pilot", "hangar", "equipment", "weapons", "worldmap", "mission", "difficulty", "settings",
                         "accessibility", "achievements", "bosses", "synergies", "coop", "survival", "bossrush", "credits", "hud", "upgrade", "pause",
                         "victory", "defeat", "results", "beamlab", "stress"
                     })
                Assert.IsTrue(names.Contains(required), "the screen \"" + required + "\" is not registered");
            foreach (string name in names)
            {
                if (name == "loading") continue;        // leaves for the menu by itself
                app.Ui.Show(name);
                yield return Frames(2);
                Assert.AreEqual(name, app.Ui.CurrentName, name + " did not stay open");
            }
            app.Ui.Show("main");
        }

        private static IEnumerator PlayMission(MissionRequest request, float seconds)
        {
            GameApp app = GameApp.Ensure();
            app.Settings.Players[0].AutoFire = true;
            app.StartMission(request);
            yield return Frames(5);
            MissionRunner run = MissionRunner.Current;
            Assert.IsNotNull(run, "the gameplay scene did not start a mission");
            Assert.AreEqual(request.Mode, run.Sim.Config.Mode);
            float until = Time.realtimeSinceStartup + seconds;
            int upgrades = 0;
            while (Time.realtimeSinceStartup < until && run != null && run.State != MissionState.Results)
            {
                if (run.State == MissionState.ChoosingUpgrade) { run.ChooseUpgrade(0); upgrades++; }
                yield return null;
            }
            Assert.Greater(run.Sim.Time, 1f, "the simulation did not advance");
            Assert.Greater(run.Sim.Stats.EnemiesSpawned + run.Sim.Bosses.Count, 0, "nothing ever appeared");
            Assert.IsNotNull(run.View);
            run.Pause();
            yield return Frames(3);
            Assert.AreEqual(MissionState.Paused, run.State);
            float frozen = run.Sim.Time;
            yield return Frames(10);
            Assert.AreEqual(frozen, run.Sim.Time, "the simulation must not advance while paused");
            run.Resume();
            yield return Frames(2);
        }

        [UnityTest]
        public IEnumerator Campaign_Mission_Plays() => PlayMission(MissionRequest.Campaign(Content.Worlds[0].Id, Difficulty.Easy), 12f);

        [UnityTest]
        public IEnumerator Coop_Mission_Plays()
        {
            yield return PlayMission(MissionRequest.Campaign(Content.Worlds[0].Id, Difficulty.Easy, 2), 8f);
            Assert.AreEqual(2, MissionRunner.Current.Sim.Players.Length);
        }

        [UnityTest]
        public IEnumerator Survival_Run_Plays() => PlayMission(MissionRequest.Survival(Content.Worlds[0].Id, Difficulty.Medium, null), 8f);

        [UnityTest]
        public IEnumerator BossRush_Run_Plays() => PlayMission(MissionRequest.BossRush(RushSets.All[0].Id, Difficulty.Easy, null, false), 10f);

        [UnityTest]
        public IEnumerator EveryWorld_StartsAndRenders()
        {
            foreach (WorldDef world in Content.Worlds)
            {
                GameApp.Ensure().StartMission(MissionRequest.Campaign(world.Id, Difficulty.Easy));
                yield return Frames(45);
                MissionRunner run = MissionRunner.Current;
                Assert.IsNotNull(run, world.Id);
                Assert.AreEqual(world.Id, run.Sim.World.Id);
                Assert.Greater(run.Sim.Frame, 10, world.Id + " did not simulate");
            }
        }

        [UnityTest]
        public IEnumerator BeamLaboratory_ShowsEveryBeam()
        {
            GameApp.Ensure().GoTo(GameApp.SceneBeamLab);
            yield return Frames(5);
            BeamLabController lab = BeamLabController.Current;
            Assert.IsNotNull(lab, "the Beam Laboratory did not start");
            lab.Count = 8; lab.AllTypes = true; lab.Looping = false; lab.HoldStage = BeamStage.Sustain;
            yield return Frames(20);
            Assert.AreEqual(8, lab.BeamsDrawn);
            Assert.Greater(lab.Quads, 8);
            for (int beam = 0; beam < 8; beam++)
            {
                lab.Beam = beam; lab.Count = 1; lab.Looping = true; lab.Fire();
                yield return Frames(30);
            }
        }

        [UnityTest]
        public IEnumerator StressTest_ReachesItsLoad()
        {
            GameApp.Ensure().GoTo(GameApp.SceneStress);
            yield return Frames(5);
            StressTestController test = StressTestController.Current;
            Assert.IsNotNull(test, "the stress test did not start");
            float until = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < until && (test.Bullets < test.TargetBullets * 0.9f || test.Particles < test.TargetParticles * 0.9f)) yield return null;
            Assert.GreaterOrEqual(test.Bullets, test.TargetBullets * 0.9f, "hostile projectiles");
            Assert.GreaterOrEqual(test.Particles, test.TargetParticles * 0.9f, "decorative particles");
            Assert.AreEqual(0, test.DroppedQuads, "nothing may be silently dropped at the target load");
            Debug.Log(test.Report());       // measured figures go to the test log; no thresholds are asserted here
        }
    }
}
