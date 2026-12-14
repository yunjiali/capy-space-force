using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    // =============================================================================================
    //  The player's permanent save data. Plain data + JSON mapping; no engine types, no I/O.
    //  Everything is offline and local: no accounts, no identifiers, nothing personal.
    // =============================================================================================

    public sealed class WorldRecord
    {
        public bool[] Cleared = new bool[4];        // per Difficulty
        public long[] BestScore = new long[4];
        public int[] BestStars = new int[4];
        public float[] BestTime = new float[4];
        public bool Fragment;                       // Zen Orange fragment recovered
        public int ObjectivesMask;                  // bit per objective ever completed
        public bool CoopCleared;
        public int Plays;
        public string BestRank = "";

        public bool AnyClear => Cleared[0] || Cleared[1] || Cleared[2] || Cleared[3];
        public int TopStars => Math.Max(Math.Max(BestStars[0], BestStars[1]), Math.Max(BestStars[2], BestStars[3]));
    }

    public sealed class BossRecord
    {
        public bool Seen;
        public int Defeats;
        public float BestTime;          // seconds, 0 = none
        public bool NoDamage;           // ever beaten without losing a heart
        public int BestDifficulty = -1; // highest Difficulty it was beaten on
    }

    public sealed class SurvivalRecord
    {
        public float BestTime;
        public long BestScore;
        public int BestSegments;
    }

    public sealed class RushRecord
    {
        public bool Cleared;
        public float BestTime;
        public bool NoDamage;
        public int BestDifficulty = -1;
        public int Checkpoint;          // gauntlet: furthest checkpoint reached (resume point)
    }

    /// <summary>Assistance options kept per player so that a parent and a child can play together comfortably.</summary>
    public sealed class PlayerOptions
    {
        public bool AutoFire = true;
        public bool AutoZen;
        public bool AutoSpecial;
        public bool AimAssist;
        public bool BeginnerProtection;
        public float TouchSensitivity = 1f;
        public float StickSensitivity = 1f;
        public float FingerOffset = 0.9f;       // world units the aircraft sits above the finger (touch)
    }

    public sealed class GameSettings
    {
        public float MasterVolume = 1f, MusicVolume = 0.8f, SfxVolume = 1f, UiVolume = 0.9f;
        public int Quality = -1;                // -1 automatic, 0 low, 1 medium, 2 high
        public int TargetFrameRate = 60;        // 60 or 30
        public bool ReducedShake, ReducedFlash, ReducedParticles;
        public bool HighContrastBullets;
        public int ColourBlindMode;             // 0 off, 1 strong outlines + shape coding, 2 as 1 with an alternative hostile palette
        public bool LargeText;
        public bool Vibration = true;
        public bool TutorialHints = true;
        public bool DetailedStats;              // upgrade cards show exact numbers
        public bool LeftHandedTouch;            // mirrors the Special / Zen buttons
        public int LastDifficulty = 1;
        public bool Fullscreen = true;
        public string BindingOverrides = "";    // Input System rebinding JSON (opaque to the simulation)
        public readonly PlayerOptions[] Players = { new PlayerOptions(), new PlayerOptions() };
    }

    public sealed class Profile
    {
        public const string StarterAircraft = "orange_fighter";
        public const string StarterPilot = "classic_orange";
        public const string SecondPilot = "bamboo_scout";
        public const string StarterBeamSkin = "beam_classic";

        public long Coins;
        public int Crystals;
        public long TotalCoinsEarned;

        public readonly HashSet<string> OwnedAircraft = new HashSet<string> { StarterAircraft };
        public readonly HashSet<string> OwnedPilots = new HashSet<string> { StarterPilot, SecondPilot };    // two from the start, so co-op partners look different
        public readonly HashSet<string> OwnedSkins = new HashSet<string>();
        public readonly HashSet<string> OwnedBeamSkins = new HashSet<string> { StarterBeamSkin };

        public readonly string[] SelectedAircraft = { StarterAircraft, StarterAircraft };   // per player slot
        public readonly string[] SelectedPilot = { StarterPilot, SecondPilot };
        public string SelectedBeamSkin = StarterBeamSkin;
        public readonly Dictionary<string, string> SelectedSkin = new Dictionary<string, string>();      // aircraft → skin
        public readonly Dictionary<string, string> SelectedPrimary = new Dictionary<string, string>();   // aircraft → primary family
        public readonly Dictionary<string, int[]> Components = new Dictionary<string, int[]>();          // aircraft → 5 levels

        public readonly Dictionary<string, WorldRecord> Worlds = new Dictionary<string, WorldRecord>();
        public readonly Dictionary<string, BossRecord> Bosses = new Dictionary<string, BossRecord>();
        public readonly Dictionary<string, RushRecord> Rush = new Dictionary<string, RushRecord>();
        public readonly SurvivalRecord[] Survival = { new SurvivalRecord(), new SurvivalRecord(), new SurvivalRecord(), new SurvivalRecord() };

        public readonly HashSet<string> Synergies = new HashSet<string>();          // discovered synergy upgrade ids
        public readonly HashSet<string> Evolutions = new HashSet<string>();         // primary families evolved at least once
        public readonly HashSet<string> AircraftFlown = new HashSet<string>();      // finished a mission with
        public readonly HashSet<string> Achievements = new HashSet<string>();       // completed (rewards already paid)
        public readonly HashSet<string> Seen = new HashSet<string>();               // tutorial / story flags

        public int TotalRescues, TotalGrazes, TotalZenActivations, TotalKills, TotalRuns, BestCombo;
        public double PlaySeconds;

        public readonly GameSettings Settings = new GameSettings();

        // ---- convenience ------------------------------------------------------------------------

        public WorldRecord World(string id)
        {
            if (!Worlds.TryGetValue(id, out WorldRecord r)) { r = new WorldRecord(); Worlds[id] = r; }
            return r;
        }

        public BossRecord Boss(string id)
        {
            if (!Bosses.TryGetValue(id, out BossRecord r)) { r = new BossRecord(); Bosses[id] = r; }
            return r;
        }

        public RushRecord RushSet(string id)
        {
            if (!Rush.TryGetValue(id, out RushRecord r)) { r = new RushRecord(); Rush[id] = r; }
            return r;
        }

        public int[] ComponentLevels(string aircraftId)
        {
            if (!Components.TryGetValue(aircraftId, out int[] c)) { c = new int[5]; Components[aircraftId] = c; }
            return c;
        }

        public bool WorldCleared(string id) => Worlds.TryGetValue(id, out WorldRecord r) && r.AnyClear;

        public int WorldsCleared
        {
            get { int n = 0; foreach (KeyValuePair<string, WorldRecord> kv in Worlds) if (kv.Value.AnyClear) n++; return n; }
        }

        public int Fragments
        {
            get { int n = 0; foreach (KeyValuePair<string, WorldRecord> kv in Worlds) if (kv.Value.Fragment) n++; return n; }
        }

        public int BossesDefeated
        {
            get { int n = 0; foreach (KeyValuePair<string, BossRecord> kv in Bosses) if (kv.Value.Defeats > 0) n++; return n; }
        }

        public int BossesNoDamage
        {
            get { int n = 0; foreach (KeyValuePair<string, BossRecord> kv in Bosses) if (kv.Value.NoDamage) n++; return n; }
        }

        /// <summary>A world is open when it is the first one or the previous world has been cleared.</summary>
        public bool WorldUnlocked(WorldDef w)
        {
            if (w == null) return false;
            if (w.Index == 0) return true;
            return WorldCleared(Content.Worlds[w.Index - 1].Id);
        }

        /// <summary>Unlock ids understood by <see cref="UpgradeDef.UnlockCondition"/>.</summary>
        public HashSet<string> BuildUnlocks()
        {
            HashSet<string> set = new HashSet<string>();
            foreach (KeyValuePair<string, WorldRecord> kv in Worlds) if (kv.Value.AnyClear) set.Add("world:" + kv.Key);
            foreach (KeyValuePair<string, BossRecord> kv in Bosses) if (kv.Value.Defeats > 0) set.Add("boss:" + kv.Key);
            foreach (string a in Achievements) set.Add("ach:" + a);
            foreach (string a in OwnedAircraft) set.Add("aircraft:" + a);
            return set;
        }

        // ---- JSON --------------------------------------------------------------------------------

        public Dictionary<string, object> ToJson()
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            d["coins"] = (double)Coins; d["crystals"] = (double)Crystals; d["totalCoins"] = (double)TotalCoinsEarned;
            d["aircraft"] = Sorted(OwnedAircraft); d["pilots"] = Sorted(OwnedPilots); d["skins"] = Sorted(OwnedSkins); d["beamSkins"] = Sorted(OwnedBeamSkins);
            d["selAircraft"] = new List<object> { SelectedAircraft[0], SelectedAircraft[1] };
            d["selPilot"] = new List<object> { SelectedPilot[0], SelectedPilot[1] };
            d["selBeamSkin"] = SelectedBeamSkin;
            d["selSkin"] = StringMap(SelectedSkin); d["selPrimary"] = StringMap(SelectedPrimary);

            Dictionary<string, object> comps = new Dictionary<string, object>();
            foreach (string k in SortedKeys(Components)) comps[k] = IntList(Components[k]);
            d["components"] = comps;

            Dictionary<string, object> worlds = new Dictionary<string, object>();
            foreach (string k in SortedKeys(Worlds))
            {
                WorldRecord r = Worlds[k];
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["cleared"] = BoolList(r.Cleared); o["score"] = LongList(r.BestScore); o["stars"] = IntList(r.BestStars); o["time"] = FloatList(r.BestTime);
                o["fragment"] = r.Fragment; o["objectives"] = (double)r.ObjectivesMask; o["coop"] = r.CoopCleared; o["plays"] = (double)r.Plays; o["rank"] = r.BestRank ?? "";
                worlds[k] = o;
            }
            d["worlds"] = worlds;

            Dictionary<string, object> bosses = new Dictionary<string, object>();
            foreach (string k in SortedKeys(Bosses))
            {
                BossRecord r = Bosses[k];
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["seen"] = r.Seen; o["defeats"] = (double)r.Defeats; o["time"] = (double)r.BestTime; o["noDamage"] = r.NoDamage; o["difficulty"] = (double)r.BestDifficulty;
                bosses[k] = o;
            }
            d["bosses"] = bosses;

            Dictionary<string, object> rush = new Dictionary<string, object>();
            foreach (string k in SortedKeys(Rush))
            {
                RushRecord r = Rush[k];
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["cleared"] = r.Cleared; o["time"] = (double)r.BestTime; o["noDamage"] = r.NoDamage; o["difficulty"] = (double)r.BestDifficulty; o["checkpoint"] = (double)r.Checkpoint;
                rush[k] = o;
            }
            d["rush"] = rush;

            List<object> surv = new List<object>();
            for (int i = 0; i < Survival.Length; i++)
            {
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["time"] = (double)Survival[i].BestTime; o["score"] = (double)Survival[i].BestScore; o["segments"] = (double)Survival[i].BestSegments;
                surv.Add(o);
            }
            d["survival"] = surv;

            d["synergies"] = Sorted(Synergies); d["evolutions"] = Sorted(Evolutions); d["flown"] = Sorted(AircraftFlown);
            d["achievements"] = Sorted(Achievements); d["seen"] = Sorted(Seen);
            d["rescues"] = (double)TotalRescues; d["grazes"] = (double)TotalGrazes; d["zen"] = (double)TotalZenActivations; d["kills"] = (double)TotalKills;
            d["runs"] = (double)TotalRuns; d["combo"] = (double)BestCombo; d["playSeconds"] = PlaySeconds;

            GameSettings s = Settings;
            Dictionary<string, object> set = new Dictionary<string, object>();
            set["master"] = (double)s.MasterVolume; set["music"] = (double)s.MusicVolume; set["sfx"] = (double)s.SfxVolume; set["ui"] = (double)s.UiVolume;
            set["quality"] = (double)s.Quality; set["fps"] = (double)s.TargetFrameRate;
            set["reducedShake"] = s.ReducedShake; set["reducedFlash"] = s.ReducedFlash; set["reducedParticles"] = s.ReducedParticles;
            set["highContrast"] = s.HighContrastBullets; set["colourBlind"] = (double)s.ColourBlindMode; set["largeText"] = s.LargeText;
            set["vibration"] = s.Vibration; set["hints"] = s.TutorialHints; set["detailedStats"] = s.DetailedStats; set["leftHanded"] = s.LeftHandedTouch;
            set["difficulty"] = (double)s.LastDifficulty; set["fullscreen"] = s.Fullscreen; set["bindings"] = s.BindingOverrides ?? "";
            List<object> players = new List<object>();
            for (int i = 0; i < s.Players.Length; i++)
            {
                PlayerOptions p = s.Players[i];
                Dictionary<string, object> o = new Dictionary<string, object>();
                o["autoFire"] = p.AutoFire; o["autoZen"] = p.AutoZen; o["autoSpecial"] = p.AutoSpecial; o["aimAssist"] = p.AimAssist; o["protection"] = p.BeginnerProtection;
                o["touch"] = (double)p.TouchSensitivity; o["stick"] = (double)p.StickSensitivity; o["fingerOffset"] = (double)p.FingerOffset;
                players.Add(o);
            }
            set["players"] = players;
            d["settings"] = set;
            return d;
        }

        /// <summary>
        /// Rebuilds a profile from (already migrated) JSON. Unknown ids are dropped and every value is clamped, so a
        /// hand-edited or partially damaged file can never put the game into an invalid state.
        /// </summary>
        public static Profile FromJson(Dictionary<string, object> d)
        {
            Profile p = new Profile();
            if (d == null) return p;
            p.Coins = Math.Max(0L, MiniJson.GetLong(d, "coins")); p.Crystals = Math.Max(0, MiniJson.GetInt(d, "crystals"));
            p.TotalCoinsEarned = Math.Max(p.Coins, MiniJson.GetLong(d, "totalCoins"));

            foreach (string id in MiniJson.GetStringList(d, "aircraft")) if (Content.Aircraft(id) != null) p.OwnedAircraft.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "pilots")) if (Content.Pilot(id) != null) p.OwnedPilots.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "skins")) if (Content.Skin(id) != null) p.OwnedSkins.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "beamSkins")) if (Content.BeamSkin(id) != null) p.OwnedBeamSkins.Add(id);

            List<string> selA = MiniJson.GetStringList(d, "selAircraft"), selP = MiniJson.GetStringList(d, "selPilot");
            for (int i = 0; i < 2; i++)
            {
                if (i < selA.Count && p.OwnedAircraft.Contains(selA[i])) p.SelectedAircraft[i] = selA[i];
                if (i < selP.Count && p.OwnedPilots.Contains(selP[i])) p.SelectedPilot[i] = selP[i];
                else if (!p.OwnedPilots.Contains(p.SelectedPilot[i])) p.SelectedPilot[i] = StarterPilot;
            }
            string beam = MiniJson.GetString(d, "selBeamSkin", StarterBeamSkin);
            p.SelectedBeamSkin = p.OwnedBeamSkins.Contains(beam) ? beam : StarterBeamSkin;

            Dictionary<string, object> m = MiniJson.GetObj(d, "selSkin");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
                if (kv.Value is string skin && p.OwnedSkins.Contains(skin) && Content.Skin(skin).AircraftId == kv.Key) p.SelectedSkin[kv.Key] = skin;
            m = MiniJson.GetObj(d, "selPrimary");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
                if (kv.Value is string w && Hangar.CanMount(Content.Aircraft(kv.Key), w)) p.SelectedPrimary[kv.Key] = w;

            m = MiniJson.GetObj(d, "components");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
            {
                if (Content.Aircraft(kv.Key) == null) continue;
                int[] levels = p.ComponentLevels(kv.Key);
                List<object> arr = MiniJson.Arr(kv.Value);
                for (int i = 0; arr != null && i < arr.Count && i < levels.Length; i++)
                    levels[i] = MathX.Clamp(ToInt(arr[i]), 0, Content.Component((ComponentKind)i).MaxLevel);
            }

            m = MiniJson.GetObj(d, "worlds");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
            {
                Dictionary<string, object> o = MiniJson.Obj(kv.Value);
                if (o == null || Content.World(kv.Key) == null) continue;
                WorldRecord r = p.World(kv.Key);
                List<object> cleared = MiniJson.GetArr(o, "cleared"), score = MiniJson.GetArr(o, "score"), stars = MiniJson.GetArr(o, "stars"), time = MiniJson.GetArr(o, "time");
                for (int i = 0; i < 4; i++)
                {
                    if (cleared != null && i < cleared.Count && cleared[i] is bool b) r.Cleared[i] = b;
                    if (score != null && i < score.Count) r.BestScore[i] = Math.Max(0L, (long)ToDouble(score[i]));
                    if (stars != null && i < stars.Count) r.BestStars[i] = MathX.Clamp(ToInt(stars[i]), 0, 3);
                    if (time != null && i < time.Count) r.BestTime[i] = MathX.Max(0f, (float)ToDouble(time[i]));
                }
                r.Fragment = MiniJson.GetBool(o, "fragment"); r.ObjectivesMask = MiniJson.GetInt(o, "objectives") & 7; r.CoopCleared = MiniJson.GetBool(o, "coop");
                r.Plays = Math.Max(0, MiniJson.GetInt(o, "plays")); r.BestRank = MiniJson.GetString(o, "rank");
            }

            m = MiniJson.GetObj(d, "bosses");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
            {
                Dictionary<string, object> o = MiniJson.Obj(kv.Value);
                if (o == null || Content.Boss(kv.Key) == null) continue;
                BossRecord r = p.Boss(kv.Key);
                r.Seen = MiniJson.GetBool(o, "seen"); r.Defeats = Math.Max(0, MiniJson.GetInt(o, "defeats")); r.BestTime = MathX.Max(0f, MiniJson.GetFloat(o, "time"));
                r.NoDamage = MiniJson.GetBool(o, "noDamage"); r.BestDifficulty = MathX.Clamp(MiniJson.GetInt(o, "difficulty", -1), -1, 3);
            }

            m = MiniJson.GetObj(d, "rush");
            if (m != null) foreach (KeyValuePair<string, object> kv in m)
            {
                Dictionary<string, object> o = MiniJson.Obj(kv.Value);
                if (o == null) continue;
                RushRecord r = p.RushSet(kv.Key);
                r.Cleared = MiniJson.GetBool(o, "cleared"); r.BestTime = MathX.Max(0f, MiniJson.GetFloat(o, "time")); r.NoDamage = MiniJson.GetBool(o, "noDamage");
                r.BestDifficulty = MathX.Clamp(MiniJson.GetInt(o, "difficulty", -1), -1, 3); r.Checkpoint = MathX.Clamp(MiniJson.GetInt(o, "checkpoint"), 0, 16);
            }

            List<object> surv = MiniJson.GetArr(d, "survival");
            for (int i = 0; surv != null && i < surv.Count && i < 4; i++)
            {
                Dictionary<string, object> o = MiniJson.Obj(surv[i]);
                if (o == null) continue;
                p.Survival[i].BestTime = MathX.Max(0f, MiniJson.GetFloat(o, "time")); p.Survival[i].BestScore = Math.Max(0L, MiniJson.GetLong(o, "score"));
                p.Survival[i].BestSegments = Math.Max(0, MiniJson.GetInt(o, "segments"));
            }

            foreach (string id in MiniJson.GetStringList(d, "synergies"))
            {
                UpgradeDef u = Content.Upgrade(id);
                if (u != null && u.Category == UpgradeCategory.Synergy) p.Synergies.Add(id);
            }
            foreach (string id in MiniJson.GetStringList(d, "evolutions")) if (Content.Weapon(id) != null) p.Evolutions.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "flown")) if (Content.Aircraft(id) != null) p.AircraftFlown.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "achievements")) if (Content.Achievement(id) != null) p.Achievements.Add(id);
            foreach (string id in MiniJson.GetStringList(d, "seen")) p.Seen.Add(id);
            p.TotalRescues = Math.Max(0, MiniJson.GetInt(d, "rescues")); p.TotalGrazes = Math.Max(0, MiniJson.GetInt(d, "grazes"));
            p.TotalZenActivations = Math.Max(0, MiniJson.GetInt(d, "zen")); p.TotalKills = Math.Max(0, MiniJson.GetInt(d, "kills"));
            p.TotalRuns = Math.Max(0, MiniJson.GetInt(d, "runs")); p.BestCombo = Math.Max(0, MiniJson.GetInt(d, "combo"));
            p.PlaySeconds = Math.Max(0.0, MiniJson.GetNumber(d, "playSeconds"));

            Dictionary<string, object> set = MiniJson.GetObj(d, "settings");
            if (set != null)
            {
                GameSettings s = p.Settings;
                s.MasterVolume = MathX.Clamp01(MiniJson.GetFloat(set, "master", 1f)); s.MusicVolume = MathX.Clamp01(MiniJson.GetFloat(set, "music", 0.8f));
                s.SfxVolume = MathX.Clamp01(MiniJson.GetFloat(set, "sfx", 1f)); s.UiVolume = MathX.Clamp01(MiniJson.GetFloat(set, "ui", 0.9f));
                s.Quality = MathX.Clamp(MiniJson.GetInt(set, "quality", -1), -1, 2);
                s.TargetFrameRate = MiniJson.GetInt(set, "fps", 60) <= 30 ? 30 : 60;
                s.ReducedShake = MiniJson.GetBool(set, "reducedShake"); s.ReducedFlash = MiniJson.GetBool(set, "reducedFlash"); s.ReducedParticles = MiniJson.GetBool(set, "reducedParticles");
                s.HighContrastBullets = MiniJson.GetBool(set, "highContrast"); s.ColourBlindMode = MathX.Clamp(MiniJson.GetInt(set, "colourBlind"), 0, 2);
                s.LargeText = MiniJson.GetBool(set, "largeText"); s.Vibration = MiniJson.GetBool(set, "vibration", true); s.TutorialHints = MiniJson.GetBool(set, "hints", true);
                s.DetailedStats = MiniJson.GetBool(set, "detailedStats"); s.LeftHandedTouch = MiniJson.GetBool(set, "leftHanded");
                s.LastDifficulty = MathX.Clamp(MiniJson.GetInt(set, "difficulty", 1), 0, 3); s.Fullscreen = MiniJson.GetBool(set, "fullscreen", true);
                s.BindingOverrides = MiniJson.GetString(set, "bindings");
                List<object> players = MiniJson.GetArr(set, "players");
                for (int i = 0; players != null && i < players.Count && i < s.Players.Length; i++)
                {
                    Dictionary<string, object> o = MiniJson.Obj(players[i]);
                    if (o == null) continue;
                    PlayerOptions po = s.Players[i];
                    po.AutoFire = MiniJson.GetBool(o, "autoFire", true); po.AutoZen = MiniJson.GetBool(o, "autoZen"); po.AutoSpecial = MiniJson.GetBool(o, "autoSpecial");
                    po.AimAssist = MiniJson.GetBool(o, "aimAssist"); po.BeginnerProtection = MiniJson.GetBool(o, "protection");
                    po.TouchSensitivity = MathX.Clamp(MiniJson.GetFloat(o, "touch", 1f), 0.4f, 2.5f); po.StickSensitivity = MathX.Clamp(MiniJson.GetFloat(o, "stick", 1f), 0.4f, 2.5f);
                    po.FingerOffset = MathX.Clamp(MiniJson.GetFloat(o, "fingerOffset", 0.9f), 0f, 2.5f);
                }
            }
            return p;
        }

        private static int ToInt(object o) => (int)Math.Round(ToDouble(o));
        private static double ToDouble(object o) => o is double d ? d : o is int i ? i : o is long l ? l : o is float f ? f : 0.0;

        private static List<object> Sorted(HashSet<string> set)
        {
            List<string> l = new List<string>(set);
            l.Sort(string.CompareOrdinal);
            List<object> r = new List<object>(l.Count);
            for (int i = 0; i < l.Count; i++) r.Add(l[i]);
            return r;
        }

        private static List<string> SortedKeys<T>(Dictionary<string, T> map)
        {
            List<string> l = new List<string>(map.Keys);
            l.Sort(string.CompareOrdinal);
            return l;
        }

        private static Dictionary<string, object> StringMap(Dictionary<string, string> map)
        {
            Dictionary<string, object> r = new Dictionary<string, object>();
            foreach (string k in SortedKeys(map)) r[k] = map[k];
            return r;
        }

        private static List<object> IntList(int[] a) { List<object> r = new List<object>(a.Length); for (int i = 0; i < a.Length; i++) r.Add((double)a[i]); return r; }
        private static List<object> LongList(long[] a) { List<object> r = new List<object>(a.Length); for (int i = 0; i < a.Length; i++) r.Add((double)a[i]); return r; }
        private static List<object> FloatList(float[] a) { List<object> r = new List<object>(a.Length); for (int i = 0; i < a.Length; i++) r.Add((double)a[i]); return r; }
        private static List<object> BoolList(bool[] a) { List<object> r = new List<object>(a.Length); for (int i = 0; i < a.Length; i++) r.Add(a[i]); return r; }
    }
}
