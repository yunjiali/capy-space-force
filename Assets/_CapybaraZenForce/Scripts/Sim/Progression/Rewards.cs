using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>Everything the results screen shows, and everything that gets written to the profile, for one finished run.</summary>
    public sealed class MissionReport
    {
        public GameMode Mode;
        public string WorldId;
        public Difficulty Difficulty;
        public bool Victory, Coop;
        public string RushSetId;                // Boss Rush only
        public float Time;
        public long Score;

        // ---- rating (campaign) -------------------------------------------------------------------
        public int Stars;                       // 0 (defeat) … 3
        public string Rank = "";                // S / A / B / C
        public float RatingPoints;              // 0..100
        public float KillPercent, RescuePercent, SurvivalPercent;
        public int ObjectivesDone, ObjectivesTotal;
        public int DamageTaken;
        public bool[] Objectives = Array.Empty<bool>();

        // ---- rewards -----------------------------------------------------------------------------
        public int CoinsCollected;              // picked up during the run (already includes boss drops)
        public int CoinsClear;                  // mission / segment / set bonus
        public int CoinsObjectives;
        public int CoinsFirstClear;
        public int CoinsAchievements;
        public int Crystals;                    // from the run itself
        public int CrystalsAchievements;
        public int CoinsTotal => CoinsCollected + CoinsClear + CoinsObjectives + CoinsFirstClear + CoinsAchievements;
        public int CrystalsTotal => Crystals + CrystalsAchievements;

        // ---- news (filled by Apply) --------------------------------------------------------------
        public bool FirstClear, NewFragment, NewBestScore, NewBestTime;
        public readonly List<string> NewAchievements = new List<string>();
        public readonly List<string> NewSynergies = new List<string>();
        public readonly List<string> NewBosses = new List<string>();
        public readonly List<string> NowAvailableAircraft = new List<string>();     // unlocked for purchase by this clear
        public readonly List<string> NewPilots = new List<string>();
        public string NewWorldId;               // next world opened
    }

    public static class Rewards
    {
        public const float RepeatClearShare = 0.4f;     // replaying a cleared world still pays, but less than the first time
        public const int ObjectiveCoins = 25;

        /// <summary>Scores a finished run. Pure: reads the simulation, changes nothing.</summary>
        public static MissionReport Evaluate(GameSim sim, string rushSetId = null)
        {
            MissionStats st = sim.Stats;
            DifficultyDef diff = sim.Diff;
            MissionReport r = new MissionReport
            {
                Mode = sim.Config.Mode, WorldId = sim.World.Id, Difficulty = diff.Level, Victory = sim.Phase == SimPhase.Victory,
                Coop = sim.Players.Length > 1, RushSetId = rushSetId, Time = st.Time, Score = st.Score, DamageTaken = st.DamageTaken
            };
            float rewardMul = diff.RewardMul * sim.Rules.RewardMul;
            r.CoinsCollected = (int)MathF.Round(st.Coins * sim.Rules.RewardMul);

            int killable = Math.Max(1, st.EnemiesSpawned);
            r.KillPercent = MathX.Clamp01((float)st.EnemiesKilled / killable) * 100f;
            r.RescuePercent = st.AnimalsTotal > 0 ? MathX.Clamp01((float)st.AnimalsRescued / st.AnimalsTotal) * 100f : 100f;
            int maxHp = 0;
            for (int i = 0; i < sim.Players.Length; i++) maxHp += sim.Players[i].MaxHp;
            r.SurvivalPercent = MathX.Clamp01(1f - (float)st.DamageTaken / Math.Max(1, maxHp + 2)) * 100f;

            switch (sim.Config.Mode)
            {
                case GameMode.Campaign:
                {
                    r.Objectives = (bool[])st.ObjectivesDone.Clone();
                    r.ObjectivesTotal = r.Objectives.Length;
                    for (int i = 0; i < r.Objectives.Length; i++) if (r.Objectives[i]) r.ObjectivesDone++;
                    float objectiveShare = r.ObjectivesTotal > 0 ? (float)r.ObjectivesDone / r.ObjectivesTotal : 1f;
                    // Completion 40, damage avoided 20, enemies 15, rescues 10, objectives 15.
                    r.RatingPoints = (r.Victory ? 40f : 40f * MathX.Clamp01(sim.Director.Progress) * 0.5f)
                                     + 0.20f * r.SurvivalPercent + 0.15f * r.KillPercent + 0.10f * r.RescuePercent + 15f * objectiveShare;
                    r.Rank = r.RatingPoints >= 90f ? "S" : r.RatingPoints >= 75f ? "A" : r.RatingPoints >= 55f ? "B" : "C";
                    if (r.Victory)
                    {
                        r.Stars = 1 + (r.ObjectivesDone >= 2 ? 1 : 0) + (r.ObjectivesDone >= 3 ? 1 : 0);
                        r.CoinsClear = (int)MathF.Round(sim.World.CoinReward * rewardMul);
                        r.CoinsObjectives = (int)MathF.Round(r.ObjectivesDone * ObjectiveCoins * rewardMul);
                    }
                    break;
                }
                case GameMode.Survival:
                {
                    // Paid per cleared segment, win or lose: Survival always ends in defeat or a voluntary stop.
                    r.CoinsClear = (int)MathF.Round(st.SegmentsCleared * 90f * rewardMul);
                    r.Crystals = st.SegmentsCleared >= 2 ? Math.Min(6, st.SegmentsCleared / 2) : 0;
                    r.Rank = st.SegmentsCleared >= 6 ? "S" : st.SegmentsCleared >= 4 ? "A" : st.SegmentsCleared >= 2 ? "B" : "C";
                    break;
                }
                case GameMode.BossRush:
                {
                    RushSetDef set = RushSets.Get(rushSetId);
                    r.CoinsClear = (int)MathF.Round(st.BossesDefeated * 30f * rewardMul);
                    if (r.Victory && set != null) r.Crystals = set.CrystalReward + (st.DamageTaken == 0 ? 2 : 0) + ((int)diff.Level >= 2 ? 1 : 0);
                    r.Rank = !r.Victory ? "C" : st.DamageTaken == 0 ? "S" : st.DamageTaken <= 2 ? "A" : "B";
                    break;
                }
            }
            return r;
        }

        /// <summary>Writes a report into the profile: currency, records, collections, achievements and unlock news.</summary>
        public static void Apply(Profile p, MissionReport r, GameSim sim)
        {
            MissionStats st = sim.Stats;
            int d = (int)r.Difficulty;
            p.TotalRuns++;
            p.PlaySeconds += st.Time;
            p.TotalRescues += st.AnimalsRescued; p.TotalGrazes += st.Grazes; p.TotalZenActivations += st.ZenUses; p.TotalKills += st.EnemiesKilled;
            if (st.MaxCombo > p.BestCombo) p.BestCombo = st.MaxCombo;

            for (int i = 0; i < st.SynergiesDiscovered.Count; i++)
                if (p.Synergies.Add(st.SynergiesDiscovered[i])) r.NewSynergies.Add(st.SynergiesDiscovered[i]);
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player pl = sim.Players[i];
                if (pl.Evolved && pl.Primary != null) p.Evolutions.Add(pl.Primary.Def.Id);
                if (r.Victory) p.AircraftFlown.Add(pl.Aircraft.Id);
            }
            for (int i = 0; i < st.BossesDefeatedIds.Count; i++)
            {
                BossRecord b = p.Boss(st.BossesDefeatedIds[i]);
                if (b.Defeats == 0) r.NewBosses.Add(st.BossesDefeatedIds[i]);
                b.Seen = true; b.Defeats++;
                float fight = i < st.BossesDefeatedTimes.Count ? st.BossesDefeatedTimes[i] : 0f;
                if (fight > 0f && (b.BestTime <= 0f || fight < b.BestTime)) b.BestTime = fight;
                if (d > b.BestDifficulty) b.BestDifficulty = d;
            }
            for (int i = 0; i < st.BossesNoDamageIds.Count; i++) p.Boss(st.BossesNoDamageIds[i]).NoDamage = true;
            for (int i = 0; i < sim.Bosses.Count; i++) p.Boss(sim.Bosses[i].Def.Id).Seen = true;      // met, even if the run ended there

            switch (r.Mode)
            {
                case GameMode.Campaign:
                {
                    WorldRecord w = p.World(r.WorldId);
                    w.Plays++;
                    for (int i = 0; i < r.Objectives.Length && i < 3; i++) if (r.Objectives[i]) w.ObjectivesMask |= 1 << i;
                    if (!r.Victory) break;
                    bool firstEver = !w.AnyClear;
                    r.FirstClear = !w.Cleared[d];
                    if (firstEver) r.CoinsFirstClear = sim.World.CoinReward;                // a one-off welcome bonus on top of the clear pay
                    else if (!r.FirstClear) r.CoinsClear = (int)MathF.Round(r.CoinsClear * RepeatClearShare);
                    if (r.FirstClear && d >= (int)Difficulty.Hard) r.Crystals += d == (int)Difficulty.Impossible ? 6 : 3;
                    if (r.Stars == 3 && w.BestStars[d] < 3) r.Crystals += 1;
                    w.Cleared[d] = true;
                    if (r.Coop) w.CoopCleared = true;
                    if (st.FragmentCollected && !w.Fragment) { w.Fragment = true; r.NewFragment = true; }
                    if (r.Score > w.BestScore[d]) { w.BestScore[d] = r.Score; r.NewBestScore = true; }
                    if (r.Stars > w.BestStars[d]) w.BestStars[d] = r.Stars;
                    if (w.BestTime[d] <= 0f || r.Time < w.BestTime[d]) { w.BestTime[d] = r.Time; r.NewBestTime = true; }
                    if (RankValue(r.Rank) > RankValue(w.BestRank)) w.BestRank = r.Rank;
                    if (firstEver)
                    {
                        for (int i = 0; i < Content.Aircrafts.Count; i++)
                            if (Content.Aircrafts[i].UnlockWorldId == r.WorldId && !p.OwnedAircraft.Contains(Content.Aircrafts[i].Id)) r.NowAvailableAircraft.Add(Content.Aircrafts[i].Id);
                        int next = sim.World.Index + 1;
                        if (next < Content.Worlds.Count) r.NewWorldId = Content.Worlds[next].Id;
                    }
                    break;
                }
                case GameMode.Survival:
                {
                    SurvivalRecord s = p.Survival[d];
                    if (st.Time > s.BestTime) { s.BestTime = st.Time; r.NewBestTime = true; }
                    if (st.Score > s.BestScore) { s.BestScore = st.Score; r.NewBestScore = true; }
                    if (st.SegmentsCleared > s.BestSegments) s.BestSegments = st.SegmentsCleared;
                    break;
                }
                case GameMode.BossRush:
                {
                    if (r.RushSetId == null) break;
                    RushRecord rr = p.RushSet(r.RushSetId);
                    if (st.SegmentsCleared > rr.Checkpoint) rr.Checkpoint = st.SegmentsCleared;
                    if (!r.Victory) break;
                    if (rr.Cleared) r.Crystals = Math.Min(r.Crystals, 1);       // crystals are for first clears; repeats pay a token
                    else r.FirstClear = true;
                    rr.Cleared = true;
                    rr.Checkpoint = 0;
                    if (st.DamageTaken == 0) rr.NoDamage = true;
                    if (d > rr.BestDifficulty) rr.BestDifficulty = d;
                    if (rr.BestTime <= 0f || st.Time < rr.BestTime) { rr.BestTime = st.Time; r.NewBestTime = true; }
                    break;
                }
            }

            Grant(p, r.CoinsCollected + r.CoinsClear + r.CoinsObjectives + r.CoinsFirstClear, r.Crystals);
            int coinsBefore = (int)Math.Min(int.MaxValue, p.Coins), crystalsBefore = p.Crystals;
            HashSet<string> pilotsBefore = new HashSet<string>(p.OwnedPilots);
            Achievements.Refresh(p, r.NewAchievements);
            r.CoinsAchievements = (int)Math.Min(int.MaxValue, p.Coins) - coinsBefore;
            r.CrystalsAchievements = p.Crystals - crystalsBefore;
            foreach (string id in p.OwnedPilots) if (!pilotsBefore.Contains(id)) r.NewPilots.Add(id);
        }

        public static void Grant(Profile p, int coins, int crystals)
        {
            if (coins > 0) { p.Coins += coins; p.TotalCoinsEarned += coins; }
            if (crystals > 0) p.Crystals += crystals;
        }

        private static int RankValue(string rank)
        {
            switch (rank) { case "S": return 4; case "A": return 3; case "B": return 2; case "C": return 1; default: return 0; }
        }
    }

    public static class Achievements
    {
        /// <summary>Current progress towards an achievement, in the same unit as <see cref="AchievementDef.Target"/>.</summary>
        public static int Progress(Profile p, AchievementDef a)
        {
            switch (a.Kind)
            {
                case AchievementKind.ClearWorld: return p.WorldCleared(a.TargetId) ? 1 : 0;
                case AchievementKind.ClearAllWorlds: return p.WorldsCleared;
                case AchievementKind.DefeatBoss: return p.Bosses.TryGetValue(a.TargetId ?? "", out BossRecord b) && b.Defeats > 0 ? 1 : 0;
                case AchievementKind.DefeatAllBosses: return p.BossesDefeated;
                case AchievementKind.NoDamageBoss: return p.BossesNoDamage;
                case AchievementKind.DiscoverSynergies: return p.Synergies.Count;
                case AchievementKind.RescueAnimals: return p.TotalRescues;
                case AchievementKind.GrazeTotal: return p.TotalGrazes;
                case AchievementKind.ZenActivations: return p.TotalZenActivations;
                case AchievementKind.SurvivalTime:
                {
                    float best = 0f;
                    for (int i = 0; i < p.Survival.Length; i++) best = MathX.Max(best, p.Survival[i].BestTime);
                    return (int)best;
                }
                case AchievementKind.BossRushClear:
                {
                    if (a.TargetId != null) return p.Rush.TryGetValue(a.TargetId, out RushRecord r) && r.Cleared ? 1 : 0;
                    int n = 0;
                    foreach (KeyValuePair<string, RushRecord> kv in p.Rush) if (kv.Value.Cleared) n++;
                    return n;
                }
                case AchievementKind.CoopClear:
                {
                    int n = 0;
                    foreach (KeyValuePair<string, WorldRecord> kv in p.Worlds) if (kv.Value.CoopCleared) n++;
                    return n;
                }
                case AchievementKind.UnlockAircraft: return p.OwnedAircraft.Count;
                case AchievementKind.EvolveWeapons: return p.Evolutions.Count;
                case AchievementKind.ComboReach: return p.BestCombo;
                case AchievementKind.ClearOnDifficulty:
                {
                    int d = a.TargetId == "Impossible" ? 3 : a.TargetId == "Hard" ? 2 : a.TargetId == "Medium" ? 1 : 0;
                    int n = 0;
                    foreach (KeyValuePair<string, WorldRecord> kv in p.Worlds) if (kv.Value.Cleared[d]) n++;
                    return n;
                }
                case AchievementKind.CollectCoins: return (int)Math.Min(int.MaxValue, p.TotalCoinsEarned);
                case AchievementKind.PlayAllAircraft: return p.AircraftFlown.Count;
                default: return 0;
            }
        }

        public static bool IsDone(Profile p, AchievementDef a) => p.Achievements.Contains(a.Id);

        /// <summary>
        /// Completes every achievement whose target is now met, pays its reward once, and grants pilots that are earned
        /// through achievements. Repeats until stable because one reward can complete another (coin totals).
        /// </summary>
        public static void Refresh(Profile p, List<string> newlyCompleted)
        {
            bool changed = true;
            int guard = 0;
            while (changed && guard++ < 8)
            {
                changed = false;
                for (int i = 0; i < Content.Achievements.Count; i++)
                {
                    AchievementDef a = Content.Achievements[i];
                    if (p.Achievements.Contains(a.Id) || Progress(p, a) < a.Target) continue;
                    p.Achievements.Add(a.Id);
                    Rewards.Grant(p, a.CoinReward, a.CrystalReward);
                    newlyCompleted?.Add(a.Id);
                    changed = true;
                }
            }
            for (int i = 0; i < Content.Pilots.Count; i++)
            {
                PilotDef pilot = Content.Pilots[i];
                if (pilot.UnlockAchievementId != null && p.Achievements.Contains(pilot.UnlockAchievementId)) p.OwnedPilots.Add(pilot.Id);
            }
        }
    }
}
