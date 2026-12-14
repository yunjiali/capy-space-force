using System.Collections.Generic;
using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// What the front-end has chosen so far: which player slot the aircraft / pilot screens are editing, and the
    /// mission that is being put together (mode, world, players, Boss Rush set, challenge modifiers). The
    /// difficulty screen turns this into a <see cref="MissionRequest"/>. Nothing here is saved; it only lives for
    /// the session so that "Continue" after a mission returns to the same flow.
    /// </summary>
    public static class MenuState
    {
        /// <summary>Player slot (0 or 1) the aircraft, pilot, equipment and weapon screens work on.</summary>
        public static int PickSlot;
        /// <summary>Screen those loadout screens return to ("hangar" or "coop").</summary>
        public static string PickReturn = "hangar";

        public static GameMode Mode = GameMode.Campaign;
        public static int Players = 1;
        /// <summary>Campaign world chosen on the world map.</summary>
        public static string WorldId;
        /// <summary>Survival environment.</summary>
        public static string SurvivalWorldId;
        public static readonly List<string> SurvivalModifiers = new List<string>(8);
        public static string RushSetId;
        public static bool RushShuffle;
        /// <summary>Continue the selected Boss Rush set from its furthest checkpoint.</summary>
        public static bool RushResume;
        public static readonly List<string> RushModifiers = new List<string>(8);
        /// <summary>Boss last looked at in the boss collection.</summary>
        public static string BossId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            PickSlot = 0; PickReturn = "hangar";
            Mode = GameMode.Campaign; Players = 1;
            WorldId = null; SurvivalWorldId = null; RushSetId = null; BossId = null;
            RushShuffle = false; RushResume = false;
            SurvivalModifiers.Clear(); RushModifiers.Clear();
        }

        public static bool Coop => Players > 1;

        /// <summary>Starts putting a mission together for one or two players.</summary>
        public static void Begin(GameMode mode, int players)
        {
            Mode = mode;
            Players = Mathf.Clamp(players, 1, InputHub.MaxPlayers);
        }

        /// <summary>The campaign world being briefed (falls back to the first world).</summary>
        public static WorldDef World => Content.World(WorldId) ?? Content.Worlds[0];

        /// <summary>The Survival environment: the chosen world when it is open, otherwise the first world.</summary>
        public static WorldDef SurvivalWorld(Profile p)
        {
            WorldDef w = Content.World(SurvivalWorldId);
            return w != null && p.WorldUnlocked(w) ? w : Content.Worlds[0];
        }

        /// <summary>The selected Boss Rush set when it is unlocked, otherwise the first unlocked set (null when none is).</summary>
        public static RushSetDef RushSet(Profile p)
        {
            RushSetDef chosen = RushSets.Get(RushSetId);
            if (RushSets.Unlocked(p, chosen)) return chosen;
            IReadOnlyList<RushSetDef> all = RushSets.All;
            for (int i = 0; i < all.Count; i++) if (RushSets.Unlocked(p, all[i])) return all[i];
            return null;
        }

        /// <summary>The checkpoint a set can be resumed from (0 = there is nothing to resume).</summary>
        public static int ResumeCheckpoint(Profile p, RushSetDef set)
        {
            if (set == null || set.BossIds == null) return 0;
            if (!p.Rush.TryGetValue(set.Id, out RushRecord r) || r.Checkpoint <= 0) return 0;
            return r.Checkpoint * BossRushDirector.CheckpointEvery < set.BossIds.Length ? r.Checkpoint : 0;
        }

        public static void SetModifier(List<string> list, string id, bool on)
        {
            list.Remove(id);
            if (on) list.Add(id);
        }

        /// <summary>The active modifiers of a list in content order, ignoring ids the content database no longer knows.</summary>
        public static string[] Ordered(List<string> list)
        {
            int n = 0;
            for (int i = 0; i < Content.Modifiers.Count; i++) if (list.Contains(Content.Modifiers[i].Id)) n++;
            string[] ids = new string[n];
            n = 0;
            for (int i = 0; i < Content.Modifiers.Count; i++) if (list.Contains(Content.Modifiers[i].Id)) ids[n++] = Content.Modifiers[i].Id;
            return ids;
        }

        /// <summary>The modifiers that apply to the mission being put together (none in the campaign).</summary>
        public static string[] ActiveModifiers()
        {
            if (Mode == GameMode.Survival) return Ordered(SurvivalModifiers);
            if (Mode == GameMode.BossRush) return Ordered(RushModifiers);
            return System.Array.Empty<string>();
        }

        /// <summary>Why the pending mission cannot start, or null when it can.</summary>
        public static string Blocked(Profile p)
        {
            switch (Mode)
            {
                case GameMode.BossRush:
                    return RushSet(p) == null ? "No Boss Rush set is open yet." : null;
                case GameMode.Survival:
                    return null;
                default:
                    return p.WorldUnlocked(World) ? null : World.Name + " is not open yet.";
            }
        }

        /// <summary>The request for the pending mission at the given difficulty.</summary>
        public static MissionRequest BuildRequest(Profile p, Difficulty difficulty)
        {
            switch (Mode)
            {
                case GameMode.Survival:
                    return MissionRequest.Survival(SurvivalWorld(p).Id, difficulty, Ordered(SurvivalModifiers), Players);
                case GameMode.BossRush:
                {
                    RushSetDef set = RushSet(p);
                    int start = RushResume ? ResumeCheckpoint(p, set) : 0;
                    return MissionRequest.BossRush(set != null ? set.Id : null, difficulty, Ordered(RushModifiers), RushShuffle, start, Players);
                }
                default:
                    return MissionRequest.Campaign(World.Id, difficulty, Players);
            }
        }
    }
}
