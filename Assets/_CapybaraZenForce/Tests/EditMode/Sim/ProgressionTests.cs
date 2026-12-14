using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tests
{
    /// <summary>Save files, the hangar, the economy and achievements.</summary>
    public class ProgressionTests
    {
        private static Profile BusyProfile()
        {
            Profile p = new Profile { Coins = 4321, Crystals = 17, TotalCoinsEarned = 9000 };
            p.OwnedAircraft.Add("coconut_bomber");
            p.OwnedPilots.Add("coconut_chief");
            p.SelectedAircraft[0] = "coconut_bomber";
            p.SelectedPilot[0] = "coconut_chief";
            p.ComponentLevels("coconut_bomber")[(int)ComponentKind.Engine] = 3;
            p.ComponentLevels("orange_fighter")[(int)ComponentKind.WeaponModule] = 5;
            WorldRecord w = p.World("orange_island");
            w.Cleared[1] = true; w.BestScore[1] = 123456; w.BestStars[1] = 2; w.BestTime[1] = 301.5f; w.Fragment = true; w.ObjectivesMask = 5; w.Plays = 4; w.BestRank = "A";
            BossRecord b = p.Boss("coconut_crusher");
            b.Seen = true; b.Defeats = 3; b.BestTime = 41.2f; b.NoDamage = true; b.BestDifficulty = 2;
            p.Survival[1].BestTime = 615f; p.Survival[1].BestScore = 99999; p.Survival[1].BestSegments = 2;
            p.RushSet("rush_set_1").Cleared = true;
            foreach (UpgradeDef u in Content.Upgrades) if (u.Category == UpgradeCategory.Synergy) { p.Synergies.Add(u.Id); break; }
            p.Evolutions.Add("orange_vulcan");
            p.AircraftFlown.Add("orange_fighter");
            p.Seen.Add("tutorial_move");
            p.TotalRescues = 12; p.TotalGrazes = 345; p.TotalZenActivations = 6; p.TotalKills = 789; p.TotalRuns = 9; p.BestCombo = 77; p.PlaySeconds = 3600.5;
            p.Settings.MusicVolume = 0.35f; p.Settings.ReducedFlash = true; p.Settings.ColourBlindMode = 1; p.Settings.LargeText = true; p.Settings.TargetFrameRate = 30;
            p.Settings.Players[1].AutoZen = true; p.Settings.Players[1].BeginnerProtection = true; p.Settings.Players[1].TouchSensitivity = 1.4f;
            Achievements.Refresh(p, null);      // a real profile is always consistent: whatever it has earned is already recorded and paid
            p.Coins = 4321; p.Crystals = 17; p.TotalCoinsEarned = 9000;
            return p;
        }

        private static string Json(Profile p) => MiniJson.Serialize(p.ToJson());

        // ---- save files ---------------------------------------------------------------------------

        [Test]
        public void Save_RoundTrips_EveryField()
        {
            Profile p = BusyProfile();
            MemorySaveStorage store = new MemorySaveStorage();
            Assert.IsTrue(SaveSystem.Save(store, p));
            LoadResult r = SaveSystem.Load(store);
            Assert.AreEqual(LoadStatus.Ok, r.Status, r.Message);
            Assert.AreEqual(SaveSystem.CurrentVersion, r.FileVersion);
            Assert.AreEqual(Json(p), Json(r.Profile));
            Assert.AreEqual(0.35f, r.Profile.Settings.MusicVolume, 1e-4f);
            Assert.IsTrue(r.Profile.Settings.Players[1].AutoZen);
        }

        [Test]
        public void Load_WithNoFiles_StartsANewProfile()
        {
            LoadResult r = SaveSystem.Load(new MemorySaveStorage());
            Assert.AreEqual(LoadStatus.NewProfile, r.Status);
            Assert.IsTrue(r.Profile.OwnedAircraft.Contains(Profile.StarterAircraft));
            Assert.AreEqual(0, r.Profile.Coins);
        }

        [Test]
        public void Corruption_IsDetected_ByChecksumLengthAndFormat()
        {
            string good = SaveSystem.Encode(BusyProfile());
            Assert.IsTrue(SaveSystem.TryDecode(good, out _, out int v, out _));
            Assert.AreEqual(SaveSystem.CurrentVersion, v);

            int at = good.IndexOf("4321", StringComparison.Ordinal);
            string edited = good.Substring(0, at) + "9321" + good.Substring(at + 4);            // same length, different contents
            Assert.IsFalse(SaveSystem.TryDecode(edited, out _, out _, out string e1)); StringAssert.Contains("checksum", e1);
            Assert.IsFalse(SaveSystem.TryDecode(good.Substring(0, good.Length / 2), out _, out _, out string e2)); StringAssert.Contains("truncated", e2);
            Assert.IsFalse(SaveSystem.TryDecode("", out _, out _, out _));
            Assert.IsFalse(SaveSystem.TryDecode("{\"hello\":1}\n{}", out _, out _, out _));
            Assert.IsFalse(SaveSystem.TryDecode("not json at all", out _, out _, out _));
        }

        [Test]
        public void DamagedSave_IsRecoveredFromTheBackup_AndTheEvidenceKept()
        {
            MemorySaveStorage store = new MemorySaveStorage();
            Profile p = BusyProfile();
            SaveSystem.Save(store, p);                      // first save: no backup yet
            p.Coins += 100;
            SaveSystem.Save(store, p);                      // second save: the first becomes the backup
            Assert.IsTrue(store.Exists(SaveSystem.BackupName));
            string damaged = store.Entries[SaveSystem.MainName].Substring(0, 80);
            store.Entries[SaveSystem.MainName] = damaged;

            LoadResult r = SaveSystem.Load(store);
            Assert.AreEqual(LoadStatus.RecoveredFromBackup, r.Status);
            Assert.AreEqual(4321, r.Profile.Coins, "the backup holds the previous good save");
            Assert.AreEqual(damaged, store.Entries[SaveSystem.CorruptName], "the damaged file must be kept aside, not silently deleted");
            Assert.AreEqual(LoadStatus.Ok, SaveSystem.Load(store).Status, "recovery re-writes a healthy main save");
        }

        [Test]
        public void TwoDamagedCopies_ResetCleanly_WithoutLosingTheFiles()
        {
            MemorySaveStorage store = new MemorySaveStorage();
            store.Entries[SaveSystem.MainName] = "garbage";
            store.Entries[SaveSystem.BackupName] = "more garbage";
            LoadResult r = SaveSystem.Load(store);
            Assert.AreEqual(LoadStatus.ResetAfterCorruption, r.Status);
            Assert.AreEqual(0, r.Profile.Coins);
            Assert.AreEqual("garbage", store.Entries[SaveSystem.CorruptName]);
            Assert.IsNotEmpty(r.Message);
        }

        [Test]
        public void ACorruptSave_NeverOverwritesAGoodBackup()
        {
            MemorySaveStorage store = new MemorySaveStorage();
            Profile p = BusyProfile();
            SaveSystem.Save(store, p);
            SaveSystem.Save(store, p);
            string backup = store.Entries[SaveSystem.BackupName];
            store.Entries[SaveSystem.MainName] = "garbage";
            SaveSystem.Save(store, new Profile());          // saving over a damaged main must not copy the damage into the backup
            Assert.AreEqual(backup, store.Entries[SaveSystem.BackupName]);
        }

        [Test]
        public void Version1Saves_AreMigrated()
        {
            // The version 1 layout: shared component levels and a single selection.
            Dictionary<string, object> v1 = new Dictionary<string, object>();
            v1["coins"] = 500.0; v1["crystals"] = 4.0;
            v1["aircraft"] = new List<object> { "orange_fighter", "coconut_bomber" };
            v1["pilots"] = new List<object> { "classic_orange", "coconut_chief" };
            v1["componentLevels"] = new List<object> { 2.0, 1.0, 0.0, 3.0, 0.0 };
            v1["selectedAircraft"] = "coconut_bomber";
            v1["selectedPilot"] = "coconut_chief";
            MemorySaveStorage store = new MemorySaveStorage();
            store.Entries[SaveSystem.MainName] = SaveSystem.Encode(v1, 1);

            LoadResult r = SaveSystem.Load(store);
            Assert.AreEqual(LoadStatus.Migrated, r.Status, r.Message);
            Assert.AreEqual(1, r.FileVersion);
            Assert.AreEqual(500, r.Profile.Coins);
            Assert.AreEqual("coconut_bomber", r.Profile.SelectedAircraft[0]);
            Assert.AreEqual("coconut_chief", r.Profile.SelectedPilot[0]);
            CollectionAssert.AreEqual(new[] { 2, 1, 0, 3, 0 }, r.Profile.ComponentLevels("coconut_bomber"));
            CollectionAssert.AreEqual(new[] { 2, 1, 0, 3, 0 }, r.Profile.ComponentLevels("orange_fighter"));

            SaveSystem.Save(store, r.Profile);
            Assert.IsTrue(SaveSystem.TryDecode(store.Entries[SaveSystem.MainName], out _, out int version, out _));
            Assert.AreEqual(SaveSystem.CurrentVersion, version);
            Assert.IsTrue(SaveSystem.TryDecode(store.Entries[SaveSystem.BackupName], out _, out int backupVersion, out _));
            Assert.AreEqual(1, backupVersion, "the original version 1 file is preserved as the backup");
        }

        [Test]
        public void SavesFromANewerBuild_AreKeptAside_NotDestroyed()
        {
            MemorySaveStorage store = new MemorySaveStorage();
            Dictionary<string, object> future = BusyProfile().ToJson();
            future["somethingNew"] = "from the future";
            string text = SaveSystem.Encode(future, SaveSystem.CurrentVersion + 5);
            store.Entries[SaveSystem.MainName] = text;
            LoadResult r = SaveSystem.Load(store);
            Assert.AreEqual(LoadStatus.FromNewerVersion, r.Status);
            Assert.AreEqual(4321, r.Profile.Coins, "known fields still load");
            Assert.AreEqual(text, store.Entries[SaveSystem.NewerName]);
        }

        [Test]
        public void HandEditedSaves_CannotProduceInvalidState()
        {
            Dictionary<string, object> d = new Profile().ToJson();
            d["coins"] = -50.0;
            d["aircraft"] = new List<object> { "orange_fighter", "made_up_ship" };
            d["selAircraft"] = new List<object> { "solar_emperor", "made_up_ship" };      // not owned
            d["components"] = new Dictionary<string, object> { { "orange_fighter", new List<object> { 99.0, -3.0, 2.0 } }, { "made_up_ship", new List<object> { 1.0 } } };
            d["achievements"] = new List<object> { "ach_does_not_exist" };
            Profile p = Profile.FromJson(d);
            Assert.AreEqual(0, p.Coins);
            Assert.IsFalse(p.OwnedAircraft.Contains("made_up_ship"));
            Assert.AreEqual(Profile.StarterAircraft, p.SelectedAircraft[0]);
            CollectionAssert.AreEqual(new[] { 5, 0, 2, 0, 0 }, p.ComponentLevels("orange_fighter"));
            Assert.IsFalse(p.Components.ContainsKey("made_up_ship"));
            Assert.AreEqual(0, p.Achievements.Count);
        }

        [Test]
        public void FileStorage_WritesAtomically_AndReadsBack()
        {
            string dir = Path.Combine(Path.GetTempPath(), "czf-save-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                FileSaveStorage store = new FileSaveStorage(dir);
                Assert.IsFalse(store.Exists(SaveSystem.MainName));
                Assert.IsNull(store.Read(SaveSystem.MainName));
                Profile p = BusyProfile();
                Assert.IsTrue(SaveSystem.Save(store, p));
                p.Coins = 1;
                Assert.IsTrue(SaveSystem.Save(store, p));
                Assert.IsTrue(File.Exists(Path.Combine(dir, SaveSystem.MainName)));
                Assert.IsTrue(File.Exists(Path.Combine(dir, SaveSystem.BackupName)));
                Assert.AreEqual(0, Directory.GetFiles(dir, "*.tmp").Length, "no temporary files may be left behind");
                LoadResult r = SaveSystem.Load(new FileSaveStorage(dir));
                Assert.AreEqual(LoadStatus.Ok, r.Status);
                Assert.AreEqual(1, r.Profile.Coins);

                File.WriteAllText(Path.Combine(dir, SaveSystem.MainName), "damaged");
                r = SaveSystem.Load(new FileSaveStorage(dir));
                Assert.AreEqual(LoadStatus.RecoveredFromBackup, r.Status);
                Assert.AreEqual(4321, r.Profile.Coins);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // ---- hangar -------------------------------------------------------------------------------

        [Test]
        public void Aircraft_NeedTheirWorldCleared_AndEnoughCoins()
        {
            Profile p = new Profile();
            AircraftDef bomber = Content.Aircraft("coconut_bomber");
            Assert.AreEqual(PurchaseResult.Locked, Hangar.BuyAircraft(p, bomber.Id));
            p.World(bomber.UnlockWorldId).Cleared[0] = true;
            Achievements.Refresh(p, null);
            p.Coins = 0;
            Assert.AreEqual(PurchaseResult.NotEnoughCoins, Hangar.BuyAircraft(p, bomber.Id));
            p.Coins = bomber.UnlockCost + 10;
            Assert.AreEqual(PurchaseResult.Ok, Hangar.BuyAircraft(p, bomber.Id));
            Assert.AreEqual(10, p.Coins);
            Assert.IsTrue(p.OwnedAircraft.Contains(bomber.Id));
            Assert.IsTrue(p.OwnedPilots.Contains(bomber.DefaultPilotId), "an aircraft arrives with its pilot");
            Assert.AreEqual(PurchaseResult.AlreadyOwned, Hangar.BuyAircraft(p, bomber.Id));
            Assert.AreEqual(PurchaseResult.Unknown, Hangar.BuyAircraft(p, "nope"));
            Assert.IsFalse(Hangar.SelectAircraft(p, 0, "solar_emperor"), "cannot select an aircraft that is not owned");
            Assert.IsTrue(Hangar.SelectAircraft(p, 1, bomber.Id));
        }

        [Test]
        public void Components_CostTheListedPrice_AndStopAtTheirMaximum()
        {
            Profile p = new Profile { Coins = 100000 };
            ComponentDef c = Content.Component(ComponentKind.Engine);
            long spent = 0;
            for (int level = 0; level < c.MaxLevel; level++)
            {
                Assert.AreEqual(c.Costs[level], Hangar.ComponentCost(p, "orange_fighter", ComponentKind.Engine));
                Assert.AreEqual(PurchaseResult.Ok, Hangar.UpgradeComponent(p, "orange_fighter", ComponentKind.Engine));
                spent += c.Costs[level];
            }
            Assert.AreEqual(100000 - spent, p.Coins);
            Assert.AreEqual(-1, Hangar.ComponentCost(p, "orange_fighter", ComponentKind.Engine));
            Assert.AreEqual(PurchaseResult.MaxLevel, Hangar.UpgradeComponent(p, "orange_fighter", ComponentKind.Engine));
            Assert.AreEqual(PurchaseResult.Locked, Hangar.UpgradeComponent(p, "solar_emperor", ComponentKind.Engine), "cannot upgrade an aircraft that is not owned");
            p.Coins = 0;
            Assert.AreEqual(PurchaseResult.NotEnoughCoins, Hangar.UpgradeComponent(p, "orange_fighter", ComponentKind.Armour));
        }

        [Test]
        public void PermanentPower_StaysModest()
        {
            // Fully upgraded components must help, but never by more than about 15 % in any one direction.
            Profile p = new Profile();
            for (int k = 0; k < 5; k++) p.ComponentLevels("orange_fighter")[k] = Content.Component((ComponentKind)k).MaxLevel;
            GameSim maxed = new GameSim(Hangar.BuildConfig(p, GameMode.Campaign, "orange_island", Difficulty.Medium, 1));
            GameSim plain = new GameSim(Hangar.BuildConfig(new Profile(), GameMode.Campaign, "orange_island", Difficulty.Medium, 1));
            Player a = maxed.Players[0], b = plain.Players[0];
            Assert.Greater(a.DamageMul, b.DamageMul); Assert.LessOrEqual(a.DamageMul / b.DamageMul, 1.15f);
            Assert.Greater(a.MoveSpeed, b.MoveSpeed); Assert.LessOrEqual(a.MoveSpeed / b.MoveSpeed, 1.15f);
            Assert.Greater(a.ZenGainMul, b.ZenGainMul); Assert.LessOrEqual(a.ZenGainMul / b.ZenGainMul, 1.15f);
            Assert.Greater(a.SecondaryMul, b.SecondaryMul); Assert.LessOrEqual(a.SecondaryMul / b.SecondaryMul, 1.2f);
            Assert.Less(a.ShieldRegenTime, b.ShieldRegenTime); Assert.GreaterOrEqual(a.ShieldRegenTime / b.ShieldRegenTime, 0.75f);
            Assert.AreEqual(b.MaxHp, a.MaxHp, "components never add hearts");
        }

        [Test]
        public void Cosmetics_AndPilots_FollowTheirRules()
        {
            Profile p = new Profile { Coins = 1000, Crystals = 20 };
            SkinDef coinSkin = null, crystalSkin = null, otherSkin = null;
            foreach (SkinDef s in Content.Skins)
            {
                if (s.AircraftId == "orange_fighter" && s.CostCoins > 0) coinSkin = s;
                if (s.AircraftId == "orange_fighter" && s.CostCrystals > 0) crystalSkin = s;
                if (s.AircraftId != "orange_fighter") otherSkin = s;
            }
            Assert.AreEqual(PurchaseResult.Ok, Hangar.BuySkin(p, coinSkin.Id));
            Assert.AreEqual(1000 - coinSkin.CostCoins, p.Coins);
            Assert.AreEqual(PurchaseResult.Ok, Hangar.BuySkin(p, crystalSkin.Id));
            Assert.AreEqual(20 - crystalSkin.CostCrystals, p.Crystals);
            Assert.AreEqual(PurchaseResult.Locked, Hangar.BuySkin(p, otherSkin.Id), "skins need their aircraft");
            Assert.IsTrue(Hangar.SelectSkin(p, "orange_fighter", coinSkin.Id));
            Assert.IsFalse(Hangar.SelectSkin(p, "orange_fighter", otherSkin.Id));
            Assert.AreEqual(coinSkin.Id, Hangar.BuildSetup(p, 0).SkinId);
            Assert.IsTrue(Hangar.SelectSkin(p, "orange_fighter", null));
            Assert.IsNull(Hangar.BuildSetup(p, 0).SkinId);

            Assert.AreEqual(PurchaseResult.Locked, Hangar.BuyPilot(p, "golden_guardian"), "Marigold is earned, never bought");
            int before = p.Crystals;
            Assert.AreEqual(PurchaseResult.Ok, Hangar.BuyPilot(p, "bubble_medic"));
            Assert.AreEqual(before - Content.Pilot("bubble_medic").UnlockCrystals, p.Crystals);
            Assert.AreEqual(PurchaseResult.AlreadyOwned, Hangar.BuyPilot(p, "bubble_medic"));
            Assert.IsTrue(Hangar.SelectPilot(p, 0, "bubble_medic"));
            Assert.AreEqual("bubble_medic", Hangar.BuildSetup(p, 0).PilotId);
            Assert.IsFalse(Hangar.SelectPilot(p, 0, "frost_sage"), "cannot select a pilot that has not joined yet");

            foreach (BeamSkinDef b in Content.BeamSkins)
            {
                if (b.Id == Profile.StarterBeamSkin) continue;
                p.Crystals = b.CostCrystals;
                Assert.AreEqual(PurchaseResult.Ok, Hangar.BuyBeamSkin(p, b.Id));
                Assert.IsTrue(Hangar.SelectBeamSkin(p, b.Id));
            }
        }

        [Test]
        public void AlternativePrimaries_CanBeMounted_OnlyWhereAllowed()
        {
            Profile p = new Profile();
            AircraftDef a = Content.Aircraft("orange_fighter");
            Assert.IsTrue(Hangar.SelectPrimary(p, a.Id, a.AltPrimaryIds[0]));
            Assert.AreEqual(a.AltPrimaryIds[0], Hangar.BuildSetup(p, 0).PrimaryWeaponId);
            GameSim sim = new GameSim(Hangar.BuildConfig(p, GameMode.Practice, "orange_island", Difficulty.Easy, 3));
            Assert.AreEqual(a.AltPrimaryIds[0], sim.Players[0].Primary.Def.Id);
            string foreign = null;
            foreach (WeaponDef w in Content.Weapons) if (w.Slot == WeaponSlot.Primary && !Hangar.CanMount(a, w.Id)) { foreign = w.Id; break; }
            Assert.IsFalse(Hangar.SelectPrimary(p, a.Id, foreign));
            Assert.IsTrue(Hangar.SelectPrimary(p, a.Id, a.PrimaryWeaponId));
            Assert.AreEqual(a.PrimaryWeaponId, Hangar.BuildSetup(p, 0).PrimaryWeaponId);
        }

        // ---- rewards ------------------------------------------------------------------------------

        private static GameSim PlayWorldOne(Profile p, Difficulty d, ulong seed, out HeadlessRun.Result result)
        {
            SimConfig cfg = Hangar.BuildConfig(p, GameMode.Campaign, "orange_island", d, seed);
            cfg.EmitEvents = false;
            GameSim sim = new GameSim(cfg);
            result = HeadlessRun.Play(sim, 0.85f, 900f);
            return sim;
        }

        [Test]
        public void ClearingAWorld_PaysCoins_RecordsProgress_AndOpensTheNextSteps()
        {
            Profile p = new Profile();
            GameSim sim = PlayWorldOne(p, Difficulty.Medium, 4242, out HeadlessRun.Result run);
            Assert.AreEqual(SimPhase.Victory, run.Phase);
            MissionReport r = Rewards.Evaluate(sim);
            Assert.IsTrue(r.Victory);
            Assert.GreaterOrEqual(r.Stars, 1); Assert.LessOrEqual(r.Stars, 3);
            Assert.IsNotEmpty(r.Rank);
            Assert.Greater(r.CoinsCollected, 0);
            Assert.AreEqual(sim.World.CoinReward, r.CoinsClear);
            Rewards.Apply(p, r, sim);

            Assert.IsTrue(r.FirstClear); Assert.IsTrue(r.NewFragment); Assert.IsTrue(r.NewBestScore);
            Assert.AreEqual(sim.World.CoinReward, r.CoinsFirstClear);
            Assert.AreEqual(r.CoinsTotal, p.Coins, "every coin on the results screen reaches the wallet, and nothing else does");
            Assert.AreEqual(r.CrystalsTotal, p.Crystals);
            Assert.IsTrue(p.WorldCleared("orange_island"));
            Assert.AreEqual(1, p.Fragments);
            Assert.AreEqual(2, p.BossesDefeated);
            CollectionAssert.Contains(r.NewAchievements, "ach_first_flight");
            CollectionAssert.Contains(r.NewAchievements, "ach_crab_cracker");
            CollectionAssert.Contains(r.NewAchievements, "ach_juiced");
            CollectionAssert.Contains(r.NowAvailableAircraft, "coconut_bomber");
            CollectionAssert.Contains(p.AircraftFlown, "orange_fighter");
            Assert.AreEqual(PurchaseResult.Ok, Hangar.CheckAircraft(p, Content.Aircraft("coconut_bomber")), "one clear of the first world must afford the first new aircraft");

            // A second clear still pays, but less, and never repeats the one-off rewards.
            long before = p.Coins;
            GameSim again = PlayWorldOne(p, Difficulty.Medium, 4242, out run);
            MissionReport r2 = Rewards.Evaluate(again);
            Rewards.Apply(p, r2, again);
            Assert.IsFalse(r2.FirstClear); Assert.IsFalse(r2.NewFragment);
            Assert.AreEqual(0, r2.CoinsFirstClear);
            Assert.Less(r2.CoinsClear, r.CoinsClear);
            Assert.AreEqual(0, r2.NowAvailableAircraft.Count);
            Assert.IsFalse(r2.NewAchievements.Contains("ach_first_flight"));
            Assert.AreEqual(before + r2.CoinsTotal, p.Coins);
            Assert.AreEqual(2, p.World("orange_island").Plays);
        }

        [Test]
        public void ADefeat_KeepsWhatWasCollected_ButRecordsNoClear()
        {
            Profile p = new Profile();
            SimConfig cfg = Hangar.BuildConfig(p, GameMode.Campaign, "orange_island", Difficulty.Medium, 5);
            cfg.EmitEvents = false;
            GameSim sim = new GameSim(cfg);
            InputFrame[] idle = new InputFrame[2];
            for (int f = 0; f < 60 * 600 && !sim.Finished; f++)
            {
                if (sim.Phase == SimPhase.UpgradeChoice) { sim.ChooseUpgrade(0, 0); continue; }
                sim.Step(idle);                              // parked under fire: eventually shot down
            }
            Assert.AreEqual(SimPhase.Defeat, sim.Phase);
            MissionReport r = Rewards.Evaluate(sim);
            Rewards.Apply(p, r, sim);
            Assert.IsFalse(r.Victory);
            Assert.AreEqual(0, r.Stars); Assert.AreEqual(0, r.CoinsClear); Assert.AreEqual(0, r.CoinsFirstClear);
            Assert.IsFalse(p.WorldCleared("orange_island"));
            Assert.AreEqual(r.CoinsTotal, p.Coins);
            Assert.AreEqual(1, p.World("orange_island").Plays);
        }

        [Test]
        public void HarderDifficulties_PayMore()
        {
            float last = 0f;
            for (int d = 0; d < 4; d++)
            {
                float mul = Content.Difficulty((Difficulty)d).RewardMul;
                Assert.Greater(mul, last, ((Difficulty)d).ToString());
                last = mul;
            }
        }

        [Test]
        public void EveryAchievement_CanBeCompleted_AndPaysExactlyOnce()
        {
            Profile p = new Profile();
            foreach (WorldDef w in Content.Worlds)
            {
                WorldRecord r = p.World(w.Id);
                for (int d = 0; d < 4; d++) r.Cleared[d] = true;
                r.CoopCleared = true; r.Fragment = true;
            }
            foreach (BossDef b in Content.Bosses) { BossRecord r = p.Boss(b.Id); r.Defeats = 1; r.NoDamage = true; }
            foreach (UpgradeDef u in Content.Upgrades) if (u.Category == UpgradeCategory.Synergy) p.Synergies.Add(u.Id);
            foreach (WeaponDef w in Content.Weapons) if (w.Slot == WeaponSlot.Primary) p.Evolutions.Add(w.Id);
            foreach (AircraftDef a in Content.Aircrafts) { p.OwnedAircraft.Add(a.Id); p.AircraftFlown.Add(a.Id); }
            foreach (RushSetDef s in RushSets.All) p.RushSet(s.Id).Cleared = true;
            p.TotalRescues = 1000; p.TotalGrazes = 100000; p.TotalZenActivations = 1000; p.BestCombo = 1000; p.TotalCoinsEarned = 100000;
            p.Survival[1].BestTime = 4000f;

            List<string> done = new List<string>();
            Achievements.Refresh(p, done);
            foreach (AchievementDef a in Content.Achievements)
                Assert.IsTrue(p.Achievements.Contains(a.Id), a.Id + " (" + a.Kind + ") cannot be completed: progress " + Achievements.Progress(p, a) + " of " + a.Target);
            Assert.AreEqual(Content.Achievements.Count, done.Count);
            Assert.IsTrue(p.OwnedPilots.Contains("golden_guardian"), "Marigold joins once harmony is restored");

            long coins = p.Coins; int crystals = p.Crystals;
            Achievements.Refresh(p, done);
            Assert.AreEqual(coins, p.Coins, "rewards are paid once");
            Assert.AreEqual(crystals, p.Crystals);
        }

        [Test]
        public void ANewProfile_HasNoAchievements()
        {
            Profile p = new Profile();
            List<string> done = new List<string>();
            Achievements.Refresh(p, done);
            Assert.AreEqual(0, done.Count, string.Join(", ", done));
            Assert.AreEqual(0, p.Coins);
        }

        [Test]
        public void BossRushSets_CoverEveryBoss()
        {
            HashSet<string> standard = new HashSet<string>();
            RushSetDef gauntlet = RushSets.Get(RushSets.GauntletId);
            Assert.IsNotNull(gauntlet);
            foreach (RushSetDef s in RushSets.All)
            {
                Assert.IsNotEmpty(s.Name); Assert.IsNotEmpty(s.Description);
                if (s.Gauntlet || s.Id == RushSets.RandomId) continue;
                Assert.GreaterOrEqual(s.BossIds.Length, 2, s.Id);
                foreach (string id in s.BossIds) { Assert.IsNotNull(Content.Boss(id), id); Assert.IsTrue(standard.Add(id), id + " appears in two standard sets"); }
            }
            Assert.AreEqual(Content.Bosses.Count, standard.Count, "every boss belongs to exactly one standard set");
            Assert.AreEqual(Content.Bosses.Count, gauntlet.BossIds.Length);

            Profile p = new Profile();
            Assert.IsFalse(RushSets.Unlocked(p, gauntlet));
            p.Boss(Content.Bosses[0].Id).Defeats = 1; p.Boss(Content.Bosses[1].Id).Defeats = 1;
            string[] dip = RushSets.BossOrder(p, RushSets.Get(RushSets.RandomId), 7, false);
            Assert.AreEqual(2, dip.Length, "the Lucky Dip only draws bosses the player has already beaten");
            string[] a = RushSets.BossOrder(p, gauntlet, 11, true), b = RushSets.BossOrder(p, gauntlet, 11, true);
            CollectionAssert.AreEqual(a, b, "a shuffled order is reproducible from its seed");
            CollectionAssert.AreEquivalent(gauntlet.BossIds, a);
        }

        [Test]
        public void BossRush_Run_IsScoredAndRecorded()
        {
            Profile p = new Profile();
            RushSetDef set = RushSets.All[0];
            string[] order = { set.BossIds[0], set.BossIds[1] };
            SimConfig cfg = Hangar.BuildConfig(p, GameMode.BossRush, Content.Boss(order[0]).WorldId, Difficulty.Easy, 3, 1, order);
            cfg.EmitEvents = false;
            GameSim sim = new GameSim(cfg);
            HeadlessRun.Result run = HeadlessRun.Play(sim, 0.9f, 600f);
            Assert.AreEqual(SimPhase.Victory, run.Phase);
            MissionReport r = Rewards.Evaluate(sim, set.Id);
            Rewards.Apply(p, r, sim);
            Assert.IsTrue(p.RushSet(set.Id).Cleared);
            Assert.Greater(p.RushSet(set.Id).BestTime, 0f);
            Assert.Greater(r.Crystals, 0);
            Assert.AreEqual(r.CrystalsTotal, p.Crystals);
            CollectionAssert.Contains(r.NewAchievements, "ach_rush_1");

            // Each boss keeps its own best fight time for the collection screen, and only a faster fight replaces it.
            foreach (string id in order) Assert.Greater(p.Boss(id).BestTime, 0f, id);
            float first = p.Boss(order[0]).BestTime;
            Assert.Less(first, p.RushSet(set.Id).BestTime);
            sim.Stats.BossesDefeatedTimes[0] = first + 10f;
            Rewards.Apply(p, Rewards.Evaluate(sim, set.Id), sim);
            Assert.AreEqual(first, p.Boss(order[0]).BestTime);
            sim.Stats.BossesDefeatedTimes[0] = first * 0.5f;
            Rewards.Apply(p, Rewards.Evaluate(sim, set.Id), sim);
            Assert.AreEqual(first * 0.5f, p.Boss(order[0]).BestTime, 1e-4f);
        }

        [Test]
        public void TheEconomy_HasNoGrindWall()
        {
            // Everything essential (the other eleven aircraft) must be affordable from a modest number of ordinary clears.
            long aircraft = 0;
            foreach (AircraftDef a in Content.Aircrafts) aircraft += a.UnlockCost;
            Profile p = new Profile();
            GameSim sim = PlayWorldOne(p, Difficulty.Medium, 77, out _);
            MissionReport r = Rewards.Evaluate(sim);
            int repeatClear = r.CoinsCollected + (int)(r.CoinsClear * Rewards.RepeatClearShare) + r.CoinsObjectives;
            Assert.Greater(repeatClear, 0);
            float missionsForAllAircraft = (float)aircraft / repeatClear;
            Assert.LessOrEqual(missionsForAllAircraft, 60f, "repeat clears of the first world alone would need " + missionsForAllAircraft.ToString("0") + " runs to buy every aircraft");
            long achievementCoins = 0;
            foreach (AchievementDef a in Content.Achievements) achievementCoins += a.CoinReward;
            Assert.Greater(achievementCoins, aircraft / 2, "achievements should pay for a good share of the hangar");
        }
    }
}
