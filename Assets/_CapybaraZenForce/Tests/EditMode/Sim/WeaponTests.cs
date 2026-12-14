using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    public class WeaponTests
    {
        private static float Damage(string aircraft, string primary, string secondary, float seconds, int targets, float targetY, bool autoFire = true)
        {
            SimConfig cfg = new SimConfig
            {
                Mode = GameMode.Sandbox, Seed = 4, EmitEvents = false,
                Modifiers = new[] { "sandbox_targets:" + targets, "sandbox_spacing:1.1", "sandbox_y:" + targetY.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                Players = new[] { new PlayerSetup { AircraftId = aircraft, PrimaryWeaponId = primary, SecondaryIds = secondary != null ? new[] { secondary } : new string[0], AutoFire = autoFire } }
            };
            GameSim sim = new GameSim(cfg);
            Player p = sim.Players[0];
            if (secondary == null) p.Secondaries.Clear();
            InputFrame[] inputs = new InputFrame[2];
            inputs[0].fire = autoFire;
            for (int f = 0; f < (int)(seconds * 60f); f++) { p.Zen = 0f; p.SpecialCharges = 0; p.SpecialCooldown = 99f; sim.Step(inputs); }
            return p.DamageDealt;
        }

        [Test]
        public void EveryPrimaryFamily_DealsDamage_AtRange()
        {
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Primary) continue;
                float far = Damage("orange_fighter", w.Id, null, 12f, 3, 3.5f);
                Assert.Greater(far / 12f, 15f, w.Id + " should manage at least 15 DPS against a small group at long range (measured " + (far / 12f).ToString("0.0") + ")");
                Assert.Less(far / 12f, 220f, w.Id + " is far above the base power band (measured " + (far / 12f).ToString("0.0") + ")");
            }
        }

        [Test]
        public void PrimaryFamilies_ShareABasePowerBand()
        {
            // Unupgraded single-target output must stay within a 2.2x band so no family is a trap or an obvious best pick.
            float min = float.MaxValue, max = 0f; string minId = null, maxId = null;
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Primary) continue;
                float dps = Damage("orange_fighter", w.Id, null, 15f, 1, -1.5f) / 15f;
                if (dps < min) { min = dps; minId = w.Id; }
                if (dps > max) { max = dps; maxId = w.Id; }
            }
            Assert.LessOrEqual(max / min, 2.2f, "weakest " + minId + " = " + min.ToString("0.0") + " DPS, strongest " + maxId + " = " + max.ToString("0.0") + " DPS");
        }

        [Test]
        public void EverySecondaryFamily_Works()
        {
            foreach (WeaponDef w in Content.Weapons)
            {
                if (w.Slot != WeaponSlot.Secondary) continue;
                if (w.Id == "orange_shield")
                {
                    GameSim with = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Players = new[] { new PlayerSetup { SecondaryIds = new[] { w.Id } } } });
                    GameSim without = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Players = new[] { new PlayerSetup { SecondaryIds = new string[0] } } });
                    without.Players[0].Secondaries.Clear(); without.Players[0].Mods.Clear(); without.Players[0].RecomputeStats(without.Diff);
                    Assert.Greater(with.Players[0].MaxShields, 0, "shield emitters should grant a shield");
                    continue;
                }
                // Close targets: several secondaries are short-ranged by design.
                float y = w.Id == "orbiting_blades" ? -4.2f : -1.5f;
                float dmg = Damage("orange_fighter", null, w.Id, 15f, 3, y, false);
                Assert.Greater(dmg, 20f, w.Id + " dealt no meaningful damage on its own in 15 s (" + dmg.ToString("0.0") + ")");
            }
        }

        [Test]
        public void EveryAircraft_FiresItsOwnWeapons()
        {
            foreach (AircraftDef a in Content.Aircrafts)
            {
                Assert.IsNotNull(Content.Weapon(a.PrimaryWeaponId), a.Id + " primary");
                float dmg = Damage(a.Id, null, a.DefaultSecondaryId, 10f, 3, 2f);
                Assert.Greater(dmg, 150f, a.Id + " barely scratched the targets in 10 s");
                foreach (string alt in a.AltPrimaryIds)
                {
                    WeaponDef w = Content.Weapon(alt);
                    Assert.IsNotNull(w, a.Id + " alternative primary " + alt);
                    Assert.AreEqual(WeaponSlot.Primary, w.Slot);
                }
            }
        }

        [Test]
        public void BeamWeapons_ReportTheirLifecycle()
        {
            foreach (WeaponDef w in Content.Weapons)
            {
                if (!w.IsBeam) continue;
                GameSim sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Modifiers = new[] { "sandbox_targets:1" }, Players = new[] { new PlayerSetup { PrimaryWeaponId = w.Id, AutoFire = false } } });
                Player p = sim.Players[0];
                p.Secondaries.Clear();
                InputFrame[] inputs = new InputFrame[2];
                bool sawCharge = false, sawSustain = false, sawDissipate = false, sawNothing = false;
                for (int f = 0; f < 60 * 6; f++)
                {
                    inputs[0].fire = f < 60 * 3;
                    sim.Step(inputs);
                    if (p.Beams.Count == 0) { if (f > 60 * 5) sawNothing = true; continue; }
                    BeamView v = p.Beams[0];
                    if (v.stage == BeamStage.Charge) sawCharge = true;
                    if (v.stage == BeamStage.Sustain) sawSustain = true;
                    if (v.stage == BeamStage.Dissipate) sawDissipate = true;
                    Assert.IsTrue(v.intensity >= 0f && v.intensity <= 1.0001f, w.Id + " intensity out of range");
                    Assert.Greater(v.width, 0f, w.Id + " width");
                }
                Assert.IsTrue(sawCharge, w.Id + " never showed a charge-up stage");
                Assert.IsTrue(sawSustain, w.Id + " never reached its sustained stage");
                Assert.IsTrue(sawDissipate, w.Id + " never showed a dissipation stage");
                Assert.IsTrue(sawNothing, w.Id + " kept a beam on screen after the trigger was released");
                Assert.Greater(p.DamageDealt, 0f, w.Id + " dealt no damage");
            }
        }

        [Test]
        public void ZenMode_PurifiesBullets_AndEnds()
        {
            foreach (AircraftDef a in Content.Aircrafts)
            {
                GameSim sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Modifiers = new[] { "sandbox_mortal", "sandbox_targets:2" }, Players = new[] { new PlayerSetup { AircraftId = a.Id } } });
                Player p = sim.Players[0];
                for (int i = 0; i < 60; i++)
                {
                    BulletSpawn b = default(BulletSpawn);
                    b.x = p.X + System.MathF.Sin(i) * 1.5f; b.y = p.Y + 1.2f + (i % 5) * 0.3f; b.angle = MathX.DownAngle; b.speed = 0.2f; b.radius = 0.12f; b.life = 20f;
                    sim.Bullets.Spawn(ref b);
                }
                sim.AddZen(p, 1000f);
                Assert.GreaterOrEqual(p.Zen, 100f);
                InputFrame[] inputs = new InputFrame[2];
                inputs[0].zen = true;
                sim.Step(inputs);
                inputs[0].zen = false;
                Assert.IsTrue(p.ZenActive, a.Id + ": Zen should activate on a full meter");
                bool nova = false;
                int frames = 0;
                while (p.ZenActive && frames++ < 60 * 20)
                {
                    p.PendingLevelUps = 0;      // purified bullets grant experience; no card screens during this test
                    sim.Step(inputs);
                    foreach (BeamView v in p.Beams) if (v.type == BeamType.ZenNova) nova = true;
                    Assert.AreEqual(0, p.HitsTaken, a.Id + ": the aircraft must be safe during Zen Mode");
                }
                Assert.IsFalse(p.ZenActive, a.Id + ": Zen Mode must end");
                Assert.IsTrue(nova, a.Id + ": the Zen ultimate beam never appeared");
                Assert.Greater(sim.Stats.BulletsPurified, 20, a.Id + ": Zen should purify nearby bullets");
                Assert.AreEqual(1, p.ZenUses);
                Assert.Less(p.Zen, 100f);
            }
        }

        [Test]
        public void EverySpecialAbility_Activates_AndRecharges()
        {
            foreach (AircraftDef a in Content.Aircrafts)
            {
                GameSim sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Modifiers = new[] { "sandbox_targets:3", "sandbox_y:-1" }, Players = new[] { new PlayerSetup { AircraftId = a.Id, AutoFire = false } } });
                Player p = sim.Players[0];
                p.Secondaries.Clear();
                InputFrame[] inputs = new InputFrame[2];
                int guard = 0;
                while (!SpecialAbilities.Ready(p) && guard++ < 60 * 120) { p.PendingLevelUps = 0; sim.Step(inputs); }
                Assert.IsTrue(SpecialAbilities.Ready(p), a.Id + ": the special never became ready");
                ulong before = sim.StateHash();
                float dmg = p.DamageDealt;
                inputs[0].special = true;
                sim.Step(inputs);
                inputs[0].special = false;
                Assert.AreEqual(1, p.SpecialUses, a.Id + ": special did not fire");
                for (int f = 0; f < 60 * 8; f++) { p.PendingLevelUps = 0; sim.Step(inputs); }
                bool didSomething = p.DamageDealt > dmg || sim.Zones.Items.Count > 0 || p.Shields > 0 || sim.Stats.BulletsPurified > 0 || sim.StateHash() != before;
                Assert.IsTrue(didSomething, a.Id + ": special had no effect");
                guard = 0;
                while (!SpecialAbilities.Ready(p) && guard++ < 60 * 120) { p.PendingLevelUps = 0; sim.Step(inputs); }
                Assert.IsTrue(SpecialAbilities.Ready(p), a.Id + ": the special never recharged");
            }
        }
    }
}
