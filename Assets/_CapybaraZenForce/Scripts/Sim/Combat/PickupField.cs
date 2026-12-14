using System;

namespace CapybaraZenForce.Sim
{
    public struct Pickup
    {
        public float x, y, vx, vy, age, life;
        public PickupKind kind;
        public int value;
        public bool homing;     // already attracted to a player
        public byte target;
    }

    /// <summary>Pooled collectibles: XP oranges, coins, hearts, rescued animals, purified-bullet energy.</summary>
    public sealed class PickupField
    {
        public readonly Pickup[] Items;
        public int Count;
        public float MagnetAllTime;     // remaining "vacuum everything" time

        public PickupField(int capacity) { Items = new Pickup[capacity]; }

        public void Spawn(PickupKind kind, float x, float y, int value, float vx = 0f, float vy = 0f, bool homing = false)
        {
            if (Count >= Items.Length)
            {
                // Pool full: merge the value into an existing pickup of the same kind rather than losing it.
                for (int i = 0; i < Count; i++) if (Items[i].kind == kind) { Items[i].value += value; return; }
                return;
            }
            ref Pickup p = ref Items[Count++];
            p.x = x; p.y = y; p.vx = vx; p.vy = vy; p.age = 0f;
            p.life = kind == PickupKind.Animal || kind == PickupKind.Fragment ? 60f : 14f;
            p.kind = kind; p.value = value; p.homing = homing; p.target = 0;
        }

        public void Clear() { Count = 0; }

        public void Step(GameSim sim, float dt)
        {
            if (MagnetAllTime > 0f) MagnetAllTime -= dt;
            bool magnetAll = MagnetAllTime > 0f;
            for (int i = Count - 1; i >= 0; i--)
            {
                ref Pickup p = ref Items[i];
                p.age += dt;

                Player best = null; float bestD = float.MaxValue;
                for (int k = 0; k < sim.Players.Length; k++)
                {
                    Player pl = sim.Players[k];
                    if (pl.Down) continue;
                    float d = MathX.Sqr(pl.X - p.x) + MathX.Sqr(pl.Y - p.y);
                    if (d < bestD) { bestD = d; best = pl; }
                }

                if (best != null)
                {
                    float reach = best.PickupRadius * (best.ZenActive ? 2.5f : 1f);
                    if (p.homing || magnetAll || bestD < reach * reach)
                    {
                        p.homing = true;
                        float d = MathF.Sqrt(bestD);
                        float speed = 9f + p.age * 10f;
                        if (d > 1e-4f) { p.vx = (best.X - p.x) / d * speed; p.vy = (best.Y - p.y) / d * speed; }
                        if (d < 0.45f + speed * dt)
                        {
                            sim.CollectPickup(best, ref p);
                            Count--;
                            if (i != Count) Items[i] = Items[Count];
                            continue;
                        }
                    }
                }

                if (!p.homing)
                {
                    // Scatter, then drift down with the scenery so players are tempted to move for them.
                    p.vx *= 1f - 3f * dt;
                    p.vy = MathX.Approach(p.vy, -1.3f, 6f * dt);
                    // Keep collectibles inside the side walls.
                    if (p.x < -Field.HalfW + 0.3f) p.x = -Field.HalfW + 0.3f;
                    if (p.x > Field.HalfW - 0.3f) p.x = Field.HalfW - 0.3f;
                }
                p.x += p.vx * dt;
                p.y += p.vy * dt;

                bool important = p.kind == PickupKind.Animal || p.kind == PickupKind.Fragment;
                if (important && p.y < -Field.HalfH + 0.8f) { p.y = -Field.HalfH + 0.8f; p.vy = 0f; }
                if (p.age > p.life || p.y < -Field.HalfH - 1f)
                {
                    Count--;
                    if (i != Count) Items[i] = Items[Count];
                }
            }
        }
    }
}
