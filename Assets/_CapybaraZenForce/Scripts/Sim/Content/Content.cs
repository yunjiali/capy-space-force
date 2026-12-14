using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>
    /// The content database. Every weapon, upgrade, aircraft, enemy, boss and world is defined in
    /// data (the Content*.cs tables) and addressed by a stable string identifier. The Unity layer
    /// exports the same tables to ScriptableObjects/JSON for inspection, but this is the single
    /// source of truth used by gameplay and by the test-suite.
    /// </summary>
    public static partial class Content
    {
        public const int DataVersion = 1;

        private static readonly DifficultyDef[] _difficulties = new DifficultyDef[4];
        private static readonly List<AircraftDef> _aircraft = new List<AircraftDef>();
        private static readonly List<PilotDef> _pilots = new List<PilotDef>();
        private static readonly List<WeaponDef> _weapons = new List<WeaponDef>();
        private static readonly List<UpgradeDef> _upgrades = new List<UpgradeDef>();
        private static readonly List<EnemyDef> _enemies = new List<EnemyDef>();
        private static readonly List<BossDef> _bosses = new List<BossDef>();
        private static readonly List<WorldDef> _worlds = new List<WorldDef>();
        private static readonly List<ComponentDef> _components = new List<ComponentDef>();
        private static readonly List<AchievementDef> _achievements = new List<AchievementDef>();
        private static readonly List<SkinDef> _skins = new List<SkinDef>();
        private static readonly List<BeamSkinDef> _beamSkins = new List<BeamSkinDef>();
        private static readonly List<ModifierDef> _modifiers = new List<ModifierDef>();

        private static readonly Dictionary<string, AircraftDef> _aircraftById = new Dictionary<string, AircraftDef>();
        private static readonly Dictionary<string, PilotDef> _pilotById = new Dictionary<string, PilotDef>();
        private static readonly Dictionary<string, WeaponDef> _weaponById = new Dictionary<string, WeaponDef>();
        private static readonly Dictionary<string, UpgradeDef> _upgradeById = new Dictionary<string, UpgradeDef>();
        private static readonly Dictionary<string, EnemyDef> _enemyById = new Dictionary<string, EnemyDef>();
        private static readonly Dictionary<string, BossDef> _bossById = new Dictionary<string, BossDef>();
        private static readonly Dictionary<string, WorldDef> _worldById = new Dictionary<string, WorldDef>();
        private static readonly Dictionary<string, AchievementDef> _achievementById = new Dictionary<string, AchievementDef>();
        private static readonly Dictionary<string, SkinDef> _skinById = new Dictionary<string, SkinDef>();
        private static readonly Dictionary<string, ModifierDef> _modifierById = new Dictionary<string, ModifierDef>();

        public static IReadOnlyList<AircraftDef> Aircrafts => _aircraft;
        public static IReadOnlyList<PilotDef> Pilots => _pilots;
        public static IReadOnlyList<WeaponDef> Weapons => _weapons;
        public static IReadOnlyList<UpgradeDef> Upgrades => _upgrades;
        public static IReadOnlyList<EnemyDef> Enemies => _enemies;
        public static IReadOnlyList<BossDef> Bosses => _bosses;
        public static IReadOnlyList<WorldDef> Worlds => _worlds;
        public static IReadOnlyList<ComponentDef> Components => _components;
        public static IReadOnlyList<AchievementDef> Achievements => _achievements;
        public static IReadOnlyList<SkinDef> Skins => _skins;
        public static IReadOnlyList<BeamSkinDef> BeamSkins => _beamSkins;
        public static IReadOnlyList<ModifierDef> Modifiers => _modifiers;
        public static IReadOnlyList<DifficultyDef> Difficulties => _difficulties;

        /// <summary>The slow ring every elite adds to its own attacks.</summary>
        public static PatternDef ElitePattern { get; private set; }

        static Content()
        {
            BuildDifficulties();
            BuildWeapons();
            BuildPilots();
            BuildAircraft();
            BuildComponents();
            BuildModifiers();
            BuildUpgrades();
            ElitePattern = new PatternDef { Kind = PatternKind.Ring, Count = 12, Speed = 2.4f, Shape = BulletShape.Diamond, Palette = 2, Telegraph = 0.35f };
            BuildSharedEnemies();
            BuildWorlds();
            BuildCosmetics();
            BuildAchievements();
            Link();
        }

        /// <summary>Forces the static constructor to run (useful before timing-sensitive code).</summary>
        public static void EnsureLoaded() { }

        // ---- lookups -----------------------------------------------------------------------------

        public static DifficultyDef Difficulty(Difficulty d) => _difficulties[MathX.Clamp((int)d, 0, 3)];
        public static AircraftDef Aircraft(string id) => id != null && _aircraftById.TryGetValue(id, out var v) ? v : null;
        public static PilotDef Pilot(string id) => id != null && _pilotById.TryGetValue(id, out var v) ? v : null;
        public static WeaponDef Weapon(string id) => id != null && _weaponById.TryGetValue(id, out var v) ? v : null;
        public static UpgradeDef Upgrade(string id) => id != null && _upgradeById.TryGetValue(id, out var v) ? v : null;
        public static EnemyDef Enemy(string id) => id != null && _enemyById.TryGetValue(id, out var v) ? v : null;
        public static BossDef Boss(string id) => id != null && _bossById.TryGetValue(id, out var v) ? v : null;
        public static WorldDef World(string id) => id != null && _worldById.TryGetValue(id, out var v) ? v : null;
        public static AchievementDef Achievement(string id) => id != null && _achievementById.TryGetValue(id, out var v) ? v : null;
        public static SkinDef Skin(string id) => id != null && _skinById.TryGetValue(id, out var v) ? v : null;
        public static ModifierDef Modifier(string id) => id != null && _modifierById.TryGetValue(id, out var v) ? v : null;
        public static ComponentDef Component(ComponentKind kind) => _components[(int)kind];

        public static BossDef BossByIndex(int index) => index >= 0 && index < _bosses.Count ? _bosses[index] : null;
        public static EnemyDef EnemyByIndex(int index) => index >= 0 && index < _enemies.Count ? _enemies[index] : null;

        // ---- registration ------------------------------------------------------------------------

        private static T Register<T>(List<T> list, Dictionary<string, T> map, string id, T def, string kind)
        {
            if (string.IsNullOrEmpty(id)) throw new InvalidOperationException(kind + " without an id");
            if (map.ContainsKey(id)) throw new InvalidOperationException("Duplicate " + kind + " id: " + id);
            list.Add(def);
            map.Add(id, def);
            return def;
        }

        private static AircraftDef Add(AircraftDef d) { d.Index = _aircraft.Count; return Register(_aircraft, _aircraftById, d.Id, d, "aircraft"); }
        private static PilotDef Add(PilotDef d) { d.Index = _pilots.Count; return Register(_pilots, _pilotById, d.Id, d, "pilot"); }
        private static WeaponDef Add(WeaponDef d) { d.Index = _weapons.Count; return Register(_weapons, _weaponById, d.Id, d, "weapon"); }
        private static UpgradeDef Add(UpgradeDef d) { d.Index = _upgrades.Count; return Register(_upgrades, _upgradeById, d.Id, d, "upgrade"); }
        private static EnemyDef Add(EnemyDef d) { d.Index = _enemies.Count; return Register(_enemies, _enemyById, d.Id, d, "enemy"); }
        private static WorldDef Add(WorldDef d) { d.Index = _worlds.Count; return Register(_worlds, _worldById, d.Id, d, "world"); }
        private static AchievementDef Add(AchievementDef d) { d.Index = _achievements.Count; return Register(_achievements, _achievementById, d.Id, d, "achievement"); }
        private static SkinDef Add(SkinDef d) { d.Index = _skins.Count; return Register(_skins, _skinById, d.Id, d, "skin"); }
        private static ModifierDef Add(ModifierDef d) { d.Index = _modifiers.Count; return Register(_modifiers, _modifierById, d.Id, d, "modifier"); }

        /// <summary>Registers a boss together with the enemy records for its body and modules.</summary>
        private static BossDef Add(BossDef b)
        {
            b.Index = _bosses.Count;
            Register(_bosses, _bossById, b.Id, b, "boss");
            b.BodyDef = Add(new EnemyDef
            {
                Id = "boss:" + b.Id, Name = b.Name, Archetype = EnemyArchetype.BossBody, Health = b.Health, Radius = b.Radius, Speed = 0f,
                Move = MoveKind.Boss, Flags = EnemyFlags.Large | EnemyFlags.FreezeImmune | EnemyFlags.PullImmune,
                Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f, MeshId = b.MeshId, Colour = b.Colour, ColourAccent = b.ColourAccent, WorldId = b.WorldId
            });
            b.ModuleDefs = new EnemyDef[b.Modules.Length];
            for (int i = 0; i < b.Modules.Length; i++)
            {
                BossModuleDef m = b.Modules[i];
                b.ModuleDefs[i] = Add(new EnemyDef
                {
                    Id = "boss:" + b.Id + ":m" + i, Name = m.Name, Archetype = EnemyArchetype.BossModule, Health = b.Health * m.HealthFraction, Radius = m.Radius,
                    Speed = 0f, Move = MoveKind.Boss, Flags = EnemyFlags.FreezeImmune | EnemyFlags.PullImmune | (m.Armour ? EnemyFlags.Armoured : EnemyFlags.None),
                    Armour = m.Armour ? 0.3f : 0f, Emitters = m.Emitters, Xp = 0, Score = 0, CoinChance = 0f, HeartChance = 0f,
                    MeshId = m.MeshId ?? (m.WeakPoint ? "module_core" : (m.Armour ? "module_armour" : "module_turret")),
                    Colour = b.ColourAccent, ColourAccent = b.ColourGlow, WorldId = b.WorldId
                });
            }
            return b;
        }

        // ---- post-processing ---------------------------------------------------------------------

        private static void Link()
        {
            // Family upgrade lists on weapons, RelevantStats on upgrades.
            for (int w = 0; w < _weapons.Count; w++)
            {
                List<string> ids = new List<string>();
                for (int i = 0; i < _upgrades.Count; i++)
                {
                    UpgradeDef u = _upgrades[i];
                    if (u.WeaponId == _weapons[w].Id && (u.Category == UpgradeCategory.Primary || u.Category == UpgradeCategory.Secondary)) ids.Add(u.Id);
                }
                _weapons[w].UpgradeIds = ids.ToArray();
            }
            for (int i = 0; i < _upgrades.Count; i++)
            {
                UpgradeDef u = _upgrades[i];
                Stat[] stats = new Stat[u.Mods.Length];
                for (int k = 0; k < stats.Length; k++) stats[k] = u.Mods[k].stat;
                u.RelevantStats = stats;
                if (u.Icon == null) u.Icon = u.Id;
            }
            for (int i = 0; i < _worlds.Count; i++)
            {
                WorldDef w = _worlds[i];
                float last = 0f;
                for (int k = 0; k < w.Timeline.Count; k++) if (w.Timeline[k].Time > last) last = w.Timeline[k].Time;
                w.Duration = last;
            }
        }

        /// <summary>
        /// Structural validation of the whole database. Returns human-readable problems (empty when the
        /// content is consistent). Run by the test-suite and by the Editor's content builder.
        /// </summary>
        public static List<string> Validate()
        {
            List<string> errors = new List<string>();
            void Check(bool ok, string message) { if (!ok) errors.Add(message); }

            for (int i = 0; i < _aircraft.Count; i++)
            {
                AircraftDef a = _aircraft[i];
                Check(a.TotalPoints == 300, a.Id + ": attribute total is " + a.TotalPoints + ", expected 300");
                WeaponDef pw = Weapon(a.PrimaryWeaponId);
                Check(pw != null && pw.Slot == WeaponSlot.Primary, a.Id + ": unknown primary weapon " + a.PrimaryWeaponId);
                Check(a.DefaultSecondaryId == null || (Weapon(a.DefaultSecondaryId) != null && Weapon(a.DefaultSecondaryId).Slot == WeaponSlot.Secondary), a.Id + ": bad default secondary");
                for (int k = 0; a.AltPrimaryIds != null && k < a.AltPrimaryIds.Length; k++)
                    Check(Weapon(a.AltPrimaryIds[k]) != null && Weapon(a.AltPrimaryIds[k]).Slot == WeaponSlot.Primary, a.Id + ": bad alternative primary " + a.AltPrimaryIds[k]);
                Check(Pilot(a.DefaultPilotId) != null, a.Id + ": unknown pilot " + a.DefaultPilotId);
                Check(a.UnlockWorldId == null || World(a.UnlockWorldId) != null, a.Id + ": unknown unlock world " + a.UnlockWorldId);
                Check(!string.IsNullOrEmpty(a.Name) && !string.IsNullOrEmpty(a.Description) && !string.IsNullOrEmpty(a.SpecialName), a.Id + ": missing text");
            }

            for (int i = 0; i < _upgrades.Count; i++)
            {
                UpgradeDef u = _upgrades[i];
                Check(!string.IsNullOrEmpty(u.Name) && !string.IsNullOrEmpty(u.Description), u.Id + ": missing name/description");
                Check(u.MaxStacks >= 1, u.Id + ": MaxStacks < 1");
                Check(u.Weight > 0f, u.Id + ": weight must be positive");
                Check(u.Category == UpgradeCategory.Consolation || u.Mods.Length > 0, u.Id + ": no effect");
                Check(u.WeaponId == null || Weapon(u.WeaponId) != null, u.Id + ": unknown weapon " + u.WeaponId);
                Check(u.NeedsWeaponId == null || Weapon(u.NeedsWeaponId) != null, u.Id + ": unknown weapon " + u.NeedsWeaponId);
                for (int k = 0; k < u.Requires.Length; k++) Check(Upgrade(u.Requires[k]) != null, u.Id + ": unknown prerequisite " + u.Requires[k]);
                for (int k = 0; k < u.Incompatible.Length; k++) Check(Upgrade(u.Incompatible[k]) != null, u.Id + ": unknown incompatibility " + u.Incompatible[k]);
                if (u.Category == UpgradeCategory.Primary || u.Category == UpgradeCategory.Evolution)
                    Check(u.WeaponId != null && Weapon(u.WeaponId) != null && Weapon(u.WeaponId).Slot == WeaponSlot.Primary, u.Id + ": primary upgrade without a primary weapon");
                if (u.Category == UpgradeCategory.Secondary || u.Category == UpgradeCategory.NewSecondary)
                    Check(u.WeaponId != null && Weapon(u.WeaponId) != null && Weapon(u.WeaponId).Slot == WeaponSlot.Secondary, u.Id + ": secondary upgrade without a secondary weapon");
                if (u.Category == UpgradeCategory.Synergy)
                    Check(u.NeedsElementA != Element.None || u.NeedsWeaponId != null, u.Id + ": synergy without requirements");
            }

            for (int i = 0; i < _weapons.Count; i++)
            {
                WeaponDef w = _weapons[i];
                if (w.Slot == WeaponSlot.Primary)
                {
                    Check(w.UpgradeIds != null && w.UpgradeIds.Length >= 5, w.Id + ": needs at least five upgrades");
                    bool evo = false;
                    for (int k = 0; k < _upgrades.Count; k++) if (_upgrades[k].Category == UpgradeCategory.Evolution && _upgrades[k].WeaponId == w.Id) evo = true;
                    Check(evo, w.Id + ": no evolution");
                    Check(WeaponFactory.CreatePrimary(w.Id) != null, w.Id + ": no implementation class");
                }
                else
                {
                    Check(w.UpgradeIds != null && w.UpgradeIds.Length >= 3, w.Id + ": needs at least three upgrades");
                    Check(WeaponFactory.CreateSecondary(w.Id) != null, w.Id + ": no implementation class");
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyDef e = _enemies[i];
                Check(e.Health > 0f && e.Radius > 0f, e.Id + ": bad health/radius");
                Check(e.Emitters.Length <= 6, e.Id + ": too many emitters");
                Check(e.SpawnOnDeathId == null || Enemy(e.SpawnOnDeathId) != null, e.Id + ": unknown SpawnOnDeathId");
                Check(e.CarrierSpawnId == null || Enemy(e.CarrierSpawnId) != null, e.Id + ": unknown CarrierSpawnId");
                for (int k = 0; k < e.Emitters.Length; k++) Check(e.Emitters[k].Pattern != null && e.Emitters[k].Interval > 0f, e.Id + ": bad emitter " + k);
            }

            for (int i = 0; i < _bosses.Count; i++)
            {
                BossDef b = _bosses[i];
                Check(World(b.WorldId) != null, b.Id + ": unknown world");
                Check(b.Phases.Length >= (b.IsFinal ? 3 : 2), b.Id + ": needs " + (b.IsFinal ? 3 : 2) + " phases, has " + b.Phases.Length);
                Check(!string.IsNullOrEmpty(b.Name) && !string.IsNullOrEmpty(b.IntroLine) && !string.IsNullOrEmpty(b.MeshId) && !string.IsNullOrEmpty(b.IntroStyle), b.Id + ": missing presentation data");
                for (int p = 0; p < b.Phases.Length; p++)
                {
                    BossPhaseDef ph = b.Phases[p];
                    Check(ph.Attacks.Length >= 2, b.Id + " phase " + p + ": needs at least two attacks");
                    bool easyOk = false;
                    for (int a = 0; a < ph.Attacks.Length; a++)
                    {
                        BossAttackDef atk = ph.Attacks[a];
                        if (atk.MinTier == 0) easyOk = true;
                        Check(atk.Telegraph >= 0.4f, b.Id + " phase " + p + " attack " + a + ": telegraph too short");
                        Check(atk.Rest >= 0.6f, b.Id + " phase " + p + " attack " + a + ": no tactical opening");
                        Check(atk.SummonEnemyId == null || Enemy(atk.SummonEnemyId) != null, b.Id + ": unknown summon " + atk.SummonEnemyId);
                        Check(atk.Patterns.Length > 0 || atk.Zones.Length > 0 || atk.SummonEnemyId != null || atk.MoveOverride.HasValue, b.Id + " phase " + p + " attack " + a + ": does nothing");
                    }
                    Check(easyOk, b.Id + " phase " + p + ": no attack available on Easy");
                }
            }

            for (int i = 0; i < _worlds.Count; i++)
            {
                WorldDef w = _worlds[i];
                BossDef mid = Boss(w.MidBossId), fin = Boss(w.FinalBossId);
                Check(mid != null && !mid.IsFinal && mid.WorldId == w.Id, w.Id + ": bad mid-boss");
                Check(fin != null && fin.IsFinal && fin.WorldId == w.Id, w.Id + ": bad final boss");
                Check(w.EnemyIds.Length >= 4, w.Id + ": needs at least four enemy types");
                for (int k = 0; k < w.EnemyIds.Length; k++) Check(Enemy(w.EnemyIds[k]) != null, w.Id + ": unknown enemy " + w.EnemyIds[k]);
                Check(w.Objectives.Length >= 3, w.Id + ": needs three objectives");
                Check(w.HostilePalette.Length >= 4, w.Id + ": needs four hostile bullet colours");
                Check(w.Hazards.Length >= 1, w.Id + ": needs a signature hazard");
                Check(w.Story.Length >= 2, w.Id + ": needs story lines");
                int mids = 0, finals = 0;
                for (int k = 0; k < w.Timeline.Count; k++)
                {
                    TimelineEvent ev = w.Timeline[k];
                    if (ev.Kind == TimelineKind.MidBoss) mids++;
                    if (ev.Kind == TimelineKind.FinalBoss) finals++;
                    if (ev.Kind == TimelineKind.Wave || ev.Kind == TimelineKind.Elite) Check(Enemy(ev.EnemyId) != null, w.Id + ": timeline references unknown enemy " + ev.EnemyId);
                    if (ev.Kind == TimelineKind.Story) Check(ev.StoryIndex >= 0 && ev.StoryIndex < w.Story.Length, w.Id + ": bad story index");
                }
                Check(mids == 1 && finals == 1, w.Id + ": timeline must contain exactly one mid-boss and one final boss");
                Check(w.UnlocksAircraftId == null || Aircraft(w.UnlocksAircraftId) != null, w.Id + ": unknown aircraft unlock");
            }
            return errors;
        }
    }
}
