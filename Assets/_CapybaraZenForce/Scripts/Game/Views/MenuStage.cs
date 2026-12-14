using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The 3D "stage" behind the front-end screens: the calm menu sky plus one presented subject (the selected
    /// aircraft with its pilot, a pilot on their own, a boss, an enemy, or a small fleet on the title screen).
    /// Screens position the subject with <see cref="Place"/> in viewport coordinates so the layout follows the
    /// display orientation, and may let the player turn it with <see cref="Turn"/>.
    /// </summary>
    public sealed class MenuStage : MonoBehaviour
    {
        public enum Subject { None, Aircraft, Pilot, Boss, Enemy, Fleet }

        public GameApp App { get; private set; }
        public CameraRig Rig { get; private set; }
        public BackdropRenderer Backdrop { get; private set; }
        public ActorRenderer Actors { get; private set; }
        public bool Hangar { get; private set; }
        public Subject Showing { get; private set; } = Subject.None;

        /// <summary>Extra heading the player has dragged the subject to (radians); it eases back to zero when released.</summary>
        public float Turn;
        public bool HoldTurn;

        private ParticleField _particles;
        private QuadBatch _particleBatch;
        private AircraftDef _aircraft; private PilotDef _pilot; private SkinDef _skin;
        private BossDef _boss; private int _bossPhase; private bool _locked;
        private EnemyDef _enemy;
        private Vector2 _anchor = new Vector2(0.5f, 0.6f), _anchorNow = new Vector2(0.5f, 0.6f);
        private float _size = 0.3f, _sizeNow = 0.3f;
        private float _appear, _exhaust, _t;
        private static readonly Vector4 White = new Vector4(1f, 1f, 1f, 1f);

        public void Initialise(GameApp app, bool hangar)
        {
            App = app;
            Hangar = hangar;
            Rig = new CameraRig(CameraRig.FindOrCreate());
            PostFx.BloomScale = 1f;
            PostFx.Apply(Rig.Camera);
            Backdrop = new BackdropRenderer(transform);
            Backdrop.SetMenuStyle();
            if (hangar) Backdrop.SetPalette(0x141C3C, 0x2B2350, 0x0E1430, 0xFFB03D, 0x3C3470);
            Backdrop.Brightness = hangar ? 0.85f : 1f;
            Actors = new ActorRenderer(transform);
            int capacity = Mathf.Max(64, PresentationConfig.Active.For(RenderKit.Quality).stageParticles);
            _particles = new ParticleField(capacity);
            _particleBatch = new QuadBatch("StageParticles", capacity, RenderKit.BatchMaterial(RenderKit.ShapesShader, "StageParticles", FieldRenderer.QueueParticles), transform, 0f);
            app.Ui.Stage = this;
            if (app.Input != null) app.Input.ScreenToWorld = null;
        }

        private void OnDestroy()
        {
            if (App != null && App.Ui != null && App.Ui.Stage == this) App.Ui.Stage = null;
            Backdrop?.Dispose();
            Actors?.Dispose();
            _particleBatch?.Dispose();
        }

        // ---- what to show ----------------------------------------------------------------------------------------------
        public void ShowAircraft(AircraftDef aircraft, PilotDef pilot, SkinDef skin)
        {
            if (aircraft == null) { Hide(); return; }
            if (Showing != Subject.Aircraft || _aircraft != aircraft || _skin != skin) _appear = 0f;
            Showing = Subject.Aircraft; _aircraft = aircraft; _pilot = pilot; _skin = skin;
        }

        /// <summary>The aircraft and pilot the profile has selected for player one.</summary>
        public void ShowSelected(int player = 0)
        {
            Profile p = App.Profile;
            AircraftDef a = Content.Aircraft(p.SelectedAircraft[player]) ?? Content.Aircrafts[0];
            PilotDef pilot = Content.Pilot(p.SelectedPilot[player]) ?? Content.Pilots[0];
            p.SelectedSkin.TryGetValue(a.Id, out string skinId);
            ShowAircraft(a, pilot, Content.Skin(skinId));
        }

        public void ShowPilot(PilotDef pilot)
        {
            if (pilot == null) { Hide(); return; }
            if (Showing != Subject.Pilot || _pilot != pilot) _appear = 0f;
            Showing = Subject.Pilot; _pilot = pilot;
        }

        /// <summary>A boss; <paramref name="locked"/> shows it as a dark silhouette (not yet met).</summary>
        public void ShowBoss(BossDef boss, int phase = 0, bool locked = false)
        {
            if (boss == null) { Hide(); return; }
            if (Showing != Subject.Boss || _boss != boss || _bossPhase != phase) _appear = 0f;
            Showing = Subject.Boss; _boss = boss; _bossPhase = Mathf.Clamp(phase, 0, Mathf.Max(0, boss.Phases.Length - 1)); _locked = locked;
        }

        public void ShowEnemy(EnemyDef enemy)
        {
            if (enemy == null) { Hide(); return; }
            if (Showing != Subject.Enemy || _enemy != enemy) _appear = 0f;
            Showing = Subject.Enemy; _enemy = enemy;
        }

        /// <summary>Title screen: the selected aircraft leading two wingmen.</summary>
        public void ShowFleet()
        {
            if (Showing != Subject.Fleet) _appear = 0f;
            Showing = Subject.Fleet;
            Profile p = App.Profile;
            _aircraft = Content.Aircraft(p.SelectedAircraft[0]) ?? Content.Aircrafts[0];
            _pilot = Content.Pilot(p.SelectedPilot[0]) ?? Content.Pilots[0];
            p.SelectedSkin.TryGetValue(_aircraft.Id, out string skinId);
            _skin = Content.Skin(skinId);
        }

        public void Hide() { Showing = Subject.None; }

        /// <summary>Where the subject sits (viewport 0..1) and how big it is (radius as a fraction of the shorter half-extent).</summary>
        public void Place(float viewportX, float viewportY, float size, bool snap = false)
        {
            _anchor = new Vector2(viewportX, viewportY);
            _size = size;
            if (snap) { _anchorNow = _anchor; _sizeNow = _size; }
        }

        // ---- frame -----------------------------------------------------------------------------------------------------
        private void Update()
        {
            if (Rig == null) return;
            float dt = Time.unscaledDeltaTime;
            _t += dt;
            RenderKit.Tick(dt);
            Rig.Tick(dt);
            Backdrop.Tick(dt, false);

            float ease = 1f - Mathf.Exp(-8f * dt);
            _anchorNow = Vector2.Lerp(_anchorNow, _anchor, ease);
            _sizeNow = Mathf.Lerp(_sizeNow, _size, ease);
            _appear = Mathf.MoveTowards(_appear, 1f, dt * 3.5f);
            if (!HoldTurn) Turn = Mathf.Lerp(Turn, 0f, 1f - Mathf.Exp(-1.5f * dt));

            Vector2 half = Rig.HalfExtents;
            float x = (_anchorNow.x * 2f - 1f) * half.x + Rig.Centre.x;
            float y = (_anchorNow.y * 2f - 1f) * half.y + Rig.Centre.y;
            float radius = Mathf.Min(half.x, half.y) * _sizeNow;
            float pop = 0.7f + 0.3f * Smooth(_appear);
            float bob = Mathf.Sin(_t * 1.3f) * 0.08f * radius;

            Actors.Begin();
            switch (Showing)
            {
                case Subject.Aircraft:
                {
                    float s = radius / 0.7f * pop;          // aircraft models are fitted to a 0.7 radius
                    float heading = Mathf.PI * 0.5f + Turn + Mathf.Sin(_t * 0.6f) * 0.10f;
                    float roll = Mathf.Sin(_t * 0.9f) * 14f - Turn * 20f;
                    Actors.DrawAircraft(_aircraft, _pilot, _skin, ActorRenderer.Pose(x, y + bob, heading, roll, s), White, new Vector4(0f, 0f, 1f, 1.1f));
                    Exhaust(x, y + bob, s, _aircraft.ColourGlow, dt, 1f);
                    break;
                }
                case Subject.Fleet:
                {
                    float s = radius / 0.7f * pop;
                    float weave = Mathf.Sin(_t * 0.7f);
                    Actors.DrawAircraft(_aircraft, _pilot, _skin, ActorRenderer.Pose(x + weave * radius * 0.25f, y + bob, Mathf.PI * 0.5f, -weave * 16f, s), White, new Vector4(0f, 0f, 1f, 1.1f));
                    Exhaust(x + weave * radius * 0.25f, y + bob, s, _aircraft.ColourGlow, dt, 1f);
                    int count = Content.Aircrafts.Count;
                    for (int i = 0; i < 2; i++)
                    {
                        AircraftDef wing = Content.Aircrafts[(_aircraft.Index + 1 + i * 5) % count];
                        PilotDef wp = Content.Pilots[(i + 1) % Content.Pilots.Count];
                        float side = i == 0 ? -1f : 1f;
                        float w2 = Mathf.Sin(_t * 0.7f - 0.9f - i * 0.5f);
                        float wx = x + side * radius * 1.7f + w2 * radius * 0.2f, wy = y - radius * 1.5f - bob;
                        Actors.DrawAircraft(wing, wp, null, ActorRenderer.Pose(wx, wy, Mathf.PI * 0.5f, -w2 * 14f, s * 0.72f), White, new Vector4(0f, 0f, 1f, 1f));
                        Exhaust(wx, wy, s * 0.72f, wing.ColourGlow, dt, 0.5f);
                    }
                    break;
                }
                case Subject.Pilot:
                {
                    float s = radius * pop;                  // pilot models are fitted to a unit radius
                    float heading = Mathf.PI * 0.5f + Turn + Mathf.Sin(_t * 0.8f) * 0.18f;
                    Actors.DrawMesh(ActorRenderer.PilotMesh(_pilot), ActorRenderer.Pose(x, y + bob, heading, Mathf.Sin(_t * 1.1f) * 6f, s), White, new Vector4(0f, 0f, 1f, 1f));
                    break;
                }
                case Subject.Boss:
                {
                    float fit = Mathf.Max(0.5f, _boss.Radius);
                    float s = radius / fit * pop * 0.8f;
                    float heading = -Mathf.PI * 0.5f + Turn + Mathf.Sin(_t * 0.5f) * 0.08f;       // bosses face down the lane
                    Vector4 tint = _locked ? new Vector4(0.05f, 0.05f, 0.09f, 1f) : White;
                    Vector4 fx = new Vector4(0f, 0f, 1f, _locked ? 0f : 1.2f);
                    Matrix4x4 pose = ActorRenderer.Pose(x, y + bob, heading, Mathf.Sin(_t * 0.8f) * 4f, s * _boss.Phases[_bossPhase].Scale);
                    Actors.DrawMesh(ActorRenderer.BossMesh(_boss, _bossPhase), pose, tint, fx);
                    for (int i = 0; i < _boss.Modules.Length; i++)
                    {
                        BossModuleDef m = _boss.Modules[i];
                        Matrix4x4 mp = ActorRenderer.Pose(x + m.OffsetX * s, y + bob + m.OffsetY * s, heading, 0f, s);
                        Actors.DrawMesh(ActorRenderer.ModuleMesh(_boss, i), mp, tint, fx);
                    }
                    break;
                }
                case Subject.Enemy:
                {
                    float fit = Mathf.Max(0.2f, _enemy.Radius);
                    float s = radius / fit * pop * 0.7f;
                    float heading = -Mathf.PI * 0.5f + Turn + Mathf.Sin(_t * 0.7f) * 0.15f;
                    Actors.DrawMesh(ActorRenderer.EnemyMesh(_enemy), ActorRenderer.Pose(x, y + bob, heading, Mathf.Sin(_t) * 8f, s), White, new Vector4(0f, 0f, 1f, 1f));
                    break;
                }
            }
            Actors.End();

            _particles.Step(dt);
            _particleBatch.Begin();
            _particles.Draw(_particleBatch);
            _particleBatch.End();
        }

        private void Exhaust(float x, float y, float scale, uint glow, float dt, float amount)
        {
            _exhaust += 40f * amount * dt;
            int n = (int)_exhaust;
            _exhaust -= n;
            Vector4 hot = RenderKit.Vec(glow, 2.2f, 1f), cool = RenderKit.Vec(glow, 0.5f, 0f);
            for (int i = 0; i < n; i++)
            {
                float side = (i & 1) == 0 ? -0.16f : 0.16f;
                _particles.Shoot(x + (side + _particles.Range(-0.03f, 0.03f)) * scale, y - 0.55f * scale, _particles.Range(-0.3f, 0.3f) * scale, _particles.Range(-4.5f, -2.5f) * scale,
                                 0.3f, 0.09f * scale, 0.02f * scale, hot, cool, ParticleKind.Dot);
            }
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);
    }
}
