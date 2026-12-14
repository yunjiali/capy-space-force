using CapybaraZenForce.Sim;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Draws every flat (non-mesh) combat element straight from the simulation state: hostile bullets, friendly
    /// shots, pickups, zones, hostile lasers, arcs and the small player overlays (hitbox, shield, graze ring).
    ///
    /// The simulation owns thousands of plain structs; this class turns them into a handful of dynamic quad
    /// meshes once per rendered frame. Nothing here allocates after construction.
    ///
    /// Layer order (render queue): ground zones 1990 → models 2000 → pickups 3000 → friendly shots 3010 →
    /// particles 3015 → beams 3030 → lasers and arcs 3035 → hostile bullets 3050 → player hitbox 3060.
    /// Hostile bullets are always the top combat layer so that no effect can hide them.
    /// </summary>
    public sealed class FieldRenderer
    {
        public const int QueueZones = 1990, QueuePickups = 3000, QueueShots = 3010, QueueParticles = 3015, QueueBeams = 3030,
                         QueueLasers = 3035, QueueBullets = 3050, QueueOverlay = 3060;

        public readonly QuadBatch Zones, Pickups, Shots, ParticleBatch, Lasers, Bullets, Overlay;
        public readonly ParticleField Particles;

        /// <summary>0..1 opacity of the players' own projectiles (accessibility setting).</summary>
        public float ShotOpacity = 0.9f;
        /// <summary>0..1 strength of decorative overlays such as friendly zones (accessibility: "reduce effects").</summary>
        public float EffectOpacity = 1f;
        public bool AlwaysShowHitbox;

        private readonly Vector4[] _hostile = new Vector4[4];
        private static readonly Vector4 Zero = Vector4.zero;

        public FieldRenderer(Transform parent, int bulletCapacity, int shotCapacity, int particleCapacity)
        {
            Shader s = RenderKit.ShapesShader;
            Zones = new QuadBatch("Zones", 128, RenderKit.BatchMaterial(s, "Zones", QueueZones), parent, 0f);
            Pickups = new QuadBatch("Pickups", 1600, RenderKit.BatchMaterial(s, "Pickups", QueuePickups), parent, 0f);
            Shots = new QuadBatch("Shots", shotCapacity, RenderKit.BatchMaterial(s, "Shots", QueueShots), parent, 0f);
            ParticleBatch = new QuadBatch("Particles", particleCapacity, RenderKit.BatchMaterial(s, "Particles", QueueParticles), parent, 0f);
            Lasers = new QuadBatch("LasersAndArcs", 256, RenderKit.BatchMaterial(s, "Lasers", QueueLasers), parent, 0f);
            Bullets = new QuadBatch("Bullets", bulletCapacity, RenderKit.BatchMaterial(s, "Bullets", QueueBullets), parent, 0f);
            Overlay = new QuadBatch("Overlay", 64, RenderKit.BatchMaterial(s, "Overlay", QueueOverlay), parent, 0f);
            Particles = new ParticleField(particleCapacity);
            SetHostilePalette(null);
        }

        public void Dispose()
        {
            Zones.Dispose(); Pickups.Dispose(); Shots.Dispose(); ParticleBatch.Dispose(); Lasers.Dispose(); Bullets.Dispose(); Overlay.Dispose();
        }

        public void SetVisible(bool visible)
        {
            Zones.Go.SetActive(visible); Pickups.Go.SetActive(visible); Shots.Go.SetActive(visible); ParticleBatch.Go.SetActive(visible);
            Lasers.Go.SetActive(visible); Bullets.Go.SetActive(visible); Overlay.Go.SetActive(visible);
        }

        /// <summary>Hostile bullet colours come from the world; the shape still carries the gameplay meaning.</summary>
        public void SetHostilePalette(uint[] palette)
        {
            uint[] fallback = { 0xFF3D81, 0xB04DFF, 0x35D6FF, 0xF2F2F2 };
            for (int i = 0; i < 4; i++)
            {
                uint hex = palette != null && palette.Length > i ? palette[i] : fallback[i];
                _hostile[i] = RenderKit.Vec(hex, 1f);
            }
        }

        public Vector4 HostileColour(int palette) => _hostile[palette & 3];

        // =================================================================================================================

        /// <summary>Rebuilds every batch from the simulation. Call once per rendered frame.</summary>
        public void Draw(GameSim sim, float particleDt)
        {
            DrawZones(sim);
            DrawPickups(sim);
            DrawShots(sim);
            Particles.Step(particleDt);
            ParticleBatch.Begin();
            Particles.Draw(ParticleBatch);
            ParticleBatch.End();
            DrawLasersAndArcs(sim);
            DrawBullets(sim);
            DrawOverlay(sim);
        }

        /// <summary>Clears every batch (used when a mission ends or the view is hidden).</summary>
        public void DrawNothing()
        {
            Zones.Begin(); Zones.End(); Pickups.Begin(); Pickups.End(); Shots.Begin(); Shots.End(); ParticleBatch.Begin(); ParticleBatch.End();
            Lasers.Begin(); Lasers.End(); Bullets.Begin(); Bullets.End(); Overlay.Begin(); Overlay.End();
        }

        // ---- hostile bullets --------------------------------------------------------------------------------------------
        private void DrawBullets(GameSim sim)
        {
            Bullets.Begin();
            EnemyBullet[] items = sim.Bullets.Items;
            int n = sim.Bullets.Count;
            for (int i = 0; i < n; i++)
            {
                ref EnemyBullet b = ref items[i];
                // The drawn shape is ~1.5 × the hitbox: generous to the player, as bullet-hell convention expects.
                float r = b.radius * 1.8f;
                float appear = b.age < 0.12f ? b.age / 0.12f : 1f;
                r *= 1.6f - 0.6f * appear;
                Vector4 col = _hostile[b.palette & 3];
                col.w = appear;
                if (b.delay > 0f) col.w *= 0.55f + 0.35f * Mathf.Sin(b.age * 22f);       // hanging shots shimmer until they release
                Vector4 extra = new Vector4((b.id & 63) * 0.37f, 0f, 0f, 0f);
                Bullets.AddSprite(b.x, b.y, r, b.dirX, b.dirY, (float)b.shape, 0f, col, Zero, extra);
            }
            Bullets.End();
        }

        // ---- friendly shots ---------------------------------------------------------------------------------------------
        private struct ShotLook
        {
            public float shape, scale, min;
            public Vector4 a, b;
            public ShotLook(int shape, float scale, float min, uint a, uint b, float glow = 1.6f)
            {
                this.shape = 64f + shape; this.scale = scale; this.min = min;
                this.a = RenderKit.Vec(a, 1.25f, 1f); this.b = RenderKit.Vec(b, glow, 1f);
            }
        }

        private static ShotLook[] _shotLooks;

        private static void BuildShotLooks()
        {
            var t = new ShotLook[32];
            for (int i = 0; i < t.Length; i++) t[i] = new ShotLook(0, 2.2f, 0.12f, 0xFFB03D, 0xFF7A1E);
            t[(int)ShotKind.OrangePellet] = new ShotLook(12, 2.6f, 0.16f, 0xFFA02E, 0xFF6A00);
            t[(int)ShotKind.OrangeSlice] = new ShotLook(17, 2.2f, 0.20f, 0xFFB84D, 0xFF7A00);
            t[(int)ShotKind.PulpShot] = new ShotLook(0, 2.0f, 0.11f, 0xFFD06A, 0xFF8A1E);
            t[(int)ShotKind.BambooNeedle] = new ShotLook(1, 3.2f, 0.22f, 0xA6F06A, 0x3FD060);
            t[(int)ShotKind.BambooSplinter] = new ShotLook(1, 2.6f, 0.14f, 0xC6F58A, 0x55D070);
            t[(int)ShotKind.BambooJavelin] = new ShotLook(13, 2.8f, 0.30f, 0x7FE070, 0x2FC060);
            t[(int)ShotKind.Coconut] = new ShotLook(0, 1.7f, 0.24f, 0xC08A55, 0xFFD9A0, 1.0f);
            t[(int)ShotKind.MiniCoconut] = new ShotLook(0, 1.7f, 0.14f, 0xC89A66, 0xFFD9A0, 1.0f);
            t[(int)ShotKind.BubbleShot] = new ShotLook(7, 1.6f, 0.20f, 0x7FDCFF, 0x4FB8FF, 1.2f);
            t[(int)ShotKind.MiniBubble] = new ShotLook(7, 1.6f, 0.12f, 0x9FE6FF, 0x4FB8FF, 1.2f);
            t[(int)ShotKind.TidalBubble] = new ShotLook(7, 1.5f, 0.34f, 0x6FD0FF, 0x3FA0FF, 1.2f);
            t[(int)ShotKind.StarShot] = new ShotLook(3, 2.2f, 0.20f, 0xFFE66A, 0xFFB020);
            t[(int)ShotKind.WishStar] = new ShotLook(3, 2.2f, 0.28f, 0xFFF4B0, 0xFF9AD0);
            t[(int)ShotKind.Missile] = new ShotLook(13, 2.6f, 0.22f, 0xFF7A5A, 0xFFB040);
            t[(int)ShotKind.MicroMissile] = new ShotLook(13, 2.4f, 0.15f, 0xFF9A6A, 0xFFB040);
            t[(int)ShotKind.Meteor] = new ShotLook(6, 2.0f, 0.34f, 0xFF8A3D, 0xFF4A1E, 2.0f);
            t[(int)ShotKind.DroneShot] = new ShotLook(12, 2.4f, 0.12f, 0x8AF4FF, 0x30C8FF);
            t[(int)ShotKind.DroneLaser] = new ShotLook(1, 3.0f, 0.16f, 0x8AF4FF, 0x30C8FF);
            t[(int)ShotKind.IceCrystal] = new ShotLook(5, 2.4f, 0.20f, 0xB8F0FF, 0x5FC8FF);
            t[(int)ShotKind.IceShard] = new ShotLook(5, 2.4f, 0.13f, 0xD0F6FF, 0x5FC8FF);
            t[(int)ShotKind.Seed] = new ShotLook(10, 2.4f, 0.16f, 0xA8F070, 0x40C850);
            t[(int)ShotKind.Ember] = new ShotLook(6, 2.2f, 0.16f, 0xFFA84D, 0xFF5A1E, 2.0f);
            t[(int)ShotKind.BallLightning] = new ShotLook(0, 2.0f, 0.24f, 0xA8DCFF, 0x4F8CFF, 2.2f);
            t[(int)ShotKind.StarBomb] = new ShotLook(3, 2.0f, 0.30f, 0xFFD85A, 0xFF8A20, 1.8f);
            t[(int)ShotKind.OrangeNovaShot] = new ShotLook(0, 2.2f, 0.18f, 0xFFB84D, 0xFF7A00, 2.0f);
            t[(int)ShotKind.PhoenixWave] = new ShotLook(17, 2.2f, 0.40f, 0xFF8A3D, 0xFF3A1E, 2.2f);
            t[(int)ShotKind.CelestialOrange] = new ShotLook(0, 1.8f, 0.34f, 0xFFC84D, 0xFFF0A0, 2.2f);
            t[(int)ShotKind.SunRay] = new ShotLook(1, 3.2f, 0.22f, 0xFFE89A, 0xFFB020, 2.0f);
            t[(int)ShotKind.PrismRay] = new ShotLook(1, 3.2f, 0.22f, 0xFFFFFF, 0xA0C8FF, 2.0f);
            t[(int)ShotKind.Sparkle] = new ShotLook(16, 2.4f, 0.14f, 0xFFF6CC, 0xFFD060);
            t[(int)ShotKind.FrostMine] = new ShotLook(14, 1.8f, 0.24f, 0xB0ECFF, 0x5FC8FF, 1.2f);
            _shotLooks = t;
        }

        private void DrawShots(GameSim sim)
        {
            if (_shotLooks == null) BuildShotLooks();
            Shots.Begin();
            PlayerShot[] items = sim.Shots.Items;
            int n = sim.Shots.Count;
            Vector4 opacity = new Vector4(ShotOpacity, 0f, 0f, 0f);
            for (int i = 0; i < n; i++)
            {
                ref PlayerShot s = ref items[i];
                ref ShotLook look = ref _shotLooks[(int)s.kind & 31];
                float r = s.radius * look.scale;
                if (r < look.min) r = look.min;
                float dx = s.dirX, dy = s.dirY;
                if (dx == 0f && dy == 0f) dy = 1f;
                Shots.AddSprite(s.x, s.y, r, dx, dy, look.shape, 0f, look.a, look.b, opacity);
            }
            Shots.End();
        }

        // ---- pickups ----------------------------------------------------------------------------------------------------
        private static readonly Vector4 PickXp = new Vector4(1.6f, 0.55f, 0.05f, 1f);
        private static readonly Vector4 PickGold = new Vector4(1.7f, 1.0f, 0.12f, 1f);
        private static readonly Vector4 PickHeart = new Vector4(1.7f, 0.18f, 0.35f, 1f);
        private static readonly Vector4 PickShield = new Vector4(0.25f, 0.9f, 1.8f, 1f);
        private static readonly Vector4 PickZen = new Vector4(2.2f, 1.3f, 0.2f, 1f);
        private static readonly Vector4 PickMagnet = new Vector4(1.4f, 0.3f, 1.6f, 1f);
        private static readonly Vector4 PickAnimal = new Vector4(0.5f, 1.6f, 0.5f, 1f);
        private static readonly Vector4 PickEnergy = new Vector4(0.6f, 1.5f, 1.8f, 1f);
        private static readonly Vector4 PickBomb = new Vector4(1.8f, 0.5f, 0.2f, 1f);
        private static readonly Vector4 PickSugar = new Vector4(1.8f, 0.6f, 1.4f, 1f);
        private static readonly Vector4 PickFragment = new Vector4(2.0f, 1.6f, 0.6f, 1f);
        private static readonly Vector4 White = new Vector4(1f, 1f, 1f, 1f);

        private void DrawPickups(GameSim sim)
        {
            Pickups.Begin();
            Pickup[] items = sim.Pickups.Items;
            int n = sim.Pickups.Count;
            float t = RenderKit.Clock;
            for (int i = 0; i < n; i++)
            {
                ref Pickup p = ref items[i];
                float bob = Mathf.Sin(t * 5f + i * 1.7f);
                float pop = p.age < 0.18f ? p.age / 0.18f : 1f;
                // Pickups blink for their last two seconds so that nobody loses one unexpectedly.
                float left = p.life - p.age;
                float blink = left < 2f && p.life > 0f ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(left * 9f)) : 1f;
                float rot = 1.5708f + bob * 0.15f;
                float cx = Mathf.Cos(rot), sy = Mathf.Sin(rot);
                Vector4 c; float size; float shape; ParticleKind kind = ParticleKind.Shape; bool halo = false;
                switch (p.kind)
                {
                    case PickupKind.Xp: c = PickXp; size = 0.13f; shape = 0f; break;
                    case PickupKind.XpBig: c = PickGold; size = 0.24f; shape = 3f; halo = true; break;
                    case PickupKind.Coin: c = PickGold; size = 0.17f; shape = 14f; break;
                    case PickupKind.Heart: c = PickHeart; size = 0.26f; shape = 18f; halo = true; break;
                    case PickupKind.ShieldCell: c = PickShield; size = 0.24f; shape = 14f; halo = true; break;
                    case PickupKind.ZenOrange: c = PickZen; size = 0.28f; shape = 0f; halo = true; break;
                    case PickupKind.Magnet: c = PickMagnet; size = 0.26f; shape = 17f; halo = true; break;
                    case PickupKind.Animal: c = PickAnimal; size = 0.30f; shape = 18f; halo = true; break;
                    case PickupKind.Energy: c = PickEnergy; size = 0.11f; shape = 16f; break;
                    case PickupKind.Bomb: c = PickBomb; size = 0.26f; shape = 3f; halo = true; break;
                    case PickupKind.SugarRush: c = PickSugar; size = 0.24f; shape = 3f; halo = true; break;
                    default: c = PickFragment; size = 0.42f; shape = 2f; halo = true; break;
                }
                size *= pop * (1f + 0.08f * bob);
                c.w = blink;
                if (halo)
                {
                    Vector4 h = c * 0.55f; h.w = blink;
                    Pickups.AddSprite(p.x, p.y, size * 2.6f, Mathf.Cos(t * 1.3f + i), Mathf.Sin(t * 1.3f + i), 128f + (float)ParticleKind.Flare, 0f, h, Zero, Zero);
                }
                Pickups.AddSprite(p.x, p.y, size * 1.25f, cx, sy, 128f + (float)kind, shape, c, Zero, Zero);
                if (p.kind == PickupKind.Xp || p.kind == PickupKind.Coin)
                {
                    Vector4 g = White; g.w = 0.8f * blink;
                    Pickups.AddSprite(p.x - size * 0.25f, p.y + size * 0.3f, size * 0.45f, 1f, 0f, 128f, 0f, g, Zero, Zero);
                }
            }
            Pickups.End();
        }

        // ---- zones ------------------------------------------------------------------------------------------------------
        private static readonly Vector4[] FriendlyZoneColours =
        {
            new Vector4(0.4f, 0.8f, 1.0f, 1f),   // BubbleDome
            new Vector4(0.4f, 1.0f, 0.5f, 1f),   // Sanctuary
            new Vector4(0.3f, 0.7f, 1.0f, 1f),   // SplashPool
            new Vector4(0.6f, 0.9f, 1.0f, 1f),   // FrostField
            new Vector4(1.0f, 0.6f, 0.8f, 1f),   // BloomFlower
            new Vector4(0.7f, 0.3f, 1.0f, 1f),   // Singularity
            new Vector4(0.7f, 0.3f, 1.0f, 1f),   // VoidOrb
            new Vector4(1.0f, 1.0f, 1.0f, 1f),   // FractureLine
            new Vector4(0.4f, 0.9f, 0.3f, 1f),   // StalkPatch
            new Vector4(1.0f, 0.5f, 0.1f, 1f),   // BurnGround
            new Vector4(0.5f, 0.8f, 1.0f, 1f),   // ElectricField
            new Vector4(0.5f, 0.9f, 1.0f, 1f),   // HealingRain
            new Vector4(1.0f, 0.85f, 0.3f, 1f),  // SolarFlower
            new Vector4(0.5f, 0.8f, 1.0f, 1f),   // DroneLink
        };

        private void DrawZones(GameSim sim)
        {
            Zones.Begin();
            var items = sim.Zones.Items;
            for (int i = 0; i < items.Count; i++)
            {
                Zone z = items[i];
                if (z.Dead) continue;
                int kind = (int)z.Kind;
                float x = z.X, y = z.Y, angle = z.Angle, width = z.Width, height = z.Height;
                bool live = z.Active;
                float warn = z.Warning01;
                if (z.Kind == ZoneKind.FractureLine)
                {
                    // A segment between two enemies: draw it as a thin rectangle on the mid-point.
                    float dx = z.X2 - z.X, dy = z.Y2 - z.Y;
                    width = Mathf.Sqrt(dx * dx + dy * dy); height = 0.24f;
                    angle = Mathf.Atan2(dy, dx);
                    x = (z.X + z.X2) * 0.5f; y = (z.Y + z.Y2) * 0.5f;
                }
                else if (z.Kind == ZoneKind.LaserGate && live && z.Flags != 1)
                {
                    live = false; warn = 1f;       // the gate is in its "off" blink: show the telegraph, which never hurts
                }

                float hx, hy;
                switch (z.Kind)
                {
                    case ZoneKind.FireBarrier:
                    case ZoneKind.Current:
                    case ZoneKind.WindGust:
                    case ZoneKind.IceBarrier:
                    case ZoneKind.LaserGate:
                    case ZoneKind.VineSweep:
                    case ZoneKind.FractureLine:
                        hx = width * 0.5f + 0.45f; hy = height * 0.5f + 0.45f; break;
                    case ZoneKind.Shockwave:
                    case ZoneKind.RotatingBarrier:
                        hx = hy = z.Radius + z.Width + 0.4f; break;
                    default:
                        hx = hy = z.Radius * 1.3f + 0.35f; break;
                }
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                Vector4 col = z.Hostile ? new Vector4(1f, 0.3f, 0.2f, 1f) : FriendlyZoneColours[Mathf.Clamp(kind - 18, 0, FriendlyZoneColours.Length - 1)];
                if (!z.Hostile) col.w = EffectOpacity;
                Vector4 size = new Vector4(z.Radius, width, height, z.Param);
                Vector4 state = new Vector4(warn, live ? 1f : 0f, z.Progress, z.Id * 1.7f);
                Zones.Add(x, y, c * hx, s * hx, -s * hy, c * hy, hx, hy, 0f, 0f, 320f + kind, 0f, col, size, state);

                if (z.Kind == ZoneKind.DreamPortal)
                {
                    // The exit: a smaller, calmer twin so that the pair reads as "in here, out there".
                    float r = z.Radius * 0.7f, h = r * 1.3f + 0.35f;
                    Vector4 exitSize = new Vector4(r, 0f, 0f, 1f);
                    Vector4 exitState = new Vector4(warn, live ? 1f : 0f, z.Progress, z.Id * 1.7f + 3f);
                    Zones.Add(z.X2, z.Y2, h, 0f, 0f, h, h, h, 0f, 0f, 320f + kind, 0f, col, exitSize, exitState);
                }
            }
            Zones.End();
        }

        // ---- hostile lasers + arcs --------------------------------------------------------------------------------------
        private static readonly Vector4[] ArcColours =
        {
            new Vector4(0.35f, 0.75f, 1.6f, 1f),   // 0 lightning
            new Vector4(1.3f, 1.3f, 1.5f, 1f),     // 1 prism ray
            new Vector4(1.6f, 1.2f, 0.4f, 1f),     // 2 sun ray
            new Vector4(1.1f, 0.4f, 1.6f, 1f),     // 3 fracture
            new Vector4(0.7f, 1.3f, 1.6f, 1f),     // 4 crystal ray
            new Vector4(0.4f, 1.5f, 0.9f, 1f),     // 5 drone link
            new Vector4(1.7f, 1.3f, 0.35f, 1f),    // 6 golden lightning
        };

        private void DrawLasersAndArcs(GameSim sim)
        {
            Lasers.Begin();
            var lasers = sim.Lasers.Items;
            for (int i = 0; i < lasers.Count; i++)
            {
                EnemyLaser l = lasers[i];
                float dx = Mathf.Cos(l.angle), dy = Mathf.Sin(l.angle);
                float warn = l.telegraph > 0f ? Mathf.Clamp01(l.age / l.telegraph) : 1f;
                Vector4 col = _hostile[l.palette & 3];
                Vector4 state = new Vector4(l.length, warn, l.Active ? 1f : 0f, 0f);
                // Local y is measured in half-widths; the quad is 1.2 half-widths wide so the outline has room.
                Lasers.AddStrip(l.x, l.y, l.x + dx * l.length, l.y + dy * l.length, l.width * 0.5f * 1.2f, 0f, 1.2f, 192f, 0f, col, state, Zero);
            }

            var arcs = sim.Arcs;
            for (int i = 0; i < arcs.Count; i++)
            {
                Arc a = arcs[i];
                float dx = a.x1 - a.x0, dy = a.y1 - a.y0;
                float len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len < 0.02f) continue;
                int style = a.style > 6 ? 0 : a.style;
                float life = a.maxLife > 0f ? Mathf.Clamp01(a.life / a.maxLife) : 1f;
                Vector4 state = new Vector4(len, (a.seed & 1023) * 0.173f, life, 0f);
                Lasers.AddStrip(a.x0, a.y0, a.x1, a.y1, 0.6f, 0.1f, 0.6f, 256f + style, 0f, ArcColours[style], state, Zero);
            }

            // Co-op tether (harmony beam / lightning network): drawn as a friendly link between the two aircraft.
            if (sim.IsCoop && sim.CoopActiveMask != 0)
            {
                float dx = sim.TetherX1 - sim.TetherX0, dy = sim.TetherY1 - sim.TetherY0;
                float len = Mathf.Sqrt(dx * dx + dy * dy);
                if (len > 0.05f)
                {
                    Vector4 state = new Vector4(len, 7.7f, 1f, 0f);
                    Lasers.AddStrip(sim.TetherX0, sim.TetherY0, sim.TetherX1, sim.TetherY1, 0.6f, 0.1f, 0.6f, 256f + 5f, 0f, ArcColours[5], state, Zero);
                }
            }
            Lasers.End();
        }

        // ---- player overlays --------------------------------------------------------------------------------------------
        private void DrawOverlay(GameSim sim)
        {
            Overlay.Begin();
            float t = RenderKit.Clock;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                if (p.Down)
                {
                    // Revive ring: fills as the partner hovers nearby.
                    Vector4 ring = new Vector4(0.4f, 1.6f, 0.8f, 0.35f + 0.65f * p.ReviveProgress);
                    Overlay.AddSprite(p.X, p.Y, GameSim.ReviveRadius * (1.05f - 0.25f * p.ReviveProgress), 1f, 0f, 128f + (float)ParticleKind.Ring, 0.3f, ring, Zero, Zero);
                    continue;
                }
                if (p.Shields > 0)
                {
                    float pulse = 0.85f + 0.15f * Mathf.Sin(t * 4f + i);
                    Vector4 shield = new Vector4(0.3f, 0.95f, 1.7f, (0.35f + 0.15f * p.Shields) * pulse);
                    Overlay.AddSprite(p.X, p.Y, 0.82f, Mathf.Cos(t), Mathf.Sin(t), 128f + (float)ParticleKind.Ring, 0.15f, shield, Zero, Zero);
                }
                if (p.GrazeFlash > 0f)
                {
                    Vector4 graze = new Vector4(1.8f, 1.5f, 0.6f, Mathf.Clamp01(p.GrazeFlash * 4f));
                    Overlay.AddSprite(p.X, p.Y, p.GrazeRadius * 1.28f, 1f, 0f, 128f + (float)ParticleKind.Ring, 0f, graze, Zero, Zero);
                }
                if (p.ZenActive)
                {
                    float k = 0.8f + 0.2f * Mathf.Sin(t * 7f);
                    Vector4 aura = new Vector4(1.6f * k, 1.1f * k, 0.3f * k, 0.9f);
                    Overlay.AddSprite(p.X, p.Y, 1.5f, Mathf.Cos(-t * 1.6f), Mathf.Sin(-t * 1.6f), 128f + (float)ParticleKind.Flare, 0f, aura, Zero, Zero);
                    Overlay.AddSprite(p.X, p.Y, 1.15f, 1f, 0f, 128f + (float)ParticleKind.Ring, 0.25f, aura, Zero, Zero);
                }
                else if (p.Zen >= 100f)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 5f);
                    Vector4 ready = new Vector4(1.6f, 1.2f, 0.3f, 0.35f + 0.4f * k);
                    Overlay.AddSprite(p.X, p.Y, 0.95f + 0.08f * k, 1f, 0f, 128f + (float)ParticleKind.Ring, 0.1f, ready, Zero, Zero);
                }
                if (AlwaysShowHitbox || p.Focus)
                {
                    // The true hitbox: tiny, bright, outlined — what the player actually has to keep out of trouble.
                    Vector4 rim = new Vector4(1.8f, 0.2f, 0.9f, 1f);
                    Overlay.AddSprite(p.X, p.Y, p.HitboxRadius * 2.4f, 1f, 0f, 128f + (float)ParticleKind.Shape, 0f, rim, Zero, Zero);
                    Overlay.AddSprite(p.X, p.Y, p.HitboxRadius * 1.5f, 1f, 0f, 128f + (float)ParticleKind.Shape, 0f, new Vector4(2f, 2f, 2f, 1f), Zero, Zero);
                }
            }
            Overlay.End();
        }
    }
}
