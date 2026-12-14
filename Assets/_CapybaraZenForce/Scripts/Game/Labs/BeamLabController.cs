using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// The Beam Laboratory: drives the real beam renderer with synthetic beams so that every premium beam can be
    /// inspected at any level, size and stage of its life cycle, alone or eight at a time, against any background
    /// brightness and quality profile. Nothing here is a special-case renderer: it feeds the same
    /// <see cref="BeamRenderer.Add"/> the missions use.
    /// </summary>
    public sealed class BeamLabController : MonoBehaviour
    {
        public static BeamLabController Current { get; private set; }

        public static readonly string[] BeamNames =
        {
            "Solar Lance", "Arc Lightning", "Mystic Void", "Frost Ray", "Verdant Pulse", "Phoenix Inferno", "Prism Needle", "Zen Nova Cannon"
        };

        // ---- controls (all live) ---------------------------------------------------------------------------------------
        public int Beam;                        // 0..7
        public int Level = 4;                   // 1..7
        public bool Evolved;
        public float Length = 11f;              // world units
        public float Width = 0.6f;              // the simulation's beam width
        public float CoreIntensity = 1f, HaloIntensity = 1f;
        public float ParticleDensity = 1f;
        public float FlowSpeed = 1f, NoiseFrequency = 1f;
        public float CircleSpin = 1f;
        public float ChargeDuration = 0.7f;
        public float ImpactIntensity = 1f;
        public float Bloom = 1f;
        public float BackgroundBrightness = 1f;
        public float CameraAngle;               // degrees of extra pitch
        public int Count = 1;                   // simultaneous beams 1..8
        public bool AllTypes;                   // with several beams: show a different beam in every lane
        public bool Target = true;              // a training dummy at the end (impact layer)
        public bool Looping = true;             // run the full life cycle on a loop; otherwise hold the chosen stage
        public BeamStage HoldStage = BeamStage.Sustain;
        public float SustainSeconds = 2.4f;
        public int HueSkin;                     // index into Content.BeamSkins (0 = classic)

        // ---- read-outs -------------------------------------------------------------------------------------------------
        public BeamStage Stage { get; private set; } = BeamStage.Idle;
        public float StageTime { get; private set; }
        public int BeamsDrawn => _beams != null ? _beams.BeamsDrawn : 0;
        public int Quads => _beams != null ? _beams.Batch.Count : 0;
        public int ParticlesAlive => _particles != null ? _particles.Count : 0;
        public float FrameMs { get; private set; }
        public CameraRig Rig { get; private set; }

        private GameApp _app;
        private BackdropRenderer _backdrop;
        private BeamRenderer _beams;
        private ActorRenderer _actors;
        private ParticleField _particles;
        private QuadBatch _particleBatch;
        private EnemyDef _dummy;
        private const float ReleaseTime = 0.09f, ExpansionTime = 0.24f, DissipateTime = 0.4f, IdleTime = 0.45f;

        public void Initialise(GameApp app)
        {
            Current = this;
            _app = app;
            Rig = new CameraRig(CameraRig.FindOrCreate());
            _backdrop = new BackdropRenderer(transform);
            _backdrop.SetMenuStyle();
            _beams = new BeamRenderer(transform);
            _actors = new ActorRenderer(transform);
            _particles = new ParticleField(6000);
            _particleBatch = new QuadBatch("LabParticles", 6000, RenderKit.BatchMaterial(RenderKit.ShapesShader, "LabParticles", FieldRenderer.QueueParticles), transform, 0f);
            _dummy = Content.Enemies.Count > 0 ? Content.Enemies[0] : null;
            app.Audio.PlayMusic("hangar");
            app.Ui.Show("beamlab");
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            RenderKit.BeamTune = new Vector4(1f, 1f, 1f, 1f);
            PostFx.BloomScale = 1f;
            _backdrop?.Dispose();
            _beams?.Dispose();
            _actors?.Dispose();
            _particleBatch?.Dispose();
            if (_app != null) _app.ApplySettings();     // restore the player's quality profile
        }

        /// <summary>Restarts the life cycle from the charge (the "Fire" button).</summary>
        public void Fire()
        {
            Looping = true;
            Stage = BeamStage.Charge; StageTime = 0f;
        }

        public void SetQuality(int tier)
        {
            RenderKit.ApplyQuality((QualityTier)Mathf.Clamp(tier, 0, 2));
            RenderKit.GlowScale = tier == 0 ? 0.85f : 1f;
        }

        private void Update()
        {
            if (Rig == null) return;
            float dt = Time.unscaledDeltaTime;
            FrameMs = Mathf.Lerp(FrameMs, dt * 1000f, 0.1f);

            // Apply the controls.
            RenderKit.BeamTune = new Vector4(CoreIntensity, HaloIntensity, FlowSpeed, NoiseFrequency);
            _beams.ParticleDensity = ParticleDensity;
            _beams.CircleSpin = CircleSpin;
            _beams.ImpactIntensity = ImpactIntensity;
            _backdrop.Brightness = BackgroundBrightness;
            Rig.Pitch = CameraAngle;
            PostFx.BloomScale = Bloom;
            PostFx.Apply(Rig.Camera);
            BeamSkinDef skin = Content.BeamSkins.Count > 0 ? Content.BeamSkins[Mathf.Clamp(HueSkin, 0, Content.BeamSkins.Count - 1)] : null;
            for (int i = 0; i < _beams.HueShift.Length; i++) _beams.HueShift[i] = skin != null ? skin.HueShift : 0f;

            RenderKit.Tick(dt);
            Rig.Tick(dt);
            _backdrop.Tick(dt, false);
            Advance(dt);

            // Lay the beams out across the lane.
            int count = Mathf.Clamp(Count, 1, 8);
            float y0 = -Length * 0.5f - 0.5f, y1 = y0 + Length;
            float spacing = count > 1 ? Mathf.Min(1.9f, (Field.HalfW * 2f - 1.2f) / (count - 1)) : 0f;
            float intensity = StageIntensity();

            _actors.Begin();
            _beams.Begin();
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * 0.5f) * spacing;
                int type = AllTypes && count > 1 ? (Beam + i) % 8 : Beam;
                BeamView v = default(BeamView);
                v.type = (BeamType)type;
                v.stage = Stage;
                v.x0 = x; v.y0 = y0; v.x1 = x; v.y1 = y1;
                v.width = Width;
                v.intensity = intensity;
                v.stageTime = StageTime;
                v.level = Level;
                v.hitting = Target;
                v.slot = i;
                v.flags = Evolved ? 1 : 0;
                _beams.Add(v, i & 3, _particles, dt);

                if (Target && _dummy != null)
                {
                    float hit = Stage == BeamStage.Sustain || Stage == BeamStage.Expansion ? 0.25f + 0.2f * Mathf.Sin(RenderKit.Clock * 30f + i) : 0f;
                    float s = 0.55f / Mathf.Max(0.2f, _dummy.Radius);
                    _actors.DrawMesh(ActorRenderer.EnemyMesh(_dummy), ActorRenderer.Pose(x, y1 + 0.45f, -Mathf.PI * 0.5f, 0f, s), new Vector4(1f, 1f, 1f, 1f), new Vector4(Mathf.Max(0f, hit), 0f, 1f, 1f));
                }
            }
            _beams.End();
            _actors.End();

            _particles.Step(dt);
            _particleBatch.Begin();
            _particles.Draw(_particleBatch);
            _particleBatch.End();
        }

        /// <summary>The synthetic life cycle: Idle → Charge → Release → Expansion → Sustain → Dissipate → Idle.</summary>
        private void Advance(float dt)
        {
            if (!Looping)
            {
                if (Stage != HoldStage) { Stage = HoldStage; StageTime = 0f; }
                StageTime += dt;
                return;
            }
            StageTime += dt;
            switch (Stage)
            {
                case BeamStage.Idle: if (StageTime >= IdleTime) Next(BeamStage.Charge); break;
                case BeamStage.Charge: if (StageTime >= Mathf.Max(0.05f, ChargeDuration)) Next(BeamStage.Release); break;
                case BeamStage.Release: if (StageTime >= ReleaseTime) Next(BeamStage.Expansion); break;
                case BeamStage.Expansion: if (StageTime >= ExpansionTime) Next(BeamStage.Sustain); break;
                case BeamStage.Sustain: if (StageTime >= SustainSeconds) Next(BeamStage.Dissipate); break;
                default: if (StageTime >= DissipateTime) Next(BeamStage.Idle); break;
            }
        }

        private void Next(BeamStage stage)
        {
            Stage = stage; StageTime = 0f;
            if (_app == null || _app.Audio == null) return;
            if (stage == BeamStage.Charge) _app.Audio.Play(AudioManager.BeamSound((BeamType)Beam, "charge"));
            else if (stage == BeamStage.Dissipate) _app.Audio.Play(AudioManager.BeamSound((BeamType)Beam, "end"));
        }

        /// <summary>The 0..1 envelope the simulation publishes with each stage (see PrimaryWeapon beam handling).</summary>
        private float StageIntensity()
        {
            switch (Stage)
            {
                case BeamStage.Charge: return Looping ? Mathf.Clamp01(StageTime / Mathf.Max(0.05f, ChargeDuration)) : 0.5f + 0.5f * Mathf.Sin(StageTime * 2f);
                case BeamStage.Release: return Looping ? Mathf.Clamp01(StageTime / ReleaseTime) * 0.6f : 0.5f;
                case BeamStage.Expansion: return Looping ? 0.6f + 0.4f * Mathf.Clamp01(StageTime / ExpansionTime) : 0.6f + 0.4f * (0.5f + 0.5f * Mathf.Sin(StageTime * 3f));
                case BeamStage.Sustain: return 1f;
                case BeamStage.Dissipate: return Looping ? 1f - Mathf.Clamp01(StageTime / DissipateTime) : 0.5f + 0.5f * Mathf.Cos(StageTime * 2f);
                default: return 0f;
            }
        }
    }
}
