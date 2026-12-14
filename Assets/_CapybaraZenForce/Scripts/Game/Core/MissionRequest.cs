using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Game
{
    /// <summary>Everything needed to start a run; handed from the menus to the gameplay scene.</summary>
    public sealed class MissionRequest
    {
        public GameMode Mode = GameMode.Campaign;
        public string WorldId = "orange_island";
        public Difficulty Difficulty = Difficulty.Medium;
        public int Players = 1;
        public string RushSetId;                 // Boss Rush only
        public bool RushShuffle;
        public string[] Modifiers = System.Array.Empty<string>();
        public int StartSegment;                 // gauntlet resume
        public ulong Seed;                       // 0 = pick one from the clock

        public MissionRequest Clone() => (MissionRequest)MemberwiseClone();

        public static MissionRequest Campaign(string worldId, Difficulty difficulty, int players = 1) =>
            new MissionRequest { Mode = GameMode.Campaign, WorldId = worldId, Difficulty = difficulty, Players = players };

        public static MissionRequest Survival(string worldId, Difficulty difficulty, string[] modifiers, int players = 1) =>
            new MissionRequest { Mode = GameMode.Survival, WorldId = worldId, Difficulty = difficulty, Players = players, Modifiers = modifiers ?? System.Array.Empty<string>() };

        public static MissionRequest BossRush(string rushSetId, Difficulty difficulty, string[] modifiers, bool shuffle, int startSegment = 0, int players = 1) =>
            new MissionRequest { Mode = GameMode.BossRush, RushSetId = rushSetId, Difficulty = difficulty, Players = players, Modifiers = modifiers ?? System.Array.Empty<string>(), RushShuffle = shuffle, StartSegment = startSegment };
    }
}
