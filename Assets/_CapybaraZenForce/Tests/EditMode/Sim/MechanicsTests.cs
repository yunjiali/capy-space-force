using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>World mechanics that several campaign worlds are built on.</summary>
    public class MechanicsTests
    {
        private static GameSim Arena()
        {
            return new GameSim(new SimConfig
            {
                Mode = GameMode.Sandbox, WorldId = "orange_island", Difficulty = Difficulty.Medium, Seed = 5, EmitEvents = true,
                Modifiers = new[] { "sandbox_targets:0", "sandbox_mortal" }
            });
        }

        private static void Run(GameSim sim, int frames)
        {
            InputFrame[] idle = new InputFrame[2];
            for (int i = 0; i < frames; i++) sim.Step(idle);
        }

        private static BulletSpawn Bullet(float x, float y, float angle, float speed, BulletFlags flags = BulletFlags.None)
        {
            return new BulletSpawn { x = x, y = y, angle = angle, speed = speed, radius = 0.14f, life = 9f, shape = BulletShape.Orb, flags = flags };
        }

        [Test]
        public void ChillShots_SlowTheAircraft_ButCostNoHeart()
        {
            GameSim sim = Arena();
            Player p = sim.Players[0];
            Run(sim, 5);
            p.Invuln = 0f; p.Shields = 0;
            int hp = p.Hp;
            BulletSpawn s = Bullet(p.X, p.Y + 0.6f, MathX.DownAngle, 4f, BulletFlags.Chill);
            sim.Bullets.Spawn(ref s);
            Run(sim, 30);
            Assert.AreEqual(hp, p.Hp, "a freeze attack must not cost a heart");
            Assert.Greater(p.ChilledTime, 0f);
            Assert.AreEqual(0, sim.Bullets.Count, "the shot is spent");

            // Chilled aircraft fly slower.
            float x0 = p.X;
            InputFrame[] right = new InputFrame[2];
            right[0].moveX = 1f;
            for (int i = 0; i < 30; i++) sim.Step(right);
            float chilled = p.X - x0;
            p.ChilledTime = 0f; p.X = x0;
            for (int i = 0; i < 30; i++) sim.Step(right);
            float normal = p.X - x0;
            Assert.Less(chilled, normal * 0.8f);
        }

        [Test]
        public void OrdinaryShots_StillHurt()
        {
            GameSim sim = Arena();
            Player p = sim.Players[0];
            Run(sim, 5);
            p.Invuln = 0f; p.Shields = 0;
            int hp = p.Hp;
            BulletSpawn s = Bullet(p.X, p.Y + 0.6f, MathX.DownAngle, 4f);
            sim.Bullets.Spawn(ref s);
            Run(sim, 30);
            Assert.AreEqual(hp - 1, p.Hp);
        }

        [Test]
        public void Portals_RerouteHostileShots_KeepingTheirHeading()
        {
            GameSim sim = Arena();
            sim.Players[0].X = -4f;         // well out of the way
            sim.Zones.Spawn(sim, new ZoneSpawn { Kind = ZoneKind.DreamPortal, X = 0f, Y = 2f, Width = 3f, Height = -2f, Radius = 0.7f, Telegraph = 0.2f, Duration = 30f });
            Run(sim, 30);                   // portal is open
            BulletSpawn s = Bullet(0f, 4f, MathX.DownAngle, 4f);
            sim.Bullets.Spawn(ref s);
            Run(sim, 30);                   // 2 units of travel: reaches the ring and is carried to the exit
            Assert.AreEqual(1, sim.Bullets.Count);
            EnemyBullet b = sim.Bullets.Items[0];
            Assert.AreEqual(3f, b.x, 0.05f, "the shot now flies down the exit column");
            Assert.Less(b.y, -1.5f, "it left from the exit point, below the entrance");
            Assert.AreEqual(-1f, b.dirY, 1e-3f, "heading unchanged");
        }

        [Test]
        public void CandyBumpers_RicochetHostileShots()
        {
            GameSim sim = Arena();
            sim.Players[0].X = -4f;
            sim.Zones.Spawn(sim, new ZoneSpawn { Kind = ZoneKind.CandyBounce, X = 0f, Y = 0f, Radius = 0.8f, Telegraph = 0.1f, Duration = 30f });
            Run(sim, 20);
            BulletSpawn s = Bullet(0f, 3f, MathX.DownAngle, 4f);
            sim.Bullets.Spawn(ref s);
            Run(sim, 50);
            Assert.AreEqual(1, sim.Bullets.Count);
            EnemyBullet b = sim.Bullets.Items[0];
            Assert.Greater(b.dirY, 0.9f, "a head-on shot bounces straight back");
            Assert.Greater(b.y, 0.8f);
        }

        [Test]
        public void IceBarriers_HurtOnlyAfterTheirTelegraph()
        {
            GameSim sim = Arena();
            Player p = sim.Players[0];
            Run(sim, 5);
            p.Invuln = 0f; p.Shields = 0;
            int hp = p.Hp;
            Zone z = sim.Zones.Spawn(sim, new ZoneSpawn { Kind = ZoneKind.IceBarrier, X = p.X, Y = p.Y, Width = 3f, Height = 0.8f, Radius = 1.5f, Telegraph = 1f, Duration = 3f });
            Assert.IsNotNull(z);
            Run(sim, 40);
            Assert.AreEqual(hp, p.Hp, "no damage while the barrier is only a warning");
            Run(sim, 40);
            Assert.AreEqual(hp - 1, p.Hp, "the barrier is solid once the telegraph ends");
        }
    
        [Test]
        public void ClearingHostileZones_WhileZonesAreStepping_IsSafe()
        {
            // A friendly zone can land the killing blow on a boss; the defeat clears hostile zones from inside
            // ZoneSystem.Step. That used to remove list entries under the loop and throw.
            var sim = new GameSim(new SimConfig { Mode = GameMode.Sandbox, Seed = 5 });
            for (int i = 0; i < 6; i++) sim.Zones.Spawn(ZoneKind.LavaEruption, -3f + i, 2f, 0.6f, 5f, 5f);
            Zone friendly = sim.Zones.Spawn(ZoneKind.BurnGround, 0f, 4f, 1f, 0f, 5f, 1f, 0);
            sim.Zones.Spawn(ZoneKind.FireBarrier, 2f, 5f, 0.6f, 5f, 5f);
            var inputs = new InputFrame[1];
            sim.Step(inputs);
            int hostileBefore = 0;
            foreach (Zone z in sim.Zones.Items) if (z.Hostile && !z.Dead) hostileBefore++;
            Assert.AreEqual(7, hostileBefore);

            // Reproduce the re-entrant call directly: clearing during a step must only mark, never remove.
            var stepping = typeof(ZoneSystem).GetField("_stepping", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            stepping.SetValue(sim.Zones, true);
            int count = sim.Zones.Items.Count;
            sim.Zones.ClearHostile();
            Assert.AreEqual(count, sim.Zones.Items.Count, "no entry may be removed while the list is being walked");
            stepping.SetValue(sim.Zones, false);
            Assert.AreEqual(0, sim.Zones.CountOf(ZoneKind.LavaEruption));
            Assert.IsFalse(friendly.Dead);

            Assert.DoesNotThrow(() => { for (int i = 0; i < 5; i++) sim.Step(inputs); });
            foreach (Zone z in sim.Zones.Items) Assert.IsFalse(z.Hostile, "dead hostile zones are swept by the next step");
        }
}
}
