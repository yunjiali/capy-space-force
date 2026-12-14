using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>Text and screen feedback the mission view asks the HUD to show.</summary>
    public interface IMissionFeedback
    {
        /// <summary>A large centred banner (boss warning, phase change, mission complete …). Style: 0 info, 1 warning, 2 celebration.</summary>
        void Banner(string title, string subtitle, float seconds, int style);
        /// <summary>A short, unobtrusive line (story beats, objective complete, pickups).</summary>
        void Toast(string text, int style);
        /// <summary>A full-screen colour flash (already scaled by the reduced-flash setting).</summary>
        void ScreenFlash(Color colour, float strength);
    }

    /// <summary>
    /// The complete presentation of a running <see cref="GameSim"/>: backdrop, scenery, actors, bullets, beams,
    /// particles, camera and sound. The view only ever reads the simulation; it never changes it.
    /// </summary>
    public sealed partial class GameView
    {
        public readonly Transform Root;
        public readonly CameraRig Rig;
        public readonly BackdropRenderer Backdrop;
        public readonly ActorRenderer Actors;
        public readonly FieldRenderer Field2D;
        public readonly BeamRenderer Beams;

        public IMissionFeedback Feedback;
        public AudioManager Audio;
        public float FlashScale = 1f;            // 0.25 with "reduced flashes"
        public float ParticleScale = 1f;         // 0.4 with "reduced particles"
        public bool Vibration = true;

        public GameSim Sim { get; private set; }
        public ParticleField Particles => Field2D.Particles;

        private readonly BeamStage[] _beamStage = new BeamStage[4];
        private readonly BeamType[] _beamType = new BeamType[4];
        private float _exhaustCarry;
        private float _statusCarry;

        public GameView(Camera camera, int bulletCapacity = 4096, int shotCapacity = 2048, int particleCapacity = 0)
        {
            RenderKit.Initialise();
            Root = new GameObject("GameView").transform;
            Rig = new CameraRig(camera);
            PostFx.BloomScale = 1f;
            PostFx.Apply(camera);
            Backdrop = new BackdropRenderer(Root);
            Actors = new ActorRenderer(Root);
            int particles = particleCapacity > 0 ? particleCapacity : Mathf.Max(256, PresentationConfig.Active.For(RenderKit.Quality).particleCapacity);
            Field2D = new FieldRenderer(Root, bulletCapacity, shotCapacity, particles);
            Beams = new BeamRenderer(Root);
        }

        public void Dispose()
        {
            Audio?.StopAllLoops();
            Backdrop.Dispose(); Actors.Dispose(); Field2D.Dispose(); Beams.Dispose();
            if (Root != null) Object.Destroy(Root.gameObject);
        }

        /// <summary>Applies the player's presentation and accessibility settings.</summary>
        public void ApplySettings(GameSettings s)
        {
            Rig.ShakeScale = s.ReducedShake ? 0f : 1f;
            FlashScale = s.ReducedFlash ? 0.25f : 1f;
            ParticleScale = s.ReducedParticles ? 0.4f : 1f;
            Vibration = s.Vibration;
            Field2D.Particles.Budget = Mathf.RoundToInt(Field2D.Particles.Capacity * ParticleScale);
            Beams.ParticleDensity = ParticleScale;
            Field2D.AlwaysShowHitbox = s.HighContrastBullets || s.ColourBlindMode > 0;
            bool strong = s.HighContrastBullets || s.ColourBlindMode > 0;
            RenderKit.BulletStyle = new Vector4(strong ? 1.6f : 1f, strong ? 0.5f : 1f, s.HighContrastBullets ? 1f : 0f, 0f);
            Backdrop.Brightness = s.HighContrastBullets ? 0.7f : 1f;
            Field2D.EffectOpacity = s.ReducedParticles ? 0.6f : 1f;
            Field2D.ShotOpacity = s.HighContrastBullets ? 0.6f : 0.9f;
            RenderKit.Push();
        }

        /// <summary>Starts presenting a mission.</summary>
        public void Bind(GameSim sim, GameSettings settings)
        {
            Sim = sim;
            WorldDef world = sim.World;
            Backdrop.SetWorld(world);
            uint[] palette = world.HostilePalette;
            if (settings != null && settings.ColourBlindMode == 2) palette = new uint[] { 0xFF8A00, 0x0072FF, 0xFFFFFF, 0xFF4FD8 };   // orange / blue / white / magenta: safe for the common colour-vision types
            Field2D.SetHostilePalette(palette);
            Field2D.Particles.Clear();
            float scenery = PresentationConfig.Active.For(RenderKit.Quality).sceneryDensity;
            Actors.SetScenery(world.EnvironmentId, scenery);
            for (int i = 0; i < 4; i++) { _beamStage[i] = BeamStage.Idle; }
            if (settings != null) ApplySettings(settings);
            if (Audio != null)
            {
                string track = sim.Config.Mode == GameMode.Survival ? "survival" : (sim.Config.Mode == GameMode.BossRush ? "boss_rush" : world.MusicId);
                Audio.PlayMusic(track);
            }
        }

        public void SetBeamSkin(int player, float hueShift) => Beams.HueShift[player & 3] = hueShift;

        /// <summary>Renders one frame. <paramref name="dt"/> is the presentation delta (0 while paused).</summary>
        public void Render(float dt, float unscaledDt)
        {
            RenderKit.Tick(dt);
            Rig.Tick(unscaledDt);
            GameSim sim = Sim;
            if (sim == null)
            {
                Backdrop.Tick(dt, false);
                Field2D.DrawNothing();
                Beams.Begin(); Beams.End();
                return;
            }

            bool zen = false;
            for (int i = 0; i < sim.Players.Length; i++) zen |= sim.Players[i].ZenActive;
            Backdrop.Tick(dt, zen);

            Actors.Begin();
            Actors.DrawScenery(Backdrop.ScrollSpeed, dt, Backdrop.ZenBlend);
            Actors.DrawEnemies(sim);
            Actors.DrawPickups(sim);
            Actors.DrawPlayers(sim);
            Actors.End();

            Beams.Draw(sim, Field2D.Particles, dt);
            if (dt > 0f) EmitAmbient(sim, dt);
            Field2D.Draw(sim, dt);
            UpdateAudio(sim, zen);
        }

        // ---- continuous (non-event) effects ----------------------------------------------------------------------------
        private void EmitAmbient(GameSim sim, float dt)
        {
            ParticleField ps = Field2D.Particles;
            // Engine exhaust.
            _exhaustCarry += 30f * ParticleScale * dt;
            int n = (int)_exhaustCarry;
            _exhaustCarry -= n;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                if (p.Down) continue;
                Vector4 hot = RenderKit.Vec(p.Aircraft.ColourGlow, 2.2f, 1f);
                Vector4 cool = RenderKit.Vec(p.Aircraft.ColourGlow, 0.6f, 0f);
                for (int k = 0; k < n; k++)
                {
                    float side = (k & 1) == 0 ? -0.16f : 0.16f;
                    ps.Shoot(p.X + side + ps.Range(-0.03f, 0.03f), p.Y - 0.55f, ps.Range(-0.3f, 0.3f) - p.Vx * 0.1f, ps.Range(-4.5f, -2.5f), 0.22f, 0.09f, 0.02f, hot, cool, ParticleKind.Dot);
                }
                if (p.ZenActive && ps.Next() < 40f * dt)
                {
                    float a = ps.Next() * 6.2831853f;
                    ps.Shoot(p.X + Mathf.Cos(a) * 0.9f, p.Y + Mathf.Sin(a) * 0.9f, -Mathf.Sin(a) * 2f, Mathf.Cos(a) * 2f + 1f, 0.6f, 0.07f, 0.0f,
                             new Vector4(2.2f, 1.6f, 0.4f, 1f), new Vector4(1.6f, 0.9f, 0.1f, 0f), ParticleKind.Star);
                }
            }

            // Status effects on enemies: a few embers / frost flakes / sparks so that the state is visible at a glance.
            _statusCarry += dt;
            if (_statusCarry < 0.06f) return;
            _statusCarry = 0f;
            var enemies = sim.Enemies;
            int budget = 24;
            for (int i = 0; i < enemies.Count && budget > 0; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                if (e.BurnTime > 0f)
                {
                    budget--;
                    ps.Shoot(e.X + ps.Range(-e.Radius, e.Radius) * 0.7f, e.Y + ps.Range(-e.Radius, e.Radius) * 0.7f, ps.Range(-0.4f, 0.4f), ps.Range(1f, 2.4f), 0.4f, 0.1f, 0.02f,
                             new Vector4(2.2f, 0.9f, 0.15f, 1f), new Vector4(1.2f, 0.15f, 0.02f, 0f), ParticleKind.Shape, 0f, 0f, 6f);
                }
                if (e.FrozenTime > 0f && ps.Next() < 0.3f)
                {
                    budget--;
                    ps.Shoot(e.X + ps.Range(-e.Radius, e.Radius), e.Y + ps.Range(-e.Radius, e.Radius), 0f, -0.5f, 0.6f, 0.06f, 0.02f,
                             new Vector4(0.9f, 1.5f, 2.0f, 1f), new Vector4(0.5f, 0.9f, 1.4f, 0f), ParticleKind.Star);
                }
                if (e.ShockTime > 0f && ps.Next() < 0.5f)
                {
                    budget--;
                    ps.Burst(e.X, e.Y, 1, 2f, 5f, 0.1f, 0.2f, 0.12f, 0.03f, new Vector4(0.8f, 1.4f, 2.4f, 1f), new Vector4(0.2f, 0.5f, 1.6f, 0f), ParticleKind.Spark, 2f);
                }
            }
        }

        private void UpdateAudio(GameSim sim, bool zen)
        {
            if (Audio == null) return;
            // Beam charge / loop / end follow the main beam of each player.
            for (int i = 0; i < sim.Players.Length && i < 4; i++)
            {
                Player p = sim.Players[i];
                BeamStage stage = BeamStage.Idle; BeamType type = _beamType[i];
                for (int k = 0; k < p.Beams.Count; k++)
                {
                    BeamView v = p.Beams[k];
                    if ((v.flags & 8) != 0 || v.type == BeamType.DroneLaser) continue;
                    stage = v.stage; type = v.type;
                    break;
                }
                float pan = p.X / Field.HalfW;
                string key = "beam" + i;
                if (stage != _beamStage[i] || type != _beamType[i])
                {
                    if (stage == BeamStage.Charge) Audio.Play(AudioManager.BeamSound(type, "charge"), pan);
                    if (stage == BeamStage.Dissipate && _beamStage[i] != BeamStage.Idle) Audio.Play(AudioManager.BeamSound(type, "end"), pan);
                    _beamStage[i] = stage; _beamType[i] = type;
                }
                bool live = stage == BeamStage.Release || stage == BeamStage.Expansion || stage == BeamStage.Sustain;
                Audio.SetLoop(key, live ? AudioManager.BeamSound(type, "loop") : null, live && sim.Phase == SimPhase.Playing ? 1f : 0f);
            }
            Audio.SetLoop("zen", "zen_ambience_loop", zen ? 0.8f : 0f);

            float danger = sim.Bullets.Count / 350f + sim.Enemies.Count / 40f + (sim.BossActive ? 0.45f : 0f);
            Audio.SetMusicState(Mathf.Clamp01(danger), Backdrop.ZenBlend);
        }
    }
}
