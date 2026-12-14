using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    public enum PurchaseResult { Ok, AlreadyOwned, NotEnoughCoins, NotEnoughCrystals, Locked, MaxLevel, Unknown }

    /// <summary>
    /// Hangar rules: what can be bought, what it costs, and how a profile turns into a mission loadout.
    /// Only two currencies exist (Orange Coins and Zen Crystals) and both are earned by playing.
    /// </summary>
    public static class Hangar
    {
        public static bool CanMount(AircraftDef a, string weaponId)
        {
            if (a == null || weaponId == null) return false;
            if (a.PrimaryWeaponId == weaponId) return true;
            return a.AltPrimaryIds != null && Array.IndexOf(a.AltPrimaryIds, weaponId) >= 0;
        }

        // ---- aircraft ----------------------------------------------------------------------------

        public static PurchaseResult CheckAircraft(Profile p, AircraftDef a)
        {
            if (a == null) return PurchaseResult.Unknown;
            if (p.OwnedAircraft.Contains(a.Id)) return PurchaseResult.AlreadyOwned;
            if (a.UnlockWorldId != null && !p.WorldCleared(a.UnlockWorldId)) return PurchaseResult.Locked;
            return p.Coins >= a.UnlockCost ? PurchaseResult.Ok : PurchaseResult.NotEnoughCoins;
        }

        public static PurchaseResult BuyAircraft(Profile p, string aircraftId)
        {
            AircraftDef a = Content.Aircraft(aircraftId);
            PurchaseResult r = CheckAircraft(p, a);
            if (r != PurchaseResult.Ok) return r;
            p.Coins -= a.UnlockCost;
            p.OwnedAircraft.Add(a.Id);
            // The airframe arrives with its own pilot: the squadron is a team, not a shop window.
            if (Content.Pilot(a.DefaultPilotId) != null) p.OwnedPilots.Add(a.DefaultPilotId);
            Achievements.Refresh(p, null);
            return PurchaseResult.Ok;
        }

        // ---- components --------------------------------------------------------------------------

        /// <summary>Cost of the next level, or -1 when the component is already at its maximum.</summary>
        public static int ComponentCost(Profile p, string aircraftId, ComponentKind kind)
        {
            ComponentDef c = Content.Component(kind);
            int level = p.ComponentLevels(aircraftId)[(int)kind];
            return level >= c.MaxLevel ? -1 : c.Costs[level];
        }

        public static PurchaseResult UpgradeComponent(Profile p, string aircraftId, ComponentKind kind)
        {
            if (Content.Aircraft(aircraftId) == null) return PurchaseResult.Unknown;
            if (!p.OwnedAircraft.Contains(aircraftId)) return PurchaseResult.Locked;
            int cost = ComponentCost(p, aircraftId, kind);
            if (cost < 0) return PurchaseResult.MaxLevel;
            if (p.Coins < cost) return PurchaseResult.NotEnoughCoins;
            p.Coins -= cost;
            p.ComponentLevels(aircraftId)[(int)kind]++;
            return PurchaseResult.Ok;
        }

        // ---- cosmetics ---------------------------------------------------------------------------

        public static PurchaseResult BuySkin(Profile p, string skinId)
        {
            SkinDef s = Content.Skin(skinId);
            if (s == null) return PurchaseResult.Unknown;
            if (p.OwnedSkins.Contains(s.Id)) return PurchaseResult.AlreadyOwned;
            if (!p.OwnedAircraft.Contains(s.AircraftId)) return PurchaseResult.Locked;
            if (p.Coins < s.CostCoins) return PurchaseResult.NotEnoughCoins;
            if (p.Crystals < s.CostCrystals) return PurchaseResult.NotEnoughCrystals;
            p.Coins -= s.CostCoins; p.Crystals -= s.CostCrystals;
            p.OwnedSkins.Add(s.Id);
            return PurchaseResult.Ok;
        }

        public static PurchaseResult BuyBeamSkin(Profile p, string id)
        {
            BeamSkinDef s = Content.BeamSkin(id);
            if (s == null) return PurchaseResult.Unknown;
            if (p.OwnedBeamSkins.Contains(s.Id)) return PurchaseResult.AlreadyOwned;
            if (p.Crystals < s.CostCrystals) return PurchaseResult.NotEnoughCrystals;
            p.Crystals -= s.CostCrystals;
            p.OwnedBeamSkins.Add(s.Id);
            return PurchaseResult.Ok;
        }

        public static PurchaseResult CheckPilot(Profile p, PilotDef d)
        {
            if (d == null) return PurchaseResult.Unknown;
            if (p.OwnedPilots.Contains(d.Id)) return PurchaseResult.AlreadyOwned;
            if (d.UnlockAchievementId != null && d.UnlockCost == 0 && d.UnlockCrystals == 0) return PurchaseResult.Locked;   // earned, never bought
            if (p.Coins < d.UnlockCost) return PurchaseResult.NotEnoughCoins;
            if (p.Crystals < d.UnlockCrystals) return PurchaseResult.NotEnoughCrystals;
            return PurchaseResult.Ok;
        }

        public static PurchaseResult BuyPilot(Profile p, string pilotId)
        {
            PilotDef d = Content.Pilot(pilotId);
            PurchaseResult r = CheckPilot(p, d);
            if (r != PurchaseResult.Ok) return r;
            p.Coins -= d.UnlockCost; p.Crystals -= d.UnlockCrystals;
            p.OwnedPilots.Add(d.Id);
            return PurchaseResult.Ok;
        }

        // ---- selection ---------------------------------------------------------------------------

        public static bool SelectAircraft(Profile p, int slot, string aircraftId)
        {
            if (slot < 0 || slot > 1 || !p.OwnedAircraft.Contains(aircraftId)) return false;
            p.SelectedAircraft[slot] = aircraftId;
            return true;
        }

        public static bool SelectPilot(Profile p, int slot, string pilotId)
        {
            if (slot < 0 || slot > 1 || !p.OwnedPilots.Contains(pilotId)) return false;
            p.SelectedPilot[slot] = pilotId;
            return true;
        }

        /// <summary>Pass null to return to the factory paint.</summary>
        public static bool SelectSkin(Profile p, string aircraftId, string skinId)
        {
            if (skinId == null) { p.SelectedSkin.Remove(aircraftId); return true; }
            SkinDef s = Content.Skin(skinId);
            if (s == null || s.AircraftId != aircraftId || !p.OwnedSkins.Contains(skinId)) return false;
            p.SelectedSkin[aircraftId] = skinId;
            return true;
        }

        public static bool SelectPrimary(Profile p, string aircraftId, string weaponId)
        {
            AircraftDef a = Content.Aircraft(aircraftId);
            if (!CanMount(a, weaponId)) return false;
            if (a.PrimaryWeaponId == weaponId) p.SelectedPrimary.Remove(aircraftId); else p.SelectedPrimary[aircraftId] = weaponId;
            return true;
        }

        public static bool SelectBeamSkin(Profile p, string id)
        {
            if (!p.OwnedBeamSkins.Contains(id)) return false;
            p.SelectedBeamSkin = id;
            return true;
        }

        public static string PrimaryFor(Profile p, string aircraftId)
        {
            AircraftDef a = Content.Aircraft(aircraftId);
            if (a == null) return null;
            return p.SelectedPrimary.TryGetValue(aircraftId, out string w) && CanMount(a, w) ? w : a.PrimaryWeaponId;
        }

        // ---- loadouts ----------------------------------------------------------------------------

        public static PlayerSetup BuildSetup(Profile p, int slot)
        {
            slot = MathX.Clamp(slot, 0, 1);
            string aircraft = p.OwnedAircraft.Contains(p.SelectedAircraft[slot]) ? p.SelectedAircraft[slot] : Profile.StarterAircraft;
            PlayerOptions o = p.Settings.Players[slot];
            PlayerSetup s = new PlayerSetup
            {
                AircraftId = aircraft,
                PilotId = p.OwnedPilots.Contains(p.SelectedPilot[slot]) ? p.SelectedPilot[slot] : Profile.StarterPilot,
                PrimaryWeaponId = PrimaryFor(p, aircraft),
                ComponentLevels = (int[])p.ComponentLevels(aircraft).Clone(),
                SkinId = p.SelectedSkin.TryGetValue(aircraft, out string skin) ? skin : null,
                AutoFire = o.AutoFire, AutoZen = o.AutoZen, AutoSpecial = o.AutoSpecial, AimAssist = o.AimAssist, BeginnerProtection = o.BeginnerProtection,
                TouchSensitivity = o.TouchSensitivity
            };
            return s;
        }

        /// <summary>A ready-to-run configuration for the given mode using the profile's selections.</summary>
        public static SimConfig BuildConfig(Profile p, GameMode mode, string worldId, Difficulty difficulty, ulong seed, int players = 1, string[] bossIds = null, string[] modifiers = null, int startSegment = 0)
        {
            PlayerSetup[] setups = new PlayerSetup[MathX.Clamp(players, 1, 2)];
            for (int i = 0; i < setups.Length; i++) setups[i] = BuildSetup(p, i);
            return new SimConfig
            {
                Mode = mode, WorldId = worldId ?? Content.Worlds[0].Id, Difficulty = difficulty, Seed = seed, Players = setups,
                BossIds = bossIds ?? Array.Empty<string>(), Modifiers = modifiers ?? Array.Empty<string>(),
                StartSegment = startSegment, StartLevelUps = mode == GameMode.BossRush ? 4 : 0, Unlocks = p.BuildUnlocks()
            };
        }

        /// <summary>Total coins needed to buy and fully upgrade everything: used by the economy tests and the balance report.</summary>
        public static long TotalCoinSink()
        {
            long total = 0;
            for (int i = 0; i < Content.Aircrafts.Count; i++)
            {
                total += Content.Aircrafts[i].UnlockCost;
                for (int k = 0; k < Content.Components.Count; k++)
                    for (int l = 0; l < Content.Components[k].Costs.Length; l++) total += Content.Components[k].Costs[l];
            }
            for (int i = 0; i < Content.Skins.Count; i++) total += Content.Skins[i].CostCoins;
            for (int i = 0; i < Content.Pilots.Count; i++) total += Content.Pilots[i].UnlockCost;
            return total;
        }
    }

    // =============================================================================================
    //  Boss Rush sets (derived from the campaign so they can never drift out of sync with it)
    // =============================================================================================

    public sealed class RushSetDef
    {
        public string Id, Name, Description;
        public string[] BossIds;
        public string RequiresWorldId;      // the last world whose bosses appear (must be cleared to unlock); null = always open
        public int CrystalReward;
        public bool Gauntlet;
    }

    public static class RushSets
    {
        public const string GauntletId = "rush_gauntlet";
        public const string RandomId = "rush_random";
        private static List<RushSetDef> _all;

        public static IReadOnlyList<RushSetDef> All
        {
            get
            {
                if (_all == null) _all = Build();
                return _all;
            }
        }

        public static RushSetDef Get(string id)
        {
            IReadOnlyList<RushSetDef> all = All;
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id) return all[i];
            return null;
        }

        private static List<RushSetDef> Build()
        {
            string[] names = { "Island Hop", "Sweet and Salty", "Fire and Ice", "City in the Clouds", "Deep Space", "Dreams and Shadows" };
            List<RushSetDef> list = new List<RushSetDef>();
            IReadOnlyList<WorldDef> worlds = Content.Worlds;
            // Standard sets: the four bosses of two neighbouring worlds (about 5–10 minutes).
            for (int i = 0; i + 1 < worlds.Count; i += 2)
            {
                WorldDef a = worlds[i], b = worlds[i + 1];
                int n = i / 2;
                list.Add(new RushSetDef
                {
                    Id = "rush_set_" + (n + 1), Name = n < names.Length ? names[n] : "Set " + (n + 1),
                    Description = "The bosses of " + a.Name + " and " + b.Name + ", back to back.",
                    BossIds = new[] { a.MidBossId, a.FinalBossId, b.MidBossId, b.FinalBossId },
                    RequiresWorldId = b.Id, CrystalReward = 3 + n
                });
            }
            if (worlds.Count % 2 == 1 && worlds.Count > 0)
            {
                WorldDef a = worlds[worlds.Count - 1];
                list.Add(new RushSetDef { Id = "rush_set_" + (worlds.Count / 2 + 1), Name = a.Name + " Duel", Description = "Both bosses of " + a.Name + ".", BossIds = new[] { a.MidBossId, a.FinalBossId }, RequiresWorldId = a.Id, CrystalReward = 2 });
            }
            List<string> every = new List<string>();
            for (int i = 0; i < worlds.Count; i++) { every.Add(worlds[i].MidBossId); every.Add(worlds[i].FinalBossId); }
            list.Add(new RushSetDef
            {
                Id = RandomId, Name = "Lucky Dip", Description = "Four bosses you have already met, drawn at random. A new draw every time.",
                BossIds = Array.Empty<string>(), RequiresWorldId = worlds.Count > 1 ? worlds[1].Id : null, CrystalReward = 2
            });
            list.Add(new RushSetDef
            {
                Id = GauntletId, Name = "The Long Calm", Description = "Every boss in the galaxy, one after another, with a checkpoint every four.",
                BossIds = every.ToArray(), RequiresWorldId = worlds.Count > 0 ? worlds[worlds.Count - 1].Id : null, CrystalReward = 25, Gauntlet = true
            });
            return list;
        }

        public static bool Unlocked(Profile p, RushSetDef set) => set != null && (set.RequiresWorldId == null || p.WorldCleared(set.RequiresWorldId));

        /// <summary>The boss order for a run of this set. The Lucky Dip draws from bosses the profile has defeated.</summary>
        public static string[] BossOrder(Profile p, RushSetDef set, ulong seed, bool shuffle)
        {
            List<string> ids = new List<string>();
            if (set.Id == RandomId)
            {
                List<string> pool = new List<string>();
                for (int i = 0; i < Content.Bosses.Count; i++)
                    if (p.Bosses.TryGetValue(Content.Bosses[i].Id, out BossRecord r) && r.Defeats > 0) pool.Add(Content.Bosses[i].Id);
                if (pool.Count == 0) for (int i = 0; i < Content.Bosses.Count && i < 2; i++) pool.Add(Content.Bosses[i].Id);
                Rng rng = new Rng(seed ^ 0xB055B055UL);
                while (ids.Count < 4 && pool.Count > 0)
                {
                    int k = rng.NextInt(pool.Count);
                    ids.Add(pool[k]); pool.RemoveAt(k);
                }
                return ids.ToArray();
            }
            ids.AddRange(set.BossIds);
            if (shuffle)
            {
                Rng rng = new Rng(seed ^ 0x5EEDUL);
                for (int i = ids.Count - 1; i > 0; i--)
                {
                    int k = rng.NextInt(i + 1);
                    string t = ids[i]; ids[i] = ids[k]; ids[k] = t;
                }
            }
            return ids.ToArray();
        }
    }
}
