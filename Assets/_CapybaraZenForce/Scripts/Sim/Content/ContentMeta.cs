using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  Cosmetics — two alternative paint schemes per aircraft and four beam finishes.
        //  Purely visual: nothing here touches a gameplay number.
        // =========================================================================================
        private static void BuildCosmetics()
        {
            Skin("orange_fighter", "Sunrise Squadron", 0xFF7A1A, 0xFFF3D6, 0xFFD166, 300, 0);
            Skin("orange_fighter", "Midnight Marmalade", 0x2B2D6E, 0xFF9A1F, 0x9AD8FF, 0, 12);
            Skin("bamboo_storm", "Morning Dew", 0x9BD770, 0xF4FFE0, 0xD5FF8A, 300, 0);
            Skin("bamboo_storm", "Panda Patrol", 0xF5F5F5, 0x2E2E2E, 0xB7FF9C, 0, 12);
            Skin("coconut_bomber", "Beach Party", 0xFFCF5C, 0x2EC4B6, 0xFFF1A8, 300, 0);
            Skin("coconut_bomber", "Ironwood", 0x5D4037, 0xC0A080, 0xFFB74D, 0, 12);
            Skin("bubble_guardian", "Coral Reef", 0xFF8A80, 0x80DEEA, 0xFFE0F0, 300, 0);
            Skin("bubble_guardian", "Pearl Diver", 0xF3F0FF, 0x7986CB, 0xC5F6FF, 0, 12);
            Skin("thunder_cappy", "Storm Chaser", 0x37474F, 0xFFEB3B, 0x82E9FF, 300, 0);
            Skin("thunder_cappy", "Neon Circuit", 0x1A1A2E, 0x00E5FF, 0xFF4DD2, 0, 12);
            Skin("rainbow_phantom", "Pastel Parade", 0xFFC8DD, 0xBDE0FE, 0xFFF1B8, 300, 0);
            Skin("rainbow_phantom", "Prism Noir", 0x22223B, 0xF2E9E4, 0xB5FFFC, 0, 12);
            Skin("frost_glider", "Aurora Borealis", 0x7AE7C7, 0x5E60CE, 0xD0FFF4, 300, 0);
            Skin("frost_glider", "Snow Day", 0xFFFFFF, 0x90CAF9, 0xE3F6FF, 0, 12);
            Skin("phoenix_rider", "Ember Crown", 0xB71C1C, 0xFFC107, 0xFF8A50, 300, 0);
            Skin("phoenix_rider", "Blue Flame", 0x1565C0, 0xE3F2FD, 0x64D8FF, 0, 12);
            Skin("nebula_voyager", "Stardust", 0x4A148C, 0xF8BBD0, 0xE1BEE7, 300, 0);
            Skin("nebula_voyager", "Deep Field", 0x0D1B2A, 0x7B2CBF, 0xC77DFF, 0, 12);
            Skin("forest_spirit", "Autumn Grove", 0xD9812E, 0x6B4226, 0xFFD27F, 300, 0);
            Skin("forest_spirit", "Cherry Blossom", 0xFFB7C5, 0x7FB069, 0xFFE4EC, 0, 12);
            Skin("dream_weaver", "Lullaby", 0xB8C0FF, 0xFFD6FF, 0xFFF4C2, 300, 0);
            Skin("dream_weaver", "Storybook", 0x8E5572, 0xF2E8CF, 0xFFE8A3, 0, 12);
            Skin("solar_emperor", "Royal Dawn", 0xFFD700, 0x8E0038, 0xFFF4B0, 300, 0);
            Skin("solar_emperor", "Eclipse", 0x1B1B1B, 0xFFB300, 0xFFE082, 0, 12);

            BeamSkin("beam_classic", "Classic", "The standard finish for every beam family.", 0, 0f);
            BeamSkin("beam_sakura", "Sakura", "A soft pink tint with drifting blossom sparks.", 10, 0.08f);
            BeamSkin("beam_aurora", "Aurora", "Cool northern-lights hues that shimmer along the beam.", 15, -0.12f);
            BeamSkin("beam_midnight_gold", "Midnight Gold", "Deep indigo edges around a burnished gold core.", 25, 0.5f);
        }

        private static void Skin(string aircraftId, string name, uint primary, uint secondary, uint glow, int coins, int crystals)
        {
            if (Aircraft(aircraftId) == null) throw new InvalidOperationException("Skin for unknown aircraft " + aircraftId);
            string id = "skin_" + aircraftId + "_" + name.ToLowerInvariant().Replace(' ', '_');
            Add(new SkinDef { Id = id, Name = name, AircraftId = aircraftId, ColourPrimary = primary, ColourSecondary = secondary, ColourGlow = glow, CostCoins = coins, CostCrystals = crystals });
        }

        private static void BeamSkin(string id, string name, string description, int crystals, float hueShift)
        {
            for (int i = 0; i < _beamSkins.Count; i++)
                if (_beamSkins[i].Id == id) throw new InvalidOperationException("Duplicate beam skin id: " + id);
            _beamSkins.Add(new BeamSkinDef { Id = id, Name = name, Description = description, CostCrystals = crystals, HueShift = hueShift });
        }

        public static BeamSkinDef BeamSkin(string id)
        {
            for (int i = 0; i < _beamSkins.Count; i++) if (_beamSkins[i].Id == id) return _beamSkins[i];
            return null;
        }

        // =========================================================================================
        //  Achievements — every reward is Orange Coins or Zen Crystals; nothing is purchasable.
        // =========================================================================================
        private static void BuildAchievements()
        {
            Ach("ach_first_flight", "First Flight", "Clear Orange Island.", AchievementKind.ClearWorld, "orange_island", 1, 100, 0);
            Ach("ach_jungle_jaunt", "Jungle Jaunt", "Clear the Emerald Amazon.", AchievementKind.ClearWorld, "emerald_amazon", 1, 120, 0);
            Ach("ach_sweet_tooth", "Sweet Tooth", "Clear the Candy Cosmos.", AchievementKind.ClearWorld, "candy_cosmos", 1, 140, 0);
            Ach("ach_deep_breath", "Deep Breath", "Clear the Ocean of Dreams.", AchievementKind.ClearWorld, "ocean_of_dreams", 1, 160, 0);
            Ach("ach_cool_customer", "Cool Customer", "Clear the Frost Kingdom.", AchievementKind.ClearWorld, "frost_kingdom", 1, 180, 0);
            Ach("ach_hot_stuff", "Hot Stuff", "Clear the Volcano Realm.", AchievementKind.ClearWorld, "volcano_realm", 1, 200, 0);
            Ach("ach_head_in_clouds", "Head in the Clouds", "Clear the Sky Temple.", AchievementKind.ClearWorld, "sky_temple", 1, 220, 0);
            Ach("ach_bright_lights", "Bright Lights", "Clear Cyber City.", AchievementKind.ClearWorld, "cyber_city", 1, 240, 0);
            Ach("ach_rock_hopper", "Rock Hopper", "Clear the Asteroid Frontier.", AchievementKind.ClearWorld, "asteroid_frontier", 1, 260, 0);
            Ach("ach_heavy_matters", "Heavy Matters", "Clear the Gravity Galaxy.", AchievementKind.ClearWorld, "gravity_galaxy", 1, 280, 0);
            Ach("ach_sweet_dreams", "Sweet Dreams", "Clear Dream Wonderland.", AchievementKind.ClearWorld, "dream_wonderland", 1, 300, 0);
            Ach("ach_restore_harmony", "Harmony Restored", "Clear the Nightmare Citadel and restore the Great Zen Orange.", AchievementKind.ClearWorld, "nightmare_citadel", 1, 500, 10);
            Ach("ach_world_tour", "World Tour", "Clear all twelve worlds.", AchievementKind.ClearAllWorlds, null, 12, 600, 10);

            Ach("ach_crab_cracker", "Crab Cracker", "Defeat the Coconut Crusher.", AchievementKind.DefeatBoss, "coconut_crusher", 1, 60, 0);
            Ach("ach_juiced", "Freshly Squeezed", "Defeat the Orange Devourer.", AchievementKind.DefeatBoss, "orange_devourer", 1, 100, 0);
            Ach("ach_boss_dozen", "A Dozen Down", "Defeat 12 different bosses.", AchievementKind.DefeatAllBosses, null, 12, 300, 5);
            Ach("ach_boss_all", "Calm Before Every Storm", "Defeat all 24 bosses.", AchievementKind.DefeatAllBosses, null, 24, 800, 15);
            Ach("ach_untouchable", "Untouchable", "Defeat any boss without losing a heart.", AchievementKind.NoDamageBoss, null, 1, 150, 5);
            Ach("ach_untouchable_6", "Serene Under Fire", "Defeat 6 different bosses without losing a heart.", AchievementKind.NoDamageBoss, null, 6, 400, 12);

            Ach("ach_synergy_1", "Happy Accident", "Discover your first elemental synergy.", AchievementKind.DiscoverSynergies, null, 1, 80, 0);
            Ach("ach_synergy_6", "Mad Scientist", "Discover 6 different synergies.", AchievementKind.DiscoverSynergies, null, 6, 250, 5);
            Ach("ach_synergy_12", "Master of Elements", "Discover all 12 synergies.", AchievementKind.DiscoverSynergies, null, 12, 600, 15);
            Ach("ach_evolve_1", "Glow Up", "Evolve a primary weapon.", AchievementKind.EvolveWeapons, null, 1, 100, 0);
            Ach("ach_evolve_12", "Armoury Complete", "Evolve all 12 primary weapon families.", AchievementKind.EvolveWeapons, null, 12, 700, 15);

            Ach("ach_rescue_10", "Good Neighbour", "Rescue 10 stranded animals.", AchievementKind.RescueAnimals, null, 10, 120, 0);
            Ach("ach_rescue_100", "Friend to All", "Rescue 100 stranded animals.", AchievementKind.RescueAnimals, null, 100, 500, 8);
            Ach("ach_graze_500", "Close Shave", "Graze 500 bullets in total.", AchievementKind.GrazeTotal, null, 500, 150, 0);
            Ach("ach_graze_5000", "Whisker's Breadth", "Graze 5,000 bullets in total.", AchievementKind.GrazeTotal, null, 5000, 500, 10);
            Ach("ach_zen_10", "Inner Peace", "Enter Zen Mode 10 times.", AchievementKind.ZenActivations, null, 10, 120, 0);
            Ach("ach_zen_100", "Zen Master", "Enter Zen Mode 100 times.", AchievementKind.ZenActivations, null, 100, 500, 8);
            Ach("ach_combo_100", "On a Roll", "Reach a 100 combo.", AchievementKind.ComboReach, null, 100, 150, 0);
            Ach("ach_combo_500", "Unstoppable Calm", "Reach a 500 combo.", AchievementKind.ComboReach, null, 500, 400, 8);

            Ach("ach_survive_10", "Still Standing", "Last 10 minutes in Survival.", AchievementKind.SurvivalTime, null, 600, 200, 3);
            Ach("ach_survive_30", "Marathon Capybara", "Last 30 minutes in Survival.", AchievementKind.SurvivalTime, null, 1800, 600, 12);
            Ach("ach_rush_1", "Rush Hour", "Clear a Boss Rush set.", AchievementKind.BossRushClear, null, 1, 200, 5);
            Ach("ach_rush_gauntlet", "The Long Calm", "Clear the 24-boss gauntlet.", AchievementKind.BossRushClear, "rush_gauntlet", 1, 800, 25);
            Ach("ach_coop_1", "Better Together", "Clear a world in Co-op.", AchievementKind.CoopClear, null, 1, 150, 3);
            Ach("ach_coop_12", "Wingmates", "Clear all twelve worlds in Co-op.", AchievementKind.CoopClear, null, 12, 600, 12);

            Ach("ach_hangar_6", "Growing Fleet", "Unlock 6 aircraft.", AchievementKind.UnlockAircraft, null, 6, 200, 3);
            Ach("ach_hangar_12", "Full Hangar", "Unlock all 12 aircraft.", AchievementKind.UnlockAircraft, null, 12, 600, 12);
            Ach("ach_test_pilot", "Test Pilot", "Finish a mission with every aircraft.", AchievementKind.PlayAllAircraft, null, 12, 500, 10);
            Ach("ach_coins_5000", "Orange Tycoon", "Collect 5,000 Orange Coins in total.", AchievementKind.CollectCoins, null, 5000, 0, 8);
            Ach("ach_hard_clear", "Steady Paws", "Clear any world on Hard.", AchievementKind.ClearOnDifficulty, "Hard", 1, 250, 6);
            Ach("ach_impossible_clear", "Impossibly Calm", "Clear any world on Impossible.", AchievementKind.ClearOnDifficulty, "Impossible", 1, 500, 20);
        }

        private static void Ach(string id, string name, string description, AchievementKind kind, string targetId, int target, int coins, int crystals)
        {
            Add(new AchievementDef { Id = id, Name = name, Description = description, Kind = kind, TargetId = targetId, Target = target, CoinReward = coins, CrystalReward = crystals });
        }
    }
}
