using System;
using System.Collections.Generic;
using CapybaraZenForce.Sim;

namespace CapybaraZenForce.Tools
{
    /// <summary>
    /// Prints the content database as JSON (ids, names and the links between entries). The documentation
    /// tools build docs/CONTENT_MANIFEST.json from this, so the manifest can never list content that is
    /// not in the game's own database.
    /// </summary>
    internal static class Catalogue
    {
        public static int Run()
        {
            var root = new Dictionary<string, object>();
            var aircraft = new List<object>();
            foreach (AircraftDef a in Content.Aircrafts)
                aircraft.Add(new Dictionary<string, object>
                {
                    ["id"] = a.Id, ["name"] = a.Name, ["attack"] = a.Attack, ["fireRate"] = a.FireRate, ["mobility"] = a.Mobility, ["defence"] = a.Defence,
                    ["special"] = a.Special, ["total"] = a.TotalPoints, ["primary"] = a.PrimaryWeaponId, ["specialAbility"] = a.SpecialName,
                    ["unlockCost"] = a.UnlockCost, ["unlockWorld"] = a.UnlockWorldId ?? ""
                });
            root["aircraft"] = aircraft;

            var pilots = new List<object>();
            foreach (PilotDef p in Content.Pilots) pilots.Add(new Dictionary<string, object> { ["id"] = p.Id, ["name"] = p.Name });
            root["pilots"] = pilots;

            var weapons = new List<object>();
            foreach (WeaponDef w in Content.Weapons)
                weapons.Add(new Dictionary<string, object>
                {
                    ["id"] = w.Id, ["name"] = w.Name, ["slot"] = w.Slot.ToString(), ["beam"] = w.IsBeam, ["beamId"] = w.BeamId ?? "",
                    ["upgrades"] = w.UpgradeIds != null ? w.UpgradeIds.Length : 0, ["evolution"] = w.EvolutionName ?? ""
                });
            root["weapons"] = weapons;

            var upgrades = new List<object>();
            foreach (UpgradeDef u in Content.Upgrades)
                upgrades.Add(new Dictionary<string, object>
                {
                    ["id"] = u.Id, ["name"] = u.Name, ["category"] = u.Category.ToString(), ["rarity"] = u.Rarity.ToString(), ["weapon"] = u.WeaponId ?? "",
                    ["maxStacks"] = u.MaxStacks, ["mods"] = u.Mods != null ? u.Mods.Length : 0
                });
            root["upgrades"] = upgrades;

            var worlds = new List<object>();
            foreach (WorldDef w in Content.Worlds)
                worlds.Add(new Dictionary<string, object>
                {
                    ["id"] = w.Id, ["name"] = w.Name, ["midBoss"] = w.MidBossId, ["finalBoss"] = w.FinalBossId, ["enemies"] = w.EnemyIds.Length,
                    ["timelineEvents"] = w.Timeline.Count, ["objectives"] = w.Objectives.Length, ["duration"] = Math.Round(w.Duration, 1),
                    ["environment"] = w.EnvironmentId ?? "", ["music"] = w.MusicId ?? "",
                    ["skyTop"] = (long)w.SkyTop, ["skyBottom"] = (long)w.SkyBottom, ["ground"] = (long)w.Ground, ["accent"] = (long)w.Accent, ["fog"] = (long)w.Fog
                });
            root["worlds"] = worlds;

            var bosses = new List<object>();
            foreach (BossDef b in Content.Bosses)
            {
                int attacks = 0;
                foreach (BossPhaseDef ph in b.Phases) attacks += ph.Attacks.Length;
                bosses.Add(new Dictionary<string, object>
                {
                    ["id"] = b.Id, ["name"] = b.Name, ["world"] = b.WorldId, ["final"] = b.IsFinal, ["phases"] = b.Phases.Length, ["attacks"] = attacks,
                    ["modules"] = b.Modules.Length, ["health"] = b.Health
                });
            }
            root["bosses"] = bosses;

            root["enemies"] = Content.Enemies.Count;
            root["achievements"] = Content.Achievements.Count;
            root["skins"] = Content.Skins.Count;
            root["beamSkins"] = Content.BeamSkins.Count;
            root["modifiers"] = Content.Modifiers.Count;
            var rush = new List<object>();
            foreach (RushSetDef r in RushSets.All) rush.Add(new Dictionary<string, object> { ["id"] = r.Id, ["name"] = r.Name, ["bosses"] = r.BossIds != null ? r.BossIds.Length : 0 });
            root["rushSets"] = rush;
            Console.WriteLine(MiniJson.Serialize(root, true));
            return 0;
        }

        /// <summary>Every identifier the synthesiser can render, and what each world's music request resolves to.</summary>
        public static int Sounds()
        {
            var root = new Dictionary<string, object>();
            var sfx = new List<object>();
            foreach (string id in CapybaraZenForce.Sim.AudioSynth.SfxLibrary.Ids) sfx.Add(id);
            root["sfx"] = sfx;
            var music = new List<object>();
            foreach (string id in CapybaraZenForce.Sim.AudioSynth.MusicEngine.TrackIds) music.Add(id);
            root["music"] = music;
            var beams = new List<object>();
            foreach (WeaponDef w in Content.Weapons) if (!string.IsNullOrEmpty(w.BeamId)) beams.Add(w.BeamId);
            beams.Add("zen_nova");
            root["beams"] = beams;
            root["beamParts"] = new List<object> { "charge", "loop", "end" };
            var worlds = new List<object>();
            foreach (WorldDef w in Content.Worlds)
                worlds.Add(new Dictionary<string, object>
                {
                    ["id"] = w.Id, ["music"] = w.MusicId ?? "",
                    ["resolved"] = CapybaraZenForce.Sim.AudioSynth.MusicEngine.ResolveTrackId(w.MusicId)
                });
            root["worlds"] = worlds;
            Console.WriteLine(MiniJson.Serialize(root, true));
            return 0;
        }
    }
}
