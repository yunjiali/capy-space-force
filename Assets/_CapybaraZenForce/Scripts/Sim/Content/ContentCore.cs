using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  Difficulty: changes speed, density, frequency, complexity, telegraphs, health, recovery,
        //  shields, score and rewards — enemy health barely moves.
        // =========================================================================================
        private static void BuildDifficulties()
        {
            _difficulties[0] = new DifficultyDef
            {
                Level = Sim.Difficulty.Easy, Id = "easy", Name = "Easy", Audience = "Children and beginners",
                Description = "Eight hearts, slower and fewer bullets, long warnings and plenty of help. Perfect for a first flight.",
                PlayerHealth = 8, BulletSpeedMul = 0.72f, DensityMul = 0.6f, FireIntervalMul = 1.45f, ComplexityTier = 0, TelegraphMul = 1.6f,
                EnemyHealthMul = 0.85f, HeartDropMul = 2f, StartShields = 1, ShieldRegenMul = 0.7f, HitImmunity = 3f, HitClearsBullets = true,
                GrazeZenMul = 1f, ScoreMul = 0.5f, RewardMul = 0.8f, SafeGapMul = 1.5f, AssistsDefaultOn = true
            };
            _difficulties[1] = new DifficultyDef
            {
                Level = Sim.Difficulty.Medium, Id = "medium", Name = "Medium", Audience = "Casual players",
                Description = "Five hearts and a fair, lively challenge. The way the adventure is meant to be played.",
                PlayerHealth = 5, BulletSpeedMul = 1f, DensityMul = 1f, FireIntervalMul = 1f, ComplexityTier = 1, TelegraphMul = 1f,
                EnemyHealthMul = 1f, HeartDropMul = 1f, StartShields = 0, ShieldRegenMul = 1f, HitImmunity = 2f, HitClearsBullets = false,
                GrazeZenMul = 1f, ScoreMul = 1f, RewardMul = 1f, SafeGapMul = 1f, AssistsDefaultOn = false
            };
            _difficulties[2] = new DifficultyDef
            {
                Level = Sim.Difficulty.Hard, Id = "hard", Name = "Hard", Audience = "Experienced players",
                Description = "Three hearts. Faster, denser patterns, extra boss attacks and revenge bullets. Grazing pays well.",
                PlayerHealth = 3, BulletSpeedMul = 1.18f, DensityMul = 1.25f, FireIntervalMul = 0.85f, ComplexityTier = 2, TelegraphMul = 0.85f,
                EnemyHealthMul = 1.1f, HeartDropMul = 0.6f, StartShields = 0, ShieldRegenMul = 1.25f, HitImmunity = 1.5f, HitClearsBullets = false,
                GrazeZenMul = 1.25f, ScoreMul = 2f, RewardMul = 1.35f, SafeGapMul = 0.85f, AssistsDefaultOn = false
            };
            _difficulties[3] = new DifficultyDef
            {
                Level = Sim.Difficulty.Impossible, Id = "impossible", Name = "Impossible", Audience = "Bullet-hell experts",
                Description = "One heart and no base shields. Every pattern at full complexity. Always fair, never forgiving.",
                PlayerHealth = 1, BulletSpeedMul = 1.35f, DensityMul = 1.5f, FireIntervalMul = 0.72f, ComplexityTier = 3, TelegraphMul = 0.7f,
                EnemyHealthMul = 1.2f, HeartDropMul = 0f, StartShields = 0, ShieldRegenMul = 1.6f, HitImmunity = 1f, HitClearsBullets = false,
                GrazeZenMul = 1.6f, ScoreMul = 4f, RewardMul = 1.8f, SafeGapMul = 0.72f, AssistsDefaultOn = false
            };
        }

        // =========================================================================================
        //  Weapons: 12 primary families + 8 secondary families
        // =========================================================================================
        private static void BuildWeapons()
        {
            WeaponDef P(string id, string name, string desc, Element el, Stat evo, string evoName, uint colour, string beamId = null)
            {
                return Add(new WeaponDef { Id = id, Name = name, Description = desc, Slot = WeaponSlot.Primary, Elements = el, IsBeam = beamId != null, BeamId = beamId, EvoStat = evo, EvolutionName = evoName, Colour = colour });
            }
            WeaponDef S(string id, string name, string desc, Element el, Stat owned, uint colour)
            {
                return Add(new WeaponDef { Id = id, Name = name, Description = desc, Slot = WeaponSlot.Secondary, Elements = el, OwnedStat = owned, Colour = colour });
            }

            P("orange_vulcan", "Orange Vulcan", "Twin squeezers spit a rapid stream of zesty energy pellets. Simple, reliable, endlessly upgradable.", Element.Zen, Stat.VulcanEvo, "Citrus Cyclone", 0xFF9A1F);
            P("bamboo_burst", "Bamboo Burst", "Fans of sharpened bamboo needles that pierce straight through the front rank.", Element.Nature, Stat.BambooEvo, "Bamboo Forest", 0x7BD44A);
            P("coconut_mortar", "Coconut Mortar", "Lobs heavy coconuts that burst over the nearest target in a wide explosion.", Element.Blast, Stat.CoconutEvo, "Tropical Thunder Nut", 0xB8783C);
            P("bubble_blaster", "Bubble Blaster", "Wobbly bubbles that bounce off the walls, soak whatever they hit and pop in a splash.", Element.Bubble, Stat.BubbleEvo, "Tidal Bubble", 0x5FD3F3);
            P("star_seeker", "Star Seeker", "Little stars that chase down enemies wherever they try to hide.", Element.Star, Stat.StarEvo, "Supernova Swarm", 0xFFE066);
            P("solar_lance", "Solar Lance", "A concentrated beam of orange-gold sunlight with a white-hot core and orbiting solar rings.", Element.Solar, Stat.SolarEvo, "Solar Eruption", 0xFFB627, "solar_lance");
            P("arc_lightning", "Arc Lightning", "Living blue-white lightning that leaps to the nearest foe and chains through the pack.", Element.Lightning, Stat.ArcEvo, "Storm Network", 0x6FD6FF, "arc_lightning");
            P("mystic_void", "Mystic Void", "A violet gravity beam whose spiralling strands drag enemies into its heart.", Element.Gravity, Stat.VoidEvo, "Singularity", 0xB26BFF, "mystic_void");
            P("frost_ray", "Frost Ray", "An icy cyan beam that slows, chills and finally freezes whatever it touches.", Element.Frost, Stat.FrostEvo, "Absolute Glacier", 0x9FEFFF, "frost_ray");
            P("verdant_pulse", "Verdant Pulse", "Green life energy that travels up the beam in pulses, stealing a little strength with every beat.", Element.Nature, Stat.VerdantEvo, "World Tree", 0x5BE37D, "verdant_pulse");
            P("phoenix_inferno", "Phoenix Inferno", "A roaring stream of living flame that sets enemies alight and leaves embers in its wake.", Element.Fire, Stat.PhoenixEvo, "Phoenix Form", 0xFF5A2A, "phoenix_inferno");
            P("prism_needle", "Prism Needle", "A hair-thin rainbow beam for pinpoint strikes and dazzling critical hits.", Element.Prism, Stat.PrismEvo, "Kaleidoscope", 0xFFFFFF, "prism_needle");

            S("homing_missiles", "Homing Missiles", "Salvoes of little rockets that find their own way to the target.", Element.Missile, Stat.MissileOwned, 0xFF7043);
            S("orbiting_blades", "Orbiting Energy Blades", "Blades of light that circle the aircraft and slice anything that comes close.", Element.Blade, Stat.BladeOwned, 0x7CF7E6);
            S("companion_drones", "Companion Drones", "Loyal little drones that fly in formation and add their own fire.", Element.Drone, Stat.DroneOwned, 0xFFD54F);
            S("gravity_orbs", "Gravity Orbs", "Slow orbs that tug enemies together and grind them down.", Element.Gravity, Stat.GravityOwned, 0x9C6BFF);
            S("frost_mines", "Frost Mines", "Drifting mines that burst into a chilling cloud.", Element.Frost, Stat.MineOwned, 0xA5F3FF);
            S("thunder_satellites", "Thunder Satellites", "Satellites that zap nearby enemies with chain lightning.", Element.Lightning, Stat.SatelliteOwned, 0x82B1FF);
            S("star_bombs", "Bouncing Star Bombs", "Star-shaped bombs that ricochet around the field, exploding at every bounce.", Element.Star | Element.Blast, Stat.StarBombOwned, 0xFFF176);
            S("orange_shield", "Orange Shield Emitters", "An extra shield, a faster recharge and a zesty surprise whenever a shield breaks.", Element.Shield, Stat.ShieldEmitterOwned, 0xFFA726);
        }

        // =========================================================================================
        //  Pilots (cosmetic: every pilot flies equally well)
        // =========================================================================================
        private static void BuildPilots()
        {
            void Pilot(string id, string name, string desc, string quip, int coins = 0, int crystals = 0, string achievement = null)
            {
                Add(new PilotDef { Id = id, Name = name, Description = desc, Quip = quip, UnlockCost = coins, UnlockCrystals = crystals, UnlockAchievementId = achievement });
            }
            Pilot("classic_orange", "Clementine", "Squadron leader. Balances a perfect orange on her head and has never once dropped it.", "Stay calm. Blast everything.");
            Pilot("bamboo_scout", "Bao", "The quickest paws in the grove. Chews bamboo for luck before every sortie.", "Needles away!", 0, 3);
            Pilot("coconut_chief", "Coco", "Demolitions expert. Sleeps in a hammock made of old mortar netting.", "This one's a big nut.", 0, 3);
            Pilot("bubble_medic", "Bubbles", "Squadron medic. Insists every mission ends with a warm bath.", "Shields up, friends!", 0, 3);
            Pilot("thunder_ace", "Sparky", "Rides the storm front for fun. Whiskers permanently frizzy.", "Feel the static!", 0, 3);
            Pilot("rainbow_dancer", "Iris", "Aerobatics champion. Leaves a rainbow wherever she turns.", "Catch me if you can.", 0, 3);
            Pilot("frost_sage", "Snowdrop", "Meditates on icebergs. Nothing melts her calm.", "Chill out.", 0, 3);
            Pilot("phoenix_daredevil", "Ember", "Fearless and slightly singed. Believes in second chances.", "Rise and shine!", 0, 3);
            Pilot("nebula_dreamer", "Nova", "Stargazer and navigator. Talks to black holes; sometimes they answer.", "Gravity is a suggestion.", 0, 3);
            Pilot("forest_gardener", "Clover", "Plants a seed on every world the squadron visits.", "Grow in peace.", 0, 3);
            Pilot("dream_weaver", "Luna", "Half asleep, fully brilliant. Fights best with her eyes closed.", "Sweet dreams.", 0, 3);
            Pilot("solar_monarch", "Sol", "The eldest of the squadron. Wears a tiny crown and an enormous smile.", "Let there be light.", 0, 3);
            Pilot("golden_guardian", "Marigold", "Keeper of the Great Zen Orange. Joins once harmony is restored.", "Harmony, at last.", 0, 0, "ach_restore_harmony");
        }

        // =========================================================================================
        //  Aircraft: 12 airframes, each a 300-point attribute budget and a distinct playstyle
        // =========================================================================================
        private static void BuildAircraft()
        {
            Add(new AircraftDef
            {
                Id = "orange_fighter", Name = "Orange Fighter", Tagline = "The balanced starter",
                Description = "The squadron's trusty all-rounder. Rapid fire, an honest shield and no bad habits — it can finish every world.",
                Attack = 60, FireRate = 60, Mobility = 60, Defence = 60, Special = 60,
                PrimaryWeaponId = "orange_vulcan", AltPrimaryIds = new[] { "star_seeker", "solar_lance" }, DefaultSecondaryId = "homing_missiles",
                SpecialAbility = AircraftSpecial.OrangeBurst, SpecialName = "Orange Burst",
                SpecialDescription = "A ring of seeking orange shots and a purifying pulse that clears nearby bullets.", SpecialCooldown = 18f,
                ZenStyleId = "zen_orange", ZenUltimateName = "Zen Nova Cannon", UnlockCost = 0, DefaultPilotId = "classic_orange",
                ColourPrimary = 0xFF8A1E, ColourSecondary = 0xFFF3D6, ColourGlow = 0xFFC64D
            });
            Add(new AircraftDef
            {
                Id = "bamboo_storm", Name = "Bamboo Storm", Tagline = "Many streams, quick wings",
                Description = "Light bamboo wings and a blistering rate of fire. Fills the sky with needles but cannot take many knocks.",
                Attack = 45, FireRate = 85, Mobility = 75, Defence = 45, Special = 50,
                PrimaryWeaponId = "bamboo_burst", AltPrimaryIds = new[] { "orange_vulcan", "verdant_pulse" }, DefaultSecondaryId = "orbiting_blades",
                SpecialAbility = AircraftSpecial.BambooBulletStorm, SpecialName = "Bamboo Bullet Storm",
                SpecialDescription = "Four seconds of wildly accelerated fire from every weapon.", SpecialCooldown = 22f,
                ZenStyleId = "zen_bamboo", ZenUltimateName = "Thousand Leaf Gale", UnlockCost = 450, UnlockWorldId = "emerald_amazon", DefaultPilotId = "bamboo_scout",
                ColourPrimary = 0x6FCF4A, ColourSecondary = 0xE9F7C8, ColourGlow = 0xB6F26B
            });
            Add(new AircraftDef
            {
                Id = "coconut_bomber", Name = "Coconut Bomber", Tagline = "Slow, heavy, explosive",
                Description = "A flying fortress with a hold full of coconuts. Ponderous, but nothing clears a crowd like it.",
                Attack = 85, FireRate = 35, Mobility = 40, Defence = 70, Special = 70,
                PrimaryWeaponId = "coconut_mortar", AltPrimaryIds = new[] { "orange_vulcan", "phoenix_inferno" }, DefaultSecondaryId = "star_bombs",
                SpecialAbility = AircraftSpecial.TropicalCarpetBomb, SpecialName = "Tropical Carpet Bomb",
                SpecialDescription = "Three rows of explosions march up the screen, erasing bullets as they go.", SpecialCooldown = 24f,
                ZenStyleId = "zen_coconut", ZenUltimateName = "Coconut Cataclysm", UnlockCost = 300, UnlockWorldId = "orange_island", DefaultPilotId = "coconut_chief",
                HitboxRadius = 0.12f, ColourPrimary = 0x9C6B3A, ColourSecondary = 0xF4E3C1, ColourGlow = 0xFFD27A
            });
            Add(new AircraftDef
            {
                Id = "bubble_guardian", Name = "Bubble Guardian", Tagline = "The co-op protector",
                Description = "Layers of bubble shielding and a dome that shelters friends. The perfect wingmate for a young pilot.",
                Attack = 40, FireRate = 50, Mobility = 45, Defence = 90, Special = 75,
                PrimaryWeaponId = "bubble_blaster", AltPrimaryIds = new[] { "frost_ray", "star_seeker" }, DefaultSecondaryId = "orange_shield",
                SpecialAbility = AircraftSpecial.GuardianBubbleDome, SpecialName = "Guardian Bubble Dome",
                SpecialDescription = "A five-second dome that dissolves every bullet inside it and restores a shield.", SpecialCooldown = 22f,
                ZenStyleId = "zen_bubble", ZenUltimateName = "Tidal Serenity", UnlockCost = 700, UnlockWorldId = "ocean_of_dreams", DefaultPilotId = "bubble_medic",
                ColourPrimary = 0x53C7EC, ColourSecondary = 0xE6FAFF, ColourGlow = 0x9BE8FF
            });
            Add(new AircraftDef
            {
                Id = "thunder_cappy", Name = "Thunder Cappy", Tagline = "Chains through the pack",
                Description = "Crackling lightning wings. Its arcs jump from enemy to enemy, so the bigger the swarm the better.",
                Attack = 60, FireRate = 75, Mobility = 70, Defence = 40, Special = 55,
                PrimaryWeaponId = "arc_lightning", AltPrimaryIds = new[] { "orange_vulcan", "prism_needle" }, DefaultSecondaryId = "thunder_satellites",
                SpecialAbility = AircraftSpecial.ThunderOverload, SpecialName = "Thunder Overload",
                SpecialDescription = "Lightning strikes every enemy on screen at once and leaves them shocked.", SpecialCooldown = 22f,
                ZenStyleId = "zen_thunder", ZenUltimateName = "Heavenly Thunder", UnlockCost = 1000, UnlockWorldId = "cyber_city", DefaultPilotId = "thunder_ace",
                ColourPrimary = 0x4FA8FF, ColourSecondary = 0xFFF59D, ColourGlow = 0x9FE3FF
            });
            Add(new AircraftDef
            {
                Id = "rainbow_phantom", Name = "Rainbow Phantom", Tagline = "Untouchable",
                Description = "An iridescent sliver of an aircraft. The fastest in the squadron, with a dash that slips through anything.",
                Attack = 45, FireRate = 60, Mobility = 90, Defence = 35, Special = 70,
                PrimaryWeaponId = "prism_needle", AltPrimaryIds = new[] { "star_seeker", "arc_lightning" }, DefaultSecondaryId = "companion_drones",
                SpecialAbility = AircraftSpecial.RainbowDash, SpecialName = "Rainbow Dash",
                SpecialDescription = "An invulnerable dash that erases bullets along its path. Holds two charges.", SpecialCooldown = 9f,
                ZenStyleId = "zen_rainbow", ZenUltimateName = "Prismatic Mirage", UnlockCost = 600, UnlockWorldId = "candy_cosmos", DefaultPilotId = "rainbow_dancer",
                HitboxRadius = 0.1f, ColourPrimary = 0xF48FB1, ColourSecondary = 0xE1F5FE, ColourGlow = 0xFFFFFF
            });
            Add(new AircraftDef
            {
                Id = "frost_glider", Name = "Frost Glider", Tagline = "Slows the whole fight down",
                Description = "A crystalline glider that chills everything in front of it. Frozen enemies cannot shoot back.",
                Attack = 55, FireRate = 50, Mobility = 70, Defence = 65, Special = 60,
                PrimaryWeaponId = "frost_ray", AltPrimaryIds = new[] { "bubble_blaster", "prism_needle" }, DefaultSecondaryId = "frost_mines",
                SpecialAbility = AircraftSpecial.AbsoluteZero, SpecialName = "Absolute Zero",
                SpecialDescription = "Freezes every enemy on screen for three seconds and slows all hostile bullets.", SpecialCooldown = 24f,
                ZenStyleId = "zen_frost", ZenUltimateName = "Aurora Stillness", UnlockCost = 800, UnlockWorldId = "frost_kingdom", DefaultPilotId = "frost_sage",
                ColourPrimary = 0x8FE3F7, ColourSecondary = 0xFFFFFF, ColourGlow = 0xC8F7FF
            });
            Add(new AircraftDef
            {
                Id = "phoenix_rider", Name = "Phoenix Rider", Tagline = "Glass cannon",
                Description = "Flame wings and a furious attack. Fragile — but its ascension turns the aircraft itself into the weapon.",
                Attack = 80, FireRate = 60, Mobility = 55, Defence = 35, Special = 70,
                PrimaryWeaponId = "phoenix_inferno", AltPrimaryIds = new[] { "orange_vulcan", "solar_lance" }, DefaultSecondaryId = "homing_missiles",
                SpecialAbility = AircraftSpecial.PhoenixAscension, SpecialName = "Phoenix Ascension",
                SpecialDescription = "Four seconds as an invulnerable firebird that burns whatever it flies through.", SpecialCooldown = 26f,
                ZenStyleId = "zen_phoenix", ZenUltimateName = "Sunrise Rebirth", UnlockCost = 900, UnlockWorldId = "volcano_realm", DefaultPilotId = "phoenix_daredevil",
                ColourPrimary = 0xFF5722, ColourSecondary = 0xFFE082, ColourGlow = 0xFFAB40
            });
            Add(new AircraftDef
            {
                Id = "nebula_voyager", Name = "Nebula Voyager", Tagline = "Bends space itself",
                Description = "A deep-space explorer that herds enemies with gravity and finishes them in miniature black holes.",
                Attack = 75, FireRate = 40, Mobility = 55, Defence = 45, Special = 85,
                PrimaryWeaponId = "mystic_void", AltPrimaryIds = new[] { "star_seeker", "arc_lightning" }, DefaultSecondaryId = "gravity_orbs",
                SpecialAbility = AircraftSpecial.CosmicSingularity, SpecialName = "Cosmic Singularity",
                SpecialDescription = "Opens a black hole that drags in enemies and bullets, then collapses in a huge implosion.", SpecialCooldown = 24f,
                ZenStyleId = "zen_nebula", ZenUltimateName = "Event Horizon", UnlockCost = 1300, UnlockWorldId = "gravity_galaxy", DefaultPilotId = "nebula_dreamer",
                ColourPrimary = 0x7E57C2, ColourSecondary = 0x80DEEA, ColourGlow = 0xD1A6FF
            });
            Add(new AircraftDef
            {
                Id = "forest_spirit", Name = "Forest Spirit", Tagline = "Heals as it fights",
                Description = "A gentle guardian of leaf and light. Its seeds seek out enemies and its sanctuary mends the squadron.",
                Attack = 50, FireRate = 55, Mobility = 60, Defence = 65, Special = 70,
                PrimaryWeaponId = "verdant_pulse", AltPrimaryIds = new[] { "bamboo_burst", "bubble_blaster" }, DefaultSecondaryId = "companion_drones",
                SpecialAbility = AircraftSpecial.EmeraldSanctuary, SpecialName = "Emerald Sanctuary",
                SpecialDescription = "A healing grove: restores a heart, recharges shields, slows bullets and revives a downed friend.", SpecialCooldown = 28f,
                ZenStyleId = "zen_forest", ZenUltimateName = "World Tree Blessing", UnlockCost = 950, UnlockWorldId = "sky_temple", DefaultPilotId = "forest_gardener",
                ColourPrimary = 0x43A047, ColourSecondary = 0xFFF8E1, ColourGlow = 0xA5F5A0
            });
            Add(new AircraftDef
            {
                Id = "dream_weaver", Name = "Dream Weaver", Tagline = "Never quite where it seems",
                Description = "A sleepy, starlit craft that fights alongside its own dream doubles and turns bullets back into wishes.",
                Attack = 40, FireRate = 55, Mobility = 75, Defence = 45, Special = 85,
                PrimaryWeaponId = "star_seeker", AltPrimaryIds = new[] { "prism_needle", "mystic_void" }, DefaultSecondaryId = "orbiting_blades",
                SpecialAbility = AircraftSpecial.DreamscapeShift, SpecialName = "Dreamscape Shift",
                SpecialDescription = "Summons two dream doubles for five seconds; they shoot with you and dissolve bullets they touch.", SpecialCooldown = 20f,
                ZenStyleId = "zen_dream", ZenUltimateName = "Lucid Dream", UnlockCost = 1400, UnlockWorldId = "dream_wonderland", DefaultPilotId = "dream_weaver",
                ColourPrimary = 0x9575CD, ColourSecondary = 0xFFF9C4, ColourGlow = 0xF8BBD0
            });
            Add(new AircraftDef
            {
                Id = "solar_emperor", Name = "Solar Emperor", Tagline = "Sustained golden beams",
                Description = "A stately golden flagship. Slow to turn, but once its lance is lit the sky belongs to the sun.",
                Attack = 75, FireRate = 45, Mobility = 35, Defence = 65, Special = 80,
                PrimaryWeaponId = "solar_lance", AltPrimaryIds = new[] { "phoenix_inferno", "coconut_mortar" }, DefaultSecondaryId = "orange_shield",
                SpecialAbility = AircraftSpecial.SolarDominion, SpecialName = "Solar Dominion",
                SpecialDescription = "Three seconds of a colossal sunbeam that burns enemies and bullets alike.", SpecialCooldown = 26f,
                ZenStyleId = "zen_solar", ZenUltimateName = "Imperial Sunfall", UnlockCost = 1200, UnlockWorldId = "asteroid_frontier", DefaultPilotId = "solar_monarch",
                HitboxRadius = 0.12f, ColourPrimary = 0xFFC107, ColourSecondary = 0xFFFDE7, ColourGlow = 0xFFE57F
            });
        }

        // =========================================================================================
        //  Permanent aircraft components (hangar). Deliberately modest: about 10–15 % in total.
        // =========================================================================================
        private static void BuildComponents()
        {
            int[] costs = { 60, 120, 200, 300, 420 };   // 1,100 per component, 5,500 to finish one aircraft
            void C(ComponentKind kind, string id, string name, string desc, params string[] notes)
            {
                _components.Add(new ComponentDef { Kind = kind, Id = id, Name = name, Description = desc, MaxLevel = 5, Costs = costs, LevelNotes = notes });
            }
            C(ComponentKind.WeaponModule, "comp_weapon", "Weapon Module", "Tuned emitters. +2 % damage per level.",
                "+2 % damage", "+4 % damage", "+6 % damage", "+8 % damage", "+10 % damage");
            C(ComponentKind.Engine, "comp_engine", "Engine", "Smoother thrust. +1.5 % speed and a slightly wider pickup magnet per level.",
                "+1.5 % speed", "+3 % speed", "+4.5 % speed", "+6 % speed", "+7.5 % speed");
            C(ComponentKind.Armour, "comp_armour", "Armour", "Shields recharge 4 % sooner per level. Level 5 adds a little extra safety after a hit.",
                "-4 % shield recharge", "-8 % shield recharge", "-12 % shield recharge", "-16 % shield recharge", "-20 % recharge, +0.25 s safety");
            C(ComponentKind.EnergyCore, "comp_core", "Energy Core", "+2 % Zen gain and a slightly quicker special ability per level.",
                "+2 % Zen gain", "+4 % Zen gain", "+6 % Zen gain", "+8 % Zen gain", "+10 % Zen gain");
            C(ComponentKind.DroneModule, "comp_drone", "Drone Module", "+3 % secondary weapon damage per level.",
                "+3 % secondary damage", "+6 % secondary damage", "+9 % secondary damage", "+12 % secondary damage", "+15 % secondary damage");
        }

        // =========================================================================================
        //  Optional challenge modifiers (Survival and Boss Rush). Harder rules, better rewards.
        // =========================================================================================
        private static void BuildModifiers()
        {
            Add(new ModifierDef { Id = "mod_swift_bullets", Name = "Swift Bullets", Description = "Hostile bullets fly 20 % faster.", RewardBonus = 0.2f, BulletSpeedMul = 1.2f });
            Add(new ModifierDef { Id = "mod_sturdy_foes", Name = "Sturdy Foes", Description = "Enemies have 40 % more health.", RewardBonus = 0.15f, EnemyHealthMul = 1.4f });
            Add(new ModifierDef { Id = "mod_glass_cannon", Name = "Glass Cannon", Description = "One heart only, but you deal 40 % more damage.", RewardBonus = 0.3f, MaxHpOverride = 1, PlayerDamageMul = 1.4f });
            Add(new ModifierDef { Id = "mod_no_shields", Name = "Bare Peel", Description = "No shields at all.", RewardBonus = 0.2f, NoShields = true });
            Add(new ModifierDef { Id = "mod_zen_drought", Name = "Restless Mind", Description = "Zen energy builds at half speed.", RewardBonus = 0.15f, ZenGainMul = 0.5f });
            Add(new ModifierDef { Id = "mod_elite_parade", Name = "Elite Parade", Description = "Elite enemies appear twice as often and everything fires a little faster.", RewardBonus = 0.25f, EliteChanceMul = 2f, FireIntervalMul = 0.9f });
        }
    }
}
