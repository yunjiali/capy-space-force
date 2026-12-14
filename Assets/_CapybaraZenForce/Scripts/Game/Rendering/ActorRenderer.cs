using System.Collections.Generic;
using CapybaraZenForce.Sim;
using CapybaraZenForce.Sim.Procedural;
using UnityEngine;

namespace CapybaraZenForce.Game
{
    /// <summary>
    /// Draws every 3D actor — player aircraft with their capybara pilots, orbiters, enemies, bosses and their
    /// modules, notable pickups and scrolling scenery — with the toon material. Actors are not GameObjects:
    /// each frame the simulation state is turned directly into draw calls, so there is nothing to pool, spawn
    /// or keep in step.
    /// </summary>
    public sealed class ActorRenderer
    {
        /// <summary>Every model leans back by this pitch: the viewer sees the top and rear of the player's aircraft and the faces of the enemies.</summary>
        public static readonly Quaternion Tilt = Quaternion.Euler(25f, 0f, 0f);

        public readonly QuadBatch Fx;                    // shield rings, weak-point markers, charge lanes
        public bool Pickups3D = true;
        public int DrawCalls { get; private set; }

        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Material _material;
        private readonly Vector4[] _playerColours = new Vector4[4];
        private static readonly Vector4 Zero = Vector4.zero;

        public ActorRenderer(Transform parent)
        {
            _material = RenderKit.Toon;
            Fx = new QuadBatch("ActorFx", 256, RenderKit.BatchMaterial(RenderKit.ShapesShader, "ActorFx", 3005), parent, 0f);
        }

        public void Dispose() => Fx.Dispose();

        // ---- low level -------------------------------------------------------------------------------------------------
        public void DrawMesh(Mesh mesh, in Matrix4x4 matrix, in Vector4 tint, in Vector4 fx)
        {
            if (mesh == null) return;
            _block.SetVector(RenderKit.IdTint, tint);
            _block.SetVector(RenderKit.IdFx, fx);
            Graphics.DrawMesh(mesh, matrix, _material, 0, null, 0, _block, UnityEngine.Rendering.ShadowCastingMode.Off, false);
            DrawCalls++;
        }

        /// <summary>Position on the gameplay plane, heading (radians, 0 = +x), roll about the nose (degrees) and uniform scale.</summary>
        public static Matrix4x4 Pose(float x, float y, float heading, float rollDegrees, float scale, float z = 0f)
        {
            Quaternion q = Tilt * Quaternion.AngleAxis(heading * Mathf.Rad2Deg - 90f, Vector3.forward) * Quaternion.AngleAxis(rollDegrees, Vector3.up);
            return Matrix4x4.TRS(new Vector3(x, y, z), q, new Vector3(scale, scale, scale));
        }

        // ---- model lookups ---------------------------------------------------------------------------------------------
        public static Mesh AircraftMesh(AircraftDef def, SkinDef skin)
        {
            uint a = skin != null ? skin.ColourPrimary : def.ColourPrimary;
            uint b = skin != null ? skin.ColourSecondary : def.ColourSecondary;
            uint g = skin != null ? skin.ColourGlow : def.ColourGlow;
            return MeshCache.Get("air:" + def.Id + ":" + (skin != null ? skin.Id : "-"), () => ModelLibrary.Aircraft(def, a, b, g));
        }

        public static Mesh BustMesh(PilotDef pilot) => MeshCache.Get("bust:" + pilot.Id, () => ModelLibrary.PilotBust(pilot));
        public static Mesh PilotMesh(PilotDef pilot) => MeshCache.Get("pilot:" + pilot.Id, () => ModelLibrary.Pilot(pilot));
        public static Mesh EnemyMesh(EnemyDef def) => MeshCache.Get("enemy:" + def.Id, () => ModelLibrary.Enemy(def));
        public static Mesh BossMesh(BossDef def, int phase) => MeshCache.Get("boss:" + def.Id + ":" + phase, () => ModelLibrary.BossBody(def, phase));
        public static Mesh ModuleMesh(BossDef def, int module) => MeshCache.Get("mod:" + def.Id + ":" + module, () => ModelLibrary.BossModule(def, module));
        public static Mesh PickupMesh(PickupKind kind) => MeshCache.Get("pickup:" + (int)kind, () => ModelLibrary.Pickup(kind));
        public static Mesh OrbiterMesh(OrbiterKind kind, uint colour) => MeshCache.Get("orb:" + (int)kind + ":" + colour, () => ModelLibrary.Orbiter(kind, colour));
        public static Mesh PropMesh(string environmentId, int variant) => MeshCache.Get("prop:" + environmentId + ":" + variant, () => ModelLibrary.Prop(environmentId, variant));

        /// <summary>Draws an aircraft with its pilot in the cockpit (also used by the hangar and selection screens).</summary>
        public void DrawAircraft(AircraftDef aircraft, PilotDef pilot, SkinDef skin, in Matrix4x4 pose, in Vector4 tint, in Vector4 fx)
        {
            DrawMesh(AircraftMesh(aircraft, skin), pose, tint, fx);
            if (pilot == null) return;
            Mount m = ModelLibrary.Cockpit(aircraft);
            Matrix4x4 seat = pose * Matrix4x4.TRS(new Vector3(m.X, m.Y, -m.Z), Quaternion.identity, new Vector3(m.Scale, m.Scale, m.Scale));
            DrawMesh(BustMesh(pilot), seat, tint, fx);
        }

        // ---- frame -----------------------------------------------------------------------------------------------------
        public void Begin() { DrawCalls = 0; Fx.Begin(); }
        public void End() => Fx.End();

        public void DrawPlayers(GameSim sim)
        {
            float t = RenderKit.Clock;
            for (int i = 0; i < sim.Players.Length; i++)
            {
                Player p = sim.Players[i];
                SkinDef skin = string.IsNullOrEmpty(p.Setup.SkinId) ? null : Content.Skin(p.Setup.SkinId);
                float roll = -p.Bank * 28f;
                float bob = Mathf.Sin(t * 3.1f + i * 2f) * 0.02f;
                float flash = Mathf.Clamp01(p.HitFlash * 3f);
                float frost = p.ChilledTime > 0f ? 0.8f : 0f;
                float fade = 1f;
                if (p.Invuln > 0f && !p.ZenActive) fade = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 16f));   // immunity blink
                float glow = p.ZenActive ? 2.4f : (p.SpecialActive > 0f ? 1.8f : 1f);
                Vector4 tint = new Vector4(1f, 1f, 1f, 1f);
                if (p.Down) { tint = new Vector4(0.45f, 0.45f, 0.5f, 1f); fade = 0.6f; roll = 35f; glow = 0.2f; }
                Matrix4x4 pose = Pose(p.X, p.Y + bob, Mathf.PI * 0.5f, roll, 1f);
                DrawAircraft(p.Aircraft, p.Pilot, skin, pose, tint, new Vector4(flash, frost, fade, glow));

                uint glowHex = skin != null ? skin.ColourGlow : p.Aircraft.ColourGlow;
                var orbiters = p.Orbiters;
                for (int k = 0; k < orbiters.Count; k++)
                {
                    Orbiter o = orbiters[k];
                    Matrix4x4 m = Pose(o.x, o.y, o.angle, 0f, 1f);
                    float oFade = o.kind == OrbiterKind.Illusion ? 0.6f : 1f;
                    DrawMesh(OrbiterMesh(o.kind, glowHex), m, tint, new Vector4(0f, 0f, oFade, 1.4f));
                }
            }
        }

        public void DrawEnemies(GameSim sim)
        {
            float t = RenderKit.Clock;
            List<Enemy> enemies = sim.Enemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy e = enemies[i];
                if (!e.Alive) continue;
                Mesh mesh; float scale; float glow = 1f;
                Boss boss = e.Boss;
                if (boss != null)
                {
                    scale = boss.Scale;
                    mesh = e.ModuleIndex < 0 ? BossMesh(boss.Def, boss.Phase) : ModuleMesh(boss.Def, e.ModuleIndex);
                    if (boss.Open) glow = 1.5f + 0.5f * Mathf.Sin(t * 9f);
                    if (boss.State == BossState.Defeat) glow = 2.5f;
                }
                else
                {
                    mesh = EnemyMesh(e.Def);
                    scale = e.Def.Radius > 0.01f ? e.Radius / e.Def.Radius : 1f;
                    if (e.Elite) glow = 1.6f;
                }
                float appear = e.Age < 0.25f ? 0.4f + 0.6f * (e.Age / 0.25f) : 1f;
                float flash = Mathf.Clamp01(e.HitFlash * 4f);
                float frost = e.FrozenTime > 0f ? 1f : e.Chill * 0.7f;
                float fade = Mathf.Clamp01(e.Phase);
                float wobble = e.FrozenTime > 0f ? 0f : Mathf.Sin(t * 2.3f + e.Id * 1.3f) * 5f;
                float jitter = boss != null && boss.State == BossState.Defeat ? Mathf.Sin(t * 60f + e.Id) * 0.06f : 0f;
                Vector4 tint = e.Elite ? new Vector4(1.15f, 1.05f, 0.85f, 1f) : new Vector4(1f, 1f, 1f, 1f);
                if (e.BurnTime > 0f) tint = new Vector4(tint.x * 1.15f, tint.y * 0.9f, tint.z * 0.8f, 1f);
                if (e.ShockTime > 0f && Mathf.Sin(t * 50f + e.Id) > 0.4f) flash = Mathf.Max(flash, 0.5f);
                Matrix4x4 pose = Pose(e.X + jitter, e.Y, e.Facing, wobble, scale * appear);
                DrawMesh(mesh, pose, tint, new Vector4(flash, frost, fade, glow));

                if (e.ShieldedByGenerator || (boss != null && boss.Shielded && e.ModuleIndex < 0))
                {
                    float k = 0.8f + 0.2f * Mathf.Sin(t * 6f + e.Id);
                    Vector4 c = new Vector4(0.3f * k, 0.9f * k, 1.7f * k, 0.9f);
                    Fx.AddSprite(e.X, e.Y, e.Radius * 1.5f + 0.15f, Mathf.Cos(t), Mathf.Sin(t), 128f + (float)ParticleKind.Ring, 0.25f, c, Zero, Zero);
                }
                if (e.Elite)
                {
                    Vector4 c = new Vector4(1.6f, 1.2f, 0.3f, 0.5f);
                    Fx.AddSprite(e.X, e.Y, e.Radius * 1.45f + 0.1f, Mathf.Cos(-t * 2f), Mathf.Sin(-t * 2f), 128f + (float)ParticleKind.Ring, 0f, c, Zero, Zero);
                }
            }

            for (int i = 0; i < sim.Bosses.Count; i++)
            {
                Boss b = sim.Bosses[i];
                if (b.ChargeWarning)
                {
                    // The lane a charging boss is about to sweep: a warning strip, never damaging by itself.
                    float r = b.Def.Radius * b.Scale;
                    Vector4 col = new Vector4(1f, 0.3f, 0.2f, 1f);
                    Vector4 state = new Vector4(Field.HalfH * 2f + 2f, 0.85f, 0f, 0f);
                    Fx.AddStrip(b.ChargeX, Field.HalfH + 1f, b.ChargeX, -Field.HalfH - 1f, r * 1.1f, 0f, 1.1f, 192f, 0f, col, state, Zero);
                }
                if (b.Open && b.State == BossState.Fight)
                {
                    // "Hit me now": a golden target ring while the boss rests between attacks.
                    float k = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                    Vector4 c = new Vector4(1.7f, 1.3f, 0.3f, 0.45f + 0.35f * k);
                    Fx.AddSprite(b.X, b.Y, b.Def.Radius * b.Scale * (1.25f - 0.08f * k), Mathf.Cos(t * 1.5f), Mathf.Sin(t * 1.5f), 128f + (float)ParticleKind.Ring, 0.1f, c, Zero, Zero);
                }
            }
        }

        public void DrawPickups(GameSim sim)
        {
            if (!Pickups3D) return;
            float t = RenderKit.Clock;
            Pickup[] items = sim.Pickups.Items;
            int n = sim.Pickups.Count;
            int drawn = 0;
            Vector4 white = new Vector4(1f, 1f, 1f, 1f);
            for (int i = 0; i < n && drawn < 48; i++)
            {
                ref Pickup p = ref items[i];
                if (!Is3D(p.kind)) continue;
                drawn++;
                float left = p.life - p.age;
                float fade = left < 2f && p.life > 0f ? 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(left * 9f)) : 1f;
                float pop = p.age < 0.2f ? p.age / 0.2f : 1f;
                Quaternion q = Tilt * Quaternion.AngleAxis(t * 90f + i * 40f, Vector3.forward);
                Matrix4x4 m = Matrix4x4.TRS(new Vector3(p.x, p.y + Mathf.Sin(t * 4f + i) * 0.05f, 0f), q, Vector3.one * pop);
                DrawMesh(PickupMesh(p.kind), m, white, new Vector4(0f, 0f, fade, 1.5f));
            }
        }

        /// <summary>Notable pickups are little 3D models; the swarms of XP oranges, coins and energy motes stay flat and cheap.</summary>
        public static bool Is3D(PickupKind k) => k != PickupKind.Xp && k != PickupKind.Coin && k != PickupKind.Energy && k != PickupKind.XpBig;

        // ---- scenery ---------------------------------------------------------------------------------------------------
        private struct Prop { public float x, y, z, scale, turn; public int variant; }
        private readonly Prop[] _props = new Prop[14];
        private int _propCount;
        private string _environment;
        private uint _propSeed = 12345u;

        private float PropRandom()
        {
            _propSeed = _propSeed * 1664525u + 1013904223u;
            return ((_propSeed >> 8) & 0xFFFF) / 65536f;
        }

        /// <summary>Starts the scrolling scenery for a world. Density 0 switches scenery off (low quality, stress test).</summary>
        public void SetScenery(string environmentId, float density)
        {
            _environment = environmentId;
            _propCount = string.IsNullOrEmpty(environmentId) ? 0 : Mathf.Clamp(Mathf.RoundToInt(_props.Length * density), 0, _props.Length);
            for (int i = 0; i < _propCount; i++)
            {
                Respawn(ref _props[i]);
                _props[i].y = -12f + 26f * (i + PropRandom()) / _propCount;
            }
        }

        private void Respawn(ref Prop p)
        {
            // Mostly along the edges of the lane so that the middle, where the action is, stays calm.
            float side = PropRandom() < 0.5f ? -1f : 1f;
            p.x = PropRandom() < 0.75f ? side * (2.8f + PropRandom() * 5.5f) : (PropRandom() - 0.5f) * 5f;
            p.y = 13f + PropRandom() * 4f;
            p.z = 6f + PropRandom() * 6f;
            p.scale = 0.9f + PropRandom() * 1.3f;
            p.turn = PropRandom() * 360f;
            p.variant = (int)(PropRandom() * 6f);
        }

        public void DrawScenery(float scrollSpeed, float dt, float zenBlend)
        {
            if (_propCount == 0) return;
            // Scenery is drawn darker and calmer than anything that matters to play.
            float v = Mathf.Lerp(0.62f, 0.35f, zenBlend);
            Vector4 tint = new Vector4(v, v, v * 1.05f, 1f);
            Vector4 fx = new Vector4(0f, 0f, 1f, 0.5f);
            for (int i = 0; i < _propCount; i++)
            {
                ref Prop p = ref _props[i];
                p.y -= scrollSpeed * 0.85f * dt;
                if (p.y < -13f) Respawn(ref p);
                Quaternion q = Tilt * Quaternion.AngleAxis(p.turn, Vector3.forward);
                DrawMesh(PropMesh(_environment, p.variant), Matrix4x4.TRS(new Vector3(p.x, p.y, p.z), q, Vector3.one * p.scale), tint, fx);
            }
        }
    }
}
