using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Turns the simulation's event stream into particles, camera shake, screen flashes, sound and HUD messages.
    /// Call <see cref="HandleEvents"/> after every simulation step (before the event buffer is cleared).
    /// </summary>
    public sealed partial class GameView
    {
        private int _hitFxThisStep;

        private static readonly Vector4 White = new Vector4(2.2f, 2.2f, 2.2f, 1f);
        private static readonly Vector4 Clear = new Vector4(0f, 0f, 0f, 0f);

        private static Vector4 ElementColour(int elementFlags)
        {
            Element e = (Element)elementFlags;
            if ((e & Element.Fire) != 0) return new Vector4(2.2f, 0.8f, 0.15f, 1f);
            if ((e & Element.Frost) != 0) return new Vector4(0.7f, 1.5f, 2.2f, 1f);
            if ((e & Element.Lightning) != 0) return new Vector4(0.6f, 1.2f, 2.4f, 1f);
            if ((e & Element.Gravity) != 0) return new Vector4(1.4f, 0.5f, 2.4f, 1f);
            if ((e & Element.Bubble) != 0) return new Vector4(0.5f, 1.4f, 2.2f, 1f);
            if ((e & Element.Nature) != 0) return new Vector4(0.5f, 2.0f, 0.6f, 1f);
            if ((e & Element.Solar) != 0) return new Vector4(2.3f, 1.6f, 0.4f, 1f);
            if ((e & Element.Prism) != 0) return new Vector4(1.9f, 1.9f, 2.3f, 1f);
            return new Vector4(2.2f, 1.2f, 0.3f, 1f);
        }

        private static Vector4 Dim(Vector4 c, float k) => new Vector4(c.x * k, c.y * k, c.z * k, 0f);

        private void Flash(Color colour, float strength)
        {
            Feedback?.ScreenFlash(colour, Mathf.Clamp01(strength * FlashScale));
        }

        public void HandleEvents(GameSim sim)
        {
            EventBuffer events = sim.Events;
            ParticleField ps = Field2D.Particles;
            _hitFxThisStep = 0;
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                float pan = e.x / Field.HalfW;
                switch (e.type)
                {
                    case SimEventType.ShotFired:
                        Audio?.Play(AudioManager.ShotSound(e.i1), pan);
                        if (e.i1 >= 100) ps.Burst(e.x, e.y + 0.55f, 2, 1f, 3f, 0.08f, 0.14f, 0.09f, 0.02f, new Vector4(2.2f, 1.4f, 0.4f, 1f), Clear, ParticleKind.Spark, 2f, 0f, 1.5708f, 1.4f);
                        else { ps.Single(e.x, e.y + 0.6f, 0.2f, 0.5f, 1.3f, White, Clear, ParticleKind.Flare); Rig.Shake(0.12f); }
                        break;

                    case SimEventType.EnemyHit:
                        if (_hitFxThisStep++ < 20)
                        {
                            Vector4 c = ElementColour(e.i1);
                            ps.Burst(e.x, e.y, 2, 1.5f, 5f, 0.1f, 0.22f, 0.08f, 0.02f, c, Dim(c, 0.4f), ParticleKind.Spark, 3f);
                        }
                        if (_hitFxThisStep == 1) Audio?.Play("enemy_hit", pan, 0.7f);
                        break;

                    case SimEventType.EnemyKilled:
                    {
                        EnemyDef def = e.i0 >= 0 && e.i0 < Content.Enemies.Count ? Content.Enemies[e.i0] : null;
                        float r = def != null ? def.Radius : 0.4f;
                        bool elite = (e.i1 & 1) != 0;
                        Vector4 body = def != null ? RenderKit.Vec(def.ColourAccent, 2.0f, 1f) : new Vector4(2f, 1.2f, 0.4f, 1f);
                        int count = Mathf.RoundToInt((6f + r * 14f) * ParticleScale);
                        ps.Burst(e.x, e.y, count, 1.5f, 5f + r * 3f, 0.25f, 0.55f, 0.1f + r * 0.08f, 0.02f, body, Dim(body, 0.3f), ParticleKind.Spark, 2.4f);
                        ps.Burst(e.x, e.y, Mathf.Max(2, count / 3), 0.5f, 2.2f, 0.4f, 0.8f, 0.14f + r * 0.2f, 0.3f + r * 0.4f, new Vector4(0.6f, 0.55f, 0.6f, 0.7f), new Vector4(0.3f, 0.3f, 0.35f, 0f), ParticleKind.Smoke, 1.5f, 0f, 0f, 6.2831853f, ps.Next(), r * 0.4f);
                        ps.Single(e.x, e.y, 0.22f, r * 0.8f, r * 2.6f, White, Clear, ParticleKind.Flare);
                        ps.Single(e.x, e.y, 0.3f, r * 0.6f, r * 2.4f, body, Dim(body, 0.5f), ParticleKind.Ring, 0.3f);
                        if (elite) { ps.Single(e.x, e.y, 0.45f, r, r * 4f, new Vector4(2.2f, 1.6f, 0.4f, 1f), Clear, ParticleKind.Ring, 0.6f); Rig.Shake(0.25f); }
                        Audio?.Play(r < 0.45f ? "enemy_kill_small" : (r < 0.9f ? "enemy_kill_medium" : "enemy_kill_large"), pan);
                        break;
                    }

                    case SimEventType.Explosion:
                        Explosion(ps, e, pan);
                        break;

                    case SimEventType.PlayerHit:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(24 * ParticleScale), 2f, 8f, 0.3f, 0.6f, 0.12f, 0.02f, new Vector4(2.4f, 0.5f, 0.4f, 1f), Clear, ParticleKind.Spark, 2.5f);
                        ps.Single(e.x, e.y, 0.4f, 0.4f, 2.6f, new Vector4(2.4f, 0.6f, 0.5f, 1f), Clear, ParticleKind.Ring, 0.5f);
                        Rig.Shake(0.7f);
                        Flash(new Color(1f, 0.25f, 0.2f), 0.35f);
                        Audio?.Play("player_hit", pan);
                        Audio?.Play("capy_ouch", pan);
                        Audio?.DuckMusic(0.5f);
                        Vibrate();
                        break;

                    case SimEventType.PlayerShieldBreak:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(18 * ParticleScale), 2f, 6f, 0.3f, 0.5f, 0.1f, 0.03f, new Vector4(0.5f, 1.4f, 2.4f, 1f), Clear, ParticleKind.Shape, 2.5f, 0f, 0f, 6.2831853f, 5f);
                        ps.Single(e.x, e.y, 0.35f, 0.8f, 1.8f, new Vector4(0.5f, 1.4f, 2.4f, 1f), Clear, ParticleKind.Ring, 0.3f);
                        Rig.Shake(0.4f);
                        Audio?.Play("shield_break", pan);
                        Vibrate();
                        break;

                    case SimEventType.PlayerShieldRegen:
                        ps.Single(e.x, e.y, 0.4f, 1.6f, 0.8f, new Vector4(0.4f, 1.2f, 2.2f, 0.8f), Clear, ParticleKind.Ring, 0.15f);
                        Audio?.Play("shield_regen", pan);
                        break;

                    case SimEventType.PlayerDown:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(40 * ParticleScale), 2f, 9f, 0.5f, 1.0f, 0.14f, 0.02f, new Vector4(2.4f, 1.0f, 0.3f, 1f), Clear, ParticleKind.Spark, 2f);
                        Rig.Shake(1f);
                        Audio?.Play("player_down", pan);
                        break;

                    case SimEventType.PlayerRevived:
                        ps.Single(e.x, e.y, 0.6f, 0.3f, 2.4f, new Vector4(0.5f, 2.2f, 1.0f, 1f), Clear, ParticleKind.Ring, 0.4f);
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(20 * ParticleScale), 1f, 4f, 0.5f, 0.9f, 0.09f, 0.0f, new Vector4(0.6f, 2.2f, 1.0f, 1f), Clear, ParticleKind.Star, 1.5f);
                        Audio?.Play("player_revived", pan);
                        Audio?.Play("capy_cheer", pan);
                        break;

                    case SimEventType.Graze:
                        ps.Burst(e.x, e.y, 2, 1f, 3f, 0.15f, 0.3f, 0.06f, 0.0f, new Vector4(2.2f, 1.8f, 0.7f, 1f), Clear, ParticleKind.Star, 3f);
                        Audio?.Play("graze", pan, 0.6f);
                        break;

                    case SimEventType.PickupCollected:
                        Audio?.Play(AudioManager.PickupSound((PickupKind)e.i1), pan, 0.8f);
                        if ((PickupKind)e.i1 != PickupKind.Xp && (PickupKind)e.i1 != PickupKind.Energy)
                            ps.Single(e.x, e.y, 0.3f, 0.2f, 0.8f, new Vector4(2.2f, 1.6f, 0.5f, 1f), Clear, ParticleKind.Ring, 0.2f);
                        if ((PickupKind)e.i1 == PickupKind.Fragment) { Feedback?.Banner(sim.World.FragmentName ?? "Zen Orange Fragment", "Fragment recovered", 2.6f, 2); Flash(new Color(1f, 0.85f, 0.4f), 0.4f); }
                        break;

                    case SimEventType.LevelUp:
                        ps.Single(e.x, e.y, 0.6f, 0.4f, 3.0f, new Vector4(2.2f, 1.6f, 0.4f, 1f), Clear, ParticleKind.Ring, 0.5f);
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(24 * ParticleScale), 2f, 6f, 0.4f, 0.9f, 0.1f, 0.0f, new Vector4(2.2f, 1.7f, 0.5f, 1f), Clear, ParticleKind.Star, 2f);
                        Audio?.Play("level_up", pan);
                        break;

                    case SimEventType.UpgradeChosen:
                        Audio?.Play("upgrade_chosen", pan);
                        break;

                    case SimEventType.SynergyDiscovered:
                    {
                        UpgradeDef u = e.i1 >= 0 && e.i1 < Content.Upgrades.Count ? Content.Upgrades[e.i1] : null;
                        Feedback?.Banner(u != null ? u.Name : "Synergy", "Synergy discovered!", 2.4f, 2);
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(40 * ParticleScale), 2f, 8f, 0.6f, 1.1f, 0.12f, 0.0f, new Vector4(1.4f, 2.2f, 2.2f, 1f), Clear, ParticleKind.Star, 1.6f);
                        Audio?.Play("synergy_discovered", pan);
                        Audio?.DuckMusic();
                        break;
                    }

                    case SimEventType.WeaponEvolved:
                        Feedback?.Banner("Weapon evolved!", "Maximum power", 2.4f, 2);
                        ps.Single(e.x, e.y, 0.8f, 0.5f, 5f, new Vector4(2.4f, 2.0f, 1.0f, 1f), Clear, ParticleKind.Ring, 0.7f);
                        Flash(new Color(1f, 0.9f, 0.6f), 0.45f);
                        Rig.Shake(0.5f);
                        Audio?.Play("weapon_evolved", pan);
                        Audio?.DuckMusic();
                        break;

                    case SimEventType.ZenReady:
                        Feedback?.Toast("Zen Mode ready!", 2);
                        Audio?.Play("zen_ready", pan);
                        break;

                    case SimEventType.ZenActivated:
                        ps.Single(e.x, e.y, 0.7f, 0.5f, 9f, new Vector4(2.4f, 1.8f, 0.6f, 1f), Clear, ParticleKind.Ring, 0.6f);
                        ps.Single(e.x, e.y, 0.5f, 1f, 4f, new Vector4(2.4f, 1.9f, 0.8f, 1f), Clear, ParticleKind.Flare);
                        Flash(new Color(1f, 0.9f, 0.6f), 0.5f);
                        Audio?.Play("zen_activate", pan);
                        Audio?.Play("capy_zen", pan);
                        break;

                    case SimEventType.ZenEnded:
                        Audio?.Play("zen_end", pan);
                        break;

                    case SimEventType.ZenNovaFired:
                        Rig.Shake(0.8f);
                        Flash(new Color(1f, 0.85f, 0.5f), 0.6f);
                        break;

                    case SimEventType.BulletsPurified:
                        // a = count, b = radius: a soft golden ripple where the bullets dissolved
                        ps.Single(e.x, e.y, 0.45f, 0.3f, Mathf.Max(1.2f, e.b), new Vector4(2.0f, 1.6f, 0.6f, 0.9f), Clear, ParticleKind.Ring, 0.35f);
                        if (e.a >= 4f) Audio?.Play("bullet_purify", pan, Mathf.Clamp01(0.4f + e.a / 40f));
                        break;

                    case SimEventType.SpecialUsed:
                    {
                        AircraftDef a = e.i1 >= 0 && e.i1 < Content.Aircrafts.Count ? Content.Aircrafts[e.i1] : null;
                        if (a != null)
                        {
                            Feedback?.Toast(a.SpecialName + "!", 0);
                            Audio?.Play(AudioManager.SpecialSound(a), pan);
                            Vector4 c = RenderKit.Vec(a.ColourGlow, 2.2f, 1f);
                            ps.Single(e.x, e.y, 0.5f, 0.4f, 3.5f, c, Clear, ParticleKind.Ring, 0.5f);
                        }
                        Audio?.Play("capy_determined", pan);
                        Rig.Shake(0.3f);
                        break;
                    }

                    case SimEventType.BossWarning:
                    {
                        BossDef b = e.i0 >= 0 && e.i0 < Content.Bosses.Count ? Content.Bosses[e.i0] : null;
                        Feedback?.Banner("WARNING", b != null ? b.Name + " approaches" : "A boss approaches", Mathf.Max(2f, e.a), 1);
                        Audio?.Play("boss_warning");
                        Audio?.DuckMusic(0.8f);
                        break;
                    }

                    case SimEventType.BossIntro:
                    {
                        BossDef b = e.i0 >= 0 && e.i0 < Content.Bosses.Count ? Content.Bosses[e.i0] : null;
                        if (b != null) Feedback?.Banner(b.Name, string.IsNullOrEmpty(b.IntroLine) ? b.Title : b.IntroLine, 3f, 1);
                        Audio?.Play("boss_intro");
                        Audio?.PlayMusic(b != null && b.IsFinal ? "boss_final" : "boss");
                        Rig.Shake(0.5f);
                        break;
                    }

                    case SimEventType.BossPhase:
                    {
                        BossDef b = e.i0 >= 0 && e.i0 < Content.Bosses.Count ? Content.Bosses[e.i0] : null;
                        string line = b != null && e.i1 >= 0 && e.i1 < b.Phases.Length ? b.Phases[e.i1].TransitionLine : null;
                        if (!string.IsNullOrEmpty(line)) Feedback?.Toast(line, 1);
                        ps.Single(e.x, e.y, 0.6f, 0.5f, 6f, new Vector4(2.4f, 0.7f, 1.2f, 1f), Clear, ParticleKind.Ring, 0.6f);
                        Rig.Shake(0.6f);
                        Flash(new Color(1f, 0.6f, 0.8f), 0.3f);
                        Audio?.Play("boss_phase", pan);
                        break;
                    }

                    case SimEventType.BossTelegraph:
                        Audio?.Play("boss_telegraph", pan, 0.8f);
                        break;

                    case SimEventType.BossDefeated:
                    {
                        BossDef b = e.i0 >= 0 && e.i0 < Content.Bosses.Count ? Content.Bosses[e.i0] : null;
                        if (b != null) Feedback?.Banner(b.Name + " defeated!", string.IsNullOrEmpty(b.DefeatLine) ? "" : b.DefeatLine, 3.2f, 2);
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(90 * ParticleScale), 2f, 12f, 0.6f, 1.4f, 0.16f, 0.02f, new Vector4(2.4f, 1.6f, 0.5f, 1f), new Vector4(1.4f, 0.3f, 0.1f, 0f), ParticleKind.Spark, 1.6f);
                        ps.Single(e.x, e.y, 0.9f, 1f, 12f, White, Clear, ParticleKind.Ring, 0.8f);
                        Rig.Shake(1f);
                        Flash(Color.white, 0.6f);
                        Audio?.Play("boss_defeated");
                        Audio?.Play("capy_cheer");
                        Audio?.DuckMusic(0.9f);
                        if (sim.Config.Mode == GameMode.Campaign) Audio?.PlayMusic(sim.World.MusicId, 3f);
                        break;
                    }

                    case SimEventType.ModuleDestroyed:
                        Rig.Shake(0.45f);
                        Audio?.Play("module_destroyed", pan);
                        break;

                    case SimEventType.HazardWarning:
                        Audio?.Play("hazard_warning", pan, 0.7f);
                        break;

                    case SimEventType.HazardActive:
                        Audio?.Play("hazard_active", pan, 0.7f);
                        break;

                    case SimEventType.Story:
                    {
                        string[] story = sim.World.Story;
                        if (e.i0 >= 0 && e.i0 < story.Length) Feedback?.Toast(story[e.i0], 0);
                        break;
                    }

                    case SimEventType.AnimalRescued:
                        Feedback?.Toast("Friend rescued!", 2);
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(14 * ParticleScale), 1f, 3.5f, 0.5f, 0.9f, 0.1f, 0.02f, new Vector4(2.2f, 0.7f, 1.0f, 1f), Clear, ParticleKind.Shape, 1.5f, -1.5f, 0f, 6.2831853f, 18f);
                        Audio?.Play("capy_happy", pan);
                        break;

                    case SimEventType.ObjectiveComplete:
                    {
                        ObjectiveDef[] o = sim.World.Objectives;
                        Feedback?.Toast(e.i0 >= 0 && e.i0 < o.Length ? "Objective complete: " + o[e.i0].Text : "Objective complete!", 2);
                        Audio?.Play("objective_complete");
                        break;
                    }

                    case SimEventType.MissionComplete:
                        Audio?.Play("stinger_victory");
                        Audio?.PlayMusic("results", 2.5f);
                        break;

                    case SimEventType.MissionFailed:
                        Audio?.Play("stinger_defeat");
                        Audio?.PlayMusic("results", 2.5f);
                        break;

                    case SimEventType.ChainLightning:
                        Audio?.Play("chain_lightning", pan, 0.6f);
                        break;

                    case SimEventType.Freeze:
                        ps.Single(e.x, e.y, 0.3f, 0.3f, 1.2f, new Vector4(0.8f, 1.6f, 2.4f, 1f), Clear, ParticleKind.Ring, 0.2f);
                        Audio?.Play("freeze", pan, 0.7f);
                        break;

                    case SimEventType.Shatter:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(16 * ParticleScale), 2f, 7f, 0.3f, 0.6f, 0.1f, 0.03f, new Vector4(0.9f, 1.7f, 2.4f, 1f), Clear, ParticleKind.Shape, 2f, 3f, 0f, 6.2831853f, 5f);
                        Audio?.Play("shatter", pan);
                        break;

                    case SimEventType.SteamExplosion:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(12 * ParticleScale), 0.5f, 2.5f, 0.5f, 1.0f, 0.3f, 0.9f, new Vector4(0.9f, 0.9f, 1.0f, 0.8f), new Vector4(0.7f, 0.7f, 0.8f, 0f), ParticleKind.Smoke, 1.2f, -0.8f, 0f, 6.2831853f, ps.Next());
                        Audio?.Play("steam_burst", pan);
                        break;

                    case SimEventType.BulletReverse:
                        Feedback?.Toast("The bullets turn back!", 1);
                        Audio?.Play("bullet_reverse");
                        break;

                    case SimEventType.WaveSpawn:
                        if (e.i0 == 0 && e.a == 0f) ps.Single(e.x, e.y, 0.3f, 0.6f, 0.2f, new Vector4(1.6f, 0.6f, 2.0f, 1f), Clear, ParticleKind.Ring, 0.3f);
                        break;

                    case SimEventType.Heal:
                        ps.Burst(e.x, e.y, Mathf.RoundToInt(10 * ParticleScale), 0.5f, 2f, 0.5f, 0.9f, 0.1f, 0.02f, new Vector4(0.5f, 2.2f, 0.8f, 1f), Clear, ParticleKind.Shape, 1f, -2f, 0f, 6.2831853f, 19f);
                        Audio?.Play("heal", pan);
                        break;

                    case SimEventType.ComboMilestone:
                        Feedback?.Toast(e.i1 + " combo!", 2);
                        Audio?.Play("combo_milestone", 0f, 0.8f, 1f + Mathf.Min(e.i1, 200) / 400f);
                        break;

                    case SimEventType.CoopAbility:
                    {
                        string name;
                        switch ((CoopAbility)e.i0)
                        {
                            case CoopAbility.HarmonyBeam: name = "Harmony Beam!"; break;
                            case CoopAbility.SharedBubble: name = "Shared Bubble!"; break;
                            case CoopAbility.CrossBeam: name = "Cross Beam!"; break;
                            case CoopAbility.LightningNetwork: name = "Lightning Network!"; break;
                            case CoopAbility.CombinedZenNova: name = "Combined Zen Nova!"; break;
                            default: name = "Back in the fight!"; break;
                        }
                        Feedback?.Toast(name, 2);
                        Audio?.Play("capy_cheer");
                        break;
                    }

                    case SimEventType.Checkpoint:
                        Feedback?.Toast("Checkpoint reached", 0);
                        Audio?.Play("checkpoint");
                        break;

                    case SimEventType.ScreenShake:
                        Rig.Shake(Mathf.Clamp01(e.a));
                        break;

                    case SimEventType.Flash:
                        Flash(Color.white, e.a);
                        break;

                    case SimEventType.PlayerChilled:
                        ps.Single(e.x, e.y, 0.5f, 1.2f, 0.5f, new Vector4(0.7f, 1.5f, 2.4f, 1f), Clear, ParticleKind.Ring, 0.3f);
                        Feedback?.Toast("Chilled! Moving slowly", 1);
                        Audio?.Play("chilled", pan);
                        break;
                }
            }
        }

        private void Explosion(ParticleField ps, in SimEvent e, float pan)
        {
            float r = Mathf.Max(0.3f, e.a);
            Vector4 hot, mid; ParticleKind bits = ParticleKind.Spark; float shape = 0f; bool smoke = true;
            switch (e.i0)
            {
                case 2: hot = new Vector4(2.4f, 1.9f, 1.0f, 1f); mid = new Vector4(1.8f, 0.9f, 0.3f, 1f); break;                        // coconut / fire special
                case 3: case 12: hot = new Vector4(1.2f, 1.8f, 2.4f, 1f); mid = new Vector4(0.3f, 0.8f, 2.2f, 1f); smoke = false; break;   // lightning
                case 4: case 6: hot = new Vector4(1.8f, 0.9f, 2.4f, 1f); mid = new Vector4(0.9f, 0.2f, 1.8f, 1f); smoke = false; break;    // void collapse
                case 5: hot = new Vector4(2.2f, 2.2f, 2.4f, 1f); mid = new Vector4(1.0f, 1.4f, 1.8f, 1f); break;                           // steam
                case 7: hot = new Vector4(2.2f, 2.2f, 2.2f, 1f); mid = new Vector4(1.2f, 1.6f, 2.0f, 1f); smoke = false; break;            // shock / clear wave
                case 8: hot = new Vector4(1.2f, 2.0f, 2.4f, 1f); mid = new Vector4(0.6f, 1.2f, 2.0f, 1f); bits = ParticleKind.Shape; shape = 5f; smoke = false; break;   // ice
                case 9: hot = new Vector4(1.0f, 1.9f, 2.4f, 1f); mid = new Vector4(0.4f, 1.1f, 2.0f, 1f); bits = ParticleKind.Shape; shape = 7f; smoke = false; break;   // bubbles
                case 10: hot = new Vector4(2.4f, 2.0f, 0.8f, 1f); mid = new Vector4(2.0f, 1.0f, 1.6f, 1f); bits = ParticleKind.Star; smoke = false; break;               // stars
                case 11: hot = new Vector4(2.4f, 1.9f, 0.7f, 1f); mid = new Vector4(2.2f, 1.2f, 0.2f, 1f); smoke = false; break;           // solar flare
                case 13: hot = new Vector4(0.8f, 1.7f, 2.4f, 1f); mid = new Vector4(0.4f, 1.0f, 1.8f, 1f); smoke = false; break;           // frost mine
                case 14: hot = new Vector4(2.4f, 1.8f, 0.6f, 1f); mid = new Vector4(2.2f, 1.2f, 0.2f, 1f); bits = ParticleKind.Shape; shape = 17f; smoke = false; break; // Zen / orange
                default: hot = new Vector4(2.4f, 1.6f, 0.6f, 1f); mid = new Vector4(2.0f, 0.7f, 0.15f, 1f); break;
            }
            int count = Mathf.RoundToInt(Mathf.Clamp(8f + r * 10f, 8f, 60f) * ParticleScale);
            ps.Single(e.x, e.y, 0.18f + r * 0.03f, r * 0.5f, r * 1.3f, hot, Clear, ParticleKind.Flare);
            ps.Single(e.x, e.y, 0.3f + r * 0.04f, r * 0.3f, r * 1.05f, mid, Dim(mid, 0.4f), ParticleKind.Ring, 0.45f);
            ps.Burst(e.x, e.y, count, r * 1.5f, r * 4.5f + 2f, 0.25f, 0.6f, 0.09f + r * 0.03f, 0.02f, hot, Dim(mid, 0.5f), bits, 2.6f, 0f, 0f, 6.2831853f, shape, r * 0.2f);
            if (smoke) ps.Burst(e.x, e.y, Mathf.Max(2, count / 4), 0.3f, 1.6f, 0.5f, 1.0f, r * 0.3f, r * 0.7f, new Vector4(0.5f, 0.45f, 0.45f, 0.6f), new Vector4(0.25f, 0.25f, 0.3f, 0f), ParticleKind.Smoke, 1.4f, -0.4f, 0f, 6.2831853f, ps.Next(), r * 0.4f);
            if (r > 1.4f) Rig.Shake(Mathf.Clamp01(r * 0.12f));
            Audio?.Play(r < 0.9f ? "explosion_small" : (r < 2.2f ? "explosion_medium" : "explosion_large"), pan, 0.9f);
        }

        private void Vibrate()
        {
            if (Vibration) Platform.Current.Vibrate(0.8f, 0.12f);
        }
    }
}
