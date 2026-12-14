using System;
using System.Collections.Generic;

namespace CapybaraZenForce.Sim
{
    /// <summary>Identifiers of the co-operative abilities (also the payload of <see cref="SimEventType.CoopAbility"/>).</summary>
    public enum CoopAbility { HarmonyBeam = 0, SharedBubble = 1, CrossBeam = 2, LightningNetwork = 3, CombinedZenNova = 4, Revive = 5 }

    public sealed partial class GameSim
    {
        public const float ReviveRadius = 1.5f;
        public const float ReviveSeconds = 2.5f;

        /// <summary>Bit per <see cref="CoopAbility"/> that is active this step (HUD + presentation).</summary>
        public int CoopActiveMask;
        /// <summary>Cross-beam tether end points, valid while the CrossBeam bit is set.</summary>
        public float TetherX0, TetherY0, TetherX1, TetherY1;
        /// <summary>Combined Zen Nova centre line, valid while the CombinedZenNova bit is set.</summary>
        public float CombinedNovaX;
        /// <summary>Number of times each co-op ability has triggered this run (tests + achievements).</summary>
        public readonly int[] CoopAbilityUses = new int[6];

        private float _coopNearTime, _coopBubbleCooldown, _coopTetherTick, _coopNetTick, _coopNovaTick;
        private int _coopPrevMask;

        private void StepCoop(float dt)
        {
            if (Players.Length < 2)
            {
                Players[0].CoopLink = false;
                CoopActiveMask = 0;
                return;
            }
            Player a = Players[0], b = Players[1];
            a.CoopLink = b.CoopLink = false;
            int mask = 0;

            // ---- Revive: hover beside a downed partner to rescue them.
            for (int i = 0; i < 2; i++)
            {
                Player down = Players[i], helper = Players[1 - i];
                if (!down.Down) continue;
                if (helper.Down) { down.ReviveProgress = 0f; continue; }
                bool close = MathX.Sqr(down.X - helper.X) + MathX.Sqr(down.Y - helper.Y) < ReviveRadius * ReviveRadius;
                if (close)
                {
                    mask |= 1 << (int)CoopAbility.Revive;
                    down.ReviveProgress += dt / ReviveSeconds;
                    if (down.ReviveProgress >= 1f)
                    {
                        RevivePlayer(down);
                        CoopAbilityUses[(int)CoopAbility.Revive]++;
                        Events.Add(SimEventType.CoopAbility, down.X, down.Y, 0f, 0f, (int)CoopAbility.Revive);
                        PurifyCircle(helper, down.X, down.Y, 2.5f);
                    }
                }
                else down.ReviveProgress = MathX.Max(0f, down.ReviveProgress - dt * 0.25f);
            }

            if (a.Down || b.Down)
            {
                _coopNearTime = 0f;
                FinishCoop(mask);
                return;
            }

            float dx = b.X - a.X, dy = b.Y - a.Y;
            float dist = MathF.Sqrt(dx * dx + dy * dy);
            if (_coopBubbleCooldown > 0f) _coopBubbleCooldown -= dt;

            // ---- Shared bubble shield: flying close together for a moment shares a shield pip.
            if (dist < 1.4f)
            {
                _coopNearTime += dt;
                if (_coopNearTime > 1.2f && _coopBubbleCooldown <= 0f)
                {
                    Player needy = a.Shields < a.MaxShields ? a : (b.Shields < b.MaxShields ? b : null);
                    if (needy != null)
                    {
                        if (a.Shields < a.MaxShields && b.Shields < b.MaxShields && b.Shields < a.Shields) needy = b;
                        RestoreShield(needy, 1);
                        _coopBubbleCooldown = 10f;
                        _coopNearTime = 0f;
                        CoopAbilityUses[(int)CoopAbility.SharedBubble]++;
                        Events.Add(SimEventType.CoopAbility, (a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f, 0f, 0f, (int)CoopAbility.SharedBubble);
                        PurifyCircle(needy, (a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f, 1.6f);
                    }
                }
                if (_coopNearTime > 0.4f) mask |= 1 << (int)CoopAbility.SharedBubble;
            }
            else _coopNearTime = 0f;

            // ---- Combined Zen Nova: two ultimates at once merge into a single colossal beam.
            if (a.ZenActive && b.ZenActive && a.ZenNovaStarted && b.ZenNovaStarted && a.ZenTime > 0f && b.ZenTime > 0f)
            {
                mask |= 1 << (int)CoopAbility.CombinedZenNova;
                a.CoopLink = b.CoopLink = true;
                CombinedNovaX = (a.X + b.X) * 0.5f;
                float oy = (a.Y + b.Y) * 0.5f + 0.6f;
                float env = MathX.Min(MathX.Clamp01(a.ZenTime / ZenSystem.FadeTime), MathX.Clamp01(b.ZenTime / ZenSystem.FadeTime));
                a.AddBeam(BeamType.ZenNova, env < 1f ? BeamStage.Dissipate : BeamStage.Sustain, CombinedNovaX, oy, CombinedNovaX, Field.HalfH + 0.6f, 3.4f, env, Time, 7, true, 11, 2);
                _coopNovaTick -= dt;
                if (_coopNovaTick <= 0f)
                {
                    _coopNovaTick = 0.1f;
                    DamageSegment(CombinedNovaX, oy, CombinedNovaX, Field.HalfH + 0.6f, 1.7f, 14f * (a.DamageMul + b.DamageMul) * 0.5f * env, a, Element.Zen, ShotSource.Zen);
                    int n = Bullets.ClearSegment(CombinedNovaX, oy, CombinedNovaX, Field.HalfH + 0.6f, 1.8f, 128);
                    if (n > 0) Stats.BulletsPurified += n;
                }
            }

            // ---- Harmony beam: two sustained beams flown side by side resonate and hit harder.
            bool aBeam = a.Primary is BeamWeapon wa && wa.Stage >= BeamStage.Release && wa.Stage <= BeamStage.Sustain;
            bool bBeam = b.Primary is BeamWeapon wb && wb.Stage >= BeamStage.Release && wb.Stage <= BeamStage.Sustain;
            if (aBeam && bBeam && MathX.Abs(dx) < 1.3f)
            {
                mask |= 1 << (int)CoopAbility.HarmonyBeam;
                a.CoopLink = b.CoopLink = true;
            }

            // ---- Cross-beam tether: while both pilots fire, a ribbon of light joins the aircraft and
            //      burns whatever flies between them. With a lightning pilot it becomes a network.
            if (a.Firing && b.Firing && dist > 1.6f && dist < 6f)
            {
                mask |= 1 << (int)CoopAbility.CrossBeam;
                TetherX0 = a.X; TetherY0 = a.Y; TetherX1 = b.X; TetherY1 = b.Y;
                float dm = (a.DamageMul + b.DamageMul) * 0.5f;
                _coopTetherTick -= dt;
                if (_coopTetherTick <= 0f)
                {
                    _coopTetherTick = 0.15f;
                    DamageSegment(a.X, a.Y, b.X, b.Y, 0.22f, 6f * dm, a, Element.Zen, ShotSource.Synergy);
                }
                bool lightning = a.HasElement(Element.Lightning) || b.HasElement(Element.Lightning);
                if (lightning)
                {
                    mask |= 1 << (int)CoopAbility.LightningNetwork;
                    _coopNetTick -= dt;
                    if (_coopNetTick <= 0f)
                    {
                        _coopNetTick = 0.6f;
                        float mx = (a.X + b.X) * 0.5f, my = (a.Y + b.Y) * 0.5f;
                        Enemy t = NearestEnemy(mx, my, 5f);
                        if (t != null)
                        {
                            Player src = a.HasElement(Element.Lightning) ? a : b;
                            AddArc(a.X, a.Y, b.X, b.Y, 0, 0.18f);
                            ChainLightning(src, mx, my, t, 12f * dm, 3, 2.8f, 0.8f, ShotSource.Synergy);
                        }
                    }
                }
            }

            FinishCoop(mask);
        }

        private void FinishCoop(int mask)
        {
            // Announce each ability on the step it starts (rising edge).
            int started = mask & ~_coopPrevMask;
            for (int i = 0; i < 5; i++)
            {
                if ((started & (1 << i)) == 0) continue;
                if (i == (int)CoopAbility.SharedBubble) continue;     // announced when the pip is actually shared
                CoopAbilityUses[i]++;
                Events.Add(SimEventType.CoopAbility, 0f, 0f, 0f, 0f, i);
            }
            _coopPrevMask = mask;
            CoopActiveMask = mask;
        }
    }
}
