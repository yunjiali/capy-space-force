using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public static partial class Content
    {
        // =========================================================================================
        //  Roguelite upgrades.
        //    60 primary (5 × 12 families)        12 weapon evolutions
        //    24 secondary (3 × 8 families)        8 "equip a new secondary" cards
        //    25 general perks                     7 elemental cores
        //    12 synergies                         3 survival-only combinations
        //     2 consolation cards (only offered when the pool is exhausted; not counted as upgrades)
        //  Every card writes one or more Stat values that a gameplay system reads; the test-suite
        //  proves each card changes the outcome of a simulation.
        // =========================================================================================
        private static void BuildUpgrades()
        {
            // ---- helpers -------------------------------------------------------------------------
            UpgradeDef Prim(string weapon, string id, string name, string desc, Stat stat, int max, Rarity rarity = Rarity.Common, float value = 1f)
            {
                return Add(new UpgradeDef { Id = id, Name = name, Description = desc, Category = UpgradeCategory.Primary, WeaponId = weapon, MaxStacks = max, Rarity = rarity, Mods = new[] { new StatMod(stat, value) } });
            }
            UpgradeDef Evo(string weapon, string id, string name, string desc, Stat stat)
            {
                return Add(new UpgradeDef
                {
                    Id = id, Name = name, Description = desc, Category = UpgradeCategory.Evolution, WeaponId = weapon, MaxStacks = 1, Rarity = Rarity.Legendary,
                    RequiresFamilyUpgrades = UpgradeSystem.EvolutionFamilyUpgrades, MinPlayerLevel = 6, Weight = 1f, Mods = new[] { new StatMod(stat, 1f) },
                    Detail = "Evolution. Needs three different upgrades of this weapon."
                });
            }
            UpgradeDef Sec(string weapon, string id, string name, string desc, Stat stat, int max, Rarity rarity = Rarity.Common)
            {
                return Add(new UpgradeDef { Id = id, Name = name, Description = desc, Category = UpgradeCategory.Secondary, WeaponId = weapon, MaxStacks = max, Rarity = rarity, Mods = new[] { new StatMod(stat, 1f) } });
            }
            UpgradeDef Equip(string weapon, string id, string desc)
            {
                WeaponDef w = Weapon(weapon);
                return Add(new UpgradeDef
                {
                    Id = id, Name = w.Name, Description = desc, Category = UpgradeCategory.NewSecondary, WeaponId = weapon, MaxStacks = 1, Rarity = Rarity.Rare,
                    GrantsElements = w.Elements, Mods = new[] { new StatMod(w.OwnedStat, 1f) }, Detail = "New secondary weapon (two slots)."
                });
            }
            UpgradeDef Perk(PerkGroup group, string id, string name, string desc, Stat stat, int max, Rarity rarity = Rarity.Common)
            {
                return Add(new UpgradeDef { Id = id, Name = name, Description = desc, Category = UpgradeCategory.Perk, Group = group, MaxStacks = max, Rarity = rarity, Mods = new[] { new StatMod(stat, 1f) } });
            }
            UpgradeDef Core(string id, string name, string desc, Stat stat, Element element)
            {
                return Add(new UpgradeDef
                {
                    Id = id, Name = name, Description = desc, Category = UpgradeCategory.Core, MaxStacks = 2, Rarity = Rarity.Rare, GrantsElements = element,
                    Mods = new[] { new StatMod(stat, 1f) }, Detail = "Elemental core: adds an element to your build and can unlock synergies."
                });
            }
            UpgradeDef Syn(string id, string name, string desc, Stat stat, Element a, Element b, string needsWeapon = null)
            {
                return Add(new UpgradeDef
                {
                    Id = id, Name = name, Description = desc, Category = UpgradeCategory.Synergy, MaxStacks = 1, Rarity = Rarity.Epic, NeedsElementA = a, NeedsElementB = b,
                    NeedsWeaponId = needsWeapon, MinPlayerLevel = 3, Mods = new[] { new StatMod(stat, 1f) }, Detail = "Synergy. Discovered synergies are kept in the hangar collection."
                });
            }

            // ======================================================================================
            //  PRIMARY FAMILIES (5 upgrades + 1 evolution each)
            // ======================================================================================

            // ---- Orange Vulcan
            Prim("orange_vulcan", "vulcan_twin", "Twin Squeezers", "Adds two more barrels to every volley.", Stat.VulcanTwin, 2);
            Prim("orange_vulcan", "vulcan_zest", "Zest Rounds", "Pellets pierce one more enemy.", Stat.VulcanZest, 3);
            Prim("orange_vulcan", "vulcan_peel", "Peel Spread", "Adds a pair of angled side shots that cover the flanks.", Stat.VulcanPeel, 2);
            Prim("orange_vulcan", "vulcan_pulp", "Pulp Bombs", "Every few volleys fires a heavy pulp shot that explodes.", Stat.VulcanPulp, 3, Rarity.Rare);
            Prim("orange_vulcan", "vulcan_overjuice", "Overjuiced", "Stay unhurt while firing and the squeezers spin up to 30 % faster.", Stat.VulcanOverjuice, 2, Rarity.Rare);
            Evo("orange_vulcan", "vulcan_evo", "Citrus Cyclone", "Boomerang orange slices carve out and back, and every pellet bursts into zest shards.", Stat.VulcanEvo);

            // ---- Bamboo Burst
            Prim("bamboo_burst", "bamboo_grove", "Wider Grove", "Two more needles in a broader fan.", Stat.BambooGrove, 2);
            Prim("bamboo_burst", "bamboo_sharp", "Sharpened Tips", "+10 % damage and needles pierce two more enemies.", Stat.BambooSharp, 3);
            Prim("bamboo_burst", "bamboo_rear", "Rear Guard", "Also fires a volley backwards to cover your tail.", Stat.BambooRear, 1);
            Prim("bamboo_burst", "bamboo_splinter", "Splinter Shot", "Spent needles split into two splinters.", Stat.BambooSplinter, 2, Rarity.Rare);
            Prim("bamboo_burst", "bamboo_rapid", "Rapid Growth", "Each volley is followed by an extra quick burst.", Stat.BambooRapid, 2, Rarity.Rare);
            Evo("bamboo_burst", "bamboo_evo", "Bamboo Forest", "Rings of javelins burst from the aircraft, and whatever they strike sprouts a bamboo thicket.", Stat.BambooEvo);

            // ---- Coconut Mortar
            Prim("coconut_mortar", "coconut_cluster", "Cluster Coconuts", "Each explosion throws out a ring of mini coconuts.", Stat.CoconutCluster, 2, Rarity.Rare);
            Prim("coconut_mortar", "coconut_big", "Jumbo Shells", "+30 % explosion radius.", Stat.CoconutBig, 3);
            Prim("coconut_mortar", "coconut_double", "Double Lob", "Lobs one more coconut per volley.", Stat.CoconutDouble, 2);
            Prim("coconut_mortar", "coconut_milk", "Coconut Milk", "Explosions leave a splash pool that soaks, slows and hurts.", Stat.CoconutMilk, 2);
            Prim("coconut_mortar", "coconut_bounce", "Bouncing Shells", "Coconuts bounce on and explode again.", Stat.CoconutBounce, 2, Rarity.Rare);
            Evo("coconut_mortar", "coconut_evo", "Tropical Thunder Nut", "Every fourth shell is a giant whose shockwave sweeps bullets away and stuns survivors.", Stat.CoconutEvo);

            // ---- Bubble Blaster
            Prim("bubble_blaster", "bubble_big", "Big Bubbles", "Larger bubbles that briefly trap and slow what they hit.", Stat.BubbleBig, 2);
            Prim("bubble_blaster", "bubble_bounce", "Rubber Bubbles", "Bubbles bounce two more times.", Stat.BubbleBounce, 2);
            Prim("bubble_blaster", "bubble_foam", "Foam Spray", "Adds two mini bubbles to every volley.", Stat.BubbleFoam, 2);
            Prim("bubble_blaster", "bubble_pop", "Pop Rocks", "Bursting bubbles scatter smaller soaking bubbles.", Stat.BubblePop, 2, Rarity.Rare);
            Prim("bubble_blaster", "bubble_soap", "Soap Film", "Each bubble can swallow two hostile bullets.", Stat.BubbleSoap, 2, Rarity.Rare);
            Evo("bubble_blaster", "bubble_evo", "Tidal Bubble", "Slow walls of giant bubbles drink hostile fire, and every bubble gently seeks a target.", Stat.BubbleEvo);

            // ---- Star Seeker
            Prim("star_seeker", "star_more", "Constellation", "Fires one more seeking star.", Stat.StarMore, 3);
            Prim("star_seeker", "star_nova", "Nova Tips", "Stars explode on impact.", Stat.StarNova, 2);
            Prim("star_seeker", "star_comet", "Comet Tails", "Stars fly faster and pierce one more enemy.", Stat.StarComet, 2);
            Prim("star_seeker", "star_orbit", "Gravity Assist", "The longer a star flies, the harder it hits (up to +60 %).", Stat.StarOrbit, 2, Rarity.Rare);
            Prim("star_seeker", "star_wish", "Wishing Star", "Now and then fires a giant wish star; stars may knock loose bonus experience.", Stat.StarWish, 2, Rarity.Rare);
            Evo("star_seeker", "star_evo", "Supernova Swarm", "Each star's first hit scatters three smaller seekers, and supernovas bloom among the swarm.", Stat.StarEvo);

            // ---- Solar Lance
            Prim("solar_lance", "solar_pierce", "Piercing Light", "The lance passes through every enemy and ignores half their armour.", Stat.SolarPierce, 1, Rarity.Rare);
            Prim("solar_lance", "solar_twin", "Twin Streams", "Adds a pair of thinner side lances.", Stat.SolarTwin, 2);
            Prim("solar_lance", "solar_rings", "Solar Rings", "A wider beam whose travelling rings strike a broad corridor.", Stat.SolarRings, 2);
            Prim("solar_lance", "solar_flare", "Impact Flares", "Enemies struck by the lance erupt in small solar flares.", Stat.SolarFlare, 2);
            Prim("solar_lance", "solar_focus", "Sun Focus", "Damage climbs the longer the lance stays on one target.", Stat.SolarFocus, 2, Rarity.Rare);
            Evo("solar_lance", "solar_evo", "Solar Eruption", "The lance swells to nearly twice its width and prominences lash out at everything nearby.", Stat.SolarEvo);

            // ---- Arc Lightning
            Prim("arc_lightning", "arc_chain", "Longer Chains", "Lightning jumps to two more enemies.", Stat.ArcChain, 3);
            Prim("arc_lightning", "arc_fork", "Forked Strike", "Strikes an additional target at the same time.", Stat.ArcFork, 2);
            Prim("arc_lightning", "arc_static", "Static Field", "Shocked enemies take 20 % more damage and spark at their neighbours.", Stat.ArcStatic, 2);
            Prim("arc_lightning", "arc_overcharge", "Overcharge", "Every few strikes is a heavy thunderbolt.", Stat.ArcOvercharge, 2, Rarity.Rare);
            Prim("arc_lightning", "arc_ball", "Ball Lightning", "Releases slow orbs of lightning that shock everything they drift through.", Stat.ArcBall, 2, Rarity.Rare);
            Evo("arc_lightning", "arc_evo", "Storm Network", "Chains leap ten times and every shocked enemy is wired into a damaging web.", Stat.ArcEvo);

            // ---- Mystic Void
            Prim("mystic_void", "void_pull", "Event Horizon", "A stronger pull, and bonus damage at the very centre of the beam.", Stat.VoidPull, 2);
            Prim("mystic_void", "void_orbs", "Void Orbs", "The beam sheds gravity orbs that gather and crush enemies.", Stat.VoidOrbs, 2, Rarity.Rare);
            Prim("mystic_void", "void_rift", "Rift Edge", "A wider beam that slows — then erases — hostile bullets crossing it.", Stat.VoidRift, 2, Rarity.Rare);
            Prim("mystic_void", "void_collapse", "Collapse", "Enemies destroyed by gravity implode, dragging in and hurting their neighbours.", Stat.VoidCollapse, 2);
            Prim("mystic_void", "void_helix", "Helix Strands", "Extra spiralling strands widen the damage corridor.", Stat.VoidHelix, 2);
            Evo("mystic_void", "void_evo", "Singularity", "A miniature black hole rides the end of the beam for as long as you fire.", Stat.VoidEvo);

            // ---- Frost Ray
            Prim("frost_ray", "frost_deep", "Deep Freeze", "Freezes last longer and frozen enemies take 25 % more damage.", Stat.FrostDeep, 2);
            Prim("frost_ray", "frost_shatter", "Shatter", "Frozen enemies burst into piercing ice shards when destroyed.", Stat.FrostShatter, 2);
            Prim("frost_ray", "frost_wide", "Frost Field", "A wider ray that leaves chilling frost fields behind.", Stat.FrostWide, 2);
            Prim("frost_ray", "frost_crystal", "Crystal Lances", "Fires piercing ice crystals alongside the ray.", Stat.FrostCrystal, 2, Rarity.Rare);
            Prim("frost_ray", "frost_aura", "Cold Aura", "Hostile bullets slow down as they approach your aircraft.", Stat.FrostAura, 2, Rarity.Rare);
            Evo("frost_ray", "frost_evo", "Absolute Glacier", "The ray freezes faster, and a frozen enemy that breaks flash-freezes its neighbours.", Stat.FrostEvo);

            // ---- Verdant Pulse
            Prim("verdant_pulse", "verdant_leech", "Life Leech", "Pulses recharge your shields faster and defeated enemies may drop a heart.", Stat.VerdantLeech, 2, Rarity.Rare);
            Prim("verdant_pulse", "verdant_seeds", "Seed Pods", "Every pulse releases two homing seeds.", Stat.VerdantSeeds, 2);
            Prim("verdant_pulse", "verdant_helix", "Twin Helix", "A wider beam whose pulses hit 60 % harder.", Stat.VerdantHelix, 2);
            Prim("verdant_pulse", "verdant_bloom", "Bloom", "Enemies destroyed by nature leave a flower that keeps damaging the area.", Stat.VerdantBloom, 2);
            Prim("verdant_pulse", "verdant_tempo", "Quick Tempo", "Pulses come 18 % faster.", Stat.VerdantTempo, 3);
            Evo("verdant_pulse", "verdant_evo", "World Tree", "The beam never stops between pulses and its roots carry every pulse to nearby enemies.", Stat.VerdantEvo);

            // ---- Phoenix Inferno
            Prim("phoenix_inferno", "phoenix_wildfire", "Wildfire", "Burning enemies spread their flames when destroyed.", Stat.PhoenixWildfire, 2);
            Prim("phoenix_inferno", "phoenix_blast", "Fire Blast", "Regular fiery explosions at the beam's first target.", Stat.PhoenixBlast, 2);
            Prim("phoenix_inferno", "phoenix_wings", "Flame Wings", "Two angled wing flames widen your reach.", Stat.PhoenixWings, 2);
            Prim("phoenix_inferno", "phoenix_ember", "Ember Shower", "Embers scatter from the beam and set nearby enemies alight.", Stat.PhoenixEmber, 2);
            Prim("phoenix_inferno", "phoenix_heat", "Rising Heat", "The fire grows up to 40 % hotter the longer you fire without being hit.", Stat.PhoenixHeat, 2, Rarity.Rare);
            Evo("phoenix_inferno", "phoenix_evo", "Phoenix Form", "Great firebird waves tear up the screen and the stream burns far hotter.", Stat.PhoenixEvo);

            // ---- Prism Needle
            Prim("prism_needle", "prism_refract", "Refraction", "Struck enemies split the needle into secondary rays.", Stat.PrismRefract, 2);
            Prim("prism_needle", "prism_pulse", "Precision Pulse", "Twice a second the needle lands a heavy pulse hit.", Stat.PrismPulse, 2);
            Prim("prism_needle", "prism_facet", "Critical Facets", "+15 % critical chance and +25 % critical damage.", Stat.PrismFacet, 2, Rarity.Rare);
            Prim("prism_needle", "prism_through", "Penetrating Light", "The needle passes through one more enemy.", Stat.PrismThrough, 2);
            Prim("prism_needle", "prism_spectrum", "Spectrum", "The needle cycles through colours that burn, chill and shock.", Stat.PrismSpectrum, 2, Rarity.Rare);
            Evo("prism_needle", "prism_evo", "Kaleidoscope", "Refracted rays refract again, filling the sky with light.", Stat.PrismEvo);

            // ======================================================================================
            //  SECONDARY FAMILIES (3 upgrades each) + cards that equip a new secondary
            // ======================================================================================
            Equip("homing_missiles", "equip_missiles", "Salvoes of homing rockets every couple of seconds.");
            Sec("homing_missiles", "missile_salvo", "Bigger Salvo", "Two more missiles per salvo.", Stat.MissileSalvo, 2);
            Sec("homing_missiles", "missile_warhead", "Heavy Warheads", "+25 % missile damage and a wider blast.", Stat.MissileWarhead, 2);
            Sec("homing_missiles", "missile_swarm", "Swarm Split", "Each missile releases three micro-missiles on impact.", Stat.MissileSwarm, 1, Rarity.Rare);

            Equip("orbiting_blades", "equip_blades", "Two blades of light orbit your aircraft.");
            Sec("orbiting_blades", "blade_count", "Extra Blade", "One more orbiting blade.", Stat.BladeCount, 2);
            Sec("orbiting_blades", "blade_reach", "Wide Orbit", "Blades orbit further out and spin faster.", Stat.BladeReach, 2);
            Sec("orbiting_blades", "blade_deflect", "Deflecting Edge", "Blades destroy hostile bullets they touch.", Stat.BladeDeflect, 1, Rarity.Rare);

            Equip("companion_drones", "equip_drones", "A loyal drone joins your wing and fires with you.");
            Sec("companion_drones", "drone_count", "Extra Drone", "One more drone joins the formation.", Stat.DroneCount, 2);
            Sec("companion_drones", "drone_laser", "Laser Drones", "Drones fire piercing lasers instead of pellets.", Stat.DroneLaser, 1, Rarity.Rare);
            Sec("companion_drones", "drone_guard", "Guard Protocol", "Each drone regularly swats a hostile bullet out of the air.", Stat.DroneGuard, 2);

            Equip("gravity_orbs", "equip_gravity", "Launches orbs that drag enemies together.");
            Sec("gravity_orbs", "gravity_mass", "Heavier Orbs", "Orbs are 30 % larger and stronger.", Stat.GravityMass, 2);
            Sec("gravity_orbs", "gravity_crush", "Crushing Collapse", "Orbs implode when they expire.", Stat.GravityCrush, 2);
            Sec("gravity_orbs", "gravity_bullets", "Bullet Sink", "Orbs drag in and swallow hostile bullets.", Stat.GravityBullets, 1, Rarity.Rare);

            Equip("frost_mines", "equip_mines", "Drops drifting mines that burst into a chilling cloud.");
            Sec("frost_mines", "mine_cluster", "Mine Cluster", "Lays one more mine each time.", Stat.MineCluster, 2);
            Sec("frost_mines", "mine_freeze", "Flash Freeze", "A bigger blast that freezes enemies solid.", Stat.MineFreeze, 1, Rarity.Rare);
            Sec("frost_mines", "mine_field", "Lingering Frost", "Each blast leaves a frost field that also slows bullets.", Stat.MineField, 1);

            Equip("thunder_satellites", "equip_satellites", "Two satellites zap nearby enemies.");
            Sec("thunder_satellites", "sat_count", "Extra Satellite", "One more satellite joins the orbit.", Stat.SatelliteCount, 2);
            Sec("thunder_satellites", "sat_chain", "Chain Relay", "Satellite zaps chain to two more enemies.", Stat.SatelliteChain, 2);
            Sec("thunder_satellites", "sat_storm", "Storm Burst", "Every few seconds each satellite releases a shocking burst.", Stat.SatelliteStorm, 1, Rarity.Rare);

            Equip("star_bombs", "equip_starbombs", "Throws bouncing bombs that explode at every bounce.");
            Sec("star_bombs", "starbomb_bounce", "Super Bounce", "Bombs bounce two more times.", Stat.StarBombBounce, 2);
            Sec("star_bombs", "starbomb_split", "Twin Stars", "A bomb splits in two at its first bounce.", Stat.StarBombSplit, 1, Rarity.Rare);
            Sec("star_bombs", "starbomb_big", "Big Bang", "Bigger, harder-hitting explosions.", Stat.StarBombBig, 2);

            Equip("orange_shield", "equip_shield", "+1 shield, and a broken shield bursts outward.");
            Sec("orange_shield", "shield_fast", "Rapid Recharge", "Shields recharge 25 % faster.", Stat.ShieldEmitterFast, 2);
            Sec("orange_shield", "shield_nova", "Shield Nova", "A breaking shield releases a larger blast that purifies bullets.", Stat.ShieldEmitterNova, 2);
            Sec("orange_shield", "shield_reflect", "Reflective Peel", "A breaking shield fires eight seeking shots.", Stat.ShieldEmitterReflect, 1, Rarity.Rare);

            // ======================================================================================
            //  GENERAL PERKS
            // ======================================================================================
            // ---- Offence
            Perk(PerkGroup.Offence, "perk_fire_rate", "Quick Trigger", "Every weapon fires 10 % faster.", Stat.FireRate, 5);
            Perk(PerkGroup.Offence, "perk_damage", "Ripe Power", "Every weapon hits 10 % harder.", Stat.Damage, 5);
            Perk(PerkGroup.Offence, "perk_extra_projectile", "Extra Barrel", "One more projectile — or a wider beam.", Stat.ExtraProjectiles, 2, Rarity.Epic);
            Perk(PerkGroup.Offence, "perk_crit_chance", "Lucky Pips", "+8 % critical hit chance.", Stat.CritChance, 4);
            Perk(PerkGroup.Offence, "perk_crit_damage", "Juicy Crits", "Critical hits deal 30 % more.", Stat.CritDamage, 4);
            Perk(PerkGroup.Offence, "perk_armour_pierce", "Armour Peeler", "Cuts through armour and deals +8 % to elites and bosses.", Stat.ArmourPierce, 3, Rarity.Rare);
            Perk(PerkGroup.Offence, "perk_blast_radius", "Big Squeeze", "+20 % explosion radius.", Stat.BlastRadius, 3);
            // ---- Defence
            Perk(PerkGroup.Defence, "perk_extra_shield", "Peel Plating", "Adds one shield pip that soaks up a hit.", Stat.ExtraShields, 2, Rarity.Rare);
            Perk(PerkGroup.Defence, "perk_hit_immunity", "Slippery Skin", "+0.75 s of safety after taking a hit.", Stat.HitImmunity, 2);
            Perk(PerkGroup.Defence, "perk_max_health", "Hearty Breakfast", "+1 maximum heart, and heal it.", Stat.MaxHealth, 2, Rarity.Rare);
            Perk(PerkGroup.Defence, "perk_shield_regen", "Fresh Peel", "Shields recharge 20 % faster.", Stat.ShieldRegen, 3);
            Perk(PerkGroup.Defence, "perk_emergency", "Second Wind", "Once per mission, survive a final hit with one heart and clear the screen.", Stat.EmergencyRecovery, 1, Rarity.Epic);
            Perk(PerkGroup.Defence, "perk_collision_guard", "Bumper Plating", "Bumping an enemy hurts it instead of you (half the time; always at two stacks).", Stat.CollisionGuard, 2);
            // ---- Utility
            Perk(PerkGroup.Utility, "perk_move_speed", "Tail Wind", "+8 % movement speed.", Stat.MoveSpeed, 3);
            Perk(PerkGroup.Utility, "perk_pickup_radius", "Orange Magnet", "+40 % pickup radius.", Stat.PickupRadius, 3);
            Perk(PerkGroup.Utility, "perk_xp_gain", "Quick Learner", "Mini oranges are worth 12 % more experience.", Stat.XpGain, 3);
            Perk(PerkGroup.Utility, "perk_special_cooldown", "Cool Head", "Special ability recharges 12 % faster.", Stat.SpecialCooldown, 3);
            Perk(PerkGroup.Utility, "perk_drone_boost", "Drone Tuning", "+25 % secondary weapon damage.", Stat.DroneBoost, 3);
            Perk(PerkGroup.Utility, "perk_reroll", "Second Opinion", "+1 reroll for upgrade choices.", Stat.Rerolls, 2);
            // ---- Zen
            Perk(PerkGroup.Zen, "perk_zen_gain", "Deep Breaths", "+20 % Zen energy gain.", Stat.ZenGain, 3);
            Perk(PerkGroup.Zen, "perk_zen_duration", "Long Exhale", "Zen Mode lasts one second longer.", Stat.ZenDuration, 2);
            Perk(PerkGroup.Zen, "perk_zen_radius", "Wide Calm", "+30 % purification radius.", Stat.ZenRadius, 2);
            Perk(PerkGroup.Zen, "perk_zen_shockwaves", "Ripples", "One more purifying shockwave during Zen Mode.", Stat.ZenShockwaves, 2);
            Perk(PerkGroup.Zen, "perk_zen_ultimate", "Inner Sun", "+25 % Zen ultimate damage.", Stat.ZenUltimateDamage, 3, Rarity.Rare);
            Perk(PerkGroup.Zen, "perk_zen_shield", "Calm Shell", "Entering Zen Mode restores a shield.", Stat.ZenShieldRestore, 2);

            // ======================================================================================
            //  ELEMENTAL CORES
            // ======================================================================================
            Core("core_ember", "Ember Core", "Your primary weapon has a chance to set enemies alight.", Stat.CoreEmber, Element.Fire);
            Core("core_frost", "Frost Core", "Your primary weapon chills enemies and can freeze them.", Stat.CoreFrost, Element.Frost);
            Core("core_storm", "Storm Core", "A spark regularly arcs from your aircraft to the nearest enemy.", Stat.CoreStorm, Element.Lightning);
            Core("core_sprout", "Sprout Core", "Defeated enemies sometimes drop a shield cell.", Stat.CoreSprout, Element.Nature);
            Core("core_sunstone", "Sunstone Core", "A sunbeam regularly strikes a random enemy.", Stat.CoreSunstone, Element.Solar);
            Core("core_prism", "Prism Core", "Critical hits refract into a second enemy.", Stat.CorePrism, Element.Prism);
            Core("core_tidal", "Tidal Core", "A bubble regularly bursts around you, purifying bullets and soaking enemies.", Stat.CoreTidal, Element.Bubble);

            // ======================================================================================
            //  SYNERGIES (two elements, or an element and a specific weapon)
            // ======================================================================================
            Syn("syn_steam", "Steam Explosion", "Fire + Frost. Burning a chilled enemy (or chilling a burning one) triggers a scalding blast.", Stat.SynSteam, Element.Fire, Element.Frost);
            Syn("syn_conductive", "Conductive Storm", "Water + Lightning. Lightning hits soaked enemies 50 % harder and chains further.", Stat.SynConductive, Element.Bubble, Element.Lightning);
            Syn("syn_thunderstorm", "Cosmic Thunderstorm", "Lightning + Gravity. Gravity calls lightning down on whatever it holds.", Stat.SynThunderstorm, Element.Lightning, Element.Gravity);
            Syn("syn_blackflame", "Black Flame Vortex", "Fire + Gravity. Enemies caught in gravity burn with stacking black flame.", Stat.SynBlackFlame, Element.Fire, Element.Gravity);
            Syn("syn_crystal", "Crystal Refraction", "Frost + Prism. Light striking a chilled enemy refracts into three freezing rays.", Stat.SynCrystal, Element.Frost, Element.Prism);
            Syn("syn_solarbloom", "Solar Bloom", "Nature + Solar. Defeated enemies grow sunflowers that fire sunbeams and feed your shields.", Stat.SynSolarBloom, Element.Nature, Element.Solar);
            Syn("syn_healingrain", "Healing Rain", "Nature + Water. Defeated enemies call a gentle rain that restores shields and slows bullets.", Stat.SynHealingRain, Element.Nature, Element.Bubble);
            Syn("syn_fracture", "Dimensional Fracture", "Void + Prism. Hits tear a damaging rift between two enemies.", Stat.SynFracture, Element.Gravity, Element.Prism);
            Syn("syn_meteor", "Meteor Barrage", "Missiles + Fire. Missiles become burning meteors that scorch the ground, with a giant every third salvo.", Stat.SynMeteor, Element.Missile, Element.Fire, "homing_missiles");
            Syn("syn_dronenet", "Electric Drone Network", "Drones + Lightning. Lightning strung between you and your drones burns enemies and bullets.", Stat.SynDroneNet, Element.Drone, Element.Lightning, "companion_drones");
            Syn("syn_singblades", "Singularity Blades", "Gravity + Orbiting Blades. Blades drag enemies into their path and cut far deeper.", Stat.SynSingularityBlades, Element.Gravity, Element.Blade, "orbiting_blades");
            Syn("syn_celestial", "Celestial Orange Cannon", "Zen + Solar Lance. A charged Zen meter makes the lance spit celestial oranges, and the Zen Nova grows vast.", Stat.SynCelestial, Element.Zen, Element.Solar, "solar_lance");

            // ======================================================================================
            //  SURVIVAL-ONLY COMBINATIONS
            // ======================================================================================
            Add(new UpgradeDef
            {
                Id = "surv_overdrive", Name = "Endless Overdrive", Description = "Survival only. +15 % attack speed and +10 % movement speed.", Category = UpgradeCategory.Survival,
                Rarity = Rarity.Epic, MaxStacks = 1, SurvivalOnly = true, MinPlayerLevel = 8, Mods = new[] { new StatMod(Stat.SurvivalOverdrive, 1f) }
            });
            Add(new UpgradeDef
            {
                Id = "surv_scavenger", Name = "Scavenger's Luck", Description = "Survival only. Defeated enemies sometimes drop extra Orange Coins.", Category = UpgradeCategory.Survival,
                Rarity = Rarity.Rare, MaxStacks = 1, SurvivalOnly = true, MinPlayerLevel = 4, Mods = new[] { new StatMod(Stat.SurvivalScavenger, 1f) }
            });
            Add(new UpgradeDef
            {
                Id = "surv_last_stand", Name = "Last Stand", Description = "Survival only. On your final heart, every weapon fires 30 % faster.", Category = UpgradeCategory.Survival,
                Rarity = Rarity.Epic, MaxStacks = 1, SurvivalOnly = true, MinPlayerLevel = 6, Mods = new[] { new StatMod(Stat.SurvivalLastStand, 1f) }
            });

            // ======================================================================================
            //  CONSOLATION CARDS (only when the real pool is exhausted)
            // ======================================================================================
            Add(new UpgradeDef { Id = "bonus_juice", Name = "Fresh Juice", Description = "Restore two hearts.", Category = UpgradeCategory.Consolation, MaxStacks = 9999, InstantHeal = 2 });
            Add(new UpgradeDef { Id = "bonus_coins", Name = "Coin Stash", Description = "Gain 25 Orange Coins.", Category = UpgradeCategory.Consolation, MaxStacks = 9999, InstantCoins = 25 });
            Add(new UpgradeDef { Id = "bonus_calm", Name = "Quiet Moment", Description = "Gain 35 Zen energy.", Category = UpgradeCategory.Consolation, MaxStacks = 9999, InstantZen = 35f });
        }
    }
}
