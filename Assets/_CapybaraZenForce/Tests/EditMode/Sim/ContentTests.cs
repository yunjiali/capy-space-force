using System.Collections.Generic;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>Structural checks on the content database.</summary>
    public class ContentTests
    {
        [Test]
        public void Database_IsInternallyConsistent()
        {
            List<string> errors = Content.Validate();
            Assert.AreEqual(0, errors.Count, string.Join("\n", errors));
        }

        [Test]
        public void Aircraft_FollowTheAttributeTable()
        {
            // The attribute table from the design specification (docs/GAME_DESIGN.md, section 7).
            Dictionary<string, int[]> table = new Dictionary<string, int[]>
            {
                { "orange_fighter", new[] { 60, 60, 60, 60, 60 } }, { "bamboo_storm", new[] { 45, 85, 75, 45, 50 } }, { "coconut_bomber", new[] { 85, 35, 40, 70, 70 } },
                { "bubble_guardian", new[] { 40, 50, 45, 90, 75 } }, { "thunder_cappy", new[] { 60, 75, 70, 40, 55 } }, { "rainbow_phantom", new[] { 45, 60, 90, 35, 70 } },
                { "frost_glider", new[] { 55, 50, 70, 65, 60 } }, { "phoenix_rider", new[] { 80, 60, 55, 35, 70 } }, { "nebula_voyager", new[] { 75, 40, 55, 45, 85 } },
                { "forest_spirit", new[] { 50, 55, 60, 65, 70 } }, { "dream_weaver", new[] { 40, 55, 75, 45, 85 } }, { "solar_emperor", new[] { 75, 45, 35, 65, 80 } }
            };
            Assert.AreEqual(12, table.Count);
            foreach (AircraftDef a in Content.Aircrafts)
            {
                Assert.AreEqual(300, a.TotalPoints, a.Id + " must total exactly 300 points");
                Assert.IsTrue(table.ContainsKey(a.Id), "unexpected aircraft " + a.Id);
                int[] t = table[a.Id];
                Assert.AreEqual(t, new[] { a.Attack, a.FireRate, a.Mobility, a.Defence, a.Special }, a.Id + " attributes (attack, fire rate, mobility, defence, special)");
            }
        }

        [Test]
        public void Aircraft_AttributesChangeHowTheyPlay()
        {
            SimConfig Cfg(string id) => new SimConfig { Mode = GameMode.Sandbox, Players = new[] { new PlayerSetup { AircraftId = id } } };
            Player fast = new GameSim(Cfg("rainbow_phantom")).Players[0], slow = new GameSim(Cfg("coconut_bomber")).Players[0];
            Player tank = new GameSim(Cfg("bubble_guardian")).Players[0], glass = new GameSim(Cfg("phoenix_rider")).Players[0];
            Player hitter = new GameSim(Cfg("solar_emperor")).Players[0], rapid = new GameSim(Cfg("bamboo_storm")).Players[0];
            Assert.Greater(fast.MoveSpeed, slow.MoveSpeed * 1.25f, "Mobility 90 vs 40");
            Assert.Greater(hitter.DamageMul, rapid.DamageMul * 1.2f, "Attack 75 vs 45");
            Assert.Greater(rapid.FireRateMul, hitter.FireRateMul * 1.25f, "Fire rate 85 vs 45");
            Assert.IsTrue(tank.MaxShields > glass.MaxShields || tank.ShieldRegenTime < glass.ShieldRegenTime * 0.8f, "Defence 90 vs 35");
            float fastSpecial = new GameSim(Cfg("nebula_voyager")).Players[0].SpecialCooldownMax / Content.Aircraft("nebula_voyager").SpecialCooldown;
            float slowSpecial = new GameSim(Cfg("bamboo_storm")).Players[0].SpecialCooldownMax / Content.Aircraft("bamboo_storm").SpecialCooldown;
            Assert.Less(fastSpecial, slowSpecial, "Special 85 vs 50 should recharge relatively sooner");
        }

        [Test]
        public void Identifiers_AreStable_LowerSnakeCase_AndUnique()
        {
            HashSet<string> all = new HashSet<string>();
            void Check(string id, string kind)
            {
                Assert.IsFalse(string.IsNullOrEmpty(id), kind + " without id");
                foreach (char c in id) Assert.IsTrue((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == ':', kind + " id '" + id + "' must be lower snake case");
                Assert.IsTrue(all.Add(kind + "/" + id), "duplicate " + kind + " id " + id);
            }
            foreach (AircraftDef d in Content.Aircrafts) Check(d.Id, "aircraft");
            foreach (PilotDef d in Content.Pilots) Check(d.Id, "pilot");
            foreach (WeaponDef d in Content.Weapons) Check(d.Id, "weapon");
            foreach (UpgradeDef d in Content.Upgrades) Check(d.Id, "upgrade");
            foreach (EnemyDef d in Content.Enemies) Check(d.Id, "enemy");
            foreach (BossDef d in Content.Bosses) Check(d.Id, "boss");
            foreach (WorldDef d in Content.Worlds) Check(d.Id, "world");
            foreach (AchievementDef d in Content.Achievements) Check(d.Id, "achievement");
            foreach (SkinDef d in Content.Skins) Check(d.Id, "skin");
            foreach (ModifierDef d in Content.Modifiers) Check(d.Id, "modifier");
        }

        [Test]
        public void Worlds_HaveCompleteMissions()
        {
            foreach (WorldDef w in Content.Worlds)
            {
                Assert.IsNotNull(Content.Boss(w.MidBossId), w.Id + " mid-boss");
                Assert.IsNotNull(Content.Boss(w.FinalBossId), w.Id + " final boss");
                Assert.IsFalse(Content.Boss(w.MidBossId).IsFinal, w.Id + " mid-boss flagged as final");
                Assert.IsTrue(Content.Boss(w.FinalBossId).IsFinal, w.Id + " final boss not flagged as final");
                Assert.GreaterOrEqual(w.EnemyIds.Length, 4, w.Id + " needs at least four enemy families");
                foreach (string id in w.EnemyIds) Assert.IsNotNull(Content.Enemy(id), w.Id + " references unknown enemy " + id);
                Assert.AreEqual(3, w.Objectives.Length, w.Id + " objectives");
                Assert.GreaterOrEqual(w.Story.Length, 2, w.Id + " story lines");
                Assert.IsFalse(string.IsNullOrEmpty(w.FragmentName), w.Id + " fragment");
                Assert.Greater(w.Timeline.Count, 40, w.Id + " timeline is too thin for a full mission");

                int mid = 0, fin = 0, waves = 0; float last = -1f;
                HashSet<string> used = new HashSet<string>();
                foreach (TimelineEvent e in w.Timeline)
                {
                    Assert.GreaterOrEqual(e.Time, last, w.Id + " timeline must be in time order");
                    last = e.Time;
                    if (e.Kind == TimelineKind.MidBoss) mid++;
                    if (e.Kind == TimelineKind.FinalBoss) fin++;
                    if (e.Kind == TimelineKind.Wave || e.Kind == TimelineKind.Elite) { waves++; used.Add(e.EnemyId); Assert.IsNotNull(Content.Enemy(e.EnemyId), w.Id + " wave of unknown enemy " + e.EnemyId); }
                }
                Assert.AreEqual(1, mid, w.Id + " needs exactly one mid-boss encounter");
                Assert.AreEqual(1, fin, w.Id + " needs exactly one final boss encounter");
                Assert.GreaterOrEqual(waves, 30, w.Id + " waves");
                foreach (string id in w.EnemyIds) Assert.IsTrue(used.Contains(id), w.Id + ": enemy " + id + " is listed but never appears in the mission");
            }
        }

        [Test]
        public void HostileBullets_NeverUseThePlayerPalette()
        {
            // Enemy bullets must read differently from friendly fire: world palettes avoid the squadron's orange-gold.
            foreach (WorldDef w in Content.Worlds)
            {
                Assert.AreEqual(4, w.HostilePalette.Length, w.Id);
                foreach (uint c in w.HostilePalette)
                {
                    int r = (int)((c >> 16) & 255), g = (int)((c >> 8) & 255), b = (int)(c & 255);
                    bool orangeGold = r > 220 && g > 110 && g < 215 && b < 90;
                    Assert.IsFalse(orangeGold, w.Id + " hostile colour #" + c.ToString("X6") + " is too close to friendly orange");
                }
            }
        }
    }
}
