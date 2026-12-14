using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Turns the simulation's <see cref="BeamView"/> segments into the layered beam quads understood by the
    /// CZF/Beam shader: one body quad (core + coloured body + halo + flowing pulses + secondary structures),
    /// one muzzle quad (orb, rotating circles, charge streaks, release flash) and one impact quad per beam,
    /// plus CPU particles (embers, shards, leaves, motes) flowing along the beam and bursting at the impact.
    ///
    /// The lifecycle (Idle → Charge → Release → Expansion → Sustain → Impact → Dissipation) is driven entirely
    /// by the stage, stage time and intensity the simulation publishes, so the picture can never disagree with
    /// the damage. The Beam Laboratory feeds this class synthetic views through the same entry points.
    /// </summary>
    public sealed class BeamRenderer
    {
        public const float Pad = 3.6f;              // must match CZF_BEAM_PAD in CzfBeam.hlsl
        public const int MaxBeams = 48;

        public readonly QuadBatch Batch;

        // ---- tuning shared with the Beam Laboratory --------------------------------------------------------------------
        public float WidthScale = 1f;
        public float ParticleDensity = 1f;
        public float CircleSpin = 1f;
        public float ImpactIntensity = 1f;
        public float MuzzleScale = 1f;

        /// <summary>Beam skin hue shift per player (0 = the weapon's own colours).</summary>
        public readonly float[] HueShift = new float[4];

        public int BeamsDrawn { get; private set; }

        private float _emitCarry;

        public BeamRenderer(Transform parent)
        {
            Batch = new QuadBatch("Beams", MaxBeams * 3, RenderKit.BatchMaterial(RenderKit.BeamShader, "Beams", FieldRenderer.QueueBeams), parent, 0f);
        }

        public void Dispose() => Batch.Dispose();

        public void Begin() { Batch.Begin(); BeamsDrawn = 0; }
        public void End() => Batch.End();

        /// <summary>Draws every beam the players published this step.</summary>
        public void Draw(GameSim sim, ParticleField particles, float dt)
        {
            Begin();
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                var beams = p.Beams;
                for (int k = 0; k < beams.Count; k++)
                {
                    BeamView v = beams[k];
                    Add(v, i, particles, dt);
                }
            }
            End();
        }

        // ---- lifecycle mapping -----------------------------------------------------------------------------------------
        private struct Life
        {
            public float body;      // 0..1 visibility of the beam body
            public float diss;      // 0..1 dissipation (break-up into strands)
            public float charge;    // 0..1 charge build-up at the muzzle
            public float fire;      // 0..1 muzzle "firing" state
            public float flash;     // 0..1 release flash
            public float width;     // width multiplier
        }

        private static Life Map(in BeamView v)
        {
            Life l; l.body = 0f; l.diss = 0f; l.charge = 0f; l.fire = 0f; l.flash = 0f; l.width = 1f;
            switch (v.stage)
            {
                case BeamStage.Charge:
                    l.charge = Mathf.Clamp01(v.intensity);
                    break;
                case BeamStage.Release:
                    // A thin, over-bright lance punches out first …
                    l.body = Mathf.Clamp01(0.35f + v.intensity);
                    l.fire = 1f; l.flash = 1f; l.width = 0.45f;
                    break;
                case BeamStage.Expansion:
                    // … then swells past its resting width and settles.
                    l.body = 1f; l.fire = 1f;
                    float k = Mathf.Clamp01((v.intensity - 0.6f) / 0.4f);
                    l.flash = 0.55f * (1f - k);
                    l.width = 0.6f + 0.75f * k - 0.35f * k * k * k;
                    break;
                case BeamStage.Sustain:
                    l.body = 1f; l.fire = 1f;
                    break;
                case BeamStage.Dissipate:
                    l.diss = 1f - Mathf.Clamp01(v.intensity);
                    l.body = 0.45f + 0.55f * Mathf.Clamp01(v.intensity);
                    l.fire = Mathf.Clamp01(v.intensity);
                    l.width = 1f - 0.25f * l.diss;
                    break;
            }
            return l;
        }

        /// <summary>Adds one beam (body + muzzle + impact). Safe to call directly from the Beam Laboratory.</summary>
        public void Add(in BeamView v, int player, ParticleField particles, float dt)
        {
            if (BeamsDrawn >= MaxBeams || v.stage == BeamStage.Idle) return;
            BeamsDrawn++;
            Life l = Map(v);
            int type = (int)v.type;
            bool sub = (v.flags & 8) != 0;                  // thin companion strand: no muzzle of its own
            float seed = player * 3.1f + v.slot * 1.37f + 0.37f;
            float hue = HueShift[player & 3];
            float hw = Mathf.Max(0.05f, v.width * 0.68f * WidthScale * l.width);
            float level = Mathf.Clamp(v.level, 1, 7);
            float evolved = (v.flags & 1) != 0 ? 1f : 0f;
            // Sub-beams and the seeking stub of Arc Lightning are published at reduced intensity: honour it.
            float strength = v.stage == BeamStage.Sustain || v.stage == BeamStage.Expansion ? Mathf.Clamp01(0.25f + v.intensity) : 1f;

            float dx = v.x1 - v.x0, dy = v.y1 - v.y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            float ux = 0f, uy = 1f;
            if (len > 1e-3f) { ux = dx / len; uy = dy / len; }

            Vector4 uv2 = new Vector4(seed, evolved, hue, CircleSpin);
            if (l.body > 0.001f && len > 0.05f)
            {
                Vector4 uv1 = new Vector4(type, level, l.body * strength, l.diss);
                Batch.AddStrip(v.x0, v.y0, v.x1, v.y1, hw * Pad, hw * 1.6f, hw * Pad, len, hw, uv1, uv2, Vector4.zero);
            }
            if (!sub)
            {
                float mr = Mathf.Max(0.3f, v.width * 0.68f * WidthScale * 4.2f) * MuzzleScale;
                Vector4 uv1 = new Vector4(type + 16f, level, 1f, 0f);
                Vector4 uv3 = new Vector4(l.charge, l.fire, l.flash, 0f);
                float e = mr * 1.5f;
                Batch.Add(v.x0, v.y0, ux * e, uy * e, -uy * e, ux * e, 1.5f, 1.5f, 0f, 0f, 0f, 0f, uv1, uv2, uv3);
            }
            if (v.hitting && l.body > 0.3f && len > 0.05f)
            {
                float ir = hw * 4f;
                Vector4 uv1 = new Vector4(type + 32f, level, 1f, 0f);
                Vector4 uv3 = new Vector4(0f, 0f, 0f, l.body * strength * ImpactIntensity);
                float e = ir * 1.2f;
                Batch.Add(v.x1, v.y1, ux * e, uy * e, -uy * e, ux * e, 1.2f, 1.2f, 0f, 0f, 0f, 0f, uv1, uv2, uv3);
            }

            if (particles != null && ParticleDensity > 0.01f && dt > 0f) EmitParticles(v, l, type, hw, len, ux, uy, particles, dt);
        }

        // ---- particles -------------------------------------------------------------------------------------------------
        private static readonly Vector4[] Body =
        {
            new Vector4(1.00f, 0.60f, 0.06f, 1f), new Vector4(0.08f, 0.66f, 1.00f, 1f), new Vector4(0.52f, 0.12f, 1.00f, 1f),
            new Vector4(0.30f, 0.72f, 1.00f, 1f), new Vector4(0.04f, 0.90f, 0.32f, 1f), new Vector4(1.00f, 0.36f, 0.03f, 1f),
            new Vector4(0.70f, 0.80f, 1.00f, 1f), new Vector4(1.00f, 0.62f, 0.10f, 1f), new Vector4(1.00f, 0.55f, 0.20f, 1f),
        };

        public static Vector4 BodyColour(int type) => Body[Mathf.Clamp(type, 0, Body.Length - 1)];

        private void EmitParticles(in BeamView v, in Life l, int type, float hw, float len, float ux, float uy, ParticleField particles, float dt)
        {
            Vector4 c = Body[Mathf.Clamp(type, 0, Body.Length - 1)];
            Vector4 hot = new Vector4(c.x * 1.6f + 0.5f, c.y * 1.6f + 0.5f, c.z * 1.6f + 0.5f, 1f);
            Vector4 cool = new Vector4(c.x * 0.8f, c.y * 0.8f, c.z * 0.8f, 0f);
            float quality = RenderKit.Quality == QualityTier.Low ? 0.35f : (RenderKit.Quality == QualityTier.Medium ? 0.7f : 1f);
            float density = ParticleDensity * quality;

            // Charging: motes drawn in towards the muzzle.
            if (l.charge > 0.02f)
            {
                _emitCarry += 40f * l.charge * density * dt;
                while (_emitCarry >= 1f)
                {
                    _emitCarry -= 1f;
                    float a = particles.Next() * 6.2831853f, r = particles.Range(0.9f, 1.6f);
                    float px = v.x0 + Mathf.Cos(a) * r, py = v.y0 + Mathf.Sin(a) * r;
                    particles.Shoot(px, py, -Mathf.Cos(a) * r * 3.2f, -Mathf.Sin(a) * r * 3.2f, 0.3f, 0.07f, 0.02f, hot, cool, ParticleKind.Spark);
                }
                return;
            }
            if (l.body < 0.4f || len < 0.3f) return;

            // Along the body: element-flavoured motes carried by the flow.
            float rate = (6f + 2.2f * len) * density * (0.5f + 0.1f * v.level);
            _emitCarry += rate * dt;
            int guard = 0;
            while (_emitCarry >= 1f && guard++ < 24)
            {
                _emitCarry -= 1f;
                float along = particles.Next() * len;
                float across = (particles.Next() - 0.5f) * 2f * hw * 1.5f;
                float px = v.x0 + ux * along - uy * across, py = v.y0 + uy * along + ux * across;
                float flow = particles.Range(3f, 7f);
                float drift = particles.Range(-1.2f, 1.2f);
                ParticleKind kind; float size = 0.06f, life = 0.45f, shape = 0f, grav = 0f;
                switch (type)
                {
                    case 0: kind = ParticleKind.Spark; size = 0.09f; break;                                  // solar embers
                    case 1: kind = ParticleKind.Spark; size = 0.10f; drift *= 3f; flow *= 0.3f; life = 0.22f; break;   // arc sparks
                    case 2: kind = ParticleKind.Dot; size = 0.07f; flow *= -0.4f; life = 0.7f; break;        // void motes drifting back
                    case 3: kind = ParticleKind.Shape; shape = 5f; size = 0.07f; flow *= 0.5f; grav = 1.2f; life = 0.7f; break; // ice shards
                    case 4: kind = ParticleKind.Shape; shape = 10f; size = 0.08f; flow *= 0.5f; life = 0.8f; break;  // leaves
                    case 5: kind = ParticleKind.Spark; size = 0.10f; drift *= 2f; grav = -1.5f; life = 0.55f; break;   // rising embers
                    case 6: kind = ParticleKind.Star; size = 0.06f; flow *= 0.2f; life = 0.35f; break;        // prism glints
                    case 7: kind = ParticleKind.Shape; shape = 17f; size = 0.10f; life = 0.6f; break;         // orange slices
                    default: kind = ParticleKind.Dot; break;
                }
                particles.Shoot(px, py, ux * flow - uy * drift, uy * flow + ux * drift, life, size, size * 0.3f, hot, cool, kind, 1.2f, grav, shape);
            }

            // Impact: a spray thrown back from the point of contact.
            if (v.hitting && particles.Next() < 22f * density * dt)
            {
                float back = Mathf.Atan2(-uy, -ux);
                particles.Burst(v.x1, v.y1, 2, 2.5f, 7f, 0.18f, 0.42f, 0.09f, 0.02f, hot, cool, ParticleKind.Spark, 3f, 0f, back, 2.6f);
            }
        }
    }
}
